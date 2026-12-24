using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using static Soulvail.Core.Director.SpawnDirector;

namespace Soulvail.Core.Director;

/// <summary>One opening on AR09's fixed floor. No clock or random source outside the supplied facts.</summary>
public sealed class ArenaSpawns : IDisposable
{
    public const float WarningSeconds = 1f;
    private const float PlayerRadius = .495f;
    private const float WalkClear = 2f;
    private const int Pads = 12;

    private struct Slot
    {
        public ArenaArrival Entry;
        public float Radius;
        public bool Ranged;
        public int Marker;
        public Vector3 Position;
        public double Warned;
        public double Requested;
        public bool Displaced;
        public bool Reported;
        public int EnemyId;
    }

    private readonly Slot[] _slots = new Slot[ArenaPlan.MaxArrivals];
    private readonly double[] _cooldown = new double[Pads];
    private readonly EnemySystem _enemies;
    private readonly IDomainEvents _events;
    private int _wave, _count, _cap, _split, _budget;
    private bool _second, _disposed;
    private double _now, _nextSignal, _nextBody, _firstSignal;

    public ArenaSpawns(EnemySystem enemies, IDomainEvents events)
    {
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _events = events ?? throw new ArgumentNullException(nameof(events));
    }

    public int Pending { get; private set; }
    public int Released { get; private set; }
    public int Relocations { get; private set; }
    public int FullScans { get; private set; }
    public int EnemyId(int ordinal) => ordinal > 0 && ordinal <= Released ? _slots[ordinal - 1].EnemyId : 0;

    public void Begin(ArenaWavePlan plan, WorldSnapshot world)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ArenaSpawns));
        if (plan == null || plan.Count == 0 || _enemies.Depth != 1 || _enemies.Registry.Capacity < plan.Cap)
            throw new ArgumentException("Expected an opening at base depth with sufficient capacity.");
        Cancel();
        _wave = plan.Wave;
        _cap = plan.Cap;
        _budget = plan.Budget;
        _split = 0;
        foreach (ArenaArrival entry in plan.Arrivals)
        {
            var spec = _enemies.Enemy(entry.Id);
            if (entry.Group == 1)
                _split++;
            _slots[_count++] = new Slot
            {
                Entry = entry,
                Radius = spec.BodyRadius * 1.1f,
                Ranged = spec.Behaviour == EnemyBehaviourKind.Spitter,
                Marker = -1,
                Requested = -1
            };
        }
        _second = false;
        Relocations = FullScans = 0;
        _now = _nextSignal = _nextBody = 0;
        _firstSignal = -1;
        Advance(world);
    }

    /// <summary>Held pause omits Tick. A zero-delta frame also freezes the exact reservation.</summary>
    public void Tick(WorldSnapshot world)
    {
        if (Released >= _count || !(world.Dt > 0) || !float.IsFinite(world.Dt))
            return;
        _now += world.Dt;
        Advance(world);
    }

    public void Cancel()
    {
        for (int i = Released; i < _count; i++)
            Withdraw(ref _slots[i]);
        Array.Clear(_cooldown, 0, Pads);
        _count = Released = 0;
    }

    public void Dispose()
    {
        Cancel();
        _disposed = true;
    }

    private void Advance(WorldSnapshot world)
    {
        bool valid = ValidFloor(world) && _enemies.Depth == 1;
        int available = Math.Min(_cap - _enemies.LivingCount() - Math.Clamp(world.HostileClaims, 0, _cap),
            _enemies.Registry.Capacity - _enemies.Registry.AliveCount);
        int limit = _split;
        if (_split < _count && (_second || SecondEligible()))
        {
            _second = true;
            limit = _count;
        }

        // Preserve the oldest claims if summons arrived in the same frame.
        for (int i = limit - 1; i >= Released && Pending > available; i--)
            Withdraw(ref _slots[i]);

        for (int i = Released; i < limit; i++)
        {
            ref Slot s = ref _slots[i];
            if (s.Marker < 0)
                continue;
            if (!valid || !WithinPressure(i) || !Safe(world, i, s.Marker))
            {
                Withdraw(ref s);
                s.Displaced = true;
                Relocations++;
                continue;
            }
            double age = _now - s.Warned;
            if (i == Released && age >= WarningSeconds && _now >= _nextBody)
            {
                _cooldown[s.Marker] = _now + WarningSeconds;
                Withdraw(ref s);
                s.EnemyId = _enemies.Spawn(s.Entry.Id, s.Position).Id;
                Released++;
                available--;
                _nextBody = _now + SpawnInterval;
            }
            else
                _events.Publish(new ArenaWarning(i + 1, s.Position, (float)Math.Min(1, age / WarningSeconds)));
        }

        if (Released >= limit || _now < _nextSignal)
            return;
        for (int i = Released; i < limit; i++)
        {
            ref Slot slot = ref _slots[i];
            if (slot.Marker >= 0)
                continue;
            if (available <= 0)
                return;
            if (slot.Requested < 0)
                slot.Requested = _now;
            double waited = _now - slot.Requested;
            int marker = valid && Pending < available && WithinPressure(i) ? Select(world, i, waited >= 2) : -1;
            // A later ordinal cannot release first. It must not hold the only recoverable
            // pad or population slot while the head waits for it.
            if (marker < 0 && valid && i == Released && Pending > 0)
            {
                for (int j = i + 1; j < limit; j++)
                    Withdraw(ref _slots[j]);
                if (WithinPressure(i))
                    marker = Select(world, i, waited >= 2);
            }
            if (!slot.Reported && waited > 3)
            {
                _events.Publish(new ArenaPlacementStalled(_wave, i + 1, (float)waited));
                slot.Reported = true;
            }
            if (marker >= 0)
            {
                if (_firstSignal < 0)
                    _firstSignal = _now;
                slot.Marker = marker;
                slot.Position = world.SpawnPoints[marker];
                slot.Warned = _now;
                Pending++;
                _events.Publish(new ArenaWarning(i + 1, slot.Position, 0));
                _nextSignal = _now + SpawnInterval;
            }
            break;
        }
    }

    private bool SecondEligible()
    {
        if (_firstSignal < 0 || _now - _firstSignal < 3)
            return false;
        if (_now - _firstSignal >= _slots[_split].Entry.Delay)
            return true;
        int remaining = 0;
        for (int i = 0; i < _split; i++)
            if (_slots[i].EnemyId == 0 || _enemies.Registry.TryGet(_slots[i].EnemyId, out var agent) && agent.IsAlive)
                remaining++;
        return remaining * 100 <= _split * 45;
    }

    private void Withdraw(ref Slot slot)
    {
        if (slot.Marker < 0)
            return;
        slot.Marker = -1;
        Pending--;
        _events.Publish(new ArenaWarning(slot.Entry.Ordinal, slot.Position, -1));
    }

    private int Select(WorldSnapshot world, int index, bool scan)
    {
        if (scan)
            FullScans++;
        int first = (int)_slots[index].Entry.Sector;
        // A trailing Frog can briefly wait for its own line to advance. A displaced
        // warning or a camper at the lead gets an immediate alternate.
        int candidates = _wave == 1 && index >= 3 && !scan && !_slots[index].Displaced ? 3 : Pads;
        for (int n = 0; n < candidates; n++)
        {
            // Centre then wings for the lead. Rotate for following bodies, then try neighbouring edges.
            int offset = (n / 3) switch { 0 => 0, 1 => 1, 2 => 3, _ => 2 };
            int pad = scan ? n : (first + offset) % 4 * 3 + (index + 1 + n) % 3;
            if (Safe(world, index, pad))
                return pad;
        }
        return -1;
    }

    private bool WithinPressure(int index)
    {
        long cost = _slots[index].Entry.Price;
        int shooters = _slots[index].Ranged ? 1 : 0;
        foreach (EnemyAgent actor in _enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            cost += actor.Spec.ThreatCost;
            if (actor.Spec.Behaviour == EnemyBehaviourKind.Spitter)
                shooters++;
        }
        for (int i = Released; i < _count; i++)
        {
            if (i == index || _slots[i].Marker < 0)
                continue;
            cost += _slots[i].Entry.Price;
            if (_slots[i].Ranged)
                shooters++;
        }
        return cost <= _budget && shooters <= 3;
    }

    private bool Safe(WorldSnapshot world, int index, int pad)
    {
        Vector3 p = world.SpawnPoints[pad];
        float radius = _slots[index].Radius;
        if (_cooldown[pad] > _now || !Apart(p, world.PlayerPosition, MinPlayerDistance, radius + PlayerRadius))
            return false;
        int edges = 1 << (pad / 3);
        for (int i = Released; i < _count; i++)
        {
            ref Slot other = ref _slots[i];
            if (i == index || other.Marker < 0)
                continue;
            if (!Apart(p, other.Position, MinSpawnSeparation, radius + other.Radius))
                return false;
            edges |= 1 << (other.Marker / 3);
        }
        if (edges == 15)
            return false;
        foreach (EnemyAgent agent in _enemies.Registry.Alive)
            if (agent.IsAlive && !Apart(p, agent.Position, MinSpawnSeparation, radius + agent.Spec.BodyRadius * 1.1f))
                return false;
        for (int i = 0; i < world.PetCount; i++)
            if (!Apart(p, world.Pets[i].Position, MinSpawnSeparation, radius + .6f))
                return false;
        for (int i = 0; i < world.MinionCount; i++)
            if (!Apart(p, world.Minions[i].Position, MinSpawnSeparation, radius + .6f))
                return false;

        return world.ClearApproach(p, world.PlayerPosition, radius) &&
            (Exit(world, Vector3.UnitX) || Exit(world, -Vector3.UnitX) ||
             Exit(world, Vector3.UnitZ) || Exit(world, -Vector3.UnitZ));
    }

    private bool Exit(WorldSnapshot world, Vector3 direction)
    {
        Vector3 origin = world.PlayerPosition;
        Vector3 end = origin + WalkClear * direction;
        foreach (EnemyAgent agent in _enemies.Registry.Alive)
        {
            if (!agent.IsAlive)
                continue;
            if (BlocksExit(origin, direction, agent.Position, agent.Spec.BodyRadius * 1.1f))
                return false;
        }
        for (int i = 0; i < world.PetCount; i++)
            if (BlocksExit(origin, direction, world.Pets[i].Position, .6f))
                return false;
        for (int i = 0; i < world.MinionCount; i++)
            if (BlocksExit(origin, direction, world.Minions[i].Position, .6f))
                return false;
        // Every reservation is at least six metres away, beyond this two-metre walk.
        return world.ClearApproach(end, origin, PlayerRadius);
    }

    private static bool BlocksExit(Vector3 origin, Vector3 direction, Vector3 position, float radius)
    {
        float along = Vector3.Dot(position - origin, direction);
        return along > 0 && !Apart(origin + Math.Min(WalkClear, along) * direction, position,
            PlayerRadius + radius, 0);
    }

    private static bool Apart(Vector3 a, Vector3 b, float minimum, float radii)
    {
        float distance = Math.Max(minimum, radii);
        return DistanceSquaredXZ(a, b) >= distance * distance;
    }

    private static bool ValidFloor(WorldSnapshot world)
    {
        if (world.ClearApproach == null || world.SpawnPoints?.Count != Pads)
            return false;
        for (int i = 0; i < Pads; i++)
        {
            int side = i / 3;
            float across = (i % 3 - 1) * 9;
            float edge = side < 2 ? 16 : -16;
            Vector3 expected = side % 2 == 0 ? new Vector3(across, 0, edge) : new Vector3(edge, 0, across);
            if (world.SpawnPoints[i] != expected)
                return false;
        }
        return true;
    }
}
