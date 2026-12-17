using System;

namespace Soulvail.Core.Effects;

/// <summary>Upgrades affect the next cast. An active form keeps its original rank and deadline.</summary>
public sealed class ApexForm : IEffect
{
    public ApexForm(int rank) : this(rank, false) { }

    public ApexForm(int rank, float rampageBonus, float dashDistance, float dashSeconds, float dashCooldown)
        : this(rank, false)
    {
        if (!float.IsFinite(rampageBonus) || rampageBonus < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(rampageBonus));
        }
        if (!float.IsFinite(dashDistance) || dashDistance <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(dashDistance));
        }
        if (!float.IsFinite(dashSeconds) || dashSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(dashSeconds));
        }
        if (!float.IsFinite(dashCooldown) || dashCooldown <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(dashCooldown));
        }

        RampageBonus = rampageBonus;
        DashDistance = dashDistance;
        DashSeconds = dashSeconds;
        DashCooldown = dashCooldown;
    }

    private ApexForm(int rank, bool upgrade)
    {
        if (rank is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        Rank = rank;
        IsUpgrade = upgrade;
    }

    public int Rank { get; }
    public float Cooldown => 30f;
    public float Duration => Rank == 1 ? 8f : 10f;
    internal float RampageBonus { get; } = 0.5f;
    internal float DashDistance { get; } = 3f;
    internal float DashSeconds { get; } = 0.2f;
    internal float DashCooldown { get; } = 3f;
    internal bool IsUpgrade { get; }
    internal float HpBonus => 0.5f;
    internal float DamageBonus => Rank == 3 ? 0.3f : 0f;
    internal float ConeRadius => 2f;

    public static IEffect[] UpgradeEffects(int rank)
    {
        if (rank < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        return new IEffect[] { new ApexForm(rank, true) };
    }
}
