using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Progression;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using UnityEngine;

namespace Soulvail.Tests.Game.Authoring;

public sealed class AxeStormAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private const string SkillId = "skill.axe-master.axe-storm";
    private readonly string[] _paths =
    {
        Folder + "AxeStorm.asset", Folder + "AxeStorm2.asset", Folder + "AxeStorm3.asset"
    };
    private SkillDefinition[] _definitions;
    private SkillSpec[] _ranks;

    [OneTimeSetUp]
    public void ReimportRanks()
    {
        foreach (string path in _paths)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        _definitions = _paths.Select(Load<SkillDefinition>).ToArray();
        _ranks = _definitions.Select(definition => definition.ToSpec()).ToArray();
    }

    [TestCase(1, SkillId, typeof(AxeStormDefinition))]
    [TestCase(2, SkillId + "-2", typeof(ModifyStatDefinition))]
    [TestCase(3, SkillId + "-3", typeof(ModifyStatDefinition))]
    public void Reimport_PreservesIdentityParentAndLocalEffect(int rank, string id, System.Type effectType)
    {
        int index = rank - 1;
        bool root = rank == 1;
        SkillDefinition definition = _definitions[index];
        SkillSpec skill = _ranks[index];
        Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
        Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
        Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
        Assert.That(definition.Icon, Is.EqualTo(Load<Sprite>(Root + "Art/UI/Icons/Icon_AxeStorm.png")));
        Assert.That(skill.Kind, Is.EqualTo(root ? SkillKind.Active : SkillKind.Upgrade));
        Assert.That(skill.Active != null, Is.EqualTo(root));
        Assert.That(skill.ParentId, Is.EqualTo(root ? default(ContentId) : _ranks[index - 1].Id));
        Assert.That(skill.Effects.Count, Is.EqualTo(root ? 0 : 1));
        Assert.That(skill.HasPact, Is.False);

        using var serialized = new SerializedObject(definition);
        Assert.That(serialized.FindProperty("_parent").objectReferenceValue,
            Is.EqualTo(root ? null : _definitions[index - 1]));
        Assert.That(serialized.FindProperty("_trigger").arraySize, Is.EqualTo(root ? 1 : 0));
        Assert.That(serialized.FindProperty("_onCast").arraySize, Is.EqualTo(root ? 1 : 0));
        Assert.That(serialized.FindProperty("_pactEffects").arraySize, Is.Zero);
        var effects = serialized.FindProperty(root ? "_onCast" : "_effects");
        Object effect = effects.GetArrayElementAtIndex(0).objectReferenceValue;
        Assert.That(effect, Is.TypeOf(effectType));
        Assert.That(AssetDatabase.IsSubAsset(effect), Is.True);
        Assert.That(AssetDatabase.LoadAllAssetsAtPath(_paths[index]), Is.EquivalentTo(new[] { definition, effect }));
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void NamesDescriptionsAndTrigger_ResolveForEveryRank(string locale)
    {
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        Assert.That(localizer.Locale, Is.EqualTo(locale));
        TriggerClause clause = _ranks[0].Active.Trigger.Clauses.Single();
        LocKey trigger = TriggerText.KeyFor(clause.Field, clause.Comparison);
        Assert.That(trigger, Is.EqualTo(new LocKey("trigger.eligibleEnemiesInAxeRange.atLeast")));
        Assert.That(localizer.Has(trigger), Is.True);
        Assert.That(localizer.Get(trigger), Is.Not.Empty);
        foreach (SkillSpec skill in _ranks)
        {
            Assert.That(localizer.Has(skill.NameKey), Is.True, skill.NameKey.Key);
            Assert.That(localizer.Get(skill.NameKey), Is.Not.Empty);
            Assert.That(localizer.Has(skill.DescriptionKey), Is.True, skill.DescriptionKey.Key);
            Assert.That(localizer.Get(skill.DescriptionKey), Does.Contain("30 s"));
        }
    }

    [Test]
    public void Root_UsesLiveAxeRangeAndOnlyUpgradesModifyStormParameters()
    {
        ActiveSpec active = _ranks[0].Active;
        Assert.That(active.Cooldown, Is.EqualTo(30f));
        Assert.That(active.OnCast.Single(), Is.TypeOf<AxeStorm>());
        Assert.That(((AxeStorm)active.OnCast[0]).Seconds, Is.EqualTo(6f));
        TriggerClause clause = active.Trigger.Clauses.Single();
        Assert.That(clause.Field, Is.EqualTo(TriggerField.EligibleEnemiesInAxeRange));
        Assert.That(clause.Comparison, Is.EqualTo(TriggerComparison.AtLeast));
        Assert.That(clause.Threshold, Is.EqualTo(1f));

        var duration = (ModifyStat)_ranks[1].Effects.Single();
        var damage = (ModifyStat)_ranks[2].Effects.Single();
        Assert.That((duration.Target, duration.Stat, duration.Kind, duration.Value),
            Is.EqualTo((StatTarget.Player, PlayerStat.AxeStormExtraSeconds, ModifierKind.Flat, 2f)));
        Assert.That((damage.Target, damage.Stat, damage.Kind, damage.Value),
            Is.EqualTo((StatTarget.Player, PlayerStat.AxeStormDamageBonus, ModifierKind.Flat, 0.3f)));
    }

    [TestCase(1, 6f, 1f)]
    [TestCase(2, 8f, 1f)]
    [TestCase(3, 8f, 1.3f)]
    public void Auto_CastsOneTimedStormAtTheFirstEligibleEnemy(int rank, float seconds, float damageFactor)
    {
        var hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var player = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(player, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var axes = new AxeSystem(events, stats, hero.Weapon);
        var clock = new SimulatedClock();
        var effects = new EffectRegistry();
        var storm = new AxeStormHandler(player, stats, new TimedEffects(effects), clock, events);
        storm.AttachStatus(new StatusBoard());
        effects.Register<AxeStorm>(storm);
        effects.Register<ModifyStat>(new ModifyStatHandler(stats));
        var runner = new SkillRunner(effects, player.Blackboard, events);

        // Include another speed bonus so a flat increase cannot pass as a doubling.
        effects.Apply(new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, 0.2f), this);
        float rate = player.Weapon.FireRate.Value;
        float pace = axes.PaceFactor;
        foreach (SkillSpec skill in _ranks.Take(rank))
        {
            if (skill.Kind == SkillKind.Active)
            {
                runner.Add(skill);
            }
            foreach (IEffect effect in skill.Effects)
            {
                effects.Apply(effect, skill);
            }
        }

        Assert.That(runner.Count, Is.EqualTo(1));
        Assert.That(runner.IdAt(0), Is.EqualTo(_ranks[0].Id));
        Assert.That(runner.IsAuto(_ranks[0].Id), Is.True);
        Assert.That(runner.EffectiveCooldownOf(0), Is.EqualTo(30f));
        AssertInactive();

        player.Blackboard.EnemiesInAcquireRange = 1;
        clock.Now = 1f;
        runner.Tick(1f, clock.Now);
        Assert.That(runner.IsReady(0), Is.True);
        AssertInactive();

        player.Blackboard.EligibleEnemiesInAxeRange = 1;
        clock.Now = 2f;
        runner.Tick(1f, clock.Now);
        Assert.That(runner.IsReady(0), Is.False);
        Assert.That(storm.State.Active, Is.True);
        Assert.That(storm.State.Until, Is.EqualTo(clock.Now + seconds));
        Assert.That(player.Weapon.FireRate.Value, Is.EqualTo(2f * rate));
        Assert.That(axes.PaceFactor, Is.EqualTo(2f * pace));
        Assert.That(axes.InHand, Is.EqualTo(2));
        Assert.That(storm.DamageMultiplierAt(clock.Now), Is.EqualTo(damageFactor));
        Assert.That(player.Weapon.Damage.ModifierCount, Is.Zero);

        clock.Now += seconds;
        storm.ExpireBeforeCombat();
        AssertInactive();

        void AssertInactive()
        {
            Assert.That(storm.State.Active, Is.False);
            Assert.That(player.Weapon.FireRate.Value, Is.EqualTo(rate));
            Assert.That(axes.PaceFactor, Is.EqualTo(pace));
            Assert.That(storm.DamageMultiplierAt(clock.Now), Is.EqualTo(1f));
            Assert.That(player.Weapon.Damage.ModifierCount, Is.Zero);
        }
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }
}
