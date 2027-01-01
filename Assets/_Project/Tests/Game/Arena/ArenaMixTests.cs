using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed class ArenaMixTests
{
    private ContentCatalog _catalog;

    [OneTimeSetUp]
    public void ReadContent() => _catalog = ArenaDiskTests.Catalog();

    // Exercise the post-acceptance step alone with known ordinals, including conflicts
    // the current roster cannot produce. Full draws below cover the actual acceptance path.
    private ArenaPlan.Modifier[] Assign(int wave, int seed, string enabled, string bodies,
        ArenaObjective objective = ArenaObjective.Normal, bool trial = false, ArenaBalance.Settings? input = null)
    {
        var settings = input ?? ArenaBalance.Initial();
        if (!trial)
            for (int i = 1; i < settings.Bands.Length; i++)
                settings.Bands[i].ChancePercent = 100;
        var catalog = ArenaDiskTests.WithTestModifiers(_catalog, settings,
            enabled.Split(' ').Select(s => "modifier." + s).ToArray());
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(catalog, new SeededRandom(seed), hub);
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var plan = new ArenaWavePlan();
        var rows = (ArenaArrival[])typeof(ArenaWavePlan).GetField("Entries", hidden).GetValue(plan);
        var names = bodies.Split(' ');
        typeof(ArenaWavePlan).GetProperty("Count").SetValue(plan, names.Length);
        typeof(ArenaWavePlan).GetProperty("Wave").SetValue(plan, wave);
        typeof(ArenaWavePlan).GetProperty("Objective").SetValue(plan, objective);
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            var role = name.EndsWith("!") ? ArenaRole.Marked : ArenaRole.Required;
            int group = i / (names.Length > 10 ? 4 : 2);
            rows[i] = new ArenaArrival(i + 1, group + 1, new ContentId("enemy." + name.TrimEnd('!', '*')),
                role, ArenaSector.East, name.EndsWith("*"), group * 8, 4, 1);
        }
        typeof(ArenaComposer).GetMethod("AssignModifiers", hidden).Invoke(composer, new object[] { plan });
        return Enumerable.Range(1, names.Length).Select(plan.ModifierAt).Where(m => m.HasValue)
            .Select(m => m.Value).ToArray();
    }

    [TestCase(11, 1221, 1219, 10, 1)]
    [TestCase(16, 623, 310, 15, 2)]
    [TestCase(21, 129, 73, 20, 2)]
    [TestCase(26, 2701, 925, 25, 3)]
    public void OrdinalChanceStraddlesEachBand(int wave, int hit, int miss, int percent, int limit)
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        Assert.AreEqual(new ArenaBalance.Roll(wave, percent / 100f, limit), balance.RollAt(wave));
        Assert.AreEqual(balance.RollAt(wave - 1), balance.RollAt(wave - 5));
        Assert.AreEqual(1, Assign(wave, hit, "haste", "frog", trial: true).Length);
        Assert.IsEmpty(Assign(wave, miss, "haste", "frog", trial: true));
        Assert.IsEmpty(Assign(wave, miss, "armored haste shielded", "frog", trial: true));
        Assert.AreEqual(limit, Assign(wave, hit, "armored haste explosive", "frog frog frog frog").Length);
    }

    [TestCase("armored", 11, "frog scorpion bullfrog")]
    [TestCase("haste", 11, "frog scorpion pitcher jackal")]
    [TestCase("shielded", 11, "frog scorpion pitcher")]
    [TestCase("regeneration", 16, "bullfrog scorpion")]
    [TestCase("berserker", 16, "frog scorpion bullfrog")]
    [TestCase("commander", 21, "frog bullfrog")]
    [TestCase("enraged", 21, "frog scorpion")]
    [TestCase("explosive", 16, "frog scorpion")]
    public void DirectSubsetsAndIndependentUnlocks(string modifier, int first, string allowed)
    {
        var input = ArenaBalance.Initial();
        var definition = input.Modifiers.Single(m => m.Id.Value == "modifier." + modifier);
        Assert.AreEqual(first, definition.Gate.FirstWave);
        CollectionAssert.AreEquivalent(allowed.Split(' ').Select(s => "enemy." + s), definition.Eligible.Select(t => t.Enemy.Value));
        string target = allowed.Split(' ')[0];
        Assert.IsEmpty(Assign(first - 2, 1, modifier, target));
        foreach (string enemy in allowed.Split(' '))
        {
            var selected = Assign(first, 1, modifier, enemy).Single();
            Assert.AreEqual((1, definition.Id), (selected.Ordinal, selected.Id));
            Assert.NotNull(selected.Effect);
        }
        Assert.IsEmpty(Assign(26, 1, modifier, "bullfrog* " + target + "! brood scorpling glassback mossguard " +
            "shaman jackal-priest beetle panther thorn_pitcher hooktail-scorpion viper crosswind-viper twinshot-bombardier",
            ArenaObjective.Hunt));
        var escort = Assign(26, 1, modifier, target + "! " + target, ArenaObjective.Hunt);
        Assert.AreEqual(2, escort.Single().Ordinal);
        int onHazard = modifier is "commander" or "enraged" or "berserker" or "explosive" ? 0 : 1;
        Assert.AreEqual(onHazard, Assign(26, 1, modifier, target, ArenaObjective.Hazard).Length);
    }

    // MODW tickets for the first ordinal. Zeros at either end of the filtered pool
    // cannot claim a boundary. Scorpion receives 100 units to Haste's 300 at W16.
    [TestCase(11, 638, 0, "armored")]
    [TestCase(11, 82, 299, "armored")]
    [TestCase(11, 360, 300, "haste")]
    [TestCase(11, 141, 599, "haste")]
    [TestCase(11, 608, 600, "shielded")]
    [TestCase(11, 177, 799, "shielded")]
    [TestCase(16, 371, 299, "haste")]
    [TestCase(16, 78, 300, "regeneration")]
    [TestCase(16, 552, 399, "regeneration")]
    public void WeightedTicketEndpoints(int wave, int seed, int ticket, string winner)
    {
        var mix = (Func<int, int, uint>)typeof(ModeSpec).GetMethod("Mix", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<int, int, uint>));
        Assert.AreEqual(ticket, mix(1, unchecked((int)mix(wave, seed)) ^ 0x4D4F4457) % (wave == 11 ? 800u : 400u));
        string gates = wave == 11 ? "shielded armored haste" : "regeneration haste";
        var chosen = Assign(wave, seed, gates, "scorpion").Single();
        Assert.AreEqual("modifier." + winner, chosen.Id.Value, $"ticket {ticket}");
    }

    [TestCase(299, 0, "armored")]
    [TestCase(371, 299, "armored")]
    [TestCase(578, 300, "regeneration")]
    [TestCase(432, 499, "regeneration")]
    public void RegenerationBullfrogTickets(int seed, int ticket, string winner)
    {
        var mix = (Func<int, int, uint>)typeof(ModeSpec).GetMethod("Mix", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<int, int, uint>));
        Assert.AreEqual(ticket, mix(1, unchecked((int)mix(16, seed)) ^ 0x4D4F4457) % 500);
        var chosen = Assign(16, seed, "armored regeneration", "bullfrog").Single();
        Assert.AreEqual("modifier." + winner, chosen.Id.Value);
    }

    [Test]
    public void EnragedTicketsAndPressure()
    {
        var mix = (Func<int, int, uint>)typeof(ModeSpec).GetMethod("Mix", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<int, int, uint>));
        foreach (int ticket in new[] { 0, 299, 300, 399 })
        {
            int seed = Enumerable.Range(1, 20000).First(s =>
                mix(1, unchecked((int)mix(21, s)) ^ 0x4D4F4457) % 400 == ticket);
            var pick = Assign(21, seed, "enraged armored", "scorpion").Single();
            Assert.AreEqual(ticket < 300 ? "modifier.armored" : "modifier.enraged", pick.Id.Value);
            TestContext.WriteLine($"ticket={ticket} seed={seed} {pick.Id.Value}");
        }
        Assert.IsEmpty(Assign(20, 1, "enraged", "frog scorpion"));
        Assert.IsEmpty(Assign(21, 1, "enraged", "bullfrog jackal pitcher"));
        foreach (string gates in new[] { "enraged", "enraged berserker", "enraged commander", "enraged explosive" })
        {
            Assert.IsEmpty(Assign(26, 1, gates, "frog scorpion", ArenaObjective.Hazard));
            var choices = Assign(26, 1, gates, "frog scorpion");
            Assert.IsNotEmpty(choices);
            if (choices.Length != 1)
            {
                Assert.AreEqual(2, choices.Length);
                Assert.True(choices.All(m => m.Effect is ArenaPlan.Explosive));
            }
        }
    }

    [Test]
    public void CommanderTicketsAndPressure()
    {
        var mix = (Func<int, int, uint>)typeof(ModeSpec).GetMethod("Mix", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<int, int, uint>));
        foreach (int ticket in new[] { 0, 299, 300, 399 })
        {
            int seed = Enumerable.Range(1, 20000).First(s =>
                mix(1, unchecked((int)mix(21, s)) ^ 0x4D4F4457) % 400 == ticket);
            var pick = Assign(21, seed, "commander armored", "bullfrog").Single();
            Assert.AreEqual(ticket < 300 ? "modifier.armored" : "modifier.commander", pick.Id.Value);
            TestContext.WriteLine($"ticket={ticket} seed={seed} {pick.Id.Value}");
        }
        Assert.IsEmpty(Assign(20, 1, "commander", "frog bullfrog"));
        Assert.IsEmpty(Assign(21, 1, "commander", "scorpion jackal pitcher"));
        Assert.IsEmpty(Assign(21, 1, "commander", "frog bullfrog", ArenaObjective.Hazard));
        foreach (string gates in new[] { "commander", "commander berserker", "commander enraged", "commander explosive" })
            Assert.AreEqual(1, Assign(26, 1, gates, "bullfrog frog scorpion").Length);
    }

    [Test]
    public void BerserkerTicketsAndPressure()
    {
        foreach (var (seed, winner) in new[] { (299, "armored"), (371, "armored"), (578, "berserker"), (432, "berserker") })
        {
            // Same ordinal and 500-ticket pool as RegenerationBullfrogTickets above.
            var chosen = Assign(16, seed, "armored berserker", "bullfrog").Single();
            Assert.AreEqual("modifier." + winner, chosen.Id.Value);
        }
        Assert.IsEmpty(Assign(15, 1, "berserker", "frog"));
        Assert.IsEmpty(Assign(16, 1, "berserker", "frog scorpion bullfrog", ArenaObjective.Hazard));
        foreach (string ally in new[] { "shaman", "jackal-priest" })
            Assert.AreEqual(2, Assign(16, 1, "berserker", ally + " frog").Single().Ordinal);
        foreach (string opponent in new[] { "explosive", "commander", "enraged", "berserker" })
        {
            string gates = opponent == "berserker" ? opponent : "berserker " + opponent;
            Assert.AreEqual(1, Assign(26, 1, gates, "bullfrog frog scorpion frog").Length);
        }
    }

    [Test]
    public void RegenerationChecksEveryHealerBeforeTheFirstRoll()
    {
        foreach (var support in new[] { "shaman", "jackal-priest", "shaman jackal-priest" })
        {
            foreach (var recipe in new[] { support + " bullfrog scorpion", "bullfrog scorpion " + support })
            {
                Assert.IsEmpty(Assign(16, 1, "regeneration", recipe));
                foreach (string other in new[] { "armored", "shielded" })
                    Assert.AreEqual("modifier." + other, Assign(16, 1, "regeneration " + other, recipe).Single().Id.Value);
            }
        }
        Assert.IsEmpty(Assign(16, 1, "regeneration", "bullfrog* scorpion! pitcher jackal frog brood glassback mossguard"));
        Assert.AreEqual(1, Assign(16, 1, "regeneration", "bullfrog scorpion bullfrog").Length);
    }

    [Test]
    public void SwitchesCannotShiftAnotherOrdinalOrFillAnEmptySlot()
    {
        // W11 seed 306 misses ordinal two and hits four. Enabling Shielded makes
        // the Pitcher eligible but never moves the chance roll on the later Frog.
        const string bodies = "beetle pitcher beetle frog";
        var plain = Assign(11, 306, "armored", bodies, trial: true).Single();
        var expanded = Assign(11, 306, "armored shielded", bodies, trial: true).Single();
        Assert.AreEqual(4, plain.Ordinal);
        Assert.AreEqual(plain.Ordinal, expanded.Ordinal);
        Assert.IsEmpty(Assign(11, 306, "commander", bodies, trial: true));
        Assert.IsEmpty(Assign(11, 306, "armored", "pitcher", trial: true));
        Assert.AreEqual("modifier.haste", Assign(11, 306, "haste", "pitcher", trial: true).Single().Id.Value);
    }

    [Test]
    public void IdOrderSurvivesDelayedGatesAndTheAuthoredCopyLimitApplies()
    {
        var settings = ArenaBalance.Initial();
        settings.Modifiers[0].Gate = new ArenaBalance.Gate(false, 27, 3);
        settings.Modifiers[1].Limit = 2;
        // Ticket 135 of 600 still belongs to Armored even though Haste unlocked first.
        var selected = Assign(27, 1, "haste armored", "frog jackal pitcher jackal", input: settings);
        CollectionAssert.AreEqual(new[] { "modifier.armored", "modifier.haste", "modifier.haste" },
            selected.Select(m => m.Id.Value));
        Assert.AreEqual(2, Assign(27, 1, "haste", "frog jackal pitcher jackal", input: settings).Length);
    }

    [TestCase("armored", "bullfrog"), TestCase("haste", "pitcher")]
    [TestCase("shielded", "pitcher"), TestCase("regeneration", "bullfrog")]
    public void BlastPressureStaysDormantButAllowsTwoCompatibleAssignments(string other, string body)
    {
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        var rule = balance.Modifiers.Single(m => m.Id.Value == "modifier.explosive");
        Assert.False(rule.Gate.Enabled);
        Assert.AreEqual((16, 2, 2), (rule.Gate.FirstWave, rule.Gate.Weight, rule.Limit));
        Assert.AreEqual(7, balance.Modifiers.Count(m => m.Gate.Enabled));
        var rows = Assign(26, 1, other + " explosive", body + " frog scorpion brood");
        CollectionAssert.AreEqual(new[] { "modifier." + other, "modifier.explosive", "modifier.explosive" },
            rows.Select(row => row.Id.Value));
        Assert.AreEqual(new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f), rows[1].Effect);
    }

    [Test]
    public void QuotasIncludeFutureGroupsAndPermitCommanderAllies()
    {
        foreach (string healer in new[] { "shaman", "jackal-priest" })
            Assert.IsEmpty(Assign(26, 1, "regeneration", "scorpion bullfrog " + healer));
        Assert.IsEmpty(Assign(26, 1, "explosive", "frog scorpion storm-caller"));
        Assert.AreEqual(1, Assign(26, 1, "armored regeneration shielded", "bullfrog pitcher scorpion").Length);
        Assert.AreEqual(1, Assign(26, 1, "commander enraged berserker", "frog bullfrog scorpion").Length);
        Assert.AreEqual(1, Assign(26, 1, "haste", "frog jackal pitcher").Length);
        Assert.AreEqual(2, Assign(26, 1, "explosive", "frog beetle scorpion frog").Length);
        Assert.AreEqual("modifier.commander", Assign(26, 1, "commander explosive", "bullfrog frog").Single().Id.Value);
        Assert.AreEqual("modifier.explosive", Assign(26, 1, "commander explosive", "scorpion bullfrog").Single().Id.Value);
        var allies = Assign(26, 1, "commander haste shielded", "jackal beetle pitcher bullfrog");
        CollectionAssert.AreEqual(new[] { 1, 3, 4 }, allies.Select(m => m.Ordinal));
        CollectionAssert.AreEqual(new[] { "modifier.haste", "modifier.shielded", "modifier.commander" },
            allies.Select(m => m.Id.Value));
        Assert.AreEqual(2, Assign(26, 1, "commander haste shielded", "jackal beetle pitcher bullfrog", ArenaObjective.Hazard).Length);
        var settings = ArenaBalance.Initial();
        settings.Modifiers[7].Limit = 1;
        settings.Limits = settings.Limits with { SustainLimit = 0, OffensiveLimit = 0 };
        Assert.AreEqual("modifier.explosive", Assign(26, 1, "armored commander explosive", "frog scorpion frog",
            input: settings).Single().Id.Value);
        settings.Modifiers[1].Gate = new ArenaBalance.Gate(false, 27, 8);
        settings.Modifiers[1].Eligible = new[] { new ArenaBalance.Eligibility(new ContentId("enemy.jackal")) };
        Assert.IsEmpty(Assign(26, 1, "haste", "jackal", input: settings));
        Assert.AreEqual(2, Assign(27, 1, "haste", "frog jackal", input: settings).Single().Ordinal);
    }

    [Test, Timeout(240000)]
    public void FullDrawAndResume()
    {
        var catalog = ArenaDiskTests.Catalog();
        var mixed = new HashSet<ContentId>();
        static bool Same(ArenaPlan a, ArenaPlan b) =>
            a.Wave == b.Wave && a.Terrain == b.Terrain && a.Duration == b.Duration && a.Objective == b.Objective && a.Random.Equals(b.Random) &&
            a.Runtime == b.Runtime && a.Regular == b.Regular && a.Pair == b.Pair && a.Terms == b.Terms &&
            a.SpentSolos.SequenceEqual(b.SpentSolos) && a.SpentPairs.SequenceEqual(b.SpentPairs) &&
            a.Appointments.SequenceEqual(b.Appointments) && a.RepeatAttacks.SequenceEqual(b.RepeatAttacks) &&
            a.RequiredBefore == b.RequiredBefore && a.Bag.SequenceEqual(b.Bag) &&
            a.Signatures.SequenceEqual(b.Signatures) && a.RecentBosses.SequenceEqual(b.RecentBosses) &&
            a.Arrivals.SequenceEqual(b.Arrivals);
        using var hub = new DomainEventHub();
        using var silent = new DomainEventHub();
        var reversed = new ContentCatalog(catalog.Characters, catalog.Enemies.Reverse().ToArray(),
            catalog.Modes.Reverse().ToArray(), catalog.Skills, catalog.Trees, catalog.Bosses, catalog.Paths);
        int fallback = 0, dunes = 0, eligible = 0, pairs = 0, reversedPairs = 0;
        var first = new int[7];
        var plan = new ArenaWavePlan();
        var control = new ArenaWavePlan();
        var directory = Environment.GetEnvironmentVariable("AR21_DIR");
        using var report = directory == null ? null : new StreamWriter(Path.Combine(directory, "sweep.csv"));
        report?.WriteLine("seed,wave,card,budget,cost,cap,total,rejections,trialsHex,invalidMask,fallback,draws,spawn,ticks,restore,duration,bag,recipe");
        ArenaDrawRetry retry = default;
        using var sub = hub.Subscribe<ArenaDrawRetry>(e => retry = e);
        var slots = new HashSet<ArenaObjective>();
        foreach (int seed in Enumerable.Range(0, 1000).Concat(new[] { -1, -505, int.MinValue, int.MaxValue }))
        {
            var random = new SeededRandom(seed);
            var initial = random.Capture();
            var composer = new ArenaComposer(catalog, random, hub);
            var replay = new ArenaComposer(reversed, new SeededRandom(seed), silent);
            int last = -1, older = -1;
            long kills = 0;
            string previousBoss = null;
            bool previousPair = false;
            ArenaObjective previous = ArenaObjective.Boss;
            for (int wave = 1; wave <= 100; wave++)
            {
                retry = default;
                long start = Stopwatch.GetTimestamp();
                bool ok = composer.TryNext(plan);
                long elapsed = Stopwatch.GetTimestamp() - start;
                if (!ok || !replay.TryNext(control) || plan.Wave != wave ||
                    !Same(plan.Freeze(), control.Freeze()))
                    Assert.Fail($"Draw or replay mismatch {seed}/{wave}");
                var save = plan.Freeze();
                start = Stopwatch.GetTimestamp();
                replay.Restore(save, control);
                long restore = Stopwatch.GetTimestamp() - start;
                if (!Same(save, control.Freeze()) || replay.Draws != 0 ||
                    wave > 5 && kills != save.RequiredBefore)
                    Assert.Fail($"History or replay mismatch {seed}/{wave}");
                if (save.Random.Offers != initial.Offers || save.Random.Affixes != initial.Affixes ||
                    save.Random.Drops != initial.Drops || save.Random.Misc != initial.Misc ||
                    wave > 5 && save.Bag.Count != ((wave >= 11 ? 7 : 6) - (wave % 5 == 0 ? 4 : wave % 5)))
                    Assert.Fail($"Unexpected cursor or remainder {seed}/{wave}");
                if (wave % 5 == 0)
                {
                    string id = plan.Arrivals[0].Id.Value;
                    bool dune = id == "boss.duneclaw";
                    if (wave == 5 && dune)
                        dunes++;
                    if (!previousPair && wave >= 20)
                        eligible++;
                    if (plan.Objective == ArenaObjective.DoubleBoss)
                    {
                        if (wave < 20 || previousPair || slots.Count != 4 || plan.Count != 2 || plan.Cap != 5 ||
                            save.Terrain != ArenaTerrain.Slabs || save.RecentBosses.Count != 3 ||
                            save.RecentBosses[0].Value != previousBoss || save.RecentBosses[1].Value != id ||
                            save.RecentBosses[2] != plan.Arrivals[1].Id || plan.Cost != 80 || plan.Budget != 80 ||
                            plan.Arrivals[1].Id.Value != (dune ? "boss.croaker" : "boss.duneclaw") ||
                            save.Arrivals.Any(a => a.Role != ArenaRole.Boss || a.Group != 1 || a.Xp != 1))
                            Assert.Fail($"Invalid pair {seed}/{wave}");
                        pairs++;
                        if (dune)
                            reversedPairs++;
                        previousPair = true;
                        kills += 2;
                    }
                    else
                    {
                        previousPair = false;
                        if (plan.Objective != ArenaObjective.Boss || id == previousBoss ||
                            !dune && id != "boss.croaker" || wave > 5 && slots.Count != 4 ||
                            save.RecentBosses.Single().Value != id ||
                            save.Terrain != (dune ? ArenaTerrain.Slabs : ArenaTerrain.Bare) ||
                            plan.Count != (wave < 15 ? 1 : wave <= 20 ? 3 : 5) ||
                            plan.Cap != plan.Count + (dune ? 3 : 0) ||
                            save.Arrivals.Skip(1).Any(a => a.Role != ArenaRole.Support || a.Group != 2 || a.Xp != 0) ||
                            save.Arrivals.Skip(1).Sum(a => a.Price) > (wave <= 20 ? 12 : 20))
                            Assert.Fail($"Appointment or block {seed}/{wave}");
                        previousBoss = id;
                        kills++;
                    }
                    slots.Clear();
                }
                else
                {
                    if (wave % 5 == 1 && wave >= 6)
                        first[(int)plan.Objective]++;
                    if (retry.Fallback)
                        fallback++;
                    int lead = (int)plan.Arrivals[0].Sector;
                    if (wave >= 6 && (lead == last || lead == older || previous == plan.Objective ||
                        !slots.Add(plan.Objective)))
                        Assert.Fail($"Repeated draw {seed}/{wave}");
                    older = last;
                    last = lead;
                    previous = plan.Objective;
                    int cost = 0, elites = 0, ranged = 0, area = 0, support = 0, cheap = 0, required = 0;
                    int flanks = 0;
                    int marks = 0, guards = 0;
                    if (save.Objective == ArenaObjective.Survival && (wave < 7 ||
                        save.Duration != (wave < 11 ? 25 : wave < 21 ? 30 : 35) ||
                        save.Arrivals.Last().Group != (wave < 16 ? 3 : 4)) ||
                        save.Objective == ArenaObjective.Hunt && wave < 8 ||
                        save.Objective == ArenaObjective.Hazard && wave < 11 || save.Bag.Contains(save.Objective) && wave >= 6)
                        Assert.Fail($"Objective eligibility {seed}/{wave}");
                    bool jungle = false, sunscar = false;
                    foreach (var a in plan.Arrivals)
                    {
                        var spec = catalog.Enemy(a.Id);
                        if (a.Role == ArenaRole.Marked)
                        {
                            marks++;
                            if (!ArenaRules.CanMark(spec) || a.Group != 1)
                                Assert.Fail($"Illegal target {seed}/{wave}");
                        }
                        if (save.Objective == ArenaObjective.Survival && a.Delay != 8 * (a.Group - 1))
                            Assert.Fail($"Unexpected pulse {seed}/{wave}");
                        if (a.Id.Value == "enemy.mossguard" && ++guards > 1)
                            Assert.Fail($"Repeated shield {seed}/{wave}");
                        mixed.Add(a.Id);
                        jungle |= a.Id.Value is "enemy.frog" or "enemy.pitcher" or "enemy.bullfrog" or
                            "enemy.mossguard" or "enemy.shaman" or "enemy.panther" or "enemy.thorn_pitcher";
                        sunscar |= a.Id.Value == "enemy.scorpion";
                        flanks |= 1 << (int)a.Sector;
                        required += 1 + (spec.Brood?.Count ?? 0);
                        cost += a.Price;
                        if (a.Elite)
                            elites++;
                        if (ArenaRules.Area(spec))
                            area++;
                        if (ArenaRules.Ranged(spec))
                            ranged++;
                        if (ArenaRules.Support(spec))
                            support++;
                        if (!a.Elite && a.Price <= 6)
                            cheap++;
                        if (a.Elite && (wave < 6 || spec.IsLight || a.Id.Value is not ("enemy.bullfrog" or "enemy.mossguard")) ||
                            a.Price != (a.Elite ? (int)Math.Ceiling(spec.ThreatCost * 1.6) : spec.ThreatCost))
                            Assert.Fail($"Elite eligibility {seed}/{wave}");
                    }
                    if (wave > 30 && plan.Objective == ArenaObjective.Horde &&
                        save.Arrivals.Select(a => a.Sector).Distinct().Count() != 3)
                        Assert.Fail($"Horde edges {seed}/{wave}");
                    if (wave >= 4 && (!jungle || !sunscar))
                        Assert.Fail($"Single roster {seed}/{wave}");
                    if (plan.Objective == ArenaObjective.Ambush && (flanks & (flanks - 1)) == 0)
                        Assert.Fail($"Single Ambush edge {seed}/{wave}");
                    if (plan.Objective == ArenaObjective.Hazard)
                        cost += (int)Math.Ceiling(plan.Budget * .15m);
                    if (retry.Fallback && (retry.Rejections != 8 || retry.Cost != cost ||
                        retry.Budget != plan.Budget || retry.Objective != plan.Objective))
                        Assert.Fail($"Inconsistent fallback {seed}/{wave}");
                    if (marks != (save.Objective == ArenaObjective.Hunt ? wave >= 11 ? 2 : 1 : 0) || marks >= plan.Count)
                        Assert.Fail($"Invalid targets {seed}/{wave}");
                    kills += required;
                    if (required > 40 || elites > 2 || support > 1 || area > 2 || ranged > 3 ||
                        plan.Cap > 18 || cost != plan.Cost || plan.Budget - cost is < 0 or > 3 ||
                        cost * 10 < plan.Budget * 9 || plan.Objective == ArenaObjective.Elite && elites == 0 ||
                        plan.Objective == ArenaObjective.Horde && cheap * 4 < 3 * plan.Count)
                        Assert.Fail($"Cost or pressure {seed}/{wave}");
                }
                if (report != null)
                {
                    string recipe = string.Join("|", save.Arrivals.Select(a =>
                        $"{a.Group}:{(int)a.Sector}:{a.Delay}:{a.Id.Value.Substring(a.Id.Value.IndexOf('.') + 1)}{(a.Elite ? "*" : "")}{(a.Role == ArenaRole.Marked ? "!" : "")}"));
                    report.WriteLine($"{seed},{wave},{plan.Objective},{plan.Budget},{plan.Cost},{plan.Cap},{plan.Count}," +
                        $"{retry.Rejections},{retry.Orientations:X8},{retry.InvalidRecipes},{retry.Fallback},{composer.Draws},{save.Random.Spawn},{elapsed},{restore},{save.Duration},{string.Join("|", save.Bag)},{recipe}");
                }
            }
        }
        TestContext.WriteLine($"ticks/s={Stopwatch.Frequency} fallback={fallback} slots={string.Join(",", first)}");
        TestContext.WriteLine($"Duneclaw first {dunes}/1004");
        TestContext.WriteLine($"Pairs {pairs}/{eligible}, Duneclaw first {reversedPairs}");
        Assert.That((double)pairs / eligible, Is.InRange(.38, .42));
        Assert.That((double)reversedPairs / pairs, Is.InRange(.47, .53));
        Assert.That(dunes, Is.InRange(445, 559));
        Assert.Less(fallback, 804);
        Assert.AreEqual(17, mixed.Count);
        Assert.Greater(first[0], first[1]);
        Assert.Greater(first[1], first[2]);
        Assert.Greater(first[1], first[5]);
        Assert.Greater(first[(int)ArenaObjective.Hazard], 0);
    }

    [Test]
    public void AcceptedTwoGuardRecipeKeepsItsEightSecondPulseAndCursor()
    {
        // 90254501, seed 95, W6. The new draw spends those fourteen points differently.
        var catalog = ArenaDiskTests.Catalog();
        using var hub = new DomainEventHub();
        var random = new SeededRandom(95);
        var composer = new ArenaComposer(catalog, random, hub);
        var plan = new ArenaWavePlan();
        for (int wave = 1; wave <= 5; wave++)
            composer.TryNext(plan);
        var boss = plan.Freeze();
        for (int i = 0; i < 10; i++)
            random.Spawn.NextInt(0, 8);
        Assert.AreEqual(8868433325267175836UL, random.Capture().Spawn);
        var rows = new[] { "mossguard", "scorpion", "beetle", "mossguard", "frog" }
            .Select((name, i) =>
            {
                var spec = catalog.Enemy(new ContentId("enemy." + name));
                return new ArenaArrival(i + 1, i < 3 ? 1 : 2, spec.Id, ArenaRole.Required,
                    i < 3 ? ArenaSector.North : ArenaSector.East, i == 0, i < 3 ? 0 : 8,
                    ArenaRules.Price(spec, i == 0), (int)spec.XpValue);
            }).ToArray();
        var bag = new[] { ArenaObjective.Normal, ArenaObjective.Horde, ArenaObjective.Ambush,
            ArenaObjective.Survival, ArenaObjective.Hunt };
        var accepted = new ArenaPlan(6, ArenaObjective.Elite, boss.FloorId, ArenaTerrain.Bare,
            0, random.Capture(), rows, bag, new[] { boss.Signatures[1], 4776533083716232976UL },
            boss.RecentBosses, 29);
        composer.Restore(ArenaDiskTests.LegacyRecipe(catalog, accepted, 95), plan);
        Assert.Zero(composer.Draws);
        Assert.AreEqual(rows, plan.Freeze().Arrivals);
        Assert.AreEqual(accepted.Random, random.Capture());
        Assert.IsTrue(composer.TryNext(plan));
        Assert.AreEqual(7, plan.Wave);
    }

    [TestCase(0)]
    [TestCase(2)]
    public void PairBeforeFirstRefillKeepsLegacyRemainder(int remainder)
    {
        // Seed 6 ends with Horde then Normal, both available in all three
        // generations. An old W19 leaves zero or two unused cards at W20.
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(ArenaDiskTests.Catalog(), new SeededRandom(6), hub);
        var plan = new ArenaWavePlan();
        for (int wave = 1; wave <= 20; wave++)
            composer.TryNext(plan);
        var p = plan.Freeze();
        Assert.AreEqual(2, p.BossCount);
        var carried = new ArenaPlan(20, p.Objective, p.FloorId, p.Terrain, 0, p.Random, p.Arrivals,
            p.Bag.Where(c => c != ArenaObjective.Hazard).Take(remainder).ToArray(),
            p.Signatures, p.RecentBosses, p.RequiredBefore);
        composer.Restore(ArenaDiskTests.LegacyRecipe(ArenaDiskTests.Catalog(), carried, 6), plan);
        var restored = plan.Freeze();
        Assert.AreEqual(carried.Arrivals, restored.Arrivals);
        Assert.AreEqual(carried.Bag, restored.Bag);
        Assert.AreEqual(carried.RecentBosses, restored.RecentBosses);
        Assert.AreEqual(carried.Random, restored.Random);
        for (int wave = 21; wave <= 25; wave++)
        {
            Assert.IsTrue(composer.TryNext(plan));
            if (wave == 21)
                Assert.AreEqual(6, plan.Freeze().Bag.Count);
            composer.Restore(plan.Freeze(), plan);
        }
        Assert.AreEqual(ArenaObjective.Boss, plan.Objective);
        Assert.AreNotEqual(p.RecentBosses[0], plan.Arrivals[0].Id);
    }

    [Test]
    public void SixCardOpeningKeepsItsAcceptedBlockUntilRefill()
    {
        // AR23 seed 19 shares W11's rows and Spawn cursor with the new draw.
        // Its six-card bag and full-harvest signature are different.
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(ArenaDiskTests.Catalog(), new SeededRandom(19), hub);
        var plan = new ArenaWavePlan();
        for (int wave = 1; wave <= 11; wave++)
            composer.TryNext(plan);
        var p = plan.Freeze();
        Assert.AreEqual(72, p.RequiredBefore);
        Assert.AreEqual(9516624980053792021UL, p.Random.Spawn);
        var old = new ArenaPlan(11, ArenaObjective.Survival, p.FloorId, p.Terrain, 30, p.Random, p.Arrivals,
            p.Bag.Where(c => c != ArenaObjective.Hazard).ToArray(),
            new[] { p.Signatures[0], 13110561509313814043UL }, p.RecentBosses, 72);
        composer.Restore(ArenaDiskTests.LegacyRecipe(ArenaDiskTests.Catalog(), old, 19), plan);
        Assert.AreEqual(0, composer.Draws);
        for (int wave = 12; wave <= 16; wave++)
        {
            Assert.IsTrue(composer.TryNext(plan));
            if (wave == 12)
            {
                Assert.AreEqual(ArenaObjective.Hunt, plan.Objective);
                Assert.AreEqual(2576941917356560581UL, plan.Freeze().Random.Spawn);
            }
            if (wave < 16)
                Assert.IsFalse(plan.Freeze().Bag.Contains(ArenaObjective.Hazard));
            else
                Assert.AreEqual(6, plan.Freeze().Bag.Count);
            composer.Restore(plan.Freeze(), plan);
        }
    }

    [Test]
    public void AcknowledgedSixthNormalConsumesItsCardBeforeFirstMixedDraw()
    {
        // AR19–20 Ranger seed 17. Rows and signatures captured before the extension.
        using var hub = new DomainEventHub();
        var random = new SeededRandom(17);
        var composer = new ArenaComposer(ArenaDiskTests.Catalog(), random, hub);
        var plan = new ArenaWavePlan();
        var rows = new[] { "frog", "scorpion", "frog", "scorpion", "pitcher",
            "scorpion", "frog", "scorpion", "frog", "scorpion", "pitcher" }
            .Select((id, i) => new ArenaArrival(i + 1, i < 5 ? 1 : 2, new ContentId("enemy." + id),
                ArenaRole.Required, i < 5 ? ArenaSector.North : ArenaSector.West, false, i < 5 ? 0 : 8,
                id == "pitcher" ? 7 : 4, id == "pitcher" ? 21 : 18)).ToArray();
        var old = new ArenaPlan(6, ArenaObjective.Normal, new ContentId("arena.greybox"), ArenaTerrain.Bare,
            0, new RandomState(1020105020798548672, 14073345182758510294, 15589448731620106227,
                4883564143358019500, 17139983820980495544), rows, Array.Empty<ArenaObjective>(),
            new ulong[] { 1336, 1540 }, Array.Empty<ContentId>());
        composer.Restore(ArenaDiskTests.LegacyRecipe(ArenaDiskTests.Catalog(), old, 17), plan);
        Assert.Zero(composer.Draws);
        Assert.AreEqual(rows, plan.Freeze().Arrivals);
        Assert.AreEqual(50, plan.Cost);
        var used = new HashSet<ArenaObjective> { ArenaObjective.Normal };
        for (int wave = 7; wave <= 11; wave++)
        {
            Assert.IsTrue(composer.TryNext(plan));
            if (wave == 7)
            {
                var next = plan.Freeze();
                Assert.AreEqual(40, next.RequiredBefore);
                Assert.False(next.IsLegacy);
                Assert.AreEqual("boss.croaker", next.SpentSolos.Single().Value);
                Assert.IsEmpty(next.SpentPairs);
            }
            if (wave < 10)
                Assert.IsTrue(used.Add(plan.Objective));
            composer.Restore(plan.Freeze(), plan);
        }
        Assert.AreEqual(4, used.Count);
    }

    [Test]
    public void ExpandedHistoryRejectsBrokenPlansBeforeMovingTheCursor()
    {
        using var hub = new DomainEventHub();
        var random = new SeededRandom(17);
        var composer = new ArenaComposer(ArenaDiskTests.Catalog(), random, hub);
        var plan = new ArenaWavePlan();
        for (int wave = 1; wave <= 6; wave++)
            composer.TryNext(plan);
        var saved = plan.Freeze();
        random.Spawn.NextFloat();
        var before = random.Capture();
        void Reject(ArenaObjective[] cards = null, ulong[] signatures = null, ArenaArrival[] rows = null,
            long required = 29, ArenaObjective? objective = null)
        {
            var broken = new ArenaPlan(6, objective ?? saved.Objective, saved.FloorId, saved.Terrain, 0,
                saved.Random, rows ?? saved.Arrivals, cards ?? saved.Bag,
                signatures ?? saved.Signatures, saved.RecentBosses, required);
            Assert.Throws<ArgumentException>(() => composer.Restore(broken, plan));
            Assert.AreEqual(before, random.Capture());
            Assert.AreEqual(saved.Arrivals, plan.Freeze().Arrivals);
        }
        Reject(required: 28);
        Reject(cards: new[] { ArenaObjective.Hazard, ArenaObjective.Horde, ArenaObjective.Hunt });
        Reject(signatures: new[] { saved.Signatures[0], saved.Signatures[1] ^ 256ul });
        Reject(objective: ArenaObjective.Hazard);
        var arrivals = saved.Arrivals.ToArray();
        var first = arrivals[0];
        arrivals[0] = new ArenaArrival(1, 1, new ContentId("enemy.panther"), ArenaRole.Required,
            first.Sector, true, 0, first.Price, first.Xp);
        Reject(rows: arrivals);
    }

    [Test]
    public void NextPlanWithRealCodecAndLocalReplacement()
    {
        var catalog = ArenaDiskTests.Catalog();
        var type = typeof(LocalJsonSaveStore).Assembly.GetType("Soulvail.Game.Adapters.ArenaJson", true);
        object codec = Activator.CreateInstance(type, catalog);
        var encode = (Func<ArenaSnapshot, string>)type.GetMethod("Encode")
            .CreateDelegate(typeof(Func<ArenaSnapshot, string>), codec);
        var decode = (Func<string, ArenaSnapshot>)type.GetMethod("Decode")
            .CreateDelegate(typeof(Func<string, ArenaSnapshot>), codec);
        var directory = Environment.GetEnvironmentVariable("AR21_DIR");
        using var report = directory == null ? null : new StreamWriter(Path.Combine(directory, "codec.csv"));
        report?.WriteLine("revision,wave,bytes,encode,decode,write,init");
        using var hub = new DomainEventHub();
        var random = new SeededRandom(-505);
        var composer = new ArenaComposer(catalog, random, hub);
        var plan = new ArenaWavePlan();
        string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var store = new LocalJsonSaveStore(dir, catalog);
            int extra = 0, bonus = 0;
            for (int revision = 1; revision <= 120; revision++)
            {
                var sample = ArenaDiskTests.Snapshot(revision);
                if (revision % 2 == 1)
                {
                    if (plan.Objective == ArenaObjective.DoubleBoss)
                    {
                        extra++;
                        bonus += Soulvail.Core.Run.ArenaRewards.Boss(plan.Wave);
                    }
                    composer.TryNext(plan);
                }
                // Synthetic disk fixture with genuine resolved production plans.
                var score = sample.Totals;
                var totals = new ArenaTotals(score.Reached, score.Cleared, score.PreviousBest,
                    score.Kills, score.Bosses + extra, 0, score.Elapsed, score.Damage, score.ClearShards, score.BossShards + bonus);
                var snapshot = new ArenaSnapshot(sample.Stamp, sample.HeroId, sample.Seed, sample.Phase, totals,
                    plan.Freeze(), sample.Build, sample.RestSeconds, recovered: sample.Recovered);
                long t = Stopwatch.GetTimestamp();
                string json = encode(snapshot);
                long enc = Stopwatch.GetTimestamp() - t;
                t = Stopwatch.GetTimestamp();
                var decoded = decode(json);
                long dec = Stopwatch.GetTimestamp() - t;
                Assert.IsTrue(snapshot.Matches(decoded));
                t = Stopwatch.GetTimestamp();
                ArenaDiskTests.Save(store, snapshot);
                long write = Stopwatch.GetTimestamp() - t;
                var loaded = store.LoadArena().Result.Value;
                Assert.IsTrue(snapshot.Matches(loaded));
                t = Stopwatch.GetTimestamp();
                composer = new ArenaComposer(catalog, random, hub);
                long init = Stopwatch.GetTimestamp() - t;
                composer.Restore(loaded.Plan, plan);
                long bytes = new FileInfo(Path.Combine(dir, "arena.json")).Length;
                report?.WriteLine($"{revision},{plan.Wave},{bytes},{enc},{dec},{write},{init}");
            }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public void LastRepresentableBossAndTwoSuccessors()
    {
        using var hub = new DomainEventHub();
        var composer = new ArenaComposer(ArenaDiskTests.Catalog(), new SeededRandom(42), hub);
        var plan = new ArenaWavePlan();
        for (int i = 0; i < 30; i++)
            composer.TryNext(plan);
        var boss = plan.Freeze();
        const int boundary = int.MaxValue - 2;
        var arithmetic = new ArenaPlan(boundary, boss.Objective, boss.FloorId, boss.Terrain, 0,
            boss.Random, boss.Arrivals, boss.Bag, boss.Signatures, boss.RecentBosses, 20L * boundary);
        composer.Restore(arithmetic, plan);
        for (int i = 1; i <= 2; i++)
        {
            Assert.IsTrue(composer.TryNext(plan));
            Assert.AreEqual(boundary + i, plan.Wave);
            Assert.AreEqual(202, plan.Budget);
            composer.Restore(plan.Freeze(), plan);
            var growth = plan.Freeze().RegularGrowth.Value;
            Assert.AreEqual((2f, 2.4f, 1.3f), (growth.Hp(false), growth.Hp(true), growth.DamageFactor));
            Assert.AreEqual((1.15f, 1.3f), (growth.MoveFactor, growth.CombinedMoveCap));
        }
        Assert.IsFalse(composer.TryNext(plan));
        Assert.AreEqual(int.MaxValue, plan.Wave);
    }

    [TestCase(26, 172)]
    [TestCase(49, 196)]
    [TestCase(51, 202)]
    [TestCase(int.MaxValue, 202)]
    public void BudgetAndLegacyPlateau(int wave, int price)
    {
        Assert.AreEqual(price, ArenaRules.Budget(wave));
        Assert.AreEqual(18, ArenaRules.Capacity(wave));
        Assert.AreEqual(1.5f, ArenaRules.Hp(wave, true));
        Assert.AreEqual(1.2f, ArenaRules.Damage(wave));
    }
}
