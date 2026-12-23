#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Soulvail.Core.Run;
using Soulvail.Game.Views;
using UnityEngine;

namespace Soulvail.Tests.PlayMode.Support;

/// <summary>Optional unrounded 120 Hz inputs for Tools/B04. No disk work in a normal preview.</summary>
internal sealed class BladePoseSamples : System.IDisposable
{
    private readonly Transform _root;
    private readonly MeshFilter[] _fans;
    private readonly SkinnedMeshRenderer _body;
    private readonly Mesh _mesh;
    private readonly StreamWriter _samples;
    private readonly BinaryWriter _baked;
    private readonly Vector3[][] _props;

    internal BladePoseSamples(DervishAnimatorView pose, MeshFilter[] fans, string mode)
    {
        string path = System.Environment.GetEnvironmentVariable("SOULVAIL_BLADE_BAKE");
        if (string.IsNullOrEmpty(path) || mode != "mode.jungle")
            return;
        Directory.CreateDirectory(path);
        _root = pose.transform;
        _fans = fans;
        _body = pose.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name != "Glide Pearl");
        _mesh = new Mesh();
        _samples = new StreamWriter(Path.Combine(path, "samples.csv"));
        _samples.WriteLine("study,frame,time,glide,angle,charges");
        _baked = new BinaryWriter(File.Create(Path.Combine(path, "baked.bin")));
        Export(_body.sharedMesh, Path.Combine(path, "B.body"));
        var vertices = Export(fans[0].sharedMesh, Path.Combine(path, "B.fan"));
        _props = new[] { vertices, vertices };
    }

    private static Vector3[] Export(Mesh mesh, string file)
    {
        using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var v = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
        using var indices = new Unity.Collections.NativeArray<int>((int)mesh.GetIndexCount(0), Unity.Collections.Allocator.Temp);
        data[0].GetVertices(v);
        data[0].GetIndices(indices, 0);
        using var stream = new BinaryWriter(File.Create(file));
        stream.Write(v.Length);
        stream.Write(indices.Length);
        foreach (int i in indices)
            stream.Write(i);
        var points = v.ToArray();
        stream.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(points.AsSpan()));
        return points;
    }

    internal void Sample(string label, int frame, RunState state)
    {
        if (_baked == null)
            return;
        _samples.WriteLine(FormattableString.Invariant(
            $"{label},{frame},{state.Time:R},{state.GlideProgress:R},{state.Orbit.Angle:R},{state.TranceRemaining}"));
        // Match the unscaled rigid vertices. The sweep applies 0.87 once to both.
        _body.BakeMesh(_mesh, true);
        var points = _mesh.vertices;
        Write(_body.transform, points);
        for (int i = 0; i < _fans.Length; i++)
            Write(_fans[i].transform, _props[i]);
    }

    private void Write(Transform source, Vector3[] points)
    {
        var matrix = _root.worldToLocalMatrix * source.localToWorldMatrix;
        foreach (var point in points)
        {
            var v = matrix.MultiplyPoint3x4(point);
            _baked.Write(v.x);
            _baked.Write(v.y);
            _baked.Write(v.z);
        }
    }

    public void Dispose()
    {
        _baked?.Dispose();
        _samples?.Dispose();
        if (_mesh != null)
            UnityEngine.Object.DestroyImmediate(_mesh);
    }
}
#endif
