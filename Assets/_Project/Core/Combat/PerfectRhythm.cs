using Soulvail.Core.Save;
using System;
using Soulvail.Core.Content;

namespace Soulvail.Core.Combat;

/// <summary>One outcome per primary flight. Flight order need not match contact order.</summary>
internal sealed class PerfectRhythm
{
    private readonly ContentId _id = new("status.perfect-rhythm");
    private readonly Stat _rate;
    private readonly Stat _damage;
    private readonly Stat _grace = new(3f);
    private readonly Stat _decay = new(1f);
    private StatusBoard _status;
    private float _remaining;
    private float _interval;
    private int _lastRelease;
    private int _ignoreThrough;

    // StatusBoard retains the slot until the last stack. Only Rhythm ages its own clock.
    internal StatusEntry Display(in StatusEntry entry) => entry.Id == _id && Stacks > 0
        ? new StatusEntry(_id, true, _remaining, _interval, Stacks)
        : entry;

    internal PerfectRhythm(Stat rate, Stat damage)
    {
        _rate = rate;
        _damage = damage;
        rate.ReserveModifierSlot(this);
        damage.ReserveModifierSlot(this);
        Limit.Changed += Refresh;
        SpeedPerStack.Changed += Refresh;
        FullBonus.Changed += Refresh;
    }

    internal Stat Limit { get; } = new(0f);
    internal Stat SpeedPerStack { get; } = new(0.03f);
    internal Stat FullBonus { get; } = new(0f);
    internal int Stacks { get; private set; }
    private int Cap => (int)Math.Clamp(Limit.Value, 0f, 5f);

    internal void AttachStatus(StatusBoard status) => _status = status;

    internal void Release(int id)
    {
        _lastRelease = id;
        if (Cap == 0)
            _ignoreThrough = id;
        _remaining = _interval = _grace.Value;
    }

    // Only the flight owns the once-only latch (Hits). A global last-settled ID would
    // discard an earlier long shot after a later short one reached its target.
    internal void Settle(in CrescentWave wave)
    {
        if (wave.Source is not (CrescentSource.Basic or CrescentSource.Trance)
            || wave.ReleaseId <= _ignoreThrough || Cap == 0)
            return;

        _remaining = _interval = _grace.Value;
        int next = Math.Clamp(Stacks + (wave.Hits > 0 ? 1 : -1), 0, Cap);
        if (next != Stacks)
            Set(next);
    }

    internal void Tick(float dt)
    {
        if (Stacks == 0)
            return;
        _remaining -= dt;
        while (_remaining <= 0f && Stacks > 0)
        {
            Set(Stacks - 1);
            _interval = _decay.Value;
            _remaining += _interval;
        }
    }

    internal void Clear()
    {
        _ignoreThrough = _lastRelease;
        _remaining = 0f;
        Set(0);
    }

    private void Refresh(Stat _)
    {
        if (Cap == 0)
            Clear();
        else
            Set(Math.Min(Stacks, Cap));
    }

    private void Set(int count)
    {
        Stacks = count;
        _rate.RemoveAll(this);
        _damage.RemoveAll(this);
        if (count == 0)
        {
            _status?.Clear(_id);
            return;
        }
        _rate.Add(new Modifier(ModifierKind.PercentAdd, count * SpeedPerStack.Value, this));
        if (count == Cap && FullBonus.Value > 0f)
            _damage.Add(new Modifier(ModifierKind.PercentAdd, FullBonus.Value, this));
        _status?.Post(_id, true, float.PositiveInfinity, count);
    }

    internal void Carry(HeroCarry c)
    {
        int count = c.Count("perfect", Stacks, Cap);
        if (count == 0)
            return;
        float interval = c.Flag("grace", _interval == _grace.Value) ? _grace.Value : _decay.Value;
        float remaining = c.Scalar("decay", _remaining, interval, float.Epsilon);
        if (c.Reading)
        {
            _remaining = remaining;
            _interval = interval;
            Set(count);
        }
    }
}
