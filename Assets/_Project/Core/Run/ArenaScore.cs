using System;
using Soulvail.Core.Content;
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
        if (paused || _closed.HasValue || _start.Phase == ArenaPhase.Prepared)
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
        double next = _damage + Math.Min(applied, hpBefore);
        if (!double.IsFinite(next))
            throw new OverflowException();
        _damage = next;
    }

    // Index the resolved wave, never a pooled body ID or a caller-provided boss flag.
    public bool Kill(int wave, int ordinal, bool cleanup = false)
    {
        if (!Fighting || cleanup || wave != _start.Plan.Wave ||
            ordinal < 1 || ordinal > _start.Plan.Arrivals.Count)
            return false;
        ulong bit = 1UL << (ordinal - 1);
        if ((_killed & bit) != 0)
            return false;
        _kills = checked(_kills + 1);
        _killed |= bit;
        if (_start.Plan.Arrivals[ordinal - 1].Role == ArenaRole.Boss)
            _appointed++;
        return true;
    }

    private bool Fighting => !_closed.HasValue && _start.Phase == ArenaPhase.Opening;

    public ArenaSnapshot Open(ArenaBuild build)
    {
        if (_closed.HasValue || _start.Phase is not (ArenaPhase.Prepared or ArenaPhase.Rest))
            throw new InvalidOperationException("Expected a prepared opening or rest.");
        var t = Totals;
        var opening = new ArenaTotals(_start.Plan.Wave, t.Cleared, t.PreviousBest, t.Kills,
            t.Bosses, 0, t.Elapsed, t.Damage, t.ClearShards, t.BossShards);
        return Close(new ArenaSnapshot(Next(), _start.HeroId, _start.Seed, ArenaPhase.Opening,
            opening, _start.Plan, build));
    }

    // Hold further simulation until this exact snapshot is acknowledged.
    public ArenaSnapshot? Journal()
    {
        if (!Fighting || _start.Plan.BossCount != 2 || _appointed != 1 || _start.Totals.WaveBossCredits != 0)
            return null;
        _start = new ArenaSnapshot(Next(), _start.HeroId, _start.Seed, ArenaPhase.Opening,
            Count(false, true), _start.Plan, _start.Build);
        return _start;
    }

    public ArenaSnapshot Clear(ArenaPlan preview, ArenaBuild carry, float restSeconds)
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
            Count(true, false), preview, carry, restSeconds));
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
        var t = _start.Totals;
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
