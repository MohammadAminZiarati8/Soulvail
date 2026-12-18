using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>Samples the two baked rigs at one instant, after the player's collision resolution.</summary>
internal sealed class BeastRideView : IDisposable
{
    private readonly PlayerView _player;
    private readonly Animator _rider;
    private readonly Animator _mount;
    private readonly GameObject _tack;
    private readonly IDisposable[] _subscriptions;
    private BeastmasterAnimatorView _body;
    private PetView _lead;
    private bool _mounted;
    private bool _attached;
    private bool _dead;
    private AnimatorCullingMode _culling;
    private string _pose;
    private float _frame;
    private float _length;
    private float _yaw;
    private bool _contact;
    private bool _dashing;

    internal BeastRideView(PlayerView player, Animator prefab, Animator mount, GameObject tack,
        Transform parent, DomainEventHub hub)
    {
        _player = player;
        _mount = mount;
        _tack = tack;
        _tack.SetActive(false);
        _rider = Object.Instantiate(prefab, parent, false);
        _rider.gameObject.SetActive(false);
        _rider.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _subscriptions = new IDisposable[]
        {
            hub.Subscribe<RideChanged>(e =>
            {
                if (_lead == null || e.PetId != _lead.Id)
                    return;
                _mounted = e.Phase == RidePhase.Mounted;
                if (!_mounted)
                    Detach();
            }),
            hub.Subscribe<PlayerDied>(_ =>
            {
                _dead = true;
                Detach();
            }),
            hub.Subscribe<MaulHit>(e =>
            {
                if (_mounted && _lead != null && e.PetId == _lead.Id)
                    Contact(e.Count == 4 ? "RideMaul4" : "RideMaul3", 46f, e.Ordinal * (e.Count == 4 ? 9f : 12f));
            }),
            hub.Subscribe<ChallengeChanged>(e =>
            {
                if (_mounted && e.Active && _lead != null && e.PetId == _lead.Id && !_contact)
                    Contact("RideChallenge", 48f, 13f);
            })
        };
    }

    internal void Bind(BeastmasterAnimatorView owner)
    {
        Detach();
        _body = owner;
        _body.PrepareRide();
    }

    internal void SetLead(PetView lead)
    {
        Detach();
        _mounted = false;
        _lead = lead;
    }

    internal bool IsMounted(RunState state)
    {
        if (state != null)
            _mounted = state.RidePhase == RidePhase.Mounted;
        return _mounted && !_dead && _body != null && _body.isActiveAndEnabled && _player != null;
    }

    internal bool Rampage()
    {
        if (!_mounted || _body == null)
            return false;
        Contact("RideRampage", 32f, 14f);
        return true;
    }

    internal bool Hit()
    {
        if (!_mounted || _body == null)
            return false;
        if (!_contact)
            Contact("RideHit", 24f, 0f);
        return true;
    }

    private void Contact(string pose, float length, float frame)
    {
        _contact = true;
        SetPose(pose, length, frame);
    }

    // The pair is authored with coincident roots. Parenting the rider to the saddle
    // would apply the baked spine displacement twice. Neither rig owns a controller.
    internal void Step(float dt, bool dash)
    {
        _lead.FollowRider(_player);
        _rider.transform.SetPositionAndRotation(_player.Position, _player.transform.rotation);
        float yaw = _player.transform.eulerAngles.y;
        if (!_attached)
        {
            _attached = true;
            _body.SetRiding(true);
            _tack.SetActive(true);
            _rider.gameObject.SetActive(true);
            _culling = _mount.cullingMode;
            _mount.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Calling is still on foot. Core has already seated the pair on this tick.
            if (!_contact)
                SetPose("RideMount", 58f, 46f);
        }
        else if (!_contact && dt > 0f)
        {
            Advance(dt, dash, Mathf.Abs(Mathf.DeltaAngle(_yaw, yaw)));
        }

        _yaw = yaw;
        _dashing = dash;
        _contact = false;
        float phase = _frame / _length;
        Sample(_mount, phase);
        Sample(_rider, phase);
    }

    private void Advance(float dt, bool dash, float turn)
    {
        float speed = _player.ResolvedVelocity.magnitude;
        bool blocked = speed < 0.05f && _player.Velocity.sqrMagnitude > 0.1f;
        if (blocked && _pose != "RideWall")
            SetPose("RideWall", 36f, 12f);
        else if (dash && !blocked && _pose != "RideDash")
            SetPose("RideDash", 36f);
        else
        {
            // E4 Sync.csv: advance locomotion by the distance the controller actually
            // travelled. One walk/turn cycle covers 1.77867 m, a run cycle 2.4 m.
            float rate = _pose switch
            {
                "RideWalk" or "RideTurn" => speed / 1.84f,
                "RideRun" => speed / 4f,
                _ => 1f
            };
            _frame += dt * 60f * rate;
            if (_pose == "RideDash" && _dashing && !dash)
                _frame = 19f;
            if (_pose == "RideWall" && blocked)
            {
                _frame = Mathf.Min(_frame, _length);
                return;
            }
            if (_pose is "RideWalk" or "RideRun" or "RideIdle" or "RideTurn")
                _frame %= _length;
            else if (_frame < _length && _pose != "RideWall" && !(_pose == "RideStop" && speed > 0.05f))
                return;

            if (speed < 0.05f && _pose is "RideWalk" or "RideRun")
                SetPose("RideStop", 48f);
            else if (turn > 3f)
                Loop("RideTurn", 58f);
            else if (speed < 0.05f)
                Loop("RideIdle", 96f);
            else if (speed < 3f)
                Loop("RideWalk", 58f);
            else
                Loop("RideRun", 36f);
        }
    }

    private void Loop(string pose, float length)
    {
        if (_pose != pose)
        {
            bool walking = _pose is "RideWalk" or "RideTurn" or "RideRun";
            float phase = walking && pose != "RideIdle" ? _frame / _length : 0f;
            SetPose(pose, length, phase * length);
        }
    }

    private void SetPose(string pose, float length, float frame = 0f)
    {
        _pose = pose;
        _length = length;
        _frame = frame;
    }

    private void Sample(Animator animator, float phase)
    {
        animator.SetFloat("Rate", 0f);
        animator.Play(_pose, 0, phase);
        animator.Update(0f);
    }

    internal void Detach()
    {
        _contact = false;
        if (!_attached)
            return;
        _attached = false;
        _dashing = false;
        if (_body != null)
            _body.SetRiding(false);
        if (_tack != null)
            _tack.SetActive(false);
        if (_rider != null)
            _rider.gameObject.SetActive(false);
        if (_mount != null)
            _mount.cullingMode = _culling;
        if (_lead != null && _lead.Model == _mount)
            _lead.LeaveRide();
    }

    public void Dispose()
    {
        Detach();
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        if (_rider == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(_rider.gameObject);
        else
            Object.DestroyImmediate(_rider.gameObject);
    }
}
