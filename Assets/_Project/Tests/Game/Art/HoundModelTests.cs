using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Game.Presentation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Art;

/// <summary>Guardian mesh, paint and clips.</summary>
[TestFixture]
public sealed class HoundModelTests
{
    private const string Art = "Assets/_Project/Art/Enemies/";
    private const string ModelPath = "Assets/_Project/Art/Pets/Guardian.fbx";
    private const string PantherPath = Art + "Panther.fbx";
    private const string PrefabPath = "Assets/_Project/Prefabs/Pets/Hound.prefab";
    private const string MaterialPath = "Assets/_Project/Materials/Pets/M_Hound.mat";
    private const string AtlasPath = Art + "Textures/T_Enemy_Albedo.png";
    private const string HoundAtlasPath = "Assets/_Project/Art/Pets/Textures/T_Guardian_Albedo.png";
    private readonly List<Object> _created = new List<Object>();

    [TearDown]
    public void DestroyCreatedObjects()
    {
        foreach (Object created in _created)
        {
            if (created != null)
            {
                Object.DestroyImmediate(created);
            }
        }

        _created.Clear();
    }

    [Test]
    public void Hound_OneModelChild_OneSkinnedBody()
    {
        GameObject prefab = Load<GameObject>(PrefabPath);
        Assert.That(prefab.transform.childCount, Is.EqualTo(1));
        Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
        Transform model = prefab.transform.Find("Model");
        Assert.That(model, Is.Not.Null);
        Assert.That(model.localScale, Is.EqualTo(Vector3.one));
        Assert.That(model.localPosition, Is.EqualTo(Vector3.zero));
        Assert.That(model.localRotation, Is.EqualTo(Quaternion.identity));
        SkinnedMeshRenderer[] bodies = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Assert.That(bodies, Has.Length.EqualTo(1));
        Assert.That(bodies[0].transform.IsChildOf(model), Is.True);
        Material material = Load<Material>(MaterialPath);
        Assert.That(bodies[0].sharedMaterials, Is.EqualTo(new[] { material }));
        Assert.That(material.GetTexture("_BaseMap"), Is.EqualTo(Load<Texture2D>(HoundAtlasPath)));
    }

    [Test]
    public void Guardian_GenericAvatarAndProductionSkeleton()
    {
        GameObject model = Load<GameObject>(ModelPath);
        var animator = model.GetComponent<Animator>();
        Assert.That(animator.avatar.isValid && !animator.avatar.isHuman, Is.True);
        Assert.That(Body(model).bones.Length, Is.EqualTo(42));
        Assert.That(Body(model).rootBone, Is.SameAs(Bone(model, "Root")));
        Assert.That(Bone(model, "Head").position.z, Is.GreaterThan(0.5f));
        foreach (string path in new[]
        {
            "WildHound/Root/Pelvis/Spine/Chest/Neck/Head/Jaw", "Spine/BackArmorAnchor",
            "Chest/ChestArmorAnchor", "Neck/CollarAnchor", "Spine/SaddleAnchor", "Spine/RiderAnchor",
            "Pelvis/Tail1/Tail2/Tail3/Tail4"
        })
        {
            int split = path.IndexOf('/');
            Assert.That(Bone(model, path[..split]).Find(path[(split + 1)..]), Is.Not.Null, path);
        }
        foreach (string side in new[] { ".L", ".R" })
        {
            foreach (string part in new[] { "Ear", "Brow", "Lid", "Cheek" })
                Assert.That(Bone(model, part + side).parent.name, Is.EqualTo("Head"));
            Assert.That(Bone(model, "BladeF" + side).parent.name, Is.EqualTo("Chest"));
            foreach (string leg in new[] { "F", "H" })
                Assert.That(Bone(model, "Paw" + leg + side).parent.name, Is.EqualTo("Heel" + leg + side));
        }
    }

    private static bool Cyan(Color32 colour)
    {
        Color.RGBToHSV(Palette.Player, out float playerHue, out _, out _);
        Color.RGBToHSV(colour, out float h, out float s, out float v);
        return Mathf.Abs(h - playerHue) * 360f < 15f && s > 0.6f && v > 0.6f;
    }

    [Test]
    public void Paint_HasPlayerCyan_NoDangerGoldLime_LighterThanPanther()
    {
        Texture2D atlas = Decode(HoundAtlasPath);
        Color32[] texels = atlas.GetPixels32();
        Assert.That(atlas.width, Is.EqualTo(256));
        Assert.That(atlas.height, Is.EqualTo(256));
        Assert.That(texels.Count(texel => Cyan(texel)), Is.GreaterThanOrEqualTo(texels.Length * 0.03f));
        Vector3 danger = Lab(Palette.Danger);
        foreach (Color32 texel in texels.Distinct())
        {
            Color.RGBToHSV(texel, out float hue, out float saturation, out float value);
            float degrees = hue * 360f;
            bool goldOrLime = degrees >= 35f && degrees <= 105f && saturation > 0.35f && value > 0.35f;
            Assert.That(goldOrLime, Is.False, texel.ToString());
            Assert.That(Vector3.Distance(Lab(texel), danger), Is.GreaterThanOrEqualTo(20f), texel.ToString());
        }

        Color32[] paint = SamplePaint(ModelPath, atlas);
        Assert.That(paint.Count(texel => Cyan(texel)), Is.GreaterThan(paint.Length * 0.03f));
        float coatLuma = paint.Where(texel => !Cyan(texel)).Average(texel => Luma(texel));
        Color32[] panther = SamplePaint(PantherPath, Decode(AtlasPath));
        Assert.That(coatLuma, Is.GreaterThan(panther.Average(texel => Luma(texel))));
    }

    [Test]
    public void Silhouette_TallerThanPanther()
    {
        Bounds hound = Bake(Instance());
        var panther = Object.Instantiate(Load<GameObject>(PantherPath));
        _created.Add(panther);
        Bounds cat = Bake(panther);
        Assert.That(hound.min.y, Is.EqualTo(0f).Within(0.02f));
        Assert.That(hound.size.y / hound.size.z, Is.GreaterThanOrEqualTo(1.3f * cat.size.y / cat.size.z));
    }

    private static Color32[] SamplePaint(string modelPath, Texture2D atlas) =>
        Body(Load<GameObject>(modelPath)).sharedMesh.uv
            .Select(uv => (Color32)atlas.GetPixel(
                Mathf.Clamp((int)(uv.x * atlas.width), 0, atlas.width - 1),
                Mathf.Clamp((int)(uv.y * atlas.height), 0, atlas.height - 1)))
            .ToArray();

    [Test]
    public void Hound_HasAllGuardianClips_NoEvents_NoRootMotion()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
        Assert.That(importer.avatarSetup, Is.EqualTo(ModelImporterAvatarSetup.CreateFromThisModel));
        Assert.That(importer.importAnimation, Is.True);
        Assert.That(importer.optimizeGameObjects, Is.False);
        Assert.That(importer.resampleCurves, Is.False);
        Assert.That(importer.animationCompression, Is.EqualTo(ModelImporterAnimationCompression.KeyframeReduction));
        Assert.That(importer.animationRotationError, Is.EqualTo(0.05f).Within(0.0001f));
        Assert.That(importer.motionNodeName, Is.Empty);
        Assert.That(Load<GameObject>(PrefabPath).GetComponentInChildren<Animator>(true).applyRootMotion, Is.False);
        Dictionary<string, AnimationClip> clips = Clips();
        string[] names = ("Idle Walk Trot Run Start Stop TurnLeft TurnRight Pivot Bite BiteLeft BiteRight HeavyBite " +
            "Pounce Land Hit Howl Fall Downed GetUp Revive LookAtOwner Alert Sniff Sit SitIdle StandUp TailWag " +
            "Greeting Victory Mourning IdleListen IdleShake").Split(' ');
        int[] frames = { 192, 48, 36, 28, 24, 44, 30, 30, 48, 30, 30, 30, 46, 21, 22, 20, 48,
            48, 120, 50, 44, 92, 52, 132, 66, 156, 42, 72, 104, 128, 152, 140, 80 };
        Assert.That(clips.Keys, Is.EquivalentTo(names));
        var animator = Load<GameObject>(PrefabPath).GetComponentInChildren<Animator>(true);
        Assert.That(animator.avatar, Is.SameAs(Load<GameObject>(ModelPath).GetComponent<Animator>().avatar));
        Assert.That(animator.runtimeAnimatorController.animationClips.Distinct(), Is.EquivalentTo(
            clips.Values.Where(c => c.name is not ("HeavyBite" or "Victory" or "Mourning"))));
        for (int i = 0; i < names.Length; i++)
            Assert.That(clips[names[i]].length, Is.EqualTo(frames[i] / 60f).Within(0.001f), names[i]);
        GameObject model = Instance();
        Transform root = Bone(model, "Root");
        Vector3 position = root.localPosition;
        Quaternion rotation = root.localRotation;
        Vector3 scale = root.localScale;
        foreach (AnimationClip clip in clips.Values)
        {
            Assert.That(AnimationUtility.GetAnimationEvents(clip), Is.Empty, clip.name);
            Assert.That(clip.frameRate, Is.EqualTo(60f), clip.name);
            Assert.That(clip.isLooping, Is.EqualTo(new[] { "Idle", "Walk", "Trot", "Run", "Downed", "SitIdle", "TailWag" }.Contains(clip.name)), clip.name);
            Assert.That(AnimationUtility.GetCurveBindings(clip).Length, Is.GreaterThan(0), clip.name);
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                Assert.That(binding.path.Length == 0 || model.transform.Find(binding.path) != null, Is.True, $"{clip.name}: {binding.path}");
            }

            for (int frame = 0; frame <= Mathf.RoundToInt(clip.length * clip.frameRate); frame++)
            {
                clip.SampleAnimation(model, frame / clip.frameRate);
                Assert.That(Vector3.Distance(root.localPosition, position), Is.LessThan(0.0001f), clip.name);
                Assert.That(Quaternion.Angle(root.localRotation, rotation), Is.LessThan(0.01f), clip.name);
                Assert.That(Vector3.Distance(root.localScale, scale), Is.LessThan(0.0001f), clip.name);
            }
        }

        Assert.That(clips["Bite"].length, Is.EqualTo(0.5f).Within(0.001f));
        clips["Idle"].SampleAnimation(model, 0);
        Transform hips = Bone(model, "Pelvis");
        float standing = hips.position.y;
        clips["Pounce"].SampleAnimation(model, 0.175f);
        Assert.That(Bake(model).min.y, Is.GreaterThan(0.04f));
        clips["Fall"].SampleAnimation(model, clips["Fall"].length);
        Assert.That(hips.position.y, Is.LessThan(standing * 0.75f));
        Assert.That(Bake(model).min.y, Is.EqualTo(0f).Within(0.02f));
        clips["GetUp"].SampleAnimation(model, clips["GetUp"].length);
        Assert.That(hips.position.y, Is.EqualTo(standing).Within(0.01f));
    }

    [Test]
    public void ContactKeys_CloseTheJaw_AndLandContinuesPounce()
    {
        GameObject model = Instance();
        Transform jaw = Bone(model, "Jaw");
        Dictionary<string, AnimationClip> clips = Clips();
        foreach (string name in new[] { "Bite", "BiteLeft", "BiteRight" })
        {
            AnimationClip clip = clips[name];
            clip.SampleAnimation(model, 0f);
            Quaternion closed = jaw.localRotation;
            clip.SampleAnimation(model, 7f / 60f);
            Assert.That(Quaternion.Angle(closed, jaw.localRotation), Is.GreaterThan(30f));
            clip.SampleAnimation(model, clip.length * 0.3f);
            Assert.That(Quaternion.Angle(closed, jaw.localRotation), Is.LessThan(0.1f));
        }
        Transform[] bones = Body(model).bones;
        clips["Pounce"].SampleAnimation(model, 0.35f);
        Vector3[] end = bones.Select(b => b.position).ToArray();
        clips["Land"].SampleAnimation(model, 0f);
        for (int i = 0; i < bones.Length; i++)
            Assert.That(Vector3.Distance(bones[i].position, end[i]), Is.LessThan(0.001f), bones[i].name);
    }

    [TestCase("Walk", 1.8f, 25)]
    [TestCase("Trot", 2.7f, 15)]
    [TestCase("Run", 4f, 8)]
    public void LeftFrontSole_HoldsTheGroundDuringStance(string name, float speed, int frames)
    {
        GameObject model = Instance();
        var skin = Body(model);
        // The source sole marker is split by normals on import. Find it in the bind pose.
        Vector3 sole = new(-0.253f, 0f, 0.469f);
        Vector3[] bind = skin.sharedMesh.vertices;
        int index = Enumerable.Range(0, bind.Length)
            .OrderBy(i => Vector3.Distance(skin.transform.TransformPoint(bind[i]), sole)).First();
        AnimationClip clip = Clips()[name];
        var mesh = new Mesh();
        _created.Add(mesh);
        Vector3 first = default;
        for (int i = 0; i <= frames * 2; i++)
        {
            float t = i / 120f;
            clip.SampleAnimation(model, t);
            skin.BakeMesh(mesh);
            Vector3 point = skin.transform.TransformPoint(mesh.vertices[index]) + Vector3.forward * (speed * t);
            if (i == 0)
                first = point;
            Assert.That(Mathf.Abs(point.y), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(first, point), Is.LessThan(0.001f));
        }
    }

    [Test]
    public void Hound_StaysInBudget_EveryVertexWeighted()
    {
        SkinnedMeshRenderer body = Body(Load<GameObject>(ModelPath));
        Mesh mesh = body.sharedMesh;
        Assert.That(mesh.triangles.Length / 3, Is.EqualTo(5544));
        Assert.That(mesh.vertexCount, Is.LessThanOrEqualTo(6000));
        Assert.That(mesh.subMeshCount, Is.EqualTo(1));
        Assert.That(mesh.normals, Has.Length.EqualTo(mesh.vertexCount));
        byte[] counts = mesh.GetBonesPerVertex().ToArray();
        BoneWeight1[] weights = mesh.GetAllBoneWeights().ToArray();
        Assert.That(counts, Has.Length.EqualTo(mesh.vertexCount));
        Assert.That(weights.Select(w => w.boneIndex).Distinct().Count(), Is.EqualTo(36));
        int at = 0;
        for (int v = 0; v < counts.Length; v++)
        {
            Assert.That(counts[v], Is.InRange(1, 4), $"vertex {v}");
            float sum = 0;
            for (int k = 0; k < counts[v]; k++, at++)
            {
                BoneWeight1 weight = weights[at];
                Assert.That(float.IsFinite(weight.weight) && weight.weight > 0, Is.True);
                Assert.That(weight.boneIndex, Is.InRange(0, body.bones.Length - 1));
                Assert.That(body.bones[weight.boneIndex].name, Is.Not.EqualTo("Root").And.Not.EndsWith("Anchor"));
                sum += weight.weight;
            }

            Assert.That(sum, Is.EqualTo(1f).Within(0.001f), $"vertex {v}");
        }
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }

    private static SkinnedMeshRenderer Body(GameObject model) => model.GetComponentInChildren<SkinnedMeshRenderer>(true);
    private static Transform Bone(GameObject model, string name) => model.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
    private static Dictionary<string, AnimationClip> Clips() => AssetDatabase.LoadAllAssetsAtPath(ModelPath)
        .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);

    private GameObject Instance()
    {
        var instance = Object.Instantiate(Load<GameObject>(ModelPath));
        instance.hideFlags = HideFlags.HideAndDontSave;
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _created.Add(instance);
        return instance;
    }

    private Bounds Bake(GameObject model)
    {
        var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        _created.Add(mesh);
        SkinnedMeshRenderer renderer = Body(model);
        renderer.BakeMesh(mesh);
        Vector3[] points = mesh.vertices.Select(p => model.transform.InverseTransformPoint(renderer.transform.TransformPoint(p))).ToArray();
        Assert.That(points.All(p => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z)), Is.True);
        var bounds = new Bounds(points[0], Vector3.zero);
        foreach (Vector3 point in points)
        {
            bounds.Encapsulate(point);
        }

        return bounds;
    }

    private Texture2D Decode(string path)
    {
        var texture = new Texture2D(2, 2);
        _created.Add(texture);
        Assert.That(texture.LoadImage(File.ReadAllBytes(path)), Is.True);
        texture.filterMode = FilterMode.Point;
        return texture;
    }

    private static float Luma(Color c) => (0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b);

    // CIE 1976 L*a*b*, sRGB D65, matching the shipped Gravemaw paint check.
    private static Vector3 Lab(Color colour)
    {
        float r = Mathf.GammaToLinearSpace(colour.r), g = Mathf.GammaToLinearSpace(colour.g), b = Mathf.GammaToLinearSpace(colour.b);
        float x = F(((0.4124f * r) + (0.3576f * g) + (0.1805f * b)) / 0.95047f);
        float y = F((0.2126f * r) + (0.7152f * g) + (0.0722f * b));
        float z = F(((0.0193f * r) + (0.1192f * g) + (0.9505f * b)) / 1.08883f);
        return new Vector3((116 * y) - 16, 500 * (x - y), 200 * (y - z));

        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : (7.787f * t) + (16f / 116f);
    }
}
