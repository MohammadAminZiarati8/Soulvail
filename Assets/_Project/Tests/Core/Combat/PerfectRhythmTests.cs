using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using static Soulvail.Tests.Core.Combat.BladedancerPassiveTests;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.DervishPassiveTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class PerfectRhythmTests
{
    private static PlayerCombat Player(RunSession run) => Service<PlayerCombat>(run, "Combat");

    private static PlayerStats Stats(RunSession run) => new(Player(run), Service<PlayerMotor>(run, "Motor"),
        Service<LevelTracker>(run, "Progression"));

    [TestCase(1, 3)]
    [TestCase(2, 5)]
    [TestCase(3, 5)]
    public void OneStackPerPrimaryIncludingTranceAndImmediateLossAtCover(int rank, int cap)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ, Vector3.UnitZ * 2 }, rate: 1.4f, speed: 12f);
        Rhythm(run, rank);
        Mastery(run, 4);
        Razor(run, 3);
        int primaries = 0;
        for (int i = 0; i < 500; i++)
        {
            log.Clear();
            Tick(run, world, 0.01f);
            primaries += log.Of<CrescentHit>().Count(h => h.FirstHit && h.Source != CrescentSource.Razor);
            Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(Math.Min(primaries, cap)));
        }
        Assert.That(primaries, Is.GreaterThan(6));
        Assert.That(run.State.StatusAt(0).Stacks, Is.EqualTo(cap));
        Assert.That(Player(run).Weapon.FireRate.Value, Is.EqualTo(1.4f * (1.1f + cap * 0.03f)).Within(1e-5));
        var damage = Stats(run).Resolve(PlayerStat.BladeDamage);
        Assert.That(damage.Value, Is.EqualTo(rank == 3 ? 1.2f : 1.12f).Within(1e-5));
        world.TraceWaveCover = (_, _, _) => 0f;
        for (int i = 0; i < 100 && run.State.PerfectRhythmStacks == cap; i++)
            Tick(run, world, 0.01f);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(cap - 1));
        Assert.That(damage.Value, Is.EqualTo(1.12f).Within(1e-5));
        Steps(run, world, 500);
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
        Assert.That(run.State.StatusCount, Is.Zero);
        Assert.That(Player(run).Weapon.FireRate.Value, Is.EqualTo(1.54f).Within(1e-5));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LateFirstFlightSettlesAfterSecondAndNeverAtPreparation(bool hit)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 8 }, rate: 4, speed: 4);
        Rhythm(run, 1);
        Steps(run, world, 2, 0.0625f);
        world.PlayerPosition = Vector3.UnitZ * 7;
        Steps(run, world, 6, 0.0625f);
        Assert.That(log.Single<CrescentHit>().ReleaseId, Is.EqualTo(2));
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(1));
        world.Enemies[0].BehindCover = true;
        if (!hit)
            Service<EnemySystem>(run, "Enemies").Registry.Alive[0].Health.GrantShield(50f, this);
        Steps(run, world, 24, 0.0625f);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(hit ? 2 : 1));
        Steps(run, world, 18, 0.0625f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(2));
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(hit ? 2 : 0));
        Assert.That(log.Of<CrescentEnded>()[0].Reason, Is.EqualTo(CrescentEnd.Range));
    }

    [Test]
    public void SideAloneConnectsButBlockedPrimaryCostsOneStack()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 4, new Vector3(2f, 0, 8) }, speed: 12);
        Razor(run, 3);
        Rhythm(run, 3);
        Steps(run, world, 10, 0.125f);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(2));
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(6));
        world.Enemies[0].BehindCover = world.Enemies[1].BehindCover = true;
        world.TraceWaveCover = (from, to, width) => width > 1f || to.X <= from.X ? 0f : null;
        Steps(run, world, 10, 0.125f);
        var hit = log.Of<CrescentHit>().Single(h => h.Source == CrescentSource.Razor);
        Assert.That((hit.ReleaseId, hit.EnemyId), Is.EqualTo((6, 2)));
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(1));
        Assert.That(run.State.FlowPoints, Is.EqualTo(2));
    }

    [Test]
    public void LostDrawAndGlidePreserveStacksUntilIdleDecayAndFlowSurvives()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ }, skill: WindGlideTests.Glide());
        Rhythm(run, 1);
        Steps(run, world, 9, 0.125f);
        Assert.That(log.Count<CrescentStarted>(), Is.EqualTo(3));
        world.Enemies[0].BehindCover = true;
        world.MoveInput = Vector2.UnitX;
        run.MovementSkill();
        Steps(run, world, 20, 0.125f);
        Assert.That(log.Count<WindGlideStarted>(), Is.EqualTo(1));
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(2));
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(2));
        Assert.That(run.State.StatusAt(0).Duration, Is.EqualTo(3f));
        Assert.That(run.State.StatusAt(0).Remaining, Is.InRange(0f, 0.25f));
        Tick(run, world, 0.25f);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(1));
        Assert.That(run.State.StatusAt(0).Duration, Is.EqualTo(1f));
        Assert.That(run.State.StatusAt(0).Remaining, Is.InRange(0.75f, 1f));
        Tick(run, world, 1f);
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
        Assert.That(run.State.FlowPoints, Is.EqualTo(2));
    }

    [Test]
    public void ReplacingAndRemovingRanksReconcilesLiveBonusesAndRetiresOldFlightCredit()
    {
        var (run, world, _) = Start(new[] { Vector3.UnitZ }, rate: 1.4f);
        var stats = Stats(run);
        var registry = Service<EffectRegistry>(run, "Effects");
        var first = new ModifyStat(PlayerStat.PerfectRhythmLimit, ModifierKind.Flat, 3);
        var second = new ModifyStat(PlayerStat.PerfectRhythmLimit, ModifierKind.Flat, 2);
        var bonus = new ModifyStat(PlayerStat.PerfectRhythmBonus, ModifierKind.Flat, 0.08f);
        var speed = new ModifyStat(PlayerStat.PerfectRhythmSpeed, ModifierKind.Flat, 0.01f);
        var damage = stats.Resolve(PlayerStat.BladeDamage);
        var rate = Player(run).Weapon.FireRate;
        Tick(run, world, 0.1f);
        Tick(run, world, 0.2f);
        registry.Apply(first, first);
        Tick(run, world, 0.1f);
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
        Steps(run, world, 250);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(3));
        registry.Apply(bonus, bonus);
        Assert.That(damage.Value, Is.EqualTo(1.08f));
        registry.Apply(second, second);
        Assert.That(damage.Value, Is.EqualTo(1f));
        Steps(run, world, 200);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(5));
        registry.Apply(speed, speed);
        Assert.That(rate.Value, Is.EqualTo(1.68f).Within(1e-5));
        registry.Remove(speed, speed);
        registry.Remove(second, second);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(3));
        Assert.That(damage.Value, Is.EqualTo(1.08f));
        registry.Remove(bonus, bonus);
        registry.Apply(bonus, bonus);
        Assert.That(damage.ModifierCount, Is.EqualTo(1));
        registry.Remove(first, first);
        Assert.That((damage.Value, rate.Value, run.State.StatusCount), Is.EqualTo((1f, 1.4f, 0)));
        registry.Apply(first, first);
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DeathOrEndCancelsOutstandingTwinsWithoutEvents(bool death)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ }, hero: Character(flowThreshold: 1));
        Rhythm(run, 3);
        Razor(run, 3);
        Steps(run, world, 6, 0.125f);
        Assert.That(run.State.PerfectRhythmStacks, Is.EqualTo(1));
        Assert.That(run.State.InFlightCrescents.Length, Is.GreaterThanOrEqualTo(4));
        log.Clear();
        if (death)
            Player(run).ApplyDamage(1000f, run.State.Time);
        else
            run.End();
        Assert.That(run.State.InFlightCrescents.IsEmpty, Is.True);
        Assert.That(log.Count<CrescentEnded>() + log.Count<CrescentHit>(), Is.Zero);
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
        Assert.That(Player(run).Weapon.FireRate.Value, Is.EqualTo(2f));
    }

    [Test]
    public void StageSweepPreservesLearnedStatsOnly()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), hp: 4f, stages: 2);
        Mastery(run, 4);
        Rhythm(run, 3);
        world.SpawnPoints = new[] { Vector3.UnitZ * 12 };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
            Tick(run, world, 0.125f);
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = Vector3.UnitZ, HasLineOfSight = true };
        for (int i = 0; i < 10 && log.Count<StageCleared>() == 0; i++)
            Tick(run, world, 0.125f);
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        world.EnemyCount = 0;
        world.HasGate = true;
        Tick(run, world, 12f);
        Steps(run, world, 2, 0.5f);
        Assert.That(run.State.StageIndex, Is.EqualTo(2));
        Assert.That(run.State.PerfectRhythmStacks, Is.Zero);
        Assert.That(Stats(run).Resolve(PlayerStat.PerfectRhythmLimit).Value, Is.EqualTo(5));
        Assert.That(Player(run).Weapon.FireRate.Value, Is.EqualTo(2.2f).Within(1e-5));
        Assert.That(run.State.InFlightCrescents.IsEmpty, Is.True);
        Assert.That(log.Count<CrescentEnded>(), Is.Zero);
    }
}
