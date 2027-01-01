using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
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
        public readonly float Radius;
        public readonly double Start, Impact;

        internal Warning(int wave, int ordinal, Vector3 centre, float radius, double start, double impact)
        {
            Wave = wave;
            Ordinal = ordinal;
            Centre = centre;
            Radius = radius;
            Start = start;
            Impact = impact;
        }
    }
    public enum Result { Accepted, Inactive, Invalid, Duplicate, Full, ForcedMotion, GroundAttack, NoWalk }

    private readonly Warning[] _slots = new Warning[ArenaRules.BlastLimit];
    private const int Headings = 16;
    private const int Straight = 2 * Headings;
    private const int TurnHeadings = Headings / 2;
    private const int LastCandidate = Straight + TurnHeadings * TurnHeadings;
    private ulong _used;
    private double _now;
    public int Count { get; private set; }
    public ArenaWalk Walk { get; private set; }
    public int Candidates { get; private set; }
    public ReadOnlySpan<Warning> Active => _slots.AsSpan(0, Count);

    internal ArenaExits() { }

    internal void Clear()
    {
        Due = null;
        Array.Clear(_slots, 0, Count);
        Count = Candidates = 0;
        _used = 0;
        Walk = default;
        _now = 0;
    }

    // Inclusive, stable (deadline, ordinal) order, including a tick spanning both.
    // The consumer gets a copy even if the body and its binding have long gone.
    internal Action<Warning> Due { get; set; }
    internal void Advance(double waveSeconds)
    {
        _now = waveSeconds;
        while (Count > 0 && _slots[0].Impact <= waveSeconds)
        {
            Warning due = _slots[0];
            if (--Count > 0)
                _slots[0] = _slots[1];
            else
                Walk = default;
            _slots[Count] = default;
            Due?.Invoke(due);
        }
    }

    private static bool Finite(Vector3 point) =>
        float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    private static bool Inside(Vector3 point) =>
        Math.Abs(point.X) <= 18 - ArenaSpawns.PlayerRadius && Math.Abs(point.Z) <= 18 - ArenaSpawns.PlayerRadius;

    private static bool Cleared(in ArenaWalk walk, in Warning circle)
    {
        // A rounded diagonal must never buy extra distance at a grazing impact.
        double reach = (double)circle.Radius + ArenaSpawns.PlayerRadius;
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
        var motor = state.Motor;
        Vector3 start = state.PlayerPosition;
        if (ordinal is < 1 or > ArenaPlan.MaxArrivals || !Finite(centre) || !Finite(start) ||
            !Inside(start) || Math.Abs(centre.X) > 18 || Math.Abs(centre.Z) > 18 ||
            world.ClearApproach == null || world.PlayerPosition != start || !double.IsFinite(_now) ||
            !float.IsFinite(motor.Speed.Value) || !Finite(motor.Velocity) ||
            !effect.ValidGeometry)
            return Result.Invalid;
        ulong bit = 1UL << (ordinal - 1);
        if ((_used & bit) != 0)
            return Result.Duplicate;
        if (Count == _slots.Length)
            return Result.Full;
        if (motor.Forced || state.Combat.Charge.IsActive || state.Pets?.Ride?.Dashing == true)
            return Result.ForcedMotion;

        var a = new Warning(state.ArenaWave, ordinal, centre, effect.RadiusMetres, _now, _now + effect.WarningSeconds);
        var b = Count == 0 ? a : _slots[0];
        if (b.Impact < a.Impact || b.Impact == a.Impact && b.Ordinal < a.Ordinal)
            (a, b) = (b, a);
        start.Y = 0;
        float speed = motor.IsHeld || state.Combat.IsHeld ? 0 :
            Math.Max(0, Math.Min(settings.BlastWalkMetresPerSecond, Math.Min(motor.Speed.Value, motor.Speed.WithoutBonuses())));
        float current = motor.WalkVelocity.Length();
        bool moving = current > 0;
        double react = _now + settings.BlastReactionSeconds;
        Candidates = 0;
        if (!float.IsFinite(speed) || current > speed || !world.ClearApproach(start, start, ArenaSpawns.PlayerRadius))
            return Result.NoWalk;

        // Wait, full stick, half speed, then a single stop and turn. While already
        // walking only continue the real velocity until a turn can be prepared.
        // A second cue during the first reaction can leave the entire input
        // unchanged. Only that continuation may use the original departure.
        bool continuePlan = Count > 0 && !moving && _slots[0].Start < _now && Walk.Depart >= _now &&
            Walk.Start == start && Walk.Speed > 0 && Walk.Speed <= speed;
        for (int i = continuePlan ? -1 : 0; i <= LastCandidate; i++)
        {
            bool turn = i > Straight;
            if (turn && (a.Impact == b.Impact || a.Impact < react + motor.BrakingSeconds))
                break;
            if (moving && (!turn && i != 1 || i > Straight + TurnHeadings))
                continue;
            if (i > 0 && speed == 0)
                break;
            int pair = i - Straight - 1;
            float pace = i == 0 ? 0 : i is > Headings and <= Straight ? speed * .5f : speed;
            Vector3 first = turn ? Heading(pair / TurnHeadings * 2) : i > 0 ? Heading((i - 1) % Headings) : default;
            Vector3 second = turn ? Heading(pair % TurnHeadings * 2) : default;
            double depart = i == 0 ? _now : react;
            if (i < 0)
                (first, pace, depart) = (Walk.Heading, Walk.Speed, Walk.Depart);
            else if (moving)
                (first, pace, depart) = (motor.WalkVelocity / current, current, _now);
            var walk = new ArenaWalk(start, first, second, pace, depart,
                turn ? a.Impact : b.Impact, b.Impact, motor, moving);
            Candidates++;
            if (!walk.Fits || !Cleared(walk, a) || !Cleared(walk, b) || !Clear(walk, state, world, spawns))
                continue;
            Walk = walk;
            _used |= bit;
            _slots[0] = a;
            if (++Count == 2)
                _slots[1] = b;
            return Result.Accepted;
        }
        return Result.NoWalk;
    }

    private static Vector3 Heading(int i)
    {
        // Exact axes avoid platform-dependent tiny components at a wall.
        if ((i & 3) == 0)
            return i switch { 0 => Vector3.UnitX, 4 => Vector3.UnitZ, 8 => -Vector3.UnitX, _ => -Vector3.UnitZ };
        float angle = i * (MathF.PI / 8);
        return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
    }

    internal bool Clear(in ArenaWalk walk, RunState state, WorldSnapshot world, ArenaSpawns spawns)
    {
        const float radius = ArenaSpawns.PlayerRadius;
        if (!Inside(walk.End) || !Inside(walk.Turn) || spawns.Blocks(walk) ||
            state.Projectiles.ThreatensWalk(walk, state.Time, _now))
            return false;
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            if (!Finite(actor.Position) || !Finite(actor.Velocity) ||
                !(actor.RemainingShove >= 0) || actor.PendingBoltLanding.HasValue ||
                Conflicts(walk, actor, false, 0))
                return false;
        }
        return (walk.Turn == walk.Start || world.ClearApproach(walk.Turn, walk.Start, radius)) &&
            (walk.End == walk.Turn || world.ClearApproach(walk.End, walk.Turn, radius));
    }

    public bool Blocks(Vector3 position, float bodyRadius) => Count > 0 && Walk.Blocks(position, bodyRadius);

    internal bool Allows(EnemyAgent actor, float step = 0) =>
        Count == 0 || !Conflicts(Walk, actor, true, step);

    // A movement bound also covers a slide against another controller.
    // Previously committed flight and dash already reserved their entire reach.
    internal bool CanMove(EnemyAgent actor, float distance) =>
        actor.Behaviour is ChaserBehaviour { State: ChaserState.Air } or LungerBehaviour { State: LungerState.Dash } ||
        !Conflicts(Walk, actor, false, distance);

    internal bool CanShove(EnemyAgent actor, float distance) =>
        !Conflicts(Walk, actor, false, distance);

    // Every ordinary movement is gated separately. Bound committed attacks even
    // through a stun, a blocked landing or a target change during a ranged aim.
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
        return walk.Blocks(actor.Position, reach + actor.RemainingShove + step);
    }
}
