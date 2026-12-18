using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Ai;

/// <summary>One direct hit per target. Attack timing and Feral Bite count belong to the caller.</summary>
internal sealed class HoundHit
{
    private readonly Stat _healFraction = new(0f);
    private readonly Stat _ownerShare = new(0f);
    private readonly IDomainEvents _events;
    private int _rank;

    internal HoundHit(IDomainEvents events) => _events = events;

    internal void Learn(SharedBlood effect)
    {
        if (effect.Rank > _rank)
        {
            _rank = effect.Rank;
            _healFraction.Base = effect.HealFraction;
            _ownerShare.Base = effect.OwnerShare;
        }
    }

    internal float Strike(PetAgent pet, EnemyAgent target, float damage, float now,
        EnemySystem enemies, PlayerCombat combat)
    {
        if (!target.IsAlive || target.IsHidden || pet.Health.IsDead)
        {
            return 0f;
        }

        target.Blackboard.LastBitBy = pet.Id;
        target.Blackboard.LastBitAt = now;
        bool share = pet.IsLead && _rank != 0;
        float granted = target.Health.GrantedShield;
        DamageResult hit = enemies.ApplyDamageFrom(target.Id, damage, now, combat, pet.Position);
        if (hit.Blocked)
        {
            return 0f;
        }

        // Applied already caps overkill and includes the Aegis. Temporary grants are separate.
        float effective = hit.Applied + MathF.Max(0f, granted - target.Health.GrantedShield);
        if (share)
        {
            float heal = effective * _healFraction.Value;
            float petHeal = pet.Health.Heal(heal);
            float ownerHeal = combat.Health.Heal(heal * _ownerShare.Value);
            if (petHeal > 0f || ownerHeal > 0f)
                _events.Publish(new BloodShared(pet.Id, petHeal, ownerHeal));
        }
        return effective;
    }
}
