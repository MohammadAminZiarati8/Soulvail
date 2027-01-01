using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;

namespace Soulvail.Core.Combat;

/// <summary>One wave's fixed promises, independent of the source rental and of the spawn-ring pool.</summary>
public sealed class ArenaExits
{
    public readonly struct Warning
    {
        public readonly int Wave, Ordinal;
        public readonly Vector3 Centre;
        public readonly float Radius, RawDamage, Factor;
        public readonly double Start, Impact;

        internal Warning(int wave, int ordinal, Vector3 centre, float radius, double start, double impact,
            float rawDamage = 0, float factor = 0)
        {
            Wave = wave;
            Ordinal = ordinal;
            Centre = centre;
            Radius = radius;
            RawDamage = rawDamage;
            Factor = factor;
            Start = start;
            Impact = impact;
        }
    }
    public enum Result { Accepted, Inactive, Invalid, Duplicate, Full, ForcedMotion, GroundAttack, NoWalk, TimingUncertain, LandingUncertain }
    public record struct Cue(Warning Warning, float Progress, bool Burst);

    private readonly Warning[] _slots = new Warning[ArenaRules.BlastLimit];
    private readonly Warning[] _impacts = new Warning[ArenaRules.BlastLimit];
    private readonly IDomainEvents _events;
    private int _dueCount;
    private bool _changed;
    private float _pendingStep;
    private Passage _passage;
    private ArenaWalk _fallback;
    private Passage _fallbackPassage;
    private Result _fallbackResult;

    // A prior dash or leap may cross the origin after the player has left. Only use
    // its locked line when the body can travel without a collision or slide.
    private readonly struct Passage
    {
        internal readonly int Owner;
        internal readonly Vector3 Start, End;
        internal readonly float Radius;

        internal Passage(EnemyAgent actor, float radius, Vector2 axis, float length)
        {
            Owner = actor.Id;
            Radius = radius;
            Start = new Vector3(actor.Position.X, 0, actor.Position.Z);
            End = Start + new Vector3(axis.X, 0, axis.Y) * length;
        }

        internal bool Blocks(Vector3 point, float radius) =>
            Owner != 0 && ArenaStrike.Intersects(Start, End, point, Radius + radius);
    }
    private ArenaWalk? _contact;
    public Result Protection { get; private set; } = Result.Inactive;
    private const int Headings = 16;
    private const int Straight = 2 * Headings;
    private const int TurnHeadings = Headings / 2;
    private const int LastCandidate = Straight + TurnHeadings * TurnHeadings;
    // SnapshotBuilder clamps a live step to 50 ms.
    internal const double StepAllowance = .05f;
    private bool _checkingLanes;
    private bool _retryOpening;
    private double _searchedAt;

    // No minimum frame duration. An addition rounded up by half an ulp
    // can advance twice as far as the addend. Include rounding of 1.5f*dt.
    internal static double EarliestPose(double delay, double lead) =>
        Math.Max(0, Math.Max(delay / 3.000001, delay - lead) - StepAllowance);

    // At most a third of a step can be guaranteed when the outer lower
    // clamp rounds down (1.5 ulps can round to one). If even the smallest
    // measured half step can round away, allow a stall through the deadline.
    internal static double LatestPose(float now, double delay)
    {
        const float halfStep = .5f / 240;
        float horizon = (float)(now + delay);
        return horizon + halfStep == horizon || horizon - halfStep == horizon
            ? double.PositiveInfinity : delay * 3 + StepAllowance;
    }
    private ulong _used;
    private double _now;
    public int Count { get; private set; }
    public ArenaWalk Walk { get; private set; }
    public int Candidates { get; private set; }
    public ReadOnlySpan<Warning> Active => _slots.AsSpan(0, Count);

    internal ArenaExits(IDomainEvents events) => _events = events;

    internal void Clear()
    {
        Due = null;
        _contact = null;
        Array.Clear(_impacts, 0, _dueCount);
        _dueCount = 0;
        _changed = false;
        _checkingLanes = false;
        _retryOpening = false;
        _fallback = default;
        _fallbackPassage = default;
        Protection = Result.Inactive;
        Array.Clear(_slots, 0, Count);
        Count = Candidates = 0;
        _passage = default;
        _used = 0;
        Walk = default;
        _now = 0;
    }

    // Inclusive, stable (deadline, ordinal) order, including a tick spanning both.
    // The consumer gets a copy even if the body and its binding have long gone.
    internal Action<Warning> Due { get; set; }
    internal void Advance(double waveSeconds)
    {
        _contact = null;
        _now = waveSeconds;
        while (Count > 0 && _slots[0].Impact <= waveSeconds)
        {
            Warning due = _slots[0];
            if (--Count > 0)
            {
                _slots[0] = _slots[1];
                if (Walk.Until <= waveSeconds)
                    Walk = default;
            }
            else
            {
                Walk = default;
                Protection = Result.Inactive;
            }
            _slots[Count] = default;
            if (due.Factor > 0)
                _impacts[_dueCount++] = due;
            Due?.Invoke(due);
        }
        foreach (ref readonly var w in Active)
            if (w.Factor > 0)
                _events.Publish(new Cue(w, (float)((_now - w.Start) / (w.Impact - w.Start)), false));
    }

    // Unlike a controlled trial, an actual death commits before route search.
    // The validated plan caps the entire wave at two, even across repairs.
    internal void Promise(in EnemyDeath death, ArenaPlan.Explosive effect)
    {
        ulong bit = 1UL << (death.Ordinal - 1);
        if ((_used & bit) != 0)
            return;
        if (Count == _slots.Length || !effect.ValidGeometry || !Finite(death.Position) ||
            !(effect.BaseDamage > 0 && effect.BaseDamage <= 1.5f) ||
            !float.IsFinite(death.RawContactDamage * effect.BaseDamage) || death.RawContactDamage < 0)
            throw new InvalidOperationException("Invalid Explosive death or wave capacity.");
        var warning = new Warning(death.Wave, death.Ordinal, death.Position, effect.RadiusMetres,
            _now, _now + effect.WarningSeconds, death.RawContactDamage, effect.BaseDamage);
        _used |= bit;
        Insert(warning);
        _changed = true;
        _retryOpening = true;
        _events.Publish(new Cue(warning, 0, false));
    }

    private void Insert(Warning warning)
    {
        if (Count == 1 && Earlier(warning, _slots[0]))
            (warning, _slots[0]) = (_slots[0], warning);
        _slots[Count++] = warning;
    }

    private static bool Earlier(in Warning a, in Warning b) =>
        a.Impact < b.Impact || a.Impact == b.Impact && a.Ordinal < b.Ordinal;

    // Batch simultaneous deaths. Keep any earlier corridor on failure, never
    // move a centre, reset a clock or withdraw either promise.
    internal void Protect(RunState state, WorldSnapshot world, ArenaSpawns spawns,
        ArenaBalance.EffectValues settings, bool groundAttack, float pendingStep = 0, bool lostBody = false)
    {
        if (_passage.Owner != 0 && (!Protected ||
            !state.Enemies.Registry.TryGet(_passage.Owner, out var owner) || !owner.IsAlive ||
            owner.Behaviour is not (LungerBehaviour { State: LungerState.Windup or LungerState.Dash } or
                ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air })))
            _passage = default;
        // One new opportunity on a changed physical fact, never a polling
        // search. Use the original clocks, even when control returns late.
        if (!_changed && _retryOpening && Count > 0 && (Protection == Result.ForcedMotion
            ? !Forced(state) : !_checkingLanes && _now > _searchedAt &&
                (lostBody || pendingStep == 0 && StrikeFinished(state))))
        {
            _changed = true;
            _retryOpening = false;
        }
        if (!_changed)
            return;
        _changed = false;
        if (Count == 0)
            return;
        ref readonly var a = ref _slots[0];
        ref readonly var b = ref _slots[Count - 1];
        // In the poison pass the actors' timers still owe this tick.
        // Controlled trials and post-drain checks start after it.
        _pendingStep = pendingStep;
        _searchedAt = _now;
        Protection = groundAttack ? Result.GroundAttack :
            Search(state, world, spawns, settings, a, b, Math.Max(a.Start, b.Start));
        _pendingStep = 0;
        // Keep a provisional route open when just one prior attack is
        // unresolved. Never replace a live walk or pass controlled admission.
        if (Protection == Result.NoWalk && !Protected && _fallback.Until > _now)
        {
            Walk = _fallback;
            _passage = _fallbackPassage;
            Protection = _fallbackResult;
            _checkingLanes = Protection == Result.TimingUncertain;
        }
        _retryOpening &= Protection is Result.ForcedMotion or Result.NoWalk or Result.LandingUncertain;
    }

    private static bool Forced(RunState state) => state.Motor.Forced ||
        state.Combat.Charge.IsActive || state.Pets?.Ride?.Dashing == true;

    // These are the single post-contact states, observed after decisions.
    // Reconsider the remaining time without credit for any damage or immunity.
    private static bool StrikeFinished(RunState state)
    {
        foreach (var actor in state.Enemies.Registry.Alive)
            if (actor.IsAlive && actor.Behaviour is ChaserBehaviour { State: ChaserState.Strike or ChaserState.Land } or
                BulwarkBehaviour { State: BulwarkState.Bash })
                return true;
        return false;
    }

    // After clock advance but BEFORE LaneSystem.Tick. Once the remaining
    // walk (including the ingested pose) clears every pending strip, the
    // release time cannot matter. A risky release must never turn into a
    // pass just because the spent lane disappeared on the next tick.
    internal void CheckPendingLanes(LaneSystem lanes, float stateTime)
    {
        if (!_checkingLanes || !Protected)
            return;
        if (lanes.PendingCrossing(Walk, stateTime, _now - StepAllowance, out bool firing))
        {
            if (firing)
                _checkingLanes = false;
            return;
        }
        if (Protection == Result.TimingUncertain)
            Protection = Result.Accepted;
        else if (Protection == Result.NoWalk && _retryOpening)
        {
            // A provisional A stayed in force when B arrived. Retry their
            // joint extension now that the earlier lane can no longer bite.
            _changed = true;
            _retryOpening = false;
        }
        _checkingLanes = false;
    }

    // Drain after objective credit, before the normal death check. Completion
    // and an already lethal hostile hit cancel even a same-step deadline.
    internal void Resolve(RunState state, bool completed)
    {
        _contact = null;
        for (int i = 0; i < _dueCount; i++)
        {
            var w = _impacts[i];
            _impacts[i] = default;
            if (completed || state.Combat.IsDead)
                continue;
            _events.Publish(new Cue(w, 1, true));
            Vector3 p = state.PlayerPosition;
            double x = (double)p.X - w.Centre.X, z = (double)p.Z - w.Centre.Z;
            if (Finite(p) && x * x + z * z <= (double)w.Radius * w.Radius)
                state.Combat.ApplyDamage(w.RawDamage * w.Factor, state.Time);
        }
        _dueCount = 0;
    }

    private static bool Finite(Vector3 point) =>
        float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    private static bool Inside(Vector3 point, float margin = 0) =>
        Math.Max(Math.Abs(point.X), Math.Abs(point.Z)) <= 18 - ArenaSpawns.PlayerRadius - margin;

    private static bool Cleared(in ArenaWalk walk, in Warning circle)
    {
        // A rounded diagonal must never buy extra distance at a grazing impact.
        double reach = (double)circle.Radius + ArenaSpawns.PlayerRadius + walk.Margin;
        return Distance(walk.Start, circle.Centre) + walk.LengthAt(circle.Impact) > reach &&
            Distance(walk.At(circle.Impact), circle.Centre) > reach;
    }

    private static double Distance(Vector3 a, Vector3 b)
    {
        double x = (double)a.X - b.X, z = (double)a.Z - b.Z;
        return Math.Sqrt(x * x + z * z);
    }

    // Called at the ingested pose. No mutation of promises on a failed trial.
    internal Result Reserve(RunState state, WorldSnapshot world, ArenaSpawns spawns,
        ArenaBalance.EffectValues settings, int ordinal, Vector3 centre, ArenaPlan.Explosive effect)
    {
        if (ordinal is < 1 or > ArenaPlan.MaxArrivals || !Finite(centre) ||
            Math.Abs(centre.X) > 18 || Math.Abs(centre.Z) > 18 ||
            !effect.ValidGeometry)
            return Result.Invalid;
        ulong bit = 1UL << (ordinal - 1);
        if ((_used & bit) != 0)
            return Result.Duplicate;
        if (Count == _slots.Length)
            return Result.Full;
        var a = new Warning(state.ArenaWave, ordinal, centre, effect.RadiusMetres, _now, _now + effect.WarningSeconds);
        var b = Count == 0 ? a : _slots[0];
        var result = Earlier(b, a) ? Search(state, world, spawns, settings, b, a, _now)
            : Search(state, world, spawns, settings, a, b, _now);
        if (result == Result.Accepted)
        {
            _used |= bit;
            Insert(a);
            Protection = result;
        }
        return result;
    }

    private Result Search(RunState state, WorldSnapshot world, ArenaSpawns spawns,
        ArenaBalance.EffectValues settings, in Warning a, in Warning b, double latest)
    {
        _fallback = default;
        Candidates = 0;
        var motor = state.Motor;
        Vector3 start = state.PlayerPosition;
        if (!Finite(start) || !Inside(start) || world.ClearApproach == null || world.PlayerPosition != start ||
            !double.IsFinite(_now) || !float.IsFinite(motor.Speed.Value) || !Finite(motor.Velocity))
            return Result.Invalid;
        if (Forced(state))
            return Result.ForcedMotion;
        start.Y = 0;
        float speed = state.Combat.IsHeld ? 0 :
            Math.Max(0, Math.Min(settings.BlastWalkMetresPerSecond, Math.Min(motor.Speed.Value, motor.Speed.WithoutBonuses())));
        float current = motor.WalkVelocity.Length();
        bool moving = current > 0;
        double react = Math.Max(_now, latest + settings.BlastReactionSeconds);
        if (motor.IsHeld)
            react = Math.Max(react, _now + motor.HoldRemaining + StepAllowance);
        if (!float.IsFinite(speed) || !float.IsFinite(current) || moving && speed == 0 ||
            !world.ClearApproach(start, start, ArenaSpawns.PlayerRadius))
            return Result.NoWalk;

        // Only unchanged input can spend a departure already reserved for A.
        bool continuation = !moving && Walk.Depart >= _now && Walk.Start == start &&
            Walk.Speed > 0 && Walk.Speed <= speed && !motor.IsHeld && Walk.Until > _now && Walk.Depart < react;
        if (continuation && TryWalk(new ArenaWalk(start, Walk.Heading, default, Walk.Speed, Walk.Depart,
            b.Impact, b.Impact, motor, false, Walk.Depart), a, b, state, world, spawns))
            return Result.Accepted;

        // Existing velocity persists through reaction. Surplus native speed
        // never earns clearance. Cover its possible extra travel through stopping.
        float pace = Math.Min(current, speed);
        Vector3 heading = moving ? motor.WalkVelocity / current : default;
        // B can arrive while following A's direct reversal. Keep the same
        // stick change, even part way through braking or accelerating back.
        // Rebase at the ingested pose and recheck both original deadlines.
        if (Protected && Walk.Reversing && Walk.Until == a.Impact && !motor.IsHeld &&
            Walk.Speed == speed && Walk.Margin == 0 && current <= speed && speed > 0)
        {
            double change = Math.Max(_now, Walk.Response);
            if (change < react && moving && heading == -Walk.Heading &&
                TryWalk(new ArenaWalk(start, Walk.Heading, default, speed, _now, b.Impact, b.Impact,
                    motor, true, change, motor.WalkVelocity, true), a, b, state, world, spawns))
                return Result.Accepted;
            if (change == _now && current < speed && (!moving || heading == Walk.Heading) &&
                TryWalk(new ArenaWalk(start, Walk.Heading, default, speed, _now, b.Impact, b.Impact,
                    motor, false, _now, accelerating: current), a, b, state, world, spawns))
                return Result.Accepted;
        }
        float extra = current > pace ? (float)((current - pace) * (react - _now +
            current / speed * Math.Max(motor.AccelerationSeconds, motor.BrakingSeconds))) : 0;
        var coast = new ArenaWalk(start, heading, default, pace, _now, b.Impact, b.Impact, motor, moving, react, margin: extra);
        if (TryWalk(coast, a, b, state, world, spawns))
            return Result.Accepted;
        if (speed == 0 || react >= b.Impact)
            return Result.NoWalk;

        if (moving)
        {
            // Keep the original deadline pivot for an unchanged moving start.
            if (a.Impact < b.Impact && a.Impact >= react + motor.BrakingSeconds)
                for (int i = 0; i < TurnHeadings; i++)
                    if (TryWalk(new ArenaWalk(start, heading, Heading(i * 2), pace, _now, a.Impact, b.Impact,
                        motor, true, react, margin: extra), a, b, state, world, spawns))
                        return Result.Accepted;
            // Direct opposite input reverses faster than releasing to brake.
            if (TryWalk(new ArenaWalk(start, -heading, default, speed, _now, b.Impact, b.Impact,
                motor, true, react, heading * pace, true, extra), a, b, state, world, spawns))
                return Result.Accepted;
        }

        if (!moving && state.Arena.Lanes.ActiveCount > 0)
        {
            Vector2 axis = state.Arena.Lanes.DirectionAt(0);
            var side = new Vector3(axis.Y, 0, -axis.X);
            if (TryWalk(new ArenaWalk(start, side, default, speed, react, b.Impact, b.Impact,
                motor, false, react), a, b, state, world, spawns))
                return Result.Accepted;
        }

        // Prefer a perpendicular flank when the occupied approach is in melee.
        if (!moving && a.Ordinal == b.Ordinal && a.Centre != start)
        {
            Vector3 flank = new(a.Centre.Z - start.Z, 0, start.X - a.Centre.X);
            if (flank.LengthSquared() > 0 && InMelee(state, start) &&
                TryWalk(new ArenaWalk(start, Vector3.Normalize(flank), default, speed, react, b.Impact,
                    b.Impact, motor, false, react), a, b, state, world, spawns))
                return Result.Accepted;
        }

        // Try full and partial stick, then a stop at the earlier deadline.
        // Moving starts brake after reaction before taking a different heading.
        for (int i = 0; i < LastCandidate; i++)
        {
            bool turn = i >= Straight;
            if (turn && (a.Impact == b.Impact || a.Impact < react + motor.BrakingSeconds))
                break;
            int pair = i - Straight;
            Vector3 first = turn ? Heading(pair / TurnHeadings * 2) : Heading(i % Headings);
            Vector3 second = turn ? Heading(pair % TurnHeadings * 2) : default;
            float target = i is >= Headings and < Straight ? speed * .5f : speed;
            var walk = new ArenaWalk(start, first, second, target, moving ? _now : react,
                turn ? a.Impact : b.Impact, b.Impact, motor, moving, react, heading * pace, margin: extra);
            if (TryWalk(walk, a, b, state, world, spawns))
                return Result.Accepted;
        }
        // The fixed headings can straddle the only gap in a crowd.
        if (ThroughGap(start, speed, react, state, world, spawns, a, b, heading * pace, extra))
            return Result.Accepted;
        // A bounded miss is inconclusive. The last successful walk stays live.
        return Result.NoWalk;
    }

    // One full-speed ray in each angular interval between body silhouettes.
    // The inflated discs are static for admission. All existing clearance,
    // timing and attack checks still apply to the actual finite segment.
    private bool ThroughGap(Vector3 start, float speed, double depart, RunState state,
        WorldSnapshot world, ArenaSpawns spawns, in Warning a, in Warning b, Vector3 incoming, float margin)
    {
        bool moving = incoming != default;
        double launch = moving ? _now : depart;
        Vector3 origin = start;
        if (moving)
        {
            var brake = new ArenaWalk(start, default, default, speed, launch, b.Impact, b.Impact,
                state.Motor, true, depart, incoming, margin: margin);
            origin = brake.Bend;
            if (!brake.Fits || !Inside(origin, margin))
                return false;
        }
        Span<float> edges = stackalloc float[2 * ArenaRules.BodyLimit];
        int count = 0;
        double reach = speed * (b.Impact - depart);
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            float radius = actor.Spec.BodyRadius * 1.1f + actor.RemainingShove + ArenaSpawns.PlayerRadius + margin;
            double distance = Distance(actor.Position, origin);
            if (distance > reach + radius)
                continue;
            if (!(distance > radius) || count == edges.Length)
                return false;
            float angle = MathF.Atan2(actor.Position.Z - origin.Z, actor.Position.X - origin.X);
            float half = MathF.Asin((float)(radius / distance));
            InsertAngle(edges, count++, angle - half);
            InsertAngle(edges, count++, angle + half);
        }
        for (int i = 0; i < count; i++)
        {
            float end = i + 1 == count ? edges[0] + 2 * MathF.PI : edges[i + 1];
            if (end <= edges[i])
                continue;
            float mid = (edges[i] + end) * .5f;
            var direction = new Vector3(MathF.Cos(mid), 0, MathF.Sin(mid));
            var walk = new ArenaWalk(start, direction, default, speed, launch, b.Impact, b.Impact,
                state.Motor, moving, depart, incoming, margin: margin);
            if (TryWalk(walk, a, b, state, world, spawns))
                return true;
        }
        return false;
    }

    private static void InsertAngle(Span<float> edges, int index, float angle)
    {
        if (angle < 0)
            angle += 2 * MathF.PI;
        while (index > 0 && edges[index - 1] > angle)
        {
            edges[index] = edges[index - 1];
            index--;
        }
        edges[index] = angle;
    }

    private bool TryWalk(in ArenaWalk walk, in Warning a, in Warning b, RunState state,
        WorldSnapshot world, ArenaSpawns spawns)
    {
        Candidates++;
        if (!walk.Fits || !Cleared(walk, a) || !Cleared(walk, b) ||
            !Clear(walk, state, world, spawns, out var passage, out var uncertain))
            return false;
        if (uncertain != Result.Accepted)
        {
            _fallback = walk;
            _fallbackPassage = passage;
            _fallbackResult = uncertain;
            return false;
        }
        _passage = passage;
        _checkingLanes = false;
        Walk = walk;
        return true;
    }

    private static bool InMelee(RunState state, Vector3 start)
    {
        foreach (var actor in state.Enemies.Registry.Alive)
            if (actor.IsAlive && actor.Behaviour is ChaserBehaviour { State: ChaserState.Windup } &&
                Distance(actor.Position, start) <= actor.Spec.Reach)
                return true;
        return false;
    }

    private static Vector3 Heading(int i)
    {
        // Exact axes avoid platform-dependent tiny components at a wall.
        if ((i & 3) == 0)
            return i switch { 0 => Vector3.UnitX, 4 => Vector3.UnitZ, 8 => -Vector3.UnitX, _ => -Vector3.UnitZ };
        float angle = i * (MathF.PI / 8);
        return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
    }

    internal bool Clear(in ArenaWalk walk, RunState state, WorldSnapshot world, ArenaSpawns spawns) =>
        Clear(walk, state, world, spawns, out _, out var uncertain) && uncertain == Result.Accepted;

    private bool Clear(in ArenaWalk walk, RunState state, WorldSnapshot world, ArenaSpawns spawns,
        out Passage passage, out Result uncertain)
    {
        passage = default;
        uncertain = Result.Accepted;
        float radius = ArenaSpawns.PlayerRadius + walk.Margin;
        double lead = state.Arena.ClockLead(state.Time, walk.Until - _now);
        // A faster axial approach cannot travel past the same flat wall.
        // Test the actual radius at that bend. Keep the extra clearance
        // on timed occupancy, the return leg and both blast checks.
        float approachMargin = walk.AtWall ? 0 : walk.Margin;
        if (!Inside(walk.End, walk.Margin) || !Inside(walk.Turn, walk.Margin) ||
            !Inside(walk.Bend, approachMargin) || spawns.Blocks(walk) ||
            state.Projectiles.ThreatensWalk(walk, state.Time, _now, lead))
            return false;
        var lanes = state.Arena.Lanes;
        if (lanes.ActiveCount > 0 && lanes.ThreatensWalk(walk, state.Time, _now, lead))
        {
            if (_fallback.Until > _now && _fallbackResult == Result.TimingUncertain ||
                Protected || lanes.ThreatensWalk(walk, state.Time, _now, 0))
                return false;
            uncertain = Result.TimingUncertain;
        }
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            if (!Finite(actor.Position) || !Finite(actor.Velocity) ||
                !(actor.RemainingShove >= 0) ||
                actor.PendingBoltLanding is Vector3 bolt && walk.Blocks(bolt, actor.Spec.Shine.BoltRadius) ||
                Committed(walk, actor, ref passage, ref uncertain))
                return false;
        }
        if (passage.Owner != 0)
        {
            if (!Inside(passage.End) || spawns.BlocksPassage(passage.Start, passage.End, passage.Radius))
                return false;
            foreach (var actor in state.Enemies.Registry.Alive)
            {
                if (!actor.IsAlive || actor.Id == passage.Owner)
                    continue;
                float travel = actor.Behaviour switch
                {
                    ChaserBehaviour { State: ChaserState.Air } leap => leap.FlightSpan,
                    ChaserBehaviour { State: ChaserState.Crouch } leap => (float)Distance(actor.Position, leap.LeapTarget) + actor.RemainingShove,
                    LungerBehaviour { State: LungerState.Dash } dash => dash.DashSpan,
                    LungerBehaviour { State: LungerState.Windup } => actor.Spec.Lunge.Length,
                    _ => 0
                };
                if (passage.Blocks(actor.Position, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove + travel))
                    return false;
            }
            if (!world.ClearApproach(passage.End, passage.Start, passage.Radius))
                return false;
        }
        return (walk.Bend == walk.Start || world.ClearApproach(walk.Bend, walk.Start, ArenaSpawns.PlayerRadius + approachMargin)) &&
            (walk.Turn == walk.Bend || world.ClearApproach(walk.Turn, walk.Bend, radius)) &&
            (walk.End == walk.Turn || world.ClearApproach(walk.End, walk.Turn, radius));
    }

    // A failed extension changes Protection (the joint result), never this live reservation.
    internal bool Protected => Count > 0 && Walk.Until > _now;

    // Cover a lethal arrow in the later projectile pass and a pending lethal
    // poison pulse. Only the reaction point is known before the actual death.
    internal void GuardContact(RunState state)
    {
        float seconds = state.Projectiles.IncomingLethalContact(state.Time, state.Enemies, state.PlayerPosition);
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive || !actor.Poison.NextPulseThreatens(actor.Health.Current) ||
                actor.ArenaBinding?.Modifier?.Effect is not ArenaPlan.Explosive effect)
                continue;
            if (Distance(actor.Position, state.PlayerPosition) <= effect.RadiusMetres + ArenaSpawns.PlayerRadius)
                seconds = Math.Max(seconds, effect.WarningSeconds);
        }
        if (seconds > 0)
            _contact = new ArenaWalk(new Vector3(state.PlayerPosition.X, 0, state.PlayerPosition.Z), default, default, 0, _now,
                _now + seconds, _now + seconds, state.Motor, false);
    }

    public bool Blocks(Vector3 position, float bodyRadius) =>
        Protected && (Walk.Blocks(position, bodyRadius) || _passage.Blocks(position, bodyRadius)) ||
        _contact?.Blocks(position, bodyRadius) == true;

    internal bool Allows(EnemyAgent actor, float step = 0) =>
        (!Protected || !Conflicts(Walk, actor, true, step)) &&
        (_contact is not { } contact || !Conflicts(contact, actor, true, step));

    // A movement bound also covers a slide against another controller.
    // TickCrouch emits the first committed flight step before its queued
    // transition to Air completes. Other crouch intents only stand.
    internal bool CanMove(EnemyAgent actor, float distance) =>
        actor.Behaviour is ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air } or LungerBehaviour { State: LungerState.Dash } ||
        !Protected || !Conflicts(Walk, actor, false, distance);

    internal bool CanShove(EnemyAgent actor, float distance) =>
        !Protected || actor.Id != _passage.Owner && !Conflicts(Walk, actor, false, distance);

    // Prior tells are immutable. Test their own shape and earliest possible
    // contact independently of the body. Stuns may defer a strike, so keep its
    // envelope through the end unless the entire hit is inside fixed reaction.
    private bool Committed(in ArenaWalk walk, EnemyAgent actor, ref Passage passage, ref Result uncertain)
    {
        var spec = actor.Spec;
        var at = actor.Position;
        float shove = actor.RemainingShove;
        float body = spec.BodyRadius * 1.1f + shove;
        if (walk.Blocks(at, body))
            return true;
        double timer = Math.Max(0, spec.WindupTime - actor.Blackboard.StateTimer - _pendingStep);
        double earliest = _now + timer;
        bool fixedHit = shove == 0 && !actor.CrowdControl.IsStunned &&
            walk.FixedThrough(earliest + StepAllowance);
        Vector2 offset = new(walk.Start.X - at.X, walk.Start.Z - at.Z);
        const float pad = ArenaSpawns.PlayerRadius;
        switch (actor.Behaviour)
        {
            case ChaserBehaviour { State: ChaserState.Windup } chaser:
                if (!chaser.AimedAtHero)
                    return false;
                if (spec.Skitter is { } strip)
                {
                    Vector2 axis = chaser.LockedFacing;
                    if (axis == default)
                        return walk.Blocks(at, shove);
                    if (fixedHit && LaneSystem.Contains(at, axis, strip.ZoneLength, strip.ZoneHalfWidth, walk.Start))
                        return false;
                    return walk.Crosses(at - new Vector3(axis.X, 0, axis.Y) * shove, axis,
                        strip.ZoneLength + 2 * shove, strip.ZoneHalfWidth + shove, earliest, walk.Until);
                }
                if (fixedHit && offset.Length() <= spec.Reach)
                    return false;
                return walk.Intersects(at, spec.Reach + shove + pad, earliest, walk.Until);
            case BulwarkBehaviour { State: BulwarkState.Windup } guard:
                if (!guard.AimedAtHero || fixedHit && guard.BashCovers(offset))
                    return false;
                return walk.Intersects(at, spec.Reach + shove + pad, earliest, walk.Until);
            case ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air } leaper:
                // Root, stun or the absolute air deadline can end flight short.
                // Cover ALL landing points, not just the marker. In air the
                // original direction persists even after earlier displacement.
                bool air = leaper.State == ChaserState.Air;
                Vector2 target = new(leaper.LeapTarget.X - at.X, leaper.LeapTarget.Z - at.Z);
                float range = air ? leaper.FlightSpan : target.Length();
                float sweep = leaper.AimedAtHero ? Math.Max(body, spec.Leap.Radius) : body;
                if (!walk.Intersects(at, range + sweep + pad + 2 * shove, _now, walk.Until))
                    return false;
                Vector2 bearing = air ? leaper.FlightDirection : range > 0 ? target / range : default;
                if (LockPassage(walk, actor, bearing, range, body, sweep, _now, ref passage))
                    return false;
                // A locked landing may cover the origin before we can
                // certify its damage clearance. Still defend an outgoing
                // blast walk if the body itself can pass. Cover the initial
                // part of flight from takeoff (including Fly on entry), then
                // the entire line. Keep the landing explicitly unresolved.
                if (air || Protected || uncertain != Result.Accepted || _fallback.Until > _now ||
                    !leaper.AimedAtHero || walk.Heading == default ||
                    Vector2.Dot(new Vector2(walk.Heading.X, walk.Heading.Z), bearing) <= 0)
                    return true;
                double launch = _now + Math.Max(0, spec.Leap.CrouchSeconds - actor.Blackboard.StateTimer - _pendingStep);
                const float fraction = .65f;
                double split = launch + spec.Leap.AirSeconds * fraction - StepAllowance;
                if (walk.Intersects(at, range * fraction + body + pad, _now, split) ||
                    !LockPassage(walk, actor, bearing, range, body, body, split, ref passage))
                    return true;
                uncertain = Result.LandingUncertain;
                return false;
            case LungerBehaviour { State: LungerState.Windup or LungerState.Dash } lunge:
                // Lane damage belongs to LaneSystem. Dash travel stays committed
                // even if the lane is already spent or its owner targeted a pet.
                double dash = lunge.State == LungerState.Dash || spec.Sidewinder != null ? _now : earliest;
                float length = lunge.State == LungerState.Dash ? lunge.DashSpan : spec.Lunge.Length;
                if (!walk.Intersects(at, length + body + pad, dash, walk.Until))
                    return false;
                return !LockPassage(walk, actor, actor.Blackboard.LungeDirection, length, body, body, dash, ref passage);
            case SpitterBehaviour { State: SpitterState.Aim } spit:
                if (spit.AimedAtPet)
                    return false;
                var shot = spec.Projectile;
                // Even if release tracks the fastest permitted approach, a
                // farther aim cannot land sooner by waiting (flight is faster).
                double remaining = walk.Until - earliest;
                if (remaining < 0)
                    return false;
                double scatter = (spec.Slinger?.MaxLead ?? 0) + (shot.Count - 1) * shot.Spread * .5;
                double distance = Distance(at, walk.At(earliest)) - scatter - shove - walk.Margin;
                if (shot.Speed * 1.5 >= walk.Speed && distance > remaining * 1.5 * shot.Speed)
                    return false;
                return walk.Intersects(at, (float)(remaining * 1.5 * shot.Speed) + shot.Radius + shove + pad,
                    earliest, walk.Until);
        }
        return false;
    }

    // A clear, protected straight passage rules out a slide. Include the
    // body's end caps too, unlike the rectangular bite of a lane.
    private static bool LockPassage(in ArenaWalk walk, EnemyAgent actor, Vector2 axis, float length,
        float body, float sweep, double from, ref Passage passage)
    {
        if (actor.RemainingShove != 0 || passage.Owner != 0 || axis == default || !(length > 0))
            return false;
        var path = new Passage(actor, body, axis, length);
        if (path.Start == path.End || walk.Crosses(path.Start, axis, length, sweep, from, walk.Until) ||
            walk.Intersects(path.Start, sweep + ArenaSpawns.PlayerRadius, from, walk.Until) ||
            walk.Intersects(path.End, sweep + ArenaSpawns.PlayerRadius, from, walk.Until))
            return false;
        passage = path;
        return true;
    }

    private bool Conflicts(in ArenaWalk walk, EnemyAgent actor, bool request, float step)
    {
        var spec = actor.Spec;
        float reach = spec.BodyRadius * 1.1f;
        double left = walk.Until - _now;
        switch (actor.Behaviour)
        {
            case ChaserBehaviour chaser:
                if (request || chaser.State == ChaserState.Windup)
                    reach = Math.Max(reach, spec.Skitter is { } strip
                        ? strip.ZoneLength + strip.ZoneHalfWidth : spec.Reach);
                if (spec.Leap is { } leap && (request || chaser.State is ChaserState.Crouch or ChaserState.Air))
                    reach = Math.Max(reach, leap.MaxRange + Math.Max(reach, leap.Radius));
                break;
            case BulwarkBehaviour guard when request || guard.State == BulwarkState.Windup:
                reach = Math.Max(reach, spec.Reach);
                break;
            case LungerBehaviour lunge when request || lunge.State is LungerState.Windup or LungerState.Dash:
                reach += spec.Lunge.Length + spec.Lunge.HalfWidth;
                break;
            case SpitterBehaviour spit when request || spit.State == SpitterState.Aim:
                double flight = left * 1.5 - Math.Max(0, spec.WindupTime - (request ? 0 : actor.Blackboard.StateTimer));
                if (flight >= 0)
                    reach = Math.Max(reach, spec.Projectile.Radius + (float)flight * spec.Projectile.Speed);
                break;
        }
        float radius = reach + actor.RemainingShove + step;
        return walk.Blocks(actor.Position, radius) ||
            Protected && _passage.Owner != actor.Id && _passage.Blocks(actor.Position,
                request && (spec.Leap != null || spec.Lunge != null) ? radius : spec.BodyRadius * 1.1f + actor.RemainingShove + step);
    }
}
