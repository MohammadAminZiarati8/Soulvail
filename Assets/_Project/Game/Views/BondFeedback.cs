using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Presentation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>One stroke per simultaneous message. No filled ground discs or per-target bursts.</summary>
internal sealed class BondFeedback : IDisposable
{
    private readonly GameObject _pool;
    private readonly Stroke _form, _attack, _ride, _heal, _share, _guard, _hurt;
    private readonly Stroke[] _strokes;
    private readonly IDisposable[] _subscriptions;
    private readonly PlayerView _owner;
    private PetView _lead;
    private PetHealthBar _health;
    private bool _bond;
    private bool _mounted;
    private bool _dashing;

    internal BondFeedback(DomainEventHub hub, LineRenderer prefab, Transform parent, PlayerView owner)
    {
        _owner = owner;
        _pool = new GameObject("Bond feedback");
        _pool.transform.SetParent(parent, false);
        Stroke Make(string name) => new(Object.Instantiate(prefab, _pool.transform, false), name);
        _form = Make("Form");
        _attack = Make("Attack");
        _ride = Make("Ride");
        _heal = Make("Heal");
        _share = Make("Share");
        _guard = Make("Stand");
        _hurt = Make("Hurt");
        _strokes = new[] { _form, _attack, _ride, _heal, _share, _guard, _hurt };
        _subscriptions = new IDisposable[]
        {
            hub.Subscribe<PetBit>(e =>
            {
                if (_bond && Matches(e.PetId))
                    _attack.Show(_mounted ? Maul : Bite, 0.16f);
            }),
            hub.Subscribe<MaulHit>(e =>
            {
                if (Matches(e.PetId) && e.Applied > 0f)
                    _attack.Show(Maul, 0.14f);
            }),
            hub.Subscribe<ChallengeChanged>(e =>
            {
                if (Matches(e.PetId) && e.Active)
                    _attack.Show(Roar, 0.32f);
            }),
            hub.Subscribe<PetHurt>(e =>
            {
                if (_bond && Matches(e.PetId) && e.Amount > 0f)
                    _hurt.Show(Impact, 0.22f);
            }),
            hub.Subscribe<BloodShared>(Heal),
            hub.Subscribe<LastStandTriggered>(e =>
            {
                if (!Matches(e.PetId))
                    return;
                Clear();
                _guard.Show(Shield, e.Seconds);
            }),
            hub.Subscribe<RideChanged>(Ride),
            hub.Subscribe<PetFell>(e =>
            {
                if (Matches(e.PetId))
                    Clear();
            }),
            hub.Subscribe<PlayerDied>(_ => Bind(null)),
            hub.Subscribe<StageTransitionStarted>(_ => Bind(null))
        };
    }

    private bool Matches(int id) => _lead != null && id == _lead.Id;

    internal void Bind(PetView lead)
    {
        Clear();
        _bond = false;
        _lead = lead;
        if (_health != null)
            _health.Feedback = null;
        _health = lead != null ? lead.GetComponent<PetHealthBar>() : null;
        if (_health != null)
            _health.Feedback = this;
    }

    internal void Restore(ArenaPetBound opening)
    {
        _mounted = opening.Mounted;
        if (opening.Stand > 0)
            _guard.Show(Shield, opening.Stand);
    }

    internal void Transforming()
    {
        if (_lead == null)
            return;
        _bond = true;
        if (!_guard.Active)
            _form.Show(Diamond, 0.42f);
    }

    private void Heal(BloodShared e)
    {
        if (!Matches(e.PetId))
            return;
        if (e.PetHeal > 0f || (_mounted && e.OwnerHeal > 0f))
            _heal.Show(Plus, 0.36f);
        if (!_mounted && e.OwnerHeal > 0f && _owner != null)
            _share.Show(Plus, 0.36f);
    }

    private void Ride(RideChanged e)
    {
        if (!Matches(e.PetId))
            return;
        if (e.Phase == RidePhase.OnFoot)
        {
            Clear();
            return;
        }
        _mounted = e.Phase == RidePhase.Mounted;
        if (_mounted)
            _share.Hide();
        _ride.Show(_mounted ? Seat : Call, 0.36f);
    }

    internal void Step(float dt, bool bond, bool dash)
    {
        if (_health == null)
            return;
        // FollowRider and the form swap can both rotate the parent this tick.
        _health.FaceCamera();
        _bond = bond;
        if (dash && !_dashing && _mounted)
            _ride.Show(Call, 0.24f);
        _dashing = dash;
        foreach (var stroke in _strokes)
            if (stroke.Active)
                stroke.Step(dt);
        Align();
    }

    internal void Align()
    {
        Transform bar = _health.Billboard;
        foreach (var stroke in _strokes)
        {
            if (!stroke.Active)
                continue;
            var centre = stroke == _share ? _owner.Position + Vector3.up * 2.6f : bar.position;
            stroke.Align(centre, bar.rotation);
        }
    }

    internal void Clear()
    {
        _mounted = _dashing = false;
        foreach (var stroke in _strokes)
            stroke.Hide();
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        if (_pool == null)
            return;
        _pool.SetActive(false);
        if (Application.isPlaying)
            Object.Destroy(_pool);
        else
            Object.DestroyImmediate(_pool);
    }

    // Local billboard coordinates in metres, outside the maximum 1.16 m health track.
    private static readonly Vector3[] Diamond = { new(0, .13f), new(-.17f, .34f), new(0, .55f), new(.17f, .34f), new(0, .13f) };
    private static readonly Vector3[] Bite = { new(.69f, .1f), new(.8f, -.19f), new(.91f, .1f) };
    private static readonly Vector3[] Maul = { new(.72f, .14f), new(.76f, -.18f), new(.91f, .04f), new(.98f, -.18f), new(1.14f, .14f) };
    private static readonly Vector3[] Roar = { new(.72f, -.23f), new(.87f, 0), new(.72f, .23f) };
    private static readonly Vector3[] Call = { new(-.22f, .68f), new(0, .87f), new(.22f, .68f) };
    private static readonly Vector3[] Seat = { new(-.22f, .87f), new(0, .68f), new(.22f, .87f) };
    private static readonly Vector3[] Plus =
    {
        new(-1.06f, .04f), new(-.94f, .04f), new(-.94f, .16f), new(-.86f, .16f),
        new(-.86f, .04f), new(-.74f, .04f), new(-.74f, -.04f), new(-.86f, -.04f),
        new(-.86f, -.16f), new(-.94f, -.16f), new(-.94f, -.04f), new(-1.06f, -.04f), new(-1.06f, .04f)
    };
    private static readonly Vector3[] Shield = { new(-.16f, .45f), new(.16f, .45f), new(.14f, .25f), new(0, .14f), new(-.14f, .25f), new(-.16f, .45f) };
    private static readonly Vector3[] Impact = { new(-.23f, -.14f), new(-.07f, -.14f), new(0, -.26f), new(.07f, -.14f), new(.23f, -.14f) };

    private sealed class Stroke
    {
        private readonly LineRenderer _line;
        private float _duration;
        private float _remaining;
        internal bool Active => _remaining > 0f;

        internal Stroke(LineRenderer line, string name)
        {
            _line = line;
            line.name = name;
        }

        internal void Show(Vector3[] shape, float seconds)
        {
            _line.positionCount = shape.Length;
            _line.SetPositions(shape);
            _remaining = _duration = seconds;
        }

        internal void Step(float dt)
        {
            _remaining -= dt;
            if (!Active)
            {
                Hide();
                return;
            }
            Color tint = Palette.Player;
            tint.a = Mathf.Clamp01(3f * _remaining / _duration);
            _line.startColor = _line.endColor = tint;
            if (!_line.gameObject.activeSelf)
                _line.gameObject.SetActive(true);
        }

        internal void Align(Vector3 centre, Quaternion rotation)
        {
            _line.transform.SetPositionAndRotation(centre, rotation);
        }

        internal void Hide()
        {
            _remaining = 0f;
            if (_line != null && _line.gameObject.activeSelf)
                _line.gameObject.SetActive(false);
        }
    }
}
