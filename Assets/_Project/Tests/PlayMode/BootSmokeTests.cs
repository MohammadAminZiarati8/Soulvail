using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.PlayMode;

/// <summary>Exercises the real scenes and the controls wired by the current Menu.</summary>
[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BootSmokeTests
{
    private const float TimeoutSeconds = 5f;
    private const string DontDestroyOnLoadScene = "DontDestroyOnLoad";
    private float _timeScale;

    [SetUp]
    public void RememberTimeScale() => _timeScale = Time.timeScale;

    [UnityTearDown]
    public IEnumerator CleanUp() => RestoreMenu(_timeScale);

    [UnityTest]
    public IEnumerator FreshInstallBindsOneLineageAndRetainsItAcrossSettingsAndRestart()
    {
        yield return LoadBoot(PlayerProfile.Default);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "first launch");
        var profile = Root().Resolve<ProfileStore>();
        Assert.That(profile.IsReady, Is.True);
        Guid lineage = profile.Persisted.Value.Arena.Lineage;
        Assert.That(lineage, Is.Not.EqualTo(Guid.Empty));
        Assert.That(profile.ArenaUnlocked, Is.False);
        Assert.That(File.Exists(SavePath(true)), Is.True);
        Assert.That(File.Exists(SavePath(false)), Is.False);
        Assert.That(Field<Button>(Menu(), "_continue").gameObject.activeSelf, Is.False);
        Root().Resolve<HapticsSettings>().Enabled = false;
        Assert.That(profile.Persisted.Value.HapticsEnabled, Is.False);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "reopen settings");
        Assert.That(Root().Resolve<HapticsSettings>().Enabled, Is.False);
        Assert.That(Root().Resolve<ProfileStore>().Current.Arena.Lineage, Is.EqualTo(lineage));
    }

    [UnityTest]
    public IEnumerator JungleKillIsDurableBeforeQuitAndAfterStageSixDefeat()
    {
        RequireShelter();
        // Even a newer, unreadable Arena save must survive Campaign writes, retirement and reboot.
        string arenaPath = Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName);
        byte[] future = System.Text.Encoding.UTF8.GetBytes("{\"version\":99,\"modeId\":\"mode.arena\"}");
        using (var arena = File.Open(arenaPath, FileMode.CreateNew))
            arena.Write(future, 0, future.Length);
        try
        {
            yield return JungleKillAndRestart();
            Assert.That(File.ReadAllBytes(arenaPath), Is.EqualTo(future));
        }
        finally
        {
            File.Delete(arenaPath);
        }
    }

    private static IEnumerator JungleKillAndRestart()
    {
        var game = new AxeMasterCampaignDriver();
        var jungle = ArenaAccess.Jungle;
        yield return game.Boot(jungle);
        var hero = AxeMasterCampaignDriver.Beastmaster;
        var met = new ContentId("enemy.pitcher");
        game.Profile.Update(p => p.WithHaptics(false).WithSeenFirstActiveHint(true).WithShards(87)
            .WithMetArchetypes(new[] { met }).WithBestStage(jungle, 5));
        Guid lineage = game.Profile.Current.Arena.Lineage;
        yield return game.Play();
        int seed = game.State.Seed;
        float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 0.1f;
            for (int stage = 1; stage <= 4; stage++)
            {
                yield return game.ShortenEncounter(() => game.Saved.Value.StageIndex == stage + 1);
                Assert.That(game.Profile.Current.Arena.Unlocked, Is.False);
                game.MoveToGate();
                yield return game.Until(() => game.State.StageIndex == stage + 1, $"enter stage {stage + 1}");
            }
            yield return game.Until(() => game.Enemies.Registry.AliveCount > 0, "spawn Old Croaker");
            Assert.That(game.Enemies.Registry.Alive[0].Spec.Id.Value, Is.EqualTo("enemy.croaker"));
            Assert.That(game.Disk.LoadProfile().Result.Value.Arena.Unlocked, Is.False);
            bool atKill = false;
            using (game.Hub.Subscribe<EnemyDied>(death =>
            {
                if (death.SpecId.Value == "enemy.croaker")
                    atKill = game.State.StageIndex == 5 && game.Profile.ArenaUnlocked &&
                        game.Disk.LoadProfile().Result.Value.Arena.Unlocked;
            }))
                yield return game.ShortenEncounter(() => game.Saved.Value.StageIndex == 6);
            Assert.That(atKill, Is.True, "Unlock must be on disk during the actual kill notification.");
            Assert.That(game.State.StageIndex, Is.EqualTo(5));
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }

        yield return game.QuitAndContinue(6, () =>
        {
            Assert.That(game.Disk.LoadProfile().Result.Value.Arena.Unlocked, Is.True);
            Assert.That(game.Disk.LoadRun().Result.Value.Version, Is.EqualTo(8));
        });
        Assert.That(game.State.Seed, Is.EqualTo(seed));
        yield return game.Until(() => game.Enemies.Registry.AliveCount > 0, "enter stage six combat");
        game.Combat.ApplyDamage(game.State.PlayerMaxHp * 2f, game.State.Time);
        yield return game.Until(() => !game.Run.IsRunning && game.InScene<RunEndPresenter>().IsShown, "defeat");
        yield return game.Home();
        Assert.That(game.Disk.LoadRun().Result.Status, Is.EqualTo(SaveStatus.Missing));
        var after = game.Profile.Persisted.Value;
        Assert.That(after.Shards, Is.GreaterThan(87));
        Assert.That(after.BestStage(jungle), Is.EqualTo(6));
        byte[] bytes = File.ReadAllBytes(SavePath(true));
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "reboot after stage six loss");
        var profiles = Root().Resolve<ProfileStore>();
        Assert.That(profiles.ArenaUnlocked, Is.True);
        Assert.That(profiles.Current.Arena.Lineage, Is.EqualTo(lineage));
        Assert.That(profiles.Current.HapticsEnabled, Is.False);
        Assert.That(profiles.Current.SeenFirstActiveHint, Is.True);
        Assert.That(profiles.Current.UnlockedCharacterIds, Does.Contain(hero));
        Assert.That(profiles.Current.MetArchetypeIds, Does.Contain(met));
        Assert.That(profiles.Current.SelectedCharacterId, Is.EqualTo(hero));
        Assert.That(profiles.Current.Shards, Is.EqualTo(after.Shards));
        Assert.That(Root().Resolve<SavedRun>().IsPresent, Is.False);
        Assert.That(File.ReadAllBytes(SavePath(true)), Is.EqualTo(bytes));
        Debug.Log($"AR04 Jungle seed {seed}, profile v{after.Version}, Shards 87 to {after.Shards}, best 6, Arena unlocked.");
    }

    [UnityTest]
    public IEnumerator TestStartAndContinueCannotEarnArena()
    {
        RequireShelter();
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(ArenaAccess.Jungle);
        yield return game.TestStart(5);
        Assert.That(game.Disk.LoadProfile().Result.Value.Arena.TestStartSeed, Is.EqualTo(game.State.Seed));
        yield return game.QuitAndContinue(5);
        yield return game.ShortenEncounter(() => game.Saved.Value.StageIndex == 6);
        Assert.That(game.Profile.Current.Arena.Unlocked, Is.False);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "reopen dev checkpoint");
        Assert.That(Root().Resolve<SavedRun>().Value.StageIndex, Is.EqualTo(6));
        Assert.That(Root().Resolve<ProfileStore>().ArenaUnlocked, Is.False);
    }

    [UnityTest]
    public IEnumerator UpgradeWithJungleCheckpointKeepsCampaignBytes()
    {
        yield return LoadBoot(PlayerProfile.Default);
        var jungle = ArenaAccess.Jungle;
        var hero = new ContentId("character.ranger");
        var disk = new LocalJsonSaveStore(Application.persistentDataPath);
        var save = new RunSnapshot(8, jungle, hero, 40506, 6, new SeededRandom(40506).Capture(),
            63f, 0f, 120f, DateTimeOffset.UtcNow, 5, 0f, 4, Array.Empty<ContentId>(),
            new ContentId[SkillRunner.MaxManualSlots], default, Array.Empty<ContentId>(),
            Array.Empty<ContentId>(), Array.Empty<ContentId>());
        disk.SaveRun(save).GetAwaiter().GetResult();
        var bytes = File.ReadAllBytes(SavePath(false));
        File.WriteAllText(SavePath(true),
            @"{""version"":5,""shards"":1234,""hapticsEnabled"":false,""seenFirstActiveHint"":true,
               ""locale"":""en"",""selectedCharacterId"":""character.ranger"",""selectedModeId"":""mode.jungle"",
               ""unlockedCharacterIds"":[""character.beastmaster""],""metArchetypeIds"":[""enemy.frog""],
               ""bestStageModeIds"":[""mode.jungle""],""bestStages"":[5],""finishedModeIds"":[]}");
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "migrate v5 with validated Jungle checkpoint");
        var migrated = disk.LoadProfile().Result.Value;
        Assert.That(migrated.Version, Is.EqualTo(6));
        Assert.That(migrated.Arena.Unlocked, Is.True);
        Assert.That(migrated.Arena.Lineage, Is.Not.EqualTo(Guid.Empty));
        Assert.That(migrated.BestStage(jungle), Is.EqualTo(5));
        Assert.That(migrated.Shards, Is.EqualTo(1234));
        Assert.That(migrated.Locale, Is.EqualTo("en"));
        Assert.That(migrated.UnlockedCharacterIds, Does.Contain(AxeMasterCampaignDriver.Beastmaster));
        Assert.That(File.ReadAllBytes(SavePath(false)), Is.EqualTo(bytes));
        Tap(Field<Button>(Menu(), "_continue"));
        yield return WaitFor(RunReady, "continue after profile upgrade");
        var state = LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>().State;
        Assert.That((state.StageIndex, state.Seed), Is.EqualTo((6, 40506)));
    }

    [UnityTest]
    public IEnumerator RecoverProfileAtBoot() => RecoverAtBoot(true);

    [UnityTest]
    public IEnumerator RecoverCheckpointAtBoot() => RecoverAtBoot(false);

    private static IEnumerator RecoverAtBoot(bool profileFailure)
    {
        yield return LoadBoot(PlayerProfile.Default);
        var ranger = new ContentId("character.ranger");
        var jungle = new ContentId("mode.jungle");
        var disk = new LocalJsonSaveStore(Application.persistentDataPath);
        var profile = PlayerProfile.Default.WithSelection(ranger, jungle).WithShards(456);
        var checkpoint = new TestStart(Root().Resolve<ContentCatalog>())
            .At(jungle, ranger, 30317, new SeededRandom(30317).Capture(), 3);
        disk.SaveProfile(profile).GetAwaiter().GetResult();
        disk.SaveRun(checkpoint).GetAwaiter().GetResult();
        string path = SavePath(profileFailure);
        byte[] valid = File.ReadAllBytes(path);
        byte[] other = File.ReadAllBytes(SavePath(!profileFailure));
        File.WriteAllText(path, profileFailure ? "{\"version\":99}" : "{");
        byte[] broken = File.ReadAllBytes(path);

        ExpectFailure();
        yield return RestartRoot();
        yield return WaitFor(() => RetryButton() != null, "recovery feedback");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneLoader.Boot));
        Assert.That(Menu(), Is.Null);
        Assert.That(Root().Resolve<ProfileStore>().IsReady, Is.False);
        Assert.That(Root().Resolve<PendingRun>().IsSet, Is.False);
        Assert.That(Root().Resolve<SavedRun>().IsPresent, Is.False);
        Assert.That(EventSystem.current, Is.Not.Null);
        string label = profileFailure ? "Profile" : "Checkpoint";
        BondG5Tests.CapturePanel(RetryButton(), "AR03-" + label, null, false);
        ExpectFailure();
        Tap(RetryButton());
        yield return null;
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(broken));
        Assert.That(File.ReadAllBytes(SavePath(!profileFailure)), Is.EqualTo(other));
        Assert.That(Menu(), Is.Null);

        File.WriteAllBytes(path, valid);
        Tap(RetryButton());
        yield return WaitFor(MenuReady, "retry to Menu");
        Assert.That(RetryButton(), Is.Null);
        Assert.That(Root().Resolve<ProfileStore>().Current.Shards, Is.EqualTo(456));
        Assert.That(Root().Resolve<SavedRun>().Value.StageIndex, Is.EqualTo(3));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(valid));
        Assert.That(File.ReadAllBytes(SavePath(!profileFailure)), Is.EqualTo(other));
        var resume = Field<Button>(Menu(), "_continue");
        yield return null;
        BondG5Tests.CapturePanel(resume, "AR03-" + label + "-Menu", null, true, () =>
        {
            var preview = Field<CharacterPreview>(Menu(), "_preview");
            var image = Field<RawImage>(Menu(), "_classPreview");
            Vector2 size = image.rectTransform.rect.size * image.canvas.scaleFactor;
            preview.Resize(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y));
            image.texture = preview.Texture;
            Field<Camera>(preview, "_camera").Render();
        });
        Tap(resume);
        yield return WaitFor(RunReady, "resume recovered checkpoint");
        Assert.That(Object.FindAnyObjectByType<RunScope>().Container.Resolve<RunSession>().State.StageIndex,
            Is.EqualTo(3));

        void ExpectFailure() => LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
            profileFailure ? "Could not load the player profile" : "Could not load the run in progress"));
    }

    [UnityTest]
    public IEnumerator ProfileRetryButtonPersistsExactlyOnceAfterSharingViolation()
    {
        yield return LoadBoot(PlayerProfile.Default);
        var profiles = Root().Resolve<ProfileStore>();
        profiles.Update(current => current.WithShards(42));
        using (File.Open(SavePath(true), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save the player profile"));
            profiles.Update(current => current.WithShards(current.Shards + 10));
            yield return WaitFor(() => RetryButton() != null, "pending save notice");
            Assert.That(profiles.Persisted.Value.Shards, Is.EqualTo(42));
            Assert.That(profiles.Current.Shards, Is.EqualTo(52));
            BondG5Tests.CapturePanel(RetryButton(), "AR03-Pending", null, true);
        }

        Tap(RetryButton());
        yield return null;
        Assert.That(RetryButton(), Is.Null);
        Assert.That(profiles.IsDirty, Is.False);
        Assert.That(new LocalJsonSaveStore(Application.persistentDataPath).LoadProfile().Result.Value.Shards,
            Is.EqualTo(52));
    }

    private static Button RetryButton() =>
        GameObject.Find("Save feedback/Notice/Retry save")?.GetComponent<Button>();

    private static string SavePath(bool profile) => Path.Combine(Application.persistentDataPath,
        profile ? LocalJsonSaveStore.ProfileFileName : LocalJsonSaveStore.RunFileName);

    internal static IEnumerator RestartRoot(ContentCatalog catalog = null)
    {
        RequireShelter();
        var previous = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.CreateScene("AR03 restart"));
        yield return SceneManager.UnloadSceneAsync(previous);
        Object.Destroy(LifetimeScope.Find<BootScope>().gameObject);
        yield return null;
        using (LifetimeScope.Enqueue(builder =>
        {
            if (catalog == null)
                return;
            int slot = Enumerable.Range(0, builder.Count).First(i =>
                builder[i].Build().ImplementationType == typeof(ContentCatalog));
            builder[slot] = new ContainerBuilder().RegisterInstance(catalog);
        }))
            VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        yield return SceneManager.LoadSceneAsync(SceneLoader.Boot);
    }

    [UnityTest]
    public IEnumerator Boot_ReachesMenu_WithinFiveSeconds()
    {
        yield return LoadBoot(PlayerProfile.Default);

        Assert.That(Field<TabBar>(Menu(), "_tabs").Current, Is.EqualTo(Tab.Play));
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator RootScope_SurvivesSceneLoad()
    {
        yield return LoadBoot(PlayerProfile.Default);

        LifetimeScope root = LifetimeScope.Find<BootScope>();
        Assert.That(root != null, Is.True,
            "No BootScope survived Boot to Menu. Check VContainerSettings in Preloaded Assets.");
        Assert.That(root.gameObject.scene.name, Is.EqualTo(DontDestroyOnLoadScene),
            "The root scope must survive every single-scene load.");
    }

    [UnityTest]
    public IEnumerator Play_StartsOneRunWithTheChosenHero_AndUnloadsCleanly()
    {
        var ranger = new ContentId("character.ranger");
        var chosen = new ContentId("character.oathbound");
        var jungle = new ContentId("mode.jungle");
        yield return LoadBoot(PlayerProfile.Default.WithSelection(ranger, jungle));

        MenuPresenter menu = Menu();
        PendingRun pending = Root().Resolve<PendingRun>();
        var info = Field<Button>(menu, "_classCard");
        Tap(info);
        Button select = InspectHero(menu, chosen);
        Tap(select);

        Assert.That(Field<HeroesTabPresenter>(menu, "_heroesTab").gameObject.activeSelf, Is.False);
        Assert.That(Field<TabBar>(menu, "_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(pending.IsSet, Is.False, "Selecting a hero started a run.");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneLoader.Menu));
        Assert.That(menu.SelectedCharacter, Is.EqualTo(chosen));
        Assert.That(menu.SelectedMode, Is.EqualTo(jungle));

        var play = Field<Button>(menu, "_descend");
        int runLoads = 0;
        SceneManager.sceneLoaded += CountRun;
        try
        {
            Tap(play);
            Assert.That(pending.IsSet, Is.True, "Play recorded no pending run.");
            Assert.That(pending.CharacterId, Is.EqualTo(chosen));
            Assert.That(pending.ModeId, Is.EqualTo(jungle));
            Assert.That(pending.Snapshot.HasValue, Is.False, "Play resumed an old run.");
            Assert.That(play.IsInteractable(), Is.False, "Play stayed tappable during the transition.");

            // Deliver the second pointer click through uGUI, which respects interactability.
            play.OnPointerClick(new PointerEventData(EventSystem.current));
            yield return WaitFor(RunReady, "the running RunScope");

            RunScope scope = Object.FindAnyObjectByType<RunScope>();
            RunState state = scope.Container.Resolve<RunSession>().State;
            Assert.That(state.CharacterId, Is.EqualTo(chosen));
            Assert.That(state.ModeId, Is.EqualTo(jungle));
            Assert.That(pending.IsSet, Is.False, "Run startup did not consume its request.");

            // Queue Menu after the clicks so a duplicate scene load would be counted as well.
            yield return LoadMenuAndDisposeRun();
            Assert.That(runLoads, Is.EqualTo(1));
            Assert.That(scope == null && scope.Container == null, Is.True, "The RunScope leaked.");
        }
        finally
        {
            SceneManager.sceneLoaded -= CountRun;
        }

        void CountRun(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneLoader.Run)
            {
                runLoads++;
            }
        }
    }

    [UnityTest]
    public IEnumerator Dervish_BuriedKingClearUnlocksSelectionAfterHome()
    {
        var hero = new ContentId("character.dervish");
        var place = AxeMasterCampaignDriver.Sunscar;
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(place);
        Assert.That(game.Profile.Current.UnlockedCharacterIds, Has.No.Member(hero));
        Assert.That(game.Profile.Current.FinishedModeIds, Has.No.Member(place));
        Tap(Field<Button>(Menu(), "_classCard"));
        Assert.That(InspectHero(Menu(), hero).interactable, Is.False);
        yield return InspectBladedancer(game, "Locked");
        Tap(Field<Button[]>(game.InScene<TabBar>(), "_tabs")[(int)Tab.Play]);

        yield return game.TestStart(30);
        var boss = game.Catalog.Boss(new ContentId("boss.buried_king")).EnemySpecId;
        yield return game.Until(() => game.Enemies.Registry.Alive.ToArray().Any(e => e.Spec.Id == boss),
            "spawn the Buried King");
        var writer = game.Resolve<ShardWriter>();
        int wins = 0;
        using var finished = game.Hub.Subscribe<ModeFinished>(evt =>
        {
            if (evt.ModeId == place && evt.FinalStage == 30)
                wins++;
        });
        yield return game.ShortenEncounter(() => !game.Run.IsRunning);
        yield return game.Until(() => game.InScene<RunEndPresenter>().IsShown, "show Sunscar victory");
        Assert.That(wins, Is.EqualTo(1));
        Assert.That(writer.NewlyUnlockedCharacterIds.Count(id => id == hero), Is.EqualTo(1));
        Assert.That(Field<Component>(game.InScene<RunEndPresenter>(), "_newHero").gameObject.activeInHierarchy, Is.True);
        yield return game.Home();
        var saved = game.Disk.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(saved.UnlockedCharacterIds.Count(id => id == hero), Is.EqualTo(1));
        Assert.That(saved.FinishedModeIds, Does.Contain(place));
        Assert.That(Menu().SelectedCharacter, Is.EqualTo(AxeMasterCampaignDriver.Beastmaster));

        yield return game.TestStart(30);
        bool replayCleared = false;
        using var replay = game.Hub.Subscribe<ModeFinished>(evt => replayCleared = evt.ModeId == place);
        yield return game.ShortenEncounter(() => !game.Run.IsRunning);
        yield return game.Until(() => game.InScene<RunEndPresenter>().IsShown, "show Sunscar replay victory");
        Assert.That(replayCleared, Is.True);
        Assert.That(game.Profile.Current.UnlockedCharacterIds.Count(id => id == hero), Is.EqualTo(1));
        Assert.That(game.Resolve<ShardWriter>().NewlyUnlockedCharacterIds, Has.No.Member(hero));
        Assert.That(Field<Component>(game.InScene<RunEndPresenter>(), "_newHero").gameObject.activeSelf, Is.False);
        yield return game.Home();
        Tap(Field<Button>(Menu(), "_classCard"));
        var select = InspectHero(Menu(), hero);
        yield return InspectBladedancer(game, "Owned");
        Tap(select);
        Assert.That(Menu().SelectedCharacter, Is.EqualTo(hero));
        Assert.That(Menu().SelectedMode, Is.EqualTo(place));
    }

    [UnityTest]
    public IEnumerator Dervish_OwnedLevelOneMovingDanceAndGlide([Values("mode.jungle", "mode.sunscar")] string mode) =>
        MovingDanceAndGlide(mode, resume: false);

    [UnityTest]
    public IEnumerator Dervish_ContinueLevelOneMovingDanceAndGlide([Values("mode.jungle", "mode.sunscar")] string mode) =>
        MovingDanceAndGlide(mode, resume: true);

    private IEnumerator MovingDanceAndGlide(string mode, bool resume)
    {
        var game = new AxeMasterCampaignDriver();
        var place = new ContentId(mode);
        yield return game.Boot(place, new ContentId("character.dervish"));
        yield return game.Play();
        if (resume)
        {
            yield return game.QuitAndContinue(1, () =>
            {
                var disk = game.Disk.LoadRun().GetAwaiter().GetResult().Value;
                Assert.That(disk.CharacterId, Is.EqualTo(new ContentId("character.dervish")));
                Assert.That(disk.StageIndex, Is.EqualTo(1));
                Assert.That(disk.TakenNodeIds, Is.Empty);
            });
        }
        Assert.That(game.Combat.Weapon.FireRate.Value, Is.EqualTo(1.4f));
        RunState state = game.State;
        Assert.That(state.ModeId, Is.EqualTo(place));
        Assert.That(state.Level, Is.EqualTo(1));
        Assert.That(state.TreeNodeCount, Is.EqualTo(9));
        Assert.That(state.TakenNodeCount, Is.Zero);
        Assert.That(state.OwnedActiveCount, Is.Zero);
        Assert.That(state.SkillPoints, Is.Zero);
        Assert.That(state.PathCandidates, Is.EqualTo(new[] { new ContentId("path.bladedancer") }));
        var player = game.Resolve<PlayerView>();
        Transform body = player.transform.Find("Dervish");
        Assert.That(body, Is.Not.Null);
        Assert.That(body.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("WarFan.")), Is.EqualTo(2));
        Assert.That(player.GetComponentInChildren<PlayerAnimatorView>(), Is.Null);
        Assert.That(player.GetComponentInChildren<RangerAnimatorView>(), Is.Null);
        Assert.That(player.GetComponentInChildren<BeastmasterAnimatorView>(), Is.Null);
        Assert.That(Object.FindObjectsByType<PetView>(FindObjectsSortMode.None), Is.Empty);
        var glow = game.InScene<FocusGlowView>();
        Assert.That(Field<MeshFilter>(glow, "_glow").gameObject.activeInHierarchy, Is.False);
        var pool = game.InScene<CrescentWaveViews>();
        MeshFilter[] waves = Field<MeshFilter[]>(pool, "_pool");
        Assert.That(waves.Length, Is.EqualTo(CrescentWaveSystem.CapacityFor(state.Character.Weapon)));

        yield return null;
        var hud = game.Resolve<HudPresenter>();
        var stick = hud.GetComponentInChildren<FloatingStick>();
        var movement = hud.GetComponentInChildren<OnScreenButton>();
        var drag = new PointerEventData(EventSystem.current) { pointerId = 9 };
        var tap = new PointerEventData(EventSystem.current) { pointerId = 10 };
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position);
        float radius = StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        drag.position = centre;
        stick.OnPointerDown(drag);
        centre = Field<Vector2>(stick, "_originPx");
        // Restore HP only after a real hit so XP cannot advance the run out of level one.
        var enemies = game.Enemies.Registry;
        int contacts = 0;
        using var hit = game.Hub.Subscribe<CrescentHit>(evt =>
        {
            if (enemies.TryGet(evt.EnemyId, out var enemy))
                enemy.Health.Heal(evt.Damage.ToHp);
            if (evt.FirstHit && evt.Source == CrescentSource.Basic)
                contacts++;
        });
        var shots = new List<CrescentWave>();
        var speeds = new List<float>();
        using var released = game.Hub.Subscribe<CrescentReleased>(evt =>
        {
            shots.Add(evt.Wave);
            speeds.Add(state.PlayerVelocity.Length());
        });
        float capture = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 30f;
            Steer(Vector2.up);
            yield return game.Until(() => game.Enemies.Registry.AliveCount > 0, "spawn stage one");
            var leg = body.GetComponentsInChildren<Transform>().Single(t => t.name == "lowerleg.l");
            var pose = leg.localRotation;
            yield return game.Until(() => Quaternion.Angle(pose, leg.localRotation) > 5f, "sample Running_A");
            Steer(Vector2.right);
            yield return game.Until(() => shots.Count >= 3, "release the moving combo");
            Assert.That(shots.Take(3).Select(w => w.Stroke), Is.EqualTo(new[]
                { CrescentStroke.Right, CrescentStroke.Left, CrescentStroke.Twin }));
            Assert.That(shots.Take(3).Select(w => w.Range), Is.All.EqualTo(12f));
            Assert.That(shots.Take(3).Select(w => w.Speed), Is.All.EqualTo(12f));
            Assert.That(speeds.Take(3), Is.All.GreaterThan(0f));
            yield return null;
            Assert.That(waves.Any(w => w.gameObject.activeSelf && w.sharedMesh.name == "Twin Slash"
                && Mathf.Approximately(w.sharedMesh.bounds.size.x * w.transform.localScale.x, 2 * shots[2].HalfWidth)), Is.True);
            yield return null;
            yield return null;
            BondG5Tests.Capture(game.InScene<SkillArc>(), mode + "-twin", state);

            Steer(Vector2.up);
            movement.OnPointerDown(tap);
            yield return game.Until(() => state.IsGliding, "start Wind Glide");
            movement.OnPointerUp(tap);
            Vector3 start = player.Position;
            yield return game.Until(() => player.Position.z > start.z + 0.3f, "glide forward");
            Steer(Vector2.left);
            yield return game.Until(() => player.Position.x < start.x - 0.3f || !state.IsGliding, "turn mid-glide");
            Assert.That(player.Position.x, Is.LessThan(start.x - 0.3f), $"Glide from {start} to {player.Position}");
            Assert.That(state.IsGliding, Is.True);
            yield return game.Until(() => !state.IsGliding, "land");
            Assert.That(state.MovementSkillCooldownFraction, Is.GreaterThan(0f));
            // Follow the group after the turn. Running a fixed loop can leave a
            // wide wave pinned against cover even when the centre sight line is clear.
            float landed = state.Time;
            yield return game.Until(() =>
            {
                if (state.TranceRemaining > 0)
                    return true;

                Assert.That(game.Run.IsRunning && state.Time - landed < 20f, Is.True,
                    $"Flow {state.FlowPoints}, {shots.Count} shots, player {player.Position}, enemies {enemies.AliveCount}");
                Vector2 nearest = Vector2.positiveInfinity;
                foreach (var target in enemies.Alive)
                {
                    var delta = target.Position - state.PlayerPosition;
                    var offset = new Vector2(delta.X, delta.Z);
                    if (offset.sqrMagnitude < nearest.sqrMagnitude)
                        nearest = offset;
                }
                if (enemies.AliveCount > 0)
                {
                    Vector2 toward = nearest.normalized;
                    Steer(nearest.magnitude > 3f ? toward : Vector2.Perpendicular(toward));
                }
                return false;
            }, "fill Flow", 30f);
            Assert.That(contacts, Is.EqualTo(state.FlowThreshold));
            Assert.That(state.TranceRemaining, Is.EqualTo(3));
            yield return game.Until(() => shots.Any(w => w.Source == CrescentSource.Trance), "release a Trance Twin");
            Assert.That(shots.Last().Stroke, Is.EqualTo(CrescentStroke.Twin));
            Assert.That(speeds.Last(), Is.GreaterThan(0f));
            Assert.That(state.TranceRemaining, Is.EqualTo(2));
            yield return null;
            Assert.That(state.Level, Is.EqualTo(1));
            Assert.That(state.AxesInHand, Is.Zero);
            Assert.That(state.InFlightAxes.Length, Is.Zero);
            BondG5Tests.Capture(game.InScene<SkillArc>(), mode + "-trance", state);
        }
        finally
        {
            movement.OnPointerUp(tap);
            stick.OnPointerUp(drag);
            Time.captureDeltaTime = capture;
        }

        void Steer(Vector2 direction)
        {
            drag.position = centre + direction * radius;
            stick.OnDrag(drag);
        }
    }

    private static IEnumerator InspectBladedancer(AxeMasterCampaignDriver game, string state)
    {
        var menu = Menu();
        var selected = menu.SelectedCharacter;
        var heroes = Field<HeroesTabPresenter>(menu, "_heroesTab");
        var sheet = heroes.GetComponentInChildren<HeroSheetView>();
        var preview = sheet.Scroll.content.Find("PreviewPath").GetComponent<Button>();
        var clone = Field<CharacterPreview>(heroes, "_preview");
        var dress = clone.Body.GetComponentInChildren<PathLookView>(true);
        Assert.That(dress.Look, Is.Null);
        yield return null;
        yield return null;
        Capture("Base");
        InspectBearings("DA10");
        Tap(preview);
        yield return null;
        yield return null;
        Assert.That(dress.Look, Is.Not.Null);
        Assert.That(sheet.Rows.Count(r => r.Kind == HeroSheetView.RowKind.Entry), Is.EqualTo(20));
        Capture("Preview");
        InspectBearings("B02");
        sheet.Scroll.verticalNormalizedPosition = 0f;
        yield return null;
        Capture("Last");
        sheet.Scroll.verticalNormalizedPosition = 1f;
        Tap(preview);
        Assert.That(dress.Look, Is.Null);
        Assert.That(menu.SelectedCharacter, Is.EqualTo(selected));
        Assert.That(game.Profile.Current.SelectedCharacterId, Is.EqualTo(selected));

        void InspectBearings(string look)
        {
            var body = clone.Body.transform;
            Assert.That(body.localScale, Is.EqualTo(Vector3.one * 0.66f));
            var fans = body.GetComponentsInChildren<MeshRenderer>();
            Assert.That(fans.Select(f => f.name), Is.EquivalentTo(new[] { "WarFan.l", "WarFan.r" }));
            var rotation = body.localRotation;
            for (int i = 0; i < 24; i++)
            {
                foreach (var fan in fans)
                {
                    Assert.That(fan.enabled, Is.True);
                    Assert.That(fan.transform.parent.name, Is.EqualTo("handslot" + fan.name.Substring(6)));
                }
                if (state == "Owned")
                    Capture($"{look}-{i:D2}");
                clone.Rotate(15f);
            }
            Assert.That(Quaternion.Angle(rotation, body.localRotation), Is.LessThan(0.01f));
        }

        void Capture(string page)
        {
            string directory = Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
            if (string.IsNullOrEmpty(directory))
                return;
            Directory.CreateDirectory(directory);
            var camera = Camera.main;
            var canvas = heroes.GetComponentInParent<Canvas>().rootCanvas;
            var previous = (canvas.renderMode, canvas.worldCamera, canvas.planeDistance, camera.targetTexture, RenderTexture.active);
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1;
                Canvas.ForceUpdateCanvases();
                var stage = Field<RawImage>(heroes, "_stagePreview");
                Vector2 size = stage.rectTransform.rect.size * canvas.scaleFactor;
                clone.Resize(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y));
                stage.texture = clone.Texture;
                Field<Camera>(clone, "_camera").Render();
                sheet.Layout(1f);
                sheet.Scroll.verticalNormalizedPosition = page == "Last" ? 0f : 1f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                File.WriteAllBytes(Path.Combine(directory, $"B06b-Heroes-{state}-{page}.jpg"), image.EncodeToJPG(96));
            }
            finally
            {
                (canvas.renderMode, canvas.worldCamera, canvas.planeDistance, camera.targetTexture, RenderTexture.active) = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }

    internal static Button InspectHero(MenuPresenter menu, ContentId hero)
    {
        var heroes = Field<HeroesTabPresenter>(menu, "_heroesTab");
        Assert.That(heroes.gameObject.activeInHierarchy, Is.True, "The Heroes tab did not open.");
        var strip = Field<HeroStripView>(heroes, "_strip");
        Tap(strip.Tiles.Single(tile => tile.Id == hero).Button);
        Assert.That(heroes.Inspected, Is.EqualTo(hero));
        return Field<Button>(Field<HeroDetailCard>(heroes, "_detailCard"), "_cta");
    }

    internal static void Tap(Button button)
    {
        Assert.That(button != null && button.IsActive() && button.IsInteractable(), Is.True,
            "The expected control cannot receive a tap.");
        button.OnPointerClick(new PointerEventData(EventSystem.current));
    }

    internal static T Field<T>(object owner, string name)
    {
        FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{owner.GetType().Name} has no field {name}.");
        return (T)field.GetValue(owner);
    }

    internal static IObjectResolver Root() => LifetimeScope.Find<BootScope>().Container;

    internal static MenuPresenter Menu() => Object.FindAnyObjectByType<MenuPresenter>();

    internal static bool RunReady() =>
        SceneManager.GetActiveScene().name == SceneLoader.Run &&
        Object.FindAnyObjectByType<RunScope>()?.Container?.Resolve<RunSession>().IsRunning == true;

    internal static IEnumerator LoadBoot(PlayerProfile profile)
    {
        RequireShelter();
        Time.timeScale = 1f;
        // The lifetime fixtures dispose Boot as well as Run before returning.
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        AsyncOperation load = SceneManager.LoadSceneAsync(SceneLoader.Boot);
        yield return WaitFor(() => load.isDone && MenuReady(), "Boot to hand off to Menu");

        // BootFlow reads disk once, while the tests share the root and a Play session.
        // Adopt only the starting profile. The real Menu callbacks must make each selection.
        ResetSaves(profile);
        Menu().Draw();
    }

    internal static IEnumerator RestoreMenu(float timeScale)
    {
        try
        {
            RequireShelter();
            yield return LoadMenuAndDisposeRun();
            ResetSaves(PlayerProfile.Default);
            Menu().Draw();
        }
        finally
        {
            Time.timeScale = timeScale;
        }
    }

    internal static IEnumerator WaitFor(Func<bool> ready, string condition)
    {
        float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
        while (!ready())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), $"Timed out waiting for {condition}.");
            yield return null;
        }
    }

    private static IEnumerator LoadMenuAndDisposeRun()
    {
        RunScope scope = Object.FindAnyObjectByType<RunScope>();
        SaveWriter writer = scope?.Container?.Resolve<SaveWriter>();
        AsyncOperation load = SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(() => load.isDone && MenuReady()
            && !SceneManager.GetSceneByName(SceneLoader.Run).isLoaded
            && (ReferenceEquals(scope, null) || (scope == null && scope.Container == null))
            && (writer == null || !writer.IsWriting), "Menu readiness, Run disposal and the last checkpoint write");
    }

    internal static bool MenuReady() =>
        SceneManager.GetActiveScene().name == SceneLoader.Menu && Menu() is { } menu &&
        menu.SelectedCharacter.Value != null && menu.SelectedMode.Value != null;

    private static void RequireShelter()
    {
        foreach (string name in new[] { LocalJsonSaveStore.ProfileFileName, LocalJsonSaveStore.RunFileName })
        {
            string record = Path.Combine(Application.persistentDataPath, SaveShelter.FolderName, name);
            Assert.That(File.Exists(record) || File.Exists(record + ".absent"), Is.True,
                $"SaveShelter did not record {name}.");
        }
    }

    private static void ResetSaves(PlayerProfile profile)
    {
        IObjectResolver root = Root();
        root.Resolve<PendingRun>().Clear();
        root.Resolve<SavedRun>().Clear();
        root.Resolve<ProfileStore>().Adopt(profile);

        foreach (string name in new[] { LocalJsonSaveStore.ProfileFileName, LocalJsonSaveStore.RunFileName })
        {
            string path = Path.Combine(Application.persistentDataPath, name);
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }
}
