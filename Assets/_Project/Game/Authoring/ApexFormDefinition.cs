using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Apex Form", fileName = "ApexForm")]
    public sealed class ApexFormDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 3)] private int _rank;
        [SerializeField] private string _triggerKey;

        [Header("Mounted tuning on the root cast")]
        [SerializeField, Min(0f)] private float _rampageBonus;
        [SerializeField, Min(0f)] private float _dashDistance;
        [SerializeField, Min(0f)] private float _dashSeconds;
        [SerializeField, Min(0f)] private float _dashCooldown;

        public float RampageBonus => _rampageBonus;
        public float DashDistance => _dashDistance;
        public float DashSeconds => _dashSeconds;
        public float DashCooldown => _dashCooldown;

        public override IEffect ToEffect() =>
            _rank == 1 ? new ApexForm(_rank) : ApexForm.UpgradeEffects(_rank)[0];

        public TriggerClause ToTrigger() =>
            new(BondTrigger.ApexOpportunity, new LocKey(_triggerKey));
    }
}
