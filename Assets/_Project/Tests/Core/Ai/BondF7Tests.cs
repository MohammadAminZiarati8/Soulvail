using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Ai;

public sealed class BondF7Tests
{
    private readonly ContentId _id = new("enemy.test");
    private readonly ContentId _boss = new("boss.test");
    private readonly WorldSnapshot _snapshot = new(64);
    private RecordingEvents _events;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private ChallengeHandler _handler;
    private SimulatedClock _clock;
    private PetAgent Lead => _pets.Pets[0];

    [SetUp]
    public void Setup()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    private void Build(IDomainEvents events)
    {
        _pets = new PetSystem(new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 0.25f, 1.4f, 1f),
            events, new RecordingIntents());
        _pets.SpawnBeside(Vector3.UnitZ, 0f);
        var foe = new EnemySpec(_id, new LocKey("enemy.test"), 100f, 1f, 1, 1, 1f, false,
            1f, 1f, 0.1f, 0.1f, 20f, EnemyBehaviourKind.Chaser);
        var boss = new BossSpec(_boss, _id, new[] { new BossPhaseSpec(1f) }, 1f);
        _enemies = new EnemySystem(new ContentCatalog(Array.Empty<CharacterSpec>(), new[] { foe },
            bosses: new[] { boss }), events, new FixedRandom(42), new DepthScaling(Scalings.Design()), 64);
        _clock = new SimulatedClock { Now = 1f };
        _handler = new ChallengeHandler(_pets, _enemies, _clock);
        _snapshot.Clear();
        _snapshot.PlayerPosition = Vector3.UnitX * 8f;
        Read(1f);
    }

    private EnemyAgent At(float x) => _enemies.Spawn(_id, new Vector3(x, 100f, 0f));
    private void Read(float now) => _enemies.Ingest(_snapshot, pets: _pets, now: now);
    private float Hit(float now, float amount = 10f) => _pets.ApplyDamage(Lead.Id, amount, now, 1).Applied;

    [TestCase(1, 4f, 3f, 14f)]
    [TestCase(2, 5f, 3f, 14f)]
    [TestCase(3, 5f, 4f, 11f)]
    public void Roar_ClosesMembershipAtCast_AndExpiresExactly(int rank, float radius, float duration, float cooldown)
    {
        EnemyAgent edge = At(radius);
        EnemyAgent inside = At(radius - 0.0001f);
        EnemyAgent add = _enemies.SpawnSummon(_id, Vector3.Zero);
        EnemyAgent outside = At(radius + 0.0001f);
        EnemyAgent dead = At(1f);
        dead.Health.ApplyDamage(1000f, 0f);
        EnemyAgent boss = _enemies.SpawnBoss(_boss, Vector3.Zero);
        Read(1f);
        var cast = new Challenge(rank);
        Assert.That(cast.CooldownSeconds, Is.EqualTo(cooldown));
        Assert.That(_handler.CanCast(cast), Is.True);
        _handler.Apply(cast, this);
        Assert.That(_handler.CanCast(cast), Is.False);
        _handler.Apply(cast, this);
        ChallengeChanged start = _events.Single<ChallengeChanged>();
        Assert.That(start.TargetCount, Is.EqualTo(3));
        Assert.That(start.Until, Is.EqualTo(1f + duration));
        Assert.That(start.Active, Is.True);
        Assert.That(start.PetId, Is.EqualTo(Lead.Id));
        Assert.That(edge.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        Assert.That(outside.Blackboard.QuarryPetId, Is.Zero);
        Assert.That(_pets.HuntersOf(Lead.Id), Is.Zero);
        ref EnemySense far = ref _snapshot.AddEnemy();
        far.Id = edge.Id;
        far.Position = Vector3.UnitZ * 20f;
        ref EnemySense near = ref _snapshot.AddEnemy();
        near.Id = outside.Id;
        near.Position = Vector3.Zero;
        EnemyAgent late = At(0f);
        Read(start.Until - 0.0001f);
        foreach (EnemyAgent enemy in new[] { edge, inside, add })
        {
            Assert.That(enemy.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
            Assert.That(enemy.Blackboard.PlayerPosition, Is.EqualTo(Lead.Position));
        }
        foreach (EnemyAgent enemy in new[] { boss, dead, late, outside })
        {
            Assert.That(enemy.Blackboard.QuarryPetId, Is.Zero);
        }
        Assert.That(Hit(start.Until - 0.0001f), Is.EqualTo(6f).Within(0.0001f));
        Read(start.Until);
        Assert.That(Hit(start.Until), Is.EqualTo(10f));
        Assert.That(_events.Of<ChallengeChanged>()[1].Active, Is.False);
        Assert.That(_events.Count<ChallengeChanged>(), Is.EqualTo(2));
        foreach (EnemyAgent enemy in new[] { edge, inside, add })
        {
            Assert.That(enemy.Blackboard.QuarryPetId, Is.Zero);
            Assert.That(enemy.Blackboard.PlayerPosition, Is.EqualTo(_snapshot.PlayerPosition));
        }
    }

    [Test]
    public void Override_ReleasesSlots_ThenFreshBitesCompeteForTwo()
    {
        var hero = new CharacterSpec(new ContentId("hero.test"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f));
        var player = new PlayerCombat(hero, _events, new RecordingIntents(), 64);
        EnemyAgent first = At(0f);
        EnemyAgent second = At(3f);
        EnemyAgent third = At(1f);
        void Bite(EnemyAgent target, float now)
        {
            _snapshot.PetCount = 0;
            ref EnemySense sense = ref _snapshot.AddPet();
            sense.Id = Lead.Id;
            sense.Position = target.Position;
            _pets.Ingest(_snapshot);
            _pets.Tick(0.1f, now, target.Position, _enemies, player);
        }
        Bite(first, 0f);
        Bite(second, 0.6f);
        Read(1f);
        Assert.That(_pets.HuntersOf(Lead.Id), Is.EqualTo(2));
        _handler.Apply(new Challenge(1), this);
        Read(2f);
        Assert.That(_pets.HuntersOf(Lead.Id), Is.Zero);
        Assert.That(third.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        Bite(first, 2.5f);
        Bite(second, 3.1f);
        Read(4f);
        Assert.That(_pets.HuntersOf(Lead.Id), Is.EqualTo(2));
        Assert.That(third.Blackboard.QuarryPetId, Is.Zero);
        Read(5.5f);
        Assert.That(_pets.HuntersOf(Lead.Id), Is.Zero);
    }

    [TestCase("drop")]
    [TestCase("stage")]
    [TestCase("clear")]
    [TestCase("fallen")]
    [TestCase("saved")]
    [TestCase("swap")]
    public void Cancellation_ClearsMembershipOnce(string reason)
    {
        EnemyAgent target = At(0f);
        _handler.Apply(new Challenge(1), this);
        switch (reason)
        {
            case "drop":
                _pets.DropHunters(Lead.Id);
                break;
            case "stage":
                _pets.SpawnBeside(Vector3.UnitZ, 2f);
                break;
            case "clear":
                _pets.Clear();
                break;
            case "fallen":
                Hit(2f, 200f);
                break;
            case "saved":
                new LastStandHandler(_pets).Apply(new LastStand(1), this);
                Hit(2f, 100f);
                Assert.That(Lead.Health.Current, Is.EqualTo(10f).Within(0.0001f));
                Hit(2f, 20f);
                Assert.That(Lead.Health.Current, Is.EqualTo(1f));
                break;
            case "swap":
                _pets.SwapTo(Vector3.Zero, 2f, 0.1f);
                break;
        }
        Assert.That(target.Blackboard.QuarryPetId, Is.Zero);
        Read(2.5f);
        Assert.That(target.Blackboard.QuarryIsAPet, Is.False);
        if (reason is "stage" or "drop")
        {
            Assert.That(Hit(2.5f), Is.EqualTo(10f));
        }
        _pets.Clear();
        Assert.That(_events.Count<ChallengeChanged>(), Is.EqualTo(2));
    }

    [Test]
    public void Reduction_StacksOnlyOnLead_AndExpiresEvenWithoutIngest()
    {
        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        _pets.LeadStats.Resolve(PlayerStat.PetDamageTaken).Base = 0.5f;
        _handler.Apply(new Challenge(1), this);
        Assert.That(Hit(1f), Is.EqualTo(3f).Within(0.0001f));
        Assert.That(_pets.ApplyDamage(_pets.Pets[1].Id, 10f, 1f, 1).Applied, Is.EqualTo(5f));
        Assert.That(Hit(4f), Is.EqualTo(5f));
    }

    [Test]
    public void ResetAndGuard()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Challenge(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Challenge(4));
        var effect = new Challenge(1);
        _pets.Clear();
        _handler.Apply(effect, this);
        Assert.That(_events.Count<ChallengeChanged>(), Is.Zero);
        _pets.SpawnBeside(Vector3.UnitZ, 1f);
        EnemyAgent target = At(2f);
        _handler.Apply(effect, this);
        target.Blackboard.Reset();
        Read(2f);
        Assert.That(target.Blackboard.QuarryPetId, Is.Zero);
    }

    [Test]
    public void FullRegistry_NoAllocation()
    {
        Build(new SilentEvents());
        for (int i = 0; i < 64; i++)
        {
            At(1f);
        }
        var effect = new Challenge(1);
        AllocationAssert.None(() =>
        {
            _handler.Apply(effect, this);
            Read(_clock.Now);
            _pets.DropHunters(Lead.Id);
            _clock.Now += 5f;
        }, iterations: 25);
    }
}
