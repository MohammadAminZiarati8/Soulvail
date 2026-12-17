using System;
using Soulvail.Core.Content;
using UnityEngine;

namespace Soulvail.Game.Authoring
{
    /// <summary>Visuals for the existing lead. Form selection and ride permission belong to Core.</summary>
    public sealed class HoundFormDefinition : ScriptableObject
    {
        [Serializable]
        public struct Form
        {
            [SerializeField] private string _id;
            [SerializeField] private Animator _prefab;
            [SerializeField] private Vector3 _strideSpeeds;
            [SerializeField] private string _spine;
            [SerializeField] private string _collar;
            [SerializeField] private string _chestArmor;
            [SerializeField] private string _backArmor;
            [SerializeField] private string _saddle;
            [SerializeField] private string _rider;

            public string Id => _id;
            public Animator Prefab => _prefab;
            public float WalkSpeed => _strideSpeeds.x;
            public float TrotSpeed => _strideSpeeds.y;
            public float RunSpeed => _strideSpeeds.z;
            public string Spine => _spine;
            public string Collar => _collar;
            public string ChestArmor => _chestArmor;
            public string BackArmor => _backArmor;
            public string Saddle => _saddle;
            public string Rider => _rider;
        }

        [SerializeField] private Form[] _forms = Array.Empty<Form>();
        [SerializeField] private Animator _riderPrefab;

        public Animator RiderPrefab => _riderPrefab;

        public bool TryResolve(ContentId formId, out Form form)
        {
            foreach (var candidate in _forms)
            {
                if (candidate.Id != formId.Value)
                    continue;
                form = candidate;
                return true;
            }
            form = default;
            return false;
        }
    }
}
