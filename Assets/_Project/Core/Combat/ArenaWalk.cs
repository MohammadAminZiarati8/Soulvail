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
    private const float Bound = 18 - ArenaSpawns.PlayerRadius;
    internal bool Slides => AtWall && _incoming.X != 0 && _incoming.Z != 0;
    internal Vector3 Contact => At(Depart + _wallTime);
    internal double Response { get; }
    internal bool Reversing { get; }
    internal bool StraightFromRest => _incoming == default && _rampElapsed == 0 &&
        _ramp > 0 && Pivot == Until && _first != default;
    internal bool AtWall => Reversing && _wallTime <= _coast;
    private readonly double _rampElapsed;
    // Only the immutable response interval counts, never voluntary waiting.
    internal bool FixedThrough(double seconds) => seconds <= Response && _incoming == default &&
        (Speed == 0 || Depart >= Response);
    private double Restart => Depart + _coast + _stop;
    internal Vector3 Bend => At(Restart);
    internal float Margin { get; }

    // Upper envelope for guarding a marginal departure. Never an admission
    // witness. The ingested motor advances a whole step at a time, so its
    // travel can exceed the continuous ramp integral but never the cruise
    // budget after reaction. At a wall allow the tangent from that same
    // response point while the incoming component is clipped.
    internal bool GuardOnly { get; }
    internal bool FollowsWall => GuardOnly && AtWall;

    internal ArenaWalk(in ArenaWalk source, Vector3 heading)
    {
        this = source;
        GuardOnly = true;
        _first = heading;
        _stop = _ramp = 0;
    }

    // Only for a straight final leg with no scheduled brake or pivot.
    internal ArenaWalk(in ArenaWalk source, double until)
    {
        this = source;
        Pivot = Until = until;
    }

    internal ArenaWalk(Vector3 start, Vector3 first, Vector3 second, float speed, double depart,
        double pivot, double until, PlayerMotor motor, bool moving, double response = 0,
        Vector3 incoming = default, bool reverse = false, float margin = 0, float accelerating = 0)
    {
        GuardOnly = false;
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
        // For direct reversal clip each normal separately. Tangential
        // travel continues through braking. Never count wall overhang as
        // travel. Charge two axes of controller skin to a sliding return.
        _coast = incoming == default ? 0 : response - depart;
        double x = incoming.X == 0 ? double.PositiveInfinity :
            (Bound - Math.Sign(incoming.X) * start.X) / Math.Abs(incoming.X);
        double z = incoming.Z == 0 ? double.PositiveInfinity :
            (Bound - Math.Sign(incoming.Z) * start.Z) / Math.Abs(incoming.Z);
        bool oblique = incoming.X != 0 && incoming.Z != 0;
        _wallTime = oblique && (!reverse || Math.Min(x, z) > _coast) ? double.PositiveInfinity : Math.Min(x, z);
        if (oblique && _wallTime <= _coast)
            Margin += MathF.Sqrt(2) * ArenaSpawns.PlayerRadius / 11;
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

    // Renew an obstructed route while input is unchanged. Absolute
    // response and pivot times survive a transfer to the next blocker.
    internal bool TryRebase(Vector3 start, PlayerMotor motor, double now, out ArenaWalk walk)
    {
        if (motor.WalkVelocity == default && _incoming == default && start == Start &&
            Pivot == Until && !Reversing)
        {
            walk = new ArenaWalk(start, Heading, default, Speed, Math.Max(Depart, now), Until,
                Until, motor, false, Response);
            return true;
        }
        if (now < Response && _incoming != default && _incoming == motor.WalkVelocity)
        {
            float margin = Slides ? Margin - MathF.Sqrt(2) * ArenaSpawns.PlayerRadius / 11 : Margin;
            walk = new ArenaWalk(start, Heading, _second, Speed, now, Pivot, Until, motor,
                true, Response, _incoming, Reversing, Math.Max(0, margin));
            if (FollowsWall && walk.Slides)
                walk = new ArenaWalk(walk, Heading);
            return !FollowsWall || walk.FollowsWall;
        }
        walk = default;
        return false;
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
            return FollowsWall ? Math.Clamp(t - Depart, 0, _coast) : 0;
        double elapsed = Math.Clamp(t - Depart, 0, _coast + _stop);
        double braking = Math.Max(0, elapsed - _coast);
        double travel = elapsed - braking * braking / (2 * _stop);
        return Slides ? travel : Math.Min(_wallTime, travel);
    }

    internal double LengthAt(double t) => _incoming.Length() * IncomingTime(t) +
        FirstDistance(t) + Travel(t - Pivot, _restart) * Speed;

    public Vector3 At(double seconds)
    {
        double t = Math.Min(seconds, Until);
        Vector3 coast = Start + _incoming * (float)IncomingTime(t);
        if (Slides)
            coast = Vector3.Clamp(coast, new Vector3(-Bound), new Vector3(Bound));
        return coast + _first * (float)FirstDistance(t) +
            _second * (float)(Travel(t - Pivot, _restart) * Speed);
    }

    internal bool Intersects(Vector3 centre, float radius, double from, double to)
    {
        if (from > Until || from > to)
            return false;
        radius += Margin;
        if (Slides && from < Depart + _wallTime && to > Depart + _wallTime)
        {
            if (Touches(At(from), Contact, centre, radius))
                return true;
            from = Depart + _wallTime;
        }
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
    internal bool Crosses(Vector3 origin, Vector2 axis, float length, float halfWidth, double from, double to,
        float clearance = ArenaSpawns.PlayerRadius)
    {
        if (from > Until || from > to)
            return false;
        float pad = clearance + Margin;
        if (Slides && from < Depart + _wallTime && to > Depart + _wallTime)
        {
            if (Clips(At(from) - origin, Contact - origin, axis, length, halfWidth, pad))
                return true;
            from = Depart + _wallTime;
        }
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

    // The bash bearing is locked throughout windup, even during stun.
    // Intersect the expanded wedge and reach disc on each straight leg.
    internal bool CrossesBash(Vector3 origin, Vector2 axis, float degrees, float reach, float shove, double from)
    {
        if (from > Until)
            return false;
        float pad = ArenaSpawns.PlayerRadius + Margin + shove;
        if (!Intersects(origin, reach + shove + ArenaSpawns.PlayerRadius, from, Until))
            return false;
        if (degrees > 90)
            return true;
        float radians = degrees * (MathF.PI / 180);
        var side = new Vector2(-axis.Y, axis.X) * MathF.Cos(radians);
        var front = axis * MathF.Sin(radians);
        Vector2 left = front + side, right = front - side;
        Vector3 a = At(from);
        if (Slides && from < Depart + _wallTime)
        {
            if (InWedge(a, Contact, origin, left, right, pad))
                return true;
            a = Contact;
        }
        if (from < Restart && _incoming != default)
        {
            if (InWedge(a, Bend, origin, left, right, pad))
                return true;
            a = Bend;
        }
        if (from < Pivot && Pivot < Until)
        {
            if (InWedge(a, Turn, origin, left, right, pad))
                return true;
            a = Turn;
        }
        return InWedge(a, End, origin, left, right, pad);
    }

    private static bool InWedge(Vector3 a, Vector3 b, Vector3 origin, Vector2 left, Vector2 right, float pad)
    {
        Vector2 start = new(a.X - origin.X, a.Z - origin.Z), delta = new(b.X - a.X, b.Z - a.Z);
        float lo = 0, hi = 1;
        return Clip(Vector2.Dot(start, left), Vector2.Dot(delta, left), -pad, float.PositiveInfinity, ref lo, ref hi) &&
            Clip(Vector2.Dot(start, right), Vector2.Dot(delta, right), -pad, float.PositiveInfinity, ref lo, ref hi);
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
