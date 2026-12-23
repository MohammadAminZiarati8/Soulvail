using System;
using Soulvail.Core.Ports;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>Visual and interactive state of the <see cref="HeroDetailCard"/> CTA button.</summary>
    public enum HeroCtaState
    {
        Picked,
        Select,
        Unlock,
        Disabled,
    }

    /// <summary>Everything <see cref="HeroDetailCard"/> displays for one inspected hero (UI-13b).</summary>
    public readonly struct HeroDetailModel
    {
        public HeroDetailModel(
            string name,
            string role,
            string tag,
            bool isOwned,
            bool isPicked,
            int hp,
            int damage,
            float speed,
            string attackHeading,
            string attackName,
            string spaceHeading,
            string spaceName,
            HeroCtaState ctaState,
            string ctaText,
            int shardPrice,
            string lockReason)
        {
            Name = name;
            Role = role;
            Tag = tag;
            IsOwned = isOwned;
            IsPicked = isPicked;
            Hp = hp;
            Damage = damage;
            Speed = speed;
            AttackHeading = attackHeading;
            AttackName = attackName;
            SpaceHeading = spaceHeading;
            SpaceName = spaceName;
            CtaState = ctaState;
            CtaText = ctaText;
            ShardPrice = shardPrice;
            LockReason = lockReason;
        }

        public string Name { get; }

        public string Role { get; }

        public string Tag { get; }

        public bool IsOwned { get; }

        public bool IsPicked { get; }

        public int Hp { get; }

        public int Damage { get; }

        public float Speed { get; }

        public string AttackHeading { get; }

        public string AttackName { get; }

        public string SpaceHeading { get; }

        public string SpaceName { get; }

        public HeroCtaState CtaState { get; }

        public string CtaText { get; }

        public int ShardPrice { get; }

        public string LockReason { get; }
    }

    /// <summary>
    /// Low-text hero detail card for the redesigned <c>Heroes</c> tab (UI-13b): title, role,
    /// picked/ready/locked tag, <c>HP</c>/<c>DMG</c>/<c>SPD</c> chips, basic attack &amp; special
    /// move, and the <c>Select</c>/<c>Unlock</c>/<c>Picked</c> CTA.
    /// </summary>
    public sealed class HeroDetailCard : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _role;
        [SerializeField] private TMP_Text _tag;

        [Header("Stat chips")]
        [SerializeField] private TMP_Text _hpValue;
        [SerializeField] private TMP_Text _dmgValue;
        [SerializeField] private TMP_Text _spdValue;

        [Header("Moves")]
        [SerializeField] private GameObject _movesRow;
        [SerializeField] private Sprite _skillFrame;
        [SerializeField] private TMP_Text _attackHeading;
        [SerializeField] private TMP_Text _attackName;
        [SerializeField] private TMP_Text _spaceHeading;
        [SerializeField] private TMP_Text _spaceName;
        [SerializeField] private TMP_Text _lockReason;

        [Header("CTA")]
        [SerializeField] private Button _cta;
        [SerializeField] private TMP_Text _ctaLabel;
        [SerializeField] private GameObject _ctaPriceGroup;
        [SerializeField] private TMP_Text _ctaPrice;
        [SerializeField] private Sprite _greenButton;
        [SerializeField] private Sprite _greenPressed;
        [SerializeField] private Sprite _blueButton;
        [SerializeField] private Sprite _bluePressed;
        [SerializeField] private Sprite _greyButton;

        private bool _wired;
        private HeroSheetView _skills;
        private float _compactHeight;
        private float _bottom;

        /// <summary>Raised when the CTA button is tapped.</summary>
        public event Action ActionTapped;

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            if (_wired && _cta != null)
            {
                _cta.onClick.RemoveListener(OnCtaClicked);
                _wired = false;
            }
        }

        internal void LayoutLandscape(float split, float bottom)
        {
            var card = (RectTransform)transform;
            _bottom = bottom;
            if (_compactHeight == 0f)
            {
                _compactHeight = card.sizeDelta.y;
            }

            card.anchorMin = new Vector2(split, 0f);
            ((RectTransform)_cta.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 48f);
        }

        /// <summary>Renders <paramref name="model"/> into the card's labels, chips, and CTA.</summary>
        public void Show(in HeroDetailModel model, HeroSheet skills = null, ILocalizer localizer = null,
            string previewLabel = null, Action switchSheet = null)
        {
            Wire();

            Write(_name, model.Name);
            Write(_role, model.Role);

            if (_tag != null)
            {
                _tag.gameObject.SetActive(true);
                _tag.text = model.IsPicked
                    ? (model.Tag ?? string.Empty).ToUpperInvariant()
                    : model.Tag ?? string.Empty;
                _tag.color = model.IsPicked ? Palette.Player : Palette.Neutral;
            }

            Write(_hpValue, model.Hp.ToString());
            Write(_dmgValue, model.Damage.ToString());
            Write(_spdValue, model.Speed.ToString("0.#"));

            Write(_attackHeading, model.AttackHeading);
            Write(_attackName, model.AttackName);
            Write(_spaceHeading, model.SpaceHeading);
            Write(_spaceName, model.SpaceName);

            if (_lockReason != null)
            {
                bool hasReason = !model.IsOwned && !string.IsNullOrEmpty(model.LockReason);
                _lockReason.gameObject.SetActive(hasReason);
                _lockReason.text = hasReason ? model.LockReason : string.Empty;
            }

            ApplyCta(model);
            ShowSkills(skills, localizer, model.LockReason, previewLabel, switchSheet);
        }

        private void ShowSkills(HeroSheet sheet, ILocalizer localizer, string deed, string previewLabel, Action switchSheet)
        {
            if (_movesRow == null)
            {
                return;
            }

            bool expanded = sheet != null;
            var card = (RectTransform)transform;
            card.anchorMax = new Vector2(1f, expanded ? 1f : 0f);
            card.offsetMin = new Vector2(card.offsetMin.x, _bottom);
            card.offsetMax = new Vector2(card.offsetMax.x, expanded ? -8f : _bottom + _compactHeight);
            _movesRow.SetActive(!expanded);

            // The locked action is inert. Keep the deed visible there while the ranks scroll.
            bool showDeed = expanded && !string.IsNullOrEmpty(deed);
            _ctaLabel.enableAutoSizing = showDeed;
            _ctaLabel.textWrappingMode = showDeed ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            if (showDeed)
            {
                _ctaLabel.text = deed;
                _ctaLabel.fontSizeMin = 11f;
                _ctaLabel.fontSizeMax = 15f;
            }
            else
            {
                _ctaLabel.fontSize = 20f;
            }

            if (!expanded)
            {
                _skills?.Hide();
                return;
            }

            if (_skills == null)
            {
                var viewport = new GameObject("Skills", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
                var rect = (RectTransform)viewport.transform;
                rect.SetParent(card, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(14f, 62f);
                rect.offsetMax = new Vector2(-14f, -80f);
                viewport.GetComponent<Image>().color = Palette.Ink;
                var scroll = viewport.GetComponent<ScrollRect>();
                scroll.viewport = rect;
                scroll.content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
                scroll.content.SetParent(rect, false);
                AddScrollIndicator(scroll);
                _skills = viewport.AddComponent<HeroSheetView>();
                _skills.ConfigureSkills(scroll, _skillFrame, _name.font);
            }

            _skills.SetPreview(previewLabel, _blueButton, switchSheet);
            _skills.Show(sheet, localizer);
        }

        private static void AddScrollIndicator(ScrollRect scroll)
        {
            var track = new GameObject("Scroll position", typeof(RectTransform), typeof(Scrollbar));
            var rect = (RectTransform)track.transform;
            rect.SetParent(scroll.viewport, false);
            rect.anchorMin = Vector2.right;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-7f, 4f);
            rect.offsetMax = new Vector2(-3f, -4f);

            var handle = new GameObject("Thumb", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            handle.rectTransform.SetParent(rect, false);
            handle.rectTransform.sizeDelta = Vector2.zero;
            handle.color = Palette.Player;
            handle.raycastTarget = false;
            var bar = track.GetComponent<Scrollbar>();
            bar.interactable = false;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            scroll.verticalScrollbar = bar;
        }

        private void ApplyCta(in HeroDetailModel model)
        {
            if (_cta == null)
            {
                return;
            }

            switch (model.CtaState)
            {
                case HeroCtaState.Select:
                    _cta.interactable = true;
                    DressButton(_cta, _greenButton, _greenPressed);
                    break;
                case HeroCtaState.Unlock:
                    _cta.interactable = true;
                    DressButton(_cta, _blueButton, _bluePressed);
                    break;
                case HeroCtaState.Picked:
                case HeroCtaState.Disabled:
                default:
                    _cta.interactable = false;
                    DressButton(_cta, _greyButton, _greyButton);
                    break;
            }

            Write(_ctaLabel, model.CtaText);

            bool showPrice = (model.CtaState == HeroCtaState.Unlock || model.CtaState == HeroCtaState.Disabled)
                && model.ShardPrice > 0;

            if (_ctaPriceGroup != null)
            {
                _ctaPriceGroup.SetActive(showPrice);
            }

            if (_ctaPrice != null)
            {
                _ctaPrice.text = showPrice ? model.ShardPrice.ToString() : string.Empty;
                _ctaPrice.color = Palette.Essence;
            }
        }

        private static void DressButton(Button button, Sprite face, Sprite pressed)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState sprites = button.spriteState;
            sprites.pressedSprite = pressed != null ? pressed : face;
            sprites.disabledSprite = face;
            button.spriteState = sprites;

            if (button.targetGraphic is Image image && face != null)
            {
                image.sprite = face;
                image.color = Color.white;
                image.type = Image.Type.Sliced;
            }
        }

        private static void Write(TMP_Text label, string text)
        {
            if (label != null)
            {
                label.text = text ?? string.Empty;
            }
        }

        private void Wire()
        {
            if (_wired || _cta == null)
            {
                return;
            }

            _wired = true;
            _cta.onClick.AddListener(OnCtaClicked);
        }

        private void OnCtaClicked()
        {
            ActionTapped?.Invoke();
        }
    }
}
