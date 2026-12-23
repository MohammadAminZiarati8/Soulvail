using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>One fixed field, at most twelve strokes and a single final impact.</summary>
internal sealed class CutSequence : IEffectHandler<ThousandCutsUpgrade>
{
    private readonly Stat _count = new(8f);
    private readonly Stat _radius = new(3f);
    private readonly Stat _finish = new(0f);
    private readonly Stat _interval = new(0.075f);
    private readonly Stat _damage = new(0.85f);
    private readonly Stat _angle = new(137.5f);
    private readonly PlayerCombat _player;
    private readonly EnemySystem _enemies;
    private readonly IDomainEvents _events;
    private Vector3 _centre;
    private float _start;
    private float _area;
    private float _hit;
    private float _heavy;
    private int _total;
    private int _next;
    private int _lastId;

    internal CutSequence(PlayerCombat player, EnemySystem enemies, IDomainEvents events) =>
        (_player, _enemies, _events) = (player, enemies, events);

    internal float Radius => _radius.Value;
    internal int Count => Math.Min(12, (int)_count.Value);
    internal bool Active => _next < _total;

    public void Apply(ThousandCutsUpgrade effect, object source)
    {
        if (effect.Rank == 2)
        {
            _count.Add(new Modifier(ModifierKind.Flat, 4f, source));
            _radius.Add(new Modifier(ModifierKind.Flat, 1.5f, source));
        }
        else
            _finish.Add(new Modifier(ModifierKind.Flat, 4.5f, source));
    }

    public void Remove(ThousandCutsUpgrade effect, object source)
    {
        _count.RemoveAll(source);
        _radius.RemoveAll(source);
        _finish.RemoveAll(source);
    }

    internal void Start(Vector3 centre, float releaseAt, float now, DervishCast cast)
    {
        _centre = centre;
        _start = releaseAt;
        _area = Radius;
        _hit = PlayerCombat.ShotDamage(_player.Weapon.Damage.Value * _damage.Value);
        _heavy = _finish.Value > 0f ? PlayerCombat.ShotDamage(_player.Weapon.Damage.Value * _finish.Value) : 0f;
        _total = Count + (_heavy > 0f ? 1 : 0);
        _next = 0;
        _lastId = -1;
        Tick(now, cast);
    }

    internal void Tick(float now, DervishCast cast)
    {
        while (Active)
        {
            // Leave a beat of negative space before the X. Never accumulate frame rounding.
            bool finish = _heavy > 0f && _next == _total - 1;
            if (now < _start + (_next + (finish ? 1 : 0)) * _interval.Value)
                return;
            int index = _next++;
            EnemyAgent victim = Pick(cast, finish);
            if (victim == null)
                continue; // An empty beat is spent, never banked.
            _lastId = victim.Id;
            float angle = (finish ? 45f : 20f + index * _angle.Value) * (MathF.PI / 180f);
            Vector3 direction = new(MathF.Cos(angle), 0f, MathF.Sin(angle));
            var position = victim.Position;
            var damage = _enemies.ApplyHeroDamage(victim.Id, finish ? _heavy : _hit, now, _player,
                _player.Blackboard.PlayerPosition, -direction);
            if (_total == 0 || _player.IsDead)
                return;
            if (damage.Applied > 0f)
                _events.Publish(new BladeCut(index, finish, victim.Id, position, direction, damage));
        }
    }

    // Round-robin in stable ID order survives registry compaction, deaths and new arrivals.
    // The X chooses a live boss first, then the closest survivor to the field centre.
    private EnemyAgent Pick(DervishCast cast, bool finish)
    {
        EnemyAgent best = null;
        int priority = int.MaxValue;
        float nearest = float.PositiveInfinity;
        foreach (var enemy in _enemies.Registry.Alive)
        {
            float distance = AxeTargeting.DistanceXZ(_centre, enemy.Position);
            if (distance > _area)
                continue;
            int order = finish ? (enemy.Spec.Behaviour == Content.EnemyBehaviourKind.Boss ? 0 : 1)
                : enemy.Id > _lastId ? 0 : 1;
            float tie = finish ? distance : 0f;
            if (best != null && (order > priority || (order == priority &&
                (tie > nearest || (tie == nearest && enemy.Id >= best.Id)))))
                continue;
            if (!cast.CanCut(enemy))
                continue;
            priority = order;
            nearest = tie;
            best = enemy;
        }
        return best;
    }

    internal void Clear() => _total = 0;
}
