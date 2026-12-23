using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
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
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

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
    private const string SunscarPath = "Assets/_Project/Data/Modes/Sunscar.asset";
    private const string RangerPath = "Assets/_Project/Data/Characters/Ranger.asset";
    private const string OathboundPath = "Assets/_Project/Data/Characters/Oathbound.asset";
    private const string BeastmasterPath = "Assets/_Project/Data/Characters/Beastmaster.asset";
    private const string DervishPath = "Assets/_Project/Data/Characters/Dervish.asset";
    private const string GravecallerPath = "Assets/_Project/Data/Characters/Gravecaller.asset";

    private static readonly ContentId Ranger = new ContentId("character.ranger");
    private static readonly ContentId Oathbound = new ContentId("character.oathbound");
    private static readonly ContentId Beastmaster = new ContentId("character.beastmaster");
    private static readonly ContentId Gravecaller = new ContentId("character.gravecaller");
    private static readonly ContentId Jungle = new ContentId("mode.jungle");
    private static readonly ContentId Sunscar = new ContentId("mode.sunscar");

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
        _profiles.Adopt(PlayerProfile.Default);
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

    [TestCase(817, 460)]
    [TestCase(914, 411)]
    public void Landscape_LeavesRoomForRotationAndTheDetailAction(int width, int height)
    {
        var safe = (RectTransform)_tab.transform.parent;
        safe.anchorMin = safe.anchorMax = Vector2.zero;
        safe.sizeDelta = new Vector2(width, height);
        OpenCampaignHeroes();
        _strip.Tiles[2].Button.onClick.Invoke();

        var fields = new SerializedObject(_tab);
        var stage = (RawImage)fields.FindProperty("_stagePreview").objectReferenceValue;
        var hint = (GameObject)fields.FindProperty("_rotateHint").objectReferenceValue;
        RectTransform bounds = (RectTransform)_tab.transform;
        Bounds strip = RectTransformUtility.CalculateRelativeRectTransformBounds(bounds, _strip.transform);
        Bounds card = RectTransformUtility.CalculateRelativeRectTransformBounds(bounds, _card.transform);
        Bounds preview = RectTransformUtility.CalculateRelativeRectTransformBounds(bounds, stage.transform);
        Assert.That(stage.rectTransform.rect.height, Is.GreaterThan(48f));
        Assert.That(preview.max.y, Is.LessThanOrEqualTo(strip.min.y + 0.01f));
        Assert.That(preview.max.x, Is.LessThan(card.min.x));
        Assert.That(preview.min.y, Is.GreaterThanOrEqualTo(bounds.rect.yMin));
        Assert.That(((RectTransform)hint.transform).offsetMax.y, Is.LessThanOrEqualTo(0f));
        Assert.That(((RectTransform)CtaButton().transform).rect.height, Is.GreaterThanOrEqualTo(48f));
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void LockedBeastmaster_InspectionShowsMovesAndBothRoutesWithoutPicking(string locale)
    {
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        _localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        var rows = (locale == "" ? english : pseudo).ToDictionary();
        _profiles.Adopt(PlayerProfile.Default.WithSelection(Ranger, Jungle).WithShards(4999));
        OpenCampaignHeroes();
        Assert.That(_strip.Tiles.Count, Is.EqualTo(3));
        HeroStripView.Tile tile = _strip.Tiles[2];
        Assert.That(tile.Id, Is.EqualTo(Beastmaster));
        tile.Button.onClick.Invoke();

        Assert.That(_tab.Inspected, Is.EqualTo(Beastmaster));
        Assert.That(tile.Rim.gameObject.activeSelf, Is.True);
        Assert.That(tile.PriceLabel.text, Is.EqualTo("5000"));
        var card = new SerializedObject(_card);
        Assert.That(TextOf(card, "_name"), Is.EqualTo(rows[new LocKey("character.beastmaster.name")]));
        Assert.That(TextOf(card, "_tag"), Is.EqualTo(rows[new LocKey("ui.heroes.locked")]));
        Assert.That(TextOf(card, "_attackName"), Is.EqualTo(rows[new LocKey("character.beastmaster.attack.name")]));
        Assert.That(TextOf(card, "_spaceName"), Is.EqualTo(rows[new LocKey("character.beastmaster.space.name")]));
        Assert.That(TextOf(card, "_lockReason"), Is.EqualTo(rows[new LocKey("ui.classselect.locked.jungleApex")]));
        Assert.That(TextOf(card, "_ctaLabel"), Is.EqualTo(rows[new LocKey("ui.classselect.unlock")]));
        Assert.That(TextOf(card, "_ctaPrice"), Is.EqualTo("5000"));
        Assert.That(((GameObject)card.FindProperty("_ctaPriceGroup").objectReferenceValue).activeSelf, Is.True);
        CharacterLook look = _looks.For(Beastmaster);
        Assert.That(look.AttackDescriptionKey, Is.EqualTo(new LocKey("character.beastmaster.attack.description")));
        Assert.That(look.SpaceDescriptionKey, Is.EqualTo(new LocKey("character.beastmaster.space.description")));
        Assert.That(AssetDatabase.GetAssetPath(look.SpaceIcon), Is.EqualTo("Assets/_Project/Art/UI/Icons/Icon_Swap.png"));

        Assert.That(CtaButton().interactable, Is.False);
        CtaButton().onClick.Invoke();
        Assert.That(_profiles.Current.Shards, Is.EqualTo(4999));
        Assert.That(_profiles.Current.UnlockedCharacterIds, Is.Empty);
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Ranger));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Heroes));
    }

    [TestCase("")]
    [TestCase(LocalisationSweepTests.PseudoLocale)]
    public void LockedDervish_InspectBothFansAndExactDeedWithoutBuyingOrPicking(string locale)
    {
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        _localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        var rows = (locale == "" ? english : pseudo).ToDictionary();
        CharacterSpec hero = Character(DervishPath);
        _looks = new CharacterLookBook(new Dictionary<ContentId, CharacterLook>
        {
            [Ranger] = LookOf(RangerPath),
            [hero.Id] = LookOf(DervishPath),
        });
        _profiles.Adopt(PlayerProfile.Default.WithSelection(Ranger, Jungle).WithShards(int.MaxValue));
        ConfigureAndOpen(Catalog(Character(RangerPath), hero), new ClassSelectRoster(new[] { Ranger, hero.Id }), Ranger);
        HeroStripView.Tile tile = _strip.Tiles[1];
        tile.Button.onClick.Invoke();
        Assert.That(_tab.Inspected, Is.EqualTo(hero.Id));
        Assert.That(tile.Lock.gameObject.activeSelf, Is.True);
        Assert.That(tile.PriceBadge.activeSelf, Is.False);
        Assert.That(_preview.Body.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("WarFan.")), Is.EqualTo(2));
        var card = new SerializedObject(_card);
        Assert.That(TextOf(card, "_name"), Is.EqualTo(rows[hero.NameKey]));
        Assert.That(TextOf(card, "_attackName"), Is.EqualTo(rows[_looks.For(hero.Id).AttackNameKey]));
        Assert.That(TextOf(card, "_spaceName"), Is.EqualTo(rows[_looks.For(hero.Id).SpaceNameKey]));
        Assert.That(TextOf(card, "_lockReason"), Is.EqualTo(rows[new LocKey("ui.classselect.locked.sunscarKing")]));
        if (locale == "")
            Assert.That(TextOf(card, "_lockReason"), Is.EqualTo("Defeat the Buried King in stage 30 of The Sunscar."));
        Assert.That(TextOf(card, "_ctaPrice"), Is.Empty);
        Assert.That(CtaButton().interactable, Is.False);
        CtaButton().onClick.Invoke();
        Assert.That(_profiles.Current.Shards, Is.EqualTo(int.MaxValue));
        Assert.That(_profiles.Current.UnlockedCharacterIds, Is.Empty);
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
    }

    [Test]
    public void Dervish_InspectAllRanksWithoutChangingSelection(
        [Values("", LocalisationSweepTests.PseudoLocale)] string locale, [Values] bool owned)
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var icons = boot.Resolve<SkillIconBook>();
        var hero = new ContentId("character.dervish");
        var english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(EnglishPath);
        var pseudo = AssetDatabase.LoadAssetAtPath<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        _localizer = new TableLocalizer(new[] { english, pseudo }, locale);
        var rows = (locale == "" ? english : pseudo).ToDictionary();
        _looks = boot.Resolve<CharacterLookBook>();
        var profile = PlayerProfile.Default.WithSelection(Ranger, Sunscar).WithFinished(Jungle);
        _profiles.Adopt(owned ? profile.WithFinished(Sunscar) : profile);
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound, Beastmaster, hero });
        _menu.Construct(_pending, _saved, _loader, _localizer, catalog, _profiles, roster, _preview, _looks, icons: icons);
        typeof(MenuPresenter).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_menu, null);
        OpenInfo();
        HeroStripView.Tile tile = _strip.Tiles.Single(t => t.Id == hero);
        tile.Button.onClick.Invoke();
        CharacterLook look = _looks.For(hero);
        Assert.That(tile.Portrait.sprite, Is.EqualTo(look.Portrait));
        Assert.That(tile.Lock.gameObject.activeSelf, Is.EqualTo(!owned));
        Assert.That(tile.PriceBadge.activeSelf, Is.False);
        var sheet = _card.GetComponentInChildren<HeroSheetView>();
        Assert.That(sheet, Is.Not.Null);
        var entries = sheet.Rows.Where(r => r.Kind == HeroSheetView.RowKind.Entry).ToArray();
        Assert.That(entries.Length, Is.EqualTo(11));
        Assert.That(entries[0].Icon.sprite, Is.EqualTo(look.Emblem));
        Assert.That(entries[0].Body.text, Is.EqualTo(rows[look.AttackDescriptionKey]));
        Assert.That(entries[1].Icon.sprite, Is.EqualTo(look.SpaceIcon));
        Assert.That(entries[1].Body.text, Is.EqualTo(rows[look.SpaceDescriptionKey]));
        Assert.That(catalog.TryGetTreeFor(hero, out SkillTreeSpec tree), Is.True);
        Assert.That(sheet.Rows.Where(r => r.Kind == HeroSheetView.RowKind.BranchName).Select(r => r.Title.text),
            Is.EqualTo(tree.Branches.Select(b => rows[b.NameKey])));
        int index = 2;
        foreach (SkillBranchSpec branch in tree.Branches)
        {
            for (int rank = 1; rank <= 3; rank++)
            {
                var entry = entries[index++];
                SkillSpec skill = catalog.Skill(branch.Tier(rank)[0]);
                Assert.That(entry.Icon.sprite, Is.Not.Null);
                Assert.That(entry.Icon.sprite, Is.EqualTo(icons.For(branch.Tier(1)[0])));
                Assert.That(entry.Title.text, Is.EqualTo(rows[skill.NameKey]));
                Assert.That(entry.Body.text, Is.EqualTo(rows[skill.DescriptionKey]));
                Assert.That(entry.Value.text, Is.EqualTo(_localizer.Format(HeroSheet.RankFormat, rank)));
            }
        }

        ScrollRect scroll = sheet.Scroll;
        Canvas.ForceUpdateCanvases();
        Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
        Assert.That(scroll.vertical && !scroll.horizontal, Is.True);
        Assert.That(sheet.ContentHeight, Is.GreaterThan(scroll.viewport.rect.height));
        scroll.verticalNormalizedPosition = 0f;
        Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(0f));
        Assert.That(_preview.Body.transform.localEulerAngles.y, Is.Zero);
        var preview = sheet.Scroll.content.Find("PreviewPath").GetComponent<Button>();
        var costume = _preview.Body.GetComponentInChildren<Soulvail.Game.Views.PathLookView>(true);
        Assert.That(costume.Look, Is.Null);
        preview.onClick.Invoke();
        Assert.That(costume.Look, Is.Not.Null);
        Assert.That(sheet.Rows.Count(r => r.Kind == HeroSheetView.RowKind.BranchName), Is.EqualTo(6));
        var path = catalog.Path(new ContentId("path.bladedancer"));
        var ranks = sheet.Rows.Where(r => r.Kind == HeroSheetView.RowKind.Entry).ToArray();
        Assert.That(ranks, Has.Length.EqualTo(20));
        var jumps = scroll.content.GetComponentsInChildren<Button>().Where(b => b.name == "JumpToBranch").ToArray();
        Assert.That(jumps, Has.Length.EqualTo(6));
        for (int i = 0; i < jumps.Length; i++)
        {
            Assert.That(jumps[i].transform.Find("Skill").GetComponent<Image>().sprite, Is.SameAs(icons.For(path.Skills[i].Ranks.Tier(1)[0])));
            jumps[i].onClick.Invoke();
            Assert.That(scroll.content.anchoredPosition.y, Is.Positive);
        }
        scroll.verticalNormalizedPosition = 1f;
        int at = 0;
        foreach (var skill in path.Skills)
            for (int rank = 1; rank <= skill.Ranks.TierCount; rank++)
            {
                var node = catalog.Skill(skill.Ranks.Tier(rank)[0]);
                var entry = ranks[at++];
                Assert.That(entry.Icon.sprite, Is.EqualTo(icons.For(node.Id)));
                Assert.That(entry.Body.text, Is.EqualTo(rows[node.DescriptionKey]));
                Assert.That(entry.Value.text, Is.EqualTo(_localizer.Format(HeroSheet.RankFormat, rank)));
            }
        Assert.That(scroll.content.anchoredPosition.y, Is.Zero.Within(0.001f));
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        preview.onClick.Invoke();
        Assert.That(costume.Look, Is.Null);
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(CtaButton().interactable, Is.EqualTo(owned));
        Assert.That(TextOf(new SerializedObject(_card), "_ctaLabel"), Is.EqualTo(rows[new LocKey(
            owned ? "ui.heroes.select" : "ui.classselect.locked.sunscarKing")]));

        _strip.Tiles[0].Button.onClick.Invoke();
        Assert.That(sheet.gameObject.activeSelf, Is.False);
        tile.Button.onClick.Invoke();
        Assert.That(scroll.content.anchoredPosition.y, Is.Zero.Within(0.001f));
        CtaButton().onClick.Invoke();
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(owned ? hero : Ranger));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Sunscar));
        Assert.That(Tabs().Current, Is.EqualTo(owned ? Tab.Play : Tab.Heroes));
    }

    [Test]
    public void JungleApex_ClearEarnsBeastmasterAndSelectKeepsSunscar()
    {
        ContentCatalog catalog = CampaignCatalog();
        ModeSpec jungle = catalog.Mode(Jungle);
        var earned = new ContentId[catalog.Characters.Count];
        PlayerProfile profile = PlayerProfile.Default.WithSelection(Ranger, Jungle).WithShards(37);
        Assert.That(jungle.FinalStage, Is.EqualTo(30));
        Assert.That(ClassUnlocks.Earned(30, jungle, profile, catalog, earned), Is.Zero);
        Assert.That(ClassUnlocks.Earned(31, catalog.Mode(Sunscar), profile, catalog, earned), Is.Zero);
        Assert.That(ClassUnlocks.Earned(31, jungle, profile, catalog, earned), Is.EqualTo(1));
        Assert.That(earned[0], Is.EqualTo(Beastmaster));
        _profiles.Adopt(profile.WithUnlocked(new[] { earned[0] }).WithFinished(Jungle).WithSelection(Ranger, Sunscar));
        OpenCampaignHeroes(catalog);
        _strip.Tiles[2].Button.onClick.Invoke();
        Assert.That(TextOf(new SerializedObject(_card), "_ctaLabel"), Is.EqualTo("Select"));
        CtaButton().onClick.Invoke();
        Assert.That(_profiles.Current.Shards, Is.EqualTo(37));
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Beastmaster));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Sunscar));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Play));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BuyingBeastmaster_ChargesOnceAndRequiresSeparateSelection(bool staleSelection)
    {
        _profiles.Adopt(PlayerProfile.Default.WithShards(5000)
            .WithSelection(staleSelection ? Beastmaster : Ranger, staleSelection ? Sunscar : Jungle));
        OpenCampaignHeroes();
        Assert.That(_tab.Inspected, Is.EqualTo(Ranger));
        Assert.That(TextOf(new SerializedObject(_card), "_tag"), Is.EqualTo("PICKED"));
        _strip.Tiles[2].Button.onClick.Invoke();
        int purchases = 0;
        var picks = new List<ContentId>();
        _tab.Unlocked += () => purchases++;
        _tab.Picked += picks.Add;
        Button action = CtaButton();
        Assert.That(action.interactable, Is.True);
        action.onClick.Invoke();
        action.onClick.Invoke();

        Assert.That(purchases, Is.EqualTo(1));
        Assert.That(picks, Is.Empty);
        Assert.That(_profiles.Current.UnlockedCharacterIds, Is.EqualTo(new[] { Beastmaster }));
        Assert.That(_profiles.Current.Shards, Is.Zero);
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Heroes));
        var card = new SerializedObject(_card);
        Assert.That(TextOf(card, "_tag"), Is.EqualTo("Ready"));
        Assert.That(TextOf(card, "_lockReason"), Is.Empty);
        Assert.That(TextOf(card, "_ctaPrice"), Is.Empty);
        Assert.That(TextOf(card, "_ctaLabel"), Is.EqualTo("Select"));

        // EditMode doesn't tick the presenter's same-frame purchase guard.
        typeof(HeroesTabPresenter).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_tab, null);
        action.onClick.Invoke();
        Assert.That(picks, Is.EqualTo(new[] { Beastmaster }));
        Assert.That(_profiles.Current.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Beastmaster));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Play));
        OpenInfo();
        Assert.That(_tab.Inspected, Is.EqualTo(Beastmaster));
        Assert.That(TextOf(card, "_tag"), Is.EqualTo("PICKED"));
        Assert.That(action.interactable, Is.False);
    }

    [Test]
    public void OtherHeroes_SelectThroughSameMenuAndKeepEligiblePlace()
    {
        _profiles.Adopt(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster }).WithSelection(Beastmaster, Sunscar));
        OpenCampaignHeroes();
        _strip.Tiles[1].Button.onClick.Invoke();
        CtaButton().onClick.Invoke();
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Oathbound));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Play));
        OpenInfo();
        _strip.Tiles[0].Button.onClick.Invoke();
        CtaButton().onClick.Invoke();
        Assert.That(_menu.SelectedCharacter, Is.EqualTo(Ranger));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(Tabs().Current, Is.EqualTo(Tab.Play));
    }

    // ---- Rule 5: Select owned picks & raises Picked ----------------------------------------------

    [Test]
    public void HeroesTab_SelectOwned_PicksAndRaises()
    {
        CharacterSpec ranger = Character(RangerPath);
        CharacterSpec beastmaster = Character(BeastmasterPath);
        ContentCatalog catalog = Catalog(ranger, beastmaster);
        var roster = new ClassSelectRoster(new[] { Ranger, Beastmaster });

        _profiles.Adopt(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster }).WithSelection(Ranger, Jungle));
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

    // ---- Rule 5: Insufficient Shards disable CTA with or without a stage deed ---------------------

    [Test]
    public void HeroesTab_LockedOrPoor_DisablesCta([Values(0, 20)] int deedStage)
    {
        CharacterSpec ranger = Character(RangerPath);
        CharacterSpec lockedHero = CharacterWithUnlock(BeastmasterPath, 150, deedStage);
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

    private static ContentCatalog CampaignCatalog() =>
        Catalog(Character(RangerPath), Character(OathboundPath), Character(BeastmasterPath));

    private void OpenCampaignHeroes(ContentCatalog catalog = null)
    {
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound, Beastmaster });
        _menu.Construct(_pending, _saved, _loader, _localizer, catalog ?? CampaignCatalog(), _profiles, roster, _preview, _looks);
        typeof(MenuPresenter).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_menu, null);
        OpenInfo();
    }

    private void OpenInfo() =>
        ((Button)new SerializedObject(_menu).FindProperty("_classCard").objectReferenceValue).onClick.Invoke();

    private TabBar Tabs() =>
        (TabBar)new SerializedObject(_menu).FindProperty("_tabs").objectReferenceValue;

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

        var sunscar = AssetDatabase.LoadAssetAtPath<ModeDefinition>(SunscarPath);
        return new ContentCatalog(characters, enemies, new[] { jungle.ToSpec(), sunscar.ToSpec() });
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
