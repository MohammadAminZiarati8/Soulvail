using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    /// <summary>A plain circle. Pointer handlers only record gestures, never send commands.</summary>
    public sealed class SkillArcButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ICancelHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private Image _sweep;
        [SerializeField] private Image _border;
        [SerializeField] private TMP_Text _seconds;
        [SerializeField] private TMP_Text _auto;
        [SerializeField] private TMP_Text _lock;
        [SerializeField] private TMP_Text _pips;
        [SerializeField] private Sprite _placeholder;
        [SerializeField] private Sprite _padlock;
        [SerializeField] private Image _lockIcon;

        private SkillArcInput _input;
        private RunState _pressRun;
        private bool _interactive;
        private bool _blocked;
        private bool _held;
        private bool _longPressed;
        private float _pressedAt;
        private int _pointer;
        private int _revision;
        internal TMP_FontAsset Font => _seconds.font;
        internal Sprite Frame => _border.sprite;
        private float _displayUntil;
        private int _shownSeconds = -1;
        private int _shownShots = -1;
        private int _shownEvery = -1;
        private readonly char[] _shotPips = new char[8];

        public ContentId Id { get; private set; }
        public bool IsLocked { get; private set; }
        public bool ReadyGlow => _border.color == Palette.Player;
        public float Sweep => _sweep.fillAmount;
        public string Seconds => _seconds.text;
        public string LevelLabel => _lock.text;
        public bool AutoBadge => _auto.gameObject.activeSelf;
        internal RectTransform Rect => _border.rectTransform;

        public void Bind(ContentId id, SkillArcInput input, bool interactive, Sprite icon, Color tint)
        {
            CancelPress();
            _displayUntil = 0f;
            Id = id;
            _input = input;
            _interactive = interactive;
            _icon.sprite = icon != null ? icon : _placeholder;
            _icon.color = tint;
            _icon.rectTransform.sizeDelta = Vector2.one * (interactive ? 36f : 40f);
            _lockIcon.sprite = _padlock;
            _lockIcon.rectTransform.sizeDelta = Vector2.one * (interactive ? 20f : 24f);
            _lock.rectTransform.sizeDelta = new Vector2(50f, 16f);
            _lock.enableAutoSizing = true;
            _lock.fontSizeMin = 8f;
            _lock.fontSizeMax = 13f;
            _lock.textWrappingMode = TextWrappingModes.NoWrap;
            _auto.fontSize = 14f;
            _auto.rectTransform.anchoredPosition = new Vector2(17f, 17f);
            foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
            }

            _border.raycastTarget = interactive;
        }

        public void Draw(bool taken, int unlockLevel, int level, float fraction, float seconds,
            bool ready, bool auto, string levelText, Color tint, int shots = 0, int every = 0, float now = 0f, bool blocked = false)
        {
            IsLocked = !taken;
            _blocked = blocked;
            if (IsLocked || blocked)
            {
                CancelPress();
            }

            _icon.color = taken && !blocked ? tint : Palette.NodeLocked;
            _sweep.fillAmount = taken ? Mathf.Clamp01(fraction) : 0f;
            // A rank can shorten the next cooldown below the time still owed on this cast.
            // The runner caps its fraction at one. Keep the last observed deadline only
            // while that cap hides the remaining seconds, never to decide readiness.
            if (fraction >= 1f && _displayUntil > now + seconds)
                seconds = _displayUntil - now;
            else
                _displayUntil = now + seconds;

            int wholeSeconds = taken && fraction > 0f ? Mathf.CeilToInt(seconds) : 0;
            if (wholeSeconds != _shownSeconds)
            {
                _shownSeconds = wholeSeconds;
                if (wholeSeconds > 0)
                    _seconds.SetText("{0}", wholeSeconds);
                else
                    _seconds.text = string.Empty;
            }
            _auto.gameObject.SetActive(taken && auto && _interactive);
            _lockIcon.gameObject.SetActive(!taken || blocked);
            _lock.text = !taken && unlockLevel > level ? levelText : string.Empty;
            _border.color = taken && ready && _interactive ? Palette.Player : new Color(0.35f, 0.38f, 0.4f);
            // Volley can change on every shot. Reuse the glyph buffer between draws.
            if (shots != _shownShots || every != _shownEvery)
            {
                _shownShots = shots;
                _shownEvery = every;
                int pips = Mathf.Clamp(every, 0, _shotPips.Length);
                for (int i = 0; i < pips; i++)
                    _shotPips[i] = i < shots ? '●' : '○';
                _pips.SetCharArray(_shotPips, 0, pips);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_interactive || IsLocked || _blocked || _held || !isActiveAndEnabled || _input?.CanInteract != true
                || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            _held = true;
            _revision = _input.PauseRevision;
            _pressRun = _input.CurrentRun;
            _longPressed = false;
            _pointer = eventData.pointerId;
            _pressedAt = Time.unscaledTime;
        }

        public void StepHold(float now)
        {
            if (!_held || _longPressed)
                return;

            if (!isActiveAndEnabled || !_input.CanInteract || _input.CurrentRun != _pressRun || _revision != _input.PauseRevision)
            {
                CancelPress();
                return;
            }

            if (now >= _pressedAt + SkillArcInput.LongPressSeconds)
            {
                _longPressed = true;
                _input.Toggle(Id);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_held || eventData.pointerId != _pointer || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (eventData is ExtendedPointerEventData data && data.control?.parent is TouchControl touch
                && touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                CancelPress();
                return;
            }

            StepHold(Time.unscaledTime);
            if (_held && !_longPressed)
            {
                _input.Tap(Id);
            }

            CancelPress();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointer)
            {
                CancelPress();
            }
        }

        public void OnCancel(BaseEventData eventData) => CancelPress();

        private void OnDisable() => CancelPress();

        internal void CancelPress()
        {
            _held = false;
            _pressRun = null;
        }
    }
}
