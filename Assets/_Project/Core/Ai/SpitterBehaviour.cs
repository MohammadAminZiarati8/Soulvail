using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Common;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Ai;

/// <summary>
/// Which part of its throw a spitter is in. GD §8.1's Spitter loop, and the shape every ranged
/// archetype after it reuses.
/// </summary>
/// <remarks>
/// The states are flat. <see cref="Release"/> behaves like <c>ChaserState.Strike</c>: it lasts
/// one tick for an ordinary Spitter. A bombardier enters Recover on the release tick. The shot leaves
/// on entry.
/// </remarks>
public enum SpitterState
{
    /// <summary>Spawned and unaware. Nothing moves; the player is too far away to have been noticed.</summary>
    Idle,

    /// <summary>
    /// Walking towards the standoff band, or backing out of it. One state rather than two, because
    /// it is one question — <em>am I at the range I fight from?</em> — asked from either side.
    /// </summary>
    Approach,

    /// <summary>Planted and telegraphing the throw.</summary>
    Aim,

    /// <summary>The shot leaves.</summary>
    Release,

    /// <summary>Rooted and reloading for <c>EnemySpec.RecoverTime</c> — the window the player closes in.</summary>
    Recover,

    /// <summary>A rushed slinger retreats before it can start another wind-up.</summary>
    Backoff,
}

/// <summary>
/// The second kind of mind in the arena: an enemy that stops at fourteen metres, stares, and throws.
/// Every decision is core's; the body only walks where an <see cref="EnemyMoveIntent"/> tells it to,
/// and the shot it fires is a point and a moment rather than a body (M2-07a). See AR §3, §9, §18.1
/// and GD §8.1, §9.1 rule 1.
/// </summary>
/// <remarks>
/// <para>
/// <b>The archetype is in the numbers it carries, and none of them is repeated here.</b> Aggro,
/// windup and recovery come off the spec; the standoff, the flight speed and the blast radius come
/// off <see cref="EnemySpec.Projectile"/>; the walk speed and the damage come off the agent's own
/// <c>Stat</c>s, which is what makes GD §12.3's depth curve and M7-02's affixes reach a thrown shot
/// without a second mechanism. The single constant below — <see cref="RetreatFraction"/> — is what is
/// left of the numbers that belong to the <em>behaviour</em> rather than to any archetype, and it is
/// argued where it is declared.
/// </para>
/// <para>
/// <b>It reads perception and writes working memory, and never the other way round.</b> Everything
/// it knows arrives on <see cref="EnemyBlackboard"/>'s perception half, filled by
/// <c>EnemySystem.Ingest</c> earlier in the same tick; the only field it writes is
/// <see cref="EnemyBlackboard.StateTimer"/>. That is AR §9's discipline, and it is what lets a test
/// put the player at 9.79 m without building a world to get him there.
/// </para>
/// <para>
/// <b>Why the per-tick dependencies are parked in fields.</b> <see cref="StateMachine{TState}"/>
/// hands its tick handlers an <c>Action&lt;float&gt;</c> — <c>dt</c> and nothing else — so the
/// context is unpacked on the way into <see cref="Tick"/> and read by the handlers. Capturing it in
/// closures instead would allocate one per tick per enemy, which at a wave of Spitters is exactly the
/// per-frame garbage AR §14 bans. They are cleared on the way out so that a handler reached from
/// anywhere else cannot read a stale player (<see cref="EnemyTickContext"/>).
/// </para>
/// <para>
/// <b>One instance per agent, built once and reset</b> — <c>ChaserBehaviour</c>'s bargain, and the
/// one <c>EnemyAgent.Initialise</c> keeps when a recycled agent comes back as the same archetype.
/// </para>
/// </remarks>
public sealed class SpitterBehaviour : IEnemyBehaviour
{
    /// <summary>
    /// How far inside the standoff range the player must get before it backs away, as a fraction of
    /// <see cref="ProjectileSpec.StandoffRange"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Deliberately less than one, and the gap between the two is the mechanic. At exactly the
    /// standoff it would oscillate on the first centimetre of drift — a step in, a step out, for
    /// ever — which is the same argument <c>ChaserBehaviour.WindupCancelReachMultiplier</c> makes on
    /// the other side of a distance.
    /// </para>
    /// <para>
    /// <b>0.7 is chosen against the Censer rather than picked.</b> 14 × 0.7 is 9.8 m: just outside
    /// the Oathbound's 8 m weapon range and just inside its 12 m acquire range, so a Spitter the
    /// player has targeted still has to be <em>chased</em>, and one standing at full standoff cannot
    /// be auto-acquired at all. That is the pressure the archetype exists to apply (GD §8.1).
    /// </para>
    /// </remarks>
    public const float RetreatFraction = 0.7f;

    private readonly EnemyAgent _agent;
    private readonly StateMachine<SpitterState> _machine;

    /// <summary>Simulated run time as of the tick in progress. See the class remarks.</summary>
    private float _now;

    // Core spawn data carries no rotation. The default forward is +Z.
    private Vector2 _facing = Vector2.UnitY;

    private PlayerCombat _player;
    private PetSystem _pets;
    private ChallengeTarget _attack;
    private Vector3 _aimPoint;
    private Vector2 _aimDirection;
    private Vector2 _aimVelocity;
    private IIntentSink _intents;
    private IDomainEvents _events;
    private ProjectileSystem _projectiles;

    /// <param name="agent">The enemy this drives. Its spec supplies every number; its blackboard, every fact.</param>
    /// <exception cref="ArgumentNullException"><paramref name="agent"/> is null.</exception>
    /// <remarks>
    /// Guarded for <c>ChaserBehaviour</c>'s reason: <c>EnemyAgent</c> is the only caller and passes
    /// <c>this</c>, but the type is public and reachable from <c>Soulvail.Tests.Core</c>. The agent's
    /// spec is <em>not</em> checked for a <see cref="ProjectileSpec"/> here, because the spec can
    /// change under a recycled agent — what guarantees one is <see cref="EnemySpec"/>'s own
    /// constructor, which refuses a Spitter that carries no projectile block (M2-06 rule 3).
    /// </remarks>
    public SpitterBehaviour(EnemyAgent agent)
    {
        _agent = agent ?? throw new ArgumentNullException(nameof(agent));

        _machine = new StateMachine<SpitterState>(SpitterState.Idle);

        _machine.OnTick(SpitterState.Idle, TickIdle);

        _machine.OnTick(SpitterState.Approach, TickApproach);
        _machine.OnTick(SpitterState.Backoff, TickBackoff);

        _machine.OnEnter(SpitterState.Aim, EnterAim);
        _machine.OnTick(SpitterState.Aim, TickAim);

        _machine.OnEnter(SpitterState.Release, EnterRelease);
        _machine.OnTick(SpitterState.Release, TickRelease);

        _machine.OnEnter(SpitterState.Recover, EnterRecover);
        _machine.OnTick(SpitterState.Recover, TickRecover);

        // Started here rather than on the first Tick, so Current is meaningful the moment the agent
        // exists and Reset never has to ask whether the machine has run yet.
        _machine.Start();
    }

    /// <summary>Which part of the loop this enemy is in.</summary>
    public SpitterState State => _machine.Current;
    internal bool AimedAtPet => _attack.IsPet;

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// Unguarded, unlike the constructor: this runs sixty times a second for every living Spitter,
    /// and everything a null here could mean was already refused when
    /// <see cref="EnemyTickContext"/> was built — once for the whole arena, which is the other half
    /// of why the context is a struct.
    /// </para>
    /// <para>
    /// Allocates nothing: the machine's <c>Tick</c> is allocation-free by construction, the handlers
    /// are delegates built once, and everything below is struct arithmetic over fields.
    /// </para>
    /// </remarks>
    public void Tick(in EnemyTickContext ctx)
    {
        _now = ctx.Now;
        _player = ctx.Player;
        _pets = ctx.Pets;
        _intents = ctx.Intents;
        _events = ctx.Events;
        _projectiles = ctx.Projectiles;

        try
        {
            _machine.Tick(ctx.Dt);
        }
        finally
        {
            // Cleared even if a handler threw, so a half-finished tick cannot leave this holding a
            // player, two ports and a sky that the next caller did not supply.
            _player = null;
            _pets = null;
            _intents = null;
            _events = null;
            _projectiles = null;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// What a recycled agent gets instead of a new behaviour (<c>EnemyAgent.Initialise</c>, rule 4).
    /// The transition runs the current state's exit handlers, which is correct and cheap — there are
    /// none — and is skipped outright when the machine is already idle.
    /// </remarks>
    public void Reset()
    {
        _attack = default;
        _machine.Transition(SpitterState.Idle);
        _facing = Vector2.UnitY;

        _agent.Blackboard.StateTimer = 0f;
    }

    /// <summary>Rule 5: notice the player and start closing.</summary>
    /// <remarks>
    /// The Chaser's rule and the Chaser's range, off the archetype rather than off a constant here:
    /// at 30 m an enemy noticing you is a spawner's concern rather than a stealth mechanic, and
    /// nothing about being a thrower changes that.
    /// </remarks>
    private void TickIdle(float dt)
    {
        Stand(_agent.Spec.Bombardier is null ? Vector2.Zero : _facing);

        if (_agent.ArenaOrdinal > 0 || _agent.Blackboard.DistanceToPlayer <= _agent.Spec.AggroRange)
        {
            _machine.Transition(SpitterState.Approach);
        }
    }

    /// <summary>Rule 6: a band, not a point — walk in, back out, or plant and aim.</summary>
    /// <remarks>
    /// <para>
    /// <b>It will not start a wind-up it cannot see through</b> (M2-11b rule 6). GD §7.2 makes cover
    /// block an enemy projectile, and the honest place to block it is <em>before</em> the telegraph
    /// rather than by deleting a bolt in flight — a ring that produced nothing is exactly what
    /// AR §18.4's "a telegraph is a promise" forbids. So a Spitter standing in its band with a
    /// pillar in the way plants, faces, and waits: the pillar is a shield the player has to be
    /// behind <em>before</em> the wind-up starts, which is what makes it a positioning decision
    /// instead of a reflex. The other half of the rule is in <see cref="TickAim"/>, which does not
    /// look at this at all.
    /// </para>
    /// <para>
    /// <b>Walking in follows the NavMesh path; walking out does not</b> (rule 11). A retreat is
    /// <c>−DirectionToPlayer</c> and nothing else, because negating a path direction points away from
    /// the <em>next waypoint</em> rather than away from the player, and would walk a Spitter into the
    /// pillar it was just routed around. The cost is that a retreating Spitter can back into geometry;
    /// the <c>CharacterController</c> slides it along, and GD §7.2 guarantees no dead ends. Named
    /// here rather than discovered in a playtest.
    /// </para>
    /// <para>
    /// It keeps facing the player while it backs off. The velocity is what retreats; the stare is
    /// what makes a Spitter kiting read as a Spitter kiting rather than as one that has lost
    /// interest — and it is the facing the next <see cref="SpitterState.Aim"/> starts from.
    /// </para>
    /// </remarks>
    private void TickApproach(float dt)
    {
        EnemyBlackboard blackboard = _agent.Blackboard;

        float standoff = _agent.Spec.Projectile.StandoffRange;
        float distance = blackboard.DistanceToPlayer;

        // The agent's stat, not the spec's float: depth scaling and M7-02's affixes live on the
        // stack behind it, so a stage-40 Spitter kites at the scaled speed (rule 12).
        float speed = _agent.MoveSpeed.Value;

        if (distance > standoff)
        {
            Vector2 inbound = blackboard.PathDirectionToPlayer != Vector2.Zero
                ? blackboard.PathDirectionToPlayer
                : blackboard.DirectionToPlayer;

            _facing = inbound;
            Emit(Ground(inbound, speed), inbound);

            return;
        }

        BombardierSpec bombardier = _agent.Spec.Bombardier;
        if (bombardier is not null)
        {
            TurnRear(bombardier, dt);
            if (blackboard.HasLineOfSight && MathF.Abs(RearError()) <= bombardier.StartConeDegrees)
            {
                if (_agent.Exits?.Allows(_agent) != false)
                    _machine.Transition(SpitterState.Aim);
            }

            return;
        }

        if (distance < standoff * RetreatFraction)
        {
            SlingerSpec slinger = _agent.Spec.Slinger;
            if (slinger is not null)
            {
                blackboard.StateTimer = 0f;
                _machine.Transition(SpitterState.Backoff);
                speed *= slinger.RetreatSpeedFraction;
            }

            Emit(Ground(-blackboard.DirectionToPlayer, speed), blackboard.DirectionToPlayer);

            return;
        }

        // Inside the band: plant, and let Aim's own tick do the staring. The intent goes out before
        // the transition for TickChase's reason — one instruction per tick, whatever else happens.
        Stand(blackboard.DirectionToPlayer);

        // Planted but not committed. The stand above has already gone out, so a Spitter waiting out
        // a pillar looks like a Spitter waiting — facing, not walking — rather than like one that
        // has lost interest. It does not retreat and it does not reposition: flanking is a mind this
        // archetype has not got, and GD §8.1 gives the repositioning to the player.
        if (!blackboard.HasLineOfSight)
        {
            return;
        }

        if (_agent.Exits?.Allows(_agent) != false)
            _machine.Transition(SpitterState.Aim);
    }

    private void TickBackoff(float dt)
    {
        EnemyBlackboard blackboard = _agent.Blackboard;
        SlingerSpec slinger = _agent.Spec.Slinger;
        if (blackboard.DistanceToPlayer >= _agent.Spec.Projectile.StandoffRange)
        {
            blackboard.StateTimer = 0f;
            Stand(blackboard.DirectionToPlayer);
            _machine.Transition(SpitterState.Approach);
            return;
        }

        blackboard.StateTimer += dt;
        if (blackboard.StateTimer >= slinger.RetreatTime)
        {
            if (blackboard.HasLineOfSight)
            {
                Stand(blackboard.DirectionToPlayer);
                if (_agent.Exits?.Allows(_agent) != false)
                    _machine.Transition(SpitterState.Aim);
                return;
            }
            blackboard.StateTimer = 0f;
        }

        float speed = _agent.MoveSpeed.Value * slinger.RetreatSpeedFraction;
        Emit(Ground(-blackboard.DirectionToPlayer, speed), blackboard.DirectionToPlayer);
    }

    /// <summary>Rule 7, the tell: announce the windup so the body can show it.</summary>
    /// <remarks>
    /// GD §9.1 rule 1 — every attack is telegraphed. The event carries the duration rather than
    /// leaving the view to look it up, and it is the same <c>EnemyTelegraph</c> a Husk publishes, so
    /// M1-12's swell already draws it with nothing added.
    /// </remarks>
    private void EnterAim()
    {
        EnemyBlackboard board = _agent.Blackboard;
        _attack = new ChallengeTarget(board);
        _aimPoint = board.PlayerPosition;
        _aimVelocity = board.PlayerVelocity;
        _aimDirection = board.DirectionToPlayer;
        _agent.Blackboard.StateTimer = 0f;

        _events.Publish(new EnemyTelegraph(_agent.Id, _agent.Spec.WindupTime));
    }

    /// <summary>Rule 7: stand through the windup. Bombardiers brace and check their rear cone at release.</summary>
    /// <remarks>
    /// <b>An ordinary Spitter aim never cancels, unlike the Chaser's windup.</b> A
    /// Spitter that abandoned its aim whenever the player moved would never fire, because moving is
    /// what the player does — the dodge window is the <em>flight</em>, not the telegraph (M2-07a
    /// rule 3). So there is no distance test here at all: it stands and faces for the whole windup,
    /// including while the player walks into melee range or out of aggro entirely.
    /// <para>
    /// <b>And no line-of-sight test either, which is the half of M2-11b rule 6 that looks wrong and
    /// is not.</b> A player who steps behind a pillar mid-wind-up is shot at anyway, and the bolt
    /// arrives where they were. An aim that could be broken by stepping behind something would be
    /// breakable by the same input the dodge already uses, and the archetype would never fire at a
    /// moving target. Cover is checked once, in <see cref="TickApproach"/>, before the promise is
    /// made.
    /// </para>
    /// </remarks>
    private void TickAim(float dt)
    {
        EnemyBlackboard blackboard = _agent.Blackboard;

        blackboard.StateTimer += dt;

        BombardierSpec bombardier = _agent.Spec.Bombardier;
        // Track the original body until release. A vanished pet leaves a shot at its last point.
        if (_attack.TryPosition(blackboard, _pets, out Vector3 position))
        {
            _aimPoint = position;
            _aimVelocity = _attack.IsPet ? Vector2.Zero
                : blackboard.QuarryIsAPet ? blackboard.HeroVelocity : blackboard.PlayerVelocity;
            Vector3 delta = position - blackboard.SelfPosition;
            var flat = new Vector2(delta.X, delta.Z);
            _aimDirection = flat.LengthSquared() > 0f ? Vector2.Normalize(flat) : Vector2.Zero;
        }
        Stand(bombardier is null ? _aimDirection : _facing);

        if (!(blackboard.StateTimer >= _agent.Spec.WindupTime))
        {
            return;
        }

        if (bombardier is not null && MathF.Abs(RearError(_aimDirection)) > bombardier.DropConeDegrees)
        {
            blackboard.StateTimer = 0f;
            _events.Publish(new EnemyAimDropped(_agent.Id));
            _machine.Transition(SpitterState.Approach);
            return;
        }

        _machine.Transition(SpitterState.Release);
    }

    /// <summary>Rule 8: the shot leaves.</summary>
    /// <remarks>
    /// <para>
    /// Fired on entry rather than on the release's own tick, so the bolt leaves on the tick the aim
    /// completed — the frame the player was watching — instead of one frame later. <c>Strike</c>'s
    /// shape, for <c>Strike</c>'s reason.
    /// </para>
    /// <para>
    /// The aim samples the quarry on release. Slingers lead that position by up to their configured
    /// limit. The damage is the agent's <c>ContactDamage</c> stat, so GD
    /// §12.3's d(n) is already in it; the speed and the radius are the archetype's projectile block.
    /// </para>
    /// <para>
    /// When <c>Fire</c> answers <c>NoProjectile</c>, the remaining lobs are skipped and the Spitter
    /// follows its normal recovery (M2-07a rule 7).
    /// </para>
    /// </remarks>
    private void EnterRelease()
    {
        EnemyBlackboard blackboard = _agent.Blackboard;

        blackboard.StateTimer = 0f;

        ProjectileSpec projectile = _agent.Spec.Projectile;

        Vector3 origin = blackboard.SelfPosition;
        SlingerSpec slinger = _agent.Spec.Slinger;
        Vector3 target = slinger is null
            ? _aimPoint
            : LeadPoint(origin, _aimPoint, _aimVelocity, projectile.Speed, slinger.MaxLead);
        Vector3 across = Across(target - origin, _aimDirection);
        int count = projectile.Count;
        float damage = _agent.CommitContact() ?? _agent.ContactDamage.Value;
        float impactGap = _agent.Spec.Bombardier?.ImpactGap ?? 0f;
        float secondLobFlight = 0f;

        // JG-21c: centre out, so a full sky drops the outside lobs first (rule 4). Lob i's offset in
        // spreads: odd counts 0, −1, +1, −2, +2; even counts −½, +½, −1½, +1½.
        for (int i = 0; i < count; i++)
        {
            float offset = (count & 1) == 1
                ? ((i + 1) / 2) * ((i & 1) == 1 ? -1f : 1f)
                : ((i / 2) + 0.5f) * ((i & 1) == 0 ? -1f : 1f);

            var shot = new Projectile(
                _agent.Spec.Id,
                _agent.Id,
                origin,
                target + (across * (offset * projectile.Spread)),
                projectile.Speed,
                projectile.Radius,
                damage,
                minimumFlight: secondLobFlight);

            if (_projectiles.FireAtQuarry(shot, _now, _attack) == ProjectileSystem.NoProjectile)
            {
                // Whatever is left is further out and will not fit either.
                break;
            }

            if (count == 2 && i == 0 && impactGap > 0f)
            {
                // Both offsets have equal flight distance. Give the second lob more time in
                // the air so both rings appear on release and count down to distinct impacts.
                secondLobFlight = shot.FlightTime + impactGap;
            }
        }

        if (_agent.Spec.Bombardier is not null)
        {
            _machine.Transition(SpitterState.Recover);
        }
    }

    /// <summary>Projects the quarry along its XZ velocity over the unled flight time, up to the lead limit.</summary>
    public static Vector3 LeadPoint(Vector3 self, Vector3 quarry, Vector2 velocity, float projectileSpeed, float maxLead)
    {
        if (velocity == Vector2.Zero)
        {
            return quarry;
        }

        var separation = new Vector2(quarry.X - self.X, quarry.Z - self.Z);
        Vector2 offset = velocity * (separation.Length() / projectileSpeed);
        float lead = offset.Length();
        if (lead > maxLead)
        {
            offset *= maxLead / lead;
        }

        return quarry + new Vector3(offset.X, 0f, offset.Y);
    }

    /// <summary>
    /// The unit XZ perpendicular to a throw along <paramref name="throwVector"/> — +X for a throw due
    /// north. Falls back to the perceived direction, then to +X, when the player stands on the agent.
    /// </summary>
    private static Vector3 Across(Vector3 throwVector, Vector2 directionToPlayer)
    {
        var flat = new Vector2(throwVector.X, throwVector.Z);

        if (!(flat.LengthSquared() > 0f))
        {
            flat = directionToPlayer;
        }

        if (!(flat.LengthSquared() > 0f))
        {
            return Vector3.UnitX;
        }

        flat = Vector2.Normalize(flat);

        return new Vector3(flat.Y, 0f, -flat.X);
    }

    /// <summary>Rule 8: one tick, then the reload.</summary>
    private void TickRelease(float dt)
    {
        Stand(_agent.Blackboard.DirectionToPlayer);

        _machine.Transition(SpitterState.Recover);
    }

    private void EnterRecover()
    {
        _agent.Blackboard.StateTimer = 0f;
    }

    /// <summary>Rule 9: rooted and reloading for as long as the archetype says.</summary>
    /// <remarks>
    /// It goes back to <see cref="SpitterState.Approach"/> rather than to <see cref="SpitterState.Idle"/>
    /// whatever the distance — <c>ChaserBehaviour.TickRecover</c>'s rule, and the same one: an enemy
    /// that has shot at you knows where you are, and re-deciding aggro after every throw would let a
    /// player walk 30 m and switch it off.
    /// </remarks>
    private void TickRecover(float dt)
    {
        EnemyBlackboard blackboard = _agent.Blackboard;

        blackboard.StateTimer += dt;

        BombardierSpec bombardier = _agent.Spec.Bombardier;
        if (bombardier is null)
        {
            Stand(blackboard.DirectionToPlayer);
        }
        else
        {
            TurnRear(bombardier, dt);
        }

        if (blackboard.StateTimer >= _agent.Spec.RecoverTime)
        {
            _machine.Transition(SpitterState.Approach);
        }
    }

    private void TurnRear(BombardierSpec bombardier, float dt)
    {
        Vector2 direction = _agent.Blackboard.DirectionToPlayer;
        if (direction != Vector2.Zero)
        {
            float error = RearError();
            float maxTurn = bombardier.TurnRateDegrees * dt;
            if (MathF.Abs(error) <= maxTurn)
            {
                _facing = -direction;
            }
            else
            {
                float turn = (error < 0f ? -maxTurn : maxTurn) * (MathF.PI / 180f);
                float sin = MathF.Sin(turn);
                float cos = MathF.Cos(turn);
                _facing = new Vector2((_facing.X * cos) - (_facing.Y * sin), (_facing.X * sin) + (_facing.Y * cos));
            }
        }

        Stand(_facing);
    }

    private float RearError() => RearError(_agent.Blackboard.DirectionToPlayer);

    private float RearError(Vector2 direction)
    {
        Vector2 target = -direction;
        if (target == Vector2.Zero)
        {
            return 0f;
        }

        float cross = (_facing.X * target.Y) - (_facing.Y * target.X);
        return MathF.Atan2(cross, Vector2.Dot(_facing, target)) * (180f / MathF.PI);
    }

    /// <summary>A ground-plane velocity: <paramref name="directionXZ"/> at <paramref name="speed"/>.</summary>
    private static Vector3 Ground(Vector2 directionXZ, float speed) =>
        new Vector3(directionXZ.X * speed, 0f, directionXZ.Y * speed);

    /// <summary>Emits a tick's worth of standing still, looking <paramref name="facingXZ"/>.</summary>
    private void Stand(Vector2 facingXZ) => Emit(Vector3.Zero, facingXZ);

    private void Emit(Vector3 velocity, Vector2 facingXZ)
    {
        _intents.EnemyMove(new EnemyMoveIntent(_agent.Id, velocity, facingXZ));
    }
}
