using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/FanOfBlades", fileName = "FanOfBladesCast")]
    public sealed class FanOfBladesDefinition : EffectDefinition
    {
        [Tooltip("Rank one goes on cast. Apply each later rank once on purchase.")]
        [SerializeField, Range(1, FanOfBlades.MaxRank)] private int _rank = 1;

        public override IEffect ToEffect() => _rank == 1 ? new FanOfBlades() : new FanOfBladesUpgrade(_rank);
    }
}
