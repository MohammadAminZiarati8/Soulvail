using System.Collections.Generic;
using Soulvail.Core.Ports;
using UnityEngine;

namespace Soulvail.Game.Views
{
    /// <summary>Sample Running_A on the legs while retaining the approved open-fan pose.</summary>
    public sealed class DervishStride : MonoBehaviour
    {
        private IRunSession _session;
        private AnimationClip _stride;
        private Joint[] _joints;
        private float _phase;
        private float _lastTime;
        private bool _moving;

        public void Construct(IRunSession session, AnimationClip stride, GameObject restRig)
        {
            _session = session;
            _stride = stride;
            var rest = new Dictionary<string, Vector3>();
            foreach (Transform bone in restRig.GetComponentsInChildren<Transform>())
                rest[bone.name] = bone.localPosition;

            var joints = new List<Joint>();
            foreach (Transform bone in GetComponentsInChildren<Transform>())
            {
                if (bone == transform || !rest.TryGetValue(bone.name, out Vector3 bind))
                    continue;

                bool leg = bone.name is "hips" or "upperleg.l" or "upperleg.r" or "lowerleg.l" or "lowerleg.r"
                    or "foot.l" or "foot.r";
                joints.Add(new Joint(bone, leg, bone.localPosition - bind));
            }
            _joints = joints.ToArray();
        }

        private void LateUpdate()
        {
            if (_session.State is not { } state || state.Time == _lastTime)
                return;

            float dt = Mathf.Max(0f, state.Time - _lastTime);
            _lastTime = state.Time;
            bool moving = state.PlayerVelocity.LengthSquared() > 0.01f && !state.IsGliding;
            if (moving)
            {
                _phase = (_phase + dt) % _stride.length;
                _stride.SampleAnimation(gameObject, _phase);
            }
            if (_moving || moving)
            {
                foreach (Joint joint in _joints)
                    joint.Apply(moving);
            }
            _moving = moving;
        }

        private readonly struct Joint
        {
            private readonly Transform _bone;
            private readonly bool _leg;
            private readonly Vector3 _offset;
            private readonly Pose _peaceful;

            public Joint(Transform bone, bool leg, Vector3 offset)
            {
                _bone = bone;
                _leg = leg;
                _offset = offset;
                _peaceful = new Pose(bone.localPosition, bone.localRotation);
            }

            public void Apply(bool moving)
            {
                if (moving && _leg)
                    _bone.localPosition += _offset;
                else
                    _bone.SetLocalPositionAndRotation(_peaceful.position, _peaceful.rotation);
            }
        }
    }
}
