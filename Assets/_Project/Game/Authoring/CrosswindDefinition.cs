using System;
using Soulvail.Core.Effects;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    [CreateAssetMenu(menuName = "Soulvail/Effects/Crosswind", fileName = "CrosswindCast")]
    public sealed class CrosswindDefinition : EffectDefinition
    {
        [Tooltip("Rank one goes on cast. Apply the later ranks on purchase, with a separate cooldown modifier at three.")]
        [SerializeField, Range(1, 3)] private int _rank = 1;
        [SerializeField] private float _rankTwoDamageOfWeapon = 0.5f;
        [SerializeField] private float _rankTwoHalfWidthBonus = 0.5f;

        public override IEffect ToEffect() => _rank switch
        {
            1 => new Crosswind(),
            2 => new CrosswindUpgrade(_rankTwoDamageOfWeapon, _rankTwoHalfWidthBonus, false),
            3 => new CrosswindUpgrade(0f, 0f, true),
            _ => throw new ArgumentOutOfRangeException(nameof(_rank)),
        };
    }
}
