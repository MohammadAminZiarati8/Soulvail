using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Authoring;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Soulvail.Tests.Game.Authoring;

/// <summary>
/// Covers the mode authoring→spec conversion and, through <see cref="Descent_MatchesDesign"/>,
/// pins the shipped Descent to GD §4.5 and §8.2 — so a stray Inspector edit that made the run
/// finite, or moved the first stage, is a red test rather than a mystery on a phone.
/// </summary>
/// <remarks>
/// The same shape as <see cref="EnemyDefinitionTests"/> and
/// <see cref="CharacterDefinitionTests"/>, deliberately: fixtures built with
/// <see cref="ScriptableObject.CreateInstance{T}()"/> and poked through
/// <see cref="SerializedObject"/>, because the fields are <c>[SerializeField] private</c> and
/// their <c>[Min]</c> attributes only clamp the Inspector GUI — a <c>SerializedProperty</c> write
/// goes straight past them, which is the hole <c>ToSpec</c> exists to close (M0-11).
/// </remarks>
[TestFixture]
public sealed class ModeDefinitionTests
{
    private const string DescentPath = "Assets/_Project/Data/Modes/Descent.asset";

    private readonly List<ModeDefinition> _created = new List<ModeDefinition>();

    [TearDown]
    public void DestroyCreatedInstances()
    {
        foreach (ModeDefinition definition in _created)
        {
            if (definition != null)
            {
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }

        _created.Clear();
    }

    [Test]
    public void Descent_MatchesDesign()
    {
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        ModeSpec spec = definition.ToSpec();

        // The asset's file name matches the last segment of its id — the project's asset-naming
        // rule, and what makes Descent.asset findable from a save file that holds "mode.descent".
        Assert.That(spec.Id.Value, Is.EqualTo("mode.descent"));
        Assert.That(spec.NameKey.Key, Is.EqualTo("mode.descent.name"));

        // GD §4.5: "V1 ships exactly one mode: Descent — the endless run. No win condition; the
        // score is depth reached." Both halves are load-bearing — a finite Descent would end a run
        // at a stage nobody designed an ending for.
        Assert.That(spec.IsEndless, Is.True, "GD §4.5: Descent is endless.");
        Assert.That(spec.FinalStage, Is.EqualTo(int.MaxValue));
        Assert.That(spec.StartingStage, Is.EqualTo(1), "GD §8.2's schedule starts at stage 1.");

        // GD §8.2's schedule, all three rows, as of M2-06 — which is the task that authored the
        // Spitter and the Bloater and added them here in the same change (M2-02 rule 10). Until
        // then this row asserted the Husk alone, because RunSession.Start resolves every roster id
        // against the catalog before it announces a run: a row naming an archetype nobody had
        // authored would have refused to start the game.
        //
        // Order is meaningful — ModeSpec.RosterFor answers in it — so the rows are asserted by
        // index rather than searched for.
        Assert.That(spec.Roster.Count, Is.EqualTo(3), "GD §8.2: Husk, Spitter and Bloater.");

        Assert.That(spec.Roster[0].SpecId.Value, Is.EqualTo("enemy.husk"));
        Assert.That(spec.Roster[0].IntroducedAtStage, Is.EqualTo(1), "GD §8.2: Husk at stage 1.");

        Assert.That(spec.Roster[1].SpecId.Value, Is.EqualTo("enemy.spitter"));
        Assert.That(spec.Roster[1].IntroducedAtStage, Is.EqualTo(2), "GD §8.2: Spitter at stage 2.");

        Assert.That(spec.Roster[2].SpecId.Value, Is.EqualTo("enemy.bloater"));
        Assert.That(spec.Roster[2].IntroducedAtStage, Is.EqualTo(4), "GD §8.2: Bloater at stage 4.");
    }

    [Test]
    public void Descent_CarriesDesignScaling()
    {
        // GD §12's numbers as the shipped mode holds them. Every expectation is computed from the
        // formula rather than copied from a table — and B(40) is why that matters: GD §12.1's own
        // table says 1,772 where the formula gives 1,876.9, and the row is the error (M2-03 rule
        // 1, still to be corrected in the design doc by the owner).
        //
        // Traps §7 applies to this whole row: ScalingBlock's C# initialisers are these same
        // numbers, so a YAML key that bound to nothing would leave the field holding the value
        // this asserts and the row would pass anyway. Descent_EveryYamlKeyBindsToAField is what
        // closes that hole, for this block along with every other field.
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        ScalingSpec scaling = definition.ToSpec().Scaling;

        Assert.That(scaling.Budget.At(1), Is.EqualTo(40f).Within(0.05f));
        Assert.That(scaling.Budget.At(10), Is.EqualTo(220.9f).Within(0.05f));
        Assert.That(scaling.Budget.At(40), Is.EqualTo(1876.9f).Within(0.05f));

        Assert.That(scaling.Waves.At(1), Is.EqualTo(2));
        Assert.That(scaling.Waves.At(15), Is.EqualTo(5));
        Assert.That(scaling.Waves.At(40), Is.EqualTo(5), "GD §12.2 clamps at 5.");

        // The device cap is not authored — it is a fact about the phone (GD §11.1), so the curve
        // is asked with one rather than holding one.
        Assert.That(scaling.Concurrency.At(1, 28), Is.EqualTo(10));
        Assert.That(scaling.Concurrency.At(20, 28), Is.EqualTo(20));
        Assert.That(scaling.Concurrency.At(80, 28), Is.EqualTo(28));

        Assert.That(scaling.Hp.At(40), Is.EqualTo(3.34f).Within(1e-4f));
        Assert.That(scaling.Hp.At(99), Is.EqualTo(4f).Within(1e-4f), "GD §12.3's soft cap.");
        Assert.That(scaling.Damage.At(20), Is.EqualTo(1.665f).Within(1e-4f));
        Assert.That(scaling.Damage.At(99), Is.EqualTo(3f).Within(1e-4f), "GD §12.3's hard cap.");
        Assert.That(scaling.Speed.At(4), Is.EqualTo(1f).Within(1e-4f));
        Assert.That(scaling.Speed.At(5), Is.EqualTo(1.02f).Within(1e-4f), "Steps every fifth stage.");
        Assert.That(scaling.Speed.At(99), Is.EqualTo(1.3f).Within(1e-4f));
    }

    [Test]
    public void Descent_CarriesCharacters52()
    {
        // CH §5.2's three numbers as the shipped mode holds them. Traps §7 applies here exactly as
        // it does to the scaling row above — XpBlock's C# initialisers *are* 20 / 12 / 1.4, so a
        // YAML key binding to nothing would leave this passing on the initialiser alone, and
        // Descent_EveryYamlKeyBindsToAField is what closes that hole for these three along with
        // every other field.
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        XpCurve xp = definition.ToSpec().Xp;

        Assert.That(xp.IsAuthored, Is.True);

        // Asserted through ToReach rather than against three fields, because the fields are private
        // and the formula is what the game reads. XpCurveTests owns the arithmetic; this row owns
        // "the asset really carries CH §5.2's numbers and not some others".
        Assert.That(xp.ToReach(1), Is.EqualTo(0f), "Level 1 is free.");
        Assert.That(xp.ToReach(2), Is.EqualTo(51.7f).Within(0.5f));
        Assert.That(xp.ToReach(8), Is.EqualTo(240.5f).Within(0.5f));
        Assert.That(xp.ToReach(30), Is.EqualTo(1423f).Within(0.5f));
    }

    [TestCase("Descent")]
    [TestCase("Jungle")]
    public void Mode_HasNoOverflowBlock(string name)
    {
        string path = $"Assets/_Project/Data/Modes/{name}.asset";
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(path);
        Assert.That(definition, Is.Not.Null);
        var serialized = new SerializedObject(definition);
        Assert.That(serialized.FindProperty("_overflow"), Is.Null);
        Assert.That(System.IO.File.ReadAllText(path), Does.Not.Contain("_overflow:"));
    }

    [Test]
    public void Descent_CarriesItsEssence()
    {
        // **GD §15's income table, on the asset from the first task that needs it** (M6-01a rule
        // 2). Traps §7 applies exactly as it does to the XP row above: EssenceBlock's C#
        // initialisers *are* 20 / 4 / 15 / 60, so Descent_EveryYamlKeyBindsToAField is the row that
        // can tell a bound key from a dropped one and this one cannot.
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        EssenceSpec essence = definition.ToSpec().Essence;

        Assert.That(essence.PerStageBase, Is.EqualTo(20), "GD §15: 20 + 4·n a stage.");
        Assert.That(essence.PerStageDepth, Is.EqualTo(4));
        Assert.That(essence.PerElite, Is.EqualTo(15),
            "GD §15's Elite term, authored with no payer until M7-02 — rule 2.");
        Assert.That(essence.PerBoss, Is.EqualTo(60), "GD §15: +60 a boss, on top of the stage.");

        // Asserted through the formula as well as the fields, because the formula is what the game
        // reads and these four numbers are the ones GD §13.3's prices were set against: a stage-1
        // clear pays 24, and a run that reaches stage 10 has been paid 540 — Σ(20 + 4n) for n = 1…10
        // is 420, plus two bosses at 60. EssenceWalletTests owns the arithmetic; this row owns "the
        // asset really carries GD §15's numbers and not some others".
        Assert.That(essence.ForStageClear(1, false), Is.EqualTo(24));
        Assert.That(essence.ForStageClear(5, true), Is.EqualTo(100));
    }

    [Test]
    public void Sanctum_PricesComeFromTheMode()
    {
        // **GD §13.3's shop, on the asset** (M6-02b rule 1). Traps §7 applies as it does to the two
        // rows above: SanctumBlock's C# initialisers are these same six numbers, so
        // Descent_EveryYamlKeyBindsToAField is the row that can tell a bound key from a dropped one.
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        SanctumSpec sanctum = definition.ToSpec().Sanctum;

        Assert.That(sanctum.RerollPrice, Is.EqualTo(25), "GD §13.3: 25, doubling per use.");
        Assert.That(sanctum.BanishPrice, Is.EqualTo(40));
        Assert.That(sanctum.HealPrice, Is.EqualTo(40));
        Assert.That(sanctum.HealAmount, Is.EqualTo(30f), "+30 HP.");
        Assert.That(sanctum.CleansePrice, Is.EqualTo(60));
        Assert.That(sanctum.CleanseAmount, Is.EqualTo(15f), "−15 Veilrot.");
    }

    [Test]
    public void Mode_CarriesItsPoolAndSchedule()
    {
        // **GD §13.4 read against GD §3, as two authored numbers** (M6-06a rule 1): from stage 25,
        // every 10. Unlike the blocks above, OrdealsBlock initialises to zero and empty, so a
        // dropped YAML key here reads as "deals none" and this row *can* tell — the Traps §7 hole
        // does not open for it. The pool is asserted in authored order, because the seed's draw
        // walks it in that order.
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        ModeSpec spec = definition.ToSpec();

        Assert.That(spec.OrdealSchedule.FirstStage, Is.EqualTo(25), "GD §13.4: from stage 25.");
        Assert.That(spec.OrdealSchedule.EveryNStages, Is.EqualTo(10), "GD §3: a biome is 10 stages.");

        string[] expected = { "ordeal.famine", "ordeal.vigil", "ordeal.swarm", "ordeal.hunger" };

        Assert.That(spec.Ordeals, Has.Count.EqualTo(expected.Length),
            "Four of GD §13.4's six; M6-06b refuses Fracture and Echo.");

        for (int i = 0; i < expected.Length; i++)
        {
            Assert.That(spec.Ordeals[i].Id.Value, Is.EqualTo(expected[i]), $"pool row {i}");
        }

        // GD §13.4's own numbers, one dial each.
        Assert.That(spec.Ordeals[0].EssenceMultiplier, Is.EqualTo(0.6f).Within(1e-6f), "Famine: −40 %.");
        Assert.That(spec.Ordeals[1].OfferCount, Is.EqualTo(2), "Vigil: 2 instead of 3.");
        Assert.That(spec.Ordeals[2].ConcurrencyBonus, Is.EqualTo(8), "Swarm: +8.");
        Assert.That(spec.Ordeals[2].ThreatCostTarget.Value, Is.EqualTo("enemy.husk"));
        Assert.That(spec.Ordeals[2].ThreatCostMultiplier, Is.EqualTo(0.5f).Within(1e-6f), "Husk cost halved.");
        Assert.That(spec.Ordeals[3].VeilrotMultiplier, Is.EqualTo(1.5f).Within(1e-6f), "Hunger: +50 %.");
    }

    [Test]
    public void ToSpec_CapBelowOne_ThrowsNamingAsset()
    {
        // The mis-authoring with no symptom: a cap of 0.5 halves every deep enemy's hit points and
        // every other number in the game still looks right. [Min(1f)] clamps the Inspector GUI and
        // nothing else (Traps §5), which is why StatCurve carries the real guard — and why this
        // row writes the value through SerializedObject, which goes straight past the attribute.
        ModeDefinition definition = NewDefinition("BrokenHpCap");

        SetString(definition, "_id", "mode.broken");
        SetString(definition, "_nameKey", "mode.broken.name");
        SetFloat(definition, "_scaling._hp._cap", 0.5f);

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenHpCap"));
        Assert.That(thrown.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void ToSpec_ZeroWaveStep_ThrowsNamingAsset()
    {
        // A zero step would be a division by zero on the first stage composed — an exception from
        // inside a curve, one call stack away from the asset that was actually wrong.
        ModeDefinition definition = NewDefinition("BrokenWaveStep");

        SetString(definition, "_id", "mode.broken");
        SetString(definition, "_nameKey", "mode.broken.name");
        SetInt(definition, "_scaling._waveStagesPerStep", 0);

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenWaveStep"));
        Assert.That(thrown.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Descent_ToSpec_ReturnsNewInstanceEachCall()
    {
        var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);
        Assert.That(definition, Is.Not.Null, $"No ModeDefinition at {DescentPath}.");

        ModeSpec first = definition.ToSpec();
        ModeSpec second = definition.ToSpec();

        // ADR-0006: the SO holds no runtime state. A cached spec handed out twice would be one
        // object shared by two runs.
        Assert.That(second, Is.Not.SameAs(first));
        Assert.That(second.Id, Is.EqualTo(first.Id));
    }

    [Test]
    public void Descent_EveryYamlKeyBindsToAField()
    {
        // Traps §7: a serialized field whose C# initialiser equals the value the asset ships makes
        // an "the asset carries these values" test vacuous — it passes identically if the YAML key
        // binds to nothing at all. Two of Descent's five are in exactly that position:
        // `_startingStage` initialises to 1 and ships 1, `_isEndless` initialises to true and
        // ships true, so the row above cannot tell a bound key from a misspelled one for either.
        //
        // Reserialising drops unknown keys and adds newly declared fields. JG-12a deliberately
        // leaves assets unchanged. Pin the omitted defaults, including the disabled Arena rules.
        string before = System.IO.File.ReadAllText(DescentPath);

        try
        {
            AssetDatabase.ForceReserializeAssets(new[] { DescentPath });
            string after = System.IO.File.ReadAllText(DescentPath);
            string expected = before.Replace("    _everyNStages: 5\n", "    _everyNStages: 5\n    _atStage: 0\n");
            if (before.Contains("    _atStage:"))
            {
                expected = before;
            }

            if (!before.Contains("  _arenaBossEveryNWaves:"))
            {
                expected = expected.Replace("  _isCampaign: 0\n", "  _isCampaign: 0\n  _arenaBossEveryNWaves: 0\n");
            }

            if (!before.Contains("  _arenaSoloBosses:"))
                expected = expected.Replace("  _arenaBossEveryNWaves: 0\n",
                    "  _arenaBossEveryNWaves: 0\n  _arenaSoloBosses: []\n  _arenaSlabs: 0\n");

            if (!before.Contains("  _arenaBalance:"))
                expected = expected.Replace("  _arenaSlabs: 0\n", "  _arenaSlabs: 0\n  _arenaBalance: []\n");

            Assert.That(after, Is.EqualTo(expected),
                "Reserialising Descent.asset dropped or changed an authored key, or added a field " +
                "other than the default boss stage and disabled Arena. Compare the two and fix the binding.");
        }
        finally
        {
            System.IO.File.WriteAllText(DescentPath, before);
            AssetDatabase.ImportAsset(DescentPath);
        }
    }

    [Test]
    public void Jungle_CarriesItsLevelGrowth()
    {
        // LV-01a rule 7. The block's initialisers are zero (Traps §7), so these two literals can
        // tell a bound key from a dropped one. LV-01b's boss probes assume the 0.02.
        LevelGrowthSpec growth = AssetDatabase.LoadAssetAtPath<ModeDefinition>(
            "Assets/_Project/Data/Modes/Jungle.asset").ToSpec().LevelGrowth;

        Assert.That(growth.MaxHp, Is.EqualTo(0.03f).Within(1e-7f));
        Assert.That(growth.Damage, Is.EqualTo(0.02f).Within(1e-7f));
    }

    [Test]
    public void Jungle_IsFiniteAt30_Listed_Open()
    {
        // UI-11b rule 5: a place ends on a boss kill, so its final stage is a boss stage.
        ModeSpec jungle = AssetDatabase.LoadAssetAtPath<ModeDefinition>(
            "Assets/_Project/Data/Modes/Jungle.asset").ToSpec();

        Assert.That(jungle.IsEndless, Is.False);
        Assert.That(jungle.FinalStage, Is.EqualTo(30));
        Assert.That(jungle.TryGetBossFor(30, out _), Is.True, "stage 30 holds a boss.");
        Assert.That(jungle.IsListed, Is.True);
        Assert.That(jungle.UnlockedBy.Value, Is.Null, "the first place is open from the start.");
    }

    [Test]
    public void Descent_IsUnlisted()
    {
        // A switch, not a removal (focus build): still in the catalog, not on the Places tab.
        ModeSpec descent = AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath).ToSpec();

        Assert.That(descent.IsListed, Is.False);
    }

    [Test]
    public void Definition_ToSpec_RoundTrip()
    {
        ModeDefinition definition = NewDefinition("RoundTripMode");

        SetString(definition, "_id", "mode.trial");
        SetString(definition, "_nameKey", "mode.trial.name");
        SetInt(definition, "_startingStage", 3);
        SetBool(definition, "_isEndless", false);
        SetInt(definition, "_finalStage", 12);
        SetRoster(definition, new[] { ("enemy.husk", 3), ("enemy.spitter", 5) });

        ModeSpec spec = definition.ToSpec();

        Assert.That(spec.Id.Value, Is.EqualTo("mode.trial"));
        Assert.That(spec.NameKey.Key, Is.EqualTo("mode.trial.name"));
        Assert.That(spec.StartingStage, Is.EqualTo(3));
        Assert.That(spec.IsEndless, Is.False);
        Assert.That(spec.FinalStage, Is.EqualTo(12));

        Assert.That(spec.Roster.Count, Is.EqualTo(2));
        Assert.That(spec.Roster[0].SpecId.Value, Is.EqualTo("enemy.husk"));
        Assert.That(spec.Roster[0].IntroducedAtStage, Is.EqualTo(3));
        Assert.That(spec.Roster[1].SpecId.Value, Is.EqualTo("enemy.spitter"));
        Assert.That(spec.Roster[1].IntroducedAtStage, Is.EqualTo(5));
    }

    [Test]
    public void ToSpec_CarriesWhetherTheModeHasVeilrot()
    {
        // RS-05a rule 1: on unless the asset says otherwise, and the asset's word reaches the spec.
        ModeDefinition definition = NewDefinition("VeilMode");

        SetString(definition, "_id", "mode.veil");
        SetString(definition, "_nameKey", "mode.veil.name");

        Assert.That(definition.ToSpec().HasVeilrot, Is.True, "a new mode has the meter.");

        SetBool(definition, "_hasVeilrot", false);

        Assert.That(definition.ToSpec().HasVeilrot, Is.False);
    }

    [Test]
    public void ToSpec_CarriesWhetherTheModeHasASanctum()
    {
        // RS-05d rule 1: on unless the asset says otherwise, and the asset's word reaches the spec.
        ModeDefinition definition = NewDefinition("SanctumMode");

        SetString(definition, "_id", "mode.sanctum");
        SetString(definition, "_nameKey", "mode.sanctum.name");

        Assert.That(definition.ToSpec().HasSanctum, Is.True, "a new mode has the Sanctum.");

        SetBool(definition, "_hasSanctum", false);

        Assert.That(definition.ToSpec().HasSanctum, Is.False);
    }

    [Test]
    public void ToSpec_EndlessIgnoresFinalStage()
    {
        // The one place the conversion has an opinion of its own worth pinning: an endless mode
        // that also carries a small final stage is not a contradiction to refuse, it is a
        // designer who toggled Endless on and left the number below alone.
        ModeDefinition definition = NewDefinition("EndlessMode");

        SetString(definition, "_id", "mode.endless");
        SetString(definition, "_nameKey", "mode.endless.name");
        SetBool(definition, "_isEndless", true);
        SetInt(definition, "_finalStage", 2);

        ModeSpec spec = definition.ToSpec();

        Assert.That(spec.FinalStage, Is.EqualTo(int.MaxValue));
        Assert.That(spec.HasStage(9999), Is.True);
    }

    [Test]
    public void EveryShippedMode_HasTheVeilrotMeterOff()
    {
        // RS-05b rule 3: the owner's ruling of 2026-09-28. Switched off, not removed — this row is
        // the one to change when it comes back on.
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(ModeDefinition)}");

        Assert.That(guids, Is.Not.Empty, "The project ships at least Descent.");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModeSpec spec = AssetDatabase.LoadAssetAtPath<ModeDefinition>(path).ToSpec();

            Assert.That(spec.HasVeilrot, Is.False, $"{path} has the Veilrot meter on.");
        }
    }

    [Test]
    public void EveryShippedMode_HasTheSanctumOff()
    {
        // RS-05d rule 5: the owner's ruling of 2026-09-28. Switched off, not removed — this row is
        // the one to change when it comes back on.
        foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(ModeDefinition)}"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            Assert.That(
                AssetDatabase.LoadAssetAtPath<ModeDefinition>(path).ToSpec().HasSanctum,
                Is.False,
                $"{path} has the Sanctum on.");
        }
    }

    [Test]
    public void AllModeDefinitions_ValidUniqueIds()
    {
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(ModeDefinition)}");

        Assert.That(guids, Is.Not.Empty, "The project ships at least Descent.");

        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var definition = AssetDatabase.LoadAssetAtPath<ModeDefinition>(path);

            Assert.That(definition, Is.Not.Null, $"{path} did not load as a ModeDefinition.");

            ModeSpec spec = null;
            Assert.That(() => spec = definition.ToSpec(), Throws.Nothing, $"{path} is not valid content.");

            Assert.That(seen.Add(spec.Id.Value), Is.True,
                $"{path} repeats the id '{spec.Id.Value}'. Two modes under one id means the " +
                "catalog refuses to build at all — ContentCatalog throws on a duplicate.");
        }
    }

    [Test]
    public void AllModeDefinitions_RosterIdsAreAuthored()
    {
        // The failure this catches is the one M2-02 rule 10 is about, one step earlier than
        // RunSession.Start catches it: a roster naming an archetype no EnemyDefinition authors
        // makes the mode unstartable, and the Console message at boot would be about a run rather
        // than about the asset. When M2-06 adds the Spitter and the Bloater to Descent, this row
        // is what says whether it added them in the right order — the assets first.
        var authored = new HashSet<string>(StringComparer.Ordinal);

        foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(EnemyDefinition)}"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            authored.Add(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path).ToSpec().Id.Value);
        }

        foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(ModeDefinition)}"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModeSpec spec = AssetDatabase.LoadAssetAtPath<ModeDefinition>(path).ToSpec();

            foreach (RosterEntry entry in spec.Roster)
            {
                Assert.That(authored, Does.Contain(entry.SpecId.Value),
                    $"{path} rosters '{entry.SpecId}', which no EnemyDefinition authors. A run " +
                    "of this mode would refuse to start.");
            }
        }
    }

    [Test]
    public void ToSpec_InvalidId_ThrowsNamingAsset()
    {
        ModeDefinition definition = NewDefinition("BrokenModeId");

        // Setting a bad id also trips OnValidate's warning, which this row deliberately does not
        // assert — that rule is owned by the row below alone (M0-11).
        SetString(definition, "_id", "Mode Descent");

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenModeId"),
            "The message must name the asset, or the Console points at no file a designer can open.");
    }

    [Test]
    public void ToSpec_TwoIntroductionsAtOneStage_ThrowsNamingAsset()
    {
        // GD §8.2's rule, reaching a designer through the asset name rather than through a stack
        // trace into the boot installer. [Min] does not police this and could not: it is a
        // relation between rows, not a bound on one.
        ModeDefinition definition = NewDefinition("BrokenSchedule");

        SetString(definition, "_id", "mode.broken");
        SetString(definition, "_nameKey", "mode.broken.name");
        SetRoster(definition, new[] { ("enemy.spitter", 2), ("enemy.bloater", 2) });

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenSchedule"));
        Assert.That(thrown.InnerException, Is.InstanceOf<ArgumentException>());
    }

    [Test]
    public void ToSpec_FinalStageBeforeStart_ThrowsNamingAsset()
    {
        ModeDefinition definition = NewDefinition("BrokenStages");

        SetString(definition, "_id", "mode.broken");
        SetString(definition, "_nameKey", "mode.broken.name");
        SetBool(definition, "_isEndless", false);
        SetInt(definition, "_startingStage", 5);
        SetInt(definition, "_finalStage", 4);

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenStages"));
        Assert.That(thrown.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void ToSpec_RosterStageBelowOne_ThrowsNamingAsset()
    {
        // [Min(1)] clamps the Inspector and nothing else, which is the whole reason RosterEntry
        // carries the guard as well.
        ModeDefinition definition = NewDefinition("BrokenRosterStage");

        SetString(definition, "_id", "mode.broken");
        SetString(definition, "_nameKey", "mode.broken.name");
        SetRoster(definition, new[] { ("enemy.husk", 0) });

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("BrokenRosterStage"));
        Assert.That(thrown.InnerException, Is.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void OnValidate_InvalidId_LogsWarningNamingAsset()
    {
        ModeDefinition definition = NewDefinition("WarnsInInspector");

        // LogAssert fails at teardown if this warning never arrives, which is what makes the row
        // load-bearing: a silent OnValidate would go unnoticed otherwise, since a stray warning
        // does not fail a test on its own.
        LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("WarnsInInspector")));

        SetString(definition, "_id", "Mode.Descent");
    }

    [Test]
    public void Definition_ArenaRowsCarryTheirSpans()
    {
        // M7-05d rule 7: the asset's row is the entry's, and a last stage of 0 is a room left open
        // to the end — the value a row added in the Inspector starts with.
        ModeDefinition definition = NewDefinition("SpannedMode");

        SetString(definition, "_id", "mode.spanned");
        SetString(definition, "_nameKey", "mode.spanned.name");
        SetArenas(definition, new[] { ("arena.a", 1, 4), ("arena.b", 3, 0) });

        ModeSpec spec = definition.ToSpec();

        Assert.That(spec.Arenas, Has.Count.EqualTo(2));
        Assert.That(spec.Arenas[0].ArenaId.Value, Is.EqualTo("arena.a"));
        Assert.That(spec.Arenas[0].FirstStage, Is.EqualTo(1));
        Assert.That(spec.Arenas[0].LastStage, Is.EqualTo(4));
        Assert.That(spec.Arenas[1].ArenaId.Value, Is.EqualTo("arena.b"));
        Assert.That(spec.Arenas[1].FirstStage, Is.EqualTo(3));
        Assert.That(spec.Arenas[1].LastStage, Is.EqualTo(ArenaEntry.NoLastStage));
    }

    [Test]
    public void ToSpec_ArenaGap_ThrowsNamingAsset()
    {
        // A stage with no room open is refused at boot, naming the asset a designer has to open,
        // rather than at the door of stage 5 forty minutes into a run (M7-05d rule 4).
        ModeDefinition definition = NewDefinition("GappedArenas");

        SetString(definition, "_id", "mode.gapped");
        SetString(definition, "_nameKey", "mode.gapped.name");
        SetArenas(definition, new[] { ("arena.a", 1, 4), ("arena.b", 6, 0) });

        var thrown = Assert.Throws<ArgumentException>(() => definition.ToSpec());

        Assert.That(thrown.Message, Does.Contain("GappedArenas"));
        Assert.That(thrown.InnerException?.Message, Does.Contain("stage 5"));
    }

    [TestCase("Jungle", "mode.jungle", ModeProgression.Campaign, true, 30)]
    [TestCase("Sunscar", "mode.sunscar", ModeProgression.Campaign, true, 30)]
    [TestCase("Descent", "mode.descent", ModeProgression.LegacyStages, false, 0)]
    public void Reimport_PreservesStageModes(string name, string id, ModeProgression flow, bool listed, int cap)
    {
        string path = $"Assets/_Project/Data/Modes/{name}.asset";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        ModeSpec mode = AssetDatabase.LoadAssetAtPath<ModeDefinition>(path).ToSpec();
        Assert.That(mode.Id.Value, Is.EqualTo(id));
        Assert.That(mode.Arena, Is.Null);
        Assert.That(mode.Progression, Is.EqualTo(flow));
        Assert.That(mode.UsesStages, Is.True);
        Assert.That(mode.IsListed, Is.EqualTo(listed));
        Assert.That(mode.HasFreePick, Is.EqualTo(listed));
        Assert.That(mode.Xp.MaxLevel, Is.EqualTo(cap));
        Assert.That(mode.FinalStage, Is.EqualTo(listed ? 30 : int.MaxValue));
    }

    private ModeDefinition ArenaDefinition()
    {
        ModeDefinition definition = NewDefinition("TemporaryArena");
        SetString(definition, "_id", "mode.arena");
        SetBool(definition, "_isListed", false);
        SetBool(definition, "_hasFreePick", true);
        SetBool(definition, "_hasVeilrot", false);
        SetBool(definition, "_hasSanctum", false);
        SetInt(definition, "_xp._maxLevel", 30);
        SetArenas(definition, new[] { ("arena.fixture", 1, 0) });
        SetInt(definition, "_arenaBossEveryNWaves", 5);
        return definition;
    }

    [Test]
    public void Arena_SerializedIntervalOptsInAndRejectsCampaign()
    {
        ModeDefinition definition = ArenaDefinition();
        SetInt(definition, "_arenaBossEveryNWaves", 0);

        Assert.Throws<ArgumentException>(() => definition.ToSpec());
        SetInt(definition, "_arenaBossEveryNWaves", 4);
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message,
            Does.Contain("TemporaryArena").And.Contain("5 waves"));
        SetInt(definition, "_arenaBossEveryNWaves", 5);
        ModeSpec mode = definition.ToSpec();
        Assert.That(mode.Progression, Is.EqualTo(ModeProgression.Arena));
        Assert.That(mode.Arena.BossEveryNWaves, Is.EqualTo(5));
        Assert.That(mode.ArenaFor(1, 12).Value, Is.EqualTo("arena.fixture"));
        SetBool(definition, "_isCampaign", true);
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message,
            Does.Contain("TemporaryArena").And.Contain("Campaign"));
    }

    [TestCase("_isEndless", false, "endless")]
    [TestCase("_isListed", true, "unlisted")]
    [TestCase("_hasFreePick", false, "free pick")]
    [TestCase("_hasSanctum", true, "Sanctum")]
    [TestCase("_hasVeilrot", true, "Veilrot")]
    public void Arena_RejectsIncompatibleSwitch(string field, bool value, string reason)
    {
        ModeDefinition definition = ArenaDefinition();
        SetBool(definition, field, value);
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain(reason));
    }

    [TestCase("_startingStage", 2, "from 1")]
    [TestCase("_xp._maxLevel", 0, "30")]
    [TestCase("_xp._maxLevel", 29, "30")]
    [TestCase("_xp._maxLevel", 31, "30")]
    [TestCase("_ordeals._everyNStages", 10, "Ordeal")]
    public void Arena_RejectsInvalidLimits(string field, int value, string reason)
    {
        ModeDefinition definition = ArenaDefinition();
        SetInt(definition, "_ordeals._firstStage", 25);
        SetInt(definition, field, value);
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain(reason));
    }

    [Test]
    public void Arena_RequiresOnePermanentFloorAndNoPlacePrerequisite()
    {
        ModeDefinition definition = ArenaDefinition();
        SetString(definition, "_unlockedBy", "mode.jungle");
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain("UnlockedBy"));
        SetString(definition, "_unlockedBy", "");
        SetArenas(definition, Array.Empty<(string, int, int)>());
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain("one fixed"));
        SetArenas(definition, new[] { ("arena.a", 1, 0), ("arena.b", 1, 0) });
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain("one fixed"));
        SetArenas(definition, new[] { ("arena.a", 1, 5) });
        Assert.That(Assert.Throws<ArgumentException>(() => definition.ToSpec()).Message, Does.Contain("stage 6"));
    }

    private ModeDefinition NewDefinition(string assetName)
    {
        var definition = ScriptableObject.CreateInstance<ModeDefinition>();

        // CreateInstance leaves `name` empty, and an empty name makes Does.Contain pass against
        // any message at all — the assertion would prove nothing (M0-11).
        definition.name = assetName;
        _created.Add(definition);
        return definition;
    }

    private static void SetString(ModeDefinition definition, string field, string value)
    {
        var serialized = new SerializedObject(definition);
        serialized.FindProperty(field).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <remarks>
    /// Takes a dotted path as well as a bare field name — see <see cref="SetFloat"/>.
    /// </remarks>
    private static void SetInt(ModeDefinition definition, string path, int value)
    {
        var serialized = new SerializedObject(definition);
        SerializedProperty property = serialized.FindProperty(path);

        Assert.That(property, Is.Not.Null, $"No serialized property at '{path}'.");

        property.intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <remarks>
    /// Takes a dotted path — <c>"_scaling._hp._cap"</c> — because the curves live in nested
    /// <c>[Serializable]</c> types a test cannot name: <c>ScalingBlock</c> and
    /// <c>StatCurveRow</c> are both private. <c>FindProperty</c> understands the path, which is
    /// the only route in.
    /// </remarks>
    private static void SetFloat(ModeDefinition definition, string path, float value)
    {
        var serialized = new SerializedObject(definition);
        SerializedProperty property = serialized.FindProperty(path);

        Assert.That(property, Is.Not.Null, $"No serialized property at '{path}'.");

        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(ModeDefinition definition, string field, bool value)
    {
        var serialized = new SerializedObject(definition);
        serialized.FindProperty(field).boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Writes the roster array through <see cref="SerializedObject"/>, which is the only way in:
    /// <c>RosterRow</c> is a private nested type, so a test cannot name it.
    /// </summary>
    private static void SetRoster(ModeDefinition definition, (string SpecId, int Stage)[] rows)
    {
        var serialized = new SerializedObject(definition);
        SerializedProperty roster = serialized.FindProperty("_roster");
        roster.arraySize = rows.Length;

        for (int i = 0; i < rows.Length; i++)
        {
            SerializedProperty row = roster.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("_specId").stringValue = rows[i].SpecId;
            row.FindPropertyRelative("_introducedAtStage").intValue = rows[i].Stage;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Writes the arena rows through <see cref="SerializedObject"/>, for <see cref="SetRoster"/>'s
    /// reason: <c>ArenaRow</c> is a private nested type.
    /// </summary>
    private static void SetArenas(ModeDefinition definition, (string ArenaId, int First, int Last)[] rows)
    {
        var serialized = new SerializedObject(definition);
        SerializedProperty arenas = serialized.FindProperty("_arenas");
        arenas.arraySize = rows.Length;

        for (int i = 0; i < rows.Length; i++)
        {
            SerializedProperty row = arenas.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("_arenaId").stringValue = rows[i].ArenaId;
            row.FindPropertyRelative("_firstStage").intValue = rows[i].First;
            row.FindPropertyRelative("_lastStage").intValue = rows[i].Last;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
