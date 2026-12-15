using Soulvail.Core.Combat;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Soulvail.Game.Views
{
    /// <summary>The independent great axe. Only the simulation moves its centre or signals a beat.</summary>
    public sealed class HurlView : MonoBehaviour
    {
        private const float PulseSeconds = 0.14f;
        private const int Segments = 48;
        private Transform _pivot;
        private MeshFilter _blade;
        private MeshRenderer _renderer;
        private TrailRenderer _trail;
        private LineRenderer _pulse;
        private bool _ready;
        private bool _pulsed;
        private float _angle;
        private float _pulseTime;

        internal void Prepare(AxeView prefab)
        {
            // Clone only the model, leaving the ordinary identity and root tracer on the prefab.
            _pivot = new GameObject("Spin pivot").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = Vector3.up * 0.9f;
            _blade = Instantiate(prefab.GetComponentInChildren<MeshFilter>(true), _pivot, false);
            _renderer = _blade.GetComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;

            var tip = new GameObject("Great axe bevel");
            tip.transform.SetParent(_blade.transform, false);
            tip.transform.localPosition = new Vector3(0.55f, 0.84f, 0f);
            _trail = tip.AddComponent<TrailRenderer>();
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.minVertexDistance = 0.035f;
            _trail.numCornerVertices = 2;
            _trail.startWidth = 0.24f;
            _trail.endWidth = 0.015f;
            _trail.startColor = Cyan(0.7f);
            _trail.endColor = Cyan(0f);
            _trail.emitting = false;

            // A thin, fleeting outline at the hit radius leaves the ground inside it visible.
            var rim = new GameObject("Hurl pulse");
            rim.transform.SetParent(transform, false);
            _pulse = rim.AddComponent<LineRenderer>();
            _pulse.shadowCastingMode = ShadowCastingMode.Off;
            _pulse.receiveShadows = false;
            _pulse.useWorldSpace = false;
            _pulse.loop = true;
            _pulse.widthMultiplier = 0.06f;
            _pulse.positionCount = Segments;
            for (int i = 0; i < Segments; i++)
            {
                float radians = i * (2f * Mathf.PI / Segments);
                _pulse.SetPosition(i, new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)));
            }
            _pulse.enabled = false;
        }

        internal void Apply(PathLook look)
        {
            _ready = look != null && look.HasAxeEdge && look.AxeSpinTrail != null && look.AxeSpinSeconds > 0f;
            if (!_ready)
            {
                Hide();
                return;
            }

            _blade.sharedMesh = look.AxeMesh;
            _renderer.sharedMaterials = new[] { _renderer.sharedMaterial, look.AxeEdge };
            _trail.sharedMaterial = _pulse.sharedMaterial = look.AxeSpinTrail;
            _trail.time = look.AxeSpinSeconds;
        }

        internal void Pulse() => _pulsed = true;

        internal void Draw(HurlFlight flight, float dt)
        {
            if (!_ready || flight.Phase == HurlPhase.Idle)
            {
                Hide();
                return;
            }
            if (!(dt > 0f))
            {
                return;
            }

            transform.position = flight.Position.ToUnity();
            bool spin = flight.Phase == HurlPhase.Spin;
            float speed = spin ? 960f : flight.Phase == HurlPhase.Return ? 720f : 540f;
            _angle = Mathf.Repeat(_angle + speed * dt, 360f);
            // Turn opposite the pair so the broad head doesn't cover its own bevel trail.
            _pivot.localRotation = Quaternion.Euler(0f, -_angle, 0f);
            _pivot.localScale = Vector3.one * (spin ? 2.4f : 2.1f);
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                _trail.Clear();
                _trail.emitting = true;
            }

            // The last pulse and the first returning step can share a tick. Keep the rim at the turn.
            _pulseTime = _pulsed ? PulseSeconds : Mathf.Max(0f, _pulseTime - dt);
            _pulsed = false;
            _pulse.enabled = _pulseTime > 0f;
            if (_pulse.enabled)
            {
                _pulse.transform.position = flight.TurnPoint.ToUnity() + Vector3.up * 0.06f;
                _pulse.transform.localScale = Vector3.one * flight.Radius;
                _pulse.startColor = _pulse.endColor = Cyan(0.55f * _pulseTime / PulseSeconds);
            }
        }

        internal void Hide()
        {
            _pulsed = false;
            _pulseTime = 0f;
            if (!gameObject.activeSelf)
            {
                return;
            }
            _trail.emitting = false;
            _trail.Clear();
            _pulse.enabled = false;
            _pulse.startColor = _pulse.endColor = Cyan(0f);
            _pulse.transform.localScale = Vector3.one;
            _angle = 0f;
            _pivot.localScale = Vector3.one;
            _pivot.localRotation = Quaternion.identity;
            gameObject.SetActive(false);
        }

        private static Color Cyan(float alpha)
        {
            Color color = Palette.Player;
            color.a = alpha;
            return color;
        }
    }
}
