using System;
using Soulvail.Core.Combat;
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
        public const string GlideLayer = "Wind Glide";
        public const string StrikeLayer = "Fan Strikes";
        public const string CastLayer = "Crosswind";
        public const string FlinchLayer = "Flinch";
        public const string DeathLayer = "Death";
        private const float FlinchSeconds = 15f / 60f;
        private const float DeathSeconds = 108f / 60f;
        private const float HoldSeconds = 0.25f;
        public float DeathAge => _deathAge;
        public bool PresentingDeath => _dead && _deathAge < DeathSeconds + HoldSeconds;
        private const float LandingSeconds = 9f / 60f;
        private const float CastRelease = 22f / 30f;
        // Frame 15 of each 60-frame take passes through the middle of the sweep.
        private const float ReleasePhase = 0.25f;

        // dervish_actions.py centres support on the same foot in every direction.
        // Match the 1.71072 m ground cycle baked in dervish_actions.py at the authored scale.
        private const float StrideSeconds = 0.6f;
        private const float StrideSpeed = 1.71072f / (0.87f * StrideSeconds);
        private const float RaiseSeconds = 0.18f;
        private const float LowerSeconds = 0.26f;

        [SerializeField] private Animator _animator;
        [SerializeField] private Sprite _shadowSprite;
        [SerializeField] private Material _shadowMaterial;

        private readonly int _moveX = Animator.StringToHash("MoveX");
        private readonly int _moveZ = Animator.StringToHash("MoveZ");
        private readonly int _moveSpeed = Animator.StringToHash("MoveSpeed");
        private readonly int _guard = Animator.StringToHash("Guard");
        private readonly int _glideX = Animator.StringToHash("GlideX");
        private readonly int _glideZ = Animator.StringToHash("GlideZ");
        private readonly int _glideTime = Animator.StringToHash("Wind Glide Time");
        private readonly int _castTime = Animator.StringToHash("Crosswind Time");
        private readonly int _flinchTime = Animator.StringToHash("Flinch Time");
        private readonly int _deathTime = Animator.StringToHash("Death Time");
        private readonly Take _right = new("Right Slash");
        private readonly Take _left = new("Left Slash");
        private readonly Take _twinA = new("Twin Slash A");
        private readonly Take _twinB = new("Twin Slash B");
        private readonly Take _opening = new("Trance Opening");
        private readonly Take _finale = new("Grand Finale");
        private PlayerView _player;
        private IRunSession _session;
        private IDisposable _target;
        private IDisposable _clear;
        private IDisposable _arrived;
        private IDisposable _retired;
        private IDisposable _death;
        private IDisposable _damage;
        private IDisposable _ended;
        private IDisposable _transition;
        private IDisposable _start;
        private IDisposable _release;
        private IDisposable _trance;
        private IDisposable _cast;
        private IDisposable _castEnd;
        private IDisposable _bladeCast;
        private IDisposable _bladeEnd;
        private BladeGesture? _gesture;
        private const float CutsRelease = 19f / 25f;
        private readonly int _cuts = Animator.StringToHash(CastLayer + ".Thousand Cuts");
        private readonly int _summon = Animator.StringToHash(CastLayer + ".Dancing Blades");
        private readonly int _cross = Animator.StringToHash(CastLayer + ".Crosswind");
        private IDisposable _ring;
        private SpriteRenderer _shadow;
        private int _glide;
        private int _crosswind;
        private int _flinch;
        private int _fall;
        private float _flinchAge = FlinchSeconds;
        private float _deathAge;
        private bool _dead;
        private float _glideWeight;
        private float _castDuration;
        private float _castEndedAt;
        private float _castRecovery;
        private float _castWeight;
        private bool _casting;
        private bool _cut;
        private float _turnStart;
        private float _turnSeconds;
        private int _upper;
        private int _strikes;
        private bool _hasTarget;
        private float _raise;
        private bool _firstTwin;
        private bool _fired;
        private Take _swing;
        private Take _released;
        private Take _playing;
        private float _startedAt;
        private float _heldUntil;
        private float _draw;
        private float _duration;
        private float _weight;

        // Separate motion clocks keep the outgoing hands in their last pose
        // while the incoming take blends in at the new weapon rate.
        private readonly struct Take
        {
            public readonly int State;
            public readonly int Time;
            public Take(string name)
            {
                State = Animator.StringToHash(StrikeLayer + "." + name);
                Time = Animator.StringToHash(name + " Time");
            }
        }

        [Inject]
        public void Construct(DomainEventHub hub, PlayerView player, IRunSession session)
        {
            _player = player;
            _session = session;
            _upper = _animator.GetLayerIndex(UpperBodyLayer);
            _strikes = _animator.GetLayerIndex(StrikeLayer);
            _glide = _animator.GetLayerIndex(GlideLayer);
            _crosswind = _animator.GetLayerIndex(CastLayer);
            _flinch = _animator.GetLayerIndex(FlinchLayer);
            _fall = _animator.GetLayerIndex(DeathLayer);
            // Only hips and their descendants rise. Keep the soft contact
            // shadow centred on the capsule, just clear of the arena floor.
            _shadow = new GameObject("Glide Shadow").AddComponent<SpriteRenderer>();
            _shadow.transform.SetParent(transform, false);
            _shadow.transform.localPosition = Vector3.up * (GroundLift.Height / transform.lossyScale.y);
            _shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _shadow.transform.localScale = Vector3.one * (1.8f / _shadowSprite.bounds.size.x);
            _shadow.sprite = _shadowSprite;
            _shadow.sharedMaterial = _shadowMaterial;
            _shadow.enabled = false;
            _target = hub.Subscribe<TargetChanged>(e => _hasTarget = e.Id >= 0);
            _clear = hub.Subscribe<StageCleared>(_ => ResetPose());
            _transition = hub.Subscribe<StageTransitionStarted>(_ => ResetPose());
            _retired = hub.Subscribe<ArenaWorldRetired>(_ =>
            {
                _hasTarget = _casting = _cut = false;
                _duration = _heldUntil = _weight = _castWeight = _turnSeconds = 0f;
                _swing = _playing = _released = default;
                _animator.SetLayerWeight(_strikes, 0f);
                _animator.SetLayerWeight(_crosswind, 0f);
            });
            _arrived = hub.Subscribe<StageArrived>(_ => ResetPose());
            _damage = hub.Subscribe<PlayerDamaged>(e =>
            {
                if (!_dead && !e.Blocked && !e.IsPulse && e.ToHp > 0f && e.HpFraction > 0f)
                    _flinchAge = 0f;
            });
            _death = hub.Subscribe<PlayerDied>(_ =>
            {
                _dead = true;
                _deathAge = 0f;
                _flinchAge = FlinchSeconds;
                _animator.SetLayerWeight(_flinch, 0f);
            });
            _ended = hub.Subscribe<RunEnded>(_ =>
            {
                if (!_dead)
                    ResetPose();
            });
            _start = hub.Subscribe<CrescentStarted>(StartSwing);
            _release = hub.Subscribe<CrescentReleased>(Release);
            _trance = hub.Subscribe<TranceStarted>(e =>
            {
                _firstTwin = true;
                if (e.ReplacementStroke.HasValue)
                    _swing = _opening;
            });
            _cast = hub.Subscribe<CrosswindStarted>(e => BeginCast(e.Duration, null));
            _castEnd = hub.Subscribe<CrosswindEnded>(e => EndCast(e.Released));
            _bladeCast = hub.Subscribe<BladeCastStarted>(e => BeginCast(e.Duration, e.Gesture));
            _bladeEnd = hub.Subscribe<BladeCastEnded>(e => EndCast(e.Released));
            _ring = hub.Subscribe<GrandFinaleStarted>(_ =>
            {
                // Core emits the ring immediately after the forward Twin.
                // Turn only in recovery, even when the draw was interrupted.
                _released = _swing = _finale;
                _turnStart = _session.State.Time;
                _turnSeconds = Mathf.Max(0f, _startedAt + _duration - _turnStart);
            });
        }

        private void OnDestroy()
        {
            _target?.Dispose();
            _clear?.Dispose();
            _retired?.Dispose();
            _arrived?.Dispose();
            _death?.Dispose();
            _damage?.Dispose();
            _ended?.Dispose();
            _transition?.Dispose();
            _start?.Dispose();
            _release?.Dispose();
            _trance?.Dispose();
            _cast?.Dispose();
            _castEnd?.Dispose();
            _bladeCast?.Dispose();
            _bladeEnd?.Dispose();
            _ring?.Dispose();
        }

        private void ResetPose()
        {
            _dead = false;
            _deathAge = 0f;
            _flinchAge = FlinchSeconds;
            transform.localRotation = Quaternion.identity;
            _animator.SetLayerWeight(_flinch, 0f);
            _animator.SetLayerWeight(_fall, 0f);
            ClearActions();
        }

        private void ClearActions()
        {
            _hasTarget = _firstTwin = false;
            _swing = _playing = _released = default;
            _duration = _heldUntil = _weight = 0f;
            _glideWeight = _castWeight = _turnSeconds = 0f;
            _casting = _cut = false;
            _shadow.enabled = false;
            if (_animator != null)
            {
                _animator.SetLayerWeight(_strikes, 0f);
                _animator.SetLayerWeight(_glide, 0f);
                _animator.SetLayerWeight(_crosswind, 0f);
            }
        }

        private void StartSwing(CrescentStarted e)
        {
            _fired = false;
            _startedAt = _session.State.Time;
            _draw = e.DrawSeconds;
            _duration = e.SwingSeconds;
            _swing = e.Stroke switch
            {
                CrescentStroke.Right => _right,
                CrescentStroke.Left => _left,
                CrescentStroke.TwinB => _twinB,
                _ => _firstTwin ? _opening : _twinA,
            };
        }

        private void Release(CrescentReleased e)
        {
            if (e.Wave.Source is not (CrescentSource.Basic or CrescentSource.Trance))
                return;

            // A late tick may also start the next draw. Keep the release pose
            // for this frame alone, without moving the next draw's deadline.
            _released = _swing;
            _fired = true;
            _firstTwin = false;
        }

        private void StepStrike(float dt)
        {
            if (_duration <= 0f)
                return;

            float now = Mathf.Max(_session.State.Time, _heldUntil);
            float age = now - _startedAt;
            bool release = _released.State != 0;
            Take take = release ? _released : _swing;
            _released = default;
            // A draw that lost its target has no wave. Ease out of the
            // preparation instead of playing a cut through empty space.
            bool cancelled = !_fired && now >= _startedAt + _draw;
            float phase = release ? ReleasePhase : age < _draw
                ? ReleasePhase * Mathf.InverseLerp(0f, _draw, age)
                : Mathf.Lerp(ReleasePhase, 1f, Mathf.InverseLerp(_draw, _duration, age));
            float blend = Mathf.Min(0.075f, _draw * 0.6f);
            if (take.State != _playing.State)
            {
                if (_weight == 0f || release || age + dt >= _draw)
                    _animator.Play(take.State, _strikes, 0f);
                else
                    _animator.CrossFadeInFixedTime(take.State, Mathf.Min(blend, _draw - age), _strikes, 0f);
                _playing = take;
            }
            if (release || !cancelled)
                _animator.SetFloat(take.Time, phase);
            bool active = !cancelled && age < _duration;
            _weight = release ? 1f : Mathf.MoveTowards(_weight, active ? 1f : 0f,
                dt / (active ? Mathf.Max(blend, dt) : LowerSeconds));
            _animator.SetLayerWeight(_strikes, Mathf.SmoothStep(0f, 1f, _weight));
            if (_weight == 0f)
                _duration = 0f;
        }

        private void StepGlide(Vector3 local, bool gliding, float dt)
        {
            if (!gliding && _glideWeight == 0f)
                return;

            float phase = gliding ? _session.State.GlideProgress : 1f;
            if (gliding)
            {
                Vector3 line = local.normalized;
                float damp = _glideWeight > 0f ? 0.045f : 0f;
                _animator.SetFloat(_glideX, line.x, damp, dt);
                _animator.SetFloat(_glideZ, line.z, damp, dt);
            }
            _glideWeight = gliding ? Mathf.Clamp01(phase / 0.1f)
                : Mathf.MoveTowards(_glideWeight, 0f, dt / 0.09f);
            _animator.SetFloat(_glideTime, phase);
            _animator.SetLayerWeight(_glide, Mathf.SmoothStep(0f, 1f, _glideWeight));
            _shadow.enabled = _glideWeight > 0f;
            _shadow.color = new Color(0.025f, 0.035f, 0.045f, 0.48f * _glideWeight);
        }

        private void BeginCast(float duration, BladeGesture? gesture)
        {
            _startedAt += duration;
            _heldUntil = _session.State.Time + duration;
            _castDuration = duration;
            _gesture = gesture;
            _casting = true;
            _cut = false;
            _castWeight = 0f;
            _animator.Play(gesture == BladeGesture.Cuts ? _cuts : gesture == BladeGesture.Summon ? _summon : _cross, _crosswind, 0f);
        }

        private void EndCast(bool released)
        {
            _casting = false;
            _cut = released;
            _castEndedAt = _session.State.Time;
            float untilStrike = _startedAt + _draw - _castEndedAt;
            _castRecovery = _duration > 0f && !_fired && untilStrike > 0f
                ? Mathf.Min(0.1f, untilStrike) : 0.1f;
        }

        private float CastPose(float t)
        {
            if (_gesture == BladeGesture.Cuts)
                return CutsRelease * t;
            // Summon gathers low then unfurls to the lifted, open wrists of Trance Opening.
            // Sample backwards on the masked cast clock, independent of the interrupted Twin.
            if (_gesture == BladeGesture.Summon)
                return Mathf.SmoothStep(0.54f, 0.13f, t);
            // Compress the X hold, leaving the full outward sweep for the Fan release.
            if (_gesture == BladeGesture.Fan)
                return t < 0.5f ? t * 0.91f : Mathf.Lerp(0.455f, CastRelease, (t - 0.5f) * 2f);
            return CastRelease * t;
        }

        private void StepCast(float dt)
        {
            if (!_casting && _castWeight == 0f && !_cut)
                return;

            if (_casting)
            {
                float remaining = _heldUntil - _session.State.Time;
                _animator.SetFloat(_castTime, CastPose(Mathf.Clamp01(1f - remaining / _castDuration)));
                _castWeight = Mathf.MoveTowards(_castWeight, 1f, dt / 0.09f);
            }
            else
            {
                float recovery = Mathf.Clamp01((_session.State.Time - _castEndedAt) / _castRecovery);
                if (_cut)
                    _animator.SetFloat(_castTime, _gesture == BladeGesture.Summon
                        ? Mathf.Lerp(0.13f, 0f, recovery) : Mathf.Lerp(_gesture == BladeGesture.Cuts ? CutsRelease : CastRelease, 1f, recovery));
                _castWeight = 1f - recovery;
            }
            // A lost target unwinds the preparation. Always yield to the
            // exact release frame of a resumed basic, even at maximum rate.
            if (_released.State != 0)
                _castWeight = 0f;
            if (!_casting && _castWeight == 0f)
                _cut = false;
            _animator.SetLayerWeight(_crosswind, Mathf.SmoothStep(0f, 1f, _castWeight));
        }

        private void Update() => Step(Time.deltaTime);

        // RunEnded follows PlayerDied on the same tick. The simulation clock
        // stops there, so finish the fall on the view clock and hold frame 108.
        private void StepDeath(float dt)
        {
            if (_deathAge >= DeathSeconds)
            {
                _deathAge = Mathf.Min(DeathSeconds + HoldSeconds, _deathAge + dt);
                return;
            }

            float previous = _deathAge;
            _deathAge = Mathf.Min(DeathSeconds, _deathAge + dt);
            _animator.SetFloat(_deathTime, _deathAge / DeathSeconds);
            if (previous < LandingSeconds)
            {
                // Blend from the last evaluated stroke and airborne legs.
                // No further strike, cast or glide phase advances underneath.
                _animator.SetLayerWeight(_fall, Mathf.SmoothStep(0f, 1f, _deathAge / LandingSeconds));
                if (_deathAge >= LandingSeconds)
                {
                    _animator.SetLayerWeight(_upper, 0f);
                    ClearActions();
                }
            }
        }

        public void Step(float dt)
        {
            if (!(dt > 0f) || _player == null)
                return;

            if (_dead)
            {
                StepDeath(dt);
                return;
            }
            if (_flinchAge < FlinchSeconds)
            {
                _flinchAge += dt;
                _animator.SetFloat(_flinchTime, Mathf.Clamp01(_flinchAge / FlinchSeconds));
                _animator.SetLayerWeight(_flinch, _flinchAge < FlinchSeconds ? 1f : 0f);
            }

            // Aim space belongs to PlayerView. The Finale pivot never feeds
            // back into steering, stride inputs or the next wave direction.
            Vector3 local = _player.transform.InverseTransformDirection(_player.Velocity);
            local.y = 0f;
            if (_turnSeconds > 0f)
            {
                float turn = (_session.State.Time - _turnStart) / _turnSeconds;
                transform.localRotation = Quaternion.AngleAxis(Mathf.SmoothStep(0f, 360f, turn), Vector3.up);
                if (turn >= 1f)
                    _turnSeconds = 0f;
            }
            bool gliding = _session?.State?.IsGliding == true;
            StepGlide(local, gliding, dt);
            _raise = Mathf.MoveTowards(_raise, _hasTarget ? 1f : 0f, dt / (_hasTarget ? RaiseSeconds : LowerSeconds));
            float guard = Mathf.SmoothStep(0f, 1f, _raise);

            // At half stick, shorten the step and slow its cadence. The centre
            // of the tree blends the two longer idle loops into the cycle.
            float pace = gliding ? 1f : local.magnitude / (StrideSpeed * transform.lossyScale.y);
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
            StepCast(dt);
            StepStrike(dt);
        }
    }
}
