using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;

// Block namespace, deliberately — see the note in BootScope.cs. Unity 6.3's script importer
// cannot find the type in a file-scoped namespace, so the Menu scene's reference to this
// component would silently deserialise as null (M0-11).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// The home screen (UI-13a): shell (<see cref="MenuTopBar"/>, <see cref="TabBar"/>) and the
    /// <c>Play</c> tab (full-bleed rotatable <see cref="CharacterPreview"/> stage, Place pill, Info
    /// pill, <c>Play</c> and <c>Continue</c>). UGUI anchors and layout groups own sizing.
    /// </summary>
    public sealed class MenuPresenter : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Degrees the preview model turns per dragged pixel on the Play stage.</summary>
        public const float DegreesPerPixel = 0.5f;

        private static readonly LocKey TitleKey = new LocKey("ui.app.title");
        private static readonly LocKey HeroesTitleKey = new LocKey("ui.heroes.title");
        private static readonly LocKey PlacesTitleKey = new LocKey("ui.places.title");
        private static readonly LocKey PlayKey = new LocKey("ui.menu.play");
        private static readonly LocKey ContinueKey = new LocKey("ui.menu.continue");
        private static readonly LocKey ContinueStageKey = new LocKey("ui.menu.continue.stage");
        private static readonly LocKey BestKey = new LocKey("ui.home.best");
        private static readonly LocKey InfoKey = new LocKey("ui.home.info");
        private static readonly LocKey RoleInfoKey = new LocKey("ui.home.roleInfo");
        private static readonly LocKey RangedKey = new LocKey("ui.classselect.role.ranged");
        private static readonly LocKey MeleeKey = new LocKey("ui.classselect.role.melee");

        private const int FallbackPreviewPx = 512;

        [Tooltip("The Play button: starts a run with the picked place and class.")]
        [SerializeField] private Button _descend;

        [Tooltip("The Continue button: resumes the saved run in slate-blue above Play.")]
        [SerializeField] private Button _continue;

        [SerializeField] private TMP_Text _descendLabel;
        [SerializeField] private TMP_Text _continueLabel;

        [Tooltip("The class page the Heroes tab opens (M5-07).")]
        [SerializeField] private ClassSelectPresenter _classSelect;

        [Header("Shell (UI-13a)")]
        [SerializeField] private MenuTopBar _topBar;
        [SerializeField] private TabBar _tabs;
        [SerializeField] private GameObject _playTab;

        [Header("Play Tab (UI-13a)")]
        [Tooltip("The Place pill: tapping it opens the Places tab.")]
        [SerializeField] private Button _placeCard;

        [SerializeField] private Image _placeArt;
        [SerializeField] private TMP_Text _placeName;

        [Tooltip("\"Best: stage N\", off when the best is 0.")]
        [SerializeField] private TMP_Text _placeBest;

        [Tooltip("The Info pill: tapping it opens the Heroes tab.")]
        [SerializeField] private Button _classCard;

        [SerializeField] private TMP_Text _infoLabel;

        [Tooltip("The picked class's body, drawn from CharacterPreview's texture.")]
        [SerializeField] private RawImage _classPreview;

        [SerializeField] private TMP_Text _className;

        [Header("Other Tabs")]
        [Tooltip("The redesigned Heroes tab (UI-13b), a child of Safe between MenuTopBar and TabBar.")]
        [SerializeField] private HeroesTabPresenter _heroesTab;

        [Tooltip("The legacy Heroes tab grid (UI-11f), kept for compatibility tests until removed.")]
        [SerializeField] private HeroGrid _heroes;

        [Tooltip("The Places tab's column (UI-11g), a child of Safe under the tab bar. Off until the tab is tapped.")]
        [SerializeField] private PlaceList _places;
        [SerializeField] private RectTransform _campaignList;
        [SerializeField] private Sprite _arenaFrame;

        [SerializeField] private RunEndPresenter _resultPanel;
        private IArenaBonusSource _bonusSource;
        private ArenaMenu _arena;
        private ArenaSaveWriter _writer;
        private SavedArena _slot;
        private BootFlow _boot;
        private bool _fromArena;

        [Header("Dressing")]
        [SerializeField] private Image _background;
        [SerializeField] private Sprite _greenButton;
        [SerializeField] private Sprite _greenPressed;
        [SerializeField] private Sprite _blueButton;
        [SerializeField] private Sprite _bluePressed;

        private PendingRun _pending;
        private SavedRun _saved;
        private SceneLoader _loader;
        private ILocalizer _localizer;
        private ContentCatalog _catalog;
        private ProfileStore _profile;
        private ClassSelectRoster _roster;
        private CharacterPreview _preview;
        private SkillIconBook _icons;
        private CharacterLookBook _looks;
        private PlaceLookBook _pictures;
        private bool _starting;
        private bool _bodyDirty;
        private bool _classSelectWasOpen;
        private bool _draggingStage;

        internal bool CanLaunch => !_starting && (_profile == null || _profile.IsReady) &&
            _saved?.Blocked != true && _pending?.IsSet != true;

        /// <summary>The place the home screen shows and <c>Play</c> starts, as of the last <see cref="Draw"/>.</summary>
        public ContentId SelectedMode { get; private set; }

        /// <summary>The class the home screen shows and <c>Play</c> starts, as of the last <see cref="Draw"/>.</summary>
        public ContentId SelectedCharacter { get; private set; }

        /// <summary>Injects dependencies from <c>BootScope</c> / <c>MenuScope</c>.</summary>
        /// <exception cref="ArgumentNullException">A required dependency is null.</exception>
        [Inject]
        public void Construct(
            PendingRun pending,
            SavedRun saved,
            SceneLoader loader,
            ILocalizer localizer,
            ContentCatalog catalog = null,
            ProfileStore profile = null,
            ClassSelectRoster roster = null,
            CharacterPreview preview = null,
            CharacterLookBook looks = null,
            PlaceLookBook places = null,
            SkillIconBook icons = null, SavedArena arena = null, ArenaSaveWriter writer = null, BootFlow boot = null,
            IArenaBonusSource bonusSource = null)
        {
            _pending = pending ?? throw new ArgumentNullException(nameof(pending));
            _saved = saved ?? throw new ArgumentNullException(nameof(saved));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
            _catalog = catalog;
            _profile = profile;
            _roster = roster;
            _preview = preview;
            _looks = looks;
            _pictures = places;
            _icons = icons;
            _slot = arena;
            _writer = writer;
            _boot = boot;
            _bonusSource = bonusSource;
        }

        /// <summary>
        /// The place a run starts in: the profile's pick if it is listed and open, otherwise the first
        /// listed open place, otherwise the catalog's first stage mode (UI-11e rule 1).
        /// </summary>
        /// <exception cref="InvalidOperationException">The catalog holds no stage modes.</exception>
        public static ContentId PickedMode(ContentCatalog catalog, in PlayerProfile profile)
        {
            ContentId picked = profile.SelectedModeId;

            if (picked.Value is not null
                && catalog.TryGetMode(picked, out ModeSpec chosen)
                && chosen.IsListed
                && PlaceUnlocks.IsUnlocked(picked, profile, catalog))
            {
                return picked;
            }

            IReadOnlyList<ModeSpec> modes = catalog.Modes;

            for (int i = 0; i < modes.Count; i++)
            {
                if (modes[i].IsListed && PlaceUnlocks.IsUnlocked(modes[i].Id, profile, catalog))
                {
                    return modes[i].Id;
                }
            }

            return catalog.FirstStageMode().Id;
        }

        /// <summary>
        /// The class a run starts as: the profile's pick if it is on offer and owned, otherwise the
        /// first owned class on offer (UI-11e rule 1).
        /// </summary>
        /// <exception cref="InvalidOperationException">No class is on offer.</exception>
        public static ContentId PickedCharacter(ContentCatalog catalog, ClassSelectRoster roster, in PlayerProfile profile)
        {
            IReadOnlyList<CharacterSpec> shown = roster is null ? catalog.Characters : roster.ShownFrom(catalog);
            ContentId picked = profile.SelectedCharacterId;

            for (int i = 0; i < shown.Count; i++)
            {
                if (shown[i].Id == picked && ClassUnlocks.IsUnlocked(shown[i].Id, profile, catalog))
                {
                    return picked;
                }
            }

            for (int i = 0; i < shown.Count; i++)
            {
                if (ClassUnlocks.IsUnlocked(shown[i].Id, profile, catalog))
                {
                    return shown[i].Id;
                }
            }

            if (shown.Count == 0)
            {
                throw new InvalidOperationException("No class is on offer, so a run has nobody to start as.");
            }

            return shown[0].Id;
        }

        private void OnEnable()
        {
            // Direct Editor entry can enable the scene before an asynchronous boot completes.
            if (_profile != null && !_profile.IsReady)
            {
                _profile.Initialized += OnReady;
                SetButtons(false);
                _continue.gameObject.SetActive(false);
                return;
            }

            if (_descend == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(MenuPresenter)} has no {nameof(Button)} assigned. Drag the Play " +
                    "button in this scene onto its Descend field — without it the menu has no way " +
                    "into a run.");
            }

            if (_continue == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(MenuPresenter)} has no Continue {nameof(Button)} assigned. Drag the " +
                    "Continue button in this scene onto its Continue field — without it a run that " +
                    "survived an app kill can never be resumed, and nothing would say so.");
            }

            if (_classSelect == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(MenuPresenter)} has no {nameof(ClassSelectPresenter)} assigned. Drag " +
                    "the ClassSelect object in this scene onto its Class Select field — without it " +
                    "the class card has no screen to open.");
            }

            _descend.onClick.AddListener(Play);
            _continue.onClick.AddListener(Continue);
            AddListener(_placeCard, OpenPlaces);
            AddListener(_classCard, OpenHeroes);

            _classSelect.Picked += OnPicked;

            if (_heroesTab != null)
            {
                if (_catalog != null && _profile != null)
                {
                    _heroesTab.Configure(_catalog, _profile, _roster, _preview, _looks, _localizer, _icons);
                }

                _heroesTab.Picked += OnHeroTabPicked;
                _heroesTab.Unlocked += OnHeroTabUnlocked;
                _heroesTab.Hide();
            }

            if (_heroes != null)
            {
                if (_catalog != null)
                {
                    _heroes.Configure(_catalog, _roster, _localizer, _looks);
                }

                _heroes.Tapped += OnHeroTapped;
                _heroes.Hide();
            }

            if (_places != null)
            {
                if (_catalog != null)
                {
                    _places.Configure(_catalog, _localizer, _pictures);
                }

                _places.Tapped += OnPlaceTapped;
                _places.Hide();
            }

            if (_tabs != null)
            {
                _tabs.Selected += OnTab;
                _tabs.Configure(_localizer);
                _tabs.Show(Tab.Play);
            }

            if (_playTab != null)
            {
                _playTab.SetActive(true);
            }

            Write(_descendLabel, PlayKey);
            Write(_infoLabel, InfoKey);

            _starting = false;
            _fromArena = false;
            _saved.Available += CampaignReady;
            CampaignReady();
            if (_writer != null && _campaignList != null && _catalog.TryGetMode(ArenaSnapshot.Mode, out _))
            {
                _arena ??= new ArenaMenu(_localizer, _catalog, _campaignList, _arenaFrame,
                    _descend, _continue, _className, _playTab.transform, OpenPlaces, ChooseForArena, StartArena, Continue);
                _writer.Changed += RefreshArena;
                _profile.PersistenceChanged += RefreshArena;
                _boot.Changed += RefreshArena;
            }
            _draggingStage = false;

            Draw();
        }

        /// <summary>
        /// Resolves the picks and draws the top bar, Place pill, and hero stage from the profile.
        /// </summary>
        public void Draw()
        {
            RefreshTopBar();

            if (_catalog is null || _profile is null)
            {
                return;
            }

            PlayerProfile profile = _profile.Current;

            SelectedMode = PickedMode(_catalog, profile);
            SelectedCharacter = PickedCharacter(_catalog, _roster, profile);

            ModeSpec mode = _catalog.Mode(SelectedMode);
            int best = profile.BestStage(SelectedMode);

            if (_placeName != null)
            {
                _placeName.text = _localizer.Get(mode.NameKey);
            }

            if (_placeArt != null)
            {
                Sprite art = _pictures?.For(SelectedMode);
                _placeArt.sprite = art;
                _placeArt.enabled = art != null;
            }

            if (_placeBest != null)
            {
                _placeBest.gameObject.SetActive(best > 0);
                _placeBest.text = best > 0 ? _localizer.Format(BestKey, best) : string.Empty;
            }

            CharacterSpec character = _catalog.Character(SelectedCharacter);

            if (_className != null)
            {
                _className.text = _localizer.Get(character.NameKey);
            }

            if (_infoLabel != null)
            {
                string role = Localize(character.Weapon.Kind == WeaponKind.Cone ? MeleeKey : RangedKey);
                _infoLabel.text = _localizer.Format(RoleInfoKey, role);
                _infoLabel.enableAutoSizing = true;
                _infoLabel.fontSizeMin = 10;
                _infoLabel.fontSizeMax = 18;
            }

            _bodyDirty = true;
            RefreshArena();
        }

        /// <summary>
        /// Lays out the Play stage and its actions immediately, and forwards <paramref name="px"/>
        /// to the legacy <c>Heroes</c> grid if present.
        /// </summary>
        public void Layout(float px, bool hasSave)
        {
            px = px > 0f ? px : 1f;
            DressButtons(hasSave);
            LayoutLandscapeStage();

            // PlayActions has its own layout group below the non-layout Safe and PlayTab transforms.
            if (_descend != null && _descend.transform.parent is RectTransform actions)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(actions);
            }

            if (_heroes != null)
            {
                _heroes.Layout(px);
            }
        }

        /// <inheritdoc />
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!IsPlayTabActive() || _classPreview == null || eventData == null)
            {
                _draggingStage = false;
                return;
            }

            GameObject pressed = eventData.pointerPressRaycast.gameObject != null
                ? eventData.pointerPressRaycast.gameObject
                : eventData.pointerPress;

            _draggingStage = pressed != null && pressed.transform.IsChildOf(_classPreview.transform);
        }

        /// <inheritdoc />
        public void OnDrag(PointerEventData eventData)
        {
            if (!_draggingStage || _preview == null || eventData == null)
            {
                return;
            }

            _preview.Rotate(-eventData.delta.x * DegreesPerPixel);
        }

        /// <inheritdoc />
        public void OnEndDrag(PointerEventData eventData)
        {
            _draggingStage = false;
        }

        private void LateUpdate()
        {
            bool open = _classSelect != null && _classSelect.IsOpen;

            if (_classSelectWasOpen && !open)
            {
                _bodyDirty = true;
            }

            _classSelectWasOpen = open;

            if (_bodyDirty && !open && IsPlayTabActive())
            {
                _bodyDirty = false;
                LayoutLandscapeStage();
                ShowBody();
            }
        }

        private void LayoutLandscapeStage()
        {
            if (_playTab == null || _classPreview == null || _className == null || _classCard == null || _descend == null)
            {
                return;
            }

            Rect safe = ((RectTransform)_playTab.transform.parent).rect;
            if (safe.width <= safe.height)
            {
                return;
            }

            // The authored vertical stack leaves almost no preview above the buttons in landscape.
            // Keep PlayActions centered and use the space on either side for the hero and Info.
            float halfActions = ((RectTransform)_descend.transform.parent).rect.width * 0.5f;
            RectTransform preview = _classPreview.rectTransform;
            preview.anchorMax = new Vector2(0.5f, 1f);
            preview.offsetMin = Vector2.zero;
            preview.offsetMax = new Vector2(-halfActions, 0f);

            const float gap = 4f;
            RectTransform heroName = _className.rectTransform;
            var info = (RectTransform)_classCard.transform;
            float halfHeight = (heroName.rect.height + gap + info.rect.height) * 0.5f;
            heroName.anchorMin = new Vector2(0.5f, 0.5f);
            heroName.anchorMax = new Vector2(1f, 0.5f);
            heroName.offsetMin = new Vector2(halfActions, halfHeight - heroName.rect.height);
            heroName.offsetMax = new Vector2(0f, halfHeight);
            info.anchorMin = info.anchorMax = new Vector2(0.75f, 0.5f);
            info.anchoredPosition = new Vector2(halfActions * 0.5f, -halfHeight);
        }

        private void ShowBody()
        {
            if (_preview == null || _looks == null || _classPreview == null || SelectedCharacter.Value is null)
            {
                return;
            }

            float scale = _classPreview.canvas != null && _classPreview.canvas.scaleFactor > 0f ? _classPreview.canvas.scaleFactor : 1f;
            Vector2 size = _classPreview.rectTransform.rect.size * scale;
            bool usable = size.x > 1f && size.y > 1f && float.IsFinite(size.x) && float.IsFinite(size.y);

            _preview.Resize(
                usable ? Mathf.RoundToInt(size.x) : FallbackPreviewPx,
                usable ? Mathf.RoundToInt(size.y) : FallbackPreviewPx);
            _classPreview.texture = _preview.Texture;
            _preview.Show(_looks.For(SelectedCharacter));
        }

        private bool IsArenaCheckpoint => _saved != null && _saved.IsPresent && _catalog != null
            && _catalog.TryGetMode(_saved.Value.ModeId, out ModeSpec mode) && !mode.UsesStages;

        private void DressButtons(bool hasSave)
        {
            hasSave &= CanLaunch && !IsArenaCheckpoint;
            _continue.gameObject.SetActive(hasSave);

            DressButton(_descend, _greenButton, _greenPressed);
            DressButton(_continue, _blueButton, _bluePressed);

            if (hasSave && _continueLabel != null)
            {
                if (_saved != null && _saved.IsPresent)
                {
                    int stage = _saved.Value.StageIndex;
                    _continueLabel.text = _localizer is null
                        ? $"{ContinueStageKey} {stage}"
                        : _catalog != null && _catalog.TryGetMode(_saved.Value.ModeId, out var destination)
                            ? _localizer.Format(new LocKey("ui.menu.destination"), _localizer.Get(destination.NameKey), stage)
                            : _localizer.Format(ContinueStageKey, stage);
                    _continueLabel.enableAutoSizing = true;
                    _continueLabel.fontSizeMin = 11;
                    _continueLabel.fontSizeMax = 21;
                }
                else
                {
                    Write(_continueLabel, ContinueKey);
                }
            }
        }

        private static void DressButton(Button button, Sprite face, Sprite pressed)
        {
            if (button == null)
            {
                return;
            }

            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState sprites = button.spriteState;
            sprites.pressedSprite = pressed;
            button.spriteState = sprites;

            if (button.targetGraphic is Image image && face != null)
            {
                image.sprite = face;
                image.color = Color.white;
                image.type = Image.Type.Sliced;
            }
        }

        private string Localize(LocKey key)
        {
            return _localizer is null ? key.ToString() : _localizer.Get(key);
        }

        private void Write(TMP_Text label, LocKey key)
        {
            if (label == null)
            {
                return;
            }

            label.text = Localize(key);
        }

        private void CampaignReady()
        {
            SetButtons(!_starting && !_saved.Blocked);
            DressButtons(_saved.IsPresent);
            RefreshArena();
        }

        private void OnReady()
        {
            _profile.Initialized -= OnReady;
            SetButtons(true);
            OnEnable();
        }

        private void OnDisable()
        {
            if (_profile != null)
                _profile.Initialized -= OnReady;
            if (_saved != null)
                _saved.Available -= CampaignReady;
            if (_arena != null)
            {
                _writer.Changed -= RefreshArena;
                _profile.PersistenceChanged -= RefreshArena;
                _boot.Changed -= RefreshArena;
            }

            if (_descend != null)
            {
                _descend.onClick.RemoveListener(Play);
            }

            if (_continue != null)
            {
                _continue.onClick.RemoveListener(Continue);
            }

            RemoveListener(_placeCard, OpenPlaces);
            RemoveListener(_classCard, OpenHeroes);

            if (_classSelect != null)
            {
                _classSelect.Picked -= OnPicked;
            }

            if (_heroesTab != null)
            {
                _heroesTab.Picked -= OnHeroTabPicked;
                _heroesTab.Unlocked -= OnHeroTabUnlocked;
            }

            if (_heroes != null)
            {
                _heroes.Tapped -= OnHeroTapped;
            }

            if (_places != null)
            {
                _places.Tapped -= OnPlaceTapped;
            }

            if (_tabs != null)
            {
                _tabs.Selected -= OnTab;
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button != null)
            {
                button.onClick.AddListener(handler);
            }
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(handler);
            }
        }

        private bool IsPlayTabActive()
        {
            bool heroesTabOpen = _heroesTab != null && _heroesTab.gameObject.activeSelf;
            bool heroesOpen = _heroes != null && _heroes.gameObject.activeSelf;
            bool placesOpen = _places != null && _places.gameObject.activeSelf;
            bool classOpen = _classSelect != null && _classSelect.IsOpen;

            return !heroesTabOpen && !heroesOpen && !placesOpen && !classOpen;
        }

        private void OnTab(Tab tab)
        {
            if (_starting)
                return;
            _fromArena = false;
            switch (tab)
            {
                case Tab.Heroes:
                    OpenHeroes();
                    break;
                case Tab.Play:
                    ShowHome();
                    break;
                case Tab.Places:
                    OpenPlaces();
                    break;
            }
        }

        /// <summary>The Heroes tab and the Info pill: unified roster, 3D stage, and detail card (UI-13b).</summary>
        private void OpenHeroes()
        {
            if (_catalog is null || _profile is null)
            {
                return;
            }

            if (_heroesTab != null)
            {
                if (_playTab != null)
                {
                    _playTab.SetActive(false);
                }

                if (_places != null)
                {
                    _places.Hide();
                }

                if (_heroes != null)
                {
                    _heroes.Hide();
                }

                _heroesTab.Open(SelectedCharacter);

                if (_tabs != null)
                {
                    _tabs.Show(Tab.Heroes);
                }

                _topBar?.SetTitle(Localize(HeroesTitleKey));

                return;
            }

            if (_heroes == null)
            {
                return;
            }

            if (_playTab != null)
            {
                _playTab.SetActive(false);
            }

            if (_places != null)
            {
                _places.Hide();
            }

            _heroes.Show(_profile.Current, SelectedCharacter);
            _heroes.Layout(1f);

            if (_tabs != null)
            {
                _tabs.Show(Tab.Heroes);
            }

            _topBar?.SetTitle(Localize(HeroesTitleKey));
        }

        /// <summary>The Play tab proper: stage up, other tabs down, Play tab lit.</summary>
        private void ShowHome()
        {
            if (_heroesTab != null)
            {
                _heroesTab.Hide();
            }

            if (_heroes != null)
            {
                _heroes.Hide();
            }

            if (_places != null)
            {
                _places.Hide();
            }

            if (_playTab != null)
            {
                _playTab.SetActive(true);
            }

            if (_tabs != null)
            {
                _tabs.Show(Tab.Play);
            }

            _topBar?.SetTitle(Localize(TitleKey));

            _bodyDirty = true;
        }

        private void RefreshTopBar()
        {
            if (_topBar == null)
            {
                return;
            }

            int shards = _profile is null ? 0 : _profile.Current.Shards;
            _topBar.Show(Localize(TitleKey), shards);
        }

        /// <summary>Select on the Heroes tab saved a pick: home again, drawn with it (UI-13b).</summary>
        private void OnHeroTabPicked(ContentId characterId)
        {
            if (_fromArena)
            {
                _fromArena = false;
                Draw();
                OpenPlaces();
                return;
            }
            ShowHome();
            Draw();
        }

        /// <summary>Unlock on the Heroes tab spent Shards: refresh the top bar balance (UI-13b).</summary>
        private void OnHeroTabUnlocked()
        {
            RefreshTopBar();
        }

        /// <summary>A hero card was tapped: the character page opens on that class.</summary>
        private void OnHeroTapped(ContentId characterId)
        {
            if (_classSelect != null && !_classSelect.IsOpen)
            {
                _classSelect.Open(characterId);
            }
        }

        /// <summary>Choose on the page saved a pick: home again, drawn with it (UI-11f rule 5).</summary>
        private void OnPicked(ContentId characterId)
        {
            ShowHome();
            Draw();
        }

        /// <summary>The Places tab and the Place pill: the column of every listed place (UI-11g).</summary>
        private void OpenPlaces()
        {
            if (_places == null || _catalog is null || _profile is null)
            {
                return;
            }

            if (_playTab != null)
            {
                _playTab.SetActive(false);
            }

            if (_heroesTab != null)
            {
                _heroesTab.Hide();
            }

            if (_heroes != null)
            {
                _heroes.Hide();
            }

            _places.Show(_profile.Current, SelectedMode);
            RefreshArena();

            if (_tabs != null)
            {
                _tabs.Show(Tab.Places);
            }

            _topBar?.SetTitle(Localize(PlacesTitleKey));
        }

        /// <summary>An open place was tapped: it becomes the pick, with the current class, and home shows it.</summary>
        private void OnPlaceTapped(ContentId modeId)
        {
            if (_starting || _profile is null || _catalog is null || !_catalog.Mode(modeId).IsListed)
            {
                return;
            }

            _profile.Pick(PickedCharacter(_catalog, _roster, _profile.Current), modeId);
            ShowHome();
            Draw();
        }

        private void ChooseForArena()
        {
            if (_starting)
                return;
            _fromArena = true;
            OpenHeroes();
        }

        private void RefreshArena()
        {
            if (_arena == null || SelectedCharacter.Value == null)
                return;
            _arena.Draw(_profile, SelectedCharacter, _slot, _writer, _saved, _starting || _pending.IsSet, _boot.Loading);
        }

        private async void StartArena()
        {
            if (!isActiveAndEnabled || _starting || _pending.IsSet || !_profile.ArenaUnlocked || _profile.IsDirty ||
                _writer.Busy || !_places.gameObject.activeInHierarchy)
                return;

            var state = _writer.State;
            var hero = SelectedCharacter;
            if (!_arena.Matches(state, hero, _slot))
                return;

            _starting = true;
            SetButtons(false);
            RefreshArena();
            if (state == ArenaState.Paid)
            {
                // Keep the underlying menu reserved until the modal changes scene.
                Instantiate(_resultPanel).Recover(_loader, _localizer, _catalog, _writer, _slot,
                    _pending, _bonusSource);
                return;
            }
            RunLaunch launch = null;
            bool failed = false;
            try
            {
                if (!RunLaunch.CanUseArena(_catalog, _profile.Current, _slot))
                    return;
                if (state != ArenaState.Active)
                {
                    RunCharacter.RequireOwned(_catalog, _profile.Current, hero);
                    if (hero != PickedCharacter(_catalog, _roster, _profile.Current) ||
                        !ArenaRecorder.SupportsHero(_catalog, hero))
                        return;
                    if (!await _writer.Prepare(hero, Environment.TickCount, Guid.NewGuid()))
                    {
                        failed = true;
                        return;
                    }
                }
                if (this == null || !isActiveAndEnabled || _writer.State != ArenaState.Active)
                    return;
                launch = _pending.Resume(_slot.Value);
                await _loader.LoadAsync(SceneLoader.Run);
            }
            catch (Exception exception)
            {
                _pending.Cancel(launch);
                failed = true;
                Debug.LogWarning($"Arena launch failed. {exception.Message}");
            }
            finally
            {
                if (this != null && isActiveAndEnabled)
                {
                    _starting = false;
                    CampaignReady();
                    RefreshTopBar();
                    _topBar?.SetTitle(Localize(PlacesTitleKey));
                    if (failed)
                        _arena.ShowFailure();
                }
            }
        }

        private async void Play()
        {
            if (_starting || !CanLaunch || _catalog is null || _profile is null)
            {
                return;
            }

            _starting = true;
            SetButtons(false);
            RunLaunch launch = null;
            try
            {
                // Another card may have committed a newer pick since the last redraw.
                PlayerProfile current = _profile.Current;
                ContentId character = PickedCharacter(_catalog, _roster, current);
                ContentId mode = PickedMode(_catalog, current);
                launch = _pending.Set(mode, character, Environment.TickCount);
                _ = _profile.Pick(character, mode);

                await _loader.LoadAsync(SceneLoader.Run);
            }
            catch (Exception exception)
            {
                _pending.Cancel(launch);
                _starting = false;
                SetButtons(true);
                Debug.LogException(exception, this);
            }
        }

        private async void Continue()
        {
            if (_starting || !CanLaunch || !_saved.IsPresent || IsArenaCheckpoint)
            {
                return;
            }

            _starting = true;
            SetButtons(false);
            RunLaunch launch = null;
            try
            {
                launch = _pending.Resume(_saved.Value);

                await _loader.LoadAsync(SceneLoader.Run);
            }
            catch (Exception exception)
            {
                _pending.Cancel(launch);
                _starting = false;
                SetButtons(true);
                Debug.LogException(exception, this);
            }
        }

        private void SetButtons(bool value)
        {
            _continue.interactable = value;
            _descend.interactable = value;
            if (_arena != null)
                _arena.SetCampaignEnabled(value);
        }
    }
}
