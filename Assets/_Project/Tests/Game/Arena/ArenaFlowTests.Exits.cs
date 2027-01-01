using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;
using static Soulvail.Core.Combat.ArenaExits.Result;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [TestCase(true), TestCase(false)]
    public void ExitAwayAndTangent(bool away)
    {
        Floor();
        _world.MoveInput = Vector2.UnitX;
        _walker.Tick(.1f, Vector2.UnitX, null);
        var centre = away ? -Vector3.UnitX * 2 : Vector3.UnitZ * 2;
        Assert.AreEqual(Accepted, Ask(centre));
        Assert.AreEqual(1, Exits.Candidates);
        AuditWalk();
        for (int step = 1; step <= 30; step++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            BlastStep(.05f);
        }
        Assert.AreEqual(4.5, State.PlayerPosition.X, .00001);
        Assert.Greater(Vector3.Distance(State.PlayerPosition, centre), 2.995f);
    }

    [TestCase(true), TestCase(false)]
    public void ExitWarmPassage(bool dash)
    {
        Floor(-Vector3.UnitX * 3);
        _world.Dt = .05f;
        var actor = _enemies.SpawnSummon(new ContentId(dash ? "enemy.panther" : "enemy.bullfrog"),
            Vector3.UnitX * (dash ? -8 : -10));
        Until(() => actor.Behaviour is LungerBehaviour { State: LungerState.Windup } or
            ChaserBehaviour { State: ChaserState.Crouch });
        _world.PlayerPosition = dash ? Vector3.UnitZ * 3 : Vector3.Zero;
        Step();
        for (int i = 0; i < 32; i++)
            Landing(-12, 1);
        var exits = Exits;
        var clear = (Action)typeof(ArenaExits).GetMethod("Clear", Internal, null, Type.EmptyTypes, null)
            .CreateDelegate(typeof(Action), exits);
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), exits);
        bool ok = true;
        int calls = 0, trials = 0;
        _world.ClearApproach = (_, _, _) => { calls++; return true; };
        void Probe()
        {
            calls = 0;
            clear();
            ok &= Ask(State.PlayerPosition) == Accepted;
            trials = exits.Candidates;
            advance(.15);
            ok &= Ask(State.PlayerPosition, 2) == Accepted;
            trials += exits.Candidates;
            ok &= exits.Count == 2 && exits.Blocks(exits.Walk.End, .1f);
            clear();
        }
        AllocationAssert.None(Probe, 128);
        Assert.True(ok);
        Assert.AreEqual(32, Read<ProjectileSystem>("Projectiles").InFlightCount);
        TestContext.WriteLine($"passage dash={dash} joint trials={trials} queries={calls}");
    }

    [TestCase(false, false), TestCase(false, true), TestCase(true, false), TestCase(true, true)]
    public void ExitExtendPastFlight(bool dash, bool airborne)
    {
        Floor(-Vector3.UnitX * 3);
        _world.Dt = .05f;
        var actor = _enemies.SpawnSummon(new ContentId(dash ? "enemy.panther" : "enemy.bullfrog"),
            Vector3.UnitX * (dash ? -8 : -10));
        Until(() => actor.Behaviour is LungerBehaviour { State: LungerState.Windup } or
            ChaserBehaviour { State: ChaserState.Crouch });
        _world.PlayerPosition = dash ? Vector3.UnitZ * 3 : Vector3.Zero;
        Step();
        if (airborne)
            Until(() => actor.Behaviour is LungerBehaviour { State: LungerState.Dash } or
                ChaserBehaviour { State: ChaserState.Air });
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition));
        var a = Exits.Active[0];
        for (int i = 0; i < 3; i++)
            Step();
        var timer = actor.Blackboard.StateTimer;
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, 2));
        Assert.AreEqual(timer, actor.Blackboard.StateTimer);
        Assert.AreEqual(a, Exits.Active[0]);
        Assert.AreEqual(a.Impact + .15, Exits.Walk.Until, .00001);
        AuditWalk();
        Assert.True(Exits.Blocks(Exits.Walk.End, .1f));
    }

    [TestCase(false), TestCase(true)]
    public void ExitExtendAcrossPad(bool repair)
    {
        Floor(Vector3.UnitX * 9.5f);
        var pad = Vector3.UnitX * 16;
        _world.ClearApproach = (p, _, _) => !_pads.Contains(p) || p == pad;
        Step();
        if (repair)
        {
            Until(() => State.ArenaEnemyId(1) > 0);
            Step(State.ArenaEnemyId(1));
            Assert.Zero(State.ArenaEnemyId(1));
        }
        else
            Assert.AreEqual(1, State.ArenaWarnings);
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, seconds: 3));
        var a = Exits.Active[0];
        Step();
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, 2, 3));
        Assert.AreEqual(a, Exits.Active[0]);
        Assert.AreEqual(2, Exits.Count);
        AuditWalk();
        Until(() => State.ArenaEnemyId(1) > 0);
        Assert.AreEqual(5, State.EnemiesLeft);
    }

    // Exercise NextTime itself. Independently bound accumulated rounding by
    // counting additions, including any one-time recovery below the inner guard.
    [TestCase(1f, 0f), TestCase(323f, -.00465f), TestCase(323f, -.32299f)]
    [TestCase(323f, .32299f), TestCase(3600f, -3.599f), TestCase(3600f, 3.599f)]
    [TestCase(65536f, 0f), TestCase(1048576f, 0f), TestCase(16777216f, 0f)]
    [TestCase(float.MaxValue, 0f)]
    public void ExitClockRelease(float baseline, float offset)
    {
        Floor();
        var flow = Read<object>("Arena");
        var next = (Func<float, float, float>)flow.GetType().GetMethod("NextTime", Internal)
            .CreateDelegate(typeof(Func<float, float, float>), flow);
        var score = (ArenaScore)flow.GetType().GetField("_score", Internal).GetValue(flow);
        var elapsed = typeof(ArenaScore).GetField("_elapsed", Internal);
        float start = baseline + offset;
        float deadline = start + .9f;
        double deficit = Math.Max(0, baseline - Math.Max(.0099, baseline * .00099) - start);
        double rounding = (Math.Max(start, baseline) + 4d) / (1 << 24);
        foreach (int hz in new[] { 20, 30, 60, 90, 120, 144, 240, 0, -1, 64000 })
        {
            if (hz == 64000 && (baseline != 323 || offset != -.00465f))
                continue;
            elapsed.SetValue(score, (double)baseline);
            float now = start;
            int steps = 0;
            double wave = 0, powered = 0;
            float velocity = 0, z = 0;
            double worst = 0;
            while (now < deadline && wave < 1.5)
            {
                float dt = hz switch
                {
                    0 => steps % 2 == 0 ? 1f / 144 : .05f,
                    -1 => .001f + .001f * ((steps * 31 + 9) % 50),
                    _ => 1f / hz
                };
                now = next(now, dt);
                score.Advance(dt, false);
                wave += dt;
                steps++;
                worst = Math.Max(worst, now - (double)start - wave - deficit - steps * rounding);
                if (now >= deadline)
                    break;
                if (wave >= .4)
                {
                    velocity = Math.Min(3, velocity + dt * 50);
                    z += velocity * dt;
                    powered += dt;
                }
            }
            Assert.LessOrEqual(worst, .000001);
            Assert.GreaterOrEqual(z + .0005, Math.Max(0, powered - .03) * 3);
            if (baseline <= 323 && hz != 64000)
            {
                Assert.GreaterOrEqual(now, deadline);
                Assert.Greater(z, 1.095);
                // Even 1000 steps/s over the whole 1.5 s, the final
                // unflushed step and the full ramp still leave clearance.
                Assert.Greater((deadline - start - deficit - 1501 * rounding - .05 - .4 - .03) * 3, 1.095);
            }
            if (hz == 64000)
            {
                Assert.Less(wave, .60);
                Assert.Less(z, .6f);
            }
            TestContext.WriteLine($"clock={baseline:R} skew={offset:R} hz={hz} steps={steps} fire={now >= deadline} t={wave:F6} z={z:F6}");
        }
    }

    [TestCase(-1), TestCase(0), TestCase(1)]
    public void ExitLaneReleaseBoundary(int side)
    {
        Floor();
        var lanes = SystemOf<LaneSystem>("_lanes");
        float now = State.Time;
        float hp = State.PlayerHp;
        lanes.Open(Vector3.UnitX * -5, Vector3.UnitX, 12, .6f, .9f, 2, now);
        float deadline = now + .9f;
        var edge = new Vector3(0, 0, -.6f);
        var clear = new Vector3(0, 0, -.6001f);
        lanes.Tick(deadline - .00001f, side == -1 ? edge : clear, _combat);
        Assert.False(lanes.HasFiredAt(0));
        Assert.AreEqual(hp, State.PlayerHp);
        lanes.Tick(deadline, side == 0 ? edge : clear, _combat);
        Assert.True(lanes.HasFiredAt(0));
        lanes.Tick(deadline + .00001f, side == 1 ? edge : clear, _combat);
        Assert.AreEqual(side == 0 ? 2 : 0, hp - State.PlayerHp);
        Assert.AreEqual(Accepted, Ask());
        AuditWalk();
    }

    [TestCase("frog", 1.18f, .14f, 0f)]
    [TestCase("scorpion", 1.4f, 0f, .65f)]
    [TestCase("mossguard", 1.45f, -3f, 0f)]
    public void ExitOutsideCommittedShape(string name, float distance, float x, float z)
    {
        Floor();
        var actor = _enemies.SpawnSummon(new ContentId("enemy." + name), -distance * Vector3.UnitX);
        int warnings = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => warnings++);
        _world.Dt = .05f;
        Until(() => warnings == 1);
        _world.PlayerPosition = new Vector3(x, 0, z);
        Step();
        if (name == "scorpion")
            for (int i = 0; i < 5; i++)
                Step();
        var start = State.PlayerPosition;
        bool rear = x < 0;
        _world.ClearApproach = (p, q, _) => p.Z == q.Z && (rear ? p.X <= q.X : p.X >= q.X);
        var hp = State.PlayerHp;
        Assert.AreEqual(Accepted, Ask(start));
        AuditWalk();
        for (int i = 1; i <= 30; i++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (i == 8)
                _world.MoveInput = (rear ? -1 : 1) * Vector2.UnitX;
            Step();
        }
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.Greater(Vector3.Distance(State.PlayerPosition, start), 2.995f);
        Assert.AreEqual(1, warnings);
    }

    [TestCase(1), TestCase(-1)]
    public void ExitPartialAngularGap(int order)
    {
        Floor();
        Vector3 Ray(float degrees)
        {
            float angle = degrees * MathF.PI / 180;
            return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        }
        for (int i = 0; i < 8; i++)
            _enemies.SpawnSummon(new ContentId("enemy.frog"), Ray(order * i * 45 - 11.25f) * 2.6f);
        for (int i = 1; i <= 5; i++)
            _enemies.SpawnSummon(new ContentId("enemy.frog"), Ray(i * 45 + 11.25f) * 3.45f);
        Assert.AreEqual(13, _enemies.LivingCount());
        Vector3 second = Ray(-57) * 1.15f;
        Assert.Less(Vector3.Distance(3.21f * Ray(11.25f), second), 2.995f);
        Vector3 witness = Ray(12.4f);
        Assert.Greater(Vector3.Distance(3.21f * witness, second), 2.995f);
        foreach (var actor in _enemies.Registry.Alive)
            Assert.Greater(Vector3.Distance(actor.Position, witness * Math.Clamp(Vector3.Dot(actor.Position, witness), 0, 3.21f)), .935f);
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(Accepted, Ask(second, 2));
        AuditWalk();
        TestContext.WriteLine($"clipped gap end={Exits.Walk.End} trials={Exits.Candidates}");
    }

    [Test]
    public void ExitReverseBeforeDeadline()
    {
        Floor();
        _world.ClearApproach = Horizontal;
        Assert.AreEqual(Accepted, Ask(-1.5f * Vector3.UnitX));
        // Independent capped motor control. Coast east past x=2.25 then
        // release, brake and return. Both inequalities have slack.
        Assert.AreEqual(Accepted, Ask(3.55f * Vector3.UnitX, 2, 2));
        var w = Exits.Walk;
        Assert.Less(w.Pivot, Exits.Active[0].Impact);
        AuditWalk();
        Assert.Greater(w.At(Exits.Active[0].Impact).X, 1.495);
        Assert.Less(w.End.X, .555);
        Assert.True(Exits.Blocks(w.Turn, .1f));
    }

    [TestCase(1), TestCase(32)]
    public void ExitLateLandingBehindTheWalk(int count)
    {
        Floor();
        _world.ClearApproach = East;
        // Old d/1.5 bound starts at .6167 s, when x=.56. At this
        // early clock the upper guard limits lead to about .01 s.
        for (int i = 0; i < count; i++)
            Landing(.8f, 1);
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(count, Read<ProjectileSystem>("Projectiles").InFlightCount);
        AuditWalk();
        float hp = State.PlayerHp;
        var w = Exits.Walk;
        _world.Dt = .05f;
        for (int i = 1; i <= 30; i++)
        {
            _world.PlayerPosition = w.At(w.Depart - .4 + (i - 1) * .05);
            Step();
        }
        Assert.Zero(Read<ProjectileSystem>("Projectiles").InFlightCount);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    private delegate ArenaExits.Result Request(WorldSnapshot world, int wave, int ordinal, Vector3 centre, ArenaPlan.Explosive effect);
    private Request _reserve;
    private ArenaExits Exits => Read<ArenaExits>("DeathWarnings");
    private PlayerMotor _walker;
    private Func<RunState, WorldSnapshot, bool> _check;

    private void Floor(Vector3 start = default, float speed = 3)
    {
        Start();
        _world.PlayerPosition = start;
        _blocked = true;
        _world.Dt = .125f;
        _combat.Weapon.FireRate.Base = 0;
        Step();
        _blocked = false;
        BindExit();
        _walker.Speed.Base = speed;
    }

    private void BindExit()
    {
        _walker = Read<PlayerMotor>("Motor");
        _reserve = (Request)typeof(RunSession).GetMethod("ReserveExit", Internal).CreateDelegate(typeof(Request), _run);
        var flow = Read<object>("Arena");
        _check = (Func<RunState, WorldSnapshot, bool>)flow.GetType().GetMethod("CorridorClear", Internal)
            .CreateDelegate(typeof(Func<RunState, WorldSnapshot, bool>), flow);
    }

    private ArenaExits.Result Ask(Vector3 centre = default, int id = 1, float seconds = 1.5f, float radius = 2.5f) =>
        _reserve(_world, State.ArenaWave, id, centre, new ArenaPlan.Explosive(seconds, radius, 1.5f));

    private static bool Horizontal(Vector3 end, Vector3 start, float radius) =>
        end.Z == start.Z && radius == .495f;

    private static bool East(Vector3 end, Vector3 start, float radius) =>
        Horizontal(end, start, radius) && end.X >= start.X;

    private void AuditWalk()
    {
        var route = Exits.Walk;
        Assert.AreEqual(new Vector3(State.PlayerPosition.X, 0, State.PlayerPosition.Z), route.Start);
        foreach (var circle in Exits.Active)
        {
            var p = route.At(circle.Impact);
            double x = p.X - circle.Centre.X, z = p.Z - circle.Centre.Z;
            Assert.Greater(Math.Sqrt(x * x + z * z), circle.Radius + .495f);
        }
        var previous = route.Start;
        double dt = (route.Until - route.Depart) / 150;
        for (int i = 1; i <= 150; i++)
        {
            var p = route.At(route.Depart + i * dt);
            Assert.LessOrEqual(Vector3.Distance(p, previous), Math.Min(3, _walker.Speed.Value) * dt + .000005);
            Assert.LessOrEqual(Math.Max(Math.Abs(p.X), Math.Abs(p.Z)), 17.505f);
            previous = p;
        }
    }

    [TestCase(0f, false), TestCase(1f, false), TestCase(2f, false), TestCase(2.5f, false)]
    [TestCase(2.7f, false), TestCase(2.8f, true), TestCase(3f, true), TestCase(3.5f, true), TestCase(5f, true)]
    [TestCase(2.799065f, false), TestCase(2.7990654f, false), TestCase(2.7990656f, true)]
    public void ExitBudget(float speed, bool pass)
    {
        Floor(speed: speed);
        Assert.Zero(Exits.Count);
        Assert.False(_check(State, _world));
        var rng = _random.Capture();
        Assert.AreEqual(pass ? Accepted : NoWalk, Ask());
        Assert.AreEqual(rng, _random.Capture());
        if (!pass)
            return;
        AuditWalk();
        var walk = Exits.Walk;
        Assert.AreEqual(.4, walk.Depart - Exits.Active[0].Start, 1e-7);
        Assert.AreEqual(1.5, walk.Until - Exits.Active[0].Start);
        Assert.AreEqual(Math.Min(speed, 3) * 1.07, walk.End.X, .000001);
        Assert.LessOrEqual(walk.End.X, 3.3f);
        Assert.AreEqual(2.5f, Exits.Active[0].Radius);
        TestContext.WriteLine($"speed={speed:R} end={walk.End.X:R} gap={walk.End.X - 2.995f:R}");
    }

    [TestCase(0f), TestCase(.5f), TestCase(1f), TestCase(2f), TestCase(2.49f), TestCase(2.5f)]
    [TestCase(2.9f), TestCase(2.99499f), TestCase(2.995f), TestCase(2.99501f), TestCase(8f)]
    public void ExitOffset(float x)
    {
        Floor(new Vector3(x, 3, 0));
        Assert.AreEqual(Accepted, Ask(-Vector3.UnitY));
        Assert.AreEqual(x > 2.995f ? x : x + 3.21, Exits.Walk.End.X, .000001);
        AuditWalk();
    }

    [TestCase(17.505f, 0f), TestCase(-17.505f, 0f), TestCase(0f, 17.505f), TestCase(0f, -17.505f)]
    [TestCase(17.49f, 17.49f), TestCase(-17.49f, 17.49f), TestCase(17.49f, -17.49f), TestCase(-17.49f, -17.49f)]
    public void ExitEdges(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        Floor(p);
        Assert.AreEqual(Accepted, Ask(p));
        if (x != 0 && z != 0)
        {
            // Even grazing the other wall at 3.21 m leaves less than 2.995 m.
            Assert.AreEqual(NoWalk, Ask(p * .98f, 2));
            Assert.AreEqual(1, Exits.Count);
        }
        Assert.AreEqual(Accepted, Ask(p * .995f, 2));
        AuditWalk();
        TestContext.WriteLine($"({x},{z}) to {Exits.Walk.End}");
    }

    [Test]
    public void ExitInvalid()
    {
        Floor(new Vector3(17.506f, 0, 0));
        Assert.AreEqual(Invalid, Ask());
        _world.PlayerPosition = default;
        Step();
        Assert.AreEqual(Invalid, Ask(new Vector3(0, float.NaN, 0)));
        Assert.AreEqual(Invalid, Ask(new Vector3(float.PositiveInfinity, 0, 0)));
        Assert.AreEqual(Invalid, Ask(radius: float.NaN));
        Assert.AreEqual(Invalid, Ask(radius: -1));
        Assert.AreEqual(Invalid, Ask(seconds: float.PositiveInfinity));
        Assert.AreEqual(Invalid, Ask(seconds: -1));
        Assert.AreEqual(Invalid, Ask(id: 0));
        Assert.AreEqual(Inactive, _reserve(_world, 2, 1, default, default));
        _world.ClearApproach = null;
        Assert.AreEqual(Invalid, Ask());
        Assert.Zero(Exits.Count);
    }

    [Test]
    public void ExitOnlyLane()
    {
        Floor();
        // A post at x=1.5. Both endpoints clear even at exact tangency.
        float gap = .495f;
        _world.ClearApproach = (p, q, r) => East(p, q, r) && (p.X < 1.5f || gap > r);
        Assert.AreEqual(NoWalk, Ask());
        gap -= .001f;
        Assert.AreEqual(NoWalk, Ask());
        gap += .002f;
        Assert.AreEqual(Accepted, Ask());
        AuditWalk();
        Assert.Greater(gap, .495f);
        var locked = Exits.Active[0];
        gap = 0;
        Assert.False(_check(State, _world));
        Assert.AreEqual(NoWalk, Ask(default, 2));
        Assert.AreEqual(locked, Exits.Active[0]);
    }

    [TestCase(0f, 0f), TestCase(.001f, 0f), TestCase(1f, 1f), TestCase(2.5f, -2.5f)]
    [TestCase(4f, -4f), TestCase(0f, 6f), TestCase(6f, 0f), TestCase(0f, 3.2f)]
    public void ExitJoint(float x, float other)
    {
        var a = x * Vector3.UnitX;
        var b = other * Vector3.UnitX;
        Floor();
        Assert.AreEqual(Accepted, Ask(a));
        var first = Exits.Active[0];
        Assert.AreEqual(Accepted, Ask(b, 2));
        Assert.AreEqual(first, Exits.Active[0]);
        Assert.AreEqual(2, Exits.Active[1].Ordinal);
        var end = Exits.Walk.End;
        AuditWalk();
        TestContext.WriteLine($"A={x} B={other} end={end} candidates={Exits.Candidates}");
        Stop();
        Floor();
        Assert.AreEqual(Accepted, Ask(b, 2));
        Assert.AreEqual(Accepted, Ask(a));
        Assert.AreEqual(end, Exits.Walk.End);
        Assert.AreEqual(first, Exits.Active[0]);
    }

    [TestCase(-1), TestCase(1)]
    public void ExitIndependentSuccessIsInsufficient(int sign)
    {
        Floor();
        _world.ClearApproach = Horizontal;
        var a = sign * Vector3.UnitX;
        Assert.AreEqual(Accepted, Ask(a));
        Assert.AreEqual(NoWalk, Ask(-a, 2));
        Assert.AreEqual(1, Exits.Count);
        Assert.AreEqual(a, Exits.Active[0].Centre);
        AuditWalk();
    }

    [TestCase(0f), TestCase(1f / 60), TestCase(.1f), TestCase(.25f), TestCase(.5f)]
    [TestCase(.75f), TestCase(1f), TestCase(1.499f), TestCase(1.5f), TestCase(1.501f)]
    public void ExitStagger(float offset)
    {
        Floor();
        Assert.AreEqual(Accepted, Ask());
        var first = Exits.Active[0];
        var original = Exits.Walk;
        _world.PlayerPosition = original.At(first.Start + offset);
        _world.Dt = offset;
        if (offset > .4f)
        {
            _world.MoveInput = Vector2.UnitX;
            _walker.Tick(.1f, Vector2.UnitX, null);
        }
        Step();
        Assert.AreEqual(offset >= 1.5f ? 0 : 1, Exits.Count);
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, 2));
        var last = Exits.Active[Exits.Count - 1];
        Assert.AreEqual(first.Impact + offset, last.Impact, .000001);
        Assert.AreEqual(State.PlayerPosition, last.Centre);
        if (offset <= .4f)
            Assert.AreEqual(original.Depart, Exits.Walk.Depart);
        if (offset < 1.5f)
            Assert.AreEqual(first, Exits.Active[0]);
        AuditWalk();
        _world.Dt = 3;
        Step();
        Assert.Zero(Exits.Count);
    }

    [Test]
    public void ExitTurnAndContinue()
    {
        Floor();
        // Only a narrow east run to x=3.25, then north. B covers the first exit.
        _world.ClearApproach = (p, q, _) => p.Z == q.Z && p.X >= q.X && p.X <= 3.25f ||
            q.X >= 3 && p.X == q.X && p.Z > q.Z;
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(Accepted, Ask(new Vector3(3.09f, 0, 0), 2, 2.75f));
        var w = Exits.Walk;
        Assert.AreEqual(3.09, w.Turn.X, .00001);
        Assert.AreEqual(3.66, w.End.Z, .00001);
        Assert.Greater(w.At(w.Pivot + .5).Z, 1);
        AuditWalk();
        TestContext.WriteLine($"turn={w.Turn} end={w.End} candidates={Exits.Candidates}");

        var elbow = _world.ClearApproach;
        Stop();
        Floor();
        _world.ClearApproach = elbow;
        Assert.AreEqual(Accepted, Ask(new Vector3(3.09f, 0, 0), 2, 2.75f));
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(w, Exits.Walk);
        Assert.AreEqual(1, Exits.Active[0].Ordinal);
        AuditWalk();
    }

    [Test]
    public void ExitCapacityAndExpiry()
    {
        Floor();
        var due = new List<ArenaExits.Warning>();
        typeof(ArenaExits).GetProperty("Due", Internal).SetValue(Exits, (Action<ArenaExits.Warning>)due.Add);
        Assert.AreEqual(Accepted, Ask(id: 2));
        Assert.AreEqual(Duplicate, Ask(Vector3.UnitZ, 2));
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(Full, Ask(id: 3));
        var a = Exits.Active[0];
        var b = Exits.Active[1];
        foreach (float dt in new[] { 0f, -1, float.NaN, float.PositiveInfinity, .1f, .2f, .2f, .5f, .09999f, .00001f, .3999f })
        {
            _world.Dt = dt;
            Step();
            Assert.AreEqual(a, Exits.Active[0]);
            Assert.AreEqual(b, Exits.Active[1]);
            Assert.True(_check(State, _world));
            Assert.AreEqual(a.Start + .4f, Exits.Walk.Depart);
        }
        _world.Dt = .0002f;
        Step();
        CollectionAssert.AreEqual(new[] { a, b }, due);
        Assert.Zero(Exits.Count);
        Assert.AreEqual(Duplicate, Ask());
        Assert.AreEqual(Accepted, Ask(id: 3));
        Assert.AreEqual(3, Exits.Active[0].Ordinal);
    }

    [TestCase(1.5f), TestCase(1.4f), TestCase(1.2f), TestCase(1f), TestCase(.5f)]
    [TestCase(.4f), TestCase(.39999f), TestCase(0f), TestCase(-.01f)]
    public void ExitReactionIsSpentOnce(float remaining)
    {
        Floor();
        Assert.AreEqual(Accepted, Ask());
        var a = Exits.Active[0];
        var w = Exits.Walk;
        _world.Dt = 1.5f - remaining;
        _world.PlayerPosition = w.At(a.Impact - remaining);
        Step();
        if (remaining <= 0)
        {
            Assert.Zero(Exits.Count);
            return;
        }
        Assert.AreEqual(a, Exits.Active[0]);
        Assert.True(_check(State, _world));
        Assert.AreEqual(w, Exits.Walk);
        Assert.LessOrEqual(Vector3.Distance(State.PlayerPosition, w.End), remaining * 3 + .000001);
    }

    [Test]
    public void ExitSettingsAndControl()
    {
        var original = _catalog;
        try
        {
            var settings = ArenaBalance.Initial();
            settings.Effects = settings.Effects with
            {
                BlastWarningSeconds = 2,
                BlastRadiusMetres = 2,
                BlastReactionSeconds = .5f,
                BlastWalkMetresPerSecond = 2.5f
            };
            _catalog = ArenaDiskTests.WithBalance(original, settings);
            Floor(speed: 4);
            Assert.AreEqual(NoWalk, Ask()); // Older frozen geometry cannot borrow today's longer warning.
            Assert.AreEqual(Accepted, Ask(seconds: 2, radius: 2));
            Assert.AreEqual(2.5f, Exits.Walk.Speed);
            Assert.AreEqual(.5, Exits.Walk.Depart - Exits.Active[0].Start);
            Assert.AreEqual(3.675, Exits.Walk.End.X, .00001);
        }
        finally
        {
            _catalog = original;
        }
    }

    [TestCase(.1f), TestCase(2f)]
    public void ExitHold(float seconds)
    {
        Floor();
        _walker.Hold(seconds);
        Assert.AreEqual(seconds < .4f ? Accepted : NoWalk, Ask());
        if (seconds < .4f)
        {
            Assert.True(_walker.IsHeld);
            Assert.AreEqual(.4, Exits.Walk.Depart - Exits.Active[0].Start, .00001);
            AuditWalk();
            Stop();
            Floor();
            _walker.Hold(seconds);
        }
        Assert.AreEqual(Accepted, Ask(Vector3.UnitX * 5));
        Assert.AreEqual(Vector3.Zero, Exits.Walk.End);
        _world.Dt = .125f;
        Step();
        Assert.AreEqual(seconds > .125f, _walker.IsHeld);
        Assert.AreEqual(1, Exits.Count);
    }

    [Test]
    public void ExitCannotBorrowABuffOrIgnoreDrift()
    {
        Floor(speed: 2.7f);
        _walker.Speed.Add(new Modifier(ModifierKind.PercentMult, .5f, this));
        Assert.Greater(_walker.Speed.Value, 3);
        Assert.AreEqual(NoWalk, Ask());
        _walker.Speed.RemoveAll(this);
        _walker.Speed.Base = 3;
        _walker.AddDrift(Vector2.UnitY);
        Assert.AreEqual(ForcedMotion, Ask());
        _walker.Tick(.05f, default, null);
        Assert.AreEqual(ForcedMotion, Ask());
        _walker.Tick(.05f, default, null);
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(3, Exits.Walk.Speed);
    }

    [Test]
    public void ExitSlowAndDash()
    {
        Floor();
        _walker.Speed.Add(new Modifier(ModifierKind.PercentMult, -.1f, this));
        Assert.AreEqual(NoWalk, Ask());
        _walker.Speed.RemoveAll(this);
        _run.MovementSkill();
        Step();
        Assert.True(_combat.Charge.IsActive);
        Assert.AreEqual(ForcedMotion, Ask());
        Until(() => !_combat.Charge.IsActive);
        Assert.False(_combat.Charge.IsReady);
        Assert.AreEqual(Accepted, Ask());
    }

    [TestCase("scorpion"), TestCase("frog"), TestCase("pitcher"), TestCase("bullfrog")]
    [TestCase("mossguard"), TestCase("viper"), TestCase("scorpling"), TestCase("shaman")]
    public void ExitLivingAndReturned(string name)
    {
        Floor();
        var id = new ContentId("enemy." + name);
        var body = _enemies.SpawnSummon(id, Vector3.UnitX * 1.6f);
        _world.ClearApproach = East;
        Assert.AreEqual(NoWalk, Ask());
        _enemies.Haste(body.Id, .15f, 4);
        _enemies.Slow(body.Id, .1f, 1);
        _enemies.Root(body.Id, .5f);
        _enemies.Stun(body.Id, .5f);
        Assert.AreEqual(NoWalk, Ask());
        var old = body.Id;
        Pierce(old);
        Assert.AreEqual(Accepted, Ask());
        _enemies.Despawn(old);
        Assert.IsNull(_enemies.SpawnSummon(id, Vector3.UnitX * 2));
        var fresh = _enemies.SpawnSummon(id, -Vector3.UnitX * 6);
        Assert.AreNotEqual(old, fresh.Id);
        Assert.AreEqual(1, Exits.Count);
        Assert.True(_check(State, _world));
    }

    [Test]
    public void ExitIngestsOutstandingKnockback()
    {
        Floor();
        _world.ClearApproach = East;
        var body = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 5);
        _world.EnemyCount = 0;
        ref var sense = ref _world.AddEnemy();
        sense.Id = body.Id;
        sense.Position = body.Position;
        sense.RemainingShove = 2;
        _run.Tick(_world);
        Assert.AreEqual(NoWalk, Ask());
        sense.RemainingShove = 0;
        _run.Tick(_world);
        Assert.AreEqual(Accepted, Ask());
        AuditWalk();
    }

    [Test]
    public void ExitMovingAndShove()
    {
        Floor();
        var body = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 1.6f);
        _world.ClearApproach = East;
        Assert.AreEqual(NoWalk, Ask());
        Positions(body, Vector3.UnitX * 4.5f, null, default);
        _enemies.Haste(body.Id, .3f, 4);
        Assert.AreEqual(Accepted, Ask());
        Assert.False(State.CanShove(body.Id, body.Position, 2));
        Positions(body, new Vector3(3.21f + .495f + body.Spec.BodyRadius * 1.1f + .001f, 0, 0), null, default, .1f);
        Assert.AreEqual(Vector3.Zero, _intents.EnemyMoves.Single(m => m.Id == body.Id).Velocity);
        Positions(body, Vector3.UnitX * 9, null, default);
        Assert.AreNotEqual(Vector3.Zero, _intents.EnemyMoves.Single(m => m.Id == body.Id).Velocity);
        Assert.True(State.CanShove(body.Id, body.Position, 1));
    }

    private void Landing(float x, float delay, float radius = .1f, ShotSide side = ShotSide.AtPlayer, int source = 1)
    {
        var p = x * Vector3.UnitX;
        var shot = new Projectile(new ContentId("enemy.pitcher"), source, p + 10 * Vector3.UnitZ,
            p, 10 / delay, radius, 1, side);
        Read<ProjectileSystem>("Projectiles").Fire(shot, State.Time);
    }

    [TestCase(0f, .1f, true), TestCase(1.5f, .1f, true), TestCase(1.5f, .93f, false)]
    [TestCase(.1f, 1.45f, true), TestCase(3.21f, 1.499f, false), TestCase(3.21f, 1.501f, false)]
    [TestCase(3.21f, 3f, true), TestCase(-2f, .93f, true)]
    public void ExitLandingTime(float x, float time, bool allowed)
    {
        Floor();
        _world.ClearApproach = East;
        var shooter = _enemies.Spawn(new ContentId("enemy.pitcher"), Vector3.UnitZ * 10);
        Landing(x, time, source: shooter.Id);
        Pierce(shooter.Id);
        _enemies.Despawn(shooter.Id);
        _enemies.SpawnSummon(new ContentId("enemy.frog"), -Vector3.UnitZ * 10);
        Landing(0, .1f, 5, ShotSide.AtEnemies);
        Assert.AreEqual(allowed ? Accepted : NoWalk, Ask());
        Assert.AreEqual(2, Read<ProjectileSystem>("Projectiles").InFlightCount);
    }

    [TestCase(false), TestCase(true)]
    public void ExitVolley(bool close)
    {
        Floor();
        _world.ClearApproach = Horizontal;
        var shots = Read<ProjectileSystem>("Projectiles");
        for (int i = 0; i < shots.Capacity; i++)
            Landing(close && i == shots.Capacity - 1 ? 2 : -2, 1.1f);
        Assert.AreEqual(shots.Capacity, shots.InFlightCount);
        Assert.AreEqual(close ? NoWalk : Accepted, Ask());
        Assert.AreEqual(shots.Capacity, shots.InFlightCount);
        if (!close)
            AuditWalk();
    }

    [Test]
    public void ExitEquivalentThreatOrders()
    {
        ArenaWalk expected = default;
        int tried = 0;
        foreach (int sign in new[] { 1, -1, 1 })
        {
            Floor();
            var rng = _random.Capture();
            foreach (int side in new[] { sign, -sign })
            {
                _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * (side * 2));
                Landing(side * 1.5f, .93f);
            }
            _world.ClearApproach = Horizontal;
            Assert.AreEqual(NoWalk, Ask());
            Assert.Zero(Exits.Count);
            _world.ClearApproach = (_, _, _) => true;
            Assert.AreEqual(Accepted, Ask());
            Assert.True(_check(State, _world));
            AuditWalk();
            if (tried != 0)
            {
                Assert.AreEqual(expected, Exits.Walk);
                Assert.AreEqual(tried, Exits.Candidates);
            }
            expected = Exits.Walk;
            tried = Exits.Candidates;
            Assert.AreEqual(rng, _random.Capture());
            Stop();
        }
    }

    [TestCase("frog", 1.18f), TestCase("scorpion", 1.4f), TestCase("mossguard", 1.45f)]
    [TestCase("pitcher", 11f), TestCase("bullfrog", 4f), TestCase("panther", 5f)]
    public void ExitRefuseThenRecover(string name, float distance)
    {
        Floor();
        var actor = _enemies.SpawnSummon(new ContentId("enemy." + name), -distance * Vector3.UnitX);
        int warnings = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => warnings++);
        _world.Dt = .05f;
        Assert.AreEqual(Accepted, Ask(seconds: 2));
        var promise = Exits.Active[0];
        for (int i = 0; i < 10; i++)
            Step();
        Assert.Zero(warnings);
        Assert.AreEqual(promise, Exits.Active[0]);
        Until(() => warnings > 0);
        Assert.AreEqual(1, warnings);
    }

    [TestCase("frog", 1.18f), TestCase("scorpion", 1.4f), TestCase("mossguard", 1.45f)]
    [TestCase("pitcher", 11f), TestCase("bullfrog", 4f), TestCase("panther", 5f)]
    public void ExitPreserveCommitment(string name, float distance)
    {
        Floor();
        var actor = _enemies.SpawnSummon(new ContentId("enemy." + name), -distance * Vector3.UnitX);
        int warnings = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => warnings++);
        _world.Dt = .05f;
        Until(() => warnings == 1);
        float timer = actor.Blackboard.StateTimer;
        Assert.AreEqual(name == "panther" ? Accepted : NoWalk, Ask(seconds: 2));
        Assert.AreEqual(timer, actor.Blackboard.StateTimer);
        Assert.AreEqual(1, warnings);
        Assert.AreEqual(name == "panther" ? 1 : 0, Exits.Count);
        if (name == "panther")
        {
            AuditWalk();
            Assert.True(Exits.Blocks(-Vector3.UnitZ * 2, .4f));
            Assert.True(Exits.Blocks(Vector3.UnitX * 4, .4f));
        }
        Step();
        Assert.Greater(actor.Blackboard.StateTimer, timer);
    }

    [TestCase(1f / 60), TestCase(1f / 30), TestCase(.125f), TestCase(3f)]
    public void ExitClock(float dt)
    {
        Floor();
        Assert.AreEqual(Accepted, Ask(seconds: 1.75f));
        Assert.AreEqual(Accepted, Ask(id: 2));
        Assert.AreEqual(2, Exits.Active[0].Ordinal);
        double elapsed = 0;
        var rng = _random.Capture();
        _world.Dt = dt;
        while (elapsed < 1.75)
        {
            elapsed += dt;
            Step();
            Assert.AreEqual(elapsed >= 1.75 ? 0 : elapsed >= 1.5 ? 1 : 2, Exits.Count);
            if (Exits.Count == 1)
                Assert.AreEqual(1, Exits.Active[0].Ordinal);
        }
        Assert.AreEqual(default(ArenaWalk), Exits.Walk);
        Assert.AreEqual(rng, _random.Capture());
    }

    [TestCase(false), TestCase(true)]
    public void ExitPadsAndRepair(bool alternative)
    {
        Floor(Vector3.UnitX * 9.5f);
        // Longer frozen cue reaches the pads. At 1.5 s the native 6 m floor already wins.
        var blocked = Vector3.UnitX * 16;
        var alt = -blocked;
        _world.ClearApproach = (p, _, _) => !_pads.Contains(p) || p == blocked || alternative && p == alt;
        var log = new List<ArenaWarning>();
        _hub.Subscribe<ArenaWarning>(w => log.Add(w));
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, seconds: 3));
        Assert.True(Exits.Blocks(blocked, .44f));
        Assert.False(Exits.Blocks(alt, .44f));
        var rng = _random.Capture();
        for (int i = 0; i < 10; i++)
            Step();
        if (alternative)
        {
            Assert.AreEqual(alt, log[0].Position);
            int old = State.ArenaEnemyId(1);
            Assert.Positive(old);
            Step(old);
            Assert.False(_enemies.Registry.TryGet(old, out _));
            Assert.Zero(State.ArenaEnemyId(1));
            Assert.AreEqual(1, Exits.Count);
            Until(() => State.ArenaEnemyId(1) > old);
            Assert.AreEqual(1, _enemies.LivingCount());
        }
        else
        {
            Assert.IsEmpty(log);
            Assert.Zero(State.ArenaWarnings);
            Until(() => State.ArenaEnemyId(1) > 0);
            Assert.Zero(Exits.Count);
            Assert.AreEqual(blocked, log[0].Position);
        }
        Assert.AreEqual(rng, _random.Capture());
        Assert.AreEqual(5, State.EnemiesLeft);
    }

    [Test]
    public void ExitExistingPadKeepsTime()
    {
        Floor(Vector3.UnitX * 9.5f);
        var pad = Vector3.UnitX * 16;
        _world.ClearApproach = (p, _, _) => !_pads.Contains(p) || p == pad;
        int opened = 0;
        _hub.Subscribe<ArenaWarning>(w => { if (w.Progress == 0) opened++; });
        Step();
        Assert.AreEqual(1, State.ArenaWarnings);
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition, seconds: 3));
        Assert.False(Exits.Blocks(pad, .44f));
        for (int i = 0; i < 7; i++)
            Step();
        Assert.Zero(State.ArenaEnemyId(1));
        Step();
        Assert.Positive(State.ArenaEnemyId(1));
        Assert.AreEqual(1, opened);
        Assert.AreEqual(1, Exits.Count);
    }

    [TestCase("finish"), TestCase("end"), TestCase("defeat"), TestCase("hunt"), TestCase("expiry")]
    [TestCase("last"), TestCase("simultaneous")]
    public void ExitRetire(string edge)
    {
        if (edge is "hunt" or "expiry")
        {
            Reach(11, edge == "hunt" ? ArenaObjective.Hunt : ArenaObjective.Survival);
            _combat.Weapon.FireRate.Base = 0;
            _world.Dt = .125f;
            if (edge == "hunt")
                Until(() => State.ArenaHuntTarget(1) > 0);
            else
            {
                Until(() => State.ArenaReleased > 0);
                _blocked = true;
                while (State.ArenaSurvivalRemaining > _world.Dt)
                {
                    _combat.Health.Heal(100);
                    Step();
                }
                _blocked = false;
            }
            BindExit();
        }
        else
            Floor();

        if (edge is "last" or "simultaneous")
        {
            Until(() => State.ArenaReleased == 5);
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive && actor.Id != State.ArenaEnemyId(5))
                    Pierce(actor.Id);
            Step();
            Assert.AreEqual(1, State.EnemiesLeft);
        }
        var exits = Exits;
        Assert.AreEqual(Accepted, Ask(State.PlayerPosition));
        if (edge == "hunt")
        {
            Pierce(State.ArenaHuntTarget(0));
            Pierce(State.ArenaHuntTarget(1));
        }
        if (edge is "last" or "simultaneous")
        {
            Pierce(State.ArenaEnemyId(5));
            Assert.AreEqual(1, exits.Count);
        }
        if (edge is "defeat" or "simultaneous")
            LethalShot();
        if (edge == "end")
            _run.End();
        else if (edge == "finish")
            Assert.True(_run.FinishArena(true, true));
        else
            Step();
        Assert.Zero(exits.Count);
        Assert.False(exits.Blocks(State.PlayerPosition, 10));
        if (edge is "last" or "hunt" or "expiry")
        {
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            if (_run.OpeningRecorder != null)
                Accept();
            Until(() => State.ArenaPhase == ArenaRunPhase.Combat);
            Assert.Zero(Exits.Count);
        }
        if (edge is "defeat" or "simultaneous")
            Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        _run.End();
        _run.End();
        Assert.Zero(exits.Count);
    }

    [TestCase("ranger", 3.2f), TestCase("beastmaster", 3.1f), TestCase("dervish", 3.1f)]
    public void ExitNativeReversal(string hero, float speed)
    {
        Start(hero: hero);
        BindExit();
        _combat.Weapon.FireRate.Base = 0;
        _world.MoveInput = Vector2.UnitX;
        _world.Dt = .1f;
        Step();
        Assert.AreEqual(speed, _walker.Speed.Value, .0001f);
        Assert.AreEqual(speed, _walker.Velocity.X, .0001f);
        Assert.AreEqual(Accepted, Ask(Vector3.UnitX * 2));
        Assert.AreEqual(2, Exits.Candidates);
        Assert.AreEqual(3, Exits.Walk.Speed);
        AuditWalk();
        for (int step = 0; step < 30; step++)
        {
            _walker.Tick(.05f, step < 8 ? Vector2.UnitX : -Vector2.UnitX * (3 / speed), null);
            _world.PlayerPosition += _walker.Velocity * .05f;
        }
        Assert.Less(_world.PlayerPosition.X, -.995f);
        TestContext.WriteLine($"{hero} speed={speed} capped={Exits.Walk.End.X:R} motor={_world.PlayerPosition.X:R}");
    }

    [TestCase(1), TestCase(-1)]
    public void ExitBetweenOccupiedHeadings(int sign)
    {
        Floor();
        // Eight 0.935 m exclusions at 2.6 m leave about 2.84 degrees
        // between their angular shadows. The fixed headings all miss.
        float radius = .495f + 1.1f * .4f;
        float half = MathF.Asin(radius / 2.6f);
        Assert.Less(half, MathF.PI / 8);
        Assert.Greater(half, MathF.PI / 16);
        for (int i = 0; i < 8; i++)
        {
            float angle = sign * i * MathF.PI / 4 - MathF.PI / 16;
            var at = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 2.6f;
            Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), at));
        }
        int queries = 0;
        _world.ClearApproach = (_, _, _) => { queries++; return true; };
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(34, Exits.Candidates);
        Assert.AreEqual(2, queries);
        AuditWalk();
        var end = Exits.Walk.End;
        Assert.AreEqual(Math.PI / 16, Math.Atan2(end.Z, end.X), .00001);
        foreach (var actor in _enemies.Registry.Alive)
        {
            var axis = Vector3.Normalize(end);
            float along = Math.Clamp(Vector3.Dot(axis, actor.Position), 0, end.Length());
            Assert.Greater(Vector3.Distance(along * axis, actor.Position), radius);
        }
        TestContext.WriteLine($"gap end={end} trials={Exits.Candidates} queries={queries}");
    }

    [TestCase(1), TestCase(-1)]
    public void ExitBrakeThenThreadGap(int sign)
    {
        Floor();
        _walker.Tick(.05f, Vector2.UnitX * .1f, null);
        // .3 m/s through reaction, then .008 s at half that speed.
        Vector3 bend = Vector3.UnitX * .1212f;
        for (int i = 0; i < 8; i++)
        {
            float angle = sign * i * MathF.PI / 4 - MathF.PI / 16;
            Vector3 at = bend + new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 2.6f;
            Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), at));
        }
        Assert.AreEqual(Accepted, Ask());
        AuditWalk();
        var w = Exits.Walk;
        Assert.Less(Vector3.Distance(bend, w.At(w.Depart + .408)), .00001);
        Assert.AreEqual(35, Exits.Candidates);
        var leg = w.End - bend;
        Assert.AreEqual(Math.PI / 16, Math.Atan2(leg.Z, leg.X), .00001);
        Assert.True(Exits.Blocks(bend, .1f));
        Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), bend + leg * .8f));
        TestContext.WriteLine($"moving gap end={w.End} trials={Exits.Candidates}");
    }

    [TestCase(1, 0), TestCase(-1, 0), TestCase(0, 1), TestCase(0, -1)]
    public void ExitReverseFromPerimeter(int x, int z)
    {
        Vector3 normal = new(x, 0, z);
        Floor(normal * 16.8f);
        _walker.Tick(.1f, new Vector2(x, z), null);
        Assert.AreEqual(Accepted, Ask(normal * 17.5f));
        var w = Exits.Walk;
        Assert.AreEqual(17.505, Vector3.Dot(normal, w.At(w.Depart + .4)), .00001);
        Assert.AreEqual(14.475, Vector3.Dot(normal, w.End), .00001);
        Assert.True(Exits.Blocks(normal * 17.5f, 0));
        AuditWalk();
    }

    [TestCase(false, false), TestCase(true, false), TestCase(true, true)]
    public void ExitMovingPressureAndRecovery(bool crowd, bool reverse)
    {
        Floor();
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
        {
            // Stagger the ring so a 5.25 m coast is clear when terrain reopens.
            float angle = (i + .5f) * 2 * MathF.PI / ArenaRules.BodyLimit;
            Vector3 at = crowd ? Vector3.UnitX * 1.32f + new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 4.8f
                : new Vector3(i - 9, 0, 10);
            Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), at));
        }
        for (int i = 0; i < 32; i++)
            Landing(-12, 1);
        Assert.AreEqual(18, _enemies.LivingCount());
        Assert.AreEqual(32, Read<ProjectileSystem>("Projectiles").InFlightCount);
        _walker.Tick(.1f, Vector2.UnitX, null);
        var exits = Exits;
        var clear = (Action)typeof(ArenaExits).GetMethod("Clear", Internal, null, Type.EmptyTypes, null)
            .CreateDelegate(typeof(Action), exits);
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), exits);
        int queries = 0, max = 0, refused = 0, recovered = 0, trials = 0;
        bool open = true, ok = true;
        _world.ClearApproach = (p, q, _) =>
        {
            queries++;
            return open || p == q || q == Vector3.Zero && p.X < 2;
        };
        void Probe()
        {
            clear();
            ok &= Ask(reverse ? Vector3.UnitX * 2 : Vector3.UnitZ * 5) == Accepted;
            var previous = exits.Walk;
            if (reverse)
                advance(.05);
            open = false;
            queries = 0;
            if (Ask(Vector3.UnitZ * -5, 2, 1.75f) == NoWalk)
                refused++;
            max = Math.Max(max, queries);
            trials = exits.Candidates;
            ok &= exits.Count == 1 && exits.Walk.Until == previous.Until;
            open = true;
            if (Ask(Vector3.UnitZ * -5, 2, 1.75f) == Accepted)
                recovered++;
            ok &= exits.Count == 2 && exits.Candidates == 1;
            advance(1.5);
            ok &= exits.Count == 1;
            advance(reverse ? 1.81 : 1.75);
            ok &= exits.Count == 0;
            clear();
        }
        AllocationAssert.None(Probe, 128);
        Assert.True(ok);
        Assert.AreEqual(129, refused);
        Assert.AreEqual(129, recovered);
        Assert.AreEqual(reverse ? 143 : crowd ? 142 : 106, trials);
        Assert.LessOrEqual(max, 1 + 1 + 8 * 2 + 2 + 32 * 2 + 64 * 3 + (crowd ? 36 * 2 : 0) + (reverse ? 2 : 0));
        TestContext.WriteLine($"moving trials={trials} queries={max} refused={refused} recovered={recovered}");
    }

    [Test]
    public void ExitCrowdMaximum()
    {
        Floor();
        Assert.AreEqual(Accepted, Ask());
        var exits = Exits;
        var earlier = exits.Walk;
        _world.Dt = .05f;
        _blocked = true;
        Step();
        _blocked = false;
        Assert.Zero(State.ArenaWarnings);
        // Force all continuation, strip, straight, pivot and silhouette
        // candidates to fail. The extra occupancy is synthetic.
        SystemOf<LaneSystem>("_lanes").Open(Vector3.UnitZ * 10, Vector3.UnitX, 4, 1, 1, 2, State.Time);
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
        {
            float angle = 2 * MathF.PI * i / ArenaRules.BodyLimit;
            // Even the east body has to clear the original 3.21 m walk.
            Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"),
                new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 4.3f));
        }
        Assert.AreEqual(ArenaRules.BodyLimit, _enemies.LivingCount());
        int queries = 0, refused = 0;
        _world.ClearApproach = (p, q, _) => { queries++; return p == q; };
        void Probe()
        {
            queries = 0;
            if (Ask(id: 2, seconds: 2) == NoWalk)
                refused++;
        }
        AllocationAssert.None(Probe, 128);
        Assert.AreEqual(129, refused);
        Assert.AreEqual(135, exits.Candidates);
        Assert.AreEqual(earlier.End, exits.Walk.End);
        Assert.AreEqual(earlier.Until, exits.Walk.Until);
        Assert.AreEqual(1, exits.Count);
        TestContext.WriteLine($"crowd trials={exits.Candidates} queries={queries}");
    }

    [Test]
    public void ExitWarmMaximum()
    {
        Floor();
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
            _enemies.SpawnSummon(new ContentId(i % 2 == 0 ? "enemy.frog" : "enemy.pitcher"),
                new Vector3(i - 9, 0, 10));
        var shots = Read<ProjectileSystem>("Projectiles");
        for (int i = 0; i < shots.Capacity; i++)
            Landing(-12, 1);
        Assert.AreEqual(18, _enemies.LivingCount());
        Assert.AreEqual(64, shots.InFlightCount);
        var exits = Exits;
        var clear = (Action)typeof(ArenaExits).GetMethod("Clear", Internal, null, Type.EmptyTypes, null)
            .CreateDelegate(typeof(Action), exits);
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), exits);
        bool last = true, ok = true;
        _world.ClearApproach = (p, q, r) =>
            p == q || p.X > q.X && p.Z < q.Z && Math.Abs(p.X + p.Z) < .001f &&
            (q == Vector3.Zero ? p.Length() <= 3.25f : last);
        int tried = 0;
        void Probe()
        {
            clear();
            ok &= Ask() == Accepted;
            ok &= Ask(id: 2, seconds: 2.75f) == Accepted;
            tried = exits.Candidates;
            ok &= _check(State, _world);
            advance(1.5);
            ok &= exits.Count == 1;
            advance(2.75);
            ok &= exits.Count == 0;
            last = false;
            ok &= Ask(id: 3) == Accepted;
            ok &= Ask(id: 4, seconds: 2.75f) == NoWalk;
            ok &= exits.Count == 1;
            clear();
            clear();
            last = true;
        }
        AllocationAssert.None(Probe, 128);
        Assert.AreEqual(97, tried);
        Assert.True(ok);
    }

    [Test]
    public void ExitStaggerReversal()
    {
        Floor();
        _world.ClearApproach = Horizontal;
        Assert.AreEqual(Accepted, Ask());
        var first = Exits.Active[0];
        _world.Dt = .75f;
        _world.PlayerPosition = .96f * Vector3.UnitX;
        _world.MoveInput = Vector2.UnitX;
        Step();
        Assert.AreEqual(Accepted, Ask(Vector3.UnitX * 4.2f, 2));
        var w = Exits.Walk;
        Assert.AreEqual(first.Impact, w.Pivot);
        Assert.AreEqual(3.09, w.Turn.X, .00001);
        Assert.AreEqual(.93, w.End.X, .00001);
        Assert.AreEqual(4.2, Exits.Active[1].Centre.X, .00001);
        AuditWalk();
        _world.PlayerPosition = w.Turn;
        Step();
        Assert.AreEqual(1, Exits.Count);
        Assert.AreEqual(2, Exits.Active[0].Ordinal);
        _world.PlayerPosition = w.End;
        Step();
        Assert.Zero(Exits.Count);
    }

    [Test]
    public void ExitEarlierDeadlineCannotBorrowTime()
    {
        Floor();
        _world.ClearApproach = East;
        Assert.AreEqual(Accepted, Ask());
        var promise = Exits.Active[0];
        _world.Dt = 1.25f;
        Step(); // Choosing to stand still has spent the available walk.
        Assert.AreEqual(NoWalk, Ask(Vector3.UnitZ * 10, 2));
        Assert.AreEqual(promise, Exits.Active[0]);
        Assert.AreEqual(1, Exits.Count);
        _world.Dt = .25f;
        Step();
        Assert.Zero(Exits.Count);
    }

    [Test]
    public void ExitDistantAimAndExpiredLane()
    {
        Floor();
        var lanes = SystemOf<LaneSystem>("_lanes");
        lanes.Open(Vector3.UnitZ * 10, Vector3.UnitX, 4, 1, .2f, 2, State.Time);
        Assert.AreEqual(Accepted, Ask());
        Assert.AreEqual(1, lanes.ActiveCount);
        AuditWalk();
        Until(() => lanes.ActiveCount == 0);
        Assert.True(_check(State, _world));
        Until(() => Exits.Count == 0);
        Assert.AreEqual(Accepted, Ask(id: 2));
        var harmless = _enemies.SpawnSummon(new ContentId("enemy.pitcher"), -13.9f * Vector3.UnitX);
        int cues = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => cues++);
        Step();
        Step();
        Assert.AreEqual(SpitterState.Aim, ((SpitterBehaviour)harmless.Behaviour).State);
        Assert.AreEqual(1, cues);
        Assert.True(_check(State, _world));
    }

    [Test]
    public void ExitStaticAndParallelShots()
    {
        Floor(speed: 0);
        _world.ClearApproach = (p, q, _) => p == q;
        var shots = Read<ProjectileSystem>("Projectiles");
        shots.Fire(new Projectile(new ContentId("enemy.pitcher"), 4, -Vector3.UnitX * 5,
            Vector3.UnitX * 5, 10, .25f, 10), State.Time);
        Assert.AreEqual(NoWalk, Ask(Vector3.UnitZ * 2.995f));
        Assert.AreEqual(Accepted, Ask(Vector3.UnitZ * 2.99501f));
        Assert.AreEqual(Vector3.Zero, Exits.Walk.End);
        Assert.True(_check(State, _world));
    }

    [Test]
    public void ExitSourceReleaseAndInterruptedOpening()
    {
        var opening = RageOpening("Normal");
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(9) > 0);
        BindExit();
        var actor = Member(9);
        var parent = Member(5);
        var at = State.PlayerPosition;
        Positions(actor, at + Vector3.UnitX * 5, parent, at + Vector3.UnitX);
        var source = parent.Id;
        Pierce(source);
        var rng = _random.Capture();
        Assert.AreEqual(Accepted, Ask(parent.Position, 5, 6));
        Assert.AreEqual(rng, _random.Capture());
        var old = Exits.Active[0];
        Assert.AreEqual(1, actor.ArenaBinding.Value.Stacks);
        Step();
        int childOrdinal = opening.Plan.Arrivals.Count + 1;
        Until(() => State.ArenaEnemyId(childOrdinal) > 0);
        var child = Member(childOrdinal);
        Assert.AreEqual(source, child.OwnerId);
        Assert.False(child.IsSummon);
        Assert.False(Exits.Blocks(child.Position, child.Spec.BodyRadius * 1.1f));
        Assert.AreEqual(old, Exits.Active[0]);
        Assert.AreEqual(Duplicate, Ask(old.Centre, 5));
        var released = Exits;
        Stop();
        Assert.Zero(released.Count);
        StartWithClosedGates(opening);
        Step();
        Assert.Zero(Exits.Count);
        Assert.AreEqual(opening.Plan.Random, _random.Capture());
        CollectionAssert.AreEqual(opening.Plan.Modifiers, State.FreezeArenaPlan().Modifiers);
    }
}
