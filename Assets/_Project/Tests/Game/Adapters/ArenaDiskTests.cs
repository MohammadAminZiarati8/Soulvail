using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Director;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Game.Authoring;
using VContainer;

namespace Soulvail.Tests.Game.Adapters;

public sealed class ArenaDiskTests
{
    private ContentCatalog _catalog;
    private string _root;
    private LocalJsonSaveStore _store;
    private string Arena => Path.Combine(_root, "arena.json");
    private string Run => Path.Combine(_root, "run.json");
    private string Profile => Path.Combine(_root, "profile.json");

    [OneTimeSetUp]
    public void ReadContent() => _catalog = Catalog();

    internal static ContentCatalog Catalog()
    {
        using var boot = PackleaderPathTests.Boot();
        return boot.Resolve<ContentCatalog>();
    }

    [SetUp]
    public void Create()
    {
        _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "arena-" + Guid.NewGuid().ToString("N"))).FullName;
        _store = new LocalJsonSaveStore(_root, _catalog);
    }

    [TearDown]
    public void Clean() => Directory.Delete(_root, recursive: true);

    internal static ArenaSnapshot Snapshot(int revision, int attempt = 1, ArenaOutcome outcome = ArenaOutcome.None)
    {
        var stamp = new ArenaStamp(new Guid(123, 0, 0, new byte[8]), attempt,
            new Guid(attempt, 0, 0, new byte[8]), revision);
        var hero = new ContentId("character.ranger");
        bool terminal = outcome != ArenaOutcome.None;
        bool rest = revision > 1 && revision % 2 == 1;
        int reached = (revision - (terminal ? 1 : 0)) / 2;
        int cleared = (revision - (terminal ? 2 : 1)) / 2;
        int wave = cleared + 1;
        long clears = 0, bosses = 0;
        for (int i = 1; i <= cleared; i++)
        {
            clears += ArenaRewards.Clear(i);
            if (i % 5 == 0)
                bosses += ArenaRewards.Boss(i);
        }
        var totals = new ArenaTotals(reached, cleared, 17, cleared * 3, cleared / 5, 0,
            cleared * 12.5f, cleared * 74.125, clears, bosses);
        if (terminal)
            return new ArenaSnapshot(stamp, hero, -505, ArenaPhase.Terminal, totals, outcome: outcome);

        bool boss = wave % 5 == 0;
        var plan = new ArenaPlan(wave, boss ? ArenaObjective.Boss : ArenaObjective.Normal,
            new ContentId("arena.greybox"), ArenaTerrain.Bare, 0,
            new RandomState(ulong.MaxValue, 0, 3, 4, (ulong)wave), new[]
            {
                new ArenaArrival(1, 1, new ContentId(boss ? "boss.croaker" : "enemy.frog"),
                    boss ? ArenaRole.Boss : ArenaRole.Required, ArenaSector.North, false, 0, 4, 81)
            }, new[] { ArenaObjective.Horde, ArenaObjective.Ambush }, new[] { ulong.MaxValue },
            boss ? new[] { new ContentId("boss.croaker") } : Array.Empty<ContentId>());
        var build = new ArenaBuild(new Vector2(0, -6), Vector2.UnitY, new Vector2(0.5f, -1), 81.5f, 4.25f,
            cleared > 0 ? 11 : 1, cleared > 0 ? 4.75f : 0, cleared > 0 ? 9 : 0,
            cleared > 0 ? new ContentId("path.ranger.marksman") : default,
            cleared > 0 ? new[] { new ContentId("skill.ranger.quick-draw") } : Array.Empty<ContentId>(),
            new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>(), Array.Empty<ContentId>());
        return new ArenaSnapshot(stamp, hero, -505,
            revision == 1 ? ArenaPhase.Prepared : rest ? ArenaPhase.Rest : ArenaPhase.Opening,
            totals, plan, build, rest ? cleared % 5 == 0 ? 6 : 2.5f : 0, recovered: rest ? 0 : null);
    }

    internal static RunSnapshot Campaign(ContentCatalog catalog) => new TestStart(catalog).At(
        new ContentId("mode.jungle"), new ContentId("character.beastmaster"), 50508, default, 1);

    internal static void Save(ISaveStore store, ArenaSnapshot snapshot) =>
        store.SaveArena(snapshot).GetAwaiter().GetResult();

    internal static ArenaPlan Draw(ContentCatalog catalog, int wave, int seed)
    {
        using var events = new DomainEventHub();
        var composer = new ArenaComposer(catalog, new SeededRandom(seed), events);
        var plan = new ArenaWavePlan();
        for (int i = 0; i < wave; i++)
            composer.TryNext(plan);
        return plan.Freeze();
    }

    // Disk validation includes the actual recipe. Keep the synthetic score and build
    // isolated from the real recorder cases, and use the production draw for this seed.
    internal static ArenaSnapshot DiskBoundary(ContentCatalog catalog, int revision, int attempt = 1,
        ArenaOutcome outcome = ArenaOutcome.None)
    {
        var s = Snapshot(revision, attempt, outcome);
        if (s.Plan == null)
            return s;
        var plan = Draw(catalog, s.Plan.Wave, s.Seed);
        return new ArenaSnapshot(s.Stamp, s.HeroId, s.Seed, s.Phase, s.Totals, plan, s.Build,
            s.RestSeconds, recovered: s.Recovered);
    }

    private ArenaSnapshot Boundary(int revision, int attempt = 1, ArenaOutcome outcome = ArenaOutcome.None) =>
        DiskBoundary(_catalog, revision, attempt, outcome);

    private void Advance(int revision)
    {
        for (int i = 1; i <= revision; i++)
            Save(_store, Boundary(i));
    }

    internal static string Legacy(string name) =>
        File.ReadAllText(Path.Combine("Docs", "plan", "Arena-G3", "08", "Fixtures", name + ".json"));

    [TestCase("prepared", ArenaPhase.Prepared)]
    [TestCase("opening", ArenaPhase.Opening)]
    [TestCase("pair", ArenaPhase.Opening)]
    [TestCase("journal", ArenaPhase.Opening)]
    [TestCase("rest", ArenaPhase.Rest)]
    [TestCase("bossRest", ArenaPhase.Rest)]
    [TestCase("elite", ArenaPhase.Opening)]
    [TestCase("terminal", ArenaPhase.Terminal)]
    public void OriginalWriterUpgradesOnlyInMemory(string fixture, ArenaPhase phase)
    {
        string original = Legacy(fixture);
        File.WriteAllText(Arena, original);
        var read = _store.LoadArena().Result;
        Assert.True(read.HasValue, read.Status.ToString());
        var s = read.Value;
        Assert.AreEqual((2, 2, phase), (s.Version, s.RulesRevision, s.Phase));
        Assert.AreEqual(original, File.ReadAllText(Arena));
        Assert.True(s.Matches(new LocalJsonSaveStore(_root, _catalog).LoadArena().Result.Value));
        if (s.Plan != null)
        {
            Assert.True(s.Plan.IsLegacy);
            Assert.IsEmpty(s.Plan.Modifiers);
            Assert.AreEqual(s.Plan.RecentBosses.Take(1), s.Plan.SpentSolos);
            Assert.AreEqual(s.Plan.RecentBosses.Count == 3 ? 1 : 0, s.Plan.SpentPairs.Count);
        }
        if (fixture == "elite")
            Assert.AreEqual((1.35f, 1.5f), (s.Plan.Regular.Value.HpFactor, s.Plan.Regular.Value.EliteCeiling));
        if (fixture == "bossRest")
        {
            Assert.AreEqual(new ArenaPlan.ClearTerms(6, .15f), s.Applied);
            Assert.AreEqual(new ArenaPlan.ClearTerms(2.5f, 0), s.Plan.Terms);
            Assert.Positive(s.Recovered.Value);
        }
        if (fixture is "pair" or "journal")
        {
            Assert.AreEqual("boss.duneclaw", s.Plan.Appointments[0].Id.Value);
            Assert.AreEqual("boss.croaker", s.Plan.SpentPairs.Single().First.Value);
            Assert.AreEqual(2.15f, s.Plan.Pair.Value.WarningSeconds);
            Assert.AreEqual(fixture == "journal" ? 261 : 221, s.Totals.BaseDue);
        }
        if (phase is ArenaPhase.Prepared or ArenaPhase.Rest)
        {
            var next = new ArenaScore(s).Open(s.Build);
            Save(_store, next);
            string upgraded = File.ReadAllText(Arena);
            StringAssert.Contains("\"version\":2,\"rulesRevision\":2", upgraded);
            Assert.True(next.Matches(_store.LoadArena().Result.Value));
            Assert.True(_store.SaveArena(next).IsFaulted);
            Assert.AreEqual(upgraded, File.ReadAllText(Arena));
        }
    }

    internal static string Encode(ContentCatalog catalog, ArenaSnapshot snapshot)
    {
        var type = typeof(LocalJsonSaveStore).Assembly.GetType("Soulvail.Game.Adapters.ArenaJson", true);
        var codec = Activator.CreateInstance(type, catalog);
        return (string)type.GetMethod("Encode").Invoke(codec, new object[] { snapshot });
    }

    internal static ArenaSnapshot WithSelection(ArenaSnapshot source, ArenaBalance.Settings settings,
        params ArenaPlan.Assignment[] assignments)
    {
        var p = source.Plan;
        var selection = new ArenaPlan.Selection(new ArenaBalance(settings, true), p.SpentSolos, p.SpentPairs, assignments);
        var plan = new ArenaPlan(p.Wave, p.Objective, p.FloorId, p.Terrain, p.Duration, p.Random, p.Arrivals,
            p.Bag, p.Signatures, p.RecentBosses, p.RequiredBefore, selection);
        return new ArenaSnapshot(source.Stamp, source.HeroId, source.Seed, source.Phase, source.Totals, plan, source.Build);
    }

    // Historical recipes predate the current recorder. Combine their pinned rows,
    // signatures and cursors with a real G2 Ranger carry for the disk preflight.
    internal static ArenaPlan LegacyRecipe(ContentCatalog catalog, ArenaPlan plan, int seed)
    {
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string file = Path.Combine(directory, "arena.json");
            var store = new LocalJsonSaveStore(directory, catalog);
            File.WriteAllText(file, Legacy("elite"));
            var carry = store.LoadArena().Result.Value;
            var sample = Snapshot(2 * plan.Wave);
            var t = sample.Totals;
            long kills = plan.RequiredBefore == 0 ? 29 : plan.RequiredBefore;
            var totals = new ArenaTotals(t.Reached, t.Cleared, t.PreviousBest, kills, t.Bosses, 0,
                carry.Totals.Elapsed, carry.Totals.Damage, t.ClearShards, t.BossShards);
            var source = new ArenaSnapshot(sample.Stamp, sample.HeroId, seed, ArenaPhase.Opening, totals, plan, carry.Build);
            string json = Encode(catalog, source);
            int start = json.IndexOf(",\"resolved\":", StringComparison.Ordinal);
            int end = json.IndexOf(",\"x\":", start, StringComparison.Ordinal);
            string older = json.Remove(start, end - start).Replace("\"version\":2", "\"version\":1")
                .Replace("\"rulesRevision\":2", "\"rulesRevision\":1");
            File.WriteAllText(file, older);
            var restored = store.LoadArena().Result.Value;
            Assert.True(source.Matches(restored));
            Assert.AreEqual(older, File.ReadAllText(file));
            File.WriteAllText(file, json);
            Assert.True(restored.Matches(store.LoadArena().Result.Value));
            return restored.Plan;
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private ArenaSnapshot Read(string text)
    {
        File.WriteAllText(Arena, text);
        var saved = _store.LoadArena().Result;
        Assert.IsTrue(saved.HasValue, saved.Status.ToString());
        Assert.AreEqual(text, File.ReadAllText(Arena));
        return saved.Value;
    }

    [Test]
    public void BerserkerOpeningFreezesFiveParametersAcrossClosedGates()
    {
        var original = Read(File.ReadAllText("Docs/plan/Arena-G3/19/Normal.json"));
        Assert.AreEqual(new ArenaPlan.Berserker(.3f, .3f, .2f, 3, 1), original.Plan.Modifiers.Single().Effect);
        var settings = ArenaBalance.Initial();
        settings.Effects = settings.Effects with
        {
            BerserkerTriggerHp = 24,
            BerserkerDamage = 21,
            BerserkerMove = 12,
            ProtectionSeconds = 1.75f,
            LethalFloorHp = .625f
        };
        var chosen = WithSelection(original, settings, new ArenaPlan.Assignment(1, new ContentId("modifier.berserker")));
        File.WriteAllText(Arena, Encode(_catalog, chosen));
        var closed = WithTestModifiers(_catalog, ArenaBalance.Initial());
        var restored = new LocalJsonSaveStore(_root, closed).LoadArena().Result.Value;
        Assert.True(chosen.Matches(restored));
        Assert.AreEqual(new ArenaPlan.Berserker(.24f, .21f, .12f, 1.75f, .625f), restored.Plan.Modifiers.Single().Effect);
    }

    [Test]
    public void RegenerationOpeningKeepsItsPayloadWithEveryGateClosed()
    {
        var settings = ArenaBalance.Initial();
        var original = Read(File.ReadAllText("Docs/plan/Arena-G3/18/Normal.json"));
        settings.Effects = settings.Effects with { RegenDelaySeconds = .75f, RegenHpPerSecond = 3.125f, RegenLifetimeHp = 19.375f };
        var chosen = WithSelection(original, settings, new ArenaPlan.Assignment(1, new ContentId("modifier.regeneration")));
        File.WriteAllText(Arena, Encode(_catalog, chosen));
        var closed = WithTestModifiers(_catalog, ArenaBalance.Initial());
        var restored = new LocalJsonSaveStore(_root, closed).LoadArena().Result.Value;
        Assert.True(chosen.Matches(restored));
        Assert.AreEqual(new ArenaPlan.Regeneration(.75f, .03125f, .19375f), restored.Plan.Modifiers.Single().Effect);
    }

    [TestCase("armored"), TestCase("haste"), TestCase("shielded"), TestCase("regeneration")]
    [TestCase("berserker"), TestCase("commander"), TestCase("enraged"), TestCase("explosive")]
    public void DormantAssignmentKeepsOnlyItsOwnPayload(string name)
    {
        var legacy = Read(Legacy("elite"));
        var settings = ArenaBalance.Initial();
        settings.Effects = settings.Effects with { HasteMove = 12, ShieldHp = 42, StackLimit = 4 };
        var id = new ContentId("modifier." + name);
        int ordinal = 19;
        if (name == "regeneration")
        {
            // The historical W26 has a Shaman at 10. Keep it as a negative control.
            Assert.Throws<ArgumentException>(() => WithSelection(legacy, settings, new ArenaPlan.Assignment(11, id)));
            var sample = Snapshot(32);
            var horde = Draw(_catalog, 16, 7);
            Assert.AreEqual(ArenaObjective.Horde, horde.Objective);
            legacy = new ArenaSnapshot(sample.Stamp, sample.HeroId, 7, ArenaPhase.Opening, sample.Totals, horde, sample.Build);
            ordinal = 1;
        }
        var source = WithSelection(legacy, settings, new ArenaPlan.Assignment(ordinal, id));
        string json = Encode(_catalog, source);
        var restored = Read(json);
        Assert.IsTrue(source.Matches(restored));
        Assert.False(legacy.Matches(restored));
        Assert.AreEqual(id, restored.Plan.Modifiers.Single().Id);
        Assert.AreEqual(2.4f, restored.Plan.Regular.Value.EliteCeiling);
        StringAssert.DoesNotContain("weight", json);
        StringAssert.DoesNotContain("enabled", json);
        StringAssert.DoesNotContain("modifier.unknown", json);
        foreach (var corrupt in new[]
        {
            json.Replace(id.Value, "modifier.unknown"),
            json.Replace("\"modifiers\":[{\"ordinal\":" + restored.Plan.Modifiers[0].Ordinal, "\"modifiers\":[{\"ordinal\":0"),
            json.Replace("\"eliteCeiling\":2.4", "\"eliteCeiling\":1.1"),
            json.Replace("\"effect\":", "\"missing\":")
        })
        {
            Assert.AreNotEqual(json, corrupt);
            File.WriteAllText(Arena, corrupt);
            AssertProtected(SaveStatus.Invalid);
        }
    }

    [TestCase("prepared", "\"version\":1", "\"version\":2", SaveStatus.Unsupported)]
    [TestCase("pair", "\"rulesRevision\":1", "\"rulesRevision\":3", SaveStatus.Unsupported)]
    [TestCase("opening", "\"price\":4", "\"price\":8")]
    [TestCase("opening", "\"hp\":90", "\"hp\":900")]
    [TestCase("pair", "\"xp\":1", "\"xp\":2")]
    [TestCase("pair", "\"requiredBefore\":183", "\"requiredBefore\":182")]
    [TestCase("pair", "boss.duneclaw", "boss.unknown")]
    [TestCase("bossRest", "\"restSeconds\":6", "\"restSeconds\":7")]
    [TestCase("bossRest", "\"recovered\":", "\"healFraction\":0.2,\"recovered\":")]
    [TestCase("journal", "\"waveBossCredits\":1", "\"waveBossCredits\":0")]
    [TestCase("terminal", "\"bossShards\":130", "\"bossShards\":131")]
    public void LegacyMustPassOriginalChecksBeforeUpgrade(string fixture, string from, string to,
        SaveStatus status = SaveStatus.Invalid)
    {
        string json = Legacy(fixture);
        string broken = json.Replace(from, to);
        Assert.AreNotEqual(json, broken);
        File.WriteAllText(Arena, broken);
        AssertProtected(status);
    }

    [TestCase("\"spentSolos\":[\"boss.croaker\"]", "\"spentSolos\":[\"boss.croaker\",\"boss.croaker\"]")]
    [TestCase("\"spentSolos\":[\"boss.croaker\"]", "\"spentSolos\":[]")]
    [TestCase("\"first\":\"boss.croaker\",\"second\":\"boss.duneclaw\"", "\"first\":\"boss.duneclaw\",\"second\":\"boss.croaker\"")]
    [TestCase("\"first\":\"boss.croaker\"", "\"first\":\"boss.duneclaw\"")]
    [TestCase("\"appointments\":[{\"ordinal\":1", "\"appointments\":[{\"ordinal\":2")]
    [TestCase("attack.croaker.lash", "attack.croaker.travel")]
    [TestCase("layout.arena.slabs", "layout.arena.bare")]
    [TestCase("\"gatherSeconds\":1.25", "\"gatherSeconds\":1.2")]
    [TestCase("\"hpFraction\":0.7", "\"hpFraction\":1.5")]
    [TestCase("\"budget\":80", "\"budget\":81")]
    [TestCase("\"runtime\":\"" + ArenaPlan.CurrentRuntime + "\"", "\"runtime\":\"arena.unknown\"")]
    public void InvalidV2EncounterRetainsOriginalBytes(string from, string to)
    {
        var source = WithSelection(Read(Legacy("pair")), ArenaBalance.Initial());
        string json = Encode(_catalog, source);
        string broken = json.Replace(from, to);
        Assert.AreNotEqual(json, broken);
        File.WriteAllText(Arena, broken);
        AssertProtected(SaveStatus.Invalid);
    }

    [Test]
    public void LostPairWriteRetriesExactlyThenReverseKillAndSettleOnce()
    {
        var original = Read(Legacy("pair"));
        var score = new ArenaScore(original);
        Assert.True(score.Kill(20, 1));
        var journal = score.Journal().Value;
        _store.ObserveWrite = (file, step) =>
        {
            if (file == "arena.json" && step == LocalJsonSaveStore.WriteStep.Replace)
                throw new IOException("Interrupt v1 to v2 journal replacement");
        };
        Assert.True(_store.SaveArena(journal).IsFaulted);
        Assert.AreEqual(Legacy("pair"), File.ReadAllText(Arena));
        var staged = File.ReadAllText(Arena + ".tmp");
        Assert.AreEqual(SaveStatus.RecoveryRequired, _store.LoadArena().Result.Status);
        Assert.True(_store.SaveArena(new ArenaScore(original).End(false, true)).IsFaulted);
        Assert.AreEqual(staged, File.ReadAllText(Arena + ".tmp"));
        var next = new LocalJsonSaveStore(_root, _catalog);
        Save(next, journal);
        Assert.AreEqual(staged, File.ReadAllText(Arena));
        var loaded = next.LoadArena().Result.Value;
        Assert.True(journal.Matches(loaded));
        var replay = new ArenaScore(loaded);
        Assert.True(replay.Kill(20, 2));
        Assert.IsNull(replay.Journal());
        Assert.AreEqual(261, replay.Totals.BaseDue);
        Assert.True(replay.Kill(20, 1));
        var terminal = replay.End(true, false);
        Save(next, terminal);
        var withoutBosses = new ContentCatalog(_catalog.Characters, _catalog.Enemies, _catalog.Modes);
        var result = new LocalJsonSaveStore(_root, withoutBosses).LoadArena().Result.Value;
        var owner = PlayerProfile.Default.WithArena(new ArenaProgress(result.Stamp.Lineage, true,
            new[] { new ArenaBest(result.HeroId, 17) }, result.Stamp.AttemptId));
        var paid = ArenaSettlement.Reconcile(owner, result, withoutBosses);
        Assert.AreEqual(301, paid.Arena.Receipt.Value.BasePaid);
        Assert.AreEqual(owner.Shards + 301, ArenaSettlement.Reconcile(paid, result, withoutBosses).Shards);
        Assert.AreEqual(19, result.Totals.Cleared);
    }

    // Only the disposable catalog gets simulated support. Production authoring must
    // continue rejecting every enabled gate until its own effect has been verified.
    internal static ContentCatalog WithTestModifiers(ContentCatalog source, ArenaBalance.Settings settings,
        params string[] enabled)
    {
        var copy = WithBalance(source, settings);
        var balance = copy.Mode(ArenaSnapshot.Mode).Balance;
        var rules = balance.Modifiers.Select(rule => rule with
        {
            Gate = rule.Gate with { Enabled = enabled.Contains(rule.Id.Value) }
        }).ToArray();
        Assert.AreEqual(enabled.Length, rules.Count(r => r.Gate.Enabled && r.Gate.Weight > 0));
        typeof(ArenaBalance).GetField("<Modifiers>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(balance, Array.AsReadOnly(rules));
        return copy;
    }

    internal static ContentCatalog ThreeModifiers(ContentCatalog original)
    {
        var settings = ArenaBalance.Initial();
        settings.Bands[^1] = new ArenaBalance.Band(26, 100, 3);
        settings.Effects = settings.Effects with { HasteMove = 12, ArmorReduction = 21, CommanderRadiusMetres = 5 };
        settings.Modifiers[0].Eligible = new[] { new ArenaBalance.Eligibility(new ContentId("enemy.bullfrog")) };
        settings.Modifiers[5].Eligible = new[] { new ArenaBalance.Eligibility(new ContentId("enemy.frog")) };
        return WithTestModifiers(original, settings, "modifier.armored", "modifier.haste", "modifier.commander");
    }

    [Test]
    public void SelectedOrdinalsSurviveDiskWithAllDrawGatesClosed()
    {
        var catalog = ThreeModifiers(_catalog);
        var carry = Read(Legacy("elite"));
        var plan = Draw(catalog, 26, carry.Seed);
        Assert.AreEqual(carry.Plan.Arrivals, plan.Arrivals);
        var expected = new[]
        {
            new ArenaPlan.Modifier(2, new ContentId("modifier.haste"), new ArenaPlan.Haste(.12f)),
            new ArenaPlan.Modifier(11, new ContentId("modifier.armored"), new ArenaPlan.Armored(.21f, .5f)),
            new ArenaPlan.Modifier(19, new ContentId("modifier.commander"), new ArenaPlan.Commander(5, .25f, .15f))
        };
        CollectionAssert.AreEqual(expected, plan.Modifiers);
        var t = carry.Totals;
        var totals = new ArenaTotals(t.Reached, t.Cleared, t.PreviousBest, plan.RequiredBefore, t.Bosses, 0,
            t.Elapsed, t.Damage, t.ClearShards, t.BossShards);
        var source = new ArenaSnapshot(carry.Stamp, carry.HeroId, carry.Seed, ArenaPhase.Opening, totals, plan, carry.Build);
        string json = Encode(catalog, source);
        var changed = ArenaBalance.Initial();
        changed.Limits = changed.Limits with { SustainLimit = 0, OffensiveLimit = 0 };
        changed.Modifiers[0].Gate = new ArenaBalance.Gate(false, 11, 3);
        changed.Modifiers[1].Gate = new ArenaBalance.Gate(false, 40, 0);
        changed.Bands[^1] = new ArenaBalance.Band(26, 0, 0);
        var edited = WithBalance(_catalog, changed);
        _store = new LocalJsonSaveStore(_root, edited);
        var restored = Read(json);
        Assert.True(source.Matches(restored));
        CollectionAssert.AreEqual(expected, restored.Plan.Modifiers);
        Assert.AreEqual(json, Encode(edited, restored));
        var scratch = new ArenaWavePlan();
        using var hub = new DomainEventHub();
        var random = new SeededRandom(restored.Seed);
        var composer = new ArenaComposer(edited, random, hub);
        composer.Restore(restored.Plan, scratch);
        Assert.Zero(composer.Draws);
        Assert.AreEqual(plan.Random, random.Capture());
        foreach (var m in expected)
            Assert.AreEqual(m, scratch.ModifierAt(m.Ordinal));
        Assert.AreSame(restored.Plan, scratch.Freeze());
        Assert.True(composer.TryNext(scratch));
        Assert.IsEmpty(scratch.Freeze().Modifiers);
        CollectionAssert.AreEqual(expected, restored.Plan.Modifiers);
        Assert.False(source.Matches(Read(json.Replace("\"move\":0.12", "\"move\":0.13"))));

        const string first = "\"ordinal\":2,\"id\":\"modifier.haste\"";
        const string second = "\"ordinal\":11,\"id\":\"modifier.armored\"";
        foreach (var broken in new[]
        {
            json.Replace(first, "\"id\":\"modifier.haste\""),
            json.Replace(first, first.Replace(":2,", ":1,")), // Elite
            json.Replace(first, first.Replace(":2,", ":23,")),
            json.Replace(second, second.Replace(":11,", ":2,")),
            json.Replace("\"move\":0.12", "\"move\":1.5"),
            json.Replace("\"move\":0.12", "\"move\":NaN"),
            json.Replace("\"move\":0.12", "\"missing\":0.12"),
            json.Replace("\"modifier.armored\",\"effect\":{\"reduction\":0.21,\"breakHp\":0.5}",
                "\"modifier.regeneration\",\"effect\":{\"delaySeconds\":2,\"hpPerSecond\":0.05,\"lifetimeHp\":0.4}"),
            json.Replace("\"modifier.haste\",\"effect\":{\"move\":0.12}",
                "\"modifier.shielded\",\"effect\":{\"hp\":0.4}"),
            json.Replace("\"modifier.haste\",\"effect\":{\"move\":0.12}",
                "\"modifier.enraged\",\"effect\":{\"radiusMetres\":8,\"damagePerStack\":0.1,\"movePerStack\":0.05,\"stackLimit\":5,\"stackSeconds\":8}")
        })
        {
            Assert.AreNotEqual(json, broken);
            File.WriteAllText(Arena, broken);
            AssertProtected(broken.Contains("NaN") ? SaveStatus.Corrupt : SaveStatus.Invalid);
        }
    }

    internal static ContentCatalog WithBalance(ContentCatalog source, ArenaBalance.Settings settings)
    {
        var old = source.Mode(ArenaSnapshot.Mode);
        var changed = new ModeSpec(old.Id, old.NameKey, 1, true, 1, old.Scaling, old.Xp, old.Roster, old.Arenas,
            hasVeilrot: false, hasSanctum: false, hasFreePick: true, isListed: false, levelGrowth: old.LevelGrowth,
            arenaRules: old.Arena, arenaSettings: settings);
        return new ContentCatalog(source.Characters, source.Enemies,
            source.Modes.Select(m => m.Id == old.Id ? changed : m).ToArray(), source.Skills,
            source.Trees, source.Bosses, source.Paths);
    }

    [Test]
    public void DisabledSelectionsCannotChangeAcceptedSettingsOrReplaceAnEqualRevision()
    {
        var original = Read(Legacy("pair"));
        var input = ArenaBalance.Initial();
        input.BossHealPercent = 23;
        input.PairedHpPercent = 62;
        input.Timing = input.Timing with { BossRestSeconds = 7, GatherSeconds = 1.5f };
        var accepted = WithSelection(original, input);
        var text = Encode(_catalog, accepted);
        var other = ArenaBalance.Initial();
        other.Solos[1] = other.Solos[1] with { Gate = new ArenaBalance.Gate(false, 25, 7) };
        other.Pairs[0] = other.Pairs[0] with { Gate = new ArenaBalance.Gate(false, 30, 4) };
        other.PairChancePercent = 0;
        var catalog = WithBalance(_catalog, other);
        Read(text);
        var edited = new LocalJsonSaveStore(_root, catalog);
        var actual = edited.LoadArena().Result.Value;
        Assert.True(accepted.Matches(actual));
        Assert.AreEqual(.62f, actual.Plan.Pair.Value.HpFraction);
        var score = new ArenaScore(actual);
        score.Kill(20, 2);
        var journal = score.Journal().Value;
        var different = WithSelection(original, other);
        Assert.False(journal.CanReplace(different));
        File.WriteAllText(Arena + ".bak", Encode(catalog, different));
        Assert.AreEqual(SaveStatus.RecoveryRequired, edited.LoadArena().Result.Status);
        Assert.True(edited.SaveArena(journal).IsFaulted);
        Assert.AreEqual(text, File.ReadAllText(Arena));
        File.Delete(Arena + ".bak");
        Save(edited, journal);
        Assert.True(journal.Matches(edited.LoadArena().Result.Value));
        var missing = new ContentCatalog(catalog.Characters, catalog.Enemies, catalog.Modes);
        var unavailable = new LocalJsonSaveStore(_root, missing);
        var bytes = File.ReadAllBytes(Arena);
        Assert.False(unavailable.LoadArena().Result.Resolved);
        Assert.True(unavailable.SaveArena(new ArenaScore(journal).End(false, true)).IsFaulted);
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Arena));
    }

    [Test]
    public void TerminalSettlesWithoutEncounterCatalogOrOpeningBuild()
    {
        var withoutBosses = new ContentCatalog(_catalog.Characters, _catalog.Enemies, _catalog.Modes);
        var terminal = Boundary(12, outcome: ArenaOutcome.Finish);
        var stamp = terminal.Stamp;
        var profile = PlayerProfile.Default.WithArena(new ArenaProgress(stamp.Lineage, true,
            new[] { new ArenaBest(terminal.HeroId, 17) }, stamp.AttemptId));
        Assert.Throws<ArgumentException>(() => Boundary(10).ValidateContent(withoutBosses));
        var paid = ArenaSettlement.Reconcile(profile, terminal, withoutBosses);
        Assert.AreEqual(50, paid.Arena.Receipt.Value.BasePaid);
        Assert.AreEqual(profile.Shards + 50, paid.Shards);
        Assert.AreEqual(paid.Shards, ArenaSettlement.Reconcile(paid, terminal, withoutBosses).Shards);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BothOrdersPreserveOtherSlotAndProfile(bool arenaFirst)
    {
        var prepared = Boundary(1);
        _store.SaveProfile(PlayerProfile.Default.WithShards(509).WithArena(
            new ArenaProgress(prepared.Stamp.Lineage, true, Array.Empty<ArenaBest>()))).GetAwaiter().GetResult();
        byte[] profile = File.ReadAllBytes(Profile);
        Assert.That(_store.LoadProfile().Result.Value.Version, Is.EqualTo(6));
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.Missing));
        if (arenaFirst)
            Save(_store, prepared);
        _store.SaveRun(Campaign(_catalog)).GetAwaiter().GetResult();
        byte[] run = File.ReadAllBytes(Run);
        if (!arenaFirst)
            Save(_store, prepared);

        for (int revision = 1; revision <= 12; revision++)
        {
            ArenaSnapshot next = Boundary(revision);
            if (revision > 1)
                Save(_store, next);
            var fresh = new LocalJsonSaveStore(_root, _catalog);
            ArenaSnapshot actual = fresh.LoadArena().Result.Value;
            Assert.That(actual.Stamp, Is.EqualTo(next.Stamp));
            Assert.That(actual.Version, Is.EqualTo(2));
            Assert.That(actual.Phase, Is.EqualTo(next.Phase));
            Assert.That(actual.RestSeconds, Is.EqualTo(next.RestSeconds));
            Assert.That(actual.Totals, Is.EqualTo(next.Totals));
            Assert.That(actual.Plan.Random, Is.EqualTo(next.Plan.Random));
            Assert.That(actual.Plan.Arrivals, Is.EqualTo(next.Plan.Arrivals));
            Assert.That(actual.Plan.Bag, Is.EqualTo(next.Plan.Bag));
            Assert.That(actual.Plan.Signatures, Is.EqualTo(next.Plan.Signatures));
            Assert.That(actual.Plan.RecentBosses, Is.EqualTo(next.Plan.RecentBosses));
            Assert.That(actual.Build.PathId, Is.EqualTo(next.Build.PathId));
            Assert.That(actual.Build.Taken, Is.EqualTo(next.Build.Taken));
            Assert.That(actual.Build.Xp, Is.EqualTo(next.Build.Xp));
            Assert.That(actual.Build.Velocity, Is.EqualTo(next.Build.Velocity));
            Assert.That(actual.Build.Shield, Is.EqualTo(next.Build.Shield));
            Assert.That(fresh.LoadRun().Result.Value.Version, Is.EqualTo(8));
            Assert.That(File.ReadAllBytes(Run), Is.EqualTo(run));
        }

        var terminal = Boundary(13, outcome: ArenaOutcome.Death);
        Save(_store, terminal);
        var result = _store.LoadArena().Result.Value;
        Assert.That(result.Outcome, Is.EqualTo(ArenaOutcome.Death));
        Assert.That(result.Plan, Is.Null);
        Assert.That(result.Totals.BaseDue, Is.EqualTo(50));
        byte[] arena = File.ReadAllBytes(Arena);
        if (arenaFirst)
        {
            _store.ClearArena(terminal.Stamp).GetAwaiter().GetResult();
            Assert.That(File.ReadAllBytes(Run), Is.EqualTo(run));
            _store.ClearRun().GetAwaiter().GetResult();
        }
        else
        {
            _store.ClearRun().GetAwaiter().GetResult();
            Assert.That(File.ReadAllBytes(Arena), Is.EqualTo(arena));
            _store.ClearArena(terminal.Stamp).GetAwaiter().GetResult();
        }
        Assert.That(Directory.GetFiles(_root), Is.EquivalentTo(new[] { Profile }));
        Assert.That(File.ReadAllBytes(Profile), Is.EqualTo(profile));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OnlyTheNextRevisionAndExactTerminalAreWritable(bool disk)
    {
        ISaveStore store = disk ? _store : new InMemorySaveStore();
        Assert.That(store.SaveArena(default).IsFaulted, Is.True);
        Assert.That(store.SaveArena(Boundary(2)).IsFaulted, Is.True);
        Save(store, Boundary(1));
        Assert.That(store.SaveArena(Boundary(1, 2)).IsFaulted, Is.True);
        Assert.That(store.SaveArena(Boundary(3)).IsFaulted, Is.True);
        Assert.That(store.SaveArena(Boundary(2, 2)).IsFaulted, Is.True);
        Save(store, Boundary(2));
        Assert.That(store.ClearArena(Boundary(2).Stamp).IsFaulted, Is.True);
        Save(store, Boundary(3));
        Assert.That(store.SaveArena(Boundary(2)).IsFaulted, Is.True);
        var terminal = Boundary(4, outcome: ArenaOutcome.Finish);
        Save(store, terminal);
        Assert.That(store.SaveArena(Boundary(5)).IsFaulted, Is.True);
        Assert.That(store.ClearArena(Boundary(3).Stamp).IsFaulted, Is.True);
        Assert.That(store.ClearArena(Boundary(4, 2).Stamp).IsFaulted, Is.True);
        Assert.That(store.LoadArena().Result.Value.Outcome, Is.EqualTo(ArenaOutcome.Finish));
        store.ClearArena(terminal.Stamp).GetAwaiter().GetResult();
        Save(store, Boundary(1, 2));
        Assert.That(store.ClearArena(terminal.Stamp).IsFaulted, Is.True);
        Assert.That(store.LoadArena().Result.Value.Stamp, Is.EqualTo(Boundary(1, 2).Stamp));
    }

    [TestCase("\"version\":2", "\"version\":3", SaveStatus.Unsupported)]
    [TestCase("\"rulesRevision\":2", "\"rulesRevision\":1", SaveStatus.Unsupported)]
    [TestCase("mode.arena", "mode.jungle")]
    [TestCase("character.ranger", "character.missing")]
    [TestCase("enemy.frog", "enemy.missing")]
    [TestCase("arena.greybox", "arena.missing")]
    [TestCase("enemy.frog", "bad id")]
    [TestCase("\"revision\":1", "\"revision\":0")]
    [TestCase("\"sequence\":1", "\"sequence\":9223372036854775808")]
    [TestCase("00000001000000000000000000000000", "00000000000000000000000000000000")]
    [TestCase("Prepared", "Opening")]
    [TestCase("Prepared", "Unknown")]
    [TestCase("Prepared", "0")]
    [TestCase("Prepared", "Terminal")]
    [TestCase("Normal", "Boss")]
    [TestCase("\"sector\":\"North\"", "\"sector\":\"Invalid\"")]
    [TestCase("\"bag\":[]", "\"bag\":[{\"card\":\"Horde\"}]")]
    [TestCase("\"ordinal\":1", "\"ordinal\":2")]
    [TestCase("\"group\":1", "\"group\":6")]
    [TestCase("\"elite\":false", "\"elite\":0")]
    [TestCase("\"reached\":0", "\"reached\":1")]
    [TestCase("\"level\":1", "\"level\":31")]
    [TestCase("\"pending\":0", "\"pending\":1")]
    [TestCase("\"baseDue\":0", "\"baseDue\":1")]
    [TestCase("\"carry\":[]", "\"carry\":null")]
    [TestCase("\"carry\":[]", "\"carry\":[{}]")]
    [TestCase("\"carry\":[]", "\"carry\":[{\"name\":\"spent\"}]")]
    [TestCase("\"carry\":[]", "\"carry\":[{\"name\":\"\",\"value\":1}]")]
    [TestCase("\"carry\":[]", "\"carry\":[{\"name\":\"spent\",\"value\":1e999}]", SaveStatus.Corrupt)]
    [TestCase("\"loadout\":[]", "\"loadout\":null")]
    [TestCase("\"manual\":[", "\"manual\":[\"\",")]
    [TestCase("\"taken\":[]", "\"taken\":[null]")]
    [TestCase("\"equipped\":[]", "\"equipped\":[\"skill.unknown\"]")]
    [TestCase("81.5", "1e60")]
    [TestCase("81.5", "NaN", SaveStatus.Corrupt)]
    [TestCase("81.5", "-1")]
    [TestCase("18150221502875215075", "-1")]
    [TestCase("\"seed\":-505", "\"seed\":-505,\"seed\":3", SaveStatus.Corrupt)]
    public void InvalidArenaSurvivesReadWriteAndClear(string before, string after, SaveStatus status = SaveStatus.Invalid)
    {
        Advance(1);
        string good = File.ReadAllText(Arena);
        string bad = good.Replace(before, after);
        Assert.That(bad, Is.Not.EqualTo(good), good);
        File.WriteAllText(Arena, bad);
        AssertProtected(status);
    }

    private void AssertProtected(SaveStatus status)
    {
        byte[] bytes = File.ReadAllBytes(Arena);
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(status));
        Assert.That(_store.SaveArena(Boundary(2)).IsFaulted, Is.True);
        Assert.That(_store.ClearArena(Boundary(1).Stamp).IsFaulted, Is.True);
        Assert.That(File.ReadAllBytes(Arena), Is.EqualTo(bytes));
    }

    [TestCase("path.ranger.marksman", "path.ranger.missing")]
    [TestCase("skill.ranger.quick-draw", "skill.ranger.missing")]
    [TestCase("skill.ranger.quick-draw", "skill.beastmaster.pounce")]
    [TestCase("\"restSeconds\":2.5", "\"restSeconds\":0")]
    [TestCase("\"reached\":1", "\"reached\":2")]
    public void DamagedRestPreservesTheAcceptedClear(string before, string after)
    {
        Advance(3);
        string original = File.ReadAllText(Arena);
        string damaged = original.Replace(before, after);
        Assert.That(damaged, Is.Not.EqualTo(original));
        File.WriteAllText(Arena, damaged);
        AssertProtected(SaveStatus.Invalid);
        Assert.That(_store.SaveArena(Boundary(4)).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena), Is.EqualTo(damaged));
    }

    [Test]
    public void AnUnresolvedTerminalCannotBeRetiredOrReplaced()
    {
        Advance(2);
        var terminal = Boundary(3, outcome: ArenaOutcome.Death);
        Save(_store, terminal);
        string good = File.ReadAllText(Arena);
        File.WriteAllText(Arena, good.Replace("Death", "None"));
        AssertProtected(SaveStatus.Invalid);
        Assert.That(_store.ClearArena(terminal.Stamp).IsFaulted, Is.True);
        File.WriteAllText(Arena, good);
        var noCatalog = new LocalJsonSaveStore(_root);
        Assert.That(noCatalog.LoadArena().Result.Resolved, Is.False);
        Assert.That(noCatalog.ClearArena(terminal.Stamp).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena), Is.EqualTo(good));
    }

    [Test]
    public void PurchasedVolleyCanOccupyAManualSlotButNotAStartingLoadout()
    {
        Advance(2);
        var rest = Boundary(3);
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        var volley = new ContentId("skill.ranger.volley");
        ArenaSnapshot WithSkill(ContentId id, bool starting)
        {
            slots[1] = id;
            var equipped = new[] { id };
            var build = new ArenaBuild(Vector2.Zero, Vector2.UnitX, Vector2.Zero, 95, 0,
                3, .8799591f, 1, default, equipped, slots, equipped, starting ? equipped : Array.Empty<ContentId>());
            return new ArenaSnapshot(rest.Stamp, rest.HeroId, rest.Seed, ArenaPhase.Rest,
                rest.Totals, rest.Plan, build, 2.5f, recovered: 0);
        }
        Assert.Throws<ArgumentException>(() => WithSkill(volley, true).ValidateContent(_catalog));
        Assert.Throws<ArgumentException>(() => WithSkill(new ContentId("skill.ranger.quick-draw"), false)
            .ValidateContent(_catalog));
        var expected = WithSkill(volley, false);
        Save(_store, expected);
        var loaded = _store.LoadArena().Result.Value;
        Assert.IsTrue(expected.Matches(loaded));
        Assert.AreEqual(volley, loaded.Build.Manual[1]);
    }

    [Test]
    public void ActiveSkillsAndManualHolesSurviveJson()
    {
        var sample = Boundary(1);
        var active = new[] { new ContentId("skill.beastmaster.pounce") };
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        slots[3] = active[0];
        var build = new ArenaBuild(Vector2.Zero, Vector2.UnitX, Vector2.Zero, 50, 0,
            1, 0, 0, default, Array.Empty<ContentId>(), slots, active, active);
        Save(_store, new ArenaSnapshot(sample.Stamp, new ContentId("character.beastmaster"),
            25, ArenaPhase.Prepared, sample.Totals, sample.Plan, build));
        var loaded = _store.LoadArena().Result.Value.Build;
        Assert.That(loaded.Loadout, Is.EqualTo(active));
        Assert.That(loaded.Equipped, Is.EqualTo(active));
        Assert.That(loaded.Manual, Is.EqualTo(slots));
    }

    [Test]
    public void TornPrimaryAndSwappedPayloadsBlockOnlyTheirOwnSlot()
    {
        Advance(1);
        string arena = File.ReadAllText(Arena);
        File.WriteAllText(Arena, arena.Substring(0, arena.Length / 2));
        AssertProtected(SaveStatus.Corrupt);
        _store.SaveRun(Campaign(_catalog)).GetAwaiter().GetResult();
        string campaign = File.ReadAllText(Run);
        File.WriteAllText(Arena, campaign);
        AssertProtected(SaveStatus.Unsupported);
        File.WriteAllText(Run, arena);
        File.WriteAllText(Profile, arena);
        Assert.That(_store.LoadRun().Result.Resolved, Is.False);
        Assert.That(_store.ClearRun().IsFaulted, Is.True);
        Assert.That(_store.SaveRun(Campaign(_catalog)).IsFaulted, Is.True);
        Assert.That(_store.SaveProfile(PlayerProfile.Default).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Run), Is.EqualTo(arena));
        Assert.That(File.ReadAllText(Profile), Is.EqualTo(arena));
        File.WriteAllText(Run, campaign.Replace("mode.jungle", "mode.arena"));
        Assert.That(_store.ClearRun().IsFaulted, Is.True);
        File.WriteAllText(Arena, arena);
        Save(_store, Boundary(2));
        Assert.That(File.ReadAllText(Run), Is.EqualTo(campaign.Replace("mode.jungle", "mode.arena")));
    }

    [TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
    [TestCase(5), TestCase(6), TestCase(7), TestCase(8)]
    public void AllSupportedRunVersionsRemainIndependent(int version)
    {
        _store.SaveRun(Campaign(_catalog)).GetAwaiter().GetResult();
        string legacy = File.ReadAllText(Run).Replace("\"version\":8", "\"version\":" + version);
        File.WriteAllText(Run, legacy);
        Advance(2);
        Assert.That(_store.LoadRun().Result.Value.Version, Is.EqualTo(8));
        Assert.That(File.ReadAllText(Run), Is.EqualTo(legacy));
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(ArenaPhase.Opening));
    }

    [Test]
    public void MissingParentAndInterruptedStageCleanup()
    {
        var path = Path.Combine(_root, "new", "saves");
        var fresh = new LocalJsonSaveStore(path, _catalog);
        Save(fresh, Boundary(1));
        Assert.IsTrue(Boundary(1).Matches(fresh.LoadArena().Result.Value));
        Advance(2);
        byte[] before = File.ReadAllBytes(Arena);
        File.Copy(Arena, Arena + ".tmp");
        using (File.Open(Arena + ".tmp", FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.IsTrue(_store.SaveArena(Boundary(3)).IsFaulted);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(Arena));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(Arena + ".tmp"));
        }
        Save(_store, Boundary(3));
        Assert.IsTrue(Boundary(3).Matches(_store.LoadArena().Result.Value));
        Assert.IsFalse(File.Exists(Arena + ".tmp"));
    }

    [Test]
    public void OrphanBackupAndReadFailuresCannotAuthorizeAStart()
    {
        Advance(1);
        File.Move(Arena, Arena + ".tmp");
        File.WriteAllText(Arena + ".bak", "evidence");
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.RecoveryRequired));
        Assert.That(_store.SaveArena(Boundary(1)).IsFaulted, Is.True);
        File.Delete(Arena + ".bak");
        Assert.That(_store.LoadArena().Result.HasValue, Is.True);
        Assert.That(File.Exists(Arena + ".tmp"), Is.False);
        using (File.Open(Arena, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.Unavailable));
            Assert.That(_store.SaveArena(Boundary(2)).IsFaulted, Is.True);
            Assert.That(_store.ClearArena(Boundary(1).Stamp).IsFaulted, Is.True);
        }
        File.WriteAllText(Arena + ".tmp", "{\"version\":99}");
        Assert.That(_store.SaveArena(Boundary(2)).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena + ".tmp"), Is.EqualTo("{\"version\":99}"));
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(ArenaPhase.Prepared));
    }

    [TestCase("{", SaveStatus.Corrupt)]
    [TestCase("{\"version\":1}", SaveStatus.Invalid)]
    [TestCase("{\"version\":3}", SaveStatus.Unsupported)]
    public void RefusedOrphanCannotBePromotedOrOverwritten(string json, SaveStatus status)
    {
        File.WriteAllText(Arena + ".tmp", json);
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(status));
        Assert.That(_store.SaveArena(Boundary(1)).IsFaulted, Is.True);
        Assert.That(_store.ClearArena(Boundary(1).Stamp).IsFaulted, Is.True);
        Assert.That(File.Exists(Arena), Is.False);
        Assert.That(File.ReadAllText(Arena + ".tmp"), Is.EqualTo(json));
    }

    [TestCase(".tmp")]
    [TestCase(".backup")]
    [TestCase(".bak")]
    public void ConflictingSameRevisionCannotBeDiscarded(string suffix)
    {
        Advance(2);
        var original = File.ReadAllText(Arena);
        var conflict = original.Replace("\"seed\":-505", "\"seed\":-506");
        Assert.AreNotEqual(original, conflict);
        File.WriteAllText(Arena + suffix, conflict);
        Assert.AreEqual(SaveStatus.RecoveryRequired, _store.LoadArena().Result.Status);
        Assert.IsTrue(_store.SaveArena(Boundary(3)).IsFaulted);
        Assert.AreEqual(conflict, File.ReadAllText(Arena + suffix));
        Assert.AreEqual(original, File.ReadAllText(Arena));
    }

    [Test]
    public void OrphanSuccessorIsNotARecoverySource()
    {
        Advance(2);
        var bytes = File.ReadAllBytes(Arena);
        File.Move(Arena, Arena + ".tmp");
        Assert.AreEqual(SaveStatus.RecoveryRequired, _store.LoadArena().Result.Status);
        Assert.IsTrue(_store.SaveArena(Boundary(1)).IsFaulted);
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Arena + ".tmp"));
        Assert.IsFalse(File.Exists(Arena));
    }

    [Test]
    public void LocalWriteLatency()
    {
        Advance(2);
        const int count = 40;
        var samples = new long[5][];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = new long[count];
        var timer = new System.Diagnostics.Stopwatch();
        long created = 0, flushed = 0, replacing = 0, replaced = 0;
        _store.ObserveWrite = (_, at) =>
        {
            switch (at)
            {
                case LocalJsonSaveStore.WriteStep.Create:
                    created = timer.ElapsedTicks;
                    break;
                case LocalJsonSaveStore.WriteStep.Flushed:
                    flushed = timer.ElapsedTicks;
                    break;
                case LocalJsonSaveStore.WriteStep.Replace:
                    replacing = timer.ElapsedTicks;
                    break;
                case LocalJsonSaveStore.WriteStep.Replaced:
                    replaced = timer.ElapsedTicks;
                    break;
            }
        };
        for (int i = 0; i < count; i++)
        {
            var next = Boundary(i + 3);
            timer.Restart();
            Save(_store, next);
            samples[0][i] = timer.ElapsedTicks;
            samples[1][i] = flushed - created;
            samples[2][i] = replaced - replacing;
            samples[3][i] = samples[0][i] - replaced;
            timer.Restart();
            var disk = _store.LoadArena().Result;
            samples[4][i] = timer.ElapsedTicks;
            Assert.IsTrue(disk.Value.Matches(next));
        }
        foreach (var row in samples)
        {
            Array.Sort(row);
            double us = 1000000.0 / System.Diagnostics.Stopwatch.Frequency;
            TestContext.WriteLine($"AR19 disk n={count} p50={row[19] * us:F2} p95={row[37] * us:F2} max={row[39] * us:F2}");
        }
    }

    [Test]
    public void TerminalBackupBlocksOlderActivePrimary()
    {
        Advance(2);
        string opening = File.ReadAllText(Arena);
        Save(_store, Boundary(3, outcome: ArenaOutcome.Finish));
        string terminal = File.ReadAllText(Arena);
        File.Move(Arena, Arena + ".backup");
        File.WriteAllText(Arena, opening);
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.RecoveryRequired));
        Assert.That(_store.SaveArena(Boundary(3)).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena), Is.EqualTo(opening));
        Assert.That(File.ReadAllText(Arena + ".backup"), Is.EqualTo(terminal));
    }

#if UNITY_EDITOR_WIN
    [Test]
    public void CampaignReplacementFailureLeavesArenaUsableAndBothPrimariesIntact()
    {
        Advance(2);
        RunSnapshot first = Campaign(_catalog);
        RunSnapshot next = new TestStart(_catalog).At(first.ModeId, first.CharacterId, 50509, default, 2);
        _store.SaveRun(first).GetAwaiter().GetResult();
        byte[] campaign = File.ReadAllBytes(Run);
        byte[] arena = File.ReadAllBytes(Arena);
        using (File.Open(Run, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.Catch<IOException>(() => _store.SaveRun(next).GetAwaiter().GetResult());
        Assert.That(File.ReadAllBytes(Run), Is.EqualTo(campaign));
        Assert.That(File.ReadAllBytes(Arena), Is.EqualTo(arena));
        byte[] staged = File.ReadAllBytes(Run + ".tmp");
        Assert.That(_store.LoadRun().Result.Value.Seed, Is.EqualTo(first.Seed));
        Save(_store, Boundary(3));
        Assert.That(File.ReadAllBytes(Run + ".tmp"), Is.EqualTo(staged));
        _store.SaveRun(next).GetAwaiter().GetResult();
        Assert.That(_store.LoadRun().Result.Value.Seed, Is.EqualTo(next.Seed));
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(ArenaPhase.Rest));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FailedReplacementKeepsPrimaryAndAllowsExactRetry(bool ending)
    {
        Advance(2);
        var next = Boundary(3, outcome: ending ? ArenaOutcome.Death : ArenaOutcome.None);
        byte[] bytes = File.ReadAllBytes(Arena);
        using (File.Open(Arena, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.That(_store.SaveArena(next).IsFaulted, Is.True);
        Assert.That(File.ReadAllBytes(Arena), Is.EqualTo(bytes));
        Assert.That(File.Exists(Arena + ".tmp"), Is.True);
        Assert.That(_store.LoadArena().Result.Status,
            Is.EqualTo(ending ? SaveStatus.RecoveryRequired : SaveStatus.Loaded));
        if (ending)
            Assert.That(_store.SaveArena(Boundary(3)).IsFaulted, Is.True);
        Save(_store, next);
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(next.Phase));
        Assert.That(File.Exists(Arena + ".tmp"), Is.False);
    }
#endif

    [Test]
    public void CompetingRevisionsCannotBothCommit()
    {
        Advance(2);
        var other = new LocalJsonSaveStore(_root, _catalog);
        var rest = Boundary(3);
        var death = Boundary(3, outcome: ArenaOutcome.Death);
        Task<bool> first = Task.Run(() => _store.SaveArena(rest).IsCompletedSuccessfully);
        Task<bool> second = Task.Run(() => other.SaveArena(death).IsCompletedSuccessfully);
        Task.WaitAll(first, second);
        Assert.That(first.Result ^ second.Result, Is.True);
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(first.Result ? rest.Phase : death.Phase));
    }
}
