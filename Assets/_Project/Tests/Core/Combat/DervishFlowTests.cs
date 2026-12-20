using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class DervishFlowTests
{
    private static Vector3 At(float metres) => Vector3.UnitZ * metres;

    private static T Service<T>(RunSession run, string name) =>
        (T)typeof(RunState).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(run.State);

    private static PlayerCombat Player(RunSession run) => Service<PlayerCombat>(run, "Combat");

    private static void Steps(RunSession run, WorldSnapshot world, int count, float dt = 0.125f)
    {
        for (int i = 0; i < count; i++)
        {
            Tick(run, world, dt);
        }
    }

    [Test]
    public void InvalidTuningIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Character(flowThreshold: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Character(tranceShots: -1));
    }

    [TestCase(1)]
    [TestCase(3)]
    public void FirstAppliedContactIsTheOnlyCreditForTheRelease(int targets)
    {
        var (run, world, log) = Start(targets == 1 ? new[] { At(2) } : new[] { At(2), At(3), At(4) });
        Steps(run, world, 2);
        Assert.That(run.State.FlowPoints, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
        Tick(run, world, 0.125f);
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(targets));
        Assert.That(log.Single<FlowGained>().ReleaseId, Is.EqualTo(log.Single<CrescentReleased>().Wave.ReleaseId));
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
    }

    [Test]
    public void CoveredMissAndUnrelatedDamageGiveNoCredit()
    {
        var (run, world, log) = Start(new[] { At(4) });
        world.TraceWaveCover = (_, _, _) => 0f;
        Steps(run, world, 3);
        Assert.That(log.Single<CrescentEnded>().Reason, Is.EqualTo(CrescentEnd.Cover));
        var enemies = Service<EnemySystem>(run, "Enemies");
        Assert.That(enemies.ApplyHeroDamage(1, 5f, run.State.Time, Player(run))
            .Applied, Is.Positive);
        Assert.That(run.State.FlowPoints, Is.Zero);
        Assert.That(log.Count<FlowGained>(), Is.Zero);
    }

    [Test]
    public void AuxiliaryBladeWithAppliedDamageCannotEarnFlow()
    {
        var (run, world, log) = Start(new[] { At(2) });
        world.Enemies[0].BehindCover = true;
        // Exercise the existing flight path without installing a skill or a specialization.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var blade = (CrescentWave)Activator.CreateInstance(typeof(CrescentWave), flags, null, new object[]
        {
            1, CrescentSource.Other, CrescentStroke.Twin, Vector3.Zero, Vector3.UnitZ, 5f, 12f, 16f, 1f, 1,
        }, null);
        typeof(CrescentWaveSystem).GetMethod("Release", flags).Invoke(Player(run).Crescents, new object[] { blade });
        Steps(run, world, 2);
        Assert.That(log.Single<CrescentHit>().Damage.Applied, Is.Positive);
        Assert.That(log.Count<FlowGained>(), Is.Zero);
        Assert.That(run.State.FlowPoints, Is.Zero);
    }

    [TestCase(1, 1)]
    [TestCase(5, 2)]
    public void SimultaneousFirstHitsRespectTheThresholdInReleaseOrder(int threshold, int gains)
    {
        var (run, world, log) = Start(new[] { At(2.5f) }, hero: Character(rate: 4f, speed: 4f, flowThreshold: threshold));
        Steps(run, world, 6, 0.0625f);
        Assert.That(log.Count<CrescentHit>(), Is.Zero);
        Tick(run, world, 0.5f);
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(2));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(gains));
        Assert.That(log.Of<FlowGained>()[0].ReleaseId, Is.EqualTo(1));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(threshold == 1 ? 3 : 0));
    }

    [Test]
    public void ThresholdDuringDraw_ReplacesCueWithoutRestartingClock()
    {
        // At 16 m/s the edge covers one metre per tick. The second draw spans ticks 9–11.
        var (run, world, log) = Start(new[] { At(7.5f) }, hero: Character(flowThreshold: 1));
        Steps(run, world, 9, 0.0625f);
        Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(CrescentStroke.Left));
        Assert.That(log.Count<TranceStarted>(), Is.Zero);
        Tick(run, world, 0.0625f);
        Assert.That(log.Single<TranceStarted>().ReplacementStroke, Is.EqualTo(CrescentStroke.Twin));
        Assert.That(log.Count<CrescentStarted>(), Is.EqualTo(2));
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(1));
        Tick(run, world, 0.0625f);
        var release = log.Of<CrescentReleased>()[1].Wave;
        Assert.That(release.Source, Is.EqualTo(CrescentSource.Trance));
        Assert.That(release.Stroke, Is.EqualTo(CrescentStroke.Twin));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(2));
    }

    [Test]
    public void TranceAlternatesEqualTwinsOnCadence_MissesSpend_ThenRightImmediatelyBuildsAgain()
    {
        var (run, world, log) = Start(new[] { At(2) });
        Steps(run, world, 18);
        Assert.That(run.State.FlowPoints, Is.EqualTo(4));
        Assert.That(run.State.TranceRemaining, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(log.Single<TranceStarted>().ReplacementStroke, Is.Null);
        Assert.That(log.Single<TranceStarted>().Shots, Is.EqualTo(3));
        Assert.That(run.State.FlowPoints, Is.Zero);
        world.TraceWaveCover = (_, _, _) => 0f;
        foreach (var stroke in new[] { CrescentStroke.Twin, CrescentStroke.TwinB, CrescentStroke.Twin })
        {
            Steps(run, world, 2);
            int charges = run.State.TranceRemaining;
            Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(stroke));
            Tick(run, world, 0.125f);
            var shot = log.Of<CrescentReleased>()[^1].Wave;
            Assert.That(shot.ReleaseId, Is.EqualTo(9 - charges));
            Assert.That(shot.Source, Is.EqualTo(CrescentSource.Trance));
            Assert.That((shot.Stroke, shot.Damage, shot.Speed, shot.HalfWidth, shot.HitLimit),
                Is.EqualTo((stroke, 15f, 16f, 1.5f, 5)));
            Assert.That(run.State.TranceRemaining, Is.EqualTo(charges - 1));
            Tick(run, world, 0.125f);
            Assert.That(log.Of<CrescentEnded>()[^1].Reason, Is.EqualTo(CrescentEnd.Cover));
        }
        Assert.That(log.Single<TranceEnded>().ReleaseId, Is.EqualTo(8));
        world.TraceWaveCover = null;
        Steps(run, world, 4);
        Assert.That(log.Of<CrescentReleased>()[^1].Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
    }

    [TestCase(4f, true)]
    [TestCase(8f, false)]
    public void SlowNormalCannotCreditAcrossEitherBoundary(float distance, bool during)
    {
        var (run, world, log) = Start(new[] { At(distance) }, hero: Character(rate: 4f, speed: 4f, flowThreshold: 1));
        Steps(run, world, 2, 0.0625f);
        // Fire the second shot much closer. It fills Flow before the first arrives.
        world.PlayerPosition = At(distance - 1f);
        Steps(run, world, 6, 0.0625f);
        Assert.That(log.Single<FlowGained>().ReleaseId, Is.EqualTo(2));
        Steps(run, world, 8, 0.0625f);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
        Assert.That(log.Of<CrescentHit>().Any(hit => hit.ReleaseId == 1), Is.EqualTo(during));
        Steps(run, world, 2, 0.0625f);
        Assert.That(run.State.TranceRemaining, Is.Zero);
        world.Enemies[0].BehindCover = true;
        Steps(run, world, 16, 0.0625f);
        Assert.That(log.Of<CrescentHit>().Any(hit => hit.ReleaseId == 1 && hit.Source == CrescentSource.Basic), Is.True);
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(1));
        Assert.That(run.State.FlowPoints, Is.Zero);
    }

    [Test]
    public void LastReleaseAndRightDrawShareOneTick_LateTranceHitCannotRefill()
    {
        var (run, world, log) = Start(new[] { At(2) }, hero: Character(flowThreshold: 1, tranceShots: 1));
        Steps(run, world, 5);
        Tick(run, world, 0.5f);
        Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(run.State.TranceRemaining, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(log.Of<CrescentHit>()[^1].Source, Is.EqualTo(CrescentSource.Trance));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(1));
        Assert.That(run.State.TranceRemaining, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(log.Of<FlowGained>()[^1].ReleaseId, Is.EqualTo(3));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
    }

    [TestCase(1)]
    [TestCase(5)]
    public void LostDrawAndExtendedIdle_PreserveProgressThroughGlideSteeringAndDamage(int threshold)
    {
        var glide = new MovementSkillSpec(MovementSkillKind.WindGlide, 6f, 0.5f, 2f, 0.15f, 0f, 0f, 0f,
            openingProtection: 0.125f);
        var (run, world, log) = Start(new[] { At(2) }, hero: Character(skill: glide, flowThreshold: threshold));
        Steps(run, world, 5);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, 0.125f);
        Tick(run, world, 120f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(1));
        run.MovementSkill();
        world.MoveInput = Vector2.UnitX;
        Tick(run, world, 0.0625f);
        world.MoveInput = -Vector2.UnitX;
        Tick(run, world, 0.0625f);
        Assert.That(Player(run).ApplyDamage(10f, run.State.Time).Applied, Is.EqualTo(10f));
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(-Vector3.UnitX * 12f));
        Assert.That(run.State.FlowPoints, Is.EqualTo(threshold == 1 ? 0 : 1));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(threshold == 1 ? 3 : 0));
        world.Enemies[0].BehindCover = false;
        Steps(run, world, 3, 0.0625f);
        Assert.That(run.State.IsGliding, Is.True);
        Assert.That(log.Of<CrescentReleased>()[1].Wave.Stroke,
            Is.EqualTo(threshold == 1 ? CrescentStroke.Twin : CrescentStroke.Left));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(threshold == 1 ? 2 : 0));
        Steps(run, world, 2, 0.0625f);
        Assert.That(run.State.FlowPoints, Is.EqualTo(threshold == 1 ? 0 : 2));
    }

    [TestCase(15f, false)]
    [TestCase(60f, true)]
    public void ClearAndArrivalForgetPartialFlowAndUnusedCharges(float hp, bool trance)
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), stages: 2, hp: hp);
        world.SpawnPoints = new[] { At(12) };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
        {
            Tick(run, world, 0.125f);
        }
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = At(2), HasLineOfSight = true };
        bool observed = false;
        for (int i = 0; i < 60 && log.Count<StageCleared>() == 0; i++)
        {
            Tick(run, world, 0.125f);
            observed |= trance ? run.State.TranceRemaining > 0 : run.State.FlowPoints > 0;
        }
        Assert.That(observed, Is.True);
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        Assert.That(log.Count<TranceEnded>(), Is.Zero);
        Assert.That((run.State.FlowPoints, run.State.TranceRemaining), Is.EqualTo((0, 0)));
        world.EnemyCount = 0;
        world.HasGate = true;
        Tick(run, world, 12f);
        Steps(run, world, 2, 0.5f);
        Assert.That(run.State.StageIndex, Is.EqualTo(2));
        Assert.That((run.State.FlowPoints, run.State.TranceRemaining), Is.EqualTo((0, 0)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DeathOrRunEndSilentlyClearsTrance(bool death)
    {
        var (run, world, log) = Start(new[] { At(2) }, hero: Character(flowThreshold: 1));
        Steps(run, world, 3);
        Assert.That(run.State.TranceRemaining, Is.Positive);
        if (death)
        {
            Player(run).ApplyDamage(1000f, run.State.Time);
        }
        else
        {
            run.End();
        }
        Assert.That((run.State.FlowPoints, run.State.TranceRemaining), Is.EqualTo((0, 0)));
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
        Assert.That(log.Count<TranceEnded>(), Is.Zero);
    }
}
