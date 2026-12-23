using System;
using System.Collections.Generic;
using System.IO;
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
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Tests.Game.Authoring;
using VContainer;
using static Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests;
using static Soulvail.Tests.Game.Authoring.DervishTreeTests;

namespace Soulvail.Tests.Game.Composition;

public sealed class BladedancerResumeTests
{
    private IObjectResolver _boot;
    private string _directory;
    private PathSpec _path;
    private SkillTreeSpec _base;

    [SetUp]
    public void SetUp()
    {
        _directory = TemporaryDirectory();
        _boot = PackleaderPathTests.Boot();
        var catalog = _boot.Resolve<ContentCatalog>();
        _path = catalog.Path(new ContentId("path.bladedancer"));
        Assert.That(catalog.TryGetTreeFor(_path.CharacterId, out _base), Is.True);
    }

    [TearDown]
    public void TearDown()
    {
        _boot.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    [TestCase(1, false)]
    [TestCase(1, true)]
    [TestCase(14, false)]
    [TestCase(21, true)]
    [TestCase(29, false)]
    [TestCase(29, true)]
    public void PurchasesAndCombatMatchThroughThreeDiskRestarts(int count, bool reverse)
    {
        var branches = _path.Skills.Select(s => s.Ranks).Concat(_base.Branches);
        if (reverse)
            branches = branches.Reverse();
        var ordered = branches.SelectMany(b => Enumerable.Range(1, b.TierCount)
            .Select(rank => (rank, id: b.Tier(rank).Single())));
        // Exercise both an isolated passive and an isolated active at the first gate.
        var order = count == 1 ? new[] { _path.Skills[reverse ? 1 : 0].Ranks.Tier(1).Single() }
            : (reverse ? ordered.OrderBy(p => p.rank) : ordered).Take(count).Select(p => p.id).ToArray();
        int level = count == 1 ? 11 : 30;
        var checkpoint = Snapshot(_path.CharacterId, level, level - 1, xp: level == 11 ? 1.25f : 0f);
        var target = Vector3.UnitZ * 2.5f;
        var plan = new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.bullfrog"), target) });
        (PlayerStat, float, int)[] baseline = null;
        (ContentId, bool, float)[] learned = null;
        ContentId[] slots = null;
        List<object> trace = null;
        for (int cycle = 0; cycle <= 3; cycle++)
        {
            using var scope = ResumeScope(_boot, checkpoint);
            var run = scope.Resolve<RunSession>();
            var hub = scope.Resolve<DomainEventHub>();
            int starts = 0, choices = 0;
            using var choice = hub.Subscribe<PathChosen>(_ => choices++);
            using var started = hub.Subscribe<RunStarted>(_ =>
            {
                starts++;
                if (cycle == 0)
                    return;
                Assert.That(run.State.PathId, Is.EqualTo(_path.Id));
                Assert.That(run.State.TakenNodeIds, Is.EqualTo(order));
                Assert.That(Actives(run.State), Is.EqualTo(learned));
                Assert.That(run.State.ManualSkillIds, Is.EqualTo(slots));
            });
            Assert.That(scope.Resolve<IRandom>().Capture(), Is.EqualTo(checkpoint.Random));
            Start(run, checkpoint, plan);
            var state = run.State;
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(choices, Is.Zero);
            if (cycle == 0)
            {
                run.ChoosePath(_path.Id);
                foreach (var id in order)
                    run.TakeNode(id);
                for (int i = state.OwnedActiveCount - 1; i >= 0; i--)
                    if (reverse || i % 2 == 0)
                        run.SetAutoCast(state.SkillIdAt(i), false);
                baseline = Stats(state);
                learned = Actives(state);
                slots = state.ManualSkillIds.ToArray();
                Assert.That(choices, Is.EqualTo(1));
                TestContext.WriteLine(string.Join(", ", baseline));
                TestContext.WriteLine(string.Join(", ", learned));
            }
            Assert.That(state.SkillPoints, Is.EqualTo(level - 1 - count));
            Assert.That(state.Xp, Is.EqualTo(checkpoint.Xp));
            Assert.That(state.Time, Is.EqualTo(checkpoint.RunTime));
            Assert.That(state.PlayerHp, Is.EqualTo(73.5f));
            Assert.That(state.PlayerShield, Is.EqualTo(checkpoint.PlayerShield));
            Assert.That(Stats(state), Is.EqualTo(baseline));
            Assert.That(order.All(id => !state.IsNodeAvailable(id)), Is.True);

            // Freeze the same opening before combat each time. The campaign fixture exercises
            // the actual 25 → 26 boundary. Never seed the next scope from the in-memory mirror.
            checkpoint = Record(scope, state);
            Assert.That(checkpoint.TakenNodeIds, Is.EqualTo(order));
            Assert.That(checkpoint.ManualSkillIds, Is.EqualTo(slots));
            var actual = Fight(scope, run, target);
            trace ??= actual;
            Assert.That(actual, Is.EqualTo(trace), $"restart {cycle}");
            run.End();
        }
    }

    private RunSnapshot Record(IObjectResolver scope, RunState state)
    {
        var mirror = new SavedRun();
        using var writer = new SaveWriter(new LocalJsonSaveStore(_directory), scope.Resolve<DomainEventHub>(), mirror);
        scope.Resolve<RunRecorder>().Take(state, state.StageIndex);
        Assert.That(writer.IsWriting, Is.False);
        var saved = new LocalJsonSaveStore(_directory).LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(saved.Version, Is.EqualTo(8));
        Assert.That(saved.WrittenAt, Is.EqualTo(mirror.Value.WrittenAt));
        Assert.That(saved.Random, Is.EqualTo(mirror.Value.Random));
        Assert.That(saved.Economy, Is.EqualTo(mirror.Value.Economy));
        Assert.That(saved.PendingLevelUps, Is.EqualTo(state.SkillPoints));
        return saved;
    }

    private static (ContentId, bool, float)[] Actives(RunState state) =>
        Enumerable.Range(0, state.OwnedActiveCount).Select(i =>
            (state.SkillIdAt(i), state.IsAutoCast(state.SkillIdAt(i)), state.SkillCooldownSeconds(i))).ToArray();

    private static (PlayerStat, float, int)[] Stats(RunState state)
    {
        var stats = new PlayerStats(Live<PlayerCombat>(state, "Combat"), Live<PlayerMotor>(state, "Motor"),
            Live<LevelTracker>(state, "Progression"));
        return new[]
        {
            PlayerStat.MaxHp, PlayerStat.WeaponDamage, PlayerStat.FireRate, PlayerStat.MoveSpeed,
            PlayerStat.MovementSkillCooldown, PlayerStat.WeaponRange, PlayerStat.FlowThreshold,
            PlayerStat.TranceShots, PlayerStat.GrandFinaleDamage, PlayerStat.GrandFinaleRadius,
            PlayerStat.GrandFinalePush, PlayerStat.WindBarrierFraction, PlayerStat.WindBarrierSeconds,
            PlayerStat.BladeDamage, PlayerStat.BladeExtraHits, PlayerStat.BladeWidth, PlayerStat.BladeReach,
            PlayerStat.RazorDamage, PlayerStat.RazorSides, PlayerStat.RazorHits,
            PlayerStat.PerfectRhythmLimit, PlayerStat.PerfectRhythmSpeed, PlayerStat.PerfectRhythmBonus
        }.Select(id => (id, stats.Resolve(id).Value, stats.Resolve(id).ModifierCount)).ToArray();
    }

    private static List<object> Fight(IObjectResolver scope, RunSession run, Vector3 target)
    {
        var state = run.State;
        var hub = scope.Resolve<DomainEventHub>();
        var intents = scope.Resolve<IntentBuffer>();
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { target } };
        run.Tick(world);
        var enemy = Live<EnemySystem>(state, "Enemies").Registry.Alive[0];
        enemy.Health.MaxHp.Base = 100000;
        enemy.Health.Heal(100000);
        world.AddEnemy() = new EnemySense { Id = enemy.Id, Position = target, HasLineOfSight = true };
        world.MoveInput = Vector2.UnitX;
        world.Dt = 0.02f;
        var trace = new List<object>();
        using var wave = hub.Subscribe<CrescentReleased>(e => trace.Add(e.Wave));
        using var hit = hub.Subscribe<EnemyDamaged>(e => trace.Add(e.Amount));
        using var cast = hub.Subscribe<SkillCast>(e => trace.Add((e.SkillId, e.WasAuto)));
        using var cuts = hub.Subscribe<BladeCut>(e => trace.Add((e.Index, e.Finisher, e.Damage.Applied)));
        for (int tick = 0; tick < 360; tick++)
        {
            intents.Clear();
            if (tick % 35 == 5 && tick / 35 < state.ManualSlotCount)
                run.CastSkill(tick / 35);
            run.Tick(world);
            trace.Add((state.FlowPoints, state.TranceRemaining, state.PerfectRhythmStacks, state.Orbit));
        }
        var waves = trace.OfType<CrescentWave>().ToArray();
        Assert.That(waves.Any(w => w.Source == CrescentSource.Basic), Is.True);
        Assert.That(trace.OfType<float>().Sum(), Is.Positive);
        if (state.TakenNodeCount == 29 && state.ManualSlotCount == 4)
        {
            Assert.That(waves.Count(w => w.Source == CrescentSource.Fan), Is.EqualTo(14));
            Assert.That(waves.Any(w => w.Source == CrescentSource.Razor), Is.True);
            Assert.That(trace.OfType<(int, bool, float)>().Any(c => c.Item2), Is.True);
            Assert.That(trace.OfType<(ContentId, bool)>().Count(), Is.EqualTo(4));
            TestContext.WriteLine($"{waves.Length} waves, {trace.OfType<float>().Sum()} damage");
        }
        return trace;
    }

    [Test]
    public void MidCombatSnapshotsKeepUpgradesButNoPendingWork()
    {
        var order = _path.Skills.Select(s => s.Ranks).Concat(_base.Branches)
            .SelectMany(b => Enumerable.Range(1, b.TierCount).Select(rank => b.Tier(rank).Single())).ToArray();
        var initial = Snapshot(_path.CharacterId, 30, 0, order);
        using var scope = ResumeScope(_boot, initial);
        var run = scope.Resolve<RunSession>();
        var target = Vector3.UnitZ * 2.5f;
        Start(run, initial, new SpawnPlan(new[] { new SpawnPlan.Entry(new ContentId("enemy.bullfrog"), target) }));
        var state = run.State;
        var clean = Stats(state);
        for (int i = 0; i < state.OwnedActiveCount; ++i)
            run.SetAutoCast(state.SkillIdAt(i), false);
        var world = new WorldSnapshot(64) { Dt = StageFlow.ArrivalTime, SpawnPoints = new[] { target } };
        run.Tick(world);
        var enemy = Live<EnemySystem>(state, "Enemies").Registry.Alive[0];
        enemy.Health.MaxHp.Base = 100000;
        enemy.Health.Heal(100000);
        world.AddEnemy() = new EnemySense { Id = enemy.Id, Position = target, HasLineOfSight = true };
        world.Dt = 0.02f;
        var intents = scope.Resolve<IntentBuffer>();
        void Step()
        {
            intents.Clear();
            run.Tick(world);
        }

        for (int i = 0; i < 300 && state.TranceRemaining == 0; i++)
            Step();
        Assert.That(state.PerfectRhythmStacks, Is.Positive);
        Assert.That(state.TranceRemaining, Is.Positive);
        Assert.That(state.InFlightCrescents.IsEmpty, Is.False);
        run.MovementSkill();
        Step();
        Assert.That(state.HasGlideProtection, Is.True);
        CheckColdStart();
        for (int i = 0; i < 30; i++)
            Step();
        run.CastSkill(1);
        for (int i = 0; i < 25; i++)
            Step();
        Assert.That(state.Orbit.Count, Is.EqualTo(5));
        run.CastSkill(2);
        Assert.That(state.IsSkillReady(2), Is.False);
        CheckColdStart();
        int cuts = 0;
        using var cut = scope.Resolve<DomainEventHub>().Subscribe<BladeCut>(_ => cuts++);
        for (int i = 0; i < 30 && cuts == 0; i++)
            Step();
        Assert.That(cuts, Is.InRange(1, 11));
        Assert.That(state.PlayerGrantedShield, Is.Positive);
        Assert.That(state.PlayerShield, Is.Zero);
        Assert.That(Live<PlayerCombat>(state, "Combat").ApplyPoison(0.01f, 4f, 2), Is.True);
        CheckColdStart();
        run.End();

        void CheckColdStart()
        {
            var saved = Record(scope, state);
            Assert.That(saved.PlayerShield, Is.Zero);
            using var next = ResumeScope(_boot, saved);
            var replay = next.Resolve<RunSession>();
            Start(replay, saved);
            var restored = replay.State;
            Assert.That(Stats(restored), Is.EqualTo(clean));
            Assert.That(restored.ManualSlotCount, Is.EqualTo(4));
            Assert.That(restored.StatusCount, Is.Zero);
            Assert.That(restored.PlayerPoisonStacks, Is.Zero);
            Assert.That(restored.PlayerGrantedShield, Is.Zero);
            Assert.That(restored.WindBarrierRemaining, Is.Zero);
            Assert.That(restored.IsGliding || restored.HasGlideProtection, Is.False);
            Assert.That(restored.PerfectRhythmStacks, Is.Zero);
            Assert.That(restored.FlowPoints + restored.TranceRemaining, Is.Zero);
            Assert.That(restored.Orbit.Count, Is.Zero);
            Assert.That(restored.InFlightCrescents.IsEmpty && restored.InFlightFinales.IsEmpty, Is.True);
            Assert.That(Live<PlayerCombat>(restored, "Combat").Weapon.IsSwinging, Is.False);
            Assert.That(Enumerable.Range(0, 4).All(restored.IsSkillReady), Is.True);
            int unexpected = 0;
            var hub = next.Resolve<DomainEventHub>();
            using var cut = hub.Subscribe<BladeCut>(_ => unexpected++);
            using var cast = hub.Subscribe<BladeCastEnded>(_ => unexpected++);
            using var fired = hub.Subscribe<CrescentReleased>(_ => unexpected++);
            var empty = new WorldSnapshot(64) { Dt = 0.02f };
            for (int i = 0; i < 90; i++)
                replay.Tick(empty);
            Assert.That(unexpected, Is.Zero);
            replay.End();
        }
    }

    [TestCase("path.ranger.marksman")]
    [TestCase("path.ranger.skirmisher")]
    [TestCase("path.ranger.echo-archer")]
    [TestCase("path.packleader")]
    [TestCase("path.axe-master")]
    [TestCase("path.soul-bond")]
    public void OtherHeroesStillDeriveTheirOwnPath(string id)
    {
        var path = _boot.Resolve<ContentCatalog>().Path(new ContentId(id));
        var order = path.Skills.Select(s => s.Ranks.Tier(1).Single()).ToArray();
        var previous = Snapshot(path.CharacterId, 30, 29 - order.Length, order);
        var disk = new LocalJsonSaveStore(_directory);
        disk.SaveRun(previous).GetAwaiter().GetResult();
        var saved = disk.LoadRun().GetAwaiter().GetResult().Value;
        using var scope = ResumeScope(_boot, saved);
        var run = scope.Resolve<RunSession>();
        Start(run, saved);
        Assert.That(run.State.CharacterId, Is.EqualTo(path.CharacterId));
        Assert.That(run.State.PathId, Is.EqualTo(path.Id));
        Assert.That(run.State.TakenNodeIds, Is.EqualTo(order));
        Assert.That(run.State.PathCandidates, Has.No.Member(_path.Id));
        Assert.That(run.State.OwnedActiveCount, Is.Positive);
        run.End();
    }

    [Test]
    public void InvalidRankCannotPublishRunStarted([Values(10, 30)] int level)
    {
        var rank = _path.Skills[0].Ranks.Tier(level == 10 ? 1 : 2).Single();
        var disk = new LocalJsonSaveStore(_directory);
        disk.SaveRun(Snapshot(_path.CharacterId, level, level - 2, new[] { rank })).GetAwaiter().GetResult();
        var invalid = disk.LoadRun().GetAwaiter().GetResult().Value;
        using var scope = ResumeScope(_boot, invalid);
        int starts = 0;
        using var started = scope.Resolve<DomainEventHub>().Subscribe<RunStarted>(_ => starts++);
        Assert.Throws<ArgumentException>(() => Start(scope.Resolve<RunSession>(), invalid));
        Assert.That(starts, Is.Zero);
    }

    [Test]
    public void StaleSlotsLeaveHolesAndUnlistedActivesRemainAuto([Values(false, true)] bool missing)
    {
        var fan = _path.Skills[1].Ranks.Tier(1).Single();
        var orbit = _path.Skills[3].Ranks.Tier(1).Single();
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        slots[0] = _path.Skills[5].Ranks.Tier(1).Single();
        slots[2] = new ContentId("skill.removed");
        slots[5] = orbit;
        var disk = new LocalJsonSaveStore(_directory);
        disk.SaveRun(Snapshot(_path.CharacterId, 14, 11, new[] { fan, orbit }, slots)).GetAwaiter().GetResult();
        if (missing)
        {
            string file = Path.Combine(_directory, LocalJsonSaveStore.RunFileName);
            string json = File.ReadAllText(file);
            int start = json.IndexOf("\"manualSkillIds\":", StringComparison.Ordinal);
            int end = json.IndexOf("],", start, StringComparison.Ordinal);
            File.WriteAllText(file, json.Remove(start, end + 2 - start));
        }
        var initial = disk.LoadRun().GetAwaiter().GetResult().Value;
        using var scope = ResumeScope(_boot, initial);
        var run = scope.Resolve<RunSession>();
        Start(run, initial);
        Assert.That(run.State.ManualSlotCount, Is.EqualTo(missing ? 0 : 1));
        Assert.That(run.State.ManualSlotAt(5), Is.EqualTo(missing ? default : orbit));
        Assert.That(run.State.IsAutoCast(fan), Is.True);
        Assert.That(run.State.IsAutoCast(orbit), Is.EqualTo(missing));
        run.End();
    }
}
