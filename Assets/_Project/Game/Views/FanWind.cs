using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>Samples the animated prop in world space so turning leaves the old trail behind.</summary>
internal sealed class FanWind
{
    private readonly Transform _fan;
    private readonly MeshFilter _filter;
    private Mesh _mesh;
    private float _radius;
    private readonly Vector3[] _tips = new Vector3[32];
    private readonly Vector3[] _hands = new Vector3[32];
    private readonly float[] _times = new float[32];
    private readonly bool[] _gliding = new bool[32];
    private readonly bool[] _charged = new bool[32];
    private int _next;
    private int _count;
    private float _lastGlide;
    private float _lastTrance;

    internal FanWind(Transform fan)
    {
        _fan = fan;
        _filter = fan.GetComponent<MeshFilter>();
        SyncMesh();
    }

    internal void SyncMesh()
    {
        if (_filter == null || _mesh == _filter.sharedMesh)
            return;
        _mesh = _filter.sharedMesh;
        _radius = -_mesh.bounds.min.x;
        Clear();
    }

    internal Vector3 Wrist => _fan.position;
    internal Vector3 Tip => _fan.TransformPoint(Vector3.left * _radius);

    internal void Clear()
    {
        _count = _next = 0;
        _lastGlide = _lastTrance = float.NegativeInfinity;
    }

    internal void Draw(WindMesh wind, float now, bool glide, float trance, float light)
    {
        if (light > 0f)
        {
            // Trace the two bevels of each of the seven open blades, leaving the metal untouched.
            for (int i = -3; i <= 3; i++)
            {
                float a = i * (Mathf.PI / 7f - 0.011f);
                Vector3 edge = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = new Vector3(edge.z, 0f, -edge.x);
                Vector3 tip = _fan.TransformPoint(edge * (_radius * (1f - 0.0093f * Mathf.Abs(i))));
                Vector3 basePoint = _fan.TransformPoint(edge * (_radius * 0.73f));
                Vector3 span = _fan.TransformVector(side * (_radius * 0.13f));
                wind.Thread(basePoint - span, tip - basePoint + span, 0f, 0f, false);
                wind.Thread(tip, span, 0.043f, light, true);
                wind.Thread(basePoint + span, tip - basePoint - span, 0f, 0f, true);
            }
            wind.Star(Tip, 0.135f, light);
        }
        if (trance > 0f)
        {
            _lastTrance = now;
            Vector3 x = _fan.forward;
            Vector3 y = _fan.up;
            for (int j = 0; j < 2; j++)
            {
                float angle = now * 7f + j * Mathf.PI;
                wind.Arc(Wrist + _fan.right * (j * 0.06f), x, y, 0.143f, angle, 4.7f, 0.025f, trance);
                wind.Streak(Wrist + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * 0.205f,
                    _fan.right * 0.044f, 0.024f, trance);
            }
        }
        if (glide)
            _lastGlide = now;
        if (glide || trance > 0f)
        {
            if (_count == 0 || _times[(_next + 31) % 32] < now)
            {
                _times[_next] = now;
                _gliding[_next] = glide;
                _charged[_next] = trance > 0f;
                _tips[_next] = Tip;
                _hands[_next] = Wrist;
                _next = (_next + 1) % 32;
                _count = Mathf.Min(32, _count + 1);
            }
        }
        else if (now - Mathf.Max(_lastGlide, _lastTrance) > 0.19f)
            _count = 0;
        Trace(wind, _tips, _gliding, now, _lastGlide, 0.19f, 0.037f);
        Trace(wind, _hands, _charged, now, _lastTrance, 0.087f, 0.023f);
    }

    private void Trace(WindMesh wind, Vector3[] path, bool[] active, float now, float last, float lifetime, float width)
    {
        if (now - last >= lifetime || _count < 2)
            return;
        int previous = -1;
        for (int i = 1; i <= _count; i++)
        {
            int k = (_next + 32 - i) % 32;
            float weight = 1f - (now - _times[k]) / lifetime;
            if (weight <= 0f)
                break;
            if (_times[k] > last)
                continue;
            if (!active[k])
                break;
            Vector3 tangent = previous < 0 ? path[k] - path[(k + 31) % 32] : path[previous] - path[k];
            wind.Thread(path[k], tangent, width * weight, weight * 0.92f, previous >= 0);
            previous = k;
        }
    }
}
