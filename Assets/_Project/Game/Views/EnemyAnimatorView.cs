using System;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using UnityEngine;
using VContainer;

// Block namespace, deliberately — see the note in BootScope.cs. Unity 6.3's script importer cannot
// find the type in a file-scoped namespace, and Rootling.prefab's reference to this component would
// silently deserialise as null with nothing reported anywhere (M0-11).
namespace Soulvail.Game.Views
{
    /// <summary>
    /// Drives an enemy body's <see cref="Animator"/> from what core already publishes: the legs from
    /// the body's velocity, a strike from its wind-up, a flinch from a hit, a fall from its death
    /// (M7-05h). It decides nothing. A hopping body's Locomotion restarts on every takeoff and plays
    /// at 1x, so the leap on screen is the hop core moves it through.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b><see cref="PlayerAnimatorView"/>'s shape, for an enemy.</b> It sits on the model, finds its
    /// <see cref="EnemyView"/> above it, and reads that view's velocity every frame. It subscribes to
    /// <see cref="EnemyTelegraph"/>, <see cref="EnemyDamaged"/> and <see cref="EnemyDied"/>, and
    /// filters each by the body's id, as <see cref="EnemyHitFeedback"/> does — a pooled body is
    /// injected once and keeps its subscriptions for the pool's life, and an unbound one matches no
    /// event.
    /// </para>
    /// <para>
    /// <b>The strike lands when core's does.</b> <see cref="EnemyTelegraph.Duration"/> is the wind-up
    /// core is counting. The Attack state starts <see cref="_windupFromSeconds"/> into its clip — a
    /// transition offset in the controller, with the hands already rising — and plays at the rate
    /// that brings the clip's blow at <see cref="_strikeSeconds"/> to the end of the wind-up. So the
    /// blow on screen and the damage are one moment (GD §9.1 rule 1), whatever a depth or an affix
    /// does to the wind-up.
    /// </para>
    /// <para>
    /// <b>A long wind-up can hand the follow-through back to the clip</b> (JG-13a). With
    /// <see cref="_releaseAtClipSpeed"/> on, <c>AttackRate</c> returns to 1 once the wind-up has passed
    /// in <see cref="Step"/>, so what plays after the blow is not stretched by the wind-up's slow rate.
    /// Off, the rate holds until the next wind-up, as every body but Mother Pitcher's plays it.
    /// </para>
    /// <para>
    /// <b>A body with more than one attack picks it by <c>Move</c></b> (JG-04d). The view sets that
    /// int from <see cref="EnemyTelegraph.Move"/> just before the trigger, so the controller's
    /// transitions see both on the same frame. Unity warns on every write to a parameter a controller
    /// lacks, so whether this one has it is asked once, on the first wind-up (<see cref="_hasMove"/>);
    /// every body but a boss's lacks it and plays exactly as before.
    /// </para>
    /// <para>
    /// <b>A pooled body forgets its life in <see cref="Forget"/></b>, which <see cref="EnemyView"/>'s
    /// despawn calls beside the feedback's reset (AR §18.4). Without it a body rented after a death
    /// would rise from the floor into its first walk.
    /// </para>
    /// </remarks>
    public sealed class EnemyAnimatorView : MonoBehaviour
    {
        /// <summary>How fast the shown speed chases the body's, in m/s per second — the player's.</summary>
        private const float SpeedFollowRate = 24f;

        /// <summary>
        /// The slowest and fastest the walk plays. Below the floor the legs creep; above the ceiling
        /// they blur, and the feet are left to slide instead — KayKit's crouched walk covers little
        /// ground at this body's size, so a Husk's 2 m/s is past the ceiling (M7-05h As built).
        /// </summary>
        private const float MinWalkRate = 0.6f;

        private const float MaxWalkRate = 4f;

        [Tooltip("The Animator on the model. Required: this component exists only to drive one.")]
        [SerializeField] private Animator _animator;

        [Tooltip("The ground speed the walk clip covers at 1x on this body, in m/s — its stride over " +
                 "its length, at the model's scale in the prefab.")]
        [Min(0.01f)]
        [SerializeField] private float _strideSpeed = 0.37f;

        [Tooltip("How far into the attack clip the Attack state starts, in seconds at 1x. Must match " +
                 "the transition offset in the controller, which the prefab's test checks.")]
        [Min(0f)]
        [SerializeField] private float _windupFromSeconds = 0.35f;

        [Tooltip("Where in the attack clip the blow lands, in seconds at 1x — the moment the rate " +
                 "brings to the end of core's wind-up.")]
        [Min(0.01f)]
        [SerializeField] private float _strikeSeconds = 0.87f;

        [Tooltip("A body whose archetype hops (EnemySpec.HopTime above 0). Each takeoff restarts " +
                 "the Locomotion state at its first frame and plays it at 1x, so the clip's leap is " +
                 "the hop core is moving it through.")]
        [SerializeField] private bool _hops;

        [Tooltip("Once core's wind-up has passed, return the attack to 1x, so the clip after the blow " +
                 "plays at its own speed rather than the wind-up's (JG-13a). For a wind-up long " +
                 "enough to crawl the follow-through.")]
        [SerializeField] private bool _releaseAtClipSpeed;

        [Tooltip("Base movement speed for controllers with a Run bool; zero leaves it unused.")]
        [SerializeField] private float _runBaseSpeed;

        [Tooltip("The ground speed the run clip covers at 1x, in m/s, while the Run bool is on. Zero " +
                 "plays the run at the walk's stride.")]
        [Min(0f)]
        [SerializeField] private float _runStrideSpeed;

        [SerializeField] private bool _turnsInPlace;

        [SerializeField] private bool _sidewinds;

        [SerializeField] private bool _backsAway;

        private readonly int _turningId = Animator.StringToHash("Turning");
        private readonly int _antlionPhaseId = Animator.StringToHash("AntlionPhase");
        private readonly int _shinePhaseId = Animator.StringToHash("ShinePhase");
        private readonly int _vulturePhaseId = Animator.StringToHash("VulturePhase");
        private readonly int _cobraPhaseId = Animator.StringToHash("CobraPhase");
        private readonly int _channelingId = Animator.StringToHash("Channeling");
        private readonly int _mendingId = Animator.StringToHash("Mending");
        private readonly int _aimDroppedId = Animator.StringToHash("AimDropped");
        private readonly int _backingId = Animator.StringToHash("Backing");
        private readonly int _sidewaysId = Animator.StringToHash("Sideways");
        private readonly int _strikeMissedId = Animator.StringToHash("StrikeMissed");
        private readonly int _speedId = Animator.StringToHash("Speed");
        private readonly int _walkRateId = Animator.StringToHash("WalkRate");
        private readonly int _attackRateId = Animator.StringToHash("AttackRate");
        private readonly int _attackId = Animator.StringToHash("Attack");
        private readonly int _moveId = Animator.StringToHash("Move");
        private readonly int _hitId = Animator.StringToHash("Hit");
        private readonly int _blockId = Animator.StringToHash("Block");
        private readonly int _deadId = Animator.StringToHash("Dead");
        private readonly int _locomotionId = Animator.StringToHash("Locomotion");
        private readonly int _hitStateId = Animator.StringToHash("Hit");
        private readonly int _attackStateId = Animator.StringToHash("Attack");
        private readonly int _leapId = Animator.StringToHash("Leap");
        private readonly int _crouchId = Animator.StringToHash("Crouch");

        private EnemyView _body;
        private IDisposable _telegraphSubscription;
        private IDisposable _damagedSubscription;
        private IDisposable _diedSubscription;
        private IDisposable _leapSubscription;
        private IDisposable _hiddenSubscription;
        private IDisposable _antlionPhaseSubscription;
        private IDisposable _shineSubscription;
        private IDisposable _vultureSubscription;
        private IDisposable _cobraPhaseSubscription;
        private IDisposable _cobraSpatSubscription;
        private IDisposable _mendStartedSubscription;
        private IDisposable _mendEndedSubscription;
        private IDisposable _aimDroppedSubscription;
        private IDisposable _strikeMissedSubscription;
        private bool? _hasSideways;
        private bool? _hasBacking;
        private bool? _hasStrikeMissed;
        private bool? _hasAntlionPhase;
        private bool? _hasShinePhase;
        private bool? _hasVulturePhase;
        private bool? _hasCobraPhase;
        private bool? _hasMending;
        private bool? _hasChanneling;
        private bool _hasAimDropped;
        private bool _aimDroppedChecked;
        private float? _previousYaw;
        private float _shownSpeed;
        private float _bodySpeed;

        /// <summary>Seconds of the wind-up still to pass before the rate returns to 1; none at or below zero.</summary>
        private float _windupLeft;
        private IDisposable _hopSubscription;
        private readonly int _slamId = Animator.StringToHash("Base Layer.Attack.Slam");
        private EnemyTelegraph _slam;
        private float _slamRemaining;
        private bool _dead;
        private bool _rooted;
        private bool _stunned;

        public void SetCrowdControl(bool stunned, bool rooted, float slowFraction)
        {
            _rooted = rooted;
            _stunned = stunned;
            if (_animator != null)
            {
                _animator.speed = _dead ? 1f : stunned ? 0.1f : 1f - Mathf.Clamp(slowFraction, 0f, 0.9f);
            }
        }
        private bool _injected;

        /// <summary>The controller has a <c>Move</c> int; meaningful once <see cref="_moveChecked"/>.</summary>
        private bool _hasMove;

        private bool _moveChecked;
        private bool _hasBlock;
        private bool _blockChecked;
        private bool _hasLeap;
        private bool _leapChecked;
        private bool _hasCrouch;
        private bool _crouchChecked;

        /// <summary>Core hid this body (JG-22c): a hidden-capable controller crouches while it stands.</summary>
        private bool _lurking;

        /// <summary>
        /// This life has aimed a leap and its crouch's wind-up is next (JG-21e rule 2). Set by the
        /// body's own <see cref="EnemyLeapAimed"/>, which core publishes just ahead of move 1, so a
        /// leaper is known by what it does rather than by a look flag.
        /// </summary>
        private bool _leapArmed;

        /// <summary>The flinch layer's index: -2 not yet asked, -1 absent.</summary>
        private int _flinchLayer = -2;
        private int _strikeLayer = -2;

        /// <param name="hub">The run's event hub. Subscribed for this component's life.</param>
        /// <exception cref="ArgumentNullException"><paramref name="hub"/> is null.</exception>
        /// <remarks>
        /// Subscribed here rather than in <c>OnEnable</c>, for <see cref="EnemyHitFeedback"/>'s reason:
        /// the pool instantiates the body through the container, so <c>OnEnable</c> runs before
        /// anything is injected.
        /// </remarks>
        [Inject]
        public void Construct(DomainEventHub hub)
        {
            if (hub is null)
            {
                throw new ArgumentNullException(nameof(hub));
            }

            _injected = true;

            _telegraphSubscription = hub.Subscribe<EnemyTelegraph>(OnTelegraph);
            _damagedSubscription = hub.Subscribe<EnemyDamaged>(OnDamaged);
            _diedSubscription = hub.Subscribe<EnemyDied>(OnDied);
            _leapSubscription = hub.Subscribe<EnemyLeapAimed>(OnLeapAimed);
            _hiddenSubscription = hub.Subscribe<EnemyHiddenChanged>(OnHiddenChanged);
            _antlionPhaseSubscription = hub.Subscribe<AntlionPhaseChanged>(OnAntlionPhaseChanged);
            _shineSubscription = hub.Subscribe<EnemyShineChanged>(OnShineChanged);
            _vultureSubscription = hub.Subscribe<VulturePhaseChanged>(OnVulturePhaseChanged);
            _cobraPhaseSubscription = hub.Subscribe<CobraPhaseChanged>(OnCobraPhaseChanged);
            _cobraSpatSubscription = hub.Subscribe<CobraSpat>(OnCobraSpat);
            _mendStartedSubscription = hub.Subscribe<PriestMendStarted>(OnMendStarted);
            _mendEndedSubscription = hub.Subscribe<PriestMendEnded>(OnMendEnded);
            _aimDroppedSubscription = hub.Subscribe<EnemyAimDropped>(OnAimDropped);
            _strikeMissedSubscription = hub.Subscribe<EnemyStrikeMissed>(OnStrikeMissed);
            if (_hops)
                _hopSubscription = hub.Subscribe<CroakerHopProgress>(OnHopProgress);
        }

        /// <summary>
        /// Moves the legs toward the body's speed by <paramref name="dt"/> seconds, and weighs the
        /// flinch layer by its state (JG-09; <see cref="FlinchLayer"/> says why).
        /// </summary>
        /// <remarks>
        /// Public for <see cref="PlayerAnimatorView.Step"/>'s reason: <c>Time.deltaTime</c> is not
        /// something an EditMode fixture can advance. A zero, negative or non-finite step does
        /// nothing.
        /// </remarks>
        public void Step(float dt)
        {
            if (_animator == null || !(dt > 0f) || float.IsInfinity(dt))
            {
                return;
            }

            if (_body == null)
            {
                _body = GetComponentInParent<EnemyView>();
            }

            if (_sidewinds && _animator.isActiveAndEnabled &&
                (_hasSideways ??= HasParameter(_sidewaysId, AnimatorControllerParameterType.Bool)))
            {
                Vector3 velocity = _body != null && !_dead && !_stunned ? _body.Velocity : Vector3.zero;
                velocity.y = 0f;
                Vector3 facing = _body != null ? _body.transform.forward : Vector3.forward;
                facing.y = 0f;
                bool sideways = velocity.sqrMagnitude > 0.5f * 0.5f &&
                    Vector3.Dot(velocity.normalized, facing.normalized) < 0.5f; // Cosine of 60 degrees.
                _animator.SetBool(_sidewaysId, sideways);
            }

            if (_backsAway && _animator.isActiveAndEnabled &&
                (_hasBacking ??= HasParameter(_backingId, AnimatorControllerParameterType.Bool)))
            {
                Vector3 velocity = _body != null && !_dead && !_stunned ? _body.Velocity : Vector3.zero;
                velocity.y = 0f;
                bool backing = _body != null && velocity.sqrMagnitude > 0.1f * 0.1f &&
                    Vector3.Dot(velocity, _body.transform.forward) < 0f;
                _animator.SetBool(_backingId, backing);
            }

            if (_turnsInPlace && _body != null)
            {
                float yaw = _body.transform.eulerAngles.y;
                Vector3 velocity = _body.Velocity;
                velocity.y = 0f;
                bool turning = !_dead && !_stunned && _previousYaw.HasValue &&
                    Mathf.Abs(Mathf.DeltaAngle(_previousYaw.Value, yaw)) > 10f * dt &&
                    (_hasVulturePhase == true || velocity.sqrMagnitude < 0.1f * 0.1f);
                _animator.SetBool(_turningId, turning);
                _previousYaw = yaw;
            }

            if (!_stunned && _slam.Id == 0)
            {
                Vector3 velocity = _dead || _body == null ? Vector3.zero : _body.Velocity;
                velocity.y = 0f;

                float speed = velocity.magnitude;
                if (_rooted && !_dead)
                {
                    speed = Mathf.Max(_bodySpeed, _strideSpeed);
                }
                bool takeoff = _hops && speed > 0f && !(_bodySpeed > 0f);

                _bodySpeed = speed;

                if (takeoff)
                {
                    // A hop leaves at full speed and from the clip's first frame, never mid-leap from
                    // wherever the last one stopped.
                    _shownSpeed = speed;

                    if (_animator.HasState(0, _locomotionId))
                    {
                        _animator.Play(_locomotionId, 0, 0f);
                    }
                }

                _shownSpeed = Mathf.MoveTowards(_shownSpeed, speed, SpeedFollowRate * dt);

                _animator.SetFloat(_speedId, _shownSpeed);
                bool running = _runBaseSpeed > 0f && speed > _runBaseSpeed * 1.2f;
                if (_runBaseSpeed > 0f)
                { _animator.SetBool("Run", running); }
                float stride = running && _runStrideSpeed > 0f ? _runStrideSpeed : _strideSpeed;
                _animator.SetFloat(_walkRateId, _hops ? 1f : Mathf.Clamp(_shownSpeed / stride, MinWalkRate, MaxWalkRate));
                if (HasCrouch())
                {
                    _animator.SetBool(_crouchId, _lurking && !_dead && speed < 0.05f);
                }
            }

            if (_flinchLayer == -2)
            {
                _flinchLayer = _animator.GetLayerIndex(FlinchLayer.Name);
            }

            FlinchLayer.Drive(_animator, _flinchLayer, _hitStateId);

            if (_strikeLayer == -2)
            {
                _strikeLayer = _animator.GetLayerIndex("Strike");
            }

            FlinchLayer.Drive(_animator, _strikeLayer, _attackStateId);

            if (_windupLeft > 0f && !_stunned)
            {
                _windupLeft -= dt;

                if (!(_windupLeft > 0f))
                {
                    _animator.SetFloat(_attackRateId, 1f);
                }
            }
        }

        /// <summary>
        /// Forgets everything a life did to the animation: the fall, the speed, a strike or a flinch
        /// still queued, and the state the Animator was in (M7-05h rule 5).
        /// </summary>
        /// <remarks>
        /// Called by <c>EnemyView.OnDespawn</c> while the body is still active, which is when
        /// <see cref="Animator.Rebind"/> can return it to its entry state; the pool deactivates it on the
        /// next line.
        /// </remarks>
        public void Forget()
        {
            _slam = default;
            _dead = false;
            SetCrowdControl(false, false, 0f);
            _previousYaw = null;
            _shownSpeed = 0f;
            _bodySpeed = 0f;
            _windupLeft = 0f;
            _leapArmed = false;
            _lurking = false;

            if (_animator == null)
            {
                return;
            }

            if (_animator.isActiveAndEnabled && _animator.runtimeAnimatorController != null)
            {
                _animator.Rebind();
            }

            _animator.SetFloat(_speedId, 0f);
            if (_runBaseSpeed > 0f)
            { _animator.SetBool("Run", false); }
            _animator.SetBool(_deadId, false);
            if (_hasSideways == true)
            {
                _animator.SetBool(_sidewaysId, false);
            }
            if (_hasBacking == true)
            {
                _animator.SetBool(_backingId, false);
            }
            ResetStrikeMissed();
            if (_turnsInPlace)
            {
                _animator.SetBool(_turningId, false);
            }
            if (_hasAntlionPhase == true)
            {
                _animator.SetInteger(_antlionPhaseId, (int)AntlionPhase.Dig);
            }

            if (_hasShinePhase == true)
            {
                _animator.SetInteger(_shinePhaseId, 0);
            }

            if (_hasVulturePhase == true)
            {
                _animator.SetInteger(_vulturePhaseId, (int)VulturePhase.Climb);
            }

            if (_hasCobraPhase == true)
            {
                _animator.SetInteger(_cobraPhaseId, (int)CobraPhase.Hold);
            }

            if (_hasChanneling == true)
            {
                SetChanneling(false);
            }

            if (_hasMending == true)
            {
                _animator.SetBool(_mendingId, false);
            }

            if (_hasAimDropped)
            {
                _animator.ResetTrigger(_aimDroppedId);
            }
            _animator.ResetTrigger(_attackId);
            _animator.ResetTrigger(_hitId);
            if (_hasBlock)
            {
                _animator.ResetTrigger(_blockId);
            }
            if (_hasLeap)
            {
                _animator.ResetTrigger(_leapId);
            }
            if (_hasCrouch)
            {
                _animator.SetBool(_crouchId, false);
            }
        }

        private void Awake()
        {
            _body = GetComponentInParent<EnemyView>();
        }

        /// <exception cref="InvalidOperationException">A part of the body is missing.</exception>
        private void Start()
        {
            if (_animator == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(EnemyAnimatorView)} on '{name}' has no {nameof(Animator)} assigned, so " +
                    "this body would slide at the player in its rest pose. Drag the model's Animator " +
                    "onto this component.");
            }

            if (_body == null)
            {
                _body = GetComponentInParent<EnemyView>();
            }

            if (_body == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(EnemyAnimatorView)} on '{name}' has no {nameof(EnemyView)} above it, so its " +
                    "legs have no velocity to read and no id to answer to. It belongs on the model " +
                    "inside an enemy body prefab.");
            }

            if (!_injected)
            {
                throw new InvalidOperationException(
                    $"{nameof(EnemyAnimatorView)} on '{name}' was never injected, so no strike, hit " +
                    "or death will ever reach it. Enemy bodies must be created through EnemyViews.");
            }
        }

        private void OnDestroy()
        {
            _hopSubscription?.Dispose();
            _telegraphSubscription?.Dispose();
            _damagedSubscription?.Dispose();
            _diedSubscription?.Dispose();
            _leapSubscription?.Dispose();
            _hiddenSubscription?.Dispose();
            _antlionPhaseSubscription?.Dispose();
            _shineSubscription?.Dispose();
            _vultureSubscription?.Dispose();
            _cobraPhaseSubscription?.Dispose();
            _cobraSpatSubscription?.Dispose();
            _mendStartedSubscription?.Dispose();
            _mendEndedSubscription?.Dispose();
            _aimDroppedSubscription?.Dispose();
            _strikeMissedSubscription?.Dispose();
            _hiddenSubscription = null;
            _telegraphSubscription = null;
            _damagedSubscription = null;
            _diedSubscription = null;
            _leapSubscription = null;
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }

        private bool IsMine(int id)
        {
            if (_body == null)
            {
                _body = GetComponentInParent<EnemyView>();
            }

            return _body != null && _body.IsBound && id == _body.Id;
        }

        private void OnTelegraph(EnemyTelegraph evt)
        {
            // A wind-up of zero is a legal untelegraphed hit and there is nothing to draw — the same
            // guard EnemyHitFeedback makes, and what keeps the rate from dividing by nothing.
            if (_animator == null || _dead || !IsMine(evt.Id) || !(evt.Duration > 0f))
            {
                return;
            }

            // JG-21e rule 2: a leaper's crouch plays the rig's Leap once — crouch, flight and
            // landing in one clip — instead of the strike. Any other move, or a body whose
            // controller has no Leap, takes the ordinary wind-up below.
            if (_leapArmed && evt.Move == 1)
            {
                _leapArmed = false;

                if (HasLeap())
                {
                    _animator.SetTrigger(_leapId);

                    return;
                }
            }

            if (HasMove())
            {
                _animator.SetInteger(_moveId, evt.Move);
            }

            if (_hops && evt.GatherSeconds > 0f)
            {
                _slam = evt;
                _slamRemaining = evt.Duration;
                _bodySpeed = _shownSpeed = 0f;
                _animator.SetFloat(_speedId, 0f);
                _animator.ResetTrigger(_attackId);
                return;
            }

            if (_hasAimDropped)
            {
                _animator.ResetTrigger(_aimDroppedId);
            }

            ResetStrikeMissed();
            _animator.SetFloat(_attackRateId, Mathf.Max(_strikeSeconds - _windupFromSeconds, 0.01f) / evt.Duration);
            _animator.SetTrigger(_attackId);

            if (_releaseAtClipSpeed)
            {
                _windupLeft = evt.Duration;
            }
        }

        private void OnHopProgress(CroakerHopProgress evt)
        {
            if (evt.Id == _slam.Id)
                _slamRemaining = evt.Remaining;
        }

        private void LateUpdate()
        {
            if (_slam.Id == 0)
                return;

            // Sample only the base layer after Unity's automatic advance. Leave the
            // flinch layer and playback speed alone. Slam has 45 frames at 30 fps.
            // Ease into its preparatory crouch and back to frame zero for launch.
            float frame = _slamRemaining > _slam.TravelSeconds
                ? 9f * Mathf.Sin(Mathf.PI * (_slam.Duration - _slamRemaining) / _slam.GatherSeconds)
                : 27f * (1f - _slamRemaining / _slam.TravelSeconds);
            _animator.Play(_slamId, 0, frame / 45f);
            _animator.Update(0f);
            if (_slamRemaining == 0f)
                _slam = default;
        }

        /// <summary>Whether the controller has a <c>Move</c> int, asked of the Animator once.</summary>
        /// <remarks>
        /// On the first wind-up rather than in <see cref="Construct"/>: a pooled body is injected while
        /// it may still be inactive, and an inactive Animator reports no parameters at all.
        /// </remarks>
        private bool HasMove()
        {
            if (_moveChecked)
            {
                return _hasMove;
            }

            _moveChecked = true;

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == _moveId && parameter.type == AnimatorControllerParameterType.Int)
                {
                    _hasMove = true;
                }
            }

            return _hasMove;
        }

        /// <summary>Optional shield jolt, probed on the first blocked hit while the body is active.</summary>
        private bool HasBlock()
        {
            if (_blockChecked)
            {
                return _hasBlock;
            }

            _blockChecked = true;

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == _blockId && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    _hasBlock = true;
                }
            }

            return _hasBlock;
        }

        /// <summary>Optional leap trigger, probed on the first leap while the body is active.</summary>
        private bool HasLeap()
        {
            if (_leapChecked)
            {
                return _hasLeap;
            }

            _leapChecked = true;

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == _leapId && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    _hasLeap = true;
                }
            }

            return _hasLeap;
        }

        /// <summary>
        /// Arms the crouch's clip, and hands the body its cosmetic arc (JG-21e rules 2–3): the arc
        /// lifts this model, which is the body's child, never its controller.
        /// </summary>
        private void OnLeapAimed(EnemyLeapAimed evt)
        {
            if (_dead || !IsMine(evt.Id))
            {
                return;
            }

            _leapArmed = true;

            _body.Hop(transform, evt.CrouchSeconds, evt.AirSeconds);
        }

        private bool HasCrouch()
        {
            if (_crouchChecked)
            {
                return _hasCrouch;
            }

            _crouchChecked = true;

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == _crouchId && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    _hasCrouch = true;
                }
            }

            return _hasCrouch;
        }

        private void OnHiddenChanged(EnemyHiddenChanged evt)
        {
            if (IsMine(evt.Id))
            {
                _lurking = evt.Hidden && !_dead;
            }
        }

        private void OnAntlionPhaseChanged(AntlionPhaseChanged evt)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(evt.Id))
            {
                return;
            }

            if (_hasAntlionPhase ??= HasParameter(_antlionPhaseId, AnimatorControllerParameterType.Int))
            {
                _animator.SetInteger(_antlionPhaseId, (int)evt.Phase);
            }
        }

        private void OnShineChanged(EnemyShineChanged evt)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(evt.Id))
            {
                return;
            }

            if (_hasShinePhase ??= HasParameter(_shinePhaseId, AnimatorControllerParameterType.Int))
            {
                _animator.SetInteger(_shinePhaseId, (int)evt.Phase);
            }
        }

        private void OnVulturePhaseChanged(VulturePhaseChanged evt)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(evt.Id))
            {
                return;
            }

            if (_hasVulturePhase ??= HasParameter(_vulturePhaseId, AnimatorControllerParameterType.Int))
            {
                _animator.SetInteger(_vulturePhaseId, (int)evt.Phase);
                if (evt.Phase != VulturePhase.Grounded)
                {
                    _animator.ResetTrigger(_hitId);
                }
            }
        }

        private void OnCobraPhaseChanged(CobraPhaseChanged evt)
        {
            // The release event starts Spit. Recover may be published in the same tick.
            if (evt.Phase != CobraPhase.Recover)
            {
                SetCobraPhase(evt.Id, evt.Phase);
            }
        }

        private void OnCobraSpat(CobraSpat evt) => SetCobraPhase(evt.Id, CobraPhase.Recover);

        private void SetCobraPhase(int id, CobraPhase phase)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(id))
            {
                return;
            }

            if (_hasCobraPhase ??= HasParameter(_cobraPhaseId, AnimatorControllerParameterType.Int))
            {
                _animator.SetInteger(_cobraPhaseId, (int)phase);
            }
        }

        public void SetChanneling(bool channeling)
        {
            if (_animator != null && _animator.isActiveAndEnabled && (!_dead || !channeling) &&
                (_hasChanneling ??= HasParameter(_channelingId, AnimatorControllerParameterType.Bool)))
            {
                _animator.SetBool(_channelingId, channeling);
            }
        }

        private void OnMendStarted(PriestMendStarted evt) => SetMending(evt.Id, true);

        private void OnMendEnded(PriestMendEnded evt) => SetMending(evt.Id, false);

        private void SetMending(int id, bool mending)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || (_dead && mending) || !IsMine(id))
            {
                return;
            }

            if (_hasMending ??= HasParameter(_mendingId, AnimatorControllerParameterType.Bool))
            {
                _animator.SetBool(_mendingId, mending);
            }
        }

        private void OnAimDropped(EnemyAimDropped evt)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(evt.Id))
            {
                return;
            }

            if (!_aimDroppedChecked)
            {
                _aimDroppedChecked = true;
                foreach (AnimatorControllerParameter parameter in _animator.parameters)
                {
                    if (parameter.nameHash == _aimDroppedId && parameter.type == AnimatorControllerParameterType.Trigger)
                    {
                        _hasAimDropped = true;
                        break;
                    }
                }
            }

            if (_hasAimDropped)
            {
                _animator.ResetTrigger(_attackId);
                _animator.SetTrigger(_aimDroppedId);
            }
        }

        private void OnStrikeMissed(EnemyStrikeMissed evt)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _dead || !IsMine(evt.Id))
            {
                return;
            }

            if (_hasStrikeMissed ??= HasParameter(_strikeMissedId, AnimatorControllerParameterType.Trigger))
            {
                _animator.SetTrigger(_strikeMissedId);
            }
        }

        private bool HasParameter(int id, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                if (parameter.nameHash == id && parameter.type == type)
                {
                    return true;
                }
            }

            return false;
        }

        private void ResetStrikeMissed()
        {
            if (_hasStrikeMissed == true)
            {
                _animator.ResetTrigger(_strikeMissedId);
            }
        }

        private void OnDamaged(EnemyDamaged evt)
        {
            // A killing blow does not flinch: the death is the answer to it, in the same call.
            if (_animator == null || _dead || evt.Killed || !IsMine(evt.Id))
            {
                return;
            }

            if (evt.Blocked)
            {
                if (HasBlock())
                {
                    _animator.SetTrigger(_blockId);
                }

                return;
            }

            if (_hasVulturePhase != true || _animator.GetInteger(_vulturePhaseId) == (int)VulturePhase.Grounded)
            {
                _animator.SetTrigger(_hitId);
            }
        }

        private void OnDied(EnemyDied evt)
        {
            if (_animator == null || _dead || !IsMine(evt.Id))
            {
                return;
            }

            _slam = default;
            _dead = true;
            if (_hasCobraPhase == true)
            {
                _animator.SetInteger(_cobraPhaseId, (int)CobraPhase.Hold);
            }
            ResetStrikeMissed();
            _leapArmed = false;
            SetCrowdControl(false, false, 0f);

            // Nothing queued may outlive the life it was for: a strike cancelled by the death, and a
            // flinch from the blow before it.
            _animator.ResetTrigger(_attackId);
            _animator.ResetTrigger(_hitId);
            if (_hasBlock)
            {
                _animator.ResetTrigger(_blockId);
            }
            if (_hasLeap)
            {
                _animator.ResetTrigger(_leapId);
            }
            _animator.SetBool(_deadId, true);
        }
    }
}
