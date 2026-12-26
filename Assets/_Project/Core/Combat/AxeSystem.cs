using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

public enum AxePass { Out, Back, Hover }

public readonly struct Axe
{
    public int Id { get; }
    public AxePass Pass { get; }
    public Vector3 Position { get; }
    public Vector3 TurnPoint { get; }
    public float Damage { get; }
    public bool IsHeavy { get; }
    public float DamageMultiplier { get; }

    internal Axe(int id, AxePass pass, Vector3 position, Vector3 turnPoint, float damage,
        bool isHeavy, float damageMultiplier)
    {
        Id = id;
        Pass = pass;
        Position = position;
        TurnPoint = turnPoint;
        Damage = damage;
        IsHeavy = isHeavy;
        DamageMultiplier = damageMultiplier;
    }

    internal Axe At(AxePass pass, Vector3 position, Vector3 turnPoint) =>
        new(Id, pass, position, turnPoint, Damage, IsHeavy, DamageMultiplier);
}

public sealed class AxeSystem
{
    public const int Capacity = 8;

    /// <summary>The most axes he carries. A carry modifier past this does nothing (BT-01 rule 1).</summary>
    public const int MaxCarry = 2;

    /// <summary>The widest each axe of a pair leaves either side of the aim.</summary>
    public const float PairSpreadDegrees = 8f;

    /// <summary>
    /// How far either side of the target each axe of a pair passes, at the target's distance
    /// (BT-09a rule 1), so both reach it.
    /// </summary>
    public const float PairCloseOffset = 0.25f;

    /// <summary>The slowest a slowed attack speed can make the flight, as a fraction of the base.</summary>
    public const float MinPaceFactor = 0.1f;
    public const float CatchRadius = 0.3f;
    public const float ReturnSlowSeconds = 1.5f;

    private const float HoverRadius = 1.5f;
    private const float TimeTolerance = 1e-6f;

    private struct HoverState
    {
        public readonly float Interval;
        public double Remaining;
        public int PulsesLeft;

        public HoverState(float seconds, float hits)
        {
            PulsesLeft = seconds > 0f && !float.IsInfinity(seconds) ? (int)Math.Clamp(hits, 0f, 2f) : 0;
            Interval = PulsesLeft > 0 ? seconds / PulsesLeft : 0f;
            Remaining = seconds;
        }
    }

    private readonly IDomainEvents _events;
    private readonly Splitter _splitter;
    private readonly WeaponSpec _weapon;
    private readonly Stat _range;
    private readonly Stat _hoverSeconds;
    private readonly Stat _hoverHits;
    private readonly Stat _carry;
    private readonly Stat _fireRate;
    private readonly Axe[] _axes = new Axe[Capacity];
    private readonly HoverState[] _hovers = new HoverState[Capacity];
    private readonly int[][] _hitIds = new int[Capacity][];
    private readonly int[] _hitCounts = new int[Capacity];
    private int _count;
    private int _nextId;
    private WhirlingAxesHandler _whirl;

    public AxeSystem(IDomainEvents events, PlayerStats stats, WeaponSpec weapon, Action<float> onAxeKill = null,
        IIntentSink intents = null)
    {
        _events = events ?? throw new ArgumentNullException(nameof(events));
        if (weapon.Kind != WeaponKind.ReturningAxe)
        {
            throw new ArgumentException("An axe system needs a returning axe weapon.", nameof(weapon));
        }

        _weapon = weapon;
        _range = stats.Resolve(PlayerStat.WeaponRange);
        _hoverSeconds = stats.LongArcHoverSeconds;
        _hoverHits = stats.LongArcHoverHits;
        _splitter = new Splitter(stats, intents);
        HitResolver = new AxeHitResolver(stats, weapon.MarkSeconds, onAxeKill);
        _carry = stats.AxeCarry;
        _fireRate = stats.Resolve(PlayerStat.FireRate);
        for (int i = 0; i < Capacity; i++)
        {
            _hitIds[i] = new int[weapon.AxeHitsPerPass];
        }

        Clear();
    }

    public AxeHitResolver HitResolver { get; }
    public bool IsWhirling => _whirl != null;

    /// <summary>Axes available for ordinary throws. The spin reserves the entire carry.</summary>
    public int InHand => IsWhirling ? 0 : Math.Max(0, CarryLimit(_carry.Value) - _count);
    public ReadOnlySpan<Axe> InFlight => _axes.AsSpan(0, _count);

    /// <summary>
    /// Attack speed over the weapon's base swings per second: what the flight is multiplied by, so
    /// a faster cadence brings the axes home just as much sooner (BT-01 rule 5). Floored at
    /// <see cref="MinPaceFactor"/>, so a slowed or silenced weapon never strands an axe in the air.
    /// </summary>
    public float PaceFactor
    {
        get
        {
            float factor = _fireRate.Value / _weapon.SwingsPerSecond;
            return factor > MinPaceFactor && !float.IsInfinity(factor) ? factor : MinPaceFactor;
        }
    }

    public bool TryThrow(Vector3 hand, Vector3 toward, float damage, float now)
    {
        if (InHand == 0 || _count == Capacity)
        {
            return false;
        }

        Launch(hand, Flat(toward - hand), damage);
        return true;
    }

    /// <summary>
    /// Once every axe is home, throws them together, fanned about <paramref name="toward"/> at a half-angle of
    /// <c>min(PairSpreadDegrees, asin(PairCloseOffset / d))</c>, so each line passes within
    /// <see cref="PairCloseOffset"/> of the target; a target closer than that offset, or a
    /// non-finite distance, takes the full spread (BT-09a). A lone axe flies straight at it. Each
    /// turns at the full weapon range along its own line, whatever the target's distance.
    /// </summary>
    /// <returns>How many axes left the hand.</returns>
    public int TryThrowPair(Vector3 hand, Vector3 toward, float damage, float now)
    {
        if (_count != 0 || InHand == 0)
        {
            return 0;
        }

        Vector3 offset = toward - hand;
        offset.Y = 0f;
        Vector3 aim = Flat(offset);
        if (InHand == 1)
        {
            Launch(hand, aim, damage);
            return 1;
        }

        float spread = PairHalfAngle(offset.Length());
        var pair = _splitter.LaunchPair();
        Launch(hand, Turn(aim, -spread), damage, pair.IsHeavy, pair.Multiplier);
        Launch(hand, Turn(aim, spread), damage, pair.IsHeavy, pair.Multiplier);
        return 2;
    }

    /// <summary>
    /// Flies every axe one step. An out step is traced against cover with
    /// <paramref name="traceCover"/> and turns where it meets it; the way back is never traced,
    /// so an axe always comes home (BT-02). A null trace means the arena has no cover.
    /// </summary>
    public void Tick(float dt, float now, Vector3 hand, PlayerCombat player, EnemySystem enemies,
        Func<Vector3, Vector3, Vector3?> traceCover)
    {
        if (!(dt > 0f))
        {
            return;
        }

        float speed = _weapon.AxeSpeed * PaceFactor;
        for (int i = 0; i < _count;)
        {
            float remaining = dt;
            if (_axes[i].Pass == AxePass.Out)
            {
                remaining = FlyOut(i, speed, dt, now, hand, player, enemies, traceCover);
            }

            if (_axes[i].Pass == AxePass.Hover)
            {
                remaining = Hover(i, remaining, now, hand, player, enemies);
            }

            Axe axe = _axes[i];
            if (axe.Pass == AxePass.Back && remaining > 0f)
            {
                Vector3 end = MoveTowards(axe.Position, hand, speed * remaining);
                Sweep(i, axe, end, now, hand, player, enemies);
                if (Vector3.DistanceSquared(end, hand) <= CatchRadius * CatchRadius)
                {
                    Remove(i);
                    _events.Publish(new AxeCaught(axe.Id));
                    continue;
                }

                _axes[i] = axe.At(AxePass.Back, end, axe.TurnPoint);
            }

            i++;
        }
    }

    public void Clear()
    {
        _whirl?.Clear();
        Recall();
        _splitter.Clear();
    }

    /// <summary>Abandon current flights silently, retaining progress toward the next heavy pair.</summary>
    public void Recall()
    {
        _count = 0;
    }

    internal void ReserveForWhirl(WhirlingAxesHandler owner)
    {
        _whirl = owner;
        int recalled = _count;
        Recall();
        // Recall drops the live span. The reserved hands prevent reusing its slots while
        // we retire only the IDs that still had a view, without running a catch sweep.
        for (int i = 0; i < recalled; i++)
        {
            _events.Publish(new AxeCaught(_axes[i].Id));
        }
    }

    internal void ReleaseWhirl() => _whirl = null;

    private static Vector3 MoveTowards(Vector3 from, Vector3 goal, float step)
    {
        Vector3 offset = goal - from;
        float distance = offset.Length();
        return distance <= step ? goal : from + (offset * (step / distance));
    }

    private float FlyOut(int slot, float speed, float dt, float now, Vector3 hand, PlayerCombat player,
        EnemySystem enemies, Func<Vector3, Vector3, Vector3?> traceCover)
    {
        Axe axe = _axes[slot];
        Vector3 end = MoveTowards(axe.Position, axe.TurnPoint, speed * dt);
        Vector3? cover = traceCover?.Invoke(axe.Position, end);
        end = cover ?? end;
        Sweep(slot, axe, end, now, hand, player, enemies);
        if (!cover.HasValue && end != axe.TurnPoint)
        {
            _axes[slot] = axe.At(AxePass.Out, end, axe.TurnPoint);
            return 0f;
        }

        bool hovering = _hovers[slot].PulsesLeft > 0;
        _axes[slot] = axe.At(hovering ? AxePass.Hover : AxePass.Back, end, end);
        _hitCounts[slot] = 0;
        _events.Publish(new AxeTurned(axe.Id, end));

        // Credit only the time past the actual contact. Without hover, return starts next tick as before.
        return hovering ? MathF.Max(0f, dt - (Vector3.Distance(axe.Position, end) / speed)) : 0f;
    }

    private float Hover(int slot, float dt, float now, Vector3 hand, PlayerCombat player, EnemySystem enemies)
    {
        Axe axe = _axes[slot];
        ref HoverState hover = ref _hovers[slot];
        hover.Remaining -= dt;
        // Count deadlines back from the final pulse at zero, even when one tick crosses both.
        while (hover.PulsesLeft > 0 && hover.Remaining <= ((hover.PulsesLeft - 1) * hover.Interval) + TimeTolerance)
        {
            Pulse(axe, now, hand, player, enemies);
            hover.PulsesLeft--;
        }

        if (hover.PulsesLeft > 0)
        {
            return 0f;
        }

        _axes[slot] = axe.At(AxePass.Back, axe.Position, axe.TurnPoint);
        _events.Publish(new AxeHoverEnded(axe.Id));
        return hover.Remaining < -TimeTolerance ? (float)-hover.Remaining : 0f;
    }

    private void Pulse(Axe axe, float now, Vector3 hand, PlayerCombat player, EnemySystem enemies)
    {
        if (!HitResolver.CanDamage(AxeHitKind.Additional, axe.Damage))
        {
            return;
        }

        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (enemy.IsAlive && AxeTargeting.DistanceXZ(axe.TurnPoint, enemy.Position) <= HoverRadius)
            {
                Hit(axe, AxeHitKind.Additional, enemy, now, hand, player, enemies);
            }
        }
    }

    private void Sweep(int slot, Axe axe, Vector3 end, float now, Vector3 hand, PlayerCombat player, EnemySystem enemies)
    {
        AxeHitKind kind = axe.Pass == AxePass.Out ? AxeHitKind.OrdinaryOutbound : AxeHitKind.OrdinaryReturn;
        if (!HitResolver.CanDamage(kind, axe.Damage))
        {
            return;
        }

        var segment = new Vector2(end.X - axe.Position.X, end.Z - axe.Position.Z);
        float lengthSquared = segment.LengthSquared();
        int[] hitIds = _hitIds[slot];

        while (_hitCounts[slot] < hitIds.Length)
        {
            EnemyAgent best = null;
            float bestAlong = float.PositiveInfinity;
            foreach (EnemyAgent enemy in enemies.Registry.Alive)
            {
                if (!enemy.IsAlive || Array.IndexOf(hitIds, enemy.Id, 0, _hitCounts[slot]) >= 0)
                {
                    continue;
                }

                var offset = new Vector2(enemy.Position.X - axe.Position.X, enemy.Position.Z - axe.Position.Z);
                float along = lengthSquared > 0f
                    ? Math.Clamp(Vector2.Dot(offset, segment) / lengthSquared, 0f, 1f)
                    : 0f;
                float reach = _weapon.ShotRadius + enemy.Spec.BodyRadius;
                if (along < bestAlong && Vector2.DistanceSquared(offset, segment * along) <= reach * reach)
                {
                    best = enemy;
                    bestAlong = along;
                }
            }

            if (best == null)
            {
                break;
            }

            hitIds[_hitCounts[slot]++] = best.Id;
            Hit(axe, kind, best, now, hand, player, enemies);
        }
    }

    private void Hit(Axe axe, AxeHitKind kind, EnemyAgent enemy, float now, Vector3 hand,
        PlayerCombat player, EnemySystem enemies)
    {
        float damage = axe.Damage * axe.DamageMultiplier;
        DamageResult result = HitResolver.Resolve(kind, enemy.Id, damage, now, player, enemies);
        if (axe.IsHeavy)
        {
            _splitter.OnHeavyHit(result, enemy, hand, enemies);
        }

        _events.Publish(new AxeHit(axe.Id, enemy.Id, axe.Pass, result.Applied));
    }

    private void Remove(int slot)
    {
        int[] freed = _hitIds[slot];
        _count--;
        for (int i = slot; i < _count; i++)
        {
            _axes[i] = _axes[i + 1];
            _hovers[i] = _hovers[i + 1];
            _hitIds[i] = _hitIds[i + 1];
            _hitCounts[i] = _hitCounts[i + 1];
        }

        _hitIds[_count] = freed;
    }

    private void Launch(Vector3 hand, Vector3 direction, float damage, bool isHeavy = false, float multiplier = 1f)
    {
        Vector3 turnPoint = hand + (direction * MathF.Max(0f, _range.Value));
        int id = ++_nextId;
        _axes[_count] = new Axe(id, AxePass.Out, hand, turnPoint, damage, isHeavy, multiplier);
        _hovers[_count] = new HoverState(_hoverSeconds.Value, _hoverHits.Value);
        _hitCounts[_count] = 0;
        _count++;
        _events.Publish(new AxeThrown(id, hand, turnPoint, isHeavy));
    }

    /// <summary>BT-09a rules 1–2: the pair closes on a target at <paramref name="distance"/>.</summary>
    private static float PairHalfAngle(float distance)
    {
        float widest = PairSpreadDegrees * (MathF.PI / 180f);
        if (!(distance > PairCloseOffset) || float.IsInfinity(distance))
        {
            return widest;
        }

        return MathF.Min(widest, MathF.Asin(PairCloseOffset / distance));
    }

    private static Vector3 Flat(Vector3 direction)
    {
        direction.Y = 0f;
        float distance = direction.Length();
        return distance > 0f ? direction / distance : Vector3.UnitZ;
    }

    private static Vector3 Turn(Vector3 direction, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        return new Vector3((direction.X * cos) + (direction.Z * sin), 0f, (direction.Z * cos) - (direction.X * sin));
    }

    private static int CarryLimit(float carry) => (int)Math.Clamp(carry, 1f, MaxCarry);

    internal void Carry(HeroCarry c) => _splitter.Carry(c);
}
