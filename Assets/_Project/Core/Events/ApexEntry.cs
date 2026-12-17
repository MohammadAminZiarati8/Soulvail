using System.Numerics;

namespace Soulvail.Core.Events;

/// <summary>One committed Fenrir leap. PetLanded confirms arrival unless the flight is interrupted.</summary>
public readonly struct ApexEntry
{
    public readonly int PetId;
    public readonly int EnemyId;
    public readonly Vector3 From;
    public readonly Vector3 Destination;
    public readonly float LandAt;

    public ApexEntry(int petId, int enemyId, Vector3 from, Vector3 destination, float landAt)
    {
        PetId = petId;
        EnemyId = enemyId;
        From = from;
        Destination = destination;
        LandAt = landAt;
    }
}
