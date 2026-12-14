using System;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Composition;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Game.Authoring;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-04c: the class's tree as one stone block — tiles, icons, badges, numerals, links, row labels and
/// the class plate.
/// </summary>
/// <remarks>
/// A third file of <see cref="TreeScreenTests"/> for <c>TreeFrameTests</c>' reason: the run, the
/// catalog and both prefabs are that fixture's private helpers.
/// </remarks>
public sealed partial class TreeScreenTests
{
    private const string IconPath = "Assets/_Project/Art/UI/Icons/";

    [Test]
    public void Tile_MatchesState()
    {
        ContentId first = TreeFirst(Ranger());

        StartRun(Ranger(), free: true, pending: 1, taken: new[] { first });
        Build();

        _screen.Open();

        Assert.That(TileName(CellFor(first)), Is.EqualTo("TreeTile_Taken"));
        Assert.That(TileName(CellFor(_tree.Branches[1].Tier(1)[0])), Is.EqualTo("TreeTile_Available"));
        Assert.That(TileName(CellFor(LockedNode())), Is.EqualTo("TreeTile_Locked"));
        Assert.That(Field<Image>(CellFor(first), "_tile").color, Is.EqualTo(Color.white), "the art carries the colour.");
    }

    [Test]
    public void Tile_Banished_IsLocked()
    {
        StartRun(Ranger(), free: false, pending: 1);
        Build();

        _screen.Open(null);

        TreeNodeButton cell = Shown()[0];

        cell.Show(_catalog.Skill(cell.Node), NodeState.Banished, null, 1);

        Assert.That(TileName(cell), Is.EqualTo("TreeTile_Locked"));
    }

    [Test]
    public void Icon_FromBook_ElsePlaceholder()
    {
        StartRun(Ranger(), free: true, pending: 1);

        ContentId withIcon = _tree.Branches[0].Tier(1)[0];
        Sprite volley = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath + "Icon_Volley.png");

        _iconMap[withIcon] = volley;
        Build();

        _screen.Open();

        Assert.That(Field<Image>(CellFor(withIcon), "_icon").sprite, Is.SameAs(volley));
        Assert.That(
            Field<Image>(CellFor(_tree.Branches[1].Tier(1)[0]), "_icon").sprite.name,
            Is.EqualTo("Icon_Placeholder"));
    }

    [Test]
    public void Icon_Locked_IsDimmed()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        _screen.Open();

        Assert.That(Field<Image>(CellFor(LockedNode()), "_icon").color, Is.EqualTo(Palette.NodeLocked));
        Assert.That(Field<Image>(CellFor(TreeFirst(_tree)), "_icon").color, Is.EqualTo(Color.white));
    }

    [Test]
    public void Badge_ByStateAndPoints()
    {
        ContentId first = TreeFirst(Ranger());

        StartRun(Ranger(), free: true, pending: 1, taken: new[] { first });
        Build();

        _screen.Open();

        Assert.That(BadgeName(CellFor(first)), Is.EqualTo("TreeBadge_Check"));
        Assert.That(BadgeName(CellFor(_tree.Branches[1].Tier(1)[0])), Is.EqualTo("TreeBadge_Plus"));
        Assert.That(BadgeName(CellFor(LockedNode())), Is.EqualTo("TreeBadge_Lock"));

        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 0, taken: new[] { first });
        Build();

        _screen.Open();

        Assert.That(BadgeName(CellFor(_tree.Branches[1].Tier(1)[0])), Is.Null, "a plus with no point to spend.");
        Assert.That(BadgeName(CellFor(first)), Is.EqualTo("TreeBadge_Check"));
    }

    [Test]
    public void Numeral_IsTierInBranch()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        _screen.Open();

        string[] expected = { "I", "II", "III" };

        foreach (SkillBranchSpec branch in _tree.Branches)
        {
            for (int t = 1; t <= branch.TierCount; t++)
            {
                Assert.That(Field<TMP_Text>(CellFor(branch.Tier(t)[0]), "_numeral").text, Is.EqualTo(expected[t - 1]));
            }
        }
    }

    [Test]
    public void Link_LitWhenLowerTaken()
    {
        ContentId first = TreeFirst(Ranger());

        StartRun(Ranger(), free: true, pending: 0, taken: new[] { first });
        Build();

        _screen.Open();

        TreeBlockView block = Field<TreeBlockView>(_screen, "_block");
        SkillBranchSpec branch = _tree.Branches[0];

        Assert.That(block.LinkAbove(branch.Tier(1)[0]).name, Is.EqualTo("TreeLink_Lit"));
        Assert.That(block.LinkAbove(branch.Tier(2)[0]).name, Is.EqualTo("TreeLink_Dark"));
        Assert.That(block.LinkAbove(branch.Tier(3)[0]), Is.Null, "the top of a branch has nothing above it.");
        Assert.That(block.LinkAbove(_tree.Branches[1].Tier(1)[0]).name, Is.EqualTo("TreeLink_Dark"));
    }

    [Test]
    public void Rows_OnePerTier()
    {
        StartRun(Ranger(), free: true, pending: 1);
        Build(Shipped());

        _screen.Open();

        TreeBlockView block = Field<TreeBlockView>(_screen, "_block");

        Assert.That(block.RowCount, Is.EqualTo(3));
        Assert.That(Enumerable.Range(0, 3).Select(block.RowText), Is.EqualTo(new[] { "LV 1", "LV 2", "LV 3" }));

        DestroyWorld();
        CreateWorld();
        StartRun(Oathbound(), free: true, pending: 1);
        Build(Shipped());

        _screen.Open();

        Assert.That(Field<TreeBlockView>(_screen, "_block").RowCount, Is.EqualTo(_tree.Branches.Max(b => b.TierCount)));
    }

    [Test]
    public void Plate_NameAndEmblem()
    {
        Sprite emblem = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Tree/Emblem_Ranger.png");

        _lookMap[new ContentId(CharacterId)] = new CharacterLook(null, emblem: emblem);

        StartRun(Ranger(), free: true, pending: 1);
        Build();

        OpenAt(Portrait);

        TreeBlockView block = Field<TreeBlockView>(_screen, "_block");
        var image = Field<Image>(block, "_emblem");
        var name = Field<TMP_Text>(block, "_className");

        Assert.That(image.gameObject.activeSelf, Is.True);
        Assert.That(image.sprite, Is.SameAs(emblem));
        Assert.That(name.text, Is.Not.Empty);
        Assert.That(
            WorldRect(name.rectTransform).xMin,
            Is.GreaterThanOrEqualTo(WorldRect(image.rectTransform).xMax - 0.5f),
            "the name runs under the emblem.");

        DestroyWorld();
        CreateWorld();
        StartRun(Ranger(), free: true, pending: 1);
        Build();

        OpenAt(Portrait);

        block = Field<TreeBlockView>(_screen, "_block");
        name = Field<TMP_Text>(block, "_className");

        Assert.That(Field<Image>(block, "_emblem").gameObject.activeSelf, Is.False);
        Assert.That(
            WorldRect(name.rectTransform).center.x,
            Is.EqualTo(WorldRect(Field<RectTransform>(block, "_plate")).center.x).Within(0.5f),
            "a nameless-emblem plate centres its name.");
    }

    [Test]
    public void Take_RedrawsTileBadgeLink()
    {
        StartRun(Ranger(), free: true, pending: 2);
        Build();

        _screen.Open();

        TreeBlockView block = Field<TreeBlockView>(_screen, "_block");
        ContentId tier1 = _tree.Branches[0].Tier(1)[0];
        ContentId tier2 = _tree.Branches[0].Tier(2)[0];

        Assert.That(TileName(CellFor(tier1)), Is.EqualTo("TreeTile_Available"));
        Assert.That(block.LinkAbove(tier1).name, Is.EqualTo("TreeLink_Dark"));

        Take(CellFor(tier1));

        Assert.That(TileName(CellFor(tier1)), Is.EqualTo("TreeTile_Taken"));
        Assert.That(BadgeName(CellFor(tier1)), Is.EqualTo("TreeBadge_Check"));
        Assert.That(block.LinkAbove(tier1).name, Is.EqualTo("TreeLink_Lit"));
        Assert.That(TileName(CellFor(tier2)), Is.EqualTo("TreeTile_Available"));
        Assert.That(BadgeName(CellFor(tier2)), Is.EqualTo("TreeBadge_Plus"));
    }

    [Test]
    public void Block_FitsPortrait()
    {
        float px = StickShaper.PixelsPerDp(Screen.dpi);

        foreach (SkillTreeSpec shape in new[] { Ranger(), Oathbound() })
        {
            DestroyWorld();
            CreateWorld();
            StartRun(shape, free: true, pending: 1);
            Build(Shipped());

            OpenAt(Portrait);

            Rect frame = WorldRect(Piece("_frame"));
            TreeBlockView block = Field<TreeBlockView>(_screen, "_block");
            Rect plate = WorldRect(Field<RectTransform>(block, "_plate"));

            var pieces = Shown().Select(c => WorldRect(c)).ToList();

            pieces.Add(plate);
            pieces.AddRange(Field<TMP_Text[]>(_screen, "_branchLabels").Select(l => WorldRect(l.rectTransform)));
            pieces.AddRange(Enumerable.Range(0, block.RowCount).Select(i => WorldRect(Field<System.Collections.Generic.List<TMP_Text>>(block, "_rows")[i].rectTransform)));

            foreach (Rect piece in pieces)
            {
                Assert.That(
                    piece.xMin >= frame.xMin - 0.5f && piece.xMax <= frame.xMax + 0.5f
                        && piece.yMin >= frame.yMin - 0.5f && piece.yMax <= frame.yMax + 0.5f,
                    Is.True,
                    $"{piece} leaves the frame {frame}.");
            }

            // The card's room under the block (rule 10).
            Assert.That(plate.yMin, Is.GreaterThanOrEqualTo(frame.yMin + (190f * px) - 0.5f));

            foreach (TMP_Text text in _screen.GetComponentsInChildren<TMP_Text>(false))
            {
                Assert.That(text.fontSize / px, Is.GreaterThanOrEqualTo(12f - 1e-3f), $"{text.name} is under the floor.");
            }
        }
    }

    [Test]
    public void RangerSkills_HaveBranchIcons()
    {
        foreach ((string family, string icon) in new[]
        {
            ("QuickDraw", "Icon_QuickDraw"), ("Volley", "Icon_Volley"), ("FleetFoot", "Icon_FleetFoot"),
        })
        {
            foreach (string tier in new[] { "", "2", "3" })
            {
                var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>($"Assets/_Project/Data/Skills/Ranger/{family}{tier}.asset");

                Assert.That(skill, Is.Not.Null, $"{family}{tier} is missing.");
                Assert.That(skill.Icon, Is.Not.Null, $"{family}{tier} has no icon.");
                Assert.That(skill.Icon.name, Is.EqualTo(icon), $"{family}{tier}.");
            }
        }
    }

    [Test]
    public void RankedPreview_BelowGate_CannotLearnOrCommit_AndCloseClearsIt()
    {
        OpenRanked("Beastmaster", 10, 9);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        Assert.That(cards.CardText(0), Is.EqualTo("Packleader"));
        Assert.That(cards.Card(2).interactable, Is.False);
        Assert.That(cards.CardText(2), Is.EqualTo("Coming soon"));
        cards.Card(0).onClick.Invoke();
        Assert.That(Shown().Skip(3).Count(), Is.EqualTo(6));
        Assert.That(Shown().Skip(3).All(c => c.State == NodeState.Locked && !c.IsTakeable), Is.True);
        Assert.That(Shown()[3].LockText, Is.EqualTo("Lv 11"));
        Take(Shown()[3]);
        Assert.That(cards.ChooseEnabled, Is.False);
        Field<Button>(cards, "_choose").onClick.Invoke();
        Assert.That(_session.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(9));
        Assert.That(_session.State.TakenNodeIds, Is.Empty);

        TapClose();
        Assert.That(Field<ContentId>(_screen, "_previewPath"), Is.EqualTo(default(ContentId)));
        _screen.Open();
        Assert.That(_screen.Selected, Is.EqualTo(default(ContentId)));
        Assert.That(Shown().Length, Is.EqualTo(3));
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
    }

    [Test]
    public void RankedPreview_ChangingCandidateClearsInspection_FreeChoiceIsFinal()
    {
        OpenRanked("Ranger", 11, 0);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        foreach (int i in new[] { 0, 1, 2 })
        {
            cards.Card(i).onClick.Invoke();
            Assert.That(_screen.Selected, Is.EqualTo(default(ContentId)));
            Assert.That(Field<TreeDetailCard>(_screen, "_card").IsHint, Is.True);
            Assert.That(Shown()[3].Node, Is.EqualTo(_catalog.Path(_session.State.PathCandidates[i]).Skills[0].Ranks.Tier(1)[0]));
            Tap(Shown()[3]);
        }

        TreeNodeButton[] preview = Shown();
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(Shown(), Is.EqualTo(preview));
        Assert.That(cards.ChooseEnabled, Is.False);
        Assert.That(_session.State.SkillPoints, Is.Zero);
        Assert.That(_session.State.TakenNodeIds, Is.Empty);
        cards.Card(0).onClick.Invoke();
        cards.Confirm();
        TapClose();
        _screen.Open();
        Assert.That(cards.gameObject.activeSelf, Is.False);
        Assert.That(_session.State.PathId, Is.EqualTo(new ContentId("path.ranger.echo-archer")));
        Assert.That(Shown(), Is.EqualTo(preview));
    }

    [Test]
    public void RankedPreview_StaleConfirmationCannotReplaceLiveChoice()
    {
        OpenRanked("Ranger", 11, 10);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        cards.Card(0).onClick.Invoke();
        Assert.That(cards.ChooseEnabled, Is.True);
        ContentId choice = _session.State.PathCandidates[1];
        _session.ChoosePath(choice);
        cards.Confirm();
        Assert.That(_session.State.PathId, Is.EqualTo(choice));
        Assert.That(_session.State.SkillPoints, Is.EqualTo(10));
        TapClose();
        _screen.Open();
        Assert.That(cards.gameObject.activeSelf, Is.False);
        Assert.That(Shown()[3].Node, Is.EqualTo(_catalog.Path(choice).Skills[0].Ranks.Tier(1)[0]));
    }

    [Test]
    public void RankedBase_AllNinePurchasesRemainAvailableAfterChoice()
    {
        OpenRanked("Beastmaster", 11, 10);
        var cards = Field<PathCardsView>(_screen, "_pathCards");
        cards.Card(0).onClick.Invoke();
        cards.Confirm();
        Assert.That(_session.State.SkillPoints, Is.EqualTo(10));
        Assert.That(Shown().Skip(3).Sum(c => c.RankCount), Is.EqualTo(20));
        Assert.That(Shown().Skip(3).All(c => c.FilledPips == 0), Is.True);
        for (int i = 0; i < _tree.Branches.Count; i++)
        {
            TreeNodeButton cell = Shown()[i];
            Assert.That(cell.Node, Is.EqualTo(_tree.Branches[i].Tier(1)[0]));
            for (int rank = 1; rank <= 3; rank++)
            {
                Take(cell);
                Assert.That(cell.FilledPips, Is.EqualTo(rank));
                Assert.That(_session.State.TakenNodeIds, Does.Contain(_tree.Branches[i].Tier(rank)[0]));
            }
        }
        Assert.That(_session.State.SkillPoints, Is.EqualTo(1));
    }

    private void OpenRanked(string hero, int level, int points, string language = "English")
    {
        using var boot = PackleaderPathTests.Boot();
        _catalog = boot.Resolve<ContentCatalog>();
        var id = new ContentId(PackleaderPathTests.Load<CharacterDefinition>($"Data/Characters/{hero}.asset").Id);
        Assert.That(_catalog.TryGetTreeFor(id, out _tree), Is.True);
        var mode = new ContentId("mode.jungle");
        var random = new SeededRandom(7);
        _session = new RunSession(_catalog, random, _hub, new RecordingIntents(),
            new RunRecorder(random, new FixedClock(Instant), _hub), Capacity, DeviceCap, ProjectileCapacity);
        var snapshot = new RunSnapshot(RunSnapshot.CurrentVersion, mode, id, random.Seed, 1,
            new RandomState(101, 102, 103, 104, 105), 90f, 0f, 120f, Instant, level, 0f, points,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        _session.Start(new RunConfig(mode, id, random.Seed, 1, SpawnPlan.Empty, snapshot));
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = PackleaderPathTests.Load<LocalizationTable>("Data/Localisation/Pseudo.asset");
        var loc = new TableLocalizer(new[] { english, pseudo }, language == "Pseudo" ? pseudo.Locale : english.Locale);
        _screen = Spawn(TreePath).GetComponent<TreeViewPresenter>();
        _screen.Construct(_session, _session, _pause, _catalog, loc,
            boot.Resolve<SkillIconBook>(), boot.Resolve<CharacterLookBook>());
        _screen.UsePixelsPerDp(1f);
        _screen.Open();
    }

    private static string TileName(TreeNodeButton cell) => Field<Image>(cell, "_tile").sprite.name;

    private static string BadgeName(TreeNodeButton cell)
    {
        var badge = Field<Image>(cell, "_badge");

        return badge.gameObject.activeSelf ? badge.sprite.name : null;
    }
}
