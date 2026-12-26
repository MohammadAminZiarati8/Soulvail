using System;
using Soulvail.Core.Content;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;

namespace Soulvail.Game.Composition;

/// <summary>One reservation across Menu and Test Start. The run scope retains the exact request.</summary>
public sealed class PendingRun
{
    private readonly ContentCatalog _catalog;
    private readonly ProfileStore _profiles;
    private readonly SavedRun _saved;
    private readonly SavedArena _arena;
    private Guid _lineage;
    private long _campaignRevision;

    // Detached stage fixtures have no boot lifetime or disk.
    public PendingRun() { }

    public PendingRun(ContentCatalog catalog, ProfileStore profiles, SavedRun saved, SavedArena arena)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
        _saved = saved ?? throw new ArgumentNullException(nameof(saved));
        _arena = arena ?? throw new ArgumentNullException(nameof(arena));
    }

    internal RunLaunch Request { get; private set; }
    public bool IsSet => Request != null;
    private RunLaunch Required => Request ?? throw new InvalidOperationException("No run is pending.");
    public ContentId ModeId => Required.ModeId;
    public ContentId CharacterId => Required.CharacterId;
    public int Seed => Required.Seed;
    public RunSnapshot? Snapshot => Request?.Snapshot;
    public ArenaSnapshot? Arena => Request?.Arena;

    public RunLaunch Set(ContentId modeId, ContentId characterId, int seed) =>
        Reserve(new RunLaunch(modeId, characterId, seed));

#if UNITY_EDITOR
    public RunLaunch ArenaPractice(ArenaSnapshot opening)
    {
        if (opening.Phase != ArenaPhase.Opening)
            throw new ArgumentException("Practice requires a combat opening.");
        return Reserve(new RunLaunch(opening, practice: true));
    }

    public RunLaunch ArenaPractice(ContentId hero, int seed) =>
        Reserve(new RunLaunch(ArenaSnapshot.Mode, hero, seed, practice: true));
#endif

    public RunLaunch Resume(in RunSnapshot snapshot) => Reserve(new RunLaunch(snapshot, false));

    public RunLaunch Resume(in ArenaSnapshot snapshot) => Reserve(new RunLaunch(snapshot));

    internal RunLaunch StartTest(in RunSnapshot snapshot) => Reserve(new RunLaunch(snapshot, true));

    private RunLaunch Reserve(RunLaunch launch)
    {
        if (IsSet)
            throw new InvalidOperationException("A launch is already pending.");

        _lineage = _profiles?.Current.Arena.Lineage ?? Guid.Empty;
        _campaignRevision = _saved?.Revision ?? 0;
        Validate(launch);
        if (launch.Arena is ArenaSnapshot { Phase: ArenaPhase.Opening } opening)
        {
            try
            {
                RunInstaller.ValidateOpening(_catalog, opening);
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or
                System.Collections.Generic.KeyNotFoundException or OverflowException)
            {
                _arena.Apply(SaveRead<ArenaSnapshot>.Failed(SaveStatus.Invalid, error.Message));
                throw new InvalidOperationException("The saved Arena opening requires recovery.", error);
            }
        }
        return Request = launch;
    }

    internal void Validate(RunLaunch launch)
    {
        if (_catalog == null)
        {
            if (launch.IsArena)
                throw new NotSupportedException("Arena requires a boot profile and validated slot.");
            return;
        }

        launch.ValidateContent(_catalog);
        var profile = _profiles.Current;
        if (!_profiles.IsReady || !launch.Direct && profile.Arena.Lineage != _lineage)
            throw new InvalidOperationException("The launch needs the original initialized profile.");
        RunCharacter.RequireOwned(_catalog, profile, launch.CharacterId);

        if (launch.IsArena)
        {
            if (!_profiles.ArenaUnlocked || _profiles.IsDirty ||
                !RunLaunch.CanUseArena(_catalog, profile, _arena) ||
                _arena.IsPresent != launch.Arena.HasValue ||
                _arena.IsPresent && !_arena.Value.Matches(launch.Arena.Value))
                throw new InvalidOperationException("Arena launch conflicts with the acknowledged attempt.");
        }
        else if (_saved.Blocked || !launch.Direct && _saved.Revision != _campaignRevision ||
            launch.Snapshot is RunSnapshot snapshot && !launch.TestStart &&
            (!_saved.IsPresent || !_saved.Value.Equals(snapshot)))
        {
            throw new InvalidOperationException("The Campaign slot is unresolved or has changed.");
        }
        else if (!launch.Snapshot.HasValue && !PlaceUnlocks.IsUnlocked(launch.ModeId, profile, _catalog))
        {
            throw new InvalidOperationException("The selected place is locked.");
        }
    }

    internal void Cancel(RunLaunch launch)
    {
        if (Request == launch)
            Clear();
    }

    public void Clear() => Request = null;
}
