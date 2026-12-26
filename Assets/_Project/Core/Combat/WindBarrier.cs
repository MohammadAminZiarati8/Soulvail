using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>The grant itself lives in Health. Only this source's spend drives the ripple.</summary>
internal sealed class WindBarrier
{
    private readonly Health _health;
    private readonly IDomainEvents _events;
    private float _until = float.NegativeInfinity;

    internal WindBarrier(Health health, IDomainEvents events)
    {
        _health = health;
        _events = events;
    }

    internal Stat Fraction { get; } = new(0f);
    internal Stat Seconds { get; } = new(2f);
    internal float Remaining => _health.GrantedShieldOf(this);

    internal void Land(float landing, float now)
    {
        // Quantize only this grant. 15% of 100 otherwise leaves a sliver after a 15 HP hit.
        float amount = MathF.Round(Math.Clamp(Fraction.Value, 0f, 1f) * _health.MaxHp.Value, 4);
        float until = landing + Seconds.Value;
        if (!(amount > 0f && until > now) || !float.IsFinite(amount) || !float.IsFinite(until) || _health.IsDead)
        {
            return;
        }

        _health.GrantShield(amount, this);
        _until = until;
        _events.Publish(new ShieldGranted(amount, _health.GrantedShield, until - now));
        _events.Publish(new WindBarrierGranted(amount, until - now));
    }

    internal float BeforeDamage(float now)
    {
        Expire(now);
        return Remaining;
    }

    internal void AfterDamage(float before, Vector3? sourceOffset)
    {
        if (!(before > 0f))
        {
            return;
        }

        float after = Remaining;
        if (after >= before)
        {
            return;
        }

        Vector3? toward = null;
        if (sourceOffset is Vector3 delta)
        {
            delta.Y = 0f;
            float length = delta.Length();
            if (length > 0f && float.IsFinite(length))
            {
                toward = delta / length;
            }
        }

        if (after == 0f)
        {
            Clear();
            _events.Publish(new ShieldGrantExpired(0f, _health.GrantedShield));
        }
        _events.Publish(new WindBarrierHit(before - after, after, toward));
    }

    internal void Expire(float now)
    {
        if (_until > float.NegativeInfinity && now >= _until)
        {
            float removed = Remaining;
            Clear();
            _events.Publish(new ShieldGrantExpired(removed, _health.GrantedShield));
            _events.Publish(new WindBarrierExpired());
        }
    }

    internal void Clear()
    {
        _health.RemoveGrantedShield(this);
        _until = float.NegativeInfinity;
    }

    internal float TimeLeft(float now) => MathF.Max(0, _until - now);

    internal void Carry(HeroCarry c)
    {
        float amount = c.Scalar("windShield", Remaining, MathF.Round(Fraction.Value * _health.MaxHp.Value, 4));
        float until = c.Until("windExpiry", _until, Seconds.Value);
        HeroCarry.Require((amount > 0) == (until > 0), "Wind Barrier");
        if (c.Reading && amount > 0)
        {
            _until = until;
            _health.GrantShield(amount, this);
        }
    }
}
