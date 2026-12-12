using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>One hero tile's display data in <see cref="HeroStripView"/>.</summary>
    public readonly struct HeroStripItem
    {
        public HeroStripItem(
            ContentId id,
            string name,
            Sprite portrait,
            bool isPortrait,
            bool isOwned,
            bool isPicked,
            int shardPrice)
        {
            Id = id;
            Name = name;
            Portrait = portrait;
            IsPortrait = isPortrait;
            IsOwned = isOwned;
            IsPicked = isPicked;
            ShardPrice = shardPrice;
        }

        public ContentId Id { get; }

        public string Name { get; }

        public Sprite Portrait { get; }

        public bool IsPortrait { get; }

        public bool IsOwned { get; }

        public bool IsPicked { get; }

        public int ShardPrice { get; }
    }

    /// <summary>
    /// Horizontal roster strip for the redesigned <c>Heroes</c> tab (UI-13b): lists heroes in
    /// <c>ClassSelectRoster</c> order, rims the inspected tile in <see cref="Palette.Player"/>, and
    /// shows a padlock + optional <see cref="Palette.Essence"/> Shard price badge on locked tiles.
    /// </summary>
    public sealed class HeroStripView : MonoBehaviour
    {
        public const float TileWidthDp = 76f;
        public const float TileHeightDp = 96f;
        public const float TileGapDp = 8f;
        public const float LockedAlpha = 0.35f;

        [SerializeField] private RectTransform _content;
        [SerializeField] private Sprite _frame;
        [SerializeField] private Sprite _frameSelected;
        [SerializeField] private Sprite _lockSprite;
        [SerializeField] private Sprite _shardSprite;
        [SerializeField] private TMP_FontAsset _font;

        private readonly List<Tile> _tiles = new List<Tile>();

        /// <summary>Raised when any hero tile (owned or locked) is tapped.</summary>
        public event Action<ContentId> Tapped;

        /// <summary>Active and pooled tiles in roster order, for layout and unit tests.</summary>
        public IReadOnlyList<Tile> Tiles => _tiles;

        /// <summary>Draws <paramref name="items"/> in order and rims <paramref name="inspected"/> with <see cref="Palette.Player"/>.</summary>
        public void Show(IReadOnlyList<HeroStripItem> items, ContentId inspected)
        {
            if (items is null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            RectTransform parent = _content != null ? _content : (RectTransform)transform;
            EnsureLayout(parent);

            while (_tiles.Count < items.Count)
            {
                _tiles.Add(MakeTile(parent));
            }

            for (int i = 0; i < _tiles.Count; i++)
            {
                if (i >= items.Count)
                {
                    _tiles[i].Root.gameObject.SetActive(false);
                    continue;
                }

                Dress(_tiles[i], items[i], items[i].Id == inspected);
            }
        }

        private void Dress(Tile tile, in HeroStripItem item, bool isInspected)
        {
            tile.Id = item.Id;
            tile.Root.gameObject.SetActive(true);
            tile.Root.name = $"Tile_{item.Id.Value}";

            tile.Frame.sprite = _frame;
            tile.Frame.type = Image.Type.Sliced;
            tile.Frame.pixelsPerUnitMultiplier = 2.5f;

            tile.Rim.sprite = _frameSelected != null ? _frameSelected : _frame;
            tile.Rim.type = Image.Type.Sliced;
            tile.Rim.pixelsPerUnitMultiplier = 2.5f;
            tile.Rim.color = isInspected ? Palette.Player : Palette.Neutral;
            tile.Rim.gameObject.SetActive(isInspected);

            tile.Portrait.sprite = item.Portrait;
            tile.Portrait.enabled = item.Portrait != null;
            tile.Portrait.preserveAspect = true;
            tile.Portrait.color = item.IsOwned
                ? Color.white
                : new Color(Palette.NodeLocked.r, Palette.NodeLocked.g, Palette.NodeLocked.b, LockedAlpha);

            bool showPrice = !item.IsOwned && item.ShardPrice > 0;
            tile.Lock.sprite = _lockSprite;
            tile.Lock.enabled = _lockSprite != null;
            tile.Lock.gameObject.SetActive(!item.IsOwned && !showPrice);

            tile.PriceBadge.SetActive(showPrice);
            tile.PriceLabel.text = showPrice ? item.ShardPrice.ToString() : string.Empty;
            tile.PriceLabel.color = Palette.Essence;

            tile.NameLabel.text = item.Name ?? string.Empty;
            tile.NameLabel.color = isInspected ? Palette.Player : Palette.Neutral;
        }

        private static void EnsureLayout(RectTransform parent)
        {
            if (parent.GetComponent<HorizontalLayoutGroup>() == null)
            {
                var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = TileGapDp;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                layout.padding = new RectOffset(4, 4, 4, 4);
            }
        }

        private Tile MakeTile(RectTransform parent)
        {
            var rootObj = new GameObject("HeroTile", typeof(RectTransform), typeof(LayoutElement));
            rootObj.transform.SetParent(parent, false);
            var root = (RectTransform)rootObj.transform;
            root.sizeDelta = new Vector2(TileWidthDp, TileHeightDp);

            var element = rootObj.GetComponent<LayoutElement>();
            element.minWidth = TileWidthDp;
            element.preferredWidth = TileWidthDp;
            element.minHeight = TileHeightDp;
            element.preferredHeight = TileHeightDp;

            Image frame = MakeImage("Frame", root, new Vector2(0f, 0.22f), Vector2.one, Vector2.zero, Vector2.zero, false);
            frame.color = new Color(0.75f, 0.78f, 0.82f, 1f);

            Image rim = MakeImage("Rim", root, new Vector2(0f, 0.22f), Vector2.one, new Vector2(-3f, -3f), new Vector2(3f, 3f), false);
            rim.gameObject.SetActive(false);

            var plateObj = new GameObject("Plate", typeof(RectTransform), typeof(Image), typeof(Button));
            plateObj.transform.SetParent(root, false);
            var plateRect = (RectTransform)plateObj.transform;
            plateRect.anchorMin = new Vector2(0f, 0.22f);
            plateRect.anchorMax = Vector2.one;
            plateRect.offsetMin = new Vector2(4f, 4f);
            plateRect.offsetMax = new Vector2(-4f, -4f);
            var plateImg = plateObj.GetComponent<Image>();
            plateImg.color = new Color(0x16 / 255f, 0x1C / 255f, 0x22 / 255f, 0.85f);
            var button = plateObj.GetComponent<Button>();
            button.targetGraphic = plateImg;

            Image portrait = MakeImage(
                "Portrait",
                plateRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(4f, 4f),
                new Vector2(-4f, -4f),
                false);

            Image lockImg = MakeImage(
                "Lock",
                plateRect,
                new Vector2(0.5f, 0.06f),
                new Vector2(0.5f, 0.06f),
                new Vector2(-9f, 2f),
                new Vector2(9f, 20f),
                false);
            lockImg.preserveAspect = true;

            var badgeObj = new GameObject("PriceBadge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(plateRect, false);
            var badgeRect = (RectTransform)badgeObj.transform;
            badgeRect.anchorMin = new Vector2(0.08f, 0.04f);
            badgeRect.anchorMax = new Vector2(0.92f, 0.04f);
            badgeRect.pivot = new Vector2(0.5f, 0f);
            badgeRect.offsetMin = new Vector2(0f, 2f);
            badgeRect.offsetMax = new Vector2(0f, 19f);
            badgeObj.GetComponent<Image>().color = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.88f);

            if (_shardSprite != null)
            {
                Image shardIcon = MakeImage(
                    "Shard",
                    badgeRect,
                    new Vector2(0f, 0.1f),
                    new Vector2(0f, 0.9f),
                    new Vector2(2f, 0f),
                    new Vector2(14f, 0f),
                    false);
                shardIcon.sprite = _shardSprite;
                shardIcon.preserveAspect = true;
            }

            TMP_Text priceLabel = MakeText(
                "Price",
                badgeRect,
                new Vector2(_shardSprite != null ? 0.3f : 0f, 0f),
                Vector2.one,
                Vector2.zero,
                new Vector2(-2f, 0f),
                11f,
                TextAlignmentOptions.Center);

            TMP_Text nameLabel = MakeText(
                "Name",
                root,
                new Vector2(0f, 0f),
                new Vector2(1f, 0.22f),
                new Vector2(2f, 0f),
                new Vector2(-2f, 0f),
                11f,
                TextAlignmentOptions.Center);

            var tile = new Tile(root, button, frame, rim, portrait, lockImg, badgeObj, priceLabel, nameLabel);
            button.onClick.AddListener(() => Tapped?.Invoke(tile.Id));
            return tile;
        }

        private Image MakeImage(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var image = go.GetComponent<Image>();
            image.raycastTarget = raycast;
            return image;
        }

        private TMP_Text MakeText(
            string name,
            RectTransform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            float size,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = _font;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 9f;
            tmp.fontSizeMax = size;
            return tmp;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        /// <summary>One pooled tile in the strip.</summary>
        public sealed class Tile
        {
            public Tile(
                RectTransform root,
                Button button,
                Image frame,
                Image rim,
                Image portrait,
                Image lockImage,
                GameObject priceBadge,
                TMP_Text priceLabel,
                TMP_Text nameLabel)
            {
                Root = root;
                Button = button;
                Frame = frame;
                Rim = rim;
                Portrait = portrait;
                Lock = lockImage;
                PriceBadge = priceBadge;
                PriceLabel = priceLabel;
                NameLabel = nameLabel;
            }

            public ContentId Id { get; internal set; }

            public RectTransform Root { get; }

            public Button Button { get; }

            public Image Frame { get; }

            public Image Rim { get; }

            public Image Portrait { get; }

            public Image Lock { get; }

            public GameObject PriceBadge { get; }

            public TMP_Text PriceLabel { get; }

            public TMP_Text NameLabel { get; }
        }
    }
}
