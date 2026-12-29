using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;

namespace Soulvail.Tests;

// Same observable cues and decision clock for Core and Gamepad play.
// Only the continuous Ranger route can spend a roll on a short solo hop.
internal sealed class ArenaPilot
{
    private readonly RunSession _run;
    private readonly EnemySystem _enemies;
    private readonly string _style;
    private readonly bool _bow, _axes;
    private float _plant, _sidestep, _roll = float.PositiveInfinity;
    private RunState State => _run.State;
    private Vector2 _walk, _stick;
    private float _until, _decide, _focus;
    private int _id;
    private ArenaStrikeCue _strip;

    public ArenaPilot(RunSession run, EnemySystem enemies, DomainEventHub hub, string style)
    {
        _run = run;
        _enemies = enemies;
        _style = style;
        _axes = State.CharacterId.Value == "character.beastmaster";
        _bow = State.CharacterId.Value == "character.ranger";
        hub.Subscribe<EnemyTelegraph>(x =>
        {
            if (_enemies.Registry.TryGet(x.Id, out var a) && a.Spec.Behaviour != EnemyBehaviourKind.Boss &&
                (a.Position - State.PlayerPosition).Length() < 3 && a.Spec.Behaviour != EnemyBehaviourKind.Bulwark)
                _sidestep = State.Time + .5f;
        });
        hub.Subscribe<FissureArmed>(x =>
        {
            Evade(default, x.ArmSeconds);
            if (_bow && style is "normal" or "weak" or "bank" && x.ArmSeconds < 1)
                _roll = State.Time + .5f;
        });
        hub.Subscribe<LaneArmed>(x => Evade(new Vector2(-x.Direction.Y, x.Direction.X), x.ArmSeconds));
        hub.Subscribe<DuneclawArmed>(x => Evade(x.Move == DuneclawMove.Sweep ?
            Unit(Flat(State.PlayerPosition - x.Origin)) : default, x.Seconds, x.Move == DuneclawMove.Sweep));
        hub.Subscribe<ArenaStrikeCue>(x => _strip = x);
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
    private static Vector2 Unit(Vector2 p) => p.LengthSquared() < .001f ? Vector2.UnitX : Vector2.Normalize(p);

    private void Evade(Vector2 direction, float duration, bool away = false)
    {
        _until = State.Time + duration + .1f;
        Vector2 here = Flat(State.PlayerPosition);
        if (direction == default)
            direction = Open(here, default);
        else if (!away && Vector2.Dot(here, direction) > 0)
            direction = -direction;
        _walk = direction;
    }

    private Vector2 Open(Vector2 here, Vector2 prefer)
    {
        float best = float.NegativeInfinity;
        Vector2 result = default;
        for (int i = 0; i < 16; i++)
        {
            float angle = i * MathF.PI / 8;
            var step = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var end = here + step * 5;
            if (Math.Max(Math.Abs(end.X), Math.Abs(end.Y)) > 16.9f)
                continue;
            float score = 4 * Vector2.Dot(prefer, step) - .25f * end.Length();
            foreach (var actor in _enemies.Registry.Alive)
            {
                if (!actor.IsAlive)
                    continue;
                var delta = Flat(actor.Position) - here;
                float along = Vector2.Dot(step, delta);
                if (along > 0)
                    score -= 5 * Math.Max(0, actor.Spec.BodyRadius + 1.4f -
                        (delta - step * Math.Min(5, along)).Length());
            }
            if (score > best)
            {
                best = score;
                result = step;
            }
        }
        return result;
    }

    public Vector2 Move()
    {
        if (State.Time >= _roll)
        {
            _roll = float.PositiveInfinity;
            if (State.Time < _until && State.MovementSkillReadyCharges > 0)
                _run.MovementSkill();
        }
        if (State.Time < _decide)
            return _stick;
        bool novice = _style == "novice";
        _decide = State.Time + (novice ? .8f : .2f);
        _stick = Choose(novice) * (_style == "slow" ? .65f : 1);
        return _stick;
    }

    private Vector2 Choose(bool novice)
    {
        var here = Flat(State.PlayerPosition);
        if (_style == "still")
            return default;
        if (_style is "orbit" or "inner" or "outer")
        {
            float radius = _style == "inner" ? 8 : _style == "outer" ? 15 : 12;
            return Unit(new Vector2(-here.Y, here.X) + Unit(here) * (radius - here.Length()) * 2);
        }
        if (State.Time < _until && !novice)
            return _walk;
        if (_strip.Phase == StrikePhase.Warning && !novice)
        {
            var axis = _strip.Across ? Vector2.UnitY : Vector2.UnitX;
            float gap = Vector2.Dot(here - Flat(_strip.Centre), axis);
            if (Math.Abs(gap) < _strip.Width * .5f + .6f)
                return gap < 0 ? -axis : axis;
        }
        EnemyAgent target = null;
        float best = float.MaxValue, nearest = best;
        var close = Vector2.Zero;
        foreach (var a in _enemies.Registry.Alive)
        {
            if (!a.IsAlive || a.IsHidden)
                continue;
            var delta = Flat(a.Position) - here;
            float d = delta.Length();
            if (d < nearest)
            {
                nearest = d;
                close = delta;
            }
            float score = d;
            if (!novice)
            {
                if (a.Id == State.ArenaHuntTarget(0) || a.Id == State.ArenaHuntTarget(1))
                    score -= 30;
                if (ArenaRules.Support(a.Spec))
                    score -= 8;
                if (a.Behaviour is BulwarkBehaviour && !a.IsVulnerable)
                    score += 12;
                if (ArenaRules.Ranged(a.Spec))
                    score -= 4;
                if (a.Spec.Id.Value == "enemy.croaker")
                    score -= 6;
            }
            if (score < best)
            {
                target = a;
                best = score;
            }
        }
        if (_style == "kite")
        {
            // Keep a wide lane. Take short firing windows only when the
            // nearest body is outside melee and no warning demands a step.
            if (target != null && !target.IsHidden && State.Time >= _focus)
            {
                _run.FocusTarget(target.Position);
                _focus = State.Time + 1.5f;
            }
            if ((_bow || _axes) && _sidestep <= State.Time && nearest > 4 &&
                nearest < (_bow ? 11 : 7.5f))
            {
                if (State.Time > _plant + 2)
                    _plant = State.Time + .55f;
                if (State.Time < _plant)
                    return default;
            }
            return Unit(new Vector2(-here.Y, here.X) + Unit(here) * (12 - here.Length()) * 2);
        }
        if (target == null)
            return here.Length() > 2 ? -Unit(here) :
                State.ArenaPhase == ArenaRunPhase.Combat && State.ArenaWarnings == 0 ? Vector2.UnitX : default;
        var toward = Flat(target.Position) - here;
        if (!novice && (_id != target.Id || State.Time >= _focus))
        {
            _run.FocusTarget(target.Position);
            _id = target.Id;
            _focus = State.Time + 1.5f;
        }
        if (!novice && _style != "front" && target.Behaviour is BulwarkBehaviour && !target.IsVulnerable)
        {
            var flank = Unit(new Vector2(-toward.Y, toward.X));
            return toward.Length() > 1.75f ? Unit(toward) :
                Unit(flank + Unit(toward) * (toward.Length() - 1.2f));
        }
        if (!novice && _sidestep > State.Time)
            return Open(here, -Unit(close) + Unit(new Vector2(-close.Y, close.X)));
        float reach = _bow ? 11 : _axes ? 6.8f : 5;
        if ((_bow || _axes) && !novice)
        {
            if (State.Time < _plant)
                return default;
            if (nearest < reach && (nearest > 3 || State.Time > _plant + .85f))
            {
                if (toward.Length() > reach)
                    _run.ClearFocus();
                _plant = State.Time + .88f;
                return default;
            }
        }
        if (novice)
            return toward.Length() > reach ? Unit(toward) : default;
        if (nearest < (_bow || _axes ? 2.5f : 2.3f))
            return Open(here, -Unit(close) + .75f * Unit(new Vector2(-close.Y, close.X)));
        if (toward.Length() > reach)
            return Unit(toward);
        if (_bow || _axes)
            return default;
        var side = Unit(new Vector2(-toward.Y, toward.X));
        return Unit(side + Unit(toward) * (toward.Length() - 3.7f));
    }

    public static IEnumerable<SkillBranchSpec> Branches(ContentCatalog catalog, PathSpec path, RunState state)
    {
        catalog.TryGetTreeFor(state.CharacterId, out var tree);
        return state.PathId == default ? tree.Branches : tree.Branches.Concat(path.Skills.Select(s => s.Ranks));
    }
}
