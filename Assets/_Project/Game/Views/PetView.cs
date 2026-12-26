using System;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Authoring;
using Soulvail.Game.Pooling;
using Soulvail.Game.Presentation;
using UnityEngine;

namespace Soulvail.Game.Views
{
    public sealed class PetView : MonoBehaviour, IPoolable
    {
        private const float LeapHeight = 0.6f;
        private const float HowlGlowIntensity = 0.2f;

        [SerializeField] private Animator _animator;
        [SerializeField] private PetHealthBar _healthBar;
        [SerializeField] private GuardianMotion _guardian;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Bite = Animator.StringToHash("Bite");
        private static readonly int RoarTrigger = Animator.StringToHash("Roar");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Hit = Animator.StringToHash("Base Layer.Hit");
        private static readonly int Fallen = Animator.StringToHash("Base Layer.Fall");
        private static readonly int GetUp = Animator.StringToHash("Base Layer.GetUp");

        private static readonly int LeapTrigger = Animator.StringToHash("Leap");
        private static readonly int Land = Animator.StringToHash("Base Layer.Land");

        private Vector3 _leapFrom;
        private Vector3 _leapTo;
        private float _leapSeconds;
        private float _leapElapsed;
        private Func<int, float?> _healthFraction;
        private bool _heeling;
        private bool _fallen;
        private SkinnedMeshRenderer _body;
        private Material _bodyMaterial;
        private Material _howlMaterial;
        private float _howlUntil;
        private bool _howlGlowing;

        public int Id { get; private set; }
        public Vector3 Velocity { get; private set; }
        internal Animator Model => _animator;
        internal bool FallenOrLeaping => _fallen || _leapSeconds > 0f;
        internal HoundFormView Forms { get; set; }

        internal void FollowRider(PlayerView player)
        {
            transform.SetPositionAndRotation(player.Position, player.transform.rotation);
            _animator.transform.localRotation = Quaternion.identity;
            Velocity = player.ResolvedVelocity;
        }

        internal void LeaveRide()
        {
            Velocity = Vector3.zero;
            if (gameObject.activeInHierarchy)
            {
                _guardian.ResumeAfterRide();
                _guardian.Heel(_heeling);
            }
        }

        internal void SwitchModel(Animator model, HoundFormDefinition.Form form, float clearance)
        {
            _animator.gameObject.SetActive(false);
            _animator = model;
            model.gameObject.SetActive(true);
            _guardian.Replace(model, form);
            _healthBar.SetClearance(clearance);
            RefreshHealth();
        }

        public void Bind(int id, Vector3 position, float healthFraction, Camera camera,
            Func<int, float?> readHealthFraction = null)
        {
            Id = id;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            _healthFraction = readHealthFraction;
            Velocity = Vector3.zero;
            _fallen = false;
            _leapSeconds = 0f;
            SetHeeling(false);
            _healthBar.Bind(healthFraction, camera);
            if (_guardian != null)
            {
                _guardian.Bind(_animator, id, position);
                return;
            }
            _animator.ResetTrigger(LeapTrigger);
            _animator.ResetTrigger(RoarTrigger);
            _animator.ResetTrigger(Bite);
            _animator.SetFloat(Speed, 0f);
            _animator.Play(Locomotion, 0, 0f);
        }

        internal Vector3 LeapFrom => _leapFrom;
        internal float LeapElapsed => _leapSeconds > 0 ? _leapElapsed : 0;

        internal void ResumeLeap(Vector3 from, Vector3 target, float seconds, float elapsed)
        {
            _leapFrom = from;
            _leapTo = target;
            _leapElapsed = elapsed;
            _leapSeconds = seconds;
            Velocity = (target - from) / seconds;
            Vector3 flat = new(Velocity.x, 0, Velocity.z);
            if (flat.sqrMagnitude > 0)
                transform.rotation = Quaternion.LookRotation(flat);
            StepLeap(0);
        }

        public void Leap(Vector3 to, float seconds)
        {
            if (_fallen || !(seconds > 0f))
            {
                return;
            }

            _leapFrom = transform.position;
            _leapTo = to;
            _leapElapsed = 0f;
            _leapSeconds = seconds;
            Velocity = (to - _leapFrom) / seconds;
            var facing = new Vector3(Velocity.x, 0f, Velocity.z);
            if (facing.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(facing);
            }

            if (_guardian != null)
            {
                _guardian.Flight(0f);
                return;
            }
            _animator.ResetTrigger(Bite);
            _animator.ResetTrigger(RoarTrigger);
            _animator.SetTrigger(LeapTrigger);
        }

        public void StepLeap(float dt) => StepLeap(dt, null);

        internal void StepLeap(float dt, float? remaining)
        {
            if (_leapSeconds == 0f)
            {
                return;
            }

            _leapElapsed = remaining.HasValue ? _leapSeconds - Mathf.Max(0f, remaining.Value) : _leapElapsed + dt;
            float progress = Mathf.Clamp01(_leapElapsed / _leapSeconds);
            if (progress >= 1f)
            {
                transform.position = _leapTo;
                Velocity = Vector3.zero;
                _leapSeconds = 0f;
                if (_guardian != null)
                {
                    _guardian.Land();
                    return;
                }
                _animator.ResetTrigger(LeapTrigger);
                _animator.SetFloat(Speed, 0f);
                _animator.Play(Land, 0, 0f);
                return;
            }

            transform.position = Vector3.Lerp(_leapFrom, _leapTo, progress)
                + Vector3.up * (4f * LeapHeight * progress * (1f - progress));
            if (remaining == null)
                _guardian?.Flight(progress);
        }

        public void Apply(in EnemyMoveIntent intent, float dt, ArenaView arena = null)
        {
            if (_fallen || _leapSeconds > 0f)
            {
                return;
            }

            Velocity = intent.Velocity.ToUnity();
            Vector3 next = transform.position + Velocity * dt;
            transform.position = arena == null ? next : arena.ConstrainPet(next);
            var facing = new Vector3(intent.FacingXZ.X, 0f, intent.FacingXZ.Y);
            if (facing.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(facing);
            }

            float speed = Velocity.magnitude;
            // The Boar still uses its legacy healing blend. Guardian tracks the measured stride.
            _animator.SetFloat(Speed, _guardian == null && _heeling && speed > 0f ? 4f : speed);
        }

        public void StepPresentation(float dt, RunState state)
        {
            if (_guardian != null && _leapSeconds == 0f && dt > 0f)
            {
                _guardian.Step(dt, Velocity, state?.ReadPetPose(Id) ?? default,
                    state?.EnemyCount > 0, state?.PlayerPosition.ToUnity() ?? transform.position,
                    state?.PlayerFacing.ToUnity() ?? transform.forward);
            }
        }

        public void PlayBite(int targetId = 0)
        {
            if (Forms?.Ride?.Rampage() == true)
                return;
            if (!FallenOrLeaping)
                Forms?.Interrupt();
            if (_guardian != null)
            {
                if (!_fallen && _leapSeconds == 0f)
                    _guardian.Impact(targetId);
                return;
            }
            if (!_fallen && _leapSeconds == 0f && _animator.GetCurrentAnimatorStateInfo(0).fullPathHash != GetUp)
            {
                _animator.SetTrigger(Bite);
            }
        }

        public void Roar()
        {
            if (!_fallen && _leapSeconds == 0f)
            {
                if (_guardian != null)
                {
                    _guardian.Howl(roar: true);
                    return;
                }
                _animator.ResetTrigger(Bite);
                _animator.SetTrigger(RoarTrigger);
            }
        }

        public void Howl(float seconds, float now)
        {
            if (_fallen)
            {
                return;
            }

            if (_guardian != null)
                _guardian.Howl(roar: false);
            else
                Roar();
            Glow(seconds, now);
        }

        /// <summary>BT-06b: the frenzied animal wears the Howl glow and the attack-up icon for the buff.</summary>
        public void Frenzy(float seconds, float now)
        {
            if (_fallen || !(seconds > 0f))
            {
                return;
            }

            Glow(seconds, now);
            _healthBar.SetFrenzied(true);
        }

        private void Glow(float seconds, float now)
        {
            if (!(seconds > 0f))
            {
                return;
            }

            if (_body == null)
                _body = GetComponentInChildren<SkinnedMeshRenderer>();
            if (!_howlGlowing && _bodyMaterial != _body.sharedMaterial)
            {
                _bodyMaterial = _body.sharedMaterial;
                if (_howlMaterial == null)
                    _howlMaterial = new Material(_bodyMaterial);
                else
                    _howlMaterial.CopyPropertiesFromMaterial(_bodyMaterial);
                _howlMaterial.EnableKeyword("_EMISSION");
                _howlMaterial.SetColor("_EmissionColor", Palette.Player * HowlGlowIntensity);
            }

            _howlUntil = now + seconds;
            _howlGlowing = true;
            _body.sharedMaterial = _howlMaterial;
        }

        public void StepHowl(float now)
        {
            if (_howlGlowing && now >= _howlUntil)
            {
                ClearHowlGlow();
            }
        }

        private void ClearHowlGlow()
        {
            if (_howlGlowing)
            {
                _body.sharedMaterial = _bodyMaterial;
                _howlGlowing = false;
            }

            _healthBar.SetFrenzied(false);
        }

        public void PlayHit()
        {
            if (Forms?.Ride?.Hit() == true)
            {
                RefreshHealth();
                return;
            }
            if (!FallenOrLeaping)
                Forms?.Interrupt();
            if (_guardian != null)
            {
                if (!_fallen && _leapSeconds == 0f)
                    _guardian.Hit();
                RefreshHealth();
                return;
            }
            _animator.ResetTrigger(Bite);
            _animator.Play(Hit, 0, 0f);
            RefreshHealth();
        }

        public void SetHeeling(bool heeling)
        {
            _heeling = heeling;
            _guardian?.Heel(heeling);
            _healthBar.SetPulsing(heeling);
        }

        public void Fall(Vector3 position)
        {
            Forms?.Ride?.Detach();
            Forms?.Interrupt();
            _fallen = true;
            ClearHowlGlow();
            _leapSeconds = 0f;
            Velocity = Vector3.zero;
            transform.position = position;
            _healthBar.SetVisible(false);
            if (_guardian != null)
            {
                _guardian.Fall();
                return;
            }
            _animator.ResetTrigger(LeapTrigger);
            _animator.ResetTrigger(RoarTrigger);
            _animator.ResetTrigger(Bite);
            _animator.Play(Fallen, 0, 0f);
        }

        public void Rise()
        {
            _fallen = false;
            RefreshHealth();
            _healthBar.SetVisible(true);
            SetHeeling(true);
            if (_guardian != null)
            {
                _guardian.Rise();
                return;
            }
            _animator.Play(GetUp, 0, 0f);
        }

        private void LateUpdate()
        {
            StepHowl(Time.time);
            RefreshHealth();
        }

        private void OnDestroy()
        {
            if (_howlMaterial == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_howlMaterial);
            }
            else
            {
                DestroyImmediate(_howlMaterial);
            }
        }

        private void RefreshHealth()
        {
            if (_healthFraction?.Invoke(Id) is float fraction)
            {
                _healthBar.SetFraction(fraction);
            }
        }

        public void OnSpawn() { }

        public void OnDespawn()
        {
            Forms?.Release();
            ClearHowlGlow();
            _healthFraction = null;
            _leapSeconds = 0f;
            Id = 0;
            Velocity = Vector3.zero;
        }
    }
}
