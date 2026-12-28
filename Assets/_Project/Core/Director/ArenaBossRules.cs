using System;
using System.Numerics;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>Vetted solo and paired encounters on the neutral floor.</summary>
public sealed class ArenaBossRules
{
    public const float WarningSeconds = 1.4f;
    public const float RestSeconds = 6f;
    public const float RecoveryFraction = .15f;
    public const int PadCount = 3;

    public static bool IsBossWave(int wave) => wave > 0 && wave % 5 == 0;

    internal static Vector3 Pad(int index) => index switch
    {
        0 => Vector3.Zero,
        1 => -6 * Vector3.UnitX,
        2 => 6 * Vector3.UnitX,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    // The greybox is convex. Inset the lock point by the same expanded body
    // radius used at admission, including on diagonal hops towards a corner.
    internal static Vector3 Landing(Vector3 target, float radius)
    {
        float limit = 18f - radius * 1.1f;
        return new Vector3(Math.Clamp(target.X, -limit, limit), 0, Math.Clamp(target.Z, -limit, limit));
    }

    internal ArenaBossRules(ContentCatalog catalog, bool slabs)
    {
        var native = catalog.Boss(new ContentId("boss.croaker"));
        var body = catalog.Enemy(native.EnemySpecId);
        if (body.Id != ArenaAccess.CroakerBody || body.Behaviour != EnemyBehaviourKind.Boss ||
            native.MaxSummonedBodies != 0 || body.Brood != null)
            throw new ArgumentException("Expected solo Old Croaker.");
        // Jungle authors only the opening. Enable the existing chained-hop phases
        // locally, retaining the native identity, body, beat and scaling policy.
        Solo = new BossSpec(native.Id, body.Id,
            new[] { native.Phases[0], new BossPhaseSpec(.66f), new BossPhaseSpec(.33f) },
            native.BeatSeconds, native.SpawnsCentral, native.UsesAuthoredMaxHp);
        Appointment = Arrival(Solo, body);

        if (slabs && catalog.TryGetBoss(new ContentId("boss.duneclaw"), out var dune) &&
            dune.EnemySpecId.Value == "enemy.duneclaw" && catalog.TryGetEnemy(dune.EnemySpecId, out var sand) &&
            sand.Behaviour == EnemyBehaviourKind.Boss && sand.Brood == null && dune.BeatSeconds == 1.5f &&
            dune.Phases.Count == 3 && dune.Phases[1].EntersBelow == .66f && dune.Phases[2].EntersBelow == .33f &&
            dune.Phases[0].SummonedBodyCount == 0 && dune.Phases[2].SummonedBodyCount == 0 &&
            dune.Phases[1].Summons.Count == 1 && dune.Phases[1].Summons[0].Count == 3 &&
            dune.Phases[1].Summons[0].SpecId.Value == "enemy.scorpling" &&
            catalog.TryGetEnemy(dune.Phases[1].Summons[0].SpecId, out var child) && child.Brood == null &&
            child.Behaviour == EnemyBehaviourKind.Chaser)
        {
            Duneclaw = dune;
            _slabs = Arrival(dune, sand);
        }
    }

    private static ArenaArrival Arrival(BossSpec boss, EnemySpec body) =>
        new(1, 1, boss.Id, ArenaRole.Boss, ArenaSector.Centre, false, 0, body.ThreatCost, 1);

    internal BossSpec Duneclaw { get; }
    private readonly ArenaArrival _slabs;

    internal bool Compatible(ContentId id) => id == Solo.Id || Duneclaw != null && id == Duneclaw.Id;

    internal const int PairCapacity = 5;
    internal const int PairBudget = 80;

    // One reviewed unordered combination. Both assignments carry their own ordinal.
    public bool CanPair(ContentId first, ContentId second, int wave, int capacity, int budget) =>
        wave >= 20 && IsBossWave(wave) && Duneclaw != null &&
        (first == Solo.Id && second == Duneclaw.Id || first == Duneclaw.Id && second == Solo.Id) &&
        capacity >= PairCapacity && (long)Appointment.Price + _slabs.Price <= budget;

    internal void Pair(ArenaWavePlan plan, int wave, ContentId first, ContentId second)
    {
        if (!CanPair(first, second, wave, ArenaRules.Capacity(wave), PairBudget))
            throw new ArgumentException("Unreviewed or over-budget Arena pair.");
        plan.Objective = ArenaObjective.DoubleBoss;
        plan.Wave = wave;
        plan.Count = 2;
        plan.Cap = PairCapacity;
        plan.Budget = PairBudget;
        plan.Cost = Appointment.Price + _slabs.Price;
        plan.Entries[0] = Require(first);
        plan.Entries[1] = new ArenaArrival(2, 1, second, ArenaRole.Boss, ArenaSector.Centre, false,
            0, Require(second).Price, 1);
    }

    internal ArenaArrival Select(int wave, int seed, ContentId last)
    {
        if (!IsBossWave(wave))
            throw new ArgumentOutOfRangeException(nameof(wave));
        // ModeSpec's seed permutation has exactly half its outputs on each side.
        // Leave the five saved cursors and the regular objective sequence untouched.
        return Duneclaw != null && (last == Solo.Id || last != Duneclaw.Id && (ModeSpec.Mix(wave, seed) & 1) != 0)
            ? _slabs : Appointment;
    }

    internal static int SupportBudget(int wave) => wave < 15 ? 0 : wave <= 20 ? 12 : 20;

    internal ArenaArrival Require(ContentId id)
    {
        if (!Compatible(id))
            throw new ArgumentException("Unavailable Arena boss.");
        return id == Solo.Id ? Appointment : _slabs;
    }

    internal BossSpec Solo { get; }
    internal ArenaArrival Appointment { get; }
}
