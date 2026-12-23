using System;
using Soulvail.Core.Content;

namespace Soulvail.Core.Effects;

/// <summary>Root cast and defaults for the unpublished path branch.</summary>
public sealed class ThousandCuts : IEffect
{
    public const int UnlockLevel = 20;
    public const int MaxRank = 3;
    public ActiveSpec Active() => new(16f, new TriggerSpec(new[] { TriggerClause.GroupOrBoss(5, cuts: true) }), new IEffect[] { this });
}

public sealed class ThousandCutsUpgrade : IEffect
{
    public int Rank { get; }

    public ThousandCutsUpgrade(int rank)
    {
        if (rank is < 2 or > ThousandCuts.MaxRank)
            throw new ArgumentOutOfRangeException(nameof(rank));
        Rank = rank;
    }
}
