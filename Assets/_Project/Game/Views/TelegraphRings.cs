using System;
using System.Collections.Generic;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Pooling;
using Soulvail.Game.Presentation;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Views;

/// <summary>
/// Timed Campaign and attack rings expire in Step. Arena rings use the same pool but
/// remain attached to a reservation until cancellation or materialization.
/// </summary>
public sealed class TelegraphRings : IDisposable
{
    /// <summary>
    /// How long a blast ring stays up after the blast, in seconds. Cosmetic, and the only lifetime
    /// here core does not supply.
    /// </summary>
    /// <remarks>
    /// The spawn ring's duration is <c>SpawnDirector.TelegraphTime</c> and the blast's radius is the
    /// archetype's <c>ExplosionSpec.Radius</c>, both authored and both core's. This is how long the
    /// after-image lingers, which nothing in the simulation has an opinion about — named rather than
    /// inlined so that nobody later reads it as a game-feel constant with a source.
    /// </remarks>
    public const float BlastLingerTime = 0.35f;

    /// <summary>
    /// A spawn ring's radius, in metres: half the clearance the director keeps between two
    /// simultaneous spawns.
    /// </summary>
    /// <remarks>
    /// Rule 8 asks for exactly the circle core tested, and this is the one there is.
    /// <c>SpawnDirector.MinSpawnSeparation</c>'s own note says the thing it prevents is <em>"two
    /// rings on one patch of floor"</em> — so half of it is precisely the disc the director reserved
    /// for this body and nobody else, and two spawn rings can therefore never overlap. Derived rather
    /// than written as 1, so it cannot drift from the separation it is half of.
    /// </remarks>
    public const float SpawnRingRadius = SpawnDirector.MinSpawnSeparation / 2f;

    private readonly ViewPool<TelegraphRingView> _pool;

    /// <summary>
    /// The rings in service. A list rather than a dictionary because nothing is ever looked up:
    /// walked once a frame by index and nowhere else.
    /// </summary>
    private readonly List<(TelegraphRingView Ring, int Shot, int Leaper)> _live;

    private readonly TelegraphRingView[] _reserved = new TelegraphRingView[Core.Save.ArenaPlan.MaxArrivals];
    private readonly IDisposable _reservation;
    private readonly IDisposable _retired;
    private readonly IDisposable _blast;
    private readonly (int Ordinal, TelegraphRingView Ring)[] _blasts = new (int, TelegraphRingView)[ArenaRules.BlastLimit];
    private Texture2D _blastAtlas;
    private int _reservedCount;
    private readonly IDisposable _telegraphedSubscription;
    private readonly IDisposable _explodedSubscription;

    private readonly IDisposable _projectileSubscription, _impact, _departed;
    private readonly IDisposable _leapSubscription;
    private readonly EnemyLookBook _looks;

    private bool _disposed;

    /// <param name="resolver">
    /// The run's container, handed to the pool so bodies are instantiated through it — the same rule
    /// <see cref="ProjectileViews"/> keeps. Nothing on <c>VFX_TelegraphRing.prefab</c> takes an
    /// <c>[Inject]</c> today; going through the container anyway is what stops the first component
    /// that does from being silently deaf.
    /// </param>
    /// <param name="prefab">The one ring prefab. Both kinds of ring are the same body.</param>
    /// <param name="parent">
    /// Where instances are parented, or null for the scene root. Tidiness, and nothing more.
    /// </param>
    /// <param name="hub">The run's event hub, subscribed to for the length of this object's life.</param>
    /// <param name="prewarm">
    /// How many bodies to build before the run starts, so the only <c>Instantiate</c> calls of a
    /// whole run happen while the scene is still loading rather than on the frame a wave is announced
    /// (AR §14, GD §11.3).
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="resolver"/>, <paramref name="prefab"/> or <paramref name="hub"/> is null.
    /// <paramref name="parent"/> may be null; the others are the run being mis-wired.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="prewarm"/> is negative.</exception>
    public TelegraphRings(
        IObjectResolver resolver,
        TelegraphRingView prefab,
        Transform parent,
        DomainEventHub hub,
        int prewarm = 8,
        EnemyLookBook looks = null,
        ArenaStrikeView strike = null)
    {
        if (hub is null)
        {
            throw new ArgumentNullException(nameof(hub));
        }

        // The pool makes the resolver, prefab and prewarm checks — a destroyed prefab is a live
        // reference that only compares equal to null through Unity's operator, and a destroyed
        // parent is normalised to the scene root.
        _pool = new ViewPool<TelegraphRingView>(resolver, prefab, parent, prewarm);

        _live = new List<(TelegraphRingView Ring, int Shot, int Leaper)>(prewarm);

        // Resolve the strike listener before the first wave. RunScope owns disposal.
        _preview = hub.Subscribe<ArenaSectorPreview>(Preview);
        _wave = hub.Subscribe<ArenaWaveStarted>(wave =>
        {
            ClearPreview();
            if (wave.HasExplosive && _blastAtlas == null)
                _blastAtlas = BlastAtlas();
        });
        _blast = hub.Subscribe<ArenaExits.Cue>(OnBlast);
        _ended = hub.Subscribe<RunEnded>(_ => ClearPreview());
        _retired = hub.Subscribe<ArenaWorldRetired>(_ => ReleaseWorld());
        _reservation = hub.Subscribe<ArenaWarning>(OnReservation);
        _telegraphedSubscription = hub.Subscribe<SpawnTelegraphed>(OnTelegraphed);
        _explodedSubscription = hub.Subscribe<EnemyExploded>(OnExploded);
        _impact = hub.Subscribe<ProjectileImpacted>(e => ReleaseCue(e.Id, 0));
        _departed = hub.Subscribe<EnemyDespawned>(e => ReleaseCue(0, e.Id));
        _looks = looks;
        _projectileSubscription = hub.Subscribe<ProjectileFired>(OnProjectileFired);
        _leapSubscription = hub.Subscribe<EnemyLeapAimed>(OnLeapAimed);
    }

    /// <summary>Active attack and exact arrival rings. Rest previews are outside combat capacity.</summary>
    public int Count => _live.Count + _reservedCount;

    /// <summary>How many bodies are sitting in the pool, waiting to be rented.</summary>
    /// <remarks>
    /// For <c>DebugOverlay</c>, which shows rented against pooled: the sum of the two is the number
    /// of bodies that exist, and it must stop growing once a fight is under way. A total that keeps
    /// climbing is the pool being bypassed, and there is no other way to see that from inside a run —
    /// <see cref="ProjectileViews.PooledCount"/>'s reason, for the same reader.
    /// </remarks>
    public int PooledCount => _pool.CountInactive;

    /// <summary>
    /// Steps every live ring and returns the ones whose time is up. Called once a frame by
    /// <c>RunTicker</c>, with <c>snapshot.Dt</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Walked backwards, because a ring that runs out is removed from the list being walked — and
    /// walked by index rather than with a <c>foreach</c>, so a wave's worth of rings costs no
    /// enumerator on the frames that already have the most happening in them.
    /// </para>
    /// <para>
    /// Nothing a <see cref="TelegraphRingView.Step"/> does can publish, so the census cannot be added
    /// to while it is being walked. That is what makes the backwards walk sufficient rather than
    /// merely convenient.
    /// </para>
    /// </remarks>
    public void Step(float dt)
    {
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            TelegraphRingView ring = _live[i].Ring;

            // Unity's ==: a destroyed body is a live reference that only compares equal to null
            // through the engine's operator, and the pool is entitled to have been disposed out from
            // under a frame that is still finishing.
            if (ring == null)
            {
                _live.RemoveAt(i);

                continue;
            }

            ring.Step(dt);

            if (ring.IsLive)
            {
                continue;
            }

            _live.RemoveAt(i);

            _pool.Release(ring);
        }
    }

    /// <summary>
    /// Stops listening and destroys every body — on the floor or pooled.
    /// </summary>
    /// <remarks>
    /// The rings still in service are not returned first, which is <c>EnemyViews</c>' bargain for its
    /// reason: the pool owns every instance it made and destroys the lot, so there is exactly one
    /// owner of the whole set and a body cannot outlive the run.
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _preview.Dispose();
        _wave.Dispose();
        _ended.Dispose();
        _retired.Dispose();
        _blast.Dispose();
        Array.Clear(_blasts, 0, _blasts.Length);
        if (_blastAtlas != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(_blastAtlas);
            else
                UnityEngine.Object.DestroyImmediate(_blastAtlas);
        }
        _reservation.Dispose();
        Array.Clear(_reserved, 0, _reserved.Length);
        _reservedCount = 0;
        _telegraphedSubscription.Dispose();
        _explodedSubscription.Dispose();
        _impact.Dispose();
        _departed.Dispose();
        _projectileSubscription.Dispose();
        _leapSubscription.Dispose();

        _pool.Dispose();

        _live.Clear();
    }

    private void ReleaseWorld()
    {
        foreach (var slot in _blasts)
            if (slot.Ring != null)
                _pool.Release(slot.Ring);
        Array.Clear(_blasts, 0, _blasts.Length);
        foreach (var (ring, _, _) in _live)
            if (ring != null)
                _pool.Release(ring);
        _live.Clear();
        foreach (var ring in _reserved)
            if (ring != null)
                _pool.Release(ring);
        Array.Clear(_reserved, 0, _reserved.Length);
        _reservedCount = 0;
    }

    private readonly IDisposable _preview, _wave, _ended;
    private readonly TelegraphRingView[] _rim = new TelegraphRingView[4];
    private int _rimCount;

    private void Preview(ArenaSectorPreview preview)
    {
        if (_rimCount >= _rim.Length)
            return;
        var ring = _pool.Get();
        _rim[_rimCount++] = ring;
        ring.Bind(preview.Centre.ToUnity(), 1.65f, 1, true, Palette.Danger);
        ring.ShowReservation(.55f);
    }

    private void ClearPreview()
    {
        while (_rimCount > 0)
        {
            _pool.Release(_rim[--_rimCount]);
            _rim[_rimCount] = null;
        }
    }

    private void OnBlast(ArenaExits.Cue cue)
    {
        var w = cue.Warning;
        int free = -1;
        for (int i = 0; i < _blasts.Length; i++)
        {
            ref var slot = ref _blasts[i];
            if (slot.Ordinal == 0)
                free = i;
            if (slot.Ordinal != w.Ordinal)
                continue;
            if (cue.Burst)
            {
                // Reuse the same quad for a short cosmetic fade after impact.
                var ring = slot.Ring;
                slot = default;
                _reservedCount--;
                ring.Bind(new Vector3(w.Centre.X, 0, w.Centre.Z), w.Radius, BlastLingerTime, false, Color.white);
                _live.Add((ring, 0, 0));
                ring.ShowBlast(_blastAtlas, 1, true);
            }
            else
                slot.Ring.ShowBlast(_blastAtlas, cue.Progress, false);
            return;
        }
        if (free < 0 || cue.Burst || _blastAtlas == null)
            throw new InvalidOperationException("Missing Arena blast reservation.");
        var view = _pool.Get();
        _blasts[free] = (w.Ordinal, view);
        _reservedCount++;
        view.Bind(new Vector3(w.Centre.X, 0, w.Centre.Z), w.Radius, (float)(w.Impact - w.Start), true, Color.white);
        view.ShowBlast(_blastAtlas, cue.Progress, false);
    }

    // One scoped atlas on the first eligible wave. The clock runs clockwise
    // inside a fixed, dark-edged perimeter. The last tile is the spent flash.
    private static Texture2D BlastAtlas()
    {
        const int size = 112, width = size * 8;
        var map = new Texture2D(width, width, TextureFormat.RGBA32, false)
        {
            name = "Arena blast",
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = map.GetRawTextureData<Color32>();
        Color32 ink = new(53, 14, 29, 240), rim = new(255, 75, 43, 245), hot = new(255, 235, 182, 255);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (2 * x + 1f) / size - 1, v = (2 * y + 1f) / size - 1;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Repeat(Mathf.Atan2(u, v) / (Mathf.PI * 2), 1);
                float tooth = Mathf.Abs(Mathf.Repeat(a * 12 + .5f, 1) - .5f) * 2;
                for (int f = 0; f < 64; f++)
                {
                    float t = f / 62f;
                    Color32 c = r > .992f ? default : r > .955f ? ink :
                        r > .87f ? a < t ? hot : rim :
                        r > .83f ? ink : r > .65f + tooth * .55f ? rim :
                        Mathf.Abs(r - t * .83f) < .024f ? new(255, 167, 89, 218) :
                        r < t * .83f ? new(255, 61, 25, 115) : new(165, 28, 35, 44);
                    if (f == 63)
                        c = r > .99f ? default : r > .935f ? hot :
                            r < .81f - tooth * .58f ? hot : r < .97f - tooth * .5f ? rim : default;
                    pixels[(y + f / 8 * size) * width + x + f % 8 * size] = c;
                }
            }
        map.Apply(false, true);
        return map;
    }

    private void OnReservation(ArenaWarning warning)
    {
        ref TelegraphRingView ring = ref _reserved[warning.Ordinal - 1];
        if (warning.Progress < 0)
        {
            if (ring != null)
            {
                _pool.Release(ring);
                ring = null;
                _reservedCount--;
            }
            return;
        }
        if (ring == null)
        {
            ring = _pool.Get();
            _reservedCount++;
            ring.Bind(warning.Position.ToUnity(), SpawnRingRadius, ArenaSpawns.WarningSeconds, true, Palette.Danger);
        }
        ring.ShowReservation(warning.Progress);
    }

    /// <summary>
    /// Something is about to exist here: a ring that fills as the 0.8 s runs out.
    /// </summary>
    /// <remarks>
    /// The duration is <c>SpawnDirector.TelegraphTime</c> rather than
    /// <c>SpawnTelegraphed.FiresAt</c> minus now, and the difference is a clock this object does not
    /// have: <c>FiresAt</c> is a moment on <c>RunState.Time</c>, which only core holds, and the hub
    /// publishes synchronously from inside <c>session.Tick</c> — so a subscriber cannot be late by
    /// more than the rest of the frame it was published on. The deadline the event carries is there
    /// for a reader that can be later than that, and nothing is yet.
    /// </remarks>
    private void OnTelegraphed(SpawnTelegraphed evt)
    {
        Rent(
            evt.Position.ToUnity(),
            SpawnRingRadius,
            SpawnDirector.TelegraphTime,
            fills: true);

#if UNITY_EDITOR
        // Eleven objects called "TelegraphRing" in the hierarchy are unreadable the moment one of
        // them misbehaves. Editor-only because it allocates a string per ring, which a wave should
        // not pay for on a phone — ProjectileViews' rule, for its reason.
        _live[_live.Count - 1].Ring.name = $"Ring {evt.SpecId}";
#endif
    }

    /// <summary>Only an opted-in enemy look promises a lob landing.</summary>
    private void OnProjectileFired(ProjectileFired evt)
    {
        if (_looks != null && _looks.For(evt.SpecId).MarksLanding)
        {
            Rent(evt.Target.ToUnity(), evt.Radius, evt.FlightTime, fills: true, shot: evt.Id);
        }
    }

    /// <summary>
    /// A leaper has fixed its landing (JG-21e rule 1): the ringed lob's ring, filling over the crouch
    /// and the flight, so it is full on the frame the bite lands.
    /// </summary>
    private void OnLeapAimed(EnemyLeapAimed evt)
    {
        Rent(evt.Target.ToUnity(), evt.Radius, evt.CrouchSeconds + evt.AirSeconds, fills: true, leaper: evt.Id);
    }

    /// <summary>
    /// Something went off: a ring at the blast's real radius, fading from full.
    /// </summary>
    /// <remarks>
    /// The radius comes off the event rather than out of a catalog, which is why
    /// <c>EnemyExploded</c> carries it (M2-08): this is exactly the circle
    /// <c>EnemySystem.ApplyDamage</c> tested the player against, so stepping outside the drawn ring
    /// is the same act as stepping outside the one that hurt.
    /// <para>
    /// Drawn whether or not it caught anybody. A blast that is invisible when it misses teaches the
    /// player that near misses did not happen, which is the event's own reasoning about
    /// <c>HitPlayer</c> — and the reason that field is not read here at all.
    /// </para>
    /// </remarks>
    private void OnExploded(EnemyExploded evt)
    {
        Rent(
            evt.Position.ToUnity(),
            evt.Radius,
            BlastLingerTime,
            fills: false);

#if UNITY_EDITOR
        _live[_live.Count - 1].Ring.name = $"Blast {evt.SpecId}";
#endif
    }

    /// <summary>
    /// Puts one ring on the floor.
    /// </summary>
    /// <remarks>
    /// A ring is rented and bound in the same breath and never touched again from outside, which is
    /// the whole of why there is no id here: the only thing that can happen to it next is running
    /// out.
    /// </remarks>
    private void Rent(Vector3 centre, float radius, float duration, bool fills, int shot = 0, int leaper = 0)
    {
        TelegraphRingView ring = _pool.Get();

        // Palette.Danger as of M3-13a, where it was ThreatArrows.Danger from M2-12b. Ledger row 6's
        // original complaint was this exact line: a view reading a colour off a presenter across the
        // Views/Presentation seam. Both now read one file that reads nobody.
        ring.Bind(centre, radius, duration, fills, Palette.Danger);

        _live.Add((ring, shot, leaper));
    }

    private void ReleaseCue(int shot, int leaper)
    {
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            var cue = _live[i];
            if (cue.Shot != shot || cue.Leaper != leaper)
                continue;
            _live.RemoveAt(i);
            if (cue.Ring != null)
                _pool.Release(cue.Ring);
        }
    }
}
