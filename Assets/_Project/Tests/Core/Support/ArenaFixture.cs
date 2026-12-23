using Soulvail.Core.Content;

namespace Soulvail.Tests.Core.Support;

/// <summary>Disposable mode data shared by the Core and Game boundary tests.</summary>
public static class ArenaFixture
{
    public static ModeSpec Mode(params RosterEntry[] roster) => new ModeSpec(
        new ContentId("mode.arena"), new LocKey("mode.arena.name"), 1, true, 0,
        Scalings.Design(), new XpCurve(20f, 5.5f, 1.4f, 30), roster,
        arenas: new[] { new ArenaEntry(new ContentId("arena.fixture")) },
        hasVeilrot: false, hasSanctum: false, hasFreePick: true, isListed: false,
        arenaRules: new ArenaRules(5));
}
