using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// The redesigned <c>Heroes</c> tab (UI-13b): combines the roster strip (<see cref="HeroStripView"/>),
    /// rotatable 3D stage (<see cref="CharacterPreview"/>), low-text <see cref="HeroDetailCard"/>, and
    /// <c>Select</c> / <c>Unlock</c> / <c>Picked</c> actions in one screen.
    /// </summary>
    public sealed class HeroesTabPresenter : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const float DegreesPerPixel = 0.5f;

        private const int FallbackPreviewPx = 512;

        private static readonly LocKey PickedKey = new LocKey("ui.heroes.picked");
        private static readonly LocKey SelectKey = new LocKey("ui.heroes.select");
        private static readonly LocKey ReadyKey = new LocKey("ui.heroes.ready");
        private static readonly LocKey LockedKey = new LocKey("ui.heroes.locked");
        private static readonly LocKey UnlockKey = new LocKey("ui.classselect.unlock");
        private static readonly LocKey RangedKey = new LocKey("ui.classselect.role.ranged");
        private static readonly LocKey MeleeKey = new LocKey("ui.classselect.role.melee");
        private static readonly LocKey AttackHeadingKey = new LocKey("ui.hero.attack");
        private static readonly LocKey SpaceHeadingKey = new LocKey("ui.hero.space");
        private static readonly LocKey DeedStageKey = new LocKey("ui.classselect.locked.deed");
        private static readonly LocKey DeedBossKey = new LocKey("ui.classselect.locked.deedBoss");
        private static readonly LocKey JungleApexKey = new LocKey("ui.classselect.locked.jungleApex");
        private static readonly LocKey SunscarKingKey = new LocKey("ui.classselect.locked.sunscarKing");
        private static readonly ContentId King = new ContentId("boss.buried_king");
        private static readonly ContentId Sunscar = new ContentId("mode.sunscar");
        private static readonly ContentId Apex = new ContentId("boss.apex");

        [SerializeField] private HeroStripView _strip;
        [SerializeField] private RawImage _stagePreview;
        [SerializeField] private GameObject _rotateHint;
        [SerializeField] private HeroDetailCard _detailCard;

        private ContentCatalog _catalog;
        private ProfileStore _profile;
        private ClassSelectRoster _roster;
        private CharacterPreview _preview;
        private CharacterLookBook _looks;
        private SkillIconBook _icons;
        private ILocalizer _localizer;
        private ContentId _inspected;
        private bool _wired;
        private bool _unlocking;
        private bool _draggingStage;

        /// <summary>Raised after <c>Select</c> writes <see cref="ProfileStore.Pick"/>.</summary>
        public event Action<ContentId> Picked;

        /// <summary>Raised after <c>Unlock</c> spends Shards via <see cref="ProfileStore.Unlock"/>.</summary>
        public event Action Unlocked;

        /// <summary>The hero currently inspected on the strip, stage, and detail card.</summary>
        public ContentId Inspected => _inspected;

        /// <summary>Injects runtime dependencies from <see cref="MenuPresenter"/> or a test fixture.</summary>
        public void Configure(
            ContentCatalog catalog,
            ProfileStore profile,
            ClassSelectRoster roster,
            CharacterPreview preview,
            CharacterLookBook looks,
            ILocalizer localizer,
            SkillIconBook icons = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _roster = roster;
            _preview = preview;
            _looks = looks;
            _localizer = localizer;
            _icons = icons;
        }

        /// <summary>Opens the tab inspecting <paramref name="initialCharacter"/> without mutating the picked hero.</summary>
        public void Open(ContentId initialCharacter)
        {
            if (_catalog is null || _profile is null)
            {
                return;
            }

            gameObject.SetActive(true);
            Wire();

            _unlocking = false;
            _draggingStage = false;

            IReadOnlyList<CharacterSpec> shown = ShownCharacters();

            if (shown.Count == 0)
            {
                return;
            }

            _inspected = Contains(shown, initialCharacter) ? initialCharacter : shown[0].Id;
            LayoutLandscape();
            Redraw();
        }

        private void LayoutLandscape()
        {
            if (_strip == null || _stagePreview == null || _detailCard == null)
            {
                return;
            }

            // Stacking all three at full width leaves no height for the hero on a phone.
            // Keep the strip above the stage and the authored lower card alongside them.
            const float split = 0.42f;
            const float bottom = 16f;
            var strip = (RectTransform)_strip.transform;
            strip.anchorMax = new Vector2(split, 1f);

            _detailCard.LayoutLandscape(split, bottom);

            float stageBottom = bottom;
            if (_rotateHint != null && _rotateHint.transform is RectTransform hint)
            {
                hint.anchoredPosition = Vector2.down * (hint.rect.height * 0.5f);
                stageBottom += hint.rect.height;
            }

            RectTransform stage = _stagePreview.rectTransform;
            stage.anchorMax = strip.anchorMax;
            stage.offsetMin = new Vector2(strip.offsetMin.x, stageBottom);
            stage.offsetMax = new Vector2(strip.offsetMax.x, strip.offsetMin.y);
        }

        /// <summary>Hides the Heroes tab.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <inheritdoc />
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!gameObject.activeInHierarchy || _stagePreview == null || eventData == null)
            {
                _draggingStage = false;
                return;
            }

            GameObject pressed = eventData.pointerPressRaycast.gameObject != null
                ? eventData.pointerPressRaycast.gameObject
                : eventData.pointerPress;

            _draggingStage = pressed != null && pressed.transform.IsChildOf(_stagePreview.transform);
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

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            if (_preview != null)
                _preview.RestoreFraming();
            if (!_wired)
            {
                return;
            }

            _wired = false;

            if (_strip != null)
            {
                _strip.Tapped -= OnStripTapped;
            }

            if (_detailCard != null)
            {
                _detailCard.ActionTapped -= OnActionTapped;
            }
        }

        private void Update()
        {
            _unlocking = false;
        }

        private void Wire()
        {
            if (_wired)
            {
                return;
            }

            _wired = true;

            if (_strip != null)
            {
                _strip.Tapped += OnStripTapped;
            }

            if (_detailCard != null)
            {
                _detailCard.ActionTapped += OnActionTapped;
            }
        }

        private void OnStripTapped(ContentId characterId)
        {
            if (_catalog is null || _profile is null)
            {
                return;
            }

            _inspected = characterId;
            Redraw();
        }

        private void OnActionTapped()
        {
            if (_unlocking || _catalog is null || _profile is null || _inspected.Value is null)
            {
                return;
            }

            PlayerProfile profile = _profile.Current;
            bool owned = ClassUnlocks.IsUnlocked(_inspected, profile, _catalog);

            if (owned)
            {
                if (_inspected == MenuPresenter.PickedCharacter(_catalog, _roster, profile))
                {
                    return;
                }

                _profile.Pick(_inspected, MenuPresenter.PickedMode(_catalog, profile));
                Redraw();
                Picked?.Invoke(_inspected);
                return;
            }

            CharacterSpec spec = _catalog.Character(_inspected);

            if (spec.Unlock is null || spec.Unlock.ShardPrice <= 0 || !ClassUnlocks.CanBuy(_inspected, profile, _catalog))
            {
                return;
            }

            _unlocking = true;
            if (profile.SelectedCharacterId == _inspected)
            {
                // Repair a stale locked pick before buying it, so Unlock cannot also select it.
                _profile.Pick(MenuPresenter.PickedCharacter(_catalog, _roster, profile),
                    MenuPresenter.PickedMode(_catalog, profile));
            }

            _profile.Unlock(_inspected, _catalog);
            Redraw();
            Unlocked?.Invoke();
        }

        private void Redraw()
        {
            PlayerProfile profile = _profile.Current;
            ContentId pickedId = MenuPresenter.PickedCharacter(_catalog, _roster, profile);
            IReadOnlyList<CharacterSpec> shown = ShownCharacters();

            if (_strip != null)
            {
                var items = new HeroStripItem[shown.Count];

                for (int i = 0; i < shown.Count; i++)
                {
                    CharacterSpec spec = shown[i];
                    bool owned = ClassUnlocks.IsUnlocked(spec.Id, profile, _catalog);
                    int price = !owned && spec.Unlock is not null && spec.Unlock.ShardPrice > 0
                        ? spec.Unlock.ShardPrice
                        : 0;
                    CharacterLook look = _looks != null ? _looks.For(spec.Id) : default;
                    Sprite portrait = look.Portrait != null ? look.Portrait : look.Emblem;

                    items[i] = new HeroStripItem(
                        spec.Id,
                        Localize(spec.NameKey),
                        portrait,
                        look.Portrait != null,
                        owned,
                        owned && spec.Id == pickedId,
                        price);
                }

                _strip.Show(items, _inspected);
            }

            ShowBody(_inspected);
            if (_detailCard != null && _catalog.TryGetCharacter(_inspected, out CharacterSpec inspectedSpec))
            {
                HeroSheet skills = inspectedSpec.Weapon.Kind == WeaponKind.CrescentWave && _localizer != null
                    ? HeroSheet.Build(inspectedSpec, _catalog, _looks?.For(_inspected) ?? default, _icons)
                    : null;
                var model = BuildDetailModel(inspectedSpec, profile, pickedId);
                if (skills != null && inspectedSpec.PathIds.Count == 1
                    && _catalog.TryGetPath(inspectedSpec.PathIds[0], out var path))
                {
                    // Only the disposable Heroes clone changes. Inspection never calls the CTA or run commands.
                    HeroSheet preview = null;
                    void Preview(bool specialized)
                    {
                        var body = _preview?.Body;
                        if (body != null)
                            body.GetComponentInChildren<PathLookView>(true)?.ApplyPath(specialized ? path.Id : default, false);
                        string label = specialized ? Localize(new LocKey("ui.heroes.baseSkills"))
                            : _localizer.Format(new LocKey("ui.heroes.previewPath"), Localize(path.NameKey), inspectedSpec.PathOpensAtLevel);
                        if (specialized)
                            preview ??= HeroSheet.ForPath(path, _catalog, _icons);
                        _detailCard.Show(model, specialized ? preview : skills, _localizer, label, () => Preview(!specialized));
                    }
                    Preview(false);
                }
                else
                    _detailCard.Show(model, skills, _localizer);
            }
        }

        private HeroDetailModel BuildDetailModel(CharacterSpec spec, in PlayerProfile profile, ContentId pickedId)
        {
            bool owned = ClassUnlocks.IsUnlocked(spec.Id, profile, _catalog);
            bool isPicked = owned && spec.Id == pickedId;
            CharacterLook look = _looks != null ? _looks.For(spec.Id) : default;

            string tag = isPicked
                ? Localize(PickedKey)
                : owned ? Localize(ReadyKey) : Localize(LockedKey);

            string attackName = look.AttackNameKey.Key is not null ? Localize(look.AttackNameKey) : string.Empty;
            string spaceName = look.SpaceNameKey.Key is not null ? Localize(look.SpaceNameKey) : string.Empty;

            HeroCtaState ctaState;
            string ctaText;
            int shardPrice = 0;
            string lockReason = string.Empty;

            if (isPicked)
            {
                ctaState = HeroCtaState.Picked;
                ctaText = Localize(PickedKey);
            }
            else if (owned)
            {
                ctaState = HeroCtaState.Select;
                ctaText = Localize(SelectKey);
            }
            else if (spec.Unlock is not null && spec.Unlock.ShardPrice > 0)
            {
                bool canBuy = ClassUnlocks.CanBuy(spec.Id, profile, _catalog);
                ctaState = canBuy ? HeroCtaState.Unlock : HeroCtaState.Disabled;
                ctaText = Localize(UnlockKey);
                shardPrice = spec.Unlock.ShardPrice;
                lockReason = DeedLine(spec.Unlock);
            }
            else
            {
                ctaState = HeroCtaState.Disabled;
                ctaText = Localize(LockedKey);
                lockReason = DeedLine(spec.Unlock);
            }

            return new HeroDetailModel(
                Localize(spec.NameKey),
                Localize(spec.Weapon.Kind == WeaponKind.Cone ? MeleeKey : RangedKey),
                tag,
                owned,
                isPicked,
                Mathf.RoundToInt(spec.MaxHp),
                Mathf.RoundToInt(spec.Weapon.Damage),
                spec.Movement.Speed,
                Localize(AttackHeadingKey),
                attackName,
                Localize(SpaceHeadingKey),
                spaceName,
                ctaState,
                ctaText,
                shardPrice,
                lockReason);
        }

        private void ShowBody(ContentId characterId)
        {
            if (_preview == null || _looks == null || _stagePreview == null || characterId.Value is null)
            {
                SetRotateHint(false);
                return;
            }

            float scale = _stagePreview.canvas != null && _stagePreview.canvas.scaleFactor > 0f
                ? _stagePreview.canvas.scaleFactor
                : 1f;
            Vector2 size = _stagePreview.rectTransform.rect.size * scale;
            bool usable = size.x > 1f && size.y > 1f && float.IsFinite(size.x) && float.IsFinite(size.y);

            _preview.Resize(
                usable ? Mathf.RoundToInt(size.x) : FallbackPreviewPx,
                usable ? Mathf.RoundToInt(size.y) : FallbackPreviewPx);
            _stagePreview.texture = _preview.Texture;
            CharacterLook look = _looks.For(characterId);
            _preview.ShowInHeroes(look);
            SetRotateHint(look.Body != null);
        }

        private void SetRotateHint(bool visible)
        {
            if (_rotateHint != null)
            {
                _rotateHint.SetActive(visible);
            }
        }

        private IReadOnlyList<CharacterSpec> ShownCharacters() =>
            _roster is null ? _catalog.Characters : _roster.ShownFrom(_catalog);

        private static bool Contains(IReadOnlyList<CharacterSpec> list, ContentId id)
        {
            if (id.Value is null)
            {
                return false;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private string DeedLine(UnlockSpec unlock)
        {
            if (unlock is null)
            {
                return string.Empty;
            }

            if (unlock.DeedStage > 0)
            {
                return _localizer is null ? DeedStageKey.ToString() : _localizer.Format(DeedStageKey, unlock.DeedStage);
            }

            if (unlock.DeedBossId == King && unlock.DeedFinalModeId == Sunscar)
            {
                return Localize(SunscarKingKey);
            }

            if (unlock.DeedBossId == Apex)
            {
                return Localize(JungleApexKey);
            }

            if (unlock.DeedBossId.Value is not null
                && _catalog.TryGetBoss(unlock.DeedBossId, out BossSpec boss)
                && _catalog.TryGetEnemy(boss.EnemySpecId, out EnemySpec enemy))
            {
                return _localizer is null
                    ? DeedBossKey.ToString()
                    : _localizer.Format(DeedBossKey, Localize(enemy.NameKey));
            }

            return string.Empty;
        }

        private string Localize(LocKey key)
        {
            return _localizer is null ? key.ToString() : _localizer.Get(key);
        }
    }
}
