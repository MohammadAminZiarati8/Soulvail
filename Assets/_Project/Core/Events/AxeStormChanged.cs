namespace Soulvail.Core.Events;

/// <summary>Axe Storm's simulated deadline while active, or the time it ended.</summary>
public readonly struct AxeStormChanged
{
    public AxeStormChanged(bool active, float until)
    {
        Active = active;
        Until = until;
    }

    public bool Active { get; }
    public float Until { get; }
}
