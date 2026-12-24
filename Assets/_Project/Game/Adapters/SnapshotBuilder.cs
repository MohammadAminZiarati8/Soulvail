using Soulvail.Core.Run;
using Soulvail.Game.Arena;
using Soulvail.Game.Views;
using UnityEngine;

namespace Soulvail.Game.Adapters;

/// <summary>
/// The senses. Once a frame it writes down everything core cannot know for itself — the stick,
/// where the body ended up, how much time passed — into the one <see cref="WorldSnapshot"/> the
/// run owns. See AR §4.2 and §4.3.
/// </summary>
/// <remarks>
/// <para>
/// It reports and never interprets. Every number here is a fact Unity is the authority on;
/// the moment one of them is derived from a rule rather than measured, that rule has escaped
/// core. The one transformation it does own is the mapping from stick axes to world axes,
/// because which way is "up" on screen is a camera question and the camera is Unity's.
/// </para>
/// <para>
/// Enemies arrive the same way as of M1-07, through <see cref="EnemyViews.CopyInto"/>: one
/// <c>EnemySense</c> per body standing in the scene, written after the player's fields so the
/// single <see cref="WorldSnapshot.Clear"/> that opens the frame is unambiguously this method's.
/// </para>
/// <para>
/// Pathfinding joins them in M1-19, and it is here rather than in <see cref="EnemyViews"/> because
/// of what it needs: a route is measured from an enemy <em>to the player</em>, and the census knows
/// only where its own bodies are. This class already holds both ends of that line.
/// </para>
/// <para>
/// The Wights arrive the same way as of M5-05a, through <see cref="MinionViews.CopyInto"/>, and
/// into the snapshot's <em>own</em> minion slots rather than the enemy ones — two registries both
/// numbering from 1 (M5-04a rule 4). <b><see cref="WriteSenses"/> is deliberately not extended to
/// them:</b> a route is measured to the player and a Wight is walking at an enemy, so a path
/// computed for one would be to the wrong place, costed per Wight per frame, and read by nothing.
/// The census writes the zero; nothing here runs the search.
/// </para>
/// </remarks>
public sealed class SnapshotBuilder
{
    /// <summary>
    /// The longest step core is ever handed, in seconds — 50 ms, or 20 fps.
    /// </summary>
    /// <remarks>
    /// A hitch, a scene load, a breakpoint or a phone waking from sleep can hand
    /// <c>Time.deltaTime</c> a third of a second, and an unclamped simulation would advance the
    /// player a metre and a half through whatever was in front of them in a single
    /// <c>CharacterController.Move</c>. Clamping makes the game briefly run in slow motion
    /// instead, which is the failure mode nobody notices. It is applied here rather than in core
    /// because the frame's length is an engine fact, and core is entitled to trust its snapshot.
    /// </remarks>
    public const float MaxDt = 1f / 20f;

    private readonly PlayerView _player;
    private readonly InputAdapter _input;
    private readonly EnemyViews _enemies;

    /// <summary>
    /// The Wights standing in the scene (M5-05a), asked the same two questions the enemies are.
    /// </summary>
    /// <remarks>
    /// A second census rather than more entries in the first, because the two id spaces are
    /// different and both count from 1: a Wight reported into an enemy slot would be a fact about a
    /// Husk. <c>WorldSnapshot</c> keeps them apart from the other side (M5-04a rule 4), and this is
    /// the writer that fills the second array.
    /// </remarks>
    private readonly MinionViews _minions;
    private readonly PetViews _pets;

    private readonly NavPathSense _paths;

    /// <summary>
    /// The colliders, asked which enemies have a pillar between them and the player (M2-11b).
    /// </summary>
    /// <remarks>
    /// Beside the path cache and for the same reason it is here rather than in
    /// <see cref="EnemyViews"/>: occlusion is measured from an enemy <em>to the player</em>, and the
    /// census knows only where its own bodies are.
    /// </remarks>
    private readonly LineOfSightSense _sight;
    private readonly System.Func<System.Numerics.Vector3, System.Numerics.Vector3, System.Numerics.Vector3?> _traceCover;
    private readonly System.Func<System.Numerics.Vector3, System.Numerics.Vector3, float, float?> _traceWaveCover;
    private readonly System.Func<System.Numerics.Vector3, System.Numerics.Vector3, float, bool> _approach;
    private readonly OpenGroundSense _openGround;

    /// <summary>
    /// The arenas, asked once a frame which room is standing and where its door and spawn points
    /// are.
    /// </summary>
    /// <remarks>
    /// The pool rather than a <c>Transform</c> dressed into the scene, which is what M2-10 had and
    /// what M2-11a replaces: a run has one room per stage now, so "where is the door" is a question
    /// about whichever arena is currently raised. Both answers are read every frame rather than
    /// remembered, for the price of one <c>transform.position</c> — the moment core remembered
    /// either, it would be holding a copy an arena swap could leave stale.
    /// </remarks>
    private readonly ArenaPool _arenas;

    /// <summary>
    /// Simulated seconds since the run's first frame — the sum of the clamped <c>Dt</c> this class
    /// hands core, which is the same number <c>RunState.Time</c> arrives at from the other side.
    /// </summary>
    /// <remarks>
    /// Kept here rather than read from <c>Time.time</c>, and it is the one clock in this file. The
    /// path cache measures its cadence against it, so it has to be the clock that stops when the
    /// game is paused and that advances in the same clamped steps a hitching frame gives core —
    /// otherwise a scene load would expire every cached route at once, on the frame least able to
    /// afford recomputing them.
    /// </remarks>
    private float _elapsed;

    /// <summary>
    /// The arena the last frame was sensed in, so that a swap can be noticed rather than announced.
    /// </summary>
    /// <remarks>
    /// What calls <see cref="LineOfSightSense.Clear"/> (M2-11b rule 8). Noticed here rather than
    /// subscribed to <c>StageArrived</c>, because this class already holds both the pool and the
    /// sense and because the thing that actually invalidates a cached answer is the <em>geometry</em>
    /// changing, which is exactly what this field compares. A run that never swaps rooms — a fixture,
    /// or a mode with one arena — never clears, which is correct.
    /// </remarks>
    private ArenaView _sensedArena;

    /// <param name="player">The body, asked where it is and what it was told to do.</param>
    /// <param name="input">The one reader of the Input System (M0-14).</param>
    /// <param name="enemies">
    /// Every enemy body in the scene, asked the same two questions (M1-07). Taken as a
    /// dependency rather than found, so the builder never searches a scene and the run's census
    /// has exactly one owner.
    /// </param>
    /// <param name="minions">
    /// Every Wight body in the scene (M5-05a). Null is a real answer on the terms a null
    /// <paramref name="arenas"/> is: a fixture with no minion census reports no Wights, which core
    /// reads as an empty army — the state every run in this build is in anyway, because nothing a
    /// player can start raises one until M5-07.
    /// </param>
    /// <param name="paths">
    /// The NavMesh, asked which way each enemy should walk (M1-19). A dependency like the rest, so
    /// a headless test can build a frame without one — see <see cref="Build"/>.
    /// </param>
    /// <param name="arenas">
    /// The run's arenas (M2-11a), asked which room is standing. Null is a real answer rather than a
    /// missing one, for the reason a null <paramref name="paths"/> is: a scene with no arena pool at
    /// all is a fixture, and core reads <c>HasGate</c> false and no spawn points — which parks its
    /// stage flow at the door it has not got and makes its director inert.
    /// </param>
    /// <param name="sight">
    /// The cover raycasts (M2-11b). Null is a real answer on the same terms as a null
    /// <paramref name="paths"/> — but it reads as <em>everyone can see</em> rather than as a zero,
    /// because the permissive default is the whole of M2-11b rule 3: a fixture with no sense wired
    /// gets the arena M2-07b shipped, not one where no Spitter ever fires.
    /// </param>
    /// <param name="openGround">The standing floor clear of cover; null in fixtures without this sense.</param>
    public SnapshotBuilder(
        PlayerView player,
        InputAdapter input,
        EnemyViews enemies,
        MinionViews minions,
        NavPathSense paths,
        ArenaPool arenas,
        LineOfSightSense sight,
        OpenGroundSense openGround, PetViews pets = null)
    {
        _approach = ClearApproach;
        _player = player;
        _input = input;
        _enemies = enemies;
        _minions = minions;
        _pets = pets;
        _paths = paths;
        _arenas = arenas;
        _sight = sight;
        _traceCover = sight is null ? null : sight.TraceCover;
        _traceWaveCover = sight is null ? null : sight.TraceWaveCover;
        _openGround = openGround;
    }

    /// <summary>
    /// Refills <paramref name="snapshot"/> in place for this frame.
    /// </summary>
    /// <param name="snapshot">The run's single snapshot instance. Cleared, then written.</param>
    /// <param name="dt">
    /// Seconds since the last frame, before clamping. The clamped value is what core receives and
    /// what the views must integrate with — read it back from <see cref="WorldSnapshot.Dt"/>
    /// rather than reusing this argument.
    /// </param>
    /// <remarks>
    /// No null guards and no allocations, for the same reason <c>RunSession.Tick</c> has neither:
    /// this runs 60 times a second against instances the run scope built once, so the only null
    /// possible is a mis-wired scope on the first frame — which fails immediately and
    /// unmissably — while a per-frame allocation would be a permanent drip into the GC.
    /// </remarks>
    public void Build(WorldSnapshot snapshot, float dt)
    {
        snapshot.Clear();

        snapshot.Dt = Mathf.Min(dt, MaxDt);

        _elapsed += snapshot.Dt;

        // Straight through, no rotation: the stick's X is world X and its Y is world Z. The M0
        // camera has yaw 0, so this is camera-relative by construction. When the camera can be
        // turned, the rotation goes *here* — core is handed a world-space stick and must never
        // learn that a camera exists.
        snapshot.MoveInput = _input.Move.ToNum();

        // Written down, not decided. Unity resolved the collision; this is where the body actually
        // ended up, which core records and never overrides.
        snapshot.PlayerPosition = _player.Position.ToNum();
        snapshot.PlayerVelocity = _player.Velocity.ToNum();
        snapshot.ClearApproach = _approach;
        snapshot.TraceCover = _traceCover;
        snapshot.TraceWaveCover = _traceWaveCover;

        // Reported every frame rather than once at composition, and the `!= null` is Unity's
        // lifetime check rather than C#'s: an arena destroyed mid-run is a null the operator catches
        // and a plain reference comparison does not. An arena with no door — or no arena at all —
        // says so, and core parks its stage flow rather than throwing (M2-10 rule 15).
        ArenaView arena = _arenas is null ? null : _arenas.Active;

        if (_openGround is not null)
        {
            _openGround.Sense(arena);
            snapshot.OpenGround = _openGround.Spots;
        }

        // A different room means different pillars, so every cached answer about the old ones is
        // worse than no answer at all (M2-11b rule 8). Compared rather than subscribed to, and
        // compared here rather than in WriteSenses so that it happens once a frame instead of once
        // an enemy. Unity's == on both sides: a destroyed arena is a live reference.
        if (arena != _sensedArena)
        {
            _sensedArena = arena;

            if (_sight is not null)
            {
                _sight.Clear();
            }
        }

        snapshot.HasEntry = arena != null && arena.HasEntry;
        if (snapshot.HasEntry)
        {
            snapshot.PlayerStart = arena.PlayerStart.ToNum();
        }

        snapshot.HasGate = arena != null && arena.HasGate;

        if (snapshot.HasGate)
        {
            snapshot.GatePosition = arena.GatePosition.ToNum();
        }

        // The standing arena's own list, by reference and converted once when it was raised. Core
        // reads it at one moment — the frame a stage enters its waves — and the director copies it
        // then, so nothing downstream is holding a buffer this class refills (M2-11a rule 6).
        if (_arenas is not null)
        {
            snapshot.SpawnPoints = _arenas.SpawnPoints;
        }

        // Last, and after the Clear above rather than owning one of its own: the enemies are the
        // only variable-length part of the frame, and the count they leave behind is what core
        // reads to know how many of the array's slots are this frame's (AR §4.2).
        _enemies.CopyInto(snapshot, arena == null ? default : arena.PlayBounds);

        // Between the enemies and the second pass, and both adjacencies are load-bearing (M5-05a
        // rule 4). *After* the enemies, because the enemy count is what LineOfSightSense's
        // per-frame budget is sized from and a Wight must not inflate it — the arithmetic that
        // decides how many raycasts a frame may afford is about the swarm, not about the army.
        // *Before* WriteSenses, because that method walks snapshot.EnemyCount and would otherwise
        // run against a count this line had not finished settling.
        //
        // Null for a fixture built without a census, on the terms the arena pool above is.
        if (_minions is not null)
        {
            _minions.CopyInto(snapshot);
        }

        _pets?.CopyInto(snapshot);

        WriteSenses(snapshot);
    }

    private bool ClearApproach(System.Numerics.Vector3 point, System.Numerics.Vector3 target, float radius)
    {
        if (_sensedArena == null || _sight == null)
            return false;
        Rect bounds = _sensedArena.PlayBounds;
        if (point.X - radius < bounds.xMin || point.X + radius > bounds.xMax ||
            point.Z - radius < bounds.yMin || point.Z + radius > bounds.yMax)
            return false;

        // The AR09 floor has one baked surface. Never silently snap the promised pad to a nearby tile.
        const int areas = UnityEngine.AI.NavMesh.AllAreas;
        return UnityEngine.AI.NavMesh.SamplePosition(point.ToUnity(), out var start, .12f, areas)
            && Mathf.Abs(start.position.x - point.X) < .001f && Mathf.Abs(start.position.z - point.Z) < .001f
            && UnityEngine.AI.NavMesh.SamplePosition(target.ToUnity(), out var end, .3f, areas)
            && !UnityEngine.AI.NavMesh.Raycast(start.position, end.position, out _, areas)
            && !_sight.TraceCover(point, target).HasValue && !_sight.TraceWaveCover(point, target, radius).HasValue;
    }

    /// <summary>
    /// Fills every enemy slot's two derived senses: which way the NavMesh says to walk, and whether
    /// anything is in the way of a shot.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A second pass over the slots <see cref="EnemyViews.CopyInto"/> has just written, rather than
    /// lines inside it, because the answers come from different places: the census knows where its
    /// bodies are, and only this class also knows where the player is. It reads the position back
    /// out of the slot instead of asking the view again, so both are measured from exactly the
    /// position core is about to be told about — the alternative would be a route and an occlusion
    /// computed from one place and a position reported from another.
    /// </para>
    /// <para>
    /// A null <c>NavPathSense</c> leaves the zero <c>CopyInto</c> already wrote, which core reads as
    /// "no path" and every behaviour answers with the straight line. That is not a convenience for
    /// tests: an arena whose NavMesh has not been baked should still be playable, and it was, for
    /// the whole of M1 before this.
    /// </para>
    /// <para>
    /// <b>Line of sight is written on every path through this method, including the null one</b>, and
    /// that is not symmetry with the line above — it is AR §18.2. <c>CopyInto</c> no longer writes
    /// the field at all (M2-11b), so this is the only assignment a reused slot gets, and a slot left
    /// unwritten would inherit an answer about an enemy that despawned two frames ago. The value
    /// when there is no sense is <see langword="true"/>, for the reason the constructor's parameter
    /// gives.
    /// </para>
    /// <para>
    /// Allocates nothing: a <c>ref</c> into the snapshot's array, struct conversions per enemy, and
    /// two cache lookups that only occasionally become a path search and a raycast.
    /// </para>
    /// </remarks>
    private void WriteSenses(WorldSnapshot snapshot)
    {
        Vector3 player = snapshot.PlayerPosition.ToUnity();

        for (int i = 0; i < snapshot.EnemyCount; i++)
        {
            ref EnemySense sense = ref snapshot.Enemies[i];

            Vector3 self = sense.Position.ToUnity();

            if (_paths is not null)
            {
                sense.PathDirectionToPlayer = _paths
                    .DirectionFor(sense.Id, self, player, _elapsed)
                    .ToNum();
            }

            // The population is this frame's own census rather than the previous frame's, which is
            // the one place this sense differs from the path cache: the count is settled by the
            // line above this method's call site, so the budget can be sized from it.
            sense.HasLineOfSight = _sight is null
                || _sight.HasLineOfSight(
                    sense.Id,
                    self,
                    player,
                    _elapsed,
                    snapshot.EnemyCount,
                    snapshot.Dt);
            sense.BehindCover = _sight is not null && !sense.HasLineOfSight;
        }
    }
}
