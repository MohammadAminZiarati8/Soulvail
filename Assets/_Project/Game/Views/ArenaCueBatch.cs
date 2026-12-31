using System;
using Soulvail.Core.Content;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>One alpha draw below hostile rings. Only the occupied prefix of the shared quad buffer moves.</summary>
internal sealed class ArenaCueBatch : IDisposable
{
    private const int Dashes = 40;
    private const int Rays = 8;
    private const int Capacity = ArenaRules.BodyLimit * (2 * Dashes + Rays + 4);
    private struct Vertex
    {
        public Vector3 Position;
        public Color Tint;
        public Vector4 Mask;
    }

    private readonly Vertex[] _vertices = new Vertex[Capacity * 4];
    private readonly Vector3[] _arc = new Vector3[Dashes * 2];
    private readonly Vector2[] _rays = new Vector2[Rays];
    private readonly Mesh _mesh;
    private readonly MeshRenderer _output;
    private readonly Color _steel = Palette.Vertex(Palette.KindPassive);
    private readonly Color _bone = Palette.Vertex(Palette.EnemyBar);
    private readonly Color _shadow = Palette.Vertex(Palette.Ink);
    private int _count;

    internal ArenaCueBatch(Scene scene, Material material)
    {
        for (int i = 0; i < _arc.Length; i++)
        {
            float a = (i / 2 + i % 2 * .68f) * (2 * Mathf.PI / Dashes);
            _arc[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }
        for (int i = 0; i < Rays; i++)
        {
            float a = (i + .5f) * (2 * Mathf.PI / Rays);
            _rays[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
        int[] indices = new int[Capacity * 6];
        for (int i = 0; i < Capacity; i++)
        {
            int v = i * 4, t = i * 6;
            indices[t] = v;
            indices[t + 1] = indices[t + 3] = v + 1;
            indices[t + 2] = indices[t + 5] = v + 2;
            indices[t + 4] = v + 3;
        }
        _mesh = new Mesh { name = "Arena accents" };
        _mesh.MarkDynamic();
        _mesh.SetVertexBufferParams(_vertices.Length, new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
        _mesh.SetVertexBufferData(_vertices, 0, 0, _vertices.Length);
        _mesh.triangles = indices;
        var owner = new GameObject(_mesh.name);
        SceneManager.MoveGameObjectToScene(owner, scene);
        owner.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _output = owner.AddComponent<MeshRenderer>();
        _output.enabled = false;
        _output.shadowCastingMode = ShadowCastingMode.Off;
        _output.receiveShadows = false;
        _output.sortingOrder = -10;
        _output.sharedMaterial = material;
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        int v = _count++ * 4;
        _vertices[v] = new Vertex { Position = a, Tint = color };
        _vertices[v + 1] = new Vertex { Position = b, Tint = color };
        _vertices[v + 2] = new Vertex { Position = c, Tint = color };
        _vertices[v + 3] = new Vertex { Position = d, Tint = color };
    }

    internal void Draw(Camera camera, EnemyViews enemies)
    {
        if (enemies.Cues is not { HasPresentation: true })
        {
            _output.enabled = false;
            return;
        }
        _count = 0;
        var lens = camera.transform;
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
        {
            if (!enemies.TryCue(i, out var frame, out var view))
                continue;
            if (frame.Style.Range > 0)
                Range(view.Position, frame.Style.Range);
            if (!frame.Style.Accent && frame.Pulse == ArenaCues.Pulse.None)
                continue;

            if (view.Body is not CapsuleCollider capsule)
                continue;
            // Follow the rendered transform even between physics synchronizations.
            var root = capsule.transform;
            float size = Mathf.Clamp(capsule.radius * root.lossyScale.x, .42f, 1.2f);
            Vector3 x = lens.right * size, y = lens.up * size;
            Vector3 pivot = root.TransformPoint(capsule.center) - lens.forward * size;
            if (frame.Style.Accent)
            {
                Plate(pivot, x, y);
                Plate(pivot, -x, y);
            }
            if (frame.Pulse != ArenaCues.Pulse.None)
                Burst(pivot, x, y, frame);
        }
        _output.enabled = _count > 0;
        if (_count == 0)
            return;
        _mesh.SetVertexBufferData(_vertices, 0, 0, _count * 4);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _count * 6));
        _mesh.bounds = _mesh.GetSubMesh(0).bounds;
    }

    private void Plate(Vector3 center, Vector3 x, Vector3 y)
    {
        var edge = center + 1.18f * x;
        Quad(edge - .45f * x + .54f * y, edge + .36f * x + .25f * y,
            edge - .13f * x - .17f * y, edge + .14f * x - .46f * y, _steel);
        Quad(edge - .45f * x + .54f * y, edge + .36f * x + .25f * y,
            edge - .36f * x + .34f * y, edge + .3f * x + .08f * y, _bone);
    }

    private void Range(Vector3 position, float radius)
    {
        position.y = .025f;
        Color dark = _shadow, light = _bone;
        dark.a = .42f;
        light.a = .55f;
        float width = Mathf.Min(.055f, radius * .1f);
        for (int i = 0; i < _arc.Length; i += 2)
        {
            var a = _arc[i];
            var b = _arc[i + 1];
            var p = position + radius * a;
            var q = position + radius * b;
            Quad(p, q, p + width * a, q + width * b, dark);
            Quad(p, q, p - width * a, q - width * b, light);
        }
    }

    private void Burst(Vector3 center, Vector3 x, Vector3 y, ArenaCues.Frame frame)
    {
        float t = frame.Progress;
        bool breaking = frame.Pulse == ArenaCues.Pulse.Break;
        Color color = breaking ? _steel : _bone;
        color.a = 1 - t * t;
        foreach (var ray in _rays)
        {
            var direction = x * ray.x + y * ray.y;
            var side = (y * ray.x - x * ray.y) * (breaking ? .22f : .11f);
            var point = center + direction * (1.2f + t) - (breaking ? y * (t * t) : Vector3.zero);
            Quad(point - direction * .3f, point + side, point - side, point + direction * .45f, color);
        }
    }

    public void Dispose()
    {
        if (_output)
            Object.Destroy(_output.gameObject);
        Object.Destroy(_mesh);
    }
}
