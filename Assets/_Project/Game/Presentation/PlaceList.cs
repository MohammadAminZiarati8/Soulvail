using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Authoring;
using TMPro;
using UnityEngine;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// The redesigned Places tab (UI-13c): pools <see cref="PlaceCardView"/> instances inside a
    /// UGUI <c>ScrollRect</c>, one per listed <see cref="ModeSpec"/> in catalog order plus a
    /// trailing <c>ui.places.soon</c> card. Geometry lives in <c>PlaceCard.prefab</c> and
    /// <c>Menu.unity</c>.
    /// </summary>
    public sealed class PlaceList : MonoBehaviour
    {
        private static readonly LocKey TitleKey = new LocKey("ui.places.title");
        private static readonly LocKey PickedKey = new LocKey("ui.heroes.picked");
        private static readonly LocKey BestKey = new LocKey("ui.places.best");
        private static readonly LocKey FinishedKey = new LocKey("ui.places.finished");
        private static readonly LocKey LockedKey = new LocKey("ui.places.locked");
        private static readonly LocKey SoonKey = new LocKey("ui.places.soon");

        [Tooltip("PlaceCard.prefab template pooled inside Content.")]
        [SerializeField] private PlaceCardView _cardPrefab;

        [Tooltip("ScrollRect Content transform holding pooled PlaceCardView instances.")]
        [SerializeField] private RectTransform _content;

        [Tooltip("Tab header label.")]
        [SerializeField] private TMP_Text _title;

        [Tooltip("PlaceCard_Soon: muted art for the trailing more-places card.")]
        [SerializeField] private Sprite _soonPicture;

        private readonly List<PlaceCardView> _pool = new List<PlaceCardView>();
        private readonly List<PlaceCardView> _activeCards = new List<PlaceCardView>();
        private ContentCatalog _catalog;
        private ILocalizer _localizer;
        private PlaceLookBook _pictures;
        private ContentId[] _listed = Array.Empty<ContentId>();

        /// <summary>Raised when an open place card is tapped. Never for locked or soon cards.</summary>
        public event Action<ContentId> Tapped;

        /// <summary>Active cards from the last <see cref="Show"/>, in display order.</summary>
        public IReadOnlyList<PlaceCardView> Cards => _activeCards;

        /// <param name="catalog">What places exist.</param>
        /// <param name="localizer">What turns the list's keys and place names into words.</param>
        /// <param name="pictures">What gives each place its picture. Null leaves cards flat.</param>
        /// <exception cref="ArgumentNullException">The catalog or the localizer is null.</exception>
        public void Configure(ContentCatalog catalog, ILocalizer localizer, PlaceLookBook pictures = null)
        {
            _pictures = pictures;
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        }

        /// <summary>Renders one card per listed place in catalog order plus the trailing soon card.</summary>
        public void Show(in PlayerProfile profile, ContentId picked)
        {
            if (_catalog is null || _localizer is null)
            {
                return;
            }

            if (_cardPrefab == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(PlaceList)} has no {nameof(PlaceCardView)} prefab assigned.");
            }

            gameObject.SetActive(true);

            if (_title != null)
            {
                _title.text = _localizer.Get(TitleKey);
            }

            if (_listed.Length < _catalog.Modes.Count)
            {
                _listed = new ContentId[_catalog.Modes.Count];
            }

            int count = PlaceUnlocks.Listed(_catalog, _listed);
            int total = count + 1;
            RectTransform parent = _content != null ? _content : (RectTransform)transform;

            while (_pool.Count < total)
            {
                PlaceCardView card = Instantiate(_cardPrefab, parent, false);
                card.Tapped += OnCardTapped;
                _pool.Add(card);
            }

            _activeCards.Clear();

            for (int i = 0; i < _pool.Count; i++)
            {
                PlaceCardView card = _pool[i];

                if (i < count)
                {
                    card.gameObject.SetActive(true);
                    card.name = $"PlaceCard_{_listed[i].Value}";
                    card.Show(BuildPlaceModel(_listed[i], profile, picked));
                    _activeCards.Add(card);
                }
                else if (i == count)
                {
                    card.gameObject.SetActive(true);
                    card.name = "PlaceCard_Soon";
                    card.Show(BuildSoonModel());
                    _activeCards.Add(card);
                }
                else
                {
                    card.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Takes the list down.</summary>
        public void Hide() => gameObject.SetActive(false);

        private void OnDestroy()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null)
                {
                    _pool[i].Tapped -= OnCardTapped;
                }
            }
        }

        private PlaceCardModel BuildPlaceModel(ContentId id, in PlayerProfile profile, ContentId picked)
        {
            ModeSpec mode = _catalog.Mode(id);
            bool open = PlaceUnlocks.IsUnlocked(id, profile, _catalog);
            bool finished = open && PlaceUnlocks.IsFinished(id, profile);
            bool isPicked = open && id == picked;
            int best = profile.BestStage(id);

            string status = string.Empty;

            if (!open)
            {
                status = _localizer.Format(LockedKey, _localizer.Get(_catalog.Mode(mode.UnlockedBy).NameKey));
            }
            else if (finished)
            {
                status = _localizer.Get(FinishedKey);
            }
            else if (best > 0)
            {
                status = _localizer.Format(BestKey, best, mode.FinalStage);
            }

            return new PlaceCardModel(
                id,
                _localizer.Get(mode.NameKey),
                _pictures?.For(id),
                open ? PlaceCardState.Open : PlaceCardState.Locked,
                isPicked,
                isPicked ? _localizer.Get(PickedKey) : string.Empty,
                status,
                finished);
        }

        private PlaceCardModel BuildSoonModel()
        {
            return new PlaceCardModel(
                default,
                _localizer.Get(SoonKey),
                _soonPicture,
                PlaceCardState.Soon,
                isPicked: false,
                pickedText: string.Empty,
                statusText: string.Empty,
                isFinished: false);
        }

        private void OnCardTapped(ContentId id) => Tapped?.Invoke(id);
    }
}
