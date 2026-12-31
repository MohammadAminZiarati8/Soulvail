using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>Per-vertex data for the Arena's straight-alpha unlit effects.</summary>
internal sealed class ArenaAlpha : IDisposable
{
    private readonly List<Color> _colors = new(16384);
    private readonly List<Vector4> _uv = new(16384);
    private readonly List<Color> _gradient = new(2048);
    private readonly List<Vector2> _mask = new(2048);
    private readonly Material _effects;
    private readonly Material _marks;
    private readonly Sprite _glyph;
    private readonly bool _linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
    internal Mesh Mark { get; }
    internal Material Unmasked => _effects;

    /// <summary>One frozen pose per living Arena body. The next wave always follows a longer rest.</summary>
    internal sealed class Survivors : IDisposable
    {
        private const float Seconds = .35f;
        private readonly (Mesh Mesh, MeshRenderer Renderer, Color Tint)[] _poses =
            new (Mesh, MeshRenderer, Color)[ArenaRules.BodyLimit];
        private readonly Dictionary<Material, Material> _transparent = new();
        private readonly MaterialPropertyBlock _block = new();
        private readonly int _baseColor = Shader.PropertyToID("_BaseColor");
        private double _start;
        private int _count;

        internal Survivors(Transform parent)
        {
            for (int i = 0; i < _poses.Length; i++)
            {
                var mesh = new Mesh { name = "Survivor pose" };
                var owner = new GameObject("Arena survivor");
                owner.transform.SetParent(parent, false);
                owner.AddComponent<MeshFilter>().sharedMesh = mesh;
                var output = owner.AddComponent<MeshRenderer>();
                output.enabled = false;
                output.shadowCastingMode = ShadowCastingMode.Off;
                _poses[i] = (mesh, output, default);
            }
        }

        // Match the roster's URP Lit dissolve blend without changing any shared asset.
        internal void Prepare(EnemyView prefab)
        {
            var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMaterial || _transparent.ContainsKey(skin.sharedMaterial))
                return;
            var material = new Material(skin.sharedMaterial) { renderQueue = (int)RenderQueue.Transparent };
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetFloat("_Surface", 1);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            _transparent.Add(skin.sharedMaterial, material);
        }

        internal void Capture(EnemyView view, double elapsed)
        {
            var skin = view.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!skin || !skin.enabled || _count == _poses.Length ||
                !_transparent.TryGetValue(skin.sharedMaterial, out var material))
                return;
            _start = elapsed;
            ref var pose = ref _poses[_count++];
            skin.BakeMesh(pose.Mesh);
            pose.Renderer.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            pose.Renderer.gameObject.layer = skin.gameObject.layer;
            pose.Renderer.sharedMaterial = material;
            skin.GetPropertyBlock(_block);
            pose.Tint = _block.HasColor(_baseColor) ? _block.GetColor(_baseColor) : material.GetColor(_baseColor);
            _block.Clear();
            pose.Renderer.enabled = true;
        }

        internal void Draw(double elapsed)
        {
            if (_count == 0)
                return;
            double age = elapsed - _start;
            if (age >= Seconds - 1e-7)
            {
                Clear();
                return;
            }
            float opacity = 1 - (float)age / Seconds;
            for (int i = 0; i < _count; i++)
            {
                ref var pose = ref _poses[i];
                Color tint = pose.Tint;
                tint.a *= opacity;
                _block.SetColor(_baseColor, tint);
                pose.Renderer.SetPropertyBlock(_block);
            }
        }

        internal void Clear()
        {
            while (_count > 0)
            {
                var output = _poses[--_count].Renderer;
                if (output)
                    output.enabled = false;
            }
        }

        public void Dispose()
        {
            foreach (var pose in _poses)
            {
                if (pose.Renderer)
                    Object.Destroy(pose.Renderer.gameObject);
                Object.Destroy(pose.Mesh);
            }
            foreach (var material in _transparent.Values)
                Object.Destroy(material);
        }
    }

    internal ArenaAlpha(Shader shader, Material ring, SpriteRenderer glyph)
    {
        if (!shader || !shader.isSupported || !ring)
            return;

        _effects = new Material(shader) { mainTexture = ring.mainTexture };
        if (!glyph || !glyph.sprite)
            return;
        _glyph = glyph.sprite;
        _marks = new Material(shader) { mainTexture = _glyph.texture };
        Vector2[] positions = _glyph.vertices;
        var vertices = new Vector3[positions.Length];
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = positions[i];
        Mark = new Mesh { name = "Arena mark", vertices = vertices, uv = _glyph.uv };
        Mark.SetIndices(_glyph.triangles, MeshTopology.Triangles, 0);
    }

    internal bool IsMark(SpriteRenderer sprite) => _glyph && sprite.sprite == _glyph &&
        !sprite.flipX && !sprite.flipY && sprite.drawMode == SpriteDrawMode.Simple;

    internal bool Accepts(Material material) => _effects &&
        (!material.mainTexture || material.mainTexture == _effects.mainTexture);

    internal void Begin()
    {
        _colors.Clear();
        _uv.Clear();
    }

    internal void Append(Mesh mesh, Material material, Color tint)
    {
        bool mark = mesh == Mark;
        bool masked = mark || material.mainTexture;
        bool backCull = !mark && material.GetFloat("_Cull") == (float)CullMode.Back;
        _gradient.Clear();
        if (!mark && material.HasProperty("_ColorMode"))
            mesh.GetColors(_gradient);
        if (masked)
            mesh.GetUVs(0, _mask);
        if (_linear)
            tint = tint.linear;
        int count = mesh.vertexCount;
        for (int i = 0; i < count; i++)
        {
            _colors.Add(_gradient.Count == 0 ? tint : _gradient[i] * tint);
            Vector2 uv = masked ? _mask[i] : Vector2.zero;
            _uv.Add(new Vector4(uv.x, uv.y, masked ? 1f : 0f, backCull ? 1f : 0f));
        }
    }

    internal Material Apply(Mesh mesh, bool marks)
    {
        mesh.SetColors(_colors);
        mesh.SetUVs(0, _uv);
        return marks ? _marks : _effects;
    }

    public void Dispose()
    {
        Object.Destroy(Mark);
        Object.Destroy(_effects);
        Object.Destroy(_marks);
    }
}
