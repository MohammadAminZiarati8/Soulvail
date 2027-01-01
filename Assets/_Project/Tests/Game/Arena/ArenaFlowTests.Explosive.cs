using System;
using System.Collections.Generic;
using System.IO;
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
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [TestCase(20), TestCase(30), TestCase(60), TestCase(90), TestCase(120), TestCase(144), TestCase(240)]
    [TestCase(0), TestCase(-1)]
    [TestCase(20, "root"), TestCase(20, "stun"), TestCase(20, "blocked"), TestCase(20, "stay")]
    [TestCase(20, "offset"), TestCase(20, "later"), TestCase(20, "earlier"), TestCase(20, "angle")]
    public void ExplosiveBite(int hz, string variant = "ordinary")
    {
        BlastStart();
        var actor = _enemies.SpawnSummon(new ContentId("enemy.bullfrog"), -Vector3.UnitX * 5.68f);
        var leap = (ChaserBehaviour)actor.Behaviour;
        _world.Dt = .05f;
        Until(() => leap.State == ChaserState.Crouch);
        if (variant == "offset")
            _world.PlayerPosition = .15f * Vector3.UnitZ;
        int progress = variant switch { "earlier" => 0, "later" => 4, _ => 1 };
        for (int i = 0; i < progress; i++)
            Step();
        if (variant == "root")
            Assert.True(_enemies.Root(actor.Id, .8f));
        if (variant == "stun")
            Assert.True(_enemies.Stun(actor.Id, .18f));
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        var promise = Exits.Active[0];
        double elapsed = 0, launch = 0, land = 0;
        var start = State.PlayerPosition;
        Vector3 velocity = default;
        float gap = 0;
        var initial = ArenaExits.Result.Inactive;
        float last = 0;
        int tick = 0;
        while (Exits.Count > 0 && tick < 500)
        {
            float dt = hz switch
            {
                0 => tick % 2 == 0 ? 1f / 144 : .05f,
                -1 => .001f * (1 + (31 * tick + 9) % 50),
                _ => 1f / hz
            };
            tick++;
            elapsed += dt;
            _world.PlayerPosition += _walker.Velocity * last;
            if (elapsed >= .4 && variant != "stay")
                _world.MoveInput = variant == "angle" ? new Vector2(.8f, .6f) : Vector2.UnitX;
            Vector3 next = actor.Position + velocity * last;
            if (variant == "blocked")
                next.X = Math.Min(-2, next.X);
            Positions(actor, next, null, default, dt);
            last = dt;
            if (tick == 1)
                initial = Exits.Protection;
            velocity = _intents.EnemyMoves.Single(m => m.Id == actor.Id).Velocity;
            if (leap.State == ChaserState.Air && launch == 0)
            {
                launch = elapsed;
                if (variant != "root")
                    Assert.AreEqual(11.36f, velocity.X, .001f);
            }
            if (leap.State == ChaserState.Land && land == 0)
            {
                land = elapsed;
                gap = Vector3.Distance(State.PlayerPosition, actor.Position);
                Assert.AreEqual(gap <= 1.6f, State.PlayerHp < hp);
                if (variant is "stay" or "later")
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, Exits.Protection);
                if (variant is "root" or "blocked")
                    Assert.Less(actor.Position.X, -1);
            }
        }
        TestContext.WriteLine($"bite {hz} {variant} {initial} takeoff={launch:F6} land={land:F6} gap={gap:F6} end={State.PlayerPosition} loss={hp - State.PlayerHp}");
        Assert.Greater(launch, 0);
        Assert.Greater(land, launch);
        Assert.AreEqual(promise, _bursts.Single());
        if (variant != "stay")
            Assert.Greater(Vector3.Distance(State.PlayerPosition, start), 2.995f);
        if (variant == "later")
        {
            Assert.AreEqual(ArenaExits.Result.LandingUncertain, initial);
            Assert.AreEqual(1.475f, gap, .0001f);
            Assert.AreEqual(15, hp - State.PlayerHp);
        }
        if (variant == "ordinary")
        {
            Assert.AreEqual(ArenaExits.Result.LandingUncertain, initial);
            Assert.Greater(gap, 1.6);
            Assert.AreEqual(hp, State.PlayerHp);
        }
    }

    [TestCase("scorpion", 1.4f, false), TestCase("hooktail-scorpion", 1.65f, true)]
    [TestCase("mossguard", 1.45f, false), TestCase("frog", 1.18f, true)]
    public void ExplosivePriorContact(string name, float distance, bool stun)
    {
        BlastStart();
        var actor = _enemies.SpawnSummon(new ContentId("enemy." + name), -distance * Vector3.UnitX);
        _world.Dt = .05f;
        Until(() => actor.Behaviour is ChaserBehaviour { State: ChaserState.Windup } or
            BulwarkBehaviour { State: BulwarkState.Windup });
        if (stun)
            Assert.True(_enemies.Stun(actor.Id, .45f));
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        bool contact = false;
        for (int tick = 1; tick <= 30; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 8)
                _world.MoveInput = Vector2.UnitX;
            Step();
            if (tick == 1)
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
                Assert.True(Exits.Blocks(Vector3.UnitX * 2, .2f));
            }
            if (actor.Behaviour is ChaserBehaviour { State: ChaserState.Strike } or BulwarkBehaviour { State: BulwarkState.Bash })
            {
                contact = true;
                TestContext.WriteLine($"{name} tick={tick} separation={State.PlayerPosition.X + distance:R} loss={hp - State.PlayerHp} safety={Exits.Protection}");
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
            }
        }
        // Frog cancels beyond 1.5 times reach. A stunned Skitter keeps
        // its original strip even after the player has left it.
        Assert.AreEqual(name != "frog", contact);
        if (name == "frog")
            Assert.AreEqual(ChaserState.Chase, ((ChaserBehaviour)actor.Behaviour).State);
        Assert.Greater(State.PlayerPosition.X, 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    [Test]
    public void ExplosiveTwoTells()
    {
        BlastStart();
        _world.Dt = .05f;
        var tail = _enemies.SpawnSummon(new ContentId("enemy.scorpion"), -1.4f * Vector3.UnitX);
        Step();
        var bash = _enemies.SpawnSummon(new ContentId("enemy.mossguard"), -1.45f * Vector3.UnitZ);
        Until(() => tail.Behaviour is ChaserBehaviour { State: ChaserState.Windup } &&
            bash.Behaviour is BulwarkBehaviour { State: BulwarkState.Windup });
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        Vector2 direction = Vector2.Normalize(Vector2.One);
        var initial = ArenaExits.Result.Inactive;
        bool guarded = false;
        int contacts = 0;
        for (int tick = 1; tick <= 30; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 8)
                _world.MoveInput = direction;
            Step();
            if (tick == 1)
            {
                initial = Exits.Protection;
                guarded = Exits.Blocks(new Vector3(1.5f, 0, 1.5f), .1f);
            }
            if (tail.Behaviour is ChaserBehaviour { State: ChaserState.Strike } ||
                bash.Behaviour is BulwarkBehaviour { State: BulwarkState.Bash })
            {
                contacts++;
                TestContext.WriteLine($"pair tell tick={tick} p={State.PlayerPosition} start={initial} guarded={guarded} now={Exits.Protection} loss={hp - State.PlayerHp}");
            }
        }
        Assert.AreEqual(2, contacts);
        Assert.Greater(State.PlayerPosition.Length(), 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual(ArenaExits.Result.TimingUncertain, initial);
        Assert.True(guarded);
    }

    [TestCase(2, false), TestCase(32, false), TestCase(32, true)]
    public void ExplosiveOverlappingContacts(int count, bool firstHits)
    {
        BlastStart();
        _world.Dt = .05f;
        for (int i = 1; i < count; i++)
            Landing(0, 1.05f, 1.6f);
        Landing(0, firstHits ? .45f : .95f, 1.4f);
        int contacts = 0, arrivals = 0;
        _hub.Subscribe<ProjectileImpacted>(e => { if (e.Hit) contacts++; arrivals++; });
        var hp = State.PlayerHp;
        Pierce(Member(4).Id);
        for (int tick = 1; tick <= 30; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 8)
                _world.MoveInput = Vector2.UnitX;
            Step();
            if (tick >= 30)
                continue;
            Assert.True(Exits.Blocks(Vector3.UnitX * 2, .2f));
            Assert.AreEqual(arrivals < count || firstHits ? ArenaExits.Result.TimingUncertain :
                ArenaExits.Result.Accepted, Exits.Protection);
        }
        Assert.AreEqual(count, arrivals);
        Assert.AreEqual(firstHits ? 1 : 0, contacts);
        Assert.AreEqual(contacts, hp - State.PlayerHp);
        Assert.Greater(State.PlayerPosition.X, 2.995f);
    }

    [TestCase(15.8f), TestCase(15.1f)]
    public void ExplosiveVacatedBend(float other)
    {
        // Both tangents occupied. Two independent releases are needed
        // before the westward bend opens during the original reaction.
        var centre = new Vector3(17.4f, 0, 17.4f);
        BlastStart(player: new Vector3(16.66f, 0, 16.66f), a: centre);
        _world.MoveInput = Vector2.Normalize(Vector2.One);
        BlastStep(.05f);
        BlastStep(.05f);
        var id = new ContentId("enemy.frog");
        var first = _enemies.SpawnSummon(id, new Vector3(15.8f, 0, 17.3f));
        var next = _enemies.SpawnSummon(id, new Vector3(14.5f, 0, 17.3f));
        _enemies.SpawnSummon(id, new Vector3(17.3f, 0, other));
        Pierce(Member(4).Id);
        var death = Exits.Active[0];
        for (int tick = 1; tick <= 5; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 2)
                Pierce(first.Id);
            if (tick == 4)
                Pierce(next.Id);
            BlastStep(.05f);
            Assert.AreEqual(death, Exits.Active[0]);
            TestContext.WriteLine($"bend {tick} pos={State.PlayerPosition} plan={Exits.Walk.End} trials={Exits.Candidates}");
            if (tick < 4)
                Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
            else
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
                Assert.True(Exits.Blocks(new Vector3(15, 0, 17.5f), .1f));
                Assert.Null(_enemies.SpawnSummon(id, new Vector3(15, 0, 17.5f)));
            }
        }
        Assert.False(_check(State, _world));
        Assert.AreEqual(17.505, Exits.Walk.At(death.Start + .4).Z, .001);
        Assert.Greater(Vector3.Distance(centre, Exits.Walk.End), 2.995f);
    }

    private delegate void PromiseBlast(in EnemyDeath death, ArenaPlan.Explosive effect);

    [TestCase(false), TestCase(true)]
    public void ExplosiveWarmGuard(bool crossing)
    {
        BlastStart();
        _world.Dt = .05f;
        if (crossing)
        {
            var id = new ContentId("enemy.bullfrog");
            var first = _enemies.SpawnSummon(id, Vector3.UnitX * -5.68f);
            var second = _enemies.SpawnSummon(id, Vector3.UnitX * 5.68f);
            Until(() => first.Behaviour is ChaserBehaviour { State: ChaserState.Crouch } &&
                second.Behaviour is ChaserBehaviour { State: ChaserState.Crouch });
            _enemies.SpawnSummon(new ContentId("enemy.frog"), new Vector3(-3, 0, .5f));
            Step();
        }
        var exits = Exits;
        var death = (EnemyDeath)typeof(EnemyDeath).GetConstructor(Internal, null,
            new[] { typeof(EnemyAgent), typeof(DamageOwner), typeof(int) }, null)
            .Invoke(new object[] { Member(4), DamageOwner.Friendly, 26 });
        Pierce(Member(4).Id);
        var clear = (Action)typeof(ArenaExits).GetMethod("Clear", Internal, null, Type.EmptyTypes, null)
            .CreateDelegate(typeof(Action), exits);
        var promise = (PromiseBlast)typeof(ArenaExits).GetMethod("Promise", Internal)
            .CreateDelegate(typeof(PromiseBlast), exits);
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), exits);
        var flow = Read<object>("Arena");
        var before = (Action<RunState, WorldSnapshot, bool>)flow.GetType().GetMethod("BeforeDecisions", Internal)
            .CreateDelegate(typeof(Action<RunState, WorldSnapshot, bool>), flow);
        for (int i = 0; i < 32; i++)
            Landing(crossing ? -12 : 0, 1.05f, 1.6f);
        int calls = 0, trials = 0, guards = 0;
        _world.ClearApproach = (_, _, _) => { calls++; return true; };
        var effect = new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f);
        void Probe()
        {
            clear();
            calls = 0;
            promise(death, effect);
            for (int tick = 1; tick <= 8; tick++)
            {
                advance(.05 * tick);
                before(State, _world, false);
            }
            trials = exits.Candidates;
            if (exits.Protection == (crossing ? ArenaExits.Result.LandingUncertain : ArenaExits.Result.TimingUncertain) &&
                exits.Blocks((crossing ? Vector3.UnitZ : Vector3.UnitX) * 2, .2f))
                guards++;
        }
        AllocationAssert.None(Probe, 128);
        Assert.AreEqual(129, guards);
        Assert.AreEqual(32, Read<ProjectileSystem>("Projectiles").InFlightCount);
        TestContext.WriteLine($"guard crossing={crossing} guards={guards} trials={trials} terrain={calls}");
    }

    [TestCase(.45f, true), TestCase(1.05f, false)]
    public void ExplosiveReleasedCentre(float delay, bool hit)
    {
        BlastStart();
        _world.Dt = .05f;
        Landing(0, delay, 1.6f);
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        for (int tick = 1; tick <= 30; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 8)
                _world.MoveInput = Vector2.UnitX;
            Step();
            if (tick == 1)
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
                Assert.True(Exits.Blocks(Vector3.UnitX * 2, .2f));
            }
            if (tick == 25)
            {
                Assert.AreEqual(hit ? ArenaExits.Result.TimingUncertain : ArenaExits.Result.Accepted, Exits.Protection);
                Assert.AreEqual(0, Read<ProjectileSystem>("Projectiles").InFlightCount);
            }
        }
        Assert.AreEqual(hit ? 1 : 0, hp - State.PlayerHp);
        Assert.AreEqual(3.275, State.PlayerPosition.X, .0001);
    }

    [Test]
    public void ExplosiveAimRelease()
    {
        BlastStart();
        var shooter = _enemies.SpawnSummon(new ContentId("enemy.pitcher"), Vector3.UnitX * 10);
        _world.Dt = .05f;
        Until(() => ((SpitterBehaviour)shooter.Behaviour).State == SpitterState.Aim);
        ProjectileFired? fired = null;
        _hub.Subscribe<ProjectileFired>(e => fired = e);
        var hp = State.PlayerHp;
        Pierce(Member(4).Id);
        var death = Exits.Active[0];
        for (int tick = 1; tick <= 30; tick++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (tick == 8)
                _world.MoveInput = -Vector2.UnitX;
            Step();
            if (tick == 1)
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
                Assert.True(Exits.Blocks(-2 * Vector3.UnitX, .1f));
            }
            if (tick == 16)
            {
                Assert.True(fired.HasValue);
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
                Assert.AreEqual(death, Exits.Active[0]);
                Assert.True(Exits.Blocks(-2 * Vector3.UnitX, .1f));
                Assert.AreEqual(shooter.Id, fired.Value.SourceId);
                Assert.Less(fired.Value.Target.X, 0);
                Assert.AreEqual((10 - fired.Value.Target.X) / 7, fired.Value.FlightTime, .0001f);
                TestContext.WriteLine($"tracked target={fired.Value.Target} flight={fired.Value.FlightTime} remaining exit={Exits.Walk.End}");
            }
        }
        Assert.Greater(-State.PlayerPosition.X, 2.995);
        Assert.AreEqual(1, Read<ProjectileSystem>("Projectiles").InFlightCount);
        Until(() => Read<ProjectileSystem>("Projectiles").InFlightCount == 0);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    [TestCase(5), TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11), TestCase(15)]
    public void ExplosiveDuringReversal(int second)
    {
        BlastStart(a: Vector3.UnitX * 2, b: Vector3.UnitX * 4);
        _world.MoveInput = Vector2.UnitX;
        _walker.Tick(.1f, Vector2.UnitX, null);
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        var a = Exits.Active[0];
        ArenaExits.Warning b = default;
        for (int step = 1; step <= 30 + second; step++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (step == 8)
                _world.MoveInput = -Vector2.UnitX;
            BlastStep(.05f);
            if (step == second)
            {
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
                Pierce(Member(5).Id);
                b = Exits.Active[1];
            }
            if (step == second + 1)
            {
                Assert.AreEqual(a, Exits.Active[0]);
                Assert.AreEqual(a.Impact + second * .05, b.Impact, .00001);
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
                Assert.AreEqual(b.Impact, Exits.Walk.Until);
                Assert.True(Exits.Blocks(-Vector3.UnitX * 1.5f, 0));
                AuditWalk();
                TestContext.WriteLine($"second={second} x={State.PlayerPosition.X} v={_walker.Velocity.X} A={Exits.Walk.At(a.Impact).X} B={Exits.Walk.End.X} trials={Exits.Candidates}");
            }
            if (step == 30)
                Assert.AreEqual(-1.875, State.PlayerPosition.X, .00001);
        }
        CollectionAssert.AreEqual(new[] { a, b }, _bursts);
        Assert.Greater(Vector3.Distance(State.PlayerPosition, b.Centre), 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    [TestCase(false, false), TestCase(true, false), TestCase(false, true), TestCase(true, true)]
    public void ExplosiveVacatedLane(bool dies, bool late)
    {
        BlastStart();
        _world.ClearApproach = East;
        var id = new ContentId("enemy.frog");
        var first = _enemies.SpawnSummon(id, Vector3.UnitX * 1.65f);
        var second = _enemies.SpawnSummon(id, Vector3.UnitX * 2.85f);
        var remote = _enemies.SpawnSummon(id, Vector3.UnitZ * 10);
        Pierce(Member(4).Id);
        var death = Exits.Active[0];
        float hp = State.PlayerHp;
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
        Pierce(remote.Id);
        BlastStep(.05f);
        Pierce(first.Id);
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
        int release = late ? 9 : 5;
        for (int i = 4; i < release; i++)
            BlastStep(.05f);
        // The current input is consumed after Protect, before the next
        // ingestion. A late opening must use that tick as well.
        if (late)
            _world.MoveInput = Vector2.UnitX;
        if (dies)
        {
            Pierce(second.Id);
            BlastStep(.05f);
        }
        else
            Positions(second, new Vector3(2.85f, 0, 1.1f), null, default, .05f);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Reservation);
        Assert.AreEqual(late ? ArenaExits.Result.TimingUncertain : ArenaExits.Result.Accepted, Exits.Protection);
        Assert.AreEqual(death, Exits.Active[0]);
        Assert.Null(_enemies.SpawnSummon(id, Vector3.UnitX * 2));
        Assert.AreEqual(late ? .45 : .4, Exits.Walk.Depart - death.Start, .00001);
        AuditWalk();
        for (int i = release + 1; i <= 30; i++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (i >= 8)
                _world.MoveInput = Vector2.UnitX;
            BlastStep(.05f);
        }
        Assert.Greater(State.PlayerPosition.X, 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual(death, _bursts.Single());
    }

    [TestCase(.1f), TestCase(.45f)]
    public void ExplosiveOpeningAfterBodyDeath(float delay)
    {
        BlastStart();
        _world.ClearApproach = East;
        var body = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 1.65f);
        Pierce(Member(4).Id);
        float hp = State.PlayerHp;
        var a = Exits.Active[0];
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
        for (int i = 1; i < (int)Math.Round(delay / .05); i++)
            BlastStep(.05f);
        Pierce(body.Id);
        BlastStep(.01f);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Reservation);
        Assert.AreEqual(delay > .4 ? ArenaExits.Result.TimingUncertain : ArenaExits.Result.Accepted, Exits.Protection);
        Assert.AreEqual(a, Exits.Active[0]);
        Assert.AreEqual(Math.Max(.4, delay + .01), Exits.Walk.Depart - a.Start, .00001);
        Assert.True(Exits.Blocks(Vector3.UnitX * 2, .4f));
        Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 1.65f));
        AuditWalk();
        _world.PlayerPosition = Exits.Walk.End;
        BlastStep(1.5f - delay);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual(a, _bursts.Single());
    }

    [TestCase(false), TestCase(true)]
    public void ExplosiveControlReturns(bool roll)
    {
        BlastStart();
        if (roll)
            _run.MovementSkill();
        else
            _walker.AddDrift(Vector2.UnitY);
        Pierce(Member(4).Id);
        var original = Exits.Active[0];
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.ForcedMotion, Exits.Protection);
        // Keep the synthetic pose fixed. Credit no forced displacement.
        Until(() => Exits.Protection == ArenaExits.Result.Accepted);
        Assert.False(_combat.Charge.IsActive);
        Assert.AreEqual(original, Exits.Active[0]);
        Assert.AreEqual(.4, Exits.Walk.Depart - original.Start, .00001);
        AuditWalk();
    }

    [TestCase(false), TestCase(true)]
    public void ExplosiveFrogAndLandingPair(bool stagger)
    {
        float hp = CommitFrog(PairOpening());
        Landing(1.5f, .93f);
        var first = Exits.Active[0];
        if (stagger)
            BlastStep(.05f);
        Pierce(Member(5).Id);
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
        Assert.AreEqual(first, Exits.Active[0]);
        var second = Exits.Active[1];
        Assert.AreEqual(first.Impact + (stagger ? .05 : 0), second.Impact, .00001);
        var walk = Exits.Walk;
        AuditWalk();
        Assert.True(Exits.Blocks(walk.End, .4f));
        for (int i = stagger ? 3 : 2; i <= (stagger ? 31 : 30); i++)
        {
            _world.PlayerPosition = walk.At(first.Start + i * .05);
            BlastStep(.05f);
        }
        CollectionAssert.AreEqual(new[] { first, second }, _bursts);
        Assert.AreEqual(10, hp - State.PlayerHp);
        Assert.Zero(Read<ProjectileSystem>("Projectiles").InFlightCount);
        TestContext.WriteLine($"frog pair stagger={stagger} end={State.PlayerPosition} loss={hp - State.PlayerHp}");
    }

    [Test]
    public void ExplosiveEarlyLaneCannotCertifyAfterSpending()
    {
        BlastStart();
        var lanes = SystemOf<LaneSystem>("_lanes");
        float hp = State.PlayerHp;
        lanes.Open(Vector3.UnitX * -5, Vector3.UnitX, 12, .6f, .9f, 2, State.Time);
        Pierce(Member(4).Id);
        var warning = Exits.Active[0];
        const float dt = 1f / 64000;
        BlastStep(dt);
        Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
        var walk = Exits.Walk;
        int n = 1;
        while (!lanes.HasFiredAt(0) && n < 40000)
        {
            _world.PlayerPosition = walk.At(warning.Start + n * (double)dt);
            BlastStep(dt);
            n++;
        }
        Assert.True(lanes.HasFiredAt(0));
        Assert.AreEqual(2, hp - State.PlayerHp);
        Assert.Less(-State.PlayerPosition.Z, .6f);
        TestContext.WriteLine($"early lane t={n * dt:R} z={State.PlayerPosition.Z:R} loss={hp - State.PlayerHp}");
        for (int i = 1; i <= 8; i++)
        {
            _world.PlayerPosition = walk.At(warning.Start + n * (double)dt + i * .05);
            BlastStep(.05f);
        }
        Assert.Zero(lanes.ActiveCount);
        Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
        Assert.AreEqual(walk, Exits.Walk);
        Assert.True(Exits.Blocks(walk.End, .1f));
    }

    private const string BlastFiles = "Docs/plan/Arena-G3/23/";
    private ContentCatalog WithoutBlast()
    {
        var settings = ArenaBalance.Initial();
        settings.Modifiers[7].Gate = settings.Modifiers[7].Gate with { Enabled = false };
        return ArenaDiskTests.WithBalance(_catalog, settings);
    }

    private ArenaSnapshot? _blastOpening;
    private ArenaSnapshot PairOpening()
    {
        if (!_blastOpening.HasValue)
        {
            string path = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                File.Copy(BlastFiles + "Pair.json", Path.Combine(path, "arena.json"));
                _blastOpening = new LocalJsonSaveStore(path, _catalog).LoadArena().Result.Value;
            }
            finally
            {
                Directory.Delete(path, true);
            }
        }
        return _blastOpening.Value;
    }

    [TestCase(392, 26, 2), TestCase(5, 16, 1), TestCase(21, 21, 2), TestCase(10, 28, 2)]
    public void ExplosiveDraw(int seed, int wave, int copies)
    {
        var control = ArenaDiskTests.Draw(WithoutBlast(), wave, seed);
        var selected = ArenaDiskTests.Draw(_catalog, wave, seed);
        CollectionAssert.AreEqual(control.Arrivals, selected.Arrivals);
        Assert.AreEqual(control.Random, selected.Random);
        Assert.AreEqual(control.Objective, selected.Objective);
        var blasts = selected.Modifiers.Where(m => m.Effect is ArenaPlan.Explosive).ToArray();
        Assert.AreEqual(copies, blasts.Length);
        Assert.False(control.Modifiers.Any(m => m.Effect is ArenaPlan.Explosive));
        foreach (var m in blasts)
        {
            var a = selected.Arrivals[m.Ordinal - 1];
            Assert.AreEqual(ArenaRole.Required, a.Role);
            Assert.False(a.Elite);
            Assert.True(a.Id.Value is "enemy.frog" or "enemy.scorpion");
            Assert.AreEqual(new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f), m.Effect);
            TestContext.WriteLine($"seed={seed} W{wave} {selected.Objective} {m.Ordinal} {a.Id} price={a.Price}");
        }
        if (seed != 392)
            return;
        var opening = PairOpening();
        CollectionAssert.AreEqual(selected.Modifiers, opening.Plan.Modifiers);
        CollectionAssert.AreEqual(selected.Arrivals, opening.Plan.Arrivals);
        Assert.AreEqual(selected.Random.Spawn, opening.Plan.Random.Spawn);
    }

    [Test]
    public void ExplosiveSwitches()
    {
        for (int mask = 0; mask < 256; mask++)
        {
            var settings = ArenaBalance.Initial();
            var enabled = settings.Modifiers.Where((_, i) => (mask & 1 << i) != 0).Select(r => r.Id.Value).ToArray();
            for (int i = 0; i < 8; i++)
                settings.Modifiers[i].Gate = settings.Modifiers[i].Gate with { Enabled = (mask & 1 << i) != 0 };
            var candidate = ArenaDiskTests.WithBalance(_catalog, settings);
            Assert.AreEqual(enabled.Length, new ArenaBalance(settings, true).Modifiers.Count(m => m.Gate.Enabled));
            using var hub = new DomainEventHub();
            var random = new SeededRandom(392);
            var composer = new ArenaComposer(candidate, random, hub);
            var plan = new ArenaWavePlan();
            for (int wave = 1; wave <= 26; wave++)
            {
                Assert.True(composer.TryNext(plan));
                var frozen = plan.Freeze();
                var mods = frozen.Modifiers;
                Assert.True(mods.All(m => enabled.Contains(m.Id.Value)));
                Assert.AreEqual(mods.Count, mods.Select(m => m.Ordinal).Distinct().Count());
                int count = mods.Count(m => m.Effect is ArenaPlan.Explosive);
                if (count > 0)
                {
                    Assert.That(wave, Is.GreaterThanOrEqualTo(16));
                    Assert.LessOrEqual(count, 2);
                    Assert.AreNotEqual(ArenaObjective.Hazard, frozen.Objective);
                    Assert.False(mods.Any(m => m.Effect is ArenaPlan.Commander or ArenaPlan.Enraged or ArenaPlan.Berserker));
                }
                if (wave != 26)
                    continue;
                CollectionAssert.AreEqual(PairOpening().Plan.Arrivals, frozen.Arrivals);
                Assert.AreEqual(ArenaDiskTests.Draw(_catalog, 26, 392).Random, random.Capture());
            }
        }
    }

    private readonly List<ArenaExits.Warning> _bursts = new();
    private void BlastStart(Vector3 player = default, Vector3 a = default, Vector3? b = null,
        float speed = 3, ArenaSnapshot? saved = null)
    {
        var opening = saved ?? PairOpening();
        Start(opening.Seed, opening: opening);
        BindExit();
        _walker.Speed.Base = speed;
        _combat.Weapon.FireRate.Base = 0;
        _bursts.Clear();
        _hub.Subscribe<ArenaExits.Cue>(e => { if (e.Burst) _bursts.Add(e.Warning); });
        Until(() => State.ArenaEnemyId(5) > 0);
        _world.PlayerPosition = player;
        Positions(Member(4), a, Member(5), b ?? new Vector3(-12, 0, -10), .125f);
        Assert.AreEqual(0, Exits.Count);
    }

    private void BlastStep(float dt)
    {
        _world.Dt = dt;
        Step();
    }

    [TestCase(0, 0, true), TestCase(2.4999998f, 0, true), TestCase(2.5f, 0, true)]
    [TestCase(2.5000002f, 0, false), TestCase(0, -2.5f, true), TestCase(0, 2.50001f, false)]
    [TestCase(1.5f, 2, true), TestCase(-1.50001f, -2, false)]
    public void ExplosiveBoundary(float x, float z, bool hit)
    {
        BlastStart(a: Vector3.UnitY * 7);
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        var w = Exits.Active[0];
        Assert.AreEqual(Vector3.UnitY * 7, w.Centre);
        Assert.AreEqual(1.5, w.Impact - w.Start);
        Assert.AreEqual(2.5f, w.Radius);
        _world.PlayerPosition = Vector3.UnitX * 5;
        BlastStep(.75f);
        _world.PlayerPosition = new Vector3(x, -6, z);
        BlastStep(.74999f);
        Assert.Zero(_bursts.Count);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStep(.00002f);
        Assert.AreEqual(w, _bursts.Single());
        _world.PlayerPosition = default;
        BlastStep(.6f);
        Assert.AreEqual(hit ? 12 : 0, hp - State.PlayerHp);
        Assert.Zero(Exits.Count);
        Assert.AreEqual(1, _bursts.Count);
    }

    [TestCase(1f / 60, 90), TestCase(1f / 30, 45), TestCase(.125f, 12)]
    [TestCase(.001f, 1500), TestCase(1.5f, 1), TestCase(3, 1)]
    public void ExplosiveClock(float dt, int steps)
    {
        BlastStart();
        float hp = State.PlayerHp;
        Kill(Member(4).Id);
        var w = Exits.Active[0];
        foreach (float invalid in new[] { 0, -1, float.NaN, float.PositiveInfinity })
            BlastStep(invalid);
        for (int i = 1; i < steps; i++)
            BlastStep(dt);
        Assert.AreEqual(w, Exits.Active[0]);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStep(dt);
        Assert.AreEqual(w, _bursts.Single());
        Assert.AreEqual(12, hp - State.PlayerHp);
    }

    [TestCase("shield", 5, 7), TestCase("shield", 12, 0), TestCase("shield", 17, 0)]
    [TestCase("roll", 0, 0), TestCase("prior", 0, 0), TestCase("expiry", 0, 12)]
    [TestCase("hostile", 0, 1), TestCase("lethal", 0, 0), TestCase("guard", 0, 9)]
    public void ExplosiveDefense(string defense, float shield, float expected)
    {
        BlastStart();
        Pierce(Member(4).Id);
        BlastStep(1);
        if (defense == "guard")
        {
            _combat.SteadyAim.PerStack.Base = .1f;
            _combat.SteadyAim.Guard.Base = .25f;
            for (int i = 0; i < 5; i++)
                _combat.SteadyAim.OnLoose();
        }
        if (defense == "expiry")
            _combat.ApplyDamage(1, State.Time);
        BlastStep(.375f);
        if (shield > 0)
            _combat.Health.GrantShield(shield, this);
        if (defense == "roll")
            _run.MovementSkill();
        if (defense == "prior")
            _combat.ApplyDamage(1, State.Time);
        if (defense == "hostile")
            Landing(0, .1f);
        if (defense == "lethal")
            _combat.ApplyDamage(999, State.Time);
        float hp = State.PlayerHp;
        BlastStep(.125f);
        Assert.AreEqual(expected, hp - State.PlayerHp);
        Assert.AreEqual(Math.Max(0, shield - 12), _combat.Health.GrantedShield);
        Assert.AreEqual(defense == "lethal" ? 0 : 1, _bursts.Count);
        Assert.Zero(Exits.Count);
        if (_run.IsRunning)
            BlastStep(.625f);
        Assert.AreEqual(expected, hp - State.PlayerHp);
    }

    [TestCase(0), TestCase(1f / 60), TestCase(.1f), TestCase(.25f), TestCase(.5f)]
    [TestCase(.75f), TestCase(1), TestCase(1.499f), TestCase(1.5f), TestCase(1.501f)]
    public void ExplosiveStagger(float delay)
    {
        BlastStart(b: Vector3.Zero);
        float hp = State.PlayerHp;
        Kill(Member(4).Id);
        var a = Exits.Active[0];
        if (delay > 0)
            BlastStep(delay);
        Kill(Member(5).Id);
        var b = Exits.Active[^1];
        Assert.AreEqual(delay, b.Impact - a.Impact, 1e-6);
        Assert.AreEqual(5, b.Ordinal);
        Assert.AreEqual(delay >= 1.5f ? 1 : 2, Exits.Count);
        if (delay < 1.5f)
            BlastStep(1.5f - delay + .00001f);
        if (delay > 0)
            BlastStep(delay + .00001f);
        CollectionAssert.AreEqual(new[] { a, b }, _bursts);
        Assert.Zero(Exits.Count);
        Assert.AreEqual(delay < .5f ? 12 : 24, hp - State.PlayerHp);
        Assert.AreEqual(PairOpening().Totals.Kills + 2, State.ArenaTotals.Kills);
    }

    [TestCase(0, false), TestCase(2.7f, false), TestCase(2.799065f, false)]
    [TestCase(2.7990654f, false), TestCase(2.7990656f, true), TestCase(2.8f, true)]
    [TestCase(3, true), TestCase(4, true)]
    public void ExplosiveSpeed(float speed, bool safe)
    {
        BlastStart(speed: speed);
        Pierce(Member(4).Id);
        BlastStep(.05f);
        bool marginal = !safe && speed * 1.1 > 2.995;
        Assert.AreEqual(safe ? ArenaExits.Result.Accepted : marginal ? ArenaExits.Result.TimingUncertain :
            ArenaExits.Result.NoWalk, Exits.Reservation);
        Assert.AreEqual(!safe && !marginal ? ArenaExits.Result.NoWalk : speed < 3 ?
            ArenaExits.Result.TimingUncertain : ArenaExits.Result.Accepted, Exits.Protection);
        if (safe)
        {
            AuditWalk();
            _world.PlayerPosition = Exits.Walk.End;
            TestContext.WriteLine($"speed={speed:R} X={Exits.Walk.End.X:R}");
        }
        float hp = State.PlayerHp;
        BlastStep(1.46f);
        Assert.AreEqual(safe ? 0 : 12, hp - State.PlayerHp);
        Assert.AreEqual(1, _bursts.Count);
    }

    [Test]
    public void ExplosiveMovingTowardDeathProtectsReversal()
    {
        BlastStart(a: Vector3.UnitX * 2);
        _world.MoveInput = Vector2.UnitX;
        _walker.Tick(.1f, Vector2.UnitX, null);
        float hp = State.PlayerHp;
        Pierce(Member(4).Id);
        var death = Exits.Active[0];
        for (int step = 1; step <= 30; step++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (step == 8)
                _world.MoveInput = -Vector2.UnitX;
            BlastStep(.05f);
            if (step == 1)
            {
                Assert.AreEqual(2, Exits.Candidates);
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
                var w = Exits.Walk;
                Assert.AreEqual(1.2, w.At(death.Start + .4).X, .00001);
                Assert.AreEqual(1.29, w.At(death.Start + .46).X, .00001);
                Assert.AreEqual(-1.74, w.End.X, .00001);
                AuditWalk();
                Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * -1.5f));
                Assert.True(Exits.Blocks(Vector3.UnitX * 1.28f, 0));
            }
        }
        Assert.AreEqual(death, _bursts.Single());
        Assert.Greater(Vector3.Distance(State.PlayerPosition, death.Centre), 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual(-1.875, State.PlayerPosition.X, .00001);
        Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * -1.5f));
        TestContext.WriteLine($"Moving reversal from +3 m/s, centre={death.Centre} impact={State.PlayerPosition}");
    }

    [Test]
    public void ExplosiveAcceptedRadiusCanExceedRampedBudget()
    {
        // The frozen geometry validator uses the cruise bound. Exercise a
        // valid custom payload in memory without editing the saved opening.
        var input = ArenaBalance.Initial();
        input.Effects = input.Effects with { BlastRadiusMetres = 2.8f };
        var chosen = ArenaDiskTests.WithSelection(PairOpening(), input,
            new ArenaPlan.Assignment(4, new ContentId("modifier.explosive")));
        BlastStart(saved: chosen);
        Pierce(Member(4).Id);
        var warning = Exits.Active[0];
        Assert.AreEqual(2.8f, warning.Radius);
        Assert.AreEqual(1.5, warning.Impact - warning.Start);
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
        Assert.True(Exits.Blocks(Vector3.UnitX * 3.29f, 0));
        Assert.AreEqual(33, Exits.Candidates);
        float hp = State.PlayerHp;
        BlastStep(1.45f);
        Assert.AreEqual(warning, _bursts.Single());
        Assert.AreEqual(12, hp - State.PlayerHp);
    }

    [TestCase(1, 1), TestCase(1, -1), TestCase(-1, 1), TestCase(-1, -1)]
    public void ExplosiveCorners(int sx, int sz)
    {
        var p = new Vector3(17.49f * sx, 0, 17.49f * sz);
        foreach (float scale in new[] { .98f, .995f })
        {
            BlastStart(p, p, p * scale);
            float hp = State.PlayerHp;
            Kill(Member(5).Id);
            Kill(Member(4).Id);
            BlastStep(.05f);
            Assert.AreEqual(scale > .99f ? ArenaExits.Result.Accepted : ArenaExits.Result.NoWalk, Exits.Reservation);
            Assert.AreEqual(scale > .99f ? ArenaExits.Result.TimingUncertain : ArenaExits.Result.NoWalk, Exits.Protection);
            if (scale > .99f)
            {
                AuditWalk();
                _world.PlayerPosition = Exits.Walk.End;
            }
            BlastStep(1.5f);
            CollectionAssert.AreEqual(new[] { 4, 5 }, _bursts.Select(w => w.Ordinal));
            Assert.AreEqual(scale > .99f ? 0 : 12, hp - State.PlayerHp);
            Stop();
        }
    }

    [TestCase(16, 9.2f), TestCase(26, 10), TestCase(51, 10.4f)]
    public void ExplosiveGrowth(int wave, float scaled)
    {
        bool Eligible(ArenaArrival a) => a.Id.Value is "enemy.frog" or "enemy.scorpion" &&
            a.Role == ArenaRole.Required && !a.Elite;
        var source = Reach(wave, ArenaObjective.Normal, p => p.Arrivals.Take(3).Any(Eligible));
        Stop();
        int n = source.Plan.Arrivals.First(Eligible).Ordinal;
        var input = ArenaBalance.Initial();
        var opening = ArenaDiskTests.WithSelection(source, input,
            new ArenaPlan.Assignment(n, new ContentId("modifier.explosive")));
        StartWithClosedGates(opening);
        _bursts.Clear();
        _hub.Subscribe<ArenaExits.Cue>(e => { if (e.Burst) _bursts.Add(e.Warning); });
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(n) > 0);
        var actor = Member(n);
        Positions(actor, Vector3.Zero, null, default);
        _world.PlayerPosition = default;
        Assert.AreEqual(scaled, actor.ContactDamage.Value, .0001f);
        actor.ContactDamage.Base = 91;
        int id = actor.Id;
        float hp = State.PlayerHp;
        Kill(id);
        var w = Exits.Active[0];
        Assert.AreEqual(8, w.RawDamage);
        Assert.True(_enemies.Despawn(id));
        var replacement = _enemies.SpawnSummon(actor.Spec.Id, Vector3.UnitX * 11);
        Assert.AreSame(actor, replacement);
        Assert.AreNotEqual(id, replacement.Id);
        replacement.ContactDamage.Base = 99;
        Pierce(id);
        BlastStep(1.5f);
        Assert.AreEqual(w, _bursts.Single());
        Assert.AreEqual(12, hp - State.PlayerHp);
        Assert.True(replacement.IsAlive);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        TestContext.WriteLine($"seed={opening.Seed} W{wave} #{n} {actor.Spec.Id} contact={scaled} blast={hp - State.PlayerHp}");
    }

    [TestCase(125, 10), TestCase(118.75f, 9.5f)]
    public void ExplosiveCustom(float percent, float expected)
    {
        var input = ArenaBalance.Initial();
        input.Effects = input.Effects with { BlastWarningSeconds = 2, BlastRadiusMetres = 2, BlastBaseDamage = percent };
        var chosen = ArenaDiskTests.WithSelection(PairOpening(), input,
            new ArenaPlan.Assignment(4, new ContentId("modifier.explosive")));
        BlastStart(saved: chosen);
        var a = Member(4);
        float hp = State.PlayerHp;
        Kill(a.Id);
        BlastStep(1.75f);
        Assert.AreEqual(hp, State.PlayerHp);
        var w = Exits.Active[0];
        Assert.AreEqual(2, w.Radius);
        Assert.AreEqual(2, w.Impact - w.Start);
        _world.PlayerPosition = Vector3.UnitX * 2;
        BlastStep(.25f);
        Assert.AreEqual(expected, hp - State.PlayerHp);
    }

    [TestCase("weapon"), TestCase("projectile"), TestCase("pierce"), TestCase("pet")]
    [TestCase("execute"), TestCase("poison"), TestCase("overkill")]
    public void ExplosiveOwnership(string via)
    {
        BlastStart();
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        var a = Member(4);
        int id = a.Id;
        a.Health.GrantShield(10, this);
        KillBlocked();
        void KillBlocked()
        {
            a.Health.SetExternalInvulnerable(true);
            Pierce(id);
            a.Health.SetExternalInvulnerable(false);
            _enemies.ApplyDamage(id, 10, State.Time, _combat);
            Assert.Zero(Exits.Count);
            Assert.True(a.IsAlive);
        }
        switch (via)
        {
            case "weapon":
                _enemies.ApplyHeroDamage(id, 999, State.Time, _combat);
                break;
            case "pierce":
                Pierce(id);
                break;
            case "pet":
                _enemies.ApplyDamageFrom(id, 999, State.Time, _combat, default);
                break;
            case "execute":
                _enemies.Execute(id, State.Time, _combat);
                break;
            case "poison":
                _enemies.Poison(id, 999, 1);
                BlastStep(.5f);
                break;
            case "projectile":
                ArrowAtOrigin();
                BlastStep(.125f);
                break;
            default:
                Kill(id);
                break;
        }
        Kill(id);
        _enemies.Execute(id, State.Time, _combat);
        Assert.AreEqual(via == "pet" ? DamageOwner.Pet : DamageOwner.Friendly, deaths.Single().Source);
        Assert.AreEqual(1, Exits.Count);
        Assert.AreEqual(id, deaths[0].Id);
        var repeat = typeof(ArenaEnemyRuntime).GetMethod("Death", Internal);
        repeat.Invoke(Runtime, new object[] { a, deaths[0] });
        Assert.True(_enemies.Despawn(id));
        var fresh = _enemies.SpawnSummon(a.Spec.Id, Vector3.UnitX * 9);
        Assert.AreSame(a, fresh);
        repeat.Invoke(Runtime, new object[] { fresh, deaths[0] });
        Assert.AreEqual(1, deaths.Count);
        Assert.True(fresh.IsAlive);
        Assert.AreEqual(8, deaths[0].RawContactDamage);
        _run.ResolveArenaPause();
        _run.ResolveArenaPause();
        Assert.AreEqual(PairOpening().Totals.Kills + 1, State.ArenaTotals.Kills);
        BlastStep(1.5f);
        Assert.AreEqual(1, _bursts.Count);
        Assert.Zero(Exits.Count);
    }

    private void ArrowAtOrigin() => Read<ProjectileSystem>("Projectiles").Fire(new Projectile(
        new ContentId("shot.test"), 0, Vector3.UnitZ, default, 10, .1f, 999, ShotSide.AtEnemies), State.Time);

    [TestCase(true), TestCase(false)]
    public void ExplosiveEarlierAdmission(bool lethal)
    {
        BlastStart();
        var frog = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * -5);
        BlastStep(.05f);
        var target = Member(4);
        int tells = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => tells++);
        if (lethal)
            ArrowAtOrigin();
        Positions(frog, Vector3.UnitX * -1.18f, target, default, .125f);
        Assert.AreEqual(lethal, !target.IsAlive);
        Assert.AreEqual(lethal ? 0 : 1, tells);
        if (!lethal)
        {
            float timer = frog.Blackboard.StateTimer;
            Pierce(target.Id);
            BlastStep(.05f);
            Assert.Greater(frog.Blackboard.StateTimer, timer);
            Assert.AreEqual(ArenaExits.Result.TimingUncertain, Exits.Protection);
            Assert.True(Exits.Blocks(2 * Vector3.UnitX, .1f));
            Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 2));
        }
        else
        {
            Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
            Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 2));
            Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * -8));
        }
        Until(() => Exits.Count == 0);
        Assert.AreEqual(1, _bursts.Count);
        Assert.NotNull(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 2));
        if (lethal)
            Until(() => tells == 1);
    }

    [TestCase("opposed"), TestCase("post"), TestCase("hold"), TestCase("brief"), TestCase("volley")]
    [TestCase("landing"), TestCase("slow"), TestCase("drift"), TestCase("moving"), TestCase("dash")]
    public void ExplosiveProtectionKeepsPromises(string reason)
    {
        bool pair = reason == "opposed";
        BlastStart(a: pair ? Vector3.UnitX : default, b: pair ? -Vector3.UnitX : null);
        switch (reason)
        {
            case "opposed":
                _world.ClearApproach = Horizontal;
                break;
            case "post":
                _world.ClearApproach = (p, q, r) => East(p, q, r) && (p.X < 1.5f || r < .495f);
                break;
            case "hold":
                _walker.Hold(2);
                break;
            case "brief":
                _walker.Hold(.1f);
                break;
            case "slow":
                _walker.Speed.Add(new Modifier(ModifierKind.PercentMult, -.1f, this));
                break;
            case "moving":
                _walker.Speed.Base = 3.2f;
                _world.MoveInput = Vector2.UnitX;
                BlastStep(.125f);
                break;
            case "drift":
                _walker.AddDrift(Vector2.UnitY);
                break;
            case "dash":
                _run.MovementSkill();
                break;
            case "landing":
                Landing(0, .1f);
                break;
            case "volley":
                _world.ClearApproach = Horizontal;
                for (int i = 0; i < 32; i++)
                    Landing(i == 31 ? 2 : -2, 1.1f);
                break;
        }
        Pierce(Member(4).Id);
        if (pair)
            Pierce(Member(5).Id);
        BlastStep(.05f);
        var expected = reason switch
        {
            "brief" or "moving" or "landing" => ArenaExits.Result.Accepted,
            "dash" or "drift" => ArenaExits.Result.ForcedMotion,
            _ => ArenaExits.Result.NoWalk
        };
        Assert.AreEqual(expected, Exits.Protection);
        if (expected == ArenaExits.Result.Accepted)
        {
            AuditWalk();
            Assert.True(Exits.Blocks(Exits.Walk.End, .1f));
            Assert.LessOrEqual(Exits.Walk.Speed, 3);
        }
        Assert.AreEqual(pair ? 2 : 1, Exits.Count);
        TestContext.WriteLine($"{reason} {Exits.Protection}");
        BlastStep(1.5f);
        Assert.AreEqual(pair ? 2 : 1, _bursts.Count);
        Assert.Zero(Exits.Count);
    }

    [TestCase(0, 0), TestCase(.001f, 0), TestCase(0, 3.2f), TestCase(2.5f, -2.5f)]
    [TestCase(4, -4), TestCase(0, 6), TestCase(1, -1)]
    public void ExplosiveJoint(float x, float other)
    {
        ArenaWalk prior = default;
        for (int reverse = 0; reverse < 2; reverse++)
        {
            BlastStart(a: Vector3.UnitX * x, b: Vector3.UnitX * other);
            float hp = State.PlayerHp;
            Pierce(Member(4 + reverse).Id);
            Pierce(Member(5 - reverse).Id);
            BlastStep(.05f);
            Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
            AuditWalk();
            if (reverse == 0)
                prior = Exits.Walk;
            else
                Assert.AreEqual(prior, Exits.Walk);
            _world.PlayerPosition = prior.End;
            BlastStep(2);
            CollectionAssert.AreEqual(new[] { 4, 5 }, _bursts.Select(w => w.Ordinal));
            Assert.AreEqual(hp, State.PlayerHp);
            Stop();
        }
    }

    [Test]
    public void ExplosiveReplayAndTiers()
    {
        var reference = new List<object>();
        var rate = UnityEngine.Application.targetFrameRate;
        try
        {
            for (int tier = -1; tier <= 2; tier++)
            {
                if (tier >= 0)
                    UnityEngine.Application.targetFrameRate = new MobilePresentation((MobilePresentation.Tier)tier).FrameRate(false);
                var trace = new List<object>();
                BlastStart(b: Vector3.UnitZ);
                var cues = new ArenaCues(_run);
                if (tier >= 0)
                    foreach (var actor in _enemies.Registry.Alive)
                        cues.Bind(actor.Id);
                var random = _random.Capture();
                Observe<Action<EnemyDeath>>("Died", d => trace.Add((d.Id, d.Ordinal, d.Source)));
                _hub.Subscribe<ArenaExits.Cue>(e => trace.Add(e));
                Pierce(Member(5).Id);
                Kill(Member(4).Id);
                BlastStep(.05f);
                trace.Add((Exits.Walk, Exits.Protection, Exits.Blocks(Vector3.UnitX, .5f)));
                BlastStep(1.5f);
                Assert.AreEqual(random, _random.Capture());
                trace.Add((State.PlayerHp, State.Xp, State.ArenaTotals, State.EnemiesLeft, random));
                if (tier == -1)
                    reference = trace;
                else
                    CollectionAssert.AreEqual(reference, trace);
                Stop();
                Assert.Zero(Exits.Count);
            }
        }
        finally
        {
            UnityEngine.Application.targetFrameRate = rate;
        }
    }

    [TestCase("last"), TestCase("clearDue"), TestCase("defeatDue"), TestCase("finish")]
    [TestCase("end"), TestCase("restart"), TestCase("lethal")]
    public void ExplosiveCleanup(string edge)
    {
        BlastStart();
        var exits = Exits;
        if (edge is "last" or "clearDue" or "defeatDue")
        {
            for (int i = 0; i < 500 && State.EnemiesLeft > 2; i++)
            {
                foreach (var actor in _enemies.Registry.Alive)
                    if (actor.IsAlive && actor.Id != State.ArenaEnemyId(4) && actor.Id != State.ArenaEnemyId(5))
                        Pierce(actor.Id);
                Step();
            }
            Assert.AreEqual(2, State.EnemiesLeft);
            Pierce(Member(4).Id);
            if (edge != "last")
                BlastStep(1.375f);
            Pierce(Member(5).Id);
            Assert.AreEqual(2, exits.Count);
            if (edge == "defeatDue")
                LethalShot();
            BlastStep(.125f);
            if (edge == "defeatDue")
                Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
            else
            {
                Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
                Accept();
                Admit();
                Assert.AreEqual(27, State.ArenaWave);
            }
        }
        else
        {
            if (edge == "lethal")
                _combat.ApplyDamage(State.PlayerHp - 5, State.Time);
            Pierce(Member(4).Id);
            BlastStep(.05f);
            Assert.AreEqual(1, exits.Count);
            if (edge == "finish")
                Assert.True(_run.FinishArena(true, true));
            else if (edge == "lethal")
            {
                BlastStep(1.5f);
                Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
            }
            else
            {
                _run.End();
                _run.End();
                if (edge == "restart")
                {
                    Stop();
                    BlastStart();
                    Assert.AreEqual(PairOpening().Totals.Kills, State.ArenaTotals.Kills);
                    Assert.AreEqual(PairOpening().Plan.Random, _random.Capture());
                    Pierce(Member(4).Id);
                    Assert.AreEqual(1, Exits.Count);
                }
            }
        }
        Assert.AreEqual(edge == "lethal" ? 1 : 0, _bursts.Count);
        Assert.Zero(exits.Count);
        Assert.AreEqual(default(ArenaWalk), exits.Walk);
        Assert.False(exits.Blocks(default, 10));
    }

    [TestCase(ArenaObjective.Hunt), TestCase(ArenaObjective.Survival)]
    public void ExplosiveObjective(ArenaObjective objective)
    {
        bool Eligible(ArenaArrival a) => a.Id.Value is "enemy.frog" or "enemy.scorpion" &&
            a.Role == ArenaRole.Required && !a.Elite;
        var source = Reach(26, objective, p => p.Arrivals.Take(6).Any(Eligible));
        Stop();
        int n = source.Plan.Arrivals.First(Eligible).Ordinal;
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(n, new ContentId("modifier.explosive")));
        StartWithClosedGates(opening);
        int hits = 0;
        _hub.Subscribe<ArenaExits.Cue>(e => { if (e.Burst) hits++; });
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        Until(() => State.ArenaEnemyId(n) > 0);
        if (objective == ArenaObjective.Survival)
        {
            while (State.ArenaSurvivalRemaining > 1.5f)
            {
                _combat.Health.Heal(100);
                Step();
            }
        }
        else
            Until(() => State.ArenaHuntTarget(1) > 0);
        Pierce(Member(n).Id);
        Assert.AreEqual(1, Exits.Count);
        if (objective == ArenaObjective.Hunt)
        {
            Pierce(State.ArenaHuntTarget(0));
            Pierce(State.ArenaHuntTarget(1));
        }
        BlastStep(1.5f);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.Zero(Exits.Count);
        Assert.Zero(hits);
        Assert.AreEqual(source.Totals.Kills + (objective == ArenaObjective.Hunt ? 3 : 1), State.ArenaTotals.Kills);
    }

    private float CommitFrog(ArenaSnapshot opening)
    {
        // Both are real W26 appointments. The prior strike cannot be recalled.
        BlastStart(a: Vector3.UnitX * 1.6f, speed: 3.2f, saved: opening);
        Until(() => State.ArenaEnemyId(6) > 0);
        var frog = Member(6);
        Assert.AreEqual("enemy.frog", frog.Spec.Id.Value);
        Positions(frog, Vector3.UnitX * -1.15f, Member(4), Vector3.UnitX * 1.6f, .05f);
        Until(() => ((ChaserBehaviour)frog.Behaviour).State == ChaserState.Windup);
        for (int i = 0; i < 6; i++)
            BlastStep(.05f);
        Assert.AreEqual(.3f, frog.Blackboard.StateTimer, .00001f);
        float hp = State.PlayerHp;
        _enemies.ApplyHeroDamage(Member(4).Id, 999, State.Time, _combat);
        return hp;
    }

    [Test]
    public void ExplosiveCommittedFrog()
    {
        float hp = CommitFrog(PairOpening());
        Assert.AreEqual(1, Exits.Count);
        var w = Exits.Active[0];
        BlastStep(.05f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
        AuditWalk();
        Assert.AreEqual(-3.21, Exits.Walk.End.Z, .00001);
        Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.scorpion"), -Vector3.UnitZ * 2));
        BlastStep(.05f);
        Assert.AreEqual(10, hp - State.PlayerHp);
        Assert.True(Exits.Blocks(-Vector3.UnitZ * 2, .4f));
        Assert.AreEqual(w, Exits.Active[0]);
        TestContext.WriteLine($"W26 #6 windup 0.4 at -1.15. #4 died at {w.Centre} t={w.Start:F5}. Reaction hit {hp - State.PlayerHp}.");
        _world.PlayerPosition = -Vector3.UnitZ * 3;
        BlastStep(1.5f);
        Assert.AreEqual(w, _bursts.Single());
        Assert.AreEqual(10, hp - State.PlayerHp);
    }

    [TestCase(false), TestCase(true)]
    public void ExplosiveReactionHitAlsoLandsWithoutBlast(bool explosive)
    {
        // Change just the test copy of #4. Kill the same body at the same time.
        var source = PairOpening();
        var control = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            source.Plan.Modifiers.Where(m => m.Ordinal != 4)
                .Select(m => new ArenaPlan.Assignment(m.Ordinal, m.Id)).ToArray());
        CollectionAssert.AreEqual(source.Plan.Modifiers.Where(m => m.Ordinal != 4), control.Plan.Modifiers);
        float hp = CommitFrog(explosive ? source : control);
        Assert.AreEqual(explosive ? 1 : 0, Exits.Count);
        // Feed back the actual motor steps on the open floor. Take the same
        // southward walk in both runs, including the full reaction allowance.
        for (int step = 1; step <= 30; step++)
        {
            _world.PlayerPosition += _walker.Velocity * .05f;
            if (step == 8)
                _world.MoveInput = -Vector2.UnitY * (3f / 3.2f);
            BlastStep(.05f);
            Assert.AreEqual(step < 2 ? 0 : 10, hp - State.PlayerHp, $"step {step}");
            Assert.AreEqual(explosive && step < 30, Exits.Blocks(-Vector3.UnitZ * 2, .4f));
        }
        Assert.AreEqual(explosive ? 1 : 0, _bursts.Count);
        Assert.AreEqual(-3.283333f, State.PlayerPosition.Z, .0001f);
        Assert.Greater(Vector3.Distance(State.PlayerPosition, Vector3.UnitX * 1.6f), 2.995f);
        TestContext.WriteLine($"#4 explosive={explosive} #6 loss={hp - State.PlayerHp} impact={State.PlayerPosition}");
    }

    [TestCase(4, 7), TestCase(5, 6), TestCase(4, 5), TestCase(5, 4)]
    public void ExplosiveSpeciesPairs(int first, int second)
    {
        var id = new ContentId("modifier.explosive");
        var plan = ArenaDiskTests.WithSelection(PairOpening(), ArenaBalance.Initial(),
            new ArenaPlan.Assignment(Math.Min(first, second), id),
            new ArenaPlan.Assignment(Math.Max(first, second), id));
        foreach (float offset in new[] { 0, .25f })
        {
            BlastStart(a: Vector3.UnitZ * 10, saved: plan);
            Until(() => State.ArenaEnemyId(Math.Max(first, second)) > 0);
            var a = Member(first);
            var b = Member(second);
            Positions(a, default, b, Vector3.UnitZ * 1.75f, .05f);
            float hp = State.PlayerHp;
            Pierce(a.Id);
            var early = Exits.Active[0];
            if (offset > 0)
                BlastStep(offset);
            Pierce(b.Id);
            BlastStep(.05f);
            Assert.AreEqual(2, Exits.Count);
            Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
            AuditWalk();
            var warnings = Exits.Active.ToArray();
            Assert.AreEqual(early.Impact, warnings[0].Impact);
            Assert.AreEqual(early.Impact + offset, warnings[1].Impact);
            Assert.AreEqual(offset == 0 ? Math.Min(first, second) : first, warnings[0].Ordinal);
            Assert.True(Exits.Blocks(Exits.Walk.End, .1f));
            var walk = Exits.Walk;
            _world.PlayerPosition = walk.At(early.Impact);
            BlastStep(1.45f - offset + .00001f);
            Assert.AreEqual(offset == 0 ? 2 : 1, _bursts.Count);
            if (offset > 0)
            {
                Assert.True(Exits.Blocks(walk.End, .1f));
                _world.PlayerPosition = walk.End;
                BlastStep(offset);
            }
            CollectionAssert.AreEqual(warnings, _bursts);
            Assert.AreEqual(hp, State.PlayerHp);
            Assert.Zero(Exits.Count);
            Stop();
        }
    }

    [Test]
    public void ExplosiveFailedExtensionPreservesEarlierWalk()
    {
        // X only. The first body dies at -1. The second is outside the
        // protected segment until it dies beyond A's endpoint.
        BlastStart(a: -Vector3.UnitX, b: Vector3.UnitX * 4.5f);
        _world.ClearApproach = Horizontal;
        Pierce(Member(4).Id);
        BlastStep(.1f);
        var first = Exits.Active[0];
        var original = Exits.Walk;
        Assert.AreEqual(3.21, original.End.X, .0001);
        Pierce(Member(5).Id);
        BlastStep(.05f);
        var second = Exits.Active[1];
        Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
        Assert.AreEqual(original, Exits.Walk);
        Assert.True(_check(State, _world));
        Assert.Null(_enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 2));
        Assert.AreEqual(first.Impact + .1, second.Impact, .00001);
        float hp = State.PlayerHp;
        _world.PlayerPosition = original.End;
        BlastStep(1.351f);
        Assert.AreEqual(first, _bursts.Single());
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.False(Exits.Blocks(original.End, .1f));
        BlastStep(.1f);
        Assert.AreEqual(second, _bursts.Last());
        Assert.AreEqual(12, hp - State.PlayerHp);
    }

    [Test]
    public void ExplosiveIndependentHitDoesNotExcuseAvoidableAttack()
    {
        float hp = CommitFrog(PairOpening());
        // The fixed landing is on the south flank. Reject that flank even
        // though the previous melee is already due during reaction.
        var shots = Read<ProjectileSystem>("Projectiles");
        var target = -Vector3.UnitZ * 1.75f;
        shots.Fire(new Projectile(new ContentId("enemy.pitcher"), 1,
            target + Vector3.UnitX * 10, target, 10, .25f, 4, ShotSide.AtPlayer), State.Time);
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
        AuditWalk();
        var walk = Exits.Walk;
        Assert.Greater(Vector3.Distance(walk.At(Exits.Active[0].Start + 1), target), .745f);
        Assert.True(Exits.Blocks(walk.End, .1f));
        Assert.AreEqual(1, shots.InFlightCount);
        for (int step = 2; step <= 30; step++)
        {
            _world.PlayerPosition = walk.At(walk.Until - 1.5 + step * .05);
            BlastStep(.05f);
            Assert.AreEqual(10, hp - State.PlayerHp);
        }
        Assert.Zero(shots.InFlightCount);
        Assert.AreEqual(1, _bursts.Count);
    }

    [Test]
    public void ExplosiveWarm()
    {
        CommanderLane();
        var retire = (Action)typeof(EnemySystem).GetMethod("RetireWave", Internal).CreateDelegate(typeof(Action), _enemies);
        var begin = (Action<int>)typeof(ArenaEnemyRuntime).GetMethod("Begin", Internal)
            .CreateDelegate(typeof(Action<int>), Runtime);
        var exits = Exits;
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), exits);
        var resolve = (Action<RunState, bool>)typeof(ArenaExits).GetMethod("Resolve", Internal)
            .CreateDelegate(typeof(Action<RunState, bool>), exits);
        var flow = Read<object>("Arena");
        var protect = (Action<RunState, WorldSnapshot, bool, bool>)flow.GetType().GetMethod("Protect", Internal)
            .CreateDelegate(typeof(Action<RunState, WorldSnapshot, bool, bool>), flow);
        var id = new ContentId("enemy.scorpion");
        var effect = new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f);
        var one = new ArenaPlan.Modifier(39, new ContentId("modifier.explosive"), effect);
        var two = new ArenaPlan.Modifier(40, one.Id, effect);
        var rules = new ArenaPlan.RegularRules(1, 1.3f, 1, 1.3f, 1.2f, 2.4f, 1);
        _world.PlayerPosition = State.PlayerPosition;
        _blocked = false;
        int hits = 0, clean = 0;
        _hub.Subscribe<ArenaExits.Cue>(e => { if (e.Burst) hits++; });
        var shots = Read<ProjectileSystem>("Projectiles");
        for (int i = 0; i < 32; i++)
            Landing(-12, 2);
        var cues = new ArenaCues(_run);
        EnemyAgent Rent(int n, Vector3 position, ArenaPlan.Modifier? m)
        {
            _admitAlly(26, n, id, ArenaRole.Required, 0, false, m);
            var body = _rentAlly(id, position, n, 0, 26, false, rules);
            cues.Bind(body.Id);
            return body;
        }
        int queries = 0, rechecks = 0;
        var before = (Action<RunState, WorldSnapshot, bool>)flow.GetType().GetMethod("BeforeDecisions", Internal)
            .CreateDelegate(typeof(Action<RunState, WorldSnapshot, bool>), flow);
        Func<int> Counter(string name) => (Func<int>)typeof(ArenaExits).GetProperty(name, Internal).GetMethod
            .CreateDelegate(typeof(Func<int>), exits);
        var clearance = Counter("ClearanceChecks");
        var committed = Counter("CommitmentChecks");
        var rechecked = Counter("Rechecks");
        int trials = 0, checks = 0, commitments = 0, changed = 0;
        var senses = new WorldSnapshot(2);
        senses.AddEnemy();
        senses.AddEnemy();
        void Cycle(bool cancel, bool obstruct = false)
        {
            begin(26);
            _combat.Health.Reset();
            for (int i = 1; i <= 16; i++)
            {
                bool near = obstruct && i <= 2;
                var rental = Rent(i, near ? Vector3.UnitX * (i + .6f) : new Vector3(i - 8, 0, 12), null);
                if (near)
                {
                    senses.Enemies[i - 1].Id = rental.Id;
                    senses.Enemies[i - 1].Position = rental.Position;
                }
            }
            var a = Rent(39, default, one);
            var b = Rent(40, default, two);
            Pierce(a.Id);
            cues.Release(a.Id);
            Pierce(b.Id);
            cues.Release(b.Id);
            protect(State, _world, false, true);
            if (obstruct)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (exits.Protection == ArenaExits.Result.NoWalk)
                        rechecks++;
                    senses.Enemies[i].Position += Vector3.UnitZ * 2;
                    _enemies.Ingest(senses);
                    advance(.1 * (i + 1));
                    before(State, _world, false);
                }
                trials = exits.Candidates;
                checks = clearance();
                commitments = committed();
                changed = rechecked();
            }
            if (exits.Count == 2 && exits.Protection == ArenaExits.Result.Accepted)
                clean++;
            advance(.75);
            advance(1.5);
            resolve(State, cancel);
            retire();
            cues.Clear();
        }
        AllocationAssert.None(() =>
        {
            Cycle(false);
            Cycle(true);
        }, 128);
        Assert.AreEqual(258, clean);
        Assert.AreEqual(258, hits);
        _world.Dt = .05f;
        _world.ClearApproach = (p, q, r) => { queries++; return East(p, q, r); };
        AllocationAssert.None(() =>
        {
            queries = 0;
            Cycle(true, true);
        }, 128);
        Assert.AreEqual(387, clean);
        Assert.AreEqual(258, rechecks);
        TestContext.WriteLine($"revalidation trials={trials} checks={checks} commitments={commitments} changed={changed} queries={queries}");
        Assert.Zero(exits.Count);
        Assert.AreEqual(32, shots.InFlightCount);
    }

    [TestCase(999, 1, true), TestCase(1, 1, false), TestCase(999, .375f, false)]
    public void ExplosiveNextPulse(float potency, float duration, bool lethal)
    {
        BlastStart();
        var frog = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * -5);
        BlastStep(.05f);
        var target = Member(4);
        int tells = 0;
        _hub.Subscribe<EnemyTelegraph>(_ => tells++);
        _enemies.Poison(target.Id, potency, duration);
        for (int i = 0; i < 3; i++)
        {
            Positions(frog, Vector3.UnitX * -1.18f, target, default, .125f);
            Assert.AreEqual(lethal ? 0 : 1, tells);
            Assert.Zero(Exits.Count);
        }
        BlastStep(.125f);
        Assert.AreEqual(lethal ? 1 : 0, Exits.Count);
        if (lethal)
        {
            Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
            Assert.Zero(tells);
            Until(() => tells == 1);
            Assert.AreEqual(1, _bursts.Count);
        }
    }

    // Isolate outgoing factors below the selector. Each actor has its own single
    // effect. Feed its genuine death fact directly to the detached consumer.
    [TestCase("commander", 12.5f, 12), TestCase("enraged", 12, 12)]
    [TestCase("berserker", 13, 12), TestCase("synthetic", 12.5f, 15)]
    public void ExplosiveOutgoingIsolation(string comparison, float expectedAttack, float blast)
    {
        CommanderLane();
        var a = comparison switch
        {
            "enraged" => Rage(38, name: "frog", damage: 1.25f),
            "synthetic" => Ally(38, 0, damage: 1.25f),
            _ => Ally(38, 0, "frog", comparison == "berserker" ? comparison : null, damage: 1.25f)
        };
        if (comparison == "enraged")
        {
            Pierce(Ally(36, 2).Id);
            Pierce(Ally(37, 3).Id);
            Assert.AreEqual(2, a.ArenaBinding.Value.Stacks);
        }
        if (comparison == "commander")
            Assert.AreEqual(Flag(x: 4).Id, a.CommanderId);
        if (comparison == "berserker")
            _enemies.ApplyDamage(a.Id, a.Health.Current * .8f, State.Time, _combat);
        Assert.AreEqual(expectedAttack, _contact(a, 1).Value, .0001f);
        var facts = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", facts.Add);
        Pierce(a.Id);
        if (comparison == "berserker")
        {
            Assert.Zero(facts.Count);
            AgeLives(3);
        }
        var death = facts.Single();
        Assert.Zero(Exits.Count);
        Assert.AreEqual(comparison == "synthetic" ? 10 : 8, death.RawContactDamage);
        var effect = new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f);
        typeof(ArenaExits).GetMethod("Promise", Internal).Invoke(Exits, new object[] { death, effect });
        float hp = State.PlayerHp;
        typeof(ArenaExits).GetMethod("Advance", Internal).Invoke(Exits, new object[] { Exits.Active[0].Impact });
        typeof(ArenaExits).GetMethod("Resolve", Internal).Invoke(Exits, new object[] { State, false });
        Assert.AreEqual(blast, hp - State.PlayerHp);
        TestContext.WriteLine($"{comparison} raw={death.RawContactDamage} attack={expectedAttack} blast={hp - State.PlayerHp}");
    }

    [Test]
    public void ExplosiveLongClockAndTwoOverdueImpacts()
    {
        BlastStart(b: Vector3.UnitX);
        var advance = (Action<double>)typeof(ArenaExits).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<double>), Exits);
        var resolve = (Action<RunState, bool>)typeof(ArenaExits).GetMethod("Resolve", Internal)
            .CreateDelegate(typeof(Action<RunState, bool>), Exits);
        const double start = 1 << 26;
        advance(start);
        Kill(Member(5).Id);
        advance(start + .125);
        Kill(Member(4).Id);
        Assert.AreEqual(start + 1.5, Exits.Active[0].Impact);
        Assert.AreEqual(start + 1.625, Exits.Active[1].Impact);
        float hp = State.PlayerHp;
        advance(start + 2);
        resolve(State, false);
        resolve(State, false);
        CollectionAssert.AreEqual(new[] { 5, 4 }, _bursts.Select(w => w.Ordinal));
        Assert.AreEqual(12, hp - State.PlayerHp);
        Assert.Zero(Exits.Count);
    }

    [TestCase(0), TestCase(-.01f), TestCase(150.01f), TestCase(float.NaN), TestCase(float.PositiveInfinity)]
    public void ExplosiveInvalidPercent(float percent)
    {
        var settings = ArenaBalance.Initial();
        settings.Effects = settings.Effects with { BlastBaseDamage = percent };
        Assert.Catch<ArgumentException>(() => new ArenaBalance(settings, true));
    }

    [Test]
    public void ExplosiveWrongWaveAndRepair()
    {
        BlastStart();
        var body = Member(4);
        int old = body.Id;
        var stale = (EnemyDeath)Activator.CreateInstance(typeof(EnemyDeath), Internal, null,
            new object[] { body, DamageOwner.Friendly, 25 }, null);
        Step(missing: old);
        Assert.Zero(Exits.Count);
        Until(() => State.ArenaEnemyId(4) > old);
        var repaired = Member(4);
        Assert.True(repaired.ArenaBinding.Value.Modifier.Value.Effect is ArenaPlan.Explosive);
        typeof(ArenaEnemyRuntime).GetMethod("Death", Internal).Invoke(Runtime, new object[] { repaired, stale });
        Assert.Zero(Exits.Count);
        Pierce(repaired.Id);
        var warning = Exits.Active[0];
        Assert.AreEqual(26, warning.Wave);
        Assert.AreEqual(4, warning.Ordinal);
        BlastStep(1.5f);
        Assert.AreEqual(warning, _bursts.Single());
        Assert.AreEqual(PairOpening().Totals.Kills + 1, State.ArenaTotals.Kills);
    }

    [TestCase("frog", 1.18f), TestCase("scorpion", 1.4f), TestCase("mossguard", 1.45f)]
    [TestCase("pitcher", 10), TestCase("bullfrog", 4), TestCase("panther", 5)]
    public void ExplosiveBeforeAndAfterTell(string name, float distance)
    {
        for (int first = 0; first < 2; first++)
        {
            BlastStart();
            // Put the Pitcher downrange as in the actual one-lane walk. At
            // -10 the shrinking time of flight can safely admit Aim by .30 s.
            float x = name == "pitcher" ? distance : -distance;
            var actor = _enemies.SpawnSummon(new ContentId("enemy." + name), x * Vector3.UnitX);
            int tells = 0;
            _hub.Subscribe<EnemyTelegraph>(_ => tells++);
            _world.Dt = .05f;
            if (first == 1)
                Until(() => tells == 1);
            float timer = actor.Blackboard.StateTimer;
            Pierce(Member(4).Id);
            var fixedCue = Exits.Active[0];
            Step();
            TestContext.WriteLine($"{name} told={first} safety={Exits.Protection}");
            if (first == 1)
            {
                Assert.Greater(actor.Blackboard.StateTimer, timer);
                Assert.AreEqual(1, tells);
            }
            else
            {
                Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
                for (int i = 1; i < 6; i++)
                    Step();
                Assert.Zero(tells);
                Until(() => tells > 0);
            }
            Until(() => Exits.Count == 0);
            Assert.AreEqual(fixedCue, _bursts.Single());
            Stop();
        }
    }

    [Test]
    public void ExplosiveVoluntaryWaitCannotResetA()
    {
        BlastStart(b: Vector3.UnitZ * 10);
        var hp = State.PlayerHp;
        Pierce(Member(4).Id);
        BlastStep(.05f);
        Assert.AreEqual(ArenaExits.Result.Accepted, Exits.Protection);
        var original = Exits.Active[0];
        BlastStep(1.2f);
        Pierce(Member(5).Id);
        BlastStep(.125f);
        Assert.AreEqual(ArenaExits.Result.NoWalk, Exits.Protection);
        Assert.AreEqual(original, Exits.Active[0]);
        BlastStep(.125f);
        Assert.AreEqual(12, hp - State.PlayerHp);
        Assert.AreEqual(original, _bursts.Single());
        Assert.AreEqual(1, Exits.Count);
        BlastStep(1.25f);
        Assert.AreEqual(2, _bursts.Count);
        Assert.AreEqual(12, hp - State.PlayerHp);
    }
}
