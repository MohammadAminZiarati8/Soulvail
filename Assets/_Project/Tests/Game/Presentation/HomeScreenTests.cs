using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Fakes;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-13a: Menu shell (<see cref="MenuTopBar"/>, <see cref="TabBar"/>) and <c>Play</c> tab
/// (<see cref="MenuPresenter"/>) on the real <c>Menu.unity</c>.
/// </summary>
[TestFixture]
public sealed class HomeScreenTests
{
    private const string ScenePath = "Assets/_Project/Scenes/Menu.unity";
    private const string EnglishPath = "Assets/_Project/Data/Localisation/English.asset";
    private const string JunglePath = "Assets/_Project/Data/Modes/Jungle.asset";
    private const string RangerPath = "Assets/_Project/Data/Characters/Ranger.asset";
    private const string OathboundPath = "Assets/_Project/Data/Characters/Oathbound.asset";
    private const string GravecallerPath = "Assets/_Project/Data/Characters/Gravecaller.asset";

    private static readonly ContentId Jungle = new ContentId("mode.jungle");
    private static readonly ContentId Wastes = new ContentId("mode.wastes");
    private static readonly ContentId Ranger = new ContentId("character.ranger");
    private static readonly ContentId Oathbound = new ContentId("character.oathbound");
    private static readonly ContentId Gravecaller = new ContentId("character.gravecaller");

    private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

    private Scene _scene;
    private RectTransform _safe;
    private MenuPresenter _menu;
    private SerializedObject _fields;
    private PendingRun _pending;
    private RecordingLoader _loader;
    private ProfileStore _profiles;
    private SavedRun _saved;
    private ContentCatalog _catalog;
    private ClassSelectRoster _roster;

    [SetUp]
    public void OpenMenu()
    {
        _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        _menu = null;

        foreach (GameObject root in _scene.GetRootGameObjects())
        {
            _menu = root.GetComponentInChildren<MenuPresenter>(true);

            if (_menu != null)
            {
                break;
            }
        }

        Assert.That(_menu, Is.Not.Null, "Menu.unity has no MenuPresenter.");

        _menu.transform.localScale = Vector3.one;
        _safe = (RectTransform)_menu.transform.Find("Safe");
        _fields = new SerializedObject(_menu);

        _pending = new PendingRun();
        _loader = new RecordingLoader();
        _profiles = new ProfileStore(new InMemorySaveStore());
        _profiles.Adopt(PlayerProfile.Default);
        _saved = new SavedRun();
        _catalog = Catalog();
        _roster = new ClassSelectRoster(new[] { Ranger });
    }

    [TearDown]
    public void CloseMenu()
    {
        EditorSceneManager.CloseScene(_scene, true);

        foreach (UnityEngine.Object made in _made)
        {
            if (made != null)
            {
                UnityEngine.Object.DestroyImmediate(made);
            }
        }

        _made.Clear();
    }

    // ---- Rule 1: MenuTopBar ----------------------------------------------------------------------

    [Test]
    public void MenuTopBar_ShowsTitleShardsAndSettingsTap()
    {
        _profiles.Adopt(PlayerProfile.Default.WithShards(240));
        Enable();

        var topBar = Field<MenuTopBar>("_topBar");
        var serialized = new SerializedObject(topBar);
        var title = (TMP_Text)serialized.FindProperty("_title").objectReferenceValue;
        var shards = (TMP_Text)serialized.FindProperty("_shards").objectReferenceValue;
        var settings = (Button)serialized.FindProperty("_settings").objectReferenceValue;

        Assert.That(title.text, Is.EqualTo("SOULVAIL"));
        Assert.That(shards.text, Is.EqualTo("240"));
        Assert.That(shards.color, Is.EqualTo(Palette.Essence));

        int taps = 0;
        topBar.SettingsTapped += () => taps++;
        settings.onClick.Invoke();

        Assert.That(taps, Is.EqualTo(1));
    }

    [Test]
    public void MenuTopBar_SetTitle_UpdatesTitleWithoutChangingShards()
    {
        Enable();

        var topBar = Field<MenuTopBar>("_topBar");
        var serialized = new SerializedObject(topBar);
        var title = (TMP_Text)serialized.FindProperty("_title").objectReferenceValue;
        var shards = (TMP_Text)serialized.FindProperty("_shards").objectReferenceValue;

        topBar.Show("SOULVAIL", 240);
        topBar.SetTitle("HEROES");

        Assert.That(title.text, Is.EqualTo("HEROES"));
        Assert.That(shards.text, Is.EqualTo("240"));
    }

    // ---- Rule 2: TabBar --------------------------------------------------------------------------

    [Test]
    public void TabBar_Show_LightsSelectedTabWithOneLabel()
    {
        Enable();

        var bar = Field<TabBar>("_tabs");
        Assert.That(bar.Current, Is.EqualTo(Tab.Play));

        Button[] tabs = Tabs(bar);
        TMP_Text[] labels = Labels(bar);
        string[] names = { "Heroes", "Play", "Places" };

        for (int i = 0; i < 3; i++)
        {
            bool on = i == (int)Tab.Play;
            Assert.That(SpriteFile(tabs[i]), Is.EqualTo($"TabBar_{names[i]}{(on ? "On" : string.Empty)}.png"));
            Assert.That(labels[i].color, Is.EqualTo(on ? Palette.Player : Palette.Neutral));
            Assert.That(labels[i].text, Is.EqualTo(names[i]));
            Assert.That(labels[i].text, Does.Not.Contain("ACTIVE"));
            Assert.That(tabs[i].GetComponentsInChildren<TMP_Text>(true).Length, Is.EqualTo(1));
        }
    }

    [Test]
    public void TabBar_Show_LightsOnlyActiveAccentBarAndLabel()
    {
        Enable();

        var bar = Field<TabBar>("_tabs");
        bar.Show(Tab.Heroes);

        var accentBars = (Image[])typeof(TabBar).GetField("_accentBars", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bar);
        TMP_Text[] labels = Labels(bar);

        Assert.That(accentBars, Is.Not.Null.And.Length.EqualTo(3));

        for (int i = 0; i < 3; i++)
        {
            bool on = i == (int)Tab.Heroes;
            Assert.That(accentBars[i].gameObject.activeSelf, Is.EqualTo(on));
            Assert.That(labels[i].color, Is.EqualTo(on ? Palette.Player : Palette.Neutral));

            if (on)
            {
                Assert.That(accentBars[i].color, Is.EqualTo(Palette.Player));
            }
        }
    }

    [Test]
    public void MenuPresenter_OnTab_UpdatesTopBarTitle()
    {
        Enable();

        var topBar = Field<MenuTopBar>("_topBar");
        var title = (TMP_Text)new SerializedObject(topBar).FindProperty("_title").objectReferenceValue;
        Button[] tabs = Tabs(Field<TabBar>("_tabs"));

        tabs[(int)Tab.Heroes].onClick.Invoke();
        Assert.That(title.text, Is.EqualTo("HEROES"));

        tabs[(int)Tab.Places].onClick.Invoke();
        Assert.That(title.text, Is.EqualTo("PLACES"));

        tabs[(int)Tab.Play].onClick.Invoke();
        Assert.That(title.text, Is.EqualTo("SOULVAIL"));
    }

    // ---- Rule 3: Play stage drag & Info pill -----------------------------------------------------

    [Test]
    public void PlayTab_DragStage_RotatesCharacterPreview()
    {
        var look = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(RangerPath).ToLook();
        Enable(looks: new CharacterLookBook(new Dictionary<ContentId, CharacterLook> { [Ranger] = look }));
        Layout(new Vector2(914, 411));
        InvokeMenu("LateUpdate");

        CharacterPreview preview = FindPreview();
        Assert.That(preview.IsShowing, Is.True);

        float beforeYaw = preview.Body.transform.localEulerAngles.y;
        var stage = Field<RawImage>("_classPreview");
        var pointer = new PointerEventData(EventSystem.current)
        {
            pointerPress = stage.gameObject,
            delta = new Vector2(80f, 0f),
        };

        _menu.OnBeginDrag(pointer);
        _menu.OnDrag(pointer);
        _menu.OnEndDrag(pointer);

        float afterYaw = preview.Body.transform.localEulerAngles.y;
        Assert.That(Mathf.DeltaAngle(beforeYaw, afterYaw), Is.Not.EqualTo(0f).Within(0.01f));
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Play));
    }

    // ---- Rules 3 & 4: Place and Info pills switch tabs -------------------------------------------

    [Test]
    public void PlayTab_PlaceAndInfoPills_SwitchTabs()
    {
        _profiles.Adopt(PlayerProfile.Default.WithBestStage(Jungle, 12));
        Enable();

        Assert.That(Field<TMP_Text>("_placeName").text, Is.EqualTo("Jungle"));
        Assert.That(Field<TMP_Text>("_placeBest").gameObject.activeSelf, Is.True);
        Assert.That(Field<TMP_Text>("_placeBest").text, Is.EqualTo("Best: stage 12"));
        Assert.That(Field<TMP_Text>("_infoLabel").text, Is.EqualTo("Ranged \u2022 Info \u203A"));

        Field<Button>("_placeCard").onClick.Invoke();
        Assert.That(Field<PlaceList>("_places").gameObject.activeSelf, Is.True);
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Places));

        Field<Button>("_classCard").onClick.Invoke();
        Assert.That(Field<HeroesTabPresenter>("_heroesTab").gameObject.activeSelf, Is.True);
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Heroes));
        Assert.That(_pending.IsSet, Is.False);
    }

    [Test]
    public void PlaceCard_NoBest_NoLine()
    {
        Enable();

        Assert.That(Field<TMP_Text>("_placeBest").gameObject.activeSelf, Is.False);
    }

    [Test]
    public void MenuPresenter_Draw_FormatsRoleInfoAndPlaceThumbnail()
    {
        Sprite jungleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Home/PlaceCard_Jungle.png");
        Assert.That(jungleSprite, Is.Not.Null);

        Enable(new PlaceLookBook(new Dictionary<ContentId, Sprite> { [Jungle] = jungleSprite }));

        var placeArt = Field<Image>("_placeArt");
        Assert.That(Field<TMP_Text>("_infoLabel").text, Is.EqualTo("Ranged \u2022 Info \u203A"));
        Assert.That(placeArt.sprite, Is.SameAs(jungleSprite));
        Assert.That(placeArt.enabled, Is.True);
    }

    [Test]
    public void MenuPresenter_Draw_MissingPlaceArt_DoesNotThrow()
    {
        Enable(new PlaceLookBook(new Dictionary<ContentId, Sprite>()));

        var placeArt = Field<Image>("_placeArt");
        Assert.That(() => _menu.Draw(), Throws.Nothing);
        Assert.That(placeArt.enabled, Is.False);
    }

    // ---- Rule 5: Play and Continue ---------------------------------------------------------------

    [TestCase(1)]
    [TestCase(11)]
    [TestCase(30)]
    public void PlayTab_SavePresent_ShowsBlueContinueAndGreenPlay(int stage)
    {
        _saved.Set(Snapshot(stage));
        Enable();

        AssertContinueResumes(stage);
    }

    [Test]
    public void PlayTab_LaterCheckpoint_ResumesAtArrivalStage()
    {
        using var hub = new DomainEventHub();
        using var writer = new SaveWriter(new InMemorySaveStore(), hub, _saved);
        hub.Publish(new RunSnapshotTaken(Snapshot(11)));
        Enable();
        Field<Button>("_placeCard").onClick.Invoke();
        InvokeMenu("OnDisable");

        hub.Publish(new RunSnapshotTaken(Snapshot(12)));
        InvokeMenu("OnEnable");

        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(Field<GameObject>("_playTab").activeSelf, Is.True);
        Assert.That(Field<PlaceList>("_places").gameObject.activeSelf, Is.False);
        AssertContinueResumes(12);
    }

    private void AssertContinueResumes(int stage)
    {
        Button cont = Field<Button>("_continue");
        Button play = Field<Button>("_descend");

        Assert.That(cont.gameObject.activeSelf, Is.True);
        Assert.That(SpriteFile(cont), Is.EqualTo("Button_Blue.png"));
        Assert.That(SpriteFile(play), Is.EqualTo("Button_Green.png"));
        Assert.That(Field<TMP_Text>("_continueLabel").text, Is.EqualTo($"Continue \xB7 Jungle \xB7 Stage {stage}"));
        Assert.That(Field<TMP_Text>("_descendLabel").text, Is.EqualTo("Play"));

        cont.onClick.Invoke();
        play.onClick.Invoke();

        Assert.That(_pending.IsSet, Is.True);
        Assert.That(_pending.Snapshot.HasValue, Is.True);
        Assert.That(_pending.Snapshot.Value.StageIndex, Is.EqualTo(stage));
        Assert.That(_pending.Snapshot.Value, Is.EqualTo(_saved.Value));
        Assert.That(cont.interactable, Is.False);
        Assert.That(play.interactable, Is.False);
        Assert.That(_loader.Asked, Is.EqualTo(new[] { SceneLoader.Run }));
    }

    [Test]
    public void Play_StartsWithPicks()
    {
        Enable();

        Assert.That(Field<Button>("_continue").gameObject.activeSelf, Is.False);
        Assert.That(Field<Button>("_descend").interactable, Is.True);
        Assert.That(Field<TMP_Text>("_className").text, Is.EqualTo("Ranger"));
        Field<Button>("_descend").onClick.Invoke();

        Assert.That(_pending.IsSet, Is.True);
        Assert.That(_pending.Snapshot, Is.Null);
        Assert.That(_pending.ModeId, Is.EqualTo(Jungle));
        Assert.That(_pending.CharacterId, Is.EqualTo(Ranger));
        Assert.That(_loader.Asked, Is.EqualTo(new[] { SceneLoader.Run }));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(Field<Button>("_descend").interactable, Is.False);
    }

    [Test]
    public void Play_WithCheckpoint_StartsFreshWithCurrentPicks()
    {
        _saved.Set(Snapshot(11));
        _roster = new ClassSelectRoster(new[] { Ranger, Oathbound });
        _profiles.Adopt(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Oathbound, Wastes));
        Enable();

        Field<Button>("_descend").onClick.Invoke();
        Field<Button>("_continue").onClick.Invoke();

        Assert.That(_pending.ModeId, Is.EqualTo(Wastes));
        Assert.That(_pending.CharacterId, Is.EqualTo(Oathbound));
        Assert.That(_pending.Snapshot, Is.Null);
        Assert.That(_loader.Asked, Is.EqualTo(new[] { SceneLoader.Run }));
    }

    [TestCase(914, 411, true)]
    [TestCase(780, 360, true)]
    [TestCase(780, 360, false)]
    public void PlayTab_LandscapeSafeArea_SeparatesHeroAndActions(int width, int height, bool hasSave)
    {
        if (hasSave)
        {
            _saved.Set(Snapshot(11));
        }

        Enable();
        Layout(new Vector2(width, height));

        Rect top = InSafe((RectTransform)Field<MenuTopBar>("_topBar").transform);
        Rect tabs = InSafe((RectTransform)Field<TabBar>("_tabs").transform);
        Rect preview = InSafe(Field<RawImage>("_classPreview").rectTransform);
        Button play = Field<Button>("_descend");
        Button cont = Field<Button>("_continue");
        Assert.That(top.yMax, Is.EqualTo(height).Within(0.01f));
        Assert.That(tabs.yMin, Is.Zero.Within(0.01f));
        Assert.That(preview.height, Is.GreaterThanOrEqualTo((top.yMin - tabs.yMax) * 0.5f));
        Assert.That(InSafe(play).center.x, Is.EqualTo(width * 0.5f).Within(0.01f));
        Assert.That(cont.gameObject.activeInHierarchy, Is.EqualTo(hasSave));

        var controls = new List<Button> { play, Field<Button>("_placeCard"), Field<Button>("_classCard") };
        if (hasSave)
        {
            Assert.That(InSafe(cont).yMin, Is.GreaterThan(InSafe(play).yMax));
            Assert.That(InSafe(cont).center.x, Is.EqualTo(InSafe(play).center.x).Within(0.01f));
            controls.Add(cont);
        }

        var occupied = new List<Rect> { preview, InSafe(Field<TMP_Text>("_className").rectTransform) };
        foreach (Button button in controls)
        {
            Rect rect = InSafe(button);
            Assert.That(rect.height, Is.GreaterThanOrEqualTo(48f), button.name);
            Assert.That(rect.width, Is.GreaterThanOrEqualTo(48f), button.name);

            foreach (Rect other in occupied)
            {
                Assert.That(rect.Overlaps(other), Is.False, button.name);
            }

            occupied.Add(rect);
        }

        foreach (Rect rect in occupied)
        {
            Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(rect.xMax, Is.LessThanOrEqualTo(width));
            Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(tabs.yMax));
            Assert.That(rect.yMax, Is.LessThanOrEqualTo(top.yMin));
        }
    }

    // ---- Picks resolution ------------------------------------------------------------------------

    [Test]
    public void Picks_Fresh_JungleAndRanger()
    {
        Enable();

        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle));
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Ranger));
    }

    [Test]
    public void Picks_LockedPlace_FallsBack()
    {
        _profiles.Adopt(PlayerProfile.Default.WithSelection(Ranger, Wastes));
        Enable();

        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle));

        _profiles.Adopt(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Wastes));
        _menu.Draw();

        Assert.That(_menu.SelectedMode, Is.EqualTo(Wastes));
    }

    [Test]
    public void Picks_UnownedClass_FallsBack()
    {
        _roster = new ClassSelectRoster(new[] { Gravecaller, Oathbound });
        _profiles.Adopt(PlayerProfile.Default.WithSelection(Gravecaller, Jungle));
        Enable();

        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Oathbound));
    }

    // ---- Fixture ---------------------------------------------------------------------------------

    private void Enable(PlaceLookBook places = null, CharacterLookBook looks = null)
    {
        _menu.Construct(
            _pending,
            _saved,
            _loader,
            new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath)),
            _catalog,
            _profiles,
            _roster,
            FindPreview(),
            looks,
            places: places);

        InvokeMenu("OnEnable");

        var classSelect = Field<ClassSelectPresenter>("_classSelect");
        classSelect.Construct(_pending, _catalog, _loader, new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath)), _profiles, _roster);
    }

    private void InvokeMenu(string method) =>
        typeof(MenuPresenter).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_menu, null);

    private CharacterPreview FindPreview()
    {
        foreach (GameObject root in _scene.GetRootGameObjects())
        {
            var preview = root.GetComponentInChildren<CharacterPreview>(true);

            if (preview != null)
            {
                return preview;
            }
        }

        return null;
    }

    private void Layout(Vector2 areaDp)
    {
        var canvas = (RectTransform)_menu.transform;
        canvas.anchorMin = canvas.anchorMax = canvas.pivot = Vector2.zero;
        canvas.anchoredPosition = Vector2.zero;
        canvas.sizeDelta = areaDp;

        _safe.anchorMin = Vector2.zero;
        _safe.anchorMax = Vector2.zero;
        _safe.pivot = Vector2.zero;
        _safe.anchoredPosition = Vector2.zero;
        _safe.sizeDelta = areaDp;

        _menu.Layout(1f, _saved.IsPresent);
    }

    private ContentCatalog Catalog()
    {
        var jungle = AssetDatabase.LoadAssetAtPath<ModeDefinition>(JunglePath);
        var wastes = UnityEngine.Object.Instantiate(jungle);
        _made.Add(wastes);

        var serialized = new SerializedObject(wastes);
        serialized.FindProperty("_id").stringValue = Wastes.Value;
        serialized.FindProperty("_nameKey").stringValue = "mode.wastes.name";
        serialized.FindProperty("_unlockedBy").stringValue = Jungle.Value;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var enemies = new List<EnemySpec>();

        foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
        {
            enemies.Add(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)).ToSpec());
        }

        return new ContentCatalog(
            new[]
            {
                Character(OathboundPath),
                Character(GravecallerPath),
                Character(RangerPath),
            },
            enemies,
            new[] { jungle.ToSpec(), wastes.ToSpec() });
    }

    private static CharacterSpec Character(string path)
    {
        var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);

        Assert.That(definition, Is.Not.Null, $"No CharacterDefinition at {path}.");

        return definition.ToSpec();
    }

    private static RunSnapshot Snapshot(int stageIndex) => new RunSnapshot(
        RunSnapshot.CurrentVersion,
        Jungle,
        Ranger,
        seed: 4_242,
        stageIndex: stageIndex,
        random: default,
        playerHp: 62f,
        playerShield: 9f,
        runTime: 412.5f,
        writtenAt: new DateTimeOffset(2026, 10, 15, 10, 0, 0, TimeSpan.Zero),
        level: 1,
        xp: 0f,
        pendingLevelUps: 0,
        takenNodeIds: Array.Empty<ContentId>(),
        manualSkillIds: new ContentId[Soulvail.Core.Combat.SkillRunner.MaxManualSlots],
        default,
        Array.Empty<ContentId>(),
        Array.Empty<ContentId>(),
        Array.Empty<ContentId>());

    private T Field<T>(string name) where T : UnityEngine.Object
    {
        var value = _fields.FindProperty(name).objectReferenceValue as T;
        Assert.That(value, Is.Not.Null, $"{name} is not wired in Menu.unity.");

        return value;
    }

    private static Button[] Tabs(TabBar bar) =>
        (Button[])typeof(TabBar).GetField("_tabs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bar);

    private static TMP_Text[] Labels(TabBar bar) =>
        (TMP_Text[])typeof(TabBar).GetField("_labels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bar);

    private static string SpriteFile(Button button)
    {
        return System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(((Image)button.targetGraphic).sprite));
    }

    private Rect InSafe(Button button) => InSafe((RectTransform)button.transform);

    private Rect InSafe(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector3 min = _safe.InverseTransformPoint(corners[0]);
        Vector3 max = _safe.InverseTransformPoint(corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private sealed class RecordingLoader : SceneLoader
    {
        public List<string> Asked { get; } = new List<string>();

        public override Task LoadAsync(string sceneName)
        {
            Asked.Add(sceneName);

            return Task.CompletedTask;
        }
    }
}
