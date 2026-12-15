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

public sealed class WhirlingAxesAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private const string SkillId = "skill.axe-master.whirling-axes";
    private readonly string[] _paths =
    {
        Folder + "WhirlingAxes.asset", Folder + "WhirlingAxes2.asset", Folder + "WhirlingAxes3.asset"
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

    [TestCase(1, SkillId, typeof(WhirlingAxesDefinition))]
    [TestCase(2, SkillId + "-2", typeof(ModifyStatDefinition))]
    [TestCase(3, SkillId + "-3", typeof(ModifySkillCooldownDefinition))]
    public void Reimport_PreservesIdentityParentAndOneLocalEffect(int rank, string id, System.Type effectType)
    {
        bool root = rank == 1;
        SkillDefinition definition = _definitions[rank - 1];
        SkillSpec skill = _ranks[rank - 1];
        Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
        Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
        Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
        Assert.That(definition.Icon, Is.EqualTo(Load<Sprite>(Root + "Art/UI/Icons/Icon_WhirlingAxes.png")));
        Assert.That(skill.Kind, Is.EqualTo(root ? SkillKind.Active : SkillKind.Upgrade));
        Assert.That(skill.Active != null, Is.EqualTo(root));
        Assert.That(skill.ParentId, Is.EqualTo(root ? default(ContentId) : _ranks[rank - 2].Id));
        Assert.That(skill.Effects.Count, Is.EqualTo(root ? 0 : 1));
        Assert.That(skill.HasPact, Is.False);

        using var serialized = new SerializedObject(definition);
        Assert.That(serialized.FindProperty("_parent").objectReferenceValue,
            Is.EqualTo(root ? null : _definitions[rank - 2]));
        Assert.That(serialized.FindProperty("_trigger").arraySize, Is.EqualTo(root ? 1 : 0));
        Assert.That(serialized.FindProperty("_onCast").arraySize, Is.EqualTo(root ? 1 : 0));
        Assert.That(serialized.FindProperty("_pactEffects").arraySize, Is.Zero);
        var effects = serialized.FindProperty(root ? "_onCast" : "_effects");
        Object effect = effects.GetArrayElementAtIndex(0).objectReferenceValue;
        Assert.That(effect, Is.TypeOf(effectType));
        Assert.That(AssetDatabase.IsSubAsset(effect), Is.True);
        Assert.That(AssetDatabase.LoadAllAssetsAtPath(_paths[rank - 1]), Is.EquivalentTo(new[] { definition, effect }));
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void LocalizedTriggerAndDamage_UseDifferentRadii(string locale)
    {
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        Assert.That(localizer.Locale, Is.EqualTo(locale));
        TriggerClause clause = _ranks[0].Active.Trigger.Clauses.Single();
        LocKey trigger = TriggerText.KeyFor(clause.Field, clause.Comparison);
        Assert.That(trigger, Is.EqualTo(new LocKey("trigger.eligibleEnemiesWithin2_5m.atLeast")));
        Assert.That(localizer.Has(trigger), Is.True);
        Assert.That(localizer.Get(trigger), Does.Contain("2.5 m").And.Not.Contain("2 m"));
        foreach (SkillSpec skill in _ranks)
        {
            Assert.That(localizer.Has(skill.NameKey), Is.True, skill.NameKey.Key);
            Assert.That(localizer.Get(skill.NameKey), Is.Not.Empty);
            Assert.That(localizer.Has(skill.DescriptionKey), Is.True, skill.DescriptionKey.Key);
            Assert.That(localizer.Get(skill.DescriptionKey), Does.Contain("2 m").And.Contain("2.5 m"));
        }
    }

    [Test]
    public void Auto_StaysReadyAtOneAndCastsTheSpinAtTwoNearbyEnemies()
    {
        SkillSpec root = _ranks[0];
        TriggerSpec trigger = root.Active.Trigger;
        TriggerClause clause = trigger.Clauses.Single();
        Assert.That(clause.Field, Is.EqualTo(TriggerField.EligibleEnemiesWithin2_5m));
        Assert.That(clause.Comparison, Is.EqualTo(TriggerComparison.AtLeast));
        Assert.That(clause.Threshold, Is.EqualTo(2f));
        Assert.That(root.Active.Cooldown, Is.EqualTo(12f));
        Assert.That(root.Active.OnCast.Single(), Is.TypeOf<WhirlingAxes>());
        var spin = (WhirlingAxes)root.Active.OnCast[0];
        Assert.That(spin.SpinSeconds, Is.EqualTo(1.5f));
        Assert.That(spin.DamageOfWeapon, Is.EqualTo(0.8f));
        Assert.That(spin.Radius, Is.EqualTo(2f));
        Assert.That(spin.PushRadius, Is.EqualTo(2.5f));

        var board = new CombatBlackboard { EligibleEnemiesInAxeRange = 3, EligibleEnemiesWithin2_5m = 1 };
        var effects = new EffectRegistry();
        var casts = new RecordingCast();
        effects.Register<WhirlingAxes>(casts);
        var runner = new SkillRunner(effects, board, new RecordingEvents());
        runner.Add(root);
        Assert.That(runner.IsAuto(root.Id), Is.True);
        Assert.That(trigger.IsMet(board), Is.False);
        runner.Tick(1f, 1f);
        Assert.That(runner.IsReady(0), Is.True);
        Assert.That(casts.Last, Is.Null);

        board.EligibleEnemiesWithin2_5m = 2;
        Assert.That(trigger.IsMet(board), Is.True);
        runner.Tick(1f, 2f);
        Assert.That(casts.Last, Is.SameAs(spin));
        Assert.That(runner.IsReady(0), Is.False);
    }

    [Test]
    public void Upgrades_KeepOneManualSkillAndPreserveTheRunningCooldown()
    {
        var hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var combat = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var effects = new EffectRegistry();
        var runner = new SkillRunner(effects, combat.Blackboard, events);
        effects.Register<WhirlingAxes>(new RecordingCast());
        effects.Register<ModifyStat>(new ModifyStatHandler(stats));
        effects.Register<ModifySkillCooldown>(new ModifySkillCooldownHandler(runner));
        SkillSpec root = _ranks[0];
        runner.Add(root);
        runner.SetAutoCast(root.Id, false);
        AssertRank(3, 12f);

        var hit = (ModifyStat)_ranks[1].Effects.Single();
        Assert.That((hit.Target, hit.Stat, hit.Kind, hit.Value),
            Is.EqualTo((StatTarget.Player, PlayerStat.WhirlingAxesExtraHits, ModifierKind.Flat, 1f)));
        effects.Apply(hit, _ranks[1]);
        AssertRank(4, 12f);

        Assert.That(runner.CastSlot(0, 0f), Is.True);
        var cooldown = (ModifySkillCooldown)_ranks[2].Effects.Single();
        Assert.That(cooldown.SkillId, Is.EqualTo(root.Id));
        Assert.That(cooldown.Kind, Is.EqualTo(ModifierKind.PercentMult));
        effects.Apply(cooldown, _ranks[2]);
        AssertRank(4, 9f);
        Assert.That(runner.CastSlot(0, 11.99f), Is.False);
        Assert.That(runner.CastSlot(0, 12f), Is.True);
        Assert.That(runner.CastSlot(0, 20.99f), Is.False);
        Assert.That(runner.CastSlot(0, 21f), Is.True);

        void AssertRank(int hits, float seconds)
        {
            Assert.That(WhirlingAxes.BaseHits + stats.WhirlingAxesExtraHits.Value, Is.EqualTo(hits));
            Assert.That(runner.Count, Is.EqualTo(1));
            Assert.That(runner.IdAt(0), Is.EqualTo(root.Id));
            Assert.That(runner.SlotAt(0), Is.EqualTo(root.Id));
            Assert.That(runner.EffectiveCooldownOf(0), Is.EqualTo(seconds));
        }
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }

    private sealed class RecordingCast : IEffectHandler<WhirlingAxes>
    {
        public WhirlingAxes Last { get; private set; }
        public void Apply(WhirlingAxes effect, object source) => Last = effect;
        public void Remove(WhirlingAxes effect, object source) { }
    }
}
