using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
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
    internal const float PlayerRadius = .495f;
    private const float WalkClear = 2f;
    private const int Pads = 12;

    // W1 introduces a group. The next three waves leave time to cross
    // between individual warnings before the mixed roster takes over.
    private float Interval => _wave is >= 2 and <= 4 ? ArenaRules.OpeningInterval : SpawnInterval;

    private struct Slot
    {
        public ArenaArrival Entry;
        public ContentId Body;
        public ArenaPlan.Modifier? Modifier;
        public ArenaApproach Approach;
        public float Radius;
        public int Marker;
        public Vector3 Position;
        public double Warned;
        public double Requested;
        public bool Displaced;
        public bool Reported;
        public int EnemyId;
        public int Parent;
        public bool AwaitingBurst;
    }

    private readonly Slot[] _slots = new Slot[ArenaPlan.MaxArrivals];
    private readonly double[] _cooldown = new double[Pads + ArenaBossRules.PadCount];
    private readonly EnemySystem _enemies;
    private readonly IDomainEvents _events;
    private int _wave, _count, _cap, _group, _budget, _planned;
    private bool _expanded, _disposed;
    private ArenaPlan.RegularRules? _growth;
    private bool _bossWave, _slabs, _recovering, _pair;
    private readonly DuneclawStats _sand = new();
    private Vector3 _left, _right;
    private int _duration;
    private double _now, _nextSignal, _nextBody, _firstSignal;

    public ArenaSpawns(EnemySystem enemies, IDomainEvents events)
    {
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _enemies.PrepareArrivals();
    }

    public int Pending { get; private set; }
    public int Released { get; private set; }
    public int Relocations { get; private set; }
    public int FullScans { get; private set; }
    public int EnemyId(int ordinal) => ordinal > 0 && ordinal <= _count ? _slots[ordinal - 1].EnemyId : 0;
    public ArenaPlan.Modifier? ModifierAt(int ordinal) =>
        ordinal > 0 && ordinal <= _count ? _slots[ordinal - 1].Modifier : null;

    internal int Count => _count;

    internal void Repair(int ordinal, int lostId)
    {
        if (lostId <= 0 || EnemyId(ordinal) != lostId || !_enemies.Arena.AwaitingRepair(ordinal))
            return;
        ref Slot slot = ref _slots[ordinal - 1];
        if (slot.Entry.Role == ArenaRole.Boss)
        {
            // A lost solo rental may leave its previous phase's brood occupying
            // the very slots needed for repair. Never issue kills for their removal.
            for (int i = _enemies.Registry.AliveCount - 1; i >= 0; i--)
            {
                var actor = _enemies.Registry.Alive[i];
                if (actor.IsSummon && actor.OwnerId == slot.EnemyId)
                    _enemies.Despawn(actor.Id);
            }
            for (int i = 1; i < _count; i++)
                Withdraw(ref _slots[i]);
        }
        slot.EnemyId = 0;
        slot.Requested = -1;
        slot.Displaced = true;
        slot.Reported = false;
        Released--;
    }

    // Reserve all finite children at death. Mixed encounters wait for swelling
    // to finish, then use the same warning queue for first placement and repair.
    internal int ReserveBrood(in EnemyDeath death)
    {
        if (_enemies.Enemy(death.SpecId).Brood is not BroodSpec brood)
            return 0;
        if (_count + brood.Count > _slots.Length)
            throw new InvalidOperationException("Arena split exceeds the encounter capacity.");
        var parent = _slots[death.Ordinal - 1].Entry;
        var child = _enemies.Enemy(brood.Child);
        bool waiting = _enemies.Registry.TryGet(death.Id, out var mother) && mother.BroodPending;
        if (waiting)
            mother.FirstChildOrdinal = _count + 1;
        for (int i = 0; i < brood.Count; i++)
        {
            _slots[_count] = new Slot
            {
                Approach = ArenaApproach.Melee,
                Body = child.Id,
                Entry = new ArenaArrival(_count + 1, parent.Group, child.Id, ArenaRole.Required,
                    parent.Sector, false, 0, child.ThreatCost, (int)child.XpValue),
                Parent = death.Id,
                AwaitingBurst = waiting,
                Marker = -1,
                Requested = -1,
                Radius = child.BodyRadius * 1.1f
            };
            _count++;
        }
        return brood.Count;
    }

    internal void BindBrood()
    {
        for (int i = _planned; i < _count; i++)
        {
            ref Slot s = ref _slots[i];
            if (!s.AwaitingBurst)
                continue;
            if (_enemies.Registry.TryGet(s.Parent, out var mother) && mother.BroodPending)
                continue;
            s.AwaitingBurst = false;
            foreach (var child in _enemies.Registry.Alive)
            {
                if (child.OwnerId != s.Parent || child.ArenaOrdinal != i + 1)
                    continue;
                s.EnemyId = child.Id;
                Released++;
                break;
            }
        }
    }

    public void Begin(ArenaWavePlan plan, WorldSnapshot world) => Begin(plan, world, 0);

    internal void Begin(ArenaWavePlan plan, WorldSnapshot world, double elapsed)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ArenaSpawns));
        if (plan == null || plan.Count == 0 || _enemies.Depth != 1 || _enemies.Registry.Capacity < plan.Cap)
            throw new ArgumentException("Expected an opening at base depth with sufficient capacity.");
        _enemies.Arena.Begin(plan.Wave);
        Cancel();
        _wave = plan.Wave;
        _cap = plan.Cap;
        _planned = plan.Count;
        _budget = plan.Budget - plan.ReservedThreat;
        _group = 1;
        _expanded = plan.Expanded;
        _growth = plan.RegularGrowth;
        _bossWave = plan.BossCount > 0;
        _pair = plan.BossCount == 2;
        if (_pair && (plan.Count != 2 || plan.Cap != ArenaBossRules.PairCapacity || plan.Cost > _budget ||
            plan.Arrivals[0].Role != ArenaRole.Boss || plan.Arrivals[1].Role != ArenaRole.Boss ||
            plan.Arrivals[0].Id == plan.Arrivals[1].Id || _enemies.Pair == null))
            throw new ArgumentException("Expected two reserved boss appointments.");
        _slabs = plan.Terrain == ArenaTerrain.Slabs;
        _recovering = false;
        _enemies.WarnBrood(_expanded);
        foreach (ArenaArrival entry in plan.Arrivals)
        {
            var spec = _enemies.Enemy(entry.Role == ArenaRole.Boss
                ? _enemies.Boss(entry.Id).EnemySpecId : entry.Id);
            _slots[_count++] = new Slot
            {
                Entry = entry,
                Body = spec.Id,
                Modifier = plan.ModifierAt(entry.Ordinal),
                Approach = ArenaRules.Ranged(spec) ? ArenaApproach.Ranged : ArenaApproach.Melee,
                Radius = spec.BodyRadius * 1.1f,
                Marker = -1,
                Requested = -1
            };
        }
        Relocations = FullScans = 0;
        _duration = plan.Duration;
        _now = _duration > 0 ? elapsed : 0;
        _nextSignal = _nextBody = 0;
        _firstSignal = -1;
        Advance(world);
    }

    private void Admit(in Slot slot) => _enemies.Arena.Admit(_wave, slot.Entry.Ordinal, slot.Body,
        slot.Entry.Role, slot.Parent, slot.Entry.Elite, slot.Modifier);

    /// <summary>Held pause omits Tick. A zero-delta frame also freezes the exact reservation.</summary>
    public void Tick(WorldSnapshot world) => Tick(world, _now + world.Dt);

    internal void Tick(WorldSnapshot world, double elapsed)
    {
        if (!(world.Dt > 0) || !float.IsFinite(world.Dt))
            return;
        _now = _duration > 0 ? elapsed : _now + world.Dt;
        if (Released < _count)
            Advance(world);
    }

    public void Cancel()
    {
        for (int i = 0; i < _count; i++)
            Withdraw(ref _slots[i]);
        Array.Clear(_slots, 0, _count);
        Array.Clear(_cooldown, 0, _cooldown.Length);
        _count = Released = 0;
    }

    public void Dispose()
    {
        Cancel();
        _disposed = true;
    }

    private void Advance(WorldSnapshot world)
    {
        if (_duration > 0 && _now >= _duration)
            return;
        bool valid = ValidFloor(world) && _enemies.Depth == 1;
        int available = Math.Min(_cap - _enemies.LivingCount() - Math.Clamp(world.HostileClaims, 0, _cap),
            _enemies.Registry.Capacity - _enemies.Registry.AliveCount);
        if (_pair)
        {
            AdvancePair(world, valid, available);
            return;
        }
        if (_bossWave)
        {
            // Reserve the entire brood before promising a marker, including
            // while the boss itself is still waiting for a safe pad.
            if (_slots[0].EnemyId == 0)
            {
                _group = 1;
                _recovering = false;
                if (_slabs)
                    available -= 3;
            }
            else if (_enemies.Registry.TryGet(_slots[0].EnemyId, out var body) && body.IsAlive &&
                body.Behaviour is BossBehaviour boss)
            {
                if (_slabs && boss.Phase == 0)
                    available -= 3;
                bool recovery = boss.Inner is CroakerBehaviour { State: CroakerState.Recover }
                    or DuneclawBehaviour { InOpening: true };
                if (_recovering && !recovery && !boss.IsInBeat)
                    _group = 2;
                _recovering = recovery && !boss.IsInBeat;
                if (boss.IsInBeat)
                {
                    // A suspended group is not a placement stall. Restart the
                    // full warning and retry clocks only after the beat.
                    for (int i = 1; i < _count; i++)
                    {
                        Withdraw(ref _slots[i]);
                        _slots[i].Requested = -1;
                    }
                    return;
                }
            }
            else
                valid = false;
        }
        else if (_duration > 0)
        {
            // Eligibility follows the absolute combat schedule even if the opening is
            // blocked. The ordered queue still issues at most one warning per interval.
            for (int i = 0; i < _planned && _slots[i].Entry.Delay <= _now; i++)
                _group = _slots[i].Entry.Group;
        }
        else if (NextEligible())
        {
            _group++;
            _firstSignal = -1;
        }
        // A late split can follow an unreleased group in ordinal order.
        int limit = _count;
        // Preserve the oldest claims if summons arrived in the same frame.
        int head = 0;
        while (head < limit && Inactive(head))
            head++;
        for (int i = limit - 1; i >= head && Pending > available; i--)
            Withdraw(ref _slots[i]);

        for (int i = head; i < limit; i++)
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
            bool boss = s.Entry.Role == ArenaRole.Boss;
            float duration = boss ? ArenaBossRules.WarningSeconds : WarningSeconds;
            if (i == head && age >= duration && _now >= _nextBody)
            {
                _cooldown[s.Marker] = _now + WarningSeconds;
                Withdraw(ref s);
                Admit(s);
                if (boss)
                {
                    var actor = _enemies.SpawnBoss(s.Entry.Id, s.Position, s.Entry.Ordinal, ref s.EnemyId);
                    if (actor.Behaviour is BossBehaviour { Inner: DuneclawBehaviour sand })
                        sand.PlaceArenaSlabs(_left, _right, _events);
                }
                else
                    s.EnemyId = _enemies.SpawnArrival(s.Entry.Id, s.Position, s.Entry.Ordinal, s.Parent,
                        _expanded ? _wave : 0, s.Entry.Elite, _growth).Id;
                head++;
                while (head < limit && Inactive(head))
                    head++;
                Released++;
                available--;
                _nextBody = _now + Interval;
            }
            else
                _events.Publish(new ArenaWarning(i + 1, s.Position, (float)Math.Min(1, age / duration), s.Approach));
        }

        if (head >= limit || _now < _nextSignal || _duration > 0 && _now + WarningSeconds >= _duration)
            return;
        for (int i = head; i < limit; i++)
        {
            ref Slot slot = ref _slots[i];
            if (slot.Marker >= 0 || Inactive(i))
                continue;
            if (available <= 0)
                return;
            if (slot.Requested < 0)
                slot.Requested = _now;
            double waited = _now - slot.Requested;
            int marker = valid && Pending < available && WithinPressure(i) ? Select(world, i, waited >= 2) : -1;
            // A later ordinal cannot release first. It must not hold the only recoverable
            // pad or population slot while the head waits for it.
            if (marker < 0 && valid && i == head && Pending > 0)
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
                if (_firstSignal < 0 && slot.Entry.Group == _group && i < _planned)
                    _firstSignal = _now;
                slot.Marker = marker;
                slot.Position = Position(world, marker);
                slot.Warned = _now;
                Pending++;
                _events.Publish(new ArenaWarning(i + 1, slot.Position, 0, slot.Approach));
                _nextSignal = _now + Interval;
            }
            break;
        }
    }

    // Admit the opening atomically. Camping either pad never turns the other into a solo.
    // On a missing rental only the missing ordinal is warned and replaced.
    private void AdvancePair(WorldSnapshot world, bool valid, int available)
    {
        int wanted = 2 - Released;
        int sand = _slots[0].Entry.Id.Value == "boss.duneclaw" ? 0 : 1;
        if (_slots[sand].EnemyId == 0 || _enemies.Registry.TryGet(_slots[sand].EnemyId, out var dune) &&
            dune.IsAlive && dune.Behaviour is BossBehaviour { Phase: 0 })
            available -= 3;
        valid &= available >= wanted;
        if (Pending != 0)
        {
            for (int i = 0; i < 2; i++)
                if (_slots[i].Marker >= 0)
                    valid &= WithinPressure(i) && Safe(world, i, _slots[i].Marker);
            if (valid && Pending == wanted)
            {
                for (int i = 0; i < 2; i++)
                {
                    ref Slot slot = ref _slots[i];
                    if (slot.Marker < 0)
                        continue;
                    float progress = (float)((_now - slot.Warned) / ArenaBossRules.WarningSeconds);
                    if (progress < 1)
                    {
                        _events.Publish(new ArenaWarning(i + 1, slot.Position, progress, slot.Approach));
                        continue;
                    }
                    Withdraw(ref slot);
                    Admit(slot);
                    var actor = _enemies.SpawnBoss(slot.Entry.Id, slot.Position, i + 1, ref slot.EnemyId);
                    if (actor.Behaviour is BossBehaviour { Inner: DuneclawBehaviour sandBoss })
                        sandBoss.PlaceArenaSlabs(_left, _right, _events);
                    Released++;
                }
                return;
            }
            Withdraw(ref _slots[0]);
            Withdraw(ref _slots[1]);
            Relocations++;
            return;
        }
        if (!valid)
            return;

        int first = _slots[0].EnemyId == 0 ? 0 : 1;
        ref Slot lead = ref _slots[first];
        if (lead.Requested < 0)
            lead.Requested = _now;
        if (!lead.Reported && _now - lead.Requested > 3)
        {
            lead.Reported = true;
            _events.Publish(new ArenaPlacementStalled(_wave, first + 1, (float)(_now - lead.Requested)));
        }

        // Try the two flanks first, then the remaining validated pads in stable order.
        int count = _cooldown.Length;
        for (int a = 0; a < count; a++)
        {
            int pad = (Pads + 1 + a) % count;
            if (!Safe(world, first, pad) || !WithinPressure(first))
                continue;
            lead.Marker = pad;
            lead.Position = Position(world, pad);
            if (wanted == 2)
            {
                ref Slot other = ref _slots[1];
                for (int b = 1; b < count; b++)
                {
                    int otherPad = (pad + b) % count;
                    if (!Safe(world, 1, otherPad) || !WithinPressure(1))
                        continue;
                    other.Marker = otherPad;
                    other.Position = Position(world, otherPad);
                    if (Safe(world, first, pad))
                        break;
                    other.Marker = -1;
                }
                if (other.Marker < 0)
                {
                    lead.Marker = -1;
                    continue;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                ref Slot slot = ref _slots[i];
                if (slot.Marker < 0)
                    continue;
                slot.Warned = _now;
                Pending++;
                _events.Publish(new ArenaWarning(i + 1, slot.Position, 0, slot.Approach));
            }
            return;
        }
    }

    private bool Inactive(int index) => _slots[index].Entry.Group > _group ||
        _slots[index].EnemyId != 0 || _slots[index].AwaitingBurst;

    private bool NextEligible()
    {
        if (_firstSignal < 0 || _now - _firstSignal < 3 || _slots[_planned - 1].Entry.Group <= _group)
            return false;
        int remaining = 0, total = 0;
        float start = 0, next = 0;
        for (int i = 0; i < _count; i++)
        {
            ref Slot s = ref _slots[i];
            if (s.Entry.Group == _group + 1)
                next = s.Entry.Delay;
            if (s.Entry.Group != _group)
                continue;
            if (i < _planned)
                start = s.Entry.Delay;
            total++;
            if (s.EnemyId == 0 || _enemies.Registry.TryGet(s.EnemyId, out var agent) && agent.IsAlive)
                remaining++;
        }
        return remaining * 100 <= total * 45 || _now - _firstSignal >= next - start;
    }

    private void Withdraw(ref Slot slot)
    {
        if (slot.Marker < 0)
            return;
        slot.Marker = -1;
        Pending--;
        _events.Publish(new ArenaWarning(slot.Entry.Ordinal, slot.Position, -1, slot.Approach));
    }

    private int Select(WorldSnapshot world, int index, bool scan)
    {
        if (scan)
            FullScans++;
        if (_slots[index].Entry.Role == ArenaRole.Boss)
        {
            // Centre first. After displacement prefer the farthest safe pad
            // so that repeatedly crossing the old circle cannot pin the tell.
            int best = -1;
            float distance = -1;
            for (int pad = scan ? 0 : Pads; pad < _cooldown.Length; pad++)
            {
                if (!Safe(world, index, pad))
                    continue;
                if (pad == Pads && !_slots[index].Displaced)
                    return pad;
                float d = DistanceSquaredXZ(Position(world, pad), world.PlayerPosition);
                if (d > distance)
                {
                    best = pad;
                    distance = d;
                }
            }
            // A hero straddling centre can invalidate both six-metre pads
            // on alternate steps. Include all baked entries on the full scan.
            return best;
        }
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
        long cost = 0;
        int shooters = 0, supports = 0, areas = 0, elites = 0;
        foreach (EnemyAgent actor in _enemies.Registry.Alive)
        {
            if (actor.IsAlive && !(_bossWave && actor.IsSummon))
                Count(actor.Spec, actor.IsElite && ArenaRules.CanPromote(actor.Spec));
        }
        for (int i = 0; i < _count; i++)
        {
            if (i != index && _slots[i].Marker < 0)
                continue;
            ref readonly var row = ref _slots[i].Entry;
            if (row.Role == ArenaRole.Boss)
                cost += row.Price;
            else
                Count(_enemies.Enemy(row.Id), row.Elite);
        }
        return cost <= _budget && shooters <= ArenaRules.RangedLimit && supports <= ArenaRules.SupportLimit &&
            areas <= ArenaRules.AreaLimit && elites <= ArenaRules.EliteLimit;

        void Count(EnemySpec spec, bool elite)
        {
            cost += ArenaRules.Price(spec, elite);
            if (elite)
                elites++;
            if (ArenaRules.Ranged(spec))
                shooters++;
            if (ArenaRules.Support(spec))
                supports++;
            if (ArenaRules.Area(spec))
                areas++;
        }
    }

    private static Vector3 Position(WorldSnapshot world, int pad) =>
        pad < Pads ? world.SpawnPoints[pad] : ArenaBossRules.Pad(pad - Pads);

    internal bool Blocks(in ArenaWalk walk)
    {
        if (Pending != 0)
            for (int i = 0; i < _count; i++)
                if (_slots[i].Marker >= 0 && walk.Blocks(_slots[i].Position, _slots[i].Radius))
                    return true;
        return false;
    }

    internal bool BlocksPassage(Vector3 from, Vector3 to, float radius)
    {
        if (Pending != 0)
            for (int i = 0; i < _count; i++)
                if (_slots[i].Marker >= 0 && ArenaStrike.Intersects(from, to, _slots[i].Position, radius + _slots[i].Radius))
                    return true;
        return false;
    }

    private bool Safe(WorldSnapshot world, int index, int pad)
    {
        Vector3 p = Position(world, pad);
        float radius = _slots[index].Radius;
        if (_cooldown[pad] > _now || !Apart(p, world.PlayerPosition, MinPlayerDistance, radius + PlayerRadius) ||
            _enemies.Arena.Exits.Blocks(p, radius))
            return false;
        int edges = 1 << (pad / 3);
        for (int i = 0; i < _count; i++)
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

        // The player can hug a corner more tightly than Croaker. Probe to
        // his actual inset landing instead of pushing a boss-width box into the wall.
        bool boss = _slots[index].Entry.Role == ArenaRole.Boss;
        var destination = boss || _expanded ? ArenaBossRules.Landing(world.PlayerPosition, radius / 1.1f) : world.PlayerPosition;
        return world.ClearApproach(p, destination, radius) &&
            (!boss || !_slabs || _pair && _slots[index].Entry.Id.Value != "boss.duneclaw" || Slabs(world, p)) &&
            (Exit(world, Vector3.UnitX) || Exit(world, -Vector3.UnitX) ||
             Exit(world, Vector3.UnitZ) || Exit(world, -Vector3.UnitZ) ||
             boss && world.PlayerPosition.LengthSquared() > 1 && Exit(world, Vector3.Normalize(-world.PlayerPosition)));
    }

    // ClearApproach checks exact NavMesh placement, a clear segment and cover.
    // Prefer the native lateral layout, rotating inwards at the perimeter.
    private bool Slabs(WorldSnapshot world, Vector3 boss)
    {
        var delta = world.PlayerPosition - boss;
        var side = Vector3.Normalize(new Vector3(delta.Z, 0, -delta.X));
        float distance = _sand.SlabOffset.Value;
        float spacing = _sand.SlabMinimumSpacing.Value;
        int found = 0;
        for (int i = 0; i < 8; i++)
        {
            float radians = (i / 2) * MathF.PI / 4;
            float x = MathF.Cos(radians), z = MathF.Sin(radians);
            var p = boss + new Vector3(side.X * x - side.Z * z, 0, side.X * z + side.Z * x)
                * (i % 2 == 0 ? -distance : distance);
            if (!(Math.Abs(p.X) <= 16 && Math.Abs(p.Z) <= 16) ||
                !Apart(p, boss, spacing, 0) || !Apart(p, world.PlayerPosition, spacing, 0) ||
                _pair && !ClearOfPartner(p, spacing) ||
                found != 0 && !Apart(p, _left, spacing, 0) ||
                !world.ClearApproach(p, world.PlayerPosition, PlayerRadius) ||
                !world.ClearApproach(p, boss, PlayerRadius))
                continue;
            if (found++ == 0)
                _left = p;
            else
            {
                _right = p;
                return true;
            }
        }
        return false;
    }

    private bool ClearOfPartner(Vector3 point, float spacing)
    {
        ref Slot slot = ref _slots[_slots[0].Entry.Id.Value == "boss.croaker" ? 0 : 1];
        if (slot.Marker >= 0)
            return Apart(point, slot.Position, spacing, 0);
        return !_enemies.Registry.TryGet(slot.EnemyId, out var body) || !body.IsAlive ||
            Apart(point, body.Position, spacing, 0);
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
