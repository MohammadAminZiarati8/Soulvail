using System;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Game.Adapters;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Views
{
    /// <summary>Local footwork under an independent, spine-up fan guard.</summary>
    public sealed class DervishAnimatorView : MonoBehaviour
    {
        public const string UpperBodyLayer = "Upper Body";

        // dervish_actions.py centres support on the same foot in every direction.
        // Each 0.6 s cycle travels 2.8 m before the prefab's uniform scale.
        private const float StrideSeconds = 0.6f;
        private const float StrideSpeed = 2.8f / StrideSeconds;
        private const float RaiseSeconds = 0.18f;
        private const float LowerSeconds = 0.26f;

        [SerializeField] private Animator _animator;

        private readonly int _moveX = Animator.StringToHash("MoveX");
        private readonly int _moveZ = Animator.StringToHash("MoveZ");
        private readonly int _moveSpeed = Animator.StringToHash("MoveSpeed");
        private readonly int _guard = Animator.StringToHash("Guard");
        private PlayerView _player;
        private IRunSession _session;
        private IDisposable _target;
        private IDisposable _clear;
        private IDisposable _arrived;
        private IDisposable _death;
        private IDisposable _ended;
        private int _upper;
        private bool _hasTarget;
        private float _raise;

        [Inject]
        public void Construct(DomainEventHub hub, PlayerView player, IRunSession session)
        {
            _player = player;
            _session = session;
            _upper = _animator.GetLayerIndex(UpperBodyLayer);
            _target = hub.Subscribe<TargetChanged>(e => _hasTarget = e.Id >= 0);
            _clear = hub.Subscribe<StageCleared>(_ => _hasTarget = false);
            _arrived = hub.Subscribe<StageArrived>(_ => _hasTarget = false);
            _death = hub.Subscribe<PlayerDied>(_ => _hasTarget = false);
            _ended = hub.Subscribe<RunEnded>(_ => _hasTarget = false);
        }

        private void OnDestroy()
        {
            _target?.Dispose();
            _clear?.Dispose();
            _arrived?.Dispose();
            _death?.Dispose();
            _ended?.Dispose();
        }

        private void Update() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            if (!(dt > 0f) || _player == null)
                return;

            // PlayerView already carries Core's turn and acceleration. Preserve the
            // stationary leg pose during Glide until its own motion takes over.
            Vector3 local = _session?.State?.IsGliding == true
                ? Vector3.zero
                : transform.InverseTransformDirection(_player.Velocity);
            local.y = 0f;
            _raise = Mathf.MoveTowards(_raise, _hasTarget ? 1f : 0f, dt / (_hasTarget ? RaiseSeconds : LowerSeconds));
            float guard = Mathf.SmoothStep(0f, 1f, _raise);

            // At half stick, shorten the step and slow its cadence. The centre
            // of the tree blends the two longer idle loops into the cycle.
            float pace = local.magnitude / (StrideSpeed * transform.lossyScale.y);
            float travel = Mathf.Clamp01(Mathf.Sqrt(pace));
            float idleSeconds = Mathf.Lerp(3.2f, 2.4f, guard);
            float cycle = Mathf.Lerp(idleSeconds, StrideSeconds, travel);
            float cadence = Mathf.Max(1f / idleSeconds, Mathf.Max(travel, pace) / StrideSeconds);
            Vector3 direction = local.normalized * travel;
            _animator.SetFloat(_moveX, direction.x);
            _animator.SetFloat(_moveZ, direction.z);
            _animator.SetFloat(_moveSpeed, cycle * cadence);
            _animator.SetFloat(_guard, guard);
            _animator.SetLayerWeight(_upper, guard);
        }
    }
}
