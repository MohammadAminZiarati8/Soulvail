using System;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Effects;

public sealed class LastStand : IEffect
{
    public LastStand(int rank)
    {
        if (rank is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
    }

    public int Rank { get; }
    internal int UsesPerStage => Rank == 3 ? 2 : 1;
    internal float ImmunitySeconds => Rank == 1 ? 1.5f : 2.5f;
}

public sealed class LastStandHandler : IEffectHandler<LastStand>
{
    private readonly PetSystem _pets;

    public LastStandHandler(PetSystem pets) => _pets = pets;

    public void Apply(LastStand effect, object source) => _pets?.ApplyLastStand(effect);

    public void Remove(LastStand effect, object source) { }
}
