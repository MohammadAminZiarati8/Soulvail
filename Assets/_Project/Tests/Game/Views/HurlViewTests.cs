using System;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

[Category("AxeMasterLook")]
public sealed class HurlViewTests
{
    private GameObject _parent;
    private DomainEventHub _hub;
    private PlayerStats _stats;
    private AxeSystem _axes;
    private HurlSystem _hurl;
    private HurlHandler _cast;
    private AxeViews _views;
    private HurlView _view;
    private Transform _pivot;
    private TrailRenderer _trail;
    private LineRenderer _rim;
    private PathLook _look;
    private bool _missingState;

    [SetUp]
    public void SetUp()
    {
        _missingState = false;
        _parent = new GameObject("Hurl test");
        _hub = new DomainEventHub();
        var hero = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset").ToSpec();
        var frog = Load<EnemyDefinition>("Data/Enemies/Frog.asset").ToSpec();
        var jungle = Load<ModeDefinition>("Data/Modes/Jungle.asset").ToSpec();
        var enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { frog }), _hub,
            new FixedRandom(), new DepthScaling(jungle.Scaling), 8);
        enemies.Spawn(frog.Id, Point.UnitZ * 5f);
        var player = new PlayerCombat(hero, _hub, new IntentBuffer(), 8);
        _stats = new PlayerStats(player, new PlayerMotor(hero.Movement, Point.UnitZ),
            new LevelTracker(new XpCurve(1f, 1f, 1f), _hub));
        _axes = new AxeSystem(_hub, _stats, hero.Weapon);
        typeof(PlayerCombat).GetProperty("Axes", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, _axes);
        _hurl = new HurlSystem(player, enemies, _stats, hero, new SimulatedClock(), _hub);
        _cast = new HurlHandler(_hurl);
        _views = new AxeViews(_hub, Load<AxeView>("Prefabs/Projectiles/Axe.prefab"), _parent.transform,
            () => _axes.InFlight, () => _missingState ? default : _hurl.Flight);
        _view = _parent.GetComponentInChildren<HurlView>(true);
        _pivot = _view.transform.GetChild(0);
        _trail = _view.GetComponentInChildren<TrailRenderer>(true);
        _rim = _view.GetComponentInChildren<LineRenderer>(true);
        _look = Load<PathLook>("Data/Paths/AxeMasterLook.asset");
        _views.Apply(_look);
    }

    [TearDown]
    public void TearDown()
    {
        _views.Dispose();
        _hub.Dispose();
        Object.DestroyImmediate(_parent);
    }

    [TestCase(0f)]
    [TestCase(0.5f)]
    public void TravelAndFourBeats_FollowActualFlightAndRadius_ThenHomeToMovingHand(float bonus)
    {
        _stats.HurlRadiusBonus.Base = bonus;
        _views.Draw(0.1f);
        AssertHidden();
        Cast();
        Step(0.25f);
        Assert.That(_view.transform.position.z, Is.EqualTo(3.5f).Within(0.001f));
        Assert.That(_view.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(_look.AxeMesh));
        Assert.That(_view.GetComponentInChildren<MeshRenderer>().sharedMaterials[1],
            Is.SameAs(Load<Material>("Materials/Characters/M_AxeMasterEdge.mat")));
        Assert.That(_trail.sharedMaterial, Is.SameAs(_look.AxeSpinTrail));
        Assert.That(_trail.time, Is.InRange(0.05f, 0.15f));
        Assert.That(_trail.startColor.a, Is.InRange(0.1f, 0.8f));
        Assert.That(_trail.endColor.a, Is.Zero);
        Assert.That(_trail.emitting, Is.True);
        float travelScale = _pivot.localScale.x;
        Step(10f / 14f - 0.25f);
        Assert.That(_view.transform.position, Is.EqualTo(Vector3.forward * 10f));
        Assert.That(_pivot.localScale.x, Is.GreaterThan(travelScale));
        Assert.That(_rim.enabled, Is.False);
        for (int i = 1; i <= 4; i++)
        {
            Quaternion rotation = _pivot.localRotation;
            Step(0.35f);
            Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Spin));
            Assert.That(_view.transform.position, Is.EqualTo(Vector3.forward * 10f));
            Assert.That(_pivot.localRotation, Is.Not.EqualTo(rotation));
            Assert.That(_rim.enabled, Is.False);
            Step(i == 4 ? 0.05f : 0.025f);
            Assert.That(_rim.enabled, Is.True);
            Assert.That(_rim.transform.position.z, Is.EqualTo(10f).Within(0.001f));
            Assert.That(_rim.transform.TransformVector(_rim.GetPosition(0)).magnitude,
                Is.EqualTo(2f + bonus).Within(0.001f));
            Assert.That(_rim.startColor.a, Is.LessThan(0.6f));
        }
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Return));
        Assert.That(_view.transform.position.z, Is.LessThan(10f));
        Assert.That(_pivot.localScale.x, Is.EqualTo(travelScale));
        Step(0.15f, Point.UnitX * 4f);
        Assert.That(_view.transform.position.x, Is.Positive);
        Step(1f, Point.UnitX * 5f);
        AssertHidden();
    }

    [Test]
    public void CoverTurn_PauseFreezesThePivotTrailAndPulse_InterruptionClearsEvenWhenPaused()
    {
        Cast();
        Point cover = Point.UnitZ * 2f;
        _hurl.Tick(0.2f, default, (_, _) => cover);
        _views.Draw(0.2f);
        Step(0.33f);
        Assert.That(_view.transform.position, Is.EqualTo(cover.ToUnity()));
        Assert.That(_rim.enabled, Is.True);
        Quaternion spin = _pivot.localRotation;
        _trail.AddPosition(_trail.transform.position);
        int vertices = _trail.positionCount;
        Assert.That(vertices, Is.Positive);
        Color tint = _rim.startColor;
        _views.Draw(0f);
        _views.Draw(0f);
        Assert.That(_pivot.localRotation, Is.EqualTo(spin));
        Assert.That(_view.transform.position, Is.EqualTo(cover.ToUnity()));
        Assert.That(_trail.positionCount, Is.EqualTo(vertices));
        Assert.That(_rim.startColor, Is.EqualTo(tint));
        Step(0.04f);
        Assert.That(_pivot.localRotation, Is.Not.EqualTo(spin));
        _missingState = true;
        _views.Draw(0f);
        AssertHidden();
        _missingState = false;
        _views.Draw(0.1f);
        AssertHidden();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HurlAndBothAxes_HaveDistinctBodiesAndOnlyThePairChangesHands(bool heavy)
    {
        var hero = Object.Instantiate(Load<GameObject>("Prefabs/Characters/Beastmaster.prefab"), _parent.transform);
        hero.GetComponent<BeastmasterAnimatorView>().Construct(_hub);
        var hands = Array.FindAll(hero.GetComponentsInChildren<MeshFilter>(true), f => f.name == "axe_1handed");
        Assert.That(hands, Has.Length.EqualTo(2));
        int thrown = 0, caught = 0;
        _hub.Subscribe<AxeThrown>(_ => thrown++);
        _hub.Subscribe<AxeCaught>(_ => caught++);
        _stats.SplitterEvery.Base = heavy ? 1f : 0f;
        Cast();
        Step(0.1f);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Assert.That(Array.TrueForAll(hands, f => f.gameObject.activeSelf), Is.True);
        Assert.That(_axes.TryThrowPair(default, Point.UnitX, 0f, 0f), Is.EqualTo(2));
        _axes.Tick(0.1f, 0.1f, default, null, null, null);
        Step(0.1f);
        AxeView[] pair = _parent.GetComponentsInChildren<AxeView>();
        Assert.That(pair, Has.Length.EqualTo(2));
        for (int i = 0; i < pair.Length; i++)
        {
            Assert.That(pair[i].Id, Is.EqualTo(_axes.InFlight[i].Id));
            Assert.That(pair[i].transform.position, Is.EqualTo(_axes.InFlight[i].Position.ToUnity()));
            Assert.That(_pivot.localScale.x, Is.GreaterThan(pair[i].transform.GetChild(0).localScale.x));
        }
        _hurl.Clear();
        AssertHidden();
        Assert.That(Array.TrueForAll(hands, f => !f.gameObject.activeSelf), Is.True);
        Assert.That(thrown, Is.EqualTo(2));
        Assert.That(caught, Is.Zero);
        Cast();
        Step(0.2f);
        _axes.Tick(0.5f, 0.6f, default, null, null, null);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        _axes.Tick(0.6f, 1.2f, default, null, null, null);
        Step(0.6f);
        Assert.That(caught, Is.EqualTo(2));
        Assert.That(Array.TrueForAll(hands, f => f.gameObject.activeSelf), Is.True);
        Assert.That(_view.gameObject.activeSelf, Is.True);
    }

    [Test]
    public void RepeatedInterruptions_ReuseTheSameResourcesWithoutConnectingCasts()
    {
        AxeView[] pool = _parent.GetComponentsInChildren<AxeView>(true);
        Assert.That(pool, Has.Length.EqualTo(AxeSystem.Capacity));
        for (int i = 0; i < 32; i++)
        {
            Cast();
            Step(0.05f);
            Assert.That(_trail.positionCount, Is.Zero);
            Assert.That(_trail.emitting, Is.True);
            Assert.That(_trail.startColor.g, Is.EqualTo(Palette.Player.g).Within(0.005f));
            _trail.AddPosition(Vector3.one);
            Step(1.05f);
            Assert.That(_rim.enabled, Is.True);
            _hurl.Clear();
            AssertHidden();
        }
        Assert.That(_parent.GetComponentsInChildren<AxeView>(true), Is.EqualTo(pool));
        Assert.That(_parent.GetComponentsInChildren<HurlView>(true), Is.EqualTo(new[] { _view }));
        Assert.That(_view.GetComponentsInChildren<TrailRenderer>(true), Is.EqualTo(new[] { _trail }));
        Assert.That(_hub.SubscriberCount<HurlPulsed>(), Is.EqualTo(1));
    }

    [TestCase("clear")]
    [TestCase("transition")]
    [TestCase("arrival")]
    [TestCase("death")]
    [TestCase("end")]
    public void Boundary_HidesAllThreeEvenBeforeCoreClearsItsSnapshot(string boundary)
    {
        _axes.TryThrowPair(default, Point.UnitX, 0f, 0f);
        Cast();
        Step(1.1f);
        Assert.That(_parent.GetComponentsInChildren<AxeView>(), Has.Length.EqualTo(2));
        _trail.AddPosition(Vector3.one);
        switch (boundary)
        {
            case "clear":
                _hub.Publish(new StageCleared(1, default, default));
                break;
            case "transition":
                _hub.Publish(new StageTransitionStarted(1, 0.5f));
                break;
            case "arrival":
                _hub.Publish(new StageArrived(2, default));
                break;
            case "death":
                _hub.Publish(new PlayerDied(1f));
                break;
            case "end":
                _hub.Publish(new RunEnded(1f));
                break;
        }
        AssertHidden();
        _views.Draw(0.1f);
        AssertHidden();
        Assert.That(_parent.GetComponentsInChildren<AxeView>(), Is.Empty);
    }

    [Test]
    public void NewStage_FirstLaunchRestoresThePrewarmedAxeWithoutTheOldTrail()
    {
        Cast();
        Step(1.1f);
        _trail.AddPosition(Vector3.one);
        _hub.Publish(new StageCleared(1, default, default));
        _hurl.Clear();
        _hub.Publish(new StageArrived(2, default));
        _views.Draw(0.1f);
        AssertHidden();
        Cast();
        Step(0.1f);
        Assert.That(_trail.emitting, Is.True);
        Assert.That(_trail.positionCount, Is.Zero);
        Assert.That(_rim.enabled, Is.False);
        Assert.That(_pivot.localRotation, Is.EqualTo(Quaternion.Euler(0f, -54f, 0f)));
    }

    [Test]
    public void DisposeDuringOverlap_RemovesAllBodiesAndSubscriptions()
    {
        _axes.TryThrowPair(default, Point.UnitX, 0f, 0f);
        Cast();
        Step(0.1f);
        _views.Dispose();
        _views.Draw(0.1f);
        Assert.That(_parent.transform.childCount, Is.Zero);
        Assert.That(_hub.SubscriberCount<HurlPulsed>(), Is.Zero);
        Assert.That(_hub.SubscriberCount<HurlPhaseChanged>(), Is.Zero);
        Assert.That(_hub.SubscriberCount<RunEnded>(), Is.Zero);
    }

    private void Cast() => _cast.Apply(new Hurl(), this);

    private void Step(float dt, Point hand = default)
    {
        _hurl.Tick(dt, hand, null);
        _views.Draw(dt);
        if (_hurl.Flight.Phase != HurlPhase.Idle)
        {
            Assert.That(_view.gameObject.activeSelf, Is.True);
            Assert.That(_view.transform.position, Is.EqualTo(_hurl.Flight.Position.ToUnity()));
        }
    }

    private void AssertHidden()
    {
        Assert.That(_view.gameObject.activeSelf, Is.False);
        Assert.That(_pivot.localRotation, Is.EqualTo(Quaternion.identity));
        Assert.That(_pivot.localScale, Is.EqualTo(Vector3.one));
        Assert.That(_trail.emitting, Is.False);
        Assert.That(_trail.positionCount, Is.Zero);
        Assert.That(_rim.enabled, Is.False);
    }

    private static T Load<T>(string path) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/" + path);
}
