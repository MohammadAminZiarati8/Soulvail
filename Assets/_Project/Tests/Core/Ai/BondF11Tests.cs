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

public sealed class BondF11Tests
{
    private readonly ContentId _id = new("skill.apex");
    private readonly ContentId _foe = new("enemy.test");
    private readonly ContentId _boss = new("boss.test");
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f);
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private SimulatedClock _clock;
    private EffectRegistry _effects;
    private SkillRunner _skills;
    private ApexFormHandler _handler;
    private PetAgent Lead => _pets.Pets[0];

    [SetUp]
    public void Setup()
    {
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        _clock = new SimulatedClock();
        _pets = new PetSystem(_hound, _events, _intents);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        _combat = new PlayerCombat(Hero(), _events, _intents, 16);
        var boss = new BossSpec(_boss, _foe, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.5f) }, 1f);
        var catalog = new ContentCatalog(new[] { Hero() }, new[] { Foe() }, bosses: new[] { boss });
        _enemies = new EnemySystem(catalog, _events, new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        _handler = new ApexFormHandler(_pets, _clock, _enemies);
        _effects = new EffectRegistry();
        _effects.Register<ApexForm>(_handler);
        _skills = new SkillRunner(_effects, _combat.Blackboard, _events);
        _skills.Add(Active());
    }

    private EnemySpec Foe(float hp = 100f, bool elite = false) => new(_foe, new LocKey("enemy.test"),
        hp, 2f, 1, 4, 5f, elite, 8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser, isLight: !elite);

    private CharacterSpec Hero(ContentId[] paths = null) => new(new ContentId("hero.bond"),
        new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
        new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
        new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
        new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
        pathIds: paths, pathOpensAtLevel: paths == null ? 0 : 11, pet: _hound);

    private SkillSpec Active()
    {
        var cast = new ApexForm(1);
        var key = new LocKey("skill.test");
        var clause = new TriggerClause(BondTrigger.ApexOpportunity, new LocKey("trigger.apexOpportunity.atLeast"));
        return new SkillSpec(_id, key, key, SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(cast.Cooldown, new TriggerSpec(new[] { clause }), new IEffect[] { cast }));
    }

    private void Upgrade(int rank)
    {
        foreach (IEffect effect in ApexForm.UpgradeEffects(rank))
        {
            _effects.Apply(effect, this);
        }
    }

    private void Rank(int rank)
    {
        for (int i = 2; i <= rank; i++)
        {
            Upgrade(i);
        }
    }

    private EnemyAgent At(float x = 1f) => _enemies.Spawn(_foe, Lead.Position + Vector3.UnitX * x);

    private bool Cast() => _skills.CastNow(_id, _clock.Now);

    private void Tick(float now)
    {
        float dt = now - _clock.Now;
        _clock.Now = now;
        _pets.Tick(dt, now, Vector3.Zero, _enemies, _combat);
    }

    private readonly ContentId _pounceId = new("skill.pounce");

    private void AddPounce()
    {
        _effects.Register<Pounce>(new PounceHandler(_pets, _enemies, _combat, _clock));
        var key = new LocKey("skill.test");
        var clause = new TriggerClause(BondTrigger.ApexOpportunity, new LocKey("trigger.apexOpportunity.atLeast"));
        var cast = new Pounce(3f, 6f, 2f, 0.8f, 0.35f);
        _skills.Add(new SkillSpec(_pounceId, key, key, SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(8f, new TriggerSpec(new[] { clause }), new IEffect[] { cast })));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void OneEntryOnlyAtThirdRank(int rank)
    {
        Rank(rank);
        EnemyAgent target = At(4f);
        Assert.That(Cast(), Is.True);
        _handler.Apply(new ApexForm(3), this);
        int expected = rank == 3 ? 1 : 0;
        Assert.That(_events.Count<ApexEntry>(), Is.EqualTo(expected));
        Tick(0.3499f);
        Assert.That(_events.Count<PetLanded>(), Is.Zero);
        Tick(0.35f);
        Tick(0.35f);
        Assert.That(_events.Count<PetLanded>(), Is.EqualTo(expected));
        Assert.That(_events.Count<EnemyStatusChanged>(), Is.EqualTo(expected));
        Assert.That(_events.Count<PetBit>(), Is.Zero);
        Assert.That(_events.Count<PetPounced>(), Is.Zero);
        Assert.That(_events.Count<PetRoared>(), Is.Zero);
        Assert.That(target.Health.Current, Is.EqualTo(100f));
        Assert.That(_pets.ReadPose(Lead.Id, 0.35f).Bond.ApexRemaining,
            Is.EqualTo((rank == 1 ? 8f : 10f) - 0.35f));
    }

    [TestCase(6f, true)]
    [TestCase(6.0001f, false)]
    public void MarkFirstThenNearestThenId(float distance, bool inReach)
    {
        Rank(3);
        EnemyAgent near = At(1f);
        At(-1f);
        EnemyAgent marked = At(distance);
        _enemies.Mark(marked.Id, 1f);
        At(2f);
        Assert.That(Cast(), Is.True);
        ApexEntry entry = _events.Single<ApexEntry>();
        EnemyAgent chosen = inReach ? marked : near;
        Assert.That(entry.PetId, Is.EqualTo(Lead.Id));
        Assert.That(entry.EnemyId, Is.EqualTo(chosen.Id));
        Assert.That(entry.Destination, Is.EqualTo(chosen.Position));
        Assert.That(entry.From, Is.EqualTo(Lead.Position));
        Assert.That(entry.LandAt, Is.EqualTo(0.35f));
        Tick(0.7f);
        Assert.That(Lead.Position, Is.EqualTo(chosen.Position));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void NoValidTarget_StayPut_NoDelayedLeap(bool invalid)
    {
        Rank(3);
        if (invalid)
        {
            At(1f).Health.ApplyDamage(500f, 0f);
            _enemies.Mark(At(6.0001f).Id, 8f);
        }
        Vector3 start = Lead.Position;
        Assert.That(Cast(), Is.True);
        Assert.That(_pets.CanUseBond, Is.True);
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.ApexRemaining, Is.EqualTo(10f));
        At(4f);
        Tick(0.35f);
        Assert.That(Lead.Position, Is.EqualTo(start));
        Assert.That(_events.Count<ApexEntry>(), Is.Zero);
        Assert.That(_events.Count<PetLanded>(), Is.Zero);
        Assert.That(_events.Count<PetPounced>(), Is.Zero);
    }

    [Test]
    public void CommittedPoint_EvenIfTargetDies_LiveLightOnlyOnce()
    {
        Rank(3);
        EnemyAgent target = At(4f);
        Vector3 centre = target.Position;
        Assert.That(Cast(), Is.True);
        target.Health.ApplyDamage(200f, 0.1f);
        EnemyAgent edge = _enemies.Spawn(_foe, centre + new Vector3(0f, 40f, 3f));
        EnemyAgent inside = At(1.0001f);
        EnemyAgent beyond = At(0.9999f);
        EnemyAgent elite = _enemies.Registry.Spawn(Foe(elite: true), centre);
        EnemyAgent boss = _enemies.SpawnBoss(_boss, centre);
        EnemyAgent longer = At(4f);
        _enemies.Stun(longer.Id, 2f);
        int before = _events.Count<EnemyStatusChanged>();
        Tick(0.3499f);
        Assert.That(edge.CrowdControl.IsStunned, Is.False);
        Tick(0.35f);
        Tick(0.35f);
        Assert.That(Lead.Position, Is.EqualTo(centre));
        Assert.That(_events.Count<EnemyStatusChanged>() - before, Is.EqualTo(2));
        Assert.That(edge.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(0.8f));
        Assert.That(inside.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(0.8f));
        Assert.That(longer.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(2f));
        Assert.That(beyond.CrowdControl.IsStunned, Is.False);
        Assert.That(elite.CrowdControl.IsStunned, Is.False);
        Assert.That(boss.CrowdControl.IsStunned, Is.False);
        Assert.That(_events.Count<PetLanded>(), Is.EqualTo(1));
    }

    [Test]
    public void BasePounce_OnlyAnActualCastConsumesCooldownAndBite()
    {
        AddPounce();
        Rank(3);
        EnemyAgent target = At(4f);
        _enemies.Mark(target.Id, 4f);
        Assert.That(Cast(), Is.True);
        _clock.Now = 0.35f;
        Assert.That(_skills.CastNow(_pounceId, _clock.Now), Is.False);
        Assert.That(_skills.IsReady(1), Is.True);
        Assert.That(_pets.SwapTo(Vector3.Zero, 0.35f, 0.2f), Is.False);
        Tick(0.35f);
        Assert.That(_skills.IsReady(1), Is.True);
        Assert.That(_events.Count<Swapped>(), Is.Zero);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
        EnemyAgent next = At(4f);
        _enemies.Mark(next.Id, 4f);
        EnemyAgent neighbour = At(4.5f);
        Assert.That(_skills.CastNow(_pounceId, _clock.Now), Is.True);
        Assert.That(_skills.IsReady(1), Is.False);
        Tick(0.7f);
        Assert.That(next.Health.Current, Is.EqualTo(81.8f).Within(0.0001f));
        Assert.That(neighbour.Health.Current, Is.EqualTo(100f));
        Assert.That(_events.Count<PetPounced>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        Assert.That(_events.Count<ApexEntry>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetLanded>(), Is.EqualTo(2));
    }

    [TestCase("swap")]
    [TestCase("maul")]
    [TestCase("pounce")]
    public void ExistingAction_RejectionCostsNothing(string action)
    {
        Rank(3);
        EnemyAgent target = At(action == "maul" ? 1f : 4f);
        if (action == "swap")
        {
            Assert.That(_pets.SwapTo(Vector3.Zero, 0f, 0.2f), Is.True);
        }
        else if (action == "maul")
        {
            new MaulHandler(_pets, _enemies, _combat, _clock).Apply(new Maul(1), this);
        }
        else
        {
            AddPounce();
            _enemies.Mark(target.Id, 4f);
            Assert.That(_skills.CastNow(_pounceId, 0f), Is.True);
        }
        Assert.That(Cast(), Is.False);
        Assert.That(_skills.IsReady(0), Is.True);
        Assert.That(_events.Count<ApexEntry>(), Is.Zero);
        Tick(0.6f);
        Assert.That(Cast(), Is.True);
        Assert.That(_events.Count<ApexEntry>(), Is.EqualTo(1));
    }

    [TestCase("fall")]
    [TestCase("stand")]
    [TestCase("heel")]
    [TestCase("stage")]
    [TestCase("expiry")]
    [TestCase("owner")]
    public void Interruptions_NoGhostImpact(string cause)
    {
        Rank(3);
        EnemyAgent target = At(5f);
        Assert.That(Cast(), Is.True);
        if (cause == "stand")
        {
            new LastStandHandler(_pets).Apply(new LastStand(1), this);
        }
        if (cause == "stage")
        {
            _pets.Clear();
            _pets.SpawnBeside(Vector3.Zero, 0.35f);
        }
        else if (cause == "owner")
        {
            _combat.Health.ApplyDamage(1000f, 0.35f);
        }
        else if (cause != "expiry")
        {
            _pets.ApplyDamage(Lead.Id, cause == "heel" ? 80f : 200f, 0.35f, target.Id);
        }
        Tick(cause == "expiry" ? 10f : 0.35f);
        Tick(_clock.Now + 0.01f);
        Assert.That(_events.Count<PetLanded>(), Is.Zero);
        Assert.That(_events.Count<PetRoared>(), Is.Zero);
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(cause == "fall" ? 1 : 0));
        Assert.That(_skills.IsReady(0), Is.False);
    }

    [Test]
    public void Challenge_MembershipAndDefenseKeepOriginalDeadline()
    {
        Rank(3);
        EnemyAgent member = At(3f);
        var challenge = new ChallengeHandler(_pets, _enemies, _clock);
        challenge.Apply(new Challenge(1), this);
        Assert.That(Cast(), Is.True);
        Assert.That(challenge.CanCast(new Challenge(1)), Is.False);
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, 0.1f, member.Id).Applied, Is.EqualTo(6f).Within(0.0001f));
        Tick(0.35f);
        Assert.That(_events.Count<ChallengeChanged>(), Is.EqualTo(1));
        var snapshot = new WorldSnapshot(16) { PlayerPosition = member.Position };
        ref EnemySense sense = ref snapshot.AddEnemy();
        sense.Id = member.Id;
        sense.Position = member.Position;
        sense.HasLineOfSight = true;
        _enemies.Ingest(snapshot, pets: _pets, now: 0.35f);
        Assert.That(member.Blackboard.QuarryPetId, Is.EqualTo(Lead.Id));
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, 3f, member.Id).Applied, Is.EqualTo(10f));
        _enemies.Ingest(snapshot, pets: _pets, now: 3f);
        Assert.That(member.Blackboard.QuarryPetId, Is.Zero);
        Assert.That(_events.Count<ChallengeChanged>(), Is.EqualTo(2));
    }

    [Test]
    public void Entry_DoesNotSpendFeralOrBiteDeadline()
    {
        Rank(3);
        _pets.LeadStats.Resolve(PlayerStat.PetBiteStunEvery).Base = 2f;
        _pets.LeadStats.Resolve(PlayerStat.PetBiteStunSeconds).Base = 2f;
        EnemyAgent target = At(4f);
        Assert.That(Cast(), Is.True);
        Tick(0.35f);
        Tick(0.3501f);
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(0.8f));
        Tick(1.3501f);
        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(2f));
    }

    [Test]
    public void EarlierPounceDeadline_IsNeitherSpentNorResetByEntry()
    {
        AddPounce();
        Rank(3);
        _enemies.Mark(At(4f).Id, 20f);
        Assert.That(_skills.CastNow(_pounceId, 0f), Is.True);
        Tick(0.35f);
        Assert.That(Cast(), Is.True);
        Tick(0.7f);
        Assert.That(_events.Count<ApexEntry>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetPounced>(), Is.EqualTo(1));
        _enemies.Mark(At(5f).Id, 10f);
        _clock.Now = 7.9999f;
        Assert.That(_skills.CastNow(_pounceId, _clock.Now), Is.False);
        _clock.Now = 8f;
        Assert.That(_skills.CastNow(_pounceId, _clock.Now), Is.True);
    }

    [Test]
    public void EnemyMovesAfterLaunch_OnlyNewOccupantAtDestinationIsStunned()
    {
        Rank(3);
        EnemyAgent target = At(5f);
        Vector3 committed = target.Position;
        Assert.That(Cast(), Is.True);
        var snapshot = new WorldSnapshot(16);
        ref EnemySense sense = ref snapshot.AddEnemy();
        sense.Id = target.Id;
        sense.Position = Lead.Position;
        _enemies.Ingest(snapshot);
        EnemyAgent arriving = At(5f);
        Tick(0.35f);
        Assert.That(Lead.Position, Is.EqualTo(committed));
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Assert.That(arriving.CrowdControl.IsStunned, Is.True);
        Assert.That(_events.Count<EnemyStatusChanged>(), Is.EqualTo(1));
    }

    [Test]
    public void OwnerDeathAtImpact_CancelsBeforeEvenACloseBite()
    {
        Rank(3);
        EnemyAgent target = At(1f);
        Assert.That(Cast(), Is.True);
        _combat.Health.ApplyDamage(1000f, 0.35f);
        Tick(0.35f);
        Assert.That(_pets.ReadPose(Lead.Id, 0.35f).Bond.LastExit, Is.EqualTo(ApexExitReason.RunEnded));
        Assert.That(target.Health.Current, Is.EqualTo(100f));
        Assert.That(_events.Count<PetLanded>(), Is.Zero);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
    }

    [Test]
    public void HiddenEnemy_IsNeitherDestinationNorVictim()
    {
        var stalker = new StalkerSpec(2f, 0.05f, 1f, 45f, 3f, 8f, 0.5f, 1f, 2f);
        var spec = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Stalker, stalker: stalker, isLight: true);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { spec }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        EnemyAgent target = enemies.Spawn(_foe, Lead.Position);
        // Start exactly at the stalker's lurk point, two metres behind a north-facing hero.
        var snapshot = new WorldSnapshot(16) { PlayerPosition = Lead.Position + Vector3.UnitZ * 2f };
        ref EnemySense sense = ref snapshot.AddEnemy();
        sense.Id = target.Id;
        sense.Position = Lead.Position;
        sense.HasLineOfSight = true;
        var shots = new ProjectileSystem(_events, 16);
        var lanes = new LaneSystem(_events);
        for (int i = 1; i <= 3; i++)
        {
            enemies.Ingest(snapshot);
            enemies.Tick(new EnemyTickContext(0.04f, i * 0.04f, _combat, _intents, _events, shots, enemies,
                lanes: lanes, playerFacing: Vector2.UnitY));
        }
        Assert.That(target.IsHidden, Is.True);
        EnemyAgent visible = enemies.Spawn(_foe, Lead.Position + Vector3.UnitX);
        Assert.That(enemies.IsLight(target.Id), Is.True);
        Assert.That(enemies.IsLight(visible.Id), Is.True);
        _clock.Now = 0.12f;
        new ApexFormHandler(_pets, _clock, enemies).Apply(new ApexForm(3), this);
        ApexEntry entry = _events.Single<ApexEntry>();
        Assert.That(entry.EnemyId, Is.EqualTo(visible.Id));
        _pets.Tick(0.35f, entry.LandAt, snapshot.PlayerPosition, enemies, _combat);
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Assert.That(visible.CrowdControl.IsStunned, Is.True);
    }

    [Test]
    public void FullRegistry_Entry_NoAllocation()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { Foe() }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 64);
        EnemyAgent target = null;
        for (int i = 0; i < 64; i++)
        {
            target = enemies.Spawn(_foe, pets.Pets[0].Position + Vector3.UnitX * 4f);
        }
        var handler = new ApexFormHandler(pets, _clock, enemies);
        var cast = new ApexForm(3);
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            handler.Apply(cast, this);
            pets.Tick(0.4f, _clock.Now + 0.4f, Vector3.Zero, enemies, _combat);
            _clock.Now += 30f;
        });
        Assert.That(target.CrowdControl.IsStunned, Is.True);
    }
}
