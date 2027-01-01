using System;
using System.Collections.Generic;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Authoring;
using Soulvail.Game.Pooling;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Views;

/// <summary>
/// The arena's population, on the Unity side: one <see cref="EnemyView"/> per enemy core says
/// exists, created and destroyed by the census events, and copied back into the snapshot every
/// frame. The other half of AR §4.3's loop for enemies — core decides <em>who</em>, this decides
/// nothing and reports <em>where</em>.
/// </summary>
/// <remarks>
/// <para>
/// It is a listener, not a spawner. Nothing here chooses that an enemy should exist: core's
/// <c>EnemySystem</c> does, and publishes <see cref="EnemySpawned"/> after the agent is in the
/// registry, so this can create the body knowing the id already resolves. The mirror holds on the
/// way out — <see cref="EnemyDespawned"/> arrives after the agent has left, so a body destroyed
/// here can never be one core still expects a position for.
/// </para>
/// <para>
/// <b>It rents and returns; it never creates or destroys.</b> A GameObject per spawn and a
/// <c>Destroy</c> per death was M1-07's accepted stopgap — exactly the per-wave garbage AR §14
/// bans — and M1-19 closed it: a <see cref="ViewPool{T}"/> holds every body for the length of the
/// run, and <see cref="EnemySpawned"/> and <see cref="EnemyDespawned"/> move them in and out of
/// service. Nothing allocates after the pool is warm, which is what lets an arena keep replacing
/// the dead for as long as the player survives.
/// </para>
/// <para>
/// <b>One pool per body, as of M7-05g.</b> An archetype whose look names a body of its own — the
/// Rootling is the first — rents from that body's pool; every other archetype rents from the shared
/// body's. Each pool is prewarmed when this is built, and a rental remembers the pool it came from, so
/// a body goes back where it was taken and a Rootling's never stands in for a Husk. The shape is
/// <see cref="ProjectileViews"/>'s from RS-02c, which pools a class's shot beside the default bolt.
/// </para>
/// <para>
/// Not a <see cref="MonoBehaviour"/>: it has no frame of its own and nothing in a scene should be
/// able to find it. It is registered in <c>RunScope</c> and disposed with the run, which is what
/// unsubscribes it — a listener that outlived its run would be handed the next run's ids.
/// </para>
/// </remarks>
public sealed class EnemyViews : IDisposable
{
    /// <summary>The shared body's pool — every archetype that names no body of its own.</summary>
    private readonly Canvas _bars;
    private readonly (Transform Bar, float Depth)[] _order;
    private readonly ViewPool<EnemyView> _sharedPool;

    /// <summary>
    /// Body prefab → its pool, the shared body's included, so a look naming the shared prefab lands
    /// in the same pool as one naming none.
    /// </summary>
    private readonly Dictionary<EnemyView, ViewPool<EnemyView>> _pools;

    /// <summary>
    /// Archetype id → tint and scale, so a rental knows what it is standing in for. Read once per
    /// spawn and never otherwise.
    /// </summary>
    private readonly EnemyLookBook _looks;

    /// <summary>
    /// Core's id → the body standing in for it and the pool it goes back to. The only index anything
    /// outside resolves through.
    /// </summary>
    private readonly Dictionary<int, Rental> _byId = new Dictionary<int, Rental>(ArenaRules.BodyLimit);

    /// <summary>
    /// Collider instance id → core's enemy id, for M1-12's overlap query.
    /// </summary>
    /// <remarks>
    /// Keyed by <c>GetInstanceID()</c> rather than by the <see cref="Collider"/> itself: Unity's
    /// <c>==</c> is overloaded to treat a destroyed object as null, but <c>Equals</c> and
    /// <c>GetHashCode</c> — which is what a dictionary uses — are not, so a destroyed collider
    /// would still hash to its old bucket. An int has no such second identity.
    /// </remarks>
    private readonly Dictionary<int, int> _idByColliderInstance = new Dictionary<int, int>(ArenaRules.BodyLimit);

    private readonly IDisposable _spawnedSubscription;
    private readonly IDisposable _despawnedSubscription;
    private readonly IDisposable _leavingSubscription;
    private readonly IDisposable _endedSubscription;
    private readonly IDisposable _retired, _died, _armor, _shield;
    public ArenaCues Cues { get; }
    private readonly ArenaAlpha.Survivors _survivors;
    private readonly RunSession _session;
    private readonly DomainEventHub _hub;
    private readonly int _coverMask = LayerMask.GetMask(ArenaView.CoverLayerName);
    private readonly BuriedKingLeapStats _kingLeap = new();

    // The admission warning (1 s) outlasts the departing actor (0.6 s).
    // Already warned replacements were counted alongside the living bodies.
    // Sum by prefab because several specs can share one physical model.
    private static Dictionary<EnemyView, (int Count, bool Elite)> ArenaDemand(
        ContentCatalog catalog, EnemyLookBook looks, EnemyView fallback)
    {
        var demand = new Dictionary<EnemyView, (int Count, bool Elite)>();
        void Add(ContentId id, int count, bool elite = false)
        {
            var body = looks.For(id).Body;
            if (body == null)
                body = fallback;
            demand.TryGetValue(body, out var prior);
            demand[body] = (Math.Min(ArenaRules.BodyLimit, prior.Count + count), prior.Elite || elite);
        }

        foreach (var row in catalog.Mode(ArenaSnapshot.Mode).Roster)
        {
            var spec = catalog.Enemy(row.SpecId);
            // ArenaComposer.Pressure admits one lunger and six split children.
            int limit = ArenaRules.Ranged(spec) ? ArenaRules.RangedLimit :
                ArenaRules.Support(spec) || spec.Behaviour == EnemyBehaviourKind.Lunger ? 1 :
                spec.Brood != null ? 6 / spec.Brood.Count : ArenaRules.BodyLimit;
            Add(spec.Id, limit, ArenaRules.CanPromote(spec));
            if (spec.Brood != null)
                Add(spec.Brood.Child, 6);
        }
        Add(catalog.Boss(new ContentId("boss.croaker")).EnemySpecId, 1);
        if (catalog.TryGetBoss(new ContentId("boss.duneclaw"), out var sand))
            Add(sand.EnemySpecId, 1);
        return demand;
    }

    private bool _warnedAboutCapacity;
    private bool _disposed;

    /// <param name="resolver">
    /// The run's container, handed to the pool so bodies are instantiated through it. That is what
    /// runs an <c>[Inject]</c> on an enemy component — <c>EnemyHitFeedback</c> takes the event hub
    /// that way — and a body created the plain way would silently never be injected.
    /// </param>
    /// <param name="prefab">
    /// The shared enemy body. Every archetype whose look names no body of its own wears it, tinted
    /// and scaled per spawn from <paramref name="looks"/> — GD §11.3's own plan, and what M2-06 chose
    /// over a prefab and a pool per archetype. A body of its own arrived with the Rootling's art
    /// (M7-05g) and is pooled beside this one.
    /// </param>
    /// <param name="parent">
    /// Where instances are parented, or null for the scene root. The pool's root, and a tidiness
    /// argument — nothing looks anything up through it.
    /// </param>
    /// <param name="hub">The run's event hub, subscribed to for the length of this object's life.</param>
    /// <param name="looks">
    /// What each archetype is drawn as (M2-06). Required rather than optional, for the reason
    /// <c>BootInstaller</c>'s enemy list is: a run composed without one would draw every archetype
    /// as the same grey capsule, which looks exactly like a look book that is simply wrong.
    /// </param>
    /// <param name="prewarm">
    /// Per-prefab count for Campaign and isolated fixtures.
    /// </param>
    /// <param name="atlas">Optional shared Arena sprites.</param>
    /// <param name="arenaCatalog">Arena runs size each prefab from the admitted roster and boss pair.</param>
    /// <param name="session">Arena simulation clock, including recovery and rest.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="resolver"/>, <paramref name="prefab"/>, <paramref name="hub"/> or
    /// <paramref name="looks"/> is null. <paramref name="parent"/> may be null; the others are the
    /// run being mis-wired.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="prewarm"/> is negative.</exception>
    public EnemyViews(
        IObjectResolver resolver,
        EnemyView prefab,
        Transform parent,
        DomainEventHub hub,
        EnemyLookBook looks,
        int prewarm = 0,
        ContentCatalog arenaCatalog = null, ArenaHudAtlas atlas = null, RunSession session = null)
    {
        if (hub is null)
        {
            throw new ArgumentNullException(nameof(hub));
        }

        _looks = looks ?? throw new ArgumentNullException(nameof(looks));
        _hub = hub;

        // The pool makes the same three checks this constructor used to, and in the same way — a
        // destroyed prefab is a live reference that only compares equal to null through Unity's
        // operator, and a destroyed parent is normalised to the scene root.
        if (arenaCatalog != null && atlas)
        {
            _bars = new GameObject("Enemy bars", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            _bars.renderMode = RenderMode.WorldSpace;
            _order = new (Transform, float)[ArenaRules.BodyLimit];
            _bars.transform.SetParent(parent, false);
        }
        var demand = arenaCatalog == null ? null : ArenaDemand(arenaCatalog, looks, prefab);
        if (demand != null && session != null)
        {
            _session = session;
            Cues = new ArenaCues(session);
            _retired = hub.Subscribe<ArenaWorldRetired>(_ => Cues.Clear());
            _armor = hub.Subscribe<ArenaEnemyRuntime.ArmorHit>(Cues.OnArmorHit);
            _shield = hub.Subscribe<ArenaEnemyRuntime.ShieldBroken>(hit =>
            {
                if (TryGet(hit.Id, out var view))
                    Cues.Shatter(hit, view);
            });
            _died = hub.Subscribe<EnemyDied>(e =>
            {
                if (TryGet(e.Id, out var view) && view)
                {
                    if (_session.State?.DeathWarningCount > 0)
                        view.ReleaseWalkSpace();
                    Cues.DetachBreak(view);
                }
                Cues.Release(e.Id);
            });
            _survivors = new ArenaAlpha.Survivors(parent);
            foreach (var body in demand.Keys)
                _survivors.Prepare(body);
            _leavingSubscription = hub.Subscribe<ArenaSurvivorLeaving>(e =>
            {
                if (TryGet(e.Id, out var view) && view)
                    _survivors.Capture(view, session.ArenaElapsedSeconds);
            });
            _endedSubscription = hub.Subscribe<RunEnded>(_ =>
            {
                Cues.Clear();
                _survivors.Clear();
            });
        }
        ViewPool<EnemyView> Pool(EnemyView body)
        {
            if (demand == null)
                return new ViewPool<EnemyView>(resolver, body, parent, prewarm);
            demand.TryGetValue(body, out var layout);
            bool lowShell = body == looks.For(new ContentId("enemy.scorpion")).Body;
            bool armorRig = lowShell || body == looks.For(new ContentId("enemy.frog")).Body ||
                body == looks.For(new ContentId("enemy.bullfrog")).Body;
            return new ViewPool<EnemyView>(resolver, body, parent, layout.Count,
                view =>
                {
                    if (armorRig)
                        view.PrepareArmor(lowShell);
                    if (layout.Elite)
                        view.HealthBar?.PrepareElite();
                    if (_bars)
                        view.HealthBar?.Share(_bars, atlas);
                });
        }

        _sharedPool = Pool(prefab);

        _pools = new Dictionary<EnemyView, ViewPool<EnemyView>> { [prefab] = _sharedPool };

        // Every body a look names, built now rather than on its first spawn: a pool created on the
        // frame a wave of Rootlings lands would instantiate the whole wave on that frame (M7-05g
        // rule 2). A body equal to the shared prefab is already here.
        IReadOnlyList<EnemyView> bodies = looks.Bodies;

        for (int i = 0; i < bodies.Count; i++)
        {
            EnemyView body = bodies[i];

            if (body != null && !_pools.ContainsKey(body))
            {
                _pools.Add(body, Pool(body));
            }
        }

        // Subscribed in the constructor, which is what makes the ordering safe: RunTicker takes
        // SnapshotBuilder, SnapshotBuilder takes this, so this object exists and is listening
        // before RunTicker.Start can ask core to spawn anything. Subscribing later — from a Start
        // of its own — would drop the whole opening population on the floor.
        _spawnedSubscription = hub.Subscribe<EnemySpawned>(OnSpawned);
        _despawnedSubscription = hub.Subscribe<EnemyDespawned>(OnDespawned);
    }

    /// <summary>How many bodies are currently standing in the scene.</summary>
    public int Count => _byId.Count;

    /// <summary>The body standing in for <paramref name="id"/>, if there is one.</summary>
    public bool TryGet(int id, out EnemyView view)
    {
        if (_byId.TryGetValue(id, out Rental rental))
        {
            view = rental.View;
            return true;
        }

        view = null;
        return false;
    }

    public void ApplyMove(in EnemyMoveIntent move, float dt)
    {
        if (_byId.TryGetValue(move.Id, out Rental rental) && rental.View != null)
        {
            rental.View.Apply(move, dt);
            rental.Colossus?.Step(dt);
        }
    }

    /// <summary>
    /// How many bodies of <paramref name="body"/> are waiting in its pool; null means the shared
    /// body. Zero for a body no look named, which has no pool.
    /// </summary>
    public int PooledCountOf(EnemyView body)
    {
        // Unity's == rather than `is null`, and the shared pool for either kind of null.
        if (body == null)
        {
            return _sharedPool.CountInactive;
        }

        return _pools.TryGetValue(body, out ViewPool<EnemyView> pool) ? pool.CountInactive : 0;
    }

    /// <summary>
    /// Which enemy <paramref name="collider"/> belongs to, if it belongs to one at all.
    /// </summary>
    /// <remarks>
    /// The answer M1-12's cone-overlap query needs, without a <c>GetComponent</c> per collider per
    /// swing. It is an instance method on the object that already owns the census rather than a
    /// static on <see cref="EnemyView"/> as the M1-07 spec sketched: a static dictionary is
    /// mutable static state, which this project bans outright, and with domain reload disabled on
    /// Play it would carry one session's colliders into the next with nothing in the log.
    /// </remarks>
    public bool TryGetId(Collider collider, out int id)
    {
        if (collider == null)
        {
            id = EnemyView.Unbound;
            return false;
        }

        return _idByColliderInstance.TryGetValue(collider.GetInstanceID(), out id);
    }

    /// <summary>
    /// Writes one <see cref="EnemySense"/> per live body into <paramref name="snapshot"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="WorldSnapshot.Clear"/> is deliberately <em>not</em> called here — the builder
    /// owns the frame and clears once, and a second clear would erase the player fields it wrote
    /// before this ran.
    /// </para>
    /// <para>
    /// Every field this census is the authority on is assigned, including the zero written here.
    /// Slots are reused and <c>Clear</c> leaves their contents alone (AR §4.2), so a field left
    /// unwritten carries whatever the enemy that last occupied that slot put there — a stale sense
    /// belonging to somebody else. <c>PathDirectionToPlayer</c> is overwritten a moment later by
    /// <see cref="SnapshotBuilder"/>, which is the only place that knows where the player is; the
    /// zero written here is what a run without a baked NavMesh reports, and it has to be written
    /// rather than inherited for exactly the reason above.
    /// </para>
    /// <para>
    /// <b><c>HasLineOfSight</c> is not written here any more</b> (M2-11b). It used to be a hard
    /// <c>false</c>, which was honest while CC §3.1 still skipped the question and is a lie now that
    /// cover answers it: the census knows where its bodies are and nothing else, so whether a pillar
    /// stands between one of them and the player is not a fact it is entitled to state. The builder
    /// writes it for every slot on every path, which is what keeps the rule above true.
    /// </para>
    /// <para>
    /// Order is the dictionary's and that is safe: core's <c>Ingest</c> looks every entry up by
    /// id, and its second pass walks the registry rather than the snapshot, so nothing downstream
    /// can observe the order these were written in. Spawn order — which <em>does</em> decide the
    /// targeter's tie-break — is the registry's and is untouched by this.
    /// </para>
    /// </remarks>
    public void CopyInto(WorldSnapshot snapshot, Rect playBounds = default)
    {
        // The concrete dictionary's value enumerator is a struct, so this foreach allocates
        // nothing. Iterating through IEnumerable<Rental> would box it, every frame.
        foreach (Rental rental in _byId.Values)
        {
            EnemyView view = rental.View;

            if (snapshot.EnemyCount >= snapshot.EnemyCapacity)
            {
                WarnAboutCapacityOnce(snapshot.EnemyCapacity);
                return;
            }

            ref EnemySense sense = ref snapshot.AddEnemy();

            sense.Id = view.Id;
            sense.Position = view.Position.ToNum();
            sense.Velocity = view.Velocity.ToNum();
            sense.RemainingShove = view.RemainingShove;
            sense.KingLungeClearance = rental.KingController == null
                ? 0f
                : MeasureLungeClearance(rental.KingController, snapshot.PlayerPosition.ToUnity(), playBounds,
                    _kingLeap, _coverMask);
            sense.PathDirectionToPlayer = System.Numerics.Vector2.Zero;
            sense.ShoulderAxis = rental.Colossus != null ? rental.Colossus.ShoulderAxis : default;
        }
    }

    private static float MeasureLungeClearance(CharacterController body, Vector3 hero, Rect bounds,
        BuriedKingLeapStats leap, int coverMask)
    {
        if (!(bounds.width > 0f) || !(bounds.height > 0f) || coverMask == 0
            || !float.IsFinite(bounds.min.sqrMagnitude) || !float.IsFinite(bounds.max.sqrMagnitude))
        {
            return 0f;
        }

        Transform origin = body.transform;
        Vector3 direction = Vector3.ProjectOnPlane(hero - origin.position, Vector3.up).normalized;
        if (!float.IsFinite(direction.sqrMagnitude) || direction == Vector3.zero)
        {
            return 0f;
        }

        Vector3 center = origin.TransformPoint(body.center);
        Vector3 scale = origin.lossyScale;
        float radius = (body.radius + body.skinWidth) * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float reach = BoundReach(center, direction, new Vector2(radius, radius), bounds, leap.Length);
        Vector3 cap = Vector3.up * Mathf.Max(0f, (body.height * 0.5f - body.radius) * Mathf.Abs(scale.y));
        if (!(reach > 0f) || Physics.CheckCapsule(center - cap, center + cap, radius, coverMask, QueryTriggerInteraction.Ignore))
        {
            return 0f;
        }

        const float contactMargin = 0.01f;
        if (Physics.CapsuleCast(center - cap, center + cap, radius, direction, out RaycastHit hit, reach,
                coverMask, QueryTriggerInteraction.Ignore))
        {
            reach = Mathf.Max(0f, hit.distance - contactMargin);
        }

        // Sunscar has a flat walkable floor inside PlayBounds. Sweep the lane plus a continuous
        // exit corridor on each side against Cover. The hero can use either clear long edge.
        const float playerRadius = 0.495f; // Player and Ranger controllers, including skin.
        const float playerHeight = 1.8f;
        float exitWidth = 2f * playerRadius + contactMargin;
        float halfWidth = (leap.Width + exitWidth) * 0.5f;
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        Vector3 stripStart = origin.position + Vector3.up * (playerHeight * 0.5f);
        return Mathf.Max(
            EscapeReach(stripStart + side * (exitWidth * 0.5f), direction, halfWidth, playerHeight * 0.5f,
                playerRadius, bounds, reach, coverMask),
            EscapeReach(stripStart - side * (exitWidth * 0.5f), direction, halfWidth, playerHeight * 0.5f,
                playerRadius, bounds, reach, coverMask));
    }

    private static float EscapeReach(Vector3 start, Vector3 direction, float halfWidth, float halfHeight,
        float endPadding, Rect bounds, float reach, int coverMask)
    {
        // Include room for the player's body at both flat ends, even when exiting at a corner.
        Vector2 inset = new(Mathf.Abs(direction.z) * halfWidth + Mathf.Abs(direction.x) * endPadding,
            Mathf.Abs(direction.x) * halfWidth + Mathf.Abs(direction.z) * endPadding);
        reach = BoundReach(start, direction, inset, bounds, reach);
        Vector3 half = new(halfWidth, halfHeight, endPadding);
        Quaternion rotation = Quaternion.LookRotation(direction);
        if (!(reach > 0f) || Physics.CheckBox(start, half, rotation, coverMask, QueryTriggerInteraction.Ignore))
        {
            return 0f;
        }

        return Physics.BoxCast(start, half, direction, out RaycastHit hit, rotation, reach,
            coverMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, hit.distance - 0.01f) : reach;
    }

    private static float BoundReach(Vector3 start, Vector3 direction, Vector2 inset, Rect bounds, float reach)
    {
        float minX = bounds.xMin + inset.x, maxX = bounds.xMax - inset.x;
        float minZ = bounds.yMin + inset.y, maxZ = bounds.yMax - inset.y;
        if (start.x < minX || start.x > maxX || start.z < minZ || start.z > maxZ)
        {
            return 0f;
        }

        float x = direction.x > 0f ? (maxX - start.x) / direction.x
            : direction.x < 0f ? (minX - start.x) / direction.x : float.PositiveInfinity;
        float z = direction.z > 0f ? (maxZ - start.z) / direction.z
            : direction.z < 0f ? (minZ - start.z) / direction.z : float.PositiveInfinity;
        return Mathf.Min(reach, Mathf.Min(x, z));
    }

    /// <summary>
    /// Stops listening and destroys every body — standing, pooled, or mid-dissolve. Called when
    /// <c>RunScope</c> is disposed, which is what leaving the Run scene does.
    /// </summary>
    /// <remarks>
    /// The bodies still in service are not returned first. The pool owns every instance it created
    /// and destroys the lot, so returning them would be twelve resets on objects about to stop
    /// existing — and the one thing that must not happen, a body outliving the run, cannot, because
    /// there is exactly one owner of the whole set.
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _spawnedSubscription.Dispose();
        _despawnedSubscription.Dispose();
        _leavingSubscription?.Dispose();
        _endedSubscription?.Dispose();
        _retired?.Dispose();
        _died?.Dispose();
        _armor?.Dispose();
        _shield?.Dispose();
        Cues?.Clear();
        _survivors?.Dispose();

        foreach (Rental rental in _byId.Values)
        {
            rental.BuriedKing?.Dispose();
            if (rental.View != null && rental.View.TryGetComponent(out MatriarchView matriarch))
            {
                matriarch.Unbind();
            }
        }

        foreach (ViewPool<EnemyView> pool in _pools.Values)
        {
            pool.Dispose();
        }

        if (_bars)
            UnityEngine.Object.Destroy(_bars.gameObject);
        _pools.Clear();
        _byId.Clear();
        _idByColliderInstance.Clear();
    }

    internal bool TryCue(int index, out ArenaCues.Frame frame, out EnemyView view)
    {
        view = null;
        return Cues.Read(index, out frame) && TryGet(frame.Id, out view) && view &&
            view.Id == frame.Id && view.isActiveAndEnabled && !(view.HealthBar && view.HealthBar.Hidden);
    }

    // A shared world canvas uses sibling order instead of sorting one canvas per actor.
    internal void SortBars(Vector3 eye)
    {
        _survivors?.Draw(_session.ArenaElapsedSeconds);
        if (!_bars)
            return;
        int count = 0;
        foreach (var rental in _byId.Values)
        {
            EnemyHealthBar health = rental.View.HealthBar;
            if (!health || !health.SharedBar || count == _order.Length)
                continue;
            float depth = (health.BarPosition - eye).sqrMagnitude;
            int index = count++;
            while (index > 0 && _order[index - 1].Depth < depth)
            {
                _order[index] = _order[index - 1];
                index--;
            }
            _order[index] = (health.SharedBar, depth);
        }
        for (int i = 0; i < count; i++)
            if (_order[i].Bar.GetSiblingIndex() != i)
                _order[i].Bar.SetSiblingIndex(i);
    }

    private void OnSpawned(EnemySpawned evt)
    {
        Vector3 position = evt.Position.ToUnity();

        EnemyLook look = _looks.For(evt.SpecId);

        // Rented, then bound: the pool hands over a clean body and this is the line that tells it
        // who it is standing in for and where. Bind sets the position, so the body is never drawn
        // at wherever its previous life ended — the two calls are in the same frame, before
        // anything renders. The pool is the archetype's body's, or the shared one (M7-05g rule 3).
        ViewPool<EnemyView> pool = PoolFor(look);
        EnemyView view = pool.Get();

        // Before Bind, so the body is never drawn for a frame in the colour and size of whoever
        // died in it last. Applied on every rental without exception — an archetype nobody authored
        // a look for gets EnemyLook.Default rather than being skipped, which is what makes the
        // previous tenant's rust impossible to inherit (AR §18.4, M2-06 rule 10).
        EnemyHitFeedback feedback = view.Feedback;

        if (feedback != null)
        {
            feedback.SetArchetypeLook(look.Tint, look.BodyScale);
        }

        // Before Bind as well, and for the same reason the look is: an Elite's bar is up from the
        // moment it spawns (GD §16.2), and binding after the body was in service would draw one frame
        // of the previous tenant's treatment over it. The flag rides the event rather than being
        // looked up — this class holds a look book and no catalog, which is what keeps
        // Spawn_NoCatalogIsConsulted true (M3-13b rule 6).
        // Standalone Arena spawn previews can release a body before a session exists.
        var binding = Cues == null ? null : _session.State?.ArenaBinding(evt.Id);
        EnemyHealthBar healthBar = view.HealthBar;

        if (healthBar != null)
        {
            healthBar.Bind(evt.Id, evt.IsElite);
            if (binding?.Modifier?.Effect is ArenaPlan.Berserker)
                healthBar.FollowBerserker(view, _session.State.EnemyHealthFraction(evt.Id) ?? 1);
        }

        view.Bind(evt.Id, position, binding?.Modifier?.Effect is ArenaPlan.Haste);
        view.GetComponent<EnemyStatusView>()?.Bind(evt.Id);
        if (view.TryGetComponent(out MatriarchView matriarch))
        {
            Camera camera = Camera.main;
            matriarch.Bind(evt.Id, camera != null ? camera.GetComponent<CameraShake>() : null);
        }

        // Handed over here and not injected: the body is prewarmed inside this constructor, where
        // the container cannot yet resolve this object.
        if (view.TryGetComponent(out PriestMendView priest))
            priest.Follow(this);

        BuriedKingView king = evt.SpecId == BuriedKingBehaviour.PrototypeBodyId
            ? new BuriedKingView(view, evt.Id, _hub) : null;
        _byId[evt.Id] = new Rental(view, pool, king);
        Cues?.Bind(evt.Id);

        // Body resolves itself when Awake has not run, which outside play mode it never does
        // (M1-12), so this index is filled in an EditMode test as well as in a run. Still guarded:
        // a prefab that somehow carries no collider should leave that enemy unhittable rather than
        // take the whole run down at the first spawn.
        if (view.Body != null)
        {
            _idByColliderInstance[view.Body.GetInstanceID()] = evt.Id;
        }

#if UNITY_EDITOR
        // Eight objects called "Enemy" in the hierarchy are unreadable the moment one of them
        // misbehaves. Editor-only because it allocates a string per spawn, which a wave of sixty
        // should not pay for on a phone.
        if (!Application.isPlaying)
            view.name = $"Enemy {evt.Id} ({evt.SpecId})";
#endif
    }

    private void OnDespawned(EnemyDespawned evt)
    {
        if (!_byId.TryGetValue(evt.Id, out Rental rental))
        {
            // Not an error, for the reason EnemySystem.Despawn returns false rather than throwing:
            // an id may be retired without a body ever having been made for it.
            return;
        }

        _byId.Remove(evt.Id);
        Cues?.Release(evt.Id);
        rental.BuriedKing?.Dispose();

        EnemyView view = rental.View;

        if (view != null && view.Body != null)
        {
            _idByColliderInstance.Remove(view.Body.GetInstanceID());
        }

        if (view != null)
        {
            if (view.TryGetComponent(out MatriarchView matriarch))
                matriarch.Unbind();
        }

        // The collider index is dropped *before* the return, and it goes back in on the next rental
        // under whatever id this body is given then. The instance id itself does not change — the
        // object is the same one — so leaving the entry behind would have a corpse in the pool
        // answering "which enemy is this collider?" with the name of the enemy that died in it.
        // Back to the pool it came from, whatever archetype is spawned next (M7-05g rule 4).
        rental.Pool.Release(view);
    }

    /// <summary>
    /// The pool <paramref name="look"/>'s body is rented from: its own, or the shared body's when it
    /// names none — or names one that was destroyed, which is drawn as the shared body rather than
    /// taking the spawn down (M2-06 rule 9's bargain for a cosmetic gap).
    /// </summary>
    private ViewPool<EnemyView> PoolFor(EnemyLook look)
    {
        EnemyView body = look.Body;

        if (body == null)
        {
            return _sharedPool;
        }

        return _pools.TryGetValue(body, out ViewPool<EnemyView> pool) ? pool : _sharedPool;
    }

    /// <remarks>
    /// Once per run, not once per frame: at the cap this is true every frame for as long as the
    /// arena is full, and a per-frame warning would bury the Console and cost more than the
    /// enemies it is complaining about.
    /// </remarks>
    private void WarnAboutCapacityOnce(int capacity)
    {
        if (_warnedAboutCapacity)
        {
            return;
        }

        _warnedAboutCapacity = true;

        Debug.LogWarning(
            $"More enemy views ({_byId.Count}) than the snapshot can carry ({capacity}). The " +
            "extras are invisible to core this frame — it cannot see their positions, so nothing " +
            "will target them. The spawner is what must respect the cap (GD §11).");
    }

    /// <summary>A body in service, and the pool it goes back to.</summary>
    /// <remarks>
    /// <see cref="ProjectileViews"/>' shape: the pool is remembered rather than looked up again on
    /// the way out, because the look that chose it is not on <see cref="EnemyDespawned"/>.
    /// </remarks>
    private readonly struct Rental
    {
        public Rental(EnemyView view, ViewPool<EnemyView> pool, BuriedKingView buriedKing)
        {
            View = view;
            Pool = pool;
            view.TryGetComponent(out ColossusView colossus);
            Colossus = colossus;
            BuriedKing = buriedKing;
            KingController = buriedKing != null ? view.GetComponent<CharacterController>() : null;
        }

        public EnemyView View { get; }

        public ViewPool<EnemyView> Pool { get; }

        public ColossusView Colossus { get; }
        public BuriedKingView BuriedKing { get; }
        public CharacterController KingController { get; }
    }
}
