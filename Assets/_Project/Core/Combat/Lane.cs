using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>
/// A strip of ground that warns, bites once, and closes — the line counterpart of
/// <see cref="FissureSystem"/>, first used by Old Croaker's tongue lash. JG-04e rules 1–3.
/// </summary>
/// <remarks>
/// <para>
/// <b><see cref="FissureSystem"/>'s lifecycle and its reasons</b>: the geometry is fixed in
/// <see cref="Open"/> and never revised, every deadline is an absolute simulated second, a lane
/// bites exactly once at the instant its arm ends, and a full table drops a new lane rather than
/// throwing. Only the shape differs — a rectangle from an origin along a direction — and the open
/// window, which is a constant here because the bite is a strike rather than a crack left behind.
/// </para>
/// <para>
/// <b>A lane, not a cone</b>: a strip along the player's line reads whole, and
/// the safe answer is one sidestep (GD §9.1 rule 2).
/// </para>
/// <para>Containment is XZ only (AR §18.4).</para>
/// </remarks>
public sealed class LaneSystem
{
    /// <summary>How many lanes may be open at once.</summary>
    /// <remarks>
    /// Four: one Croaker holds at most one of its own (a 0.8 s arm and a 0.2 s window against a 4 s
    /// cooldown), and the rest is headroom for a second boss and the Strangler's vine walls.
    /// </remarks>
    public const int Capacity = 4;

    /// <summary>How long a fired lane stays open, in seconds — drawn, not biting (rule 1).</summary>
    public const float OpenSeconds = 0.2f;

    /// <summary>The first id of a run. Ids are issued from 1 so that 0 means nobody.</summary>
    private const int FirstId = 1;

    // Only a dive can opt into a pet receiver. Ordinary lanes keep their hero-only contract.
    private readonly struct Receiver
    {
        internal readonly ChallengeTarget Target;
        internal readonly PetSystem Pets;
        internal readonly int EnemyId;

        internal Receiver(ChallengeTarget target, PetSystem pets, int enemyId)
        {
            Target = target;
            Pets = pets;
            EnemyId = enemyId;
        }
    }

    private readonly IDomainEvents _events;

    private readonly int[] _owners = new int[Capacity];
    private readonly int[] _ids = new int[Capacity];
    private readonly Vector3[] _origins = new Vector3[Capacity];
    private readonly Vector2[] _directions = new Vector2[Capacity];
    private readonly float[] _lengths = new float[Capacity];
    private readonly float[] _halfWidths = new float[Capacity];
    private readonly Receiver[] _receivers = new Receiver[Capacity];
    private readonly float[] _damages = new float[Capacity];
    private readonly float[] _firesAt = new float[Capacity];
    private readonly float[] _closesAt = new float[Capacity];
    private readonly bool[] _firedAt = new bool[Capacity];

    /// <summary>
    /// What the walk decided, so the callouts happen after the bookkeeping —
    /// <see cref="FissureSystem.Tick"/>'s shape and its reason.
    /// </summary>
    private readonly int[] _fired = new int[Capacity];

    private readonly Receiver[] _firedReceivers = new Receiver[Capacity];
    private readonly (float Damage, Vector3 Origin)[] _hits = new (float, Vector3)[Capacity];

    private readonly int[] _closed = new int[Capacity];

    private int _count;

    private int _nextId = FirstId;

    /// <param name="events">Where <c>LaneArmed</c>, <c>LaneFired</c> and <c>LaneClosed</c> go.</param>
    /// <exception cref="ArgumentNullException"><paramref name="events"/> is null.</exception>
    public LaneSystem(IDomainEvents events)
    {
        _events = events ?? throw new ArgumentNullException(nameof(events));
    }

    /// <summary>How many lanes are open right now, arming ones included.</summary>
    public int ActiveCount => _count;

    internal bool PendingCrossing(in ArenaWalk walk, float now, double from, out bool firing)
    {
        bool pending = false;
        firing = false;
        for (int i = 0; i < _count; i++)
        {
            if (_firedAt[i] || _receivers[i].Target.IsPet ||
                !walk.Crosses(_origins[i], _directions[i], _lengths[i], _halfWidths[i], from, walk.Until))
                continue;
            pending = true;
            firing |= now >= _firesAt[i];
        }
        return pending;
    }

    internal bool ThreatensWalk(in ArenaWalk walk, float now, double waveSeconds, double clockLead)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_firedAt[i] || _receivers[i].Target.IsPet)
                continue;
            double delay = Math.Max(0, (double)_firesAt[i] - now);
            double from = waveSeconds + ArenaExits.EarliestPose(delay, clockLead);
            double to = waveSeconds + ArenaExits.LatestPose(now, delay);
            if (walk.FixedThrough(to) && Contains(i, walk.Start))
                continue;
            if (walk.Crosses(_origins[i], _directions[i], _lengths[i], _halfWidths[i], from, to))
                return true;
        }
        return false;
    }

    private void CopySlot(int read, int write)
    {
        _owners[write] = _owners[read];
        _ids[write] = _ids[read];
        _origins[write] = _origins[read];
        _directions[write] = _directions[read];
        _lengths[write] = _lengths[read];
        _halfWidths[write] = _halfWidths[read];
        _damages[write] = _damages[read];
        _receivers[write] = _receivers[read];
        _firesAt[write] = _firesAt[read];
        _closesAt[write] = _closesAt[read];
        _firedAt[write] = _firedAt[read];
    }

    internal void RetireOwner(int ownerId)
    {
        Span<int> removed = stackalloc int[Capacity];
        int count = 0, write = 0;
        for (int read = 0; read < _count; read++)
        {
            if (_owners[read] == ownerId)
                removed[count++] = _ids[read];
            else
            {
                if (read != write)
                    CopySlot(read, write);
                write++;
            }
        }
        Array.Clear(_receivers, write, _count - write);
        _count = write;
        for (int i = 0; i < count; i++)
            _events.Publish(new LaneClosed(removed[i]));
    }

    /// <summary>Where the lane at <paramref name="index"/> starts, in world metres.</summary>
    /// <remarks>An index in opening order, not a handle — <see cref="FissureSystem.PositionAt"/>'s rule.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    public Vector3 OriginAt(int index)
    {
        Require(index);

        return _origins[index];
    }

    /// <summary>Which way the lane at <paramref name="index"/> runs, a unit vector on XZ.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    public Vector2 DirectionAt(int index)
    {
        Require(index);

        return _directions[index];
    }

    /// <summary>How far the lane at <paramref name="index"/> runs, in metres.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    public float LengthAt(int index)
    {
        Require(index);

        return _lengths[index];
    }

    /// <summary>Half the width of the lane at <paramref name="index"/>, in metres.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    public float HalfWidthAt(int index)
    {
        Require(index);

        return _halfWidths[index];
    }

    /// <summary>Whether the lane at <paramref name="index"/> has gone off.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    public bool HasFiredAt(int index)
    {
        Require(index);

        return _firedAt[index];
    }

    /// <summary>Opens a lane and publishes <c>LaneArmed</c>.</summary>
    /// <param name="origin">Where it starts — the attacker's mouth. Finite in every component.</param>
    /// <param name="direction">
    /// Which way it runs. Only X and Z are read, and they are normalised here; a direction with no
    /// length on XZ is refused.
    /// </param>
    /// <param name="length">How far it runs, in metres. Finite and greater than zero.</param>
    /// <param name="halfWidth">Half its width, in metres. Finite and greater than zero.</param>
    /// <param name="armSeconds">
    /// The telegraph before it bites — GD §9.1 rule 1's ≥ 0.6 s, enforced by the caller for
    /// <see cref="FissureSystem.Open"/>'s reason. Finite and greater than zero.
    /// </param>
    /// <param name="damage">What standing in it costs. Finite and greater than zero.</param>
    /// <param name="now">Simulated run time — <c>RunState.Time</c>, never a wall clock.</param>
    /// <param name="tongue">
    /// Whether a tongue strikes down it when it fires — Old Croaker's lash, not a Lunger's dash
    /// (JG-07a rule 12). Carried on <c>LaneArmed</c> for the view; the bite is the same either way.
    /// </param>
    /// <returns>
    /// Its run-stable id, issued from 1 — or <b>0 when it was dropped</b> because
    /// <see cref="Capacity"/> were already open. Nothing is published for a dropped lane.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">An argument is out of range.</exception>
    public int Open(
        Vector3 origin,
        Vector3 direction,
        float length,
        float halfWidth,
        float armSeconds,
        float damage,
        float now,
        bool tongue = false, int ownerId = 0) =>
        OpenLane(origin, direction, length, halfWidth, armSeconds, damage, now, tongue, default, ownerId);

    internal int OpenDive(Vector3 origin, Vector3 direction, float length, float halfWidth, float armSeconds,
        float damage, float now, ChallengeTarget target, PetSystem pets, int enemyId) =>
        OpenLane(origin, direction, length, halfWidth, armSeconds, damage, now, false,
            target.IsPet ? new Receiver(target, pets, enemyId) : default, enemyId);

    private int OpenLane(Vector3 origin, Vector3 direction, float length, float halfWidth, float armSeconds,
        float damage, float now, bool tongue, Receiver receiver, int ownerId)
    {
        RequireFinite(origin, nameof(origin));
        RequireFinite(direction, nameof(direction));
        Positive(length, nameof(length));
        Positive(halfWidth, nameof(halfWidth));
        Positive(armSeconds, nameof(armSeconds));
        Positive(damage, nameof(damage));
        RequireFinite(now);

        var flat = new Vector2(direction.X, direction.Z);

        if (!(flat.LengthSquared() > 0f))
        {
            throw new ArgumentOutOfRangeException(
                nameof(direction),
                direction,
                "direction must have a length on XZ. A lane that runs nowhere hits nobody.");
        }

        if (_count == Capacity)
        {
            return 0;
        }

        flat = Vector2.Normalize(flat);

        int id = _nextId;
        _nextId++;

        int slot = _count;
        _owners[slot] = ownerId;

        _ids[slot] = id;
        _origins[slot] = origin;
        _directions[slot] = flat;
        _lengths[slot] = length;
        _halfWidths[slot] = halfWidth;
        _damages[slot] = damage;
        _receivers[slot] = receiver;
        _firesAt[slot] = now + armSeconds;
        _closesAt[slot] = now + armSeconds + OpenSeconds;
        _firedAt[slot] = false;

        _count++;

        // After the entry exists, so a listener reading ActiveCount from inside it counts this one.
        _events.Publish(new LaneArmed(id, origin, flat, length, halfWidth, armSeconds, tongue, ownerId));

        return id;
    }

    /// <summary>
    /// Fires the lanes whose arm is over and closes the ones whose window is. Allocates nothing.
    /// </summary>
    /// <remarks>
    /// <see cref="FissureSystem.Tick"/>'s order: a lane fires on the tick it closes if one tick
    /// swallows both deadlines, and the order is damage, then <c>LaneFired</c>, then <c>LaneClosed</c>.
    /// </remarks>
    /// <param name="now">Simulated run time, in seconds.</param>
    /// <param name="playerPosition">Where the player is standing this tick.</param>
    /// <param name="player">Who a lane hurts.</param>
    /// <exception cref="ArgumentNullException"><paramref name="player"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="now"/> is not finite.</exception>
    public void Tick(float now, Vector3 playerPosition, PlayerCombat player)
    {
        if (player is null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        RequireFinite(now);

        int firedCount = 0;
        int closedCount = 0;
        int write = 0;

        for (int read = 0; read < _count; read++)
        {
            if (!_firedAt[read] && now >= _firesAt[read])
            {
                _firedAt[read] = true;

                _fired[firedCount] = _ids[read];
                Receiver receiver = _receivers[read];
                Vector3 position = playerPosition;
                bool present = !receiver.Target.IsPet || receiver.Target.TryPet(receiver.Pets, out position);
                _firedReceivers[firedCount] = receiver;
                _hits[firedCount] = (present && Contains(read, position) ? _damages[read] : 0f, _origins[read]);

                firedCount++;
            }

            if (now >= _closesAt[read])
            {
                _closed[closedCount] = _ids[read];
                closedCount++;

                continue;
            }

            if (write != read)
            {
                CopySlot(read, write);
            }

            write++;
        }

        if (write < _count)
        {
            Array.Clear(_receivers, write, _count - write);
        }
        _count = write;

        for (int i = 0; i < firedCount; i++)
        {
            Receiver receiver = _firedReceivers[i];
            _firedReceivers[i] = default;
            if (_hits[i].Damage > 0f && receiver.Target.IsPet)
            {
                receiver.Pets.ApplyDamage(receiver.Target.PetId, _hits[i].Damage, now, receiver.EnemyId);
            }
            else if (_hits[i].Damage > 0f)
            {
                player.ApplyDamageFrom(_hits[i].Damage, now, _hits[i].Origin);
            }

            _events.Publish(new LaneFired(_fired[i]));
        }

        for (int i = 0; i < closedCount; i++)
        {
            _events.Publish(new LaneClosed(_closed[i]));
        }
    }

    /// <summary>
    /// Forgets every lane, silently, and restarts the ids. For the end of a run and for a stage
    /// boundary. A lane cleared before it fired never bites.
    /// </summary>
    /// <remarks>
    /// Publishes nothing, for <see cref="FissureSystem.Clear"/>'s reason: it runs after
    /// <c>RunEnded</c>, when every listener is going away. The strip a view drew retires on its own
    /// clock, the arm plus <see cref="OpenSeconds"/>, which <c>LaneArmed</c> carries.
    /// </remarks>
    public void Clear()
    {
        Array.Clear(_receivers, 0, _count);
        _count = 0;
        _nextId = FirstId;
    }

    /// <remarks>Negated, so NaN is refused too (AR §18.3); infinity separately.</remarks>
    private static void Positive(float value, string paramName)
    {
        if (!(value > 0f) || float.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"{paramName} must be a finite number greater than zero. A lane with no extent, "
                    + "no telegraph or no bite is one that is drawn and does nothing.");
        }
    }

    private static void RequireFinite(float now)
    {
        if (!IsFinite(now))
        {
            throw new ArgumentOutOfRangeException(
                nameof(now),
                now,
                "now must be finite. It is RunState.Time, a sum of clamped frame times.");
        }
    }

    private static void RequireFinite(Vector3 value, string paramName)
    {
        if (IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            paramName,
            value,
            $"{paramName} must be finite in every component.");
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    /// <summary>Whether the player is standing in the lane at <paramref name="index"/>, on XZ.</summary>
    private bool Contains(int index, Vector3 playerPosition) =>
        Contains(_origins[index], _directions[index], _lengths[index], _halfWidths[index], playerPosition);

    internal static bool Contains(Vector3 origin, Vector2 along, float length, float halfWidth, Vector3 position)
    {
        float dx = position.X - origin.X;
        float dz = position.Z - origin.Z;

        float forward = (dx * along.X) + (dz * along.Y);
        float across = (dx * along.Y) - (dz * along.X);

        return forward >= 0f
            && forward <= length
            && MathF.Abs(across) <= halfWidth;
    }

    /// <exception cref="ArgumentOutOfRangeException">There is no lane at that index.</exception>
    private void Require(int index)
    {
        if (index < 0 || index >= _count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"There is no lane at that index. {_count} are open.");
        }
    }
}
