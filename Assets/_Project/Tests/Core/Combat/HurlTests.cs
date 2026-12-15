using System;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class HurlTests
{
    private const int Capacity = 12;
    private static readonly ContentId Husk = new("enemy.husk");
    private static readonly ContentId Skill = new("skill.axe-master.hurl");
    private readonly Hurl _effect = new();
    private RecordingEvents _events;
    private SimulatedClock _clock;
    private PlayerCombat _player;
    private PlayerStats _stats;
    private EnemySystem _enemies;
    private AxeSystem _axes;
    private HurlSystem _hurl;
    private HurlHandler _handler;
    private int _kills;
    private float _killTime;

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    [Test]
    public void Runner_RefusalsPreserveReadiness_ManualCanAimAtOne()
    {
        var registry = new EffectRegistry();
        registry.Register<Hurl>(_handler);
        var runner = new SkillRunner(registry, _player.Blackboard, _events);
        var trigger = new TriggerClause(TriggerField.EligibleEnemiesInAxeRange, TriggerComparison.AtLeast, 3f);
        runner.Add(new SkillSpec(Skill, new LocKey("skill.hurl.name"), new LocKey("skill.hurl.desc"),
            SkillKind.Active, Array.Empty<IEffect>(), new ActiveSpec(10f,
                new TriggerSpec(new[] { trigger }), new IEffect[] { _effect })));
        Spawn(1f).Blackboard.IsBehindCover = true;
        Spawn(2f).Health.ApplyDamage(100f, 0f);
        Spawn(8.01f);
        Assert.That(runner.CastNow(Skill, 0f), Is.False);
        Assert.That(runner.IsReady(0), Is.True);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);

        Spawn(8f);
        _player.Blackboard.EligibleEnemiesInAxeRange = 1;
        runner.Tick(0.1f, 0.1f);
        Assert.That(runner.IsReady(0), Is.True);
        Assert.That(runner.CastNow(Skill, 0.1f), Is.True);
        Assert.That(runner.IsReady(0), Is.False);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Outbound));
        Assert.That(runner.CastNow(Skill, 11f), Is.False, "The single independent flight is occupied.");
        Assert.That(runner.IsReady(0), Is.True);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
    }

    [TestCase(0f, false)]
    [TestCase(0.5f, true)]
    public void Density_UsesLiveRadiusAndEligibleCentres_LeavesOrdinaryAimAlone(float bonus, bool dense)
    {
        _stats.HurlRadiusBonus.Base = bonus;
        _player.Weapon.Range.Base = 10f;
        EnemyAgent isolated = Spawn(0f, 2f);
        Spawn(0f, 2.2f).Blackboard.IsBehindCover = true;
        Spawn(7.5f);
        Spawn(10f);
        Spawn(10.01f);
        Focus(isolated);
        int lastThrow = _player.LastThrowTargetId;

        Cast();
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(10f * (dense ? Vector3.UnitX : Vector3.UnitZ)));
        Assert.That(_player.Targeter.CurrentTargetId, Is.EqualTo(isolated.Id));
        Assert.That(_player.Targeter.FocusedTargetId, Is.EqualTo(isolated.Id));
        Assert.That(_player.LastThrowTargetId, Is.EqualTo(lastThrow));
    }

    [Test]
    public void Density_PicksMostNeighbours_ThenProximityThenLowestId()
    {
        Spawn(6f, -2f);
        Spawn(6f, 2f);
        Spawn(6f);
        Spawn(0f, 2f);
        Cast();
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(10f * Vector3.UnitX));
        _hurl.Clear();
        _enemies.Clear();

        Spawn(0f, 7f);
        Spawn(-4f);
        Spawn(4f);
        Cast();
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(-10f * Vector3.UnitX));
    }

    [Test]
    public void EqualDensity_WardingPriestBeatsNearerBody_EligibleFocusOverridesWard()
    {
        var bossId = new ContentId("boss.hierophant");
        var body = Enemy(new ContentId("enemy.hierophant"));
        var boss = new BossSpec(bossId, body.Id, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.66f) }, 1.5f);
        var catalog = new ContentCatalog(new[] { Character() },
            new[] { body, Enemy(new ContentId("enemy.jackal-priest")), Enemy(new ContentId("enemy.jackal")) },
            bosses: new[] { boss });
        _enemies = new EnemySystem(catalog, _events, new FixedRandom(0.5f), new DepthScaling(Scalings.Design()),
            Capacity, (agent, _) => new HierophantBehaviour(agent, new HierophantStats()));
        _hurl = new HurlSystem(_player, _enemies, _stats, Character(), _clock, _events);
        _handler = new HurlHandler(_hurl);
        EnemyAgent owner = _enemies.SpawnBoss(bossId, Vector3.Zero);
        var behaviour = (HierophantBehaviour)((BossBehaviour)owner.Behaviour).Inner;
        var intents = new RecordingIntents();
        var projectiles = new ProjectileSystem(_events, Capacity);
        void Step(float dt)
        {
            _clock.Now += dt;
            behaviour.Tick(new EnemyTickContext(dt, _clock.Now, _player, intents, _events, projectiles, _enemies));
        }

        owner.Blackboard.PlayerPosition = 20f * Vector3.UnitZ;
        Step(0f);
        Step(1.3f);
        owner.Blackboard.PlayerPosition = 2f * Vector3.UnitZ;
        Step(1.5f);
        Step(1f);
        Step(1.25f);
        Assert.That(_events.Single<HierophantWard>().Active, Is.True);
        EnemyAgent priest = _enemies.Registry.Alive[1];
        EnemyAgent slinger = _enemies.Registry.Alive[2];
        var snapshot = new WorldSnapshot(Capacity);
        snapshot.AddEnemy() = new EnemySense { Id = owner.Id, Position = Vector3.UnitX };
        snapshot.AddEnemy() = new EnemySense { Id = priest.Id, Position = 5f * Vector3.UnitZ };
        snapshot.AddEnemy() = new EnemySense { Id = slinger.Id, Position = -7f * Vector3.UnitX };
        _enemies.Ingest(snapshot);
        Cast();
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(10f * Vector3.UnitZ));
        _hurl.Clear();
        Focus(slinger);
        Cast();
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(-10f * Vector3.UnitX));
    }

    [Test]
    public void OpenLane_LivePace_NoOutboundDamage_FourDeadlinesAndCatchUp()
    {
        EnemyAgent target = Spawn(8f);
        Cast();
        HurlFlight start = _hurl.Flight;
        Tick(0.5f);
        Assert.That(_hurl.Flight.Position.X, Is.EqualTo(5f));
        Assert.That(start.Position, Is.EqualTo(Vector3.Zero));
        _player.Weapon.FireRate.Base *= 2f;
        Tick(0.25f);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Spin));
        Assert.That(_hurl.Flight.Position, Is.EqualTo(10f * Vector3.UnitX));
        Assert.That(_events.Count<HurlHit>(), Is.Zero);
        Tick(0.374f);
        Assert.That(_events.Count<HurlPulsed>(), Is.Zero);
        Tick(0.001f);
        Assert.That(target.Health.Current, Is.EqualTo(94f));
        Assert.That(_enemies.IsMarked(target.Id), Is.True);
        Tick(1.124f);
        Assert.That(_events.Count<HurlPulsed>(), Is.EqualTo(3));
        Tick(0.001f);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Return));
        Assert.That(target.Health.Current, Is.EqualTo(76f));
        Tick(0.5f);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(target.Health.Current, Is.EqualTo(70f));
        Assert.That(_events.Count<HurlPulsed>(), Is.EqualTo(4));
        Assert.That(_events.Count<HurlPhaseChanged>(), Is.EqualTo(4));
    }

    [TestCase(0f, 2f)]
    [TestCase(0.5f, 2.5f)]
    public void Spin_InclusiveXZBoundary_ReadsMovementAndDefencesPerPulse(float bonus, float radius)
    {
        _stats.HurlRadiusBonus.Base = bonus;
        Spawn(3f);
        EnemyAgent edge = Spawn(10f, radius);
        EnemyAgent outside = Spawn(10f, radius + 0.001f);
        Cast();
        Tick(1.375f);
        Assert.That(edge.Health.Current, Is.EqualTo(94f));
        Assert.That(outside.Health.Current, Is.EqualTo(100f));
        var snapshot = new WorldSnapshot(Capacity);
        snapshot.AddEnemy() = new EnemySense { Id = edge.Id, Position = new Vector3(10f, 0f, 3f) };
        snapshot.AddEnemy() = new EnemySense { Id = outside.Id, Position = new Vector3(10f, 20f, radius) };
        _enemies.Ingest(snapshot);
        outside.Health.SetExternalInvulnerable(true);
        Tick(0.375f);
        Assert.That(_enemies.IsMarked(outside.Id), Is.False);
        outside.Health.SetExternalInvulnerable(false);
        outside.DamageTaken.Base = 0.5f;
        Tick(0.75f);
        Assert.That(edge.Health.Current, Is.EqualTo(94f));
        Assert.That(outside.Health.Current, Is.EqualTo(94f));
        Assert.That(_enemies.IsMarked(outside.Id), Is.True);
    }

    [Test]
    public void Cover_UsesActualContactTime_LiveWeaponAndBonus_NoCleavingReturn()
    {
        _stats.HurlDamageBonus.Base = 0.25f;
        _stats.AxeReturnDamage.Base = 1.5f;
        _stats.AxeReturnSlow.Base = 0.25f;
        EnemyAgent target = Spawn(5f);
        Cast();
        Tick(0.875f, (_, _) => 5f * Vector3.UnitX);
        Assert.That(_hurl.Flight.TurnPoint, Is.EqualTo(5f * Vector3.UnitX));
        Assert.That(target.Health.Current, Is.EqualTo(92.5f));
        _player.Weapon.Damage.Base = 8f;
        target.Blackboard.IsBehindCover = true;
        Tick(2f, (_, _) => throw new AssertionException("Return must ignore cover."));
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(target.Health.Current, Is.EqualTo(52.5f));
        Assert.That(_events.Of<HurlHit>()[4].Phase, Is.EqualTo(HurlPhase.Return));
        Assert.That(target.CrowdControl.SlowFraction, Is.Zero);
    }

    [Test]
    public void Return_RetargetsMovingHand_SweepsThroughMoreThanOrdinaryCap_OnceEach()
    {
        EnemyAgent oldLine = Spawn(4f);
        Cast();
        Tick(2.5f);
        _player.Blackboard.PlayerPosition = new Vector3(10f, 0f, 8f);
        EnemyAgent repeated = Spawn(10f, 3f);
        Tick(0.3f);
        Assert.That(_hurl.Flight.Position, Is.EqualTo(new Vector3(10f, 0f, 3f)));
        Assert.That(repeated.Health.Current, Is.EqualTo(94f));
        _player.Blackboard.PlayerPosition = new Vector3(0f, 0f, 3f);
        for (int i = 1; i <= 5; i++)
            Spawn(i, 3f);
        Tick(1f);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(repeated.Health.Current, Is.EqualTo(94f));
        Assert.That(oldLine.Health.Current, Is.EqualTo(100f));
        Assert.That(_events.Count<HurlHit>(), Is.EqualTo(6));
    }

    [Test]
    public void LethalOverlap_CrossesAllPhasesOnce_CreditsOneKillAndXp()
    {
        EnemyAgent enemy = Spawn(8f);
        enemy.Health.ApplyDamage(78f, 0f);
        Cast();
        Tick(4f);
        Assert.That(_events.Count<HurlPulsed>(), Is.EqualTo(4));
        Assert.That(_events.Count<HurlHit>(), Is.EqualTo(4));
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(_kills, Is.EqualTo(1));
        Assert.That(_killTime, Is.EqualTo(_clock.Now));
        Assert.That(_enemies.DrainKills(), Is.EqualTo(1));
        Assert.That(_enemies.DrainXp(), Is.EqualTo(12f));
        Assert.That(_axes.HitResolver.Resolve(AxeHitKind.OrdinaryReturn, enemy.Id, 6f, _clock.Now,
            _player, _enemies).Applied, Is.Zero);
        Assert.That(_kills, Is.EqualTo(1));
    }

    [Test]
    public void OrdinaryPairInFlight_HandsAndSplitterProgressStayIndependent()
    {
        _stats.SplitterEvery.Base = 3f;
        _stats.SplitterDamageBonus.Base = 1.5f;
        Spawn(5f);
        int ThrowPair() => _axes.TryThrowPair(Vector3.Zero, Vector3.UnitZ, 6f, _clock.Now);
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Axe first = _axes.InFlight[0];
        Cast();
        Tick(4f);
        Assert.That(_axes.InHand, Is.Zero);
        Assert.That(_axes.InFlight.Length, Is.EqualTo(2));
        Assert.That(_axes.InFlight[0], Is.EqualTo(first));
        _axes.Recall();
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].IsHeavy, Is.False);
        _axes.Recall();
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
    }

    [TestCase(0.3f)]
    [TestCase(1.5f)]
    [TestCase(2.8f)]
    public void Clear_DiscardsAllPendingWork_AndNextCastStartsFresh(float elapsed)
    {
        EnemyAgent enemy = Spawn(8f);
        Cast();
        Tick(elapsed);
        _hurl.Clear();
        _hurl.Clear();
        float hp = enemy.Health.Current;
        Tick(10f);
        Assert.That(enemy.Health.Current, Is.EqualTo(hp));
        Assert.That(_hurl.Flight, Is.EqualTo(default(HurlFlight)));
        Cast();
        Tick(4f);
        Assert.That(enemy.Health.Current, Is.EqualTo(hp - 30f));
    }

    [Test]
    public void DeadCaster_CancelsSpinAndCannotCast()
    {
        Spawn(8f);
        Cast();
        Tick(1f);
        _player.Health.ApplyDamage(100f, 1f);
        Tick(2f);
        Assert.That(_hurl.Flight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(_handler.CanCast(_effect), Is.False);
        Assert.That(_events.Count<HurlHit>(), Is.Zero);
    }

    [Test]
    public void SteadyFlightAndRecast_AllocateNothing()
    {
        Build(new SilentEvents());
        EnemyAgent enemy = Spawn(8f);
        enemy.Health.MaxHp.Base = 100000f;
        enemy.Health.Reset();
        AllocationAssert.None(() =>
        {
            _handler.Apply(_effect, this);
            Tick(1f);
            Tick(1.5f);
            Tick(1f);
        }, 1000);
        Assert.That(enemy.Health.Current, Is.EqualTo(100000f - (1001 * 30f)));
    }

    private void Focus(EnemyAgent target)
    {
        _player.Targeter.Focus(target.Id);
        _player.Tick(0.01f, _clock.Now, new WorldSnapshot(Capacity) { MoveInput = Vector2.UnitX },
            _enemies.Registry.Alive, Vector3.UnitZ);
    }

    private void Cast()
    {
        Assert.That(_handler.CanCast(_effect), Is.True);
        _handler.Apply(_effect, this);
    }

    private void Tick(float dt, Func<Vector3, Vector3, Vector3?> trace = null)
    {
        _clock.Now += dt;
        _hurl.Tick(dt, _player.Blackboard.PlayerPosition, trace);
    }

    private EnemyAgent Spawn(float x, float z = 0f) => _enemies.Spawn(Husk, new Vector3(x, 0f, z));

    private void Build(IDomainEvents events)
    {
        _kills = 0;
        _clock = new SimulatedClock();
        CharacterSpec character = Character();
        _player = new PlayerCombat(character, events, new RecordingIntents(), Capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        var catalog = new ContentCatalog(new[] { character }, new[] { Enemy(Husk) });
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _axes = new AxeSystem(events, _stats, character.Weapon, now =>
        {
            _kills++;
            _killTime = now;
        });
        typeof(PlayerCombat).GetProperty("Axes", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_player, _axes);
        _hurl = new HurlSystem(_player, _enemies, _stats, character, _clock, events);
        _handler = new HurlHandler(_hurl);
    }

    private static CharacterSpec Character() => new(new ContentId("character.beastmaster"),
        new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
        new MovementSpec(3f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
        new WeaponSpec(WeaponKind.ReturningAxe, 6f, 1f, 8f, 360f, 0.4f,
            shotRadius: 0.5f, axeSpeed: 10f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
        new FocusSpec(0.4f, 1f, 1f),
        new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));

    private static EnemySpec Enemy(ContentId id) => new(id, new LocKey(id.Value + ".name"),
        100f, 2f, 1, 4, 12f, false, 8f, 1.5f, 0.6f, 0.8f, 30f, EnemyBehaviourKind.Static);
}
