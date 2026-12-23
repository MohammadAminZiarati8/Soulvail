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
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Presentation;

public abstract class DervishUiFixture
{
    protected static readonly ContentId Crosswind = new("skill.dervish.crosswind");
    protected readonly List<GameObject> _instances = new();
    protected readonly List<SkillCast> _casts = new();
    protected IObjectResolver _boot;
    protected DomainEventHub _hub;
    protected RunSession _run;
    protected RunRecorder _recorder;
    protected RunSnapshot _checkpoint;
    protected RunPause _pause;
    protected ContentCatalog _catalog;
    protected ILocalizer _text;
    protected SkillIconBook _icons;
    protected HudPresenter _hud;
    protected SkillArc _arc;
    protected SkillArcInput _input;
    protected SkillButton _glide;
    protected TreeViewPresenter _tree;
    protected PausePresenter _menu;
    protected SkillsPresenter _skills;
    protected float _timeScale;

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

    protected void Start(string locale, int level = 10)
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
            random.Capture(), 100f, 0f, 0f, instant, level, 0f, level - 1,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        var target = Point.UnitZ * 2f;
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

    protected GameObject Prefab(string name)
    {
        var instance = UnityEngine.Object.Instantiate(Load<GameObject>($"Prefabs/UI/{name}.prefab"));
        _instances.Add(instance);
        var safe = (RectTransform)instance.GetComponentInChildren<SafeAreaFitter>(true).transform;
        safe.anchorMin = safe.anchorMax = Vector2.one * 0.5f;
        safe.sizeDelta = new Vector2(640f, 320f);
        instance.GetComponent<Canvas>().scaleFactor = 1f;
        return instance;
    }

    protected const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    protected static T Read<T>(object target, string field) =>
        (T)target.GetType().GetField(field, Private).GetValue(target);
    protected static void Write(object target, string field, object value) =>
        target.GetType().GetField(field, Private).SetValue(target, value);
    protected static void Click(Component owner, string field) => Read<Button>(owner, field).onClick.Invoke();
}
