using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Effects;

namespace Soulvail.Core.Combat;

public enum AxeHitKind { OrdinaryOutbound, OrdinaryReturn, Additional, Skill }

/// <summary>Shared by the run's ordinary axes and axe skills after they select a contact.</summary>
public sealed class AxeHitResolver
{
    private readonly Stat _returnDamage;
    private readonly Stat _returnSlow;
    private readonly float _markSeconds;
    private readonly Action<float> _onAxeKill;

    internal AxeHitResolver(PlayerStats stats, float markSeconds, Action<float> onAxeKill)
    {
        _returnDamage = stats.AxeReturnDamage;
        _returnSlow = stats.AxeReturnSlow;
        _markSeconds = markSeconds;
        _onAxeKill = onAxeKill;
    }

    // A disabled pass must not spend its hit slots or publish contacts.
    internal bool CanDamage(AxeHitKind kind, float damage) =>
        damage > 0f && (kind != AxeHitKind.OrdinaryReturn || _returnDamage.Value > 0f);

    /// <summary>Damage includes the producer's weapon and skill modifiers, before Cleaving Return.</summary>
    public DamageResult Resolve(AxeHitKind kind, int enemyId, float damage, float now,
        PlayerCombat player, EnemySystem enemies)
    {
        if (!CanDamage(kind, damage))
        {
            return DamageResult.None;
        }

        // All axe producers arrive here with pre-Storm damage, including flights launched before the cast.
        damage *= player?.AxeMaster?.DamageMultiplierAt(now) ?? 1f;
        bool returning = kind == AxeHitKind.OrdinaryReturn;
        if (returning)
        {
            damage *= _returnDamage.Value;
        }

        DamageResult result = enemies.ApplyAxeDamage(enemyId, damage, now, player, _onAxeKill);
        if (result.Killed)
        {
            if (enemies.AllowsKillEffect(enemyId))
                _onAxeKill?.Invoke(now);
        }
        else if (result.Applied > 0f)
        {
            if (_markSeconds > 0f)
            {
                enemies.Mark(enemyId, _markSeconds);
            }

            if (returning && _returnSlow.Value > 0f)
            {
                enemies.Slow(enemyId, MathF.Min(_returnSlow.Value, CrowdControl.MaxSlow), AxeSystem.ReturnSlowSeconds);
            }
        }

        return result;
    }
}
