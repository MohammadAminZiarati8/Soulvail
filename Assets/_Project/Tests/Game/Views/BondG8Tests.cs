using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;
using VContainer;
using Num3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG8Tests
{
    private GameObject _root;
    private DomainEventHub _hub;
    private IObjectResolver _container;
    private PetViews _views;
    private Transform _pool;
    private readonly ContentId _wild = new("hound.wild");
    private readonly ContentId _fenrir = new("hound.fenrir");
    private LineRenderer[] Live => _pool.GetComponentsInChildren<LineRenderer>();

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Run");
        _hub = new DomainEventHub();
        _container = new ContainerBuilder().Build();
        const string root = "Assets/_Project/";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Prefabs/Vfx/SoulBond/BondStroke.prefab");
        var stroke = prefab.GetComponent<LineRenderer>();
        Assert.That(stroke.sharedMaterial, Is.Not.Null);
        Assert.That(stroke.useWorldSpace || stroke.loop || prefab.activeSelf, Is.False);
        Assert.That(stroke.sortingOrder, Is.LessThan(0));
        Assert.That(prefab.GetComponentsInChildren<AudioSource>(true), Is.Empty);
        var hound = AssetDatabase.LoadAssetAtPath<GameObject>(root + "Prefabs/Pets/Hound.prefab");
        var forms = AssetDatabase.LoadAssetAtPath<HoundFormDefinition>(root + "Data/Paths/SoulBondForms.asset");
        _views = new PetViews(_container, hound.GetComponent<PetView>(), _root.transform, _hub,
            forms: forms, bondStroke: stroke);
        _pool = _root.transform.Find("Bond feedback");
        _hub.Publish(new PetSpawned(7, Num3.Zero));
    }

    [TearDown]
    public void TearDown()
    {
        _views?.Dispose();
        _hub.Dispose();
        _container.Dispose();
        Object.DestroyImmediate(_root);
    }

    private void Step(float dt = 0.01f) => _views.ApplyMoves(System.Array.Empty<EnemyMoveIntent>(), dt);

    [Test]
    public void UnrelatedPetsAndOrdinaryRetreatNeverShowBondOrStand()
    {
        _hub.Publish(new PetBit(7, 3, 10f));
        _hub.Publish(new PetHurt(7, 1f, 9));
        _hub.Publish(new PetHeeled(7));
        _hub.Publish(new LastStandTriggered(2, 1f));
        _hub.Publish(new BloodShared(2, 4f, 0f));
        _hub.Publish(new RideChanged(2, RidePhase.Mounted));
        _hub.Publish(new HoundFormChanged(2, _wild, _fenrir));
        Step();
        Assert.That(Live, Is.Empty);
    }

    [Test]
    public void MultipleContactsReuseOneStrokeAndNeverReplayOnRebind()
    {
        var pool = _pool.GetComponentsInChildren<LineRenderer>(true);
        for (int i = 0; i < 100; ++i)
        {
            _hub.Publish(new MaulHit(7, 1, 1, 3, 1f, 5f, 0f));
            Step();
            Assert.That(Live, Is.Empty);
            for (int j = 1; j <= 3; ++j)
            {
                _hub.Publish(new MaulHit(7, 1, j, 3, j, 5f, 5f));
                _hub.Publish(new BloodShared(7, 2f, 0f));
            }
            Step();
            CollectionAssert.AreEquivalent(new[] { "Attack", "Heal" }, Live.Select(l => l.name));
            foreach (var line in Live)
            {
                Assert.That(line.startColor, Is.EqualTo(Palette.Player));
                for (int k = 0; k < line.positionCount; k++)
                    Assert.That(Mathf.Abs(line.GetPosition(k).x), Is.GreaterThan(.58f));
            }
            _hub.Publish(new PetDespawned(7));
            Assert.That(Live, Is.Empty);
            _hub.Publish(new PetSpawned(7, Num3.Zero));
        }
        CollectionAssert.AreEquivalent(pool, _pool.GetComponentsInChildren<LineRenderer>(true));
    }

    [Test]
    public void TransformationExpiresOnceAndHealthTrackReturnsToNormal()
    {
        RectTransform bar = (RectTransform)_views.Active.Single().transform.Find("Pet Health");
        var size = bar.sizeDelta;
        _hub.Publish(new HoundFormChanged(7, _wild, _fenrir));
        Step(.3f);
        Assert.That(Live.Single().name, Is.EqualTo("Form"));
        Assert.That(bar.sizeDelta.x, Is.GreaterThan(size.x));
        var health = _views.Active.Single().GetComponent<PetHealthBar>();
        var fill = (RectTransform)bar.Find("Fill");
        health.SetFraction(.005f);
        Assert.That(fill.anchorMax.x, Is.EqualTo(.005f));
        Assert.That(fill.rect.width, Is.EqualTo(4f).Within(.001f));
        health.SetFraction(0f);
        Assert.That(fill.rect.width, Is.Zero.Within(.001f));
        _hub.Publish(new HoundFormChanged(7, _wild, _fenrir));
        Step(.15f);
        Assert.That(Live, Is.Empty);
        _hub.Publish(new HoundFormChanged(7, _fenrir, _wild, ApexExitReason.Expired));
        Step(.5f);
        Assert.That(bar.sizeDelta, Is.EqualTo(size));
        Assert.That(Live, Is.Empty);
    }

    [Test]
    public void RideContactsStopOnCancelAndProtectionHasItsOwnClock()
    {
        _hub.Publish(new HoundFormChanged(7, _wild, _fenrir));
        _hub.Publish(new RideChanged(7, RidePhase.Calling));
        _hub.Publish(new RideChanged(7, RidePhase.Mounted));
        _hub.Publish(new PetBit(7, 9, 10f));
        _hub.Publish(new BloodShared(7, 0f, 2f));
        Step();
        Assert.That(Live.Length, Is.EqualTo(4));
        _hub.Publish(new RideChanged(7, RidePhase.OnFoot));
        Assert.That(Live, Is.Empty);
        _hub.Publish(new LastStandTriggered(7, 1.5f));
        Step(1.49f);
        Step(0f);
        Assert.That(Live.Single().name, Is.EqualTo("Stand"));
        Step(.02f);
        Assert.That(Live, Is.Empty);
    }

    [TestCase("fall")]
    [TestCase("death")]
    [TestCase("stage")]
    [TestCase("end")]
    public void ExitsAndDisposeClearWithoutWaitingForATick(string exit)
    {
        _hub.Publish(new LastStandTriggered(7, 2.5f));
        Step();
        Assert.That(Live.Length, Is.EqualTo(1));
        if (exit == "fall")
            _hub.Publish(new PetFell(7, Num3.Zero));
        if (exit == "death")
            _hub.Publish(new PlayerDied(1f));
        if (exit == "stage")
            _hub.Publish(new StageTransitionStarted(1, .2f));
        if (exit == "end")
            _hub.Publish(new RunEnded(1f));
        Assert.That(Live, Is.Empty);
        _views.Dispose();
        _views = null;
        Assert.That(_hub.SubscriberCount<LastStandTriggered>(), Is.Zero);
        Assert.That(_hub.SubscriberCount<BloodShared>(), Is.Zero);
        Assert.That(_hub.SubscriberCount<RideChanged>(), Is.Zero);
        Assert.That(_pool == null, Is.True);
    }
}
