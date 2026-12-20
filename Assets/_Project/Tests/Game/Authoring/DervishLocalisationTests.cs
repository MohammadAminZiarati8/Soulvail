using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

public sealed class DervishLocalisationTests
{
    [TestCase("skill.dervish.crosswind.description", "two", "150%", "8 s")]
    [TestCase("skill.dervish.crosswind-2.description", "1.5 m", "2.5 m", "200%", "8 s")]
    [TestCase("skill.dervish.crosswind-3.description", "centre", "200%", "8 s", "6 s")]
    [TestCase("skill.dervish.flow.description", "4", "5")]
    [TestCase("skill.dervish.flow-2.description", "4", "3")]
    [TestCase("skill.dervish.flow-3.description", "4 m", "100%", "1.5 m")]
    [TestCase("skill.dervish.wind.description", "10%", "Wind Glide")]
    [TestCase("skill.dervish.wind-2.description", "2 s", "1.5 s")]
    [TestCase("skill.dervish.wind-3.description", "15%", "2 s", "replaces")]
    [TestCase("character.dervish.space.name", "Wind Glide")]
    [TestCase("trigger.groupOrBoss", "{0}+", "targetable boss")]
    [TestCase("ui.skills.cooldown", "{0:0.0}")]
    [TestCase("ui.tree.path.rank", "{0:0}", "{1:0}")]
    public void BothTables_ContainThePurchaseAndControlText(string key, params string[] parts)
    {
        var id = new LocKey(key);
        string english = Load<LocalizationTable>("Data/Localisation/English.asset").ToDictionary()[id];
        string pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset").ToDictionary()[id];
        foreach (string part in parts)
            Assert.That(english, Does.Contain(part));
        Assert.That(pseudo, Is.EqualTo(LocalisationSweepTests.Pseudolocalise(english)));
    }

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void AutoCondition_FormatsTheAuthoredThresholdExactlyOnce(string locale)
    {
        var table = Load<LocalizationTable>($"Data/Localisation/{locale}.asset");
        var english = Load<LocalizationTable>("Data/Localisation/English.asset");
        var text = new TableLocalizer(new[] { english, table }.Distinct().ToArray(), table.Locale);
        var clause = Load<SkillDefinition>("Data/Skills/Dervish/Crosswind.asset").ToSpec().Active.Trigger.Clauses.Single();
        string condition = text.Format(new LocKey("trigger.groupOrBoss"), (int)clause.Threshold);
        Assert.That(condition, Does.Contain("3+").And.Not.Contain("{"));
        Assert.That(condition.Count(c => c == '3'), Is.EqualTo(1));
    }
}
