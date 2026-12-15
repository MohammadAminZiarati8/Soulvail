using System;
using System.Linq;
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

namespace Soulvail.Tests.Core.Effects;

[TestFixture]
public sealed class WhirlingAxesTests
{
    private const int Capacity = 10;
    private static readonly ContentId Light = new("enemy.frog");
    private static readonly ContentId Heavy = new("enemy.bullfrog");
    private static readonly ContentId Elite = new("enemy.elite");
    private static readonly ContentId Boss = new("boss.test");
    private static readonly Vector3 Target = Vector3.UnitX * 8f;
    private readonly WhirlingAxes _effect = new();
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private CharacterSpec _character;
    private PlayerCombat _player;
    private PlayerStats _stats;
    private EnemySystem _enemies;
    private SimulatedClock _clock;
    private AxeSystem _axes;
    private WhirlingAxesHandler _spin;
    private int _kills;

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    [Test]
    public void ManualCastNeedsNoAutoCount_GuardRefusesSecondCastWithoutSpendingCooldown()
    {
        var registry = new EffectRegistry();
        registry.Register<WhirlingAxes>(_spin);
        var runner = new SkillRunner(registry, _player.Blackboard, _events);
        var skill = new ContentId("skill.whirling-axes");
        var trigger = new TriggerClause(TriggerField.EligibleEnemiesWithin2_5m, TriggerComparison.AtLeast, 2f);
        runner.Add(new SkillSpec(skill, new LocKey("skill.whirling-axes.name"), new LocKey("skill.whirling-axes.desc"),
            SkillKind.Active, Array.Empty<IEffect>(), new ActiveSpec(12f,
                new TriggerSpec(new[] { trigger }), new IEffect[] { _effect })));
        Cast();
        Assert.That(runner.CastNow(skill, 0f), Is.False);
        Assert.That(runner.IsReady(0), Is.True);
        _spin.Clear();
        Assert.That(runner.CastNow(skill, 0f), Is.True);
        Assert.That(runner.IsReady(0), Is.False);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
    }

    [Test]
    public void CombatDoesNotStartDrawDuringSpin_StandingStillResumesOrdinaryCadence()
    {
        _enemies.Spawn(Heavy, 5f * Vector3.UnitX);
        var snapshot = new WorldSnapshot(Capacity);
        Cast();
        Step(0.5f);
        Step(1f);
        Assert.That(_events.Count<PlayerAttacked>(), Is.Zero);
        snapshot.MoveInput = Vector2.UnitX;
        Step(0.1f);
        Assert.That(_events.Count<PlayerAttacked>(), Is.Zero);
        snapshot.MoveInput = Vector2.Zero;
        Step(0.1f);
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(1));
        Assert.That(_events.Count<AxeThrown>(), Is.Zero);
        Step(0.41f);
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));

        void Step(float dt)
        {
            _clock.Now += dt;
            _player.Tick(dt, _clock.Now, snapshot, _enemies.Registry.Alive, Vector3.UnitZ);
            _spin.Tick(dt);
        }
    }

    [Test]
    public void HeldPair_ReservesBothUntilCompletion_ThenOnlyTwoCanLaunch()
    {
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Cast();
        Assert.That(_events.Count<AxeCaught>(), Is.Zero);
        Tick(1.499f);
        Assert.That(_spin.CanCast(_effect), Is.False);
        _spin.Apply(_effect, this);
        Assert.That(_axes.IsWhirling, Is.True);
        Assert.That(_axes.InHand, Is.Zero);
        Assert.That(_axes.TryThrow(Vector3.Zero, Target, 6f, _clock.Now), Is.False);
        Assert.That(ThrowPair(), Is.Zero);
        Assert.That(_events.Count<AxeThrown>(), Is.Zero);
        Tick(0.001f);
        Assert.That(_events.Of<WhirlingAxesChanged>().Select(e => e.IsActive), Is.EqualTo(new[] { true, false }));
        Assert.That(_axes.IsWhirling, Is.False);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Assert.That(ThrowPair(), Is.EqualTo(2));
        _spin.Clear();
        Assert.That(_axes.TryThrow(Vector3.Zero, Target, 6f, _clock.Now), Is.False);
        Assert.That(ThrowPair(), Is.Zero);
        Assert.That(_axes.InFlight.Length, Is.EqualTo(2));
    }

    [TestCase(AxePass.Out)]
    [TestCase(AxePass.Hover)]
    [TestCase(AxePass.Back)]
    public void Recall_RetiresOnlyLiveIdsWithoutAnotherHit(AxePass pass)
    {
        if (pass == AxePass.Hover)
        {
            _stats.LongArcHoverHits.Base = 2f;
            _stats.LongArcHoverSeconds.Base = 0.5f;
        }

        Assert.That(ThrowPair(), Is.EqualTo(2));
        int left = _axes.InFlight[0].Id;
        int right = _axes.InFlight[1].Id;
        Vector3 wall = _axes.InFlight[0].TurnPoint * 0.5f;
        if (pass == AxePass.Hover)
        {
            Fly(0.6f, (_, end) => end.Z > 0f ? wall : null);
            Assert.That(_axes.InFlight[1].Pass, Is.EqualTo(AxePass.Out));
        }
        else
        {
            Fly(pass == AxePass.Out ? 0.2f : 1f);
        }

        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(pass));
        EnemyAgent enemy = _enemies.Spawn(Light, wall);
        Cast();
        Assert.That(_axes.InFlight.Length, Is.Zero);
        Fly(3f);
        Fly(3f);
        Tick(3f);
        Assert.That(enemy.Health.Current, Is.EqualTo(100f));
        Assert.That(_events.Count<AxeHit>(), Is.Zero);
        Assert.That(_events.Count<AxeHoverEnded>(), Is.Zero);
        Assert.That(_events.Of<AxeCaught>().Select(e => e.Id), Is.EqualTo(new[] { left, right }));
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].Id, Is.GreaterThan(right));
    }

    [Test]
    public void OneAlreadyCaught_RecallRetiresOnlyItsReturningPartner()
    {
        Assert.That(ThrowPair(), Is.EqualTo(2));
        int near = _axes.InFlight[0].Id;
        int far = _axes.InFlight[1].Id;
        Fly(1f, (_, end) => end.Z > 0f ? end * 0.25f : null);
        Fly(0.3f);
        Assert.That(_events.Single<AxeCaught>().Id, Is.EqualTo(near));
        Assert.That(_axes.InHand, Is.EqualTo(1));
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Cast();
        Tick(1.5f);
        Fly(2f);
        Assert.That(_events.Of<AxeCaught>().Select(e => e.Id), Is.EqualTo(new[] { near, far }));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    [Test]
    public void SpinNeitherAdvancesNorResetsSplitter_AndDoesNotInheritHeavyDamage()
    {
        _stats.SplitterEvery.Base = 3f;
        _stats.SplitterDamageBonus.Base = 1.5f;
        _stats.AxeReturnDamage.Base = 1.5f;
        _stats.AxeReturnSlow.Base = 0.25f;
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Cast();
        Tick(1.5f);
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].IsHeavy, Is.False);
        _axes.Recall();
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].IsHeavy && _axes.InFlight[1].IsHeavy, Is.True);
        EnemyAgent enemy = _enemies.Spawn(Heavy, Vector3.UnitX);
        Cast();
        Tick(1.5f);
        Assert.That(enemy.Health.Current, Is.EqualTo(85.6f).Within(0.001f));
        Assert.That(enemy.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].IsHeavy, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InterruptTwice_DropsPendingPulsesAndReleasesOnce(bool stageClear)
    {
        _enemies.Spawn(Light, Vector3.Zero);
        Cast();
        Tick(0.5f);
        _spin.Remove(_effect, new object());
        Assert.That(_spin.State.IsActive, Is.True);
        for (int i = 0; i < 2; i++)
        {
            if (stageClear)
            {
                _axes.Clear();
            }
            else
            {
                _spin.Remove(_effect, this);
            }
        }

        Tick(10f);
        Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(1));
        Assert.That(_events.Count<WhirlingAxesChanged>(), Is.EqualTo(2));
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Cast();
        Tick(0.49f);
        Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(1));
    }

    [Test]
    public void Guard_RequiresPairAndLivingCaster_DeathCancelsPendingDamage()
    {
        _stats.AxeCarry.Base = 1f;
        Assert.That(_spin.CanCast(_effect), Is.False);
        _stats.AxeCarry.Base = 2f;
        _enemies.Spawn(Heavy, Vector3.Zero);
        Cast();
        _player.Health.ApplyDamage(100f, 0f);
        Tick(2f);
        Assert.That(_spin.State.IsActive, Is.False);
        Assert.That(_spin.CanCast(_effect), Is.False);
        Assert.That(_events.Count<EnemyDamaged>(), Is.Zero);
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    [TestCase(3)]
    [TestCase(4)]
    public void HitsAreDistinctAndEvenlySpaced_UsingCurrentWeaponDamage(int hits)
    {
        _stats.WhirlingAxesExtraHits.Base = hits - 3;
        EnemyAgent target = _enemies.Spawn(Heavy, Vector3.Zero);
        Cast();
        _stats.WhirlingAxesExtraHits.Base = 0f;
        float interval = 1.5f / hits;
        for (int i = 1; i <= hits; i++)
        {
            Tick(interval - 0.01f);
            Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(i - 1));
            _player.Weapon.Damage.Base = 10f * i;
            Tick(0.01f);
            Tick(0f);
            Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(i));
            Assert.That(_events.Of<EnemyDamaged>()[i - 1].Amount, Is.EqualTo(8f * i));
            Assert.That(_spin.State.IsActive, Is.EqualTo(i < hits));
            Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Marked), Is.EqualTo(4f));
        }
    }

    [Test]
    public void CurrentPosition_FollowsBetweenHits_InclusiveXZRadiusExcludesTriggerBand()
    {
        Vector3 next = new(7f, 9f, -3f);
        EnemyAgent old = _enemies.Spawn(Heavy, Vector3.Zero);
        EnemyAgent edge = _enemies.Spawn(Heavy, next + new Vector3(0f, -9f, 2f));
        EnemyAgent outside = _enemies.Spawn(Light, next + (2.001f * Vector3.UnitZ));
        EnemyAgent trigger = _enemies.Spawn(Light, next + (2.5f * Vector3.UnitX));
        Cast();
        Tick(0.5f);
        _player.Blackboard.PlayerPosition = next;
        Tick(0.2f);
        Assert.That(_spin.State.Position, Is.EqualTo(next));
        Assert.That(_spin.State.ElapsedSeconds, Is.EqualTo(0.7f).Within(0.0001f));
        Tick(2f);
        Assert.That(_events.Of<EnemyDamaged>().Select(e => e.Id), Is.EqualTo(new[] { old.Id, edge.Id, edge.Id }));
        Assert.That(_enemies.IsMarked(outside.Id) || _enemies.IsMarked(trigger.Id), Is.False);
        Assert.That(_intents.Knockbacks, Is.Empty);
    }

    [TestCase(3)]
    [TestCase(4)]
    public void CatchUp_HitsAllDeadlinesButPushesEachLightOnceFromCurrentXZ(int hits)
    {
        _stats.WhirlingAxesExtraHits.Base = hits - 3;
        Vector3 origin = new(2f, 7f, -4f);
        _player.Blackboard.PlayerPosition = origin;
        EnemyAgent coincident = _enemies.Spawn(Light, origin - Vector3.UnitY);
        EnemyAgent radial = _enemies.Spawn(Light, origin + new Vector3(0.75f, 0f, -1f));
        EnemyAgent edge = _enemies.Spawn(Light, origin - (2f * Vector3.UnitX));
        Cast();
        Tick(4f);
        Tick(4f);
        Assert.That(_events.Count<EnemyDamaged>(), Is.EqualTo(3 * hits));
        Assert.That(_intents.Knockbacks.Count, Is.EqualTo(3));
        CheckPush(0, coincident, Vector2.UnitY, 2.5f);
        CheckPush(1, radial, new Vector2(0.6f, -0.8f), 1.25f);
        CheckPush(2, edge, -Vector2.UnitX, 0.5f);
    }

    [Test]
    public void NonLightEliteAndBoss_ResistPush_ProtectedTargetsResistDamageAndMark()
    {
        EnemyAgent heavy = _enemies.Spawn(Heavy, Vector3.UnitX);
        EnemyAgent elite = _enemies.Spawn(Elite, Vector3.UnitX);
        EnemyAgent boss = _enemies.SpawnBoss(Boss, Vector3.UnitX);
        EnemyAgent protectedLight = _enemies.Spawn(Light, Vector3.UnitX);
        EnemyAgent rejected = _enemies.Spawn(Light, Vector3.UnitX);
        boss.Health.SetExternalInvulnerable(true);
        protectedLight.Health.SetExternalInvulnerable(true);
        rejected.DamageTaken.Base = 0f;
        heavy.DamageTaken.Base = 0.5f;
        Cast();
        Tick(0.5f);
        Assert.That(_events.Of<EnemyDamaged>().Count(e => e.Blocked), Is.EqualTo(2));
        foreach (EnemyAgent enemy in new[] { boss, protectedLight, rejected })
        {
            Assert.That(_enemies.IsMarked(enemy.Id), Is.False);
            Assert.That(enemy.Health.Current, Is.EqualTo(100f));
        }

        boss.Health.SetExternalInvulnerable(false);
        Tick(1f);
        Assert.That(_enemies.IsMarked(boss.Id), Is.True);
        Assert.That(boss.Health.Current, Is.EqualTo(90.4f).Within(0.001f));
        Assert.That(heavy.Health.Current, Is.EqualTo(92.8f).Within(0.001f));
        Assert.That(elite.Health.Current, Is.EqualTo(85.6f).Within(0.001f));
        Assert.That(_intents.Knockbacks, Is.Empty);
    }

    [Test]
    public void SharedResolver_RefreshesMarkAndSettlesOverlappingKillOnce()
    {
        EnemyAgent enemy = _enemies.Spawn(Light, Vector3.Zero);
        _axes.HitResolver.Resolve(AxeHitKind.OrdinaryOutbound, enemy.Id, 92f, 0f, _player, _enemies);
        _enemies.Tick(new EnemyTickContext(1f, 1f, _player, _intents, _events, new ProjectileSystem(_events, Capacity),
            _enemies, new LaneSystem(_events)));
        Assert.That(enemy.CrowdControl.Remaining(_enemies.Statuses.Marked), Is.EqualTo(3f));
        Cast();
        Tick(0.5f);
        Assert.That(enemy.CrowdControl.Remaining(_enemies.Statuses.Marked), Is.EqualTo(4f));
        _intents.Clear();
        Tick(2f);
        _axes.HitResolver.Resolve(AxeHitKind.Skill, enemy.Id, 10f, _clock.Now, _player, _enemies);
        Assert.That(_kills, Is.EqualTo(1));
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(_enemies.DrainKills(), Is.EqualTo(1));
        Assert.That(_enemies.DrainXp(), Is.EqualTo(12f));
        Assert.That(_intents.Knockbacks, Is.Empty);
    }

    [Test]
    public void Hurl_KeepsFlyingAcrossRecallAndCancellation()
    {
        _enemies.Spawn(Heavy, Target);
        var hurl = new HurlSystem(_player, _enemies, _stats, _character, _clock, _events);
        var handler = new HurlHandler(hurl);
        handler.Apply(new Hurl(), this);
        hurl.Tick(0.5f, Vector3.Zero, null);
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Cast();
        Assert.That(hurl.Flight.Position, Is.EqualTo(4f * Vector3.UnitX));
        hurl.Tick(1f, Vector3.Zero, null);
        _spin.Clear();
        Assert.That(hurl.Flight.Phase, Is.EqualTo(HurlPhase.Spin));
        hurl.Tick(3f, Vector3.Zero, null);
        Assert.That(hurl.Flight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    [Test]
    public void WarmedRecallSpinAndKnockback_AllocateNothing()
    {
        Build(new SilentEvents());
        _stats.WhirlingAxesExtraHits.Base = 1f;
        EnemyAgent enemy = _enemies.Spawn(Light, Vector3.UnitX);
        AllocationAssert.None(() =>
        {
            enemy.Health.Reset();
            _intents.Clear();
            ThrowPair();
            _spin.Apply(_effect, this);
            Tick(0.375f);
            Tick(1.125f);
        }, 1000);
        Assert.That(_intents.Knockbacks.Count, Is.EqualTo(2));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    private void CheckPush(int index, EnemyAgent enemy, Vector2 direction, float distance)
    {
        EnemyKnockbackIntent intent = _intents.Knockbacks[index];
        Assert.That(intent.Id, Is.EqualTo(enemy.Id));
        Assert.That(intent.DirectionXZ, Is.EqualTo(direction));
        Assert.That(intent.Distance, Is.EqualTo(distance));
    }

    private void Cast()
    {
        Assert.That(_spin.CanCast(_effect), Is.True);
        _spin.Apply(_effect, this);
        Assert.That(_spin.State.IsActive, Is.True);
    }

    private int ThrowPair() => _axes.TryThrowPair(Vector3.Zero, Target, 6f, _clock.Now);

    private void Fly(float dt, Func<Vector3, Vector3, Vector3?> trace = null)
    {
        _clock.Now += dt;
        _axes.Tick(dt, _clock.Now, Vector3.Zero, _player, _enemies, trace);
    }

    private void Tick(float dt)
    {
        _clock.Now += dt;
        _spin.Tick(dt);
    }

    private void Build(IDomainEvents events)
    {
        _kills = 0;
        _clock = new SimulatedClock();
        _intents = new RecordingIntents();
        _character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 6f, 1f, 8f, 360f, 0.4f, shotRadius: 0.5f,
                firesWhileMoving: false, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));
        var body = new ContentId("enemy.boss_body");
        var boss = new BossSpec(Boss, body, new[] { new BossPhaseSpec(1f) }, 1.5f);
        var catalog = new ContentCatalog(new[] { _character }, new[]
        {
            Enemy(Light), Enemy(Heavy), Enemy(Elite), Enemy(body, EnemyBehaviourKind.Boss),
        }, bosses: new[] { boss });
        _player = new PlayerCombat(_character, events, _intents, Capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(_character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _axes = new AxeSystem(events, _stats, _character.Weapon, _ => _kills++, _intents);
        typeof(PlayerCombat).GetProperty("Axes", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_player, _axes);
        _spin = new WhirlingAxesHandler(_player, _enemies, _stats, _clock, _intents, events);
    }

    private static EnemySpec Enemy(ContentId id, EnemyBehaviourKind kind = EnemyBehaviourKind.Static) =>
        new(id, new LocKey($"{id.Value}.name"), 100f, 2f, 1, 4, 12f, id == Elite, 8f, 1.5f, 0.6f, 0.8f,
            30f, kind, isLight: id == Light);
}
