namespace Soulvail.Core.Events;

public readonly struct ChallengeChanged
{
    public readonly int PetId;
    public readonly bool Active;
    public readonly float Until;
    public readonly int TargetCount;

    internal ChallengeChanged(int petId, bool active, float until, int targetCount)
    {
        PetId = petId;
        Active = active;
        Until = until;
        TargetCount = targetCount;
    }
}
