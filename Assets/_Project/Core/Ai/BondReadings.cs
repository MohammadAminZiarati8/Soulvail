using System.Numerics;

namespace Soulvail.Core.Ai;

/// <summary>One pre-skill snapshot. Only Apex combines alternatives, so clauses stay conjunctive.</summary>
internal readonly struct BondReadings
{
    private const float OwnerRadius = 3f;
    private const float LeadRadius = 8f;
    private const int ApexCount = 3;

    public readonly bool MarkedBiteReady;
    public readonly int EnemiesNearOwner;
    public readonly bool ApexOpportunity;

    internal BondReadings(bool markedBiteReady, Vector3 owner, Vector3 lead, EnemyRegistry enemies)
    {
        MarkedBiteReady = markedBiteReady;
        int nearOwner = 0;
        int nearLead = 0;
        bool boss = false;
        foreach (EnemyAgent enemy in enemies.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden)
            {
                continue;
            }

            if (Within(owner, enemy.Position, OwnerRadius))
            {
                nearOwner++;
            }
            if (Within(lead, enemy.Position, LeadRadius))
            {
                nearLead++;
                boss |= enemy.Behaviour is BossBehaviour;
            }
        }

        EnemiesNearOwner = nearOwner;
        ApexOpportunity = boss || nearLead >= ApexCount;
    }

    private static bool Within(Vector3 centre, Vector3 point, float radius)
    {
        float x = point.X - centre.X;
        float z = point.Z - centre.Z;
        return x * x + z * z <= radius * radius;
    }
}
