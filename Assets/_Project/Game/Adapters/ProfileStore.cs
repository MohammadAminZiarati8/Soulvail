using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    private ArenaSnapshot? _arenaGuard;
    private PlayerProfile _queued;
    private PlayerProfile? _uncertain;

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
        _queued = Current;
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

    public Task<bool> Update(Func<PlayerProfile, PlayerProfile> change) => Edit(change, null);

    internal Task<bool> UpdateArena(ArenaSnapshot expected, Func<PlayerProfile, PlayerProfile> change) =>
        Edit(change, expected);

    private Task<bool> Edit(Func<PlayerProfile, PlayerProfile> change, ArenaSnapshot? expected)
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
            if (!expected.HasValue && !SameSettlement(Current.Arena, next.Arena))
                throw new InvalidOperationException("Arena settlement requires a matching checkpoint.");
            // Ordinary edits remain visible immediately. Hold the Arena delta privately until
            // its receipt is durable, so a failed payment cannot be spent from the menu.
            if (expected.HasValue)
            {
                if (_arenaGuard.HasValue)
                    throw new InvalidOperationException("Another settlement is pending.");
                _arenaGuard = expected;
                _queued = next;
            }
            else
            {
                _queued = _arenaGuard.HasValue ? IncludePendingArena(next) : next;
                Current = next;
            }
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
        _ = Persist(previous, _queued, receipt, _arenaGuard);
        return receipt.Task;
    }

    private PlayerProfile IncludePendingArena(PlayerProfile next)
    {
        int delta = checked(_queued.Shards - Current.Shards);
        ArenaProgress progress = _queued.Arena;
        if (next.Arena.TestStartSeed is int seed)
            progress = progress.ExcludeTestStart(seed);
        return next.WithShards(checked(next.Shards + delta)).WithArena(progress);
    }

    private static bool SameSettlement(ArenaProgress a, ArenaProgress b) => a == b ||
        a.ActiveAttempt == b.ActiveAttempt && a.SettledSequence == b.SettledSequence &&
        Nullable.Equals(a.Receipt, b.Receipt) && a.Bests.SequenceEqual(b.Bests);

    private static bool SameProfile(PlayerProfile a, PlayerProfile b) =>
        a.Version == b.Version && a.Arena.Lineage == b.Arena.Lineage &&
        a.Arena.Unlocked == b.Arena.Unlocked && a.Arena.TestStartSeed == b.Arena.TestStartSeed &&
        SameSettlement(a.Arena, b.Arena) && a.Shards == b.Shards && a.Locale == b.Locale &&
        a.HapticsEnabled == b.HapticsEnabled && a.SeenFirstActiveHint == b.SeenFirstActiveHint &&
        a.SelectedModeId == b.SelectedModeId && a.SelectedCharacterId == b.SelectedCharacterId &&
        a.BestStages.SequenceEqual(b.BestStages) && a.FinishedModeIds.SequenceEqual(b.FinishedModeIds) &&
        a.MetArchetypeIds.SequenceEqual(b.MetArchetypeIds) &&
        a.UnlockedCharacterIds.SequenceEqual(b.UnlockedCharacterIds);

    internal async Task RequireCurrentDisk()
    {
        var disk = await _store.LoadProfile();
        if (!disk.HasValue || !SameProfile(disk.Value, Persisted.Value))
            throw new IOException("The saved profile changed during Arena settlement.");
    }

    // Keep the guard on subsequent snapshots until the transition is acknowledged. A failed
    // acknowledgement can mean the exact edit already reached disk, even after scene disposal.
    private async Task PersistArena(PlayerProfile snapshot, ArenaSnapshot guard)
    {
        var slot = await _store.LoadArena();
        if (!slot.HasValue || !guard.Matches(slot.Value))
            throw new IOException("The Arena checkpoint changed before the profile write.");
        var disk = await _store.LoadProfile();
        if (disk.HasValue && SameProfile(disk.Value, snapshot))
            return;
        if (!disk.HasValue || !SameProfile(disk.Value, Persisted.Value) &&
            !(_uncertain is PlayerProfile prior && SameProfile(disk.Value, prior)))
            throw new IOException("Conflicting profile during Arena settlement.");
        _uncertain = snapshot;
        try
        {
            await _store.SaveProfile(snapshot);
        }
        catch
        {
            var actual = await _store.LoadProfile();
            if (!actual.HasValue || !SameProfile(actual.Value, snapshot))
                throw;
        }
    }

    private async Task Persist(Task previous, PlayerProfile snapshot, TaskCompletionSource<bool> receipt,
        ArenaSnapshot? guard)
    {
        await previous;
        bool success = false;
        try
        {
            if (guard is ArenaSnapshot expected && _arenaGuard is ArenaSnapshot pending && pending.Matches(expected) &&
                SameSettlement(snapshot.Arena, _queued.Arena))
            {
                await PersistArena(snapshot, expected);
                _uncertain = null;
                Current = _queued;
                _arenaGuard = null;
            }
            else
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
