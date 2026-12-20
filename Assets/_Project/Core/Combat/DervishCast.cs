using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

/// <summary>One foreground gesture per Dervish. The motor, Glide and released waves keep ticking.</summary>
internal sealed class DervishCast : IEffectHandler<Crosswind>, IEffectCastGuard<Crosswind>,
    IEffectHandler<CrosswindUpgrade>
{
    private const float Window = 0.375f;
    private const float ExtraReach = 2f;
    private readonly Stat _duration = new(Window);
    private readonly Stat _extraReach = new(ExtraReach);
    private readonly Stat _minimumForward = new(0.5f);
    private readonly Stat _groupRadius = new(3f);
    private readonly Stat _offset = new(1.25f);
    private readonly Stat _damage = new(1.5f);
    private readonly Stat _halfWidth = new(0.75f);
    private readonly Stat _centre = new(0f);
    private readonly PlayerCombat _player;
    private readonly EnemyRegistry _enemies;
    private readonly EnemyPoint[] _points;
    private readonly SimulatedClock _clock;
    private readonly IDomainEvents _events;
    private Func<Vector3, Vector3, float, float?> _cover;
    private float _releaseAt;

    internal DervishCast(PlayerCombat player, EnemyRegistry enemies, SimulatedClock clock, IDomainEvents events)
    {
        _player = player;
        _enemies = enemies;
        _points = new EnemyPoint[enemies.Capacity];
        _clock = clock;
        _events = events;
    }

    // Even an instant cooldown cannot overlap two gestures. Include the frame before retirement.
    internal static int FlightCapacity(WeaponSpec spec) =>
        3 * (1 + (int)MathF.Ceiling((spec.Range + ExtraReach) / (spec.ShotSpeed * Window)));

    internal bool IsCasting { get; private set; }

    internal void RefreshTargets()
    {
        CombatBlackboard board = _player.Blackboard;
        TryPick(out _, out board.WaveGroupSize, out board.HasEligibleWaveBoss);
    }

    public bool CanCast(Crosswind effect)
    {
        if (IsCasting || !CanAct)
            return false;

        var reach = new AxeTargeting(_player.Weapon.Range.Value);
        foreach (EnemyAgent enemy in _enemies.Alive)
        {
            if (Eligible(enemy, reach, out _))
                return true;
        }
        return false;
    }

    public void Apply(Crosswind effect, object source)
    {
        if (IsCasting || !TryPick(out Vector3 target, out _, out _))
            return;

        IsCasting = true;
        _releaseAt = _clock.Now + _duration.Value;
        _player.Weapon.DelaySwing(_duration.Value);
        _events.Publish(new CrosswindStarted(target, _duration.Value));
    }

    public void Remove(Crosswind effect, object source) { }

    public void Apply(CrosswindUpgrade effect, object source)
    {
        if (effect.Centre)
        {
            _centre.Add(new Modifier(ModifierKind.Flat, 1f, source));
            return;
        }
        _damage.Add(new Modifier(ModifierKind.Flat, effect.DamageBonus, source));
        _halfWidth.Add(new Modifier(ModifierKind.Flat, effect.HalfWidthBonus, source));
    }

    public void Remove(CrosswindUpgrade effect, object source)
    {
        _centre.RemoveAll(source);
        _damage.RemoveAll(source);
        _halfWidth.RemoveAll(source);
    }

    internal void Tick(Func<Vector3, Vector3, float, float?> cover)
    {
        _cover = cover;
        if (!IsCasting || _clock.Now < _releaseAt)
            return;

        IsCasting = false;
        // Reacquire from the release snapshot. Losing every target consumes the accepted cast only.
        bool found = TryPick(out Vector3 target, out _, out _);
        if (found)
        {
            Origins(target, out Vector3 middle, out Vector3 side);
            Release(middle + side, target, CrescentSource.Crosswind, CrescentStroke.Right);
            Release(middle - side, target, CrescentSource.Crosswind, CrescentStroke.Left);
            if (_centre.Value > 0f)
                Release(middle, target, CrescentSource.CrosswindCentre, CrescentStroke.Twin);
        }
        _events.Publish(new CrosswindEnded(found, target));
    }

    internal void Clear()
    {
        IsCasting = false;
        _cover = null;
        _player.Blackboard.WaveGroupSize = 0;
        _player.Blackboard.HasEligibleWaveBoss = false;
    }

    private bool CanAct => !_player.IsDead && !_player.Dervish.InPassage && !_player.IsHeld;

    private bool Eligible(EnemyAgent enemy, AxeTargeting reach, out Vector3 point)
    {
        Vector3 origin = _player.Blackboard.PlayerPosition;
        point = new Vector3(enemy.Position.X, origin.Y, enemy.Position.Z);
        return reach.CanLaunchAt(origin, enemy) && !enemy.Health.IsInvulnerable
            && (_cover == null || HasPath(point, enemy.Spec.BodyRadius));
    }

    private bool TryPick(out Vector3 target, out int groupSize, out bool hasBoss)
    {
        target = default;
        groupSize = 0;
        hasBoss = false;
        if (!CanAct)
            return false;

        Vector3 origin = _player.Blackboard.PlayerPosition;
        var reach = new AxeTargeting(_player.Weapon.Range.Value);
        int count = 0;
        int bossId = int.MaxValue;
        float nearest = float.PositiveInfinity;
        foreach (EnemyAgent enemy in _enemies.Alive)
        {
            if (!Eligible(enemy, reach, out Vector3 point))
                continue;

            bool boss = enemy.Spec.Behaviour == EnemyBehaviourKind.Boss;
            _points[count++] = new EnemyPoint(enemy.Id, point, enemy.Spec.BodyRadius, boss);
            if (boss)
            {
                float distance = Vector3.DistanceSquared(origin, point);
                if (distance < nearest || (distance == nearest && enemy.Id < bossId))
                {
                    hasBoss = true;
                    bossId = enemy.Id;
                    nearest = distance;
                    target = point;
                }
            }
        }

        if (!DensestPoint.TryPick(_points.AsSpan(0, count), origin, reach.Reach, _groupRadius.Value,
            out Vector3 group, out groupSize))
            return false;
        if (!hasBoss)
            target = group;
        return true;
    }

    private bool HasPath(Vector3 point, float radius)
    {
        Origins(point, out Vector3 middle, out Vector3 side);
        return ClearToBody(middle + side) || ClearToBody(middle - side)
            || (_centre.Value > 0f && ClearToBody(middle));

        bool ClearToBody(Vector3 start) =>
            _cover(start, point, _halfWidth.Value) is not float wall
            || wall > MathF.Max(0f, Vector3.Distance(start, point) - radius);
    }

    private void Origins(Vector3 target, out Vector3 middle, out Vector3 side)
    {
        Vector3 origin = _player.Blackboard.PlayerPosition;
        Vector3 delta = target - origin;
        float distance = delta.Length();
        Vector3 forward = distance > 0f ? delta / distance : _player.FaceDirection ?? Vector3.UnitZ;
        // At contact distance keep a forward component even for the straight centre blade.
        middle = origin - forward * MathF.Max(0f, _minimumForward.Value - distance);
        side = new Vector3(forward.Z, 0f, -forward.X) * _offset.Value;
    }

    private void Release(Vector3 origin, Vector3 target, CrescentSource source, CrescentStroke stroke)
    {
        _player.Dervish.ReleaseCrosswind(origin, Vector3.Normalize(target - origin), source, stroke,
            _damage.Value, _halfWidth.Value, _player.Weapon.Range.Value + _extraReach.Value);
    }
}
