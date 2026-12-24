using System;
using Soulvail.Core.Content;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;

namespace Soulvail.Game.Composition;

/// <summary>One immutable request shared by the body, streams, writers and ticker.</summary>
public sealed class RunLaunch
{
    internal RunLaunch(ContentId mode, ContentId hero, int seed, bool direct = false)
    {
        if (mode.Value == null || hero.Value == null)
            throw new ArgumentException("A launch needs a mode and hero.");
        ModeId = mode;
        CharacterId = hero;
        Seed = seed;
        Direct = direct;
    }

    internal RunLaunch(RunSnapshot run, bool testStart) : this(run.ModeId, run.CharacterId, run.Seed)
    {
        if (IsArena || run.Version != RunSnapshot.CurrentVersion || run.PlayerHp <= 0)
            throw new ArgumentException("Expected a living stage checkpoint.");
        Snapshot = run;
        TestStart = testStart;
    }

    internal RunLaunch(ArenaSnapshot arena) : this(arena.ModeId, arena.HeroId, arena.Seed)
    {
        if (arena.Phase is not (ArenaPhase.Opening or ArenaPhase.Rest))
            throw new ArgumentException("Expected a resumable Arena boundary.");
        Arena = arena;
    }

    public ContentId ModeId { get; }
    public ContentId CharacterId { get; }
    public int Seed { get; }
    public RunSnapshot? Snapshot { get; }
    public ArenaSnapshot? Arena { get; }
    public bool IsArena => ModeId == ArenaSnapshot.Mode;
    internal bool Direct { get; }
    internal bool TestStart { get; }

    internal static bool CanUseArena(ContentCatalog catalog, PlayerProfile profile, SavedArena saved)
    {
        ArenaProgress progress = profile.Arena;
        if (!progress.Unlocked || progress.SettledSequence == long.MaxValue)
            return false;
        if (!saved.IsPresent)
            return saved.Status == SaveStatus.Missing && progress.ActiveAttempt == Guid.Empty;

        ArenaSnapshot snapshot = saved.Value;
        return snapshot.Phase is ArenaPhase.Opening or ArenaPhase.Rest &&
            snapshot.Stamp.Lineage == progress.Lineage &&
            snapshot.Stamp.AttemptId == progress.ActiveAttempt &&
            snapshot.Stamp.Sequence == progress.SettledSequence + 1 &&
            ClassUnlocks.IsUnlocked(snapshot.HeroId, profile, catalog);
    }

    internal void ValidateContent(ContentCatalog catalog)
    {
        var mode = catalog.Mode(ModeId);
        if (mode.UsesStages == IsArena || !catalog.TryGetCharacter(CharacterId, out _))
            throw new InvalidOperationException("The selected mode or hero is incompatible with this launch.");
    }
}
