using System.Numerics;
using Soulvail.Core.Content;

namespace Soulvail.Core.Events;

// The enemy module's domain events. Grouped per module like RunEvents, for the same reason: an
// event is three lines, and reading a module's vocabulary in one place is worth more than one type
// per file. See AR §5, §8 and <../../../../Docs/adr/0004-scoped-domain-events.md>.
//
// Two pairs and a single, and the split between them is deliberate. `EnemySpawned` /
// `EnemyDespawned` are the *census* — an enemy started existing, an enemy stopped — and a view is
// created and destroyed on them whatever else is said. `EnemyDamaged` / `EnemyDied` are what happens
// to one while it exists (M1-11). A death is not a despawn: a Husk dies, its dissolve plays for
// `EnemySystem.CorpseTime`, and only then is it despawned. `EnemyTelegraph` (M1-18) is the odd one
// out and the only one an enemy publishes about *itself* rather than about something done to it.
//
// `EnemyExploded` (M2-08) joins the second group and is the only one that is *conditional on the
// archetype*: it follows an `EnemyDied` when — and only when — the spec carries an `ExplosionSpec`.
// It does not replace the death, it says the extra thing that happened after it.

/// <summary>
/// An enemy now exists. Published by <c>EnemySystem.Spawn</c> after the agent is registered, so a
/// handler that resolves <see cref="Id"/> through the registry inside this event finds it.
/// </summary>
/// <remarks>
/// Carries the position because the view has to be placed before its first frame and there is no
/// snapshot to read it from yet — the snapshot is how positions come back *in*, one frame later.
/// Everything else about the enemy is reachable from <see cref="SpecId"/> through the catalog.
/// </remarks>
public readonly struct EnemySpawned
{
    /// <summary>The run-stable id core will answer in from now on.</summary>
    public readonly int Id;

    /// <summary>Which archetype it is, e.g. <c>enemy.husk</c>.</summary>
    public readonly ContentId SpecId;

    /// <summary>Where it was spawned, in world metres.</summary>
    public readonly Vector3 Position;

    /// <summary>
    /// Whether this body is an Elite — GD §16.2's priority target, whose health bar never leaves
    /// (M3-13b rule 6).
    /// </summary>
    /// <remarks>
    /// <b>A per-spawn fact rather than a catalog lookup, and that is what makes it belong here.</b>
    /// <c>EnemyViews</c> holds an <c>EnemyLookBook</c> and no <c>ContentCatalog</c>, so it cannot
    /// answer the question — and handing it the catalog would answer it <em>wrongly</em> for M7-02,
    /// whose Elites are a body upgraded at spawn by spending <c>WavePlan.UnspentThreat</c> (GD §8.3)
    /// rather than an archetype. Today it comes off <c>EnemySpec.IsElite</c>, which has existed since
    /// M1-05 and which <c>TargetScorer</c> already scores on; the day an affix makes one, it comes off
    /// the affix and nothing downstream changes. The pattern is the project's own — <c>ShieldGranted.Total</c>,
    /// <c>EnemyDamaged.HpFraction</c>, <c>EnemyTelegraph.Duration</c> all ride the event for the same
    /// reason: a view needs the fact and must not hold a handle to the thing that knows it.
    /// </remarks>
    public readonly bool IsElite;

    /// <param name="isElite">
    /// Defaulted, which is a ruling rather than a convenience. It makes "nobody set it" and "not an
    /// Elite" indistinguishable, and that is harmless <em>here and only here</em>, because
    /// <c>false</c> <b>is</b> not-an-Elite — the same value a fully-specified call would pass, not a
    /// sentinel standing in for one. The alternative was eleven call sites across four assemblies
    /// restating a fact the default already states. A future field whose unset value is not also its
    /// correct default does not inherit this.
    /// </param>
    public EnemySpawned(int id, ContentId specId, Vector3 position, bool isElite = false)
    {
        Id = id;
        SpecId = specId;
        Position = position;
        IsElite = isElite;
    }
}

/// <summary>
/// An enemy has stopped existing. Published by <c>EnemySystem.Despawn</c> <em>after</em> the agent
/// leaves the registry, so a handler that looks <see cref="Id"/> up inside this event correctly
/// finds nothing.
/// </summary>
/// <remarks>
/// Not a death — a death is <c>EnemyDied</c> (M1-11) and comes first, one or more frames earlier,
/// so the view has time to dissolve. This is the id going out of service: return the view to its
/// pool, drop any reference held to it. It carries no reason, for the reason <c>RunEnded</c>
/// carries none: whatever retired the enemy announced itself first.
/// </remarks>
public readonly struct EnemyDespawned
{
    /// <summary>The id that has just stopped resolving.</summary>
    public readonly int Id;

    public EnemyDespawned(int id)
    {
        Id = id;
    }
}

/// <summary>
/// Damage got through to an enemy. Published by <c>EnemySystem.ApplyDamage</c>, once per call that
/// actually landed something — a hit on an unknown, dead or unharmed enemy says nothing at all.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Amount"/> is what <em>landed</em>, not what was swung: a 13-damage swing on a Husk
/// with 10 HP left reports 10. That is what a damage-number view should float, and what anything
/// counting damage dealt has to sum if the total is to mean anything.
/// </para>
/// <para>
/// <see cref="HpFraction"/> rides along because the health bar needs it and re-deriving it would
/// mean a listener holding a reference into core's state. It is the fraction <em>after</em> this
/// hit, so a <see cref="Killed"/> event carries zero.
/// </para>
/// <para>
/// <see cref="Killed"/> is here as well as in <see cref="EnemyDied"/>, and the redundancy is
/// deliberate: a hit-flash listener needs to know in one event whether to flash or to start a
/// dissolve, and making it correlate two events by id to find out would be a state machine per
/// enemy in every listener.
/// </para>
/// </remarks>
public readonly struct EnemyDamaged
{
    /// <summary>Which enemy was hit.</summary>
    public readonly int Id;

    /// <summary>How much damage actually landed, after any overkill was trimmed.</summary>
    public readonly float Amount;

    /// <summary>Its HP over its live maximum, after the hit. Zero when this one killed it.</summary>
    public readonly float HpFraction;

    /// <summary>This hit took it to zero. An <see cref="EnemyDied"/> follows immediately.</summary>
    public readonly bool Killed;

    /// <summary>The hit was turned away by invulnerability, including a Bulwark's front shield.</summary>
    public readonly bool Blocked;

    public EnemyDamaged(int id, float amount, float hpFraction, bool killed, bool blocked = false)
    {
        Id = id;
        Amount = amount;
        HpFraction = hpFraction;
        Killed = killed;
        Blocked = blocked;
    }
}

/// <summary>
/// An enemy has committed to an attack and is telegraphing it. Published by the agent's behaviour
/// on the tick the windup begins — <c>ChaserBehaviour</c>'s is the first — and by nothing else.
/// </summary>
/// <remarks>
/// <para>
/// <b>GD §9.1 rule 1 made into a fact.</b> Every attack in this game is telegraphed, and a telegraph
/// only exists if something draws it: this is the event the drawing hangs off. It is published on
/// entering the windup rather than on the damage frame, for the reason <c>PlayerAttacked</c> is
/// published at the start of a swing — a tell that arrives with the hit is not a tell.
/// </para>
/// <para>
/// <see cref="Duration"/> rides along so that a view can fill a pulse, a ring or a bar over exactly
/// the right span without holding a catalog. The view has an id and a number of seconds, which is
/// all any of those need, and the alternative — looking <c>EnemySpec.WindupTime</c> up — would put a
/// content lookup in a listener and let the drawn time drift from the real one.
/// </para>
/// <para>
/// <b>There is no matching "telegraph ended".</b> The windup can end three ways — the strike, a
/// cancel when the player leaves, or the enemy dying mid-windup — and a view that has been told how
/// long the tell lasts can simply run out on its own, while a second event would have to be
/// published on all three paths and correlated by id. Anything that needs the strike itself has
/// <c>PlayerDamaged</c>; anything that needs the death has <c>EnemyDied</c>.
/// </para>
/// </remarks>
public readonly struct EnemyTelegraph
{
    /// <summary>Which enemy is winding up.</summary>
    public readonly int Id;

    /// <summary>How long the windup lasts, in seconds — the archetype's <c>WindupTime</c>. 0.4 for the Husk.</summary>
    public readonly float Duration;

    /// <summary>Stationary lead-in included in Duration, before the move's clip and travel.</summary>
    public readonly float GatherSeconds;

    public float TravelSeconds => Duration - GatherSeconds;

    /// <summary>
    /// Which of the enemy's moves this windup is, so a body with more than one clip plays the
    /// right one. 0 is "its only attack" and is what every archetype but a boss sends; the
    /// Croaker sends 1 for Slam, 2 for Lash and 3 for Croak (JG-04b).
    /// </summary>
    public readonly int Move;

    /// <summary>Ground-strip dimensions in metres, when the attack locks a strip.</summary>
    public readonly float StripLength;
    public readonly float StripHalfWidth;

    public EnemyTelegraph(int id, float duration, int move = 0, float stripLength = 0f,
        float stripHalfWidth = 0f, float gatherSeconds = 0f)
    {
        Id = id;
        Duration = duration;
        GatherSeconds = gatherSeconds;
        Move = move;
        StripLength = stripLength;
        StripHalfWidth = stripHalfWidth;
    }
}

/// <summary>Time left on an already announced paired hop. Zero marks its impact step.</summary>
public readonly struct CroakerHopProgress
{
    public readonly int Id;
    public readonly float Remaining;

    public CroakerHopProgress(int id, float remaining)
    {
        Id = id;
        Remaining = remaining;
    }
}

/// <summary>
/// A bombardier's quarry left its rear cone during the windup.
/// </summary>
public readonly struct EnemyAimDropped
{
    public readonly int Id;

    public EnemyAimDropped(int id)
    {
        Id = id;
    }
}

/// <summary>
/// An enemy has been killed. Published by <c>EnemySystem.ApplyDamage</c> immediately after the
/// <see cref="EnemyDamaged"/> that did it, exactly once per life.
/// </summary>
/// <remarks>
/// <para>
/// <b>Not a despawn, and separated from one by <c>EnemySystem.CorpseTime</c>.</b> The id still
/// resolves through the registry while this is handled and for the whole of the dissolve that
/// follows; <see cref="EnemyDespawned"/> is when it stops. Everything that keys off a kill —
/// M1-12's dissolve, M3-01's XP, M6-01's Essence — hangs off this one.
/// </para>
/// <para>
/// It carries the archetype and the position because both are questions about a corpse that the
/// registry will stop being able to answer, and because a drop or a death VFX has to be placed
/// where the thing died rather than where its view has drifted to. The same reasoning, and the
/// same two fields, as <see cref="EnemySpawned"/>.
/// </para>
/// </remarks>
public readonly struct EnemyDied
{
    /// <summary>Which enemy died. Still resolvable through the registry until it is despawned.</summary>
    public readonly int Id;

    /// <summary>Which archetype it was, e.g. <c>enemy.husk</c>.</summary>
    public readonly ContentId SpecId;

    /// <summary>Where it died, in world metres — as core last had its position reported.</summary>
    public readonly Vector3 Position;

    public EnemyDied(int id, ContentId specId, Vector3 position)
    {
        Id = id;
        SpecId = specId;
        Position = position;
    }
}

/// <summary>
/// Something went off. Published by <c>EnemySystem.ApplyDamage</c> immediately after the
/// <see cref="EnemyDied"/> that caused it, exactly once per life, and only for an archetype whose
/// spec carries an <c>ExplosionSpec</c> (M2-08 rule 1).
/// </summary>
/// <remarks>
/// <para>
/// <b>It follows a death rather than replacing one.</b> A Bloater that goes off has died first —
/// the fuse kills it, and so does a Censer — so everything already hanging off
/// <see cref="EnemyDied"/> fires unchanged and this says the extra thing that happened. That is
/// also why the trigger is the <em>spec</em> and not the kind: "explodes on death" is then true
/// however it died, and true for anything that ever gets an explosion block without a second
/// mechanism to teach about it.
/// </para>
/// <para>
/// <b>Published whether or not it caught anybody</b>, which is what <see cref="HitPlayer"/> is
/// for: a view has to draw the flash either way, and a blast that is invisible when it misses
/// teaches the player that near misses did not happen. <see cref="ProjectileImpacted"/>'s
/// reasoning, and <see cref="EnemyDespawned"/>'s.
/// </para>
/// <para>
/// It carries the centre and the radius because the ring M2-12 draws needs both and has no
/// catalog to look either up in — the same reason <see cref="EnemyDied"/> carries a position.
/// Nothing subscribes yet.
/// </para>
/// </remarks>
public readonly struct EnemyExploded
{
    /// <summary>Which enemy went off. Still resolvable through the registry until it is despawned.</summary>
    public readonly int Id;

    /// <summary>Which archetype it was, e.g. <c>enemy.bloater</c>.</summary>
    public readonly ContentId SpecId;

    /// <summary>Where it died, in world metres — the blast's centre.</summary>
    public readonly Vector3 Position;

    /// <summary>Metres the blast reached, from the archetype's explosion block.</summary>
    public readonly float Radius;

    /// <summary>Whether the player was inside it. False is a real answer, not an absence.</summary>
    public readonly bool HitPlayer;

    public EnemyExploded(int id, ContentId specId, Vector3 position, float radius, bool hitPlayer)
    {
        Id = id;
        SpecId = specId;
        Position = position;
        Radius = radius;
        HitPlayer = hitPlayer;
    }
}

/// <summary>
/// A leaper has crouched and fixed where it will land. Published once, on the crouch's first tick,
/// by <c>ChaserBehaviour</c> for an archetype with a <c>LeapSpec</c> (JG-21a).
/// </summary>
/// <remarks>
/// Everything the ring and the arc need, so the view never looks the spec up: where it leaves from,
/// where it lands, how wide the bite is, and the two durations. The target never moves after this —
/// the dodge is leaving the ring — so there is no update and no "leap ended".
/// </remarks>
public readonly struct EnemyLeapAimed
{
    /// <summary>Which enemy is leaping.</summary>
    public readonly int Id;

    /// <summary>Where it leaves from, in world metres.</summary>
    public readonly Vector3 From;

    /// <summary>Where it will land: the player's position as the crouch began.</summary>
    public readonly Vector3 Target;

    /// <summary>Metres (XZ) of the ring it bites on landing.</summary>
    public readonly float Radius;

    /// <summary>Seconds of crouch before it leaves the ground.</summary>
    public readonly float CrouchSeconds;

    /// <summary>Seconds the flight takes.</summary>
    public readonly float AirSeconds;

    public EnemyLeapAimed(int id, Vector3 from, Vector3 target, float radius, float crouchSeconds, float airSeconds)
    {
        Id = id;
        From = from;
        Target = target;
        Radius = radius;
        CrouchSeconds = crouchSeconds;
        AirSeconds = airSeconds;
    }
}

/// <summary>
/// A chain blast has lit a bomber: it goes off <see cref="Seconds"/> later (JG-21d). Published once
/// per lit agent by <c>EnemySystem</c>, after the <c>EnemyExploded</c> that lit it.
/// </summary>
/// <remarks>Both ends ride the event so the view can draw the link line without a lookup.</remarks>
public readonly struct EnemyChainLit
{
    /// <summary>Which enemy is now lit.</summary>
    public readonly int Id;

    /// <summary>Which enemy's blast lit it.</summary>
    public readonly int ByEnemyId;

    /// <summary>Where the lighting blast went off, in world metres.</summary>
    public readonly Vector3 From;

    /// <summary>Where the lit enemy stood when it was lit.</summary>
    public readonly Vector3 To;

    /// <summary>Seconds until it goes off.</summary>
    public readonly float Seconds;

    public EnemyChainLit(int id, int byEnemyId, Vector3 from, Vector3 to, float seconds)
    {
        Id = id;
        ByEnemyId = byEnemyId;
        From = from;
        To = to;
        Seconds = seconds;
    }
}

/// <summary>
/// A stalker went hidden or showed itself (JG-22a). Never published for a death: dying clears it
/// silently, and the view drops the shimmer on <see cref="EnemyDied"/>.
/// </summary>
public readonly struct EnemyHiddenChanged
{
    public readonly int Id;

    public readonly bool Hidden;

    public EnemyHiddenChanged(int id, bool hidden)
    {
        Id = id;
        Hidden = hidden;
    }
}

/// <summary>A brood corpse starts swelling for the given duration.</summary>
public readonly struct EnemyBroodSwelling
{
    public readonly int Id;
    public readonly float Duration;

    public EnemyBroodSwelling(int id, float duration)
    {
        Id = id;
        Duration = duration;
    }
}

/// <summary>A brood corpse bursts just before its children spawn.</summary>
public readonly struct EnemyBroodBurst
{
    public readonly int Id;
    public readonly Vector3 Position;

    public EnemyBroodBurst(int id, Vector3 position)
    {
        Id = id;
        Position = position;
    }
}

/// <summary>A sidewinder missed its quarry and will take this long to recover after the dash.</summary>
public readonly struct EnemyStrikeMissed
{
    public readonly int Id;
    public readonly float Seconds;

    public EnemyStrikeMissed(int id, float seconds)
    {
        Id = id;
        Seconds = seconds;
    }
}

/// <summary>The visible phases of a chaser's shell defence.</summary>
public enum ShinePhase
{
    None,
    Glint,
    Shine,
    Open,
}

/// <summary>A chaser entered a shell phase for the given duration, or left the cycle.</summary>
public readonly struct EnemyShineChanged
{
    public EnemyShineChanged(int id, ShinePhase phase, float seconds)
    {
        Id = id;
        Phase = phase;
        Seconds = seconds;
    }

    public int Id { get; }
    public ShinePhase Phase { get; }
    public float Seconds { get; }
}


/// <summary>A reflected bolt left the shell for the recorded landing.</summary>
public readonly struct EnemyReflected
{
    public EnemyReflected(int id, Vector3 from, Vector3 landing, float seconds)
    {
        Id = id;
        From = from;
        Landing = landing;
        Seconds = seconds;
    }

    public int Id { get; }
    public Vector3 From { get; }
    public Vector3 Landing { get; }
    public float Seconds { get; }
}
