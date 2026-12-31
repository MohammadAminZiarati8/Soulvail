using System;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Save;

namespace Soulvail.Core.Run;

/// <summary>One playthrough of a stored boundary. Feed resolved facts before deciding death
/// or clear. Only the appointed high-water mark travels back to a replayed opening.</summary>
public sealed class ArenaScore
{
    private ArenaSnapshot _start;
    private ArenaSnapshot? _closed;
    private ulong _killed;
    private int _appointed;
    private long _kills;
    private double _elapsed;
    private double _damage;

    // Practice uses the same counters and credit arithmetic without constructing
    // immutable save graphs, fictitious attempt identities or a wave-five preview.
    private readonly ArenaWavePlan _live;
    private ArenaTotals _boundary;
    private int _required;

    internal ArenaScore(ArenaWavePlan live, int previousBest)
    {
        _live = live;
        _boundary = new ArenaTotals(0, 0, previousBest, 0, 0, 0, 0, 0, 0, 0);
    }

    internal ArenaScore(ArenaWavePlan live, ArenaSnapshot opening) : this(opening)
    {
        _live = live;
        _boundary = opening.Totals;
        _required = live.Count;
        _elapsed = opening.Build.ElapsedSeconds ?? _boundary.Elapsed;
    }

    internal double ElapsedSeconds => _elapsed;

    internal void Admit()
    {
        if (_live.Wave != _boundary.Cleared + 1 || _boundary.Reached != _boundary.Cleared)
            throw new InvalidOperationException("Expected the next opening.");
        _boundary = Opening(_live.Wave);
        _appointed = 0;
        _required = _live.Count;
        _killed = 0;
    }

    internal bool HasKill(int ordinal) => (_killed & (1UL << (ordinal - 1))) != 0;

    internal void RequireChildren(int count) => _required = checked(_required + count);

    internal void Complete(double seconds)
    {
        if (!Fighting)
            throw new InvalidOperationException("No active objective.");
        if (_live.Objective == ArenaObjective.Survival)
        {
            if (seconds < _live.Duration)
                throw new InvalidOperationException("Survival time has not elapsed.");
        }
        else if (_live.Objective == ArenaObjective.Hunt)
        {
            foreach (var row in _live.Arrivals)
                if (row.Role == ArenaRole.Marked && !HasKill(row.Ordinal))
                    throw new InvalidOperationException("Missing a Hunt target.");
        }
        else if (_live.BossCount > 0)
        {
            if (_appointed != _live.BossCount)
                throw new InvalidOperationException("Missing the Arena boss.");
        }
        else if (_killed != (1UL << _required) - 1)
            throw new InvalidOperationException("Missing an objective kill.");
        _boundary = Count(true, false);
        _appointed = 0;
    }

    public ArenaScore(ArenaSnapshot start)
    {
        if (start.Phase == ArenaPhase.Terminal || !ArenaRewards.Valid(start))
            throw new ArgumentException("Expected a valid Arena boundary.");
        _start = start;
        _elapsed = start.Totals.Elapsed;
        _damage = start.Totals.Damage;
        _kills = start.Totals.Kills;
    }

    public static ArenaSnapshot Prepare(ArenaProgress progress, Guid attempt, ContentId hero,
        int seed, ArenaPlan plan, ArenaBuild build)
    {
        if (!progress.Unlocked || progress.ActiveAttempt != Guid.Empty || progress.Receipt?.AttemptId == attempt)
            throw new InvalidOperationException("Arena is locked or already bound.");
        var stamp = new ArenaStamp(progress.Lineage, checked(progress.SettledSequence + 1), attempt, 1);
        return new ArenaSnapshot(stamp, hero, seed, ArenaPhase.Prepared,
            new ArenaTotals(0, 0, progress.BestWave(hero), 0, 0, 0, 0, 0, 0, 0), plan, build);
    }

    public ArenaTotals Totals => _closed?.Totals ?? Count(false, false);

    public void Advance(float dt, bool paused)
    {
        if (!float.IsFinite(dt) || dt < 0)
            throw new ArgumentOutOfRangeException(nameof(dt));
        if (paused || _closed.HasValue || _live == null && _start.Phase == ArenaPhase.Prepared)
            return;
        if (_elapsed + dt > float.MaxValue)
            throw new OverflowException();
        _elapsed += dt;
    }

    // One fact per resolved hit. Include friendly assists, pets and damage over time.
    public void Damage(double applied, double hpBefore, bool friendly, bool cleanup = false)
    {
        if (!double.IsFinite(applied) || !double.IsFinite(hpBefore) || applied < 0 || hpBefore < 0)
            throw new ArgumentOutOfRangeException(nameof(applied));
        if (!Fighting || !friendly || cleanup)
            return;
        AddEffectiveDamage(Math.Min(applied, hpBefore));
    }

    internal void AddEffectiveDamage(double effective)
    {
        double next = _damage + effective;
        if (!double.IsFinite(next))
            throw new OverflowException();
        _damage = next;
    }

    // Index the resolved wave, never a pooled body ID or a caller-provided boss flag.
    public bool Kill(int wave, int ordinal, bool cleanup = false)
    {
        if (!Fighting || cleanup || wave != (_live?.Wave ?? _start.Plan.Wave) ||
            ordinal < 1 || ordinal > (_live != null ? _required : _start.Plan.Arrivals.Count))
            return false;
        ulong bit = 1UL << (ordinal - 1);
        if ((_killed & bit) != 0)
            return false;
        _kills = checked(_kills + 1);
        _killed |= bit;
        if (_live == null ? _start.Plan.Arrivals[ordinal - 1].Role == ArenaRole.Boss :
            ordinal <= _live.Count && _live.Arrivals[ordinal - 1].Role == ArenaRole.Boss)
            _appointed++;
        return true;
    }

    private bool Fighting => _live != null ? _boundary.Reached > _boundary.Cleared :
        !_closed.HasValue && _start.Phase == ArenaPhase.Opening;

    private ArenaTotals Opening(int wave)
    {
        var t = Totals;
        return new ArenaTotals(wave, t.Cleared, t.PreviousBest, t.Kills,
            t.Bosses, 0, t.Elapsed, t.Damage, t.ClearShards, t.BossShards);
    }

    public ArenaSnapshot Open(ArenaBuild build)
    {
        if (_closed.HasValue || _start.Phase is not (ArenaPhase.Prepared or ArenaPhase.Rest))
            throw new InvalidOperationException("Expected a prepared opening or rest.");
        var opening = Opening(_start.Plan.Wave);
        return Close(new ArenaSnapshot(Next(), _start.HeroId, _start.Seed, ArenaPhase.Opening,
            opening, _start.Plan, build));
    }

    // Hold further simulation until this exact snapshot is acknowledged.
    internal bool JournalDue => Fighting && _appointed == 1 &&
        (_live == null ? _start.Plan.BossCount == 2 && _start.Totals.WaveBossCredits == 0 :
            _live.Objective == ArenaObjective.DoubleBoss && _boundary.WaveBossCredits == 0);

    internal ArenaSnapshot Journal(ArenaSnapshot opening)
    {
        if (!JournalDue || opening.Phase != ArenaPhase.Opening || opening.Plan.BossCount != 2)
            throw new InvalidOperationException("No new appointed credit.");
        var stamp = opening.Stamp;
        var next = new ArenaStamp(stamp.Lineage, stamp.Sequence, stamp.AttemptId, checked(stamp.Revision + 1));
        var journal = new ArenaSnapshot(next, opening.HeroId, opening.Seed, ArenaPhase.Opening,
            Count(false, true), opening.Plan, opening.Build);
        if (!journal.CanReplace(opening) || !ArenaRewards.Valid(journal))
            throw new InvalidOperationException("Invalid Arena journal.");
        return journal;
    }

    public ArenaSnapshot? Journal()
    {
        if (!JournalDue)
            return null;
        _start = Journal(_start);
        return _start;
    }

    public ArenaSnapshot Clear(ArenaPlan preview, ArenaBuild carry, float restSeconds, float? recovered = null)
    {
        if (!Fighting || _appointed != _start.Plan.BossCount)
            throw new InvalidOperationException("Incomplete Arena wave.");
        var plan = _start.Plan;
        for (int i = 0; i < plan.Arrivals.Count; i++)
        {
            bool required = plan.Objective switch
            {
                ArenaObjective.Survival or ArenaObjective.Boss or ArenaObjective.DoubleBoss => false,
                ArenaObjective.Hunt => plan.Arrivals[i].Role == ArenaRole.Marked,
                _ => plan.Arrivals[i].Role == ArenaRole.Required
            };
            if (required && (_killed & (1UL << i)) == 0)
                throw new InvalidOperationException("Missing an objective kill.");
        }
        if (plan.Objective == ArenaObjective.Survival && _elapsed - _start.Totals.Elapsed < plan.Duration)
            throw new InvalidOperationException("Survival time has not elapsed.");
        return Close(new ArenaSnapshot(Next(), _start.HeroId, _start.Seed, ArenaPhase.Rest,
            Count(true, false), preview, carry, restSeconds, recovered: recovered,
            healFraction: recovered.HasValue ? plan.Terms.HealFraction : null));
    }

    public ArenaSnapshot End(bool died, bool confirmedFinish)
    {
        if (_closed is ArenaSnapshot prior && prior.Phase == ArenaPhase.Terminal)
            return prior;
        if (_closed.HasValue || _start.Phase == ArenaPhase.Prepared || !died && !confirmedFinish)
            throw new InvalidOperationException("Expected death or confirmed Finish.");
        return Close(new ArenaSnapshot(Next(), _start.HeroId, _start.Seed, ArenaPhase.Terminal,
            Totals, outcome: died ? ArenaOutcome.Death : ArenaOutcome.Finish));
    }

    private ArenaSnapshot Close(ArenaSnapshot next)
    {
        if (!next.CanReplace(_start) || !ArenaRewards.Valid(next))
            throw new InvalidOperationException("Invalid score transition.");
        _closed = next;
        return next;
    }

    private ArenaStamp Next()
    {
        var stamp = _start.Stamp;
        return new ArenaStamp(stamp.Lineage, stamp.Sequence, stamp.AttemptId, checked(stamp.Revision + 1));
    }

    private ArenaTotals Count(bool clear, bool journal)
    {
        var t = _live != null ? _boundary : _start.Totals;
        int credits = Math.Max(t.WaveBossCredits, _appointed);
        int added = credits - t.WaveBossCredits;
        checked
        {
            return new ArenaTotals(t.Reached, clear ? t.Reached : t.Cleared, t.PreviousBest,
                journal ? t.Kills : _kills, t.Bosses + added, clear ? 0 : credits,
                journal ? t.Elapsed : (float)_elapsed, journal ? t.Damage : _damage,
                t.ClearShards + (clear ? ArenaRewards.Clear(t.Reached) : 0),
                t.BossShards + (added == 0 ? 0 : added * ArenaRewards.Boss(t.Reached)));
        }
    }
}
