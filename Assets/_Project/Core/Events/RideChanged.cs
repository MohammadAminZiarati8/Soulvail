using Soulvail.Core.Ai;

namespace Soulvail.Core.Events;

public readonly struct RideChanged
{
    public readonly int PetId;
    public readonly RidePhase Phase;

    public RideChanged(int petId, RidePhase phase)
    {
        PetId = petId;
        Phase = phase;
    }
}
