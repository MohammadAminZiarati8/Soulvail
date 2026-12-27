using System.Numerics;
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

[TestFixture, Category("AxeDamageResolution")]
public sealed class AxeHitResolverTests
{
    private const int Capacity = 8;
    private static readonly ContentId Husk = new("enemy.husk");
    private static readonly ContentId Guard = new("enemy.guard");
    private static readonly ContentId Glassback = new("enemy.glassback");
    private static readonly ContentId Stalker = new("enemy.stalker");
    private static readonly ContentId Boss = new("boss.test");

    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PlayerCombat _player;
    private EnemySystem _enemies;
    private ProjectileSystem _projectiles;
    private LaneSystem _lanes;
    private AxeSystem _axes;
    private int _kills;
    private float _lastKillAt;
    private float _now;

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    [Test]
    public void Pair_KillsOnceAndReportsOnlyAppliedDamage()
    {
        EnemyAgent enemy = _enemies.Spawn(Husk, 4f * Vector3.UnitX);
        Assert.That(_axes.TryThrowPair(Vector3.Zero, enemy.Position, 60f, 0f), Is.EqualTo(2));
        _axes.Tick(1f, 1f, Vector3.Zero, _player, _enemies, null);
        _axes.Tick(1f, 2f, Vector3.Zero, _player, _enemies, null);

        var hits = _events.Of<AxeHit>();
        Assert.That(hits, Has.Count.EqualTo(2));
        Assert.That(hits[0].Amount, Is.EqualTo(60f));
        Assert.That(hits[1].Amount, Is.EqualTo(40f));
        Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(2));
        Assert.That(_events.Count<EnemyStatusChanged>(), Is.EqualTo(1));
        Assert.That(Resolve(AxeHitKind.Skill, enemy.Id), Is.EqualTo(DamageResult.None));
        Assert.That(Resolve(AxeHitKind.Additional, -1), Is.EqualTo(DamageResult.None));
        Assert.That(_kills, Is.EqualTo(1));
        Assert.That(_lastKillAt, Is.EqualTo(1f));
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        var deaths = new EnemyDeath[Capacity];
        Assert.That(_enemies.DrainDeaths(deaths), Is.EqualTo(1));
        Assert.That(_enemies.DrainDeaths(deaths), Is.Zero);
        Assert.That(_enemies.DrainKills(), Is.EqualTo(1));
        Assert.That(_enemies.DrainXp(), Is.EqualTo(12f));
        Assert.That(_enemies.DrainXp(), Is.Zero);
    }

    [Test]
    public void DistinctAxeKills_IncludeZeroXpSummon_ExcludeOtherDamage()
    {
        EnemyAgent ordinary = _enemies.Spawn(Husk, Vector3.UnitX);
        EnemyAgent summon = _enemies.SpawnSummon(Husk, Vector3.UnitZ);
        EnemyAgent other = _enemies.Spawn(Husk, -Vector3.UnitX);

        _now = 3.25f;
        Assert.That(Resolve(AxeHitKind.Additional, ordinary.Id).Killed, Is.True);
        Assert.That(_enemies.DrainXp(), Is.EqualTo(12f));
        Assert.That(Resolve(AxeHitKind.Skill, summon.Id).Killed, Is.True);
        Assert.That(_enemies.DrainXp(), Is.Zero);
        Assert.That(_kills, Is.EqualTo(2));
        Assert.That(_lastKillAt, Is.EqualTo(_now));

        _enemies.ApplyDamage(other.Id, 100f, 4f, _player);
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(3));
        Assert.That(_kills, Is.EqualTo(2));
    }

    [Test]
    public void LethalReturn_CreditsOnlyBossWhenItsSummonAlsoDies()
    {
        EnemyAgent boss = _enemies.SpawnBoss(Boss, Vector3.UnitX);
        EnemyAgent summon = _enemies.SpawnSummon(Husk, Vector3.UnitZ, boss.Id);

        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, boss.Id, 80f).Killed, Is.True);
        Assert.That(summon.IsAlive, Is.False);
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(_kills, Is.EqualTo(1));
        Assert.That(_enemies.DrainXp(), Is.EqualTo(12f));
    }

    [TestCase(AxeHitKind.Additional)]
    [TestCase(AxeHitKind.Skill)]
    public void LandedHits_RespectDamageTaken_RefreshMarkAndExpireSlow(AxeHitKind first)
    {
        EnemyAgent enemy = _enemies.Spawn(Husk, Vector3.UnitX);
        enemy.DamageTaken.Base = 0.5f;
        Assert.That(Resolve(first, enemy.Id, 20f).Applied, Is.EqualTo(10f));
        Assert.That(MarkRemaining(enemy), Is.EqualTo(4f));
        Step(1f);
        Assert.That(MarkRemaining(enemy), Is.EqualTo(3f));

        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, enemy.Id, 20f).Applied, Is.EqualTo(15f));
        Assert.That(MarkRemaining(enemy), Is.EqualTo(4f));
        Assert.That(enemy.CrowdControl.SlowFraction, Is.EqualTo(0.25f));
        Step(1.5f);
        Assert.That(enemy.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(MarkRemaining(enemy), Is.EqualTo(2.5f));
        Step(2.5f);
        Assert.That(_enemies.IsMarked(enemy.Id), Is.False);
        Assert.That(_kills, Is.Zero);
    }

    [Test]
    public void ZeroDamageTaken_DoesNotRefreshMarkOrSlow()
    {
        EnemyAgent enemy = _enemies.Spawn(Husk, Vector3.UnitX);
        _enemies.Mark(enemy.Id, 1f);
        enemy.DamageTaken.Base = 0f;
        _events.Clear();

        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, enemy.Id), Is.EqualTo(DamageResult.None));
        Assert.That(MarkRemaining(enemy), Is.EqualTo(1f));
        Assert.That(enemy.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(_events.Count<EnemyStatusChanged>(), Is.Zero);
        Assert.That(_kills, Is.Zero);
    }

    [Test]
    public void RaisedGuard_StopsReturnDamageAndStatuses()
    {
        EnemyAgent guard = _enemies.Spawn(Guard, 6f * Vector3.UnitZ);
        Step(0.1f);
        Assert.That(guard.IsVulnerable, Is.False);

        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, guard.Id).Blocked, Is.True);
        Assert.That(_events.Single<EnemyDamaged>().Blocked, Is.True);
        AssertProtected(guard);
    }

    [Test]
    public void VulnerableBoss_TakesReturnDamageAndMarkButResistsSlow()
    {
        EnemyAgent boss = _enemies.SpawnBoss(Boss, Vector3.UnitX);

        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, boss.Id, 10f).Applied, Is.EqualTo(15f));
        Assert.That(MarkRemaining(boss), Is.EqualTo(4f));
        Assert.That(boss.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(_kills, Is.Zero);
    }

    [Test]
    public void BossPhaseBeat_BlocksLethalContactAndPreservesFeedback()
    {
        EnemyAgent boss = _enemies.SpawnBoss(Boss, 4f * Vector3.UnitX);
        _enemies.ApplyDamage(boss.Id, 60f, 0f, _player);
        Step(0.1f);
        Assert.That(((BossBehaviour)boss.Behaviour).IsInBeat, Is.True);
        _events.Clear();

        _axes.TryThrow(Vector3.Zero, boss.Position, 100f, _now);
        _axes.Tick(0.6f, _now + 0.6f, Vector3.Zero, _player, _enemies, null);
        Assert.That(_events.Single<AxeHit>().Amount, Is.Zero);
        Assert.That(_events.Single<EnemyDamaged>().Blocked, Is.True);
        Assert.That(boss.Health.Current, Is.EqualTo(40f));
        AssertProtected(boss);
    }

    [Test]
    public void ShiningShell_ReflectsOverlappingContactsOnceWithoutStatuses()
    {
        EnemyAgent shell = _enemies.Spawn(Glassback, 6f * Vector3.UnitX);
        _player.Targeter.Focus(shell.Id);
        _player.Tick(0.125f, _now, new WorldSnapshot(Capacity), _enemies.Registry.Alive, Vector3.UnitX);
        var chaser = (ChaserBehaviour)shell.Behaviour;
        for (int i = 0; i < 10 && chaser.State != ChaserState.Shine; i++)
        {
            Step(0.125f);
        }

        Assert.That(chaser.State, Is.EqualTo(ChaserState.Shine));
        Assert.That(Resolve(AxeHitKind.OrdinaryReturn, shell.Id).Blocked, Is.True);
        Assert.That(Resolve(AxeHitKind.Skill, shell.Id).Blocked, Is.True);
        Step(0.125f);
        Assert.That(_events.Single<EnemyReflected>().Id, Is.EqualTo(shell.Id));
        AssertProtected(shell);
    }

    [Test]
    public void PhysicalSweep_RevealsAndMarksHiddenStalkerWithoutChangingAim()
    {
        EnemyAgent hidden = _enemies.Spawn(Stalker, 3f * Vector3.UnitX);
        Step(0.1f);
        Step(0.5f);
        Assert.That(hidden.IsHidden, Is.True);
        EnemyAgent aimed = _enemies.Spawn(Husk, 6f * Vector3.UnitX);
        _player.Tick(0.125f, _now, new WorldSnapshot(Capacity), _enemies.Registry.Alive, Vector3.UnitX);
        Assert.That(_player.Targeter.CurrentTargetId, Is.EqualTo(aimed.Id));

        _axes.TryThrow(Vector3.Zero, aimed.Position, 10f, _now);
        _axes.Tick(1f, _now + 1f, Vector3.Zero, _player, _enemies, null);
        Assert.That(hidden.IsHidden, Is.False);
        Assert.That(MarkRemaining(hidden), Is.EqualTo(4f));
        Assert.That(_player.Targeter.CurrentTargetId, Is.EqualTo(aimed.Id));
        Assert.That(_player.LastThrowTargetId, Is.Zero, "A sweep cannot record a throw on the player's behalf.");
    }

    [Test]
    public void ReturnAndLethalFollowUp_AllocateNothingAfterWarmup()
    {
        Build(new SilentEvents());
        EnemyAgent enemy = _enemies.Spawn(Husk, Vector3.UnitX);
        var deaths = new EnemyDeath[Capacity];
        AllocationAssert.None(() =>
        {
            enemy.Health.Reset();
            Resolve(AxeHitKind.OrdinaryReturn, enemy.Id, 10f);
            Resolve(AxeHitKind.Skill, enemy.Id);
            _enemies.DrainDeaths(deaths);
        }, iterations: 1000);
        Assert.That(_kills, Is.EqualTo(1001), "One kill per iteration, including warm-up.");
    }

    private void AssertProtected(EnemyAgent target)
    {
        Assert.That(_enemies.IsMarked(target.Id), Is.False);
        Assert.That(target.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(_events.Count<EnemyStatusChanged>(), Is.Zero);
        Assert.That(_events.Count<EnemyDied>(), Is.Zero);
        Assert.That(_kills, Is.Zero);
    }

    private DamageResult Resolve(AxeHitKind kind, int id, float damage = 100f) =>
        _axes.HitResolver.Resolve(kind, id, damage, _now, _player, _enemies);

    private float MarkRemaining(EnemyAgent enemy) => enemy.CrowdControl.Remaining(_enemies.Statuses.Marked);

    private void Step(float dt)
    {
        _now += dt;
        _enemies.Ingest(new WorldSnapshot(Capacity), now: _now);
        _enemies.Tick(new EnemyTickContext(dt, _now, _player, _intents, _events, _projectiles, _enemies, _lanes));
    }

    private void Build(IDomainEvents events)
    {
        _kills = 0;
        _now = 0f;
        _intents = new RecordingIntents();
        var character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3f, 0.06f, 0.08f, 720f), new TargetingSpec(12f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 10f, 2f, 8f, 360f, 0.4f,
                shotRadius: 0.3f, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));
        var body = new ContentId("enemy.boss_body");
        var boss = new BossSpec(Boss, body, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.5f) }, 1.5f);
        var catalog = new ContentCatalog(new[] { character }, new[]
        {
            Enemy(Husk, EnemyBehaviourKind.Static),
            Enemy(body, EnemyBehaviourKind.Boss),
            Enemy(Guard, EnemyBehaviourKind.Bulwark, bulwark: new BulwarkSpec(60f, 75f, 45f)),
            Enemy(Glassback, EnemyBehaviourKind.Chaser,
                shine: new ShineSpec(0.5f, 2f, 1f, 4f, 12f, 2f, 6f, 14f, 0.8f, 0.3f, 0.4f)),
            Enemy(Stalker, EnemyBehaviourKind.Stalker,
                stalker: new StalkerSpec(3f, 0.4f, 4f, 110f, 5f, 18f, 0.6f, 1.5f, 3f)),
        }, bosses: new[] { boss });
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _projectiles = new ProjectileSystem(events, Capacity);
        _lanes = new LaneSystem(events);
        _player = new PlayerCombat(character, events, _intents, Capacity);
        var stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        stats.AxeReturnDamage.Base = 1.5f;
        stats.AxeReturnSlow.Base = 0.25f;
        _axes = new AxeSystem(events, stats, character.Weapon, now =>
        {
            _kills++;
            _lastKillAt = now;
        });
    }

    private static EnemySpec Enemy(ContentId id, EnemyBehaviourKind kind, BulwarkSpec bulwark = null,
        ShineSpec shine = null, StalkerSpec stalker = null) =>
        new(id, new LocKey($"{id.Value}.name"), 100f, 2f, 1, 4, 12f, false, 8f, 1.5f, 0.6f, 0.8f, 30f,
            kind, bulwark: bulwark, shine: shine, stalker: stalker, isLight: kind == EnemyBehaviourKind.Static);
}
