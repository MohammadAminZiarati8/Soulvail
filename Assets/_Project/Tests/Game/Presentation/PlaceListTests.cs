using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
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
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-13c: the redesigned Places tab on <c>Menu.unity</c> — pooled <see cref="PlaceCardView"/>
/// cards inside a <see cref="ScrollRect"/>, <see cref="Palette.Player"/> picked border + badge,
/// finished/best/locked/soon states, and Place pill refresh on tap.
/// </summary>
[TestFixture]
public sealed class PlaceListTests
{
    private const string ScenePath = "Assets/_Project/Scenes/Menu.unity";
    private const string EnglishPath = "Assets/_Project/Data/Localisation/English.asset";
    private const string JunglePath = "Assets/_Project/Data/Modes/Jungle.asset";
    private const string SunscarPath = "Assets/_Project/Data/Modes/Sunscar.asset";
    private const string RangerPath = "Assets/_Project/Data/Characters/Ranger.asset";
    private const string BeastmasterPath = "Assets/_Project/Data/Characters/Beastmaster.asset";
    private const string JungleArt = "Assets/_Project/Art/UI/Home/PlaceCard_Jungle.png";
    private const string SoonArt = "Assets/_Project/Art/UI/Home/PlaceCard_Soon.png";

    private static readonly ContentId Ranger = new ContentId("character.ranger");
    private static readonly ContentId Beastmaster = new ContentId("character.beastmaster");
    private static readonly ContentId Jungle = new ContentId("mode.jungle");
    private static readonly ContentId Sunscar = new ContentId("mode.sunscar");
    private static readonly ContentId Unlisted = new ContentId("mode.unlisted");

    private Scene _scene;
    private MenuPresenter _menu;
    private SerializedObject _fields;
    private PendingRun _pending;
    private RecordingLoader _loader;
    private ProfileStore _profiles;
    private ContentCatalog _catalog;
    private ILocalizer _words;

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
        _fields = new SerializedObject(_menu);

        _pending = new PendingRun();
        _loader = new RecordingLoader();
        _profiles = new ProfileStore(new InMemorySaveStore());
        _profiles.Adopt(PlayerProfile.Default);
        _words = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath));
        _catalog = Catalog(withSecond: false, withUnlisted: false);
    }

    [TearDown]
    public void CloseMenu() => EditorSceneManager.CloseScene(_scene, true);

    [Test]
    public void PlaceList_RendersListedAndSoonAndReusesPool()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: true);
        Enable(Pictures());
        OpenPlaces();

        Assert.That(List().Cards.Count, Is.EqualTo(3));
        Assert.That(List().Cards[0].Id, Is.EqualTo(Jungle));
        Assert.That(List().Cards[1].Id, Is.EqualTo(Sunscar));
        Assert.That(List().Cards[2].State, Is.EqualTo(PlaceCardState.Soon));
        Assert.That(List().Cards[2].TitleLabel.text, Is.EqualTo("MORE PLACES COMING"));

        PlaceCardView first = List().Cards[0];
        PlaceCardView second = List().Cards[1];
        PlaceCardView third = List().Cards[2];

        List().Show(_profiles.Current, Jungle);

        Assert.That(List().Cards.Count, Is.EqualTo(3));
        Assert.That(List().Cards[0], Is.SameAs(first));
        Assert.That(List().Cards[1], Is.SameAs(second));
        Assert.That(List().Cards[2], Is.SameAs(third));
    }

    [Test]
    public void PlaceList_PickedPlace_ShowsCyanBorderAndBadge()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Jungle));
        Enable(Pictures());
        OpenPlaces();

        PlaceCardView picked = List().Cards[0];
        PlaceCardView other = List().Cards[1];
        PlaceCardView soon = List().Cards[2];

        Assert.That(picked.IsPicked, Is.True);
        Assert.That(picked.Border.gameObject.activeSelf, Is.True);
        Assert.That(picked.Border.color, Is.EqualTo(Palette.Player));
        Assert.That(picked.PickedBadge.activeSelf, Is.True);
        Assert.That(picked.PickedLabel.text, Is.EqualTo("PICKED"));
        Assert.That(picked.PickedLabel.color, Is.EqualTo(Palette.Player));

        Assert.That(other.IsPicked, Is.False);
        Assert.That(other.Border.gameObject.activeSelf, Is.False);
        Assert.That(other.PickedBadge.activeSelf, Is.False);
        Assert.That(soon.Border.gameObject.activeSelf, Is.False);
        Assert.That(soon.PickedBadge.activeSelf, Is.False);
    }

    [Test]
    public void PlaceList_FinishedAndBest_ShowExpectedStatus()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default
            .WithBestStage(Jungle, 30)
            .WithFinished(Jungle)
            .WithBestStage(Sunscar, 6));
        Enable(Pictures());
        OpenPlaces();

        PlaceCardView jungle = List().Cards[0];
        PlaceCardView sunscar = List().Cards[1];

        Assert.That(jungle.StatusLabel.gameObject.activeSelf, Is.True);
        Assert.That(jungle.StatusLabel.text, Is.EqualTo("Finished"));
        Assert.That(jungle.StatusLabel.color, Is.EqualTo(Palette.Essence));

        Assert.That(sunscar.StatusLabel.gameObject.activeSelf, Is.True);
        Assert.That(sunscar.StatusLabel.text, Is.EqualTo("Best: stage 6 / 30"));
        Assert.That(sunscar.StatusLabel.color, Is.EqualTo(Palette.Neutral));

        _profiles.Adopt(PlayerProfile.Default);
        Enable(Pictures());
        OpenPlaces();

        Assert.That(List().Cards[0].StatusLabel.gameObject.activeSelf, Is.False);
    }

    [Test]
    public void PlaceList_LockedAndSoon_IgnoreTaps()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        Enable(Pictures());
        OpenPlaces();

        PlaceCardView locked = List().Cards[1];
        PlaceCardView soon = List().Cards[2];
        var tapped = new List<ContentId>();
        List().Tapped += tapped.Add;

        Assert.That(locked.State, Is.EqualTo(PlaceCardState.Locked));
        Assert.That(locked.LockIcon.gameObject.activeSelf, Is.True);
        Assert.That(locked.StatusLabel.gameObject.activeSelf, Is.True);
        Assert.That(locked.StatusLabel.text, Is.EqualTo("Finish Jungle to open"));
        Assert.That(locked.Art.color, Is.EqualTo(Palette.NodeLocked));
        Assert.That(locked.Button.interactable, Is.False);

        Assert.That(soon.State, Is.EqualTo(PlaceCardState.Soon));
        Assert.That(soon.Art.sprite, Is.SameAs(Art(SoonArt)));
        Assert.That(soon.Art.color.a, Is.EqualTo(PlaceCardView.SoonAlpha).Within(0.001f));
        Assert.That(soon.LockIcon.gameObject.activeSelf, Is.False);
        Assert.That(soon.Button.interactable, Is.False);

        locked.Button.onClick.Invoke();
        soon.Button.onClick.Invoke();

        Assert.That(tapped, Is.Empty);
        Assert.That(_profiles.Current.SelectedModeId, Is.Not.EqualTo(Sunscar));
        Assert.That(List().gameObject.activeSelf, Is.True);
    }

    [Test]
    public void StaleCardsCannotUndoANewerHeroOrPlacePick()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster })
            .WithFinished(Jungle).WithSelection(Ranger, Jungle));
        Enable(Pictures());
        OpenPlaces();
        _profiles.Pick(Beastmaster, Jungle);
        List().Cards[1].Button.onClick.Invoke();
        Assert.That(_profiles.Persisted.Value.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_profiles.Persisted.Value.SelectedModeId, Is.EqualTo(Sunscar));

        var select = Field<ClassSelectPresenter>("_classSelect");
        select.Open(Ranger);
        _profiles.Pick(Beastmaster, Jungle);
        typeof(ClassSelectPresenter).GetMethod("OnCardChosen", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(select, new object[] { Ranger });
        Assert.That(_profiles.Persisted.Value.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(_profiles.Persisted.Value.SelectedModeId, Is.EqualTo(Jungle));

        _profiles.Pick(Beastmaster, Sunscar);
        Field<Button>("_descend").onClick.Invoke();
        Assert.That(_pending.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_pending.ModeId, Is.EqualTo(Sunscar));
        Assert.That(_profiles.Persisted.Value.SelectedModeId, Is.EqualTo(Sunscar));
    }

    [Test]
    public void PlaceList_OpenTap_UpdatesSelectionAndPlayPill()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Jungle));
        Enable(Pictures());
        OpenPlaces();

        ContentId tapped = default;
        List().Tapped += id => tapped = id;

        List().Cards[1].Button.onClick.Invoke();

        Assert.That(tapped, Is.EqualTo(Sunscar));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Sunscar));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Sunscar));
        Assert.That(Field<TMP_Text>("_placeName").text, Is.EqualTo("The Sunscar"));
        Assert.That(List().gameObject.activeSelf, Is.False);
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(_pending.IsSet, Is.False);
        Assert.That(_loader.Asked, Is.Empty);
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void CampaignCards_JungleClearOpensSunscarAndBothPicksKeepBeastmaster(string locale)
    {
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        _words = new TableLocalizer(new[] { english, pseudo }, locale);
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster })
            .WithBestStage(Jungle, 30).WithSelection(Beastmaster, Sunscar));
        Enable(new PlaceLookBook(new Dictionary<ContentId, Sprite>
        {
            [Jungle] = AssetDatabase.LoadAssetAtPath<ModeDefinition>(JunglePath).Picture,
            [Sunscar] = AssetDatabase.LoadAssetAtPath<ModeDefinition>(SunscarPath).Picture,
        }));
        OpenPlaces();

        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle), "A stale selection cannot bypass the completion gate.");
        Assert.That(List().Cards.Count, Is.EqualTo(3));
        PlaceCardView jungle = List().Cards[0];
        PlaceCardView sunscar = List().Cards[1];
        PlaceCardView soon = List().Cards[2];
        Assert.That(jungle.Id, Is.EqualTo(Jungle));
        Assert.That(jungle.Border.color, Is.EqualTo(Palette.Player));
        Assert.That(jungle.StatusLabel.text, Is.EqualTo(_words.Format(new LocKey("ui.places.best"), 30, 30)));
        Assert.That(sunscar.Id, Is.EqualTo(Sunscar));
        Assert.That(sunscar.State, Is.EqualTo(PlaceCardState.Locked));
        Assert.That(sunscar.Border.gameObject.activeSelf, Is.False);
        Assert.That(sunscar.StatusLabel.text, Is.EqualTo(_words.Format(new LocKey("ui.places.locked"),
            _words.Get(_catalog.Mode(Jungle).NameKey))));
        Assert.That(soon.TitleLabel.text, Is.EqualTo(_words.Get(new LocKey("ui.places.soon")).ToUpperInvariant()));
        sunscar.Button.onClick.Invoke();
        soon.Button.onClick.Invoke();
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Places));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle));

        jungle.Button.onClick.Invoke();
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        _profiles.Adopt(_profiles.Current.WithFinished(Jungle).WithBestStage(Sunscar, 12));
        OpenPlaces();
        Assert.That(jungle.StatusLabel.text, Is.EqualTo(_words.Get(new LocKey("ui.places.finished"))));
        Assert.That(sunscar.State, Is.EqualTo(PlaceCardState.Open));
        Assert.That(sunscar.StatusLabel.text, Is.EqualTo(_words.Format(new LocKey("ui.places.best"), 12, 30)));
        sunscar.Button.onClick.Invoke();
        Assert.That(Field<TabBar>("_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Sunscar));
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Beastmaster));
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Sunscar));
        OpenPlaces();
        Assert.That(jungle.Border.gameObject.activeSelf, Is.False);
        Assert.That(sunscar.Border.gameObject.activeSelf, Is.True);
        Assert.That(sunscar.Border.color, Is.EqualTo(Palette.Player));
        Assert.That(sunscar.PickedBadge.activeSelf, Is.True);
    }

    [Test]
    public void PlaceCardView_Show_SelectedUsesPlayerBorderAndPickedBadge()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<PlaceCardView>("Assets/_Project/Prefabs/UI/PlaceCard.prefab");
        Assert.That(prefab, Is.Not.Null);

        PlaceCardView card = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var model = new PlaceCardModel(
                Jungle,
                "The Jungle",
                Art(JungleArt),
                PlaceCardState.Open,
                isPicked: true,
                pickedText: "Picked",
                statusText: "Best: stage 18 / 30",
                isFinished: false);

            card.Show(model);

            Assert.That(card.Border.gameObject.activeSelf, Is.True);
            Assert.That(card.Border.color, Is.EqualTo(Palette.Player));
            Assert.That(card.PickedBadge.activeSelf, Is.True);
            Assert.That(card.PickedLabel.text, Is.EqualTo("PICKED"));
            Assert.That(card.TitleLabel.text, Is.EqualTo("THE JUNGLE"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(card.gameObject);
        }
    }

    [Test]
    public void PlaceCardView_Show_LockedOrSoon_IgnoresTap()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<PlaceCardView>("Assets/_Project/Prefabs/UI/PlaceCard.prefab");
        Assert.That(prefab, Is.Not.Null);

        PlaceCardView card = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var tapped = new List<ContentId>();
            card.Tapped += tapped.Add;

            card.Show(new PlaceCardModel(
                Sunscar,
                "The Sunscar",
                Art(JungleArt),
                PlaceCardState.Locked,
                isPicked: false,
                pickedText: string.Empty,
                statusText: "Finish Jungle to open",
                isFinished: false));

            Assert.That(card.Button.interactable, Is.False);
            card.Button.onClick.Invoke();
            Assert.That(tapped, Is.Empty);

            card.Show(new PlaceCardModel(
                default,
                "More places coming",
                Art(SoonArt),
                PlaceCardState.Soon,
                isPicked: false,
                pickedText: string.Empty,
                statusText: string.Empty,
                isFinished: false));

            Assert.That(card.Button.interactable, Is.False);
            card.Button.onClick.Invoke();
            Assert.That(tapped, Is.Empty);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(card.gameObject);
        }
    }

    [Test]
    public void PlaceList_Show_PoolsCompactCardsWithoutDuplicateTitle()
    {
        _catalog = Catalog(withSecond: true, withUnlisted: false);
        _profiles.Adopt(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Jungle));
        Enable(Pictures());
        OpenPlaces();

        PlaceList list = List();
        Assert.That(list.Cards.Count, Is.EqualTo(3));
        Assert.That(list.Cards[0].Border.gameObject.activeSelf, Is.True);
        Assert.That(list.Cards[0].Border.color, Is.EqualTo(Palette.Player));

        for (int i = 0; i < list.Cards.Count; i++)
        {
            var layout = list.Cards[i].GetComponent<LayoutElement>();
            Assert.That(layout, Is.Not.Null);
            Assert.That(layout.minHeight, Is.EqualTo(96f));
            Assert.That(layout.preferredHeight, Is.EqualTo(96f));
        }

        Assert.That(list.GetComponent<Image>(), Is.Null);
        Assert.That(list.transform.Find("Title"), Is.Null);

        var scroll = list.GetComponentInChildren<ScrollRect>(true);
        Assert.That(scroll, Is.Not.Null);
        var scrollRect = (RectTransform)scroll.transform;
        Assert.That(scrollRect.anchorMin, Is.EqualTo(Vector2.zero));
        Assert.That(scrollRect.anchorMax, Is.EqualTo(Vector2.one));
        Assert.That(scrollRect.anchoredPosition, Is.EqualTo(Vector2.zero));
        Assert.That(scrollRect.sizeDelta, Is.EqualTo(Vector2.zero));
    }

    // ---- Fixture ---------------------------------------------------------------------------------

    private PlaceList List() => Field<PlaceList>("_places");

    private static Sprite Art(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Assert.That(sprite, Is.Not.Null, $"{path} is not a sprite.");

        return sprite;
    }

    private static PlaceLookBook Pictures() => new PlaceLookBook(new Dictionary<ContentId, Sprite>
    {
        [Jungle] = Art(JungleArt),
        [Sunscar] = Art(JungleArt),
    });

    private void Enable(PlaceLookBook pictures = null)
    {
        var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster });
        _menu.Construct(_pending, new SavedRun(), _loader, _words, _catalog, _profiles, roster, places: pictures);

        typeof(MenuPresenter).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_menu, null);

        Field<ClassSelectPresenter>("_classSelect").Construct(_pending, _catalog, _loader, _words, _profiles, roster);
    }

    private void OpenPlaces() => Field<Button>("_placeCard").onClick.Invoke();

    private static ContentCatalog Catalog(bool withSecond, bool withUnlisted)
    {
        var ranger = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(RangerPath);
        var beastmaster = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(BeastmasterPath);
        var jungle = AssetDatabase.LoadAssetAtPath<ModeDefinition>(JunglePath).ToSpec();
        var enemies = new List<EnemySpec>();

        foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
        {
            enemies.Add(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)).ToSpec());
        }

        var modes = new List<ModeSpec> { jungle };

        if (withSecond)
        {
            modes.Add(AssetDatabase.LoadAssetAtPath<ModeDefinition>(SunscarPath).ToSpec());
        }

        if (withUnlisted)
        {
            modes.Add(MakeMode(Unlisted, "mode.descent.name", unlockedBy: default, isListed: false));
        }

        return new ContentCatalog(new[] { ranger.ToSpec(), beastmaster.ToSpec() }, enemies, modes);
    }

    private static ModeSpec MakeMode(ContentId id, string nameKey, ContentId unlockedBy, bool isListed) => new ModeSpec(
        id,
        new LocKey(nameKey),
        startingStage: 1,
        isEndless: false,
        finalStage: 30,
        new ScalingSpec(
            new BudgetCurve(40f, 12f, 0.9f),
            new WaveCurve(2, 5, 2, 5),
            new ConcurrencyCurve(10, 2),
            new StatCurve(0.06f, 4f, 1, 1),
            new StatCurve(0.035f, 3f, 1, 1),
            new StatCurve(0.02f, 1.3f, 5, 0)),
        new XpCurve(20f, 12f, 1.4f),
        Array.Empty<RosterEntry>(),
        unlockedBy: unlockedBy,
        isListed: isListed);

    private T Field<T>(string name) where T : UnityEngine.Object
    {
        var value = _fields.FindProperty(name).objectReferenceValue as T;
        Assert.That(value, Is.Not.Null, $"{name} is not wired in Menu.unity.");

        return value;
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
