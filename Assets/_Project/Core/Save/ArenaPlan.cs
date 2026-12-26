using System;
using System.Collections.Generic;
using System.Linq;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Save;

public enum ArenaObjective { Normal, Horde, Elite, Survival, Hunt, Ambush, Hazard, Boss, DoubleBoss }
public enum ArenaRole { Required, Support, Marked, Boss }
public enum ArenaSector { North, East, South, West, Centre }
public enum ArenaTerrain { Bare, Slabs, Cover }

/// <summary>One resolved arrival. Boss references use the BossSpec ID, all others the EnemySpec ID.</summary>
public readonly struct ArenaArrival
{
    public ArenaArrival(int ordinal, int group, ContentId id, ArenaRole role, ArenaSector sector,
        bool elite, float delay, int price, int xp)
    {
        if (ordinal < 1 || group < 1 || id.Value == null || role is < ArenaRole.Required or > ArenaRole.Boss ||
            sector is < ArenaSector.North or > ArenaSector.Centre || elite && role == ArenaRole.Boss ||
            !float.IsFinite(delay) || delay < 0 || price < 0 || xp < 0)
            throw new ArgumentException("Invalid Arena arrival.");
        Ordinal = ordinal;
        Group = group;
        Id = id;
        Role = role;
        Sector = sector;
        Elite = elite;
        Delay = delay;
        Price = price;
        Xp = xp;
    }

    public int Ordinal { get; }
    public int Group { get; }
    public ContentId Id { get; }
    public ArenaRole Role { get; }
    public ArenaSector Sector { get; }
    public bool Elite { get; }
    public float Delay { get; }
    public int Price { get; }
    public int Xp { get; }
}

/// <summary>Post-draw streams and ordered history travel with the resolved plan.</summary>
public sealed class ArenaPlan
{
    public const int MaxArrivals = 40;
    public const int MaxBag = 7;

    public ArenaPlan(int wave, ArenaObjective objective, ContentId floorId, ArenaTerrain terrain,
        float duration, RandomState random, IReadOnlyList<ArenaArrival> arrivals,
        IReadOnlyList<ArenaObjective> bag, IReadOnlyList<ulong> signatures, IReadOnlyList<ContentId> recentBosses, long requiredBefore = 0)
    {
        if (wave < 1 || floorId.Value == null || objective is < ArenaObjective.Normal or > ArenaObjective.DoubleBoss ||
            terrain is < ArenaTerrain.Bare or > ArenaTerrain.Cover || !float.IsFinite(duration) ||
            (objective == ArenaObjective.Survival ? duration <= 0 : duration != 0))
            throw new ArgumentException("Invalid Arena objective, floor or duration.");

        if (requiredBefore < 0 || requiredBefore > (wave - 1L) * MaxArrivals)
            throw new ArgumentException("Invalid historical kill count.");
        RequiredBefore = requiredBefore;
        Wave = wave;
        Objective = objective;
        FloorId = floorId;
        Terrain = terrain;
        Duration = duration;
        Random = random;
        Arrivals = ArenaSnapshot.Copy(arrivals, MaxArrivals);
        Bag = ArenaSnapshot.Copy(bag, MaxBag);
        Signatures = ArenaSnapshot.Copy(signatures, 2);
        RecentBosses = ArenaSnapshot.Copy(recentBosses, 3);

        if (Arrivals.Count == 0 || Bag.Any(card => card is < ArenaObjective.Normal or > ArenaObjective.Hazard) ||
            Bag.Distinct().Count() != Bag.Count || RecentBosses.Any(id => id.Value == null))
            throw new ArgumentException("Invalid Arena draw or history.");

        int group = 0, count = 0, marked = 0, requiredBodies = 0;
        ContentId firstBoss = default;
        long cost = 0, xp = 0;
        float lastDelay = 0;
        for (int i = 0; i < Arrivals.Count; i++)
        {
            ArenaArrival entry = Arrivals[i];
            if (entry.Group == group + 1)
            {
                group++;
                count = 0;
            }
            count++;
            cost += entry.Price;
            xp += entry.Xp;
            if (entry.Ordinal != i + 1 || entry.Group != group || group > 5 || count > 8 ||
                entry.Delay < lastDelay || cost > int.MaxValue || xp > int.MaxValue)
                throw new ArgumentException("Invalid Arena arrival order or budget.");
            lastDelay = entry.Delay;
            if (entry.Role == ArenaRole.Required)
                requiredBodies++;
            if (entry.Role == ArenaRole.Marked)
                marked++;
            if (entry.Role == ArenaRole.Boss)
            {
                if (entry.Id == firstBoss)
                    throw new ArgumentException("Duplicate Arena boss.");
                firstBoss = entry.Id;
                BossCount++;
            }
        }

        int required = objective == ArenaObjective.DoubleBoss ? 2 : objective == ArenaObjective.Boss ? 1 : 0;
        if (BossCount != required || (wave % 5 == 0) != (required > 0) ||
            required == 0 && objective is not (ArenaObjective.Survival or ArenaObjective.Hunt) && requiredBodies == 0 ||
            (objective == ArenaObjective.Hunt ? marked is < 1 or > 2 : marked != 0))
            throw new ArgumentException("Arena targets do not match the objective.");
    }

    public long RequiredBefore { get; }
    public int Wave { get; }
    public ArenaObjective Objective { get; }
    public ContentId FloorId { get; }
    public ArenaTerrain Terrain { get; }
    public float Duration { get; }
    public RandomState Random { get; }
    public IReadOnlyList<ArenaArrival> Arrivals { get; }
    public IReadOnlyList<ArenaObjective> Bag { get; }
    public IReadOnlyList<ulong> Signatures { get; }
    public IReadOnlyList<ContentId> RecentBosses { get; }
    public int BossCount { get; }

    internal bool Matches(ArenaPlan other) => RequiredBefore == other.RequiredBefore && Wave == other.Wave && Objective == other.Objective &&
        FloorId == other.FloorId && Terrain == other.Terrain && Duration == other.Duration &&
        Random.Equals(other.Random) && Arrivals.SequenceEqual(other.Arrivals) && Bag.SequenceEqual(other.Bag) &&
        Signatures.SequenceEqual(other.Signatures) && RecentBosses.SequenceEqual(other.RecentBosses);

    internal void ValidateContent(ContentCatalog catalog, ModeSpec mode)
    {
        if (FloorId != mode.Arenas[0].ArenaId || RecentBosses.Any(id => !catalog.TryGetBoss(id, out _)))
            throw new ArgumentException("Unknown Arena floor or boss history.");
        foreach (ArenaArrival entry in Arrivals)
        {
            if (entry.Role == ArenaRole.Boss)
            {
                if (!catalog.TryGetBoss(entry.Id, out BossSpec boss) ||
                    !catalog.TryGetEnemy(boss.EnemySpecId, out EnemySpec body) || body.Behaviour != EnemyBehaviourKind.Boss)
                    throw new ArgumentException($"Missing Arena boss '{entry.Id}'.");
            }
            else if (!catalog.TryGetEnemy(entry.Id, out EnemySpec enemy) || enemy.Behaviour == EnemyBehaviourKind.Boss ||
                !mode.Roster.Any(row => row.SpecId == entry.Id))
                throw new ArgumentException($"Unknown Arena enemy '{entry.Id}'.");
        }
    }
}
