using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaComposerTests
{
    private ContentCatalog _catalog;
    private static readonly int[] Budgets = { 20, 27, 35, 44 };
    private static readonly int[] Costs = { 20, 27, 32, 42 };

    [OneTimeSetUp]
    public void ReadContent() => _catalog = ArenaDiskTests.Catalog();

    [Test]
    public void ReusingScratchAfterCapturePreservesSupportPadsAndPostDrawCursors()
    {
        using var hub = new DomainEventHub();
        var random = new SeededRandom(4);
        var composer = new ArenaComposer(_catalog, random, hub);
        var scratch = new ArenaWavePlan();
        for (int wave = 1; wave <= 15; wave++)
            composer.TryNext(scratch);
        var solo = scratch.Freeze(null);
        var sources = new[] { solo.LastSolo };
        var support = scratch.Freeze(new ArenaPlan.Selection(_catalog.Mode(ArenaSnapshot.Mode).Balance,
            sources, Array.Empty<ArenaPlan.PairKey>(), Array.Empty<ArenaPlan.Assignment>()));
        Assert.AreEqual((scratch.Cap, scratch.Budget), (support.Cap, support.Budget));
        sources[0] = default;
        var rows = scratch.Arrivals.ToArray();
        var cursor = random.Capture();
        for (int wave = 16; wave <= 20; wave++)
            composer.TryNext(scratch);
        var legacy = scratch.Freeze(null);
        var ordered = scratch.Arrivals.ToArray();
        var pair = scratch.Freeze(new ArenaPlan.Selection(_catalog.Mode(ArenaSnapshot.Mode).Balance,
            new[] { legacy.LastSolo }, new[] { new ArenaPlan.PairKey(ordered[1].Id, ordered[0].Id) },
            Array.Empty<ArenaPlan.Assignment>()));
        Assert.AreEqual(legacy.Random, random.Capture());
        composer.TryNext(scratch);
        Assert.AreEqual(rows, support.Arrivals);
        Assert.AreEqual(cursor, support.Random);
        Assert.AreEqual(solo.LastSolo, support.SpentSolos.Single());
        Assert.AreEqual(2, support.Arrivals.Count(a => a.Role == ArenaRole.Support));
        Assert.AreEqual(1.30f, support.Regular.Value.HpFactor, .00001);
        Assert.AreEqual(ArenaRules.Hp(15, false), solo.Regular.Value.HpFactor);
        Assert.AreEqual(ordered, pair.Arrivals);
        Assert.AreEqual((5, 80, 0), (pair.Cap, pair.Budget, pair.ReservedThreat));
        Assert.AreEqual(ordered.Select(a => a.Id), pair.Appointments.Select(a => a.Id));
        Assert.AreEqual(legacy.RecentBosses.Skip(1), pair.RecentFight);
        Assert.AreEqual("layout.arena.slabs", pair.LayoutId.Value);
        Assert.AreEqual(.7f, legacy.Pair.Value.HpFraction);
        Assert.AreEqual(2.15f, legacy.Pair.Value.WarningSeconds, .00001);
        Assert.AreEqual(new ArenaPlan.PairKey(ordered[0].Id, ordered[1].Id), legacy.SpentPairs.Single());
        Assert.IsEmpty(legacy.Modifiers);
        composer.Restore(legacy, scratch);
        Assert.AreEqual(legacy.Arrivals, scratch.Freeze().Arrivals);
        Assert.AreEqual(legacy.Random, random.Capture());
        composer.Restore(pair, scratch);
        Assert.AreSame(pair, scratch.Freeze());
        Assert.AreEqual(legacy.Random, random.Capture());
    }

    [Test]
    public void SweepOpeningAndReplayEveryDraw()
    {
        int fallback = 0, draws = 0, horde = 0, ambush = 0, retries = 0;
        var edges = new int[4];
        using var hub = new DomainEventHub();
        using var watch = hub.Subscribe<ArenaDrawRetry>(r =>
        {
            if (r.Wave > 4)
                return;
            retries++;
            if (r.Fallback)
            {
                fallback++;
                TestContext.WriteLine($"seed={r.Seed} wave={r.Wave} rejected=8 recent edges fallback={r.Orientation}");
            }
        });
        var plan = new ArenaWavePlan();
        var copy = new ArenaWavePlan();
        var profile = new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp);
        var allocation = new ArenaXpAllocation(_catalog);
        var repeat = new ArenaXpAllocation(_catalog);
        for (int seed = 0; seed < 1000; seed++)
        {
            var random = new SeededRandom(seed);
            var expected = new SeededRandom(seed);
            var replay = new SeededRandom(seed);
            var composer = new ArenaComposer(_catalog, random, hub);
            using var silent = new DomainEventHub();
            var restored = new ArenaComposer(_catalog, replay, silent);
            ArenaSector previousFlank = ArenaSector.Centre;
            for (int wave = 1; wave <= 4; wave++)
            {
                Assert.IsTrue(composer.TryNext(plan));
                Assert.IsTrue(restored.TryNext(copy));
                int budget = profile.Budget(wave, false);
                allocation.Allocate(plan.Arrivals, plan.Objective, budget);
                repeat.Allocate(copy.Arrivals, copy.Objective, budget);
                int sum = 0;
                for (int slot = 1; slot <= plan.Count; slot++)
                {
                    int share = allocation.Share(slot);
                    Assert.AreEqual(share, repeat.Share(slot));
                    sum += share;
                }
                Assert.AreEqual(budget, sum);
                Assert.AreEqual(composer.Draws, restored.Draws);
                Assert.That(composer.Draws, Is.InRange(1, wave is 2 or 3 ? 9 : 8));
                for (int i = 0; i < composer.Draws; i++)
                    expected.Spawn.NextInt(0, 8);
                draws += composer.Draws;
                Assert.AreEqual(expected.Capture(), random.Capture());
                Assert.AreEqual(random.Capture(), replay.Capture());
                var saved = plan.Freeze();
                Same(saved, copy.Freeze());
                Assert.AreEqual(wave, saved.Wave);
                Assert.AreEqual(Math.Min(wave, 2), saved.Signatures.Count);
                Assert.AreEqual(Budgets[wave - 1], plan.Budget);
                Assert.AreEqual(Costs[wave - 1], plan.Cost);
                Assert.AreEqual(plan.Cost, saved.Arrivals.Sum(a => a.Price));
                Assert.That(plan.Budget - plan.Cost, Is.InRange(0, 3));
                Assert.That(plan.Cap, Is.InRange(6, 8));
                Assert.AreEqual(wave == 1 ? 1 : 2, saved.Arrivals.Last().Group);
                var edge = saved.Arrivals[0].Sector;
                edges[wave - 1] |= 1 << (int)edge;
                if (wave == 4)
                    Assert.AreNotEqual(previousFlank, edge);
                previousFlank = saved.Arrivals.Last().Sector;
                if (wave > 1)
                    Assert.AreNotEqual((int)(saved.Signatures[0] & 3), (int)edge);
                if (saved.Objective == ArenaObjective.Horde)
                {
                    Assert.AreEqual(2, wave);
                    horde++;
                }
                else if (saved.Objective == ArenaObjective.Ambush)
                {
                    Assert.AreEqual(3, wave);
                    Assert.AreNotEqual(edge, saved.Arrivals.Last().Sector);
                    ambush++;
                }
                else
                    Assert.AreEqual(ArenaObjective.Normal, saved.Objective);
                int ranged = 0, ordinal = 0;
                foreach (var a in saved.Arrivals)
                {
                    var spec = _catalog.Enemy(a.Id);
                    Assert.AreEqual(++ordinal, a.Ordinal);
                    Assert.AreEqual(spec.ThreatCost, a.Price);
                    Assert.AreEqual(ArenaRole.Required, a.Role);
                    Assert.IsFalse(a.Elite || spec.IsElite);
                    Assert.AreEqual(a.Group == 1 ? 0 : 8, a.Delay);
                    if (a.Id.Value == "enemy.pitcher")
                    {
                        ranged++;
                        if (wave == 2)
                            Assert.AreEqual(1, Math.Abs((int)edge - (int)a.Sector) % 2);
                    }
                    else if (wave < 4)
                        Assert.AreEqual(wave == 3 ? "enemy.scorpion" : "enemy.frog", a.Id.Value);
                    else
                        Assert.That(a.Id.Value, Is.EqualTo("enemy.frog").Or.EqualTo("enemy.scorpion"));
                }
                Assert.AreEqual(wave == 2 ? 1 : wave == 4 ? 2 : 0, ranged);
                replay.Spawn.NextFloat();
                restored.Reset();
                restored.Restore(saved, copy);
                Assert.AreEqual(0, restored.Draws);
                Same(saved, copy.Freeze());
            }
            Assert.IsTrue(composer.TryNext(plan));
            Assert.IsTrue(restored.TryNext(copy));
            Same(plan.Freeze(), copy.Freeze());
            restored.Restore(plan.Freeze(), copy);
            Assert.AreEqual(0, restored.Draws);
            Assert.AreEqual((5, ArenaObjective.Boss, 1, 0), (plan.Wave, plan.Objective, plan.Count, composer.Draws));
            Assert.AreEqual(ArenaRole.Boss, plan.Arrivals[0].Role);
            Assert.AreEqual(plan.Terrain == ArenaTerrain.Slabs ? "boss.duneclaw" : "boss.croaker", plan.Arrivals[0].Id.Value);
            Assert.AreEqual(expected.Capture(), random.Capture());
            Assert.IsTrue(composer.TryNext(plan));
            Assert.IsTrue(restored.TryNext(copy));
            Same(plan.Freeze(), copy.Freeze());
            restored.Restore(plan.Freeze(), copy);
            Assert.AreEqual(0, restored.Draws);
            Assert.AreEqual((6, 52, 9), (plan.Wave, plan.Budget, plan.Cap));
            Assert.That(plan.Cost, Is.InRange(49, 52));
            Assert.AreEqual(5, plan.Freeze().Bag.Count);
            for (int i = 0; i < composer.Draws; i++)
                expected.Spawn.NextInt(0, 8);
            Assert.AreEqual(expected.Capture(), random.Capture());
            Assert.IsTrue(composer.TryNext(plan));
            Assert.IsTrue(restored.TryNext(copy));
            Same(plan.Freeze(), copy.Freeze());
            for (int i = 0; i < composer.Draws; i++)
                expected.Spawn.NextInt(0, 8);
            Assert.AreEqual(expected.Capture(), random.Capture());
            float next = expected.Spawn.NextFloat();
            Assert.AreEqual(next, random.Spawn.NextFloat());
            Assert.AreEqual(next, replay.Spawn.NextFloat());
        }
        TestContext.WriteLine($"1000 blocks draws={draws} retried={retries} fallback={fallback} Horde={horde} Ambush={ambush}");
        Assert.That(fallback, Is.LessThan(40));
        Assert.That(horde, Is.InRange(1, 999));
        Assert.That(ambush, Is.InRange(1, 999));
        Assert.That(edges, Is.All.EqualTo(15));
    }

    private static void Same(ArenaPlan a, ArenaPlan b)
    {
        Assert.AreEqual(a.Wave, b.Wave);
        Assert.AreEqual(a.Objective, b.Objective);
        CollectionAssert.AreEqual(a.Arrivals, b.Arrivals);
        CollectionAssert.AreEqual(a.Signatures, b.Signatures);
        Assert.AreEqual(a.Random, b.Random);
    }

    [Test]
    public void TenRealCatalogPlans()
    {
        using var events = new DomainEventHub();
        for (int seed = 0; seed < 10; seed++)
        {
            var composer = new ArenaComposer(_catalog, new SeededRandom(seed), events);
            var plan = new ArenaWavePlan();
            while (plan.Wave < 10 && composer.TryNext(plan))
            {
                string entries = string.Join(" ", plan.Freeze().Arrivals.Select(a =>
                    $"{a.Ordinal}/{a.Group}{a.Sector.ToString()[0]}{a.Id.Value[6]}@{a.Delay}"));
                TestContext.WriteLine($"{seed} W{plan.Wave} {plan.Objective} {plan.Cost}/{plan.Budget} draws={composer.Draws} {entries}");
            }
        }
    }

    [Test]
    public void InvalidSavedPriceAndTemplateFailWithoutTouchingStreamsOrPlan()
    {
        using var hub = new DomainEventHub();
        var random = new SeededRandom(17);
        var composer = new ArenaComposer(_catalog, random, hub);
        var buffer = new ArenaWavePlan();
        composer.TryNext(buffer);
        var saved = buffer.Freeze();
        foreach (int price in new[] { 0, 3, 5 })
        {
            var entries = saved.Arrivals.ToArray();
            var a = entries[0];
            entries[0] = new ArenaArrival(1, 1, a.Id, a.Role, a.Sector, false, 0, price, a.Xp);
            var altered = new ArenaPlan(1, saved.Objective, saved.FloorId, saved.Terrain, 0, default,
                entries, saved.Bag, saved.Signatures, saved.RecentBosses);
            Assert.Throws<ArgumentException>(() => composer.Restore(altered, buffer));
        }
        Assert.Throws<ArgumentException>(() => composer.Restore(ArenaDiskTests.Snapshot(1).Plan, buffer));
        Assert.AreEqual(saved.Random, random.Capture());
        Same(saved, buffer.Freeze());
    }

    [Test]
    public void RepeatedImpossibleLeadUsesVettedSameCardAfterEightTrials()
    {
        using var hub = new DomainEventHub();
        ArenaDrawRetry evt = default;
        using var watch = hub.Subscribe<ArenaDrawRetry>(r => evt = r);
        var random = new FixedRandom().SetSpawn(new float[20]);
        var composer = new ArenaComposer(_catalog, random, hub);
        var plan = new ArenaWavePlan();
        composer.TryNext(plan);
        composer.TryNext(plan);
        Assert.IsTrue(evt.Fallback);
        Assert.AreEqual(9, evt.Draws);
        Assert.AreEqual(10ul, random.Capture().Spawn);
        Assert.AreEqual(ArenaSector.East, plan.Arrivals[0].Sector);
        Assert.AreEqual(ArenaObjective.Normal, plan.Objective);
        Assert.AreEqual(27, plan.Cost);
    }

    [TestCase(0)]
    [TestCase(3)]
    [TestCase(5)]
    [TestCase(int.MaxValue)]
    public void InvalidCostCannotSupplyFallback(int cost)
    {
        var frog = _catalog.Enemy(new ContentId("enemy.frog"));
        Assert.Catch<ArgumentException>(() =>
        {
            var wrong = new EnemySpec(frog.Id, frog.NameKey, 10, 2, 1, cost, 18, false, 1, 1, 1, 1, 30, frog.Behaviour);
            Create(_catalog.Enemies.Select(e => e == frog ? wrong : e).ToArray(), _catalog.Mode(ArenaSnapshot.Mode));
        });
    }

    [Test]
    public void EmptyMissingAndSummonOnlyRowsCannotSupplyFallback()
    {
        var mode = _catalog.Mode(ArenaSnapshot.Mode);
        Assert.Catch<ArgumentException>(() => Create(_catalog.Enemies.ToArray(), ArenaFixture.Mode()));
        Assert.Catch<ArgumentException>(() => Create(_catalog.Enemies.Where(e => e.Id.Value != "enemy.scorpion").ToArray(), mode));
        foreach (string id in new[] { "enemy.pitcher_bud", "enemy.missing", "enemy.prototype" })
            Assert.Catch<ArgumentException>(() => Create(_catalog.Enemies.ToArray(),
                ArenaFixture.Mode(mode.Roster[0], mode.Roster[1], new RosterEntry(new ContentId(id), 3))));
    }

    [TestCase("enemy.bullfrog")]
    [TestCase("enemy.mossguard")]
    [TestCase("enemy.brood")]
    [TestCase("enemy.jackal-priest")]
    public void SparsePromotionsOrMissingPressureFailBeforeFirstDraw(string missing)
    {
        var mode = _catalog.Mode(ArenaSnapshot.Mode);
        Assert.Catch<ArgumentException>(() => Create(_catalog.Enemies.Where(e => e.Id.Value != missing).ToArray(), mode));
    }

    [Test]
    public void ReviewedPairsOnly()
    {
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(_catalog, new SeededRandom(4), hub);
        foreach (var a in _catalog.Bosses)
            foreach (var b in _catalog.Bosses)
            {
                bool allowed = (a.Id.Value, b.Id.Value) is ("boss.croaker", "boss.duneclaw")
                    or ("boss.duneclaw", "boss.croaker");
                Assert.AreEqual(allowed, composer.Bosses.CanPair(a.Id, b.Id, 20, 5, 80));
                Assert.IsFalse(composer.Bosses.CanPair(a.Id, b.Id, 15, 5, 80));
                Assert.IsFalse(composer.Bosses.CanPair(a.Id, b.Id, 21, 5, 80));
                Assert.IsFalse(composer.Bosses.CanPair(a.Id, b.Id, 20, 4, 80));
                Assert.IsFalse(composer.Bosses.CanPair(a.Id, b.Id, 20, 5, 79));
            }
        var plan = new ArenaWavePlan();
        for (int i = 0; i < 20; i++)
            composer.TryNext(plan);
        var p = plan.Freeze();
        Assert.AreEqual(2, p.BossCount);
        var support = new ArenaArrival(3, 2, new ContentId("enemy.frog"), ArenaRole.Support, ArenaSector.West, false, 0, 4, 0);
        void Reject(ArenaTerrain floor, ArenaArrival[] rows) =>
            Assert.Throws<ArgumentException>(() => composer.Restore(new ArenaPlan(20, p.Objective,
                p.FloorId, floor, 0, p.Random, rows, p.Bag, p.Signatures, p.RecentBosses, p.RequiredBefore), plan));
        Reject(ArenaTerrain.Bare, p.Arrivals.ToArray());
        Reject(ArenaTerrain.Cover, p.Arrivals.ToArray());
        Reject(ArenaTerrain.Slabs, p.Arrivals.Append(support).ToArray());
        foreach (string id in new[] { "boss.apex", "boss.croaker", "boss.missing" })
            Reject(ArenaTerrain.Slabs, new[] { p.Arrivals[0], new ArenaArrival(2, 1, new ContentId(id),
                ArenaRole.Boss, ArenaSector.Centre, false, 0, 40, 1) });
    }

    [TestCase(false, "boss.duneclaw")]
    [TestCase(true, "boss.apex")]
    [TestCase(true, "boss.warlord")]
    [TestCase(true, "boss.buried_king_prototype")]
    [TestCase(true, "boss.buried_king")]
    public void NoCompatibleSecondSoloRepeatsOnlyTheBareFallback(bool slabs, string candidate)
    {
        var mode = _catalog.Mode(ArenaSnapshot.Mode);
        var rules = new ArenaRules(5, new[] { new ContentId("boss.croaker"), new ContentId(candidate) }, slabs);
        var bare = new ModeSpec(mode.Id, mode.NameKey, 1, true, 1, mode.Scaling, mode.Xp, mode.Roster,
            mode.Arenas, hasVeilrot: false, hasSanctum: false, hasFreePick: true, isListed: false, arenaRules: rules);
        var catalog = new ContentCatalog(_catalog.Characters, _catalog.Enemies,
            _catalog.Modes.Select(m => m.UsesStages ? m : bare).ToArray(), _catalog.Skills,
            _catalog.Trees, _catalog.Bosses, _catalog.Paths);
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(catalog, new SeededRandom(1), hub);
        var plan = new ArenaWavePlan();
        for (int wave = 1; wave <= 50; wave++)
        {
            composer.TryNext(plan);
            if (wave % 5 == 0)
                Assert.AreEqual(("boss.croaker", ArenaTerrain.Bare), (plan.Arrivals[0].Id.Value, plan.Terrain));
            composer.Restore(plan.Freeze(), plan);
        }
        var normal = new ArenaComposer(_catalog, new SeededRandom(1), hub);
        for (int wave = 1; wave <= 5; wave++)
            normal.TryNext(plan);
        Assert.Throws<ArgumentException>(() => composer.Restore(plan.Freeze(), plan));
    }

    [TestCase(1, 5)]
    [TestCase(9, 15)]
    [TestCase(1, 20)]
    public void RejectWrongTerrainOrPriceAndKeepOldSoloCroaker(int seed, int wave)
    {
        using var hub = new DomainEventHub();
        var rng = new SeededRandom(seed);
        var composer = new ArenaComposer(_catalog, rng, hub);
        var plan = new ArenaWavePlan();
        for (int i = 0; i < wave; i++)
            composer.TryNext(plan);
        var p = plan.Freeze();
        ArenaPlan With(ArenaTerrain terrain, ArenaArrival[] entries) =>
            new(wave, p.Objective, p.FloorId, terrain, 0, p.Random, entries, p.Bag, p.Signatures, p.RecentBosses, p.RequiredBefore);
        foreach (var t in new[] { ArenaTerrain.Bare, ArenaTerrain.Slabs, ArenaTerrain.Cover })
            if (t != p.Terrain)
                Assert.Throws<ArgumentException>(() => composer.Restore(With(t, p.Arrivals.ToArray()), plan));
        if (wave == 5)
            return;
        var rows = p.Arrivals.ToArray();
        var a = rows[1];
        rows[1] = new ArenaArrival(2, 2, a.Id, a.Role, a.Sector, false, 0, 100, a.Xp);
        Assert.Throws<ArgumentException>(() => composer.Restore(With(p.Terrain, rows), plan));
        var old = With(ArenaTerrain.Bare, new[] { rows[0] });
        composer.Restore(ArenaDiskTests.LegacyRecipe(_catalog, old, seed), plan);
        Same(old, plan.Freeze());
        Assert.AreEqual(p.Random, rng.Capture());
        for (int i = 0; i < 5; i++)
            composer.TryNext(plan);
        Assert.IsTrue(plan.Arrivals.ToArray().Any(row => row.Id.Value == "boss.duneclaw"));
        if (plan.Objective == ArenaObjective.DoubleBoss)
        {
            for (int i = 0; i < 5; i++)
                composer.TryNext(plan);
            Assert.AreEqual(ArenaObjective.Boss, plan.Objective);
            Assert.AreEqual("boss.duneclaw", plan.Arrivals[0].Id.Value);
        }
    }

    private void Create(EnemySpec[] enemies, ModeSpec mode)
    {
        var catalog = new ContentCatalog(_catalog.Characters, enemies,
            _catalog.Modes.Select(m => m.UsesStages ? m : mode).ToArray(), _catalog.Skills,
            _catalog.Trees, _catalog.Bosses, _catalog.Paths);
        using var hub = new DomainEventHub();
        _ = new ArenaComposer(catalog, new SeededRandom(0), hub);
    }

    [Test]
    public void DiskReplayThroughSixthOpeningKeepsBothHistoryAndAllFiveStreams()
    {
        using var hub = new DomainEventHub();
        var random = new SeededRandom(-505);
        var composer = new ArenaComposer(_catalog, random, hub);
        var plan = new ArenaWavePlan();
        string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var store = new LocalJsonSaveStore(dir, _catalog);
            for (int revision = 1; revision <= 12; revision++)
            {
                var sample = ArenaDiskTests.Snapshot(revision);
                if (revision % 2 == 1)
                    composer.TryNext(plan);
                var snapshot = new ArenaSnapshot(sample.Stamp, sample.HeroId, sample.Seed, sample.Phase, sample.Totals,
                    plan.Freeze(), sample.Build, sample.RestSeconds, recovered: sample.Recovered);
                store.SaveArena(snapshot).GetAwaiter().GetResult();
                var loaded = store.LoadArena().Result.Value;
                Assert.IsTrue(snapshot.Matches(loaded));
                composer.Restore(loaded.Plan, plan);
                Same(loaded.Plan, plan.Freeze());
            }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public void ArmoredProductionIsSparseAndChangesOnlyTheAssignment()
    {
        var settings = ArenaBalance.Initial();
        for (int i = 1; i < settings.Modifiers.Length; i++)
            settings.Modifiers[i].Gate = settings.Modifiers[i].Gate with { Enabled = false };
        var armorOnly = ArenaDiskTests.WithBalance(_catalog, settings);
        var balance = armorOnly.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Gate.Enabled);
        Assert.AreEqual(("modifier.armored", 11, 3, 1, ArenaBalance.PressureGroup.Sustain),
            (rule.Id.Value, rule.Gate.FirstWave, rule.Gate.Weight, rule.Limit, rule.Group));
        string[] eligible = { "enemy.frog", "enemy.scorpion", "enemy.bullfrog" };
        CollectionAssert.AreEquivalent(eligible, rule.Targets.Select(t => t.Enemy.Value));
        settings.Modifiers[0].Gate = settings.Modifiers[0].Gate with { Enabled = false };
        var disabled = ArenaDiskTests.WithBalance(_catalog, settings);
        using var hub = new DomainEventHub();
        var seen = new System.Collections.Generic.HashSet<string>();
        bool empty = false, first = false;
        foreach (int seed in new[] { 1, 7, 18, 38, 306, 2, 3, 4 })
        {
            var draw = new ArenaComposer(armorOnly, new SeededRandom(seed), hub);
            var control = new ArenaComposer(disabled, new SeededRandom(seed), hub);
            var live = new ArenaWavePlan();
            var plain = new ArenaWavePlan();
            for (int wave = 1; wave <= (seed == 1 ? 51 : 26); wave++)
            {
                Assert.True(draw.TryNext(live) && control.TryNext(plain));
                var plan = live.Freeze();
                var baseline = plain.Freeze();
                Assert.IsEmpty(baseline.Modifiers);
                Assert.AreEqual(baseline.Random, plan.Random);
                Assert.AreEqual((plain.Objective, plain.Cost, plain.Cap), (live.Objective, live.Cost, live.Cap));
                CollectionAssert.AreEqual(baseline.Arrivals, plan.Arrivals);
                Assert.LessOrEqual(plan.Modifiers.Count, 1);
                string label = "ordinary";
                if (plan.Modifiers.Count == 0)
                    empty |= wave > 10 && wave % 5 != 0 && plan.Arrivals.Any(a =>
                        a.Role == ArenaRole.Required && !a.Elite && eligible.Contains(a.Id.Value));
                else
                {
                    Assert.True(wave >= 11 && wave % 5 != 0);
                    first |= wave == 11;
                    var m = plan.Modifiers.Single();
                    var row = plan.Arrivals[m.Ordinal - 1];
                    Assert.AreEqual(new ArenaPlan.Modifier(row.Ordinal, rule.Id, new ArenaPlan.Armored(.25f, .5f)), m);
                    Assert.False(row.Elite);
                    Assert.AreEqual(ArenaRole.Required, row.Role);
                    Assert.Contains(row.Id.Value, eligible);
                    seen.Add(row.Id.Value);
                    label = $"{row.Ordinal} {row.Id.Value}";
                }
                if (wave is 10 or 11 or 12 or 16 or 21 or 26 or 51)
                    TestContext.WriteLine($"seed={seed} W{wave} {plan.Objective} {label}");
            }
        }
        Assert.True(empty);
        Assert.True(first);
        CollectionAssert.AreEquivalent(eligible, seen);
    }

    [Test]
    public void HasteProductionKeepsTheRecipeAndUsesIndependentGates()
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Id.Value == "modifier.haste");
        Assert.AreEqual((new ArenaBalance.Gate(true, 11, 3), 1, ArenaBalance.PressureGroup.Haste, .15f),
            (rule.Gate, rule.Limit, rule.Group, balance.Effects.HasteMove));
        string[] eligible = { "enemy.frog", "enemy.scorpion", "enemy.pitcher", "enemy.jackal" };
        CollectionAssert.AreEquivalent(eligible, rule.Targets.Select(t => t.Enemy.Value));
        var settings = ArenaBalance.Initial();
        for (int i = 2; i < settings.Modifiers.Length; i++)
            settings.Modifiers[i].Gate = settings.Modifiers[i].Gate with { Enabled = false };
        var historical = ArenaDiskTests.WithBalance(_catalog, settings);
        settings.Modifiers[0].Gate = settings.Modifiers[0].Gate with { Enabled = false };
        var hasteOnly = ArenaDiskTests.WithBalance(_catalog, settings);
        settings.Modifiers[1].Gate = settings.Modifiers[1].Gate with { Enabled = false };
        var disabled = ArenaDiskTests.WithBalance(_catalog, settings);
        using var hub = new DomainEventHub();
        var seen = new System.Collections.Generic.HashSet<string>();
        bool first = false, mixed = false, independent = false;
        foreach (int seed in new[] { 1, 7, 18, 38, 306, 2, 3, 4, 34, 52 })
        {
            var live = new ArenaComposer(historical, new SeededRandom(seed), hub);
            var single = new ArenaComposer(hasteOnly, new SeededRandom(seed), hub);
            var plain = new ArenaComposer(disabled, new SeededRandom(seed), hub);
            var a = new ArenaWavePlan();
            var b = new ArenaWavePlan();
            var c = new ArenaWavePlan();
            for (int wave = 1; wave <= 26; wave++)
            {
                Assert.True(live.TryNext(a) && single.TryNext(b) && plain.TryNext(c));
                var baseline = c.Freeze();
                Assert.IsEmpty(baseline.Modifiers);
                foreach (var draw in new[] { a, b })
                {
                    var plan = draw.Freeze();
                    Assert.AreEqual((baseline.Random, baseline.Regular, c.Objective, c.Cost, c.Cap),
                        (plan.Random, plan.Regular, draw.Objective, draw.Cost, draw.Cap));
                    CollectionAssert.AreEqual(baseline.Arrivals, plan.Arrivals);
                    var mods = plan.Modifiers;
                    if (wave <= 10 || wave % 5 == 0)
                        Assert.IsEmpty(mods);
                    Assert.LessOrEqual(mods.Count, Math.Min(balance.RollAt(wave).Limit, draw == a ? 2 : 1));
                    Assert.AreEqual(mods.Count, mods.Select(m => m.Id).Distinct().Count());
                    Assert.AreEqual(mods.Count, mods.Select(m => m.Ordinal).Distinct().Count());
                    foreach (var m in mods)
                    {
                        var row = plan.Arrivals[m.Ordinal - 1];
                        Assert.AreEqual((m.Ordinal, ArenaRole.Required, false), (row.Ordinal, row.Role, row.Elite));
                        if (m.Id != rule.Id)
                        {
                            Assert.AreSame(a, draw);
                            Assert.AreEqual(new ArenaPlan.Armored(.25f, .5f), m.Effect);
                            Assert.Contains(row.Id.Value, new[] { "enemy.frog", "enemy.scorpion", "enemy.bullfrog" });
                            continue;
                        }
                        Assert.AreEqual(new ArenaPlan.Haste(.15f), m.Effect);
                        Assert.Contains(row.Id.Value, eligible);
                        if (draw == b)
                        {
                            independent = true;
                            continue;
                        }
                        first |= wave == 11;
                        mixed |= mods.Count == 2;
                        seen.Add(row.Id.Value);
                        TestContext.WriteLine($"seed={seed} W{wave} {plan.Objective} {row.Ordinal} {row.Id.Value} count={mods.Count}");
                    }
                }
            }
        }
        Assert.True(first && mixed && independent, $"W11={first} mixed={mixed} independent={independent}");
        CollectionAssert.AreEquivalent(eligible, seen);
    }

    [Test]
    public void ShieldProductionKeepsRecipesAndSharesTheSustainLimit()
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Id.Value == "modifier.shielded");
        Assert.AreEqual((new ArenaBalance.Gate(true, 11, 2), 1, ArenaBalance.PressureGroup.Sustain, 1, .4f),
            (rule.Gate, rule.Limit, rule.Group, balance.Limits.SustainLimit, balance.Effects.ShieldHp));
        string[] eligible = { "enemy.frog", "enemy.scorpion", "enemy.pitcher" };
        CollectionAssert.AreEquivalent(eligible, rule.Targets.Select(t => t.Enemy.Value));
        string[] ids = { "modifier.armored", "modifier.haste", "modifier.shielded", "modifier.regeneration", "modifier.berserker", "modifier.commander", "modifier.enraged" };
        var regen = balance.Modifiers.Single(m => m.Id.Value == ids[3]);
        Assert.AreEqual((16, 2, 1, ArenaBalance.PressureGroup.Sustain, true),
            (regen.Gate.FirstWave, regen.Gate.Weight, regen.Limit, regen.Group, balance.Limits.ExcludeRegenerationWithHealer));
        CollectionAssert.AreEquivalent(new[] { ("enemy.bullfrog", 200), ("enemy.scorpion", 100) },
            regen.Targets.Select(t => (t.Enemy.Value, t.Weight)));
        var patients = new System.Collections.Generic.HashSet<string>();
        bool firstRegen = false, fastRegen = false, liveArmor = false, liveShield = false;
        using var hub = new DomainEventHub();
        var disabled = ArenaDiskTests.WithTestModifiers(_catalog, ArenaBalance.Initial());
        var targets = new System.Collections.Generic.HashSet<string>();
        bool first = false, fastShield = false, fastArmor = false;
        for (int mask = 0; mask < 128; mask++)
        {
            var settings = ArenaBalance.Initial();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(ids[i], settings.Modifiers[i].Id.Value);
                settings.Modifiers[i].Gate = settings.Modifiers[i].Gate with { Enabled = (mask & (1 << i)) != 0 };
            }
            // Preserve the seven-gate replay. ExplosiveSwitches covers all eight.
            settings.Modifiers[7].Gate = settings.Modifiers[7].Gate with { Enabled = false };
            var catalog = ArenaDiskTests.WithBalance(_catalog, settings);
            int seen = 0;
            // Seed 269 gives a healer-free W16 with a winning Scorpion ticket.
            foreach (int seed in new[] { 1, 7, 18, 38, 306, 2, 3, 4, 34, 52, 269 })
            {
                var baseline = new ArenaComposer(disabled, new SeededRandom(seed), hub);
                var mixed = new ArenaComposer(catalog, new SeededRandom(seed), hub);
                var a = new ArenaWavePlan();
                var b = new ArenaWavePlan();
                for (int wave = 1; wave <= 26; wave++)
                {
                    Assert.True(baseline.TryNext(a) && mixed.TryNext(b));
                    var plain = a.Freeze();
                    var plan = b.Freeze();
                    Assert.IsEmpty(plain.Modifiers);
                    Assert.AreEqual((plain.Random, plain.Regular, a.Objective, a.Cost, a.Cap),
                        (plan.Random, plan.Regular, b.Objective, b.Cost, b.Cap));
                    CollectionAssert.AreEqual(plain.Arrivals, plan.Arrivals);
                    var mods = plan.Modifiers;
                    if (wave <= 10 || wave % 5 == 0)
                        Assert.IsEmpty(mods);
                    Assert.LessOrEqual(mods.Count, Math.Min(balance.RollAt(wave).Limit, mask < 16 ? 2 : 3));
                    Assert.AreEqual(mods.Count, mods.Select(m => m.Ordinal).Distinct().Count());
                    Assert.AreEqual(mods.Count, mods.Select(m => m.Id).Distinct().Count());
                    Assert.LessOrEqual(mods.Count(m => m.Effect is ArenaPlan.Shielded or ArenaPlan.Armored or ArenaPlan.Regeneration), 1);
                    foreach (var m in mods)
                    {
                        int index = Array.IndexOf(ids, m.Id.Value);
                        Assert.GreaterOrEqual(index, 0);
                        seen |= 1 << index;
                        var row = plan.Arrivals[m.Ordinal - 1];
                        Assert.AreEqual((m.Ordinal, ArenaRole.Required, false), (row.Ordinal, row.Role, row.Elite));
                        Assert.True(balance.Modifiers.Single(r => r.Id == m.Id).Targets.Any(t => t.Enemy == row.Id));
                        if (m.Effect is ArenaPlan.Enraged)
                        {
                            Assert.GreaterOrEqual(wave, 21);
                            Assert.AreNotEqual(ArenaObjective.Hazard, plan.Objective);
                            Assert.False(mods.Any(other => other.Effect is ArenaPlan.Berserker or ArenaPlan.Commander or ArenaPlan.Explosive));
                            Assert.AreEqual(new ArenaPlan.Enraged(8, .1f, .05f, 5, 8), m.Effect);
                        }
                        if (m.Effect is ArenaPlan.Commander)
                        {
                            Assert.GreaterOrEqual(wave, 21);
                            Assert.AreNotEqual(ArenaObjective.Hazard, plan.Objective);
                            Assert.False(mods.Any(other => other.Effect is ArenaPlan.Berserker or ArenaPlan.Enraged or ArenaPlan.Explosive));
                            Assert.AreEqual(new ArenaPlan.Commander(6, .25f, .15f), m.Effect);
                            if (mask == 63)
                                TestContext.WriteLine($"commander seed={seed} W{wave} {plan.Objective} " +
                                    string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
                        }
                        if (m.Effect is ArenaPlan.Berserker)
                        {
                            Assert.GreaterOrEqual(wave, 16);
                            Assert.AreNotEqual(ArenaObjective.Hazard, plan.Objective);
                            Assert.AreEqual(new ArenaPlan.Berserker(.3f, .3f, .2f, 3, 1), m.Effect);
                            if (mask == 31)
                                TestContext.WriteLine($"berserker seed={seed} W{wave} {plan.Objective} " +
                                    string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
                        }
                        if (m.Id == regen.Id)
                        {
                            Assert.GreaterOrEqual(wave, 16);
                            Assert.False(plan.Arrivals.Any(r => r.Id.Value is "enemy.shaman" or "enemy.jackal-priest"));
                            Assert.AreEqual(new ArenaPlan.Regeneration(2, .05f, .4f), m.Effect);
                            if (mask == 15)
                            {
                                firstRegen |= wave == 16;
                                fastRegen |= mods.Count == 2;
                                patients.Add(row.Id.Value);
                                TestContext.WriteLine($"regen seed={seed} W{wave} {plan.Objective} " +
                                    string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
                            }
                        }
                        if (m.Id != rule.Id)
                            continue;
                        Assert.AreEqual(new ArenaPlan.Shielded(.4f), m.Effect);
                        Assert.Contains(row.Id.Value, eligible);
                        if (mask != 7)
                            continue;
                        first |= wave == 11;
                        fastShield |= mods.Count == 2;
                        targets.Add(row.Id.Value);
                        TestContext.WriteLine($"shield seed={seed} W{wave} {plan.Objective} " +
                            string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
                    }
                    if (mask == 15 && mods.Count == 2)
                    {
                        liveArmor |= mods.Any(m => m.Effect is ArenaPlan.Armored);
                        liveShield |= mods.Any(m => m.Effect is ArenaPlan.Shielded);
                    }
                    fastArmor |= mask == 7 && mods.Count == 2 && mods.Any(m => m.Effect is ArenaPlan.Armored);
                }
            }
            Assert.AreEqual(mask, seen);
        }
        Assert.True(first && fastShield && fastArmor);
        Assert.True(liveArmor && liveShield);
        Assert.True(firstRegen && fastRegen, $"first={firstRegen}, pair={fastRegen}");
        CollectionAssert.AreEquivalent(new[] { "enemy.bullfrog", "enemy.scorpion" }, patients);
        CollectionAssert.AreEquivalent(eligible, targets);
    }

    [Test]
    public void BerserkerProductionEligibilityAndCombinations()
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Id.Value == "modifier.berserker");
        Assert.AreEqual((new ArenaBalance.Gate(true, 16, 2), 1, ArenaBalance.PressureGroup.Offense, 1),
            (rule.Gate, rule.Limit, rule.Group, balance.Limits.OffensiveLimit));
        CollectionAssert.AreEquivalent(new[] { ("enemy.bullfrog", 200), ("enemy.scorpion", 200), ("enemy.frog", 200) },
            rule.Targets.Select(t => (t.Enemy.Value, t.Weight)));
        var remaining = new System.Collections.Generic.HashSet<string> { "enemy.bullfrog", "enemy.scorpion", "enemy.frog",
            "modifier.armored", "modifier.haste", "modifier.shielded", "modifier.regeneration", "W16", "triple", "healer" };
        using var hub = new DomainEventHub();
        for (int seed = 1; seed <= 120 && remaining.Count != 0; seed++)
        {
            var composer = new ArenaComposer(_catalog, new SeededRandom(seed), hub);
            var scratch = new ArenaWavePlan();
            for (int wave = 1; wave <= 32; wave++)
            {
                Assert.True(composer.TryNext(scratch));
                if (wave < 16)
                    continue;
                var plan = scratch.Freeze();
                var mods = plan.Modifiers;
                if (!mods.Any(m => m.Id == rule.Id))
                    continue;
                var rage = mods.Single(m => m.Id == rule.Id);
                Assert.AreNotEqual(ArenaObjective.Hazard, plan.Objective);
                bool sample = remaining.Remove(plan.Arrivals[rage.Ordinal - 1].Id.Value);
                foreach (var m in mods)
                    sample |= remaining.Remove(m.Id.Value);
                if (wave == 16)
                    sample |= remaining.Remove("W16");
                if (mods.Count == 3)
                    sample |= remaining.Remove("triple");
                bool support = plan.Arrivals.Any(r => r.Id.Value is "enemy.shaman" or "enemy.jackal-priest");
                if (support)
                    sample |= remaining.Remove("healer");
                if (sample)
                    TestContext.WriteLine($"example seed={seed} W{wave} {plan.Objective} healer={support} " +
                        string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
            }
        }
        Assert.IsEmpty(remaining);
    }

    [Test]
    public void CommanderProductionExamples() => OffensiveExamples("commander", "enemy.bullfrog");

    [Test]
    public void EnragedProductionExamples() => OffensiveExamples("enraged", "enemy.scorpion");

    private void OffensiveExamples(string effect, string second)
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Id.Value == "modifier." + effect);
        Assert.AreEqual((new ArenaBalance.Gate(true, 21, 1), 1, ArenaBalance.PressureGroup.Offense, 1),
            (rule.Gate, rule.Limit, rule.Group, balance.Limits.OffensiveLimit));
        CollectionAssert.AreEquivalent(new[] { (second, 100), ("enemy.frog", 100) },
            rule.Targets.Select(t => (t.Enemy.Value, t.Weight)));
        var remaining = new System.Collections.Generic.HashSet<string> { second, "enemy.frog",
            "modifier.armored", "modifier.haste", "modifier.shielded", "modifier.regeneration", "W21", "triple", "healer" };
        using var hub = new DomainEventHub();
        for (int seed = 1; seed <= 160 && remaining.Count != 0; seed++)
        {
            var composer = new ArenaComposer(_catalog, new SeededRandom(seed), hub);
            var scratch = new ArenaWavePlan();
            for (int wave = 1; wave <= 32; wave++)
            {
                Assert.True(composer.TryNext(scratch));
                if (wave < 21)
                    continue;
                var plan = scratch.Freeze();
                var mods = plan.Modifiers;
                if (!mods.Any(m => m.Id == rule.Id))
                    continue;
                var flag = mods.Single(m => m.Id == rule.Id);
                Assert.AreNotEqual(ArenaObjective.Hazard, plan.Objective);
                bool sample = remaining.Remove(plan.Arrivals[flag.Ordinal - 1].Id.Value);
                foreach (var m in mods)
                    sample |= remaining.Remove(m.Id.Value);
                if (wave == 21)
                    sample |= remaining.Remove("W21");
                if (mods.Count == 3)
                    sample |= remaining.Remove("triple");
                bool support = plan.Arrivals.Any(r => r.Id.Value is "enemy.shaman" or "enemy.jackal-priest");
                if (support)
                    sample |= remaining.Remove("healer");
                if (sample)
                    TestContext.WriteLine($"{effect} seed={seed} W{wave} {plan.Objective} healer={support} " +
                        string.Join(" ", mods.Select(s => $"{s.Ordinal}={plan.Arrivals[s.Ordinal - 1].Id.Value}/{s.Id.Value}")));
            }
        }
        Assert.IsEmpty(remaining);
    }

    [Test]
    public void AssignmentsFollowAcceptedOrdinalsWithoutChangingTheDraw()
    {
        var production = _catalog.Mode(ArenaSnapshot.Mode);
        Assert.AreEqual(17, production.Roster.Count);
        Assert.AreEqual(8, production.Balance.Modifiers.Count);
        CollectionAssert.AreEquivalent(new[] { "modifier.armored", "modifier.haste", "modifier.shielded", "modifier.regeneration",
            "modifier.berserker", "modifier.commander", "modifier.enraged", "modifier.explosive" },
            production.Balance.Modifiers.Where(m => m.Gate.Enabled).Select(m => m.Id.Value));
        var disabled = ArenaDiskTests.WithTestModifiers(_catalog, ArenaBalance.Initial());
        var settings = ArenaBalance.Initial();
        var ids = settings.Modifiers.Select(m => m.Id.Value).ToArray();
        var enabled = ArenaDiskTests.WithTestModifiers(_catalog, settings, ids);
        Array.Reverse(settings.Modifiers);
        Array.Reverse(settings.Bands);
        foreach (var m in settings.Modifiers)
            Array.Reverse(m.Eligible);
        var reverse = ArenaDiskTests.WithTestModifiers(new ContentCatalog(_catalog.Characters,
            _catalog.Enemies.Reverse().ToArray(), _catalog.Modes.Reverse().ToArray(), _catalog.Skills,
            _catalog.Trees, _catalog.Bosses, _catalog.Paths), settings, ids);
        settings.Modifiers[0] = default;
        settings.Bands[0] = default;
        var profile = new ArenaXpProfile(production.Xp);
        var originalXp = new ArenaXpAllocation(_catalog);
        var assignedXp = new ArenaXpAllocation(enabled);
        using var hub = new DomainEventHub();
        foreach (int seed in new[] { 1, 7, 38, 306 })
        {
            var random = new SeededRandom(seed);
            var control = new ArenaComposer(disabled, new SeededRandom(seed), hub);
            var draw = new ArenaComposer(enabled, random, hub);
            var other = new ArenaComposer(reverse, new SeededRandom(seed), hub);
            var plain = new ArenaWavePlan();
            var live = new ArenaWavePlan();
            var reordered = new ArenaWavePlan();
            for (int wave = 1; wave <= (seed == 1 ? 51 : 26); wave++)
            {
                Assert.True(control.TryNext(plain) && draw.TryNext(live) && other.TryNext(reordered));
                var before = plain.Freeze();
                Assert.IsEmpty(before.Modifiers);
                var first = live.ModifierAt(1);
                var after = live.Freeze();
                Assert.AreSame(after, live.Freeze());
                Assert.AreEqual(first, live.ModifierAt(1));
                Assert.AreEqual(before.Random, random.Capture());
                Assert.AreEqual(before.Random, after.Random);
                Assert.AreEqual(control.Draws, draw.Draws);
                Assert.AreEqual((plain.Objective, plain.Cost, plain.Budget, plain.Cap, plain.Duration),
                    (live.Objective, live.Cost, live.Budget, live.Cap, live.Duration));
                CollectionAssert.AreEqual(before.Arrivals, after.Arrivals);
                int budget = profile.Budget(wave, false);
                originalXp.Allocate(plain.Arrivals, plain.Objective, budget);
                assignedXp.Allocate(live.Arrivals, live.Objective, budget);
                foreach (var row in live.Arrivals)
                    Assert.AreEqual(originalXp.Share(row.Ordinal), assignedXp.Share(row.Ordinal));
                CollectionAssert.AreEqual(before.Signatures, after.Signatures);
                CollectionAssert.AreEqual(before.Bag, after.Bag);
                CollectionAssert.AreEqual(before.RecentBosses, after.RecentBosses);
                CollectionAssert.AreEqual(before.SpentSolos, after.SpentSolos);
                CollectionAssert.AreEqual(before.SpentPairs, after.SpentPairs);
                CollectionAssert.AreEqual(after.Modifiers, reordered.Freeze().Modifiers);
                Assert.AreEqual(after.Random, reordered.Freeze().Random);
                if (wave <= 10 || wave % 5 == 0)
                    Assert.IsEmpty(after.Modifiers);
                if (wave == 11 && seed == 1)
                    Assert.IsEmpty(after.Modifiers);
                if (wave == 11 && seed == 306)
                    Assert.AreEqual(1, after.Modifiers.Count);
                if ((wave == 11 && seed is 1 or 7) || wave == 51)
                {
                    var expected = wave == 51 ? (ArenaObjective.Survival, 28, 201, 17350414088898840560UL)
                        : seed == 1 ? (ArenaObjective.Normal, 10, 82, 6544412051784703543UL)
                        : (ArenaObjective.Hazard, 8, 82, 1655174595414042213UL);
                    Assert.AreEqual(expected, (live.Objective, live.Count, live.Cost, after.Random.Spawn));
                }
                if (wave is 11 or 16 or 21 or 26 or 51)
                {
                    var r = after.Random;
                    string rows = string.Join(",", after.Modifiers.Select(m => $"{m.Ordinal}={m.Id}"));
                    TestContext.WriteLine($"{seed} W{wave} {live.Objective} {live.Cost}/{live.Budget} weights={after.Arrivals.Sum(a => a.Xp)} xp={budget} " +
                        $"{r.Spawn}/{r.Offers}/{r.Affixes}/{r.Drops}/{r.Misc} [{rows}]");
                }
            }
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DrawWithoutGarbage(bool modifiers)
    {
        using var hub = new DomainEventHub();
        var settings = ArenaBalance.Initial();
        var catalog = modifiers ? ArenaDiskTests.WithTestModifiers(_catalog, settings,
            settings.Modifiers.Select(m => m.Id.Value).ToArray()) : _catalog;
        var composer = new ArenaComposer(catalog, new SeededRandom(456), hub);
        var plan = new ArenaWavePlan();
        AllocationAssert.None(() =>
        {
            composer.Reset();
            for (int i = 0; i < 100; i++)
                composer.TryNext(plan);
        });
    }
}
