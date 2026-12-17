using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Effects;

public sealed class ChallengeHandler : IEffectHandler<Challenge>, IEffectCastGuard<Challenge>
{
    private readonly PetSystem _pets;
    private readonly EnemySystem _enemies;
    private readonly SimulatedClock _clock;

    public ChallengeHandler(PetSystem pets, EnemySystem enemies, SimulatedClock clock)
    {
        _pets = pets;
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool CanCast(Challenge effect) => effect != null && _pets != null && _pets.CanChallenge(_clock.Now);

    public void Apply(Challenge effect, object source)
    {
        if (CanCast(effect))
        {
            _pets.BeginChallenge(effect, _clock.Now, _enemies);
        }
    }

    public void Remove(Challenge effect, object source) { }
}
