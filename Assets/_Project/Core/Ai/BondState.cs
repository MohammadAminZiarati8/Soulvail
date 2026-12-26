using Soulvail.Core.Save;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Ai;

public enum ApexExitReason { None, Expired, Fallen, Stage, RunEnded }

public readonly struct BondReading
{
    public readonly ContentId BaseFormId;
    public readonly ContentId FormId;
    public readonly float ApexRemaining;
    public readonly ApexExitReason LastExit;

    internal BondReading(ContentId baseFormId, ContentId formId, float remaining, ApexExitReason lastExit)
    {
        BaseFormId = baseFormId;
        FormId = formId;
        ApexRemaining = remaining;
        LastExit = lastExit;
    }
}

/// <summary>One run's lead. Repositioning the pack keeps the base form and drops the overlay.</summary>
internal sealed class BondState
{
    private readonly PetAgent _lead;
    private readonly IDomainEvents _events;
    private readonly ContentId _fenrir = new("hound.fenrir");
    private DeepBond _growth;
    private ApexForm _apex;
    private readonly Stat _apexDuration = new(0f);
    private readonly Stat _coneRadius = new(0f);
    private LastStand _lastStand;
    private readonly Stat _immunitySeconds = new(0f);
    private int _standsUsed;
    private readonly Stat _challengeRadius = new(0f);
    private readonly Stat _challengeDuration = new(0f);
    private readonly Stat _challengeReduction = new(0f);

    private Challenge _challenge;
    public float ChallengeUntil { get; private set; }
    public float ChallengeDamageFactor => ChallengeUntil > 0f ? 1f - _challengeReduction.Value : 1f;

    public float StartChallenge(Challenge effect, float now)
    {
        _challenge = effect;
        _challengeRadius.Base = effect.Radius;
        _challengeDuration.Base = effect.Duration;
        _challengeReduction.Base = effect.Reduction;
        ChallengeUntil = now + _challengeDuration.Value;
        return _challengeRadius.Value;
    }

    public void StopChallenge()
    {
        _challenge = null;
        ChallengeUntil = 0f;
    }

    public BondState(PetAgent lead, IDomainEvents events)
    {
        _lead = lead;
        Ride = new RideState(lead, events);
        _events = events;
    }

    public RideState Ride { get; }
    public ContentId BaseFormId { get; private set; } = new("hound.wild");
    public float ApexUntil { get; private set; }
    public ApexExitReason LastExit { get; private set; }

    // The pack inherits level and ordinary stat changes, never the lead's independent multiplier.
    public bool UpdatingGrowth { get; private set; }
    public bool HasGrowth => _growth != null;
    public float SharedMaxHp => _lead.MaxHp.Value / (1f + (_growth?.HpBonus ?? 0f)) / (1f + (_apex?.HpBonus ?? 0f));
    public float SharedDamage => _lead.ContactDamage.Value / (1f + (_growth?.DamageBonus ?? 0f)) / (1f + (_apex?.DamageBonus ?? 0f));
    public float ConeRadius => _apex == null ? 0f : _coneRadius.Value;
    public bool ResistsStunAndKnockdown(float now) => _apex != null && now < ApexUntil;

    public float StandSeconds => _immunitySeconds.Value;
    public bool HasLastStand => _lastStand != null;
    public bool Retreating { get; private set; }

    public void Learn(LastStand effect)
    {
        if (_lastStand == null || effect.Rank > _lastStand.Rank)
        {
            _lastStand = effect;
            _immunitySeconds.Base = effect.ImmunitySeconds;
        }
    }

    public void StartStage()
    {
        _standsUsed = 0;
        Retreating = false;
    }

    public void EndRetreat() => Retreating = false;

    public DamageResult DamageLead(float amount, float now, out bool saved)
    {
        if (_lastStand == null || _standsUsed >= _lastStand.UsesPerStage)
        {
            saved = false;
            return _lead.Health.ApplyDamage(amount, now);
        }

        DamageResult hit = _lead.Health.ApplyProtectedDamage(amount, now, _immunitySeconds.Value, out saved);
        if (saved)
        {
            _standsUsed++;
            Retreating = true;
        }

        return hit;
    }

    public void Grow(DeepBond growth, bool announced)
    {
        if (_growth != null && growth.Rank <= _growth.Rank)
        {
            return;
        }

        float missing = _lead.MaxHp.Value - _lead.Health.Current;
        UpdatingGrowth = true;
        try
        {
            _lead.MaxHp.RemoveAll(this);
            _lead.ContactDamage.RemoveAll(this);
            _lead.MaxHp.Add(new Modifier(ModifierKind.PercentMult, growth.HpBonus, this));
            _lead.ContactDamage.Add(new Modifier(ModifierKind.PercentMult, growth.DamageBonus, this));
            _growth = growth;
            // Removing the old modifier can clamp current HP. Preserve the pre-purchase wound.
            _lead.Health.Heal(_lead.MaxHp.Value - missing - _lead.Health.Current);
        }
        finally
        {
            UpdatingGrowth = false;
        }

        if (growth.Rank == DeepBond.DireRank)
        {
            _lead.Reach.Add(new Modifier(ModifierKind.Flat, growth.ReachBonus, this));
            ContentId previous = BaseFormId;
            BaseFormId = new ContentId("hound.dire");
            // Restore runs before the first spawn. An overlay reveals the new base on exit.
            if (announced && ApexUntil == 0f)
            {
                _events.Publish(new HoundFormChanged(_lead.Id, previous, BaseFormId));
            }
        }
    }

    public BondReading Read(float now)
    {
        bool active = ApexUntil > 0f && now < ApexUntil;
        return new BondReading(BaseFormId, active ? _fenrir : BaseFormId, active ? ApexUntil - now : 0f, LastExit);
    }

    public bool TryBeginApex(float now, float seconds, ApexForm cast = null)
    {
        float until = now + seconds;
        if (_lead.State == PetState.Fallen || _lead.Health.IsDead || !(now >= 0f) || !(until > now) || float.IsInfinity(until))
        {
            return false;
        }

        Expire(now);
        if (ApexUntil > 0f)
        {
            return false;
        }

        _apexDuration.Base = seconds;
        ApexUntil = now + _apexDuration.Value;
        LastExit = ApexExitReason.None;
        if (cast != null)
            Install(cast, true);

        _events.Publish(new HoundFormChanged(_lead.Id, BaseFormId, _fenrir));
        return true;
    }

    private void Install(ApexForm cast, bool grow)
    {
        _apex = cast;
        _coneRadius.Base = cast.ConeRadius;
        float previous = _lead.MaxHp.Value;
        UpdatingGrowth = true;
        try
        {
            _lead.MaxHp.Add(new Modifier(ModifierKind.PercentMult, cast.HpBonus, cast));
            if (cast.DamageBonus > 0f)
            {
                _lead.ContactDamage.Add(new Modifier(ModifierKind.PercentMult, cast.DamageBonus, cast));
            }
            if (grow)
                _lead.Health.Heal(_lead.MaxHp.Value - previous);
        }
        finally
        {
            UpdatingGrowth = false;
        }
    }

    public void Expire(float now)
    {
        if (ApexUntil > 0f && now >= ApexUntil)
        {
            Exit(ApexExitReason.Expired);
        }
    }

    public void Exit(ApexExitReason reason)
    {
        if (ApexUntil == 0f)
        {
            return;
        }

        ApexUntil = 0f;
        LastExit = reason;
        Ride.Reset();
        if (_apex != null)
        {
            UpdatingGrowth = true;
            try
            {
                // Health follows the new maximum. Never synthesize a hit or heal on exit.
                _lead.MaxHp.RemoveAll(_apex);
                _lead.ContactDamage.RemoveAll(_apex);
                _apex = null;
            }
            finally
            {
                UpdatingGrowth = false;
            }
        }
        _events.Publish(new HoundFormChanged(_lead.Id, _fenrir, BaseFormId, reason));
    }

    internal bool SpentStand => _standsUsed > 0;

    internal void Carry(HeroCarry c)
    {
        int used = c.Count("stands", _standsUsed, _lastStand?.UsesPerStage ?? 0);
        bool retreat = c.Flag("retreat", Retreating);
        HeroCarry.Require(!retreat || used > 0, "Last Stand");
        int rank = c.Count("apex", _apex?.Rank ?? 0, 3);
        if (rank != 0)
        {
            float until = c.Deadline("formExpiry", ApexUntil);
            var root = c.Active<ApexForm>(out _, until);
            var form = c.Upgrade(root, effect => effect.Rank == rank);
            HeroCarry.Require(until > 0 && until <= c.Now + form.Duration, "Apex lifetime");
            if (c.Reading)
            {
                Ride.Configure(root);
                ApexUntil = until;
                Install(form, false);
            }
        }
        int challenge = c.Count("challenge", _challenge?.Rank ?? 0, 3);
        if (challenge > 0)
        {
            float until = c.Deadline("challengeExpiry", ChallengeUntil);
            var effect = c.Upgrade(c.Active<Challenge>(out _, until), e => e.Rank == challenge);
            HeroCarry.Require(until > 0 && until <= c.Now + effect.Duration, "Challenge lifetime");
            if (c.Reading)
            {
                _challenge = effect;
                _challengeReduction.Base = effect.Reduction;
                ChallengeUntil = until;
            }
        }
        Ride.Carry(c, rank > 0);
        if (c.Reading)
        {
            _standsUsed = used;
            Retreating = retreat;
        }
    }
}
