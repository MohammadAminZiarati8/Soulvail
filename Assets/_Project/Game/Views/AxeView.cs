using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Soulvail.Game.Views
{
    public sealed class AxeView : MonoBehaviour
    {
        private const float SpinSpeed = 900f;
        private const float HoverSpinSpeed = 1350f;
        private const float FlashSeconds = 0.1f;

        [SerializeField] private Transform _model;
        [SerializeField] private TrailRenderer _trail;

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _plainMesh;
        private Material[] _plainMaterials;
        private Material[] _edgedMaterials;
        private TrailRenderer _spinTrail;
        private TrailRenderer _activeTrail;
        private Vector3 _modelScale;
        private Vector3 _flightScale;
        private float _angle;
        private float _flash;

        public int Id { get; private set; }

        internal void Prepare()
        {
            _modelScale = _model.localScale;
            _filter = _model.GetComponentInChildren<MeshFilter>(true);
            _renderer = _filter.GetComponent<MeshRenderer>();
            _plainMesh = _filter.sharedMesh;
            _plainMaterials = _renderer.sharedMaterials;
            _edgedMaterials = new[] { _plainMaterials[0], null };

            // The root tracer would stop at cover. Emit from the outer bevel in axe_1handed space.
            var tip = new GameObject("Blade trail");
            tip.transform.SetParent(_filter.transform, false);
            tip.transform.localPosition = new Vector3(0.55f, 0.84f, 0f);
            _spinTrail = tip.AddComponent<TrailRenderer>();
            _spinTrail.shadowCastingMode = ShadowCastingMode.Off;
            _spinTrail.receiveShadows = false;
            _spinTrail.minVertexDistance = 0.025f;
            _spinTrail.startWidth = 0.16f;
            _spinTrail.endWidth = 0.02f;
            _spinTrail.numCornerVertices = 2;
            _spinTrail.emitting = false;
            _spinTrail.enabled = false;
            _trail.emitting = false;
            SetTrailColors(_trail);
            SetTrailColors(_spinTrail);
        }

        private static void SetTrailColors(TrailRenderer trail)
        {
            trail.startColor = Palette.Player;
            Color tail = Palette.Player;
            tail.a = 0f;
            trail.endColor = tail;
        }

        public void Show(int id, Vector3 position, bool heavy = false, PathLook look = null)
        {
            if (_filter == null)
            {
                Prepare();
            }
            Id = id;
            _angle = _flash = 0f;
            _flightScale = heavy ? _modelScale * 1.4f : _modelScale;
            _model.localScale = _flightScale;
            _model.localRotation = Quaternion.identity;
            transform.position = position;
            gameObject.SetActive(true);
            Apply(look);
        }

        internal void Apply(PathLook look)
        {
            bool edged = look != null && look.HasAxeEdge;
            if (edged || _edgedMaterials[1] != null)
            {
                _edgedMaterials[1] = edged ? look.AxeEdge : null;
                _filter.sharedMesh = edged ? look.AxeMesh : _plainMesh;
                _renderer.sharedMaterials = edged ? _edgedMaterials : _plainMaterials;
            }

            if (_activeTrail != null)
            {
                _activeTrail.emitting = false;
                _activeTrail.startColor = Palette.Player;
                _activeTrail.Clear();
            }
            bool spin = look != null && look.AxeSpinTrail != null && look.AxeSpinSeconds > 0f;
            if (spin || _spinTrail.enabled)
            {
                _spinTrail.sharedMaterial = spin ? look.AxeSpinTrail : null;
                _spinTrail.time = spin ? look.AxeSpinSeconds : 0f;
                _spinTrail.enabled = spin;
                _trail.enabled = !spin;
            }
            _activeTrail = spin ? _spinTrail : _trail;
            _activeTrail.Clear();
            _activeTrail.startColor = _flash > 0f ? Palette.Wind : Palette.Player;
            _activeTrail.emitting = Id != 0;
        }

        public void Turn()
        {
            _flash = FlashSeconds;
            _activeTrail.startColor = Palette.Wind;
            _model.localScale = _flightScale * 1.3f;
        }

        public void Draw(Vector3 position, float dt, bool hovering = false)
        {
            transform.position = position;
            float speed = hovering ? HoverSpinSpeed : SpinSpeed;
            _angle = Mathf.Repeat(_angle + speed * dt, 360f);
            _model.localRotation = Quaternion.Euler(0f, _angle, 0f);
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt);
                if (!(_flash > 0f))
                {
                    _model.localScale = _flightScale;
                    _activeTrail.startColor = Palette.Player;
                }
            }
        }

        public void Hide()
        {
            Id = 0;
            _angle = _flash = 0f;
            _model.localScale = _flightScale = _modelScale;
            _model.localRotation = Quaternion.identity;
            Apply(null);
            gameObject.SetActive(false);
        }
    }
}
