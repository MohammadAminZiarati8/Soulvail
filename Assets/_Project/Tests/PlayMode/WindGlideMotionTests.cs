using NUnit.Framework;
using Soulvail.Core.Run;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class WindGlideMotionTests
{
    private const float Step = 0.05f;
    private const int PreviousMask = 1 << 4;
    private GameObject _arena;
    private PlayerView _view;
    private CharacterController _body;

    [SetUp]
    public void SetUp()
    {
        _arena = new GameObject("Glide test");
        _arena.transform.position = new Vector3(300f, 0f, 300f);
        Block("Default", Vector3.down * 0.5f, new Vector3(30f, 1f, 30f));
        var player = new GameObject("Player");
        player.transform.SetParent(_arena.transform, false);
        _view = player.AddComponent<PlayerView>();
        _body = player.GetComponent<CharacterController>();
        _body.center = Vector3.up;
        _body.radius = 0.45f;
        _body.excludeLayers = PreviousMask;
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_arena);

    private void Block(string layer, Vector3 centre, Vector3 size)
    {
        var block = new GameObject(layer) { layer = LayerMask.NameToLayer(layer) };
        block.transform.SetParent(_arena.transform, false);
        block.transform.localPosition = centre;
        block.AddComponent<BoxCollider>().size = size;
    }

    private void Glide(V3 heading, int frames)
    {
        V3 velocity = heading * 10f;
        var intent = new PlayerMoveIntent(velocity, V3.UnitZ, V3.Zero, velocity, 0f, Step);
        for (int i = 0; i < frames; i++)
        {
            _view.Apply(intent, Step);
            Assert.That(_body.excludeLayers.value, Is.EqualTo(PreviousMask));
        }
    }

    [TestCase("Cover")]
    [TestCase("Default")]
    public void PassesEnemyButStopsAtSolidGeometry(string layer)
    {
        Block("Enemy", new Vector3(1f, 1f, 0f), new Vector3(0.5f, 2f, 2f));
        Block(layer, new Vector3(3f, 1f, 0f), new Vector3(0.2f, 2f, 2f));
        Physics.SyncTransforms();
        Glide(V3.UnitX, 9);
        float stop = 3f - 0.1f - _body.radius - _body.skinWidth;
        Assert.That(_view.transform.localPosition.x, Is.EqualTo(stop).Within(0.01f));
        Assert.That(_view.transform.forward, Is.EqualTo(Vector3.forward));
        Assert.That(_body.isGrounded, Is.True);
    }

    [Test]
    public void LastFrame_WalkAndGlideResolveWithDifferentMasks()
    {
        Block("Enemy", new Vector3(1.25f, 1f, 0f), new Vector3(0.2f, 2f, 2f));
        Physics.SyncTransforms();
        V3 walk = V3.UnitX * 5f;
        _view.Apply(new PlayerMoveIntent(walk, V3.UnitZ, walk, V3.UnitX * 10f, 0f, 0.04f), 0.25f);
        float stop = 1.25f - 0.1f - _body.radius - _body.skinWidth;
        Assert.That(_view.transform.localPosition.x, Is.EqualTo(stop).Within(0.01f));
        Assert.That(_body.excludeLayers.value, Is.EqualTo(PreviousMask));
        Assert.That(_view.Velocity.x, Is.EqualTo(5f));
    }

    [Test]
    public void BufferedStart_OnlyGlideCanCrossTheEnemy()
    {
        Block("Enemy", new Vector3(1f, 1f, 0f), new Vector3(0.2f, 2f, 2f));
        Physics.SyncTransforms();
        V3 travel = V3.UnitX * 10f;
        var move = new PlayerMoveIntent(travel, V3.UnitZ, V3.UnitX * 5f, travel, 0.1f, 0.15f);
        _view.Apply(move, 0.25f);
        float stop = 1f - 0.1f - _body.radius - _body.skinWidth;
        Assert.That(_view.transform.localPosition.x, Is.EqualTo(stop + 1.5f).Within(0.01f));
        Assert.That(_body.excludeLayers.value, Is.EqualTo(PreviousMask));
    }

    [Test]
    public void InterruptedTravel_RestoresMaskBeforeAnyFurtherMotion()
    {
        Block("Enemy", new Vector3(1.5f, 1f, 0f), new Vector3(0.2f, 2f, 2f));
        Physics.SyncTransforms();
        Glide(V3.UnitX, 1);
        _view.gameObject.SetActive(false);
        Assert.That(_body.excludeLayers.value, Is.EqualTo(PreviousMask));
        _view.gameObject.SetActive(true);
        _view.Apply(new PlayerMoveIntent(V3.UnitX * 5f, V3.UnitX), 0.5f);
        float stop = 1.5f - 0.1f - _body.radius - _body.skinWidth;
        Assert.That(_view.transform.localPosition.x, Is.EqualTo(stop).Within(0.01f));
    }

    [Test]
    public void CrowdLanding_CanSteerOutWithTheControllerAndShadowOnTheFloor()
    {
        var model = new GameObject("Lifted model").transform;
        model.SetParent(_view.transform, false);
        model.localPosition = Vector3.up * 0.25f;
        var shadow = new GameObject("Ground shadow").transform;
        shadow.SetParent(_view.transform, false);
        for (int i = -1; i <= 1; i++)
        {
            Block("Enemy", new Vector3(2f + i, 1f, -0.3f), new Vector3(0.8f, 2f, 0.8f));
        }
        Physics.SyncTransforms();
        Glide(V3.UnitX, 4);
        Assert.That(_view.transform.localPosition.x, Is.EqualTo(2f).Within(0.02f));
        Assert.That(_body.bounds.min.y, Is.EqualTo(0f).Within(0.1f));
        Assert.That(shadow.position.y, Is.EqualTo(0f).Within(0.1f));
        Assert.That(model.position.y - shadow.position.y, Is.EqualTo(0.25f).Within(0.001f));
        for (int i = 0; i < 10; i++)
        {
            _view.Apply(new PlayerMoveIntent(V3.UnitZ * 3f, V3.UnitX), Step);
        }
        Assert.That(_view.transform.localPosition.z, Is.GreaterThan(1f));
        Assert.That(_body.isGrounded, Is.True);
        Assert.That(_body.excludeLayers.value, Is.EqualTo(PreviousMask));
    }
}
