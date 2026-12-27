using System.Numerics;

namespace Soulvail.Core.Events;

public enum StrikePhase { Hidden, Warning, Fade }

/// <summary>One fixed ground footprint, from lock through retirement. Progress is simulated.</summary>
public readonly struct ArenaStrikeCue
{
    public readonly StrikePhase Phase;
    public readonly Vector3 Centre;
    public readonly bool Across;
    public readonly float Width, Length, Progress;

    public ArenaStrikeCue(StrikePhase phase, Vector3 centre, bool across, float width, float length, float progress)
        => (Phase, Centre, Across, Width, Length, Progress) = (phase, centre, across, width, length, progress);
}
