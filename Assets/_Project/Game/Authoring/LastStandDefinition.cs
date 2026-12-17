using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Last Stand", fileName = "LastStand")]
    public sealed class LastStandDefinition : EffectDefinition
    {
        [SerializeField, Range(1, 3)] private int _rank;

        public override IEffect ToEffect() => new LastStand(_rank);
    }
}
