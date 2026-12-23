using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Views;
using Soulvail.Tests.Game.Authoring;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Views;

public sealed class BladedancerLookTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject _body;
    private SkinnedMeshRenderer _skin;
    private MeshFilter[] _fans;
    private PathLookView _view;
    private PathLook _look;
    private DomainEventHub _hub;

    [SetUp]
    public void SetUp()
    {
        _body = Object.Instantiate(Load<GameObject>("Prefabs/Characters/Dervish.prefab"));
        _skin = _body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
        _fans = _body.GetComponentsInChildren<MeshFilter>(true).OrderBy(f => f.name).ToArray();
        _view = _body.GetComponents<PathLookView>().Single();
        _look = Load<PathLook>("Data/Paths/BladedancerLook.asset");
        _hub = new DomainEventHub();
        _view.Construct(_hub, null, null);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_body);
        _hub.Dispose();
    }

    [Test]
    public void Bindings_OnlyDressTheThreeExistingRenderers()
    {
        var hero = Load<CharacterDefinition>("Data/Characters/Dervish.asset");
        Assert.That(Field(_view, "_character"), Is.SameAs(hero));
        Assert.That(hero.PathSlots.All(p => p == null), Is.True);
        Assert.That(_look.Props, Is.Empty);
        Assert.That(_look.HasAxeEdge, Is.False);
        Assert.That(_look.Materials.Select(s => s.Renderer), Is.EqualTo(new[] { "Dervish_Body", "WarFan.l", "WarFan.r" }));
        Assert.That(_look.Materials.All(s => s.Slot == 0 && s.Material != null && s.Mesh != null), Is.True);
        Assert.That(_look.Materials[2].Mesh, Is.SameAs(_look.Materials[1].Mesh));
        Assert.That(_fans.Select(f => f.transform.parent.name), Is.EqualTo(new[] { "handslot.l", "handslot.r" }));
    }

    [Test]
    public void ImportedSkin_HasExactlyTheSameRestHierarchyAndBindOrder()
    {
        const string folder = "Art/Characters/Dervish/";
        var plain = Load<GameObject>(folder + "Dervish.fbx");
        var dressed = Load<GameObject>(folder + "Bladedancer.fbx");
        var expected = plain.GetComponentInChildren<SkinnedMeshRenderer>();
        var replacement = dressed.GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(replacement.sharedMesh, Is.SameAs(_look.Materials[0].Mesh));
        Assert.That(replacement.sharedMesh.bindposes, Is.EqualTo(expected.sharedMesh.bindposes));
        string[] Paths(SkinnedMeshRenderer skin) => skin.bones
            .Select(t => AnimationUtility.CalculateTransformPath(t, skin.transform.root)).ToArray();
        Assert.That(Paths(replacement), Is.EqualTo(Paths(expected)));
        foreach (var t in plain.transform.Find("Rig_Medium").GetComponentsInChildren<Transform>(true))
        {
            string path = AnimationUtility.CalculateTransformPath(t, plain.transform);
            Transform match = dressed.transform.Find(path);
            Assert.That(match, Is.Not.Null, path);
            Assert.That(match.localPosition, Is.EqualTo(t.localPosition), path);
            Assert.That(match.localRotation, Is.EqualTo(t.localRotation), path);
            Assert.That(match.localScale, Is.EqualTo(t.localScale), path);
        }
        foreach (string model in new[] { "Bladedancer", "BladedancerFan" })
            Assert.That(AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/" + folder + model + ".fbx")
                .OfType<AnimationClip>(), Is.Empty);
    }

    [Test]
    public void ApplyRestoreReapplyDispose_PreserveRigControllerBoundsSlotsAndSockets()
    {
        var animator = _body.GetComponent<Animator>();
        var controller = (AnimatorController)animator.runtimeAnimatorController;
        var masks = controller.layers.Select(l => l.avatarMask).ToArray();
        var clips = controller.animationClips;
        var renderers = _body.GetComponentsInChildren<Renderer>(true);
        var materials = renderers.Select(r => r.sharedMaterial).ToArray();
        var transforms = _body.GetComponentsInChildren<Transform>(true);
        var locals = transforms.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToArray();
        Mesh original = _skin.sharedMesh;
        Mesh fan = _fans[0].sharedMesh;
        Bounds bounds = _skin.localBounds;
        var bones = _skin.bones;
        var root = _skin.rootBone;
        _fans[1].gameObject.SetActive(false);
        var paint = _look.Materials[0].Material;
        for (int i = 0; i < 3; i++)
        {
            _view.Apply(_look, true);
            _view.Apply(_look, false);
            Assert.That(_view.IsShimmering, Is.False);
            Assert.That(_skin.sharedMesh, Is.SameAs(_look.Materials[0].Mesh).And.Not.SameAs(original));
            Assert.That(_skin.sharedMesh.bindposes, Is.EqualTo(original.bindposes));
            Assert.That(_skin.bones, Is.EqualTo(bones));
            Assert.That(_skin.rootBone, Is.SameAs(root));
            Assert.That(_skin.localBounds, Is.EqualTo(bounds));
            Assert.That(_skin.sharedMesh.GetBonesPerVertex().ToArray().All(n => n is 1 or 2), Is.True);
            Assert.That(_fans.All(f => f.sharedMesh == _look.Materials[1].Mesh && f.sharedMesh != fan), Is.True);
            Assert.That(renderers.All(r => r.sharedMaterials.Length == 1 && r.sharedMaterial == paint), Is.True);
            Assert.That(_body.GetComponentsInChildren<Renderer>(true), Is.EqualTo(renderers));
            Assert.That(_body.GetComponentsInChildren<Transform>(true), Is.EqualTo(transforms));
            Assert.That(transforms.Select(t => (t.localPosition, t.localRotation, t.localScale)), Is.EqualTo(locals));
            Assert.That(animator.runtimeAnimatorController, Is.SameAs(controller));
            Assert.That(controller.layers.Select(l => l.avatarMask), Is.EqualTo(masks));
            Assert.That(controller.animationClips, Is.EqualTo(clips));
            if (i == 2)
                _view.Dispose();
            else
                _view.Apply(null, false);
            Assert.That(_skin.sharedMesh, Is.SameAs(original));
            Assert.That(_skin.localBounds, Is.EqualTo(bounds));
            Assert.That(_fans.All(f => f.sharedMesh == fan), Is.True);
            Assert.That(renderers.Select(r => r.sharedMaterial), Is.EqualTo(materials));
            Assert.That(_fans[1].gameObject.activeSelf, Is.False);
        }
    }

    [Test]
    public void BothHands_KeepAllTipsAndBevelRoots()
    {
        Bounds bounds = _fans[0].sharedMesh.bounds;
        _view.Apply(_look, false);
        foreach (var filter in _fans)
        {
            Mesh mesh = filter.sharedMesh;
            Assert.That(mesh.bounds, Is.EqualTo(bounds));
            Vector3[] points = mesh.vertices;
            for (int i = -3; i <= 3; i++)
            {
                float a = i * (Mathf.PI / 7f - 0.011f);
                var edge = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a));
                var span = new Vector3(edge.z, 0f, -edge.x) * (0.13f * 0.5375f);
                Vector3 centre = edge * (0.73f * 0.5375f);
                foreach (var point in new[] { centre + span, centre - span, edge * (0.5375f - Mathf.Abs(i) * 0.005f) })
                    Assert.That(points.Min(p => Vector3.Distance(p, point)), Is.LessThan(0.000002f), filter.name);
            }
        }
    }

    [Test]
    public void SharedAtlas_IsOpaqueAndFreeOfCyan()
    {
        Material paint = _look.Materials[0].Material;
        Assert.That(paint.GetTag("RenderType", false), Is.EqualTo("Opaque"));
        Assert.That(paint.IsKeywordEnabled("_EMISSION"), Is.False);
        var atlas = new Texture2D(2, 2);
        try
        {
            Assert.That(atlas.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(paint.mainTexture))), Is.True);
            var colors = atlas.GetPixels32().Distinct().ToArray();
            foreach (Color32 pixel in colors)
            {
                Color.RGBToHSV(pixel, out float hue, out float saturation, out _);
                Assert.That(hue * 360f is >= 160f and <= 210f && saturation > 0.2f, Is.False);
            }
            foreach (string hex in new[] { "#721D33", "#FFE6C6", "#352D34", "#B9AEB0", "#F7EEEB" })
            {
                Assert.That(ColorUtility.TryParseHtmlString(hex, out Color color), Is.True);
                Assert.That(colors, Does.Contain((Color32)color));
            }
        }
        finally
        {
            Object.DestroyImmediate(atlas);
        }
    }

    [Test]
    public void RunStarted_RefreshesPearlAndBothHistoriesSilently()
    {
        // Borrow an existing ID in memory only. There is no published Dervish path.
        using var boot = PackleaderPathTests.Boot();
        var hero = Object.Instantiate(Load<CharacterDefinition>("Data/Characters/Beastmaster.asset"));
        var path = Object.Instantiate(hero.PathSlots[0]);
        var host = new GameObject("Wind fixture");
        host.SetActive(false);
        var wind = host.AddComponent<DervishEffectsView>();
        var outline = new GameObject("Glide Pearl").AddComponent<SkinnedMeshRenderer>();
        outline.transform.SetParent(_skin.transform, false);
        outline.sharedMesh = _skin.sharedMesh;
        outline.sharedMaterial = _skin.sharedMaterial;
        var pearl = outline.sharedMaterial;
        Set(wind, "_skin", _skin);
        Set(wind, "_outline", outline);
        var trackers = new[] { "_left", "_right" }.Select((name, i) =>
        {
            var field = wind.GetType().GetField(name, Private);
            object tracker = Activator.CreateInstance(field.FieldType, Private, null, new object[] { _fans[i].transform }, null);
            field.SetValue(wind, tracker);
            return tracker;
        }).ToArray();
        try
        {
            Set(path, "_look", _look);
            Set(hero, "_paths", new[] { path, null, null });
            Set(_view, "_character", hero);
            var session = PackleaderPathTests.StartRun(boot.Resolve<ContentCatalog>(), _hub, hero, 11);
            session.ChoosePath(new ContentId(path.Id));
            _view.Construct(_hub, session, null, wind: wind);
            foreach (object tracker in trackers)
                Set(tracker, "_count", 7);
            _hub.Publish(new RunStarted(new ContentId(hero.Id), 1));
            Assert.That(_view.Look, Is.SameAs(_look));
            Assert.That(_view.IsShimmering, Is.False);
            foreach (bool dressed in new[] { true, false, true })
            {
                if (!dressed || _view.Look == null)
                    _view.Apply(dressed ? _look : null, dressed);
                Assert.That(outline.sharedMesh, Is.SameAs(_skin.sharedMesh));
                Assert.That(outline.bones, Is.EqualTo(_skin.bones));
                Assert.That(outline.rootBone, Is.SameAs(_skin.rootBone));
                Assert.That(outline.localBounds, Is.EqualTo(_skin.localBounds));
                Assert.That(outline.sharedMaterial, Is.SameAs(pearl));
                Assert.That(outline.HasPropertyBlock(), Is.False);
                foreach (object tracker in trackers)
                {
                    Assert.That(Field(tracker, "_count"), Is.EqualTo(0));
                    Assert.That((float)Field(tracker, "_radius"), Is.EqualTo(0.5375f).Within(0.000002f));
                    Set(tracker, "_count", 4);
                }
                _view.Apply(_view.Look, false);
                Assert.That(trackers.All(t => (int)Field(t, "_count") == 4), Is.True);
            }
            session.End();
        }
        finally
        {
            _view.Dispose();
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(hero);
            Object.DestroyImmediate(path);
        }
    }

    private static object Field(object obj, string name) => obj.GetType().GetField(name, Private).GetValue(obj);
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, Private).SetValue(obj, value);
    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/" + path);
}
