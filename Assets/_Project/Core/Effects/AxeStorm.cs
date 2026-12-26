using Soulvail.Core.Save;
using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Effects;

/// <summary>Rank one supplies the window and rate. Learned ranks add seconds and a hit bonus.</summary>
public sealed class AxeStorm : IEffect
{
    public const float BaseSeconds = 6f;
    public const float RateBonus = 1f;

    public AxeStorm(float seconds = BaseSeconds)
    {
        if (!(seconds > 0f) || !float.IsFinite(seconds))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        Seconds = seconds;
    }

    public float Seconds { get; }
}

public sealed class AxeStormHandler : IEffectHandler<AxeStorm>, IEffectCastGuard<AxeStorm>
{
    public const string StatusKey = "status.axe-storm";
    private readonly ContentId _statusId = new(StatusKey);
    private readonly PlayerCombat _player;
    private readonly Stat _rate;
    private readonly Stat _extraSeconds;
    private readonly Stat _damageBonus;
    private readonly TimedEffects _timed;
    private readonly SimulatedClock _clock;
    private readonly IDomainEvents _events;
    private StatusBoard _status;
    private AxeStorm _effect;
    private object _source;

    public AxeStormHandler(PlayerCombat player, PlayerStats stats, TimedEffects timed,
        SimulatedClock clock, IDomainEvents events)
    {
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _rate = stats?.Resolve(PlayerStat.FireRate) ?? throw new ArgumentNullException(nameof(stats));
        _extraSeconds = stats.AxeStormExtraSeconds;
        _damageBonus = stats.AxeStormDamageBonus;
        _timed = timed ?? throw new ArgumentNullException(nameof(timed));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _rate.ReserveModifierSlot(this);
    }

    public AxeStormChanged State { get; private set; }

    public void AttachStatus(StatusBoard status) =>
        _status = status ?? throw new ArgumentNullException(nameof(status));

    /// <summary>Read once at each axe contact, including returns and skill hits, never at launch.</summary>
    public float DamageMultiplierAt(float now) =>
        State.Active && now < State.Until ? 1f + _damageBonus.Value : 1f;

    public bool CanCast(AxeStorm effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        float seconds = effect.Seconds + _extraSeconds.Value;
        return _status != null && _player.BaseAxeCarry > 0 && !_player.IsDead && !_player.IsHeld
            && seconds > 0f && float.IsFinite(_clock.Now + seconds);
    }

    public void Apply(AxeStorm effect, object source)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (!CanCast(effect))
        {
            return;
        }

        if (State.Active && (!ReferenceEquals(effect, _effect) || !ReferenceEquals(source, _source)))
        {
            Clear();
        }

        float seconds = effect.Seconds + _extraSeconds.Value;
        float until = _clock.Now + seconds;
        Install(effect, source, until);
        _events.Publish(State);
    }

    private void Install(AxeStorm effect, object source, float until)
    {
        _timed.Hold(effect, source, until);
        if (!State.Active)
        {
            // AxeSystem.PaceFactor already converts the live rate into flight speed.
            _rate.Add(new Modifier(ModifierKind.PercentMult, AxeStorm.RateBonus, this));
        }

        _effect = effect;
        _source = source;
        State = new AxeStormChanged(true, until);
        _status.Post(_statusId, isBuff: true, until - _clock.Now, stacks: 1);
    }

    public void Remove(AxeStorm effect, object source)
    {
        if (!State.Active || !ReferenceEquals(effect, _effect) || !ReferenceEquals(source, _source))
        {
            return;
        }

        // Release dispatches Remove if the timer is still held. Retire our ownership first.
        State = new AxeStormChanged(false, _clock.Now);
        _effect = null;
        _source = null;
        _timed.Release(effect, source);
        _rate.RemoveAll(this);
        _status.Clear(_statusId);
        _events.Publish(State);
    }

    /// <summary>Combat precedes the run's ordinary timed-effects pass.</summary>
    public void ExpireBeforeCombat()
    {
        if (State.Active && _clock.Now >= State.Until)
        {
            Clear();
        }
    }

    public void Clear() => Remove(_effect, _source);

    internal void Carry(HeroCarry c)
    {
        float until = c.Until("axeStorm", State.Active ? State.Until : 0, AxeStorm.BaseSeconds + _extraSeconds.Value);
        if (until == 0)
            return;
        var effect = c.Active<AxeStorm>(out var source, until);
        if (c.Reading)
            Install(effect, source, until);
    }
}
