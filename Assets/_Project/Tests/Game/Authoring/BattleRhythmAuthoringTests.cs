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
using VContainer;

namespace Soulvail.Tests.Game.Authoring;

public sealed class BattleRhythmAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private readonly string[] _paths =
    {
        Folder + "BattleRhythm.asset", Folder + "BattleRhythm2.asset", Folder + "BattleRhythm3.asset"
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

    [TestCase(1, "skill.axe-master.battle-rhythm", 3f)]
    [TestCase(2, "skill.axe-master.battle-rhythm-2", 1f)]
    [TestCase(3, "skill.axe-master.battle-rhythm-3", 1f)]
    public void Reimport_PreservesPassiveChainAndLocalCapEffect(int rank, string id, float increment)
    {
        SkillDefinition definition = _definitions[rank - 1];
        SkillSpec skill = _ranks[rank - 1];
        Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
        Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
        Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
        Assert.That(definition.Icon, Is.EqualTo(Load<Sprite>(Root + "Art/UI/Icons/Icon_BattleRhythm.png")));
        Assert.That(skill.Kind, Is.EqualTo(rank == 1 ? SkillKind.Passive : SkillKind.Upgrade));
        Assert.That(skill.ParentId, Is.EqualTo(rank == 1 ? default(ContentId) : _ranks[rank - 2].Id));
        Assert.That(skill.Active, Is.Null);
        Assert.That(skill.HasPact, Is.False);

        using var serialized = new SerializedObject(definition);
        Assert.That(serialized.FindProperty("_parent").objectReferenceValue,
            Is.EqualTo(rank == 1 ? null : _definitions[rank - 2]));
        Assert.That(serialized.FindProperty("_trigger").arraySize, Is.Zero);
        Assert.That(serialized.FindProperty("_onCast").arraySize, Is.Zero);
        Assert.That(serialized.FindProperty("_pactEffects").arraySize, Is.Zero);
        Assert.That(skill.Effects.Count, Is.EqualTo(1));
        Object effect = serialized.FindProperty("_effects").GetArrayElementAtIndex(0).objectReferenceValue;
        Assert.That(effect, Is.TypeOf<ModifyStatDefinition>());
        Assert.That(AssetDatabase.IsSubAsset(effect), Is.True);
        Assert.That(AssetDatabase.LoadAllAssetsAtPath(_paths[rank - 1]), Is.EquivalentTo(new[] { definition, effect }));
        Assert.That(skill.Effects[0], Is.TypeOf<ModifyStat>());
        var modifier = (ModifyStat)skill.Effects[0];
        Assert.That((modifier.Target, modifier.Stat, modifier.Kind, modifier.Value),
            Is.EqualTo((StatTarget.Player, PlayerStat.BattleRhythmMaxStacks, ModifierKind.Flat, increment)));
    }

    [Test]
    public void Level14Row_InstallsWithoutAddingAnActive()
    {
        using var boot = PackleaderPathTests.Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var hero = new ContentId("character.beastmaster");
        Assert.That(catalog.TryGetTreeFor(hero, out var tree), Is.True);
        var rules = new TreeRules(tree, catalog);
        int actives = rules.ActiveCount;

        // Supply just this row until the full path is installed in the character catalog.
        var ranks = new SkillBranchSpec(_ranks[0].NameKey, _ranks.Select(skill => new[] { skill.Id }).ToArray());
        var path = new PathSpec(new ContentId("path.axe-master"), hero, new LocKey("path.axe-master.name"),
            new LocKey("path.axe-master.description"), new[] { new PathSkillSpec(ranks, 14) });
        rules.InstallPath(path, new ContentCatalog(catalog.Characters, skills: _ranks));
        Assert.That(rules.ActiveCount, Is.EqualTo(actives));
        foreach (SkillSpec skill in _ranks)
        {
            Assert.That(rules.UnlockLevelOf(skill.Id), Is.EqualTo(14));
        }
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void RankText_ResolvesInTheSelectedTable(string locale)
    {
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        Assert.That(localizer.Locale, Is.EqualTo(locale));
        for (int i = 0; i < _ranks.Length; i++)
        {
            SkillSpec skill = _ranks[i];
            Assert.That(localizer.Has(skill.NameKey), Is.True, skill.NameKey.Key);
            Assert.That(localizer.Get(skill.NameKey), Is.Not.Empty);
            Assert.That(localizer.Has(skill.DescriptionKey), Is.True, skill.DescriptionKey.Key);
            Assert.That(localizer.Get(skill.DescriptionKey),
                Does.Contain("+5%").And.Contain("3 s").And.Contain($"+{(i + 3) * 5}%"));
        }
    }

    [TestCase(1, 3, 0.15f)]
    [TestCase(2, 4, 0.20f)]
    [TestCase(3, 5, 0.25f)]
    public void LearnedCap_RefreshesAndExpiresAsOneTemporaryBonus(int rank, int cap, float maximum)
    {
        var hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var combat = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var status = new StatusBoard();
        var rhythm = new BattleRhythm(stats, status);
        var handler = new ModifyStatHandler(stats);
        var rate = combat.Weapon.FireRate;
        float baseRate = rate.Value;
        Assert.That(stats.BattleRhythmMaxStacks.Value, Is.Zero);
        foreach (SkillSpec skill in _ranks.Take(rank))
        {
            handler.Apply((ModifyStat)skill.Effects.Single(), skill);
        }

        Assert.That(stats.BattleRhythmMaxStacks.Value, Is.EqualTo(cap));
        Assert.That(rate.Value, Is.EqualTo(baseRate));
        for (int i = 1; i <= cap; i++)
        {
            rhythm.OnAxeKill(0f);
            Assert.That(rhythm.Stacks, Is.EqualTo(i));
            Assert.That(rate.Value, Is.EqualTo(baseRate * (1f + 0.05f * i)).Within(1e-6f));
        }

        status.Tick(2f);
        rhythm.Tick(2f);
        Assert.That(rhythm.RemainingSeconds, Is.EqualTo(1f));
        rhythm.OnAxeKill(2f);
        Assert.That(rhythm.RemainingSeconds, Is.EqualTo(3f));
        status.Tick(2f);
        rhythm.Tick(4f);
        Assert.That(rhythm.Stacks, Is.EqualTo(cap));
        Assert.That(rate.Value, Is.EqualTo(baseRate * (1f + maximum)).Within(1e-6f));
        status.Tick(1f);
        rhythm.Tick(5f);
        Assert.That(rhythm.Stacks, Is.Zero);
        Assert.That(status.Count, Is.Zero);
        Assert.That(rate.Value, Is.EqualTo(baseRate));
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }
}
