using System;
using System.Collections.Generic;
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
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-13b: Unified <c>Heroes</c> tab (<see cref="HeroesTabPresenter"/>, <see cref="HeroStripView"/>,
/// <see cref="HeroDetailCard"/>) on the real <c>Menu.unity</c>.
/// </summary>
[TestFixture]
public sealed class HeroesTabTests
{
    private const string ScenePath = "Assets/_Project/Scenes/Menu.unity";
    private const string EnglishPath = "Assets/_Project/Data/Localisation/English.asset";
    private const string JunglePath = "Assets/_Project/Data/Modes/Jungle.asset";
    private const string RangerPath = "Assets/_Project/Data/Characters/Ranger.asset";
    private const string OathboundPath = "Assets/_Project/Data/Characters/Oathbound.asset";
    private const string BeastmasterPath = "Assets/_Project/Data/Characters/Beastmaster.asset";
    private const string GravecallerPath = "Assets/_Project/Data/Characters/Gravecaller.asset";

    private static readonly ContentId Ranger = new ContentId("character.ranger");
    private static readonly ContentId Oathbound = new ContentId("character.oathbound");
    private static readonly ContentId Beastmaster = new ContentId("character.beastmaster");
    private static readonly ContentId Gravecaller = new ContentId("character.gravecaller");

    private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

    private Scene _scene;
    private MenuPresenter _menu;
    private HeroesTabPresenter _tab;
    private HeroStripView _strip;
    private HeroDetailCard _card;
    private CharacterPreview _preview;
    private ProfileStore _profiles;
    private PendingRun _pending;
    private SavedRun _saved;
    private RecordingLoader _loader;
    private ILocalizer _localizer;
    private CharacterLookBook _looks;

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

        _tab = (HeroesTabPresenter)new SerializedObject(_menu).FindProperty("_heroesTab").objectReferenceValue;
        Assert.That(_tab, Is.Not.Null, "MenuPresenter._heroesTab is not wired in Menu.unity.");

        var tabFields = new SerializedObject(_tab);
        _strip = (HeroStripView)tabFields.FindProperty("_strip").objectReferenceValue;
        _card = (HeroDetailCard)tabFields.FindProperty("_detailCard").objectReferenceValue;
        Assert.That(_strip, Is.Not.Null, "HeroesTabPresenter._strip is not wired.");
        Assert.That(_card, Is.Not.Null, "HeroesTabPresenter._detailCard is not wired.");

        _preview = FindPreview();
        _profiles = new ProfileStore(new InMemorySaveStore());
        _pending = new PendingRun();
        _saved = new SavedRun();
        _loader = new RecordingLoader();
        _localizer = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath));
        _looks = new CharacterLookBook(new Dictionary<ContentId, CharacterLook>
        {
            [Ranger] = LookOf(RangerPath),
            [Oathbound] = LookOf(OathboundPath),
            [Beastmaster] = LookOf(BeastmasterPath),
            [Gravecaller] = LookOf(GravecallerPath),
        });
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

    // ---- Rule 1: Roster order and cyan focus rim -------------------------------------------------

    [Test]
    public void HeroesTab_RespectsRosterAndCyanFocus()
    {
        ContentCatalog catalog = Catalog(Character(RangerPath), Character(OathboundPath), Character(GravecallerPath));
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound });
        ConfigureAndOpen(catalog, roster, Ranger);

        Assert.That(_strip.Tiles.Count, Is.EqualTo(2));
        Assert.That(_strip.Tiles[0].Id, Is.EqualTo(Ranger));
        Assert.That(_strip.Tiles[1].Id, Is.EqualTo(Oathbound));
        Assert.That(_strip.Tiles[0].Rim.gameObject.activeSelf, Is.True);
        Assert.That(_strip.Tiles[0].Rim.color, Is.EqualTo(Palette.Player));
        Assert.That(_strip.Tiles[1].Rim.gameObject.activeSelf, Is.False);
    }

    // ---- Rule 3: Stage drag rotates CharacterPreview without changing inspected hero -------------

    [Test]
    public void HeroesTab_DragStage_RotatesPreview()
    {
        ContentCatalog catalog = Catalog(Character(RangerPath), Character(OathboundPath));
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound });
        ConfigureAndOpen(catalog, roster, Ranger);

        var look = new CharacterLook(new GameObject("DummyHeroBody"));
        _made.Add(look.Body);
        _preview.Show(look);

        float beforeYaw = _preview.Body.transform.localEulerAngles.y;
        var stage = (RawImage)new SerializedObject(_tab).FindProperty("_stagePreview").objectReferenceValue;
        var pointer = new PointerEventData(EventSystem.current)
        {
            pointerPress = stage.gameObject,
            delta = new Vector2(80f, 0f),
        };

        _tab.OnBeginDrag(pointer);
        _tab.OnDrag(pointer);
        _tab.OnEndDrag(pointer);

        float afterYaw = _preview.Body.transform.localEulerAngles.y;
        Assert.That(Mathf.DeltaAngle(beforeYaw, afterYaw), Is.Not.EqualTo(0f).Within(0.01f));
        Assert.That(_tab.Inspected, Is.EqualTo(Ranger));
    }

    // ---- Rule 4: Detail card low-text stats & "Special move" -------------------------------------

    [Test]
    public void HeroesTab_DetailCard_UsesSpecialMove()
    {
        CharacterSpec ranger = Character(RangerPath);
        ContentCatalog catalog = Catalog(ranger);
        var roster = new ClassSelectRoster(new[] { Ranger });
        ConfigureAndOpen(catalog, roster, Ranger);

        var cardFields = new SerializedObject(_card);
        Assert.That(TextOf(cardFields, "_hpValue"), Is.EqualTo(Mathf.RoundToInt(ranger.MaxHp).ToString()));
        Assert.That(TextOf(cardFields, "_dmgValue"), Is.EqualTo(Mathf.RoundToInt(ranger.Weapon.Damage).ToString()));
        Assert.That(TextOf(cardFields, "_spdValue"), Is.EqualTo(ranger.Movement.Speed.ToString("0.#")));
        Assert.That(TextOf(cardFields, "_spaceHeading"), Is.EqualTo("Special move"));
        Assert.That(TextOf(cardFields, "_attackHeading"), Is.EqualTo("Basic attack"));
    }

    // ---- Rule 5: Select owned picks & raises Picked ----------------------------------------------

    [Test]
    public void HeroesTab_SelectOwned_PicksAndRaises()
    {
        CharacterSpec ranger = Character(RangerPath);
        CharacterSpec beastmaster = CharacterWithUnlock(BeastmasterPath, 0, 0);
        ContentCatalog catalog = Catalog(ranger, beastmaster);
        var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster });

        _profiles.Pick(Ranger, new ContentId("mode.jungle"));
        ConfigureAndOpen(catalog, roster, Beastmaster);

        // Opening on Beastmaster preserves SelectedCharacterId until Picked.
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));

        ContentId picked = default;
        _tab.Picked += id => picked = id;

        CtaButton().onClick.Invoke();

        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(picked, Is.EqualTo(Beastmaster));
    }

    // ---- Rule 6: Unlock guards double-taps, spends once, raises Unlocked, redraws owned ----------

    [Test]
    public void HeroesTab_Unlock_SpendsOnceRefreshes()
    {
        CharacterSpec ranger = Character(RangerPath);
        CharacterSpec beastmaster = CharacterWithUnlock(BeastmasterPath, 150, 0);
        ContentCatalog catalog = Catalog(ranger, beastmaster);
        var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster });

        _profiles.Adopt(PlayerProfile.Default.WithShards(240));
        ConfigureAndOpen(catalog, roster, Beastmaster);

        int unlockedEvents = 0;
        _tab.Unlocked += () => unlockedEvents++;

        Button cta = CtaButton();
        Assert.That(cta.interactable, Is.True);

        // Double-tap in the same frame: spent once, balance 90, Unlocked raised once.
        cta.onClick.Invoke();
        cta.onClick.Invoke();

        Assert.That(_profiles.Current.Shards, Is.EqualTo(90));
        Assert.That(unlockedEvents, Is.EqualTo(1));
        Assert.That(TextOf(new SerializedObject(_card), "_ctaLabel"), Is.EqualTo("Select"));
        Assert.That(cta.interactable, Is.True);
    }

    // ---- Rule 5: Insufficient Shards or deed-only lock disables CTA ------------------------------

    [Test]
    public void HeroesTab_LockedOrPoor_DisablesCta([Values(true, false)] bool deedOnly)
    {
        CharacterSpec ranger = Character(RangerPath);
        CharacterSpec lockedHero = deedOnly
            ? CharacterWithUnlock(BeastmasterPath, 0, 20)
            : CharacterWithUnlock(BeastmasterPath, 150, 0);
        ContentCatalog catalog = Catalog(ranger, lockedHero);
        var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster });

        _profiles.Adopt(PlayerProfile.Default.WithShards(50));
        ConfigureAndOpen(catalog, roster, Beastmaster);

        Assert.That(CtaButton().interactable, Is.False);
    }

    // ---- UI-14b Rule 1: Inspected tile rim & label use Palette.Player, others Palette.Neutral --

    [Test]
    public void HeroStripView_Show_HighlightsInspectedInPlayerCyan()
    {
        var items = new[]
        {
            new HeroStripItem(Ranger, "Ranger", null, false, true, true, 0),
            new HeroStripItem(Oathbound, "Oathbound", null, false, false, false, 150),
            new HeroStripItem(Beastmaster, "Beastmaster", null, false, true, false, 0),
            new HeroStripItem(Gravecaller, "Gravecaller", null, false, false, false, 0),
        };

        _strip.Show(items, Oathbound);

        Assert.That(_strip.Tiles.Count, Is.EqualTo(4));

        for (int i = 0; i < 4; i++)
        {
            Color expected = i == 1 ? Palette.Player : Palette.Neutral;
            Assert.That(_strip.Tiles[i].Rim.gameObject.activeSelf, Is.EqualTo(i == 1));
            Assert.That(_strip.Tiles[i].Rim.color, Is.EqualTo(expected));
            Assert.That(_strip.Tiles[i].NameLabel.color, Is.EqualTo(expected));
        }
    }

    // ---- UI-14b Rule 2: 360° rotate hint active iff CharacterLook.Body != null -----------------

    [Test]
    public void HeroesTabPresenter_Open_ShowsRotateHintOnlyWhenBodyPresent()
    {
        var dummyBody = new GameObject("DummyBody");
        _made.Add(dummyBody);

        var looks = new CharacterLookBook(new Dictionary<ContentId, CharacterLook>
        {
            [Ranger] = new CharacterLook(dummyBody),
            [Oathbound] = default,
        });

        ContentCatalog catalog = Catalog(Character(RangerPath), Character(OathboundPath));
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound });
        _menu.Construct(_pending, _saved, _loader, _localizer, catalog, _profiles, roster, _preview, looks);
        _tab.Configure(catalog, _profiles, roster, _preview, looks, _localizer);

        var rotateHint = (GameObject)new SerializedObject(_tab).FindProperty("_rotateHint").objectReferenceValue;
        Assert.That(rotateHint, Is.Not.Null, "HeroesTabPresenter._rotateHint is not wired in Menu.unity.");

        _tab.Open(Ranger);
        Assert.That(rotateHint.activeSelf, Is.True);

        _tab.Open(Oathbound);
        Assert.That(rotateHint.activeSelf, Is.False);
    }

    // ---- UI-14b Rule 3: PICKED badge active with Palette.Player text ----------------------------

    [Test]
    public void HeroDetailCard_Show_DisplaysPickedBadgeInPlayerColor()
    {
        CharacterSpec ranger = Character(RangerPath);
        ContentCatalog catalog = Catalog(ranger);
        var roster = new ClassSelectRoster(new[] { Ranger });
        _profiles.Pick(Ranger, new ContentId("mode.jungle"));
        ConfigureAndOpen(catalog, roster, Ranger);

        var tag = (TMP_Text)new SerializedObject(_card).FindProperty("_tag").objectReferenceValue;
        Assert.That(tag.gameObject.activeSelf, Is.True);
        Assert.That(tag.text, Is.EqualTo("PICKED"));
        Assert.That(tag.color, Is.EqualTo(Palette.Player));
    }

    private void ConfigureAndOpen(ContentCatalog catalog, ClassSelectRoster roster, ContentId initial)
    {
        _menu.Construct(_pending, _saved, _loader, _localizer, catalog, _profiles, roster, _preview, _looks);
        _tab.Configure(catalog, _profiles, roster, _preview, _looks, _localizer);
        _tab.Open(initial);
    }

    private Button CtaButton() =>
        (Button)new SerializedObject(_card).FindProperty("_cta").objectReferenceValue;

    private static string TextOf(SerializedObject obj, string prop) =>
        ((TMP_Text)obj.FindProperty(prop).objectReferenceValue).text;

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

        Assert.Fail("Menu.unity has no CharacterPreview.");
        return null;
    }

    private static ContentCatalog Catalog(params CharacterSpec[] characters)
    {
        var jungle = AssetDatabase.LoadAssetAtPath<ModeDefinition>(JunglePath);
        Assert.That(jungle, Is.Not.Null, $"No ModeDefinition at {JunglePath}.");

        var enemies = new List<EnemySpec>();

        foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
        {
            enemies.Add(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)).ToSpec());
        }

        return new ContentCatalog(characters, enemies, new[] { jungle.ToSpec() });
    }

    private static CharacterSpec Character(string path)
    {
        var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
        Assert.That(definition, Is.Not.Null, $"No CharacterDefinition at {path}.");
        return definition.ToSpec();
    }

    private CharacterSpec CharacterWithUnlock(string path, int shardPrice, int deedStage)
    {
        var source = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
        Assert.That(source, Is.Not.Null, $"No CharacterDefinition at {path}.");

        CharacterDefinition clone = UnityEngine.Object.Instantiate(source);
        _made.Add(clone);

        var serialized = new SerializedObject(clone);
        serialized.FindProperty("_unlockShardPrice").intValue = shardPrice;
        serialized.FindProperty("_unlockDeedStage").intValue = deedStage;
        serialized.FindProperty("_unlockDeedBossId").stringValue = string.Empty;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return clone.ToSpec();
    }

    private static CharacterLook LookOf(string path)
    {
        var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
        Assert.That(definition, Is.Not.Null, $"No CharacterDefinition at {path}.");
        return definition.ToLook();
    }

    private sealed class RecordingLoader : SceneLoader
    {
        public override Task LoadAsync(string sceneName) => Task.CompletedTask;
    }
}
