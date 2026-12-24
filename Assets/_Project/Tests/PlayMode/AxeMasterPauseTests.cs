using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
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

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class AxeMasterPauseTests
{
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Path = new("path.axe-master");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly ContentId Pounce = new("skill.beastmaster.pounce");
    private static readonly ContentId RhythmStatus = new("status.battle-rhythm");
    private static readonly ContentId StormStatus = new("status.axe-storm");
    private const float Frame = 1f / 60f;
    private const int FrozenFrames = 5;

    private readonly List<SkillCast> _casts = new();
    private BootScope _boot;
    private RunScope _scope;
    private RunSession _run;
    private RunPause _pause;
    private HudPresenter _hud;
    private SkillArc _arc;
    private StatusRow _status;
    private PausePresenter _menu;
    private SkillsPresenter _skills;
    private TreeViewPresenter _tree;
    private TableLocalizer _text;
    private FloatingStick _stick;
    private PointerEventData _moveFinger;
    private int _hits;
    private int _pulses;
    private int _restoredFrameRate;
    private float _restoredTimeScale;
    private float _restoredCaptureDelta;
    private string _originalLocale;

    [SetUp]
    public void SetUp()
    {
        _restoredTimeScale = Time.timeScale;
        _restoredFrameRate = Application.targetFrameRate;
        _restoredCaptureDelta = Time.captureDeltaTime;
        Time.captureDeltaTime = Frame;
        Application.targetFrameRate = -1;
        _casts.Clear();
        _hits = 0;
        _pulses = 0;
        _originalLocale = null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_stick != null && _moveFinger != null)
            _stick.OnPointerUp(_moveFinger);
        _moveFinger = null;
        _stick = null;
        if (_originalLocale != null)
            _text.SetLocale(_originalLocale);

        Scene current = SceneManager.GetActiveScene();
        if (current.name == SceneLoader.Run || current.name == SceneLoader.Menu || current.name == SceneLoader.Boot)
        {
            Scene empty = SceneManager.CreateScene("AxeMasterPause teardown");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(current);
        }
        bool runDisposed = ReferenceEquals(_scope, null) || _scope.Container == null;
        if (_boot != null)
            Object.Destroy(_boot.gameObject);
        yield return null;
        bool bootDisposed = _boot == null;
        Time.timeScale = _restoredTimeScale;
        Time.captureDeltaTime = _restoredCaptureDelta;
        Application.targetFrameRate = _restoredFrameRate;
        _scope = null;
        _boot = null;
        Assert.That(runDisposed && bootDisposed, Is.True, "Both scene and persistent scopes must be disposed.");
    }

    [UnityTest]
    public IEnumerator CampaignPause_FreezesOrdinaryAxeHurlRhythmAndWhirlScenarios()
    {
        SceneManager.LoadScene(SceneLoader.Boot);
        yield return null;
        yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneLoader.Menu, 600, "Boot opens Menu");
        _boot = LifetimeScope.Find<BootScope>() as BootScope;
        Assert.That(_boot, Is.Not.Null);
        _text = _boot.Container.Resolve<TableLocalizer>();
        _originalLocale = _text.Locale;

        yield return StartRun(string.Empty, leftInset: true);
        yield return CheckOrdinaryHoverHurlAndRhythm();
        RunScope firstRun = _scope;
        // Stop the previous simulation before replacing its checkpoint for the next fixture.
        _run.End();
        yield return StartRun("qps-ploc", leftInset: false);
        Assert.That(firstRun.Container, Is.Null, "Loading a new run disposes the first run scope.");
        yield return CheckWhirlStormAndCancelledGesture();
        // As in BootSmokeTests, the runner fails on unexpected errors and exceptions.
        // Scene startup also emits Animator warnings while prewarming the enemy pools.
    }

    private IEnumerator CheckOrdinaryHoverHurlAndRhythm()
    {
        yield return WaitFor(() => _run.State.InFlightAxes.ToArray().Any(axe => axe.Pass == AxePass.Hover),
            800, "Long Arc reaches its ordinary hover in combat");

        Reading hover = Read();
        Assert.That(hover.Axes, Is.Not.Empty);
        Assert.That(hover.Whirl.IsActive, Is.False);
        yield return VisitPauseChildren(hover);
        yield return WaitFor(() => !_run.State.InFlightAxes.ToArray().SequenceEqual(hover.Axes),
            90, "the same ordinary flight leaves its paused hover after Resume");

        yield return WaitFor(() => Status(RhythmStatus).Stacks > 0 && _run.State.EnemyCount > 0,
            1_500, "an axe kill earns Rhythm during the encounter");
        Tap(ButtonFor(Storm));
        yield return WaitFor(() => _run.State.AxeStorm.Active, 12, "Storm tap reaches the command phase");

        Assert.That(Status(RhythmStatus).Stacks, Is.GreaterThan(0));
        yield return VisitPauseChildren(Read());

        // A kill can leave the nearest target out of reach. Allow the next wave to come into
        // range and keep Hurl's flight check independent of the temporary kill buff expiring.
        yield return WaitFor(() =>
        {
            if (_run.State.HurlFlight.Phase != HurlPhase.Idle)
                return true;
            Tap(ButtonFor(Hurl));
            return false;
        }, 900, "Hurl acquires a live target");
        yield return WaitFor(() => _run.State.HurlFlight.Phase == HurlPhase.Spin, 120, "Hurl reaches its spin");

        Reading spin = Read();
        Assert.That(spin.Whirl.IsActive, Is.False);
        yield return VisitPauseChildren(spin);
        yield return WaitFor(() => _pulses > spin.Pulses || _run.State.HurlFlight.Phase == HurlPhase.Return,
            150, "the same Hurl continues spinning or returns after Resume");
        Assert.That(_casts.Count(cast => cast.SkillId == Hurl), Is.EqualTo(1));
    }

    private IEnumerator CheckWhirlStormAndCancelledGesture()
    {
        yield return WaitFor(() => _run.State.EnemyCount > 0, 800, "the wave is in progress");
        _stick = _hud.GetComponentInChildren<FloatingStick>();
        Assert.That(_stick, Is.Not.Null);
        _moveFinger = new PointerEventData(EventSystem.current) { pointerId = 7 };
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, _stick.transform.Find("Base").position);
        _moveFinger.position = centre;
        ExecuteEvents.Execute(_stick.gameObject, _moveFinger, ExecuteEvents.pointerDownHandler);
        _moveFinger.position += Vector2.up * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        ExecuteEvents.Execute(_stick.gameObject, _moveFinger, ExecuteEvents.dragHandler);
        yield return WaitFor(() => _run.State.PlayerVelocity.LengthSquared() > 0.1f, 60, "live stick movement");

        Tap(ButtonFor(Whirl));
        Tap(ButtonFor(Storm));
        yield return WaitFor(() => _run.State.WhirlingAxes.ElapsedSeconds > 0f && _run.State.AxeStorm.Active,
            800, "both requested actives start on a legal combat frame");
        Assert.That(_casts.Select(cast => cast.SkillId), Is.EqualTo(new[] { Whirl, Storm }));
        Assert.That(_run.State.PlayerVelocity.LengthSquared(), Is.GreaterThan(0.1f));

        var hurl = ButtonFor(Hurl);
        Tap(hurl);
        hurl.OnPointerDown(Pointer());
        Reading frozen = Read();
        Assert.That(frozen.Whirl.IsActive, Is.True);
        Assert.That(frozen.Axes, Is.Empty, "Whirling Axes owns the ordinary pair");
        Assert.That(frozen.Hurl.Phase, Is.EqualTo(HurlPhase.Idle));

        yield return VisitPauseChildren(frozen, hurl, changeWhirlMode: true);
        Assert.That(_run.State.WhirlingAxes.ElapsedSeconds, Is.GreaterThan(frozen.Whirl.ElapsedSeconds));
        Assert.That(Status(StormStatus).Remaining, Is.LessThan(frozen.Storm.Remaining));
        Assert.That(_run.State.PlayerPosition, Is.Not.EqualTo(frozen.PlayerPosition));
        Assert.That(_casts.Select(cast => cast.SkillId), Is.EqualTo(new[] { Whirl, Storm }));
        Assert.That(_run.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));

        ExecuteEvents.Execute(_stick.gameObject, _moveFinger, ExecuteEvents.pointerUpHandler);
        _moveFinger = null;
        Click(_hud, "_starButton");
        Assert.That(_tree.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        Assert.That(_menu.IsOpen, Is.False);
        float starTime = _run.State.Time;
        yield return Frames(FrozenFrames);
        Assert.That(_run.State.Time, Is.EqualTo(starTime));
        Click(_tree, "_close");
        Assert.That(_pause.IsPaused || _menu.IsOpen, Is.False);
        yield return WaitFor(() => _run.State.Time > starTime, 12, "closing the star tree returns directly to battle");
    }

    private IEnumerator StartRun(string locale, bool leftInset)
    {
        _text.SetLocale(locale);
        Assert.That(_text.Locale, Is.EqualTo(locale));

        // Use the normal restore entry so the real RunScope boots with authored content and banked
        // points, then buy through progression commands while the level-star tree holds the pause.
        var catalog = _boot.Container.Resolve<ContentCatalog>();
        var mode = new ContentId("mode.jungle");
        var checkpoint = new RunSnapshot(RunSnapshot.CurrentVersion, mode, Beastmaster, 7, 1,
            new RandomState(101, 102, 103, 104, 105), 100f, 0f, 0f, DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            30, 0f, 29, Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        var profile = _boot.Container.Resolve<ProfileStore>();
        Assert.That(profile.Update(p => p.WithUnlocked(new[] { Beastmaster })).Result, Is.True);
        _boot.Container.Resolve<SavedRun>().Set(checkpoint);
        _boot.Container.Resolve<PendingRun>().Resume(checkpoint);
        var load = _boot.Container.Resolve<SceneLoader>().LoadAsync(SceneLoader.Run);
        // Disk and scene integration use the real-time deadline. An uncapped Menu can
        // render hundreds of frames while the first Run scene is still loading.
        yield return WaitFor(() => load.IsCompleted, int.MaxValue, "the selected Beastmaster run loads");
        load.GetAwaiter().GetResult();
        _casts.Clear();
        _hits = 0;
        _pulses = 0;
        _scope = LifetimeScope.Find<RunScope>() as RunScope;
        Assert.That(_scope, Is.Not.Null);
        IObjectResolver container = _scope.Container;
        _run = container.Resolve<RunSession>();
        _pause = container.Resolve<RunPause>();
        _hud = container.Resolve<HudPresenter>();
        _arc = container.Resolve<SkillArc>();
        _status = container.Resolve<StatusRow>();
        _menu = container.Resolve<PausePresenter>();
        _skills = container.Resolve<SkillsPresenter>();
        _tree = container.Resolve<TreeViewPresenter>();
        var hub = container.Resolve<DomainEventHub>();
        // The hub owns these listeners for the life of the run, including frames after setup.
        AttachCombatReadings(hub);

        yield return WaitFor(() => _run.IsRunning, 60, "the real ticker starts the run");
        Assert.That(_run.State.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_run.State.IsFreePick, Is.True);
        Assert.That(_run.State.PetHealthFraction(1), Is.GreaterThan(0f), "Beastmaster keeps his Hound");
        ApplyInset(_arc, leftInset);
        ApplyInset(_menu.GetComponentInChildren<SafeAreaFitter>(true), leftInset);

        Click(_hud, "_starButton");
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        _run.ChoosePath(Path);
        foreach (var row in catalog.Path(Path).Skills)
        {
            for (int rank = 1; rank <= row.Ranks.TierCount; rank++)
                _run.TakeNode(row.Ranks.Tier(rank).Single());
        }
        Assert.That(catalog.TryGetTreeFor(Beastmaster, out SkillTreeSpec baseTree), Is.True);
        foreach (SkillBranchSpec branch in baseTree.Branches)
        {
            for (int tier = 1; tier <= branch.TierCount; tier++)
                _run.TakeNode(branch.Tier(tier).Single());
        }
        Assert.That(_run.State.TakenNodeCount, Is.EqualTo(29));
        Assert.That(_run.SkillPoints, Is.Zero);
        foreach (ContentId active in new[] { Hurl, Whirl, Storm, Pounce })
            _run.SetAutoCast(active, false);
        Assert.That(_run.State.OwnedActiveCount, Is.EqualTo(4));
        Click(_tree, "_close");
        yield return Frames(2);
        Assert.That(_arc.Actives.Count, Is.EqualTo(4));
        Assert.That(_arc.Passives.Count, Is.EqualTo(11));
        Assert.That(_arc.Actives.Concat(_arc.Passives).All(button => !button.IsLocked), Is.True);
    }

    private void AttachCombatReadings(DomainEventHub hub)
    {
        hub.Subscribe<SkillCast>(cast => _casts.Add(cast));
        hub.Subscribe<EnemyDamaged>(_ => _hits++);
        hub.Subscribe<HurlPulsed>(_ => _pulses++);
    }

    private IEnumerator VisitPauseChildren(Reading frozen, SkillArcButton held = null, bool changeWhirlMode = false)
    {
        Click(_menu, "_icon");
        Assert.That(_menu.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        Assert.That(Time.timeScale, Is.Zero);

        yield return Frames(FrozenFrames);
        AssertFrozen(frozen);
        Click(_menu, "_skills");
        Assert.That(_skills.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        SkillRow[] rows = _skills.GetComponentsInChildren<SkillRow>();
        Assert.That(rows.Select(row => row.SkillId), Is.EquivalentTo(new[] { Hurl, Whirl, Storm, Pounce }));
        var whirl = rows.Single(row => row.SkillId == Whirl);
        Assert.That(Label(whirl, "_name"), Is.EqualTo(_text.Get(new LocKey("skill.axe-master.whirling-axes.name"))));
        Assert.That(Label(whirl, "_cooldown"), Is.EqualTo(_text.Format(new LocKey("ui.skills.cooldown"), 9f)));
        if (changeWhirlMode)
        {
            var toggle = whirl.GetComponentInChildren<Toggle>();
            Assert.That(toggle.isOn, Is.False);
            toggle.isOn = true;
        }

        held?.OnPointerUp(Pointer());
        yield return null;
        Assert.That(ButtonFor(Whirl).AutoBadge, Is.EqualTo(changeWhirlMode));
        Assert.That(ButtonFor(Hurl).AutoBadge, Is.False);
        yield return Frames(FrozenFrames);
        AssertFrozen(frozen);
        AssertStatus(RhythmStatus, frozen.Rhythm);
        AssertStatus(StormStatus, frozen.Storm);
        Click(_skills, "_close");
        Assert.That(_skills.IsOpen, Is.False);
        Assert.That(_menu.IsOpen && Button(_menu, "_resume").interactable, Is.True);

        Click(_menu, "_viewTree");
        Assert.That(_tree.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        yield return Frames(FrozenFrames);
        AssertFrozen(frozen);
        Click(_tree, "_close");
        Assert.That(_tree.IsOpen, Is.False);
        Assert.That(_menu.IsOpen && Button(_menu, "_resume").interactable, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        yield return Frames(FrozenFrames);
        AssertFrozen(frozen);

        Click(_menu, "_resume");
        Assert.That(_pause.IsPaused || _menu.IsOpen, Is.False);
        AssertFrozen(frozen);
        yield return WaitFor(() => _run.State.Time > frozen.Time, 12, "Resume releases the ticker");
        Assert.That(_run.State.IsAutoCast(Hurl), Is.False, "A held Hurl must not toggle on Resume.");
    }

    private sealed class Reading
    {
        public float Time { get; set; }
        public float[] Cooldowns { get; set; }
        public Axe[] Axes { get; set; }
        public HurlFlight Hurl { get; set; }
        public WhirlingAxesChanged Whirl { get; set; }
        public StatusEntry Rhythm { get; set; }
        public StatusEntry Storm { get; set; }
        public System.Numerics.Vector3 PlayerPosition { get; set; }
        public int Hits { get; set; }
        public int Pulses { get; set; }
        public int Casts { get; set; }
    }

    private Reading Read()
    {
        RunState state = _run.State;
        float[] cooldowns = Enumerable.Range(0, state.OwnedActiveCount)
            .Select(index => state.SkillCooldownFraction(index) * state.SkillCooldownSeconds(index)).ToArray();
        return new Reading
        {
            Time = state.Time,
            Cooldowns = cooldowns,
            Axes = state.InFlightAxes.ToArray(),
            Hurl = state.HurlFlight,
            Whirl = state.WhirlingAxes,
            Rhythm = Status(RhythmStatus),
            Storm = Status(StormStatus),
            PlayerPosition = state.PlayerPosition,
            Hits = _hits,
            Pulses = _pulses,
            Casts = _casts.Count
        };
    }

    private void AssertFrozen(Reading frozen)
    {
        Reading current = Read();
        Assert.That(current.Time, Is.EqualTo(frozen.Time), "simulated time");
        Assert.That(current.Cooldowns, Is.EqualTo(frozen.Cooldowns), "cooldown seconds");
        Assert.That(current.Axes, Is.EqualTo(frozen.Axes), "ordinary axe positions and passes");
        Assert.That(current.Hurl, Is.EqualTo(frozen.Hurl), "Hurl phase and pose");
        Assert.That(current.Whirl, Is.EqualTo(frozen.Whirl), "Whirling Axes elapsed seconds and pose");
        Assert.That(current.Rhythm, Is.EqualTo(frozen.Rhythm), "Rhythm stacks and seconds");
        Assert.That(current.Storm, Is.EqualTo(frozen.Storm), "Storm seconds");
        Assert.That(current.PlayerPosition, Is.EqualTo(frozen.PlayerPosition), "movement");
        Assert.That((current.Hits, current.Pulses, current.Casts), Is.EqualTo((frozen.Hits, frozen.Pulses, frozen.Casts)));
    }

    private StatusEntry Status(ContentId id)
    {
        for (int i = 0; i < _run.State.StatusCount; i++)
        {
            StatusEntry entry = _run.State.StatusAt(i);
            if (entry.Id == id)
                return entry;
        }

        return default;
    }

    private void AssertStatus(ContentId id, StatusEntry entry)
    {
        if (!entry.IsTimed)
            return;

        int index = Enumerable.Range(0, _run.State.StatusCount).Single(i => _run.State.StatusAt(i).Id == id);
        Assert.That(_status.IsShown(index), Is.True);
        Assert.That(_status.Icon(index).sprite.name,
            Is.EqualTo(id == RhythmStatus ? "Icon_BattleRhythm" : "Icon_AxeStorm"));
        Assert.That(_status.Sweep(index).fillAmount, Is.EqualTo(entry.Fraction).Within(0.001f));
        float seconds = Mathf.CeilToInt(entry.Remaining * 10f) / 10f;
        string timer = StatusText("Timer", index);
        if (id == RhythmStatus)
        {
            Assert.That(StatusText("Stacks", index), Is.EqualTo($"×{entry.Stacks}"));
            string localized = _text.Format(new LocKey("ui.hud.battle-rhythm"), entry.Stacks, seconds);
            Assert.That(timer, Is.EqualTo(localized.Substring(localized.IndexOf("  ", StringComparison.Ordinal) + 2)));
        }
        else
        {
            Assert.That(timer, Is.EqualTo(_text.Format(new LocKey("ui.hud.axe-storm"), seconds)));
        }
    }

    private static void ApplyInset(SkillArc arc, bool leftInset) =>
        ApplyInset(arc.GetComponentInParent<SafeAreaFitter>(), leftInset);

    private static void ApplyInset(SafeAreaFitter fitter, bool leftInset)
    {
        Assert.That(fitter, Is.Not.Null);
        fitter.enabled = false;
        var safe = (RectTransform)fitter.transform;
        safe.anchorMin = new Vector2(leftInset ? 0.08f : 0.02f, 0.06f);
        safe.anchorMax = new Vector2(leftInset ? 0.98f : 0.92f, 0.96f);
        Canvas.ForceUpdateCanvases();
        Assert.That(safe.rect.width, Is.GreaterThan(safe.rect.height));
    }

    private SkillArcButton ButtonFor(ContentId id) => _arc.Actives.Single(button => button.Id == id);

    private void Tap(SkillArcButton button)
    {
        var pointer = Pointer();
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
    }

    private static PointerEventData Pointer() => new(EventSystem.current) { pointerId = 42 };

    private static IEnumerator Frames(int count)
    {
        for (int frame = 0; frame < count; frame++)
            yield return null;
    }

    private static IEnumerator WaitFor(Func<bool> ready, int maximumFrames, string condition)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        for (int frame = 0; frame < maximumFrames && Time.realtimeSinceStartup < deadline; frame++)
        {
            if (ready())
                yield break;
            yield return null;
        }

        Assert.Fail($"Timed out waiting for {condition}.");
    }

    private static void Click(Component owner, string field)
    {
        Button button = Button(owner, field);
        Assert.That(button.interactable, Is.True, field);
        button.onClick.Invoke();
    }

    private static Button Button(Component owner, string name) => (Button)Field(owner, name);

    // PlayMode has no TMP reference. Inspect the same serialized label the production presenter writes.
    private static string Label(Component owner, string name)
    {
        return TextOf(Field(owner, name));
    }

    private string StatusText(string method, int index) =>
        TextOf(typeof(StatusRow).GetMethod(method).Invoke(_status, new object[] { index }));

    private static string TextOf(object label) => (string)label.GetType().GetProperty("text").GetValue(label);

    private static object Field(Component owner, string name) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
}
