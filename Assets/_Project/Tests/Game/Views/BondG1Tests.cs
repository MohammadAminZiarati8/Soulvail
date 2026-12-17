using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Views;

[TestFixture]
public sealed class BondG1Tests
{
    private const string Project = "Assets/_Project/";
    private const string Models = Project + "Art/Pets/Evolution/";
    private const string Takes = Project + "Animation/Clips/SoulBond/";

    [TestCase("Actions_Wild", "Wild", 8)]
    [TestCase("Actions_Dire", "Dire", 53)]
    [TestCase("Actions_Fenrir", "Fenrir", 55)]
    [TestCase("Mount", "Mount", 21)]
    [TestCase("Rider", "Rider", 21)]
    public void Takes_HaveMatchingRigAndSampleAnimatedSkin(string file, string role, int count)
    {
        string path = Takes + file + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
        Assert.That(importer.resampleCurves || importer.optimizeGameObjects, Is.False);
        Assert.That(importer.preserveHierarchy, Is.True);
        Assert.That(importer.animationCompression, Is.EqualTo(ModelImporterAnimationCompression.KeyframeReduction));
        Assert.That(new[] { importer.animationRotationError, importer.animationPositionError, importer.animationScaleError },
            Is.All.EqualTo(0.05f));
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Assert.That(clips.Count, Is.EqualTo(count));
        string body = role switch
        {
            "Wild" => Project + "Art/Pets/Guardian.fbx",
            "Mount" => Models + "Fenrir.fbx",
            "Rider" => path,
            _ => Models + role + ".fbx"
        };
        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(body));
        var mesh = new Mesh();
        try
        {
            var avatar = model.GetComponent<Animator>().avatar;
            Assert.That(avatar.isValid && !avatar.isHuman, Is.True);
            var bones = model.GetComponentsInChildren<Transform>();
            var root = bones.Single(t => t.name == (role == "Rider" ? "root" : "Root"));
            var start = root.position;
            var orientation = root.rotation;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(skin.bones.Length, Is.EqualTo(skin.sharedMesh.bindposes.Length));
            Assert.That(skin.bones.All(t => t != null), Is.True);
            if (role != "Rider")
            {
                foreach (string anchor in new[] { "CollarAnchor", "BackArmorAnchor", "ChestArmorAnchor", "RiderAnchor", "SaddleAnchor" })
                    Assert.That(bones.Single(t => t.name == anchor).IsChildOf(root), Is.True);
                Assert.That(bones.Single(t => t.name == "Head").position.z, Is.Positive);
            }

            foreach (var take in importer.clipAnimations)
            {
                var clip = clips[take.name];
                Assert.That(clip.name, Is.EqualTo(take.takeName.Split('|').Last()).And.StartWith(role + "."));
                Assert.That(clip.frameRate, Is.EqualTo(60));
                Assert.That(clip.length * 60, Is.EqualTo(take.lastFrame - take.firstFrame).Within(1));
                Assert.That(clip.events, Is.Empty);
                var paths = AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct().ToArray();
                Assert.That(paths.Length, Is.GreaterThan(15));
                foreach (string binding in paths)
                {
                    if (binding.Contains("/Free."))
                    {
                        Assert.That(role, Is.EqualTo("Mount"));
                        Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path).transform.Find(binding), Is.Not.Null);
                        Assert.That(skin.bones.Any(t => t.name == binding.Split('/').Last()), Is.False);
                        continue;
                    }
                    Assert.That(model.transform.Find(binding), Is.Not.Null, binding);
                }
                clip.SampleAnimation(model, clip.length * 0.5f);
                Assert.That(Vector3.Distance(start, root.position), Is.LessThan(0.0001f), clip.name);
                Assert.That(Quaternion.Angle(orientation, root.rotation), Is.LessThan(0.1f), clip.name);
                skin.BakeMesh(mesh);
                Assert.That(mesh.bounds.size.sqrMagnitude, Is.InRange(0.01f, 64f), clip.name);
            }
        }
        finally
        {
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(model);
        }
    }

    [Test]
    public void PaletteAndGuardian_KeepSeparateReferences()
    {
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "Atlas.png");
        var material = AssetDatabase.LoadAssetAtPath<Material>(Project + "Materials/Pets/SoulBond/M_Bond.mat");
        Assert.That(material.GetTexture("_BaseMap") == atlas, Is.True);
        Assert.That(atlas.width, Is.EqualTo(256));
        Assert.That(atlas.height, Is.EqualTo(256));
        Assert.That(atlas.mipmapCount, Is.EqualTo(9));
        Assert.That(((TextureImporter)AssetImporter.GetAtPath(Models + "Atlas.png")).sRGBTexture, Is.True);
        Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Tack.fbx")
            .GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.Null);
        Assert.That(AssetDatabase.GUIDToAssetPath("758f3235570544342820a469a43e8fe9"), Is.EqualTo(Project + "Art/Pets/Guardian.fbx"));
        var hound = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath("c36791b06fa96a2468ad7e93d624ec53"));
        Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(hound.GetComponentInChildren<Animator>().runtimeAnimatorController)),
            Is.EqualTo("209ce8d9ef09a024b82e12a3a4638110"));
    }
}
