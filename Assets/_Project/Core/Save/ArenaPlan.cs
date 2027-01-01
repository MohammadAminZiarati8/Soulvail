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
    public record struct Assignment(int Ordinal, ContentId Modifier)
    {
        // The composer boxes each immutable payload once, outside the draw loop.
        internal Assignment(int ordinal, ContentId id, IEffect effect) : this(ordinal, id) => Effect = effect;
        internal IEffect Effect { get; } = null;
    }

    // Persist only the resolved values used by this wave. Runtime identifies the consumers
    // that were active at acceptance, independently of later implementation changes.
    public const string LegacyRuntime = "arena.g2";
    public const string ClearTermsRuntime = "arena.g2-clear-terms";
    public const string RegularGrowthRuntime = "arena.regular-growth";
    public const string CurrentRuntime = "arena.regular-movement";
    public record struct Resolved(ContentId Runtime, RegularRules? Regular, float BossWarningSeconds,
        IReadOnlyList<Appointment> Appointments, IReadOnlyList<ContentId> RepeatAttacks, PairRules? Pair,
        ClearTerms Terms, IReadOnlyList<ContentId> SpentSolos, IReadOnlyList<PairKey> SpentPairs,
        IReadOnlyList<Modifier> Modifiers);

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
        float CombinedMoveCap, float EliteFactor, float EliteCeiling, float WarningSeconds)
    {
        public float Hp(bool elite) => elite ? Math.Min(EliteCeiling, HpFactor * EliteFactor) : HpFactor;

        // Practice runs skip checkpoint allocation. Use the same resolver for both paths.
        public static RegularRules Resolve(ArenaBalance balance, int wave, bool boss, bool elite)
        {
            var bonus = balance.Regular.At(boss ? wave - 1 : wave);
            return new RegularRules(1 + bonus.Hp, 1 + bonus.Damage, 1 + bonus.MoveOrCut,
                balance.CombinedMoveFactor, elite ? balance.EliteFactor : 1,
                elite ? balance.EliteCeiling : 0, balance.Clocks.RegularWarningSeconds);
        }
    }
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
    public record struct Explosive(float WarningSeconds, float RadiusMetres, float BaseDamage) : IEffect
    {
        internal bool ValidGeometry => In(WarningSeconds, 1.5f, 60) && In(RadiusMetres, .01f, 18) &&
            (WarningSeconds - .4f) * 3 > RadiusMetres + ArenaSpawns.PlayerRadius;
    }
    public record struct Modifier(int Ordinal, ContentId Id, IEffect Effect);

    public ArenaPlan(int wave, ArenaObjective objective, ContentId floorId, ArenaTerrain terrain,
        float duration, RandomState random, IReadOnlyList<ArenaArrival> arrivals,
        IReadOnlyList<ArenaObjective> bag, IReadOnlyList<ulong> signatures, IReadOnlyList<ContentId> recentBosses,
        long requiredBefore = 0, Selection? selection = null, Resolved? resolved = null)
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
        if ((selection.HasValue || resolved.HasValue) && cost + ReservedThreat > Budget)
            throw new ArgumentException("Arena recipe exceeds its admission limits.");

        if (resolved is Resolved saved)
        {
            if (selection.HasValue || saved.Runtime.Value is not (LegacyRuntime or ClearTermsRuntime or RegularGrowthRuntime or CurrentRuntime))
                throw new ArgumentException("Unsupported Arena runtime.");
            Runtime = saved.Runtime;
            Regular = saved.Regular;
            BossWarningSeconds = saved.BossWarningSeconds;
            Appointments = ArenaSnapshot.Copy(saved.Appointments, 2);
            RepeatAttacks = ArenaSnapshot.Copy(saved.RepeatAttacks, 7);
            Pair = saved.Pair;
            Terms = saved.Terms;
            SpentSolos = SoloCycle(saved.SpentSolos);
            SpentPairs = PairCycle(saved.SpentPairs);
            Modifiers = ArenaSnapshot.Copy(saved.Modifiers, ArenaRules.BodyLimit);
            if (IsLegacy)
            {
                var original = new ArenaPlan(wave, objective, floorId, terrain, duration, random, Arrivals,
                    Bag, Signatures, RecentBosses, requiredBefore);
                if (!Matches(original))
                    throw new ArgumentException("Legacy Arena settings changed.");
            }
            else
            {
                ValidateSelection();
                ValidateResolved(elite);
            }
            return;
        }

        Runtime = selection.HasValue ? Current : Legacy;
        var balance = selection?.Balance;
        if (selection is Selection draw)
        {
            if (balance == null)
                throw new ArgumentException("Missing resolved Arena settings.");
            SpentSolos = SoloCycle(draw.SpentSolos);
            SpentPairs = PairCycle(draw.SpentPairs);
            ValidateSelection();
            Modifiers = ResolveModifiers(balance, draw.Assignments);
            ValidateModifiers(balance.Limits);
        }
        else
        {
            // Rules 1 proves only the last solo and, sometimes, an ordered pair.
            // A count of older pairs is not proof of their identities.
            if (LastSolo.Value != null)
                SpentSolos = Array.AsReadOnly(new[] { LastSolo });
            if (RecentFight.Count == 2)
                SpentPairs = Array.AsReadOnly(new[] { new PairKey(RecentFight[0], RecentFight[1]) });
        }

        // Reconstruct G2 factors without consulting current authoring.
        bool boss = BossCount > 0;
        if (Arrivals.Count > BossCount)
        {
            Regular = IsLegacy
                ? new RegularRules(ArenaRules.Hp(wave, false), ArenaRules.Damage(wave), 1, 0,
                    elite ? 1.2f : 1, elite ? 1.5f : 0, ArenaSpawns.WarningSeconds)
                : RegularRules.Resolve(balance, wave, boss, elite);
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
                // The G2 selector can still appoint a boss whose optional override row was removed.
                var growth = solo.Id == row.Id ? solo.Growth : balance?.Boss;
                appointments[i] = new Appointment(row.Ordinal, row.Id, growth?.At(wave) ?? default);
                if (solo.Id == row.Id)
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
    private static readonly ContentId Legacy = new(LegacyRuntime);
    private static readonly ContentId Current = new(CurrentRuntime);
    public ContentId Runtime { get; }
    public bool IsLegacy => Runtime == Legacy;
    // Project only active consumers. G3-09 froze movement too, but used native uncapped
    // haste. Keep Regular intact for subsequent writes and use the G2 zero cap at spawn.
    private bool UsesRegularGrowth => Runtime.Value is RegularGrowthRuntime or CurrentRuntime;
    public RegularRules? RegularGrowth => Runtime.Value switch
    {
        CurrentRuntime => Regular,
        RegularGrowthRuntime when Regular is { } rules => rules with { MoveFactor = 1, CombinedMoveCap = 0 },
        _ => null
    };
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

    private static IReadOnlyList<ContentId> SoloCycle(IReadOnlyList<ContentId> ids) =>
        Cycle(ids, 10, (a, b) => string.CompareOrdinal(a.Value, b.Value));

    private static IReadOnlyList<PairKey> PairCycle(IReadOnlyList<PairKey> pairs) =>
        Cycle(pairs, 12, (a, b) => a.First == b.First
            ? string.CompareOrdinal(a.Second.Value, b.Second.Value) : string.CompareOrdinal(a.First.Value, b.First.Value));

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

    // These are implementation limits, not the current draw configuration. A dormant
    // value still has to be safe and must survive the next change of runtime.
    private void ValidateResolved(bool elite)
    {
        if (Regular.HasValue != (Arrivals.Count > BossCount) || Appointments.Count != BossCount ||
            Pair.HasValue != (BossCount == 2) || !In(Terms.RestSeconds, .01f, 60) ||
            !In(Terms.HealFraction, 0, BossCount == 0 ? 0 : 1) ||
            (BossCount == 0 ? BossWarningSeconds != 0 : !In(BossWarningSeconds, 1.4f, 60)))
            throw new ArgumentException("Inconsistent Arena settings.");

        if (Regular is RegularRules r && (!In(r.HpFactor, 1, 11) || !In(r.DamageFactor, 1, 11) ||
            !In(r.MoveFactor, 1, 1.15f) || !In(r.CombinedMoveCap, r.MoveFactor, 1.3f) ||
            !In(r.WarningSeconds, 1, 60) || !In(r.EliteFactor, 1, 10) ||
            (elite ? !In(r.EliteCeiling, r.HpFactor * r.EliteFactor, 110) : r.EliteFactor != 1 || r.EliteCeiling != 0)))
            throw new ArgumentException("Unsafe Arena regular settings.");

        for (int i = 0; i < BossCount; i++)
        {
            var (ordinal, id, bonus) = Appointments[i];
            if (ordinal != i + 1 || id != Arrivals[i].Id || !In(bonus.Hp, 0, 10) ||
                !In(bonus.Damage, 0, 10) || !In(bonus.MoveOrCut, 0, .30f))
                throw new ArgumentException("Invalid Arena appointment.");
        }
        for (int i = 0; i < RepeatAttacks.Count; i++)
            if (!Appointments.Any(a => a.Id.Value == "boss.croaker") ||
                RepeatAttacks[i].Value is not ("attack.croaker.lash" or "attack.croaker.slam") ||
                i > 0 && string.CompareOrdinal(RepeatAttacks[i - 1].Value, RepeatAttacks[i].Value) >= 0)
                throw new ArgumentException("Invalid Arena repeat timer.");

        if (Pair is PairRules pair)
        {
            float available = pair.WarningSeconds - .30f;
            float radius = pair.RingRadiusMetres;
            if (!In(pair.HpFraction, .01f / 100, 1) || !In(pair.HandoffSeconds, 1.25f, 60) ||
                !In(pair.GatherSeconds, 1.25f, 60) || pair.TravelSeconds != ArenaBalance.HopTravelSeconds ||
                !In(radius, ArenaBalance.FissureRadiusMetres, 18) || !In(pair.WalkMetresPerSecond, .01f, 3.1f) ||
                available * pair.WalkMetresPerSecond <= ArenaBalance.FissureRadiusMetres + ArenaSpawns.PlayerRadius ||
                (available + radius / Ai.CroakerBehaviour.ShockwaveSpeed) * pair.WalkMetresPerSecond <= radius + ArenaSpawns.PlayerRadius)
                throw new ArgumentException("Unsafe Arena pair settings.");
        }

        ValidateModifiers();
    }

    // Safety constraints apply to historical recipes as well. Check the entire schedule
    // before visiting any ordinal, including reinforcements that have yet to warn.
    internal struct ModifierPressure
    {
        private bool _healer, _displacement, _sustain, _offense;
        private int _blasts, _haste;

        internal void Observe(ContentId enemy)
        {
            _healer |= enemy.Value is "enemy.shaman" or "enemy.jackal-priest";
            _displacement |= enemy.Value == "enemy.storm-caller";
        }

        // A draw can tighten the safety bounds. Saved assignments are checked with
        // the fixed bounds alone, even when today's author has closed a whole group.
        internal bool Allows(ContentId id, ArenaBalance.PressureGroup group, ArenaObjective objective,
            ArenaBalance.Pressure? limits = null, int copies = ArenaRules.BodyLimit) => group switch
            {
                ArenaBalance.PressureGroup.Sustain => !_sustain && limits?.SustainLimit != 0 &&
                    (!_healer || id.Value != "modifier.regeneration"),
                ArenaBalance.PressureGroup.Offense => !_offense && limits?.OffensiveLimit != 0 &&
                    _blasts == 0 && objective != ArenaObjective.Hazard,
                ArenaBalance.PressureGroup.Blast => !_offense && !_displacement &&
                    _blasts < Math.Min(ArenaRules.BlastLimit, copies) && objective != ArenaObjective.Hazard,
                ArenaBalance.PressureGroup.Haste => _haste < copies,
                _ => false
            };

        internal void Take(ArenaBalance.PressureGroup group)
        {
            _sustain |= group == ArenaBalance.PressureGroup.Sustain;
            _offense |= group == ArenaBalance.PressureGroup.Offense;
            if (group == ArenaBalance.PressureGroup.Haste)
                _haste++;
            if (group == ArenaBalance.PressureGroup.Blast)
                _blasts++;
        }
    }

    private void ValidateModifiers(ArenaBalance.Pressure? limits = null)
    {
        if (Modifiers.Count == 0)
            return;
        var pressure = new ModifierPressure();
        foreach (var row in Arrivals)
            pressure.Observe(row.Id);
        int last = 0;
        foreach (var m in Modifiers)
        {
            var group = ArenaBalance.GroupOf(m.Id);
            if (BossCount != 0 || m.Ordinal <= last || m.Ordinal > Arrivals.Count ||
                Arrivals[m.Ordinal - 1] is not { Role: ArenaRole.Required, Elite: false } ||
                !Supported(m, Arrivals[m.Ordinal - 1].Id.Value) || !pressure.Allows(m.Id, group, Objective, limits))
                throw new ArgumentException("Invalid saved Arena modifier.");
            pressure.Take(group);
            last = m.Ordinal;
        }
    }

    private static bool In(float value, float min, float max) => value >= min && value <= max;

    private bool Supported(Modifier m, string enemy)
    {
        const float minimum = .01f / 100;
        bool melee = enemy is "enemy.frog" or "enemy.scorpion";
        bool heavy = enemy == "enemy.bullfrog";
        bool ranged = enemy == "enemy.pitcher";
        return Wave >= 11 && (m.Id.Value, m.Effect) switch
        {
            ("modifier.armored", Armored a) => (melee || heavy) && In(a.Reduction, 0, .99f) && In(a.BreakHp, minimum, .99f),
            ("modifier.haste", Haste h) => (melee || ranged || enemy == "enemy.jackal") && In(h.Move, 0, .3f),
            ("modifier.shielded", Shielded s) => (melee || ranged) && In(s.Hp, minimum, 1),
            ("modifier.regeneration", Regeneration r) => Wave >= 16 && (heavy || enemy == "enemy.scorpion") &&
                In(r.DelaySeconds, .01f, 60) && In(r.HpPerSecond, minimum, 1) && In(r.LifetimeHp, minimum, 1),
            ("modifier.berserker", Berserker b) => Wave >= 16 && (melee || heavy) &&
                In(b.TriggerHp, minimum, .99f) && In(b.Damage, 0, .3f) && In(b.Move, 0, .3f) &&
                In(b.ProtectionSeconds, .01f, 60) && In(b.LethalFloorHp, .01f, 1),
            ("modifier.commander", Commander c) => Wave >= 21 && (heavy || enemy == "enemy.frog") &&
                In(c.RadiusMetres, .01f, 18) && In(c.Damage, 0, .25f) && In(c.Move, 0, .3f),
            ("modifier.enraged", Enraged e) => Wave >= 21 && melee && In(e.RadiusMetres, .01f, 18) &&
                e.StackLimit is >= 1 and <= 5 && In(e.StackSeconds, .01f, 60) &&
                In(e.DamagePerStack, 0, 50f / e.StackLimit / 100) && In(e.MovePerStack, 0, 25f / e.StackLimit / 100),
            ("modifier.explosive", Explosive x) => Wave >= 16 && melee && x.ValidGeometry && In(x.BaseDamage, minimum, 1.5f),
            _ => false
        };
    }

    private IReadOnlyList<Modifier> ResolveModifiers(ArenaBalance balance, IReadOnlyList<Assignment> rows)
    {
        int count = rows?.Count ?? -1;
        if (count < 0 || count > balance.Limits.SimultaneousLimit ||
            count > balance.RollAt(Wave).Limit || BossCount != 0 && count != 0)
            throw new ArgumentException("Invalid Arena modifier count.");
        if (count == 0)
            return Array.Empty<Modifier>();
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
            result[i] = new Modifier(ordinal, id, rows[i].Effect ?? ResolveEffect(id, balance.Effects));
        }
        return Array.AsReadOnly(result);
    }

    internal static IEffect ResolveEffect(ContentId id, ArenaBalance.EffectValues e) => id.Value switch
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
        if (IsLegacy)
            return previous.IsLegacy;
        if ((previous.UsesRegularGrowth && !UsesRegularGrowth) || (previous.Runtime == Current && Runtime != Current))
            return false;
        if (FloorId != previous.FloorId)
            return false;
        // The original fixed W5 and W6 prefix has no history array. Its only appointment was Croaker.
        if (previous.IsLegacy && previous.Wave is 5 or 6 && previous.RecentBosses.Count == 0)
            return RecentBosses.Count == 1 && LastSolo.Value == "boss.croaker" && SpentSolos.Count == 1;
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

    internal bool SameRecipe(ArenaPlan other) => RequiredBefore == other.RequiredBefore && Wave == other.Wave && Objective == other.Objective &&
        FloorId == other.FloorId && Terrain == other.Terrain && Duration == other.Duration &&
        Random.Equals(other.Random) && Arrivals.SequenceEqual(other.Arrivals) && Bag.SequenceEqual(other.Bag) &&
        Signatures.SequenceEqual(other.Signatures) && RecentBosses.SequenceEqual(other.RecentBosses) &&
        Cap == other.Cap && Budget == other.Budget && ReservedThreat == other.ReservedThreat &&
        LayoutId == other.LayoutId;

    internal bool Matches(ArenaPlan other) => SameRecipe(other) &&
        Runtime == other.Runtime && Regular == other.Regular &&
        BossWarningSeconds == other.BossWarningSeconds && Pair == other.Pair && Terms == other.Terms &&
        Appointments.SequenceEqual(other.Appointments) && RepeatAttacks.SequenceEqual(other.RepeatAttacks) &&
        SpentSolos.SequenceEqual(other.SpentSolos) && SpentPairs.SequenceEqual(other.SpentPairs) &&
        Modifiers.SequenceEqual(other.Modifiers);

    internal void ValidateContent(ContentCatalog catalog, ModeSpec mode)
    {
        if (FloorId != mode.Arenas[0].ArenaId || RecentBosses.Any(id => !catalog.TryGetBoss(id, out _)) ||
            SpentSolos.Any(id => !catalog.TryGetBoss(id, out _)) ||
            SpentPairs.Any(key => !catalog.TryGetBoss(key.First, out _) || !catalog.TryGetBoss(key.Second, out _)))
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
