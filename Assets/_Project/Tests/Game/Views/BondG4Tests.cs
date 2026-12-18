using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;
using VContainer;
using Num3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG4Tests
{
    private GameObject _root;
    private DomainEventHub _hub;
    private IObjectResolver _container;
    private PetViews _views;
    private PlayerView _player;
    private BeastmasterAnimatorView _owner;
    private Animator _mount;
    private Animator _rider;
    private Transform _tack;
    private Renderer[] _parts;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Pair");
        _player = new GameObject("Controller").AddComponent<PlayerView>();
        _player.transform.SetParent(_root.transform);
        _player.Teleport(new Vector3(700f, 20f, 500f));
        _hub = new DomainEventHub();
        _container = new ContainerBuilder().Build();
        _owner = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Characters/Beastmaster.prefab"), _player.transform)
            .GetComponent<BeastmasterAnimatorView>();
        typeof(BeastmasterAnimatorView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(_owner, null);
        _owner.Construct(_hub);
        _parts = _owner.GetComponentsInChildren<Renderer>(true);
        Assert.That(_parts.Length, Is.GreaterThan(2));
        var definition = AssetDatabase.LoadAssetAtPath<HoundFormDefinition>(
            "Assets/_Project/Data/Paths/SoulBondForms.asset");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Pets/Hound.prefab").GetComponent<PetView>();
        _views = new PetViews(_container, prefab, _root.transform, _hub, _player, forms: definition);
        _views.BindRider(_owner);
        var models = _root.GetComponentsInChildren<Animator>(true);
        _mount = models.Single(a => a.name.StartsWith("BondFenrir"));
        _rider = models.Single(a => a.name.StartsWith("BondRider"));
        _tack = _mount.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Tack");
        _hub.Publish(new PetSpawned(7, Num3.Zero));
        _hub.Publish(new HoundFormChanged(7, new ContentId("hound.wild"), new ContentId("hound.fenrir")));
        Step(0.5f);
    }

    [TearDown]
    public void TearDown()
    {
        _views.Dispose();
        _container.Dispose();
        Object.DestroyImmediate(_root);
        _hub.Dispose();
    }

    private void Step(float dt) => _views.ApplyMoves(System.Array.Empty<EnemyMoveIntent>(), dt);
    private void Phase(RidePhase phase) => _hub.Publish(new RideChanged(7, phase));

    private float Paired(string expected = null)
    {
        Assert.That(_rider.gameObject.activeInHierarchy && _tack.gameObject.activeInHierarchy, Is.True);
        Assert.That(_parts.All(r => r.forceRenderingOff), Is.True);
        foreach (var model in new[] { _mount, _rider })
        {
            Assert.That(Vector3.Distance(model.transform.position, _player.Position), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(model.transform.rotation, _player.transform.rotation), Is.LessThan(0.05f));
        }
        var a = _mount.GetCurrentAnimatorStateInfo(0);
        var b = _rider.GetCurrentAnimatorStateInfo(0);
        if (expected != null)
            Assert.That(a.IsName(expected), Is.True, expected);
        Assert.That(a.shortNameHash, Is.EqualTo(b.shortNameHash));
        Assert.That(Mathf.Abs(a.normalizedTime - b.normalizedTime) * 96f, Is.LessThan(0.01f));
        return a.normalizedTime;
    }

    private void OnFoot()
    {
        Assert.That(_rider.gameObject.activeSelf || _tack.gameObject.activeSelf, Is.False);
        Assert.That(_parts.Any(r => r.forceRenderingOff), Is.False);
        Assert.That(_owner.transform.parent, Is.SameAs(_player.transform));
    }

    [TestCase(30)]
    [TestCase(60)]
    public void HundredCycles_OneClockAtFourPhasesPauseAndHitches(int hz)
    {
        var models = _root.GetComponentsInChildren<Animator>(true);
        var home = _owner.transform.localToWorldMatrix;
        for (int i = 0; i < 100; ++i)
        {
            Phase(RidePhase.Calling);
            Step(0.01f);
            OnFoot();
            Phase(RidePhase.Mounted);
            Step(1f / hz);
            Assert.That(Paired("RideMount") * 58f, Is.EqualTo(46f).Within(0.01f));
            for (int j = 0; j < 4; ++j)
            {
                _player.transform.SetPositionAndRotation(new Vector3(701, 21, 503), Quaternion.Euler(0, j * 90, 0));
                Step(j == 2 ? 0.1f : 1f / hz);
                float stamp = Paired();
                Step(0f);
                Assert.That(Paired(), Is.EqualTo(stamp));
            }
            _hub.Publish(new PetBit(7, 42, 3f));
            Step(0.1f);
            Assert.That(Paired("RideRampage") * 32f, Is.EqualTo(14f).Within(0.01f));
            int count = i % 2 == 0 ? 3 : 4;
            for (int k = 1; k <= count; ++k)
            {
                _hub.Publish(new MaulHit(7, 42, k, count, 0, 5, 5));
                Step(1f / hz);
                Assert.That(Paired(count == 3 ? "RideMaul3" : "RideMaul4") * 46f,
                    Is.EqualTo(k * (36f / count)).Within(0.01f));
            }
            Phase(RidePhase.OnFoot);
            OnFoot();
            _player.transform.SetPositionAndRotation(new Vector3(700, 20, 500), Quaternion.identity);
            Assert.That(_owner.transform.localToWorldMatrix, Is.EqualTo(home));
        }
        Assert.That(_root.GetComponentsInChildren<Animator>(true), Is.EquivalentTo(models));
    }

    [Test]
    public void ReturningAxeChangesOnlyItsOwnHandWhileHidden()
    {
        var axes = _parts.Where(p => p.name == "axe_1handed").ToArray();
        Assert.That(axes, Has.Length.EqualTo(2));
        _hub.Publish(new AxeThrown(11, Num3.Zero, Num3.UnitZ));
        _hub.Publish(new AxeThrown(12, Num3.Zero, Num3.UnitZ));
        Phase(RidePhase.Mounted);
        Step(0.01f);
        Paired();
        _hub.Publish(new AxeCaught(11));
        Assert.That(axes.All(axe => axe.forceRenderingOff), Is.True);
        Phase(RidePhase.OnFoot);
        OnFoot();
        Assert.That(axes.Count(axe => axe.gameObject.activeSelf), Is.EqualTo(1));
        _hub.Publish(new AxeCaught(12));
        Assert.That(axes.All(axe => axe.gameObject.activeSelf), Is.True);
    }

    [Test]
    public void ControllerAgainstWall_DoesNotIntegrateIntendedVelocityTwice()
    {
        var wall = new GameObject("wall").AddComponent<BoxCollider>();
        wall.transform.SetParent(_root.transform);
        wall.transform.position = _player.Position + Vector3.forward * 2f;
        wall.size = new Vector3(6, 12, 1);
        Physics.SyncTransforms();
        Phase(RidePhase.Mounted);
        for (int i = 0; i < 15; ++i)
        {
            _player.Apply(new PlayerMoveIntent(Num3.UnitZ * 5, Num3.UnitZ), 0.05f);
            Step(0.05f);
            Paired();
        }
        Assert.That(_player.Position.z, Is.InRange(500.8f, 501.2f));
        Assert.That(_player.Velocity.z, Is.EqualTo(5f));
        Paired("RideWall");
        _hub.Publish(new PetHurt(7, 10f, 9));
        Step(0.01f);
        Paired("RideHit");
    }

    [TestCase("fall")]
    [TestCase("despawn")]
    [TestCase("death")]
    [TestCase("cancel")]
    public void ExitDoesNotNeedAnotherTick(string reason)
    {
        Phase(RidePhase.Mounted);
        Step(0.1f);
        Paired();
        switch (reason)
        {
            case "fall":
                _hub.Publish(new PetFell(7, Num3.Zero));
                break;
            case "despawn":
                _hub.Publish(new PetDespawned(7));
                break;
            case "death":
                _hub.Publish(new PlayerDied(1f));
                break;
            default:
                Phase(RidePhase.OnFoot);
                break;
        }
        OnFoot();
        Assert.That(_hub.SubscriberCount<RideChanged>(), Is.EqualTo(1));
        _views.Dispose();
        Assert.That(_hub.SubscriberCount<RideChanged>(), Is.Zero);
        Assert.That(_rider == null && _tack == null, Is.True);
    }
}
