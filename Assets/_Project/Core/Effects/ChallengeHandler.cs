using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Effects;

public sealed class ChallengeHandler : IEffectHandler<Challenge>, IEffectCastGuard<Challenge>
{
    private readonly PetSystem _pets;
    private readonly EnemySystem _enemies;
    private readonly SimulatedClock _clock;
    private Challenge _learned;

    public ChallengeHandler(PetSystem pets, EnemySystem enemies, SimulatedClock clock)
    {
        _pets = pets;
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool CanCast(Challenge effect) => effect != null && !effect.IsUpgrade && _pets != null && _pets.CanChallenge(_clock.Now);

    public void Apply(Challenge effect, object source)
    {
        if (effect is { IsUpgrade: true })
        {
            if (_learned == null || effect.Rank > _learned.Rank)
            {
                _learned = effect;
            }
        }
        else if (CanCast(effect))
        {
            Challenge cast = _learned != null && _learned.Rank > effect.Rank ? _learned : effect;
            _pets.BeginChallenge(cast, _clock.Now, _enemies);
        }
    }

    public void Remove(Challenge effect, object source) { }
}
