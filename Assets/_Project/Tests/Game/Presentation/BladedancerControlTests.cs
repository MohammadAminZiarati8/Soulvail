using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Adapters;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Support;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

public sealed class BladedancerControlTests : DervishUiFixture
{
    private PathSpec Path => _catalog.Path(new ContentId("path.bladedancer"));

    [TestCase(10, "English")]
    [TestCase(11, "Pseudo")]
    [TestCase(14, "English")]
    [TestCase(17, "Pseudo")]
    [TestCase(30, "English")]
    [TestCase(30, "Pseudo")]
    public void PreviewGatesArtAndEveryRank(int level, string locale)
    {
        Start(locale, level);
        Click(_hud, "_starButton");
        var cards = Read<PathCardsView>(_tree, "_pathCards");
        cards.Card(0).onClick.Invoke();
        var icons = cards.Card(0).transform.Find("SkillStrip").GetComponentsInChildren<Image>();
        Assert.That(icons.Select(i => i.sprite).Distinct().Count(), Is.EqualTo(6));
        var card = _tree.GetComponentInChildren<TreeDetailCard>();
        var cells = _tree.GetComponentsInChildren<TreeNodeButton>().Where(c => c.IsShown).ToArray();
        Assert.That(cells, Has.Length.EqualTo(9));
        Assert.That(cards.ChooseEnabled, Is.EqualTo(level >= 11));
        for (int i = 0; i < Path.Skills.Count; i++)
        {
            var branch = Path.Skills[i].Ranks;
            var cell = cells.Single(c => c.Node == branch.Tier(1)[0]);
            var sprite = icons[i].sprite;
            Assert.That(sprite.name, Does.Not.Contain("Placeholder"));
            Assert.That(Read<Image>(cell, "_icon").sprite, Is.SameAs(sprite));
            for (int r = 1; r <= branch.TierCount; r++)
                Assert.That(_icons.For(branch.Tier(r)[0]), Is.SameAs(sprite));
            Click(cell, "_button");
            Assert.That(card.LearnInteractable, Is.False);
            Assert.That(cell.State, Is.EqualTo(NodeState.Locked));
        }

        cards.Confirm();
        Assert.That(_run.SkillPoints, Is.EqualTo(level - 1));
        Assert.That(_run.State.PathId, Is.EqualTo(level < 11 ? default : Path.Id));
        if (level < 11)
            return;
        foreach (var skill in Path.Skills)
        {
            var branch = skill.Ranks;
            var cell = cells.Single(c => c.Node == branch.Tier(1)[0]);
            Click(cell, "_button");
            Assert.That(card.LearnInteractable, Is.EqualTo(level >= skill.UnlockLevel));
            if (level != 30)
                continue;
            for (int rank = 0; rank <= branch.TierCount; rank++)
            {
                Assert.That(cell.FilledPips, Is.EqualTo(rank));
                Assert.That(card.LevelText, Is.EqualTo(_text.Format(new LocKey("ui.tree.path.rank"), rank, branch.TierCount)));
                string Description(int r) => _text.Get(_catalog.Skill(branch.Tier(r)[0]).DescriptionKey);
                if (rank > 0)
                    Assert.That(card.DescriptionText, Does.Contain(Description(rank)));
                if (rank < branch.TierCount)
                {
                    Assert.That(card.DescriptionText, Does.Contain(Description(rank + 1)));
                    Click(card, "_learn");
                }
            }
            Assert.That(card.LearnInteractable, Is.False);
        }
    }

    [TestCase("English", 568, -1)]
    [TestCase("Pseudo", 568, 1)]
    [TestCase("Pseudo", 480, -1)]
    public void NarrowLandscapeKeepsRanksReachableAndComparisonScrollable(string locale, int width, int side)
    {
        Start(locale, 30);
        var safe = (RectTransform)_tree.GetComponentInChildren<SafeAreaFitter>(true).transform;
        safe.sizeDelta = new Vector2(width, 320f);
        safe.anchoredPosition = Vector2.right * (side * 12f);
        Click(_hud, "_starButton");
        var cards = Read<PathCardsView>(_tree, "_pathCards");
        cards.Card(0).onClick.Invoke();
        var card = _tree.GetComponentInChildren<TreeDetailCard>();
        var cells = _tree.GetComponentsInChildren<TreeNodeButton>().Where(c => c.IsShown).ToArray();
        var rows = cells[0].GetComponentInParent<ScrollRect>();
        Canvas.ForceUpdateCanvases();
        Assert.That(rows.enabled, Is.True);
        Assert.That(rows.content.rect.height, Is.GreaterThan(rows.viewport.rect.height));
        foreach (var cell in cells)
        {
            var tile = (RectTransform)cell.transform;
            float overflow = rows.content.rect.height - rows.viewport.rect.height;
            rows.verticalNormalizedPosition = 1f - Mathf.Clamp01((-tile.anchoredPosition.y - rows.viewport.rect.height / 2f) / overflow);
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            tile.GetWorldCorners(corners);
            foreach (var point in corners)
            {
                var local = rows.viewport.InverseTransformPoint(point);
                Assert.That(local.y, Is.InRange(rows.viewport.rect.yMin - 0.1f, rows.viewport.rect.yMax + 0.1f), cell.name);
                Assert.That(local.x, Is.InRange(-0.1f, rows.viewport.rect.width + 0.1f), cell.name);
            }
            Assert.That(tile.rect.width, Is.GreaterThanOrEqualTo(48f));
        }

        cards.Confirm();
        var fan = cells.Single(c => c.Node == Path.Skills[1].Ranks.Tier(1)[0]);
        Click(fan, "_button");
        Click(card, "_learn");
        var description = Read<TMP_Text>(card, "_description");
        var scroll = description.GetComponentInParent<ScrollRect>();
        Assert.That(scroll.enabled, Is.True);
        Assert.That(scroll.viewport.rect.height, Is.GreaterThanOrEqualTo(48f));
        scroll.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
        Assert.That(scroll.content.anchoredPosition.y, Is.Positive);
        Assert.That(card.LearnInteractable, Is.True);
        Assert.That(Read<Button>(card, "_learn").GetComponent<RectTransform>().rect.height, Is.GreaterThanOrEqualTo(48f));
    }

    [TestCase(false, "English")]
    [TestCase(true, "Pseudo")]
    public void PauseAndMirroredHudFollowIdsAcrossPurchaseOrders(bool reverse, string locale)
    {
        Start(locale, 30);
        _catalog.TryGetTreeFor(_run.State.CharacterId, out var tree);
        var branches = new[] { tree.Branches[0], Path.Skills[1].Ranks, Path.Skills[3].Ranks, Path.Skills[5].Ranks };
        var order = reverse ? branches.Reverse().ToArray() : branches;
        if (!reverse)
            _run.TakeNode(Crosswind);
        _run.ChoosePath(Path.Id);
        foreach (var branch in order)
            for (int r = !reverse && branch == branches[0] ? 2 : 1; r <= branch.TierCount; r++)
                _run.TakeNode(branch.Tier(r)[0]);
        _arc.Refresh();
        var buttons = _arc.Actives;
        Assert.That(buttons.Select(b => b.Id), Is.EqualTo(branches.Select(b => b.Tier(1)[0])));
        Assert.That(_arc.Passives.Count, Is.EqualTo(5));
        Assert.That(Read<Image>(_glide, "_icon").sprite.name, Is.EqualTo("Icon_WindGlide"));
        var positions = buttons.Select(b => ((RectTransform)b.transform).anchoredPosition).ToArray();
        Write(_arc, "_leftHanded", true);
        _arc.Refresh();
        for (int i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            Assert.That(((RectTransform)button.transform).anchoredPosition, Is.EqualTo(new Vector2(-positions[i].x, positions[i].y)));
            Assert.That(button.AutoBadge, Is.True);
            Assert.That(Read<Image>(button, "_icon").sprite, Is.SameAs(_icons.For(button.Id)));
        }
        var list = Read<ScrollRect>(_skills, "_scroll");
        var safe = (RectTransform)list.transform.parent;
        float px = StickShaper.PixelsPerDp(Screen.dpi);
        safe.sizeDelta = new Vector2(440f, 240f) * px;
        safe.anchoredPosition = Vector2.right * (reverse ? 20f : -20f) * px;
        foreach (bool manual in new[] { true, false })
        {
            Click(_menu, "_icon");
            Click(_menu, "_skills");
            var rows = _skills.GetComponentsInChildren<SkillRow>();
            Assert.That(rows.Select(r => r.SkillId), Is.EqualTo(order.Select(b => b.Tier(1)[0])));
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                int rank = order[i].TierCount;
                Assert.That(Read<TMP_Text>(row, "_name").text, Does.Contain(_text.Format(new LocKey("ui.tree.path.rank"), rank, rank)));
                Assert.That(Read<Image>(row, "_icon").sprite, Is.SameAs(_icons.For(row.SkillId)));
                Assert.That(Read<TMP_Text>(row, "_cooldown").text,
                    Is.EqualTo(_text.Format(new LocKey("ui.skills.cooldown"), _run.State.SkillCooldownSeconds(i))));
                var clause = _catalog.Skill(row.SkillId).Active.Trigger.Clauses.Single();
                var key = TriggerText.KeyFor(clause);
                string trigger = Read<TMP_Text>(row, "_trigger").text;
                Assert.That(trigger, Does.Not.Contain("trigger.").And.Not.Contain("{"));
                Assert.That(trigger, Is.EqualTo(clause.IsGroupOrBoss
                    ? _text.Format(key, (int)clause.Threshold) : _text.Format(new LocKey("trigger.dancingBlades"), 4)));
                row.GetComponentInChildren<Toggle>().isOn = !manual;
                SkillsPresenterTests.AssertRowFits(row, px);
            }
            list.verticalNormalizedPosition = 0f;
            Canvas.ForceUpdateCanvases();
            Assert.That(list.content.anchoredPosition.y, Is.Positive);
            Click(_skills, "_close");
            Click(_menu, "_resume");
            _arc.Refresh();
            Assert.That(buttons.All(b => b.AutoBadge == !manual), Is.True);
        }
        AllocationAssert.None(_arc.Refresh, iterations: 1000);
    }

    [Test]
    public void HoldThenTapAndUpgradeDuringCooldown([Values(0, 1, 3, 5)] int index, [Values] bool auto)
    {
        Start("English", 30);
        _catalog.TryGetTreeFor(_run.State.CharacterId, out var tree);
        _run.ChoosePath(Path.Id);
        var branch = index == 0 ? tree.Branches[0] : Path.Skills[index].Ranks;
        var id = branch.Tier(1)[0];
        _run.TakeNode(id);
        _run.SetAutoCast(id, !auto);
        _arc.Refresh();
        var button = _arc.Actives.Single(b => b.Id == id);
        var events = new GameObject("Pointer", typeof(EventSystem));
        _instances.Add(events);
        var finger = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 3 };
        button.OnPointerDown(finger);
        button.StepHold(Time.unscaledTime + 0.5f);
        button.StepHold(Time.unscaledTime + 1f);
        button.OnPointerUp(finger);
        _input.Poll();
        Assert.That(_casts, Is.Empty);
        Assert.That(_run.State.IsAutoCast(id), Is.EqualTo(auto));
        button.OnPointerDown(finger);
        button.OnPointerUp(finger);
        _input.Poll();
        _arc.Refresh();
        Assert.That(_casts.Single().SkillId, Is.EqualTo(id));
        Assert.That(_casts.Single().WasAuto, Is.False);
        string seconds = button.Seconds;
        Assert.That(seconds, Is.Not.Empty);
        for (int r = 2; r <= branch.TierCount; r++)
            _run.TakeNode(branch.Tier(r)[0]);
        _arc.Refresh();
        Assert.That(button.Seconds, Is.EqualTo(seconds));
        Assert.That(button.AutoBadge, Is.EqualTo(auto));
        Assert.That(_run.State.MovementSkillCooldownFraction, Is.Zero);
    }
}
