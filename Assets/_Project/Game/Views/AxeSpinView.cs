using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;

namespace Soulvail.Game.Views
{
    /// <summary>Two hands share two trails. Neither the player root nor the pooled axes are posed here.</summary>
    public sealed class AxeSpinView : MonoBehaviour
    {
        [SerializeField] private Transform _rig;
        [SerializeField] private Transform _leftArm;
        [SerializeField] private Transform _rightArm;
        [SerializeField] private Transform _leftAxe;
        [SerializeField] private Transform _rightAxe;

        private IRunSession _session;
        private PathLookView _appearance;
        private Animator _animator;
        private AnimatorCullingMode _culling;
        private Blade _left, _right;
        private Quaternion _start, _rigRotation;
        private bool _spinning, _posed;

        [Inject]
        public void Construct(IRunSession session)
        {
            _session = session;
            _appearance = GetComponent<PathLookView>();
            _animator = GetComponent<Animator>();
            _left ??= new Blade(transform, _leftArm, _leftAxe);
            _right ??= new Blade(transform, _rightArm, _rightAxe);
            Clear();
        }

        // Called after the Animator has evaluated locomotion, rescue, jump and hit reactions.
        internal void Draw(bool whirling, bool freeToPose, int? leftId, int? rightId)
        {
            if (_session == null || !isActiveAndEnabled)
            {
                return;
            }
            RunState state = _session.State;
            PathLook look = _appearance.Look;
            if (state == null || look == null || !look.HasAxeEdge || look.AxeSpinTrail == null || look.AxeSpinSeconds <= 0f)
            {
                Clear();
                return;
            }

            if (whirling && state.WhirlingAxes.IsActive)
            {
                if (!_spinning)
                {
                    // When a culled rig becomes visible, Unity can resample the arms at render
                    // time, after LateUpdate. Keep the two hand sockets in the spin pose.
                    _culling = _animator.cullingMode;
                    _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    // A change of movement facing must not cancel the spin.
                    _start = transform.rotation;
                    _spinning = true;
                }
                Quaternion yaw = _start * Quaternion.Euler(0f, state.WhirlingAxes.ElapsedSeconds * 720f, 0f);
                Vector3 side = yaw * Vector3.right;
                if (freeToPose)
                {
                    _rigRotation = _rig.localRotation;
                    _rig.rotation = yaw * _rigRotation;
                    _left.Extend(-side);
                    _right.Extend(side);
                    _posed = true;
                }

                // Follow the rendered body, including this tick's movement after the core snapshot.
                Vector3 centre = transform.position + Vector3.up * 0.7f;
                _left.Arc(look, centre, -side);
                _right.Arc(look, centre, side);
            }
            else if (state.AxeStorm.Active)
            {
                _left.Follow(look, state.InFlightAxes, leftId);
                _right.Follow(look, state.InFlightAxes, rightId);
            }
            else
            {
                Clear();
            }
        }

        // Remove last frame's offsets before animation writes this frame's bones, even if culled.
        internal void RestorePose()
        {
            if (_posed)
            {
                _rig.localRotation = _rigRotation;
                _left.Restore();
                _right.Restore();
                _posed = false;
            }
        }

        internal void Clear()
        {
            RestorePose();
            if (_spinning)
            {
                _animator.cullingMode = _culling;
                _spinning = false;
            }
            _left?.Stop();
            _right?.Stop();
        }

        private void OnDisable() => Clear();

        private sealed class Blade
        {
            private readonly Transform _upper, _lower, _axe;
            private readonly TrailRenderer _trail;
            private Quaternion _shoulder, _elbow, _grip;
            private Vector3 _scale;
            private int _flight;
            private AxePass _pass;
            private bool _emitting;

            internal Blade(Transform parent, Transform upper, Transform axe)
            {
                _upper = upper;
                _lower = upper.GetChild(0);
                _axe = axe;
                var emitter = new GameObject("Axe streak");
                emitter.transform.SetParent(parent, false);
                _trail = emitter.AddComponent<TrailRenderer>();
                _trail.shadowCastingMode = ShadowCastingMode.Off;
                _trail.receiveShadows = false;
                _trail.minVertexDistance = 0.03f;
                _trail.numCornerVertices = 2;
                _trail.endWidth = 0.01f;
                Color cyan = Palette.Player;
                cyan.a = 0.72f;
                _trail.startColor = cyan;
                cyan.a = 0f;
                _trail.endColor = cyan;
                _trail.emitting = false;
                _trail.enabled = false;
                _trail.sharedMaterial = null;
            }

            internal void Extend(Vector3 side)
            {
                _shoulder = _upper.localRotation;
                _elbow = _lower.localRotation;
                _grip = _axe.localRotation;
                _scale = _axe.localScale;
                // Rig_Medium's arm bones and the axe shaft both run along local Y.
                _upper.rotation = Quaternion.FromToRotation(_upper.up, side) * _upper.rotation;
                _lower.rotation = Quaternion.FromToRotation(_lower.up, side) * _lower.rotation;
                _axe.rotation = Quaternion.LookRotation(Vector3.down, side);
                _axe.localScale = _scale * 1.75f;
            }

            internal void Restore()
            {
                _upper.localRotation = _shoulder;
                _lower.localRotation = _elbow;
                _axe.localRotation = _grip;
                _axe.localScale = _scale;
            }

            internal void Arc(PathLook look, Vector3 centre, Vector3 side)
            {
                // A short, tapered sweep just inside the two-metre reach, leading with the bevel.
                Vector3 bevel = Quaternion.Euler(0f, 22f, 0f) * side;
                Trace(look, centre + bevel * 1.8f, 0.3f, look.AxeSpinSeconds);
            }

            internal void Follow(PathLook look, ReadOnlySpan<Axe> axes, int? id)
            {
                foreach (ref readonly Axe axe in axes)
                {
                    if (axe.Id != id || axe.Pass == AxePass.Hover)
                    {
                        continue;
                    }
                    // A returning axe can change slots when its sibling arrives first.
                    if (_flight != axe.Id || _pass != axe.Pass)
                    {
                        Stop();
                        _flight = axe.Id;
                        _pass = axe.Pass;
                    }
                    Trace(look, axe.Position.ToUnity() + Vector3.up * 0.14f,
                        axe.IsHeavy ? 0.21f : 0.15f, look.AxeSpinSeconds * 0.6f);
                    return;
                }
                Stop();
            }

            private void Trace(PathLook look, Vector3 position, float width, float seconds)
            {
                _trail.transform.position = position;
                if (!_emitting)
                {
                    _trail.sharedMaterial = look.AxeSpinTrail;
                    _trail.time = seconds;
                    _trail.startWidth = width;
                    _trail.enabled = true;
                    _trail.Clear();
                    _trail.emitting = _emitting = true;
                }
            }

            internal void Stop()
            {
                if (!_emitting)
                {
                    return;
                }
                _flight = 0;
                _trail.emitting = _emitting = false;
                _trail.enabled = false;
                _trail.Clear();
                _trail.sharedMaterial = null;
                _trail.transform.localPosition = Vector3.zero;
            }
        }
    }
}
