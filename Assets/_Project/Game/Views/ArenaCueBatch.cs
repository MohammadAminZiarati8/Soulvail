using System;
using Soulvail.Core.Content;
using Soulvail.Core.Save;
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
    // Three bands of four bevelled facets, plus one two-tone burst per logical death.
    private const int Capacity = ArenaRules.BodyLimit * (2 * Dashes + 24 + 2 * Rays) +
        ArenaPlan.MaxArrivals * 2 * Rays;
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
            if (frame.Style.Icon == ArenaCues.Glyph.Bolt)
            {
                var travel = view.TravelDirection;
                if (travel != default)
                    Wind(view, travel, enemies.Cues.Elapsed);
            }
            if (!frame.Style.Accent && frame.Pulse == ArenaCues.Pulse.None)
                continue;

            if (view.Body is not CapsuleCollider capsule)
                continue;
            // Follow the rendered transform even between physics synchronizations.
            var root = capsule.transform;
            float size = Mathf.Clamp(capsule.radius * root.lossyScale.x, .42f, 1.2f);
            Vector3 x = lens.right * size, y = lens.up * size;
            Vector3 pivot = view.ArmorAnchor && frame.Pulse is ArenaCues.Pulse.Spark or ArenaCues.Pulse.Break
                ? view.ArmorCenter - lens.forward * (1.5f * size)
                : root.TransformPoint(capsule.center) - lens.forward * size;
            if (frame.Style.Accent && frame.Style.Icon == ArenaCues.Glyph.Crest && view.ArmorAnchor)
                Shell(view);
            else if (frame.Style.Accent)
            {
                Plate(pivot, x, y);
                Plate(pivot, -x, y);
            }
            if (frame.Pulse != ArenaCues.Pulse.None)
                Burst(pivot, x, y, frame.Pulse, frame.Progress);
        }
        for (int i = 0; i < ArenaPlan.MaxArrivals; i++)
            if (enemies.Cues.Detached(i, out var center, out float scale, out float progress))
                Burst(center - lens.forward * (.63f * scale), lens.right * (.42f * scale), lens.up * (.42f * scale),
                    ArenaCues.Pulse.Break, progress);
        _output.enabled = _count > 0;
        if (_count == 0)
            return;
        _mesh.SetVertexBufferData(_vertices, 0, 0, _count * 4);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _count * 6));
        _mesh.bounds = _mesh.GetSubMesh(0).bounds;
    }

    // Three tapered slipstreams share the 24-quad body allowance with the
    // mutually exclusive shell. No retained trail or emitter between steps.
    private void Wind(EnemyView view, Vector3 forward, double elapsed)
    {
        var root = view.transform;
        float scale = root.lossyScale.x;
        float height = view.LowShell ? .36f : view.ArmorAnchor ? .62f : .76f;
        float span = view.LowShell ? .53f : view.ArmorAnchor ? .49f : .39f;
        var center = root.position + Vector3.up * (height * scale);
        var side = Vector3.Cross(Vector3.up, forward) * scale;
        var back = -forward * scale;
        float phase = (float)(elapsed % 1) * (4 * Mathf.PI);
        for (int i = -1; i <= 1; i++)
        {
            float shift = Mathf.Sin(phase + 2 * i);
            var head = center + side * (i * span) + back * ((i == 0 ? .25f : .08f) + .07f * shift);
            var tail = head + back * ((i == 0 ? 1.38f : 1.05f) + .13f * shift);
            var bend = Vector3.Lerp(head, tail, .4f) + side * (.081f * i);
            Stroke(.098f, _shadow, .54f);
            Stroke(.061f, _bone, .94f);

            void Stroke(float width, Color tint, float opacity)
            {
                tint.a = opacity;
                var w = side * width;
                Quad(head - w * .65f, head + w * .65f, bend - w, bend + w, tint);
                Quad(bend - w, bend + w, tail, tail, tint);
                _vertices[_count * 4 - 2].Tint.a = _vertices[_count * 4 - 1].Tint.a = 0;
            }
        }
    }

    private void Shell(EnemyView view)
    {
        // Nest the bands behind the eyes or between the pincers and tail. The anchor
        // follows the animated spine, including the Bullfrog's airborne pose.
        var root = view.transform;
        bool low = view.LowShell;
        float scale = root.lossyScale.x;
        var up = root.up * scale;
        var forward = root.forward * scale;
        var right = root.right * scale;
        var back = view.ArmorAnchor.position + up * .45f;
        for (int i = 0; i < 3; i++)
        {
            float taper = 1 - i * .09f;
            var ridge = back + forward * ((low ? .25f : .08f) - .22f * i) - up * (.045f * i);
            var depth = forward * .19f + up * .03f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var side = right * (sign * taper);
                var bend = ridge + side * (low ? .27f : .34f) - up * .08f;
                var lip = ridge + side * (low ? .46f : .55f) - up * (low ? .28f : .34f);
                var edge = depth * .26f;
                Quad(ridge, bend, ridge - depth, bend - depth, _steel);
                Quad(bend, lip, bend - depth, lip - depth, Color.Lerp(_shadow, _steel, .45f));
                Quad(ridge, bend, ridge - edge, bend - edge, _bone);
                Quad(bend, lip, bend - edge, lip - edge, _steel);
            }
        }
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

    private void Burst(Vector3 center, Vector3 x, Vector3 y, ArenaCues.Pulse pulse, float t)
    {
        Color rim = _bone, metal = _steel;
        rim.a = metal.a = 1 - t * t;
        for (int i = 0; i < Rays; i++)
        {
            var ray = _rays[i];
            var direction = x * ray.x + y * ray.y;
            var side = y * ray.x - x * ray.y;
            if (pulse == ArenaCues.Pulse.Break)
            {
                var point = center + direction * (1.6f + t * (2.1f + .45f * (i % 3))) + y * (2 - 4 * t) * t;
                float angle = t * (i % 2 == 0 ? 5 : -6);
                var a = .44f * (direction * Mathf.Cos(angle) + side * Mathf.Sin(angle));
                var b = .3f * (side * Mathf.Cos(angle) - direction * Mathf.Sin(angle));
                Quad(point - a - b, point + a - b, point - a * .55f + b, point + a + b * .6f, metal);
                Quad(point - a - b, point + a - b, point - a * .85f - b * .4f, point + a - b * .4f, rim);
            }
            else
            {
                bool spark = pulse == ArenaCues.Pulse.Spark;
                var point = center + direction * (1.2f + t + (spark ? .34f * (i % 2) : 0));
                side *= spark ? .14f : .11f;
                Quad(point - direction * .3f, point + side, point - side,
                    point + direction * (spark ? .8f : .45f), rim);
            }
        }
    }

    public void Dispose()
    {
        if (_output)
            Object.Destroy(_output.gameObject);
        Object.Destroy(_mesh);
    }
}
