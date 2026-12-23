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
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Presentation;

public sealed class DervishControlTests
{
    private static readonly ContentId Crosswind = new("skill.dervish.crosswind");
    private readonly List<GameObject> _instances = new();
    private readonly List<SkillCast> _casts = new();
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private RunSession _run;
    private RunRecorder _recorder;
    private RunSnapshot _checkpoint;
    private RunPause _pause;
    private ContentCatalog _catalog;
    private ILocalizer _text;
    private SkillIconBook _icons;
    private HudPresenter _hud;
    private SkillArc _arc;
    private SkillArcInput _input;
    private SkillButton _glide;
    private TreeViewPresenter _tree;
    private PausePresenter _menu;
    private SkillsPresenter _skills;
    private float _timeScale;

    [SetUp]
    public void RememberTime() => _timeScale = Time.timeScale;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject instance in _instances)
            UnityEngine.Object.DestroyImmediate(instance);
        _instances.Clear();
        _casts.Clear();
        _run?.End();
        _pause?.Dispose();
        _hub?.Dispose();
        _boot?.Dispose();
        Time.timeScale = _timeScale;
    }

    [TestCase("English", false)]
    [TestCase("Pseudo", true)]
    public void BothDoors_BaseRowWithLockedChoiceAndNinePurchases(string locale, bool menu)
    {
        Start(locale);
        if (menu)
        {
            Click(_menu, "_icon");
            Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
            Click(_menu, "_viewTree");
        }
        else
            Click(_hud, "_starButton");

        Assert.That(_tree.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        Assert.That(Time.timeScale, Is.Zero);
        var cards = Read<PathCardsView>(_tree, "_pathCards");
        Assert.That(cards.gameObject.activeSelf, Is.True);
        Assert.That(cards.ChooseEnabled, Is.False);
        var cells = _tree.GetComponentsInChildren<TreeNodeButton>().Where(c => c.IsShown).ToArray();
        Assert.That(cells, Has.Length.EqualTo(3));
        Assert.That(_catalog.TryGetTreeFor(_run.State.CharacterId, out var tree), Is.True);
        var card = _tree.GetComponentInChildren<TreeDetailCard>();
        var art = new HashSet<Sprite>();
        foreach (SkillBranchSpec branch in tree.Branches)
        {
            ContentId root = branch.Tier(1).Single();
            var cell = cells.Single(c => c.Node == root);
            Sprite icon = _icons.For(root);
            Assert.That(icon, Is.Not.Null);
            Assert.That(art.Add(icon), Is.True);
            Assert.That(Read<Image>(cell, "_icon").sprite, Is.SameAs(icon));
            Assert.That(cell.RankCount, Is.EqualTo(3));
            Assert.That(cell.HasCyanEdge, Is.EqualTo(root == Crosswind));
            Assert.That(((RectTransform)cell.transform).rect.width, Is.GreaterThanOrEqualTo(48f));
            Click(cell, "_button");
            for (int rank = 0; rank <= 3; rank++)
            {
                Assert.That(_tree.Selected, Is.EqualTo(root));
                Assert.That(cell.FilledPips, Is.EqualTo(rank));
                Assert.That(card.TitleText, Is.EqualTo(_text.Get(branch.NameKey)));
                Assert.That(card.LevelText, Is.EqualTo(Rank(rank)));
                Assert.That(Read<TMP_Text>(card, "_kind").text,
                    Is.EqualTo(_text.Get(new LocKey(root == Crosswind ? "ui.tree.active" : "ui.tree.passive"))));
                Assert.That(card.LearnInteractable, Is.EqualTo(rank < 3));
                if (rank > 0)
                    Assert.That(card.DescriptionText, Does.Contain(Effect(branch, rank)));
                var label = Read<TMP_Text>(card, "_description");
                var scroll = label.GetComponentInParent<ScrollRect>();
                Assert.That(scroll.viewport.rect.height, Is.Positive);
                Assert.That(scroll.content.rect.height, Is.GreaterThanOrEqualTo(label.rectTransform.rect.height - 0.1f));
                // The path cards share the compact layout. Only the comparison can scroll.
                Assert.That(scroll.enabled, Is.EqualTo(label.rectTransform.rect.height > scroll.viewport.rect.height), card.DescriptionText);
                if (rank == 3)
                    break;
                ContentId next = branch.Tier(rank + 1).Single();
                Assert.That(card.DescriptionText, Does.Contain(Effect(branch, rank + 1)));
                Assert.That(_icons.For(next), Is.SameAs(icon));
                Click(card, "_learn");
                Assert.That(_run.State.TakenNodeIds.Last(), Is.EqualTo(next));
            }
        }
        Assert.That(_run.SkillPoints, Is.Zero);
        Assert.That(_run.State.PathId, Is.EqualTo(default(ContentId)));
        Click(_tree, "_close");
        Assert.That(_pause.IsPaused, Is.EqualTo(menu));
        if (menu)
        {
            Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
            Click(_menu, "_resume");
        }
        Assert.That(_pause.IsPaused, Is.False);
    }

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void Skills_OneToggleTracksLiveRankCooldownTriggerAndRestoredMode(string locale)
    {
        Start(locale);
        _catalog.TryGetTreeFor(_run.State.CharacterId, out var tree);
        for (int rank = 1; rank <= 3; rank++)
        {
            foreach (var branch in tree.Branches)
                _run.TakeNode(branch.Tier(rank).Single());
            Click(_menu, "_icon");
            Click(_menu, "_skills");
            var row = _skills.GetComponentsInChildren<SkillRow>().Single();
            Assert.That(row.SkillId, Is.EqualTo(Crosswind));
            Assert.That(Read<Image>(row, "_icon").sprite, Is.SameAs(_icons.For(Crosswind)));
            Assert.That(Read<TMP_Text>(row, "_name").text, Does.Contain(Rank(rank)));
            Assert.That(Read<TMP_Text>(row, "_cooldown").text,
                Is.EqualTo(_text.Format(new LocKey("ui.skills.cooldown"), rank == 3 ? 6f : 8f)));
            Assert.That(Read<TMP_Text>(row, "_trigger").text,
                Is.EqualTo(_text.Format(new LocKey("trigger.groupOrBoss"), 3)));
            var toggle = row.GetComponentInChildren<Toggle>();
            bool auto = rank == 2;
            Assert.That(toggle.isOn, Is.EqualTo(!auto));
            toggle.isOn = auto;
            Click(_skills, "_close");
            Click(_menu, "_resume");
            _recorder.Take(_run.State, 1);
            var saved = _checkpoint;
            _run.End();
            _run.Start(new RunConfig(saved.ModeId, saved.CharacterId, saved.Seed, 1, SpawnPlan.Empty, saved));
            _arc.Refresh();
            Assert.That(_arc.Actives.Single().AutoBadge, Is.EqualTo(auto));
            Assert.That(_run.State.IsAutoCast(Crosswind), Is.EqualTo(auto));
            Assert.That(_run.State.ManualSlotAt(0), Is.EqualTo(auto ? default : Crosswind));
        }
    }

    [TestCase(1, true)]
    [TestCase(2, false)]
    [TestCase(3, true)]
    [TestCase(3, false)]
    public void HeldPressOnlyToggles_TapCastsOnceAgainstLoneTarget(int rank, bool auto)
    {
        Start("English");
        var button = _arc.Actives.Single();
        var events = new GameObject("Pointer", typeof(EventSystem));
        _instances.Add(events);
        var finger = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 4 };
        button.OnPointerDown(finger);
        button.OnPointerUp(finger);
        _input.Poll();
        Assert.That(button.IsLocked, Is.True);
        Assert.That(_casts, Is.Empty);

        _catalog.TryGetTreeFor(_run.State.CharacterId, out var tree);
        for (int tier = 1; tier <= rank; tier++)
            _run.TakeNode(tree.Branches[0].Tier(tier).Single());
        _run.SetAutoCast(Crosswind, !auto);
        _arc.Refresh();
        button.OnPointerDown(finger);
        button.StepHold(Time.unscaledTime + SkillArcInput.LongPressSeconds + 0.01f);
        button.StepHold(Time.unscaledTime + 1f);
        button.OnPointerUp(finger);
        _input.Poll();
        _arc.Refresh();
        Assert.That(button.AutoBadge, Is.EqualTo(auto));
        Assert.That(button.ReadyGlow, Is.True);
        Assert.That(_casts, Is.Empty);
        for (int i = 0; i < 2; i++)
        {
            button.OnPointerDown(finger);
            button.OnPointerUp(finger);
            _input.Poll();
            _arc.Refresh();
        }
        Assert.That(_casts.Single().SkillId, Is.EqualTo(Crosswind));
        Assert.That(_casts.Single().WasAuto, Is.False);
        Assert.That(button.Sweep, Is.EqualTo(1f));
        Assert.That(button.Seconds, Is.EqualTo(rank == 3 ? "6" : "8"));
        Assert.That(_run.State.MovementSkillCooldownFraction, Is.Zero);
    }

    [Test]
    public void Mirror_MovesGlideAndCrosswindTogetherAndKeepsPassivesUntappable()
    {
        Start("English");
        _catalog.TryGetTreeFor(_run.State.CharacterId, out var tree);
        foreach (var branch in tree.Branches)
            for (int tier = 1; tier <= 3; tier++)
                _run.TakeNode(branch.Tier(tier).Single());
        _arc.Refresh();
        Assert.That(_arc.Actives.Single().Id, Is.EqualTo(Crosswind));
        Assert.That(_arc.Passives.Select(b => b.Id), Is.EqualTo(tree.Branches.Skip(1).Select(b => b.Tier(1).Single())));
        Assert.That(_arc.Passives.SelectMany(b => b.GetComponentsInChildren<Graphic>(true)).Any(g => g.raycastTarget), Is.False);
        var icons = _arc.Actives.Concat(_arc.Passives).ToArray();
        foreach (var button in icons)
            Assert.That(Read<Image>(button, "_icon").sprite, Is.SameAs(_icons.For(button.Id)));
        Sprite glide = Read<Image>(_glide, "_icon").sprite;
        Assert.That(glide.name, Is.EqualTo("Icon_WindGlide"));
        Assert.That(icons.Any(b => _icons.For(b.Id) == glide), Is.False);
        var rects = icons.Select(b => (RectTransform)b.transform).Append((RectTransform)_glide.transform).ToArray();
        var positions = rects.Select(r => r.anchoredPosition).ToArray();
        Write(_arc, "_leftHanded", true);
        _arc.Refresh();
        for (int i = 0; i < rects.Length; i++)
        {
            Assert.That(rects[i].anchorMin.x, Is.Zero);
            Vector2 expected = new(-positions[i].x, positions[i].y);
            Assert.That(Vector2.Distance(rects[i].anchoredPosition, expected), Is.LessThan(0.001f));
        }
        Assert.That(((RectTransform)_hud.GetComponentInChildren<FloatingStick>().transform).anchorMax.x, Is.EqualTo(1f));
        AllocationAssert.None(_arc.Refresh, iterations: 1000);
    }

    private void Start(string locale)
    {
        _boot = Boot();
        _catalog = _boot.Resolve<ContentCatalog>();
        _icons = _boot.Resolve<SkillIconBook>();
        var looks = _boot.Resolve<CharacterLookBook>();
        var english = Load<LocalizationTable>("Data/Localisation/English.asset");
        var table = Load<LocalizationTable>($"Data/Localisation/{locale}.asset");
        _text = new TableLocalizer(new[] { english, table }.Distinct().ToArray(), table.Locale);
        _hub = new DomainEventHub();
        _hub.Subscribe<SkillCast>(cast => _casts.Add(cast));
        _hub.Subscribe<RunSnapshotTaken>(taken => _checkpoint = taken.Snapshot);
        var random = new SeededRandom(7);
        var instant = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000L);
        _recorder = new RunRecorder(random, new FixedClock(instant), _hub);
        _run = new RunSession(_catalog, random, _hub, new RecordingIntents(), _recorder, 64, 28, 8);
        var hero = new ContentId("character.dervish");
        var mode = new ContentId("mode.jungle");
        var snapshot = new RunSnapshot(RunSnapshot.CurrentVersion, mode, hero, 7, 1,
            random.Capture(), 100f, 0f, 0f, instant, 10, 0f, 9,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        var target = Point.UnitZ * 4f;
        var plan = new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.bullfrog"), target) });
        _run.Start(new RunConfig(mode, hero, 7, 1, plan, snapshot));
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { target } };
        world.AddEnemy() = new EnemySense { Id = 1, Position = target, HasLineOfSight = true };
        _run.Tick(world);

        _pause = new RunPause();
        _input = new SkillArcInput(_run, _run, pause: _pause);
        GameObject hud = Prefab("Hud");
        _hud = hud.GetComponentInChildren<HudPresenter>(true);
        _glide = hud.GetComponentInChildren<SkillButton>(true);
        _arc = hud.GetComponentInChildren<SkillArc>(true);
        _tree = Prefab("TreeView").GetComponent<TreeViewPresenter>();
        _menu = Prefab("Pause").GetComponent<PausePresenter>();
        _skills = Prefab("Skills").GetComponent<SkillsPresenter>();
        Write(_hud, "_treeScreen", _tree);
        Write(_menu, "_treeScreen", _tree);
        Write(_menu, "_skillsScreen", _skills);
        _hud.Construct(_hub, _run, _text);
        _glide.Construct(_run, looks);
        _arc.Construct(_run, _catalog, _icons, looks, _input, _text);
        _tree.Construct(_run, _run, _pause, _catalog, _text, _icons, looks);
        _tree.UsePixelsPerDp(1f);
        _skills.Construct(_run, _run, _hub, _catalog, _text, _icons);
        _menu.Construct(_run, _pause, _hub, new SceneLoader(), _text);
        foreach (var view in new Component[] { _tree, _menu, _skills, _glide, _arc })
            view.GetType().GetMethod("Start", Private).Invoke(view, null);
        _arc.Refresh();
    }

    private GameObject Prefab(string name)
    {
        var instance = UnityEngine.Object.Instantiate(Load<GameObject>($"Prefabs/UI/{name}.prefab"));
        _instances.Add(instance);
        var safe = (RectTransform)instance.GetComponentInChildren<SafeAreaFitter>(true).transform;
        safe.anchorMin = safe.anchorMax = Vector2.one * 0.5f;
        safe.sizeDelta = new Vector2(640f, 320f);
        instance.GetComponent<Canvas>().scaleFactor = 1f;
        return instance;
    }

    private string Effect(SkillBranchSpec branch, int rank) =>
        _text.Get(_catalog.Skill(branch.Tier(rank).Single()).DescriptionKey);
    private string Rank(int rank) => _text.Format(new LocKey("ui.tree.path.rank"), rank, 3);
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static T Read<T>(object target, string field) =>
        (T)target.GetType().GetField(field, Private).GetValue(target);
    private static void Write(object target, string field, object value) =>
        target.GetType().GetField(field, Private).SetValue(target, value);
    private static void Click(Component owner, string field) => Read<Button>(owner, field).onClick.Invoke();
}
