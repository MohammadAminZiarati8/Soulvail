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
        Rhythm = new PerfectRhythm(weapon.FireRate, BasicDamage);
        Flow = new DervishFlow(spec, weapon, events);
        Finale = new GrandFinale(spec, events, intents, enemyCapacity);
        Barrier = new WindBarrier(health, events);
        Orbit = new DancingOrbit(events, enemyCapacity);
        Waves = new CrescentWaveSystem(spec, events, enemyCapacity);
    }

    internal PerfectRhythm Rhythm { get; }
    internal Stat BasicDamage { get; } = new(1f);
    internal Stat ExtraHits { get; } = new(0f);
    internal Stat Width { get; } = new(1f);
    internal Stat ExtraReach { get; } = new(0f);
    internal float Reach => _weapon.Range.Value + ExtraReach.Value;
    internal Stat RazorDamage { get; } = new(0f);
    internal Stat RazorSides { get; } = new(0f);
    internal Stat RazorHits { get; } = new(1f);
    private readonly Stat _razorHalfWidth = new(0.32f);
    private readonly Stat _razorSpeed = new(1.25f);
    private readonly Stat _spreadDegrees = new(14f);

    internal CrescentWaveSystem Waves { get; }
    internal DancingOrbit Orbit { get; }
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
            Rhythm.Release(id);
            Waves.Release(new CrescentWave(id, source, stroke, origin, direction,
                PlayerCombat.ShotDamage(_weapon.Damage.Value * BasicDamage.Value * (twin ? _twinDamage.Value : 1f)),
                Reach, _speed.Value, Width.Value * (twin ? _twinHalfWidth.Value : _halfWidth.Value),
                Math.Max(1, (int)((twin ? _twinHits.Value : _hits.Value) + ExtraHits.Value))));
            if (twin && RazorDamage.Value > 0f)
                ReleaseRazors(origin, direction, stroke);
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

    private void ReleaseRazors(Vector3 origin, Vector3 direction, CrescentStroke stroke)
    {
        Razor(origin, direction, stroke);
        if (RazorSides.Value < 1f)
            return;

        float angle = _spreadDegrees.Value * (MathF.PI / 180f);
        Vector3 forward = direction * MathF.Cos(angle);
        Vector3 side = new Vector3(direction.Z, 0f, -direction.X) * MathF.Sin(angle);
        Razor(origin, forward - side, stroke);
        Razor(origin, forward + side, stroke);
    }

    private void Razor(Vector3 origin, Vector3 direction, CrescentStroke stroke)
    {
        Waves.Release(new CrescentWave(++_releaseId, CrescentSource.Razor, stroke, origin, direction,
            PlayerCombat.ShotDamage(_weapon.Damage.Value * RazorDamage.Value), Reach,
            _speed.Value * _razorSpeed.Value, _razorHalfWidth.Value, Math.Max(1, (int)RazorHits.Value)));
    }

    internal void ReleaseFan(Vector3 origin, Vector3 direction, float damage, float halfWidth, int hits)
    {
        Waves.Release(new CrescentWave(++_releaseId, CrescentSource.Fan, CrescentStroke.Right, origin, direction,
            PlayerCombat.ShotDamage(_weapon.Damage.Value * damage), _weapon.Range.Value, _speed.Value, halfWidth, hits));
    }

    internal void ReleaseCrosswind(Vector3 origin, Vector3 direction, CrescentSource source,
        CrescentStroke stroke, float damage, float halfWidth, float reach)
    {
        Waves.Release(new CrescentWave(++_releaseId, source, stroke, origin, direction,
            PlayerCombat.ShotDamage(_weapon.Damage.Value * damage), reach, _speed.Value, halfWidth, (int)_twinHits.Value));
    }

    internal void RetireAttacks()
    {
        Cast?.Clear();
        Waves.Clear();
        Finale.Clear();
        Orbit.ForgetContacts();
    }

    internal void Clear()
    {
        Cast?.Clear();
        Orbit.Clear();
        Finale.Clear();
        Barrier.Clear();
        Waves.Clear();
        _weapon.Reset();
        Flow.Clear();
        Rhythm.Clear();
    }
}
