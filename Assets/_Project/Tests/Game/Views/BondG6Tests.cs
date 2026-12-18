using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG6Tests
{
    private CharacterDefinition _hero;
    private DomainEventHub _hub;
    private RunPause _pause;
    private IObjectResolver _boot;
    private PathDefinition _asset;
    private ContentCatalog _catalog;
    private PathSpec _path;
    private SkillIconBook _icons;
    private TableLocalizer _text;
    private GameObject _screen;
    private RunSession _run;

    [SetUp]
    public void SetUp()
    {
        _hub = new DomainEventHub();
        _pause = new RunPause();
        _asset = Load<PathDefinition>("Data/Paths/SoulBond.asset");
        var live = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
        Assert.That(live.PathSlots[2] == null, Is.True);
        _hero = Object.Instantiate(live);
        using var hero = new SerializedObject(_hero);
        hero.FindProperty("_paths").GetArrayElementAtIndex(2).objectReferenceValue = _asset;
        hero.ApplyModifiedPropertiesWithoutUndo();
        using var saved = new SerializedObject(Load<GameObject>("Prefabs/Composition/BootScope.prefab").GetComponent<BootScope>());
        T[] References<T>(string field) where T : Object
        {
            var array = saved.FindProperty(field);
            return Enumerable.Range(0, array.arraySize)
                .Select(i => (T)array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        var characters = References<CharacterDefinition>("_characters");
        characters[System.Array.IndexOf(characters, live)] = _hero;
        var english = Load<LocalizationTable>("Data/Localisation/English.asset");
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset");
        _text = new TableLocalizer(new[] { english, pseudo }, english.Locale);
        var builder = new ContainerBuilder();
        BootInstaller.Install(builder, characters, References<EnemyDefinition>("_enemies"),
            References<ModeDefinition>("_modes"), References<SkillDefinition>("_skills"),
            References<SkillTreeDefinition>("_trees"), english, References<BossDefinition>("_bosses"));
        _boot = builder.Build();
        _catalog = _boot.Resolve<ContentCatalog>();
        _icons = _boot.Resolve<SkillIconBook>();
        _path = _catalog.Path(new ContentId(_asset.Id));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_screen);
        _pause?.Dispose();
        _hub?.Dispose();
        _boot?.Dispose();
        Object.DestroyImmediate(_hero);
    }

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

    private void Choose(int level, int width)
    {
        var cards = Tree(_boot, _hero, level, width);
        ShowThird(cards);
        cards.Card(2).onClick.Invoke();
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(_run.State.PathId, Is.EqualTo(_path.Id));
        Assert.That(_run.SkillPoints, Is.EqualTo(level - 1));
    }

    private PathCardsView Tree(IObjectResolver boot, CharacterDefinition hero, int level, int width)
    {
        var catalog = boot.Resolve<ContentCatalog>();
        _run = StartRun(catalog, _hub, hero, level);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/TreeView.prefab"));
        _screen.GetComponent<CanvasScaler>().enabled = false;
        _screen.GetComponent<Canvas>().scaleFactor = 1f;
        var safe = (RectTransform)_screen.GetComponentInChildren<SafeAreaFitter>(true).transform;
        safe.anchorMin = safe.anchorMax = safe.pivot = Vector2.one * .5f;
        safe.sizeDelta = new Vector2(width - 48, width * 9 / 16);
        safe.anchoredPosition = Vector2.right * (width == 1280 ? 24 : -24);
        var presenter = _screen.GetComponent<TreeViewPresenter>();
        presenter.Construct(_run, _run, _pause, catalog, _text, boot.Resolve<SkillIconBook>(), boot.Resolve<CharacterLookBook>());
        presenter.UsePixelsPerDp(2);
        presenter.Open(null);
        return _screen.GetComponentInChildren<PathCardsView>();
    }

    private static void ShowThird(PathCardsView cards)
    {
        var card = cards.Card(2);
        Assert.That(card.interactable, Is.True);
        var viewport = Scroll(card, 0);
        Vector3[] corners = new Vector3[4];
        ((RectTransform)card.transform).GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            Vector3 local = viewport.InverseTransformPoint(corner);
            Assert.That(local.y, Is.InRange(viewport.rect.yMin - 1f, viewport.rect.yMax + 1f));
            Assert.That(local.x, Is.InRange(viewport.rect.xMin - 1f, viewport.rect.xMax + 1f));
        }
    }

    private static RectTransform Scroll(Component child, int position)
    {
        Canvas.ForceUpdateCanvases();
        var scroll = child.GetComponentInParent<ScrollRect>();
        if (scroll.content.rect.height > scroll.viewport.rect.height + .5f)
        {
            Assert.That(scroll.isActiveAndEnabled && scroll.vertical, Is.True);
            scroll.verticalNormalizedPosition = position;
            Canvas.ForceUpdateCanvases();
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(position).Within(.01f));
        }
        return scroll.viewport;
    }

    private static Rect Bounds(Button button)
    {
        Vector3[] corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private TreeNodeButton Cell(PathSkillSpec skill) => _screen.GetComponentsInChildren<TreeNodeButton>()
        .Single(cell => cell.IsShown && cell.Node == skill.Ranks.Tier(1)[0]);
    private TreeDetailCard Detail => _screen.GetComponentInChildren<TreeDetailCard>();
    private static T Field<T>(Component owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    private static void Tap(Component owner, string name) => Field<Button>(owner, name).onClick.Invoke();

    private void Capture(int width, string label)
    {
        string path = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        if (string.IsNullOrEmpty(path))
            return;

        Directory.CreateDirectory(path);
        var go = new GameObject("Detached preview", typeof(Camera));
        var camera = go.GetComponent<Camera>();
        var canvas = _screen.GetComponent<Canvas>();
        int height = width * 9 / 16;
        var target = RenderTexture.GetTemporary(width, height, 24);
        var previous = RenderTexture.active;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Ink;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(path, $"{label}-{height}.jpg"), image.EncodeToJPG(98));
        }
        finally
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(go);
        }
    }
}
