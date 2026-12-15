using System.Numerics;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Events;

public readonly struct AxeThrown
{
    public readonly int Id;
    public readonly Vector3 From;
    public readonly Vector3 TurnPoint;
    public readonly bool IsHeavy;

    public AxeThrown(int id, Vector3 from, Vector3 turnPoint, bool isHeavy = false)
    {
        Id = id;
        From = from;
        TurnPoint = turnPoint;
        IsHeavy = isHeavy;
    }
}

public readonly struct AxeHit
{
    public readonly int Id;
    public readonly int EnemyId;
    public readonly AxePass Pass;
    public readonly float Amount;

    public AxeHit(int id, int enemyId, AxePass pass, float amount)
    {
        Id = id;
        EnemyId = enemyId;
        Pass = pass;
        Amount = amount;
    }
}

public readonly struct AxeTurned
{
    public readonly int Id;
    public readonly Vector3 Position;

    public AxeTurned(int id, Vector3 position)
    {
        Id = id;
        Position = position;
    }
}

/// <summary>Published after the final Long Arc pulse, before the first return sweep.</summary>
public readonly struct AxeHoverEnded
{
    public readonly int Id;

    public AxeHoverEnded(int id)
    {
        Id = id;
    }
}

public readonly struct AxeCaught
{
    public readonly int Id;

    public AxeCaught(int id)
    {
        Id = id;
    }
}
