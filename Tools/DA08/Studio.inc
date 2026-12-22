using System;
using System.IO;
using System.Linq;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class DA08Studio
{
    public static void Run()
    {
        string output = Path.Combine(File.ReadAllText("DA08.marker"), "Builds", "DA08");
        string label = Environment.GetEnvironmentVariable("DA08_LABEL");
        if (Environment.GetEnvironmentVariable("DA08_OUT") != output || Path.GetFullPath(".") != Path.Combine(output, "Lane") ||
            !System.Text.RegularExpressions.Regex.IsMatch(label, "^Studio[A-Za-z0-9]+$"))
            throw new InvalidOperationException();
        string folder = Path.Combine(output, label);
        if (Directory.Exists(folder))
            throw new IOException(folder);
        Directory.CreateDirectory(folder);
        foreach (string hero in new[] { "Ranger", "Beastmaster", "Dervish" })
            Show(hero, folder);
    }

    private static void Show(string name, string folder)
    {
        const string prefix = "Assets/_Project/";
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var stage = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                prefix + "Prefabs/UI/CharacterStage.prefab"), scene);
            var view = stage.GetComponent<CharacterPreview>();
            var camera = stage.GetComponentInChildren<Camera>(true);
            camera.scene = scene;
            view.Resize(960, 960);
            var look = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(prefix + "Data/Characters/" + name + ".asset").ToLook();
            view.Show(look);
            var body = view.Body;
            body.transform.localScale = look.Body.transform.localScale;
            var anim = body.GetComponentInChildren<Animator>();
            anim.Rebind();
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.Update(0f);
            anim.enabled = false;
            if (name == "Dervish")
                anim.runtimeAnimatorController.animationClips.First(c => c.name == "Peaceful Idle").SampleAnimation(body, 0);
            camera.enabled = false;
            foreach (var r in stage.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(body.transform))
                    r.enabled = false;
            var props = body.GetComponentsInChildren<Renderer>().Where(r => r.enabled &&
                r.GetComponentsInParent<Transform>().Any(t => t.name is "WarFan.l" or "WarFan.r" or "Bow" or "axe_1handed")).ToArray();
            if (props.Length == 0)
                throw new InvalidDataException("No visible equipment on " + name);
            var meshes = new System.Collections.Generic.List<Mesh>();
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled))
            {
                var baked = new Mesh();
                meshes.Add(baked);
                skin.BakeMesh(baked, true);
                var weights = skin.sharedMesh.boneWeights;
                var bones = skin.bones;
                var points = baked.vertices;
                if (weights.Length == points.Length)
                {
                    using var data = new StreamWriter(Path.Combine(folder, name + "-verts.csv"), true);
                    for (int i = 0; i < points.Length; i++)
                    {
                        Vector3 p = skin.transform.TransformPoint(points[i]) - body.transform.position;
                        var weight = weights[i];
                        data.WriteLine(FormattableString.Invariant(
                            $"{i},{bones[weight.boneIndex0].name},{p.x:R},{p.y:R},{p.z:R}"));
                    }
                }
                var sample = new GameObject("Frozen sample");
                sample.transform.SetParent(skin.transform, false);
                sample.layer = skin.gameObject.layer;
                sample.AddComponent<MeshFilter>().sharedMesh = baked;
                sample.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
            }
            camera.orthographic = true;
            camera.orthographicSize = 1.56f;
            camera.backgroundColor = new Color(.22f, .27f, .32f, 0f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = body.transform.position + new Vector3(0, 1.12f, 5);
            camera.transform.rotation = Quaternion.Euler(0, 180, 0);
            var previous = RenderTexture.active;
            var image = new Texture2D(960, 960, TextureFormat.RGBA32, false);
            void Frame(string key)
            {
                camera.Render();
                RenderTexture.active = view.Texture;
                image.ReadPixels(new Rect(0, 0, 960, 960), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + "-" + key + ".png"), image.EncodeToPNG());
                RenderTexture.active = previous;
            }
            foreach (bool armed in new[] { true, false })
            {
                foreach (var r in props)
                    r.enabled = armed;
                foreach (int yaw in new[] { 0, 40, 90, 180, 270 })
                {
                    body.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                    var vertices = body.GetComponentsInChildren<MeshFilter>()
                        .Where(f => f.GetComponent<MeshRenderer>() is { enabled: true })
                        .SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
                    var bounds = new Bounds(vertices[0], Vector3.zero);
                    foreach (var p in vertices)
                        bounds.Encapsulate(p);
                    var plane = vertices.Select(camera.WorldToViewportPoint).ToArray();
                    File.AppendAllText(Path.Combine(folder, "bounds.csv"), FormattableString.Invariant(
                        $"{name},{armed},{yaw},{props.Length},{body.transform.lossyScale.x:R},{bounds.size.x:R},{bounds.size.y:R},{bounds.size.z:R},{bounds.min.y - body.transform.position.y:R},{plane.Min(p => p.x):R},{plane.Max(p => p.x):R},{plane.Min(p => p.y):R},{plane.Max(p => p.y):R}\n"));
                    Frame((armed ? "armed-" : "bare-") + yaw);
                }
            }
            Object.DestroyImmediate(image);
            foreach (var mesh in meshes)
                Object.DestroyImmediate(mesh);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
