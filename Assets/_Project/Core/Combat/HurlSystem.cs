using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

public enum HurlPhase { Idle, Outbound, Spin, Return }

/// <summary>Value snapshot of the run's single great axe. Idle means there is no view to draw.</summary>
public readonly struct HurlFlight
{
    public HurlPhase Phase { get; }
    public Vector3 Position { get; }
    public Vector3 TurnPoint { get; }
    public float Radius { get; }

    internal HurlFlight(HurlPhase phase, Vector3 position, Vector3 turnPoint, float radius)
    {
        Phase = phase;
        Position = position;
        TurnPoint = turnPoint;
        Radius = radius;
    }
}

public sealed class HurlSystem
{
    private const double TimeTolerance = 1e-6;
    private readonly PlayerCombat _player;
    private readonly EnemySystem _enemies;
    private readonly PlayerStats _stats;
    private readonly WeaponSpec _weapon;
    private readonly TargetScorer _scorer;
    private readonly SimulatedClock _clock;
    private readonly IDomainEvents _events;
    private readonly int[] _eligible;
    private readonly TargetCandidate[] _ties;
    private readonly int[] _returnIds;
    private int _returnCount;
    private Hurl _effect;
    private double _spinElapsed;
    private int _pulses;

    public HurlSystem(PlayerCombat player, EnemySystem enemies, PlayerStats stats, CharacterSpec character,
        SimulatedClock clock, IDomainEvents events)
    {
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _stats = stats ?? throw new ArgumentNullException(nameof(stats));
        _weapon = character?.Weapon ?? throw new ArgumentNullException(nameof(character));
        _scorer = new TargetScorer(character.Targeting);
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        int capacity = enemies.Registry.Capacity;
        _eligible = new int[capacity];
        _ties = new TargetCandidate[capacity];
        _returnIds = new int[capacity];
    }

    public HurlFlight Flight { get; private set; }

    // The trigger owns the Auto threshold. A manual tap needs only one legal direction.
    internal bool CanLaunch(Hurl effect) => Gather(effect) > 0;

    private int Gather(Hurl effect)
    {
        if (effect is null)
            throw new ArgumentNullException(nameof(effect));

        float radius = effect.Radius + _stats.HurlRadiusBonus.Value;
        if (_effect != null || _player.IsDead || _player.IsHeld || _player.Axes == null
            || _weapon.Kind != WeaponKind.ReturningAxe || !(Damage(effect) > 0f)
            || !(radius > 0f) || float.IsInfinity(radius))
        {
            return 0;
        }

        var reach = new AxeTargeting(_player.Weapon.Range.Value);
        ReadOnlySpan<EnemyAgent> enemies = _enemies.Registry.Alive;
        int count = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (reach.CanLaunchAt(_player.Blackboard.PlayerPosition, enemies[i]))
                _eligible[count++] = i;
        }

        return count;
    }

    internal void TryLaunch(Hurl effect)
    {
        int count = Gather(effect);
        if (count == 0)
            return;

        Vector3 hand = _player.Blackboard.PlayerPosition;
        float radius = effect.Radius + _stats.HurlRadiusBonus.Value;
        Vector3 direction = Pick(hand, radius, count) - hand;
        direction.Y = 0f;
        float distance = direction.Length();
        direction = distance > 0f ? direction / distance : Vector3.UnitZ;
        _effect = effect;
        ChangePhase(new HurlFlight(HurlPhase.Outbound, hand, hand + (direction * effect.TravelDistance), radius));
    }

    // Compare each eligible centre with the same eligible set. Only tied densest centres
    // compete for focus and ordinary axe priority. Never advance the player's Targeter.
    private Vector3 Pick(Vector3 hand, float radius, int count)
    {
        ReadOnlySpan<EnemyAgent> enemies = _enemies.Registry.Alive;
        int best = 0;
        int ties = 0;
        EnemyAgent focused = null;
        for (int i = 0; i < count; i++)
        {
            EnemyAgent centre = enemies[_eligible[i]];
            int density = 0;
            for (int j = 0; j < count; j++)
            {
                if (AxeTargeting.DistanceXZ(centre.Position, enemies[_eligible[j]].Position) <= radius)
                    density++;
            }

            if (density < best)
                continue;
            if (density > best)
            {
                best = density;
                ties = 0;
                focused = null;
            }

            if (centre.Id == _player.Targeter.FocusedTargetId)
                focused = centre;

            _ties[ties++] = new TargetCandidate(centre.Id, AxeTargeting.DistanceXZ(hand, centre.Position),
                centre.Spec.TargetPriority, centre.Spec.IsElite, true, centre.Health.Current, centre.IsWarding);
        }

        if (focused != null)
            return focused.Position;

        var reach = new AxeTargeting(_player.Weapon.Range.Value);
        int id = _scorer.SelectAxeTarget(_ties.AsSpan(0, ties), reach, out _);
        _enemies.Registry.TryGet(id, out EnemyAgent target);
        return target.Position;
    }

    /// <summary>Step an existing flight once with the snapshot's simulated time, hand and cover trace.</summary>
    public void Tick(float dt, Vector3 hand, Func<Vector3, Vector3, Vector3?> traceCover)
    {
        if (_effect == null)
            return;
        if (_player.IsDead)
        {
            Clear();
            return;
        }

        if (!(dt > 0f))
            return;

        float speed = _weapon.AxeSpeed * _player.Axes.PaceFactor;
        if (Flight.Phase == HurlPhase.Outbound)
        {
            Vector3 from = Flight.Position;
            Vector3 end = MoveTowards(from, Flight.TurnPoint, speed * dt);
            Vector3? cover = traceCover?.Invoke(from, end);
            if (!cover.HasValue && end != Flight.TurnPoint)
            {
                Flight = new HurlFlight(HurlPhase.Outbound, end, Flight.TurnPoint, Flight.Radius);
                return;
            }

            end = cover ?? end;
            dt = MathF.Max(0f, dt - (Vector3.Distance(from, end) / speed));
            ChangePhase(new HurlFlight(HurlPhase.Spin, end, end, Flight.Radius));
        }

        if (Flight.Phase == HurlPhase.Spin)
        {
            _spinElapsed += dt;
            double interval = (double)_effect.SpinSeconds / Hurl.SpinHits;
            while (_pulses < Hurl.SpinHits && _spinElapsed + TimeTolerance >= (_pulses + 1) * interval)
            {
                _events.Publish(new HurlPulsed(Flight, ++_pulses));
                Pulse();
                if (_player.IsDead)
                {
                    Clear();
                    return;
                }
            }

            if (_pulses < Hurl.SpinHits)
                return;

            dt = (float)(_spinElapsed - _effect.SpinSeconds);
            ChangePhase(new HurlFlight(HurlPhase.Return, Flight.Position, Flight.TurnPoint, Flight.Radius));
        }

        if (dt > TimeTolerance)
        {
            Vector3 end = MoveTowards(Flight.Position, hand, speed * dt);
            Sweep(end);
            if (_player.IsDead || end == hand)
                Clear();
            else
                Flight = new HurlFlight(HurlPhase.Return, end, Flight.TurnPoint, Flight.Radius);
        }
    }

    public void Clear()
    {
        if (_effect == null)
            return;

        _effect = null;
        _spinElapsed = 0;
        _pulses = 0;
        _returnCount = 0;
        ChangePhase(default);
    }

    private void ChangePhase(HurlFlight flight)
    {
        Flight = flight;
        _events.Publish(new HurlPhaseChanged(flight));
    }

    private static Vector3 MoveTowards(Vector3 from, Vector3 goal, float step)
    {
        Vector3 offset = goal - from;
        float distance = offset.Length();
        return distance <= step ? goal : from + (offset * (step / distance));
    }

    private void Pulse()
    {
        foreach (EnemyAgent enemy in _enemies.Registry.Alive)
        {
            if (enemy.IsAlive && AxeTargeting.DistanceXZ(Flight.Position, enemy.Position) <= Flight.Radius)
            {
                Hit(enemy.Id);
                if (_player.IsDead)
                    return;
            }
        }
    }

    private void Sweep(Vector3 end)
    {
        Vector3 from = Flight.Position;
        var segment = new Vector2(end.X - from.X, end.Z - from.Z);
        float lengthSquared = segment.LengthSquared();
        foreach (EnemyAgent enemy in _enemies.Registry.Alive)
        {
            if (!enemy.IsAlive)
                continue;

            var offset = new Vector2(enemy.Position.X - from.X, enemy.Position.Z - from.Z);
            float along = lengthSquared > 0f ? Math.Clamp(Vector2.Dot(offset, segment) / lengthSquared, 0f, 1f) : 0f;
            float reach = _weapon.ShotRadius + enemy.Spec.BodyRadius;
            if (Vector2.DistanceSquared(offset, segment * along) <= reach * reach && FirstContact(enemy.Id))
            {
                Hit(enemy.Id);
                if (_player.IsDead)
                    return;
            }
        }
    }

    private bool FirstContact(int id)
    {
        if (Array.IndexOf(_returnIds, id, 0, _returnCount) >= 0)
            return false;

        // A long return may cross a spawn wave. Only registered IDs can be encountered again.
        if (_returnCount == _returnIds.Length)
        {
            int kept = 0;
            for (int i = 0; i < _returnCount; i++)
            {
                if (_enemies.Registry.TryGet(_returnIds[i], out _))
                    _returnIds[kept++] = _returnIds[i];
            }

            _returnCount = kept;
        }

        _returnIds[_returnCount++] = id;
        return true;
    }

    private float Damage(Hurl effect) => PlayerCombat.ShotDamage(_player.Weapon.Damage.Value
        * effect.DamageOfWeapon * (1f + _stats.HurlDamageBonus.Value));

    private void Hit(int id)
    {
        DamageResult result = _player.Axes.HitResolver.Resolve(AxeHitKind.Skill, id, Damage(_effect),
            _clock.Now, _player, _enemies);
        _events.Publish(new HurlHit(id, Flight.Phase, result.Applied));
    }
}
