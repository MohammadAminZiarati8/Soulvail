using System;
using Soulvail.Core.Content;
using UnityEngine;
using B = Soulvail.Core.Content.ArenaBalance;

namespace Soulvail.Game.Authoring
{
    public sealed partial class ModeDefinition
    {
        private ArenaRules BuildArena(out B.Settings? settings)
        {
            settings = null;
            if (_arenaBalance.Length == 0)
                return _arenaBossEveryNWaves == 0 ? null : new ArenaRules(_arenaBossEveryNWaves,
                    Array.ConvertAll(_arenaSoloBosses, id => ParseId(id, "ArenaSoloBosses")), _arenaSlabs);

            if (_arenaBalance.Length != 1 || _arenaBossEveryNWaves == 0)
                throw new ArgumentException("Arena Balance Settings requires one block and a boss interval of 5.");
            if (_arenaSoloBosses.Length != 0 || _arenaSlabs)
                throw new ArgumentException("Arena Balance Settings conflicts with legacy ArenaSoloBosses or ArenaSlabs.");

            var block = _arenaBalance[0];
            settings = block.ToSettings();
            // The G2 reader knows only the bare fallback and the slab encounter. Future draw
            // switches must neither change this pool nor invalidate an accepted opening.
            return new ArenaRules(_arenaBossEveryNWaves, block.Slabs
                ? new[] { new ContentId("boss.croaker"), new ContentId("boss.duneclaw") }
                : null, block.Slabs);
        }

        private static ContentId ParseId(string id, string field)
        {
            try
            { return new ContentId(id); }
            catch (ArgumentException error) { throw new ArgumentException(error.Message, field, error); }
        }

        [Serializable]
        private struct BalanceBlock
        {
            [SerializeField] private bool _slabs;
            [SerializeField] private Progression _regular;
            [SerializeField] private Progression _boss;
            [SerializeField] private float _eliteFactor;
            [SerializeField] private float _eliteCeiling;
            [SerializeField] private float _combinedMovePercent;
            [SerializeField] private RollBand[] _bands;
            [SerializeField] private Limits _limits;
            [SerializeField] private ModifierRow[] _modifiers;
            [SerializeField] private Effects _effects;
            [SerializeField] private SoloRow[] _solos;
            [SerializeField] private PairRow[] _pairs;
            [SerializeField] private float _pairChancePercent;
            [SerializeField] private float _pairedHpPercent;
            [SerializeField] private Timing _timing;
            [SerializeField] private float _bossHealPercent;

            public bool Slabs => _slabs;

            public BalanceBlock(B.Settings input, bool slabs)
            {
                _slabs = slabs;
                _regular = new Progression(input.Regular);
                _boss = new Progression(input.Boss);
                _eliteFactor = input.EliteFactor;
                _eliteCeiling = input.EliteCeiling;
                _combinedMovePercent = input.CombinedMovePercent;
                _bands = Array.ConvertAll(input.Bands, row => new RollBand(row));
                _limits = new Limits(input.Limits);
                _modifiers = Array.ConvertAll(input.Modifiers, row => new ModifierRow(row));
                _effects = new Effects(input.Effects);
                _solos = Array.ConvertAll(input.Solos, row => new SoloRow(row, input.Boss));
                _pairs = Array.ConvertAll(input.Pairs, row => new PairRow(row));
                _pairChancePercent = input.PairChancePercent;
                _pairedHpPercent = input.PairedHpPercent;
                _timing = new Timing(input.Timing);
                _bossHealPercent = input.BossHealPercent;
            }

            public B.Settings ToSettings() => new(_regular.Build(), _boss.Build(), _eliteFactor,
                _eliteCeiling, _combinedMovePercent, Array.ConvertAll(_bands, row => row.Build()),
                _limits.Build(), Array.ConvertAll(_modifiers, row => row.Build()), _effects.Build(),
                Array.ConvertAll(_solos, row => row.Build()), Array.ConvertAll(_pairs, row => row.Build()),
                _pairChancePercent, _pairedHpPercent, _timing.Build(), _bossHealPercent);
        }

        [Serializable]
        private struct Progression
        {
            [SerializeField] private GrowthRow[] _rows;
            [SerializeField] private int _interval;
            [SerializeField] private Percentages _increment;
            [SerializeField] private Percentages _ceiling;

            public Progression(B.Table table)
            {
                _rows = Array.ConvertAll(table.Rows, row => new GrowthRow(row));
                _interval = table.Interval;
                _increment = new Percentages(table.Increment);
                _ceiling = new Percentages(table.Ceiling);
            }

            public B.Table Build() => new(Array.ConvertAll(_rows, row => row.Build()), _interval,
                _increment.Build(), _ceiling.Build());
        }

        [Serializable]
        private struct BossEdit
        {
            [SerializeField] private bool _replaceRows;
            [SerializeField] private GrowthRow[] _rows;
            [SerializeField] private bool _replaceInterval;
            [SerializeField] private int _interval;
            [SerializeField] private bool _replaceIncrement;
            [SerializeField] private Percentages _increment;
            [SerializeField] private bool _replaceHp;
            [SerializeField] private float _hp;
            [SerializeField] private bool _replaceDamage;
            [SerializeField] private float _damage;
            [SerializeField] private bool _replaceCut;
            [SerializeField] private float _cut;

            public BossEdit(B.Table common) : this()
            {
                _rows = Array.Empty<GrowthRow>();
                _interval = common.Interval;
                _increment = new Percentages(common.Increment);
                _hp = common.Ceiling.Hp;
                _damage = common.Ceiling.Damage;
                _cut = common.Ceiling.MoveOrCut;
            }

            public B.BossOverride Build() => new(
                _replaceRows ? Array.ConvertAll(_rows, row => row.Build()) : null,
                _replaceHp ? _hp : null, _replaceDamage ? _damage : null, _replaceCut ? _cut : null,
                _replaceInterval ? _interval : null, _replaceIncrement ? _increment.Build() : null);
        }

        [Serializable]
        private struct SoloRow
        {
            [SerializeField] private string _id;
            [SerializeField] private Selection _gate;
            [SerializeField] private string[] _repeatAttacks;
            [SerializeField] private BossEdit _override;

            public SoloRow(B.Solo row, B.Table common)
            {
                _id = row.Id.Value;
                _gate = new Selection(row.Gate);
                _repeatAttacks = Array.ConvertAll(row.RepeatAttacks, id => id.Value);
                _override = new BossEdit(common);
            }

            public B.Solo Build()
            {
                string path = $"Solos[{_id}].RepeatAttacks";
                return new B.Solo(ParseId(_id, "Solos.Id"), _gate.Build(),
                    Array.ConvertAll(_repeatAttacks, id => ParseId(id, path)), _override.Build());
            }
        }

        [Serializable]
        private struct PairRow
        {
            [SerializeField] private string _first;
            [SerializeField] private string _second;
            [SerializeField] private Selection _gate;

            public PairRow(B.Pair row)
            {
                _first = row.First.Value;
                _second = row.Second.Value;
                _gate = new Selection(row.Gate);
            }

            public B.Pair Build() => new(ParseId(_first, "Pairs.First"), ParseId(_second, "Pairs.Second"), _gate.Build());
        }

        [Serializable]
        private struct ModifierRow
        {
            [SerializeField] private string _id;
            [SerializeField] private Selection _gate;
            [SerializeField] private int _limit;
            [SerializeField] private TargetRow[] _eligible;

            public ModifierRow(B.Modifier row)
            {
                _id = row.Id.Value;
                _gate = new Selection(row.Gate);
                _limit = row.Limit;
                _eligible = Array.ConvertAll(row.Eligible, target => new TargetRow(target));
            }

            public B.Modifier Build()
            {
                string path = $"Modifiers[{_id}].Eligible";
                return new B.Modifier(ParseId(_id, "Modifiers.Id"), _gate.Build(), _limit,
                    Array.ConvertAll(_eligible, target => target.Build(path)));
            }
        }

        [Serializable]
        private struct TargetRow
        {
            [SerializeField] private string _enemy;
            [Tooltip("1–100% of this modifier's relative weight for this enemy.")]
            [SerializeField] private int _weightPercent;

            public TargetRow(B.Eligibility target)
            {
                _enemy = target.Enemy.Value;
                _weightPercent = target.WeightPercent;
            }

            public B.Eligibility Build(string path) => new(ParseId(_enemy, path), _weightPercent);
        }

        [Serializable]
        private struct GrowthRow
        {
            [SerializeField] private int _start;
            [SerializeField] private float _hp;
            [SerializeField] private float _damage;
            [SerializeField] private float _moveOrCut;

            public GrowthRow(B.Row input)
            {
                _start = input.Start;
                _hp = input.Hp;
                _damage = input.Damage;
                _moveOrCut = input.MoveOrCut;
            }

            public B.Row Build() => new(_start, _hp, _damage, _moveOrCut);
        }

        [Serializable]
        private struct Percentages
        {
            [SerializeField] private float _hp;
            [SerializeField] private float _damage;
            [SerializeField] private float _moveOrCut;

            public Percentages(B.Percent input)
            {
                _hp = input.Hp;
                _damage = input.Damage;
                _moveOrCut = input.MoveOrCut;
            }

            public B.Percent Build() => new(_hp, _damage, _moveOrCut);
        }

        [Serializable]
        private struct RollBand
        {
            [SerializeField] private int _start;
            [SerializeField] private float _chancePercent;
            [SerializeField] private int _limit;

            public RollBand(B.Band input)
            {
                _start = input.Start;
                _chancePercent = input.ChancePercent;
                _limit = input.Limit;
            }

            public B.Band Build() => new(_start, _chancePercent, _limit);
        }

        [Serializable]
        private struct Selection
        {
            [SerializeField] private bool _enabled;
            [SerializeField] private int _firstWave;
            [SerializeField] private int _weight;

            public Selection(B.Gate input)
            {
                _enabled = input.Enabled;
                _firstWave = input.FirstWave;
                _weight = input.Weight;
            }

            public B.Gate Build() => new(_enabled, _firstWave, _weight);
        }

        [Serializable]
        private struct Limits
        {
            [SerializeField] private int _simultaneousLimit;
            [SerializeField] private int _sustainLimit;
            [SerializeField] private int _offensiveLimit;
            [SerializeField] private bool _excludeRegenerationWithHealer;
            [SerializeField] private bool _excludeOffenseOnHazard;
            [SerializeField] private bool _excludeBlastOnHazard;
            [SerializeField] private bool _separateBlastFromOffense;
            [SerializeField] private bool _excludeBlastWithDisplacement;
            [SerializeField] private bool _excludeMarked;

            public Limits(B.Pressure input)
            {
                _simultaneousLimit = input.SimultaneousLimit;
                _sustainLimit = input.SustainLimit;
                _offensiveLimit = input.OffensiveLimit;
                _excludeRegenerationWithHealer = input.ExcludeRegenerationWithHealer;
                _excludeOffenseOnHazard = input.ExcludeOffenseOnHazard;
                _excludeBlastOnHazard = input.ExcludeBlastOnHazard;
                _separateBlastFromOffense = input.SeparateBlastFromOffense;
                _excludeBlastWithDisplacement = input.ExcludeBlastWithDisplacement;
                _excludeMarked = input.ExcludeMarked;
            }

            public B.Pressure Build() => new(_simultaneousLimit, _sustainLimit, _offensiveLimit,
                _excludeRegenerationWithHealer, _excludeOffenseOnHazard, _excludeBlastOnHazard,
                _separateBlastFromOffense, _excludeBlastWithDisplacement, _excludeMarked);
        }

        [Serializable]
        private struct Timing
        {
            [SerializeField] private float _regularWarningSeconds;
            [SerializeField] private float _bossWarningSeconds;
            [SerializeField] private float _regularRestSeconds;
            [SerializeField] private float _bossRestSeconds;
            [SerializeField] private float _gatherSeconds;
            [SerializeField] private float _ringRadiusMetres;
            [SerializeField] private float _handoffSeconds;
            [SerializeField] private float _reactionSeconds;
            [SerializeField] private float _walkMetresPerSecond;

            public Timing(B.Timing input)
            {
                _regularWarningSeconds = input.RegularWarningSeconds;
                _bossWarningSeconds = input.BossWarningSeconds;
                _regularRestSeconds = input.RegularRestSeconds;
                _bossRestSeconds = input.BossRestSeconds;
                _gatherSeconds = input.GatherSeconds;
                _ringRadiusMetres = input.RingRadiusMetres;
                _handoffSeconds = input.HandoffSeconds;
                _reactionSeconds = input.ReactionSeconds;
                _walkMetresPerSecond = input.WalkMetresPerSecond;
            }

            public B.Timing Build() => new(_regularWarningSeconds, _bossWarningSeconds, _regularRestSeconds,
                _bossRestSeconds, _gatherSeconds, _ringRadiusMetres, _handoffSeconds, _reactionSeconds,
                _walkMetresPerSecond);
        }

        [Serializable]
        private struct Effects
        {
            [SerializeField] private float _armorReduction;
            [SerializeField] private float _armorBreakHp;
            [SerializeField] private float _hasteMove;
            [SerializeField] private float _shieldHp;
            [SerializeField] private float _regenDelaySeconds;
            [SerializeField] private float _regenHpPerSecond;
            [SerializeField] private float _regenLifetimeHp;
            [SerializeField] private float _berserkerTriggerHp;
            [SerializeField] private float _berserkerDamage;
            [SerializeField] private float _berserkerMove;
            [SerializeField] private float _protectionSeconds;
            [SerializeField] private float _lethalFloorHp;
            [SerializeField] private float _commanderRadiusMetres;
            [SerializeField] private float _commanderDamage;
            [SerializeField] private float _commanderMove;
            [SerializeField] private float _enragedRadiusMetres;
            [SerializeField] private float _damagePerStack;
            [SerializeField] private float _movePerStack;
            [SerializeField] private int _stackLimit;
            [SerializeField] private float _stackSeconds;
            [SerializeField] private float _blastWarningSeconds;
            [SerializeField] private float _blastRadiusMetres;
            [SerializeField] private float _blastBaseDamage;
            [SerializeField] private float _blastReactionSeconds;
            [SerializeField] private float _blastWalkMetresPerSecond;

            public Effects(B.EffectSettings input)
            {
                _armorReduction = input.ArmorReduction;
                _armorBreakHp = input.ArmorBreakHp;
                _hasteMove = input.HasteMove;
                _shieldHp = input.ShieldHp;
                _regenDelaySeconds = input.RegenDelaySeconds;
                _regenHpPerSecond = input.RegenHpPerSecond;
                _regenLifetimeHp = input.RegenLifetimeHp;
                _berserkerTriggerHp = input.BerserkerTriggerHp;
                _berserkerDamage = input.BerserkerDamage;
                _berserkerMove = input.BerserkerMove;
                _protectionSeconds = input.ProtectionSeconds;
                _lethalFloorHp = input.LethalFloorHp;
                _commanderRadiusMetres = input.CommanderRadiusMetres;
                _commanderDamage = input.CommanderDamage;
                _commanderMove = input.CommanderMove;
                _enragedRadiusMetres = input.EnragedRadiusMetres;
                _damagePerStack = input.DamagePerStack;
                _movePerStack = input.MovePerStack;
                _stackLimit = input.StackLimit;
                _stackSeconds = input.StackSeconds;
                _blastWarningSeconds = input.BlastWarningSeconds;
                _blastRadiusMetres = input.BlastRadiusMetres;
                _blastBaseDamage = input.BlastBaseDamage;
                _blastReactionSeconds = input.BlastReactionSeconds;
                _blastWalkMetresPerSecond = input.BlastWalkMetresPerSecond;
            }

            public B.EffectSettings Build() => new(_armorReduction, _armorBreakHp, _hasteMove, _shieldHp,
                _regenDelaySeconds, _regenHpPerSecond, _regenLifetimeHp, _berserkerTriggerHp, _berserkerDamage,
                _berserkerMove, _protectionSeconds, _lethalFloorHp, _commanderRadiusMetres, _commanderDamage,
                _commanderMove, _enragedRadiusMetres, _damagePerStack, _movePerStack, _stackLimit,
                _stackSeconds, _blastWarningSeconds, _blastRadiusMetres, _blastBaseDamage,
                _blastReactionSeconds, _blastWalkMetresPerSecond);
        }
    }
}
