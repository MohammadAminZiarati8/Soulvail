using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Fakes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-11d rules 4 and 5: a finished run's end screen says the place is cleared, and says what it
/// opened. A death keeps today's title.
/// </summary>
/// <remarks>
/// The screen is the shipped prefab and the words are the shipped English table, as in
/// <c>RunEndPresenterTests</c>, for the same reason: a row pinned against a table this file wrote
/// would go green over an <c>English.asset</c> that said anything at all.
/// </remarks>
[TestFixture]
[Category("AxeMasterSettlement")]
public sealed class RunEndFinishTests
{
    private const string PrefabPath = "Assets/_Project/Prefabs/UI/RunEnd.prefab";
    private const string EnglishPath = "Assets/_Project/Data/Localisation/English.asset";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly ContentId Jungle = new ContentId("mode.jungle");
    private static readonly ContentId Descent = new ContentId("mode.descent");
    private static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId AxeMaster = new("path.axe-master");
    private static readonly ContentId Packleader = new("path.packleader");

    private DomainEventHub _hub;
    private RecordingLoader _loader;
    private GameObject _screen;
    private RunEndPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _hub = new DomainEventHub();
        _loader = new RecordingLoader();
    }

    [TearDown]
    public void TearDown()
    {
        _hub?.Dispose();

        if (_screen != null)
        {
            Object.DestroyImmediate(_screen);
        }
    }

    [Test]
    public void RunEnd_Finished_ShowsClearedTitle()
    {
        Build(Catalog(opens: false));

        Finish(Jungle);

        Assert.That(Title().text, Is.EqualTo("Jungle cleared!"));
        Assert.That(Title().color, Is.EqualTo(Palette.HudText), "the gold is the ribbon's; gold text on it cannot be read (UI-09c rule 3).");
    }

    [Test]
    public void RunEnd_Death_KeepsTitle()
    {
        Build(Catalog(opens: true));

        _hub.Publish(new ShardsAwarded(10, 12, 2, null, Jungle));

        Assert.That(Title().text, Is.EqualTo("You died"));
        Assert.That(Title().color, Is.EqualTo(Palette.HudText));
        Assert.That(Opened().gameObject.activeSelf, Is.False);
    }

    [Test]
    public void RunEnd_FinishOpensPlace_ShowsLine()
    {
        Build(Catalog(opens: true));

        Finish(Jungle);

        Assert.That(Opened().gameObject.activeSelf, Is.True);
        Assert.That(Opened().text, Is.EqualTo("New place: Descent"));
    }

    [Test]
    public void RunEnd_NothingOpened_NoLine()
    {
        Build(Catalog(opens: false));

        Finish(Jungle);

        Assert.That(Opened().gameObject.activeSelf, Is.False, "the Jungle alone opens nothing.");
    }

    [Test]
    public void BuriedKing_FirstVictoryAddsHeroAlongsidePlaceAndReplayKeepsOnlyPlace(
        [Values("", LocalisationSweepTests.PseudoLocale)] string locale)
    {
        using var boot = Boot();
        var source = boot.Resolve<ContentCatalog>();
        var hero = new ContentId("character.dervish");
        // A listed successor exercises both reward lines without publishing a new campaign.
        var catalog = new ContentCatalog(new[] { source.Character(hero) }, source.Enemies,
            new[] { source.Mode(Sunscar), Mode(Descent, Sunscar) }, bosses: source.Bosses);
        var profiles = new ProfileStore(new InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default.WithSelection(Beastmaster, Sunscar));
        using var shards = new ShardWriter(profiles, _hub, catalog);
        using var places = new PlaceWriter(profiles, _hub);
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var rows = (locale == "" ? english : pseudo).ToDictionary();
        var key = new LocKey("ui.runend.hero");
        Assert.That(pseudo.ToDictionary()[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(english.ToDictionary()[key])));
        Build(catalog, shards, new TableLocalizer(new[] { english, pseudo }, locale));
        var canvas = _presenter.GetComponentInParent<Canvas>().rootCanvas;
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(640f, 320f);
        _presenter.UsePixelsPerDp(1f);
        TMP_Text notice = Get("_newHero");
        _hub.Publish(new ShardsAwarded(2, 30, 5, null, Sunscar));
        Assert.That(notice.gameObject.activeSelf, Is.False);
        _hub.Publish(new ShardsAwarded(7, 31, 6, null, Sunscar));
        Assert.That(notice.gameObject.activeSelf, Is.False);
        _hub.Publish(new ModeFinished(Sunscar, 30));
        Assert.That(notice.gameObject.activeSelf, Is.True);
        Assert.That(notice.text, Is.EqualTo(string.Format(rows[key], rows[catalog.Character(hero).NameKey])));
        Assert.That(Opened().gameObject.activeSelf, Is.True);
        Assert.That(Opened().text, Is.EqualTo(string.Format(rows[new LocKey("ui.runend.opened")], rows[catalog.Mode(Descent).NameKey])));
        Assert.That(notice.rectTransform.anchoredPosition.y, Is.GreaterThan(Opened().rectTransform.anchoredPosition.y));
        Assert.That(Get("_shards").text, Is.EqualTo("7"));
        Canvas.ForceUpdateCanvases();
        foreach (TMP_Text text in new[] { Title(), notice, Opened(), Get("_shards"), Get("_returnLabel") })
        {
            text.ForceMeshUpdate();
            Assert.That(text.isTextTruncated, Is.False, text.text);
        }
        Assert.That(profiles.Current.SelectedCharacterId, Is.EqualTo(Beastmaster));

        _hub.Publish(new ShardsAwarded(7, 31, 6, null, Sunscar));
        _hub.Publish(new ModeFinished(Sunscar, 30));
        Assert.That(notice.gameObject.activeSelf, Is.False);
        Assert.That(Opened().gameObject.activeSelf, Is.True);
        Assert.That(profiles.Current.UnlockedCharacterIds.Count(id => id == hero), Is.EqualTo(1));
        Assert.That(profiles.Current.Shards, Is.EqualTo(16));
    }

    [Test]
    public void BuriedKing_ExistingCompletionNeverAnnouncesAnotherUnlock()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var profiles = new ProfileStore(new InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default.WithFinished(Sunscar));
        using var shards = new ShardWriter(profiles, _hub, catalog);
        Build(catalog, shards);
        _hub.Publish(new ShardsAwarded(7, 31, 6, null, Sunscar));
        _hub.Publish(new ModeFinished(Sunscar, 30));
        Assert.That(Get("_newHero").gameObject.activeSelf, Is.False);
    }

    [Test]
    public void RunEnd_Death_DrawsTheDefeatPair()
    {
        Build(Catalog(opens: true));

        Finish(Jungle);
        _hub.Publish(new ShardsAwarded(10, 12, 2, null, Jungle));

        Assert.That(Picture("_emblem").sprite.name, Is.EqualTo("RunEnd_EmblemDefeat"), "a death after a finish is dressed as a death.");
        Assert.That(Picture("_ribbon").sprite.name, Is.EqualTo("RunEnd_RibbonDefeat"));
        Assert.That(Title().color, Is.EqualTo(Palette.HudText));
    }

    [Test]
    public void RunEnd_Finish_SwapsInTheVictoryPair()
    {
        Build(Catalog(opens: false));

        _hub.Publish(new ShardsAwarded(10, 30, 6, null, Jungle));

        Assert.That(Picture("_emblem").sprite.name, Is.EqualTo("RunEnd_EmblemDefeat"));

        _hub.Publish(new ModeFinished(Jungle, 30));

        Assert.That(Picture("_emblem").sprite.name, Is.EqualTo("RunEnd_EmblemVictory"));
        Assert.That(Picture("_ribbon").sprite.name, Is.EqualTo("RunEnd_RibbonVictory"));
        Assert.That(Title().text, Is.EqualTo("Jungle cleared!"), "on the same call that rewrites the title.");
        Assert.That(Title().color, Is.EqualTo(Palette.HudText), "gold text on a gold ribbon cannot be read.");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Apex_SettlesOnceThenHomeStartsANewBuild(bool victory)
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var store = new InMemorySaveStore();
        var saved = new SavedRun();
        var profiles = new ProfileStore(store);
        profiles.Adopt(PlayerProfile.Default.WithShards(catalog.Character(Beastmaster).Unlock.ShardPrice + 17));
        profiles.Unlock(Beastmaster, catalog);
        profiles.Pick(Beastmaster, Jungle);
        Assert.That(profiles.Current.Shards, Is.EqualTo(17));
        Build(catalog);
        using var checkpoints = new SaveWriter(store, _hub, saved);
        using var shards = new ShardWriter(profiles, _hub, catalog);
        using var places = new PlaceWriter(profiles, _hub);
        int payouts = 0, wins = 0;
        _hub.Subscribe<ShardsAwarded>(_ => payouts++);
        _hub.Subscribe<ModeFinished>(_ => wins++);

        FightApex(catalog, victory);

        int depth = victory ? 31 : 30;
        ModeSpec jungle = catalog.Mode(Jungle);
        int reward = ShardPayout.For(depth, jungle);
        Assert.That(payouts, Is.EqualTo(1));
        Assert.That(wins, Is.EqualTo(victory ? 1 : 0));
        Assert.That(store.RunWriteCount, Is.EqualTo(1), "Only the opening checkpoint.");
        Assert.That(store.ClearCount, Is.EqualTo(1));
        Assert.That(store.LoadRun().Result.Status, Is.EqualTo(SaveStatus.Missing));
        Assert.That(saved.IsPresent, Is.False);
        Assert.That(Title().text, Is.EqualTo(victory ? "Jungle cleared!" : "You died"));
        Assert.That(Get("_depth").text, Is.EqualTo(depth.ToString()));
        Assert.That(Get("_bosses").text, Is.EqualTo(ShardPayout.BossesKilled(depth, jungle).ToString()));
        Assert.That(Get("_shards").text, Is.EqualTo(reward.ToString()));
        Assert.That(Opened().gameObject.activeSelf, Is.EqualTo(victory));
        if (victory)
            Assert.That(Opened().text, Is.EqualTo("New place: The Sunscar"));

        Button home = _screen.GetComponentsInChildren<Button>(true).Single();
        Assert.That(Get("_returnLabel").text, Is.EqualTo("Home"));
        home.onClick.Invoke();
        home.onClick.Invoke();
        Assert.That(_loader.Calls, Is.EqualTo(1));
        Assert.That(_loader.Scene, Is.EqualTo(SceneLoader.Menu));
        PlayerProfile profile = store.LoadProfile().Result.Value;
        Assert.That(profile.Shards, Is.EqualTo(17 + reward));
        Assert.That(profile.BestStage(Jungle), Is.EqualTo(depth));
        Assert.That(PlaceUnlocks.IsUnlocked(Sunscar, profile, catalog), Is.EqualTo(victory));
        Assert.That(profile.UnlockedCharacterIds.Count(id => id == Beastmaster), Is.EqualTo(1));

        PendingRun play = OpenHome(boot, saved, profiles, resume: false);
        Assert.That(play.Snapshot, Is.Null);
        AssertFreshPlay(catalog, play, store, saved);
    }

    [Test]
    public void Quit_HomeStillOffersTheCheckpointWithoutAPayout()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var store = new InMemorySaveStore();
        var saved = new SavedRun();
        var profiles = new ProfileStore(store);
        profiles.Adopt(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster }).WithSelection(Beastmaster, Jungle));
        using var shards = new ShardWriter(profiles, _hub, catalog);
        using var places = new PlaceWriter(profiles, _hub);
        using (var checkpoints = new SaveWriter(store, _hub, saved))
        {
            var run = StartRun(catalog, _hub, Load<CharacterDefinition>("Data/Characters/Beastmaster.asset"), 11);
            run.ChoosePath(AxeMaster);
            run.TakeNode(new ContentId("skill.axe-master.long-arc"));
            run.End();
        }

        Assert.That(store.ProfileWriteCount, Is.Zero);
        Assert.That(store.ClearCount, Is.Zero);
        PendingRun pending = OpenHome(boot, saved, profiles, resume: true);
        Assert.That(pending.Snapshot, Is.EqualTo(store.LoadRun().Result.Value));
        Assert.That(pending.Snapshot.Value.TakenNodeIds, Is.Empty, "Quit preserves the last checkpoint.");
    }

    [Test]
    public void ApexDeed_UnlocksBeastmasterOnlyAfterVictory()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var profiles = new ProfileStore(new InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default);
        using var shards = new ShardWriter(profiles, _hub, catalog);
        _hub.Publish(new ShardsAwarded(10, 30, 5, null, Jungle));
        Assert.That(ClassUnlocks.IsUnlocked(Beastmaster, profiles.Current, catalog), Is.False);
        _hub.Publish(new ShardsAwarded(10, 31, 6, null, Jungle));
        Assert.That(ClassUnlocks.IsUnlocked(Beastmaster, profiles.Current, catalog), Is.True);
    }

    private void FightApex(ContentCatalog catalog, bool evade)
    {
        var random = new SeededRandom(12);
        var intents = new RecordingIntents();
        var run = new RunSession(catalog, random, _hub, intents,
            new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub), 64, 28, 64);
        var start = new TestStart(catalog).At(Jungle, Beastmaster, random.Seed, random.Capture(), 30);
        var world = new WorldSnapshot(64) { SpawnPoints = new[] { Point.UnitZ * 12f }, Dt = StageFlow.ArrivalTime };
        _hub.Subscribe<EnemySpawned>(e => world.AddEnemy() = new EnemySense
        { Id = e.Id, Position = e.Position, HasLineOfSight = true });
        _hub.Subscribe<PetSpawned>(e => world.AddPet() = new EnemySense
        { Id = e.Id, Position = e.Position, HasLineOfSight = true });
        run.Start(new RunConfig(Jungle, Beastmaster, random.Seed, 30, SpawnPlan.Empty, start));
        Assert.That(catalog.TryGetTreeFor(Beastmaster, out var tree), Is.True);
        foreach (var branch in tree.Branches)
            for (int tier = 1; tier <= branch.TierCount; tier++)
                run.TakeNode(branch.Tier(tier).Single());
        run.ChoosePath(AxeMaster);
        foreach (var rank in Load<PathDefinition>("Data/Paths/AxeMaster.asset").Skills.SelectMany(s => s.Ranks))
            run.TakeNode(new ContentId(rank.Id));
        Assert.That(run.State.TakenNodeCount, Is.EqualTo(29));

        // Use the same sidestep as the moving Apex balance trial. Standing still loses.
        bool heavy = false, storm = false;
        _hub.Subscribe<AxeThrown>(axe => heavy |= axe.IsHeavy);
        _hub.Subscribe<AxeStormChanged>(effect => storm |= effect.Active);
        _hub.Subscribe<RunEnded>(_ => Assert.That(run.IsRunning, Is.True));
        run.Tick(world);
        world.Dt = 0.02f;
        run.Tick(world);
        float stop = 0f;
        Point dodge = default;
        _hub.Subscribe<EnemyTelegraph>(tell =>
        {
            if (!evade || tell.Id != world.Enemies[0].Id)
                return;
            Point away = world.PlayerPosition - world.Enemies[0].Position;
            dodge = away.LengthSquared() < 1e-5f ? Point.UnitX : Point.Normalize(new Point(away.Z, 0f, -away.X));
            stop = run.State.Time + 1f;
        });
        for (int i = 0; i < 6000 && run.IsRunning; i++)
        {
            if (run.State.Time >= stop)
                dodge = default;
            world.MoveInput = new System.Numerics.Vector2(dodge.X, dodge.Z);
            world.PlayerVelocity = dodge * catalog.Character(Beastmaster).Movement.Speed;
            world.PlayerPosition += world.PlayerVelocity * world.Dt;
            intents.Clear();
            run.Tick(world);
            foreach (var move in intents.EnemyMoves)
                for (int j = 0; j < world.EnemyCount; j++)
                    if (move.Id == world.Enemies[j].Id)
                        world.Enemies[j].Position += move.Velocity * world.Dt;
            foreach (var move in intents.PetMoves)
                world.Pets[0].Position += move.Velocity * world.Dt;
            foreach (var leap in intents.PetLeaps)
                world.Pets[0].Position = leap.To;
            if (run.IsRunning)
                foreach (var probe in intents.LaneProbes)
                    run.ReportLaneStop(probe.EnemyId, false, probe.Reach);
        }
        Assert.That(run.IsRunning, Is.False);
        Assert.That(heavy, Is.True, "Splitter was exercised before settlement.");
        Assert.That(storm, Is.True, "Storm was exercised before settlement.");
        Assert.That(run.State.AxeStorm.Active, Is.False);
        Assert.That(run.State.InFlightAxes.IsEmpty, Is.True);
        run.End();
    }

    private PendingRun OpenHome(IObjectResolver boot, SavedRun saved, ProfileStore profiles, bool resume)
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Menu.unity", OpenSceneMode.Additive);
        try
        {
            var menu = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MenuPresenter>(true)).Single();
            var pending = new PendingRun();
            menu.Construct(pending, saved, _loader, boot.Resolve<ILocalizer>(), boot.Resolve<ContentCatalog>(),
                profiles, boot.Resolve<ClassSelectRoster>());
            typeof(MenuPresenter).GetMethod("OnEnable", Private).Invoke(menu, null);
            var fields = new SerializedObject(menu);
            var bar = new SerializedObject(fields.FindProperty("_topBar").objectReferenceValue);
            var balance = (TMP_Text)bar.FindProperty("_shards").objectReferenceValue;
            Assert.That(balance.text, Is.EqualTo(profiles.Current.Shards.ToString()));
            var continueButton = (Button)fields.FindProperty("_continue").objectReferenceValue;
            Assert.That(continueButton.gameObject.activeSelf, Is.EqualTo(resume));
            var play = (Button)fields.FindProperty("_descend").objectReferenceValue;
            (resume ? continueButton : play).onClick.Invoke();
            Assert.That(_loader.Scene, Is.EqualTo(SceneLoader.Run));
            Assert.That(pending.CharacterId, Is.EqualTo(Beastmaster));
            Assert.That(pending.ModeId, Is.EqualTo(Jungle));
            return pending;
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void AssertFreshPlay(ContentCatalog catalog, PendingRun play, InMemorySaveStore store, SavedRun saved)
    {
        using var hub = new DomainEventHub();
        using var writer = new SaveWriter(store, hub, saved);
        var random = new SeededRandom(play.Seed);
        var intents = new RecordingIntents();
        var run = new RunSession(catalog, random, hub, intents,
            new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), hub), 64, 28, 64);
        run.Start(new RunConfig(play.ModeId, play.CharacterId, play.Seed, 1, SpawnPlan.Empty, play.Snapshot));
        var state = run.State;
        Assert.That(saved.Value.StageIndex, Is.EqualTo(1));
        Assert.That(state.Level, Is.EqualTo(1));
        Assert.That(state.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(state.TakenNodeCount, Is.Zero);
        Assert.That(state.SkillPoints, Is.Zero);
        Assert.That(state.OwnedActiveCount, Is.Zero);
        Assert.That(state.StatusCount, Is.Zero);
        Assert.That(state.InFlightAxes.IsEmpty, Is.True);
        Assert.That(state.AxesInHand, Is.EqualTo(2));
        Assert.That(state.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(state.WhirlingAxes.IsActive || state.AxeStorm.Active, Is.False);

        // Script spatial facts only. Let the ordinary pair earn the levels and cross each gate.
        var world = new WorldSnapshot(64)
        {
            Dt = 0.05f,
            HasGate = true,
            GatePosition = Point.UnitZ * 18f,
            SpawnPoints = new[] { Point.UnitZ * 12f, Point.UnitX * 12f, -Point.UnitX * 12f }
        };
        hub.Subscribe<EnemySpawned>(e => world.AddEnemy() = new EnemySense
        { Id = e.Id, Position = Point.UnitZ * 4f, HasLineOfSight = true });
        // Alternate sides of the fixed target when Croaker marks a landing or lane.
        hub.Subscribe<EnemyTelegraph>(_ =>
        {
            if (state.StageIndex == 5)
                world.PlayerPosition = Point.UnitX * (world.PlayerPosition.X > 0f ? -4f : 4f);
        });
        hub.Subscribe<StageCleared>(e => world.PlayerPosition = e.GatePosition);
        hub.Subscribe<StageArrived>(_ =>
        {
            world.EnemyCount = 0;
            world.PlayerPosition = default;
        });
        int throws = 0;
        hub.Subscribe<AxeThrown>(axe =>
        {
            throws++;
            Assert.That(axe.IsHeavy, Is.False);
        });
        for (int i = 0; i < 6000 && run.IsRunning && state.Level < 11; i++)
        {
            Assert.That(state.IsPathChoiceOpen, Is.False);
            intents.Clear();
            run.Tick(world);
        }
        Assert.That(state.Level, Is.EqualTo(11), $"Stage {state.StageIndex}, HP {state.PlayerHp}");
        Assert.That(throws, Is.GreaterThan(6), "Play passed the previous build's heavy pair cadence.");
        Assert.That(state.SkillPoints, Is.EqualTo(10));
        Assert.That(state.IsPathChoiceOpen, Is.True);
        Assert.That(state.PathCandidates, Is.EqualTo(new[] { Packleader, AxeMaster, new ContentId("path.soul-bond") }));
        run.ChoosePath(Packleader);
        Assert.That(state.PathId, Is.EqualTo(Packleader));
        run.End();
    }

    private void Finish(ContentId mode)
    {
        _hub.Publish(new ShardsAwarded(10, 30, 6, null, mode));
        _hub.Publish(new ModeFinished(mode, 30));
    }

    private void Build(ContentCatalog catalog, ShardWriter shards = null, ILocalizer localizer = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        Assert.That(prefab, Is.Not.Null, $"No prefab at {PrefabPath}.");

        _screen = Object.Instantiate(prefab);
        _presenter = _screen.GetComponent<RunEndPresenter>();

        var table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);

        _presenter.Construct(_hub, _loader, localizer ?? new TableLocalizer(table), catalog, shards);
        _presenter.GetType().GetMethod("Start", Private).Invoke(_presenter, null);
    }

    private TMP_Text Title() => Get("_title");

    private TMP_Text Opened() => Get("_opened");

    private UnityEngine.UI.Image Picture(string field) =>
        (UnityEngine.UI.Image)_presenter.GetType().GetField(field, Private).GetValue(_presenter);

    private TMP_Text Get(string field) =>
        (TMP_Text)_presenter.GetType().GetField(field, Private).GetValue(_presenter);

    /// <summary>The Jungle, and, when asked, a listed place the Jungle opens.</summary>
    private static ContentCatalog Catalog(bool opens) => new ContentCatalog(
        Array.Empty<CharacterSpec>(),
        modes: opens
            ? new[] { Mode(Jungle, default), Mode(Descent, Jungle) }
            : new[] { Mode(Jungle, default) });

    private static ModeSpec Mode(ContentId id, ContentId unlockedBy) => new ModeSpec(
        id,
        new LocKey(id.Value + ".name"),
        startingStage: 1,
        isEndless: false,
        finalStage: 30,
        new ScalingSpec(
            new BudgetCurve(40f, 12f, 0.9f),
            new WaveCurve(2, 5, 2, 5),
            new ConcurrencyCurve(10, 2),
            new StatCurve(0.06f, 4f, 1, 1),
            new StatCurve(0.035f, 3f, 1, 1),
            new StatCurve(0.02f, 1.3f, 5, 0)),
        new XpCurve(20f, 12f, 1.4f),
        Array.Empty<RosterEntry>(),
        unlockedBy: unlockedBy,
        isListed: true);

    private sealed class RecordingLoader : SceneLoader
    {
        public int Calls { get; private set; }
        public string Scene { get; private set; }

        public override Task LoadAsync(string sceneName)
        {
            Calls++;
            Scene = sceneName;
            return Task.CompletedTask;
        }
    }
}
