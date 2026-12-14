using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-07d: the tree screen on a landscape phone — the block centred, the branch names whole and
/// clear of the card, nothing overlapping. UI-08e: the same screen on a portrait phone — the popup
/// the safe width less 16 dp a side, the block over the full card, Learn at the card's foot.
/// </summary>
/// <remarks>
/// Each row lays the screen out with the px per dp its device would have rather than the Editor's
/// <c>Screen.dpi</c> (Traps §9), through <c>TreeViewPresenter.UsePixelsPerDp</c>.
/// </remarks>
public sealed partial class TreeScreenTests
{
    /// <summary>A device as the look pass saw it: pixels, and dpi.</summary>
    private static readonly (Vector2 Pixels, float Dpi)[] Devices =
    {
        (new Vector2(2658f, 960f), 480f),
        (new Vector2(1920f, 1080f), 400f),
    };

    /// <summary>UI-08e rule 4's two phones, held upright.</summary>
    private static readonly (Vector2 Pixels, float Dpi)[] PortraitDevices =
    {
        (new Vector2(1080f, 2400f), 420f),
        (new Vector2(720f, 1600f), 320f),
    };

    private const float DpiPerDp = 160f;
    private const float LabelClearDp = 8f;
    private const float PortraitSideDp = 16f;
    private const float ThumbDp = 48f;
    private static readonly string[] BranchNames = { "Draw", "Volley", "Stride" };

    [Test]
    public void Tree_Block_IsCentred()
    {
        foreach ((Vector2 pixels, float dpi) in Devices)
        {
            OpenOnDevice(pixels, dpi, compact: true, out float px);
            AssertBlockCentred(pixels, px);
        }
    }

    [Test]
    public void Tree_BranchNames_ClearTheCard()
    {
        foreach ((Vector2 pixels, float dpi) in Devices)
        {
            OpenOnDevice(pixels, dpi, compact: true, out float px);
            AssertNamesClearTheCard(pixels, px);
        }
    }

    [Test]
    public void Tree_NothingOverlaps()
    {
        foreach ((Vector2 pixels, float dpi) in Devices)
        {
            OpenOnDevice(pixels, dpi, compact: true, out float px);
            AssertNothingOverlaps(pixels, px);
        }
    }

    // ---- UI-08e: portrait ------------------------------------------------------------------------

    [Test]
    public void Tree_Portrait_StacksBlockCardLearn()
    {
        foreach ((Vector2 pixels, float dpi) in PortraitDevices)
        {
            OpenOnDevice(pixels, dpi, compact: false, out float px);

            Assert.That(_screen.IsPortrait, Is.True, $"{pixels} is a portrait screen.");

            Rect safe = WorldRect(Safe());
            Rect frame = WorldRect(Piece("_frame"));

            // The popup is the safe width less 16 dp a side.
            Assert.That((frame.xMin - safe.xMin) / px, Is.EqualTo(PortraitSideDp).Within(0.5f), $"{pixels}: left margin.");
            Assert.That((safe.xMax - frame.xMax) / px, Is.EqualTo(PortraitSideDp).Within(0.5f), $"{pixels}: right margin.");

            Rect block = WorldRect(Field<TreeBlockView>(_screen, "_block"));
            var card = Field<TreeDetailCard>(_screen, "_card");
            Rect cardRect = WorldRect(card);

            // The block above the card, both the same full width.
            Assert.That(block.yMin, Is.GreaterThanOrEqualTo(cardRect.yMax - 0.5f), $"{pixels}: the block {block} runs into the card {cardRect}.");
            Assert.That(Mathf.Abs(block.xMin - cardRect.xMin), Is.LessThanOrEqualTo(0.5f), $"{pixels}: block and card start apart.");
            Assert.That(Mathf.Abs(block.xMax - cardRect.xMax), Is.LessThanOrEqualTo(0.5f), $"{pixels}: block and card end apart.");
            Assert.That(Contains(frame, cardRect), Is.True, $"{pixels}: the card leaves the frame.");

            // The full card, not the compact one, and Learn under its words.
            Assert.That(cardRect.height / px, Is.EqualTo(TreeDetailCard.HeightDp).Within(0.5f), $"{pixels}: the card is not the full one.");

            Tap(Shown().First(c => c.State == NodeState.Available));
            Canvas.ForceUpdateCanvases();

            Rect learn = WorldRect(Field<Component>(card, "_learn"));
            Rect description = WorldRect(Field<Component>(card, "_description"));

            Assert.That(learn.yMax, Is.LessThanOrEqualTo(description.yMin + 0.5f), $"{pixels}: Learn {learn} is not under the words {description}.");
            Assert.That(learn.height / px, Is.GreaterThanOrEqualTo(ThumbDp - 1e-3f), $"{pixels}: Learn is under a thumb.");
            Assert.That(Contains(cardRect, learn), Is.True, $"{pixels}: Learn leaves the card.");
            Assert.That(Contains(safe, learn), Is.True, $"{pixels}: Learn leaves the safe area.");
        }
    }

    [Test]
    public void Tree_Portrait_KeepsUi07dRules()
    {
        foreach ((Vector2 pixels, float dpi) in PortraitDevices)
        {
            OpenOnDevice(pixels, dpi, compact: false, out float px);
            AssertBlockCentred(pixels, px);
            AssertNamesClearTheCard(pixels, px);

            OpenOnDevice(pixels, dpi, compact: false, out px);
            AssertNothingOverlaps(pixels, px);
        }
    }

    [TestCase("Ranger", "Pseudo", 568, 320, 2f, -1)]
    [TestCase("Ranger", "English", 886, 320, 3f, -1)]
    [TestCase("Ranger", "Pseudo", 768, 432, 2.5f, 1)]
    [TestCase("Beastmaster", "Pseudo", 640, 320, 2f, -1)]
    [TestCase("Beastmaster", "English", 912, 540, 1.5f, 1)]
    public void RankedLandscape_CutoutsAndScrollKeepEveryTargetReachable(
        string hero, string language, int width, int height, float px, int side)
    {
        OpenRanked(hero, 11, 10, language);
        RectTransform safe = Safe();
        safe.anchorMin = safe.anchorMax = safe.pivot = new Vector2(0.5f, 0.5f);
        safe.sizeDelta = new Vector2(width, height) * px;
        safe.anchoredPosition = new Vector2(side * 16f * px, 0f);
        _screen.UsePixelsPerDp(px);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        var block = Field<TreeBlockView>(_screen, "_block");
        var detail = Field<TreeDetailCard>(_screen, "_card");
        var close = Field<Button>(_screen, "_close");
        var choose = Field<Button>(cards, "_choose");
        Canvas.ForceUpdateCanvases();

        Assert.That(_screen.IsCompact, Is.True);
        Assert.That(Contains(WorldRect(safe), WorldRect(close)), Is.True);
        Assert.That(Contains(WorldRect(block), WorldRect(choose)), Is.True);
        Assert.That(Contains(WorldRect(safe), WorldRect(detail)), Is.True);
        AssertDisjoint(new List<(string, Rect)>
        {
            ("Close", WorldRect(close)), ("Ribbon", WorldRect(Piece("_ribbon"))),
            ("Points", WorldRect(Piece("_pill"))), ("Block", WorldRect(block)), ("Detail", WorldRect(detail))
        }, safe.sizeDelta);

        AssertThumb(close, px);
        AssertThumb(choose, px);
        Assert.That(WorldRect(choose).Overlaps(WorldRect(cards.Card(0).GetComponentInParent<ScrollRect>())), Is.False);
        for (int i = 0; i < 3; i++)
        {
            Button button = cards.Card(i);
            AssertReachable(button, block, px);
            if (!button.interactable)
                continue;
            Assert.That(button.transform.Find("SkillStrip").GetComponentsInChildren<Image>().Length, Is.EqualTo(6));
            button.onClick.Invoke();
            Assert.That(button.GetComponent<Outline>().enabled, Is.True);
            Assert.That(Shown().Length, Is.EqualTo(9));
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Assert.That(label.isTextTruncated, Is.False, label.text);
                Assert.That(Contains(WorldRect(button), WorldRect(label)), Is.True, label.text);
            }
        }

        Assert.That(block.RowCount, Is.EqualTo(5));
        Assert.That(WorldRect(cards).Overlaps(WorldRect(Shown()[0].GetComponentInParent<ScrollRect>())), Is.False);
        AssertReachable(cards.Card(_session.State.PathCandidates.Count - 1), block, px);
        AssertRankedRows(block, px);
        AssertReachable(Shown()[3], block, px);
        Tap(Shown()[3]);
        Assert.That(detail.LearnInteractable, Is.False);
        cards.Confirm();
        Assert.That(cards.gameObject.activeSelf, Is.False);
        PathSpec path = _catalog.Path(_session.State.PathId);
        var loc = Field<ILocalizer>(_screen, "_localizer");
        Assert.That(Field<TMP_Text>(block, "_pathName").text, Is.EqualTo(loc.Get(path.NameKey)));
        Assert.That(Field<TMP_Text>(block, "_pathDescription").text, Is.EqualTo(loc.Get(path.DescriptionKey)));
        AssertRankedRows(block, px);
        AssertReachable(Shown()[3], block, px);
        Take(Shown()[3]);
        Assert.That(Shown()[3].FilledPips, Is.EqualTo(1));
        foreach (string field in new[] { "_title", "_level", "_learnLabel" })
        {
            var text = Field<TMP_Text>(detail, field);
            text.ForceMeshUpdate();
            Assert.That(text.isTextTruncated, Is.False, text.text);
        }
        Assert.That(Contains(WorldRect(detail), WorldRect(Field<Button>(detail, "_learn"))), Is.True);
    }

    [Test]
    public void RankedLandscape_ShallowSafeArea_ScrollsCardsAndRowsInsidePanel()
    {
        OpenRanked("Beastmaster", 10, 9, "Pseudo");
        var safe = Safe();
        safe.anchorMin = safe.anchorMax = safe.pivot = new Vector2(0.5f, 0.5f);
        safe.sizeDelta = new Vector2(1064f, 588f);
        _screen.UsePixelsPerDp(2f);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        var block = Field<TreeBlockView>(_screen, "_block");
        cards.Card(0).onClick.Invoke();
        Canvas.ForceUpdateCanvases();
        Assert.That(Field<TMP_Text[]>(cards, "_gates")[0].text, Does.Contain("11"));
        Assert.That(cards.ChooseEnabled, Is.False);
        for (int i = 0; i < 3; i++)
            AssertReachable(cards.Card(i), block, 2f);
        AssertReachable(Field<Button>(cards, "_choose"), block, 2f);
        foreach (TreeNodeButton cell in Shown())
            AssertReachable(cell, block, 2f);
    }

    private void AssertRankedRows(TreeBlockView block, float px)
    {
        TreeNodeButton[] cells = Shown();
        Assert.That(cells.Length, Is.EqualTo(9));
        AssertDisjoint(cells.Select(cell => (cell.Node.Value, WorldRect(cell))).ToList(), Safe().sizeDelta);
        Assert.That(cells.Take(3).Select(c => Centre(c).x), Is.Ordered);
        Assert.That(cells.Select(c => Centre(c).y), Is.Ordered);
        Rect viewport = WorldRect(cells[0].GetComponentInParent<ScrollRect>());
        foreach (TreeNodeButton cell in cells.Take(5))
            Assert.That(Contains(viewport, WorldRect(cell)), Is.True, cell.Node.Value);
        foreach (TreeNodeButton cell in cells)
            AssertReachable(cell, block, px);
    }

    private static void AssertReachable(Component target, TreeBlockView block, float px)
    {
        var scroll = target.GetComponentsInParent<ScrollRect>().Last();
        Rect viewport = WorldRect(scroll.viewport);
        Assert.That(scroll.movementType, Is.EqualTo(ScrollRect.MovementType.Clamped));
        Assert.That(scroll.GetComponent<RectMask2D>().enabled, Is.True);
        Assert.That(Contains(WorldRect(block), viewport), Is.True);
        float overflow = WorldRect(scroll.content).height - viewport.height;
        if (overflow > 0.5f)
        {
            Assert.That(scroll.enabled, Is.True);
            float fromTop = WorldRect(scroll.content).yMax - WorldRect(target).center.y;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - (fromTop - viewport.height / 2f) / overflow);
            Canvas.ForceUpdateCanvases();
        }
        Assert.That(Contains(viewport, WorldRect(target)), Is.True, target.name);
        AssertThumb(target, px);
    }

    private static void AssertThumb(Component target, float px)
    {
        Rect rect = WorldRect(target);
        Assert.That(Mathf.Min(rect.width, rect.height) / px, Is.GreaterThanOrEqualTo(ThumbDp - 0.01f), target.name);
    }

    private void AssertBlockCentred(Vector2 pixels, float px)
    {
        Rect frame = WorldRect(Piece("_frame"));
        var block = Field<TreeBlockView>(_screen, "_block");
        Rect[] pieces = { WorldRect(block), WorldRect(Field<RectTransform>(block, "_panel")) };

        foreach (Rect piece in pieces)
        {
            float left = piece.xMin - frame.xMin;
            float right = frame.xMax - piece.xMax;

            Assert.That(left, Is.GreaterThan(0f), $"{pixels}: the block leaves the frame.");
            Assert.That(Mathf.Abs(left - right) / px, Is.LessThanOrEqualTo(1f), $"{pixels}: margins {left / px} dp and {right / px} dp.");
        }
    }

    private void AssertNamesClearTheCard(Vector2 pixels, float px)
    {
        Rect card = WorldRect(Field<TreeDetailCard>(_screen, "_card"));
        TMP_Text[] labels = Field<TMP_Text[]>(_screen, "_branchLabels");

        for (int b = 0; b < labels.Length; b++)
        {
            // The shipped names, whichever keys the fixture's tree carries.
            labels[b].text = BranchNames[b];

            Rect rect = WorldRect(labels[b].rectTransform);
            float width = labels[b].GetPreferredValues(BranchNames[b]).x;

            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(card.yMax + (LabelClearDp * px) - 0.5f), $"{pixels}: '{BranchNames[b]}' ends {(rect.yMin - card.yMax) / px} dp above the card.");
            Assert.That(width, Is.LessThanOrEqualTo(rect.width + 0.5f), $"{pixels}: '{BranchNames[b]}' wants {width} of {rect.width}.");
            Assert.That(rect.height, Is.GreaterThanOrEqualTo(labels[b].fontSize), $"{pixels}: '{BranchNames[b]}' is clipped.");
        }
    }

    private void AssertNothingOverlaps(Vector2 pixels, float px)
    {
        var block = Field<TreeBlockView>(_screen, "_block");
        var card = Field<TreeDetailCard>(_screen, "_card");

        var top = new List<(string Name, Rect Rect)>
        {
            ("ribbon", WorldRect(Piece("_ribbon"))),
            ("pill", WorldRect(Piece("_pill"))),
            ("close", WorldRect(Field<UnityEngine.UI.Button>(_screen, "_close").transform as RectTransform)),
            ("block", WorldRect(block)),
            ("card", WorldRect(card)),
        };

        AssertDisjoint(top, pixels);

        Rect frame = WorldRect(Piece("_frame"));

        foreach ((string name, Rect rect) in top.Skip(3))
        {
            Assert.That(Contains(frame, rect), Is.True, $"{pixels}: {name} {rect} leaves the frame {frame}.");
        }

        // Inside the block: the three names and every tile.
        Rect inner = WorldRect(block);
        var parts = new List<(string Name, Rect Rect)>();

        foreach (TMP_Text label in Field<TMP_Text[]>(_screen, "_branchLabels"))
        {
            parts.Add((label.name, WorldRect(label.rectTransform)));
        }

        foreach (TreeNodeButton cell in Shown())
        {
            parts.Add((cell.name, WorldRect(cell)));
        }

        AssertDisjoint(parts, pixels);

        foreach ((string name, Rect rect) in parts)
        {
            Assert.That(Contains(inner, rect), Is.True, $"{pixels}: {name} {rect} leaves the block {inner}.");
        }

        // Inside the card, with a node selected: tile, name, level, description, Learn.
        Tap(Shown().First(c => c.State == NodeState.Available));
        Canvas.ForceUpdateCanvases();

        Rect cardRect = WorldRect(card);
        var inside = new List<(string Name, Rect Rect)>();

        foreach (string field in new[] { "_ribbon", "_level", "_description", "_learn" })
        {
            inside.Add((field, WorldRect(Field<Component>(card, field))));
        }

        inside.Add(("_tile", WorldRect(Field<Component>(card, "_tile"))));

        AssertDisjoint(inside, pixels);

        foreach ((string name, Rect rect) in inside)
        {
            Assert.That(Contains(cardRect, rect), Is.True, $"{pixels}: card {name} {rect} leaves the card {cardRect}.");
        }

        foreach (TMP_Text text in _screen.GetComponentsInChildren<TMP_Text>(false))
        {
            Assert.That(text.fontSize / px, Is.GreaterThanOrEqualTo(12f - 1e-3f), $"{pixels}: {text.name} is under the floor.");
        }
    }

    /// <summary>A fresh Ranger run opened on a device of <paramref name="pixels"/> at <paramref name="dpi"/>.</summary>
    private void OpenOnDevice(Vector2 pixels, float dpi, bool compact, out float px)
    {
        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());

        px = dpi / DpiPerDp;

        RectTransform safe = Safe();

        safe.anchorMin = new Vector2(0.5f, 0.5f);
        safe.anchorMax = new Vector2(0.5f, 0.5f);
        safe.pivot = new Vector2(0.5f, 0.5f);
        safe.sizeDelta = pixels;
        safe.anchoredPosition = Vector2.zero;

        _screen.UsePixelsPerDp(px);
        _screen.Open();
        Canvas.ForceUpdateCanvases();

        Assert.That(_screen.IsCompact, Is.EqualTo(compact), $"{pixels}: compact should be {compact}.");
    }

    private static bool Contains(Rect outer, Rect inner, float slack = 0.5f) =>
        inner.xMin >= outer.xMin - slack && inner.xMax <= outer.xMax + slack
        && inner.yMin >= outer.yMin - slack && inner.yMax <= outer.yMax + slack;

    private static void AssertDisjoint(List<(string Name, Rect Rect)> rects, Vector2 pixels)
    {
        for (int a = 0; a < rects.Count; a++)
        {
            for (int b = a + 1; b < rects.Count; b++)
            {
                // Shrunk by half a unit, so two rects that share an edge are not read as overlapping.
                Rect first = Rect.MinMaxRect(rects[a].Rect.xMin + 0.5f, rects[a].Rect.yMin + 0.5f, rects[a].Rect.xMax - 0.5f, rects[a].Rect.yMax - 0.5f);
                Rect second = Rect.MinMaxRect(rects[b].Rect.xMin + 0.5f, rects[b].Rect.yMin + 0.5f, rects[b].Rect.xMax - 0.5f, rects[b].Rect.yMax - 0.5f);

                Assert.That(first.Overlaps(second), Is.False, $"{pixels}: {rects[a].Name} {rects[a].Rect} overlaps {rects[b].Name} {rects[b].Rect}.");
            }
        }
    }
}
