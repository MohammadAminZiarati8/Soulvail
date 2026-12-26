using Soulvail.Core.Combat;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Game.Adapters;
using UnityEngine;

namespace Soulvail.Game.Views
{
    /// <summary>One pooled edge per live flight. Core owns travel, order and retirement.</summary>
    public sealed class CrescentWaveViews : MonoBehaviour
    {
        internal const float Height = 0.72f;
        private IRunSession _session;
        private MeshFilter[] _pool;
        private MeshRenderer[] _renderers;
        private MaterialPropertyBlock _fade;
        private Mesh _fan;
        private Mesh _razor;
        private Mesh _single;
        private Mesh _twin;
        private Mesh _trance;
        private Mesh _diagonal;
        private Mesh _centre;
        private int _visible;
        private System.IDisposable _retired;

        public void Construct(IRunSession session, MeshFilter prefab, int capacity, DomainEventHub events)
        {
            _session = session;
            _retired = events.Subscribe<ArenaWorldRetired>(_ => Draw());
            var wind = new WindMesh(Vector3.up);
            wind.Edge(new Vector3(-1f, 0f, -0.5f), Vector3.zero, 0.6f, false);
            wind.Edge(Vector3.zero, Vector3.back * 0.38f, 1f, true);
            wind.Edge(new Vector3(1f, 0f, -0.5f), Vector3.zero, 0.6f, true);
            wind.Streak(Vector3.back * 0.54f, Vector3.forward * 0.87f, 0.07f, 0.98f);
            _razor = new Mesh { name = "Razor Dance" };
            wind.Upload(_razor);
            // A split, swept point and a long tapered wake distinguish the volley from Razor.
            wind.Edge(new Vector3(-1f, 0f, -0.22f), Vector3.zero, 0.7f, false);
            wind.Edge(new Vector3(-0.4f, 0f, 0.04f), Vector3.back * 0.38f, 1f, true);
            wind.Edge(Vector3.forward * 0.32f, Vector3.back * 0.5f, 1f, true);
            wind.Edge(new Vector3(0.4f, 0f, 0.04f), Vector3.back * 0.38f, 1f, true);
            wind.Edge(new Vector3(1f, 0f, -0.22f), Vector3.zero, 0.7f, true);
            wind.Streak(Vector3.back * 0.37f, Vector3.forward * 0.8f, 0.23f, 1f);
            _fan = new Mesh { name = "Fan of Blades" };
            wind.Upload(_fan);
            _single = Edge(wind, "Slash");
            _twin = Edge(wind, "Twin Slash", twin: true);
            _trance = Edge(wind, "Trance", twin: true, bright: true);
            _diagonal = Edge(wind, "Crosswind", diagonal: true);
            _centre = Edge(wind, "Crosswind Centre", centre: true);
            _fade = new MaterialPropertyBlock();
            _pool = new MeshFilter[capacity];
            _renderers = new MeshRenderer[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _pool[i] = Instantiate(prefab, transform, false);
                _renderers[i] = _pool[i].GetComponent<MeshRenderer>();
            }
        }

        private void LateUpdate() => Draw();

        public void Draw()
        {
            var waves = _session.State is { } state ? state.InFlightCrescents : default;
            for (int i = 0; i < waves.Length; i++)
            {
                ref readonly CrescentWave wave = ref waves[i];
                MeshFilter view = _pool[i];
                view.sharedMesh = wave.Source switch
                {
                    CrescentSource.Fan => _fan,
                    CrescentSource.Razor => _razor,
                    CrescentSource.Crosswind => _diagonal,
                    CrescentSource.CrosswindCentre => _centre,
                    CrescentSource.Trance => _trance,
                    _ => wave.Stroke is CrescentStroke.Twin or CrescentStroke.TwinB ? _twin : _single
                };
                float mirror = wave.Stroke == CrescentStroke.Left ? -1f : 1f;
                // Grow only the wake. At release a full-length tail would flare behind both boots.
                float length = wave.Source == CrescentSource.Fan
                    ? Mathf.Clamp(wave.Travelled / 1.17f, 0.08f, 1f) : 1f;
                view.transform.localScale = new Vector3(mirror * wave.HalfWidth, 1f, length);
                view.transform.SetPositionAndRotation(wave.Position.ToUnity() + Vector3.up * Height,
                    Quaternion.LookRotation(wave.Direction.ToUnity()));
                float remaining = (wave.Range - wave.Travelled) / wave.Range;
                _fade.SetFloat("_Opacity", Mathf.SmoothStep(0f, 1f, remaining / 0.16f));
                _renderers[i].SetPropertyBlock(_fade);
                if (i >= _visible)
                    view.gameObject.SetActive(true);
            }
            for (int i = waves.Length; i < _visible; i++)
                _pool[i].gameObject.SetActive(false);
            _visible = waves.Length;
        }

        // X is normalized to the exact half-width. The two outer shapes mirror with the hand.
        private static Mesh Edge(WindMesh wind, string name, bool twin = false, bool bright = false,
            bool diagonal = false, bool centre = false)
        {
            const int segments = 40;
            float depth = centre ? 0.07f : diagonal ? 0.13f : twin ? 0.48f : 0.34f;
            float width = centre ? 0.13f : diagonal ? 0.15f : twin ? 0.23f : 0.17f;
            float alpha = bright || centre ? 1f : twin ? 0.91f : 0.84f;
            for (int line = 0; line <= (twin ? 2 : 1); line++)
            {
                for (int i = 0; i <= segments; i++)
                {
                    float x = 2f * i / segments - 1f;
                    float taper = 1f - x * x;
                    float front = -x * x * depth;
                    if (diagonal)
                        front += 0.26f * x;
                    else if (!twin && !centre)
                        front -= 0.13f * x * x * x;
                    var point = new Vector3(x, 0f, front);
                    if (line == 0)
                    {
                        wind.Edge(point, Vector3.back * width * taper * (diagonal ? taper : 1f), alpha, i > 0);
                        continue;
                    }
                    float curl = twin ? 1f : 0.8f + x * 0.34f;
                    point.z -= width * (line == 1 ? 1.65f : 2.45f) * curl * (0.25f + taper * 0.75f);
                    wind.Thread(point, Vector3.right, 0.022f * taper, alpha * 0.92f, i > 0);
                }
            }
            // The rank-three front still spans the full damaging width. A forward-pointing
            // spine separates it from both diagonal tips when the three fronts meet.
            if (centre)
                wind.Streak(Vector3.back * 0.32f, Vector3.forward * 0.94f, 0.085f, 1f);
            if (!centre && !diagonal)
            {
                for (int i = 0; i < (twin ? 6 : 3); i++)
                {
                    float x = i % 2 == 0 ? 0.76f - i * 0.09f : -0.85f + i * 0.1f;
                    wind.Streak(new Vector3(x, 0, -depth * x * x - (i % 3 == 0 ? -0.07f : width * 2.6f)),
                        new Vector3(0.048f, 0, -x * 0.04f), 0.021f, alpha);
                }
            }
            var mesh = new Mesh { name = name };
            wind.Upload(mesh);
            return mesh;
        }

        private void OnDestroy()
        {
            _retired?.Dispose();
            Destroy(_fan);
            Destroy(_razor);
            Destroy(_single);
            Destroy(_twin);
            Destroy(_trance);
            Destroy(_diagonal);
            Destroy(_centre);
        }
    }
}
