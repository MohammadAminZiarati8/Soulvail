using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using VContainer;
using static Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Content;

[TestFixture]
[Category("AxeMasterCompatibility")]
public sealed class AxeMasterRewardTests
{
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Rhythm = new("skill.axe-master.battle-rhythm");
    private static readonly ContentId Marked = new("status.enemy.marked");

    [Test]
    public void Gravemaw_ProtectedSpinCannotDamageMarkOrPush_ExposedDefeatCountsOnce()
    {
        using var boot = Boot();
        var checkpoint = Snapshot(Beastmaster, 29, 26, new[] { Rhythm, Whirl }, stage: 25);
        using var arena = new Arena(boot, checkpoint);
        var windows = new List<GravemawWindow>();
        var clears = new List<StageCleared>();
        var xp = new List<float>();
        int rings = 0;
        using var onWindow = arena.Hub.Subscribe<GravemawWindow>(windows.Add);
        using var onRing = arena.Hub.Subscribe<GravemawRingArmed>(_ => rings++);
        using var onClear = arena.Hub.Subscribe<StageCleared>(clears.Add);
        using var onXp = arena.Hub.Subscribe<XpChanged>(e => xp.Add(e.Gained));
        arena.Start(checkpoint);
        arena.World.SpawnPoints = new[] { Vector3.UnitZ * 12f };
        arena.Arrive();
        EnemyAgent boss = arena.Enemies.Registry.Alive.ToArray().Single();
        Assert.That(boss.Spec.Id.Value, Is.EqualTo("enemy.gravemaw"));
        Assert.That(arena.Enemies.IsLight(boss.Id), Is.False);
        arena.Sense(boss, Vector3.UnitZ * 1.5f);
        arena.Until(() => !boss.IsVulnerable);
        float hp = boss.Health.Current;
        arena.Run.CastSkillNow(Whirl);
        Assert.That(arena.Run.State.WhirlingAxes.IsActive, Is.True);
        Assert.That(arena.Contact(boss, 100000f).Applied, Is.Zero);
        arena.Tick(0.55f);
        Assert.That(boss.Health.Current, Is.EqualTo(hp));
        Assert.That(arena.Enemies.IsMarked(boss.Id), Is.False);
        Assert.That(arena.Intents.Knockbacks, Is.Empty);
        Assert.That(arena.Deaths, Is.Empty);
        Assert.That(arena.Enemies.PendingXp, Is.Zero);
        Assert.That(arena.Run.State.StatusCount, Is.Zero);

        arena.Until(() => rings > 0);
        arena.World.PlayerPosition = -Vector3.UnitZ * 10f;
        arena.Until(() => windows.Any(e => e.Open));
        Assert.That(arena.Contact(boss, 1f).Applied, Is.Positive);
        Assert.That(arena.Enemies.IsMarked(boss.Id), Is.True);
        Assert.That(arena.Contact(boss, 100000f).Killed, Is.True);
        Assert.That(arena.Contact(boss, 100000f).Killed, Is.False);
        Assert.That(arena.Enemies.PendingXp, Is.Zero, "A campaign boss uses the separate threshold grant.");
        Assert.That(arena.Enemies.PendingKills, Is.EqualTo(1));
        arena.Until(() => clears.Count != 0);
        Assert.That(clears.Select(e => e.Stage), Is.EqualTo(new[] { 25 }));
        Assert.That(arena.Deaths.Select(e => e.Id), Is.EqualTo(new[] { boss.Id }));
        float expectedXp = 0.75f * (20f + 5.5f * MathF.Pow(30, 1.4f));
        Assert.That(xp, Is.EqualTo(new[] { expectedXp }).Within(0.001f));
        Assert.That(arena.Run.State.Xp, Is.EqualTo(expectedXp).Within(0.001f));
        Assert.That(arena.Run.State.Level, Is.EqualTo(29));
        Assert.That(arena.Run.State.StatusCount, Is.Zero, "Stage clear retires the earned axe stack.");
    }

    [Test]
    public void SameTickAxeContactsAndHoundFinisherCreditOnlyTheirOwnKills()
    {
        using var boot = Boot();
        // One normal frog crosses the level-15 threshold. Three regular frogs pay 54 XP in all.
        float beforeLevel = 20f + 5.5f * MathF.Pow(15, 1.4f) - 10f;
        var checkpoint = Snapshot(Beastmaster, 14, 12, new[] { Rhythm }, xp: beforeLevel);
        using var arena = new Arena(boot, checkpoint);
        var levels = new List<int>();
        var clears = new List<int>();
        var bites = new List<PetBit>();
        PetSpawned hound = default;
        using var onLevel = arena.Hub.Subscribe<LeveledUp>(e => levels.Add(e.Level));
        using var onClear = arena.Hub.Subscribe<StageCleared>(e => clears.Add(e.Stage));
        using var onBite = arena.Hub.Subscribe<PetBit>(bites.Add);
        using var onPet = arena.Hub.Subscribe<PetSpawned>(e => hound = e);
        arena.Start(checkpoint);
        arena.World.SpawnPoints = new[] { Vector3.UnitZ * 12f, Vector3.UnitX * 12f, -Vector3.UnitX * 12f };
        arena.Arrive();
        arena.Until(() => arena.Enemies.Registry.Alive.Length == 3);
        EnemyAgent[] frogs = arena.Enemies.Registry.Alive.ToArray();
        foreach (var frog in frogs)
            Assert.That(frog.Spec.Id.Value, Is.EqualTo("enemy.frog"));

        EnemyAgent summoned = arena.Enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX * 16f);
        Assert.That(summoned.PaysXp, Is.False);
        Assert.That(arena.Contact(summoned, 100f).Killed, Is.True);
        Assert.That(arena.Enemies.PendingXp, Is.Zero);
        Assert.That(arena.Enemies.PendingKills, Is.EqualTo(1));

        EnemyAgent petTarget = frogs[0];
        Assert.That(arena.Contact(petTarget, petTarget.Health.Current - 1f).Killed, Is.False);
        Assert.That(arena.Enemies.Remaining(petTarget.Id, Marked), Is.EqualTo(4f).Within(0.001f));
        arena.Tick(0.25f);
        Assert.That(arena.Enemies.Remaining(petTarget.Id, Marked), Is.LessThan(4f));
        Assert.That(arena.Contact(petTarget, 0.25f).Applied, Is.Positive);
        Assert.That(arena.Enemies.Remaining(petTarget.Id, Marked), Is.EqualTo(4f).Within(0.001f));

        Assert.That(arena.Contact(frogs[1], 100f).Killed, Is.True);
        Assert.That(arena.Contact(frogs[1], 100f).Killed, Is.False);
        Assert.That(arena.Enemies.PendingXp, Is.EqualTo(18f));
        Assert.That(arena.Enemies.PendingKills, Is.EqualTo(1), "Two simultaneous lethal contacts credit one death.");
        arena.Tick();
        Assert.That(levels, Is.EqualTo(new[] { 15 }));
        Assert.That(arena.Run.State.Xp, Is.EqualTo(8f).Within(0.001f));
        Assert.That(arena.Run.SkillPoints, Is.EqualTo(13));

        Assert.That(hound.IsLead, Is.True);
        arena.World.MoveInput = Vector2.UnitX;
        arena.Sense(petTarget, Vector3.UnitZ);
        arena.World.AddPet() = new EnemySense { Id = hound.Id, Position = Vector3.UnitZ, HasLineOfSight = true };
        int rhythmBeforeBite = RhythmStacks(arena.Run.State);
        Assert.That(rhythmBeforeBite, Is.EqualTo(2), "The two axe kills include the zero-XP summon.");
        arena.Until(() => !arena.Run.State.IsEnemyAlive(petTarget.Id), limit: 25);
        Assert.That(bites.Any(hit => hit.PetId == hound.Id && hit.EnemyId == petTarget.Id), Is.True);
        Assert.That(arena.Run.State.Xp, Is.EqualTo(26f).Within(0.001f));
        Assert.That(RhythmStacks(arena.Run.State), Is.EqualTo(rhythmBeforeBite));
        Assert.That(clears, Is.Empty);

        Assert.That(arena.Contact(frogs[2], 100f).Killed, Is.True);
        arena.Until(() => clears.Count != 0);
        Assert.That(arena.Deaths.Select(e => e.Id), Is.EquivalentTo(new[] { summoned.Id, frogs[0].Id, frogs[1].Id, frogs[2].Id }));
        Assert.That(arena.Run.State.Xp, Is.EqualTo(44f).Within(0.001f));
        Assert.That(levels, Is.EqualTo(new[] { 15 }));
        Assert.That(clears, Is.EqualTo(new[] { 1 }));
        arena.World.HasGate = true;
        arena.World.GatePosition = arena.World.PlayerPosition;
        arena.Until(() => arena.Run.State.StageIndex == 2);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CroakerKillPersistsOnceBeforeQuitOrMutualDeath(bool mutual)
    {
        using var boot = Boot();
        var checkpoint = Snapshot(Beastmaster, 5, 4, stage: 5);
        var profiles = new ProfileStore(new Soulvail.Tests.Core.Fakes.InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default);
        int writes = 0;
        profiles.PersistenceChanged += () => writes++;
        int expected = 0;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            using var arena = new Arena(boot, checkpoint);
            using var places = new PlaceWriter(profiles, arena.Hub, arena.Run);
            arena.Start(checkpoint);
            arena.World.SpawnPoints = new[] { Vector3.UnitZ * 12f };
            arena.Arrive();
            var boss = arena.Enemies.Registry.Alive.ToArray().Single();
            Assert.That(boss.Spec.Id.Value, Is.EqualTo("enemy.croaker"));
            arena.Hub.Publish(new EnemyDied(boss.Id, boss.Spec.Id, boss.Position));
            var other = arena.Enemies.SpawnBoss(new ContentId("boss.croaker"), Vector3.UnitX * 10);
            Assert.That(arena.Contact(other, 100000f).Killed, Is.True);
            Assert.That(writes, Is.EqualTo(expected), "A live or unappointed Croaker cannot count.");
            if (mutual)
                arena.Combat.ApplyDamage(100000f, arena.Run.State.Time);
            Assert.That(arena.Contact(boss, 100000f).Killed, Is.True);
            Assert.That(profiles.ArenaUnlocked, Is.True);
            arena.Hub.Publish(new EnemyDied(boss.Id, boss.Spec.Id, boss.Position));
            if (attempt == 0)
                expected++;
            Assert.That(writes, Is.EqualTo(expected), "Only the first kill writes access.");
            if (mutual)
            {
                arena.Tick();
                expected++; // PlaceWriter independently flushes the normal death record.
                Assert.That(arena.Run.IsRunning, Is.False);
            }
            arena.Run.End();
            Assert.That(writes, Is.EqualTo(expected));
        }
    }

    [TestCase("before")]
    [TestCase("debug")]
    [TestCase("sunscar")]
    [TestCase("fabricated")]
    public void NoAccessWithoutQualifyingKill(string reason)
    {
        using var boot = Boot();
        var mode = reason == "sunscar" ? Sunscar : Jungle;
        var checkpoint = reason == "debug"
            ? new TestStart(boot.Resolve<ContentCatalog>()).At(mode, Beastmaster, 7, new SeededRandom(7).Capture(), 5)
            : Snapshot(Beastmaster, 5, 4, stage: 5);
        using var arena = new Arena(boot, checkpoint);
        var profiles = new ProfileStore(new Soulvail.Tests.Core.Fakes.InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default);
        using var places = new PlaceWriter(profiles, arena.Hub, arena.Run);
        arena.Run.Start(new RunConfig(mode, Beastmaster, 7, 5, SpawnPlan.Empty,
            reason is "sunscar" or "fabricated" ? null : checkpoint));
        arena.World.SpawnPoints = new[] { Vector3.UnitZ * 12f };
        arena.Arrive();
        if (reason == "before")
        {
            arena.Combat.ApplyDamage(100000f, arena.Run.State.Time);
            arena.Tick();
            Assert.That(arena.Run.IsRunning, Is.False);
        }
        else
        {
            var boss = arena.Enemies.Registry.Alive.ToArray().Single();
            Assert.That(arena.Contact(boss, 100000f).Killed, Is.True);
        }
        Assert.That(profiles.Current.Arena.Unlocked, Is.False);
    }

    [Test]
    public void QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock()
    {
        string directory = TemporaryDirectory();
        try
        {
            using var boot = Boot();
            var catalog = boot.Resolve<ContentCatalog>();
            var disk = new LocalJsonSaveStore(directory);
            // Simulate an established profile that has already met every Jungle introduction except the Frog.
            var met = Ids("enemy.pitcher", "enemy.puffball", "enemy.panther", "enemy.mossguard",
                "enemy.shaman", "enemy.bullfrog", "enemy.stalker", "enemy.thornweaver");
            var profiles = new ProfileStore(disk);
            profiles.Adopt(PlayerProfile.Default);
            profiles.Update(current => current.WithShards(100).WithMetArchetypes(met).WithSelection(new("character.ranger"), Jungle));
            var saved = new SavedRun();
            var checkpoint = Snapshot(Beastmaster, 30, 27, new[] { Rhythm, Whirl }, stage: 30);
            Assert.That(ClassUnlocks.IsUnlocked(Beastmaster, profiles.Current, catalog), Is.False);
            Assert.That(PlaceUnlocks.IsUnlocked(Sunscar, profiles.Current, catalog), Is.False);

            using (var quit = new Arena(boot, checkpoint))
            {
                using var writer = new SaveWriter(disk, quit.Hub, saved);
                using var shards = new ShardWriter(profiles, quit.Hub, catalog);
                using var places = new PlaceWriter(profiles, quit.Hub);
                quit.Start(checkpoint, shards.ArchetypesAlreadyMet);
                RunSnapshot opening = saved.Value;
                quit.Run.End();
                Assert.That(saved.Value, Is.EqualTo(opening));
                Assert.That(disk.LoadRun().GetAwaiter().GetResult().Value.StageIndex, Is.EqualTo(30));
                Assert.That(profiles.Current.Shards, Is.EqualTo(100));
                Assert.That(profiles.Current.BestStages, Is.Empty);
            }

            var continued = disk.LoadRun().GetAwaiter().GetResult().Value;
            SettleApex(boot, continued, disk, profiles, saved, 635, Ids("enemy.frog"));
            Assert.That(profiles.Current.Shards, Is.EqualTo(735));
            Assert.That(ClassUnlocks.IsUnlocked(Beastmaster, profiles.Current, catalog), Is.True);
            Assert.That(PlaceUnlocks.IsUnlocked(Sunscar, profiles.Current, catalog), Is.True);
            ContentId[] firstUnlocks = profiles.Current.UnlockedCharacterIds.ToArray();

            using (var fresh = new Arena(boot, Snapshot(Beastmaster, 1, 0)))
            {
                using var writer = new SaveWriter(disk, fresh.Hub, saved);
                fresh.Run.Start(new RunConfig(Jungle, Beastmaster, 7, 1, SpawnPlan.Empty, null));
                Assert.That(fresh.Run.State.PathId, Is.EqualTo(default(ContentId)));
                Assert.That(fresh.Run.State.TakenNodeCount, Is.Zero);
                Assert.That(fresh.Run.State.StatusCount, Is.Zero);
                Assert.That(fresh.Run.State.OwnedActiveCount, Is.Zero);
                Assert.That(saved.Value.StageIndex, Is.EqualTo(1));
            }

            // Replay the final encounter with an unspent build. Depth and boss rewards recur.
            SettleApex(boot, Snapshot(Beastmaster, 30, 29, stage: 30), disk, profiles, saved, 610, Array.Empty<ContentId>());
            var onDisk = disk.LoadProfile().GetAwaiter().GetResult().Value;
            Assert.That(onDisk.Shards, Is.EqualTo(1345));
            Assert.That(onDisk.BestStage(Jungle), Is.EqualTo(31), "Payout depth includes leaving the final stage.");
            Assert.That(onDisk.FinishedModeIds, Is.EqualTo(new[] { Jungle }));
            Assert.That(onDisk.UnlockedCharacterIds, Is.EqualTo(firstUnlocks));
            Assert.That(onDisk.UnlockedCharacterIds.Count(id => id == Beastmaster), Is.EqualTo(1));
            Assert.That(onDisk.MetArchetypeIds, Is.EqualTo(met.Append(new ContentId("enemy.frog"))));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void SettleApex(IObjectResolver boot, RunSnapshot checkpoint, LocalJsonSaveStore disk,
        ProfileStore profiles, SavedRun saved, int expectedShards, ContentId[] newArchetypes)
    {
        using var arena = new Arena(boot, checkpoint);
        using var writer = new SaveWriter(disk, arena.Hub, saved);
        using var shards = new ShardWriter(profiles, arena.Hub, boot.Resolve<ContentCatalog>());
        using var places = new PlaceWriter(profiles, arena.Hub);
        var order = new List<string>();
        var payouts = new List<ShardsAwarded>();
        int snapshots = 0;
        using var onSave = arena.Hub.Subscribe<RunSnapshotTaken>(_ => snapshots++);
        using var onAward = arena.Hub.Subscribe<ShardsAwarded>(e => { payouts.Add(e); order.Add("payout"); });
        using var onFinish = arena.Hub.Subscribe<ModeFinished>(e =>
        {
            order.Add("finish");
            Assert.That(e.FinalStage, Is.EqualTo(30));
            Assert.That(saved.IsPresent, Is.False);
        });
        using var onEnd = arena.Hub.Subscribe<RunEnded>(_ => order.Add("end"));
        arena.Start(checkpoint, shards.ArchetypesAlreadyMet);
        arena.World.SpawnPoints = new[] { Vector3.UnitZ * 12f };
        arena.Arrive();
        EnemyAgent apex = arena.Enemies.Registry.Alive.ToArray().Single();
        Assert.That(apex.Spec.Id.Value, Is.EqualTo("enemy.apex"));
        if (checkpoint.TakenNodeIds.Contains(Whirl))
        {
            arena.Sense(apex, Vector3.UnitZ * 1.5f);
            float hp = apex.Health.Current;
            arena.Run.CastSkillNow(Whirl);
            arena.Tick(0.55f);
            Assert.That(apex.Health.Current, Is.LessThan(hp), "A vulnerable non-light target takes spin damage.");
            Assert.That(arena.Intents.Knockbacks, Is.Empty);
            Assert.That(arena.Enemies.IsMarked(apex.Id), Is.True);
        }
        Assert.That(arena.Contact(apex, 100000f).Killed, Is.True);
        Assert.That(arena.Contact(apex, 100000f).Killed, Is.False);
        arena.Until(() => !arena.Run.IsRunning);
        arena.Run.End();

        Assert.That(order, Is.EqualTo(new[] { "payout", "finish", "end" }));
        Assert.That(arena.Deaths.Select(e => e.Id), Is.EqualTo(new[] { apex.Id }));
        Assert.That(snapshots, Is.EqualTo(1));
        ShardsAwarded payout = payouts.Single();
        Assert.That(payout.ModeId, Is.EqualTo(Jungle));
        Assert.That(payout.DeepestStage, Is.EqualTo(31));
        Assert.That(payout.BossesKilled, Is.EqualTo(6));
        // 31 depth × 10 + 6 bosses × 50, plus 25 only for the first new archetype.
        Assert.That(payout.Total, Is.EqualTo(expectedShards));
        Assert.That(payout.NewArchetypes, Is.EqualTo(newArchetypes));
        Assert.That(disk.LoadRun().GetAwaiter().GetResult().Status, Is.EqualTo(SaveStatus.Missing));
    }

    private static int RhythmStacks(RunState state) => Enumerable.Range(0, state.StatusCount).Select(state.StatusAt)
        .Single(entry => entry.Id.Value == "status.battle-rhythm").Stacks;

    private sealed class Arena : IDisposable
    {
        private readonly IScopedObjectResolver _scope;
        private readonly IDisposable _deaths;
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

        public Arena(IObjectResolver boot, RunSnapshot checkpoint)
        {
            _scope = ResumeScope(boot, checkpoint);
            Run = _scope.Resolve<RunSession>();
            World = _scope.Resolve<WorldSnapshot>();
            Hub = _scope.Resolve<DomainEventHub>();
            Intents = _scope.Resolve<IntentBuffer>();
            _deaths = Hub.Subscribe<EnemyDied>(Deaths.Add);
        }

        public RunSession Run { get; }
        public WorldSnapshot World { get; }
        public DomainEventHub Hub { get; }
        public IntentBuffer Intents { get; }
        public List<EnemyDied> Deaths { get; } = new();

        // Use the run's actual damage boundary to place exact contacts on the same simulated
        // instant. Tick still runs the real pet, XP drain, stage flow and settlement.
        public EnemySystem Enemies => (EnemySystem)typeof(RunState).GetProperty("Enemies", Internal).GetValue(Run.State);

        public PlayerCombat Combat => (PlayerCombat)typeof(RunState).GetProperty("Combat", Internal).GetValue(Run.State);

        public DamageResult Contact(EnemyAgent target, float damage)
        {
            var combat = Combat;
            var axes = (AxeSystem)typeof(PlayerCombat).GetProperty("Axes", Internal).GetValue(combat);
            return axes.HitResolver.Resolve(AxeHitKind.Skill, target.Id, damage, Run.State.Time, combat, Enemies);
        }

        public void Start(RunSnapshot checkpoint, IReadOnlyList<ContentId> met = null) =>
            Run.Start(new RunConfig(Jungle, Beastmaster, checkpoint.Seed, checkpoint.StageIndex,
                SpawnPlan.Empty, checkpoint, met));

        public void Sense(EnemyAgent agent, Vector3 position) =>
            World.AddEnemy() = new EnemySense { Id = agent.Id, Position = position, HasLineOfSight = true };

        public void Arrive()
        {
            Tick(StageFlow.ArrivalTime);
            Tick();
        }

        public void Tick(float dt = 0.1f)
        {
            Intents.Clear();
            World.Dt = dt;
            Run.Tick(World);
        }

        public void Until(Func<bool> done, int limit = 180)
        {
            for (int tick = 0; tick < limit && !done(); tick++)
                Tick();
            Assert.That(done(), Is.True, "Expected event within the scripted encounter.");
        }

        public void Dispose()
        {
            Run.End();
            _deaths.Dispose();
            _scope.Dispose();
        }
    }
}
