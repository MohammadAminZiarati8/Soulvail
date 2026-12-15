using System;
using System.Collections.Generic;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Composition;

namespace Soulvail.Game.Adapters;

/// <summary>uGUI records gestures here; only RunTicker.CommandPhase sends commands.</summary>
public sealed class SkillArcInput
{
    public const float LongPressSeconds = 0.45f;
    private readonly IPlayerCommands _commands;
    private readonly IRunSession _session;
    private readonly IVibrator _vibrator;
    private readonly HapticsSettings _haptics;
    private readonly RunPause _pause;
    private readonly Queue<(ContentId Id, bool Toggle)> _pending = new(2 * SkillRunner.MaxManualSlots);
    private RunState _pendingRun;

    internal bool CanInteract => _pause?.IsPaused != true && (_session is null || _session.IsRunning);
    internal RunState CurrentRun => _session?.State;

    public SkillArcInput(IPlayerCommands commands, IRunSession session = null,
        IVibrator vibrator = null, HapticsSettings haptics = null, RunPause pause = null)
    {
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _session = session;
        _vibrator = vibrator;
        _haptics = haptics;
        _pause = pause;
    }

    public void Tap(ContentId id) => Record(id, false);
    public void Toggle(ContentId id) => Record(id, true);

    internal void Clear()
    {
        _pending.Clear();
        _pendingRun = null;
    }

    private void Record(ContentId id, bool toggle)
    {
        if (_pendingRun != CurrentRun || !CanInteract)
        {
            Clear();
        }

        if (CanInteract && id != default)
        {
            _pendingRun = CurrentRun;
            _pending.Enqueue((id, toggle));
        }
    }

    public void Poll()
    {
        while (_pending.Count != 0)
        {
            if (!CanInteract || _pendingRun != CurrentRun)
            {
                Clear();
                return;
            }

            var (id, toggle) = _pending.Dequeue();
            if (toggle)
            {
                ToggleMode(id);
            }
            else
            {
                _commands.CastSkillNow(id);
            }
        }
    }

    private void ToggleMode(ContentId id)
    {
        var state = CurrentRun;
        if (state is null)
        {
            return;
        }

        for (int i = 0; i < state.TakenNodeIds.Count; i++)
        {
            if (state.TakenNodeIds[i] != id)
            {
                continue;
            }

            bool auto = !state.IsAutoCast(id);
            // Refuse silently at the six-circle capacity.
            if (!auto && state.ManualSlotCount >= SkillRunner.MaxManualSlots)
            {
                return;
            }

            _commands.SetAutoCast(id, auto);
            if (_haptics?.Enabled == true)
            {
                _vibrator?.Pulse(20, 0.25f);
            }

            return;
        }
    }
}
