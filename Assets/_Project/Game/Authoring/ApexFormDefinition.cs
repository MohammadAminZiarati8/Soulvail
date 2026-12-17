using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Apex Form", fileName = "ApexForm")]
    public sealed class ApexFormDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 3)] private int _rank;

        [Header("Mounted tuning on the root cast")]
        [SerializeField, Min(0f)] private float _rampageBonus;
        [SerializeField, Min(0.01f)] private float _dashDistance;
        [SerializeField, Min(0.01f)] private float _dashSeconds;
        [SerializeField, Min(0.01f)] private float _dashCooldown;

        public float RampageBonus => _rampageBonus;
        public float DashDistance => _dashDistance;
        public float DashSeconds => _dashSeconds;
        public float DashCooldown => _dashCooldown;

        public override IEffect ToEffect() =>
            _rank == 1
                ? new ApexForm(_rank, _rampageBonus, _dashDistance, _dashSeconds, _dashCooldown)
                : ApexForm.UpgradeEffects(_rank)[0];
    }
}
