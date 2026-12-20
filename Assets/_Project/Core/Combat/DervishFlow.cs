using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>Only a released basic can spend a charge. Only its first applied hit can earn Flow.</summary>
internal sealed class DervishFlow
{
    private readonly IDomainEvents _events;
    private readonly Stat _threshold;
    private readonly Stat _shots;
    private int _lastTranceRelease;

    internal DervishFlow(WeaponSpec spec, IDomainEvents events)
    {
        _events = events;
        _threshold = new Stat(spec.FlowThreshold);
        _shots = new Stat(spec.TranceShots);
    }

    internal int Threshold => Math.Max(1, (int)_threshold.Value);
    internal int Points { get; private set; }
    internal int Remaining { get; private set; }
    internal CrescentStroke Next { get; private set; }

    internal void FirstHit(in CrescentWave wave, bool drawing)
    {
        // A slow normal wave can outlive an entire Trance, even without hitting during it.
        if (wave.Source != CrescentSource.Basic || Remaining > 0 || wave.ReleaseId <= _lastTranceRelease)
        {
            return;
        }

        Points++;
        _events.Publish(new FlowGained(wave.ReleaseId, Points));
        if (Points >= Threshold)
        {
            Points = 0;
            Remaining = Math.Max(1, (int)_shots.Value);
            Next = CrescentStroke.Twin;
            _events.Publish(new TranceStarted(Remaining, drawing ? Next : null));
        }
    }

    internal void Release(int id)
    {
        if (Remaining == 0)
        {
            Next = Next switch
            {
                CrescentStroke.Right => CrescentStroke.Left,
                CrescentStroke.Left => CrescentStroke.Twin,
                _ => CrescentStroke.Right,
            };
            return;
        }

        if (--Remaining == 0)
        {
            _lastTranceRelease = id;
            Next = CrescentStroke.Right;
        }
        else
        {
            Next = Next == CrescentStroke.Twin ? CrescentStroke.TwinB : CrescentStroke.Twin;
        }
    }

    internal void Clear()
    {
        Points = Remaining = 0;
        Next = CrescentStroke.Right;
    }
}
