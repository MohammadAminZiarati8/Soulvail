using System;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Game.Adapters;
using UnityEditor;
using UnityEngine;
using B = Soulvail.Core.Content.ArenaBalance;

namespace Soulvail.Tests.Game.Authoring;

public sealed class ArenaAuthoringTests
{
    private const string Modes = "Assets/_Project/Data/Modes/";
    private ContentCatalog _source;
    private ModeDefinition _mode;
    private SerializedObject _asset;
    private string _path;

    [OneTimeSetUp]
    public void Boot() => _source = ArenaDiskTests.Catalog();

    [SetUp]
    public void Copy()
    {
        _path = AssetDatabase.GenerateUniqueAssetPath("Assets/G306Fixture.asset");
        Assert.IsTrue(AssetDatabase.CopyAsset(Modes + "Arena.asset", _path));
        Load();
    }

    private void Load()
    {
        _mode = AssetDatabase.LoadAssetAtPath<ModeDefinition>(_path);
        _asset = new SerializedObject(_mode);
    }

    [TearDown]
    public void Cleanup()
    {
        _asset?.Dispose();
        AssetDatabase.DeleteAsset(_path);
    }

    private SerializedProperty At(string field) => _asset.FindProperty("_arenaBalance.Array.data[0]." + field);

    private void Reload()
    {
        _asset.ApplyModifiedPropertiesWithoutUndo();
        _asset.Dispose();
        AssetDatabase.SaveAssetIfDirty(_mode);
        Resources.UnloadAsset(_mode);
        AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        Load();
    }

    private ModeSpec CatalogMode()
    {
        ModeSpec spec = _mode.ToSpec();
        var catalog = new ContentCatalog(_source.Characters, _source.Enemies, new[] { spec },
            _source.Skills, _source.Trees, _source.Bosses, _source.Paths);
        return catalog.Mode(spec.Id);
    }

    [Test]
    public void ProductionDefaultsBindAndRemainIndependentOfLegacyDraws()
    {
        var mode = _source.Mode(new ContentId("mode.arena"));
        Assert.That(mode.Arena.HasDuneclaw, Is.True);
        Assert.That(_asset.FindProperty("_arenaSoloBosses").arraySize, Is.Zero);
        Assert.That(_asset.FindProperty("_arenaSlabs").boolValue, Is.False);
        Assert.That(_asset.FindProperty("_arenaBalance").arraySize, Is.EqualTo(1));
        Assert.That(At("_slabs").boolValue, Is.True);
        var b = mode.Balance;
        var defaults = new B(B.Initial(), true);
        foreach (int wave in new[] { 1, 6, 11, 16, 21, 26, 31, 51, int.MaxValue })
            Assert.AreEqual(defaults.Regular.At(wave), b.Regular.At(wave));
        foreach (int wave in new[] { 5, 10, 15, 20, 25, 30, 35, 55, int.MaxValue })
            Assert.AreEqual(defaults.Boss.At(wave), b.Boss.At(wave));
        Assert.AreEqual((1.2f, 2.4f, 1.3f), (b.EliteFactor, b.EliteCeiling, b.CombinedMoveFactor));
        Assert.AreEqual(defaults.Effects, b.Effects);
        Assert.AreEqual(defaults.Clocks, b.Clocks);
        Assert.AreEqual(defaults.Limits, b.Limits);
        Assert.AreEqual(defaults.Bands, b.Bands);
        Assert.AreEqual(defaults.Pairs, b.Pairs);
        Assert.AreEqual((.4f, .7f, .15f), (b.PairChance, b.PairedHpFraction, b.BossHealFraction));
        Assert.AreEqual(10, b.Solos.Count);
        Assert.AreEqual(8, b.Modifiers.Count);
        for (int i = 0; i < b.Solos.Count; i++)
        {
            var expected = defaults.Solos[i];
            var actual = b.Solos[i];
            Assert.AreEqual((expected.Id, expected.Gate), (actual.Id, actual.Gate));
            Assert.AreEqual(expected.RepeatAttacks, actual.RepeatAttacks);
            Assert.AreEqual(b.Boss, actual.Growth);
        }
        for (int i = 0; i < b.Modifiers.Count; i++)
        {
            var expected = defaults.Modifiers[i];
            var actual = b.Modifiers[i];
            Assert.AreEqual((expected.Id, expected.Gate, expected.Limit), (actual.Id, actual.Gate, actual.Limit));
            Assert.AreEqual(expected.Targets, actual.Targets);
        }
        Assert.AreEqual(1.35f, ArenaRules.Hp(26, false));
        Assert.AreEqual(1.5f, ArenaRules.Hp(51, true));
    }

    [TestCase("_regular", 31)]
    [TestCase("_boss", 35)]
    public void InsertMoveEditDeleteAndUndoAcrossImports(string track, int added)
    {
        SerializedProperty Rows() => At(track + "._rows");
        var rows = Rows();
        rows.InsertArrayElementAtIndex(5);
        var row = rows.GetArrayElementAtIndex(5);
        row.FindPropertyRelative("_start").intValue = added;
        row.FindPropertyRelative("_hp").floatValue = 80;
        rows.MoveArrayElement(5, 0);
        Reload();
        Assert.AreEqual(added, Rows().GetArrayElementAtIndex(0).FindPropertyRelative("_start").intValue);
        var snapshot = CatalogMode().Balance;
        B.Curve Growth(B b) => track == "_regular" ? b.Regular : b.Boss;
        Assert.AreEqual(.8f, Growth(snapshot).At(added).Hp);

        Undo.IncrementCurrentGroup();
        Rows().DeleteArrayElementAtIndex(0);
        _asset.ApplyModifiedProperties();
        Assert.AreEqual(added - 5, Growth(CatalogMode().Balance).Anchor);
        Undo.FlushUndoRecordObjects();
        Undo.PerformUndo();
        _asset.Update();
        Assert.AreEqual(added, Growth(CatalogMode().Balance).Anchor);
        Rows().DeleteArrayElementAtIndex(0);
        Reload();
        Assert.AreEqual(added - 5, Growth(CatalogMode().Balance).Anchor);
        Assert.AreEqual(added, Growth(snapshot).Anchor);
    }

    [Test]
    public void BothTracksAndBossReplacementsInheritOnlyOmittedValues()
    {
        At("_regular._rows.Array.data[1]._hp").floatValue = 19;
        At("_boss._rows.Array.data[1]._damage").floatValue = 7;
        At("_regular._interval").intValue = 3;
        At("_boss._interval").intValue = 10;
        At("_regular._increment._hp").floatValue = 7;
        At("_boss._increment._damage").floatValue = 2;
        At("_regular._ceiling._hp").floatValue = 90;
        At("_regular._ceiling._damage").floatValue = 28;
        At("_regular._ceiling._moveOrCut").floatValue = 13;
        At("_boss._ceiling._hp").floatValue = 165;
        At("_boss._ceiling._damage").floatValue = 27;
        At("_boss._ceiling._moveOrCut").floatValue = 29;
        At("_eliteFactor").floatValue = 1.3f;
        At("_eliteCeiling").floatValue = 2.5f;
        At("_combinedMovePercent").floatValue = 24;
        const string solo = "_solos.Array.data[0]._override.";
        At(solo + "_replaceRows").boolValue = true;
        At(solo + "_rows").arraySize = 1;
        At(solo + "_rows.Array.data[0]._start").intValue = 5;
        At(solo + "_rows.Array.data[0]._hp").floatValue = 30;
        At(solo + "_replaceDamage").boolValue = true;
        At(solo + "_damage").floatValue = 19;
        const string second = "_solos.Array.data[1]._override.";
        At(second + "_replaceHp").boolValue = true;
        At(second + "_hp").floatValue = 140;
        At(second + "_replaceCut").boolValue = true;
        At(second + "_cut").floatValue = 26;
        At(second + "_replaceInterval").boolValue = true;
        At(second + "_interval").intValue = 1;
        At(second + "_replaceIncrement").boolValue = true;
        At(second + "_increment._hp").floatValue = 3;
        At("_solos").MoveArrayElement(0, 7);
        Reload();

        var b = CatalogMode().Balance;
        Assert.AreEqual(.19f, b.Regular.At(6).Hp);
        Assert.AreEqual(.07f, b.Boss.At(10).Damage);
        Assert.AreEqual(.82f, b.Regular.At(29).Hp);
        Assert.AreEqual(new B.Bonuses(.9f, .28f, .13f), b.Regular.At(int.MaxValue));
        Assert.AreEqual(new B.Bonuses(1.65f, .27f, .29f), b.Boss.At(int.MaxValue));
        Assert.AreEqual((1.3f, 2.5f, 1.24f), (b.EliteFactor, b.EliteCeiling, b.CombinedMoveFactor));
        var croaker = b.Solos.Single(s => s.Id.Value == "boss.croaker").Growth;
        var dune = b.Solos.Single(s => s.Id.Value == "boss.duneclaw").Growth;
        Assert.AreEqual(new B.Bonuses(.4f, .02f, .01f), croaker.At(15));
        Assert.AreEqual(new B.Bonuses(1.65f, .19f, .29f), croaker.Ceiling);
        Assert.AreEqual(new B.Bonuses(1.4f, .27f, .26f), dune.Ceiling);
        Assert.AreEqual(1.28f, dune.At(31).Hp);
        Assert.AreEqual(b.Boss.At(10), dune.At(10));
    }

    [Test]
    public void SelectionEligibilityAndLimitsResolveById()
    {
        At("_bands.Array.data[2]._chancePercent").floatValue = 19;
        At("_bands.Array.data[2]._limit").intValue = 4;
        At("_limits._simultaneousLimit").intValue = 4;
        At("_limits._sustainLimit").intValue = 2;
        At("_limits._offensiveLimit").intValue = 3;
        foreach (string flag in new[] { "_excludeRegenerationWithHealer", "_excludeOffenseOnHazard",
            "_excludeBlastOnHazard", "_separateBlastFromOffense", "_excludeBlastWithDisplacement", "_excludeMarked" })
            At("_limits." + flag).boolValue = false;
        const string regen = "_modifiers.Array.data[3].";
        At(regen + "_gate._enabled").boolValue = false;
        At(regen + "_gate._firstWave").intValue = 22;
        At(regen + "_gate._weight").intValue = 9;
        At(regen + "_limit").intValue = 2;
        At(regen + "_eligible").DeleteArrayElementAtIndex(0);
        At(regen + "_eligible.Array.data[0]._weightPercent").intValue = 60;
        At("_modifiers").MoveArrayElement(3, 0);
        At("_solos.Array.data[0]._repeatAttacks").DeleteArrayElementAtIndex(1);
        At("_solos.Array.data[1]._gate._weight").intValue = 7;
        At("_solos.Array.data[1]._gate._firstWave").intValue = 25;
        At("_pairs.Array.data[0]._gate._firstWave").intValue = 30;
        At("_pairs.Array.data[0]._gate._weight").intValue = 4;
        At("_pairs.Array.data[0]._first").stringValue = "boss.duneclaw";
        At("_pairs.Array.data[0]._second").stringValue = "boss.croaker";
        At("_pairChancePercent").floatValue = 33;
        At("_pairedHpPercent").floatValue = 61;
        Reload();
        var b = CatalogMode().Balance;
        Assert.AreEqual(new B.Roll(16, .19f, 4), b.Bands[2]);
        Assert.AreEqual(new B.Pressure(4, 2, 3, false, false, false, false, false, false), b.Limits);
        var modifier = b.Modifiers.Single(m => m.Id.Value == "modifier.regeneration");
        Assert.AreEqual(new B.Gate(false, 22, 9), modifier.Gate);
        Assert.AreEqual(2, modifier.Limit);
        Assert.AreEqual(new B.Target(new ContentId("enemy.scorpion"), 540), modifier.Targets.Single());
        Assert.AreEqual("attack.croaker.slam", b.Solos.First().RepeatAttacks.Single().Value);
        Assert.AreEqual(new B.Gate(true, 25, 7), b.Solos.Single(s => s.Id.Value == "boss.duneclaw").Gate);
        Assert.AreEqual(new B.Gate(true, 30, 4), b.Pairs.Single(p => p.Gate.Enabled).Gate);
        Assert.AreEqual((.33f, .61f), (b.PairChance, b.PairedHpFraction));

        At("_pairs.Array.data[0]._gate._enabled").boolValue = false;
        At("_solos.Array.data[1]._gate._enabled").boolValue = false;
        Reload();
        var edited = CatalogMode();
        Assert.IsTrue(edited.Arena.HasDuneclaw, "A future gate must not change the legacy layout.");
        Assert.AreEqual(1, edited.Balance.Solos.Count(s => s.Gate.Enabled));
        Assert.IsFalse(edited.Balance.Pairs.Any(p => p.Gate.Enabled));
        Assert.IsTrue(b.Pairs.Any(p => p.Gate.Enabled));
        Assert.Throws<NotSupportedException>(() => ((System.Collections.Generic.IList<B.Pair>)b.Pairs).Clear());
    }

    [Test]
    public void EffectsSafetyAndRecoveryRoundTripInAuthorUnits()
    {
        void Effect(string key, float value) => At("_effects." + key).floatValue = value;
        Effect("_armorReduction", 21);
        Effect("_armorBreakHp", 52);
        Effect("_hasteMove", 13);
        Effect("_shieldHp", 42);
        Effect("_regenDelaySeconds", 3);
        Effect("_regenHpPerSecond", 6);
        Effect("_regenLifetimeHp", 39);
        Effect("_berserkerTriggerHp", 28);
        Effect("_berserkerDamage", 29);
        Effect("_berserkerMove", 18);
        Effect("_protectionSeconds", 4);
        Effect("_lethalFloorHp", .75f);
        Effect("_commanderRadiusMetres", 5);
        Effect("_commanderDamage", 24);
        Effect("_commanderMove", 17);
        Effect("_enragedRadiusMetres", 7);
        Effect("_damagePerStack", 9);
        Effect("_movePerStack", 4);
        At("_effects._stackLimit").intValue = 4;
        Effect("_stackSeconds", 9);
        Effect("_blastWarningSeconds", 2);
        Effect("_blastRadiusMetres", 2.7f);
        Effect("_blastBaseDamage", 135);
        Effect("_blastReactionSeconds", .5f);
        Effect("_blastWalkMetresPerSecond", 2.9f);
        At("_timing._regularWarningSeconds").floatValue = 1.1f;
        At("_timing._bossWarningSeconds").floatValue = 1.7f;
        At("_timing._regularRestSeconds").floatValue = 3;
        At("_timing._bossRestSeconds").floatValue = 7;
        At("_timing._gatherSeconds").floatValue = 1.5f;
        At("_timing._ringRadiusMetres").floatValue = 6.2f;
        At("_timing._handoffSeconds").floatValue = 1.35f;
        At("_timing._reactionSeconds").floatValue = .35f;
        At("_timing._walkMetresPerSecond").floatValue = 3;
        At("_bossHealPercent").floatValue = 11;
        Reload();
        var b = CatalogMode().Balance;
        var expected = B.Initial();
        expected.Effects = new B.EffectSettings(21, 52, 13, 42, 3, 6, 39, 28, 29, 18, 4, .75f,
            5, 24, 17, 7, 9, 4, 4, 9, 2, 2.7f, 135, .5f, 2.9f);
        Assert.AreEqual(new B(expected, true).Effects, b.Effects);
        Assert.AreEqual(new B.Timing(1.1f, 1.7f, 3, 7, 1.5f, 6.2f, 1.35f, .35f, 3), b.Clocks);
        Assert.AreEqual(2.4f, b.Clocks.PairedWarningSeconds);
        Assert.AreEqual(.11f, b.BossHealFraction);
    }

    [TestCase("_effects._enragedRadiusMetres", 0f, "EnragedRadiusMetres")]
    [TestCase("_effects._damagePerStack", 11f, "DamagePerStack")]
    [TestCase("_effects._movePerStack", 6f, "MovePerStack")]
    [TestCase("_effects._stackLimit", 6, "StackLimit")]
    [TestCase("_effects._stackSeconds", 0f, "StackSeconds")]
    [TestCase("_modifiers.Array.data[7]._gate._enabled", true, "modifier.explosive")]
    [TestCase("_effects._commanderRadiusMetres", 0f, "CommanderRadiusMetres")]
    [TestCase("_effects._commanderDamage", 26f, "CommanderDamage")]
    [TestCase("_effects._commanderMove", 31f, "CommanderMove")]
    [TestCase("_effects._berserkerTriggerHp", 0f, "BerserkerTriggerHp")]
    [TestCase("_effects._protectionSeconds", 0f, "ProtectionSeconds")]
    [TestCase("_effects._lethalFloorHp", 0f, "LethalFloorHp")]
    [TestCase("_effects._regenDelaySeconds", 0f, "RegenDelaySeconds")]
    [TestCase("_effects._regenHpPerSecond", 0f, "RegenHpPerSecond")]
    [TestCase("_effects._regenLifetimeHp", 0f, "RegenLifetimeHp")]
    [TestCase("_effects._shieldHp", 0f, "ShieldHp")]
    [TestCase("_solos.Array.data[2]._gate._enabled", true, "boss.mother_pitcher")]
    [TestCase("_pairs.Array.data[1]._gate._enabled", true, "unsupported pair")]
    [TestCase("_solos.Array.data[0]._repeatAttacks.Array.data[0]", "attack.croaker.tell", "RepeatAttacks")]
    [TestCase("_modifiers.Array.data[0]._eligible.Array.data[0]._enemy", "wrong", "Eligible")]
    [TestCase("_solos.Array.data[0]._id", "boss.missing", "Solos")]
    [TestCase("_regular._rows.Array.data[1]._start", 1, "duplicate wave")]
    [TestCase("_boss._rows.Array.data[0]._start", 10, "W5 anchor")]
    [TestCase("_boss._ceiling._damage", 10f, "Damage")]
    [TestCase("_timing._handoffSeconds", 1f, "HandoffSeconds")]
    [TestCase("_effects._armorReduction", float.NaN, "ArmorReduction")]
    [TestCase("_pairChancePercent", 101f, "PairChancePercent")]
    [TestCase("_pairs.Array.data[0]._gate._weight", 0, "Weight")]
    [TestCase("_solos.Array.data[0]._override._replaceRows", true, "Override.Rows")]
    public void InvalidAfterReimportRefusesCatalog(string field, object value, string reason)
    {
        At(field).boxedValue = value;
        Reload();
        Assert.That(Assert.Throws<ArgumentException>(() => CatalogMode()).Message,
            Does.Contain(_mode.name).And.Contain(reason));
    }

    [Test]
    public void MissingBlockReadsOnlyTheLegacyPoolAndLayout()
    {
        _asset.FindProperty("_arenaBalance").ClearArray();
        Reload();
        Assert.AreEqual("boss.croaker", CatalogMode().Balance.Solos.Single(s => s.Gate.Enabled).Id.Value);
        var ids = _asset.FindProperty("_arenaSoloBosses");
        ids.arraySize = 2;
        ids.GetArrayElementAtIndex(0).stringValue = "boss.croaker";
        ids.GetArrayElementAtIndex(1).stringValue = "boss.duneclaw";
        Reload();
        Assert.IsFalse(CatalogMode().Balance.Pairs.Any(p => p.Gate.Enabled));
        _asset.FindProperty("_arenaSlabs").boolValue = true;
        Reload();
        var legacy = CatalogMode();
        Assert.IsTrue(legacy.Arena.HasDuneclaw);
        Assert.AreEqual(2, legacy.Balance.Solos.Count(s => s.Gate.Enabled));
        Assert.AreEqual(1, legacy.Balance.Pairs.Count(p => p.Gate.Enabled));
        Assert.AreEqual(new B.Bonuses(.8f, .26f, .11f), legacy.Balance.Regular.At(31));
    }

    [Test]
    public void ConflictsAndMissingOpeningFailClosed()
    {
        _asset.FindProperty("_arenaSlabs").boolValue = true;
        Reload();
        Assert.That(Assert.Throws<ArgumentException>(() => CatalogMode()).Message, Does.Contain("legacy"));
        _asset.FindProperty("_arenaSlabs").boolValue = false;
        At("_slabs").boolValue = false;
        At("_solos.Array.data[0]._gate._enabled").boolValue = false;
        Reload();
        Assert.That(Assert.Throws<ArgumentException>(() => CatalogMode()).Message, Does.Contain("W5 solo"));
        _asset.FindProperty("_arenaBalance").arraySize = 2;
        Reload();
        Assert.That(Assert.Throws<ArgumentException>(() => CatalogMode()).Message, Does.Contain("one block"));
    }

    [Test]
    public void CampaignRoundTripsWithoutArenaSettings()
    {
        _asset.Dispose();
        AssetDatabase.DeleteAsset(_path);
        Assert.IsTrue(AssetDatabase.CopyAsset(Modes + "Jungle.asset", _path));
        Load();
        _asset.FindProperty("_isListed").boolValue = false;
        Reload();
        var campaign = CatalogMode();
        Assert.AreEqual(ModeProgression.Campaign, campaign.Progression);
        Assert.IsNull(campaign.Balance);
        Assert.IsNull(campaign.Arena);
        Assert.AreEqual(0, _asset.FindProperty("_arenaBalance").arraySize);
    }
}
