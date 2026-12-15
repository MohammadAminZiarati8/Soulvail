using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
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

    private static bool MenuReady() =>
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
