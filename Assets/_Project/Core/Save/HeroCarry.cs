using System;
using System.Collections.Generic;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Run;

namespace Soulvail.Core.Save;

/// <summary>Ordered, named scalars. Repeated groups have an explicit count and fixed shape.</summary>
public readonly struct HeroField
{
    public readonly string Name;
    public readonly double Value;

    public HeroField(string name, double value)
    {
        if (string.IsNullOrEmpty(name) || name.Length > 128 || !double.IsFinite(value))
            throw new ArgumentException("Invalid opening field.");
        Name = name;
        Value = value;
    }
}

/// <summary>One cold traversal per admission or restore. The same owner declares both directions of each field.</summary>
internal sealed class HeroCarry
{
    internal const int Limit = 256;
    private readonly List<HeroField> _written;
    private readonly IReadOnlyList<HeroField> _saved;
    private readonly RunState _state;
    private int _index;
    internal readonly PlayerStats Stats;
    internal readonly ContentCatalog Catalog;
    internal readonly HawkSystem Hawk;
    internal readonly float Now;
    internal bool Reading => _saved != null;
    internal SkillRunner Skills => _state.Skills;

    internal HeroCarry(RunState state, ContentCatalog catalog, PlayerStats stats, HawkSystem hawk,
        IReadOnlyList<HeroField> saved = null)
    {
        _state = state;
        Catalog = catalog;
        Stats = stats;
        Hawk = hawk;
        Now = state.Time;
        _saved = saved;
        if (!Reading)
            _written = new List<HeroField>(64);
    }

    internal IReadOnlyList<HeroField> Transfer()
    {
        Number("hero." + _state.CharacterId.Value, 1, 1, 1);
        Number("path." + _state.PathId.Value, 1, 1, 1);
        Skills.Carry(this);
        _state.Combat.Carry(this);
        if (_state.Pets != null)
        {
            _state.Pets.Carry(this, _state.Enemies, _state.Combat.Charge);
            Hawk.Carry(this);
        }
        _state.Motor.Carry(this, _state.Combat.Charge, _state.Pets?.Ride);
        Require(!Reading || _index == _saved.Count, "trailing fields");
        return _written;
    }

    internal static void Require(bool valid, string name)
    {
        if (!valid)
            throw new ArgumentException($"Incompatible Arena hero state ({name}).");
    }

    internal double Number(string key, double live, double min, double max)
    {
        if (Reading)
        {
            Require(_index < _saved.Count && _saved[_index].Name == key, key);
            live = _saved[_index++].Value;
        }
        Require(live >= min && live <= max && double.IsFinite(live), key);
        if (!Reading)
            _written.Add(new HeroField(key, live));
        return live;
    }

    internal int Count(string key, int live, int max, int min = 0)
    {
        double value = Number(key, live, min, max);
        Require((int)value == value, key);
        return (int)value;
    }

    internal bool Flag(string key, bool live) => Count(key, live ? 1 : 0, 1) == 1;
    internal float Scalar(string key, float live, float max, float min = 0)
    {
        double value = Number(key, live, min, max);
        float result = (float)value;
        Require(value == 0 || result != 0, key);
        return result;
    }

    // Inactive deadlines have one encoding. Retain active absolute float deadlines to avoid re-adding time.
    internal float Until(string key, float live, float duration)
    {
        float value = Deadline(key, live);
        Require(value <= Now + duration, key);
        return value;
    }

    // When the duration depends on a cast rank, the owner checks the upper bound after resolving it.
    internal float Deadline(string key, float live)
    {
        float value = Scalar(key, live > Now ? live : 0, float.MaxValue);
        Require(value == 0 || value > Now, key);
        return value;
    }

    internal Vector2 Direction(string key, Vector2 live)
    {
        var value = new Vector2(Scalar(key + ".x", live.X, 1.001f, -1.001f),
            Scalar(key + ".z", live.Y, 1.001f, -1.001f));
        Require(Math.Abs(value.LengthSquared() - 1) < .001f, key);
        return value;
    }

    internal Vector3 Point(string key, Vector3 live, float bound = 18) =>
        new(Scalar(key + ".x", live.X, bound, -bound), Scalar(key + ".y", live.Y, 5, -1),
            Scalar(key + ".z", live.Z, bound, -bound));

    internal T Active<T>(out ActiveSpec source, float expires = 0) where T : class, IEffect
    {
        for (int i = 0; i < Skills.Count; i++)
        {
            source = Skills.SpecAt(i).Active;
            foreach (var effect in source.OnCast)
                if (effect is T owned)
                {
                    // All supported timed actives end no later than their committed cooldown.
                    Require(!Skills.IsReady(i) && expires <= Skills.ReadyDeadline(i), typeof(T).Name);
                    return owned;
                }
        }
        throw new ArgumentException($"Missing Arena skill for {typeof(T).Name}.");
    }

    internal T Upgrade<T>(T root, Func<T, bool> matches) where T : class, IEffect
    {
        if (matches(root))
            return root;
        foreach (var id in _state.TakenNodeIds)
            foreach (var effect in Catalog.Skill(id).Effects)
                if (effect is T owned && matches(owned))
                    return owned;
        throw new ArgumentException($"Missing Arena rank for {typeof(T).Name}.");
    }
}
