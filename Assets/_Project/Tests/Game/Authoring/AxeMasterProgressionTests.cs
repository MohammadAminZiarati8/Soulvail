using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

[TestFixture]
[Category("AxeMasterProgression")]
public sealed class AxeMasterProgressionTests
{
    internal static readonly ContentId AxeMaster = new("path.axe-master");
    internal static readonly ContentId Packleader = new("path.packleader");
    internal static CharacterDefinition Beastmaster => Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");

    private static readonly (string Slug, int Gate, int Count)[] Rows =
    {
        ("long-arc", 11, 4), ("hurl", 11, 4), ("splitter", 14, 3),
        ("battle-rhythm", 14, 3), ("whirling-axes", 17, 3), ("axe-storm", 20, 3)
    };

    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private ContentCatalog _catalog;

    [SetUp]
    public void SetUp()
    {
        _hub = new DomainEventHub();
        _boot = Boot();
        _catalog = _boot.Resolve<ContentCatalog>();
    }

    [TearDown]
    public void TearDown()
    {
        _hub?.Dispose();
        _boot?.Dispose();
    }

    public static IEnumerable<TestCaseData> RankCases()
    {
        for (int row = 0; row < Rows.Length; row++)
        {
            var (slug, gate, count) = Rows[row];
            for (int rank = 1; rank <= count; rank++)
                yield return new TestCaseData(row, rank).SetName($"Purchase_{slug}_rank{rank}_level{gate}");
        }
    }

    [TestCaseSource(nameof(RankCases))]
    public void Purchase_RequiresPathLevelPredecessorAndPoint(int index, int rank)
    {
        var (slug, gate, max) = Rows[index];
        PathSpec path = _catalog.Path(AxeMaster);
        Assert.That(path.Skills.Count, Is.EqualTo(Rows.Length));
        PathSkillSpec row = path.Skills[index];
        ContentId id = RankId(slug, rank);
        ContentId[] preceding = Enumerable.Range(1, rank - 1).Select(n => RankId(slug, n)).ToArray();
        Assert.That(row.UnlockLevel, Is.EqualTo(gate), id.Value);
        Assert.That(row.Ranks.TierCount, Is.EqualTo(max), id.Value);
        Assert.That(row.Ranks.Tier(rank), Is.EqualTo(new[] { id }));
        Assert.That(_catalog.Skill(id).ParentId, Is.EqualTo(preceding.LastOrDefault()));

        RunSession below = StartRun(_catalog, _hub, Beastmaster, gate - 1);
        below.ChoosePath(AxeMaster);
        Assert.That(below.State.PathId, Is.EqualTo(gate == 11 ? default : AxeMaster));
        Refuse(below, id, gate == 11 ? typeof(KeyNotFoundException) : typeof(InvalidOperationException));

        RunSession funded = StartRun(_catalog, _hub, Beastmaster, gate);
        Refuse(funded, id, typeof(KeyNotFoundException));
        funded.ChoosePath(AxeMaster);
        Assert.That(funded.State.UnlockLevelOf(id), Is.EqualTo(gate));
        if (rank > 1)
            Refuse(funded, id, typeof(InvalidOperationException));
        foreach (ContentId prior in preceding)
        {
            Assert.That(funded.State.IsNodeAvailable(prior), Is.True, prior.Value);
            funded.TakeNode(prior);
            if (prior != preceding.Last())
                Refuse(funded, id, typeof(InvalidOperationException));
        }

        RunSession empty = StartRun(_catalog, _hub, Beastmaster, gate, points: rank - 1);
        empty.ChoosePath(AxeMaster);
        foreach (ContentId prior in preceding)
            empty.TakeNode(prior);
        Assert.That(empty.SkillPoints, Is.Zero);
        Assert.That(empty.State.IsNodeAvailable(id), Is.True, "Tree availability is independent of the point balance.");
        Refuse(empty, id, typeof(InvalidOperationException), available: true);

        Assert.That(funded.State.IsNodeAvailable(id), Is.True, $"TakeNode {id.Value} at level {gate}");
        Assert.That(funded.SkillPoints, Is.GreaterThanOrEqualTo(1));
        int points = funded.SkillPoints;
        funded.TakeNode(id);
        Assert.That(funded.SkillPoints, Is.EqualTo(points - 1), id.Value);
        Assert.That(funded.State.TakenNodeIds, Is.EqualTo(preceding.Append(id)), id.Value);
        Refuse(funded, id, typeof(InvalidOperationException));
        ContentId next = RankId(slug, rank + 1);
        if (rank < max)
            Assert.That(funded.State.IsNodeAvailable(next), Is.True, next.Value);
        else
            Refuse(funded, next, typeof(KeyNotFoundException));

        RunSession sibling = StartRun(_catalog, _hub, Beastmaster, gate);
        sibling.ChoosePath(Packleader);
        Refuse(sibling, id, typeof(KeyNotFoundException));
    }

    [Test]
    public void AuthoredRanks_HaveUniqueIdsAndNamesAndSixDistinctRootSprites()
    {
        var asset = Load<PathDefinition>("Data/Paths/AxeMaster.asset");
        Assert.That(Beastmaster.PathSlots, Is.EqualTo(new[]
        {
            Load<PathDefinition>("Data/Paths/Packleader.asset"), asset, Load<PathDefinition>("Data/Paths/SoulBond.asset")
        }));
        SkillDefinition[] definitions = asset.Skills.SelectMany(row => row.Ranks).ToArray();
        Assert.That(definitions, Has.Length.EqualTo(20));
        Assert.That(definitions.Select(rank => rank.Id), Is.Unique);
        Assert.That(definitions.Select(rank => rank.ToSpec().NameKey), Is.Unique);
        var iconBook = _boot.Resolve<SkillIconBook>();
        foreach (SkillDefinition definition in definitions)
        {
            SkillSpec skill = definition.ToSpec();
            Assert.That(_catalog.Skills.Count(candidate => candidate.Id == skill.Id), Is.EqualTo(1), skill.Id.Value);
            Assert.That(_catalog.Skills.Count(candidate => candidate.NameKey.Equals(skill.NameKey)), Is.EqualTo(1), skill.Id.Value);
            Assert.That(definition.Icon, Is.Not.Null, skill.Id.Value);
            Assert.That(AssetDatabase.Contains(definition.Icon), Is.True, skill.Id.Value);
            Assert.That(iconBook.For(skill.Id), Is.SameAs(definition.Icon), skill.Id.Value);
        }
        Assert.That(asset.Skills.Select(row => row.Ranks[0].Icon), Is.Unique);
    }

    [TestCase("path.axe-master")]
    [TestCase("path.packleader")]
    [TestCase("path.soul-bond")]
    public void Checkpoint_DerivesOnlyFromPurchasedRanksAndFreshRunOffersAllThree(string choice)
    {
        var path = new ContentId(choice);
        ContentId root = _catalog.Path(path).Skills[0].Ranks.Tier(1)[0];
        ContentId baseNode = new("skill.beastmaster.heavy-edge");
        var chosen = new List<ContentId>();
        using IDisposable paths = _hub.Subscribe<PathChosen>(evt => chosen.Add(evt.PathId));
        RunSession session = StartRun(_catalog, _hub, Beastmaster, 11);
        session.TakeNode(baseNode);
        session.ChoosePath(path);
        Assert.That(chosen, Is.EqualTo(new[] { path }));

        RunSnapshot checkpoint = default;
        using IDisposable snapshots = _hub.Subscribe<RunSnapshotTaken>(evt => checkpoint = evt.Snapshot);
        var recorder = new RunRecorder(new SeededRandom(session.State.Seed),
            new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        recorder.Take(session.State, session.State.StageIndex);
        RunSession unranked = FromCheckpoint(checkpoint);
        Assert.That(unranked.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(unranked.State.IsPathChoiceOpen, Is.True);
        Assert.That(unranked.State.TakenNodeIds, Is.EqualTo(new[] { baseNode }));
        Assert.That(unranked.SkillPoints, Is.EqualTo(9));

        session.TakeNode(root);
        recorder.Take(session.State, session.State.StageIndex);
        RunSession ranked = FromCheckpoint(checkpoint);
        Assert.That(ranked.State.PathId, Is.EqualTo(path));
        Assert.That(ranked.State.TakenNodeIds, Is.EqualTo(new[] { baseNode, root }));
        Assert.That(ranked.State.IsPathChoiceOpen, Is.False);
        Assert.That(ranked.SkillPoints, Is.EqualTo(8));
        Assert.That(chosen, Is.EqualTo(new[] { path }), "Checkpoint restoration must be silent.");

        RunSession fresh = NewSession(new RunConfig(checkpoint.ModeId, checkpoint.CharacterId,
            checkpoint.Seed, 1, SpawnPlan.Empty, restore: null));
        Assert.That(fresh.State.Level, Is.EqualTo(1));
        Assert.That(fresh.SkillPoints, Is.Zero);
        Assert.That(fresh.State.TakenNodeIds, Is.Empty);
        Assert.That(fresh.State.PathId, Is.EqualTo(default(ContentId)));
        ReachLevel(fresh, 10);
        Assert.That(fresh.State.IsPathChoiceOpen, Is.False);
        ReachLevel(fresh, 11);
        Assert.That(fresh.State.IsPathChoiceOpen, Is.True);
        Assert.That(fresh.State.PathCandidates, Is.EqualTo(new[] { Packleader, AxeMaster, new ContentId("path.soul-bond") }));
        Assert.That(fresh.SkillPoints, Is.EqualTo(10));
        ContentId other = path == AxeMaster ? Packleader : AxeMaster;
        fresh.ChoosePath(other);
        Assert.That(chosen, Is.EqualTo(new[] { path, other }));
    }

    [Test]
    public void BankedPointsSurviveEachGateInTheSameRun()
    {
        RunSession session = StartRun(_catalog, _hub, Beastmaster, 10);
        var learned = new List<ContentId>();
        foreach (int gate in new[] { 11, 14, 17, 20 })
        {
            ReachLevel(session, gate - 1);
            session.SettleFullTree();
            foreach (var (slug, _, _) in Rows.Where(row => row.Gate == gate))
                Assert.That(session.State.IsNodeAvailable(RankId(slug, 1)), Is.False, $"Lv {gate - 1}: {slug}");
            int banked = session.SkillPoints;
            Assert.That(banked, Is.EqualTo(gate - 2 - learned.Count));
            ReachLevel(session, gate);
            if (gate == 11)
                session.ChoosePath(AxeMaster);
            Assert.That(session.SkillPoints, Is.EqualTo(banked + 1));
            foreach (var (slug, _, _) in Rows.Where(row => row.Gate == gate))
            {
                ContentId root = RankId(slug, 1);
                session.TakeNode(root);
                learned.Add(root);
            }
            Assert.That(session.State.TakenNodeIds, Is.EqualTo(learned));
            Assert.That(session.SkillPoints, Is.EqualTo(gate - 1 - learned.Count));
        }
    }

    [TestCase("mode.jungle")]
    [TestCase("mode.sunscar")]
    public void Stage25_AllTwentyNinePointsBuyTheFullBuild(string place)
    {
        var mode = new ContentId(place);
        var hero = new ContentId(Beastmaster.Id);
        var random = new SeededRandom(7);
        var pets = new List<PetSpawned>();
        using IDisposable petSpawns = _hub.Subscribe<PetSpawned>(pets.Add);
        RunSession session = FromCheckpoint(new TestStart(_catalog).At(mode, hero, random.Seed, random.Capture(), 25));
        Assert.That(session.State.Level, Is.EqualTo(30));
        Assert.That(session.SkillPoints, Is.EqualTo(29));
        Assert.That(session.State.TakenNodeIds, Is.Empty);

        ContentId[] baseNodes = new[]
        {
            "heavy-edge", "swift-hands", "cleaving-return", "sharp-claws", "feral-bite",
            "pounce", "thick-hide", "lick-wounds", "quick-swap"
        }.Select(slug => new ContentId($"skill.beastmaster.{slug}")).ToArray();
        session.ChoosePath(AxeMaster);
        ContentId[] fullBuild = baseNodes.Concat(Rows.SelectMany(row =>
            Enumerable.Range(1, row.Count).Select(rank => RankId(row.Slug, rank)))).ToArray();
        foreach (ContentId id in fullBuild)
        {
            Assert.That(session.State.IsNodeAvailable(id), Is.True, id.Value);
            session.TakeNode(id);
        }
        Assert.That(session.State.TakenNodeIds, Is.EqualTo(fullBuild));
        Assert.That(session.State.TakenNodeIds.Distinct().Count(), Is.EqualTo(29));
        Assert.That(session.State.IsTreeFull, Is.True);
        Assert.That(session.SkillPoints, Is.Zero);
        Assert.That(ActiveIds(session), Is.EquivalentTo(new[]
        {
            new ContentId("skill.beastmaster.pounce"), RankId("hurl", 1),
            RankId("whirling-axes", 1), RankId("axe-storm", 1)
        }));
        Assert.That(session.State.PetHealthFraction(1), Is.Not.Null);
        Assert.That(session.State.PetHealthFraction(2), Is.Null);
        Assert.That(pets.Select(evt => evt.Id), Is.EqualTo(new[] { 1 }));
        var swaps = new List<Swapped>();
        using IDisposable swapping = _hub.Subscribe<Swapped>(swaps.Add);
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime };
        session.Tick(world);
        session.MovementSkill();
        world.Dt = 0.02f;
        session.Tick(world);
        Assert.That(swaps.Select(evt => evt.PetId), Is.EqualTo(new[] { 1 }));
        Assert.That(session.State.PlayerGrantedShield, Is.EqualTo(session.State.PlayerMaxHp * 0.25f).Within(0.01f));
    }

    [Test]
    public void OtherShippedHeroesCannotInstallAnyAxeMasterRank()
    {
        foreach (string file in new[] { "Ranger", "Oathbound" })
        {
            RunSession session = StartRun(_catalog, _hub, Load<CharacterDefinition>($"Data/Characters/{file}.asset"), 30);
            Assert.That(session.State.PathCandidates, Has.No.Member(AxeMaster), file);
            session.ChoosePath(AxeMaster);
            Assert.That(session.State.PathId, Is.EqualTo(default(ContentId)), file);
            foreach (var (slug, _, count) in Rows)
            {
                for (int rank = 1; rank <= count; rank++)
                    Refuse(session, RankId(slug, rank), typeof(KeyNotFoundException));
            }
        }
    }

    internal static ContentId RankId(string slug, int rank) =>
        new($"skill.axe-master.{slug}" + (rank == 1 ? string.Empty : $"-{rank}"));

    private static ContentId[] ActiveIds(RunSession session) =>
        Enumerable.Range(0, session.State.OwnedActiveCount).Select(session.State.SkillIdAt).ToArray();

    private static void Refuse(RunSession session, ContentId id, Type exception, bool available = false)
    {
        RunState state = session.State;
        var before = (state.PathId, state.TreeNodeCount, state.SkillPoints);
        ContentId[] learned = state.TakenNodeIds.ToArray();
        ContentId[] actives = ActiveIds(session);
        string context = $"TakeNode {id.Value}, {state.CharacterId.Value}, path {state.PathId.Value}, " +
            $"level {state.Level}, {before.SkillPoints} points";
        Assert.That(state.IsNodeAvailable(id), Is.EqualTo(available), context);
        Assert.Throws(exception, () => session.TakeNode(id), context);
        Assert.That((state.PathId, state.TreeNodeCount, state.SkillPoints), Is.EqualTo(before), context);
        Assert.That(state.TakenNodeIds, Is.EqualTo(learned), context);
        Assert.That(ActiveIds(session), Is.EqualTo(actives), context);
    }

    private RunSession FromCheckpoint(RunSnapshot snapshot) =>
        NewSession(new RunConfig(snapshot.ModeId, snapshot.CharacterId, snapshot.Seed, snapshot.StageIndex, SpawnPlan.Empty, snapshot));

    private RunSession NewSession(RunConfig config)
    {
        var random = new SeededRandom(config.Seed);
        var recorder = new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub);
        var session = new RunSession(_catalog, random, _hub, new RecordingIntents(), recorder, 64, 28, 8);
        session.Start(config);
        return session;
    }

    private static void ReachLevel(RunSession session, int level)
    {
        // Feed earned XP through the production tracker. Tick synchronises the installed tree's gates.
        const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        var tracker = (LevelTracker)typeof(RunState).GetProperty("Progression", Internal).GetValue(session.State);
        for (int previous = tracker.Level; previous < level; previous++)
            tracker.Grant((tracker.XpToNext - tracker.Xp + 0.01f) / tracker.XpGain.Value);
        session.Tick(new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime });
        Assert.That(session.State.Level, Is.EqualTo(level));
    }
}
