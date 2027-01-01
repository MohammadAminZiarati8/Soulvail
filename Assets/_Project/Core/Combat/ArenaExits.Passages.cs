using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

public sealed partial class ArenaExits
{
    // A prior approach remains a commitment even if another controller can
    // divert it. A clear line can certify a passage. An occupied line can
    // only protect a departure pending the actual contact observations.
    private struct Passage
    {
        internal readonly int Owner;
        internal readonly Vector3 Start, End;
        internal readonly float Radius;
        private Vector3 _contact;
        private float _remaining;

        internal Passage(EnemyAgent actor, float radius, Vector2 axis, float length)
        {
            Owner = actor.Id;
            Radius = radius;
            Start = new Vector3(actor.Position.X, 0, actor.Position.Z);
            End = Start + new Vector3(axis.X, 0, axis.Y) * length;
            _contact = default;
            _remaining = 0;
        }

        internal bool OnLine(Vector3 point, float radius) =>
            Owner != 0 && (Start == End ? Distance(Start, point) <= Radius + radius :
                ArenaStrike.Intersects(Start, End, point, Radius + radius));

        internal bool Blocks(Vector3 point, float radius) => OnLine(point, radius) ||
            _remaining > 0 && Distance(point, _contact) <= _remaining + Radius + radius;

        // Split at entry into the inflated occupant disc. Beyond that point
        // reserve the unspent travel in ANY direction, including a short
        // stop. Rebuild from the actual pose before each new AI decision.
        internal void Obstruct(Vector3 point, float radius)
        {
            if (!OnLine(point, radius))
                return;
            Vector3 line = End - Start;
            float length = line.Length();
            if (!(length > 0))
                return;
            Vector3 axis = line / length;
            Vector3 offset = point - Start;
            offset.Y = 0;
            float along = Vector3.Dot(offset, axis);
            float across = axis.X * offset.Z - axis.Z * offset.X;
            float sum = Radius + radius;
            float entry = Math.Max(0, along - MathF.Sqrt(Math.Max(0, sum * sum - across * across)));
            if (length - entry > _remaining)
            {
                _contact = Start + axis * entry;
                _remaining = length - entry;
            }
        }

        internal void Refresh(RunState state, bool follow)
        {
            if (Owner == 0)
                return;
            if (!state.Enemies.Registry.TryGet(Owner, out var actor) || !actor.IsAlive ||
                actor.Behaviour is not (LungerBehaviour { State: LungerState.Windup or LungerState.Dash } or
                    ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air }))
            {
                this = default;
                return;
            }
            if (!follow || actor.Behaviour is not ChaserBehaviour leap)
                return;
            var target = leap.LeapTarget - actor.Position;
            var delta = new Vector2(target.X, target.Z);
            bool air = leap.State == ChaserState.Air;
            float length = air ? leap.FlightSpan : delta.Length();
            Vector2 axis = air ? leap.FlightDirection : length > 0 ? delta / length : default;
            // A blocked slide may stop anywhere short of its intended end.
            // In crouch the line converges back on the locked target. In air
            // the displacement translates the whole remaining line.
            this = new Passage(actor, actor.Spec.BodyRadius * 1.1f + actor.RemainingShove, axis,
                length + (air ? actor.RemainingShove : 0));
        }
    }

    private struct Passages
    {
        internal Passage First, Second;
        internal bool Owns(int id) => First.Owner == id || Second.Owner == id;
        internal bool Blocks(Vector3 point, float radius) => First.Blocks(point, radius) || Second.Blocks(point, radius);
        internal bool OnLine(Vector3 point, float radius) => First.OnLine(point, radius) || Second.OnLine(point, radius);
    }

    // Only the rentals obstructing this approach at commitment can continue
    // moving inside it. Separation, death or a different rental ends that
    // permission. It never lets a new tell, shove or walk crossing through.
    private readonly int[] _occupants = new int[ArenaRules.BodyLimit];
    private int _occupantCount;

    private bool Occupant(int id)
    {
        for (int i = 0; i < _occupantCount; i++)
            if (_occupants[i] == id)
                return true;
        return false;
    }

    private void FollowPassages(RunState state, bool install)
    {
        bool follow = _priorOwner != 0 && (_passage.Owns(_priorOwner) ||
            _otherOwner != 0 && _passage.Owns(_otherOwner));
        _passage.First.Refresh(state, follow);
        _passage.Second.Refresh(state, follow);
        if (!follow)
        {
            _occupantCount = 0;
            return;
        }
        if (install)
            _occupantCount = 0;
        for (int i = _occupantCount - 1; i >= 0; i--)
            if (!state.Enemies.Registry.TryGet(_occupants[i], out var body) || !body.IsAlive ||
                !_passage.OnLine(body.Position, body.Spec.BodyRadius * 1.1f + body.RemainingShove))
                _occupants[i] = _occupants[--_occupantCount];
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive || _passage.Owns(actor.Id))
                continue;
            float body = actor.Spec.BodyRadius * 1.1f + actor.RemainingShove;
            if (install && _occupantCount < _occupants.Length && _passage.OnLine(actor.Position, body))
                _occupants[_occupantCount++] = actor.Id;
            float reach = body + Math.Max(actor.Velocity.Length(), actor.MoveSpeed.Value) * (float)StepAllowance;
            _passage.First.Obstruct(actor.Position, reach);
            _passage.Second.Obstruct(actor.Position, reach);
        }
        if (_passage.First.Owner == 0 || _passage.Second.Owner == 0)
            return;
        // The two locked bodies may also stop one another.
        _passage.First.Obstruct(_passage.Second.End, _passage.Second.Radius);
        _passage.Second.Obstruct(_passage.First.End, _passage.First.Radius);
    }

    // Use the relative approach normal, independent of registry order and
    // orientation. Prefer the side of an offset occupant, away from the
    // possible deflection. Both departures still pass the full walk checks.
    private static Vector3 CrossingNormal(RunState state, Vector3 start)
    {
        Vector3 first = default, second = default;
        int approaches = 0;
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive || actor.Behaviour is not ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air, AimedAtHero: true })
                continue;
            if (++approaches == 1)
                first = actor.Position;
            else
            {
                second = actor.Position;
                break;
            }
        }
        if (approaches < 2)
            return default;
        Vector3 line = second - first;
        if (line.X == 0 && line.Z == 0)
            return default;
        Vector3 normal = Vector3.Normalize(new Vector3(-line.Z, 0, line.X));
        if (normal.Z < 0 || normal.Z == 0 && normal.X < 0)
            normal = -normal;
        float offset = Vector3.Dot(start - first, normal);
        foreach (var actor in state.Enemies.Registry.Alive)
        {
            if (actor.IsAlive && actor.Behaviour is not ChaserBehaviour { State: ChaserState.Crouch or ChaserState.Air } &&
                ArenaStrike.Intersects(first, second, actor.Position, actor.Spec.BodyRadius * 1.1f + ArenaSpawns.PlayerRadius))
                offset += Vector3.Dot(actor.Position - first, normal);
        }
        return offset < 0 ? -normal : normal;
    }
}
