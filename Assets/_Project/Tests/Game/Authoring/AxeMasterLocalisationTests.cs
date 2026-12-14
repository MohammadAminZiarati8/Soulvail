using System.Collections.Generic;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using UnityEditor;

namespace Soulvail.Tests.Game.Authoring;

public sealed class AxeMasterLocalisationTests
{
    private TableLocalizer _english;
    private TableLocalizer _pseudo;

    [OneTimeSetUp]
    public void LoadTables()
    {
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        Assert.That(english, Is.Not.Null);
        Assert.That(pseudo, Is.Not.Null);

        // ToDictionary rejects duplicate keys. Compare before English fallback can hide a missing row.
        Assert.That(pseudo.ToDictionary().Keys, Is.EquivalentTo(english.ToDictionary().Keys));
        _english = new TableLocalizer(english);
        _pseudo = new TableLocalizer(new[] { english, pseudo }, LocalisationSweepTests.PseudoLocale);
        Assert.That(_pseudo.Locale, Is.EqualTo(LocalisationSweepTests.PseudoLocale));
    }

    [Test]
    public void PathAndRoster_DescribeTheBasePairAndHound()
    {
        Assert.That(Label("path.axe-master.name"), Is.EqualTo("Axe Master"));
        Assert.That(Label("path.axe-master.description"), Does.Contain("axes"));
        Assert.That(Label("character.beastmaster.attack.name"), Is.EqualTo("Returning Axes"));
        Assert.That(Label("character.beastmaster.attack.description"),
            Does.Contain("still").And.Contain("both axes").And.Contain("4 s Mark").And.Contain("Hound"));
        Assert.That(Label("character.beastmaster.space.name"), Is.EqualTo("Wild Swap"));
        Assert.That(Label("character.beastmaster.space.description"),
            Does.Contain("Hound").And.Contain("50% rescue").And.Contain("Bond Barrier").And.Contain("15%"));
        Assert.That(Label("ui.classselect.locked.jungleApex"),
            Does.Contain("Apex").And.Contain("Jungle").And.Contain("30").And.Not.Contain("Shard"));
    }

    // Independent of the catalog, including the first rank's unsuffixed identity.
    [TestCase("long-arc", "Long Arc", 4)]
    [TestCase("hurl", "Hurl", 4)]
    [TestCase("splitter", "Splitter", 3)]
    [TestCase("battle-rhythm", "Battle Rhythm", 3)]
    [TestCase("whirling-axes", "Whirling Axes", 3)]
    [TestCase("axe-storm", "Axe Storm", 3)]
    public void EveryRank_HasItsOwnNameAndEffect(string slug, string name, int ranks)
    {
        var descriptions = new HashSet<string>();
        for (int rank = 1; rank <= ranks; rank++)
        {
            string id = "skill.axe-master." + slug + (rank == 1 ? "" : $"-{rank}");
            Assert.That(Label(id + ".name"), Is.EqualTo(rank == 1 ? name : $"{name} {rank}"), id);
            Assert.That(descriptions.Add(Label(id + ".description")), Is.True, id);
        }
    }

    [TestCase("long-arc", "9 m")]
    [TestCase("long-arc-2", "9 m", "0.3 s", "1.5 m", "once")]
    [TestCase("long-arc-3", "10 m", "0.3 s", "1.5 m", "once")]
    [TestCase("long-arc-4", "10 m", "0.5 s", "1.5 m", "twice")]
    [TestCase("hurl", "10 m", "1.5 s", "4 hits", "2 m", "1×", "return", "10 s")]
    [TestCase("hurl-2", "+25%", "2 m", "10 s")]
    [TestCase("hurl-3", "+25%", "2.5 m", "10 s")]
    [TestCase("hurl-4", "+25%", "2.5 m", "8 s")]
    [TestCase("splitter", "5th", "2×", "1 m")]
    [TestCase("splitter-2", "4th", "2×", "1 m")]
    [TestCase("splitter-3", "3rd", "2.5×", "1 m")]
    [TestCase("battle-rhythm", "+5%", "3 s", "3 stacks", "+15%")]
    [TestCase("battle-rhythm-2", "+5%", "3 s", "4 stacks", "+20%")]
    [TestCase("battle-rhythm-3", "+5%", "3 s", "5 stacks", "+25%")]
    [TestCase("whirling-axes", "full speed", "Regular throws pause", "1.5 s", "3 hits", "0.8×", "2 m", "2.5 m", "12 s")]
    [TestCase("whirling-axes-2", "Regular throws pause", "4 hits", "0.8×", "12 s")]
    [TestCase("whirling-axes-3", "Regular throws pause", "4 hits", "0.8×", "9 s")]
    [TestCase("axe-storm", "Double", "6 s", "30 s")]
    [TestCase("axe-storm-2", "Double", "8 s", "30 s")]
    [TestCase("axe-storm-3", "Double", "8 s", "+30%", "30 s")]
    public void RankDescription_ShowsThePurchase(string rank, params string[] effects)
    {
        string description = Label($"skill.axe-master.{rank}.description");
        foreach (string effect in effects)
        {
            Assert.That(description, Does.Contain(effect), rank);
        }
    }

    [Test]
    public void InspectionAndControls_HaveDistinctLabels()
    {
        var labels = new HashSet<string>();
        foreach (string key in new[]
        {
            "ui.tree.current", "ui.tree.next", "ui.tree.unlearned", "ui.tree.active", "ui.tree.passive",
            "ui.tree.locked", "ui.tree.preview", "ui.tree.learnable", "ui.tree.insufficient-points",
            "ui.tree.path.max", "ui.tree.learn", "ui.skills.auto", "ui.skills.manual"
        })
        {
            Assert.That(labels.Add(Label(key)), Is.True, key);
        }
        Assert.That(Label("ui.tree.cost"), Is.EqualTo("1 point"));
    }

    [TestCase("eligibleEnemiesInAxeRange", "Eligible enemies in axe range")]
    [TestCase("eligibleEnemiesWithin2_5m", "Eligible enemies within 2.5 m")]
    public void Comparisons_LeaveTheCountToSkillRow(string field, string subject)
    {
        Assert.That(Label($"trigger.{field}.below"), Is.EqualTo(subject + " below"));
        Assert.That(Label($"trigger.{field}.atLeast"), Is.EqualTo(subject + " at least"));
    }

    [Test]
    public void Formats_KeepArgumentOrderAndUnitsInBothLocales()
    {
        // Current rank, maximum rank. Gate level. Banked points. Shard price.
        CheckFormat("ui.tree.path.rank", "Rank {0:0}/{1:0}", 2, 4);
        CheckFormat("ui.tree.unlocks-at", "Lv {0:0}", 17);
        CheckFormat("ui.tree.points", "{0:0}", 5);
        CheckFormat("ui.classselect.locked.price", "{0} Soul Shards", 5000);

        // Rhythm takes stacks then seconds left. Storm takes seconds left. Skills shows total seconds.
        CheckFormat("ui.hud.battle-rhythm", "×{0:0}  {1:0.0} s", 3, 1.5f);
        CheckFormat("ui.hud.axe-storm", "{0:0.0} s", 7.5f);
        CheckFormat("ui.skills.cooldown", "{0:0.0} s", 8f);
    }

    private void CheckFormat(string id, string template, params object[] args)
    {
        var key = new LocKey(id);
        Assert.That(Row(key), Is.EqualTo(template), id);
        foreach (TableLocalizer locale in new[] { _english, _pseudo })
        {
            string expected = string.Format(locale.Culture, locale.Get(key), args);
            Assert.That(locale.Format(key, args), Is.EqualTo(expected), id);
            Assert.That(expected, Does.Not.Contain("{").And.Not.Contain("}"), id);
        }
    }

    private string Label(string id)
    {
        string label = Row(new LocKey(id));
        Assert.That(label, Does.Not.Contain("{").And.Not.Contain("}"), id);
        return label;
    }

    private string Row(LocKey key)
    {
        Assert.That(_english.Has(key) && _pseudo.Has(key), Is.True, key.Key);
        string text = _english.Get(key);
        Assert.That(string.IsNullOrWhiteSpace(text), Is.False, key.Key);
        Assert.That(text, Is.Not.EqualTo(key.Key));
        Assert.That(_pseudo.Get(key), Is.EqualTo(LocalisationSweepTests.Pseudolocalise(text)), key.Key);
        return text;
    }
}
