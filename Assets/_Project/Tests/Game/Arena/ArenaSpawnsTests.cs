using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaSpawnsTests
{
    private ContentCatalog _catalog;
    private DomainEventHub _hub;
    private EnemySystem _enemies;
    private ArenaSpawns _spawns;
    private WorldSnapshot _world;
    private ArenaWavePlan _plan;
    private readonly Dictionary<int, Vector3> _warnings = new();
    private readonly HashSet<Vector3> _blocked = new();
    private readonly Vector3[] _pads = new Vector3[12];
    private SeededRandom _random;
    private int _stalls;

    [OneTimeSetUp]
    public void ReadContent() => _catalog = ArenaDiskTests.Catalog();

    [SetUp]
    public void Setup()
    {
        _stalls = 0;
        _blocked.Clear();
        _warnings.Clear();
        for (int i = 0; i < 3; i++)
        {
            _pads[i] = new Vector3(i * 9 - 9, 0, 16);
            _pads[i + 3] = new Vector3(16, 0, i * 9 - 9);
            _pads[i + 6] = new Vector3(i * 9 - 9, 0, -16);
            _pads[i + 9] = new Vector3(-16, 0, i * 9 - 9);
        }
        _world = new WorldSnapshot(28) { SpawnPoints = _pads, ClearApproach = Route };
        _hub = new DomainEventHub();
        _hub.Subscribe<ArenaWarning>(w =>
        {
            if (w.Progress < 0)
                _warnings.Remove(w.Ordinal);
            else
                _warnings[w.Ordinal] = w.Position;
        });
        _hub.Subscribe<ArenaPlacementStalled>(_ => _stalls++);
        _random = new SeededRandom(909);
        _enemies = new EnemySystem(_catalog, _hub, _random, new DepthScaling(_catalog.Mode(ArenaSnapshot.Mode).Scaling), 28);
        _spawns = new ArenaSpawns(_enemies, _hub);
        _plan = new ArenaWavePlan();
        new ArenaComposer(_catalog, new FixedRandom().SetSpawn(0), _hub).TryNext(_plan);
    }

    private bool Route(Vector3 p, Vector3 hero, float radius) => !_blocked.Contains(p);

    [TearDown]
    public void Cleanup()
    {
        _spawns.Dispose();
        _hub.Dispose();
        Assert.That(_warnings, Is.Empty);
    }

    private void Step(float dt)
    {
        _world.Dt = dt;
        _spawns.Tick(_world);
    }

    [TestCase(1)]
    [TestCase(26)]
    public void PracticeAndRestoredRentalsUseTheSameRow(int wave)
    {
        var input = ArenaBalance.Initial();
        input.Regular.Rows[0] = new ArenaBalance.Row(1, 9, 3, 2);
        input.CombinedMovePercent = 20;
        var edited = ArenaDiskTests.WithBalance(_catalog, input);
        var composer = new ArenaComposer(edited, new SeededRandom(38), _hub);
        for (int i = 0; i < wave; i++)
            composer.TryNext(_plan);
        for (int pass = 0; pass < 2; pass++)
        {
            _spawns.Begin(_plan, _world);
            Step(1);
            Assert.True(_enemies.Registry.TryGet(_spawns.EnemyId(1), out var actor));
            Assert.AreEqual(wave == 26, actor.IsElite);
            Assert.AreEqual(actor.Spec.MaxHp * (wave == 26 ? 2.1f : 1.09f), actor.Health.Current, .001f);
            Assert.AreEqual(actor.Spec.ContactDamage * (wave == 26 ? 1.25f : 1.03f), actor.ContactDamage.Value, .001f);
            Assert.AreEqual(actor.Spec.MoveSpeed * (wave == 26 ? 1.1f : 1.02f), actor.MoveSpeed.Value, .00001f);
            _enemies.Haste(actor.Id, .25f, 3.5f);
            Assert.AreEqual(actor.Spec.MoveSpeed * 1.2f, actor.MoveSpeed.Value, .00001f);
            _spawns.Cancel();
            _enemies.Clear();
            if (pass == 0)
                new ArenaComposer(_catalog, _random, _hub).Restore(_plan.Freeze(), _plan);
        }
    }

    [TestCase(.9999f, 0)]
    [TestCase(1f, 1)]
    [TestCase(1.0001f, 1)]
    public void RecycledMarkerStillOwesItsFullCooldown(float gap, int pending)
    {
        _blocked.UnionWith(_pads);
        _blocked.Remove(_pads[1]);
        _spawns.Begin(_plan, _world);
        Step(1);
        _enemies.Despawn(_spawns.EnemyId(1));
        Step(gap);
        Assert.AreEqual(pending, _spawns.Pending);
    }

    [TestCase(1.9999f, 0, 0)]
    [TestCase(2f, 1, 0)]
    [TestCase(2.0001f, 1, 0)]
    [TestCase(2.9999f, 1, 0)]
    [TestCase(3f, 1, 0)]
    [TestCase(3.0001f, 1, 1)]
    public void FallbackAndInstrumentationThresholds(float waited, int scans, int reports)
    {
        _blocked.UnionWith(_pads);
        _spawns.Begin(_plan, _world);
        Step(waited);
        Assert.AreEqual(scans, _spawns.FullScans);
        Assert.AreEqual(reports, _stalls);
        Assert.That(_warnings, Is.Empty);
    }

    [TestCase(-.001f, false)]
    [TestCase(0f, true)]
    [TestCase(.001f, true)]
    public void OneEscapeLaneNeedsTheCombinedControllerRadii(float offset, bool clear)
    {
        _world.ClearApproach = (p, hero, r) => p.Length() > 2 || p == Vector3.UnitX * 2;
        var id = _plan.Arrivals[0].Id;
        // Use the rounded skin-inclusive radius passed to the lane check.
        float envelope = (float)(_catalog.Enemy(id).BodyRadius * 1.1f);
        float distance = .495f + envelope;
        TestContext.WriteLine($"Envelope {envelope:R}, combined {distance:R}, probe {distance + offset:R}");
        _enemies.SpawnSummon(id, new Vector3(1, 0, distance + offset));
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(clear, _spawns.Pending == 1);
    }

    [Test]
    public void WarningRelocationPreservesSelectedOrdinalBeforeAndAfterResume()
    {
        var settings = ArenaBalance.Initial();
        settings.Bands[1].ChancePercent = 100;
        var catalog = ArenaDiskTests.WithTestModifiers(_catalog, settings, "modifier.haste");
        var random = new SeededRandom(1);
        var composer = new ArenaComposer(catalog, random, _hub);
        for (int i = 0; i < 11; i++)
            composer.TryNext(_plan);
        var expected = new ArenaPlan.Modifier(1, new ContentId("modifier.haste"), new ArenaPlan.Haste(.15f));
        var cursors = random.Capture();
        for (int pass = 0; pass < 2; pass++)
        {
            _spawns.Begin(_plan, _world);
            Assert.AreEqual(expected, _spawns.ModifierAt(1));
            Assert.Zero(_enemies.Registry.AliveCount);
            _spawns.Cancel();
            Step(2);
            Assert.Zero(_enemies.Registry.AliveCount);
            _spawns.Begin(_plan, _world);
            Assert.IsNull(_spawns.ModifierAt(2));
            var old = _warnings[1];
            _world.AddPet().Position = old;
            Step(1);
            Assert.Positive(_spawns.Relocations);
            Assert.Zero(_spawns.EnemyId(1));
            Step(.1f);
            Assert.AreNotEqual(old, _warnings[1]);
            Assert.AreEqual(expected, _spawns.ModifierAt(1));
            Step(1);
            Assert.True(_enemies.Registry.TryGet(_spawns.EnemyId(1), out var actor));
            Assert.AreEqual(_plan.Arrivals[0].Id, actor.Spec.Id);
            Assert.AreEqual(expected, actor.ArenaBinding.Value.Modifier);
            Assert.AreEqual((11, 1, actor.Id), (actor.ArenaBinding.Value.Wave, actor.ArenaBinding.Value.Ordinal,
                actor.ArenaBinding.Value.Id));
            Assert.Throws<InvalidOperationException>(() => _spawns.Begin(_plan, _world));
            Assert.AreEqual(1, _enemies.Registry.AliveCount);
            Assert.AreEqual(expected, _spawns.ModifierAt(1));
            Assert.AreEqual(cursors, random.Capture());
            _spawns.Cancel();
            Assert.IsNull(_spawns.ModifierAt(1));
            _world.PetCount = 0;
            _enemies.Clear();
            if (pass == 0)
                new ArenaComposer(_catalog, random, _hub).Restore(_plan.Freeze(), _plan);
        }
    }

    [Test]
    public void BlockageAndRelocationCannotMoveLaterCards()
    {
        var uninterrupted = new ArenaComposer(_catalog, new SeededRandom(_random.Seed), _hub);
        var composer = new ArenaComposer(_catalog, _random, _hub);
        var expected = new ArenaWavePlan();
        while (composer.Wave < 4 && composer.TryNext(_plan))
        {
            Assert.IsTrue(uninterrupted.TryNext(expected));
            var actual = _plan.Freeze();
            var control = expected.Freeze();
            Assert.AreEqual(control.Random, actual.Random);
            CollectionAssert.AreEqual(control.Arrivals, actual.Arrivals);
            CollectionAssert.AreEqual(control.Signatures, actual.Signatures);
            _blocked.UnionWith(_pads);
            _spawns.Begin(_plan, _world);
            Step(4);
            _blocked.Clear();
            Step(.1f);
            _world.AddPet().Position = _warnings[1];
            Step(1);
            Assert.AreEqual(1, _spawns.Relocations);
            if (_plan.Wave > 1)
                Step(1.5f);
            Step(1);
            Assert.AreEqual(1, _spawns.Released);
            _spawns.Cancel();
            _world.PetCount = 0;
            _enemies.Clear();
            Assert.AreEqual(control.Random, _random.Capture());
        }
    }

    [TestCase(5.999f, false)]
    [TestCase(6f, true)]
    [TestCase(6.001f, true)]
    public void HorizontalHeroDistance(float distance, bool safe)
    {
        _world.PlayerPosition = _pads[1] - new Vector3(distance, 1, 0);
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(safe, _warnings[1] == _pads[1]);
    }

    [TestCase(1.999f, false)]
    [TestCase(2f, true)]
    [TestCase(2.001f, true)]
    public void BodyAndCompanionSpacing(float distance, bool safe)
    {
        Vector3 blocker = _pads[1] + new Vector3(distance, 1, 0);
        _world.AddPet().Position = blocker;
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(safe, _warnings[1] == _pads[1]);
        _world.PetCount = 0;
        _world.AddMinion().Position = blocker;
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(safe, _warnings[1] == _pads[1]);
        _world.MinionCount = 0;
        _enemies.SpawnSummon(_plan.Arrivals[0].Id, blocker);
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(safe, _warnings[1] == _pads[1]);
    }

    [TestCase(.9999f, 0)]
    [TestCase(1f, 1)]
    [TestCase(1.0001f, 1)]
    public void ExactDeadline(float delta, int released)
    {
        _spawns.Begin(_plan, _world);
        Step(delta);
        Assert.AreEqual(released, _spawns.Released);
    }

    [TestCase(.3499f, 1)]
    [TestCase(.35f, 2)]
    [TestCase(.3501f, 2)]
    public void ExactReleaseGap(float delta, int released)
    {
        _spawns.Begin(_plan, _world);
        Step(.35f);
        Step(.65f);
        Step(.01f);
        Step(delta);
        Assert.AreEqual(released, _spawns.Released);
    }

    [Test]
    public void WarningPauseAndSpacingBoundaries()
    {
        _spawns.Begin(_plan, _world);
        Step(.349f);
        Assert.AreEqual(1, _spawns.Pending);
        Step(.001f);
        Assert.AreEqual(2, _spawns.Pending);
        Assert.AreNotEqual(_warnings[1], _warnings[2]);
        Step(.649f);
        Step(0);
        Assert.AreEqual(0, _spawns.Released);
        Step(.0011f);
        Assert.AreEqual(1, _spawns.Released);
        Step(.349f);
        Assert.AreEqual(1, _spawns.Released);
        Step(.0011f);
        Assert.AreEqual(2, _spawns.Released);
        Assert.IsTrue(_enemies.Registry.TryGet(_spawns.EnemyId(1), out var body));
        Assert.AreEqual(body.Spec.MaxHp, body.Health.Current);
        Assert.AreEqual(body.Spec.ContactDamage, body.ContactDamage.Value);
        Assert.AreEqual(body.Spec.MoveSpeed, body.MoveSpeed.Value);
    }

    [Test]
    public void RepeatedOccupationAtReleaseRestartsEntireTellWithoutDrawing()
    {
        var before = _random.Capture();
        _spawns.Begin(_plan, _world);
        for (int i = 0; i < 4; i++)
        {
            var p = _warnings[1];
            _blocked.Add(p);
            _world.PlayerPosition = p;
            Step(1);
            Assert.AreNotEqual(p, _warnings[1]);
            Assert.AreEqual(0, _spawns.Released);
            if (i == 0)
                Assert.AreEqual(16, _warnings[1].Z);
            if (i == 2)
                Assert.AreNotEqual(16, _warnings[1].Z);
        }
        Step(.999f);
        Assert.AreEqual(0, _spawns.Released);
        Step(.0011f);
        Assert.AreEqual(1, _spawns.Released);
        Assert.AreEqual(4, _spawns.Relocations);
        Assert.AreEqual(before, _random.Capture());
        Assert.IsTrue(_enemies.Registry.TryGet(_spawns.EnemyId(1), out var body));
        Assert.AreEqual(_plan.Arrivals[0].Id, body.Spec.Id);
    }

    [Test]
    public void AllBlockedStableScanAndSingleStallReportThenRecover()
    {
        _blocked.UnionWith(_pads);
        _spawns.Begin(_plan, _world);
        Step(1.999f);
        Assert.AreEqual(0, _spawns.FullScans);
        Step(.0011f);
        Assert.AreEqual(1, _spawns.FullScans);
        Assert.AreEqual(0, _stalls);
        Step(1);
        Step(1);
        Assert.AreEqual(1, _stalls);
        Assert.That(_warnings, Is.Empty);
        _blocked.Remove(_pads[11]);
        Step(.1f);
        Assert.AreEqual(_pads[11], _warnings[1]);
        Step(1);
        Assert.AreEqual(1, _spawns.Released);
        _blocked.Clear();
        for (int i = 0; i < 180; i++)
            Step(.05f);
        Assert.AreEqual(5, _spawns.Released);
        Assert.That(_warnings, Is.Empty);
    }

    [Test]
    public void HeadCanRecoverWhenOnlyTheSecondReservationRemainsClear()
    {
        _spawns.Begin(_plan, _world);
        Step(.35f);
        Vector3 only = _warnings[2];
        _blocked.UnionWith(_pads);
        _blocked.Remove(only);
        Step(.65f);
        Assert.AreEqual(1, _spawns.Pending);
        Assert.AreEqual(only, _warnings[1]);
        Step(.999f);
        Assert.AreEqual(0, _spawns.Released);
        Step(.0011f);
        Assert.AreEqual(1, _spawns.Released);
        Assert.AreEqual(0, _spawns.Pending);
    }

    [Test]
    public void DelayedFirstSignalDoesNotCompressTheTwoAmbushFlanks()
    {
        var composer = new ArenaComposer(_catalog, new SeededRandom(0), _hub);
        for (int i = 0; i < 3; i++)
            composer.TryNext(_plan);
        Assert.AreEqual(ArenaObjective.Ambush, _plan.Objective);
        _blocked.UnionWith(_pads);
        _spawns.Begin(_plan, _world);
        Step(10);
        _blocked.Clear();
        Step(.05f);
        // The flank becomes eligible at eight seconds, but its warning
        // still owes the fourth body's full interval after the blockage.
        for (int i = 0; i < 80; i++)
        {
            Assert.IsFalse(_warnings.ContainsKey(5));
            Step(.125f);
        }
        Assert.IsTrue(_warnings.ContainsKey(5));
    }

    [Test]
    public void NoExitOrInvalidFloorNeverForcesAnArrival()
    {
        _world.ClearApproach = (p, hero, r) => p.Length() > 2;
        _spawns.Begin(_plan, _world);
        Step(4);
        Assert.AreEqual(0, _spawns.Pending);
        _world.ClearApproach = Route;
        var id = _plan.Arrivals[0].Id;
        foreach (var direction in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
            _enemies.SpawnSummon(id, direction);
        Step(4);
        Assert.AreEqual(0, _spawns.Pending);
        _enemies.Clear();
        Step(.05f);
        Assert.AreEqual(1, _spawns.Pending);
        _pads[0] = _pads[1];
        Step(1);
        Assert.AreEqual(0, _spawns.Pending);
        Assert.AreEqual(0, _spawns.Released);
    }

    [Test]
    public void ExternalThreatConsumesBudgetEvenBelowPopulationCap()
    {
        var pitcher = new ContentId("enemy.pitcher");
        for (int i = 0; i < 3; i++)
            _enemies.SpawnSummon(pitcher, _pads[7]);
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(0, _spawns.Pending);
        _enemies.Despawn(1);
        Step(.05f);
        Assert.AreEqual(1, _spawns.Pending);
        Step(.4f);
        Assert.AreEqual(1, _spawns.Pending);
    }

    [Test]
    public void PlateauEliteSharesTheLastTwoPlacesWithSummonsAndClaims()
    {
        var composer = new ArenaComposer(_catalog, new SeededRandom(4), _hub);
        for (int wave = 1; wave <= 52; wave++)
            composer.TryNext(_plan);
        Assert.AreEqual(ArenaObjective.Elite, _plan.Objective);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * MathF.PI / 8;
            _enemies.SpawnSummon(new ContentId("enemy.frog"),
                new Vector3(MathF.Cos(angle) * 8, 0, MathF.Sin(angle) * 8));
        }
        _spawns.Begin(_plan, _world);
        Step(.4f);
        Assert.AreEqual(2, _spawns.Pending);
        _world.HostileClaims = 1;
        Step(.4f);
        Assert.AreEqual(1, _spawns.Pending);
        Step(.3f);
        Assert.IsTrue(_enemies.Registry.TryGet(_spawns.EnemyId(1), out var elite));
        Assert.IsTrue(elite.IsElite);
        _world.HostileClaims = 0;
        Step(.4f);
        Assert.AreEqual(1, _spawns.Pending);
        Step(1);
        Assert.AreEqual(18, _enemies.LivingCount());
        Assert.AreEqual(2, _spawns.Released);
        AllocationAssert.None(() => Step(.05f), 500);
        Assert.AreEqual((2, 0), (_spawns.Released, _spawns.Pending));
        _enemies.Despawn(elite.Id);
        Step(.05f);
        Assert.AreEqual(1, _spawns.Pending);
    }

    [Test]
    public void SummonsAndExternalClaimsCanWithdrawExistingReservations()
    {
        _world.HostileClaims = 3;
        _spawns.Begin(_plan, _world);
        Step(.35f);
        Assert.AreEqual(2, _spawns.Pending);
        for (int i = 0; i < 3; i++)
            _enemies.SpawnSummon(_plan.Arrivals[0].Id, _pads[7]);
        Step(1);
        Assert.AreEqual(0, _spawns.Pending);
        Assert.AreEqual(0, _spawns.Released);
        _world.HostileClaims--;
        Step(.1f);
        Assert.AreEqual(1, _spawns.Pending);
        Step(1);
        Assert.AreEqual(1, _spawns.Released);
        Assert.AreEqual(6, _enemies.LivingCount() + _world.HostileClaims + _spawns.Pending);
    }

    [TestCase(2, 9)]
    [TestCase(3, 3)]
    public void GroupWaitsForMinimumThenSurvivorsOrSchedule(int remove, int eligible)
    {
        // W6 has five in the lead and the normal 350 ms issue cadence,
        // so the survivor and scheduled deadlines are both observable.
        var composer = new ArenaComposer(_catalog, new SeededRandom(12), _hub);
        for (int i = 0; i < 6; i++)
            composer.TryNext(_plan);
        Assert.AreEqual(9, _plan.Arrivals[5].Delay);
        _spawns.Begin(_plan, _world);
        for (int i = 0; i < 23; i++)
            Step(.125f);
        Assert.AreEqual(5, _spawns.Released);
        for (int i = 1; i <= remove; i++)
            _enemies.Despawn(_spawns.EnemyId(i));
        for (int i = 23; i < eligible * 8; i++)
        {
            Assert.IsFalse(_warnings.ContainsKey(6));
            Step(.125f);
        }
        Assert.IsTrue(_warnings.ContainsKey(6));
    }

    [Test]
    public void CancellationIsIdempotentAndDisposalClosesTheDriver()
    {
        _spawns.Begin(_plan, _world);
        Step(.4f);
        _spawns.Cancel();
        Step(5);
        Assert.That(_warnings, Is.Empty);
        _spawns.Begin(_plan, _world);
        Assert.AreEqual(1, _spawns.Pending);
        _spawns.Dispose();
        Assert.Throws<ObjectDisposedException>(() => _spawns.Begin(_plan, _world));
    }

    [Test]
    public void WarmWarningsMaterializationAndReuseAllocateNothing()
    {
        AllocationAssert.None(() =>
        {
            _spawns.Begin(_plan, _world);
            for (int i = 0; i < 36; i++)
                Step(.25f);
            _spawns.Cancel();
            _enemies.Clear();
        }, 1000);
    }
}
