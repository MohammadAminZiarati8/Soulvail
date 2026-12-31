using System;
using System.Collections.Generic;
using System.Linq;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Save;

public enum ArenaObjective { Normal, Horde, Elite, Survival, Hunt, Ambush, Hazard, Boss, DoubleBoss }
public enum ArenaRole { Required, Support, Marked, Boss }
public enum ArenaSector { North, East, South, West, Centre }
public enum ArenaTerrain { Bare, Slabs, Cover }

/// <summary>One resolved arrival. Boss references use the BossSpec ID, all others the EnemySpec ID.</summary>
public readonly struct ArenaArrival
{
    public ArenaArrival(int ordinal, int group, ContentId id, ArenaRole role, ArenaSector sector,
        bool elite, float delay, int price, int xp)
    {
        if (ordinal < 1 || group < 1 || id.Value == null || role is < ArenaRole.Required or > ArenaRole.Boss ||
            sector is < ArenaSector.North or > ArenaSector.Centre || elite && role == ArenaRole.Boss ||
            !float.IsFinite(delay) || delay < 0 || price < 0 || xp < 0)
            throw new ArgumentException("Invalid Arena arrival.");
        Ordinal = ordinal;
        Group = group;
        Id = id;
        Role = role;
        Sector = sector;
        Elite = elite;
        Delay = delay;
        Price = price;
        Xp = xp;
    }

    public int Ordinal { get; }
    public int Group { get; }
    public ContentId Id { get; }
    public ArenaRole Role { get; }
    public ArenaSector Sector { get; }
    public bool Elite { get; }
    public float Delay { get; }
    public int Price { get; }
    public int Xp { get; }
}

/// <summary>Post-draw streams and ordered history travel with the resolved plan.</summary>
public sealed class ArenaPlan
{
    public const int MaxArrivals = 40;
    public const int MaxBag = 7;

    // Temporary draw inputs. Only the values used by this recipe cross the capture boundary.
    public record struct Selection(ArenaBalance Balance, IReadOnlyList<ContentId> SpentSolos,
        IReadOnlyList<PairKey> SpentPairs, IReadOnlyList<Assignment> Assignments);
    public record struct Assignment(int Ordinal, ContentId Modifier);

    public record struct PairKey
    {
        public PairKey(ContentId a, ContentId b)
        {
            if (a.Value == null || b.Value == null || a == b)
                throw new ArgumentException("Expected two distinct Arena bosses.");
            (First, Second) = string.CompareOrdinal(a.Value, b.Value) < 0 ? (a, b) : (b, a);
        }

        public ContentId First { get; }
        public ContentId Second { get; }
    }

    public record struct RegularRules(float HpFactor, float DamageFactor, float MoveFactor,
        float CombinedMoveCap, float EliteFactor, float EliteCeiling, float WarningSeconds);
    public record struct Appointment(int Ordinal, ContentId Id, ArenaBalance.Bonuses Bonuses);
    public record struct PairRules(float HpFraction, float HandoffSeconds, float GatherSeconds,
        float TravelSeconds, float RingRadiusMetres, float WalkMetresPerSecond)
    {
        public float WarningSeconds => GatherSeconds + TravelSeconds;
    }
    public record struct ClearTerms(float RestSeconds, float HealFraction);

    // Each assignment owns just its normalized gameplay parameters. No weights, probes or tables.
    public interface IEffect { }
    public record struct Armored(float Reduction, float BreakHp) : IEffect;
    public record struct Haste(float Move) : IEffect;
    public record struct Shielded(float Hp) : IEffect;
    public record struct Regeneration(float DelaySeconds, float HpPerSecond, float LifetimeHp) : IEffect;
    public record struct Berserker(float TriggerHp, float Damage, float Move, float ProtectionSeconds, float LethalFloorHp) : IEffect;
    public record struct Commander(float RadiusMetres, float Damage, float Move) : IEffect;
    public record struct Enraged(float RadiusMetres, float DamagePerStack, float MovePerStack, int StackLimit, float StackSeconds) : IEffect;
    public record struct Explosive(float WarningSeconds, float RadiusMetres, float BaseDamage) : IEffect;
    public record struct Modifier(int Ordinal, ContentId Id, IEffect Effect);

    public ArenaPlan(int wave, ArenaObjective objective, ContentId floorId, ArenaTerrain terrain,
        float duration, RandomState random, IReadOnlyList<ArenaArrival> arrivals,
        IReadOnlyList<ArenaObjective> bag, IReadOnlyList<ulong> signatures, IReadOnlyList<ContentId> recentBosses,
        long requiredBefore = 0, Selection? selection = null)
    {
        if (wave < 1 || floorId.Value == null || objective is < ArenaObjective.Normal or > ArenaObjective.DoubleBoss ||
            terrain is < ArenaTerrain.Bare or > ArenaTerrain.Cover || !float.IsFinite(duration) ||
            (objective == ArenaObjective.Survival ? duration <= 0 : duration != 0))
            throw new ArgumentException("Invalid Arena objective, floor or duration.");

        if (requiredBefore < 0 || requiredBefore > (wave - 1L) * MaxArrivals)
            throw new ArgumentException("Invalid historical kill count.");
        RequiredBefore = requiredBefore;
        Wave = wave;
        Objective = objective;
        FloorId = floorId;
        Terrain = terrain;
        Duration = duration;
        Random = random;
        Arrivals = ArenaSnapshot.Copy(arrivals, MaxArrivals);
        Bag = ArenaSnapshot.Copy(bag, MaxBag);
        Signatures = ArenaSnapshot.Copy(signatures, 2);
        RecentBosses = ArenaSnapshot.Copy(recentBosses, 3);

        if (Arrivals.Count == 0 || Bag.Any(card => card is < ArenaObjective.Normal or > ArenaObjective.Hazard) ||
            Bag.Distinct().Count() != Bag.Count || RecentBosses.Any(id => id.Value == null) ||
            RecentBosses.Count == 2 || RecentBosses.Count == 3 && (wave < 20 || RecentBosses[1] == RecentBosses[2]))
            throw new ArgumentException("Invalid Arena draw or history.");

        int group = 0, count = 0, marked = 0, requiredBodies = 0;
        bool elite = false;
        long cost = 0, xp = 0;
        float lastDelay = 0;
        for (int i = 0; i < Arrivals.Count; i++)
        {
            ArenaArrival entry = Arrivals[i];
            elite |= entry.Elite;
            if (entry.Group == group + 1)
            {
                group++;
                count = 0;
            }
            count++;
            cost += entry.Price;
            xp += entry.Xp;
            if (entry.Ordinal != i + 1 || entry.Group != group || group > 5 || count > 8 ||
                entry.Delay < lastDelay || cost > int.MaxValue || xp > int.MaxValue)
                throw new ArgumentException("Invalid Arena arrival order or budget.");
            lastDelay = entry.Delay;
            if (entry.Role == ArenaRole.Required)
                requiredBodies++;
            if (entry.Role == ArenaRole.Marked)
                marked++;
            if (entry.Role == ArenaRole.Boss)
            {
                if (BossCount != i || i > 0 && entry.Id == Arrivals[0].Id)
                    throw new ArgumentException("Expected distinct Arena bosses before support.");
                BossCount++;
            }
        }

        int required = objective == ArenaObjective.DoubleBoss ? 2 : objective == ArenaObjective.Boss ? 1 : 0;
        if (BossCount != required || (wave % 5 == 0) != (required > 0) ||
            required == 2 && (wave < 20 || Arrivals.Count != 2) ||
            required == 1 && Arrivals.Skip(1).Any(row => row.Role != ArenaRole.Support || row.Elite) ||
            required == 0 && Arrivals.Any(row => row.Role == ArenaRole.Support) ||
            required == 0 && objective is not (ArenaObjective.Survival or ArenaObjective.Hunt) && requiredBodies == 0 ||
            (objective == ArenaObjective.Hunt ? marked is < 1 or > 2 : marked != 0))
            throw new ArgumentException("Arena targets do not match the objective.");

        LayoutId = new ContentId(terrain switch
        {
            ArenaTerrain.Bare => "layout.arena.bare",
            ArenaTerrain.Slabs => "layout.arena.slabs",
            _ => "layout.arena.cover"
        });
        LastSolo = RecentBosses.Count == 0 ? default : RecentBosses[0];
        RecentFight = RecentBosses.Count == 3
            ? Array.AsReadOnly(new[] { RecentBosses[1], RecentBosses[2] }) : RecentBosses;

        // The current encounters have fixed admission limits. A late lone legacy Croaker
        // has neither support claims nor a support budget.
        int support = BossCount == 1 ? Arrivals.Count - 1 : 0;
        Cap = BossCount switch
        {
            2 => ArenaBossRules.PairCapacity,
            1 => (Arrivals[0].Id.Value == "boss.duneclaw" ? 4 : 1) + support,
            _ => ArenaRules.Capacity(wave)
        };
        long budget = BossCount switch
        {
            2 => ArenaBossRules.PairBudget,
            1 => (long)Arrivals[0].Price + (support > 0 ? ArenaBossRules.SupportBudget(wave) : 0),
            _ => ArenaRules.Budget(wave)
        };
        if (budget > int.MaxValue || Cap > ArenaRules.BodyLimit)
            throw new ArgumentException("Invalid Arena admission limits.");
        Budget = (int)budget;
        ReservedThreat = objective == ArenaObjective.Hazard ? (Budget * 15 + 99) / 100 : 0;
        if (selection.HasValue && cost + ReservedThreat > Budget)
            throw new ArgumentException("Arena recipe exceeds its admission limits.");

        IsLegacy = !selection.HasValue;
        var balance = selection?.Balance;
        if (selection is Selection draw)
        {
            if (balance == null)
                throw new ArgumentException("Missing resolved Arena settings.");
            SpentSolos = Cycle(draw.SpentSolos, 10, (a, b) => string.CompareOrdinal(a.Value, b.Value));
            SpentPairs = Cycle(draw.SpentPairs, 12, (a, b) => a.First == b.First
                ? string.CompareOrdinal(a.Second.Value, b.Second.Value) : string.CompareOrdinal(a.First.Value, b.First.Value));
            ValidateSelection();
            Modifiers = ResolveModifiers(balance, draw.Assignments);
        }

        // Rules 1 remains the live path. Its factors must be reproducible without today's asset.
        bool boss = BossCount > 0;
        if (Arrivals.Count > BossCount)
        {
            int regularWave = boss ? wave - 1 : wave;
            var bonus = balance?.Regular.At(regularWave) ?? default;
            Regular = new RegularRules(IsLegacy ? ArenaRules.Hp(wave, false) : 1 + bonus.Hp,
                IsLegacy ? ArenaRules.Damage(wave) : 1 + bonus.Damage, 1 + bonus.MoveOrCut,
                balance?.CombinedMoveFactor ?? 0, elite ? balance?.EliteFactor ?? 1.2f : 1,
                elite ? balance?.EliteCeiling ?? 1.5f : 0, balance?.Clocks.RegularWarningSeconds ?? ArenaSpawns.WarningSeconds);
        }
        if (boss)
        {
            BossWarningSeconds = balance?.Clocks.BossWarningSeconds ?? ArenaBossRules.WarningSeconds;
            var appointments = new Appointment[BossCount];
            var attacks = IsLegacy ? null : new List<ContentId>();
            for (int i = 0; i < BossCount; i++)
            {
                var row = Arrivals[i];
                var solo = balance?.Solos.FirstOrDefault(s => s.Id == row.Id) ?? default;
                if (!IsLegacy && solo.Id != row.Id)
                    throw new ArgumentException("Missing appointed Arena boss settings.");
                appointments[i] = new Appointment(row.Ordinal, row.Id, IsLegacy ? default : solo.Growth.At(wave));
                attacks?.AddRange(solo.RepeatAttacks);
            }
            Appointments = Array.AsReadOnly(appointments);
            if (attacks != null)
                RepeatAttacks = attacks.AsReadOnly();
        }
        if (BossCount == 2)
            Pair = new PairRules(balance?.PairedHpFraction ?? .7f, balance?.Clocks.HandoffSeconds ?? 1.25f,
                balance?.Clocks.GatherSeconds ?? 1.25f, ArenaBalance.HopTravelSeconds,
                balance?.Clocks.RingRadiusMetres ?? Ai.CroakerBehaviour.ShockwaveMaxRadius,
                balance?.Clocks.WalkMetresPerSecond ?? 3.1f);
        Terms = boss ? new ClearTerms(balance?.Clocks.BossRestSeconds ?? ArenaBossRules.RestSeconds,
            balance?.BossHealFraction ?? ArenaBossRules.RecoveryFraction)
            : new ClearTerms(balance?.Clocks.RegularRestSeconds ?? ArenaRules.OrdinaryRestSeconds, 0);
    }

    public long RequiredBefore { get; }
    public int Wave { get; }
    public ArenaObjective Objective { get; }
    public ContentId FloorId { get; }
    public ArenaTerrain Terrain { get; }
    public float Duration { get; }
    public RandomState Random { get; }
    public IReadOnlyList<ArenaArrival> Arrivals { get; }
    public IReadOnlyList<ArenaObjective> Bag { get; }
    public IReadOnlyList<ulong> Signatures { get; }
    public IReadOnlyList<ContentId> RecentBosses { get; }
    public int BossCount { get; }
    public bool IsLegacy { get; }
    public int Cap { get; }
    public int Budget { get; }
    public int ReservedThreat { get; }
    public ContentId LayoutId { get; }
    public ContentId LastSolo { get; }
    public IReadOnlyList<ContentId> RecentFight { get; }
    public IReadOnlyList<ContentId> SpentSolos { get; } = Array.Empty<ContentId>();
    public IReadOnlyList<PairKey> SpentPairs { get; } = Array.Empty<PairKey>();
    public IReadOnlyList<Modifier> Modifiers { get; } = Array.Empty<Modifier>();
    public RegularRules? Regular { get; }
    public float BossWarningSeconds { get; }
    public IReadOnlyList<Appointment> Appointments { get; } = Array.Empty<Appointment>();
    public IReadOnlyList<ContentId> RepeatAttacks { get; } = Array.Empty<ContentId>();
    public PairRules? Pair { get; }
    public ClearTerms Terms { get; }

    private static IReadOnlyList<T> Cycle<T>(IReadOnlyList<T> source, int maximum, Comparison<T> compare)
    {
        var copy = ArenaSnapshot.Copy(source, maximum, compare);
        for (int i = 1; i < copy.Count; i++)
            if (compare(copy[i - 1], copy[i]) == 0)
                throw new ArgumentException("Duplicate spent Arena identity.");
        return copy;
    }

    private void ValidateSelection()
    {
        // Current replay capabilities are independent of enabled flags and draw weights.
        bool paired = RecentFight.Count == 2;
        if (SpentSolos.Any(id => id.Value is not ("boss.croaker" or "boss.duneclaw")) ||
            SpentPairs.Any(key => key.First.Value != "boss.croaker" || key.Second.Value != "boss.duneclaw") ||
            SpentSolos.Count > Wave / 5 - (paired ? 1 : 0) ||
            Wave < 25 && !paired && SpentPairs.Count != 0 ||
            (Wave < 5 ? RecentBosses.Count != 0 : !SpentSolos.Contains(LastSolo)) ||
            paired && !SpentPairs.Contains(new PairKey(RecentFight[0], RecentFight[1])) ||
            BossCount > 0 && (RecentFight.Count != BossCount || Arrivals[0].Id != RecentFight[0] ||
                BossCount == 2 && Arrivals[1].Id != RecentFight[1]))
            throw new ArgumentException("Inconsistent Arena appointments or cycles.");

        bool slabs = BossCount == 2 || BossCount == 1 && Arrivals[0].Id.Value == "boss.duneclaw";
        if (Terrain != (slabs ? ArenaTerrain.Slabs : ArenaTerrain.Bare))
            throw new ArgumentException("Incompatible Arena layout.");
        if (BossCount != 1 || Arrivals.Count == 1)
            return;
        if (Wave < 15 || Arrivals.Count != (Wave <= 20 ? 3 : 5) || Arrivals[1].Sector == ArenaSector.Centre)
            throw new ArgumentException("Incompatible Arena support group.");
        foreach (var row in Arrivals.Skip(1))
        {
            string id = row.Ordinal switch { 3 => "enemy.bullfrog", 4 => "enemy.scorpion", _ => "enemy.frog" };
            if (row.Id.Value != id || row.Group != 2 || row.Xp != 0 || row.Sector != Arrivals[1].Sector || row.Delay != 0)
                throw new ArgumentException("Incompatible Arena support arrival.");
        }
    }

    private IReadOnlyList<Modifier> ResolveModifiers(ArenaBalance balance, IReadOnlyList<Assignment> rows)
    {
        int count = rows?.Count ?? -1;
        if (count < 0 || count > balance.Limits.SimultaneousLimit ||
            count > balance.Bands.Last(b => b.Start <= Wave).Limit || BossCount != 0 && count != 0)
            throw new ArgumentException("Invalid Arena modifier count.");
        var result = new Modifier[count];
        for (int i = 0; i < result.Length; i++)
        {
            var (ordinal, id) = rows[i];
            if (ordinal <= (i == 0 ? 0 : result[i - 1].Ordinal) || ordinal > Arrivals.Count)
                throw new ArgumentException("Expected unique Arena modifier ordinals in arrival order.");
            var body = Arrivals[ordinal - 1];
            var rule = balance.Modifiers.FirstOrDefault(m => m.Id == id);
            if (body.Elite || body.Role != ArenaRole.Required || rule.Id.Value == null ||
                Wave < rule.Gate.FirstWave || !rule.Targets.Any(t => t.Enemy == body.Id) ||
                result.Take(i).Count(m => m.Id == id) >= rule.Limit)
                throw new ArgumentException("Invalid Arena modifier assignment.");
            result[i] = new Modifier(ordinal, id, ResolveEffect(id, balance.Effects));
        }
        return Array.AsReadOnly(result);
    }

    private static IEffect ResolveEffect(ContentId id, ArenaBalance.EffectValues e) => id.Value switch
    {
        "modifier.armored" => new Armored(e.ArmorReduction, e.ArmorBreakHp),
        "modifier.haste" => new Haste(e.HasteMove),
        "modifier.shielded" => new Shielded(e.ShieldHp),
        "modifier.regeneration" => new Regeneration(e.RegenDelaySeconds, e.RegenHpPerSecond, e.RegenLifetimeHp),
        "modifier.berserker" => new Berserker(e.BerserkerTriggerHp, e.BerserkerDamage, e.BerserkerMove,
            e.ProtectionSeconds, e.LethalFloorHp),
        "modifier.commander" => new Commander(e.CommanderRadiusMetres, e.CommanderDamage, e.CommanderMove),
        "modifier.enraged" => new Enraged(e.EnragedRadiusMetres, e.DamagePerStack, e.MovePerStack, e.StackLimit, e.StackSeconds),
        "modifier.explosive" => new Explosive(e.BlastWarningSeconds, e.BlastRadiusMetres, e.BlastBaseDamage),
        _ => throw new ArgumentException("Unknown Arena modifier.")
    };

    // A regular draw cannot spend a boss. A boss can only extend or restart its own cycle.
    internal bool Follows(ArenaPlan previous)
    {
        if (previous.IsLegacy)
            return true;
        if (IsLegacy || FloorId != previous.FloorId)
            return false;
        if (BossCount == 0)
            return RecentBosses.SequenceEqual(previous.RecentBosses) &&
                SpentSolos.SequenceEqual(previous.SpentSolos) && SpentPairs.SequenceEqual(previous.SpentPairs);
        if (BossCount == 1)
            return SpentPairs.SequenceEqual(previous.SpentPairs) &&
                Advances(previous.SpentSolos, SpentSolos, LastSolo);
        return previous.RecentFight.Count == 1 && LastSolo == previous.LastSolo &&
            SpentSolos.SequenceEqual(previous.SpentSolos) &&
            Advances(previous.SpentPairs, SpentPairs, new PairKey(RecentFight[0], RecentFight[1]));
    }

    private static bool Advances<T>(IReadOnlyList<T> prior, IReadOnlyList<T> next, T accepted) =>
        next.Count == 1 || next.Count == prior.Count + 1 && !prior.Contains(accepted) && prior.All(next.Contains);

    internal bool Matches(ArenaPlan other) => RequiredBefore == other.RequiredBefore && Wave == other.Wave && Objective == other.Objective &&
        FloorId == other.FloorId && Terrain == other.Terrain && Duration == other.Duration &&
        Random.Equals(other.Random) && Arrivals.SequenceEqual(other.Arrivals) && Bag.SequenceEqual(other.Bag) &&
        Signatures.SequenceEqual(other.Signatures) && RecentBosses.SequenceEqual(other.RecentBosses) &&
        Cap == other.Cap && Budget == other.Budget && ReservedThreat == other.ReservedThreat &&
        IsLegacy == other.IsLegacy && LayoutId == other.LayoutId && Regular == other.Regular &&
        BossWarningSeconds == other.BossWarningSeconds && Pair == other.Pair && Terms == other.Terms &&
        Appointments.SequenceEqual(other.Appointments) && RepeatAttacks.SequenceEqual(other.RepeatAttacks) &&
        SpentSolos.SequenceEqual(other.SpentSolos) && SpentPairs.SequenceEqual(other.SpentPairs) &&
        Modifiers.SequenceEqual(other.Modifiers);

    internal void ValidateContent(ContentCatalog catalog, ModeSpec mode)
    {
        if (FloorId != mode.Arenas[0].ArenaId || RecentBosses.Any(id => !catalog.TryGetBoss(id, out _)))
            throw new ArgumentException("Unknown Arena floor or boss history.");
        foreach (ArenaArrival entry in Arrivals)
        {
            if (entry.Role == ArenaRole.Boss)
            {
                if (!catalog.TryGetBoss(entry.Id, out BossSpec boss) ||
                    !catalog.TryGetEnemy(boss.EnemySpecId, out EnemySpec body) || body.Behaviour != EnemyBehaviourKind.Boss)
                    throw new ArgumentException($"Missing Arena boss '{entry.Id}'.");
            }
            else if (!catalog.TryGetEnemy(entry.Id, out EnemySpec enemy) || enemy.Behaviour == EnemyBehaviourKind.Boss ||
                !mode.Roster.Any(row => row.SpecId == entry.Id))
                throw new ArgumentException($"Unknown Arena enemy '{entry.Id}'.");
        }
    }
}
