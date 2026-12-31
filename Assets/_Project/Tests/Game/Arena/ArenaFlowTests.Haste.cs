using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test]
    public void HasteProductionSuccessorKeepsTheOldArmoredWave() => CheckSuccessor(false);

    [Test]
    public void ShieldProductionSuccessorKeepsTheOldArmoredWave() => CheckSuccessor(true);

    private void CheckSuccessor(bool shield)
    {
        var original = _catalog;
        ArenaSnapshot accepted;
        try
        {
            var settings = ArenaBalance.Initial();
            settings.Modifiers[1].Gate = settings.Modifiers[1].Gate with { Enabled = false };
            settings.Modifiers[2].Gate = settings.Modifiers[2].Gate with { Enabled = false };
            _catalog = ArenaDiskTests.WithBalance(original, settings);
            accepted = Reach(12, ArenaObjective.Survival, p =>
                p.Modifiers.Count == 1 && p.Modifiers[0].Ordinal == 9);
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        Assert.AreEqual(1, accepted.Seed);
        try
        {
            if (!shield)
            {
                var settings = ArenaBalance.Initial();
                settings.Modifiers[2].Gate = settings.Modifiers[2].Gate with { Enabled = false };
                _catalog = ArenaDiskTests.WithBalance(original, settings);
            }
            Start(accepted.Seed, opening: accepted);
        }
        finally
        {
            _catalog = original;
        }
        _world.Dt = .125f;
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        Until(() => State.ArenaEnemyId(9) > 0);
        var armored = Member(9);
        Assert.Zero(armored.Health.GrantedShield);
        Assert.AreEqual(accepted.Plan.Modifiers.Single(), armored.ArenaBinding.Value.Modifier);
        CheckSpeed(armored, 1.03f);
        Assert.AreEqual(15, _enemies.ApplyHeroDamage(armored.Id, 20, State.Time, _combat).ToHp);
        Until(() => _run.OpeningRecorder.NeedsCapture);
        var rest = Accept();
        var assignment = rest.Plan.Modifiers.Single();
        Assert.AreEqual((13, 5), (rest.Plan.Wave, assignment.Ordinal));
        if (shield)
            Assert.AreEqual(new ArenaPlan.Shielded(.4f), assignment.Effect);
        else
            Assert.AreEqual(new ArenaPlan.Haste(.15f), assignment.Effect);
        var next = Admit();
        Assert.AreSame(rest.Plan, next.Plan);
        Until(() => State.ArenaEnemyId(5) > 0);
        var pitcher = Member(5);
        Assert.AreEqual("enemy.pitcher", pitcher.Spec.Id.Value);
        Assert.AreEqual(assignment, pitcher.ArenaBinding.Value.Modifier);
        CheckSpeed(pitcher, shield ? 1.03f : 1.1845f);
        Assert.AreEqual(shield ? 14.56f : 0, pitcher.Health.GrantedShield, .00001);
        Assert.AreEqual(shield ? 0 : 4, _enemies.ApplyHeroDamage(pitcher.Id, 4, State.Time, _combat).ToHp);
        Assert.AreEqual(shield ? 10.56f : 0, pitcher.Health.GrantedShield, .00001);
    }

    // Start both clocks on the same recorded opening. Only the assignment changes.
    private EnemyAgent AttackLane(ArenaSnapshot source, int ordinal, bool direct, bool shield = false)
    {
        Stop();
        var input = ArenaBalance.Initial();
        var opening = direct ? ArenaDiskTests.WithSelection(source, input,
            new ArenaPlan.Assignment(ordinal, new ContentId(shield ? "modifier.shielded" : "modifier.haste"))) :
            ArenaDiskTests.WithSelection(source, input);
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        float warning = -1;
        using var watch = _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Ordinal == ordinal && e.Progress == 0)
                warning = State.Time;
        });
        Until(() => State.ArenaEnemyId(ordinal) != 0);
        Assert.GreaterOrEqual(warning, 0);
        Assert.AreEqual(1, State.Time - warning, .051f);
        var actor = Member(ordinal);
        Assert.AreEqual(direct && !shield, actor.ArenaBinding.Value.Modifier?.Effect is ArenaPlan.Haste);
        Assert.AreEqual(direct && shield ? actor.Health.MaxHp.Value * .4f : 0, actor.Health.GrantedShield);
        foreach (var other in _enemies.Registry.Alive)
            if (other.Id != actor.Id)
                _enemies.Stun(other.Id, 30);
        _blocked = true;
        return actor;
    }

    [TestCase(11, 1.03f, 1.1845f, .9476f)]
    [TestCase(26, 1.10f, 1.265f, 1.012f)]
    public void HasteApproachAndControl(int wave, float plain, float fast, float slowed)
    {
        var source = Reach(wave, ArenaObjective.Normal, p =>
            p.Arrivals.Any(r => r.Id.Value == "enemy.pitcher" && r.Group == 1));
        int ordinal = source.Plan.Arrivals.First(r => r.Id.Value == "enemy.pitcher").Ordinal;
        var distances = new List<float>();
        var clocks = new List<int>();
        foreach (bool direct in new[] { false, true })
        {
            var actor = AttackLane(source, ordinal, direct);
            int id = actor.Id;
            var position = _world.PlayerPosition + Vector3.UnitX * 20;
            int ticks = 0;
            void Walk()
            {
                _world.EnemyCount = 0;
                foreach (var body in _enemies.Registry.Alive)
                {
                    ref var sense = ref _world.AddEnemy();
                    sense.Id = body.Id;
                    sense.Position = body.Id == id ? position : body.Position;
                    sense.HasLineOfSight = true;
                }
                _intents.Clear();
                _run.Tick(_world);
                position += _intents.EnemyMoves.Single(m => m.Id == id).Velocity * _world.Dt;
                ticks++;
            }
            Walk(); // Idle to approach
            var start = position;
            float expected = direct ? fast : plain;
            CheckSpeed(actor, expected);
            for (int i = 0; i < 8; i++)
                Walk();
            float distance = Vector3.Distance(position, start);
            Assert.AreEqual(actor.Spec.MoveSpeed * expected * .4f, distance, .00002f);
            distances.Add(distance);
            while (((SpitterBehaviour)actor.Behaviour).State != SpitterState.Aim && ticks < 80)
                Walk();
            Assert.Less(ticks, 80);
            clocks.Add(ticks);
            TestContext.WriteLine($"W{wave} direct={direct} speed={actor.MoveSpeed.Value:R} distance={distance:R} aim={ticks * .05f}");
            _enemies.Slow(id, .2f, 3);
            CheckSpeed(actor, direct ? slowed : plain * .8f);
            _enemies.Haste(id, .01f, 3);
            CheckSpeed(actor, (direct ? fast + plain * .01f : plain * 1.01f) * .8f);
            _enemies.Haste(id, .25f, .25f);
            _enemies.Haste(id, .1f, 5);
            _enemies.Haste(id, .25f, .5f);
            _enemies.Stun(id, .25f);
            float combined = wave == 11 && !direct ? 1.03f : 1.04f;
            CheckSpeed(actor, combined);
            _world.Dt = 0;
            Step();
            Assert.AreEqual(.5f, actor.CrowdControl.Remaining(_enemies.Statuses.Hasted));
            _world.Dt = .25f;
            Step();
            Assert.False(actor.CrowdControl.IsStunned);
            CheckSpeed(actor, combined);
            Step();
            CheckSpeed(actor, direct ? slowed : plain * .8f);
            _world.Dt = 2.5f;
            Step();
            CheckSpeed(actor, expected);
        }
        Assert.AreEqual(1.15f, distances[1] / distances[0], .00002f);
        Assert.Less(clocks[1], clocks[0]);
    }

    [Test]
    public void HasteCapEdgesWithPreexistingSlow()
    {
        MovementLane();
        var actor = RentRegular("frog", 12, 1);
        _enemies.Slow(actor.Id, .2f, .5f);
        foreach (float bonus in new[] { .15f, .2999f, .30f, .3001f })
        {
            _enemies.SetDirectMovementBonus(actor.Id, .15f);
            if (bonus > .15f)
                _enemies.Haste(actor.Id, bonus - .15f, 2);
            CheckSpeed(actor, Math.Min(1 + bonus, 1.3f) * .8f);
        }
        _world.Dt = .5f;
        Step();
        CheckSpeed(actor, 1.3f);
        var late = RentRegular("frog", 14, 51);
        _enemies.SetDirectMovementBonus(late.Id, .15f);
        CheckSpeed(late, 1.30f);
    }

    [TestCase("frog", 1)]
    [TestCase("scorpion", 1)]
    [TestCase("pitcher", 11)]
    [TestCase("jackal", 10)]
    public void HasteExecutionUsesTheSameClock(string name, int metres) => CompareAttackClock(name, metres, false);

    [TestCase("frog", 1)]
    [TestCase("scorpion", 1)]
    [TestCase("pitcher", 11)]
    public void ShieldExecutionUsesTheSameClock(string name, int metres) => CompareAttackClock(name, metres, true);

    private void CompareAttackClock(string name, int metres, bool shield)
    {
        var source = ModifiedOpening(body: "enemy." + name);
        var reference = new List<object>();
        foreach (bool direct in new[] { false, true })
        {
            var actor = AttackLane(source, source.Plan.Modifiers.Single().Ordinal, direct, shield);
            var trace = new List<object>();
            _world.PlayerPosition = actor.Position + Vector3.UnitX * metres;
            int tick = 0, tells = 0, shots = 0;
            using var watch = _hub.Subscribe<EnemyTelegraph>(e =>
            {
                if (e.Id != actor.Id)
                    return;
                tells++;
                trace.Add((tick, e.Duration));
                Assert.AreEqual(actor.Spec.WindupTime, e.Duration);
            });
            using var projectile = _hub.Subscribe<ProjectileFired>(e =>
            {
                if (e.SourceId != actor.Id)
                    return;
                shots++;
                float speed = Vector3.Distance(e.Origin, e.Target) / e.FlightTime;
                Assert.AreEqual(7, speed, .0001f);
                trace.Add((tick, e.Origin, e.Target, e.FlightTime));
                TestContext.WriteLine($"{name} direct={direct} tick={tick} speed={speed:R} flight={e.FlightTime:R}");
            });
            string last = "";
            float hp = State.PlayerHp;
            for (tick = 1; tick <= 100 && tells < 2; tick++)
            {
                Step();
                string phase = actor.Behaviour is ChaserBehaviour melee ? melee.State.ToString() :
                    ((SpitterBehaviour)actor.Behaviour).State.ToString();
                if (last != phase)
                    TestContext.WriteLine($"{name} direct={direct} tick={tick} {phase}");
                last = phase;
                trace.Add((State.Time, phase, actor.Blackboard.StateTimer, actor.Health.Current,
                    actor.ContactDamage.Value, State.PlayerHp, _random.Capture()));
                if (phase is "Recover" or "Release" or "Strike" or "Aim")
                    Assert.Zero(_intents.EnemyMoves.Single(m => m.Id == actor.Id).Velocity.Length());
            }
            Assert.AreEqual(2, tells);
            Assert.AreEqual(metres == 1 ? 0 : 1, shots);
            Assert.AreEqual(actor.ContactDamage.Value, hp - State.PlayerHp, .001f);
            if (direct)
                CollectionAssert.AreEqual(reference, trace);
            else
                reference = trace;
        }
    }
}
