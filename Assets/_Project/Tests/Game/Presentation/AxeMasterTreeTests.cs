using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.AxeMasterProgressionTests;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Presentation;

[TestFixture]
[Category("AxeMasterProgression")]
public sealed class AxeMasterTreeTests
{
    private readonly List<GameObject> _instances = new();
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private RunPause _pause;
    private RunSession _session;
    private ContentCatalog _catalog;
    private ILocalizer _loc;
    private TreeViewPresenter _tree;
    private RectTransform _safe;

    private PathCardsView Cards => Field<PathCardsView>(_tree, "_pathCards");
    private TreeDetailCard Detail => Field<TreeDetailCard>(_tree, "_card");
    private TreeBlockView Block => Field<TreeBlockView>(_tree, "_block");
    private Button Learn => Field<Button>(Detail, "_learn");
    private Button Close => Field<Button>(_tree, "_close");

    [TearDown]
    public void TearDown()
    {
        for (int i = _instances.Count - 1; i >= 0; i--)
            Object.DestroyImmediate(_instances[i]);
        _instances.Clear();
        _session?.End();
        _pause?.Dispose();
        _hub?.Dispose();
        _boot?.Dispose();
    }

    [Test]
    public void Level10_ThreePreviewsAndNoneCanCommitOrLearn()
    {
        Build(10);
        var choices = new List<ContentId>();
        using IDisposable paths = _hub.Subscribe<PathChosen>(evt => choices.Add(evt.PathId));
        PathLookView look = Spawn(Beastmaster.ToLook().Body).GetComponent<PathLookView>();
        look.Construct(_hub, _session, null);
        _tree.Open();
        Assert.That(Enumerable.Range(0, 3).Select(i => Cards.Card(i).interactable),
            Is.EqualTo(new[] { true, true, true }));
        Assert.That(Cards.CardText(0), Is.EqualTo("Packleader"));
        Assert.That(Cards.CardText(1), Is.EqualTo("Axe Master"));
        Assert.That(Cards.CardText(2), Is.EqualTo("Soul Bond"));
        var candidates = new[] { Packleader, AxeMaster, new ContentId("path.soul-bond") };
        foreach (int i in new[] { 2, 0, 1, 0 })
        {
            ContentId pathId = candidates[i];
            Cards.Card(i).onClick.Invoke();
            Button card = Cards.Card(i);
            Assert.That(card.GetComponent<Outline>().enabled, Is.True);
            foreach (int other in Enumerable.Range(0, 3).Where(index => index != i))
                Assert.That(Cards.Card(other).GetComponent<Outline>().enabled, Is.False);
            Assert.That(card.GetComponentsInChildren<TMP_Text>().Select(label => label.text),
                Does.Contain(Gate(11)));
            Image[] icons = card.transform.Find("SkillStrip").GetComponentsInChildren<Image>();
            Assert.That(icons, Has.Length.EqualTo(6));
            Assert.That(icons.Select(icon => icon.color), Is.All.EqualTo(Palette.HudCaption));
            var book = _boot.Resolve<SkillIconBook>();
            Assert.That(icons.Select(icon => icon.sprite), Is.EqualTo(Roots(pathId).Select(book.For)));
            Assert.That(Cells(), Has.Length.EqualTo(9));
            foreach (ContentId root in Roots(pathId))
            {
                TreeNodeButton node = Cell(root);
                Assert.That(node.State, Is.EqualTo(NodeState.Locked), root.Value);
                Assert.That(node.IsTakeable, Is.False, root.Value);
                Tap(node);
                Assert.That(Detail.LearnInteractable, Is.False, root.Value);
                Assert.That(Status(), Is.EqualTo(Text("ui.tree.preview")), root.Value);
                Learn.onClick.Invoke();
            }
            Assert.That(Cards.ChooseEnabled, Is.False);
            Cards.Confirm();
            _session.ChoosePath(pathId);
        }

        Close.onClick.Invoke();
        Assert.That(_tree.IsOpen || _pause.IsPaused, Is.False);
        Assert.That(choices, Is.Empty);
        Assert.That(_session.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(_session.State.TreeNodeCount, Is.EqualTo(9));
        Assert.That(_session.State.TakenNodeIds, Is.Empty);
        Assert.That(_session.SkillPoints, Is.EqualTo(9));
        Assert.That(_session.State.OwnedActiveCount, Is.Zero);
        Assert.That(_session.State.PetHealthFraction(1), Is.Not.Null);
        Assert.That(_session.State.PetHealthFraction(2), Is.Null);
        Assert.That(look.Look, Is.Null);
    }

    [TestCase(1, false, 10)]
    [TestCase(1, true, 10)]
    [TestCase(1, false, 0)]
    [TestCase(0, true, 10)]
    public void Level11_ConfirmationIsFreeExclusiveAndSurvivesReopening(int card, bool partial, int points)
    {
        Build(11, points: points);
        if (partial)
            _session.TakeNode(new ContentId("skill.beastmaster.heavy-edge"));
        ContentId[] baseNodes = _session.State.TakenNodeIds.ToArray();
        int balance = _session.SkillPoints;
        ContentId chosen = card == 1 ? AxeMaster : Packleader;
        ContentId sibling = card == 1 ? Packleader : AxeMaster;
        ContentId foreign = new("path.marksman");
        var events = new List<ContentId>();
        using IDisposable paths = _hub.Subscribe<PathChosen>(evt => events.Add(evt.PathId));
        using IDisposable purchases = _hub.Subscribe<NodeTaken>(_ => Assert.Fail("Choosing a path spent a point."));
        _session.ChoosePath(foreign);
        Assert.That(_session.State.PathId, Is.EqualTo(default(ContentId)));

        _tree.Open();
        Cards.Card(card).onClick.Invoke();
        Assert.That(Cards.ChooseEnabled, Is.True);
        Assert.That(_session.State.PathId, Is.EqualTo(default(ContentId)));
        Cards.Confirm();
        Assert.That(_session.State.PathId, Is.EqualTo(chosen));
        Assert.That(_session.State.TreeNodeCount, Is.EqualTo(29));
        Assert.That(_session.State.IsPathChoiceOpen, Is.False);
        Assert.That(Cards.gameObject.activeSelf, Is.False);
        AssertHeading(chosen);
        Assert.That(Cells(), Has.Length.EqualTo(9));
        Assert.That(_session.State.TakenNodeIds, Is.EqualTo(baseNodes));
        Assert.That(_session.SkillPoints, Is.EqualTo(balance));

        Close.onClick.Invoke();
        _tree.Open();
        Assert.That(Cards.gameObject.activeSelf, Is.False);
        AssertHeading(chosen);
        Assert.That(Cells().Select(node => node.Node), Does.Contain(Roots(chosen)[0]));
        Assert.That(Cells().Select(node => node.Node).Intersect(Roots(sibling)), Is.Empty);
        foreach (ContentId request in new[] { sibling, foreign, chosen, default })
            _session.ChoosePath(request);
        Cards.Confirm();
        ContentId siblingRank = Roots(sibling)[0];
        Assert.That(_session.State.IsNodeAvailable(siblingRank), Is.False);
        if (balance > 0)
            Assert.Throws<KeyNotFoundException>(() => _session.TakeNode(siblingRank));
        Assert.That(events, Is.EqualTo(new[] { chosen }));
        Assert.That(_session.State.PathId, Is.EqualTo(chosen));
        Assert.That(_session.State.TakenNodeIds, Is.EqualTo(baseNodes));
        Assert.That(_session.SkillPoints, Is.EqualTo(balance), "Closing and revisiting cannot refund a choice.");

        if (balance == 0)
        {
            Tap(Cell(Roots(chosen)[0]));
            Assert.That(Status(), Is.EqualTo(Text("ui.tree.insufficient-points")));
            Assert.That(Detail.LearnInteractable, Is.False);
            Learn.onClick.Invoke();
            Assert.That(_session.State.TakenNodeIds, Is.Empty);
            Assert.That(_session.SkillPoints, Is.Zero);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CompactLandscape_LocalizedRankDetailsAndTouchTargets(bool pseudo)
    {
        Build(20, pseudo);
        _tree.Open();
        Cards.Card(1).onClick.Invoke();
        Assert.That(_tree.IsCompact, Is.True);
        Assert.That(_tree.IsPortrait, Is.False);
        Assert.That(Cards.CardText(1), Is.EqualTo(_loc.Get(_catalog.Path(AxeMaster).NameKey)));
        AssertLabelFits(FindLabel(Cards.Card(1), _loc.Get(_catalog.Path(AxeMaster).DescriptionKey)));
        foreach (Button button in Cards.GetComponentsInChildren<Button>().Where(button => button.interactable))
            AssertTouchTarget(button);
        Cards.Confirm();
        AssertHeading(AxeMaster);
        Assert.That(Block.RowCount, Is.EqualTo(5));
        Assert.That(Enumerable.Range(1, 4).Select(Block.RowText),
            Is.EqualTo(new[] { Gate(11), Gate(14), Gate(17), Gate(20) }));
        AssertTouchTarget(Close);

        ContentId[] roots = Roots(AxeMaster);
        int[] maxima = { 4, 4, 3, 3, 3, 3 };
        var sprites = new List<Sprite>();
        for (int i = 0; i < roots.Length; i++)
        {
            TreeNodeButton node = Cell(roots[i]);
            Assert.That(node.RankCount, Is.EqualTo(maxima[i]), roots[i].Value);
            Assert.That(node.FilledPips, Is.Zero, roots[i].Value);
            sprites.Add(Field<Image>(node, "_icon").sprite);
            AssertTouchTarget(Field<Button>(node, "_button"));
            Tap(node);
            Assert.That(Detail.TitleText, Is.EqualTo(_loc.Get(_catalog.Skill(roots[i]).NameKey)));
            Assert.That(Detail.LevelText, Is.EqualTo(Rank(0, maxima[i])));
            Assert.That(Detail.DescriptionText, Is.EqualTo(
                $"{Text("ui.tree.current")}: {Text("ui.tree.unlearned")}\n" +
                $"{Text("ui.tree.next")}: {_loc.Get(_catalog.Skill(roots[i]).DescriptionKey)}"));
            Assert.That(Status(), Is.EqualTo(Text("ui.tree.learnable")));
            Assert.That(Field<TMP_Text>(Detail, "_costCount").text, Is.EqualTo(Text("ui.tree.cost")));
            Assert.That(Detail.LearnInteractable, Is.True);
            AssertTouchTarget(Learn);
            AssertRankDescriptionFits();
        }
        Assert.That(sprites, Is.EqualTo(roots.Select(id => _boot.Resolve<SkillIconBook>().For(id))));
        Assert.That(sprites, Is.Unique);

        var purchases = new List<NodeTaken>();
        using IDisposable nodes = _hub.Subscribe<NodeTaken>(purchases.Add);
        TreeNodeButton arc = Cell(roots[0]);
        Tap(arc);
        for (int rank = 1; rank <= maxima[0]; rank++)
        {
            Learn.onClick.Invoke();
            Assert.That(_tree.IsOpen && _pause.IsPaused, Is.True);
            Assert.That(purchases.Count, Is.EqualTo(rank));
            Assert.That(_session.State.TakenNodeIds.Last(), Is.EqualTo(RankId("long-arc", rank)));
            Assert.That(_session.SkillPoints, Is.EqualTo(19 - rank));
            Assert.That(Field<TMP_Text>(_tree, "_pointsLabel").text,
                Is.EqualTo(_loc.Format(new LocKey("ui.tree.points"), 19 - rank)));
            Assert.That(arc.FilledPips, Is.EqualTo(rank));
            Assert.That(Detail.LevelText, Is.EqualTo(Rank(rank, maxima[0])));
            string comparison = $"{Text("ui.tree.current")}: {Effect("long-arc", rank)}";
            if (rank < maxima[0])
                comparison += $"\n{Text("ui.tree.next")}: {Effect("long-arc", rank + 1)}";
            Assert.That(Detail.DescriptionText, Is.EqualTo(comparison));
            AssertRankDescriptionFits();
        }
        Assert.That(Detail.LearnText, Is.EqualTo(Text("ui.tree.path.max")));
        Assert.That(Detail.LearnInteractable, Is.False);
        Assert.That(Detail.DescriptionText, Does.Not.Contain(Text("ui.tree.next")));
        Learn.onClick.Invoke();
        Assert.That(purchases.Count, Is.EqualTo(4));
        Assert.That(_session.SkillPoints, Is.EqualTo(15));
    }

    [TestCase("splitter", 14)]
    [TestCase("whirling-axes", 17)]
    [TestCase("axe-storm", 20)]
    public void LockedRow_ShowsItsGateAndCannotSendLearn(string slug, int gate)
    {
        Build(gate - 1);
        _session.ChoosePath(AxeMaster);
        _tree.Open();
        TreeNodeButton cell = Cell(RankId(slug, 1));
        Assert.That(cell.State, Is.EqualTo(NodeState.Locked));
        Assert.That(cell.LockText, Is.EqualTo(Gate(gate)));
        Tap(cell);
        Assert.That(Status(), Is.EqualTo(Text("ui.tree.locked")));
        Assert.That(Detail.LearnText, Is.EqualTo(Gate(gate)));
        Assert.That(Detail.LearnInteractable, Is.False);
        Learn.onClick.Invoke();
        Assert.That(_session.State.TakenNodeIds, Is.Empty);
        Assert.That(_session.SkillPoints, Is.EqualTo(gate - 2));
    }

    [Test]
    public void Close_ReturnsToPlayFromStarAndToPauseFromViewTree()
    {
        Build(11);
        var hud = Spawn(Load<GameObject>("Prefabs/UI/Hud.prefab")).GetComponent<HudPresenter>();
        SetReference(hud, "_treeScreen", _tree);
        hud.Construct(_hub, _session, _loc);
        var pause = Spawn(Load<GameObject>("Prefabs/UI/Pause.prefab")).GetComponent<PausePresenter>();
        SetReference(pause, "_treeScreen", _tree);
        pause.Construct(_session, _pause, _hub, new SceneLoader(), _loc);

        Field<Button>(hud, "_starButton").onClick.Invoke();
        Assert.That(_tree.IsOpen && _pause.IsPaused, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        Close.onClick.Invoke();
        Assert.That(_tree.IsOpen || _pause.IsPaused || pause.IsOpen, Is.False);

        pause.Open();
        Field<Button>(pause, "_viewTree").onClick.Invoke();
        Assert.That(_tree.IsOpen && _pause.IsPaused, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Tree));
        Assert.That(Field<Button>(pause, "_resume").interactable, Is.False);
        Close.onClick.Invoke();
        Assert.That(_tree.IsOpen, Is.False);
        Assert.That(pause.IsOpen && _pause.IsPaused, Is.True);
        Assert.That(_pause.Holder, Is.EqualTo(PauseReason.Menu));
        Assert.That(Field<Button>(pause, "_resume").interactable, Is.True);
        pause.Close();
        Assert.That(_pause.IsPaused, Is.False);
    }

    private void Build(int level, bool pseudo = false, int? points = null)
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        _pause = new RunPause();
        _catalog = _boot.Resolve<ContentCatalog>();
        _loc = pseudo
            ? new TableLocalizer(new[]
            {
                Load<LocalizationTable>("Data/Localisation/English.asset"),
                Load<LocalizationTable>("Data/Localisation/Pseudo.asset")
            }, LocalisationSweepTests.PseudoLocale)
            : _boot.Resolve<ILocalizer>();
        _session = StartRun(_catalog, _hub, Beastmaster, level, points: points);
        GameObject screen = Spawn(Load<GameObject>("Prefabs/UI/TreeView.prefab"));
        _tree = screen.GetComponent<TreeViewPresenter>();
        _safe = (RectTransform)screen.GetComponentInChildren<SafeAreaFitter>(true).transform;
        _safe.anchorMin = _safe.anchorMax = new Vector2(0.5f, 0.5f);
        _safe.sizeDelta = new Vector2(640f, 320f);
        screen.GetComponent<Canvas>().scaleFactor = 1f;
        _tree.Construct(_session, _session, _pause, _catalog, _loc,
            _boot.Resolve<SkillIconBook>(), _boot.Resolve<CharacterLookBook>());
        _tree.UsePixelsPerDp(1f);
        // Unity does not call Start in EditMode. Let the prefab initialise its Close label and template.
        typeof(TreeViewPresenter).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_tree, null);
    }

    private GameObject Spawn(GameObject prefab)
    {
        GameObject instance = Object.Instantiate(prefab);
        _instances.Add(instance);
        return instance;
    }

    private string Text(string key) => _loc.Get(new LocKey(key));
    private string Gate(int level) => _loc.Format(new LocKey("ui.tree.unlocks-at"), level);
    private string Rank(int rank, int max) => _loc.Format(new LocKey("ui.tree.path.rank"), rank, max);
    private string Effect(string slug, int rank) => _loc.Get(_catalog.Skill(RankId(slug, rank)).DescriptionKey);
    private string Status() => Detail.transform.Find("Availability").GetComponent<TMP_Text>().text;

    private ContentId[] Roots(ContentId path) =>
        _catalog.Path(path).Skills.Select(row => row.Ranks.Tier(1)[0]).ToArray();

    private TreeNodeButton[] Cells() =>
        Block.GetComponentsInChildren<TreeNodeButton>().Where(node => node.IsShown).ToArray();

    private TreeNodeButton Cell(ContentId id) => Cells().Single(node => node.Node == id);
    private static void Tap(TreeNodeButton cell) => Field<Button>(cell, "_button").onClick.Invoke();

    private void AssertHeading(ContentId id)
    {
        PathSpec spec = _catalog.Path(id);
        AssertLabelFits(FindLabel(Block, _loc.Get(spec.NameKey)));
        AssertLabelFits(FindLabel(Block, _loc.Get(spec.DescriptionKey)));
    }

    private void AssertRankDescriptionFits()
    {
        TMP_Text description = Field<TMP_Text>(Detail, "_description");
        AssertLabelFits(description);
        var pane = description.GetComponentInParent<ScrollRect>();
        Assert.That(pane, Is.Not.Null, "Long translations need a scrollable description.");
        Assert.That(pane.content.rect.height + 0.1f, Is.GreaterThanOrEqualTo(description.rectTransform.rect.height));
        Assert.That(pane.viewport.rect.height, Is.GreaterThan(0f));
        Assert.That(pane.vertical, Is.True);
        if (description.rectTransform.rect.height > pane.viewport.rect.height)
            Assert.That(pane.enabled, Is.True, description.text);
    }

    private static TMP_Text FindLabel(Component root, string value) =>
        root.GetComponentsInChildren<TMP_Text>().Single(label => label.text == value);

    private static void AssertLabelFits(TMP_Text label)
    {
        Canvas.ForceUpdateCanvases();
        Assert.That(label.text, Is.Not.Empty.And.Not.Match(@"^(skill|path|ui)\."));
        Assert.That(label.font, Is.Not.Null, label.text);
        foreach (char character in label.text.Where(c => !char.IsWhiteSpace(c)).Distinct())
            Assert.That(label.font.HasCharacter(character, searchFallbacks: true), Is.True, $"Missing '{character}' in {label.text}");
        Rect rect = label.rectTransform.rect;
        Vector2 preferred = label.GetPreferredValues(label.text, rect.width, Mathf.Infinity);
        Assert.That(preferred.x, Is.LessThanOrEqualTo(rect.width + 0.5f), label.text);
        Assert.That(preferred.y, Is.LessThanOrEqualTo(rect.height + 0.5f), label.text);
    }

    private void AssertTouchTarget(Button button)
    {
        var rect = (RectTransform)button.transform;
        const float MinimumDp = 48f;
        const float RoundingTolerance = 0.01f;
        Assert.That(rect.rect.width, Is.GreaterThanOrEqualTo(MinimumDp - RoundingTolerance), button.name);
        Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(MinimumDp - RoundingTolerance), button.name);
        if (button.GetComponentInParent<ScrollRect>() == null)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
                Assert.That(_safe.rect.Contains(_safe.InverseTransformPoint(corner)), Is.True, button.name);
        }
    }

    private static T Field<T>(Component owner, string name) where T : Object
    {
        using var serialized = new SerializedObject(owner);
        return (T)serialized.FindProperty(name).objectReferenceValue;
    }

    private static void SetReference(Component owner, string name, Object value)
    {
        using var serialized = new SerializedObject(owner);
        serialized.FindProperty(name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
