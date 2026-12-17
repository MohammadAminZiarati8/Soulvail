using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;

namespace Soulvail.Core.Effects;

/// <summary>OnCast uses rank one. Upgrades change subsequent casts without replacing the active.</summary>
public sealed class Maul : IEffect
{
    private const float BaseCooldown = 10f;
    private const int DurationCentiseconds = 60;

    public Maul(int rank) : this(rank, false) { }

    private Maul(int rank, bool upgrade)
    {
        if (rank is < 1 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
        IsUpgrade = upgrade;
    }

    public int Rank { get; }
    public float Cooldown => Rank == 4 ? 8f : BaseCooldown;
    public int HitCount => Rank == 1 ? 3 : 4;
    internal bool IsUpgrade { get; }
    internal float StunSeconds => Rank >= 3 ? 1f : 0f;

    // Absolute offsets avoid drift from repeatedly adding a rounded interval.
    internal float Offset(int ordinal) => DurationCentiseconds / HitCount * ordinal / 100f;

    public static IEffect[] UpgradeEffects(ContentId activeId, int rank)
    {
        if (rank < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        var upgrade = new Maul(rank, true);
        return rank == 4
            ? new IEffect[] { upgrade, new ModifySkillCooldown(activeId, ModifierKind.Flat, upgrade.Cooldown - BaseCooldown) }
            : new IEffect[] { upgrade };
    }
}
