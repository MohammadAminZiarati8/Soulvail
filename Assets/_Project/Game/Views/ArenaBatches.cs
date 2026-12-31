using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>Camera submissions for the prepared Arena pools. The source views still own every pose,
/// trail, particle and tint. New or incompatible renderers keep their normal draw.</summary>
internal sealed class ArenaBatches : IDisposable
{
    private const int Capacity = 64;
    private const int BatchLimit = 32;
    private readonly int _baseColor = Shader.PropertyToID("_BaseColor");
    private readonly int _emission = Shader.PropertyToID("_EmissionColor");
    private readonly MaterialPropertyBlock _block = new();
    private readonly List<Material> _slots = new(8);
    private readonly HashSet<Material> _allowed;
    private readonly List<Source> _sources = new();
    private readonly List<Source> _opaque = new(192);
    private readonly List<Source> _alpha = new(192);
    private readonly List<Renderer> _hidden = new(192);
    private readonly Mesh[] _scratch = new Mesh[Capacity];
    private readonly Mesh[] _combined = new Mesh[BatchLimit];
    private readonly CombineInstance[][] _parts = new CombineInstance[Capacity + 1][];
    private readonly MeshRenderer[] _outputs = new MeshRenderer[BatchLimit];
    private readonly ArenaAlpha _effects;
    private readonly ArenaCueBatch _cues;
    private int _used;

    private sealed class Source
    {
        internal Renderer Renderer;
        internal GameObject Owner;
        internal MeshFilter Filter;
        internal ParticleSystem Particles;
        internal Material Material;
        internal Color Tint;
        internal Color Emission;
        internal int Layer;
        internal float Distance;
        internal int Order;
        internal bool Mark;
        internal bool Eligible;

        internal bool Matches(Source other) => other.Eligible && Material == other.Material &&
            Layer == other.Layer && Tint.Equals(other.Tint) && Emission.Equals(other.Emission);
    }

    internal ArenaBatches(Scene scene, Material[] materials, Shader shader, Material ring, SpriteRenderer glyph)
    {
        _allowed = new HashSet<Material>(materials);
        _effects = new ArenaAlpha(shader, ring, glyph);
        for (int i = 0; i < Capacity; i++)
            _scratch[i] = Buffer();

        for (int i = 2; i <= Capacity; i++)
            _parts[i] = new CombineInstance[i];

        var renderers = new List<Renderer>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            root.GetComponentsInChildren(true, renderers);
            foreach (Renderer renderer in renderers)
            {
                if (!renderer)
                    continue;
                var source = new Source { Renderer = renderer, Owner = renderer.gameObject };
                if (renderer is MeshRenderer)
                    renderer.TryGetComponent(out source.Filter);
                if (renderer is ParticleSystemRenderer && renderer.TryGetComponent(out source.Particles) &&
                    _allowed.Contains(renderer.sharedMaterial))
                {
                    // The proxy is visible while the original is suppressed. Keep the emitter advancing.
                    var main = source.Particles.main;
                    main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                }
                if (renderer is SkinnedMeshRenderer && _allowed.Contains(renderer.sharedMaterial))
                {
                    var animator = renderer.GetComponentInParent<Animator>(true);
                    if (animator)
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                _sources.Add(source);
            }
        }
        // Already batched, so keep this output out of the source census.
        if (_effects.Unmasked)
            _cues = new ArenaCueBatch(scene, _effects.Unmasked);
        for (int i = 0; i < BatchLimit; i++)
        {
            _combined[i] = Buffer();
            var owner = new GameObject("Arena batch");
            SceneManager.MoveGameObjectToScene(owner, scene);
            owner.AddComponent<MeshFilter>().sharedMesh = _combined[i];
            var output = owner.AddComponent<MeshRenderer>();
            output.enabled = false;
            output.shadowCastingMode = ShadowCastingMode.Off;
            output.receiveShadows = false;
            _outputs[i] = output;
        }
    }

    private static Mesh Buffer()
    {
        var mesh = new Mesh { name = "Arena geometry" };
        mesh.MarkDynamic();
        return mesh;
    }

    internal void Draw(Camera camera, EnemyViews enemies)
    {
        Restore();
        _cues?.Draw(camera, enemies);
        _used = 0;
        _opaque.Clear();
        _alpha.Clear();
        Vector3 eye = camera.transform.position;
        foreach (var source in _sources)
        {
            if (!source.Owner || !source.Owner.activeInHierarchy)
                continue;
            Renderer renderer = source.Renderer;
            if (!renderer || !renderer.enabled || renderer.forceRenderingOff ||
                (source.Particles && source.Particles.particleCount == 0))
                continue;
            Material material = renderer.sharedMaterial;
            if (!material)
                continue;
            bool alpha = material.renderQueue > (int)RenderQueue.GeometryLast;
            source.Eligible = false;
            if (alpha)
            {
                source.Order = renderer.sortingOrder;
                source.Distance = (renderer.bounds.center - eye).sqrMagnitude;
                _alpha.Add(source);
            }
            source.Mark = renderer is SpriteRenderer sprite && _effects.IsMark(sprite);
            if (source.Mark)
            {
                source.Material = material;
                source.Layer = source.Owner.layer;
                source.Tint = ((SpriteRenderer)renderer).color;
                source.Eligible = true;
                continue;
            }
            if (!_allowed.Contains(material) || renderer.sortingOrder != 0 || renderer.sortingLayerID != 0 ||
                (alpha && !_effects.Accepts(material)))
                continue;
            renderer.GetSharedMaterials(_slots);
            if (_slots.Count != 1)
                continue;
            if (source.Filter && (!source.Filter.sharedMesh || !source.Filter.sharedMesh.isReadable ||
                source.Filter.sharedMesh.subMeshCount != 1))
                continue;
            if (renderer is SkinnedMeshRenderer skin && (!skin.sharedMesh || skin.sharedMesh.subMeshCount != 1))
                continue;
            if (renderer is TrailRenderer trail && trail.positionCount < 2)
                continue;
            if (renderer is LineRenderer line && line.positionCount < 2)
                continue;

            ReadBlock(renderer);
            source.Material = material;
            source.Layer = source.Owner.layer;
            source.Tint = _block.HasColor(_baseColor) ? _block.GetColor(_baseColor) : material.GetColor(_baseColor);
            source.Emission = _block.HasColor(_emission) ? _block.GetColor(_emission) : Color.black;
            source.Eligible = true;
            if (!alpha)
                _opaque.Add(source);
        }

        // Opaque fragments write depth. Alpha fragments must stay back to front, including
        // unsupported renderers that split otherwise compatible spans.
        for (int i = 0; i < _opaque.Count;)
        {
            int end = i + 1;
            for (int j = end; j < _opaque.Count && end - i < Capacity; j++)
            {
                if (!_opaque[i].Matches(_opaque[j]))
                    continue;
                (_opaque[end], _opaque[j]) = (_opaque[j], _opaque[end]);
                end++;
            }
            Submit(camera, _opaque, i, end);
            i = end;
        }

        for (int i = 1; i < _alpha.Count; i++)
        {
            var next = _alpha[i];
            int j = i;
            while (j > 0 && (_alpha[j - 1].Order > next.Order ||
                (_alpha[j - 1].Order == next.Order && _alpha[j - 1].Distance < next.Distance)))
            {
                _alpha[j] = _alpha[j - 1];
                j--;
            }
            _alpha[j] = next;
        }
        for (int i = 0; i < _alpha.Count;)
        {
            int end = i + 1;
            if (_alpha[i].Eligible)
                while (end < _alpha.Count && end - i < Capacity && _alpha[end].Eligible &&
                    _alpha[i].Mark == _alpha[end].Mark && _alpha[i].Layer == _alpha[end].Layer &&
                    _alpha[i].Order == _alpha[end].Order)
                    end++;
            Submit(camera, _alpha, i, end);
            i = end;
        }
    }

    private void ReadBlock(Renderer renderer)
    {
        renderer.GetPropertyBlock(_block, 0);
        if (_block.isEmpty)
            renderer.GetPropertyBlock(_block);
    }

    private void Submit(Camera camera, List<Source> group, int start, int end)
    {
        if (end - start < 2 || _used == BatchLimit)
            return;
        var parts = _parts[end - start];
        bool alpha = group == _alpha;
        if (alpha)
            _effects.Begin();
        int vertices = 0;
        for (int i = start; i < end; i++)
        {
            var item = group[i];
            Mesh mesh = _scratch[i - start];
            Matrix4x4 matrix = Matrix4x4.identity;
            if (item.Mark)
            {
                mesh = _effects.Mark;
                matrix = item.Renderer.localToWorldMatrix;
            }
            else if (item.Filter)
            {
                mesh = item.Filter.sharedMesh;
                matrix = item.Renderer.localToWorldMatrix;
            }
            else if (item.Renderer is SkinnedMeshRenderer skin)
            {
                skin.BakeMesh(mesh);
                // BakeMesh already applies the skin's scale.
                matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            }
            else if (item.Renderer is TrailRenderer trail)
                trail.BakeMesh(mesh, camera, false);
            else if (item.Renderer is LineRenderer line)
            {
                line.BakeMesh(mesh, camera, false);
                if (!line.useWorldSpace)
                    matrix = line.localToWorldMatrix;
            }
            else if (item.Renderer is ParticleSystemRenderer particles)
                particles.BakeMesh(mesh, camera, ParticleSystemBakeMeshOptions.BakePosition |
                    ParticleSystemBakeMeshOptions.BakeRotationAndScale);
            else
                return;

            vertices += mesh.vertexCount;
            if (vertices >= ushort.MaxValue || mesh.vertexCount == 0 || mesh.subMeshCount != 1)
                return;
            if (alpha)
                _effects.Append(mesh, item.Material, item.Tint);
            parts[i - start] = new CombineInstance { mesh = mesh, transform = matrix };
        }

        var first = group[start];
        Mesh batch = _combined[_used++];
        batch.CombineMeshes(parts);
        if (alpha)
        {
            // Keep each span at the first member's sort depth, even for asymmetric geometry.
            // Expand around that point so the union can never be culled by moving its centre.
            Bounds bounds = batch.bounds;
            Vector3 center = first.Renderer.bounds.center;
            Vector3 offset = center - bounds.center;
            bounds.extents += new Vector3(Mathf.Abs(offset.x), Mathf.Abs(offset.y), Mathf.Abs(offset.z));
            bounds.center = center;
            batch.bounds = bounds;
        }
        ReadBlock(first.Renderer);
        var output = _outputs[_used - 1];
        output.gameObject.layer = first.Layer;
        output.sortingOrder = alpha ? first.Order : 0;
        output.sharedMaterial = alpha ? _effects.Apply(batch, first.Mark) : first.Material;
        output.SetPropertyBlock(alpha ? null : _block);
        output.enabled = true;
        for (int i = start; i < end; i++)
        {
            var renderer = group[i].Renderer;
            renderer.forceRenderingOff = true;
            _hidden.Add(renderer);
        }
    }

    private void Restore()
    {
        for (int i = 0; i < _used; i++)
            if (_outputs[i])
                _outputs[i].enabled = false;
        foreach (var renderer in _hidden)
            if (renderer)
                renderer.forceRenderingOff = false;
        _hidden.Clear();
    }

    public void Dispose()
    {
        Restore();
        _effects.Dispose();
        _cues?.Dispose();
        foreach (var output in _outputs)
            if (output)
                Object.Destroy(output.gameObject);
        foreach (var mesh in _scratch)
            Object.Destroy(mesh);
        foreach (var mesh in _combined)
            Object.Destroy(mesh);
    }
}
