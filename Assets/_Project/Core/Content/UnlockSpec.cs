using System;

namespace Soulvail.Core.Content;

/// <summary>
/// A shard price, a deed, or both. Free classes author no unlock spec.
/// </summary>
public sealed class UnlockSpec
{
    /// <param name="shardPrice">The price in Soul Shards, or 0 for a deed-only unlock.</param>
    /// <param name="deedStage">The depth that proves it, or 0 for none.</param>
    /// <param name="deedBossId">The boss whose death proves it, or <c>default</c> for none.</param>
    /// <param name="deedFinalModeId">When set, the boss must be this mode's final boss.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A number is negative, or the spec has neither a price nor a deed.
    /// </exception>
    /// <exception cref="ArgumentException">Both deeds are set, or a final mode has no boss.</exception>
    public UnlockSpec(
        int shardPrice,
        int deedStage = 0,
        ContentId deedBossId = default,
        ContentId deedFinalModeId = default)
    {
        if (shardPrice < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(shardPrice),
                shardPrice,
                "shardPrice must be zero or positive. A free starter authors no unlock spec.");
        }

        if (deedStage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deedStage),
                deedStage,
                "deedStage must be 0 for none, or the stage that proves the class. Stages are " +
                "numbered from 1 (GD §8.2).");
        }

        if (deedStage > 0 && deedBossId.Value is not null)
        {
            throw new ArgumentException(
                $"An unlock names both a stage ({deedStage}) and a boss ('{deedBossId}'). GD §14.2 " +
                "gives each class one proof; author one of them.",
                nameof(deedBossId));
        }

        if (deedFinalModeId.Value is not null && deedBossId.Value is null)
        {
            throw new ArgumentException("A final mode deed requires a boss.", nameof(deedFinalModeId));
        }

        if (shardPrice == 0 && deedStage == 0 && deedBossId.Value is null)
        {
            throw new ArgumentOutOfRangeException(
                nameof(shardPrice),
                shardPrice,
                "A zero price requires a deed. A free starter authors no unlock spec.");
        }

        ShardPrice = shardPrice;
        DeedStage = deedStage;
        DeedBossId = deedBossId;
        DeedFinalModeId = deedFinalModeId;
    }

    /// <summary>What the class costs in Soul Shards, or 0 when it cannot be bought.</summary>
    public int ShardPrice { get; }

    /// <summary>The depth whose reaching proves the class, or 0 for none.</summary>
    public int DeedStage { get; }

    /// <summary>The boss whose death proves the class, or <c>default</c> for none.</summary>
    public ContentId DeedBossId { get; }

    /// <summary>The mode whose final boss must be defeated, or <c>default</c> for an unrestricted deed.</summary>
    public ContentId DeedFinalModeId { get; }

    /// <summary>Whether any deed can prove this class — false for a price-only unlock.</summary>
    public bool HasDeed => DeedStage > 0 || DeedBossId.Value is not null;
}
