using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Ai;

/// <summary>
/// Pass the same receipt by ref to all recipients of one impact. It survives a forced
/// dismount inside the first callback. Independent impacts have independent receipts,
/// even for equal damage from the same enemy at the same simulation time.
/// </summary>
public ref struct RideImpact
{
    private bool _claimed;

    internal bool TryClaim(bool mounted)
    {
        if (_claimed)
        {
            return false;
        }
        _claimed = mounted;
        return true;
    }
}

public enum RidePhase { OnFoot, Calling, Mounted }

/// <summary>One lead, one physical root. The Apex deadline belongs to BondState.</summary>
public sealed class RideState
{
    private readonly PetAgent _lead;
    private readonly IDomainEvents _events;
    private readonly Stat _seatRadius = new(1.5f);
    private readonly Stat _dashDistance = new(3f);
    private readonly Stat _dashSeconds = new(0.2f);
    private readonly Stat _dashCooldown = new(3f);
    private bool _requested;
    private float _remaining;
    private Vector3 _dashVelocity;
    private float _readyAt;

    internal RideState(PetAgent lead, IDomainEvents events)
    {
        _lead = lead;
        _events = events;
    }

    public RidePhase Phase { get; private set; }
    public bool Mounted => Phase == RidePhase.Mounted;
    public bool Dashing => _remaining > 0f;
    internal float SeatRadius => _seatRadius.Value;
    internal float Cooldown(float now) => Math.Clamp((_readyAt - now) / _dashCooldown.Value, 0f, 1f);

    internal void Configure(ApexForm root)
    {
        _lead.Stats.RampageBonus.Base = root.RampageBonus;
        _dashDistance.Base = root.DashDistance;
        _dashSeconds.Base = root.DashSeconds;
        _dashCooldown.Base = root.DashCooldown;
    }

    internal void Change(RidePhase next)
    {
        if (next == Phase)
        {
            return;
        }

        Phase = next;
        _requested = false;
        _remaining = 0f;
        _events.Publish(new RideChanged(_lead.Id, next));
    }

    internal void Reset()
    {
        Change(RidePhase.OnFoot);
        _readyAt = 0f;
    }

    public void RequestDash(float now)
    {
        if (Mounted && !Dashing && now >= _readyAt)
        {
            _requested = true;
        }
    }

    // Only the controller moves. Scale the last frame so a long tick cannot extend the dash.
    internal bool Step(float dt, float now, Vector2 stick, Vector3 facing, out Vector3 velocity)
    {
        velocity = default;
        if (_requested)
        {
            _requested = false;
            Vector3 direction = stick == Vector2.Zero ? facing : Vector3.Normalize(new Vector3(stick.X, 0f, stick.Y));
            _remaining = _dashSeconds.Value;
            _dashVelocity = direction * (_dashDistance.Value / _remaining);
            _readyAt = now + _dashCooldown.Value;
        }

        if (!Dashing)
        {
            return false;
        }

        velocity = _dashVelocity * MathF.Min(1f, _remaining / dt);
        _remaining = MathF.Max(0f, _remaining - dt);
        return true;
    }

    internal void Carry(HeroCarry c, bool apex)
    {
        _requested = false;
        var phase = (RidePhase)c.Count("ride", (int)Phase, apex ? (int)RidePhase.Mounted : 0);
        float ready = c.Until("dashReady", _readyAt, apex ? _dashCooldown.Value : 0);
        float remaining = c.Scalar("dash", _remaining, phase == RidePhase.Mounted ? _dashSeconds.Value : 0);
        if (remaining > 0)
        {
            var velocity = c.Point("rideVelocity", _dashVelocity, _dashDistance.Value / _dashSeconds.Value + .001f);
            HeroCarry.Require(velocity.Y == 0 && ready > 0 &&
                MathF.Abs(velocity.Length() - _dashDistance.Value / _dashSeconds.Value) < .001f, "ride dash");
            if (c.Reading)
                _dashVelocity = velocity;
        }
        if (c.Reading)
        {
            Phase = phase;
            _readyAt = ready;
            _remaining = remaining;
        }
    }
}
