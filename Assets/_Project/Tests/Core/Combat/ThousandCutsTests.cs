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
using static Soulvail.Tests.Core.Combat.BladePatternTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class ThousandCutsTests
{
    private static readonly ContentId Id = new("skill.bladedancer.thousandcuts");
    private static Vector3 At(float z) => Vector3.UnitZ * z;

    private static void LearnCuts(RunSession run, int rank, bool auto = false, float? cooldown = null)
    {
        var spec = new ThousandCuts().Active();
        Service<SkillRunner>(run, "Skills").Add(new SkillSpec(Id, new LocKey("skill.name"), new LocKey("skill.desc"),
            SkillKind.Active, Array.Empty<IEffect>(), new ActiveSpec(cooldown ?? spec.Cooldown, spec.Trigger, spec.OnCast)));
        run.SetAutoCast(Id, auto);
        for (int i = 2; i <= rank; i++)
            Service<EffectRegistry>(run, "Effects").Apply(new ThousandCutsUpgrade(i), new object());
    }

    [TestCase(1, 8, 3f)]
    [TestCase(2, 12, 4.5f)]
    [TestCase(3, 13, 4.5f)]
    public void IsolatedBoss_AllBearingsAndOneHeavyHitDespiteLateTicks(int rank, int total, float radius)
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), rate: 0.1f);
        var boss = Service<EnemySystem>(run, "Enemies").SpawnBuriedKingPrototype(At(13));
        boss.Health.MaxHp.Base = 10000;
        boss.Health.Heal(10000);
        world.AddEnemy() = new EnemySense { Id = boss.Id, Position = At(13), HasLineOfSight = true };
        LearnCuts(run, rank, auto: true);
        Tick(run, world, 0.01f);
        world.Enemies[0].Position = At(12);
        boss.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        boss.Health.SetExternalInvulnerable(false);
        Tick(run, world, 0.01f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(log.Single<SkillCast>().Cooldown, Is.EqualTo(16f));
        Assert.That(log.Single<BladeCastStarted>().Radius, Is.EqualTo(radius));
        Tick(run, world, Window);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(1));
        Tick(run, world, 0.94f);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(Math.Min(total, 12)));
        Tick(run, world, 0.2f);
        var blows = log.Of<BladeCut>();
        Assert.That(blows.Select(e => e.Index), Is.EqualTo(Enumerable.Range(0, total)));
        Assert.That(blows.Select(e => e.Direction).Distinct().Count(), Is.EqualTo(total));
        Assert.That(blows.All(e => e.EnemyId == boss.Id && Math.Abs(e.Direction.Length() - 1f) < 0.001f), Is.True);
        Assert.That(blows.Count(e => e.Finisher), Is.EqualTo(rank == 3 ? 1 : 0));
        Assert.That(blows.All(e => e.Damage.Applied == (e.Finisher ? 45f : 8.5f)), Is.True);
        Assert.That((run.State.FlowPoints, run.State.PerfectRhythmStacks), Is.EqualTo((0, 0)));
    }

    [TestCase(1, 3f)]
    [TestCase(2, 4.5f)]
    [TestCase(3, 4.5f)]
    public void Auto_NeedsFiveInsideTheRankedAreaAndCyclesStableIds(int rank, float radius)
    {
        var (run, world, log) = Start(new[] { At(6), At(6), At(6 - radius), At(6), At(6 + radius + 0.01f) });
        LearnCuts(run, rank, auto: true);
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        world.Enemies[4].Position = At(6 + radius);
        Tick(run, world, 0.01f);
        Assert.That(log.Single<BladeCastStarted>().Target, Is.EqualTo(At(6)));
        Tick(run, world, Window + 1f);
        Assert.That(log.Of<BladeCut>().Select(c => c.EnemyId),
            Is.EqualTo(Enumerable.Range(0, rank == 1 ? 8 : 12).Select(i => i % 5 + 1)
                .Concat(rank == 3 ? new[] { 1 } : Array.Empty<int>())));
    }

    [Test]
    public void LiveField_EmptyBeatsAreLostAndEntrantsCanReplaceInvalidTargets()
    {
        var (run, world, log) = Start(new[] { At(8), At(8), At(8) }, rate: 0.1f);
        LearnCuts(run, 3);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Tick(run, world, Window);
        var enemies = Service<EnemySystem>(run, "Enemies").Registry.Alive;
        enemies[0].Health.SetExternalInvulnerable(true);
        world.Enemies[1].Position = At(12.1f); // Inside field but outside weapon reach.
        world.Enemies[2].Position = At(3.49f);
        Tick(run, world, 0.16f);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(1));
        world.PlayerPosition = At(1);
        Tick(run, world, 0.075f);
        world.TraceWaveCover = (_, _, _) => 0f;
        Tick(run, world, 0.075f);
        world.TraceWaveCover = null;
        world.Enemies[1].BehindCover = true;
        world.Enemies[2].Position = At(3.5f);
        Tick(run, world, 0.075f);
        Assert.That(log.Of<BladeCut>().Select(e => (e.Index, e.EnemyId)),
            Is.EqualTo(new[] { (0, 1), (3, 2), (5, 3) }));
        world.PlayerPosition = At(-11);
        Tick(run, world, 0.7f);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(3));
    }

    [Test]
    public void AirborneHiddenVulture_DoesNotCountForAutoOrAcceptATap()
    {
        var bird = new EnemySpec(Enemy, new LocKey("enemy.bird"), 100f,
            0f, 6, 14, 31f, false, 0f, 1f, 0f, 0f, 40f, EnemyBehaviourKind.Vulture,
            dive: new DiveSpec(7f, 4f, 6f, 4f, 6f, 1f, 10f, 0.6f, 0.4f, 14f, 2f, 0.6f));
        var (run, world, log) = Start(Enumerable.Repeat(At(6), 5).ToArray(), body: bird);
        LearnCuts(run, 3, auto: true);
        Tick(run, world, 0.01f);
        Assert.That(Service<EnemySystem>(run, "Enemies").Registry.Alive[0].IsVulnerable, Is.False);
        run.SetAutoCast(Id, false);
        run.CastSkill(0);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        Assert.That(run.State.IsSkillReady(0), Is.True);
    }

    [Test]
    public void FrontGuard_RejectsTapEvenWhenOnlyTheAimFlagRemains()
    {
        var body = new EnemySpec(Enemy, new LocKey("enemy.bulwark"), 90f, 1.6f, 3, 14, 42f, false,
            16f, 1.6f, 0.7f, 1.5f, 30f, EnemyBehaviourKind.Bulwark, bulwark: new BulwarkSpec(60f, 75f, 45f));
        var (run, world, log) = Start(new[] { At(5) }, body: body);
        Tick(run, world, 0.05f);
        LearnCuts(run, 3);
        Tick(run, world, 0.05f);
        var guard = Service<EnemySystem>(run, "Enemies").Registry.Alive[0];
        Assert.That(guard.IsVulnerable, Is.False);
        run.CastSkill(0);
        guard.Health.SetExternalInvulnerable(false);
        run.CastSkillNow(Id);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        Assert.That(run.State.IsSkillReady(0), Is.True);
    }

    [Test]
    public void GrantedShieldAndPhase_NoMakeupOrSecondCastBeforeTheX()
    {
        var (run, world, log) = Start(new[] { At(4) }, rate: 0.1f);
        LearnCuts(run, 3, cooldown: 0.125f);
        var target = Service<EnemySystem>(run, "Enemies").Registry.Alive[0];
        target.Health.GrantShield(10f, this);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Tick(run, world, Window);
        // The temporary pool is separate from DamageResult.ToShield (Aegis).
        Assert.That(target.Health.GrantedShield, Is.EqualTo(1.5f));
        Assert.That(log.Count<BladeCut>(), Is.Zero);
        run.CastSkill(0);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
        target.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.95f);
        target.Health.SetExternalInvulnerable(false);
        Tick(run, world, 0.05f);
        Assert.That(target.Health.GrantedShield, Is.Zero);
        Assert.That(log.Single<BladeCut>().Index, Is.EqualTo(12));
        Assert.That(log.Of<BladeCut>().Last().Damage.ToHp, Is.EqualTo(43.5f));
        Assert.That(log.Count<FlowGained>(), Is.Zero);
    }

    [Test]
    public void DyingGroup_PaysEachVictimOnceAndNoFlow()
    {
        var (run, world, log) = Start(new[] { At(4), At(5), At(6) }, rate: 0.1f, hp: 8f);
        LearnCuts(run, 3);
        BladedancerPassiveTests.Rhythm(run, 3);
        Tick(run, world, 0.01f);
        run.CastSkillNow(Id);
        Tick(run, world, Window);
        Tick(run, world, 1f);
        Assert.That(log.Of<BladeCut>().Select(e => e.EnemyId), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(log.Count<EnemyDied>(), Is.EqualTo(3));
        Assert.That(run.State.Xp, Is.EqualTo(36f));
        Assert.That((run.State.FlowPoints, run.State.PerfectRhythmStacks), Is.EqualTo((0, 0)));
    }

    [Test]
    public void ManualSlots_PreservePendingDrawGlideOrbitAndBothVolleys()
    {
        var (run, world, log) = Start(new[] { At(2.85f) }, speed: 12f, skill: WindGlideTests.Glide());
        Equip(run, Dance, 3);
        Equip(run, Fan, 4);
        LearnCuts(run, 3);
        Learn(run);
        Tick(run, world, 0.03125f);
        run.CastSkill(0);
        run.CastSkill(2);
        Assert.That(run.State.IsSkillReady(2), Is.True);
        Tick(run, world, Window);
        run.CastSkill(1);
        Tick(run, world, Window);
        run.CastSkill(2);
        run.CastSkill(3);
        Assert.That(run.State.IsSkillReady(3), Is.True);
        world.MoveInput = Vector2.UnitX;
        run.MovementSkill();
        Tick(run, world, 0.15625f);
        Assert.That(run.State.IsGliding, Is.True);
        Assert.That(run.State.PlayerVelocity.X, Is.Positive);
        Assert.That(run.State.Orbit.Count, Is.EqualTo(5));
        Assert.That(run.State.InFlightCrescents.ToArray().Count(w => w.Source == CrescentSource.Fan), Is.EqualTo(14));
        Assert.That(run.State.InFlightCrescents[0].Travelled, Is.EqualTo(12f * 0.15625f));
        Tick(run, world, 0.15625f);
        Tick(run, world, 0.125f);
        Assert.That(log.Of<CrescentReleased>().Count(e => e.Wave.Source == CrescentSource.Basic), Is.EqualTo(1));
        run.CastSkill(3);
        Tick(run, world, 1f);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(13));
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(4));
        Assert.That(log.Of<SkillCast>().Any(e => e.WasAuto), Is.False);
    }

    [Test]
    public void InvalidBeforeAndAfterAcceptance_CooldownAndUpgradeRemoval()
    {
        var (run, world, log) = Start(new[] { At(4) });
        LearnCuts(run, 1);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, 0.01f);
        run.CastSkill(0);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 0.01f);
        run.CastSkill(0);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, Window);
        Assert.That(log.Single<BladeCastEnded>().Released, Is.False);
        var registry = Service<EffectRegistry>(run, "Effects");
        var upgrade = new ThousandCutsUpgrade(2);
        registry.Apply(upgrade, this);
        registry.Apply(new ModifySkillCooldown(Id, ModifierKind.Flat, -100f), this);
        Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(6.4f).Within(0.001f));
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 15.6f);
        run.CastSkill(0);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
        Tick(run, world, 0.1f);
        run.CastSkill(0);
        Tick(run, world, Window);
        registry.Remove(upgrade, this);
        Tick(run, world, 6.5f);
        run.CastSkill(0);
        Tick(run, world, 1.5f);
        Assert.That(log.Of<BladeCastStarted>().Select(e => e.Count), Is.EqualTo(new[] { 8, 12, 8 }));
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(20));
    }

    [Test]
    public void LastKill_ClearsAllRemainingBeats()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), stages: 2, hp: 4f, rate: 0.1f);
        LearnCuts(run, 3);
        world.SpawnPoints = new[] { At(12) };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
            Tick(run, world, 0.125f);
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = At(2), HasLineOfSight = true };
        Tick(run, world, 0.01f);
        run.CastSkill(0);
        Tick(run, world, Window);
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        var enemy = Service<EnemySystem>(run, "Enemies").Spawn(Enemy, At(2));
        world.Enemies[0].Id = enemy.Id;
        Tick(run, world, 1f);
        Assert.That(log.Count<BladeCut>(), Is.EqualTo(1));
        Assert.That(run.State.IsSkillReady(0), Is.False);
    }

    [Test]
    public void SaturatedMixedCasts_NoAllocationAndNoSelfOverlap()
    {
        var sink = new RecordingIntents();
        var (run, world, _) = Start(Enumerable.Range(1, 8).Select(i => At(2 + i * 0.3f)).ToArray(),
            rate: 20f, speed: 12f, hp: 1000000f, silent: true, intents: sink);
        LearnCuts(run, 3, auto: true, cooldown: 0.125f);
        Equip(run, Fan, 4, cooldown: 0.125f);
        Equip(run, Dance, 3, cooldown: 0.125f);
        BladedancerPassiveTests.Razor(run, 3);
        BladedancerPassiveTests.Rhythm(run, 3);
        int casts = 0, peak = 0;
        void Step()
        {
            sink.Clear();
            bool ready = run.State.IsSkillReady(0);
            run.CastSkillNow(Id);
            run.CastSkillNow(Dance);
            run.CastSkillNow(Fan);
            Tick(run, world, 1f / 64f);
            if (ready && !run.State.IsSkillReady(0))
                casts++;
            peak = Math.Max(peak, run.State.InFlightCrescents.Length);
        }
        for (int i = 0; i < 1024; i++)
            Step();
        peak = casts = 0;
        AllocationAssert.None(Step, 4096);
        TestContext.WriteLine($"peak={peak} casts={casts}");
        Assert.That(peak, Is.Positive);
        Assert.That(casts, Is.InRange(20, 100));
    }
}
