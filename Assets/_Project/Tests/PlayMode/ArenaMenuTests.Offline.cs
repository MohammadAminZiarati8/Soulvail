using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaMenuTests
{
    private static readonly string[] Specializations =
    {
        "ranger.marksman", "ranger.skirmisher", "ranger.echo-archer",
        "packleader", "axe-master", "soul-bond", "bladedancer",
    };

    private static byte[] CampaignBytes() => File.ReadAllBytes(Live("run.json"));
    private static byte[] ArenaBytes() => File.ReadAllBytes(Live("arena.json"));

    private static void CheckScene(bool arena)
    {
        Assert.IsTrue(RunReady());
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.IsFalse(Scope.Resolve<RunPause>().IsPaused);
        Assert.AreEqual(arena, State.ArenaAttempt.HasValue);
        Assert.AreEqual(arena, State.ModeId == ArenaSnapshot.Mode);
        One<RunScope>();
        One<PlayerView>();
        One<SkillArc>();
        One<RunEndPresenter>();
        One<EventSystem>();
    }

    private static void One<T>() where T : Component =>
        Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).Length, typeof(T).Name);

    private static void CheckMenu()
    {
        Assert.IsTrue(MenuReady());
        Assert.IsTrue(Profiles.IsReady);
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<RunScope>());
        One<MenuPresenter>();
        One<EventSystem>();
    }

    private IEnumerator Campaign(bool resume)
    {
        var prior = resume ? Disk.LoadRun().Result.Value : default;
        Press(Menu(), resume ? "_continue" : "_descend");
        yield return _ui.Until(RunReady, "campaign admission");
        _ui.AttachToRun(Scope.Resolve<RunSession>());
        yield return null;
        CheckScene(false);
        if (!resume)
            yield break;
        Assert.AreEqual((prior.ModeId, prior.CharacterId, prior.Seed, prior.StageIndex, prior.Level),
            (State.ModeId, State.CharacterId, State.Seed, State.StageIndex, State.Level));
        CollectionAssert.AreEqual(prior.TakenNodeIds, State.TakenNodeIds);
    }

    private IEnumerator AdvanceStage()
    {
        int stage = State.StageIndex;
        yield return _ui.ShortenEncounter(() => Root().Resolve<SavedRun>().Value.StageIndex == stage + 1);
        Assert.AreEqual(stage + 1, Disk.LoadRun().Result.Value.StageIndex);
    }

    private IEnumerator LeaveCampaign()
    {
        _ui.OpenPause();
        Press(Pause, "_quit");
        yield return _ui.Until(MenuReady, "Campaign Home");
        yield return null;
        CheckMenu();
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator FirstJungleToRetry()
    {
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        // Load a real scene before unloading anything. The runner lives in the initial test scene.
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Boot);
        yield return WaitFor(MenuReady, "initial Boot handoff");
        foreach (string file in new[] { "profile.json", "run.json", "arena.json" })
        {
            string record = Live(Path.Combine(SaveShelter.FolderName, file));
            Assert.IsTrue(File.Exists(record) || File.Exists(record + ".absent"));
            File.Delete(Live(file));
        }
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "new player");
        yield return null;
        CheckMenu();
        Assert.AreEqual(0, Profiles.Current.Shards);
        Assert.IsFalse(Profiles.ArenaUnlocked);
        MenuShot("fresh");
        Tap(Control("OpenArena"));
        yield return null;
        MenuShot("locked");
        var action = Control("ArenaAction");
        Assert.IsFalse(action.IsInteractable());
        action.onClick.Invoke();
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.IsFalse(File.Exists(Live("arena.json")));
        _ui.SelectPlace(ArenaAccess.Jungle);
        yield return Campaign(false);
        Assert.AreEqual((ArenaAccess.Jungle, Ranger, 1), (State.ModeId, State.CharacterId, State.StageIndex));
        Time.captureDeltaTime = .1f;
        for (int stage = 1; stage <= 4; stage++)
        {
            yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "Jungle enemies");
            if (stage == 1)
                HudShot("jungle");
            yield return AdvanceStage();
            Assert.IsFalse(Disk.LoadProfile().Result.Value.Arena.Unlocked);
            var floor = Scope.Resolve<ArenaPool>().Active;
            Assert.IsTrue(floor.HasGate);
            Scope.Resolve<PlayerView>().Teleport(floor.GatePosition);
            yield return _ui.Until(() => State.StageIndex == stage + 1, "Jungle gate");
        }
        yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "first boss");
        Assert.AreEqual("enemy.croaker", _ui.Enemies.Registry.Alive[0].Spec.Id.Value);
        Assert.IsFalse(Profiles.ArenaUnlocked);
        yield return null;
        HudShot("qualifier");
        bool durable = false;
        using (Scope.Resolve<DomainEventHub>().Subscribe<EnemyDied>(death =>
        {
            if (death.SpecId.Value == "enemy.croaker")
                durable = State.StageIndex == 5 && Profiles.ArenaUnlocked && Disk.LoadProfile().Result.Value.Arena.Unlocked;
        }))
            yield return AdvanceStage();
        Assert.IsTrue(durable);
        yield return LeaveCampaign();
        yield return IntegratedLoop("jungle", Ranger, "ranger.marksman");
        yield return Campaign(true);
        yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "post-unlock stage");
        yield return LoseCampaign();
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "post-loss restart");
        Assert.IsTrue(Profiles.ArenaUnlocked);
        int wallet = Profiles.Current.Shards;
        Tap(Control("OpenArena"));
        yield return Launch();
        Assert.AreEqual(wallet, Profiles.Current.Shards);
        yield return Defeat();
        yield return ReturnHome();
    }

    private IEnumerator LoseCampaign()
    {
        var receipt = Profiles.Current.Arena.Receipt;
        _ui.Combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
        yield return _ui.Until(() => Panel.IsShown, "Campaign defeat");
        Shot(Home, "campaign-loss");
        Tap(Home);
        yield return _ui.Until(MenuReady, "Campaign results Home");
        Assert.IsFalse(File.Exists(Live("run.json")));
        Assert.AreEqual(receipt, Disk.LoadProfile().Result.Value.Arena.Receipt);
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator SunscarAndDifferentHeroes([Values("axe-master", "bladedancer")] string path)
    {
        var hero = Root().Resolve<ContentCatalog>().Path(new ContentId("path." + path)).CharacterId;
        yield return Setup(Ranger);
        Assert.IsTrue(Profiles.Update(p => p.WithFinished(ArenaAccess.Jungle)).Result);
        _ui.SelectPlace(AxeMasterCampaignDriver.Sunscar);
        yield return Campaign(false);
        Assert.AreEqual(AxeMasterCampaignDriver.Sunscar, State.ModeId);
        Time.captureDeltaTime = .1f;
        yield return AdvanceStage();
        yield return LeaveCampaign();
        yield return IntegratedLoop(path, hero, path);
    }

    private IEnumerator IntegratedLoop(string tag, ContentId hero, string key)
    {
        var campaign = CampaignBytes();
        var checkpoint = Disk.LoadRun().Result.Value;
        int wallet = Profiles.Current.Shards;
        if (Menu().SelectedCharacter != hero)
            _ui.SelectHero(hero);
        else
        {
            Press(Menu(), "_classCard");
            Assert.IsFalse(InspectHero(Menu(), hero).IsInteractable(), "already selected");
            yield return null;
            MenuShot(tag + "-selected");
            Tap(Field<Button[]>(_ui.InScene<TabBar>(), "_tabs")[(int)Tab.Play]);
        }
        Tap(Control("OpenArena"));
        yield return null;
        VerifyHit(Control("ArenaAction"));
        MenuShot(tag + "-unlocked");
        yield return Launch();
        CheckScene(true);
        Assert.AreEqual((hero, 1, 0, wallet), (State.CharacterId, State.Level, State.SkillPoints, Profiles.Current.Shards));
        yield return ExerciseInput();
        yield return _ui.Until(() => State.ArenaTotals.Damage > 0, "unassisted opening attack", 25);
        HudShot(tag + "-combat");
        for (int wave = 1; wave <= 4; wave++)
        {
            if (wave > 1)
                yield return NextWave(wave);
            yield return ClearToRest(wave);
        }
        Assert.AreEqual((11, 10, true), (State.Level, State.SkillPoints, State.IsPathChoiceOpen));
        yield return Specialize(key, false);
        yield return NextWave(5);
        yield return _ui.Until(() => State.ArenaReleased > 0, "solo boss");
        HudShot(tag + "-boss");
        _ui.OpenPause();
        yield return SaveHome();
        CheckMenu();
        CollectionAssert.AreEqual(campaign, CampaignBytes());
        var opening = Saved;
        var arena = ArenaBytes();
        if (hero != Ranger)
            _ui.SelectHero(hero == Beast ? new ContentId("character.dervish") : Beast);
        Tap(Control("OpenArena"));
        yield return null;
        MenuShot(tag + "-both");
        VerifyHit(Control("CampaignContinue"));
        VerifyHit(Control("ArenaAction"));
        TraceSlots(tag + "-both");
        Tap(Field<Button[]>(_ui.InScene<TabBar>(), "_tabs")[(int)Tab.Play]);
        yield return Campaign(true);
        Assert.AreEqual(checkpoint.Seed, State.Seed);
        yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "continued combat");
        HudShot(tag + "-continue");
        yield return AdvanceStage();
        yield return LeaveCampaign();
        CollectionAssert.AreEqual(arena, ArenaBytes());
        Assert.AreEqual(wallet, Profiles.Current.Shards);
        campaign = CampaignBytes();
        TraceSlots(tag + "-advanced");
        Tap(Control("OpenArena"));
        yield return Launch();
        CheckRestored(opening);
        yield return _ui.Until(() => State.ArenaReleased > 0, "resumed solo");
        HudShot(tag + "-resumed");
        _ui.ArcPress(State.ManualSlotAt(0), false);
        yield return null;
        yield return ClearToRest(5);
        Assert.Greater(State.Level, opening.Build.Level);
        yield return WaitFor(() => Field<Button>(Pause, "_shortcut").gameObject.activeSelf, "boss rest");
        CaptureShortcut(5);
        yield return Finish(hero == Beast);
        CheckResult(tag + "-paid", wallet);
        TraceSlots(tag + "-paid");
        yield return RetryInto(tag + "-retry");
        CheckScene(true);
        TraceSlots(tag + "-fresh");
        yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "fresh combat");
        HudShot(tag + "-again");
        yield return Defeat();
        CheckResult(tag + "-loss", wallet + 50);
        yield return ReturnHome();
        CheckMenu();
        MenuShot(tag + "-home");
        CollectionAssert.AreEqual(campaign, CampaignBytes());
    }

    private static PointerEventData HoldStick(FloatingStick stick)
    {
        var finger = new PointerEventData(EventSystem.current) { pointerId = 24, position = new Vector2(220, 100) };
        ExecuteEvents.Execute(stick.gameObject, finger, ExecuteEvents.pointerDownHandler);
        finger.position += Vector2.right * 90;
        ExecuteEvents.Execute(stick.gameObject, finger, ExecuteEvents.dragHandler);
        Assert.AreNotEqual(Vector2.zero, Field<Vector2>(stick, "_reported"));
        return finger;
    }

    [UnityTest]
    public IEnumerator BackgroundReleasesDrag([Values("OnApplicationFocus", "OnApplicationPause")] string message)
    {
        yield return Setup(Ranger);
        Tap(Control("OpenArena"));
        yield return Launch();
        var stick = _ui.InScene<FloatingStick>();
        var finger = HoldStick(stick);
        yield return null;
        bool lost = message == "OnApplicationPause";
        foreach (var root in stick.gameObject.scene.GetRootGameObjects())
            root.BroadcastMessage(message, lost, SendMessageOptions.DontRequireReceiver);
        yield return null;
        foreach (var root in stick.gameObject.scene.GetRootGameObjects())
            root.BroadcastMessage(message, !lost, SendMessageOptions.DontRequireReceiver);
        yield return null;
        stick.OnDrag(finger);
        Assert.AreEqual(Vector2.zero, Field<Vector2>(stick, "_reported"), message);
        var next = HoldStick(stick);
        stick.OnPointerUp(next);
    }

#if UNITY_EDITOR
    private static IEnumerator KeyStroke(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        Assert.IsTrue(keyboard[key].isPressed);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator BackAndDefeatAfterThreeClears()
    {
        yield return Setup(Ranger);
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .1f;
        for (int wave = 1; wave <= 3; wave++)
        {
            yield return ClearToRest(wave);
            yield return NextWave(wave + 1);
        }
        var opening = Saved;
        yield return _ui.Until(() => State.ArenaReleased > 0, "combat before Pause");
        var stick = _ui.InScene<FloatingStick>();
        HoldStick(stick);
        _ui.OpenPause();
        float frozen = State.Time;
        // Batch has no focused Game view. Borrow Unity's transient default, clone an asset.
        var original = InputSystem.settings;
        var settings = original.hideFlags == HideFlags.HideAndDontSave ? original : UnityEngine.Object.Instantiate(original);
        var background = original.backgroundBehavior;
        var editor = original.editorInputBehaviorInPlayMode;
        Keyboard keyboard = null;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            keyboard = InputSystem.AddDevice<Keyboard>();
            _ui.OpenSkills();
            yield return KeyStroke(keyboard, Key.Escape);
            Assert.IsFalse(_ui.InScene<SkillsPresenter>().IsOpen);
            Assert.IsTrue(Pause.IsOpen);
            Press(Pause, "_viewTree");
            Assert.IsTrue(_ui.InScene<TreeViewPresenter>().IsOpen);
            yield return KeyStroke(keyboard, Key.Escape);
            Assert.IsFalse(_ui.InScene<TreeViewPresenter>().IsOpen);
            Assert.IsTrue(Pause.IsOpen);
            Tap(Control("Finish"));
            yield return KeyStroke(keyboard, Key.Escape);
            Assert.IsTrue(Pause.IsOpen);
            VerifyHit(Control("Finish"));
            yield return KeyStroke(keyboard, Key.Space);
            Assert.AreEqual(frozen, State.Time);
            yield return KeyStroke(keyboard, Key.Escape);
            Assert.IsFalse(Pause.IsOpen);
            Assert.Zero(State.MovementSkillCooldownFraction);
        }
        finally
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editor;
            if (settings != original)
            {
                InputSystem.settings = original;
                UnityEngine.Object.Destroy(settings);
            }
        }

        var held = HoldStick(stick);
        stick.SendMessage("OnApplicationFocus", false);
        stick.SendMessage("OnApplicationFocus", true);
        stick.OnDrag(held);
        Assert.AreEqual(Vector2.zero, Field<Vector2>(stick, "_reported"));
        HoldStick(stick);
        _ui.OpenPause();
        yield return SaveHome();
        Tap(Control("OpenArena"));
        yield return Launch();
        CheckRestored(opening);
        Assert.AreEqual(Vector2.zero, Field<Vector2>(_ui.InScene<FloatingStick>(), "_reported"));
        yield return ExerciseInput();
        float resumed = State.Time;
        yield return _ui.Until(() => State.ArenaReleased > 0 && State.Time >= resumed + 2, "resumed combat");
        yield return Defeat();
        CheckResult("wave-four-loss", 0);
        Assert.AreEqual((4, 3, 15), (Saved.Totals.Reached, Saved.Totals.Cleared, Profiles.Current.Shards));
        yield return ReturnHome();
    }
#endif

    private IEnumerator ExerciseInput()
    {
        var stick = _ui.InScene<FloatingStick>();
        var position = State.PlayerPosition;
        var finger = HoldStick(stick);
        yield return WaitFor(() => State.PlayerPosition != position, "virtual stick movement");
        var movement = _ui.InScene<SkillButton>().gameObject;
        var second = new PointerEventData(EventSystem.current) { pointerId = 25 };
        ExecuteEvents.Execute(movement, second, ExecuteEvents.pointerDownHandler);
        yield return null;
        ExecuteEvents.Execute(movement, second, ExecuteEvents.pointerUpHandler);
        yield return WaitFor(() => State.MovementSkillCooldownFraction > 0, "movement skill");
        _ui.OpenPause();
        var frozen = (State.Time, State.MovementSkillCooldownFraction, State.PlayerPosition);
        stick.OnDrag(finger);
        Assert.AreEqual(Vector2.zero, Field<Vector2>(stick, "_reported"));
        yield return null;
        Assert.AreEqual(frozen, (State.Time, State.MovementSkillCooldownFraction, State.PlayerPosition));
        _ui.Resume();
    }

    private IEnumerator Specialize(string key, bool full)
    {
        var catalog = Root().Resolve<ContentCatalog>();
        var path = catalog.Path(new ContentId("path." + key));
        Assert.IsTrue(catalog.TryGetTreeFor(State.CharacterId, out var tree));
        _ui.OpenTree();
        int bank = State.SkillPoints;
        var panel = _ui.InScene<TreeViewPresenter>();
        var cards = Field<PathCardsView>(panel, "_pathCards");
        Tap(cards.Card(State.Character.PathIds.ToList().IndexOf(path.Id)));
        yield return null;
        Shot(panel, key + "-choice");
        Press(cards, "_choose");
        Assert.AreEqual((path.Id, bank, 0), (State.PathId, State.SkillPoints, State.TakenNodeCount));
        foreach (var skill in path.Skills)
        {
            _ui.Learn(skill.Ranks, full ? skill.Ranks.TierCount : 1);
            if (!full && Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt)
                .Any(id => path.TryLocate(id, out _, out _)))
                break;
        }
        if (full)
            foreach (var branch in tree.Branches)
                _ui.Learn(branch, branch.TierCount);
        Assert.AreEqual(bank, State.SkillPoints + State.TakenNodeCount);
        Assert.AreEqual(full, State.SkillPoints == 0);
        yield return null;
        Shot(panel, key + (full ? "-max-tree" : "-build"));
        _ui.CloseTree();
        _ui.OpenSkills();
        var manual = Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt)
            .First(id => path.TryLocate(id, out _, out _));
        var toggle = _ui.SkillToggle(manual);
        Assert.IsTrue(toggle.IsInteractable());
        toggle.OnPointerClick(new PointerEventData(EventSystem.current));
        Assert.AreEqual(manual, State.ManualSlotAt(0));
        Assert.IsFalse(State.IsAutoCast(manual));
        yield return null;
        Shot(_ui.InScene<SkillsPresenter>(), key + (full ? "-max-skills" : "-skills"));
        _ui.CloseSkills();
        _ui.Resume();
    }

    private static void CheckRestored(ArenaSnapshot opening)
    {
        CheckScene(true);
        Assert.IsTrue(opening.Matches(Saved));
        var build = opening.Build;
        Assert.AreEqual((build.Level, build.Xp, build.Pending, build.PathId),
            (State.Level, State.Xp, State.SkillPoints, State.PathId));
        CollectionAssert.AreEqual(build.Taken, State.TakenNodeIds);
        CollectionAssert.AreEqual(build.Manual, State.ManualSkillIds);
        Assert.AreEqual(opening.Totals.BaseDue, State.ArenaTotals.BaseDue);
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator FullTreeResume([ValueSource(nameof(Specializations))] string key)
    {
        var path = Root().Resolve<ContentCatalog>().Path(new ContentId("path." + key));
        yield return Setup(path.CharacterId == Ranger ? Beast : Ranger);
        _ui.SelectHero(path.CharacterId);
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .1f;
        yield return ClearToRest(1);
        var tracker = _ui.Read<RunState, LevelTracker>(State, "Progression", true);
        tracker.Grant(10000);
        yield return null;
        Assert.AreEqual((30, 29), (State.Level, State.SkillPoints));
        yield return Specialize(key, true);
        yield return NextWave(2);
        Assert.AreEqual((30, 29, 0), (State.Level, State.TakenNodeCount, State.SkillPoints));
        var before = Saved;
        _ui.OpenPause();
        yield return SaveHome();
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "specialization on disk");
        Tap(Control("OpenArena"));
        yield return Launch();
        CheckRestored(before);
        yield return ExerciseInput();
        yield return _ui.Until(() => _ui.Enemies.Registry.AliveCount > 0, "second wave");
        var manual = State.ManualSlotAt(0);
        var casts = new System.Collections.Generic.HashSet<ContentId>();
        var watch = Scope.Resolve<DomainEventHub>().Subscribe<SkillCast>(cast => casts.Add(cast.SkillId));
        float start = State.Time;
        while (State.Time < start + 12 && State.ArenaPhase == ArenaRunPhase.Combat)
        {
            _ui.ArcPress(manual, false);
            yield return null;
            if (casts.Contains(manual) && State.ArenaTotals.Kills > 5)
                break;
        }
        watch.Dispose();
        HudShot(key + "-max");
        Debug.Log($"AR35 {key} {State.Seed} manual={manual} casts={string.Join(",", casts)}");
        Assert.IsTrue(casts.Any(id => path.TryLocate(id, out _, out _)), key);
        Assert.AreEqual((30, 29, 0), (State.Level, State.TakenNodeCount, State.SkillPoints));
        yield return Finish();
        CheckResult(key + "-result", 0);
        yield return RetryInto(key + "-clean");
        yield return Defeat();
        yield return ReturnHome();
    }

    private IEnumerator ObserveWave(int wave)
    {
        var objective = State.ArenaObjective;
        Assert.AreEqual((4, wave, objective), (Saved.Seed, Saved.Plan.Wave, Saved.Plan.Objective));
        Assert.AreEqual(wave - 1, State.ArenaTotals.Cleared);
        Assert.AreEqual("arena.greybox", Scope.Resolve<ArenaPool>().Active.Id.Value);
        bool hazard = objective == ArenaObjective.Hazard;
        var phase = StrikePhase.Hidden;
        using var watch = Scope.Resolve<DomainEventHub>().Subscribe<ArenaStrikeCue>(cue =>
            phase = cue.Phase);
        float start = State.Time;
        while (State.Time < start + 8 && State.ArenaPhase == ArenaRunPhase.Combat)
        {
            _ui.Combat.Health.Heal(100);
            if (State.ArenaReleased > 0 && (hazard ? phase == StrikePhase.Warning : State.Time >= start + 3))
                break;
            yield return null;
        }
        Assert.AreEqual(ArenaRunPhase.Combat, State.ArenaPhase);
        Assert.Positive(State.ArenaReleased);
        if (hazard)
            Assert.AreEqual(StrikePhase.Warning, phase);
        var frozen = (State.Time, State.ArenaSurvivalRemaining, State.EnemiesLeft, State.ArenaReleased, phase);
        _ui.OpenPause();
        yield return null;
        Assert.AreEqual(frozen, (State.Time, State.ArenaSurvivalRemaining, State.EnemiesLeft, State.ArenaReleased, phase));
        _ui.Resume();
        HudShot($"wave-{wave}-{objective}");
        Debug.Log($"AR35 W{wave} {objective} released={State.ArenaReleased}/{Saved.Plan.Arrivals.Count} " +
            $"remaining={State.EnemiesLeft} seconds={State.ArenaSurvivalRemaining} strike={phase} " +
            $"first={Saved.Plan.Arrivals[0].Id} level={State.Level} due={State.ArenaTotals.BaseDue}");
        if (hazard)
        {
            yield return WaitFor(() => phase == StrikePhase.Fade, "first strike impact");
            HudShot("hazard-impact");
        }
    }

    private static void TraceSlots(string tag)
    {
        var run = Disk.LoadRun().Result.Value;
        var a = Disk.LoadArena().Result.Value;
        Debug.Log($"AR35 {tag} {run.ModeId} {run.CharacterId} seed={run.Seed} stage={run.StageIndex} " +
            $"level={run.Level} {a.HeroId} seed={a.Seed} attempt={a.Stamp.AttemptId} rev={a.Stamp.Revision} " +
            $"{a.Phase} wave={a.Totals.Reached} path={a.Build?.PathId} level={a.Build?.Level} bank={a.Build?.Pending}");
    }
}
