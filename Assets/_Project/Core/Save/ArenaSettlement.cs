using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;

namespace Soulvail.Core.Save;

public enum ArenaState { Blocked, Empty, Prepared, Bound, Active, Terminal, Paid, Retired }
public enum ArenaBonus { Unavailable, Cancelled, Skipped, Verified }

/// <summary>Derive the next legal operation from the two committed files. No event authorizes a payment.</summary>
public static class ArenaSettlement
{
    // Omit hero to include all records. Never let a preview or foreign file improve the entry.
    public static int BestWave(PlayerProfile profile, ArenaSnapshot? slot, ContentCatalog catalog, ContentId hero = default)
    {
        int settled = hero.Value == null ? profile.Arena.HighestWave : profile.Arena.BestWave(hero);
        if (slot is ArenaSnapshot saved && (hero.Value == null || saved.HeroId == hero) &&
            Inspect(profile, slot, catalog) is ArenaState.Active or ArenaState.Terminal)
            return Math.Max(settled, saved.Totals.Reached);
        return settled;
    }

    public static ArenaState Inspect(PlayerProfile profile, ArenaSnapshot? slot, ContentCatalog catalog)
    {
        if (profile.Version != PlayerProfile.CurrentVersion || !profile.Arena.Unlocked ||
            !catalog.TryGetMode(ArenaSnapshot.Mode, out var mode) || mode.Arena == null)
            return ArenaState.Blocked;

        var progress = profile.Arena;
        if (slot is not ArenaSnapshot snapshot)
            return progress.ActiveAttempt != Guid.Empty ? ArenaState.Blocked :
                progress.SettledSequence == 0 ? ArenaState.Empty : ArenaState.Retired;

        var id = snapshot.Stamp;
        if (progress.Lineage != id.Lineage || !ArenaRewards.Valid(snapshot) ||
            !catalog.TryGetCharacter(snapshot.HeroId, out _) ||
            !ClassUnlocks.IsUnlocked(snapshot.HeroId, profile, catalog))
            return ArenaState.Blocked;

        var t = snapshot.Totals;
        int best = progress.BestWave(snapshot.HeroId);
        if (id.Sequence == progress.SettledSequence)
        {
            return progress.ActiveAttempt == Guid.Empty && snapshot.Phase == ArenaPhase.Terminal &&
                progress.Receipt is ArenaReceipt receipt && receipt.AttemptId == id.AttemptId &&
                receipt.HeroId == snapshot.HeroId && receipt.Wave == t.Reached &&
                receipt.BasePaid == t.BaseDue && best == Math.Max(t.PreviousBest, t.Reached)
                ? ArenaState.Paid : ArenaState.Blocked;
        }

        if (id.Sequence - 1 != progress.SettledSequence || progress.Receipt?.AttemptId == id.AttemptId ||
            t.PreviousBest != best)
            return ArenaState.Blocked;
        if (progress.ActiveAttempt == Guid.Empty && snapshot.Phase == ArenaPhase.Prepared)
            return ArenaState.Prepared;
        if (progress.ActiveAttempt != id.AttemptId)
            return ArenaState.Blocked;
        return snapshot.Phase switch
        {
            ArenaPhase.Prepared => ArenaState.Bound,
            ArenaPhase.Opening or ArenaPhase.Rest => ArenaState.Active,
            ArenaPhase.Terminal => ArenaState.Terminal,
            _ => ArenaState.Blocked
        };
    }

    public static PlayerProfile Reconcile(PlayerProfile profile, ArenaSnapshot snapshot, ContentCatalog catalog)
    {
        snapshot.ValidateContent(catalog);
        var progress = profile.Arena;
        var id = snapshot.Stamp;
        switch (Inspect(profile, snapshot, catalog))
        {
            case ArenaState.Prepared:
                return profile.WithArena(new ArenaProgress(progress.Lineage, true, progress.Bests,
                    id.AttemptId, progress.SettledSequence, progress.Receipt, progress.TestStartSeed));
            case ArenaState.Terminal:
                int amount = checked((int)snapshot.Totals.BaseDue);
                int balance = checked(profile.Shards + amount);
                var rows = new List<ArenaBest>(progress.Bests);
                if (snapshot.Totals.Reached > snapshot.Totals.PreviousBest)
                {
                    var best = new ArenaBest(snapshot.HeroId, snapshot.Totals.Reached);
                    int index = rows.FindIndex(row => row.HeroId == snapshot.HeroId);
                    if (index < 0)
                        rows.Add(best);
                    else
                        rows[index] = best;
                }
                var receipt = new ArenaReceipt(id.AttemptId, snapshot.HeroId, snapshot.Totals.Reached, amount, false);
                return profile.WithShards(balance).WithArena(new ArenaProgress(progress.Lineage, true,
                    rows, default, id.Sequence, receipt, progress.TestStartSeed));
            case ArenaState.Blocked:
                throw new InvalidOperationException("Conflicting Arena settlement.");
            default:
                return profile;
        }
    }

    public static bool Eligible(PlayerProfile profile, ArenaSnapshot terminal, ContentCatalog catalog) =>
        Inspect(profile, terminal, catalog) == ArenaState.Paid &&
        profile.Arena.Receipt is { BasePaid: > 0, BonusClaimed: false };

    public static PlayerProfile Bonus(PlayerProfile profile, ArenaSnapshot terminal, ArenaStamp expected,
        ContentCatalog catalog, ArenaBonus confirmation)
    {
        if (confirmation != ArenaBonus.Verified || !terminal.CanRetire(expected) ||
            !Eligible(profile, terminal, catalog))
            return profile;
        var progress = profile.Arena;
        var prior = progress.Receipt.Value;
        var paid = new ArenaReceipt(prior.AttemptId, prior.HeroId, prior.Wave, prior.BasePaid, true);
        return profile.WithShards(checked(profile.Shards + prior.BasePaid)).WithArena(
            new ArenaProgress(progress.Lineage, true, progress.Bests, default,
                progress.SettledSequence, paid, progress.TestStartSeed));
    }
}
