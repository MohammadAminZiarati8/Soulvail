using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Views
{
    /// <summary>Layers the throw over locomotion and tracks the two visible axes by flight id.</summary>
    public sealed class BeastmasterAnimatorView : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private GameObject _leftAxe;
        [SerializeField] private GameObject _rightAxe;
        [SerializeField] private AxeSpinView _spin;

        private readonly int _moving = Animator.StringToHash("Moving");
        private readonly int _throw = Animator.StringToHash("Throw.Throw");
        private readonly int _empty = Animator.StringToHash("Throw.Empty");
        private readonly int _hit = Animator.StringToHash("Hit");
        private readonly int _dead = Animator.StringToHash("Dead");
        private readonly int _rescuing = Animator.StringToHash("Rescuing");
        private readonly int _jump = Animator.StringToHash("Base Layer.Jump_Full_Short");
        private readonly int _reaction = Animator.StringToHash("Base Layer.Hit");
        private readonly int _kneel = Animator.StringToHash("Base Layer.Interact");
        private bool _whirling;
        private bool _swap;
        private bool _rescueAdvanced;
        private PlayerView _body;
        private int _throwLayer;
        private int? _leftFlight;
        private int? _rightFlight;
        private bool _died;
        private IDisposable[] _subscriptions;
        private DomainEventHub _events;
        private ContentCatalog _catalog;
        private Renderer[] _footRenderers;
        private bool[] _hidden;
        private bool _riding;

        // Keep the live rig subscribed. An axe already in flight can return during a ride.
        internal void PrepareRide()
        {
            _footRenderers = GetComponentsInChildren<Renderer>(true);
            _hidden = new bool[_footRenderers.Length];
        }

        internal void SetRiding(bool riding)
        {
            if (_riding == riding)
                return;
            _riding = riding;
            if (riding)
            {
                _spin.Clear();
                StopRescue();
                _animator.Play(_empty, _throwLayer, 0f);
            }
            for (int i = 0; i < _footRenderers.Length; i++)
            {
                Renderer part = _footRenderers[i];
                if (part == null)
                    continue;
                if (riding)
                    _hidden[i] = part.forceRenderingOff;
                part.forceRenderingOff = riding || _hidden[i];
            }
        }

        [Inject]
        public void Construct(DomainEventHub events, ContentCatalog catalog = null)
        {
            Unsubscribe();
            _events = events;
            _catalog = catalog;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            DomainEventHub events = _events;
            if (events == null || _subscriptions != null)
            {
                return;
            }
            _subscriptions = new IDisposable[]
            {
                events.Subscribe<RunStarted>(evt =>
                {
                    _swap = _catalog != null && _catalog.TryGetCharacter(evt.CharacterId, out CharacterSpec character)
                        && character.MovementSkill.Kind == MovementSkillKind.Swap;
                }),
                events.Subscribe<ArenaHeroBound>(e =>
                {
                    if (e.Whirl.IsActive)
                        OnWhirl(e.Whirl);
                    if (e.Direction != default && _swap)
                        PlaySwap(e.ChargePhase);
                }),
                events.Subscribe<ChargeStarted>(_ => PlaySwap()),
                events.Subscribe<PlayerAttacked>(OnAttacked),
                events.Subscribe<AxeThrown>(OnThrown),
                events.Subscribe<AxeCaught>(OnCaught),
                events.Subscribe<WhirlingAxesChanged>(OnWhirl),
                events.Subscribe<PlayerDamaged>(OnDamaged),
                events.Subscribe<PlayerDied>(OnDied),
                events.Subscribe<RescueProgressed>(_ => _rescueAdvanced = true),
                events.Subscribe<PetRose>(_ => StopRescue()),
                events.Subscribe<ArenaWorldRetired>(_ =>
                {
                    if (!_whirling)
                    {
                        ReleasePair();
                        _animator.Play(_empty, _throwLayer, 0f);
                    }
                }),
                events.Subscribe<StageCleared>(_ => ResetHands()),
                events.Subscribe<StageTransitionStarted>(_ => ResetHands()),
                events.Subscribe<StageArrived>(_ => ResetHands()),
                events.Subscribe<RunEnded>(_ => ResetHands()),
            };
        }

        private void Awake()
        {
            _body = GetComponentInParent<PlayerView>();
            _throwLayer = _animator.GetLayerIndex("Throw");
        }

        private void Update()
        {
            _spin.RestorePose();
            _animator.SetBool(_moving, IsMoving());
        }

        private void LateUpdate()
        {
            bool kneeling;
            if (Time.timeScale == 0f)
            {
                kneeling = _animator.GetBool(_rescuing);
            }
            else
            {
                kneeling = !_died && _rescueAdvanced && !IsMoving();
                _animator.SetBool(_rescuing, kneeling);
                _rescueAdvanced = false;
            }
            AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
            bool free = !_died && !kneeling && !_riding;
            _animator.SetLayerWeight(_throwLayer, free && !_whirling && current.fullPathHash != _jump ? 1f : 0f);
            bool pose = _whirling && free && !PriorityPose(current) && !PriorityPose(_animator.GetNextAnimatorStateInfo(0));
            _spin.Draw(_whirling, pose, _leftFlight, _rightFlight);
        }

        private bool PriorityPose(AnimatorStateInfo state) =>
            state.fullPathHash == _jump || state.fullPathHash == _reaction || state.fullPathHash == _kneel;

        private void PlaySwap(float phase = 0)
        {
            if (_swap && !_died)
            {
                StopRescue();
                _animator.SetLayerWeight(_throwLayer, 0f);
                _animator.Play(_jump, 0, phase);
            }
        }

        private bool IsMoving() => !_died && _body != null && _body.Velocity.sqrMagnitude > 0.01f;

        private void StopRescue()
        {
            _rescueAdvanced = false;
            _animator.SetBool(_rescuing, false);
        }

        private void OnDisable()
        {
            SetRiding(false);
            Unsubscribe();
            ReleasePair();
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_subscriptions == null)
            {
                return;
            }

            foreach (IDisposable subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions = null;
        }

        private void OnAttacked(PlayerAttacked evt)
        {
            if (!_died && !_whirling && evt.Kind == WeaponKind.ReturningAxe)
            {
                _animator.Play(_throw, _throwLayer, 0f);
            }
        }

        private void OnThrown(AxeThrown evt)
        {
            if (_whirling || _died)
            {
                return;
            }
            if (!_leftFlight.HasValue)
            {
                _leftFlight = evt.Id;
                _leftAxe.SetActive(false);
            }
            else if (!_rightFlight.HasValue)
            {
                _rightFlight = evt.Id;
                _rightAxe.SetActive(false);
            }
        }

        private void OnCaught(AxeCaught evt)
        {
            if (_leftFlight == evt.Id)
            {
                _leftFlight = null;
                _leftAxe.SetActive(true);
            }
            else if (_rightFlight == evt.Id)
            {
                _rightFlight = null;
                _rightAxe.SetActive(true);
            }
        }

        private void OnWhirl(WhirlingAxesChanged evt)
        {
            // Recall can follow just one catch, or an attack draw that never launched.
            ReleasePair();
            if (evt.IsActive && !_died)
            {
                _whirling = true;
                _animator.SetLayerWeight(_throwLayer, 0f);
                _animator.Play(_empty, _throwLayer, 0f);
            }
        }

        private void ReleasePair()
        {
            _whirling = false;
            _spin.Clear();
            _leftFlight = null;
            _rightFlight = null;
            _leftAxe.SetActive(true);
            _rightAxe.SetActive(true);
        }

        private void ResetHands()
        {
            StopRescue();
            ReleasePair();
            _animator.Play(_empty, _throwLayer, 0f);
        }

        private void OnDamaged(PlayerDamaged evt)
        {
            if (!_died && !evt.Blocked && !evt.IsPulse && evt.ToHp > 0f)
            {
                _animator.SetTrigger(_hit);
            }
        }

        private void OnDied(PlayerDied evt)
        {
            _died = true;
            ResetHands();
            _animator.SetLayerWeight(_throwLayer, 0f);
            _animator.SetBool(_dead, true);
        }
    }
}
