using System;
using System.Globalization;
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

public sealed class DA08Stage
{
    private const string Project = "Assets/_Project/";
    private const string Portrait = PortraitBaker.Folder + "/Portrait_Dervish.png";
    private readonly string _output;
    private readonly Camera _camera;

    private DA08Stage(Camera camera, string output)
    {
        _camera = camera;
        _output = output;
    }

    public static void Run()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string root = File.ReadAllText("DA08.marker");
        string folder = Path.Combine(root, "Builds", "DA08");
        string label = Environment.GetEnvironmentVariable("DA08_LABEL");
        if (Path.GetFullPath(".") != Path.Combine(folder, "Lane") ||
            Environment.GetEnvironmentVariable("DA08_OUT") != folder ||
            !System.Text.RegularExpressions.Regex.IsMatch(label, "^[a-zA-Z0-9]+$"))
            throw new InvalidOperationException();
        string output = Path.Combine(folder, label);
        if (Directory.Exists(output))
            throw new IOException(output);
        Directory.CreateDirectory(output);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Project + "Prefabs/UI/CharacterStage.prefab");
            var stage = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var view = stage.GetComponent<CharacterPreview>();
            var camera = stage.GetComponentInChildren<Camera>(true);
            camera.scene = scene;
            var review = new DA08Stage(camera, output);
            view.Resize(1536, 1536);
            if (view.Texture.width != 1024 || view.Texture.height != 1024)
                throw new InvalidDataException("Texture cap");
            foreach (string name in new[] { "Ranger", "Beastmaster", "Dervish" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(Project + "Data/Characters/" + name + ".asset");
                if (label == "Approved")
                    typeof(CharacterPreview).GetMethod("ShowInHeroes").Invoke(view, new object[] { asset.ToLook() });
                else
                    view.Show(asset.ToLook());
                camera.enabled = false;
                var anim = view.Body.GetComponentInChildren<Animator>();
                if (anim.updateMode != AnimatorUpdateMode.UnscaledTime || anim.cullingMode != AnimatorCullingMode.AlwaysAnimate ||
                    view.Body.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m.enabled))
                    throw new InvalidDataException(name);
                anim.Rebind();
                anim.Update(0f);
                if (name != "Dervish")
                {
                    review.Shot(name);
                    continue;
                }
                if (view.Body.transform.localScale != Vector3.one * 0.66f ||
                    AssetDatabase.GetAssetPath(new SerializedObject(asset).FindProperty("_portrait").objectReferenceValue) != Portrait)
                    throw new InvalidDataException("Scale or override");
                if (label.StartsWith("Compare"))
                    review.Comparison(view, anim, folder);
                else if (label == "Bake")
                    review.Bake(view, stage);
                else
                    review.Sweep(view, anim);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // Alternate projection on this disposable review instance only. Restore after every pair.
    private void Comparison(CharacterPreview view, Animator anim, string folder)
    {
        int state = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
        var skin = view.Body.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = new Mesh();
        float authored = _camera.fieldOfView;
        try
        {
            foreach (var line in File.ReadLines(Path.Combine(folder, "proposal.csv")).Skip(1))
            {
                string[] fields = line.Split(',');
                int frame = int.Parse(fields[0]);
                int yaw = int.Parse(fields[1]);
                float proposal = float.Parse(fields[2]);
                view.Rotate(yaw - view.Body.transform.localEulerAngles.y);
                if (Mathf.Abs(Mathf.DeltaAngle(view.Body.transform.localEulerAngles.y, yaw)) > .01f)
                    throw new InvalidDataException("Cumulative rotation");
                anim.Play(state, 0, frame / 192f);
                anim.Update(0f);
                skin.BakeMesh(baked, true);
                foreach (float angle in new[] { authored, proposal, 29.5f })
                {
                    _camera.ResetProjectionMatrix();
                    _camera.fieldOfView = angle;
                    if (angle == 29.5f)
                    {
                        var projection = _camera.projectionMatrix;
                        projection.m12 -= 68f / 1024;
                        _camera.projectionMatrix = projection;
                    }
                    string name = $"{frame}-{yaw}-{angle}";
                    Shot(name);
                    var points = baked.vertices.Select(skin.transform.TransformPoint)
                        .Concat(view.Body.GetComponentsInChildren<MeshFilter>().SelectMany(
                            fan => fan.sharedMesh.vertices.Select(fan.transform.TransformPoint)))
                        .Select(p => _camera.WorldToViewportPoint(p)).ToArray();
                    File.AppendAllText(Path.Combine(_output, "check.csv"),
                        $"{name},{1024 * points.Min(p => p.x)},{1024 * (1 - points.Max(p => p.x))}," +
                        $"{1024 * points.Min(p => p.y)},{1024 * (1 - points.Max(p => p.y))}\n");
                }
                _camera.ResetProjectionMatrix();
                _camera.fieldOfView = authored;
            }
        }
        finally
        {
            _camera.ResetProjectionMatrix();
            _camera.fieldOfView = authored;
            Object.DestroyImmediate(baked);
        }
    }

    private void Bake(CharacterPreview view, GameObject stage)
    {
        if (view.Body.GetComponentInChildren<Animator>().runtimeAnimatorController.animationClips.Distinct().Count() != 30)
            throw new InvalidDataException("Expected full overlay");
        object Call(string method, params object[] args) =>
            typeof(PortraitBaker).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
        view.Body.transform.localRotation = Quaternion.identity;
        Call("Pose", view.Body);
        foreach (var renderer in stage.GetComponentsInChildren<Renderer>(true))
            if (!renderer.transform.IsChildOf(view.Body.transform) || renderer.name is "WarFan.l" or "WarFan.r")
                renderer.enabled = false;
        var bounds = (Bounds)Call("StandingBounds", view.Body.GetComponentInChildren<SkinnedMeshRenderer>());
        byte[] image = (byte[])Call("Render", _camera, view.Body, bounds);
        File.WriteAllBytes(Portrait, image);
        AssetDatabase.ImportAsset(Portrait, ImportAssetOptions.ForceSynchronousImport);
        File.WriteAllBytes(Path.Combine(_output, "Portrait.png"), image);
    }

    private void Shot(string name)
    {
        var active = RenderTexture.active;
        var rt = _camera.targetTexture;
        var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        try
        {
            _camera.Render();
            RenderTexture.active = rt;
            shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes(Path.Combine(_output, name + ".png"), shot.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = active;
            Object.DestroyImmediate(shot);
        }
    }

    private void Sweep(CharacterPreview view, Animator anim)
    {
        var body = view.Body;
        var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
        var fans = body.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray();
        if (fans.Length != 2 || fans.Any(f => !f.name.StartsWith("WarFan.")))
            throw new InvalidDataException("Fans");
        var props = fans.Select(f => f.sharedMesh.vertices).ToArray();
        var baked = new Mesh();
        var clip = anim.runtimeAnimatorController.animationClips.First(c => c.name == "Peaceful Idle");
        using var rows = new StreamWriter(Path.Combine(_output, "margins.csv"));
        rows.WriteLine("frame,seconds,yaw,part,left,right,bottom,top");
        try
        {
            int state = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            for (int frame = 0; frame <= 192; frame++)
            {
                anim.Play(state, 0, frame / 192f);
                anim.Update(0);
                if (anim.GetCurrentAnimatorClipInfo(0)[0].clip != clip)
                    throw new InvalidDataException("Default state");
                // Match PortraitBaker and the DA04 reference. The false branch double-counts
                // the visual scale here. Check the actual projected D13 quarter turns too.
                skin.BakeMesh(baked, true);
                var points = baked.vertices;
                for (int yaw = 0; yaw < 360; yaw += 5)
                {
                    Matrix4x4 projection = _camera.projectionMatrix * _camera.worldToCameraMatrix;
                    void Record(Transform part, Vector3[] vertices)
                    {
                        var matrix = projection * part.localToWorldMatrix;
                        float x0 = 1, x1 = -1, y0 = 1, y1 = -1;
                        foreach (var point in vertices)
                        {
                            Vector3 v = matrix.MultiplyPoint(point);
                            x0 = Math.Min(x0, v.x);
                            x1 = Math.Max(x1, v.x);
                            y0 = Math.Min(y0, v.y);
                            y1 = Math.Max(y1, v.y);
                        }
                        rows.WriteLine($"{frame},{frame * clip.length / 192:R},{yaw},{part.name},{512 * (1 + x0):R},{512 * (1 - x1):R},{512 * (1 + y0):R},{512 * (1 - y1):R}");
                    }
                    Record(skin.transform, points);
                    for (int i = 0; i < fans.Length; i++)
                        Record(fans[i].transform, props[i]);
                    if ((frame == 0 && yaw % 90 == 0) || (frame % 8 == 0 && yaw == 90))
                        Shot($"stage-{yaw}-{frame}");
                    view.Rotate(5);
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(baked);
        }
    }
}
