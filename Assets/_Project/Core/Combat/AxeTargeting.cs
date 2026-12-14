using System;
using System.Numerics;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Combat;

/// <summary>Horizontal reach for one reading of the live axe range, independent of target ranking.</summary>
public readonly struct AxeTargeting
{
    public float Reach { get; }

    public AxeTargeting(float weaponRange)
    {
        Reach = weaponRange > 0f && !float.IsInfinity(weaponRange) ? weaponRange : 0f;
    }

    public bool Contains(float distance) => Reach > 0f && distance >= 0f && distance <= Reach;

    // IsVulnerable is the aim flag. A shining Glassback keeps it while Health blocks the hit
    // and EnemySystem handles the reflection (GD §8.9).
    public bool CanLaunchAt(Vector3 origin, EnemyAgent enemy) =>
        enemy.IsAlive && enemy.IsVulnerable && IsVisible(enemy) && Contains(DistanceXZ(origin, enemy.Position));

    internal static bool IsVisible(EnemyAgent enemy) => !enemy.IsHidden && !enemy.Blackboard.IsBehindCover;

    internal static float DistanceXZ(Vector3 origin, Vector3 target)
    {
        float dx = target.X - origin.X;
        float dz = target.Z - origin.Z;
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }
}
