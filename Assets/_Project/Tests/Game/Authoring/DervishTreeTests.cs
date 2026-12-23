using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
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
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

[TestFixture]
public sealed class DervishTreeTests
{
    private static readonly ContentId Hero = new("character.dervish");
    private static readonly ContentId CrosswindId = new("skill.dervish.crosswind");
    private static readonly string[] Branches = { "crosswind", "flow", "wind" };
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private ContentCatalog _catalog;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        _catalog = _boot.Resolve<ContentCatalog>();
    }

    [TearDown]
    public void TearDown()
    {
        _hub.Dispose();
        _boot.Dispose();
    }

    [TestCase(true, 11, 4)]
    [TestCase(false, 14, 3)]
    [TestCase(false, 20, 3)]
    public void UnpublishedBladeBranch_ConvertsEachDefinitionAndEnforcesItsGate(bool fan, int gate, int count)
    {
        bool cuts = gate == 20;
        Assert.That(_catalog.TryGetTreeFor(Hero, out var spec), Is.True);
        Assert.That(_catalog.TryGetPath(new ContentId("path.bladedancer"), out _), Is.False);
        var run = Start(new RunConfig(new ContentId("mode.jungle"), Hero, 7, 1, SpawnPlan.Empty, null));
        var rules = new TreeRules(spec, _catalog);
        var tree = new SkillTree(rules, Live<EffectRegistry>(run.State, "Effects"), _hub);
        var sync = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), tree,
            typeof(SkillTree).GetMethod("SyncLevel", BindingFlags.Instance | BindingFlags.NonPublic));
        var nodes = new SkillSpec[count];
        var tiers = new ContentId[count][];
        string stem = cuts ? "skill.bladedancer.thousandcuts" : fan ? "skill.bladedancer.fanofblades" : "skill.bladedancer.dancingblades";
        EffectDefinition definition = cuts ? UnityEngine.ScriptableObject.CreateInstance<ThousandCutsDefinition>()
            : fan ? UnityEngine.ScriptableObject.CreateInstance<FanOfBladesDefinition>()
            : UnityEngine.ScriptableObject.CreateInstance<DancingBladesDefinition>();
        try
        {
            for (int i = 0; i < count; i++)
            {
                definition.GetType().GetField("_rank", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(definition, i + 1);
                var effect = definition.ToEffect();
                ContentId id = new(stem + (i == 0 ? "" : (i + 1).ToString()));
                tiers[i] = new[] { id };
                nodes[i] = new SkillSpec(id, new LocKey(stem + ".name"), new LocKey(stem + ".desc"),
                    i == 0 ? SkillKind.Active : SkillKind.Upgrade, i == 0 ? Array.Empty<IEffect>() : new[] { effect },
                    i != 0 ? null : cuts ? ((ThousandCuts)effect).Active() : fan ? ((FanOfBlades)effect).Active() : ((DancingBlades)effect).Active(),
                    i == 0 ? default : nodes[i - 1].Id);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(definition);
        }
        var branch = new PathSkillSpec(new SkillBranchSpec(nodes[0].NameKey, tiers),
            cuts ? ThousandCuts.UnlockLevel : fan ? FanOfBlades.UnlockLevel : DancingBlades.UnlockLevel);
        var path = new PathSpec(new ContentId("path.bladedancer"), Hero, nodes[0].NameKey,
            new LocKey("path.bladedancer.desc"), new[] { branch });
        rules.InstallPath(path, new ContentCatalog(Array.Empty<CharacterSpec>(), skills: nodes));
        tree.OnPathInstalled();
        foreach (var node in nodes)
        {
            sync(gate - 1);
            Assert.That(tree.IsAvailable(node.Id), Is.False);
            Assert.Throws<InvalidOperationException>(() => tree.Take(node.Id));
            sync(gate);
            Assert.That(tree.IsAvailable(node.Id), Is.True);
            tree.Take(node.Id);
        }
        run.End();
    }

    [Test]
    public void Boot_ThreeOrderedBranchesWithLocalisedRanksAndOneActive()
    {
        Assert.That(_catalog.TryGetTreeFor(Hero, out SkillTreeSpec tree), Is.True);
        Assert.That(tree.Id.Value, Is.EqualTo("tree.dervish"));
        Assert.That(tree.NodeCount, Is.EqualTo(9));
        var english = Load<LocalizationTable>("Data/Localisation/English.asset").ToDictionary();
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset").ToDictionary();

        void CheckText(LocKey key, string expected)
        {
            Assert.That(key.Key, Is.EqualTo(expected));
            Assert.That(english[key], Is.Not.Empty, expected);
            Assert.That(pseudo[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(english[key])), expected);
        }

        for (int i = 0; i < Branches.Length; i++)
        {
            SkillBranchSpec branch = tree.Branches[i];
            CheckText(branch.NameKey, $"tree.dervish.{Branches[i]}");
            Assert.That(branch.TierCount, Is.EqualTo(3));
            ContentId parent = default;
            for (int rank = 1; rank <= 3; rank++)
            {
                ContentId id = Rank(Branches[i], rank);
                Assert.That(branch.Tier(rank), Is.EqualTo(new[] { id }));
                SkillSpec skill = _catalog.Skill(id);
                Assert.That(skill.ParentId, Is.EqualTo(parent), id.Value);
                Assert.That(skill.Kind, Is.EqualTo(rank > 1 ? SkillKind.Upgrade :
                    id == CrosswindId ? SkillKind.Active : SkillKind.Passive), id.Value);
                CheckText(skill.NameKey, $"{id.Value}.name");
                CheckText(skill.DescriptionKey, $"{id.Value}.description");
                parent = id;
            }
        }

        SkillSpec crosswind = _catalog.Skill(CrosswindId);
        Assert.That(crosswind.Effects, Is.Empty);
        Assert.That(crosswind.Active.OnCast.Single(), Is.TypeOf<Crosswind>());
        TriggerClause trigger = crosswind.Active.Trigger.Clauses.Single();
        Assert.That(trigger.IsGroupOrBoss, Is.True);
        Assert.That(trigger.Threshold, Is.EqualTo(3f));
    }

    [TestCase("crosswind")]
    [TestCase("flow")]
    [TestCase("wind")]
    public void EachRank_CostsOneEarnedPointAndRequiresItsImmediatePredecessor(string branch)
    {
        RunSession run = StartRun(_catalog, _hub, Load<CharacterDefinition>("Data/Characters/Dervish.asset"), 1);
        for (int rank = 1; rank <= 3; rank++)
        {
            ContentId id = Rank(branch, rank);
            Assert.That(run.State.IsNodeAvailable(id), Is.True);
            Assert.Throws<InvalidOperationException>(() => run.TakeNode(id), "No point banked");
            EarnPoint(run.State);
            for (int later = rank + 1; later <= 3; later++)
                Assert.Throws<InvalidOperationException>(() => run.TakeNode(Rank(branch, later)), "Skipped rank");
            if (rank > 1)
                Assert.Throws<InvalidOperationException>(() => run.TakeNode(Rank(branch, rank - 1)), "Duplicate rank");
            Assert.That(run.SkillPoints, Is.EqualTo(1));
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(rank - 1));
            run.TakeNode(id);
            Assert.That(run.SkillPoints, Is.Zero);
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(rank));
            Assert.That(run.State.OwnedActiveCount, Is.EqualTo(branch == "crosswind" ? 1 : 0));
        }
    }

    [Test]
    public void LevelTen_NineEarnedPointsBuyAllThreeBranchesInAlternation()
    {
        RunSession run = StartRun(_catalog, _hub, Load<CharacterDefinition>("Data/Characters/Dervish.asset"), 1);
        for (int i = 0; i < 9; i++)
            EarnPoint(run.State);
        Assert.That(run.State.Level, Is.EqualTo(10));
        Assert.That(run.SkillPoints, Is.EqualTo(9));
        CheckBuild(run.State, 0, 0, 0);
        for (int rank = 1; rank <= 3; rank++)
        {
            run.TakeNode(Rank("flow", rank));
            CheckBuild(run.State, rank - 1, rank, rank - 1);
            run.TakeNode(Rank("wind", rank));
            CheckBuild(run.State, rank - 1, rank, rank);
            run.TakeNode(Rank("crosswind", rank));
            CheckBuild(run.State, rank, rank, rank);
            Assert.That(run.State.IsAutoCast(CrosswindId), Is.True);
        }
        Assert.That(run.SkillPoints, Is.Zero);
    }

    [TestCase(1, 2, 1.5f, 0.75f)]
    [TestCase(2, 2, 2f, 1.25f)]
    [TestCase(3, 3, 2f, 1.25f)]
    public void PurchasedCrosswind_ReleasesCumulativeWaves(int rank, int count, float multiplier, float halfWidth)
    {
        Vector3 target = Vector3.UnitZ * 4f;
        var plan = new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.frog"), target) });
        RunSession run = Start(new RunConfig(new ContentId("mode.jungle"), Hero, 7, 1, plan, null));
        for (int i = 1; i <= rank; i++)
        {
            EarnPoint(run.State);
            run.TakeNode(Rank("crosswind", i));
        }
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { target } };
        world.AddEnemy() = new EnemySense { Id = 1, Position = target, HasLineOfSight = true };
        run.Tick(world);
        run.CastSkillNow(CrosswindId);
        world.Dt = 0.375f;
        run.Tick(world);
        var waves = run.State.InFlightCrescents.ToArray()
            .Where(w => w.Source is CrescentSource.Crosswind or CrescentSource.CrosswindCentre).ToArray();
        Assert.That(waves.Length, Is.EqualTo(count));
        Assert.That(waves.Count(w => w.Source == CrescentSource.Crosswind), Is.EqualTo(2));
        float damage = Live<PlayerCombat>(run.State, "Combat").Weapon.Damage.Value;
        foreach (var wave in waves)
        {
            Assert.That(wave.Damage, Is.EqualTo(damage * multiplier).Within(0.001f));
            Assert.That(wave.HalfWidth, Is.EqualTo(halfWidth));
        }
    }

    [TestCase("mode.jungle")]
    [TestCase("mode.sunscar")]
    public void BaseOnlyCheckpoint_RetainsTwentySurplusPointsAndManualSlot(string place)
    {
        var random = new SeededRandom(7);
        RunSnapshot snapshot = new TestStart(_catalog).At(new ContentId(place), Hero, random.Seed, random.Capture(), 25);
        RunSession run = Resume(snapshot);
        Assert.That(run.SkillPoints, Is.EqualTo(29));
        var order = Branches.SelectMany(branch => Enumerable.Range(1, 3).Select(rank => Rank(branch, rank))).ToArray();
        foreach (ContentId id in order)
            run.TakeNode(id);
        run.SetAutoCast(CrosswindId, false);

        using var subscription = _hub.Subscribe<RunSnapshotTaken>(e => snapshot = e.Snapshot);
        var recorder = new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        for (int i = 0; i < 2; i++)
        {
            run.SettleFullTree();
            Assert.That(run.SkillPoints, Is.EqualTo(20));
            recorder.Take(run.State, 26);
            Assert.That(snapshot.Version, Is.EqualTo(8));
            Assert.That(snapshot.PendingLevelUps, Is.EqualTo(20));
            Assert.That(snapshot.TakenNodeIds, Is.EqualTo(order));
            run = Resume(snapshot);
            Assert.That(run.State.PathCandidates, Is.Empty);
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(order));
            Assert.That(run.SkillPoints, Is.EqualTo(20));
            Assert.That(run.State.ManualSlotAt(0), Is.EqualTo(CrosswindId));
            CheckBuild(run.State, 3, 3, 3);
        }
    }

    private static ContentId Rank(string branch, int rank) =>
        new($"skill.dervish.{branch}" + (rank == 1 ? "" : $"-{rank}"));

    private static T Live<T>(RunState state, string property) =>
        (T)typeof(RunState).GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);

    private static void EarnPoint(RunState state)
    {
        var tracker = Live<LevelTracker>(state, "Progression");
        tracker.Grant((tracker.XpToNext - tracker.Xp + 0.01f) / tracker.XpGain.Value);
    }

    private static void CheckBuild(RunState state, int crosswind, int flow, int wind)
    {
        Assert.That(state.IsTreeFull, Is.EqualTo(crosswind + flow + wind == 9));
        Assert.That(state.OwnedActiveCount, Is.EqualTo(crosswind == 0 ? 0 : 1));
        if (crosswind > 0)
        {
            Assert.That(state.SkillIdAt(0), Is.EqualTo(CrosswindId));
            Assert.That(state.SkillCooldownSeconds(0), Is.EqualTo(crosswind == 3 ? 6f : 8f));
        }

        var stats = new PlayerStats(Live<PlayerCombat>(state, "Combat"), Live<PlayerMotor>(state, "Motor"),
            Live<LevelTracker>(state, "Progression"));
        Assert.That(state.FlowThreshold, Is.EqualTo(flow >= 1 ? 4 : 5));
        Assert.That(stats.Resolve(PlayerStat.TranceShots).Value, Is.EqualTo(flow >= 2 ? 4f : 3f));
        Assert.That(stats.Resolve(PlayerStat.GrandFinaleDamage).Value, Is.EqualTo(flow == 3 ? 1f : 0f));
        Assert.That(stats.Resolve(PlayerStat.MoveSpeed).Value, Is.EqualTo(wind >= 1 ? 3.41f : 3.1f).Within(0.001f));
        Assert.That(stats.Resolve(PlayerStat.MovementSkillCooldown).Value, Is.EqualTo(wind >= 2 ? 1.5f : 2f));
        Assert.That(stats.Resolve(PlayerStat.WindBarrierFraction).Value, Is.EqualTo(wind == 3 ? 0.15f : 0f));
    }

    private RunSession Resume(RunSnapshot snapshot) =>
        Start(new RunConfig(snapshot.ModeId, Hero, snapshot.Seed, snapshot.StageIndex, SpawnPlan.Empty, snapshot));

    private RunSession Start(RunConfig config)
    {
        var random = new SeededRandom(config.Seed);
        var recorder = new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        var session = new RunSession(_catalog, random, _hub, new RecordingIntents(), recorder, 64, 28, 8);
        session.Start(config);
        return session;
    }
}
