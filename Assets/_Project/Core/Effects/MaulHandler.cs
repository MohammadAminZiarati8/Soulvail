using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Effects;

public sealed class MaulHandler : IEffectHandler<Maul>, IEffectCastGuard<Maul>
{
    private readonly PetSystem _pets;
    private readonly EnemySystem _enemies;
    private readonly PlayerCombat _combat;
    private readonly SimulatedClock _clock;
    private Maul _learned;

    public MaulHandler(PetSystem pets, EnemySystem enemies, PlayerCombat combat, SimulatedClock clock)
    {
        _pets = pets;
        _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool CanCast(Maul effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }
        return !effect.IsUpgrade && Target() != null;
    }

    private EnemyAgent Target() => _pets?.MaulTarget(_clock.Now, _combat, _enemies.Registry);

    public void Apply(Maul effect, object source)
    {
        Remove(effect, source);
        if (effect.IsUpgrade)
        {
            if (_learned == null || effect.Rank > _learned.Rank)
            {
                _learned = effect;
            }
            return;
        }

        if (Target() is { } target)
        {
            Maul cast = _learned != null && _learned.Rank > effect.Rank ? _learned : effect;
            _pets.BeginMaul(cast, target, _clock.Now);
        }
    }

    public void Remove(Maul effect, object source)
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
