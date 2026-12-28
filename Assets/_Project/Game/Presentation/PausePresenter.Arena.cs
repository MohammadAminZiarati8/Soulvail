using System;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    public sealed partial class PausePresenter
    {
        private enum ExitDialog { None, Save, Finish, Shortcut }

        private ArenaSaveWriter _arenaWriter;
        private RunTicker _ticker;
        private FloatingStick _stick;
        internal void BindStick(FloatingStick stick) => _stick = stick;
        private Button _finish, _shortcut, _cancel, _confirm;
        private TMP_Text _finishLabel, _question, _cancelLabel, _confirmLabel;
        private ExitDialog _dialog;
        private TMP_Text _shortcutLabel;
        private long _quoted;
        private int _treeFrame = -1;

        private void BuildArenaActions()
        {
            _arenaWriter.Changed += OnArenaSaved;
            Write(_quitLabel, new LocKey("ui.arena.save"));
            _quit.transform.Find("Glyph")?.gameObject.SetActive(false);
            _finish = ArenaControls.Button(_quit, _panel.transform, "Finish", () => Ask(ExitDialog.Finish), out _finishLabel);
            Write(_finishLabel, new LocKey("ui.arena.finish"));
            _shortcut = ArenaControls.Button(_skills, _icon.transform.parent, "BossFinish", BossFinish, out _shortcutLabel);
            Write(_shortcutLabel, new LocKey("ui.arena.finish"));
            _shortcut.gameObject.SetActive(false);
            _cancel = ArenaControls.Button(_quit, _panel.transform, "CancelExit", CancelExit, out _cancelLabel);
            _confirm = ArenaControls.Button(_resume, _panel.transform, "ConfirmExit", ConfirmExit, out _confirmLabel);
            Write(_cancelLabel, new LocKey("ui.skills.cancel"));
            _question = ArenaControls.Label(_resumeLabel, _panel.transform, "ExitMessage", 21);
            _question.color = Palette.Ink;
            _question.outlineWidth = 0;
            _question.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0);
            _question.fontMaterial.DisableKeyword("UNDERLAY_ON");
            _question.textWrappingMode = TextWrappingModes.Normal;
            SetDialog(false);
        }

        private bool BossRest => _session.IsRunning && !_pause.IsPaused &&
            _session.State.ArenaPhase == ArenaRunPhase.Rest && _session.State.ArenaRestRemaining > 0 &&
            ArenaBossRules.IsBossWave(_session.State.ArenaTotals.Cleared);

        private void UpdateArena()
        {
            // The tree handles Back with its own InputAction before Update. Don't close
            // the underlying pause on that same press.
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && !_quitting && !_pause.Suspended &&
                _treeScreen?.IsOpen != true && Time.frameCount != _treeFrame)
            {
                if (_skillsScreen?.IsOpen == true)
                    CloseSkills();
                else if (_dialog != ExitDialog.None)
                    CancelExit();
                else if (IsOpen)
                    Close();
                else
                    Open();
            }
            bool offer = BossRest;
            if (_shortcut.gameObject.activeSelf != offer)
            {
                if (offer)
                {
                    float px = PixelsPerDp();
                    var rect = (RectTransform)_shortcut.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                    rect.pivot = new Vector2(.5f, 1);
                    rect.anchoredPosition = new Vector2(0, -82 * px);
                    rect.sizeDelta = new Vector2(158, 48) * px;
                    Fit(_shortcut, _shortcutLabel, px);
                }
                _shortcut.gameObject.SetActive(offer);
            }
        }

        private void BossFinish()
        {
            if (!BossRest || IsOpen)
                return;
            Open();
            Ask(ExitDialog.Shortcut);
        }

        private void Ask(ExitDialog dialog)
        {
            if (!IsOpen || _quitting || _dialog != ExitDialog.None || _pause.Holder != PauseReason.Menu ||
                _pause.Critical || _skillsScreen?.IsOpen == true || _treeScreen?.IsOpen == true || !_session.IsRunning)
                return;
            _dialog = dialog;
            _shortcut.gameObject.SetActive(false);
            bool save = dialog == ExitDialog.Save;
            var state = _session.State;
            _quoted = state.ArenaTotals.BaseDue;
            _question.text = save
                ? _localizer.Get(state.ArenaPhase == ArenaRunPhase.Rest ? new LocKey("ui.arena.saveRest") : new LocKey("ui.arena.saveCombat"))
                : _localizer.Format(new LocKey("ui.arena.confirm"), _quoted);
            Write(_titleLabel, save ? new LocKey("ui.arena.save") : new LocKey("ui.arena.finish"));
            Write(_confirmLabel, save ? new LocKey("ui.arena.save") : new LocKey("ui.arena.end"));
            SetDialog(true);
            LayOutColumn();
        }

        private void SetDialog(bool open)
        {
            _question.gameObject.SetActive(open);
            _confirm.gameObject.SetActive(open);
            _cancel.gameObject.SetActive(open);
            _resume.gameObject.SetActive(!open);
            _skills.gameObject.SetActive(!open && _skillsScreen != null);
            _viewTree.gameObject.SetActive(!open && _treeScreen != null && _treeScreen.HasTree);
            _quit.gameObject.SetActive(!open);
            _finish.gameObject.SetActive(!open);
        }

        private void CancelExit()
        {
            if (_quitting || _dialog == ExitDialog.None)
                return;
            bool resume = _dialog == ExitDialog.Shortcut;
            _dialog = ExitDialog.None;
            SetDialog(false);
            Write(_titleLabel, TitleKey);
            if (resume)
                Close();
            else
                ShowPanel();
        }

        private async void ConfirmExit()
        {
            if (_dialog == ExitDialog.None || _quitting || !_session.IsRunning || _pause.Suspended ||
                _pause.Holder != PauseReason.Menu || _pause.Critical)
                return;
            if (_dialog != ExitDialog.Save && _quoted != _session.State.ArenaTotals.BaseDue)
            {
                _quoted = _session.State.ArenaTotals.BaseDue;
                _question.text = _localizer.Format(new LocKey("ui.arena.confirm"), _quoted);
                return;
            }

            _quitting = true;
            _confirm.interactable = _cancel.interactable = false;
            if (_dialog != ExitDialog.Save)
            {
                if (_ticker.FinishArena(true))
                {
                    if (IsOpen)
                        Write(_question, new LocKey("ui.arena.saving"));
                    return;
                }
                _quitting = false;
                _confirm.interactable = _cancel.interactable = true;
                return;
            }

            Write(_question, new LocKey("ui.arena.saving"));
            try
            {
                if (await _arenaWriter.ConfirmHome(((RunSession)_session).OpeningRecorder.Accepted))
                {
                    if (this != null && isActiveAndEnabled)
                        await _loader.LoadAsync(SceneLoader.Menu);
                    return;
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Arena Home failed. {error.Message}");
            }
            if (this == null)
                return;
            _quitting = false;
            _confirm.interactable = _cancel.interactable = true;
            Write(_question, new LocKey("ui.arena.saveFailed"));
            Write(_confirmLabel, new LocKey("ui.save.retry"));
        }

        private void OnArenaSaved()
        {
            if (!_quitting || !IsOpen || _arenaWriter.Busy || _arenaWriter.State != ArenaState.Paid)
                return;
            _retired = true;
            _dialog = ExitDialog.None;
            Close();
            _icon.gameObject.SetActive(false);
        }

        private static void Fit(Button button, TMP_Text label, float px)
        {
            HudLayout.FitSlices(button.targetGraphic as Image);
            label.rectTransform.offsetMin = new Vector2(7, 2) * px;
            label.rectTransform.offsetMax = -label.rectTransform.offsetMin;
            label.enableAutoSizing = true;
            label.fontSizeMax = 20 * px;
            label.fontSizeMin = 10 * px;
        }

        private void LayoutExits(float width, float gap, float px)
        {
            var left = (RectTransform)_quit.transform;
            float half = (width - gap) / 2;
            var size = new Vector2(half, left.rect.height);
            var centre = left.anchoredPosition;
            var offset = new Vector2((half + gap) / 2, 0);
            Centre(left, size, centre - offset);
            Centre((RectTransform)_finish.transform, size, centre + offset);
            Fit(_quit, _quitLabel, px);
            Fit(_finish, _finishLabel, px);
        }

        private void LayoutDialog(Vector2 centre, float width, float height, float gap, float top,
            float bottom, float ribbon, float px)
        {
            centre.y -= (top + ribbon / 2 - bottom) / 2;
            float span = 3 * height + 2 * gap;
            LayOutFrame(centre.x, width, centre.y + span / 2 + top, centre.y - span / 2 - bottom, ribbon, px);
            Centre(_question.rectTransform, new Vector2(width, span - height - gap),
                centre + Vector2.up * ((height + gap) / 2));
            _question.fontSizeMin = 13 * px;
            _question.fontSizeMax = 21 * px;
            var size = new Vector2((width - gap) / 2, height);
            var offset = new Vector2((width + gap) / 4, 0);
            centre.y -= (span - height) / 2;
            Centre((RectTransform)_cancel.transform, size, centre - offset);
            Centre((RectTransform)_confirm.transform, size, centre + offset);
            Fit(_cancel, _cancelLabel, px);
            Fit(_confirm, _confirmLabel, px);
        }
    }
}
