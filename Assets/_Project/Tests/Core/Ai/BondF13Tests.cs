using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Ai;

public sealed class BondF13Tests
{
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f);
    private readonly ContentId _boss = new("boss.test");
    private readonly ContentId _foe = new("enemy.test");
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private SimulatedClock _clock;
    private PlayerMotor _motor;
    private CharacterSpec _hero;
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
            new WeaponSpec(WeaponKind.ReturningAxe, 5f, 1f, 8f, 90f, 0.2f,
                shotRadius: 0.4f, axeSpeed: 12f, axeHitsPerPass: 3, axeCarry: 2, markSeconds: 3f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Swap, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f), pet: _hound, shield: new ShieldSpec(20f, 5f, 2f));
        _hero = hero;
        _combat = new PlayerCombat(hero, _events, _intents, 16);
        var foe = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser, isLight: true);
        var boss = new BossSpec(_boss, _foe, new[] { new BossPhaseSpec(1f) }, 1f);
        _enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { foe }, bosses: new[] { boss }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
    }

    private void Call(int rank = 1)
    {
        new ApexFormHandler(_pets, _clock, _enemies).Apply(new ApexForm(rank), this);
        Assert.That(_pets.SetRide(true, 0f), Is.True);
    }

    private void Seat(int rank = 1)
    {
        Call(rank);
        _pets.Tick(0.1f, 0.1f, default, _enemies, _combat);
        _clock.Now = 0.1f;
        Assert.That(Ride.Mounted, Is.True);
    }

    private void Unhurt()
    {
        Assert.That(_combat.Health.Current, Is.EqualTo(100f));
        Assert.That(_combat.Health.Shield, Is.EqualTo(20f));
        Assert.That(_events.Count<PlayerDamaged>(), Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DirectAndPulse_OnlyLead(bool pulse)
    {
        Seat();
        _combat.Health.GrantShield(5f, this);
        DamageResult hit = pulse ? _combat.ApplyPulse(10f, 1f) : _combat.ApplyDamage(10f, 1f);
        Assert.That(hit.Applied, Is.EqualTo(10f));
        Assert.That(_combat.Health.GrantedShield, Is.EqualTo(5f));
        Unhurt();
        Assert.That(Lead.Health.Current, Is.EqualTo(95f));
        Assert.That(_events.Count<PetHurt>(), Is.EqualTo(1));
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void Area_OneReceiptPerImpact(bool petFirst, bool pulse)
    {
        Seat();
        for (int i = 0; i < 2; i++)
        {
            RideImpact impact = default;
            if (petFirst)
            {
                _pets.ApplyDamage(Lead.Id, 10f, 1f, 7, ref impact);
            }
            if (pulse)
            {
                _combat.ApplyPulse(10f, 1f, ref impact, 7);
            }
            else
            {
                _combat.ApplyDamage(10f, 1f, ref impact, 7);
            }
            if (!petFirst)
            {
                _pets.ApplyDamage(Lead.Id, 10f, 1f, 7, ref impact);
            }
        }
        Unhurt();
        Assert.That(Lead.Health.Current, Is.EqualTo(85f));
        Assert.That(_events.Count<PetHurt>(), Is.EqualTo(2));
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void ForcedExit_OldImpactCannotSpill(bool save, bool petFirst)
    {
        if (save)
        {
            new LastStandHandler(_pets).Apply(new LastStand(1), this);
        }
        Seat();
        RideImpact impact = default;
        if (petFirst)
        {
            _pets.ApplyDamage(Lead.Id, 900f, 1f, 4, ref impact);
        }
        else
        {
            _combat.ApplyDamage(900f, 1f, ref impact, 4);
        }
        Assert.That(Ride.Mounted, Is.False);
        _combat.ApplyPulse(900f, 1f, ref impact, 4);
        _pets.ApplyDamage(Lead.Id, 900f, 1f, 4, ref impact);
        Assert.That(Lead.Health.Current, Is.EqualTo(save ? 1f : 0f));
        Assert.That(_events.Count<PetHurt>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(save ? 0 : 1));
        Assert.That(_events.Count<RideChanged>(), Is.EqualTo(3));
        Unhurt();
        _combat.ApplyDamage(10f, 1f);
        Assert.That(_combat.Health.Shield, Is.EqualTo(10f));
    }

    [TestCase(1, 7f)]
    [TestCase(2, 7f)]
    [TestCase(3, 9.1f)]
    public void Rampage_RealBitesAcrossRepeatedSeats(int rank, float baseDamage)
    {
        Seat(rank);
        EnemyAgent target = _enemies.Spawn(_foe, Vector3.UnitX);
        EnemyAgent side = _enemies.Spawn(_foe, Vector3.UnitX * 1.8f);
        for (int step = 1; step <= 4; step++)
        {
            bool mounted = step % 2 == 1;
            _pets.SetRide(mounted, step - 0.1f);
            float before = target.Health.Current;
            float other = side.Health.Current;
            _pets.Tick(1f, step, default, _enemies, _combat);
            float expected = baseDamage * (mounted ? 1.5f : 1f);
            Assert.That(before - target.Health.Current, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(other - side.Health.Current, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(Lead.ContactDamage.Value, Is.EqualTo(baseDamage).Within(0.0001f));
        }
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(4));
    }

    [Test]
    public void LiveBonus_MaulAndChallenge()
    {
        Seat();
        EnemyAgent target = _enemies.Spawn(_foe, Vector3.UnitX);
        var challenge = new ChallengeHandler(_pets, _enemies, _clock);
        challenge.Apply(new Challenge(1), this);
        Assert.That(_events.Single<ChallengeChanged>().TargetCount, Is.EqualTo(1));
        Assert.That(_combat.ApplyDamage(10f, 0.2f).Applied, Is.EqualTo(6f).Within(0.0001f));
        Unhurt();
        ((PetStats)_pets.LeadStats).RampageBonus.Base = 0.25f;
        new MaulHandler(_pets, _enemies, _combat, _clock).Apply(new Maul(1), this);
        _pets.Tick(0.7f, 0.8f, default, _enemies, _combat);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(3));
        Assert.That(target.Health.Current, Is.EqualTo(100f - 3f * 7f * 1.25f * 1.5f).Within(0.0001f));
        Assert.That(_combat.ApplyPulse(10f, 3.1f).Applied, Is.EqualTo(10f));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SeatAndExpiry_UseImpactTime(bool expiry)
    {
        Call();
        _pets.Tick(0.05f, 0.05f, Vector3.UnitX * 20f, _enemies, _combat);
        Assert.That(_combat.ApplyPulse(5f, 0.1f).ToShield, Is.EqualTo(5f));
        _pets.Tick(0.05f, 0.1f, default, _enemies, _combat);
        Assert.That(_combat.ApplyDamage(10f, 0.1f).ToHp, Is.EqualTo(10f));
        Assert.That(_combat.ApplyPulse(10f, 7.9999f).ToHp, Is.EqualTo(10f));
        if (!expiry)
        {
            _pets.SetRide(false, 7.9999f);
        }
        Assert.That(_combat.ApplyPulse(5f, expiry ? 8f : 7.9999f).ToShield, Is.EqualTo(5f));
        Assert.That(Lead.Health.Current, Is.EqualTo(expiry ? 70f : 85f));
        Assert.That(_combat.Health.Shield, Is.EqualTo(10f));
        Assert.That(_events.Count<PlayerDamaged>(), Is.EqualTo(2));
        Assert.That(_events.Count<PetHurt>(), Is.EqualTo(2));
    }

    [Test]
    public void AutoAndManualPounce_RefusedBeforeSpendingCooldown()
    {
        Seat();
        EnemyAgent target = _enemies.Spawn(_foe, Vector3.UnitX * 4f);
        _enemies.Mark(target.Id, 10f);
        var registry = new EffectRegistry();
        registry.Register<Pounce>(new PounceHandler(_pets, _enemies, _combat, _clock));
        var skills = new SkillRunner(registry, _combat.Blackboard, _events);
        var key = new LocKey("skill.test");
        var id = new ContentId("skill.pounce");
        var clause = new TriggerClause(BondTrigger.ApexOpportunity, new LocKey("trigger.apexOpportunity.atLeast"));
        var cast = new Pounce(3f, 6f, 2f, 0.8f, 0.35f);
        skills.Add(new SkillSpec(id, key, key, SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(8f, new TriggerSpec(new[] { clause }), new IEffect[] { cast })));
        Assert.That(skills.CastNow(id, 1f), Is.False);
        Assert.That(skills.Cast(0, 1f, auto: true), Is.False);
        Assert.That(skills.IsReady(0), Is.True);
        Assert.That(_events.Count<PetPounced>(), Is.Zero);
        _pets.SetRide(false, 1f);
        Assert.That(skills.CastNow(id, 1f), Is.True);
        Assert.That(skills.IsReady(0), Is.False);
    }

    [Test]
    public void SwapRejected_NoImmunityOrLeap()
    {
        Seat();
        Assert.That(_pets.SwapTo(Vector3.UnitX, 1f, 0.2f), Is.False);
        Assert.That(_events.Count<Swapped>(), Is.Zero);
        Assert.That(_combat.ApplyDamage(10f, 1f).Applied, Is.EqualTo(10f));
        _pets.SetRide(false, 1f);
        Assert.That(_pets.SwapTo(Vector3.UnitX, 1f, 0.2f), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LockedBolt_ChecksRecipientAtImpact(bool boss)
    {
        var shots = new ProjectileSystem(_events, 16);
        EnemyAgent shooter = boss ? _enemies.SpawnBoss(_boss, -Vector3.UnitX) : _enemies.Spawn(_foe, -Vector3.UnitX);
        shots.Fire(new Projectile(_foe, shooter.Id, shooter.Position, Vector3.Zero, 10f, 0.2f, 10f, ShotSide.AtPlayer), 0f);
        Seat();
        shots.Tick(0.2f, default, _combat, _enemies);
        Unhurt();
        Assert.That(Lead.Health.Current, Is.EqualTo(95f));
    }

    [Test]
    public void Poison_TicksThroughDash()
    {
        Assert.That(_combat.ApplyPoison(0.1f, 3f, 2), Is.True);
        Seat();
        Ride.RequestDash(0.1f);
        _motor.TickMounted(0.05f, 0.15f, Vector2.UnitX, Ride);
        _combat.Tick(1f, 1.1f, new WorldSnapshot(16), _enemies.Registry.Alive, Vector3.UnitZ, pets: _pets);
        Unhurt();
        Assert.That(Lead.Health.Current, Is.EqualTo(95f).Within(0.001f));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void NoNewThrows_ResumeAfterExit(bool windup)
    {
        var stats = new PlayerStats(_combat, _motor, new LevelTracker(Scalings.Xp(), _events));
        var axes = new AxeSystem(_events, stats, _hero.Weapon);
        // The test assembly has no internal access to RunSession's axe wiring.
        typeof(PlayerCombat).GetProperty("Axes", System.Reflection.BindingFlags.NonPublic
            | System.Reflection.BindingFlags.Instance).SetValue(_combat, axes);
        EnemyAgent target = _enemies.Spawn(_foe, Vector3.UnitX * 4f);
        var world = new WorldSnapshot(16);
        ref EnemySense sense = ref world.AddEnemy();
        sense.Id = target.Id;
        sense.Position = target.Position;
        sense.HasLineOfSight = true;
        _enemies.Ingest(world);
        if (windup)
        {
            _combat.Tick(0.01f, 0.01f, world, _enemies.Registry.Alive, Vector3.UnitZ, pets: _pets);
            Assert.That(_combat.Weapon.IsSwinging, Is.True);
        }
        Seat();
        for (int step = 2; step <= 20; step++)
        {
            _combat.Tick(0.1f, 0.1f * step, world, _enemies.Registry.Alive, Vector3.UnitZ, pets: _pets);
            Assert.That(axes.InFlight.Length, Is.Zero);
        }
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(windup ? 1 : 0));
        Assert.That(_combat.Weapon.IsSwinging, Is.False);
        _pets.SetRide(false, 2f);
        for (int step = 21; step <= 40; step++)
        {
            _combat.Tick(0.1f, 0.1f * step, world, _enemies.Registry.Alive, Vector3.UnitZ, pets: _pets);
        }
        Assert.That(axes.InFlight.Length, Is.EqualTo(2));
    }

    [Test]
    public void SharedImpact_IndependentOnFoot()
    {
        Call();
        _pets.Tick(0.1f, 0.1f, Vector3.UnitX * 20f, _enemies, _combat);
        RideImpact impact = default;
        _combat.ApplyDamage(10f, 1f, ref impact, 9);
        _pets.ApplyDamage(Lead.Id, 10f, 1f, 9, ref impact);
        Assert.That(Lead.Health.Current, Is.EqualTo(95f));
        Assert.That(_combat.Health.Shield, Is.EqualTo(10f));
    }

    [Test]
    public void AreaAndRampage_NoAllocation()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        var player = new PlayerCombat(_hero, events, _intents, 16);
        pets.SpawnBeside(Vector3.Zero, 0f);
        PetAgent lead = pets.Pets[0];
        var foe = new EnemySpec(_foe, new LocKey("enemy.test"), 1000000f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser);
        var enemies = new EnemySystem(new ContentCatalog(new[] { _hero }, new[] { foe }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 64);
        for (int i = 0; i < 64; i++)
        {
            enemies.Spawn(_foe, Vector3.UnitX);
        }
        new ApexFormHandler(pets, _clock, enemies).Apply(new ApexForm(1), this);
        pets.SetRide(true, 0f);
        pets.Tick(0.1f, 0.1f, default, enemies, player);
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            RideImpact impact = default;
            player.ApplyPulse(10f, 1f, ref impact);
            pets.ApplyDamage(lead.Id, 10f, 1f, 4, ref impact);
            lead.Health.Heal(10f);
            pets.Tick(0.1f, 1f, default, enemies, player);
        });
        Assert.That(lead.Health.Current, Is.EqualTo(105f));
        Assert.That(player.Health.Shield, Is.EqualTo(20f));
        Assert.That(pets.Ride.Mounted, Is.True);
    }

    [Test]
    public void InFlightAxes_StillReturnAndMark()
    {
        var stats = new PlayerStats(_combat, _motor, new LevelTracker(Scalings.Xp(), _events));
        var axes = new AxeSystem(_events, stats, _hero.Weapon);
        EnemyAgent target = _enemies.Spawn(_foe, Vector3.UnitX * 4f);
        Assert.That(axes.TryThrowPair(default, target.Position, 5f, 0f), Is.EqualTo(2));
        Seat();
        for (int i = 1; i <= 20; i++)
        {
            axes.Tick(0.1f, i * 0.1f, default, _combat, _enemies, null);
        }
        Assert.That(axes.InFlight.Length, Is.Zero);
        Assert.That(_events.Count<AxeCaught>(), Is.EqualTo(2));
        Assert.That(target.Health.Current, Is.LessThan(100f));
        var pounce = new Pounce(3f, 6f, 2f, 0.8f, 0.35f);
        Assert.That(_pets.TryPounce(pounce, 2f, _enemies, _combat), Is.False);
        _pets.SetRide(false, 2f);
        Assert.That(_pets.TryPounce(pounce, 2f, _enemies, _combat), Is.True);
    }
}
