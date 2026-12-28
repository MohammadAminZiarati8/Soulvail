using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// Block namespace, deliberately — see the note in BootScope.cs. Unity 6.3's script importer cannot
// find the type in a file-scoped namespace, and Pause.prefab's reference to this component would
// silently deserialise as null with nothing reported anywhere (M0-11, Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// GD §7.3's <em>"pause anywhere, instantly"</em>: a small top-right icon stops the run dead, a
    /// panel offers the two ways out of it, and <c>PauseReason.Menu</c> gets the first caller
    /// M3-08a wrote it for. GD §5.2, §11.4.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A uGUI <see cref="Button"/>, not a tap read off the adapter — the opposite of the death
    /// overlay's choice, for the same reason.</b> <c>HudPresenter</c> reads the tap that dismisses
    /// death through <c>InputAdapter</c> because <em>"tap anywhere"</em> has to include the stick and
    /// the Charge button, which a uGUI raycast would have to be layered above. A pause icon is the
    /// exact inverse: GD §5.2 puts it top-right and calls it <em>"a small target, but non-critical
    /// and out of the way"</em>, and the one thing it must never be is tappable anywhere. A
    /// <see cref="Button"/> gives that for free.
    /// <b>The standing claim this leaves intact is <c>InputAdapter</c>'s own</b> — that it is the one
    /// class in <c>Soulvail.Game</c> that reads the Input System. It is <em>not</em> a claim that
    /// <c>HudPresenter</c> is the only class reading the adapter, and M3-09c's
    /// <c>FirstActiveHint</c> is the second screen to do so. Both are screens that must be
    /// dismissible from anywhere; this one must not be.
    /// </para>
    /// <para>
    /// <b>It holds both halves of the pause, in this file.</b> <c>RunPause.Pause(PauseReason.Menu)</c>
    /// in <see cref="Open"/>, <c>Resume(PauseReason.Menu)</c> in <see cref="Close"/>. A pause raised
    /// in one class and lowered in another is how a screen ends up closed over a frozen game.
    /// <b>That this differs from M3-08b is deliberate rather than a contradiction</b>: the level-up
    /// gate lives in <c>RunTicker.LevelUpPhase</c> because <em>stopped</em> is a once-a-frame pure
    /// function of core state there — <c>HasOffer</c> — so a missing presenter costs a missing screen
    /// instead of a run that ticks on with an offer nobody can spend. A pause <em>menu</em> has no
    /// core state behind it at all: nothing in <c>RunState</c> knows the player tapped an icon, and
    /// there is nothing for a ticker to read. So the two screens' pause halves living in different
    /// files is the same rule applied twice, not two rules.
    /// </para>
    /// <para>
    /// <b>It does not gate the tick and must not try to.</b> <c>RunTicker.Tick</c> already returns
    /// while the pause is held (M3-08a rule 4), so this file raises a flag and draws a panel.
    /// Nothing here touches <c>Time.timeScale</c> or <c>Application.targetFrameRate</c> either —
    /// <c>RunPause</c> owns both globals (M3-08a rule 13), and a second writer is how one of them
    /// stops being restored.
    /// </para>
    /// <para>
    /// <b>No fade, in or out.</b> GD §7.3 says <em>instantly</em>, and <c>Time.timeScale</c> is 0 the
    /// moment the pause is held, so a scaled animation would freeze half-played and an unscaled one
    /// is a second clock — M3-08b rule 4's argument, and the same answer.
    /// </para>
    /// <para>
    /// <b>Quitting does not delete the run.</b> <c>SaveWriter</c> clears the file on
    /// <c>PlayerDied</c> and deliberately not on <c>RunEnded</c> (<c>SaveWriter.cs:128</c>), so
    /// leaving through this panel ends the session and leaves the last boundary's snapshot on disk —
    /// <c>Continue</c> resumes from it. This class adds no deletion and no new write. Said out loud
    /// because it is the first way out of a run that is not dying, and a player who quits to the
    /// menu and finds their run gone would have no way to tell that from a bug.
    /// </para>
    /// <para>
    /// <b>Its four labels are keys, and the prefab still carries the keys</b> (M3-14c). The panel
    /// drew <c>ui.pause.resume</c> and its three siblings as literal text from M3-09a until M3-14b
    /// found them: all four had rows in <c>English.asset</c> from M3-14a and nothing read one. The
    /// fix is a field, a key and a line each, and <b>the authored text stays as the key on purpose</b>
    /// — <c>SkillsPresenter.EmptyKey</c> and <c>TreeViewPresenter.NoTreeKey</c> have done exactly
    /// this since M3-09b, because a placeholder that reads as a key makes an undressed field visible
    /// in the Editor where a blank one is indistinguishable from a label nobody authored. It is also
    /// why <em>"no prefab draws a raw key"</em> is not an assertion this project can make, and why
    /// the one it can make — every authored key is *claimed by a field* — lives in
    /// <c>StaticLabelWiringTests</c> rather than here.
    /// </para>
    /// <para>
    /// <b>What this costs the stopwatch, said once.</b> A Menu pause contributes no <c>Dt</c> for the
    /// same reason a level-up does (M3-08a rule 11), so <c>RunState.Time</c> still counts play
    /// seconds only and a wall clock now diverges from it by <em>two</em> kinds of interruption
    /// rather than one. M3-15 quotes one number and says which; this task adds the second term to the
    /// gap (ledger row 8).
    /// </para>
    /// </remarks>
    public sealed partial class PausePresenter : MonoBehaviour
    {
        /// <summary>Back to the fight (M3-14c).</summary>
        /// <remarks>
        /// Authored here rather than on the prefab, <c>MenuPresenter.TitleKey</c>'s and
        /// <c>SkillsPresenter.EmptyKey</c>'s reason: these four strings belong to the screen rather
        /// than to any content, and a key in the code cannot drift from the file that draws it. The
        /// prefab keeps the key as its authored text — that is the placeholder pattern, not a bug,
        /// and it is what makes an undressed label visible in the Editor rather than blank.
        /// </remarks>
        private static readonly LocKey ResumeKey = new LocKey("ui.pause.resume");

        /// <summary>Up to CC §6.3's Skills screen.</summary>
        private static readonly LocKey SkillsKey = new LocKey("ui.pause.skills");

        /// <summary>
        /// Up to CH §5.1's tree view. <b>A different key from <c>LevelUpPresenter.ViewTreeKey</c>
        /// carrying the same word</b>, deliberately: one screen's button may grow a count or a hint
        /// the other's does not, and a merge M6-10 would have to undo costs more than a second row.
        /// </summary>
        private static readonly LocKey TreeKey = new LocKey("ui.pause.tree");

        /// <summary>
        /// <see cref="TreeKey"/> with the banked points after it, in a free run with a point to spend
        /// (UI-03d rule 4). A second row rather than a suffix glued on in code, so a translator owns
        /// the word order.
        /// </summary>
        private static readonly LocKey TreePointsKey = new LocKey("ui.pause.tree.points");

        /// <summary>Out to the Menu. It does not delete the run — see the class remarks.</summary>
        private static readonly LocKey QuitKey = new LocKey("ui.pause.quit");

        /// <summary>"Paused", on the ribbon (UI-09b rule 2).</summary>
        private static readonly LocKey TitleKey = new LocKey("ui.pause.title");

        // The panel's column, in dp (UI-08e rule 3): centred on the safe area, no wider than its width
        // less a side, every button a thumb tall. Guesses until a phone exists — ledger row 4.
        private const float ColumnSideDp = 16f;
        private const float ColumnMaxWidthDp = 320f;
        private const float ButtonHeightDp = 56f;
        private const float ButtonGapDp = 12f;
        private const float ButtonTextDp = 22f;

        // The stone popup round the column (UI-09b rules 1, 2, 4), in dp.
        private const float FrameSideDp = 24f;
        private const float FrameTopDp = 40f;
        private const float FrameBottomDp = 24f;
        private const float FrameBorderDp = 32f;
        private const float RibbonExtraDp = 48f;
        private const float RibbonHeightDp = 64f;
        private const float TitleTextDp = 28f;
        private const float GlyphDp = 28f;
        private const float GlyphInsetDp = 16f;

        /// <summary><c>Popup_Panel</c>'s border, in sprite pixels.</summary>
        private const float PanelBorderPx = 110f;

        [Tooltip("The top-right icon. A Button rather than a read of the Input System — see the " +
                 "class remarks: the one thing this target must never be is tappable anywhere.")]
        [SerializeField] private Button _icon;

        [Tooltip("The panel, switched between alpha 0 and 1. No fade — timeScale is 0 while this " +
                 "is up, so a scaled tween would freeze half-played.")]
        [SerializeField] private CanvasGroup _panel;

        [Tooltip("Back to the fight, from exactly where it stood.")]
        [SerializeField] private Button _resume;

        [Tooltip("Out to the Menu. It does not delete the run — see the class remarks.")]
        [SerializeField] private Button _quit;

        [Tooltip("Up to CC §6.3's Skills screen (M3-09b). The panel stays where it is underneath " +
                 "and goes inert — the pause is held once, by this file, and the screen above " +
                 "takes none of its own.")]
        [SerializeField] private Button _skills;

        [Tooltip("The Skills screen itself. Dressed in Run.unity rather than on this prefab, " +
                 "because the two screens are separate root prefabs — see OpenSkills. Optional: " +
                 "without it the Skills button is taken off the panel rather than left dead.")]
        [SerializeField] private SkillsPresenter _skillsScreen;

        [Tooltip("Up to CH §5.1's tree view (M3-09d). The panel behaves exactly as it does under " +
                 "the Skills screen — it stays where it is and goes inert, because the pause is " +
                 "held once, by this file.")]
        [SerializeField] private Button _viewTree;

        [Tooltip("The tree view itself. Dressed in Run.unity rather than on this prefab, for the " +
                 "reason the Skills screen is — see OpenTree. Optional twice over: without it, and " +
                 "for a class with no tree at all, the View Tree button is taken off the panel " +
                 "rather than left dead (M3-09d rule 2).")]
        [SerializeField] private TreeViewPresenter _treeScreen;

        [Tooltip("\"Resume\". Written from ui.pause.resume in Start, so the prefab's own value is a " +
                 "placeholder — see the class remarks on the four labels.")]
        [SerializeField] private TMP_Text _resumeLabel;

        [Tooltip("\"Skills\". Written from ui.pause.skills in Start.")]
        [SerializeField] private TMP_Text _skillsLabel;

        [Tooltip("\"View Tree\". Written from ui.pause.tree in Start — while the button may still " +
                 "be switched off for a class with no tree, which is why the write is not on show.")]
        [SerializeField] private TMP_Text _viewTreeLabel;

        [Tooltip("\"Quit\". Written from ui.pause.quit in Start.")]
        [SerializeField] private TMP_Text _quitLabel;

        [Tooltip("The stone popup behind the buttons: Popup_Panel, sliced, sized to the shown " +
                 "buttons by LayOutColumn (UI-09b rule 1).")]
        [SerializeField] private Image _frame;

        [Tooltip("The dark title ribbon, Popup_TitleRibbon, sliced, centred on the frame's top edge.")]
        [SerializeField] private Image _ribbon;

        [Tooltip("\"Paused\". Written from ui.pause.title in Start.")]
        [SerializeField] private TMP_Text _titleLabel;

        [Tooltip("The icon's side in dp — GD §5.2's small top-right target. Applied at runtime for " +
                 "the reason SkillButton applies its own: a Scale-With-Screen-Size canvas measures " +
                 "in reference pixels, which are a different physical size on every phone. A guess " +
                 "until a phone exists — ledger row 4.")]
        [SerializeField] private float _iconSizeDp = HudLayout.PauseSizeDp;

        [Tooltip("How far the icon's top-right corner sits in from the safe area's right edge and " +
                 "down from its top, in dp — the top band's margin and row, so its centre is the " +
                 "star's and the stage chip's (UI-01d rule 7). A guess until a phone exists — ledger " +
                 "row 4.")]
        [SerializeField] private Vector2 _iconMarginDp = new Vector2(HudLayout.MarginDp, HudLayout.RowTopDp);

        private IRunSession _session;
        private RunPause _pause;
        private SceneLoader _loader;
        private ILocalizer _localizer;

        private IDisposable _diedSubscription;

        /// <summary>
        /// The count drawn on View Tree; 0 is the plain label. Compared before every write so the
        /// per-frame <see cref="RefreshPanel"/> allocates nothing while the number stands still.
        /// </summary>
        private int _shownPoints;

        /// <summary>The View Tree label's colour as authored, restored when the count goes to 0.</summary>
        private Color _viewTreeColor;

        /// <summary>
        /// The player is dead, so this screen is over for the rest of the run.
        /// </summary>
        /// <remarks>
        /// One-way, and never cleared: a run does not come back from a death, and the object is
        /// destroyed with the scene that held it.
        /// </remarks>
        private bool _retired;

        /// <summary>
        /// A Quit has been asked for and the scene load has not answered yet.
        /// </summary>
        /// <remarks>
        /// The latch rather than the button's <c>interactable</c>, because the button is only the
        /// first of the two guards: uGUI dispatches both taps of a double tap from one
        /// <c>EventSystem</c> pass, and a handler invoked directly — which is what a test and a
        /// future screen both do — never consults <c>interactable</c> at all.
        /// </remarks>
        private bool _quitting;

        /// <summary>Canvas units to the dp when set above 0, else read from the screen (UI-08e).</summary>
        private float _pxPerDpOverride;

        /// <summary>The panel's four buttons, top to bottom: the column <see cref="LayOutColumn"/> stacks.</summary>
        private Button[] _column;

        /// <summary>Each button's <c>Glyph</c> child, in <see cref="_column"/>'s order; found once.</summary>
        private RectTransform[] _glyphs;

        /// <summary>The safe area's corners, reused by every layout.</summary>
        private RectTransform _safeArea;
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>True while this screen holds the pause — M3-09b and M3-09c's gate.</summary>
        /// <remarks>
        /// A field rather than a read of <c>RunPause.Holder</c>, so that the panel being up and the
        /// pause being held are the same fact by construction. A derived answer would go false under
        /// this screen the moment anything else released the pause, leaving a panel on screen with
        /// nothing behind it.
        /// </remarks>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Lays the panel and the icon out with <paramref name="canvasUnitsPerDp"/> instead of the
        /// screen's own: what a device would have, for a layout check — <c>TreeViewPresenter</c>'s
        /// seam (UI-07d rule 4). Zero or less goes back to the screen's.
        /// </summary>
        public void UsePixelsPerDp(float canvasUnitsPerDp)
        {
            _pxPerDpOverride = float.IsFinite(canvasUnitsPerDp) && canvasUnitsPerDp > 0f ? canvasUnitsPerDp : 0f;

            Place();
            LayOutColumn();
        }

        /// <param name="session">
        /// The run, for the one thing <see cref="Open"/> has to know: whether there is still a run to
        /// stop. Not <c>IPlayerCommands</c> — a pause screen asks the game for nothing.
        /// </param>
        /// <param name="pause">
        /// The run's pause, and this file holds both halves of it. <c>RunPause</c> owns
        /// <c>Time.timeScale</c> and <c>Application.targetFrameRate</c>; nothing here writes either.
        /// </param>
        /// <param name="hub">The run's event hub. Subscribed for this component's life.</param>
        /// <param name="loader">Where Quit goes.</param>
        /// <param name="localizer">
        /// What turns this screen's four keys into words (M3-14c). <b>This is the one screen M3-14a
        /// left without the port</b> — it drew no content and so needed none — and it is the last
        /// presenter in the Run scene to take it. Resolved from <c>BootScope</c>, through
        /// <c>RunScope</c>'s parent container: <c>RunScope</c> registers this component and nothing
        /// about that registration changes, because three sibling presenters in the same scope
        /// already resolve <see cref="ILocalizer"/> the same way.
        /// </param>
        /// <exception cref="ArgumentNullException">Any dependency is null.</exception>
        /// <remarks>
        /// Subscribed here rather than in <c>OnEnable</c> — <c>HudPresenter</c>'s reason:
        /// <c>RunScope</c> builds its container from its own <c>Awake</c> and Unity orders no two of
        /// those, so an <c>OnEnable</c> subscription reaches for a hub that may not exist yet. The
        /// two button handlers are wired here for the same reason and dropped in the same place.
        /// </remarks>
        [Inject]
        public void Construct(
            IRunSession session,
            RunPause pause,
            DomainEventHub hub,
            SceneLoader loader,
            ILocalizer localizer, RunLaunch launch = null, RunTicker ticker = null, ArenaSaveWriter writer = null)
        {
            if (launch?.Arena.HasValue == true && !launch.ArenaPractice)
            {
                _arenaWriter = writer;
                _ticker = ticker;
            }
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _pause = pause ?? throw new ArgumentNullException(nameof(pause));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));

            if (hub is null)
            {
                throw new ArgumentNullException(nameof(hub));
            }

            // Death is the one event this screen renders — see OnPlayerDied.
            _diedSubscription?.Dispose();
            _diedSubscription = hub.Subscribe<PlayerDied>(OnPlayerDied);

            _viewTreeColor = _viewTreeLabel != null ? _viewTreeLabel.color : Color.white;

            Wire(_icon, Open);
            Wire(_resume, Close);
            Wire(_quit, Quit);
            Wire(_skills, OpenSkills);
            Wire(_viewTree, OpenTree);
        }

        /// <exception cref="MissingReferenceException">The icon, the panel or a button is not dressed.</exception>
        /// <exception cref="InvalidOperationException">Nothing injected this presenter.</exception>
        /// <remarks>
        /// In <c>Start</c> rather than <c>Awake</c> for <c>HudPresenter</c>'s reason: that is the
        /// earliest moment every <c>Awake</c> in the scene is guaranteed to have run, so "not
        /// injected" is a conclusion rather than a race.
        /// </remarks>
        private void Start()
        {
            if (_icon == null ||
                _panel == null ||
                _resume == null ||
                _quit == null ||
                _skills == null ||
                _viewTree == null)
            {
                throw new MissingReferenceException(
                    $"{nameof(PausePresenter)} is missing its icon, its panel or one of its four " +
                    "buttons. A pause screen that is only partly dressed stops the run and then " +
                    "offers no way back, which is indistinguishable from a crash.");
            }

            if (_pause is null)
            {
                throw new InvalidOperationException(
                    $"{nameof(PausePresenter)} was never injected, so its icon would stop nothing. " +
                    "The component is registered by RunScope — drag this object onto its Pause " +
                    "Presenter field.");
            }

            Place();

            // The four labels, once, here (M3-14c rule 3). **In Start rather than in Update or in a
            // draw path**: these four never change while the app is running, unlike the Skills
            // screen's empty line, whose *visibility* is a function of run state and which
            // therefore belongs in a draw. In Start rather than Construct because a serialized
            // field is not guaranteed dressed before every Awake has run — this method's own
            // reason for being where it is. **Two of the four are written while their object may
            // be inactive** — the View Tree button is switched off for a class with no tree — and
            // TMP honours a write to an inactive component on activation, which is a claim
            // PausePresenterTests makes rather than assumes (Traps §1).
            Write(_resumeLabel, ResumeKey);
            Write(_skillsLabel, SkillsKey);
            Write(_viewTreeLabel, TreeKey);
            Write(_quitLabel, QuitKey);
            Write(_titleLabel, TitleKey);

            // **Taken off the panel rather than left dead** when no Skills screen was dressed into
            // the scene — M3-09a's own rule 6, from the other side: a button that does nothing is
            // worse than a button that is not there yet. That state is the undressed Run scene
            // every optional field on RunScope protects, not a shipped one.
            if (_skillsScreen == null)
            {
                _skills.gameObject.SetActive(false);
            }

            // Down whatever the prefab was left dressed as, so a panel someone was editing cannot
            // ship covering the arena — HudPresenter's argument for its death panel.
            if (_arenaWriter != null)
                BuildArenaActions();
            HidePanel();

            RefreshIcon();

            // And the View Tree button decided once before the first frame, so a panel opened on
            // frame one is already right — RefreshPanel is what keeps it right after that.
            RefreshPanel();
        }

        /// <remarks>
        /// Explicit rather than left to the hub's disposal: a screen destroyed before its scope — a
        /// scene reload, an arena opened without a run — would otherwise stay in a subscriber list
        /// and be handed an event for a component Unity has killed.
        /// <para>
        /// <b>It drops the subscription and the handlers, and lowers nothing.</b> A scope torn down
        /// with the panel up leaves the pause held, and <c>RunPause.Dispose</c> restores both globals
        /// unconditionally (M3-08a rule 13) — VContainer orders no two disposals, so this file must
        /// not be the only thing that restores a zeroed <c>timeScale</c>. It must not skip doing so
        /// on its own path either, which is why <see cref="Quit"/> closes before it loads.
        /// </para>
        /// </remarks>
        private void OnDestroy()
        {
            _diedSubscription?.Dispose();
            _diedSubscription = null;

            if (_arenaWriter != null)
                _arenaWriter.Changed -= OnArenaSaved;
            Unwire(_icon, Open);
            Unwire(_resume, Close);
            Unwire(_quit, Quit);
            Unwire(_skills, OpenSkills);
            Unwire(_viewTree, OpenTree);
        }

        /// <remarks>
        /// <para>
        /// One bool read per frame, and it is the whole of rule 4: the icon follows
        /// <c>!RunPause.IsPaused</c>, so <em>any</em> future holder retires it without this file
        /// learning that holder's events. Runs at <c>timeScale</c> 0 because <c>Update</c> does.
        /// </para>
        /// <para>
        /// <b>The panel follows both screens above it the same way, and for the same reason</b>
        /// (M3-09b, M3-09d). A poll of <c>IsOpen</c> rather than a callback alone: a screen that is
        /// destroyed, never dressed, or closed by something this file did not ask gives the panel
        /// back anyway, where a callback on its own would leave four dead buttons over a paused run
        /// with no way out of it.
        /// </para>
        /// <para>
        /// <b>The tree view hands a callback in as well, and that is an addition rather than a
        /// reversal</b> (M3-09d rule 5). It has two doors, and a poll cannot tell which one a screen
        /// was opened by — so the callback says <em>which</em> door and this poll guarantees
        /// <em>a</em> door. For this file the two converge on <see cref="RefreshPanel"/>, so what the
        /// callback buys here is only that the panel comes back on the frame Close was tapped
        /// rather than on the next one; from the level-up screen it is the whole mechanism.
        /// </para>
        /// </remarks>
        private void Update()
        {
            if (_arenaWriter != null)
                UpdateArena();
            RefreshIcon();
            RefreshPanel();

            // The scrim covers the full screen. Its sibling safe area can move when
            // the phone flips even if the canvas dimensions stay the same.
            if (IsOpen && _safeArea != null && _safeArea.hasChanged)
            {
                LayOutColumn();
            }
        }

        /// <summary>Raises the Menu pause and shows the panel. The icon's own handler.</summary>
        /// <remarks>
        /// <para>
        /// <b>Every refusal here is silent, and that is the point.</b> <c>RunPause.Pause</c> throws on
        /// a second reason (M3-08a rule 12) and that guard is deliberately loud, so a pause menu must
        /// never be the thing that trips it. In practice M3-08b's screen is a full-screen canvas
        /// above this one and takes the touches anyway — belt and braces, and the braces are the ones
        /// that hold when a later screen forgets its scrim.
        /// </para>
        /// <para>
        /// A run that has already ended is refused for the same family of reasons: the death overlay
        /// owns that screen, and freezing the app behind a pause menu over a run nothing is ticking
        /// is exactly the state <c>RunPause.Dispose</c> exists to prevent.
        /// </para>
        /// </remarks>
        public void Open()
        {
            if (IsOpen || _retired || _pause is null || _session is null)
            {
                return;
            }

            // Rule 4, re-checked here rather than trusted from the icon's own interactable: Update
            // sets that once a frame, and the frame a level-up raises the pause is one where the
            // two can disagree.
            if (_pause.IsPaused || !_session.IsRunning)
            {
                return;
            }

            _pause.Pause(PauseReason.Menu);
            if (_arenaWriter != null)
            {
                _stick?.Release();
                _ticker.OnArenaMenuOpened();
            }

            IsOpen = true;
            _quitting = false;

            ShowPanel();
            RefreshIcon();
        }

        /// <summary>
        /// Lowers it and hides the panel. Resume's handler, and M3-09b/09c's way back.
        /// </summary>
        /// <remarks>
        /// The pause goes down before the panel does. Neither line can fail today — the holder is
        /// checked first — but if one ever did, the app is left running with a panel over it, which a
        /// player can still tap out of, rather than frozen behind a screen that is already gone.
        /// </remarks>
        public void Close()
        {
            if (!IsOpen || _dialog != ExitDialog.None)
                return;
            IsOpen = false;

            // **Above the pause, and it is the only ordering these lines have.** Neither screen
            // above this one holds a pause of its own (M3-09b rule 10, M3-09d rule 5), so closing
            // one is a canvas going down rather than a gate being released — but it is a canvas over
            // a run that is about to be running again, and a Skills list or a tree left up over a
            // live fight is the one way this sequence could strand the player.
            CloseSkills();
            CloseTree();

            // Checked rather than assumed: RunPause.Dispose releases unconditionally on the way out
            // of a run, so a scope torn down under this panel leaves nothing here to give back —
            // and Resume throws when it is handed a reason that is not the holder.
            if (_pause != null && _pause.Holder == PauseReason.Menu)
            {
                _ticker?.OnArenaMenuClosed();
                _pause.Resume(PauseReason.Menu);
            }

            HidePanel();
            RefreshIcon();
        }

        /// <summary>
        /// Raises CC §6.3's Skills screen over this panel. The Skills button's handler (M3-09b).
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>It takes no pause and must not</b> (M3-09b rule 10). <c>RunPause</c> is already held
        /// by this file and throws on a second reason (M3-08a rule 12), so a screen raised over a
        /// screen raised over a paused game is one gate rather than three. That is why
        /// <see cref="Close"/> and <see cref="IsOpen"/> were made public a task early.
        /// </para>
        /// <para>
        /// <b>How this file reaches that screen: a serialized field dressed in <c>Run.unity</c>.</b>
        /// The two are separate root prefabs, so a cross-prefab reference has to be dressed in the
        /// scene either way; what it buys over the alternatives is that the handler and the thing it
        /// opens stay in one file. An optional <c>[Inject]</c> was rejected because VContainer
        /// resolves every parameter or fails — a scene dressed without a Skills screen would stop
        /// composing at all, which is the undressed-Run-scene workflow every optional field on
        /// <c>RunScope</c> exists to protect. <c>SkillsPresenter</c> reaching in to wire itself to
        /// this button was rejected for the opposite reason: the button is on this panel and the
        /// panel's interactability is this file's, so the dependency would have pointed back the
        /// way it came and both files would know about each other.
        /// </para>
        /// </remarks>
        public void OpenSkills()
        {
            if (!IsOpen || _quitting || _dialog != ExitDialog.None || _skillsScreen == null || _skillsScreen.IsOpen ||
                (_treeScreen != null && _treeScreen.IsOpen))
            {
                return;
            }

            _skillsScreen.Open(RefreshPanel);

            // Now rather than on the next Update, so the panel underneath cannot take a second tap
            // in the same EventSystem pass that opened the screen — the double-tap Quit already
            // guards against, one button along.
            RefreshPanel();
        }

        /// <summary>Puts the Skills screen away, if there is one and it is up.</summary>
        private void CloseSkills()
        {
            if (_skillsScreen != null && _skillsScreen.IsOpen)
            {
                _skillsScreen.Close();
            }
        }

        /// <summary>
        /// Raises CH §5.1's tree view over this panel. The View Tree button's handler (M3-09d).
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>It takes no pause and must not</b>, for <see cref="OpenSkills"/>'s reason: the pause is
        /// already held by this file and <c>RunPause</c> throws on a second reason (M3-08a rule 12).
        /// <b>The screen is reached the same way the Skills screen is</b> — a serialized field
        /// dressed in <c>Run.unity</c>, because the two are separate root prefabs — and every
        /// alternative was rejected there for reasons that have not changed.
        /// </para>
        /// <para>
        /// <b>What is new is the callback</b> (M3-09d rule 5). This screen has a second door on the
        /// level-up screen, and a poll cannot tell the two apart, so the tree takes each door's own
        /// return and runs it from <c>Close</c>. Here that return is <see cref="RefreshPanel"/>,
        /// which is the same method <see cref="Update"/> already calls once a frame — so the poll
        /// stays the net M3-09b wrote it as, and the callback only moves the restore a frame earlier.
        /// </para>
        /// </remarks>
        public void OpenTree()
        {
            if (!IsOpen || _quitting || _dialog != ExitDialog.None || _treeScreen == null || _treeScreen.IsOpen ||
                (_skillsScreen != null && _skillsScreen.IsOpen))
            {
                return;
            }

            // A free run's tree screen holds its own pause (UI-03d rule 2): the panel gives up Menu
            // and the screen takes Tree in the same call, so RunPause never holds two and no frame
            // ticks between them. A drawing run keeps today's read-only view over the Menu pause.
            if (_session?.State is { IsFreePick: true } && _pause is not null)
            {
                if (_pause.Holder == PauseReason.Menu)
                {
                    _pause.Resume(PauseReason.Menu);
                }

                _treeScreen.OpenHoldingPause(OnFreeTreeClosed);

                // Refused (something else holds the pause): the panel takes Menu back untouched.
                if (!_treeScreen.IsOpen && _pause.Holder == null)
                {
                    _pause.Pause(PauseReason.Menu);
                }
            }
            else
            {
                _treeScreen.Open(OnTreeClosed);
            }

            // Now rather than on the next Update, so the panel underneath cannot take a second tap
            // in the same EventSystem pass that opened the screen — OpenSkills' reason.
            RefreshPanel();
        }

        /// <summary>The tree gave the panel back. Rule 5's callback, and this door's whole half of it.</summary>
        private void OnTreeClosed()
        {
            _treeFrame = Time.frameCount;
            RefreshPanel();
        }

        /// <summary>
        /// A free run's tree screen went down and released <c>Tree</c>: take <c>Menu</c> back and
        /// give the panel its buttons (UI-03d rule 3).
        /// </summary>
        /// <remarks>
        /// Skipped when <see cref="Close"/> is what closed the tree — <c>IsOpen</c> is already false
        /// there, and the run is about to play on rather than return to a menu.
        /// </remarks>
        private void OnFreeTreeClosed()
        {
            _treeFrame = Time.frameCount;
            if (IsOpen && !_retired && _pause is not null && _pause.Holder == null)
            {
                _pause.Pause(PauseReason.Menu);
            }

            RefreshPanel();
        }

        /// <summary>Puts the tree view away, if there is one and it is up.</summary>
        private void CloseTree()
        {
            if (_treeScreen != null && _treeScreen.IsOpen)
            {
                _treeScreen.Close();
            }
        }

        /// <summary>
        /// Ends the session and goes back to the Menu, leaving the run on disk.
        /// </summary>
        /// <remarks>
        /// <b>It closes before it loads, and <c>RunPause.Dispose</c> is the backstop rather than the
        /// mechanism</b> (M3-08b rule 12's reasoning): VContainer orders no two disposals, so this
        /// file must not be the only thing that restores a zeroed <c>timeScale</c>, and it must not
        /// skip doing so either. The latch and every button go dead first, so a second tap arriving
        /// while the scene is still coming in cannot start a second load — <c>MenuPresenter</c>'s
        /// guard, with its sibling taken away for the same reason.
        /// </remarks>
        private void Quit()
        {
            if (_quitting || _pause.Critical)
            {
                return;
            }

            if (_arenaWriter != null)
            {
                Ask(ExitDialog.Save);
                return;
            }
            _quitting = true;

            SetPanelInteractable(false);

            // Before the load is asked for, and this is the ordering rule 7 is about: the Menu must
            // not be handed a frozen clock, and a scene load is not a place to find that out.
            Close();

            LeaveForMenu();
        }

        /// <summary>
        /// Leaves the run for the Menu, which disposes <c>RunScope</c> and ends everything with it.
        /// </summary>
        /// <remarks>
        /// <c>async void</c>, which is otherwise a smell and is exactly right for what is effectively
        /// an event handler — <c>MenuPresenter.Descend</c>'s shape, and every path out of the await
        /// is handled here. <b>Nothing on this path writes or deletes a save</b> (rule 8): the last
        /// boundary already wrote the file, and quitting is not dying.
        /// </remarks>
        private async void LeaveForMenu()
        {
            try
            {
                await _loader.LoadAsync(SceneLoader.Menu);
            }
            catch (Exception exception)
            {
                // The load failed, so this object is still alive and the run is still there. Give
                // the panel back rather than stranding the player on a dead screen — and re-open,
                // because Close already lowered the pause and the fight would otherwise be running
                // underneath a panel the player is still looking at.
                _quitting = false;

                SetPanelInteractable(true);
                Open();

                Debug.LogException(exception, this);
            }
        }

        /// <summary>
        /// The player died underneath the screen: close it and take the icon away for good.
        /// </summary>
        /// <remarks>
        /// Death is the one thing that can happen under a screen that stops the world, because the
        /// tick that killed the player completes before the pause takes effect (M3-08a rule 11) — and
        /// a pause icon over a death overlay is two screens arguing about whose tap it was.
        /// <c>PlayerDied</c> rather than <c>RunEnded</c>, for <c>HudPresenter</c>'s reason: the second
        /// of those also fires when a scope is torn down, which is every ordinary exit from the Run
        /// scene, including the one this class just asked for.
        /// </remarks>
        private void OnPlayerDied(PlayerDied evt)
        {
            _dialog = ExitDialog.None;
            Close();

            _retired = true;

            if (_icon != null)
            {
                _icon.gameObject.SetActive(false);
            }
        }

        /// <remarks>
        /// Alpha 1 on the same call, with no tween and no coroutine — rule 5. The raycast block goes
        /// on with it: the panel is full-screen, so the stick and the Charge button are covered
        /// rather than disabled, which is what M3-08b's screen does for the same reason.
        /// </remarks>
        private void ShowPanel()
        {
            if (_panel == null)
            {
                return;
            }

            _panel.alpha = 1f;
            _panel.blocksRaycasts = true;
            _panel.interactable = true;

            // Through the refresh rather than straight to true, so a panel reopened underneath a
            // Skills screen that is somehow still up comes back inert rather than live.
            RefreshPanel();

            // On every open rather than once, because the safe area is read here and the panel is
            // invisible until now: a column laid out at Start would be a column for the screen the
            // app launched on.
            LayOutColumn();
        }

        private void HidePanel()
        {
            if (_panel == null)
            {
                return;
            }

            _panel.alpha = 0f;
            _panel.blocksRaycasts = false;
            _panel.interactable = false;
        }

        /// <summary>Rule 4: the icon is live exactly when nothing is holding the pause.</summary>
        private void RefreshIcon()
        {
            if (_icon == null || _pause is null || _retired)
            {
                return;
            }

            _icon.interactable = !_pause.IsPaused;
        }

        /// <summary>
        /// Rule 4's sibling for the panel: its buttons are live exactly while this screen is the
        /// top one (M3-09b).
        /// </summary>
        /// <remarks>
        /// <para>
        /// The four conditions are four different failures. <c>IsOpen</c> false is a panel nobody
        /// can see; <c>_quitting</c> is the latch <see cref="Quit"/> sets, which a frame of this
        /// must not undo; and either screen above being up is M3-09b's
        /// <c>Open_FromThePausePanel</c>, where the panel underneath has to stop taking taps
        /// without a scrim of its own.
        /// </para>
        /// <para>
        /// <b>It also decides whether View Tree is offered at all</b> (M3-09d rule 2), which is a
        /// different question from whether it is live: a class with no tree gets no button, because
        /// a button onto a blank screen is worse than no button — and that is every run in the build
        /// until M3-12 authors one. Asked once a frame rather than at <c>Start</c>, because the run
        /// has not necessarily begun by then: <c>RunTicker</c> is an <c>IStartable</c> and Unity
        /// orders no two <c>Start</c>s either. <c>TreeViewPresenter.HasTree</c> is a field read after
        /// its first successful resolve, so the cost of asking is a Unity null check.
        /// </para>
        /// </remarks>
        private void RefreshPanel()
        {
            bool skillsUp = _skillsScreen != null && _skillsScreen.IsOpen;
            bool treeUp = _treeScreen != null && _treeScreen.IsOpen;

            if (_dialog != ExitDialog.None)
                return;
            if (_viewTree != null)
            {
                bool offered = _treeScreen != null && _treeScreen.HasTree;

                if (_viewTree.gameObject.activeSelf != offered)
                {
                    _viewTree.gameObject.SetActive(offered);

                    // The column stacks the buttons it shows, so one coming or going re-stacks it.
                    LayOutColumn();
                }
            }

            SetPanelInteractable(IsOpen && !_quitting && !skillsUp && !treeUp &&
                (_arenaWriter == null || !_pause.Critical && !_pause.Suspended));

            RefreshViewTreeLabel();
        }

        /// <summary>
        /// View Tree carries the banked points in <c>Palette.Available</c> in a free run, and the
        /// plain word at 0 or in a drawing run (UI-03d rule 4).
        /// </summary>
        private void RefreshViewTreeLabel()
        {
            if (_viewTreeLabel == null)
            {
                return;
            }

            RunState state = _session?.State;
            int points = state is { IsFreePick: true } ? state.SkillPoints : 0;

            if (points == _shownPoints)
            {
                return;
            }

            _shownPoints = points;

            if (points > 0)
            {
                _viewTreeLabel.text = _localizer is null
                    ? TreePointsKey.ToString()
                    : _localizer.Format(TreePointsKey, points);
                _viewTreeLabel.color = Palette.Available;
            }
            else
            {
                Write(_viewTreeLabel, TreeKey);
                _viewTreeLabel.color = _viewTreeColor;
            }
        }

        private void SetPanelInteractable(bool value)
        {
            if (_panel != null && _panel.interactable != value)
            {
                _panel.interactable = value;
            }

            if (_finish != null)
                _finish.interactable = value;
            if (_resume != null)
            {
                _resume.interactable = value;
            }

            if (_quit != null)
            {
                _quit.interactable = value;
            }

            if (_skills != null)
            {
                _skills.interactable = value;
            }

            if (_viewTree != null)
            {
                _viewTree.interactable = value;
            }
        }

        /// <summary>
        /// Puts the icon <see cref="_iconSizeDp"/> across in the parent's top-right corner, in dp
        /// (rule 11).
        /// </summary>
        /// <remarks>
        /// <para>
        /// Here rather than in the prefab for <c>SkillButton</c>'s reason: a Scale-With-Screen-Size
        /// canvas measures in reference pixels, so a 44 dp icon authored as 44 of those is a
        /// different physical size on every phone — and GD §5.2 is making a claim about a thumb,
        /// which is a physical object.
        /// </para>
        /// <para>
        /// Anchored to the parent's top-right so <c>SafeAreaFitter</c> insets it: in landscape the
        /// cutout eats exactly one of the two top corners.
        /// </para>
        /// <para>
        /// <b>A non-finite dp field leaves the prefab's authored layout alone</b> rather than writing
        /// it through. These are Inspector doors — the owner is meant to tune them on a device — and
        /// a NaN reaching <c>sizeDelta</c> is a <c>RectTransform</c> that never renders again, which
        /// here is a pause icon that cannot be found on a run that cannot be paused.
        /// </para>
        /// </remarks>
        private void Place()
        {
            if (_icon == null)
            {
                return;
            }

            if (!IsUsableSize(_iconSizeDp) ||
                !IsUsableMargin(_iconMarginDp.x) ||
                !IsUsableMargin(_iconMarginDp.y))
            {
                return;
            }

            if (_icon.transform is not RectTransform rect)
            {
                return;
            }

            float pxPerDp = PixelsPerDp();

            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(_iconSizeDp, _iconSizeDp) * pxPerDp;
            rect.anchoredPosition = new Vector2(-_iconMarginDp.x * pxPerDp, -_iconMarginDp.y * pxPerDp);
        }

        /// <summary>
        /// Stacks the panel's shown buttons as one column centred on the safe area, no wider than the
        /// safe width less <see cref="ColumnSideDp"/> a side, each <see cref="ButtonHeightDp"/> tall
        /// (UI-08e rule 3).
        /// </summary>
        /// <remarks>
        /// <para>
        /// The panel is full-screen so its scrim covers the notch strip, and the safe area is its
        /// sibling, so the safe rect is carried into the panel's space through world corners rather
        /// than assumed to be the panel's own. The prefab authored the column in reference units of
        /// a 1920 × 1080 canvas; in dp it is the same size on every phone.
        /// </para>
        /// <para>
        /// Only the shown buttons are stacked, so a class with no tree has no gap where View Tree
        /// was. Allocates nothing after the first call.
        /// </para>
        /// </remarks>
        private void LayOutColumn()
        {
            if (_panel == null || _panel.transform is not RectTransform panel)
            {
                return;
            }

            _column ??= new[] { _resume, _skills, _viewTree, _quit };

            float px = PixelsPerDp();
            Rect safe = SafeRectIn(panel);

            if (!float.IsFinite(px) || px <= 0f || !float.IsFinite(safe.width) || safe.width <= 0f)
            {
                return;
            }

            // The frame's sides come out of the same safe width, so the stone stays inside it on a
            // 360 dp phone too (UI-09b rule 7); from 400 dp up the column is UI-08e's 320 dp.
            float width = Mathf.Min(safe.width - (2f * (ColumnSideDp + FrameSideDp) * px), ColumnMaxWidthDp * px);

            // At 240 dp, reserve 192 dp for four targets, 6 dp for their gaps and
            // 42 dp for the ribbon and stone edges. Expand to the full design at 356 dp.
            float room = Mathf.InverseLerp(240f, 356f, safe.height / px);
            float height = Mathf.Lerp(48f, ButtonHeightDp, room) * px;
            float gap = Mathf.Lerp(2f, ButtonGapDp, room) * px;
            float frameTop = Mathf.Lerp(18f, FrameTopDp, room) * px;
            float frameBottom = Mathf.Lerp(8f, FrameBottomDp, room) * px;
            float ribbon = Mathf.Lerp(32f, RibbonHeightDp, room) * px;
            if (_dialog != ExitDialog.None)
            {
                LayoutDialog(safe.center - panel.rect.center, width, height, gap, frameTop, frameBottom, ribbon, px);
                return;
            }

            int shown = 0;

            for (int i = 0; i < _column.Length; i++)
            {
                if (_column[i] != null && _column[i].gameObject.activeSelf)
                {
                    shown++;
                }
            }

            // From the panel's centre, which is where a centre-anchored button's position counts from.
            Vector2 centre = safe.center - panel.rect.center;
            centre.y -= (frameTop + ribbon / 2f - frameBottom) / 2f;
            float span = (shown * height) + (Mathf.Max(shown - 1, 0) * gap);
            float y = centre.y + (span / 2f) - (height / 2f);

            _glyphs ??= FindGlyphs(_column);

            for (int i = 0; i < _column.Length; i++)
            {
                Button button = _column[i];

                if (button == null || !button.gameObject.activeSelf || button.transform is not RectTransform rect)
                {
                    continue;
                }

                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(width, height);
                rect.anchoredPosition = new Vector2(centre.x, y);
                HudLayout.FitSlices(button.targetGraphic as Image);

                PlaceGlyph(_glyphs[i], px);

                y -= height + gap;
            }

            SizeLabel(_resumeLabel, px);
            SizeLabel(_skillsLabel, px);
            SizeLabel(_viewTreeLabel, px);
            SizeLabel(_quitLabel, px);
            if (_finish != null)
                LayoutExits(width, gap, px);

            float top = centre.y + (span / 2f);
            float bottom = centre.y - (span / 2f);

            LayOutFrame(centre.x, width, top + frameTop, bottom - frameBottom, ribbon, px);
        }

        /// <summary>
        /// The stone around the shown buttons, with the ribbon centred on its top edge.
        /// </summary>
        private void LayOutFrame(float x, float width, float frameTop, float frameBottom, float ribbon, float px)
        {
            if (_frame != null)
            {
                RectTransform rect = _frame.rectTransform;

                Centre(rect, new Vector2(width + (2f * FrameSideDp * px), frameTop - frameBottom), new Vector2(x, (frameTop + frameBottom) / 2f));
                _frame.type = Image.Type.Sliced;
                _frame.pixelsPerUnitMultiplier = PanelBorderPx / (FrameBorderDp * px);
            }

            if (_ribbon != null)
            {
                RectTransform rect = _ribbon.rectTransform;

                Centre(rect, new Vector2(width + (RibbonExtraDp * px), ribbon), new Vector2(x, frameTop));
                _ribbon.type = Image.Type.Sliced;
                HudLayout.FitSlices(_ribbon);
            }

            if (_titleLabel != null)
            {
                _titleLabel.enableAutoSizing = false;
                _titleLabel.fontSize = Mathf.Min(TitleTextDp * px, ribbon * 0.6f);
                _titleLabel.color = Palette.HudText;
                _titleLabel.alignment = TextAlignmentOptions.Center;
                _titleLabel.textWrappingMode = TextWrappingModes.NoWrap;
                _titleLabel.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        /// <summary>
        /// A glyph <see cref="GlyphDp"/> square, <see cref="GlyphInsetDp"/> in from its button's left
        /// edge and centred on its height (UI-09b rule 4).
        /// </summary>
        private static void PlaceGlyph(RectTransform glyph, float px)
        {
            if (glyph == null)
            {
                return;
            }

            glyph.anchorMin = new Vector2(0f, 0.5f);
            glyph.anchorMax = new Vector2(0f, 0.5f);
            glyph.pivot = new Vector2(0f, 0.5f);
            glyph.sizeDelta = new Vector2(GlyphDp, GlyphDp) * px;
            glyph.anchoredPosition = new Vector2(GlyphInsetDp * px, 0f);
        }

        private static RectTransform[] FindGlyphs(Button[] column)
        {
            var glyphs = new RectTransform[column.Length];

            for (int i = 0; i < column.Length; i++)
            {
                glyphs[i] = column[i] != null ? column[i].transform.Find("Glyph") as RectTransform : null;
            }

            return glyphs;
        }

        private static void Centre(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        /// <summary>The safe area's rect in <paramref name="space"/>'s local units, or its own rect without one.</summary>
        private Rect SafeRectIn(RectTransform space)
        {
            if (_safeArea == null)
            {
                _safeArea = GetComponentInChildren<SafeAreaFitter>(true)?.transform as RectTransform;
            }

            if (_safeArea == null)
            {
                return space.rect;
            }

            _safeArea.hasChanged = false;
            _safeArea.GetWorldCorners(_corners);

            Vector3 min = space.InverseTransformPoint(_corners[0]);
            Vector3 max = space.InverseTransformPoint(_corners[2]);

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void SizeLabel(TMP_Text label, float px)
        {
            if (label == null)
            {
                return;
            }

            // The label centres in the button right of its glyph (UI-09b rule 4).
            RectTransform rect = label.rectTransform;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2((GlyphInsetDp + GlyphDp) * px, 0f);
            rect.offsetMax = Vector2.zero;

            label.enableAutoSizing = false;
            label.fontSize = ButtonTextDp * px;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>
        /// Draws <paramref name="key"/> onto <paramref name="label"/>, if both are there (M3-14c).
        /// </summary>
        /// <remarks>
        /// <b>A missing label is silent and a missing localizer falls back to the key</b>, which is
        /// deliberately softer than <see cref="Start"/>'s two throws one screen up:
        /// <c>MenuPresenter.Write</c>'s exact argument, and a button with no <c>Button</c> is a
        /// pause the player cannot leave where a button with no <em>label</em> is a pause they can.
        /// <c>ToString()</c> rather than <c>Key</c> for <c>TableLocalizer.Get</c>'s reason — a
        /// <c>default(LocKey)</c>'s <c>Key</c> is null.
        /// <para>
        /// <b>Copied into this file rather than shared</b>, which is the fourth copy and is still
        /// the right answer: a static <c>LabelWriter</c> would be the first shared UI surface in the
        /// project and would have to argue with AR §7's sanctioned-static row, over four lines.
        /// </para>
        /// </remarks>
        private void Write(TMP_Text label, LocKey key)
        {
            if (label == null)
            {
                return;
            }

            label.text = _localizer is null ? key.ToString() : _localizer.Get(key);
        }

        private static bool IsUsableSize(float dp) => float.IsFinite(dp) && dp > 0f;

        private static bool IsUsableMargin(float dp) => float.IsFinite(dp) && dp >= 0f;

        /// <summary>
        /// How many canvas units one dp is worth — <c>HudPresenter.PixelsPerDp</c>, for its reason.
        /// </summary>
        private float PixelsPerDp()
        {
            if (_pxPerDpOverride > 0f)
            {
                return _pxPerDpOverride;
            }

            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;

            return StickShaper.PixelsPerDp(Screen.dpi) / scale;
        }

        /// <remarks>
        /// Removed before it is added, and with a named method rather than a lambda, so that a
        /// component injected twice — which VContainer does not do and a test does — reports one tap
        /// once rather than once per injection. <c>OfferCard</c>'s trick, for its reason.
        /// </remarks>
        private static void Wire(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveListener(handler);
            button.onClick.AddListener(handler);
        }

        private static void Unwire(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(handler);
            }
        }
    }
}
