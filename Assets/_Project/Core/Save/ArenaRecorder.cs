using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Effects;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Save;

/// <summary>One bound session. Never subscribes to startup events or writes from Tick.</summary>
public sealed class ArenaRecorder
{
    private readonly RunState _state;
    private readonly IRandom _random;
    private ArenaSnapshot _accepted;
    private ArenaSnapshot? _pending;

    private readonly ContentCatalog _catalog;
    private readonly PlayerStats _stats;
    private readonly HawkSystem _hawk;

    internal ArenaRecorder(RunState state, IRandom random, ArenaSnapshot opening,
        ContentCatalog catalog, PlayerStats stats, HawkSystem hawk)
    {
        _catalog = catalog;
        _stats = stats;
        _hawk = hawk;
        _state = state;
        _random = random;
        _accepted = opening;
        state.ArenaAttempt = opening.Stamp;
    }

    public static ArenaSnapshot Prepare(ContentCatalog catalog, ArenaProgress progress, Guid attempt,
        ContentId hero, IRandom random, IDomainEvents events)
    {
        RequireHero(catalog, hero);
        var character = catalog.Character(hero);
        var plan = new ArenaWavePlan();
        new ArenaComposer(catalog, random, events).TryNext(plan);
        var empty = Array.Empty<ContentId>();
        var build = new ArenaBuild(new Vector2(0, -6), Vector2.UnitY, default, character.MaxHp,
            character.Shield?.Max ?? 0, 1, 0, 0, default, empty, new ContentId[SkillRunner.MaxManualSlots],
            empty, empty, 0, 0, 0);
        return ArenaScore.Prepare(progress, attempt, hero, random.Seed, plan.Freeze(), build);
    }

    public static bool SupportsHero(ContentCatalog catalog, ContentId hero) =>
        hero.Value is "character.ranger" or "character.beastmaster" or "character.dervish" &&
        catalog.TryGetTreeFor(hero, out _);

    private static void RequireHero(ContentCatalog catalog, ContentId hero)
    {
        if (!SupportsHero(catalog, hero))
            throw new ArgumentException("Missing or unsupported Arena hero.");
    }

    internal static void Validate(ArenaSnapshot opening, ContentCatalog catalog)
    {
        opening.ValidateContent(catalog);
        RequireHero(catalog, opening.HeroId);
        var t = opening.Totals;
        var build = opening.Build;
        if ((t.Cleared == 0) != (build.Carry.Count == 0) || t.Cleared > 0 && !build.SimulatedTime.HasValue)
            throw new ArgumentException("Missing or incompatible hero continuity at Arena opening.");
        if (opening.Phase == ArenaPhase.Rest && opening.Applied != (t.Cleared % 5 == 0
            ? new ArenaPlan.ClearTerms(ArenaBossRules.RestSeconds, ArenaBossRules.RecoveryFraction)
            : new ArenaPlan.ClearTerms(ArenaRules.OrdinaryRestSeconds, 0)))
            throw new ArgumentException("Missing or incompatible rest boundary.");
        if (opening.Phase is not (ArenaPhase.Opening or ArenaPhase.Rest) || !ArenaRewards.Valid(opening) ||
            Math.Abs(build.Position.X) >= 18 || Math.Abs(build.Position.Y) >= 18 ||
            build.ElapsedSeconds.HasValue && (float)build.ElapsedSeconds.Value != t.Elapsed ||
            // ArenaRewards validates the count, cadence and prices of completed pairs.
            opening.Plan.RecentBosses.Count == 3 && opening.Plan.BossCount == 0 &&
                t.Bosses - t.WaveBossCredits <= t.Cleared / 5 ||
            t.WaveBossCredits > 0 && (opening.Plan.BossCount != 2 || t.WaveBossCredits != 1) ||
            build.SimulatedTime.HasValue && Math.Abs(build.SimulatedTime.Value - t.Elapsed) > Math.Max(.01f, t.Elapsed * .001f) ||
            (t.Cleared == 0 ? t.Damage != 0 || t.Elapsed != 0 : t.Damage <= 0 || t.Elapsed <= 0))
            throw new ArgumentException("Incompatible Arena opening, clocks or totals.");
    }

    // One obligatory predecessor at the clear and one at admission. Opening
    // startup already owns its revision, including a freshly bound first wave.
    public ArenaSnapshot Accepted => _accepted;
    public ArenaSnapshot? Pending => _pending;
    private bool Terminal => _state.ArenaOutcome != ArenaOutcome.None;
    private bool Credit => _state.Arena.JournalDue && _accepted.Totals.WaveBossCredits == 0;
    public bool Waiting => Terminal ? _accepted.Phase != ArenaPhase.Terminal : _state.ArenaPhase switch
    {
        ArenaRunPhase.Rest => _accepted.Phase != ArenaPhase.Rest,
        ArenaRunPhase.Combat => _accepted.Phase != ArenaPhase.Opening || Credit,
        _ => false
    };

    public bool NeedsCapture => Waiting && !_pending.HasValue;

    public void ResolveTravel(float remaining, Vector3 destination)
    {
        if (NeedsCapture && !Terminal && !Credit)
            _state.Combat.Charge.ResolveTravel(remaining, destination);
    }

    public float TravelLeft => _state.Combat.Charge.TravelLeft;
    public Vector3 Destination => _state.Combat.Charge.Destination;
    public ChargeIntent Travel => _state.Combat.Charge.Travel;

    public void ResolvePet(int id, Vector3 position, Vector3 from, float elapsed)
    {
        if (NeedsCapture && !Terminal && !Credit)
            _state.Pets?.ResolvePose(id, position, from, elapsed);
    }

    public ArenaSnapshot Capture(Vector3 resolvedPosition)
    {
        if (!NeedsCapture || !Terminal && !Credit && !_state.Arena.AtBoundary)
            throw new InvalidOperationException("No new Arena boundary.");
        var prior = _accepted.Stamp;
        var stamp = new ArenaStamp(prior.Lineage, prior.Sequence, prior.AttemptId, checked(prior.Revision + 1));
        if (Terminal)
        {
            var terminal = new ArenaSnapshot(stamp, _state.CharacterId, _state.Seed,
                ArenaPhase.Terminal, _state.ArenaTotals, outcome: _state.ArenaOutcome);
            return Freeze(terminal);
        }
        if (Credit)
            return Freeze(_state.Arena.Journal(_accepted));

        var phase = _state.ArenaPhase == ArenaRunPhase.Rest ? ArenaPhase.Rest : ArenaPhase.Opening;
        var plan = _state.FreezeArenaPlan();
        if (!plan.Random.Equals(_random.Capture()))
            throw new InvalidOperationException("Arena streams moved between composition and admission.");
        if (phase == ArenaPhase.Opening)
        {
            if (!_accepted.Plan.Matches(plan))
                throw new InvalidOperationException("Arena preview changed before admission.");
            plan = _accepted.Plan;
        }
        var next = new ArenaSnapshot(stamp, _state.CharacterId, _state.Seed, phase,
            _state.ArenaTotals, plan, Build(resolvedPosition), _state.ArenaRestRemaining,
            recovered: phase == ArenaPhase.Rest ? _state.ArenaBossRecovery : null,
            healFraction: phase == ArenaPhase.Rest ? _accepted.Plan.Terms.HealFraction : null);
        _state.PlayerPosition = resolvedPosition;
        _state.Combat.Blackboard.PlayerPosition = resolvedPosition;
        return Freeze(next);
    }

    private ArenaSnapshot Freeze(ArenaSnapshot next)
    {
        if (!next.CanReplace(_accepted) || !ArenaRewards.Valid(next))
            throw new InvalidOperationException("Inconsistent Arena boundary.");
        _pending = next;
        return next;
    }

    public void Acknowledge(ArenaSnapshot written)
    {
        if (!_pending.HasValue || !_pending.Value.Matches(written))
            throw new InvalidOperationException("Unexpected Arena acknowledgement.");
        _accepted = written;
        _state.ArenaAttempt = written.Stamp;
        _pending = null;
    }

    private ArenaBuild Build(Vector3 position)
    {
        var shared = new BuildCapture(_state);
        var volley = _state.Skills.EquippedVolley;
        var equipped = new ContentId[_state.OwnedActiveCount + (volley.Value == null ? 0 : 1)];
        for (int i = 0; i < _state.OwnedActiveCount; i++)
            equipped[i] = _state.SkillIdAt(i);
        if (volley.Value != null)
            equipped[^1] = volley;
        return new ArenaBuild(Flat(position), Flat(_state.PlayerFacing), Flat(_state.Motor.WalkVelocity),
            shared.PlayerHp, shared.PlayerShield, shared.Level, shared.Xp, shared.PendingLevelUps,
            _state.PathId, shared.TakenNodeIds, shared.ManualSkillIds, equipped, _accepted.Build.Loadout,
            _state.Time, _state.Arena.ElapsedSeconds, _state.Arena.ExactCombatSeconds,
            new HeroCarry(_state, _catalog, _stats, _hawk).Transfer());
    }

    private static Vector2 Flat(Vector3 value) => new(value.X, value.Z);
}
