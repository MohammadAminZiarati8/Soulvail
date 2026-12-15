using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

public sealed partial class TreeScreenTests
{
    [TestCase("English", 0, true)]
    [TestCase("Pseudo", 1, false)]
    public void RankedLandscape_LevelTenStarPreviewsStayLocked(string language, int device, bool cutoutLeft)
    {
        ILocalizer loc = PrepareRankedLandscape("Ranger", 10, 9, language, device, cutoutLeft);
        float time = _session.State.Time;
        Click(Field<Button>(_hud, "_starButton"));
        AssertRankedPause(PauseReason.Tree, time);

        var cards = Field<PathCardsView>(_screen, "_pathCards");
        var choose = Field<Button>(cards, "_choose");
        var learn = Field<Button>(Card(), "_learn");
        ContentId[] candidates = _session.State.PathCandidates.ToArray();
        Assert.That(candidates, Has.Length.EqualTo(3));
        AssertPathCards(cards, loc, DeviceScale(device), belowGate: true);

        foreach (int i in Enumerable.Range(0, candidates.Length))
        {
            Click(cards.Card(i));
            Assert.That(_screen.Selected, Is.EqualTo(default(ContentId)));
            Assert.That(Card().IsHint, Is.True);
            PathSpec path = _catalog.Path(candidates[i]);
            TreeNodeButton[] preview = Shown().Skip(3).ToArray();
            Assert.That(preview.Select(c => c.Node), Is.EqualTo(path.Skills.Select(s => s.Ranks.Tier(1)[0])));
            Assert.That(preview, Has.Length.EqualTo(6));
            Assert.That(preview.All(c => c.State == NodeState.Locked && !c.IsTakeable), Is.True);
            Tap(preview[0]);
            Assert.That(Card().LearnText, Is.EqualTo(RankedText(loc, "ui.tree.unlocks-at", 11)));
            Assert.That(Field<TMP_Text>(Card(), "_status").text, Is.EqualTo(RankedText(loc, "ui.tree.preview")));
            Assert.That(choose.interactable || learn.interactable, Is.False);
            choose.onClick.Invoke();
            learn.onClick.Invoke();
            AssertRankedPause(PauseReason.Tree, time);
        }

        Press(InputSystem.AddDevice<Keyboard>().escapeKey);
        AssertTreeReleased();
        AssertRankedOwnership(default, 9);
        Click(Field<Button>(_hud, "_starButton"));
        Assert.That(Shown(), Has.Length.EqualTo(3));
        Assert.That(Card().IsHint, Is.True);
        Assert.That(choose.interactable, Is.False);
        Click(Field<Button>(_screen, "_close"));
        AssertTreeReleased();
    }

    [TestCase("English", 1, true)]
    [TestCase("Pseudo", 0, false)]
    public void RankedLandscape_ZeroPointsCanCommitWithIncompleteBase(string language, int device, bool cutoutLeft)
    {
        ILocalizer loc = PrepareRankedLandscape("Ranger", 11, 0, language, device, cutoutLeft);
        Click(Field<Button>(_hud, "_starButton"));
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        var choose = Field<Button>(cards, "_choose");
        TreeNodeButton[] baseRow = Shown();
        Assert.That(baseRow.Select(c => c.Node), Is.EqualTo(_tree.Branches.Select(b => b.Tier(1)[0])));
        Assert.That(baseRow.All(c => c.RankCount == 3 && c.FilledPips == 0), Is.True);

        PathSpec path = _catalog.Path(_session.State.PathCandidates[1]);
        Click(cards.Card(1));
        Assert.That(choose.interactable, Is.True);
        Click(choose);
        AssertRankedOwnership(path.Id, 0);
        AssertCommittedHeading(cards, path, loc);
        Assert.That(Shown().Take(3), Is.EqualTo(baseRow));
        Tap(Shown()[3]);
        Assert.That(Field<TMP_Text>(Card(), "_status").text, Is.EqualTo(RankedText(loc, "ui.tree.insufficient-points")));
        Field<Button>(Card(), "_learn").onClick.Invoke();
        cards.Card(0).onClick.Invoke();
        choose.onClick.Invoke();

        TapClose();
        TapStar();
        AssertCommittedHeading(cards, path, loc);
        AssertRankedOwnership(path.Id, 0);
        Assert.That(Shown().Skip(3).Select(c => c.Node), Is.EqualTo(path.Skills.Select(s => s.Ranks.Tier(1)[0])));
        Assert.That(Card().IsHint, Is.True);
        TapClose();
        AssertTreeReleased();
    }

    [TestCase("English", 0, true)]
    [TestCase("Pseudo", 0, false)]
    [TestCase("English", 1, false)]
    [TestCase("Pseudo", 1, true)]
    [TestCase("English", 2, true)]
    [TestCase("Pseudo", 2, false)]
    public void RankedLandscape_PackleaderComparisonAndPurchaseThroughPause(string language, int device, bool cutoutLeft)
    {
        ILocalizer loc = PrepareRankedLandscape("Beastmaster", 11, 4, language, device, cutoutLeft);
        var menu = Spawn("Assets/_Project/Prefabs/UI/Pause.prefab").GetComponent<PausePresenter>();
        menu.Construct(_session, _pause, _hub, new SceneLoader(), loc);
        SetField(menu, "_treeScreen", _screen);
        var viewTree = Field<Button>(menu, "_viewTree");
        var keyboard = InputSystem.AddDevice<Keyboard>();
        float time = _session.State.Time;
        Click(Field<Button>(menu, "_icon"));
        AssertRankedPause(PauseReason.Menu, time);
        Assert.That(menu.IsOpen && viewTree.IsInteractable(), Is.True);
        Click(viewTree);
        AssertRankedPause(PauseReason.Tree, time);
        Assert.That(viewTree.IsInteractable(), Is.False);

        var cards = Field<PathCardsView>(_screen, "_pathCards");
        var block = Field<TreeBlockView>(_screen, "_block");
        var choose = Field<Button>(cards, "_choose");
        var learn = Field<Button>(Card(), "_learn");
        float px = DeviceScale(device);
        AssertRankedFrame(block, px);
        AssertPathCards(cards, loc, px, belowGate: false);
        ContentId[] candidates = _session.State.PathCandidates.ToArray();
        int packleader = System.Array.IndexOf(candidates, new ContentId("path.packleader"));
        Assert.That(packleader, Is.GreaterThanOrEqualTo(0));
        PathSpec path = _catalog.Path(candidates[packleader]);
        AssertReachable(cards.Card(packleader), block, px);
        Click(cards.Card(packleader));
        AssertAction(choose, cards, px);
        Assert.That(choose.interactable, Is.True);
        Click(choose);
        AssertCommittedHeading(cards, path, loc);
        AssertRankedOwnership(path.Id, 4);
        AssertRankedRows(block, px);
        Assert.That(Shown().Skip(3).Sum(c => c.RankCount), Is.EqualTo(20));
        foreach (TreeNodeButton row in Shown())
            AssertRankPips(row, 0);

        PathSkillSpec gated = path.Skills.First(s => s.UnlockLevel > 11);
        var gatedCell = CellFor(gated.Ranks.Tier(1)[0]);
        AssertReachable(gatedCell, block, px);
        Tap(gatedCell);
        Assert.That(learn.interactable, Is.False);
        Assert.That(Card().LearnText, Is.EqualTo(RankedText(loc, "ui.tree.unlocks-at", gated.UnlockLevel)));
        Assert.That(Field<TMP_Text>(Card(), "_status").text, Is.EqualTo(RankedText(loc, "ui.tree.locked")));
        AssertComparisonLayout(px);
        learn.onClick.Invoke();
        AssertRankedOwnership(path.Id, 4);

        var howlId = new ContentId("skill.packleader.howl");
        SkillBranchSpec howl = path.Skills.Single(s => s.Ranks.Tier(1)[0] == howlId).Ranks;
        TreeNodeButton cell = CellFor(howlId);
        AssertReachable(cell, block, px);
        Tap(cell);
        var purchases = new List<ContentId>();
        int notifications = 0;
        using var taken = _hub.Subscribe<NodeTaken>(_ => notifications++);
        for (int rank = 0; rank <= howl.TierCount; rank++)
        {
            bool canLearn = rank < howl.TierCount;
            AssertRankComparison(loc, howl, rank);
            Assert.That(learn.IsInteractable(), Is.EqualTo(canLearn));
            AssertRankedOwnership(path.Id, 4 - rank, purchases.ToArray());
            AssertRankedPause(PauseReason.Tree, time);
            Assert.That(notifications, Is.EqualTo(rank));
            Assert.That(_screen.Selected, Is.EqualTo(howlId));
            AssertReachable(cell, block, px);
            AssertRankPips(cell, rank);
            AssertAction(learn, Card(), px);
            AssertComparisonLayout(px);
            if (canLearn)
            {
                purchases.Add(howl.Tier(rank + 1)[0]);
                Click(learn);
            }
            else
            {
                learn.onClick.Invoke();
            }
        }

        AssertRankedOwnership(path.Id, 0, purchases.ToArray());
        Assert.That(notifications, Is.EqualTo(howl.TierCount));
        TreeNodeButton other = CellFor(path.Skills.First(s => s.UnlockLevel == 11 && s.Ranks != howl).Ranks.Tier(1)[0]);
        AssertReachable(other, block, px);
        Tap(other);
        Assert.That(other.State, Is.EqualTo(NodeState.Available));
        Assert.That(Field<TMP_Text>(Card(), "_status").text, Is.EqualTo(RankedText(loc, "ui.tree.insufficient-points")));
        Assert.That(learn.IsInteractable(), Is.False);
        learn.onClick.Invoke();
        AssertRankedOwnership(path.Id, 0, purchases.ToArray());

        Press(keyboard.escapeKey);
        AssertTreeReleased(PauseReason.Menu);
        AssertRankedPause(PauseReason.Menu, time);
        Assert.That(menu.IsOpen && viewTree.IsInteractable(), Is.True);
        Click(viewTree);
        Assert.That(Card().IsHint, Is.True);
        AssertCommittedHeading(cards, path, loc);
        AssertRankPips(CellFor(howlId), howl.TierCount);
        Click(Field<Button>(_screen, "_close"));
        AssertTreeReleased(PauseReason.Menu);
        Click(Field<Button>(menu, "_resume"));
        AssertTreeReleased();
        Assert.That(notifications, Is.EqualTo(howl.TierCount));
    }

    private ILocalizer PrepareRankedLandscape(string hero, int level, int points, string language, int device, bool cutoutLeft)
    {
        OpenRanked(hero, level, points, language);
        TapClose();
        var loc = Field<ILocalizer>(_screen, "_localizer");
        if (language == "Pseudo")
            Assert.That(RankedText(loc, "ui.tree.path.choose"), Is.Not.EqualTo(RankedText(Shipped(), "ui.tree.path.choose")));
        BuildHud(loc);

        Vector2 pixels = RankedDevice(device).Pixels;
        float px = DeviceScale(device);
        float inset = 24f * px;
        PinSafeArea(pixels - new Vector2(inset, 0f), new Vector2((cutoutLeft ? 1f : -1f) * inset / 2f, 0f));
        // Spawn pins the canvas at one pixel per local unit, so px/dp is the layout conversion.
        Assert.That(_screen.GetComponent<Canvas>().scaleFactor, Is.EqualTo(1f));
        _screen.UsePixelsPerDp(px);
        return loc;
    }

    private static (Vector2 Pixels, float Dpi) RankedDevice(int device) =>
        device < Devices.Length ? Devices[device] : (new Vector2(2736f, 1620f), 480f);

    private static float DeviceScale(int device) => RankedDevice(device).Dpi / DpiPerDp;

    private static void Click(Button button)
    {
        Assert.That(button.IsActive() && button.IsInteractable(), Is.True, button.name);
        var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
        Assert.That(ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler), Is.True, button.name);
    }

    private void AssertRankedPause(PauseReason holder, float time)
    {
        Assert.That(_pause.Holder, Is.EqualTo(holder));
        Assert.That(Time.timeScale, Is.Zero);
        Assert.That(_session.State.Time, Is.EqualTo(time));
    }

    private void AssertTreeReleased(PauseReason? holder = null)
    {
        Assert.That(_screen.IsOpen, Is.False);
        Assert.That(Field<CanvasGroup>(_screen, "_root").blocksRaycasts, Is.False);
        Assert.That(_pause.Holder, Is.EqualTo(holder));
        Assert.That(Time.timeScale, Is.EqualTo(holder == null ? _restoreTimeScale : 0f));
    }

    private void AssertRankedOwnership(ContentId path, int points, params ContentId[] taken)
    {
        Assert.That(_session.State.PathId, Is.EqualTo(path));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(points));
        Assert.That(_session.State.TakenNodeIds, Is.EquivalentTo(taken));
        var loc = Field<ILocalizer>(_screen, "_localizer");
        Assert.That(Field<TMP_Text>(_screen, "_pointsLabel").text, Is.EqualTo(RankedText(loc, "ui.tree.points", points)));
    }

    private void AssertCommittedHeading(PathCardsView cards, PathSpec path, ILocalizer loc)
    {
        Assert.That(cards.gameObject.activeInHierarchy, Is.False);
        var block = Field<TreeBlockView>(_screen, "_block");
        Assert.That(Field<TMP_Text>(block, "_pathName").text, Is.EqualTo(RankedText(loc, path.NameKey.Key)));
        Assert.That(Field<TMP_Text>(block, "_pathDescription").text, Is.EqualTo(RankedText(loc, path.DescriptionKey.Key)));
    }

    private void AssertPathCards(PathCardsView cards, ILocalizer loc, float px, bool belowGate)
    {
        var block = Field<TreeBlockView>(_screen, "_block");
        var names = Field<TMP_Text[]>(cards, "_names");
        var descriptions = Field<TMP_Text[]>(cards, "_descriptions");
        var gates = Field<TMP_Text[]>(cards, "_gates");
        var choose = Field<Button>(cards, "_choose");
        Canvas.ForceUpdateCanvases();
        AssertAction(choose, cards, px);
        Assert.That(InSafeArea(choose).Overlaps(InSafeArea(cards.Card(0).GetComponentInParent<ScrollRect>().viewport)), Is.False);
        for (int i = 0; i < names.Length; i++)
        {
            Button slot = cards.Card(i);
            AssertReachable(slot, block, px);
            Assert.That(slot.targetGraphic.raycastTarget, Is.True);
        }
        // Scrolling moves the entire list, so compare all slot positions at the same offset.
        var slots = names.Select((_, i) => ($"Card {i}", InSafeArea(cards.Card(i)))).ToList();
        AssertDisjoint(slots, Safe().rect.size);
        Assert.That(slots.Select(slot => -slot.Item2.center.y), Is.Ordered);
        Assert.That(Field<TMP_Text>(cards, "_chooseLabel").text, Is.EqualTo(RankedText(loc, "ui.tree.path.choose")));

        ContentId[] candidates = _session.State.PathCandidates.ToArray();
        for (int i = 0; i < candidates.Length; i++)
        {
            Button slot = cards.Card(i);
            AssertReachable(slot, block, px);
            PathSpec path = _catalog.Path(candidates[i]);
            Assert.That(names[i].text, Is.EqualTo(RankedText(loc, path.NameKey.Key)));
            Assert.That(descriptions[i].text, Is.EqualTo(RankedText(loc, path.DescriptionKey.Key)));
            Assert.That(gates[i].text, Is.EqualTo(belowGate ? RankedText(loc, "ui.tree.unlocks-at", 11) : string.Empty));
            AssertLabelFits(names[i], px);
            AssertContained(InSafeArea(slot), names[i]);
            AssertLabelFits(descriptions[i], px);
            AssertContained(InSafeArea(slot), descriptions[i]);
            if (belowGate)
                AssertLabelFits(gates[i], px);
            Image[] icons = slot.transform.Find("SkillStrip").GetComponentsInChildren<Image>();
            Assert.That(icons, Has.Length.EqualTo(6));
            foreach (Image icon in icons)
            {
                AssertContained(InSafeArea(slot), icon);
                Assert.That(icon.sprite, Is.Not.Null);
                Assert.That(icon.raycastTarget, Is.False);
            }
        }
    }

    private void AssertRankComparison(ILocalizer loc, SkillBranchSpec skill, int rank)
    {
        TreeDetailCard card = Card();
        SkillSpec Tier(int n) => _catalog.Skill(skill.Tier(n)[0]);
        int max = skill.TierCount;
        string current = rank == 0 ? RankedText(loc, "ui.tree.unlearned") : RankedText(loc, Tier(rank).DescriptionKey.Key);
        string expected = $"{RankedText(loc, "ui.tree.current")}: {current}";
        if (rank < max)
            expected += $"\n{RankedText(loc, "ui.tree.next")}: {RankedText(loc, Tier(rank + 1).DescriptionKey.Key)}";
        Assert.That(card.DescriptionText, Is.EqualTo(expected));
        Assert.That(card.TitleText, Is.EqualTo(RankedText(loc, Tier(1).NameKey.Key)));
        Assert.That(card.LevelText, Is.EqualTo(RankedText(loc, "ui.tree.path.rank", rank, max)));
        Assert.That(Field<TMP_Text>(card, "_kind").text, Is.EqualTo(RankedText(loc, "ui.tree.active")));
        Assert.That(Field<TMP_Text>(card, "_status").text, Is.EqualTo(rank < max ? RankedText(loc, "ui.tree.learnable") : string.Empty));
        Assert.That(Field<TMP_Text>(card, "_costCount").text, Is.EqualTo(rank < max ? RankedText(loc, "ui.tree.cost") : string.Empty));
        Assert.That(card.LearnText, Is.EqualTo(RankedText(loc, rank < max ? "ui.tree.learn" : "ui.tree.path.max")));
    }

    private void AssertRankPips(TreeNodeButton cell, int filled)
    {
        Image[] pips = cell.GetComponentsInChildren<Image>().Where(i => i.name == "RankPip").ToArray();
        Assert.That(pips, Has.Length.EqualTo(cell.RankCount));
        Assert.That(pips.Count(pip => pip.color == Palette.Player), Is.EqualTo(filled));
        Assert.That(cell.FilledPips, Is.EqualTo(filled));
        AssertDisjoint(pips.Select((pip, i) => ($"Pip {i}", InSafeArea(pip))).ToList(), Safe().rect.size);
        foreach (Image pip in pips)
        {
            AssertContained(InSafeArea(cell), pip);
            Assert.That(pip.raycastTarget, Is.False);
        }
    }

    private void AssertRankedFrame(TreeBlockView block, float px)
    {
        Canvas.ForceUpdateCanvases();
        var close = Field<Button>(_screen, "_close");
        Component[] pieces = { Piece("_ribbon"), Piece("_pill"), close, block, Card() };
        foreach (Component piece in pieces)
            AssertContained(Safe().rect, piece);
        AssertDisjoint(pieces.Select(piece => (piece.name, InSafeArea(piece))).ToList(), Safe().rect.size);
        AssertAction(close, Safe(), px);
    }

    private void AssertAction(Button button, Component region, float px)
    {
        AssertContained(InSafeArea(region), button);
        AssertThumb(button, px);
        Assert.That(button.gameObject.activeInHierarchy && button.targetGraphic.raycastTarget, Is.True);
        foreach (Graphic decoration in button.GetComponentsInChildren<Graphic>().Where(g => g != button.targetGraphic))
            Assert.That(decoration.raycastTarget, Is.False, decoration.name);
    }

    private void AssertComparisonLayout(float px)
    {
        Canvas.ForceUpdateCanvases();
        var card = Card();
        var description = Field<TMP_Text>(card, "_description");
        var scroll = description.GetComponentInParent<ScrollRect>();
        var learn = Field<Button>(card, "_learn");
        AssertContained(InSafeArea(card), scroll.viewport);
        Assert.That(InSafeArea(scroll.viewport).Overlaps(InSafeArea(learn)), Is.False);
        foreach (TMP_Text label in card.GetComponentsInChildren<TMP_Text>().Where(label => label.text.Length > 0))
            AssertLabelFits(label, px);
        if (InSafeArea(description).height <= InSafeArea(scroll.viewport).height)
            return;

        Assert.That(scroll.isActiveAndEnabled && scroll.viewport.GetComponent<RectMask2D>().enabled, Is.True);
        Assert.That(InSafeArea(description).yMax, Is.EqualTo(InSafeArea(scroll.viewport).yMax).Within(0.5f));
        scroll.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
        Assert.That(InSafeArea(description).yMin, Is.EqualTo(InSafeArea(scroll.viewport).yMin).Within(0.5f));
    }

    private void AssertContained(Rect outer, Component piece)
    {
        Rect bounds = InSafeArea(piece);
        Assert.That(bounds.width > 0f && bounds.height > 0f, Is.True, piece.name);
        Assert.That(Contains(outer, bounds), Is.True, $"{piece.name} {bounds} leaves {outer}.");
    }

    private Rect InSafeArea(Component piece)
    {
        var corners = new Vector3[4];
        ((RectTransform)piece.transform).GetWorldCorners(corners);
        RectTransform safe = Safe();
        Vector3 min = safe.InverseTransformPoint(corners[0]);
        Vector3 max = safe.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void AssertLabelFits(TMP_Text label, float px)
    {
        label.ForceMeshUpdate();
        Bounds bounds = label.textBounds;
        Assert.That(bounds.size.x, Is.Positive, label.text);
        Assert.That(bounds.size.y, Is.Positive, label.text);
        Assert.That(label.isTextTruncated || label.isTextOverflowing, Is.False, label.text);
        Assert.That(Contains(label.rectTransform.rect, Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y), px),
            Is.True, $"{label.name} ({label.text}) has glyphs outside its rectangle.");
    }

    private static string RankedText(ILocalizer loc, string key, params object[] values)
    {
        var id = new LocKey(key);
        string text = values.Length == 0 ? loc.Get(id) : loc.Format(id, values);
        Assert.That(text, Is.Not.Empty.And.Not.EqualTo(key).And.Not.Match(@"\{\d"));
        return text;
    }
}
