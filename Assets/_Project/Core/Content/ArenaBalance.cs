using System;
using System.Collections.Generic;

namespace Soulvail.Core.Content;

/// <summary>
/// Arena tuning snapshot. Construction is the conversion boundary. Inputs use percentage points
/// for bonuses, HP shares, reductions and chances. Outputs use fractions and SI units. No draws, live
/// stats or encounter state here. The legacy ArenaRules curve remains independent.
/// </summary>
public sealed class ArenaBalance
{
    public const int BossEveryNWaves = 5;
    public const int BodyLimit = ArenaRules.BodyLimit;
    public const int ProjectileLimit = 32;
    public const int EliteLimit = ArenaRules.EliteLimit;
    public const int DirectLimitPerBody = 1;
    public const float HopTravelSeconds = Ai.CroakerBehaviour.SlamTelegraphSeconds; // Clip impact, frame 27 at 30 fps.
    public const float FissureRadiusMetres = Ai.CroakerBehaviour.FissureRadius;

    // Input records are editable copies. Initial() returns fresh arrays, none retained by the snapshot.
    public record struct Settings(Table Regular, Table Boss, float EliteFactor, float EliteCeiling,
        float CombinedMovePercent, Band[] Bands, Pressure Limits, Modifier[] Modifiers, EffectSettings Effects,
        Solo[] Solos, Pair[] Pairs, float PairChancePercent, float PairedHpPercent,
        Timing Timing, float BossHealPercent);

    public record struct Row(int Start, float Hp, float Damage, float MoveOrCut);
    public record struct Percent(float Hp, float Damage, float MoveOrCut);
    public record struct Table(Row[] Rows, int Interval, Percent Increment, Percent Ceiling);

    // A replacement list owns its W5 anchor. Null fields inherit independently from the common table.
    public record struct BossOverride(Row[] Rows = null, float? HpCeiling = null,
        float? DamageCeiling = null, float? CutCeiling = null, int? Interval = null, Percent? Increment = null);

    public record struct Gate(bool Enabled, int FirstWave, int Weight = 1);
    public record struct Solo(ContentId Id, Gate Gate, ContentId[] RepeatAttacks, BossOverride Override = default);
    public record struct Pair(ContentId First, ContentId Second, Gate Gate);
    public record struct Band(int Start, float ChancePercent, int Limit);
    public record struct Eligibility(ContentId Enemy, int WeightPercent = 100);
    public record struct Modifier(ContentId Id, Gate Gate, int Limit, Eligibility[] Eligible);

    // Whole-plan quotas also bound simultaneous effects. The direct pool is restricted to unmarked
    // non-Elite Required arrivals on regular waves. Commander recipients are outside this pool.
    public record struct Pressure(int SimultaneousLimit, int SustainLimit, int OffensiveLimit,
        bool ExcludeRegenerationWithHealer, bool ExcludeOffenseOnHazard, bool ExcludeBlastOnHazard,
        bool SeparateBlastFromOffense, bool ExcludeBlastWithDisplacement, bool ExcludeMarked = true);

    public record struct Timing(float RegularWarningSeconds, float BossWarningSeconds,
        float RegularRestSeconds, float BossRestSeconds, float GatherSeconds, float RingRadiusMetres,
        float HandoffSeconds, float ReactionSeconds, float WalkMetresPerSecond)
    {
        public float PairedWarningSeconds => GatherSeconds + HopTravelSeconds;
    }

    public record struct EffectSettings(
        float ArmorReduction, float ArmorBreakHp, float HasteMove, float ShieldHp,
        float RegenDelaySeconds, float RegenHpPerSecond, float RegenLifetimeHp,
        float BerserkerTriggerHp, float BerserkerDamage, float BerserkerMove, float ProtectionSeconds,
        float LethalFloorHp, float CommanderRadiusMetres, float CommanderDamage, float CommanderMove,
        float EnragedRadiusMetres, float DamagePerStack, float MovePerStack, int StackLimit, float StackSeconds,
        float BlastWarningSeconds, float BlastRadiusMetres, float BlastBaseDamage,
        float BlastReactionSeconds, float BlastWalkMetresPerSecond);

    public static Settings Initial() => new(
        // Approved rows. Tail rates, HP/damage caps and Elite ceiling are engineering trials.
        new Table(new[]
        {
            new Row(1, 0, 0, 0), new Row(6, 15, 5, 0), new Row(11, 30, 10, 3),
            new Row(16, 45, 15, 5), new Row(21, 60, 20, 8), new Row(26, 75, 25, 10)
        }, 5, new(5, 1, 1), new(100, 30, 15)),
        new Table(new[]
        {
            new Row(5, 0, 0, 0), new Row(10, 25, 5, 5), new Row(15, 50, 10, 10),
            new Row(20, 75, 15, 15), new Row(25, 100, 20, 20), new Row(30, 125, 25, 25)
        }, 5, new(10, 1, 1), new(175, 30, 30)),
        1.20f, 2.40f, 30,
        new[] { new Band(1, 0, 0), new Band(11, 10, 1), new Band(16, 15, 2),
            new Band(21, 20, 2), new Band(26, 25, 3) },
        new Pressure(3, 1, 1, true, true, true, true, true), TrialModifiers(),
        new EffectSettings(ArmorReduction: 25, ArmorBreakHp: 50, HasteMove: 15, ShieldHp: 40,
            RegenDelaySeconds: 2, RegenHpPerSecond: 5, RegenLifetimeHp: 40, BerserkerTriggerHp: 30,
            BerserkerDamage: 30, BerserkerMove: 20, ProtectionSeconds: 3, LethalFloorHp: 1,
            CommanderRadiusMetres: 6, CommanderDamage: 25, CommanderMove: 15, EnragedRadiusMetres: 8,
            DamagePerStack: 10, MovePerStack: 5, StackLimit: 5, StackSeconds: 8,
            BlastWarningSeconds: 1.5f, BlastRadiusMetres: 2.5f, BlastBaseDamage: 150,
            BlastReactionSeconds: .4f, BlastWalkMetresPerSecond: 3),
        InitialSolos(), InitialPairs(), 40, 70,
        new Timing(Director.ArenaSpawns.WarningSeconds, Director.ArenaBossRules.WarningSeconds,
            ArenaRules.OrdinaryRestSeconds, Director.ArenaBossRules.RestSeconds, 1.25f,
            Ai.CroakerBehaviour.ShockwaveMaxRadius, 1.25f, .30f, 3.1f), 15);

    private static Modifier[] TrialModifiers()
    {
        Modifier Entry(string name, int wave, int weight, int limit, params string[] enemies) =>
            new(new ContentId("modifier." + name), new(name is "armored" or "haste" or "shielded" or "regeneration" or
                "berserker" or "commander" or "enraged" or "explosive", wave, weight), limit,
                Array.ConvertAll(enemies, enemy => new Eligibility(new ContentId("enemy." + enemy),
                    name == "regeneration" && enemy == "scorpion" ? 50 : 100)));

        return new[]
        {
            Entry("armored", 11, 3, 1, "frog", "scorpion", "bullfrog"),
            Entry("haste", 11, 3, 1, "frog", "scorpion", "pitcher", "jackal"),
            Entry("shielded", 11, 2, 1, "frog", "scorpion", "pitcher"),
            Entry("regeneration", 16, 2, 1, "bullfrog", "scorpion"),
            Entry("berserker", 16, 2, 1, "frog", "scorpion", "bullfrog"),
            Entry("commander", 21, 1, 1, "frog", "bullfrog"),
            Entry("enraged", 21, 1, 1, "frog", "scorpion"),
            Entry("explosive", 16, 2, ArenaRules.BlastLimit, "frog", "scorpion")
        };
    }

    private static Solo[] InitialSolos()
    {
        Solo Entry(string name, int wave, bool enabled, params string[] attacks) =>
            new(new ContentId("boss." + name), new(enabled, wave),
                Array.ConvertAll(attacks, attack => new ContentId($"attack.{name}.{attack}")));

        // Only repeat timers can be named. No recovery, tell, combo, phase or summon clocks.
        return new[]
        {
            Entry("croaker", 5, true, "slam", "lash"), Entry("duneclaw", 5, true),
            Entry("mother_pitcher", 5, false, "idle"), Entry("shardback", 5, false),
            Entry("mossguard_warlord", 10, false, "charge", "lob"), Entry("hierophant", 10, false),
            Entry("thornheart", 15, false, "idle"), Entry("sundial_colossus", 15, false, "ray"),
            Entry("gravemaw", 20, false), Entry("carrion_matriarch", 20, false)
        };
    }

    private static Pair[] InitialPairs()
    {
        Pair Entry(string a, string b, bool enabled = false) =>
            new(new ContentId("boss." + a), new ContentId("boss." + b), new(enabled, 20));

        return new[]
        {
            Entry("croaker", "duneclaw", true), Entry("croaker", "shardback"),
            Entry("croaker", "mossguard_warlord"), Entry("duneclaw", "sundial_colossus"),
            Entry("shardback", "hierophant"), Entry("croaker", "mother_pitcher"),
            Entry("duneclaw", "mossguard_warlord"), Entry("duneclaw", "hierophant"),
            Entry("shardback", "carrion_matriarch"), Entry("sundial_colossus", "carrion_matriarch"),
            Entry("croaker", "thornheart"), Entry("sundial_colossus", "gravemaw")
        };
    }

    public record struct Bonuses(float Hp, float Damage, float MoveOrCut);
    public record struct Roll(int Start, float Chance, int Limit);
    public record struct Target(ContentId Enemy, int Weight);
    public enum PressureGroup { Sustain, Offense, Haste, Blast }
    public record struct ModifierRule(ContentId Id, Gate Gate, int Limit, PressureGroup Group,
        IReadOnlyList<Target> Targets)
    {
        internal int WeightFor(ContentId enemy)
        {
            for (int i = 0; i < Targets.Count; i++)
                if (Targets[i].Enemy == enemy)
                    return Targets[i].Weight;
            return 0;
        }
    }
    public record struct SoloRule(ContentId Id, Gate Gate, IReadOnlyList<ContentId> RepeatAttacks, Curve Growth);

    public Curve Regular { get; }
    public Curve Boss { get; }
    public float EliteFactor { get; }
    public float EliteCeiling { get; }
    public float CombinedMoveFactor { get; }
    public IReadOnlyList<Roll> Bands { get; }
    public Pressure Limits { get; }
    public IReadOnlyList<ModifierRule> Modifiers { get; }
    public EffectValues Effects { get; }
    public IReadOnlyList<SoloRule> Solos { get; }
    public IReadOnlyList<Pair> Pairs { get; }
    public float PairChance { get; }
    public float PairedHpFraction { get; }
    public Timing Clocks { get; }
    public float BossHealFraction { get; }

    public Roll RollAt(int wave)
    {
        for (int i = Bands.Count - 1; i >= 0; i--)
            if (wave >= Bands[i].Start)
                return Bands[i];
        throw new ArgumentOutOfRangeException(nameof(wave));
    }

    public ArenaBalance(Settings input, bool hasSlabs)
    {
        Regular = new Curve(input.Regular, false, "Regular");
        Boss = new Curve(input.Boss, true, "Boss");
        EliteFactor = Range(input.EliteFactor, 1, 10, "EliteFactor");
        EliteCeiling = Range(input.EliteCeiling, (1 + Regular.Ceiling.Hp) * EliteFactor, 110, "EliteCeiling");
        CombinedMoveFactor = 1 + Fraction(input.CombinedMovePercent, 30, "CombinedMovePercent");
        Require(CombinedMoveFactor >= 1 + Regular.Ceiling.MoveOrCut, "CombinedMovePercent", "below wave cap");

        Limits = ValidatePressure(input.Limits);
        Bands = BuildBands(input.Bands, Limits.SimultaneousLimit);
        Modifiers = BuildModifiers(input.Modifiers, Limits.SimultaneousLimit);
        Effects = new EffectValues(input.Effects);
        Solos = BuildSolos(input.Solos, input.Boss, hasSlabs);
        Pairs = BuildPairs(input.Pairs);
        PairChance = Fraction(input.PairChancePercent, 100, "PairChancePercent");
        PairedHpFraction = PositivePercent(input.PairedHpPercent, 100, "PairedHpPercent");
        Clocks = ValidateTiming(input.Timing);
        BossHealFraction = Fraction(input.BossHealPercent, 100, "BossHealPercent");
    }

    // Only the final explicit row grows. A flat interval before a later row never accumulates steps.
    public readonly struct Curve
    {
        private readonly (int Start, Bonuses Value)[] _rows;
        public int Interval { get; }
        public Bonuses Increment { get; }
        public Bonuses Ceiling { get; }
        public int Anchor => _rows[_rows.Length - 1].Start;

        internal Curve(Table table, bool boss, string field)
        {
            Require(table.Interval > 0, field + ".Interval", "expected positive wave count");
            Interval = table.Interval;
            string third = boss ? ".CooldownCut" : ".Movement";
            Ceiling = Convert(table.Ceiling, field + ".Ceiling", third, boss ? 30 : 15);
            Increment = Convert(table.Increment, field + ".Increment", third, 1000);
            var rows = Copy(table.Rows, field + ".Rows");
            Array.Sort(rows, (a, b) => a.Start.CompareTo(b.Start));
            int first = boss ? BossEveryNWaves : 1;
            Require(rows.Length > 0 && rows[0].Start == first, field + ".Rows.Start", $"requires W{first} anchor");
            _rows = new (int, Bonuses)[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                string path = $"{field}.Rows[W{row.Start}]";
                Require(i == 0 || row.Start != rows[i - 1].Start, path + ".Start", "duplicate wave");
                Require(!boss || row.Start % BossEveryNWaves == 0, path + ".Start", "expected a boss wave");
                var value = Convert(new Percent(row.Hp, row.Damage, row.MoveOrCut), path, third, boss ? 30 : 15);
                Require(value.Hp <= Ceiling.Hp, path + ".Hp", "above HP ceiling");
                Require(value.Damage <= Ceiling.Damage, path + ".Damage", "above damage ceiling");
                Require(value.MoveOrCut <= Ceiling.MoveOrCut, path + third, "above ceiling");
                _rows[i] = (row.Start, value);
            }
        }

        private static Bonuses Convert(Percent values, string path, string third, float limit) => new(
            Fraction(values.Hp, 1000, path + ".Hp"), Fraction(values.Damage, 1000, path + ".Damage"),
            Fraction(values.MoveOrCut, limit, path + third));

        public Bonuses At(int wave)
        {
            if (wave < _rows[0].Start)
                throw new ArgumentOutOfRangeException(nameof(wave));
            int low = 0, high = _rows.Length - 1;
            while (low < high)
            {
                int mid = low + (high - low + 1) / 2;
                if (_rows[mid].Start <= wave)
                    low = mid;
                else
                    high = mid - 1;
            }

            var value = _rows[low].Value;
            if (low != _rows.Length - 1)
                return value;
            long steps = ((long)wave - Anchor) / Interval;
            float Grow(float start, float step, float cap) => (float)Math.Min(cap, start + steps * (double)step);
            return new Bonuses(Grow(value.Hp, Increment.Hp, Ceiling.Hp),
                Grow(value.Damage, Increment.Damage, Ceiling.Damage),
                Grow(value.MoveOrCut, Increment.MoveOrCut, Ceiling.MoveOrCut));
        }
    }

    private IReadOnlyList<SoloRule> BuildSolos(Solo[] source, Table common, bool hasSlabs)
    {
        var pool = InitialSolos();
        var rows = Copy(source, "Solos");
        var seen = new HashSet<ContentId>();
        var result = new SoloRule[rows.Length];
        bool opening = false;
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            string path = $"Solos[{row.Id}]";
            var allowed = Array.Find(pool, entry => entry.Id == row.Id);
            Require(allowed.Id.Value != null && seen.Add(row.Id), path + ".Id", "unknown or duplicate solo");
            CheckGate(row.Gate, allowed.Gate.FirstWave, true, path);

            // Admission is code-owned and independent of the settings and default switches.
            bool implemented = row.Id.Value is "boss.croaker" or "boss.duneclaw";
            Require(!row.Gate.Enabled || implemented, path + ".Enabled", "unsupported solo");
            var gate = row.Gate;
            if (row.Id.Value == "boss.duneclaw" && !hasSlabs)
                gate.Enabled = false;
            opening |= gate.Enabled && gate.FirstWave == BossEveryNWaves;

            var attacks = Copy(row.RepeatAttacks, path + ".RepeatAttacks");
            Array.Sort(attacks, CompareIds);
            for (int j = 0; j < attacks.Length; j++)
            {
                Require(Array.IndexOf(allowed.RepeatAttacks, attacks[j]) >= 0 && (j == 0 || attacks[j] != attacks[j - 1]),
                    path + ".RepeatAttacks", $"unknown or duplicate timer '{attacks[j]}'");
            }

            var edit = row.Override;
            var curve = Boss;
            if (edit != default)
            {
                var caps = new Percent(edit.HpCeiling ?? common.Ceiling.Hp, edit.DamageCeiling ?? common.Ceiling.Damage,
                    edit.CutCeiling ?? common.Ceiling.MoveOrCut);
                curve = new Curve(new Table(edit.Rows ?? common.Rows, edit.Interval ?? common.Interval,
                    edit.Increment ?? common.Increment, caps), true, path + ".Override");
            }
            result[i] = new SoloRule(row.Id, gate, Array.AsReadOnly(attacks), curve);
        }
        Require(opening, "Solos.Enabled", "requires a supported enabled W5 solo");
        Array.Sort(result, (a, b) => CompareGates(a.Gate, b.Gate, a.Id, b.Id));
        return Array.AsReadOnly(result);
    }

    private IReadOnlyList<Pair> BuildPairs(Pair[] source)
    {
        var pool = InitialPairs();
        var pairs = Copy(source, "Pairs");
        var seen = new HashSet<(ContentId, ContentId)>();
        for (int i = 0; i < pairs.Length; i++)
        {
            var (a, b, gate) = pairs[i];
            if (CompareIds(a, b) > 0)
                (a, b) = (b, a);
            string path = $"Pairs[{a},{b}]";
            Require(a != b && seen.Add((a, b)), path + ".Ids", "identical members or duplicate unordered pair");
            Require(Array.Exists(pool, p => p.First == a && p.Second == b || p.First == b && p.Second == a),
                path + ".Ids", "unreviewed pair");
            CheckGate(gate, 20, true, path);
            bool implemented = a.Value == "boss.croaker" && b.Value == "boss.duneclaw";
            Require(!gate.Enabled || implemented, path + ".Enabled", "unsupported pair");
            var first = Member(a, path);
            var second = Member(b, path);
            gate.Enabled &= first.Enabled && second.Enabled;
            gate.FirstWave = Math.Max(gate.FirstWave, Math.Max(first.FirstWave, second.FirstWave));
            pairs[i] = new Pair(a, b, gate);
        }
        Array.Sort(pairs, (a, b) =>
        {
            int order = CompareGates(a.Gate, b.Gate, a.First, b.First);
            return order != 0 ? order : CompareIds(a.Second, b.Second);
        });
        return Array.AsReadOnly(pairs);
    }

    private Gate Member(ContentId id, string path)
    {
        foreach (var solo in Solos)
            if (solo.Id == id)
                return solo.Gate;
        throw new ArgumentException($"Missing solo '{id}'.", path + ".Ids");
    }

    private static int CompareIds(ContentId a, ContentId b) => string.CompareOrdinal(a.Value, b.Value);

    private static int CompareGates(Gate a, Gate b, ContentId first, ContentId second) =>
        a.FirstWave != b.FirstWave ? a.FirstWave.CompareTo(b.FirstWave) : CompareIds(first, second);

    private static void CheckGate(Gate gate, int minimum, bool boss, string path)
    {
        Require(gate.FirstWave >= minimum && (!boss || gate.FirstWave % BossEveryNWaves == 0),
            path + ".FirstWave", $"expected {(boss ? "boss " : "")}wave at or after W{minimum}");
        Require(gate.Weight >= (gate.Enabled ? 1 : 0) && gate.Weight <= 100,
            path + ".Weight", "expected 1–100 when enabled or 0–100 when disabled");
    }

    private static Pressure ValidatePressure(Pressure limits)
    {
        Require(limits.SimultaneousLimit is >= 1 and <= BodyLimit, "Limits.SimultaneousLimit", "outside body budget");
        Require(limits.SustainLimit >= 0 && limits.SustainLimit <= limits.SimultaneousLimit,
            "Limits.SustainLimit", "outside simultaneous limit");
        Require(limits.OffensiveLimit >= 0 && limits.OffensiveLimit <= limits.SimultaneousLimit,
            "Limits.OffensiveLimit", "outside simultaneous limit");
        return limits;
    }

    private static IReadOnlyList<Roll> BuildBands(Band[] source, int limit)
    {
        var bands = Copy(source, "Bands");
        Array.Sort(bands, (a, b) => a.Start.CompareTo(b.Start));
        Require(bands.Length > 0 && bands[0].Start == 1, "Bands.Start", "requires W1 anchor");
        var rolls = new Roll[bands.Length];
        for (int i = 0; i < bands.Length; i++)
        {
            var band = bands[i];
            string path = $"Bands[W{band.Start}]";
            Require(i == 0 || band.Start != bands[i - 1].Start, path + ".Start", "duplicate wave");
            float chance = Fraction(band.ChancePercent, 100, path + ".ChancePercent");
            Require(band.Start >= 11 || chance == 0, path + ".ChancePercent", "no rolls before W11");
            Require(band.Limit >= 0 && band.Limit <= limit && (chance > 0) == (band.Limit > 0),
                path + ".Limit", "must fit simultaneous limit and be zero exactly for zero chance");
            rolls[i] = new Roll(band.Start, chance, band.Limit);
        }
        return Array.AsReadOnly(rolls);
    }

    private static IReadOnlyList<ModifierRule> BuildModifiers(Modifier[] source, int limit)
    {
        var pool = TrialModifiers();
        var rows = Copy(source, "Modifiers");
        var seen = new HashSet<ContentId>();
        var result = new ModifierRule[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            string path = $"Modifiers[{row.Id}]";
            var allowed = Array.Find(pool, entry => entry.Id == row.Id);
            Require(allowed.Id.Value != null && seen.Add(row.Id), path + ".Id", "unknown or duplicate modifier");
            CheckGate(row.Gate, allowed.Gate.FirstWave, false, path);
            Require(row.Limit >= 1 && row.Limit <= limit, path + ".Limit", "outside simultaneous limit");
            Require(row.Eligible is { Length: > 0 }, path + ".Eligible", "requires a direct candidate");
            var targets = new Target[row.Eligible.Length];
            var enemies = new HashSet<ContentId>();
            for (int j = 0; j < targets.Length; j++)
            {
                var (enemy, weight) = row.Eligible[j];
                Require(enemies.Add(enemy) && Array.Exists(allowed.Eligible, target => target.Enemy == enemy),
                    path + ".Eligible", $"unsupported or duplicate enemy '{enemy}'");
                Require(weight is >= 1 and <= 100, path + ".Eligible.WeightPercent", "expected 1–100");
                // All choices use the same integer denominator. Even odd half-weights stay exact.
                // At most eight unique modifiers × 100 × 100 units per enemy.
                targets[j] = new Target(enemy, row.Gate.Weight * weight);
            }
            Array.Sort(targets, (a, b) => CompareIds(a.Enemy, b.Enemy));
            Require(!row.Gate.Enabled || allowed.Gate.Enabled, path + ".Enabled", "modifier has no verified implementation");
            result[i] = new ModifierRule(row.Id, row.Gate, row.Limit, GroupOf(row.Id), Array.AsReadOnly(targets));
        }
        Array.Sort(result, (a, b) => CompareGates(a.Gate, b.Gate, a.Id, b.Id));
        return Array.AsReadOnly(result);
    }

    internal static PressureGroup GroupOf(ContentId id) => id.Value switch
    {
        "modifier.armored" or "modifier.shielded" or "modifier.regeneration" => PressureGroup.Sustain,
        "modifier.haste" => PressureGroup.Haste,
        "modifier.explosive" => PressureGroup.Blast,
        _ => PressureGroup.Offense
    };

    private static Timing ValidateTiming(Timing t)
    {
        Range(t.RegularWarningSeconds, 1, 60, "Timing.RegularWarningSeconds");
        Range(t.BossWarningSeconds, 1.4f, 60, "Timing.BossWarningSeconds");
        Range(t.RegularRestSeconds, .01f, 60, "Timing.RegularRestSeconds");
        Range(t.BossRestSeconds, .01f, 60, "Timing.BossRestSeconds");
        Range(t.GatherSeconds, 1.25f, 60, "Timing.GatherSeconds");
        Range(t.HandoffSeconds, 1.25f, 60, "Timing.HandoffSeconds");
        Range(t.RingRadiusMetres, FissureRadiusMetres, 18, "Timing.RingRadiusMetres");
        Range(t.ReactionSeconds, .30f, 60, "Timing.ReactionSeconds");
        Range(t.WalkMetresPerSecond, .01f, 3.1f, "Timing.WalkMetresPerSecond");
        // Necessary open-floor bounds only. Actual encounter geometry still needs a route check.
        float available = t.PairedWarningSeconds - t.ReactionSeconds;
        Require(t.PairedWarningSeconds >= 2.15f &&
            available * t.WalkMetresPerSecond > FissureRadiusMetres + Director.ArenaSpawns.PlayerRadius,
            "Timing.PairedWarningSeconds", "gather and probe must allow escape from the landing fissure");
        float expansion = t.RingRadiusMetres / Ai.CroakerBehaviour.ShockwaveSpeed;
        Require((available + expansion) * t.WalkMetresPerSecond > t.RingRadiusMetres + Director.ArenaSpawns.PlayerRadius,
            "Timing.RingRadiusMetres", "probe cannot clear the expanding ring");
        return t;
    }

    /// <summary>Normalized once. These values cannot be fed back as authored percentages.</summary>
    public readonly struct EffectValues
    {
        public float ArmorReduction { get; }
        public float ArmorBreakHp { get; }
        public float HasteMove { get; }
        public float ShieldHp { get; }
        public float RegenDelaySeconds { get; }
        public float RegenHpPerSecond { get; }
        public float RegenLifetimeHp { get; }
        public float BerserkerTriggerHp { get; }
        public float BerserkerDamage { get; }
        public float BerserkerMove { get; }
        public float ProtectionSeconds { get; }
        public float LethalFloorHp { get; }
        public float CommanderRadiusMetres { get; }
        public float CommanderDamage { get; }
        public float CommanderMove { get; }
        public float EnragedRadiusMetres { get; }
        public float DamagePerStack { get; }
        public float MovePerStack { get; }
        public int StackLimit { get; }
        public float StackSeconds { get; }
        public float BlastWarningSeconds { get; }
        public float BlastRadiusMetres { get; }
        public float BlastBaseDamage { get; }
        public float BlastReactionSeconds { get; }
        public float BlastWalkMetresPerSecond { get; }

        internal EffectValues(EffectSettings e)
        {
            ArmorReduction = Fraction(e.ArmorReduction, 99, "Effects.ArmorReduction");
            ArmorBreakHp = PositivePercent(e.ArmorBreakHp, 99, "Effects.ArmorBreakHp");
            HasteMove = Fraction(e.HasteMove, 30, "Effects.HasteMove");
            ShieldHp = PositivePercent(e.ShieldHp, 100, "Effects.ShieldHp");

            RegenDelaySeconds = Range(e.RegenDelaySeconds, .01f, 60, "Effects.RegenDelaySeconds");
            RegenHpPerSecond = PositivePercent(e.RegenHpPerSecond, 100, "Effects.RegenHpPerSecond");
            RegenLifetimeHp = PositivePercent(e.RegenLifetimeHp, 100, "Effects.RegenLifetimeHp");

            BerserkerTriggerHp = PositivePercent(e.BerserkerTriggerHp, 99, "Effects.BerserkerTriggerHp");
            Require(BerserkerTriggerHp < ArmorBreakHp, "Effects.BerserkerTriggerHp", "must be below armor break");
            BerserkerDamage = Fraction(e.BerserkerDamage, 30, "Effects.BerserkerDamage");
            BerserkerMove = Fraction(e.BerserkerMove, 30, "Effects.BerserkerMove");
            ProtectionSeconds = Range(e.ProtectionSeconds, .01f, 60, "Effects.ProtectionSeconds");
            LethalFloorHp = Range(e.LethalFloorHp, .01f, 1, "Effects.LethalFloorHp");

            CommanderRadiusMetres = Range(e.CommanderRadiusMetres, .01f, 18, "Effects.CommanderRadiusMetres");
            CommanderDamage = Fraction(e.CommanderDamage, 25, "Effects.CommanderDamage");
            CommanderMove = Fraction(e.CommanderMove, 30, "Effects.CommanderMove");

            EnragedRadiusMetres = Range(e.EnragedRadiusMetres, .01f, 18, "Effects.EnragedRadiusMetres");
            StackLimit = e.StackLimit;
            Require(e.StackLimit is >= 1 and <= 5, "Effects.StackLimit", "expected 1–5 stacks");
            StackSeconds = Range(e.StackSeconds, .01f, 60, "Effects.StackSeconds");
            DamagePerStack = Fraction(e.DamagePerStack, 50f / e.StackLimit, "Effects.DamagePerStack");
            MovePerStack = Fraction(e.MovePerStack, 25f / e.StackLimit, "Effects.MovePerStack");

            BlastWarningSeconds = Range(e.BlastWarningSeconds, 1.5f, 60, "Effects.BlastWarningSeconds");
            BlastRadiusMetres = Range(e.BlastRadiusMetres, .01f, 18, "Effects.BlastRadiusMetres");
            BlastBaseDamage = PositivePercent(e.BlastBaseDamage, 150, "Effects.BlastBaseDamage");
            BlastReactionSeconds = Range(e.BlastReactionSeconds, .4f, 60, "Effects.BlastReactionSeconds");
            BlastWalkMetresPerSecond = Range(e.BlastWalkMetresPerSecond, .01f, 3, "Effects.BlastWalkMetresPerSecond");
            Require((e.BlastWarningSeconds - e.BlastReactionSeconds) * e.BlastWalkMetresPerSecond >
                e.BlastRadiusMetres + Director.ArenaSpawns.PlayerRadius, "Effects.BlastWarningSeconds",
                "warning and probes cannot clear the blast radius");
        }
    }

    private static T[] Copy<T>(T[] source, string field) =>
        source == null ? throw new ArgumentNullException(field) : (T[])source.Clone();

    private static float PositivePercent(float value, float max, string field) =>
        Range(value, .01f, max, field) / 100f;

    private static float Fraction(float value, float max, string field) => Range(value, 0, max, field) / 100f;

    private static float Range(float value, float min, float max, string field)
    {
        if (!float.IsFinite(value) || value < min || value > max)
            throw new ArgumentOutOfRangeException(field, value, $"Expected a finite value in [{min}, {max}].");
        return value;
    }

    private static void Require(bool valid, string field, string reason)
    {
        if (!valid)
            throw new ArgumentException(reason, field);
    }
}
