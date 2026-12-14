using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>The home screen's tabs, in bar order.</summary>
    public enum Tab
    {
        Heroes,
        Play,
        Places,
    }

    /// <summary>
    /// Three tabs between the end caps of a stone plate, one lit (UI-13a). UGUI layout groups own
    /// sizing; this component wires taps, writes the three localized labels, and lights the active
    /// tab in <see cref="Palette.Player"/>.
    /// </summary>
    public sealed class TabBar : MonoBehaviour
    {
        /// <summary>The bar's height, in dp.</summary>
        public const float HeightDp = 72f;

        private const float PressedGrey = 0.8f;
        private static readonly Color PlateColor = new Color(0x12 / 255f, 0x17 / 255f, 0x1D / 255f, 1f);
        private static readonly Color ActivePlateColor = new Color(0x1A / 255f, 0x28 / 255f, 0x32 / 255f, 1f);
        private static readonly Color InactivePlateColor = new Color(0f, 0f, 0f, 0f);

        private static readonly LocKey[] Keys =
        {
            new LocKey("ui.tab.heroes"),
            new LocKey("ui.tab.play"),
            new LocKey("ui.tab.places"),
        };

        [Tooltip("Heroes, Play, Places — in that order, left to right. Each button's target graphic is its tile.")]
        [SerializeField] private Button[] _tabs = new Button[3];

        [SerializeField] private TMP_Text[] _labels = new TMP_Text[3];

        [Tooltip("Top accent strips for Heroes, Play, Places — only the active tab's strip is enabled.")]
        [SerializeField] private Image[] _accentBars = new Image[3];

        [Tooltip("Background plates for Heroes, Play, Places — lit on the active tab.")]
        [SerializeField] private Image[] _activePlates = new Image[3];

        [Tooltip("The bar's own Image, wearing TabBar_Plate.")]
        [SerializeField] private Image _plate;

        [Tooltip("Off tiles: Heroes, Play, Places.")]
        [SerializeField] private Sprite[] _icons = new Sprite[3];

        [Tooltip("Lit tiles, in the same order.")]
        [SerializeField] private Sprite[] _iconsOn = new Sprite[3];

        private Tab _selected = Tab.Play;
        private bool _wired;

        /// <summary>Raised when the player taps a tab, whether or not it is the lit one.</summary>
        public event Action<Tab> Selected;

        /// <summary>The lit tab.</summary>
        public Tab Current => _selected;

        /// <summary>Lights <paramref name="tab"/> in <see cref="Palette.Player"/> and dims the others. Raises nothing.</summary>
        public void Show(Tab tab)
        {
            _selected = tab;
            Dress();
        }

        /// <summary>Wires the taps and writes the three labels.</summary>
        public void Configure(ILocalizer localizer)
        {
            if (!_wired)
            {
                _wired = true;

                for (int i = 0; i < _tabs.Length; i++)
                {
                    if (_tabs[i] != null)
                    {
                        Tab tab = (Tab)i;
                        _tabs[i].onClick.AddListener(() => Selected?.Invoke(tab));
                    }
                }
            }

            for (int i = 0; i < _labels.Length; i++)
            {
                if (_labels[i] != null)
                {
                    _labels[i].text = localizer is null ? Keys[i].ToString() : localizer.Get(Keys[i]);
                }
            }

            Dress();
        }

        private static Sprite Pick(Sprite[] sprites, int index) => sprites != null && index < sprites.Length ? sprites[index] : null;

        private void Dress()
        {
            if (_plate != null)
            {
                if (_plate.sprite != null)
                {
                    _plate.type = Image.Type.Sliced;
                    _plate.color = Color.white;
                }
                else
                {
                    _plate.type = Image.Type.Simple;
                    _plate.color = PlateColor;
                }

                _plate.raycastTarget = false;
            }

            for (int i = 0; i < _tabs.Length; i++)
            {
                if (_tabs[i] == null)
                {
                    continue;
                }

                bool lit = i == (int)_selected;

                // A press tints the tile; there is no pressed sprite.
                _tabs[i].transition = Selectable.Transition.ColorTint;

                ColorBlock colors = _tabs[i].colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Color.white;
                colors.selectedColor = Color.white;
                colors.pressedColor = new Color(PressedGrey, PressedGrey, PressedGrey, 1f);
                _tabs[i].colors = colors;

                if (_tabs[i].targetGraphic is Image image)
                {
                    image.sprite = Pick(lit ? _iconsOn : _icons, i);
                    image.color = Color.white;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = true;
                }

                if (i < _labels.Length && _labels[i] != null)
                {
                    _labels[i].color = lit ? Palette.Player : Palette.Neutral;
                }

                if (_accentBars != null && i < _accentBars.Length && _accentBars[i] != null)
                {
                    _accentBars[i].gameObject.SetActive(lit);
                    _accentBars[i].color = Palette.Player;
                }

                Image activePlate = _activePlates != null && i < _activePlates.Length && _activePlates[i] != null
                    ? _activePlates[i]
                    : _tabs[i].GetComponent<Image>();

                if (activePlate != null)
                {
                    activePlate.color = lit ? ActivePlateColor : InactivePlateColor;
                }
            }
        }
    }
}
