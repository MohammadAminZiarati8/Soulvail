using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Director;
using Soulvail.Core.Run;

namespace Soulvail.Core.Ai;

/// <summary>One major warning at a time. Ownership lasts until the real impact,
/// even if an animation, phase threshold or frame boundary arrives earlier.</summary>
internal sealed class ArenaBossPair
{
    internal Stat Hp { get; } = new(.7f);
    // Part of every paired hop, even after the partner dies. Recovery is a separate handoff.
    internal Stat HopGather { get; } = new(1.25f);
    // Duneclaw.prefab has its own 1.10 m controller and .04 m skin at scale one.
    private readonly Stat _duneClearance = new(1.14f);
    private readonly Stat _recovery = new(1.25f), _walk = new(3.1f);
    private readonly EnemyRegistry _registry;
    private WorldSnapshot _world;
    private int _first, _second, _owner, _waiting;
    private float _ready, _request, _broodReady;

    internal ArenaBossPair(EnemyRegistry registry) => _registry = registry;

    internal void Reset()
    {
        _first = _second = _owner = _waiting = 0;
        _ready = _request = _broodReady = 0;
        _world = null;
    }

    internal void Observe(WorldSnapshot world) => _world = world;

    internal void Bind(EnemyAgent agent)
    {
        Retire(agent.ArenaOrdinal == 1 ? _first : _second);
        if (agent.ArenaOrdinal == 1)
            _first = agent.Id;
        else
            _second = agent.Id;
    }

    internal void Retire(int id)
    {
        if (id == 0)
            return;
        if (id == _first)
            _first = 0;
        if (id == _second)
            _second = 0;
        if (id == _owner)
            _owner = 0;
        if (id == _waiting)
            _waiting = 0;
    }

    internal bool Committed(int id) => _owner == id;

    // Keep ordinary controller movement (including its velocity for projectile lead)
    // on open floor. A ground body under the flight path must not deflect the hop.
    internal bool CrossesBody(EnemyAgent jumper, Vector3 end)
    {
        var start = jumper.Position;
        start.Y = end.Y = 0;
        if (start == end)
            return false;
        float radius = jumper.Spec.BodyRadius * 1.1f;
        // The player and earlier rentals can already have moved this step.
        if (ArenaStrike.Intersects(start, end, _world.PlayerPosition,
            radius + ArenaSpawns.PlayerRadius + _world.PlayerVelocity.Length() * _world.Dt))
            return true;
        foreach (var actor in _registry.Alive)
        {
            if (actor == jumper || !actor.IsAlive)
                continue;
            float other = actor.Behaviour is BossBehaviour { Inner: DuneclawBehaviour }
                ? _duneClearance.Value : actor.Spec.BodyRadius * 1.1f;
            if (ArenaStrike.Intersects(start, end, actor.Position, radius + other + actor.Velocity.Length() * _world.Dt))
                return true;
        }
        return false;
    }

    internal bool AllowPhase(EnemyAgent agent, in EnemyTickContext ctx)
    {
        // A beat must neither erase a visible warning nor create a brood across
        // the escape route. The other threshold stays pending and damageable.
        if (Committed(agent.Id) || agent.Behaviour is BossBehaviour { Inner: CroakerBehaviour { State: CroakerState.Slam } })
            return false;
        if (agent.Behaviour is BossBehaviour { Phase: 0, Inner: DuneclawBehaviour } boss &&
            agent.Health.Fraction <= boss.Spec.Phases[1].EntersBelow)
        {
            int brood = boss.Spec.Phases[1].SummonedBodyCount;
            if (_owner != 0 || ctx.Now < _broodReady || _registry.Capacity - _registry.AliveCount < brood ||
                ctx.Enemies.ArenaSummonRoom - ctx.Enemies.LivingCount() < brood)
                return false;
        }
        int other = agent.Id == _first ? _second : _first;
        return !_registry.TryGet(other, out var partner) || !partner.IsAlive ||
            partner.Behaviour is not BossBehaviour { IsInBeat: true };
    }

    internal bool Reserve(EnemyAgent agent, float now, Vector3 centre, float radius, float warning,
        Vector2 direction = default, float arc = 0)
    {
        bool both = _first != 0 && _second != 0;
        if (_owner != 0 || now < _ready)
        {
            // Renew only while in range. A departed or stunned contender cannot
            // hold the other AI indefinitely.
            if (_waiting == 0 || _waiting == agent.Id || now - _request > .15f)
            {
                _waiting = agent.Id;
                _request = now;
            }
            return false;
        }
        if (both && _waiting != 0 && _waiting != agent.Id && now - _request <= .15f)
            return false;
        _waiting = 0;
        if (!Escape(agent, centre, radius, warning, direction, arc))
            return false;
        _owner = agent.Id;
        return true;
    }

    internal void Impact(int id, float now)
    {
        if (!Committed(id))
            return;
        _owner = 0;
        // Keep a new brood outside the expanding ring, including on the
        // frame the player is still walking through its outer edge.
        if (_registry.TryGet(id, out var actor) &&
            actor.Behaviour is BossBehaviour { Inner: CroakerBehaviour { State: CroakerState.Slam } })
            _broodReady = now + CroakerBehaviour.ShockwaveMaxRadius / CroakerBehaviour.ShockwaveSpeed;
        _ready = _first != 0 && _second != 0 ? now + _recovery.Value : now;
    }

    private bool Escape(EnemyAgent agent, Vector3 centre, float radius, float warning, Vector2 aim, float arc)
    {
        if (_world?.ClearApproach == null)
            return false;
        var start = _world.PlayerPosition;
        start.Y = centre.Y = 0;
        bool hop = agent.Behaviour is BossBehaviour { Inner: CroakerBehaviour } && aim == default;
        bool lash = aim != default && arc == 0;
        var facing = new Vector3(aim.X, 0, aim.Y);
        float cosine = MathF.Cos(arc * MathF.PI / 360);
        // Allow reaction and acceleration. A hop has a second, expanding edge.
        // Walk beyond its 6 m envelope before the leading edge catches up.
        float distance = hop ? 6.35f : _walk.Value * (warning - .3f);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * MathF.PI / 8;
            var step = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            var end = start + step * distance;
            var delta = end - centre;
            if (hop && (delta.LengthSquared() <= 36 ||
                Vector3.DistanceSquared(centre, start + step * (_walk.Value * (warning - .3f))) <= radius * radius))
                continue;
            if (lash ? ArenaStrike.Intersects(centre, centre + facing * CroakerBehaviour.LashLength, end, radius + .15f)
                : delta.LengthSquared() <= (radius + .15f) * (radius + .15f) &&
                (arc == 0 || Vector3.Dot(delta, facing) >= cosine * delta.Length() - .1f))
                continue;
            if (Blocked(start, end) || !_world.ClearApproach(end, start, ArenaSpawns.PlayerRadius))
                continue;
            return true;
        }
        return false;
    }

    private bool Blocked(Vector3 start, Vector3 end)
    {
        foreach (var actor in _registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            // A body already in contact must allow a step away from it.
            if (Vector3.Dot(actor.Position - start, end - start) <= 0)
                continue;
            if (ArenaStrike.Intersects(start, end, actor.Position, actor.Spec.BodyRadius * 1.1f + ArenaSpawns.PlayerRadius))
                return true;
        }
        return false;
    }
}
