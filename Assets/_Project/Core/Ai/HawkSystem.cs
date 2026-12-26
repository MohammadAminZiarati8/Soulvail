using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Ai;

public sealed class HawkSystem
{
    public const float CircleRadius = 3f;
    public const float Height = 4f;
    public const float DiveSeconds = 0.4f;
    public const float ClimbSeconds = 0.4f;

    private readonly IDomainEvents _events;
    private readonly PlayerStats _stats;
    private float _expiresAt;
    private float _lastDiveAt;
    private float _strikeAt;
    private float _climbFrom = float.NegativeInfinity;
    private float _angle;
    private float _damageOfWeapon;
    private float _stunSeconds;
    private int _targetId;
    private Vector3 _from;
    private Vector3 _to;
    private Vector3 _climbStart;

    public HawkSystem(IDomainEvents events, PlayerStats stats)
    {
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _stats = stats ?? throw new ArgumentNullException(nameof(stats));
    }

    public bool IsAloft { get; private set; }
    public Vector3 Position { get; private set; }

    internal bool CanCall => _stats.HawkSeconds.Value > 0f;

    public void Call(float now, float damageOfWeapon, float stunSeconds)
    {
        _expiresAt = now + _stats.HawkSeconds.Value;
        _damageOfWeapon = damageOfWeapon;
        _stunSeconds = stunSeconds;
        if (IsAloft)
        {
            return;
        }

        IsAloft = true;
        _angle = 0f;
        _climbFrom = float.NegativeInfinity;
        _lastDiveAt = now;
        _events.Publish(new HawkArrived());
    }

    public void Tick(float dt, float now, Vector3 player, EnemySystem enemies, PlayerCombat combat)
    {
        if (!IsAloft)
        {
            return;
        }

        if (_targetId != 0)
        {
            if (now < _strikeAt)
            {
                Position = Vector3.Lerp(_from, _to, (now - _lastDiveAt) / DiveSeconds);
                return;
            }

            Strike(now, enemies, combat);
        }

        if (now >= _expiresAt)
        {
            Clear();
            return;
        }

        _angle += dt;
        Vector3 circle = player + new Vector3(MathF.Cos(_angle) * CircleRadius, Height, MathF.Sin(_angle) * CircleRadius);
        float climbed = (now - _climbFrom) / ClimbSeconds;
        if (climbed < 1f)
        {
            // BT-03 rule 5: rise from the strike point to the still-turning circle, eased out.
            float t = MathF.Max(0f, climbed);
            float eased = 1f - (1f - t) * (1f - t);
            Vector3 flat = Vector3.Lerp(_climbStart, circle, t);
            Position = new Vector3(flat.X, _climbStart.Y + (circle.Y - _climbStart.Y) * eased, flat.Z);
            return;
        }

        Position = circle;
        if (now < _lastDiveAt + _stats.HawkDiveInterval.Value)
        {
            return;
        }

        EnemyAgent target = FindDiveTarget(enemies, combat.LastThrowTargetId);
        if (target is null)
        {
            return;
        }

        _targetId = target.Id;
        _lastDiveAt = now;
        _strikeAt = now + DiveSeconds;
        _from = Position;
        _to = target.Position;
        _events.Publish(new HawkDove(_targetId, _from, _to));
    }

    internal void CancelDive(float now)
    {
        if (_targetId == 0)
            return;
        _targetId = 0;
        _climbFrom = now;
        _climbStart = Position;
    }

    public void Clear()
    {
        if (!IsAloft)
        {
            return;
        }

        IsAloft = false;
        _targetId = 0;
        Position = default;
        _events.Publish(new HawkLeft());
    }

    internal int CountMarkedEnemies(Vector3 player, EnemySystem enemies, float range)
    {
        FindMarked(player, enemies, range, out int count);
        return count;
    }

    private void Strike(float now, EnemySystem enemies, PlayerCombat combat)
    {
        int targetId = _targetId;
        _targetId = 0;
        _climbFrom = now;
        _climbStart = _to;
        Position = _to;
        if (!enemies.Registry.TryGet(targetId, out EnemyAgent target) || !target.IsAlive || target.IsHidden)
        {
            return;
        }

        float damage = _damageOfWeapon * combat.Weapon.Damage.Value;
        // BT-09b rule 6: a dive comes from above, so no frontal guard covers it.
        DamageResult result = enemies.ApplyGuardPiercingDamage(targetId, damage, now, combat);
        if (_stunSeconds > 0f && enemies.IsLight(targetId))
        {
            enemies.Stun(targetId, _stunSeconds);
        }

        _events.Publish(new HawkStruck(targetId, result.Applied));
    }

    // BT-03 rule 4: the last throw's target while marked, else the marked enemy nearest the hawk,
    // anywhere in the arena.
    private EnemyAgent FindDiveTarget(EnemySystem enemies, int throwTargetId)
    {
        if (enemies.Registry.TryGet(throwTargetId, out EnemyAgent thrown) && thrown.IsAlive && !thrown.IsHidden
            && thrown.CrowdControl.IsMarked)
        {
            return thrown;
        }

        EnemyAgent nearest = null;
        float nearestSquared = float.PositiveInfinity;
        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden || !enemy.CrowdControl.IsMarked)
            {
                continue;
            }

            float dx = enemy.Position.X - Position.X;
            float dz = enemy.Position.Z - Position.Z;
            float distanceSquared = dx * dx + dz * dz;
            if (nearest is null || distanceSquared < nearestSquared)
            {
                nearest = enemy;
                nearestSquared = distanceSquared;
            }
        }

        return nearest;
    }

    private static EnemyAgent FindMarked(Vector3 player, EnemySystem enemies, float range, out int count)
    {
        count = 0;
        EnemyAgent nearest = null;
        float rangeSquared = range > 0f && !float.IsInfinity(range) ? range * range : 0f;
        float nearestSquared = rangeSquared;

        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden || !enemy.CrowdControl.IsMarked)
            {
                continue;
            }

            float dx = enemy.Position.X - player.X;
            float dz = enemy.Position.Z - player.Z;
            float distanceSquared = dx * dx + dz * dz;
            if (distanceSquared > rangeSquared)
            {
                continue;
            }

            count++;
            if (nearest is null || distanceSquared < nearestSquared)
            {
                nearest = enemy;
                nearestSquared = distanceSquared;
            }
        }

        return nearest;
    }

    internal void Carry(HeroCarry c)
    {
        float until = c.Until("hawk", IsAloft ? _expiresAt : 0, _stats.HawkSeconds.Value);
        if (until == 0)
            return;
        var call = c.Active<CallHawk>(out _, until);
        float last = c.Scalar("dive", _lastDiveAt, c.Now);
        float angle = c.Scalar("circle", _angle, c.Now + .001f);
        var position = c.Point("hawkPose", Position, 22);
        if (!c.Reading)
            return;
        IsAloft = true;
        _expiresAt = until;
        _lastDiveAt = last;
        _angle = angle;
        Position = position;
        _damageOfWeapon = call.DamageOfWeapon;
        _stunSeconds = call.StunSeconds;
    }
}
