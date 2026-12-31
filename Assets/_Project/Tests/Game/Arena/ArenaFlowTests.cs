using System;
using System.Collections.Generic;
using System.IO;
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

public sealed partial class ArenaFlowTests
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

    private void Start(int seed = 9, string hero = "ranger", ArenaSnapshot? opening = null)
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
        if (opening is ArenaSnapshot saved)
        {
            _random.Restore(saved.Plan.Random);
            int replayed = 0;
            using var cast = _hub.Subscribe<SkillCast>(_ => replayed++);
            using var roll = _hub.Subscribe<ChargeStarted>(_ => replayed++);
            using var summon = _hub.Subscribe<PetSpawned>(_ => replayed++);
            using var image = _hub.Subscribe<ShadeAppeared>(_ => replayed++);
            using var decoy = _hub.Subscribe<DecoySpawned>(_ => replayed++);
            using var storm = _hub.Subscribe<StormRunChanged>(_ => replayed++);
            using var heal = _hub.Subscribe<ShieldGranted>(_ => replayed++);
            using var transform = _hub.Subscribe<HoundFormChanged>(_ => replayed++);
            _run.Start(new RunConfig(saved.ModeId, saved.HeroId, seed, 1, SpawnPlan.Empty, null, arenaRestore: saved));
            if (saved.Build.Carry.Count != 0)
                Assert.Zero(replayed, "Opening binding must not replay gameplay events.");
            _world.PlayerPosition = State.PlayerPosition;
        }
        else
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
            sense.Position = close ? _world.PlayerPosition + Vector3.UnitX * 1.2f : a.Position;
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
        // A lost living rental can be replaced. A genuine self-kill cannot (covered on a Hunt escort).
        typeof(EnemySystem).GetMethod("SelfDamage", Internal).Invoke(_enemies, new object[] { first, 9f, State.Time, _combat });
        _enemies.Despawn(first);
        var extra = _enemies.Spawn(new ContentId("enemy.frog"), Vector3.UnitZ * 10);
        Kill(extra.Id);
        Step();
        Assert.AreEqual((0, 0f, hp, 0L, 36d, 5), (State.ArenaEnemyId(1), State.Xp, State.PlayerHp,
            State.ArenaTotals.Kills, State.ArenaTotals.Damage, State.EnemiesLeft));
        Until(() => State.ArenaEnemyId(1) != 0);
        int fresh = State.ArenaEnemyId(1);
        Assert.Greater(fresh, first);
        Assert.AreEqual(27, Member(1).Health.Current);
        _enemies.Poison(fresh, 1000, 1);
        Until(() => State.ArenaTotals.Kills == 1);
        Assert.AreEqual((17f, hp + 4, 63d), (State.Xp, State.PlayerHp, State.ArenaTotals.Damage));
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
        // No teaching wave draws a brood. Substitute the last body before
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
            Assert.AreEqual(i, child.ArenaBinding.Value.Ordinal);
            Assert.IsNull(child.ArenaBinding.Value.Modifier);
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
        const int frames = 2200; // 110 seconds including the slower W2–4 arrivals.
        void ActiveFrame()
        {
            if (!_run.IsRunning || _clears == 6)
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
                for (int i = 0; i < frames; i++)
                    ActiveFrame();
                Stop();
            }
            else
                AllocationAssert.None(ActiveFrame, frames);
            Assert.AreEqual(6, _clears);
            Assert.AreEqual((_clears, pass == 0 ? 1 : 0), (clears, _ends));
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

    private void BeforeBoss()
    {
        // Issuing 6, 8 and 9 bodies at 2.5 s already takes 50 s before
        // warnings, the first wave and three rests. Allow 80 s at 20 Hz.
        for (int i = 0; i < 1600 && _clears < 4; i++)
            ResolveFrame();
        Assert.AreEqual((4, 4, 20L, 5, ArenaObjective.Boss, 2.5f),
            (State.ArenaWave, _clears, State.ArenaTotals.BaseDue, State.ArenaPreviewWave,
                State.ArenaObjective, State.ArenaRestRemaining));
        Assert.AreEqual(0, State.ArenaWarnings);
        Assert.IsTrue(State.IsPathChoiceOpen);
    }

    private EnemyAgent Boss()
    {
        Until(() => State.ArenaWave == 5 && State.ArenaReleased == 1);
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(1), out var agent));
        Assert.AreEqual(("enemy.croaker", 864f, 12f, 1, 0), (agent.Spec.Id.Value, agent.Health.MaxHp.Value,
            agent.ContactDamage.Value, State.EnemiesLeft, State.ArenaWarnings));
        Assert.IsInstanceOf<CroakerBehaviour>(((BossBehaviour)agent.Behaviour).Inner);
        return agent;
    }

    [Test]
    public void CadenceIsIndependentOfTheG1Horizon()
    {
        for (int wave = -5; wave <= 105; wave++)
            Assert.AreEqual(wave >= 5 && wave % 5 == 0, ArenaBossRules.IsBossWave(wave));
        Assert.AreEqual(1, _catalog.Boss(new ContentId("boss.croaker")).Phases.Count);
    }

    [Test]
    public void ExactBossWarningDisplacesBeforeReleaseAndRepairRetainsDamage()
    {
        Start();
        BeforeBoss();
        Vector3 pad = default;
        int signals = 0, cancelled = 0;
        _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Progress == 0)
            {
                pad = e.Position;
                signals++;
            }
            if (e.Progress < 0)
                cancelled++;
        });
        _world.PlayerPosition = -6 * Vector3.UnitZ;
        Until(() => State.ArenaWave == 5);
        Assert.AreEqual(Vector3.Zero, pad);
        var before = (_random.Capture(), State.PlayerHp, State.Level, State.Xp);
        _world.Dt = 1.3999f;
        Step();
        Assert.AreEqual((1, 0), (signals, State.ArenaReleased));
        _world.PlayerPosition = pad;
        _world.Dt = .001f;
        Step();
        Assert.AreEqual((2, 1, 0), (signals, cancelled, State.ArenaReleased));
        Assert.AreEqual(6, pad.Length());
        _world.AddPet().Position = pad;
        _world.Dt = 1.4f;
        Step();
        Assert.AreEqual((3, 2, 0), (signals, cancelled, State.ArenaReleased));
        Assert.AreNotEqual(pad, _world.Pets[0].Position);
        _world.PetCount = 0;
        Step();
        Assert.AreEqual(before, (_random.Capture(), State.PlayerHp, State.Level, State.Xp));
        Assert.AreEqual((3, 3, 1), (signals, cancelled, State.ArenaReleased));
        _world.Dt = .05f;
        int old = Boss().Id;
        _enemies.ApplyDamage(old, 80, State.Time, _combat);
        Step(missing: old);
        Assert.AreEqual((0, 0, 20L), (State.ArenaReleased, State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
        Kill(old);
        var debug = _enemies.Spawn(new ContentId("enemy.frog"), Vector3.UnitZ * 14);
        Step();
        Assert.AreEqual(0, State.ArenaReleased, "Respect the solo pressure cap.");
        _enemies.Despawn(debug.Id);
        var renewed = Boss();
        Assert.AreNotSame(debug, renewed);
        Assert.Greater(renewed.Id, old);
        Assert.AreEqual(784, renewed.Health.Current);
        var extra = _enemies.SpawnBoss(new ContentId("boss.croaker"), Vector3.UnitX * 14);
        var summon = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * 10);
        Kill(extra.Id);
        Step();
        Assert.AreEqual((1, 0, 28L), (State.EnemiesLeft, State.ArenaTotals.Bosses, State.ArenaTotals.Kills));
        Kill(renewed.Id);
        Kill(renewed.Id);
        Assert.IsTrue(summon.IsAlive);
        Step();
        Assert.AreEqual((29L, 1, 50L, 13), (State.ArenaTotals.Kills, State.ArenaTotals.Bosses,
            State.ArenaTotals.BaseDue, State.Level));
    }

    [Test]
    public void StraddlingCentreCannotPinTheBossWarning()
    {
        Start();
        BeforeBoss();
        Vector3 pad = default;
        _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Progress == 0)
                pad = e.Position;
        });
        Until(() => State.ArenaWave == 5);
        var streams = _random.Capture();
        _world.Dt = .36f;
        for (int i = 0; i < 6; i++)
        {
            _world.PlayerPosition = Vector3.UnitX * Math.Sign(pad.X) * .01f;
            Step();
            Assert.AreEqual((1, 0, 0), (State.ArenaWarnings, State.ArenaReleased, _enemies.LivingCount()));
        }
        Assert.GreaterOrEqual(pad.Length(), 16);
        _world.Dt = 1.4f;
        Step();
        Assert.AreEqual((0, 1, 1), (State.ArenaWarnings, State.ArenaReleased, _enemies.LivingCount()));
        Assert.AreEqual(streams, _random.Capture());
    }

    [TestCase("ranger", 0, 0, 0)]
    [TestCase("ranger", 1, 0, 7)]
    [TestCase("dervish", 14, 4, 0)]
    [TestCase("beastmaster", 80, 5, 9)]
    [TestCase("ranger", -1, 3, 0)]
    public void LivingRecoveryAfterGrowthAndSustain(string hero, int missing, int sustain, int shield)
    {
        Start(hero: hero);
        BeforeBoss();
        int id = Boss().Id;
        if (sustain > 0)
            _combat.Health.MaxHp.Add(new Modifier(ModifierKind.PercentMult, .25f, this));
        float max = State.PlayerMaxHp;
        // A stat modifier changes the ceiling. Set up the requested deficit
        // from the actual current health after applying the modifier.
        _combat.Health.Heal(max);
        Assert.AreEqual(max, State.PlayerHp);
        if (missing != 0)
            _combat.ApplyDamage(missing > 0 ? missing : max - 1, State.Time);
        if (shield > 0)
            Read<EffectRegistry>("Effects").Apply(new GrantShield(shield, 10), this);
        _combat.HealPerKill.Base = sustain;
        if (sustain > 0)
        {
            _combat.HealPerKill.Base--;
            _combat.HealPerKill.Add(new Modifier(ModifierKind.Flat, 1, this));
        }
        float lost = max - State.PlayerHp;
        if (missing < 0)
            Assert.AreEqual(1, State.PlayerHp, .001f);
        float start = State.ArenaTotals.Elapsed;
        Kill(id);
        Step();
        Assert.Greater(State.PlayerMaxHp, max);
        float room = Math.Max(0, lost - sustain);
        float expected = Math.Min(room, State.PlayerMaxHp * .15f);
        Assert.AreEqual(expected, State.ArenaBossRecovery, .001f);
        Assert.AreEqual(State.PlayerMaxHp - room + expected, State.PlayerHp, .001f);
        Assert.AreEqual(shield, State.PlayerGrantedShield);
        Assert.AreEqual((5, 5, 1, 0, 50L, 13, 12, 6, 6f), (State.ArenaWave, _clears, State.ArenaTotals.Bosses,
            State.ArenaTotals.WaveBossCredits, State.ArenaTotals.BaseDue, State.Level, State.SkillPoints,
            State.ArenaPreviewWave, State.ArenaRestRemaining));
        var after = (State.PlayerHp, State.Level, State.Xp, State.ArenaBossRecovery);
        _world.Dt = .17f;
        for (int i = 0; i < 35; i++)
            Step();
        Assert.AreEqual(.05f, State.ArenaRestRemaining, .00001f);
        Assert.AreEqual(5, State.ArenaWave);
        _world.Dt = 0;
        Step();
        _world.Dt = .051f;
        Step();
        Assert.AreEqual((6, 6, 5, 1, 50L), (State.ArenaWave, _starts, _clears, State.ArenaWarnings, State.ArenaTotals.BaseDue));
        Assert.AreEqual(after, (State.PlayerHp, State.Level, State.Xp, State.ArenaBossRecovery));
        Assert.AreEqual(start + .05f + 6.001f, State.ArenaTotals.Elapsed, .001f);
        Assert.IsTrue(State.IsPathChoiceOpen);
    }

    [Test]
    public void LastKillDuringPounceCanResumeWithNoSwapOrExtraKill()
    {
        const int seed = 4;
        Start(seed, opening: First(new ContentId("character.beastmaster"), seed));
        Until(() => State.ArenaReleased == 5);
        var pets = Read<PetSystem>("Pets");
        Assert.IsTrue(_enemies.Mark(State.ArenaEnemyId(5), 4));
        Assert.IsTrue(pets.TryPounce(new Pounce(1, 50, 1, 1, .35f), State.Time, _enemies, _combat));
        ResolveFrame();
        int elapsed = 0;
        while (!_run.OpeningRecorder.NeedsCapture && elapsed++ < 10)
            Step();
        var rest = Accept();
        Assert.AreEqual(ArenaPhase.Rest, rest.Phase);
        Assert.AreEqual(ArenaRules.OrdinaryRestSeconds, rest.RestSeconds);
        Assert.AreEqual((1, 5L, 5L), (rest.Totals.Cleared, rest.Totals.Kills, rest.Totals.BaseDue));
        Assert.Zero(rest.Build.Carry.Single(row => row.Name == "swapLeap").Value);
        Stop();
        Start(seed, opening: rest);
        var next = Admit();
        Assert.AreEqual(2, next.Totals.Reached);
        Assert.AreEqual(rest.Totals.Kills, next.Totals.Kills);
        Assert.AreEqual(rest.Totals.BaseDue, next.Totals.BaseDue);
    }

    [Test]
    public void FallenHoundGetsNoBossResurrection()
    {
        Start(hero: "beastmaster");
        BeforeBoss();
        var boss = Boss();
        var pets = Read<PetSystem>("Pets");
        var lead = pets.Pets[0];
        _world.PlayerPosition = lead.Position + Vector3.UnitZ * 10;
        Assert.IsTrue(pets.ApplyDamage(lead.Id, 10000, State.Time, boss.Id).Killed);
        Kill(boss.Id);
        Step();
        Assert.AreEqual(PetState.Fallen, lead.State);
        Assert.AreEqual(6f, State.ArenaRestRemaining);
        Assert.AreSame(lead, pets.Pets[0]);
    }

    [TestCase("shot", 45)]
    [TestCase("lane", 45)]
    [TestCase("landing", 45)]
    [TestCase("alive", 20)]
    public void LethalExchangeKeepsOnlyEarnedCredits(string hostile, int due)
    {
        Start();
        BeforeBoss();
        var boss = Boss();
        _combat.HealPerKill.Base = 100;
        var before = (State.Level, State.SkillPoints, State.Xp);
        if (hostile == "landing")
            SystemOf<FissureSystem>("_fissures").Open(default, 3, .01f, 2, 900, State.Time);
        else if (hostile == "lane")
            SystemOf<LaneSystem>("_lanes").Open(-Vector3.UnitX, Vector3.UnitX, 9, 1, .01f, 900, State.Time);
        else
            Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), boss.Id,
                Vector3.UnitX, Vector3.Zero, 1000, .5f, 900, ShotSide.AtPlayer), State.Time);
        if (hostile != "alive")
            Kill(boss.Id);
        Step();
        var t = State.ArenaTotals;
        Assert.AreEqual((ArenaOutcome.Death, 5, 4, (long)due, due == 45 ? 1 : 0, 0f, 0f),
            (State.ArenaOutcome, t.Reached, t.Cleared, t.BaseDue, t.Bosses, State.PlayerHp, State.ArenaBossRecovery));
        Assert.AreEqual(before, (State.Level, State.SkillPoints, State.Xp));
        Assert.AreEqual((1, 4, 0, 0f, 0), (_ends, _clears, State.ArenaWarnings, _enemies.PendingXp, _enemies.PendingKills));
        Assert.IsFalse(_run.FinishArena(true, true));
        Assert.IsFalse(_intents.HasPlayerMove);
        Kill(boss.Id);
        _run.End();
        Assert.AreEqual(t, State.ArenaTotals);
    }

    [TestCase(17.5f, 17.5f)]
    [TestCase(-17.5f, 17.5f)]
    [TestCase(-17.5f, -17.5f)]
    [TestCase(17.5f, -17.5f)]
    [TestCase(17.5f, 0)]
    public void HopLocksInsideTheRimAndDeathRetiresIt(float x, float z)
    {
        Start();
        BeforeBoss();
        var boss = Boss();
        var target = _world.PlayerPosition = new Vector3(x, 0, z);
        var cracks = SystemOf<FissureSystem>("_fissures");
        for (int i = 0; i < 10 && cracks.ActiveCount == 0; i++)
        {
            _world.EnemyCount = 0;
            ref var sensed = ref _world.AddEnemy();
            sensed.Id = boss.Id;
            sensed.Position = target * .8f;
            sensed.HasLineOfSight = true;
            _intents.Clear();
            _run.Tick(_world);
        }
        Assert.AreEqual(1, cracks.ActiveCount);
        var lockPoint = cracks.PositionAt(0);
        Assert.AreEqual(Math.Sign(x) * 17.032f, lockPoint.X, .001f);
        Assert.AreEqual(Math.Sign(z) * 17.032f, lockPoint.Z, .001f);
        _world.PlayerPosition = Vector3.Zero;
        Step();
        Assert.AreEqual(lockPoint, cracks.PositionAt(0));
        Kill(boss.Id);
        Step();
        Assert.AreEqual((0, 0, 0), (cracks.ActiveCount, SystemOf<ShockwaveSystem>("_shockwaves").ActiveCount,
            SystemOf<LaneSystem>("_lanes").ActiveCount));
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
    }

    [TestCase(CroakerState.Lash)]
    [TestCase(CroakerState.Recover)]
    public void PersistentKillRetiresLashOrRingBeforeAnotherHit(CroakerState state)
    {
        Start();
        BeforeBoss();
        var boss = Boss();
        var inner = (CroakerBehaviour)((BossBehaviour)boss.Behaviour).Inner;
        _world.PlayerPosition = boss.Position + Vector3.UnitX * 5;
        Until(() => inner.State == state);
        if (state == CroakerState.Lash)
            Assert.AreEqual(1, SystemOf<LaneSystem>("_lanes").ActiveCount);
        else
            Assert.AreEqual(1, SystemOf<ShockwaveSystem>("_shockwaves").ActiveCount);
        var zones = Read<ZoneSystem>("Zones");
        zones.Spawn(10, 1, 2000, .04f, State.Time, this, ZoneSide.BurnsEnemies);
        Step();
        Assert.AreEqual((1, 5, 50L), (State.ArenaTotals.Bosses, _clears, State.ArenaTotals.BaseDue));
        Assert.AreEqual((0, 0), (SystemOf<LaneSystem>("_lanes").ActiveCount,
            SystemOf<ShockwaveSystem>("_shockwaves").ActiveCount));
        var after = (State.PlayerHp, State.ArenaTotals.Damage, State.Xp);
        Until(() => State.ArenaWave == 6);
        Assert.AreEqual(after, (State.PlayerHp, State.ArenaTotals.Damage, State.Xp));
    }

    [TestCase(300, 1)]
    [TestCase(610, 2)]
    public void BeatRejectsDamageAndLargeHitsSelectTheDeepestPhase(int hit, int target)
    {
        Start();
        BeforeBoss();
        var boss = Boss();
        var ai = (BossBehaviour)boss.Behaviour;
        _enemies.ApplyDamage(boss.Id, hit, State.Time, _combat);
        Step();
        Assert.AreEqual((target, true, false), (ai.Phase, ai.IsInBeat, boss.IsVulnerable));
        Kill(boss.Id);
        Assert.AreEqual(864 - hit, boss.Health.Current);
        _world.Dt = 0;
        Step();
        Assert.IsTrue(ai.IsInBeat);
        _world.Dt = .05f;
        Until(() => !ai.IsInBeat && boss.IsVulnerable);
        Assert.AreEqual(CroakerState.Croak, ((CroakerBehaviour)ai.Inner).State);
        Kill(boss.Id);
        Step();
        Assert.AreEqual(50, State.ArenaTotals.BaseDue);
    }

    [Test]
    public void PathCombatAndPostBossCarry([ValueSource(nameof(Paths))] string key)
    {
        var path = StartPath(key);
        BeforeBoss();
        _run.ChoosePath(path.Id);
        for (int i = 0; i < 2; i++)
        {
            var ranks = path.Skills[i].Ranks;
            for (int rank = 1; rank <= ranks.TierCount; rank++)
                _run.TakeNode(ranks.Tier(rank)[0]);
        }
        var taken = State.TakenNodeIds.ToArray();
        var runner = Read<SkillRunner>("Skills");
        var pets = Read<PetSystem>("Pets");
        var equipped = Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt).ToArray();
        if (equipped.Length > 0)
            _run.SetAutoCast(equipped[0], false);
        var manual = State.ManualSkillIds.ToArray();
        var boss = Boss();
        for (int i = 0; i < 120 && boss.IsAlive; i++)
        {
            if (i == 5 && State.ManualSlotCount > 0)
                _run.CastSkill(0);
            Step(close: true);
        }
        Assert.Less(boss.Health.Current, 864, key);
        TestContext.WriteLine($"{key} 6s hp={boss.Health.Current} axes={State.AxesInHand} flow={State.FlowPoints} " +
            $"actives={string.Join(",", equipped)} ranks={string.Join(",", taken)}");
        Until(() => !boss.IsAlive || boss.IsVulnerable);
        if (boss.IsAlive)
            Kill(boss.Id);
        Step();
        Assert.AreEqual((13, 12 - taken.Length, 50L), (State.Level, State.SkillPoints, State.ArenaTotals.BaseDue));
        Until(() => State.ArenaWave == 6);
        Assert.AreSame(runner, Read<SkillRunner>("Skills"));
        Assert.AreSame(pets, Read<PetSystem>("Pets"));
        Assert.AreEqual(path.Id, State.PathId);
        CollectionAssert.AreEqual(taken, State.TakenNodeIds);
        CollectionAssert.AreEqual(manual, State.ManualSkillIds);
        CollectionAssert.AreEqual(equipped, Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt));
        if (equipped.Length > 0)
            Assert.IsFalse(State.IsAutoCast(equipped[0]));
        ValidateBuild();
    }

    [TestCase("ranger")]
    [TestCase("dervish")]
    [TestCase("beastmaster")]
    public void WarmBossGraphAndBothBeats(string hero)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            Start(hero: hero);
            BeforeBoss();
            var boss = Boss();
            int frame = 0;
            void Fight()
            {
                if (frame == 2 || frame == 50)
                    _enemies.ApplyDamage(boss.Id, 300, State.Time, _combat);
                frame++;
                Step();
            }
            if (pass == 0)
            {
                for (int i = 0; i < 90; i++)
                    Fight();
            }
            else
                AllocationAssert.None(Fight, 90);
            Assert.AreEqual(2, ((BossBehaviour)boss.Behaviour).Phase);
            Stop();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void GenericTeardownDoesNotConfirmOrHeal(bool inRecovery)
    {
        Start();
        BeforeBoss();
        int id = Boss().Id;
        _combat.ApplyDamage(50, State.Time);
        if (inRecovery)
        {
            _hub.Subscribe<ArenaWorldRetired>(_ => _run.End());
            Kill(id);
            Step();
        }
        else
            _run.End();
        Assert.AreEqual((1, ArenaOutcome.None, 0f, 4), (_ends, State.ArenaOutcome, State.ArenaBossRecovery, _clears));
    }

    private ArenaSnapshot First(ContentId hero, int seed = 9)
    {
        using var hub = new DomainEventHub();
        var random = new SeededRandom(seed);
        // Pre-consume unrelated streams so a partial restore cannot hide behind default cursors.
        random.Misc.NextFloat();
        random.Affixes.NextFloat();
        random.Offers.NextFloat();
        random.Drops.NextFloat();
        var prepared = ArenaRecorder.Prepare(_catalog,
            new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(hero, 17) }),
            Guid.NewGuid(), hero, random, hub);
        return new ArenaScore(prepared).Open(prepared.Build);
    }

    private ArenaSnapshot AdvanceOpening()
    {
        var recorder = _run.OpeningRecorder;
        for (int i = 0; i < 500; i++)
        {
            ResolveFrame();
            if (!recorder.NeedsCapture)
                continue;
            var saved = recorder.Capture(_world.PlayerPosition);
            Assert.IsFalse(recorder.NeedsCapture);
            Assert.Throws<InvalidOperationException>(() => recorder.Capture(default));
            var before = State.Time;
            Step();
            Assert.AreEqual(before, State.Time);
            Assert.Zero(State.ArenaWarnings);
            recorder.Acknowledge(saved);
            Assert.Throws<InvalidOperationException>(() => recorder.Acknowledge(saved));
            if (saved.Phase == ArenaPhase.Opening)
                return saved;
        }
        throw new AssertionException("Missing next opening");
    }

    private void CompareOpening(ArenaSnapshot saved)
    {
        var b = saved.Build;
        Assert.AreEqual(saved.Stamp, State.ArenaAttempt);
        Assert.AreEqual(saved.Totals, State.ArenaTotals);
        Assert.AreEqual(saved.Plan.Random, _random.Capture());
        Assert.AreEqual(saved.Plan.Signatures, State.FreezeArenaPlan().Signatures);
        Assert.AreEqual(saved.Plan.Arrivals, State.ArenaArrivals.ToArray());
        Assert.AreEqual((saved.HeroId, 1, b.PathId, b.Level, b.Xp, b.Pending, b.Hp, b.Shield),
            (State.CharacterId, State.StageIndex, State.PathId, State.Level, State.Xp,
                State.SkillPoints, State.PlayerHp, State.PlayerShield));
        Assert.AreEqual(b.Taken, State.TakenNodeIds);
        Assert.AreEqual(b.Manual, State.ManualSkillIds);
        foreach (var id in b.Equipped)
            Assert.AreEqual(!b.Manual.Contains(id), State.IsAutoCast(id), id.Value);
        Assert.AreEqual(b.SimulatedTime.Value, State.Time);
        Assert.AreEqual((float)b.CombatSeconds.Value, State.ArenaCombatSeconds);
        Assert.AreEqual(new Vector3(b.Position.X, 0, b.Position.Y), State.PlayerPosition);
        Assert.AreEqual(new Vector3(b.Facing.X, 0, b.Facing.Y), State.PlayerFacing);
        Assert.AreEqual(new Vector3(b.Velocity.X, 0, b.Velocity.Y), State.PlayerVelocity);
        Assert.AreEqual((0, 0, 0, 0, false), (State.ArenaWarnings, State.ArenaReleased,
            _enemies.LivingCount(), _legacy, _run.OpeningRecorder.Waiting));
    }

    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    [TestCase(0)]
    [TestCase(-505)]
    public void BoundReplayEverySuffixAndNextDraw(int seed)
    {
        var openings = new List<ArenaSnapshot> { First(new ContentId("character.ranger"), seed) };
        Start(seed, opening: openings[0]);
        for (int i = 1; i < 6; i++)
            openings.Add(AdvanceOpening());
        Stop();
        for (int i = 0; i < openings.Count; i++)
        {
            var saved = openings[i];
            Start(seed, opening: saved);
            CompareOpening(saved);
            Assert.AreEqual(new[] { 1, 3, 5, 8, 11, 13 }[i], State.Level);
            Assert.AreEqual(new[] { 0, 5, 10, 15, 20, 50 }[i], State.ArenaTotals.BaseDue);
            Assert.AreEqual(i == 5 ? 1 : 0, State.ArenaTotals.Bosses);
            Step();
            Assert.AreEqual(1, State.ArenaWarnings);
            Assert.Zero(State.ArenaReleased);
            Stop();
            Start(seed, opening: saved);
            CompareOpening(saved);
            for (int j = i + 1; j < openings.Count; j++)
            {
                var next = AdvanceOpening();
                Assert.IsTrue(next.Matches(openings[j]), $"seed {seed} from {i + 1} to {j + 1}");
            }
            var control = new SeededRandom(seed);
            control.Restore(openings[5].Plan.Random);
            Assert.AreEqual(control.Spawn.NextInt(0, 1000000), _random.Spawn.NextInt(0, 1000000));
            Assert.AreEqual(control.Offers.NextFloat(), _random.Offers.NextFloat());
            Assert.AreEqual(control.Affixes.NextFloat(), _random.Affixes.NextFloat());
            Assert.AreEqual(control.Drops.NextFloat(), _random.Drops.NextFloat());
            Assert.AreEqual(control.Misc.NextFloat(), _random.Misc.NextFloat());
            Stop();
        }
    }

    [Test]
    public void RankZeroOrCompleteLoadout([ValueSource(nameof(Paths))] string key, [Values] bool full)
    {
        var path = _catalog.Path(new ContentId("path." + key));
        Start(opening: First(path.CharacterId));
        Read<LevelTracker>("Progression").Grant(full ? 10000 : 999);
        Step();
        _run.ChoosePath(path.Id);
        if (full)
        {
            _catalog.TryGetTreeFor(State.CharacterId, out var tree);
            foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
                for (int tier = 1; tier <= branch.TierCount; tier++)
                    _run.TakeNode(branch.Tier(tier)[0]);
            _run.SetAutoCast(State.SkillIdAt(0), false);
            _run.SetAutoCast(State.SkillIdAt(1), false);
            _run.SetAutoCast(State.SkillIdAt(0), true);
            if (State.VolleyEvery > 0)
                _run.SetAutoCast(new ContentId("skill.ranger.volley"), false);
        }
        _world.MoveInput = Vector2.UnitX;
        _world.PlayerPosition = new Vector3(3, 0, -4);
        var saved = AdvanceOpening();
        CompareOpening(saved);
        var stats = (State.PlayerMaxHp, _combat.Weapon.Damage.Value, State.OwnedActiveCount,
            State.VolleyEvery, _combat.Health.MaxHp.ModifierCount);
        Assert.AreEqual(full ? 29 : 0, saved.Build.Taken.Count);
        if (full)
            _run.SetAutoCast(State.SkillIdAt(1), true);
        else
            _run.TakeNode(path.Skills[0].Ranks.Tier(1)[0]);
        Stop();
        Start(opening: saved);
        CompareOpening(saved);
        Assert.AreEqual(stats, (State.PlayerMaxHp, _combat.Weapon.Damage.Value, State.OwnedActiveCount,
            State.VolleyEvery, _combat.Health.MaxHp.ModifierCount));
        Assert.AreEqual(path.Id, State.PathId);
        _world.MoveInput = -Vector2.UnitX;
        Until(() => State.ArenaReleased > 0);
        Assert.Less(State.PlayerVelocity.X, 0);
        // Release the stick for stop-and-fire, and sense the target
        // relative to the restored position, not the world origin.
        _world.MoveInput = Vector2.Zero;
        if (full)
            _run.CastSkill(1);
        for (int i = 0; i < 80 && State.ArenaTotals.Damage == saved.Totals.Damage; i++)
            Step(close: true);
        Assert.Greater(State.ArenaTotals.Damage, saved.Totals.Damage);
    }

    [TestCase("hp")]
    [TestCase("shield")]
    [TestCase("location")]
    [TestCase("rank")]
    [TestCase("equipment")]
    [TestCase("history")]
    [TestCase("kills")]
    public void InvalidOpeningCannotStart(string fault)
    {
        var saved = First(new ContentId("character.ranger"));
        var b = saved.Build;
        var plan = saved.Plan;
        var totals = saved.Totals;
        if (fault == "history")
            plan = ArenaDiskTests.Snapshot(2).Plan;
        if (fault == "kills")
            totals = new ArenaTotals(1, 0, 17, 1, 0, 0, 0, 0, 0, 0);
        _catalog.TryGetTreeFor(saved.HeroId, out var tree);
        bool node = fault is "rank" or "equipment";
        var taken = node ? new[] { fault == "rank" ? tree.Branches[0].Tier(2)[0] :
            new ContentId("skill.ranger.volley") } : Array.Empty<ContentId>();
        var build = new ArenaBuild(fault == "location" ? new Vector2(30, 0) : b.Position, b.Facing, default,
            fault == "hp" ? 10000 : b.Hp, fault == "shield" ? 10 : 0, node ? 2 : 1,
            0, 0, default, taken, b.Manual, b.Equipped, b.Loadout);
        var bad = new ArenaSnapshot(saved.Stamp, saved.HeroId, saved.Seed, ArenaPhase.Opening, totals, plan, build);
        Assert.Throws<ArgumentException>(() => Start(opening: bad));
        Assert.IsFalse(_run.IsRunning);
        Assert.IsNull(_run.State);
        Assert.AreEqual((0, 0, 0), (_floors, _starts, _legacy));
        Assert.AreEqual(plan.Random, _random.Capture());
    }

    [Test]
    public void StarterAndLaterPurchaseShareOneManualRegistration()
    {
        var saved = First(new ContentId("character.beastmaster"));
        var b = saved.Build;
        var active = new ContentId("skill.beastmaster.pounce");
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        slots[3] = active;
        var build = new ArenaBuild(b.Position, b.Facing, default, b.Hp, 0, 1, 0, 0, default,
            b.Taken, slots, new[] { active }, new[] { active }, 0, 0, 0);
        var controlled = new ArenaSnapshot(saved.Stamp, saved.HeroId, saved.Seed, ArenaPhase.Opening,
            saved.Totals, saved.Plan, build);
        Start(opening: controlled);
        CompareOpening(controlled);
        Read<LevelTracker>("Progression").Grant(524);
        Step();
        _catalog.TryGetTreeFor(saved.HeroId, out var tree);
        for (int i = 1; i <= 3; i++)
            _run.TakeNode(tree.Branches[1].Tier(i)[0]);
        Assert.AreEqual(1, State.OwnedActiveCount);
        var next = AdvanceOpening();
        Assert.AreEqual(build.Loadout, next.Build.Loadout);
        Stop();
        Start(opening: next);
        CompareOpening(next);
        Assert.AreEqual(1, State.OwnedActiveCount);
        Assert.AreEqual(active, State.ManualSlotAt(3));
    }

    [Test]
    public void WarmRestoredWarningsAndCaptureCost()
    {
        var opening = First(new ContentId("character.ranger"));
        var timer = new System.Diagnostics.Stopwatch();
        long capture = 0, restore = 0;
        for (int pass = 0; pass <= 20; pass++)
        {
            timer.Restart();
            Start(opening: opening);
            timer.Stop();
            if (pass > 0)
                restore += timer.ElapsedTicks;
            _blocked = true;
            if (pass == 1)
                AllocationAssert.None(() => Step(), 40);
            _blocked = false;
            while (!_run.OpeningRecorder.NeedsCapture && State.Time < 20)
                ResolveFrame();
            timer.Restart();
            var rest = _run.OpeningRecorder.Capture(State.PlayerPosition);
            timer.Stop();
            _run.OpeningRecorder.Acknowledge(rest);
            while (!_run.OpeningRecorder.NeedsCapture && State.Time < 30)
                Step();
            timer.Restart();
            var next = _run.OpeningRecorder.Capture(State.PlayerPosition);
            timer.Stop();
            if (pass > 0)
                capture += timer.ElapsedTicks;
            Assert.AreEqual(2, next.Plan.Wave);
            Stop();
        }
        double unit = 1000000.0 / System.Diagnostics.Stopwatch.Frequency / 20;
        TestContext.WriteLine($"AR17 mean us capture={capture * unit:F2} restoreFixture={restore * unit:F2}");
    }

    [TestCase(1f)]
    [TestCase(89.99f)]
    [TestCase(90f)]
    public void NoHealthOrClockGiftOnRepeatedReopen(float hp)
    {
        var saved = First(new ContentId("character.ranger"));
        var b = saved.Build;
        var build = new ArenaBuild(b.Position, b.Facing, default, hp, 0, 1, 0, 0, default,
            b.Taken, b.Manual, b.Equipped, b.Loadout, 0, 0, 0);
        var controlled = new ArenaSnapshot(saved.Stamp, saved.HeroId, saved.Seed, ArenaPhase.Opening,
            saved.Totals, saved.Plan, build);
        for (int i = 0; i < 3; i++)
        {
            Start(opening: controlled);
            CompareOpening(controlled);
            Step();
            Assert.AreEqual(hp, State.PlayerHp);
            Assert.Zero(State.ArenaBossRecovery);
            Stop();
        }
    }

    [TestCase("ranger")]
    [TestCase("beastmaster")]
    [TestCase("dervish")]
    public void MixedPriorityAndFocusOnActualRentals(string hero)
    {
        Start(hero: hero);
        _blocked = true;
        EnemyAgent Rent(bool elite, int ordinal) => RentRegular("bullfrog", 2, 51, elite, ordinal);
        var ordinary = Rent(false, 1);
        var promoted = Rent(true, 2);
        var second = Rent(true, 3);
        Assert.IsTrue(promoted.IsElite && second.IsElite && !ordinary.IsElite);
        Assert.AreSame(promoted.Spec, ordinary.Spec);
        CheckRegular(ordinary, 2, 1.3f, 1.15f);
        CheckRegular(promoted, 2.4f, 1.3f, 1.15f);
        Assert.IsFalse(_enemies.IsLight(promoted.Id));
        for (int i = 0; i < 6; i++)
            Step(close: true);
        // Ordinary axes break a distance tie by ID within the ward tier.
        // Weighted attacks use the Elite bonus before their ID tiebreaker.
        Assert.AreEqual(hero == "beastmaster" ? ordinary.Id : promoted.Id, _combat.Targeter.CurrentTargetId);
        _combat.Targeter.Focus(second.Id);
        Step(close: true);
        Assert.AreEqual(second.Id, _combat.Targeter.CurrentTargetId);
        _combat.Targeter.Focus(ordinary.Id);
        Step(close: true);
        Assert.AreEqual(ordinary.Id, _combat.Targeter.FocusedTargetId);
        int old = ordinary.Id;
        Assert.IsTrue(_enemies.Despawn(old));
        var replacement = Rent(false, 1);
        Assert.AreSame(ordinary, replacement);
        Assert.AreNotEqual(old, replacement.Id);
        Step(close: true);
        Assert.AreEqual(-1, _combat.Targeter.FocusedTargetId);
        Assert.AreEqual(promoted.Id, _combat.Targeter.CurrentTargetId);
        _combat.Targeter.Focus(old);
        Step(close: true);
        Assert.AreEqual(-1, _combat.Targeter.FocusedTargetId);
        _combat.Targeter.Focus(promoted.Id);
        Step(close: true);
        Kill(promoted.Id);
        Step(close: true);
        Assert.AreEqual(-1, _combat.Targeter.FocusedTargetId);
        Assert.AreEqual(second.Id, _combat.Targeter.CurrentTargetId);
    }

    [Test]
    public void PromotedGuardAndSummonRetainTheirOwnRules()
    {
        Start();
        _blocked = true;
        var id = new ContentId("enemy.mossguard");
        var guard = RentRegular("mossguard", 2, 26, true, 1);
        CheckRegular(guard, 2.1f, 1.25f, 1.1f);
        Step();
        Assert.IsFalse(guard.IsVulnerable);
        Assert.IsTrue(_enemies.ApplyDamage(guard.Id, 10, State.Time, _combat).Blocked);
        Assert.AreEqual(10, _enemies.ApplyGuardPiercingDamage(guard.Id, 10, State.Time, _combat).ToHp);
        Assert.IsTrue(_enemies.Despawn(guard.Id));
        var summoned = _enemies.SpawnSummon(id, Vector3.UnitZ * 5);
        Assert.AreSame(guard, summoned);
        Assert.IsTrue(summoned.IsSummon && !summoned.IsElite && summoned.IsVulnerable);
        Assert.AreEqual((90f, 16f), (summoned.Health.Current, summoned.ContactDamage.Value));
        var panther = _catalog.Enemy(new ContentId("enemy.panther"));
        Assert.IsTrue(panther.IsLight);
        Assert.Throws<ArgumentException>(() => ArenaRules.Price(panther, true));
    }

    [Test]
    public void LostPromotedBodyKeepsDamageOrdinalAndFullWarning()
    {
        Start(seed: 17);
        while (_clears < 5 && State.Time < 150)
            ResolveFrame();
        Until(() => State.ArenaWave == 6 && State.ArenaReleased == 1);
        int original = State.ArenaEnemyId(1);
        Assert.IsTrue(_enemies.Registry.TryGet(original, out var body));
        Assert.IsTrue(body.IsElite);
        CheckRegular(body, 1.38f, 1.05f);
        Assert.IsTrue(_enemies.Stun(original, 1));
        Assert.IsTrue(body.CrowdControl.IsStunned);
        _enemies.ApplyGuardPiercingDamage(original, 10, State.Time, _combat);
        float hp = body.Health.Current;
        var before = (State.Level, State.Xp, State.ArenaTotals.Kills, State.EnemiesLeft, State.ArenaTotals.BaseDue);
        float observed = 0;
        _hub.Subscribe<EnemySpawned>(e =>
        {
            if (e.IsElite && _enemies.Registry.TryGet(e.Id, out var renewed))
                observed = renewed.Health.Current;
        });
        float signal = -1;
        _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Ordinal == 1 && e.Progress == 0)
                signal = State.Time;
        });
        Step(missing: original);
        Assert.Zero(State.ArenaEnemyId(1));
        Until(() => State.ArenaEnemyId(1) > 0);
        Assert.GreaterOrEqual(signal, 0);
        Assert.GreaterOrEqual(State.Time - signal, .999f);
        Assert.AreNotEqual(original, State.ArenaEnemyId(1));
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(1), out var replacement));
        Assert.IsTrue(replacement.IsElite);
        Assert.IsFalse(replacement.CrowdControl.IsStunned);
        Assert.AreEqual(hp, replacement.Health.Current);
        Assert.AreEqual(hp, observed);
        Assert.AreEqual(before, (State.Level, State.Xp, State.ArenaTotals.Kills, State.EnemiesLeft, State.ArenaTotals.BaseDue));
        Assert.AreEqual(984 + 1000 + 10, State.ArenaTotals.Damage, .001);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void FinalBroodPairCannotLoseChildrenOrOutliveDefeat(bool lethal)
    {
        const int seed = 536;
        Start(seed);
        while (_clears < 5 && State.Time < 150)
            ResolveFrame();
        Until(() => State.ArenaWave == 6 && State.ArenaReleased == 3);
        foreach (var actor in _enemies.Registry.Alive)
            if (actor.IsAlive)
                Kill(actor.Id);
        Until(() => State.ArenaReleased == 7);
        Kill(State.ArenaEnemyId(6));
        Kill(State.ArenaEnemyId(7));
        int a = State.ArenaEnemyId(4), b = State.ArenaEnemyId(5);
        Assert.IsTrue(_enemies.Registry.TryGet(a, out var mother));
        Assert.AreEqual("enemy.brood", mother.Spec.Id.Value);
        Kill(a);
        Kill(b);
        Kill(a);
        _blocked = true;
        for (int i = 0; i < 40; i++)
            Step();
        Assert.AreEqual((6, 7, 0, 5), (State.EnemiesLeft, State.ArenaReleased, State.ArenaWarnings, _clears));
        _blocked = false;
        Until(() => State.ArenaWarnings == 2);
        Assert.AreEqual(7, State.ArenaReleased);
        if (lethal)
        {
            Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), 0,
                Vector3.UnitX, Vector3.Zero, 1000, .5f, 900, ShotSide.AtPlayer), State.Time);
            Step();
            Assert.IsFalse(_run.IsRunning);
            Assert.AreEqual((5, 0, 50L), (_clears, State.ArenaWarnings, State.ArenaTotals.BaseDue));
            return;
        }
        for (int i = 8; i <= 13; i++)
        {
            Until(() => State.ArenaEnemyId(i) != 0);
            Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(i), out var child));
            Assert.AreEqual("enemy.scorpling", child.Spec.Id.Value);
            CheckRegular(child, 1.15f, 1.05f);
            Assert.IsFalse(child.IsElite || child.IsSummon);
            Assert.AreEqual(i <= 10 ? a : b, child.OwnerId);
            Kill(child.Id);
            Step();
            Assert.AreEqual(i == 13 ? 6 : 5, _clears);
        }
        Assert.AreEqual((42L, 56L, 16), (State.ArenaTotals.Kills, State.ArenaTotals.BaseDue, State.Level));
    }

    [Test]
    public void MixedCombatThroughPlateauWithoutGarbage()
    {
        // A narrow filter can leave later bosses, families and objectives cold on Mono.
        // Exercise the same lifecycle once, then measure a fresh run with fresh pools.
        MixedAttempt(false);
        Stop();
        MixedAttempt(true);
    }

    private void MixedAttempt(bool measure)
    {
        Start(seed: 0);
        int splits = 0, promotions = 0;
        _hub.Subscribe<EnemySpawned>(e =>
        {
            if (e.SpecId.Value == "enemy.scorpling")
                splits++;
            if (e.IsElite)
                promotions++;
        });
        void Frame()
        {
            if (_clears >= 55)
                return;
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    _enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, _combat);
            _combat.Health.Heal(100);
            Step();
        }
        Until(() => State.ArenaReleased == 1);
        if (measure)
            AllocationAssert.None(Frame, 24000);
        else
            for (int i = 0; i < 24000 && _clears < 55; i++)
                Frame();
        Assert.AreEqual(55, _clears);
        Assert.Positive(splits);
        Assert.Positive(promotions);
    }

    [Test]
    public void MixedCenturyWithActualSplitsAndCheckpoints()
    {
        const int seed = 0;
        var hero = new ContentId("character.ranger");
        var opening = First(hero, seed);
        var directory = Environment.GetEnvironmentVariable("AR21_DIR");
        using var report = directory == null ? null : new StreamWriter(Path.Combine(directory, "century.csv"));
        report?.WriteLine("wave,bodies,children,elites,peak,peakWarnings,cap,level,pending,kills,bosses,baseDue,frames,warningTicks,tickTicks,restTicks,admitTicks,restoreTicks,peakAlive,peakElite,peakRange,peakArea,peakSupport,stalls,planned,spent,earned,entitled,objective,killed,aliveAtEnd,pendingAtEnd,groups,childrenReleased,peakThreat,seconds,completionTicks");
        long T() => System.Diagnostics.Stopwatch.GetTimestamp();
        Start(seed, opening: opening);
        int allChildren = 0, pairs = 0, doubleWaves = 0, bonus = 0;
        var profile = new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp);
        float earned = 0;
        for (int wave = 1; wave <= 100; wave++)
        {
            long t = T();
            Stop();
            Start(seed, opening: opening);
            long restore = T() - t;
            _hub.Subscribe<XpChanged>(e => earned += e.Gained);
            var plan = opening.Plan;
            int extra = plan.Arrivals.Sum(a => a.Role == ArenaRole.Boss ? 0 : _catalog.Enemy(a.Id).Brood?.Count ?? 0);
            int cap = wave % 5 == 0 ? plan.Arrivals.Count + (plan.Terrain == ArenaTerrain.Slabs ? 3 : 0)
                : ArenaRules.Capacity(wave);
            int frames = 0, peak = 0, warnings = 0, splits = 0, elites = 0, group = 0;
            Assert.AreEqual(plan.Objective, State.ArenaObjective);
            int aliveAtEnd = 0, pendingAtEnd = 0, peakThreat = 0, killed = 0;
            long completion = 0;
            _hub.Subscribe<EnemyDied>(_ => killed++);
            int peakAlive = 0, peakElite = 0, peakRange = 0, peakArea = 0, peakSupport = 0, stalls = 0, spent = 0;
            _hub.Subscribe<ArenaPlacementStalled>(_ => stalls++);
            float priorSignal = -100;
            _hub.Subscribe<ArenaWarning>(e =>
            {
                if (e.Progress != 0 || e.Ordinal > plan.Arrivals.Count)
                    return;
                int next = plan.Arrivals[e.Ordinal - 1].Group;
                if (next <= group)
                    return;
                Assert.AreEqual(group + 1, next);
                Assert.GreaterOrEqual(State.Time - priorSignal, 2.98f);
                priorSignal = State.Time;
                group = next;
            });
            _hub.Subscribe<EnemySpawned>(e =>
            {
                if (e.SpecId.Value == "enemy.scorpling")
                    splits++;
                else
                    spent += ArenaRules.Price(_catalog.Enemy(e.SpecId), e.IsElite);
                if (e.IsElite)
                    elites++;
            });
            float before = earned;
            t = T();
            Step();
            long first = T() - t;
            Assert.AreEqual(Math.Max(1, plan.BossCount), State.ArenaWarnings);
            if (plan.BossCount == 2)
            {
                doubleWaves++;
                bonus += ArenaRewards.Boss(wave);
            }
            long elapsed = 0;
            // Keep each wave crowded for twelve seconds before the assisted clear.
            while (!_run.OpeningRecorder.NeedsCapture && frames < 2000)
            {
                foreach (var actor in _enemies.Registry.Alive)
                    if (actor.IsAlive && frames > 240)
                        _enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, _combat);
                _combat.Health.Heal(100);
                t = T();
                Step();
                completion = T() - t;
                if (plan.BossCount == 2 && State.ArenaPhase == ArenaRunPhase.Combat && _run.OpeningRecorder.NeedsCapture)
                {
                    var partialPair = Accept();
                    Assert.AreEqual(1, partialPair.Totals.WaveBossCredits);
                    Assert.AreEqual(opening.Totals.Kills, partialPair.Totals.Kills);
                }
                elapsed += completion;
                frames++;
                peak = Math.Max(peak, State.ArenaWarnings + _enemies.LivingCount());
                warnings = Math.Max(warnings, State.ArenaWarnings);
                int promoted = 0, ranged = 0, area = 0, support = 0, threat = 0;
                foreach (var actor in _enemies.Registry.Alive)
                {
                    if (!actor.IsAlive)
                        continue;
                    threat += ArenaRules.Price(actor.Spec, actor.IsElite);
                    promoted += actor.IsElite ? 1 : 0;
                    ranged += ArenaRules.Ranged(actor.Spec) ? 1 : 0;
                    area += ArenaRules.Area(actor.Spec) ? 1 : 0;
                    support += ArenaRules.Support(actor.Spec) ? 1 : 0;
                }
                peakThreat = Math.Max(peakThreat, threat);
                if (State.ArenaPhase == ArenaRunPhase.Combat)
                {
                    aliveAtEnd = _enemies.LivingCount();
                    pendingAtEnd = State.ArenaWarnings;
                }
                peakAlive = Math.Max(peakAlive, _enemies.LivingCount());
                peakElite = Math.Max(peakElite, promoted);
                peakRange = Math.Max(peakRange, ranged);
                peakArea = Math.Max(peakArea, area);
                peakSupport = Math.Max(peakSupport, support);
                Assert.LessOrEqual(peak, cap);
            }
            Assert.Less(frames, 2000, $"Wave {wave}");
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            bool partial = plan.Objective is ArenaObjective.Hunt or ArenaObjective.Survival ||
                plan.BossCount > 0 && wave >= 15;
            Assert.Zero(_enemies.Registry.AliveCount);
            Assert.Zero(State.ArenaWarnings);
            if (!partial)
                Assert.AreEqual(plan.Arrivals.Last().Group, group);
            Assert.IsTrue(peakElite <= 2 && peakRange <= 3 && peakArea <= 2 && peakSupport <= 1);
            int planned = plan.Arrivals.Sum(a => a.Price);
            Assert.AreEqual(opening.Totals.Kills + killed, State.ArenaTotals.Kills);
            if (!partial)
            {
                Assert.AreEqual(planned, spent);
                Assert.AreEqual(extra, splits);
                Assert.AreEqual(plan.Arrivals.Count(a => a.Elite), elites);
                Assert.AreEqual(plan.Arrivals.Count + extra, killed);
            }
            else
            {
                Assert.LessOrEqual(spent, planned);
                Assert.LessOrEqual(splits, extra);
                Assert.LessOrEqual(killed, plan.Arrivals.Count + splits);
                if (plan.Objective == ArenaObjective.Survival)
                    Assert.AreEqual(plan.Duration, (frames + 1) * _world.Dt, .001f);
                else if (plan.BossCount > 0)
                    Assert.GreaterOrEqual(killed, plan.BossCount);
                else
                    Assert.GreaterOrEqual(killed, plan.Arrivals.Count(a => a.Role == ArenaRole.Marked));
            }
            Assert.AreEqual(profile.Budget(wave, false), earned - before);
            Assert.AreEqual(wave / 5 + doubleWaves, State.ArenaTotals.Bosses);
            if (wave >= 12)
                Assert.AreEqual((30, 29, 0f), (State.Level, State.SkillPoints, State.Xp));
            allChildren += splits;
            if (elites == 2)
                pairs++;
            t = T();
            var rest = Accept();
            long capture = T() - t;
            Assert.AreEqual(wave + 1, rest.Plan.Wave);
            if (wave % 5 != 0)
                Assert.Zero(rest.Recovered.Value);
            Until(() => _run.OpeningRecorder.NeedsCapture);
            t = T();
            opening = Accept();
            long admit = T() - t;
            Assert.AreEqual(rest.Plan.Arrivals, opening.Plan.Arrivals);
            report?.WriteLine($"{wave},{plan.Arrivals.Count},{extra},{elites},{peak},{warnings},{cap}," +
                $"{State.Level},{State.SkillPoints},{State.ArenaTotals.Kills},{State.ArenaTotals.Bosses}," +
                $"{State.ArenaTotals.BaseDue},{frames},{first},{elapsed},{capture},{admit},{restore}," +
                $"{peakAlive},{peakElite},{peakRange},{peakArea},{peakSupport},{stalls},{planned},{spent}," +
                $"{earned - before},{profile.Budget(wave, false)},{plan.Objective},{killed},{aliveAtEnd}," +
                $"{pendingAtEnd},{group},{splits},{peakThreat},{(frames + 1) * _world.Dt:F2},{completion}");
        }
        Assert.Positive(pairs);
        Assert.Positive(allChildren);
        Assert.Positive(doubleWaves);
        Assert.AreEqual((101, 100, 20 + doubleWaves, 1865L + bonus),
            (State.ArenaWave, State.ArenaTotals.Cleared, State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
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
            double health = 0;
            float xp = 0;
            _hub.Subscribe<XpChanged>(e => xp += e.Gained);
            _hub.Subscribe<ArenaWaveCleared>(e =>
            {
                Assert.AreEqual(new[] { 81, 211, 524, 999, 1417, 2209 }[e.Wave - 1], xp);
                Assert.AreEqual(new[] { 3, 5, 8, 11, 13, 16 }[e.Wave - 1], State.Level);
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
                Assert.IsTrue(_enemies.Registry.TryGet(s.Id, out var agent));
                health += agent.Health.Current;
                if (s.SpecId.Value == "enemy.scorpling")
                    return;
                var entry = plans[State.ArenaWave - 1][State.ArenaReleased];
                Assert.AreEqual(entry.Role == ArenaRole.Boss ? _catalog.Boss(entry.Id).EnemySpecId : entry.Id, s.SpecId);
            });
            _blocked = pass == 2;
            for (int i = 0; i < 2000 && _clears < 6 && _run.IsRunning; i++)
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
            Assert.AreEqual((6, 6, 1, 56L), (State.ArenaWave, State.ArenaTotals.Cleared, State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
            Assert.AreEqual((1, 6, 6, 0, 0), (_floors, _starts, _clears, _ends, _legacy));
            Assert.IsTrue(State.IsPathChoiceOpen);
            Assert.AreEqual(7, State.ArenaPreviewWave);
            Assert.AreEqual(29 + plans[5].Sum(a => 1 + (_catalog.Enemy(a.Id).Brood?.Count ?? 0)), bodies);
            Assert.AreEqual(bodies, State.ArenaTotals.Kills);
            Assert.AreEqual(health, State.ArenaTotals.Damage, .001);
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
        AllocationAssert.None(() => { if (_clears < 6) ResolveFrame(); }, 1800);
        Assert.AreEqual((6, 6, 1, 56L), (State.ArenaWave, State.ArenaTotals.Cleared, State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
    }

    internal ArenaSnapshot[] MarksmanRest(int seed)
    {
        ReadContent();
        var hero = new ContentId("character.ranger");
        using var hub = new DomainEventHub();
        var prepared = ArenaRecorder.Prepare(_catalog,
            new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(hero, 17) }),
            Guid.NewGuid(), hero, new SeededRandom(seed), hub);
        var opening = new ArenaScore(prepared).Open(prepared.Build);
        Start(seed, opening: opening);
        Read<LevelTracker>("Progression").Grant(10000);
        Step();
        _run.ChoosePath(new ContentId("path.ranger.marksman"));
        Until(() => State.ArenaReleased == 5);
        ResolveFrame();
        var rest = Accept();
        Stop();
        return new[] { prepared, opening, rest };
    }

    [Test]
    public void SameHeroAcrossIndependentSpecializations()
    {
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "arena-hero-" +
            Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var saves = MarksmanRest(-505);
            var store = new LocalJsonSaveStore(directory, _catalog);
            var rest = saves[2];
            var binding = new ArenaProgress(rest.Stamp.Lineage, true,
                new[] { new ArenaBest(rest.HeroId, rest.Totals.PreviousBest) }, rest.Stamp.AttemptId);
            store.SaveProfile(PlayerProfile.Default.WithArena(binding)).GetAwaiter().GetResult();
            foreach (var snapshot in saves)
                ArenaDiskTests.Save(store, snapshot);
            byte[] Bytes(string file) => File.ReadAllBytes(Path.Combine(directory, file));
            var arena = Bytes("arena.json");
            var path = _catalog.Path(new ContentId("path.ranger.skirmisher"));
            var root = new ContentId("skill.skirmisher.ricochet-shot");
            var slots = new ContentId[SkillRunner.MaxManualSlots];
            slots[0] = root;
            var stage = new RunSnapshot(RunSnapshot.CurrentVersion, ArenaAccess.Jungle, rest.HeroId, 9, 1,
                new SeededRandom(9).Capture(), 70, 0, 12, DateTimeOffset.UnixEpoch, 11, .25f, 9,
                new[] { root }, slots, default, Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
            store.SaveRun(stage).GetAwaiter().GetResult();
            var campaign = Bytes("run.json");
            for (int pass = 0; pass < 2; pass++)
            {
                var disk = new LocalJsonSaveStore(directory, _catalog);
                CollectionAssert.AreEqual(arena, Bytes("arena.json"));
                Start(-505, opening: disk.LoadArena().Result.Value);
                Assert.AreEqual(("path.ranger.marksman", rest.Build.Hp, -505),
                    (State.PathId.Value, State.PlayerHp, State.Seed));
                Assert.AreEqual(rest.Build.Manual, State.ManualSkillIds);
                Step();
                Stop();
                CollectionAssert.AreEqual(campaign, Bytes("run.json"));
                var saved = disk.LoadRun().Result.Value;
                Start();
                _run.End();
                _random.Restore(saved.Random);
                _run.Start(new RunConfig(saved.ModeId, saved.CharacterId, saved.Seed, 1, SpawnPlan.Empty, saved));
                Assert.AreEqual((path.Id, 70f, 9, root), (State.PathId, State.PlayerHp, State.Seed, State.ManualSlotAt(0)));
                Assert.IsFalse(State.IsAutoCast(root));
                Stop();
                CollectionAssert.AreEqual(arena, Bytes("arena.json"));
                CollectionAssert.AreEqual(campaign, Bytes("run.json"));
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private void DevelopOpening(string key, bool firstSplitter = false)
    {
        var path = _catalog.Path(new ContentId("path." + key));
        Start(opening: First(path.CharacterId));
        Read<LevelTracker>("Progression").Grant(10000);
        Step();
        _run.ChoosePath(path.Id);
        _catalog.TryGetTreeFor(State.CharacterId, out var tree);
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
            for (int tier = 1; tier <= branch.TierCount; tier++)
            {
                if (firstSplitter && tier > 1 && branch.Tier(1)[0].Value == "skill.axe-master.splitter")
                    break;
                _run.TakeNode(branch.Tier(tier)[0]);
            }
        for (int i = 0; i < State.OwnedActiveCount; i++)
            _run.SetAutoCast(State.SkillIdAt(i), false);
        if (State.VolleyEvery > 0)
            _run.SetAutoCast(new ContentId("skill.ranger.volley"), false);
        Until(() => State.ArenaReleased == 5);
    }

    [Test]
    public void FourthPairSurvivesUpgradeAndRetirement()
    {
        DevelopOpening("axe-master", true);
        AxeSystem Axes() => (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Internal).GetValue(_combat);
        void Throw(bool heavy)
        {
            var axes = Axes();
            Assert.AreEqual(2, axes.TryThrowPair(State.PlayerPosition, State.PlayerPosition + Vector3.UnitZ, 1, State.Time));
            Assert.AreEqual(heavy, axes.InFlight[0].IsHeavy);
            Assert.AreEqual(heavy, axes.InFlight[1].IsHeavy);
        }
        for (int i = 0; i < 4; i++)
        {
            Throw(false);
            if (i < 3)
                Axes().Recall();
        }
        Rest();
        Assert.AreEqual(2, State.AxesInHand);
        _run.TakeNode(new ContentId("skill.axe-master.splitter-2"));
        var saved = Admit();
        Assert.AreEqual(4, saved.Build.Carry.Single(x => x.Name == "pairs").Value);
        for (int i = 0; i < 3; i++)
        {
            if (i > 0)
            {
                Stop();
                Start(opening: saved);
            }
            Throw(true);
            Axes().Recall();
            Throw(false);
        }
    }

    [TestCase("ranger.echo-archer")]
    [TestCase("bladedancer")]
    [TestCase("packleader")]
    public void HeroInputAndNextComposition(string key)
    {
        DevelopOpening(key);
        Rest();
        var saved = Admit();
        ArenaSnapshot next = default;
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: saved);
            }
            _run.MovementSkill();
            Step();
            Assert.Zero(State.MovementSkillReadyCharges);
            Assert.AreEqual(saved.Plan.Random, _random.Capture());
            Until(() => State.ArenaReleased > 0);
            Step(close: true);
            Assert.AreEqual(saved.Plan.Random, _random.Capture());
            var result = AdvanceOpening();
            Assert.AreNotEqual(saved.Plan.Random.Spawn, result.Plan.Random.Spawn);
            Assert.AreEqual((saved.Plan.Random.Misc, saved.Plan.Random.Affixes, saved.Plan.Random.Drops, saved.Plan.Random.Offers),
                (result.Plan.Random.Misc, result.Plan.Random.Affixes, result.Plan.Random.Drops, result.Plan.Random.Offers));
            if (pass == 0)
                next = result;
            else
                Assert.IsTrue(next.Matches(result));
        }
    }

    [Test]
    public void ConsumedManualVolleyDoesNotReturn()
    {
        DevelopOpening("ranger.marksman");
        Rest();
        Until(() => State.ArenaRestRemaining <= .1f);
        var volley = new ContentId("skill.ranger.volley");
        for (int i = 0; i < State.VolleyEvery; i++)
            _combat.Volley.Loose();
        _run.CastSkillNow(volley);
        Assert.IsTrue(_combat.Volley.Loose());
        var saved = Admit();
        for (int pass = 0; pass <= 2; pass++)
        {
            Stop();
            Start(opening: saved);
            Assert.Zero(State.VolleyShotsTowardNext);
            Assert.IsFalse(State.IsVolleyReady);
            _run.SetAutoCast(volley, true);
            Assert.IsFalse(_combat.Volley.Loose());
            Assert.AreEqual(1, State.VolleyShotsTowardNext);
        }
    }

    [TestCase(-.001f)]
    [TestCase(0f)]
    [TestCase(.001f)]
    public void ShieldDeadlineOnFirstFrame(float offset)
    {
        DevelopOpening("bladedancer");
        Rest();
        Until(() => State.ArenaRestRemaining <= .8f);
        _run.MovementSkill();
        var saved = Admit();
        float expiry = (float)saved.Build.Carry.Single(x => x.Name == "windExpiry").Value;
        Assert.Positive(State.PlayerGrantedShield);
        Stop();
        Start(opening: saved);
        _blocked = true;
        _world.Dt = expiry - State.Time + offset;
        Step();
        Assert.AreEqual(offset < 0, State.PlayerGrantedShield > 0);
    }

    [TestCase(0f)]
    [TestCase(.05f)]
    public void RefreshedSpeedExpiresOnAdmissionOrFirstTick(float delay)
    {
        DevelopOpening("ranger.skirmisher");
        Rest();
        _combat.HitAndRun.OnHit(State.Time);
        _world.Dt = 1 + delay;
        Step();
        _combat.HitAndRun.OnHit(State.Time);
        Assert.Positive(_combat.HitAndRun.SpeedBonus(State.Time));
        _world.Dt = HitAndRun.BurstSeconds - delay;
        Step();
        var saved = Accept();
        Assert.AreEqual(ArenaPhase.Opening, saved.Phase);
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: saved);
            }
            Assert.AreEqual(delay > 0, _combat.HitAndRun.SpeedBonus(State.Time) > 0);
            _world.Dt = .051f;
            Step();
            Assert.Zero(_combat.HitAndRun.SpeedBonus(State.Time));
        }
    }

    [Test]
    public void ImmediatePackPurchaseUsesOriginalArrivalBearing()
    {
        Start(opening: First(new ContentId("character.beastmaster")));
        Read<LevelTracker>("Progression").Grant(10000);
        Step();
        _run.ChoosePath(new ContentId("path.packleader"));
        Until(() => State.ArenaReleased == 5);
        Rest();
        _world.MoveInput = Vector2.UnitX;
        var saved = Admit();
        Assert.Greater(saved.Build.Facing.X, .9f);
        Vector3 position = default;
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: saved);
            }
            _run.TakeNode(new ContentId("skill.packleader.pack-hounds"));
            var pets = Read<PetSystem>("Pets").Pets;
            Assert.AreEqual(2, pets.Length);
            if (pass == 0)
                position = pets[1].Position;
            else
                Assert.AreEqual(position, pets[1].Position);
        }
    }

    [TestCase("ranger.skirmisher", "skill.skirmisher.storm-run")]
    [TestCase("packleader", "skill.packleader.hawk")]
    [TestCase("axe-master", "skill.axe-master.axe-storm")]
    [TestCase("soul-bond", "skill.soul-bond.apex-form")]
    public void TimedOwnerCannotOutliveItsCommittedCooldown(string path, string skill)
    {
        DevelopOpening(path);
        Rest();
        CastOwned(skill.Substring("skill.".Length));
        var saved = Admit();
        Stop();
        var fields = saved.Build.Carry.ToList();
        fields[fields.FindIndex(row => row.Name == skill)] = new HeroField(skill, saved.Build.SimulatedTime.Value + .01f);
        var broken = ReplaceCarry(saved, fields);
        Assert.Throws<ArgumentException>(() => Start(opening: broken));
        Assert.IsNull(_run.State);
        Assert.Zero(_starts + _floors);
    }

    [TestCase("ranger", int.MinValue)]
    [TestCase("beastmaster", 0)]
    [TestCase("dervish", int.MaxValue)]
    public void RepeatedRestReconstructionMatchesContinuousAdmission(string hero, int seed)
    {
        Start(seed, opening: First(new ContentId("character." + hero), seed));
        for (int wave = 1; wave <= 5; wave++)
        {
            if (wave == 5)
            {
                Until(() => State.ArenaWave == 5 && State.ArenaReleased == 1);
                _combat.ApplyDamage(42, State.Time);
            }
            while (!_run.OpeningRecorder.NeedsCapture)
                ResolveFrame();
            var recorder = _run.OpeningRecorder;
            var rest = recorder.Capture(_world.PlayerPosition);
            Assert.AreEqual(ArenaPhase.Rest, rest.Phase);
            Assert.IsNotEmpty(rest.Build.Carry);
            Assert.AreEqual(wave == 5 ? 6f : 2.5f, rest.RestSeconds);
            Assert.AreEqual(wave == 5 ? State.PlayerMaxHp * .15f : 0f, rest.Recovered.Value, .0001f);
            Assert.AreEqual(wave == 5 ? 50 : wave * 5, rest.Totals.BaseDue);
            Assert.IsFalse(_run.FinishArena(true, true));
            _run.MovementSkill();
            Step();
            Assert.AreEqual(rest.Build.SimulatedTime, State.Time);
            recorder.Acknowledge(rest);
            var expected = Admit();
            for (int repeat = 0; repeat < 10; repeat++)
            {
                Stop();
                Start(seed, opening: rest);
                CompareOpening(rest);
                Assert.AreEqual((0, 0, wave, wave + 1, rest.RestSeconds, rest.Recovered.Value),
                    (_starts, _clears, State.ArenaWave, State.ArenaPreviewWave,
                    State.ArenaRestRemaining, State.ArenaBossRecovery));
                int previews = 0;
                using var subscription = _hub.Subscribe<ArenaSectorPreview>(_ => previews++);
                Step();
                Assert.Positive(previews);
                if (repeat == 0)
                    AllocationAssert.None(() => Step(), 10);
                Assert.AreEqual(wave, State.ArenaTotals.Reached);
                Assert.IsTrue(Admit().Matches(expected), $"rest {wave} repeat {repeat}");
            }
        }
        Assert.IsTrue(_run.FinishArena(true, true));
        var end = _run.OpeningRecorder.Capture(default);
        Assert.AreEqual((ArenaOutcome.Finish, 6, 5, 1, 50L), (end.Outcome, end.Totals.Reached,
            end.Totals.Cleared, end.Totals.Bosses, end.Totals.BaseDue));
    }

    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void AppointedTestAgentsRestartTogether(int first, bool sameStep)
    {
        var template = ArenaDiskTests.Snapshot(40);
        var plan = new ArenaPlan(20, ArenaObjective.DoubleBoss, template.Plan.FloorId, ArenaTerrain.Bare,
            0, template.Plan.Random, new[] { template.Plan.Arrivals[0],
                new ArenaArrival(2, 1, new ContentId("boss.duneclaw"), ArenaRole.Boss,
                    ArenaSector.West, false, 0, 0, 0) },
            template.Plan.Bag, template.Plan.Signatures, template.Plan.RecentBosses);
        var accepted = new ArenaSnapshot(template.Stamp, template.HeroId, template.Seed,
            ArenaPhase.Opening, new ArenaTotals(20, 19, 17, 19, 3, 0, 190, 190, 131, 90), plan, template.Build);
        var buffer = new EnemyDeath[8];
        for (int pass = 0; pass <= 10; pass++)
        {
            Start();
            var score = new ArenaScore(accepted);
            // Controlled appointments only. No director, attacks, bands or new playable content.
            var a = _enemies.SpawnBoss(plan.Arrivals[0].Id, Vector3.UnitX * 5);
            var b = _enemies.SpawnBoss(plan.Arrivals[1].Id, -Vector3.UnitX * 5);
            Assert.IsTrue(a.IsAlive && b.IsAlive);
            int next = (pass & 1) == 0 ? first : 3 - first;
            int one = next == 1 ? a.Id : b.Id;
            int two = next == 1 ? b.Id : a.Id;
            Kill(one);
            Kill(one);
            if (sameStep || pass == 10)
                Kill(two);
            int count = _enemies.DrainDeaths(buffer);
            Assert.AreEqual(sameStep || pass == 10 ? 2 : 1, count);
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue(buffer[i].WasBoss);
                int ordinal = buffer[i].Id == a.Id ? 1 : buffer[i].Id == b.Id ? 2 : 0;
                Assert.IsTrue(score.Kill(20, ordinal));
                Assert.IsFalse(score.Kill(20, ordinal));
            }
            if (count == 2)
            {
                var lethal = score.End(true, true);
                Assert.AreEqual((301L, 19, 2), (lethal.Totals.BaseDue, lethal.Totals.Cleared, lethal.Totals.WaveBossCredits));
                return;
            }
            if (pass == 0)
                accepted = score.Journal().Value;
            Assert.IsNull(score.Journal());
            Assert.AreEqual((261L, 1, 19L), (accepted.Totals.BaseDue, accepted.Totals.WaveBossCredits, accepted.Totals.Kills));
            Stop();
        }
    }

    [TestCase("ranger")]
    [TestCase("dervish")]
    [TestCase("beastmaster")]
    public void FrozenTerminalRetainsBossKillWithoutClearOrXp(string hero)
    {
        Start(opening: First(new ContentId("character." + hero)));
        for (int i = 0; i < 4; i++)
            AdvanceOpening();
        int id = Boss().Id;
        var before = (State.Level, State.Xp, State.SkillPoints);
        Kill(id);
        _combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
        Step();
        var recorder = _run.OpeningRecorder;
        var terminal = recorder.Capture(default);
        Assert.AreEqual((5, 4, 1, 45L, ArenaOutcome.Death), (terminal.Totals.Reached, terminal.Totals.Cleared,
            terminal.Totals.Bosses, terminal.Totals.BaseDue, terminal.Outcome));
        Assert.AreEqual(before, (State.Level, State.Xp, State.SkillPoints));
        Assert.Zero(State.ArenaBossRecovery);
        Assert.IsFalse(_run.FinishArena(true, true));
        Assert.Throws<InvalidOperationException>(() => recorder.Acknowledge(recorder.Accepted));
        recorder.Acknowledge(terminal);
        Assert.IsFalse(recorder.Waiting);
    }

    private ArenaSnapshot Accept()
    {
        var recorder = _run.OpeningRecorder;
        var saved = recorder.Capture(_world.PlayerPosition);
        recorder.Acknowledge(saved);
        return saved;
    }

    private void Rest()
    {
        ResolveFrame();
        Assert.AreEqual(ArenaPhase.Rest, Accept().Phase);
    }

    private ArenaSnapshot Admit()
    {
        Until(() => _run.OpeningRecorder.NeedsCapture);
        var saved = Accept();
        Assert.AreEqual(ArenaPhase.Opening, saved.Phase);
        Assert.IsNotEmpty(saved.Build.Carry);
        return saved;
    }

    private void CastOwned(string id)
    {
        var key = new ContentId("skill." + id);
        var runner = Read<SkillRunner>("Skills");
        Assert.IsTrue(runner.TryIndexOf(key, out int index), id);
        Assert.IsTrue(runner.IsReady(index), id);
        _run.CastSkillNow(key);
        Assert.IsFalse(runner.IsReady(index), id);
    }

    private string Resources()
    {
        var c = _combat;
        string facts = $"{State.Time:R}/{State.PlayerHp:R}/{State.PlayerGrantedShield:R}/" +
            $"{State.MovementSkillReadyCharges}/{State.MovementSkillCooldownFraction:R}/{c.Charge.IsActive}/" +
            $"{c.Health.IsInvulnerable}/{c.Charge.IsGuarding}/{c.Focus.StationaryTime:R}/{c.Weapon.FireRate.Value:R}/" +
            $"{c.Weapon.FireRate.ModifierCount}/{c.Weapon.Damage.Value:R}/{State.VolleyShotsTowardNext}/{State.IsVolleyReady}/" +
            $"{c.SteadyAim.Stacks}/{State.FlowPoints}/{State.TranceRemaining}/{State.PerfectRhythmStacks}/" +
            $"{State.Orbit.Count}/{State.Orbit.Remaining:R}/{State.Orbit.Angle:R}/{State.AxesInHand}/{State.AxeStorm.Active}/" +
            $"{State.WhirlingAxes.IsActive}/{State.ApexRemaining:R}/{State.RidePhase}/{State.IsRideDashing}/{State.StatusCount}";
        for (int i = 0; i < State.OwnedActiveCount; i++)
            facts += $"/{State.SkillIdAt(i)}={State.SkillCooldownFraction(i):R}";
        foreach (var shade in SystemOf<ShadeSystem>("_shades").Standing)
            facts += $"/{shade.Kind}/{shade.Position}/{shade.ExpiresAt:R}/{MathF.Max(State.Time, shade.NextShotAt):R}";
        if (State.Character.Pet != null)
        {
            var pets = Read<PetSystem>("Pets");
            foreach (var pet in pets.Pets)
                facts += $"/{pet.Kind}/{pet.Id}/{pet.Health.Current:R}/{pet.MaxHp.Value:R}/{pet.State}/{pet.RescueProgress:R}/" +
                    $"{pet.Position}/{pets.IsFrenzied(pet.Id, State.Time)}";
        }
        return facts;
    }

    [Test]
    public void DevelopedOpeningMatchesRepeatedSimulation([ValueSource(nameof(Paths))] string key)
    {
        DevelopOpening(key);
        if (key == "ranger.echo-archer")
        {
            Step(close: true);
            CastOwned("echo-archer.mirror-image");
            CastOwned("echo-archer.hall-of-mirrors");
        }
        if (key == "bladedancer")
        {
            // A full level-30 build can kill all five overlapping Frogs in one release.
            // Keep the controlled victims alive long enough to earn Trance through actual hits.
            foreach (var target in _enemies.Registry.Alive)
            {
                target.Health.MaxHp.Base = 1000;
                target.Health.Heal(1000);
            }
            for (int i = 0; i < 160 && State.TranceRemaining == 0; i++)
            {
                Step(close: true);
                _combat.Health.Heal(100);
            }
            Assert.Positive(State.TranceRemaining);
            CastOwned("bladedancer.dancing-blades");
            for (int i = 0; i < 8; i++)
                Step(close: true);
            Assert.Positive(State.Orbit.Count);
        }
        if (key == "axe-master")
        {
            var axes = (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Internal).GetValue(_combat);
            Assert.Positive(axes.TryThrowPair(State.PlayerPosition, State.PlayerPosition + Vector3.UnitZ, 1, State.Time));
            axes.HitResolver.Resolve(AxeHitKind.Skill, State.ArenaEnemyId(1), 1000, State.Time, _combat, _enemies);
        }
        Rest();
        if (key == "soul-bond")
        {
            CastOwned("soul-bond.apex-form");
            CastOwned("soul-bond.challenge");
            Assert.IsTrue(_run.SetRide(true));
        }
        Until(() => State.ArenaRestRemaining <= .7f);
        if (key == "packleader")
        {
            CastOwned("packleader.frenzy");
            CastOwned("packleader.hawk");
            var pets = Read<PetSystem>("Pets");
            pets.ApplyDamage(2, 10000, State.Time, 0);
            pets.AddRescueHeadStart(2, .4f);
        }
        if (key == "axe-master")
        {
            CastOwned("axe-master.axe-storm");
            CastOwned("axe-master.whirling-axes");
        }
        if (key == "bladedancer")
            _run.MovementSkill();
        if (key == "ranger.skirmisher")
        {
            CastOwned("skirmisher.storm-run");
            _run.MovementSkill();
        }
        Until(() => State.ArenaRestRemaining < .1f);
        if (State.VolleyEvery > 0)
            for (int i = 0; i < State.VolleyEvery; i++)
                _combat.Volley.Loose();
        if (key == "ranger.marksman")
            _combat.SteadyAim.OnLoose();
        if (key == "ranger.skirmisher")
            _combat.HitAndRun.OnHit(State.Time);
        if (key is not ("bladedancer" or "ranger.marksman"))
            _run.MovementSkill();
        var opening = Admit();
        if (key == "ranger.skirmisher")
            Assert.Zero(State.MovementSkillReadyCharges);
        if (key == "bladedancer")
        {
            Assert.Positive(State.TranceRemaining);
            Assert.Positive(State.WindBarrierRemaining);
        }
        var copy = opening.Build.Carry.ToArray();
        var trace = new List<string>();
        for (int pass = 0; pass <= 3; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: opening);
            }
            Assert.AreEqual(opening.Plan.Random, _random.Capture());
            // Hold physical admissions so every restored duration can be observed through expiry.
            _blocked = true;
            for (int i = 0; i <= 230; i++)
            {
                if (pass == 0)
                    trace.Add(Resources());
                else
                    Assert.AreEqual(trace[i], Resources(), $"pass {pass}, step {i}");
                if (i == 0)
                    _run.MovementSkill();
                if (i == 9)
                    _combat.ApplyDamage(2, State.Time);
                Step();
            }
            Assert.Zero(State.PlayerGrantedShield);
            Assert.Zero(State.ApexRemaining);
            Assert.AreEqual(RidePhase.OnFoot, State.RidePhase);
            Assert.IsFalse(State.AxeStorm.Active || _combat.Health.IsInvulnerable);
            Assert.AreEqual(State.MovementSkillMaxCharges, State.MovementSkillReadyCharges);
            CollectionAssert.AreEqual(copy, opening.Build.Carry);
        }
        Stop();
        Start(opening: opening);
        _blocked = true;
        AllocationAssert.None(() => Step(), 15);
    }

    private static ArenaSnapshot ReplaceCarry(ArenaSnapshot source, IReadOnlyList<HeroField> fields)
    {
        var b = source.Build;
        var copy = new ArenaBuild(b.Position, b.Facing, b.Velocity, b.Hp, b.Shield, b.Level, b.Xp,
            b.Pending, b.PathId, b.Taken, b.Manual, b.Equipped, b.Loadout, b.SimulatedTime,
            b.ElapsedSeconds, b.CombatSeconds, fields);
        return new ArenaSnapshot(source.Stamp, source.HeroId, source.Seed, ArenaPhase.Opening,
            source.Totals, source.Plan, copy);
    }

    [TestCase("missing", 0)]
    [TestCase("tail", 0)]
    [TestCase("hero.character.beastmaster", 0)]
    [TestCase("pack", 4)]
    [TestCase("petHp", 100000)]
    [TestCase("pet.x", 40)]
    [TestCase("fallen", 1)]
    [TestCase("rescue", .5)]
    [TestCase("ride", 2)]
    [TestCase("spent", 9)]
    [TestCase("guard", 1000)]
    [TestCase("refill", -1)]
    [TestCase("bondShield", 500)]
    [TestCase("apex", 1)]
    [TestCase("frenzy", 10000)]
    [TestCase("stands", 3)]
    public void RefuseCarryBeforePublication(string key, double value)
    {
        Start(opening: First(new ContentId("character.beastmaster")));
        var original = AdvanceOpening();
        Stop();
        var fields = original.Build.Carry.ToList();
        if (key == "missing")
            fields.Clear();
        else if (key == "tail")
            fields.Add(fields[0]);
        else
            fields[fields.FindIndex(row => row.Name == key)] = new HeroField(key, value);
        var broken = ReplaceCarry(original, fields);
        fields.Clear();
        Assert.Throws<ArgumentException>(() => Start(opening: broken));
        Assert.IsNull(_run.State);
        Assert.Zero(_starts + _floors);
        Assert.AreEqual(original.Plan.Random, _random.Capture());
        Assert.IsNotEmpty(original.Build.Carry);
    }

    [Test]
    public void CarryBounds()
    {
        Assert.Throws<ArgumentException>(() => new HeroField("timer", double.NaN));
        Assert.Throws<ArgumentException>(() => new HeroField("timer", double.PositiveInfinity));
        var first = First(new ContentId("character.ranger"));
        Assert.Throws<ArgumentException>(() => ReplaceCarry(first, new HeroField[ArenaBuild.MaxCarryFields + 1]));
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(3, true)]
    public void VolleyProgressAndDiscardedPress(int shots, bool auto)
    {
        DevelopOpening("ranger.marksman");
        Rest();
        var id = new ContentId("skill.ranger.volley");
        _run.SetAutoCast(id, auto);
        for (int i = 0; i < shots; i++)
            _combat.Volley.Loose();
        var opening = Admit();
        for (int pass = 0; pass < 3; pass++)
        {
            Stop();
            Start(opening: opening);
            Assert.AreEqual((shots, shots == 3, auto),
                (State.VolleyShotsTowardNext, State.IsVolleyReady, State.IsAutoCast(id)));
            if (!auto && shots == 3)
            {
                _run.CastSkillNow(id);
                Step();
                Assert.IsTrue(State.IsVolleyReady);
                Assert.IsFalse(_combat.Volley.Loose());
                _run.CastSkillNow(id);
                Assert.IsTrue(_combat.Volley.Loose());
            }
            else
                Assert.AreEqual(shots == 3, _combat.Volley.Loose());
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void WoundedShieldAndSequentialRecharge(bool depleted)
    {
        DevelopOpening("axe-master");
        Rest();
        _run.MovementSkill();
        Step();
        Until(() => !_combat.Health.IsInvulnerable);
        _combat.ApplyDamage(depleted ? 50 : 2, State.Time);
        float shield = State.PlayerGrantedShield;
        Assert.AreEqual(depleted, shield == 0);
        var opening = Admit();
        Stop();
        Start(opening: opening);
        Assert.AreEqual(shield, State.PlayerGrantedShield);
        Assert.Zero(State.MovementSkillReadyCharges);
        _run.MovementSkill();
        Step();
        Assert.IsFalse(_combat.Charge.IsActive);
        Until(() => State.PlayerGrantedShield == 0);
        Until(() => State.MovementSkillReadyCharges > 0);
        Assert.IsFalse(_combat.Health.IsInvulnerable);
    }

    [TestCase(-.001f)]
    [TestCase(0f)]
    [TestCase(.001f)]
    public void CommittedRechargeAndEffectEdges(float offset)
    {
        DevelopOpening("ranger.skirmisher");
        Rest();
        Until(() => State.ArenaRestRemaining <= .3f);
        CastOwned("skirmisher.storm-run");
        _run.MovementSkill();
        var opening = Admit();
        Assert.AreEqual(1, State.MovementSkillReadyCharges);
        float Deadline(string name) => (float)opening.Build.Carry.Single(row => row.Name == name).Value;
        var skill = new ContentId("skill.skirmisher.storm-run");
        var reduced = _combat.Charge.Cooldown.Value;
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: opening);
            }
            _blocked = true;
            var runner = Read<SkillRunner>("Skills");
            Assert.IsTrue(runner.TryIndexOf(skill, out int index));
            _run.CastSkillNow(skill);
            _run.SetAutoCast(skill, true);
            Assert.IsFalse(runner.IsReady(index));
            _run.SetAutoCast(skill, false);
            void Advance(string name)
            {
                float target = Deadline(name) + offset;
                _world.Dt = target - State.Time;
                Step();
                Assert.AreEqual(target, State.Time);
            }
            Advance("refill");
            Assert.AreEqual(offset < 0 ? 1 : 2, State.MovementSkillReadyCharges);
            Advance("stormRun");
            Assert.AreEqual(offset < 0 ? reduced : 2 * reduced, _combat.Charge.Cooldown.Value, .0001f);
            Advance(skill.Value);
            Assert.AreEqual(offset >= 0, runner.IsReady(index));
        }
    }

    [Test]
    public void NoThirdLastStandOrFreeRecovery()
    {
        DevelopOpening("soul-bond");
        var pets = Read<PetSystem>("Pets");
        pets.ApplyDamage(1, 100000, State.Time, 0);
        Until(() => !pets.Pets[0].Health.IsInvulnerable);
        Rest();
        Until(() => State.ArenaRestRemaining <= .15f);
        pets.ApplyDamage(1, 100000, State.Time, 0);
        var opening = Admit();
        Assert.AreEqual(2, opening.Build.Carry.Single(x => x.Name == "stands").Value);
        float hp = pets.Pets[0].Health.Current;
        Assert.Less(hp, pets.Pets[0].MaxHp.Value);
        for (int pass = 0; pass < 3; pass++)
        {
            Stop();
            Start(opening: opening);
            _blocked = true;
            pets = Read<PetSystem>("Pets");
            Assert.AreEqual(hp, pets.Pets[0].Health.Current);
            Assert.IsTrue(pets.Pets[0].Health.IsInvulnerable);
            Until(() => !pets.Pets[0].Health.IsInvulnerable);
            pets.ApplyDamage(1, 100000, State.Time, 0);
            Assert.AreEqual(PetState.Fallen, pets.Pets[0].State);
        }
    }

    [Test]
    public void FallenLeadNeedsProximityAndExactRescue()
    {
        DevelopOpening("axe-master");
        Rest();
        var pets = Read<PetSystem>("Pets");
        _world.PlayerPosition = Vector3.UnitZ * 14;
        pets.ApplyDamage(1, 100000, State.Time, 0);
        pets.AddRescueHeadStart(1, .5f);
        var opening = Admit();
        for (int pass = 0; pass < 3; pass++)
        {
            Stop();
            Start(opening: opening);
            _blocked = true;
            var lead = Read<PetSystem>("Pets").Pets[0];
            Step();
            Assert.AreEqual((PetState.Fallen, .5f, 0f), (lead.State, lead.RescueProgress, lead.Health.Current));
            _world.PlayerPosition = lead.Position;
            _world.Dt = lead.RescueSeconds.Value * .499f;
            Step();
            Assert.AreEqual(PetState.Fallen, lead.State);
            _world.Dt = lead.RescueSeconds.Value * (1 - lead.RescueProgress);
            Step();
            Assert.AreNotEqual(PetState.Fallen, lead.State);
            Assert.Positive(lead.Health.Current);
            Assert.Zero(lead.RescueProgress);
        }
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void EarnedFlowAndLastTranceRelease(int phase)
    {
        DevelopOpening("bladedancer");
        foreach (var target in _enemies.Registry.Alive)
        {
            target.Health.MaxHp.Base = 1000;
            target.Health.Heal(1000);
        }
        bool Ready() => phase switch
        {
            0 => State.FlowPoints == State.FlowThreshold - 1,
            1 => State.TranceRemaining == 1,
            _ => State.TranceRemaining > 0
        };
        for (int i = 0; i < 250 && !Ready(); i++)
        {
            Step(close: true);
            _combat.Health.Heal(100);
        }
        Assert.IsTrue(Ready());
        Rest();
        var opening = Admit();
        Assert.IsTrue(Ready());
        int count = State.TranceRemaining;
        string expected = null;
        for (int pass = 0; pass < 3; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: opening);
            }
            Assert.IsTrue(Ready());
            Assert.AreEqual(count, State.TranceRemaining);
            Until(() => State.ArenaReleased > 0);
            string trace = "";
            for (int i = 0; i < 50; i++)
            {
                Step(close: true);
                trace += $"/{State.FlowPoints},{State.TranceRemaining},{State.InFlightCrescents.Length}";
            }
            if (pass == 0)
                expected = trace;
            else
                Assert.AreEqual(expected, trace);
            if (phase == 1)
                StringAssert.Contains("/0,0,", trace);
        }
    }

    [Test]
    public void DevelopedOpeningCodecAndReconstructionCost()
    {
        DevelopOpening("packleader");
        Rest();
        CastOwned("packleader.frenzy");
        CastOwned("packleader.hawk");
        var saved = Admit();
        Stop();
        var type = typeof(LocalJsonSaveStore).Assembly.GetType("Soulvail.Game.Adapters.ArenaJson", true);
        object codec = Activator.CreateInstance(type, _catalog);
        var encode = (Func<ArenaSnapshot, string>)type.GetMethod("Encode")
            .CreateDelegate(typeof(Func<ArenaSnapshot, string>), codec);
        var decode = (Func<string, ArenaSnapshot>)type.GetMethod("Decode")
            .CreateDelegate(typeof(Func<string, ArenaSnapshot>), codec);
        var timer = new System.Diagnostics.Stopwatch();
        long write = 0, read = 0, restore = 0;
        for (int pass = 0; pass <= 20; pass++)
        {
            timer.Restart();
            string json = encode(saved);
            timer.Stop();
            if (pass > 0)
                write += timer.ElapsedTicks;
            timer.Restart();
            var copy = decode(json);
            timer.Stop();
            if (pass > 0)
                read += timer.ElapsedTicks;
            Assert.IsTrue(saved.Matches(copy));
            timer.Restart();
            Start(opening: copy);
            timer.Stop();
            if (pass > 0)
                restore += timer.ElapsedTicks;
            Assert.AreEqual(4, Read<PetSystem>("Pets").Pets.Length);
            Stop();
        }
        double unit = 1000000.0 / System.Diagnostics.Stopwatch.Frequency / 20;
        TestContext.WriteLine($"AR18 mean us encode={write * unit:F2} decode={read * unit:F2} restoreFixture={restore * unit:F2}");
    }

    [TestCase(.1f)]
    [TestCase(.35f)]
    public void LiveGlideLandsOnce(float remaining)
    {
        DevelopOpening("bladedancer");
        Rest();
        Until(() => State.ArenaRestRemaining <= remaining);
        _run.MovementSkill();
        var opening = Admit();
        Assert.IsTrue(State.IsGliding);
        var velocity = State.PlayerVelocity;
        bool immune = _combat.Health.IsInvulnerable;
        int grants = 0;
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: opening);
            }
            Assert.IsTrue(State.IsGliding);
            Assert.AreEqual(velocity, State.PlayerVelocity);
            Assert.AreEqual(immune, _combat.Health.IsInvulnerable);
            Assert.Zero(State.PlayerGrantedShield);
            Assert.Zero(State.MovementSkillReadyCharges);
            _hub.Subscribe<WindBarrierGranted>(_ => grants++);
            _blocked = true;
            Until(() => !State.IsGliding);
            Assert.Positive(State.PlayerGrantedShield);
            Assert.IsFalse(_combat.Health.IsInvulnerable);
            Until(() => State.PlayerGrantedShield == 0);
            Assert.AreEqual(pass + 1, grants);
        }
    }

    [Test]
    public void AutoGapAndChargedCastSurviveAdmission()
    {
        DevelopOpening("packleader");
        Rest();
        Until(() => State.ArenaRestRemaining <= .1f);
        CastOwned("packleader.hawk");
        var opening = Admit();
        float cast = (float)opening.Build.Carry.Single(x => x.Name == "cast").Value;
        Assert.Positive(cast);
        var key = new ContentId("skill.packleader.frenzy");
        for (int pass = 0; pass <= 2; pass++)
        {
            if (pass > 0)
            {
                Stop();
                Start(opening: opening);
            }
            var skills = Read<SkillRunner>("Skills");
            Assert.IsTrue(skills.TryIndexOf(key, out int index));
            _run.SetAutoCast(key, true);
            _world.Dt = cast + SkillRunner.AutoCastGap - State.Time - .001f;
            Step();
            Assert.IsTrue(skills.IsReady(index));
            Assert.IsFalse(skills.Cast(index, State.Time, true));
            _world.Dt = cast + SkillRunner.AutoCastGap - State.Time;
            Step();
            Assert.AreEqual(cast + SkillRunner.AutoCastGap, State.Time);
            if (skills.IsReady(index))
                Assert.IsTrue(skills.Cast(index, State.Time, true));
            Assert.Positive(State.SkillCooldownFraction(index));
        }
    }
}
