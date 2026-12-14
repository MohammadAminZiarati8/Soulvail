using System.Numerics;

namespace Soulvail.Core.Events;

/// <summary>Published at the start and end of a spin. The live reading also follows the player between pulses.</summary>
public readonly struct WhirlingAxesChanged
{
    public readonly bool IsActive;
    public readonly Vector3 Position;
    public readonly float ElapsedSeconds;

    public WhirlingAxesChanged(bool isActive, Vector3 position, float elapsedSeconds)
    {
        IsActive = isActive;
        Position = position;
        ElapsedSeconds = elapsedSeconds;
    }
}
