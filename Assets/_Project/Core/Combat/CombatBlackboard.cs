using System.Numerics;
using Soulvail.Core.Ai;

namespace Soulvail.Core.Combat;

/// <summary>
/// The player's half of AR §9: everything the character currently perceives about its own fight,
/// in one typed object that a trigger condition can read as a one-line predicate. One per run,
/// owned by <see cref="PlayerCombat"/>, written once a tick and read by everything that has to
/// decide something. See AR §9, CC §6.4 and ADR-0005.
/// </summary>
/// <remarks>
/// <para>
/// <b>What it is for.</b> CC §6.4 gives every active skill a designer-authored auto-cast
/// condition — "player HP &lt; 60 %", "≥3 enemies within 6 m", "an enemy projectile is inbound" —
/// and ADR-0005 says those conditions are pure predicates over this object, carried by the
/// <c>SkillSpec</c> as data. That is why the fields are the *questions a designer asks* rather
/// than the state core happens to hold: <see cref="HpFraction"/> rather than current and maximum
/// HP, <see cref="EnemiesWithin6m"/> rather than a list of enemies. A predicate that had to
/// compute either would be code, and CC §6.4 is explicit that these are authored.
/// </para>
/// <para>
/// <b>Written by one thing.</b> <see cref="PlayerCombat.Tick"/> fills every field of it, every
/// tick, from state it owns. Nothing else writes here and nothing stores anything here that it
/// could not recover otherwise — this is a view onto the fight, not a place to keep things. The
/// same write discipline <c>EnemyBlackboard</c> has, and the same reason: a blackboard with two
/// writers is a bus, and ADR-0005 says it is not one.
/// </para>
/// <para>
/// Public mutable fields, the same deliberate exception <c>WorldSnapshot</c> and
/// <c>EnemyBlackboard</c> take. This is rewritten in full every frame by one writer, properties
/// would add a call per field per frame and hide nothing, and the no-public-fields rule exists to
/// stop Unity components leaking their innards — there is no component within reach of this type.
/// </para>
/// <para>
/// <b>Two fields have writers other than <see cref="PlayerCombat"/>, on purpose.</b>
/// <see cref="IncomingProjectiles"/> is written by <c>ProjectileSystem.Tick</c> at the end of its
/// own step, so a trigger reading it sees the sky as it was *before* this tick's arrivals were
/// resolved — deliberately one step old, the mechanic rather than a lag (M3-06 rule 7).
/// <see cref="Veilrot"/> was a placeholder until M6-04 and is now written by <c>Veilrot.Tick</c>,
/// immediately above the combat step, so it is this tick's by the time the runner reads it. In
/// both cases the system that owns the number writes it: a field written every tick by something
/// that does not know the answer is worse than one written by the thing that does.
/// </para>
/// </remarks>
public sealed class CombatBlackboard
{
    /// <summary>
    /// Current HP over the live maximum, in <c>[0, 1]</c>. CC §6.4's Consecrate fires below 0.6.
    /// </summary>
    public float HpFraction;

    /// <summary>
    /// Shield points over the shield's maximum, in <c>[0, 1]</c>; zero for a class without one,
    /// which is every class but the Oathbound.
    /// </summary>
    public float ShieldFraction;

    /// <summary>
    /// Living enemies within 6 m — CC §6.4's Sever trigger ("≥3 enemies within 6 m") and GD §8.1's
    /// clustering pressure seen from the player's side.
    /// </summary>
    public int EnemiesWithin6m;

    /// <summary>
    /// Living enemies within 8 m, which is the Censer's cone range (CC §7): "how many could I
    /// actually hit right now".
    /// </summary>
    public int EnemiesWithin8m;

    /// <summary>
    /// Living enemies within the class's acquire range — 12 m for the Oathbound. The widest of the
    /// three counts, and the one that answers "am I in a fight at all".
    /// </summary>
    public int EnemiesInAcquireRange;

    /// <summary>Eligible targets in the live returning-axe reach for Hurl and Axe Storm.</summary>
    public int EligibleEnemiesInAxeRange;

    /// <summary>Eligible targets within Whirling Axes' 2.5 m trigger radius.</summary>
    public int EligibleEnemiesWithin2_5m;

    /// <summary>Largest reachable cluster and the independent boss alternative for wave skills.</summary>
    public int CutGroupSize;
    public bool HasEligibleCutBoss;
    public int FanGroupSize;
    public bool HasEligibleFanBoss;
    public int WaveGroupSize;
    public bool HasEligibleWaveBoss;

    /// <summary>Closest living enemy in XZ metres; infinity when the census is empty.</summary>
    public float NearestEnemyDistance = float.PositiveInfinity;

    /// <summary>Living marked enemies in the lead pet's Pounce band and within its leash.</summary>
    public int MarkedInPounceReach;
    internal BondReadings Bond;

    /// <summary>Living marked enemies within the player's weapon range.</summary>
    public int MarkedEnemies;
    internal bool IsResting;
    public float LowestPetHpFraction = 1f;

    /// <summary>
    /// The enemy the character is facing, or −1 for none. The same id
    /// <see cref="Targeter.CurrentTargetId"/> carries, so nothing has to hold two answers.
    /// </summary>
    public int CurrentTargetId = -1;

    /// <summary>
    /// <see cref="CurrentTargetId"/> cannot be damaged right now — CC §3.6's "go around". Facing is
    /// held on it and the weapon should not claim it is hitting anything.
    /// </summary>
    public bool IsTargetBlocked;

    /// <summary>
    /// The player is holding a tap-to-focus target (CC §3.4). Not the same as
    /// <see cref="CurrentTargetId"/> being the focused one: a focused enemy that has walked out of
    /// range keeps the focus while scoring picks something else to shoot.
    /// </summary>
    /// <remarks>
    /// A *target*, and unrelated to <see cref="FocusRampLevel"/> below, which is CC §4.3's
    /// standing-still fire-rate ramp. The design calls both of them Focus; these two fields are
    /// where that is most likely to mislead, so each names the other.
    /// </remarks>
    public bool HasFocus;

    /// <summary>
    /// How far into CC §4.3's Focus ramp the character is, in <c>[0, 1]</c> — a *fire rate*, not
    /// the tap-to-focus target of <see cref="HasFocus"/>.
    /// </summary>
    /// <remarks>
    /// A mirror of <see cref="FocusTracker.Level"/>, which is the only thing that computes it.
    /// Here so that a CC §6.4 trigger can ask "am I planted and burning?" as the one-line predicate
    /// ADR-0005 promises, without reaching through <see cref="PlayerCombat"/> for the tracker.
    /// </remarks>
    public float FocusRampLevel;

    /// <summary>
    /// Seconds the stick has been continuously centred. Reset to zero by any frame with input, so
    /// this is "how long have I been standing still", not "how long since I last moved".
    /// </summary>
    /// <remarks>
    /// A mirror of <see cref="FocusTracker.StationaryTime"/> as of M1-13, not a second count of the
    /// same thing. See that property: two clocks for one question would diverge the first time only
    /// one of them learned what M1-15's Charge does to it.
    /// </remarks>
    public float StationaryTime;

    /// <summary>
    /// Veilrot, GD §10's corruption meter, in <c>[0, 100]</c>. Written by <c>Veilrot.Tick</c> — see
    /// the class remarks. CH §4.2's Rot Nova wants ≥ 50.
    /// </summary>
    public float Veilrot;

    /// <summary>
    /// Wights standing right now — CH §4.2's Exhume trigger, which fires below half the cap.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Written by <see cref="PlayerCombat.Tick"/> from the army it is handed, in the same block as
    /// the three enemy counts, and <b>zero on a class with no minions</b> — which is what makes an
    /// Exhume clause on such a class <em>false</em> rather than absent (M5-06a rule 7). The run
    /// holds no <c>MinionSystem</c> at all for those classes, so the zero is the honest answer
    /// rather than a placeholder: there is nothing that could ever be counted.
    /// </para>
    /// <para>
    /// <b>The army ticks below the combat step</b> (AR §18.1), so a trigger reads the count as it
    /// stood before this tick's expiries and raises — deliberately one step old, exactly as
    /// <see cref="IncomingProjectiles"/> is, and for a gentler version of the same reason: a Wight
    /// that dissolves this tick was standing when the decision to Exhume was taken.
    /// </para>
    /// </remarks>
    public int MinionCount;

    /// <summary>
    /// Enemy projectiles currently inbound — CC §6.4's Bulwark trigger.
    /// </summary>
    /// <remarks>
    /// Written by <c>ProjectileSystem.Tick</c> and nowhere else, after that step's landings, so it
    /// is the count of bolts still in the air rather than the count that just hit. M3-06's runner
    /// ticks <em>above</em> the projectile step and therefore reads it one step old on purpose: a
    /// shield raised before the bolt lands is exactly what CC §6.4's Bulwark means by <em>"an enemy
    /// projectile is inbound"</em>, and reading it below that step would describe the sky after the
    /// wound.
    /// </remarks>
    public int IncomingProjectiles;

    /// <summary>
    /// Where the body last reported the player to be, in world metres — the same value
    /// <c>RunState.PlayerPosition</c> holds and <c>WorldSnapshot.PlayerPosition</c> brought in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Not a question a trigger asks, and it is here anyway</b> (M3-11b rule 2). Every other field
    /// is something CC §6.4 lets a designer compare against a threshold, and <c>TriggerField</c>
    /// deliberately gains no member for this one: a position is not a number anything is above or
    /// below. What it is here for is <c>ZoneSystem</c>, which has to place a zone <em>at the moment of
    /// the cast</em> — inside <c>IEffectHandler&lt;T&gt;.Apply</c>, which is called from the skills
    /// step rather than from any <c>Tick</c> of its own, so no tick parameter reaches it and a cached
    /// copy would be a frame stale.
    /// </para>
    /// <para>
    /// The blackboard is the right holder for the reason it holds the rest: one writer, many readers
    /// (ADR-0005), filled once a tick before the runner is asked anything, so what a cast reads is
    /// this frame's position. It is a second surface of a fact <c>RunState</c> also exposes rather
    /// than a second source of it — both are copied from the same snapshot field, in the same tick,
    /// and neither decides anything.
    /// </para>
    /// </remarks>
    public Vector3 PlayerPosition;

    /// <summary>
    /// Back to a blank blackboard: every field to its default, and no target rather than enemy
    /// zero.
    /// </summary>
    /// <remarks>
    /// <see cref="CurrentTargetId"/> goes to −1, not to the <see cref="int"/> default, for the
    /// reason <c>EnemyRegistry</c> starts its ids at one: −1 is how "nobody" is spelled everywhere
    /// in this project, and a reader that checked <c>&gt;= 0</c> would read a zeroed field as a
    /// live target. The declaration carries the same initialiser, so a freshly constructed
    /// blackboard already agrees.
    /// </remarks>
    public void Reset()
    {
        HpFraction = 0f;
        ShieldFraction = 0f;
        EnemiesWithin6m = 0;
        EnemiesWithin8m = 0;
        EnemiesInAcquireRange = 0;
        EligibleEnemiesInAxeRange = 0;
        EligibleEnemiesWithin2_5m = 0;
        CutGroupSize = 0;
        HasEligibleCutBoss = false;
        FanGroupSize = 0;
        HasEligibleFanBoss = false;
        WaveGroupSize = 0;
        HasEligibleWaveBoss = false;
        NearestEnemyDistance = float.PositiveInfinity;
        MarkedInPounceReach = 0;
        Bond = default;
        MarkedEnemies = 0;
        LowestPetHpFraction = 1f;
        CurrentTargetId = -1;
        IsTargetBlocked = false;
        HasFocus = false;
        FocusRampLevel = 0f;
        StationaryTime = 0f;
        Veilrot = 0f;
        MinionCount = 0;
        IncomingProjectiles = 0;
        IsResting = false;
        PlayerPosition = Vector3.Zero;
    }
}
