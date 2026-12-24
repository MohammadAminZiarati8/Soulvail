using System;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Adapters;

[TestFixture]
[Category("AxeMasterCompatibility")]
public sealed class AxeMasterSaveCompatibilityTests
{
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId AxeMaster = new("path.axe-master");
    private static readonly ContentId Pounce = new("skill.beastmaster.pounce");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly RandomState Streams = new(101, 202, 303, 404, 505);
    private static readonly ContentId[] BaseSkills = Ids(
        "skill.beastmaster.heavy-edge", "skill.beastmaster.swift-hands", "skill.beastmaster.thick-hide",
        "skill.beastmaster.sharp-claws", "skill.beastmaster.feral-bite", "skill.beastmaster.pounce");

    // Written independently of JsonUtility, in the field order of the pre-change formats.
    private const string ProfileV4 =
        "{\"version\":4,\"hapticsEnabled\":false,\"seenFirstActiveHint\":true,\"shards\":5432," +
        "\"unlockedCharacterIds\":[\"character.beastmaster\",\"character.gravecaller\"]," +
        "\"metArchetypeIds\":[\"enemy.frog\",\"enemy.apex\"],\"locale\":\"en\"}";

    private const string RunV7 =
        "{\"version\":7,\"modeId\":\"mode.jungle\",\"characterId\":\"character.beastmaster\"," +
        "\"seed\":7,\"stageIndex\":16,\"randomSpawn\":101,\"randomOffers\":202,\"randomAffixes\":303," +
        "\"randomDrops\":404,\"randomMisc\":505,\"playerHp\":73.5,\"playerShield\":0,\"runTime\":120," +
        "\"writtenAt\":\"2026-09-12T08:30:00.0000000+00:00\",\"level\":19,\"xp\":25,\"pendingLevelUps\":14," +
        "\"takenNodeIds\":[\"skill.packleader.pack-hounds\",\"skill.packleader.howl\"," +
        "\"skill.packleader.pack-tactics\",\"skill.packleader.pack-tactics-2\"]," +
        "\"manualSkillIds\":[\"\",\"skill.packleader.howl\",\"\",\"\"]}";

    private string _directory;
    private LocalJsonSaveStore _disk;

    [SetUp]
    public void SetUp()
    {
        _directory = TemporaryDirectory();
        _disk = new LocalJsonSaveStore(_directory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [TestCase(false)]
    [TestCase(true)]
    public void ProfilePreservesHistoryAndCampaignFields(bool preChange)
    {
        var owned = Ids("character.beastmaster", "character.gravecaller");
        var met = Ids("enemy.frog", "enemy.apex");
        if (preChange)
        {
            File.WriteAllText(Path.Combine(_directory, LocalJsonSaveStore.ProfileFileName), ProfileV4);
        }
        else
        {
            var profile = new PlayerProfile(PlayerProfile.CurrentVersion, false, true, 5432, owned, met, "en",
                new[] { Jungle }, new[] { new ModeBest(Jungle, 30), new ModeBest(Sunscar, 12) }, Beastmaster, Sunscar, ArenaProgress.Empty);
            _disk.SaveProfile(profile).GetAwaiter().GetResult();
        }

        PlayerProfile loaded = _disk.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(loaded.Version, Is.EqualTo(6));
        Assert.That(loaded.Shards, Is.EqualTo(5432));
        Assert.That(loaded.UnlockedCharacterIds, Is.EqualTo(owned));
        Assert.That(loaded.MetArchetypeIds, Is.EqualTo(met));
        Assert.That(loaded.Locale, Is.EqualTo("en"));
        Assert.That(loaded.HapticsEnabled, Is.False);
        Assert.That(loaded.SeenFirstActiveHint, Is.True);
        Assert.That(loaded.FinishedModeIds, Is.EqualTo(preChange ? Array.Empty<ContentId>() : new[] { Jungle }));
        Assert.That(loaded.BestStages.Count, Is.EqualTo(preChange ? 0 : 2));
        Assert.That(loaded.BestStage(Jungle), Is.EqualTo(preChange ? 0 : 30));
        Assert.That(loaded.BestStage(Sunscar), Is.EqualTo(preChange ? 0 : 12));
        Assert.That(loaded.SelectedCharacterId, Is.EqualTo(preChange ? default : Beastmaster));
        Assert.That(loaded.SelectedModeId, Is.EqualTo(preChange ? default : Sunscar));
    }

    [Test]
    public void PreChangeRunKeepsProgressAndMigratesOnlyRenamedRanks()
    {
        File.WriteAllText(Path.Combine(_directory, LocalJsonSaveStore.RunFileName), RunV7);
        RunSnapshot loaded = ReadRun();
        Assert.That(loaded.Version, Is.EqualTo(8));
        Assert.That(loaded.ModeId, Is.EqualTo(Jungle));
        Assert.That(loaded.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(loaded.Seed, Is.EqualTo(7));
        Assert.That(loaded.StageIndex, Is.EqualTo(16));
        Assert.That(loaded.Random, Is.EqualTo(new RandomState(101, 202, 303, 404, 505)));
        Assert.That(loaded.PlayerHp, Is.EqualTo(73.5f));
        Assert.That(loaded.RunTime, Is.EqualTo(120f));
        Assert.That(loaded.WrittenAt, Is.EqualTo(new DateTimeOffset(2026, 9, 12, 8, 30, 0, TimeSpan.Zero)));
        Assert.That((loaded.Level, loaded.Xp, loaded.PendingLevelUps), Is.EqualTo((19, 25f, 14)));
        Assert.That(loaded.TakenNodeIds, Is.EqualTo(Ids("skill.packleader.pack-hounds", "skill.packleader.howl",
            "skill.packleader.boar", "skill.packleader.boar-2")));
        Assert.That(loaded.ManualSkillIds, Is.EqualTo(new ContentId[6]
            { default, new("skill.packleader.howl"), default, default, default, default }));

        using var boot = Boot();
        using var scope = ResumeScope(boot, loaded);
        var run = scope.Resolve<RunSession>();
        Start(run, loaded);
        try
        {
            Assert.That(run.State.PathId.Value, Is.EqualTo("path.packleader"));
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(loaded.TakenNodeIds));
            Assert.That(run.State.OwnedActiveCount, Is.EqualTo(1));
            Assert.That(run.State.ManualSlotAt(1).Value, Is.EqualTo("skill.packleader.howl"));
            Assert.That(run.SkillPoints, Is.EqualTo(14));
        }
        finally
        {
            run.End();
        }
    }

    [TestCase(false, TestName = "PartialAxeMaster_RepeatedlyRestoresFromSameJson")]
    [TestCase(true, TestName = "FullAxeMaster_RepeatedlyRestoresFromSameJson")]
    public void RankedCheckpoint(bool full)
    {
        using var boot = Boot();
        ContentId[] ranks = full
            ? boot.Resolve<ContentCatalog>().Path(AxeMaster).Skills.SelectMany(s =>
                Enumerable.Range(1, s.Ranks.TierCount).Select(rank => s.Ranks.Tier(rank).Single())).ToArray()
            : Ids("skill.axe-master.long-arc", "skill.axe-master.long-arc-2", "skill.axe-master.hurl");
        var slots = full
            ? new[] { default, Hurl, default, Pounce, Whirl, Storm }
            : new[] { default, default, default, Hurl, default, Pounce };
        var checkpoint = Snapshot(Beastmaster, full ? 30 : 13, 3, BaseSkills.Concat(ranks).ToArray(), slots,
            xp: full ? 0f : 20f);
        _disk.SaveRun(checkpoint).GetAwaiter().GetResult();
        var actives = full ? new[] { Pounce, Hurl, Whirl, Storm } : new[] { Pounce, Hurl };
        var cooldowns = full ? new[] { 8f, 8f, 9f, 30f } : new[] { 8f, 10f };

        for (int attempt = 0; attempt < 3; attempt++)
        {
            RunSnapshot loaded = ReadRun();
            Assert.That(loaded.Version, Is.EqualTo(8));
            Assert.That(loaded.Random, Is.EqualTo(Streams));
            using var scope = ResumeScope(boot, loaded);
            var random = scope.Resolve<IRandom>();
            Assert.That(random.Capture(), Is.EqualTo(Streams));
            var run = scope.Resolve<RunSession>();
            var world = scope.Resolve<WorldSnapshot>();
            int enemy = 0;
            int choices = 0;
            var hub = scope.Resolve<DomainEventHub>();
            using var spawned = hub.Subscribe<EnemySpawned>(e => enemy = e.Id);
            using var chosen = hub.Subscribe<PathChosen>(_ => choices++);
            var plan = new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.frog"), Vector3.UnitZ * 4f) });
            Start(run, loaded, plan);
            try
            {
                var state = run.State;
                Assert.That(state.PathId, Is.EqualTo(AxeMaster));
                Assert.That(state.IsPathChoiceOpen, Is.False);
                Assert.That(choices, Is.Zero);
                Assert.That(state.TakenNodeCount, Is.EqualTo(full ? 26 : 9));
                Assert.That(state.TakenNodeIds, Is.EqualTo(BaseSkills.Concat(ranks)));
                Assert.That(state.ManualSkillIds, Is.EqualTo(slots));
                Assert.That(state.ManualSlotAt(5), Is.EqualTo(full ? Storm : Pounce));
                Assert.That(state.ManualSlotAt(2), Is.EqualTo(default(ContentId)));
                Assert.That(state.OwnedActiveCount, Is.EqualTo(actives.Length));
                Assert.That(Enumerable.Range(0, actives.Length).Select(state.SkillIdAt), Is.EqualTo(actives));
                Assert.That(Enumerable.Range(0, actives.Length).Select(state.SkillCooldownSeconds), Is.EqualTo(cooldowns));
                Assert.That(Enumerable.Range(0, actives.Length).All(state.IsSkillReady), Is.True);
                Assert.That((state.Level, state.Xp, state.SkillPoints), Is.EqualTo((full ? 30 : 13, full ? 0f : 20f, 3)));
                Assert.That(state.PlayerHp, Is.EqualTo(73.5f));
                Assert.That(state.PlayerShield, Is.Zero);
                Assert.That(state.Time, Is.EqualTo(120f));
                Assert.That(state.StatusCount, Is.Zero);
                Assert.That(state.InFlightAxes.IsEmpty, Is.True);
                Assert.That(state.AxesInHand, Is.EqualTo(2));
                Assert.That(state.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
                Assert.That(state.WhirlingAxes.IsActive, Is.False);
                Assert.That(state.AxeStorm.Active, Is.False);
                Assert.That(state.IsNodeAvailable(ranks[0]), Is.False);
                Assert.Throws<InvalidOperationException>(() => run.TakeNode(ranks[0]));

                // One live pair exposes doubled Long Arc range or Swift Hands flight speed.
                world.Dt = StageFlow.ArrivalTime;
                run.Tick(world);
                Assert.That(enemy, Is.Positive);
                world.AddEnemy() = new EnemySense { Id = enemy, Position = Vector3.UnitZ * 4f, HasLineOfSight = true };
                world.Dt = 0.025f;
                for (int tick = 0; tick < 40 && state.InFlightAxes.IsEmpty; tick++)
                    run.Tick(world);
                Assert.That(state.InFlightAxes.Length, Is.EqualTo(2));
                Assert.That(state.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(full ? 10f : 9f).Within(0.001f));
                Vector3 from = state.InFlightAxes[0].Position;
                world.Dt = 0.1f;
                run.Tick(world);
                Assert.That(Vector3.Distance(from, state.InFlightAxes[0].Position), Is.EqualTo(1.68f).Within(0.001f));
                Assert.That(state.SkillPoints, Is.EqualTo(3));
                if (full)
                {
                    run.CastSkill(5);
                    Assert.That(state.AxeStorm.Active, Is.True);
                }
                else
                {
                    run.CastSkill(3);
                    Assert.That(state.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
                }
            }
            finally
            {
                run.End();
            }
        }
    }

    [Test]
    public void ChoiceWithoutRanksReopensAtEligibleLevel()
    {
        using var boot = Boot();
        var initial = Snapshot(Beastmaster, 11, 10);
        using (var scope = ResumeScope(boot, initial))
        {
            var run = scope.Resolve<RunSession>();
            Start(run, initial);
            try
            {
                run.ChoosePath(AxeMaster);
                Assert.That(run.State.PathId, Is.EqualTo(AxeMaster));
                using var captured = scope.Resolve<DomainEventHub>().Subscribe<RunSnapshotTaken>(e =>
                    _disk.SaveRun(e.Snapshot).GetAwaiter().GetResult());
                scope.Resolve<RunRecorder>().Take(run.State, 2);
            }
            finally
            {
                run.End();
            }
        }

        var saved = ReadRun();
        using var resumed = ResumeScope(boot, saved);
        var replay = resumed.Resolve<RunSession>();
        Start(replay, saved);
        try
        {
            Assert.That(replay.State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(replay.State.IsPathChoiceOpen, Is.True);
            Assert.That(replay.State.TakenNodeCount, Is.Zero);
            replay.ChoosePath(new ContentId("path.packleader"));
            Assert.That(replay.State.PathId.Value, Is.EqualTo("path.packleader"));
            Assert.That(replay.SkillPoints, Is.EqualTo(10));
        }
        finally
        {
            replay.End();
        }
    }

    private RunSnapshot ReadRun()
    {
        var saved = _disk.LoadRun().GetAwaiter().GetResult();
        Assert.That(saved.HasValue, Is.True, "The local adapter must accept the checkpoint.");
        return saved.Value;
    }

    internal static ContentId[] Ids(params string[] ids) => ids.Select(id => new ContentId(id)).ToArray();

    internal static string TemporaryDirectory()
    {
        string prefix = Environment.GetEnvironmentVariable("AMH_NAME_PREFIX") ?? "soulvail";
        return Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), prefix + "-compat-" + Guid.NewGuid().ToString("N"))).FullName;
    }

    internal static RunSnapshot Snapshot(ContentId hero, int level, int points,
        ContentId[] learned = null, ContentId[] slots = null, int stage = 1, float xp = 0f) =>
        new(RunSnapshot.CurrentVersion, Jungle, hero, 7, stage, Streams, 73.5f, 0f, 120f,
            DateTimeOffset.UnixEpoch, level, xp, points, learned ?? Array.Empty<ContentId>(),
            slots ?? new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());

    internal static IScopedObjectResolver ResumeScope(IObjectResolver boot, RunSnapshot snapshot)
    {
        var pending = new PendingRun();
        pending.Resume(snapshot);
        return boot.CreateScope(builder =>
        {
            RunInstaller.Install(builder);
            builder.RegisterInstance(pending);
        });
    }

    internal static void Start(RunSession run, RunSnapshot snapshot, SpawnPlan plan = null) =>
        run.Start(new RunConfig(snapshot.ModeId, snapshot.CharacterId, snapshot.Seed, snapshot.StageIndex,
            plan ?? SpawnPlan.Empty, snapshot));
}
