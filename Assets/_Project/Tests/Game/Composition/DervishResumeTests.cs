using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Tests.Game.Authoring;
using VContainer;
using static Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests;

namespace Soulvail.Tests.Game.Composition;

public sealed class DervishResumeTests
{
    private readonly ContentId _hero = new("character.dervish");
    private readonly ContentId _wind = new("skill.dervish.crosswind");
    private IObjectResolver _boot;
    private string _directory;

    [SetUp]
    public void SetUp()
    {
        _boot = PackleaderPathTests.Boot();
        _directory = TemporaryDirectory();
    }

    [TearDown]
    public void TearDown()
    {
        _boot.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public void ColdStartFromLastCompletedWrite([Values("mode.jungle", "mode.sunscar")] string place,
        [Values(0, 1, 3)] int ranks)
    {
        var mode = new ContentId(place);
        var disk = new LocalJsonSaveStore(_directory);
        var profile = PlayerProfile.Default.WithFinished(new ContentId("mode.jungle"))
            .WithUnlocked(new[] { _hero }).WithBestStage(mode, 25).WithSelection(_hero, mode)
            .WithMetArchetypes(Ids("enemy.frog", "enemy.bullfrog"))
            .WithHaptics(false).WithSeenFirstActiveHint(true).WithLocale("pseudo").WithShards(431);
        disk.SaveProfile(profile).GetAwaiter().GetResult();
        var catalog = _boot.Resolve<ContentCatalog>();
        var random = new SeededRandom(17);
        var initial = new TestStart(catalog).At(mode, _hero, random.Seed, random.Capture(), 25);
        Assert.That(catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        var order = Enumerable.Range(1, ranks).SelectMany(rank =>
            tree.Branches.Select(branch => branch.Tier(rank).Single())).ToArray();

        // Simulate process loss after a completed boundary write. Drop the whole container
        // and any subsequent in-memory changes. No Quit, End or teardown save can help.
        RandomState streams;
        using (var scope = ResumeScope(_boot, initial))
        {
            var run = scope.Resolve<RunSession>();
            Start(run, initial);
            foreach (var id in order)
                run.TakeNode(id);
            if (ranks > 0)
                run.SetAutoCast(_wind, false);
            var rng = scope.Resolve<IRandom>();
            foreach (var stream in new[] { rng.Spawn, rng.Offers, rng.Affixes, rng.Drops, rng.Misc })
                stream.NextFloat();
            streams = rng.Capture();
            using var writer = new SaveWriter(disk, scope.Resolve<DomainEventHub>(), new SavedRun());
            scope.Resolve<RunRecorder>().Take(run.State, 26);
            Assert.That(writer.IsWriting, Is.False);
            rng.Drops.NextFloat();
            if (ranks > 0)
                run.SetAutoCast(_wind, true);
        }
        _boot.Dispose();
        _boot = PackleaderPathTests.Boot();
        var reopened = new LocalJsonSaveStore(_directory);
        var user = reopened.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(user.Version, Is.EqualTo(5));
        Assert.That(user.Locale, Is.EqualTo(profile.Locale));
        Assert.That(user.HapticsEnabled, Is.False);
        Assert.That(user.SeenFirstActiveHint, Is.True);
        Assert.That(user.Shards, Is.EqualTo(profile.Shards));
        Assert.That(user.UnlockedCharacterIds, Is.EqualTo(profile.UnlockedCharacterIds));
        Assert.That(user.MetArchetypeIds, Is.EqualTo(profile.MetArchetypeIds));
        Assert.That(user.FinishedModeIds, Is.EqualTo(profile.FinishedModeIds));
        Assert.That(user.BestStage(mode), Is.EqualTo(25));
        Assert.That(user.SelectedModeId, Is.EqualTo(mode));
        Assert.That(user.SelectedCharacterId, Is.EqualTo(_hero));
        var last = reopened.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(last.Version, Is.EqualTo(8));
        Assert.That(last.Random, Is.EqualTo(streams));
        Assert.That(last.StageIndex, Is.EqualTo(26));
        Assert.That(last.ModeId, Is.EqualTo(mode));
        Assert.That(last.Seed, Is.EqualTo(17));
        Assert.That(last.CharacterId, Is.EqualTo(_hero));
        Assert.That(last.TakenNodeIds, Is.EqualTo(order));
        Assert.That(last.PendingLevelUps, Is.EqualTo(29 - order.Length));
        using var fresh = ResumeScope(_boot, last);
        var replay = fresh.Resolve<RunSession>();
        Assert.That(fresh.Resolve<IRandom>().Capture(), Is.EqualTo(streams));
        Start(replay, last);
        var state = replay.State;
        Assert.That(state.PlayerShield, Is.EqualTo(last.PlayerShield));
        Assert.That(state.PlayerGrantedShield, Is.Zero);
        Assert.That(state.HasGlideProtection, Is.False);
        Assert.That(state.FlowPoints, Is.Zero);
        Assert.That(state.TranceRemaining, Is.Zero);
        Assert.That(state.InFlightFinales.IsEmpty && state.InFlightCrescents.IsEmpty, Is.True);
        Assert.That(state.PathCandidates, Is.EqualTo(new[] { new ContentId("path.bladedancer") }));
        Assert.That(state.Level, Is.EqualTo(30));
        Assert.That(state.SkillPoints, Is.EqualTo(29 - order.Length));
        Assert.That(state.TakenNodeIds, Is.EqualTo(order));
        Assert.That(state.FlowThreshold, Is.EqualTo(ranks == 0 ? 5 : 4));
        Assert.That(state.OwnedActiveCount, Is.EqualTo(ranks == 0 ? 0 : 1));
        Assert.That(state.ManualSlotAt(0), Is.EqualTo(ranks == 0 ? default : _wind));
        if (ranks > 0)
            Assert.That(state.SkillCooldownSeconds(0), Is.EqualTo(ranks == 3 ? 6f : 8f));
        replay.End();
    }

    [Test]
    public void WindBarrierAndFlyingWavesStayOutOfV8()
    {
        var initial = Snapshot(_hero, 10, 9, xp: 1.25f);
        var disk = new LocalJsonSaveStore(_directory);
        using (var scope = ResumeScope(_boot, initial))
        {
            var run = scope.Resolve<RunSession>();
            Vector3 at = Vector3.UnitZ * 9f;
            Start(run, initial, new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.frog"), at) }));
            foreach (var id in Ids("skill.dervish.wind", "skill.dervish.wind-2", "skill.dervish.wind-3"))
                run.TakeNode(id);
            var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { at } };
            run.Tick(world);
            world.AddEnemy() = new EnemySense { Id = 1, Position = at, HasLineOfSight = true };
            run.MovementSkill();
            world.Dt = 0.03125f;
            for (int i = 0; i < 17; i++)
            {
                scope.Resolve<IntentBuffer>().Clear();
                run.Tick(world);
            }
            Assert.That(run.State.PlayerGrantedShield, Is.Positive);
            Assert.That(run.State.WindBarrierRemaining, Is.Positive);
            Assert.That(run.State.PlayerShield, Is.Zero);
            Assert.That(run.State.InFlightCrescents.IsEmpty, Is.False);
            using var writer = new SaveWriter(disk, scope.Resolve<DomainEventHub>(), new SavedRun());
            scope.Resolve<RunRecorder>().Take(run.State, 2);
            run.End();
        }
        var saved = disk.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(saved.Version, Is.EqualTo(8));
        Assert.That(saved.StageIndex, Is.EqualTo(2));
        Assert.That(saved.PlayerShield, Is.Zero);
        Assert.That(saved.PlayerHp, Is.EqualTo(73.5f));
        Assert.That(saved.Xp, Is.EqualTo(1.25f));
        using var resumed = ResumeScope(_boot, saved);
        var restored = resumed.Resolve<RunSession>();
        Start(restored, saved);
        Assert.That(restored.State.TakenNodeCount, Is.EqualTo(3));
        Assert.That(restored.State.Level, Is.EqualTo(10));
        Assert.That(restored.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(restored.State.IsPathChoiceOpen, Is.False);
        Assert.That(restored.State.PlayerHp, Is.EqualTo(saved.PlayerHp));
        Assert.That(restored.State.Xp, Is.EqualTo(saved.Xp));
        Assert.That(restored.State.PlayerGrantedShield, Is.Zero);
        Assert.That(restored.State.WindBarrierRemaining, Is.Zero);
        Assert.That(restored.State.PlayerShield, Is.EqualTo(saved.PlayerShield));
        Assert.That(restored.State.IsGliding || restored.State.HasGlideProtection, Is.False);
        Assert.That(restored.State.InFlightCrescents.IsEmpty, Is.True);
        restored.End();
    }

    [Test]
    public void InterimV8DropsStaleManualSlotsAndKeepsTheLearnedActive()
    {
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        slots[0] = new ContentId("skill.beastmaster.pounce");
        slots[1] = _wind;
        var initial = Snapshot(_hero, 2, 0, new[] { _wind }, slots);
        using var scope = ResumeScope(_boot, initial);
        var run = scope.Resolve<RunSession>();
        Start(run, initial);
        Assert.That(run.State.OwnedActiveCount, Is.EqualTo(1));
        Assert.That(run.State.ManualSlotAt(0), Is.EqualTo(default(ContentId)));
        Assert.That(run.State.ManualSlotAt(1), Is.EqualTo(_wind));
        run.End();
    }

    private static RunSnapshot Opening(ContentId hero, int level, int stage) =>
        new(RunSnapshot.CurrentVersion, new ContentId("mode.jungle"), hero, 7, stage,
            new SeededRandom(7).Capture(), float.MaxValue, 0f, 0f, DateTimeOffset.UnixEpoch,
            level, 0f, level - 1, Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots],
            default, Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());

    // Fixed seed and empty loadout. Keep the same opening geometry for every build.
    // The director supplies Apex. A ten-frog plan isolates the group from later waves.
    [Test]
    public void MatchedOpenings([Values(1, 10)] int level, [Values(false, true)] bool boss)
    {
        foreach (string hero in new[] { "character.ranger", "character.beastmaster", "character.dervish" })
        {
            foreach (bool moving in new[] { false, true })
            {
                Measure(new ContentId(hero), level, boss, moving, "Auto");
                if (level == 10)
                {
                    Measure(new ContentId(hero), level, boss, moving, "Manual");
                    Measure(new ContentId(hero), level, boss, moving, "Held");
                }
            }
        }
    }

    private void Measure(ContentId hero, int level, bool boss, bool moving, string mode)
    {
        const float dt = 0.02f;
        int count = boss ? 1 : 10;
        var initial = Opening(hero, level, boss ? 30 : 26);
        using var scope = ResumeScope(_boot, initial);
        var run = scope.Resolve<RunSession>();
        var hub = scope.Resolve<DomainEventHub>();
        var intents = scope.Resolve<IntentBuffer>();
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime };
        var staging = Vector3.UnitZ * 12f;
        var spawns = new List<int>();
        var released = new HashSet<int>();
        var landed = new HashSet<int>();
        var retargeted = new HashSet<int>();
        int peakWaves = 0;
        int kills = 0, casts = 0, flow = 0, swaps = 0, tranceFrames = 0;
        float total = 0f, basic = 0f, twin = 0f, wind = 0f, finale = 0f, taken = 0f;
        float firstTrance = -1f;
        bool switched = false;
        hub.Subscribe<EnemySpawned>(e => spawns.Add(e.Id));
        hub.Subscribe<EnemyDied>(_ => kills++);
        hub.Subscribe<EnemyDamaged>(e =>
        {
            total += e.Amount;
            if (hero.Value == "character.ranger")
                basic += e.Amount;
        });
        hub.Subscribe<PlayerDamaged>(e => taken += e.ToHp);
        hub.Subscribe<SkillCast>(_ => casts++);
        hub.Subscribe<FlowGained>(_ => flow++);
        hub.Subscribe<TranceStarted>(_ =>
        {
            if (firstTrance < 0f)
                firstTrance = run.State.Time - initial.RunTime - StageFlow.ArrivalTime;
        });
        hub.Subscribe<PetSpawned>(e => world.AddPet() = Sense(e.Id, e.Position));
        hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source is CrescentSource.Basic or CrescentSource.Trance)
            {
                released.Add(e.Wave.ReleaseId);
                if (switched)
                {
                    retargeted.Add(e.Wave.ReleaseId);
                    switched = false;
                }
            }
        });
        hub.Subscribe<CrescentHit>(e =>
        {
            if (e.Source is CrescentSource.Basic or CrescentSource.Trance)
            {
                landed.Add(e.ReleaseId);
                if (e.Source == CrescentSource.Basic)
                    basic += e.Damage.Applied;
                else
                    twin += e.Damage.Applied;
            }
            else
                wind += e.Damage.Applied;
        });
        hub.Subscribe<GrandFinaleHit>(e => finale += e.Damage.Applied);
        hub.Subscribe<AxeThrown>(e => released.Add(e.Id));
        hub.Subscribe<AxeHit>(e =>
        {
            landed.Add(e.Id);
            basic += e.Amount;
        });
        hub.Subscribe<ProjectileFired>(e =>
        {
            if (hero.Value == "character.ranger" && e.SourceId == 0 && !e.IsVolley)
                released.Add(e.Id);
        });
        hub.Subscribe<ProjectileImpacted>(e =>
        {
            if (hero.Value == "character.ranger" && e.Hit && released.Contains(e.Id))
                landed.Add(e.Id);
        });

        if (boss)
            world.SpawnPoints = new[] { staging };
        var plan = boss ? SpawnPlan.Empty : new SpawnPlan(Enumerable.Repeat(
            new SpawnPlan.Entry(new ContentId("enemy.frog"), staging), count).ToArray());
        Start(run, initial, plan);
        var state = run.State;
        if (level == 10)
        {
            Assert.That(_boot.Resolve<ContentCatalog>().TryGetTreeFor(hero, out var tree), Is.True);
            foreach (var branch in tree.Branches)
                for (int rank = 1; rank <= branch.TierCount; rank++)
                    run.TakeNode(branch.Tier(rank)[0]);
            Assert.That(state.TakenNodeCount, Is.EqualTo(9));
            if (mode != "Auto")
                for (int i = 0; i < state.OwnedActiveCount; i++)
                    run.SetAutoCast(state.SkillIdAt(i), false);
        }
        run.Tick(world);
        world.Dt = dt;
        if (boss)
            run.Tick(world);
        Assert.That(spawns.Count, Is.EqualTo(count));
        for (int i = 0; i < count; i++)
        {
            var position = boss ? Vector3.UnitZ * 6f : new Vector3((i % 5 - 2) * 0.85f, 0, 5f + i / 5);
            world.AddEnemy() = Sense(spawns[i], position);
        }
        int frame = 0;
        for (; frame < 600 && run.IsRunning && kills < count; frame++)
        {
            intents.Clear();
            if (moving)
            {
                world.MoveInput = (frame + 15) / 30 % 2 == 0 ? Vector2.UnitX : -Vector2.UnitX;
                world.PlayerVelocity = state.PlayerVelocity;
                world.PlayerPosition += world.PlayerVelocity * dt;
            }
            if (!boss && frame % 50 == 10)
            {
                int index = frame / 50 % 2 == 0 ? 0 : 4;
                if (state.IsEnemyAlive(world.Enemies[index].Id))
                {
                    run.FocusTarget(world.Enemies[index].Position);
                    switched = true;
                    swaps++;
                }
            }
            if (mode == "Manual")
                for (int i = 0; i < state.OwnedActiveCount; i++)
                    if (state.IsSkillReady(i))
                        run.CastSkillNow(state.SkillIdAt(i));
            run.Tick(world);
            peakWaves = Math.Max(peakWaves, state.InFlightCrescents.Length);
            if (state.TranceRemaining > 0)
                tranceFrames++;
            foreach (var move in intents.PetMoves)
                for (int i = 0; i < world.PetCount; i++)
                    if (world.Pets[i].Id == move.Id)
                        world.Pets[i].Position += move.Velocity * dt;
            foreach (var leap in intents.PetLeaps)
                for (int i = 0; i < world.PetCount; i++)
                    if (world.Pets[i].Id == leap.PetId)
                        world.Pets[i].Position = leap.To;
        }
        var output = new[]
        {
            $"L{level}", boss ? "Apex" : "Frogs", hero.Value, moving ? "moving" : "still", mode,
            $"seconds={frame * dt:F2}", $"kills={kills}", $"taken={taken:F2}", $"dealt={total:F2}",
            $"basic={basic:F2}", $"trance={twin:F2}", $"crosswind={wind:F2}", $"finale={finale:F2}",
            $"other={total - basic - twin - wind - finale:F2}", $"shots={landed.Count}/{released.Count}",
            $"flow={flow}", $"firstTrance={firstTrance:F2}", $"uptime={100f * tranceFrames / frame:F1}",
            $"switches={swaps}", $"missesAfterSwitch={retargeted.Except(landed).Count()}/{retargeted.Count}",
            $"casts={casts}", $"peakWaves={peakWaves}"
        };
        TestContext.WriteLine(string.Join(" ", output));
        if (hero == _hero)
        {
            Assert.That(landed, Is.Not.Empty);
            Assert.That(total, Is.EqualTo(basic + twin + wind + finale).Within(0.01f));
            Assert.That(wind > 0f, Is.EqualTo(level == 10 && mode != "Held"));
        }
        if (run.IsRunning)
            run.End();

        static EnemySense Sense(int id, Vector3 position) =>
            new() { Id = id, Position = position, HasLineOfSight = true };
    }

    [Test]
    public void OpeningBasicAgainstAnUnscaledFrog()
    {
        var catalog = _boot.Resolve<ContentCatalog>();
        var hp = catalog.Enemy(new ContentId("enemy.frog")).MaxHp;
        var damage = catalog.Character(_hero).Weapon.Damage;
        Assert.That(Math.Ceiling(hp / damage), Is.InRange(3d, 5d));
    }

    [TestCase(1)]
    [TestCase(10)]
    public void ApexGlideRehearsal(int level)
    {
        const float dt = 0.02f;
        var initial = Opening(_hero, level, 30);
        using var scope = ResumeScope(_boot, initial);
        var run = scope.Resolve<RunSession>();
        var hub = scope.Resolve<DomainEventHub>();
        var intents = scope.Resolve<IntentBuffer>();
        Vector3 start = Vector3.UnitZ * 12f;
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { start } };
        int boss = 0, attempts = 0, escapes = 0, glides = 0;
        float hit = 0, dealt = 0, until = 0, previous = 0;
        bool requested = false;
        hub.Subscribe<EnemySpawned>(e =>
        {
            if (e.SpecId.Value == "enemy.apex")
                boss = e.Id;
            world.AddEnemy() = new EnemySense { Id = e.Id, Position = e.Position, HasLineOfSight = true };
        });
        hub.Subscribe<WindGlideStarted>(_ => glides++);
        hub.Subscribe<PlayerDamaged>(e => hit += e.ToHp + e.ToShield);
        hub.Subscribe<EnemyDamaged>(e => dealt += e.Amount);
        hub.Subscribe<EnemyTelegraph>(e =>
        {
            if (e.Id == boss && until == 0 && run.State.MovementSkillReadyCharges > 0)
            {
                requested = true;
                previous = hit;
                until = run.State.Time + e.Duration + 0.25f;
            }
        });
        Start(run, initial);
        if (level == 10)
        {
            _boot.Resolve<ContentCatalog>().TryGetTreeFor(_hero, out var tree);
            foreach (var branch in tree.Branches)
                for (int i = 1; i <= 3; i++)
                    run.TakeNode(branch.Tier(i)[0]);
        }
        run.Tick(world);
        world.Dt = dt;
        run.Tick(world);
        Assert.That(boss, Is.Positive);
        int frame = 0;
        for (; frame < 9000 && run.IsRunning; frame++)
        {
            if (requested)
            {
                var away = world.PlayerPosition - world.Enemies[0].Position;
                world.MoveInput = away.LengthSquared() < 0.001f ? Vector2.UnitX :
                    Vector2.Normalize(new Vector2(away.Z, -away.X));
                run.MovementSkill();
                requested = false;
            }
            intents.Clear();
            run.Tick(world);
            if (intents.HasPlayerMove)
            {
                world.PlayerVelocity = intents.PlayerMove.Velocity;
                world.PlayerPosition += world.PlayerVelocity * dt;
            }
            foreach (var move in intents.EnemyMoves)
                for (int i = 0; i < world.EnemyCount; i++)
                    if (world.Enemies[i].Id == move.Id)
                        world.Enemies[i].Position += move.Velocity * dt;
            if (run.IsRunning)
                foreach (var lane in intents.LaneProbes)
                    run.ReportLaneStop(lane.EnemyId, false, lane.Reach);
            if (until > 0 && (run.State.Time >= until || !run.IsRunning))
            {
                attempts++;
                if (hit == previous)
                    escapes++;
                until = 0;
                world.MoveInput = default;
            }
        }
        TestContext.WriteLine($"L{level} Apex seconds={frame * dt:F2} HP={run.State.PlayerHp:F2} " +
            $"damage={dealt:F2} taken={hit:F2} glides={glides} cleanWindows={escapes}/{attempts}");
        Assert.That(glides, Is.Positive);
        Assert.That(escapes, Is.Positive);
        Assert.That(escapes, Is.EqualTo(attempts), "A protected opening took damage.");
        Assert.That(attempts, Is.EqualTo(level == 1 ? 65 : 38), "D13 seed-7 Glide windows");
        Assert.That(dealt, Is.Positive);
        if (run.IsRunning)
            run.End();
    }

    [TestCase("skill.dervish.crosswind-2")]
    [TestCase("skill.dervish.flow-3")]
    [TestCase("skill.dervish.wind-3")]
    public void RejectsRankWithoutItsParent(string orphan)
    {
        var initial = Snapshot(_hero, 2, 0, Ids(orphan));
        using var scope = ResumeScope(_boot, initial);
        Assert.Throws<ArgumentException>(() => Start(scope.Resolve<RunSession>(), initial));
    }
}
