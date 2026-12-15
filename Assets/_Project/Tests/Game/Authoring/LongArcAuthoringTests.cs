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

public sealed class LongArcAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private static readonly string[] Ranks = { "LongArc", "LongArc2", "LongArc3", "LongArc4" };

    [Test]
    public void Ranks_FormOnePassiveChainWithLocalizedKeysAndTheLongArcIcon()
    {
        var icon = Load<Sprite>(Root + "Art/UI/Icons/Icon_LongArc.png");
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var localizer = new TableLocalizer(new[] { english, pseudo }, english.Locale);
        ContentId parent = default;

        for (int i = 0; i < Ranks.Length; i++)
        {
            var definition = Load<SkillDefinition>(Folder + Ranks[i] + ".asset");
            SkillSpec skill = definition.ToSpec();
            string id = i == 0 ? "skill.axe-master.long-arc" : $"skill.axe-master.long-arc-{i + 1}";
            Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
            Assert.That(skill.ParentId, Is.EqualTo(parent), id);
            Assert.That(skill.Kind, Is.EqualTo(i == 0 ? SkillKind.Passive : SkillKind.Upgrade), id);
            Assert.That(skill.Active, Is.Null, id);
            Assert.That(skill.HasPact, Is.False, id);
            Assert.That(definition.Icon == icon, Is.True, id);
            Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
            Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
            foreach (string locale in new[] { english.Locale, LocalisationSweepTests.PseudoLocale })
            {
                localizer.SetLocale(locale);
                Assert.That(localizer.Locale, Is.EqualTo(locale));
                foreach (LocKey key in new[] { skill.NameKey, skill.DescriptionKey })
                {
                    Assert.That(localizer.Has(key), Is.True, key.Key);
                    Assert.That(localizer.Get(key), Is.Not.Empty, key.Key);
                }
            }

            parent = skill.Id;
        }
    }

    [Test]
    public void Effects_ReplayFromBaseReachAfterReimport()
    {
        var expected = new[] { (9f, 0f, 0f), (9f, 0.3f, 1f), (10f, 0.3f, 1f), (10f, 0.5f, 2f) };
        var learned = LearnRanks();
        Assert.That(learned, Is.EqualTo(expected));

        foreach (string rank in Ranks)
        {
            AssetDatabase.ImportAsset(Folder + rank + ".asset",
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        Assert.That(LearnRanks(), Is.EqualTo(learned));
    }

    private static (float Reach, float Seconds, float Hits)[] LearnRanks()
    {
        CharacterSpec hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var combat = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var handler = new ModifyStatHandler(stats);
        var range = stats.Resolve(PlayerStat.WeaponRange);
        Assert.That(range.Value, Is.EqualTo(8f));

        var totals = new (float, float, float)[Ranks.Length];
        for (int i = 0; i < Ranks.Length; i++)
        {
            string path = Folder + Ranks[i] + ".asset";
            var definition = Load<SkillDefinition>(path);
            SkillSpec skill = definition.ToSpec();
            bool addsRange = i == 0 || i == 2;
            Assert.That(skill.Effects.Count, Is.EqualTo(addsRange ? 1 : 2), path);
            using var serialized = new SerializedObject(definition);
            SerializedProperty effects = serialized.FindProperty("_effects");
            for (int j = 0; j < skill.Effects.Count; j++)
            {
                Object asset = effects.GetArrayElementAtIndex(j).objectReferenceValue;
                Assert.That(asset, Is.TypeOf<ModifyStatDefinition>(), path);
                Assert.That(AssetDatabase.GetAssetPath(asset), Is.EqualTo(addsRange ? Folder + "LongArcRange.asset" : path));
                var modifier = (ModifyStat)skill.Effects[j];
                Assert.That(modifier.Target, Is.EqualTo(StatTarget.Player));
                Assert.That(modifier.Kind, Is.EqualTo(ModifierKind.Flat));
                handler.Apply(modifier, skill);
            }

            totals[i] = (range.Value, stats.LongArcHoverSeconds.Value, stats.LongArcHoverHits.Value);
        }

        return totals;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }
}
