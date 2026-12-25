using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaFlowTests
{
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
    private ContentCatalog _catalog;
    private RunSession _run;
    private RunState State => _run.State;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private DomainEventHub _hub;
    private WorldSnapshot _world;
    private IntentBuffer _intents;
    private SeededRandom _random;
    private int _floors, _starts, _clears, _ends, _legacy;
    private bool _blocked;
    private readonly Vector3[] _pads = new Vector3[12];

    [OneTimeSetUp]
    public void ReadContent()
    {
        _catalog = ArenaDiskTests.Catalog();
        for (int i = 0; i < 3; i++)
        {
            _pads[i] = new Vector3(i * 9 - 9, 0, 16);
            _pads[i + 3] = new Vector3(16, 0, i * 9 - 9);
            _pads[i + 6] = new Vector3(i * 9 - 9, 0, -16);
            _pads[i + 9] = new Vector3(-16, 0, i * 9 - 9);
        }
    }

    private void Start(int seed = 9, string hero = "ranger")
    {
        _floors = _starts = _clears = _ends = _legacy = 0;
        _blocked = false;
        _hub = new DomainEventHub();
        _hub.Subscribe<StageArrived>(_ => _floors++);
        _hub.Subscribe<StageCleared>(_ => _legacy++);
        _hub.Subscribe<ModeFinished>(_ => _legacy++);
        _hub.Subscribe<RunSnapshotTaken>(_ => _legacy++);
        _hub.Subscribe<ShardsAwarded>(_ => _legacy++);
        _hub.Subscribe<ArenaWaveStarted>(_ => _starts++);
        _hub.Subscribe<ArenaWaveCleared>(_ => _clears++);
        _hub.Subscribe<RunEnded>(_ => _ends++);
        _intents = new IntentBuffer();
        _random = new SeededRandom(seed);
        _run = new RunSession(_catalog, _random, _hub, _intents,
            new RunRecorder(_random, new FixedClock(default), _hub), 64, 28, 64);
        _world = new WorldSnapshot(64)
        {
            Dt = .05f,
            SpawnPoints = _pads,
            ClearApproach = (_, _, _) => !_blocked
        };
        _run.Start(RunConfig.ArenaPractice(new ContentId("character." + hero), seed));
        _enemies = Read<EnemySystem>("Enemies");
        _combat = Read<PlayerCombat>("Combat");
    }

    private T Read<T>(string property) => (T)typeof(RunState).GetProperty(property, Internal).GetValue(State);

    [TearDown]
    public void Stop()
    {
        _run?.End();
        _hub?.Dispose();
    }

    private void Step(int missing = 0, bool close = false)
    {
        _world.EnemyCount = 0;
        foreach (var a in _enemies.Registry.Alive)
        {
            if (a.Id == missing)
                continue;
            ref var sense = ref _world.AddEnemy();
            sense.Id = a.Id;
            sense.Position = close ? Vector3.UnitX * 1.2f : a.Position;
            sense.HasLineOfSight = true;
        }
        _intents.Clear();
        _run.Tick(_world);
    }

    private void Until(Func<bool> done)
    {
        for (int i = 0; i < 400 && !done() && _run.IsRunning; i++)
            Step();
        Assert.IsTrue(done(), $"Wave {State.ArenaWave} at {State.Time} with {State.EnemiesLeft} left");
    }

    private void Kill(int id) => _enemies.ApplyDamage(id, 10000, State.Time, _combat);

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void SingleDirectorAndHeldMovement(string hero)
    {
        Start(hero: hero);
        Assert.IsNull(typeof(RunSession).GetField("_director", Internal).GetValue(_run));
        Assert.IsNull(typeof(RunSession).GetField("_flow", Internal).GetValue(_run));
        _world.MoveInput = Vector2.UnitX;
        Step();
        Assert.AreEqual((1, 1, 5, 1), (_floors, _starts, State.EnemiesLeft, State.ArenaWarnings));
        Assert.IsTrue(_intents.HasPlayerMove);
        Assert.Greater(State.PlayerVelocity.X, 0);
        _world.Dt = 0;
        for (int i = 0; i < 50; i++)
            Step();
        Assert.AreEqual(.05f, State.ArenaTotals.Elapsed);
        _world.Dt = .05f;
        for (int i = 0; i < 19; i++)
            Step();
        Assert.AreEqual(0, State.ArenaReleased);
        Step();
        Assert.AreEqual(1, State.ArenaReleased);
        _run.End();
        _run.End();
        Assert.AreEqual((1, 0, 0, 0), (_ends, _legacy, _clears, State.ArenaWarnings));
    }

    [Test]
    public void EmptyGapAndOverdueClaimsDoNotClear()
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        for (int i = 1; i <= 5; i++)
            Kill(State.ArenaEnemyId(i));
        Step();
        Assert.AreEqual((1, 1, 1), (State.ArenaWave, _starts, _clears));
        Step();
        Assert.AreEqual((2, 6), (State.ArenaWave, State.EnemiesLeft));
        Until(() => State.ArenaReleased == 4);
        for (int i = 1; i <= 4; i++)
            Kill(State.ArenaEnemyId(i));
        _world.HostileClaims = 6;
        for (int i = 0; i < 220; i++)
            Step();
        Assert.AreEqual((0, 0, 2, 1), (_enemies.LivingCount(), State.ArenaWarnings, State.EnemiesLeft, _clears));
        _world.HostileClaims = 0;
        Step();
        Assert.AreEqual(1, State.ArenaWarnings);
        Until(() => State.ArenaReleased == 6);
        Kill(State.ArenaEnemyId(5));
        Step();
        Assert.AreEqual(1, State.EnemiesLeft);
        Kill(State.ArenaEnemyId(6));
        Step();
        Assert.AreEqual((2, 2, 11L, 388d), (_starts, _clears, State.ArenaTotals.Kills, State.ArenaTotals.Damage));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DeathWinsEvenWithFinalFriendlyProjectile(bool mutual)
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        for (int i = 1; i <= 4; i++)
            Kill(State.ArenaEnemyId(i));
        Step();
        var last = State.ArenaEnemyId(5);
        Assert.IsTrue(_enemies.Registry.TryGet(last, out var agent));
        var shots = Read<ProjectileSystem>("Projectiles");
        void Fire(Vector3 to, ShotSide side) => shots.Fire(new Projectile(new ContentId("shot.test"), 0,
            to + Vector3.UnitX, to, 1000, .5f, 900, side), State.Time);
        Fire(Vector3.Zero, ShotSide.AtPlayer);
        if (mutual)
            Fire(agent.Position, ShotSide.AtEnemies);
        var before = (State.Level, State.Xp);
        _world.Dt = .5f;
        Step();
        Assert.IsFalse(_run.IsRunning);
        Assert.AreEqual(before, (State.Level, State.Xp));
        var t = State.ArenaTotals;
        Assert.AreEqual(mutual ? 5 : 4, t.Kills);
        Assert.AreEqual(mutual ? 180 : 144, t.Damage);
        Assert.AreEqual(mutual ? 0 : 1, State.EnemiesLeft);
        Assert.AreEqual((0, 0, 0, 1), (_clears, _legacy, State.ArenaWarnings, _ends));
        Assert.AreEqual(0, t.BaseDue);
        Assert.IsFalse(_intents.HasPlayerMove);
        _run.End();
        Assert.Throws<InvalidOperationException>(() => _run.Tick(_world));
        Assert.AreEqual(t, State.ArenaTotals);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LossRewarnsAndPreservesDamageWithoutReusingAnId(bool clearRegistry)
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        int first = State.ArenaEnemyId(1);
        _enemies.ApplyHeroDamage(first, 9, State.Time, _combat);
        if (clearRegistry)
            _enemies.Registry.Clear();
        Step(first);
        Assert.AreEqual(0, State.ArenaEnemyId(1));
        Assert.AreEqual(5, State.EnemiesLeft);
        var lostAt = State.Time;
        Until(() => State.ArenaEnemyId(1) > 0);
        int second = State.ArenaEnemyId(1);
        Assert.Greater(second, 5);
        Assert.GreaterOrEqual(State.Time - lostAt, .999f);
        Kill(first);
        _enemies.Despawn(second);
        Step();
        Until(() => State.ArenaReleased == 5);
        var final = State.ArenaEnemyId(1);
        Kill(second);
        Kill(final);
        Kill(final);
        var fake = new EnemyDied(final, new ContentId("enemy.frog"), default);
        _hub.Publish(fake);
        _hub.Publish(fake);
        _hub.Publish(new EnemyDamaged(final, 900, 0, true));
        Step();
        Assert.AreEqual((1L, 36d, 4), (State.ArenaTotals.Kills, State.ArenaTotals.Damage, State.EnemiesLeft));
    }

    [Test]
    public void PoisonPetAndSelfDamageHaveSingleOwnership()
    {
        Start();
        Until(() => State.ArenaReleased == 1);
        int id = State.ArenaEnemyId(1);
        _enemies.ApplyDamageFrom(id, 6, State.Time, _combat, Vector3.Zero);
        _enemies.Poison(id, 4, 2);
        _world.Dt = .5f;
        Step();
        Assert.AreEqual(8, State.ArenaTotals.Damage);
        var other = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * 10);
        typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.ChainFuseAt)).SetValue(other, State.Time);
        Step();
        Assert.AreEqual(10, State.ArenaTotals.Damage);
        Assert.AreEqual(0, State.ArenaTotals.Kills);
        _enemies.Execute(id, State.Time, _combat);
        Step();
        Assert.AreEqual((1L, 36d), (State.ArenaTotals.Kills, State.ArenaTotals.Damage));
    }

    [Test]
    public void RepeatableSummonsNeverBlockOrPay()
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        var frog = new ContentId("enemy.frog");
        var summon = _enemies.SpawnSummon(frog, Vector3.UnitX * 10);
        Kill(summon.Id);
        Assert.AreEqual((0f, 0), (_enemies.PendingXp, _enemies.PendingKills));
        _enemies.SpawnSummon(frog, Vector3.UnitX * 11);
        for (int i = 1; i <= 5; i++)
            Kill(State.ArenaEnemyId(i));
        Step();
        Assert.AreEqual((1, 5L, 216d, 0), (_clears, State.ArenaTotals.Kills, State.ArenaTotals.Damage, _enemies.LivingCount()));
    }

    [TestCase(.05f)]
    [TestCase(1f)]
    public void FiniteSplitWaitsForBurstAndAllThreeChildren(float delta)
    {
        Start();
        // No shipped opening draws a brood. Substitute the last body before
        // admission to exercise native child production without changing content.
        object arena = Read<object>("Arena");
        var plan = (ArenaWavePlan)arena.GetType().GetProperty("Plan", Internal).GetValue(arena);
        var rows = (ArenaArrival[])typeof(ArenaWavePlan).GetField("Entries", Internal).GetValue(plan);
        rows[4] = new ArenaArrival(5, 1, new ContentId("enemy.brood"), ArenaRole.Required,
            ArenaSector.East, false, 0, 12, 24);
        Until(() => State.ArenaReleased == 3);
        for (int i = 1; i <= 3; i++)
            Kill(State.ArenaEnemyId(i));
        Until(() => State.ArenaReleased == 5);
        Kill(State.ArenaEnemyId(4));
        int mother = State.ArenaEnemyId(5);
        Kill(mother);
        _world.Dt = delta;
        Step();
        _world.Dt = .05f;
        Assert.AreEqual((3, 0), (State.EnemiesLeft, _clears));
        Until(() => State.ArenaReleased == 8);
        for (int i = 6; i <= 8; i++)
        {
            Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(i), out var child));
            Assert.AreEqual(mother, child.OwnerId);
            Kill(child.Id);
            Step();
            Assert.AreEqual(8 - i, State.EnemiesLeft);
        }
        Assert.AreEqual((1, 8L), (_clears, State.ArenaTotals.Kills));
    }

    private void ResolveFrame()
    {
        if (!_run.IsRunning)
            return;
        foreach (var a in _enemies.Registry.Alive)
            if (a.IsAlive)
                Kill(a.Id);
        Step();
    }

    [TestCase(0)]
    [TestCase(9)]
    [TestCase(-505)]
    public void IdenticalFactsRepeatAndPlacementCannotMoveTheNextDraw(int seed)
    {
        var traces = new List<(int, int, int, ArenaTotals, RandomState)>();
        var plans = new List<ArenaArrival[]>();
        var draws = new List<RandomState>();
        RandomState final = default;
        for (int pass = 0; pass < 3; pass++)
        {
            Start(seed);
            int bodies = 0;
            Vector3 warning = default;
            _hub.Subscribe<ArenaWarning>(w =>
            {
                if (w.Ordinal == 1 && w.Progress == 0)
                    warning = w.Position;
            });
            _hub.Subscribe<ArenaWaveStarted>(e =>
            {
                if (pass == 0)
                {
                    plans.Add(State.ArenaArrivals.ToArray());
                    draws.Add(_random.Capture());
                }
                else
                {
                    Assert.AreEqual(plans[e.Wave - 1], State.ArenaArrivals.ToArray());
                    Assert.AreEqual(draws[e.Wave - 1], _random.Capture());
                }
            });
            _hub.Subscribe<EnemySpawned>(s =>
            {
                bodies++;
                Assert.AreEqual(plans[State.ArenaWave - 1][State.ArenaReleased].Id, s.SpecId);
            });
            _blocked = pass == 2;
            for (int i = 0; i < 1000 && _run.IsRunning; i++)
            {
                if (i == 80)
                    _blocked = false;
                if (pass == 2 && i == 85)
                    _world.PlayerPosition = warning;
                if (i == 86)
                    _world.PlayerPosition = default;
                ResolveFrame();
                var trace = (State.ArenaReleased, State.EnemiesLeft, State.ArenaWarnings,
                    State.ArenaTotals, _random.Capture());
                if (pass == 0)
                    traces.Add(trace);
                if (pass == 1)
                    Assert.AreEqual(traces[i], trace);
            }
            Assert.IsTrue(State.ArenaBossReserved);
            Assert.AreEqual((1, 4, 4, 1, 0), (_floors, _starts, _clears, _ends, _legacy));
            Assert.AreEqual(28, bodies);
            Assert.AreEqual(28, State.ArenaTotals.Kills);
            Assert.AreEqual(984, State.ArenaTotals.Damage);
            if (pass == 0)
                final = _random.Capture();
            Assert.AreEqual(final, _random.Capture());
            if (pass == 1)
                Assert.AreEqual(traces.Count * .05f, State.Time, .001f);
            TestContext.WriteLine($"seed={seed} pass={pass} time={State.Time:F3} nextSpawn={_random.Spawn.NextInt(0, 1000000)}");
            Stop();
        }
    }

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void WarmAutomaticCombatAtCloseRange(string hero)
    {
        Start(hero: hero);
        Until(() => State.ArenaReleased == 1);
        // Keep the hero alive and report enemies in reach. Use the actual
        // attacks, AI, projectiles and damage pipeline throughout.
        void Approach()
        {
            _combat.Health.Heal(100);
            Step(close: true);
        }
        for (int i = 0; i < 1000 && State.ArenaWave < 3 && _run.IsRunning; i++)
            Approach();
        Assert.AreEqual(3, State.ArenaWave);
        double before = State.ArenaTotals.Damage;
        Assert.Greater(before, 0);
        AllocationAssert.None(Approach, 120);
        Assert.Greater(State.ArenaTotals.Damage, before);

        // Repeat on a new session to catch per-run buffer growth even when
        // the first use of a combat event has already warmed the runtime.
        Stop();
        Start(hero: hero);
        AllocationAssert.None(Approach, 160);
        Assert.Greater(State.ArenaTotals.Damage, 0);
    }

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void WarmCombatIncludingDrawsAndTerminal(string hero)
    {
        Start(hero: hero);
        AllocationAssert.None(ResolveFrame, 600);
        Assert.IsTrue(State.ArenaBossReserved);
    }
}
