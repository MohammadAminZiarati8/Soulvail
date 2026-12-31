using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>Reusable opening buffer. Only Freeze, at the save boundary, takes immutable copies.</summary>
public sealed class ArenaWavePlan
{
    internal readonly ArenaArrival[] Entries = new ArenaArrival[ArenaPlan.MaxArrivals];
    internal ContentId Floor;
    internal ContentId LastBoss, PairFirst, PairSecond;
    internal long RequiredBefore;
    internal int BagCount;
    internal readonly ArenaObjective[] Bag = new ArenaObjective[ArenaPlan.MaxBag];
    internal bool Expanded => LastBoss.Value != null;
    internal ulong Previous;
    internal ulong Signature;
    internal RandomState Streams;

    internal int BossCount => Objective == ArenaObjective.DoubleBoss ? 2 : Objective == ArenaObjective.Boss ? 1 : 0;
    public ArenaTerrain Terrain => Objective == ArenaObjective.DoubleBoss || Objective == ArenaObjective.Boss && Entries[0].Id.Value == "boss.duneclaw"
        ? ArenaTerrain.Slabs : ArenaTerrain.Bare;
    public int Duration => Objective == ArenaObjective.Survival ? ArenaRules.SurvivalSeconds(Wave) : 0;
    public int Wave { get; internal set; }
    public int Budget { get; internal set; }
    public int ReservedThreat => Objective == ArenaObjective.Hazard ? (Budget * 15 + 99) / 100 : 0;
    public int Cost { get; internal set; }
    public int Cap { get; internal set; }
    public int Count { get; internal set; }
    public ArenaObjective Objective { get; internal set; }
    public ReadOnlySpan<ArenaArrival> Arrivals => Entries.AsSpan(0, Count);

    public ArenaPlan Freeze() => Freeze(null);

    // Keep selections local to this draw. The composer reuses the buffer on the next wave.
    public ArenaPlan Freeze(ArenaPlan.Selection? selection)
    {
        if (Wave == 0)
            throw new InvalidOperationException("No opening has been drawn.");
        var plan = new ArenaPlan(Wave, Objective, Floor, Terrain, Duration, Streams,
            new ArraySegment<ArenaArrival>(Entries, 0, Count), new ArraySegment<ArenaObjective>(Bag, 0, BagCount),
            Wave == 1 ? new[] { Signature } : new[] { Previous, Signature },
            PairFirst.Value != null ? new[] { LastBoss, PairFirst, PairSecond } : Expanded ? new[] { LastBoss } : Array.Empty<ContentId>(),
            RequiredBefore, selection);
        if (plan.Cap != Cap || plan.Budget != Budget || plan.ReservedThreat != ReservedThreat)
            throw new InvalidOperationException("Inconsistent Arena admission limits.");
        return plan;
    }
}
