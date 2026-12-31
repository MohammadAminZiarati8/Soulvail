using System;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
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
        var totals = new ArenaTotals(reached, cleared, 17, cleared * 3, cleared / 5, 0,
            cleared * 12.5f, cleared * 74.125, cleared * 5, cleared / 5 * 25);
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
            totals, plan, build, rest ? 2.5f : 0);
    }

    internal static RunSnapshot Campaign(ContentCatalog catalog) => new TestStart(catalog).At(
        new ContentId("mode.jungle"), new ContentId("character.beastmaster"), 50508, default, 1);

    internal static void Save(ISaveStore store, ArenaSnapshot snapshot) =>
        store.SaveArena(snapshot).GetAwaiter().GetResult();

    private void Advance(int revision)
    {
        for (int i = 1; i <= revision; i++)
            Save(_store, Snapshot(i));
    }

    [Test]
    public void RulesOneRemainsTheOnlyWriterAndCannotLoseAnExtendedPlan()
    {
        var prepared = Snapshot(1);
        var p = prepared.Plan;
        var selection = new ArenaPlan.Selection(_catalog.Mode(ArenaSnapshot.Mode).Balance,
            Array.Empty<ContentId>(), Array.Empty<ArenaPlan.PairKey>(), Array.Empty<ArenaPlan.Assignment>());
        var extended = new ArenaPlan(1, p.Objective, p.FloorId, p.Terrain, p.Duration, p.Random,
            p.Arrivals, p.Bag, p.Signatures, p.RecentBosses, selection: selection);
        Assert.True(_store.SaveArena(new ArenaSnapshot(prepared.Stamp, prepared.HeroId, prepared.Seed,
            ArenaPhase.Prepared, prepared.Totals, extended, prepared.Build)).IsFaulted);
        Assert.False(File.Exists(Arena));
        Save(_store, prepared);
        var json = File.ReadAllText(Arena);
        StringAssert.Contains("\"version\":1,", json);
        StringAssert.Contains("\"rulesRevision\":1,", json);
        foreach (var name in new[] { "layoutId", "appointments", "spentSolos", "spentPairs", "modifiers", "healFraction" })
            StringAssert.DoesNotContain(name, json);
        var read = new LocalJsonSaveStore(_root, _catalog).LoadArena().Result.Value;
        Assert.True(prepared.Matches(read));
        Assert.True(read.Plan.IsLegacy);
        Assert.AreEqual(json, File.ReadAllText(Arena));
    }

    [Test]
    public void TerminalSettlesWithoutEncounterCatalogOrOpeningBuild()
    {
        var withoutBosses = new ContentCatalog(_catalog.Characters, _catalog.Enemies, _catalog.Modes);
        var terminal = Snapshot(12, outcome: ArenaOutcome.Finish);
        var stamp = terminal.Stamp;
        var profile = PlayerProfile.Default.WithArena(new ArenaProgress(stamp.Lineage, true,
            new[] { new ArenaBest(terminal.HeroId, 17) }, stamp.AttemptId));
        Assert.Throws<ArgumentException>(() => Snapshot(10).ValidateContent(withoutBosses));
        var paid = ArenaSettlement.Reconcile(profile, terminal, withoutBosses);
        Assert.AreEqual(50, paid.Arena.Receipt.Value.BasePaid);
        Assert.AreEqual(profile.Shards + 50, paid.Shards);
        Assert.AreEqual(paid.Shards, ArenaSettlement.Reconcile(paid, terminal, withoutBosses).Shards);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BothOrdersPreserveOtherSlotAndProfile(bool arenaFirst)
    {
        var prepared = Snapshot(1);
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
            ArenaSnapshot next = Snapshot(revision);
            if (revision > 1)
                Save(_store, next);
            var fresh = new LocalJsonSaveStore(_root, _catalog);
            ArenaSnapshot actual = fresh.LoadArena().Result.Value;
            Assert.That(actual.Stamp, Is.EqualTo(next.Stamp));
            Assert.That(actual.Version, Is.EqualTo(1));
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

        var terminal = Snapshot(13, outcome: ArenaOutcome.Death);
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
        Assert.That(store.SaveArena(Snapshot(2)).IsFaulted, Is.True);
        Save(store, Snapshot(1));
        Assert.That(store.SaveArena(Snapshot(1, 2)).IsFaulted, Is.True);
        Assert.That(store.SaveArena(Snapshot(3)).IsFaulted, Is.True);
        Assert.That(store.SaveArena(Snapshot(2, 2)).IsFaulted, Is.True);
        Save(store, Snapshot(2));
        Assert.That(store.ClearArena(Snapshot(2).Stamp).IsFaulted, Is.True);
        Save(store, Snapshot(3));
        Assert.That(store.SaveArena(Snapshot(2)).IsFaulted, Is.True);
        var terminal = Snapshot(4, outcome: ArenaOutcome.Finish);
        Save(store, terminal);
        Assert.That(store.SaveArena(Snapshot(5)).IsFaulted, Is.True);
        Assert.That(store.ClearArena(Snapshot(3).Stamp).IsFaulted, Is.True);
        Assert.That(store.ClearArena(Snapshot(4, 2).Stamp).IsFaulted, Is.True);
        Assert.That(store.LoadArena().Result.Value.Outcome, Is.EqualTo(ArenaOutcome.Finish));
        store.ClearArena(terminal.Stamp).GetAwaiter().GetResult();
        Save(store, Snapshot(1, 2));
        Assert.That(store.ClearArena(terminal.Stamp).IsFaulted, Is.True);
        Assert.That(store.LoadArena().Result.Value.Stamp, Is.EqualTo(Snapshot(1, 2).Stamp));
    }

    [TestCase("\"version\":1", "\"version\":2", SaveStatus.Unsupported)]
    [TestCase("\"rulesRevision\":1", "\"rulesRevision\":0", SaveStatus.Unsupported)]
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
    [TestCase("North", "Invalid")]
    [TestCase("Horde", "Ambush")]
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
    [TestCase("18446744073709551615", "-1")]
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
        Assert.That(_store.SaveArena(Snapshot(2)).IsFaulted, Is.True);
        Assert.That(_store.ClearArena(Snapshot(1).Stamp).IsFaulted, Is.True);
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
        Assert.That(_store.SaveArena(Snapshot(4)).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena), Is.EqualTo(damaged));
    }

    [Test]
    public void AnUnresolvedTerminalCannotBeRetiredOrReplaced()
    {
        Advance(2);
        var terminal = Snapshot(3, outcome: ArenaOutcome.Death);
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
        var rest = Snapshot(3);
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        var volley = new ContentId("skill.ranger.volley");
        ArenaSnapshot WithSkill(ContentId id, bool starting)
        {
            slots[1] = id;
            var equipped = new[] { id };
            var build = new ArenaBuild(Vector2.Zero, Vector2.UnitX, Vector2.Zero, 95, 0,
                3, .8799591f, 1, default, equipped, slots, equipped, starting ? equipped : Array.Empty<ContentId>());
            return new ArenaSnapshot(rest.Stamp, rest.HeroId, rest.Seed, ArenaPhase.Rest,
                rest.Totals, rest.Plan, build, 2.5f);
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
        var sample = Snapshot(1);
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
        Save(_store, Snapshot(2));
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
        Save(fresh, Snapshot(1));
        Assert.IsTrue(Snapshot(1).Matches(fresh.LoadArena().Result.Value));
        Advance(2);
        byte[] before = File.ReadAllBytes(Arena);
        File.Copy(Arena, Arena + ".tmp");
        using (File.Open(Arena + ".tmp", FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.IsTrue(_store.SaveArena(Snapshot(3)).IsFaulted);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(Arena));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(Arena + ".tmp"));
        }
        Save(_store, Snapshot(3));
        Assert.IsTrue(Snapshot(3).Matches(_store.LoadArena().Result.Value));
        Assert.IsFalse(File.Exists(Arena + ".tmp"));
    }

    [Test]
    public void OrphanBackupAndReadFailuresCannotAuthorizeAStart()
    {
        Advance(1);
        File.Move(Arena, Arena + ".tmp");
        File.WriteAllText(Arena + ".bak", "evidence");
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.RecoveryRequired));
        Assert.That(_store.SaveArena(Snapshot(1)).IsFaulted, Is.True);
        File.Delete(Arena + ".bak");
        Assert.That(_store.LoadArena().Result.HasValue, Is.True);
        Assert.That(File.Exists(Arena + ".tmp"), Is.False);
        using (File.Open(Arena, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.Unavailable));
            Assert.That(_store.SaveArena(Snapshot(2)).IsFaulted, Is.True);
            Assert.That(_store.ClearArena(Snapshot(1).Stamp).IsFaulted, Is.True);
        }
        File.WriteAllText(Arena + ".tmp", "{\"version\":99}");
        Assert.That(_store.SaveArena(Snapshot(2)).IsFaulted, Is.True);
        Assert.That(File.ReadAllText(Arena + ".tmp"), Is.EqualTo("{\"version\":99}"));
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(ArenaPhase.Prepared));
    }

    [TestCase("{", SaveStatus.Corrupt)]
    [TestCase("{\"version\":1}", SaveStatus.Invalid)]
    [TestCase("{\"version\":2}", SaveStatus.Unsupported)]
    public void RefusedOrphanCannotBePromotedOrOverwritten(string json, SaveStatus status)
    {
        File.WriteAllText(Arena + ".tmp", json);
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(status));
        Assert.That(_store.SaveArena(Snapshot(1)).IsFaulted, Is.True);
        Assert.That(_store.ClearArena(Snapshot(1).Stamp).IsFaulted, Is.True);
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
        Assert.IsTrue(_store.SaveArena(Snapshot(3)).IsFaulted);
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
        Assert.IsTrue(_store.SaveArena(Snapshot(1)).IsFaulted);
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
            var next = Snapshot(i + 3);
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
        Save(_store, Snapshot(3, outcome: ArenaOutcome.Finish));
        string terminal = File.ReadAllText(Arena);
        File.Move(Arena, Arena + ".backup");
        File.WriteAllText(Arena, opening);
        Assert.That(_store.LoadArena().Result.Status, Is.EqualTo(SaveStatus.RecoveryRequired));
        Assert.That(_store.SaveArena(Snapshot(3)).IsFaulted, Is.True);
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
        Save(_store, Snapshot(3));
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
        var next = Snapshot(3, outcome: ending ? ArenaOutcome.Death : ArenaOutcome.None);
        byte[] bytes = File.ReadAllBytes(Arena);
        using (File.Open(Arena, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.That(_store.SaveArena(next).IsFaulted, Is.True);
        Assert.That(File.ReadAllBytes(Arena), Is.EqualTo(bytes));
        Assert.That(File.Exists(Arena + ".tmp"), Is.True);
        Assert.That(_store.LoadArena().Result.Status,
            Is.EqualTo(ending ? SaveStatus.RecoveryRequired : SaveStatus.Loaded));
        if (ending)
            Assert.That(_store.SaveArena(Snapshot(3)).IsFaulted, Is.True);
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
        var rest = Snapshot(3);
        var death = Snapshot(3, outcome: ArenaOutcome.Death);
        Task<bool> first = Task.Run(() => _store.SaveArena(rest).IsCompletedSuccessfully);
        Task<bool> second = Task.Run(() => other.SaveArena(death).IsCompletedSuccessfully);
        Task.WaitAll(first, second);
        Assert.That(first.Result ^ second.Result, Is.True);
        Assert.That(_store.LoadArena().Result.Value.Phase, Is.EqualTo(first.Result ? rest.Phase : death.Phase));
    }
}
