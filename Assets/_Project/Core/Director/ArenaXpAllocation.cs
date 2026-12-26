using System;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>One reusable wave. The plan's integer XP values are weights, never extra grants.</summary>
public sealed class ArenaXpAllocation
{
    private const int Capacity = ArenaPlan.MaxArrivals;
    private readonly ContentCatalog _catalog;
    private readonly int[] _weights = new int[Capacity];
    private readonly int[] _shares = new int[Capacity];
    private readonly long[] _remainders = new long[Capacity];
    private readonly int[] _offset = new int[Capacity];
    private int _bound;

    public ArenaXpAllocation(ContentCatalog catalog) =>
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

    public int Share(int ordinal) =>
        ordinal > 0 && ordinal <= _bound ? _shares[_offset[ordinal - 1]] : 0;

    public void Allocate(ReadOnlySpan<ArenaArrival> arrivals, ArenaObjective objective, int budget)
    {
        _bound = 0;
        if (budget < 0)
            throw new ArgumentOutOfRangeException(nameof(budget));
        if (arrivals.Length > Capacity)
            throw new ArgumentOutOfRangeException(nameof(arrivals));
        if (objective is < ArenaObjective.Normal or > ArenaObjective.DoubleBoss)
            throw new ArgumentOutOfRangeException(nameof(objective));

        ArenaRole eligible = objective switch
        {
            ArenaObjective.Boss or ArenaObjective.DoubleBoss => ArenaRole.Boss,
            ArenaObjective.Hunt => ArenaRole.Marked,
            _ => ArenaRole.Required
        };
        int count = 0;
        long total = 0;
        for (int slot = 0; slot < arrivals.Length; slot++)
        {
            ref readonly var row = ref arrivals[slot];
            if (row.Ordinal != slot + 1 || count >= Capacity)
                throw new ArgumentException("Invalid appointment order or split capacity.");
            _offset[slot] = count;
            bool pays = row.Role == eligible;
            if (pays && row.Xp <= 0)
                throw new ArgumentException("An eligible Arena body needs a positive weight.");
            _weights[count++] = pays ? row.Xp : 0;
            if (pays)
                total += row.Xp;

            // Reserve children beside their parent in plan order, before any kills.
            if (!pays || eligible != ArenaRole.Required || _catalog.Enemy(row.Id).Brood is not BroodSpec brood)
                continue;
            EnemySpec child = _catalog.Enemy(brood.Child);
            int weight = (int)child.XpValue;
            if (brood.Count > Capacity - count || child.Brood != null || weight <= 0 || weight != child.XpValue)
                throw new ArgumentException("Invalid finite Arena split.");
            for (int i = 0; i < brood.Count; i++)
                _weights[count++] = weight;
            total += (long)brood.Count * weight;
        }

        int pool = objective == ArenaObjective.Survival ? budget / 2 : budget;
        _bound = arrivals.Length;
        if (pool == 0 || total == 0)
        {
            Array.Clear(_shares, 0, count);
            return;
        }

        int left = pool;
        for (int i = 0; i < count; i++)
        {
            // At most 40 positive Int32 weights. Both their sum and each product fit Int64.
            long product = (long)pool * _weights[i];
            _shares[i] = (int)(product / total);
            _remainders[i] = product % total;
            left -= _shares[i];
        }
        // Fewer than count residual units. Strict comparison preserves the first equal remainder.
        while (left-- > 0)
        {
            int best = 0;
            for (int i = 1; i < count; i++)
                if (_remainders[i] > _remainders[best])
                    best = i;
            _shares[best]++;
            _remainders[best] = -1;
        }
    }

    // ArenaSpawns appends child ordinals in death order. Point them to their original shares.
    internal void BindChildren(int parent, int count)
    {
        for (int i = 1; i <= count; i++)
            _offset[_bound++] = _offset[parent - 1] + i;
    }
}
