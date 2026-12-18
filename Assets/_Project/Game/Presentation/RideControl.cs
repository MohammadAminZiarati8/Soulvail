using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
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
    /// <summary>Apex action, separate from the six manual skills. Hold to inspect without acting.</summary>
    public sealed class RideControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ICancelHandler
    {
        private SkillArcInput _input;
        private ILocalizer _text;
        private Image _frame;
        private TMP_Text _action;
        private TMP_Text _seconds;
        private TMP_Text _tip;
        private RunState _pressed;
        private bool _canActOnPress;
        private RidePhase _phase;
        private float _start;
        private int _pointer;
        private int _revision;
        private int _shown = -1;
        private LocKey _label;

        internal static RideControl Create(Transform parent, SkillArcButton template, SkillArcInput input, ILocalizer text)
        {
            var root = new GameObject(nameof(RideControl), typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<RideControl>();
            view._input = input;
            view._text = text;
            view._frame = root.GetComponent<Image>();
            view._frame.sprite = template.Frame;
            view._frame.rectTransform.sizeDelta = Vector2.one * 52f;
            var centre = new GameObject("Centre", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            centre.transform.SetParent(root.transform, false);
            centre.raycastTarget = false;
            centre.sprite = template.Frame;
            centre.color = Palette.Ink;
            centre.rectTransform.sizeDelta = Vector2.one * 48f;
            view._action = Label("Action", 7, 42, 17, Palette.Wind);
            view._seconds = Label("Seconds", -9, 32, 16, Palette.Player);
            var hint = new GameObject("Hint", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            hint.transform.SetParent(root.transform, false);
            hint.color = Palette.EnemyBarTrack;
            hint.raycastTarget = false;
            hint.rectTransform.sizeDelta = new Vector2(146f, 38f);
            view._tip = Label("Explanation", 0, 138, 35, Palette.Wind);
            view._tip.transform.SetParent(hint.transform, false);
            view._tip.textWrappingMode = TextWrappingModes.Normal;
            hint.gameObject.SetActive(false);
            return view;

            TMP_Text Label(string title, float y, float width, float height, Color color)
            {
                var label = new GameObject(title, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                label.transform.SetParent(root.transform, false);
                label.rectTransform.sizeDelta = new Vector2(width, height);
                label.rectTransform.anchoredPosition = Vector2.up * y;
                label.font = template.Font;
                label.color = color;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.enableAutoSizing = true;
                label.fontSizeMin = 6;
                label.fontSizeMax = 15;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                return label;
            }
        }

        internal void Draw(RunState state)
        {
            bool enabledNow = _input.CanInteract && state.CanChangeRide;
            if (_pressed != null && !Valid(state))
                CancelPress();
            bool hint = _pressed != null && Time.unscaledTime - _start >= SkillArcInput.LongPressSeconds;
            var panel = (RectTransform)_tip.transform.parent;
            panel.anchoredPosition = Vector2.right * (((RectTransform)transform).anchorMin.x == 0 ? 105 : -105);
            panel.gameObject.SetActive(hint);
            _frame.color = !enabledNow ? Palette.Neutral : _pressed != null ? Palette.Wind : Palette.Player;
            (LocKey label, LocKey tip) = state.RidePhase switch
            {
                RidePhase.Calling => (new LocKey("ui.ride.cancel"), new LocKey("ui.ride.stop")),
                RidePhase.Mounted => (new LocKey("ui.ride.exit"), new LocKey("ui.ride.leave")),
                _ when !state.CanChangeRide => (new LocKey("ui.ride.wait"), new LocKey("ui.ride.heal")),
                _ => (new LocKey("ui.ride.call"), new LocKey("ui.ride.summon"))
            };
            if (_label != label)
            {
                _label = label;
                _action.text = _text.Get(label);
                _tip.text = _text.Get(tip);
            }
            int seconds = Mathf.CeilToInt(state.ApexRemaining);
            if (_shown != seconds)
            {
                _shown = seconds;
                _seconds.SetText("{0}", seconds);
            }
        }

        private bool Valid(RunState state) => _pressed == state && _input.CanInteract
            && _revision == _input.PauseRevision && state.RidePhase == _phase && state.CanChangeRide == _canActOnPress;

        public void OnPointerDown(PointerEventData data)
        {
            if (_pressed != null || !isActiveAndEnabled || data.button != PointerEventData.InputButton.Left
                || !_input.CanInteract || _input.CurrentRun is not { ApexRemaining: > 0f } state)
                return;
            _pressed = state;
            // A disabled press can inspect the reason, even if Fenrir recovers before release.
            _canActOnPress = state.CanChangeRide;
            _phase = state.RidePhase;
            _revision = _input.PauseRevision;
            _pointer = data.pointerId;
            _start = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (_pressed == null || data.pointerId != _pointer)
                return;
            if (_canActOnPress && data.button == PointerEventData.InputButton.Left && Valid(_input.CurrentRun)
                && Time.unscaledTime - _start < SkillArcInput.LongPressSeconds
                && !(data is ExtendedPointerEventData extended && extended.control?.parent is TouchControl touch
                    && touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled))
                _input.ChangeRide(_phase);
            CancelPress();
        }

        public void OnPointerExit(PointerEventData data)
        {
            if (data.pointerId == _pointer)
                CancelPress();
        }

        public void OnCancel(BaseEventData data) => CancelPress();
        private void OnDisable() => CancelPress();
        internal void CancelPress() => _pressed = null;
    }
}
