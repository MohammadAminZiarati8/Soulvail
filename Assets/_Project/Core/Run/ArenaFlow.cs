using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;

namespace Soulvail.Core.Run;

public enum ArenaRunPhase { Prepared, Combat, Recovery, Rest, Stopped }

/// <summary>One floor, one live plan. Only the session advances this director.</summary>
internal sealed class ArenaFlow : IDisposable
{
    private readonly ArenaComposer _composer;
    private readonly ArenaSpawns _spawns;
    private readonly EnemySystem _enemies;
    private readonly IDomainEvents _events;
    private readonly ArenaScore _score;
    private readonly ArenaStrike _strike;
    private readonly ArenaBalance.EffectValues _safety;
    private readonly ArenaXpProfile _profile;
    private readonly ArenaXpAllocation _xp;
    private readonly LevelTracker _progression;
    private readonly CombatBlackboard _board;
    private readonly Stat _restDuration = new(ArenaRules.OrdinaryRestSeconds);
    private readonly Stat _recovery = new(ArenaBossRules.RecoveryFraction);
    private readonly PlayerCombat _combat;
    private double _restLeft;
    private double _combatSeconds;
    private double _waveSeconds;
    private int _xpLeft;
    private bool Survival => Plan.Objective == ArenaObjective.Survival;
    private bool Hunt => Plan.Objective == ArenaObjective.Hunt;
    internal float TimeLeft => Phase == ArenaRunPhase.Combat && Survival
        ? (float)Math.Max(0, Plan.Duration - _waveSeconds) : 0;
    private bool Completed => Survival ? _waveSeconds >= Plan.Duration : Remaining == 0;

    // RunSession drains this with kill XP only after the lethal-frame check.
    internal int DrainExpiry()
    {
        if (Phase != ArenaRunPhase.Combat || !Survival || !Completed)
            return 0;
        int grant = _xpLeft;
        _xpLeft = 0;
        return grant;
    }

    internal int HuntTarget(int index)
    {
        if (Phase == ArenaRunPhase.Combat && Hunt)
            foreach (var row in Plan.Arrivals)
                if (row.Role == ArenaRole.Marked && index-- == 0)
                {
                    int id = EnemyId(row.Ordinal);
                    return !_score.HasKill(row.Ordinal) && _enemies.Registry.TryGet(id, out var agent) &&
                        agent.ArenaOrdinal == row.Ordinal && agent.IsAlive ? id : 0;
                }
        return 0;
    }

    private bool _begin;
    private readonly bool _bound;
    internal bool AtBoundary { get; private set; }
    internal double ElapsedSeconds => _score.ElapsedSeconds;
    internal double ExactCombatSeconds => _combatSeconds;

    // Future upper clamp relative to the CURRENT float clock. Even the
    // outer lower limit round(now + dt/2) advances by at most dt. It can
    // carry an existing lead forward, never add it a second time.
    internal static double ClockLead(double elapsed, float now, double horizon)
    {
        double end = elapsed + horizon;
        return Math.Max(0, elapsed - now + ClockMargin(end)) + end / (1 << 22);
    }

    private static double ClockMargin(double elapsed) => Math.Max(.0099, elapsed * .00099);

    // Absolute float deadlines and the double scoring clock are both saved.
    // Keep ordinary float additions bit-for-bit until drift approaches the
    // opening validator's 0.1% tolerance. Then follow the edge of that range
    // instead of skipping accumulated seconds or rebasing live deadlines.
    internal float NextTime(float now, float dt)
    {
        double elapsed = ElapsedSeconds + dt;
        double margin = ClockMargin(elapsed);
        float next = Math.Clamp(now + dt, (float)(elapsed - margin), (float)(elapsed + margin));
        // Older openings may already sit between the guard and the limit.
        return Math.Clamp(next, now + dt * .5f, now + dt * 1.5f);
    }

    internal ArenaFlow(ContentCatalog catalog, IRandom random, IDomainEvents events, EnemySystem enemies,
        PlayerCombat combat, LevelTracker progression, ArenaSnapshot? restore, LaneSystem lanes)
    {
        if (enemies.Registry.Capacity < ArenaRules.BodyLimit)
            throw new ArgumentException("Arena requires room for all Arena bands.");
        _composer = new ArenaComposer(catalog, random, events);
        Lanes = lanes;
        _spawns = new ArenaSpawns(enemies, events);
        _strike = new ArenaStrike(events);
        _safety = catalog.Mode(ArenaSnapshot.Mode).Balance.Effects;
        _strike.Reset();
        _events = events;
        _enemies = enemies;
        _combat = combat;
        _board = combat.Blackboard;
        _progression = progression;
        _profile = new ArenaXpProfile(catalog.Mode(ArenaSnapshot.Mode).Xp);
        _xp = new ArenaXpAllocation(catalog);
        enemies.PrepareArena(_composer.Bosses.Solo, _composer.Bosses.Duneclaw);
        if (restore is ArenaSnapshot opening)
        {
            _bound = true;
            if (opening.Phase == ArenaPhase.Rest)
            {
                _restLeft = opening.Applied.Value.RestSeconds;
                Recovered = opening.Recovered.Value;
                _board.IsResting = true;
                Phase = ArenaRunPhase.Rest;
            }
            _composer.Load(opening.Plan, Plan);
            if (!_composer.AcceptsKills(opening.Totals.Kills))
                throw new ArgumentException("Arena kill count disagrees with completed waves.");
            _score = new ArenaScore(Plan, opening);
            _combatSeconds = opening.Build.CombatSeconds ?? opening.Totals.Elapsed;
        }
        else
        {
            _score = new ArenaScore(Plan, 0);
            _composer.TryNext(Plan);
        }
    }

    internal ArenaWavePlan Plan { get; } = new();
    internal ArenaTotals Totals => _score.Totals;
    internal int Warnings => _spawns.Pending;
    internal LaneSystem Lanes { get; }
    internal ArenaExits Exits => _enemies.Arena.Exits;

    // Recheck the protected corridor, never reissue a warning or reset reaction.
    internal bool CorridorClear(RunState state, WorldSnapshot world) =>
        Exits.Protected && world.ClearApproach != null &&
        Exits.Clear(Exits.Walk, state, world, _spawns);

    internal void Protect(RunState state, WorldSnapshot world, bool groundAttack, bool lostBody)
    {
        if (Phase == ArenaRunPhase.Combat && !Completed)
            Exits.Protect(state, world, _spawns, _safety, groundAttack, lostBody: lostBody);
    }

    internal void ResolveImpacts(RunState state) => Exits.Resolve(state, Completed);

    internal void BeforeDecisions(RunState state, WorldSnapshot world, bool groundAttack)
    {
        if (Phase != ArenaRunPhase.Combat || Completed)
            return;
        Exits.Protect(state, world, _spawns, _safety, groundAttack, world.Dt);
        if (_enemies.Arena.LiveExplosives > 0)
            Exits.GuardContact(state);
    }

    internal ArenaExits.Result ReserveExit(RunState state, WorldSnapshot world, int wave, int ordinal,
        System.Numerics.Vector3 centre, ArenaPlan.Explosive effect)
    {
        if (Phase != ArenaRunPhase.Combat || wave != Plan.Wave || wave != _enemies.Arena.Wave ||
            Plan.BossCount != 0 || Plan.Objective == ArenaObjective.Hazard || Completed)
            return ArenaExits.Result.Inactive;
        return Exits.Reserve(state, world, _spawns, _safety, ordinal, centre, effect);
    }
    internal int Released => _spawns.Released;
    internal ArenaRunPhase Phase { get; private set; }
    internal bool Stopped => Phase == ArenaRunPhase.Stopped;
    internal float RestRemaining => (float)_restLeft;
    internal float CombatSeconds => (float)_combatSeconds;
    internal int Remaining { get; private set; }
    internal float BossHealth(int ordinal) => ordinal > 0 && ordinal <= Plan.BossCount && _enemies.Registry.TryGet(EnemyId(ordinal), out var agent) && agent.IsAlive ? agent.Health.Fraction : 0;
    internal float Recovered { get; private set; }
    internal bool Horizon => Phase == ArenaRunPhase.Recovery && Totals.Cleared == int.MaxValue;
    internal int EnemyId(int ordinal) => _spawns.EnemyId(ordinal);

    internal bool JournalDue => Phase == ArenaRunPhase.Combat && _score.JournalDue;
    internal ArenaSnapshot Journal(ArenaSnapshot opening) => _score.Journal(opening);

    internal void PresentRest()
    {
        _events.Publish(new ArenaRestStarted(Plan.Wave, RestRemaining));
        _preview = true;
    }

    private bool _preview;

    private void Preview(WorldSnapshot world)
    {
        if (!_preview || Stopped || world.SpawnPoints?.Count != 12)
            return;
        _preview = false;
        int seen = 0;
        foreach (var arrival in Plan.Arrivals)
        {
            if (Stopped)
                return;
            int sector = (int)arrival.Sector;
            if ((seen & (1 << sector)) != 0)
                continue;
            seen |= 1 << sector;
            var approach = ArenaApproach.None;
            foreach (var row in Plan.Arrivals)
                if (row.Sector == arrival.Sector)
                    approach |= row.Role != ArenaRole.Boss && ArenaRules.Ranged(_enemies.Enemy(row.Id))
                        ? ArenaApproach.Ranged : ArenaApproach.Melee;
            _events.Publish(new ArenaSectorPreview(arrival.Sector == ArenaSector.Centre
                ? System.Numerics.Vector3.Zero : world.SpawnPoints[sector * 3 + 1], approach));
        }
    }

    internal void Admit(bool restored = false)
    {
        if (Phase is ArenaRunPhase.Combat or ArenaRunPhase.Stopped)
            return;
        _waveSeconds = 0;
        _xpLeft = _profile.Budget(Plan.Wave, _progression.IsMaxLevel);
        _xp.Allocate(Plan.Arrivals, Plan.Objective, _xpLeft);
        _enemies.ResetArrivals(Plan.BossCount == 2);
        if (!restored)
            _score.Admit();
        _board.IsResting = false;
        Phase = ArenaRunPhase.Combat;
        Remaining = Plan.BossCount > 0 ? Plan.BossCount : Survival ? 0 : Hunt ? ArenaRules.HuntTargets(Plan.Wave) : Plan.Count;
        _begin = true;
        bool explosive = false;
        for (int i = 1; i <= Plan.Count && !explosive; i++)
            explosive = Plan.ModifierAt(i)?.Effect is ArenaPlan.Explosive;
        _events.Publish(new ArenaWaveStarted(Plan.Wave, Plan.Count, Plan.Cost, explosive));
    }

    internal void EnterFrame(WorldSnapshot world)
    {
        AtBoundary = false;
        if (Phase == ArenaRunPhase.Prepared)
            Admit();
        if (Stopped)
            return;
        _score.Advance(world.Dt, false);
        if (Phase != ArenaRunPhase.Combat)
            return;
        _enemies.Pair?.Observe(world);
        _combatSeconds += world.Dt;
        _waveSeconds += world.Dt;
        Exits.Advance(_waveSeconds);
        if (Plan.BossCount > 0)
            _enemies.ArenaSummonRoom = Plan.Cap - _spawns.Pending - Math.Clamp(world.HostileClaims, 0, Plan.Cap);

        // A missing physical body cannot keep attacking from its last known pose.
        // Leave genuine deaths available for this frame's drain, including cone hits
        // returned by Unity after the preceding motor pass.
        for (int ordinal = 1; ordinal <= _spawns.Count; ordinal++)
        {
            int id = EnemyId(ordinal);
            if (id > 0 && _enemies.Registry.TryGet(id, out var agent) && agent.IsAlive && !Present(world, id))
                _enemies.Despawn(id);
        }
    }

    // A due Unyielding death must see this step's positions, including any boundary crossing.
    internal void AdvanceLives(float dt, float now)
    {
        if (Phase == ArenaRunPhase.Combat && !Stopped)
            _enemies.Arena.Advance(dt, now, _enemies, _combat);
    }

    private static bool Present(WorldSnapshot world, int id)
    {
        for (int i = 0; i < world.EnemyCount; i++)
            if (world.Enemies[i].Id == id)
                return true;
        return false;
    }

    internal void Strike(WorldSnapshot world, RunState state, bool otherGroundAttack)
    {
        if (Phase == ArenaRunPhase.Combat && Plan.Objective == ArenaObjective.Hazard)
            _strike.Tick(_waveSeconds, world, state, otherGroundAttack);
    }

    internal void Resolve(ReadOnlySpan<EnemyDeath> deaths)
    {
        if (Phase != ArenaRunPhase.Combat)
            return;
        _score.AddEffectiveDamage(_enemies.DrainFriendlyDamage());
        _spawns.BindBrood();
        foreach (ref readonly var death in deaths)
        {
            if (death.Wave != Plan.Wave || !death.Binding.HasValue ||
                death.Id == 0 || death.Id != EnemyId(death.Ordinal) || death.IsSummon ||
                death.WasBoss != (death.Ordinal <= Plan.Count && Plan.Arrivals[death.Ordinal - 1].Role == ArenaRole.Boss) ||
                death.Source is not (DamageOwner.Friendly or DamageOwner.Pet) ||
                !_score.Kill(Plan.Wave, death.Ordinal))
                continue;
            int children = _spawns.ReserveBrood(death);
            // Hunt escorts and their children remain genuine kills, with no shares.
            if (!Hunt)
                _xp.BindChildren(death.Ordinal, children);
            int share = _xp.Share(death.Ordinal);
            _xpLeft -= share;
            _enemies.BankArenaKill(share);
            _score.RequireChildren(children);
            if (Hunt)
            {
                if (death.Ordinal <= Plan.Count && Plan.Arrivals[death.Ordinal - 1].Role == ArenaRole.Marked)
                    Remaining--;
            }
            else if (!Survival && (Plan.BossCount == 0 || death.WasBoss))
                Remaining += children - 1;
        }
    }

    // Only the living post-drain path can retire a wave. The director slot
    // belongs to recovery for this entire tick, even if a preview is ready.
    internal bool BeginRecovery()
    {
        if (Phase != ArenaRunPhase.Combat || !Completed)
            return false;
        _board.IsResting = true;
        Phase = ArenaRunPhase.Recovery;
        Exits.Clear();
        _strike.Reset();
        _spawns.Cancel();
        return true;
    }

    internal void Direct(WorldSnapshot world, PetSystem pets)
    {
        if (Stopped)
            return;
        if (Phase == ArenaRunPhase.Recovery)
        {
            // The rest checkpoint can carry a Wild Swap, but an attack leap still
            // belongs to the retired wave. Let it land without a victim first.
            if (pets?.LandingAttackPending == true)
                return;
            _score.Complete(_waveSeconds);
            var terms = Plan.Terms;
            _restDuration.Base = terms.RestSeconds;
            _recovery.Base = terms.HealFraction;
            Recovered = 0;
            if (_recovery.Value > 0)
                Recovered = _combat.Health.Heal(_combat.Health.MaxHp.Value * _recovery.Value);
            _events.Publish(new ArenaWaveCleared(Plan.Wave, Plan.Objective));
            if (Stopped)
                return;
            if (!_composer.TryNext(Plan, _score.Totals.Kills))
                return;
            _restLeft = _restDuration.Value;
            Phase = ArenaRunPhase.Rest;
            AtBoundary = true;
            PresentRest();
            Preview(world);
            return;
        }
        if (Phase == ArenaRunPhase.Rest)
        {
            Preview(world);
            if (Stopped)
                return;
            // Sum float snapshots in double. Allow a single float rounding
            // error at the deadline. Never run a second combat step for excess dt.
            _restLeft -= world.Dt;
            if (_restLeft > 1e-7)
                return;
            _restLeft = 0;
            Admit();
            AtBoundary = true;
            if (Stopped || _bound)
                return;
        }

        if (_begin)
        {
            _begin = false;
            _spawns.Begin(Plan, world, _waveSeconds);
            Exits.Advance(_waveSeconds);
            return;
        }

        for (int ordinal = 1; ordinal <= _spawns.Count; ordinal++)
        {
            int id = EnemyId(ordinal);
            if (id != 0 && !_score.HasKill(ordinal) &&
                (!_enemies.Registry.TryGet(id, out var agent) || !agent.IsAlive))
                _spawns.Repair(ordinal, id);
        }
        _spawns.Tick(world, _waveSeconds);
    }

    public void Dispose()
    {
        Phase = ArenaRunPhase.Stopped;
        Exits.Clear();
        _enemies.DrainXp();
        _enemies.DrainKills();
        _restLeft = 0;
        _strike.Reset();
        _spawns.Dispose();
    }
}
