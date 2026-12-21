using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Object = UnityEngine.Object;

// Editor only. Installed exclusively in a marked disposable review lane.
public sealed class DA04Audit
{
    private const string Root = "Assets/_Project/";
    private const string Art = Root + "Art/Characters/";
    private const string Body = Art + "Dervish/Dervish.fbx";
    private const string Fan = Art + "Dervish/WarFan.fbx";
    private const string Prefab = Root + "Prefabs/Characters/Dervish.prefab";
    private const string Paint = Root + "Materials/Characters/M_Dervish.mat";
    private const string Atlas = Art + "Textures/T_Dervish_Albedo.png";
    private const string Takes = Root + "Animation/Clips/A_Dervish.fbx";
    private const string Controller = Root + "Animation/Controllers/AC_Dervish.controller";
    private const string Portrait = Root + "Art/UI/Heroes/Portrait_Dervish.png";
    private readonly string _label = Environment.GetEnvironmentVariable("DA04_LABEL");
    private readonly string _dir = Environment.GetEnvironmentVariable("DA04_OUT");
    private readonly List<string> _ids = new();
    private readonly List<string> _details = new();
    private string PathFor(string suffix) => Path.Combine(_dir, _label + suffix);

    public static void Run()
    {
        if (!File.Exists("DA04.marker"))
            throw new InvalidOperationException();
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var audit = new DA04Audit();
        audit.Inspect();
        if (audit._label == "B")
            new DA04Probe(audit._dir).Run();
        if (audit._label == "Baseline" || audit._label == "Review")
        {
            var studio = new DA04Studio(audit.PathFor("Studio"), audit._label == "Baseline");
            studio.Show("Dervish");
            if (audit._label == "Baseline")
            { studio.Show("Ranger"); studio.Show("Beastmaster"); }
        }
    }

    private static void Require(bool ok, string description)
    {
        if (!ok)
            throw new InvalidDataException(description);
    }

    private static string Id(Object obj)
    {
        Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long id), obj.name);
        return guid + " " + id;
    }

    private void Inspect()
    {
        foreach (var path in new[] { Body, Fan, Atlas, Paint, Prefab })
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var hero = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        var animator = hero.GetComponent<Animator>();
        Require(animator.avatar.isValid && !animator.isHuman && !animator.applyRootMotion, "Avatar");
        if (_label != "D04")
            Require(animator.runtimeAnimatorController == controller, "Controller");
        var paths = new[] { Body, Fan, Atlas, Paint, Prefab, Takes, Controller, Portrait }
            .Concat(Directory.GetFiles(Root + "Animation/Masks", "*Dervish*.mask").Select(p => p.Replace('\\', '/')));
        foreach (var path in paths)
        {
            Require(File.Exists(path), path);
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path).Where(x => x))
            {
                Transform tr = item is GameObject go ? go.transform : (item as Component)?.transform;
                string name = tr ? AnimationUtility.CalculateTransformPath(tr, tr.root) : item.name;
                _ids.Add(path + " " + Id(item) + " " + item.GetType().Name + " " + name);
            }
            if (AssetImporter.GetAtPath(path) is ModelImporter m)
                _details.Add($"{path} {m.globalScale} {m.importNormals} {m.animationType} {m.optimizeGameObjects} {m.avatarSetup}");
        }
        foreach (var t in hero.GetComponentsInChildren<Transform>(true))
        {
            Require(t.localScale.x > 0 && t.localScale.y > 0 && t.localScale.z > 0, t.name);
            _details.Add($"T {AnimationUtility.CalculateTransformPath(t, hero.transform)} {t.localPosition:F8} {t.localRotation:F8} {t.localScale:F8}");
        }
        foreach (var mod in PrefabUtility.GetPropertyModifications(hero) ?? Array.Empty<PropertyModification>())
        {
            Require(mod.target, mod.propertyPath);
            _details.Add($"Override {Id(mod.target)} {mod.propertyPath} {mod.value} {(mod.objectReference ? Id(mod.objectReference) : "-")}");
        }
        Require(hero.GetComponentsInChildren<Component>(true).All(c => c), "Missing script");
        foreach (var dep in AssetDatabase.GetDependencies(Prefab).OrderBy(x => x))
        {
            Require(AssetDatabase.AssetPathToGUID(dep).Length > 0, dep);
            _details.Add("Dep " + dep);
        }
        foreach (var layer in controller.layers)
        {
            var mask = layer.avatarMask;
            _details.Add($"Layer {layer.name} {mask}");
            if (!mask)
                continue;
            for (int i = 0; i < mask.transformCount; i++)
            {
                var path = mask.GetTransformPath(i);
                _details.Add($"Mask {path} {mask.GetTransformActive(i)}");
                Require(path == "" || hero.transform.Find(path), path);
            }
        }
        var clips = controller.animationClips.Distinct().ToArray();
        Require(clips.Length == 22, "Clips " + clips.Length);
        foreach (var clip in clips)
        {
            Require(clip.events.Length == 0, clip.name);
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                Require(b.path == "" || hero.transform.Find(b.path), b.path);
                _details.Add($"Curve {clip.name} {b.path} {b.propertyName}");
            }
        }
        foreach (var p in new[] { Prefab, Root + "Prefabs/Player/Bodies/Ranger.prefab", Root + "Prefabs/Characters/Beastmaster.prefab" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            foreach (var r in asset.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh)
                    continue;
                _details.Add($"Mesh {p} {r.name} {r.enabled} {r.gameObject.activeSelf} {mesh.vertexCount} {mesh.triangles.Length / 3} {mesh.bindposes.Length} {r.sharedMaterials.Length} {r.localBounds} {mesh.boneWeights.Select(w => w.weight3 > 0 ? 4 : w.weight2 > 0 ? 3 : w.weight1 > 0 ? 2 : 1).DefaultIfEmpty().Max()}");
            }
        }
        File.WriteAllLines(PathFor(".ids"), _ids.OrderBy(x => x));
        File.WriteAllLines(PathFor(".txt"), _details);
        var skin = AssetDatabase.LoadAssetAtPath<GameObject>(Body).GetComponentInChildren<SkinnedMeshRenderer>();
        File.WriteAllLines(PathFor(".bones"), skin.bones.Select((b, i) => b.name + " " + skin.sharedMesh.bindposes[i].ToString("F8").Replace("\n", " ")));
        WriteMesh(skin.sharedMesh, "body");
        WriteMesh(AssetDatabase.LoadAssetAtPath<GameObject>(Fan).GetComponentInChildren<MeshFilter>().sharedMesh, "fan");
    }

    private void WriteMesh(Mesh mesh, string key)
    {
        using var w = new BinaryWriter(File.Create(PathFor("." + key)));
        var indices = mesh.triangles;
        w.Write(mesh.vertexCount);
        w.Write(indices.Length);
        foreach (var i in indices)
            w.Write(i);
        foreach (var v in mesh.vertices.Concat(mesh.normals))
        { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        foreach (var v in mesh.uv)
        { w.Write(v.x); w.Write(v.y); }
        foreach (var v in mesh.boneWeights)
        { w.Write(v.boneIndex0); w.Write(v.weight0); w.Write(v.boneIndex1); w.Write(v.weight1); }
    }
}
