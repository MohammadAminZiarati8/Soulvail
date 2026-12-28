using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode.Support;

internal sealed class AxeMasterCampaignDriver
{
    internal static readonly ContentId Beastmaster = new("character.beastmaster");
    internal static readonly ContentId Jungle = new("mode.jungle");
    internal static readonly ContentId Sunscar = new("mode.sunscar");
    internal static readonly ContentId AxeMaster = new("path.axe-master");
    internal static readonly ContentId Pounce = new("skill.beastmaster.pounce");
    internal static readonly ContentId Hurl = new("skill.axe-master.hurl");
    internal static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    internal static readonly ContentId Storm = new("skill.axe-master.axe-storm");

    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private IObjectResolver _boot;
    private LifetimeScope _scope;
    private ContentId _hero;

    internal ProfileStore Profile => _boot.Resolve<ProfileStore>();
    internal SavedRun Saved => _boot.Resolve<SavedRun>();
    internal ISaveStore Disk => _boot.Resolve<ISaveStore>();
    internal ContentCatalog Catalog => _boot.Resolve<ContentCatalog>();
    internal RunSession Run { get; private set; }
    internal void AttachToRun(RunSession run) => Run = run;
    internal RunState State => Run.State;
    internal DomainEventHub Hub => Resolve<DomainEventHub>();
    internal PlayerCombat Combat => Read<RunState, PlayerCombat>(State, "Combat", property: true);
    internal EnemySystem Enemies => Read<RunState, EnemySystem>(State, "Enemies", property: true);
    internal string Context => $"Scene {SceneManager.GetActiveScene().name}, stage {Run?.State?.StageIndex}";

    internal IEnumerator Boot(ContentId place) => Boot(place, Beastmaster);

    internal IEnumerator Boot(ContentId place, ContentId hero)
    {
        // A preceding lifetime test may have deliberately disposed the persistent root.
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        yield return Until(() => LifetimeScope.Find<BootScope>()?.Container != null, "find BootScope");
        _boot = LifetimeScope.Find<BootScope>().Container;
        Assert.That(Disk, Is.TypeOf<LocalJsonSaveStore>());

        // BootFlow only reads disk on process startup. Replace both live mirrors before loading
        // Boot again so every case starts from its own sheltered profile, even in one Play session.
        Assert.That(System.IO.Directory.Exists(System.IO.Path.Combine(Application.persistentDataPath,
            SaveShelter.FolderName)), Is.True, "SaveShelter must have parked the owner's saves.");
        Disk.ClearRun().GetAwaiter().GetResult();
        Saved.Clear();
        _boot.Resolve<PendingRun>().Clear();
        var eligible = PlayerProfile.Default.WithUnlocked(new[] { hero });
        if (place == Sunscar)
            eligible = eligible.WithFinished(Jungle);
        Profile.Adopt(eligible);
        Profile.Update(current => current);
        Assert.That(Disk.LoadProfile().GetAwaiter().GetResult().Value.UnlockedCharacterIds, Does.Contain(hero));

        var bootLoad = SceneManager.LoadSceneAsync(SceneLoader.Boot);
        yield return Until(() => bootLoad.isDone, "reload Boot from the previous case");
        yield return WaitForMenu();

        SelectHero(hero, returnToPlay: false);
        SelectPlace(place);
        Assert.That(Profile.Current.Shards, Is.Zero);
        AssertContinueAbsent();
    }

    internal void SelectHero(ContentId hero, bool returnToPlay = true)
    {
        _hero = hero;
        var menu = InScene<MenuPresenter>();
        TapTab(Tab.Heroes);
        var heroes = Read<MenuPresenter, HeroesTabPresenter>(menu, "_heroesTab");
        var strip = Read<HeroesTabPresenter, HeroStripView>(heroes, "_strip");
        Click(strip.Tiles.Single(tile => tile.Id == hero).Button, $"inspect {hero}");
        Assert.That(heroes.Inspected, Is.EqualTo(hero));
        Click<HeroDetailCard>(Read<HeroesTabPresenter, HeroDetailCard>(heroes, "_detailCard"),
            "_cta", $"select {hero}");
        Assert.That(menu.SelectedCharacter, Is.EqualTo(hero));
        if (returnToPlay && InScene<TabBar>().Current != Tab.Play)
            TapTab(Tab.Play);
    }

    internal void SelectPlace(ContentId place)
    {
        var menu = InScene<MenuPresenter>();
        TapTab(Tab.Places);
        var places = Read<MenuPresenter, PlaceList>(menu, "_places");
        Click(places.Cards.Single(card => card.Id == place).Button, $"select {place}");
        Assert.That(menu.SelectedMode, Is.EqualTo(place));
        if (InScene<TabBar>().Current != Tab.Play)
            TapTab(Tab.Play);
    }

    internal IEnumerator Play()
    {
        Click(InScene<MenuPresenter>(), "_descend", "start a fresh campaign");
        Assert.That(_boot.Resolve<PendingRun>().Snapshot.HasValue, Is.False);
        yield return WaitForRun(1);
    }

    internal IEnumerator TestStart(int stage)
    {
        var panel = InScene<TestStartPanel>();
        Assert.That(panel.IsShown, Is.True, $"Test start panel is hidden. {Context}");

        // These are the handlers wired by OnGUI. The production selection sync, stage clamp
        // and Begin guards run as they do for a player using the IMGUI panel.
        Assert.That(Invoke(panel, "SyncSelection"), Is.True);
        int delta = stage - Read<TestStartPanel, int>(panel, "_stage");
        while (Math.Abs(delta) >= 5)
        {
            int step = Math.Sign(delta) * 5;
            Invoke(panel, "StepStage", step);
            delta -= step;
        }
        for (int i = 0; i < Math.Abs(delta); ++i)
            Invoke(panel, "StepStage", Math.Sign(delta));
        Assert.That(Read<TestStartPanel, int>(panel, "_stage"), Is.EqualTo(stage));
        Invoke(panel, "Begin");
        yield return WaitForRun(stage);
    }

    internal IEnumerator StartSeeded(int stage, int seed)
    {
        var menu = InScene<MenuPresenter>();
        var random = new SeededRandom(seed).Capture();
        var snapshot = new TestStart(Catalog).At(menu.SelectedMode, menu.SelectedCharacter, seed, random, stage);
        Saved.Set(snapshot);
        _boot.Resolve<PendingRun>().Resume(snapshot);
        var load = _boot.Resolve<SceneLoader>().LoadAsync(SceneLoader.Run);
        yield return Until(() => load.IsCompleted, "load seeded campaign");
        load.GetAwaiter().GetResult();
        yield return WaitForRun(stage);
        Assert.That(State.Seed, Is.EqualTo(seed));
    }

    internal IEnumerator QuitAndContinue(int stage, Action beforeContinue = null)
    {
        var previousScope = _scope;
        var previousRun = Run;
        var previousHub = Hub;
        OpenPause();
        Click<PausePresenter>(InScene<PausePresenter>(), "_quit", "quit to Play");
        yield return WaitForMenu();
        Assert.That(previousScope == null, Is.True, "Quit left the previous RunScope alive.");
        Assert.That(previousRun.IsRunning, Is.False);
        Assert.Throws<ObjectDisposedException>(() => previousHub.Subscribe<AxeHit>(_ => { }));

        var menu = InScene<MenuPresenter>();
        Assert.That(InScene<TabBar>().Current, Is.EqualTo(Tab.Play));
        var label = Read<MenuPresenter, Component>(menu, "_continueLabel");
        var text = _boot.Resolve<ILocalizer>();
        string expected = text.Format(new LocKey("ui.menu.destination"), text.Get(Catalog.Mode(Saved.Value.ModeId).NameKey), stage);
        Assert.That(label.GetType().GetProperty("text").GetValue(label), Is.EqualTo(expected));
        beforeContinue?.Invoke();
        Click<MenuPresenter>(menu, "_continue", $"Continue at stage {stage}");
        yield return WaitForRun(stage);
        Assert.That(Run, Is.Not.SameAs(previousRun));
        Assert.That(Hub, Is.Not.SameAs(previousHub));
    }

    internal IEnumerator Home()
    {
        var previousScope = _scope;
        var results = InScene<RunEndPresenter>();
        Assert.That(results.IsShown, Is.True);
        Click<RunEndPresenter>(results, "_return", "return Home from results");
        yield return WaitForMenu();
        Assert.That(previousScope == null, Is.True);
        Assert.That(InScene<TabBar>().Current, Is.EqualTo(Tab.Play));
        AssertContinueAbsent();
    }

    internal void AssertContinueAbsent()
    {
        Assert.That(Read<MenuPresenter, Button>(InScene<MenuPresenter>(), "_continue").gameObject.activeInHierarchy,
            Is.False, $"An attempt is still offered on Play. {Context}");
        Assert.That(Saved.IsPresent, Is.False);
        Assert.That(Disk.LoadRun().GetAwaiter().GetResult().Status, Is.EqualTo(SaveStatus.Missing));
    }

    internal void OpenTree()
    {
        OpenPause();
        Click<PausePresenter>(InScene<PausePresenter>(), "_viewTree", "open View Tree");
        Assert.That(InScene<TreeViewPresenter>().IsOpen, Is.True);
        Assert.That(Time.timeScale, Is.Zero);
    }

    internal void ChooseAxeMaster()
    {
        var cards = Read<TreeViewPresenter, PathCardsView>(InScene<TreeViewPresenter>(), "_pathCards");
        Assert.That(cards.gameObject.activeInHierarchy, Is.True);
        Assert.That(State.PathCandidates[1], Is.EqualTo(AxeMaster));
        int points = State.SkillPoints;
        Click(cards.Card(1), "preview Axe Master");
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(cards.ChooseEnabled, Is.True);
        Click<PathCardsView>(cards, "_choose", "confirm Axe Master");
        Assert.That(State.PathId, Is.EqualTo(AxeMaster));
        Assert.That(State.SkillPoints, Is.EqualTo(points));
        Assert.That(State.IsPathChoiceOpen, Is.False);
        Assert.That(cards.gameObject.activeInHierarchy, Is.False);
    }

    internal void Learn(SkillBranchSpec branch, int count, Action afterPurchase = null)
    {
        var tree = InScene<TreeViewPresenter>();
        var card = Read<TreeViewPresenter, TreeDetailCard>(tree, "_card");
        var row = TreeRow(branch.Tier(1)[0]);
        Click<TreeNodeButton>(row, "_button", $"inspect {row.Node}");
        for (int rank = 1; rank <= count; rank++)
        {
            ContentId id = branch.Tier(rank)[0];
            int points = State.SkillPoints;
            Click<TreeDetailCard>(card, "_learn", $"buy {id}");
            Assert.That(State.TakenNodeIds, Does.Contain(id));
            Assert.That(State.SkillPoints, Is.EqualTo(points - 1));
            Assert.That(row.FilledPips, Is.EqualTo(rank), id.ToString());
            Assert.That(tree.IsOpen, Is.True);
            afterPurchase?.Invoke();
        }
    }

    internal TreeNodeButton TreeRow(ContentId firstRank) =>
        InScene<TreeViewPresenter>().GetComponentsInChildren<TreeNodeButton>()
            .Single(row => row.IsShown && row.Node == firstRank);

    internal void CloseTree() =>
        Click<TreeViewPresenter>(InScene<TreeViewPresenter>(), "_close", "close tree to Pause");

    internal void OpenSkills()
    {
        Assert.That(InScene<PausePresenter>().IsOpen, Is.True);
        Click<PausePresenter>(InScene<PausePresenter>(), "_skills", "open Skills from Pause");
        Assert.That(InScene<SkillsPresenter>().IsOpen, Is.True);
    }

    internal SkillRow[] SkillRows() => InScene<SkillsPresenter>().GetComponentsInChildren<SkillRow>()
        .Where(row => row.IsShown).ToArray();

    internal Toggle SkillToggle(ContentId id) =>
        Read<SkillRow, Toggle>(SkillRows().Single(row => row.SkillId == id), "_autoManual");

    internal void CloseSkills() =>
        Click<SkillsPresenter>(InScene<SkillsPresenter>(), "_close", "close Skills to Pause");

    internal void OpenPause()
    {
        var pause = InScene<PausePresenter>();
        Click<PausePresenter>(pause, "_icon", "open Pause");
        Assert.That(pause.IsOpen, Is.True);
    }

    internal void Resume() =>
        Click<PausePresenter>(InScene<PausePresenter>(), "_resume", "resume combat");

    internal SkillArcButton ArcButton(ContentId id) =>
        InScene<SkillArc>().Actives.Single(button => button.Id == id);

    internal void ArcPress(ContentId id, bool hold)
    {
        var button = ArcButton(id);
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        button.OnPointerDown(pointer);
        if (hold)
            button.StepHold(Time.unscaledTime + SkillArcInput.LongPressSeconds + 0.01f);
        button.OnPointerUp(pointer);
    }

    internal void MoveToGate()
    {
        var arena = Resolve<ArenaPool>().Active;
        Assert.That(arena.HasGate, Is.True, $"Arena has no north gate. {Context}");
        Resolve<PlayerView>().Teleport(arena.GatePosition);
    }

    internal void MoveNear(EnemyAgent target)
    {
        var arena = Resolve<ArenaPool>().Active;
        var position = new Vector3(target.Position.X, target.Position.Y, target.Position.Z);
        Vector3 inward = Vector3.ProjectOnPlane(arena.PlayerStart - position, Vector3.up).normalized;
        Resolve<PlayerView>().Teleport(position + inward * 2f);
    }

    internal IEnumerator ShortenEncounter(Func<bool> done)
    {
        // Deliver damage to the real spawned enemies. Their defenses, deaths, summon cleanup,
        // XP, stage director and save writer still run through production.
        yield return Until(() =>
        {
            if (done())
                return true;
            Assert.That(Run.IsRunning, Is.True, $"Run ended while clearing the encounter. {Context}");
            DamageLivingEnemies();
            return false;
        }, "resolve remaining encounter damage", 25f);
    }

    internal T Resolve<T>() => _scope.Container.Resolve<T>();

    internal IEnumerator Until(Func<bool> condition, string action, float seconds = 12f)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), $"Timed out trying to {action}. {Context}");
            yield return null;
        }
    }

    internal T InScene<T>() where T : Component
    {
        T[] matches = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        Assert.That(matches, Has.Length.EqualTo(1), $"Expected one {typeof(T).Name}. {Context}");
        return matches[0];
    }

    internal T Read<TComponent, T>(TComponent component, string member, bool property = false)
    {
        object value = property
            ? typeof(TComponent).GetProperty(member, Instance)?.GetValue(component)
            : typeof(TComponent).GetField(member, Instance)?.GetValue(component);
        Assert.That(value, Is.InstanceOf<T>(), $"Missing {typeof(TComponent).Name}.{member}. {Context}");
        return (T)value;
    }

    private void DamageLivingEnemies()
    {
        foreach (var enemy in Enemies.Registry.Alive.ToArray())
            Enemies.ApplyDamage(enemy.Id, enemy.Health.MaxHp.Value * 2f, State.Time, Combat);
    }

    private IEnumerator WaitForMenu()
    {
        yield return Until(() => SceneManager.GetActiveScene().name == SceneLoader.Menu, "load Menu");
        yield return null;
    }

    private IEnumerator WaitForRun(int stage)
    {
        yield return Until(() =>
        {
            if (SceneManager.GetActiveScene().name != SceneLoader.Run)
                return false;
            _scope = LifetimeScope.Find<RunScope>();
            if (_scope?.Container == null)
                return false;
            Run = Resolve<RunSession>();
            return Run.IsRunning;
        }, $"start Run at stage {stage}");
        Assert.That(State.StageIndex, Is.EqualTo(stage), Context);
        Assert.That(State.CharacterId, Is.EqualTo(_hero), Context);
    }

    private void TapTab(Tab tab) =>
        Click(Read<TabBar, Button[]>(InScene<TabBar>(), "_tabs")[(int)tab], $"open {tab} tab");

    private void Click<T>(T component, string field, string action) =>
        Click(Read<T, Button>(component, field), action);

    internal void Click(Button button, string action)
    {
        Assert.That(button != null && button.isActiveAndEnabled && button.IsInteractable(), Is.True,
            $"Cannot {action}. {Context}");
        button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
    }

    private object Invoke(TestStartPanel panel, string method, params object[] arguments)
    {
        var handler = typeof(TestStartPanel).GetMethod(method, Instance);
        Assert.That(handler, Is.Not.Null, $"Test start handler {method} is missing. {Context}");
        return handler.Invoke(panel, arguments);
    }
}
