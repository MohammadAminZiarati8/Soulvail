using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Deep Bond", fileName = "DeepBond")]
    public sealed class DeepBondDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 4)] private int _rank;

        public override IEffect ToEffect() => new DeepBond(_rank);
    }
}
