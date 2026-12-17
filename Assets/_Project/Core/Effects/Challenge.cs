using System;

namespace Soulvail.Core.Effects;

public sealed class Challenge : IEffect
{
    public Challenge(int rank) : this(rank, false) { }

    private Challenge(int rank, bool upgrade)
    {
        if (rank is < 1 or > 3 || (upgrade && rank == 1))
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
        IsUpgrade = upgrade;
    }

    public static Challenge Upgrade(int rank) => new(rank, true);

    internal bool IsUpgrade { get; }
    public int Rank { get; }
    public float CooldownSeconds => Rank == 3 ? 11f : 14f;
    internal float Radius => Rank == 1 ? 4f : 5f;
    internal float Duration => Rank == 3 ? 4f : 3f;
    internal float Reduction => 0.4f;
}
