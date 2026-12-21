using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Soulvail.Editor.Heroes;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class DA04Studio
{
    private readonly string _dir;
    private readonly bool _before;
    public DA04Studio(string dir, bool before)
    {
        _dir = dir;
        _before = before;
        Directory.CreateDirectory(dir);
    }

    private void Capture(Camera camera, string name)
    {
        var active = RenderTexture.active;
        var rt = camera.targetTexture;
        var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        camera.Render();
        RenderTexture.active = rt;
        shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        File.WriteAllBytes(Path.Combine(_dir, name + ".png"), shot.EncodeToPNG());
        RenderTexture.active = active;
        Object.DestroyImmediate(shot);
    }

    public void Show(string name)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var stage = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/CharacterStage.prefab"), scene);
            var view = stage.GetComponent<CharacterPreview>();
            var camera = stage.GetComponentInChildren<Camera>(true);
            camera.scene = scene;
            view.Resize(960, 960);
            var asset = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/_Project/Data/Characters/" + name + ".asset");
            var look = asset.ToLook();
            view.Show(look);
            var body = view.Body;
            var animator = body.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Update(0);
            animator.enabled = false;
            if (name == "Dervish" && _before)
                animator.runtimeAnimatorController.animationClips.First(c => c.name == "Peaceful Idle").SampleAnimation(body, 0);
            if (!_before)
            {
                foreach (var t in look.Body.GetComponentsInChildren<Transform>(true).Skip(1))
                {
                    var copy = body.transform.Find(AnimationUtility.CalculateTransformPath(t, look.Body.transform));
                    copy.SetLocalPositionAndRotation(t.localPosition, t.localRotation);
                    copy.localScale = t.localScale;
                }
            }
            camera.enabled = false;
            if (name == "Dervish")
            {
                if (Mathf.Abs(body.transform.localScale.x - .66f) > .0001f)
                    throw new InvalidDataException();
                var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var pts = baked.vertices.Select(skin.transform.TransformPoint).ToArray();
                var world = new Bounds(pts[0], Vector3.zero);
                foreach (var p in pts)
                    world.Encapsulate(p);
                world.Expand(Vector3.up * (world.size.y * .05f));
                File.WriteAllText(Path.Combine(_dir, "margin.csv"), "");
                for (int i = 0; i < 4; i++)
                {
                    var projected = pts.Select(p => camera.WorldToViewportPoint(body.transform.parent.TransformPoint(Quaternion.Euler(0, 90 * i, 0) * body.transform.parent.InverseTransformPoint(p)))).ToList();
                    foreach (var fan in body.GetComponentsInChildren<MeshFilter>())
                        projected.AddRange(fan.sharedMesh.vertices.Select(v => camera.WorldToViewportPoint(fan.transform.TransformPoint(v))));
                    File.AppendAllText(Path.Combine(_dir, "margin.csv"), $"{i},{projected.Min(p => p.x)},{projected.Max(p => p.x)},{projected.Min(p => p.y)},{projected.Max(p => p.y)}\n");
                    Capture(camera, "Preview" + i);
                    view.Rotate(90);
                }
                Object.DestroyImmediate(baked);
                foreach (var mr in stage.GetComponentsInChildren<MeshRenderer>())
                    mr.enabled = false;
                var render = typeof(PortraitBaker).GetMethod("Render", BindingFlags.NonPublic | BindingFlags.Static);
                File.WriteAllBytes(Path.Combine(_dir, "Portrait.png"), (byte[])render.Invoke(null, new object[] { camera, body, world }));
                foreach (var mr in body.GetComponentsInChildren<MeshRenderer>())
                    mr.enabled = true;
                camera.targetTexture = view.Texture;
            }
            foreach (var r in stage.GetComponentsInChildren<Renderer>().Where(r => !r.transform.IsChildOf(body.transform)))
                r.enabled = false;
            body.transform.localScale = look.Body.transform.localScale;
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var frozen = new GameObject("Sample");
                frozen.transform.SetParent(skin.transform, false);
                frozen.layer = skin.gameObject.layer;
                frozen.AddComponent<MeshFilter>().sharedMesh = baked;
                frozen.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
            }
            camera.orthographic = true;
            camera.orthographicSize = 1.48f;
            camera.backgroundColor = new Color(.64f, .65f, .7f, 1);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = body.transform.position + new Vector3(0, 1.12f, 5);
            camera.transform.rotation = Quaternion.Euler(0, 180, 0);
            foreach (int angle in new[] { 0, 40, 90, 180, 270 })
            {
                body.transform.localRotation = Quaternion.Euler(0, angle, 0);
                Capture(camera, name + angle);
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
