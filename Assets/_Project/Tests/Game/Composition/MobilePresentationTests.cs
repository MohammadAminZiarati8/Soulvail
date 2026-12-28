using System.Linq;
using NUnit.Framework;
using Soulvail.Game.Composition;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tier = Soulvail.Game.Composition.MobilePresentation.Tier;

namespace Soulvail.Tests.Game.Composition;

public sealed class MobilePresentationTests
{
    [TestCase(0, 8, 50, Tier.Low)]
    [TestCase(12000, 0, 50, Tier.Low)]
    [TestCase(12000, 8, 0, Tier.Low)]
    [TestCase(4999, 8, 50, Tier.Low)]
    [TestCase(5000, 6, 45, Tier.Mid)]
    [TestCase(8999, 8, 50, Tier.Mid)]
    [TestCase(12000, 8, 45, Tier.Mid)]
    [TestCase(9000, 8, 50, Tier.High)]
    public void MissingAndBoundaryCapabilities(int memory, int cores, int shaders, Tier tier)
    {
        Assert.AreEqual(tier, MobilePresentation.Classify(memory, cores, shaders));
        var profile = new MobilePresentation(tier);
        Assert.AreEqual(tier == Tier.Low ? 30 : 60, profile.FrameRate(false));
        Assert.AreEqual(30, profile.FrameRate(true));
    }

    [TestCase(Tier.Low, 0, 30)]
    [TestCase(Tier.Mid, 1, 60)]
    [TestCase(Tier.High, 1, 60)]
    public void SceneHandoffAndResume(Tier tier, int lights, int rate)
    {
        var policy = new MobilePresentation(tier);
        int originalRate = Application.targetFrameRate;
        float scale = Time.timeScale;
        try
        {
            Time.timeScale = 1;
            for (int pass = 0; pass < 2; pass++)
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var all = new Light[3];
                    for (int i = 0; i < all.Length; i++)
                    {
                        var root = new GameObject("Light");
                        SceneManager.MoveGameObjectToScene(root, scene);
                        all[i] = root.AddComponent<Light>();
                        all[i].type = i == 0 ? LightType.Point : LightType.Directional;
                        all[i].shadows = LightShadows.Hard;
                    }
                    policy.Apply(scene);
                    policy.Apply(scene);
                    Assert.IsFalse(all[0].enabled);
                    Assert.AreEqual(lights, all.Count(light => light.enabled));
                    Assert.IsTrue(all.All(light => light.shadows == LightShadows.None));
                    Assert.AreEqual(rate, Application.targetFrameRate);
                    using var pause = new RunPause();
                    pause.Pause(PauseReason.Menu);
                    policy.RefreshRate();
                    Assert.AreEqual(30, Application.targetFrameRate);
                    pause.Resume(PauseReason.Menu);
                    Assert.AreEqual(rate, Application.targetFrameRate);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }
        finally
        {
            Application.targetFrameRate = originalRate;
            Time.timeScale = scale;
        }
    }

    [Test]
    public void SharedProjectileBodiesSupportInstancing()
    {
        foreach (var name in new[] { "Arrow", "PitcherSpit" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Projectiles/{name}.prefab");
            var bodies = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.IsTrue(bodies.Any(body => body.sharedMaterial.enableInstancing &&
                body.sharedMaterial.renderQueue <= (int)UnityEngine.Rendering.RenderQueue.GeometryLast &&
                body.GetComponent<MeshFilter>().sharedMesh.subMeshCount == 1), name);
        }
    }

    [TestCase("Vfx/StunSparks", 3)]
    [TestCase("Vfx/SlowFrost", 1)]
    [TestCase("Projectiles/PitcherSpit", 3)]
    public void SmallEffectsUseBoundedGeometry(string path, int count)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{path}.prefab");
        var meshes = prefab.GetComponentsInChildren<MeshFilter>(true).Select(filter => filter.sharedMesh)
            .Concat(prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)
                .Where(renderer => renderer.renderMode == ParticleSystemRenderMode.Mesh)
                .Select(renderer => renderer.mesh)).ToArray();
        Assert.AreEqual(count, meshes.Length);
        foreach (var mesh in meshes)
        {
            Assert.AreEqual(1, mesh.subMeshCount);
            Assert.That(mesh.GetIndexCount(0) / 3, Is.InRange(1u, 80u));
        }
    }

    [Test]
    public void MobilePipelineAndSceneCamerasStayWithinLightingBudget()
    {
        var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Mobile_RPAsset.asset"));
        foreach (var field in new[] { "m_MainLightShadowsSupported", "m_AdditionalLightShadowsSupported",
                     "m_RequireDepthTexture", "m_RequireOpaqueTexture" })
            Assert.IsFalse(pipeline.FindProperty(field).boolValue, field);
        Assert.IsTrue(pipeline.FindProperty("m_UseSRPBatcher").boolValue);
        foreach (var name in new[] { "Boot", "Menu", "Run" })
        {
            string path = $"Assets/_Project/Scenes/{name}.unity";
            StringAssert.DoesNotContain("m_RenderPostProcessing: 1", System.IO.File.ReadAllText(path));
        }
    }
}
