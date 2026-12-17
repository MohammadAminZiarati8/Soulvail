using System;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Effects;

public sealed class SharedBlood : IEffect
{
    public SharedBlood(int rank)
    {
        if (rank is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
    }

    public int Rank { get; }
    internal float HealFraction => Rank switch { 1 => 0.1f, 2 => 0.15f, _ => 0.2f };
    internal float OwnerShare => Rank == 3 ? 0.25f : 0f;
}

public sealed class SharedBloodHandler : IEffectHandler<SharedBlood>
{
    private readonly PetSystem _pets;

    public SharedBloodHandler(PetSystem pets) => _pets = pets;

    public void Apply(SharedBlood effect, object source) => _pets?.Hits.Learn(effect);

    public void Remove(SharedBlood effect, object source) { }
}
