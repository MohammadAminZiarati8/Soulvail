using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Composition;

public sealed class AxeMasterResumeTests
{
    private static readonly ContentId AxeMaster = new("path.axe-master");
    private static readonly ContentId Packleader = new("path.packleader");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly ContentId Pounce = new("skill.beastmaster.pounce");
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private IObjectResolver _boot;
    private IScopedObjectResolver _scope;
    private Object _timeManager;
    private string _cleanTimeSettings;
    private string _directory;
    private LocalJsonSaveStore _disk;
    private SavedRun _saved;
    private PendingRun _pending;
    private RunSession _run;
    private WorldSnapshot _world;
    private IntentBuffer _intents;
    private GameObject _root, _body;
    private PathLookView _look;
    private BeastmasterAnimatorView _view;
    private AxeViews _pool;
    private SkillArc _arc;
    private StatusRow _row;
    private PausePresenter _pause;
    private Loader _loader;
    private readonly List<int> _spawns = new();
    private int _choices, _writes, _deaths, _catches, _hits, _payouts;
    private RunState State => _run.State;

    [SetUp]
    public void SetUp()
    {
        // RunPause writes Time.timeScale in EditMode. Unity marks the settings dirty even
        // when Resume restores the same value. Preserve any edits made before this case.
        _timeManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset").Single();
        _cleanTimeSettings = EditorUtility.IsDirty(_timeManager) ? null : EditorJsonUtility.ToJson(_timeManager);
        _boot = Boot();
        string prefix = Environment.GetEnvironmentVariable("AMH_NAME_PREFIX") ?? "soulvail";
        _directory = Path.Combine(Path.GetTempPath(), prefix + "-axe-resume-" + Guid.NewGuid().ToString("N"));
        _saved = new SavedRun();
        _pending = new PendingRun();
        _loader = new Loader();
        _choices = _writes = _deaths = _catches = _hits = _payouts = 0;

        // Bank all points in the small scripted opening room so the last contact is deterministic.
        _pending.Resume(new RunSnapshot(RunSnapshot.CurrentVersion, new ContentId("mode.jungle"),
            new ContentId("character.beastmaster"), 7, 1, new SeededRandom(7).Capture(), 73f, 0f, 120f,
            DateTimeOffset.UnixEpoch, 30, 0f, 29, Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots],
            default, Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>()));
        Start();
    }

    private void Start()
    {
        // Keep the checkpoint we just read intact. Each resumed scope writes its opening
        // snapshot in a fresh directory, avoiding a Windows replace on the just-read file.
        _disk = new LocalJsonSaveStore(Path.Combine(_directory, _writes.ToString()));
        _scope = _boot.CreateScope(builder =>
        {
            RunInstaller.Install(builder);
            builder.RegisterInstance<ISaveStore>(_disk);
            builder.RegisterInstance(_saved);
            builder.RegisterInstance(_pending);
        });
        Assert.That(_scope.Resolve<ISaveStore>(), Is.SameAs(_disk));
        _scope.Resolve<SaveWriter>();
        _run = _scope.Resolve<RunSession>();
        _world = _scope.Resolve<WorldSnapshot>();
        _intents = _scope.Resolve<IntentBuffer>();
        _spawns.Clear();
        var hub = _scope.Resolve<DomainEventHub>();
        hub.Subscribe<EnemySpawned>(e => _spawns.Add(e.Id));
        hub.Subscribe<EnemyDied>(_ => _deaths++);
        hub.Subscribe<EnemyDamaged>(_ => _hits++);
        hub.Subscribe<ShardsAwarded>(_ => _payouts++);
        hub.Subscribe<AxeCaught>(_ => _catches++);
        hub.Subscribe<PathChosen>(_ => _choices++);
        hub.Subscribe<RunSnapshotTaken>(_ => _writes++);

        var catalog = _boot.Resolve<ContentCatalog>();
        var text = _boot.Resolve<ILocalizer>();
        _root = new GameObject("Resume");
        _body = Object.Instantiate(Load<CharacterDefinition>("Data/Characters/Beastmaster.asset").ToLook().Body, _root.transform);
        var animator = _body.GetComponent<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Rebind();
        animator.Update(0f);
        _view = _body.GetComponent<BeastmasterAnimatorView>();
        Invoke(_view, "Awake");
        _view.Construct(hub, catalog);
        _body.GetComponent<AxeSpinView>().Construct(_run);
        _pool = new AxeViews(hub, Load<AxeView>("Prefabs/Projectiles/Axe.prefab"), _root.transform,
            () => State.InFlightAxes, () => State.HurlFlight);
        _look = _body.GetComponent<PathLookView>();
        _look.Construct(hub, _run, null, axes: _pool);
        var hud = Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab"), _root.transform);
        _arc = hud.GetComponentInChildren<SkillArc>(true);
        _arc.Construct(_run, catalog, _boot.Resolve<SkillIconBook>(), _boot.Resolve<CharacterLookBook>(),
            _scope.Resolve<SkillArcInput>(), text);
        _row = hud.GetComponentInChildren<StatusRow>(true);
        _row.Construct(_run, text);
        _pause = Object.Instantiate(Load<GameObject>("Prefabs/UI/Pause.prefab"), _root.transform)
            .GetComponent<PausePresenter>();
        _pause.Construct(_run, _scope.Resolve<RunPause>(), hub, _loader, text);

        RunSnapshot start = _pending.Snapshot.Value;
        hub.Subscribe<RunStarted>(_ =>
        {
            Assert.That(State.TakenNodeIds, Is.EqualTo(start.TakenNodeIds));
            Assert.That(State.ManualSkillIds, Is.EqualTo(start.ManualSkillIds));
            Assert.That(State.SkillPoints, Is.EqualTo(start.PendingLevelUps));
            Assert.That(State.Level, Is.EqualTo(start.Level));
            Assert.That(State.Xp, Is.EqualTo(start.Xp));
            Assert.That(State.Time, Is.EqualTo(start.RunTime));
            Assert.That(State.PlayerHp, Is.EqualTo(start.PlayerHp).Within(0.001f));
            Assert.That(State.Essence, Is.EqualTo(start.Economy.Essence));
            Assert.That(_look.IsShimmering, Is.False);
        });
        _run.Start(new RunConfig(start.ModeId, start.CharacterId, start.Seed, start.StageIndex, SpawnPlan.Empty, start));
        _pending.Clear();
        Draw(0f);
        AssertClean();
    }

    [TearDown]
    public void TearDown()
    {
        CloseRun();
        _boot?.Dispose();
        if (_cleanTimeSettings != null && EditorJsonUtility.ToJson(_timeManager) == _cleanTimeSettings)
            EditorUtility.ClearDirty(_timeManager);
        if (Directory.Exists(_directory))
        {
            // A failed replacement can leave run.json.tmp next to the checkpoint.
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void CloseRun()
    {
        _run?.End();
        Object.DestroyImmediate(_root);
        _pool?.Dispose();
        _scope?.Dispose();
    }

    [TestCase(false, TestName = "BaseOnly_ContinueKeepsBaseAndReopensSelection")]
    [TestCase(true, TestName = "ChoiceOnly_ExclusiveThroughGate_ReopensOnContinue")]
    public void Unranked(bool choose)
    {
        if (choose)
            _run.ChoosePath(AxeMaster);
        else
            _run.TakeNode(new ContentId("skill.beastmaster.heavy-edge"));

        GatherWave();
        CrossGate();
        Assert.That(State.IsPathChoiceOpen, Is.EqualTo(!choose));
        if (choose)
        {
            _run.ChoosePath(Packleader);
            Assert.That(State.PathId, Is.EqualTo(AxeMaster));
            AssertCyan();
        }

        QuitAndContinue();
        Assert.That(State.IsPathChoiceOpen, Is.True);
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(State.TakenNodeCount, Is.EqualTo(choose ? 0 : 1));
        Assert.That(_look.Look, Is.Null);
        _run.ChoosePath(Packleader);
        Assert.That(State.PathId, Is.EqualTo(Packleader));
    }

    [Test]
    public void FirstRankAlone_RestoresPathAndOneMetreOfRange()
    {
        _run.ChoosePath(AxeMaster);
        _run.TakeNode(new ContentId("skill.axe-master.long-arc"));
        GatherWave();
        CrossGate();
        QuitAndContinue();
        Assert.That(State.PathId, Is.EqualTo(AxeMaster));
        Assert.That(State.IsPathChoiceOpen, Is.False);
        Assert.That(State.SkillPoints, Is.EqualTo(28));
        Assert.That(State.OwnedActiveCount, Is.Zero);
        AssertCyan();
        GatherWave(2);
        Launch();
        Assert.That(State.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(9f).Within(0.001f));
    }

    [Test]
    public void Ranked_QuitThenRepeatedContinue_RestoresOnceBeforeFirstFrame()
    {
        BeginAttacks(whirl: true);
        float maxHp = State.PlayerMaxHp;
        CrossGate();
        RunSnapshot checkpoint = _saved.Value;
        _run.SetAutoCast(Hurl, true);
        Assert.That(State.IsAutoCast(Hurl), Is.True);

        for (int attempt = 0; attempt < 2; attempt++)
        {
            // Play reads the live SavedRun after Quit. The second pass also exercises a disk reload.
            QuitAndContinue(reloadFromDisk: attempt == 1);
            Assert.That(_choices, Is.EqualTo(1));
            Assert.That(State.StageIndex, Is.EqualTo(2));
            Assert.That(State.PlayerMaxHp, Is.EqualTo(maxHp));
            Assert.That(State.SkillPoints, Is.EqualTo(3));
            Assert.That(State.TakenNodeIds, Is.EqualTo(checkpoint.TakenNodeIds));
            Assert.That(State.ManualSkillIds, Is.EqualTo(checkpoint.ManualSkillIds));
            Assert.That(State.Time, Is.EqualTo(checkpoint.RunTime));
            Assert.That(_saved.Value.Random, Is.EqualTo(checkpoint.Random));
            Assert.That(State.OwnedActiveCount, Is.EqualTo(4));
            Assert.That(Enumerable.Range(0, 4).Select(State.SkillCooldownSeconds), Is.EqualTo(new[] { 8f, 8f, 9f, 30f }));
            Assert.That(_arc.Actives.Select(b => b.Id), Is.EqualTo(new[] { Pounce, Hurl, Whirl, Storm }));
            Assert.That(_arc.Actives.All(b => b.ReadyGlow && !b.IsLocked), Is.True);
            Assert.That(_arc.Actives.Select(b => b.AutoBadge), Is.EqualTo(new[] { true, false, false, false }));
            _run.ChoosePath(Packleader);
            Assert.That(State.PathId, Is.EqualTo(AxeMaster));
            AssertCyan();

            var tree = OpenTree(_boot, _run, _scope.Resolve<RunPause>());
            try
            {
                PathSpec path = _boot.Resolve<ContentCatalog>().Path(AxeMaster);
                var ranks = tree.GetComponentsInChildren<TreeNodeButton>()
                    .Where(b => path.TryLocate(b.Node, out _, out _)).ToArray();
                Assert.That(ranks, Has.Length.EqualTo(6));
                Assert.That(ranks.Sum(b => b.FilledPips), Is.EqualTo(20));
            }
            finally
            {
                Object.DestroyImmediate(tree);
            }

            CheckFirstPair();
        }
    }

    [TestCase(false, TestName = "ClearDuringLongArcAndHurl_NoLateHoverOrCatch")]
    [TestCase(true, TestName = "ClearDuringWhirlAndHurl_HandsReleasedOnce")]
    public void InterruptedPassage(bool whirl)
    {
        BeginAttacks(whirl);
        bool earnedRhythm = false;
        using var onClear = _scope.Resolve<DomainEventHub>().Subscribe<StageCleared>(_ =>
        {
            earnedRhythm = Enumerable.Range(0, State.StatusCount)
                .Any(i => State.StatusAt(i).Id.Value == BattleRhythm.StatusKey);
            Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Spin));
            if (whirl)
                Assert.That(State.WhirlingAxes.IsActive, Is.True);
            else
                Assert.That(State.InFlightAxes[0].Pass, Is.EqualTo(AxePass.Hover));
        });
        CrossGate();
        Assert.That(earnedRhythm, Is.True);
        Assert.That(_catches, Is.EqualTo(whirl ? 2 : 0));
        Assert.That(State.PathId, Is.EqualTo(AxeMaster));
        Assert.That(State.SkillPoints, Is.EqualTo(3));
        Assert.That(State.ManualSkillIds, Is.EqualTo(_saved.Value.ManualSkillIds));
        Assert.That(State.IsSkillReady(3), Is.False);
        Assert.That(State.SkillCooldownFraction(3), Is.LessThan(1f));
        AssertCyan();
        CheckFirstPair();
    }

    private void CheckFirstPair()
    {
        GatherWave(2);
        Launch();
        Assert.That(State.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(10f).Within(0.001f));
        Assert.That(State.InFlightAxes[0].IsHeavy, Is.False);
        var flying = _root.GetComponentsInChildren<AxeView>();
        Assert.That(flying, Has.Length.EqualTo(2));
        foreach (var axe in flying)
            Assert.That(axe.GetComponentInChildren<MeshRenderer>().sharedMaterials[1], Is.SameAs(_look.Look.AxeEdge));

        // Swift Hands survives. Neither the old room's kill stacks nor Storm can speed this flight.
        Tick(0.1f);
        Assert.That(State.InFlightAxes[0].Position.Length(), Is.EqualTo(14f * 1.2f * 0.1f).Within(0.001f));
    }

    [TestCase(true, TestName = "PausedSpin_FrozenUntilResume_EndRetiresEverything")]
    [TestCase(false, TestName = "PausedHover_FrozenUntilResume_EndRetiresEverything")]
    public void PausedAttacks(bool whirl)
    {
        BeginAttacks(whirl);
        var rig = _body.transform.Find("Rig_Medium");
        var rotation = rig.localRotation;
        var hurl = _root.GetComponentInChildren<HurlView>();
        var blade = hurl.transform.GetChild(0);
        var angle = blade.localRotation;
        float time = State.Time;
        float cooldown = State.SkillCooldownFraction(3);
        float remaining = State.StatusAt(0).Remaining;
        var trails = _root.GetComponentsInChildren<TrailRenderer>().Where(t => t.emitting).ToArray();
        Assert.That(trails, Is.Not.Empty);
        var lengths = trails.Select(t => t.positionCount).ToArray();
        _pause.Open();
        Assert.That(Time.timeScale, Is.Zero);
        Draw(0f);
        Assert.That(trails.All(t => t.emitting), Is.True);
        Assert.That(trails.Select(t => t.positionCount), Is.EqualTo(lengths));
        Assert.That(rig.localRotation, Is.EqualTo(rotation));
        Assert.That(blade.localRotation, Is.EqualTo(angle));
        Assert.That(State.SkillCooldownFraction(3), Is.EqualTo(cooldown));
        Assert.That(State.StatusAt(0).Remaining, Is.EqualTo(remaining));
        Assert.That(State.Time, Is.EqualTo(time));
        Assert.That(_row.IsShown(0), Is.True);
        Assert.That(State.InFlightAxes.Length, Is.EqualTo(whirl ? 0 : 2));
        Assert.That(State.WhirlingAxes.IsActive, Is.EqualTo(whirl));
        _pause.Close();
        Tick(0.01f);
        Assert.That(blade.localRotation, Is.Not.EqualTo(angle));
        Assert.That(State.StatusAt(0).Remaining, Is.LessThan(remaining));
        _run.End();
        Draw(0f);
        AssertClean();
        Assert.That(_writes, Is.EqualTo(1));
        Assert.That(_payouts, Is.Zero);
    }

    private void BuyRanks()
    {
        foreach (string slug in new[] { "heavy-edge", "swift-hands", "thick-hide", "sharp-claws", "feral-bite", "pounce" })
            _run.TakeNode(new ContentId("skill.beastmaster." + slug));
        _run.ChoosePath(AxeMaster);
        Assert.That(_look.IsShimmering, Is.True);
        foreach (var rank in Load<PathDefinition>("Data/Paths/AxeMaster.asset").Skills.SelectMany(s => s.Ranks))
            _run.TakeNode(new ContentId(rank.Id));
        _run.SetAutoCast(Storm, false);
        _run.SetAutoCast(Hurl, false);
        _run.SetAutoCast(Whirl, false);
        Assert.That(State.SkillPoints, Is.EqualTo(3));
    }

    private void GatherWave(int count = 3)
    {
        _world.SpawnPoints = new[] { Point.UnitZ * 12f, Point.UnitX * 12f, -Point.UnitX * 12f };
        Tick(StageFlow.ArrivalTime);
        for (int i = 0; i < 160 && _spawns.Count < count; i++)
            Tick(0.1f);
        Assert.That(_spawns.Count, Is.EqualTo(count));
        foreach (int id in _spawns)
            _world.AddEnemy() = new EnemySense { Id = id, Position = Point.UnitZ * 4f, HasLineOfSight = true };
    }

    private void Launch()
    {
        for (int i = 0; i < 20 && State.InFlightAxes.IsEmpty; i++)
            Tick(0.025f);
        Assert.That(State.InFlightAxes.Length, Is.EqualTo(2));
    }

    private void BeginAttacks(bool whirl)
    {
        BuyRanks();
        GatherWave();
        Launch();
        _run.CastSkillNow(Storm);
        _run.CastSkillNow(Hurl);
        _world.TraceCover = (_, _) => Point.UnitZ * 4f;
        Tick(0.15f);
        Assert.That(State.InFlightAxes[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Spin));
        if (whirl)
        {
            _run.CastSkillNow(Whirl);
            _world.PlayerPosition = Point.UnitZ * 2.5f;
            Tick(0.05f);
            Assert.That(State.WhirlingAxes.IsActive, Is.True);
        }
        Assert.That(State.AxeStorm.Active, Is.True);
        Assert.That(_root.GetComponentInChildren<HurlView>(), Is.Not.Null);
        foreach (var trail in _root.GetComponentsInChildren<TrailRenderer>().Where(t => t.emitting))
            trail.AddPosition(Vector3.one);
    }

    private void CrossGate()
    {
        for (int i = 0; i < 200 && _writes == 1; i++)
            Tick(0.05f);
        Assert.That(_deaths, Is.EqualTo(3));
        Assert.That(_writes, Is.EqualTo(2));
        Assert.That(State.StageIndex, Is.EqualTo(1));
        Assert.That(_saved.Value.StageIndex, Is.EqualTo(2));
        Assert.That(_saved.Value.Random, Is.EqualTo(_scope.Resolve<IRandom>().Capture()));
        AssertClean();
        int hits = _hits;
        _world.Clear();
        _world.TraceCover = null;
        _spawns.Clear();
        _world.HasGate = true;
        _world.GatePosition = _world.PlayerPosition;
        Tick(StageFlow.ClearTime + 0.1f);
        Tick(0.05f);
        Tick(StageFlow.FadeTime + 0.1f);
        Assert.That(State.StageIndex, Is.EqualTo(2));
        _run.CastSkillNow(Whirl);
        Tick(0.02f);
        AssertClean();
        Assert.That(_hits, Is.EqualTo(hits));
        Assert.That(_deaths, Is.EqualTo(3));
        Assert.That(_payouts, Is.Zero);
        Assert.That(_writes, Is.EqualTo(2));
    }

    private void QuitAndContinue(bool reloadFromDisk = true)
    {
        int writes = _writes;
        var before = _saved.Value;
        _pause.Open();
        ((Button)typeof(PausePresenter).GetField("_quit", Private).GetValue(_pause)).onClick.Invoke();
        Assert.That(_loader.Scene, Is.EqualTo(SceneLoader.Menu));
        CloseRun();
        Assert.That(_writes, Is.EqualTo(writes));
        Assert.That(_saved.Value, Is.EqualTo(before));
        RunSnapshot disk = _disk.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(disk.StageIndex, Is.EqualTo(2));
        Assert.That(disk.TakenNodeIds, Is.EqualTo(before.TakenNodeIds));
        Assert.That(disk.ManualSkillIds, Is.EqualTo(before.ManualSkillIds));
        Assert.That(disk.Random, Is.EqualTo(before.Random));
        if (reloadFromDisk)
            _saved.Set(disk);

        var home = new GameObject("Home");
        home.SetActive(false);
        try
        {
            var menu = home.AddComponent<MenuPresenter>();
            var resume = new GameObject("Continue", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            resume.transform.SetParent(home.transform);
            var play = new GameObject("Play", typeof(RectTransform), typeof(Button));
            play.transform.SetParent(home.transform);
            var label = resume.gameObject.AddComponent<TextMeshProUGUI>();
            typeof(MenuPresenter).GetField("_descend", Private).SetValue(menu, play.GetComponent<Button>());
            typeof(MenuPresenter).GetField("_continue", Private).SetValue(menu, resume);
            typeof(MenuPresenter).GetField("_continueLabel", Private).SetValue(menu, label);
            typeof(MenuPresenter).GetField("_classSelect", Private).SetValue(menu, home.AddComponent<ClassSelectPresenter>());
            menu.Construct(_pending, _saved, _loader, _boot.Resolve<ILocalizer>());
            Invoke(menu, "OnEnable");
            Assert.That(resume.gameObject.activeSelf, Is.True);
            Assert.That(label.text, Does.Contain("2"));
            resume.onClick.Invoke();
            Assert.That(_loader.Scene, Is.EqualTo(SceneLoader.Run));
            Invoke(menu, "OnDisable");
        }
        finally
        {
            Object.DestroyImmediate(home);
        }
        Start();
    }

    private void AssertClean()
    {
        Assert.That(State.InFlightAxes.IsEmpty, Is.True);
        Assert.That(State.AxesInHand, Is.EqualTo(2));
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(State.WhirlingAxes.IsActive || State.AxeStorm.Active, Is.False);
        Assert.That(State.StatusCount, Is.Zero);
        Assert.That(Enumerable.Range(0, StatusBoard.Capacity).Any(_row.IsShown), Is.False);
        Assert.That(_root.GetComponentsInChildren<AxeView>(), Is.Empty);
        Assert.That(_root.GetComponentInChildren<HurlView>(), Is.Null);
        Assert.That(_body.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "axe_1handed"), Is.EqualTo(2));
        foreach (var trail in _root.GetComponentsInChildren<TrailRenderer>(true))
        {
            Assert.That(trail.emitting, Is.False);
            Assert.That(trail.positionCount, Is.Zero);
        }
    }

    private void AssertCyan()
    {
        Assert.That(_look.IsShimmering, Is.False);
        Assert.That(_look.Look, Is.SameAs(Load<PathLook>("Data/Paths/AxeMasterLook.asset")));
        foreach (var hand in _body.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "axe_1handed"))
            Assert.That(hand.sharedMaterials[1], Is.SameAs(_look.Look.AxeEdge));
    }

    private void Tick(float dt)
    {
        _intents.Clear();
        _world.Dt = dt;
        _run.Tick(_world);
        Draw(dt);
    }

    private void Draw(float dt)
    {
        _look.Step(dt);
        Invoke(_view, "Update");
        _body.GetComponent<Animator>().Update(dt);
        Invoke(_view, "LateUpdate");
        _pool.Draw(dt);
        _arc.Refresh();
        Invoke(_row, "Update");
    }

    private static void Invoke(Component target, string name) =>
        target.GetType().GetMethod(name, Private).Invoke(target, null);

    private sealed class Loader : SceneLoader
    {
        public string Scene { get; private set; }

        public override Task LoadAsync(string sceneName)
        {
            Scene = sceneName;
            return Task.CompletedTask;
        }
    }
}
