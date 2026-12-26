using System;
using System.Numerics;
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

    internal ArenaRecorder(RunState state, IRandom random, ArenaSnapshot opening)
    {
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

    private static void RequireHero(ContentCatalog catalog, ContentId hero)
    {
        if (hero.Value is not ("character.ranger" or "character.beastmaster" or "character.dervish") ||
            !catalog.TryGetTreeFor(hero, out _))
            throw new ArgumentException("Missing or unsupported Arena hero.");
    }

    internal static void Validate(ArenaSnapshot opening, ContentCatalog catalog)
    {
        opening.ValidateContent(catalog);
        RequireHero(catalog, opening.HeroId);
        var t = opening.Totals;
        var build = opening.Build;
        if (opening.Phase != ArenaPhase.Opening || !ArenaRewards.Valid(opening) ||
            Math.Abs(build.Position.X) >= 18 || Math.Abs(build.Position.Y) >= 18 ||
            build.ElapsedSeconds.HasValue && (float)build.ElapsedSeconds.Value != t.Elapsed ||
            t.WaveBossCredits != 0 || t.Bosses != t.Cleared / 5 ||
            build.SimulatedTime.HasValue && Math.Abs(build.SimulatedTime.Value - t.Elapsed) > Math.Max(.01f, t.Elapsed * .001f) ||
            (t.Cleared == 0 ? t.Damage != 0 || t.Elapsed != 0 : t.Damage <= 0 || t.Elapsed <= 0))
            throw new ArgumentException("Incompatible Arena opening, clocks or totals.");
    }

    // One obligatory predecessor at the clear and one at admission. Opening
    // startup already owns its revision, including a freshly bound first wave.
    public bool Waiting => _state.ArenaPhase switch
    {
        ArenaRunPhase.Rest => _accepted.Phase != ArenaPhase.Rest,
        ArenaRunPhase.Combat => _accepted.Phase != ArenaPhase.Opening,
        _ => false
    };

    public bool NeedsCapture => Waiting && !_pending.HasValue;

    public ArenaSnapshot Capture(Vector3 resolvedPosition)
    {
        if (!NeedsCapture || !_state.Arena.AtBoundary)
            throw new InvalidOperationException("No new Arena boundary.");
        var prior = _accepted.Stamp;
        var stamp = new ArenaStamp(prior.Lineage, prior.Sequence, prior.AttemptId, checked(prior.Revision + 1));
        var phase = _state.ArenaPhase == ArenaRunPhase.Rest ? ArenaPhase.Rest : ArenaPhase.Opening;
        var plan = _state.FreezeArenaPlan();
        if (!plan.Random.Equals(_random.Capture()))
            throw new InvalidOperationException("Arena streams moved between composition and admission.");
        var next = new ArenaSnapshot(stamp, _state.CharacterId, _state.Seed, phase,
            _state.ArenaTotals, plan, Build(resolvedPosition), _state.ArenaRestRemaining);
        if (!next.CanReplace(_accepted) || !ArenaRewards.Valid(next))
            throw new InvalidOperationException("Inconsistent Arena boundary.");
        _state.PlayerPosition = resolvedPosition;
        _state.Combat.Blackboard.PlayerPosition = resolvedPosition;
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
            _state.Time, _state.Arena.ElapsedSeconds, _state.Arena.ExactCombatSeconds);
    }

    private static Vector2 Flat(Vector3 value) => new(value.X, value.Z);
}
