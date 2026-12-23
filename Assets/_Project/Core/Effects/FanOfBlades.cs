using System;
using Soulvail.Core.Content;

namespace Soulvail.Core.Effects;

/// <summary>Root cast and defaults for the unpublished path branch.</summary>
public sealed class FanOfBlades : IEffect
{
    public const int UnlockLevel = 11;
    public const int MaxRank = 4;
    public ActiveSpec Active() => new(7f, new TriggerSpec(new[] { TriggerClause.GroupOrBoss(3, fan: true) }), new IEffect[] { this });
}

public sealed class FanOfBladesUpgrade : IEffect
{
    public int Rank { get; }

    public FanOfBladesUpgrade(int rank)
    {
        if (rank is < 2 or > FanOfBlades.MaxRank)
            throw new ArgumentOutOfRangeException(nameof(rank));
        Rank = rank;
    }
}
