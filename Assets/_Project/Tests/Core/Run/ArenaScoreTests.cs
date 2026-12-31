using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Run;

public sealed class ArenaScoreTests
{
    private static readonly ContentId Hero = new("character.ranger");
    private static readonly ArenaBuild Build = new(Vector2.Zero, Vector2.UnitX, Vector2.Zero, 50, 0,
        1, 0, 0, default, Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots],
        Array.Empty<ContentId>(), Array.Empty<ContentId>());

    private static ArenaPlan Plan(int wave, bool pair = false)
    {
        bool boss = wave % 5 == 0;
        var arrivals = new ArenaArrival[pair ? 2 : 1];
        for (int i = 0; i < arrivals.Length; i++)
            arrivals[i] = new ArenaArrival(i + 1, 1, new ContentId(boss
                ? i == 0 ? "boss.croaker" : "boss.duneclaw" : "enemy.frog"),
                boss ? ArenaRole.Boss : ArenaRole.Required, ArenaSector.North, false, 0, 0, 0);
        return new ArenaPlan(wave, pair ? ArenaObjective.DoubleBoss :
            boss ? ArenaObjective.Boss : ArenaObjective.Normal, new ContentId("arena.fixture"),
            ArenaTerrain.Bare, 0, default, arrivals, Array.Empty<ArenaObjective>(),
            Array.Empty<ulong>(), Array.Empty<ContentId>());
    }

    private static ArenaPlan PairPlan(ArenaBalance.Settings settings, bool reverse = false, int wave = 20,
        bool changeHistory = false, bool extraSolo = false)
    {
        var croaker = new ContentId("boss.croaker");
        var dune = new ContentId("boss.duneclaw");
        var a = reverse ? dune : croaker;
        var b = reverse ? croaker : dune;
        var pair = new ArenaPlan.PairKey(a, b);
        var selection = new ArenaPlan.Selection(new ArenaBalance(settings, true),
            extraSolo ? new[] { croaker, dune } : new[] { croaker }, new[] { pair }, Array.Empty<ArenaPlan.Assignment>());
        return new ArenaPlan(wave, wave == 20 ? ArenaObjective.DoubleBoss : ArenaObjective.Normal,
            new ContentId("arena.greybox"), wave == 20 ? ArenaTerrain.Slabs : ArenaTerrain.Bare, 0, default,
            wave == 20 ? new[]
            {
                new ArenaArrival(1, 1, a, ArenaRole.Boss, ArenaSector.Centre, false, 0, 40, 1),
                new ArenaArrival(2, 1, b, ArenaRole.Boss, ArenaSector.Centre, false, 0, 40, 1)
            } : Plan(wave).Arrivals, Array.Empty<ArenaObjective>(), new ulong[] { 5, 6 },
            changeHistory ? new[] { croaker, b, a } : new[] { croaker, a, b }, selection: selection);
    }

    [TestCase(true, 1), TestCase(true, 2), TestCase(false, 1), TestCase(false, 2)]
    public void FrozenPairSurvivesReversedCreditAndKeepsItsOwnAppliedTerms(bool reverse, int first)
    {
        var input = ArenaBalance.Initial();
        input.BossHealPercent = 11;
        input.Timing = input.Timing with { BossRestSeconds = 7, HandoffSeconds = 1.35f, GatherSeconds = 1.5f };
        var rest19 = Through(19);
        var plan = PairPlan(input, reverse);
        var opening = new ArenaSnapshot(new ArenaStamp(rest19.Stamp.Lineage, 1, rest19.Stamp.AttemptId, 40),
            Hero, 17, ArenaPhase.Opening, new ArenaTotals(20, 19, 14, 19, 3, 0, 190, 0, 131, 90), plan, Build);
        Assert.AreEqual(221, opening.Totals.BaseDue);
        Assert.AreEqual(plan.Arrivals[0].Id, plan.Appointments[0].Id);
        Assert.AreEqual(plan.Arrivals[1].Id, plan.Appointments[1].Id);
        Assert.AreEqual(new ArenaBalance.Bonuses(.75f, .15f, .15f), plan.Appointments[0].Bonuses);
        Assert.AreEqual(2.4f, plan.Pair.Value.WarningSeconds, .00001);
        Assert.IsNull(plan.Regular);
        var score = new ArenaScore(opening);
        score.Kill(20, first);
        var journal = score.Journal().Value;
        Assert.AreSame(plan, journal.Plan);
        Assert.AreEqual(261, journal.Totals.BaseDue);
        ArenaSnapshot WithPlan(ArenaPlan replacement) =>
            new(journal.Stamp, Hero, 17, ArenaPhase.Opening, journal.Totals, replacement, Build);
        Assert.True(journal.Matches(WithPlan(PairPlan(input, reverse))));
        Assert.Throws<ArgumentException>(() => PairPlan(input, reverse, changeHistory: true));
        void Reject(ArenaPlan replacement)
        {
            var changed = WithPlan(replacement);
            Assert.False(changed.Matches(journal));
            Assert.False(changed.CanReplace(opening));
        }
        Reject(PairPlan(input, !reverse));
        Reject(PairPlan(input, reverse, extraSolo: true));
        Reject(PairPlan(input with { BossHealPercent = 12 }, reverse));
        Reject(PairPlan(input with { PairedHpPercent = 61 }, reverse));
        Reject(PairPlan(input with { Timing = input.Timing with { GatherSeconds = 1.6f } }, reverse));
        Reject(PairPlan(input with { Timing = input.Timing with { HandoffSeconds = 1.45f } }, reverse));
        Reject(PairPlan(input with { Timing = input.Timing with { RingRadiusMetres = 6.2f } }, reverse));
        Reject(PairPlan(input with { Timing = input.Timing with { BossWarningSeconds = 1.7f } }, reverse));
        var disabled = ArenaBalance.Initial();
        disabled.Solos[1] = disabled.Solos[1] with { Gate = new ArenaBalance.Gate(false, 25, 0) };
        disabled.Pairs[0] = disabled.Pairs[0] with { Gate = new ArenaBalance.Gate(false, 30, 0) };
        Assert.True(journal.Matches(WithPlan(PairPlan(disabled with
        {
            Timing = input.Timing,
            BossHealPercent = 11
        }, reverse))));
        input.Solos[0].RepeatAttacks[0] = default;
        Assert.AreEqual(2, journal.Plan.RepeatAttacks.Count);
        Assert.That(journal.Plan.RepeatAttacks, Does.Contain(new ContentId("attack.croaker.slam")));
        var edited = ArenaBalance.Initial();
        edited.Solos[0] = edited.Solos[0] with { RepeatAttacks = Array.Empty<ContentId>() };
        Reject(PairPlan(edited with { Timing = input.Timing, BossHealPercent = 11 }, reverse));

        var next = PairPlan(edited, reverse, 21);
        var replay = new ArenaScore(journal);
        replay.Kill(20, 3 - first);
        Assert.IsNull(replay.Journal());
        Assert.AreEqual(261, replay.Totals.BaseDue);
        Assert.Throws<InvalidOperationException>(() => replay.Clear(next, Build, 7, 5));
        replay.Kill(20, first);
        Assert.Throws<InvalidOperationException>(() => replay.Clear(next, Build, 6, 5));
        Assert.Throws<InvalidOperationException>(() => replay.Clear(PairPlan(edited, !reverse, 21), Build, 7, 5));
        Assert.Throws<InvalidOperationException>(() => replay.Clear(PairPlan(edited, reverse, 21, extraSolo: true), Build, 7, 5));
        var rest = replay.Clear(next, Build, 7, 5);
        Assert.AreEqual(310, rest.Totals.BaseDue);
        Assert.AreEqual(new ArenaPlan.ClearTerms(7, .11f), rest.Applied.Value);
        Assert.AreEqual(5, rest.Recovered);
        Assert.AreEqual(new ArenaPlan.ClearTerms(2.5f, 0), rest.Plan.Terms);
        Assert.False(new ArenaSnapshot(rest.Stamp, Hero, 17, ArenaPhase.Rest, rest.Totals, next, Build,
            7, recovered: 5, healFraction: .15f).CanReplace(journal));
        var resumed = new ArenaScore(rest).Open(Build);
        Assert.AreSame(next, resumed.Plan);
        Assert.IsNull(resumed.Applied);
        Assert.IsNull(resumed.Recovered);
        var terminal = new ArenaScore(resumed).End(false, true);
        Assert.IsNull(terminal.Plan);
        Assert.IsNull(terminal.Build);
        Assert.IsNull(terminal.Applied);
        Assert.AreEqual(310, terminal.Totals.BaseDue);
        Assert.True(ArenaRewards.Valid(terminal));
    }

    private static ArenaSnapshot Through(int cleared, bool pair = false)
    {
        var progress = new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(Hero, 14) });
        var slot = ArenaScore.Prepare(progress, Guid.NewGuid(), Hero, 17, Plan(1), Build);
        for (int i = 1; i <= cleared; i++)
        {
            var score = new ArenaScore(new ArenaScore(slot).Open(Build));
            score.Advance(10, false);
            score.Kill(i, 1);
            if (i == 20 && pair)
                score.Kill(i, 2);
            slot = score.Clear(Plan(i + 1, pair && i == 19), Build, 2.5f);
        }
        return slot;
    }

    [TestCase(1, 5, 25), TestCase(5, 5, 25), TestCase(6, 6, 30), TestCase(10, 6, 30)]
    [TestCase(11, 8, 35), TestCase(15, 8, 35), TestCase(16, 9, 40), TestCase(20, 9, 40)]
    [TestCase(21, 10, 45), TestCase(25, 10, 45), TestCase(26, 10, 50), TestCase(30, 10, 50)]
    [TestCase(31, 10, 50), TestCase(1000, 10, 50), TestCase(int.MaxValue, 10, 50)]
    public void WholeRates(int wave, int clear, int boss)
    {
        Assert.That(ArenaRewards.Clear(wave), Is.EqualTo(clear));
        Assert.That(ArenaRewards.Boss(wave), Is.EqualTo(boss));
    }

    [TestCase(-1), TestCase(0)]
    public void NoRateBeforeAdmission(int wave)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ArenaRewards.Clear(wave));
        Assert.Throws<ArgumentOutOfRangeException>(() => ArenaRewards.Boss(wave));
        var prepared = new ArenaScore(Through(0));
        Assert.That(prepared.Totals.Reached, Is.Zero);
        Assert.Throws<InvalidOperationException>(() => prepared.End(false, true));
    }

    [TestCase(1, 5), TestCase(4, 20), TestCase(5, 50), TestCase(10, 110), TestCase(12, 126)]
    [TestCase(15, 185), TestCase(19, 221), TestCase(20, 310), TestCase(25, 405), TestCase(30, 505)]
    [TestCase(1000, 19905)]
    public void ExampleAAndLaterBlocks(int cleared, long expected)
    {
        var rest = Through(cleared, true);
        Assert.That(rest.Plan.Wave, Is.EqualTo(cleared + 1));
        var result = new ArenaScore(rest).End(false, true).Totals;
        Assert.That((result.Reached, result.Cleared, result.PreviousBest), Is.EqualTo((cleared, cleared, 14)));
        Assert.That(result.BaseDue, Is.EqualTo(expected));
        Assert.That(result.Kills, Is.EqualTo(cleared + (cleared >= 20 ? 1 : 0)));
        Assert.That(result.Elapsed, Is.EqualTo(cleared * 10));
    }

    [TestCase(20)]
    [TestCase(25)]
    public void EveryOpeningAndExitKeepsItsOwnEarnedRates(int firstPair)
    {
        int[] clears = { 5, 6, 8, 9, 10 };
        int[] bosses = { 25, 30, 35, 40, 45, 50 };
        bool Pair(int w) => w >= firstPair && (w - firstPair) % 10 == 0;
        var slot = Through(0);
        long due = 0;
        for (int w = 1; w <= 100; w++)
        {
            var opening = new ArenaScore(slot).Open(Build);
            var attempt = new ArenaScore(opening);
            attempt.Advance(3600, false);
            attempt.Advance(3600, true);
            Assert.AreEqual(due, attempt.End(true, false).Totals.BaseDue, $"death at {w}");
            Assert.AreEqual(due, new ArenaScore(opening).End(false, true).Totals.BaseDue, $"finish at {w}");
            var live = new ArenaScore(opening);
            live.Advance(30, false);
            Assert.True(live.Kill(w, 1));
            int band = (w - 1) / 5;
            if (w % 5 == 0)
                due += bosses[Math.Min(5, band)];
            if (Pair(w))
            {
                var journal = live.Journal().Value;
                Assert.AreEqual(due, new ArenaScore(journal).End(true, false).Totals.BaseDue);
                live = new ArenaScore(journal);
                Assert.True(live.Kill(w, 2));
                Assert.AreEqual(due, live.Totals.BaseDue);
                Assert.True(live.Kill(w, 1));
                due += bosses[Math.Min(5, band)];
            }
            slot = live.Clear(Plan(w + 1, Pair(w + 1)), Build, w % 5 == 0 ? 6 : 2.5f);
            due += clears[Math.Min(4, band)];
            Assert.AreEqual(due, new ArenaScore(slot).End(false, true).Totals.BaseDue, $"rest after {w}");
            Assert.True(ArenaRewards.Valid(slot), $"restore after {w}");
        }
    }

    [Test]
    public void ExampleBSolo() => Assert.That(Through(20).Totals.BaseDue, Is.EqualTo(270));

    [Test]
    public void ExampleBPartialPair([Values] bool death, [Values] bool swapped)
    {
        var score = new ArenaScore(new ArenaScore(Through(19, true)).Open(Build));
        int ordinal = swapped ? 2 : 1;
        Assert.That(score.Kill(20, ordinal), Is.True);
        Assert.That(score.Kill(20, ordinal), Is.False);
        Assert.Throws<InvalidOperationException>(() => score.Clear(Plan(21), Build, 1));
        var result = score.End(death, true);
        Assert.That(result.Outcome, Is.EqualTo(death ? ArenaOutcome.Death : ArenaOutcome.Finish));
        Assert.That((result.Totals.Reached, result.Totals.Cleared, result.Totals.Bosses),
            Is.EqualTo((20, 19, 4)));
        Assert.That((result.Totals.Kills, result.Totals.ClearShards, result.Totals.BossShards,
            result.Totals.BaseDue), Is.EqualTo((20L, 131L, 130L, 261L)));
        Assert.That(score.End(!death, true), Is.EqualTo(result));
        Assert.That(score.Kill(20, 3 - ordinal), Is.False);
    }

    [Test]
    public void OppositeFirstKillAcrossReplayCannotStack([Values] bool swapped)
    {
        var score = new ArenaScore(new ArenaScore(Through(19, true)).Open(Build));
        int first = swapped ? 1 : 2;
        score.Advance(14, false);
        score.Damage(10, 9, true);
        score.Kill(20, first);
        var journal = score.Journal().Value;
        Assert.That(score.Journal(), Is.Null);
        Assert.That((journal.Totals.Kills, journal.Totals.Damage, journal.Totals.Elapsed),
            Is.EqualTo((19L, 0d, 190f)));
        Assert.That(new ArenaScore(journal).End(false, true).Totals.BaseDue, Is.EqualTo(261));
        var replay = new ArenaScore(journal);
        replay.Kill(20, 3 - first);
        Assert.That(replay.Journal(), Is.Null);
        Assert.That(replay.Totals.BaseDue, Is.EqualTo(261));
        Assert.Throws<InvalidOperationException>(() => replay.Clear(Plan(21), Build, 1));
        replay.Kill(20, first);
        var lethal = replay.End(true, false);
        Assert.That(lethal.Totals.BaseDue, Is.EqualTo(301));
        Assert.That(lethal.Totals.Cleared, Is.EqualTo(19));
        Assert.Throws<InvalidOperationException>(() => replay.Clear(Plan(21), Build, 1));
        score.Kill(20, 3 - first);
        Assert.That(score.Clear(Plan(21), Build, 1).Totals.BaseDue, Is.EqualTo(310));
    }

    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void AlternatingOrdinalsRequireBothInOnePass(int first, bool alternate)
    {
        var opening = new ArenaScore(Through(19, true)).Open(Build);
        var score = new ArenaScore(opening);
        Assert.IsTrue(score.Kill(20, first));
        var journal = score.Journal().Value;
        Assert.AreEqual(opening.Totals.Kills, journal.Totals.Kills);
        for (int i = 0; i < 10; i++)
        {
            score = new ArenaScore(journal);
            if (alternate)
                first = 3 - first;
            score.Advance(100, true);
            Assert.AreEqual(opening.Totals.Elapsed, score.Totals.Elapsed);
            Assert.IsFalse(score.Kill(19, first));
            Assert.IsFalse(score.Kill(20, 3));
            Assert.IsFalse(score.Kill(20, first, cleanup: true));
            Assert.IsTrue(score.Kill(20, first));
            Assert.IsFalse(score.Kill(20, first));
            Assert.IsNull(score.Journal());
            Assert.AreEqual((1, 261L, opening.Totals.Kills + 1),
                (score.Totals.WaveBossCredits, score.Totals.BaseDue, score.Totals.Kills));
        }
        Assert.IsTrue(score.Kill(20, 3 - first));
        var terminal = score.End(true, true);
        Assert.AreEqual((ArenaOutcome.Death, 2, 19, 301L), (terminal.Outcome,
            terminal.Totals.WaveBossCredits, terminal.Totals.Cleared, terminal.Totals.BaseDue));
        Assert.IsFalse(score.Kill(20, first));
        Assert.IsTrue(score.End(false, true).Matches(terminal));
    }

    [Test]
    public void ExampleCRestAndReplayDiscardInterruptedFacts()
    {
        var rest = new ArenaScore(Through(5));
        rest.Advance(2, false);
        rest.Advance(100, true);
        var opening = rest.Open(Build);
        var lost = new ArenaScore(opening);
        lost.Damage(50, 10, true);
        lost.Kill(6, 1);
        lost.Advance(15, false);
        var replay = new ArenaScore(opening);
        replay.Advance(1.25f, false);
        var result = replay.End(true, false).Totals;
        Assert.That((result.Reached, result.Cleared, result.Kills, result.Bosses, result.BaseDue),
            Is.EqualTo((6, 5, 5L, 1, 50L)));
        Assert.That((result.Elapsed, result.Damage), Is.EqualTo((53.25f, 0d)));
    }

    [Test]
    public void FriendlyAssistsAndOneKillOnly()
    {
        var score = new ArenaScore(new ArenaScore(Through(0)).Open(Build));
        Assert.Throws<InvalidOperationException>(() => score.End(false, false));
        Assert.Throws<InvalidOperationException>(() => score.Clear(Plan(2), Build, 1));
        score.Damage(5, 10, false);
        score.Damage(4, 5, true, true);
        score.Damage(2.5, 5, true);
        score.Damage(150, 2.5, true);
        Assert.That(score.Kill(1, 1, true) || score.Kill(2, 1) || score.Kill(1, 2), Is.False);
        Assert.That(score.Kill(1, 1), Is.True);
        AllocationAssert.None(() =>
        {
            score.Kill(1, 1);
            score.Advance(1, true);
            score.Damage(1, 0, true);
        });
        var t = score.End(true, false).Totals;
        Assert.That((t.Kills, t.Damage, t.Elapsed, t.BaseDue), Is.EqualTo((1L, 5d, 0f, 0L)));
    }

    [Test]
    public void InvalidAndOverflowFactsLeavePriorCounters()
    {
        var opening = new ArenaScore(Through(0)).Open(Build);
        var t = new ArenaTotals(1, 0, 14, long.MaxValue, 0, 0, float.MaxValue, double.MaxValue, 0, 0);
        var score = new ArenaScore(new ArenaSnapshot(opening.Stamp, Hero, 17, ArenaPhase.Opening,
            t, opening.Plan, Build));
        Assert.Throws<OverflowException>(() => score.Kill(1, 1));
        Assert.Throws<OverflowException>(() => score.Damage(double.MaxValue, double.MaxValue, true));
        Assert.Throws<OverflowException>(() => score.Advance(float.MaxValue, false));
        Assert.Throws<ArgumentOutOfRangeException>(() => score.Damage(double.NaN, 1, true));
        Assert.Throws<ArgumentOutOfRangeException>(() => score.Advance(-1, false));
        Assert.That(score.Totals, Is.EqualTo(t));
    }
}
