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

    internal Axe(int id, AxePass pass, Vector3 position, Vector3 turnPoint, float damage)
    {
        Id = id;
        Pass = pass;
        Position = position;
        TurnPoint = turnPoint;
        Damage = damage;
    }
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
    private int _carryLimit;

    public AxeSystem(IDomainEvents events, PlayerStats stats, WeaponSpec weapon, Action<float> onAxeKill = null)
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
        HitResolver = new AxeHitResolver(stats, weapon.MarkSeconds, onAxeKill);
        _carry = stats.AxeCarry;
        _fireRate = stats.Resolve(PlayerStat.FireRate);
        for (int i = 0; i < Capacity; i++)
        {
            _hitIds[i] = new int[weapon.AxeHitsPerPass];
        }

        Clear();
        _carry.Changed += OnCarryChanged;
    }

    public AxeHitResolver HitResolver { get; }
    public int InHand { get; private set; }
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
        int throwing = InHand;
        if (_count != 0 || throwing == 0)
        {
            return 0;
        }

        Vector3 offset = toward - hand;
        offset.Y = 0f;
        Vector3 aim = Flat(offset);
        if (throwing == 1)
        {
            Launch(hand, aim, damage);
            return 1;
        }

        float spread = PairHalfAngle(offset.Length());
        for (int i = 0; i < throwing; i++)
        {
            float angle = -spread + (2f * spread * i / (throwing - 1));
            Launch(hand, Turn(aim, angle), damage);
        }

        return throwing;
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
                remaining = FlyOut(i, speed, dt, now, player, enemies, traceCover);
            }

            if (_axes[i].Pass == AxePass.Hover)
            {
                remaining = Hover(i, remaining, now, player, enemies);
            }

            Axe axe = _axes[i];
            if (axe.Pass == AxePass.Back && remaining > 0f)
            {
                Vector3 end = MoveTowards(axe.Position, hand, speed * remaining);
                Sweep(i, axe, end, now, player, enemies);
                if (Vector3.DistanceSquared(end, hand) <= CatchRadius * CatchRadius)
                {
                    Remove(i);
                    InHand = Math.Min(_carryLimit, InHand + 1);
                    _events.Publish(new AxeCaught(axe.Id));
                    continue;
                }

                _axes[i] = new Axe(axe.Id, AxePass.Back, end, axe.TurnPoint, axe.Damage);
            }

            i++;
        }
    }

    public void Clear()
    {
        _count = 0;
        _carryLimit = CarryLimit(_carry.Value);
        InHand = _carryLimit;
    }

    private static Vector3 MoveTowards(Vector3 from, Vector3 goal, float step)
    {
        Vector3 offset = goal - from;
        float distance = offset.Length();
        return distance <= step ? goal : from + (offset * (step / distance));
    }

    private float FlyOut(int slot, float speed, float dt, float now, PlayerCombat player, EnemySystem enemies,
        Func<Vector3, Vector3, Vector3?> traceCover)
    {
        Axe axe = _axes[slot];
        Vector3 end = MoveTowards(axe.Position, axe.TurnPoint, speed * dt);
        Vector3? cover = traceCover?.Invoke(axe.Position, end);
        end = cover ?? end;
        Sweep(slot, axe, end, now, player, enemies);
        if (!cover.HasValue && end != axe.TurnPoint)
        {
            _axes[slot] = new Axe(axe.Id, AxePass.Out, end, axe.TurnPoint, axe.Damage);
            return 0f;
        }

        bool hovering = _hovers[slot].PulsesLeft > 0;
        _axes[slot] = new Axe(axe.Id, hovering ? AxePass.Hover : AxePass.Back, end, end, axe.Damage);
        _hitCounts[slot] = 0;
        _events.Publish(new AxeTurned(axe.Id, end));

        // Credit only the time past the actual contact. Without hover, return starts next tick as before.
        return hovering ? MathF.Max(0f, dt - (Vector3.Distance(axe.Position, end) / speed)) : 0f;
    }

    private float Hover(int slot, float dt, float now, PlayerCombat player, EnemySystem enemies)
    {
        Axe axe = _axes[slot];
        ref HoverState hover = ref _hovers[slot];
        hover.Remaining -= dt;
        // Count deadlines back from the final pulse at zero, even when one tick crosses both.
        while (hover.PulsesLeft > 0 && hover.Remaining <= ((hover.PulsesLeft - 1) * hover.Interval) + TimeTolerance)
        {
            Pulse(axe, now, player, enemies);
            hover.PulsesLeft--;
        }

        if (hover.PulsesLeft > 0)
        {
            return 0f;
        }

        _axes[slot] = new Axe(axe.Id, AxePass.Back, axe.Position, axe.TurnPoint, axe.Damage);
        _events.Publish(new AxeHoverEnded(axe.Id));
        return hover.Remaining < -TimeTolerance ? (float)-hover.Remaining : 0f;
    }

    private void Pulse(Axe axe, float now, PlayerCombat player, EnemySystem enemies)
    {
        if (!HitResolver.CanDamage(AxeHitKind.Additional, axe.Damage))
        {
            return;
        }

        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (enemy.IsAlive && AxeTargeting.DistanceXZ(axe.TurnPoint, enemy.Position) <= HoverRadius)
            {
                Hit(axe, AxeHitKind.Additional, enemy.Id, now, player, enemies);
            }
        }
    }

    private void Sweep(int slot, Axe axe, Vector3 end, float now, PlayerCombat player, EnemySystem enemies)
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
            int bestId = 0;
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
                    bestId = enemy.Id;
                    bestAlong = along;
                }
            }

            if (bestId == 0)
            {
                break;
            }

            hitIds[_hitCounts[slot]++] = bestId;
            Hit(axe, kind, bestId, now, player, enemies);
        }
    }

    private void Hit(Axe axe, AxeHitKind kind, int enemyId, float now, PlayerCombat player, EnemySystem enemies)
    {
        DamageResult result = HitResolver.Resolve(kind, enemyId, axe.Damage, now, player, enemies);
        _events.Publish(new AxeHit(axe.Id, enemyId, axe.Pass, result.Applied));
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

    private void OnCarryChanged(Stat stat)
    {
        int carry = CarryLimit(stat.Value);
        InHand = Math.Max(0, InHand + carry - _carryLimit);
        _carryLimit = carry;
    }

    private void Launch(Vector3 hand, Vector3 direction, float damage)
    {
        Vector3 turnPoint = hand + (direction * MathF.Max(0f, _range.Value));
        int id = ++_nextId;
        _axes[_count] = new Axe(id, AxePass.Out, hand, turnPoint, damage);
        _hovers[_count] = new HoverState(_hoverSeconds.Value, _hoverHits.Value);
        _hitCounts[_count] = 0;
        _count++;
        InHand--;
        _events.Publish(new AxeThrown(id, hand, turnPoint));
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
}
