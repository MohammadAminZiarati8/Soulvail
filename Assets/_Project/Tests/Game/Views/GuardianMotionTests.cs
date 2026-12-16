using NUnit.Framework;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using UnityEditor;
using UnityEngine;
using VContainer;
using Num2 = System.Numerics.Vector2;
using Num3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

public sealed class GuardianMotionTests
{
    private IObjectResolver _resolver;
    private PetViews _views;
    private GameObject _root;
    private PetView _lead;
    private DomainEventHub _hub;
    private Animator _animator;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Guardian tests");
        _resolver = new ContainerBuilder().Build();
        _hub = new DomainEventHub();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Pets/Hound.prefab");
        _views = new PetViews(_resolver, prefab.GetComponent<PetView>(), _root.transform, _hub);
        _hub.Publish(new PetSpawned(1, Num3.Zero));
        _lead = _root.GetComponentInChildren<PetView>();
        _animator = _lead.GetComponentInChildren<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Update(0f);
    }

    [TearDown]
    public void TearDown()
    {
        _views.Dispose();
        _hub.Dispose();
        _resolver.Dispose();
        Object.DestroyImmediate(_root);
    }

    private void Frame(float dt)
    {
        _lead.StepLeap(dt);
        _lead.StepPresentation(dt, null);
        _animator.Update(dt);
    }

    [TestCase(1f / 60f)]
    [TestCase(1f / 30f)]
    [TestCase(0.1f)]
    public void Damage_SamplesContactOnThisFrame_AndNeverReplaysTheLanding(float dt)
    {
        _hub.Publish(new PetBit(1, 4, 7f));
        Frame(dt);
        var hit = _animator.GetCurrentAnimatorStateInfo(0);
        Assert.That(hit.IsName("Bite"), Is.True);
        Assert.That(hit.normalizedTime, Is.EqualTo(0.3f).Within(0.001f));
        _lead.Leap(Vector3.right, 0.35f);
        Frame(0.35f);
        _hub.Publish(new PetBit(1, 4, 14f, isLanding: true));
        Frame(dt);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Land"), Is.True);
    }

    [TestCase(0.25f)]
    [TestCase(0.35f)]
    public void Leap_UsesOneArc_AndFreezesWhilePaused(float duration)
    {
        _lead.Leap(Vector3.right * 4f, duration);
        _lead.PlayHit();
        _lead.Howl(0f, 0f);
        Frame(duration / 2f);
        Frame(0f);
        Assert.That(_lead.transform.position, Is.EqualTo(new Vector3(2f, 0.6f, 0f)));
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.EqualTo(0.5f).Within(0.001f));
        Frame(duration / 2f);
        Assert.That(_lead.transform.position, Is.EqualTo(Vector3.right * 4f));
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Land"), Is.True);
    }

    [Test]
    public void Fall_OverridesContactAndLeap_OnlyRoseLeavesDowned_AndPoolClearsFlight()
    {
        _lead.PlayBite();
        _lead.Leap(Vector3.forward, 0.25f);
        _hub.Publish(new PetFell(1, Num3.Zero));
        _lead.PlayHit();
        Frame(0.05f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Fall"), Is.True);
        for (int i = 0; i < 80; i++)
            Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Downed"), Is.True);
        _hub.Publish(new PetRose(1));
        Frame(0.03f);
        Frame(0.04f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("GetUp"), Is.True);
        _lead.Leap(Vector3.forward, 0.25f);
        _hub.Publish(new PetDespawned(1));
        _hub.Publish(new PetSpawned(2, Num3.Zero));
        Frame(0.02f);
        Assert.That(_lead.Id, Is.EqualTo(2));
        Assert.That(_lead.transform.position, Is.EqualTo(Vector3.zero));
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
    }

    [TestCase(1.8f, "Walk", 1f)]
    [TestCase(2.7f, "Trot", 1f)]
    [TestCase(5.2f, "Run", 1.3f)]
    [TestCase(5.6f, "Run", 1.4f)]
    [TestCase(7.1f, "Run", 1.775f)]
    public void Healing_PreservesRealSpeed(float speed, string gait, float rate)
    {
        _lead.SetHeeling(true);
        var move = new EnemyMoveIntent(1, speed * Num3.UnitZ, Num2.UnitY);
        for (int i = 0; i < 30; i++)
        {
            _lead.Apply(move, 0.02f);
            Frame(0.02f);
        }
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName(gait), Is.True);
        Assert.That(_animator.GetFloat("Rate"), Is.EqualTo(rate).Within(0.001f));
        Assert.That(_animator.GetFloat("Speed"), Is.EqualTo(speed).Within(0.001f));
        Assert.That(_lead.transform.position.z, Is.EqualTo(speed * 0.6f).Within(0.001f));
        AllocationAssert.None(() =>
        {
            _lead.Apply(move, 0.02f);
            _lead.StepPresentation(0.02f, null);
        }, 256);
    }

    [Test]
    public void Rest_IsStaggered_AndAttackCanInterruptAnOwnerLook()
    {
        _hub.Publish(new PetSpawned(2, Num3.UnitX, isLead: false));
        var pack = _root.GetComponentsInChildren<Animator>();
        pack[1].Update(0f);
        Assert.That(pack[0].GetCurrentAnimatorStateInfo(0).normalizedTime,
            Is.Not.EqualTo(pack[1].GetCurrentAnimatorStateInfo(0).normalizedTime));
        for (int i = 0; i < 215; i++)
            Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("LookAtOwner"), Is.True);
        _hub.Publish(new PetBit(1, 4, 7f));
        Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Bite"), Is.True);
    }

    [TestCase(45f, 0.1f)]
    [TestCase(-90f, 1.8f)]
    [TestCase(135f, 2.7f)]
    [TestCase(-180f, 5.6f)]
    public void Turn_OnlySmoothsTheChild_AndStopsAtTheSimulationPosition(float angle, float speed)
    {
        const float dt = 1f / 60f;
        Vector3 heading = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        var direction = new Num2(heading.x, heading.z);
        var move = new EnemyMoveIntent(1, new Num3(heading.x, 0f, heading.z) * speed, direction);
        for (int i = 0; i < 60; i++)
        {
            _lead.Apply(move, dt);
            Frame(dt);
            Assert.That(Vector3.Angle(_lead.transform.forward, heading), Is.LessThan(0.1f));
            if (i == 0)
                Assert.That(Vector3.Angle(Vector3.forward, _animator.transform.forward), Is.LessThan(16f));
        }

        Assert.That(Vector3.Angle(_animator.transform.forward, heading), Is.LessThan(0.1f));
        var stop = new EnemyMoveIntent(1, Num3.Zero, direction);
        for (int i = 0; i < 54; i++)
        {
            _lead.Apply(stop, dt);
            Frame(dt);
        }

        Assert.That(Vector3.Distance(_lead.transform.position, heading * speed), Is.LessThan(0.0001f));
        Assert.That(_animator.GetFloat("Speed"), Is.Zero);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
    }

    [Test]
    public void EarlyRescue_CanBeInterruptedByDamage_AndAnotherFall()
    {
        _lead.PlayHit();
        _hub.Publish(new PetFell(1, Num3.Zero));
        _hub.Publish(new PetRose(1));
        Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("GetUp"), Is.True);
        _lead.PlayHit();
        for (int i = 0; i < 6; i++)
            Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Hit"), Is.True);
        _hub.Publish(new PetFell(1, Num3.Zero));
        _hub.Publish(new PetBit(1, 4, 7f));
        Frame(0.02f);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).IsName("Fall"), Is.True);
    }

}
