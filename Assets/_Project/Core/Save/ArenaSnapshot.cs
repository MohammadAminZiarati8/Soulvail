using System;
using System.Collections.Generic;
using Soulvail.Core.Content;

namespace Soulvail.Core.Save;

public enum ArenaPhase { Prepared, Opening, Rest, Terminal }
public enum ArenaOutcome { None, Death, Finish }

/// <summary>Compare the whole stamp before retiring a terminal or advancing its revision.</summary>
public readonly struct ArenaStamp
{
    public ArenaStamp(Guid lineage, long sequence, Guid attemptId, long revision)
    {
        if (lineage == Guid.Empty || attemptId == Guid.Empty || sequence < 1 || revision < 1)
            throw new ArgumentException("Invalid Arena identity or revision.");

        Lineage = lineage;
        Sequence = sequence;
        AttemptId = attemptId;
        Revision = revision;
    }

    public Guid Lineage { get; }
    public long Sequence { get; }
    public Guid AttemptId { get; }
    public long Revision { get; }

    public bool SameAttempt(ArenaStamp other) =>
        Lineage == other.Lineage && Sequence == other.Sequence && AttemptId == other.AttemptId;
}

/// <summary>Amounts already earned under the saved rules. The terminal freezes the same breakdown.</summary>
public readonly struct ArenaTotals
{
    public ArenaTotals(int reached, int cleared, int previousBest, long kills, int bosses,
        int waveBossCredits, float elapsed, double damage, long clearShards, long bossShards)
    {
        if (cleared < 0 || reached < cleared || reached - cleared > 1 || previousBest < 0 ||
            kills < 0 || waveBossCredits is < 0 or > 2 || bosses < waveBossCredits ||
            !float.IsFinite(elapsed) || elapsed < 0 || !double.IsFinite(damage) || damage < 0 ||
            clearShards < 0 || bossShards < 0 || clearShards > long.MaxValue - bossShards ||
            cleared == 0 && clearShards != 0 || bosses == 0 && bossShards != 0)
            throw new ArgumentException("Invalid Arena counters or amounts.");

        // Journal credits belong to the interrupted wave. Its kills may still be replayed.
        int completedBossWaves = cleared / 5;
        int completedBosses = bosses - waveBossCredits;
        if (completedBosses < completedBossWaves || completedBosses > 2 * completedBossWaves ||
            kills < completedBosses || waveBossCredits != 0 && (reached == cleared || reached % 5 != 0))
            throw new ArgumentException("Invalid Arena boss credits.");

        Reached = reached;
        Cleared = cleared;
        PreviousBest = previousBest;
        Kills = kills;
        Bosses = bosses;
        WaveBossCredits = waveBossCredits;
        Elapsed = elapsed;
        Damage = damage;
        ClearShards = clearShards;
        BossShards = bossShards;
    }

    public int Reached { get; }
    public int Cleared { get; }
    public int PreviousBest { get; }
    public long Kills { get; }
    public int Bosses { get; }
    public int WaveBossCredits { get; }
    public float Elapsed { get; }
    public double Damage { get; }
    public long ClearShards { get; }
    public long BossShards { get; }
    public long BaseDue => ClearShards + BossShards;

    internal bool Matches(in ArenaTotals other) =>
        Reached == other.Reached && Cleared == other.Cleared && PreviousBest == other.PreviousBest &&
        Kills == other.Kills && Bosses == other.Bosses && WaveBossCredits == other.WaveBossCredits &&
        Elapsed == other.Elapsed && Damage == other.Damage &&
        ClearShards == other.ClearShards && BossShards == other.BossShards;
}

/// <summary>One committed boundary. Rest holds the next draw. Terminal carries only the frozen result.</summary>
public readonly struct ArenaSnapshot
{
    public const int CurrentVersion = 1;
    public const int CurrentRules = 1;
    public static readonly ContentId Mode = new("mode.arena");

    public ArenaSnapshot(ArenaStamp stamp, ContentId heroId, int seed, ArenaPhase phase, ArenaTotals totals,
        ArenaPlan plan = null, ArenaBuild build = null, float restSeconds = 0, ArenaOutcome outcome = ArenaOutcome.None, float? recovered = null)
    {
        if (recovered is float heal && (phase != ArenaPhase.Rest || !float.IsFinite(heal) || heal < 0 ||
            build == null || heal > build.Hp || totals.Cleared % 5 != 0 && heal != 0))
            throw new ArgumentException("Invalid Arena clear recovery.");

        if (stamp.Revision < 1 || heroId.Value == null || !float.IsFinite(restSeconds) ||
            stamp.Revision < 1L + totals.Reached + totals.Cleared + (phase == ArenaPhase.Terminal ? 1 : 0) ||
            (phase == ArenaPhase.Rest ? restSeconds <= 0 : restSeconds != 0))
            throw new ArgumentException("Invalid Arena header or rest duration.");

        if (phase == ArenaPhase.Terminal)
        {
            if (plan != null || build != null || totals.Reached == 0 || stamp.Revision == 1 ||
                outcome is not (ArenaOutcome.Death or ArenaOutcome.Finish) ||
                outcome == ArenaOutcome.Death && totals.Cleared == totals.Reached)
                throw new ArgumentException("Invalid Arena terminal.");
        }
        else
        {
            if (plan == null || build == null || outcome != ArenaOutcome.None ||
                plan.Wave - 1 != totals.Cleared || stamp.Revision == long.MaxValue)
                throw new ArgumentException("Invalid Arena checkpoint.");

            bool valid = phase switch
            {
                ArenaPhase.Prepared => stamp.Revision == 1 && totals.Reached == 0 && totals.Elapsed == 0 &&
                    totals.Kills == 0 && totals.Damage == 0 && build.Level == 1 && build.Xp == 0,
                ArenaPhase.Opening => stamp.Revision > 1 && totals.Reached == plan.Wave &&
                    totals.WaveBossCredits <= plan.BossCount,
                ArenaPhase.Rest => stamp.Revision > 1 && totals.Reached > 0 && totals.Reached == totals.Cleared,
                _ => false
            };
            if (!valid)
                throw new ArgumentException("Arena phase does not match the saved wave.");
        }

        Version = CurrentVersion;
        Stamp = stamp;
        HeroId = heroId;
        Seed = seed;
        Phase = phase;
        Totals = totals;
        Plan = plan;
        Build = build;
        RestSeconds = restSeconds;
        Recovered = recovered;
        Outcome = outcome;
    }

    public int Version { get; }
    public int RulesRevision => CurrentRules;
    public ContentId ModeId => Mode;
    public ArenaStamp Stamp { get; }
    public ContentId HeroId { get; }
    public int Seed { get; }
    public ArenaPhase Phase { get; }
    public ArenaTotals Totals { get; }
    public ArenaPlan Plan { get; }
    public ArenaBuild Build { get; }
    public float? Recovered { get; }
    public float RestSeconds { get; }
    public ArenaOutcome Outcome { get; }

    public bool Matches(ArenaSnapshot other) => Stamp.SameAttempt(other.Stamp) &&
        Stamp.Revision == other.Stamp.Revision && HeroId == other.HeroId && Seed == other.Seed &&
        Recovered == other.Recovered && Phase == other.Phase && Outcome == other.Outcome && RestSeconds == other.RestSeconds &&
        Totals.Matches(other.Totals) && (Phase == ArenaPhase.Terminal ||
            // A successful write acknowledges the same two immutable objects.
            // Recovery may supply independently decoded copies and must compare their contents.
            (ReferenceEquals(Plan, other.Plan) || Plan.Matches(other.Plan)) &&
            (ReferenceEquals(Build, other.Build) || Build.Matches(other.Build)));

    public bool CanReplace(ArenaSnapshot? previous)
    {
        if (Version != CurrentVersion)
            return false;
        if (previous is not ArenaSnapshot prior)
            return Phase == ArenaPhase.Prepared;

        if (prior.Phase == ArenaPhase.Terminal || !Stamp.SameAttempt(prior.Stamp) ||
            Stamp.Revision - 1 != prior.Stamp.Revision || HeroId != prior.HeroId || Seed != prior.Seed ||
            Totals.PreviousBest != prior.Totals.PreviousBest || Totals.Elapsed < prior.Totals.Elapsed ||
            Totals.Damage < prior.Totals.Damage || Totals.Kills < prior.Totals.Kills ||
            Totals.Bosses < prior.Totals.Bosses || Totals.ClearShards < prior.Totals.ClearShards ||
            Totals.BossShards < prior.Totals.BossShards)
            return false;

        // Only a clear changes completed totals. In-wave writes can advance appointed credits
        // without changing the previously cleared waves or repricing those credits.
        if (Phase != ArenaPhase.Rest && (Totals.Cleared != prior.Totals.Cleared ||
            Totals.ClearShards != prior.Totals.ClearShards ||
            Totals.Bosses - prior.Totals.Bosses != Totals.WaveBossCredits - prior.Totals.WaveBossCredits))
            return false;
        if (Totals.Bosses == prior.Totals.Bosses && Totals.BossShards != prior.Totals.BossShards)
            return false;

        if (Phase == ArenaPhase.Terminal)
            return prior.Phase != ArenaPhase.Prepared && Totals.Reached == prior.Totals.Reached &&
                Totals.WaveBossCredits <= prior.Plan.BossCount;

        if (Build.Level < prior.Build.Level || Build.Level == prior.Build.Level && Build.Xp < prior.Build.Xp ||
            !Build.Retains(prior.Build))
            return false;

        if (Phase == ArenaPhase.Rest)
            return prior.Phase == ArenaPhase.Opening && Totals.Cleared == prior.Totals.Reached &&
                Totals.Bosses - prior.Totals.Bosses == prior.Plan.BossCount - prior.Totals.WaveBossCredits;

        if (Phase != ArenaPhase.Opening || !Plan.Matches(prior.Plan) ||
            Totals.Damage != prior.Totals.Damage || Totals.Kills != prior.Totals.Kills)
            return false;
        if (prior.Phase == ArenaPhase.Rest)
            return Totals.WaveBossCredits == 0;
        return Build.Matches(prior.Build) && Totals.Elapsed == prior.Totals.Elapsed &&
            (prior.Phase == ArenaPhase.Prepared
                ? Totals.WaveBossCredits == 0
                : Totals.WaveBossCredits > prior.Totals.WaveBossCredits);
    }

    public bool CanRetire(ArenaStamp expected) => Phase == ArenaPhase.Terminal &&
        Stamp.SameAttempt(expected) && Stamp.Revision == expected.Revision;

    public void ValidateContent(ContentCatalog catalog)
    {
        if (Version != CurrentVersion || catalog == null || !catalog.TryGetMode(Mode, out ModeSpec mode) ||
            mode.Arena == null || !catalog.TryGetCharacter(HeroId, out CharacterSpec hero))
            throw new ArgumentException("Missing Arena mode or hero.");

        Plan?.ValidateContent(catalog, mode);
        Build?.ValidateContent(catalog, mode, hero);
    }

    internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source, int maximum)
    {
        if (source == null || source.Count > maximum)
            throw new ArgumentException($"Missing or oversized Arena {typeof(T).Name} array.");

        var copy = new T[source.Count];
        for (int i = 0; i < copy.Length; i++)
            copy[i] = source[i];
        return Array.AsReadOnly(copy);
    }
}
