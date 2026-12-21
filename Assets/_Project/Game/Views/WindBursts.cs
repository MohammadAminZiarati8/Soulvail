using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>Fixed pool for world-space, short-lived accents. Oldest accents yield under saturation.</summary>
internal sealed class WindBursts
{
    internal enum Kind { Slash, Twin, Wall, Crossing, Finale, Break, Dust, Wisp }

    private struct Burst
    {
        internal Vector3 Point;
        internal Kind Kind;
        internal float Start;
        internal float Radius;
    }

    private readonly Burst[] _pool = new Burst[64];
    private int _next;
    private int _count;

    internal void Emit(Kind kind, Vector3 point, float now, float radius = 0f)
    {
        _pool[_next] = new Burst { Kind = kind, Point = point, Start = now, Radius = radius };
        _next = (_next + 1) % _pool.Length;
        _count = Mathf.Min(_count + 1, _pool.Length);
    }

    internal void Clear() => _next = _count = 0;

    internal void Draw(WindMesh wind, float now)
    {
        bool live = false;
        for (int i = 0; i < _count; i++)
        {
            ref readonly Burst burst = ref _pool[i];
            Kind kind = burst.Kind;
            float age = now - burst.Start;
            float t = age / (kind == Kind.Wisp ? 0.62f : kind == Kind.Dust ? 0.38f :
                kind is Kind.Finale or Kind.Break ? 0.26f : 0.15f);
            if (t >= 1f)
                continue;
            live = true;
            Vector3 p = burst.Point;
            float fade = 1f - t;
            if (kind == Kind.Wisp)
            {
                for (int j = 0; j < 2; j++)
                {
                    Vector3 drift = new Vector3(j == 0 ? 0.33f : -0.24f, 0.62f, 0.39f);
                    wind.Arc(p + drift * t, Vector3.right, drift.normalized, 0.24f,
                        j * Mathf.PI + t, 1.66f, 0.032f, fade);
                }
                continue;
            }
            if (kind == Kind.Crossing)
            {
                wind.Star(p, 0.24f, fade);
                wind.Streak(p, new Vector3(0.42f, 0, 0.21f), 0.05f, fade);
                wind.Streak(p, new Vector3(-0.42f, 0, 0.21f), 0.05f, fade);
            }
            if (kind is Kind.Slash or Kind.Twin)
            {
                Vector3 slash = new Vector3(0.66f, 0.32f, 0.45f);
                wind.Streak(p, slash, kind == Kind.Twin ? 0.085f : 0.066f, fade);
            }
            int pieces = kind switch
            {
                Kind.Finale => 32,
                Kind.Break => 18,
                Kind.Dust or Kind.Wall => 7,
                Kind.Twin => 5,
                _ => 3
            };
            for (int j = 0; j < pieces; j++)
            {
                float a = j * 2.4f + i;
                Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float spread = 0.32f + j % 4 * 0.09f;
                Vector3 offset = radial * (burst.Radius + spread * (0.18f + t));
                if (kind is Kind.Slash or Kind.Twin)
                    offset += radial * 0.53f;
                offset.y += t * (0.17f + 0.11f * (j % 3));
                if (kind == Kind.Dust)
                {
                    wind.Dust(p + offset, (0.11f + spread * 0.4f) * (0.6f + t), fade * 0.57f);
                    continue;
                }
                if (kind == Kind.Break)
                    offset = Quaternion.AngleAxis(j * 41f, Vector3.right) * offset;
                Vector3 axis = (radial + Vector3.up * 0.6f) * (0.06f + (j % 3) * 0.026f);
                wind.Streak(p + offset, axis, 0.034f, fade);
            }
        }
        if (!live)
            Clear();
    }
}
