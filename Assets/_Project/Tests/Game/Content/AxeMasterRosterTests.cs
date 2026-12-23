using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;
using VContainer;
using static Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Content;

[TestFixture]
[Category("AxeMasterCompatibility")]
public sealed class AxeMasterRosterTests
{
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Oathbound = new("character.oathbound");
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId AxeMaster = new("path.axe-master");
    private static readonly ContentId Packleader = new("path.packleader");
    private static readonly ContentId LongArc = new("skill.axe-master.long-arc");

    private IObjectResolver _boot;
    private ContentCatalog _catalog;
    private string _directory;
    private LocalJsonSaveStore _disk;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _catalog = _boot.Resolve<ContentCatalog>();
        _directory = TemporaryDirectory();
        _disk = new LocalJsonSaveStore(_directory);
    }

    [TearDown]
    public void TearDown()
    {
        _boot.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public void PackleaderCheckpointRetainsTwentyRanksAnimalsAndLook()
    {
        var namedSkills = Ids("skill.packleader.pack-hounds", "skill.packleader.howl", "skill.packleader.boar",
            "skill.packleader.thick-pelts", "skill.packleader.hawk", "skill.packleader.frenzy");
        var rankCounts = new[] { 4, 4, 3, 3, 3, 3 };
        PathSpec spec = _catalog.Path(Packleader);
        Assert.That(spec.Skills.Count, Is.EqualTo(6));
        var learned = new List<ContentId>();
        for (int row = 0; row < namedSkills.Length; row++)
        {
            var branch = spec.Skills[row].Ranks;
            Assert.That(branch.TierCount, Is.EqualTo(rankCounts[row]));
            for (int rank = 1; rank <= rankCounts[row]; rank++)
            {
                var stable = rank == 1 ? namedSkills[row] : new ContentId($"{namedSkills[row].Value}-{rank}");
                Assert.That(branch.Tier(rank), Is.EqualTo(new[] { stable }));
                learned.Add(stable);
            }
        }

        var saved = RoundTrip(Snapshot(Beastmaster, 30, 9, learned.ToArray()));
        using var scope = ResumeScope(_boot, saved);
        var run = scope.Resolve<RunSession>();
        var hub = scope.Resolve<DomainEventHub>();
        var pets = new List<PetSpawned>();
        int howls = 0;
        int hawks = 0;
        using var onPet = hub.Subscribe<PetSpawned>(pets.Add);
        using var onHowl = hub.Subscribe<PackHowled>(_ => howls++);
        using var onHawk = hub.Subscribe<HawkArrived>(_ => hawks++);
        var body = Object.Instantiate(Load<CharacterDefinition>("Data/Characters/Beastmaster.asset").ToLook().Body);
        try
        {
            var view = body.GetComponent<PathLookView>();
            view.Construct(hub, run, null);
            Start(run, saved);

            Assert.That(run.State.TakenNodeCount, Is.EqualTo(20));
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(learned));
            Assert.That(run.State.PathId, Is.EqualTo(Packleader));
            Assert.That(run.State.IsPathChoiceOpen, Is.False);
            Assert.That(run.State.OwnedActiveCount, Is.EqualTo(3));
            Assert.That(Enumerable.Range(0, 3).Select(run.State.SkillIdAt),
                Is.EqualTo(new[] { namedSkills[1], namedSkills[4], namedSkills[5] }));
            Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(11f));
            Assert.That(pets.Select(pet => pet.Kind), Is.EquivalentTo(
                new[] { PetKind.Hound, PetKind.PackHound, PetKind.PackHound, PetKind.Boar }));
            Assert.That(pets.Count(pet => pet.IsLead), Is.EqualTo(1));
            Assert.That(view.Look, Is.SameAs(Load<PathDefinition>("Data/Paths/Packleader.asset").Look));
            Assert.That(view.Look, Is.Not.SameAs(Load<PathDefinition>("Data/Paths/AxeMaster.asset").Look));
            Assert.That(view.Look.HasAxeEdge, Is.False);
            Assert.That(view.IsShimmering, Is.False);

            run.CastSkillNow(namedSkills[1]);
            run.CastSkillNow(namedSkills[4]);
            Assert.That(howls, Is.EqualTo(1));
            Assert.That(hawks, Is.EqualTo(1));
            Assert.That(run.State.IsSkillReady(0), Is.False);
            Assert.That(run.State.IsNodeAvailable(LongArc), Is.False);
            Assert.Throws<KeyNotFoundException>(() => run.TakeNode(LongArc));
            run.ChoosePath(AxeMaster);
            Assert.That(run.State.PathId, Is.EqualTo(Packleader));
        }
        finally
        {
            run.End();
            Object.DestroyImmediate(body);
        }
    }

    [TestCase("marksman", "skill.marksman.rain-of-arrows", 10f)]
    [TestCase("skirmisher", "skill.skirmisher.ricochet-shot", 8f)]
    [TestCase("echo-archer", "skill.echo-archer.mirror-image", 14f)]
    public void RangerCheckpointRetainsPathAndLearnedActive(string path, string skillId, float cooldown)
    {
        var expectedPath = new ContentId("path.ranger." + path);
        var active = new ContentId(skillId);
        var saved = RoundTrip(Snapshot(Ranger, 11, 9, new[] { active },
            new ContentId[6] { default, active, default, default, default, default }));
        using var scope = ResumeScope(_boot, saved);
        var run = scope.Resolve<RunSession>();
        var hub = scope.Resolve<DomainEventHub>();
        var world = scope.Resolve<WorldSnapshot>();
        int shades = 0;
        float damage = 0f;
        int target = 0;
        using var onShade = hub.Subscribe<ShadeAppeared>(_ => shades++);
        using var onDamage = hub.Subscribe<EnemyDamaged>(e => damage += e.Amount);
        using var onSpawn = hub.Subscribe<EnemySpawned>(e => target = e.Id);
        Start(run, saved, FrogPlan());
        try
        {
            Assert.That(run.State.PathId, Is.EqualTo(expectedPath));
            Assert.That(run.State.PathCandidates, Is.EqualTo(
                Ids("path.ranger.marksman", "path.ranger.skirmisher", "path.ranger.echo-archer")));
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(new[] { active }));
            Assert.That(run.State.OwnedActiveCount, Is.EqualTo(1));
            Assert.That(run.State.SkillIdAt(0), Is.EqualTo(active));
            Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(cooldown));
            Assert.That(run.State.ManualSlotAt(1), Is.EqualTo(active));

            world.Dt = StageFlow.ArrivalTime;
            run.Tick(world);
            Assert.That(target, Is.Positive);
            world.MoveInput = System.Numerics.Vector2.UnitX;
            world.AddEnemy() = new EnemySense { Id = target, Position = Point.UnitZ * 2f, HasLineOfSight = true };
            world.Dt = 0.02f;
            run.Tick(world);
            run.CastSkill(1);
            Assert.That(run.State.IsSkillReady(0), Is.False);
            switch (path)
            {
                case "marksman":
                    Assert.That(run.State.ActiveZoneCount, Is.EqualTo(1));
                    break;
                case "skirmisher":
                    Assert.That(run.State.InFlightProjectiles, Is.EqualTo(1));
                    for (int tick = 0; tick < 30 && damage == 0f; tick++)
                        run.Tick(world);
                    Assert.That(damage, Is.Positive);
                    break;
                case "echo-archer":
                    Assert.That(shades, Is.EqualTo(1));
                    break;
            }

            AssertAxeRankUnavailable(run);
            Assert.That(run.State.PathId, Is.EqualTo(expectedPath));
        }
        finally
        {
            run.End();
        }
    }

    [Test]
    public void OrdinaryEligibilityAndOathboundSelectionProgressionAndCombat()
    {
        Assert.That(ClassUnlocks.IsUnlocked(Ranger, PlayerProfile.Default, _catalog), Is.True);
        Assert.That(ClassUnlocks.IsUnlocked(Oathbound, PlayerProfile.Default, _catalog), Is.True);
        Assert.That(ClassUnlocks.IsUnlocked(Beastmaster, PlayerProfile.Default, _catalog), Is.False);
        Assert.That(ClassUnlocks.CanBuy(Beastmaster, PlayerProfile.Default.WithShards(4999), _catalog), Is.False);
        Assert.That(ClassUnlocks.CanBuy(Beastmaster, PlayerProfile.Default.WithShards(5000), _catalog), Is.True);
        Assert.That(PlaceUnlocks.IsUnlocked(Jungle, PlayerProfile.Default, _catalog), Is.True);
        Assert.That(PlaceUnlocks.IsUnlocked(Sunscar, PlayerProfile.Default, _catalog), Is.False);
        Assert.That(PlaceUnlocks.IsUnlocked(Sunscar, PlayerProfile.Default.WithFinished(Jungle), _catalog), Is.True);

        var profiles = new ProfileStore(_disk);
        profiles.Adopt(PlayerProfile.Default);
        profiles.Pick(Oathbound, Jungle);
        var profile = _disk.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(profile.SelectedCharacterId, Is.EqualTo(Oathbound));
        Assert.That(profile.SelectedModeId, Is.EqualTo(Jungle));

        var saved = Snapshot(profile.SelectedCharacterId, 11, 10);
        using var scope = ResumeScope(_boot, saved);
        var run = scope.Resolve<RunSession>();
        var world = scope.Resolve<WorldSnapshot>();
        var intents = scope.Resolve<IntentBuffer>();
        var hub = scope.Resolve<DomainEventHub>();
        int enemy = 0;
        float damage = 0f;
        using var onSpawn = hub.Subscribe<EnemySpawned>(e => enemy = e.Id);
        using var onHit = hub.Subscribe<EnemyDamaged>(e => damage += e.Amount);
        Start(run, saved, FrogPlan());
        try
        {
            AssertAxeRankUnavailable(run);
            Assert.That(run.State.PathId, Is.EqualTo(default(ContentId)));
            var first = new ContentId("skill.oathbound.keen-censer");
            run.TakeNode(first);
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(new[] { first }));
            Assert.That(run.SkillPoints, Is.EqualTo(9));

            world.Dt = StageFlow.ArrivalTime;
            run.Tick(world);
            Assert.That(enemy, Is.Positive);
            world.AddEnemy() = new EnemySense { Id = enemy, Position = Point.UnitZ * 2f, HasLineOfSight = true };
            world.Dt = 0.025f;
            for (int tick = 0; tick < 40 && damage == 0f; tick++)
            {
                intents.Clear();
                run.Tick(world);
                if (intents.ConeHits.Count != 0)
                    run.ReportConeHits(new[] { enemy });
            }
            Assert.That(damage, Is.GreaterThan(13f));
            Assert.That(run.State.AxesInHand, Is.Zero);
        }
        finally
        {
            run.End();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FreshBeastmasterAttemptCanChooseEitherExclusiveCard(bool axeFirst)
    {
        var selected = axeFirst ? AxeMaster : Packleader;
        var other = axeFirst ? Packleader : AxeMaster;
        var hero = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
        var timeManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset").Single();
        string cleanTime = EditorUtility.IsDirty(timeManager) ? null : EditorJsonUtility.ToJson(timeManager);

        using var hub = new DomainEventHub();
        var run = StartRun(_catalog, hub, hero, level: 11);
        using var pause = new RunPause();
        GameObject screen = null;
        try
        {
            screen = OpenTree(_boot, run, pause);
            var cards = screen.GetComponentInChildren<PathCardsView>(true);
            Assert.That(cards.CardText(0), Is.EqualTo("Packleader"));
            Assert.That(cards.CardText(1), Is.EqualTo("Axe Master"));
            Assert.That(cards.CardText(2), Is.EqualTo("Soul Bond"));
            Assert.That(cards.Card(0).interactable, Is.True);
            Assert.That(cards.Card(1).interactable, Is.True);
            Assert.That(cards.Card(2).interactable, Is.True);
            cards.Card(axeFirst ? 1 : 0).onClick.Invoke();
            cards.Confirm();
            Assert.That(run.State.PathId, Is.EqualTo(selected));
            Assert.That(run.SkillPoints, Is.EqualTo(10));
            run.ChoosePath(other);
            Assert.That(run.State.PathId, Is.EqualTo(selected));
            run.TakeNode(axeFirst ? LongArc : new ContentId("skill.packleader.pack-hounds"));
        }
        finally
        {
            Object.DestroyImmediate(screen);
            run.End();
            pause.Dispose();
            if (cleanTime != null && EditorJsonUtility.ToJson(timeManager) == cleanTime)
                EditorUtility.ClearDirty(timeManager);
        }

        var fresh = StartRun(_catalog, hub, hero, level: 1);
        try
        {
            Assert.That(fresh.State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(fresh.State.TakenNodeCount, Is.Zero);
            Assert.That(fresh.State.OwnedActiveCount, Is.Zero);
            Assert.That(fresh.State.AxesInHand, Is.EqualTo(2));
            Assert.That(fresh.State.IsPathChoiceOpen, Is.False);
            fresh.ChoosePath(other);
            Assert.That(fresh.State.PathId, Is.EqualTo(default(ContentId)));
        }
        finally
        {
            fresh.End();
        }

        var eligible = StartRun(_catalog, hub, hero, level: 11);
        try
        {
            eligible.ChoosePath(other);
            eligible.ChoosePath(selected);
            Assert.That(eligible.State.PathId, Is.EqualTo(other));
            Assert.That(eligible.SkillPoints, Is.EqualTo(10));
        }
        finally
        {
            eligible.End();
        }
    }

    private static void AssertAxeRankUnavailable(RunSession run)
    {
        int points = run.SkillPoints;
        Assert.That(run.State.PathCandidates, Has.No.Member(AxeMaster));
        Assert.That(run.State.IsNodeAvailable(LongArc), Is.False);
        Assert.Throws<KeyNotFoundException>(() => run.TakeNode(LongArc));
        run.ChoosePath(AxeMaster);
        Assert.That(run.State.TakenNodeIds, Has.No.Member(LongArc));
        Assert.That(run.SkillPoints, Is.EqualTo(points));
    }

    private static SpawnPlan FrogPlan() =>
        new(new[] { new SpawnPlan.Entry(new ContentId("enemy.frog"), Point.UnitZ * 2f) });

    private RunSnapshot RoundTrip(RunSnapshot snapshot)
    {
        _disk.SaveRun(snapshot).GetAwaiter().GetResult();
        return _disk.LoadRun().GetAwaiter().GetResult().Value;
    }
}
