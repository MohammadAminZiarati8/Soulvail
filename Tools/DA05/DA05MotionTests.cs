using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

public sealed class DA05MotionTests
{
    private const float Step = 1f / 120;
    private const float Travel = 1.71072f;
    private readonly bool _sixteen = Environment.GetEnvironmentVariable("DA05_DIRECTIONS") == "16";
    private const string Prefab = "Assets/_Project/Prefabs/Characters/Dervish.prefab";
    private PlayerView _player;
    private DervishAnimatorView _view;
    private Animator _anim;
    private DomainEventHub _hub;
    private SkinnedMeshRenderer _skin;
    private Transform[] _feet;
    private Transform[] _fans;
    private Mesh _mesh;
    private Vector3[] _prop;
    private readonly List<Vector3> _points = new();
    private readonly string _out = System.Environment.GetEnvironmentVariable("DA05_OUT");
    private BinaryWriter _stream;
    private StreamWriter _samples;
    private StreamWriter _trace;

    [SetUp]
    public void Prepare()
    {
        Assert.That(File.Exists("DA05.marker"));
        _player = new GameObject("Directional measurement").AddComponent<PlayerView>();
        _player.Teleport(Vector3.zero);
        var hero = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), _player.transform);
        _anim = hero.GetComponent<Animator>();
        _view = hero.GetComponent<DervishAnimatorView>();
        _hub = new DomainEventHub();
        _view.Construct(_hub, _player, null);
        _skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _anim.Rebind();
        _anim.Update(0);
        Transform[] Pair(string name) => hero.GetComponentsInChildren<Transform>()
            .Where(t => t.name == name + ".l" || t.name == name + ".r").OrderBy(t => t.name).ToArray();
        _feet = Pair("foot");
        _fans = Pair("WarFan");
        _prop = _fans[0].GetComponent<MeshFilter>().sharedMesh.vertices;
        _mesh = new Mesh();
        Assert.That(_anim.transform.lossyScale.y, Is.EqualTo(.87f).Within(.00001f));
    }

    [TearDown]
    public void Restore()
    {
        _stream?.Dispose();
        _samples?.Dispose();
        _trace?.Dispose();
        UnityEngine.Object.DestroyImmediate(_mesh);
        UnityEngine.Object.DestroyImmediate(_player.gameObject);
        _hub.Dispose();
    }

    private static Vector3 Heading(float degrees) => Quaternion.Euler(0, degrees, 0) * Vector3.forward;
    private void Advance(float speed, float angle, float facing, float dt)
    {
        Vector3 velocity = Heading(angle) * speed;
        Vector3 aim = Heading(facing);
        _player.Apply(new PlayerMoveIntent(new V3(velocity.x, 0, velocity.z), new V3(aim.x, 0, aim.z)), dt);
        // The empty fixture has no floor. Keep the sample origin fixed to avoid
        // floating point cancellation after thousands of gravity steps.
        _player.transform.position = Vector3.zero;
        _view.Step(dt);
        _anim.Update(0);
        _anim.Update(dt);
    }

    private void Target(bool has) => _hub.Publish(new TargetChanged(has ? 2 : -1, false, false, -1));
    private void Seek(float phase)
    {
        _anim.Play("Base Layer.Locomotion", 0, phase);
        _anim.Update(0);
    }

    private void Write(Vector3 p)
    {
        _stream.Write(p.x);
        _stream.Write(p.y);
        _stream.Write(p.z);
    }

    private void Bake(string key, int index, float seconds)
    {
        var root = _anim.transform;
        var matrix = root.worldToLocalMatrix * _skin.transform.localToWorldMatrix;
        // Undo the renderer scale in the baked coordinates before comparing
        // against the root-local rigid props. Apply Run scale once in analysis.
        _skin.BakeMesh(_mesh, true);
        _mesh.GetVertices(_points);
        int outside = 0;
        var bounds = _skin.localBounds;
        foreach (var v in _points)
        {
            if (!bounds.Contains(v))
                outside++;
            Write(matrix.MultiplyPoint3x4(v));
        }
        foreach (var fan in _fans)
        {
            matrix = root.worldToLocalMatrix * fan.localToWorldMatrix;
            foreach (var v in _prop)
                Write(matrix.MultiplyPoint3x4(v));
            Write(matrix.MultiplyPoint3x4(Vector3.zero));
            Write(matrix.MultiplyVector(Vector3.right).normalized);
            Write(matrix.MultiplyVector(Vector3.up).normalized);
            Write(matrix.MultiplyVector(Vector3.forward).normalized);
        }
        foreach (var bone in _skin.bones)
            Write(root.InverseTransformPoint(bone.position));
        var state = _anim.GetCurrentAnimatorStateInfo(0);
        _samples.WriteLine(FormattableString.Invariant($"{key},{index},{seconds:R},{outside},{root.InverseTransformPoint(_feet[0].position).x:R},{root.InverseTransformPoint(_feet[1].position).x:R},{state.normalizedTime:R},{_anim.GetFloat("Guard"):R},{_anim.GetFloat("MoveX"):R},{_anim.GetFloat("MoveZ"):R},{state.length:R}"));
    }

    [Test]
    public void BakeLocomotionAndTransitions()
    {
        if (System.Environment.GetEnvironmentVariable("DA05_LABEL") != "Probe")
            Assert.Ignore("Opt-in geometry export in the Probe run");
        _stream = new BinaryWriter(File.Create(Path.Combine(_out, "baked.bin")));
        _samples = new StreamWriter(Path.Combine(_out, "samples.csv"));
        _samples.WriteLine("study,frame,time,outside,ankleL,ankleR,phase,guard,x,z,length");
        foreach (float speed in new[] { 3.1f, 3.41f })
        {
            float cycle = Travel / speed;
            string pace = speed > 3.2f ? "Fast" : "Base";
            int bearings = _sixteen ? 32 : 16;
            for (int j = 0; j < bearings; j++)
            {
                float bearing = 360f * j / bearings;
                Target(bearing % 45 >= 22.5f);
                Advance(speed, bearing, 0, .3f);
                Seek(0);
                for (int i = 0; i <= 72; i++)
                {
                    if (i > 0)
                        Advance(speed, bearing, 0, cycle / 72);
                    Bake(pace + j, i, cycle * i / 72);
                }
            }
            foreach (int sign in new[] { -1, 1 })
                foreach (bool rotateAim in new[] { false, true })
                {
                    Target(false);
                    Advance(0, 0, 0, .3f);
                    Seek(rotateAim ? .5f : 0);
                    for (int i = 0; i <= 240; i++)
                    {
                        float t = i * Step;
                        Target(i >= 15 && i < 53 || i >= 60 && i < 150);
                        float v = Mathf.Clamp01(Mathf.Min(t / .06f, (1.45f - t) / .08f));
                        float yaw = sign * 720 * Mathf.Clamp(t - .15f, 0, 1);
                        Advance(speed * v, rotateAim ? 0 : yaw, rotateAim ? yaw : 0, Step);
                        Bake(pace + (rotateAim ? "Aim" : "Turn") + sign, i, t);
                    }
                }
        }
        for (int j = 0; j < 3; j++)
        {
            Target(j == 1);
            Advance(0, 0, 0, .32f);
            Seek(0);
            _anim.Play("Upper Body.Guard", 1, 0);
            for (int i = 0; i <= (j == 0 ? 384 : 288); i++)
            {
                if (j == 2)
                    Target(i >= 15 && i < 62 || i >= 76 && i < 166);
                Advance(0, 0, 0, Step);
                Bake("Idle" + j, i, i * Step);
            }
        }
    }

    [Test]
    public void SupportAtBothSpeeds()
    {
        string label = System.Environment.GetEnvironmentVariable("DA05_LABEL");
        _trace = new StreamWriter(Path.Combine(_out, label + "-support.csv"));
        _trace.WriteLine("speed,bearing,side,index,time,phase,drift,dx,dy,dz");
        float worst = 0;
        foreach (float speed in new[] { 3.1f, 3.41f })
        {
            int headings = _sixteen ? 128 : 16;
            for (int j = 0; j < headings; j++)
            {
                float angle = 360f * j / headings;
                float cycle = Travel / speed;
                Target(angle % 45 < 22.5f);
                Advance(speed, angle, 0, .31f);
                for (int side = 0; side < 2; side++)
                {
                    Seek(side == 0 ? .95f : .45f);
                    Vector3 Local() => _feet[side].position - _player.Position;
                    Vector3 start = Local();
                    for (int i = 0; i <= 20; i++)
                    {
                        if (i > 0)
                            Advance(speed, angle, 0, cycle * .005f);
                        float t = cycle * i * .005f;
                        Vector3 error = Local() - start + Heading(angle) * (speed * t);
                        float phase = _anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        _trace.WriteLine(FormattableString.Invariant($"{speed},{angle},{side},{i},{t:R},{phase:R},{error.magnitude:R},{error.x:R},{error.y:R},{error.z:R}"));
                        worst = Mathf.Max(worst, error.magnitude);
                    }
                }
            }
        }
        Assert.That(worst, Is.LessThan(.006f));
    }
}

