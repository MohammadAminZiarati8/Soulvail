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
public sealed partial class ArenaExits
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
    private float _pendingStep, _clock;
    private double _elapsed;
    private Passages _passage;
    private ArenaWalk _fallback;
    private Passages _fallbackPassage;
    private Result _fallbackResult;

    private ArenaWalk? _contact;
    // Reservation describes the geometric search. Protection also accounts
    // for the pending controller flush and is the safety result.
    public Result Reservation { get; private set; } = Result.Inactive;
    public Result Protection => _phaseRisk && Reservation == Result.Accepted ? Result.TimingUncertain : Reservation;
    private const int Headings = 16;
    private const int Straight = 2 * Headings;
    private const int TurnHeadings = Headings / 2;
    private const int LastCandidate = Straight + TurnHeadings * TurnHeadings;
    // SnapshotBuilder clamps a live step to 50 ms.
    internal const double StepAllowance = .05f;
    private bool _checkingLanes;
    private bool _retryOpening;
    private bool _edge;
    private double _searchedAt;
    private readonly Obstruction[] _blocked = new Obstruction[ArenaRules.BodyLimit];
    private int _watched, _checksLeft;
    private bool _recording;
    private record struct Obstruction(int Id, ArenaWalk Route, bool Body, bool Shoved, Passages Paths = default);
    internal int Rechecks { get; private set; }
    internal int ClearanceChecks { get; private set; }
    internal int CommitmentChecks { get; private set; }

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
        _edge = _retryOpening = false;
        _watched = _checksLeft = Rechecks = _priorOwner = _otherOwner = _shotCount = 0;
        _priorContact = _phaseRisk = false;
        _fallback = default;
        _fallbackPassage = default;
        Reservation = Result.Inactive;
        Array.Clear(_slots, 0, Count);
        Count = Candidates = 0;
        _passage = default;
        _occupantCount = 0;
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
                _priorOwner = _otherOwner = _shotCount = _watched = 0;
                _checkingLanes = _phaseRisk = _priorContact = false;
                Reservation = Result.Inactive;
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
        _watched = Rechecks = 0;
        _checksLeft = 2 * ArenaRules.BodyLimit;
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
        _clock = state.Time;
        _elapsed = state.Arena.ElapsedSeconds;
        if (Protected)
            FollowPassages(state, false);
        else
        {
            _passage = default;
            _occupantCount = 0;
        }
        // A later death may leave A's provisional passage in place.
        // Recheck the relevant rental, never an unrelated strike or corpse.
        if (!_changed && Count > 0 && !_checkingLanes && !groundAttack &&
            (_now > _searchedAt || pendingStep == 0 && _priorOwner != 0))
        {
            if (_phaseRisk && Reservation == Result.Accepted && Protected &&
                ConfirmPhase(state.PlayerPosition, _slots[0]) && ConfirmPhase(state.PlayerPosition, _slots[Count - 1]))
            {
                _phaseRisk = false;
            }
            if (_retryOpening && (_edge && !Protected && Inside(state.PlayerPosition) ||
                Protection == Result.ForcedMotion && !Forced(state) ||
                _priorOwner != 0 && _shotCount == 0 && !_priorContact && Finished(state, _priorOwner) && Finished(state, _otherOwner)))
            {
                _changed = true;
                _retryOpening = false;
                _priorOwner = _otherOwner = 0;
            }
            else if (_watched > 0 && (pendingStep > 0 || lostBody || _pendingAttack))
                Recheck(state, world, spawns, settings, pendingStep);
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
        _watched = 0;
        _pendingAttack = false;
        _recording = true;
        _searchedAt = _now;
        _edge = false;
        _phaseRisk = false;
        Reservation = groundAttack ? Result.GroundAttack :
            Search(state, world, spawns, settings, a, b, Math.Max(a.Start, b.Start));
        _pendingStep = 0;
        _recording = false;
        if (Protection != Result.NoWalk)
            _watched = 0;
        else
            ProtectFallback(state);
        if (Protection == Result.Accepted)
        {
            _priorOwner = _otherOwner = _shotCount = 0;
            CheckPhase();
        }
        _retryOpening &= _edge || _priorOwner != 0 || Protection is Result.ForcedMotion or Result.NoWalk or Result.LandingUncertain;
    }

    private void ProtectFallback(RunState state)
    {
        // Keep a provisional route open while prior attacks resolve.
        // Never replace a live walk or pass controlled admission.
        if (!Protected && _fallback.Until > _now)
        {
            Walk = _fallback;
            _passage = _fallbackPassage;
            Reservation = _fallbackResult;
            _priorOwner = Protection == Result.LandingUncertain ? _passage.First.Owner : _fallbackTell;
            _otherOwner = Protection == Result.LandingUncertain ? _passage.Second.Owner : _fallbackOther;
            _priorContact = false;
            FollowPassages(state, true);
            _shotCount = _fallbackCount;
            Array.Copy(_fallbackShots, _shots, _shotCount);
            _checkingLanes = Protection == Result.TimingUncertain && !Walk.GuardOnly && _priorOwner == 0 && _shotCount == 0;
            _watched = 0;
        }
    }

    private static bool Forced(RunState state) => state.Motor.Forced ||
        state.Combat.Charge.IsActive || state.Pets?.Ride?.Dashing == true;

    private int _priorOwner, _otherOwner, _candidateTell, _fallbackTell;
    private int _candidateOther, _fallbackOther;
    private float _retreat, _fallbackRetreat;
    // IDs survive compaction of the live projectile buffer. Scratch and
    // fallback must never displace a still-valid earlier reservation.
    private readonly int[] _shots = new int[ArenaBalance.ProjectileLimit];
    private readonly int[] _candidateShots = new int[ArenaBalance.ProjectileLimit];
    private readonly int[] _fallbackShots = new int[ArenaBalance.ProjectileLimit];
    private int _shotCount, _candidateCount, _fallbackCount;
    private bool _pendingAttack, _priorContact, _phaseRisk;

    // Record actual contact before defenses. Spending an unresolved
    // strike cannot retrospectively certify a miss.
    internal void PriorContact(int id)
    {
        if (id == _priorOwner || id == _otherOwner)
            _priorContact = true;
    }

    internal void ShotLanded(int id, bool contact)
    {
        int index = _shotCount - 1;
        while (index >= 0 && _shots[index] != id)
            index--;
        if (index < 0)
            return;
        _shots[index] = _shots[--_shotCount];
        _priorContact |= contact;
        if (_shotCount != 0 || _priorContact || !Protected || Walk.GuardOnly || _priorOwner != 0)
            return;
        if (Protection == Result.TimingUncertain)
        {
            Reservation = Result.Accepted;
            CheckPhase();
        }
        else if (Protection == Result.NoWalk && _retryOpening)
        {
            _changed = true;
            _retryOpening = false;
        }
    }

    // From rest the integral is a lower bound for powered steps, but
    // impact reads the preceding flush. Protect a marginal walk without
    // certifying the missing part of the last frame.
    private void CheckPhase()
    {
        _phaseRisk = !PhaseClear(Walk, _slots[0], _now) || !PhaseClear(Walk, _slots[Count - 1], _now);
    }

    private bool ConfirmPhase(Vector3 pose, in Warning w) =>
        PhaseClear(Walk, w, _now) && (w.Impact - _now > StepAllowance ||
            Distance(pose, w.Centre) > w.Radius + ArenaSpawns.PlayerRadius);

    private static bool PhaseClear(in ArenaWalk walk, in Warning w, double now)
    {
        double from = Math.Max(now, w.Impact - StepAllowance);
        return !walk.Intersects(w.Centre, w.Radius + ArenaSpawns.PlayerRadius, from, w.Impact);
    }

    private static bool Finished(RunState state, int id) =>
        id == 0 || !state.Enemies.Registry.TryGet(id, out var actor) || !actor.IsAlive || !Committing(actor);

    private static bool Committing(EnemyAgent actor) => actor.Behaviour is
        ChaserBehaviour { State: ChaserState.Windup or ChaserState.Crouch or ChaserState.Air } or
        BulwarkBehaviour { State: BulwarkState.Windup } or SpitterBehaviour { State: SpitterState.Aim } or
        LungerBehaviour { State: LungerState.Windup or LungerState.Dash };

    // Save the first obstruction of each otherwise blast-clear candidate.
    // A changed blocker can transfer the same watch to a second occupant.
    // Ids are unique across rentals. No actor, delegate or view is retained.
    private void Recheck(RunState state, WorldSnapshot world, ArenaSpawns spawns,
        ArenaBalance.EffectValues settings, float pendingStep)
    {
        var motor = state.Motor;
        if (Forced(state) || motor.IsHeld || state.Combat.IsHeld || world.ClearApproach == null ||
            world.PlayerPosition != state.PlayerPosition || _priorOwner != 0)
            return;
        for (int i = 0; i < _watched && _checksLeft > 0; i++)
        {
            var watch = _blocked[i];
            var prior = watch.Route;
            if (state.Enemies.Registry.TryGet(watch.Id, out var actor) && actor.IsAlive &&
                (watch.Paths.First.Owner != 0 ? watch.Paths.OnLine(actor.Position, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove)
                    : watch.Body ? prior.Blocks(actor.Position, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove)
                    : Committing(actor) && (!watch.Shoved || actor.RemainingShove > 0)))
                continue;
            _blocked[i] = _blocked[--_watched];
            _checksLeft--;
            Rechecks++;
            Vector3 start = state.PlayerPosition;
            start.Y = 0;
            if (prior.Until != _slots[Count - 1].Impact || !prior.TryRebase(start, motor, _now, out var walk))
            {
                if (_retryOpening)
                {
                    _changed = true;
                    _retryOpening = false;
                    return;
                }
                i--;
                continue;
            }
            float speed = Math.Min(settings.BlastWalkMetresPerSecond, Math.Min(motor.Speed.Value, motor.Speed.WithoutBonuses()));
            if (prior.Speed > speed || !Inside(start) || !world.ClearApproach(start, start, ArenaSpawns.PlayerRadius))
            {
                i--;
                continue;
            }
            _pendingStep = pendingStep;
            _recording = true;
            _fallback = default;
            bool accepted = TryWalk(walk, _slots[0], _slots[Count - 1], state, world, spawns);
            _recording = false;
            _pendingStep = 0;
            if (accepted)
            {
                Reservation = Result.Accepted;
                CheckPhase();
                _watched = 0;
                _retryOpening = false;
                return;
            }
            if (_fallback.Until > _now && !Protected)
            {
                ProtectFallback(state);
                return;
            }
            i--;
        }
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
        {
            Reservation = Result.Accepted;
            CheckPhase();
        }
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
        _clock = state.Time;
        _elapsed = state.Arena.ElapsedSeconds;
        var a = new Warning(state.ArenaWave, ordinal, centre, effect.RadiusMetres, _now, _now + effect.WarningSeconds);
        var b = Count == 0 ? a : _slots[0];
        var result = Earlier(b, a) ? Search(state, world, spawns, settings, b, a, _now)
            : Search(state, world, spawns, settings, a, b, _now);
        if (result == Result.Accepted)
        {
            _used |= bit;
            Insert(a);
            Reservation = result;
        }
        return result;
    }

    private Result Search(RunState state, WorldSnapshot world, ArenaSpawns spawns,
        ArenaBalance.EffectValues settings, in Warning a, in Warning b, double latest)
    {
        _fallback = default;
        Candidates = ClearanceChecks = CommitmentChecks = 0;
        var motor = state.Motor;
        Vector3 start = state.PlayerPosition;
        if (!Finite(start) || world.ClearApproach == null || world.PlayerPosition != start ||
            !double.IsFinite(_now) || !float.IsFinite(motor.Speed.Value) || !Finite(motor.Velocity))
            return Result.Invalid;
        bool outside = !Inside(start);
        const float skin = ArenaSpawns.PlayerRadius / 11;
        if (outside && (!_recording || !Inside(start, -skin)))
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
        if (!float.IsFinite(speed) || !float.IsFinite(current) || moving && speed == 0)
            return Result.NoWalk;
        // An existing provisional walk can acquire a later deadline
        // without changing a single earlier input or contact observation.
        // Validate only its new tail. A failed extension changes nothing.
        if (_recording && Protected && Walk.Pivot == Walk.Until && Walk.Until == a.Impact &&
            Walk.Until < b.Impact && Walk.Speed > 0 && Walk.Speed <= speed && !motor.IsHeld &&
            (_priorOwner != 0 || Walk.GuardOnly || _shotCount != 0))
        {
            var longer = new ArenaWalk(Walk, b.Impact);
            var tail = new ArenaWalk(Walk.End, Walk.Heading, default, Walk.Speed, a.Impact,
                b.Impact, b.Impact, motor, true, a.Impact);
            Candidates++;
            if (Cleared(longer, b) && Clear(tail, state, world, spawns, out var paths, out var pending, true) &&
                paths.First.Owner == 0 && pending == Result.Accepted)
            {
                Walk = longer;
                return Reservation;
            }
        }
        if (outside && Protected)
            return Result.Invalid;
        // A sliding controller can protrude past the terrain probe by
        // part of its skin. Guard the inward return from the boundary
        // with that entire error charged to clearance. This projected
        // walk can never certify a pose or replace an earlier reservation.
        if (outside)
        {
            _edge = true;
            var bound = new Vector3(18 - ArenaSpawns.PlayerRadius);
            start = Vector3.Clamp(start, -bound, bound);
        }
        if (!world.ClearApproach(start, start, ArenaSpawns.PlayerRadius))
            return outside ? Result.Invalid : Result.NoWalk;

        // A prior contact can resolve before the first powered move has
        // flushed. Recheck the reserved heading before unrelated headings.
        // Never credit elapsed time at rest as travel or delay A for B.
        bool continuation = !moving && Walk.Start == start && Walk.Speed > 0 && Walk.Speed <= speed &&
            !motor.IsHeld && Walk.Until > _now && (Walk.Depart >= _now && Walk.Depart < react ||
                _recording && Walk.StraightFromRest && Walk.Depart <= _now);
        if (continuation && TryWalk(new ArenaWalk(start, Walk.Heading, default, Walk.Speed, Math.Max(_now, Walk.Depart),
            b.Impact, b.Impact, motor, false, Walk.Response), a, b, state, world, spawns))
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
        if (outside)
        {
            var inward = start - state.PlayerPosition;
            inward.Y = 0;
            var edgeWalk = new ArenaWalk(start, moving ? -heading : Vector3.Normalize(inward), default,
                speed, moving ? _now : react, b.Impact, b.Impact, motor, moving, react,
                heading * pace, moving, extra + MathF.Sqrt(2) * skin);
            if (speed > 0 && react < b.Impact && TryWalk(edgeWalk, a, b, state, world, spawns))
                return Result.TimingUncertain;
            return Result.Invalid;
        }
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
            var reversal = new ArenaWalk(start, -heading, default, speed, _now, b.Impact, b.Impact,
                motor, true, react, heading * pace, true, extra);
            if (TryWalk(reversal, a, b, state, world, spawns))
                return Result.Accepted;
            if (_recording && !Protected && reversal.Slides)
            {
                // Both wall normals can clip on the same step. Keep the
                // clear tangent even if a diagonal reversal falls short.
                TryWalk(new ArenaWalk(reversal, -Math.Sign(heading.X) * Vector3.UnitX), a, b, state, world, spawns);
                TryWalk(new ArenaWalk(reversal, -Math.Sign(heading.Z) * Vector3.UnitZ), a, b, state, world, spawns);
            }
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

        Vector3 normal = _recording && !moving && !Protected ? CrossingNormal(state, start) : default;
        if (normal != default)
        {
            if (TryWalk(new ArenaWalk(start, normal, default, speed, react, b.Impact, b.Impact,
                motor, false, react), a, b, state, world, spawns) ||
                TryWalk(new ArenaWalk(start, -normal, default, speed, react, b.Impact, b.Impact,
                motor, false, react), a, b, state, world, spawns))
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
        if (a.Impact < b.Impact && TryEarlierReturn(start, moving ? pace : speed, react, state, world, spawns,
            a, b, heading, extra))
            return Result.Accepted;
        // A bounded miss is inconclusive. The last successful walk stays live.
        return Result.NoWalk;
    }

    // On the line through the centres, clear A on the far side and B
    // on the near side. On the returning cruise leg, moving the pivot
    // by dt moves BOTH contact poses forward by 2 * speed * dt.
    private bool TryEarlierReturn(Vector3 start, float speed, double react, RunState state,
        WorldSnapshot world, ArenaSpawns spawns, in Warning a, in Warning b, Vector3 heading, float margin)
    {
        Vector3 axis = b.Centre - a.Centre;
        axis.Y = 0;
        if (!(axis.LengthSquared() > 0) || speed <= 0)
            return false;
        axis = Vector3.Normalize(axis);
        bool moving = heading != default;
        if (moving && heading != axis)
            return false;
        var motor = state.Motor;
        double depart = moving ? _now : react;
        double ramp = motor.AccelerationSeconds, brake = motor.BrakingSeconds;
        double offset = depart + (brake - (moving ? ramp : 0)) * .5;
        double low = Vector3.Dot(a.Centre - start, axis) + a.Radius + ArenaSpawns.PlayerRadius + margin;
        double high = Vector3.Dot(b.Centre - start, axis) - b.Radius - ArenaSpawns.PlayerRadius - margin;
        double min = Math.Max(react + brake + (moving ? 0 : ramp), (a.Impact + offset + low / speed) * .5);
        double max = Math.Min(a.Impact - ramp, (b.Impact + offset + high / speed) * .5);
        if (!(max > min) || low <= 0 || high >= speed * (b.Impact - depart))
            return false;
        var walk = new ArenaWalk(start, axis, -axis, speed, depart, (min + max) * .5, b.Impact,
            motor, moving, react, margin: margin);
        return TryWalk(walk, a, b, state, world, spawns);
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
        var ray = new ArenaWalk(start, Vector3.UnitX, default, speed, launch, b.Impact, b.Impact,
            state.Motor, moving, depart, incoming, margin: margin);
        var firstCut = new AngularCut(origin, ray.At(a.Impact).X - origin.X, a, margin);
        var lastCut = new AngularCut(origin, ray.End.X - origin.X, b, margin);
        for (int i = 0; i < count; i++)
        {
            float end = i + 1 == count ? edges[0] + 2 * MathF.PI : edges[i + 1];
            if (end <= edges[i])
                continue;
            float low = edges[i];
            firstCut.Clip(ref low, ref end);
            lastCut.Clip(ref low, ref end);
            float mid = (low + end) * .5f;
            var direction = new Vector3(MathF.Cos(mid), 0, MathF.Sin(mid));
            var walk = new ArenaWalk(start, direction, default, speed, launch, b.Impact, b.Impact,
                state.Motor, moving, depart, incoming, margin: margin);
            if (TryWalk(walk, a, b, state, world, spawns))
                return true;
        }
        return false;
    }

    // At a fixed deadline the end of a full-speed ray sweeps a circle
    // around the bend. Clip a blocked midpoint to the larger surviving
    // angular interval. The final candidate still passes both exact tests.
    private readonly struct AngularCut
    {
        private readonly float _angle, _half;

        internal AngularCut(Vector3 origin, float travel, in Warning warning, float margin)
        {
            _angle = _half = 0;
            double distance = Distance(origin, warning.Centre);
            double radius = warning.Radius + ArenaSpawns.PlayerRadius + margin;
            if (travel <= 0 || Math.Abs(distance - travel) >= radius || distance + travel <= radius)
                return;
            _angle = MathF.Atan2(warning.Centre.Z - origin.Z, warning.Centre.X - origin.X);
            _half = (float)Math.Acos(Math.Clamp((distance * distance + travel * travel - radius * radius) /
                (2 * distance * travel), -1, 1));
        }

        internal void Clip(ref float lo, ref float hi)
        {
            if (_half == 0)
                return;
            float mid = (lo + hi) * .5f;
            float centre = mid + MathF.IEEERemainder(_angle - mid, 2 * MathF.PI);
            if (Math.Abs(centre - mid) > _half)
                return;
            if (centre >= mid && centre - _half > lo)
                hi = centre - _half;
            else if (centre + _half < hi)
                lo = centre + _half;
        }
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

    private bool TryWalk(ArenaWalk walk, in Warning a, in Warning b, RunState state,
        WorldSnapshot world, ArenaSpawns spawns)
    {
        Candidates++;
        if (!walk.Fits)
            return false;
        if (!Cleared(walk, a) || !Cleared(walk, b))
        {
            if (!_recording || Protected || _fallback.Until > _now || !walk.StraightFromRest)
                return false;
            walk = new ArenaWalk(walk, walk.Heading);
            if (!Cleared(walk, a) || !Cleared(walk, b))
                return false;
        }
        ClearanceChecks++;
        _candidateTell = _candidateOther = 0;
        _retreat = float.PositiveInfinity;
        if (!Clear(walk, state, world, spawns, out var passage, out var uncertain))
            return false;
        if (walk.GuardOnly && uncertain == Result.Accepted)
            uncertain = Result.TimingUncertain;
        if (uncertain != Result.Accepted)
        {
            if (_fallback.Until > _now && (_candidateTell == 0 || _fallbackTell == 0 ||
                _retreat <= _fallbackRetreat))
                return false;
            _fallbackRetreat = _retreat;
            _fallbackTell = _candidateTell;
            _fallbackOther = _candidateOther;
            _fallbackCount = _candidateCount;
            Array.Copy(_candidateShots, _fallbackShots, _candidateCount);
            _fallback = walk;
            _fallbackPassage = passage;
            _fallbackResult = uncertain;
            return false;
        }
        _passage = passage;
        _occupantCount = 0;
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
        !walk.GuardOnly && Clear(walk, state, world, spawns, out _, out var uncertain) && uncertain == Result.Accepted;

    private bool Clear(in ArenaWalk walk, RunState state, WorldSnapshot world, ArenaSpawns spawns,
        out Passages passage, out Result uncertain, bool extension = false)
    {
        passage = default;
        uncertain = Result.Accepted;
        float radius = ArenaSpawns.PlayerRadius + walk.Margin;
        double lead = ArenaFlow.ClockLead(state.Arena.ElapsedSeconds, state.Time, walk.Until - _now);
        // A faster approach cannot travel past the same flat wall.
        // Test the actual radius at that bend. Keep the extra clearance
        // on timed occupancy, the return leg and both blast checks.
        float approachMargin = walk.AtWall || _recording && _edge && walk.Bend == walk.Start ? 0 : walk.Margin;
        float terrainMargin = walk.FollowsWall ? 0 : walk.Margin;
        if (!Inside(walk.End, terrainMargin) || !Inside(walk.Turn, terrainMargin) ||
            !Inside(walk.Bend, approachMargin) || spawns.Blocks(walk) ||
            state.Projectiles.ThreatensWalk(walk, state.Time, _now, lead, _candidateShots, out _candidateCount))
            return false;
        if (_candidateCount != 0 && (!_recording || Protected || _fallback.Until > _now))
            return false;
        var lanes = state.Arena.Lanes;
        if (lanes.ActiveCount > 0 && lanes.ThreatensWalk(walk, state.Time, _now, lead))
        {
            if (_candidateCount != 0 || _fallback.Until > _now && _fallbackResult == Result.TimingUncertain ||
                Protected || lanes.ThreatensWalk(walk, state.Time, _now, 0))
                return false;
            uncertain = Result.TimingUncertain;
        }
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            CommitmentChecks++;
            if (!Finite(actor.Position) || !Finite(actor.Velocity) ||
                !(actor.RemainingShove >= 0) ||
                actor.PendingBoltLanding is Vector3 bolt && walk.Blocks(bolt, actor.Spec.Shine.BoltRadius))
                return false;
            bool body = walk.Blocks(actor.Position, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove);
            // An unchanged provisional extension retains the same two
            // in-flight observations. Neither bite is certified here.
            if (!body && extension && _passage.Owns(actor.Id) && _priorOwner != 0)
                continue;
            if (!body && !Committed(walk, actor, ref passage, ref uncertain))
                continue;
            if (!body && actor.Behaviour is ChaserBehaviour { State: ChaserState.Windup } or
                BulwarkBehaviour { State: BulwarkState.Windup } or SpitterBehaviour { State: SpitterState.Aim } &&
                ProvisionalTell(walk, actor, ref uncertain))
                continue;
            if (_recording && _watched < _blocked.Length)
            {
                _blocked[_watched++] = new Obstruction(actor.Id, walk, body, actor.RemainingShove > 0);
                _pendingAttack |= !body;
            }
            return false;
        }
        if (passage.First.Owner != 0)
        {
            if (!ClearFlight(passage.First, world, spawns) || !ClearFlight(passage.Second, world, spawns))
                return false;
            foreach (var actor in state.Enemies.Registry.Alive)
            {
                if (!actor.IsAlive || passage.Owns(actor.Id))
                    continue;
                float travel = actor.Behaviour switch
                {
                    ChaserBehaviour { State: ChaserState.Air } leap => leap.FlightSpan,
                    ChaserBehaviour { State: ChaserState.Crouch } leap => (float)Distance(actor.Position, leap.LeapTarget) + actor.RemainingShove,
                    LungerBehaviour { State: LungerState.Dash } dash => dash.DashSpan,
                    LungerBehaviour { State: LungerState.Windup } => actor.Spec.Lunge.Length,
                    _ => 0
                };
                if (!passage.OnLine(actor.Position, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove + travel))
                    continue;
                // Keep a departure through an already occupied approach
                // provisional. FollowPassages holds the possible diversion.
                if (uncertain == Result.LandingUncertain && travel == 0 && actor.RemainingShove == 0)
                    continue;
                if (_recording && _watched < _blocked.Length)
                    _blocked[_watched++] = new Obstruction(actor.Id, walk, true, false, passage);
                return false;
            }
        }
        // A fixed landing and a locked approach can be outstanding
        // together. Promotion waits for the last relevant observation.
        if (_candidateCount != 0 && uncertain == Result.Accepted)
            uncertain = Result.TimingUncertain;
        Vector3 contact = walk.Slides ? walk.Contact : walk.Start;
        return (!walk.Slides || world.ClearApproach(contact, walk.Start, ArenaSpawns.PlayerRadius)) &&
            (walk.Bend == contact || world.ClearApproach(walk.Bend, contact, ArenaSpawns.PlayerRadius + approachMargin)) &&
            (walk.Turn == walk.Bend || world.ClearApproach(walk.Turn, walk.Bend, ArenaSpawns.PlayerRadius + terrainMargin)) &&
            (walk.End == walk.Turn || world.ClearApproach(walk.End, walk.Turn, radius));
    }

    private static bool ClearFlight(in Passage path, WorldSnapshot world, ArenaSpawns spawns) =>
        path.Owner == 0 || Inside(path.End) && !spawns.BlocksPassage(path.Start, path.End, path.Radius) &&
            world.ClearApproach(path.End, path.Start, path.Radius);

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
        !Protected || !_passage.Owns(actor.Id) && !Occupant(actor.Id) && !Conflicts(Walk, actor, false, distance);

    // Prior tells are immutable. Test their own shape and earliest possible
    // contact independently of the body. Stuns may defer a strike, so keep its
    // envelope through the end unless the entire hit is inside fixed reaction.
    private bool Committed(in ArenaWalk walk, EnemyAgent actor, ref Passages passage, ref Result uncertain)
    {
        var spec = actor.Spec;
        var at = actor.Position;
        float shove = actor.RemainingShove;
        float body = spec.BodyRadius * 1.1f + shove;
        double timer = Math.Max(0, spec.WindupTime - actor.Blackboard.StateTimer - _pendingStep);
        double earliest = _now + timer;
        // A strike wholly within fixed reaction sees just the initial pose.
        // Inside its true shape it is independent, outside it cannot hit.
        // Later stuns can postpone the strike, so retain every later pose
        // whenever that distinction could change a miss into a hit.
        bool fixedPose = shove == 0 && !actor.CrowdControl.IsStunned &&
            walk.FixedThrough(earliest + StepAllowance);
        Vector2 offset = new(walk.Start.X - at.X, walk.Start.Z - at.Z);
        double contact = Math.Max(_now, earliest - StepAllowance);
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
                    if (fixedPose && LaneSystem.Contains(at, axis, strip.ZoneLength, strip.ZoneHalfWidth, walk.Start))
                        return false;
                    return walk.Crosses(at - new Vector3(axis.X, 0, axis.Y) * shove, axis,
                        strip.ZoneLength + 2 * shove, strip.ZoneHalfWidth + shove, contact, walk.Until,
                        fixedPose ? 0 : pad);
                }
                if (fixedPose && offset.Length() <= spec.Reach)
                    return false;
                return walk.Intersects(at, spec.Reach + shove + (fixedPose ? 0 : pad), contact, walk.Until);
            case BulwarkBehaviour { State: BulwarkState.Windup } guard:
                if (!guard.AimedAtHero || fixedPose && guard.BashCovers(offset))
                    return false;
                return walk.CrossesBash(at, guard.BashFacing, spec.Bulwark.ShieldHalfArcDegrees, spec.Reach, shove, contact);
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
                if (LockPassage(walk, actor, bearing, range, body, sweep, _now, ref passage.First))
                    return false;
                // A locked landing may cover the origin before we can
                // certify its damage clearance. Still defend an outgoing
                // blast walk if the body itself can pass. Cover the initial
                // part of flight from takeoff (including Fly on entry), then
                // the entire line. Keep the landing explicitly unresolved.
                // Two crouches may converge on the same departure point.
                // Keep both approaches open, but do not assume the bodies
                // pass through one another or certify either bite in advance.
                if (!_recording || Protected || uncertain == Result.TimingUncertain || _fallback.Until > _now ||
                    !leaper.AimedAtHero || walk.Heading == default || passage.Second.Owner != 0 ||
                    passage.First.Owner != 0 && uncertain != Result.LandingUncertain)
                    return true;
                ref Passage path = ref (passage.First.Owner == 0 ? ref passage.First : ref passage.Second);
                double launch = _now + Math.Max(0, spec.Leap.CrouchSeconds - actor.Blackboard.StateTimer - _pendingStep);
                // The leading edge advances at range / air time, faster
                // than the walker. Along a departing straight ray the gap
                // is therefore smallest at the earliest possible arrival.
                // Allow Fly on entry and one still-unflushed player intent.
                // A short stop lies behind that front. This proves body
                // passage only, never the bite or an obstructed flight.
                double arrival = launch + spec.Leap.AirSeconds - 2 * StepAllowance;
                Vector3 flightAxis = new(bearing.X, 0, bearing.Y);
                // A shove can consume the launch move. A death can also
                // arrive after that move. Guard a separating walk beyond
                // both end caps even when first contact is too early for
                // the front bound. Wait for actual landing before promotion.
                var approach = new Passage(actor, body, bearing, range);
                float clearance = body + pad + walk.Margin;
                bool separating = (air || shove > 0) &&
                    Vector3.Dot(walk.Start - leaper.LeapTarget, walk.Heading) >= 0 &&
                    Vector3.Dot(walk.End - approach.Start, walk.Heading) > clearance &&
                    Vector3.Dot(walk.End - approach.End, walk.Heading) > clearance;
                bool ahead = !air && range - shove > walk.Speed * spec.Leap.AirSeconds &&
                    Vector3.Dot(walk.At(arrival) - leaper.LeapTarget, flightAxis) > clearance;
                if (walk.StraightFromRest && (ahead || separating))
                {
                    path = approach;
                    uncertain = Result.LandingUncertain;
                    return false;
                }
                if (air)
                    return true;
                const float fraction = .75f;
                double split = launch + spec.Leap.AirSeconds * fraction - StepAllowance;
                if (walk.Intersects(at, range * fraction + body + pad, _now, split) ||
                    !LockPassage(walk, actor, bearing, range, body, body, split - StepAllowance, ref path))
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
                return !LockPassage(walk, actor, actor.Blackboard.LungeDirection, length, body, body, dash, ref passage.First);
            case SpitterBehaviour { State: SpitterState.Aim } spit:
                if (spit.AimedAtPet)
                    return false;
                var shot = spec.Projectile;
                // The quarry can change pose or leave a decoy. Bound all
                // landing points from the shooter, including lead and spread:
                // each lob pays for its actual horizontal range. A later
                // release, minimum flight or a stun can only shrink this set.
                double flight = FlightBudget(walk.Until - _now, timer);
                return flight >= 0 && walk.Intersects(at, (float)(flight * shot.Speed) + shot.Radius + shove + pad,
                    contact, walk.Until);
        }
        return false;
    }

    // Maximise the smaller retreat speed against up to two tells.
    // Check actual shots or observed contact on release. Never admit a trial.
    private bool ProvisionalTell(in ArenaWalk walk, EnemyAgent actor, ref Result uncertain)
    {
        if (!_recording || Protected || _candidateOther != 0 || actor.RemainingShove != 0 ||
            uncertain != Result.Accepted && _candidateTell == 0)
            return false;
        if (walk.StraightFromRest)
        {
            var away = walk.Start - actor.Position;
            float retreat = Vector3.Dot(walk.Heading, away);
            if (retreat <= 0)
                return false;
            _retreat = Math.Min(_retreat, walk.Speed * retreat / away.Length());
        }
        else
        {
            // A bend can graze the padded reach even though the entire
            // remaining trajectory misses a planted circular attack.
            if (actor.Behaviour is not ChaserBehaviour || actor.Spec.Skitter != null ||
                walk.Intersects(actor.Position, actor.Spec.Reach, _now, walk.Until))
                return false;
            _retreat = 0;
        }
        if (_candidateTell == 0)
            _candidateTell = actor.Id;
        else
            _candidateOther = actor.Id;
        uncertain = Result.TimingUncertain;
        return true;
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

    // Aim advances by additive dt. Flight starts an absolute float deadline.
    // After release even the largest rounded step advances at most 3dt.
    // The entire advance since now is also bounded by the elapsed guard.
    // Include rounding down of the new deadline and the distance calculation.
    private double FlightBudget(double left, double windup)
    {
        double remaining = left - windup;
        if (remaining < 0)
            return -1;
        double total = left + ArenaFlow.ClockLead(_elapsed, _clock, left);
        return Math.Min(remaining * 3.000001, total) + (Math.Abs(_clock) + total + 1) / (1 << 21);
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
                double flight = FlightBudget(left, Math.Max(0, spec.WindupTime - (request ? 0 : actor.Blackboard.StateTimer)));
                if (flight >= 0)
                    reach = Math.Max(reach, spec.Projectile.Radius + (float)flight * spec.Projectile.Speed);
                break;
        }
        float radius = reach + actor.RemainingShove + step;
        if (walk.Blocks(actor.Position, radius))
            return true;
        if (!Protected || _passage.Owns(actor.Id))
            return false;
        float body = spec.BodyRadius * 1.1f + actor.RemainingShove;
        if (!request && Occupant(actor.Id))
            return false;
        return _passage.Blocks(actor.Position, request && (spec.Leap != null || spec.Lunge != null) ? radius : body + step);
    }
}
