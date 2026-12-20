using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

public enum CrescentStroke { Right, Left, Twin }

/// <summary>One run's War Fans. A preparation reserves no combo progress.</summary>
internal sealed class DervishCombat
{
    private readonly IDomainEvents _events;
    private readonly Weapon _weapon;
    private readonly Stat _speed;
    private readonly Stat _halfWidth;
    private readonly Stat _twinHalfWidth;
    private readonly Stat _twinDamage;
    private readonly Stat _hits;
    private readonly Stat _twinHits;
    private CrescentStroke _next;
    private int _releaseId;

    internal DervishCombat(WeaponSpec spec, Weapon weapon, IDomainEvents events, int enemyCapacity)
    {
        _events = events;
        _weapon = weapon;
        _speed = new Stat(spec.ShotSpeed);
        _halfWidth = new Stat(spec.ShotRadius);
        _twinHalfWidth = new Stat(spec.TwinHalfWidth);
        _twinDamage = new Stat(spec.TwinDamageMultiplier);
        _hits = new Stat(spec.WaveHits);
        _twinHits = new Stat(spec.TwinHits);
        Waves = new CrescentWaveSystem(spec, events, enemyCapacity);
    }

    internal CrescentWaveSystem Waves { get; }
    internal bool InPassage { get; set; }

    internal void TickWeapon(WeaponTick tick, Vector3 origin, Vector3 facing, EnemyAgent target)
    {
        // With a late frame the release is still the previous stroke. Recheck the live target.
        if (tick.DamageFrame && target != null)
        {
            Vector3 aim = ProjectileLead.Solve(origin, target.Position, target.Velocity, _speed.Value);
            Vector3 delta = new(aim.X - origin.X, 0f, aim.Z - origin.Z);
            Vector3 direction = delta.LengthSquared() > 0f ? Vector3.Normalize(delta) : facing;
            bool twin = _next == CrescentStroke.Twin;
            Waves.Release(new CrescentWave(++_releaseId, _next, origin, direction,
                PlayerCombat.ShotDamage(_weapon.Damage.Value * (twin ? _twinDamage.Value : 1f)),
                _weapon.Range.Value, _speed.Value, twin ? _twinHalfWidth.Value : _halfWidth.Value,
                (int)(twin ? _twinHits.Value : _hits.Value)));
            _next = _next switch
            {
                CrescentStroke.Right => CrescentStroke.Left,
                CrescentStroke.Left => CrescentStroke.Twin,
                _ => CrescentStroke.Right,
            };
        }
        if (tick.SwingStarted)
        {
            _events.Publish(new CrescentStarted(_next, facing, _weapon.DrawSeconds, _weapon.SwingSeconds));
        }
    }

    internal void Clear()
    {
        Waves.Clear();
        _weapon.Reset();
        _next = CrescentStroke.Right;
    }
}
