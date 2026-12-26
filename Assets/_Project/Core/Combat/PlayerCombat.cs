using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

/// <summary>
/// The player's combat brain: what can hurt them, what they are aiming at, what they can perceive,
/// and which of that is worth telling anyone about. The one object that turns the run's enemies
/// into a target and a facing. See AR §3, §5 and §9, and CC §3.
/// </summary>
/// <remarks>
/// <para>
/// <b>It composes, it does not reimplement.</b> <see cref="Health"/> owns HP, the Aegis and
/// i-frames (M1-02); <see cref="Targeter"/> owns the 10 Hz decision and the focus override
/// (M1-04); <see cref="TargetScorer"/> owns the arithmetic (M1-03); <see cref="FocusTracker"/> owns
/// the stationary clock and the ramp it is worth (M1-13). What is new here is the wiring
/// none of them is allowed to know about: turning live <c>EnemyAgent</c>s into the plain numbers
/// the scorer reads, turning a chosen id into a direction the motor can turn towards, and turning
/// a <see cref="DamageResult"/> into the player's vocabulary of events. Each of those is a
/// translation between two things that must not name each other.
/// </para>
/// <para>
/// <b>The candidate buffer is the reason this type has a capacity.</b> Targeting runs against a
/// <see cref="ReadOnlySpan{T}"/> of <see cref="TargetCandidate"/> gathered fresh each tick, and
/// AR §4.3 forbids allocating on a per-frame path — so the array is built once, at the run's
/// concurrency cap, and refilled in place. It is the same number the snapshot and the enemy
/// registry are built with, and for the same reason: three buffers that disagree about how many
/// enemies may exist is three chances to be blind to one.
/// </para>
/// <para>
/// <b>It fires a weapon but decides nothing about geometry.</b> The <see cref="Weapon"/> decides
/// when a swing starts and when its damage lands; what that damage touches is a physical question,
/// so the damage frame leaves as a <see cref="ConeHitIntent"/> and the answer comes back as a list
/// of ids through <see cref="ResolveConeHits"/> (M1-11). Between the two, this class knows only
/// that it asked — and when the answer arrives it still never looks at a position, only at who was
/// named.
/// </para>
/// <para>
/// <b>Unless the weapon throws something, in which case nothing is asked at all</b> (M5-01). A
/// <see cref="WeaponKind.Projectile"/> damage frame produces a <see cref="Projectile"/> on
/// <see cref="PendingShot"/> rather than an intent, because an arrival is a point and a moment core
/// computes for itself — the body is owed a question only when the answer depends on colliders core
/// does not hold. The cadence above is shared exactly between the two kinds: <see cref="Weapon"/>
/// knows neither exists.
/// </para>
/// <para>
/// <b>The dash is the same round trip, asked twice as long.</b> <see cref="Charge"/> decides when
/// CC §5's dodge fires and which way it goes and nothing else (M1-14); this class raises the
/// i-frames it implies, sends the movement out as a <see cref="ChargeIntent"/>, and turns the ids
/// the body reports back through <see cref="ResolveChargeHits"/> into damage and knockback. Where a
/// cone is one wedge asked about once, a dash is a line swept over 0.22 s and reported many times,
/// so what makes the answer safe is not a request id but a window and a memory of who has already
/// been hit.
/// </para>
/// <para>
/// <b>A class may hold its fire while it moves</b> (RS-03a). The Ranger shoots standing still: while
/// it moves, <see cref="IsHoldingFire"/> is true, no swing starts, a shot still being drawn is dropped
/// and <see cref="FaceDirection"/> lets it face where it runs. <see cref="FireWhileMoving"/> is the
/// switch, and every class that ships fires on the move exactly as it did.
/// </para>
/// <para>
/// <b>Nothing here ends the run.</b> A death is published and then let go of (M1-17 wires the
/// flow), which is also why the weapon keeps its cadence through it: until the death flow exists
/// there is nothing to stop, and a rule here about not swinging while dead would be a second
/// opinion on when a run is over.
/// </para>
/// </remarks>
public sealed class PlayerCombat
{
    public const float EchoDelay = 0.15f;
    public const int MaxPendingEchoes = 2;

    /// <summary>
    /// The radius <c>CombatBlackboard.EnemiesWithin6m</c> counts. CC §6.4's Sever fires at three
    /// enemies inside it, and GD §8.1's clustering is what puts them there.
    /// </summary>
    private const float CloseRadius = 6f;

    /// <summary>
    /// The radius <c>CombatBlackboard.EnemiesWithin8m</c> counts — the Censer's cone range (CC §7),
    /// so this is "how many could I actually hit right now".
    /// </summary>
    private const float WeaponRadius = 8f;

    // Whirling Axes can trigger before enemies enter its 2 m hit radius (CH §3.7).
    private const float WhirlingAxesTriggerRadius = 2.5f;

    /// <summary>
    /// How far the shield fraction must drift from the last reported value before another
    /// <see cref="PlayerShieldChanged"/> is worth publishing. See that event's remarks: at CC §7's
    /// refill rate one 120 fps frame moves it by 0.004, so a per-frame event would be 120 a second
    /// to describe something invisible.
    /// </summary>
    private const float ShieldFractionEpsilon = 0.005f;

    /// <summary>
    /// A full circle — the widest wedge there is, and what <see cref="ConeAngle"/> clamps a live
    /// <see cref="Weapon.ConeAngleDeg"/> down to.
    /// </summary>
    /// <remarks>
    /// The same number <c>WeaponSpec</c> refuses an authored angle above, held separately rather
    /// than shared because the two say different things: there it is a validation of what a
    /// designer may type, here it is a ceiling on what a modifier stack may produce. A cone angle
    /// is the whole arc, not the half-angle.
    /// </remarks>
    private const float MaxConeAngleDeg = 360f;

    /// <summary>
    /// Below this distance the player and the target are the same point and there is no direction
    /// to give. The same floor <c>EnemySystem</c> uses, for the same reason: normalising a
    /// separation of 1e-9 yields a unit vector made of noise, and normalising zero yields a NaN
    /// facing the motor would never recover from.
    /// </summary>
    private const float MinDirectionDistance = 1e-4f;

    /// <summary>Compared squared, so the facing never takes a square root it will discard.</summary>
    private const float MinDirectionDistanceSquared = MinDirectionDistance * MinDirectionDistance;

    /// <summary>
    /// How long after a dash ends core still accepts a <see cref="ResolveChargeHits"/> report, in
    /// seconds.
    /// </summary>
    /// <remarks>
    /// The sweep is resolved at the end of the body's frame, after core has already advanced its
    /// clock past the dash's last instant, so a window that closed exactly on
    /// <c>Duration</c> would throw away the frame that finishes the movement. A tenth of a second is
    /// six frames at 60 fps and three at 30 — wide enough for a phone that is struggling, and far
    /// too narrow for the next dash, which cannot arrive for another 2.5 s.
    /// </remarks>
    private const float ChargeReportGrace = 0.1f;

    /// <summary>
    /// The line <see cref="FireWhileMoving"/> is read against: above it the class may attack while it
    /// moves (RS-03a rule 1).
    /// </summary>
    /// <remarks>
    /// Halfway between the two bases the stat is seeded with, so a +1 node on a holding class and a
    /// −1 Pact on a firing one each cross it, and nothing smaller does. A NaN stack fails the
    /// <c>&gt;</c> and holds, which is the direction that shoots nothing rather than everything.
    /// </remarks>
    private const float FireWhileMovingThreshold = 0.5f;

    /// <summary>
    /// The speed at or below which the player has stopped, squared — <c>PlayerMotor</c>'s own
    /// threshold for a velocity whose direction is noise, so "stopped" means one thing in both
    /// (RS-03a rule 2).
    /// </summary>
    private const float StillSpeedSquared =
        PlayerMotor.FacingVelocityThreshold * PlayerMotor.FacingVelocityThreshold;

    private readonly IDomainEvents _events;
    private readonly IIntentSink _intents;
    private readonly TargetingSpec _targeting;

    /// <summary>
    /// The class being played, as a content id — what a shot this character fires is stamped with.
    /// </summary>
    /// <remarks>
    /// The only thing this class keeps off <c>CharacterSpec</c> that is not a number or a block it
    /// reads every tick, and it is here because <c>Projectile.SpecId</c> is what a view picks a mesh
    /// from: a player's bolt has to be identifiable as <em>this class's</em> bolt, and the alternative
    /// — inventing an id for the weapon — would be a second name for something already named.
    /// </remarks>
    private readonly ContentId _characterId;

    /// <summary>
    /// The class's basic attack as authored: the block <see cref="Weapon"/> deliberately does not
    /// read past its own four stats — <see cref="WeaponSpec.Kind"/>,
    /// <see cref="WeaponSpec.ShotSpeed"/> and <see cref="WeaponSpec.ShotRadius"/>.
    /// </summary>
    /// <remarks>
    /// The same split <see cref="_movementSkill"/> makes, for the same reason and with the same
    /// boundary: <see cref="Weapon"/> owns <em>when</em> a swing lands, and these three describe
    /// <em>what</em> lands, which is this class's question. A weapon does not need to know it throws
    /// anything (M5-01 rule 1) — which is what left <c>Weapon.cs</c> untouched by the task that added
    /// a second kind.
    /// </remarks>
    private readonly WeaponSpec _weaponSpec;
    internal AxeSystem Axes { get; set; }
    internal AxeMasterCombat AxeMaster { get; set; }
    internal DervishCombat Dervish { get; }
    public CrescentWaveSystem Crescents => Dervish?.Waves;
    internal int BaseAxeCarry => _weaponSpec.AxeCarry;

    /// <summary>
    /// The class's authored movement skill: the numbers <see cref="Charge"/> deliberately does not
    /// read — <see cref="MovementSkillSpec.Distance"/>, <see cref="MovementSkillSpec.Duration"/>
    /// and <see cref="MovementSkillSpec.Knockback"/> — which are exactly the ones that describe
    /// what happens in the world rather than when.
    /// <para>
    /// <see cref="MovementSkillSpec.Damage"/> was a fourth until M3-12a, and is now read off
    /// <see cref="ChargeSkill.Damage"/> so that a node can move it. The spec still seeds that stat;
    /// what changed is which of the two this class asks.
    /// </para>
    /// </summary>
    private readonly MovementSkillSpec _movementSkill;
    private PetSystem _pets;

    internal void AttachPets(PetSystem pets) => _pets = pets;

    /// <summary>
    /// Preallocated at the run's enemy capacity and refilled in place every tick. Never handed out
    /// — <see cref="Targeter.Tick"/> borrows a span over the filled prefix and keeps nothing.
    /// </summary>
    private readonly TargetCandidate[] _candidates;

    /// <summary>
    /// The enemies this report has already damaged, in <c>[0, <see cref="_hitCount"/>)</c>. Rule
    /// 2's dedupe, and it lives for the length of one <see cref="ResolveConeHits"/> call.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Sized to the enemy capacity rather than to the report, because the report's length is the
    /// body's to choose and this array's is not allowed to be. It cannot overflow: an entry is
    /// written only for an id that damage actually reached, which means a registered, living
    /// agent, and there are at most a capacity of those.
    /// </para>
    /// <para>
    /// A list of ids rather than a bitset, which the spec asked for and this cannot be: enemy ids
    /// increase for the whole run and are never reused (<c>EnemyRegistry</c> rule 1), so by the
    /// hundredth spawn they are far past any bit index a capacity-sized set could offer. Scanning
    /// it is O(k²) in the number of enemies one swing hits — at most 64 × 64 comparisons, three
    /// times a second, against a dictionary that would allocate.
    /// </para>
    /// </remarks>
    private readonly int[] _hitIds;

    /// <summary>How many entries of <see cref="_hitIds"/> the current report has filled.</summary>
    private int _hitCount;

    /// <summary>
    /// The enemies the dash in progress has already damaged, in
    /// <c>[0, <see cref="_chargeHitCount"/>)</c>. The same buffer <see cref="_hitIds"/> is, sized
    /// and scanned the same way and for the same reasons.
    /// </summary>
    /// <remarks>
    /// It lives for a whole dash rather than for one call, and that is the difference between the
    /// two mechanics. A cone is asked about once, so its dedupe only has to survive a single report;
    /// a dash is swept frame by frame and reported over and over, so "each enemy takes 20 once per
    /// Charge" is a memory that has to outlast every report inside the window. Cleared when a dash
    /// starts, never when one is answered.
    /// </remarks>
    private readonly int[] _chargeHitIds;

    /// <summary>How many entries of <see cref="_chargeHitIds"/> the dash in progress has filled.</summary>
    private int _chargeHitCount;

    /// <summary>
    /// The last moment a <see cref="ResolveChargeHits"/> report will be believed:
    /// <c>start + Duration + <see cref="ChargeReportGrace"/></c>. Negative infinity before the first
    /// dash of a run, which is in the past for any clock — so a report that arrives before anyone
    /// has dashed is refused by the same comparison that refuses a late one, without a flag to say
    /// so.
    /// </summary>
    private float _chargeHitWindowUntil = float.NegativeInfinity;

    // BT-08's Bond Barrier: the grant's identity in the pool, when it comes off, and the shove a
    // break owes the next tick (ApplyDamage has no enemy list; Tick does).
    private readonly object _bondBarrier = new();
    private float _bondBarrierUntil = float.NegativeInfinity;
    private bool _bondShovePending;
    private Vector3 _bondShoveFrom;
    private float _bondShoveDistance;

    /// <summary>
    /// Whether <see cref="ChargeSkill.IsInvulnerable"/> was true as of the previous tick. The edge
    /// this class watches for: it is what turns a property anyone can read into the one
    /// <see cref="ChargeEnded"/> a run gets per dash.
    /// </summary>
    private bool _wasChargeInvulnerable;

    /// <summary>
    /// <see cref="PlayerDied"/> has gone out for the life the player is currently on.
    /// </summary>
    /// <remarks>
    /// <b>One flag in one place, and it exists because death stopped arriving only through damage</b>
    /// (M6-04 rule 8). Until the Claiming, <see cref="ApplyDamage"/> needed none:
    /// <see cref="DamageResult.Killed"/> is true only on the call that took hit points to zero, and
    /// every later call finds a dead target and reports <see cref="DamageResult.None"/>. A maximum
    /// driven to zero is the other way in — <c>Health.OnMaxHpChanged</c> pulls <c>Current</c> down
    /// and no <see cref="DamageResult"/> exists to carry <c>Killed</c> — so the two doors have to
    /// agree about what <em>"exactly once per life"</em> means, and a flag on each of them would make
    /// that a property of two objects agreeing rather than of one field.
    /// </remarks>
    private bool _deathAnnounced;

    /// <summary>
    /// The shield fraction as last announced, by either a <see cref="PlayerShieldChanged"/> or the
    /// <see cref="PlayerDamaged"/> that carried one.
    /// </summary>
    /// <remarks>
    /// The baseline is what was last *reported*, not what the value was one tick ago, and the
    /// difference is the whole rule. A refill moves the fraction by less than
    /// <see cref="ShieldFractionEpsilon"/> per frame at any frame rate a phone runs at, so a
    /// tick-to-tick comparison would never fire at all and the Aegis would silently refill behind
    /// a HUD that never redrew it.
    /// </remarks>
    private float _lastReportedShieldFraction;

    /// <summary>
    /// The last <see cref="ConeHitIntent.RequestId"/> issued. Pre-incremented, so the first swing
    /// of a run asks question 1 and 0 is never a real request.
    /// </summary>
    private int _lastConeRequestId;

    /// <summary>
    /// Which way the swing that is owed an answer was facing, on the ground plane. Written on the
    /// damage frame beside <see cref="PendingConeRequestId"/>, read once by
    /// <see cref="ResolveConeHits"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A field rather than a parameter on <see cref="ResolveConeHits"/>, and the report is why</b>
    /// (M3-12b rule 7). The answer arrives at least a frame later, from a body that was handed the
    /// facing on the <c>ConeHitIntent</c> and has no reason to hand it back — so a parameter would
    /// mean the body remembering core's geometry across a round trip and every caller of
    /// <c>ReportConeHits</c> carrying it, to say something core already knew when it asked the
    /// question. The facing belongs to the pending cone exactly as its request id does, and lives
    /// beside it.
    /// </para>
    /// <para>
    /// It is the swing's facing and not the direction to each enemy, which is
    /// <c>ResolveChargeHits</c>' answer one method down and <c>EnemyKnockbackIntent.DirectionXZ</c>'s
    /// own rule: everything one sweep catches is swept the same way, which reads as a shove rather
    /// than as an explosion.
    /// </para>
    /// </remarks>
    private Vector2 _pendingConeFacingXZ;

    /// <summary>
    /// The swing in progress has already had its damage frame: its shot has left, or its cone has been
    /// asked. Set on a <see cref="WeaponTick.DamageFrame"/>, cleared on a
    /// <see cref="WeaponTick.SwingStarted"/>.
    /// </summary>
    /// <remarks>
    /// <b>What decides whether a hold drops the swing</b> (RS-03a rule 3). A swing still drawing is
    /// dropped with <see cref="Weapon.Reset"/>, so no arrow leaves on the move and the next one starts
    /// on the first still tick. A swing whose shot has left is <em>not</em> reset: the reset clears the
    /// cadence too, and a tap of the stick straight after each arrow would then start the next draw
    /// early — a faster fire rate bought by stepping. It runs out its interval instead, and no new swing
    /// starts until the player is still.
    /// </remarks>
    private bool _swingLanded;

    /// <summary>
    /// The shots this tick's damage frame produced, in aim order: <c>[_shotHead, _shotCount)</c> are
    /// still to be taken. One for an ordinary shot, one per in-range enemy for a volley.
    /// </summary>
    /// <remarks>
    /// Sized once to the enemy capacity, the most one damage frame can loose, so a
    /// volley allocates nothing. A head rather than a shift, and both go back to zero when the last
    /// shot is taken.
    /// </remarks>
    private readonly Projectile[] _shots;

    /// <summary>The next shot <see cref="TryTakeShot"/> hands out.</summary>
    private int _shotHead;

    /// <summary>How many of <see cref="_shots"/> the last damage frame wrote.</summary>
    private int _shotCount;

    private readonly (int TargetId, float Damage, float DueAt)[] _pendingEchoes = new (int, float, float)[MaxPendingEchoes];
    private int _pendingEchoCount;
    private int _basicArrowsTowardEcho;

    public Stat EchoEvery { get; } = new(0f);
    public Stat EchoDamage { get; } = new(0f);

    private ShadeSystem _shades;
    private float _nextDecoyAt = float.NegativeInfinity;

    public Stat DecoySeconds { get; } = new(0f);
    public Stat DecoyInterval { get; } = new(8f);

    public Stat FadeBurst { get; } = new(0f);
    public Stat FadeBurstSlow { get; } = new(0f);

    private bool _isStanding;

    /// <param name="spec">
    /// The class being played. Read once, here: its health numbers seed <see cref="Health"/>, its
    /// <see cref="CharacterSpec.Targeting"/> is shared by the scorer and the targeter, which both
    /// need it and must agree about it, and its <see cref="CharacterSpec.Weapon"/> seeds
    /// <see cref="Weapon"/>.
    /// </param>
    /// <param name="events">Where the five combat events go.</param>
    /// <param name="intents">
    /// Where each damage frame's <see cref="ConeHitIntent"/>, each dash's <see cref="ChargeIntent"/>
    /// and every <see cref="EnemyKnockbackIntent"/> a dash causes are written. Held here rather than
    /// reached through the run, because this is the object that knows a swing landed and a dash
    /// began, and both have to leave on the tick that produced them.
    /// </param>
    /// <param name="enemyCapacity">
    /// The most enemies a run may hold at once, which is how long the candidate buffer and the
    /// cone-hit dedupe buffer are. It must be the number the enemy registry and the
    /// <c>WorldSnapshot</c> were built with — see the class remarks.
    /// </param>
    /// <exception cref="ArgumentNullException">Any of the three references is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="enemyCapacity"/> is not positive.</exception>
    public PlayerCombat(CharacterSpec spec, IDomainEvents events, IIntentSink intents, int enemyCapacity)
        : this(spec, events, intents, enemyCapacity, null)
    {
    }

    internal PlayerCombat(CharacterSpec spec, IDomainEvents events, IIntentSink intents, int enemyCapacity, Stat moveSpeed)
    {
        if (spec is null)
        {
            throw new ArgumentNullException(nameof(spec));
        }

        _events = events ?? throw new ArgumentNullException(nameof(events));
        _intents = intents ?? throw new ArgumentNullException(nameof(intents));

        if (enemyCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(enemyCapacity),
                enemyCapacity,
                "enemyCapacity must be greater than zero.");
        }

        _targeting = spec.Targeting;
        _movementSkill = spec.MovementSkill;
        _characterId = spec.Id;
        _weaponSpec = spec.Weapon;
        HitAndRun = new HitAndRun(moveSpeed);
        _candidates = new TargetCandidate[enemyCapacity];
        _shots = new Projectile[enemyCapacity + StormRun.MaxArrows + MaxPendingEchoes];
        _hitIds = new int[enemyCapacity];
        _chargeHitIds = new int[enemyCapacity];

        // MaxHp is a fresh Stat rather than the spec's raw number, because this is the live
        // maximum a tree node or a Pact applies to (ADR-0008). The spec stays what a designer
        // typed. A null Shield is a class without an Aegis, which Health skips entirely.
        Health = new Health(new Stat(spec.MaxHp), spec.Shield, spec.HitIFrames);

        // The spec supplies cadence for every weapon and weighted scoring for non-axe attacks.
        Targeter = new Targeter(new TargetScorer(spec.Targeting), spec.Targeting);

        // The class's basic attack, live. Its two Stats are seeded from the spec and are where
        // every damage and fire-rate modifier in the game lands, M1-13's Focus ramp first.
        Weapon = new Weapon(spec.Weapon);
        if (spec.Weapon.Kind == WeaponKind.CrescentWave)
        {
            Dervish = new DervishCombat(spec.Weapon, Weapon, Health, events, intents, enemyCapacity);
        }

        // Built after the weapon and handed its fire rate, which is the whole of the coupling: the
        // tracker moves one Stat and has no idea it belongs to a weapon. ADR-0008's first live
        // modifier, and the shape every later source of "+attack speed" copies.
        Focus = new FocusTracker(spec.Focus, Weapon.FireRate, _events);

        // CH §3.3's Kindling, for the one class that authors it (M6-07a). Built here beside the
        // other ramp rather than by the run, for Focus's reason: it moves one Stat this class owns and
        // is fed by two edges this class sees — a swing resolving and damage arriving. Null for every
        // class without one, which is an Oathbound and a Gravecaller byte for byte as they were.
        Kindling = spec.Kindling is null ? null : new Kindling(spec.Kindling, Weapon.Damage, _events);

        // RS-03b's volley, for a class that authors one. Here rather than in the run for Kindling's
        // reason: the one edge that moves it — a shot leaving — is this class's. Null for every class
        // that ships.
        Volley = spec.Volley is null ? null : new Volley(spec.Volley, _events);
        EchoEvery.Changed += OnEchoEveryChanged;
        SteadyAim = new SteadyAim(_events);
        EagleEye = new EagleEye();

        // The class's dodge, live. Its Cooldown is a Stat for the reason the weapon's two are, and
        // it is handed the whole spec rather than the cooldown alone because M5-03's Shroudstep and
        // M6-07's Blink are the same clock with a different payload — see MovementSkillKind.
        Charge = new ChargeSkill(spec.MovementSkill, _events);

        // Zero, and the only one of M3-12a's five that is new rather than promoted — see the
        // property's own remarks for what a node has to do to move it.
        HealPerKill = new Stat(0f);

        // Zero too, and for the same reason and with the same trap in it: a swing shoves nobody
        // until a node says so. See the property's own remarks.
        SwingKnockback = new Stat(0f);

        // One or zero, read off the weapon as authored (RS-03a rule 1). A Stat rather than the
        // spec's bool, so the running shot the Ranger is to earn is one ModifyStat of +1.
        FireWhileMoving = new Stat(spec.Weapon.FiresWhileMoving ? 1f : 0f);

        Blackboard = new CombatBlackboard();

        // A full Aegis is fraction 1, and a class without one is 0. Either way the baseline starts
        // where the shield does, so the first tick of a run announces nothing.
        _lastReportedShieldFraction = Health.ShieldFraction;
    }

    /// <summary>HP, the Aegis, i-frames and death. The player's, and nobody else's.</summary>
    public Health Health { get; }

    /// <summary>How far a broken Bond Barrier shoves, in metres around the player (BT-08 rule 4).</summary>
    public const float BondBarrierShoveRadius = 3f;

    /// <summary>What the Bond Barrier still holds, in shield points; zero while none stands.</summary>
    public float BondBarrier => Health.GrantedShieldOf(_bondBarrier);

    /// <summary>Which enemy the character is facing, and why. Ticked from <see cref="Tick"/>.</summary>
    /// <remarks>
    /// Exposed rather than wrapped: everything the targeter decides is read straight off it, and a
    /// mirror of its properties here would be a second answer that could only ever disagree with
    /// the first. <see cref="FocusAt"/> and <see cref="ClearFocus"/> are the one exception, and
    /// they earn it — see their remarks.
    /// </remarks>
    public Targeter Targeter { get; }

    /// <summary>
    /// The character's basic attack and its cadence. Ticked from <see cref="Tick"/>; exposed for
    /// the same reason <see cref="Targeter"/> is, and because its two <see cref="Stat"/>s are what
    /// a modifier has to reach.
    /// </summary>
    public Weapon Weapon { get; }

    internal int EnemyCapacity => _candidates.Length;

    /// <summary>
    /// CC §4.3's Focus ramp: the stationary clock, the level it is worth, and the modifier that
    /// puts it on <see cref="Weapon"/>'s fire rate. Ticked first in <see cref="Tick"/>; exposed for
    /// the same reason <see cref="Targeter"/> is.
    /// </summary>
    /// <remarks>
    /// Standing still, not the tap-to-focus of <see cref="FocusAt"/> — the design gives the two
    /// mechanics one word and this class holds both, so they are worth telling apart here: this
    /// property is a fire rate, <see cref="FocusAt"/> is a target.
    /// </remarks>
    public FocusTracker Focus { get; }

    /// <summary>
    /// CH §3.3's Kindling — consecutive weapon hits with nothing touching the player, as a modifier on
    /// <see cref="Weapon"/>'s damage — or <see langword="null"/> for a class without it, which is
    /// every class but the Emberwright.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Two doors feed it and both are this class's</b> (M6-07a rules 5 and 7).
    /// <see cref="ResolveConeHits"/> adds one stack for a swing that reached anybody, however many it
    /// reached; <see cref="ProjectileSystem"/> adds one for an orb that landed on anybody, through this
    /// property, because the landing is resolved there. <see cref="ApplyDamage"/> drops the lot when
    /// something was applied, and not when the i-frames turned it away.
    /// </para>
    /// <para>
    /// <b>A dash and a zone never feed it</b> (rule 6). <see cref="ResolveChargeHits"/> does not call
    /// it, and a zone has no door here at all — so the signature stays about aim rather than about the
    /// movement button.
    /// </para>
    /// </remarks>
    public Kindling Kindling { get; }

    /// <summary>
    /// The volley — after every <em>n</em> shots, one arrow per eligible enemy, each dealing more — or
    /// <see langword="null"/> for a class without one, which is every class that ships (RS-03b).
    /// </summary>
    /// <remarks>
    /// <b>One door feeds it</b>: <see cref="OfferShot"/> calls <see cref="Volley.Loose"/> once per
    /// damage frame that looses anything, and that answer decides whether the frame is one shot or a
    /// volley. A cone looses nothing, so a volley on a cone class never counts.
    /// </remarks>
    public Volley Volley { get; }

    public SteadyAim SteadyAim { get; }

    public EagleEye EagleEye { get; }

    /// <summary>
    /// CC §5's dodge: when it may fire, which way it goes, how long it protects, and how much of
    /// the cooldown is left. Ticked first in <see cref="Tick"/>; exposed for the same reason
    /// <see cref="Targeter"/> is, and because a press has to be able to reach
    /// <see cref="ChargeSkill.Request"/> from the command port.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The one property here a caller is expected to <em>write</em> to, through
    /// <see cref="ChargeSkill.Request"/> — which is a request rather than a trigger, so what it
    /// actually does is still this class's to decide on the next tick. Everything else on it is a
    /// read: <see cref="ChargeSkill.IsActive"/> is what suspends the motor (<c>RunSession</c>),
    /// <see cref="ChargeSkill.CooldownFraction"/> is what M1-16's button fills, and
    /// <see cref="ChargeSkill.IsInvulnerable"/> is deliberately *not* read by anything outside —
    /// the i-frames it implies are already on <see cref="Health"/>, and a second reader would be a
    /// second opinion on whether the player can be hurt.
    /// </para>
    /// <para>
    /// Named for the Oathbound's version and typed as the concrete class, and M5-03 is what
    /// settled that rather than what changed it: a Shroudstep is <em>this</em> clock with a corpse
    /// dropped on its start edge, so the second movement skill in the game added one branch to
    /// <see cref="TickCharge"/> and no interface. An <c>IMovementSkill</c> would be an abstraction
    /// with one implementation and two payloads, which is a switch spelled expensively.
    /// </para>
    /// </remarks>
    public ChargeSkill Charge { get; }

    internal void RequestMovementSkill(float now, PetSystem pets)
    {
        if (pets?.Ride is { Mounted: true } ride)
        {
            ride.RequestDash(now);
        }
        else if (Charge.IsWindGlide && (Dervish?.InPassage == true || IsDead))
        {
            return;
        }
        else if (_movementSkill.Kind != MovementSkillKind.Swap || (pets is not null && !pets.Pets.IsEmpty))
        {
            Charge.Request(now);
        }
    }

    /// <summary>
    /// Hit points restored for each enemy that dies, live. Zero until a node says otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠ Base 0 means a percentage modifier on this stat does nothing at all.</b>
    /// <see cref="Stat"/> computes <c>(Base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)</c>,
    /// so with a base of zero and no <see cref="ModifierKind.Flat"/> on the stack every percentage
    /// multiplies into zero. <b><see cref="ModifierKind.Flat"/> is the only kind that can ever move
    /// this number</b>, and a node authored as "+50 % heal per kill" heals nothing, silently and
    /// with no error anywhere. M3-12c's Retribution must be authored Flat — and a Flat node is
    /// what any *later* percentage node would then scale, which is the order to grant them in.
    /// </para>
    /// <para>
    /// <b>A stat rather than an on-kill trigger, deliberately</b> (M3-12a rule 5). One number on a
    /// kill is a number; the day a node wants "kills grant shield" or "kills leave a zone" is the
    /// day that earns the trigger primitive M3-05's Out of scope names.
    /// </para>
    /// <para>
    /// The base is zero rather than something small on purpose: a non-zero base would make every
    /// class in the game heal on kill, which is a balance change no design document asks for. The
    /// cost of zero is the paragraph above, and it is paid in writing rather than in arithmetic.
    /// </para>
    /// </remarks>
    public Stat HealPerKill { get; }

    /// <summary>
    /// How far each enemy a swing hits is shoved, in metres, live. Zero until a node says otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠ Base 0 means a percentage modifier on this stat does nothing at all.</b>
    /// <see cref="Stat"/> computes <c>(Base + ΣFlat) × (1 + ΣPercentAdd) × Π(1 + PercentMult)</c>,
    /// so with a base of zero and no <see cref="ModifierKind.Flat"/> on the stack every percentage
    /// multiplies into zero. <b><see cref="ModifierKind.Flat"/> is the only kind that can ever move
    /// this number</b> — <see cref="HealPerKill"/>'s trap exactly, measured there in M3-12a and
    /// written down here before it could be found twice.
    /// </para>
    /// <para>
    /// <b>The difference is that here the trap is unreachable, and that is what
    /// <c>KnockbackOnSwing</c> buys.</b> That primitive carries one distance and no kind, and its
    /// handler chooses <see cref="ModifierKind.Flat"/> itself, so there is no Inspector field a
    /// designer can get wrong — which is M3-12b rule 6's whole argument for a named primitive over
    /// a <see cref="PlayerStat"/> member. The warning stands anyway because this property is
    /// <see langword="public"/> and the day a second door reaches it, the arithmetic will not have
    /// changed. Nothing in <see cref="PlayerStat"/> names it, and
    /// <c>Charge_KnockbackIsNotAddressable</c> is the row that keeps it that way.
    /// </para>
    /// <para>
    /// Read once per swing by <see cref="ResolveConeHits"/>, which emits an
    /// <c>EnemyKnockbackIntent</c> per enemy hit only while the value is finite and above zero
    /// (rule 8): a stack driven negative is a pull and one driven non-finite is a teleport, and
    /// nothing in the design has asked for either.
    /// </para>
    /// </remarks>
    public Stat SwingKnockback { get; }

    /// <summary>
    /// Whether the class may attack while it moves, live: above 0.5 it may. Base 1 when
    /// <see cref="WeaponSpec.FiresWhileMoving"/> is true — every class that ships — and 0 when it is
    /// false, which is the Ranger.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A switch spelled as a number</b> (RS-03a rule 1). The owner ruled that shooting on the move
    /// is to be a skill, and a <see cref="Stat"/> makes that skill one
    /// <c>ModifyStat(FireWhileMoving, Flat, +1)</c> with no new code. Read once a tick, at the top of
    /// <see cref="Tick"/>, so a node taken mid-stage lifts the hold on the next tick.
    /// </para>
    /// <para>
    /// A percentage modifier cannot lift a hold: 0 × anything is 0, <see cref="HealPerKill"/>'s trap.
    /// The skill must be authored <see cref="ModifierKind.Flat"/>.
    /// </para>
    /// </remarks>
    public Stat FireWhileMoving { get; }

    public Stat MovingFireRate { get; } = new(1f);

    public HitAndRun HitAndRun { get; }

    /// <summary>
    /// The player is moving on a class that may not fire while it moves, so no swing starts. False on
    /// every tick of a class whose <see cref="FireWhileMoving"/> is above 0.5.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Moving means anything but stopped</b> (RS-03a rule 2): the stick pushed, a dash in flight,
    /// or the body still carrying more than <c>PlayerMotor</c>'s 0.05 m/s. So a player who lets go of
    /// the stick holds until the body has actually stopped, and the first arrow leaves from a
    /// standstill rather than from the slide.
    /// </para>
    /// <para>
    /// Every change is published as a <see cref="HoldFireChanged"/> (rule 5). <see cref="Reset"/> does
    /// not touch it: it is a reading of how the body moves, and the next tick reads it again, so a
    /// reset that cleared it without an event would leave a view drawing a hold that had ended.
    /// </para>
    /// </remarks>
    public bool IsHoldingFire { get; private set; }

    /// <summary>What the player perceives, refilled every tick. See <see cref="CombatBlackboard"/>.</summary>
    public CombatBlackboard Blackboard { get; }

    /// <summary>The player's HP has reached zero.</summary>
    public bool IsDead => Health.IsDead;

    private readonly ContentId _secondWindStatus = new("status.second-wind");
    private readonly ContentId _poisonStatus = new("status.poisoned");
    private readonly Poison _poison = new();
    private StatusBoard _status;
    private StormRunHandler _stormRun;

    public bool IsHeld { get; private set; }

    internal void AttachStormRun(StormRunHandler stormRun) => _stormRun = stormRun;

    internal void AttachShades(ShadeSystem shades) => _shades = shades;

    internal void ResetDecoy() => _nextDecoyAt = float.NegativeInfinity;

    internal void EndStormRun() => _stormRun?.Clear();

    public void AttachStatus(StatusBoard status)
    {
        _status = status;
        SteadyAim.AttachStatus(status);
        Dervish?.Rhythm.AttachStatus(status);
        HitAndRun.AttachStatus(status);
        SyncSecondWindStatus();
    }

    internal void SetKillshotWindUp(bool active)
    {
        IsHeld = active;
        Health.SetExternalInvulnerable(active || Charge.IsInvulnerable);
        if (_status is not null)
        {
            _status.RejectDebuffs = active || Charge.IsGuarding;
        }
    }

    /// <summary>
    /// A unit vector on the ground plane pointing at the current target, or <see langword="null"/>
    /// when there is nothing to point at.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Non-null on a blocked target too. CC §3.6's answer to a Warden is to hold facing on it and
    /// show the glyph — the character is looking at the thing it cannot hurt, which is what makes
    /// "go around" legible — so blockedness changes the reticle, never the facing.
    /// </para>
    /// <para>
    /// Null is the honest answer rather than a stale direction, and <c>PlayerMotor</c> reads it as
    /// "face the way you are moving". Also null when the target is standing exactly on the player:
    /// there is genuinely no direction there, and inventing one from float noise would make the
    /// character spin.
    /// </para>
    /// <para>
    /// <b>And null while the stick is pushed on a class that holds fire</b> (RS-03a rule 4), so the
    /// Ranger faces where it runs. With the stick centred it points at the target again, before the
    /// body has stopped, so the turn is under way while the slide finishes.
    /// </para>
    /// </remarks>
    public Vector3? FaceDirection { get; private set; }

    /// <summary>
    /// What one second of fire is expected to do — CC §3.2's threshold for the finisher bonus.
    /// </summary>
    /// <remarks>
    /// Copied off the <see cref="Weapon"/> at the top of every tick rather than read through it on
    /// demand, so the number the scorer weighs and the number a debug overlay shows are the same
    /// one, taken at the same moment. It is a mirror of a live stat and therefore has to be
    /// refreshed; the alternative — a property forwarding to the weapon — would be one fewer field
    /// and one more way for <see cref="Reset"/> to disagree with itself.
    /// </remarks>
    public float DpsOneSecond { get; private set; }

    /// <summary>
    /// The <see cref="ConeHitIntent.RequestId"/> of the swing waiting on an answer, or −1 when
    /// nothing is in flight.
    /// </summary>
    /// <remarks>
    /// What M1-11's <c>ReportConeHits</c> matches a fact against. Kept because the round trip is
    /// asynchronous by construction: the body answers at least a frame later, and by then the only
    /// way to know whether a report belongs to the swing that is still owed one is to have written
    /// down which swing that was. A report carrying any other id is stale and can be dropped
    /// without guessing.
    /// </remarks>
    public int PendingConeRequestId { get; private set; } = -1;

    /// <summary>
    /// The enemy the last axe pair was thrown at; 0 before any throw. BT-03: the animals' first
    /// choice while it is marked.
    /// </summary>
    public int LastThrowTargetId { get; private set; }

    /// <summary>
    /// The next shot this tick's damage frame produced, or <see langword="null"/>. Taken by the run
    /// through <see cref="TryTakeShot"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This class fires nothing; it offers shots</b> (M5-01 rule 6). It deliberately owns no
    /// <see cref="ProjectileSystem"/>, for the reason it owns no registry: it is handed the world each
    /// time it is asked to think about it, and a constructor argument here would ripple through every
    /// fixture that builds one. <c>RunSession.Tick</c> takes every shot immediately after the combat
    /// step and puts them in the air on the same tick.
    /// </para>
    /// <para>
    /// <b>A queue since RS-03b, and this is its head.</b> A volley is several shots from one damage
    /// frame, so one slot overwrote all but the last. The queue holds up to
    /// the enemy capacity in registry order, plus up to eight arrows from a Storm Run roll.
    /// </para>
    /// <para>
    /// <b>A new damage frame still replaces what was not taken</b>, which is
    /// <see cref="PendingConeRequestId"/>'s bargain exactly: a shot decided two frames ago was aimed
    /// with two-frame-old positions and is worth less than the newest one. It cannot happen while the
    /// run takes every shot every tick.
    /// </para>
    /// </remarks>
    public Projectile? PendingShot => _shotHead < _shotCount ? _shots[_shotHead] : null;

    /// <summary>Takes the next pending shot, in aim order.</summary>
    /// <remarks>
    /// The clearing half matters more than the taking half: a shot left here would be fired again on
    /// the next tick that read it, so "take" is the only operation offered and there is no way to
    /// look without also consuming. <c>RunSession</c> calls it until it answers
    /// <see langword="false"/>, every tick, which is why it answers rather than throwing when there is
    /// nothing (RS-03b rule 6).
    /// </remarks>
    /// <param name="shot">The shot, or <see langword="default"/> when there was none.</param>
    /// <returns>Whether there was a shot to take.</returns>
    public bool TryTakeShot(out Projectile shot)
    {
        if (_shotHead >= _shotCount)
        {
            shot = default;
            return false;
        }

        shot = _shots[_shotHead];
        _shotHead++;

        if (_shotHead == _shotCount)
        {
            ClearShots();
        }

        return true;
    }

    /// <summary>
    /// Applies <paramref name="amount"/> to the player at time <paramref name="now"/> and announces
    /// what happened.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The single door damage comes through, so that "the player was hurt" has one publisher. M1-18
    /// calls it for a Husk's strike; M2-07 will for a projectile.
    /// </para>
    /// <para>
    /// A call that did nothing says nothing. <see cref="Health"/> reports
    /// <see cref="DamageResult.None"/> for a non-positive amount and for a target that is already
    /// dead, and neither is news — publishing a <see cref="PlayerDamaged"/> of zeroes would flash
    /// the HUD for a hit that never arrived, and a second event for a corpse would make death
    /// arrive twice. A <see cref="DamageResult.Blocked"/> result is the opposite case and is
    /// published: something arrived and the i-frames turned it away, which CC §7's half-second is
    /// invisible without.
    /// </para>
    /// </remarks>
    /// <param name="amount">Damage to apply. Zero, negative and NaN all do nothing.</param>
    /// <param name="now">Simulated run time, in seconds — <c>RunState.Time</c>, never a wall clock.</param>
    /// <returns>The outcome of the hit, including a block by the roll guard.</returns>
    public DamageResult ApplyDamage(float amount, float now)
    {
        RideImpact impact = default;
        return ApplyDamage(amount, now, ref impact);
    }

    internal DamageResult ApplyDamageFrom(float amount, float now, Vector3 source)
    {
        RideImpact impact = default;
        return ResolveDamage(amount, now, ref impact, 0, source);
    }

    public DamageResult ApplyDamage(float amount, float now, ref RideImpact impact, int enemyId = 0)
        => ResolveDamage(amount, now, ref impact, enemyId, null);

    private DamageResult ResolveDamage(float amount, float now, ref RideImpact impact, int enemyId, Vector3? source)
    {
        if (Redirect(amount, now, enemyId, ref impact, out DamageResult redirected))
        {
            return redirected;
        }

        amount *= SteadyAim.IncomingMultiplier;
        float windBefore = Dervish?.Barrier.BeforeDamage(now) ?? 0f;
        float barrierBefore = BondBarrier;
        bool guarded = false;
        if (amount > 0f && !IsDead && Charge.IsGuardingAt(now))
        {
            // Check ordinary i-frames against this hit's time before spending the guard.
            Health.Tick(0f, now);
            guarded = !Health.IsInvulnerable && Charge.ConsumeGuard();
            if (guarded)
            {
                _status?.Clear(_secondWindStatus);
            }
        }

        DamageResult result = guarded
            ? new DamageResult(0f, 0f, blocked: true, killed: false)
            : Health.ApplyDamage(amount, now);
        Dervish?.Barrier.AfterDamage(windBefore, source - Blackboard.PlayerPosition);

        // BT-08 rule 4. Read here because a hit the granted pool took whole reports Applied 0 and
        // leaves below, and that hit breaks the barrier as surely as one that bled through.
        bool barrierBroke = barrierBefore > 0f && !(BondBarrier > 0f);

        // Spelled as "nothing arrived" rather than as a comparison against None, so a future
        // DamageResult field cannot quietly change what counts as silence.
        if (!result.Blocked && !(result.Applied > 0f))
        {
            if (barrierBroke)
            {
                BreakBondBarrier();
            }

            return result;
        }

        // Moved before the publish, so a handler that damages the player again from inside this
        // event sees a baseline that already includes this hit.
        _lastReportedShieldFraction = Health.ShieldFraction;

        // **Kindling breaks on damage that landed, and on nothing else** (M6-07a rule 7). A blocked
        // hit reaches this line — it is published below — but applied nothing, so the ramp stands:
        // CC §5's i-frames exist to make a dodge worth something, and a signature that broke on the
        // frame after a clean one would punish the player for dodging. Damage that went entirely to
        // a shield *does* break it; no class in V1 has both, and M7's fourth might. Before the
        // publish, for the baseline's reason above.
        if (result.Applied > 0f)
        {
            Kindling?.OnPlayerDamaged();
        }

        try
        {
            _events.Publish(new PlayerDamaged(
                result.ToShield,
                result.ToHp,
                Health.Fraction,
                Health.ShieldFraction,
                result.Blocked,
                guarded));
        }
        finally
        {
            if (guarded)
            {
                // Reject this hit's debuffs through its blocked-damage notification.
                SyncSecondWindStatus();
            }
        }

        // BT-08 rule 4: after the hit is announced, so the break reads as its consequence.
        if (barrierBroke)
        {
            BreakBondBarrier();
        }

        // **Routed through the one publisher rather than publishing here** (M6-04 rule 8). Killed is
        // true only on the call that took HP to zero and every later call finds a dead target and
        // returns None above, so this branch was already exactly-once on its own — but it is no
        // longer the only way a player can die, and the second way has no DamageResult to be
        // exactly-once about. One publisher, one flag, one place.
        if (result.Killed)
        {
            AnnounceDeath(now);
        }

        return result;
    }

    /// <summary>Poison stacks on the hero; zero while clean.</summary>
    public int PoisonStacks => _poison.Stacks;

    /// <summary>
    /// Adds a poison stack worth <paramref name="maxHpFractionPerStackPerSecond"/> of max HP per
    /// second, capped at <paramref name="maxStacks"/>. Refused while the hero is externally
    /// invulnerable or the status board refuses debuffs.
    /// </summary>
    /// <returns>True when the stacks or the remaining time grew.</returns>
    public bool ApplyPoison(float maxHpFractionPerStackPerSecond, float seconds, int maxStacks)
    {
        if (IsDead || Health.IsExternallyInvulnerable || (_status is not null && _status.RejectDebuffs)
            || !(maxHpFractionPerStackPerSecond > 0f) || !(seconds > 0f) || maxStacks < 1)
        {
            return false;
        }

        bool grew = _poison.Apply(maxHpFractionPerStackPerSecond * Health.MaxHp.Value, seconds, maxStacks);
        _status?.Post(_poisonStatus, isBuff: false, _poison.Remaining, _poison.Stacks);

        return grew;
    }

    /// <summary>
    /// Damage over time: no hit i-frames are checked or started. Refused while externally
    /// invulnerable (reports <see cref="DamageResult.Blocked"/>, publishes nothing).
    /// </summary>
    public DamageResult ApplyPulse(float amount, float now)
    {
        RideImpact impact = default;
        return ApplyPulse(amount, now, ref impact);
    }

    public DamageResult ApplyPulse(float amount, float now, ref RideImpact impact, int enemyId = 0)
    {
        if (Redirect(amount, now, enemyId, ref impact, out DamageResult redirected))
        {
            return redirected;
        }

        float windBefore = Dervish?.Barrier.BeforeDamage(now) ?? 0f;
        float barrierBefore = BondBarrier;
        DamageResult result = Health.ApplyPulse(amount, now);
        Dervish?.Barrier.AfterDamage(windBefore, null);
        if (result.Blocked || !(result.Applied > 0f))
        {
            return result;
        }

        bool barrierBroke = barrierBefore > 0f && !(BondBarrier > 0f);
        _lastReportedShieldFraction = Health.ShieldFraction;
        Kindling?.OnPlayerDamaged();
        _events.Publish(new PlayerDamaged(result.ToShield, result.ToHp, Health.Fraction, Health.ShieldFraction,
            blocked: false, guarded: false, isPulse: true));
        if (barrierBroke)
        {
            BreakBondBarrier();
        }

        if (result.Killed)
        {
            AnnounceDeath(now);
        }

        return result;
    }

    private bool Redirect(float amount, float now, int enemyId, ref RideImpact impact, out DamageResult result)
    {
        if (_pets?.Ride?.Mounted == true)
        {
            _pets.ExpireApex(now);
            if (_pets.Ride.Mounted)
            {
                result = _pets.ApplyDamage(_pets.Pets[0].Id, amount, now, enemyId, ref impact);
                return true;
            }
        }

        result = DamageResult.None;
        return !impact.TryClaim(false);
    }

    private void TickPoison(float dt, float now)
    {
        if (_poison.Stacks == 0)
        {
            return;
        }

        if (IsDead)
        {
            ClearPoison();
            return;
        }

        bool ended = _poison.Tick(dt, out int pulses);
        float damage = _poison.PulseDamage;
        for (int i = 0; i < pulses; i++)
        {
            ApplyPulse(damage, now);
        }

        if (ended)
        {
            _status?.Clear(_poisonStatus);
        }
    }

    private void ClearPoison()
    {
        _poison.Reset();
        _status?.Clear(_poisonStatus);
    }

    /// <summary>
    /// Publishes <see cref="PlayerDied"/> if the player is dead and it has not been said yet.
    /// </summary>
    /// <param name="now">
    /// Simulated run time, in seconds — <c>RunState.Time</c>, never a wall clock. The same clock
    /// <see cref="ApplyDamage"/> stamps a death with.
    /// </param>
    /// <remarks>
    /// <para>
    /// <b>The one publisher of <see cref="PlayerDied"/> in the project, now reachable by a death that
    /// arrives without a <see cref="DamageResult"/></b> (M6-04 rule 8). <c>Health.OnMaxHpChanged</c>
    /// asked for this in writing: <em>"no <c>DamageResult</c> exists to carry <c>Killed</c> … that is
    /// a content mistake rather than a mechanic (nothing in V1 removes max HP), and the first thing
    /// that does needs the owner to check <c>IsDead</c> after the change."</em> GD §10.2's Claiming
    /// is the first thing in V1 that removes maximum hit points and its 75 row is the second, so this
    /// is that owner. Without it a run drained to nothing would end — <c>RunSession.Tick</c> reads
    /// <see cref="IsDead"/> — with the HUD, the haptics and every other subscriber never told.
    /// </para>
    /// <para>
    /// <b>Silent for the living and silent twice</b>, so a caller can announce unconditionally after
    /// anything that might have killed the player. The flag is cleared by <see cref="Reset"/> and
    /// nowhere else, which is what makes <em>"once per life"</em> mean a life rather than a run.
    /// </para>
    /// </remarks>
    public void AnnounceDeath(float now)
    {
        if (_deathAnnounced || !Health.IsDead)
        {
            return;
        }

        _deathAnnounced = true;
        ClearDervish();
        ClearPoison();
        ClearEchoes();
        ResetDecoy();
        EndStormRun();
        SetKillshotWindUp(false);
        _events.Publish(new PlayerDied(now));
    }

    /// <summary>
    /// Pays out <see cref="HealPerKill"/> for <paramref name="kills"/> deaths, and reports how much
    /// hit point actually went in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The other end of <c>EnemySystem.DrainKills</c>, called once a tick by <c>RunSession</c> and
    /// by nothing else — beside the experience drain and, like it, after the death check, so a kill
    /// that lands on the tick the player dies heals a corpse nothing (M3-01a rule 6's ordering).
    /// </para>
    /// <para>
    /// <b>Unconditional and cheap.</b> The overwhelming majority of ticks pass zero, and every run
    /// this build ships has <see cref="HealPerKill"/> at zero for all of them, so the common path is
    /// one multiply and a <c>Heal</c> that returns immediately — <c>Health.Heal</c> is already
    /// silent for a non-positive amount, for a full bar and for a corpse. There is no branch here
    /// for a caller to get wrong.
    /// </para>
    /// <para>
    /// Nothing is published. A heal is not news the way damage is, and the HUD reads
    /// <c>Health.Fraction</c> — M3-13b is the task that decides whether a heal should flash.
    /// </para>
    /// </remarks>
    /// <param name="kills">
    /// Deaths since the last drain. Zero and negative both heal nothing, the second because a
    /// negative count is a caller bug that must not become a heal of negative size.
    /// </param>
    /// <returns>The hit points actually restored; zero on almost every tick of almost every run.</returns>
    public float HealForKills(int kills)
    {
        if (kills <= 0)
        {
            return 0f;
        }

        // Read once for the whole payout, like the cone's damage and for the same reason: three
        // kills drained together are worth three times one number, not the sum of three readings.
        return Health.Heal(kills * HealPerKill.Value);
    }

    /// <summary>
    /// The body has answered the outstanding <see cref="ConeHitIntent"/>: everyone in
    /// <paramref name="enemyIds"/> takes one swing's damage.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Half of a round trip, and the half that has to be suspicious.</b> The question left on a
    /// damage frame and the answer arrives at least a frame later, so a report can be stale, a
    /// duplicate, or name enemies that have died in between. Each of those is handled by refusing
    /// rather than by guessing: no pending request means nothing is owed an answer and this report
    /// is dropped whole (which is also what makes a second report for one swing a no-op), and the
    /// pending id is cleared before any damage lands so that nothing a handler does from inside an
    /// <c>EnemyDamaged</c> can spend the same swing twice.
    /// </para>
    /// <para>
    /// <b>The report is matched by "is one owed", not by id.</b> Only one cone can be outstanding
    /// — a second damage frame overwrites <see cref="PendingConeRequestId"/> rather than queueing,
    /// because a swing whose answer arrives after the next swing has already been thrown is a
    /// swing whose geometry is two frames stale and worth less than the newest one. The id
    /// therefore rides on the intent for the body's own bookkeeping and for a log to make sense
    /// of, and this method needs only the flag. M1-15's Charge is the first thing that can put two
    /// requests in one tick, and it brings its own fact rather than sharing this one.
    /// </para>
    /// <para>
    /// <b>Damage is read once, for the whole report.</b> One swing is one number, so an enemy hit
    /// at the start of the arc and one at the end take the same 13 even if a modifier lands
    /// between them — which cannot happen inside this loop today, and would be a bug the day
    /// something publishes into a stat from an <c>EnemyDamaged</c> handler.
    /// </para>
    /// <para>
    /// <b>And the swing shoves, once a node says so</b> (M3-12b rule 5). <see cref="SwingKnockback"/>
    /// has a base of zero, so every run this build plays takes one comparison and emits nothing;
    /// with a <c>KnockbackOnSwing</c> node taken, each enemy the swing reached gets an
    /// <c>EnemyKnockbackIntent</c> in the direction the swing was thrown. The machinery is the
    /// Charge's, unchanged since M1-15 — which is what that struct's own remarks predicted would
    /// happen the day something else pushed an enemy.
    /// </para>
    /// <para>
    /// Nothing here allocates: a span in, a preallocated dedupe buffer, a struct result per id, and
    /// a struct intent per shove.
    /// </para>
    /// </remarks>
    /// <param name="enemyIds">
    /// Who the body found standing in the wedge. Duplicates are ignored, ids it does not recognise
    /// and ids that are already dead are no-ops — a view lagging a frame behind a death is normal
    /// and must not be an error. Borrowed for the duration of the call and never retained.
    /// </param>
    /// <param name="now">Simulated run time, in seconds — <c>RunState.Time</c>.</param>
    /// <param name="enemies">
    /// The run's enemies, for the one thing this needs from them. Passed in rather than held, for
    /// the reason <see cref="FocusAt"/> gives: this class deliberately owns no registry and is
    /// handed the world each time it is asked to think about it.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// More distinct enemies were damaged by one swing than this was built for — see
    /// <see cref="_hitIds"/>, which is unreachable while the capacities agree, and loud rather than
    /// silently un-deduplicated if they ever do not.
    /// </exception>
    public void ResolveConeHits(ReadOnlySpan<int> enemyIds, float now, EnemySystem enemies)
    {
        if (PendingConeRequestId < 0)
        {
            return;
        }

        PendingConeRequestId = -1;

        float damage = Weapon.Damage.Value;

        // Read once for the whole report, like the damage above and for its reason: one swing is
        // one shove, whatever a handler does between two enemies.
        //
        // **Asked here rather than per enemy, and the spelling is the guard** (rule 8, AR §18.3).
        // `> 0f` is false for NaN as well as for everything at or below zero, so a stack nobody can
        // read shoves nobody; infinity is asked about separately because it passes a `> 0` test,
        // and an infinite shove is a teleport rather than a knockback. A base of zero means the
        // common path — every run this build plays — takes one comparison and emits nothing.
        float knockback = SwingKnockback.Value;
        bool shoves = knockback > 0f && !float.IsInfinity(knockback);

        // The swing's facing, sampled when the question was asked. Read before the loop so that
        // every enemy one report names is swept the same way, which is EnemyKnockbackIntent's own
        // rule and what tells a cone shove apart from a blast.
        Vector2 shove = _pendingConeFacingXZ;

        _hitCount = 0;

        for (int i = 0; i < enemyIds.Length; i++)
        {
            int id = enemyIds[i];

            if (AlreadyHit(id))
            {
                continue;
            }

            // `this` is what a blast would be resolved against: killing an enemy can now hurt the
            // player, because an archetype carrying an ExplosionSpec goes off where it died
            // (M2-08 rule 3). A cone hit that kills a Bloater in melee therefore costs the swinger.
            DamageResult result = enemies.ApplyHeroDamage(id, damage, now, this);

            // Recorded only when the hit reached something, which is what bounds the buffer: an
            // id that resolved to nothing costs nothing to process again, and one that was
            // already a corpse is a no-op the second time for the same reason it was the first.
            if (!result.Blocked && !(result.Applied > 0f))
            {
                continue;
            }

            RecordHit(id);

            // **Below RecordHit, so the shove is per enemy the swing actually reached** (rule 5).
            // An id that resolved to nothing or was already a corpse has been skipped above and is
            // not shoved; one the swing killed *is*, for the reason ResolveChargeHits gives — it
            // was hit, the shove is what that looks like, and a corpse sliding a metre while it
            // dissolves is better than one that plants itself the instant it dies.
            if (shoves)
            {
                _intents.EnemyKnockback(new EnemyKnockbackIntent(id, shove, knockback));
            }
        }

        // **One swing is one stack however many it caught** (M6-07a rule 5). CH §3.3 counts *hits*,
        // and a swing that reached four would otherwise fill the ramp in eight. After the loop, so the
        // damage every enemy took above was read before the swing raised it; and a swing that reached
        // nobody is a miss, which neither adds nor resets.
        if (_hitCount > 0)
        {
            Kindling?.OnWeaponHitLanded();
        }
    }

    /// <summary>
    /// The body has swept part of a dash: everyone in <paramref name="enemyIds"/> is passed
    /// through, for one Charge's damage and one Charge's shove.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The other half of a round trip, and a different shape from
    /// <see cref="ResolveConeHits"/>.</b> A cone is one wedge at one instant, matched by a pending
    /// request and spent by the first answer. A dash is a line swept over 0.22 s that no single
    /// overlap describes, so the body reports it frame by frame and this method is called several
    /// times per dash on purpose. What keeps that safe is not a request id but the two things below:
    /// a window, and a memory.
    /// </para>
    /// <para>
    /// <b>The window is a clock, not a flag</b> — <see cref="_chargeHitWindowUntil"/>, which is the
    /// dash's end plus <see cref="ChargeReportGrace"/>. A report from before anyone dashed and a
    /// report from a dash that finished last second are refused by the same comparison, so there is
    /// no state to get out of step with the skill's own.
    /// </para>
    /// <para>
    /// <b>The memory is per dash, not per report.</b> <see cref="_chargeHitIds"/> is cleared when a
    /// dash starts and holds until the next one, which is what makes CC §5's "20 to everything
    /// passed through" a per-Charge promise: an enemy the body names on ten consecutive frames of
    /// one sweep takes 20, not 200.
    /// </para>
    /// <para>
    /// <b>Aliveness is asked here rather than inferred from the damage</b>, unlike
    /// <see cref="ResolveConeHits"/>, and the difference matters for a skill nobody has written yet.
    /// A Charge always damages, so "did anything land" and "was there anyone there" are the same
    /// question for it — but M5-03's Shroudstep is authored at zero damage with knockback of its
    /// own, and reading the answer off the damage would leave it shoving nothing. The registry is
    /// asked directly, which costs one dictionary lookup per id and never allocates.
    /// </para>
    /// <para>
    /// The knockback goes out even for an enemy this hit killed. It was passed through, the shove
    /// is what that looks like, and a corpse sliding a metre while it dissolves is better than one
    /// that plants itself the instant it dies.
    /// </para>
    /// <para>
    /// <b>A dash that deals nothing touches nobody</b> (RS-03a rule 8). Each half is asked on its own:
    /// no damage call when the damage is not above zero, and no shove when the knockback is not. A
    /// dash with neither — the Shroudstep, the Blink, the Ranger's roll — returns before it records
    /// anyone, so it passes through a pack without a zero-damage hit or a zero-metre shove.
    /// </para>
    /// </remarks>
    /// <param name="enemyIds">
    /// Who the body has swept through so far. Duplicates, ids an earlier frame of this dash already
    /// reported, unknown ids and corpses are all no-ops. Borrowed for the call and never retained.
    /// </param>
    /// <param name="now">Simulated run time, in seconds — <c>RunState.Time</c>.</param>
    /// <param name="enemies">
    /// The run's enemies, for the aliveness check and the damage. Passed in rather than held, for
    /// the reason <see cref="ResolveConeHits"/> gives.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// One dash damaged more distinct enemies than this was built for — unreachable while the
    /// capacities agree, and loud rather than silently un-deduplicated if they ever do not.
    /// </exception>
    public void ResolveChargeHits(ReadOnlySpan<int> enemyIds, float now, EnemySystem enemies)
    {
        // Negated rather than `now > _chargeHitWindowUntil`, so a report stamped with a clock that
        // has gone non-finite is refused rather than believed. The same direction every comparison
        // in this class takes.
        if (Charge.IsWindGlide || !(now <= _chargeHitWindowUntil))
        {
            return;
        }

        // Read once for the whole report, like the cone's damage and for the same reason: one dash
        // is one number, whatever a handler does in between.
        //
        // **This is the line the old comment said would change, and M3-12a is where it did.** The
        // damage now comes off ChargeSkill's Stat, so a node can reach it; the knockback still
        // comes off the spec, deliberately — 4 m is a positioning number rather than a power one,
        // and none of v1's twelve nodes wants it (M3-12a rule 3).
        float damage = Charge.Damage.Value;
        float knockback = _movementSkill.Knockback;

        // Rule 8. `> 0f` is false for NaN too, so a stack nobody can read deals nothing, as it did
        // when it reached ApplyDamage. The knockback is authored and validated finite.
        bool deals = damage > 0f;
        bool shoves = knockback > 0f;

        if (!deals && !shoves)
        {
            return;
        }

        // The dash's direction, not the direction to each enemy: everything a Charge passes through
        // is swept the same way. See EnemyKnockbackIntent.DirectionXZ.
        Vector2 direction = Charge.Direction;

        for (int i = 0; i < enemyIds.Length; i++)
        {
            int id = enemyIds[i];

            if (AlreadyChargeHit(id))
            {
                continue;
            }

            if (!enemies.Registry.TryGet(id, out EnemyAgent agent) || !agent.IsAlive)
            {
                continue;
            }

            // Recorded before the damage lands, so that nothing a handler does from inside an
            // EnemyDamaged can get the same enemy hit twice by this dash.
            RecordChargeHit(id);

            // `this` for the reason ResolveConeHits passes it: a Charge that kills a Bloater is a
            // Charge that set one off, and the dash's own i-frames are what decide whether the
            // blast reaches the player — PlayerCombat.ApplyDamage owns that question, not the blast.
            if (deals)
            {
                enemies.ApplyHeroDamage(id, damage, now, this);
            }

            if (shoves)
            {
                _intents.EnemyKnockback(new EnemyKnockbackIntent(id, direction, knockback));
            }
        }
    }

    /// <summary>
    /// The player tapped <paramref name="worldPoint"/>: focus whatever living enemy is nearest it
    /// within <see cref="FocusResolver.RadiusMetres"/>, or drop the focus when nothing is (CC §3.4).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The one place a point becomes a focus, which is why it is a method here rather than a
    /// forward to <see cref="Targeter.Focus"/>: the targeter is handed ids and knows nothing about
    /// space, and the resolver is pure arithmetic that knows nothing about targeting. Joining them
    /// is exactly this class's job, the same translation it already does between agents and
    /// candidates.
    /// </para>
    /// <para>
    /// <b>Tapping bare ground clears.</b> CC §3.4 is explicit, and it is the only way back to
    /// auto-aim a thumb has: there is no second gesture, and a focus the player cannot cancel would
    /// be a worse override than none.
    /// </para>
    /// <para>
    /// Nothing lands until the next <see cref="Tick"/> — <see cref="Targeter.Focus"/> defers, for
    /// the reason it documents — so a tap and its consequence are separated by at most one frame,
    /// and the <c>TargetChanged</c> that announces it comes out of the tick like every other
    /// targeting decision rather than from inside an input callback.
    /// </para>
    /// </remarks>
    /// <param name="worldPoint">Where the tap landed on the ground plane, in world metres. Y is ignored.</param>
    /// <param name="enemies">
    /// Every registered enemy — <c>EnemyRegistry.Alive</c>, the same span <see cref="Tick"/> is
    /// handed. Passed in rather than held, because this class deliberately owns no registry: it is
    /// given the world each time it is asked to think about it, and a retained span would be a
    /// dangling one the moment anything spawned.
    /// </param>
    public void FocusAt(Vector3 worldPoint, ReadOnlySpan<EnemyAgent> enemies)
    {
        int id = FocusResolver.Resolve(worldPoint, enemies, FocusResolver.RadiusMetres);

        // Spelled as the two branches rather than relying on Focus(-1) folding into ClearFocus,
        // because the reader here should not have to know that it does.
        if (id >= 0)
        {
            Targeter.Focus(id);
            return;
        }

        Targeter.ClearFocus();
    }

    /// <summary>Drops the player's focus, returning target selection to scoring.</summary>
    /// <remarks>
    /// A forward, and the only one on this class. It exists so that the two halves of the focus
    /// command arrive through one object — <c>RunSession</c> implements <c>IPlayerCommands</c> by
    /// calling this pair, and having one of them reach into <see cref="Targeter"/> while the other
    /// did not would make the port's two members look like they belonged to different systems.
    /// </remarks>
    public void ClearFocus() => Targeter.ClearFocus();

    /// <summary>
    /// One frame of the player's fight: gather, target, tick health, perceive, face, swing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The order is the rule.</b> Candidates are built from positions the run has already
    /// ingested this frame, so targeting decides on where enemies are now rather than where they
    /// were; the target is chosen before the blackboard records it; the facing is derived from the
    /// decision the targeter just made; and the weapon swings last, at whatever that decision left
    /// it pointing at. Reversing any pair would leave one of them answering with last frame's
    /// world.
    /// </para>
    /// <para>
    /// <see cref="DpsOneSecond"/> is refreshed before the targeting pass rather than after it, so
    /// CC §3.2's finisher bonus is weighed against this tick's fire rate. A weapon that just got
    /// 30 % faster should start preferring the wounded enemy immediately, not next frame.
    /// </para>
    /// <para>
    /// No null guard on <paramref name="snapshot"/>, for the reason <c>RunSession.Tick</c> gives:
    /// this runs 60 times a second against one instance the builder owns for a whole run, so a null
    /// could only be the first tick after a mis-wired scope — a failure that arrives immediately
    /// and unmissably either way.
    /// </para>
    /// </remarks>
    /// <param name="dt">Seconds since the previous tick — the snapshot's <c>Dt</c>.</param>
    /// <param name="now">Simulated run time at the end of this step.</param>
    /// <param name="snapshot">This frame's world, for the player's position and the move stick.</param>
    /// <param name="enemies">
    /// Every registered enemy, the dead included — <c>EnemyRegistry.Alive</c>. Borrowed for the
    /// duration of the call and never retained.
    /// </param>
    /// <param name="bodyFacing">
    /// Which way the character is currently pointing: <c>PlayerMotor.Facing</c>, a unit vector on
    /// the ground plane. The swing arc is centred on it, so it is the body's facing rather than the
    /// direction to the target — a cone that always landed on the target regardless of where the
    /// character was pointing is exactly the auto-aim CC §3.5 says players stop trusting.
    /// <para>
    /// Passed in rather than read, because the motor is the run's to tick and this class must not
    /// hold a handle it could advance. It is the facing as of the previous tick — the run turns the
    /// motor <em>after</em> combat decides where to look — so a swing that lands while the
    /// character is still turning is aimed up to one frame of rotation behind the pose that gets
    /// drawn: 12° at 60 fps, inside a 60° arc, and only while turning. The same one-frame lag
    /// ADR-0003 accepts on positions, and cheaper than the alternative, which is a frame of latency
    /// on the targeting decision itself.
    /// </para>
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// There are more enemies than the capacity this was built with. Loud rather than truncated:
    /// silently dropping the tail would make the character blind to enemies the run knows about,
    /// and the two numbers come from one constant precisely so this cannot happen.
    /// </exception>
    /// <param name="lures">
    /// Where a Shroudstep's decoy goes, or null for a run that has none. Passed in rather than
    /// held, for the reason this class is handed the enemies and the snapshot: it owns no view of
    /// the world, and a constructor argument would ripple through every fixture that builds one.
    /// Null means "nowhere to put a decoy" and the blink still happens, which is what every run of
    /// the Oathbound is — see <see cref="TickCharge"/>.
    /// </param>
    /// <param name="minions">
    /// The army whose size the blackboard reports, or null for a class that raises none — which is
    /// every class but the Gravecaller. <see cref="LureSystem"/>'s treatment one parameter over and
    /// its reason: this class owns no view of the world, and a constructor argument would ripple
    /// through every fixture that builds one. Null reads as <b>zero standing</b>, which is the
    /// honest count for a run that holds no <c>MinionSystem</c> at all (M5-06a rules 6 and 7).
    /// </param>
    /// <param name="zones">
    /// Where a Blink's fire pool goes, or null for a run that has nowhere to put one — M6-07b rule 3,
    /// and <paramref name="lures"/>' treatment exactly: passed rather than held, and null means the
    /// blink still happens and leaves nothing.
    /// </param>
    public void Tick(
        float dt,
        float now,
        WorldSnapshot snapshot,
        ReadOnlySpan<EnemyAgent> enemies,
        Vector3 bodyFacing,
        LureSystem lures = null,
        MinionSystem minions = null,
        ZoneSystem zones = null,
        PetSystem pets = null)
    {
        // Before the ramp, because the ramp asks it a question. A dash that started this tick has
        // to be in flight by the time "am I moving" is answered, or the tick it begins on would be
        // counted as another tick of standing still.
        if (pets != null)
        {
            AttachPets(pets);
            if (pets.Ride?.Mounted == true)
            {
                pets.ExpireApex(now);
            }
        }
        Dervish?.Barrier.Expire(now);
        Dervish?.Rhythm.Tick(dt);
        _stormRun?.ExpireBeforeRoll(now);
        bool rollEnded = TickCharge(dt, now, snapshot.MoveInput, bodyFacing, snapshot.PlayerPosition, lures, zones, pets);
        ExpireBondBarrier(now);
        ResolveBondShove(enemies);

        // Then the ramp, and before DpsOneSecond is read below. It is the only thing in the tick
        // that changes the fire rate, so running it here is what lets the rest of the tick — the
        // finisher bonus, the swing cadence — see this frame's rate rather than last frame's.
        //
        // Two ways to be moving, and the dash is the one that is invisible to the stick: CC §5's
        // 10 m happen with the thumb wherever it likes, including nowhere, and a ramp that survived
        // one would pay out for the dodge it is supposed to be the alternative to. M1-13 left this
        // expression as the seam and this is it being used.
        //
        // Spelled as "not exactly zero" rather than "greater than zero", which is the same
        // direction the old inline clock took and matters for one input: a NaN stick fails the
        // equality and counts as movement, so a broken input resets the ramp instead of quietly
        // ramping forever. See FocusTracker.LevelAt for the other half of the same care.
        bool stickPushed = snapshot.MoveInput.LengthSquared() != 0f;
        HitAndRun.TrackPosition(snapshot.PlayerPosition, now);

        Focus.Tick(dt, stickPushed || Charge.IsActive);

        // RS-03a: whether this class may fire on the move, read once so the hold, the facing and the
        // swing below all see the same answer. Beside the ramp, because it is the other question
        // about moving, and after the dash, whose flight counts as moving here too.
        bool firesWhileMoving = FireWhileMoving.Value > FireWhileMovingThreshold;

        _isStanding = !Charge.IsActive
            && snapshot.PlayerVelocity.LengthSquared() <= StillSpeedSquared;
        if (!_isStanding)
        {
            SteadyAim.OnMoved();
        }

        UpdateHoldFire(firesWhileMoving, stickPushed, snapshot.PlayerVelocity);

        DpsOneSecond = Weapon.DpsOneSecond;

        int count = BuildCandidates(snapshot.PlayerPosition, enemies);

        AxeTargeting? axes = _weaponSpec.Kind == WeaponKind.ReturningAxe
            ? new AxeTargeting(Weapon.Range.Value) : null;
        if (Dervish != null)
        {
            Targeter.TickWaves(dt, _candidates.AsSpan(0, count), DpsOneSecond, ConeRange(Dervish.Reach));
        }
        else
        {
            Targeter.Tick(dt, _candidates.AsSpan(0, count), DpsOneSecond, axes);
        }

        if (Targeter.ChangedThisTick)
        {
            _events.Publish(new TargetChanged(
                Targeter.CurrentTargetId,
                // "This target is the focused one", not "a focus is held" — see the event's
                // remarks. Guarded against −1 so that no target and no focus cannot both be −1 and
                // read as a match.
                Targeter.CurrentTargetId >= 0 && Targeter.CurrentTargetId == Targeter.FocusedTargetId,
                Targeter.IsCurrentBlocked,
                // The other half of the same question, and the only one the event never carried
                // (M2-12a): a focus is held, and it is not what the gun is on. Guarded against the
                // focused-and-current case above rather than duplicating it, so the two fields are
                // never both set and a view can render them as two states instead of three.
                Targeter.FocusedTargetId >= 0 && Targeter.FocusedTargetId != Targeter.CurrentTargetId
                    ? Targeter.FocusedTargetId
                    : -1));
        }

        Health.Tick(dt, now);
        TickPoison(dt, now);
        PublishShieldIfDrifted();

        UpdateBlackboard(count, snapshot.PlayerPosition, minions?.Count ?? 0, axes);
        UpdateFaceDirection(snapshot.PlayerPosition, enemies);
        Dervish?.Cast?.Tick(snapshot.TraceWaveCover);

        // Rule 4: a class that holds fire faces where it runs while the stick is pushed. The stick,
        // not the hold, so the turn back to the target starts the tick the stick is let go, while
        // the body is still sliding to a stop.
        if (stickPushed && !firesWhileMoving)
        {
            FaceDirection = null;
        }

        bool fireStormVolley = rollEnded && _stormRun?.IsActive == true && !IsDead
            && _movementSkill.Kind == MovementSkillKind.Charge && _weaponSpec.Kind == WeaponKind.Projectile;
        if (fireStormVolley)
        {
            // A new damage frame replaces stale shots. A weapon shot can share this frame.
            ClearShots();
        }

        if (IsHeld)
        {
            Volley?.ClearRequest();
        }
        // A manual Volley uses this frame's target and senses, without waiting for a basic shot.
        // Refuse a targetless/blocked request this tick rather than buffering it into a later cast.
        else if (Volley?.HasRequest == true)
        {
            if (IsTargetInWeaponRange(count))
            {
                OfferShot(snapshot.PlayerPosition, enemies, now);
            }

            Volley.ClearRequest();
        }
        else
        {
            float rateMultiplier = firesWhileMoving && (stickPushed || !_isStanding) ? MovingFireRate.Value : 1f;
            TickWeapon(dt, now, snapshot.PlayerPosition, bodyFacing, count, enemies, rateMultiplier);
        }

        if (fireStormVolley)
        {
            QueueStormVolley(snapshot.PlayerPosition, enemies, now);
        }

        QueueDueEchoes(snapshot.PlayerPosition, enemies, now);
    }

    internal void RetireTargets()
    {
        ClearPoison();
        ClearShots();
        _pendingEchoCount = 0;
        Volley?.ClearRequest();
        PendingConeRequestId = -1;
        _chargeHitWindowUntil = float.NegativeInfinity;
        _chargeHitCount = 0;
        _bondShovePending = false;
        Weapon.CancelDraw();
        LastThrowTargetId = 0;
        AxeMaster?.RetireFlights();
        Dervish?.RetireAttacks();

        bool changed = Targeter.CurrentTargetId >= 0 || Targeter.HasFocus;
        Targeter.Reset();
        FaceDirection = null;
        UpdateBlackboard(0, Blackboard.PlayerPosition, Blackboard.MinionCount, null);
        Blackboard.IncomingProjectiles = Blackboard.MarkedEnemies = Blackboard.MarkedInPounceReach = 0;
        Blackboard.Bond = default;
        if (changed)
            _events.Publish(new TargetChanged(-1, false, false, -1));
    }

    internal void ClearEchoes()
    {
        _pendingEchoCount = 0;
        _basicArrowsTowardEcho = 0;
    }

    /// <summary>
    /// Back to the start of a run: full health, no target, no focus of either kind, a weapon at
    /// rest, a dodge off cooldown, a blank blackboard and no facing.
    /// </summary>
    /// <remarks>
    /// What a respawn or a new stage gets instead of a rebuilt <see cref="PlayerCombat"/>, for the
    /// reason <c>Health.Reset</c> and <c>Targeter.Reset</c> exist: rebuilding would allocate and
    /// would leave the old <see cref="Health"/> subscribed to a <see cref="Stat"/> nobody owns.
    /// Nothing is published — a reset is not a heal and not a death, and a HUD reading a full bar
    /// after one has been told to redraw by whatever asked for the reset.
    /// </remarks>
    public void Reset()
    {
        Dervish?.Clear();
        ClearPoison();
        EndStormRun();
        SetKillshotWindUp(false);
        HitAndRun.Reset();
        SteadyAim.OnMoved();
        Health.Reset();
        Targeter.Reset();
        Weapon.Reset();

        // With the weapon: nothing is swinging, so nothing has landed. IsHoldingFire is left alone
        // on purpose — see its remarks.
        _swingLanded = false;

        // After the weapon, and it does take its modifier off where Weapon.Reset deliberately does
        // not: the tracker is the source of that modifier, so it is the one thing entitled to
        // decide it should go. A ramp left on the stat would be +30 % fire rate earned by standing
        // still once, before a stage that has not started yet.
        Focus.Reset();

        // The other ramp on a weapon stat, back to cold for the same reason and just as silently: a
        // ×1.60 carried over would be a perfect stretch paid for by a run that has not started.
        Kindling?.Reset();

        // And the volley's count, as silently: shots toward a volley belong to the run that fired them.
        Volley?.Reset();
        ClearEchoes();
        ResetDecoy();

        // The dash goes back to rest with everything else, and the three fields that track it here
        // go with it. Health.Reset above has already lowered the external flag — a dash interrupted
        // by a reset would otherwise leave the next life invulnerable with nothing holding the flag
        // to lower it — so this is the other half of that: the tracker of the edge, so the next dash
        // is what publishes the next ChargeEnded, and the window, so a report from the dash that
        // was interrupted cannot damage enemies the reset has cleared out from under it.
        Charge.Reset();
        SyncSecondWindStatus();

        _wasChargeInvulnerable = false;
        _chargeHitWindowUntil = float.NegativeInfinity;
        _chargeHitCount = 0;
        _bondBarrierUntil = float.NegativeInfinity;
        _bondShovePending = false;

        Blackboard.Reset();

        // With Health.Reset above, which is what makes this a *life* rather than a run: the player
        // is back at full, so the next death is a new one and is owed its own PlayerDied (M6-04
        // rule 8). Cleared here and nowhere else.
        _deathAnnounced = false;

        FaceDirection = null;
        DpsOneSecond = 0f;
        _lastReportedShieldFraction = Health.ShieldFraction;

        // The counter goes back to zero with everything else, so request ids stay monotonic within
        // the stretch of run they have to be matched across. Nothing can be in flight: a reset
        // happens between stages, and a report that arrives after one belongs to a swing whose
        // enemies have been cleared out from under it.
        PendingConeRequestId = -1;
        _lastConeRequestId = 0;

        // And the other kind of damage frame's leftover, for the same reason as the line above: a
        // shot offered on the last tick of a stage and never taken would be fired into the next one,
        // aimed at a point in an arena that no longer exists.
        ClearShots();
    }

    /// <summary>
    /// Rules 1–3 of M1-15: advance the dodge, and act on the two edges it has — the tick it starts
    /// on, and the tick its protection runs out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Two edges, not one, because CC §5 protects a dash for longer than it lasts.</b> The
    /// movement ends at <c>Duration</c>; the i-frames end 0.05 s later, and this method is written
    /// around the second of those — that is where the external flag comes down and where
    /// <see cref="ChargeEnded"/> goes out. The first edge is nobody's business here: the motor is
    /// <c>RunSession</c>'s, and it reads <see cref="ChargeSkill.IsActive"/> for itself.
    /// </para>
    /// <para>
    /// <b>The start branch and the end branch are exclusive.</b> A dash starting on the very tick
    /// another's protection lapses would otherwise lower the flag it had just raised. It cannot
    /// happen while the cooldown is twenty times the i-frame window, but the shape costs nothing and
    /// means a shorter cooldown from M3-12 can never open the hole: while a dash is starting, the
    /// only edge that exists is the start.
    /// </para>
    /// <para>
    /// <b>Invulnerability is set here and read from <see cref="Health"/>.</b> The dash does not check
    /// itself when damage arrives — <c>Health.IsInvulnerable</c> is the one answer to "can the player
    /// be hurt", and this is a caller raising a flag it is also responsible for lowering, exactly as
    /// <c>Health.SetExternalInvulnerable</c> asks.
    /// </para>
    /// <para>
    /// <b>And as of M5-03 the start edge has a payload, which is the only thing a second
    /// <see cref="MovementSkillKind"/> changed anywhere</b> (rule 1). A Shroudstep is a
    /// <see cref="ChargeSkill"/> with a corpse behind it: the cooldown, the buffer, the i-frames
    /// and the <see cref="ChargeIntent"/> are the Charge's, unmodified, and the one branch below is
    /// the difference. M6-07b's Blink is a second branch beside it on the same edge — a fire pool
    /// rather than a corpse. No <c>IMovementSkill</c> and no second skill class — that would be an
    /// abstraction with one implementation and a second payload, which is the trade
    /// <see cref="Charge"/>'s own remarks refuse.
    /// </para>
    /// </remarks>
    private bool TickCharge(
        float dt,
        float now,
        Vector2 stickXZ,
        Vector3 bodyFacing,
        Vector3 playerPosition,
        LureSystem lures,
        ZoneSystem zones,
        PetSystem pets)
    {
        // The stick aims it, the body's facing is the fallback when the stick is centred — CC §5,
        // and ChargeSkill's rule rather than this method's. The facing is the one from last tick's
        // turn, for the reason TickWeapon's is: combat runs before the motor.
        bool wasActive = Charge.IsActive;
        bool wasGuarding = Charge.IsGuarding;
        bool swap = _movementSkill.Kind == MovementSkillKind.Swap;
        ChargeAim aim = default;
        if (swap && pets is not null && !pets.Pets.IsEmpty)
        {
            Vector3 offset = pets.Pets[0].Position - playerPosition;
            var direction = new Vector2(offset.X, offset.Z);
            aim = new ChargeAim(direction, direction.Length());
        }

        bool canStart = !IsHeld && pets?.Ride?.Mounted != true && pets?.EnteringApex != true;
        bool started = Charge.Tick(dt, now, stickXZ, new Vector2(bodyFacing.X, bodyFacing.Z), canStart, aim);
        if (Charge.IsWindGlide)
        {
            bool protectedNow = Charge.IsInvulnerable;
            Health.SetExternalInvulnerable(IsHeld || protectedNow);
            if (started)
            {
                _events.Publish(new WindGlideStarted(Charge.Direction));
            }

            if ((started || _wasChargeInvulnerable) && !protectedNow)
            {
                _events.Publish(new WindGlideProtectionEnded());
            }

            _wasChargeInvulnerable = protectedNow;
            return false;
        }

        if (wasGuarding != Charge.IsGuarding)
        {
            SyncSecondWindStatus();
        }

        bool invulnerable = Charge.IsInvulnerable;

        if (started)
        {
            ClearPoison();
            SteadyAim.OnMoved();
            Health.SetExternalInvulnerable(true);

            // Both cleared on the start rather than on the end of the previous dash, so a report
            // that arrives late is refused by a window that has already closed rather than by state
            // some earlier tick had to remember to tidy.
            _chargeHitWindowUntil = now + _movementSkill.Duration + ChargeReportGrace;
            _chargeHitCount = 0;

            // The instruction and the announcement, in that order and by different doors: the body
            // is told where to go, everyone else is told that a dodge happened. ADR-0003's split,
            // the same one a swing makes.
            _intents.Charge(new ChargeIntent(
                Charge.Direction,
                Charge.Distance,
                _movementSkill.Duration,
                passesCover: swap));

            _events.Publish(new ChargeStarted(Charge.Direction));

            if (swap)
            {
                pets.SwapTo(playerPosition, now, _movementSkill.Duration);
                GrantBondBarrier(now);
            }

            if (_movementSkill.Kind == MovementSkillKind.Charge && _weaponSpec.Kind == WeaponKind.Projectile)
            {
                DropDecoy(playerPosition, now);
            }

            // **And the corpse, where the blink *left*** (rule 6). CH §3.2 says the Shroudstep
            // "leaves a corpse-decoy" — a thing left behind — so it is dropped from the player's
            // position as of this tick rather than from the destination. Dropped at the
            // destination it would stand on top of the player and taunt the whole arena straight
            // at them, which inverts the mechanic.
            //
            // Below the ChargeStarted rather than above it, so a listener handling the dodge has
            // not yet been told about a decoy the dodge is what produced.
            //
            // Guarded on the kind and not on the duration: the spec has already refused a
            // Shroudstep with no decoy and a Charge with one (MovementSkillSpec, rule 5), so this
            // is the one branch and there is no second opinion about what the number means. A null
            // lure system is a run with nowhere to put one and the blink still happens, exactly as
            // a refused drop does.
            if (_movementSkill.Kind == MovementSkillKind.Shroudstep && lures is not null)
            {
                // The return value is deliberately not read. Drop answers NoLure at capacity and
                // the player believes they blinked, which is ProjectileSystem.Fire's reading
                // applied to the one dropper that would otherwise need to know the lure system's
                // capacity (rule 4).
                lures.Drop(playerPosition, now, _movementSkill.DecoyDuration);
            }

            // **And the fire, where the blink *left*** (M6-07b rule 3) — the corpse's argument word
            // for word: CH §3.3's teleport "leaves a fire pool", and dropped at the destination it
            // would burn nothing the player blinked away from. The position is the one this method
            // was handed, and deliberately not the blackboard's: UpdateBlackboard runs near the
            // bottom of Tick and this runs near the top, so the blackboard here is last frame's.
            if (_movementSkill.Kind == MovementSkillKind.Blink && zones is not null)
            {
                DropPool(zones, playerPosition, now);
            }
        }
        else if (_wasChargeInvulnerable && !invulnerable)
        {
            Health.SetExternalInvulnerable(IsHeld);

            _events.Publish(new ChargeEnded());
        }

        _wasChargeInvulnerable = invulnerable;

        // A buffered roll can start on the same tick the previous roll ends.
        return wasActive && (started || !Charge.IsActive);
    }

    /// <summary>
    /// BT-08 rules 1, 2 and 5: a swap that starts grants <c>Barrier × MaxHp</c> through the granted
    /// pool, replacing whatever the last one left, held until landing plus
    /// <see cref="MovementSkillSpec.BarrierSeconds"/>.
    /// </summary>
    private void GrantBondBarrier(float now)
    {
        float fraction = Charge.Barrier.Value;
        if (!(fraction > 0f))
        {
            return;
        }

        float amount = MathF.Min(1f, fraction) * MathF.Max(0f, Health.MaxHp.Value);
        if (!(amount > 0f) || float.IsInfinity(amount))
        {
            return;
        }

        float seconds = _movementSkill.Duration + _movementSkill.BarrierSeconds;
        Health.GrantShield(amount, _bondBarrier);
        _bondBarrierUntil = now + seconds;
        _events.Publish(new ShieldGranted(amount, Health.GrantedShield, seconds, bondBarrier: true));
    }

    /// <summary>BT-08 rule 4: the deadline takes what is left off, and an expiry is not a break.</summary>
    private void ExpireBondBarrier(float now)
    {
        if (now < _bondBarrierUntil)
        {
            return;
        }

        _bondBarrierUntil = float.NegativeInfinity;
        float before = Health.GrantedShield;
        if (Health.RemoveGrantedShield(_bondBarrier))
        {
            float total = Health.GrantedShield;
            _events.Publish(new ShieldGrantExpired(before - total, total, bondBarrier: true));
        }
    }

    /// <summary>
    /// BT-08 rule 4: a hit that spent the barrier to zero breaks it — the event, the empty grant
    /// taken off, and a shove booked for the next tick while <see cref="ChargeSkill.BarrierShove"/>
    /// is above zero.
    /// </summary>
    private void BreakBondBarrier()
    {
        Vector3 position = Blackboard.PlayerPosition;
        _bondBarrierUntil = float.NegativeInfinity;
        Health.RemoveGrantedShield(_bondBarrier);

        float shove = Charge.BarrierShove.Value;
        if (shove > 0f && !float.IsInfinity(shove))
        {
            _bondShovePending = true;
            _bondShoveFrom = position;
            _bondShoveDistance = shove;
        }

        _events.Publish(new BondBarrierBroke(position));
        _events.Publish(new ShieldGrantExpired(0f, Health.GrantedShield, bondBarrier: true));
    }

    /// <summary>Every living non-boss within <see cref="BondBarrierShoveRadius"/> is pushed away.</summary>
    private void ResolveBondShove(ReadOnlySpan<EnemyAgent> enemies)
    {
        if (!_bondShovePending)
        {
            return;
        }

        _bondShovePending = false;
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAgent agent = enemies[i];
            if (!agent.IsAlive || agent.Behaviour is BossBehaviour)
            {
                continue;
            }

            var offset = new Vector2(agent.Position.X - _bondShoveFrom.X, agent.Position.Z - _bondShoveFrom.Z);
            float distanceSquared = offset.LengthSquared();
            if (distanceSquared > BondBarrierShoveRadius * BondBarrierShoveRadius)
            {
                continue;
            }

            Vector2 away = distanceSquared > MinDirectionDistanceSquared
                ? offset / MathF.Sqrt(distanceSquared)
                : Vector2.UnitY;
            _intents.EnemyKnockback(new EnemyKnockbackIntent(agent.Id, away, _bondShoveDistance));
        }
    }

    private void DropDecoy(Vector3 position, float now)
    {
        float seconds = DecoySeconds.Value;
        if (_shades is null || IsDead || !(now >= _nextDecoyAt) || !(seconds > 0f)
            || !float.IsFinite(now + seconds))
        {
            return;
        }

        _nextDecoyAt = now + DecoyInterval.Value;
        _shades.Spawn(ShadeKind.Decoy, position, now, seconds, 0f);
    }

    internal void ClearDervish()
    {
        Dervish?.Clear();
        CancelGlide();
    }

    internal void CancelGlide()
    {
        if (Charge.IsWindGlide)
        {
            Charge.CancelTravel();
            _wasChargeInvulnerable = false;
            Health.SetExternalInvulnerable(IsHeld);
        }
    }

    internal void ResetSecondWind()
    {
        Charge.ResetSecondWind();
        SyncSecondWindStatus();
    }

    private void SyncSecondWindStatus()
    {
        if (_status is null)
        {
            return;
        }

        bool guarding = Charge.IsGuarding;
        _status.RejectDebuffs = IsHeld || guarding;
        if (guarding)
        {
            _status.Post(_secondWindStatus, isBuff: true, Charge.GuardRemaining, stacks: 1);
        }
        else
        {
            _status.Clear(_secondWindStatus);
        }
    }

    /// <summary>
    /// A Blink's fire pool, read off <see cref="Charge"/>'s three live stats at this moment — M6-07b
    /// rules 3 and 11.
    /// </summary>
    /// <remarks>
    /// <b>Read at the drop rather than cached</b>, so a modifier that lands between two blinks shapes
    /// the second pool and leaves the first alone. <b>Floored here</b>, because a <see cref="Stat"/>
    /// clamps nothing: a radius, a duration or a damage a node drove to zero or below — or past
    /// finite — means no pool, never a <see cref="ZoneSystem.Spawn"/> that throws out of a dash.
    /// A full table, or a duration so long it would schedule more than
    /// <see cref="ZoneSystem.MaxPulses"/>, is the same: the blink happens and leaves nothing, which
    /// is <see cref="LureSystem.Drop"/>'s answer at capacity. The dash is the thing the player
    /// pressed; the pool is what it leaves if it can.
    /// </remarks>
    private void DropPool(ZoneSystem zones, Vector3 at, float now)
    {
        float radius = Charge.PoolRadius.Value;
        float duration = Charge.PoolDuration.Value;
        float damage = Charge.PoolDamagePerPulse.Value;

        if (!IsPoolNumber(radius) || !IsPoolNumber(duration) || !IsPoolNumber(damage))
        {
            return;
        }

        if (zones.Count == ZoneSystem.Capacity
            || duration / MovementSkillSpec.PoolPulseInterval > ZoneSystem.MaxPulses)
        {
            return;
        }

        // The spec is the source: nothing takes a pool back (a zone owns its own life), and what
        // placed it is the class's authored movement skill.
        zones.Spawn(
            radius,
            duration,
            damage,
            MovementSkillSpec.PoolPulseInterval,
            now,
            _movementSkill,
            ZoneSide.BurnsEnemies,
            at);
    }

    /// <summary>Finite and greater than zero — the one shape a pool number may take at the drop.</summary>
    private static bool IsPoolNumber(float value) => value > 0f && !float.IsInfinity(value);

    /// <summary>Rules 1–7 of M1-10: swing, announce, and ask the body what the swing touched.</summary>
    /// <remarks>
    /// <para>
    /// Last in the tick, because everything it needs was decided earlier in the same tick: the
    /// target comes from the targeting pass, and the distance from the candidate buffer that pass
    /// read. The weapon itself knows none of that — it is handed one <see cref="bool"/> and
    /// answers with timing.
    /// </para>
    /// <para>
    /// The two moments leave by different doors on purpose. A swing start is news, so it is
    /// published; a damage frame is a question only the body can answer, so it is an intent. That
    /// is ADR-0003's split, and it is why the view can play a windup on a swing that ends up
    /// hitting nothing.
    /// </para>
    /// <para>
    /// <b>And as of M5-01 the damage frame has two shapes, which is the only thing a second
    /// <see cref="WeaponKind"/> changed anywhere.</b> A cone asks the body a question it alone can
    /// answer; a bolt asks nothing, because an arrival is a point and a moment core computes itself
    /// (<see cref="ProjectileSystem"/>). The timing above is shared exactly — see
    /// <see cref="Weapon"/>, which is untouched and knows neither kind exists.
    /// </para>
    /// </remarks>
    private void TickWeapon(
        float dt,
        float now,
        Vector3 playerPosition,
        Vector3 bodyFacing,
        int count,
        ReadOnlySpan<EnemyAgent> enemies,
        float rateMultiplier)
    {
        if (Dervish != null)
        {
            if (IsDead || Dervish.InPassage || Dervish.Cast?.IsCasting == true)
            {
                return;
            }
            bool ready = !IsHoldingFire && IsTargetInWeaponRange(count);
            WeaponTick stroke = Weapon.Tick(dt, now, ready, rateMultiplier);
            EnemyAgent target = null;
            if (stroke.DamageFrame && ready)
            {
                foreach (EnemyAgent enemy in enemies)
                {
                    if (enemy.Id == Targeter.CurrentTargetId && enemy.IsAlive && enemy.IsVulnerable
                        && AxeTargeting.IsVisible(enemy))
                    {
                        target = enemy;
                        break;
                    }
                }
            }
            Dervish.TickWeapon(stroke, playerPosition, FaceDirection ?? bodyFacing, target);
            return;
        }

        if (_pets?.Ride?.Mounted == true || Axes?.IsWhirling == true || AxeMaster?.InPassage == true)
        {
            CancelAxeDraw();
            return;
        }

        // RS-03a rule 3: a draw the player moved out of is dropped before it can loose anything.
        // Only a draw — see _swingLanded for why a swing whose shot has left keeps its cadence.
        if (IsHoldingFire && Weapon.IsSwinging && !_swingLanded)
        {
            Weapon.Reset();
            ClearShots();
        }

        // And no new swing starts while holding.
        // BT-01 rule 3: the axes leave as a pair, so a swing starts only with every carried axe
        // in hand — and never while a draw is still owed its throw, which a late frame that ends
        // one swing and starts the next would otherwise empty the hand for.
        bool hasAmmo = _weaponSpec.Kind != WeaponKind.ReturningAxe
            || (Axes is not null && Axes.InFlight.Length == 0 && Axes.InHand > 0
                && !(Weapon.IsSwinging && !_swingLanded));
        WeaponTick tick = Weapon.Tick(dt, now, hasAmmo && !IsHoldingFire && IsTargetInWeaponRange(count), rateMultiplier);

        // The damage frame belongs to the swing that was running, and a start on the same tick is
        // the next swing — Weapon.Tick's own order, so the two lines go in that order too.
        if (tick.DamageFrame)
        {
            _swingLanded = true;
        }

        if (tick.SwingStarted)
        {
            _swingLanded = false;
        }

        // Read once and shared by both, so the arc a view draws and the wedge the body sweeps
        // cannot describe two different swings.
        var facingXZ = new Vector2(bodyFacing.X, bodyFacing.Z);

        if (tick.SwingStarted)
        {
            _events.Publish(new PlayerAttacked(facingXZ, _weaponSpec.Kind, Weapon.DrawSeconds));
        }

        if (!tick.DamageFrame)
        {
            return;
        }

        switch (_weaponSpec.Kind)
        {
            case WeaponKind.Cone:
                ThrowCone(playerPosition, facingXZ);
                return;

            case WeaponKind.Projectile:
                OfferShot(playerPosition, enemies, now);
                return;

            case WeaponKind.ReturningAxe:
                ThrowAxes(playerPosition, enemies, now);
                return;

            default:
                // Unreachable: WeaponSpec refuses an undefined kind at the door, which is what makes
                // this line a statement about that guard rather than a branch anybody can take. Loud
                // rather than silent, because the silent version is a class whose basic attack does
                // nothing at all and never says so.
                throw new InvalidOperationException(
                    $"The weapon's kind is {_weaponSpec.Kind}, which PlayerCombat cannot throw. "
                        + "WeaponSpec is meant to have refused it.");
        }
    }

    internal void ClearAxes()
    {
        // Enemy ids are reused in the next arena. The Hound must not inherit a throw target.
        LastThrowTargetId = 0;
        CancelAxeDraw();
        Axes.Clear();
    }

    // Abandon an unreleased draw. An already launched pair keeps its original next-swing deadline.
    private void CancelAxeDraw()
    {
        if (Weapon.IsSwinging && !_swingLanded)
        {
            Weapon.Reset();
        }
    }

    private void ThrowAxes(Vector3 playerPosition, ReadOnlySpan<EnemyAgent> enemies, float now)
    {
        int id = Targeter.CurrentTargetId;
        if (id < 0 || Targeter.IsCurrentBlocked || Axes is null || Axes.InFlight.Length != 0)
        {
            return;
        }

        // A draw can outlive its target or a range modifier. Recheck at release and give
        // PairHalfAngle the actual separation, which the unit facing vector has lost.
        var live = new AxeTargeting(Weapon.Range.Value);
        foreach (EnemyAgent enemy in enemies)
        {
            if (enemy.Id != id)
            {
                continue;
            }

            if (live.CanLaunchAt(playerPosition, enemy)
                && Axes.TryThrowPair(playerPosition, enemy.Position, ShotDamage(Weapon.Damage.Value), now) > 0)
            {
                LastThrowTargetId = id;
            }

            return;
        }
    }

    /// <summary>
    /// A <see cref="WeaponKind.Cone"/> damage frame: the wedge leaves as a question and core
    /// remembers what it asked.
    /// </summary>
    private void ThrowCone(Vector3 playerPosition, Vector2 facingXZ)
    {
        _lastConeRequestId++;
        PendingConeRequestId = _lastConeRequestId;

        // The swing's geometry is remembered with its request id, because the shove
        // ResolveConeHits owes is measured in the direction the swing was thrown rather than in
        // whatever direction the player has turned by the time the body answers (rule 7).
        _pendingConeFacingXZ = facingXZ;

        // Sampled here, at the moment the swing is thrown, and never cached (M3-12a rules 2 and 6):
        // a node taken mid-stage widens the very next swing rather than the one after it, which is
        // the whole of what makes a pick feel like it did something.
        _intents.ConeHit(new ConeHitIntent(
            _lastConeRequestId,
            playerPosition,
            facingXZ,
            ConeRange(Weapon.Range.Value),
            ConeAngle(Weapon.ConeAngleDeg.Value)));
    }

    /// <summary>
    /// A <see cref="WeaponKind.Projectile"/> damage frame: a shot aimed at where the target will be,
    /// left on <see cref="PendingShot"/> for the run to put in the air (M5-01 rules 6 and 8) — or,
    /// when the <see cref="Volley"/> is ready, one for every eligible enemy (RS-08b).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>No target, no shot — and a target that died between the swing start and this moment is no
    /// target.</b> <c>Weapon.Tick</c> already refuses to <em>start</em> a swing without something in
    /// range, so the lead is never solved against an enemy that does not exist; what this method adds
    /// is the other end of CC §4.2's "not a commitment". A cone resolves against whoever is standing
    /// in the wedge, so a swing thrown at a Husk that died mid-windup still kills the two beside it —
    /// but a bolt is aimed at a point, and one aimed at where a corpse used to be would land on nobody
    /// and look like a miss the player did not make. It is no shot instead.
    /// </para>
    /// <para>
    /// <b>The velocity is the agent's live one, not a heading.</b> <c>EnemyAgent.Velocity</c> is what
    /// the body reported the enemy actually doing this frame (M1-06), which is the number CC §3.7's
    /// solve is written against: an intended direction would lead a Husk that is standing against a
    /// wall as though it were still walking.
    /// </para>
    /// <para>
    /// <b>The damage is the live stat and is sampled here</b>, at the moment the shot is decided, for
    /// the reason the cone's is (M3-12a rules 2 and 6): a node taken mid-stage is in the very next
    /// bolt. The speed and the radius come off the authored spec, which is where they stay until
    /// something asks to move them — see <see cref="WeaponSpec.ShotSpeed"/>.
    /// </para>
    /// <para>
    /// <b><c>SourceId</c> is 0, which means "nobody", and that is the honest answer.</b> That field is
    /// an <em>enemy</em> id — a record of which agent fired, never resolved against the registry — and
    /// the player is not in the registry. A view wanting where the player's bolt came from wants
    /// <c>Projectile.Origin</c>, which is exactly what it is handed.
    /// </para>
    /// <para>
    /// A linear scan for the target agent, for the reason <see cref="UpdateFaceDirection"/> gives: the
    /// span is at most the enemy cap and a dictionary would allocate on a per-frame path. The
    /// candidate buffer cannot answer it — <see cref="TargetCandidate"/> deliberately carries neither
    /// a position nor a velocity.
    /// </para>
    /// </remarks>
    private void OfferShot(Vector3 playerPosition, ReadOnlySpan<EnemyAgent> enemies, float now)
    {
        int id = Targeter.CurrentTargetId;

        if (id < 0)
        {
            return;
        }

        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAgent agent = enemies[i];

            if (agent.Id != id)
            {
                continue;
            }

            // Registered is not breathing. The span carries corpses on purpose (see
            // BuildCandidates), and the one that the targeter has not moved off yet is precisely the
            // case this method is here to refuse.
            if (!agent.IsAlive)
            {
                return;
            }

            // The newest damage frame replaces anything not taken — see PendingShot.
            ClearShots();

            float momentum = HitAndRun.DamageMultiplier(now);

            // RS-03b: asked here, where a shot is known to leave, so a dropped draw and a dead target
            // count nothing (rule 3). The answer decides whether this frame is one shot or a volley.
            if (Volley is null || !Volley.Loose())
            {
                Vector3 aim = ProjectileLead.Solve(
                    playerPosition, agent.Position, agent.Velocity, _weaponSpec.ShotSpeed);
                float basicDamage = QueueShot(playerPosition, aim, agent.Position,
                    Weapon.Damage.Value * momentum, isVolley: false);

                // Make room for the new echo if an older one is due on this frame.
                QueueDueEchoes(playerPosition, enemies, now);
                ScheduleEcho(agent.Id, basicDamage, now);

                return;
            }

            // One damage frame, one tell. Every live, vulnerable enemy within the weapon's XZ
            // range gets its own lead-solved arrow; the registry span bounds the preallocated queue.
            float damage = ShotDamage(Weapon.Damage.Value * Volley.DamageMultiplier * momentum);
            float range = ConeRange(Weapon.Range.Value);
            float rangeSquared = range * range;

            for (int enemy = 0; enemy < enemies.Length; enemy++)
            {
                EnemyAgent candidate = enemies[enemy];
                if (!candidate.IsAlive || !candidate.IsVulnerable || candidate.IsHidden)
                {
                    continue;
                }

                float dx = candidate.Position.X - playerPosition.X;
                float dz = candidate.Position.Z - playerPosition.Z;
                if ((dx * dx) + (dz * dz) > rangeSquared)
                {
                    continue;
                }

                Vector3 lead = ProjectileLead.Solve(
                    playerPosition, candidate.Position, candidate.Velocity, _weaponSpec.ShotSpeed);
                QueueShot(playerPosition, lead, candidate.Position, damage, isVolley: true);
            }

            return;
        }

        // Unreachable while the targeter is fed from this same span, and cheap to be right about: a
        // target with no agent behind it is nothing to shoot at.
    }

    private void QueueStormVolley(Vector3 origin, ReadOnlySpan<EnemyAgent> enemies, float now)
    {
        float range = ConeRange(Weapon.Range.Value);
        if (!(range > 0f))
        {
            return;
        }

        Span<(int Index, float DistanceSquared)> nearest = stackalloc (int, float)[StormRun.MaxArrows];
        int count = 0;
        float rangeSquared = range * range;
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAgent candidate = enemies[i];
            if (!candidate.IsAlive || !candidate.IsVulnerable || candidate.IsHidden || candidate.Blackboard.IsBehindCover)
            {
                continue;
            }

            float dx = candidate.Position.X - origin.X;
            float dz = candidate.Position.Z - origin.Z;
            float distanceSquared = (dx * dx) + (dz * dz);
            if (!(distanceSquared <= rangeSquared))
            {
                continue;
            }

            // Keep only the closest eight, with the usual lowest-id tie break.
            int slot = count;
            while (slot > 0)
            {
                var previous = nearest[slot - 1];
                if (previous.DistanceSquared < distanceSquared
                    || (previous.DistanceSquared == distanceSquared && enemies[previous.Index].Id < candidate.Id))
                {
                    break;
                }

                if (slot < nearest.Length)
                {
                    nearest[slot] = previous;
                }

                slot--;
            }

            if (slot < nearest.Length)
            {
                nearest[slot] = (i, distanceSquared);
                count = Math.Min(count + 1, nearest.Length);
            }
        }

        float damage = Weapon.Damage.Value * _stormRun.DamageMultiplier * HitAndRun.DamageMultiplier(now);
        for (int i = 0; i < count; i++)
        {
            EnemyAgent candidate = enemies[nearest[i].Index];
            Vector3 lead = ProjectileLead.Solve(origin, candidate.Position, candidate.Velocity, _weaponSpec.ShotSpeed);
            QueueShot(origin, lead, candidate.Position, damage, isVolley: true);
        }
    }

    /// <summary>One of this class's shots, onto the end of the queue.</summary>
    /// <remarks>
    /// The weapon writes at most one arrow per registry entry. Storm Run and echoes have reserved slots.
    /// <paramref name="isVolley"/> marks a volley's arrow for the view (RS-07b) and changes nothing here.
    /// </remarks>
    private float QueueShot(Vector3 origin, Vector3 target, Vector3 targetPosition, float damage, bool isVolley)
    {
        float standing = ArrowAimMultiplier(out bool isCrit);
        float dx = targetPosition.X - origin.X;
        float dz = targetPosition.Z - origin.Z;
        damage = ShotDamage(damage * standing * EagleEye.MultiplierAt(MathF.Sqrt((dx * dx) + (dz * dz))));

        _shots[_shotCount] = new Projectile(
            _characterId,
            sourceId: 0,
            origin,
            target,
            _weaponSpec.ShotSpeed,
            _weaponSpec.ShotRadius,
            damage,
            ShotSide.AtEnemies,
            isVolley,
            isCrit);

        _shotCount++;
        return damage;
    }

    private void OnEchoEveryChanged(Stat every)
    {
        if (!(every.Value >= 1f))
        {
            _basicArrowsTowardEcho = 0;
        }
    }

    private void ScheduleEcho(int targetId, float damage, float now)
    {
        float every = EchoEvery.Value;
        if (IsDead || !(every >= 1f))
        {
            return;
        }

        int threshold = every >= int.MaxValue ? int.MaxValue : (int)MathF.Round(every);
        if (++_basicArrowsTowardEcho < threshold)
        {
            return;
        }

        _basicArrowsTowardEcho = 0;
        if (_pendingEchoCount < MaxPendingEchoes)
        {
            _pendingEchoes[_pendingEchoCount++] = (targetId, damage, now + EchoDelay);
        }
    }

    private void QueueDueEchoes(Vector3 origin, ReadOnlySpan<EnemyAgent> enemies, float now)
    {
        int remaining = 0;
        for (int i = 0; i < _pendingEchoCount; i++)
        {
            var echo = _pendingEchoes[i];
            if (now < echo.DueAt)
            {
                _pendingEchoes[remaining++] = echo;
                continue;
            }

            foreach (EnemyAgent agent in enemies)
            {
                if (agent.Id == echo.TargetId && agent.IsAlive)
                {
                    Vector3 lead = ProjectileLead.Solve(origin, agent.Position, agent.Velocity, _weaponSpec.ShotSpeed);
                    _shots[_shotCount++] = new Projectile(_characterId, sourceId: 0, origin, lead,
                        _weaponSpec.ShotSpeed, _weaponSpec.ShotRadius, ShotDamage(echo.Damage * EchoDamage.Value),
                        ShotSide.AtEnemies, shotOrigin: ShotOrigin.Echo);
                    break;
                }
            }
        }

        _pendingEchoCount = remaining;
    }

    internal float ArrowAimMultiplier(out bool isCrit)
    {
        isCrit = false;
        return _isStanding ? SteadyAim.OnLoose(out isCrit) : 1f;
    }

    /// <summary>Empties the shot queue, leaving nothing for <see cref="TryTakeShot"/>.</summary>
    private void ClearShots()
    {
        _shotHead = 0;
        _shotCount = 0;
    }

    /// <summary>
    /// A live <see cref="Weapon.Damage"/> as a number a shot can actually carry: not negative, with
    /// an unreadable value answered by zero.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="ConeAngle"/> and <see cref="ConeRange"/>'s job for the one number a bolt has that a
    /// cone does not have to clamp, and it is here because <see cref="Projectile"/>'s door
    /// <em>throws</em> where a <c>ConeHitIntent</c>'s does not. <see cref="Stat"/> clamps nothing
    /// (ADR-0008), so a stack driving weapon damage negative or non-finite is reachable — a −200 %
    /// Pact, an overflow inside the stack — and reaching that door with one would end the run from
    /// inside a damage frame, on a phone, mid-stage. Zero says "this shot deals nothing" and says it
    /// reversibly: take the modifier off and the next bolt is ordinary, which is the same bargain
    /// <c>Weapon.TryGetInterval</c> strikes with a silenced fire rate.
    /// </para>
    /// <para>
    /// The shot still flies and still publishes its impact, which is the difference between this and
    /// refusing to fire: a bolt that does nothing is visible and diagnosable, where a weapon that
    /// silently stopped shooting looks like a bug in the targeting.
    /// </para>
    /// <para>
    /// The other three numbers the shot carries need no equivalent. The speed and the radius are
    /// authored and <see cref="WeaponSpec"/> has already refused a non-finite one; the origin is the
    /// position the snapshot brought in and the aim point is <see cref="ProjectileLead.Solve"/>'s,
    /// which is documented never to manufacture a NaN from finite inputs.
    /// </para>
    /// </remarks>
    internal static float ShotDamage(float damage)
    {
        // The negated comparison, so NaN lands on zero rather than falling through — the spelling
        // ConeAngle uses, for its reason.
        return damage > 0f && !float.IsInfinity(damage) ? damage : 0f;
    }

    /// <summary>
    /// A live <see cref="Weapon.ConeAngleDeg"/> as an angle a wedge can actually be built from:
    /// clamped into <c>[0, 360]</c>, with a negative or unreadable value answered by zero.
    /// </summary>
    /// <remarks>
    /// <para>
    /// M3-12a rule 7, and the layer <see cref="Stat"/> leaves this to (ADR-0008): <c>WeaponSpec</c>
    /// refuses an *authored* angle outside <c>(0, 360]</c>, but a modifier stack can put the live
    /// value anywhere, and the swing is where that finally has to mean something.
    /// </para>
    /// <para>
    /// <b>NaN is refused rather than widened, which is the opposite of what it may look like.</b>
    /// It is *less* meaningful than a negative number, not more — answering it with 360 would draw
    /// the widest wedge in the game for a value nobody can read, quietly turning the Censer
    /// omnidirectional. Zero says "this swing connects with nothing" and says it reversibly: take
    /// the modifier off and the next swing is ordinary, which is exactly the bargain
    /// <c>Weapon.TryGetInterval</c> strikes with a silenced fire rate. It falls out of the negated
    /// positive below rather than needing a test of its own.
    /// </para>
    /// <para>
    /// <b>Positive infinity is the one non-finite value that is not refused</b>, and the asymmetry
    /// with <see cref="ConeRange"/> is deliberate: an infinite angle has a meaning — "as wide as
    /// there is" — and there is a widest wedge to clamp it to, where an infinite *reach* has no
    /// maximum to land on and is refused instead. Both are reachable only by arithmetic overflow
    /// inside the stack, since <c>Modifier</c> and <c>Stat.Base</c> both refuse a non-finite input
    /// at the door.
    /// </para>
    /// <para>
    /// The refusal is a zero-angle intent rather than no intent at all, matching
    /// <see cref="ConeRange"/>. The swing has already started and been announced by the time this
    /// runs; suppressing the intent would leave <see cref="PendingConeRequestId"/> waiting on a
    /// report that can never arrive, where a wedge that hits nothing comes back empty and clears
    /// it on the ordinary path.
    /// </para>
    /// </remarks>
    private static float ConeAngle(float degrees)
    {
        // The negated positive, so NaN lands on zero rather than falling through to the clamp.
        if (!(degrees > 0f))
        {
            return 0f;
        }

        return degrees < MaxConeAngleDeg ? degrees : MaxConeAngleDeg;
    }

    /// <summary>
    /// A live <see cref="Weapon.Range"/> as a reach a wedge can be built from: non-negative, with
    /// an unreadable value answered by zero.
    /// </summary>
    /// <remarks>
    /// M3-12a rule 7, and <see cref="ConeAngle"/>'s reasoning for its spelling and its answer. A
    /// negative reach is a wedge with no depth, which hits nothing — the honest reading of a stack
    /// that drove a weapon's reach below zero, and reversible in one frame. Unlike an angle there
    /// is no maximum reach to clamp an infinite one to, so it is refused with the rest; see
    /// <see cref="ConeAngle"/> on why the two differ.
    /// </remarks>
    private static float ConeRange(float metres)
    {
        return metres > 0f && !float.IsInfinity(metres) ? metres : 0f;
    }

    /// <summary>
    /// Rule 5: is there something worth swinging at — a live, unblocked target inside the weapon's
    /// reach?
    /// </summary>
    /// <remarks>
    /// <para>
    /// The distance comes from the candidate buffer rather than from a fresh subtraction, because
    /// the buffer's is the number targeting just decided on. Deriving it again from the agents
    /// would be a second answer to the same question, and the two would differ on exactly the tick
    /// an enemy crossed the boundary.
    /// </para>
    /// <para>
    /// Blocked targets are excluded, which is CC §3.6 arriving where it matters: the character
    /// keeps facing the Warden it cannot hurt — see <see cref="FaceDirection"/> — and stops
    /// swinging at it, so the game says "go around" without the weapon pretending to connect. The
    /// blocked enemy is not swung *through* either; a cone that fired anyway would kill whatever
    /// stood behind it and make the block look like a lie.
    /// </para>
    /// </remarks>
    private bool IsTargetInWeaponRange(int count)
    {
        int id = Targeter.CurrentTargetId;

        if (id < 0 || Targeter.IsCurrentBlocked)
        {
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            ref readonly TargetCandidate candidate = ref _candidates[i];

            if (candidate.Id == id)
            {
                // The same clamped reach the intent is built from, so "worth swinging at" and
                // "inside the wedge" can never disagree — a range driven negative stops the swing
                // rather than throwing one that reaches nothing. Sampled here rather than cached,
                // which is what makes a longer weapon acquire sooner on the very next tick
                // (M3-12a rules 2 and 6).
                return candidate.Distance <= ConeRange(Dervish?.Reach ?? Weapon.Range.Value);
            }
        }

        // Unreachable while the targeter is fed from this same buffer, and cheap to be right about:
        // a target with no candidate behind it is nothing to swing at.
        return false;
    }

    /// <summary>
    /// Fills the candidate buffer from the live agents and returns how many entries are valid.
    /// </summary>
    /// <remarks>
    /// CC §3.1's steps 1 and 2, and the one place an <c>EnemyAgent</c> becomes plain numbers. The
    /// dead are included rather than filtered, carrying <c>Hp</c> 0 and <c>IsVulnerable</c> false:
    /// a corpse sits in the registry until M1-11 despawns it, and the targeter reads exactly those
    /// two facts to drop a focus and to force an immediate retarget. Filtering here would hide the
    /// death from the code whose job is to react to it.
    /// </remarks>
    private int BuildCandidates(Vector3 playerPosition, ReadOnlySpan<EnemyAgent> enemies)
    {
        if (enemies.Length > _candidates.Length)
        {
            throw new InvalidOperationException(
                $"PlayerCombat was built for {_candidates.Length} enemies but was handed "
                    + $"{enemies.Length}. The candidate buffer, the enemy registry and the world "
                    + "snapshot must all be built with the same capacity.");
        }

        int count = 0;

        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAgent agent = enemies[i];

            // Hidden enemies and enemies behind cover cannot be aimed at, by any weapon (BT-02).
            if (!AxeTargeting.IsVisible(agent) || (Dervish != null && !agent.IsAlive))
            {
                continue;
            }

            _candidates[count++] = new TargetCandidate(
                agent.Id,
                AxeTargeting.DistanceXZ(playerPosition, agent.Position),
                agent.Spec.TargetPriority,
                agent.Spec.IsElite,
                agent.IsAlive && agent.IsVulnerable,
                agent.Health.Current,
                agent.IsWarding);
        }

        return count;
    }

    /// <summary>Rule 2's last step: everything a trigger condition may ask about, refilled.</summary>
    /// <remarks>
    /// It takes neither the step nor the snapshot any more. Both were here for the stationary
    /// clock, which M1-13 moved to <see cref="FocusTracker"/> — the object that has to know what
    /// counts as movement — leaving this method to copy the answer rather than compute a second
    /// one. See <see cref="CombatBlackboard.StationaryTime"/>.
    /// </remarks>
    /// <param name="count">How many candidates the gathering pass filled.</param>
    /// <param name="playerPosition">
    /// Where the body reported the player this tick. Handed in rather than recovered, for the
    /// reason the stationary clock is copied rather than recomputed: this method writes the
    /// blackboard and does not decide anything on it. See
    /// <see cref="CombatBlackboard.PlayerPosition"/> for who reads it.
    /// </param>
    /// <param name="minionCount">
    /// How many Wights are standing, already resolved to zero for a class that raises none. Handed
    /// in rather than read off a system this class holds, for the reason the position is: this
    /// method writes the blackboard and decides nothing on it.
    /// </param>
    /// <param name="axes">The same live axe reach used by this tick's selection, if applicable.</param>
    private void UpdateBlackboard(int count, Vector3 playerPosition, int minionCount, AxeTargeting? axes)
    {
        int within6 = 0;
        int within8 = 0;
        int inRange = 0;
        Blackboard.EligibleEnemiesInAxeRange = 0;
        Blackboard.EligibleEnemiesWithin2_5m = 0;
        float nearest = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            ref readonly TargetCandidate candidate = ref _candidates[i];

            // `Hp > 0` is aliveness arriving by the other route — the buffer carries the dead so
            // the targeter can see them, and the counts are about live threats. Spelled as the
            // negated positive so a NaN reads as dead and is skipped rather than counted.
            if (!(candidate.Hp > 0f))
            {
                continue;
            }

            float distance = candidate.Distance;
            nearest = MathF.Min(nearest, distance);

            // Each radius is independent of the others, including the live axe reach.
            if (distance <= CloseRadius)
            {
                within6++;
            }

            if (distance <= WeaponRadius)
            {
                within8++;
            }

            bool inAcquireRange = axes?.Contains(distance)
                ?? distance <= (Dervish?.Reach ?? _targeting.AcquireRange);
            if (inAcquireRange)
            {
                inRange++;
            }

            // BuildCandidates already checked visibility and cover. Only the new counts
            // require a vulnerable target, so protected enemies still count as living threats.
            if (candidate.IsVulnerable)
            {
                CountEligible(distance, axes.HasValue && inAcquireRange);
            }
        }

        Blackboard.HpFraction = Health.Fraction;
        Blackboard.ShieldFraction = Health.ShieldFraction;
        Blackboard.EnemiesWithin6m = within6;
        Blackboard.EnemiesWithin8m = within8;
        Blackboard.EnemiesInAcquireRange = inRange;
        Blackboard.NearestEnemyDistance = nearest;

        // The minion count (M5-06a rule 6). Written in
        // this block rather than by the army itself — the way ProjectileSystem writes
        // IncomingProjectiles — because the army ticks *below* this step: a system that wrote its
        // own count would leave a class with no army writing nothing at all, and the field would
        // read whatever the last run that had one left behind.
        Blackboard.MinionCount = minionCount;

        Blackboard.CurrentTargetId = Targeter.CurrentTargetId;
        Blackboard.IsTargetBlocked = Targeter.IsCurrentBlocked;
        Blackboard.HasFocus = Targeter.HasFocus;

        // The ramp's two numbers, mirrored rather than recomputed. The tracker was advanced at the
        // top of this tick, so both are this frame's.
        Blackboard.FocusRampLevel = Focus.Level;
        Blackboard.StationaryTime = Focus.StationaryTime;

        // Written down, not decided (M3-11b rule 2): the same position the snapshot brought in and
        // RunState holds, copied here so that a cast reads this frame's feet rather than last
        // frame's. Nothing in TriggerField compares against it.
        Blackboard.PlayerPosition = playerPosition;

        // Veilrot and IncomingProjectiles are deliberately untouched — see CombatBlackboard.
    }

    // Target selection has already run. Earlier hits can kill or protect candidates before Auto.
    internal void RefreshAxeEligibility(ReadOnlySpan<EnemyAgent> enemies)
    {
        Blackboard.EligibleEnemiesInAxeRange = 0;
        Blackboard.EligibleEnemiesWithin2_5m = 0;
        var reach = new AxeTargeting(Weapon.Range.Value);
        foreach (EnemyAgent enemy in enemies)
        {
            if (enemy.IsAlive && enemy.IsVulnerable && AxeTargeting.IsVisible(enemy))
            {
                float distance = AxeTargeting.DistanceXZ(Blackboard.PlayerPosition, enemy.Position);
                CountEligible(distance, reach.Contains(distance));
            }
        }
    }

    private void CountEligible(float distance, bool inAxeRange)
    {
        if (inAxeRange)
        {
            Blackboard.EligibleEnemiesInAxeRange++;
        }

        if (distance <= WhirlingAxesTriggerRadius)
        {
            Blackboard.EligibleEnemiesWithin2_5m++;
        }
    }

    /// <summary>Rule 3: a unit XZ direction to the current target, or null.</summary>
    private void UpdateFaceDirection(Vector3 playerPosition, ReadOnlySpan<EnemyAgent> enemies)
    {
        int id = Targeter.CurrentTargetId;

        if (id < 0)
        {
            FaceDirection = null;
            return;
        }

        // A linear scan rather than a lookup, for the reason Targeter.IndexOf gives: the span is at
        // most GD §11's enemy cap, and a dictionary would allocate on a per-frame path. The
        // candidate buffer cannot answer this — TargetCandidate deliberately carries no position,
        // which is what keeps scoring a pure function of numbers.
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAgent agent = enemies[i];

            if (agent.Id != id)
            {
                continue;
            }

            Vector3 position = agent.Position;
            float dx = position.X - playerPosition.X;
            float dz = position.Z - playerPosition.Z;
            float lengthSquared = (dx * dx) + (dz * dz);

            // Negated positive again: a NaN separation reads as "no direction" and the motor holds
            // its facing, rather than being handed a NaN it can never recover from.
            if (!(lengthSquared > MinDirectionDistanceSquared))
            {
                FaceDirection = null;
                return;
            }

            float length = MathF.Sqrt(lengthSquared);
            FaceDirection = new Vector3(dx / length, 0f, dz / length);
            return;
        }

        // Unreachable while the targeter is fed from this same span, and cheap to be right about:
        // an id with no agent behind it is nothing to look at.
        FaceDirection = null;
    }

    /// <summary>
    /// RS-03a rules 2, 3 and 5: whether this tick holds fire, and the event when that changes.
    /// </summary>
    /// <param name="firesWhileMoving">This tick's reading of <see cref="FireWhileMoving"/>.</param>
    /// <param name="stickPushed">The move stick is off centre, a NaN stick included.</param>
    /// <param name="velocity">
    /// The body's reported velocity, <c>WorldSnapshot.PlayerVelocity</c>: last frame's motor intent, so
    /// a player who has let go of the stick is still moving until the slide has run out.
    /// </param>
    private void UpdateHoldFire(bool firesWhileMoving, bool stickPushed, Vector3 velocity)
    {
        // `<=` rather than a negated `>`, so a NaN velocity is not still and a broken sense holds
        // fire rather than shooting on the move.
        bool still = !stickPushed && !Charge.IsActive && velocity.LengthSquared() <= StillSpeedSquared;
        bool holding = !firesWhileMoving && !still;

        if (holding == IsHoldingFire)
        {
            return;
        }

        IsHoldingFire = holding;

        _events.Publish(new HoldFireChanged(holding));
    }

    /// <summary>Whether this report has already spent its swing on <paramref name="id"/>.</summary>
    private bool AlreadyHit(int id)
    {
        for (int i = 0; i < _hitCount; i++)
        {
            if (_hitIds[i] == id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Remembers that <paramref name="id"/> has taken this swing's damage.</summary>
    private void RecordHit(int id)
    {
        if (_hitCount >= _hitIds.Length)
        {
            throw new InvalidOperationException(
                $"PlayerCombat was built for {_hitIds.Length} enemies but one swing damaged more "
                    + "than that. The dedupe buffer, the enemy registry and the world snapshot "
                    + "must all be built with the same capacity.");
        }

        _hitIds[_hitCount] = id;
        _hitCount++;
    }

    /// <summary>Whether the dash in progress has already spent itself on <paramref name="id"/>.</summary>
    private bool AlreadyChargeHit(int id)
    {
        for (int i = 0; i < _chargeHitCount; i++)
        {
            if (_chargeHitIds[i] == id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Remembers that <paramref name="id"/> has taken this dash's damage.</summary>
    private void RecordChargeHit(int id)
    {
        if (_chargeHitCount >= _chargeHitIds.Length)
        {
            throw new InvalidOperationException(
                $"PlayerCombat was built for {_chargeHitIds.Length} enemies but one Charge passed "
                    + "through more than that. The dedupe buffer, the enemy registry and the world "
                    + "snapshot must all be built with the same capacity.");
        }

        _chargeHitIds[_chargeHitCount] = id;
        _chargeHitCount++;
    }

    /// <summary>Rule 2's shield event: published on drift from the last reported value, not per frame.</summary>
    private void PublishShieldIfDrifted()
    {
        float fraction = Health.ShieldFraction;

        // "Return unless the drift is provably small", which is Stat.RaiseIfValueChanged's
        // spelling and semantics: a fraction that somehow went non-finite fails the comparison and
        // is therefore reported, rather than silencing this event for the rest of the run the way
        // the opposite spelling would. Silence is the worse failure — a frozen shield bar looks
        // like a bug in the shield.
        if (MathF.Abs(fraction - _lastReportedShieldFraction) < ShieldFractionEpsilon)
        {
            return;
        }

        _lastReportedShieldFraction = fraction;
        _events.Publish(new PlayerShieldChanged(fraction));
    }

    internal void Carry(HeroCarry c)
    {
        Charge.Carry(c);
        Health.Carry(c, Charge.IsInvulnerable);
        Targeter.Carry(c);
        Focus.Carry(c);
        Weapon.Carry(c);
        if (c.Reading)
        {
            _wasChargeInvulnerable = Charge.IsInvulnerable;
            _lastReportedShieldFraction = Health.ShieldFraction;
            SyncSecondWindStatus();
        }
        if (Volley != null)
        {
            Volley.Carry(c);
            SteadyAim.Carry(c);
            HitAndRun.Carry(c);
            int arrows = c.Count("echo", _basicArrowsTowardEcho, EchoEvery.Value > 0 ? 3 : 0);
            float decoy = c.Until("decoyReady", _nextDecoyAt, DecoySeconds.Value > 0 ? 8 : 0);
            if (c.Reading)
            {
                _basicArrowsTowardEcho = arrows;
                _nextDecoyAt = decoy;
            }
            _stormRun.Carry(c);
            _shades.Carry(c);
        }
        if (AxeMaster != null)
        {
            float amount = c.Scalar("bondShield", BondBarrier, MathF.Min(1, Charge.Barrier.Value) * Health.MaxHp.Value);
            float until = c.Until("bondExpiry", _bondBarrierUntil, _movementSkill.Duration + _movementSkill.BarrierSeconds);
            HeroCarry.Require((amount > 0) == (until > 0), "bond shield");
            if (c.Reading && amount > 0)
            {
                Health.GrantShield(amount, _bondBarrier);
                _bondBarrierUntil = until;
            }
            AxeMaster.Carry(c);
        }
        if (Dervish != null)
        {
            Dervish.Flow.Carry(c);
            Dervish.Rhythm.Carry(c);
            Dervish.Barrier.Carry(c);
            Dervish.Orbit.Carry(c, Weapon.Damage.Value);
        }
    }
}
