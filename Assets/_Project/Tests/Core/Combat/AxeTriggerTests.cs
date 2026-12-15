using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
[Category("AxeMasterTriggers")]
public sealed class AxeTriggerTests
{
    private const int Capacity = 8;
    private const float Dt = 0.01f;
    private PlayerCombat _player;
    private EnemyRegistry _enemies;
    private WorldSnapshot _snapshot;
    private float _now;

    private CombatBlackboard Board => _player.Blackboard;

    [SetUp]
    public void SetUp()
    {
        var character = new CharacterSpec(
            new ContentId("character.beastmaster"), new LocKey("character.beastmaster.name"),
            new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(5f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 6f, 0.8333f, 8f, 360f, 0f,
                shotRadius: 0.5f, firesWhileMoving: false, axeSpeed: 14f, axeCarry: 2, axeHitsPerPass: 3),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Charge, 6f, 0.22f, 2.5f, 0.15f, 0f, 0f, 0.05f),
            null, 0.5f);
        _player = new PlayerCombat(character, new SilentEvents(), new RecordingIntents(), Capacity);
        _enemies = new EnemyRegistry(Capacity);
        _snapshot = new WorldSnapshot(Capacity) { PlayerPosition = new Vector3(3f, 0f, -4f) };
        _now = 0f;
    }

    [Test]
    public void LiveReach_CountsTheEdgeAndUpdatesBothRangeTriggersEveryTick()
    {
        Spawn(8f);
        Spawn(9f);
        Spawn(10f);
        Spawn(10.001f);

        Tick();
        AssertRange(1);
        _player.Weapon.Range.Add(new Modifier(ModifierKind.Flat, 1f, this));
        Tick();
        AssertRange(2);
        _player.Weapon.Range.Add(new Modifier(ModifierKind.Flat, 1f, this));
        Tick();
        AssertRange(3);
        _player.Weapon.Range.RemoveAll(this);
        Tick();
        AssertRange(1);
        _enemies.Clear();
        Tick();
        AssertRange(0);

        void AssertRange(int expected)
        {
            Assert.That(Board.EligibleEnemiesInAxeRange, Is.EqualTo(expected));
            Assert.That(Board.EligibleEnemiesWithin2_5m, Is.Zero);
            AssertThreshold(TriggerField.EligibleEnemiesInAxeRange, 1, expected >= 1);
            AssertThreshold(TriggerField.EligibleEnemiesInAxeRange, 3, expected >= 3);
        }
    }

    [Test]
    public void WhirlingAxes_IncludesTheOuterHalfMetreAndTheExactXZBoundary()
    {
        Spawn(2.25f);
        Spawn(2.501f);
        Tick();
        Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(1));
        AssertThreshold(TriggerField.EligibleEnemiesWithin2_5m, 2, false);

        Spawn(2.5f);
        Tick();
        Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(2));
        AssertThreshold(TriggerField.EligibleEnemiesWithin2_5m, 2, true);

        _player.Weapon.Range.Base = 2f;
        Tick();
        Assert.That(Board.EligibleEnemiesInAxeRange, Is.Zero);
        Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(2));
    }

    [Test]
    public void ProtectedEnemies_OnlyCountAsLivingThreats_AndHiddenCoveredAndDeadCountForNeither()
    {
        Spawn(1f).Health.ApplyDamage(1000f, 0f);
        Spawn(1f).Blackboard.IsBehindCover = true;
        typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.IsHidden)).SetValue(Spawn(1f), true);
        typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.IsVulnerable)).SetValue(Spawn(2f), false);
        Spawn(2.25f);
        Tick();

        Assert.That(Board.EligibleEnemiesInAxeRange, Is.EqualTo(1));
        Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(1));
        Assert.That(Board.EnemiesWithin6m, Is.EqualTo(2));
        Assert.That(Board.EnemiesWithin8m, Is.EqualTo(2));
        Assert.That(Board.NearestEnemyDistance, Is.EqualTo(2f));
        AssertThreshold(TriggerField.EnemiesInAcquireRange, 2, true);
        AssertThreshold(TriggerField.EligibleEnemiesInAxeRange, 2, false);
    }

    [Test]
    public void EmptyTickAndReset_ClearBothCounts()
    {
        Spawn(1f);
        Tick();
        AssertCounts(1);
        Board.Reset();
        AssertCounts(0);
        Tick();
        AssertCounts(1);
        _enemies.Clear();
        Tick();
        AssertCounts(0);

        void AssertCounts(int expected)
        {
            Assert.That(Board.EligibleEnemiesInAxeRange, Is.EqualTo(expected));
            Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(expected));
        }
    }

    [Test]
    public void Census_AllocatesNothingAfterWarmup()
    {
        Spawn(2f);
        Spawn(8f);
        AllocationAssert.None(Tick);
        Assert.That(Board.EligibleEnemiesInAxeRange, Is.EqualTo(2));
        Assert.That(Board.EligibleEnemiesWithin2_5m, Is.EqualTo(1));
    }

    private void AssertThreshold(TriggerField field, int threshold, bool met)
    {
        Assert.That(new TriggerClause(field, TriggerComparison.AtLeast, threshold).IsMet(Board), Is.EqualTo(met));
        Assert.That(new TriggerClause(field, TriggerComparison.Below, threshold).IsMet(Board), Is.EqualTo(!met));
    }

    private EnemyAgent Spawn(float distance)
    {
        var husk = new EnemySpec(new ContentId("enemy.husk"), new LocKey("enemy.husk.name"),
            100f, 3.5f, 1, threatCost: 4, xpValue: 12f, isElite: false, 8f, 1.2f, 0.4f, 0.6f,
            aggroRange: 30f, EnemyBehaviourKind.Static);
        return _enemies.Spawn(husk, _snapshot.PlayerPosition + new Vector3(0f, 20f, distance));
    }

    private void Tick()
    {
        _now += Dt;
        _player.Tick(Dt, _now, _snapshot, _enemies.Alive, Vector3.UnitZ);
    }
}
