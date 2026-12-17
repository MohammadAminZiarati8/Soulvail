using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Effects;

public sealed class ApexFormHandler : IEffectHandler<ApexForm>, IEffectCastGuard<ApexForm>
{
    private readonly PetSystem _pets;
    private readonly SimulatedClock _clock;
    private readonly EnemySystem _enemies;
    private ApexForm _learned;

    public ApexFormHandler(PetSystem pets, SimulatedClock clock, EnemySystem enemies = null)
    {
        _pets = pets;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _enemies = enemies;
    }

    public bool CanCast(ApexForm effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        return !effect.IsUpgrade && _pets != null && _pets.CanBeginApex(Cast(effect), _clock.Now);
    }

    private ApexForm Cast(ApexForm effect) => _learned != null && _learned.Rank > effect.Rank ? _learned : effect;

    public void Apply(ApexForm effect, object source)
    {
        Remove(effect, source);
        if (effect.IsUpgrade)
        {
            if (_learned == null || effect.Rank > _learned.Rank)
            {
                _learned = effect;
            }
        }
        else if (CanCast(effect))
        {
            // The root owns mounted tuning even when a learned rank supplies the form's bonuses.
            _pets.Ride.Configure(effect);
            _pets.BeginApex(Cast(effect), _clock.Now, _enemies?.Registry);
        }
    }

    // One-shot cast. The pet owns expiration, fall and stage cleanup.
    public void Remove(ApexForm effect, object source)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }
    }
}
