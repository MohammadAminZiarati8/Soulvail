using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using UnityEngine;

namespace Soulvail.Game.Views
{
    /// <summary>
    /// One full-body layer. The simulation owns the root and all contacts. Only the model child
    /// turns gradually. A change of gait is a short phase-matched crossfade between distinct
    /// footfall patterns, so the support foot keeps its authored stride at steady speed.
    /// </summary>
    public sealed class GuardianMotion : MonoBehaviour
    {
        private const float Contact = 0.15f;
        private const float RunPeriod = 28f / 60f;
        private static readonly int Rate = Animator.StringToHash("Rate");
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Preparation = Animator.StringToHash("Preparation");

        private Animator _animator;
        private Transform _model;
        private string _pose;
        private float _age;
        private float _phase;
        private float _yaw;
        private float _speed;
        private int _preparing;
        private int _side;
        private bool _impact;
        private bool _justLanded;
        private bool _recovering;
        private GuardianBehaviour _behaviour;
        private HoundFormDefinition.Form _form;

        internal void Bind(Animator animator, int id, Vector3 position)
        {
            _form = default;
            _animator = animator;
            _animator.speed = 1f;
            _model = animator.transform;
            _model.localRotation = Quaternion.identity;
            _yaw = _speed = 0f;
            _phase = Mathf.Repeat(id * 0.381966f, 1f);
            _preparing = _side = 0;
            _recovering = _impact = _justLanded = false;
            _behaviour = new GuardianBehaviour(id, position);
            _animator.SetFloat(Speed, 0f);
            Play("Idle", 0f, _phase * 3.2f, 3.2f);
        }

        internal void Heel(bool active) => _recovering = active;

        internal void ResumeAfterRide()
        {
            _yaw = transform.eulerAngles.y;
            _speed = 0f;
            _impact = _justLanded = false;
            _preparing = 0;
            _animator.SetFloat(Speed, 0f);
            Play("Idle", 0f, _phase * 3.2f, 3.2f);
        }

        internal void Replace(Animator animator, HoundFormDefinition.Form form)
        {
            _form = form;
            _animator = animator;
            _model = animator.transform;
            _model.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _animator.speed = 1f;
            _animator.SetFloat(Speed, _speed);
            _preparing = 0;
            if (_impact)
                Play(BiteName(), 0f, Contact, 0.5f, 0f);
            else if (_pose is "Downed" or "Fall")
                Play(_pose, 0f);
            else
                Play("Idle", 0f, _phase * 3.2f, 3.2f);
        }

        internal void Flight(float fraction)
        {
            _yaw = transform.eulerAngles.y;
            _model.localRotation = Quaternion.identity;
            _impact = false;
            _preparing = 0;
            _speed = 0f;
            _animator.SetFloat(Speed, 0f);
            Play("Pounce", 0f, fraction * 0.35f, 0.35f, 0f);
        }

        internal void Land()
        {
            _justLanded = true;
            Play("Land", 0f);
        }

        internal void Fall()
        {
            _impact = false;
            _preparing = 0;
            _speed = 0f;
            _animator.SetFloat(Speed, 0f);
            Play("Fall", 0f);
        }

        internal void Rise()
        {
            _behaviour.Rescued();
            // A rescue head start can complete before the first Fall pose was evaluated.
            Play("GetUp", _pose == "Downed" ? 0.045f : 0f);
        }

        internal void Hit()
        {
            if (_impact || _pose is "Fall" or "Downed" or "Pounce")
                return;

            _preparing = 0;
            Play("Hit", _pose == "Hit" ? 0f : 0.075f);
        }

        internal void Howl(bool roar)
        {
            if (_impact || _preparing != 0 || _pose is "Fall" or "Downed" or "Pounce" or "Hit")
                return;
            // Swap's explicit roar is issued just after landing. A pack heal may wait for
            // the next call instead of overriding landing or rescue.
            if (!roar && _pose is "GetUp" or "Land")
                return;

            Play("Howl", 0.03f, rate: 4f / 3f);
        }

        internal void Impact(int target)
        {
            // PetBit follows ApplyDamageFrom synchronously, before this tick's facing is applied.
            // Hold the authored contact key for its first rendered frame even after a hitch.
            if (target != _preparing)
                _side = 0;
            _impact = true;
            _preparing = 0;
            Play(BiteName(), 0f, Contact, 0.5f, 0f);
        }

        internal void Step(float dt, Vector3 velocity, in PetPoseReading reading, bool danger,
            Vector3 owner, Vector3 ownerFacing)
        {
            // SnapshotBuilder clamps long frames. Advance animation on the same simulated clock.
            if (Application.isPlaying && Time.deltaTime > 0f)
                _animator.speed = Mathf.Min(1f, dt / Time.deltaTime);
            // StepLeap already consumed this entire delta on the landing frame.
            if (_justLanded)
            {
                _justLanded = false;
                if (_pose == "Land")
                    return;
            }
            _age += dt;
            if (_pose == "Fall" || _pose == "Downed")
            {
                if (_pose == "Fall" && _age >= 0.8f)
                    Play("Downed", 0f);
                if (_pose == "Downed")
                    _animator.SetFloat(Rate, 1f + 0.18f * reading.RescueProgress);
                return;
            }

            float speed = velocity.magnitude;
            bool moving = speed > 0.035f;
            bool hunting = reading.TargetId != 0;
            _behaviour.Observe(dt, owner, transform.position, moving, danger || hunting, _recovering);
            float desired = transform.eulerAngles.y;
            if (_impact)
            {
                if (_side == 0)
                    _side = Side(Mathf.DeltaAngle(_yaw, desired));
                _impact = false;
                _yaw = desired;
                _model.localRotation = Quaternion.identity;
                Play(BiteName(), 0f, Contact, 0.5f, 0f);
                _speed = speed;
                return;
            }

            if (_pose is "Bite" or "BiteLeft" or "BiteRight" && _preparing == 0)
            {
                _animator.SetFloat(Rate, 1f);
                if (_age < (moving ? 0.31f : 0.46f))
                    return;
            }

            if (_pose == "GetUp")
            {
                // Rescue can immediately send the pet back to its slot.
                if (moving)
                    _age += dt;
                _animator.SetFloat(Rate, moving ? 2f : 1f);
                if (_age < (moving ? 0.66f : 0.83f))
                    return;
            }
            if (_pose == "Hit" && _age < 0.23f
                || _pose == "Land" && _age < (moving ? 0.13f : 0.32f)
                || _pose == "Howl" && _age < (moving || hunting ? 0.28f : 0.6f))
                return;

            bool prepare = hunting && Anticipate(velocity, reading, desired);
            if (!prepare && _preparing != 0)
            {
                // A miss, a new Mark or a dead target must never advance through contact.
                _preparing = 0;
            }

            if (moving && !prepare && !hunting)
                desired = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;

            if (!moving && !prepare && !hunting)
            {
                string action = _behaviour.Choose(_pose, _age, ownerFacing, transform.forward);
                if (action != null)
                {
                    if (_pose != action)
                        Play(action, action is "SitIdle" or "StandUp" ? 0.03f : 0.1f);

                    if (action is "LookAtOwner" or "Greeting" or "TailWag" or "Revive")
                    {
                        Vector3 offset = owner - transform.position;
                        desired = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                    }
                    Turn(desired, 145f * dt);
                    _speed = 0f;
                    return;
                }
            }

            float angle = Mathf.DeltaAngle(_yaw, desired);
            Turn(desired, dt * (moving || prepare ? 900f : 360f));
            if (!prepare)
                Locomotion(dt, speed, angle, moving, hunting);
            _speed = speed;
        }

        private void Turn(float desired, float limit)
        {
            _yaw = Mathf.MoveTowardsAngle(_yaw, desired, limit);
            _model.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private bool Anticipate(Vector3 velocity, in PetPoseReading reading, float desired)
        {
            Vector3 offset = reading.TargetOffset.ToUnity();
            offset.y = 0f;
            float gap = offset.magnitude - reading.Reach;
            float closing = Vector3.Dot(velocity - reading.TargetVelocity.ToUnity(), offset.normalized);
            float eta = Mathf.Max(reading.CooldownLeft, gap <= 0f ? 0f : gap / Mathf.Max(0.01f, closing));
            if (eta > Contact || (_preparing == reading.TargetId && _age > 0.24f))
                return false;

            if (_preparing != reading.TargetId)
            {
                _preparing = reading.TargetId;
                Vector3 predicted = offset + reading.TargetVelocity.ToUnity() * eta;
                _side = Side(Mathf.DeltaAngle(_yaw, predicted.sqrMagnitude > 0.001f
                    ? Mathf.Atan2(predicted.x, predicted.z) * Mathf.Rad2Deg : desired));
                Play(_side < 0 ? "PrepareLeft" : _side > 0 ? "PrepareRight" : "Prepare", 0.05f);
            }
            // These three states sample the same clips with an explicit time parameter.
            // Even while fading out after a cancellation they cannot pass the open-jaw key.
            _animator.SetFloat(Preparation, Mathf.Clamp(Contact - eta, 0f, 7f / 60f) / 0.5f);
            return true;
        }

        private static int Side(float angle) => angle < -6f ? -1 : angle > 6f ? 1 : 0;
        private string BiteName() => _side < 0 ? "BiteLeft" : _side > 0 ? "BiteRight" : "Bite";

        private void Locomotion(float dt, float speed, float angle, bool moving, bool hunting)
        {
            float strideSpeed = speed / transform.lossyScale.x;
            if (!moving)
            {
                if (!hunting && Mathf.Abs(angle) >= 38f && _pose is not ("TurnLeft" or "TurnRight" or "Pivot"))
                    Play(Mathf.Abs(angle) > 85f ? "Pivot" : angle < 0f ? "TurnLeft" : "TurnRight", 0.065f);
                else if (_pose is "TurnLeft" or "TurnRight" or "Pivot" && _age < 0.32f)
                    return;
                else if (_pose is "Run" or "Trot" && _speed > 1f)
                    Brake();
                else if (_pose != "Idle" && (_pose != "Stop" || _age >= 0.68f))
                    Play("Idle", 0.1f, _phase * 3.2f, 3.2f);
                return;
            }

            if (_speed < 0.035f && strideSpeed > 3.4f && _pose == "Idle" && !hunting)
            {
                Play("Start", 0.065f, 0.23f, 0.4f, 1.15f);
                return;
            }
            if (_pose == "Start" && _age < 0.38f && strideSpeed >= 3.3f)
                return;
            if (_pose == "Start")
                _phase = 0.5f;

            // Hysteresis prevents chatter at the edge of formation and under separation.
            bool run = strideSpeed >= (_pose == "Run" ? 3.18f : 3.44f);
            bool trot = strideSpeed >= (_pose == "Trot" ? 2.08f : 2.28f);
            string gait = run ? "Run" : trot ? "Trot" : "Walk";
            float period = run ? RunPeriod : trot ? 0.6f : 0.8f;
            float reference = _form.Prefab == null ? (run ? 4f : trot ? 2.7f : 1.8f)
                : run ? _form.RunSpeed : trot ? _form.TrotSpeed : _form.WalkSpeed;
            float rate = strideSpeed / reference;
            if (_pose != gait)
                Play(gait, 0.085f, _phase * period, period, rate);
            else
                _animator.SetFloat(Rate, rate);
            _phase = Mathf.Repeat(_phase + dt * rate / period, 1f);
        }

        private void Brake()
        {
            // Entry frames measured for the nearest quarter-cycle in the braking tests.
            int quarter = Mathf.RoundToInt(_phase * 4f) % 4;
            if (_form.Id is "hound.dire" or "hound.fenrir")
            {
                string brake = _pose == "Trot"
                    ? quarter switch { 0 => "Brake27Q0", 1 => "Brake27Q1", 2 => "Brake27Q2", _ => "Brake27Q3" }
                    : _speed > 4.8f
                        ? quarter switch { 0 => "Brake56Q0", 1 => "Brake56Q1", 2 => "Brake56Q2", _ => "Brake56Q3" }
                        : quarter switch { 0 => "Stop", 1 => "Brake40Q1", 2 => "Brake40Q2", _ => "Brake40Q3" };
                Play(brake, 0.06f);
                _pose = "Stop";
                return;
            }
            int frame = _pose == "Run" ? quarter switch { 1 => 9, 2 => 26, _ => 0 }
                : quarter switch { 1 => 6, 3 => 9, _ => 2 };
            Play("Stop", _pose == "Trot" && quarter == 0 ? 0.16f : 0.1f, frame / 60f, 44f / 60f);
        }

        private void Play(string pose, float blend, float offset = 0f, float duration = 1f, float rate = 1f)
        {
            _pose = pose;
            _age = offset;
            _animator.SetFloat(Rate, rate);
            if (blend > 0f)
                _animator.CrossFadeInFixedTime(pose, blend, 0, offset);
            else
                _animator.Play(pose, 0, offset / duration);
        }
    }
}
