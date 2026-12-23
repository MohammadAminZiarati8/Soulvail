using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Game.Authoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    /// <summary>Three authored slots and a separate, guarded confirmation of the preview.</summary>
    public sealed class PathCardsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _labelTemplate;
        [SerializeField] private Sprite _panelSprite;
        [SerializeField] private Sprite _buttonSprite;
        private readonly Button[] _cards = new Button[3];
        private readonly TMP_Text[] _names = new TMP_Text[3];
        private readonly TMP_Text[] _descriptions = new TMP_Text[3];
        private readonly TMP_Text[] _gates = new TMP_Text[3];
        private readonly Transform[] _strips = new Transform[3];
        private readonly Outline[] _edges = new Outline[3];
        private readonly int[] _iconCounts = new int[3];
        private TreeBlockView.RankedPane _list;
        private TMP_Text _selection;
        private Button _choose;
        private TMP_Text _chooseLabel;
        private Action<int> _preview;
        private Action _confirm;

        public bool ChooseEnabled => _choose != null && _choose.interactable;
        public Button Card(int index) => _cards[index];
        public string CardText(int index) => _names[index].text;
        public void Confirm() { if (ChooseEnabled) _confirm?.Invoke(); }

        public void ResetPreview()
        {
            _preview = null;
            _confirm = null;
            if (_choose != null)
                _choose.interactable = false;
        }

        public void Show(CharacterSpec character, ContentCatalog catalog, SkillIconBook icons, Sprite placeholder,
            ILocalizer loc, int level, bool open, ContentId selected, float px,
            Action<int> preview, Action confirm)
        {
            _preview = preview;
            _confirm = confirm;
            Build();
            int opens = character.PathOpensAtLevel;
            _selection.text = string.Empty;
            for (int i = 0; i < _cards.Length; i++)
            {
                PathSpec path = null;
                if (i < character.PathIds.Count)
                    catalog.TryGetPath(character.PathIds[i], out path);
                bool highlight = path != null && path.Id == selected;
                _cards[i].interactable = path != null;
                _cards[i].image.color = highlight ? Palette.PlayerBlocked : Color.white;
                _cards[i].image.pixelsPerUnitMultiplier = 12f / px;
                _edges[i].enabled = highlight;
                _edges[i].effectDistance = new Vector2(px * 2f, -px * 2f);
                _names[i].text = path == null ? loc.Get(new LocKey("ui.tree.coming-soon")) : loc.Get(path.NameKey);
                _names[i].color = path == null ? Palette.HudCaption : highlight ? Palette.PlayerGhost : Palette.HudText;
                _descriptions[i].text = path == null ? string.Empty : loc.Get(path.DescriptionKey);
                _gates[i].text = path != null && level < opens
                    ? loc.Format(new LocKey("ui.tree.unlocks-at"), opens) : string.Empty;
                if (highlight)
                    _selection.text = _names[i].text;

                for (int j = 0; j < _strips[i].childCount; j++)
                    _strips[i].GetChild(j).gameObject.SetActive(false);
                _iconCounts[i] = path?.Skills.Count ?? 0;
                for (int j = 0; j < _iconCounts[i]; j++)
                {
                    if (j == _strips[i].childCount)
                    {
                        var go = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image));
                        go.transform.SetParent(_strips[i], false);
                    }
                    var icon = _strips[i].GetChild(j).GetComponent<Image>();
                    ContentId id = path.Skills[j].Ranks.Tier(1)[0];
                    icon.sprite = icons?.For(id) ?? placeholder;
                    icon.color = level < opens ? Palette.HudCaption : icons?.TintFor(id) ?? Color.white;
                    icon.raycastTarget = false;
                    icon.preserveAspect = true;
                    icon.gameObject.SetActive(true);
                }
            }
            _choose.interactable = open && selected != default;
            _choose.image.pixelsPerUnitMultiplier = 8f / px;
            _chooseLabel.text = loc.Get(new LocKey("ui.tree.path.choose"));
            _chooseLabel.fontSize = 15f * px;
            _chooseLabel.alignment = TextAlignmentOptions.Center;
        }

        // In landscape keep the action and the selected name visible while comparing other cards.
        // On narrow screens the whole group travels with the rows instead.
        internal float Layout(float inset, float width, float height, float px, bool split, bool reset)
        {
            float gap = 4f * px;
            float button = 48f * px;
            float y = gap;
            float thirdExtra = 0f;

            for (int i = 0; i < _cards.Length; i++)
            {
                float cardWidth = width - 3f * gap;
                float cardHeight = LayoutCard(i, cardWidth, px);
                if (i == 2)
                    thirdExtra = cardHeight - button;
                TreeBlockView.Place((RectTransform)_cards[i].transform, gap, y, cardWidth, cardHeight);
                y += cardHeight + gap;
            }

            // Anchor the first two choices as if the last slot were still a 48 dp
            // placeholder. Its extra lines grow down into the scrollable list.
            float top = split ? Mathf.Max(0f, (height - (y - thirdExtra + gap + button)) / 2f) : 0f;
            float listHeight = split ? Mathf.Min(y, height - top - button - gap) : y;
            float total = listHeight + gap + button;
            TreeBlockView.Place((RectTransform)transform, inset, inset + top, width, total);
            _list.Layout(new Rect(0f, 0f, width, listHeight), y, px, reset && string.IsNullOrEmpty(_selection.text), false);
            float action = Mathf.Min(width * 0.48f, 152f * px);
            TreeBlockView.Place((RectTransform)_choose.transform, width - gap - action, total - button, action, button);
            TreeBlockView.Place(_chooseLabel.rectTransform, 0f, 0f, action, button);
            _selection.fontSize = 14f * px;
            _selection.alignment = TextAlignmentOptions.Center;
            _selection.textWrappingMode = TextWrappingModes.Normal;
            TreeBlockView.Place(_selection.rectTransform, gap, total - button, width - action - 2f * gap, button);
            return total;
        }

        private float LayoutCard(int index, float width, float px)
        {
            TMP_Text name = _names[index];
            TMP_Text description = _descriptions[index];
            TMP_Text gate = _gates[index];
            name.fontSize = 15f * px;
            description.fontSize = gate.fontSize = 12f * px;
            float pad = 10f * px;
            float inner = width - 2f * pad;
            if (!_cards[index].interactable)
            {
                TreeBlockView.Place(name.rectTransform, pad, 0f, inner, 48f * px);
                return 48f * px;
            }

            float line = 22f * px;
            float gateWidth = string.IsNullOrEmpty(gate.text) ? 0f : gate.GetPreferredValues(gate.text).x + 8f * px;
            float titleWidth = name.GetPreferredValues(name.text).x + 6f * px;
            int count = _iconCounts[index];
            bool wrap = inner - titleWidth - gateWidth < count * 16f * px;
            float side = Mathf.Min(20f * px, (inner - (wrap ? 0f : titleWidth + gateWidth)) / count);
            float iconTop = 5f * px + (wrap ? line : 0f);
            float textWidth = inner - (wrap ? 0f : side * count);
            TreeBlockView.Place(name.rectTransform, pad, 5f * px, textWidth - gateWidth, line);
            TreeBlockView.Place(gate.rectTransform, pad + textWidth - gateWidth, 5f * px, gateWidth, line);
            for (int j = 0; j < count; j++)
            {
                var icon = (RectTransform)_strips[index].GetChild(j);
                TreeBlockView.Place(icon, pad + (wrap ? j * side : inner - (count - j) * side), iconTop, side, side);
            }
            float body = description.GetPreferredValues(description.text, inner, Mathf.Infinity).y + px;
            TreeBlockView.Place(description.rectTransform, pad, iconTop + line, inner, body);
            return Mathf.Max(48f * px, iconTop + line + body + 6f * px);
        }

        private void Build()
        {
            if (_choose != null)
                return;
            _list = new TreeBlockView.RankedPane(transform, "PathList");
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                _cards[i] = MakeButton("PathCard", _list.Content, _panelSprite);
                _edges[i] = _cards[i].gameObject.AddComponent<Outline>();
                _edges[i].effectColor = Palette.Player;
                _cards[i].onClick.AddListener(() => { if (_cards[index].interactable) _preview?.Invoke(index); });
                _names[i] = Label(_cards[i].transform);
                _descriptions[i] = Label(_cards[i].transform);
                _descriptions[i].textWrappingMode = TextWrappingModes.Normal;
                _descriptions[i].color = Palette.HudText;
                _gates[i] = Label(_cards[i].transform);
                var strip = new GameObject("SkillStrip", typeof(RectTransform));
                strip.transform.SetParent(_cards[i].transform, false);
                var rect = (RectTransform)strip.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                _strips[i] = strip.transform;
            }
            _selection = Label(transform);
            _choose = MakeButton("Choose", transform, _buttonSprite);
            _choose.onClick.AddListener(Confirm);
            _chooseLabel = Label(_choose.transform);
        }

        private TMP_Text Label(Transform parent)
        {
            TMP_Text text = Instantiate(_labelTemplate, parent);
            text.gameObject.SetActive(true);
            text.raycastTarget = false;
            text.color = Palette.HudText;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private Button MakeButton(string label, Transform parent, Sprite sprite)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            return button;
        }
    }
}
