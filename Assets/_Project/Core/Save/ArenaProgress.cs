using System;
using System.Collections.Generic;
using Soulvail.Core.Content;

namespace Soulvail.Core.Save;

public readonly struct ArenaBest
{
    public ArenaBest(ContentId heroId, int wave) => (HeroId, Wave) = (heroId, wave);
    public ContentId HeroId { get; }
    public int Wave { get; }
}

// A receipt belongs to the settled sequence. An active attempt, if present, is its successor.
public readonly struct ArenaReceipt
{
    public ArenaReceipt(Guid attemptId, ContentId heroId, int wave, int basePaid, bool bonusClaimed)
    {
        AttemptId = attemptId;
        HeroId = heroId;
        Wave = wave;
        BasePaid = basePaid;
        BonusClaimed = bonusClaimed;
    }

    public Guid AttemptId { get; }
    public ContentId HeroId { get; }
    public int Wave { get; }
    public int BasePaid { get; }
    public bool BonusClaimed { get; }
    public int BonusPaid => BonusClaimed ? BasePaid : 0;
    public long TotalPaid => (long)BasePaid + BonusPaid;
}

/// <summary>Immutable v6 data shared by every profile copy. Empty has no identity until boot.</summary>
public sealed class ArenaProgress
{
    public static ArenaProgress Empty { get; } = new ArenaProgress();
    private ArenaProgress() { }

    public ArenaProgress(Guid lineage, bool unlocked, IReadOnlyList<ArenaBest> bests,
        Guid activeAttempt = default, long settledSequence = 0, ArenaReceipt? receipt = null,
        int? testStartSeed = null)
    {
        if (lineage == Guid.Empty || settledSequence < 0 ||
            activeAttempt != Guid.Empty && settledSequence == long.MaxValue)
            throw new ArgumentException("Invalid profile or attempt identity.");
        if (bests == null)
            throw new ArgumentNullException(nameof(bests));
        if (!unlocked && (bests.Count != 0 || activeAttempt != Guid.Empty || settledSequence != 0))
            throw new ArgumentException("Locked Arena contains progress.");

        var copy = new ArenaBest[bests.Count];
        for (int i = 0; i < copy.Length; i++)
        {
            ArenaBest row = bests[i];
            if (row.HeroId.Value == null || row.Wave < 1)
                throw new ArgumentException("Invalid Arena best.", nameof(bests));
            for (int j = 0; j < i; j++)
                if (copy[j].HeroId == row.HeroId)
                    throw new ArgumentException("Duplicate Arena hero.", nameof(bests));
            copy[i] = row;
            HighestWave = Math.Max(HighestWave, row.Wave);
        }
        Bests = Array.AsReadOnly(copy);
        if (receipt is ArenaReceipt result &&
            (settledSequence == 0 || result.AttemptId == Guid.Empty || result.AttemptId == activeAttempt ||
             result.Wave < 1 || result.Wave > BestWave(result.HeroId) || result.BasePaid < 0 ||
             result.BonusClaimed && result.BasePaid == 0))
            throw new ArgumentException("Invalid Arena receipt.", nameof(receipt));

        Lineage = lineage;
        Unlocked = unlocked;
        ActiveAttempt = activeAttempt;
        SettledSequence = settledSequence;
        Receipt = receipt;
        TestStartSeed = testStartSeed;
    }

    public Guid Lineage { get; }
    public bool Unlocked { get; }
    public IReadOnlyList<ArenaBest> Bests { get; } = Array.Empty<ArenaBest>();
    public int HighestWave { get; }
    public Guid ActiveAttempt { get; }
    public long SettledSequence { get; }
    public ArenaReceipt? Receipt { get; }
    public int? TestStartSeed { get; }

    public int BestWave(ContentId hero)
    {
        for (int i = 0; i < Bests.Count; i++)
            if (Bests[i].HeroId == hero)
                return Bests[i].Wave;
        return 0;
    }

    public ArenaProgress Unlock() => Unlocked ? this : new(Lineage, true, Bests);
    public ArenaProgress ExcludeTestStart(int seed) =>
        new(Lineage, Unlocked, Bests, ActiveAttempt, SettledSequence, Receipt, seed);
}
