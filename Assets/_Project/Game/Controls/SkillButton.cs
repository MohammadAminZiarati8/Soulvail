using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;

// Block namespace, deliberately — see the note in BootScope.cs. Unity 6.3's script importer
// cannot find the type in a file-scoped namespace, and Hud.prefab's reference to this component
// would silently deserialise as null with nothing reported anywhere (M0-11).
namespace Soulvail.Game.Controls
{
    /// <summary>
    /// The Charge button: 72 dp under the right thumb, with a radial fill that says when it is
    /// live. CC §5 and §6.2 — the one button a player who never opens a menu ever needs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>It has no path into gameplay at all.</b> The press is carried by an
    /// <c>OnScreenButton</c> sitting on the same object, which writes
    /// <c>&lt;Gamepad&gt;/buttonSouth</c> on a virtual gamepad; the <c>MovementSkill</c> action
    /// already binds that, <c>InputAdapter</c> already reads it and <c>RunTicker</c> already turns
    /// it into a command. This class draws the cooldown and nothing else. It is the same split
    /// <see cref="FloatingStick"/> makes — the control feeds the Input System and never reads it —
    /// and it is what lets Space in the Editor and a thumb on a phone be the same press.
    /// </para>
    /// <para>
    /// <b>It stays tappable while it is cooling</b>, which is the one place CC §6.2's generic
    /// "unavailable: 40 % opacity, no tap response" is deliberately not followed. The movement
    /// skill has a 0.15 s input buffer (CC §5) and the buffer only exists if the early press
    /// actually reaches core: a button that swallowed it would make the buffer unreachable through
    /// the very control it was written for. So the press always goes through, and core decides —
    /// <c>ChargeSkill</c> keeps a press that is merely early and drops one that has gone stale.
    /// The dimming is the whole of the feedback, and it is honest: nothing visible happens for a
    /// tap made too soon.
    /// </para>
    /// <para>
    /// <b>It samples the recharge and ready charges each frame.</b> The fill comes from
    /// <see cref="RunState.MovementSkillCooldownFraction"/>, sampled in <c>Update</c> rather than
    /// driven by an event, because a fill slides continuously for two and a half seconds — an event
    /// carrying it would be an event per frame. Everything about <em>when</em> a dash may happen
    /// stays in core; this cannot make the button lie about it, because it owns no clock to be
    /// wrong with.
    /// </para>
    /// <para>
    /// <b>A class with no movement skill has no button</b> (RS-03a rule 9). On a
    /// <see cref="MovementSkillKind.None"/> class the group goes to alpha 0 and stops blocking
    /// raycasts, so the thumb reaches whatever is under it. The keyboard's Space still sends the
    /// press, and core ignores it.
    /// </para>
    /// </remarks>
    public sealed class SkillButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Opacity while the cooldown is running. CC §6.2.</summary>
        private const float CoolingAlpha = 0.4f;

        [Tooltip("The button frame image whose sprite swaps between states.")]
        [SerializeField] private Image _buttonFrame;

        [Tooltip("The centered icon image wearing Icon_Roll.")]
        [SerializeField] private Image _icon;
        [SerializeField] private Sprite _swapIcon;

        [Tooltip("The frame sprite when movement skill is ready (RollButton_Ready).")]
        [SerializeField] private Sprite _readySprite;

        [Tooltip("The frame sprite while movement skill is cooling (RollButton_Cooling).")]
        [SerializeField] private Sprite _coolingSprite;

        [Tooltip("The frame sprite on pointer down (RollButton_Pressed).")]
        [SerializeField] private Sprite _pressedSprite;

        [Tooltip("The radial sweep drawn over the button. Its Image must be Filled / Radial360 — " +
                 "fillAmount is the only thing written to it.")]
        [SerializeField] private Image _radialFill;

        [Tooltip("The whole button's opacity: 100 % when the Charge is live, 40 % while it is " +
                 "cooling. Raycasts are deliberately left on either way — see the class remarks. " +
                 "A class with no movement skill hides the button: 0 % and raycasts off.")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("The button's diameter in dp. 72 is CC §6.2's movement-skill size; the four skill " +
                 "slots of M3-10 are 60.")]
        [Min(1f)]
        [SerializeField] private float _sizeDp = 72f;

        [Tooltip("Where the button's centre sits, in dp from the safe area's right edge and from " +
                 "its bottom. CC §6.2's natural thumb rest — tune on device.")]
        [SerializeField] private Vector2 _marginDp = new Vector2(96f, 96f);

        private IRunSession _session;
        private CharacterLookBook _looks;
        private Sprite _rollIcon;
        private Image[] _chargePips;
        private int _shownCapacity = 1;
        private int _shownReady = -1;

        /// <summary>Whether the button is currently pressed down.</summary>
        private bool _isPressed;

        /// <summary>
        /// The last fraction written, so a frame that changed nothing costs no canvas rebuild.
        /// Seeded outside <c>[0, 1]</c> so the first frame always draws.
        /// </summary>
        private float _shownFraction = -1f;

        /// <summary>The button is hidden because the run's class has no movement skill.</summary>
        private bool _hidden;

        /// <param name="session">
        /// The run, read for the recharge and ready charges. Not <c>IPlayerCommands</c>: this button sends
        /// nothing — the press goes through the Input System, as the class remarks explain.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="session"/> is null.</exception>
        [Inject]
        public void Construct(IRunSession session, CharacterLookBook looks = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _looks = looks;
        }

        /// <summary>Rule 3: displays RollButton_Pressed on pointer down.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            UpdateFrameSprite();
        }

        /// <summary>Restores Ready or Cooling sprite on pointer up.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            UpdateFrameSprite();
        }

        private void OnDisable()
        {
            _isPressed = false;
        }

        /// <exception cref="MissingReferenceException">The fill, group, or frame is not dressed.</exception>
        /// <exception cref="InvalidOperationException">Nothing injected this button.</exception>
        /// <remarks>
        /// Checked in <c>Start</c> rather than <c>Awake</c> for the reason every other injected view
        /// gives: <c>RunScope</c> builds its container from its own <c>Awake</c>, and Unity gives no
        /// order between two of those.
        /// </remarks>
        private void Start()
        {
            if (_radialFill == null || _group == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(SkillButton)} is missing its fill or its canvas group. Drag the Fill " +
                    "child onto Radial Fill and this object's CanvasGroup onto Group — without " +
                    "them the Charge is a button with no cooldown on it, which is worse than no " +
                    "button at all.");
            }

            if (_buttonFrame == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(SkillButton)} is missing its button frame image. Drag the Image onto " +
                    "Button Frame — without it the Roll button has no frame sprite to display.");
            }

            if (_session is null)
            {
                throw new InvalidOperationException(
                    $"{nameof(SkillButton)} was never injected, so its cooldown would never move. " +
                    "The component is registered by RunScope — drag this object onto its Skill " +
                    "Button field.");
            }

            Place();
            _rollIcon = _icon != null ? _icon.sprite : null;

            // Drawn once immediately, so a button that shows nothing is unambiguous evidence that
            // the run never started rather than a first frame that has not come round yet.
            Refresh();
        }

        /// <summary>
        /// Sizes and positions the button in dp: <see cref="_sizeDp"/> across, its centre
        /// <see cref="_marginDp"/> in from the safe area's bottom-right corner.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Done here rather than in the prefab for the reason <see cref="FloatingStick"/> resizes
        /// its ring at runtime: a Scale-With-Screen-Size canvas measures in reference pixels, and 72
        /// reference pixels is a different physical size on every phone. A touch target is the one
        /// kind of UI where that difference is not cosmetic — CC §6.2's number is 72 dp because
        /// that is how big a thumb is, and a thumb does not scale with the display.
        /// </para>
        /// <para>
        /// Anchored to the parent's bottom-right so it follows the safe area rather than the screen:
        /// <c>SafeAreaFitter</c> insets that rect on a notched device, and a button pinned to the
        /// screen instead would end up under the gesture bar on exactly the phones that have one.
        /// </para>
        /// </remarks>
        private void Place()
        {
            var rect = transform as RectTransform;

            if (rect == null)
            {
                return;
            }

            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;

            // The canvas scale is divided out for the reason FloatingStick divides it out: the
            // result has to be the requested physical size, not that many reference pixels.
            float pxPerDp = StickShaper.PixelsPerDp(Screen.dpi) / scale;
            float side = _sizeDp * pxPerDp;

            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(side, side);
            rect.anchoredPosition = new Vector2(-_marginDp.x * pxPerDp, _marginDp.y * pxPerDp);
        }

        /// <remarks>
        /// <c>Update</c>, not <c>LateUpdate</c>: <c>RunTicker</c> is an <c>ITickable</c> and so runs
        /// in the Update phase, and a button one frame behind the cooldown it draws is exactly as
        /// wrong at the moment that matters — the instant it becomes live — as one that is right the
        /// rest of the time is useful. The worst case is a single frame of lag against a fill that
        /// takes two and a half seconds, which no eye resolves; the check is cheap enough that
        /// paying it in the same phase is not worth arguing about.
        /// </remarks>
        private void Update()
        {
            Refresh();
        }

        internal void ApplyAtlas(ArenaHudAtlas atlas)
        {
            _readySprite = atlas.For(_readySprite);
            _pressedSprite = atlas.For(_pressedSprite);
            _coolingSprite = atlas.For(_coolingSprite);
            _swapIcon = atlas.For(_swapIcon);
            _rollIcon = atlas.For(_rollIcon);
        }

        /// <summary>One frame of the button: hidden on a class with no movement skill, drawn otherwise.</summary>
        /// <remarks>
        /// <para>
        /// Asked every frame rather than once in <c>Start</c>, because the run may not have started by
        /// then: <c>State</c> is null until it has, and a class read too early would be no class at all.
        /// </para>
        /// <para>
        /// With no run to ask, the button reads as live rather than as permanently cooling — the frame
        /// the Run scene loads, or a HUD left in a scene with no run in it. That is the honest of the
        /// two: there is no cooldown running, because there is nothing to dash with.
        /// </para>
        /// </remarks>
        private void Refresh()
        {
            RunState state = _session.State;
            MovementSkillKind kind = state?.Character.MovementSkill.Kind ?? MovementSkillKind.None;
            if (_icon != null)
            {
                Sprite icon = kind switch
                {
                    MovementSkillKind.WindGlide => _looks?.For(state.CharacterId).SpaceIcon ?? _rollIcon,
                    MovementSkillKind.Swap when state.RidePhase != Core.Ai.RidePhase.Mounted && _swapIcon != null => _swapIcon,
                    _ => _rollIcon,
                };
                if (_icon.sprite != icon)
                {
                    _icon.sprite = icon;
                }
            }

            bool hide = state is not null && kind == MovementSkillKind.None;

            if (hide)
            {
                Hide();
                return;
            }

            if (_hidden)
            {
                // Shown again: raycasts back on, and the next Draw forced to write.
                _hidden = false;
                _group.blocksRaycasts = true;
                _shownReady = -1;
            }

            Draw(state?.MovementSkillCooldownFraction ?? 0f,
                state?.MovementSkillReadyCharges ?? 1, state?.MovementSkillMaxCharges ?? 1);
        }

        /// <summary>Rule 9: invisible, and no longer in the way of a thumb.</summary>
        private void Hide()
        {
            if (_hidden)
            {
                return;
            }

            _hidden = true;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void Draw(float fraction, int ready, int capacity)
        {
            float clamped = Mathf.Clamp01(fraction);
            if (!Mathf.Approximately(clamped, _shownFraction))
            {
                _shownFraction = clamped;
                _radialFill.fillAmount = 1f - clamped;
            }

            if (ready == _shownReady && capacity == _shownCapacity)
            {
                return;
            }

            _shownReady = ready;
            _shownCapacity = capacity;
            DrawChargePips(ready, capacity);

            // Keep the raycast target live so early presses reach the core input buffer.
            _group.alpha = ready > 0 ? 1f : CoolingAlpha;
            UpdateFrameSprite();
        }

        private void DrawChargePips(int ready, int capacity)
        {
            int count = capacity > 1 ? capacity : 0;
            if (_chargePips == null && count == 0)
            {
                return;
            }

            int existing = _chargePips?.Length ?? 0;
            if (existing < count)
            {
                Array.Resize(ref _chargePips, count);
                for (int i = existing; i < count; i++)
                {
                    var pip = new GameObject($"Roll Charge {i + 1}", typeof(RectTransform));
                    pip.transform.SetParent(transform, false);
                    Image image = pip.AddComponent<Image>();
                    image.raycastTarget = false;
                    image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    _chargePips[i] = image;
                }
            }

            for (int i = 0; i < _chargePips.Length; i++)
            {
                Image pip = _chargePips[i];
                pip.gameObject.SetActive(i < count);
                if (i < count)
                {
                    // Place the diamonds along the lower rim, proportional to the button's size.
                    float x = (i - (count - 1) * 0.5f) * Mathf.Min(0.16f, 0.6f / count);
                    var anchor = new Vector2(0.5f + x, 0.09f + x * x);
                    RectTransform rect = pip.rectTransform;
                    rect.anchorMin = anchor - Vector2.one * 0.035f;
                    rect.anchorMax = anchor + Vector2.one * 0.035f;
                    rect.sizeDelta = Vector2.zero;
                    pip.color = i < ready ? Palette.Wind : Palette.Ink;
                }
            }
        }

        private void UpdateFrameSprite()
        {
            Sprite target;
            if (_isPressed && _pressedSprite != null)
            {
                target = _pressedSprite;
            }
            else if (_shownReady == 0 && _coolingSprite != null)
            {
                target = _coolingSprite;
            }
            else
            {
                target = _readySprite;
            }

            if (_buttonFrame.sprite != target)
            {
                _buttonFrame.sprite = target;
            }
        }
    }
}
