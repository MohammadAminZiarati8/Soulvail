using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Shared Blood", fileName = "SharedBlood")]
    public sealed class SharedBloodDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 3)] private int _rank;

        public override IEffect ToEffect() => new SharedBlood(_rank);
    }
}
