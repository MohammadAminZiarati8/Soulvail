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
    private const int Sides = 24;
    // At most one sustain assignment per plan. Reserve its dome, six glints
    // and five forked cracks independently of every existing slot and burst.
    // Regeneration shares this exclusive reservation (five crosses × four quads).
    private const int BubbleQuads = Sides * 4 + 6 + 5 * 5 * 2;
    // One offensive life. Enraged uses at most ten tongues (50 quads) instead of Berserker.
    private const int BerserkerQuads = Sides * 2 + 8 * 5 + Rays * 2;
    private const int Capacity = BerserkerQuads + BubbleQuads + ArenaRules.BodyLimit * (2 * Dashes + 24 + 2 * Rays) +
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
    private readonly Vector2[] _rim = new Vector2[Sides];
    private readonly Mesh _mesh;
    private readonly MeshRenderer _output;
    private readonly Color _green = Palette.Vertex(Palette.Available);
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
        for (int i = 0; i < Sides; i++)
        {
            float a = i * (2 * Mathf.PI / Sides);
            _rim[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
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
                Range(enemies.Cues.GroundPosition(frame.Id), frame.Style.Range);
            if (frame.ShieldFraction > 0)
                Bubble(view.BubbleCenter, lens, view.BubbleRadius, frame.ShieldFraction);
            if (frame.HealingTime > 0)
                Rise(view, lens, frame.HealingTime);
            if (frame.Style.Icon == ArenaCues.Glyph.Ember)
            {
                if (frame.Style.Stacks > 0)
                    Enraged(view, lens, frame.Style.Stacks, enemies.Cues);
                continue;
            }
            if (frame.Style.Icon == ArenaCues.Glyph.Swords)
            {
                Berserker(view, lens, frame);
                continue;
            }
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
            if (enemies.Cues.Detached(i, out var center, out float scale, out float progress, out bool glass))
            {
                if (glass)
                    Shatter(center, lens, scale, progress);
                else
                    Burst(center - lens.forward * (.63f * scale), lens.right * (.42f * scale), lens.up * (.42f * scale),
                        ArenaCues.Pulse.Break, progress);
            }
        _output.enabled = _count > 0;
        if (_count == 0)
            return;
        _mesh.SetVertexBufferData(_vertices, 0, 0, _count * 4);
        _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _count * 6));
        _mesh.bounds = _mesh.GetSubMesh(0).bounds;
    }

    // A single front hemisphere. Depth follows the curvature so the centre
    // passes over the animated body while the rim can pass behind a neighbour.
    private void Bubble(Vector3 center, Transform lens, float size, float remaining)
    {
        Vector3 x = lens.right * size, y = lens.up * size, front = -lens.forward * size;
        Vector3 Axis(int i) => _rim[i].x * x + _rim[i].y * y;
        Color pearl = Color.Lerp(_bone, Color.white, .65f), dusk = _shadow, film = _steel;
        dusk.a = .64f;
        for (int i = 0; i < Sides; i++)
        {
            var a = Axis(i);
            var b = Axis((i + 1) % Sides);
            var edge = center + .23f * front;
            var inner = center + .51f * front;
            var crown = center + .86f * front;
            film.a = .11f;
            Quad(center + front, center + front, crown + .56f * a, crown + .56f * b, film);
            _vertices[_count * 4 - 4].Tint.a = _vertices[_count * 4 - 3].Tint.a = .025f;
            Quad(crown + .56f * a, crown + .56f * b, inner + .94f * a, inner + .94f * b, film);
            _vertices[_count * 4 - 2].Tint.a = _vertices[_count * 4 - 1].Tint.a = .46f;
            pearl.a = i is >= 6 and <= 11 or >= 19 and <= 21 ? .98f : .66f;
            Quad(inner + .94f * a, inner + .94f * b, edge + a, edge + b, pearl);
            Quad(edge + a, edge + b, edge + 1.04f * a, edge + 1.04f * b, dusk);
            if (i is 7 or 8 or 9 or 11 or 19 or 20)
            {
                var gleam = center + .71f * front;
                float inset = i is 8 or 9 ? .68f : .76f;
                Quad(gleam + inset * a, gleam + inset * b, gleam + .83f * a, gleam + .83f * b, pearl);
            }
        }

        if (remaining >= 1)
            return;
        // Grow from alternating edges. Each fork has a dark seam under a
        // narrower bright bevel to stay legible on both skin and paving.
        int cracks = Mathf.Clamp(Mathf.CeilToInt((1 - remaining) * 5), 1, 5);
        for (int i = 0; i < cracks; i++)
        {
            // Leave the top arc clear for native health and status indicators.
            int spoke = i switch { 0 => 1, 1 => 14, 2 => 22, 3 => 11, _ => 18 };
            var outwards = Axis(spoke);
            var side = Axis((spoke + Sides / 4) % Sides) * (i % 2 == 0 ? 1 : -1);
            var p = center + .94f * outwards + .53f * front;
            var q = center + .72f * outwards + .12f * side + .82f * front;
            var r = center + .59f * outwards + .05f * side + .92f * front;
            var s = center + .36f * outwards + .23f * side + front;
            var fork = center + .75f * outwards + .29f * side + .75f * front;
            var tip = center + .65f * outwards + .46f * side + .75f * front;
            pearl.a = .99f;
            dusk.a = .96f;
            Vein(.057f, dusk);
            Vein(.026f, pearl);

            void Vein(float width, Color tint)
            {
                var w = side * width;
                Quad(p - w, p + w, q - w, q + w, tint);
                Quad(q - w, q + w, r - w, r + w, tint);
                Quad(r - w, r + w, s, s, tint);
                var v = outwards * (width * .84f);
                Quad(q - v, q + v, fork - v, fork + v, tint);
                Quad(fork - v, fork + v, tip, tip, tint);
            }
        }
    }

    private void Shatter(Vector3 center, Transform lens, float size, float t)
    {
        var x = lens.right * size;
        var y = lens.up * size;
        center -= lens.forward * (.66f * size);
        Color rim = Color.white, film = _steel;
        rim.a = 1 - t * t;
        film.a = .68f * rim.a;
        for (int i = 0; i < Rays; i++)
        {
            var ray = _rays[i];
            var radial = x * ray.x + y * ray.y;
            var tangent = y * ray.x - x * ray.y;
            var edge = center + radial * (1 + t * (1.05f + .23f * (i % 3)));
            var span = (tangent + radial * (i % 2 == 0 ? t : -t)) * ((.29f + .04f * (i % 3)) * (1 - t));
            var tip = edge - radial * ((.52f + .14f * (i % 2)) * (1 - t)) + span * (i % 2 == 0 ? .55f : -.4f);
            Quad(edge - span, edge + span, tip, tip, film);
            Quad(edge - span, edge + span, Vector3.Lerp(edge - span, tip, .2f),
                Vector3.Lerp(edge + span, tip, .09f), rim);
        }
    }

    // Each gain adds a taller pair at the shoulders. Keep the centre and floor clear.
    private void Enraged(EnemyView view, Transform lens, int stacks, ArenaCues cues)
    {
        float size = view.BubbleRadius;
        Vector3 x = lens.right * size, y = lens.up * size;
        var center = view.BubbleCenter - lens.forward * (.58f * size);
        var player = cues.PlayerCenter;
        float elapsed = (float)cues.Elapsed;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < stacks; i++)
            {
                float phase = elapsed * 8 + side * 2 + i * 4;
                var p = center + x * (side * (.72f + .16f * i)) + y * (-.55f + .09f * i);
                float length = .85f + .13f * stacks + .11f * i + .15f * Mathf.Sin(phase);
                // A close melee lunge can put one bank directly across the Ranger.
                var delta = p + y * (.45f * length) - player;
                float clearance = Vector3.ProjectOnPlane(delta, lens.forward).sqrMagnitude;
                float alpha = Mathf.SmoothStep(.09f, 1, clearance);
                Tongue(p, x, y * length, .22f, side, .14f * Mathf.Cos(phase),
                    new Color(1, .07f, .006f, .96f * alpha), new Color(1, .57f, .08f, alpha));
            }
        }
    }

    private void Berserker(EnemyView view, Transform lens, in ArenaCues.Frame frame)
    {
        float size = view.BubbleRadius;
        Vector3 x = lens.right * size, y = lens.up * size;
        Vector3 center = view.BubbleCenter - lens.forward * (.22f * size);
        Color red = new(1, .012f, .025f, .64f);
        Color hot = new(1, .22f, .025f, 1);
        Vector3 Edge(Vector2 ray) => x * ray.x + y * ray.y * .83f;
        for (int i = 0; i < Sides; i++)
        {
            var a = Edge(_rim[i]);
            var b = Edge(_rim[(i + 1) % Sides]);
            Quad(center, center, center + a * .78f, center + b * .78f, red);
            _vertices[_count * 4 - 4].Tint.a = _vertices[_count * 4 - 3].Tint.a = .035f;
            Quad(center + a * .78f, center + b * .78f, center + a * 1.36f, center + b * 1.36f, red);
            _vertices[_count * 4 - 2].Tint.a = _vertices[_count * 4 - 1].Tint.a = 0;
        }

        center -= lens.forward * (.24f * size);
        if (frame.Pulse == ArenaCues.Pulse.Activate)
        {
            float t = frame.Progress;
            red.a = hot.a = 1 - t * t;
            for (int i = 0; i < Rays; i++)
            {
                var ray = _rays[i];
                var axis = ray.x * x + ray.y * y;
                var side = (.18f - .12f * t) * (ray.x * y - ray.y * x);
                var p = center + axis * (.7f + t * 1.14f);
                var tip = p + axis * (.36f + .72f * Mathf.Sin(Mathf.PI * t));
                Quad(p - side, p + side, tip, tip, red);
                Quad(p - side * .45f, p + side * .45f, tip, tip, hot);
            }
        }

        // Two banks of forked tongues, leaving the face and the overhead bar open.
        if (frame.Flame <= 0)
            return;
        red.a = .96f * frame.Flame;
        hot.a = .95f * frame.Flame;
        for (int i = 0; i < 8; i++)
        {
            int lane = i % 4;
            float side = i < 4 ? -1 : 1;
            float phase = frame.BerserkAge * 9 + i * 4.2f;
            float sway = .12f * Mathf.Sin(phase);
            float rise = .5f + .5f * Mathf.Sin(phase + 2);
            var p = center + x * (side * (.63f + .17f * lane)) + y * (-.59f + .14f * lane);
            var height = y * ((.72f + .50f * rise + .24f * (lane % 2)) * frame.Flame);
            Tongue(p, x, height, .18f * frame.Flame, side, sway, red, hot);
        }
    }

    private void Tongue(Vector3 p, Vector3 x, Vector3 height, float halfWidth, float side, float sway, Color red, Color hot)
    {
        var width = x * halfWidth;
        var belly = p + height * .25f + x * sway * .55f;
        var neck = p + height * .68f - x * sway * .42f;
        var tip = p + height + x * (sway + side * .1f);
        Quad(p - width * .44f, p + width * .44f, belly - width, belly + width, red);
        Quad(belly - width, belly + width, neck - width * .53f, neck + width * .53f, red);
        Quad(neck - width * .53f, neck + width * .53f, tip, tip, red);
        Quad(p, p, belly - width * .54f, belly + width * .54f, hot);
        Quad(belly - width * .54f, belly + width * .54f, neck, neck, hot);
    }

    // Stagger five camera-facing crosses on the animated body.
    private void Rise(EnemyView view, Transform lens, double elapsed)
    {
        float size = view.transform.lossyScale.x;
        var center = view.BubbleCenter - lens.forward * (1.1f * size);
        var right = lens.right * size;
        var up = lens.up * size;
        for (int i = 0; i < 5; i++)
        {
            float t = (float)((elapsed * 1.25 + i * .2) % 1);
            float side = (i % 2 == 0 ? 1 : -1) * (view.LowShell ? .88f : .8f);
            var point = center + right * (side + (i - 2) * .09f) + up * (t * 1.35f - .48f);
            float k = Mathf.Clamp01(Mathf.Min(t, 1 - t) * 5);
            Cross(.134f, .059f, _shadow);
            Cross(.108f, .036f, _green);

            void Cross(float length, float width, Color tint)
            {
                tint.a = k;
                var x = right * length;
                var y = up * width;
                Quad(point - x + y, point + x + y, point - x - y, point + x - y, tint);
                x = right * width;
                y = up * length;
                Quad(point - x + y, point + x + y, point - x - y, point + x - y, tint);
            }
        }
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
