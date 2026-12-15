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

public sealed class HurlAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private const string HurlId = "skill.axe-master.hurl";
    private readonly string[] _paths =
    {
        Folder + "Hurl.asset", Folder + "Hurl2.asset", Folder + "Hurl3.asset", Folder + "Hurl4.asset",
    };
    private readonly SkillSpec[] _ranks = new SkillSpec[4];

    [OneTimeSetUp]
    public void ReimportRanks()
    {
        foreach (string path in _paths)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        for (int i = 0; i < _paths.Length; i++)
        {
            _ranks[i] = Load<SkillDefinition>(_paths[i]).ToSpec();
        }
    }

    [Test]
    public void Ranks_LinkToPreviousAssetWithOneLocalEffectAndOneActive()
    {
        SkillDefinition parent = null;
        var icon = Load<Sprite>(Root + "Art/UI/Icons/Icon_Hurl.png");
        for (int i = 0; i < _paths.Length; i++)
        {
            string path = _paths[i];
            var definition = Load<SkillDefinition>(path);
            SkillSpec skill = _ranks[i];
            bool root = i == 0;
            string id = root ? HurlId : $"{HurlId}-{i + 1}";
            Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
            Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
            Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
            Assert.That(definition.Icon, Is.EqualTo(icon), path);
            Assert.That(skill.Kind, Is.EqualTo(root ? SkillKind.Active : SkillKind.Upgrade), path);
            Assert.That(skill.Active != null, Is.EqualTo(root), path);
            Assert.That(skill.ParentId, Is.EqualTo(root ? default(ContentId) : _ranks[i - 1].Id), path);
            Assert.That(skill.Effects.Count, Is.EqualTo(root ? 0 : 1), path);
            Assert.That(skill.HasPact, Is.False, path);

            using var serialized = new SerializedObject(definition);
            Assert.That(serialized.FindProperty("_parent").objectReferenceValue, Is.EqualTo(parent), path);
            Assert.That(serialized.FindProperty("_trigger").arraySize, Is.EqualTo(root ? 1 : 0), path);
            Assert.That(serialized.FindProperty("_onCast").arraySize, Is.EqualTo(root ? 1 : 0), path);
            var effects = serialized.FindProperty(root ? "_onCast" : "_effects");
            Object effect = effects.GetArrayElementAtIndex(0).objectReferenceValue;
            Assert.That(effect, Is.InstanceOf<EffectDefinition>(), path);
            Assert.That(AssetDatabase.IsSubAsset(effect), Is.True, path);
            Assert.That(AssetDatabase.GetAssetPath(effect), Is.EqualTo(path));
            parent = definition;
        }
    }

    [Test]
    public void NamesDescriptionsAndAutoCondition_ResolveInBothLocales()
    {
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var clause = _ranks[0].Active.Trigger.Clauses[0];
        LocKey trigger = TriggerText.KeyFor(clause.Field, clause.Comparison);
        Assert.That(trigger, Is.EqualTo(new LocKey("trigger.eligibleEnemiesInAxeRange.atLeast")));
        var localizer = new TableLocalizer(new[] { english, pseudo }, english.Locale);
        foreach (string locale in new[] { english.Locale, LocalisationSweepTests.PseudoLocale })
        {
            localizer.SetLocale(locale);
            Assert.That(localizer.Locale, Is.EqualTo(locale));
            Assert.That(localizer.Has(trigger), Is.True);
            Assert.That(localizer.Get(trigger), Is.Not.Empty);
            foreach (SkillSpec skill in _ranks)
            {
                foreach (LocKey key in new[] { skill.NameKey, skill.DescriptionKey })
                {
                    Assert.That(localizer.Has(key), Is.True, key.Key);
                    Assert.That(localizer.Get(key), Is.Not.Empty, key.Key);
                }
            }
        }
    }

    [Test]
    public void Root_CastsOneGreatAxeAtThreeEligibleEnemiesInAxeRange()
    {
        ActiveSpec active = _ranks[0].Active;
        Assert.That(active.Cooldown, Is.EqualTo(10f));
        Assert.That(active.OnCast.Count, Is.EqualTo(1));
        Assert.That(active.OnCast[0], Is.TypeOf<Hurl>());
        var cast = (Hurl)active.OnCast[0];
        Assert.That(cast.TravelDistance, Is.EqualTo(10f));
        Assert.That(cast.SpinSeconds, Is.EqualTo(1.5f));
        Assert.That(Hurl.SpinHits, Is.EqualTo(4));
        Assert.That(cast.Radius, Is.EqualTo(2f));
        Assert.That(cast.DamageOfWeapon, Is.EqualTo(1f));

        TriggerSpec trigger = active.Trigger;
        Assert.That(trigger.Clauses.Count, Is.EqualTo(1));
        Assert.That(trigger.Clauses[0].Field, Is.EqualTo(TriggerField.EligibleEnemiesInAxeRange));
        Assert.That(trigger.Clauses[0].Comparison, Is.EqualTo(TriggerComparison.AtLeast));
        Assert.That(trigger.Clauses[0].Threshold, Is.EqualTo(3f));
        var board = new CombatBlackboard { EnemiesInAcquireRange = 4, EligibleEnemiesInAxeRange = 2 };
        Assert.That(trigger.IsMet(board), Is.False);
        board.EligibleEnemiesInAxeRange = 3;
        Assert.That(trigger.IsMet(board), Is.True);
    }

    [Test]
    public void Upgrades_AccumulateOnHurlAndPreserveTheRunningDeadline()
    {
        var hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var combat = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var registry = new EffectRegistry();
        var runner = new SkillRunner(registry, combat.Blackboard, events);
        registry.Register<Hurl>(new FreeCast());
        registry.Register<ModifyStat>(new ModifyStatHandler(stats));
        registry.Register<ModifySkillCooldown>(new ModifySkillCooldownHandler(runner));
        SkillSpec root = _ranks[0];
        var cast = (Hurl)root.Active.OnCast[0];
        runner.Add(root);
        AssertTotals(1f, 2f, 10f);
        registry.Apply(_ranks[1].Effects[0], _ranks[1]);
        AssertTotals(1.25f, 2f, 10f);
        registry.Apply(_ranks[2].Effects[0], _ranks[2]);
        AssertTotals(1.25f, 2.5f, 10f);

        Assert.That(runner.CastNow(root.Id, 0f), Is.True);
        runner.Tick(8f, 8f);
        registry.Apply(_ranks[3].Effects[0], _ranks[3]);
        AssertTotals(1.25f, 2.5f, 8f);
        Assert.That(runner.IsReady(0), Is.False);
        Assert.That(runner.CastNow(root.Id, 9.99f), Is.False);
        Assert.That(runner.CastNow(root.Id, 10f), Is.True);
        Assert.That(runner.CastNow(root.Id, 17.99f), Is.False);
        Assert.That(runner.CastNow(root.Id, 18f), Is.True);

        void AssertTotals(float damage, float radius, float cooldown)
        {
            Assert.That(cast.DamageOfWeapon * (1f + stats.HurlDamageBonus.Value), Is.EqualTo(damage));
            Assert.That(cast.Radius + stats.HurlRadiusBonus.Value, Is.EqualTo(radius));
            Assert.That(runner.EffectiveCooldownOf(0), Is.EqualTo(cooldown));
        }
    }

    [Test]
    public void Restore_RankFourWaitsForTheRootWhenReplayedFirst()
    {
        var registry = new EffectRegistry();
        var runner = new SkillRunner(registry, new CombatBlackboard(), new RecordingEvents());
        var handler = new ModifySkillCooldownHandler(runner);
        registry.Register<ModifySkillCooldown>(handler);
        var modifier = (ModifySkillCooldown)_ranks[3].Effects[0];
        Assert.That(modifier.SkillId, Is.EqualTo(new ContentId(HurlId)));
        Assert.That(modifier.Kind, Is.EqualTo(ModifierKind.PercentMult));
        registry.Apply(modifier, _ranks[3]);
        Assert.That(handler.PendingCount, Is.EqualTo(1));
        runner.Add(_ranks[0]);
        Assert.That(handler.PendingCount, Is.Zero);
        Assert.That(runner.EffectiveCooldownOf(0), Is.EqualTo(8f));
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }

    // Let SkillRunner start real cooldowns without needing a live enemy or flight simulation.
    private sealed class FreeCast : IEffectHandler<Hurl>
    {
        public void Apply(Hurl effect, object source) { }
        public void Remove(Hurl effect, object source) { }
    }
}
