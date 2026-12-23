using System;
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
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;
using Campaign = Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Presentation;

[TestFixture]
public sealed class AxeMasterControlTests : InputTestFixture
{
    private static readonly ContentId Path = new("path.axe-master");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly ContentId Pounce = new("skill.beastmaster.pounce");
    private static readonly Point Target = new(0f, 0f, 5f);
    private readonly List<GameObject> _objects = new();
    private readonly List<SkillCast> _casts = new();
    private readonly Point[] _spawnPoints = { new(12f, 0f, 0f), new(-12f, 0f, 0f), new(0f, 0f, 12f) };
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private ContentCatalog _catalog;
    private RunSession _run;
    private RunPause _pause;
    private RunRecorder _recorder;
    private RunSnapshot _checkpoint;
    private InputAdapter _device;
    private SkillArcInput _input;
    private HapticsSettings _haptics;
    private Commands _commands;
    private Buzz _buzz;
    private SkillArc _arc;
    private HudPresenter _hud;
    private SkillsPresenter _skills;
    private PausePresenter _menu;
    private TreeViewPresenter _tree;
    private EventSystem _events;
    private ILocalizer _text;
    private int _target;
    private TargetChanged _focus;
    private float _timeScale;
    private int _frameRate;

    [SetUp]
    public void RememberGlobals()
    {
        _timeScale = Time.timeScale;
        _frameRate = Application.targetFrameRate;
    }

    [TearDown]
    public void CleanUp()
    {
        for (int i = _objects.Count - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(_objects[i]);
        _objects.Clear();
        _run?.End();
        _pause?.Dispose();
        _device?.Dispose();
        _device = null;
        _hub?.Dispose();
        _boot?.Dispose();
        _casts.Clear();
        _focus = default;
        _target = 0;
        if (Time.timeScale != _timeScale)
            Time.timeScale = _timeScale;
        if (Application.targetFrameRate != _frameRate)
            Application.targetFrameRate = _frameRate;
    }

    [TestCase("English", false)]
    [TestCase("Pseudo", true)]
    public void FundedBuild_ArcSkillsAndTreeAgreeOnOwnedRootsAndEffectiveCooldowns(string locale, bool hurlFirst)
    {
        Start(30, locale);
        ChoosePath();
        if (hurlFirst)
        {
            _run.TakeNode(Hurl);
            OwnPounce();
        }
        else
        {
            OwnPounce();
            _run.TakeNode(Hurl);
        }

        ContentId[] rankIds = _catalog.Path(Path).Skills
            .SelectMany(row => Enumerable.Range(1, row.Ranks.TierCount).Select(rank => row.Ranks.Tier(rank).Single()))
            .ToArray();
        Assert.That(rankIds.Distinct().Count(), Is.EqualTo(20));
        Click(_hud, "_starButton");
        Assert.That(_tree.IsOpen, Is.True);
        foreach (ContentId rank in rankIds.Where(id => id != Hurl))
            _run.TakeNode(rank);
        foreach (string slug in new[] { "heavy-edge", "swift-hands", "cleaving-return", "thick-hide", "lick-wounds", "quick-swap" })
            _run.TakeNode(new ContentId("skill.beastmaster." + slug));
        Assert.That(_run.State.TakenNodeIds, Is.SupersetOf(rankIds));
        Assert.That(_run.SkillPoints, Is.Zero);
        Click(_tree, "_close");
        Click(_hud, "_starButton");
        var path = _catalog.Path(Path);
        TreeNodeButton[] cells = _tree.GetComponentsInChildren<TreeNodeButton>().Where(cell => cell.IsShown).ToArray();
        foreach (var skill in path.Skills)
        {
            TreeNodeButton cell = cells.Single(candidate => candidate.Node == skill.Ranks.Tier(1).Single());
            Assert.That(cell.RankCount, Is.EqualTo(skill.Ranks.TierCount));
            Assert.That(cell.FilledPips, Is.EqualTo(cell.RankCount));
        }
        Click(_tree, "_close");
        _arc.Refresh();

        Assert.That(_arc.Actives.Select(button => button.Id), Is.EqualTo(new[] { Pounce, Hurl, Whirl, Storm }));
        Assert.That(_arc.Actives.All(button => button.ReadyGlow && button.AutoBadge && !button.IsLocked), Is.True);
        Assert.That(_arc.Passives.Count, Is.EqualTo(11));
        Assert.That(_arc.Passives.SelectMany(button => button.GetComponentsInChildren<Graphic>(true))
            .Any(graphic => graphic.raycastTarget), Is.False);
        Assert.That(Field<RectTransform>(_arc, "_roll").GetComponentInChildren<Graphic>().raycastTarget, Is.True);
        Assert.That(_hud.GetComponentInChildren<FloatingStick>(), Is.Not.Null);

        Click(_menu, "_icon");
        for (int visit = 0; visit < 2; visit++)
        {
            Click(_menu, "_skills");
            SkillRow[] rows = Rows();
            Assert.That(rows.Select(row => row.SkillId), Is.EquivalentTo(new[] { Hurl, Pounce, Whirl, Storm }));
            foreach (SkillRow row in rows)
            {
                ContentId id = row.SkillId;
                LocKey key = _catalog.Skill(id).NameKey;
                string name = Field<TMP_Text>(row, "_name").text;
                Assert.That(name, Is.EqualTo(_text.Get(key)).And.Not.EqualTo(key.ToString()).And.Not.Empty);
                Assert.That(row.GetComponentsInChildren<Toggle>(), Has.Length.EqualTo(1));
            }
            AssertRow(Hurl, 8f, "trigger.eligibleEnemiesInAxeRange.atLeast", 3);
            AssertRow(Whirl, 9f, "trigger.eligibleEnemiesWithin2_5m.atLeast", 2);
            AssertRow(Storm, 30f, "trigger.eligibleEnemiesInAxeRange.atLeast", 1);
            AssertRow(Pounce, 8f, "trigger.markedInPounceReach.atLeast", 1);

            ToggleOf(Row(Whirl)).isOn = visit == 1;
            _arc.Refresh();
            Assert.That(ButtonFor(Whirl).AutoBadge, Is.EqualTo(visit == 1));
            Assert.That(ButtonFor(Pounce).AutoBadge && ButtonFor(Hurl).AutoBadge && ButtonFor(Storm).AutoBadge, Is.True);
            Click(_skills, "_close");
            Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        }
        Click(_menu, "_resume");
        Assert.That(_pause.IsPaused, Is.False);
    }

    [TestCase(10)]
    [TestCase(11)]
    public void Gates_LockedCirclesCannotCastAndSkillsOnlyListsLearnedActives(int level)
    {
        Start(level, "English");
        _run.ChoosePath(Path);
        _arc.Refresh();
        Assert.That(_run.State.PathId, Is.EqualTo(level == 10 ? default(ContentId) : Path));
        Assert.That(_arc.Actives.Count, Is.EqualTo(level == 10 ? 1 : 4));
        foreach (SkillArcButton button in _arc.Actives)
        {
            Assert.That(button.IsLocked, Is.True);
            Tap(button);
        }
        _input.Poll();
        Assert.That(_commands.Taps, Is.Empty);

        Click(_menu, "_icon");
        Click(_menu, "_skills");
        Assert.That(Rows(), Is.Empty);
        Click(_skills, "_close");
        Click(_menu, "_viewTree");
        Assert.That(_tree.IsOpen, Is.True);
        if (level == 11)
            _run.TakeNode(Hurl);
        Click(_tree, "_close");
        Click(_menu, "_skills");
        Assert.That(Rows().Select(row => row.SkillId), Is.EqualTo(level == 11 ? new[] { Hurl } : Array.Empty<ContentId>()));
        if (level == 11)
            AssertRow(Hurl, 10f, "trigger.eligibleEnemiesInAxeRange.atLeast", 3);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ReadyHurl_InEitherModeCastsBelowAutoThresholdWhileMovingAndFocused(bool auto)
    {
        Start(30, "English", targets: 1);
        ChoosePath();
        _run.TakeNode(Hurl);
        OwnPounce();
        _run.SetAutoCast(Hurl, auto);
        _run.SetAutoCast(Pounce, false);
        _run.FocusTarget(Target);
        Step(0.02f);
        Assert.That(_focus.IsFocused && _focus.Id == _target, Is.True);
        Assert.That(_run.State.EnemyCount, Is.EqualTo(1));

        FloatingStick stick = _hud.GetComponentInChildren<FloatingStick>();
        Invoke(stick, "Awake");
        var move = Pointer(7);
        Vector3 rest = stick.transform.Find("Knob").position;
        move.position = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position)
            + Vector2.right * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnPointerDown(move);
        Vector3 held = stick.transform.Find("Knob").position;
        Assert.That(held, Is.Not.EqualTo(rest));

        _arc.Refresh();
        SkillArcButton hurl = ButtonFor(Hurl);
        Assert.That(hurl.ReadyGlow && hurl.AutoBadge == auto, Is.True);
        Tap(hurl);
        Assert.That(_commands.Taps, Is.Empty);
        _input.Poll();
        Assert.That(_casts.Select(cast => (cast.SkillId, cast.WasAuto)), Is.EqualTo(new[] { (Hurl, false) }));
        Assert.That(_run.State.IsSkillReady(Index(Pounce)), Is.True);
        Assert.That(stick.transform.Find("Knob").position, Is.EqualTo(held));
        Step(0.02f);
        Assert.That(_focus.IsFocused && _focus.Id == _target, Is.True);
        stick.OnPointerUp(move);
        Assert.That(stick.transform.Find("Knob").position, Is.EqualTo(rest));

        Tap(hurl);
        _input.Poll();
        Assert.That(_commands.Taps, Is.EqualTo(new[] { Hurl, Hurl }));
        Assert.That(_casts, Has.Count.EqualTo(1));
    }

    [Test]
    public void HoldModesAndRankUpgrade_PreserveTheCastDeadlineAndSuppressManualAuto()
    {
        Start(30, "English", targets: 3);
        ChoosePath();
        _run.TakeNode(Hurl);
        _arc.Refresh();
        SkillArcButton hurl = ButtonFor(Hurl);
        Hold(hurl);
        _input.Poll();
        Assert.That(_commands.Modes, Is.EqualTo(new[] { (Hurl, false) }));
        Assert.That(_commands.Taps, Is.Empty);
        Assert.That(_buzz.Count, Is.EqualTo(1));

        Step(0.02f);
        Assert.That(_casts, Is.Empty, "three eligible targets cannot fire Hurl in Manual");
        Tap(hurl);
        _input.Poll();
        Assert.That(_casts.Select(cast => cast.SkillId), Is.EqualTo(new[] { Hurl }));
        // Nine seconds remain on this cast, one more than the upgraded cooldown.
        Step(1f);
        _arc.Refresh();
        string remaining = hurl.Seconds;
        Assert.That(remaining, Is.EqualTo("9"));

        Click(_menu, "_icon");
        Click(_menu, "_skills");
        Assert.That(ToggleOf(Row(Hurl)).isOn, Is.False);
        ToggleOf(Row(Hurl)).isOn = true;
        _arc.Refresh();
        Assert.That(hurl.AutoBadge, Is.True);
        Assert.That(hurl.Seconds, Is.EqualTo(remaining));
        Click(_skills, "_close");
        Click(_menu, "_viewTree");
        for (int rank = 2; rank <= 4; rank++)
            _run.TakeNode(new ContentId($"skill.axe-master.hurl-{rank}"));
        Click(_tree, "_close");
        Click(_menu, "_skills");
        AssertRow(Hurl, 8f, "trigger.eligibleEnemiesInAxeRange.atLeast", 3);
        Click(_skills, "_close");
        Click(_menu, "_resume");
        _arc.Refresh();
        Assert.That(hurl.Seconds, Is.EqualTo(remaining).And.Not.Empty);
        Assert.That(_casts, Has.Count.EqualTo(1));
    }

    [Test]
    public void HurlInManualLeavesPounceAutomaticAndCanReturnToAutomatic()
    {
        Start(30, "English", targets: 3);
        ChoosePath();
        _run.TakeNode(Hurl);
        OwnPounce();
        _arc.Refresh();
        Hold(ButtonFor(Hurl));
        _input.Poll();

        for (int frame = 0; frame < 180 && !_casts.Any(cast => cast.SkillId == Pounce); frame++)
            Step(1f / 60f);

        Assert.That(_casts.Select(cast => cast.SkillId.Value).ToArray(), Is.EqualTo(new[] { Pounce.Value }));
        Assert.That(_casts[0].WasAuto, Is.True);
        Assert.That(_run.State.IsSkillReady(Index(Hurl)), Is.True);
        Hold(ButtonFor(Hurl));
        _input.Poll();
        for (int frame = 0; frame < 90 && !_casts.Any(cast => cast.SkillId == Hurl); frame++)
            Step(1f / 60f);

        Assert.That(_casts.Select(cast => (cast.SkillId, cast.WasAuto)),
            Is.EqualTo(new[] { (Pounce, true), (Hurl, true) }));
        Assert.That(_commands.Taps, Is.Empty);
    }

    [Test]
    public void PointerOwnershipAndModalCancellation_DispatchOnlyTheIntendedShortTapAndHold()
    {
        Start(30, "English");
        ChoosePath();
        _run.TakeNode(Storm);
        _run.TakeNode(Whirl);
        _arc.Refresh();
        SkillArcButton button = ButtonFor(Storm);
        PointerEventData finger = Pointer();

        button.OnPointerDown(finger);
        button.StepHold(Time.unscaledTime + SkillArcInput.LongPressSeconds - 0.001f);
        button.OnPointerUp(Pointer(12));
        _input.Poll();
        Assert.That(_commands.Taps, Is.Empty);
        Assert.That(_commands.Modes, Is.Empty);
        button.OnPointerUp(finger);
        _input.Poll();
        Assert.That(_commands.Taps, Is.EqualTo(new[] { Storm }));
        Assert.That(_casts.Select(cast => cast.SkillId), Is.EqualTo(new[] { Storm }));

        _haptics.Enabled = false;
        Hold(button);
        _input.Poll();
        Assert.That(_commands.Modes, Is.EqualTo(new[] { (Storm, false) }));
        Assert.That(_buzz.Count, Is.Zero);

        SkillArcButton ready = ButtonFor(Whirl);
        ready.OnPointerDown(finger);
        ready.OnPointerExit(finger);
        ready.OnPointerUp(finger);
        _input.Poll();
        Assert.That(_commands.Taps, Is.EqualTo(new[] { Storm }), "Pointer exit must cancel a ready tap.");

        ready.OnPointerDown(finger);
        ready.enabled = false;
        Invoke(ready, "OnDisable");
        ready.enabled = true;
        ready.OnPointerUp(finger);
        _input.Poll();
        Assert.That(_commands.Taps, Is.EqualTo(new[] { Storm }), "Disabling must cancel a ready tap.");

        Tap(ready);
        ready.OnPointerDown(finger);
        Click(_menu, "_icon");
        _arc.Refresh();
        Click(_menu, "_resume");
        ready.StepHold(Time.unscaledTime + 1f);
        ready.OnPointerUp(finger);
        _input.Poll();
        Assert.That(_commands.Taps, Is.EqualTo(new[] { Storm }));
        Assert.That(_commands.Modes, Is.EqualTo(new[] { (Storm, false) }));
        Assert.That(_casts, Has.Count.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HurlFirstHint_WaitsForCombatAndDismissesOnce(bool fromMenu)
    {
        Start(20, "English");
        ChoosePath();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        var store = new InMemorySaveStore();
        var profile = new ProfileStore(store);
        profile.Adopt(PlayerProfile.Default);
        FirstActiveHint hint = BuildHint(profile);
        if (fromMenu)
        {
            Click(_menu, "_icon");
            Click(_menu, "_viewTree");
        }
        else
        {
            Click(_hud, "_starButton");
        }

        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        LearnHurlFromTree();
        LearnHurlFromTree();
        OwnPounce();
        Assert.That(_run.State.SkillIdAt(0), Is.EqualTo(Hurl));
        Assert.That(_run.State.SkillIdAt(1), Is.EqualTo(Pounce));
        AssertHintHidden(hint, store);

        Click(_tree, "_close");
        if (fromMenu)
        {
            Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
            AssertHintHidden(hint, store);
            Click(_menu, "_resume");
        }
        Assert.That(_pause.IsPaused, Is.False);
        Invoke(hint, "Tick", 0.01f);
        Assert.That(hint.IsShown, Is.True);
        Assert.That(Field<TMP_Text>(hint, "_text").text, Is.EqualTo("Skills can be set to Manual: Pause → Skills"));
        Assert.That(Field<CanvasGroup>(hint, "_root").blocksRaycasts, Is.False);
        Assert.That(store.LoadProfile().GetAwaiter().GetResult().Value.SeenFirstActiveHint, Is.True);
        Assert.That(store.ProfileWriteCount, Is.EqualTo(1));

        if (fromMenu)
        {
            Invoke(hint, "Tick", 0.01f);
            Press(mouse.leftButton);
            Invoke(hint, "Tick", 0.01f);
        }
        else
        {
            Invoke(hint, "Tick", Field<float>(hint, "_secondsShown") + 0.1f);
        }
        Assert.That(hint.IsShown, Is.False);
        Click(_hud, "_starButton");
        _run.TakeNode(new ContentId("skill.axe-master.hurl-3"));
        Click(_tree, "_close");
        Invoke(hint, "Tick", 0.01f);
        Assert.That(hint.IsShown, Is.False);
        Assert.That(store.ProfileWriteCount, Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HintHistory_ResumedOwnershipOrAnAlreadySeenProfileDoesNotArm(bool seen)
    {
        Start(20, "English");
        ChoosePath();
        if (!seen)
        {
            _run.TakeNode(Hurl);
            _recorder.Take(_run.State, 1);
            RunSnapshot saved = _checkpoint;
            _run.End();
            _run.Start(new RunConfig(saved.ModeId, saved.CharacterId, saved.Seed, 1, SpawnPlan.Empty, saved));
            Assert.That(_run.State.SkillIdAt(0), Is.EqualTo(Hurl));
        }
        var store = new InMemorySaveStore();
        var profile = new ProfileStore(store);
        profile.Adopt(profile.Current.WithSeenFirstActiveHint(seen));
        FirstActiveHint hint = BuildHint(profile);
        Click(_hud, "_starButton");
        OwnPounce();
        Click(_tree, "_close");
        AssertHintHidden(hint, store);
        Assert.That(profile.Current.SeenFirstActiveHint, Is.EqualTo(seen));
    }

    private void Start(int level, string locale, int targets = 0)
    {
        _boot = Campaign.Boot();
        _catalog = _boot.Resolve<ContentCatalog>();
        _hub = new DomainEventHub();
        _hub.Subscribe<SkillCast>(cast => _casts.Add(cast));
        _hub.Subscribe<EnemySpawned>(enemy => _target = enemy.Id);
        _hub.Subscribe<TargetChanged>(focus => _focus = focus);
        _hub.Subscribe<RunSnapshotTaken>(taken => _checkpoint = taken.Snapshot);
        var random = new SeededRandom(7);
        var instant = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000L);
        _recorder = new RunRecorder(random, new FixedClock(instant), _hub);
        _run = new RunSession(_catalog, random, _hub, new RecordingIntents(), _recorder, 64, 28, 8);
        var mode = new ContentId("mode.jungle");
        var snapshot = new RunSnapshot(RunSnapshot.CurrentVersion, mode, Beastmaster, 7, 1,
            new RandomState(101, 102, 103, 104, 105), 100f, 0f, 0f, instant, level, 0f, level - 1,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        var entries = Enumerable.Range(0, targets)
            .Select(i => new SpawnPlan.Entry(new ContentId("enemy.bullfrog"), Target + Point.UnitX * i)).ToArray();
        _run.Start(new RunConfig(mode, Beastmaster, 7, 1, new SpawnPlan(entries), snapshot));
        Assert.That(_run.State.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_run.State.IsFreePick, Is.True);
        Step(StageFlow.ArrivalTime);

        var english = Campaign.Load<LocalizationTable>("Data/Localisation/English.asset");
        var table = Campaign.Load<LocalizationTable>($"Data/Localisation/{locale}.asset");
        _text = new TableLocalizer(new[] { english, table }.Distinct().ToArray(), table.Locale);
        var icons = _boot.Resolve<SkillIconBook>();
        var looks = _boot.Resolve<CharacterLookBook>();
        _pause = new RunPause();
        _commands = new Commands(_run);
        _buzz = new Buzz();
        _haptics = HapticsSettings.InMemory(true);
        _input = new SkillArcInput(_commands, _run, _buzz, _haptics, _pause);
        GameObject hud = Prefab("Hud");
        _arc = hud.GetComponentInChildren<SkillArc>(true);
        _hud = hud.GetComponentInChildren<HudPresenter>(true);
        _tree = Prefab("TreeView").GetComponent<TreeViewPresenter>();
        _skills = Prefab("Skills").GetComponent<SkillsPresenter>();
        _menu = Prefab("Pause").GetComponent<PausePresenter>();
        SetField(_hud, "_treeScreen", _tree);
        SetField(_menu, "_treeScreen", _tree);
        SetField(_menu, "_skillsScreen", _skills);
        _arc.Construct(_run, _catalog, icons, looks, _input, _text);
        _hud.Construct(_hub, _run, _text);
        _tree.Construct(_run, _run, _pause, _catalog, _text, icons, looks);
        _tree.UsePixelsPerDp(1f);
        _skills.Construct(_run, _commands, _hub, _catalog, _text, icons);
        _menu.Construct(_run, _pause, _hub, new SceneLoader(), _text);
        Invoke(_tree, "Start");
        Invoke(_skills, "Start");
        Invoke(_menu, "Start");
        var events = new GameObject("Test EventSystem", typeof(EventSystem));
        _objects.Add(events);
        _events = events.GetComponent<EventSystem>();
    }

    private void ChoosePath()
    {
        _run.ChoosePath(Path);
        Assert.That(_run.State.PathId, Is.EqualTo(Path));
    }

    private void OwnPounce()
    {
        _run.TakeNode(new ContentId("skill.beastmaster.sharp-claws"));
        _run.TakeNode(new ContentId("skill.beastmaster.feral-bite"));
        _run.TakeNode(Pounce);
    }

    private void LearnHurlFromTree()
    {
        var node = _tree.GetComponentsInChildren<TreeNodeButton>().Single(cell => cell.IsShown && cell.Node == Hurl);
        Click(node, "_button");
        var card = _tree.GetComponentInChildren<TreeDetailCard>();
        Assert.That(card.LearnInteractable, Is.True);
        Click(card, "_learn");
    }

    private void Step(float seconds)
    {
        var world = new WorldSnapshot(64) { Dt = seconds, SpawnPoints = _spawnPoints };
        for (int id = 1; id <= _target; id++)
        {
            ref EnemySense sense = ref world.AddEnemy();
            sense.Id = id;
            sense.Position = Target + Point.UnitX * (id - 1);
            sense.HasLineOfSight = true;
        }
        ref EnemySense hound = ref world.AddPet();
        hound.Id = 1;
        hound.Position = Point.Zero;
        _run.Tick(world);
    }

    private FirstActiveHint BuildHint(ProfileStore profile)
    {
        _device = new InputAdapter();
        _device.Enable();
        var hint = Prefab("FirstActiveHint").GetComponent<FirstActiveHint>();
        hint.Construct(_hub, _run, profile, _device, _text, _pause);
        return hint;
    }

    private void AssertHintHidden(FirstActiveHint hint, InMemorySaveStore store)
    {
        Invoke(hint, "Tick", 0.01f);
        Assert.That(hint.IsShown, Is.False);
        Assert.That(store.ProfileWriteCount, Is.Zero);
    }

    private void AssertRow(ContentId id, float cooldown, string condition, int threshold)
    {
        SkillRow row = Row(id);
        var key = new LocKey(condition);
        string label = _text.Get(key);
        Assert.That(label, Is.Not.EqualTo(condition).And.Not.Empty);
        Assert.That(Field<TMP_Text>(row, "_trigger").text, Is.EqualTo($"{label} {threshold}"));
        Assert.That(Field<TMP_Text>(row, "_cooldown").text,
            Is.EqualTo(_text.Format(new LocKey("ui.skills.cooldown"), cooldown)));
        Assert.That(_run.State.SkillCooldownSeconds(Index(id)), Is.EqualTo(cooldown));
    }

    private int Index(ContentId id) => Enumerable.Range(0, _run.State.OwnedActiveCount)
        .Single(index => _run.State.SkillIdAt(index) == id);

    private GameObject Prefab(string name)
    {
        GameObject instance = UnityEngine.Object.Instantiate(Campaign.Load<GameObject>($"Prefabs/UI/{name}.prefab"));
        _objects.Add(instance);
        return instance;
    }

    private SkillArcButton ButtonFor(ContentId id) => _arc.Actives.Single(button => button.Id == id);
    private SkillRow[] Rows() => _skills.GetComponentsInChildren<SkillRow>();
    private SkillRow Row(ContentId id) => Rows().Single(row => row.SkillId == id);
    private static Toggle ToggleOf(SkillRow row) => row.GetComponentInChildren<Toggle>();
    private PointerEventData Pointer(int finger = 42) => new(_events) { pointerId = finger };

    private void Tap(SkillArcButton button)
    {
        button.OnPointerDown(Pointer());
        button.OnPointerUp(Pointer());
    }

    private void Hold(SkillArcButton button)
    {
        button.OnPointerDown(Pointer());
        button.StepHold(Time.unscaledTime + SkillArcInput.LongPressSeconds);
        button.StepHold(Time.unscaledTime + 1f);
        button.OnPointerUp(Pointer());
    }

    private static void Click(Component owner, string field) => Field<Button>(owner, field).onClick.Invoke();

    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, PrivateInstance).GetValue(target);

    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name, PrivateInstance).SetValue(target, value);

    private static void Invoke(object target, string method, params object[] arguments) =>
        target.GetType().GetMethod(method, PrivateInstance).Invoke(target, arguments);

    private sealed class Commands : IPlayerCommands
    {
        private readonly RunSession _run;
        public List<ContentId> Taps { get; } = new();
        public List<(ContentId, bool)> Modes { get; } = new();

        public Commands(RunSession run) => _run = run;

        public void CastSkillNow(ContentId skillId)
        {
            Taps.Add(skillId);
            _run.CastSkillNow(skillId);
        }

        public void SetAutoCast(ContentId skillId, bool auto)
        {
            Modes.Add((skillId, auto));
            _run.SetAutoCast(skillId, auto);
        }

        public void FocusTarget(Point worldPoint) => _run.FocusTarget(worldPoint);
        public void ClearFocus() => _run.ClearFocus();
        public void MovementSkill() => _run.MovementSkill();
        public void CastSkill(int slot) => _run.CastSkill(slot);
    }

    private sealed class Buzz : IVibrator
    {
        public int Count { get; private set; }
        public void Pulse(int durationMs, float amplitude) => Count++;
    }
}
