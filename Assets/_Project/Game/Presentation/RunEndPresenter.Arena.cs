using System;
using System.Threading;
using System.Threading.Tasks;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using UnityEngine;

namespace Soulvail.Game.Presentation
{
    public sealed partial class RunEndPresenter
    {
        private PendingRun _pending;
        private IArenaBonusSource _bonusSource;
        private ArenaStamp _attempt;
        private CancellationTokenSource _request;
        private bool _savingBonus;
        private bool _retired;
        private Guid _nextAttempt;
        private LocKey? _notice;

        internal void Recover(SceneLoader loader, ILocalizer localizer, ContentCatalog catalog,
            ArenaSaveWriter arena, SavedArena slot, PendingRun pending, IArenaBonusSource source)
        {
            _loader = loader;
            _localizer = localizer;
            _catalog = catalog;
            BindResult(arena, slot, pending, source, slot.Value.Stamp);
            Wire(_return, ReturnToMenu);
            OnSettlement();
        }

        private void BindResult(ArenaSaveWriter arena, SavedArena slot,
            PendingRun pending, IArenaBonusSource source, ArenaStamp attempt)
        {
            _arena = arena;
            _slot = slot;
            _attempt = attempt;
            _pending = pending;
            _bonusSource = source;
            _arena.Changed += OnSettlement;
            _arena.ProfileChanged += RefreshResult;
        }

        private void OnSettlement()
        {
            if (_result.HasValue)
            {
                RefreshResult();
                return;
            }
            if (_arena.Busy || _arena.State != ArenaState.Paid || !_slot.Value.Stamp.SameAttempt(_attempt))
                return;
            var terminal = _slot.Value;
            _result = terminal;
            BuildResult(terminal);
            RefreshResult();
            _waitingForPose = terminal.Outcome == ArenaOutcome.Death && _fall != null && _fall.PresentingDeath;
            if (!_waitingForPose)
                Show();
        }

        private bool IsPaid => _arena.State == ArenaState.Paid && _result.HasValue && _result.Value.Matches(_slot.Value);
        private bool Saving => _arena.Busy || _arena.ProfilePending || _arena.RequiresRetry || _savingBonus;
        private bool OwnsResult => this != null && isActiveAndEnabled && IsShown && !_leaving &&
            !_pending.IsSet && _result.HasValue;
        private bool CanAct => OwnsResult && !Saving;

        private ArenaOffer Offer()
        {
            if (_retired || !IsPaid || !_arena.CanDouble(_slot.Value))
                return ArenaOffer.Unavailable;
            try
            {
                return _bonusSource.Offer(_result.Value.Stamp);
            }
            catch (Exception)
            {
                // Initialization and connectivity cannot gate exit or the base receipt.
                return ArenaOffer.Unavailable;
            }
        }

        private void RefreshResult()
        {
            if (!_result.HasValue || this == null || _arena.Receipt(_attempt) is not ArenaReceipt receipt)
                return;
            bool waiting = _request != null;
            bool enabled = !_leaving && !Saving && !_pending.IsSet;
            var offer = enabled && !waiting ? Offer() : ArenaOffer.Unavailable;
            LocKey status = _leaving || Saving ? new LocKey("ui.result.saving") :
                waiting ? new LocKey("ui.result.waiting") :
                _notice ?? new LocKey("ui.result.banked");
            DrawPayment(receipt, status, offer, enabled);
        }

        private void CancelRequest()
        {
            var pending = _request;
            _request = null;
            try
            {
                pending?.Cancel();
            }
            catch (AggregateException error)
            {
                Debug.LogWarning($"Arena bonus cancellation failed. {error.Message}");
            }
        }

        private async void RequestBonus()
        {
            if (!CanAct || _request != null)
                return;
            if (Offer() is not (ArenaOffer.Reward or ArenaOffer.Supporter))
            {
                RefreshResult();
                return;
            }
            var stamp = _result.Value.Stamp;
            using var request = new CancellationTokenSource();
            _request = request;
            _notice = null;
            RefreshResult();
            try
            {
                // A provider can ignore cancellation or never answer. Detach this scene's
                // continuation as soon as the player leaves, even in that case.
                var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using var registration = request.Token.Register(() => cancelled.TrySetResult(true));
                var reply = _bonusSource.Request(stamp, request.Token);
                if (await Task.WhenAny(reply, cancelled.Task) != reply)
                    return;
                var response = await reply;
                // ProfileStore orders an unrelated preference write ahead of this verified bonus.
                if (_request != request || !OwnsResult || !IsPaid || _arena.Busy)
                    return;
                if (!response.Result.Equals(stamp) || response.Decision != ArenaBonus.Verified)
                {
                    _notice = response.Decision is ArenaBonus.Cancelled or ArenaBonus.Skipped
                        ? new LocKey("ui.result.cancelled") : new LocKey("ui.result.failed");
                    return;
                }
                _savingBonus = true;
                RefreshResult();
                if (!await _arena.Bonus(stamp, response.Decision))
                    _notice = _arena.RequiresRetry ? null : new LocKey("ui.result.failed");
            }
            catch (OperationCanceledException)
            {
                if (_request == request)
                    _notice = new LocKey("ui.result.cancelled");
            }
            catch (Exception)
            {
                if (_request == request)
                    _notice = new LocKey("ui.result.failed");
            }
            finally
            {
                if (_request == request)
                {
                    _request = null;
                    _savingBonus = false;
                    RefreshResult();
                }
            }
        }

        private void RetryArena() => LeaveResult(true);

        private async void LeaveResult(bool retry)
        {
            if (!CanAct || !_retired && !IsPaid)
                return;
            _leaving = true;
            CancelRequest();
            RefreshResult();
            RunLaunch launch = null;
            var terminal = _result.Value;
            try
            {
                if (!_retired)
                {
                    if (!await _arena.Retire(terminal.Stamp))
                    {
                        _notice = new LocKey("ui.result.retireFailed");
                        return;
                    }
                    _retired = true;
                }
                if (this == null || !isActiveAndEnabled || _pending.IsSet)
                    return;
                if (retry)
                {
                    if (!_arena.CanRetry(terminal))
                    {
                        _notice = new LocKey("ui.result.launchFailed");
                        return;
                    }
                    if (_arena.State == ArenaState.Retired)
                    {
                        _nextAttempt = Guid.NewGuid();
                        int seed = Environment.TickCount;
                        if (!await _arena.Prepare(terminal.HeroId, seed == terminal.Seed ? ~seed : seed, _nextAttempt))
                        {
                            _notice = new LocKey("ui.result.launchFailed");
                            return;
                        }
                    }
                    // A save retry or a failed scene load can leave our new opening ready.
                    if (this == null || !isActiveAndEnabled || _arena.State != ArenaState.Active ||
                        _slot.Value.Stamp.AttemptId != _nextAttempt)
                    {
                        _notice = new LocKey("ui.result.launchFailed");
                        return;
                    }
                    launch = _pending.Resume(_slot.Value);
                }
                await _loader.LoadAsync(retry ? SceneLoader.Run : SceneLoader.Menu);
            }
            catch (Exception error)
            {
                _pending.Cancel(launch);
                _notice = retry ? new LocKey("ui.result.launchFailed") : new LocKey("ui.result.homeFailed");
                Debug.LogWarning($"Arena exit failed. {error.Message}");
            }
            finally
            {
                if (this != null && isActiveAndEnabled)
                {
                    _leaving = false;
                    RefreshResult();
                }
            }
        }
    }
}
