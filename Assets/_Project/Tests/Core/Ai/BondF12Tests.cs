using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Ai;

public sealed class BondF12Tests
{
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f);
    private readonly ContentId _foe = new("enemy.test");
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private SimulatedClock _clock;
    private PlayerMotor _motor;
    private PetAgent Lead => _pets.Pets[0];
    private RideState Ride => _pets.Ride;

    [SetUp]
    public void Setup()
    {
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        _clock = new SimulatedClock();
        _pets = new PetSystem(_hound, _events, _intents);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        var movement = new MovementSpec(4f, 0.1f, 0.1f, 360f);
        _motor = new PlayerMotor(movement, Vector3.UnitZ);
        var hero = new CharacterSpec(new ContentId("hero.bond"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, movement, new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f), pet: _hound);
        _combat = new PlayerCombat(hero, _events, _intents, 16);
        var foe = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser, isLight: true);
        _enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { foe }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
    }

    private void Call(int rank = 1)
    {
        new ApexFormHandler(_pets, _clock, _enemies).Apply(new ApexForm(rank), this);
        Assert.That(_pets.SetRide(true, 0f), Is.True);
    }

    private void Frame(float now, Vector3 player = default, Func<Vector3, Vector3, Vector3?> trace = null)
    {
        _intents.Clear();
        _pets.Tick(now - _clock.Now, now, player, _enemies, _combat, traceCover: trace);
        _clock.Now = now;
    }

    private void Sense(Vector3 position, Vector3 owner)
    {
        var world = new WorldSnapshot(16) { PlayerPosition = owner };
        ref EnemySense pet = ref world.AddPet();
        pet.Id = Lead.Id;
        pet.Position = position;
        _pets.Ingest(world);
    }

    [TestCase(1, 8f)]
    [TestCase(2, 10f)]
    public void Far_MovingOwner_UsesObservedTravel(int rank, float duration)
    {
        Call(rank);
        Vector3 position = new(-12f, 0f, 0f);
        for (int step = 1; step <= 60; step++)
        {
            float now = step * 0.1f;
            Vector3 player = new(12f - now, 0f, 0f);
            Sense(position, player);
            Assert.That(_pets.SetRide(true, now), Is.True);
            Frame(now, player);
            if (Ride.Mounted)
            {
                Assert.That(_intents.PetMoves, Is.Empty);
                Assert.That(now, Is.EqualTo(4.6f).Within(0.001f));
                Assert.That(_pets.ReadPose(Lead.Id, now).Bond.ApexRemaining, Is.EqualTo(duration - now));
                Assert.That(_events.Count<RideChanged>(), Is.EqualTo(2));
                return;
            }
            Assert.That(Lead.Position, Is.EqualTo(position));
            Assert.That(_intents.PetMoves.Count, Is.EqualTo(1));
            Vector3 velocity = _intents.PetMoves[0].Velocity;
            Assert.That(velocity, Is.EqualTo(Vector3.UnitX * 4f));
            position += velocity * 0.1f;
        }
        Assert.Fail("Did not arrive");
    }

    [TestCase(1.5f, true)]
    [TestCase(1.5001f, false)]
    public void Wall_PreventsSeatUntilClear(float distance, bool expected)
    {
        Call();
        Sense(Vector3.UnitX * distance, default);
        Frame(0.1f, default, (from, to) => from);
        Assert.That(Ride.Mounted, Is.False);
        Assert.That(_intents.PetMoves[0].Velocity, Is.EqualTo(Vector3.Zero));
        Frame(0.2f);
        Assert.That(Ride.Mounted, Is.EqualTo(expected));
    }

    [Test]
    public void Cancel_ThenExpireBeforeArrival()
    {
        Assert.That(_pets.SetRide(true, 0f), Is.False);
        Call();
        Frame(0f);
        Assert.That(Ride.Phase, Is.EqualTo(RidePhase.Calling));
        Assert.That(_pets.SetRide(false, 0.1f), Is.True);
        Frame(1f);
        Assert.That(Ride.Phase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(_pets.SetRide(true, 1f), Is.True);
        Frame(7.9999f, Vector3.UnitX * 100f);
        Assert.That(Ride.Phase, Is.EqualTo(RidePhase.Calling));
        Frame(8f);
        Assert.That(Ride.Phase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(_pets.SetRide(true, 8f), Is.False);
        Assert.That(_events.Count<RideChanged>(), Is.EqualTo(4));
    }

    [Test]
    public void EntryWaitsForLandingAndNewSense()
    {
        _enemies.Spawn(_foe, Lead.Position + Vector3.UnitX * 5f);
        Call(3);
        Frame(0.2f);
        Assert.That(_intents.PetMoves, Is.Empty);
        Frame(0.35f);
        Assert.That(_events.Count<PetLanded>(), Is.EqualTo(1));
        Assert.That(Ride.Mounted, Is.False);
        Frame(0.4f, Lead.Position);
        Assert.That(Ride.Mounted, Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ControllerOnly_DashClampedToDuration(bool moving)
    {
        Call();
        Frame(0.1f);
        Assert.That(_pets.SetRide(true, 0.1f), Is.True);
        Assert.That(_events.Count<RideChanged>(), Is.EqualTo(2));
        Ride.RequestDash(0.1f);
        Vector2 input = moving ? Vector2.UnitX : Vector2.Zero;
        _motor.TickMounted(0.05f, 0.15f, input, Ride);
        Vector3 travelled = _motor.Velocity * 0.05f;
        Ride.RequestDash(0.15f);
        _motor.TickMounted(0f, 0.15f, input, Ride);
        Assert.That(Ride.Dashing, Is.True);
        _motor.TickMounted(0.6f, 0.75f, -input, Ride);
        travelled += _motor.Velocity * 0.6f;
        Assert.That(travelled, Is.EqualTo((moving ? Vector3.UnitX : Vector3.UnitZ) * 3f));
        Assert.That(Ride.Dashing, Is.False);
        Ride.RequestDash(1f);
        _motor.TickMounted(0.1f, 1f, Vector2.UnitX, Ride);
        Assert.That(_motor.Velocity, Is.EqualTo(Vector3.UnitX * 4f));
        Sense(Vector3.UnitZ * 40f, Vector3.UnitX);
        Frame(1f, Vector3.UnitX);
        Assert.That(Lead.Position, Is.EqualTo(Vector3.UnitX));
        Assert.That(_intents.PetMoves, Is.Empty);
        Assert.That(_events.Count<Swapped>(), Is.Zero);
    }

    [Test]
    public void PendingDash_CannotCrossSeats()
    {
        Call();
        Frame(0.1f);
        Ride.RequestDash(0.1f);
        _pets.SetRide(false, 0.1f);
        _pets.SetRide(true, 0.1f);
        Frame(0.2f);
        _motor.TickMounted(0.1f, 0.2f, Vector2.Zero, Ride);
        Assert.That(_motor.Velocity, Is.EqualTo(Vector3.Zero));
        Assert.That(Ride.Mounted, Is.True);
        Assert.That(_combat.Charge.ReadyCharges, Is.EqualTo(1));
    }

    [Test]
    public void EveryPhase_NoAllocation()
    {
        var pets = new PetSystem(_hound, new SilentEvents(), _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        float now = 0f;
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            pets.TryBeginApex(now, 8f);
            pets.SetRide(true, now);
            pets.Tick(0.1f, now + 0.1f, Vector3.UnitX * 20f, _enemies, _combat);
            pets.Tick(0.1f, now + 0.2f, Vector3.Zero, _enemies, _combat);
            pets.Ride.RequestDash(now + 0.2f);
            _motor.TickMounted(0.1f, now + 0.3f, Vector2.UnitX, pets.Ride);
            pets.Tick(0.1f, now + 8f, Vector3.Zero, _enemies, _combat);
            now += 10f;
        });
        Assert.That(_motor.Velocity.X, Is.GreaterThan(4f));
    }

    [TestCase("expiry")]
    [TestCase("cancel")]
    [TestCase("heel")]
    [TestCase("death")]
    [TestCase("stage")]
    public void ExitDuringDash_NoResidualMotion(string cause)
    {
        Call();
        Frame(7.9f);
        Ride.RequestDash(7.9f);
        _motor.TickMounted(0.05f, 7.95f, Vector2.UnitX, Ride);
        Assert.That(Ride.Dashing, Is.True);
        if (cause == "cancel")
            _pets.SetRide(false, 7.96f);
        if (cause == "heel")
            _pets.ApplyDamage(Lead.Id, 80f, 7.96f, 1);
        if (cause == "death")
            _combat.Health.ApplyDamage(500f, 7.96f);
        if (cause == "stage")
            _pets.Clear();
        Frame(cause == "expiry" ? 8f : 7.97f);
        _motor.Tick(0.1f, Vector2.Zero, null);
        Assert.That(_motor.Velocity, Is.EqualTo(Vector3.Zero));
        Assert.That(Ride.Phase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(Ride.Dashing, Is.False);
        Assert.That(_events.Count<RideChanged>(), Is.EqualTo(3));
        if (cause == "cancel")
            Assert.That(_pets.ReadPose(Lead.Id, 7.97f).Bond.ApexRemaining, Is.Positive);
    }
}
