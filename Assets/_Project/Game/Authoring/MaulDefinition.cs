using System;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Maul", fileName = "Maul")]
    public sealed class MaulDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 4)] private int _rank;
        [SerializeField] private string _triggerKey;
        [SerializeField] private SkillDefinition _active;
        [SerializeField] private bool _cooldownOnly;

        public override IEffect ToEffect()
        {
            if (_rank == 1 && !_cooldownOnly)
            {
                return new Maul(_rank);
            }

            if (_active == null || (_cooldownOnly && _rank != 4))
            {
                throw new ArgumentException($"Maul effect '{name}' needs the root skill and a valid upgrade rank.");
            }

            // The final upgrade has two entries in SkillDefinition's flat effect list.
            IEffect[] effects = Maul.UpgradeEffects(new ContentId(_active.Id), _rank);
            return effects[_cooldownOnly ? 1 : 0];
        }

        public TriggerClause ToTrigger() =>
            new(BondTrigger.MarkedBiteReady, new LocKey(_triggerKey));
    }
}
