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

public sealed class BondF8Tests
{
    private readonly ContentId _id = new("enemy.test");
    private readonly WorldSnapshot _snapshot = new(16);
    private readonly RecordingIntents _intents = new();
    private IDomainEvents _events;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _player;
    private ProjectileSystem _shots;
    private LaneSystem _lanes;
    private EnemyAgent _enemy;
    private ChallengeHandler _handler;
    private readonly Challenge _cast = new(1);
    private readonly SimulatedClock _clock = new();
    private Vector3 _hero;
    private Vector3 _lead;
    private PetAgent Lead => _pets.Pets[0];

    private void Build(EnemyBehaviourKind kind, IDomainEvents events)
    {
        _events = events;
        var hound = new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1f);
        var hero = new CharacterSpec(new ContentId("hero.test"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f), pet: hound);
        var foe = new EnemySpec(_id, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            10f, 1.2f, 0.6f, 8f, 30f, kind,
            projectile: kind == EnemyBehaviourKind.Spitter ? new ProjectileSpec(5f, 10f, 0.5f) : null,
            lunge: kind == EnemyBehaviourKind.Lunger ? new LungeSpec(5f, 6f, 12f, 1f, 2f) : null,
            stalker: kind == EnemyBehaviourKind.Stalker ? new StalkerSpec(
                behindDistance: 1f, cloakDelay: 0.1f, revealSeconds: 1f, strikeRange: 3f, behindAngleDegrees: 60f,
                strikeLength: 4f, strikeHalfWidth: 0.5f, strikeSpeed: 10f, strikeCooldown: 5f) : null,
            spitCone: kind == EnemyBehaviourKind.Cobra ? new SpitConeSpec(
                holdDistance: 5f, closeDistance: 2f, length: 4f, halfAngleDegrees: 30f, rearSeconds: 0.6f,
                spitDamage: 10f, poisonFractionPerSecond: 0.02f, poisonSeconds: 3f, poisonMaxStacks: 3,
                recoverSeconds: 3f, cooldownSeconds: 5f) : null);
        _enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { foe }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        _player = new PlayerCombat(hero, events, _intents, 16);
        _pets = new PetSystem(hound, events, _intents);
        _pets.SpawnBeside(Vector3.UnitZ, 0f);
        _handler = new ChallengeHandler(_pets, _enemies, _clock);
        _shots = new ProjectileSystem(events, 16);
        _lanes = new LaneSystem(events);
        _enemy = _enemies.Spawn(_id, Vector3.Zero);
        _hero = _lead = Vector3.UnitZ * (kind == EnemyBehaviourKind.Spitter ? 4f : 1f);
    }

    private void Step(float now, bool cast = false)
    {
        _intents.Clear();
        _snapshot.Clear();
        _snapshot.PlayerPosition = _hero;
        ref EnemySense pet = ref _snapshot.AddPet();
        pet.Id = Lead.Id;
        pet.Position = _lead;
        ref EnemySense enemy = ref _snapshot.AddEnemy();
        enemy.Id = _enemy.Id;
        enemy.HasLineOfSight = true;
        _pets.Ingest(_snapshot);
        _enemies.Ingest(_snapshot, pets: _pets, now: now);
        _clock.Now = now;
        if (cast)
        {
            _handler.Apply(_cast, this);
        }
        _lanes.Tick(now, _hero, _player);
        _enemies.Tick(new EnemyTickContext(0.1f, now, _player, _intents, _events, _shots, _enemies, _lanes,
            playerFacing: Vector2.UnitY, pets: _pets));
        _shots.Tick(now, _hero, _player, _enemies);
    }

    private bool Committed => _enemy.Behaviour switch
    {
        ChaserBehaviour chaser => chaser.State == ChaserState.Windup,
        LungerBehaviour lunger => lunger.State == LungerState.Windup,
        SpitterBehaviour spitter => spitter.State == SpitterState.Aim,
        CobraBehaviour cobra => cobra.State == CobraPhase.Rear,
        StalkerBehaviour stalker => stalker.State == StalkerState.Windup,
        _ => false,
    };

    private float Commit(float start)
    {
        for (int i = 0; i < 10; i++)
        {
            float now = start + i * 0.1f;
            Step(now);
            if (Committed)
            {
                return now;
            }
        }
        Assert.Fail("No telegraph");
        return 0f;
    }

    private void Resolve(float commit, bool dodgeBolt = false)
    {
        for (int i = 1; i <= 14; i++)
        {
            if (dodgeBolt && i == 8)
            {
                Assert.That(((RecordingEvents)_events).Count<ProjectileFired>(), Is.EqualTo(1));
                _lead = Vector3.UnitX * 20f;
            }
            Step(commit + i * 0.1f);
        }
    }


    [TestCase("caster")]
    [TestCase("replacement")]
    [TestCase("expiry")]
    [TestCase("oldHeroShot")]
    public void InFlight_RetainsIdentityThroughCompaction(string change)
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Spitter, events);
        bool originalHero = change == "oldHeroShot";
        _clock.Now = 0f;
        if (!originalHero)
        {
            _handler.Apply(_cast, this);
        }
        float commit = Commit(change == "expiry" ? 2f : 0f);
        for (int i = 1; i <= 7; i++)
        {
            Step(commit + i * 0.1f);
        }
        Assert.That(events.Count<ProjectileFired>(), Is.EqualTo(1));
        Assert.That(events.Count<ProjectileImpacted>(), Is.Zero);
        if (change == "caster")
        {
            Assert.That(_enemies.ApplyDamage(_enemy.Id, 1000f, _clock.Now, _player).Killed, Is.True);
        }
        if (change == "replacement")
        {
            int id = Lead.Id;
            _pets.SpawnBeside(Vector3.UnitZ, _clock.Now);
            Assert.That(Lead.Id, Is.Not.EqualTo(id));
        }
        if (originalHero)
        {
            _handler.Apply(_cast, this);
        }
        for (int i = 8; i <= 14; i++)
        {
            Step(commit + i * 0.1f);
        }
        Assert.That(events.Count<ProjectileImpacted>(), Is.EqualTo(1));
        Assert.That(_player.Health.Current, Is.EqualTo(originalHero ? 90f : 100f));
        float expected = change == "caster" ? 6f : change == "expiry" ? 10f : 0f;
        Assert.That(70f - Lead.Health.Current, Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void HiddenStalker_IsNotEnrolledWhenItReappears()
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Stalker, events);
        Step(0f);
        Step(0.1f);
        Assert.That(_enemy.IsHidden, Is.True);
        _handler.Apply(_cast, this);
        Assert.That(events.Single<ChallengeChanged>().TargetCount, Is.Zero);
        Step(0.2f);
        Assert.That(Committed, Is.True);
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.Zero);
        Resolve(0.2f);
        Assert.That(_player.Health.Current, Is.EqualTo(90f));
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
    }

    [Test]
    public void RepeatedPetShots_DoNotAllocate()
    {
        Build(EnemyBehaviourKind.Spitter, new SilentEvents());
        float start = 0f;
        AllocationAssert.None(() =>
        {
            _enemy.Behaviour.Reset();
            Step(start, true);
            for (int i = 1; i <= 14; i++)
            {
                Step(start + i * 0.1f);
            }
            Lead.Health.Heal(10f);
            start += 5f;
        }, iterations: 25);
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void Direct(
        [Values(EnemyBehaviourKind.Chaser, EnemyBehaviourKind.Lunger, EnemyBehaviourKind.Spitter,
            EnemyBehaviourKind.Cobra, EnemyBehaviourKind.Stalker)] EnemyBehaviourKind kind,
        [Values("before", "during", "after", "expiry", "escape", "death")] string phase)
    {
        var events = new RecordingEvents();
        Build(kind, events);
        bool pet = phase is not ("before" or "after");
        _clock.Now = 0f;
        if (phase != "before")
        {
            _handler.Apply(_cast, this);
        }
        float start = phase == "after" ? 3f : phase == "expiry" ? 2.5f : 0f;
        float commit = Commit(start);
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(pet ? Lead.Id : 0));
        if (phase == "before")
        {
            _handler.Apply(_cast, this);
            Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        }
        if (phase == "death")
        {
            _pets.ApplyDamage(Lead.Id, 200f, commit, _enemy.Id);
            Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
            events.Clear();
        }
        float hp = Lead.Health.Current;
        bool dodgeBolt = phase == "escape" && kind == EnemyBehaviourKind.Spitter;
        if (phase == "escape" && !dodgeBolt)
        {
            _lead = Vector3.UnitX * 20f;
        }
        Resolve(commit, dodgeBolt);

        float heroLoss = 100f - _player.Health.Current;
        float petLoss = hp - Lead.Health.Current;
        int hits = events.Count<PetHurt>();
        TestContext.WriteLine($"Direct,{kind},{phase},{commit:F2},{heroLoss:F2},{petLoss:F2},{hits}");
        Assert.That(heroLoss, Is.EqualTo(pet ? 0f : 10f).Within(0.001f));
        float expected = phase == "during" ? 6f : phase == "expiry" ? 10f : 0f;
        Assert.That(petLoss, Is.EqualTo(expected).Within(0.001f));
        Assert.That(hits, Is.EqualTo(expected > 0f ? 1 : 0));
        if (kind == EnemyBehaviourKind.Spitter)
        {
            Assert.That(events.Count<ProjectileImpacted>(), Is.EqualTo(1));
        }
    }
}
