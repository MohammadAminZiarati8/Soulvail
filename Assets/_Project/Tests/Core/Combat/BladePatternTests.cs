using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class BladePatternTests
{
    internal const float Window = 0.3125f;
    internal static readonly ContentId Fan = new("skill.bladedancer.fanofblades");
    internal static readonly ContentId Dance = new("skill.bladedancer.dancingblades");

    internal static void Equip(RunSession run, ContentId id, int rank, bool auto = false, float? cooldown = null)
    {
        ActiveSpec active = id == Fan ? new FanOfBlades().Active() : new DancingBlades().Active();
        if (cooldown.HasValue)
            active = new ActiveSpec(cooldown.Value, active.Trigger, active.OnCast);
        Service<SkillRunner>(run, "Skills").Add(new SkillSpec(id, new LocKey("skill.name"), new LocKey("skill.desc"),
            SkillKind.Active, Array.Empty<IEffect>(), active));
        run.SetAutoCast(id, auto);
        for (int i = 2; i <= rank; i++)
            Service<EffectRegistry>(run, "Effects").Apply(id == Fan
                ? new FanOfBladesUpgrade(i) : new DancingBladesUpgrade(i), new object());
    }

    private static CrescentWave[] Shots(RecordingEvents log) =>
        log.Of<CrescentReleased>().Select(e => e.Wave).Where(w => w.Source == CrescentSource.Fan).ToArray();

    [TestCase(1, 5, 1)]
    [TestCase(2, 7, 1)]
    [TestCase(3, 7, 3)]
    [TestCase(4, 14, 3)]
    public void Ranks_EachBladeHasItsOwnBearingClockAndVictims(int rank, int count, int hits)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 4 }, speed: 12f);
        Equip(run, Fan, rank);
        Tick(run, world, 0.01f);
        run.CastSkill(0);
        Tick(run, world, Window);
        Assert.That(log.Single<SkillCast>().Cooldown, Is.EqualTo(7));
        Assert.That(Shots(log).Length, Is.EqualTo(Math.Min(7, count)));
        world.PlayerPosition = Vector3.UnitX;
        Tick(run, world, 0.125f);
        Assert.That(Shots(log).Length, Is.EqualTo(Math.Min(7, count)));
        Tick(run, world, 0.03125f);
        var shots = Shots(log);
        Assert.That(shots.Length, Is.EqualTo(count));
        for (int i = 0; i < shots.Length; i++)
        {
            var w = shots[i];
            Assert.That((w.Speed, w.Range, w.HalfWidth, w.Damage, w.HitLimit), Is.EqualTo((12f, 12f, 0.24f, 12.5f, hits)));
            Assert.That(w.Direction.Length(), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(MathF.Atan2(w.Direction.X, w.Direction.Z) * 180f / MathF.PI,
                Is.EqualTo((i % 7 - Math.Min(7, count) / 2) * 12 + (i >= 7 ? 6 : 0)).Within(0.001f));
            Assert.That(w.Origin, Is.EqualTo(i >= 7 ? Vector3.UnitX : Vector3.Zero));
        }
        Assert.That(shots.Select(w => w.ReleaseId).Distinct().Count(), Is.EqualTo(count));
        Tick(run, world, 0.84375f);
        var left = run.State.InFlightCrescents.ToArray().Where(w => w.Source == CrescentSource.Fan).ToArray();
        Assert.That(left.Length, Is.EqualTo(rank == 4 ? 7 : 0));
        Assert.That(left.All(w => w.Travelled == 10.125f), Is.True);
        Tick(run, world, 0.15625f);
        Assert.That(log.Of<CrescentEnded>().Count(e => e.Wave.Source == CrescentSource.Fan), Is.EqualTo(count));
    }

    [TestCase(1, 1)]
    [TestCase(2, 1)]
    [TestCase(3, 3)]
    [TestCase(4, 3)]
    public void CollinearBodies_OneWallAndOneVictimListPerBlade(int rank, int cap)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 4, Vector3.UnitZ * 5, Vector3.UnitZ * 6, Vector3.UnitZ * 7 });
        Equip(run, Fan, rank);
        world.TraceWaveCover = (a, b, _) => b.X < a.X ? 0f : null;
        Tick(run, world, 0.01f);
        run.CastSkillNow(Fan);
        Tick(run, world, Window);
        var centre = Shots(log).Single(w => w.Direction == Vector3.UnitZ);
        for (int i = 0; i < 80; i++)
            Tick(run, world, 0.01f);
        var hits = log.Of<CrescentHit>().Where(e => e.ReleaseId == centre.ReleaseId).ToArray();
        Assert.That(hits.Select(h => h.EnemyId), Is.EqualTo(Enumerable.Range(1, cap)));
        Assert.That(hits.Sum(h => h.Damage.Applied), Is.EqualTo(cap * 12.5f));
        var ends = log.Of<CrescentEnded>().Where(e => e.Wave.Source == CrescentSource.Fan).ToArray();
        Assert.That(ends.Count(e => e.Reason == CrescentEnd.Cover), Is.EqualTo(Shots(log).Length / 2 - (rank == 4 ? 1 : 0)));
        Assert.That(ends.Any(e => e.Reason == CrescentEnd.Range), Is.True);
    }

    [Test]
    public void PointBlank_AppliesAllFourteenWithNoSignatureOrPassiveCredit()
    {
        var (run, world, log) = Start(new[] { Vector3.Zero }, rate: 0.2f);
        Equip(run, Fan, 4);
        DervishPassiveTests.Rank(run, PlayerStat.PerfectRhythmLimit, 5);
        DervishPassiveTests.Rank(run, PlayerStat.BladeReach, 2);
        Tick(run, world, 0.01f);
        run.CastSkillNow(Fan);
        Tick(run, world, Window);
        Tick(run, world, 0.16f);
        Tick(run, world, 0.2f);
        Assert.That(Shots(log).All(w => w.Range == 12 && float.IsFinite(w.Direction.X)), Is.True);
        Assert.That(log.Of<CrescentHit>().Count(h => h.Source == CrescentSource.Fan), Is.EqualTo(14));
        Assert.That((run.State.FlowPoints, run.State.PerfectRhythmStacks), Is.EqualTo((0, 0)));
    }

    [Test]
    public void Auto_OnlyLegalGroupsAndReaimAtRelease()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitX, Vector3.UnitZ * 6, Vector3.UnitZ * 7, Vector3.UnitZ * 8 });
        Equip(run, Fan, 1, auto: true);
        world.TraceWaveCover = (a, b, width) => width < 0.3f && b.Z > 7 ? 0f : null;
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        world.TraceWaveCover = null;
        Tick(run, world, 0.01f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(log.Single<BladeCastStarted>().Target, Is.EqualTo(Vector3.UnitZ * 6));
        for (int i = 1; i < 4; i++)
            world.Enemies[i].BehindCover = true;
        Tick(run, world, Window);
        Assert.That(Shots(log)[2].Direction, Is.EqualTo(Vector3.UnitX));
    }

    [Test]
    public void Auto_TargetableBossAloneWithinTwelve()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>());
        Equip(run, Fan, 1, auto: true);
        var boss = Service<EnemySystem>(run, "Enemies").SpawnBuriedKingPrototype(Vector3.UnitZ * 13);
        world.AddEnemy() = new EnemySense { Id = boss.Id, Position = Vector3.UnitZ * 13, HasLineOfSight = true };
        Tick(run, world, 0.01f);
        world.Enemies[0].Position = Vector3.UnitZ * 12;
        boss.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        boss.Health.SetExternalInvulnerable(false);
        Tick(run, world, 0.01f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RefusalCostsNothing_LossAfterAcceptanceSpendsOnceAndResumesDraw(bool fan)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2 });
        var id = fan ? Fan : Dance;
        Equip(run, id, 1);
        Learn(run);
        world.TraceWaveCover = (_, _, _) => 0f;
        Tick(run, world, 0.03125f);
        run.CastSkillNow(id);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        world.TraceWaveCover = null;
        Tick(run, world, 0.03125f);
        run.CastSkillNow(id);
        run.CastSkillNow(run.State.SkillIdAt(1));
        Assert.That(run.State.IsSkillReady(1), Is.True);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, Window);
        Assert.That(log.Single<BladeCastEnded>().Released, Is.False);
        Assert.That(run.State.IsSkillReady(0), Is.False);
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 0.09375f);
        Assert.That(log.Single<CrescentReleased>().Wave.Source, Is.EqualTo(CrescentSource.Basic));
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
    }

    [TestCase(true, 7f)]
    [TestCase(false, 10f)]
    public void UpgradesKeepTheDeadlineAndSlotAndRemovalAffectsOnlyTheNextCast(bool fan, float cooldown)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2f });
        var id = fan ? Fan : Dance;
        Equip(run, id, 1);
        var registry = Service<EffectRegistry>(run, "Effects");
        IEffect upgrade = fan ? new FanOfBladesUpgrade(2) : new DancingBladesUpgrade(2);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Tick(run, world, Window);
        registry.Apply(upgrade, this);
        registry.Apply(new ModifySkillCooldown(id, ModifierKind.Flat, -100f), this);
        Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(cooldown * 0.4f).Within(0.001f));
        Tick(run, world, cooldown - Window - 0.0625f);
        run.CastSkill(0);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
        Tick(run, world, 0.0625f);
        run.CastSkill(0);
        Tick(run, world, Window);
        registry.Remove(upgrade, this);
        Assert.That(run.State.ManualSlotAt(0), Is.EqualTo(id));
        Assert.That(run.State.OwnedActiveCount, Is.EqualTo(1));
        if (fan)
            Assert.That(run.State.InFlightCrescents.ToArray().Count(w => w.Source == CrescentSource.Fan), Is.EqualTo(7));
        else
            Assert.That(run.State.Orbit.Count, Is.EqualTo(5));
        Tick(run, world, 4f);
        run.CastSkill(0);
        Tick(run, world, Window);
        Assert.That(log.Of<BladeCastStarted>().Select(e => e.Count),
            Is.EqualTo(fan ? new[] { 5, 7, 5 } : new[] { 3, 5, 3 }));
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(3));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LastTwinAfterBothGestures_OnlyPrimarySpendsAndTriggersFinale(bool fan)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2 },
            hero: Character(flowThreshold: 1, tranceShots: 1));
        Equip(run, fan ? Fan : Dance, fan ? 4 : 3);
        DervishPassiveTests.Rank(run, PlayerStat.GrandFinaleDamage, 1);
        BladedancerPassiveTests.Razor(run, 3);
        BladedancerPassiveTests.Rhythm(run, 3);
        for (int i = 0; i < 5; i++)
            Tick(run, world, 0.125f);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
        run.CastSkill(0);
        Tick(run, world, Window);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
        Tick(run, world, 0.125f);
        Assert.That(run.State.TranceRemaining, Is.Zero);
        Tick(run, world, 0.15625f);
        var shots = log.Of<CrescentReleased>();
        Assert.That(shots.Count(e => e.Wave.Source == CrescentSource.Trance), Is.EqualTo(1));
        Assert.That(shots.Count(e => e.Wave.Source == CrescentSource.Razor), Is.EqualTo(3));
        Assert.That(log.Count<GrandFinaleStarted>(), Is.EqualTo(1));
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(2));
    }

    [Test]
    public void RecastingBothAtTheGestureLimit_RecyclesWithoutAllocation()
    {
        var sink = new RecordingIntents();
        var hero = Character(rate: 20f, speed: 12f);
        var (run, world, _) = Start(new[] { Vector3.UnitZ * 2.85f, Vector3.UnitZ * 3, Vector3.UnitZ * 4 },
            hero: hero, hp: 1000000f, silent: true, intents: sink);
        Equip(run, Fan, 4, auto: true, cooldown: 0.125f);
        Equip(run, Dance, 3, cooldown: 0.125f);
        int peak = 0, summons = 0;
        void Step()
        {
            sink.Clear();
            run.CastSkillNow(Dance);
            run.CastSkillNow(Fan);
            Tick(run, world, 1f / 64f);
            if (run.State.Orbit.Remaining == 4.5f)
                summons++;
            peak = Math.Max(peak, run.State.InFlightCrescents.Length);
        }
        for (int i = 0; i < 1024; i++)
            Step();
        peak = summons = 0;
        AllocationAssert.None(Step, 4096);
        TestContext.WriteLine($"peak={peak}/{CrescentWaveSystem.CapacityFor(hero.Weapon)} summons={summons}");
        Assert.That(peak, Is.InRange(42, CrescentWaveSystem.CapacityFor(hero.Weapon)));
        Assert.That(summons, Is.GreaterThan(4));
    }
}
