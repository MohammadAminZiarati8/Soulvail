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

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class SplitterTests
{
    private const int Capacity = 8;
    private const float Damage = 6f;
    private static readonly Vector3 Target = 8f * Vector3.UnitX;
    private static readonly ContentId Light = new("enemy.frog");
    private static readonly ContentId Elite = new("enemy.elite");
    private static readonly ContentId Heavy = new("enemy.bullfrog");
    private static readonly ContentId Boss = new("boss.test");

    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PlayerCombat _player;
    private PlayerStats _stats;
    private EnemySystem _enemies;
    private AxeSystem _axes;
    private float _now;

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    [TestCase(1, 5, 2f)]
    [TestCase(2, 4, 2f)]
    [TestCase(3, 3, 2.5f)]
    public void TwoCycles_BothAxesShareLaunchFlagAndDamage(int rank, int every, float multiplier)
    {
        Rank(rank);
        _enemies.Spawn(Light, Target);
        for (int pair = 1; pair <= 2 * every; pair++)
        {
            _events.Clear();
            _intents.Clear();
            bool heavy = pair % every == 0;
            float factor = heavy ? multiplier : 1f;
            Launch();
            var throws = _events.Of<AxeThrown>();
            Assert.That(throws.Count, Is.EqualTo(2));
            for (int i = 0; i < 2; i++)
            {
                Axe axe = _axes.InFlight[i];
                Assert.That(axe.Id, Is.EqualTo(throws[i].Id));
                Assert.That(throws[i].IsHeavy, Is.EqualTo(heavy), $"Pair {pair}, axe {i}");
                Assert.That(axe.IsHeavy, Is.EqualTo(heavy));
                Assert.That(axe.DamageMultiplier, Is.EqualTo(factor));
            }

            Finish();
            foreach (AxeThrown axe in throws)
            {
                var hits = _events.Of<AxeHit>().Where(hit => hit.Id == axe.Id);
                Assert.That(hits.Select(hit => hit.Pass), Is.EqualTo(new[] { AxePass.Out, AxePass.Back }));
                Assert.That(hits.Select(hit => hit.Amount), Is.All.EqualTo(Damage * factor));
            }

            Assert.That(_intents.Knockbacks.Count, Is.EqualTo(heavy ? 4 : 0));
            Assert.That(_events.Count<AxeTurned>(), Is.EqualTo(2));
            Assert.That(_events.Count<AxeCaught>(), Is.EqualTo(2));
        }
    }

    [Test]
    public void UnlearnedPairs_EarnNothingAndStayOrdinaryWhenLearningInFlight()
    {
        OrdinaryPairs(6);
        Launch();
        Rank(1);
        _enemies.Spawn(Light, Target);
        Finish();
        Assert.That(_events.Of<AxeHit>().Select(hit => hit.Amount), Is.All.EqualTo(Damage));
        Assert.That(_intents.Knockbacks, Is.Empty);
        OrdinaryPairs(4);
        Launch();
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
    }

    [TestCase(1, 1)]
    [TestCase(2, 0)]
    [TestCase(4, 0)]
    public void Upgrade_CarriesEarnedPairsAndPaysAtMostOnce(int earned, int remaining)
    {
        Rank(1);
        OrdinaryPairs(earned);
        Rank(3);
        OrdinaryPairs(remaining);
        Launch();
        Assert.That(_axes.InFlight[0].DamageMultiplier, Is.EqualTo(2.5f));
        Finish();
        OrdinaryPairs(2);
        Launch();
        Assert.That(_axes.InFlight[1].IsHeavy, Is.True);
    }

    [Test]
    public void SinglesAndFailedRequests_NeverSpendOrAdvanceTheNextHeavyPair()
    {
        ReadyHeavy();
        Assert.That(_axes.TryThrow(Vector3.Zero, Target, Damage, _now), Is.True);
        Assert.That(_axes.InHand, Is.EqualTo(1));
        Assert.That(_axes.TryThrowPair(Vector3.Zero, Target, Damage, _now), Is.Zero);
        Assert.That(_axes.TryThrow(Vector3.Zero, Target, Damage, _now), Is.True);
        Assert.That(_axes.TryThrowPair(Vector3.Zero, Target, Damage, _now), Is.Zero);
        Finish();
        _stats.AxeCarry.Base = 1f;
        Assert.That(_axes.TryThrowPair(Vector3.Zero, Target, Damage, _now), Is.EqualTo(1));
        Assert.That(_axes.InFlight[0].TurnPoint, Is.EqualTo(Target));
        Finish(expectedInHand: 1);
        Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.EqualTo(new[] { false, false, false }));
        _stats.AxeCarry.Base = 2f;
        Launch();
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
    }

    [Test]
    public void MovementCancelsDraw_OnlyTheSuccessfulReleaseConsumesTheHeavyPair()
    {
        ReadyHeavy();
        typeof(PlayerCombat).GetProperty("Axes", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_player, _axes);
        _enemies.Spawn(Light, Vector3.UnitX);
        var snapshot = new WorldSnapshot(Capacity);
        Step();
        Assert.That(_player.Weapon.IsSwinging, Is.True);
        snapshot.MoveInput = Vector2.UnitX;
        for (int i = 0; i < 150; i++)
        {
            Step();
        }

        Assert.That(_events.Count<AxeThrown>(), Is.Zero);
        snapshot.MoveInput = Vector2.Zero;
        Step();
        Step();
        Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.EqualTo(new[] { true, true }));

        void Step()
        {
            _now += 0.01f;
            _player.Tick(0.01f, _now, snapshot, _enemies.Registry.Alive, Vector3.UnitZ);
        }
    }

    [Test]
    public void LongArc_EachLandedHitPushesFromLiveHandAndOnlyReturnGetsCleaving()
    {
        ReadyHeavy();
        LongArcTests.Learn(_stats, 4);
        _stats.AxeReturnDamage.Base = 1.5f;
        _stats.AxeReturnSlow.Base = 0.25f;
        var position = new Vector3(10f, 20f, 0f);
        EnemyAgent enemy = _enemies.Spawn(Light, position);
        Assert.That(_axes.TryThrowPair(Vector3.Zero, position, 8f, _now), Is.EqualTo(2));
        Tick(1.25f);
        var hand = new Vector3(7f, 0f, 4f);
        Tick(0.5f, hand);
        Assert.That(enemy.CrowdControl.SlowFraction, Is.Zero);
        Tick(1f, hand);
        Assert.That(enemy.CrowdControl.SlowFraction, Is.EqualTo(0.25f));
        Assert.That(_enemies.IsMarked(enemy.Id), Is.True);
        foreach (AxeThrown axe in _events.Of<AxeThrown>())
        {
            var hits = _events.Of<AxeHit>().Where(hit => hit.Id == axe.Id);
            Assert.That(hits.Select(hit => hit.Pass),
                Is.EqualTo(new[] { AxePass.Out, AxePass.Hover, AxePass.Hover, AxePass.Back }));
            Assert.That(hits.Select(hit => hit.Amount), Is.EqualTo(new[] { 20f, 20f, 20f, 30f }));
        }

        Assert.That(_intents.Knockbacks.Count, Is.EqualTo(8));
        for (int i = 0; i < 8; i++)
        {
            EnemyKnockbackIntent intent = _intents.Knockbacks[i];
            Assert.That(intent.Id, Is.EqualTo(enemy.Id));
            Assert.That(intent.Distance, Is.EqualTo(1f));
            Assert.That(intent.DirectionXZ, Is.EqualTo(i < 2 ? Vector2.UnitX : new Vector2(0.6f, -0.8f)));
        }
    }

    [Test]
    public void CoverTurn_UpgradeAndFirstCatchPreserveBothHeavySnapshots()
    {
        Rank(1);
        OrdinaryPairs(4);
        _events.Clear();
        LongArcTests.Learn(_stats, 4);
        Launch();
        int near = _axes.InFlight[0].Id;
        int far = _axes.InFlight[1].Id;
        Vector3 wall = _axes.InFlight[0].TurnPoint * 0.4f;
        _enemies.Spawn(Light, wall);
        _enemies.Spawn(Light, _axes.InFlight[1].TurnPoint);
        Tick(0.6f, trace: (_, end) => end.Z > 0f ? wall : null);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_axes.InFlight[1].Pass, Is.EqualTo(AxePass.Out));
        Rank(3);
        Tick(0.92f);
        Assert.That(_events.Single<AxeCaught>().Id, Is.EqualTo(near));
        Axe partner = _axes.InFlight[0];
        Assert.That(partner.Id, Is.EqualTo(far));
        Assert.That(partner.Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(partner.IsHeavy, Is.True);
        Assert.That(partner.DamageMultiplier, Is.EqualTo(2f));
        Assert.That(_axes.TryThrowPair(Vector3.Zero, Target, Damage, _now), Is.Zero);
        Tick(0.5f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
        Tick(1.25f);
        Assert.That(_events.Of<AxeTurned>().Select(turn => turn.Id), Is.EqualTo(new[] { near, far }));
        Assert.That(_events.Of<AxeCaught>().Select(caught => caught.Id), Is.EqualTo(new[] { near, far }));
        Assert.That(_events.Of<AxeHit>().Select(hit => hit.Amount), Is.All.EqualTo(12f));
        Assert.That(_events.Of<AxeHit>().Count(hit => hit.Pass == AxePass.Hover), Is.EqualTo(4));
        OrdinaryPairs(2);
        Launch();
        Assert.That(_axes.InFlight[1].DamageMultiplier, Is.EqualTo(2.5f));
    }

    [Test]
    public void EliteBossAndOtherNonLightTargets_TakeDamageWithoutDisplacement()
    {
        ReadyHeavy();
        EnemyAgent elite = _enemies.Spawn(Elite, Target);
        EnemyAgent boss = _enemies.SpawnBoss(Boss, Target);
        EnemyAgent other = _enemies.Spawn(Heavy, Target);
        Launch();
        Finish();
        foreach (EnemyAgent enemy in new[] { elite, boss, other })
        {
            Assert.That(enemy.Health.Current, Is.EqualTo(940f));
        }

        Assert.That(_intents.Knockbacks, Is.Empty);
    }

    [Test]
    public void BlockedRejectedAndLethalHeavyHits_DoNotPush()
    {
        ReadyHeavy();
        EnemyAgent blocked = _enemies.Spawn(Light, Target);
        blocked.Health.SetExternalInvulnerable(true);
        EnemyAgent rejected = _enemies.Spawn(Light, Target);
        rejected.DamageTaken.Base = 0f;
        EnemyAgent killed = _enemies.Spawn(Light, Target);
        _enemies.ApplyDamage(killed.Id, 999f, _now, _player);
        Launch();
        Finish();
        Assert.That(_events.Of<EnemyDamaged>().Count(hit => hit.Blocked), Is.EqualTo(4));
        Assert.That(rejected.Health.Current, Is.EqualTo(1000f));
        Assert.That(killed.IsAlive, Is.False);
        Assert.That(_intents.Knockbacks, Is.Empty);
    }

    [Test]
    public void CoincidentXZ_UsesStableUnitDirection()
    {
        ReadyHeavy();
        _enemies.Spawn(Light, Vector3.UnitY);
        Launch();
        Finish();
        Assert.That(_intents.Knockbacks.Count, Is.EqualTo(4));
        Assert.That(_intents.Knockbacks.Select(push => push.DirectionXZ), Is.All.EqualTo(Vector2.UnitY));
    }

    [Test]
    public void RecallAndSkillHit_PreserveProgress_ClearDiscardsIt()
    {
        Rank(3);
        Launch();
        _axes.Recall();
        Tick(2f);
        Assert.That(_events.Count<AxeCaught>(), Is.Zero);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        EnemyAgent enemy = _enemies.Spawn(Light, Target);
        _axes.HitResolver.Resolve(AxeHitKind.Skill, enemy.Id, Damage, _now, _player, _enemies);
        OrdinaryPairs(1);
        Launch();
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
        Finish();
        OrdinaryPairs(1);
        Launch();
        _axes.Clear();
        Assert.That(_axes.InFlight.Length, Is.Zero);
        OrdinaryPairs(2);
        Launch();
        Assert.That(_axes.InFlight[0].IsHeavy, Is.True);
    }

    [Test]
    public void WarmedCycles_WithHoverAndKnockback_AllocateNothing()
    {
        Build(new SilentEvents());
        Rank(3);
        LongArcTests.Learn(_stats, 4);
        EnemyAgent enemy = _enemies.Spawn(Light, 10f * Vector3.UnitX);
        AllocationAssert.None(() =>
        {
            enemy.Health.Reset();
            _intents.Clear();
            for (int i = 0; i < 3; i++)
            {
                _axes.TryThrowPair(Vector3.Zero, enemy.Position, Damage, _now);
                Tick(1.25f);
                Tick(0.5f);
                Tick(1.25f);
            }
        });
        Assert.That(_intents.Knockbacks.Count, Is.EqualTo(8));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    private void Rank(int rank)
    {
        _stats.SplitterEvery.Base = 6 - rank;
        _stats.SplitterDamageBonus.Base = rank == 3 ? 1.5f : 1f;
    }

    private void ReadyHeavy()
    {
        Rank(3);
        OrdinaryPairs(2);
        _events.Clear();
    }

    private void OrdinaryPairs(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Launch();
            foreach (Axe axe in _axes.InFlight)
            {
                Assert.That(axe.IsHeavy, Is.False);
            }

            Finish();
        }
    }

    private void Launch() => Assert.That(_axes.TryThrowPair(Vector3.Zero, Target, Damage, _now), Is.EqualTo(2));

    private void Finish(int expectedInHand = 2)
    {
        Tick(2f);
        Tick(2f);
        Assert.That(_axes.InHand, Is.EqualTo(expectedInHand));
    }

    private void Tick(float dt, Vector3 hand = default, Func<Vector3, Vector3, Vector3?> trace = null)
    {
        _now += dt;
        _axes.Tick(dt, _now, hand, _player, _enemies, trace);
    }

    private void Build(IDomainEvents events)
    {
        _now = 0f;
        _intents = new RecordingIntents();
        var character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, Damage, 0.8333f, 8f, 360f, 0f,
                shotRadius: 0.5f, firesWhileMoving: false, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));
        var body = new ContentId("enemy.boss_body");
        var boss = new BossSpec(Boss, body, new[] { new BossPhaseSpec(1f) }, 1.5f);
        var catalog = new ContentCatalog(new[] { character }, new[]
        {
            Enemy(Light), Enemy(Elite), Enemy(Heavy), Enemy(body, EnemyBehaviourKind.Boss),
        }, bosses: new[] { boss });
        _player = new PlayerCombat(character, events, _intents, Capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _axes = new AxeSystem(events, _stats, character.Weapon, intents: _intents);
    }

    private static EnemySpec Enemy(ContentId id, EnemyBehaviourKind kind = EnemyBehaviourKind.Static) =>
        new(id, new LocKey($"{id.Value}.name"), 1000f, 2f, 1, 4, 12f, id == Elite, 8f, 1.5f, 0.6f, 0.8f,
            30f, kind, isLight: id == Light);
}
