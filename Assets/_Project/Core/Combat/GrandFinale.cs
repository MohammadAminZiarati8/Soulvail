using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

public struct FinaleRing
{
    public readonly int ReleaseId;
    public readonly Vector3 Origin;
    public readonly float Range;
    public readonly float Damage;
    public readonly float Push;
    public float Radius { get; internal set; }
    internal int Contacts { get; set; }

    internal FinaleRing(int releaseId, Vector3 origin, float range, float damage, float push)
    {
        ReleaseId = releaseId;
        Origin = origin;
        Range = range;
        Damage = damage;
        Push = push;
        Radius = 0f;
        Contacts = 0;
    }
}

/// <summary>A circular front fixed at the last Twin's launch point, independent of the forward wave.</summary>
internal sealed class GrandFinale
{
    private readonly IDomainEvents _events;
    private readonly IIntentSink _intents;
    private readonly Stat _duration = new(0.25f);
    private readonly FinaleRing[] _rings;
    private readonly int[][] _victims;
    private readonly Vector3[] _previous;
    private int _count;
    private int _ready;

    internal Stat Damage { get; } = new(0f);
    internal Stat Radius { get; } = new(4f);
    internal Stat Push { get; } = new(1.5f);
    internal ReadOnlySpan<FinaleRing> InFlight => _rings.AsSpan(0, _count);

    internal GrandFinale(WeaponSpec spec, IDomainEvents events, IIntentSink intents, int enemyCapacity)
    {
        _events = events;
        _intents = intents;
        // Even a Finale on every release at the crescent pool's peak rate fits, plus this tick's launch.
        int capacity = 1 + (int)MathF.Ceiling(MathF.Max(20f, spec.SwingsPerSecond) * _duration.Value);
        _rings = new FinaleRing[capacity];
        _victims = new int[capacity][];
        for (int i = 0; i < capacity; i++)
        {
            _victims[i] = new int[enemyCapacity];
        }
        _previous = new Vector3[enemyCapacity];
    }

    internal void Release(int id, Vector3 origin, float weaponDamage)
    {
        float damage = PlayerCombat.ShotDamage(weaponDamage * Damage.Value);
        float radius = Radius.Value;
        if (!(damage > 0f && radius > 0f) || !float.IsFinite(radius))
        {
            return;
        }
        if (_count == _rings.Length)
        {
            throw new InvalidOperationException("Grand Finale capacity exceeded.");
        }

        var ring = new FinaleRing(id, origin, radius, damage, Push.Value);
        _rings[_count++] = ring;
        _events.Publish(new GrandFinaleStarted(ring));
    }

    internal void Clear() => _ready = _count = 0;

    internal void BeforeIngest(ReadOnlySpan<EnemyAgent> agents)
    {
        if (_ready == 0)
        {
            return;
        }
        for (int i = 0; i < agents.Length; i++)
        {
            _previous[i] = agents[i].Position;
        }
    }

    internal void Tick(WorldSnapshot world, float now, EnemySystem enemies, PlayerCombat player)
    {
        int kept = 0;
        for (int i = 0; i < _count; i++)
        {
            ref FinaleRing ring = ref _rings[i];
            if (i < _ready && world.Dt > 0f)
            {
                float stride = ring.Range * (world.Dt / _duration.Value);
                Step(ref ring, _victims[i], stride, world, now, enemies, player);
                if (_count == 0)
                {
                    return; // A lethal explosion cancelled every flight.
                }
                ring.Radius = MathF.Min(ring.Range, ring.Radius + stride);
                if (ring.Radius >= ring.Range)
                {
                    _events.Publish(new GrandFinaleEnded(ring.ReleaseId));
                    continue;
                }
            }

            if (kept != i)
            {
                _rings[kept] = ring;
                (_victims[kept], _victims[i]) = (_victims[i], _victims[kept]);
            }
            kept++;
        }
        _ready = _count = kept;
    }

    private void Step(ref FinaleRing ring, int[] victims, float stride, WorldSnapshot world, float now,
        EnemySystem enemies, PlayerCombat player)
    {
        float limit = MathF.Min(1f, (ring.Range - ring.Radius) / stride);
        ReadOnlySpan<EnemyAgent> agents = enemies.Registry.Alive;
        for (int i = 0; i < agents.Length; i++)
        {
            EnemyAgent agent = agents[i];
            if (!agent.IsAlive || !agent.IsVulnerable || agent.IsHidden
                || victims.AsSpan(0, ring.Contacts).IndexOf(agent.Id) >= 0)
            {
                continue;
            }

            Vector3 offset = _previous[i] - ring.Origin;
            Vector3 motion = agent.Position - _previous[i];
            offset.Y = motion.Y = 0f;
            float time = FirstContact(offset, motion, ring.Radius, stride, agent.Spec.BodyRadius);
            if (!(time <= limit))
            {
                continue;
            }

            // A covered or guarded contact is spent too. Other sectors keep expanding.
            if (ring.Contacts == victims.Length)
            {
                int live = 0;
                for (int j = 0; j < victims.Length; j++)
                {
                    if (enemies.Registry.TryGet(victims[j], out _))
                    {
                        victims[live++] = victims[j];
                    }
                }
                ring.Contacts = live;
            }
            victims[ring.Contacts++] = agent.Id;
            Vector3 at = offset + motion * time;
            Vector3 point = ring.Origin + at;
            bool covered = world.TraceCover != null ? world.TraceCover(ring.Origin, point).HasValue
                : world.TraceWaveCover != null ? world.TraceWaveCover(ring.Origin, point, 0f).HasValue
                : agent.Blackboard.IsBehindCover;
            if (covered)
            {
                continue;
            }

            Vector3 away = at.LengthSquared() > 0f ? Vector3.Normalize(at) : Vector3.Zero;
            DamageResult result = enemies.ApplyHeroDamage(agent.Id, ring.Damage, now, player,
                world.PlayerPosition, -away);
            if (player.IsDead)
            {
                return;
            }
            if (!(result.Applied > 0f))
            {
                continue;
            }

            _events.Publish(new GrandFinaleHit(ring.ReleaseId, agent.Id, point, result));
            if (ring.Push > 0f && float.IsFinite(ring.Push) && enemies.IsLight(agent.Id))
            {
                Vector2 direction = away == Vector3.Zero ? Vector2.UnitY : new Vector2(away.X, away.Z);
                _intents.EnemyKnockback(new EnemyKnockbackIntent(agent.Id, direction, ring.Push));
            }
        }
    }

    // Sweep the body against the near or far edge of the expanding front. A moving body can
    // cross both edges in one frame, or catch the ring from inside after it passed.
    private static float FirstContact(Vector3 offset, Vector3 motion, float radius, float stride, float body)
    {
        float distance = offset.Length();
        if (MathF.Abs(distance - radius) <= body)
        {
            return 0f;
        }

        double edge = distance > radius ? radius + body : radius - body;
        // |offset + t * motion|^2 = (edge + t * stride)^2.
        double a = motion.LengthSquared() - (double)stride * stride;
        double b = Vector3.Dot(offset, motion) - edge * stride;
        double c = offset.LengthSquared() - edge * edge;
        double discriminant = b * b - a * c;
        if (discriminant < 0)
        {
            return float.PositiveInfinity;
        }
        double root = Math.Sqrt(discriminant);
        double divisor = c > 0 ? -b + root : -b - root;
        return c * divisor > 0 ? (float)(c / divisor) : float.PositiveInfinity;
    }
}
