using Soulvail.Core.Save;
using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>Only a released basic can spend a charge. Only its first applied hit can earn Flow.</summary>
internal sealed class DervishFlow
{
    private readonly IDomainEvents _events;
    private readonly Weapon _weapon;
    private int _lastTranceRelease;

    internal DervishFlow(WeaponSpec spec, Weapon weapon, IDomainEvents events)
    {
        _events = events;
        _weapon = weapon;
        RequiredHits = new Stat(spec.FlowThreshold);
        Shots = new Stat(spec.TranceShots);
        RequiredHits.Changed += OnThresholdChanged;
    }

    internal Stat RequiredHits { get; }
    internal Stat Shots { get; }
    internal int Threshold => Math.Max(1, (int)RequiredHits.Value);
    internal int Points { get; private set; }
    internal int Remaining { get; private set; }
    internal CrescentStroke Next { get; private set; }

    internal void FirstHit(in CrescentWave wave)
    {
        // A slow normal wave can outlive an entire Trance, even without hitting during it.
        if (wave.Source != CrescentSource.Basic || Remaining > 0 || wave.ReleaseId <= _lastTranceRelease)
        {
            return;
        }

        Points++;
        _events.Publish(new FlowGained(wave.ReleaseId, Points));
        CheckThreshold();
    }

    // Buying Inner Rhythm can fill the bar during a draw. Charge count locks at entry.
    private void OnThresholdChanged(Stat _) => CheckThreshold();

    private void CheckThreshold()
    {
        if (Points >= Threshold)
        {
            Points = 0;
            Remaining = Math.Max(1, (int)Shots.Value);
            Next = CrescentStroke.Twin;
            _events.Publish(new TranceStarted(Remaining, _weapon.IsDrawing ? Next : null));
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

    internal void Carry(HeroCarry c)
    {
        int points = c.Count("flow", Points, Threshold - 1);
        int remaining = c.Count("trance", Remaining, (int)Shots.Value);
        var stroke = (CrescentStroke)c.Count("stroke", (int)Next, (int)CrescentStroke.TwinB);
        HeroCarry.Require(remaining == 0 ? stroke != CrescentStroke.TwinB :
            points == 0 && stroke is CrescentStroke.Twin or CrescentStroke.TwinB, "Trance");
        if (c.Reading)
        {
            Points = points;
            Remaining = remaining;
            Next = stroke;
        }
    }
}
