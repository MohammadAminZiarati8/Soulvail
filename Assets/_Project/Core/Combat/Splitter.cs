using Soulvail.Core.Save;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Effects;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

/// <summary>One cadence per ordinary axe system, shared by both hands.</summary>
internal sealed class Splitter
{
    private readonly Stat _every;
    private readonly Stat _damageBonus;
    private readonly IIntentSink _intents;
    private int _pairs;

    public Splitter(PlayerStats stats, IIntentSink intents)
    {
        _every = stats.SplitterEvery;
        _damageBonus = stats.SplitterDamageBonus;
        _intents = intents;
    }

    public void Clear() => _pairs = 0;

    public (bool IsHeavy, float Multiplier) LaunchPair()
    {
        int every = (int)_every.Value;
        if (every < 1)
        {
            Clear();
            return (false, 1f);
        }

        // An upgrade can put the earned count past the new threshold. Pay it once.
        if (++_pairs < every)
        {
            return (false, 1f);
        }

        Clear();
        return (true, 1f + _damageBonus.Value);
    }

    public void OnHeavyHit(DamageResult result, EnemyAgent enemy, Vector3 hand, EnemySystem enemies)
    {
        if (_intents == null || !(result.Applied > 0f) || !enemies.IsLight(enemy.Id))
        {
            return;
        }

        var away = new Vector2(enemy.Position.X - hand.X, enemy.Position.Z - hand.Z);
        float distance = away.Length();
        Vector2 direction = distance > 0f && !float.IsInfinity(distance) ? away / distance : Vector2.UnitY;
        _intents.EnemyKnockback(new EnemyKnockbackIntent(enemy.Id, direction, 1f));
    }

    internal void Carry(HeroCarry c)
    {
        // Rank one procs on the fifth pair. A subsequent upgrade leaves four earned pairs intact.
        int pairs = c.Count("pairs", _pairs, _every.Value > 0 ? 4 : 0);
        if (c.Reading)
            _pairs = pairs;
    }
}
