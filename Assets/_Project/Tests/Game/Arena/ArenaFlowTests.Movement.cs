using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private void MovementLane()
    {
        Start();
        _blocked = true;
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = 1f / 32;
    }

    [Test]
    public void MovementInputsResolveFromBaseAndLeaveOtherOwnersAlone()
    {
        MovementLane();
        var actor = RentRegular("frog", 12, 26);
        int id = actor.Id;
        Assert.True(_enemies.SetDirectMovementBonus(id, .15f));
        CheckSpeed(actor, 1.265f);
        _enemies.SetDirectMovementBonus(id, .15f);
        _enemies.SetCommanderMovementBonus(id, .15f);
        CheckSpeed(actor, 1.30f);
        _enemies.SetDirectMovementBonus(id, .02f);
        _enemies.SetCommanderMovementBonus(id, .04f);
        _enemies.Haste(id, .05f, _world.Dt);
        CheckSpeed(actor, 1.221f);
        Step();
        CheckSpeed(actor, 1.166f);
        _enemies.SetDirectMovementBonus(id, 0);
        CheckSpeed(actor, 1.144f);
        _enemies.SetCommanderMovementBonus(id, 0);
        CheckSpeed(actor, 1.1f);

        var other = new object();
        actor.MoveSpeed.Add(new Modifier(ModifierKind.PercentMult, -.1f, other));
        _enemies.SetCommanderMovementBonus(id, float.MaxValue);
        Assert.False(_enemies.SetCommanderMovementBonus(id, float.NaN));
        Assert.False(_enemies.SetDirectMovementBonus(id, float.PositiveInfinity));
        Assert.False(_enemies.SetDirectMovementBonus(id, -.1f));
        CheckSpeed(actor, 1.3f * .9f);
        _enemies.SetCommanderMovementBonus(id, 0);
        CheckSpeed(actor, 1.1f * .9f);
        Assert.AreEqual(1, actor.MoveSpeed.RemoveAll(other));
        CheckSpeed(actor, 1.1f);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void NativeHasteAndOverlappingSlowsExpireOnTheirOwnTicks(bool hasteFirst)
    {
        MovementLane();
        var actor = RentRegular("bullfrog", 12, 26, true);
        int id = actor.Id;
        float dt = _world.Dt;
        float haste = (hasteFirst ? 3 : 5) * dt;
        float slow = (hasteFirst ? 5 : 3) * dt;
        var events = new List<EnemyStatusChanged>();
        _hub.Subscribe<EnemyStatusChanged>(e => events.Add(e));
        _enemies.Haste(id, .1f, 10);
        _enemies.Haste(id, .25f, dt);
        _enemies.Haste(id, .2f, 30);
        Assert.AreEqual(dt, actor.CrowdControl.Remaining(_enemies.Statuses.Hasted));
        _enemies.Haste(id, .25f, haste);
        _enemies.Haste(id, .25f, haste);
        _enemies.Haste(id, .25f, dt);
        _enemies.Slow(id, .2f, dt);
        _enemies.Slow(id, .2f, slow);
        _enemies.Slow(id, .5f, 2 * dt);
        _enemies.Slow(id, .1f, dt);
        CheckSpeed(actor, .65f);
        _world.Dt = 0;
        Step();
        Assert.AreEqual(haste, actor.CrowdControl.Remaining(_enemies.Statuses.Hasted));
        _world.Dt = dt;
        Step();
        CheckSpeed(actor, .65f);
        Step();
        CheckSpeed(actor, 1.04f);
        Assert.AreEqual(5, events.Count);
        Step();
        CheckSpeed(actor, hasteFirst ? .88f : 1.30f);
        Assert.AreEqual(6, events.Count);
        Step();
        CheckSpeed(actor, hasteFirst ? .88f : 1.30f);
        Step();
        CheckSpeed(actor, 1.1f);
        Step();
        const string h = EnemyStatuses.HastedKey, s = EnemyStatuses.SlowedKey;
        Assert.AreEqual(new[] { h, h, h, s, s, hasteFirst ? h : s, hasteFirst ? s : h },
            events.Select(e => e.Status.Value));
        Assert.AreEqual(new[] { 10, dt, haste, dt, slow, 0, 0 }, events.Select(e => e.Seconds));
        Assert.True(events.All(e => e.EnemyId == id && e.Stacks == 1));
    }

    [Test]
    public void ControlStopsAChaseAndNoSourceLeaksToTheNextRental()
    {
        MovementLane();
        var actor = RentRegular("panther", 14, 26);
        int id = actor.Id;
        _enemies.SetCommanderMovementBonus(id, .15f);
        _enemies.SetDirectMovementBonus(id, .15f);
        _enemies.Slow(id, .2f, 5);
        _enemies.Haste(id, .25f, 5);
        _enemies.Root(id, 3 * _world.Dt);
        _enemies.Stun(id, 2 * _world.Dt);
        float Speed()
        {
            Step();
            return _intents.EnemyMoves.Single(m => m.Id == id).Velocity.Length();
        }
        Assert.Zero(Speed());
        Assert.Zero(Speed());
        Assert.AreEqual(actor.Spec.MoveSpeed * 1.04f, Speed(), .00001f);
        _enemies.Stun(id, 1);
        _enemies.Root(id, 1);
        Assert.True(_enemies.Despawn(id));
        var next = RentRegular("panther", 14, 11);
        Assert.AreSame(actor, next);
        Assert.False(_enemies.SetDirectMovementBonus(id, .15f));
        Assert.False(_enemies.SetCommanderMovementBonus(id, .15f));
        Assert.False(next.CrowdControl.IsStunned || next.CrowdControl.IsRooted);
        Assert.Zero(next.CrowdControl.SlowFraction);
        Assert.False(next.CrowdControl.Has(_enemies.Statuses.Hasted));
        CheckSpeed(next, 1.03f);
    }

    [TestCase("scorpion", 14, 1)]
    [TestCase("pitcher", 16, 1)]
    [TestCase("pitcher", 6, 1)]
    [TestCase("jackal", 6, .7f)]
    [TestCase("panther", 14, 1)]
    [TestCase("shaman", 15, 1)]
    [TestCase("shaman", 3, 1.4f)]
    [TestCase("jackal-priest", 15, 1)]
    [TestCase("mossguard", 14, 1)]
    public void OrdinaryMovementKeepsAuthoredBehaviourMultipliers(string name, int distance, float gait)
    {
        MovementLane();
        var actor = RentRegular(name, distance, 26);
        _enemies.Haste(actor.Id, .25f, 3.5f);
        _enemies.Slow(actor.Id, .2f, 1);
        Step();
        Step();
        var velocity = _intents.EnemyMoves.Single(m => m.Id == actor.Id).Velocity;
        Assert.AreEqual(actor.Spec.MoveSpeed * 1.04f * gait, velocity.Length(), .0001f);
    }

    [TestCase("frog", 12)]
    [TestCase("frog", 1)]
    [TestCase("bullfrog", 6)]
    [TestCase("panther", 6)]
    [TestCase("viper", 6)]
    [TestCase("crosswind-viper", 6)]
    public void SameFactsPreserveGaitAndCommittedTravel(string name, int distance)
    {
        // Hold sensed positions fixed so earlier arrival cannot change the decision tick.
        MovementLane();
        var baseline = RentRegular(name, distance, 1);
        var fast = RentRegular(name, distance, 26);
        _enemies.Haste(fast.Id, .25f, 5);
        bool walked = false, rested = false, recovered = false;
        float travel = 0;
        for (int i = 0; i < 100; i++)
        {
            Step();
            var a = _intents.EnemyMoves.Single(m => m.Id == baseline.Id);
            var b = _intents.EnemyMoves.Single(m => m.Id == fast.Id);
            bool walking, flying;
            if (baseline.Behaviour is ChaserBehaviour chaser)
            {
                Assert.AreEqual(chaser.State, ((ChaserBehaviour)fast.Behaviour).State);
                flying = chaser.State == ChaserState.Air;
                walking = !flying;
                recovered |= chaser.State == ChaserState.Recover;
            }
            else
            {
                var state = ((LungerBehaviour)baseline.Behaviour).State;
                Assert.AreEqual(state, ((LungerBehaviour)fast.Behaviour).State);
                flying = state == LungerState.Dash;
                walking = state == LungerState.Stalk;
                recovered |= state == LungerState.Recover;
            }
            Assert.AreEqual(a.Velocity.Length() * (walking ? 1.3f : 1), b.Velocity.Length(), .0001f);
            Assert.AreEqual(a.LandingPosition, b.LandingPosition);
            if (flying)
                travel += b.Velocity.Length() * _world.Dt;
            walked |= a.Velocity != Vector3.Zero;
            rested |= walked && a.Velocity == Vector3.Zero;
            if (recovered)
                break;
        }
        if (distance == 12)
            Assert.True(walked && rested);
        else
            Assert.True(recovered);
        Assert.AreEqual(name == "bullfrog" ? distance : baseline.Spec.Lunge?.Length ?? 0, travel, .001f);
    }

    private delegate EnemyAgent SpawnRental(ContentId id, Vector3 position, int ordinal, int parent,
        int wave, bool elite, ArenaPlan.RegularRules? rules);

    [Test]
    public void WarmMovementRefreshExpiryAndReuseAllocateNothing()
    {
        MovementLane();
        var spawn = (SpawnRental)typeof(EnemySystem).GetMethod("SpawnArrival", Internal)
            .CreateDelegate(typeof(SpawnRental), _enemies);
        var rules = ArenaPlan.RegularRules.Resolve(_catalog.Mode(ArenaSnapshot.Mode).Balance, 26, false, false);
        var frog = new ContentId("enemy.frog");
        AllocationAssert.None(() =>
        {
            int id = spawn(frog, Vector3.UnitX * 12, 0, 0, 26, false, rules).Id;
            _enemies.SetDirectMovementBonus(id, .15f);
            _enemies.SetCommanderMovementBonus(id, .05f);
            _enemies.Haste(id, .15f, _world.Dt);
            _enemies.Haste(id, .25f, _world.Dt);
            _enemies.Haste(id, .25f, 2 * _world.Dt);
            _enemies.Slow(id, .2f, 3 * _world.Dt);
            _enemies.Slow(id, .4f, _world.Dt);
            _enemies.Root(id, 2 * _world.Dt);
            _enemies.Stun(id, _world.Dt);
            Step();
            _enemies.SetCommanderMovementBonus(id, 0);
            Step();
            Step();
            _enemies.Despawn(id);
        }, 256);
    }
}
