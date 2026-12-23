using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/DancingBlades", fileName = "DancingBladesCast")]
    public sealed class DancingBladesDefinition : EffectDefinition
    {
        [Tooltip("Rank one goes on cast. Apply each later rank once on purchase.")]
        [SerializeField, Range(1, DancingBlades.MaxRank)] private int _rank = 1;

        public override IEffect ToEffect() => _rank == 1 ? new DancingBlades() : new DancingBladesUpgrade(_rank);
    }
}
