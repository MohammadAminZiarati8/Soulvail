using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class CrescentDanceTests
{
    internal static readonly ContentId Hero = new("character.dervish");
    internal static readonly ContentId Enemy = new("enemy.target");
    private static readonly ContentId Mode = new("mode.test");
    private const int Capacity = 16;

    internal static CharacterSpec Character(float rate = 2f, float speed = 16f, float acquire = 12f,
        MovementSkillSpec skill = null, int flowThreshold = 5, int tranceShots = 3) =>
        new(Hero, new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(acquire, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.CrescentWave, 10f, rate, 12f, 360f, 0.25f, speed, 1f,
                waveHits: 3, twinHits: 5, twinHalfWidth: 1.5f, twinDamageMultiplier: 1.5f,
                flowThreshold: flowThreshold, tranceShots: tranceShots),
            new FocusSpec(0.4f, 1f, 1f),
            skill ?? new MovementSkillSpec(MovementSkillKind.None, 6f, 0.3f, 3f, 0.15f, 0f, 0f, 0.05f));

    internal static EnemySpec Body(float hp = 10000f, bool light = false) =>
        new(Enemy, new LocKey("enemy.target"), hp, 2f, 1, 4, 12f, false, 8f, 1.2f, 0.4f, 0.6f,
            30f, EnemyBehaviourKind.Static, bodyRadius: 0.5f, isLight: light);

    public static (RunSession Run, WorldSnapshot World, RecordingEvents Events) Start(
        Vector3[] positions, float rate = 2f, float speed = 16f, float hp = 10000f, float acquire = 12f,
        bool silent = false, int stages = 0, RecordingIntents intents = null, MovementSkillSpec skill = null,
        CharacterSpec hero = null, bool light = false, EnemySpec body = null)
    {
        var mode = new ModeSpec(Mode, new LocKey("mode.name"), 1, stages == 0, stages,
            Scalings.Design(), Scalings.Xp(), stages == 0 ? Array.Empty<RosterEntry>() : new[] { new RosterEntry(Enemy, 1) },
            new[] { new ArenaEntry(new ContentId("arena.test")) }, hasFreePick: true, hasSanctum: false,
            scriptedStages: stages == 0 ? null : new[] { new ScriptedStage(1, new[] { new ScriptedSpawn(1, Enemy, 1) }) });
        hero ??= Character(rate, speed, acquire, skill);
        var catalog = new ContentCatalog(new[] { hero }, new[] { body ?? Body(hp, light) }, new[] { mode });
        var log = new RecordingEvents();
        IDomainEvents events = silent ? new SilentEvents() : log;
        var random = new FixedRandom(1, new float[1024]);
        var run = new RunSession(catalog, random, events, intents ?? new RecordingIntents(),
            new RunRecorder(random, new FixedClock(default), events), Capacity, Capacity, 8);
        var world = new WorldSnapshot(Capacity);
        var initial = new SpawnPlan.Entry[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            initial[i] = new SpawnPlan.Entry(Enemy, positions[i]);
            world.AddEnemy() = new EnemySense { Id = i + 1, Position = positions[i], HasLineOfSight = true };
        }
        run.Start(new RunConfig(Mode, hero.Id, 1, 1, new SpawnPlan(initial), null));
        return (run, world, log);
    }

    internal static void Tick(RunSession run, WorldSnapshot world, float dt)
    {
        world.Dt = dt;
        run.Tick(world);
    }

    [Test]
    public void EmptyRangeAndLostDraw_DoNotAdvanceTheCombo()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 13f }, acquire: 15f);
        Tick(run, world, 1f);
        Assert.That(log.Count<CrescentStarted>(), Is.Zero);
        Assert.That(log.Count<TargetChanged>(), Is.Zero);
        world.Enemies[0].Position = Vector3.UnitZ * 4f;
        Tick(run, world, 0.125f);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, 0.125f);
        Assert.That(log.Count<CrescentReleased>(), Is.Zero);
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 0.375f);
        Tick(run, world, 0.125f);
        Assert.That(log.Count<CrescentStarted>(), Is.EqualTo(2));
        Assert.That(log.Single<CrescentReleased>().Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
    }

    [Test]
    public void TapDuringPreparation_UsesLiveReachAndLead_ThenSwitchesWithoutTurningAnOldWave()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 4f, Vector3.UnitX * 10f }, acquire: 8f);
        Tick(run, world, 0.01f);
        Assert.That(log.Single<CrescentStarted>().Facing, Is.EqualTo(Vector3.UnitZ));
        run.FocusTarget(world.Enemies[1].Position);
        world.Enemies[1].Velocity = Vector3.UnitZ * 4f;
        Tick(run, world, 0.13f);
        Assert.That(log.Of<TargetChanged>()[^1].IsFocused, Is.True);
        Vector3 aim = ProjectileLead.Solve(Vector3.Zero, world.Enemies[1].Position, world.Enemies[1].Velocity, 16f);
        Vector3 direction = Vector3.Normalize(aim);
        Assert.That(log.Single<CrescentReleased>().Wave.Direction, Is.EqualTo(direction));
        world.Enemies[1].BehindCover = true;
        Tick(run, world, 0.38f);
        Tick(run, world, 0.13f);
        Assert.That(run.State.InFlightCrescents[0].Direction, Is.EqualTo(direction));
        Assert.That(run.State.InFlightCrescents[1].Direction, Is.EqualTo(Vector3.UnitZ));
        Assert.That(run.State.InFlightCrescents[1].Stroke, Is.EqualTo(CrescentStroke.Left));
    }

    [Test]
    public void LateFrame_ReleasesOldStrokeBeforeNextStart_AndDefersTravelOneTick()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 8f }, rate: 20f);
        Tick(run, world, 0.01f);
        log.Clear();
        Tick(run, world, 0.051f);
        Assert.That(log.All[0], Is.TypeOf<CrescentReleased>());
        Assert.That(log.Single<CrescentReleased>().Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
        var stroke = log.Single<CrescentStarted>();
        Assert.That(stroke.Stroke, Is.EqualTo(CrescentStroke.Left));
        Assert.That(stroke.DrawSeconds, Is.EqualTo(0.0125f));
        Assert.That(stroke.SwingSeconds, Is.EqualTo(0.05f));
        Assert.That(run.State.InFlightCrescents[0].Travelled, Is.Zero);
        Tick(run, world, 0.02f);
        Assert.That(run.State.InFlightCrescents[0].Travelled, Is.EqualTo(0.32f).Within(1e-5f));
        Assert.That(run.State.InFlightCrescents[1].Travelled, Is.Zero);
    }

    [Test]
    public void StopsReversalsAndStrafing_PreserveEveryRelease()
    {
        var stationary = Releases(false);
        var moving = Releases(true);
        Assert.That(moving.Count, Is.EqualTo(stationary.Count));
        Assert.That(moving.Count, Is.GreaterThanOrEqualTo(9));
        var cycle = new[] { CrescentStroke.Right, CrescentStroke.Left, CrescentStroke.Twin };
        for (int i = 0; i < moving.Count; i++)
        {
            CrescentWave wave = moving[i].Wave;
            CrescentWave still = stationary[i].Wave;
            Assert.That(moving[i].Time, Is.EqualTo(stationary[i].Time));
            Assert.That((wave.ReleaseId, wave.Stroke, wave.Damage, wave.Speed, wave.HalfWidth, wave.HitLimit, wave.Range),
                Is.EqualTo((still.ReleaseId, still.Stroke, still.Damage, still.Speed, still.HalfWidth, still.HitLimit, still.Range)));
            bool twin = i % 3 == 2;
            Assert.That(wave.ReleaseId, Is.EqualTo(i + 1));
            Assert.That(wave.Stroke, Is.EqualTo(cycle[i % 3]));
            Assert.That(wave.Damage, Is.EqualTo(twin ? 15f : 10f));
            Assert.That(wave.Speed, Is.EqualTo(16f));
            Assert.That(wave.HalfWidth, Is.EqualTo(twin ? 1.5f : 1f));
            Assert.That(wave.HitLimit, Is.EqualTo(twin ? 5 : 3));
            Assert.That(wave.Range, Is.EqualTo(12f));
        }
    }

    private static List<(float Time, CrescentWave Wave)> Releases(bool moving)
    {
        // Isolate the ordinary three-stroke cycle across the whole movement trace.
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 8f }, hero: Character(flowThreshold: 20));
        var releases = new List<(float, CrescentWave)>();
        float[] frames = { 0.016f, 0.05f, 0.01f, 0.031f };
        Vector2[] steps = { Vector2.Zero, Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY };
        for (int i = 0; i < 220; i++)
        {
            float dt = frames[i % frames.Length];
            Vector2 input = moving ? steps[(i / 7) % steps.Length] : Vector2.Zero;
            world.MoveInput = input;
            world.PlayerVelocity = new Vector3(input.X, 0f, input.Y) * 3f;
            world.PlayerPosition += world.PlayerVelocity * dt;
            world.Enemies[0].Position = world.PlayerPosition + Vector3.UnitZ * 8f;
            log.Clear();
            Tick(run, world, dt);
            foreach (var release in log.Of<CrescentReleased>())
            {
                var wave = release.Wave;
                Assert.That(wave.Origin, Is.EqualTo(world.PlayerPosition));
                Assert.That(wave.Direction, Is.EqualTo(Vector3.UnitZ));
                releases.Add((run.State.Time, wave));
            }
        }
        return releases;
    }

    [Test]
    public void ClearAndArrival_CancelFlightsSilently()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), hp: 4f, stages: 2);
        world.SpawnPoints = new[] { 12f * Vector3.UnitZ };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
        {
            Tick(run, world, 0.125f);
        }
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = Vector3.UnitZ, HasLineOfSight = true };
        for (int i = 0; i < 10 && log.Count<StageCleared>() == 0; i++)
        {
            Tick(run, world, 0.125f);
        }
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(1));
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
        world.EnemyCount = 0;
        world.HasGate = true;
        Tick(run, world, 12f);
        Tick(run, world, 0.5f);
        Tick(run, world, 0.5f);
        Assert.That(run.State.StageIndex, Is.EqualTo(2));
        Assert.That(log.Count<CrescentEnded>(), Is.Zero);
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
    }

    [Test]
    public void SustainedAttacksAndRecycling_AllocateNothing()
    {
        var intents = new RecordingIntents();
        var (run, world, _) = Start(new[] { Vector3.UnitZ * 6f }, rate: 20f, hp: 1000000f, silent: true, intents: intents);
        world.MoveInput = Vector2.UnitX;
        for (int i = 0; i < 100; i++)
        {
            Tick(run, world, 0.02f);
        }
        Assert.That(run.State.InFlightCrescents.Length, Is.GreaterThan(10));
        AllocationAssert.None(() =>
        {
            intents.Clear();
            Tick(run, world, 0.02f);
        }, 500);
    }
}
