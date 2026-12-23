using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

public enum CrescentSource { Other, Basic, Trance, Crosswind, CrosswindCentre, Razor, Fan }

public struct CrescentWave
{
    public readonly int ReleaseId;
    public readonly CrescentSource Source;
    public readonly CrescentStroke Stroke;
    public readonly Vector3 Origin;
    public readonly Vector3 Direction;
    public readonly float Damage;
    public readonly float Range;
    public readonly float Speed;
    public readonly float HalfWidth;
    public readonly int HitLimit;
    internal double Distance { get; set; }
    public float Travelled => (float)Distance;
    public int Hits { get; internal set; }
    internal int ContactCount { get; set; }
    public Vector3 Position => Origin + Direction * Travelled;

    internal CrescentWave(int releaseId, CrescentSource source, CrescentStroke stroke, Vector3 origin, Vector3 direction,
        float damage, float range, float speed, float halfWidth, int hitLimit)
    {
        ReleaseId = releaseId;
        Source = source;
        Stroke = stroke;
        Origin = origin;
        Direction = direction;
        Damage = damage;
        Range = range;
        Speed = speed;
        HalfWidth = halfWidth;
        HitLimit = hitLimit;
        Distance = 0d;
        Hits = 0;
        ContactCount = 0;
    }
}

/// <summary>Forward-only cutting edges. Process in release order, including after a flight retires.</summary>
public sealed class CrescentWaveSystem
{
    private readonly IDomainEvents _events;
    private readonly CrescentWave[] _waves;
    private readonly int[][] _victims;
    private readonly Vector3[] _previous;
    private readonly (int Id, float Distance)[] _contacts;
    private int _count;
    private int _ready;

    // Allow every stroke to be a Twin, even in the 20/s stress kit with both speed
    // bonuses. The faster Razors fit inside the primary lifetime. Prewarm the same
    // bound in the view, including one complete release before this step's expiry.
    public static int CapacityFor(WeaponSpec spec)
    {
        float peak = MathF.Max(20f, spec.SwingsPerSecond * 1.25f);
        int draws = 1 + (int)MathF.Ceiling(peak * (spec.Range + 2f) / spec.ShotSpeed);
        return 4 * draws + DervishCast.FlightCapacity(spec);
    }

    internal CrescentWaveSystem(WeaponSpec spec, IDomainEvents events, int enemyCapacity)
    {
        _events = events;
        int capacity = CapacityFor(spec);
        _waves = new CrescentWave[capacity];
        _victims = new int[capacity][];
        for (int i = 0; i < capacity; i++)
        {
            // Applied victims are capped by the flight hit limit. Even a fully blocked contact must be
            // remembered, since repeated attempts could reflect or consume shields twice.
            _victims[i] = new int[Math.Max(spec.TwinHits, enemyCapacity)];
        }
        _previous = new Vector3[enemyCapacity];
        _contacts = new (int, float)[enemyCapacity];
    }

    public ReadOnlySpan<CrescentWave> InFlight => _waves.AsSpan(0, _count);

    public static bool CountsAsHit(in DamageResult result) => result.Applied > 0f;

    internal void Clear() => _ready = _count = 0;

    // Registry order is stable from ingest to the death drain. Capture actual motion, even on a turn.
    public void BeforeIngest(ReadOnlySpan<EnemyAgent> enemies)
    {
        if (_ready == 0)
        {
            return;
        }
        for (int i = 0; i < enemies.Length; i++)
        {
            _previous[i] = enemies[i].Position;
        }
    }

    internal void Release(CrescentWave wave)
    {
        if (_count == _waves.Length)
        {
            throw new InvalidOperationException("Crescent flight capacity exceeded.");
        }
        _waves[_count++] = wave;
        _events.Publish(new CrescentReleased(wave));
    }

    public void Tick(WorldSnapshot world, float now, EnemySystem enemies, PlayerCombat player)
    {
        // Only the prefix present at the end of the last step can move, even for pre-combat casts.
        int kept = 0;
        for (int i = 0; i < _count; i++)
        {
            if (i < _ready && Step(ref _waves[i], _victims[i], world, now, enemies, player))
            {
                if (_count == 0)
                {
                    return; // A lethal explosion cleared even the flights already compacted.
                }
                continue;
            }
            if (i != kept)
            {
                _waves[kept] = _waves[i];
                (_victims[kept], _victims[i]) = (_victims[i], _victims[kept]);
            }
            kept++;
        }
        _ready = _count = kept;
    }

    private bool Step(ref CrescentWave wave, int[] victims, WorldSnapshot world, float now,
        EnemySystem enemies, PlayerCombat player)
    {
        // Accumulating float strides can leave a one-second wave alive for an extra tick.
        // Sweep between the same rounded endpoints the view draws, including the last contact.
        double next = wave.Distance + (double)world.Dt * wave.Speed;
        float stride = (float)next - wave.Travelled;
        if (!(stride > 0f))
        {
            return false;
        }
        float remaining = wave.Range - wave.Travelled;
        float length = MathF.Min(stride, remaining);
        Vector3 start = wave.Position;
        float? wall = world.TraceWaveCover?.Invoke(start, start + wave.Direction * length, wave.HalfWidth);
        int count = 0;
        ReadOnlySpan<EnemyAgent> agents = enemies.Registry.Alive;
        for (int i = 0; i < agents.Length; i++)
        {
            EnemyAgent agent = agents[i];
            if (!agent.IsAlive || !agent.IsVulnerable || agent.IsHidden
                || victims.AsSpan(0, wave.ContactCount).IndexOf(agent.Id) >= 0)
            {
                continue;
            }
            float distance = FirstContact(_previous[i] - start, agent.Position - _previous[i],
                wave.Direction, stride, wave.HalfWidth, agent.Spec.BodyRadius);
            // At equal distances solid cover wins. The final metre of range is inclusive.
            if (distance <= length && distance < (wall ?? float.PositiveInfinity))
            {
                int slot = count++;
                while (slot > 0)
                {
                    var prior = _contacts[slot - 1];
                    if (prior.Distance < distance || (prior.Distance == distance && prior.Id < agent.Id))
                    {
                        break;
                    }
                    _contacts[slot--] = prior;
                }
                _contacts[slot] = (agent.Id, distance);
            }
        }

        for (int i = 0; i < count; i++)
        {
            var contact = _contacts[i];
            if (wave.ContactCount == victims.Length)
            {
                // A new spawn replaced an earlier body during this flight. IDs never recur.
                int live = 0;
                for (int j = 0; j < victims.Length; j++)
                {
                    if (enemies.Registry.TryGet(victims[j], out _))
                    {
                        victims[live++] = victims[j];
                    }
                }
                wave.ContactCount = live;
            }
            victims[wave.ContactCount++] = contact.Id;
            DamageResult result = enemies.ApplyHeroDamage(contact.Id, wave.Damage, now, player,
                world.PlayerPosition, -wave.Direction);
            if (player.IsDead)
            {
                return true;
            }
            if (!CountsAsHit(result))
            {
                continue;
            }
            wave.Hits++;
            _events.Publish(new CrescentHit(wave.ReleaseId, wave.Source, contact.Id,
                start + wave.Direction * contact.Distance, result, wave.Hits == 1));
            if (wave.Hits == 1)
            {
                player.Dervish.Flow.FirstHit(wave);
                player.Dervish.Rhythm.Settle(wave);
            }
            if (wave.Hits == wave.HitLimit)
            {
                wave.Distance = wave.Travelled + contact.Distance;
                return End(wave, CrescentEnd.HitLimit, player);
            }
        }

        if (wall is float blocked && blocked <= length)
        {
            wave.Distance = wave.Travelled + blocked;
            return End(wave, CrescentEnd.Cover, player);
        }
        if (stride >= remaining)
        {
            wave.Distance = wave.Range;
            return End(wave, CrescentEnd.Range, player);
        }
        wave.Distance = next;
        return false;
    }

    // Clear and lethal interruption deliberately bypass terminal settlement.
    private bool End(in CrescentWave wave, CrescentEnd reason, PlayerCombat player)
    {
        if (wave.Hits == 0)
            player.Dervish.Rhythm.Settle(wave);
        _events.Publish(new CrescentEnded(wave, reason));
        return true;
    }

    // In the edge's moving frame the body centre crosses a capsule: two straight faces
    // and a radius-sized circle at each tip. Convert first entry time back to wave metres.
    private static float FirstContact(Vector3 offset, Vector3 motion, Vector3 direction,
        float stride, float width, float radius)
    {
        Vector3 side = new(direction.Z, 0f, -direction.X);
        float x = Vector3.Dot(offset, side);
        float z = Vector3.Dot(offset, direction);
        float dx = Vector3.Dot(motion, side);
        float dz = Vector3.Dot(motion, direction) - stride;
        float beyond = MathF.Max(0f, MathF.Abs(x) - width);
        if (beyond * beyond + z * z <= radius * radius)
        {
            return 0f;
        }
        if (z * dz < 0f)
        {
            float t = (MathF.Abs(z) - radius) / MathF.Abs(dz);
            if (t >= 0f && MathF.Abs(x + dx * t) <= width)
            {
                return t * stride;
            }
        }
        return stride * MathF.Min(Tip(x - width, z, dx, dz, radius), Tip(x + width, z, dx, dz, radius));
    }

    private static float Tip(float x, float z, float dx, float dz, float radius)
    {
        double dot = (double)x * dx + (double)z * dz;
        double speedSquared = (double)dx * dx + (double)dz * dz;
        double cross = (double)x * dz - (double)z * dx;
        double discriminant = (double)radius * radius * speedSquared - cross * cross;
        return dot < 0 && discriminant >= 0
            ? (float)((-dot - Math.Sqrt(discriminant)) / speedSquared)
            : float.PositiveInfinity;
    }
}
