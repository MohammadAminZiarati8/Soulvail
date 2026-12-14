using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-04d: a tap selects, the card under the block describes the node, and Learn spends the point.
/// </summary>
/// <remarks>
/// A third file of <see cref="TreeScreenTests"/> for <see cref="TreeFrameTests"/>' reason.
/// </remarks>
public sealed partial class TreeScreenTests
{
    private const float LearnMinDp = 48f;

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void RankedComparison_HowlKeepsActiveIdentityFromUnlearnedThroughMax(string language)
    {
        OpenRanked("Beastmaster", 11, 10, language);
        var loc = Field<ILocalizer>(_screen, "_localizer");
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        cards.Card(0).onClick.Invoke();
        cards.Confirm();
        var branch = _catalog.Path(_session.State.PathId).Skills[1].Ranks;
        SkillSpec Tier(int n) => _catalog.Skill(branch.Tier(n)[0]);
        Assert.That(Tier(1).Id.Value, Is.EqualTo("skill.packleader.howl"));
        Assert.That(Tier(2).Kind, Is.EqualTo(SkillKind.Upgrade));
        TreeNodeButton cell = CellFor(Tier(1).Id);
        Tap(cell);
        TreeDetailCard card = Card();
        var learn = Field<Button>(card, "_learn");
        var cost = Field<TMP_Text>(card, "_costCount");
        for (int rank = 0; rank <= branch.TierCount; rank++)
        {
            Assert.That(card.TitleText, Is.EqualTo(loc.Get(Tier(1).NameKey)));
            Assert.That(Field<TMP_Text>(card, "_kind").text, Is.EqualTo(loc.Get(new LocKey("ui.tree.active"))));
            Assert.That(card.LevelText, Is.EqualTo(loc.Format(new LocKey("ui.tree.path.rank"), rank, 4)));
            string current = rank == 0 ? loc.Get(new LocKey("ui.tree.unlearned")) : loc.Get(Tier(rank).DescriptionKey);
            string expected = $"{loc.Get(new LocKey("ui.tree.current"))}: {current}";
            if (rank < 4)
                expected += $"\n{loc.Get(new LocKey("ui.tree.next"))}: {loc.Get(Tier(rank + 1).DescriptionKey)}";
            Assert.That(card.DescriptionText, Is.EqualTo(expected));
            Assert.That(_screen.Selected, Is.EqualTo(cell.Node));
            Assert.That(cell.FilledPips, Is.EqualTo(rank));
            Assert.That(_session.State.SkillPoints, Is.EqualTo(10 - rank));
            Assert.That(Field<TMP_Text>(_screen, "_pointsLabel").text,
                Is.EqualTo(loc.Format(new LocKey("ui.tree.points"), 10 - rank)));
            Assert.That(card.LearnInteractable, Is.EqualTo(rank < 4));
            Assert.That(cost.gameObject.activeSelf, Is.EqualTo(rank < 4));
            if (rank < 4)
            {
                Assert.That(cost.text, Is.EqualTo(loc.Get(new LocKey("ui.tree.cost"))));
                learn.onClick.Invoke();
            }
        }
        Assert.That(card.LearnText, Is.EqualTo(loc.Get(new LocKey("ui.tree.path.max"))));
        Assert.That(cost.text, Is.Empty);
        learn.onClick.Invoke();
        Assert.That(_session.State.SkillPoints, Is.EqualTo(6));
        _screen.Close();
        _screen.Open();
        Assert.That(card.IsHint, Is.True);
        Assert.That(card.DescriptionText, Is.Empty);
        Assert.That(card.TitleText, Is.Empty);
        Assert.That(card.LevelText, Is.Empty);
        Assert.That(card.LearnText, Is.Empty);
        Assert.That(card.LearnShown || card.LearnInteractable, Is.False);
    }

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void RankedBase_PreviewLeavesBeastPurchasableAndIdentifiesPounce(string language)
    {
        OpenRanked("Beastmaster", 10, 9, language);
        var loc = Field<ILocalizer>(_screen, "_localizer");
        Field<PathCardsView>(_screen, "_pathCards").Card(0).onClick.Invoke();
        Take(Shown()[3]);
        TreeDetailCard card = Card();
        Assert.That(Field<TMP_Text>(card, "_status").text, Is.EqualTo(loc.Get(new LocKey("ui.tree.preview"))));
        Assert.That(card.LearnText, Is.EqualTo(loc.Format(new LocKey("ui.tree.unlocks-at"), 11)));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(9));
        var beast = _tree.Branches[1];
        TreeNodeButton cell = CellFor(beast.Tier(1)[0]);
        Tap(cell);
        var learn = Field<Button>(card, "_learn");
        for (int tier = 1; tier <= 3; tier++)
        {
            SkillSpec skill = _catalog.Skill(beast.Tier(tier)[0]);
            Assert.That(card.TitleText, Is.EqualTo(loc.Get(skill.NameKey)));
            Assert.That(card.DescriptionText, Does.Contain(loc.Get(skill.DescriptionKey)));
            Assert.That(Field<TMP_Text>(card, "_kind").text,
                Is.EqualTo(loc.Get(new LocKey(tier == 3 ? "ui.tree.active" : "ui.tree.passive"))));
            if (tier > 1)
            {
                SkillSpec previous = _catalog.Skill(beast.Tier(tier - 1)[0]);
                Assert.That(card.DescriptionText, Does.Contain(loc.Get(previous.NameKey)));
                Assert.That(card.DescriptionText, Does.Contain(loc.Get(previous.DescriptionKey)));
            }
            learn.onClick.Invoke();
            Assert.That(cell.FilledPips, Is.EqualTo(tier));
        }
        Assert.That(_session.State.TakenNodeIds, Does.Contain(new ContentId("skill.beastmaster.pounce")));
        Assert.That(card.TitleText, Is.EqualTo(loc.Get(new LocKey("skill.beastmaster.pounce.name"))));
        Assert.That(_session.State.OwnedActiveCount, Is.EqualTo(1));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(6));
        Assert.That(_session.State.PathId, Is.EqualTo(default(ContentId)));
    }

    [TestCase("English")]
    [TestCase("Pseudo")]
    public void RankedComparison_ShortLandscapeScrollsBothEffectsBesideFixedLearn(string language)
    {
        OpenRanked("Ranger", 11, 10, language);
        const float px = 2f;
        var safe = Safe();
        safe.anchorMin = safe.anchorMax = safe.pivot = new Vector2(0.5f, 0.5f);
        safe.sizeDelta = new Vector2(532f, 294f) * px;
        _screen.UsePixelsPerDp(px);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        cards.Card(0).onClick.Invoke();
        var cell = CellFor(new ContentId("skill.marksman.steady-aim"));
        Tap(cell);
        var card = Card();
        var status = Field<TMP_Text>(card, "_status");
        status.ForceMeshUpdate();
        Assert.That(status.isTextTruncated, Is.False, status.text);
        cards.Confirm();
        Take(cell);
        Canvas.ForceUpdateCanvases();

        var learn = Field<Button>(card, "_learn");
        var desc = Field<TMP_Text>(card, "_description");
        var scroll = desc.GetComponentInParent<ScrollRect>();
        Rect viewport = WorldRect(scroll.viewport);
        Assert.That(Contains(WorldRect(safe), WorldRect(card)), Is.True);
        Assert.That(WorldRect(card).Overlaps(WorldRect(Field<TreeBlockView>(_screen, "_block"))), Is.False);
        Assert.That(Contains(WorldRect(card), viewport), Is.True);
        Assert.That(viewport.Overlaps(WorldRect(learn)), Is.False);
        Assert.That(Contains(WorldRect(card), WorldRect(learn)), Is.True);
        AssertThumb(learn, px);
        AssertThumb(scroll.viewport, px);
        foreach (string field in new[] { "_costCount", "_costIcon", "_learnLabel" })
            Assert.That(Contains(WorldRect(learn), WorldRect(Field<Component>(card, field))), Is.True, field);
        foreach (TMP_Text label in card.GetComponentsInChildren<TMP_Text>())
        {
            label.ForceMeshUpdate();
            Assert.That(label.isTextTruncated, Is.False, label.text);
            Assert.That(label.fontSize / px, Is.GreaterThanOrEqualTo(12f));
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1f), label.text);
        }

        Assert.That(scroll.enabled, Is.True);
        Assert.That(scroll.GetComponent<RectMask2D>().enabled, Is.True);
        Assert.That(WorldRect(desc).yMax, Is.EqualTo(viewport.yMax).Within(0.5f));
        scroll.verticalNormalizedPosition = 0f;
        Canvas.ForceUpdateCanvases();
        Assert.That(WorldRect(desc).yMin, Is.EqualTo(viewport.yMin).Within(0.5f));
        learn.onClick.Invoke();
        Assert.That(cell.FilledPips, Is.EqualTo(2));
        Assert.That(WorldRect(desc).yMax, Is.EqualTo(viewport.yMax).Within(0.5f));
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void RankedPurchase_OneDebitThroughEitherDoorAndReturnsToOwner(bool menu, bool back)
    {
        OpenRanked("Beastmaster", 11, 10);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        cards.Card(0).onClick.Invoke();
        cards.Confirm();
        bool returned = false;
        if (menu)
        {
            _screen.Close();
            _pause.Pause(PauseReason.Menu);
            _screen.Open(() => returned = true);
        }
        TreeNodeButton cell = CellFor(new ContentId("skill.packleader.howl"));
        Tap(cell);
        int events = 0;
        var button = Field<Button>(Card(), "_learn");
        using (_hub.Subscribe<NodeTaken>(_ =>
        {
            events++;
            if (events == 1)
                button.onClick.Invoke();
        }))
            button.onClick.Invoke();

        Assert.That(events, Is.EqualTo(1));
        Assert.That(_session.State.OwnedActiveCount, Is.EqualTo(1));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(9));
        Assert.That(cell.FilledPips, Is.EqualTo(1));
        Assert.That(Card().LevelText, Is.EqualTo("Rank 1/4"));
        Assert.That(_screen.IsOpen, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(menu ? PauseReason.Menu : PauseReason.Tree));
        Assert.That(Time.timeScale, Is.Zero);
        if (back)
            Press(InputSystem.AddDevice<Keyboard>().escapeKey);
        else
            TapClose();
        Assert.That(_screen.IsOpen, Is.False);
        Assert.That(returned, Is.EqualTo(menu));
        Assert.That(_pause.IsPaused, Is.EqualTo(menu));
        if (menu)
            Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        button.onClick.Invoke();
        Assert.That(_session.State.SkillPoints, Is.EqualTo(9));
    }

    [Test]
    public void Tap_Selects_SendsNothing()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        _screen.Open();

        ContentId tier1 = _tree.Branches[0].Tier(1)[0];

        Assert.That(CellFor(tier1).State, Is.EqualTo(NodeState.Available), "the fixture's premise.");

        Tap(CellFor(tier1));

        Assert.That(_screen.Selected, Is.EqualTo(tier1));
        Assert.That(CellFor(tier1).IsSelected, Is.True, "the ring is not shown.");
        Assert.That(_session.State.SkillPoints, Is.EqualTo(1));
        Assert.That(_session.State.TakenNodeIds, Has.No.Member(tier1), "a tap took the node.");
    }

    [Test]
    public void Tap_Another_MovesRing()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        _screen.Open();

        ContentId first = _tree.Branches[0].Tier(1)[0];
        ContentId locked = _tree.Branches[1].Tier(3)[0];

        Tap(CellFor(first));
        Tap(CellFor(locked));

        Assert.That(_screen.Selected, Is.EqualTo(locked), "a locked cell is selectable.");
        Assert.That(Shown().Where(c => c.IsSelected).Select(c => c.Node), Is.EqualTo(new[] { locked }));
    }

    [Test]
    public void Open_SelectsNothing_ShowsHint()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());

        _screen.Open();

        TreeDetailCard card = Card();

        Assert.That(_screen.Selected, Is.EqualTo(default(ContentId)));
        Assert.That(Shown().Any(c => c.IsSelected), Is.False);
        Assert.That(card.IsHint, Is.True);
        Assert.That(card.HintText, Is.EqualTo("Tap a skill to see it"));
        Assert.That(card.LearnShown, Is.False);
    }

    [Test]
    public void Close_ClearsSelection()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        _screen.Open();
        Tap(CellFor(_tree.Branches[0].Tier(1)[0]));
        TapClose();

        Assert.That(_screen.Selected, Is.EqualTo(default(ContentId)));

        _screen.Open();

        Assert.That(Shown().Any(c => c.IsSelected), Is.False, "the ring survived a close.");
        Assert.That(Card().IsHint, Is.True);
    }

    [Test]
    public void Card_DescribesSelected()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build(new MapLocalizer(
            ("skill.test.b2a.name", "Fleet Foot"),
            ("skill.test.b2a.desc", "Move faster."),
            ("ui.tree.level", "Level {0:0} of {1:0}")));

        _screen.Open();
        Tap(CellFor(_tree.Branches[1].Tier(2)[0]));

        TreeDetailCard card = Card();

        Assert.That(card.IsHint, Is.False);
        Assert.That(card.TitleText, Is.EqualTo("Fleet Foot II"));
        Assert.That(card.LevelText, Is.EqualTo("Level 2 of 3"));
        Assert.That(card.DescriptionText, Is.EqualTo("Move faster."));
        Assert.That(card.TileSprite.name, Is.EqualTo("TreeTile_Locked"));
    }

    [Test]
    public void Learn_EnabledOnlyAvailableWithPoint()
    {
        ContentId first = TreeFirst(Ranger());

        // Available with a point: green.
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());
        _screen.Open();
        Tap(CellFor(first));

        Assert.That(Card().LearnInteractable, Is.True);
        Assert.That(Card().LearnSprite.name, Is.EqualTo("Button_Green"));
        Assert.That(Card().LearnText, Is.EqualTo("Learn"));

        // Available without one: grey.
        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 0);
        Build(Shipped());
        _screen.Open();
        Tap(CellFor(first));

        Assert.That(Card().LearnInteractable, Is.False);
        Assert.That(Card().LearnSprite.name, Is.EqualTo("Button_Grey"));

        // Locked, with a point: grey.
        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());
        _screen.Open();
        Tap(CellFor(LockedNode()));

        Assert.That(Card().LearnInteractable, Is.False);
        Assert.That(Card().LearnSprite.name, Is.EqualTo("Button_Grey"));

        // Taken: grey, and says so.
        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 1, taken: new[] { first });
        Build(Shipped());
        _screen.Open();
        Tap(CellFor(first));

        Assert.That(Card().LearnInteractable, Is.False);
        Assert.That(Card().LearnSprite.name, Is.EqualTo("Button_Grey"));
        Assert.That(Card().LearnText, Is.EqualTo("Learned"));
    }

    [Test]
    public void Learn_TakesOnce_KeepsSelection()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());

        _screen.Open();

        ContentId first = _tree.Branches[0].Tier(1)[0];

        Take(CellFor(first));
        Field<Button>(Card(), "_learn").onClick.Invoke();

        Assert.That(_session.State.TakenNodeIds, Has.Member(first));
        Assert.That(_session.State.TakenNodeCount, Is.EqualTo(1), "Learn took twice.");
        Assert.That(_session.State.SkillPoints, Is.Zero);
        Assert.That(_screen.Selected, Is.EqualTo(first));
        Assert.That(CellFor(first).State, Is.EqualTo(NodeState.Taken));
        Assert.That(Card().LearnInteractable, Is.False);
        Assert.That(Card().LearnSprite.name, Is.EqualTo("Button_Grey"));
    }

    [Test]
    public void DrawingRun_NoLearn()
    {
        StartRun(Ranger(), free: false, pending: 1);
        Build();

        _screen.Open(null);
        Tap(CellFor(_tree.Branches[0].Tier(1)[0]));

        Assert.That(Card().IsHint, Is.False, "a drawing run shows the card.");
        Assert.That(Card().LearnShown, Is.False);
    }

    [Test]
    public void Card_FitsPortrait()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        OpenAt(Portrait);
        Tap(CellFor(_tree.Branches[0].Tier(1)[0]));
        Canvas.ForceUpdateCanvases();

        float px = StickShaper.PixelsPerDp(Screen.dpi);
        TreeDetailCard card = Card();
        Rect frame = WorldRect(Piece("_frame"));
        Rect cardRect = WorldRect(card);
        Rect block = WorldRect(Field<TreeBlockView>(_screen, "_block"));
        Rect learn = WorldRect((RectTransform)Field<Button>(card, "_learn").transform);

        Assert.That(
            cardRect.xMin >= frame.xMin - 0.5f && cardRect.xMax <= frame.xMax + 0.5f
                && cardRect.yMin >= frame.yMin - 0.5f && cardRect.yMax <= frame.yMax + 0.5f,
            Is.True,
            $"the card {cardRect} leaves the frame {frame}.");
        Assert.That(cardRect.Overlaps(block), Is.False, "the card overlaps the block.");
        Assert.That(
            learn.xMin >= cardRect.xMin - 0.5f && learn.xMax <= cardRect.xMax + 0.5f
                && learn.yMin >= cardRect.yMin - 0.5f && learn.yMax <= cardRect.yMax + 0.5f,
            Is.True,
            "Learn leaves the card.");
        Assert.That(learn.height, Is.GreaterThanOrEqualTo((LearnMinDp * px) - 0.5f));

        foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(false))
        {
            Assert.That(text.fontSize / px, Is.GreaterThanOrEqualTo(12f - 1e-3f), $"{text.name} is under the floor.");
        }
    }

    private TreeDetailCard Card() => Field<TreeDetailCard>(_screen, "_card");

    /// <summary>A localizer over a handful of rows; anything else reads as its own key.</summary>
    private sealed class MapLocalizer : ILocalizer
    {
        private readonly Dictionary<string, string> _rows;

        public MapLocalizer(params (string Key, string Text)[] rows) =>
            _rows = rows.ToDictionary(r => r.Key, r => r.Text);

        public string Get(LocKey key) => _rows.TryGetValue(key.Key, out string text) ? text : key.Key;

        public string Format(LocKey key, params object[] args) => string.Format(Get(key), args);
    }
}
