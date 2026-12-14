using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Axe Storm", fileName = "AxeStormCast")]
    public sealed class AxeStormDefinition : EffectDefinition
    {
        [SerializeField] private float _seconds = AxeStorm.BaseSeconds;

        public override IEffect ToEffect() => new AxeStorm(_seconds);
    }
}
