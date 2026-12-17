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

public sealed class BondF9Tests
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
    private ThornSystem _thorns;
    private EnemyAgent _enemy;
    private EnemyAgent _ally;
    private ChallengeHandler _handler;
    private readonly Challenge _cast = new(1);
    private readonly SimulatedClock _clock = new();
    private Vector3 _hero;
    private Vector3 _lead;
    private PetAgent Lead => _pets.Pets[0];

    private void Build(EnemyBehaviourKind kind, IDomainEvents events, bool mend = false)
    {
        _events = events;
        var hound = new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1f);
        var hero = new CharacterSpec(new ContentId("hero.test"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f), pet: hound);
        var foe = new EnemySpec(_id, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            10f, 1.2f, 0.6f, 8f, 30f, kind,
            explosion: kind == EnemyBehaviourKind.Bloater ? new ExplosionSpec(2f) : null,
            bulwark: kind == EnemyBehaviourKind.Bulwark ? new BulwarkSpec(60f, 360f, 45f) : null,
            shaman: kind == EnemyBehaviourKind.Shaman
                ? new ShamanSpec(8f, 4f, 0.6f, 0.1f, 0.1f, 2f, 4f, 1f, 1f, 1f, 1.2f) : null,
            mend: mend ? new MendSpec(6f, 8f, 0.8f, 0.6f, 0.1f, 4f, 1f) : null,
            thornweaver: kind == EnemyBehaviourKind.Thornweaver
                ? new ThornweaverSpec(4f, 8f, 5f, 0.6f, 4f, 0.3f, 1f, 3f, 1f, 2) : null,
            stormCall: kind == EnemyBehaviourKind.StormCaller
                ? new StormCallSpec(4f, 1f, 1f, 1.2f, 8f, 0.6f, 1f, 4f, 1f, 2f, 30f, 3f, 0.5f, 1f, 1f, 1f, 0.5f) : null,
            burrow: kind == EnemyBehaviourKind.Antlion
                ? new BurrowSpec(4f, 1f, 0.5f, 0.1f, 0.2f, 1f, 0.6f, 10f, 1f, 0.1f) : null,
            dive: kind == EnemyBehaviourKind.Vulture
                ? new DiveSpec(4f, 2f, 3f, 0.1f, 0.2f, 0.6f, 6f, 0.5f, 0.2f, 10f, 0.4f, 0.1f) : null);
        var ally = new EnemySpec(new ContentId("enemy.ally"), new LocKey("enemy.ally"), 100f, 2f, 1, 4, 5f, false,
            10f, 1f, 1f, 1f, 30f, EnemyBehaviourKind.Static);
        _enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { foe, ally }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        _player = new PlayerCombat(hero, events, _intents, 16);
        _pets = new PetSystem(hound, events, _intents);
        _pets.SpawnBeside(Vector3.UnitZ, 0f);
        _handler = new ChallengeHandler(_pets, _enemies, _clock);
        _shots = new ProjectileSystem(events, 16);
        _lanes = new LaneSystem(events);
        _enemy = _enemies.Spawn(_id, Vector3.Zero);
        _thorns = new ThornSystem(events);
        _hero = Vector3.UnitZ * 4f;
        _lead = Vector3.UnitX * 4f;
        _ally = null;
        if (kind == EnemyBehaviourKind.Shaman)
        {
            _ally = _enemies.Spawn(ally.Id, Vector3.UnitX * 2f);
            _enemies.ApplyDamage(_ally.Id, 50f, 0f, _player);
        }
    }

    private Vector2 Facing => _intents.EnemyMoves[0].FacingXZ;

    private void Step(float now, bool cast = false, float dt = 0.1f)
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
        if (_ally != null)
        {
            ref EnemySense ally = ref _snapshot.AddEnemy();
            ally.Id = _ally.Id;
            ally.Position = Vector3.UnitX * 2f;
        }
        _pets.Ingest(_snapshot);
        _enemies.Ingest(_snapshot, pets: _pets, now: now);
        _clock.Now = now;
        if (cast)
        {
            _handler.Apply(_cast, this);
        }
        _lanes.Tick(now, _hero, _player);
        _enemies.Tick(new EnemyTickContext(dt, now, _player, _intents, _events, _shots, _enemies, _lanes,
            playerFacing: Vector2.UnitY, thorns: _thorns, pets: _pets));
        _shots.Tick(now, _hero, _player, _enemies);
    }

    private Vector3 Wall => _thorns.OriginAt(0);

    private bool Committed => _enemy.Behaviour switch
    {
        BloaterBehaviour bloater => bloater.State == BloaterState.Fuse,
        BulwarkBehaviour bulwark => bulwark.State == BulwarkState.Windup,
        AntlionBehaviour antlion => antlion.State == AntlionPhase.Arm,
        VultureBehaviour vulture => vulture.State == VulturePhase.Lock,
        ShamanBehaviour shaman => shaman.State is ShamanState.Cast or ShamanState.Mend,
        StormCallerBehaviour storm => storm.State == StormCallerPhase.Channel,
        ThornweaverBehaviour weaver => weaver.State == ThornweaverState.Cast,
        _ => false,
    };

    private float Commit(float start, bool cast)
    {
        for (int i = 0; i < 30; i++)
        {
            float now = start + i * 0.1f;
            Step(now, cast && i == 0);
            if (cast && i == 0)
            {
                Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id), "At Challenge");
            }
            if (Committed)
            {
                return now;
            }
        }
        Assert.Fail("No commitment");
        return 0f;
    }

    private void GroundVulture()
    {
        float first = Commit(0f, false);
        _hero = Vector3.UnitZ * 10f;
        for (int i = 1; i <= 12; i++)
        {
            Step(first + 0.1f * i);
            if (!_enemy.IsHidden)
            {
                return;
            }
        }
        Assert.Fail("Never landed");
    }

    [Test]
    public void CommittedAttack(
        [Values(EnemyBehaviourKind.Bloater, EnemyBehaviourKind.Bulwark, EnemyBehaviourKind.Antlion,
            EnemyBehaviourKind.Vulture)] EnemyBehaviourKind kind,
        [Values("during", "expiry", "cancel", "escape", "before")] string phase)
    {
        var events = new RecordingEvents();
        Build(kind, events);
        if (kind == EnemyBehaviourKind.Vulture)
        {
            GroundVulture();
        }
        _lead = Vector3.UnitX;
        _hero = phase == "before" ? Vector3.UnitZ : _lead;
        float commit = Commit(2f, phase != "before");
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(phase == "before" ? 0 : Lead.Id));
        if (phase == "before")
        {
            _handler.Apply(_cast, this);
            Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(_enemy.IsHidden ? 0 : Lead.Id));
        }
        if (phase == "cancel")
        {
            _pets.ApplyDamage(Lead.Id, 200f, commit, _enemy.Id);
            Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
        }
        if (phase == "escape")
        {
            _lead = Vector3.UnitZ * 10f;
        }
        events.Clear();
        float hp = Lead.Health.Current;
        float end = phase == "expiry" ? 5.1f : commit + 0.8f;
        Step(end, dt: 0.8f);
        Step(end + 0.1f);
        Assert.That(100f - _player.Health.Current, Is.EqualTo(phase == "before" ? 10f : 0f));
        float expected = phase == "during" ? 6f : phase == "expiry" ? 10f : 0f;
        Assert.That(hp - Lead.Health.Current, Is.EqualTo(expected).Within(0.001f));
        Assert.That(events.Count<PetHurt>(), Is.EqualTo(expected > 0f ? 1 : 0));
        if (phase is "expiry" or "cancel")
        {
            Assert.That(_enemy.Blackboard.QuarryPetId, Is.Zero);
        }
    }

    [Test]
    public void AreaCast(
        [Values(EnemyBehaviourKind.StormCaller, EnemyBehaviourKind.Thornweaver)] EnemyBehaviourKind kind,
        [Values("before", "expiry", "cancel")] string phase)
    {
        Build(kind, new RecordingEvents());
        float commit = Commit(0f, phase != "before");
        Vector2 expected = phase == "before" ? Vector2.UnitY : Vector2.UnitX;
        Assert.That(Facing, Is.EqualTo(expected));
        if (phase == "cancel")
        {
            _pets.ApplyDamage(Lead.Id, 200f, commit, _enemy.Id);
            Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
        }
        float end = phase == "expiry" ? 3.1f : commit + 0.1f;
        Step(end, phase == "before");
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(phase == "before" ? Lead.Id : 0));
        Assert.That(Facing, Is.EqualTo(expected));
        Step(end + 0.6f, dt: 0.6f);
        Assert.That(Committed, Is.False);
        if (kind == EnemyBehaviourKind.Thornweaver)
        {
            Assert.That(Wall, Is.EqualTo(phase == "before" ? new Vector3(2f, 0f, 5f) : new Vector3(5f, 0f, -2f)));
        }
        else
        {
            Assert.That(Facing, Is.EqualTo(expected));
            Assert.That(((StormCallerBehaviour)_enemy.Behaviour).State, Is.EqualTo(StormCallerPhase.Hold));
        }

        Step(end + 0.7f);
        Assert.That(Facing, Is.EqualTo(phase == "before" ? Vector2.UnitX : Vector2.UnitY));
        if (kind == EnemyBehaviourKind.Thornweaver)
        {
            Assert.That(Wall, Is.EqualTo(phase == "before" ? new Vector3(2f, 0f, 5f) : new Vector3(5f, 0f, -2f)));
        }
    }

    [Test]
    public void HealingStaysWithAlly([Values] bool mend, [Values("before", "expiry", "cancel")] string phase)
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Shaman, events, mend);
        float commit = Commit(0f, phase != "before");
        if (phase == "before")
        {
            _lead = Vector3.UnitX * 0.5f;
        }
        else
        {
            _hero = Vector3.UnitZ * 0.5f;
        }
        if (phase == "cancel")
        {
            _pets.ApplyDamage(Lead.Id, 200f, commit, _enemy.Id);
        }
        float end = phase == "expiry" ? 3.1f : commit + 0.1f;
        Step(end, phase == "before");
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(phase == "before" ? Lead.Id : 0));
        Assert.That(Committed, Is.True);
        Step(end + 0.6f, dt: 0.6f);
        Assert.That(_ally.Health.Current, Is.EqualTo(mend ? 56f : 60f).Within(0.001f));
        Assert.That(events.Count<ShamanPulsed>(), Is.EqualTo(mend ? 0 : 1));
        Assert.That(events.Count<PriestMendEnded>(), Is.EqualTo(mend ? 1 : 0));
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void StaticHasNoAttackAndBossIsExempt()
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Static, events);
        EnemyAgent boss = _enemies.SpawnBuriedKingPrototype(Vector3.Zero);
        _lead = Vector3.UnitX;
        Step(0f, true);
        Assert.That(events.Single<ChallengeChanged>().TargetCount, Is.EqualTo(1));
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        Assert.That(boss.Blackboard.QuarryPetId, Is.Zero);
        Assert.That(events.Count<EnemyTelegraph>(), Is.Zero);
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
        Step(3f);
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.Zero);
    }

    [Test]
    public void PrematureExplosionUsesOneReceiver([Values] bool fuse)
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Bloater, events);
        _hero = _lead = Vector3.UnitX;
        Step(0f, true);
        if (fuse)
        {
            Step(0.1f);
            Assert.That(Committed, Is.True);
        }
        Assert.That(_enemies.ApplyDamage(_enemy.Id, 200f, 0.2f, _player).Killed, Is.True);
        Assert.That(events.Count<EnemyExploded>(), Is.EqualTo(1));
        Assert.That(events.Count<PetHurt>(), Is.EqualTo(1));
        Assert.That(Lead.Health.Current, Is.EqualTo(64f));
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void ShieldAndBashUseDifferentDirections()
    {
        Build(EnemyBehaviourKind.Bulwark, new RecordingEvents());
        _hero = -Vector3.UnitX;
        _lead = Vector3.UnitX;
        Step(0f, true);
        Assert.That(Committed, Is.True);
        Assert.That(_enemy.IsVulnerable, Is.True);
        _lead = -Vector3.UnitX;
        Step(0.7f, dt: 0.7f);
        Assert.That(Facing, Is.EqualTo(Vector2.UnitX));
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void DiveSurvivesCompactionAndRejectsReplacement([Values] bool replace)
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Vulture, events);
        GroundVulture();
        _hero = _lead = Vector3.UnitX;
        _lanes.Open(Vector3.Zero, Vector3.UnitZ, 5f, 0.1f, 1f, 10f, 2f);
        float commit = Commit(2f, true);
        Assert.That(_lanes.ActiveCount, Is.EqualTo(2));
        Assert.That(_lanes.DirectionAt(1), Is.EqualTo(Vector2.UnitX));
        Step(3.21f);
        Assert.That(_lanes.ActiveCount, Is.EqualTo(1));
        Assert.That(_lanes.HasFiredAt(0), Is.False);
        if (replace)
        {
            int id = Lead.Id;
            _pets.SpawnBeside(Vector3.UnitX, 3.22f);
            Assert.That(Lead.Id, Is.Not.EqualTo(id));
        }
        events.Clear();
        Step(commit + 1f);
        Assert.That(_lanes.ActiveCount, Is.Zero);
        Assert.That(events.Count<LaneFired>(), Is.EqualTo(1));
        Assert.That(events.Count<LaneClosed>(), Is.EqualTo(1));
        Assert.That(Lead.Health.Current, Is.EqualTo(replace ? 70f : 64f));
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void RepeatedShieldBashesDoNotAllocate()
    {
        Build(EnemyBehaviourKind.Bulwark, new SilentEvents());
        _hero = _lead = Vector3.UnitX;
        float start = 0f;
        AllocationAssert.None(() =>
        {
            _enemy.Behaviour.Reset();
            Step(start, true);
            Step(start + 0.7f, dt: 0.7f);
            Lead.Health.Heal(10f);
            start += 5f;
        }, iterations: 25);
        Assert.That(_player.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void FullLanesDeferDiveUntilAfterExpiry()
    {
        var events = new RecordingEvents();
        Build(EnemyBehaviourKind.Vulture, events);
        GroundVulture();
        _hero = Vector3.UnitZ;
        _lead = Vector3.UnitX;
        for (int i = 0; i < LaneSystem.Capacity; i++)
        {
            _lanes.Open(Vector3.Zero, -Vector3.UnitZ, 5f, 0.1f, 4f, 10f, 2f);
        }
        events.Clear();
        Step(2f, true);
        for (int i = 1; i <= 12; i++)
        {
            Step(2f + i * 0.1f);
        }
        Assert.That(_enemy.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        Assert.That(((VultureBehaviour)_enemy.Behaviour).State, Is.EqualTo(VulturePhase.Circle));
        Assert.That(events.Count<VultureDiveLocked>(), Is.Zero);
        _lanes.Clear();
        Step(5f);
        Assert.That(Committed, Is.True);
        Assert.That(_lanes.DirectionAt(0), Is.EqualTo(Vector2.UnitY));
        Step(6f);
        Assert.That(_player.Health.Current, Is.EqualTo(90f));
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
    }

    [Test]
    public void BurrowSwitchDoesNotInferVelocityFromDifferentBodies()
    {
        Build(EnemyBehaviourKind.Antlion, new RecordingEvents());
        Step(0f, dt: 0f);
        Step(0.1f, true);
        var antlion = (AntlionBehaviour)_enemy.Behaviour;
        Assert.That(antlion.Goal, Is.EqualTo(_lead - Vector3.UnitZ));
        Step(3.1f);
        Assert.That(antlion.Goal, Is.EqualTo(_hero - Vector3.UnitZ));
    }
}
