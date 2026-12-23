using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/ThousandCuts", fileName = "ThousandCutsCast")]
    public sealed class ThousandCutsDefinition : EffectDefinition
    {
        [Tooltip("Rank one goes on cast. Apply each later rank once on purchase.")]
        [SerializeField, Range(1, ThousandCuts.MaxRank)] private int _rank = 1;

        public override IEffect ToEffect() => _rank == 1 ? new ThousandCuts() : new ThousandCutsUpgrade(_rank);
    }
}
