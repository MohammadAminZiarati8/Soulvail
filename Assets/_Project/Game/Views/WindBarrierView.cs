using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>A single reusable shield. Its surface is suggested by moving arcs, with no full-screen fill.</summary>
internal sealed class WindBarrierView
{
    private const float Radius = 1.49f;
    private const float Form = 0.26f;
    private const float Fade = 0.28f;
    private float _start;
    private float _expiry;
    private float _hit;
    private Vector3 _toward;
    private bool _active;

    internal void Grant(float now, float seconds, float age = 0)
    {
        _start = now - age;
        _expiry = now + seconds;
        _hit = float.NegativeInfinity;
        _active = true;
    }

    internal void Clear() => _active = false;

    internal void Hit(float now, WindBarrierHit hit)
    {
        _hit = now;
        _toward = hit.TowardSource?.ToUnity() ?? Vector3.zero;
        if (hit.Broke)
            Clear();
    }

    internal void Draw(WindMesh wind, Vector3 feet, Vector3 eye, float now)
    {
        if (!_active)
            return;
        float age = now - _start;
        Vector3 centre = feet + Vector3.up * 0.91f;
        float formed = Mathf.Clamp01(age / Form);
        if (formed < 1f)
        {
            for (int j = 0; j < 2; j++)
            {
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    float progress = Mathf.Lerp(Mathf.Max(0f, formed - 0.53f), formed, t);
                    float a = j * Mathf.PI + progress * 9f;
                    float r = Mathf.Sin(progress * Mathf.PI) * Radius;
                    var tangent = new Vector3(-Mathf.Sin(a), 0.3f, Mathf.Cos(a));
                    var point = new Vector3(r * Mathf.Cos(a), 2.4f * progress, r * Mathf.Sin(a));
                    wind.Thread(feet + point, tangent, 0.042f * Mathf.Sin(t * Mathf.PI),
                        Mathf.Clamp01((1f - formed) * 4f), i > 0);
                }
            }
        }
        float opacity = Mathf.SmoothStep(0f, 1f, formed) * Mathf.SmoothStep(0f, 1f, (_expiry - now) / Fade);
        Vector3 up = Vector3.Cross(Vector3.right, eye).normalized;
        for (int i = 0; i < 3; i++)
        {
            float angle = 2.0944f * i + age * 0.75f;
            wind.Arc(centre, Vector3.right, up, Radius, angle, 2.5f, 0.026f, opacity * 0.93f);
            // Tilt the small circles toward the camera. Edge-on loops project as straight
            // chords across the hero instead of wind wrapping around the surface.
            Vector3 radial = up * Mathf.Cos(angle) + Vector3.right * Mathf.Sin(angle);
            Vector3 across = Vector3.Cross(radial, eye);
            Vector3 axis = radial * 0.8f - eye * 0.6f;
            Vector3 bend = eye * 0.8f + radial * 0.6f;
            wind.Arc(centre + axis * 0.81f, across, bend, 1.25f, 0.14f, 2.65f, 0.022f, opacity * 0.66f);
        }

        float ripple = (now - _hit) / 0.22f;
        if (ripple >= 1f)
            return;
        // Undirected damage softly brightens the crown without inventing a source.
        Vector3 normal = _toward == Vector3.zero ? Vector3.up : (_toward + Vector3.up * 0.38f).normalized;
        Vector3 x = Vector3.Cross(eye, normal).normalized;
        Vector3 y = Vector3.Cross(normal, x);
        float strength = (1f - ripple) * (_toward == Vector3.zero ? 0.38f : 1f);
        Vector3 contact = centre + normal * Radius;
        wind.Star(contact, 0.26f, strength);
        wind.Arc(contact, x, y, 0.13f + ripple * 0.48f, 0f, 6.28f, 0.041f, strength);
        wind.Arc(contact, x, y, 0.06f + ripple * 0.32f, 3f, 6.28f, 0.025f, strength);
    }
}
