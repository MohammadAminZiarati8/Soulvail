using System.Linq;
using NUnit.Framework;
using Soulvail.Game.Authoring;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaRenderingTests
{
    private const string Root = "Assets/_Project/";

    [Test]
    public void EffectGroupsOnlyOptIntoSupportedBlends()
    {
        var scene = EditorSceneManager.OpenPreviewScene(Root + "Scenes/Run.unity");
        try
        {
            var scope = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Soulvail.Game.Composition.RunScope>(true)).Single();
            var data = new SerializedObject(scope);
            var shader = (Shader)data.FindProperty("_arenaAlpha").objectReferenceValue;
            Assert.AreEqual("Soulvail/Arena alpha", shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var materials = data.FindProperty("_batchMaterials");
            int effects = 0;
            for (int i = 0; i < materials.arraySize; i++)
            {
                var material = (Material)materials.GetArrayElementAtIndex(i).objectReferenceValue;
                if (material.renderQueue <= (int)RenderQueue.GeometryLast)
                    continue;
                Assert.AreEqual((int)RenderQueue.Transparent, material.renderQueue, material.name);
                Assert.AreEqual((float)BlendMode.SrcAlpha, material.GetFloat("_SrcBlend"), material.name);
                Assert.AreEqual((float)BlendMode.OneMinusSrcAlpha, material.GetFloat("_DstBlend"), material.name);
                Assert.AreEqual(0f, material.GetFloat("_ZWrite"), material.name);
                effects++;
            }
            Assert.Greater(effects, 1);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void DressingIncludesEveryAuthoredVertexAndBannerWeightInFloorSpace()
    {
        var floor = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Arenas/Arena_Greybox.prefab");
        var data = new SerializedObject(floor.GetComponent<Soulvail.Game.Arena.ArenaView>());
        var mesh = (Mesh)data.FindProperty("_dressing").objectReferenceValue;
        var material = (Material)data.FindProperty("_dressingMaterial").objectReferenceValue;
        var pieces = floor.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.GetComponent<MeshRenderer>()?.sharedMaterial == material).ToArray();
        Assert.AreEqual("M_CloudBell", material.name);
        Assert.AreEqual(7, pieces.Length);
        Assert.AreEqual(1, mesh.subMeshCount);
        Assert.AreEqual(pieces.Sum(f => f.sharedMesh.GetIndexCount(0)), mesh.GetIndexCount(0));
        Assert.AreEqual(pieces.Sum(f => f.sharedMesh.vertexCount), mesh.vertexCount);
        var positions = mesh.vertices;
        var colors = mesh.colors32;
        Assert.AreEqual(positions.Length, colors.Length);
        int start = 0;
        foreach (var piece in pieces)
        {
            var matrix = floor.transform.worldToLocalMatrix * piece.transform.localToWorldMatrix;
            var original = piece.sharedMesh.vertices;
            var paint = piece.sharedMesh.colors32;
            for (int i = 0; i < original.Length; i++)
            {
                if ((positions[start + i] - matrix.MultiplyPoint3x4(original[i])).sqrMagnitude > 1e-8f ||
                    !colors[start + i].Equals(paint[i]))
                    Assert.Fail($"Rebake dressing for {piece.name}, vertex {i}");
            }
            start += original.Length;
        }
    }

    [Test]
    public void PackedHudPreservesBoundsPivotBordersAndUnknownArt()
    {
        var atlas = AssetDatabase.LoadAssetAtPath<ArenaHudAtlas>(Root + "Data/ArenaHudAtlas.asset");
        var sources = new SerializedObject(atlas).FindProperty("_sources");
        var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/UI/ArenaHud.png");
        Assert.IsNotNull(sheet);
        Assert.Greater(sources.arraySize, 0);
        Assert.IsNull(atlas.For(null));
        for (int i = 0; i < sources.arraySize; i++)
        {
            var source = (Sprite)sources.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsNotNull(source);
            var sprite = atlas.For(source);
            Assert.AreSame(sheet, sprite.texture, source.name);
            Assert.AreEqual(source.name, sprite.name);
            // PackTextures rounds normalized rectangles to whole texels on both axes.
            Vector2 expected = source.rect.size * (sprite.pixelsPerUnit / source.pixelsPerUnit);
            Assert.That((expected - sprite.rect.size).magnitude, Is.LessThanOrEqualTo(2f), source.name);
            Assert.That((source.pivot / source.rect.size - sprite.pivot / sprite.rect.size).magnitude,
                Is.LessThan(.001f), source.name);
            Assert.That((source.border / source.pixelsPerUnit - sprite.border / sprite.pixelsPerUnit).magnitude,
                Is.LessThan(.001f), source.name);
            Assert.AreSame(sprite, atlas.For(sprite));
        }
    }
}
