using Soulvail.Core.Save;
using System;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;

namespace Soulvail.Core.Combat;

/// <summary>Confirmed axe kills refresh a single throw-rate bonus for the whole stack.</summary>
public sealed class BattleRhythm
{
    public const string StatusKey = "status.battle-rhythm";
    private const float Duration = 3f;
    private const float BonusPerStack = 0.05f;

    private readonly ContentId _statusId = new(StatusKey);
    private readonly StatusBoard _status;
    private readonly Stat _fireRate;
    private readonly Stat _maxStacks;
    private float _expiresAt;

    public BattleRhythm(PlayerStats stats, StatusBoard status)
    {
        if (stats is null)
        {
            throw new ArgumentNullException(nameof(stats));
        }

        _status = status ?? throw new ArgumentNullException(nameof(status));
        _fireRate = stats.Resolve(PlayerStat.FireRate);
        _maxStacks = stats.BattleRhythmMaxStacks;
        _fireRate.ReserveModifierSlot(this);
    }

    public int Stacks { get; private set; }
    public float RemainingSeconds { get; private set; }

    /// <summary>Pass directly to AxeSystem as its confirmed kill callback.</summary>
    public void OnAxeKill(float now)
    {
        int cap = (int)Math.Clamp(_maxStacks.Value, 0f, 5f);
        if (cap == 0)
        {
            return;
        }

        Tick(now);
        int next = Math.Min(Stacks + 1, cap);
        if (next != Stacks)
        {
            _fireRate.RemoveAll(this);
            Stacks = next;
            _fireRate.Add(new Modifier(ModifierKind.PercentAdd, Stacks * BonusPerStack, this));
        }

        _expiresAt = now + Duration;
        RemainingSeconds = Duration;
        _status.Post(_statusId, isBuff: true, Duration, Stacks);
    }

    /// <summary>Use absolute simulated time before combat. The session ages the display separately.</summary>
    public void Tick(float now)
    {
        if (Stacks == 0)
        {
            return;
        }

        if (now >= _expiresAt)
        {
            Reset();
            return;
        }

        RemainingSeconds = _expiresAt - now;
    }

    public void Reset()
    {
        Stacks = 0;
        RemainingSeconds = 0f;
        _expiresAt = 0f;
        _fireRate.RemoveAll(this);
        _status.Clear(_statusId);
    }

    internal void Carry(HeroCarry c)
    {
        int count = c.Count("rhythm", Stacks, (int)_maxStacks.Value);
        float until = c.Until("rhythmExpiry", _expiresAt, Duration);
        HeroCarry.Require((count > 0) == (until > 0), "Battle Rhythm");
        if (!c.Reading || count == 0)
            return;
        Stacks = count;
        _expiresAt = until;
        RemainingSeconds = until - c.Now;
        _fireRate.Add(new Modifier(ModifierKind.PercentAdd, count * BonusPerStack, this));
        _status.Post(_statusId, true, RemainingSeconds, count);
    }
}
