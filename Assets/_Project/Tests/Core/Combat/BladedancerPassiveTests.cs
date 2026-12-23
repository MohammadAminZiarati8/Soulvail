using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.DervishPassiveTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class BladedancerPassiveTests
{
    internal static void Mastery(RunSession run, int rank)
    {
        if (rank >= 1)
            Rank(run, PlayerStat.BladeDamage, 0.12f, ModifierKind.PercentAdd);
        if (rank >= 2)
            Rank(run, PlayerStat.FireRate, 0.10f, ModifierKind.PercentAdd);
        if (rank >= 3)
            Rank(run, PlayerStat.BladeExtraHits, 1f);
        if (rank >= 4)
        {
            Rank(run, PlayerStat.BladeWidth, 0.15f, ModifierKind.PercentAdd);
            Rank(run, PlayerStat.BladeReach, 2f);
        }
    }

    internal static void Razor(RunSession run, int rank)
    {
        if (rank >= 1)
            Rank(run, PlayerStat.RazorDamage, 0.25f);
        if (rank >= 2)
            Rank(run, PlayerStat.RazorSides, 1f);
        if (rank >= 3)
        {
            Rank(run, PlayerStat.RazorDamage, 0.1f);
            Rank(run, PlayerStat.RazorHits, 1f);
        }
    }

    internal static void Rhythm(RunSession run, int rank)
    {
        if (rank >= 1)
            Rank(run, PlayerStat.PerfectRhythmLimit, 3f);
        if (rank >= 2)
            Rank(run, PlayerStat.PerfectRhythmLimit, 2f);
        if (rank >= 3)
            Rank(run, PlayerStat.PerfectRhythmBonus, 0.08f);
    }

    internal static void Steps(RunSession run, WorldSnapshot world, int frames, float dt = 0.01f)
    {
        for (int i = 0; i < frames; i++)
            Tick(run, world, dt);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void MasteryAtRelease(int rank)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ }, rate: 1.4f, speed: 12f);
        Mastery(run, rank);
        Steps(run, world, 560);
        Assert.That(run.State.FlowThreshold, Is.EqualTo(5));
        Assert.That(log.Of<TranceStarted>()[0].Shots, Is.EqualTo(3));
        Assert.That(log.Of<CrescentStarted>()[0].SwingSeconds,
            Is.EqualTo(1f / (rank >= 2 ? 1.54f : 1.4f)).Within(1e-5));
        foreach (var e in log.Of<CrescentReleased>())
        {
            var w = e.Wave;
            bool twin = w.Stroke is CrescentStroke.Twin or CrescentStroke.TwinB;
            Assert.That(w.Damage, Is.EqualTo((twin ? 15f : 10f) * (rank > 0 ? 1.12f : 1f)).Within(1e-4));
            Assert.That(w.HitLimit, Is.EqualTo((twin ? 5 : 3) + (rank >= 3 ? 1 : 0)));
            Assert.That(w.HalfWidth, Is.EqualTo((twin ? 1.5f : 1f) * (rank >= 4 ? 1.15f : 1f)));
            Assert.That(w.Range, Is.EqualTo(rank >= 4 ? 14f : 12f));
            Assert.That(w.Speed, Is.EqualTo(12));
        }
    }

    [Test]
    public void ReachChangesAcquisitionFocusAndEligibilityWithoutShorteningExistingFlights()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 14, Vector3.UnitX * 13 }, speed: 12f);
        Tick(run, world, 0.1f);
        Assert.That(log.Count<CrescentStarted>(), Is.Zero);
        var registry = Service<EffectRegistry>(run, "Effects");
        var reach = new ModifyStat(PlayerStat.BladeReach, ModifierKind.Flat, 2f);
        registry.Apply(reach, this);
        Tick(run, world, 0.1f);
        Assert.That(log.Single<CrescentStarted>().Facing, Is.EqualTo(Vector3.UnitX));
        run.FocusTarget(world.Enemies[0].Position);
        Tick(run, world, 0.125f);
        Assert.That(log.Of<TargetChanged>()[^1].IsFocused, Is.True);
        Assert.That(log.Single<CrescentReleased>().Wave.Direction, Is.EqualTo(Vector3.UnitZ));
        Steps(run, world, 20, 0.125f);
        Assert.That(Service<PlayerCombat>(run, "Combat").Targeter.FocusedTargetId, Is.EqualTo(1));
        Assert.That(log.Of<CrescentHit>().All(h => h.EnemyId == 1), Is.True);
        Assert.That(log.Count<CrescentHit>(), Is.Positive);
        Assert.That(log.Of<CrescentEnded>()[0].Wave.Travelled, Is.EqualTo(14));
        int fired = log.Count<CrescentReleased>();
        registry.Remove(reach, this);
        Steps(run, world, 20, 0.125f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(fired));
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(fired));
        Assert.That(Service<PlayerCombat>(run, "Combat").Targeter.HasFocus, Is.False);
        registry.Apply(reach, this);
        Tick(run, world, 0.125f);
        Tick(run, world, 0.125f);
        Assert.That(log.Of<CrescentReleased>()[^1].Wave.Range, Is.EqualTo(14));
    }

    [Test]
    public void WiderCutAndFourthVictimAreRealAndCrosswindKeepsItsOwnGeometry()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ, new Vector3(1.6f, 0, 2),
            Vector3.UnitZ * 3, Vector3.UnitZ * 4, Vector3.UnitZ * 5 });
        Mastery(run, 4);
        Learn(run, 3);
        Steps(run, world, 40);
        Assert.That(log.Of<CrescentHit>().Select(h => h.EnemyId), Is.EqualTo(new[] { 1, 2, 3, 4 }));
        Assert.That(log.Single<CrescentEnded>().Reason, Is.EqualTo(CrescentEnd.HitLimit));
        run.CastSkill(0);
        Tick(run, world, 0.375f);
        var centre = log.Of<CrescentReleased>().Single(e => e.Wave.Source == CrescentSource.CrosswindCentre).Wave;
        Assert.That((centre.Range, centre.Damage, centre.HitLimit), Is.EqualTo((14f, 20f, 5)));
    }

    [TestCase(1, 1)]
    [TestCase(2, 3)]
    [TestCase(3, 3)]
    public void OnlyTwinsEmitIndependentBladesIncludingBothTranceStrokesAndFinale(int rank, int extras)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ, Vector3.UnitZ * 2 });
        Razor(run, rank);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        Steps(run, world, 34, 0.125f);
        var shots = log.Of<CrescentReleased>().Select(e => e.Wave).ToArray();
        Assert.That(shots.Select(w => w.ReleaseId).Distinct().Count(), Is.EqualTo(shots.Length));
        var basics = shots.Where(w => w.Source != CrescentSource.Razor).ToArray();
        Assert.That(basics.Length, Is.EqualTo(9));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(5));
        Assert.That(log.Single<GrandFinaleStarted>().Ring.ReleaseId, Is.EqualTo(basics[7].ReleaseId));
        Assert.That(basics[6].Stroke, Is.EqualTo(CrescentStroke.TwinB));
        Assert.That(basics[8].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(shots.Length, Is.EqualTo(9 + 4 * extras));
        foreach (var i in new[] { 2, 5, 6, 7 })
        {
            var primary = basics[i];
            for (int j = 0; j < extras; j++)
            {
                var blade = shots[primary.ReleaseId + j];
                Assert.That(blade.Source, Is.EqualTo(CrescentSource.Razor));
                Assert.That(blade.Origin, Is.EqualTo(primary.Origin));
                Assert.That(blade.Speed, Is.EqualTo(20f));
                Assert.That(blade.HalfWidth, Is.EqualTo(0.32f));
                Assert.That(blade.Direction.X, Is.EqualTo(j == 0 ? 0f : j == 1 ? -0.241922f : 0.241922f).Within(1e-5));
                Assert.That(blade.Direction.Length(), Is.EqualTo(1f).Within(1e-5));
                Assert.That(blade.Damage, Is.EqualTo(rank < 3 ? 2.5f : 3.5f));
                var victims = log.Of<CrescentHit>().Where(h => h.ReleaseId == blade.ReleaseId).Select(h => h.EnemyId);
                Assert.That(victims, Is.EqualTo(rank < 3 ? new[] { 1 } : new[] { 1, 2 }));
            }
        }
    }

    [Test]
    public void ReapplyThenRemoveAllRanksRestoresBothStrokeTypesAndPreservesForeignSources()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ }, rate: 1.4f, speed: 12f);
        var registry = Service<EffectRegistry>(run, "Effects");
        Rank(run, PlayerStat.FireRate, 0.05f, ModifierKind.PercentAdd);
        var effects = new[]
        {
            new ModifyStat(PlayerStat.BladeDamage, ModifierKind.PercentAdd, 0.12f),
            new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, 0.10f),
            new ModifyStat(PlayerStat.BladeExtraHits, ModifierKind.Flat, 1),
            new ModifyStat(PlayerStat.BladeWidth, ModifierKind.PercentAdd, 0.15f),
            new ModifyStat(PlayerStat.BladeReach, ModifierKind.Flat, 2),
            new ModifyStat(PlayerStat.RazorDamage, ModifierKind.Flat, 0.35f),
            new ModifyStat(PlayerStat.RazorHits, ModifierKind.Flat, 1),
            new ModifyStat(PlayerStat.RazorSides, ModifierKind.Flat, 1),
            new ModifyStat(PlayerStat.PerfectRhythmLimit, ModifierKind.Flat, 5),
            new ModifyStat(PlayerStat.PerfectRhythmBonus, ModifierKind.Flat, 0.08f),
        };
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (var effect in effects)
                registry.Apply(effect, effect);
            Steps(run, world, 550);
            var active = log.Of<CrescentReleased>().Select(e => e.Wave).Where(w => w.Source == CrescentSource.Razor);
            Assert.That(active.Any(), Is.True);
            Assert.That(active.All(w => w.Damage == 3.5f && w.HitLimit == 2), Is.True);
            Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(5));
            Assert.That(Service<PlayerCombat>(run, "Combat").Weapon.FireRate.Value, Is.EqualTo(1.82f).Within(1e-5));
            foreach (var effect in effects)
                registry.Remove(effect, effect);
            log.Clear();
            Steps(run, world, 600);
            Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
            Assert.That(Service<PlayerCombat>(run, "Combat").Weapon.FireRate.Value, Is.EqualTo(1.47f).Within(1e-5));
            var plain = log.Of<CrescentReleased>().Select(e => e.Wave).ToArray();
            Assert.That(plain.Select(w => w.Damage).Distinct(), Is.EquivalentTo(new[] { 10f, 15f }));
            Assert.That(plain.All(w => w.Range == 12 && w.Source != CrescentSource.Razor), Is.True);
            Assert.That(plain.Select(w => w.HalfWidth).Distinct(), Is.EquivalentTo(new[] { 1f, 1.5f }));
            Assert.That(plain.Select(w => w.HitLimit).Distinct(), Is.EquivalentTo(new[] { 3, 5 }));
            log.Clear();
        }
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void MatchedSixtySecondWindow(bool ranked, bool group)
    {
        var bodies = group ? new[] { Vector3.UnitZ * 4, Vector3.UnitZ * 6, Vector3.UnitZ * 8,
            new Vector3(1.5f, 0, 6), new Vector3(-1.5f, 0, 6), Vector3.UnitZ * 10 } : new[] { Vector3.UnitZ * 4 };
        foreach (bool moving in new[] { false, true })
        {
            var (run, world, log) = Start(bodies, hp: 1000000, rate: 1.4f, speed: 12f);
            if (ranked)
            {
                Mastery(run, 4);
                Razor(run, 3);
                Rhythm(run, 3);
            }
            int full = 0, trance = 0;
            for (int i = 0; i < 3600; i++)
            {
                if (moving)
                {
                    float sign = i % 120 < 60 ? 1 : -1;
                    world.MoveInput = Vector2.UnitX * sign;
                    world.PlayerVelocity = Vector3.UnitX * (3.1f * sign);
                    world.PlayerPosition += world.PlayerVelocity / 60;
                }
                Tick(run, world, 1f / 60);
                if (run.State.PerfectRhythmStacks == 5)
                    full++;
                if (run.State.TranceRemaining > 0)
                    trance++;
            }
            var hits = log.Of<CrescentHit>();
            int count = log.Of<CrescentReleased>().Count(e => e.Wave.Source != CrescentSource.Razor);
            float damage = hits.Sum(h => h.Damage.Applied);
            float extra = hits.Where(h => h.Source == CrescentSource.Razor).Sum(h => h.Damage.Applied);
            int success = hits.Count(h => h.FirstHit && h.Source != CrescentSource.Razor);
            Assert.That(success, Is.InRange(count - 2, count));
            Assert.That(full > 0 && extra > 0, Is.EqualTo(ranked));
            TestContext.WriteLine(FormattableString.Invariant(
                $"ranked={ranked} group={group} moving={moving} shots={count} success={success} flow={log.Count<FlowGained>()} tranceFrames={trance} fullFrames={full} damage={damage:F2} razor={extra:F2}"));
        }
    }

    [Test]
    public void SaturatedTranceRecyclesWithStackLossAndCoverWithoutAllocating()
    {
        var sink = new RecordingIntents();
        var hero = Character(rate: 20f, speed: 12f, flowThreshold: 1, tranceShots: 200);
        var (run, world, _) = Start(new[] { Vector3.UnitZ * 2 }, hero: hero, hp: 1000000, silent: true, intents: sink);
        Mastery(run, 4);
        Razor(run, 3);
        Rhythm(run, 3);
        int frame = 0, peak = 0, transitions = 0;
        world.TraceWaveCover = (_, _, _) => frame % 800 < 60 ? 0f : null;
        void Step()
        {
            sink.Clear();
            int before = run.State.PerfectRhythmStacks;
            frame++;
            Tick(run, world, 0.005f);
            if (before != run.State.PerfectRhythmStacks)
                transitions++;
            peak = Math.Max(peak, run.State.InFlightCrescents.Length);
        }
        for (int i = 0; i < 900; i++)
            Step();
        peak = transitions = 0;
        AllocationAssert.None(Step, 8192);
        TestContext.WriteLine($"peak={peak}/{CrescentWaveSystem.CapacityFor(hero.Weapon)} transitions={transitions}");
        Assert.That(transitions, Is.GreaterThan(60));
        Assert.That(peak, Is.InRange(80, 124));
        Assert.That(run.State.InFlightCrescents.Length, Is.Positive);
    }
}
