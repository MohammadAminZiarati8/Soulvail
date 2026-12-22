using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Soulvail.Tests.Game.Art;

public sealed class DervishBodyTests
{
    private const string Root = "Assets/_Project/";
    private const string Art = Root + "Art/Characters/";
    private const string Model = Art + "Dervish/Dervish.fbx";
    private const string Fan = Art + "Dervish/WarFan.fbx";
    private const string Atlas = Art + "Textures/T_Dervish_Albedo.png";
    private const string Paint = Root + "Materials/Characters/M_Dervish.mat";
    private const string Prefab = Root + "Prefabs/Characters/Dervish.prefab";
    private const string Ranger = "Assets/ThirdParty/KayKit/Adventurers/Characters/Ranger.fbx";

    private readonly List<Object> _temporary = new();

    [TearDown]
    public void CleanUp()
    {
        foreach (Object item in _temporary)
        {
            Object.DestroyImmediate(item);
        }

        _temporary.Clear();
    }

    [Test]
    public void Import_GenericBodyAndRigidProp_NoClipsOrRootMotion()
    {
        var body = (ModelImporter)AssetImporter.GetAtPath(Model);
        Assert.That(body.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
        Assert.That(body.avatarSetup, Is.EqualTo(ModelImporterAvatarSetup.CreateFromThisModel));
        Assert.That(body.optimizeGameObjects, Is.False);
        Assert.That(((ModelImporter)AssetImporter.GetAtPath(Fan)).animationType,
            Is.EqualTo(ModelImporterAnimationType.None));

        foreach (string path in new[] { Model, Fan })
        {
            Assert.That(((ModelImporter)AssetImporter.GetAtPath(path)).importAnimation, Is.False);
            Assert.That(AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>(), Is.Empty);
        }

        Animator animator = Asset(Prefab).GetComponentsInChildren<Animator>(true).Single();
        Assert.That(animator.avatar.isValid, Is.True);
        Assert.That(animator.isHuman, Is.False);
        Assert.That(animator.applyRootMotion, Is.False);
    }

    [Test]
    public void ImportedRestTransforms_MatchEveryRigMediumPath()
    {
        Transform source = Asset(Ranger).transform;
        Transform[] reference = source.Find("Rig_Medium").GetComponentsInChildren<Transform>(true);
        Assert.That(reference, Has.Length.EqualTo(24)); // armature and 23 joints
        foreach (Transform original in reference)
        {
            string path = AnimationUtility.CalculateTransformPath(original, source);
            Transform bone = Asset(Model).transform.Find(path);
            Assert.That(bone, Is.Not.Null, path);
            Assert.That(Vector3.Distance(bone.localPosition, original.localPosition), Is.LessThan(0.001f), path);
            Assert.That(Quaternion.Angle(bone.localRotation, original.localRotation), Is.LessThan(0.1f), path);
            Assert.That(Vector3.Distance(bone.localScale, original.localScale), Is.LessThan(0.001f), path);
            Assert.That(Asset(Prefab).transform.Find(path), Is.Not.Null, path);
        }
    }

    [Test]
    public void Skin_HasValidBindMatricesAndAtMostTwoInfluences()
    {
        var skin = Asset(Model).GetComponentsInChildren<SkinnedMeshRenderer>().Single();
        Mesh mesh = skin.sharedMesh;
        Matrix4x4[] bind = mesh.bindposes;
        Transform[] bones = skin.bones;
        Assert.That(bind.Length, Is.EqualTo(bones.Length));
        for (int i = 0; i < bind.Length; i++)
        {
            Matrix4x4 delta = skin.transform.worldToLocalMatrix * bones[i].localToWorldMatrix * bind[i];
            for (int j = 0; j < 4; j++)
            {
                Assert.That(Vector4.Distance(delta.GetColumn(j), Matrix4x4.identity.GetColumn(j)),
                    Is.LessThan(0.001f), bones[i].name);
            }
        }

        BoneWeight[] weights = mesh.boneWeights;
        Assert.That(weights.Length, Is.EqualTo(mesh.vertexCount));
        Assert.That(weights.All(w => w.weight0 > 0 && w.weight1 >= 0 && w.weight2 == 0 && w.weight3 == 0
            && Mathf.Abs(w.weight0 + w.weight1 - 1) < 0.0001f), Is.True);
        var used = weights.SelectMany(w => w.weight1 > 0
            ? new[] { w.boneIndex0, w.boneIndex1 } : new[] { w.boneIndex0 }).Distinct()
            .Select(i => bones[i].name).ToArray();
        Assert.That(used, Has.None.StartsWith("handslot"));
        foreach (string chain in new[] { "Ponytail", "Upperribbon", "Lowerribbon", "Fronttab", "Backtab", "Longsash" })
        {
            Transform first = Bone(Asset(Model), chain + "1");
            string parent = chain switch
            {
                "Fronttab" => "upperleg.l",
                "Backtab" => "upperleg.r",
                "Longsash" => "hips",
                _ => "head",
            };
            Assert.That(first.parent.name, Is.EqualTo(parent));
            Assert.That(first.Find(chain + "2"), Is.Not.Null);
            Assert.That(used, Does.Contain(chain + "1").And.Contain(chain + "2"));
        }
    }

    [Test]
    public void BothOpenFans_ShareOnePropWithMirroredGrips()
    {
        GameObject hero = Asset(Prefab);
        Mesh prop = Asset(Fan).GetComponentInChildren<MeshFilter>().sharedMesh;
        Assert.That(hero.GetComponentsInChildren<MeshRenderer>(true), Has.Length.EqualTo(2));
        foreach (string side in new[] { ".l", ".r" })
        {
            Transform slot = Bone(hero, "handslot" + side);
            Transform grip = slot.Find("WarFan" + side);
            Assert.That(grip.localPosition.magnitude, Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(grip.localScale, Vector3.one), Is.LessThan(0.0001f));
            Assert.That(grip.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(prop));
            Assert.That(grip.GetComponent<MeshRenderer>().enabled, Is.True);
            Vector3 outward = grip.TransformVector(prop.bounds.center);
            Assert.That(outward.x * Mathf.Sign(slot.position.x), Is.GreaterThan(0.12f));
            Assert.That(Mathf.Abs(grip.up.y), Is.EqualTo(0.148f).Within(0.008f));
        }

        Transform left = Bone(hero, "WarFan.l");
        Transform right = Bone(hero, "WarFan.r");
        foreach (Vector3 point in new[] { Vector3.zero, prop.bounds.center })
        {
            Vector3 mirrored = Vector3.Reflect(left.TransformPoint(point), Vector3.right);
            Assert.That(Vector3.Distance(mirrored, right.TransformPoint(point)), Is.LessThan(0.001f));
        }
    }

    [Test]
    public void BladeGeometry_SevenBroadPointsInThreePairsAndOneCentre()
    {
        Mesh mesh = Asset(Fan).GetComponentInChildren<MeshFilter>().sharedMesh;
        Vector3[] vertices = mesh.vertices;
        // Flat shading splits each tip into multiple coincident vertices.
        Vector3[] tips = vertices.Where(v => v.magnitude > 0.5f).Distinct().OrderBy(v => v.z).ToArray();
        Assert.That(tips, Has.Length.EqualTo(7));
        Assert.That(Mathf.Abs(tips[3].z), Is.LessThan(0.001f));
        int[] triangles = mesh.triangles;
        for (int i = 0; i < tips.Length; i++)
        {
            Vector3 tip = tips[i];
            Assert.That(Vector3.Distance(Vector3.Reflect(tip, Vector3.forward), tips[6 - i]), Is.LessThan(0.001f));
            Assert.That(tip.x, Is.LessThan(-0.09f));
            Vector3 tangent = Vector3.Cross(tip.normalized, Vector3.up);
            var baseWidths = new List<float>();
            for (int j = 0; j < triangles.Length; j += 3)
            {
                if (vertices[triangles[j]] != tip && vertices[triangles[j + 1]] != tip && vertices[triangles[j + 2]] != tip)
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    baseWidths.Add(Vector3.Dot(vertices[triangles[j + k]], tangent));
                }
            }

            Assert.That(baseWidths.Max() - baseWidths.Min(), Is.EqualTo(2 * 0.13f * 0.5375f).Within(0.00001f));
        }
    }

    [Test]
    public void Prefab_ResolvesDependenciesAndSharesOneOpaqueAtlasWithoutCyan()
    {
        GameObject hero = Asset(Prefab);
        var material = AssetDatabase.LoadAssetAtPath<Material>(Paint);
        Assert.That(material.mainTexture, Is.EqualTo(AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas)));
        Assert.That(material.GetTag("RenderType", false), Is.EqualTo("Opaque"));
        Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
        string[] dependencies = AssetDatabase.GetDependencies(Prefab);
        Assert.That(dependencies, Is.SupersetOf(new[] { Model, Fan, Paint, Atlas }));
        Assert.That(hero.GetComponentsInChildren<Component>(true).All(c => c != null), Is.True);
        Renderer[] renderers = hero.GetComponentsInChildren<Renderer>(true);
        Assert.That(renderers, Has.Length.EqualTo(3));
        foreach (Renderer renderer in renderers)
        {
            Assert.That(renderer.sharedMaterials, Is.EqualTo(new[] { material }));
            Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.subMeshCount, Is.EqualTo(1));
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
        }

        var atlas = Keep(new Texture2D(2, 2));
        Assert.That(atlas.LoadImage(File.ReadAllBytes(Atlas)), Is.True);
        foreach (Color32 pixel in atlas.GetPixels32().Distinct())
        {
            Color.RGBToHSV(pixel, out float hue, out float saturation, out _);
            Assert.That(hue * 360f is >= 160f and <= 210f && saturation > 0.2f, Is.False, pixel.ToString());
        }
    }

    [Test]
    public void Prefab_StandsOnFloorWithinHeroHeightAndCullingBounds()
    {
        GameObject hero = Keep(Object.Instantiate(Asset(Prefab)));
        Assert.That(hero.transform.localScale, Is.EqualTo(Vector3.one * 0.87f));
        float scale = hero.transform.localScale.y;
        hero.transform.localScale = Vector3.one;
        var skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = Keep(new Mesh());
        skin.BakeMesh(baked);
        Vector3[] points = baked.vertices.Select(skin.transform.TransformPoint).ToArray();
        Assert.That(points.Min(p => p.y), Is.EqualTo(0f).Within(0.003f));
        Assert.That(points.Max(p => p.y) * scale, Is.EqualTo(2.0542f).Within(0.001f));
        Assert.That(points.All(skin.bounds.Contains), Is.True);
        foreach (string side in new[] { ".l", ".r" })
        {
            Vector3 grip = Bone(hero, "handslot" + side).position;
            Assert.That(points.Min(p => Vector3.Distance(p, grip)), Is.LessThan(0.05f));
        }
    }

    [Test]
    public void ExtremeBends_KeepSkinAndSocketsAttached()
    {
        GameObject hero = Keep(Object.Instantiate(Asset(Prefab)));
        hero.transform.localScale = Vector3.one;
        var skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = Keep(new Mesh());
        Bone(hero, "upperarm.l").Rotate(0, 0, -70, Space.World);
        Bone(hero, "lowerarm.l").Rotate(0, 75, 0, Space.World);
        Bone(hero, "wrist.r").Rotate(55, 0, 0, Space.World);
        Bone(hero, "upperleg.l").Rotate(-65, 0, 0, Space.World);
        Bone(hero, "lowerleg.l").Rotate(105, 0, 0, Space.World);
        Bone(hero, "spine").Rotate(15, 35, 0, Space.World);
        skin.BakeMesh(baked);
        Vector3[] points = baked.vertices.Select(skin.transform.TransformPoint).ToArray();
        Assert.That(points.All(skin.bounds.Contains), Is.True);
        foreach (string side in new[] { ".l", ".r" })
        {
            foreach (string joint in new[] { "upperarm", "wrist", "lowerleg", "foot", "handslot" })
            {
                Vector3 p = Bone(hero, joint + side).position;
                Assert.That(points.Min(v => Vector3.Distance(v, p)), Is.LessThan(0.16f), joint + side);
            }

            Assert.That(Vector3.Distance(Bone(hero, "WarFan" + side).position, Bone(hero, "handslot" + side).position),
                Is.LessThan(0.001f));
        }
    }

    [Test]
    public void KayKitStride_BindsAndBendsBothLegsAtStockLength()
    {
        const string movement = "Assets/ThirdParty/KayKit/Animations/Rig_Medium/Rig_Medium_MovementBasic.fbx";
        AnimationClip stride = AssetDatabase.LoadAllAssetsAtPath(movement).OfType<AnimationClip>()
            .Single(clip => clip.name == "Running_A");
        GameObject hero = Keep(Object.Instantiate(Asset(Prefab)));
        hero.transform.localScale = Vector3.one;
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(stride))
        {
            Assert.That(binding.path.Length == 0 || hero.transform.Find(binding.path) != null, Is.True, binding.path);
        }

        // Every stock path must bind directly, including translations.
        Transform[] joints = { Bone(hero, "hips"), Bone(hero, "lowerleg.l"), Bone(hero, "lowerleg.r"),
            Bone(hero, "foot.l"), Bone(hero, "foot.r") };
        foreach (Transform t in Asset(Model).transform.Find("Rig_Medium").GetComponentsInChildren<Transform>())
        {
            Assert.That(Vector3.Distance(Bone(hero, t.name).localPosition, t.localPosition), Is.LessThan(0.00001f), t.name);
        }

        var skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = Keep(new Mesh());
        var separation = new List<float>();
        for (int i = 0; i < 12; i++)
        {
            stride.SampleAnimation(hero, stride.length * i / 12);
            skin.BakeMesh(baked);
            Vector3[] points = baked.vertices.Select(skin.transform.TransformPoint).ToArray();
            Assert.That(points.All(skin.bounds.Contains), Is.True, $"Frame {i}");
            foreach (Transform foot in joints.Skip(3))
            {
                Assert.That(points.Min(p => Vector3.Distance(p, foot.position)), Is.LessThan(0.15f), foot.name);
            }

            separation.Add(joints[3].position.z - joints[4].position.z);
        }

        Assert.That(separation.Min(), Is.LessThan(-0.2f));
        Assert.That(separation.Max(), Is.GreaterThan(0.2f));
    }

    [Test]
    public void StockPivotProbe_RejectsMisalignment()
    {
        GameObject hero = Keep(Object.Instantiate(Asset(Prefab)));
        foreach (string side in new[] { ".l", ".r" })
        {
            Transform slot = Bone(hero, "handslot" + side);
            Transform fan = slot.Find("WarFan" + side);
            bool Centered() => Vector3.Distance(slot.position, fan.position) < 0.00001f;
            Assert.That(Centered(), Is.True);
            fan.localPosition += Vector3.up * 0.002f;
            Assert.That(Centered(), Is.False);
            foreach (var pair in new[] { ("ThighEnd", "lowerleg"), ("ShinEnd", "foot") })
            {
                Assert.That(Vector3.Distance(Bone(hero, pair.Item1 + side).position,
                    Bone(hero, pair.Item2 + side).position), Is.LessThan(0.00001f));
            }
        }
    }

    private T Keep<T>(T obj) where T : Object
    {
        _temporary.Add(obj);
        return obj;
    }

    private static GameObject Asset(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

    private static Transform Bone(GameObject hero, string name) =>
        hero.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
}
