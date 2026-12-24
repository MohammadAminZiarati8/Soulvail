using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using UnityEngine;
using VContainer;

// Block namespace, deliberately — see the note in BootScope.cs: the Menu scene references this
// component, and a file-scoped namespace loads it as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// DT-01's development start: pick a place and stage on the menu and begin there, with the XP the stages
    /// before it would have paid banked as picks, so the tree opens on the first frame.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Off in two ways.</b> Untick <see cref="_on"/> on the Menu scene's <c>TestStart</c> object
    /// and the panel never draws; a release build never draws it either
    /// (<see cref="Debug.isDebugBuild"/>). Clearing <c>MenuScope</c>'s Test Start field removes it
    /// from the scope altogether, and the menu is exactly what it was before DT-01.
    /// </para>
    /// <para>
    /// <b>IMGUI and English, because it is a tool rather than a screen</b> — <c>DebugOverlay</c>'s
    /// bargain. It lays nothing over the Clash-style layout and owns no <c>LocKey</c>.
    /// </para>
    /// <para>
    /// The run it starts is an ordinary resumed run: it saves to <c>run.json</c>, records bests and
    /// pays Shards on death, like any other.
    /// </para>
    /// </remarks>
    public sealed class TestStartPanel : MonoBehaviour
    {
        /// <summary>The reference height the panel is laid out at; it scales with the screen.</summary>
        private const float ReferenceHeight = 914f;

        [Tooltip("Untick to hide the test start. It never shows in a release build either way.")]
        [SerializeField] private bool _on = true;

        [Tooltip("The stage the stepper opens on.")]
        [SerializeField] private int _stage = 10;

        private PendingRun _pending;
        private SceneLoader _loader;
        private ContentCatalog _catalog;
        private MenuPresenter _menu;
        private TestStart _start;
        private ProfileStore _profiles;
        private int _modeIndex;
        private bool _placeOverridden;
        private bool _starting;

        /// <summary>Whether the panel draws: the switch is on and this is a development build.</summary>
        public bool IsShown => _on && Debug.isDebugBuild;

        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        [Inject]
        public void Construct(PendingRun pending, SceneLoader loader, ContentCatalog catalog, MenuPresenter menu, ProfileStore profiles)
        {
            _pending = pending ?? throw new ArgumentNullException(nameof(pending));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _menu = menu != null ? menu : throw new ArgumentNullException(nameof(menu));
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _start = new TestStart(catalog);
        }

        private void OnGUI()
        {
            if (!SyncSelection())
            {
                return;
            }

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // The menu title sits behind the place and stage labels in landscape.
            var area = new Rect(8f, 8f, 270f, 105f);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                new Color(0.08f, 0.1f, 0.13f, 0.94f), 0f, 4f);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label("Test start (dev)");
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("<", GUILayout.Width(28f)))
            {
                CyclePlace(-1);
            }

            GUILayout.Label(_catalog.Modes[_modeIndex].Id.Value);

            if (GUILayout.Button(">", GUILayout.Width(28f)))
            {
                CyclePlace(1);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("-5", GUILayout.Width(36f)))
            {
                StepStage(-5);
            }

            if (GUILayout.Button("-", GUILayout.Width(28f)))
            {
                StepStage(-1);
            }

            GUILayout.Label("Stage " + _stage, GUILayout.Width(64f));

            if (GUILayout.Button("+", GUILayout.Width(28f)))
            {
                StepStage(1);
            }

            if (GUILayout.Button("+5", GUILayout.Width(36f)))
            {
                StepStage(5);
            }

            GUILayout.EndHorizontal();

            GUI.enabled = !_starting;

            if (GUILayout.Button("Start"))
            {
                Begin();
            }

            GUI.enabled = true;
            GUILayout.EndArea();
            GUI.matrix = Matrix4x4.identity;
        }

        // Injection can precede MenuPresenter.Draw. Follow its resolved picks until a place
        // arrow is pressed. Editing the stage alone leaves the place linked to Menu.
        private bool SyncSelection()
        {
            if (!IsShown || _start is null || !_menu.CanLaunch || !_catalog.TryGetCharacter(_menu.SelectedCharacter, out _))
            {
                return false;
            }

            if (!_placeOverridden)
            {
                int index = 0;
                while (index < _catalog.Modes.Count && _catalog.Modes[index].Id != _menu.SelectedMode)
                {
                    index++;
                }

                if (index == _catalog.Modes.Count)
                {
                    return false;
                }

                _modeIndex = index;
            }

            if (!_catalog.Modes[_modeIndex].UsesStages)
            {
                return false;
            }

            StepStage(0);
            return true;
        }

        private void CyclePlace(int direction)
        {
            if (!SyncSelection())
            {
                return;
            }

            int count = _catalog.Modes.Count;
            // SyncSelection established at least one valid entry, even on a full wrap.
            do
            {
                _modeIndex = (_modeIndex + direction + count) % count;
            }
            while (!_catalog.Modes[_modeIndex].UsesStages);
            _placeOverridden = true;
            StepStage(0);
        }

        private void StepStage(int delta)
        {
            ModeSpec mode = _catalog.Modes[_modeIndex];
            _stage = Math.Clamp(_stage + delta, mode.StartingStage, Math.Min(mode.FinalStage, 999));
        }

        /// <summary>
        /// Hands the stage's snapshot to the Continue path and loads the Run scene.
        /// </summary>
        /// <remarks><c>async void</c> for <c>MenuPresenter.Play</c>'s reason: an event handler.</remarks>
        private async void Begin()
        {
            if (_starting || !SyncSelection())
            {
                return;
            }

            _starting = true;
            RunLaunch launch = null;

            try
            {
                int seed = Environment.TickCount;
                RandomState random = new SeededRandom(seed).Capture();

                ModeSpec mode = _catalog.Modes[_modeIndex];
                RunSnapshot start = _start.At(mode.Id, _menu.SelectedCharacter, seed, random, _stage);
                // Continue loses the refill sentinels. Mark the dev seed before it can create a
                // real checkpoint, including when a later session resumes before the boss.
                launch = _pending.StartTest(start);
                if (mode.Id == ArenaAccess.Jungle && _stage <= ArenaAccess.BossStage &&
                    !_profiles.Current.Arena.Unlocked &&
                    !await _profiles.Update(p => p.WithArena(p.Arena.ExcludeTestStart(seed))))
                {
                    _pending.Cancel(launch);
                    _starting = false;
                    return;
                }
                if (_pending.Request != launch || this == null)
                {
                    _pending.Cancel(launch);
                    _starting = false;
                    return;
                }

                await _loader.LoadAsync(SceneLoader.Run);
            }
            catch (Exception exception)
            {
                _pending.Cancel(launch);
                _starting = false;
                Debug.LogException(exception, this);
            }
        }
    }
}
