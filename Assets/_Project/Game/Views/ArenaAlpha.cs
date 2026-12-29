using System;
using System.Collections.Generic;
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
