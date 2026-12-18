using System.Linq;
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

public sealed class BondG3Tests
{
    private GameObject _root;
    private DomainEventHub _hub;
    private IObjectResolver _container;
    private PetViews _views;
    private float _hp;
    private readonly ContentId _wild = new("hound.wild");
    private readonly ContentId _dire = new("hound.dire");
    private readonly ContentId _fenrir = new("hound.fenrir");

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Forms");
        _hub = new DomainEventHub();
        _container = new ContainerBuilder().Build();
        _hp = 0.63f;
    }

    [TearDown]
    public void TearDown()
    {
        _views?.Dispose();
        _hub.Dispose();
        _container.Dispose();
        Object.DestroyImmediate(_root);
    }

    private void Create(bool missing = false)
    {
        PetView Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(
            $"Assets/_Project/Prefabs/Pets/{name}.prefab").GetComponent<PetView>();
        var definition = AssetDatabase.LoadAssetAtPath<HoundFormDefinition>(
            "Assets/_Project/Data/Paths/SoulBondForms.asset");
        Assert.That(definition, Is.Not.Null);
        _views = new PetViews(_container, Load("Hound"), _root.transform, _hub,
            healthFraction: _ => _hp, boarPrefab: Load("Boar"), forms: missing ? null : definition);
    }

    private Animator Step(float dt)
    {
        _views.ApplyMoves(System.Array.Empty<EnemyMoveIntent>(), dt);
        var animator = _views.Active.Single().GetComponentsInChildren<Animator>().Single();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(0f);
        return animator;
    }

    [TestCase(30)]
    [TestCase(60)]
    public void FiveDirections_UseTheAuthoredSwapKeyAndOneHealthReading(int hz)
    {
        Create();
        _hub.Publish(new PetSpawned(7, Num3.UnitZ));
        PetView lead = _views.Active.Single();
        Canvas bar = lead.GetComponentsInChildren<Canvas>().Single();
        void Change(ContentId from, ContentId to, string clip, string before, string after)
        {
            _hp -= 0.05f;
            _hub.Publish(new HoundFormChanged(7, from, to));
            float time = 0f;
            for (int i = 0; time < 0.55f; i++)
            {
                float dt = i == 2 ? 0.1f : 1f / hz;
                time += dt;
                Animator model = Step(dt);
                Assert.That(model.name, Does.StartWith(time * 60f < 14f ? before : after));
                if (time * 60f < 28f)
                {
                    var info = model.GetCurrentAnimatorStateInfo(0);
                    Assert.That(info.shortNameHash, Is.EqualTo(Animator.StringToHash(clip)));
                    Assert.That(info.normalizedTime * 28f, Is.EqualTo(time * 60f).Within(0.01f));
                    Assert.That(Step(0f).GetCurrentAnimatorStateInfo(0).normalizedTime,
                        Is.EqualTo(info.normalizedTime).Within(0.0001f));
                }
            }
            Assert.That(lead.GetComponentsInChildren<Canvas>().Single(), Is.SameAs(bar));
            Assert.That(((RectTransform)bar.transform.Find("Fill")).anchorMax.x, Is.EqualTo(_hp));
            var snapshot = new WorldSnapshot(1);
            _views.CopyInto(snapshot);
            Assert.That(snapshot.PetCount, Is.EqualTo(1));
            Assert.That(snapshot.Pets[0].Id, Is.EqualTo(7));
            Assert.That(snapshot.Pets[0].Position, Is.EqualTo(Num3.UnitZ));
        }
        Change(_wild, _fenrir, "WildToFenrir", "BondWild", "BondFenrir");
        Change(_fenrir, _wild, "FenrirToWild", "BondFenrir", "BondWild");
        Change(_wild, _dire, "WildToDire", "BondWild", "BondDire");
        Change(_dire, _fenrir, "DireToFenrir", "BondDire", "BondFenrir");
        Change(_fenrir, _dire, "FenrirToDire", "BondFenrir", "BondDire");
    }

    [Test]
    public void HundredLives_NoNewModelsNoRetainedFormOrCallback()
    {
        Create();
        var warmed = _root.GetComponentsInChildren<Animator>(true);
        Assert.That(warmed, Has.Length.EqualTo(5));
        for (int id = 1; id <= 100; ++id)
        {
            _hub.Publish(new PetSpawned(id, Num3.Zero));
            Assert.That(Step(0f).name, Does.Not.StartWith("Bond"));
            _hub.Publish(new HoundFormChanged(id, _wild, _fenrir));
            Step(0.1f);
            if (id % 2 == 0)
            {
                _hub.Publish(new PetBit(id, 9, 7f));
                Assert.That(Step(0.02f).GetCurrentAnimatorStateInfo(0).shortNameHash,
                    Is.EqualTo(Animator.StringToHash("Bite")));
            }
            _hub.Publish(new HoundFormChanged(id, _fenrir, _wild, ApexExitReason.Fallen));
            _hub.Publish(new PetFell(id, Num3.Zero));
            Assert.That(Step(0.02f).name, Does.StartWith("BondWild"));
            _hub.Publish(new PetDespawned(id));
            Assert.That(_root.GetComponentsInChildren<Animator>(true), Is.EquivalentTo(warmed));
        }
        _views.Dispose();
        _views = null;
        _hub.Publish(new PetSpawned(7, Num3.Zero));
        _hub.Publish(new HoundFormChanged(7, _wild, _dire));
        Assert.That(_root.transform.childCount, Is.Zero);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void NoFormOnPackOrBoarAndMissingDefinitionKeepsGuardian(bool missing)
    {
        Create(missing);
        _hub.Publish(new PetSpawned(1, Num3.Zero));
        _hub.Publish(new PetSpawned(2, Num3.Zero, isLead: false));
        _hub.Publish(new PetSpawned(3, Num3.Zero, isLead: false, kind: PetKind.Boar));
        for (int i = missing ? 1 : 2; i <= 3; i++)
            _hub.Publish(new HoundFormChanged(i, _wild, _fenrir));
        _views.ApplyMoves(System.Array.Empty<EnemyMoveIntent>(), 0.5f);
        Assert.That(_views.Active.Count, Is.EqualTo(3));
        foreach (var pet in _views.Active)
            Assert.That(pet.GetComponentsInChildren<Animator>(true).Single().name, Does.Not.StartWith("Bond"));
    }
}
