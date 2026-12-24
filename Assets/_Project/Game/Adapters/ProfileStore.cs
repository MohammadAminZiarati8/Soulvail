using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using UnityEngine;

namespace Soulvail.Game.Adapters;

/// <summary>
/// BootScope owns every accepted edit. Mutations run once on the Unity thread. The ordered
/// writes capture immutable snapshots, never a scene subscriber or a deferred mutation.
/// </summary>
public sealed class ProfileStore
{
    private readonly ISaveStore _store;
    private readonly int _owner = Environment.CurrentManagedThreadId;
    private bool _editing;

    public ProfileStore(ISaveStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    // Before boot, read-only presentation can query defaults but no edit can be accepted.
    public PlayerProfile Current { get; private set; } = PlayerProfile.Default;
    public PlayerProfile? Persisted { get; private set; }
    // A pending edit suppresses duplicate kill writes. Access itself requires acknowledgement.
    public bool ArenaUnlocked => Persisted?.Arena.Unlocked == true;
    public bool IsReady { get; private set; }
    public bool IsDirty { get; private set; }
    public Exception LastError { get; private set; }
    public Task<bool> LastWrite { get; private set; } = Task.FromResult(true);
    public event Action PersistenceChanged;
    internal event Action Initialized;

    public void Adopt(PlayerProfile profile)
    {
        CheckOwner();
        if (IsDirty || !LastWrite.IsCompleted || profile.Version != PlayerProfile.CurrentVersion)
            throw new InvalidOperationException("Cannot replace pending progress or adopt an unmigrated profile.");

        Current = profile.Arena.Lineage == Guid.Empty
            ? profile.WithArena(new ArenaProgress(Guid.NewGuid(), false, Array.Empty<ArenaBest>()))
            : profile;
        Persisted = Current;
        IsReady = true;
    }

    // The boot barrier is the only writer before IsReady. A retry rereads both files, so
    // even a lost acknowledgement cannot replace an already committed identity.
    internal async Task<SaveRead<PlayerProfile>> Prepare(SaveRead<PlayerProfile> read,
        SaveRead<RunSnapshot> run, ContentCatalog catalog)
    {
        CheckOwner();
        PlayerProfile profile = read.HasValue ? read.Value : PlayerProfile.Default;
        if (profile.Arena.Lineage != Guid.Empty)
            return read;

        bool unlocked = ArenaAccess.HasLegacyProof(catalog, profile, run.HasValue ? run.Value : null);
        profile = profile.WithArena(new ArenaProgress(Guid.NewGuid(), unlocked, Array.Empty<ArenaBest>()));
        try
        {
            await _store.SaveProfile(profile);
            return SaveRead<PlayerProfile>.Loaded(profile);
        }
        catch (Exception error)
        {
            return SaveRead<PlayerProfile>.Failed(SaveStatus.Unavailable, error.Message);
        }
    }

    internal void Initialize(PlayerProfile profile)
    {
        Adopt(profile);
        Initialized?.Invoke();
    }

    public Task<bool> Update(Func<PlayerProfile, PlayerProfile> change)
    {
        CheckOwner();
        if (!IsReady)
            throw new InvalidOperationException("Profile loading is unresolved.");

        _editing = true;
        try
        {
            PlayerProfile next = change(Current);
            if (next.Version != PlayerProfile.CurrentVersion)
                throw new ArgumentException("Expected a current profile.", nameof(change));
            if (next.Arena.Lineage == Guid.Empty)
                next = next.WithArena(Current.Arena);
            if (next.Arena.Lineage != Current.Arena.Lineage || Current.Arena.Unlocked && !next.Arena.Unlocked)
                throw new InvalidOperationException("Cannot replace the active profile or revoke Arena.");
            Current = next;
            IsDirty = true;
        }
        finally
        {
            _editing = false;
        }

        return Enqueue();
    }

    public Task<bool> Retry()
    {
        CheckOwner();
        return IsDirty && LastWrite.IsCompleted ? Enqueue() : LastWrite;
    }

    private void CheckOwner()
    {
        if (Environment.CurrentManagedThreadId != _owner || _editing)
            throw new InvalidOperationException("Apply profile edits on the owner thread, outside another edit.");
    }

    private Task<bool> Enqueue()
    {
        Task previous = LastWrite;
        var receipt = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        LastWrite = receipt.Task;
        _ = Persist(previous, Current, receipt);
        return receipt.Task;
    }

    private async Task Persist(Task previous, PlayerProfile snapshot, TaskCompletionSource<bool> receipt)
    {
        await previous;
        bool success = false;
        try
        {
            await _store.SaveProfile(snapshot);
            Persisted = snapshot;
            LastError = null;
            IsDirty = LastWrite != receipt.Task;
            success = true;
        }
        catch (Exception error)
        {
            LastError = error;
            Debug.LogError($"Could not save the player profile: {error.Message}");
        }

        receipt.SetResult(success);
        try
        {
            PersistenceChanged?.Invoke();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    public Task<bool> Unlock(ContentId characterId, ContentCatalog catalog)
    {
        if (catalog is null)
            throw new ArgumentNullException(nameof(catalog));

        return Update(current =>
        {
            if (!ClassUnlocks.CanBuy(characterId, current, catalog))
                throw new InvalidOperationException($"'{characterId}' cannot be bought with the current profile.");

            int price = catalog.Character(characterId).Unlock.ShardPrice;
            return current.WithShards(current.Shards - price)
                .WithUnlocked(Appended(current.UnlockedCharacterIds, characterId));
        });
    }

    public Task<bool> Pick(ContentId characterId, ContentId modeId)
    {
        if (IsReady && Current.SelectedCharacterId == characterId && Current.SelectedModeId == modeId)
            return LastWrite;

        return Update(current => current.WithSelection(characterId, modeId));
    }

    internal static ContentId[] Appended(IReadOnlyList<ContentId> ids, ContentId id)
    {
        var grown = new ContentId[ids.Count + 1];

        for (int i = 0; i < ids.Count; i++)
        {
            grown[i] = ids[i];
        }

        grown[ids.Count] = id;
        return grown;
    }
}
