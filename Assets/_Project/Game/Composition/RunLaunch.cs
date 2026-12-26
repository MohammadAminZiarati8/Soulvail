using System;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Game.Composition;

/// <summary>One immutable request shared by the body, streams, writers and ticker.</summary>
public sealed class RunLaunch
{
    internal RunLaunch(ContentId mode, ContentId hero, int seed, bool direct = false, bool practice = false)
    {
        if (mode.Value == null || hero.Value == null)
            throw new ArgumentException("A launch needs a mode and hero.");
        ModeId = mode;
        CharacterId = hero;
        Seed = seed;
        Direct = direct;
        ArenaPractice = practice;
    }

    internal RunLaunch(RunSnapshot run, bool testStart) : this(run.ModeId, run.CharacterId, run.Seed)
    {
        if (IsArena || run.Version != RunSnapshot.CurrentVersion || run.PlayerHp <= 0)
            throw new ArgumentException("Expected a living stage checkpoint.");
        Snapshot = run;
        TestStart = testStart;
    }

    internal RunLaunch(ArenaSnapshot arena, bool practice = false)
        : this(arena.ModeId, arena.HeroId, arena.Seed, practice: practice)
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
    internal bool ArenaPractice { get; }
    internal bool TestStart { get; }

    internal static bool CanUseArena(ContentCatalog catalog, PlayerProfile profile, SavedArena saved)
    {
        if (saved.Held || profile.Arena.SettledSequence == long.MaxValue ||
            saved.Status is not (SaveStatus.Loaded or SaveStatus.Missing))
            return false;
        return ArenaSettlement.Inspect(profile, saved.IsPresent ? saved.Value : null, catalog)
            is ArenaState.Empty or ArenaState.Retired or ArenaState.Active;
    }

    internal void ValidateContent(ContentCatalog catalog)
    {
        var mode = catalog.Mode(ModeId);
        if (mode.UsesStages == IsArena || !catalog.TryGetCharacter(CharacterId, out _))
            throw new InvalidOperationException("The selected mode or hero is incompatible with this launch.");
    }
}
