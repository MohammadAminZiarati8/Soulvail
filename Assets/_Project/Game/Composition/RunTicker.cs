using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Views;
using UnityEngine;
using VContainer.Unity;

namespace Soulvail.Game.Composition;

/// <summary>
/// The frame. Senses, then brain, then body — in that order, every frame, for the length of a
/// run. The one place the loop of AR §4.3 is written down.
/// </summary>
/// <remarks>
/// <para>
/// An entry point rather than a MonoBehaviour, for the same reason <see cref="BootFlow"/> is one:
/// its dependencies arrive by constructor and its lifetime is the scope's, so the run ends when
/// <c>RunScope</c> is disposed rather than when some object in the scene happens to be destroyed.
/// </para>
/// <para>
/// It owns the *order* and nothing else. Every line below is a call into something that already
/// has tests; what this class contributes — and what no unit test can check — is that they happen
/// in the one sequence that is correct. That is why it is verified by playing the game.
/// </para>
/// </remarks>
public sealed class RunTicker : IStartable, ITickable, IDisposable
{
    private readonly IRunSession _session;

    /// <summary>
    /// The same run seen through the command port. A second handle rather than a cast, for the
    /// reason <c>TapToFocusAdapter</c> takes one: what the player asks for and what the frame does
    /// to the run are different privileges, and the press below has no business being able to end a
    /// run.
    /// </summary>
    private readonly IPlayerCommands _commands;

    /// <summary>
    /// The same run seen through the third command port (AR §6). A third handle for
    /// <see cref="_commands"/>' reason, one privilege further out: this one may grant the player a
    /// skill, which is not something an input adapter or the frame's body steps have any business
    /// being able to do.
    /// </summary>
    private readonly IProgressionCommands _progression;

    /// <summary>
    /// Who is holding the pause, if anyone. Read at the top of every frame and written only when the
    /// level-up flow's answer changes — see <see cref="LevelUpPhase"/>.
    /// </summary>
    private readonly RunPause _pause;

    private readonly PendingRun _pending;
    private readonly ContentCatalog _catalog;
    private readonly ClassSelectRoster _classSelect;

    /// <summary>
    /// The run's generator, held for one reason: <see cref="Start"/> has to state the seed in the
    /// <c>RunConfig</c> (M2-02), and this is the only object that knows it on both paths into a
    /// run. <c>PendingRun</c> carries the menu's seed, but a direct Play has none and
    /// <c>RunInstaller.CreateRandom</c> invents one that reaches nothing else.
    /// </summary>
    /// <remarks>
    /// Nothing here ever draws from it. If a frame ever needs a random number, that is a decision
    /// core makes — a view drawing from the run's streams would consume draws the simulation is
    /// counting on and break replay from a seed.
    /// </remarks>
    private readonly IRandom _random;
    private readonly WorldSnapshot _snapshot;
    private readonly SnapshotBuilder _builder;
    private readonly IntentBuffer _intents;
    private readonly PlayerView _player;
    private readonly ChargeMotion _charge;
    private readonly EnemyViews _enemyViews;

    /// <summary>
    /// The Wights standing on the player's side (M5-05a). Held for the reason the enemies are: core
    /// decides a velocity for each of them every tick and something has to walk them with the
    /// snapshot's <c>Dt</c>.
    /// </summary>
    private readonly MinionViews _minionViews;
    private readonly PetViews _petViews;

    /// <summary>
    /// The bolts in the air. Held for two reasons and both are the same one: it has to be stepped
    /// with the snapshot's <c>Dt</c> (M2-09 rule 3), and being on this object's dependency chain is
    /// what guarantees it is listening before <see cref="Start"/> can let core fire anything.
    /// </summary>
    private readonly ProjectileViews _projectileViews;

    /// <summary>
    /// The rings on the floor. Held for the two reasons the bolts above are, and they are the same
    /// one: it has to be stepped with the snapshot's <c>Dt</c> (M2-12b rule 4), and being on this
    /// object's dependency chain is what guarantees it is listening before <see cref="Start"/> can
    /// let the director telegraph anything.
    /// </summary>
    private readonly TelegraphRings _telegraphRings;

    /// <summary>
    /// The ground a Consecrate laid. Held for the two reasons the rings above are, and they are the
    /// same one: it has to be stepped with the snapshot's <c>Dt</c> (M3-11c rule 3), and being on
    /// this object's dependency chain is what guarantees it is listening before <see cref="Start"/>
    /// can let a skill fire anything.
    /// </summary>
    private readonly ZoneViews _zoneViews;

    /// <summary>
    /// The boss fight's rings, cracks and shell (M4-03). Held for the reasons the three censuses
    /// above are, and they are the same one twice over: all of it is stepped with the snapshot's
    /// <c>Dt</c>, and being on this object's dependency chain is what guarantees it is listening
    /// before <see cref="Start"/> can let a stage put a boss on the floor.
    /// </summary>
    private readonly BossViews _bossViews;

    /// <summary>
    /// The writer that banks a death, held for <see cref="Start"/>: it states what the install had
    /// already met, which the run's payout is measured against (M6-09a rule 6).
    /// </summary>
    private readonly ShardWriter _shardWriter;

    private readonly InputAdapter _input;
    private readonly SpawnPlan _spawnPlan;
    private readonly TapToFocusAdapter _tapToFocus;

    /// <summary>
    /// What a thumb asked of CC §6.2's four slot buttons this frame, polled in
    /// <see cref="CommandPhase"/> beside <see cref="_tapToFocus"/> (M3-10a rule 3).
    /// </summary>
    /// <remarks>
    /// The second poller that phase has ever had, and the first since M1-09's. It is here for
    /// exactly the reason the first one is — see <see cref="CommandPhase"/>.
    /// </remarks>
    private readonly SkillArcInput _skillArc;

    private readonly ConeOverlapQuery _cone;
    private readonly BindProbeAdapter _bindProbe;
    private readonly LaneProbeAdapter _laneProbe;
    private readonly ShardbackProbeAdapter _shardbackProbe;
    private readonly BootFlow _boot;
    private readonly RunLaunch _launch;
    private readonly Func<bool> _suspended;
    private readonly ArenaSaveWriter _arenaWriter;
    private bool _started;
    private bool _heldForSuspension;

#if UNITY_EDITOR
    public bool FinishPractice(bool confirmed) => _launch?.ArenaPractice == true && FinishArena(confirmed);
#endif

    private int _closedMenuFrame = -1;

    internal void OnArenaMenuOpened()
    {
        _skillArc.Clear();
        ((RunSession)_session).ResolveArenaPause();
        SubmitBoundary();
    }

    internal void OnArenaMenuClosed() => _closedMenuFrame = Time.frameCount;

    public bool FinishArena(bool confirmed)
    {
        if (!confirmed || _launch?.IsArena != true || _heldForSuspension || _pause.Critical ||
            _pause.IsPaused && _pause.Holder != PauseReason.Menu || _session is not RunSession run ||
            !run.FinishArena(confirmed, _pause.Holder == PauseReason.Menu))
            return false;
        StopPracticeInput();
        SubmitBoundary();
        return true;
    }

    public System.Threading.Tasks.Task<bool> OrderedSave { get; private set; } =
        System.Threading.Tasks.Task.FromResult(true);

    internal void Suspend(bool paused)
    {
        if (_launch?.IsArena != true)
            return;
        _heldForSuspension = paused;
        _pause.Suspend(paused);
        if (paused)
        {
            _skillArc.Clear();
            Flush();
        }
    }

    internal void Flush()
    {
        if (_launch?.Arena.HasValue == true)
            OrderedSave = _arenaWriter.FlushPending();
    }

    private void StopPracticeInput()
    {
        _input.Disable();
        _skillArc.Clear();
        _intents.Clear();
    }

    public RunConfig Config { get; private set; }
    private readonly BindingChainView _bindingChains;
    private readonly ChainLinkViews _chainLinks;

    /// <summary>
    /// Where a swing's answer is assembled before it is handed back to core. One array for the
    /// life of the run, sized to what the query can see, so the fact costs no allocation on the
    /// frames that already have the most happening in them (AR §14).
    /// </summary>
    private readonly int[] _coneHitIds;

    /// <exception cref="ArgumentNullException">Any dependency is null.</exception>
    /// <remarks>
    /// Guarded like <c>RunSession</c>'s constructor and unlike the per-frame paths below: this is
    /// called once, from the composition root, where a null means a registration is missing. Left
    /// unguarded, the symptom would be a <see cref="NullReferenceException"/> on the first frame
    /// pointing at the tick rather than at the wiring.
    /// </remarks>
    public RunTicker(
        IRunSession session,
        IPlayerCommands commands,
        IProgressionCommands progression,
        RunPause pause,
        PendingRun pending,
        ContentCatalog catalog,
        IRandom random,
        WorldSnapshot snapshot,
        SnapshotBuilder builder,
        IntentBuffer intents,
        PlayerView player,
        ChargeMotion charge,
        EnemyViews enemyViews,
        MinionViews minionViews,
        ProjectileViews projectileViews,
        TelegraphRings telegraphRings,
        ZoneViews zoneViews,
        BossViews bossViews,
        DecoyViews decoyViews,
        SaveWriter saveWriter,
        ShardWriter shardWriter,
        InputAdapter input,
        SpawnPlan spawnPlan,
        TapToFocusAdapter tapToFocus,
        SkillArcInput skillArc,
        ConeOverlapQuery cone,
        ClassSelectRoster classSelect = null,
        PlaceWriter placeWriter = null,
        BindProbeAdapter bindProbe = null,
        BindingChainView bindingChains = null,
        LaneProbeAdapter laneProbe = null,
        ChainLinkViews chainLinks = null,
        PetViews petViews = null,
        ShardbackProbeAdapter shardbackProbe = null,
        BootFlow boot = null, RunLaunch launch = null, Func<bool> suspended = null, ArenaSaveWriter arenaWriter = null)
    {
        _suspended = suspended;
        _arenaWriter = arenaWriter;
        _boot = boot;
        _launch = launch;
        _shardbackProbe = shardbackProbe;
        _chainLinks = chainLinks;
        _petViews = petViews;
        _bindProbe = bindProbe;
        _laneProbe = laneProbe;
        _bindingChains = bindingChains;
        // Taken and not kept: being on this chain is what constructs the writer before core can
        // publish (AR §18.1). Optional for the fixtures that build a ticker by hand, like the
        // roster above; the scope always supplies it.
        _ = placeWriter;

        // Optional and last, for the fixtures that build a ticker by hand: RunCharacter's fallback
        // reads it, and none means the catalog's first class (RS-05c rule 4).
        _classSelect = classSelect;

        _session = session ?? throw new ArgumentNullException(nameof(session));
        _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        _progression = progression ?? throw new ArgumentNullException(nameof(progression));
        _pause = pause ?? throw new ArgumentNullException(nameof(pause));
        _pending = pending ?? throw new ArgumentNullException(nameof(pending));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
        _intents = intents ?? throw new ArgumentNullException(nameof(intents));
        _enemyViews = enemyViews ?? throw new ArgumentNullException(nameof(enemyViews));
        _minionViews = minionViews ?? throw new ArgumentNullException(nameof(minionViews));
        _projectileViews = projectileViews ?? throw new ArgumentNullException(nameof(projectileViews));
        _telegraphRings = telegraphRings ?? throw new ArgumentNullException(nameof(telegraphRings));
        _zoneViews = zoneViews ?? throw new ArgumentNullException(nameof(zoneViews));
        _bossViews = bossViews ?? throw new ArgumentNullException(nameof(bossViews));

        // Taken and deliberately not kept, which is the two writers below's bargain rather than the
        // censuses above's — and it is the first *view* on this list to take it. A decoy has no
        // Step (M5-05b rule 2): it appears and disappears on two events and interpolates nothing in
        // between, so there is no per-frame call for a field to exist for. What the parameter buys
        // is the other half of what the views above get for free — being on this object's
        // dependency chain is what guarantees the census is subscribed before Start can let core
        // drop anything, and a VContainer Scoped registration nothing ever resolves is never
        // constructed at all (M4-05b rule 6). A field assigned and never read is what the compiler
        // is right to object to.
        _ = decoyViews ?? throw new ArgumentNullException(nameof(decoyViews));

        // Taken and deliberately not kept. Nothing here ever calls it — a save is core's decision,
        // announced as an event — so the parameter exists for one reason: being on this object's
        // dependency chain is what guarantees SaveWriter is subscribed before Start lets core take
        // the opening snapshot, the same guarantee the three views above rely on (AR §18.1). A
        // field would be assigned and never read, which the compiler is right to object to.
        _ = saveWriter ?? throw new ArgumentNullException(nameof(saveWriter));

        // Kept, as of M6-09a, and still taken for the line above's reason first: a Scoped
        // registration VContainer is never asked to resolve is never constructed at all — so without
        // this parameter the writer would simply not exist, and a run would end, pay nothing, and
        // report nothing (M4-05b rule 6). The field is for Start, which reads the lifetime archetype
        // set off it — the set this writer grows is the set the payout is measured against.
        _shardWriter = shardWriter ?? throw new ArgumentNullException(nameof(shardWriter));

        _input = input ?? throw new ArgumentNullException(nameof(input));
        _spawnPlan = spawnPlan ?? throw new ArgumentNullException(nameof(spawnPlan));
        _tapToFocus = tapToFocus ?? throw new ArgumentNullException(nameof(tapToFocus));
        _skillArc = skillArc ?? throw new ArgumentNullException(nameof(skillArc));
        _cone = cone ?? throw new ArgumentNullException(nameof(cone));

        _coneHitIds = new int[cone.Capacity];

        // Unity's == rather than `is null`: RunScope supplies these from serialized fields, so a
        // destroyed or unassigned object is a live reference that only compares equal to null
        // through the engine's operator.
        _player = player == null ? throw new ArgumentNullException(nameof(player)) : player;
        _charge = charge == null ? throw new ArgumentNullException(nameof(charge)) : charge;
    }

    /// <summary>
    /// Consumes the scoped launch. Persistent Arena launches need an acknowledged checkpoint before starting input.
    /// </summary>
    /// <remarks>
    /// By the time this runs, <c>EnemyViews</c> is already listening. That is guaranteed by
    /// construction rather than by ordering luck: this object takes <c>SnapshotBuilder</c>, which
    /// takes <c>EnemyViews</c>, which subscribes in its own constructor — so the whole chain is
    /// built before VContainer's dispatcher can call this, and none of the plan's spawn events can
    /// be published into an empty room. Anything that later needs to hear <c>RunStarted</c> must
    /// establish its own subscription the same way, not from a <c>Start</c> of its own.
    /// </remarks>
    public void Start()
    {
        if (_started)
            return;

        if (_boot != null && !(_launch?.IsArena == true ? _boot.Ready : _boot.CampaignReady))
        {
            _boot.Changed -= OnBootChanged;
            _boot.Changed += OnBootChanged;
            return;
        }

        RunLaunch launch = _launch ?? _pending.Request ?? new RunLaunch(_catalog.FirstStageMode().Id,
            RunCharacter.Choose(_pending, _catalog, _classSelect), _random.Seed, direct: true);
        if (_pending.Request != (launch.Direct ? null : launch) || launch.Seed != _random.Seed)
            throw new InvalidOperationException("The pending launch changed while the scene loaded.");

        launch.ValidateContent(_catalog);
        _pending.Validate(launch);

        _started = true;
        Config =
#if UNITY_EDITOR
            launch.ArenaPractice && !launch.Arena.HasValue ? RunConfig.ArenaPractice(launch.CharacterId, launch.Seed) :
#endif
            new RunConfig(launch.ModeId, launch.CharacterId, launch.Seed,
                launch.Snapshot?.StageIndex ?? _catalog.Mode(launch.ModeId).StartingStage,
                launch.IsArena ? SpawnPlan.Empty : _spawnPlan, launch.Snapshot,
                launch.IsArena ? null : _shardWriter.ArchetypesAlreadyMet, launch.Arena);
        // Only a reserved, validated boundary can enter the persistent route.
        if (launch.Arena.HasValue)
            _arenaWriter.Changed += OnSaveChanged;
        if (!launch.IsArena || launch.ArenaPractice || launch.Arena.HasValue)
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _input.Enable();
            _session.Start(Config);
            if (launch.Arena?.Build.Carry.Count > 0 && _session is RunSession restored)
            {
                _player.RestoreVelocity(restored.State.PlayerVelocity.ToUnity());
                if (restored.OpeningRecorder.TravelLeft > 0)
                    _charge.Restore(restored.OpeningRecorder, restored);
                _petViews?.BindOpening(restored.State);
            }
        }
        _pending.Cancel(launch);
    }

    /// <summary>
    /// One frame: ask, sense, decide, act.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="CommandPhase"/> is first, before the snapshot exists. What the player asked for
    /// has to be in core's hands before the tick it should influence, or a tap would be acted on a
    /// frame after the one it was made in — the most visible latency in the game, on the one input
    /// that is expected to be instant.
    /// </para>
    /// <para>
    /// The order is the contract. <see cref="IntentBuffer.Clear"/> runs *before*
    /// <c>session.Tick</c>, never after — clearing afterwards would erase the intent the body has
    /// not read yet. The bodies are applied *after* core has written, with the snapshot's clamped
    /// <c>Dt</c> and not <c>Time.deltaTime</c>, so brain and body take the same step. Since M1-18
    /// that is every body in the arena and not only the player's: <see cref="ApplyEnemyMoves"/> sits
    /// beside <c>_player.Apply</c> so the whole population steps once, together, before anything
    /// physical is asked about it.
    /// </para>
    /// <para>
    /// <c>HasPlayerMove</c> is checked rather than assumed. The buffer deliberately leaves the
    /// previous intent in place when cleared (M0-06), so reading it unconditionally would apply
    /// last frame's velocity on any frame core stayed silent — a player who keeps sliding.
    /// </para>
    /// <para>
    /// <b>The fact phase is last, and it is AR §4.3's step 5:</b> the physics a swing or a dash
    /// asked for runs <em>after</em> the body has been moved, so both are resolved against the
    /// arena as it stands at the end of this frame rather than against the one the frame started
    /// with. Both come back in through a fact, and everything they cause is published before this
    /// method returns.
    /// </para>
    /// <para>
    /// <b>A single <c>Physics.SyncTransforms()</c> stands between the two halves, and it is what
    /// makes the paragraph above true</b> (M2-15a). <c>Physics.autoSyncTransforms</c> is 0 for this
    /// project, so moving a transform does not move the collider the physics scene holds — the
    /// ordering was therefore honoured by the call order and quietly not by the code, and a swing
    /// could miss an enemy that had stepped into it this frame. It is one flush at one seam rather
    /// than a setting, because the setting would pay the same cost on every write in the project
    /// instead of once at the only point that asks a question.
    /// </para>
    /// <para>
    /// <b><see cref="ApplyKnockbacks"/> is last of all, and that is not tidiness.</b> The shoves it
    /// applies are written by core while it answers <c>ReportChargeHits</c> — that is, from inside
    /// <see cref="StepCharge"/>, later in the frame than every other intent in the buffer. A reader
    /// placed anywhere above this line would look at an empty list every single frame and find the
    /// entries already cleared by the time it looked again. <c>IntentBuffer.Knockbacks</c> carries
    /// the same warning from the other end.
    /// </para>
    /// <para>
    /// Allocates nothing: everything below is a call on an object built once per run, the intents
    /// are <c>readonly struct</c>s taken by <c>in</c>, the two lists are walked by index rather than
    /// enumerated, and the swing's answer goes back as a span over an array owned since the run
    /// started.
    /// </para>
    /// <para>
    /// <b>Two guards, and they are the same rule read at two moments (M1-17).</b> A run can now end
    /// from inside itself — the player dies, core publishes <c>RunEnded</c> and stops running —
    /// while this object keeps being ticked until the scene unloads. The first guard is every frame
    /// after that one: nothing is asked, nothing is sensed, and the capsule stands where it fell.
    /// The second is the death frame itself, and it is the one that matters, because the lines below
    /// <c>session.Tick</c> report physical facts back into core: <see cref="ResolveConeHits"/> and
    /// <see cref="StepCharge"/> both call into a session that would now refuse them, loudly, for a
    /// swing that was thrown a few milliseconds before the killing blow landed.
    /// </para>
    /// </remarks>
    public void Tick()
    {
        // Every frame after the run ended. The scope is still alive — the death overlay is on
        // screen waiting for a tap — so this object is still an ITickable with nothing to do.
        if (!_session.IsRunning)
        {
            return;
        }

        if (_launch?.IsArena == true)
        {
            _heldForSuspension = _suspended?.Invoke() == true;
            if (_pause.IsPaused || _heldForSuspension || _closedMenuFrame == Time.frameCount ||
                (_session as RunSession)?.OpeningRecorder?.Waiting == true)
            {
                _skillArc.Clear();
                return;
            }
        }
        LevelUpPhase();

        // Below the level-up phase, so a level-up wins a collision (M6-03a rule 5) — and above the
        // gate, so the shop is paused on the frame after the tick that opened it.
        SanctumPhase();

        // **Above CommandPhase, so a tap that lands on the level-up screen cannot also focus an
        // enemy or spend the Charge** (M3-08a rule 14). The Input System stays enabled and the stick
        // keeps reading; with the tick gated it moves nobody, and M3-08b's full-screen canvas takes
        // the touches anyway.
        if (_pause.IsPaused)
        {
            _skillArc.Clear();
            return;
        }

        CommandPhase();

        _builder.Build(_snapshot, Time.deltaTime);

        _intents.Clear();

        _session.Tick(_snapshot);
        if (!_session.IsRunning && _launch?.IsArena == true)
        {
            StopPracticeInput();
            SubmitBoundary();
        }

        // The death frame. Core ended the run mid-tick, so the swing and the dash still sitting in
        // the buffer have nobody left to report to — see the class remarks. Dropping them costs a
        // single frame of a fight that is already over.
        if (!_session.IsRunning)
        {
            return;
        }

        // Before the move below, so that the dash this starts is already in flight when the guard
        // there asks whether one is. Core suspends the motor on the same tick, so there is no
        // PlayerMove to suppress today — but the two would only have to disagree once. A throw
        // first (JG-25b), so a dash core started on the same tick replaces it.
        if (_intents.HasThrow)
        {
            _charge.Throw(_intents.Throw);
        }

        if (_intents.HasCharge)
        {
            _charge.Begin(_intents.Charge, _session);
        }

        // The guard is belt and braces, and deliberately so. Core already withholds PlayerMove for
        // every tick of a dash (M1-15 rule 3), so this can only matter if the two clocks ever drift
        // apart by a frame at the end of one — and the cost of them doing so would be the body
        // being pushed in two directions on the frame a dodge finishes, which is precisely the frame
        // a player is judging the dodge on.
        if (_intents.HasPlayerMove && !_charge.IsActive)
        {
            _player.Apply(_intents.PlayerMove, _snapshot.Dt);
        }

        ApplyEnemyMoves();

        // Immediately after the enemies, and above the flush (M5-05a rule 6). *Beside the enemies*
        // because both are bodies core decided a velocity for this tick and both must step on
        // snapshot.Dt rather than Time.deltaTime — the whole of M1-18's argument, and the reason
        // ApplyEnemyMoves is where it is. *Above the flush* because the flush is what makes
        // "everything has finished moving" true of the physics scene and not only of the call order
        // (M2-15a): nothing sweeps a Wight today, and a body written after the flush would be the
        // one exception nobody remembered on the day something does.
        ApplyMinionMoves();
        _petViews?.ApplyLeaps(_intents.PetLeaps);
        _petViews?.ApplyMoves(_intents.PetMoves, _snapshot.Dt, _session.State);

        // Beside the two bodies above and with the same step, which is the whole of M2-09 rule 3:
        // core timed every flight with the snapshot's clamped Dt, so a bolt advanced on
        // Time.deltaTime would arrive at the target ahead of the damage it stands for on exactly
        // the hitching frames the clamp exists for. Nothing below reads it — a bolt has no body, so
        // no sweep can be answered against one.
        _projectileViews.Step(_snapshot.Dt);

        // The rings, for the same reason and on the same clock (M2-12b rule 4). Core runs the
        // telegraph's own 0.8 s countdown on the clamped step, so a ring filled on the wall clock
        // would finish before — or after — the body it promises actually lands, which is the one
        // thing a telegraph is not allowed to do. Read by nothing below either: a decal has no
        // collider, so the pair of them are the frame's two purely cosmetic steps.
        _telegraphRings.Step(_snapshot.Dt);

        // The zones, for the same reason again and on the same clock (M3-11c rule 3). Core ran every
        // zone's own six seconds — and every one of its half-second pulses — on the clamped step, so
        // a decal faded on the wall clock would stand a little longer or a little less long than the
        // ground it stands for, on exactly the hitching frames the clamp exists for. Read by nothing
        // below either: a decal has no collider, so this is the third and last of the frame's purely
        // cosmetic steps.
        _zoneViews.Step(_snapshot.Dt);

        // The boss's rings, cracks and shell, for the same reason again and on the same clock
        // (M4-03 rule 5). Core expanded every ring and counted every arm down on the clamped step,
        // so a wave advanced on the wall clock would be somewhere other than the edge that bites —
        // which on a hazard the player is asked to walk out of is the difference between fair and
        // not. Read by nothing below either: none of the three has a collider, so this is the
        // fourth and last of the frame's purely cosmetic steps.
        _bossViews.Step(_snapshot.Dt);

        // The line that makes the ordering above true of the code and not only of the call order
        // (M2-15a, M3 ledger row 3). `Physics.autoSyncTransforms` is 0 project-wide, so the writes
        // performed by `_player.Apply` and `ApplyEnemyMoves` sit in the transforms and have *not*
        // reached the physics scene: without this, both queries below resolve against where the
        // bodies stood at the end of the previous frame. The symptom is a swing that misses an
        // enemy which stepped into the cone this frame — rare, silent, and exactly the failure
        // AR §18.1's ordering exists to prevent.
        //
        // Here rather than anywhere else, because this is the seam: everything above moves bodies,
        // everything below asks physics about them. `StepCharge` sweeps a line against enemy
        // colliders and `ResolveConeHits` sweeps a wedge against the same ones, and nothing between
        // the two writes an enemy transform — so one flush serves both. `ApplyKnockbacks` moves
        // enemies again and is deliberately last, after every question has been asked.
        //
        // The cost is a flush of the frame's dirty transforms, paid once. It is not free and has
        // never been measured on a phone; the alternative was leaving a correctness bug in place to
        // protect a number nobody has. Re-measure when hardware exists (PROGRESS → Deferred).
        Physics.SyncTransforms();

        StepCharge();

        ResolveConeHits();

        _bindProbe?.Resolve(_intents, _session);
        _laneProbe?.Resolve(_intents, _session);
        _shardbackProbe?.Resolve(_intents, _session);

        ApplyKnockbacks();
        _bindingChains?.Step(_snapshot.Dt);
        _chainLinks?.Tick(_snapshot.Dt);

        // Only here has the controller resolved the final rest move. No
        // warning, input or simulation can follow until this edge is durable.
        SubmitBoundary();
    }

    private void OnSaveChanged()
    {
        if (_session is RunSession run && run.OpeningRecorder != null)
        {
            _pause.HoldSave(run.OpeningRecorder.Waiting);
            Flush();
        }
    }

    private void SubmitBoundary()
    {
        if ((_session as RunSession)?.OpeningRecorder is not { NeedsCapture: true } recorder)
            return;
        _skillArc.Clear();
        _pause.HoldSave(true);
        recorder.ResolveTravel(_charge.Remaining, _charge.Destination.ToNum());
        if (_petViews != null)
            foreach (var view in _petViews.Active)
                recorder.ResolvePet(view.Id, view.transform.position.ToNum(), view.LeapFrom.ToNum(), view.LeapElapsed);
        var p = _player.Position;
        OrderedSave = _arenaWriter.CommitBoundary(recorder, new System.Numerics.Vector3(p.x, 0, p.z));
    }

    /// <summary>
    /// Answers every cone core asked about this tick: sweep it, and report who was standing in it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A swing with no answer is still answered.</b> A count of zero is reported exactly like a
    /// count of five, because the report is what retires <c>PlayerCombat.PendingConeRequestId</c> —
    /// stay silent on a miss and core waits for an answer that never comes, and the next swing's
    /// hits would be credited to the one before it.
    /// </para>
    /// <para>
    /// A <c>for</c> over the count rather than a <c>foreach</c>: the buffer hands out an
    /// <c>IReadOnlyList</c>, and enumerating that would box an enumerator on every frame the player
    /// is attacking, which on a phone is most of them.
    /// </para>
    /// </remarks>
    private void ResolveConeHits()
    {
        IReadOnlyList<ConeHitIntent> cones = _intents.ConeHits;

        for (int i = 0; i < cones.Count; i++)
        {
            ConeHitIntent cone = cones[i];

            int count = _cone.Query(cone, _coneHitIds);

            _session.ReportConeHits(new ReadOnlySpan<int>(_coneHitIds, 0, count));
        }
    }

    /// <summary>
    /// Walks every enemy core gave a direction to this tick.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Beside the player's move rather than after the fact phase, and that placement is the whole
    /// point: both bodies take the same step with the same <c>Dt</c>, so the swing and the dash
    /// resolved below are answered against an arena where <em>everything</em> has finished moving.
    /// A cone swept before the Husks walked would be answered against where they were last frame,
    /// which is the class of bug the snapshot exists to prevent — and it would show up as a swing
    /// that misses an enemy standing in it.
    /// </para>
    /// <para>
    /// An id with no body is skipped in silence, exactly as <see cref="ApplyKnockbacks"/> skips one:
    /// core is entitled to decide a walk for an enemy whose view has not been created yet, or one
    /// destroyed earlier in this frame, and neither is an error.
    /// </para>
    /// <para>
    /// A <c>for</c> over the count rather than a <c>foreach</c>: the buffer hands out an
    /// <c>IReadOnlyList</c>, and enumerating that would box an enumerator on every frame with a live
    /// enemy in the arena — which, unlike the cone and knockback lists, is very nearly all of them.
    /// </para>
    /// </remarks>
    private void ApplyEnemyMoves()
    {
        IReadOnlyList<EnemyMoveIntent> moves = _intents.EnemyMoves;

        for (int i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            // A death batch can reserve a walk after the AI emitted this step.
            if (!_session.State.CanAdvance(move, _snapshot.Dt))
                move = new EnemyMoveIntent(move.Id, default, move.FacingXZ);
            _enemyViews.ApplyMove(move, _snapshot.Dt);
        }
    }

    /// <summary>
    /// Walks every Wight core gave a direction to this tick.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A second list and a second census, never the enemies'</b> (M5-05a rule 7). The two
    /// intent structs are identical and the two id spaces are not: a minion id resolved through
    /// <c>EnemyViews.TryGet</c> would either find no body and be skipped in silence or — worse and
    /// just as likely, since both registries number from 1 — find an <em>enemy</em> with the same
    /// number and walk it. M5-04a rule 4 argued this from the port's side; this is the same
    /// argument standing at the reader.
    /// </para>
    /// <para>
    /// An id with no body is skipped in silence, exactly as <see cref="ApplyEnemyMoves"/> skips
    /// one: core is entitled to decide a walk for a Wight whose body has not been rented yet, or
    /// one returned earlier in this frame, and neither is an error.
    /// </para>
    /// <para>
    /// A <c>for</c> over the count rather than a <c>foreach</c>, for the reason
    /// <see cref="ApplyEnemyMoves"/> gives: the buffer hands out an <c>IReadOnlyList</c> and
    /// enumerating that would box an enumerator on every frame a Wight is standing.
    /// </para>
    /// </remarks>
    private void ApplyMinionMoves()
    {
        IReadOnlyList<EnemyMoveIntent> moves = _intents.MinionMoves;

        for (int i = 0; i < moves.Count; i++)
        {
            EnemyMoveIntent move = moves[i];

            if (!_minionViews.TryGet(move.Id, out MinionView view) || view == null)
            {
                continue;
            }

            view.Apply(move, _snapshot.Dt);
        }
    }

    /// <summary>
    /// Walks this frame's slice of a dash, if one is in flight, and reports whoever it passed
    /// through.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Placed between the body being moved and the swing being resolved, because a dash <em>is</em>
    /// the body being moved on the frames it runs — core sends no <c>PlayerMoveIntent</c> while one
    /// is in flight, so this line and the one above it are the same step of AR §4.3 taken two ways.
    /// A swing resolved before it would be answered against a player who had not finished moving.
    /// </para>
    /// <para>
    /// The snapshot's clamped <c>Dt</c>, never <c>Time.deltaTime</c>: it is the step core's own
    /// dash clock is summed from, and handing the body a different one is how a 10 m dash quietly
    /// becomes 11 m on a hitching frame.
    /// </para>
    /// </remarks>
    private void StepCharge()
    {
        _charge.Step(_snapshot.Dt);
    }

    /// <summary>
    /// Shoves every enemy core decided to shove while it was answering the dash's sweep.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An id with no body is skipped in silence, and that is normal rather than exceptional: the
    /// same report that produced the shove may have killed the enemy, and <c>EnemyViews</c> destroys
    /// a body the moment <c>EnemyDespawned</c> arrives — which happens inside
    /// <see cref="StepCharge"/>, a line above this one. A corpse that is gone cannot be pushed, and
    /// there is nothing wrong with that.
    /// </para>
    /// <para>
    /// A <c>for</c> over the count rather than a <c>foreach</c>: the buffer hands out an
    /// <c>IReadOnlyList</c>, and enumerating that would box an enumerator — rarely, but on exactly
    /// the frames a dash is ploughing through a crowd.
    /// </para>
    /// </remarks>
    private void ApplyKnockbacks()
    {
        IReadOnlyList<EnemyKnockbackIntent> knockbacks = _intents.Knockbacks;

        for (int i = 0; i < knockbacks.Count; i++)
        {
            EnemyKnockbackIntent shove = knockbacks[i];

            if (!_enemyViews.TryGet(shove.Id, out EnemyView view) || view == null)
            {
                continue;
            }

            if (_session.State.DeathWarningCount == 0 ||
                _session.State.CanShove(shove.Id, view.Position.ToNum(), shove.Distance))
                view.Knockback(shove.DirectionXZ.ToUnity(), shove.Distance);
        }
    }

    /// <summary>
    /// Opens CH §5.4's half-tree moment or a level-up for a pick that is owed, and holds or releases
    /// the pause to match.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The splash is read first, and only one of the two may open on a frame</b> (M5-07a-ii rule
    /// 5). Both can be owed at once — a sixth node taken between ticks and a kill that levelled on
    /// the same tick — and <c>RunPause.Pause</c> throws for a second holder, so the choice is made
    /// here rather than discovered. The splash wins because it is the rarer and more consequential
    /// of the two, and because a player who took a node and then chose a discipline has seen them in
    /// the order they happened. The other direction is core's: <c>RunState.IsSplashPending</c> is
    /// false while an offer is on the table, so a level-up already mid-episode finishes first.
    /// </para>
    /// <para>
    /// <b>The release runs before the acquire, and that ordering is the whole of why this is one
    /// method rather than two.</b> The frame a splash becomes owed is usually the frame a level-up
    /// stops being: written as two independent blocks, the splash would find the pause still held by
    /// <c>PauseReason.LevelUp</c> and decline it, and the level-up block would then hand it back —
    /// leaving the splash screen up over a running fight. Given back first, the reason that wants it
    /// can take it on the same frame.
    /// </para>
    /// <para>
    /// <b>The <em>when</em> belongs here, in the file that already writes the frame down</b>, and
    /// that is <see cref="CommandPhase"/>'s own argument (M3-08a rule 4): an ordering decision made
    /// in a presenter would be decided by whatever order VContainer happened to register it in, and
    /// AR §18.1's last row already says a view that answers core cannot own its own <c>Update</c>.
    /// It is also what makes the draw lazy in the sense M3-04 needs — the call happens <em>between</em>
    /// ticks, with nothing half-decided, so the boundary snapshot taken on the levelling tick
    /// captures the <c>Offers</c> stream before any draw has advanced it.
    /// </para>
    /// <para>
    /// <b>The tick that earned the level finishes first.</b> The level is published mid-tick and
    /// nothing may cut that tick short: its intents are applied, its cone is answered and its
    /// boundary snapshot is taken, all below <c>session.Tick</c>. The flag is read at the top of the
    /// <em>next</em> frame, which is this one.
    /// </para>
    /// <para>
    /// <b>This object raises the pause, and it is the only thing in the build that can.</b> M3-08b's
    /// screen is what will hold it once it exists; until then the gate would never go up and manual
    /// verification could not see a paused run at all. Raising is guarded on nothing else holding
    /// it, and releasing on this reason holding it, so a <see cref="PauseReason.Menu"/> that arrives
    /// with M3-09 is neither stamped on nor stolen — <c>RunPause.Pause</c> throws for a second
    /// reason, and a gate that threw from inside the frame loop would turn a screen collision into a
    /// dead run.
    /// </para>
    /// </remarks>
    private void LevelUpPhase()
    {
        if (_progression.IsSplashPending)
        {
            _progression.OpenSplash();
        }
        else if (_progression.IsLevelUpPending)
        {
            _progression.OpenLevelUp();
        }
        else if (_progression.SkillPoints > 0)
        {
            // A free run draws nothing (UI-03a): a banked point waits for the player, unless the
            // tree has no node left to spend it on, which is Overflow's job exactly as it is for a
            // run that draws.
            _progression.SettleFullTree();
        }

        bool splash = _progression.IsSplashOpen;
        bool offer = _progression.HasOffer;

        // Given back first — see the remarks. Only ever this object's own two reasons: a
        // PauseReason.Menu raised by M3-09's panel is neither stamped on nor stolen.
        if (_pause.Holder == PauseReason.Splash && !splash)
        {
            _pause.Resume(PauseReason.Splash);
        }
        else if (_pause.Holder == PauseReason.LevelUp && !offer)
        {
            _pause.Resume(PauseReason.LevelUp);
        }

        // And taken second, guarded on nothing else holding it, so a screen collision is a screen
        // that does not open rather than a dead run.
        if (splash && !_pause.IsPaused)
        {
            _pause.Pause(PauseReason.Splash);
        }
        else if (offer && !_pause.IsPaused)
        {
            _pause.Pause(PauseReason.LevelUp);
        }
    }

    /// <summary>
    /// Holds the pause while GD §13.3's Sanctum is open, and gives it back when it closes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>M6-03a's ruling, and core deliberately declined it</b> (M6-02a rule 3). An untimed room that
    /// keeps ticking is a room that pays you to wait: every cooldown recovers for free and
    /// <c>RunState.Time</c> runs on. Gated instead, a Sanctum costs zero simulated seconds, drops a
    /// phone that is set down to <see cref="RunPause.PausedFrameRate"/>, and stops the arena's
    /// Animators with the simulation. The cost is M6-02a's parenthetical <em>"cooldowns recover"</em>,
    /// which is false in the shipped game — the correct direction.
    /// </para>
    /// <para>
    /// <b>Here and not in the screen</b>, <see cref="LevelUpPhase"/>'s reason (M3-08b): the gate is a
    /// once-a-frame pure function of <c>IsSanctumOpen</c>, so a presenter that is absent or undressed
    /// costs a missing screen loudly rather than a run that ticks on with a shop nobody can close.
    /// </para>
    /// <para>
    /// <b>Released before acquired, and acquired only when nothing holds the pause</b> — the body of
    /// <see cref="LevelUpPhase"/>, which runs first. A level-up therefore wins a collision, which is
    /// GD §13's own sentence (<em>"they never overlap"</em>) — and the collision is unreachable
    /// anyway, since a pending level-up gates the ticks <c>Clear</c> counts down on. The guard exists
    /// because <c>RunPause.Pause</c> throws for a second holder, and a throw inside the frame loop is
    /// a dead run.
    /// </para>
    /// </remarks>
    private void SanctumPhase()
    {
        bool open = _progression.IsSanctumOpen;

        if (_pause.Holder == PauseReason.Sanctum && !open)
        {
            _pause.Resume(PauseReason.Sanctum);
        }

        if (open && !_pause.IsPaused)
        {
            _pause.Pause(PauseReason.Sanctum);
        }
    }

    /// <summary>
    /// Everything the player asked for this frame, in one list.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The reason command adapters are not <c>ITickable</c>s of their own: registered that way,
    /// the order commands land in — and whether they land before or after the snapshot — would be
    /// whatever order <c>RunScope</c> happened to register them in, decided by an edit somewhere
    /// else entirely and invisible until something went subtly wrong. Here it is four lines in the
    /// file that already owns the frame.
    /// </para>
    /// <para>
    /// Three members now, and the middle one is exactly the line the shape was built for. The dash
    /// press is read here rather than acted on by the button that made it, so that "a tap became a
    /// command" happens at a known point in the frame — which is what makes CC §5's 0.15 s input
    /// buffer measure the age of the press against the same clock core ends the cooldown on.
    /// </para>
    /// <para>
    /// <b>The slot poll is the phase's second poller, and the first since M1-09's</b> (M3-10a rule
    /// 3). It sits beside <c>_tapToFocus.Poll</c> rather than on the uGUI button that made the press,
    /// because Unity gives no order between the <c>EventSystem</c>'s <c>Update</c> and this object's
    /// — so a <c>Button</c> calling <c>CastSkill</c> from its own handler would land the command
    /// before or after the snapshot depending on nothing anybody wrote down. <b>Above the dash
    /// press and below the focus tap is not load-bearing</b> and is named so a later reader does
    /// not go looking for a reason: the three reach different members of core, nothing in the frame
    /// reads one's effect before another's, and all three are in the same phase, which is the part
    /// that is.
    /// </para>
    /// </remarks>
    private void CommandPhase()
    {
        _tapToFocus.Poll();

        var before = _session.State?.RidePhase;
        _skillArc.Poll();

        // A dash pressed alongside dismount must never become a Wild Swap.
        if (_input.MovementSkillPressedThisFrame && before == _session.State?.RidePhase)
        {
            _commands.MovementSkill();
        }
    }

    /// <summary>
    /// Ends the run. Called by VContainer when <c>RunScope</c> is disposed, which is what leaving
    /// the Run scene does.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The dash is dropped first, and it is the only line here that is not bookkeeping: a Charge in
    /// flight holds the session it reports into, and a body destroyed mid-dash would otherwise be
    /// carrying a handle to a run that has ended. Nothing moves — the capsule stays wherever the
    /// dodge got to, which is where the run ended.
    /// </para>
    /// <para>
    /// The adapter is disabled but not disposed: it was registered as a type, so the scope that
    /// built it disposes it, and doing it twice from two owners is how a double-free starts.
    /// </para>
    /// </remarks>
    public void Dispose()
    {
        if (_boot != null)
            _boot.Changed -= OnBootChanged;

        // Unity's ==: by the time a scene unloads the component may already be destroyed, which is
        // a live reference that only compares equal to null through the engine's operator.
        if (_charge != null)
        {
            _charge.Cancel();
        }

        if (_launch?.Arena.HasValue == true)
        {
            Flush();
            _arenaWriter.Changed -= OnSaveChanged;
            _arenaWriter.Detach((_session as RunSession)?.OpeningRecorder);
        }
        _session.End();
        if (_bindingChains != null)
        {
            _bindingChains.Dispose();
        }
        _chainLinks?.Dispose();
        _input.Disable();
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
    }

    private void OnBootChanged()
    {
        _boot.Changed -= OnBootChanged;
        Start();
    }
}
