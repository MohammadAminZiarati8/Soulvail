using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using VContainer;
using static Soulvail.Tests.Game.Authoring.DervishTreeTests;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

public sealed class BladedancerProgressionTests
{
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private ContentCatalog _catalog;
    private PathSpec _path;
    private SkillTreeSpec _base;
    private RunSession _run;
    private RunState State => _run.State;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        _catalog = _boot.Resolve<ContentCatalog>();
        _path = _catalog.Path(new ContentId("path.bladedancer"));
        Assert.That(_catalog.TryGetTreeFor(_path.CharacterId, out _base), Is.True);
    }

    [TearDown]
    public void TearDown()
    {
        _run?.End();
        _hub.Dispose();
        _boot.Dispose();
    }

    private void Start(int level) =>
        _run = StartRun(_catalog, _hub, Load<CharacterDefinition>("Data/Characters/Dervish.asset"), level);

    private ContentId Node(int row, int rank = 1) => _path.Skills[row].Ranks.Tier(rank).Single();

    private void Reject(ContentId id)
    {
        int points = State.SkillPoints;
        int taken = State.TakenNodeCount;
        Assert.That(State.IsNodeAvailable(id), Is.False, id.Value);
        Assert.Throws<InvalidOperationException>(() => _run.TakeNode(id), id.Value);
        Assert.That((State.SkillPoints, State.TakenNodeCount), Is.EqualTo((points, taken)));
    }

    [TestCase(0)]
    [TestCase(9)]
    public void TenToEleven_ChoiceIsFreeAndInstallsOnlyOnce(int baseRanks)
    {
        Start(10);
        int events = 0;
        using var sub = _hub.Subscribe<PathChosen>(_ => events++);
        if (baseRanks == 9)
            foreach (var branch in _base.Branches)
                for (int i = 1; i <= 3; i++)
                    _run.TakeNode(branch.Tier(i)[0]);

        Assert.That(State.IsPathChoiceOpen, Is.False);
        _run.ChoosePath(_path.Id);
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(State.IsNodeAvailable(Node(0)), Is.False);
        if (baseRanks == 0)
            Assert.Throws<KeyNotFoundException>(() => _run.TakeNode(Node(0)));
        else
            Assert.Throws<InvalidOperationException>(() => _run.TakeNode(Node(0)));
        Assert.That(State.SkillPoints, Is.EqualTo(9 - baseRanks));

        EarnPoint(State);
        _run.Tick(new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime });
        Assert.That(State.Level, Is.EqualTo(11));
        Assert.That(State.IsPathChoiceOpen, Is.True);
        _run.ChoosePath(default);
        _run.ChoosePath(new ContentId("path.axe-master"));
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(State.TreeNodeCount, Is.EqualTo(9));
        Assert.That(events, Is.Zero);
        _run.ChoosePath(_path.Id);
        _run.ChoosePath(_path.Id);
        _run.ChoosePath(new ContentId("path.packleader"));
        Assert.That(events, Is.EqualTo(1));
        Assert.That(State.PathId, Is.EqualTo(_path.Id));
        Assert.That(State.IsPathChoiceOpen, Is.False);
        Assert.That(State.SkillPoints, Is.EqualTo(10 - baseRanks));
        Assert.That(State.TakenNodeCount, Is.EqualTo(baseRanks));
        Assert.That(State.TreeNodeCount, Is.EqualTo(29));
        Assert.That(State.IsNodeAvailable(Node(0)) && State.IsNodeAvailable(Node(1)), Is.True);
    }

    [TestCase(0, 11)]
    [TestCase(1, 11)]
    [TestCase(2, 14)]
    [TestCase(3, 14)]
    [TestCase(4, 17)]
    [TestCase(5, 20)]
    public void Branch_RequiresItsLevelAndEveryPredecessor(int row, int gate)
    {
        Start(Math.Max(11, gate - 1));
        _run.ChoosePath(_path.Id);
        var rules = Live<SkillTree>(State, "Tree").Rules;
        int count = _path.Skills[row].Ranks.TierCount;
        for (int rank = 1; rank <= count; rank++)
        {
            var id = Node(row, rank);
            Assert.That(rules.TryLocate(id, out int branch, out int tier), Is.True);
            Assert.That((branch, tier), Is.EqualTo((row + 3, rank)));
            Assert.That(State.UnlockLevelOf(id), Is.EqualTo(gate));
            if (gate > 11)
                Reject(id);
        }
        if (gate > 11)
        {
            EarnPoint(State);
            _run.Tick(new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime });
        }
        Assert.That(State.Level, Is.EqualTo(gate));
        for (int rank = 1; rank <= count; rank++)
        {
            for (int later = rank + 1; later <= count; later++)
                Reject(Node(row, later));
            var id = Node(row, rank);
            Assert.That(State.IsNodeAvailable(id), Is.True);
            _run.TakeNode(id);
            Assert.That(State.SkillPoints, Is.EqualTo(gate - 1 - rank));
            Reject(id);
        }
    }

    [TestCase("mode.jungle", true)]
    [TestCase("mode.sunscar", false)]
    public void FullBuild_BranchFirstOrInterleaved_SpendsExactlyTwentyPlusNine(string place, bool pathFirst)
    {
        var mode = new ContentId(place);
        var random = new SeededRandom(7);
        var start = new TestStart(_catalog);
        var snapshot = start.At(mode, _path.CharacterId, random.Seed, random.Capture(), 25);
        TestContext.WriteLine(place + " stage:level " + string.Join(", ", Enumerable.Range(5, 11).Select(stage =>
            $"{stage}:{start.At(mode, _path.CharacterId, random.Seed, random.Capture(), stage).Level}")));
        Assert.That((snapshot.Level, snapshot.PendingLevelUps), Is.EqualTo((30, 29)));
        var recorder = new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        _run = new RunSession(_catalog, random, _hub, new RecordingIntents(), recorder, 64, 28, 8);
        _run.Start(new RunConfig(mode, _path.CharacterId, random.Seed, 25, SpawnPlan.Empty, snapshot));
        _run.ChoosePath(_path.Id);
        var stats = new PlayerStats(Live<PlayerCombat>(State, "Combat"), Live<PlayerMotor>(State, "Motor"),
            Live<LevelTracker>(State, "Progression"));
        float rate = stats.Resolve(PlayerStat.FireRate).Value;
        var branches = _path.Skills.Reverse().Select(s => s.Ranks).Concat(_base.Branches).ToArray();
        var purchases = branches.SelectMany(b => Enumerable.Range(1, b.TierCount).Select(rank => (rank, id: b.Tier(rank)[0])));
        int spent = 0;
        foreach (var purchase in pathFirst ? purchases : purchases.OrderBy(p => p.rank))
        {
            _run.TakeNode(purchase.id);
            Assert.That(State.SkillPoints, Is.EqualTo(29 - ++spent));
            if (spent == 20 && pathFirst)
            {
                foreach (var id in State.TakenNodeIds)
                    Reject(id);
                Assert.That(State.SkillPoints, Is.EqualTo(9));
            }
        }
        Assert.That(State.TakenNodeIds.Count(id => _path.TryLocate(id, out _, out _)), Is.EqualTo(20));
        Assert.That(State.TakenNodeIds.Distinct().Count(), Is.EqualTo(29));
        Assert.That(State.IsTreeFull, Is.True);
        Assert.That(State.OwnedActiveCount, Is.EqualTo(4));
        for (int i = 0; i < State.OwnedActiveCount; i++)
        {
            var id = State.SkillIdAt(i);
            Assert.That(State.IsAutoCast(id), Is.True);
            _run.SetAutoCast(id, false);
            Assert.That(State.ManualSlotAt(i), Is.EqualTo(id));
        }
        foreach (var id in State.TakenNodeIds)
            Reject(id);
        _run.SettleFullTree();
        Assert.That(State.SkillPoints, Is.Zero);

        void Check(PlayerStat stat, float value) =>
            Assert.That(stats.Resolve(stat).Value, Is.EqualTo(value).Within(0.0001f), stat.ToString());
        Check(PlayerStat.BladeDamage, 1.12f);
        Check(PlayerStat.FireRate, rate * 1.1f);
        Check(PlayerStat.BladeExtraHits, 1f);
        Check(PlayerStat.BladeWidth, 1.15f);
        Check(PlayerStat.BladeReach, 2f);
        Check(PlayerStat.RazorDamage, 0.35f);
        Check(PlayerStat.RazorSides, 1f);
        Check(PlayerStat.RazorHits, 2f);
        Check(PlayerStat.PerfectRhythmLimit, 5f);
        Check(PlayerStat.PerfectRhythmBonus, 0.08f);
        Check(PlayerStat.TranceShots, 4f);
        Assert.That(State.FlowThreshold, Is.EqualTo(4));
    }

    [TestCase(1, true)]
    [TestCase(1, false)]
    [TestCase(3, true)]
    [TestCase(3, false)]
    [TestCase(5, true)]
    [TestCase(5, false)]
    public void PurchasedActive_ReleasesMaxRankThroughRunner(int row, bool auto)
    {
        var random = new SeededRandom(7);
        var recorder = new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        _run = new RunSession(_catalog, random, _hub, new RecordingIntents(), recorder, 64, 28, 8);
        var target = Vector3.UnitZ * 3f;
        var plan = new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.bullfrog"), target) });
        _run.Start(new RunConfig(new ContentId("mode.jungle"), _path.CharacterId, random.Seed, 1, plan, null));
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { target } };
        world.AddEnemy() = new EnemySense { Id = 1, Position = target, HasLineOfSight = true };
        for (int level = 1; level < 20; level++)
            EarnPoint(State);
        _run.Tick(world);
        var enemies = Live<EnemySystem>(State, "Enemies");
        if (auto && row != 3)
        {
            var boss = enemies.SpawnBuriedKingPrototype(target);
            world.AddEnemy() = new EnemySense { Id = boss.Id, Position = target, HasLineOfSight = true };
        }
        foreach (var enemy in enemies.Registry.Alive)
        {
            enemy.Health.MaxHp.Base = 10000;
            enemy.Health.Heal(10000);
        }
        _run.ChoosePath(_path.Id);
        _run.TakeNode(Node(row));
        Assert.That(State.IsAutoCast(Node(row)), Is.True);
        if (!auto)
            _run.SetAutoCast(Node(row), false);
        for (int i = 2; i <= _path.Skills[row].Ranks.TierCount; i++)
            _run.TakeNode(Node(row, i));
        var casts = new List<SkillCast>();
        var waves = new List<CrescentWave>();
        var cuts = new List<BladeCut>();
        using var cast = _hub.Subscribe<SkillCast>(casts.Add);
        using var wave = _hub.Subscribe<CrescentReleased>(e => waves.Add(e.Wave));
        using var cut = _hub.Subscribe<BladeCut>(cuts.Add);
        world.Dt = 0.01f;
        _run.Tick(world);
        if (!auto)
        {
            Assert.That(casts, Is.Empty);
            Assert.That(State.ManualSlotAt(0), Is.EqualTo(Node(row)));
            _run.CastSkill(0);
        }
        for (int i = 0; i < 145; i++)
            _run.Tick(world);
        Assert.That(casts.Single().SkillId, Is.EqualTo(Node(row)));
        Assert.That(casts.Single().WasAuto, Is.EqualTo(auto));
        if (row == 1)
        {
            var fan = waves.Where(w => w.Source == CrescentSource.Fan).ToArray();
            Assert.That(fan, Has.Length.EqualTo(14));
            Assert.That(fan.All(w => w.HitLimit == 3), Is.True);
        }
        else if (row == 3)
        {
            Assert.That(State.Orbit.Count, Is.EqualTo(5));
            Assert.That(State.Orbit.Radius, Is.EqualTo(2.85f).Within(0.0001f));
        }
        else
            Assert.That(cuts.Any(c => c.Finisher), Is.True);
    }
}
