using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG6Tests : BondPreview
{
    [Test]
    public void OnlyTheFixtureRegistersSixDistinctSpritesAndTwentyRankKeys()
    {
        using var live = Boot();
        Assert.That(live.Resolve<ContentCatalog>().TryGetPath(_path.Id, out _), Is.False);
        Assert.That(_asset.Look, Is.SameAs(Load<PathLook>("Data/Paths/SoulBondLook.asset")));
        Assert.That(_asset.Look.HasAxeEdge, Is.False);
        Assert.That(_asset.Look.PetMaterials, Is.Empty);
        Assert.That(_asset.Look.Props, Is.Empty);
        Assert.That(_asset.Skills.Count, Is.EqualTo(6));
        Assert.That(_asset.Skills.Sum(s => s.Ranks.Count), Is.EqualTo(20));
        Assert.That(_asset.Skills.Select(s => s.Ranks[0].Icon).Distinct().Count(), Is.EqualTo(6));
        var en = Load<LocalizationTable>("Data/Localisation/English.asset").ToDictionary();
        var ps = Load<LocalizationTable>("Data/Localisation/Pseudo.asset").ToDictionary();
        Check(_path.NameKey);
        Check(_path.DescriptionKey);
        foreach (var group in _asset.Skills)
        {
            Sprite icon = group.Ranks[0].Icon;
            Assert.That(icon, Is.Not.Null);
            string file = AssetDatabase.GetAssetPath(icon);
            Assert.That(file, Does.StartWith("Assets/_Project/Art/UI/SoulBond/Icon_"));
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.mipmapEnabled || importer.isReadable, Is.False);
            Assert.That(icon.rect.size, Is.EqualTo(Vector2.one * 256));
            foreach (var definition in group.Ranks)
            {
                var spec = _catalog.Skill(new ContentId(definition.Id));
                Assert.That(_icons.For(spec.Id), Is.SameAs(icon));
                Assert.That(live.Resolve<SkillIconBook>().For(spec.Id), Is.Null);
                Check(spec.NameKey);
                Check(spec.DescriptionKey);
                if (spec.Active != null)
                    Check(TriggerText.KeyFor(spec.Active.Trigger.Clauses.Single()));
            }
        }

        void Check(LocKey key)
        {
            Assert.That(en[key], Is.Not.Empty);
            Assert.That(ps[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(en[key])));
        }
    }

    [TestCase(1280, false)]
    [TestCase(1920, true)]
    [TestCase(1920, false)]
    [TestCase(1280, true)]
    public void PreviewLeavesBothOlderCardsInPlaceAndCannotSpend(int width, bool pseudo)
    {
        if (pseudo)
            _text.SetLocale(LocalisationSweepTests.PseudoLocale);
        using var live = Boot();
        var old = Tree(live, Load<CharacterDefinition>("Data/Characters/Beastmaster.asset"), 10, width);
        var first = Bounds(old.Card(0));
        var second = Bounds(old.Card(1));
        string[] names = { old.CardText(0), old.CardText(1) };
        Assert.That(old.Card(2).interactable, Is.False);
        Object.DestroyImmediate(_screen);
        var cards = Tree(_boot, _hero, 10, width);
        Assert.That(new[] { cards.CardText(0), cards.CardText(1) }, Is.EqualTo(names));
        Assert.That(Bounds(cards.Card(0)), Is.EqualTo(first));
        Assert.That(Bounds(cards.Card(1)), Is.EqualTo(second));
        Assert.That(Bounds(cards.Card(2)).yMax, Is.LessThan(second.yMin));
        ShowThird(cards);
        cards.Card(2).onClick.Invoke();
        Assert.That(cards.CardText(2), Is.EqualTo(_text.Get(_path.NameKey)));
        var icons = cards.Card(2).transform.Find("SkillStrip").GetComponentsInChildren<Image>();
        Assert.That(icons.Select(i => i.sprite), Is.EqualTo(_asset.Skills.Select(s => s.Ranks[0].Icon)));
        Assert.That(cards.ChooseEnabled, Is.False);
        cards.Confirm();
        foreach (var skill in _path.Skills)
        {
            var cell = Cell(skill);
            Assert.That(cell.State, Is.EqualTo(NodeState.Locked));
            Assert.That(cell.RankCount, Is.EqualTo(skill.Ranks.TierCount));
            Assert.That(cell.IsTakeable, Is.False);
            Tap(cell, "_button");
            Assert.That(Detail.LearnInteractable, Is.False);
            Tap(Detail, "_learn");
        }
        Assert.That(_run.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(_run.SkillPoints, Is.EqualTo(9));
        Scroll(Cell(_path.Skills.First()), 0);
        Tap(Cell(_path.Skills.First()), "_button");
        Capture(width, pseudo ? "pseudo" : "preview");
    }

    [TestCase(11)]
    [TestCase(13)]
    [TestCase(14)]
    [TestCase(16)]
    [TestCase(17)]
    [TestCase(19)]
    [TestCase(20)]
    public void LevelGatesMatchTheNodeAndTheDetail(int level)
    {
        Choose(level, 1280);
        foreach (var skill in _path.Skills)
        {
            var cell = Cell(skill);
            bool open = level >= skill.UnlockLevel;
            Tap(cell, "_button");
            Assert.That(cell.IsTakeable, Is.EqualTo(open));
            Assert.That(Detail.LearnInteractable, Is.EqualTo(open));
            if (!open)
                Assert.That(Detail.LearnText, Is.EqualTo(_text.Format(new LocKey("ui.tree.unlocks-at"), skill.UnlockLevel)));
        }
    }

    [TestCase(1280)]
    [TestCase(1920)]
    public void AllTwentyPurchasesShowNextAndKeepThreeIndependentToggles(int width)
    {
        Choose(30, width);
        int points = 29;
        foreach (var skill in _path.Skills)
        {
            var cell = Cell(skill);
            Tap(cell, "_button");
            var branch = skill.Ranks;
            for (int tier = 1; tier <= branch.TierCount; tier++)
            {
                var next = _catalog.Skill(branch.Tier(tier)[0]);
                Assert.That(Detail.DescriptionText, Does.Contain(_text.Get(next.DescriptionKey)));
                Assert.That(Detail.DescriptionText, Does.Contain(_text.Get(new LocKey("ui.tree.next"))));
                Assert.That(Detail.LearnInteractable, Is.True);
                Tap(Detail, "_learn");
                Assert.That(_run.SkillPoints, Is.EqualTo(--points));
                Assert.That(_run.State.TakenNodeIds, Does.Contain(next.Id));
                Assert.That(cell.FilledPips, Is.EqualTo(tier));
                Assert.That(Detail.LevelText, Is.EqualTo(_text.Format(new LocKey("ui.tree.path.rank"), tier, branch.TierCount)));
                Assert.That(Detail.DescriptionText, Does.Contain(_text.Get(next.DescriptionKey)));
                if (skill.UnlockLevel == 20 && tier == 2)
                {
                    Scroll(cell, 1);
                    var description = Field<TMP_Text>(Detail, "_description");
                    var viewport = Scroll(description, 0);
                    var upgrade = _catalog.Skill(branch.Tier(tier + 1)[0]);
                    string body = description.text.Substring(description.text.IndexOf('\n') + 1);
                    Assert.That(body, Does.Contain(_text.Get(upgrade.DescriptionKey)));
                    float needed = description.GetPreferredValues(body, description.rectTransform.rect.width, Mathf.Infinity).y;
                    Assert.That(viewport.rect.height, Is.GreaterThanOrEqualTo(needed));
                    Capture(width, "upgrade");
                }
            }
            Assert.That(Detail.LearnInteractable, Is.False);
            Assert.That(Detail.DescriptionText, Does.Not.Contain(_text.Get(new LocKey("ui.tree.next"))));
        }
        Assert.That(_run.State.TakenNodeCount, Is.EqualTo(20));
        Scroll(Cell(_path.Skills.Last()), 1);
        Capture(width, "max");
        Object.DestroyImmediate(_screen);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/Skills.prefab"));
        var presenter = _screen.GetComponent<SkillsPresenter>();
        presenter.Construct(_run, _run, _hub, _catalog, _text, _icons);
        typeof(SkillsPresenter).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);
        presenter.Open();
        var rows = _screen.GetComponentsInChildren<SkillRow>().Where(row => row.IsShown).ToArray();
        Assert.That(rows.Length, Is.EqualTo(3));
        foreach (var row in rows)
        {
            Assert.That(_path.TryLocate(row.SkillId, out int index, out _), Is.True);
            var active = _catalog.Skill(row.SkillId).Active;
            int total = _path.Skills[index].Ranks.TierCount;
            Assert.That(Field<TMP_Text>(row, "_name").text, Does.Contain(_text.Format(new LocKey("ui.tree.path.rank"), total, total)));
            Assert.That(Field<TMP_Text>(row, "_trigger").text, Is.EqualTo(_text.Get(TriggerText.KeyFor(active.Trigger.Clauses.Single()))));
            Assert.That(Field<Image>(row, "_icon").sprite, Is.SameAs(_icons.For(row.SkillId)));
            var toggle = Field<Toggle>(row, "_autoManual");
            Assert.That(toggle.isOn, Is.True);
            toggle.isOn = false;
            Assert.That(_run.State.IsAutoCast(row.SkillId), Is.False);
        }
        Assert.That(_run.State.ManualSlotCount, Is.EqualTo(3));
        Object.DestroyImmediate(_screen);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab"));
        var arc = _screen.GetComponentInChildren<SkillArc>(true);
        arc.Construct(_run, _catalog, _icons, _boot.Resolve<CharacterLookBook>(),
            new SkillArcInput(_run, _run), _text);
        foreach (var skill in _path.Skills)
        {
            var id = skill.Ranks.Tier(1)[0];
            var button = arc.Actives.Concat(arc.Passives).Single(b => b.Id == id);
            Assert.That(button.AutoBadge || button.IsLocked, Is.False);
            Assert.That(Field<Image>(button, "_icon").sprite, Is.SameAs(_icons.For(id)));
        }
    }
}
