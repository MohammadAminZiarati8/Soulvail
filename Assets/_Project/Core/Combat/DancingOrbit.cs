using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

public readonly struct BladeOrbit
{
    public readonly Vector3 Centre;
    public readonly int Count;
    public readonly float Radius;
    public readonly float Angle;
    public readonly float Remaining;
    public readonly float HalfWidth;

    internal BladeOrbit(Vector3 centre, int count, float radius, float angle, float remaining, float halfWidth) =>
        (Centre, Count, Radius, Angle, Remaining, HalfWidth) = (centre, count, radius, angle, remaining, halfWidth);

    public Vector3 Radial(int index)
    {
        float angle = Angle + index * (2f * MathF.PI / Count);
        return new Vector3(MathF.Sin(angle), 0f, MathF.Cos(angle));
    }

    public Vector3 Position(int index) => Centre + Radius * Radial(index);
}

/// <summary>One moving ring. A bit belongs to a blade and a live enemy ID until they separate.</summary>
internal sealed class DancingOrbit : IEffectHandler<DancingBladesUpgrade>
{
    private readonly Stat _count = new(3f);
    private readonly Stat _radius = new(2.15f);
    private readonly Stat _duration = new(3f);
    private readonly Stat _turnsPerSecond = new(2f / 3f);
    private readonly Stat _width = new(0.24f);
    private readonly Stat _damage = new(0.55f);
    private readonly IDomainEvents _events;
    private readonly Vector3[] _previous;
    private readonly int[] _masks;
    private readonly (int Id, int Mask)[] _contacts;
    private int _contactCount;
    private float _hit;
    private double _age;
    private float _life;
    private float _start;
    private bool _ready;
    internal BladeOrbit State { get; private set; }
    internal bool Active => State.Count > 0;
    internal float Radius => _radius.Value;
    internal int Count => (int)_count.Value;

    internal DancingOrbit(IDomainEvents events, int capacity)
    {
        _events = events;
        _previous = new Vector3[capacity];
        _masks = new int[capacity];
        _contacts = new (int, int)[capacity];
    }

    public void Apply(DancingBladesUpgrade effect, object source)
    {
        if (effect.Rank == 2)
            _count.Add(new Modifier(ModifierKind.Flat, 2f, source));
        else
        {
            _radius.Add(new Modifier(ModifierKind.Flat, 0.7f, source));
            _duration.Add(new Modifier(ModifierKind.Flat, 1.5f, source));
        }
    }

    public void Remove(DancingBladesUpgrade effect, object source)
    {
        _count.RemoveAll(source);
        _radius.RemoveAll(source);
        _duration.RemoveAll(source);
    }

    internal void Start(Vector3 centre, Vector3 aim, float weaponDamage)
    {
        _age = 0;
        _start = MathF.Atan2(aim.X, aim.Z);
        _life = _duration.Value;
        _hit = PlayerCombat.ShotDamage(weaponDamage * _damage.Value);
        State = new BladeOrbit(centre, Count, _radius.Value, _start, _life, _width.Value);
    }

    internal void ForgetContacts() => _contactCount = 0;

    internal void Clear()
    {
        State = default;
        _contactCount = 0;
        _ready = false;
    }

    internal void BeforeIngest(ReadOnlySpan<EnemyAgent> agents)
    {
        if (!_ready)
            return;
        // Registry compaction can swap slots between frames. Carry only the overlapping IDs.
        for (int i = 0; i < agents.Length; i++)
        {
            _previous[i] = agents[i].Position;
            _masks[i] = 0;
            for (int j = 0; j < _contactCount; j++)
            {
                if (_contacts[j].Id == agents[i].Id)
                {
                    _masks[i] = _contacts[j].Mask;
                    break;
                }
            }
        }
    }

    internal void Tick(WorldSnapshot world, float now, EnemySystem enemies, PlayerCombat player)
    {
        if (!Active)
            return;
        if (!_ready || !(world.Dt > 0f))
        {
            _ready = true;
            return;
        }

        BladeOrbit first = State;
        double next = Math.Min(_life, _age + world.Dt);
        float fraction = (float)((next - _age) / world.Dt);
        float angle = _start + (float)next * (2f * MathF.PI * _turnsPerSecond.Value);
        // Chords of at most five degrees miss the outer arc by less than 2.8 mm at rank three.
        int slices = Math.Max(1, (int)MathF.Ceiling((angle - first.Angle) * (36f / MathF.PI)));
        var agents = enemies.Registry.Alive;
        for (int step = 1; step <= slices; step++)
        {
            float u = (float)step / slices;
            float t0 = fraction * (step - 1) / slices;
            float t1 = fraction * u;
            var end = new BladeOrbit(Vector3.Lerp(first.Centre, world.PlayerPosition, t1), first.Count,
                first.Radius, first.Angle + (angle - first.Angle) * u, _life - (float)next, first.HalfWidth);
            for (int blade = 0; blade < first.Count; blade++)
            {
                Vector3 a = State.Position(blade);
                Vector3 b = end.Position(blade);
                int bit = 1 << blade;
                for (int i = 0; i < agents.Length; i++)
                {
                    var agent = agents[i];
                    if (!agent.IsAlive || !agent.IsVulnerable || agent.IsHidden)
                    {
                        _masks[i] &= ~bit;
                        continue;
                    }
                    Vector3 from = Vector3.Lerp(_previous[i], agent.Position, t0) - a;
                    Vector3 to = Vector3.Lerp(_previous[i], agent.Position, t1) - b;
                    from.Y = to.Y = 0f;
                    float radius = agent.Spec.BodyRadius + first.HalfWidth;
                    bool touching = (_masks[i] & bit) != 0;
                    if (to.LengthSquared() <= radius * radius)
                        _masks[i] |= bit;
                    else
                        _masks[i] &= ~bit;
                    if (touching)
                        continue;
                    float entry = Entry(from, to - from, radius);
                    if (entry > 1f)
                        continue;

                    Vector3 centre = Vector3.Lerp(State.Centre, end.Centre, entry);
                    Vector3 point = Vector3.Lerp(a, b, entry);
                    Vector3 victim = point + Vector3.Lerp(from, to, entry);
                    bool blocked = world.TraceCover != null ? world.TraceCover(centre, victim).HasValue
                        : world.TraceWaveCover != null ? world.TraceWaveCover(centre, victim, 0f).HasValue
                        : agent.Blackboard.IsBehindCover;
                    if (blocked)
                        continue;
                    DamageResult result = enemies.ApplyHeroDamage(agent.Id, _hit, now, player,
                        world.PlayerPosition, Vector3.Normalize(centre - point));
                    if (!Active || player.IsDead)
                        return;
                    if (result.Applied > 0f)
                        _events.Publish(new OrbitHit(blade, agent.Id, point, result));
                }
            }
            State = end;
        }
        _age = next;
        _contactCount = 0;
        for (int i = 0; i < agents.Length; i++)
            if (_masks[i] != 0)
                _contacts[_contactCount++] = (agents[i].Id, _masks[i]);

        if (State.Remaining <= 0f)
        {
            Clear();
            _events.Publish(new OrbitEnded());
        }
    }

    private static float Entry(Vector3 offset, Vector3 delta, float radius)
    {
        float c = offset.LengthSquared() - radius * radius;
        if (c <= 0f)
            return 0f;
        float b = Vector3.Dot(offset, delta);
        float d = b * b - delta.LengthSquared() * c;
        return b < 0f && d >= 0f ? c / (-b + MathF.Sqrt(d)) : float.PositiveInfinity;
    }

    internal void Carry(HeroCarry c, float weaponDamage)
    {
        if (!c.Flag("orbit", Active))
            return;
        int count = c.Count("blades", State.Count, Count, 3);
        float radius = c.Scalar("radius", State.Radius, Radius);
        float life = c.Scalar("life", _life, _duration.Value, float.Epsilon);
        double age = c.Number("age", _age, 0, life);
        c.Active<DancingBlades>(out _, c.Now + (life - (float)age));
        float start = c.Scalar("angle", _start, MathF.PI, -MathF.PI);
        float hit = c.Scalar("hit", _hit, PlayerCombat.ShotDamage(weaponDamage * _damage.Value), float.Epsilon);
        Vector3 centre = c.Point("centre", State.Centre);
        HeroCarry.Require((float)age < life && (count == 3 || count == 5) &&
            (radius == 2.15f && life == 3f || count == 5 && radius == Radius && life == _duration.Value),
            "Dancing Blades");
        if (!c.Reading)
            return;
        _age = age;
        _start = start;
        _life = life;
        _hit = hit;
        _ready = true;
        float angle = start + (float)age * (2f * MathF.PI * _turnsPerSecond.Value);
        State = new BladeOrbit(centre, count, radius, angle, life - (float)age, _width.Value);
    }
}
