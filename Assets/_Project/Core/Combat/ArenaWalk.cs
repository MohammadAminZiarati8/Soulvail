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

    internal ArenaWalk(Vector3 start, Vector3 first, Vector3 second, float speed, double depart,
        double pivot, double until, PlayerMotor motor, bool moving)
    {
        Start = start;
        _first = first;
        _second = second;
        Speed = speed;
        Depart = depart;
        Pivot = pivot;
        Until = until;
        _restart = motor.AccelerationSeconds;
        _ramp = moving ? 0 : _restart;
        _brake = pivot < until ? motor.BrakingSeconds : 0;
    }

    internal bool Fits => Pivot >= Depart + _ramp + _brake || Speed == 0;

    // Integral of a linear ramp. Spending the full authored ramp even at partial
    // stick is conservative. Releasing the stick supplies the braking ramp.
    private static double Travel(double t, double ramp) =>
        t <= 0 ? 0 : t < ramp ? t * t / (2 * ramp) : t - ramp * .5;

    private double FirstDistance(double t)
    {
        double first = Travel(Math.Min(t, Pivot) - Depart, _ramp);
        if (_brake > 0)
        {
            double braking = Math.Max(0, Math.Min(t, Pivot) - (Pivot - _brake));
            first -= braking * braking / (2 * _brake);
        }
        return first * Speed;
    }

    internal double LengthAt(double t) => FirstDistance(t) + Travel(t - Pivot, _restart) * Speed;

    public Vector3 At(double seconds)
    {
        double t = Math.Min(seconds, Until);
        return Start + _first * (float)FirstDistance(t) + _second * (float)(Travel(t - Pivot, _restart) * Speed);
    }

    internal bool Intersects(Vector3 centre, float radius, double from, double to)
    {
        if (from > Until || from > to)
            return false;
        Vector3 a = At(from), b = At(to);
        return from < Pivot && to > Pivot
            ? Touches(a, Turn, centre, radius) || Touches(Turn, b, centre, radius)
            : Touches(a, b, centre, radius);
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
