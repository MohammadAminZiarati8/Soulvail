using System;
using Soulvail.Core.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>Interactive state of a <see cref="PlaceCardView"/>.</summary>
    public enum PlaceCardState
    {
        Open,
        Locked,
        Soon,
    }

    /// <summary>Display model for one card in <see cref="PlaceList"/> (UI-13c).</summary>
    public readonly struct PlaceCardModel
    {
        public PlaceCardModel(
            ContentId id,
            string title,
            Sprite art,
            PlaceCardState state,
            bool isPicked,
            string pickedText,
            string statusText,
            bool isFinished)
        {
            Id = id;
            Title = title;
            Art = art;
            State = state;
            IsPicked = isPicked;
            PickedText = pickedText;
            StatusText = statusText;
            IsFinished = isFinished;
        }

        public ContentId Id { get; }

        public string Title { get; }

        public Sprite Art { get; }

        public PlaceCardState State { get; }

        public bool IsPicked { get; }

        public string PickedText { get; }

        public string StatusText { get; }

        public bool IsFinished { get; }
    }

    /// <summary>
    /// Dumb card view for the redesigned <c>Places</c> tab (UI-13c): art, title, <c>Picked</c> tag
    /// with <see cref="Palette.Player"/> border, status line, lock overlay, and tap event.
    /// </summary>
    public sealed class PlaceCardView : MonoBehaviour
    {
        public const float SoonAlpha = 0.5f;

        [SerializeField] private Button _button;
        [SerializeField] private Image _art;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _border;
        [SerializeField] private Image _scrim;
        [SerializeField] private Image _lockIcon;
        [SerializeField] private TMP_Text _titleLabel;
        [SerializeField] private GameObject _pickedBadge;
        [SerializeField] private TMP_Text _pickedLabel;
        [SerializeField] private TMP_Text _statusLabel;

        private ContentId _id;
        private bool _tappable;
        private bool _wired;

        /// <summary>Raised when an open card is tapped. Never fires for locked or soon cards.</summary>
        public event Action<ContentId> Tapped;

        public ContentId Id => _id;

        public PlaceCardState State { get; private set; }

        public bool IsPicked { get; private set; }

        public Button Button => _button;

        public Image Art => _art;

        public Image Frame => _frame;

        public Image Border => _border;

        public Image Scrim => _scrim;

        public Image LockIcon => _lockIcon;

        public TMP_Text TitleLabel => _titleLabel;

        public GameObject PickedBadge => _pickedBadge;

        public TMP_Text PickedLabel => _pickedLabel;

        public TMP_Text StatusLabel => _statusLabel;

        private static Color FlatPlate => Color.Lerp(Palette.Ink, Color.white, 0.14f);

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            if (_wired && _button != null)
            {
                _button.onClick.RemoveListener(OnClicked);
                _wired = false;
            }
        }

        /// <summary>Dresses the card from <paramref name="model"/>.</summary>
        public void Show(in PlaceCardModel model)
        {
            Wire();

            _id = model.Id;
            State = model.State;
            _tappable = model.State == PlaceCardState.Open;
            IsPicked = _tappable && model.IsPicked;

            if (_button != null)
            {
                _button.interactable = _tappable;
            }

            if (_art != null)
            {
                _art.sprite = model.Art;
                _art.color = ResolveArtColor(model.State, model.Art != null);
            }

            if (_border != null)
            {
                _border.gameObject.SetActive(IsPicked);
                _border.color = IsPicked ? Palette.Player : Color.white;
            }

            if (_lockIcon != null)
            {
                _lockIcon.gameObject.SetActive(model.State == PlaceCardState.Locked);
            }

            if (_pickedBadge != null)
            {
                _pickedBadge.SetActive(IsPicked);
            }

            if (_pickedLabel != null)
            {
                if (_pickedBadge == null)
                {
                    _pickedLabel.gameObject.SetActive(IsPicked);
                }

                _pickedLabel.text = IsPicked
                    ? (model.PickedText ?? string.Empty).ToUpperInvariant()
                    : string.Empty;
                _pickedLabel.color = Palette.Player;
            }

            if (_titleLabel != null)
            {
                _titleLabel.text = string.IsNullOrEmpty(model.Title)
                    ? string.Empty
                    : model.Title.ToUpperInvariant();
                _titleLabel.color = _tappable ? Palette.HudText : Palette.Neutral;
            }

            if (_statusLabel != null)
            {
                bool hasStatus = model.State != PlaceCardState.Soon && !string.IsNullOrEmpty(model.StatusText);
                _statusLabel.gameObject.SetActive(hasStatus);
                _statusLabel.text = hasStatus ? model.StatusText : string.Empty;
                _statusLabel.color = model.IsFinished ? Palette.Essence : Palette.Neutral;
            }
        }

        private static Color ResolveArtColor(PlaceCardState state, bool hasSprite)
        {
            switch (state)
            {
                case PlaceCardState.Soon:
                    return hasSprite
                        ? new Color(1f, 1f, 1f, SoonAlpha)
                        : new Color(FlatPlate.r, FlatPlate.g, FlatPlate.b, SoonAlpha);
                case PlaceCardState.Locked:
                    return hasSprite
                        ? Palette.NodeLocked
                        : Color.Lerp(FlatPlate, Palette.NodeLocked, 0.6f);
                default:
                    return hasSprite ? Color.white : FlatPlate;
            }
        }

        private void Wire()
        {
            if (_wired || _button == null)
            {
                return;
            }

            _button.onClick.AddListener(OnClicked);
            _wired = true;
        }

        private void OnClicked()
        {
            if (_tappable)
            {
                Tapped?.Invoke(_id);
            }
        }
    }
}
