using System;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaXpTests
{
    private ContentCatalog _catalog;
    private XpCurve _curve;
    private ArenaXpProfile _profile;
    private ArenaXpAllocation _pool;

    [OneTimeSetUp]
    public void ReadContent()
    {
        _catalog = ArenaDiskTests.Catalog();
        _curve = _catalog.Mode(ArenaSnapshot.Mode).Xp;
        _profile = new ArenaXpProfile(_curve);
        _pool = new ArenaXpAllocation(_catalog);
    }

    [Test]
    public void WholeGrantsReachEveryTargetAndHoldForAnotherHundredAllocations()
    {
        using var hub = new DomainEventHub();
        var tracker = new LevelTracker(_curve, hub);
        int levels = 0, grants = 0, total = 0;
        hub.Subscribe<LeveledUp>(e => Assert.AreEqual(++levels + 1, e.Level));
        hub.Subscribe<XpChanged>(_ => grants++);
        int[] budgets = { 81, 130, 313, 475, 418, 792, 1004, 1231, 1473, 1121, 1237, 664 };
        int[] cumulative = { 81, 211, 524, 999, 1417, 2209, 3213, 4444, 5917, 7038, 8275, 8939 };
        int[] targets = { 3, 5, 8, 11, 13, 16, 19, 22, 25, 27, 29, 30 };
        for (int i = 0; i < targets.Length; i++)
        {
            int amount = _profile.Budget(i + 1, tracker.IsMaxLevel);
            total += amount;
            tracker.Grant(amount);
            TestContext.WriteLine($"AR14 {i + 1} {amount} {total} {tracker.Level} {tracker.Xp:R}");
            Assert.AreEqual((budgets[i], cumulative[i], targets[i], targets[i] - 1),
                (amount, total, tracker.Level, tracker.PendingLevelUps));
            Assert.That(tracker.Xp, Is.InRange(0f, .99999f));
        }

        var rows = Enumerable.Range(1, ArenaPlan.MaxArrivals).Select(i => Row(i, i)).ToArray();
        int wave = 12, paid = 0;
        void Allocate()
        {
            _pool.Allocate(rows, ArenaObjective.Normal, _profile.Budget(++wave, tracker.IsMaxLevel));
            for (int j = 1; j <= rows.Length; j++)
            {
                paid += _pool.Share(j);
                tracker.Grant(_pool.Share(j));
            }
            tracker.Grant(10000);
        }
        AllocationAssert.None(Allocate, 100);
        Assert.AreEqual((113, 0, 29, 12, 30, 0f, 1f, 29),
            (wave, paid, levels, grants, tracker.Level, tracker.Xp, tracker.XpFraction, tracker.PendingLevelUps));
        Assert.AreEqual(0, _profile.Budget(1, true));
        Assert.AreEqual(0, _profile.Budget(int.MaxValue, false));
        Assert.Throws<ArgumentOutOfRangeException>(() => _profile.Budget(0, false));
        Assert.Throws<ArgumentException>(() => new ArenaXpProfile(default));
    }

    [Test]
    public void JustBelowExactAndManyInOneFrame()
    {
        using var hub = new DomainEventHub();
        var tracker = new LevelTracker(_curve, hub);
        tracker.Grant(_curve.ToReach(2) - .25f);
        Assert.AreEqual(1, tracker.Level);
        tracker.Grant(.25f);
        Assert.AreEqual((2, 0f), (tracker.Level, tracker.Xp));
        tracker.Grant(.125f);
        tracker.Grant(_curve.ToReach(3));
        Assert.AreEqual((3, .125f), (tracker.Level, tracker.Xp));
        tracker.Grant(100000);
        Assert.AreEqual((30, 0f, 29), (tracker.Level, tracker.Xp, tracker.PendingLevelUps));
    }

    private static ArenaArrival Row(int i, int weight, ArenaRole role = ArenaRole.Required) =>
        new(i, (i - 1) / 8 + 1, new ContentId("enemy.frog"), role, ArenaSector.North, false, 0, 4, weight);

    [Test]
    public void StableLargestRemaindersAndBoundedWideProducts()
    {
        var rows = Enumerable.Range(1, ArenaPlan.MaxArrivals).Select(i => Row(i, int.MaxValue)).ToArray();
        AllocationAssert.None(() => _pool.Allocate(rows, ArenaObjective.Normal, int.MaxValue), 200);
        for (int i = 1; i <= rows.Length; i++)
            Assert.AreEqual(int.MaxValue / rows.Length + (i <= int.MaxValue % rows.Length ? 1 : 0), _pool.Share(i));
        Assert.AreEqual(0, _pool.Share(41));
        _pool.Allocate(new[] { Row(1, 1), Row(2, 2), Row(3, 2) }, ArenaObjective.Horde, 7);
        Assert.AreEqual((1, 3, 3, 0), (_pool.Share(1), _pool.Share(2), _pool.Share(3), _pool.Share(4)));
        _pool.Allocate(Array.Empty<ArenaArrival>(), ArenaObjective.Normal, 81);
        Assert.AreEqual(0, _pool.Share(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _pool.Allocate(new ArenaArrival[41], ArenaObjective.Normal, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _pool.Allocate(rows, ArenaObjective.Normal, -1));
        Assert.Throws<ArgumentException>(() => _pool.Allocate(new[] { Row(1, 0) }, ArenaObjective.Normal, 1));
        Assert.Throws<ArgumentException>(() => _pool.Allocate(new[] { Row(2, 1) }, ArenaObjective.Normal, 1));
        rows[39] = new ArenaArrival(40, 5, new ContentId("enemy.brood"), ArenaRole.Required,
            ArenaSector.East, false, 0, 12, 24);
        Assert.Throws<ArgumentException>(() => _pool.Allocate(rows, ArenaObjective.Normal, 1));
        Assert.AreEqual(0, _pool.Share(1));
    }

    [Test]
    public void FutureKillPoolsOnly_NoObjectiveOrExpirySimulation()
    {
        var rows = new[] { Row(1, 400, ArenaRole.Support), Row(2, 1), Row(3, 1) };
        _pool.Allocate(rows, ArenaObjective.Hunt, 81);
        Assert.AreEqual((0, 0, 0), (_pool.Share(1), _pool.Share(2), _pool.Share(3)));
        _pool.Allocate(rows, ArenaObjective.Survival, 81);
        Assert.AreEqual((0, 20, 20), (_pool.Share(1), _pool.Share(2), _pool.Share(3)));
        Assert.AreEqual(61, 81 - _pool.Share(2)); // One skipped body remains in the expiry balance.
        rows[2] = Row(3, 1, ArenaRole.Marked);
        _pool.Allocate(rows, ArenaObjective.Hunt, 81);
        Assert.AreEqual((0, 0, 81), (_pool.Share(1), _pool.Share(2), _pool.Share(3)));
        rows[2] = Row(3, 1, ArenaRole.Boss);
        _pool.Allocate(rows, ArenaObjective.Boss, 418);
        Assert.AreEqual((0, 0, 418), (_pool.Share(1), _pool.Share(2), _pool.Share(3)));
        rows[1] = Row(2, 1, ArenaRole.Boss);
        _pool.Allocate(rows, ArenaObjective.DoubleBoss, 1231);
        Assert.AreEqual((0, 616, 615), (_pool.Share(1), _pool.Share(2), _pool.Share(3)));
    }
}
