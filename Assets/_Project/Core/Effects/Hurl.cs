using System;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Effects;

/// <summary>Base cast data. Rank modifiers live on PlayerStats, flight state on HurlSystem.</summary>
public sealed class Hurl : IEffect
{
    public const int SpinHits = 4;

    public Hurl(float travelDistance = 10f, float spinSeconds = 1.5f, float radius = 2f, float damageOfWeapon = 1f)
    {
        TravelDistance = Positive(travelDistance, nameof(travelDistance));
        SpinSeconds = Positive(spinSeconds, nameof(spinSeconds));
        Radius = Positive(radius, nameof(radius));
        DamageOfWeapon = Positive(damageOfWeapon, nameof(damageOfWeapon));
    }

    public float TravelDistance { get; }
    public float SpinSeconds { get; }
    public float Radius { get; }
    public float DamageOfWeapon { get; }

    private static float Positive(float value, string name)
    {
        if (!(value > 0f) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name);
        }

        return value;
    }
}

public sealed class HurlHandler : IEffectHandler<Hurl>, IEffectCastGuard<Hurl>
{
    private readonly HurlSystem _hurl;

    public HurlHandler(HurlSystem hurl)
    {
        _hurl = hurl ?? throw new ArgumentNullException(nameof(hurl));
    }

    public bool CanCast(Hurl effect) => _hurl.CanLaunch(effect);

    public void Apply(Hurl effect, object source)
    {
        Require(effect, source);
        _hurl.TryLaunch(effect);
    }

    public void Remove(Hurl effect, object source) => Require(effect, source);

    private static void Require(Hurl effect, object source)
    {
        if (effect is null)
            throw new ArgumentNullException(nameof(effect));
        if (source is null)
            throw new ArgumentNullException(nameof(source));
    }
}
