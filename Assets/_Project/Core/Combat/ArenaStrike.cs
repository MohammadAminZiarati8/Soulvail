using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

/// <summary>One renewable appointment on the bare Arena floor. Never follows the player.</summary>
internal sealed class ArenaStrike
{
    private readonly Stat _width = new(2.5f), _length = new(10), _damage = new(8);
    private readonly Stat _warning = new(1.5f), _fade = new(.5f), _interval = new(6);
    private readonly Stat _walk = new(3), _limit = new(4);
    private readonly IDomainEvents _events;
    private StrikePhase _phase;
    private Vector3 _centre, _start, _exit;
    private bool _across;
    private int _impacts;
    private double _since, _next;

    internal ArenaStrike(IDomainEvents events) => _events = events;

    internal void Reset()
    {
        if (_phase != StrikePhase.Hidden)
            Show(StrikePhase.Hidden, 0);
        _impacts = 0;
        _next = 1.5;
    }

    private void Show(StrikePhase phase, float progress)
    {
        _phase = phase;
        _events.Publish(new ArenaStrikeCue(phase, _centre, _across, _width.Value, _length.Value, progress));
    }

    internal void Tick(double elapsed, WorldSnapshot world, RunState state, bool otherGroundAttack)
    {
        double age = elapsed - _since;
        if (_phase == StrikePhase.Fade)
        {
            if (age >= _fade.Value)
                Show(StrikePhase.Hidden, 0);
            else
                Show(StrikePhase.Fade, (float)(age / _fade.Value));
            return;
        }

        if (_phase == StrikePhase.Hidden)
        {
            if (_impacts >= _limit.Value || elapsed < _next)
                return;
            _next = elapsed + .25;
            if (otherGroundAttack || world.ClearApproach == null || !LockRoute(world, state))
                return;
            _since = elapsed;
            Show(StrikePhase.Warning, 0);
            return;
        }

        // A later windup can invalidate the walk we promised at lock. Withdraw
        // the cue instead of steering the footprint or silently changing sides.
        if (otherGroundAttack || !Clear(state, (float)Math.Max(0, _warning.Value - age)))
        {
            _next = elapsed + 1;
            Show(StrikePhase.Hidden, 0);
            return;
        }
        if (age < _warning.Value)
        {
            Show(StrikePhase.Warning, (float)(age / _warning.Value));
            return;
        }

        _impacts++;
        _since = elapsed;
        _next = elapsed + _interval.Value - _warning.Value;
        Show(StrikePhase.Fade, 0);
        if (Contains(world.PlayerPosition))
            state.Combat.ApplyDamage(_damage.Value, state.Time);
    }

    private bool Contains(Vector3 point)
    {
        var axis = _across ? Vector3.UnitX : Vector3.UnitZ;
        return LaneSystem.Contains(_centre - axis * (_length.Value * .5f),
            new Vector2(axis.X, axis.Z), _length.Value, _width.Value * .5f, point);
    }

    private bool LockRoute(WorldSnapshot world, RunState state)
    {
        const float radius = ArenaSpawns.PlayerRadius;
        const float edge = 18 - radius;
        _start = world.PlayerPosition;
        _start.Y = 0;
        if (!(MathF.Abs(_start.X) <= edge && MathF.Abs(_start.Z) <= edge))
            return false;

        // Leave 0.4 s for reaction, reversal (0.12 s at baseline) and frame boundaries.
        float travel = Math.Min(_walk.Value, state.Motor.Speed.Value) * (_warning.Value - .4f);
        for (int turn = 0; turn < 2; turn++)
        {
            _across = (_impacts + turn) % 2 != 0;
            var along = _across ? Vector3.UnitX : Vector3.UnitZ;
            var side = _across ? Vector3.UnitZ : Vector3.UnitX;
            float half = _width.Value * .5f;
            var extent = along * (18 - _length.Value * .5f) + side * (18 - half);
            _centre = Vector3.Clamp(_start, -extent, extent);
            // At a corner step slightly inwards along the strip too, away from the navmesh seam.
            float inset = Math.Clamp(Vector3.Dot(_start, along), -16, 16) - Vector3.Dot(_start, along);
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                _exit = _centre + side * (sign * (half + radius + .15f));
                _exit += along * (Vector3.Dot(_start - _centre, along) + inset);
                if (MathF.Abs(_exit.X) <= edge && MathF.Abs(_exit.Z) <= edge &&
                    Vector3.Distance(_start, _exit) <= travel && Clear(state, _warning.Value) &&
                    world.ClearApproach(_exit, _start, radius))
                    return true;
            }
        }
        return false;
    }

    private bool Clear(RunState state, float remaining)
    {
        if (state.Motor.IsHeld || state.Combat.IsHeld ||
            state.Projectiles.ThreatensWalk(_start, _exit, state.Time + remaining))
            return false;
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            if (actor.PendingBoltLanding.HasValue ||
                actor.Behaviour is SpitterBehaviour { State: SpitterState.Aim } && CanArrive(actor, remaining) ||
                actor.Behaviour is ChaserBehaviour chaser && chaser.LeapRemaining <= remaining + .1f)
                return false;
            float exclusion = actor.Spec.BodyRadius * 1.1f + ArenaSpawns.PlayerRadius;
            if (actor.Spec.Behaviour is EnemyBehaviourKind.Chaser or EnemyBehaviourKind.Bulwark)
                exclusion = Math.Max(exclusion, actor.Spec.Reach * ChaserBehaviour.WindupCancelReachMultiplier);
            if (Intersects(_start, _exit, actor.Position, exclusion))
                return false;
        }
        return true;
    }

    // During aim the target still moves. Bound every possible landing by
    // windup plus flight, then use the exact landing disc after release.
    private bool CanArrive(EnemyAgent actor, float remaining)
    {
        float flight = remaining - Math.Max(0, actor.Spec.WindupTime - actor.Blackboard.StateTimer);
        var shot = actor.Spec.Projectile;
        return flight >= 0 && Intersects(_start, _exit, actor.Position, shot.Radius + flight * shot.Speed);
    }

    internal static bool Intersects(Vector3 start, Vector3 end, Vector3 point, float radius)
    {
        point.Y = 0;
        var path = end - start;
        float t = Math.Clamp(Vector3.Dot(point - start, path) / path.LengthSquared(), 0, 1);
        return Vector3.DistanceSquared(start + path * t, point) <= radius * radius;
    }
}
