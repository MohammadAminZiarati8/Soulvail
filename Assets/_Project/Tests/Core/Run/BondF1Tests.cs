using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Run;

public sealed class BondF1Tests
{
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1f);
    private RecordingEvents _events;
    private PetSystem _pets;
    private PetAgent _lead;

    [SetUp]
    public void Spawn()
    {
        _events = new RecordingEvents();
        _pets = new PetSystem(_hound, _events, new RecordingIntents());
        _pets.SpawnBeside(Vector3.Zero, 0f);
        _lead = _pets.Pets[0];
    }

    [Test]
    public void SameLead_OnlyVisibleEdgesPublish_ClockStopsBetweenTicks()
    {
        int id = _lead.Id;
        Assert.That(_pets.TryBeginApex(2f, 8f), Is.True);
        Assert.That(_pets.TryBeginApex(3f, 10f), Is.False);
        for (int i = 0; i < 2; i++)
        {
            BondReading pose = _pets.ReadPose(id, 3f).Bond;
            Assert.That(pose.BaseFormId.Value, Is.EqualTo("hound.wild"));
            Assert.That(pose.FormId.Value, Is.EqualTo("hound.fenrir"));
            Assert.That(pose.ApexRemaining, Is.EqualTo(7f));
        }

        Assert.That(_pets.ReadPose(id, 9.999f).Bond.ApexRemaining, Is.GreaterThan(0f));
        Assert.That(_pets.ReadPose(id, 10f).Bond.FormId.Value, Is.EqualTo("hound.wild"));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
        Assert.That(_pets.TryBeginApex(10f, 8f), Is.True);
        var changes = _events.Of<HoundFormChanged>();
        Assert.That(changes.Count, Is.EqualTo(3));
        Assert.That(changes[1].ExitReason, Is.EqualTo(ApexExitReason.Expired));
        Assert.That(changes[1].PreviousFormId, Is.EqualTo(changes[0].FormId));
        Assert.That(changes[1].FormId, Is.EqualTo(changes[0].PreviousFormId));
        Assert.That(changes[1].PetId, Is.EqualTo(id));
        Assert.That(_pets.Pets.Length, Is.EqualTo(1));
        Assert.That(_pets.Pets[0], Is.SameAs(_lead));
        Assert.That(_lead.Id, Is.EqualTo(id));
        Assert.That(_events.Count<PetSpawned>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetDespawned>(), Is.Zero);
    }

    [Test]
    public void TickExpiresOnce_EvenWhenStepCrossesDeadline()
    {
        var enemies = new EnemySystem(new ContentCatalog(Array.Empty<CharacterSpec>()), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 8);
        Assert.That(_pets.TryBeginApex(0f, 8f), Is.True);
        _pets.Tick(7.99f, 7.99f, Vector3.Zero, enemies, null);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
        _pets.Tick(0.5f, 8.49f, Vector3.Zero, enemies, null);
        _pets.Tick(0.5f, 8.99f, Vector3.Zero, enemies, null);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(2));
        Assert.That(_pets.ReadPose(_lead.Id, 8.99f).Bond.LastExit, Is.EqualTo(ApexExitReason.Expired));
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void InvalidDuration_LeavesOrdinaryHoundAlone(float seconds)
    {
        Assert.That(_pets.TryBeginApex(0f, seconds), Is.False);
        Assert.That(_events.Count<HoundFormChanged>(), Is.Zero);
        Assert.That(_lead.MaxHp.Value, Is.EqualTo(70f));
        Assert.That(_lead.ContactDamage.Value, Is.EqualTo(7f));
        Assert.That(_pets.ReadPose(999, 0f).Bond, Is.EqualTo(default(BondReading)));
    }

    [Test]
    public void FallCancelsOnce_AndBlocksReentry()
    {
        Assert.That(_pets.TryBeginApex(1f, 8f), Is.True);
        _pets.ApplyDamage(_lead.Id, 1000f, 2f, 1);
        Assert.That(_pets.TryBeginApex(2f, 8f), Is.False);
        Assert.That(_pets.ReadPose(_lead.Id, 2f).Bond.LastExit, Is.EqualTo(ApexExitReason.Fallen));
        _pets.Clear();
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(1));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RepeatedClear_DiscardsOnlyTheOverlay(bool active)
    {
        int id = _lead.Id;
        if (active)
        {
            Assert.That(_pets.TryBeginApex(0f, 10f), Is.True);
        }

        _pets.Clear();
        _pets.Clear();
        Assert.That(_pets.TryBeginApex(1f, 10f), Is.False);
        Assert.That(_pets.Pets.Length, Is.Zero);
        Assert.That(_pets.ReadPose(id, 1f).Bond, Is.EqualTo(default(BondReading)));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(active ? 2 : 0));
        _pets.SpawnBeside(Vector3.Zero, 1f);
        Assert.That(_pets.Pets[0], Is.SameAs(_lead));
        BondReading next = _pets.ReadPose(_lead.Id, 1f).Bond;
        Assert.That(next.FormId, Is.EqualTo(next.BaseFormId));
        Assert.That(next.ApexRemaining, Is.Zero);
        Assert.That(next.LastExit, Is.EqualTo(active ? ApexExitReason.Stage : ApexExitReason.None));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SessionWithoutPath_EndTwiceThenStartClean(bool withHound)
    {
        var hero = new CharacterSpec(new ContentId("hero.test"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
            pet: withHound ? _hound : null);
        var mode = new ModeSpec(new ContentId("mode.test"), new LocKey("mode.name"), 1, false, 1,
            Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>(), hasVeilrot: false, hasSanctum: false);
        var random = new FixedRandom(42);
        var events = new RecordingEvents();
        var run = new RunSession(new ContentCatalog(new[] { hero }, modes: new[] { mode }), random, events,
            new RecordingIntents(), new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), events), 8, 8, 8);
        var config = new RunConfig(mode.Id, hero.Id, 42, 1, SpawnPlan.Empty, null);
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            run.Start(config);
            Assert.That(run.State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(events.Count<PetSpawned>(), Is.EqualTo(withHound ? attempt : 0));
            if (withHound)
            {
                Assert.That(run.State.ReadPetPose(1).Bond.FormId.Value, Is.EqualTo("hound.wild"));
            }

            run.End();
            run.End();
            Assert.That(run.State.ReadPetPose(1).Bond, Is.EqualTo(default(BondReading)));
            Assert.That(events.Count<RunEnded>(), Is.EqualTo(attempt));
            Assert.That(events.Count<HoundFormChanged>(), Is.Zero);
        }
    }

    [Test]
    public void FormTransitionsAndRead_DoNotAllocate()
    {
        var pets = new PetSystem(_hound, new SilentEvents(), new RecordingIntents());
        pets.SpawnBeside(Vector3.Zero, 0f);
        int id = pets.Pets[0].Id;
        float now = 0f;
        BondReading reading = default;
        AllocationAssert.None(() =>
        {
            pets.TryBeginApex(now, 8f);
            reading = pets.ReadPose(id, now).Bond;
            now += 10f;
        });
        Assert.That(reading.ApexRemaining, Is.EqualTo(8f));
    }
}
