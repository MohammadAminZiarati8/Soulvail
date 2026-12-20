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
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.WindGlideTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class DervishPassiveTests
{
    internal static void Rank(RunSession run, PlayerStat stat, float delta, ModifierKind kind = ModifierKind.Flat) =>
        Service<EffectRegistry>(run, "Effects").Apply(new ModifyStat(stat, kind, delta), new object());

    private static void Steps(RunSession run, WorldSnapshot world, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Tick(run, world, 0.125f);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LiveAddressesRequireTheirKitAndCanBeRemovedBySource(bool glide)
    {
        var (run, _, _) = Start(Array.Empty<Vector3>(), skill: glide ? Glide() : null);
        var stats = new PlayerStats(Service<PlayerCombat>(run, "Combat"), Service<PlayerMotor>(run, "Motor"),
            Service<LevelTracker>(run, "Progression"));
        var effects = Service<EffectRegistry>(run, "Effects");
        foreach (var (member, initial) in new[]
        {
            (PlayerStat.FlowThreshold, 5f), (PlayerStat.TranceShots, 3f),
            (PlayerStat.GrandFinaleDamage, 0f), (PlayerStat.GrandFinaleRadius, 4f),
            (PlayerStat.GrandFinalePush, 1.5f), (PlayerStat.WindBarrierFraction, 0f),
            (PlayerStat.WindBarrierSeconds, 2f),
        })
        {
            bool available = glide || member is not (PlayerStat.WindBarrierFraction or PlayerStat.WindBarrierSeconds);
            Assert.That(stats.Has(member), Is.EqualTo(available));
            if (!available)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => stats.Resolve(member));
                continue;
            }

            var rank = new ModifyStat(member, ModifierKind.Flat, 1f);
            var stat = stats.Resolve(member);
            Assert.That(stat.Value, Is.EqualTo(initial));
            effects.Apply(rank, this);
            Assert.That(stat.Value, Is.EqualTo(initial + 1f));
            effects.Remove(rank, this);
            Assert.That(stat.Value, Is.EqualTo(initial));
        }
    }

    [TestCase(2)]
    [TestCase(4)]
    public void InnerRhythmKeepsPartialCreditAndStartsImmediatelyAtTheNewThreshold(int hits)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ, Vector3.UnitZ * 2f });
        Steps(run, world, 4 * hits + 1);
        Assert.That(run.State.FlowPoints, Is.EqualTo(hits));
        Rank(run, PlayerStat.FlowThreshold, -1f);
        Assert.That(run.State.FlowThreshold, Is.EqualTo(4));
        Assert.That(run.State.FlowPoints, Is.EqualTo(hits == 4 ? 0 : hits));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(hits == 4 ? 3 : 0));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(hits));
        if (hits == 4)
        {
            Assert.That(log.Single<TranceStarted>().ReplacementStroke, Is.EqualTo(CrescentStroke.Twin));
        }
        Steps(run, world, (4 - hits) * 4 + 1);
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(4));
        Assert.That(log.Single<TranceStarted>().Shots, Is.EqualTo(3));
        Assert.That(log.Of<CrescentReleased>()[4].Wave.Source, Is.EqualTo(CrescentSource.Trance));
        Assert.That(run.State.TranceRemaining, Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DeepTranceSnapshotsShotsOnEntryAndFinaleKeepsTheForwardTwinAndNextRight(bool finale)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ });
        Rank(run, PlayerStat.FlowThreshold, -1f);
        Steps(run, world, 15);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(3));
        Rank(run, PlayerStat.TranceShots, 1f);
        if (finale)
        {
            Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        }
        Assert.That(run.State.TranceRemaining, Is.EqualTo(3));
        Steps(run, world, 47); // 16 releases, including two full Trances and the following Right.
        var shots = log.Of<CrescentReleased>().Select(e => e.Wave).ToArray();
        Assert.That(shots.Length, Is.EqualTo(16));
        Assert.That(log.Of<TranceStarted>().Select(e => e.Shots), Is.EqualTo(new[] { 3, 4 }));
        Assert.That(log.Of<TranceEnded>().Select(e => e.ReleaseId), Is.EqualTo(new[] { 7, 15 }));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(8));
        Assert.That(log.Count<GrandFinaleStarted>(), Is.EqualTo(finale ? 2 : 0));
        Assert.That(log.Count<GrandFinaleHit>(), Is.EqualTo(finale ? 2 : 0));
        Assert.That(shots[6].Stroke, Is.EqualTo(CrescentStroke.Twin));
        Assert.That(shots[14].Stroke, Is.EqualTo(CrescentStroke.TwinB));
        foreach (int id in new[] { 7, 15 })
        {
            Assert.That(shots[id - 1].Direction, Is.EqualTo(Vector3.UnitZ));
            Assert.That(log.Of<CrescentHit>().Single(hit => hit.ReleaseId == id).Damage.Applied, Is.EqualTo(15f));
            Assert.That((shots[id].Source, shots[id].Stroke), Is.EqualTo((CrescentSource.Basic, CrescentStroke.Right)));
            if (finale)
            {
                Assert.That(log.Of<GrandFinaleHit>().Single(hit => hit.ReleaseId == id).Damage.Applied, Is.EqualTo(10f));
            }
        }
        Assert.That(run.State.Time, Is.EqualTo(7.75f));
        Tick(run, world, 0.125f);
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RingExpandsFromReleaseOncePerBodyAndOnlyPushesLightTargets(bool light)
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(new[] { Vector3.UnitZ, Vector3.UnitX * 3f, -Vector3.UnitZ * 4.5f,
            -Vector3.UnitX * 2f, Vector3.UnitX * 4.51f }, intents: sink, light: light,
            hero: Character(flowThreshold: 1, tranceShots: 1));
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        world.TraceCover = (_, to) => to.X < 0 ? to * 0.5f : null;
        Steps(run, world, 6);
        Assert.That(log.Single<GrandFinaleStarted>().Ring.ReleaseId, Is.EqualTo(2));
        Assert.That(run.State.InFlightFinales[0].Radius, Is.Zero);
        Assert.That(log.Count<GrandFinaleHit>(), Is.Zero);
        world.PlayerPosition = Vector3.UnitX * 8f;
        Tick(run, world, 0.0625f);
        Assert.That(run.State.InFlightFinales[0].Radius, Is.EqualTo(1f));
        Assert.That(log.Single<GrandFinaleHit>().EnemyId, Is.EqualTo(1));
        Tick(run, world, 0.09375f);
        Assert.That(log.Count<GrandFinaleHit>(), Is.EqualTo(2));
        Tick(run, world, 0.5f);
        Assert.That(log.Of<GrandFinaleHit>().Select(h => h.EnemyId), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(run.State.FlowPoints, Is.Zero);
        Assert.That(run.State.InFlightFinales.Length, Is.Zero);
        Assert.That(log.Single<GrandFinaleEnded>().ReleaseId, Is.EqualTo(2));
        Assert.That(sink.Knockbacks.Count, Is.EqualTo(light ? 3 : 0));
        if (light)
        {
            Assert.That(sink.Knockbacks.Select(k => k.DirectionXZ),
                Is.EqualTo(new[] { Vector2.UnitY, Vector2.UnitX, -Vector2.UnitY }));
            Assert.That(sink.Knockbacks.All(k => k.Distance == 1.5f), Is.True);
        }
    }

    [Test]
    public void BossCanTakeRingDamageWithoutPushAndMovingBodiesCannotSkipTheFront()
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(new[] { Vector3.UnitZ, Vector3.UnitX * 6f, -Vector3.UnitX * 2f },
            hero: Character(flowThreshold: 1, tranceShots: 1), intents: sink);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        Steps(run, world, 6);
        var enemies = Service<EnemySystem>(run, "Enemies");
        enemies.Registry.Alive[2].Health.SetExternalInvulnerable(true);
        var boss = enemies.SpawnBuriedKingPrototype(-Vector3.UnitZ * 3f);
        world.AddEnemy() = new EnemySense { Id = boss.Id, Position = boss.Position, HasLineOfSight = true };
        world.Enemies[1].Position = -Vector3.UnitX * 6f;
        Tick(run, world, 0.25f);
        Assert.That(log.Of<GrandFinaleHit>().Select(h => h.EnemyId), Is.EquivalentTo(new[] { 1, 2, boss.Id }));
        Assert.That(sink.Knockbacks, Is.Empty);
    }

    [Test]
    public void CrosswindDelaysTheFinaleAndNeverSpendsItsCharge()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2f }, hero: Character(flowThreshold: 1, tranceShots: 1));
        Learn(run, 3);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        Steps(run, world, 5);
        run.CastSkill(0);
        Tick(run, world, 0.375f);
        Assert.That(log.Count<GrandFinaleStarted>(), Is.Zero);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
        Tick(run, world, 0.5f);
        Assert.That(log.Single<GrandFinaleStarted>().Ring.ReleaseId, Is.EqualTo(log.Single<TranceEnded>().ReleaseId));
        Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(5));
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(1));
    }

    [Test]
    public void ReleaseSnapshotsTuningAndCancellationIsSilent()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ }, hero: Character(flowThreshold: 1, tranceShots: 1));
        Rank(run, PlayerStat.GrandFinaleDamage, 1.5f);
        Rank(run, PlayerStat.GrandFinaleRadius, 1f);
        Rank(run, PlayerStat.GrandFinalePush, 0.5f);
        Steps(run, world, 6);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        var ring = run.State.InFlightFinales[0];
        Assert.That((ring.Range, ring.Damage, ring.Push), Is.EqualTo((5f, 15f, 2f)));
        run.End();
        Assert.That(run.State.InFlightFinales.Length, Is.Zero);
        Assert.That(log.Count<GrandFinaleEnded>() + log.Count<GrandFinaleHit>(), Is.Zero);
    }

    [TestCase(0, 3.1f, 2f)]
    [TestCase(1, 3.41f, 2f)]
    [TestCase(2, 3.41f, 1.5f)]
    public void FeatherstepOnlyChangesWalkingAndSecondBreathOnlyChangesRecharge(int rank, float walk, float cooldown)
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), skill: Glide(), intents: sink);
        if (rank > 0)
            Rank(run, PlayerStat.MoveSpeed, 0.1f, ModifierKind.PercentAdd);
        if (rank > 1)
            Rank(run, PlayerStat.MovementSkillCooldown, -0.5f);
        world.MoveInput = Vector2.UnitX;
        Tick(run, world, 0.125f);
        Assert.That(run.State.PlayerVelocity.X, Is.EqualTo(walk).Within(1e-5f));
        run.MovementSkill();
        float distance = 0f;
        foreach (float dt in new[] { 0.125f, 0.25f, 0.25f })
        {
            Tick(run, world, dt);
            var move = sink.LastPlayerMove;
            Assert.That(move.GlideVelocity.X, Is.EqualTo(12f));
            distance += move.GlideVelocity.X * move.GlideSeconds;
        }
        Assert.That(distance, Is.EqualTo(6f));
        Assert.That(run.State.PlayerVelocity.X, Is.EqualTo(walk).Within(1e-5f));
        Assert.That(log.Count<WindBarrierGranted>(), Is.Zero);
        Tick(run, world, cooldown - 0.75f);
        Assert.That(run.State.MovementSkillReadyCharges, Is.Zero);
        Tick(run, world, 0.125f);
        Assert.That(run.State.MovementSkillReadyCharges, Is.EqualTo(1));
    }

    [Test]
    public void OverlappingFinalesAndRepeatedTrancesAllocateNothing()
    {
        var sink = new RecordingIntents();
        var (run, world, _) = Start(new[] { Vector3.UnitZ, Vector3.UnitX * 3f },
            hero: Character(rate: 20f, flowThreshold: 1, tranceShots: 1), light: true, silent: true, intents: sink);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        for (int i = 0; i < 50; i++)
            Tick(run, world, 0.015625f);
        Assert.That(run.State.InFlightFinales.Length, Is.GreaterThan(1));
        AllocationAssert.None(() =>
        {
            sink.Clear();
            Tick(run, world, 0.015625f);
        }, 500);
    }
}
