using System;

namespace Soulvail.Core.Effects;

public sealed class Challenge : IEffect
{
    public Challenge(int rank)
    {
        if (rank is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
    }

    public int Rank { get; }
    public float CooldownSeconds => Rank == 3 ? 11f : 14f;
    internal float Radius => Rank == 1 ? 4f : 5f;
    internal float Duration => Rank == 3 ? 4f : 3f;
    internal float Reduction => 0.4f;
}
