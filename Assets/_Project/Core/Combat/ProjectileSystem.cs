using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>Who a shot may hurt. Not a faction system: two members, and there is no third.</summary>
/// <remarks>
/// <para>
/// <b>Deliberately not a faction, a team or a layer mask.</b> Everything that fires in this game
/// fires at one of two things, and M5-04's Wights do not fire at all — so a third value would be an
/// abstraction invented for M7's Archon (CH §8.5) rather than one any content asks for. When
/// something does want minions shot at, that is a member added with a branch beside it, which is a
/// smaller change than a general faction matrix would be to undo.
/// </para>
/// <para>
/// <see cref="AtPlayer"/> is first, so it is the default of the enum as well as the default of
/// <see cref="Projectile"/>'s parameter: every shot in the game before M5-01 was fired at the
/// player, and a side field left unwritten therefore reads as the thing it has always been.
/// </para>
/// </remarks>
public enum ShotSide
{
    /// <summary>Fired at the player. Every shot in the game before M5-01.</summary>
    AtPlayer,

    /// <summary>Fired by the player, at enemies.</summary>
    AtEnemies,
}

/// <summary>Attribution of a friendly projectile.</summary>
public enum ShotOrigin { Ranger, Shade, Echo, Crossfire }

/// <summary>
/// One shot in flight: a point and a moment, not a body.
/// </summary>
/// <remarks>
/// <para>
/// Everything about a shot is decided when it is fired and nothing about it changes afterwards —
/// where it came from, where it lands, how forgiving the landing is and what it costs. There is no
/// position here because core never holds one: <see cref="ProjectileSystem"/> keeps the arrival
/// time and the view draws the arc from the <see cref="ProjectileFired"/> it was handed
/// (<see cref="ProjectileSystem"/>, rule 2).
/// </para>
/// <para>
/// Guarded like a spec rather than like an internal record, and it is public for one reason: this
/// is the door every number a shot carries comes through. A NaN <see cref="Speed"/> makes an
/// arrival time that is never at or before <c>now</c>, so the shot occupies a slot for the rest of
/// the run and nothing reports it; a NaN <see cref="Radius"/> makes every hit test answer
/// <em>no</em>. Both are silence rather than a visible fault, which is the failure mode AR §18.3
/// exists to refuse.
/// </para>
/// </remarks>
public readonly struct Projectile
{
    /// <param name="specId">The archetype that fired it — what a view picks a mesh from.</param>
    /// <param name="sourceId">
    /// The enemy that fired it, or 0 for nobody. A record, never a handle: see
    /// <see cref="SourceId"/>.
    /// </param>
    /// <param name="origin">Where it leaves from, in world metres.</param>
    /// <param name="target">The point on the ground it is aimed at, in world metres.</param>
    /// <param name="speed">Metres per second of flight. Finite and greater than zero.</param>
    /// <param name="radius">
    /// Metres from <paramref name="target"/> that still count as a hit. Finite and greater than
    /// zero — a zero radius is a shot that can only catch a mathematical point.
    /// </param>
    /// <param name="damage">
    /// What it deals on arrival: the shooter's <c>ContactDamage</c> as of the moment it fired
    /// (M2-06 rule 5). Finite and not negative; zero is legal and lands nothing, which is what
    /// <c>PlayerCombat.ApplyDamage</c> already does with it.
    /// </param>
    /// <param name="side">
    /// Who it may hurt. Defaulted to <see cref="ShotSide.AtPlayer"/>, which is what every shot in
    /// the game meant before M5-01 — see <see cref="Side"/>.
    /// </param>
    /// <param name="isVolley">
    /// Whether it is one arrow of a Volley's fan (RS-07b). A picture, never an outcome: see
    /// <see cref="IsVolley"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A position is not finite, <paramref name="speed"/> or <paramref name="radius"/> is not a
    /// finite number greater than zero, <paramref name="damage"/> is not a finite number of at
    /// least zero, or <paramref name="side"/> is not a defined <see cref="ShotSide"/>.
    /// </exception>
    public Projectile(
        ContentId specId,
        int sourceId,
        Vector3 origin,
        Vector3 target,
        float speed,
        float radius,
        float damage,
        ShotSide side = ShotSide.AtPlayer,
        bool isVolley = false, bool isCrit = false, BindingShot bind = null,
        ShotOrigin shotOrigin = ShotOrigin.Ranger, float minimumFlight = 0f)
    {
        SpecId = specId;
        SourceId = sourceId;
        Origin = Finite(origin, nameof(origin));
        Target = Finite(target, nameof(target));
        Speed = Positive(speed, nameof(speed));
        Radius = Positive(radius, nameof(radius));
        Damage = NotNegative(damage, nameof(damage));
        Side = Defined(side);
        IsVolley = isVolley;
        IsCrit = isCrit;
        if (bind != null && side != ShotSide.AtEnemies)
        {
            throw new ArgumentException("Only a player arrow can carry a bind.", nameof(bind));
        }

        Bind = bind;
        ShotOrigin = shotOrigin;
        MinimumFlight = NotNegative(minimumFlight, nameof(minimumFlight));
    }

    /// <summary>Which archetype fired it, e.g. <c>enemy.spitter</c>.</summary>
    public ContentId SpecId { get; }

    internal float MinimumFlight { get; }

    internal float FlightTime
    {
        get
        {
            float dx = Target.X - Origin.X;
            float dz = Target.Z - Origin.Z;
            return MathF.Max(MinimumFlight, MathF.Sqrt((dx * dx) + (dz * dz)) / Speed);
        }
    }

    /// <summary>
    /// Which enemy fired it, or 0 for nobody.
    /// </summary>
    /// <remarks>
    /// <b>A record of who fired, never resolved against the registry</b> (rule 5). A shot outlives
    /// its shooter: killing a Spitter after it has released does not un-fire the bolt the player is
    /// already dodging, so an id that has despawned is normal here rather than an error. Anything
    /// wanting the shooter's position wants <see cref="Origin"/>.
    /// </remarks>
    public int SourceId { get; }

    /// <summary>Where it left from, in world metres.</summary>
    public Vector3 Origin { get; }

    public ShotOrigin ShotOrigin { get; }

    /// <summary>The point on the ground it arrives at. Decided once and never tracked (rule 4).</summary>
    public Vector3 Target { get; }

    /// <summary>Metres per second of flight. With the distance, the dodge window.</summary>
    public float Speed { get; }

    /// <summary>Metres from <see cref="Target"/> that still count as a hit.</summary>
    public float Radius { get; }

    /// <summary>What it deals on arrival — the shooter's <c>ContactDamage</c> as of the shot.</summary>
    public float Damage { get; }

    /// <summary>Who it may hurt, decided when it was fired and never revised.</summary>
    /// <remarks>
    /// A property of the shot rather than of the shooter, which is why it is not derived from
    /// <see cref="SourceId"/>: that id is a record of who fired and is deliberately never resolved
    /// against the registry, so asking it who to hurt would mean resolving it. One field on the
    /// struct answers the question without ever looking anything up.
    /// </remarks>
    public ShotSide Side { get; }

    /// <summary>Whether it is one arrow of a Volley's fan, which a view draws as its own arrow.</summary>
    /// <remarks>
    /// <b>Read by nothing in core.</b> The fan's numbers are already on the shot — its damage carries
    /// the multiplier and its target the spread — so this decides no outcome; it rides to
    /// <c>ProjectileFired</c> because a view cannot tell a fan's arrow from an ordinary shot by any
    /// other field (RS-07b rule 1).
    /// </remarks>
    public bool IsVolley { get; }

    public bool IsCrit { get; }

    public BindingShot Bind { get; }

    /// <remarks>
    /// <c>!(value &gt; 0f)</c> rather than <c>value &lt;= 0f</c>, so NaN is refused too (AR §18.3),
    /// and infinity separately because it passes a <c>&gt; 0</c> test.
    /// </remarks>
    private static float Positive(float value, string paramName)
    {
        if (!(value > 0f) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number greater than zero. A shot with neither speed "
                    + "nor extent is one that never arrives anywhere.");
        }

        return value;
    }

    /// <inheritdoc cref="Positive" />
    private static float NotNegative(float value, string paramName)
    {
        if (!(value >= 0f) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number of at least zero. Zero is legal and deals "
                    + "nothing; NaN would be a hit that lands in silence.");
        }

        return value;
    }

    /// <remarks>
    /// A non-finite component in either position spreads into the flight time and then into every
    /// distance test the arrival is resolved by, so it is refused at the door rather than diagnosed
    /// from a shot that hangs in the air for the rest of the run.
    /// </remarks>
    private static Vector3 Finite(Vector3 value, string paramName)
    {
        if (IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z))
        {
            return value;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            value,
            $"{paramName} must have finite components. A shot aimed at NaN never lands and nothing "
                + "reports it.");
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    /// <remarks>
    /// An undefined side is a cast integer, and it would land in neither branch of
    /// <c>ProjectileSystem.Land</c> — a shot that flies, publishes its impact and hurts nobody,
    /// which is the silence this struct's guards exist to refuse. Refused at the door instead, where
    /// the caller that invented the value is still on the stack.
    /// <para>
    /// Two comparisons rather than <c>Enum.IsDefined</c>, and the reason is the frame path: that
    /// method boxes its argument and walks the type's value table, and this constructor runs every
    /// time anything in the game fires. Two members are cheaper to compare than to enumerate, and
    /// the day a third arrives the compiler does not help — which is what the test row exists for.
    /// </para>
    /// </remarks>
    private static ShotSide Defined(ShotSide side)
    {
        if (side != ShotSide.AtPlayer && side != ShotSide.AtEnemies)
        {
            throw new ArgumentOutOfRangeException(
                nameof(side),
                side,
                "side must be a defined ShotSide. An undefined one is a shot that lands on nobody "
                    + "and reports that it landed.");
        }

        return side;
    }
}

/// <summary>
/// The shots that are already in the air, and who decides they landed. One per run, owned by
/// <c>RunState</c>, ticked once a frame after the enemy behaviours and before the death check. See
/// GD §8.1, §12.4, AR §18.1 and M2-07a.
/// </summary>
/// <remarks>
/// <para>
/// <b>Core decides that a shot landed, and calls <c>PlayerCombat.ApplyDamage</c> directly</b>
/// (<see href="../../../../Docs/plan/ROADMAP.md">ledger row 7</see>, ruled at M2-07a rule 1). Unity
/// owes core a <em>fact</em> only when the answer depends on colliders core does not hold — a cone
/// is a wedge and a dash is a swept line, so both of those are reported; an arrival is a point and
/// a moment core computed itself, so nothing is asked. The three things that route would have cost
/// are worth naming: damage would move into the frame's physics phase, one step after the tick that
/// decided it; enemy damage would stop being reproducible from a seed, which is the one property
/// M2-13 and M2-14 are being built to preserve; and an enemy would need a body with a trigger before
/// it could hurt anybody, which is core waiting on the senses for something it had already decided
/// (AR §3).
/// </para>
/// <para>
/// <b>The price is that core holds no walls, so a shot passes through a cover pillar</b> — GD §7.2
/// says it must not. The fix is a <em>sense</em> rather than a fact: <c>EnemySense.HasLineOfSight</c>
/// has been carried unfilled since M0-05, and M2-11b fills it so that a Spitter will not begin a
/// wind-up it cannot see through. Ledger row 13, owner M2-11.
/// </para>
/// <para>
/// <b>A shot is a point and a moment, not a body.</b> <see cref="Fire"/> computes the impact point
/// and the arrival time once and nothing about the shot changes afterwards, so there is no per-tick
/// position in core and no per-tick intent: the view is handed origin, target and flight time in one
/// event and draws the arc itself (M2-09), the same bargain <c>EnemyKnockbackIntent</c> makes for a
/// shove.
/// </para>
/// <para>
/// <b>A player's shot is swept, not only landed.</b> Each tick an <see cref="ShotSide.AtEnemies"/>
/// shot's XZ path since the last tick is tested against every living body, with the body's own
/// <c>EnemySpec.BodyRadius</c> and its reported velocity, and the first body it touches stops it
/// there, where its radius then lands as usual — so an arrow that reaches an enemy hits it even if the enemy hopped into its path, and one
/// that touches nobody lands on the ground and misses. A shot at the player is still only landed,
/// so it stays dodgeable exactly as before.
/// </para>
/// <para>
/// <b>Nothing here allocates and nothing here draws from <c>IRandom</c>.</b> Two preallocated arrays
/// sized at construction, neither of which ever grows. A shot's spread, if there is ever one, is a
/// change to what a seed means (ADR-0011); today the shot goes exactly where it was aimed, which is
/// also why this class takes no generator at all.
/// </para>
/// </remarks>
public sealed class ProjectileSystem
{
    /// <summary>
    /// The id <see cref="Fire"/> returns when it refused the shot. Zero, because ids are issued
    /// from 1 — the same rule <c>EnemyRegistry</c> keeps, so a default-initialised id field reads
    /// as "nobody" rather than as the first bolt of the run.
    /// </summary>
    public const int NoProjectile = 0;

    /// <summary>The first id of a run.</summary>
    private const int FirstId = 1;

    /// <summary>A landing that touched no body on the way. Enemy ids are issued from 1.</summary>
    private const int NoContact = 0;
    private const int CoverContact = -1;
    internal const int MaxRicochetHits = 5;

    internal Func<Vector3, Vector3, Vector3?> TraceCover { get; set; }

    private readonly IDomainEvents _events;
    private readonly BindResolver _binds;

    /// <summary>
    /// The shots in flight, in the order they were fired, in <c>[0, <see cref="InFlightCount"/>)</c>.
    /// </summary>
    private readonly InFlight[] _shots;

    /// <summary>
    /// The shots this tick has taken out of <see cref="_shots"/> and not yet resolved.
    /// </summary>
    /// <remarks>
    /// <b>A second array rather than a clever walk of the first, and it is what makes rule 8's
    /// reason true.</b> Landing a shot publishes, and publishing reaches subscribers, so anything
    /// that happens inside <see cref="Land"/> must not be able to disturb a shot that has not been
    /// examined yet. <see cref="Tick"/> therefore does all of its bookkeeping first — due shots move
    /// here, survivors compact to the front of <see cref="_shots"/> — and only then resolves them,
    /// by which point the store is already consistent and a <see cref="Fire"/> from inside an impact
    /// handler appends to it correctly.
    /// <para>
    /// The spec's wording was "an array walked backwards on removal". That spelling cannot also
    /// keep rule 6's oldest-first order, since a backwards walk lands the newest first; this keeps
    /// both, at the cost of one more array of the same capacity.
    /// </para>
    /// </remarks>
    private readonly InFlight[] _landing, _cancelled;

    private int _count;

    private int _nextId = FirstId;

    /// <param name="events">Where <c>ProjectileFired</c> and <c>ProjectileImpacted</c> go.</param>
    /// <param name="capacity">
    /// The most shots that may be in the air at once. From <c>BootInstaller</c>, beside the enemy
    /// cap, because it is the same kind of number: what this device is allowed to have happening at
    /// once. At M2-04's concurrency cap of 28 with one shot in the air per Spitter, the array cannot
    /// fill without something already being wrong.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="events"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
    public ProjectileSystem(IDomainEvents events, int capacity, BindResolver binds = null,
        Func<Vector3, Vector3, Vector3?> traceCover = null)
    {
        _binds = binds;
        TraceCover = traceCover;
        _events = events ?? throw new ArgumentNullException(nameof(events));

        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                capacity,
                "capacity must be greater than zero. A run allowed no projectiles is one whose "
                    + "Spitters fire in silence and are never reported doing it.");
        }

        Capacity = capacity;

        _shots = new InFlight[capacity];
        _landing = new InFlight[capacity];
        _cancelled = new InFlight[capacity];
    }

    /// <summary>The most shots that may be in the air at once.</summary>
    public int Capacity { get; }

    /// <summary>How many shots are in the air right now.</summary>
    public int InFlightCount => _count;

    // Prediction only, before enemy decisions. The eventual hit still resolves
    // normally, including cover, mitigation and any intervening kills.
    internal float IncomingLethalContact(float now, EnemySystem enemies, Vector3 player)
    {
        float seconds = 0;
        for (int i = 0; i < _count; i++)
        {
            ref readonly var flight = ref _shots[i];
            if (flight.Shot.Side != ShotSide.AtEnemies ||
                !TryContact(flight, now, enemies, out _, out int id) ||
                !enemies.Registry.TryGet(id, out var actor) || flight.Shot.Damage < actor.Health.Current ||
                actor.ArenaBinding?.Modifier?.Effect is not Save.ArenaPlan.Explosive effect)
                continue;
            Vector3 offset = actor.Position - player;
            offset.Y = 0;
            if (offset.Length() <= effect.RadiusMetres + Director.ArenaSpawns.PlayerRadius)
                seconds = Math.Max(seconds, effect.WarningSeconds);
        }
        return seconds;
    }

    // AtPlayer shots land once, at the target. Bracket float combat time by
    // ArenaFlow.NextTime's bounds, and include the snapshot step at the crossing.
    internal bool ThreatensWalk(in ArenaWalk walk, float now, double waveSeconds, double clockLead,
        Span<int> pending, out int count)
    {
        count = 0;
        for (int i = 0; i < _count; i++)
        {
            ref readonly var flight = ref _shots[i];
            var shot = flight.Shot;
            if (shot.Side != ShotSide.AtPlayer || flight.Target.IsPet)
                continue;
            double delay = Math.Max(0, (double)flight.ArrivesAt - now);
            double last = waveSeconds + ArenaExits.LatestPose(now, delay);
            // A released landing inside the actual hit disc during the entire
            // fixed response is independent. It still resolves through Tick.
            Vector3 offset = shot.Target - walk.Start;
            offset.Y = 0;
            if (walk.FixedThrough(last) && offset.LengthSquared() <= shot.Radius * shot.Radius)
                continue;
            if (!walk.Intersects(shot.Target, shot.Radius + Director.ArenaSpawns.PlayerRadius,
                waveSeconds + ArenaExits.EarliestPose(delay, clockLead), last))
                continue;
            // The broad float window can straddle both legs of a turn.
            // Retain a possible departure from the hit disc or a miss in
            // the nominal contact pose. Neither certifies a miss. Keep
            // every unresolved ID until Land reports actual geometry.
            bool departing = walk.StraightFromRest && offset.LengthSquared() <= shot.Radius * shot.Radius &&
                Vector3.Dot(offset, walk.Heading) <= 0;
            double due = waveSeconds + delay;
            if (count == pending.Length || !departing && walk.Intersects(shot.Target, shot.Radius, due, due))
                return true;
            pending[count++] = flight.Id;
        }
        return false;
    }

    // AtPlayer damage tests the landing disc, never the tracer. Conservatively
    // reserve the entire escape segment for the lifetime of the warning.
    internal bool ThreatensWalk(Vector3 from, Vector3 to, float deadline)
    {
        for (int i = 0; i < _count; i++)
        {
            ref readonly var flight = ref _shots[i];
            var shot = flight.Shot;
            if (shot.Side == ShotSide.AtPlayer && !flight.Target.IsPet && flight.ArrivesAt <= deadline &&
                ArenaStrike.Intersects(from, to, shot.Target, shot.Radius))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Puts a shot in the air and publishes <c>ProjectileFired</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The flight is computed here, once.</b> <c>FlightTime</c> is the XZ distance over the
    /// speed (AR §18.4 — the height between a Spitter's muzzle and the ground it aims at is a
    /// rendering detail, and counting it would inflate every dodge window in the game). That number
    /// is what makes a shot dodgeable: the Spitter's 14 m at 12 m/s is 1.17 s against a blast radius
    /// of 1.6 m, so any movement at all clears it, which is GD §8.1's <em>"punishes standing
    /// still"</em> stated as arithmetic.
    /// </para>
    /// <para>
    /// <b>A shot fired from inside its own radius arrives on the next tick rather than instantly.</b>
    /// A zero distance is a zero flight time — never a division, because the speed is guarded
    /// positive at <see cref="Projectile"/>'s door — and a zero flight time is a shot that has
    /// already arrived by the time anything looks.
    /// </para>
    /// <para>
    /// <b>A refused shot is silent and costs nothing</b> (rule 7). At <see cref="Capacity"/> in
    /// flight this publishes nothing, returns <see cref="NoProjectile"/>, and the caller carries on:
    /// one lost bolt is better than an exception that ends the run, and a caller that wanted to know
    /// has the return value.
    /// </para>
    /// </remarks>
    /// <param name="shot">The shot, with every number it will ever have.</param>
    /// <param name="now">Simulated run time, in seconds — <c>RunState.Time</c>, never a wall clock.</param>
    /// <returns>Its id, or <see cref="NoProjectile"/> when the shot was refused.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="now"/> is not finite.</exception>
    public int Fire(in Projectile shot, float now) => Fire(shot, now, default);

    internal int FireAtQuarry(in Projectile shot, float now, ChallengeTarget target) =>
        Fire(shot, now, default, target: target);

    internal int FireRicochet(in Projectile shot, int hits, float now) =>
        Fire(shot, now, new RicochetChain(hits, RicochetShot.BounceReach));

    internal int FireWhirlwind(in Projectile shot, float now, float farMultiplier) =>
        Fire(shot, now, default, farMultiplier);

    private int Fire(in Projectile shot, float now, in RicochetChain chain, float? whirlwindFarMultiplier = null,
        ChallengeTarget target = default)
    {
        RequireFinite(now);

        if (_count >= Capacity)
        {
            return NoProjectile;
        }

        float flightTime = shot.FlightTime;

        int id = _nextId;
        _nextId = checked(id + 1);

        _shots[_count] = new InFlight(id, now, now + flightTime, shot, chain, whirlwindFarMultiplier, target);
        _count++;

        _events.Publish(new ProjectileFired(
            id,
            shot.SpecId,
            shot.SourceId,
            shot.Origin,
            shot.Target,
            flightTime,
            shot.IsVolley,
            shot.Radius,
            shot.IsCrit,
            chain.IsActive,
            chain.Index,
            shot.ShotOrigin));

        return id;
    }

    /// <summary>
    /// Lands every shot whose arrival has passed, oldest first, and tells the blackboard how many
    /// are left.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Landing one means: is anything the shot may hurt inside the radius, and if so, hurt it.</b>
    /// Which side that is comes off the shot itself (M5-01 rule 4) — the player for a Spitter's bolt,
    /// every living agent in the radius for the player's. The distance is XZ (AR §18.4), the
    /// comparison is inclusive, and <c>ProjectileImpacted</c> is published either way — the view has
    /// to stop existing whether or not the shot hit anything.
    /// </para>
    /// <para>
    /// <b>i-frames are not consulted here.</b> <c>PlayerCombat.ApplyDamage</c> owns that question
    /// and publishes a blocked <c>PlayerDamaged</c> either way, exactly as
    /// <c>ChaserBehaviour.EnterStrike</c> leaves it: a shot that arrives during a dodge is still a
    /// shot that arrived, and the dodge is what made it harmless rather than what made it miss.
    /// </para>
    /// <para>
    /// <b>The blackboard's <c>IncomingProjectiles</c> is written here and nowhere else</b> (rule 9).
    /// The field has existed since M1-08 saying "zero until M2-07 gives something the means to fire
    /// one", and this is that; it is CC §6.4's Bulwark trigger and M3's auto-cast reads it.
    /// <c>PlayerCombat</c> deliberately does not touch it, so there is one owner for one field, and
    /// the tick order is what makes the value this frame's rather than last frame's. As of M5-01 it
    /// counts <see cref="ShotSide.AtPlayer"/> shots only — see the line that writes it.
    /// </para>
    /// </remarks>
    /// <param name="now">Simulated run time, in seconds — <c>RunState.Time</c>.</param>
    /// <param name="playerPosition">
    /// Where the body last reported the player to be — <c>RunState.PlayerPosition</c>. Passed in
    /// rather than held, for the reason <c>PlayerCombat.ResolveConeHits</c> is handed the world each
    /// time it is asked about it: this class owns no view of where anything is.
    /// </param>
    /// <param name="player">Who a landing shot hurts, and who owns the blackboard it reports to.</param>
    /// <param name="enemies">
    /// Who an <see cref="ShotSide.AtEnemies"/> shot may reach. Passed in rather than held, for the
    /// reason <c>PlayerCombat.ResolveConeHits</c> is handed the world each time it is asked about it:
    /// this class owns no view of who is alive, and a retained reference would be one more thing to
    /// keep in step with a run's lifetime.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/> or <paramref name="enemies"/> is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="now"/> is not finite.</exception>
    public void Tick(float now, Vector3 playerPosition, PlayerCombat player, EnemySystem enemies)
    {
        if (player is null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (enemies is null)
        {
            throw new ArgumentNullException(nameof(enemies));
        }

        RequireFinite(now);

        // Bookkeeping first, callouts second — see _landing. Survivors compact to the front in fire
        // order, which is the order they were in, so nothing here can reorder what is left.
        int landingCount = 0;
        int write = 0;

        for (int read = 0; read < _count; read++)
        {
            InFlight flight = _shots[read];

            // Sweeps only read the frame's positions, so bookkeeping still precedes damage.
            if (flight.Shot.Side == ShotSide.AtEnemies
                && TryStop(flight, now, enemies, out Vector3 contact, out int contactId))
            {
                _landing[landingCount] = flight.LandingAt(contact, contactId);
                landingCount++;

                continue;
            }

            // Negated, so a shot whose arrival somehow is not a number lands rather than living
            // for ever: the guards above make that unreachable, and this is which way it fails if
            // one is ever removed.
            if (flight.ArrivesAt > now)
            {
                _shots[write] = flight.SweptUntil(now);
                write++;

                continue;
            }

            _landing[landingCount] = flight.LandingAt(flight.Shot.Target, NoContact);
            landingCount++;
        }

        _count = write;

        for (int i = 0; i < landingCount; i++)
        {
            Land(_landing[i], now, playerPosition, player, enemies);
        }

        // Every hit has dealt damage before binds inspect survivors and resolve pending facts.
        _binds?.Tick();

        // **The count is of <see cref="ShotSide.AtPlayer"/> shots rather than of every shot in the
        // air, and that is M5-01's one addition to this field.**
        // <c>CombatBlackboard.IncomingProjectiles</c> is CC §6.4's Bulwark trigger — "an enemy
        // projectile is inbound" — and a class whose basic attack is a bolt keeps its own in the air
        // almost continuously, so a raw census would hold that predicate true for the whole run and
        // auto-cast Bulwark off the player's own fire. The field's name always meant one side; until
        // a side existed there was no way for it to be wrong.
        //
        // A second walk rather than a counter threaded through the loop above, and the reason is the
        // same one that put this line after the landings: a <see cref="Fire"/> from inside an impact
        // handler has already appended to the store by now, and counting as we compacted would have
        // missed it. One pass over at most <see cref="Capacity"/> struct reads, once a frame.
        player.Blackboard.IncomingProjectiles = CountInbound();
    }

    /// <summary>
    /// Forgets every shot in flight, silently. For the end of a run only.
    /// </summary>
    /// <remarks>
    /// Publishes nothing, for <c>EnemySystem.Clear</c>'s reason at the same moment: the scope is
    /// going away and with it every subscriber an event could reach, so a farewell per shot would be
    /// noise. The ids go back to 1 with them, as <c>EnemyRegistry.Clear</c> does — a run is where
    /// "never reused" applies, and the next run gets a fresh object anyway.
    /// </remarks>
    public void Clear()
    {
        RetireWave();
        _nextId = FirstId;
    }

    internal void RetireWave()
    {
        _binds?.Clear();
        _count = 0;
    }

    /// <summary>Ends only ricochets at a stage boundary, retiring their views as misses.</summary>
    public void ClearRicochets() => Cancel(0);

    // Keep the landing batch intact when a friendly impact kills a boss mid-pass.
    internal void Cancel(int ownerId)
    {
        int count = _count;
        int write = 0;
        int cancelled = 0;
        for (int read = 0; read < count; read++)
        {
            InFlight flight = _shots[read];
            if (ownerId == 0 ? flight.Chain.IsActive :
                flight.Shot.Side == ShotSide.AtPlayer && flight.Shot.SourceId == ownerId)
            {
                _cancelled[cancelled++] = flight;
            }
            else
            {
                _shots[write++] = flight;
            }
        }

        _count = write;
        for (int i = 0; i < cancelled; i++)
        {
            InFlight flight = _cancelled[i];
            _events.Publish(new ProjectileImpacted(flight.Id, flight.PositionAt(flight.SweptTo), false));
        }
    }

    /// <summary>
    /// Resolves one arrival: the side's hit test, the damage, and the event that says it is over.
    /// </summary>
    /// <param name="now">
    /// This tick's clock, not the shot's own <c>ArrivesAt</c>. The two differ by at most a frame,
    /// and <c>Health</c> believes the last time it was told: handing it the earlier one would start
    /// the i-frames in the past and, worse, walk its clock backwards against the
    /// <c>PlayerCombat.Tick</c> that already ran at <paramref name="now"/> this frame.
    /// </param>
    private void Land(
        in InFlight flight,
        float now,
        Vector3 playerPosition,
        PlayerCombat player,
        EnemySystem enemies)
    {
        Projectile shot = flight.Shot;

        int damagedId = NoContact;
        bool hit = shot.Side == ShotSide.AtEnemies
            ? LandOnEnemies(flight, now, playerPosition, player, enemies, out damagedId)
            : LandOnQuarry(shot, now, playerPosition, player, flight.Target, enemies.PerceivedPets);

        if (shot.Side == ShotSide.AtPlayer && !flight.Target.IsPet)
            enemies.Arena?.Exits.ShotLanded(flight.Id, hit);

        // **One orb is one Kindling stack however many it caught, and a miss is nothing** (M6-07a
        // rule 5). `hit` is already "reached a living agent", which is the question CH §3.3 asks, and
        // the only thing that fires an AtEnemies shot is the player's weapon — so this is the
        // projectile half of the door ResolveConeHits is for a swing. After the damage, so the orb
        // that raised the ramp was not itself raised by it.
        if (hit && shot.Side == ShotSide.AtEnemies && shot.ShotOrigin == ShotOrigin.Ranger)
        {
            player.Kindling?.OnWeaponHitLanded();
        }

        RicochetChain chain = default;
        EnemyAgent bounceTarget = null;
        if (damagedId != NoContact && flight.Chain.HitsLeft > 1 && _count < Capacity)
        {
            chain = flight.Chain.AfterHit(damagedId);
            bounceTarget = PickRicochetTarget(enemies, flight.Impact, chain.Reach, NoContact, chain);
        }

        // The damage events have already run. Release the arriving view before the next leg rents one.
        _events.Publish(new ProjectileImpacted(flight.Id, flight.Impact, hit, bounceTarget != null));
        if (bounceTarget != null)
        {
            Fire(new Projectile(shot.SpecId, shot.SourceId, flight.Impact, bounceTarget.Position,
                shot.Speed, shot.Radius, shot.Damage, ShotSide.AtEnemies, shotOrigin: shot.ShotOrigin), now, chain);
        }
    }

    /// <summary>
    /// An <see cref="ShotSide.AtPlayer"/> arrival, unchanged since M2-07a: one distance test against
    /// where the body last reported the player, and the damage if it reached them.
    /// </summary>
    private static bool LandOnQuarry(
        in Projectile shot,
        float now,
        Vector3 playerPosition,
        PlayerCombat player,
        ChallengeTarget target,
        PetSystem pets)
    {
        if (target.IsPet && !target.TryPet(pets, out playerPosition))
        {
            return false;
        }
        float dx = playerPosition.X - shot.Target.X;
        float dz = playerPosition.Z - shot.Target.Z;

        bool hit = (dx * dx) + (dz * dz) <= shot.Radius * shot.Radius;

        if (hit && target.IsPet)
        {
            pets.ApplyDamage(target.PetId, shot.Damage, now, shot.SourceId);
        }
        else if (hit)
        {
            // The direct call ledger row 7 settles. Its result is deliberately not read: what the
            // damage did is PlayerCombat's to announce, and a shot that was blocked by i-frames is
            // still a shot that arrived.
            player.ApplyDamageFrom(shot.Damage, now, shot.Origin);
        }

        return hit;
    }

    /// <summary>
    /// An <see cref="ShotSide.AtEnemies"/> arrival: the body it touched, and every other living
    /// agent whose body is inside the radius of where it stopped, takes the shot's damage.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The two branches are not symmetrical, and the asymmetry is the mechanic.</b> A shot at the
    /// player tests one position, because there is one player; a shot at enemies walks the registry,
    /// because <b>a bolt is a small blast rather than a single-target hit</b> — the same bargain the
    /// Censer's arc makes, and what keeps one authored damage number honest: a weapon that could only
    /// ever reach the one enemy it was aimed at would have to be worth more per shot than the arc,
    /// and GD §6.2's time-to-kill is written against neither.
    /// </para>
    /// <para>
    /// <b>The dead are skipped rather than left to <c>ApplyDamage</c>.</b> That door already refuses a
    /// corpse, so the damage would be right either way — but the answer this method returns would
    /// not: a bolt that arrived on a body dissolving through its <c>CorpseTime</c> would report
    /// <c>Hit</c> true and nothing would have happened, which is a hit flash for a miss.
    /// </para>
    /// <para>
    /// <b><c>Hit</c> means "reached a living agent", not "took hit points off one".</b> A zero-damage
    /// bolt and one turned away by a Warden's shield both reached something, and both should look
    /// like an impact rather than like a bolt that sailed through — <c>EnemyDamaged</c> is where the
    /// question of what the damage did is already answered, by the one publisher entitled to answer
    /// it.
    /// </para>
    /// <para>
    /// <b>The span is taken once and stays valid across every landing inside it.</b> Damage can kill,
    /// a kill can detonate a Bloater, and a detonation can kill more — none of which removes anything
    /// from the registry, because a corpse is retired by <c>EnemySystem.Tick</c>'s own sweep
    /// <c>CorpseTime</c> later. That is the same argument the behaviour pass rests on, and it is why
    /// an agent this walk has already passed cannot be resurrected behind it or an index invalidated
    /// under it. Nothing here allocates: a span, a struct result per agent, and no buffer at all —
    /// the walk is bounded by the enemy capacity and needs no dedupe, since the registry holds each
    /// agent once.
    /// </para>
    /// </remarks>
    private bool LandOnEnemies(
        in InFlight flight,
        float now,
        Vector3 playerPosition,
        PlayerCombat player,
        EnemySystem enemies,
        out int damagedId)
    {
        Projectile shot = flight.Shot;
        Vector3 impact = flight.Impact;
        Vector3 towardSource = shot.Origin - shot.Target;
        int contactId = flight.ContactId;
        damagedId = NoContact;
        if (contactId == CoverContact)
        {
            return false;
        }

        if (flight.WhirlwindFarMultiplier is float farMultiplier)
        {
            // The ray has no target at launch. Use the first body's distance from the ring origin
            // and the Eagle Eye bonus captured when the arrow left.
            if (!enemies.Registry.TryGet(contactId, out EnemyAgent target) || !target.IsAlive)
            {
                return false;
            }

            Vector3 delta = target.Position - shot.Origin;
            float far = EagleEye.FarDistance;
            float multiplier = ((delta.X * delta.X) + (delta.Z * delta.Z)) > far * far ? farMultiplier : 1f;
            float damage = PlayerCombat.ShotDamage(shot.Damage * multiplier);
            if (enemies.ApplyHeroDamage(target.Id, damage, now, player, playerPosition, towardSource).Applied > 0f
                && shot.ShotOrigin == ShotOrigin.Ranger)
            {
                player.HitAndRun.OnHit(now);
            }

            return true;
        }

        ReadOnlySpan<EnemyAgent> agents = enemies.Registry.Alive;

        bool hit = false;

        if (shot.Bind != null || flight.Chain.IsActive || shot.ShotOrigin == ShotOrigin.Crossfire)
        {
            // Binding, ricochet and Crossfire arrows stop on one body.
            EnemyAgent target = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < agents.Length; i++)
            {
                EnemyAgent agent = agents[i];
                Vector3 delta = agent.Position - impact;
                float distance = delta.X * delta.X + delta.Z * delta.Z;
                float reach = shot.Radius + agent.Spec.BodyRadius;
                if (!agent.IsAlive || flight.Chain.HasHit(agent.Id)
                    || (agent.Id != contactId && !(distance <= reach * reach)))
                {
                    continue;
                }

                if (agent.Id == contactId)
                {
                    target = agent;
                    break;
                }

                if ((target == null || distance < best || (distance == best && agent.Id < target.Id))
                    && (!flight.Chain.IsActive || !TraceCoverBetween(impact, agent.Position).HasValue))
                {
                    target = agent;
                    best = distance;
                }
            }

            if (target == null)
            {
                return false;
            }

            if (enemies.ApplyHeroDamage(target.Id, shot.Damage, now, player, playerPosition, towardSource).Applied > 0f)
            {
                if (shot.ShotOrigin == ShotOrigin.Ranger)
                {
                    player.HitAndRun.OnHit(now);
                }

                if (flight.Chain.IsActive)
                {
                    damagedId = target.Id;
                }
            }

            if (shot.Bind != null)
            {
                _binds?.Hit(target.Id, shot.Bind);
            }

            return true;
        }

        for (int i = 0; i < agents.Length; i++)
        {
            EnemyAgent agent = agents[i];

            // Registered is not breathing: the span carries corpses on purpose, and a bolt does not
            // land on one. See the remarks.
            if (!agent.IsAlive)
            {
                continue;
            }

            Vector3 position = agent.Position;

            float dx = position.X - impact.X;
            float dz = position.Z - impact.Z;
            float reach = shot.Radius + agent.Spec.BodyRadius;

            // The touched body is caught by id rather than re-measured, so float error at its edge
            // can never turn a contact into a miss. Everyone else: XZ (AR §18.4), inclusive, to the
            // body's edge, spelled as the negated `<=` so a distance that is not a number skips.
            if (agent.Id != contactId && !((dx * dx) + (dz * dz) <= reach * reach))
            {
                continue;
            }

            hit = true;

            // The player is who a resulting blast would catch, for the reason PlayerCombat passes
            // `this` to the same door: a bolt that kills a Bloater is a bolt that set one off, and
            // whether that reaches the player is PlayerCombat.ApplyDamage's question rather than
            // this method's. Only applied damage refreshes Hit and Run.
            if (enemies.ApplyHeroDamage(agent.Id, shot.Damage, now, player, playerPosition, towardSource).Applied > 0f
                && shot.ShotOrigin == ShotOrigin.Ranger)
            {
                player.HitAndRun.OnHit(now);
            }
        }

        return hit;
    }

    internal EnemyAgent PickRicochetTarget(EnemySystem enemies, Vector3 origin, float range, int preferredId,
        bool fromShade = false) =>
        PickRicochetTarget(enemies, origin, range, preferredId, default, fromShade);

    private EnemyAgent PickRicochetTarget(EnemySystem enemies, Vector3 origin, float range, int preferredId,
        in RicochetChain chain, bool fromShade = false)
    {
        // The blackboard's cover flag is measured from the player. When a trace is available,
        // an offset shade or ricochet leg can check its own line instead.
        bool usePlayerCover = (!fromShade && !chain.IsActive) || TraceCover == null;
        EnemyAgent nearest = null;
        float best = range * range;
        ReadOnlySpan<EnemyAgent> agents = enemies.Registry.Alive;
        for (int i = 0; i < agents.Length; i++)
        {
            EnemyAgent agent = agents[i];
            Vector3 delta = agent.Position - origin;
            float distance = delta.X * delta.X + delta.Z * delta.Z;
            bool preferred = agent.Id == preferredId;
            if (!agent.IsAlive || (fromShade && agent.IsHidden) || chain.HasHit(agent.Id) || !(distance <= range * range)
                || (usePlayerCover && agent.Blackboard.IsBehindCover)
                || (!preferred && nearest != null && (distance > best || (distance == best && agent.Id > nearest.Id)))
                || TraceCoverBetween(origin, agent.Position).HasValue)
            {
                continue;
            }

            if (preferred)
            {
                return agent;
            }

            nearest = agent;
            best = distance;
        }

        return nearest;
    }

    internal bool HasClearShadeShot(Vector3 origin, EnemyAgent target) =>
        TraceCover == null ? !target.Blackboard.IsBehindCover : !TraceCoverBetween(origin, target.Position).HasValue;

    private Vector3? TraceCoverBetween(Vector3 from, Vector3 to) => TraceCover?.Invoke(from, to);

    private bool TryStop(in InFlight flight, float now, EnemySystem enemies, out Vector3 contact, out int contactId)
    {
        bool touchedBody = TryContact(flight, now, enemies, out contact, out contactId);
        if (flight.Chain.IsActive || flight.WhirlwindFarMultiplier.HasValue)
        {
            Vector3 start = flight.PositionAt(flight.SweptTo);
            Vector3 end = touchedBody ? contact : flight.PositionAt(MathF.Min(now, flight.ArrivesAt));
            if (TraceCoverBetween(start, end) is Vector3 cover)
            {
                contact = cover;
                contactId = CoverContact;
                return true;
            }
        }

        return touchedBody;
    }

    /// <summary>
    /// Whether <paramref name="flight"/> touched a living body on its path from
    /// <see cref="InFlight.SweptTo"/> to this tick, and if so the first body and the point.
    /// </summary>
    /// <remarks>
    /// Relative motion on XZ: each agent is walked back along its reported velocity to where it
    /// stood at both ends of the stretch, so a frog hopping across the arrow's line inside one
    /// frame is still met. The earliest first touch along the stretch wins. No allocation.
    /// </remarks>
    private static bool TryContact(
        in InFlight flight,
        float now,
        EnemySystem enemies,
        out Vector3 contact,
        out int contactId)
    {
        float from = flight.SweptTo;
        float to = MathF.Min(now, flight.ArrivesAt);

        Vector3 start = flight.PositionAt(from);
        Vector3 end = flight.PositionAt(to);

        ReadOnlySpan<EnemyAgent> agents = enemies.Registry.Alive;

        float first = float.PositiveInfinity;
        contactId = NoContact;

        for (int i = 0; i < agents.Length; i++)
        {
            EnemyAgent agent = agents[i];

            if (!agent.IsAlive || flight.Chain.HasHit(agent.Id))
            {
                continue;
            }

            Vector3 bodyAtStart = agent.Position - (agent.Velocity * (now - from));
            Vector3 bodyAtEnd = agent.Position - (agent.Velocity * (now - to));
            // The body alone: the shot is a line, and its radius is the blast where it stops — a
            // contact reach that included it would set an orb off on the first body it came near.
            if (FirstTouch(start - bodyAtStart, end - bodyAtEnd, agent.Spec.BodyRadius, out float along)
                && (along < first || (flight.Chain.IsActive && along == first && agent.Id < contactId)))
            {
                first = along;
                contactId = agent.Id;
            }
        }

        if (contactId == NoContact)
        {
            contact = default;

            return false;
        }

        contact = start + ((end - start) * first);

        return true;
    }

    /// <summary>
    /// Where along <paramref name="from"/> → <paramref name="to"/>, in <c>[0, 1]</c>, a point moving
    /// from one to the other first comes within <paramref name="reach"/> of the origin, on XZ.
    /// </summary>
    /// <remarks>
    /// The smaller root of <c>|from + s·d|² = reach²</c>. Inside already is 0; moving away, or a
    /// line that never comes close enough, is no touch. Every comparison answers no for NaN.
    /// </remarks>
    private static bool FirstTouch(Vector3 from, Vector3 to, float reach, out float along)
    {
        along = 0f;

        float dx = to.X - from.X;
        float dz = to.Z - from.Z;

        float c = (from.X * from.X) + (from.Z * from.Z) - (reach * reach);

        if (c <= 0f)
        {
            return true;
        }

        float a = (dx * dx) + (dz * dz);
        float halfB = (from.X * dx) + (from.Z * dz);

        if (!(a > 0f) || !(halfB < 0f))
        {
            return false;
        }

        float discriminant = (halfB * halfB) - (a * c);

        if (!(discriminant >= 0f))
        {
            return false;
        }

        along = (-halfB - MathF.Sqrt(discriminant)) / a;

        return along <= 1f;
    }

    /// <summary>
    /// How many shots in the air were fired at the player. What
    /// <c>CombatBlackboard.IncomingProjectiles</c> means — see <see cref="Tick"/>.
    /// </summary>
    private int CountInbound()
    {
        int inbound = 0;

        for (int i = 0; i < _count; i++)
        {
            if (_shots[i].Shot.Side == ShotSide.AtPlayer)
            {
                inbound++;
            }
        }

        return inbound;
    }

    /// <remarks>
    /// A non-finite clock is the one input that makes a shot immortal: an arrival computed from NaN
    /// is never at or before any <c>now</c>, so the slot is held for the rest of the run and nothing
    /// reports it.
    /// </remarks>
    private static void RequireFinite(float now)
    {
        if (float.IsNaN(now) || float.IsInfinity(now))
        {
            throw new ArgumentOutOfRangeException(
                nameof(now),
                now,
                "now must be finite. It is RunState.Time, which is a sum of clamped frame times, "
                    + "so a non-finite one is a mis-wired clock rather than a long session.");
        }
    }

    private struct RicochetChain
    {
        private int _first;
        private int _second;
        private int _third;
        private int _fourth;
        private int _fifth;

        public RicochetChain(int hits, float reach) : this()
        {
            HitsLeft = hits;
            Reach = reach;
        }

        public int HitsLeft { get; private set; }
        public float Reach { get; }
        public int Index { get; private set; }
        public bool IsActive => HitsLeft > 0;

        public bool HasHit(int id) =>
            id == _first || id == _second || id == _third || id == _fourth || id == _fifth;

        public readonly RicochetChain AfterHit(int id)
        {
            RicochetChain next = this;
            switch (Index)
            {
                case 0:
                    next._first = id;
                    break;
                case 1:
                    next._second = id;
                    break;
                case 2:
                    next._third = id;
                    break;
                case 3:
                    next._fourth = id;
                    break;
                case 4:
                    next._fifth = id;
                    break;
            }

            next.Index++;
            next.HitsLeft--;
            return next;
        }
    }

    /// <summary>One shot and the things the store knows about it that the shot does not.</summary>
    private readonly struct InFlight
    {
        public InFlight(int id, float firedAt, float arrivesAt, in Projectile shot, in RicochetChain chain,
            float? whirlwindFarMultiplier, ChallengeTarget target)
            : this(id, firedAt, arrivesAt, firedAt, shot, shot.Target, NoContact, chain, whirlwindFarMultiplier, target)
        {
        }

        private InFlight(
            int id,
            float firedAt,
            float arrivesAt,
            float sweptTo,
            in Projectile shot,
            Vector3 impact,
            int contactId,
            in RicochetChain chain,
            float? whirlwindFarMultiplier,
            ChallengeTarget target)
        {
            Target = target;
            Id = id;
            FiredAt = firedAt;
            ArrivesAt = arrivesAt;
            SweptTo = sweptTo;
            Shot = shot;
            Impact = impact;
            ContactId = contactId;
            Chain = chain;
            WhirlwindFarMultiplier = whirlwindFarMultiplier;
        }

        /// <summary>When it left, in simulated run seconds.</summary>
        public float FiredAt { get; }

        /// <summary>How far along its flight contact has already been tested, in run seconds.</summary>
        public ChallengeTarget Target { get; }
        public float SweptTo { get; }

        public float? WhirlwindFarMultiplier { get; }

        /// <summary>Where it stops: the edge of the body it touched, or <see cref="Projectile.Target"/>.</summary>
        public Vector3 Impact { get; }

        /// <summary>The agent it touched on the way, or <see cref="NoContact"/>.</summary>
        public int ContactId { get; }

        /// <summary>Where the shot is on its straight XZ line at <paramref name="time"/>.</summary>
        public Vector3 PositionAt(float time)
        {
            float flightTime = ArrivesAt - FiredAt;

            if (!(flightTime > 0f))
            {
                return Shot.Target;
            }

            float t = Math.Clamp((time - FiredAt) / flightTime, 0f, 1f);

            return Vector3.Lerp(Shot.Origin, Shot.Target, t);
        }

        /// <summary>This shot, tested for contact up to <paramref name="time"/>.</summary>
        public InFlight SweptUntil(float time) =>
            new(Id, FiredAt, ArrivesAt, time, Shot, Impact, ContactId, Chain, WhirlwindFarMultiplier, Target);

        /// <summary>This shot, stopping at <paramref name="impact"/>.</summary>
        public InFlight LandingAt(Vector3 impact, int contactId) =>
            new(Id, FiredAt, ArrivesAt, SweptTo, Shot, impact, contactId, Chain, WhirlwindFarMultiplier, Target);

        /// <summary>The run-stable id, issued from 1 and never reused within a run.</summary>
        public int Id { get; }

        /// <summary>
        /// When it arrives, in simulated run seconds. Computed once at <see cref="Fire"/> and never
        /// revised — which is what "a point and a moment" means in practice.
        /// </summary>
        public float ArrivesAt { get; }

        public Projectile Shot { get; }
        public RicochetChain Chain { get; }
    }
}
