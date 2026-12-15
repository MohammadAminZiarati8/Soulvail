using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Hurl", fileName = "HurlCast")]
    public sealed class HurlDefinition : EffectDefinition
    {
        [SerializeField] private float _travelDistance = 10f;
        [SerializeField] private float _spinSeconds = 1.5f;
        [SerializeField] private float _radius = 2f;
        [SerializeField] private float _damageOfWeapon = 1f;

        public override IEffect ToEffect() => new Hurl(_travelDistance, _spinSeconds, _radius, _damageOfWeapon);
    }
}
