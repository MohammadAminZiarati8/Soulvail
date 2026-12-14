using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Whirling Axes", fileName = "WhirlingAxesCast")]
    public sealed class WhirlingAxesDefinition : EffectDefinition
    {
        [SerializeField] private float _spinSeconds = 1.5f;
        [SerializeField] private float _radius = 2f;
        [SerializeField] private float _pushRadius = 2.5f;
        [SerializeField] private float _damageOfWeapon = 0.8f;

        public override IEffect ToEffect() => new WhirlingAxes(_spinSeconds, _radius, _pushRadius, _damageOfWeapon);
    }
}
