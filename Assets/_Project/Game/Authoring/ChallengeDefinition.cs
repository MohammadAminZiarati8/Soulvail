using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Challenge", fileName = "Challenge")]
    public sealed class ChallengeDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 3)] private int _rank;
        [SerializeField] private string _triggerKey;
        [SerializeField] private SkillDefinition _active;
        [SerializeField] private bool _cooldownOnly;

        public override IEffect ToEffect()
        {
            var roar = new Challenge(_rank);
            if (!_cooldownOnly)
            {
                return roar;
            }

            if (_active == null || _rank != 3)
            {
                throw new ArgumentException($"Challenge effect '{name}' needs the root skill and a valid upgrade rank.");
            }

            return new ModifySkillCooldown(new ContentId(_active.Id), ModifierKind.Flat,
                roar.CooldownSeconds - new Challenge(1).CooldownSeconds);
        }

        public TriggerClause ToTrigger() =>
            new(BondTrigger.EnemiesWithin3mOfOwner, new LocKey(_triggerKey));
    }
}
