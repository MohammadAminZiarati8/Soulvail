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
    IEffectHandler<CrosswindUpgrade>, IEffectHandler<FanOfBlades>, IEffectCastGuard<FanOfBlades>,
    IEffectHandler<FanOfBladesUpgrade>, IEffectHandler<DancingBlades>, IEffectCastGuard<DancingBlades>,
    IEffectHandler<ThousandCuts>, IEffectCastGuard<ThousandCuts>
{
    private const float BladeWindow = 0.3125f;
    private const float EchoDelay = 0.15f;
    private readonly Stat _bladeDuration = new(BladeWindow);
    private readonly Stat _echoDelay = new(EchoDelay);
    private readonly Stat _fanCount = new(5f);
    private readonly Stat _fanHits = new(1f);
    private readonly Stat _fanEcho = new(0f);
    private readonly Stat _fanStep = new(12f);
    private readonly Stat _fanWidth = new(0.24f);
    private readonly Stat _fanDamage = new(1.25f);
    private readonly Stat _threat = new(DancingBlades.ThreatRange);
    private BladeGesture? _gesture;
    private float _echoAt;
    private Vector3 _echoAim;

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

    internal CutSequence Cuts { get; }

    internal DervishCast(PlayerCombat player, EnemySystem enemies, SimulatedClock clock, IDomainEvents events)
    {
        _player = player;
        _enemies = enemies.Registry;
        Cuts = new CutSequence(player, enemies, events);
        _points = new EnemyPoint[_enemies.Capacity];
        _clock = clock;
        _events = events;
    }

    // Even an instant cooldown cannot overlap two gestures. Include the frame before retirement.
    internal static int FlightCapacity(WeaponSpec spec) =>
        3 * (1 + (int)MathF.Ceiling((spec.Range + ExtraReach) / (spec.ShotSpeed * Window)))
        + 14 * (1 + (int)MathF.Ceiling((spec.Range / spec.ShotSpeed + EchoDelay) / BladeWindow));

    internal bool IsCasting { get; private set; }

    internal void RefreshTargets(SkillRunner skills)
    {
        CombatBlackboard board = _player.Blackboard;
        bool fan = false, crosswind = false, cuts = false;
        for (int i = 0; i < skills.Count; i++)
        {
            var clauses = skills.SpecAt(i).Active.Trigger.Clauses;
            for (int j = 0; j < clauses.Count; j++)
            {
                fan |= clauses[j].IsFanGroup;
                cuts |= clauses[j].IsCutGroup;
                crosswind |= clauses[j].IsGroupOrBoss && !clauses[j].IsFanGroup && !clauses[j].IsCutGroup;
            }
        }
        if (cuts)
            TryPick(out _, out board.CutGroupSize, out board.HasEligibleCutBoss, cuts: true);
        if (crosswind)
            TryPick(out _, out board.WaveGroupSize, out board.HasEligibleWaveBoss);
        if (fan)
            TryPick(out _, out board.FanGroupSize, out board.HasEligibleFanBoss, fan: true);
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

        _gesture = null;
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

    public bool CanCast(ThousandCuts effect) =>
        !IsCasting && !Cuts.Active && TryPick(out _, out _, out _, cuts: true);

    public void Apply(ThousandCuts effect, object source)
    {
        if (!IsCasting && !Cuts.Active && TryPick(out var target, out _, out _, cuts: true))
            Begin(BladeGesture.Cuts, Cuts.Count, target);
    }

    public void Remove(ThousandCuts effect, object source) { }

    public bool CanCast(FanOfBlades effect) =>
        !IsCasting && TryPick(out _, out _, out _, fan: true);

    public bool CanCast(DancingBlades effect) =>
        !IsCasting && !_player.Dervish.Orbit.Active && Nearby(out _);

    public void Apply(FanOfBlades effect, object source)
    {
        if (!IsCasting && TryPick(out var target, out _, out _, fan: true))
            Begin(BladeGesture.Fan, (int)_fanCount.Value, target);
    }

    public void Apply(DancingBlades effect, object source)
    {
        if (!IsCasting && !_player.Dervish.Orbit.Active && Nearby(out var target))
            Begin(BladeGesture.Summon, _player.Dervish.Orbit.Count, target);
    }

    private void Begin(BladeGesture gesture, int count, Vector3 target)
    {
        _gesture = gesture;
        IsCasting = true;
        float duration = _bladeDuration.Value;
        _releaseAt = _clock.Now + duration;
        _player.Weapon.DelaySwing(duration);
        bool fan = gesture == BladeGesture.Fan;
        float radius = gesture == BladeGesture.Cuts ? Cuts.Radius : fan ? 0f : _player.Dervish.Orbit.Radius;
        _events.Publish(new BladeCastStarted(gesture, duration, count, target,
            fan ? FanStep : 2f * MathF.PI / count, radius));
    }

    public void Remove(FanOfBlades effect, object source) { }
    public void Remove(DancingBlades effect, object source) { }

    public void Apply(FanOfBladesUpgrade effect, object source)
    {
        if (effect.Rank == 2)
            _fanCount.Add(new Modifier(ModifierKind.Flat, 2f, source));
        else if (effect.Rank == 3)
            _fanHits.Add(new Modifier(ModifierKind.Flat, 2f, source));
        else
            _fanEcho.Add(new Modifier(ModifierKind.Flat, 1f, source));
    }

    public void Remove(FanOfBladesUpgrade effect, object source)
    {
        _fanCount.RemoveAll(source);
        _fanHits.RemoveAll(source);
        _fanEcho.RemoveAll(source);
    }

    private bool Nearby(out Vector3 target)
    {
        target = default;
        if (!CanAct)
            return false;
        Vector3 origin = _player.Blackboard.PlayerPosition;
        var reach = new AxeTargeting(_threat.Value);
        float nearest = _threat.Value;
        int id = int.MaxValue;
        foreach (var enemy in _enemies.Alive)
        {
            if (!Eligible(enemy, reach, out var point, straight: true))
                continue;
            float distance = Vector3.Distance(origin, point);
            if (distance < nearest || (distance == nearest && id != int.MaxValue && enemy.Id < id))
            {
                nearest = distance;
                target = point;
                id = enemy.Id;
            }
        }
        return id != int.MaxValue;
    }

    private Vector3 Direction(Vector3 target)
    {
        Vector3 delta = target - _player.Blackboard.PlayerPosition;
        return delta.LengthSquared() > 0f ? Vector3.Normalize(delta) : _player.FaceDirection ?? Vector3.UnitZ;
    }

    private float FanStep => _fanStep.Value * (MathF.PI / 180f);

    private void Volley(Vector3 aim, bool echo)
    {
        Vector3 side = new(aim.Z, 0f, -aim.X);
        int half = (int)_fanCount.Value / 2;
        for (int i = -half; i <= half; i++)
        {
            float angle = (i + (echo ? 0.5f : 0f)) * FanStep;
            Vector3 line = aim * MathF.Cos(angle) + side * MathF.Sin(angle);
            _player.Dervish.ReleaseFan(_player.Blackboard.PlayerPosition, line,
                _fanDamage.Value, _fanWidth.Value, (int)_fanHits.Value);
        }
    }

    internal void Tick(Func<Vector3, Vector3, float, float?> cover)
    {
        _cover = cover;
        if (Cuts.Active)
            Cuts.Tick(_clock.Now, this);
        // Already committed. Translate with the caster but keep the first volley's bearing.
        if (_echoAt > 0f && _clock.Now >= _echoAt)
        {
            _echoAt = 0f;
            Volley(_echoAim, true);
        }
        if (!IsCasting || _clock.Now < _releaseAt)
            return;

        IsCasting = false;
        // Reacquire from the release snapshot. Losing every target consumes the accepted cast only.
        if (_gesture == BladeGesture.Cuts)
        {
            bool ready = TryPick(out var centre, out _, out _, cuts: true);
            _events.Publish(new BladeCastEnded(BladeGesture.Cuts, ready));
            if (ready)
                Cuts.Start(centre, _releaseAt, _clock.Now, this);
            return;
        }
        if (_gesture == BladeGesture.Summon)
        {
            bool nearby = Nearby(out var threat);
            if (nearby)
                _player.Dervish.Orbit.Start(_player.Blackboard.PlayerPosition, Direction(threat), _player.Weapon.Damage.Value);
            _events.Publish(new BladeCastEnded(BladeGesture.Summon, nearby));
            return;
        }

        bool found = TryPick(out Vector3 target, out _, out _, _gesture == BladeGesture.Fan);
        if (_gesture == BladeGesture.Fan)
        {
            if (found)
            {
                _echoAim = Direction(target);
                Volley(_echoAim, false);
                if (_fanEcho.Value > 0f)
                    _echoAt = _clock.Now + _echoDelay.Value;
            }
            _events.Publish(new BladeCastEnded(BladeGesture.Fan, found));
            return;
        }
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
        _gesture = null;
        _echoAt = 0f;
        Cuts.Clear();
        _player.Blackboard.CutGroupSize = 0;
        _player.Blackboard.HasEligibleCutBoss = false;
        _player.Blackboard.FanGroupSize = 0;
        _player.Blackboard.HasEligibleFanBoss = false;
        _player.Blackboard.WaveGroupSize = 0;
        _player.Blackboard.HasEligibleWaveBoss = false;
    }

    private bool CanAct => !_player.IsDead && !_player.Dervish.InPassage && !_player.IsHeld;

    private bool Eligible(EnemyAgent enemy, AxeTargeting reach, out Vector3 point, bool straight = false)
    {
        Vector3 origin = _player.Blackboard.PlayerPosition;
        point = new Vector3(enemy.Position.X, origin.Y, enemy.Position.Z);
        if (!reach.CanLaunchAt(origin, enemy) || enemy.Health.IsInvulnerable)
            return false;
        if (_cover == null)
            return true;
        if (!straight)
            return HasPath(point, enemy.Spec.BodyRadius);
        return _cover(origin, point, _fanWidth.Value) is not float wall
            || wall > MathF.Max(0f, Vector3.Distance(origin, point) - enemy.Spec.BodyRadius);
    }

    internal bool CanCut(EnemyAgent enemy) => CanAct &&
        Eligible(enemy, new AxeTargeting(_player.Weapon.Range.Value), out _, straight: true);

    private bool TryPick(out Vector3 target, out int groupSize, out bool hasBoss, bool fan = false, bool cuts = false)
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
            if (!Eligible(enemy, reach, out Vector3 point, fan || cuts))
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

        if (!DensestPoint.TryPick(_points.AsSpan(0, count), origin, reach.Reach, cuts ? Cuts.Radius : _groupRadius.Value,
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
