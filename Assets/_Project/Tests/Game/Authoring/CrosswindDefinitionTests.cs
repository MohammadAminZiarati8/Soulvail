using System;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Authoring;

[TestFixture]
public sealed class CrosswindDefinitionTests
{
    [Test]
    public void TheThreeDefinitionsSupplyOneCastAndTwoCumulativeUpgrades()
    {
        var definition = ScriptableObject.CreateInstance<CrosswindDefinition>();
        try
        {
            Assert.That(definition.ToEffect(), Is.TypeOf<Crosswind>());
            JsonUtility.FromJsonOverwrite("{\"_rank\":2}", definition);
            var second = (CrosswindUpgrade)definition.ToEffect();
            Assert.That((second.DamageBonus, second.HalfWidthBonus, second.Centre), Is.EqualTo((0.5f, 0.5f, false)));
            JsonUtility.FromJsonOverwrite("{\"_rank\":3}", definition);
            Assert.That(((CrosswindUpgrade)definition.ToEffect()).Centre, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(definition);
        }
    }

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void SkillRowFormatsTheAuthoredGroupThresholdOnce(string locale)
    {
        var field = JsonUtility.FromJson<TriggerClauseField>("{\"_groupOrBoss\":true,\"_threshold\":4}");
        var clause = field.ToClause();
        var key = TriggerText.KeyFor(clause);
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        string original = english.ToDictionary()[key];
        Assert.That(pseudo.ToDictionary()[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(original)));
        var text = locale == "English" ? new TableLocalizer(english)
            : new TableLocalizer(new[] { english, pseudo }, pseudo.Locale);
        var spec = new SkillSpec(new ContentId("skill.dervish.crosswind"), key, key, SkillKind.Active,
            Array.Empty<IEffect>(), new ActiveSpec(8f, new TriggerSpec(new[] { clause }), new IEffect[] { new Crosswind() }));
        var go = new GameObject("Crosswind", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(SkillRow));
        try
        {
            var row = go.GetComponent<SkillRow>();
            var label = go.GetComponent<TextMeshProUGUI>();
            typeof(SkillRow).GetField("_trigger", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(row, label);
            row.Show(spec, 8f, true, -1, text, (_, _) => { });
            Assert.That(label.text, Is.EqualTo(text.Format(key, 4)).And.Contains("4+"));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
