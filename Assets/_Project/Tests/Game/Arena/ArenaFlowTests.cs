using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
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

    private static readonly string[] Paths =
    {
        "ranger.marksman", "ranger.skirmisher", "ranger.echo-archer",
        "packleader", "axe-master", "soul-bond", "bladedancer"
    };

    private PathSpec StartPath(string key)
    {
        var path = _catalog.Path(new ContentId("path." + key));
        Start(hero: path.CharacterId.Value.Substring("character.".Length));
        Assert.Contains(path.Id, State.PathCandidates.ToArray());
        return path;
    }

    private void ValidateBuild()
    {
        // Exercise the existing v1 value and catalog guards without writing a checkpoint.
        var active = Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt).ToList();
        if (State.VolleyEvery > 0)
            active.Add(new ContentId("skill.ranger.volley"));
        var build = new ArenaBuild(default, Vector2.UnitY, default, State.PlayerHp, State.PlayerShield,
            State.Level, State.Xp, State.SkillPoints, State.PathId, State.TakenNodeIds,
            State.ManualSkillIds, active, Array.Empty<ContentId>());
        var boundary = ArenaDiskTests.Snapshot(2);
        new ArenaSnapshot(boundary.Stamp, State.CharacterId, 9, ArenaPhase.Opening,
            boundary.Totals, boundary.Plan, build).ValidateContent(_catalog);
        Assert.AreEqual(State.PathId, build.PathId);
        Assert.AreEqual(State.Xp, build.Xp);
        Assert.AreEqual(State.Level - 1, build.Pending + build.Taken.Count);
    }

    [Test]
    public void DelayedChoiceAndEveryPurchaseAtCap([ValueSource(nameof(Paths))] string key)
    {
        var path = StartPath(key);
        var tracker = Read<LevelTracker>("Progression");
        var profile = new ArenaXpProfile(_catalog.Mode(State.ModeId).Xp);
        float hp = State.PlayerMaxHp, damage = _combat.Weapon.Damage.Value;
        var runner = Read<SkillRunner>("Skills");
        for (int wave = 1; wave <= 12; wave++)
        {
            tracker.Grant(profile.Budget(wave, tracker.IsMaxLevel));
            Step();
            Assert.AreEqual((State.Level - 1, 0, false, State.Level >= 11),
                (State.SkillPoints, State.TakenNodeCount, State.HasOffer, State.IsPathChoiceOpen));
            Assert.AreEqual(hp * (1 + (State.Level - 1) * .03f), State.PlayerMaxHp, .001f);
            Assert.AreEqual(damage * (1 + (State.Level - 1) * .02f), _combat.Weapon.Damage.Value, .001f);
        }
        Assert.AreEqual((30, 29, 0f, default(ContentId)), (State.Level, State.SkillPoints, State.Xp, State.PathId));
        ValidateBuild();
        _run.ChoosePath(path.Id);
        ValidateBuild();
        Assert.AreEqual((29, 29, path.Id), (State.SkillPoints, State.TreeNodeCount, State.PathId));
        Assert.IsTrue(_catalog.TryGetTreeFor(State.CharacterId, out var tree));
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
        {
            for (int rank = 1; rank <= branch.TierCount; rank++)
            {
                var id = branch.Tier(rank)[0];
                Assert.IsTrue(State.IsNodeAvailable(id), id.Value);
                _run.TakeNode(id);
                Assert.AreEqual(29, State.SkillPoints + State.TakenNodeCount);
                Assert.Throws<InvalidOperationException>(() => _run.TakeNode(id));
            }
        }
        _run.SettleFullTree();
        Assert.AreEqual((0, 29, 20), (State.SkillPoints, State.TakenNodeCount, path.NodeCount));
        Assert.AreSame(runner, Read<SkillRunner>("Skills"));
        Assert.GreaterOrEqual(State.OwnedActiveCount, 2);
        ContentId first = State.SkillIdAt(0), second = State.SkillIdAt(1);
        _run.SetAutoCast(first, false);
        _run.SetAutoCast(second, false);
        _run.SetAutoCast(first, true);
        _run.SetAutoCast(second, false);
        Assert.AreEqual((1, default(ContentId), second, true), (State.ManualSlotCount, State.ManualSlotAt(0),
            State.ManualSlotAt(1), State.IsAutoCast(first)));
        if (State.VolleyEvery > 0)
        {
            var volley = new ContentId("skill.ranger.volley");
            _run.SetAutoCast(volley, false);
            Assert.AreEqual(volley, State.ManualSlotAt(0));
        }
        ValidateBuild();
        Until(() => State.ArenaReleased == 5);
        for (int i = 1; i <= 5; i++)
            Kill(State.ArenaEnemyId(i));
        Step();
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual((30, 0, 29, 0f, path.Id, second), (State.Level, State.SkillPoints,
            State.TakenNodeCount, State.Xp, State.PathId, State.ManualSlotAt(1)));
    }

    [Test]
    public void BaseOnlyThenFreeChoiceAndGates([ValueSource(nameof(Paths))] string key)
    {
        var path = StartPath(key);
        var tracker = Read<LevelTracker>("Progression");
        tracker.Grant(918);
        Step();
        _run.ChoosePath(path.Id);
        Assert.AreEqual((10, 9, default(ContentId)), (State.Level, State.SkillPoints, State.PathId));
        _catalog.TryGetTreeFor(State.CharacterId, out var tree);
        _run.TakeNode(tree.Branches[0].Tier(1)[0]);
        ValidateBuild();
        tracker.Grant(81);
        Step();
        var movement = (State.MovementSkillCooldownFraction, State.MovementSkillReadyCharges, State.AxesInHand, State.FlowPoints);
        var foreign = _catalog.Path(new ContentId(key == "bladedancer" ? "path.axe-master" : "path.bladedancer"));
        _run.ChoosePath(foreign.Id);
        Assert.IsTrue(State.IsPathChoiceOpen);
        _run.ChoosePath(path.Id);
        _run.ChoosePath(foreign.Id);
        Assert.AreEqual((path.Id, 9, 1, false), (State.PathId, State.SkillPoints, State.TakenNodeCount, State.IsPathChoiceOpen));
        ValidateBuild();
        Assert.Throws<KeyNotFoundException>(() => _run.TakeNode(foreign.Skills[0].Ranks.Tier(1)[0]));
        Assert.Throws<InvalidOperationException>(() => _run.TakeNode(path.Skills[0].Ranks.Tier(2)[0]));
        Assert.Throws<InvalidOperationException>(() => _run.TakeNode(path.Skills[5].Ranks.Tier(1)[0]));
        Assert.AreEqual(9, State.SkillPoints);
        Assert.AreEqual(new[] { 11, 11, 14, 14, 17, 20 }, path.Skills.Select(skill => skill.UnlockLevel));
        for (int level = 11; level <= 20; level++)
        {
            foreach (var skill in path.Skills)
            {
                var id = skill.Ranks.Tier(1)[0];
                Assert.AreEqual(skill.UnlockLevel == level, State.IsNodeAvailable(id), id.Value);
                if (skill.UnlockLevel == level)
                    _run.TakeNode(id);
            }
            if (level == 11)
                Assert.AreEqual(movement, (State.MovementSkillCooldownFraction, State.MovementSkillReadyCharges,
                    State.AxesInHand, State.FlowPoints));
            Assert.AreEqual(level - 1, State.SkillPoints + State.TakenNodeCount);
            if (level < 20)
            {
                tracker.Grant(tracker.XpToNext);
                Step();
            }
        }
        Assert.AreEqual((20, 7, 12), (State.Level, State.TakenNodeCount, State.SkillPoints));
        ValidateBuild();
    }

    [Test]
    public void RemovedRankRefundOnlyOnLegacyRestore([ValueSource(nameof(Paths))] string key)
    {
        var path = StartPath(key);
        var ranks = path.Skills[0].Ranks;
        ContentId root = ranks.Tier(1)[0];
        var removed = new ContentId(root.Value + "-" + (ranks.TierCount + 1));
        void Restore(params ContentId[] taken)
        {
            _run.End();
            var snapshot = new RunSnapshot(RunSnapshot.CurrentVersion, ArenaAccess.Jungle, path.CharacterId,
                9, 1, _random.Capture(), 70, 0, 12, DateTimeOffset.UnixEpoch, 11, .25f, 10 - taken.Length, taken,
                new ContentId[SkillRunner.MaxManualSlots], default, Array.Empty<ContentId>(),
                Array.Empty<ContentId>(), Array.Empty<ContentId>());
            _run.Start(new RunConfig(ArenaAccess.Jungle, path.CharacterId, 9, 1, SpawnPlan.Empty, snapshot));
        }
        Restore(root, removed);
        Assert.AreEqual((path.Id, 9, 1), (State.PathId, State.SkillPoints, State.TakenNodeCount));
        Restore(State.TakenNodeIds.ToArray());
        Assert.AreEqual((path.Id, 9, 1), (State.PathId, State.SkillPoints, State.TakenNodeCount));
        Assert.Throws<ArgumentException>(() => Restore(root, removed, removed));
    }

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void SameFrameKillsGrowTwiceAndKeepMissingHealth(string hero)
    {
        Start(hero: hero);
        Assert.AreEqual((1, 0f, 0, 0), (State.Level, State.Xp, State.SkillPoints, State.TakenNodeCount));
        float hp = State.PlayerMaxHp;
        var damage = _combat.Weapon.Damage;
        damage.Add(new Modifier(ModifierKind.Flat, 3, this));
        damage.Add(new Modifier(ModifierKind.PercentAdd, .1f, this));
        damage.Add(new Modifier(ModifierKind.PercentMult, .25f, this));
        Until(() => State.ArenaReleased == 5);
        _combat.ApplyDamage(20, State.Time);
        var runner = Read<SkillRunner>("Skills");
        var levels = new List<int>();
        var grants = new List<float>();
        _hub.Subscribe<LeveledUp>(e => levels.Add(e.Level));
        _hub.Subscribe<XpChanged>(e => grants.Add(e.Gained));
        for (int i = 5; i >= 1; i--)
            Kill(State.ArenaEnemyId(i));
        Assert.AreEqual((0f, 0), (_enemies.PendingXp, _enemies.PendingKills));
        _world.Dt = 0;
        Step();
        Assert.AreEqual(1, State.Level);
        _world.Dt = .05f;
        Step();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual((3, 2, 0), (State.Level, State.SkillPoints, State.TakenNodeCount));
        Assert.AreSame(runner, Read<SkillRunner>("Skills"));
        Assert.AreSame(_combat, Read<PlayerCombat>("Combat"));
        Assert.AreEqual(hp * 1.06f, State.PlayerMaxHp, .001f);
        Assert.AreEqual(State.PlayerMaxHp - 20, State.PlayerHp, .001f);
        Assert.AreEqual((damage.Base + 3) * 1.14f * 1.25f, damage.Value, .001f);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(new[] { 2, 3 }, levels);
        Assert.AreEqual(new[] { 81f }, grants);
        Assert.AreEqual(State.PlayerMaxHp - 20, State.PlayerHp, .001f);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void IndividualSharesFollowOrdinalsNotKillOrder(bool reverse)
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        var grants = new List<float>();
        _hub.Subscribe<XpChanged>(e => grants.Add(e.Gained));
        for (int i = 1; i <= 5; i++)
        {
            int ordinal = reverse ? 6 - i : i;
            int id = State.ArenaEnemyId(ordinal);
            if (i == 1)
                _enemies.ApplyDamageFrom(id, 1000, State.Time, _combat, Vector3.Zero);
            else
                Kill(id);
            Step();
            Assert.AreEqual(i, grants.Count);
            Assert.AreEqual(ordinal == 1 ? 17 : 16, grants[i - 1]);
        }
        Assert.AreEqual((3, 2, 1), (State.Level, State.SkillPoints, _clears));
    }

    [Test]
    public void EnemyDamageAndUnappointedBodiesCannotFarmXpOrHealing()
    {
        Start();
        Until(() => State.ArenaReleased == 5);
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float hp = State.PlayerHp;
        int first = State.ArenaEnemyId(1);
        typeof(EnemySystem).GetMethod("SelfDamage", Internal).Invoke(_enemies, new object[] { first, 99f, State.Time, _combat });
        var extra = _enemies.Spawn(new ContentId("enemy.frog"), Vector3.UnitZ * 10);
        Kill(extra.Id);
        Step();
        Assert.AreEqual((0, 0f, hp, 0L, 36d, 5), (State.ArenaEnemyId(1), State.Xp, State.PlayerHp,
            State.ArenaTotals.Kills, State.ArenaTotals.Damage, State.EnemiesLeft));
        Until(() => State.ArenaEnemyId(1) != 0);
        int fresh = State.ArenaEnemyId(1);
        Assert.Greater(fresh, first);
        _enemies.Poison(fresh, 1000, 1);
        Until(() => State.ArenaTotals.Kills == 1);
        Assert.AreEqual((17f, hp + 4, 72d), (State.Xp, State.PlayerHp, State.ArenaTotals.Damage));
        Kill(State.ArenaEnemyId(2));
        _run.End();
        Assert.AreEqual((17f, hp + 4, 1L, 0), (State.Xp, State.PlayerHp, State.ArenaTotals.Kills, _clears));
    }

    [Test]
    public void LateGrowthWithRanksAndRunningStormKeepsTheSameClocksAndHound()
    {
        Start(hero: "beastmaster");
        var tracker = Read<LevelTracker>("Progression");
        tracker.Grant(5917);
        Step();
        _run.ChoosePath(new ContentId("path.axe-master"));
        _catalog.TryGetTreeFor(State.CharacterId, out var tree);
        foreach (var branch in tree.Branches)
            for (int i = 1; i <= branch.TierCount; i++)
                _run.TakeNode(branch.Tier(i)[0]);
        var storm = new ContentId("skill.axe-master.axe-storm");
        _run.TakeNode(storm);
        _run.SetAutoCast(storm, false);
        _run.CastSkill(0);
        _run.MovementSkill();
        Step();
        var pet = Read<PetSystem>("Pets").Pets[0];
        var before = (State.MovementSkillCooldownFraction, State.MovementSkillReadyCharges, State.AxesInHand,
            State.SkillCooldownFraction(State.OwnedActiveCount - 1), State.AxeStorm);
        Assert.IsTrue(State.AxeStorm.Active);
        Assert.Greater(before.MovementSkillCooldownFraction, 0);
        Assert.Greater(before.Item4, 0);
        int grant = 0;
        AllocationAssert.None(() => tracker.Grant(++grant == 1 ? 1 : 3021), 1);
        Assert.AreEqual((30, 19, 10), (State.Level, State.SkillPoints, State.TakenNodeCount));
        Assert.AreEqual(before, (State.MovementSkillCooldownFraction, State.MovementSkillReadyCharges, State.AxesInHand,
            State.SkillCooldownFraction(State.OwnedActiveCount - 1), State.AxeStorm));
        Assert.AreSame(pet, Read<PetSystem>("Pets").Pets[0]);
        Assert.AreEqual(storm, State.ManualSlotAt(0));
    }

    [Test]
    public void CappedAxeKillsStillHealAndStackOnlyOnAppointments()
    {
        Start(hero: "beastmaster");
        Read<LevelTracker>("Progression").Grant(8939);
        Step();
        _run.ChoosePath(new ContentId("path.axe-master"));
        _run.TakeNode(new ContentId("skill.axe-master.battle-rhythm"));
        var axes = (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Internal).GetValue(_combat);
        void Hit(int id) => axes.HitResolver.Resolve(AxeHitKind.Skill, id, 1000, State.Time, _combat, _enemies);
        int Stacks()
        {
            for (int i = 0; i < State.StatusCount; i++)
                if (State.StatusAt(i).Id.Value == BattleRhythm.StatusKey)
                    return State.StatusAt(i).Stacks;
            return 0;
        }
        Until(() => State.ArenaReleased == 5);
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float hp = State.PlayerHp;
        int grants = 0;
        _hub.Subscribe<XpChanged>(_ => grants++);
        for (int i = 0; i < 3; i++)
            Hit(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * 10).Id);
        Step();
        Assert.AreEqual((0, hp, 0L), (Stacks(), State.PlayerHp, State.ArenaTotals.Kills));
        Hit(State.ArenaEnemyId(1));
        Step();
        Assert.AreEqual((1, hp + 4, 1L), (Stacks(), State.PlayerHp, State.ArenaTotals.Kills));
        Assert.AreEqual((0, 0f, 0, 0f, 28), (grants, _enemies.PendingXp, _enemies.PendingKills, State.Xp, State.SkillPoints));
    }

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
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Until(() => State.ArenaWave == 2);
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
        Assert.AreEqual((2, 1, 0f, 0), (State.Level, State.SkillPoints, _enemies.PendingXp, _enemies.PendingKills));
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
        Assert.AreEqual(17, State.Xp);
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
        Assert.AreEqual(0, State.Xp);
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
        Assert.AreEqual(3, State.Level);
    }

    [TestCase(.05f)]
    [TestCase(1f)]
    public void FiniteSplitWaitsForBurstAndAllThreeChildren(float delta)
    {
        Start();
        var grants = new List<float>();
        _hub.Subscribe<XpChanged>(e => grants.Add(e.Gained));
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
        // 18:18:18:18:24:3:3:3 with 81 XP. Four Frogs receive 14, mother 19.
        Assert.AreEqual(new[] { 42f, 33f, 2f, 2f, 2f }, grants);
    }

    private T SystemOf<T>(string field) =>
        (T)typeof(RunSession).GetField(field, Internal).GetValue(_run);

    private ContentId Equip(string id, bool auto = false)
    {
        var key = new ContentId("skill." + id);
        Read<SkillRunner>("Skills").Add(_catalog.Skill(key));
        _run.SetAutoCast(key, auto);
        return key;
    }

    private void ReadyToClear(string hero = "ranger")
    {
        Start(hero: hero);
        Until(() => State.ArenaReleased == 5);
        for (int i = 1; i < 5; i++)
            Kill(State.ArenaEnemyId(i));
        Step(close: true);
    }

    private void ClearLast()
    {
        Kill(State.ArenaEnemyId(5));
        Step();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
    }

    [TestCase(.05f, 50)]
    [TestCase(.01f, 250)]
    [TestCase(1f / 60f, 150)]
    [TestCase(.033f, 76)]
    [TestCase(3f, 1)]
    public void RestHasOneDeadlineAndOneDraw(float dt, int frames)
    {
        ReadyToClear();
        int retirements = 0, rests = 0, sectors = 0;
        _hub.Subscribe<ArenaWorldRetired>(e =>
        {
            Assert.AreEqual(ArenaRunPhase.Recovery, State.ArenaPhase);
            Assert.AreEqual(0, _enemies.Registry.AliveCount);
            retirements++;
        });
        _hub.Subscribe<ArenaRestStarted>(e =>
        {
            Assert.AreEqual((2, 2.5f), (e.PreviewWave, e.Seconds));
            rests++;
        });
        _hub.Subscribe<ArenaSectorPreview>(_ => sectors++);
        _world.MoveInput = Vector2.UnitX;
        ClearLast();
        var preview = State.ArenaArrivals.ToArray();
        var draw = _random.Capture();
        var t = State.ArenaTotals;
        var carry = (State.Level, State.Xp, State.SkillPoints, State.PlayerHp, State.PlayerMaxHp);
        Assert.AreEqual((1, 1, 5L, 180d, 5L, 0), (t.Reached, t.Cleared, t.Kills, t.Damage, t.BaseDue, t.Bosses));
        Assert.AreEqual((1, 1, 2), (retirements, rests, sectors));
        Assert.AreEqual(2.5f, State.ArenaRestRemaining);
        Assert.Greater(State.PlayerVelocity.X, 0);
        for (int i = 0; i < frames; i++)
        {
            Assert.AreEqual((1, 2, 0, 0), (State.ArenaWave, State.ArenaPreviewWave, State.ArenaWarnings, State.EnemiesLeft));
            Assert.AreEqual(2.5 - i * (double)dt, State.ArenaRestRemaining, .000001);
            _world.Dt = 0;
            Step();
            _world.Dt = dt;
            Step();
            Assert.AreEqual(carry, (State.Level, State.Xp, State.SkillPoints, State.PlayerHp, State.PlayerMaxHp));
            Assert.AreEqual(draw, _random.Capture());
        }
        Assert.AreEqual(ArenaRunPhase.Combat, State.ArenaPhase);
        Assert.AreEqual((2, 1, 0, 1, 6), (_starts, _clears, State.ArenaPreviewWave, State.ArenaWarnings, State.EnemiesLeft));
        Assert.AreEqual(0, State.ArenaRestRemaining);
        Assert.AreEqual(preview, State.ArenaArrivals.ToArray());
        Assert.AreEqual((1, 1), (retirements, rests));
        Assert.Greater(State.PlayerVelocity.X, 0);
        Assert.AreEqual(t.Elapsed, State.ArenaCombatSeconds);
        Assert.AreEqual(t.Elapsed + dt * frames, State.ArenaTotals.Elapsed, .000002);
        Assert.AreEqual((5L, 180d, 5L), (State.ArenaTotals.Kills, State.ArenaTotals.Damage, State.ArenaTotals.BaseDue));
        Step();
        Assert.AreEqual((2, 1, 1), (_starts, _clears, rests));
    }

    [Test]
    public void RetireHostilesAndStaleReportsButKeepTimedShieldAndHealing()
    {
        ReadyToClear();
        var shots = Read<ProjectileSystem>("Projectiles");
        var zones = Read<ZoneSystem>("Zones");
        var cracks = SystemOf<FissureSystem>("_fissures");
        var rings = SystemOf<ShockwaveSystem>("_shockwaves");
        var traps = SystemOf<TrapSystem>("_traps");
        var effects = Read<EffectRegistry>("Effects");
        int impacts = 0;
        _hub.Subscribe<ProjectileImpacted>(_ => impacts++);
        _combat.ApplyDamage(20, State.Time);
        Assert.IsTrue(_combat.ApplyPoison(.2f, 8, 3));
        effects.Apply(new GrantShield(7, 1), this);
        effects.Apply(new GrantShield(3, 5), new object());
        cracks.Open(default, 5, 1, 5, 100, State.Time);
        rings.Emit(Vector3.UnitX * 5, 2, 10, 90, .1f, State.Time);
        traps.Place(default, 1, 500, 10, State.Time);
        zones.Spawn(20, 7, 500, 1, State.Time, this, ZoneSide.BurnsEnemies);
        zones.Spawn(3, 1.1f, 2, .5f, State.Time, this);
        int old = State.ArenaEnemyId(5);
        int Fire(ShotSide side) => shots.Fire(new Projectile(new ContentId("shot.test"), old,
            Vector3.UnitX * 8, Vector3.Zero, 2, .5f, 400, side), State.Time);
        Fire(ShotSide.AtEnemies);
        int last = Fire(ShotSide.AtPlayer);
        _combat.Targeter.Focus(old);
        typeof(PlayerCombat).GetProperty(nameof(PlayerCombat.PendingConeRequestId)).SetValue(_combat, 7);
        ClearLast();
        var hp = State.PlayerHp;
        Assert.AreEqual(10, State.PlayerGrantedShield);
        Assert.AreEqual((0, 0, 0, 0, 0, 1), (_combat.PoisonStacks, shots.InFlightCount, traps.Count,
            cracks.ActiveCount, rings.ActiveCount, zones.Count));
        Assert.AreEqual((-1, -1, -1), (_combat.Targeter.CurrentTargetId, _combat.Targeter.FocusedTargetId,
            _combat.PendingConeRequestId));
        _run.ReportBindAnchor(old, true, Vector3.UnitZ);
        _run.ReportChargeHits(new[] { old });
        _world.Dt = 0;
        Step();
        Assert.AreEqual((hp, 10f), (State.PlayerHp, State.PlayerGrantedShield));
        _world.Dt = .05f;
        Until(() => State.ArenaReleased > 0);
        int fresh = State.ArenaEnemyId(1);
        Assert.Greater(fresh, old);
        _run.ReportConeHits(new[] { old, fresh });
        _run.ReportChargeHits(new[] { old, fresh });
        Kill(old);
        for (int i = 0; i < 15; i++)
            Step();
        Assert.AreEqual((0, 0, 3f, hp + 4), (impacts, zones.Count, State.PlayerGrantedShield, State.PlayerHp));
        Assert.AreEqual((180d, 5L), (State.ArenaTotals.Damage, State.ArenaTotals.Kills));
        Assert.Greater(Fire(ShotSide.AtPlayer), last);
    }

    [Test]
    public void RangerReadyVolleyShadeAndBurstKeepTheirOwnClocks()
    {
        ReadyToClear();
        var shades = SystemOf<ShadeSystem>("_shades");
        var volley = new ContentId("skill.ranger.volley");
        _combat.Volley.Every.Base = 2;
        _run.SetAutoCast(volley, false);
        _combat.Volley.Loose();
        _combat.Volley.Loose();
        _combat.HitAndRun.HitSpeedBurst.Base = .2f;
        _combat.HitAndRun.OnHit(State.Time);
        int id = shades.Spawn(ShadeKind.Image, default, State.Time, 6f, .5f);
        shades.Spawn(ShadeKind.Decoy, Vector3.UnitX, State.Time, 1f, 0);
        int arrows = 0;
        _hub.Subscribe<ShadeLoosed>(_ => arrows++);
        var shade = shades.Standing[0];
        ClearLast();
        Assert.AreEqual(.2f, _combat.HitAndRun.SpeedBonus(State.Time));
        Assert.AreEqual(2, shades.Standing.Length);
        Assert.IsTrue(State.IsVolleyReady);
        _run.CastSkill(0);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual((1, 0), (shades.Standing.Length, arrows));
        Assert.AreEqual((id, shade.ExpiresAt, shade.NextShotAt),
            (shades.Standing[0].Id, shades.Standing[0].ExpiresAt, shades.Standing[0].NextShotAt));
        Assert.IsTrue(State.IsVolleyReady);
        Assert.IsFalse(State.IsAutoCast(volley));
        Assert.AreEqual(0, _combat.HitAndRun.SpeedBonus(State.Time));
        Until(() => State.ArenaReleased == 1);
        for (int i = 0; i < 6; i++)
            Step(close: true);
        Assert.Greater(_combat.Targeter.CurrentTargetId, 5);
        Assert.AreEqual(1, arrows);
        Assert.IsTrue(State.IsVolleyReady);
        _run.CastSkill(0);
        Step(close: true);
        Assert.IsFalse(State.IsVolleyReady);
    }

    [TestCase("ranger", "echo-archer.mirror-image")]
    [TestCase("ranger", "marksman.hunters-snare")]
    [TestCase("ranger", "skirmisher.whirlwind")]
    [TestCase("dervish", "dervish.crosswind")]
    [TestCase("beastmaster", "axe-master.hurl")]
    public void NoEmptyCastOrDelayedManualRequest(string hero, string skill)
    {
        ReadyToClear(hero);
        ClearLast();
        var id = Equip(skill);
        int casts = 0;
        _hub.Subscribe<SkillCast>(_ => casts++);
        _run.CastSkillNow(id);
        _run.CastSkill(0);
        Assert.IsTrue(State.IsSkillReady(0));
        _run.SetAutoCast(id, true);
        Until(() => State.ArenaRestRemaining <= .1f);
        _run.SetAutoCast(id, false);
        Until(() => State.ArenaReleased == 1);
        Step(close: true);
        Assert.AreEqual(0, casts);
        Assert.IsTrue(State.IsSkillReady(0));
        _run.CastSkill(0);
        Assert.AreEqual(1, casts);
        Assert.IsFalse(State.IsSkillReady(0));
    }

    [Test]
    public void FallenHoundNeedsRealProximityToRise()
    {
        ReadyToClear("beastmaster");
        var pets = Read<PetSystem>("Pets");
        var lead = pets.Pets[0];
        int rose = 0;
        _hub.Subscribe<PetRose>(_ => rose++);
        int id = lead.Id;
        var at = lead.Position;
        _world.PlayerPosition = Vector3.UnitZ * 10;
        Assert.IsTrue(pets.ApplyDamage(id, 10000, State.Time, 1).Killed);
        pets.AddRescueHeadStart(id, .8f);
        ClearLast();
        for (int i = 0; i < 10; i++)
            Step();
        Assert.AreSame(lead, pets.Pets[0]);
        Assert.AreEqual((id, at, PetState.Fallen, .8f, 0), (lead.Id, lead.Position, lead.State, lead.RescueProgress, rose));
        _world.PlayerPosition = at;
        Step();
        Assert.Greater(lead.RescueProgress, .8f);
        _world.Dt = 0;
        float frozen = lead.RescueProgress;
        Step();
        Assert.AreEqual(frozen, lead.RescueProgress);
        _world.Dt = .05f;
        Until(() => rose > 0);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.That(lead.Health.Fraction, Is.GreaterThan(0f).And.LessThan(1f));
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(1, rose);
        Assert.AreSame(lead, pets.Pets[0]);
    }

    [Test]
    public void BlockedRideDoesNotWarpAndApexCanExpireMounted()
    {
        ReadyToClear("beastmaster");
        var pets = Read<PetSystem>("Pets");
        var hound = pets.Pets[0];
        Assert.IsTrue(pets.TryBeginApex(State.Time, 3f));
        Assert.IsTrue(_run.SetRide(true));
        var at = Vector3.UnitX * 5;
        _world.AddPet().Id = hound.Id;
        _world.Pets[0].Position = at;
        _world.TraceCover = (from, _) => from;
        ClearLast();
        for (int i = 0; i < 20; i++)
            Step();
        Assert.AreEqual((at, RidePhase.Calling), (hound.Position, State.RidePhase));
        Assert.That(State.ApexRemaining, Is.EqualTo(1.95f).Within(.001f));
        _world.TraceCover = null;
        _world.Pets[0].Position = Vector3.Zero;
        Step();
        Assert.AreEqual(RidePhase.Mounted, State.RidePhase);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(RidePhase.Mounted, State.RidePhase);
        Until(() => State.ApexRemaining == 0);
        Assert.AreEqual(RidePhase.OnFoot, State.RidePhase);
    }

    [TestCase("packleader.howl")]
    [TestCase("axe-master.axe-storm")]
    public void SelfBuffAndMovementRechargeAreNotReset(string key)
    {
        ReadyToClear("beastmaster");
        var id = Equip(key);
        _run.CastSkill(0);
        Assert.IsFalse(State.IsSkillReady(0));
        _run.MovementSkill();
        ClearLast();
        Assert.AreEqual(id, State.ManualSlotAt(0));
        float cd = State.SkillCooldownFraction(0);
        Assert.Greater(cd, 0);
        Assert.Greater(State.MovementSkillCooldownFraction, 0);
        var charges = State.MovementSkillReadyCharges;
        _run.CastSkill(0);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(charges, State.MovementSkillReadyCharges);
        Assert.That(State.SkillCooldownFraction(0), Is.EqualTo(cd - 2.5f / State.SkillCooldownSeconds(0)).Within(.001f));
        Assert.AreEqual(id, State.ManualSlotAt(0));
        Assert.IsFalse(State.IsAutoCast(id));
        if (key == "axe-master.axe-storm")
            Assert.IsTrue(State.AxeStorm.Active);
    }

    [Test]
    public void ReturnFlightAndHurlCancelWithoutCatchOrRefund()
    {
        ReadyToClear("beastmaster");
        var axes = (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Internal).GetValue(_combat);
        int catches = 0, hits = 0;
        _hub.Subscribe<AxeCaught>(_ => catches++);
        _hub.Subscribe<AxeHit>(_ => hits++);
        var id = Equip("axe-master.hurl");
        _run.CastSkillNow(id);
        Assert.AreNotEqual(HurlPhase.Idle, State.HurlFlight.Phase);
        Assert.IsTrue(axes.TryThrow(Vector3.Zero, -Vector3.UnitZ * 8, 1, State.Time));
        for (int i = 0; i < 100 && axes.InFlight[0].Pass != AxePass.Back; i++)
            axes.Tick(.01f, State.Time, default, _combat, _enemies, null);
        Assert.AreEqual(AxePass.Back, State.InFlightAxes[0].Pass);
        ClearLast();
        Assert.IsTrue(State.InFlightAxes.IsEmpty);
        Assert.AreEqual(HurlPhase.Idle, State.HurlFlight.Phase);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual((0, 0), (catches, hits));
        Assert.IsFalse(State.IsSkillReady(0));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CrescentCancellationPreservesStrokeRhythmAndTrance(bool trance)
    {
        Start(hero: "dervish");
        var rhythm = _catalog.Skill(new ContentId("skill.bladedancer.perfect-rhythm"));
        foreach (var effect in rhythm.Effects)
            Read<EffectRegistry>("Effects").Apply(effect, rhythm);
        var dervish = typeof(PlayerCombat).GetProperty("Dervish", Internal).GetValue(_combat);
        var flow = dervish.GetType().GetProperty("Flow", Internal).GetValue(dervish);
        var next = flow.GetType().GetProperty("Next", Internal);
        if (trance)
            ((Stat)flow.GetType().GetProperty("RequiredHits", Internal).GetValue(flow)).Base = 2;
        Until(() => State.ArenaReleased == 5);
        for (int i = 0; i < 150 && (State.PerfectRhythmStacks < 1 || State.InFlightCrescents.IsEmpty || trance && State.TranceRemaining == 0); i++)
            Step(close: true);
        Assert.Greater(State.PerfectRhythmStacks, 0);
        Assert.IsFalse(State.InFlightCrescents.IsEmpty);
        Assert.Greater(trance ? State.TranceRemaining : State.FlowPoints, 0);
        var expected = (State.FlowPoints, State.TranceRemaining, State.PerfectRhythmStacks, next.GetValue(flow));
        ResolveFrame();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.IsTrue(State.InFlightCrescents.IsEmpty);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(expected, (State.FlowPoints, State.TranceRemaining, State.PerfectRhythmStacks, next.GetValue(flow)));
        Until(() => State.PerfectRhythmStacks < expected.PerfectRhythmStacks);
        Assert.AreEqual(expected.Item4, next.GetValue(flow));
    }

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void ActiveEffectsAcrossAllRestsDoNotAllocate(string hero)
    {
        ProjectileSystem shots = null;
        ZoneSystem zones = null;
        ShadeSystem shades = null;
        var hostile = new Projectile(new ContentId("shot.test"), 1, Vector3.UnitX * 8,
            Vector3.Zero, 1f, .5f, 1, ShotSide.AtPlayer);
        int clears = 0;
        void ActiveFrame()
        {
            if (!_run.IsRunning)
                return;
            if (State.ArenaPhase == ArenaRunPhase.Combat && State.EnemiesLeft == 1 && _enemies.LivingCount() == 1)
            {
                shots.Fire(hostile, State.Time);
                zones.Spawn(1, 5, 2, 1, State.Time, this, ZoneSide.BurnsEnemies);
                if (hero == "ranger")
                    shades.Spawn(ShadeKind.Image, default, State.Time, 4f, .5f);
                _run.MovementSkill();
                clears++;
            }
            ResolveFrame();
        }
        // Exercise the same activation, expiration, release and terminal paths
        // once before measuring a fresh session from its first live tick.
        for (int pass = 0; pass < 2; pass++)
        {
            Start(hero: hero);
            shots = Read<ProjectileSystem>("Projectiles");
            zones = Read<ZoneSystem>("Zones");
            shades = SystemOf<ShadeSystem>("_shades");
            clears = 0;
            if (pass == 0)
            {
                for (int i = 0; i < 800; i++)
                    ActiveFrame();
                Stop();
            }
            else
                AllocationAssert.None(ActiveFrame, 800);
            Assert.AreEqual((4, 4, 1), (clears, _clears, _ends));
        }
    }

    [Test]
    public void AutomaticOrbitLosesContactsButRunsToItsOriginalDeadline()
    {
        Start(hero: "dervish");
        Until(() => State.ArenaReleased == 5);
        var id = Equip("bladedancer.dancing-blades", auto: true);
        int casts = 0;
        _hub.Subscribe<SkillCast>(e => { if (e.WasAuto && e.SkillId == id) casts++; });
        for (int i = 0; i < 12 && State.Orbit.Count == 0; i++)
            Step(close: true);
        Assert.AreEqual((1, 3), (casts, State.Orbit.Count));
        Step(close: true);
        ResolveFrame();
        float life = State.Orbit.Remaining;
        Assert.Greater(life, 2.5f);
        Until(() => State.ArenaWave == 2);
        Assert.AreEqual(life - 2.5f, State.Orbit.Remaining, .001f);
        Until(() => State.Orbit.Count == 0);
        Assert.AreEqual((1, 0), (casts, State.ArenaReleased));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TeardownFromRecoveryOrRestCannotReenter(bool duringCleanup)
    {
        ReadyToClear();
        int retired = 0;
        _hub.Subscribe<ArenaWorldRetired>(_ =>
        {
            retired++;
            if (duringCleanup)
                _run.End();
        });
        Kill(State.ArenaEnemyId(5));
        Step();
        _run.End();
        _run.End();
        Assert.AreEqual(ArenaRunPhase.Stopped, State.ArenaPhase);
        Assert.AreEqual((1, 1, 0, 1, 0), (_ends, retired, _legacy, _starts, State.ArenaWarnings));
        Assert.AreEqual(duringCleanup ? 0 : 1, _clears);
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
        var traces = new List<(int, int, int, ArenaTotals, RandomState, ArenaRunPhase?, float, int, int, float, int)>();
        var plans = new List<ArenaArrival[]>();
        var draws = new List<RandomState>();
        RandomState final = default;
        for (int pass = 0; pass < 3; pass++)
        {
            Start(seed);
            int bodies = 0;
            float xp = 0;
            _hub.Subscribe<XpChanged>(e => xp += e.Gained);
            _hub.Subscribe<ArenaWaveCleared>(e =>
            {
                Assert.AreEqual(new[] { 81, 211, 524, 999 }[e.Wave - 1], xp);
                Assert.AreEqual(new[] { 3, 5, 8, 11 }[e.Wave - 1], State.Level);
            });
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
                if (pass == 2 && State.ArenaPhase == ArenaRunPhase.Rest)
                {
                    _world.Dt = 0;
                    Step();
                    _world.Dt = .05f;
                }
                ResolveFrame();
                var trace = (State.ArenaReleased, State.EnemiesLeft, State.ArenaWarnings,
                    State.ArenaTotals, _random.Capture(), State.ArenaPhase, State.ArenaRestRemaining, State.ArenaPreviewWave,
                    State.Level, State.Xp, State.SkillPoints);
                if (pass == 0)
                    traces.Add(trace);
                if (pass == 1)
                    Assert.AreEqual(traces[i], trace);
            }
            Assert.IsTrue(State.ArenaBossReserved);
            Assert.AreEqual((1, 4, 4, 1, 0), (_floors, _starts, _clears, _ends, _legacy));
            Assert.IsTrue(State.IsPathChoiceOpen);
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
        AllocationAssert.None(ResolveFrame, 900);
        Assert.IsTrue(State.ArenaBossReserved);
    }
}
