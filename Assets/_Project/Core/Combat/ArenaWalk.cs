using System;
using System.Numerics;
using Soulvail.Core.Director;

namespace Soulvail.Core.Combat;

/// <summary>A witness, never a movement command. XZ, absolute wave seconds.
/// A turn comes to rest at the earlier impact before accelerating again.</summary>
public readonly struct ArenaWalk
{
    public Vector3 Start { get; }
    public Vector3 Turn => At(Pivot);
    public Vector3 End => At(Until);
    public double Depart { get; }
    public double Pivot { get; }
    public double Until { get; }
    public float Speed { get; }
    private readonly Vector3 _first, _second;
    internal Vector3 Heading => _first;
    private readonly double _ramp, _brake, _restart;
    private readonly Vector3 _incoming;
    private readonly double _coast, _stop;
    private readonly double _wallTime;
    internal double Response { get; }
    internal bool Reversing { get; }
    internal bool AtWall => Reversing && _wallTime <= _coast;
    private readonly double _rampElapsed;
    // Only the immutable response interval counts, never voluntary waiting.
    internal bool FixedThrough(double seconds) => seconds <= Response && _incoming == default &&
        (Speed == 0 || Depart >= Response);
    private double Restart => Depart + _coast + _stop;
    internal Vector3 Bend => At(Restart);
    internal float Margin { get; }

    internal ArenaWalk(Vector3 start, Vector3 first, Vector3 second, float speed, double depart,
        double pivot, double until, PlayerMotor motor, bool moving, double response = 0,
        Vector3 incoming = default, bool reverse = false, float margin = 0, float accelerating = 0)
    {
        Start = start;
        _first = first;
        _second = second;
        Speed = speed;
        Depart = depart;
        Pivot = pivot;
        Until = until;
        _restart = motor.AccelerationSeconds;
        Response = response;
        Reversing = reverse;
        _rampElapsed = accelerating > 0 ? accelerating / speed * _restart : 0;
        Margin = margin;
        _incoming = incoming;
        // A cardinal approach to a flat perimeter has no tangential slide.
        // Clip displacement only. The motor still spends its full braking
        // time against the wall before it can depart on the next leg.
        const float bound = 18 - ArenaSpawns.PlayerRadius;
        _wallTime = incoming.Z == 0 && incoming.X != 0
            ? (bound - Math.Sign(incoming.X) * start.X) / Math.Abs(incoming.X)
            : incoming.X == 0 && incoming.Z != 0
                ? (bound - Math.Sign(incoming.Z) * start.Z) / Math.Abs(incoming.Z)
                : double.PositiveInfinity;
        _coast = incoming == default ? 0 : response - depart;
        // MoveTowards uses the acceleration rate for opposite stick, the
        // deceleration rate for release. At zero either can restart on any axis.
        // Do not assume a temporary buff survives to the turn. Overspeed is
        // paid for in the braking time without adding it to walking distance.
        _stop = incoming == default ? 0 : motor.WalkVelocity.Length() /
            Math.Min(motor.Speed.Value, motor.Speed.WithoutBonuses()) *
            (reverse ? motor.AccelerationSeconds : motor.BrakingSeconds);
        _ramp = moving && incoming == default ? 0 : _restart;
        _brake = pivot < until ? motor.BrakingSeconds : 0;
    }

    internal bool Fits => Pivot >= Restart + _ramp + _brake || Speed == 0 && _incoming == default;

    // Integral of a linear ramp. Spending the full authored ramp even at partial
    // stick is conservative. Releasing the stick supplies the braking ramp.
    private static double Travel(double t, double ramp) =>
        t <= 0 ? 0 : t < ramp ? t * t / (2 * ramp) : t - ramp * .5;

    private double FirstDistance(double t)
    {
        double first = Travel(Math.Max(0, Math.Min(t, Pivot) - Restart) + _rampElapsed, _ramp)
            - Travel(_rampElapsed, _ramp);
        if (_brake > 0)
        {
            double braking = Math.Max(0, Math.Min(t, Pivot) - (Pivot - _brake));
            first -= braking * braking / (2 * _brake);
        }
        return first * Speed;
    }

    private double IncomingTime(double t)
    {
        if (_stop == 0)
            return 0;
        double elapsed = Math.Clamp(t - Depart, 0, _coast + _stop);
        double braking = Math.Max(0, elapsed - _coast);
        return Math.Min(_wallTime, elapsed - braking * braking / (2 * _stop));
    }

    internal double LengthAt(double t) => _incoming.Length() * IncomingTime(t) +
        FirstDistance(t) + Travel(t - Pivot, _restart) * Speed;

    public Vector3 At(double seconds)
    {
        double t = Math.Min(seconds, Until);
        return Start + _incoming * (float)IncomingTime(t) + _first * (float)FirstDistance(t) +
            _second * (float)(Travel(t - Pivot, _restart) * Speed);
    }

    internal bool Intersects(Vector3 centre, float radius, double from, double to)
    {
        if (from > Until || from > to)
            return false;
        radius += Margin;
        if (from < Restart && to > Restart && _incoming != default)
        {
            if (Touches(At(from), Bend, centre, radius))
                return true;
            from = Restart;
        }
        Vector3 a = At(from), b = At(to);
        return from < Pivot && to > Pivot
            ? Touches(a, Turn, centre, radius) || Touches(Turn, b, centre, radius)
            : Touches(a, b, centre, radius);
    }

    // Test a locked strip over its active time. The bounding rectangle includes
    // both end caps. Clip each leg separately so a reversal cannot cut a corner.
    internal bool Crosses(Vector3 origin, Vector2 axis, float length, float halfWidth, double from, double to)
    {
        if (from > Until || from > to)
            return false;
        float pad = ArenaSpawns.PlayerRadius + Margin;
        if (_incoming != default && from < Restart && to > Restart)
        {
            if (Clips(At(from) - origin, Bend - origin, axis, length, halfWidth, pad))
                return true;
            from = Restart;
        }
        if (from < Pivot && to > Pivot)
        {
            if (Clips(At(from) - origin, Turn - origin, axis, length, halfWidth, pad))
                return true;
            from = Pivot;
        }
        return Clips(At(from) - origin, At(to) - origin, axis, length, halfWidth, pad);
    }

    private static bool Clips(Vector3 a, Vector3 b, Vector2 axis, float length, float halfWidth, float pad)
    {
        Vector2 start = new(a.X, a.Z), delta = new(b.X - a.X, b.Z - a.Z);
        Vector2 normal = new(-axis.Y, axis.X);
        float lo = 0, hi = 1;
        return Clip(Vector2.Dot(start, axis), Vector2.Dot(delta, axis), -pad, length + pad, ref lo, ref hi) &&
            Clip(Vector2.Dot(start, normal), Vector2.Dot(delta, normal), -halfWidth - pad, halfWidth + pad, ref lo, ref hi);
    }

    private static bool Clip(float x, float dx, float min, float max, ref float lo, ref float hi)
    {
        if (dx == 0)
            return x >= min && x <= max;
        float a = (min - x) / dx, b = (max - x) / dx;
        lo = Math.Max(lo, Math.Min(a, b));
        hi = Math.Min(hi, Math.Max(a, b));
        return lo <= hi;
    }

    private static bool Touches(Vector3 a, Vector3 b, Vector3 centre, float radius)
    {
        centre.Y = 0;
        return Vector3.DistanceSquared(a, b) == 0
            ? Vector3.DistanceSquared(a, centre) <= radius * radius
            : ArenaStrike.Intersects(a, b, centre, radius);
    }

    internal bool Blocks(Vector3 centre, float radius) =>
        Intersects(centre, radius + ArenaSpawns.PlayerRadius, Depart, Until);
}
