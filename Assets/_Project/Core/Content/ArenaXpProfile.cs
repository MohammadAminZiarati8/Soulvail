using System;

namespace Soulvail.Core.Content;

/// <summary>Price the Arena milestones once, using the mode's actual float costs.</summary>
public sealed class ArenaXpProfile
{
    private readonly int[] _budgets;

    public ArenaXpProfile(XpCurve curve)
    {
        if (curve.MaxLevel != ArenaRules.MaxLevel)
            throw new ArgumentException("Expected the capped Arena curve.", nameof(curve));

        int[] targets = { 3, 5, 8, 11, 13, 16, 19, 22, 25, 27, 29, 30 };
        _budgets = new int[targets.Length];
        double total = 0;
        int previous = 0, level = 1;
        for (int i = 0; i < targets.Length; i++)
        {
            while (level < targets[i])
                total += curve.ToReach(++level);
            int threshold = checked((int)Math.Ceiling(total));
            _budgets[i] = threshold - previous;
            previous = threshold;
        }
    }

    public int Budget(int wave, bool capped)
    {
        if (wave < 1)
            throw new ArgumentOutOfRangeException(nameof(wave));
        return capped || wave > _budgets.Length ? 0 : _budgets[wave - 1];
    }
}
