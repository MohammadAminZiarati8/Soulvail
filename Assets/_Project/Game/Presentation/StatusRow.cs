using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// The player's statuses under the HP bar (MK-05): a rimmed icon each, a radial sweep when timed,
    /// a count on the icon and a countdown to the next stack loss or expiry.
    /// </summary>
    public sealed class StatusRow : MonoBehaviour
    {
        /// <summary>A buff's rim: the player's cyan.</summary>
        public static readonly Color BuffRim = Palette.Player;

        /// <summary>A debuff's rim: pale violet, because red is the enemy's (colour law).</summary>
        public static readonly Color DebuffRim = new Color(0.78f, 0.71f, 0.99f, 1f);
        public static readonly Color PoisonTint = DebuffRim;

        [SerializeField] private StatusIconBook _icons;
        [SerializeField] private Sprite _sweepSprite;

        private readonly Image[] _rims = new Image[StatusBoard.Capacity];
        private readonly Image[] _iconImages = new Image[StatusBoard.Capacity];
        private readonly Image[] _stackBacks = new Image[StatusBoard.Capacity];
        private readonly Image[] _sweeps = new Image[StatusBoard.Capacity];
        private readonly TMP_Text[] _stacks = new TMP_Text[StatusBoard.Capacity];
        private readonly TMP_Text[] _timers = new TMP_Text[StatusBoard.Capacity];
        private readonly ContentId[] _shownIds = new ContentId[StatusBoard.Capacity];
        private readonly int[] _shownStacks = new int[StatusBoard.Capacity];
        private readonly int[] _shownTenths = new int[StatusBoard.Capacity];
        private readonly ContentId _poisonId = new("status.poisoned");
        private readonly ContentId _rhythmId = new(BattleRhythm.StatusKey);
        private readonly ContentId _perfectId = new("status.perfect-rhythm");
        private string _perfectTime;
        private readonly ContentId _stormId = new(AxeStormHandler.StatusKey);
        private string _rhythmCount = "{0}";
        private string _rhythmTime = "{1:0.0}";
        private string _stormTime = "{0:0.0}";
        private Sprite _poisonDrop;
        private Texture2D _poisonShading;
        private IRunSession _session;
        private Canvas _canvas;
        private bool _built;
        private bool _loggedRefusal;
        private float _lastPx;

        [Inject]
        public void Construct(IRunSession session, ILocalizer localizer)
        {
            HideFrom(0);
            _session = session;
            _loggedRefusal = false;

            // Split the authored row once so changes to the clock don't dirty the stack badge.
            string rhythm = localizer.Get(new LocKey("ui.hud.battle-rhythm"));
            int timer = rhythm.IndexOf("{1", System.StringComparison.Ordinal);
            if (timer > 0)
            {
                _rhythmCount = rhythm.Substring(0, timer).TrimEnd();
                _rhythmTime = rhythm.Substring(timer);
            }
            _perfectTime = localizer.Get(new LocKey("ui.hud.perfect-rhythm"));
            _stormTime = localizer.Get(new LocKey("ui.hud.axe-storm"));
            EnsureBuilt();
        }

        public Image Rim(int i) => _rims[i];
        public Image Icon(int i) => _iconImages[i];
        public Image Sweep(int i) => _sweeps[i];
        public TMP_Text Stacks(int i) => _stacks[i];
        public TMP_Text Timer(int i) => _timers[i];
        public bool IsShown(int i) => _built && _rims[i].gameObject.activeSelf;

        private void Update()
        {
            RunState state = _session?.State;
            if (state is null)
            {
                HideFrom(0);
                return;
            }

            if (state.StatusRefused && !_loggedRefusal)
            {
                _loggedRefusal = true;
                Debug.LogWarning("StatusRow: a ninth status was refused; eight is the design ceiling (MK-05).", this);
            }

            int count = state.StatusCount;
            if (count > 0)
                Place();
            for (int i = 0; i < count; i++)
            {
                DrawCell(i, state.StatusAt(i));
            }

            HideFrom(count);
        }

        /// <summary>Dresses slot <paramref name="index"/> for <paramref name="entry"/>.</summary>
        public void Draw(int index, in StatusEntry entry)
        {
            EnsureBuilt();
            Place();
            DrawCell(index, entry);
        }

        internal ArenaHudAtlas Atlas { get; set; }

        private void DrawCell(int index, in StatusEntry entry)
        {
            bool changed = _shownIds[index] != entry.Id;
            if (changed)
            {
                _shownIds[index] = entry.Id;
                SetIcon(index, entry.Id);
                _stackBacks[index].enabled = entry.Id == _perfectId;
                _rims[index].gameObject.SetActive(true);
            }
            _rims[index].color = entry.IsBuff ? BuffRim : DebuffRim;

            bool timed = entry.IsTimed;
            _sweeps[index].enabled = timed;
            _sweeps[index].fillAmount = timed ? entry.Fraction : 0f;

            bool perfect = entry.Id == _perfectId;
            bool rhythm = entry.Id == _rhythmId;
            bool storm = entry.Id == _stormId;
            int stacks = perfect || rhythm || (!storm && entry.Stacks > 1) ? entry.Stacks : 0;
            if (changed || _shownStacks[index] != stacks)
            {
                _shownStacks[index] = stacks;
                SetNumber(_stacks[index], stacks > 0, rhythm ? _rhythmCount : "{0}", stacks);
            }

            // Round up so the last fraction of a tenth never reads zero before expiry.
            int tenths = timed && (perfect || rhythm || storm)
                ? Mathf.CeilToInt(entry.Remaining * 10f) : 0;
            if (changed || _shownTenths[index] != tenths)
            {
                _shownTenths[index] = tenths;
                if (rhythm)
                    SetNumber(_timers[index], tenths > 0, _rhythmTime, stacks, tenths / 10f);
                else
                    SetNumber(_timers[index], tenths > 0, perfect ? _perfectTime : _stormTime, tenths / 10f);
            }
        }

        private static void SetNumber(TMP_Text text, bool visible, string format, float first, float second = 0f)
        {
            if (visible)
            {
                text.SetText(format, first, second);
                text.enabled = true;
            }
            else
                ClearNumber(text);
        }

        private static void ClearNumber(TMP_Text text)
        {
            text.enabled = false;
            text.text = string.Empty;
        }

        private void SetIcon(int index, ContentId id)
        {
            Sprite icon = _icons != null ? _icons.For(id) : null;
            bool poisoned = id == _poisonId;
            if (poisoned && icon != null && _poisonDrop == null)
            {
                BuildPoisonDrop(icon);
            }

            _iconImages[index].sprite = Atlas ? Atlas.For(icon) : icon;
            _iconImages[index].overrideSprite = poisoned ? _poisonDrop : null;
            _iconImages[index].color = poisoned ? PoisonTint : Color.white;
        }

        private void BuildPoisonDrop(Sprite source)
        {
            // The shared enemy sprite is green and has read/write disabled. Copy its shading once
            // so the hero can tint the drop violet without recolouring the enemy sprite.
            Texture2D original = source.texture;
            RenderTexture copy = RenderTexture.GetTemporary(original.width, original.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(original, copy);
                RenderTexture.active = copy;
                Rect rect = source.rect;
                _poisonShading = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
                _poisonShading.ReadPixels(rect, 0, 0, false);
                Color32[] pixels = _poisonShading.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    byte shade = pixels[i].g;
                    pixels[i] = new Color32(shade, shade, shade, pixels[i].a);
                }

                _poisonShading.SetPixels32(pixels);
                _poisonShading.Apply(false, true);
                var bounds = new Rect(0f, 0f, rect.width, rect.height);
                _poisonDrop = Sprite.Create(_poisonShading, bounds, new Vector2(0.5f, 0.5f));
                _poisonDrop.name = source.name;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(copy);
            }
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(_poisonDrop);
                Destroy(_poisonShading);
            }
            else
            {
                DestroyImmediate(_poisonDrop);
                DestroyImmediate(_poisonShading);
            }
        }

        /// <summary>Hides every slot from <paramref name="count"/> on.</summary>
        public void HideFrom(int count)
        {
            if (!_built)
            {
                return;
            }

            for (int i = count; i < StatusBoard.Capacity; i++)
            {
                if (_shownIds[i] != default)
                {
                    _rims[i].gameObject.SetActive(false);
                    _rims[i].color = Color.white;
                    _iconImages[i].overrideSprite = null;
                    _iconImages[i].sprite = null;
                    _iconImages[i].color = Color.white;
                    _sweeps[i].enabled = false;
                    _sweeps[i].fillAmount = 0f;
                    ClearNumber(_stacks[i]);
                    ClearNumber(_timers[i]);
                    _shownIds[i] = default;
                    _shownStacks[i] = 0;
                    _shownTenths[i] = 0;
                }
            }
        }

        private void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            _canvas = GetComponentInParent<Canvas>();
            // Share the HUD's outlined Lilita One asset instead of TMP's default font.
            TMP_Text reference = _canvas != null ? _canvas.GetComponentInChildren<TMP_Text>(true) : null;
            for (int i = 0; i < StatusBoard.Capacity; i++)
            {
                _rims[i] = NewImage("Status" + i, transform);
                _rims[i].gameObject.SetActive(false);
                _iconImages[i] = NewImage("Icon", _rims[i].transform);
                _iconImages[i].color = Color.white;
                Inset(_iconImages[i].rectTransform, 0.1f);

                _sweeps[i] = NewImage("Sweep", _rims[i].transform);
                _sweeps[i].sprite = _sweepSprite;
                _sweeps[i].color = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.55f);
                _sweeps[i].type = Image.Type.Filled;
                _sweeps[i].fillMethod = Image.FillMethod.Radial360;
                _sweeps[i].fillOrigin = (int)Image.Origin360.Top;
                _sweeps[i].fillClockwise = false;
                Inset(_sweeps[i].rectTransform, 0.1f);

                _sweeps[i].enabled = false;
                _sweeps[i].fillAmount = 0f;

                // Keep even the first stack legible over the bright cyan rim and moving sweep.
                _stackBacks[i] = NewImage("StackBacking", _rims[i].transform);
                _stackBacks[i].color = Palette.Ink;
                _stackBacks[i].enabled = false;
                var backing = _stackBacks[i].rectTransform;
                backing.anchorMin = new Vector2(0.58f, 0f);
                backing.anchorMax = new Vector2(1f, 0.6f);
                backing.offsetMin = backing.offsetMax = Vector2.zero;
                _stacks[i] = NewNumber("Stacks", _rims[i].transform, reference);
                _stacks[i].alignment = TextAlignmentOptions.BottomRight;
                _stacks[i].fontStyle = FontStyles.Bold;
                Inset(_stacks[i].rectTransform, 0f);

                _timers[i] = NewNumber("Timer", _rims[i].transform, reference);
                _timers[i].alignment = TextAlignmentOptions.Top;
                _timers[i].enableAutoSizing = true;
                RectTransform timer = _timers[i].rectTransform;
                timer.anchorMin = timer.anchorMax = new Vector2(0.5f, 0f);
                timer.pivot = new Vector2(0.5f, 1f);
                timer.anchoredPosition = Vector2.zero;
            }
        }

        private static TMP_Text NewNumber(string name, Transform parent, TMP_Text reference)
        {
            // Let TMP load its defaults before parenting under the inactive pooled cell.
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            if (reference != null)
                text.font = reference.font;
            text.color = Palette.HudText;
            text.raycastTarget = false;
            ClearNumber(text);
            return text;
        }

        private void Place()
        {
            float px = PixelsPerDp();
            if (Mathf.Approximately(px, _lastPx))
            {
                return;
            }

            _lastPx = px;
            for (int i = 0; i < StatusBoard.Capacity; i++)
            {
                RectTransform rect = _rims[i].rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = Vector2.one * (HudLayout.StatusSizeDp * px);
                rect.anchoredPosition = new Vector2(HudLayout.StatusLeftDp(i), -HudLayout.SkillRowTopDp) * px;
                _stacks[i].fontSize = HudLayout.StatusSizeDp * 0.55f * px;
                // Allow a second line for pseudo-localization inside the band above the boss.
                _timers[i].rectTransform.sizeDelta = new Vector2(HudLayout.StatusSizeDp + 2f,
                    HudLayout.BossTopDp - HudLayout.SkillRowTopDp - HudLayout.StatusSizeDp) * px;
                _timers[i].fontSizeMin = 9f * px;
                _timers[i].fontSizeMax = 12f * px;
            }
        }

        private static Image NewImage(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }

        private static void Inset(RectTransform rect, float fraction)
        {
            rect.anchorMin = Vector2.one * fraction;
            rect.anchorMax = Vector2.one * (1f - fraction);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private float PixelsPerDp()
        {
            float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            return StickShaper.PixelsPerDp(Screen.dpi) / scale;
        }
    }
}
