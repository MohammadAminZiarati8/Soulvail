using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using UnityEngine;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;
using Stick = System.Numerics.Vector2;

namespace Soulvail.Tests.Game.Views;

[Category("AxeMasterLook")]
public sealed class AxeSpinViewTests
{
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private IObjectResolver _boot;
    private GameObject _player, _body;
    private DomainEventHub _hub;
    private RunSession _run;
    private WorldSnapshot _world;
    private AxeSystem _axes;
    private AxeViews _pool;
    private BeastmasterAnimatorView _view;
    private Animator _animator;
    private Transform _rig;
    private Transform[] _hands;
    private TrailRenderer[] _trails;
    private int _layer;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        var catalog = _boot.Resolve<ContentCatalog>();
        var hero = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
        _run = StartRun(catalog, _hub, hero, 30);
        _player = new GameObject("Moving player");
        _body = Object.Instantiate(hero.ToLook().Body, _player.transform);
        _view = _body.GetComponent<BeastmasterAnimatorView>();
        _animator = _body.GetComponent<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Update(0f);
        _layer = _animator.GetLayerIndex("Throw");
        Invoke("Awake");
        _view.Construct(_hub, catalog);
        _body.GetComponent<AxeSpinView>().Construct(_run);
        _pool = new AxeViews(_hub, Load<AxeView>("Prefabs/Projectiles/Axe.prefab"), _player.transform,
            () => _run.State.InFlightAxes);
        _body.GetComponent<PathLookView>().Construct(_hub, _run, null, axes: _pool);
        _hub.Publish(new RunStarted(new ContentId(hero.Id), 1));
        _run.ChoosePath(new ContentId("path.axe-master"));
        _run.TakeNode(Whirl);
        _run.TakeNode(Storm);
        _run.SetAutoCast(Whirl, false);
        _run.SetAutoCast(Storm, false);
        _world = new WorldSnapshot(64) { SpawnPoints = new[] { Point.UnitZ * 10f } };
        _rig = _body.transform.Find("Rig_Medium");
        _hands = _body.GetComponentsInChildren<Transform>().Where(t => t.name == "axe_1handed").ToArray();
        _trails = _body.GetComponentsInChildren<TrailRenderer>(true);
        Assert.That(_hands.Length, Is.EqualTo(2));
        Assert.That(_trails.Length, Is.EqualTo(2));
        // Control launch and cover without depending on wave AI. All casts and flight steps use the run.
        var combat = typeof(RunState).GetProperty("Combat", Private).GetValue(_run.State);
        _axes = (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Private).GetValue(combat);
        Step(StageFlow.ArrivalTime);
    }

    [TearDown]
    public void TearDown()
    {
        _pool?.Dispose();
        Object.DestroyImmediate(_player);
        _hub?.Dispose();
        _boot?.Dispose();
    }

    [Test]
    public void MovingSpin_UsesSimulationTimeAndLeavesFacingAndRootAlone()
    {
        _animator.cullingMode = AnimatorCullingMode.CullCompletely;
        Quaternion rest = _rig.localRotation;
        Vector3 scale = _hands[0].localScale;
        _run.CastSkillNow(Whirl);
        _world.MoveInput = Stick.UnitX;
        _world.PlayerVelocity = Point.UnitX;
        Step(0.125f);
        Assert.That(Quaternion.Angle(rest, _rig.localRotation), Is.EqualTo(90f).Within(0.1f));
        _world.PlayerPosition = new Point(1f, 0f, 2f);
        var facing = Quaternion.Euler(0f, -70f, 0f);
        _player.transform.SetPositionAndRotation(_world.PlayerPosition.ToUnity(), facing);
        Step(0.125f);
        Assert.That(_run.State.WhirlingAxes.Position, Is.EqualTo(_world.PlayerPosition));
        Assert.That(_player.transform.position, Is.EqualTo(_world.PlayerPosition.ToUnity()));
        Assert.That(Quaternion.Angle(_player.transform.rotation, facing), Is.LessThan(0.1f));
        Assert.That(_body.transform.localRotation, Is.EqualTo(Quaternion.identity));
        Assert.That(_animator.applyRootMotion, Is.False);
        Assert.That(_animator.cullingMode, Is.EqualTo(AnimatorCullingMode.AlwaysAnimate));
        Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
        Assert.That(Vector3.Distance(_hands[0].position, _hands[1].position), Is.GreaterThan(0.85f));
        AssertHands(2);
        Vector3 centre = (_trails[0].transform.position + _trails[1].transform.position) / 2f;
        Assert.That(Vector3.Distance(centre, _player.transform.position + Vector3.up * 0.7f), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(centre, _trails[0].transform.position), Is.EqualTo(1.8f).Within(0.001f));
        AssertPaused();
        Step(1.25f);
        Assert.That(_run.State.WhirlingAxes.IsActive, Is.False);
        Assert.That(_rig.localRotation, Is.EqualTo(rest));
        Assert.That(_animator.cullingMode, Is.EqualTo(AnimatorCullingMode.CullCompletely));
        Assert.That(_hands[0].localScale, Is.EqualTo(scale));
        Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f));
        AssertStopped();
    }

    [TestCase(0.1f, AxePass.Out)]
    [TestCase(0.4f, AxePass.Hover)]
    [TestCase(0.7f, AxePass.Back)]
    public void Recall_EmptiesThrowLayerAndPool_ThenOrdinaryThrowRecovers(float seconds, AxePass pass)
    {
        LearnHover();
        _run.CastSkillNow(Storm);
        Throw();
        Step(seconds);
        Assert.That(_run.State.InFlightAxes[0].Pass, Is.EqualTo(pass));
        AssertHands(0);
        _run.CastSkillNow(Whirl);
        Step(0.1f);
        AssertHands(2);
        Assert.That(_run.State.InFlightAxes.Length, Is.Zero);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(_layer).IsName("Throw.Empty"), Is.True);
        Assert.That(_trails.All(t => t.emitting), Is.True);
        Step(1.4f);
        AssertStopped();
        Throw();
        Step(0.05f);
        AssertHands(0);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(_layer).IsName("Throw.Throw"), Is.True);
        Assert.That(_trails.All(t => t.emitting), Is.True);
        Step(1f);
        AssertHands(2);
        AssertStopped();
    }

    [Test]
    public void FirstCatch_LeavesTheOtherStreakOnItsFlight_UntilRecall()
    {
        _run.CastSkillNow(Storm);
        Throw();
        Step(0.04f);
        int survivor = _axes.InFlight[1].Id;
        TrailRenderer streak = _trails.Single(t => Near(t, _axes.InFlight[1]));
        CoverFirst();
        Step(0.05f);
        _world.TraceCover = null;
        Step(0.09f);
        AssertHands(1);
        Assert.That(_axes.InFlight[0].Id, Is.EqualTo(survivor));
        Assert.That(_trails.Single(t => t.emitting), Is.SameAs(streak));
        Assert.That(Near(streak, _axes.InFlight[0]), Is.True);
        _run.CastSkillNow(Whirl);
        Step(0.1f);
        AssertHands(2);
        Assert.That(_trails.All(t => t.emitting), Is.True);
        _run.End();
        AssertStopped();
        AssertHands(2);
    }

    [Test]
    public void Storm_FadesAlongTravelOnly_WhileLongArcSpinsAtCover()
    {
        LearnHover();
        Throw();
        Step(0.05f);
        AssertStopped();
        _run.CastSkillNow(Storm);
        Step(0.05f);
        Assert.That(_trails.All(t => t.emitting && t.time < 0.1f && t.endColor.a == 0f), Is.True);
        AssertPaused();
        CoverFirst();
        Step(0.05f);
        _world.TraceCover = null;
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        var pivot = _player.GetComponentsInChildren<AxeView>().Single(v => v.Id == _axes.InFlight[0].Id)
            .transform.GetChild(0);
        Vector3 position = pivot.position;
        Quaternion rotation = pivot.localRotation;
        Step(0.1f);
        Assert.That(pivot.position, Is.EqualTo(position));
        Assert.That(pivot.localRotation, Is.Not.EqualTo(rotation));
        Assert.That(Near(_trails.Single(t => t.emitting), _axes.InFlight[1]), Is.True);
        Step(0.1f);
        AssertStopped();
        Step(0.1f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Assert.That(Near(_trails.Single(t => t.emitting), _axes.InFlight[0]), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void StormExpiry_OnlyRetiresDirectionalStreaks(bool spinning)
    {
        _run.CastSkillNow(Storm);
        Step(5.8f);
        Throw();
        Step(0.05f);
        Assert.That(_trails.All(t => t.emitting), Is.True);
        if (spinning)
        {
            _run.CastSkillNow(Whirl);
        }
        Step(0.2f);
        Assert.That(_run.State.AxeStorm.Active, Is.False);
        AssertHands(spinning ? 2 : 0);
        if (spinning)
        {
            Assert.That(_trails.All(t => t.emitting), Is.True);
            Step(1.3f);
        }
        AssertStopped();
    }

    [TestCase("clear")]
    [TestCase("transition")]
    [TestCase("arrival")]
    [TestCase("death")]
    [TestCase("disable")]
    public void Interruption_RestoresBothPropsAndDoesNotRedrawStaleState(string reason)
    {
        var rest = _rig.localRotation;
        var grip = _hands[0].localRotation;
        var scale = _hands[0].localScale;
        _run.CastSkillNow(Storm);
        Throw();
        Step(0.05f);
        _run.CastSkillNow(Whirl);
        Step(0.1f);
        _trails[0].AddPosition(Vector3.one);
        switch (reason)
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
            case "disable":
                Invoke("OnDisable");
                Assert.That(_hub.SubscriberCount<WhirlingAxesChanged>(), Is.Zero);
                break;
        }
        Draw(0f);
        AssertHands(2);
        AssertStopped();
        Assert.That(_rig.localRotation, Is.EqualTo(rest));
        Assert.That(_hands[0].localRotation, Is.EqualTo(grip));
        Assert.That(_hands[0].localScale, Is.EqualTo(scale));
        Assert.That(_animator.GetBool("Dead"), Is.EqualTo(reason == "death"));
    }

    [Test]
    public void PausedTransition_ClearsBothFlightsBeforeTheRunDropsItsSnapshot()
    {
        _run.CastSkillNow(Storm);
        Throw();
        Step(0.1f);
        using var pause = new RunPause();
        pause.Pause(PauseReason.Menu);
        _hub.Publish(new StageTransitionStarted(1, 0.5f));
        AssertHands(2);
        AssertStopped();
        Draw(0f);
        Assert.That(_run.State.InFlightAxes.Length, Is.EqualTo(2));
        AssertHands(2);
        AssertStopped();
    }

    [TestCase("Jump_Full_Short")]
    [TestCase("Interact")]
    [TestCase("Hit")]
    public void PriorityAnimation_OwnsPoseDuringSpin(string pose)
    {
        var rest = _rig.localRotation;
        _run.CastSkillNow(Whirl);
        Step(0.1f);
        switch (pose)
        {
            case "Jump_Full_Short":
                _hub.Publish(new ChargeStarted(Stick.UnitX));
                break;
            case "Hit":
                _hub.Publish(new PlayerDamaged(0f, 1f, 0.9f, 0f, false));
                break;
        }
        foreach (float dt in new[] { 0.01f, 0.01f, 0.08f, 0.01f })
        {
            if (pose == "Interact")
            {
                _hub.Publish(new RescueProgressed(1, 0.5f));
            }
            Draw(dt);
        }
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).shortNameHash, Is.EqualTo(Animator.StringToHash(pose)));
        Assert.That(_rig.localRotation, Is.EqualTo(rest));
        AssertHands(2);
        Assert.That(_trails.All(t => t.emitting), Is.True);
    }

    [Test]
    public void RepeatedStormPairs_ReuseBothTrailsAndRespectSplitterThickness()
    {
        _run.TakeNode(new ContentId("skill.axe-master.splitter"));
        _run.TakeNode(new ContentId("skill.axe-master.splitter-2"));
        _run.TakeNode(new ContentId("skill.axe-master.splitter-3"));
        _run.CastSkillNow(Storm);
        for (int pair = 1; pair <= 8; pair++)
        {
            Throw();
            Step(0.1f);
            bool heavy = pair % 3 == 0;
            AssertHands(0);
            Assert.That(_axes.InFlight[0].IsHeavy, Is.EqualTo(heavy));
            Assert.That(_trails.All(t => t.emitting && (t.startWidth > 0.18f) == heavy), Is.True);
            Assert.That(_player.GetComponentsInChildren<AxeView>(true), Has.Length.EqualTo(AxeSystem.Capacity));
            Step(0.2f);
            Step(0.31f);
            AssertHands(2);
            AssertStopped();
        }
    }

    [TestCase(null)]
    [TestCase("path.packleader")]
    public void OtherLooks_LeaveRigAndOrdinaryPairUnchanged(string path)
    {
        _body.GetComponent<PathLookView>().ApplyPath(path == null ? default : new ContentId(path), false);
        var rest = _rig.localRotation;
        _run.CastSkillNow(Storm);
        Throw();
        Step(0.1f);
        AssertStopped();
        AssertHands(0);
        _run.CastSkillNow(Whirl);
        Step(0.1f);
        AssertHands(2);
        AssertStopped();
        Assert.That(_rig.localRotation, Is.EqualTo(rest));
        Assert.That(_hands[0].GetComponent<MeshFilter>().sharedMesh.subMeshCount, Is.EqualTo(1));
    }

    private void LearnHover()
    {
        _run.TakeNode(new ContentId("skill.axe-master.long-arc"));
        _run.TakeNode(new ContentId("skill.axe-master.long-arc-2"));
    }

    private void Throw()
    {
        _hub.Publish(new PlayerAttacked(Stick.UnitY, WeaponKind.ReturningAxe));
        Assert.That(_axes.TryThrowPair(default, Point.UnitZ, 6f, _run.State.Time), Is.EqualTo(2));
    }

    private void CoverFirst()
    {
        float side = _axes.InFlight[0].TurnPoint.X;
        _world.TraceCover = (from, to) => side * to.X > 0f ? Point.Lerp(from, to, 0.5f) : null;
    }

    private void Step(float seconds)
    {
        _world.Dt = seconds;
        _run.Tick(_world);
        Draw(seconds);
    }

    private void Draw(float seconds)
    {
        Invoke("Update");
        _animator.Update(seconds);
        Invoke("LateUpdate");
        _pool.Draw(seconds);
    }

    private void Invoke(string name) => typeof(BeastmasterAnimatorView).GetMethod(name, Private).Invoke(_view, null);

    private static bool Near(TrailRenderer trail, Axe axe) =>
        Vector3.Distance(trail.transform.position, axe.Position.ToUnity()) < 0.15f;

    private void AssertHands(int count)
    {
        Assert.That(_hands.Count(h => h.gameObject.activeSelf), Is.EqualTo(count));
        Assert.That(_player.GetComponentsInChildren<AxeView>(), Has.Length.EqualTo(2 - count));
    }

    private void AssertPaused()
    {
        using var pause = new RunPause();
        pause.Pause(PauseReason.Menu);
        var rotation = _rig.rotation;
        var position = _trails[0].transform.position;
        _trails[0].AddPosition(position);
        int points = _trails[0].positionCount;
        Draw(0f);
        Assert.That(_rig.rotation, Is.EqualTo(rotation));
        Assert.That(_trails[0].transform.position, Is.EqualTo(position));
        Assert.That(_trails[0].positionCount, Is.EqualTo(points));
    }

    private void AssertStopped()
    {
        Assert.That(_body.GetComponentsInChildren<TrailRenderer>(true), Is.EqualTo(_trails));
        foreach (var trail in _trails)
        {
            Assert.That(trail.emitting || trail.enabled, Is.False);
            Assert.That(trail.positionCount, Is.Zero);
            Assert.That(trail.sharedMaterial, Is.Null);
        }
    }
}
