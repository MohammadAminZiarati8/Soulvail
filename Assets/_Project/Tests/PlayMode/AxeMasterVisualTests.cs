using System;
using System.Collections;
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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.PlayMode;

[Category("AxeMasterVisualLifecycle")]
[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class AxeMasterVisualTests
{
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Master = new("path.axe-master");
    private static readonly ContentId Pack = new("path.packleader");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Rhythm = new("status.battle-rhythm");
    private static readonly ContentId StormStatus = new("status.axe-storm");

    private BootScope _boot;
    private RunScope _scope;
    private RunSession _run;
    private PathLookView _look;
    private HurlView _greatAxe;
    private AxeView[] _pairPool;
    private TrailRenderer[] _streaks;
    private MeshRenderer[] _hands;
    private StatusRow _status;
    private PausePresenter _menu;
    private FloatingStick _stick;
    private PointerEventData _move;
    private float _timeScale;
    private float _captureDelta;
    private int _frameRate;

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        _captureDelta = Time.captureDeltaTime;
        _frameRate = Application.targetFrameRate;
        Time.captureDeltaTime = 1f / 60f;
        Application.targetFrameRate = -1;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ReleaseStick();
        Scene current = SceneManager.GetActiveScene();
        if (current.name == SceneLoader.Run || current.name == SceneLoader.Menu || current.name == SceneLoader.Boot)
        {
            Scene empty = SceneManager.CreateScene("Axe Master visuals teardown");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(current);
        }
        bool runDisposed = ReferenceEquals(_scope, null) || _scope.Container == null;
        if (_boot != null)
            Object.Destroy(_boot.gameObject);
        yield return null;
        Time.timeScale = _timeScale;
        Time.captureDeltaTime = _captureDelta;
        Application.targetFrameRate = _frameRate;
        _scope = null;
        Assert.That(runDisposed && _boot == null, Is.True, "Both run and persistent scopes were disposed.");
    }

    [UnityTest]
    public IEnumerator Wave_OverlappingEffectsFreezeAndReuseThenPackleaderStartsClean()
    {
        yield return Boot();
        var checkpoint = new RunSnapshot(RunSnapshot.CurrentVersion, Jungle, Beastmaster, 7, 24,
            new SeededRandom(7).Capture(), 187f, 0f, 0f, DateTimeOffset.UnixEpoch, 30, 0f, 29,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        yield return StartRun(checkpoint, Master, wide: false);
        Material edge = _look.Look.AxeEdge;
        Assert.That(VisibleHands(), Is.EqualTo(2));
        Assert.That(_hands.All(h => h.sharedMaterials.Contains(edge)), Is.True);

        yield return WaitFor(() => ActiveAxes().Length == 2, 800, "first ordinary pair");
        Assert.That(ActiveAxes().Select(a => a.transform.GetChild(0).localScale), Is.All.EqualTo(Vector3.one));
        Assert.That(VisibleHands(), Is.Zero);
        yield return WaitFor(() => _run.State.InFlightAxes.ToArray().Any(a => a.Pass == AxePass.Hover),
            180, "Long Arc hover");
        yield return CheckPause(ActiveAxes().Select(a => a.transform.GetChild(0)).ToArray());
        yield return WaitFor(() => _run.State.InFlightAxes.ToArray().Any(a => a.IsHeavy && a.Pass == AxePass.Out),
            1000, "cadence launches a heavy pair");
        Assert.That(ActiveAxes().Select(a => a.transform.GetChild(0).localScale.x), Is.All.EqualTo(1.4f));

        yield return WaitFor(() => StatusIndex(Rhythm) >= 0 && _run.State.EnemyCount > 0, 1000, "Rhythm stacks from a kill");
        _run.CastSkillNow(Storm);
        yield return WaitFor(() =>
        {
            if (_greatAxe.gameObject.activeSelf && StatusIndex(Rhythm) >= 0 && ActiveAxes().Length == 2)
                return true;
            _run.CastSkillNow(Hurl);
            return false;
        }, 600, "the great axe overlaps two ordinary flights and Rhythm");
        Assert.That(_run.State.AxeStorm.Active, Is.True);
        Assert.That(ActiveAxes().All(a => a.transform.position != _greatAxe.transform.position), Is.True);
        Assert.That(_greatAxe.transform.GetChild(0).localScale.x,
            Is.GreaterThan(ActiveAxes().Max(a => a.transform.GetChild(0).localScale.x)));
        Assert.That(_status.Icon(StatusIndex(Rhythm)).sprite.name, Is.EqualTo("Icon_BattleRhythm"));
        Assert.That(_status.Icon(StatusIndex(StormStatus)).sprite.name, Is.EqualTo("Icon_AxeStorm"));
        yield return CheckPause(ActiveAxes().Select(a => a.transform.GetChild(0)).Append(_greatAxe.transform.GetChild(0)).ToArray());

        Vector3 beforeSpin = _look.transform.position;
        StartStick();
        _run.CastSkillNow(Whirl);
        yield return WaitFor(() => _run.State.WhirlingAxes.ElapsedSeconds > 0.2f &&
            Vector3.Distance(_look.transform.position, beforeSpin) > 0.15f,
            90, "moving Whirling Axes");
        Assert.That(ActiveAxes(), Is.Empty);
        Assert.That(VisibleHands(), Is.EqualTo(2));
        Vector3 centre = (_streaks[0].transform.position + _streaks[1].transform.position) / 2f;
        Assert.That(Vector3.Distance(centre, _look.transform.position + 0.7f * Vector3.up), Is.LessThan(0.08f));
        yield return CheckPause(_streaks.Select(t => t.transform).ToArray());
        ReleaseStick();
        yield return WaitFor(() => !_run.State.WhirlingAxes.IsActive && !_greatAxe.gameObject.activeSelf &&
            !_run.State.AxeStorm.Active, 600, "the spin, Hurl and Storm independently finish");
        // The animator clears the Storm trails in LateUpdate after the core tick ends Storm.
        yield return null;
        Assert.That(_streaks.All(t => !t.emitting && t.positionCount == 0), Is.True);
        Assert.That(_greatAxe.GetComponentInChildren<LineRenderer>(true).enabled, Is.False);
        Assert.That(_greatAxe.GetComponentInChildren<TrailRenderer>(true).positionCount, Is.Zero);
        yield return WaitFor(() => ActiveAxes().Length == 2, 800, "a pair reuses the pool after recall");
        Assert.That(VisibleHands(), Is.Zero);
        Assert.That(All<AxeView>(), Is.EquivalentTo(_pairPool));
        Assert.That(All<HurlView>(), Is.EqualTo(new[] { _greatAxe }));

        RunScope firstRun = _scope;
        var hub = firstRun.Container.Resolve<DomainEventHub>();
        AxeView[] firstPool = _pairPool;
        HurlView firstHurl = _greatAxe;
        _run.End();
        yield return StartRun(checkpoint, Pack, wide: true);
        Assert.That(firstRun.Container, Is.Null);
        Assert.That(firstPool.All(a => a == null) && firstHurl == null, Is.True);
        Assert.That(hub.SubscriberCount<AxeThrown>(), Is.Zero);
        Assert.That(hub.SubscriberCount<HurlPulsed>(), Is.Zero);
        Assert.That(_look.Look.HasAxeEdge, Is.False);
        Assert.That(_hands.All(h => !h.sharedMaterials.Contains(edge)), Is.True);
        yield return WaitFor(() => ActiveAxes().Length == 2, 800, "Packleader throws his own unedged pair");
        Assert.That(ActiveAxes().All(a => a.GetComponent<TrailRenderer>().emitting), Is.True);
        Assert.That(_streaks.All(t => !t.emitting), Is.True);
    }

    [UnityTest]
    public IEnumerator Gravemaw_TestStartShowsProtectedWindowWithBossBarHoundAndBondBarrier()
    {
        yield return Boot();
        var catalog = _boot.Container.Resolve<ContentCatalog>();
        var checkpoint = new TestStart(catalog).At(Jungle, Beastmaster, 7, new SeededRandom(7).Capture(), 25);
        yield return StartRun(checkpoint, Master, wide: true);
        var bossBar = All<BossBarView>().Single();
        yield return WaitFor(() => All<GravemawView>().Any(v => v.gameObject.activeInHierarchy && v.IsBuried && v.RingCount > 0),
            1200, "Gravemaw's protected burrow with a ground warning");
        Assert.That(bossBar.IsShown, Is.True);
        Assert.That(bossBar.SegmentCount, Is.GreaterThan(1));
        Assert.That(All<PetView>().Any(v => v.Id == 1 && v.gameObject.activeInHierarchy), Is.True);
        Assert.That(_run.State.PetHealthFraction(1), Is.GreaterThan(0f));
        _run.MovementSkill();
        _run.CastSkillNow(Storm);
        yield return WaitFor(() => All<BondBarrierView>().Any(v => v.IsUp) && _run.State.AxeStorm.Active,
            60, "Wild Swap's Bond Barrier overlaps Storm");
        Assert.That(_run.State.PlayerGrantedShield, Is.Positive);
        yield return WaitFor(() => All<GravemawView>().Any(v => v.IsBuried && v.RingCount > 0),
            900, "protected warning with HUD in view");
        yield return WaitFor(() => All<GravemawView>().Any(v => v.IsMawLit && v.IsModelShown),
            1200, "Gravemaw exposes the lit maw");
    }

    private IEnumerator Boot()
    {
        _boot = (BootScope)VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        Assert.That(_boot, Is.Not.Null);
        SceneManager.LoadScene(SceneLoader.Boot);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneLoader.Menu, 600, "Boot opens Menu");
    }

    private IEnumerator StartRun(RunSnapshot checkpoint, ContentId path, bool wide)
    {
        var profile = _boot.Container.Resolve<ProfileStore>();
        Assert.That(profile.Update(p => p.WithUnlocked(new[] { Beastmaster })).Result, Is.True);
        _boot.Container.Resolve<SavedRun>().Set(checkpoint);
        _boot.Container.Resolve<PendingRun>().Resume(checkpoint);
        var load = _boot.Container.Resolve<SceneLoader>().LoadAsync(SceneLoader.Run);
        yield return WaitFor(() => load.IsCompleted, 600, "run scene loads");
        load.GetAwaiter().GetResult();
        _scope = LifetimeScope.Find<RunScope>() as RunScope;
        _run = _scope.Container.Resolve<RunSession>();
        _menu = _scope.Container.Resolve<PausePresenter>();
        _status = _scope.Container.Resolve<StatusRow>();
        _look = All<PathLookView>().Single();
        _greatAxe = All<HurlView>().Single();
        _pairPool = All<AxeView>();
        _streaks = _look.GetComponentsInChildren<TrailRenderer>(true);
        _hands = _look.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "axe_1handed").ToArray();
        Assert.That(_pairPool, Has.Length.EqualTo(AxeSystem.Capacity));
        Assert.That(_streaks, Has.Length.EqualTo(2));
        Assert.That(_hands, Has.Length.EqualTo(2));
        yield return WaitFor(() => _run.IsRunning, 60, "the ticker starts the run");
        Assert.That(_look.Look, Is.Null);
        Assert.That(_run.State.Level, Is.EqualTo(30));
        Assert.That(_run.SkillPoints, Is.EqualTo(29));
        var hud = _scope.Container.Resolve<HudPresenter>();
        var fitter = hud.GetComponentInChildren<SafeAreaFitter>(true);
        if (fitter == null)
            fitter = _scope.Container.Resolve<SkillArc>().GetComponentInParent<SafeAreaFitter>();
        fitter.enabled = false;
        var safe = (RectTransform)fitter.transform;
        safe.anchorMin = wide ? new Vector2(0.03f, 0.06f) : new Vector2(0.09f, 0.09f);
        safe.anchorMax = wide ? new Vector2(0.91f, 0.96f) : new Vector2(0.98f, 0.93f);
        Canvas.ForceUpdateCanvases();

        Click(hud, "_starButton");
        _run.ChoosePath(path);
        var catalog = _boot.Container.Resolve<ContentCatalog>();
        foreach (var row in catalog.Path(path).Skills)
        {
            for (int rank = 1; rank <= row.Ranks.TierCount; rank++)
                _run.TakeNode(row.Ranks.Tier(rank).Single());
        }
        if (path == Master)
        {
            Assert.That(catalog.TryGetTreeFor(Beastmaster, out SkillTreeSpec tree), Is.True);
            foreach (var branch in tree.Branches)
            {
                for (int tier = 1; tier <= branch.TierCount; tier++)
                    _run.TakeNode(branch.Tier(tier).Single());
            }
            foreach (var skill in new[] { Hurl, Whirl, Storm, new ContentId("skill.beastmaster.pounce") })
                _run.SetAutoCast(skill, false);
            Assert.That(_run.SkillPoints, Is.Zero);
        }
        Click(_scope.Container.Resolve<TreeViewPresenter>(), "_close");
        yield return null;
    }

    private IEnumerator CheckPause(Transform[] rendered)
    {
        float time = _run.State.Time;
        var axes = _run.State.InFlightAxes.ToArray();
        var hurl = _run.State.HurlFlight;
        var whirl = _run.State.WhirlingAxes;
        StatusEntry[] statuses = ReadStatuses();
        var pause = _scope.Container.Resolve<RunPause>();
        Click(_menu, "_icon");
        Assert.That(pause.Holder, Is.EqualTo(PauseReason.Menu));
        Assert.That(Time.timeScale, Is.Zero);
        // The views can finish presenting the last simulated step in this frame's LateUpdate.
        yield return null;
        var poses = rendered.Select(t => (t.position, t.rotation, t.localScale)).ToArray();
        for (int frame = 0; frame < 5; frame++)
            yield return null;
        Assert.That(_run.State.Time, Is.EqualTo(time));
        Assert.That(_run.State.InFlightAxes.ToArray(), Is.EqualTo(axes));
        Assert.That(_run.State.HurlFlight, Is.EqualTo(hurl));
        Assert.That(_run.State.WhirlingAxes, Is.EqualTo(whirl));
        Assert.That(ReadStatuses(), Is.EqualTo(statuses));
        Assert.That(rendered.Select(t => (t.position, t.rotation, t.localScale)), Is.EqualTo(poses));
        Click(_menu, "_resume");
        yield return WaitFor(() => _run.State.Time > time, 30, "Resume advances the same run");
    }

    private void StartStick()
    {
        _stick = _scope.Container.Resolve<HudPresenter>().GetComponentInChildren<FloatingStick>();
        _move = new PointerEventData(EventSystem.current) { pointerId = 7 };
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, _stick.transform.Find("Base").position);
        _move.position = centre;
        _stick.OnPointerDown(_move);
        _move.position += Vector2.up * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        _stick.OnDrag(_move);
    }

    private void ReleaseStick()
    {
        if (_stick != null && _move != null)
            _stick.OnPointerUp(_move);
        _move = null;
    }

    private AxeView[] ActiveAxes() => _pairPool.Where(a => a.gameObject.activeInHierarchy).ToArray();

    private int VisibleHands() => _hands.Count(h => h.gameObject.activeInHierarchy);

    private StatusEntry[] ReadStatuses() =>
        Enumerable.Range(0, _run.State.StatusCount).Select(_run.State.StatusAt).ToArray();

    private int StatusIndex(ContentId id)
    {
        for (int index = 0; index < _run.State.StatusCount; index++)
        {
            if (_run.State.StatusAt(index).Id == id)
                return index;
        }
        return -1;
    }

    private static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    private static IEnumerator WaitFor(Func<bool> ready, int limit, string condition)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        for (int frame = 0; frame < limit && Time.realtimeSinceStartup < deadline; frame++)
        {
            if (ready())
                yield break;
            yield return null;
        }
        Assert.Fail($"Timed out waiting for {condition}.");
    }

    private static void Click(Component owner, string field)
    {
        var button = (Button)owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        Assert.That(button.interactable, Is.True, field);
        button.onClick.Invoke();
    }
}
