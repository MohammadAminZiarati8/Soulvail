using System;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Effects;

/// <summary>Absolute rank, so replay and direct application have identical totals.</summary>
public sealed class DeepBond : IEffect
{
    public const int DireRank = 4;

    public DeepBond(int rank)
    {
        if (rank < 1 || rank > DireRank)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
    }

    public int Rank { get; }
    internal float HpBonus => 0.15f * Rank;
    internal float DamageBonus => 0.10f * Rank;
    internal float ReachBonus => 0.4f;
}

public sealed class DeepBondHandler : IEffectHandler<DeepBond>
{
    private readonly PetSystem _pets;

    public DeepBondHandler(PetSystem pets) => _pets = pets;

    public void Apply(DeepBond effect, object source) => _pets?.ApplyDeepBond(effect);

    // Learned ranks are permanent for this run. They expire with its PetSystem.
    public void Remove(DeepBond effect, object source) { }
}
