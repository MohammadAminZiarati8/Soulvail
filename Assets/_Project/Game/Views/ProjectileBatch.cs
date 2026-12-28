using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Soulvail.Game.Views;

/// <summary>One opaque projectile mesh and material. Trails, glow and custom tints keep their renderers.</summary>
internal sealed class ProjectileBatch
{
    private readonly Mesh _mesh;
    private readonly Material _material;
    private readonly int _layer;
    private readonly Matrix4x4[] _matrices;
    private readonly MeshRenderer[] _members;
    private int _count;

    private ProjectileBatch(Mesh mesh, Material material, int layer, int capacity)
    {
        _mesh = mesh;
        _material = material;
        _layer = layer;
        _matrices = new Matrix4x4[capacity];
        _members = new MeshRenderer[capacity];
    }

    internal static ProjectileBatch Prepare(MeshRenderer body, List<ProjectileBatch> batches, int capacity)
    {
        Material material = body.sharedMaterial;
        if (!SystemInfo.supportsInstancing || !material || !material.enableInstancing ||
            material.renderQueue > (int)RenderQueue.GeometryLast || body.HasPropertyBlock() ||
            !body.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh || filter.sharedMesh.subMeshCount != 1)
            return null;

        int layer = body.gameObject.layer;
        foreach (var batch in batches)
            if (batch._mesh == filter.sharedMesh && batch._material == material && batch._layer == layer)
                return batch;

        var created = new ProjectileBatch(filter.sharedMesh, material, layer, capacity);
        batches.Add(created);
        return created;
    }

    internal void Add(MeshRenderer body)
    {
        // A binding arrow gets a property block after rental. Overflow stays individually visible.
        if (_count == _members.Length || !body.enabled || !body.gameObject.activeInHierarchy || body.HasPropertyBlock())
            return;

        _members[_count] = body;
        _matrices[_count++] = body.localToWorldMatrix;
    }

    internal void Draw(Camera camera)
    {
        if (_count < 2)
        {
            _count = 0;
            return;
        }

        var parameters = new RenderParams(_material)
        {
            camera = camera,
            layer = _layer,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            lightProbeUsage = LightProbeUsage.BlendProbes,
        };
        Graphics.RenderMeshInstanced(parameters, _mesh, 0, _matrices, _count);
        for (int i = 0; i < _count; i++)
            _members[i].forceRenderingOff = true;
    }

    internal void Reset()
    {
        for (int i = 0; i < _count; i++)
            if (_members[i])
                _members[i].forceRenderingOff = false;
        _count = 0;
    }
}
