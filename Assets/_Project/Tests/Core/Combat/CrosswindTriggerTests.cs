using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class CrosswindTriggerTests
{
    private static Vector3 At(float z, float x = 0f) => new(x, 0f, z);

    [Test]
    public void OneAlternativeClause_PreservesTheOtherAndResetsBothReadings()
    {
        TriggerClause group = TriggerClause.GroupOrBoss(4);
        var spec = new TriggerSpec(new[] { group, new TriggerClause(TriggerField.HpFraction, TriggerComparison.Below, 0.6f) });
        var board = new CombatBlackboard { WaveGroupSize = 3, HpFraction = 0.5f };
        Assert.That(spec.IsMet(board), Is.False);
        board.WaveGroupSize = 4;
        Assert.That(spec.IsMet(board), Is.True);
        board.HpFraction = 0.6f;
        Assert.That(spec.IsMet(board), Is.False);
        board.WaveGroupSize = 1;
        board.HasEligibleWaveBoss = true;
        Assert.That(spec.IsMet(board), Is.False);
        board.HpFraction = 0.5f;
        Assert.That(spec.IsMet(board), Is.True);
        board.Reset();
        Assert.That(group.IsMet(board), Is.False);
        Assert.That(TriggerText.UnitOf(group), Is.EqualTo(TriggerUnit.Count));
        Assert.Throws<ArgumentOutOfRangeException>(() => TriggerClause.GroupOrBoss(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TriggerClause.GroupOrBoss(2.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => TriggerClause.GroupOrBoss(float.NaN));
    }

    [Test]
    public void AutoUsesDensestVisibleCluster_NotTheClosestEnemyOrTheTotalInRange()
    {
        var (run, world, log) = Start(new[] { At(1), At(6), At(8), At(10), At(2), At(2.5f) });
        Learn(run, auto: true);
        world.Enemies[3].BehindCover = true;
        world.Enemies[4].BehindCover = true;
        EnemyAgent immune = Service<EnemySystem>(run, "Enemies").Registry.Alive[5];
        immune.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.0625f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        world.Enemies[3].BehindCover = false;
        Tick(run, world, 0.0625f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(log.Single<CrosswindStarted>().Target, Is.EqualTo(At(8)));
        world.Enemies[2].BehindCover = true;
        Tick(run, world, 0.375f);
        Assert.That(log.Single<CrosswindEnded>().Target, Is.EqualTo(At(1)));
    }

    [Test]
    public void CooldownSkipsCoverQueriesUntilTheExactAutoDeadline()
    {
        var (run, world, log) = Start(new[] { At(4), At(5), At(6) });
        Learn(run, auto: true, cooldown: 2f);
        Tick(run, world, 0.125f);
        Tick(run, world, 0.375f);
        int checks = 0;
        world.TraceWaveCover = (_, _, width) =>
        {
            if (width == 0.75f)
                checks++;
            return null;
        };
        Tick(run, world, 1f);
        checks = 0;
        Tick(run, world, 0.5f);
        Assert.That(checks, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(checks, Is.Positive);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(2));
    }

    [Test]
    public void FullyObstructedApproachesDoNotCountTowardAuto()
    {
        var (run, world, log) = Start(new[] { At(4), At(5), At(6) });
        Learn(run, auto: true);
        world.TraceWaveCover = (_, to, _) => to.Z > 5f ? 0f : null;
        Tick(run, world, 0.0625f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        world.TraceWaveCover = null;
        Tick(run, world, 0.0625f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
    }

    [Test]
    public void BossAlone_RequiresVulnerabilityVisibilityAndLiveRange()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>());
        Learn(run, auto: true, threshold: 5);
        var boss = Service<EnemySystem>(run, "Enemies").SpawnBuriedKingPrototype(At(13));
        world.AddEnemy() = new EnemySense { Id = boss.Id, Position = At(13), HasLineOfSight = true };
        Tick(run, world, 0.01f);
        world.Enemies[0].Position = At(12);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, 0.01f);
        world.Enemies[0].BehindCover = false;
        boss.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        boss.Health.SetExternalInvulnerable(false);
        Tick(run, world, 0.01f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(log.Single<CrosswindStarted>().Target, Is.EqualTo(At(12)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TapRevalidatesLiveTargetEvenOnAutoAndRefusalCostsNothing(bool auto)
    {
        var (run, world, log) = Start(new[] { At(4) });
        Learn(run, auto: auto);
        var id = run.State.SkillIdAt(0);
        world.TraceWaveCover = (_, _, _) => 0f;
        Tick(run, world, 0.125f);
        run.CastSkillNow(id);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        world.TraceWaveCover = null;
        Tick(run, world, 0.125f);
        var agent = Service<EnemySystem>(run, "Enemies").Registry.Alive[0];
        agent.Health.SetExternalInvulnerable(true);
        run.CastSkillNow(id);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        agent.Health.SetExternalInvulnerable(false);
        run.CastSkillNow(id);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.False);
        Assert.That(run.State.IsSkillReady(0), Is.False);
    }

    [Test]
    public void BasicKillsBeforeAutoRefresh_DeadBodyCannotCompleteTheGroup()
    {
        var (run, world, log) = Start(new[] { At(2), At(4), At(5) }, hp: 5f);
        Learn(run);
        Tick(run, world, 0.125f);
        Tick(run, world, 0.125f);
        run.SetAutoCast(run.State.SkillIdAt(0), true);
        Tick(run, world, 0.125f);
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(1));
        Assert.That(run.State.IsSkillReady(0), Is.True);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        Assert.That(Service<PlayerCombat>(run, "Combat").Blackboard.WaveGroupSize, Is.EqualTo(2));
    }
}
