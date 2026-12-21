using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Playables;
using UnityEngine.Animations;
using Object = UnityEngine.Object;

// Each transition is a disposable stress test. No clips, keys or scene assets are written.
public sealed class DA04Probe
{
    private readonly Dictionary<string, Dictionary<string, Quaternion>> _pose = new();
    private readonly Dictionary<string, float> _height = new();
    private readonly Dictionary<string, Transform> _bones;
    private readonly Animator _animator;
    private readonly SkinnedMeshRenderer _skin;
    private readonly GameObject _hero;
    private readonly Mesh _baked = new();
    private readonly Transform[] _fans;
    private readonly Transform[] _rest;
    private readonly Vector3[] _points;
    private readonly string _dir;

    public DA04Probe(string dir)
    {
        _dir = dir;
        _hero = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/Dervish.prefab"));
        _hero.transform.localScale = Vector3.one;
        _animator = _hero.GetComponent<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _skin = _hero.GetComponentInChildren<SkinnedMeshRenderer>();
        _rest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Dervish/Dervish.fbx").transform.Find("Rig_Medium").GetComponentsInChildren<Transform>();
        _bones = _hero.GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
        _fans = new[] { _bones["WarFan.l"], _bones["WarFan.r"] };
        _points = _fans[0].GetComponent<MeshFilter>().sharedMesh.vertices;
        foreach (var line in File.ReadLines(Path.Combine(dir, "probe.tsv")))
        {
            var a = line.Split(' ');
            if (!_pose.ContainsKey(a[0]))
                _pose.Add(a[0], new());
            _height[a[0]] = float.Parse(a[1]);
            _pose[a[0]][a[2]] = new Quaternion(float.Parse(a[3]), float.Parse(a[4]), float.Parse(a[5]), float.Parse(a[6]));
        }
    }

    private void Apply(string a, string b, float t)
    {
        _animator.Update(0);
        foreach (var r in _rest)
        {
            var x = _bones[r.name];
            x.localScale = r.localScale;
            x.localPosition = r.localPosition;
            x.localRotation = r.name == "Rig_Medium" ? r.localRotation : Quaternion.Slerp(_pose[a][r.name], _pose[b][r.name], t);
        }
        _bones["root"].position += Vector3.up * Mathf.Lerp(_height[a], _height[b], t);
    }

    private void Aim(string side, string upper, string lower, string end, Vector3 target, Vector3 pole)
    {
        var a = _bones[upper + side];
        var b = _bones[lower + side];
        var c = _bones[end + side];
        var u = b.position - a.position;
        var v = c.position - b.position;
        var ray = target - a.position;
        float d = ray.magnitude;
        if (d > u.magnitude + v.magnitude)
            throw new InvalidDataException(upper + " reach " + d);
        float h = (u.sqrMagnitude - v.sqrMagnitude + d * d) / (2 * d);
        var bend = ray.normalized * h + Vector3.ProjectOnPlane(pole, ray).normalized * Mathf.Sqrt(u.sqrMagnitude - h * h);
        a.rotation = Quaternion.FromToRotation(u, bend) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, target - b.position) * b.rotation;
    }

    private void Stress(string key, float t)
    {
        const float track = .08316f / .87f;
        void Bend(string n, Vector3 axis, float angle) => _bones[n].Rotate(axis, angle * t, Space.World);
        switch (key)
        {
            case "FlexFit":
            case "Flex":
                if (key == "FlexFit")
                    Bend("upperarm.l", Vector3.up, 47);
                Bend("upperarm.l", Vector3.back, key == "Flex" ? 52 : 34);
                Bend("lowerarm.r", Vector3.down, 105);
                Bend("wrist.r", Vector3.forward, 48);
                Bend("upperleg.l", Vector3.left, 64);
                Bend("lowerleg.l", Vector3.right, 108);
                Bend("foot.l", Vector3.left, 31);
                break;
            case "Recoil":
                Bend("chest", Vector3.left, 9);
                Bend("head", Vector3.left, 6);
                Bend("Ponytail1", Vector3.right, 11);
                Bend("Ponytail2", Vector3.left, 9);
                Bend("Ponytail3", Vector3.left, 13);
                Bend("Upperribbon1", Vector3.up, 9);
                Bend("Lowerribbon1", Vector3.up, 6);
                Bend("Upperribbon2", Vector3.forward, 10);
                Bend("Lowerribbon2", Vector3.forward, 11);
                foreach (var n in new[] { "Longsash", "Fronttab", "Backtab" })
                {
                    Bend(n + "1", Vector3.right, n == "Backtab" ? 11 : -10);
                    Bend(n + "2", Vector3.right, n == "Backtab" ? 8 : -9);
                }
                break;
            case "Fall":
                Bend("root", Vector3.forward, 90);
                _skin.BakeMesh(_baked);
                float y = Mathf.Min(_baked.vertices.Min(v => _skin.transform.TransformPoint(v).y), _fans.Min(f => _points.Min(v => f.TransformPoint(v).y)));
                _bones["root"].position -= Vector3.up * y;
                break;
            case "Track":
                _bones["hips"].position += Vector3.down * .10f;
                foreach (var side in new[] { ".l", ".r" })
                {
                    var foot = _bones["foot" + side];
                    var rotation = foot.rotation;
                    float sign = side == ".l" ? -1 : 1;
                    Aim(side, "upperleg", "lowerleg", "foot", new Vector3(track * sign, .14524f, (t - .5f) * .16f * 1.71072f / .87f * sign), new Vector3(.42f * sign, 0, 1));
                    foot.rotation = rotation;
                }
                break;
            case "CrossFit":
            case "Cross":
                foreach (var side in new[] { ".l", ".r" })
                {
                    var w = _bones["wrist" + side];
                    bool left = side == ".l";
                    var target = left ? new Vector3(.064f, 1.01f, .399f) : new Vector3(-.06f, 1.16f, .245f);
                    var pole = new Vector3(left ? -1 : 1, -1, .3f);
                    if (key == "CrossFit")
                    {
                        target = left ? new Vector3(.012f, 1.10f, .44f) : new Vector3(-.055f, .92f, .308f);
                        pole = new Vector3(left ? -1 : 1, -.38f, 1);
                    }
                    Aim(side, "upperarm", "lowerarm", "wrist", Vector3.Lerp(w.position, target, t), pole);
                }
                break;
        }
    }

    // Two depth planes. Resolve each segment from stock directly to avoid Euler order drift.
    private void Crossing(float t, int variant)
    {
        Apply("Rest", "Rest", 0);
        foreach (var side in new[] { ".l", ".r" })
        {
            bool left = side == ".l";
            float sign = left ? 1 : -1;
            var upper = _bones["upperarm" + side];
            var lower = _bones["lowerarm" + side];
            var wrist = _bones["wrist" + side];
            Quaternion a = upper.rotation, b = lower.rotation, c = wrist.rotation;
            Quaternion Point(float yaw, float pitch, float roll = 0) =>
                Quaternion.AngleAxis(sign * yaw * t, Vector3.up) *
                Quaternion.AngleAxis(-sign * pitch * t, Vector3.forward) *
                Quaternion.AngleAxis(roll * t, Vector3.right);
            float h = variant % 3;
            float roll = variant / 3 * 27;
            upper.rotation = Point(82 + h * 3, left ? 7 : -18) * a;
            lower.rotation = Point(147 + h * 3, left ? 13 : -12) * b;
            wrist.rotation = Point(133, left ? 26 : -18, roll) * c;
        }
    }

    public void Run()
    {
        using var output = new BinaryWriter(File.Create(Path.Combine(_dir, "baked.bin")));
        using var log = new StreamWriter(Path.Combine(_dir, "samples.csv"));
        log.WriteLine("study,frame,time,outside,ankleL,ankleR");
        void Record(string study, int i, float time)
        {
            _skin.BakeMesh(_baked);
            var vertices = _baked.vertices.Select(_skin.transform.TransformPoint).ToArray();
            var bounds = _skin.bounds;
            log.WriteLine($"{study},{i},{time},{vertices.Count(p => !bounds.Contains(p))},{_bones["foot.l"].position.x},{_bones["foot.r"].position.x}");
            void Write(Vector3 p)
            { output.Write(p.x); output.Write(p.y); output.Write(p.z); }
            foreach (var p in vertices)
                Write(p);
            foreach (var f in _fans)
            {
                foreach (var p in _points)
                    Write(f.TransformPoint(p));
                Write(f.position);
                Write(f.right);
                Write(f.up);
                Write(f.forward);
            }
            foreach (var b in _skin.bones)
                Write(b.position);
        }
        Record("Prefab", 0, 0);
        foreach (var name in _pose.Keys)
        {
            Apply(name, name, 0);
            Record(name, 0, 0);
        }
        foreach (var (a, b) in new[] { ("Peace", "Combat"), ("Combat", "Guard"), ("Guard", "Draw"), ("Draw", "Spread"), ("Spread", "Glide"), ("Glide", "Peace") })
            for (int i = 1; i <= 30; i++)
            {
                Apply(a, b, i / 30f);
                Record(a + "-" + b, i, i / 120f);
            }
        foreach (var key in new[] { "Track", "Cross", "Recoil", "Flex", "Fall", "CrossFit", "FlexFit" })
            for (int i = 0; i <= 36; i++)
            {
                string start = key.StartsWith("Flex") ? "Rest" : key.StartsWith("Cross") ? "Combat" : "Peace";
                Apply(start, start, 0);
                Stress(key, i / 36f);
                Record(key, i, i / 120f);
            }
        Apply("Rest", "Rest", 0);
        for (int variant = 0; variant < 12; variant++)
        {
            for (int i = 0; i <= 36; i++)
            {
                Crossing(i / 36f, variant);
                Record("Sweep" + variant, i, i / 120f);
            }
        }
        Apply("Rest", "Rest", 0);
        var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/KayKit/Animations/Rig_Medium/Rig_Medium_MovementBasic.fbx").OfType<AnimationClip>().Single(c => c.name == "Running_A");
        var graph = PlayableGraph.Create("Raw");
        var playable = AnimationClipPlayable.Create(graph, clip);
        AnimationPlayableOutput.Create(graph, "Stock", _animator).SetSourcePlayable(playable);
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        graph.Play();
        for (int i = 0; i <= Mathf.FloorToInt(clip.length * 120); i++)
        {
            playable.SetTime(i / 120.0);
            graph.Evaluate(0);
            Record("Running_A", i, i / 120f);
            // Stock take has independent socket keys for a different weapon.
            foreach (var r in _rest.Where(x => x.name.StartsWith("handslot.")))
            {
                _bones[r.name].SetLocalPositionAndRotation(r.localPosition, r.localRotation);
                _bones[r.name].localScale = r.localScale;
            }
            Record("NeutralSlots", i, i / 120f);
            var tab = _bones["Backtab1"];
            var q = tab.localRotation;
            foreach (int relief in new[] { 35, 55, 75 })
            {
                tab.Rotate(Vector3.right, relief, Space.World);
                Record("Panel" + relief, i, i / 120f);
                tab.localRotation = q;
            }
        }
        graph.Destroy();
        Object.DestroyImmediate(_hero);
        Object.DestroyImmediate(_baked);
    }
}
