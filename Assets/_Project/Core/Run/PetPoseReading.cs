using System.Numerics;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Run;

/// <summary>Transient facts for animation. No agent or target references escape the simulation.</summary>
public readonly struct PetPoseReading
{
    public readonly int TargetId;
    public readonly Vector3 TargetOffset;
    public readonly Vector3 TargetVelocity;
    public readonly float Reach;
    public readonly float CooldownLeft;
    public readonly float RescueProgress;
    public readonly BondReading Bond;

    public PetPoseReading(int targetId, Vector3 targetOffset, Vector3 targetVelocity, float reach,
        float cooldownLeft, float rescueProgress, BondReading bond = default)
    {
        TargetId = targetId;
        TargetOffset = targetOffset;
        TargetVelocity = targetVelocity;
        Reach = reach;
        CooldownLeft = cooldownLeft;
        RescueProgress = rescueProgress;
        Bond = bond;
    }
}
