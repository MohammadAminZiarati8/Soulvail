using System.Linq;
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

[TestFixture, Category("LongArcFlight")]
public sealed class LongArcTests
{
    private const int Capacity = 8;
    private const float Speed = 14f;
    private const float Damage = 6f;
    private static readonly ContentId Husk = new("enemy.husk");

    private RecordingEvents _events;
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

    [TestCase(0, 8f, 0f, 0)]
    [TestCase(1, 9f, 0f, 0)]
    [TestCase(2, 9f, 0.3f, 1)]
    [TestCase(3, 10f, 0.3f, 1)]
    [TestCase(4, 10f, 0.5f, 2)]
    public void NearPair_FliesFullLearnedRangeAndPulsesPerAxe(int rank, float range, float hold, int hits)
    {
        Learn(_stats, rank);
        Assert.That(_axes.TryThrowPair(Vector3.Zero, 2f * Vector3.UnitX, Damage, _now), Is.EqualTo(2));
        Tick((range / Speed) + 0.01f);

        Assert.That(_events.Count<AxeTurned>(), Is.EqualTo(2));
        foreach (Axe axe in _axes.InFlight)
        {
            Assert.That(axe.Position.Length(), Is.EqualTo(range).Within(1e-5f));
            Assert.That(axe.Position, Is.EqualTo(axe.TurnPoint));
            Assert.That(axe.Pass, Is.EqualTo(hits == 0 ? AxePass.Back : AxePass.Hover));
        }

        // The middle of the spread is inside both circles but outside either sweep.
        EnemyAgent enemy = Spawn(range);
        if (hits > 0)
        {
            Tick(hold - 0.011f);
            Assert.That(_events.Count<AxeHit>(), Is.EqualTo(2 * (hits - 1)));
            Assert.That(_events.Count<AxeHoverEnded>(), Is.Zero);
            Tick(0.001f);
        }

        Assert.That(_events.Count<AxeHoverEnded>(), Is.EqualTo(hits == 0 ? 0 : 2));
        foreach (Axe axe in _axes.InFlight)
        {
            Assert.That(axe.Pass, Is.EqualTo(AxePass.Back));
            Assert.That(axe.Position, Is.EqualTo(axe.TurnPoint));
            Assert.That(_events.Of<AxeHit>().Count(hit => hit.Id == axe.Id && hit.Pass == AxePass.Hover),
                Is.EqualTo(hits));
        }

        Assert.That(enemy.Health.Current, Is.EqualTo(100f - (2 * hits * Damage)));
        Tick(range / Speed);
        Assert.That(_events.Count<AxeCaught>(), Is.EqualTo(2));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    [Test]
    public void Launch_CapturesRangeAndHoverTogether_IncludingUnrelatedRange()
    {
        Learn(_stats, 2);
        var handler = new ModifyStatHandler(_stats);
        handler.Apply(new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, 0.5f), this);
        Throw();
        handler.Apply(new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, 1f), this);
        handler.Apply(new ModifyStat(PlayerStat.LongArcHoverSeconds, ModifierKind.Flat, 0.2f), this);
        handler.Apply(new ModifyStat(PlayerStat.LongArcHoverHits, ModifierKind.Flat, 1f), this);

        Tick(9.5f / Speed);
        Assert.That(_events.Single<AxeTurned>().Position, Is.EqualTo(9.5f * Vector3.UnitX));
        Spawn(9.5f);
        Tick(0.25f);
        Assert.That(_events.Count<AxeHit>(), Is.Zero);
        Tick(0.05f);
        Assert.That(_events.Single<AxeHit>().Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Tick(1f);
        Throw();
        Assert.That(_axes.InFlight[0].TurnPoint, Is.EqualTo(10.5f * Vector3.UnitX));
    }

    [Test]
    public void Pulses_UseCurrentXZPositionsAndInclusiveRadius()
    {
        Learn(_stats, 4);
        Throw();
        Tick(10f / Speed);
        EnemyAgent leaving = Spawn(10f, 1.499f);
        EnemyAgent boundary = Spawn(10f, -1.5f, y: 20f);
        EnemyAgent entering = Spawn(10f, 1.501f);
        Tick(0.25f);
        Assert.That(_events.Of<AxeHit>().Select(hit => hit.EnemyId),
            Is.EquivalentTo(new[] { leaving.Id, boundary.Id }));

        var snapshot = new WorldSnapshot(Capacity);
        snapshot.AddEnemy() = new EnemySense { Id = leaving.Id, Position = new Vector3(11.501f, 0f, 0f) };
        snapshot.AddEnemy() = new EnemySense { Id = entering.Id, Position = new Vector3(11.5f, 0f, 0f) };
        _enemies.Ingest(snapshot, now: _now);
        _events.Clear();
        Tick(0.25f);
        Assert.That(_events.Of<AxeHit>().Select(hit => hit.EnemyId),
            Is.EquivalentTo(new[] { entering.Id, boundary.Id }));
    }

    [Test]
    public void MissedFrame_BothUncappedPulsesPrecedeFreshCappedReturn()
    {
        Learn(_stats, 4);
        EnemyAgent first = Spawn(9f);
        EnemyAgent second = Spawn(9.25f);
        EnemyAgent third = Spawn(9.5f);
        EnemyAgent fourth = Spawn(9.75f);
        Throw();
        Tick(2f);

        var hits = _events.Of<AxeHit>();
        Assert.That(hits.Where(hit => hit.Pass == AxePass.Out).Select(hit => hit.EnemyId),
            Is.EqualTo(new[] { first.Id, second.Id, third.Id }));
        Assert.That(hits.Where(hit => hit.Pass == AxePass.Back).Select(hit => hit.EnemyId),
            Is.EqualTo(new[] { fourth.Id, third.Id, second.Id }));
        foreach (EnemyAgent enemy in new[] { first, second, third, fourth })
        {
            Assert.That(hits.Count(hit => hit.EnemyId == enemy.Id && hit.Pass == AxePass.Hover), Is.EqualTo(2));
        }

        Assert.That(_events.All.SkipWhile(evt => evt is not AxeHoverEnded).OfType<AxeHit>().Select(hit => hit.Pass),
            Is.EqualTo(new[] { AxePass.Back, AxePass.Back, AxePass.Back }));
        Assert.That(_events.Single<AxeCaught>().Id, Is.EqualTo(_events.Single<AxeHoverEnded>().Id));
    }

    [Test]
    public void Pulse_RefreshesMarkAndRespectsDefenses_CleavingAppliesOnlyOnReturn()
    {
        Learn(_stats, 2);
        _stats.AxeReturnDamage.Base = 1.5f;
        _stats.AxeReturnSlow.Base = 0.25f;
        _player.Weapon.Damage.Base = 12f;
        Throw();
        Tick(9f / Speed);
        EnemyAgent target = Spawn(9f);
        target.DamageTaken.Base = 0.5f;
        _enemies.Mark(target.Id, 1f);
        EnemyAgent protectedTarget = Spawn(9f, 1.25f);
        protectedTarget.Health.SetExternalInvulnerable(true);
        Tick(0.3f);

        Assert.That(target.Health.Current, Is.EqualTo(94f));
        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Marked), Is.EqualTo(4f));
        Assert.That(target.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(protectedTarget.Health.Current, Is.EqualTo(100f));
        Assert.That(_enemies.IsMarked(protectedTarget.Id), Is.False);
        Assert.That(_events.Of<EnemyDamaged>().Count(hit => hit.Blocked), Is.EqualTo(1));
        Tick(1f);
        Assert.That(target.Health.Current, Is.EqualTo(85f));
        Assert.That(target.CrowdControl.SlowFraction, Is.EqualTo(0.25f));
    }

    [Test]
    public void LivePace_ScalesTravelOnly_PausedHoldResumesAtNextDeadlineAndHomesOnMovedHand()
    {
        Learn(_stats, 4);
        Throw();
        Tick(0.25f);
        Assert.That(_axes.InFlight[0].Position.X, Is.EqualTo(3.5f));
        Stat rate = _stats.Resolve(PlayerStat.FireRate);
        rate.Base *= 2f;
        Tick(6.5f / (2f * Speed));
        Vector3 turn = 10f * Vector3.UnitX;
        Spawn(10f, 1.25f);
        Tick(0.249f);
        Assert.That(_events.Count<AxeHit>(), Is.Zero);
        Tick(0.001f);
        Assert.That(_events.Single<AxeHit>().Pass, Is.EqualTo(AxePass.Hover));
        Tick(0f, turn);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        rate.Base *= 0.5f;
        Tick(0.249f, turn);
        Assert.That(_events.Count<AxeHit>(), Is.EqualTo(1));
        Assert.That(_axes.InFlight[0].Position, Is.EqualTo(turn));
        Tick(0.001f);
        Assert.That(_events.Count<AxeHit>(), Is.EqualTo(2));
        Assert.That(_events.Single<AxeHoverEnded>().Id, Is.EqualTo(_axes.InFlight[0].Id));

        Tick(0.1f, turn + (5f * Vector3.UnitZ));
        Assert.That(_axes.InFlight[0].Position.Z, Is.EqualTo(1.4f).Within(1e-5f));
        Tick(0.1f, turn);
        Assert.That(_events.Single<AxeCaught>().Id, Is.EqualTo(_events.Single<AxeThrown>().Id));
    }

    [Test]
    public void Clear_DiscardsPartialHoldSilentlyAndReusesSlotWithFreshDeadlines()
    {
        Learn(_stats, 4);
        Throw();
        EnemyAgent enemy = Spawn(10f, 1.25f);
        Tick((10f / Speed) + 0.4f);
        Assert.That(_events.Count<AxeHit>(), Is.EqualTo(1));
        _events.Clear();
        _axes.Clear();
        Tick(2f);
        Assert.That(_events.All, Is.Empty);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Throw();
        Tick((10f / Speed) + 0.2f);
        Assert.That(_events.Count<AxeHit>(), Is.Zero);
        Tick(0.3f);
        Assert.That(_events.Count<AxeHit>(), Is.EqualTo(2));
        Assert.That(enemy.Health.Current, Is.EqualTo(100f - (3f * Damage)));
    }

    [Test]
    public void WarmedPair_SweepsAndPulsesAllocateNothing()
    {
        Build(new SilentEvents());
        Learn(_stats, 4);
        EnemyAgent enemy = Spawn(10f);
        AllocationAssert.None(() =>
        {
            enemy.Health.Reset();
            _axes.TryThrowPair(Vector3.Zero, enemy.Position, Damage, _now);
            Tick(0.75f);
            Tick(0.25f);
            Tick(1f);
        });
        Assert.That(enemy.Health.Current, Is.EqualTo(100f - (8f * Damage)));
        Assert.That(_axes.InHand, Is.EqualTo(2));
    }

    internal static void Learn(PlayerStats stats, int rank)
    {
        var handler = new ModifyStatHandler(stats);
        for (int i = 1; i <= rank; i++)
        {
            var source = new object();
            if (i == 1 || i == 3)
            {
                handler.Apply(new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, 1f), source);
            }
            else
            {
                handler.Apply(new ModifyStat(PlayerStat.LongArcHoverSeconds, ModifierKind.Flat, i == 2 ? 0.3f : 0.2f), source);
                handler.Apply(new ModifyStat(PlayerStat.LongArcHoverHits, ModifierKind.Flat, 1f), source);
            }
        }
    }

    private void Throw() =>
        Assert.That(_axes.TryThrow(Vector3.Zero, Vector3.UnitX, _player.Weapon.Damage.Value, _now), Is.True);

    private void Tick(float dt, Vector3 hand = default)
    {
        _now += dt;
        _axes.Tick(dt, _now, hand, _player, _enemies, null);
    }

    private EnemyAgent Spawn(float x, float z = 0f, float y = 0f) => _enemies.Spawn(Husk, new Vector3(x, y, z));

    private void Build(IDomainEvents events)
    {
        _now = 0f;
        var character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, Damage, 0.8333f, 8f, 360f, 0f,
                shotRadius: 0.5f, firesWhileMoving: false, axeSpeed: Speed, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));
        var husk = new EnemySpec(Husk, new LocKey("enemy.husk.name"), 100f, 3.5f, 1, 4, 12f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Static);
        var catalog = new ContentCatalog(new[] { character }, new[] { husk });
        _player = new PlayerCombat(character, events, new RecordingIntents(), Capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _axes = new AxeSystem(events, _stats, character.Weapon);
    }
}
