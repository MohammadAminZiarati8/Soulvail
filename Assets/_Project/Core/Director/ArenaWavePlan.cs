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
    internal ulong Previous;
    internal ulong Signature;
    internal RandomState Streams;

    public int Wave { get; internal set; }
    public int Budget { get; internal set; }
    public int Cost { get; internal set; }
    public int Cap { get; internal set; }
    public int Count { get; internal set; }
    public ArenaObjective Objective { get; internal set; }
    public ReadOnlySpan<ArenaArrival> Arrivals => Entries.AsSpan(0, Count);

    public ArenaPlan Freeze()
    {
        if (Wave == 0)
            throw new InvalidOperationException("No opening has been drawn.");
        return new ArenaPlan(Wave, Objective, Floor, ArenaTerrain.Bare, 0, Streams,
            new ArraySegment<ArenaArrival>(Entries, 0, Count), Array.Empty<ArenaObjective>(),
            Wave == 1 ? new[] { Signature } : new[] { Previous, Signature }, Array.Empty<ContentId>());
    }
}
