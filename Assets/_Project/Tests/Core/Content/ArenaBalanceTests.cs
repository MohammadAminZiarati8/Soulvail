using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using static Soulvail.Core.Content.ArenaBalance;

namespace Soulvail.Tests.Core.Content;

[TestFixture]
public sealed class ArenaBalanceTests
{
    private static ArenaBalance Build(Settings input) => new(input, hasSlabs: true);

    private static void Reject(Settings input, string path)
    {
        var error = Assert.Catch<ArgumentException>(() => Build(input));
        Assert.That(error.ParamName, Does.Contain(path));
    }

    private static void Check(Curve curve, int wave, int hp, int damage, int moveOrCut)
    {
        var result = curve.At(wave);
        Assert.That(result.Hp, Is.EqualTo(hp / 100f).Within(.000001f), $"HP W{wave}");
        Assert.That(result.Damage, Is.EqualTo(damage / 100f).Within(.000001f), $"Damage W{wave}");
        Assert.That(result.MoveOrCut, Is.EqualTo(moveOrCut / 100f).Within(.000001f), $"Move/cut W{wave}");
    }

    [TestCase(1, 0, 0, 0, 0, 0, 0)]
    [TestCase(6, 0, 0, 0, 15, 5, 0)]
    [TestCase(11, 15, 5, 0, 30, 10, 3)]
    [TestCase(16, 30, 10, 3, 45, 15, 5)]
    [TestCase(21, 45, 15, 5, 60, 20, 8)]
    [TestCase(26, 60, 20, 8, 75, 25, 10)]
    [TestCase(31, 75, 25, 10, 80, 26, 11)]
    [TestCase(36, 80, 26, 11, 85, 27, 12)]
    [TestCase(41, 85, 27, 12, 90, 28, 13)]
    [TestCase(46, 90, 28, 13, 95, 29, 14)]
    [TestCase(51, 95, 29, 14, 100, 30, 15)]
    [TestCase(56, 100, 30, 15, 100, 30, 15)]
    public void RegularBoundaries(int wave, int oldHp, int oldDamage, int oldMove, int hp, int damage, int move)
    {
        var curve = Build(Initial()).Regular;
        if (wave == 1)
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.At(0));
        else
            Check(curve, wave - 1, oldHp, oldDamage, oldMove);
        Check(curve, wave, hp, damage, move);
        Check(curve, wave + 1, hp, damage, move);
    }

    [TestCase(5, 0, 0, 0, 0)]
    [TestCase(10, 0, 0, 25, 5)]
    [TestCase(15, 25, 5, 50, 10)]
    [TestCase(20, 50, 10, 75, 15)]
    [TestCase(25, 75, 15, 100, 20)]
    [TestCase(30, 100, 20, 125, 25)]
    [TestCase(35, 125, 25, 135, 26)]
    [TestCase(40, 135, 26, 145, 27)]
    [TestCase(45, 145, 27, 155, 28)]
    [TestCase(50, 155, 28, 165, 29)]
    [TestCase(55, 165, 29, 175, 30)]
    [TestCase(60, 175, 30, 175, 30)]
    public void BossBoundaries(int wave, int oldHp, int oldBonus, int hp, int bonus)
    {
        var curve = Build(Initial()).Boss;
        if (wave == 5)
            Assert.Throws<ArgumentOutOfRangeException>(() => curve.At(4));
        else
            Check(curve, wave - 1, oldHp, oldBonus, oldBonus);
        Check(curve, wave, hp, bonus, bonus);
        Check(curve, wave + 1, hp, bonus, bonus);
    }

    [Test]
    public void PlateausAndLargeProductsStayBounded()
    {
        var input = Initial();
        var model = Build(input);
        foreach (int wave in new[] { 61, 1000, int.MaxValue - 1, int.MaxValue })
        {
            Check(model.Regular, wave, 100, 30, 15);
            Check(model.Boss, wave, 175, 30, 30);
        }
        input.Regular = input.Regular with { Interval = 1, Increment = new Percent(1000, 1000, 1000) };
        input.Boss = input.Boss with { Interval = int.MaxValue };
        model = Build(input);
        Check(model.Regular, int.MaxValue, 100, 30, 15);
        Check(model.Boss, int.MaxValue, 125, 25, 25);
    }

    [Test]
    public void InsertionReplacesTheTailAndDeletionRestoresThePrecedingRow()
    {
        var input = Initial();
        var regular = input.Regular.Rows;
        var bosses = input.Boss.Rows;
        input.Regular = input.Regular with { Rows = regular.Append(new Row(37, 87, 28, 12)).Prepend(new Row(8, 9, 4, 1)).ToArray() };
        input.Boss = input.Boss with { Rows = bosses.Prepend(new Row(45, 160, 29, 29)).ToArray() };
        var model = Build(input);
        Check(model.Regular, 7, 15, 5, 0);
        Check(model.Regular, 8, 9, 4, 1);
        Check(model.Regular, 10, 9, 4, 1);
        Check(model.Regular, 36, 75, 25, 10);
        Check(model.Regular, 37, 87, 28, 12);
        Check(model.Regular, 42, 92, 29, 13);
        Check(model.Boss, 44, 125, 25, 25);
        Check(model.Boss, 45, 160, 29, 29);
        Check(model.Boss, 50, 170, 30, 30);

        input.Regular = input.Regular with { Rows = regular.Where(r => r.Start != 11 && r.Start != 26).ToArray() };
        input.Boss = input.Boss with { Rows = bosses.Where(r => r.Start != 15 && r.Start != 30).ToArray() };
        model = Build(input);
        Check(model.Regular, 15, 15, 5, 0);
        Check(model.Regular, 26, 65, 21, 9);
        Check(model.Boss, 19, 25, 5, 5);
        Check(model.Boss, 30, 110, 21, 21);
    }

    [Test]
    public void StableOrderingAcrossTablesCandidatesTargetsAndPairs()
    {
        var input = Initial();
        var original = Build(input);
        Array.Reverse(input.Boss.Rows);
        Array.Reverse(input.Regular.Rows);
        Array.Reverse(input.Solos);
        Array.Reverse(input.Pairs);
        Array.Reverse(input.Modifiers);
        Array.Reverse(input.Bands);
        foreach (var m in input.Modifiers)
            Array.Reverse(m.Eligible);
        foreach (var solo in input.Solos)
            Array.Reverse(solo.RepeatAttacks);
        for (int i = 0; i < input.Pairs.Length; i++)
        {
            var p = input.Pairs[i];
            input.Pairs[i] = new Pair(p.Second, p.First, p.Gate);
        }
        var changed = Build(input);
        for (int wave = 1; wave <= 65; wave++)
        {
            Assert.That(changed.Regular.At(wave), Is.EqualTo(original.Regular.At(wave)));
            if (wave >= 5)
                Assert.That(changed.Boss.At(wave), Is.EqualTo(original.Boss.At(wave)));
        }
        Assert.That(changed.Bands, Is.EqualTo(original.Bands));
        Assert.That(changed.Pairs, Is.EqualTo(original.Pairs));
        Assert.That(changed.Solos.Select(s => s.Id), Is.EqualTo(original.Solos.Select(s => s.Id)));
        Assert.That(changed.Modifiers.Select(m => m.Id), Is.EqualTo(original.Modifiers.Select(m => m.Id)));
        for (int i = 0; i < changed.Solos.Count; i++)
            Assert.That(changed.Solos[i].RepeatAttacks, Is.EqualTo(original.Solos[i].RepeatAttacks));
        for (int i = 0; i < changed.Modifiers.Count; i++)
            Assert.That(changed.Modifiers[i].Targets, Is.EqualTo(original.Modifiers[i].Targets));
    }

    [Test]
    public void IndividualOverridesInheritRowsOrCapsIndependentlyAndDoNotAlias()
    {
        var input = Initial();
        var rows = new[] { new Row(20, 120, 10, 9), new Row(5, 10, 1, 2) };
        input.Solos[0].Override = new BossOverride(rows, DamageCeiling: 12, Interval: 10);
        input.Solos[1].Override = new BossOverride(HpCeiling: 140, Increment: new Percent(15, 2, 0));
        var model = Build(input);
        rows[0] = default;
        var frog = model.Solos.Single(s => s.Id.Value == "boss.croaker").Growth;
        var dune = model.Solos.Single(s => s.Id.Value == "boss.duneclaw").Growth;
        Check(frog, 19, 10, 1, 2);
        Check(frog, 29, 120, 10, 9);
        Check(frog, 30, 130, 11, 10);
        Check(frog, int.MaxValue, 175, 12, 30);
        Check(dune, 20, 75, 15, 15);
        Check(dune, 35, 140, 27, 25);
        Check(dune, int.MaxValue, 140, 30, 25);
        Check(model.Boss, 35, 135, 26, 26);
    }

    [Test]
    public void SnapshotsAndFreshDefaultsCannotBeChangedThroughInputsOrReturnedLists()
    {
        var input = Initial();
        var model = Build(input);
        input.Regular.Rows[0] = default;
        input.Boss.Rows[0] = default;
        input.Modifiers[0].Eligible[0] = default;
        input.Solos[0].RepeatAttacks[0] = default;
        input.Solos[0] = default;
        input.Pairs[0] = default;
        input.Bands[0] = default;
        var fresh = Build(Initial());
        Check(model.Regular, 1, 0, 0, 0);
        Check(model.Boss, 5, 0, 0, 0);
        Assert.That(model.Solos[0].RepeatAttacks, Is.EqualTo(fresh.Solos[0].RepeatAttacks));
        Assert.That(model.Modifiers[0].Targets, Is.EqualTo(fresh.Modifiers[0].Targets));
        Assert.That(model.Pairs, Is.EqualTo(fresh.Pairs));
        Assert.That(model.Bands, Is.EqualTo(fresh.Bands));
        Assert.Throws<NotSupportedException>(() => ((IList<Pair>)model.Pairs)[0] = default);
        Assert.Throws<NotSupportedException>(() => ((IList<Target>)model.Modifiers[0].Targets)[0] = default);
        Assert.Throws<NotSupportedException>(() => ((IList<ContentId>)model.Solos[0].RepeatAttacks)[0] = default);
    }

    [Test]
    public void ApprovedValuesAreConvertedOnceAndLegacyRulesRemainIndependent()
    {
        var model = Build(Initial());
        Assert.That((1 + model.Regular.At(26).Hp) * model.EliteFactor, Is.EqualTo(2.1f).Within(.00001));
        Assert.That((1 + model.Regular.At(51).Hp) * model.EliteFactor, Is.EqualTo(model.EliteCeiling));
        Assert.That(model.EliteCeiling, Is.EqualTo(2.4f));
        Assert.That(model.CombinedMoveFactor, Is.EqualTo(1.3f));
        Assert.That((1 + model.Boss.At(20).Hp) * model.PairedHpFraction, Is.EqualTo(1.225f).Within(.00001));
        Assert.That(8 * (1 - model.Boss.At(55).MoveOrCut), Is.EqualTo(5.6f));
        Assert.That(model.PairChance, Is.EqualTo(.4f));
        Assert.That(model.BossHealFraction, Is.EqualTo(.15f));
        Assert.That(model.Clocks, Is.EqualTo(new Timing(1, 1.4f, 2.5f, 6, 1.25f, 6, 1.25f, .3f, 3.1f)));
        Assert.That(model.Clocks.PairedWarningSeconds, Is.EqualTo(2.15f));
        Assert.That((BossEveryNWaves, BodyLimit, ProjectileLimit, EliteLimit), Is.EqualTo((5, 18, 32, 2)));
        Assert.That(new ArenaRules(5).HasDuneclaw, Is.False);
        var ids = new[] { new ContentId("boss.croaker"), new ContentId("boss.duneclaw") };
        Assert.That(new ArenaRules(5, ids, true).HasDuneclaw, Is.True);
        Assert.That(ArenaRules.Hp(26, false), Is.EqualTo(1.35f));
        Assert.That(ArenaRules.Hp(int.MaxValue, true), Is.EqualTo(1.5f));
        Assert.That(ArenaRules.Damage(26), Is.EqualTo(1.2f));
    }

    [Test]
    public void EffectUnitsAndSparseTrialLimitsAreIndependentOfAdmission()
    {
        var model = Build(Initial());
        var e = model.Effects;
        Assert.That(e.ArmorReduction, Is.EqualTo(.25f));
        Assert.That(e.ArmorBreakHp, Is.EqualTo(.5f));
        Assert.That(e.HasteMove, Is.EqualTo(.15f));
        Assert.That(e.ShieldHp, Is.EqualTo(.4f));
        Assert.That(e.RegenDelaySeconds, Is.EqualTo(2));
        Assert.That(e.RegenHpPerSecond, Is.EqualTo(.05f));
        Assert.That(e.RegenLifetimeHp, Is.EqualTo(.4f));
        Assert.That(e.BerserkerTriggerHp, Is.EqualTo(.3f));
        Assert.That(e.BerserkerDamage, Is.EqualTo(.3f));
        Assert.That(e.BerserkerMove, Is.EqualTo(.2f));
        Assert.That(e.ProtectionSeconds, Is.EqualTo(3));
        Assert.That(e.LethalFloorHp, Is.EqualTo(1));
        Assert.That(e.CommanderRadiusMetres, Is.EqualTo(6));
        Assert.That(e.CommanderDamage, Is.EqualTo(.25f));
        Assert.That(e.CommanderMove, Is.EqualTo(.15f));
        Assert.That(e.EnragedRadiusMetres, Is.EqualTo(8));
        Assert.That(e.DamagePerStack, Is.EqualTo(.1f));
        Assert.That(e.MovePerStack, Is.EqualTo(.05f));
        Assert.That(e.StackLimit, Is.EqualTo(5));
        Assert.That(e.StackSeconds, Is.EqualTo(8));
        Assert.That(e.BlastWarningSeconds, Is.EqualTo(1.5f));
        Assert.That(e.BlastRadiusMetres, Is.EqualTo(2.5f));
        Assert.That(e.BlastBaseDamage, Is.EqualTo(1.5f));
        Assert.That(e.BlastReactionSeconds, Is.EqualTo(.4f));
        Assert.That(e.BlastWalkMetresPerSecond, Is.EqualTo(3));
        Assert.That(model.Bands, Is.EqualTo(new[]
        {
            new Roll(1, 0, 0), new Roll(11, .1f, 1), new Roll(16, .15f, 2),
            new Roll(21, .2f, 2), new Roll(26, .25f, 3)
        }));
        Assert.That(model.Limits, Is.EqualTo(new Pressure(3, 1, 1, true, true, true, true, true)));
        Assert.That(DirectLimitPerBody, Is.EqualTo(1));
        Assert.That(model.Modifiers.Count, Is.EqualTo(8));
        CollectionAssert.AreEquivalent(new[] { "modifier.armored", "modifier.haste", "modifier.shielded", "modifier.regeneration", "modifier.berserker", "modifier.commander", "modifier.enraged" },
            model.Modifiers.Where(m => m.Gate.Enabled).Select(m => m.Id.Value));
        Assert.That(model.Modifiers.Select(m => (m.Id.Value, m.Gate.FirstWave, m.Gate.Weight, m.Limit)),
            Is.EqualTo(new[]
            {
                ("modifier.armored", 11, 3, 1), ("modifier.haste", 11, 3, 1), ("modifier.shielded", 11, 2, 1),
                ("modifier.berserker", 16, 2, 1), ("modifier.explosive", 16, 2, 2),
                ("modifier.regeneration", 16, 2, 1), ("modifier.commander", 21, 1, 1), ("modifier.enraged", 21, 1, 1)
            }));
        var regen = model.Modifiers.Single(m => m.Id.Value == "modifier.regeneration");
        Assert.That(regen.Targets.Select(t => (t.Enemy.Value, t.Weight)),
            Is.EqualTo(new[] { ("enemy.bullfrog", 200), ("enemy.scorpion", 100) }));
    }

    [Test]
    public void VettedPoolAndRepeatOnlyEligibility()
    {
        var model = Build(Initial());
        Assert.That(model.Solos.Select(s => s.Gate.FirstWave), Is.EqualTo(new[] { 5, 5, 5, 5, 10, 10, 15, 15, 20, 20 }));
        Assert.That(model.Solos.Where(s => s.Gate.Enabled).Select(s => s.Id.Value),
            Is.EqualTo(new[] { "boss.croaker", "boss.duneclaw" }));
        Assert.That(model.Solos.SelectMany(s => s.RepeatAttacks).Select(id => id.Value), Is.EquivalentTo(new[]
        {
            "attack.croaker.slam", "attack.croaker.lash", "attack.mother_pitcher.idle",
            "attack.mossguard_warlord.charge", "attack.mossguard_warlord.lob",
            "attack.thornheart.idle", "attack.sundial_colossus.ray"
        }));
        Assert.That(model.Pairs.Count, Is.EqualTo(12));
        Assert.That(model.Pairs.All(p => p.Gate.FirstWave == 20 && p.Gate.Weight == 1), Is.True);
        var pair = model.Pairs.Single(p => p.Gate.Enabled);
        Assert.That((pair.First.Value, pair.Second.Value), Is.EqualTo(("boss.croaker", "boss.duneclaw")));
        var bare = new ArenaBalance(Initial(), hasSlabs: false);
        Assert.That(bare.Solos.Single(s => s.Gate.Enabled).Id.Value, Is.EqualTo("boss.croaker"));
        Assert.That(bare.Pairs.Any(p => p.Gate.Enabled), Is.False);
    }

    [Test]
    public void EditsResolveMemberGatesIndependentClocksAndWeights()
    {
        var input = Initial();
        input.Solos[1].Gate = new Gate(true, 25, 100);
        input.Pairs[0].Gate = new Gate(true, 20, 17);
        input.Modifiers[3].Gate = new Gate(false, 26, 3);
        input.Timing = input.Timing with { GatherSeconds = 1.5f, BossRestSeconds = 7 };
        input.BossHealPercent = 10;
        input.PairChancePercent = 60;
        input.PairedHpPercent = 65;
        var model = Build(input);
        Assert.That(model.Pairs.Single(p => p.Gate.Enabled).Gate, Is.EqualTo(new Gate(true, 25, 17)));
        Assert.That(model.Solos.Last().Gate.Weight, Is.EqualTo(100));
        Assert.That(model.Modifiers.Last().Targets.Last().Weight, Is.EqualTo(150));
        Assert.That(model.Clocks.PairedWarningSeconds, Is.EqualTo(2.4f));
        Assert.That(model.Clocks.HandoffSeconds, Is.EqualTo(1.25f));
        Assert.That(model.Clocks.BossRestSeconds, Is.EqualTo(7));
        Assert.That(model.BossHealFraction, Is.EqualTo(.1f));
        Assert.That(model.PairChance, Is.EqualTo(.6f));
        Assert.That(model.PairedHpFraction, Is.EqualTo(.65f));
        input.Solos[0].Gate = new Gate(false, 5, 0);
        Reject(input, "Solos.Enabled");
        input.Solos[1].Gate = new Gate(true, 5);
        Assert.That(Build(input).Pairs.Any(p => p.Gate.Enabled), Is.False);
        Assert.Throws<ArgumentException>(() => new ArenaBalance(input, hasSlabs: false));
    }

    [Test]
    public void EditedEffectsAndEligibilityAreCopiedInTheirResolvedUnits()
    {
        var s = Initial();
        s.Effects = s.Effects with
        {
            ArmorBreakHp = 60,
            HasteMove = 12,
            ShieldHp = 32,
            RegenHpPerSecond = 3,
            ProtectionSeconds = 2,
            CommanderRadiusMetres = 5,
            StackLimit = 4,
            BlastBaseDamage = 120
        };
        s.Modifiers[0].Eligible = new[] { new Eligibility(new ContentId("enemy.frog"), 75) };
        s.Limits = s.Limits with { SustainLimit = 0 };
        s.Solos[0].RepeatAttacks = new[] { new ContentId("attack.croaker.lash") };
        var model = Build(s);
        Assert.That(model.Effects.ArmorBreakHp, Is.EqualTo(.6f));
        Assert.That(model.Effects.HasteMove, Is.EqualTo(.12f));
        Assert.That(model.Effects.ShieldHp, Is.EqualTo(.32f));
        Assert.That(model.Effects.RegenHpPerSecond, Is.EqualTo(.03f));
        Assert.That(model.Effects.ProtectionSeconds, Is.EqualTo(2));
        Assert.That(model.Effects.CommanderRadiusMetres, Is.EqualTo(5));
        Assert.That(model.Effects.StackLimit, Is.EqualTo(4));
        Assert.That(model.Effects.BlastBaseDamage, Is.EqualTo(1.2f));
        Assert.That(model.Modifiers[0].Targets.Single().Weight, Is.EqualTo(225));
        Assert.That(model.Limits.SustainLimit, Is.Zero);
        Assert.That(model.Solos[0].RepeatAttacks.Single().Value, Is.EqualTo("attack.croaker.lash"));
    }

    [Test]
    public void MissingDuplicateAndOffCadenceRowsDiagnoseTheTable()
    {
        var s = Initial();
        Reject(s with { Regular = s.Regular with { Rows = s.Regular.Rows.Skip(1).ToArray() } }, "Regular.Rows.Start");
        Reject(s with { Boss = s.Boss with { Rows = Array.Empty<Row>() } }, "Boss.Rows.Start");
        Reject(s with { Boss = s.Boss with { Interval = 0 } }, "Boss.Interval");
        Reject(s with { Bands = null }, "Bands");
        Reject(s with { Bands = s.Bands.Skip(1).ToArray() }, "Bands.Start");
        s.Regular.Rows[1] = s.Regular.Rows[0];
        Reject(s, "Regular.Rows[W1].Start");
        s = Initial();
        s.Boss.Rows[2].Start = 16;
        Reject(s, "Boss.Rows[W16].Start");
        s.Boss.Rows[2].Start = 10;
        Reject(s, "Boss.Rows[W10].Start");
    }

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    [TestCase(float.MaxValue)]
    [TestCase(-1f)]
    public void MalformedNumbersFailEvenOnDormantRules(float invalid)
    {
        var s = Initial();
        Reject(s with { EliteFactor = invalid }, "EliteFactor");
        Reject(s with { EliteCeiling = invalid }, "EliteCeiling");
        Reject(s with { PairChancePercent = invalid }, "PairChancePercent");
        Reject(s with { PairedHpPercent = invalid }, "PairedHpPercent");
        Reject(s with { BossHealPercent = invalid }, "BossHealPercent");
        Reject(s with { Timing = s.Timing with { GatherSeconds = invalid } }, "GatherSeconds");
        Reject(s with { Effects = s.Effects with { RegenDelaySeconds = invalid } }, "RegenDelaySeconds");
        Reject(s with { Boss = s.Boss with { Increment = new Percent(1, invalid, 1) } }, "Boss.Increment.Damage");
        s.Solos[2].Override = new BossOverride(CutCeiling: invalid);
        Reject(s, "Override.Ceiling.CooldownCut");
        s = Initial();
        s.Regular.Rows[2].Hp = invalid;
        Reject(s, "Regular.Rows[W11].Hp");
    }

    [Test]
    public void ImpossibleCapsAndOverridesAreRejectedAfterInheritance()
    {
        var s = Initial();
        Reject(s with { Regular = s.Regular with { Ceiling = new Percent(100, 30, 16) } }, "Regular.Ceiling.Movement");
        Reject(s with { Boss = s.Boss with { Ceiling = new Percent(175, 30, 31) } }, "Boss.Ceiling.CooldownCut");
        Reject(s with { CombinedMovePercent = 31 }, "CombinedMovePercent");
        Reject(s with { CombinedMovePercent = 14 }, "CombinedMovePercent");
        Reject(s with { EliteCeiling = 2.39f }, "EliteCeiling");
        Reject(s with { PairedHpPercent = 0 }, "PairedHpPercent");
        Reject(s with { PairChancePercent = 101 }, "PairChancePercent");
        s.Solos[0].Override = new BossOverride(HpCeiling: 124);
        Reject(s, "Override.Rows[W30].Hp");
        s.Solos[0].Override = new BossOverride(new[] { new Row(10, 5, 1, 1) });
        Reject(s, "Override.Rows.Start");
        s.Solos[0].Override = new BossOverride(new[] { new Row(5, 5, 1, 25) }, CutCeiling: 20);
        Reject(s, "Override.Rows[W5].CooldownCut");
        s.Solos[0].Override = new BossOverride(Interval: -1);
        Reject(s, "Override.Interval");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DuplicatePairsAreUnordered(bool reverse)
    {
        var s = Initial();
        var p = s.Pairs[0];
        s.Pairs[1] = reverse ? new Pair(p.Second, p.First, p.Gate) : p;
        Reject(s, "Pairs[boss.croaker,boss.duneclaw].Ids");
    }

    [Test]
    public void InvalidMembersTimersAndGatesCannotEnableUnsupportedContent()
    {
        var s = Initial();
        s.Pairs[0].Second = s.Pairs[0].First;
        Reject(s, ".Ids");
        s.Pairs[0].Second = new ContentId("boss.gravemaw");
        Reject(s, ".Ids");
        s = Initial();
        s.Pairs[1].Gate = new Gate(true, 20);
        Reject(s, ".Enabled");
        s = Initial();
        s.Solos[2].Gate = new Gate(true, 5);
        Reject(s, "Solos[boss.mother_pitcher].Enabled");
        s.Solos[2].Id = new ContentId("boss.apex");
        Reject(s, "Solos[boss.apex].Id");
        s.Solos[2] = s.Solos[1];
        Reject(s, "Solos[boss.duneclaw].Id");
        s = Initial();
        s.Solos[0].RepeatAttacks[1] = new ContentId("attack.croaker.flight");
        Reject(s, ".RepeatAttacks");
        s.Solos[0].RepeatAttacks[1] = s.Solos[0].RepeatAttacks[0];
        Reject(s, ".RepeatAttacks");
        s = Initial();
        for (int i = 7; i < s.Modifiers.Length; i++)
        {
            var gate = s.Modifiers[i].Gate;
            s.Modifiers[i].Gate = gate with { Enabled = true };
            Reject(s, $"Modifiers[{s.Modifiers[i].Id.Value}].Enabled");
            s.Modifiers[i].Gate = gate;
        }
        s.Modifiers[0].Id = default;
        Reject(s, "Modifiers[].Id");
    }

    [Test]
    public void InvalidWeightsWindowsAndPressureAreFieldSpecific()
    {
        var s = Initial();
        Reject(s with { Limits = s.Limits with { SimultaneousLimit = 19 } }, "SimultaneousLimit");
        Reject(s with { Limits = s.Limits with { SustainLimit = 4 } }, "SustainLimit");
        s.Bands[1].Start = 10;
        Reject(s, ".ChancePercent");
        s.Bands[1] = new Band(11, 10, 4);
        Reject(s, ".Limit");
        s.Bands[1] = new Band(16, 10, 1);
        Reject(s, "Bands[W16].Start");
        s = Initial();
        s.Modifiers[0].Eligible[0] = new Eligibility(new ContentId("enemy.shaman"));
        Reject(s, ".Eligible");
        s.Modifiers[0].Eligible[0] = s.Modifiers[0].Eligible[1];
        Reject(s, ".Eligible");
        s.Modifiers[0].Eligible[0] = new Eligibility(new ContentId("enemy.frog"), 0);
        Reject(s, ".WeightPercent");
        s = Initial();
        s.Modifiers[0].Gate = new Gate(false, 11, -1);
        Reject(s, ".Weight");
        s.Modifiers[0].Gate = new Gate(false, 10);
        Reject(s, ".FirstWave");
        s = Initial();
        s.Pairs[0].Gate = new Gate(true, 20, 101);
        Reject(s, ".Weight");
        s.Pairs[0].Gate = new Gate(true, 15);
        Reject(s, ".FirstWave");
        s = Initial();
        s.Solos[0].Gate = new Gate(true, 5, 0);
        Reject(s, ".Weight");
        s.Solos[0].Gate = new Gate(true, 6);
        Reject(s, ".FirstWave");
        s.Solos[0].Gate = new Gate(true, 5);
        s.Solos[9].Gate = new Gate(false, 15);
        Reject(s, ".FirstWave");
    }

    [Test]
    public void UnsafeTimingsGeometryAndStackProductsAreRejected()
    {
        var s = Initial();
        void Clock(Timing timing, string field) => Reject(s with { Timing = timing }, "Timing." + field);
        void Effect(EffectSettings effects, string field) => Reject(s with { Effects = effects }, "Effects." + field);
        var t = s.Timing;
        Clock(t with { GatherSeconds = 1.249f }, "GatherSeconds");
        Clock(t with { HandoffSeconds = 1.249f }, "HandoffSeconds");
        Clock(t with { RegularWarningSeconds = 0 }, "RegularWarningSeconds");
        Clock(t with { BossWarningSeconds = 1.39f }, "BossWarningSeconds");
        Clock(t with { RegularRestSeconds = 0 }, "RegularRestSeconds");
        Clock(t with { BossRestSeconds = float.NaN }, "BossRestSeconds");
        Clock(t with { ReactionSeconds = .29f }, "ReactionSeconds");
        Clock(t with { WalkMetresPerSecond = 3.2f }, "WalkMetresPerSecond");
        Clock(t with { RingRadiusMetres = 2 }, "RingRadiusMetres");
        Clock(t with { RingRadiusMetres = 12 }, "RingRadiusMetres");
        Clock(t with { ReactionSeconds = 2 }, "PairedWarningSeconds");
        var e = s.Effects;
        Effect(e with { ArmorBreakHp = 30 }, "BerserkerTriggerHp");
        Effect(e with { DamagePerStack = 11 }, "DamagePerStack");
        Effect(e with { MovePerStack = 6 }, "MovePerStack");
        Effect(e with { StackLimit = int.MaxValue }, "StackLimit");
        Effect(e with { ProtectionSeconds = 0 }, "ProtectionSeconds");
        Effect(e with { LethalFloorHp = 0 }, "LethalFloorHp");
        Effect(e with { CommanderDamage = 26 }, "CommanderDamage");
        Effect(e with { BlastWarningSeconds = 1.49f }, "BlastWarningSeconds");
        Effect(e with { BlastRadiusMetres = 4 }, "BlastWarningSeconds");
        Effect(e with { BlastReactionSeconds = .39f }, "BlastReactionSeconds");
        Effect(e with { BlastWalkMetresPerSecond = 3.1f }, "BlastWalkMetresPerSecond");
    }
}
