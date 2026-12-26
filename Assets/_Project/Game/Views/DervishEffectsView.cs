using System;
using System.Collections.Generic;
using Soulvail.Core.Combat;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Game.Adapters;
using UnityEngine;
using Kind = Soulvail.Game.Views.WindBursts.Kind;

namespace Soulvail.Game.Views
{
    /// <summary>One run-local wind batch. Live cues follow combat time, death follows the held take.</summary>
    public sealed class DervishEffectsView : MonoBehaviour
    {
        [SerializeField] private MeshFilter _filter;
        [SerializeField] private Material _pearl;
        private readonly List<IDisposable> _subscriptions = new();
        private readonly BladeCutViews _cuts = new();
        private readonly WindBursts _bursts = new();
        private readonly WindBarrierView _barrier = new();
        private WindContacts _contacts;
        private WindMesh _wind;
        private Mesh _mesh;
        private SkinnedMeshRenderer _outline;
        private SkinnedMeshRenderer _skin;
        private IRunSession _session;
        private DervishAnimatorView _pose;
        private Transform _player;
        private Transform _head;
        private FanWind _left;
        private FanWind _right;
        private Transform _camera;
        private FinaleRing[] _rings;
        private float _takeoff;
        private Vector3 _launch;
        private float _landing;
        private Vector3 _landed;
        private float _flow;
        private float _strength;
        private float _pulse;
        private float _last;
        private float _meeting;
        private BladeCastStarted _charging;
        private float _chargeAt;
        private bool _dead;
        private bool _wisps;
        private bool _dust;
        private float Now => _session.State.Time;
        private Vector3 Feet => _player.position + Vector3.up * GroundLift.Height;

        public void Construct(IRunSession session, DomainEventHub hub, PlayerView player, EnemyViews enemies,
            Camera camera, LayerMask cover, int capacity)
        {
            _session = session;
            _player = player.transform;
            _pose = player.GetComponentInChildren<DervishAnimatorView>();
            _camera = camera.transform;
            _contacts = new WindContacts(capacity, enemies, _bursts, cover);
            _rings = new FinaleRing[capacity];
            _wind = new WindMesh(-_camera.forward);
            _mesh = new Mesh { name = "Dervish Wind" };
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;
            foreach (Transform bone in _pose.GetComponentsInChildren<Transform>())
            {
                if (bone.name == "WarFan.l")
                    _left = new FanWind(bone);
                if (bone.name == "WarFan.r")
                    _right = new FanWind(bone);
                if (bone.name == "head")
                    _head = bone;
            }
            _skin = _pose.GetComponentInChildren<SkinnedMeshRenderer>();
            _outline = new GameObject("Glide Pearl").AddComponent<SkinnedMeshRenderer>();
            _outline.transform.SetParent(_skin.transform, false);
            SyncOutline();
            _outline.sharedMaterial = _pearl;
            _outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ResetEffects();

            _subscriptions.Add(hub.Subscribe<CrescentReleased>(_contacts.Release));
            _subscriptions.Add(hub.Subscribe<CrescentHit>(e => _contacts.Hit(e, Now, -_camera.forward)));
            _subscriptions.Add(hub.Subscribe<CrescentEnded>(e => _contacts.End(e, Now)));
            _subscriptions.Add(hub.Subscribe<CrosswindStarted>(e => _meeting = Now + e.Duration * 0.53f));
            _subscriptions.Add(hub.Subscribe<CrosswindEnded>(e =>
            {
                _meeting = float.NegativeInfinity;
                _contacts.Crosswind(e);
            }));
            _subscriptions.Add(hub.Subscribe<BladeCastStarted>(e =>
            {
                _charging = e;
                _chargeAt = Now;
                if (e.Gesture == BladeGesture.Fan)
                    _meeting = Now + e.Duration * 0.59f;
            }));
            _subscriptions.Add(hub.Subscribe<BladeCastEnded>(_ =>
            {
                _charging = default;
                _meeting = float.NegativeInfinity;
            }));
            _subscriptions.Add(hub.Subscribe<BladeCut>(e =>
            {
                // A fresh white flash every 75 ms would hide the victim for the entire flurry.
                if (e.Index > 0 && !e.Finisher && !e.Damage.Killed && enemies.TryGet(e.EnemyId, out var view))
                    view.Feedback?.EndFlash();
                _cuts.Emit(e, Now);
            }));
            _subscriptions.Add(hub.Subscribe<OrbitHit>(e =>
                _bursts.Emit(Kind.Slash, e.Position.ToUnity() + Vector3.up * CrescentWaveViews.Height, Now)));
            _subscriptions.Add(hub.Subscribe<FlowGained>(e =>
            {
                _flow = Now;
                _strength = 0.4f + 0.6f * e.Points / _session.State.FlowThreshold;
            }));
            _subscriptions.Add(hub.Subscribe<TranceStarted>(_ => _pulse = Now));
            _subscriptions.Add(hub.Subscribe<TranceEnded>(_ => _last = Now));
            _subscriptions.Add(hub.Subscribe<GrandFinaleStarted>(e => _rings[e.Ring.ReleaseId % capacity] = e.Ring));
            _subscriptions.Add(hub.Subscribe<GrandFinaleEnded>(e =>
            {
                var ring = _rings[e.ReleaseId % capacity];
                _bursts.Emit(Kind.Finale, ring.Origin.ToUnity() + Vector3.up * 0.45f, Now, ring.Range);
            }));
            _subscriptions.Add(hub.Subscribe<GrandFinaleHit>(e =>
                _bursts.Emit(Kind.Slash, e.Position.ToUnity() + Vector3.up * CrescentWaveViews.Height, Now)));
            _subscriptions.Add(hub.Subscribe<WindGlideStarted>(_ =>
            {
                _takeoff = Now;
                _launch = Feet;
                _bursts.Emit(Kind.Dust, _launch, Now);
            }));
            _subscriptions.Add(hub.Subscribe<WindGlideLanded>(_ =>
            {
                _landing = Now;
                _landed = Feet;
                _bursts.Emit(Kind.Dust, _landed, Now);
            }));
            _subscriptions.Add(hub.Subscribe<ArenaHeroBound>(e =>
            {
                if (e.WindSeconds > 0)
                    _barrier.Grant(Now, e.WindSeconds, e.WindAge);
            }));
            _subscriptions.Add(hub.Subscribe<WindBarrierGranted>(e => _barrier.Grant(Now, e.Seconds)));
            _subscriptions.Add(hub.Subscribe<WindBarrierHit>(e =>
            {
                _barrier.Hit(Now, e);
                if (e.Broke)
                    _bursts.Emit(Kind.Break, Feet + Vector3.up * 0.91f, Now, 1.4f);
            }));
            _subscriptions.Add(hub.Subscribe<WindBarrierExpired>(_ => _barrier.Clear()));
            _subscriptions.Add(hub.Subscribe<ArenaWorldRetired>(_ =>
            {
                _meeting = float.NegativeInfinity;
                _charging = default;
                _cuts.Clear();
                _bursts.Clear();
                _contacts.Clear();
                _mesh.Clear();
            }));
            _subscriptions.Add(hub.Subscribe<StageCleared>(_ => ResetEffects()));
            _subscriptions.Add(hub.Subscribe<StageTransitionStarted>(_ => ResetEffects()));
            _subscriptions.Add(hub.Subscribe<StageArrived>(_ => ResetEffects()));
            _subscriptions.Add(hub.Subscribe<PlayerDied>(_ =>
            {
                ResetEffects();
                _dead = true;
            }));
            _subscriptions.Add(hub.Subscribe<RunEnded>(_ =>
            {
                if (!_dead)
                    ResetEffects();
            }));
        }

        internal void SyncLook()
        {
            if (_outline != null && _skin != null)
                SyncOutline();
            _left?.SyncMesh();
            _right?.SyncMesh();
        }

        private void SyncOutline()
        {
            // A compatible look replaces the mesh on the same bones. Keep the Pearl material.
            Mesh mesh = _skin.sharedMesh;
            if (_outline.sharedMesh == mesh)
                return;
            _outline.sharedMesh = mesh;
            _outline.bones = _skin.bones;
            _outline.rootBone = _skin.rootBone;
            _outline.localBounds = _skin.localBounds;
        }

        private void OnDisable()
        {
            // The Pearl lives on the player, outside the wind object's active hierarchy.
            if (_outline != null)
                _outline.enabled = false;
        }

        private void OnEnable()
        {
            if (_outline == null || _skin == null)
                return;
            SyncOutline();
            _outline.enabled = !_dead && _session.IsRunning && _session.State.HasGlideProtection;
        }

        private void ResetEffects()
        {
            _dead = _wisps = _dust = false;
            // Scene unload can destroy the player's skeleton before RunScope publishes RunEnded.
            if (_outline != null)
            {
                _outline.enabled = false;
                if (_skin != null)
                    SyncOutline();
            }
            _takeoff = _landing = _pulse = _flow = _meeting = _last = float.NegativeInfinity;
            _charging = default;
            _cuts.Clear();
            _bursts.Clear();
            _barrier.Clear();
            _contacts.Clear();
            _left.Clear();
            _right.Clear();
            _mesh.Clear();
        }

        private void LateUpdate() => Draw();

        public void Draw()
        {
            // A composed Run can have a body and camera before simulation has started.
            if (!_dead && _session.State == null)
                return;

            // FollowCamera applies its pitch on enable, which can follow RunScope construction.
            _wind.Eye = -_camera.forward;
            if (_dead)
                Fall(_pose.DeathAge);
            else
                Combat(Now);
            if (_wind.Count != 0 || _mesh.vertexCount != 0)
                _wind.Upload(_mesh);
        }

        private void Fall(float age)
        {
            if (!_wisps && age >= 0.34f)
            {
                _wisps = true;
                _bursts.Emit(Kind.Wisp, _left.Tip, age);
                _bursts.Emit(Kind.Wisp, _right.Tip, age);
            }
            if (!_dust && age >= 1.42f)
            {
                _dust = true;
                Vector3 point = Vector3.Lerp(Feet, _head.position, 0.74f);
                point.y = Feet.y;
                _bursts.Emit(Kind.Dust, point, age);
            }
            _bursts.Draw(_wind, age);
        }

        private void Combat(float now)
        {
            var state = _session.State;
            foreach (ref readonly CrescentWave wave in state.InFlightCrescents)
                _contacts.Check(wave, now);
            foreach (ref readonly FinaleRing ring in state.InFlightFinales)
            {
                Vector3 centre = ring.Origin.ToUnity() + Vector3.up * 0.45f;
                for (int i = 0; i < 6; i++)
                {
                    float start = now * 4f + i * Mathf.PI / 3f;
                    _wind.Arc(centre, Vector3.right, Vector3.forward, ring.Radius, start, 1.24f, 0.087f, 1f, 14);
                    _wind.Arc(centre, Vector3.right, Vector3.forward, ring.Radius * 0.95f, start + 0.24f,
                        0.96f, 0.027f, 0.75f, 12);
                }
            }

            SyncOutline();
            _outline.enabled = state.HasGlideProtection;
            Ripple(_launch, (now - _takeoff) / 0.24f, 0.94f);
            Ripple(_landed, (now - _landing) / 0.27f, 0.53f);
            Ripple(Feet + Vector3.up * 0.84f, (now - _pulse) / 0.25f, 1f);
            if (state.IsGliding)
            {
                for (int j = 0; j < 3; j++)
                {
                    float a = now * 8f + j * 2.0944f;
                    _wind.Arc(Feet, Vector3.right, Vector3.forward, 0.49f, a, 1.8f, 0.021f, 0.54f, 10);
                    Vector3 drift = new Vector3(Mathf.Cos(a), 0.28f, Mathf.Sin(a));
                    _wind.Streak(Feet + drift * 0.55f, -_player.forward * 0.076f, 0.022f, 0.65f);
                    float rise = (now - _takeoff) / 0.21f;
                    if (rise < 1f)
                        _wind.Arc(_launch + drift * 0.62f + Vector3.up * rise, drift, Vector3.up,
                            0.38f, -1.3f, 2.8f, 0.024f, 1f - rise, 10);
                }
            }
            if (_charging.Count > 0)
                Charge(now);
            if (state.Orbit.Count > 0)
                DrawOrbit(state.Orbit);
            float glint = _strength * Mathf.Clamp01(1f - (now - _flow) / 0.16f);
            float meeting = Mathf.Clamp01(1f - Mathf.Abs(now - _meeting) / 0.115f);
            if (meeting > 0f)
                _wind.Star((_left.Wrist + _right.Wrist) * 0.5f, 0.21f, meeting);
            float trance = state.TranceRemaining > 0 ? 1f : Mathf.Clamp01(1f - (now - _last) / 0.14f);
            float light = Mathf.Max(Mathf.Max(glint, meeting), 0.84f * trance);
            _left.Draw(_wind, now, state.IsGliding, trance, light);
            _right.Draw(_wind, now, state.IsGliding, trance, light);
            _cuts.Draw(_wind, now);
            _barrier.Draw(_wind, Feet, _wind.Eye, now);
            _bursts.Draw(_wind, now);
        }

        private void Charge(float now)
        {
            float t = Mathf.Clamp01((now - _chargeAt) / _charging.Duration);
            if (_charging.Gesture == BladeGesture.Cuts)
            {
                Vector3 centre = _charging.Target.ToUnity() + Vector3.up * CrescentWaveViews.Height;
                for (int i = 0; i < 4; i++)
                {
                    float angle = Mathf.PI * 0.5f * i + t * 1.9f;
                    Vector3 ray = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    _wind.Streak(centre + ray * (1.55f - t), ray * 0.34f, 0.054f, t);
                }
                return;
            }
            bool summon = _charging.Gesture == BladeGesture.Summon;
            Vector3 line = _charging.Target.ToUnity() - Feet;
            line.y = 0f;
            line = line.sqrMagnitude > 0f ? line.normalized : _player.forward;
            Vector3 side = Vector3.Cross(Vector3.up, line);
            for (int i = 0; i < _charging.Count; i++)
            {
                float a = summon ? _charging.StepRadians * i - (1f - t) * 1.4f
                    : (i - _charging.Count / 2) * _charging.StepRadians;
                Vector3 radial = line * Mathf.Cos(a) + side * Mathf.Sin(a);
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                float radius = Mathf.Lerp(1.45f, summon ? _charging.Radius : 1.98f, t);
                Vector3 point = Feet + radial * radius + Vector3.up * (0.36f + 0.36f * t);
                _wind.Streak(point, (summon ? tangent : radial) * 0.23f, 0.045f, t);
                _wind.Star(point, 0.11f, t);
            }
        }

        // All five curved knives and their twin wakes reuse the single prewarmed wind batch.
        private void DrawOrbit(BladeOrbit orbit)
        {
            Vector3 centre = orbit.Centre.ToUnity() + Vector3.up * CrescentWaveViews.Height;
            float alpha = Mathf.Lerp(0.48f, 1f, Mathf.Clamp01(orbit.Remaining / 0.18f));
            for (int i = 0; i < orbit.Count; i++)
            {
                Vector3 radial = orbit.Radial(i).ToUnity();
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                float width = orbit.HalfWidth;
                for (int j = 0; j <= 10; j++)
                {
                    float t = j / 10f;
                    float a = (t - 0.5f) * 1.06f / orbit.Radius;
                    Vector3 rim = radial * Mathf.Cos(a) + tangent * Mathf.Sin(a);
                    float taper = Mathf.Sin(t * Mathf.PI);
                    Vector3 lip = centre + rim * (orbit.Radius + width * (0.2f + 0.8f * taper));
                    _wind.Edge(lip, -rim * (width * 2f * taper), alpha, j > 0);
                }
                _wind.Arc(centre, radial, tangent, orbit.Radius + width * 0.4f, -0.68f, 0.68f,
                    0.044f, alpha * 0.84f, 12);
                _wind.Arc(centre, radial, tangent, orbit.Radius - width * 0.34f, -0.48f, 0.58f,
                    0.022f, alpha * 0.73f, 10);
            }
        }

        private void Ripple(Vector3 centre, float phase, float strength)
        {
            if (phase >= 1f)
                return;
            for (int i = 0; i < 2; i++)
                _wind.Arc(centre, Vector3.right, Vector3.forward, 0.51f + phase * 0.88f, i * Mathf.PI + phase,
                    3.8f, 0.039f, strength * (1f - phase));
        }

        private void OnDestroy()
        {
            foreach (var subscription in _subscriptions)
                subscription.Dispose();
            Destroy(_mesh);
            if (_outline != null)
                Destroy(_outline.gameObject);
        }
    }
}
