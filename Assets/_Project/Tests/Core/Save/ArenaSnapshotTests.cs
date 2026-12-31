using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;

namespace Soulvail.Tests.Core.Save;

public sealed class ArenaSnapshotTests
{
    private static readonly ContentId Croaker = new("boss.croaker");
    private static readonly ContentId Dune = new("boss.duneclaw");
    private static readonly ContentId Frog = new("enemy.frog");
    private static readonly ContentId Haste = new("modifier.haste");

    private static ArenaArrival Body(int ordinal, ContentId id, bool elite = false, ArenaRole role = ArenaRole.Required) =>
        new(ordinal, 1, id, role, ArenaSector.West, elite, 0, 4, 70);

    private static ArenaPlan Regular(ArenaBalance.Settings settings, ArenaPlan.Assignment[] assignments,
        ArenaArrival[] rows = null, ContentId[] solos = null, ArenaPlan.PairKey[] pairs = null,
        ContentId[] recent = null, int wave = 26) =>
        new(wave, ArenaObjective.Normal, new ContentId("arena.greybox"), ArenaTerrain.Bare, 0, default,
            rows ?? new[] { Body(1, Frog), Body(2, Frog), Body(3, new ContentId("enemy.bullfrog"), true) },
            Array.Empty<ArenaObjective>(), new ulong[] { 18, 19 }, recent ?? new[] { Croaker },
            selection: new ArenaPlan.Selection(new ArenaBalance(settings, true), solos ?? new[] { Croaker },
                pairs ?? Array.Empty<ArenaPlan.PairKey>(), assignments));

    private static ArenaSnapshot Rest(ArenaPlan plan, float fraction = .15f, float recovered = 4) =>
        new(new ArenaStamp(new Guid(1, 0, 0, new byte[8]), 1, new Guid(2, 0, 0, new byte[8]), 51),
            new ContentId("character.ranger"), 17, ArenaPhase.Rest, new ArenaTotals(25, 25, 0, 80,
                5 + plan.SpentPairs.Count, 0, 120, 900, 190, 175 + plan.SpentPairs.Count * 40),
            plan, Build(1, 0, 0, new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>()), 6,
            recovered: recovered, healFraction: fraction);

    [Test]
    public void CaptureOwnsRowsHistoryCyclesAndOnlyTheSelectedSettings()
    {
        var input = ArenaBalance.Initial();
        var rows = new[] { Body(1, Frog), Body(2, new ContentId("enemy.bullfrog"), true) };
        var assignments = new[] { new ArenaPlan.Assignment(1, Haste) };
        var history = new[] { Croaker };
        var solos = new[] { Dune, Croaker };
        var pairs = new[] { new ArenaPlan.PairKey(Dune, Croaker) };
        var plan = Regular(input, assignments, rows, solos, pairs, history);
        var independent = Regular(input, assignments, rows, new[] { Croaker, Dune },
            new[] { new ArenaPlan.PairKey(Croaker, Dune) }, history);
        rows[0] = default;
        assignments[0] = default;
        history[0] = solos[0] = default;
        pairs[0] = default;
        input.Regular.Rows[5] = default;
        input.Modifiers[1].Eligible[0] = default;
        Assert.True(Rest(plan).Matches(Rest(independent)));
        Assert.AreEqual(Frog, plan.Arrivals[0].Id);
        Assert.AreEqual(Croaker, plan.LastSolo);
        Assert.AreEqual(new[] { Croaker }, plan.RecentFight);
        Assert.AreEqual(new[] { Croaker, Dune }, plan.SpentSolos);
        Assert.AreEqual(Croaker, plan.SpentPairs[0].First);
        Assert.AreEqual(new ArenaPlan.Haste(.15f), plan.Modifiers[0].Effect);
        Assert.AreEqual(new ArenaPlan.RegularRules(1.75f, 1.25f, 1.1f, 1.3f, 1.2f, 2.4f, 1), plan.Regular.Value);
        Assert.Throws<NotSupportedException>(() =>
            ((System.Collections.Generic.IList<ArenaPlan.Modifier>)plan.Modifiers)[0] = default);
        Assert.Throws<NotSupportedException>(() =>
            ((System.Collections.Generic.IList<ContentId>)plan.SpentSolos)[0] = default);
    }

    [Test]
    public void EqualityCoversOnlyUsedRulesAndRejectsChangedRestSuccessors()
    {
        var input = ArenaBalance.Initial();
        var assignments = new[] { new ArenaPlan.Assignment(1, Haste) };
        var rest = Rest(Regular(input, assignments));
        var opening = new ArenaScore(rest).Open(rest.Build);
        Assert.AreSame(rest.Plan, opening.Plan);
        Assert.IsNull(opening.Applied);
        Assert.IsNull(opening.Recovered);
        Assert.True(opening.CanReplace(rest));
        void Changed(ArenaPlan plan)
        {
            Assert.False(rest.Matches(Rest(plan)));
            Assert.False(opening.CanReplace(Rest(plan)));
        }
        Changed(Regular(input, new[] { new ArenaPlan.Assignment(2, Haste) }));
        Changed(Regular(input, new[] { new ArenaPlan.Assignment(1, new ContentId("modifier.armored")) }));
        Changed(Regular(input with { Effects = input.Effects with { HasteMove = 12 } }, assignments));
        Changed(Regular(input with { EliteCeiling = 3 }, assignments));
        Changed(Regular(input with { CombinedMovePercent = 25 }, assignments));
        Changed(Regular(input with { Timing = input.Timing with { RegularWarningSeconds = 2 } }, assignments));
        Changed(Regular(input with { Timing = input.Timing with { RegularRestSeconds = 3 } }, assignments));
        Changed(Regular(input, assignments, solos: new[] { Croaker, Dune }));
        Changed(Regular(input, assignments, pairs: new[] { new ArenaPlan.PairKey(Croaker, Dune) }));
        Assert.False(rest.Matches(Rest(rest.Plan, .11f)));
        Assert.False(rest.Matches(Rest(rest.Plan, recovered: 3)));
        var unrelated = input with
        {
            Effects = input.Effects with { ArmorReduction = 21 },
            BossHealPercent = 9,
            PairChancePercent = 0,
            Timing = input.Timing with { BossRestSeconds = 10 }
        };
        Assert.True(rest.Matches(Rest(Regular(unrelated, assignments))));
    }

    [TestCase("armored", "frog", typeof(ArenaPlan.Armored))]
    [TestCase("shielded", "frog", typeof(ArenaPlan.Shielded))]
    [TestCase("haste", "frog", typeof(ArenaPlan.Haste))]
    [TestCase("berserker", "frog", typeof(ArenaPlan.Berserker))]
    [TestCase("regeneration", "bullfrog", typeof(ArenaPlan.Regeneration))]
    [TestCase("commander", "frog", typeof(ArenaPlan.Commander))]
    [TestCase("enraged", "frog", typeof(ArenaPlan.Enraged))]
    [TestCase("explosive", "frog", typeof(ArenaPlan.Explosive))]
    public void OnlyTheAssignedPayloadIsRetained(string name, string body, Type effect)
    {
        var id = new ContentId("modifier." + name);
        var plan = Regular(ArenaBalance.Initial(), new[] { new ArenaPlan.Assignment(1, id) },
            new[] { Body(1, new ContentId("enemy." + body)) });
        Assert.AreEqual(1, plan.Modifiers.Count);
        Assert.AreEqual(id, plan.Modifiers[0].Id);
        Assert.AreEqual(effect, plan.Modifiers[0].Effect.GetType());
        Assert.IsEmpty(plan.Appointments);
        Assert.IsNull(plan.Pair);
    }

    [Test]
    public void LegacyPrefixRetainsOrderedRowsOldEliteCeilingAndIndependentArrays()
    {
        var rows = new[] { Body(1, Frog), Body(2, new ContentId("enemy.bullfrog"), true) };
        var bag = new[] { ArenaObjective.Horde, ArenaObjective.Ambush };
        var signatures = new ulong[] { 15, 16 };
        ArenaPlan Capture() => new(26, ArenaObjective.Normal, new ContentId("arena.greybox"), ArenaTerrain.Bare,
            0, default, rows, bag, signatures, Array.Empty<ContentId>());
        var plan = Capture();
        Assert.True(plan.IsLegacy);
        Assert.AreEqual(1.35f, plan.Regular.Value.HpFactor);
        Assert.AreEqual(1.5f, plan.Regular.Value.EliteCeiling);
        Assert.IsEmpty(plan.SpentSolos);
        Assert.IsEmpty(plan.RecentFight);
        Array.Reverse(bag);
        Assert.False(Rest(plan).Matches(Rest(Capture())));
        Array.Reverse(bag);
        Array.Reverse(signatures);
        Assert.False(Rest(plan).Matches(Rest(Capture())));
        Array.Reverse(signatures);
        rows[0] = Body(1, new ContentId("enemy.bullfrog"), true);
        rows[1] = Body(2, Frog);
        Assert.False(Rest(plan).Matches(Rest(Capture())));
        Assert.AreEqual(Frog, plan.Arrivals[0].Id);
        Assert.AreEqual(new ulong[] { 15, 16 }, plan.Signatures);
        Assert.AreEqual(ArenaObjective.Horde, plan.Bag[0]);
    }

    [Test]
    public void RejectsMalformedAssignmentsCyclesAndHistory()
    {
        var input = ArenaBalance.Initial();
        var key = new ArenaPlan.PairKey(Croaker, Dune);
        var empty = Array.Empty<ArenaPlan.Assignment>();
        var first = new ArenaPlan.Assignment(1, Haste);
        foreach (var ordinal in new[] { -1, 0, 3, 4, int.MaxValue })
            Assert.Throws<ArgumentException>(() => Regular(input, new[] { first with { Ordinal = ordinal } }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first }, wave: 9));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first, first }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first with { Ordinal = 2 }, first }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first, first with { Ordinal = 2 } }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first with { Modifier = default } }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first with { Modifier = new ContentId("modifier.unknown") } }));
        Assert.Throws<ArgumentException>(() => Regular(input, new[] { first }, new[] { Body(1, new ContentId("enemy.shaman")) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, new[] { Body(2, Frog), Body(1, Frog) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, new[] { Body(1, Frog), Body(1, Frog) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, new[] { default(ArenaArrival) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, new[] { Body(1, Frog, role: ArenaRole.Support) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, new[]
        {
            new ArenaArrival(1, 1, Frog, ArenaRole.Required, ArenaSector.West, false, 0, 173, 1)
        }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, solos: new[] { Dune }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, solos: new[] { Croaker, Croaker }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, solos: new[] { Croaker, new ContentId("boss.apex") }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, solos: new ContentId[11]));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, pairs: new ArenaPlan.PairKey[13]));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, pairs: new[] { key, new ArenaPlan.PairKey(Dune, Croaker) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, pairs: new[] { default(ArenaPlan.PairKey) }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, recent: new[] { Croaker, Dune }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, recent: new[] { Croaker, Croaker, Croaker }));
        Assert.Throws<ArgumentException>(() => Regular(input, empty, recent: new[] { Croaker, Croaker, Dune }));
        Assert.Throws<ArgumentException>(() => new ArenaPlan.PairKey(Croaker, Croaker));
        Assert.Throws<ArgumentException>(() => new ArenaPlan.PairKey(Croaker, default));
        var plan = Regular(input, empty);
        foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, -.1f, 1.1f, 0 })
            Assert.Throws<ArgumentException>(() => Rest(plan, invalid));
    }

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
