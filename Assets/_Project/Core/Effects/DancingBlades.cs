using System;
using Soulvail.Core.Content;

namespace Soulvail.Core.Effects;

/// <summary>Root cast and defaults for the unpublished path branch.</summary>
public sealed class DancingBlades : IEffect
{
    public const int UnlockLevel = 14;
    public const int MaxRank = 3;
    public const float ThreatRange = 4f;
    public ActiveSpec Active() => new(10f, new TriggerSpec(new[] { new TriggerClause(TriggerField.NearestEnemyDistance, TriggerComparison.Below, ThreatRange) }), new IEffect[] { this });
}

public sealed class DancingBladesUpgrade : IEffect
{
    public int Rank { get; }

    public DancingBladesUpgrade(int rank)
    {
        if (rank is < 2 or > DancingBlades.MaxRank)
            throw new ArgumentOutOfRangeException(nameof(rank));
        Rank = rank;
    }
}
