using System;
using Soulvail.Core.Save;

namespace Soulvail.Core.Run;

/// <summary>Arena revisions 1 and 2 share rates. Round each individual rate, never the accumulated amount.</summary>
public static class ArenaRewards
{
    private static int Band(int wave) => wave > 0
        ? (wave - 1) / 5
        : throw new ArgumentOutOfRangeException(nameof(wave));

    // 5 + 1.25 per band, nearest whole Shard with halves up. Cap before multiplying.
    public static int Clear(int wave) => 5 + (5 * Math.Min(4, Band(wave)) + 2) / 4;
    public static int Boss(int wave) => 25 + 5 * Math.Min(5, Band(wave));

    public static int MaxClearRate => Clear(int.MaxValue);
    public static int MaxBossRate => Boss(int.MaxValue);

    // Validate a loaded sum without iterating over an unbounded wave count. Completed pairs
    // cost 40 at 20, 45 at 25 and 50 thereafter. The first two cannot both be pairs.
    public static bool Valid(ArenaSnapshot snapshot)
    {
        ArenaTotals t = snapshot.Totals;
        int blocks = t.Cleared / 5;
        int pairs = t.Bosses - t.WaveBossCredits - blocks;
        long clears = 10L * Math.Max(0, t.Cleared - 20);
        long bosses = 50L * Math.Max(0, blocks - 5);
        for (int start = 1; start <= 21; start += 5)
        {
            if (start <= 16)
                clears += Math.Clamp(t.Cleared - start + 1, 0, 5) * Clear(start);
            if (start + 4 <= t.Cleared)
                bosses += Boss(start + 4);
        }
        if (t.WaveBossCredits > 0)
            bosses += t.WaveBossCredits * Boss(t.Reached);

        long discount = bosses + 50L * pairs - t.BossShards;
        int first = discount switch { 10 => 4, 5 => 5, 0 => 6, _ => 0 };
        long journalWrites = snapshot.Stamp.Revision - 1 - t.Reached - t.Cleared -
            (snapshot.Phase == ArenaPhase.Terminal ? 1 : 0);
        bool pairNow = t.WaveBossCredits == 2 || snapshot.Plan?.BossCount == 2 || journalWrites > pairs;
        return (snapshot.Version, snapshot.RulesRevision) is (1, 1) or (ArenaSnapshot.CurrentVersion, ArenaSnapshot.CurrentRules) &&
            t.ClearShards == clears &&
            first != 0 && (pairs == 0 ? discount == 0 : first + 2 * (pairs - 1) <= blocks - (pairNow ? 1 : 0)) &&
            (!pairNow || blocks >= 3 && (snapshot.Plan == null || snapshot.Plan.BossCount == 2)) &&
            journalWrites >= 0 && journalWrites <= pairs + Math.Min(1, t.WaveBossCredits);
    }
}
