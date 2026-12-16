using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>Per-life, presentation-only behaviour. The pet id staggers the pack without a random stream.</summary>
internal struct GuardianBehaviour
{
    private Vector3 _owner;
    private float _rest;
    private float _next;
    private float _greet;
    private float _revive;
    private float _stagger;
    private bool _danger;
    private bool _alert;
    private bool _away;
    private bool _returning;
    private int _choice;

    internal GuardianBehaviour(int id, Vector3 origin)
    {
        this = default;
        _owner = origin;
        _stagger = Mathf.Repeat(id * 0.618034f, 1f);
        _next = 1.8f + 3f * _stagger;
        _choice = (id - 1) * 3;
    }

    internal void Rescued() => _revive = 3.5f;

    internal void Observe(float dt, Vector3 owner, Vector3 position, bool moving, bool danger, bool healing)
    {
        bool close = (owner - position).sqrMagnitude <= 6.25f;
        bool still = (owner - _owner).sqrMagnitude <= 0.01f * dt * dt;
        _owner = owner;
        _alert = danger && !_danger && !moving;
        _away |= !close || danger || healing;
        _danger = danger;
        _greet -= dt;
        _revive -= dt;
        _next -= dt;
        if (!close || moving || !still || danger)
        {
            _rest = 0f;
            _returning = false;
            return;
        }

        _rest += dt;
        if (_away && !healing)
        {
            _returning = true;
            _away = false;
        }
    }

    internal string Choose(string pose, float age, Vector3 facing, Vector3 forward)
    {
        if (_danger)
            return _alert || pose == "Alert" && age < 0.82f ? "Alert" : null;
        if (_rest == 0f)
            return null;

        if (pose == "Sit")
            return age < 1.1f ? pose : "SitIdle";
        if (pose == "SitIdle")
            return age < 2.6f + 2.6f * _stagger ? pose : "StandUp";
        float length = pose switch
        {
            "LookAtOwner" => 1.53f,
            "Sniff" => 2.2f,
            "StandUp" => 0.7f,
            "TailWag" => 1.2f,
            "Greeting" => 1.73f,
            "IdleListen" => 2.33f,
            "IdleShake" => 1.33f,
            "Revive" => 0.73f,
            _ => 0f
        };
        if (age < length)
            return pose;
        if (_revive > 0f)
        {
            _revive = 0f;
            _greet = 16f;
            return "Revive";
        }
        if (_rest < 0.6f + _stagger)
            return null;
        if (_returning && _greet <= 0f)
        {
            _returning = false;
            _greet = 18f;
            _next = 5f + _stagger;
            return Vector3.Dot(facing, forward) < 0f ? "Greeting" : "TailWag";
        }
        if (_next > 0f)
            return null;

        _next = 6.5f + 2.5f * Mathf.Repeat(_stagger + _choice * 0.37f, 1f);
        return (_choice++ % 6) switch
        {
            0 => "LookAtOwner",
            1 => "IdleListen",
            2 => _rest > 10f ? "Sit" : "TailWag",
            3 => "Sniff",
            4 => "TailWag",
            _ => "IdleShake"
        };
    }
}
