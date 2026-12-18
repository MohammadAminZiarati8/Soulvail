using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Views;

public abstract class BondPreview
{
    protected CharacterDefinition _hero;
    protected CharacterDefinition _previousHero;
    protected IObjectResolver _previousBoot;
    protected DomainEventHub _hub;
    protected RunPause _pause;
    protected IObjectResolver _boot;
    protected PathDefinition _asset;
    protected ContentCatalog _catalog;
    protected PathSpec _path;
    protected SkillIconBook _icons;
    protected TableLocalizer _text;
    protected GameObject _screen;
    protected RunSession _run;

    [SetUp]
    public void SetUp()
    {
        _hub = new DomainEventHub();
        _pause = new RunPause();
        _asset = Load<PathDefinition>("Data/Paths/SoulBond.asset");
        var live = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
        Assert.That(live.PathSlots[2], Is.SameAs(_asset));
        _hero = live;
        _previousHero = Object.Instantiate(live);
        using var hero = new SerializedObject(_previousHero);
        hero.FindProperty("_paths").GetArrayElementAtIndex(2).objectReferenceValue = null;
        hero.ApplyModifiedPropertiesWithoutUndo();
        using var saved = new SerializedObject(Load<GameObject>("Prefabs/Composition/BootScope.prefab").GetComponent<BootScope>());
        T[] References<T>(string field) where T : Object
        {
            var array = saved.FindProperty(field);
            return Enumerable.Range(0, array.arraySize)
                .Select(i => (T)array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        var characters = References<CharacterDefinition>("_characters");
        characters[System.Array.IndexOf(characters, live)] = _previousHero;
        var english = Load<LocalizationTable>("Data/Localisation/English.asset");
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset");
        _text = new TableLocalizer(new[] { english, pseudo }, english.Locale);
        var builder = new ContainerBuilder();
        BootInstaller.Install(builder, characters, References<EnemyDefinition>("_enemies"),
            References<ModeDefinition>("_modes"), References<SkillDefinition>("_skills"),
            References<SkillTreeDefinition>("_trees"), english, References<BossDefinition>("_bosses"));
        _previousBoot = builder.Build();
        _boot = Boot();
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
        _previousBoot?.Dispose();
        Object.DestroyImmediate(_previousHero);
    }

    protected void Choose(int level, int width)
    {
        var cards = Tree(_boot, _hero, level, width);
        ShowThird(cards);
        cards.Card(2).onClick.Invoke();
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(_run.State.PathId, Is.EqualTo(_path.Id));
        Assert.That(_run.SkillPoints, Is.EqualTo(level - 1));
    }

    protected PathCardsView Tree(IObjectResolver boot, CharacterDefinition hero, int level, int width)
    {
        var catalog = boot.Resolve<ContentCatalog>();
        _run = StartRun(catalog, _hub, hero, level);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/TreeView.prefab"));
        SizeScreen(width);
        var presenter = _screen.GetComponent<TreeViewPresenter>();
        presenter.Construct(_run, _run, _pause, catalog, _text, boot.Resolve<SkillIconBook>(), boot.Resolve<CharacterLookBook>());
        presenter.UsePixelsPerDp(2);
        presenter.Open(null);
        return _screen.GetComponentInChildren<PathCardsView>();
    }

    protected void SizeScreen(int width)
    {
        _screen.GetComponent<CanvasScaler>().enabled = false;
        _screen.GetComponent<Canvas>().scaleFactor = 1f;
        var safe = (RectTransform)_screen.GetComponentInChildren<SafeAreaFitter>(true).transform;
        safe.anchorMin = safe.anchorMax = safe.pivot = Vector2.one * .5f;
        safe.sizeDelta = new Vector2(width - 48, width * 9 / 16);
        safe.anchoredPosition = Vector2.right * (width == 1280 ? 24 : -24);
    }

    protected static void ShowThird(PathCardsView cards)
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

    protected static RectTransform Scroll(Component child, int position)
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

    protected static Rect Bounds(Button button)
    {
        Vector3[] corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    protected TreeNodeButton Cell(PathSkillSpec skill) => _screen.GetComponentsInChildren<TreeNodeButton>()
        .Single(cell => cell.IsShown && cell.Node == skill.Ranks.Tier(1)[0]);
    protected TreeDetailCard Detail => _screen.GetComponentInChildren<TreeDetailCard>();
    protected static T Field<T>(Component owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    protected static void Tap(Component owner, string name) => Field<Button>(owner, name).onClick.Invoke();

    protected void Capture(int width, string label)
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
