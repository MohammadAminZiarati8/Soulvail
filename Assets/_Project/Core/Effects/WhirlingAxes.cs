using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Effects;

public sealed class WhirlingAxes : IEffect
{
    public const int BaseHits = 3;

    public WhirlingAxes(float spinSeconds = 1.5f, float radius = 2f, float pushRadius = 2.5f, float damageOfWeapon = 0.8f)
    {
        SpinSeconds = Positive(spinSeconds, nameof(spinSeconds));
        Radius = Positive(radius, nameof(radius));
        if (!(pushRadius > radius) || float.IsInfinity(pushRadius))
        {
            throw new ArgumentOutOfRangeException(nameof(pushRadius));
        }

        PushRadius = pushRadius;
        DamageOfWeapon = Positive(damageOfWeapon, nameof(damageOfWeapon));
    }

    public float SpinSeconds { get; }
    public float Radius { get; }
    public float PushRadius { get; }
    public float DamageOfWeapon { get; }

    private static float Positive(float value, string name)
    {
        if (!(value > 0f) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name);
        }

        return value;
    }
}

public sealed class WhirlingAxesHandler : IEffectHandler<WhirlingAxes>, IEffectCastGuard<WhirlingAxes>
{
    private const double TimeTolerance = 1e-6;
    private readonly PlayerCombat _player;
    private readonly EnemySystem _enemies;
    private readonly Stat _extraHits;
    private readonly SimulatedClock _clock;
    private readonly IIntentSink _intents;
    private readonly IDomainEvents _events;
    private WhirlingAxes _effect;
    private object _source;
    private double _elapsed;
    private int _hits;
    private int _pulses;

    public WhirlingAxesHandler(PlayerCombat player, EnemySystem enemies, PlayerStats stats, SimulatedClock clock,
        IIntentSink intents, IDomainEvents events)
    {
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _extraHits = stats?.WhirlingAxesExtraHits ?? throw new ArgumentNullException(nameof(stats));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _intents = intents ?? throw new ArgumentNullException(nameof(intents));
        _events = events ?? throw new ArgumentNullException(nameof(events));
    }

    public WhirlingAxesChanged State { get; private set; }

    public bool CanCast(WhirlingAxes effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        AxeSystem axes = _player.Axes;
        return !_player.IsDead && !_player.IsHeld && axes != null && !axes.IsWhirling
            && axes.InHand + axes.InFlight.Length == AxeSystem.MaxCarry && Damage(effect) > 0f;
    }

    public void Apply(WhirlingAxes effect, object source)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (!CanCast(effect))
        {
            return;
        }

        _effect = effect;
        _source = source;
        _hits = WhirlingAxes.BaseHits + (_extraHits.Value >= 1f ? 1 : 0);
        _pulses = 0;
        _elapsed = 0;
        State = new WhirlingAxesChanged(true, _player.Blackboard.PlayerPosition, 0f);
        _player.Axes.ReserveForWhirl(this);
        _events.Publish(State);
    }

    public void Remove(WhirlingAxes effect, object source)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (_effect == effect && _source == source)
        {
            Clear();
        }
    }

    /// <summary>Advance the existing spin after combat refreshes the player's position and before new casts.</summary>
    public void Tick(float dt)
    {
        if (_effect == null)
        {
            return;
        }

        if (_player.IsDead)
        {
            Clear();
            return;
        }

        if (!(dt > 0f))
        {
            return;
        }

        _elapsed += dt;
        Vector3 position = _player.Blackboard.PlayerPosition;
        State = new WhirlingAxesChanged(true, position, Math.Min((float)_elapsed, _effect.SpinSeconds));
        double interval = (double)_effect.SpinSeconds / _hits;
        while (_pulses < _hits && _elapsed + TimeTolerance >= (_pulses + 1) * interval)
        {
            _pulses++;
            // All deadlines crossed in one snapshot share positions. Move survivors only once.
            bool lastDue = _pulses == _hits || _elapsed + TimeTolerance < (_pulses + 1) * interval;
            Pulse(position, lastDue);
            if (_player.IsDead || _pulses == _hits)
            {
                Clear();
                return;
            }
        }
    }

    public void Clear()
    {
        if (_effect == null)
        {
            return;
        }

        _effect = null;
        _source = null;
        _player.Axes.ReleaseWhirl();
        State = default;
        _events.Publish(State);
    }

    private float Damage(WhirlingAxes effect) =>
        PlayerCombat.ShotDamage(_player.Weapon.Damage.Value * effect.DamageOfWeapon);

    private void Pulse(Vector3 origin, bool push)
    {
        float damage = Damage(_effect);
        foreach (EnemyAgent enemy in _enemies.Registry.Alive)
        {
            if (!enemy.IsAlive)
            {
                continue;
            }

            var away = new Vector2(enemy.Position.X - origin.X, enemy.Position.Z - origin.Z);
            float distance = away.Length();
            if (!(distance <= _effect.Radius))
            {
                continue;
            }

            DamageResult result = _player.Axes.HitResolver.Resolve(AxeHitKind.Skill, enemy.Id, damage,
                _clock.Now, _player, _enemies);
            if (push && result.Applied > 0f && _enemies.IsLight(enemy.Id))
            {
                Vector2 direction = distance > 0f ? away / distance : Vector2.UnitY;
                _intents.EnemyKnockback(new EnemyKnockbackIntent(enemy.Id, direction, _effect.PushRadius - distance));
            }

            if (_player.IsDead)
            {
                return;
            }
        }
    }

    internal void Carry(HeroCarry c)
    {
        if (!c.Flag("whirl", _effect != null))
            return;
        var effect = c.Active<WhirlingAxes>(out var source);
        int hits = c.Count("pulses", _hits, WhirlingAxes.BaseHits + (int)_extraHits.Value, WhirlingAxes.BaseHits);
        double elapsed = c.Number("spin", _elapsed, 0, effect.SpinSeconds);
        int due = (int)((elapsed + TimeTolerance) / ((double)effect.SpinSeconds / hits));
        HeroCarry.Require(due < hits && _player.Axes.InHand + (_player.Axes.IsWhirling ? AxeSystem.MaxCarry : 0)
            == AxeSystem.MaxCarry, "reserved axes");
        if (!c.Reading)
            return;
        _effect = effect;
        _source = source;
        _hits = hits;
        _pulses = due;
        _elapsed = elapsed;
        _player.Axes.ReserveForWhirl(this);
        State = new WhirlingAxesChanged(true, _player.Blackboard.PlayerPosition, (float)elapsed);
    }
}
