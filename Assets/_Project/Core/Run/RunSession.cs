using System;
using System.Collections.Generic;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;

namespace Soulvail.Core.Run;

/// <summary>
/// The brain. Given where everything is, once a frame, it decides what the player does and says
/// so — through an intent for the body and events for everyone else. The only implementation of
/// <see cref="IRunSession"/>, and the one object Unity holds for the length of a run. See AR §3,
/// §4.1 and §7.
/// </summary>
/// <remarks>
/// <para>
/// Deliberately tiny in M0: a run is one character moving. Everything a run will grow — health,
/// targeting, weapons (M1), stages and a director (M2), levels and a tree (M3) — is composed in
/// here as it lands, and each addition is a field ticked from <see cref="Tick"/>, never a second
/// entry point. The port stays <c>Start</c> / <c>Tick</c> / <c>End</c> plus the facts M1 brings
/// (AR §6).
/// </para>
/// <para>
/// No <c>IClock</c>. Simulated time is the sum of each tick's <c>Dt</c>, which rides in on the
/// snapshot, so a clock here would be a second answer to "how much time has passed" — and the
/// wrong one, since it would keep running while the game is paused or backgrounded. AR §7's
/// sketch listed one; M0-10 built the class without it and §7 now says so. Wall-clock arrives
/// with M2-01, for persistence, which is a different question asked by different code.
/// </para>
/// <para>
/// Dependencies come in through the constructor and are never resolved from anywhere: no
/// statics, no locator, no <c>[Inject]</c> attributes in core. <c>RunInstaller</c> (M0-12) builds
/// this and <c>RunScope</c> owns its lifetime.
/// </para>
/// </remarks>
public sealed class RunSession : IRunSession, IPlayerCommands, IProgressionCommands
{
    private readonly ContentCatalog _catalog;
    private readonly IRandom _random;
    private readonly IDomainEvents _events;
    private readonly IIntentSink _intents;
    private readonly RunRecorder _recorder;
    private readonly int _enemyCapacity;
    private readonly int _deviceEnemyCap;
    private readonly int _projectileCapacity;
    private CampaignXpProfile _campaignXp;

    /// <summary>
    /// Where <c>EnemySystem.DrainDeaths</c> writes each tick's dead, for Rise to read.
    /// </summary>
    /// <remarks>
    /// <b>A field rather than a <c>stackalloc</c>, and that is the language rather than a
    /// preference</b> (M5-04b rule 12): <c>EnemyDeath</c> carries a <c>ContentId</c>, which carries a
    /// <see cref="string"/>, so it is not an unmanaged type and cannot be stack-allocated. Built once
    /// here at the same capacity the registry and the snapshot use — the drain refuses a span shorter
    /// than what is pending, and sizing both from one number is what makes that unreachable.
    /// <b>On the session rather than on <c>RunState</c></b>, because nothing reads it: it is scratch
    /// for one step of one tick, which is <see cref="_timed"/>'s reason exactly (AR §18.2).
    /// </remarks>
    private readonly EnemyDeath[] _deaths;

    /// <summary>
    /// What the install had met before this run (<c>RunConfig.ArchetypesAlreadyMet</c>), or null for
    /// nothing. Read once, on the death tick, by GD §14.1's third term (M6-09a rule 6).
    /// </summary>
    private IReadOnlyCollection<ContentId> _archetypesAlreadyMet;

    /// <summary>
    /// Where the death tick writes the archetypes this run met first, sized to the mode's roster at
    /// <c>Start</c> — so a returning player's death, which meets nothing new, allocates nothing, and
    /// any other allocates exactly the list the event carries.
    /// </summary>
    private ContentId[] _newArchetypeScratch = Array.Empty<ContentId>();

    // Stage runs always have a director, even with no roster. Arena owns its
    // director inside ArenaFlow and never constructs either stage component.
    private SpawnDirector _director;
    private bool _canEarnArena;

    /// <summary>
    /// The stage the run is in the middle of, and what ends it. Null for a mode whose content comes
    /// entirely from its spawn plan — there is nothing to compose, so there are no waves to pace.
    /// </summary>
    private StageFlow _flow;

    /// <summary>
    /// What a cast put on the player that has to come off again, and the clock it comes off on.
    /// </summary>
    /// <remarks>
    /// Here rather than on <c>RunState</c> because nothing reads it: it is ticked by this class and
    /// called back through <c>EffectRegistry.Remove</c>, and what a view wants to know about a timed
    /// grant arrives as <c>ShieldGranted</c> and <c>ShieldGrantExpired</c> rather than as a read
    /// (AR §18.2 — a twelfth scalar was the last thing that block gained, and this is not a
    /// thirteenth).
    /// </remarks>
    private TimedEffects _timed;
    private KillshotHandler _killshot;
    private WhirlwindHandler _whirlwind;
    private ShadeSystem _shades;
    private HawkSystem _hawk;

    private TrapSystem _traps;

    /// <summary>
    /// This run's simulated seconds, shared by handlers that need them. See
    /// <see cref="SimulatedClock"/> for why it exists at all rather than being a parameter.
    /// </summary>
    private SimulatedClock _clock;

    /// <summary>
    /// The ground a boss has made dangerous: the rings a slam has sent out and the cracks it has
    /// opened (M4-02).
    /// </summary>
    /// <remarks>
    /// <b>Here rather than on <c>RunState</c>, unlike <c>Zones</c>, because nothing reads them</b>
    /// (AR §18.2). A ring is a complete description the moment it leaves — <c>ShockwaveEmitted</c>
    /// carries the origin, the speed and the ceiling — and a crack is one too, so whatever draws
    /// either integrates its own animation off the event and never asks core where a hazard is this
    /// frame. A zone is the opposite and needs the two reads it has: it stands still and a decal
    /// has to be told where.
    /// </remarks>
    private ShockwaveSystem _shockwaves;

    private FissureSystem _fissures;

    private LaneSystem _lanes;

    /// <summary>Thorn walls (JG-20a); nobody opens one until Thornheart (JG-20b).</summary>
    private ThornSystem _thorns;
    private BindResolver _binds;

    /// <summary>
    /// What each boss fights with, by its id (JG-04c): <c>boss.warden</c> the Warden's slams,
    /// <c>boss.croaker</c> Old Croaker's hops.
    /// </summary>
    /// <remarks>
    /// <b>A map rather than a <c>switch</c> on a <see cref="ContentId"/></b>, because a switch would
    /// be content identity in code (AR §6), and a map is something <see cref="RequireAuthored"/> can
    /// ask before the run is announced. Built once for the session: each entry reads the hazards and
    /// the generator off this object when a boss stands up, so it always gets the live run's.
    /// </remarks>
    private readonly Dictionary<ContentId, Func<EnemyAgent, IEnemyBehaviour>> _bossBehaviours;

    /// <summary>
    /// A dash was in flight as of the previous tick. The edge <see cref="Tick"/> needs to know when
    /// to hand movement back to the stick — see the remarks there.
    /// </summary>
    /// <remarks>
    /// Here rather than on <c>PlayerCombat</c> because it is about the motor, and the motor is this
    /// object's to tick. <c>PlayerCombat</c> watches the other edge of the same dash, the one where
    /// the i-frames lapse, and the two are deliberately not the same moment.
    /// </remarks>
    private bool _wasCharging;

    /// <param name="catalog">Where the config's mode, class and every archetype it names are resolved.</param>
    /// <param name="random">
    /// The run's generator. Its <see cref="IRandom.Seed"/> is no longer what the state records —
    /// the config states that — but <see cref="Start"/> refuses a config that disagrees with it.
    /// </param>
    /// <param name="events">Where run lifecycle events go.</param>
    /// <param name="intents">Where each tick's <see cref="PlayerMoveIntent"/> is written.</param>
    /// <param name="recorder">
    /// What writes the run down at the two moments a resume can be built from (M2-14a). Injected
    /// rather than constructed here, and that is rule 12 rather than a preference: a recorder holds
    /// the wall clock, so a session that built its own would have to take an <see cref="IClock"/> —
    /// which is the one dependency <c>Soulvail.Core.Run</c> is asserted not to have (AR §18.2).
    /// </param>
    /// <param name="enemyCapacity">
    /// The most enemies a run may hold at once, for the <see cref="EnemySystem"/> each
    /// <see cref="Start"/> builds. It must be the number the <c>WorldSnapshot</c> was built with,
    /// which is why both come from one constant in <c>BootInstaller</c>: an enemy core knows about
    /// but the snapshot cannot carry is one core is blind to the position of.
    /// </param>
    /// <param name="deviceEnemyCap">
    /// The most enemies this device may have standing at once — GD §11.1's tier, not a difficulty
    /// number. It bounds GD §12.2's concurrency curve, so it decides how many bodies a stage is
    /// delivered in and therefore how much of its budget is spent on <em>quality</em> instead
    /// (GD §11.2, <see cref="WaveComposer"/>). A separate argument from
    /// <paramref name="enemyCapacity"/> and always smaller: that one is how many enemies the
    /// snapshot can carry, this one is how many the phone can draw.
    /// </param>
    /// <param name="projectileCapacity">
    /// The most shots that may be in the air at once, for the <see cref="ProjectileSystem"/> each
    /// <see cref="Start"/> builds. From <c>BootInstaller</c> beside the enemy cap, because it is the
    /// same kind of number — what this device is allowed to have happening at once — and
    /// deliberately not derived from the enemy cap: a shot outlives its shooter, so the two counts
    /// are not the same question.
    /// </param>
    /// <exception cref="ArgumentNullException">Any dependency is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="enemyCapacity"/>, <paramref name="deviceEnemyCap"/> or
    /// <paramref name="projectileCapacity"/> is not positive, or the cap exceeds the capacity — an
    /// arena allowed to hold more bodies than the snapshot can carry is an arena core would be blind
    /// to part of.
    /// </exception>
    /// <remarks>
    /// Guarded, where <see cref="RunState"/>'s constructor is not, and the difference is the
    /// boundary: this one is public and called from another assembly, so a null arrives from code
    /// core cannot see. Without the guards a missing <paramref name="intents"/> would surface a
    /// frame later as a <see cref="NullReferenceException"/> inside <see cref="Tick"/>, pointing
    /// at the tick rather than at the registration that forgot it. The capacity is checked here
    /// rather than at the first <see cref="Start"/>, so a mis-wired scope fails while it is being
    /// built rather than one scene later.
    /// </remarks>
    public RunSession(
        ContentCatalog catalog,
        IRandom random,
        IDomainEvents events,
        IIntentSink intents,
        RunRecorder recorder,
        int enemyCapacity,
        int deviceEnemyCap,
        int projectileCapacity)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _intents = intents ?? throw new ArgumentNullException(nameof(intents));
        _recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));

        if (enemyCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(enemyCapacity),
                enemyCapacity,
                "enemyCapacity must be greater than zero.");
        }

        if (deviceEnemyCap <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceEnemyCap),
                deviceEnemyCap,
                "deviceEnemyCap must be greater than zero. A device allowed no enemies is one "
                    + "every stage composes an empty arena for.");
        }

        if (deviceEnemyCap > enemyCapacity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceEnemyCap),
                deviceEnemyCap,
                $"deviceEnemyCap is {deviceEnemyCap} and enemyCapacity is {enemyCapacity}. A "
                    + "stage may not be allowed more bodies than the snapshot can carry back — "
                    + "the surplus would exist in core and be invisible to it.");
        }

        if (projectileCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(projectileCapacity),
                projectileCapacity,
                "projectileCapacity must be greater than zero. A run allowed no shots in the air "
                    + "is one whose Spitters fire in silence — Fire refuses every one of them and "
                    + "says nothing, which is exactly the failure a playtest cannot see.");
        }

        _enemyCapacity = enemyCapacity;
        _deviceEnemyCap = deviceEnemyCap;
        _projectileCapacity = projectileCapacity;

        // Once for the session rather than once per run: it is scratch, it holds nothing between
        // ticks, and a run boundary is not a reason to allocate an array of the same size again.
        _deaths = new EnemyDeath[enemyCapacity];

        // The Misc stream and no other, for every boss: a boss drawing from Spawn would make every later
        // stage of a seeded run depend on how long this fight took (ADR-0011).
        _bossBehaviours = new Dictionary<ContentId, Func<EnemyAgent, IEnemyBehaviour>>
        {
            [new ContentId("boss.duneclaw")] =
                agent => new DuneclawBehaviour(agent, new DuneclawStats()),
            [new ContentId("boss.shardback")] =
                agent => new ShardbackBehaviour(agent, new ShardbackStats()),
            [new ContentId("boss.hierophant")] =
                agent => new HierophantBehaviour(agent, new HierophantStats()),
            [new ContentId("boss.sundial_colossus")] =
                agent => new ColossusBehaviour(agent, new ColossusStats()),
            [new ContentId("boss.carrion_matriarch")] =
                agent => new MatriarchBehaviour(agent, new MatriarchStats(), new ContentId("enemy.vulture")),
            [new ContentId("boss.buried_king")] =
                agent => new BuriedKingBehaviour(agent),
            [new ContentId("boss.warden")] =
                agent => new WardenBehaviour(agent, _shockwaves, _fissures, _random.Misc),
            [new ContentId("boss.croaker")] =
                agent => new CroakerBehaviour(agent, _shockwaves, _fissures, _lanes, _random.Misc),
            [new ContentId("boss.mother_pitcher")] =
                agent => new MotherPitcherBehaviour(
                    agent, State.Projectiles, _random.Misc,
                    new ContentId("enemy.pitcher_bud"), new ContentId("enemy.frog")),
            [new ContentId("boss.mossguard_warlord")] =
                agent => new WarlordBehaviour(
                    agent, State.Projectiles, _random.Misc, new ContentId("enemy.mossguard")),
            [new ContentId("boss.thornheart")] =
                agent => new ThornheartBehaviour(
                    agent, _thorns, _random.Misc,
                    new ContentId("enemy.thorn_pod"), new ContentId("enemy.rootling")),
            [new ContentId("boss.gravemaw")] =
                agent => new GravemawBehaviour(
                    agent, new GravemawStats(), _random.Misc, State.Motor, _shockwaves, new ContentId("enemy.frog")),
            [new ContentId("boss.apex")] =
                agent => new ApexBehaviour(agent, new ApexStats(), _random.Misc, _lanes),
        };
    }

    /// <summary>Include physics hits reported after the last tick in the paused quote and boss journal.</summary>
    public void ResolveArenaPause()
    {
        if (_inArenaTick || !IsRunning || State.ArenaPhase != ArenaRunPhase.Combat ||
            State.Combat.IsDead || OpeningRecorder?.Waiting == true)
            return;
        int count = State.Enemies.DrainDeaths(_deaths);
        State.Arena.Resolve(_deaths.AsSpan(0, count));
        Array.Clear(_deaths, 0, count);
        State.EnemiesLeft = State.Arena.Remaining;
    }

    /// <summary>Only the explicit confirmation command can finish a living attempt.</summary>
    public bool FinishArena(bool confirmed, bool paused)
    {
        if (_inArenaTick || !confirmed || !IsRunning || State.Arena == null || State.Combat.IsDead ||
            State.ArenaRecorder?.Waiting == true || State.ArenaOutcome != ArenaOutcome.None ||
            !(State.ArenaPhase == ArenaRunPhase.Rest || paused && State.ArenaPhase == ArenaRunPhase.Combat))
            return false;
        ResolveArenaPause();
        State.ArenaOutcome = ArenaOutcome.Finish;
        End();
        return true;
    }

    public bool IsRunning { get; private set; }

    public ArenaRecorder OpeningRecorder => State?.ArenaRecorder;

    /// <summary>Full precision for short presentation intervals spanning recovery and rest.</summary>
    public double ArenaElapsedSeconds => State?.Arena?.ElapsedSeconds ?? 0;

    /// <inheritdoc />
    public RunState State { get; private set; }

    // EnemyDied is synchronous. The appointed body is still registered with zero HP, even
    // when the player also dies this tick. Neither an arrival nor a despawn is evidence.
    public bool IsArenaUnlockKill(in EnemyDied death, int? testStartSeed)
    {
        return IsRunning && _canEarnArena && State.StageIndex == ArenaAccess.BossStage &&
            State.Seed != testStartSeed && _director.BossEnemyId != 0 && death.Id == _director.BossEnemyId &&
            State.Enemies.Registry.TryGet(death.Id, out EnemyAgent body) && !body.IsAlive &&
            body.Spec.Id == death.SpecId && death.SpecId == ArenaAccess.CroakerBody;
    }

    public Vector3 HawkPosition => _hawk?.Position ?? default;

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="config"/> is null.</exception>
    /// <exception cref="InvalidOperationException">A run is already running.</exception>
    /// <exception cref="KeyNotFoundException">
    /// The catalog holds no mode or class with the config's ids, or the plan or the mode's roster
    /// names an archetype nobody authored.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The config's seed disagrees with the generator this session was built with.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The mode has no stage <c>config.StageIndex</c>.
    /// </exception>
    /// <remarks>
    /// The order is the contract, and the first half of it is new in M2-02: resolve the mode,
    /// resolve the class, check the seed, check the stage, resolve every archetype the run could
    /// possibly need — and only then build the state, publish <c>RunStarted</c>, flip
    /// <see cref="IsRunning"/> and spawn. Everything from <c>RunStarted</c> onwards is unchanged
    /// and is asserted by a test (AR §18.1).
    /// </remarks>
    public void Start(RunConfig config)
    {
        if (config is null)
        {
            throw new ArgumentNullException(nameof(config));
        }

        if (IsRunning)
        {
            throw new InvalidOperationException(
                "A run is already running. End it before starting another.");
        }

        // Everything below this line and above `new RunState` is validation, and the whole block
        // runs before a single thing is assigned or announced (ledger row 3). An unauthored mode,
        // class or archetype therefore leaves the session exactly as it was: not running, no
        // event published, nothing standing, and whatever State the previous run left still
        // readable. Until M2-02 the plan was spawned *after* RunStarted and after IsRunning
        // flipped, so a stranger mid-plan threw with the run announced and half an arena alive —
        // inert while only RunScope authored a plan, and mode data is the first thing that can.
        ModeSpec mode = _catalog.Mode(config.ModeId);
        if (!config.ArenaCombat)
            mode.RequireStages();
        else if (mode.UsesStages)
            throw new InvalidOperationException("Expected Arena progression.");

        CharacterSpec character = _catalog.Character(config.CharacterId);

        // One truth, checked at the one place both are visible. The config states the seed and the
        // generator was built from one, so the only way they can differ is a composition mistake —
        // and the symptom of letting it through would be a run whose recorded seed does not replay
        // it, which is the one number a bug report is worth having. Core does not reseed the
        // generator to make them agree: that would be an IRandom.Reseed, widening a port ahead of
        // its caller (AR §6), and it is half of what restoring stream state rides on — M2-13a
        // weighs it with ledger row 1.
        if (config.Seed != _random.Seed)
        {
            throw new ArgumentException(
                $"config.Seed is {config.Seed} but the run's generator was seeded with "
                    + $"{_random.Seed}. A run has one seed; the composition root builds the "
                    + "generator and states the same number here.",
                nameof(config));
        }

        // Asked of the mode, because whether stage 6 exists is the mode's question — an endless
        // Descent has every stage from 1, a finite mode does not. RunConfig already refused a
        // stage below 1 without needing to see a mode.
        if (mode.UsesStages && !mode.HasStage(config.StageIndex))
        {
            throw new ArgumentOutOfRangeException(
                nameof(config),
                config.StageIndex,
                $"'{mode.Id}' has no stage {config.StageIndex}. It runs from "
                    + $"{mode.StartingStage} to "
                    + (mode.IsEndless ? "endless." : $"{mode.FinalStage}."));
        }

        // The third question of the same shape as the two above, and the last one this method can
        // ask before it starts building: the config states a seed and a depth, the snapshot states
        // the ones it was written at, and a resume is only a resume if they are the same run. A
        // mismatch is a composition mistake — the Menu handing over one run's snapshot with another
        // run's seed — and letting it through would put the streams on the right sequence at the
        // wrong position, or replay a stage at a depth it was never composed for. Neither has a
        // symptom that points here.
        //
        // After the content checks and before anything is built, so an unauthored mode named by an
        // old save still fails with the catalog's diagnostic rather than with this one: the
        // question "does this build still ship that mode" comes before "do these two agree".
        if (config.Restore is RunSnapshot restore)
        {
            if (restore.CharacterId != config.CharacterId)
                throw new ArgumentException("The checkpoint belongs to a different hero.", nameof(config));

            if (restore.ModeId != config.ModeId)
            {
                throw new ArgumentException(
                    $"Cannot restore '{restore.ModeId}' into mode '{config.ModeId}'.", nameof(config));
            }

            if (restore.Seed != config.Seed)
            {
                throw new ArgumentException(
                    $"config.Restore was written for seed {restore.Seed} but this config states "
                        + $"{config.Seed}. A resumed run continues one run, and the snapshot's "
                        + "seed is the one the generator must have been built from.",
                    nameof(config));
            }

            if (restore.StageIndex != config.StageIndex)
            {
                throw new ArgumentException(
                    $"config.Restore resumes at stage {restore.StageIndex} but this config starts "
                        + $"at {config.StageIndex}. The saved depth is the depth a resumed run "
                        + "begins at; nothing may start it somewhere else.",
                    nameof(config));
            }
        }

        RequireAuthored(config.SpawnPlan, mode);

        // The class's tree, resolved and cross-checked here rather than at the moment a player is
        // offered a node (M3-03 rule 1). TreeRules asks everything a spec constructor could not:
        // that every id in the tree is a skill somebody authored, that a keystone ends its branch
        // alone, and that an upgrade's parent sits below it in the same branch. All three are
        // author-time mistakes, so all three belong in this block — reported with nothing announced
        // and nothing standing, rather than as a crash in a run (ledger row 3, AR §18.1).
        //
        // **Null is the ordinary answer until M3-12** (rule 10): TryGetTreeFor is false for every
        // class this build ships, and `_flow` below is the precedent for a run holding null where
        // there is nothing to compose. What is deliberately *not* here is the effect sweep — that
        // needs the registry, which cannot exist before the live objects it addresses, so it runs
        // further down where the SkillTree itself is built. Still before RunStarted, which is what
        // the rule actually asks for.
        TreeRules treeRules = null;

        if (_catalog.TryGetTreeFor(config.CharacterId, out SkillTreeSpec treeSpec))
        {
            treeRules = new TreeRules(treeSpec, _catalog);
        }

        // The last of the validation that can be asked before the run's objects exist, and it is
        // here for ledger row 3's reason rather than for tidiness: WaveComposer refuses a mode that
        // introduces nothing at or before this stage,
        // and composing after RunStarted would strand exactly the announcement that row exists to
        // stop being stranded. Held in locals until the run is built, so a throw below still
        // leaves this session's own fields as the previous run left them.
        //
        // A composition that succeeds and a Start that then fails would leave the Spawn stream
        // advanced. That is accepted: the run it was drawn for does not exist, and the alternative
        // — duplicating the composer's eligibility rule here so the real call can happen later —
        // is two copies of one rule, which is how they come to disagree.
        // **Before the composition below, and this line is the whole of M2-14a rule 5.** The
        // opening snapshot has to describe the streams as they stood *before* anything drew for the
        // stage it names, because a resume restores this position and composes that same stage from
        // it — a position read after the composition would deal the resumed run a different opening
        // stage under the same number, which is ledger row 1's bug with the numbers swapped.
        //
        // It is read here and announced much further down rather than both at once, because those
        // are two different moments and cannot be made one: the composition sits inside this
        // validation block so that an ineligible mode throws with nothing announced (ledger row 3,
        // AR §18.1), while a snapshot must not be announced before the run it belongs to is. The
        // gap between the two is exactly the composition the snapshot must not include.
        if (config.ArenaRestore is ArenaSnapshot saved)
            ArenaRecorder.Validate(saved, _catalog);

        RandomState opening = _random.Capture();

        // **GD §13.4's Ordeals, one set per run, unconditionally** (M6-06a rule 5) — the wallet's
        // bargain: a mode that schedules none holds a set that is always empty rather than no set,
        // so StageFlow takes it as a required argument and a mis-wired run cannot reach stage 25 and
        // be dealt nothing in silence.
        //
        // **Built and restored above the opening composition, and that is M6-06b's one ordering**
        // (rule 3). Swarm changes what a stage is made of and the line below composes the stage a
        // run opens on — so a set restored after it, as M6-06a placed it when nothing read a dial,
        // would give a resumed stage-35 run its first stage without Swarm and every later one with
        // it. Silent, for the wallet's reason: an OrdealApplied raised here would reach a HUD that
        // has not subscribed yet, and a resume is not news. It reads the mode and nothing the run
        // builds, so nothing below has to exist first; an id the pool no longer holds is dropped
        // rather than refused, and a v4 save written before M6-06a carries none (M6-06a rule 7).
        var ordeals = new Ordeals(mode, _events);

        if (config.Restore is RunSnapshot dealt)
        {
            ordeals.Restore(dealt.OrdealIds);
        }

        WavePlan plan = null;
        WaveComposer composer = null;

        // An empty roster is legal (M2-02): a mode whose content comes entirely from its spawn
        // plan has nothing to schedule, so it is not composed at all rather than composed into
        // nothing — which is what WaveComposer refuses, loudly and correctly.
        if (mode.UsesStages && mode.Roster.Count > 0)
        {
            // Sized once for the whole run, at the wave curve's ceiling by the mode's roster
            // length, because M2-10 recomposes into this same object at every stage boundary and a
            // transition is the worst moment in a run to allocate (WavePlan's own reasoning).
            plan = new WavePlan(mode.Scaling.Waves.Max, mode.Roster.Count);

            composer = new WaveComposer(_catalog, new ThreatBudget(mode.Scaling, _deviceEnemyCap));

            // The first thing in a run to consume the Spawn stream, and it draws from that one and
            // no other (ADR-0011).
            composer.Compose(config.StageIndex, mode, plan, _random.Spawn, ordeals);
        }

        int seed = config.Seed;

        // +Z, because a run begins with the camera behind the character and nothing yet to aim
        // at. The first stick input turns them within a frame or two at 720°/s.
        var motor = new PlayerMotor(character.Movement, Vector3.UnitZ);

        // The same capacity the registry and the snapshot use, from the same constant, because the
        // candidate buffer it preallocates has to be able to hold every enemy the run may spawn.
        // It gets the intent sink because a damage frame is a question for the body, and the
        // question has to leave on the tick that produced it rather than be relayed through here.
        var combat = new PlayerCombat(character, _events, _intents, _enemyCapacity, motor.Speed);

        // Built before the census below, because the factory it is closed over runs the moment a
        // boss stands up on the director's first tick of a boss stage. One pair per run, like every
        // live object here: a second Start must not inherit the first run's rings.
        _shockwaves = new ShockwaveSystem(_events);
        _fissures = new FissureSystem(_events);
        _lanes = new LaneSystem(_events);
        _thorns = new ThornSystem(_events);

        // One per run, like the two above: a second Start must not inherit the first run's level.
        // The curve comes off the mode rather than off the character or a constant here, because
        // levelling pace is the mode's statement about itself (GD §4.5) — the same argument that
        // put the difficulty curves there in M2-03. It is built at level 1 and a resumed run is put
        // back where it was in the restore block below, before RunStarted.
        var progression = new LevelTracker(mode.Xp, _events);

        // After the objects exist and before RunStarted, which is the whole of M3-05's placement
        // rule: the address table holds this run's live stats, so it cannot be built before them,
        // and the tree that will read the registry (M3-03) validates every effect it holds at
        // Start — so an unregistered primitive has to be reportable before the run is announced.
        //
        // One Register line per primitive, and that is the entire cost of adding the eleventh
        // (ADR-0009). M3-03's tree below is the first thing in a live run to call Apply — until it
        // existed this was a table that was built, filled and never read.
        var playerStats = new PlayerStats(combat, motor, progression);
        var effects = new EffectRegistry();

        // **GD §10's meter, one per run and never null** (M6-04). A second Start must not inherit
        // the first run's corruption — it is the one number in the game that only goes up, so a
        // stale one would open a new run at somebody else's Claiming.
        //
        // **It is built here rather than beside the wallet three blocks down, because the census
        // needs it and the address table is what it needs first** (rule 4). The meter puts modifiers
        // on four of `playerStats`' addresses, so it cannot exist before that table; `EnemySystem`
        // reads `EnemySpeedBonus` at every spawn, so it cannot exist before this. That is the whole
        // of why the census moved below this line and nothing else about the order changed — nothing
        // between the old position and the new one touches `enemies`.
        //
        // It takes the blackboard as well as the combat object, which is `SkillRunner`'s and
        // `ZoneSystem`'s shape: borrowed, not owned, one writer and many readers (ADR-0005). This is
        // the writer of the ninth field, and the last one that had none.
        //
        // **And the run's Ordeals, for Hunger** (M6-06b rule 5): optional on the constructor and
        // never absent here, which `OrdealEffectsTests.Run_TheSetReachesAllThree` asserts.
        //
        // **And the class's relationship with the Veil** (M6-07c rule 6), which the meter, the shop
        // and — through the meter — the runner all read; `ClassVeilrotTests.Run_TheBlockReachesAllThree`
        // asserts the three. A Gravecaller's 15 is applied inside this constructor, silently, which is
        // why RunStarted is what the HUD's meter seeds from.
        //
        // **And whether the mode has the meter at all** (RS-05a rule 2): off, it reads zero for the
        // whole run, and the restore below leaves it there.
        var veilrot = new Veilrot(
            playerStats, combat, combat.Blackboard, _events, ordeals, character.Veilrot, mode.HasVeilrot);

        // One per run, not one per session: End leaves the finished registry readable and a second
        // Start must not inherit the first run's enemies, ids or free list. It takes the run's
        // generator because respawning draws a position (M1-19) — from the Spawn stream and no
        // other, which is the system's own rule to keep rather than this class's to enforce.
        //
        // The scaling is built here and handed straight in, and nothing else in the run holds one:
        // the curves belong to the mode, the mode is resolved above, and the only thing that ever
        // applies them is a spawn. A run's depth starts at the config's stage — a fresh run reads
        // it from the mode's StartingStage, a resumed one from the save (M2-14b) — and M2-10 moves
        // it at each boundary.
        _campaignXp = mode.CampaignXp;
        var enemies = new EnemySystem(
            _catalog,
            _events,
            _random,
            new DepthScaling(mode.Scaling),
            _enemyCapacity,
            // **What a boss fights with, decided once per run in the one place that holds the
            // hazards, the generator and the census at the same time** (M4-02). A factory rather
            // than an instance because a behaviour holds the agent it drives and the agent does
            // not exist until SpawnBoss has made one — EnemySystem._bossInner argues that at
            // length.
            //
            // **Looked up by the boss's id in _bossBehaviours** (JG-04c). The indexer cannot miss:
            // RequireAuthored refuses a run whose roster names a boss with no entry, before
            // anything has been announced.
            (agent, boss) => _bossBehaviours[boss.Id](agent),
            // **GD §10.2's 25 row, read at every spawn rather than pushed at the crossing**
            // (M6-04 rule 4). Optional on the constructor and never absent here: a run without a
            // meter is a fixture, and every run this class starts has one.
            veilrot,
            usesCampaignBossXp: _campaignXp is not null)
        {
            Depth = config.StageIndex,
        };

        // Built after the census and stats: binds share projectile lifetime and resolve after hits.
        _binds = new BindResolver(enemies, playerStats, combat.Blackboard, _events, _intents, _projectileCapacity);
        var projectiles = new ProjectileSystem(_events, _projectileCapacity, _binds);
        enemies.BindAttacks(projectiles, _shockwaves, _fissures, _lanes, _thorns);

        // **What a Wight is born with, this run** (M5-06a rules 1 and 4). Built here rather than
        // inside MinionSystem because two things need the same instance: the army, which re-bases
        // every body it hands out from it, and the handler below, which is where CH §3.2's Legion
        // nodes land. Two recipes would be a node moving numbers no body reads.
        //
        // Null exactly where the army is null — the class has no MinionSpec — and the spec itself is
        // untouched, so two runs of the Gravecaller hold two recipes with independent stacks.
        MinionRecipe minionRecipe = character.Minions is null
            ? null
            : new MinionRecipe(character.Minions);

        PetSystem pets = character.Pet is null ? null
            : new PetSystem(character.Pet, character.Boar, _events, _intents);
        combat.AttachPets(pets);
        if (config.ArenaRestore is ArenaSnapshot source)
        {
            var position = source.Build.Position;
            motor.RestoreMotion(source.Build.Facing, source.Build.Velocity);
            pets?.PlaceBeside(new Vector3(position.X, 0, position.Y), motor.Facing,
                source.Build.SimulatedTime ?? source.Totals.Elapsed);
        }
        else
            pets?.PlaceBeside(Vector3.Zero, motor.Facing, 0f);

        // The second block is null for every class but the Gravecaller, and **null is a real answer
        // rather than a missing dependency** (rule 5): a ModifyStat aimed at Minions on a class that
        // raises none is refused by the handler, naming the class, and refused earlier still by the
        // sweep below — which exists because EffectRegistry.CanApply keys on an effect's *type* and
        // a target is a field on one.
        effects.Register<ModifyStat>(new ModifyStatHandler(
            playerStats,
            minionRecipe is null ? null : new MinionRecipeStats(minionRecipe),
            pets));

        // One per run like everything above, and the clock with them: a second Start must not
        // inherit the first run's held effects, and a clock that carried the last run's seconds
        // would expire the first grant of this one on the tick it was cast. The clock is written
        // once a tick beside State.Time and read by the handler, because IEffectHandler<T>.Apply is
        // handed no clock and widening that signature would change every handler in the game
        // (M3-11a-ii, correction 2).
        _clock = new SimulatedClock
        {
            Now = config.ArenaRestore?.Build.SimulatedTime ?? config.ArenaRestore?.Totals.Elapsed ?? 0
        };
        _timed = new TimedEffects(effects);
        var status = new StatusBoard();
        if (combat.Dervish != null)
        {
            combat.Dervish.InPassage = plan is not null;
            var cast = new DervishCast(combat, enemies, _clock, _events);
            combat.Dervish.Cast = cast;
            effects.Register<ThousandCuts>(cast);
            effects.Register<ThousandCutsUpgrade>(cast.Cuts);
            effects.Register<FanOfBlades>(cast);
            effects.Register<FanOfBladesUpgrade>(cast);
            effects.Register<DancingBlades>(cast);
            effects.Register<DancingBladesUpgrade>(combat.Dervish.Orbit);
            effects.Register<Crosswind>(cast);
            effects.Register<CrosswindUpgrade>(cast);
        }
        if (character.Weapon.Kind == WeaponKind.ReturningAxe)
        {
            combat.AxeMaster = new AxeMasterCombat(character, combat, playerStats, enemies, effects,
                _clock, _timed, status, _events, _intents)
            {
                InPassage = plan is not null,
            };
        }

        effects.Register<GrantShield>(
            new GrantShieldHandler(combat.Health, _timed, _clock, _events));

        // And one per run again, with the same clock. It heals the player's Health and reads the
        // player's position off the blackboard PlayerCombat fills — borrowed, not owned, one writer
        // and many readers (ADR-0005), and this is its second reader after the runner.
        //
        // Here rather than on this class like _timed because something *does* read it: an overlay and
        // M3-11c's decal ask how many zones are standing and where, so it hangs off RunState behind
        // two narrow reads (AR §18.2).
        //
        // **And it burns with this run's enemies and this run's player** (M6-07b rule 2): a Blink's
        // fire pool reaches the registry, and a pool that kills a Bloater sets off a blast that has
        // to know whom to catch. Wired for every class, because the pair is what a burn needs and
        // not what a class has — a run without a Blink simply never places one.
        var zones = new ZoneSystem(combat.Health, combat.Blackboard, _events, enemies, combat);
        _traps = new TrapSystem(enemies, combat, _events);
        effects.Register<PlaceSnare>(new PlaceSnareHandler(_traps, _clock, playerStats, combat.Blackboard));
        _killshot = new KillshotHandler(enemies, combat, motor, playerStats, _clock, _events);
        effects.Register<Killshot>(_killshot);

        // The promise TimedEffects was built to keep, called in one task later: a new primitive is one
        // file and one Register line, with nothing in the clock, the registry or Tick changing to
        // admit it — and this one needs *less* than a grant, because a zone is never held (rule 9).
        effects.Register<SpawnHealZone>(new SpawnHealZoneHandler(zones, _clock));

        // **Its mirror, and unconditional for the same reason the system above burns for every
        // run** (M6-08 rule 5): a burn needs the zones and nothing class-specific, so CH §5.4 can
        // lend the Emberwright's Ash and Arcana to any class. RaiseMinions below is the opposite call.
        effects.Register<SpawnBurnZone>(new SpawnBurnZoneHandler(zones, _clock));
        effects.Register<RainOfArrows>(new RainOfArrowsHandler(zones, _clock, enemies, playerStats, combat.Blackboard, _events));
        effects.Register<RicochetShot>(new RicochetShotHandler(projectiles, enemies, playerStats, combat.Blackboard, character, _clock));
        _whirlwind = new WhirlwindHandler(projectiles, combat, motor, playerStats, character, _clock, _events);
        effects.Register<Whirlwind>(_whirlwind);
        var stormRun = new StormRunHandler(combat, playerStats, _timed, _clock, _events);
        effects.Register<StormRun>(stormRun);
        combat.AttachStormRun(stormRun);
        effects.Register<BindingShot>(new BindingShotHandler(projectiles, enemies, playerStats, combat.Blackboard, character, _clock));
        effects.Register<Pounce>(new PounceHandler(pets, enemies, combat, _clock));
        effects.Register<Challenge>(new ChallengeHandler(pets, enemies, _clock));
        effects.Register<Maul>(new MaulHandler(pets, enemies, combat, _clock));
        effects.Register<ApexForm>(new ApexFormHandler(pets, _clock, enemies));
        effects.Register<DeepBond>(new DeepBondHandler(pets));
        effects.Register<SharedBlood>(new SharedBloodHandler(pets));
        effects.Register<LastStand>(new LastStandHandler(pets));
        effects.Register<Howl>(new HowlHandler(pets, playerStats, _clock));
        effects.Register<Frenzy>(new FrenzyHandler(pets, playerStats, _clock));
        _hawk = new HawkSystem(_events, playerStats);
        effects.Register<CallHawk>(new CallHawkHandler(_hawk, _clock));

        // One per run like everything above: a second Start must not inherit the first run's
        // decoys or its ids. It takes no clock and no effect handler, because nothing casts a
        // decoy — a Shroudstep drops one on the start edge of a dash, and that is its only door
        // (M5-03 rule 6). Beside the zones because it is the other thing standing on the floor,
        // and on RunState for the reason the zones are there: something outside core will want to
        // know, and M5-05's view is that something.
        var lures = new LureSystem(_events);
        _shades = new ShadeSystem(projectiles, lures, playerStats, character, _events);
        combat.AttachShades(_shades);
        effects.Register<MirrorImage>(new MirrorImageHandler(_shades, projectiles, enemies, playerStats,
            combat.Blackboard, character, _clock));
        effects.Register<Crossfire>(new CrossfireHandler(_shades, projectiles, enemies, playerStats,
            combat.Blackboard, character, _clock));
        effects.Register<HallOfMirrors>(new HallOfMirrorsHandler(_shades, projectiles, enemies, playerStats,
            combat.Blackboard, character, _clock, _events));

        // **Only for a class that raises the dead, which is the Gravecaller and nothing else**
        // (M5-04a rule 1, M5-04b rule 10). A run with no MinionSpec holds no system, so an Oathbound
        // run ingests nothing, ticks nothing and is byte-identical to the run it was before this
        // task — the same shape as the tree and the level-up flow two blocks down, and for the same
        // reason: a feature a class does not have is absent rather than empty.
        //
        // One per run like everything above: a second Start must not inherit the first run's army or
        // its ids. It takes the events and the intent sink because a Wight is announced like a body
        // and walks like one; it takes no clock, because a raise is stamped with the RunState.Time
        // its caller was holding (M5-04b's Rise is that caller).
        MinionSystem minions = character.Minions is null
            ? null
            : new MinionSystem(character.Minions, minionRecipe, _events, _intents);

        // **CH §4.2's Exhume, registered in exactly the runs that can raise** (M5-06a rules 10, 11).
        // Conditional where the five primitives above are unconditional, and that asymmetry is the
        // whole of why this one needs no bespoke refusal: a verb is a *type*, so SkillTree's
        // constructor sweep already asks CanApply of it and refuses a tree carrying one on a class
        // with no army — before RunStarted, naming the node. A target is a *field* on a registered
        // type, which is invisible to that sweep, which is why the Minions check below had to be
        // written by hand.
        //
        // It takes the blackboard rather than a position per cast, which is SpawnHealZoneHandler's
        // shape: Apply is handed no position and no time, and the blackboard carries this frame's
        // feet. One per run like everything above.
        if (minions is not null)
        {
            effects.Register<RaiseMinions>(
                new RaiseMinionsHandler(minions, combat.Blackboard, _clock));
        }

        // **CH §3.2's Rise, null in exactly the runs the army is null in** (M5-04b rule 10). Beside
        // the system rather than inside it, because raising a Wight and being one are two different
        // jobs: MinionSystem owns bodies and knows nothing about kills, and this owns a chance and
        // knows nothing about walking.
        //
        // **The Drops stream and no other** (rule 1, ADR-0011). It is "a kill produced something",
        // it is what GD §14's loot will draw from when it exists, and **nothing draws from it
        // today** — so Rise costs no sixth stream, no RandomState field and no RunSnapshot v4, and
        // every seeded run that has ever been played replays identically. Read here rather than held
        // by the passive, so the one object that owns the run's randomness stays the one that hands
        // it out — SpawnDirector.Tick's shape.
        RisePassive rise = minions is null
            ? null
            : new RisePassive(character.Minions, minions, _random.Drops);

        // **Above the tree rather than below it, which is the one thing this block's order now
        // insists on** (M3-12b rule 10). The runner used to be built after the tree because nothing
        // needed it sooner; ModifySkillCooldownHandler holds it, and SkillTree's constructor asks
        // CanApply of every effect the tree carries — so a tree holding a cooldown node would refuse
        // the run for an unregistered primitive if this stayed where it was. Nothing here depends on
        // the tree: the runner takes the registry, the blackboard and the events, and the capacity
        // check below reads a const.
        //
        // One per run like everything above: a second Start must not inherit the first run's
        // cooldowns, and a runner that outlived a run would be casting a dead player's skills. The
        // blackboard is PlayerCombat's and is borrowed rather than owned — one writer, many readers
        // (ADR-0005), and this is the first reader that decides something with it.
        //
        // The meter goes in too, for CH §3.3's cast bought through a cooldown (M6-07c rule 7). Every
        // runner gets it; InstantCastCost is 0 for a class that cannot buy one.
        var skills = new SkillRunner(effects, combat.Blackboard, _events, veilrot);

        if (treeRules is not null && combat.Volley is not null)
        {
            foreach (SkillSpec candidate in _catalog.Skills)
            {
                if (candidate.Kind != SkillKind.Passive || !treeRules.TryLocate(candidate.Id, out _, out _))
                {
                    continue;
                }

                foreach (IEffect effect in candidate.Effects)
                {
                    if (effect is ModifyStat modify && modify.Target == StatTarget.Player && modify.Stat == PlayerStat.VolleyEvery)
                    {
                        skills.RegisterVolley(candidate.Id, combat.Volley);
                        break;
                    }
                }
            }
        }

        // The two primitives a PlayerStat cannot express, registered beside ModifyStatHandler and
        // before RunStarted like every one before them (M3-12b rule 10) — so SkillTree's CanApply
        // sweep finds them and a tree authored against either is accepted at the run's opening
        // rather than refused at a pick.
        //
        // The cooldown handler subscribes to the runner's arrivals in its own constructor, which is
        // the whole of its coupling and the reason it is built on this line rather than three above:
        // a modifier for a skill the player has not taken yet is held until SkillRunner.Add makes
        // the Stat it belongs on.
        effects.Register<ModifySkillCooldown>(new ModifySkillCooldownHandler(skills));

        // And the swing that shoves, which needs only the player it changes. It lifts
        // PlayerCombat.SwingKnockback off a base of zero — nothing shoves until a node is taken, and
        // no tree in this build carries one until M3-12c.
        effects.Register<KnockbackOnSwing>(new KnockbackOnSwingHandler(combat));

        // The other half of the tree's validation, and the reason it is down here rather than up in
        // the block with TreeRules: the constructor asks CanApply of every take and cast effect in
        // the tree, and the registry it asks cannot exist before the live objects its handlers
        // address. Still before RunStarted and before anything is assigned to State, which is what
        // rule 4 asks for — a node whose primitive nobody registered refuses the run rather than
        // throwing part way through a Take.
        //
        // The one cost of the split is that a bad effect is reported after the opening composition
        // has drawn, so the Spawn stream is left advanced — which is the trade the composition
        // comment above already accepts, and for its reason: the run it was drawn for does not
        // exist.
        SkillTree tree = treeRules is null
            ? null
            : new SkillTree(treeRules, effects, _events);

        tree?.SyncLevel(progression.Level);

        // **A tree that would not fit the runner refuses the run** (M3-06 rule 5, and the owner's
        // ruling at M3-06). The alternative was letting SkillRunner.Add throw on the thirteenth,
        // which lands inside M3-08a's ChooseOffer — *after* SkillTree.Take has recorded the node,
        // applied its effects and published NodeTaken — so a mistake a designer made weeks earlier
        // would kill a run at the moment a card is tapped and kill it dirty, with the node owned
        // and unfireable. Asked here it is TreeRules' own argument one class over: an authoring
        // mistake refuses the run, with nothing announced and nothing standing.
        //
        // It is the same shape SkillTree's constructor gives EffectRegistry.Apply — sweep the
        // authored content at Start, keep the throw as the backstop — and it is what makes Add's
        // capacity throw unreachable in a live run rather than merely unlikely.
        if (tree is not null && tree.Rules.ActiveCount > SkillRunner.MaxActives)
        {
            throw new ArgumentException(
                $"'{tree.Rules.Tree.Id}' holds {tree.Rules.ActiveCount} Active nodes and the "
                    + $"runner holds {SkillRunner.MaxActives}. CH §4's ~25 % Active over CH §5's "
                    + "27 nodes is about seven, so a tree this far past it is an authoring mistake "
                    + "rather than a capacity to raise.",
                nameof(config));
        }

        // **A tree that aims at Minions on a class with no minions refuses the *run*, not the pick**
        // (M5-06a rule 5). Written by hand, beside the Active-count check and for its argument,
        // because the door that would otherwise catch it cannot: EffectRegistry.CanApply answers
        // "is there a handler for this effect's type" and nothing more, so a ModifyStat aimed at
        // Minions passes SkillTree's constructor sweep and would throw at the moment a player
        // tapped the card — a mistake a designer made weeks earlier, killing a run with the node
        // half taken. Asked here it is TreeRules' own argument one class over: an authoring mistake
        // refuses the run, with nothing announced and nothing standing.
        //
        // The handler still throws if it is ever reached, for the reason Self-outside-a-scope does
        // (M4-01a rule 5): this is the sweep, and the throw is the backstop.
        //
        // There is no sibling check for RaiseMinions, and its absence is the point: a verb is a
        // *type*, so the run simply does not register a handler for it and the sweep above refuses
        // a tree carrying one. A target is a field on a type that *is* registered.
        if (tree is not null && character.Minions is null)
        {
            RequireNoMinionTarget(tree.Rules, character.Id);
        }

        // **And a tree that names a number this class does not have refuses the run too** (RS-03b
        // rule 7). The same argument one field over: a ModifyStat aimed at the player passes the
        // sweep above and SkillTree's, and until now only a *borrowed* branch was asked PlayerStats.Has
        // (SplashFlow). An own node naming VolleyEvery on a class with no volley would throw from
        // SkillTree.Take after the node was recorded.
        if (tree is not null)
        {
            RequireOwnAddresses(tree.Rules, playerStats, character.Id);
        }

        // A class without a tree banks levels without creating an offer flow.
        // The runner and registry already exist for chosen Actives and Pacts.
        PathFlow path = tree is null ? null : new PathFlow(tree, _catalog, character, _events);

        // **LV-01a's per-level growth, in every run, tree or none.** It attaches itself to the
        // tracker, which grows it before each LeveledUp; the registry already knows ModifyStat.
        var growth = new LevelGrowth(mode.LevelGrowth, progression, effects, combat.Health, pets);

        LevelUpFlow levelUp = tree is null
            ? null
            : new LevelUpFlow(
                tree, progression, skills, effects, _events, veilrot, ordeals, mode.HasFreePick, path);

        // **CH §5.4's half-tree moment, null in exactly the runs the flow above is null in**
        // (M5-07a-ii rule 1). A separate object rather than a fifth state on `LevelUpFlow`: this one
        // spends no pick, draws from no stream, grants no node, happens once a run and may
        // legitimately never happen at all.
        //
        // It takes the registry as well as the catalog, and that is rule 10's "the branch is not
        // installed": a borrowed node carrying a primitive nobody registered — or a `ModifyStat`
        // aimed at minions on a class that raises none — has to be refused *before*
        // `TreeRules.InstallSplash` commits, because `SkillTree.OnSplashInstalled`'s own sweep runs
        // after it and a throw there would leave the two disagreeing about how many nodes the run
        // has. That second check is M5-07a-i's handed-over finding: `RequireNoMinionTarget` below
        // sweeps the *primary* tree at Start and a branch borrowed mid-run never meets it.
        SplashFlow splash = tree is null
            ? null
            : new SplashFlow(tree, _catalog, effects, config.CharacterId, _events, playerStats);

        // **One per run, unconditionally, and that is M6-01a rule 5 from the other end.** Every run
        // has a wallet whatever its class and whatever its mode pays — a mode with no Essence block
        // pays zero into a wallet that exists, rather than having none — so the flow below takes it
        // as a required argument and a mis-wired run cannot clear stages in silence. A second Start
        // must not inherit the first run's balance, which is why it is built here beside everything
        // else rather than held by the session.
        //
        // It is built before RunState and handed to both: the state reads it (AR §18.2's narrow
        // read) and StageFlow pays it. **M6-01b is what restores it** — the line below, inside the
        // restore block, reading the balance out of RunSnapshot.Economy.
        var essence = new EssenceWallet(_events);

        // **GD §13.3's shop, null in exactly the runs the tree is** (M6-02b). Reroll charges the
        // flow and Banish narrows the tree, so a class with neither has no shop — the flow's own
        // bargain. Built after the wallet it spends and the meter it cleanses; the prices are the
        // mode's (rule 1), like the income the wallet is paid from.
        SanctumShop shop = tree is null
            ? null
            : new SanctumShop(mode.Sanctum, essence, combat, veilrot, tree, levelUp, _events, character.Veilrot);

        var initialState = new RunState(
            config.ModeId,
            config.CharacterId,
            seed,
            config.StageIndex,
            character,
            motor,
            combat,
            enemies,
            projectiles,
            progression,
            effects,
            tree,
            skills,
            zones,
            lures,
            minions,
            rise,
            levelUp,
            splash,
            path,
            essence,
            veilrot,
            shop,
            ordeals,
            status,
            mode.HasSanctum,
            pets);

        combat.AttachStatus(initialState.Status);
        stormRun.AttachStatus(initialState.Status);

        // Rehydrate into unpublished owners. A rejected rank, plan or vital
        // never replaces State, emits a lifecycle event or moves a cursor.
        if (config.ArenaRestore is ArenaSnapshot checkpointArena)
        {
            var build = checkpointArena.Build;
            initialState.Time = _clock.Now;
            progression.Restore(build.Level, build.Xp, build.Pending);
            growth.Restore(progression.Level);
            tree.SyncLevel(progression.Level);
            if (build.PathId.Value != null)
                path.Restore(build.PathId);
            if (tree.Restore(build.Taken) != 0 || tree.TakenIds.Count + progression.PendingLevelUps != progression.Level - 1)
                throw new ArgumentException("Invalid Arena rank budget.");
            // The original available loadout is frozen independently from
            // ranks. Only equipped base actives go into the live runner.
            foreach (var id in build.Loadout)
            {
                if (!treeSpec.TryLocate(id, out _, out _))
                    throw new ArgumentException("Foreign Arena loadout.");
                for (int i = 0; i < build.Equipped.Count; i++)
                    if (build.Equipped[i] == id)
                        skills.Add(tree.Rules.Skill(id));
            }
            RegisterActives(tree, skills);
            skills.Restore(build.Manual);
            var volley = skills.EquippedVolley;
            if (build.Equipped.Count != skills.Count + (volley.Value == null ? 0 : 1) ||
                volley.Value != null && build.Equipped[^1] != volley)
                throw new ArgumentException("Incomplete Arena equipment.");
            for (int i = 0; i < skills.Count; i++)
                if (skills.IdAt(i) != build.Equipped[i])
                    throw new ArgumentException("Inconsistent Arena active order.");
            for (int i = 0; i < build.Manual.Count; i++)
                if (skills.SlotAt(i) != build.Manual[i])
                    throw new ArgumentException("Unregistered Arena slot.");
            if (checkpointArena.Applied is { } applied &&
                checkpointArena.Recovered > combat.Health.MaxHp.Value * applied.HealFraction + .0001f ||
                build.Hp > combat.Health.MaxHp.Value || build.Shield > combat.Health.ShieldMax)
                throw new ArgumentException("Arena vitals exceed the restored build.");
            combat.Health.Restore(build.Hp, build.Shield);
            initialState.PlayerPosition = new Vector3(build.Position.X, 0, build.Position.Y);
            combat.Blackboard.PlayerPosition = initialState.PlayerPosition;
            if (build.Carry.Count != 0)
                new HeroCarry(initialState, _catalog, playerStats, _hawk, build.Carry).Transfer();
        }
        if (!mode.UsesStages)
        {
            initialState.Arena = new ArenaFlow(_catalog, _random, _events, enemies, combat, progression, config.ArenaRestore, _lanes);
            if (config.ArenaRestore is ArenaSnapshot accepted)
            {
                if (!_random.Capture().Equals(accepted.Plan.Random))
                    throw new ArgumentException("The scoped Arena random streams do not match the opening.");
                initialState.ArenaRecorder = new ArenaRecorder(initialState, _random, accepted, _catalog, playerStats, _hawk);
            }
        }
        State = initialState;
        enemies.AttachMotor(motor);

        // With the state, not with the session: a run that ended mid-dash must not make the first
        // tick of the next one think it has a motor to stop.
        _wasCharging = combat.Charge.IsActive && !combat.Charge.IsWindGlide;

        // **Before RunStarted, and that is the whole of rule 2.** M1-17's HUD draws the bar it is
        // told about from inside that handler — it reads State.PlayerHp there — so applying the
        // restore afterwards would show a resumed run a full bar that drops to 62 % on the next
        // frame. A resumed run's first impression is the one frame nothing gets to be wrong in.
        //
        // Seven values now (rule 3, extended by M3-01b and again here): hit points, shield,
        // simulated seconds, the level, experience and banked picks the save carried, and the tree
        // nodes it was taken with. The generator is already standing where the save left it — the
        // composition root restored it when it built the generator, before this session existed —
        // and everything else is rebuilt rather than read back: the arena from ArenaFor(stage,
        // seed), the wave plan from the restored stream position a few lines above, and the
        // population from nothing at all, because a boundary has none.
        //
        // **The order of the first two is the one thing in this block that is not
        // interchangeable** (M3-03 rule 5, AR §18.1). The rest are independent of each other.
        if (config.Restore is RunSnapshot resumed)
        {
            // **Before Health.Restore, and that is an AR §18.1 row rather than a preference.** The
            // saved hit points are absolute and are clamped against the live maximum, and the tree
            // is what moves that maximum: a `+20 max HP` node replayed *after* the clamp means a run
            // saved at 150 of 160 comes back at 140 of 160. The player loses the difference once per
            // resume, silently, and the only symptom is a bar slightly shorter than the one they put
            // the phone down in front of. It is also the reason this task depends on M3-01b rather
            // than the other way round.
            //
            // **Above the replay, and that is an AR §18.1 row rather than a preference**
            // (M5-07a-ii rule 6). CH §5.4's branch is *derived* from the saved ids rather than
            // written down — every foreign id in TakenNodeIds is in the same branch of the same
            // class, because the choice is locked for the run — so the branch is resolved here and
            // installed before SkillTree.Restore replays the takes. Replayed first, the tree would
            // refuse a node it has never heard of, with a message about content validation.
            //
            // Silent, like everything else in this block. **The one case it costs is stated rather
            // than hidden**: a run saved after the choice and before its first borrowed pick carries
            // no foreign id, so TryDerive answers false and the moment is owed again. The window is
            // narrow — a boundary snapshot is taken at stage edges (M2-14a) — and the failure is a
            // second choice rather than a broken tree. A saved id that resolves to no class at all
            // is left for SkillTree.Restore's existing refusal, which is the one that names it.
            //
            // This is what keeps a single enum-sized fact off the save format altogether, which is
            // the silent restore bargain — and v4 shipping at M6-01b did not change
            // it: the branch is still derived, because the reason was never that a bump was dear.
            // Paths follow the same derived-save bargain, and must precede the replay too.
            if (path is not null && path.TryDerive(resumed.TakenNodeIds, out ContentId pathId))
            {
                path.Restore(pathId);
            }

            if (splash is not null &&
                splash.TryDerive(resumed.TakenNodeIds, out ContentId lender, out int lentBranch))
            {
                splash.Restore(lender, lentBranch);
            }

            // Silent and gated: nothing publishes before RunStarted, and a saved order that breaks
            // the tree's own gating is refused rather than absorbed — see SkillTree.Restore. Null
            // for a class with no tree, which ignores the ids the same way this method did between
            // M3-01b and here (rule 10). **The Pacts ride the same replay** (M6-05a rule 5): a
            // corrupted node's effects go on in its take-order slot, so a `−25 max HP` Pact is on
            // the stat before Health.Restore's clamp for the reason every other take is.
            // Settle the saved level before replaying takes: path ranks use that level's gate.
            progression.Restore(resumed.Level, resumed.Xp, resumed.PendingLevelUps);

            // Every level above 1 grown again, silently and above Health.Restore for the raising
            // writers' reason below (LV-01a rule 5). Derived from the level: no save field.
            growth.Restore(progression.Level);
            tree?.SyncLevel(progression.Level);
            if (tree is not null)
            {
                int refunded = tree.Restore(resumed.TakenNodeIds, resumed.PactedNodeIds);
                int budget = Math.Max(0, progression.Level - 1 - tree.TakenIds.Count);
                int pending = Math.Min(checked(progression.PendingLevelUps + refunded), budget);
                if (pending != progression.PendingLevelUps)
                {
                    progression.Restore(progression.Level, progression.Xp, pending);
                }
            }

            // **Immediately after the replay and reading its take order** (M3-06 rule 5). Core
            // pushes a skill into the runner; the runner subscribes to nothing, so a resumed run's
            // actives arrive here exactly as a fresh run's arrive from M3-08a's ChooseOffer. Take
            // order is therefore the runner's order on a resumed run as well as a fresh one, which
            // is what makes the walk in Tick reproducible from a seed.
            //
            // Order-independent with the three restores below it, unlike the pair above: nothing
            // here applies an effect or reads a maximum. It is beside Restore because the list it
            // walks is the one Restore just filled.
            if (tree is not null)
            {
                RegisterActives(tree, skills);
            }

            // **Below the loop above and above Health.Restore, and the first half of that is an
            // AR §18.1 row rather than a preference** (M3-07b rule 7). Below the actives, because a
            // slot naming a skill the runner has not been told about yet is indistinguishable from
            // rule 6's stale id: the restore would drop every slot in silence and the run would come
            // back with empty buttons and no error. Above Health.Restore for no reason of its own —
            // it moves no stat — and written there anyway, because this block is read as an order
            // and a line placed outside it invites the next one to be placed anywhere.
            //
            // Silent, for the reason the whole block is: nothing may publish before RunStarted.
            // Unlike the tree's restore it refuses nothing — a slot naming a skill this run does not
            // own leaves that slot empty and the rest come back, because a slot is where a button
            // sits rather than the run's power (SkillRunner.Restore).
            skills.Restore(resumed.ManualSkillIds);

            // Older saves may have spent levels without taking nodes. Accept that gap without
            // granting anything, but still refuse more taken/pending picks than the level earned.
            // A class without a tree ignores saved node ids, so retain its existing bypass.
            if (levelUp is not null)
            {
                int unused = resumed.Level - 1 - resumed.TakenNodeIds.Count - resumed.PendingLevelUps;

                if (unused < 0)
                {
                    throw new ArgumentException(
                        $"The saved picks do not add up: level {resumed.Level} earns "
                            + $"{resumed.Level - 1} pick(s), of which {resumed.TakenNodeIds.Count} "
                            + $"went on nodes and {resumed.PendingLevelUps} are unspent, leaving "
                            + $"{unused} unused picks. It is arithmetic rather than content, so it "
                            + "cannot be rescued by clamping.",
                        nameof(config));
                }
            }

            // **Below the tree's restore and above Health.Restore, and that is an AR §18.1 row
            // rather than a preference** (M6-01b rule 9). Below the tree because M6-02b's banished
            // nodes have to be refused against a tree that already exists, and the four v4 restores
            // belong in one place rather than wherever each task happens to put them. Above
            // Health.Restore because M6-04's meter puts a −20 % max HP modifier on at 75, and a
            // maximum restored before the modifier that shrinks it would refill the player to a
            // number they never had — SkillTree.Restore's ordering, from a third writer.
            //
            // Silent, like everything else in this block: nothing may publish before RunStarted, and
            // an EssenceChanged raised here would reach a HUD that has not subscribed yet
            // (EssenceWallet.Restore, M6-01a rule 8). The banishes, the Pacts and the Ordeals are
            // the lines their own tasks add, on this line's other side or beside it as AR §18.1
            // now states.
            essence.Restore(resumed.Economy.Essence);

            // The Ordeals are not restored here: they were, at M6-06a, and M6-06b moved them above
            // the opening composition, which Swarm reads. None of the four moves a maximum, so
            // leaving this block costs Health.Restore's ordering nothing.

            // **M6-02b rule 9: the banishes below the tree's own restore, and the counters beside
            // them.** Below, because an id both taken and banished is dropped from the banishes —
            // the take is the stronger fact — and that is only knowable once the takes are in. Both
            // silent, and neither moves a stat, so their place against Health.Restore is uniformity.
            // A class with no tree has no shop, and ignores both the way it ignores the taken ids.
            tree?.RestoreBanished(resumed.BanishedNodeIds);
            shop?.Restore(resumed.Economy.RerollsBought, resumed.Economy.RerollsSpent);

            // **Beside the wallet and above Health.Restore, which is an AR §18.1 row rather than a
            // preference** (M6-04 rule 9). The meter puts a −20 % PercentMult on MaxHp at 75 and the
            // saved hit points are absolute, so the clamp should meet the maximum the run was saved
            // under. **Stated honestly, the order is uniformity rather than arithmetic for this
            // writer alone**: a modifier that only *shrinks* the maximum lands the same on either
            // side, because Health.OnMaxHpChanged pulls Current down with a falling maximum. It is
            // the *raising* writers above — the tree, level growth — for which the other side costs hit
            // points on every resume, and a block read as an order is kept as one.
            //
            // Silent, like everything else in this block: no VeilrotChanged, no crossings and no
            // ClaimingBegan, for the reason the wallet's line is silent. A run saved Claimed — or,
            // from a file older than the flag, at 100 — therefore comes back Claimed with
            // ClaimedFor at zero (M6-11b). Veilrot.ClaimedFor states what that costs, and it is
            // smaller than the free cooldown reset the same Continue already grants.
            veilrot.Restore(resumed.Economy.Veilrot, resumed.Economy.Claimed);

            combat.Health.Restore(resumed.PlayerHp, resumed.PlayerShield);

            // Commands can cast before the first snapshot advances time.
            State.Time = resumed.RunTime;
            _clock.Now = State.Time;
        }

        // Published before IsRunning flips, so a handler that reads the session from inside this
        // event sees a run that is announced and not yet live. The alternative — flip, then
        // publish — would let a listener tick or end a run whose composition is still mid-flight.
        // The same order holds in End: during a lifecycle event the session still reports the
        // state it is leaving.
        if (!mode.UsesStages)
        {
            _director = null;
            _flow = null;
            _canEarnArena = false;
            // Growth and purchased ranks can contribute to the same stat. Leave
            // room for both before a late kill crosses several levels in one tick.
            int slots = mode.Xp.MaxLevel + ArenaRules.MaxSkillPoints;
            combat.Health.MaxHp.ReserveCapacity(slots);
            combat.Weapon.Damage.ReserveCapacity(slots);
            if (pets != null)
            {
                pets.Pets[0].MaxHp.ReserveCapacity(slots);
                pets.Pets[0].ContactDamage.ReserveCapacity(slots);
            }
            _events.Publish(new RunStarted(config.CharacterId, seed));
            IsRunning = true;
            _events.Publish(new StageArrived(1, mode.Arenas[0].ArenaId, config.ArenaRestore?.Build));
            if (config.ArenaRestore?.Build.Carry.Count > 0)
            {
                pets?.PresentOpening();
                _shades.PresentOpening(State.Time);
                var wind = combat.Dervish?.Barrier;
                float seconds = wind?.TimeLeft(State.Time) ?? 0;
                _events.Publish(new ArenaHeroBound(combat.BondBarrier, seconds, (wind?.Seconds.Value ?? 0) - seconds,
                    _hawk.IsAloft, combat.Charge.IsActive ? combat.Charge.Direction : default,
                    combat.Charge.IsActive ? 1 - (combat.Charge.GlideEndsAt - State.Time) / combat.Charge.TravelDuration : 0,
                    State.IsVolleyReady, stormRun.IsActive, State.WhirlingAxes));
            }
            else
                pets?.AnnounceSpawn();
            if (config.ArenaRestore?.Phase == ArenaPhase.Rest)
                State.Arena.PresentRest();
            else if (config.ArenaRestore.HasValue)
            {
                State.Arena.Admit(restored: true);
                State.EnemiesLeft = State.Arena.Remaining;
            }
            return;
        }

        _archetypesAlreadyMet = config.ArchetypesAlreadyMet;
        _newArchetypeScratch = new ContentId[mode.Roster.Count];

        _canEarnArena = ArenaAccess.HasCroaker(mode) &&
            (config.Restore is RunSnapshot checkpoint
                ? !ArenaAccess.IsTestStart(checkpoint)
                : config.StageIndex == mode.StartingStage);

        _events.Publish(new RunStarted(config.CharacterId, seed));

        IsRunning = true;

        // The run is on disk from its first frame (rule 1), carrying the position captured at the
        // top of this method rather than one read here (rule 5).
        //
        // **The opening write is what stops a stale run being resumed** (rule 2). Without it, a
        // player who abandons a stage-12 run, starts a fresh one and loses the phone in stage 1
        // resumes into stage 12 — the file on disk describes a run nobody is playing until the new
        // one reaches its own first boundary, forty to seventy-five seconds later. The alternative
        // was the Menu deleting the file when Descend is tapped, which puts an ISaveStore and a
        // fire-and-forget delete into a presenter; writing the new run down instead needs no new
        // dependency anywhere and makes the file describe the run in progress at all times.
        //
        // The stage is the config's, never assumed to be 1: a run that begins at 7 resumes at 7.
        _recorder.Take(State, config.StageIndex, opening);

        // After RunStarted, and the order is asserted by a test. Subscribers are wired when the
        // scope is built, well before this — so the reason is not "so that anyone is listening",
        // it is that a run has to be announced before the things inside it are: a view handling
        // EnemySpawned may reasonably assume there is a run to put an enemy in. It is also after
        // IsRunning flips, so a handler that ticks or reads the session from inside a spawn event
        // finds a live run rather than one that has not begun.
        //
        // Every id in the plan was resolved above, so this line can no longer fail on content and
        // the announcement above can no longer be stranded by it (ledger row 3).
        enemies.SpawnAll(config.SpawnPlan);

        // Built after SpawnAll (M2-05 rule 13), so the arena's dressed-in enemies are standing
        // before wave 1 arrives — the ids follow the order the arena reads in, and the director's
        // concurrency check counts them, which it could not do if it had begun first.
        //
        // Built for every run, including one with nowhere to spawn and one whose mode has nothing
        // to compose: an inert director is a director, so nothing downstream has to ask which kind
        // of run it is in (rule 12).
        // Where a body may be put no longer comes in here: an arena's spawn points are a fact about
        // whichever room is standing, so they arrive on the snapshot and reach the director at
        // Begin, one stage at a time (M2-11a rule 6).
        _director = new SpawnDirector(enemies, _events);

        // A mode with an empty roster composed nothing above, so there is no stage to pace: the
        // run stays in its starting arena. The director is
        // built anyway, one line up, for rule 12's reason — an inert director is a director.
        if (plan is null)
        {
            _flow = null;
            ContentId arena = mode.ArenaFor(config.StageIndex, seed);
            if (arena.Value is not null)
            {
                _events.Publish(new StageArrived(config.StageIndex, arena));
            }

            pets?.AnnounceSpawn();

            return;
        }

        _flow = new StageFlow(
            mode,
            composer,
            _director,
            enemies,
            projectiles,
            combat,
            essence,
            ordeals,
            _random.Affixes,
            _events,
            plan,
            seed,
            lures,
            minions);

        // Last, and after RunStarted and SpawnAll for the reason SpawnAll itself is after them: this
        // publishes StageArrived, and a handler dressing an arena from it may reasonably assume
        // there is a run to dress one for. It does not begin the director — GD §7.1's two seconds
        // of arrival come first, and it is the end of those that hands the plan over (M2-10 rule 2).
        _flow.Begin(config.StageIndex, State.Time);
        if (pets != null)
        {
            pets.InPassage = _flow.Phase != StagePhase.Waves;
        }
        pets?.AnnounceSpawn();
    }

    private static void RegisterActives(SkillTree tree, SkillRunner skills)
    {
        for (int i = 0; i < tree.TakenIds.Count; i++)
        {
            SkillSpec node = tree.Rules.Skill(tree.TakenIds[i]);
            if (node.Kind == SkillKind.Active && !skills.TryIndexOf(node.Id, out _))
                skills.Add(node);
        }
    }

    /// <inheritdoc />
    public void Tick(WorldSnapshot snapshot)
    {
        if (State?.Arena == null)
        {
            Simulate(snapshot);
            return;
        }
        if (_inArenaTick)
            return;
        _inArenaTick = true;
        try
        {
            Simulate(snapshot);
        }
        finally
        {
            _inArenaTick = false;
        }
    }

    private bool _inArenaTick;

    // Controlled geometry trials only. Genuine deaths commit synchronously.
    internal ArenaExits.Result ReserveExit(WorldSnapshot world, int wave, int ordinal,
        Vector3 centre, ArenaPlan.Explosive effect)
    {
        if (!IsRunning || State.Arena == null || State.ArenaRecorder?.Waiting == true)
            return ArenaExits.Result.Inactive;
        if (UnmodelledGroundAttack)
            return ArenaExits.Result.GroundAttack;
        return State.Arena.ReserveExit(State, world, wave, ordinal, centre, effect);
    }

    private bool OtherGroundAttack => _lanes.ActiveCount != 0 || UnmodelledGroundAttack;
    private bool UnmodelledGroundAttack => _shockwaves.ActiveCount != 0 ||
        _fissures.ActiveCount != 0 || _thorns.ActiveCount != 0;
    private bool CommandsHeld => OpeningRecorder != null && (_inArenaTick || OpeningRecorder.Waiting);

    private void Simulate(WorldSnapshot snapshot)
    {
        if (!IsRunning)
        {
            throw new InvalidOperationException(
                "No run is running. Start one before ticking.");
        }

        // No null guard on the snapshot, unlike Start's config, and the asymmetry is deliberate:
        // this runs 60 times a second against one instance the builder owns for the whole run, so
        // a null could only ever be the first tick after a mis-wired scope — a failure that
        // arrives immediately and unmissably either way.
        if (State.Arena != null && (State.Arena.Stopped || State.ArenaRecorder?.Waiting == true || !(snapshot.Dt > 0) || !float.IsFinite(snapshot.Dt)))
            return;
        State.Time = State.Arena?.NextTime(State.Time, snapshot.Dt) ?? State.Time + snapshot.Dt;

        // The same second, in the object the effect handlers hold. Here rather than anywhere lower
        // so that it is already this tick's before combat, the skills step or a behaviour can read
        // it — and here rather than nowhere because Apply takes no clock (see SimulatedClock).
        _clock.Now = State.Time;

        // Written down, not decided: Unity resolves collision and reports where the player ended
        // up. Core never assigns a position to move anyone.
        State.PlayerPosition = snapshot.PlayerPosition;
        State.Arena?.EnterFrame(snapshot);
        if (!IsRunning)
            return;

        // **Immediately above the ingest, which is the whole of this step's ordering** (M5-03
        // rule 10, AR §18.1). Perception is where an enemy is told which way its quarry is, and it
        // happens inside Ingest — so the decoys that have rotted have to be gone by the line below
        // or an enemy spends a frame walking at a corpse that is not there any more. It is above
        // the player for the other half of the same sentence: a decoy dropped by this tick's blink
        // is standing by the time the *next* tick perceives, which is the one-frame grace every
        // fact in this loop already has.
        //
        // Unconditional, and the common path is a comparison against a count of zero: every run
        // this build ships is the Oathbound, whose Charge leaves nothing behind.
        State.Lures.Tick(State.Time);

        // Ingest first, always. It is what makes every position in core this frame's rather than
        // last frame's, so anything that reads an enemy — perception, targeting, cone hits in
        // M1-11 — has to come after it, and a target chosen from stale positions is the whole bug
        // the snapshot exists to prevent.
        //
        // The decoys go in with it, because perception is the one site that writes the four fields
        // a decoy redirects and no behaviour is touched (M5-03 rule 2).
        State.Pets?.Ingest(snapshot);
        State.Pets?.ExpireApex(State.Time);
        State.Combat.Crescents?.BeforeIngest(State.Enemies.Registry.Alive);
        State.Combat.Dervish?.Orbit.BeforeIngest(State.Enemies.Registry.Alive);
        State.Combat.Dervish?.Finale.BeforeIngest(State.Enemies.Registry.Alive);
        State.Enemies.Ingest(snapshot, State.Lures, State.Pets, State.Time);
        State.Arena?.AdvanceLives(snapshot.Dt, State.Time);
        State.Projectiles.TraceCover = snapshot.TraceCover;

        // **With the enemies, and that is the half of rule 8 nobody would guess** (M5-04a rule 8,
        // AR §18.1). Perception is one phase: the Wights are bodies that report where they are
        // exactly as the Husks do, and splitting the two ingests would let a Wight act on last
        // frame's positions while everything around it acted on this frame's — the one bug the
        // snapshot exists to prevent.
        //
        // Null for every class but the Gravecaller, so an Oathbound run pays one reference test.
        State.Minions?.Ingest(snapshot);

        // **Immediately above the combat step, and both halves of that are the mechanic's**
        // (M6-04 rule 9, AR §18.1).
        //
        // *Above combat*, because this is the one writer of CombatBlackboard.Veilrot and
        // State.Skills.Tick two steps down reads a trigger over it: written below, CH §4.2's Rot
        // Nova would compare against last tick's meter for ever. It is the arrangement
        // ProjectileSystem has with IncomingProjectiles rather than the one
        // PlayerCombat.UpdateBlackboard has with the other eight — the system that owns the number
        // writes it — and the difference from that field is that this one is deliberately *not*
        // stale.
        //
        // *Above the death check*, which is the half that matters: the Claiming's drain takes 1 % of
        // the maximum a second and a step that reaches zero kills, so the run has to end on the tick
        // it happened rather than on the next one. PlayerCombat.AnnounceDeath is what makes that
        // death audible (rule 8), and State.Combat.IsDead is what reads it further down.
        //
        // Unconditional, and the common path is a field write and a comparison: a run gains Veilrot
        // only by taking a Pact at a level-up (M6-05b), so most ticks of most runs sit below 25.
        State.Rot.Tick(snapshot.Dt, State.Time);

        // Combat between the two enemy passes, which is the order the rest of the frame hangs off.
        // Before the behaviours, so the target is chosen from the same positions the enemies were
        // just seen at rather than from wherever this tick's AI moved them; and before the motor,
        // because the motor needs the facing this decides.
        //
        // Which is also why the facing handed over is the one the motor is *currently* in, from
        // last tick's turn: combat cannot be given a facing that has not been decided yet. A swing
        // landing mid-turn is therefore aimed up to one frame of rotation behind the pose that gets
        // drawn — see PlayerCombat.Tick's bodyFacing, which is where that trade is argued.
        // Shroudstep and Decoy Roll drop their lures on the start edge of the movement skill,
        // from the position this snapshot reported.
        // The army goes down with the lures, and this step *reads* it rather than writing it: the
        // blackboard's MinionCount is filled here so a CC §6.4 trigger can compare against it
        // (M5-06a rule 6). Null for every class but the Gravecaller, which reads as zero standing —
        // the honest count for a run that holds no army at all.
        // The zones go down beside the lures, and for the lures' reason: a Blink drops its fire pool
        // on the start edge, from this snapshot's position (M6-07b rule 3). The step writes one, and
        // State.Zones.Tick below is still the only thing that pulses it.
        State.Skills.PrepareVolley(State.Time);
        // Age existing statuses before combat can open a fresh roll guard.
        State.Status.Tick(snapshot.Dt);
        State.Combat.AxeMaster?.BeginStep();
        if (State.Arena != null)
            State.Combat.Focus.StationaryLimit = State.Time;
        State.Combat.Tick(
            snapshot.Dt,
            State.Time,
            snapshot,
            State.Enemies.Registry.Alive,
            State.Motor.Facing,
            State.Lures,
            State.Minions,
            State.Zones,
            State.Pets);

        // **Immediately after the combat step and above the skills block** (M5-01 rule 7, AR §18.1).
        //
        // *Immediately after combat*, because that is the step that decided it: a shot the damage
        // frame produced this tick is in the air this tick, aimed with this tick's positions. Any
        // lower and a bolt would be one frame stale before it left.
        //
        // *Above the skills block*, which is where the rest of AR §18.1 already puts the difference
        // between deciding and arriving: State.Projectiles.Tick runs after the enemy behaviours, so a
        // shot fired here cannot land on the tick it left — the same one-frame grace M2-07a rule 10
        // gives every Spitter's bolt, now given to the player's. Nothing else about the order moved.
        //
        // Unconditional, and the common path is one failed take: a cone offers nothing. TryTakeShot is
        // the only way to look, so a shot cannot be seen without also being consumed and cannot be
        // fired twice.
        //
        // **Every queued shot, on this tick** (RS-03b rule 6): a volley is a fan from one damage frame,
        // taken in aim order, so Fire numbers its arrows consecutively in that order.
        while (State.Combat.TryTakeShot(out Projectile shot))
        {
            // The return value is deliberately not read. Fire answers NoProjectile when the sky is
            // full and the player believes they fired, which is M2-07a rule 7's reading applied to
            // the one shooter that would otherwise need to know the projectile system's capacity.
            State.Projectiles.Fire(shot, State.Time);
        }

        State.Combat.AxeMaster?.Tick(snapshot);
        State.Combat.Crescents?.Tick(snapshot, State.Time, State.Enemies, State.Combat);
        State.Combat.Dervish?.Orbit.Tick(snapshot, State.Time, State.Enemies, State.Combat);
        State.Combat.Dervish?.Finale.Tick(snapshot, State.Time, State.Enemies, State.Combat);
        _shades.Tick(State.Time, State.Enemies, State.Combat);

        // **After combat and before the enemy behaviours — which puts it above the projectile step
        // as well, and that is the half worth arguing** (M3-06 rule 7, AR §18.1).
        //
        // *After combat*, because UpdateBlackboard has just filled seven of the nine fields a
        // trigger can read, and a predicate over last tick's HP is a Consecrate that fires a frame
        // after the hit that should have caused it.
        //
        // *Above ProjectileSystem.Tick*, because IncomingProjectiles is written by that step and
        // nowhere else (ProjectileSystem.cs, at the end of its own pass): read here it is the count
        // of bolts still in the air **before this tick's arrivals are resolved**, which is exactly
        // what CC §6.4's Bulwark means by "an enemy projectile is inbound" — a shield raised
        // *before* the bolt lands. Ticked after that step instead, the same field would describe
        // the sky *after* the hit, and the archetype's whole answer would be a shield put up over a
        // wound. The field is therefore deliberately one step old, and that staleness is the
        // mechanic rather than a lag to fix.
        //
        // At most one cast per tick, and the walk stops on it (rule 6).
        if (State.Combat.AxeMaster is not null && State.OwnedActiveCount > 0)
        {
            State.Combat.RefreshAxeEligibility(State.Enemies.Registry.Alive);
        }

        if (State.Combat.Dervish != null && State.Skills.MayAutoCast(State.Time))
        {
            State.Combat.Dervish.Cast.RefreshTargets(State.Skills);
        }

        State.Combat.Blackboard.MarkedInPounceReach = State.Pets?.CountMarkedInPounceReach(State.Enemies) ?? 0;
        State.Combat.Blackboard.MarkedEnemies = _hawk.CountMarkedEnemies(
            State.PlayerPosition, State.Enemies, State.Combat.Weapon.Range.Value);
        State.Combat.Blackboard.LowestPetHpFraction = State.Pets?.LowestStandingHpFraction() ?? 1f;
        State.Pets?.RefreshBondTriggers(State.Combat.Blackboard, State.Time,
            State.Enemies.Registry, State.Combat.LastThrowTargetId);
        State.Skills.Tick(snapshot.Dt, State.Time);
        _killshot.Tick(State.Time);
        _whirlwind.Tick(State.Time, State.PlayerPosition);

        // **Immediately after the runner and above the projectile step, and both halves are the
        // mechanic's** (M3-11a-ii rule 3, AR §18.1). *After the runner*, because it may cast this
        // frame: expiring first would take a grant back and hand the same one straight over again on
        // the tick a skill recasts, announcing an expiry that never happened. *Above the projectile
        // step*, for the reason the line above sits there — a shield that expired after this tick's
        // bolts were resolved would have absorbed a hit it was no longer entitled to.
        _timed.Tick(State.Time);

        // **Immediately after the timed effects, which keeps the whole skills block above the
        // projectile step** (M3-11b rule 3, AR §18.1). *After the runner*, because a zone cast this
        // tick has to exist this tick — a player who drops below 60 % is standing on healing ground
        // in the same frame. *After the timed effects*, because these are the game's two expiry
        // mechanisms and interleaving them would make the order a shield comes off in depend on
        // whether a zone happened to end on the same tick; they are separated rather than merged
        // because a zone is a place with its own life and a grant is state on the player that
        // something has to take back (rule 9).
        State.Zones.Tick(State.Time);
        _traps.Tick(State.Time);

        // **The two boss hazards, immediately beside the zone step, and the placement is the same
        // argument reached from the other side** (M4-02 rule 5, AR §18.1). All three are ground
        // that does something to whoever is standing on it, all three run on absolute times
        // against the simulated clock, and putting them in one block is what makes the order they
        // resolve in a thing that is written down rather than a thing that happened.
        //
        // *Above the enemy behaviours*, so a ring emitted by this tick's slam first grows on the
        // next one — the same one-frame grace a bolt gets, and the reason a shockwave cannot bite
        // on the frame the telegraph ended.
        //
        // *Above the death check*, which is the half that matters: a ring or a crack that killed
        // the player after that line had run would leave them playing a frame with no hit points,
        // which is exactly what M2-07a rule 10 put the projectile step above it for.
        //
        // The position is this tick's, handed in rather than held, and the combat object is who a
        // hazard hurts — core decides the outcome and calls PlayerCombat.ApplyDamage itself
        // (ledger row 7).
        _shockwaves.Tick(State.Time, State.PlayerPosition, State.Combat);
        _fissures.Tick(State.Time, State.PlayerPosition, State.Combat);
        State.Arena?.Exits.CheckPendingLanes(_lanes, State.Time);
        _lanes.Tick(State.Time, State.PlayerPosition, State.Combat);
        _thorns.Tick(State.Time, State.PlayerPosition, State.Combat);

        // After combat, and the order decides who wins a trade. The player's swing this tick is
        // resolved against enemies as they were seen, and the enemy's strike lands against a player
        // whose i-frames and Aegis have already been advanced — so a dodge that expired this tick
        // has expired by the time the Husk swings, rather than protecting one frame past its own
        // window. The behaviours get the intent sink because a strike is decided here and the walk
        // it interrupts is a question for the body, which has to leave on the tick that produced it.
        //
        // The context is built here and once (M2-07b rule 2), never per agent: every enemy in the
        // arena therefore decides against one reading of the clock, and widening what a behaviour
        // may reach is a change to one struct rather than to every implementer, every dispatch and
        // every test that calls one. M2-08 is the first time that promise was called in: the census
        // is the sixth member, added in one line so that a Bloater's fuse can end its own life
        // through the door damage reaches an enemy through. It is a struct; it allocates nothing.
        var enemies = new EnemyTickContext(
            snapshot.Dt,
            State.Time,
            State.Combat,
            _intents,
            _events,
            State.Projectiles,
            State.Enemies,
            _lanes,
            snapshot.OpenGround,
            new Vector2(State.Motor.Facing.X, State.Motor.Facing.Z),
            _thorns, State.Pets);

        State.Enemies.TickActors(enemies, State, snapshot, UnmodelledGroundAttack);

        // **Immediately after the enemy behaviours and above the death check** (M5-04a rule 8,
        // AR §18.1).
        //
        // *After the behaviours*, because that is where a Husk decides to strike — so a Wight that
        // kills its quarry this tick removes an enemy that has already acted rather than one that
        // never got to. It is the same trade this method already documents between the player's
        // swing and an enemy's, made on the friendly side: whoever acts first this frame is
        // resolved against a world that has not moved yet.
        //
        // *Above the death check*, so a kill a Wight scores on the tick the player dies is counted
        // before the run ends — exactly as a bolt's arrival is, one line down. A minion pass below
        // that check would silently lose a kill depending on when the player happened to die.
        //
        // It takes the census to choose from and the player because the kill goes through
        // EnemySystem.ApplyDamage, which resolves a Bloater's blast (M5-04a rule 11).
        State.Minions?.Tick(snapshot.Dt, State.Time, State.Enemies, State.Combat);
        State.Pets?.Tick(snapshot.Dt, State.Time, State.PlayerPosition, State.Enemies, State.Combat, State.Motor.Facing,
            snapshot.TraceCover);
        _hawk.Tick(snapshot.Dt, State.Time, State.PlayerPosition, State.Enemies, State.Combat);

        // After the behaviours and before the death check (M2-07a rule 10, AR §18.1).
        //
        // After, because a shot fired this tick starts flying now and must not be able to arrive on
        // the tick it left: the behaviours are where a Spitter releases (M2-07b), and landing in the
        // same step would erase the flight the whole archetype exists to make the player walk out
        // of. Before, because a bolt that kills has to end the run on the tick it landed, exactly as
        // a Husk's strike does — put after the check and the player would keep playing for one
        // frame with no hit points.
        //
        // Core decides arrivals and damage. Binds resolve after hits; only an obstacle anchor
        // asks the body for a fact, to be consumed during the next projectile step.
        State.Arena?.Strike(snapshot, State, OtherGroundAttack);
        State.Projectiles.Tick(State.Time, State.PlayerPosition, State.Combat, State.Enemies);
        // A pet or projectile can retire a brood after the AI pass.
        State.Enemies.DrainDeferredDespawns();

        foreach (EnemyAgent agent in State.Enemies.Registry.Alive)
        {
            if (agent.IsAlive && agent.Behaviour is BossBehaviour { Inner: MatriarchBehaviour matriarch })
            {
                matriarch.ResolveRain(enemies, State.PlayerPosition);
            }
        }

        // **After every pass that can kill an enemy, and above the death check** (M5-04b rule 4,
        // AR §18.1).
        //
        // *After all of them*, so a kill never waits a frame to rise. There are four ways an enemy
        // dies: the player's swing, which is a fact reported between ticks and was banked before
        // this method began; a Wight's strike, three steps up; a Bloater's own fuse, in the
        // behaviour step; and a bolt's arrival, on the line immediately above. Anything earlier than
        // this line would miss the last of them by a frame.
        //
        // *Above the death check*, for the reason every other pass here is: a Wight raised on the
        // tick the player dies is raised into a run that is ending, and the alternative is a kill
        // silently losing its rise depending on when the player happened to die.
        //
        // **The drain runs for every run and the offer does not** (rule 10). An Oathbound run holds
        // no passive, so what it pays for this task is one array write per kill and a copy of a
        // usually-empty buffer — and draining unconditionally is also what keeps that buffer from
        // ever reaching the capacity its overflow rule is written for.
        int died = State.Enemies.DrainDeaths(_deaths);

        var facts = new ReadOnlySpan<EnemyDeath>(_deaths, 0, died);
        if (State.Arena != null)
        {
            State.Arena.Resolve(facts);
            State.Arena.ResolveImpacts(State);
            State.Arena.Protect(State, snapshot, UnmodelledGroundAttack, died > 0);
            Array.Clear(_deaths, 0, died);
            State.EnemiesLeft = State.Arena.Remaining;
        }
        else
            State.Rise?.OnDeaths(facts, State.Time);

        // The first thing that ends a run from inside one (M1-17). Asked here rather than
        // subscribed to, because core has no business listening to its own events: PlayerCombat
        // publishes PlayerDied for everyone with something to say about a death, and this class
        // reads the state it already owns.
        //
        // After both of the passes that can hurt the player — a Husk's strike and a bolt's arrival —
        // because that is where the death was announced, so RunEnded follows PlayerDied on the same
        // tick, in that order, whichever of the two killed them.
        // And before TickBody, because a corpse is not steered: the intent it would write is a
        // velocity for a run that is over, and RunTicker would apply it to a body nobody is
        // driving any more.
        if (State.Combat.IsDead)
        {
            // GD §14.1's payout, here and deliberately not inside End() (M4-05a rules 1 and 5).
            // End() is reachable from RunScope's disposal — it is a no-op-if-not-running so that
            // disposal can call it blind — and a payout published from there would pay a player for
            // quitting to the menu, and pay them again on every teardown. This line is only
            // reachable from a death, which is what makes ShardsAwarded's own refusal of RunEnded
            // true rather than aspirational. The order on the wire is PlayerDied (published by
            // PlayerCombat in one of the two passes above) → ShardsAwarded → RunEnded.
            //
            // The mode is looked up rather than held, because RunState already carries the id the
            // catalog answers to and a second field for it could only disagree. BossesKilled is
            // asked for the event's breakdown and again inside For, which is one redundant walk of
            // an authored array on the one frame a run ever ends — paid instead of re-declaring
            // GD §14.1's arithmetic at the call site.
            if (State.Arena == null)
                PublishPayout();
            else
                State.ArenaOutcome = ArenaOutcome.Death;

            End();
            return;
        }

        // After the death check and before the director (M3-01a rule 6, AR §18.1). Experience is
        // granted on the tick and never on the fact: a kill reported between ticks by
        // ReportConeHits accrues on EnemySystem and is paid here, at most a frame late, which is
        // the lag every fact already has (ADR-0003).
        //
        // After the death check, so a run that ended this tick levels nobody — a LeveledUp
        // published one line below End() would land in a scope that is being torn down, and no
        // screen could ever show it.
        //
        // Before the director and the stage flow, so a LeveledUp earned by a stage's last kill
        // precedes that tick's StageCleared and the boundary snapshot taken with it. That ordering
        // is what lets M3-01b's write carry the level the player just earned rather than the one
        // they had a frame ago.
        //
        // Called unconditionally: a tick with no kills drains zero, and Grant is silent for
        // anything that is not greater than zero, so there is no branch here for a caller to get
        // wrong.
        State.Progression.Grant(State.Enemies.DrainXp() + (State.Arena?.DrainExpiry() ?? 0));
        int bossRewards = State.Enemies.DrainBossRewards();
        for (int i = 0; i < bossRewards; i++)
        {
            State.Progression.GrantBoss(_campaignXp.BossFraction);
        }

        State.Tree?.SyncLevel(State.Progression.Level);

        // The same drain in the other currency (M3-12a rule 5), immediately beside it because the
        // two are banked on the same line of EnemySystem and must be spent on the same tick — a
        // kill that paid experience and not its heal, or the reverse, would be a death worth
        // different things depending on when it was reported.
        //
        // The order within the pair does not matter and is not an invariant: experience cannot
        // change hit points and a heal cannot change experience. What matters is that both are
        // after the death check above, which is what makes a kill landing on the tick the player
        // dies pay nothing — M3-01a rule 6's ordering, inherited rather than restated.
        //
        // Unconditional, for the reason the line above is: HealPerKill is zero in every run this
        // build ships, so this is one multiply and a Heal that returns immediately.
        State.Combat.HealForKills(State.Enemies.DrainKills());

        // After the death check and before the motor (M2-05 rule 14, AR §18.1). After, because a
        // run that ended this tick must spawn nothing — a wave arriving on the frame the player
        // died would be telegraphed into an arena nobody is playing in. Before the motor, because
        // the director is part of the world the player is moving through rather than part of the
        // move: it sees the same simulated `now` and the same player position everything else this
        // tick did.
        //
        // The Spawn stream and no other, read here rather than held by the director, so that the
        // one thing in a run that consumes spawn randomness does so through the run's own
        // generator (ADR-0011).
        if (State.Arena is ArenaFlow arena)
        {
            if (arena.BeginRecovery())
            {
                // The registry also holds corpses. Leave those on the EnemyDied path.
                foreach (var actor in State.Enemies.Registry.Alive)
                    if (actor.IsAlive)
                        _events.Publish(new ArenaSurvivorLeaving(actor.Id));
                RetireArenaWorld();
            }
            arena.Direct(snapshot, State.Pets);
            if (arena.Stopped)
                return;
            State.EnemiesLeft = arena.Remaining;
            if (arena.Horizon)
                End();
            else
                TickBody(snapshot, false);
            return;
        }
        _director.Tick(State.Time, State.PlayerPosition, _random.Spawn);

        // After the director and before the motor (M2-10 rule 13, AR §18.1). After, because the
        // flow ends a stage by reading IsStageComplete, which the director has just this instant
        // finished deciding — asked one step earlier it would be answering about last frame's
        // arena. Before the motor, for the director's own reason: the stage is part of the world
        // the player is moving through rather than part of the move.
        //
        // Null for a mode with nothing to compose, which is a run with no waves rather than a run
        // with no stage — the depth is still the config's and everything priced against it still is.
        bool stageArrived = false;
        if (_flow is not null)
        {
            // Read before the flow moves, compared after: the *edge* into Clear is the write point,
            // and a flow parked in Clear for a second and a half must not write once a frame
            // (M2-14a rule 1). Rejected: a parameter on StageFlow's constructor, which would widen
            // a shape M2-10 fixed for a caller that only wants to know when.
            StagePhase phaseBefore = _flow.Phase;

            _flow.Tick(State.Time, snapshot, _random.Spawn);
            if (State.Pets != null)
            {
                State.Pets.InPassage = _flow.Phase != StagePhase.Waves;
            }
            if (State.Combat.AxeMaster is AxeMasterCombat axes)
            {
                axes.InPassage = _flow.Phase != StagePhase.Waves;
            }
            if (State.Combat.Dervish is DervishCombat dervish)
            {
                dervish.InPassage = _flow.Phase != StagePhase.Waves;
            }

            bool stageCleared = phaseBefore != StagePhase.Clear && _flow.Phase == StagePhase.Clear;
            if (stageCleared || (phaseBefore != StagePhase.Transition && _flow.Phase == StagePhase.Transition))
            {
                State.Pets?.EndApex(ApexExitReason.Stage);
                State.Projectiles.ClearRicochets();
                State.Combat.AxeMaster?.Clear();
                State.Combat.ClearDervish();
                _whirlwind.Clear();
                _shades.Clear();
                State.Combat.ResetDecoy();
                State.Combat.EndStormRun();
                State.Combat.ClearEchoes();
            }

            if (stageCleared)
            {
                _killshot.Clear();
            }

            // Copied rather than owned, because the two numbers answer different questions: the
            // flow's is what the stage machine is running, and this is what the run reports and
            // saves (M2-13). They agree because this is the one line that moves the second one.
            stageArrived = State.StageIndex != _flow.Stage;
            if (stageArrived)
            {
                _hawk.Clear();
                State.Projectiles.ClearRicochets();
                State.Combat.AxeMaster?.Clear();
                State.Combat.ClearDervish();
                _whirlwind.Clear();
                _shades.Clear();
                State.Combat.EndStormRun();
                State.Combat.ClearEchoes();
                _traps.Clear();
                _killshot.Clear();

                // A wall stands for seconds, longer than a boundary's gate (JG-20a rule 6).
                _thorns.Clear();
                State.Combat.SteadyAim.OnMoved();
                State.Combat.HitAndRun.Reset();
                State.Combat.ResetSecondWind();
                State.Combat.ResetDecoy();
                State.Status.Reset();
            }

            State.StageIndex = _flow.Stage;
            if (stageArrived)
            {
                State.Pets?.SpawnBeside(State.PlayerPosition, State.PlayerFacing, State.Time);
            }

            // The same copy for the same reason, one line down (M6-02a rule 4). Written every tick
            // rather than on the edge, because a flow parked in the Sanctum for ten minutes must
            // still read true on the ten-minute frame and nothing publishes on that one.
            State.IsSanctumOpen = _flow.Phase == StagePhase.Sanctum;

            // A finite mode that has run out of stages. The flow sets the flag and stays in Clear;
            // ending the run is this class's word and nobody else's (rule 14). Inert for Descent,
            // which is endless — and written anyway, because ModeSpec.FinalStage exists and the
            // alternative is a run walking through a door into a stage its mode does not have.
            //
            // **Paid like a death, then said** (UI-11c rules 1 to 3): ShardsAwarded → ModeFinished →
            // RunEnded, in this tick. No snapshot follows, because the check sits above the
            // boundary write below — Continue never offers a finished run.
            if (_flow.IsModeComplete)
            {
                PublishPayout();

                _events.Publish(new ModeFinished(State.ModeId, State.StageIndex));

                End();

                return;
            }

            // The stage boundary, and GD §7.3's "run state persists to disk at every stage
            // boundary" in one line. The moment is the frame the last body of a stage drops —
            // M2-10 rule 3's — rather than the next stage's arrival, because the beat in between is
            // the gate wait, and that is the natural "put the phone down" point. A phone put down
            // at the door must already be saved.
            //
            // The snapshot describes the stage the player is about to play, so the next one (rule
            // 3) — and it is taken here, upstream of the recompose that happens three phases later
            // at the end of Transition, which is what makes a resumed run compose byte-identical
            // waves (rule 5). Nothing draws during Clear, Gate or Transition: the director's queue
            // is spent, so MaybeTelegraph returns before its one draw, and StageFlowTests'
            // Tick_DrawsNoRandomOutsideComposition is the assertion from the other side.
            //
            // After the IsModeComplete check above, deliberately (rule 6): a finite mode that has
            // just cleared its final stage is a run that is over, and a snapshot of it would be a
            // resume into a stage the mode does not have. Inert while Descent is endless, and
            // written anyway for M2-10 rule 14's reason.
            if (stageCleared)
            {
                State.Combat.SteadyAim.OnMoved();
                State.Combat.HitAndRun.Reset();
                State.Combat.ResetSecondWind();
                State.Status.Reset();
                _recorder.Take(State, _flow.Stage + 1);
            }
        }

        // UI-01c rule 4: what the stage still holds, copied once a tick for StageIndex's reason — the
        // state does not hold the director, and a HUD polling the number reads it as it polls the
        // cooldowns. After the flow, so a boundary that has just cleared the arena and the director
        // reads 0 on the tick it happened rather than a tick later; and outside the flow's block, so a
        // mode with nothing to compose still counts its living.
        State.EnemiesLeft = State.Enemies.LivingCount() + _director.Unspawned;

        TickBody(snapshot, stageArrived);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public bool DebugSpawnBuriedKing(IReadOnlyList<Vector3> openGround)
    {
        if (!IsRunning || State.Arena != null || openGround is null || State.EnemiesLeft > 0)
        {
            return false;
        }

        EnemySystem enemies = State.Enemies;
        foreach (EnemyAgent agent in enemies.Registry.Alive)
        {
            if (agent.IsAlive)
            {
                return false;
            }
        }

        if (enemies.Registry.AliveCount == enemies.Registry.Capacity)
        {
            return false;
        }

        Vector3 spawn = default;
        float best = float.PositiveInfinity;
        for (int i = 0; i < openGround.Count; i++)
        {
            Vector3 delta = openGround[i] - State.PlayerPosition;
            float distance = new Vector2(delta.X, delta.Z).Length();
            if (distance >= 4f && MathF.Abs(distance - 7f) < best)
            {
                spawn = openGround[i];
                best = MathF.Abs(distance - 7f);
            }
        }

        if (!float.IsFinite(best))
        {
            return false;
        }

        enemies.SpawnBuriedKingPrototype(spawn);
        return true;
    }

    /// <summary>Development overlay command; uses the same core rules as future skills.</summary>
    public bool DebugEnemyStatus(int enemyId, ContentId status)
    {
        if (State is null)
        {
            return false;
        }
        return status.Value switch
        {
            EnemyStatuses.StunnedKey => State.Enemies.Stun(enemyId, 3f),
            EnemyStatuses.RootedKey => State.Enemies.Root(enemyId, 3f),
            EnemyStatuses.SlowedKey => State.Enemies.Slow(enemyId, 0.5f, 3f),
            EnemyStatuses.PoisonedKey => DebugPoison(enemyId),
            _ => false,
        };
    }

    /// <summary>Three stacks of 4 dps for 4 s.</summary>
    private bool DebugPoison(int enemyId)
    {
        bool applied = false;

        for (int i = 0; i < 3; i++)
        {
            applied = State.Enemies.Poison(enemyId, 4f, 4f);
        }

        return applied;
    }
#endif

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// A forward, and the shortest method here on purpose: everything a report has to be sceptical
    /// about — whether a swing is owed an answer at all, duplicate ids, ids that have since died —
    /// belongs to the object that asked the question, and putting any of it here would split one
    /// rule across two classes. This one adds only what it alone knows: that there is a run, and
    /// what time it is.
    /// </para>
    /// <para>
    /// Damage lands at <see cref="RunState.Time"/> — the simulated clock as of the last
    /// <see cref="Tick"/> — rather than at some interpolated moment between ticks, for the reason
    /// <see cref="FocusTarget"/> gives: a fact arrives between frames, and core has exactly one
    /// clock. The lag is at most one frame and it is the same lag the i-frames and the Aegis
    /// recharge are already measured against, which matters more than being right to the
    /// millisecond about a swing nobody can see the timing of.
    /// </para>
    /// </remarks>
    public void ReportConeHits(ReadOnlySpan<int> enemyIds)
    {
        RequireRunning(nameof(ReportConeHits));

        State.Combat.ResolveConeHits(enemyIds, State.Time, State.Enemies);
    }

    public void ReportBindAnchor(int targetId, bool hit, Vector3 point)
    {
        RequireRunning(nameof(ReportBindAnchor));
        _binds.ReportAnchor(targetId, hit, point);
    }

    public void ReportShardbackStop(in ShardbackStop report)
    {
        RequireRunning(nameof(ReportShardbackStop));
        if (report.IsValid && State.Enemies.Registry.TryGet(report.BossId, out EnemyAgent agent) && agent.IsAlive
            && agent.Behaviour is BossBehaviour boss && !boss.IsInBeat
            && boss.Inner is IShardbackProbeListener listener)
        {
            listener.OnShardbackStop(report);
        }
    }

    public void ReportLaneStop(int enemyId, bool hit, float distance)
    {
        RequireRunning(nameof(ReportLaneStop));
        if (State.Enemies.Registry.TryGet(enemyId, out EnemyAgent agent) && agent.IsAlive
            && agent.Behaviour is BossBehaviour boss && boss.Inner is ILaneStopListener listener)
        {
            listener.OnLaneStop(hit, distance);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// A forward, for the reason <see cref="ReportConeHits"/> is one: every rule about which reports
    /// count — the window, the per-dash dedupe, whether an id is still breathing — belongs to the
    /// object that started the dash. This one adds the clock, and the clock is the same one a swing
    /// lands on: <see cref="RunState.Time"/> as of the last <see cref="Tick"/>, at most a frame
    /// behind the sweep that produced the report and measured against the same simulated seconds the
    /// dash's own window was.
    /// </para>
    /// <para>
    /// Unlike <see cref="ReportConeHits"/>, several of these per dash is the normal case rather than
    /// a mistake — see the port.
    /// </para>
    /// </remarks>
    public void ReportChargeHits(ReadOnlySpan<int> enemyIds)
    {
        RequireRunning(nameof(ReportChargeHits));

        State.Combat.ResolveChargeHits(enemyIds, State.Time, State.Enemies);
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// Resolved against the enemies as of the last <see cref="Tick"/>, because a command lands
    /// before the frame it belongs to is built (<c>RunTicker</c>'s command phase). Those positions
    /// are therefore up to one frame old — at most a couple of centimetres of walking against a 3 m
    /// tap radius, which no thumb can tell apart from exact. The alternative, running commands
    /// after the ingest, would put the tap *after* the tick it should have influenced and cost a
    /// whole frame of latency on the one input the player expects to be instant.
    /// </para>
    /// <para>
    /// Throws rather than no-ops when nothing is running, unlike <see cref="End"/>: ending a run
    /// that never started is scope teardown being tidy, while commanding one is an input adapter
    /// that is listening when it should not be.
    /// </para>
    /// </remarks>
    public void FocusTarget(Vector3 worldPoint)
    {
        RequireRunning(nameof(FocusTarget));
        if (CommandsHeld)
            return;

        State.Combat.FocusAt(worldPoint, State.Enemies.Registry.Alive);
    }

    /// <inheritdoc />
    public void ClearFocus()
    {
        RequireRunning(nameof(ClearFocus));
        if (CommandsHeld)
            return;

        State.Combat.ClearFocus();
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// A press is <em>recorded</em>, never acted on. Nothing about the dash happens here: whether it
    /// fires at all, which way it goes and whether the press is still worth honouring are all
    /// decided on the next <see cref="Tick"/>, by the one object holding CC §5's clock. The reason
    /// is <c>Targeter.Focus</c>'s: a thumb lands between ticks, and a command that resolved itself
    /// where it arrived would put a gameplay decision at whatever point in the frame the input
    /// system happened to read the screen.
    /// </para>
    /// <para>
    /// Stamped with <see cref="RunState.Time"/>, which is the clock the input buffer is measured
    /// against — so a press is at most one frame older than it says it is, and the 0.15 s it stays
    /// live is 0.15 s of simulated time rather than of a wall clock that keeps running while the
    /// game is paused.
    /// </para>
    /// </remarks>
    public bool SetRide(bool requested)
    {
        RequireRunning(nameof(SetRide));
        return !CommandsHeld && State.Pets != null && (!requested || !State.Combat.IsDead)
            && State.Pets.SetRide(requested, State.Time);
    }

    public void MovementSkill()
    {
        RequireRunning(nameof(MovementSkill));
        if (CommandsHeld)
            return;

        if (!State.Combat.IsHeld && !State.Motor.IsHeld && State.Pets?.EnteringApex != true)
        {
            State.Combat.RequestMovementSkill(State.Time, State.Pets);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// <b>Acted on where it arrives, unlike <see cref="MovementSkill"/> above</b>, and the asymmetry
    /// is CC §6.2 against CC §5 rather than an inconsistency. The dash is <em>recorded</em> because
    /// it needs a direction core has not sampled yet and a buffer that survives a cooldown ending
    /// mid-frame; a skill cast needs neither — its effects land on the player's own stats, there is
    /// no aim, and an early tap is refused rather than kept. So there is nothing for a deferral to
    /// wait for, and deferring anyway would put the cast a frame after the tap for no gain.
    /// </para>
    /// <para>
    /// Stamped with <see cref="RunState.Time"/>, which is the clock the cooldown was scheduled
    /// against — so a tap arriving between ticks is measured against the same simulated seconds the
    /// runner's own <c>Tick</c> uses, rather than against a wall clock that keeps running while the
    /// game is paused.
    /// </para>
    /// </remarks>
    public void CastSkillNow(ContentId skillId)
    {
        RequireRunning(nameof(CastSkillNow));
        if (CommandsHeld)
            return;
        State.Skills.CastNow(skillId, State.Time);
    }

    public void CastSkill(int slot)
    {
        RequireRunning(nameof(CastSkill));
        if (CommandsHeld)
            return;

        // The return is deliberately dropped. A cooling slot answers false and that is an ordinary
        // early tap (CC §6.2 draws it at 40 % opacity), not something an input adapter can act on —
        // and a command that returned a bool would be a command asking for an answer, which is the
        // one thing ADR-0003 says this direction does not do. A view that wants to know draws
        // `RunState.IsSkillReady`.
        State.Skills.CastSlot(slot, State.Time);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Straight through, with no tick in between: this changes no clock and starts nothing, so there
    /// is no moment in the frame it needs to be at. The one thing it does that the player can see is
    /// publish <c>SkillAutoCastChanged</c>, and a screen redrawing from that wants it on the tap
    /// rather than on the next frame.
    /// </remarks>
    public void SetAutoCast(ContentId skillId, bool auto)
    {
        RequireRunning(nameof(SetAutoCast));
        if (CommandsHeld)
            return;

        State.Skills.SetAutoCast(skillId, auto);
    }

    /// <inheritdoc />
    /// <remarks>
    /// A read rather than a command, so it answers <see langword="false"/> outside a run instead of
    /// throwing: <c>RunTicker</c> polls it every frame and is still an <c>ITickable</c> after a run
    /// has ended.
    /// </remarks>
    public bool IsLevelUpPending => IsRunning && State.IsLevelUpPending;

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="IsLevelUpPending"/>'s reasoning — a read, false outside a run.
    /// </remarks>
    public bool HasOffer => IsRunning && State.HasOffer;

    /// <inheritdoc />
    /// <remarks>
    /// <b>The stream is this session's <c>Offers</c> and no other</b> (ADR-0011), handed in here
    /// rather than held by the flow so that the one object which owns the run's randomness stays the
    /// one that hands it out — <c>SpawnDirector.Tick</c>'s shape, one module over.
    /// </remarks>
    public void OpenLevelUp()
    {
        RequireRunning(nameof(OpenLevelUp));

        // Null for a class with no tree, which is every run in this build: the level stays banked
        // and nothing draws, pauses or throws (rule 5).
        State.LevelUp?.Open(_random.Offers);
    }

    /// <inheritdoc />
    /// <remarks><see cref="IsLevelUpPending"/>'s reasoning — a read, zero outside a run.</remarks>
    public int SkillPoints => IsRunning ? State.SkillPoints : 0;

    public void ChoosePath(ContentId pathId)
    {
        if (!IsRunning || CommandsHeld || !State.IsPathChoiceOpen)
        {
            return;
        }

        for (int i = 0; i < State.PathCandidates.Count; i++)
        {
            if (State.PathCandidates[i] == pathId)
            {
                State.Path.Choose(pathId);
                return;
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Throws rather than no-ops when the class has no tree or the mode draws, for
    /// <see cref="ChooseOffer"/>'s reason: a view reporting a tap on a node that cannot be bought.
    /// <c>LevelUpFlow.Take</c> asks the tree before it spends, so a refused node keeps its point.
    /// </remarks>
    public void TakeNode(ContentId id)
    {
        RequireRunning(nameof(TakeNode));
        if (CommandsHeld)
            return;

        if (State.LevelUp is null)
        {
            throw new InvalidOperationException(
                "This run's class has no tree, so there is no node to take. A view sent TakeNode "
                    + "without a tree to send it for.");
        }

        State.LevelUp.Take(id);
    }

    /// <inheritdoc />
    /// <remarks>
    /// <b>No-op outside a run and on a class with no tree</b>, where <see cref="OpenLevelUp"/> throws:
    /// <c>RunTicker</c> asks this every frame a point is banked and is still an <c>ITickable</c>
    /// after a run has ended. It draws nothing, so it needs no ordering against the boundary
    /// snapshot — only that it is not inside a tick, which the frame loop guarantees.
    /// </remarks>
    public void SettleFullTree()
    {
        if (IsRunning)
        {
            State.LevelUp?.Settle();
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Throws rather than no-ops when the class has no tree, unlike <see cref="OpenLevelUp"/>: an
    /// open call is the frame loop asking a standing question, where this one is a view reporting a
    /// tap on a card that cannot exist.
    /// </remarks>
    public void ChooseOffer(int index)
    {
        RequireRunning(nameof(ChooseOffer));

        if (State.LevelUp is null)
        {
            throw new InvalidOperationException(
                "This run's class has no tree, so no offer can ever be open and there is nothing to "
                    + "choose. A view sent ChooseOffer without a card to send it for.");
        }

        State.LevelUp.Choose(index, _random.Offers);
    }

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="IsLevelUpPending"/>'s reasoning — a read, false outside a run — with the fourth
    /// term <c>RunState.IsSplashPending</c> carries: no offer may be on the table, or the splash
    /// screen would open over a level-up's second card and the two would want one <c>RunPause</c>.
    /// </remarks>
    public bool IsSplashPending => IsRunning && State.IsSplashPending;

    /// <inheritdoc />
    /// <remarks><see cref="HasOffer"/>'s reasoning — a read, false outside a run.</remarks>
    public bool IsSplashOpen => IsRunning && State.IsSplashOpen;

    /// <inheritdoc />
    /// <remarks>
    /// <b>Guarded on the same read the frame loop polls, rather than forwarded blind</b>, which is
    /// where this differs from <see cref="OpenLevelUp"/>: that one is idempotent inside the flow and
    /// this one has a term the flow cannot see — an offer on the table belongs to a different screen
    /// holding a pause that admits one holder. Null for a class with no tree, which is the same
    /// silence <see cref="OpenLevelUp"/> keeps (M3-08a rule 5).
    /// <para>
    /// It consumes no stream: CH §5.4's moment offers every candidate in catalog order, so there is
    /// nothing here for a second call to spend (rule 4).
    /// </para>
    /// </remarks>
    public void OpenSplash()
    {
        RequireRunning(nameof(OpenSplash));

        if (State.IsSplashPending)
        {
            State.Splash.Open();
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Throws rather than no-ops when the class has no tree, unlike <see cref="OpenSplash"/>, for
    /// <see cref="ChooseOffer"/>'s reason: an open call is the frame loop asking a standing question,
    /// where this one is a view reporting a tap on a card that cannot exist.
    /// </remarks>
    public void ChooseSplash(ContentId characterId, int branch)
    {
        RequireRunning(nameof(ChooseSplash));

        if (State.Splash is null)
        {
            throw new InvalidOperationException(
                "This run's class has no tree, so CH §5.4's moment can never open and there is "
                    + "nothing to choose. A view sent ChooseSplash without a screen to send it for.");
        }

        State.Splash.Choose(characterId, branch);
    }

    /// <inheritdoc />
    /// <remarks><see cref="IsSplashOpen"/>'s reasoning — a read, false outside a run.</remarks>
    public bool IsSanctumOpen => IsRunning && State.IsSanctumOpen;

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// Stamped with <see cref="RunState.Time"/>, the clock the flow's phases are measured on — a tap
    /// between ticks is at most a frame older than it says, the lag every command already has.
    /// </para>
    /// <para>
    /// <b>The flag is cleared here and not left to the next tick</b>, so a frame loop asking
    /// <see cref="IsSanctumOpen"/> straight after the tap is told the truth rather than the last
    /// frame's (M6-02a rule 4). A run with no flow — a mode with nothing to compose — can never be in
    /// the shop, so it refuses the call for the same reason the flow would.
    /// </para>
    /// </remarks>
    public void LeaveSanctum()
    {
        RequireRunning(nameof(LeaveSanctum));

        if (_flow is null)
        {
            throw new InvalidOperationException(
                "This run's mode composes no stages, so it has no Sanctum to leave. A view sent "
                    + "LeaveSanctum without a screen to send it for.");
        }

        _flow.LeaveSanctum(State.Time);

        State.IsSanctumOpen = false;
    }

    /// <inheritdoc />
    /// <remarks>A read: zero outside a run and for a class with no shop.</remarks>
    public int PriceOf(SanctumService service) => IsRunning ? State.SanctumPriceOf(service) : 0;

    /// <inheritdoc />
    /// <remarks>
    /// A read: false outside a run, for a class with no shop, and whenever the Sanctum is not open —
    /// see <see cref="RequireShopOpen"/> for why that last term is here.
    /// </remarks>
    public bool CanBuy(SanctumService service) => IsRunning && State.CanBuySanctum(service);

    /// <inheritdoc />
    public void Buy(SanctumService service)
    {
        RequireRunning(nameof(Buy));
        RequireShopOpen(nameof(Buy));

        if (State.IsFreePick && RunState.ActsOnOffers(service))
        {
            throw FreePickRefusal(service.ToString());
        }

        State.Shop.Buy(service);
    }

    /// <inheritdoc />
    public void Banish(ContentId skillId)
    {
        RequireRunning(nameof(Banish));
        RequireShopOpen(nameof(Banish));

        if (State.IsFreePick)
        {
            throw FreePickRefusal(nameof(Banish));
        }

        State.Shop.Banish(skillId);
    }

    /// <inheritdoc />
    /// <remarks>
    /// A read: zero outside a run, for a class with no shop, and for a free run, whatever the buffer
    /// (UI-03a rule 7).
    /// </remarks>
    public int BanishableInto(Span<ContentId> destination) =>
        IsRunning && State.Shop is not null && !State.IsFreePick
            ? State.Shop.BanishableInto(destination)
            : 0;

    /// <summary>
    /// What a free run answers a Reroll or a Banish with: both act on offers, and it has none
    /// (UI-03a rule 7). <c>CanBuy</c> says so first, so reaching here is a screen offering what the
    /// run refuses.
    /// </summary>
    private static InvalidOperationException FreePickRefusal(string service) => new InvalidOperationException(
        $"{service} acts on the offers a level-up draws, and this mode has a free pick: it banks "
            + "points and draws nothing. CanBuy answers false for it, so reaching here is a screen "
            + "offering what the run refuses.");

    /// <summary>
    /// Refuses a purchase outside the Sanctum, or in a run with no shop.
    /// </summary>
    /// <remarks>
    /// <b>AR §18.1's boundary row is what makes this a rule rather than a courtesy.</b> The snapshot
    /// is taken on entering <c>Clear</c>, before the Sanctum opens, so everything bought in the
    /// Sanctum is rolled back by a kill before the next clear — the row says so and means it. A
    /// purchase made mid-stage would instead be written by the next clear's snapshot like any other
    /// change, and the two would disagree about what an app kill undoes. Refused here, the shop is
    /// the only place Essence is spent and the row's reasoning covers every purchase.
    /// </remarks>
    private void RequireShopOpen(string member)
    {
        if (State.Shop is null)
        {
            throw new InvalidOperationException(
                $"This run's class has no tree, so it has no Sanctum shop. A view sent {member} "
                    + "without a screen to send it for.");
        }

        if (!State.IsSanctumOpen)
        {
            throw new InvalidOperationException(
                $"The Sanctum is not open, so nothing can be bought. {member} is a tap on the "
                    + "Sanctum's screen, which exists only between a stage's clear and its door "
                    + "(M6-02a).");
        }
    }

    /// <inheritdoc />
    public void End()
    {
        // A no-op rather than a throw, so RunScope's disposal can call it without first asking
        // whether a run got as far as starting.
        if (!IsRunning || State.Arena?.Stopped == true)
        {
            return;
        }

        bool leaveCombat = State.ArenaPhase == ArenaRunPhase.Combat && State.ArenaOutcome != ArenaOutcome.None;
        State.Arena?.Dispose();
        if (leaveCombat)
            RetireArenaWorld();
        _killshot.Clear();
        _whirlwind.Clear();
        _shades.Clear();
        _hawk.Clear();
        State.Combat.AxeMaster?.Clear();
        State.Combat.ClearDervish();
        if (State.Combat.Charge.IsWindGlide)
        {
            State.Motor.Stop();
        }
        State.Combat.EndStormRun();
        State.Combat.ClearEchoes();
        State.Combat.ResetDecoy();
        State.Pets?.EndApex(ApexExitReason.RunEnded);
        _events.Publish(new RunEnded(State.Time));

        IsRunning = false;

        // Cleared without announcing a despawn each, and after RunEnded rather than before: the
        // scope is going away and with it every subscriber a despawn could reach, so 64 farewell
        // events would be noise — while a listener handling RunEnded can still read the census
        // that was live when the run finished.
        State.Enemies.Clear();

        // The same moment and the same silence, for the same reason. It also drops whatever rings
        // were in flight: a telegraph is a promise to the player, and there is no longer a player
        // to keep it to.
        _director?.Clear();

        // And the shots that were still in the air, silently again. A bolt that landed on an ended
        // run would hurt a corpse and publish an impact into a scope that is being torn down.
        State.Projectiles.Clear();

        // And whatever a cast was still holding — forgotten rather than taken back, for the same
        // sentence: there is nothing left to take it off, and an expiry announced here would reach a
        // view that is being destroyed (M3-11a-ii rule 8).
        _timed.Clear();
        State.Combat.HitAndRun.Reset();
        State.Status.Reset();

        // And the ground a cast put down, forgotten in the same silence and for the same sentence.
        // This is the *only* caller — a stage boundary deliberately leaves a zone standing and
        // pulsing, which is the mirror of M2-10's rule that a door heals nobody (M3-11b).
        State.Zones.Clear();
        _traps.Clear();

        // And the corpses a Shroudstep left standing, in the same silence — but *not* for the
        // zone's reason, and the difference is the line (M5-03 rule 9). A zone is the player's own
        // and deliberately survives a stage boundary; a decoy is a taunt aimed at bodies the
        // boundary has just taken out of the world, so StageFlow.Advance clears it too. It has to:
        // a decoy stands for 3 s against a boundary's 2 s of gate and arrival, which makes it the
        // one thing on the floor that can genuinely cross one — the projectiles' reason exactly.
        State.Lures.Clear();

        // And the army, in the same silence and for the run's own reason: a Wight lives twenty
        // seconds, so at the end of a run there is always one standing if any were raised, and a
        // system left full would hand the next run's first tick an army the player did not earn.
        // Null for every class but the Gravecaller.
        //
        // **And a stage boundary is swept too, as of M5-04b** — `StageFlow.Advance`, beside the
        // decoys and for their sentence ([ledger row 9](../../../../Docs/plan/ROADMAP.md)). Twenty
        // seconds against a boundary's two seconds of gate and arrival makes a Wight the one body in
        // the game that can genuinely cross one, which is the decoy's problem at seven times the
        // duration. Rise is what made it reachable, which is why the sweep lands in the task that
        // ships Rise rather than in the one that shipped the body.
        State.Minions?.Clear();
        State.Pets?.Clear();

        // And the ground the boss made dangerous, in the same silence — but **not** for the zone's
        // reason, and the difference is worth the line (M4-02). A zone is the player's own and
        // deliberately survives a stage boundary; a ring belongs to a body the boundary has just
        // taken out of the world. **No boundary sweep is needed all the same**, and that is
        // arithmetic rather than luck: a ring lives at most `MaxRadius / Speed` — 0.875 s at the
        // shipped numbers — and a crack at most its arm plus its open window, both of which are
        // over well inside the two seconds of gate and arrival a boundary already costs (M2-10).
        // The day either is authored longer than that, this line gains a sibling in StageFlow.
        _shockwaves.Clear();
        _fissures.Clear();
        _lanes.Clear();
        _thorns.Clear();
    }

    private void RetireArenaWorld()
    {
        State.Enemies.RetireWave();
        State.Projectiles.RetireWave();
        _shades.RetireCrossfire();
        State.Zones.RetireAttacks();
        _traps.Clear();
        _shockwaves.Clear();
        _fissures.Clear();
        _lanes.Clear();
        _thorns.Clear();
        _killshot.Clear();
        _whirlwind.Clear();
        _hawk.CancelDive(State.Time);
        State.Pets?.RetireTargets();
        State.Combat.RetireTargets();
        _events.Publish(new ArenaWorldRetired(State.ArenaWave));
    }

    /// <summary>
    /// Moves the player each frame, including steerable Glide. Fixed dashes own the body separately.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Two instructions about where the character goes, and never both at once.</b> A
    /// <see cref="ChargeIntent"/> has already told the body to travel 10 m in a fixed direction over
    /// 0.22 s; a <see cref="PlayerMoveIntent"/> alongside it would be a second opinion arriving
    /// sixty times a second, and the body would have to invent a rule about which of them core
    /// meant. So for the length of the dash core says nothing about movement at all, and the motor
    /// is not ticked either — it would be integrating a stick nobody is being moved by.
    /// </para>
    /// <para>
    /// <b>The tick the dash ends on stops the motor and moves nowhere.</b> A suspended motor still
    /// holds whatever velocity it had when the dash began, and letting that out would fling the
    /// character on for another frame at the speed they were running before they dodged. So
    /// <c>Stop</c> first, and the intent that goes out carries the zero — one frame at rest, which
    /// is 16 ms nobody can feel, against a carry-over everybody can. Acceleration resumes from rest
    /// on the next tick, which is what CC §2.4's 0.06 s ramp is for.
    /// </para>
    /// <para>
    /// The facing survives all of it. <c>PlayerMotor.Stop</c> leaves it alone on purpose, and
    /// nothing here turns the character round: a dash that ended with the body snapping back to
    /// where it was looking before would undo the one thing the player just committed to.
    /// </para>
    /// <para>
    /// Exactly one <see cref="PlayerMoveIntent"/> per tick otherwise, including when the stick is
    /// centred — the body needs the deceleration velocity just as much as the acceleration one, and
    /// a tick that emitted nothing would leave the view applying whatever it last read.
    /// </para>
    /// </remarks>
    private void TickBody(WorldSnapshot snapshot, bool stageArrived)
    {
        ChargeSkill charge = State.Combat.Charge;
        if (charge.IsWindGlide && (State.Motor.IsHeld || State.Combat.IsHeld))
        {
            State.Combat.CancelGlide();
        }

        if (State.Combat.IsHeld)
        {
            State.Motor.Stop();
            _intents.PlayerMove(new PlayerMoveIntent(State.Motor.Velocity, State.Motor.Facing));
            return;
        }

        if (charge.GlideSeconds > 0f)
        {
            _intents.PlayerMove(State.Motor.TickGlide(snapshot.Dt, snapshot.MoveInput,
                State.Combat.FaceDirection, charge));
            if (!charge.IsActive)
            {
                _events.Publish(new WindGlideLanded());
                State.Combat.Dervish?.Barrier.Land(charge.GlideEndsAt, State.Time);
            }
            return;
        }

        if (charge.IsActive && !charge.IsWindGlide)
        {
            _wasCharging = true;
            return;
        }

        if (_wasCharging || stageArrived)
        {
            // StageArrived has already teleported the view. This snapshot still describes the old room.
            _wasCharging = false;

            State.Motor.Stop();
        }
        else
        {
            // The character now looks at what it is aiming at. Null when there is nothing to aim
            // at, which the motor reads as "face the way you are moving" — M0's behaviour, still
            // correct for an empty arena.
            Vector2 move = snapshot.MoveInput;
            if (_flow is not null && _flow.TryEntryInput(snapshot, out Vector2 entryInput))
            {
                move = entryInput;
            }

            if (State.Pets?.Ride is { Mounted: true } ride)
            {
                State.Motor.TickMounted(snapshot.Dt, State.Time, move, ride);
            }
            else
            {
                State.Motor.Tick(snapshot.Dt, move, State.Combat.FaceDirection);
            }
        }

        _intents.PlayerMove(new PlayerMoveIntent(State.Motor.Velocity, State.Motor.Facing));
    }

    /// <summary>
    /// GD §14.1's payout for the stage the run is at, published as <see cref="ShardsAwarded"/>. The
    /// one body behind both ways a run is paid — a death and a finished mode (UI-11c rule 1) — so
    /// the two cannot disagree about the arithmetic.
    /// </summary>
    /// <remarks>
    /// GD §14.1's third term (M6-09a rule 6): the ids rather than a count, because ShardWriter has
    /// to add them to the profile's set. The copy is the one allocation on a run-ending tick, sized
    /// to what was actually met — and none at all for a returning player, who meets nothing new.
    /// </remarks>
    private void PublishPayout()
    {
        ModeSpec mode = _catalog.Mode(State.ModeId);
        // Payout counts stages below depth. A completed mode has also left its final stage.
        int depth = _flow?.IsModeComplete == true ? State.StageIndex + 1 : State.StageIndex;

        int met = ShardPayout.NewArchetypes(
            depth, mode, _archetypesAlreadyMet, _newArchetypeScratch);

        ContentId[] newArchetypes = met == 0
            ? Array.Empty<ContentId>()
            : _newArchetypeScratch.AsSpan(0, met).ToArray();

        _events.Publish(new ShardsAwarded(
            ShardPayout.For(depth, mode, _archetypesAlreadyMet),
            depth,
            ShardPayout.BossesKilled(depth, mode),
            newArchetypes,
            State.ModeId));
    }

    /// <summary>
    /// Refuses a run whose plan or roster names an archetype nobody authored, before anything about
    /// the run has been announced.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The roster is walked too, not only the plan</b>, and that is the half worth arguing for.
    /// The plan fails on the first frame either way, because <c>SpawnAll</c> would hit it
    /// immediately; the roster is what M2-05's director spawns from, so an unauthored archetype
    /// there would otherwise surface forty seconds into a run as a wave that threw — at a moment
    /// that looks like a director bug and points at nothing. A mode's schedule is a statement of
    /// intent (M2-02 rule 10: Descent ships with Husk alone until M2-06 authors the other two),
    /// and this is what makes the gap between intent and content loud instead of mysterious.
    /// </para>
    /// <para>
    /// <c>TryGetEnemy</c> rather than <c>Enemy</c>, so the message can say <em>where</em> the
    /// stranger was named. The catalog's own "no enemy with id 'x'" is true and unhelpful when
    /// three different lists could have held it.
    /// </para>
    /// </remarks>
    private void RequireAuthored(SpawnPlan plan, ModeSpec mode)
    {
        for (int i = 0; i < plan.Initial.Count; i++)
        {
            RequireArchetype(plan.Initial[i].SpecId, $"the spawn plan's entry {i}");
        }

        for (int i = 0; i < mode.Roster.Count; i++)
        {
            RequireArchetype(mode.Roster[i].SpecId, $"'{mode.Id}'s roster");
        }

        // **And the boss roster, for the enemy roster's reason one milestone later** (M4-02). A
        // mode saying *every 5th* against a boss nobody has authored is a run that plays perfectly
        // for four stages and then throws out of `ContentCatalog.Boss` on the fifth — a hundred
        // seconds in, at a moment that looks like a director bug. Checked here, it is a refusal
        // before anything has been announced, naming the mode and the id.
        for (int i = 0; i < mode.BossRoster.Count; i++)
        {
            ContentId bossId = mode.BossRoster[i].BossId;

            if (!_catalog.TryGetBoss(bossId, out BossSpec boss))
            {
                throw new KeyNotFoundException(
                    $"No boss with id '{bossId}' in the catalog, and '{mode.Id}'s boss roster "
                        + "names it. Nothing about this run has been announced; add a "
                        + "BossDefinition to BootScope's boss list or correct the id.");
            }

            // And the body it wears, through the same door every other archetype goes through: a
            // boss whose EnemySpecId nobody authored fails one layer deeper and names the enemy
            // rather than the boss.
            RequireArchetype(boss.EnemySpecId, $"'{bossId}'");

            // **And what it fights with** (JG-04c rule 2). A boss the catalog holds and no
            // behaviour drives would stand on its fifth stage and never attack.
            if (!_bossBehaviours.ContainsKey(bossId))
            {
                throw new KeyNotFoundException(
                    $"No behaviour for the boss '{bossId}', and '{mode.Id}'s boss roster names it. "
                        + "Nothing about this run has been announced; add it to RunSession's "
                        + "_bossBehaviours or correct the id.");
            }
        }
    }

    /// <summary>Refuses one archetype id the catalog does not hold, naming who asked for it.</summary>
    private void RequireArchetype(ContentId specId, string source)
    {
        if (_catalog.TryGetEnemy(specId, out _))
        {
            return;
        }

        throw new KeyNotFoundException(
            $"No enemy with id '{specId}' in the catalog, and {source} names it. Nothing about "
                + "this run has been announced; add an EnemyDefinition to BootScope's enemy list "
                + "or correct the id.");
    }

    /// <summary>
    /// Refuses a tree that aims a <see cref="ModifyStat"/> at <see cref="StatTarget.Minions"/> when
    /// the class raises none, naming the node and the class (M5-06a rule 5).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Both lists, take and cast, for <c>SkillTree.RequireHandlers</c>' reason: an Active's cast
    /// effects are applied by M3-06's runner rather than by <c>Take</c>, so a node whose
    /// <em>cast</em> carries the mistake would otherwise survive the pick and die on the first
    /// firing — later still than the moment this exists to move it off.
    /// </para>
    /// <para>
    /// A walk of at most twenty-seven nodes, once, at <c>Start</c>. It allocates the enumerators a
    /// <c>foreach</c> over <see cref="IReadOnlyList{T}"/> costs, which is fine here and nowhere in a
    /// frame: this runs once per run, on the path that is already building a tree.
    /// </para>
    /// </remarks>
    private static void RequireNoMinionTarget(TreeRules rules, ContentId characterId)
    {
        IReadOnlyList<SkillBranchSpec> branches = rules.Tree.Branches;

        for (int b = 0; b < branches.Count; b++)
        {
            SkillBranchSpec branch = branches[b];

            // Tiers are numbered from 1 (CH §5), which SkillBranchSpec.Tier refuses a zero for.
            for (int t = 1; t <= branch.TierCount; t++)
            {
                IReadOnlyList<ContentId> tier = branch.Tier(t);

                for (int n = 0; n < tier.Count; n++)
                {
                    SkillSpec spec = rules.Skill(tier[n]);

                    RequireNoMinionTarget(spec, spec.Effects, "takes", characterId);

                    if (spec.Active is not null)
                    {
                        RequireNoMinionTarget(spec, spec.Active.OnCast, "casts", characterId);
                    }
                }
            }
        }
    }

    private static void RequireNoMinionTarget(
        SkillSpec spec,
        IReadOnlyList<IEffect> effects,
        string when,
        ContentId characterId)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i] is not ModifyStat modify || modify.Target != StatTarget.Minions)
            {
                continue;
            }

            throw new ArgumentException(
                $"'{spec.Id}' {when} a ModifyStat aimed at {StatTarget.Minions}, and "
                    + $"'{characterId}' has no MinionSpec — so there is no minion recipe for it to "
                    + "move. The run is refused here rather than at the moment the node is picked, "
                    + "because EffectRegistry.CanApply keys on an effect's type and a target is a "
                    + "field on one. Nothing about this run has been announced.",
                nameof(characterId));
        }
    }

    /// <summary>
    /// Refuses a tree whose <see cref="ModifyStat"/> aims at a player number this run does not have,
    /// naming the node and the stat (RS-03b rule 7).
    /// </summary>
    /// <remarks>
    /// <see cref="RequireNoMinionTarget(TreeRules, ContentId)"/>'s walk — every node, take and cast —
    /// asking <c>SplashFlow</c>'s third question of the class's own tree. Player-aimed only: a
    /// <see cref="StatTarget.Minions"/> node is the walk above's, and a <see cref="StatTarget.Self"/>
    /// node is aimed at whoever casts it.
    /// </remarks>
    private static void RequireOwnAddresses(TreeRules rules, PlayerStats player, ContentId characterId)
    {
        IReadOnlyList<SkillBranchSpec> branches = rules.Tree.Branches;

        for (int b = 0; b < branches.Count; b++)
        {
            SkillBranchSpec branch = branches[b];

            for (int t = 1; t <= branch.TierCount; t++)
            {
                IReadOnlyList<ContentId> tier = branch.Tier(t);

                for (int n = 0; n < tier.Count; n++)
                {
                    SkillSpec spec = rules.Skill(tier[n]);

                    RequireOwnAddresses(spec, spec.Effects, "takes", player, characterId);

                    if (spec.Active is not null)
                    {
                        RequireOwnAddresses(spec, spec.Active.OnCast, "casts", player, characterId);
                    }
                }
            }
        }
    }

    private static void RequireOwnAddresses(
        SkillSpec spec,
        IReadOnlyList<IEffect> effects,
        string when,
        PlayerStats player,
        ContentId characterId)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i] is not ModifyStat modify
                || modify.Target != StatTarget.Player
                || player.Has(modify.Stat))
            {
                continue;
            }

            throw new ArgumentException(
                $"'{spec.Id}' {when} a ModifyStat aimed at {modify.Stat}, and '{characterId}' has no "
                    + "such number — its PlayerStats answers Has false. The run is refused here rather "
                    + "than at the moment the node is picked, where SkillTree.Take would throw after "
                    + "recording it (RS-03b rule 7). Nothing about this run has been announced.",
                nameof(characterId));
        }
    }

    /// <summary>
    /// Refuses a command or a fact that arrived outside a run, naming what arrived.
    /// </summary>
    /// <remarks>
    /// Named rather than generic, because these reach here from different adapters and
    /// "FocusTarget was called with no run running" points straight at whichever one is listening
    /// when it should not be.
    /// </remarks>
    private void RequireRunning(string member)
    {
        if (IsRunning)
        {
            return;
        }

        throw new InvalidOperationException(
            $"{member} was called with no run running. Player commands and physical facts both " +
            "belong to a live run — the input map is disabled outside one and the ticker stops " +
            "reporting — so this is a wiring mistake rather than something the player or the " +
            "world did.");
    }
}
