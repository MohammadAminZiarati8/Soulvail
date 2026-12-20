using Soulvail.Core.Combat;
using Soulvail.Core.Ports;
using Soulvail.Game.Adapters;
using Soulvail.Game.Presentation;
using UnityEngine;

namespace Soulvail.Game.Views
{
    /// <summary>One pooled edge per live flight. Core owns travel, order and retirement.</summary>
    public sealed class CrescentWaveViews : MonoBehaviour
    {
        private IRunSession _session;
        private MeshFilter[] _pool;
        private Mesh _single;
        private Mesh _twin;
        private int _visible;

        public void Construct(IRunSession session, MeshFilter prefab, int capacity)
        {
            _session = session;
            _single = Edge(false);
            _twin = Edge(true);
            _pool = new MeshFilter[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _pool[i] = Instantiate(prefab, transform, false);
            }
        }

        private void LateUpdate()
        {
            var waves = _session.State is { } state ? state.InFlightCrescents : default;
            for (int i = 0; i < waves.Length; i++)
            {
                ref readonly CrescentWave wave = ref waves[i];
                MeshFilter view = _pool[i];
                bool twin = wave.Stroke is CrescentStroke.Twin or CrescentStroke.TwinB;
                view.sharedMesh = twin ? _twin : _single;
                float mirror = wave.Stroke == CrescentStroke.Left ? -1f : 1f;
                view.transform.localScale = new Vector3(mirror * wave.HalfWidth, 1f, 1f);
                view.transform.SetPositionAndRotation(wave.Position.ToUnity() + Vector3.up * 0.72f,
                    Quaternion.LookRotation(wave.Direction.ToUnity()));
                if (i >= _visible)
                    view.gameObject.SetActive(true);
            }
            for (int i = waves.Length; i < _visible; i++)
                _pool[i].gameObject.SetActive(false);
            _visible = waves.Length;
        }

        // Local X spans exactly [-1, 1]. Keep the bright centre on the simulated front
        // and curl the tips back, with a thin cyan lip and a translucent silver wake.
        private static Mesh Edge(bool twin)
        {
            const int segments = 32;
            const int rows = 5;
            var vertices = new Vector3[(segments + 1) * rows];
            var colors = new Color[vertices.Length];
            var indices = new int[segments * (rows - 1) * 6];
            int next = 0;
            for (int i = 0; i <= segments; i++)
            {
                float x = 2f * i / segments - 1f;
                float taper = 1f - x * x;
                float front = -x * x * (twin ? 0.48f : 0.32f + 0.1f * x);
                float width = taper * (twin ? 0.24f : 0.16f);
                int start = i * rows;
                vertices[start] = new Vector3(x, 0, front);
                vertices[start + 1] = new Vector3(x, 0, front - width * 0.18f);
                vertices[start + 2] = new Vector3(x, 0, front - width * 0.22f);
                vertices[start + 3] = new Vector3(x, 0, front - width);
                vertices[start + 4] = new Vector3(x, 0, front - width * 2.2f);
                colors[start] = colors[start + 1] = Palette.Player;
                colors[start + 2] = Color.white;
                colors[start + 3] = new Color(0.78f, 0.86f, 0.95f, twin ? 0.95f : 0.75f);
                colors[start + 4] = new Color(0.8f, 0.9f, 1f, 0f);
                if (i == segments)
                    break;
                for (int a = start; a < start + rows - 1; a++)
                {
                    indices[next++] = a;
                    indices[next++] = a + rows;
                    indices[next++] = a + 1;
                    indices[next++] = a + 1;
                    indices[next++] = a + rows;
                    indices[next++] = a + rows + 1;
                }
            }

            return new Mesh { name = twin ? "Twin Slash" : "Slash", vertices = vertices, colors = colors, triangles = indices };
        }

        private void OnDestroy()
        {
            Destroy(_single);
            Destroy(_twin);
        }
    }
}
