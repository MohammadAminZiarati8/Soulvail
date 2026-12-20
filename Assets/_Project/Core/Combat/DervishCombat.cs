using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

// Twin is the normal combo's third stroke and Twin A during Trance.
public enum CrescentStroke { Right, Left, Twin, TwinB }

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
    private int _releaseId;

    internal DervishCombat(WeaponSpec spec, Weapon weapon, Health health, IDomainEvents events,
        IIntentSink intents, int enemyCapacity)
    {
        _events = events;
        _weapon = weapon;
        _speed = new Stat(spec.ShotSpeed);
        _halfWidth = new Stat(spec.ShotRadius);
        _twinHalfWidth = new Stat(spec.TwinHalfWidth);
        _twinDamage = new Stat(spec.TwinDamageMultiplier);
        _hits = new Stat(spec.WaveHits);
        _twinHits = new Stat(spec.TwinHits);
        Flow = new DervishFlow(spec, weapon, events);
        Finale = new GrandFinale(spec, events, intents, enemyCapacity);
        Barrier = new WindBarrier(health, events);
        Waves = new CrescentWaveSystem(spec, events, enemyCapacity);
    }

    internal CrescentWaveSystem Waves { get; }
    internal DervishCast Cast { get; set; }
    internal DervishFlow Flow { get; }
    internal GrandFinale Finale { get; }
    internal WindBarrier Barrier { get; }
    internal bool InPassage { get; set; }

    internal void TickWeapon(WeaponTick tick, Vector3 origin, Vector3 facing, EnemyAgent target)
    {
        // With a late frame the release is still the previous stroke. Recheck the live target.
        if (tick.DamageFrame && target != null)
        {
            Vector3 aim = ProjectileLead.Solve(origin, target.Position, target.Velocity, _speed.Value);
            Vector3 delta = new(aim.X - origin.X, 0f, aim.Z - origin.Z);
            Vector3 direction = delta.LengthSquared() > 0f ? Vector3.Normalize(delta) : facing;
            CrescentStroke stroke = Flow.Next;
            bool twin = stroke is CrescentStroke.Twin or CrescentStroke.TwinB;
            var source = Flow.Remaining > 0 ? CrescentSource.Trance : CrescentSource.Basic;
            int id = ++_releaseId;
            Flow.Release(id);
            Waves.Release(new CrescentWave(id, source, stroke, origin, direction,
                PlayerCombat.ShotDamage(_weapon.Damage.Value * (twin ? _twinDamage.Value : 1f)),
                _weapon.Range.Value, _speed.Value, twin ? _twinHalfWidth.Value : _halfWidth.Value,
                (int)(twin ? _twinHits.Value : _hits.Value)));
            if (source == CrescentSource.Trance && Flow.Remaining == 0)
            {
                Finale.Release(id, origin, _weapon.Damage.Value);
                _events.Publish(new TranceEnded(id));
            }
        }
        if (tick.SwingStarted)
        {
            _events.Publish(new CrescentStarted(Flow.Next, facing, _weapon.DrawSeconds, _weapon.SwingSeconds));
        }
    }

    internal void ReleaseCrosswind(Vector3 origin, Vector3 direction, CrescentSource source,
        CrescentStroke stroke, float damage, float halfWidth, float reach)
    {
        Waves.Release(new CrescentWave(++_releaseId, source, stroke, origin, direction,
            PlayerCombat.ShotDamage(_weapon.Damage.Value * damage), reach, _speed.Value, halfWidth, (int)_twinHits.Value));
    }

    internal void Clear()
    {
        Cast?.Clear();
        Finale.Clear();
        Barrier.Clear();
        Waves.Clear();
        _weapon.Reset();
        Flow.Clear();
    }
}
