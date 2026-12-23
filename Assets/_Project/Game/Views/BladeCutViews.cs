using System;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>Thirteen impacts can arrive together on a late tick. Reuse the wind strip batch.</summary>
internal sealed class BladeCutViews
{
    private readonly Mark[] _marks = new Mark[14];
    private int _cursor;

    private struct Mark
    {
        internal Vector3 Centre;
        internal Vector3 Line;
        internal bool Heavy;
        internal float Start;
        internal float Life;
    }

    internal void Emit(BladeCut cut, float now)
    {
        ref var mark = ref _marks[_cursor];
        _cursor = (_cursor + 1) % _marks.Length;
        mark.Centre = cut.Position.ToUnity() + Vector3.up * (CrescentWaveViews.Height + 0.14f);
        mark.Line = cut.Direction.ToUnity();
        mark.Heavy = cut.Finisher;
        mark.Start = now;
        mark.Life = cut.Finisher ? 0.34f : 0.135f;
    }

    internal void Clear() => Array.Clear(_marks, 0, _marks.Length);

    internal void Draw(WindMesh wind, float now)
    {
        foreach (ref readonly var mark in _marks.AsSpan())
        {
            float age = now - mark.Start;
            if (age >= mark.Life || age < 0f)
                continue;
            float t = age / mark.Life;
            Vector3 line = mark.Line;
            Vector3 perp = Vector3.Cross(Vector3.up, line);
            if (!mark.Heavy)
            {
                Slash(wind, mark.Centre, line, perp, t, 1.28f, 0.17f);
                continue;
            }

            // One damage event, two long edges. A split halo and four flying
            // shards accent the crossing without painting a solid disc over threats.
            Slash(wind, mark.Centre, line, perp, t, 2.18f, 0.31f);
            Slash(wind, mark.Centre, perp, -line, t, 2.18f, 0.31f);
            float fade = (1f - t) * (1f - t);
            wind.Star(mark.Centre, 0.72f * (1f - t), fade);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                wind.Arc(mark.Centre, Vector3.right, Vector3.forward, 0.45f + 1.52f * Mathf.Sqrt(t),
                    a - 0.53f + t * 0.44f, 1.06f, 0.058f, fade, 9);
                Vector3 ray = line * Mathf.Cos(a) + perp * Mathf.Sin(a);
                wind.Streak(mark.Centre + ray * (1.42f + 1.04f * t), ray * 0.29f, 0.08f, fade);
            }
        }
    }

    private static void Slash(WindMesh wind, Vector3 centre, Vector3 line, Vector3 normal, float t,
        float length, float width)
    {
        float fade = 1f - t * t;
        float reach = length * Mathf.Lerp(0.76f, 1.12f, Mathf.Sqrt(t));
        for (int i = 0; i <= 12; i++)
        {
            float x = i / 6f - 1f;
            float taper = 1f - x * x;
            Vector3 lip = centre + line * (reach * (x + 0.23f * (t - 0.4f)))
                + normal * (width * (0.36f - x * x * 0.68f));
            wind.CutEdge(lip, -normal * (width * taper * fade), fade, i > 0);
        }
        wind.Streak(centre + normal * width * 1.28f, line * (reach * 0.8f), width * 0.18f, fade * 0.8f);
    }
}
