using System;

namespace Soulvail.Core.Effects;

/// <summary>Root cast. Later ranks modify the same active, preserving its slot and cooldown.</summary>
public sealed class Crosswind : IEffect { }

public sealed class CrosswindUpgrade : IEffect
{
    public CrosswindUpgrade(float damageBonus, float halfWidthBonus, bool centre)
    {
        if (!float.IsFinite(damageBonus) || !float.IsFinite(halfWidthBonus)
            || (centre ? damageBonus != 0f || halfWidthBonus != 0f : damageBonus <= 0f || halfWidthBonus <= 0f))
        {
            throw new ArgumentException("Supply both positive wave bonuses at rank two or only the centre at rank three.");
        }
        DamageBonus = damageBonus;
        HalfWidthBonus = halfWidthBonus;
        Centre = centre;
    }

    public float DamageBonus { get; }
    public float HalfWidthBonus { get; }
    public bool Centre { get; }
}
