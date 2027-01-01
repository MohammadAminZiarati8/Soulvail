using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;

namespace Soulvail.Core.Ai;

/// <summary>
/// One living enemy: its identity for the run, the archetype it is an instance of, its health, and
/// its working state. Owned by <see cref="EnemyRegistry"/>, which is the only thing that creates
/// or re-initialises one. See AR §9.
/// </summary>
/// <remarks>
/// <para>
/// <b>It decides nothing and ticks nothing.</b> This is the state an enemy *is*; what an enemy
/// *does* belongs to <c>EnemySystem</c> (M1-06) and the behaviour it dispatches (M1-18). The split
/// is the same one <c>Health</c> makes — a type that both sides of a fight read cannot name either
/// side's rules.
/// </para>
/// <para>
/// <b>Recycled, not rebuilt.</b> <see cref="EnemyRegistry"/> keeps every agent it has ever created
/// and hands a despawned one back out with a new <see cref="Id"/>, because AR §4.3 forbids
/// allocation on the per-frame paths and a wave of Husks is exactly that path. Two consequences
/// worth knowing: <see cref="Id"/> and <see cref="Spec"/> are settable within core, so a recycled
/// agent can come back as a different archetype; and <see cref="Health"/> is deliberately *not*
/// rebuilt, because its constructor subscribes to <c>Stat.Changed</c> and never unsubscribes — a
/// fresh one per spawn would allocate and leave the old one wired to a stat nobody owns.
/// </para>
/// <para>
/// <b>A recycled agent forgets everything, and <see cref="Initialise"/> is where.</b> All four of
/// its stats are wiped with <c>Stat.RemoveAll()</c> — the no-argument overload — before they are
/// re-based, so an agent handed back out cannot arrive wearing the previous life's depth scaling
/// (M2-03) or, later, the previous life's Elite affixes (M7-02) and player-inflicted debuffs (M3).
/// This was ledger row 2 and it is closed here. A source token cleared at despawn was the
/// alternative and it was rejected for the reason <c>Stat.RemoveAll()</c> documents: a token
/// covers only its own source, so every future source would have to be enumerated at this exact
/// line, and that list gets one entry too short.
/// </para>
/// </remarks>
public sealed class EnemyAgent
{
    /// <param name="id">The run-stable id the registry assigned.</param>
    /// <param name="spec">The archetype this is an instance of.</param>
    /// <param name="position">Where it was spawned.</param>
    /// <remarks>
    /// Internal, and unguarded on purpose: <see cref="EnemyRegistry"/> is the only caller, it has
    /// already checked both arguments on its own public surface, and <c>Soulvail.Tests.Core</c> has
    /// no <c>InternalsVisibleTo</c> — so a guard here would be unreachable from any test that could
    /// prove it works. The same decision <c>RunState</c>'s internal constructor made in M0-10.
    /// </remarks>
    internal EnemyAgent(int id, EnemySpec spec, Vector3 position)
    {
        // Built once and then reused for the life of the registry — see the class remarks. No
        // shield and no i-frames: an enemy takes every hit that reaches it, which is what makes
        // the player's damage legible.
        Health = new Health(new Stat(spec.MaxHp), shield: null, hitIFrames: 0f);

        // The other two numbers depth and affixes move. Built here rather than in Initialise for
        // Health's reason: a fresh Stat per spawn would allocate on a path a wave walks sixty
        // times, and Initialise re-bases these two exactly as it re-bases MaxHp.
        MoveSpeed = new Stat(spec.MoveSpeed);
        ContactDamage = new Stat(spec.ContactDamage);
        DamageTaken = new Stat(1f);

        CrowdControl = new CrowdControl(MoveSpeed);

        Blackboard = new EnemyBlackboard();

        Initialise(id, spec, position);
    }

    /// <summary>
    /// Stable identity for the run. Core answers in ids; views resolve them to objects. Ids are
    /// never reused within a run, so an id held across a despawn is stale rather than misleading.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>The archetype this is an instance of. Never null on a registered agent.</summary>
    public EnemySpec Spec { get; private set; }

    /// <summary>
    /// Its health, built from <see cref="EnemySpec.MaxHp"/> with no shield and no i-frames. The
    /// instance is stable across recycling; its <see cref="Health.MaxHp"/> is re-based on each
    /// spawn.
    /// </summary>
    public Health Health { get; }

    /// <summary>
    /// How fast it walks, in metres per second — GD §12.3's s(n) applied to
    /// <see cref="EnemySpec.MoveSpeed"/>. Read by <c>ChaserBehaviour</c> every tick it moves.
    /// </summary>
    /// <remarks>
    /// A <see cref="Stat"/> rather than a read of the spec, ruled by the owner at M2-00b: the
    /// architecture's rule is that every gameplay number carries a modifier stack (ADR-0008), and
    /// the alternative — a scalar the behaviour multiplies by — has no answer for M7-02's Hasted
    /// affix except a second mechanism. <see cref="EnemySpec"/>'s float stays what a designer
    /// typed and seeds the base.
    /// </remarks>
    public Stat MoveSpeed { get; }

    /// <summary>
    /// What one strike costs the player — GD §12.3's d(n) applied to
    /// <see cref="EnemySpec.ContactDamage"/>. Read by <c>ChaserBehaviour</c> on its damage frame.
    /// </summary>
    /// <remarks>
    /// A <see cref="Stat"/> for <see cref="MoveSpeed"/>'s reason, and with GD §12.4's one-shot
    /// rule sitting over it: no non-boss attack may exceed 35 % of the player's max HP at any
    /// depth, which is an acceptance check against d(n) rather than a clamp here (M2-15).
    /// </remarks>
    public Stat ContactDamage { get; }

    /// <summary>Multiplier applied to every incoming hit before Health sees it; base 1.</summary>
    public Stat DamageTaken { get; }

    internal Vector3? PendingBoltLanding { get; set; }

    internal float BoltDamage { get; set; }

    /// <summary>
    /// Its stun, root and slow timers (MK-06a). Stable across recycling; cleared by
    /// <see cref="Initialise"/>. Written through <c>EnemySystem</c>, never by a behaviour.
    /// </summary>
    public CrowdControl CrowdControl { get; }

    /// <summary>Its poison stacks and pulse clock (ST-03a). Stable across recycling; cleared by <see cref="Initialise"/>.</summary>
    public Poison Poison { get; } = new();

    /// <summary>Its perception and working memory. The instance is stable across recycling.</summary>
    public EnemyBlackboard Blackboard { get; }

    /// <summary>
    /// The state machine that decides what this enemy does, or <see langword="null"/> for an
    /// archetype that decides nothing — <see cref="EnemyBehaviourKind.Static"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Not to be confused with <c>Spec.Behaviour</c>, which is the <em>kind</em>.</b> That enum is
    /// authored data naming which code moves this archetype; this is the live object that does the
    /// moving. <c>EnemySystem.Tick</c> reads the first to decide whether to tick the second, which is
    /// the one place in the project that knows the full set of kinds (M1-06).
    /// </para>
    /// <para>
    /// <b>Typed as <see cref="IEnemyBehaviour"/> since M2-07b</b>, which is the condition the M1-05
    /// version of this paragraph set: an interface with a single implementer would have been an
    /// abstraction invented for a second one nobody had written, and the Spitter (M2-07b) and the
    /// Bloater (M2-08) are where the shape became knowable. The dispatch that changes with it is
    /// still a single <c>switch</c> in <c>EnemySystem.Tick</c>.
    /// </para>
    /// <para>
    /// <b>Kept across a recycle when the kind still matches, rebuilt when it does not</b> (M2-07b
    /// rule 4). A <c>StateMachine</c> allocates three dictionaries and a delegate per handler, and
    /// <see cref="EnemyRegistry"/> recycles an agent on every spawn of a wave — so a wave of one
    /// archetype costs nothing, and a mixed arena churns one small object per <em>changed</em>
    /// rental. That is a spawn-path cost rather than a frame-path one, which is what AR §14's ban is
    /// about; it is a cost all the same, which is why a test pins the free case rather than leaving
    /// it to be assumed.
    /// </para>
    /// <para>
    /// <b>Settable within core as of M4-01b, and by exactly one caller.</b> A boss's behaviour
    /// needs its <c>BossSpec</c>, which an <c>EnemySpec</c> does not name — the naming runs the
    /// other way — so <c>EnemySystem.SpawnBoss</c> attaches it after the spawn, and
    /// <see cref="Initialise"/> below leaves <c>EnemyBehaviourKind.Boss</c> with none.
    /// <see langword="internal"/> rather than public for <see cref="Position"/>'s reason: nothing
    /// outside core may decide what an enemy does.
    /// </para>
    /// </remarks>
    public IEnemyBehaviour Behaviour { get; internal set; }

    /// <summary>Where it is, as last ingested from the snapshot (M1-06).</summary>
    public Vector3 Position { get; internal set; }

    /// <summary>How fast it is actually moving, as last ingested (M1-06).</summary>
    public Vector3 Velocity { get; internal set; }

    /// <summary>
    /// Still has hit points. Distinct from being registered: a dead agent stays in
    /// <see cref="EnemyRegistry.Alive"/> until <c>EnemySystem</c> despawns it, so anything
    /// iterating that span checks this.
    /// </summary>
    public bool IsAlive => !Health.IsDead;

    /// <summary>
    /// Simulated run time at which this agent's HP reached zero, or negative infinity while it is
    /// alive. Read only by <c>EnemySystem</c>'s corpse sweep, which retires it
    /// <c>EnemySystem.CorpseTime</c> seconds later.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Kept here rather than in a table beside the registry because it is per-agent state with the
    /// same lifetime as every other field on this class — and because a side table keyed by id
    /// would have to be pruned in exactly the places <see cref="Initialise"/> already resets.
    /// </para>
    /// <para>
    /// Negative infinity, not zero, so "has never died" is unambiguous. It matters for a corpse
    /// that appeared without going through <c>EnemySystem.ApplyDamage</c> — the one door that
    /// stamps this: such an agent is retired on the next tick rather than lingering until the
    /// clock happens to pass 0.6, which is the loud direction to fail in.
    /// </para>
    /// </remarks>
    internal float DiedAt { get; set; } = float.NegativeInfinity;

    private int[] _brood;
    private int _broodCount;

    public bool BroodPending => BroodBurstAt < float.PositiveInfinity;

    internal float BroodBurstAt { get; set; }

    public ReadOnlySpan<int> Brood => new ReadOnlySpan<int>(_brood, 0, _broodCount);

    internal Vector2 BroodFacing { get; set; }

    internal void AddBroodChild(int id)
    {
        _brood[_broodCount++] = id;
    }

    /// <summary>
    /// Run time at which a neighbour's chain blast kills it, or positive infinity while unlit
    /// (JG-21d). Set once by <c>EnemySystem</c>'s explosion, burned by its tick.
    /// </summary>
    public float ChainFuseAt { get; internal set; } = float.PositiveInfinity;

    /// <summary>
    /// Whether damage can land on it right now. True for everything in M1 — the first archetype
    /// that lowers it is the Warden, whose front shield blocks all damage (GD §8.1, M7-01) — and
    /// read by <c>TargetScorer</c> through a candidate, which never selects an enemy it cannot
    /// currently hurt.
    /// </summary>
    public bool IsVulnerable { get; internal set; }

    /// <summary>
    /// Whether its death banks <see cref="EnemySpec.XpValue"/>. True for every body but a boss's
    /// summon — lowered by <c>EnemySystem.SpawnSummon</c>, because a boss's adds pay no experience
    /// (owner ruling, 2026-10-31, every boss). A summon still counts as a kill.
    /// </summary>
    public bool PaysXp { get; internal set; }

    internal ArraySegment<int> XpShares { get; set; }

    /// <summary>
    /// Summons pay no XP. OwnerId identifies their summoner for this rental only.
    /// </summary>
    public bool IsSummon { get; internal set; }
    public bool IsElite { get; internal set; }

    // Only Arena prewarms mixed behaviour graphs across changes of kind.
    private LungerBehaviour _arenaLunger;
    private BulwarkBehaviour _arenaBulwark;
    private ShamanBehaviour _arenaShaman;
    private ChaserBehaviour _arenaChaser;
    private SpitterBehaviour _arenaSpitter;

    internal void WarmArena(EnemySpec ranged)
    {
        _brood = new int[BroodSpec.MaxCount];
        // Glassback reserves its vulnerability modifier when the chaser resets.
        // Prepare the capacity on every rental, including those first used as melee.
        DamageTaken.ReserveCapacity(1);
        // Scaling, one positive source (including native haste) and strongest slow.
        MoveSpeed.ReserveCapacity(3);
        _arenaLunger = new LungerBehaviour(this);
        _arenaBulwark = new BulwarkBehaviour(this);
        _arenaShaman = new ShamanBehaviour(this);
        _arenaChaser = (ChaserBehaviour)Behaviour;
        Initialise(Id, ranged, default);
        _arenaSpitter = (SpitterBehaviour)Behaviour;
    }

    public int OwnerId { get; internal set; }
    internal int ArenaOrdinal { get; set; }
    internal ArenaEnemyRuntime Arena { get; set; }
    internal ArenaExits Exits { get; set; }
    internal float RemainingShove { get; set; }
    // Spatial state belongs to this physical rental only, never the parked logical life.
    public int CommanderId { get; internal set; }
    internal float CommanderDamage { get; set; }
    public ArenaEnemyRuntime.Binding? ArenaBinding => Arena?.Current(this);

    // Campaign keeps sampling contact at its original delivery point.
    internal float? CommitContact(float multiplier = 1) =>
        Arena?.Commit(this, Spec.ContactDamage * multiplier, ContactDamage.Value * multiplier, false);
    internal int FirstChildOrdinal { get; set; }

    internal HierophantBehaviour EscortOwner { get; set; }
    internal bool IsWarding => EscortOwner?.IsWardPriest(Id) == true;
    internal bool IsHealingEscort => EscortOwner?.IsHealingPriest(Id) == true;

    /// <summary>
    /// A stalker gone hidden: no auto-aim, skill or focus selects it, though anything that reaches it
    /// still hurts it (JG-22a rule 5). False on every other kind and on the dead.
    /// </summary>
    public bool IsHidden { get; internal set; }

    /// <summary>Run seconds until which damage keeps it from hiding (JG-22a rule 6).</summary>
    internal float RevealedUntil { get; set; } = float.NegativeInfinity;

    /// <summary>
    /// Establishes a fresh agent: a new id, an archetype, a position, four stats wiped and
    /// re-based to that archetype, full health and a blank blackboard.
    /// </summary>
    /// <remarks>
    /// The single place a spawned agent's state is set, whether it was just constructed or pulled
    /// off the free list — so the two paths cannot drift. Unguarded for the reason the constructor
    /// documents.
    /// </remarks>
    internal void Initialise(int id, EnemySpec spec, Vector3 position)
    {
        Id = id;
        Spec = spec;
        IsElite = spec.IsElite;
        Position = position;
        Velocity = Vector3.Zero;
        IsVulnerable = true;
        PaysXp = true;
        XpShares = default;
        IsSummon = false;
        OwnerId = ArenaOrdinal = FirstChildOrdinal = 0;
        Arena = null;
        Exits = null;
        RemainingShove = 0;
        CommanderId = 0;
        CommanderDamage = 0;
        EscortOwner = null;
        IsHidden = false;
        RevealedUntil = float.NegativeInfinity;

        // Back to "has never died", so a recycled agent cannot inherit the previous life's death
        // stamp and be swept the moment it spawns.
        DiedAt = float.NegativeInfinity;
        ChainFuseAt = float.PositiveInfinity;
        BroodBurstAt = float.PositiveInfinity;
        BroodFacing = Vector2.UnitY;
        _broodCount = 0;

        if (spec.Brood != null)
        {
            _brood ??= new int[BroodSpec.MaxCount];
        }

        Blackboard.Reset();
        PendingBoltLanding = null;
        BoltDamage = spec.Shine?.BoltDamage ?? 0f;

        // Kept when the kind still matches and rebuilt when it does not (rule 4). The `as` is what
        // asks that question without a second field to keep in step: an agent coming back as the
        // archetype it just was finds its own behaviour and pays nothing, and one whose archetype
        // changed finds a null and builds the right kind. A Static is left with no behaviour at all,
        // which is what makes EnemySystem.Tick's dispatch the loud place for a kind nobody has
        // written yet (M1-05).
        Behaviour = spec.Behaviour switch
        {
            EnemyBehaviourKind.Chaser => _arenaChaser ?? Behaviour as ChaserBehaviour ?? new ChaserBehaviour(this),
            EnemyBehaviourKind.Spitter => _arenaSpitter ?? Behaviour as SpitterBehaviour ?? new SpitterBehaviour(this),
            EnemyBehaviourKind.Bloater => Behaviour as BloaterBehaviour ?? new BloaterBehaviour(this),
            EnemyBehaviourKind.Lunger => _arenaLunger ?? Behaviour as LungerBehaviour ?? new LungerBehaviour(this),
            EnemyBehaviourKind.Shaman => _arenaShaman ?? Behaviour as ShamanBehaviour ?? new ShamanBehaviour(this),
            EnemyBehaviourKind.Bulwark => _arenaBulwark ?? Behaviour as BulwarkBehaviour ?? new BulwarkBehaviour(this),
            EnemyBehaviourKind.Stalker => Behaviour as StalkerBehaviour ?? new StalkerBehaviour(this),
            EnemyBehaviourKind.Thornweaver => Behaviour as ThornweaverBehaviour ?? new ThornweaverBehaviour(this),
            EnemyBehaviourKind.Antlion => Behaviour as AntlionBehaviour ?? new AntlionBehaviour(this),
            EnemyBehaviourKind.Cobra => Behaviour as CobraBehaviour ?? new CobraBehaviour(this),
            EnemyBehaviourKind.StormCaller => Behaviour as StormCallerBehaviour ?? new StormCallerBehaviour(this),
            EnemyBehaviourKind.Vulture => Behaviour as VultureBehaviour ?? new VultureBehaviour(this),

            // Boss falls through to null on purpose, and it is the one kind that does so while
            // meaning something. A BossBehaviour cannot be built from an EnemySpec — it needs the
            // BossSpec that names this body, and only EnemySystem.SpawnBoss holds both — so the
            // `as` trick every other kind uses would hand a recycled agent the *previous* boss's
            // phases. Dropping it here means a boss is always given a fresh behaviour by the one
            // caller that can, and EnemySystem.Tick refuses loudly if it ever meets one without.
            _ => null,
        };

        // Ledger row 2, and the whole of its answer. Every modifier goes, whoever put it there:
        // this agent may have died at stage 40 wearing DepthScaling's three PercentMults, and it
        // is about to be handed back out as a fresh Husk at whatever depth the arena is on now.
        // Wiped *before* the re-basing below rather than after, so nothing is ever briefly true —
        // and with the no-argument overload rather than a list of known sources, because a list is
        // what gets one entry short the first time something else buffs an enemy (Stat.RemoveAll).
        // The previous life's stun, root and slow, silently (MK-06a rule 8) — and before the wipe
        // below, so its slow modifier is taken off by its own source rather than swept.
        CrowdControl.Reset();
        Poison.Reset();

        Health.MaxHp.RemoveAll();
        MoveSpeed.RemoveAll();
        ContactDamage.RemoveAll();
        DamageTaken.RemoveAll();

        MoveSpeed.Base = spec.MoveSpeed;
        ContactDamage.Base = spec.ContactDamage;

        // Base before Reset, and the order is load-bearing: Health.Reset refills Current from
        // MaxHp.Value, so re-basing afterwards would leave a recycled agent at the previous
        // archetype's hit points — a Husk arriving with a Warden's 90.
        Health.MaxHp.Base = spec.MaxHp;
        Health.Reset();

        // After the blackboard and health resets: the vulture starts this life invulnerable.
        Behaviour?.Reset();

        // Seeded after Health.Reset, and the order is load-bearing again: Blackboard.Reset zeroed
        // these two, and a zero HP fraction does not read as "not filled in yet" — it reads as
        // *dead* to every trigger that asks. An agent spawned inside EnemySystem.Tick is not
        // perceived until the next frame's Ingest, so without this line a boss would spend its
        // first tick claiming to be at zero health. The perception fields above can be left zeroed
        // because "distance zero" is merely wrong; this one is wrong in a direction something acts
        // on (M4-01a rule 6).
        Blackboard.HpFraction = Health.Fraction;
        Blackboard.ShieldFraction = Health.ShieldFraction;
    }
}
