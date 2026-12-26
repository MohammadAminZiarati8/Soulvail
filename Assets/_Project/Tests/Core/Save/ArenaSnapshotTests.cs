using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Tests.Core.Save;

public sealed class ArenaSnapshotTests
{
    private static ArenaBuild Build(int level, float xp, int pending, ContentId[] slots, ContentId[] equipped) =>
        new(Vector2.Zero, Vector2.UnitX, Vector2.Zero, 50, 0, level, xp, pending,
            default, Array.Empty<ContentId>(), slots, equipped, equipped);

    [Test]
    public void HealingEvidenceIsBoundToOneRestAndCannotChangeUnderAcknowledgement()
    {
        var stamp = new ArenaStamp(Guid.NewGuid(), 1, Guid.NewGuid(), 11);
        var build = Build(1, 0, 0, new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>());
        var plan = new ArenaPlan(6, ArenaObjective.Normal, new ContentId("arena.greybox"), ArenaTerrain.Bare,
            0, default, new[] { new ArenaArrival(1, 1, new ContentId("enemy.frog"), ArenaRole.Required,
                ArenaSector.West, false, 0, 4, 70) }, Array.Empty<ArenaObjective>(), Array.Empty<ulong>(),
            Array.Empty<ContentId>());
        var totals = new ArenaTotals(5, 5, 0, 29, 1, 0, 30, 1800, 25, 25);
        ArenaSnapshot Rest(float? recovered) => new(stamp, new ContentId("character.ranger"), 17,
            ArenaPhase.Rest, totals, plan, build, 6, recovered: recovered);
        Assert.IsTrue(Rest(5).Matches(Rest(5)));
        Assert.IsFalse(Rest(5).Matches(Rest(0)));
        Assert.IsFalse(Rest(0).Matches(Rest(null)));
        foreach (float invalid in new[] { -1f, 51f, float.NaN, float.PositiveInfinity })
            Assert.Throws<ArgumentException>(() => Rest(invalid));
    }

    [Test]
    public void ManualHolesAndLoadoutAreFrozen()
    {
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        var active = new ContentId("skill.beastmaster.pounce");
        var equipped = new[] { active };
        slots[2] = active;
        var build = Build(30, 0, 29, slots, equipped);
        slots[2] = equipped[0] = default;
        Assert.That(build.Manual[2], Is.EqualTo(active));
        Assert.That(build.Manual[1], Is.EqualTo(default(ContentId)));
        Assert.That(build.Equipped[0], Is.EqualTo(active));
        Assert.That(build.Loadout[0], Is.EqualTo(active));
        slots[0] = active;
        Assert.Throws<ArgumentException>(() => Build(30, 0, 29, slots, Array.Empty<ContentId>()));
        slots[1] = active;
        Assert.Throws<ArgumentException>(() => Build(30, 0, 29, slots, new[] { active }));
    }

    [TestCase(0, 0f, 0)]
    [TestCase(30, 0.1f, 29)]
    [TestCase(30, 0f, 30)]
    [TestCase(1, float.NaN, 0)]
    [TestCase(1, float.PositiveInfinity, 0)]
    public void InvalidLevelBudget(int level, float xp, int points)
    {
        Assert.Throws<ArgumentException>(() =>
            Build(level, xp, points, new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>()));
    }

    [TestCase(0), TestCase(9), TestCase(41)]
    public void EmptyOversizedOrOverfullPulse(int count)
    {
        var entries = Enumerable.Range(1, count).Select(i => new ArenaArrival(i, 1, new ContentId("enemy.frog"),
            ArenaRole.Required, ArenaSector.East, false, 1, 4, 1)).ToArray();
        Assert.Throws<ArgumentException>(() => new ArenaPlan(1, ArenaObjective.Normal, new ContentId("arena.fixture"),
            ArenaTerrain.Bare, 0, default, entries, Array.Empty<ArenaObjective>(), Array.Empty<ulong>(),
            Array.Empty<ContentId>()));
    }

    [Test]
    public void PairCreditCannotReplaceTheOpeningOrBeLostAtFinish()
    {
        var pair = new ArenaPlan(20, ArenaObjective.DoubleBoss, new ContentId("arena.fixture"), ArenaTerrain.Slabs,
            0, default, new[]
            {
                new ArenaArrival(1, 1, new ContentId("boss.croaker"), ArenaRole.Boss, ArenaSector.East, false, 0, 0, 0),
                new ArenaArrival(2, 1, new ContentId("boss.duneclaw"), ArenaRole.Boss, ArenaSector.West, false, 0, 0, 0)
            }, Array.Empty<ArenaObjective>(), Array.Empty<ulong>(), Array.Empty<ContentId>());
        var build = Build(30, 0, 29, new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>());
        Guid lineage = Guid.NewGuid(), attempt = Guid.NewGuid();
        var hero = new ContentId("character.ranger");
        ArenaStamp Stamp(int revision) => new(lineage, 7, attempt, revision);
        ArenaTotals Totals(int credit, float elapsed = 500) =>
            new(20, 19, 9, 117, 3 + credit, credit, elapsed, 1050, 131, 90 + 40 * credit);
        var opening = new ArenaSnapshot(Stamp(40), hero, -9, ArenaPhase.Opening, Totals(0), pair, build);
        var credit = new ArenaSnapshot(Stamp(41), hero, -9, ArenaPhase.Opening, Totals(1), pair, build);
        Assert.That(credit.CanReplace(opening), Is.True);
        Assert.That(credit.Totals.BaseDue, Is.EqualTo(261));
        Assert.That(new ArenaSnapshot(Stamp(41), hero, -9, ArenaPhase.Opening, Totals(1, 520), pair, build)
            .CanReplace(opening), Is.False);
        Assert.That(new ArenaSnapshot(Stamp(42), hero, -9, ArenaPhase.Terminal, Totals(0),
            outcome: ArenaOutcome.Finish).CanReplace(credit), Is.False);
        Assert.That(new ArenaSnapshot(Stamp(42), hero, -9, ArenaPhase.Terminal, Totals(1),
            outcome: ArenaOutcome.Finish).CanReplace(credit), Is.True);
    }

    [Test]
    public void WideAmountsRemainRecoverableWithoutOverflow()
    {
        var totals = new ArenaTotals(5, 5, 0, 6, 1, 0, 1, 0, long.MaxValue - 1, 1);
        Assert.That(totals.BaseDue, Is.EqualTo(long.MaxValue));
        Assert.Throws<ArgumentException>(() => new ArenaTotals(5, 5, 0, 6, 1, 0, 1, 0, long.MaxValue, 1));
        Assert.Throws<ArgumentException>(() => new ArenaTotals(5, 5, 0, 6, 1, 0, 1, double.NaN, 1, 1));
        Assert.Throws<ArgumentException>(() => new ArenaTotals(4, 3, 0, 6, 1, 1, 1, 0, 1, 1));
    }
}
