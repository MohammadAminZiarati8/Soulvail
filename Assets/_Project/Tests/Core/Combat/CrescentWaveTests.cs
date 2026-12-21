using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class CrescentWaveTests
{
    private static Vector3 At(float z, float x = 0f) => new(x, 0f, z);

    private static (RunSession Run, WorldSnapshot World, RecordingEvents Events) Release(params Vector3[] positions)
    {
        var (run, world, log) = Start(positions);
        run.FocusTarget(positions[0]);
        Tick(run, world, 0.125f);
        Tick(run, world, 0.125f);
        Assert.That(log.Single<CrescentReleased>().Wave.Direction, Is.EqualTo(Vector3.UnitZ));
        return (run, world, log);
    }

    [TestCase(30)]
    [TestCase(50)]
    [TestCase(60)]
    [TestCase(100)]
    [TestCase(120)]
    public void FullRangeFlight_EndsOnTheOneSecondTick(int ticks)
    {
        var (run, world, log) = Start(new[] { At(8f), At(12.5f), At(12.501f) }, rate: 1.4f, speed: 12f);
        Tick(run, world, 0.01f);
        Tick(run, world, 0.18f);
        Assert.That(log.Single<CrescentReleased>().Wave.Travelled, Is.Zero);
        for (int i = 1; i < ticks; i++)
            Tick(run, world, 1f / ticks);
        Assert.That(log.Count<CrescentEnded>(), Is.Zero);
        Assert.That(run.State.InFlightCrescents.Length, Is.EqualTo(2));
        Tick(run, world, 1f / ticks);
        var end = log.Single<CrescentEnded>();
        Assert.That(end.Reason, Is.EqualTo(CrescentEnd.Range));
        Assert.That(end.Wave.Position, Is.EqualTo(At(12f)));
        Assert.That(end.Wave.Hits, Is.EqualTo(2));
        Assert.That(log.Of<CrescentHit>()[1].EnemyId, Is.EqualTo(2));
        Assert.That(run.State.InFlightCrescents.Length, Is.EqualTo(1));
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
    }

    [TestCase(2f, 16f)]
    [TestCase(1.6f, 16f)]
    [TestCase(1.4f, 12f)]
    public void CrossingTargets_LeadAtReleaseAndKeepHeadingAfterRetarget(float rate, float speed)
    {
        const float dt = 0.01f;
        int hits = 0, trials = 0;
        foreach (float z in new[] { 5f, 8f, 10f })
        {
            foreach (float vx in new[] { -6f, -4f, -2f, 2f, 4f, 6f })
            {
                var velocity = Vector3.UnitX * vx;
                var (run, world, log) = Start(new[] { At(z), At(-9f) }, rate: rate, speed: speed);
                run.FocusTarget(At(z));
                world.Enemies[0].Velocity = velocity;
                for (int frame = 0; frame < 25 && log.Count<CrescentReleased>() == 0; frame++)
                {
                    world.Enemies[0].Position = At(z, vx * (frame * dt - 0.25f / rate));
                    Tick(run, world, dt);
                }
                var shot = log.Single<CrescentReleased>().Wave;
                Assert.That(shot.Direction.X * vx, Is.Positive);
                run.FocusTarget(At(-9f));
                for (int frame = 0; frame < 105; frame++)
                {
                    world.Enemies[0].Position += velocity * dt;
                    Tick(run, world, dt);
                }
                Assert.That(log.Of<CrescentReleased>()[1].Wave.Direction.Z, Is.Negative);
                Assert.That(log.Of<CrescentEnded>()[0].Wave.Direction, Is.EqualTo(shot.Direction));
                foreach (var hit in log.Of<CrescentHit>())
                    if (hit.ReleaseId == shot.ReleaseId && hit.EnemyId == 1)
                        hits++;
                trials++;
                run.End();
            }
        }
        TestContext.WriteLine($"Crossing rate={rate} speed={speed} hits={hits}/{trials}");
        Assert.That(hits, Is.EqualTo(trials));
    }


    [Test]
    public void OneStep_OrdersByEdgeEntryThenId_StopsAtThirdAppliedHit()
    {
        var (run, world, log) = Release(At(7f), At(3f, 1.5f), At(3.25f), At(3.25f), At(6f));
        Tick(run, world, 0.5f);
        var hits = log.Of<CrescentHit>();
        Assert.That(hits.Count, Is.EqualTo(3));
        Assert.That(hits[0].EnemyId, Is.EqualTo(3));
        Assert.That(hits[0].FirstHit, Is.True);
        Assert.That(hits[1].EnemyId, Is.EqualTo(4));
        Assert.That(hits[1].FirstHit, Is.False);
        Assert.That(hits[2].EnemyId, Is.EqualTo(2));
        var end = log.Single<CrescentEnded>();
        Assert.That(end.Reason, Is.EqualTo(CrescentEnd.HitLimit));
        Assert.That(end.Wave.Position, Is.EqualTo(At(3f)));
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
    }

    [Test]
    public void BodyAtTipAndExactRange_CountButOutsideEitherBoundaryDoesNot()
    {
        var (run, world, log) = Release(At(8f), At(4f, 1.501f), At(12.5f), At(12.501f));
        Tick(run, world, 1f);
        var end = log.Single<CrescentEnded>();
        Assert.That(end.Wave.Hits, Is.EqualTo(2));
        Assert.That(log.Of<CrescentHit>()[1].EnemyId, Is.EqualTo(3));
        Assert.That(end.Reason, Is.EqualTo(CrescentEnd.Range));
        Assert.That(end.Wave.Position, Is.EqualTo(At(12f)));
        run.End();
        Assert.That(log.Count<CrescentEnded>(), Is.EqualTo(1));
    }

    [Test]
    public void MovingBodyCrossesBetweenSamples_OnlyDuringTheActualFlight()
    {
        var (run, world, log) = Release(At(10f), At(4f, -4f), At(4f, 4f));
        world.Enemies[1].Position = At(4f, 4f);
        world.Enemies[2].Position = At(4f, 0f);
        Tick(run, world, 0.5f);
        Assert.That(log.Single<CrescentHit>().EnemyId, Is.EqualTo(2));
        Assert.That(log.Single<CrescentHit>().Position.Z, Is.EqualTo(3.5f).Within(1e-5f));
    }

    [TestCase(0f, 0)]
    [TestCase(2f, 0)]
    [TestCase(3.5f, 0)]
    [TestCase(4.5f, 1)]
    public void CoverBlocksFullEdgeAtFirstContactIncludingTies(float wall, int applied)
    {
        var (run, world, log) = Release(At(4f), At(6f));
        world.TraceWaveCover = (from, to, halfWidth) =>
        {
            Assert.That(from, Is.EqualTo(Vector3.Zero));
            Assert.That(to, Is.EqualTo(At(8f)));
            Assert.That(halfWidth, Is.EqualTo(1f));
            return wall;
        };
        Tick(run, world, 0.5f);
        var end = log.Single<CrescentEnded>();
        Assert.That(end.Reason, Is.EqualTo(CrescentEnd.Cover));
        Assert.That(end.Wave.Position, Is.EqualTo(At(wall)));
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(applied));
    }

    [Test]
    public void ContinuousOverlapAndReentry_DamageOnce_NoReturnOrSecondImpactOnEnd()
    {
        var (run, world, log) = Release(At(2f));
        Tick(run, world, 0.1f);
        Tick(run, world, 0.02f);
        Tick(run, world, 0.1f);
        world.Enemies[0].Position = At(6f);
        Tick(run, world, 0.2f);
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(1));
        Assert.That(run.State.InFlightCrescents[0].Hits, Is.EqualTo(1));
        run.End();
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
        Assert.That(log.Count<CrescentEnded>(), Is.Zero);
    }

    [Test]
    public void TwoFlights_OneKillAndXp_NoCreditOrReturnFromTheSecond()
    {
        var (run, world, log) = Start(new[] { At(8f) }, rate: 8f, hp: 5f);
        for (int i = 0; i < 16; i++)
        {
            Tick(run, world, 0.125f);
        }
        Assert.That(log.Count<CrescentReleased>(), Is.GreaterThan(1));
        Assert.That(log.Single<CrescentHit>().Damage.Killed, Is.True);
        Assert.That(log.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(run.State.Xp, Is.EqualTo(12f));
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
        Assert.That(log.Count<CrescentEnded>(), Is.EqualTo(log.Count<CrescentReleased>()));
        foreach (var end in log.Of<CrescentEnded>())
        {
            Assert.That(end.Wave.Position, Is.EqualTo(At(12f)));
        }
        Assert.That(log.Count<AxeCaught>(), Is.Zero);
    }

    [Test]
    public void TwinIsOneWiderWave_WithFiveIndependentVictimsAndHigherDamage()
    {
        var (run, world, log) = Release(At(4f), At(5f, 1.75f), At(6f, -1.75f), At(7f), At(8f), At(9f));
        for (int i = 0; i < 13; i++)
        {
            Tick(run, world, 0.125f);
        }
        var ends = log.Of<CrescentEnded>();
        Assert.That(ends[0].Wave.Hits, Is.EqualTo(3));
        Assert.That(ends[1].Wave.Hits, Is.EqualTo(3));
        Assert.That(ends[2].Wave.Stroke, Is.EqualTo(CrescentStroke.Twin));
        Assert.That(ends[2].Wave.Hits, Is.EqualTo(5));
        Assert.That(ends[2].Wave.Travelled, Is.EqualTo(7.5f));
        int twinHits = 0;
        foreach (var hit in log.Of<CrescentHit>())
        {
            if (hit.ReleaseId == 3)
            {
                twinHits++;
                Assert.That(hit.Damage.Applied, Is.EqualTo(15f));
            }
        }
        Assert.That(twinHits, Is.EqualTo(5));
    }

    [Test]
    public void LethalExplosionDuringSweep_CancelsRemainingContactsImmediately()
    {
        var events = new RecordingEvents();
        var hero = Character();
        var player = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var bloater = new EnemySpec(new ContentId("enemy.bloater"), new LocKey("enemy.bloater.name"),
            1f, 2f, 2, 8, 24f, false, 200f, 1f, 0.4f, 0f, 30f, EnemyBehaviourKind.Bloater,
            explosion: new ExplosionSpec(4f));
        var catalog = new ContentCatalog(new[] { hero }, new[] { Body(), bloater });
        var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), 8);
        enemies.Spawn(bloater.Id, At(2f));
        EnemyAgent next = enemies.Spawn(Enemy, At(4f));
        var world = new WorldSnapshot(8);
        player.Tick(0.125f, 0.125f, world, enemies.Registry.Alive, Vector3.UnitZ);
        player.Tick(0.125f, 0.25f, world, enemies.Registry.Alive, Vector3.UnitZ);
        player.Crescents.Tick(world, 0.25f, enemies, player);
        world.Dt = 1f;
        player.Crescents.BeforeIngest(enemies.Registry.Alive);
        player.Crescents.Tick(world, 1.25f, enemies, player);
        Assert.That(player.IsDead, Is.True);
        Assert.That(next.Health.Fraction, Is.EqualTo(1f));
        Assert.That(player.Crescents.InFlight.Length, Is.Zero);
        Assert.That(events.Count<CrescentEnded>(), Is.Zero);
    }

    [Test]
    public void ShoulderUsesIncomingDirectionAfterHeroCrosses_DeathSilentlyCancels()
    {
        var events = new RecordingEvents();
        var hero = Character();
        var player = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var body = new EnemySpec(new ContentId("enemy.colossus"), new LocKey("enemy.colossus.name"),
            500f, 2.2f, 8, 40, 300f, false, 20f, 9.5f, 1.35f, 1.8f, 40f, EnemyBehaviourKind.Boss);
        var bossSpec = new BossSpec(new ContentId("boss.colossus"), body.Id,
            new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.66f), new BossPhaseSpec(0.33f) },
            3f, usesAuthoredMaxHp: true);
        var catalog = new ContentCatalog(new[] { hero }, new[] { body }, bosses: new[] { bossSpec });
        var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()),
            8, (agent, _) => new ColossusBehaviour(agent, new ColossusStats()));
        EnemyAgent boss = enemies.SpawnBoss(bossSpec.Id, At(4f));
        var world = new WorldSnapshot(8);
        world.AddEnemy() = new EnemySense { Id = boss.Id, Position = At(4f), ShoulderAxis = -Vector2.UnitY };
        enemies.Ingest(world);
        player.Tick(0.125f, 0.125f, world, enemies.Registry.Alive, Vector3.UnitZ);
        player.Tick(0.125f, 0.25f, world, enemies.Registry.Alive, Vector3.UnitZ);
        player.Crescents.Tick(world, 0.25f, enemies, player);
        world.PlayerPosition = At(8f);
        world.Dt = 0.3f;
        player.Crescents.BeforeIngest(enemies.Registry.Alive);
        player.Crescents.Tick(world, 0.55f, enemies, player);
        Assert.That(events.Single<ColossusPlateHit>().Shoulder, Is.EqualTo(ColossusShoulder.Right));
        Assert.That(player.Crescents.InFlight.Length, Is.EqualTo(1));
        player.ApplyDamage(1000f, 0.6f);
        Assert.That(player.Crescents.InFlight.Length, Is.Zero);
        Assert.That(events.Count<CrescentEnded>(), Is.Zero);
    }

    [Test]
    public void ShieldOnlyDamageCounts_ZeroAppliedDoesNot()
    {
        var health = new Health(new Stat(100f), new ShieldSpec(30f, 4f, 15f), 0f);
        DamageResult shield = health.ApplyDamage(10f, 0f);
        Assert.That(shield.ToHp, Is.Zero);
        Assert.That(shield.ToShield, Is.EqualTo(10f));
        Assert.That(CrescentWaveSystem.CountsAsHit(shield), Is.True);
        Assert.That(CrescentWaveSystem.CountsAsHit(DamageResult.None), Is.False);
    }

    [Test]
    public void HiddenAirborneDeadAndBlockedBodiesSpendNoPierce_AndNeverRepeat()
    {
        var events = new RecordingEvents();
        var hero = Character();
        var bird = new EnemySpec(new ContentId("enemy.vulture"), new LocKey("enemy.vulture.name"), 50f,
            0f, 6, 14, 31f, false, 0f, 1f, 0f, 0f, 40f, EnemyBehaviourKind.Vulture,
            dive: new DiveSpec(7f, 4f, 6f, 4f, 6f, 1f, 10f, 0.6f, 0.4f, 14f, 2f, 0.6f));
        var catalog = new ContentCatalog(new[] { hero }, new[] { Body(), bird },
            new[] { new ModeSpec(new ContentId("mode.test"), new LocKey("mode.name"), 1, true, 0,
                Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>()) });
        var player = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), 8);
        EnemyAgent flying = enemies.Spawn(bird.Id, At(1f));
        Assert.That(flying.IsHidden && !flying.IsVulnerable, Is.True);
        EnemyAgent immune = enemies.Spawn(Enemy, At(2f));
        immune.Health.SetExternalInvulnerable(true);
        EnemyAgent corpse = enemies.Spawn(Enemy, At(3f));
        enemies.ApplyDamage(corpse.Id, 20000f, 0f, player);
        EnemyAgent shielded = enemies.Spawn(Enemy, At(4f));
        shielded.Health.GrantShield(20f, this);
        EnemyAgent firstLive = enemies.Spawn(Enemy, At(5f));
        enemies.Spawn(Enemy, At(6f));
        enemies.Spawn(Enemy, At(7f));
        var world = new WorldSnapshot(8);
        events.Clear();
        float now = 0f;
        void Step(float dt)
        {
            world.Dt = dt;
            now += dt;
            player.Crescents.BeforeIngest(enemies.Registry.Alive);
            player.Tick(dt, now, world, enemies.Registry.Alive, Vector3.UnitZ);
            player.Crescents.Tick(world, now, enemies, player);
        }
        Step(0.125f);
        Step(0.125f);
        Step(0.125f);
        Step(0.125f);
        Step(0.25f);
        var damage = events.Of<EnemyDamaged>();
        Assert.That(damage[0].Blocked, Is.True);
        Assert.That(damage[0].Id, Is.EqualTo(immune.Id));
        Assert.That(damage.Count, Is.EqualTo(4));
        // The temporary granted pool absorbs damage without contributing to DamageResult.Applied.
        Assert.That(shielded.Health.GrantedShield, Is.EqualTo(10f));
        Assert.That(events.Single<CrescentEnded>().Wave.Hits, Is.EqualTo(3));
        var first = events.Of<CrescentHit>()[0];
        Assert.That(first.EnemyId, Is.EqualTo(firstLive.Id));
        Assert.That(first.Damage.ToHp, Is.EqualTo(10f));
        Assert.That(first.FirstHit, Is.True);
        Assert.That(flying.Health.Fraction, Is.EqualTo(1f));
        Assert.That(immune.Health.Fraction, Is.EqualTo(1f));
    }
}
