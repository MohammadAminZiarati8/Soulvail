using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    // Find a legal script first, then reach it through the real director and recorder.
    private ArenaSnapshot Reach(int wave, ArenaObjective card, Func<ArenaPlan, bool> filter = null,
        Action observe = null)
    {
        using var hub = new DomainEventHub();
        var plan = new ArenaWavePlan();
        for (int seed = 0; seed < 1000; seed++)
        {
            var composer = new ArenaComposer(_catalog, new SeededRandom(seed), hub);
            for (int i = 0; i < wave; i++)
                composer.TryNext(plan);
            if (plan.Objective != card || filter != null && !filter(plan.Freeze()))
                continue;
            var opening = First(new ContentId("character.ranger"), seed);
            Start(seed, opening: opening);
            observe?.Invoke();
            for (int i = 0; i < 20000; i++)
            {
                if (_run.OpeningRecorder.NeedsCapture)
                {
                    opening = Accept();
                    if (opening.Phase == ArenaPhase.Opening && State.ArenaWave == wave)
                    {
                        Assert.AreEqual(card, State.ArenaObjective);
                        Assert.AreEqual(plan.Freeze().Arrivals, opening.Plan.Arrivals);
                        var marks = opening.Plan.Arrivals.Where(a => a.Role == ArenaRole.Marked).Select(a => a.Ordinal);
                        TestContext.WriteLine($"seed={seed} W{wave} {card} arrivals={plan.Count} marks=[{string.Join(",", marks)}]");
                        return opening;
                    }
                }
                _combat.Health.Heal(100);
                foreach (var actor in _enemies.Registry.Alive)
                    if (actor.IsAlive)
                        Pierce(actor.Id);
                Step();
            }
            Assert.Fail($"Failed to reach {seed}/{wave}");
        }
        throw new AssertionException("No legal seed found");
    }

    private void Pierce(int id) => _enemies.ApplyGuardPiercingDamage(id, 10000, State.Time, _combat);

    [TestCase(ArenaObjective.Hunt, false)]
    [TestCase(ArenaObjective.Hunt, true)]
    [TestCase(ArenaObjective.Survival, false)]
    [TestCase(ArenaObjective.Survival, true)]
    public void ObjectiveTransition(ArenaObjective objective, bool lethal)
    {
        var opening = Reach(11, objective);
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        if (objective == ArenaObjective.Hunt)
        {
            Until(() => State.ArenaHuntTarget(1) > 0 && _enemies.LivingCount() > 2);
            Pierce(State.ArenaHuntTarget(0));
            Pierce(State.ArenaHuntTarget(1));
        }
        else
        {
            Until(() => State.ArenaReleased > 0);
            _blocked = true;
            while (State.ArenaSurvivalRemaining > _world.Dt)
            {
                _combat.Health.Heal(100);
                Step();
            }
            Assert.AreEqual(_world.Dt, State.ArenaSurvivalRemaining);
        }
        _combat.Health.Heal(100);
        if (lethal)
            LethalShot();
        int living = _enemies.LivingCount();
        Assert.Positive(living);
        int samples = 0, retired = 0, clears = 0;
        float xp = 0;
        _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        _hub.Subscribe<ArenaSurvivorLeaving>(e =>
        {
            Assert.Zero(retired);
            Assert.IsTrue(_enemies.Registry.TryGet(e.Id, out var actor) && actor.IsAlive);
            samples++;
        });
        _hub.Subscribe<ArenaWorldRetired>(_ =>
        {
            Assert.Zero(_enemies.Registry.AliveCount);
            Assert.Zero(State.ArenaWarnings);
            retired++;
        });
        _hub.Subscribe<ArenaWaveCleared>(e =>
        {
            Assert.AreEqual(1, retired);
            Assert.AreEqual((11, objective), (e.Wave, e.Objective));
            clears++;
        });
        var before = State.ArenaTotals;
        float combat = State.ArenaCombatSeconds, time = State.Time;
        Step();
        var after = State.ArenaTotals;
        Assert.AreEqual(lethal ? 0 : living, samples);
        Assert.AreEqual(1, retired);
        Assert.AreEqual(lethal ? 0 : 1, clears);
        Assert.AreEqual(lethal ? ArenaOutcome.Death : ArenaOutcome.None, State.ArenaOutcome);
        Assert.AreEqual(before.Kills + (objective == ArenaObjective.Hunt ? 2 : 0), after.Kills);
        Assert.AreEqual(before.BaseDue + (lethal ? 0 : ArenaRewards.Clear(11)), after.BaseDue);
        Assert.AreEqual(lethal ? 10 : 11, after.Cleared);
        Assert.AreEqual(lethal ? 0 : 1237, xp);
        Assert.AreEqual(lethal ? 0 : ArenaRules.OrdinaryRestSeconds, State.ArenaRestRemaining);
        Assert.AreEqual(lethal ? 0 : 12, State.ArenaPreviewWave);
        Assert.Zero(State.ArenaBossRecovery);
        Assert.AreEqual(_world.Dt, after.Elapsed - before.Elapsed, .0001f);
        Assert.AreEqual(_world.Dt, State.Time - time, .0001f);
        Assert.AreEqual(_world.Dt, State.ArenaCombatSeconds - combat, .0001f);
        TestContext.WriteLine($"seed={opening.Seed} {objective} lethal={lethal} samples={samples} " +
            $"elapsed={after.Elapsed:F3} combat={State.ArenaCombatSeconds:F3} simulated={State.Time:F3} " +
            $"kills={after.Kills} xp={xp} due={after.BaseDue} hp={State.PlayerHp} rest={State.ArenaRestRemaining}");
    }

    private void LethalShot() => Read<ProjectileSystem>("Projectiles").Fire(new Projectile(
        new ContentId("shot.test"), 0, _world.PlayerPosition + Vector3.UnitX, _world.PlayerPosition,
        1000, .5f, 900, ShotSide.AtPlayer), State.Time);

    [TestCase(ArenaObjective.Normal)]
    [TestCase(ArenaObjective.Horde)]
    [TestCase(ArenaObjective.Elite)]
    [TestCase(ArenaObjective.Ambush)]
    [TestCase(ArenaObjective.Hazard)]
    public void FullClearWaitsForRepairedLastOrdinal(ArenaObjective card)
    {
        // Horde draws cheap fillers. For the other cards hold the last finite child alive.
        var opening = Reach(11, card, p => card == ArenaObjective.Horde ||
            p.Arrivals.Any(a => _catalog.Enemy(a.Id).Brood != null));
        var arrivals = opening.Plan.Arrivals;
        int last = arrivals.Count + arrivals.Sum(a => _catalog.Enemy(a.Id).Brood?.Count ?? 0);
        _combat.Weapon.FireRate.Base = 0;
        int retired = 0;
        _hub.Subscribe<ArenaWorldRetired>(_ => retired++);
        for (int tick = 0; tick < 800 && (State.EnemiesLeft > 1 || State.ArenaEnemyId(last) == 0); tick++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive && actor.Id != State.ArenaEnemyId(last))
                    Pierce(actor.Id);
            _combat.Health.Heal(100);
            Step();
            Assert.AreEqual(ArenaRunPhase.Combat, State.ArenaPhase);
        }

        int lost = State.ArenaEnemyId(last);
        Assert.Positive(lost);
        var old = Member(last);
        CheckSpeed(old, 1.03f);
        _enemies.Haste(lost, .25f, 8);
        _enemies.Slow(lost, .2f, 8);
        _enemies.Root(lost, 8);
        _enemies.SetDirectMovementBonus(lost, .1f);
        _enemies.SetCommanderMovementBonus(lost, .15f);
        CheckSpeed(old, 1.04f);
        _enemies.ApplyGuardPiercingDamage(lost, 1, State.Time, _combat);
        float remaining = old.Health.Current;
        Assert.AreEqual(opening.Totals.Kills + last - 1, State.ArenaTotals.Kills);
        _world.HostileClaims = ArenaRules.Capacity(opening.Plan.Wave);
        Step(missing: lost);
        Assert.AreEqual((0, 0, 1, 0), (_enemies.LivingCount(), State.ArenaWarnings, State.EnemiesLeft, retired));
        _world.HostileClaims = 0;
        Until(() => State.ArenaWarnings == 1);
        Assert.AreEqual((0, 1, 0), (State.ArenaEnemyId(last), State.EnemiesLeft, retired));
        Until(() => State.ArenaEnemyId(last) > 0);
        int replacement = State.ArenaEnemyId(last);
        Assert.AreNotEqual(lost, replacement);
        var repaired = Member(last);
        CheckSpeed(repaired, 1.03f);
        Assert.AreEqual(remaining, repaired.Health.Current);
        Assert.False(repaired.CrowdControl.IsRooted);
        Assert.Zero(repaired.CrowdControl.SlowFraction);
        Assert.False(repaired.CrowdControl.Has(_enemies.Statuses.Hasted));
        Pierce(lost);
        _run.ResolveArenaPause();
        Assert.AreEqual(1, State.EnemiesLeft);
        Pierce(replacement);
        _run.ResolveArenaPause();
        Assert.AreEqual((0, 0), (State.EnemiesLeft, retired));
        Step();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual((1, opening.Plan.Wave, opening.Totals.Kills + last),
            (retired, State.ArenaTotals.Cleared, State.ArenaTotals.Kills));
        TestContext.WriteLine($"required=1..{last} repaired={lost}->{replacement} source=Friendly phase={State.ArenaPhase}");
    }

    [TestCase(7, 25, 0)]
    [TestCase(9, 25, .125f)]
    [TestCase(11, 30, 0)]
    [TestCase(16, 30, .125f)]
    [TestCase(21, 35, 0)]
    public void NoKillsOrReleasesRequired(int wave, int duration, float overshoot)
    {
        var opening = Reach(wave, ArenaObjective.Survival);
        _blocked = true;
        float xp = 0;
        _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        Assert.AreEqual(duration, State.ArenaSurvivalRemaining);
        _world.Dt = .125f;
        AllocationAssert.None(() => Step(), duration * 8 - 2);
        Assert.AreEqual(.125f, State.ArenaSurvivalRemaining);
        _world.Dt = 0;
        Step();
        Assert.AreEqual(.125f, State.ArenaSurvivalRemaining);
        Assert.Zero(State.ArenaReleased);
        Assert.Zero(xp);
        _world.Dt = .125f + overshoot;
        Step();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.BaseDue + ArenaRewards.Clear(wave), State.ArenaTotals.BaseDue);
        Assert.AreEqual(new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp).Budget(wave, false), xp);
        var rest = _run.OpeningRecorder.Capture(default);
        Step();
        Assert.AreEqual(rest.RestSeconds, State.ArenaRestRemaining);
        Assert.AreEqual(rest.Totals.Kills, rest.Plan.RequiredBefore);
        Stop();
        Start(rest.Seed, opening: rest);
        Assert.AreEqual(rest.Totals, State.ArenaTotals);
        Until(() => _run.OpeningRecorder.NeedsCapture);
        Assert.AreEqual(rest.Plan.Arrivals, Accept().Plan.Arrivals);
    }

    [TestCase(-.125f)]
    [TestCase(0f)]
    [TestCase(.125f)]
    public void SurvivalDeathPrecedesExpiry(float offset)
    {
        var opening = Reach(7, ArenaObjective.Survival);
        _blocked = true;
        _world.Dt = .25f;
        for (int i = 0; i < 99; i++)
            Step();
        LethalShot();
        _world.Dt += offset;
        Step();
        Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        Assert.AreEqual(opening.Totals.BaseDue, State.ArenaTotals.BaseDue);
        Assert.AreEqual((opening.Build.Level, opening.Build.Xp), (State.Level, State.Xp));
        Assert.Zero(State.PlayerHp);
        Assert.Zero(State.ArenaWarnings);
    }

    [TestCase(0)]
    [TestCase(2)]
    [TestCase(40)]
    public void PulseScheduleDoesNotFollowKills(int limit)
    {
        var opening = Reach(9, ArenaObjective.Survival, p => p.Arrivals.All(a => a.Id.Value != "enemy.brood"));
        int[] first = { -1, -1, -1 };
        // Suppress incidental automatic hits so the only variable is the controlled kill count.
        _combat.Weapon.FireRate.Base = 0;
        int tick = 0;
        float xp = 0;
        _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        _hub.Subscribe<ArenaWarning>(e =>
        {
            int group = opening.Plan.Arrivals[e.Ordinal - 1].Group;
            if (e.Progress == 0 && first[group - 1] < 0)
                first[group - 1] = tick;
        });
        _world.Dt = .125f;
        int kills = 0;
        for (tick = 1; tick <= 199; tick++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive && kills < limit)
                {
                    Pierce(actor.Id);
                    kills++;
                }
            _combat.Health.Heal(100);
            Step();
        }
        Assert.AreEqual(new[] { 1, 64, 128 }, first);
        Assert.AreEqual(Math.Min(limit, opening.Plan.Arrivals.Count), kills);
        Assert.AreEqual(opening.Totals.Kills + kills, State.ArenaTotals.Kills);
        Assert.LessOrEqual(xp, 736);
        if (limit == 40)
            Assert.AreEqual(736, xp);
        Step();
        Assert.AreEqual(1473, xp);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.Zero(State.ArenaWarnings);
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public void HuntPaysOnlyNamedOrdinals(bool reverse, bool together)
    {
        var opening = Reach(11, ArenaObjective.Hunt);
        var plan = opening.Plan;
        var marks = plan.Arrivals.Where(a => a.Role == ArenaRole.Marked).ToArray();
        var allocator = new ArenaXpAllocation(_catalog);
        allocator.Allocate(plan.Arrivals.ToArray(), plan.Objective, 1237);
        float xp = 0;
        _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        Until(() => State.ArenaHuntTarget(0) > 0);
        int a = reverse ? 1 : 0;
        if (together || reverse)
            Until(() => State.ArenaHuntTarget(1) > 0);
        int id = State.ArenaHuntTarget(a);
        Pierce(id);
        Pierce(id);
        if (!together)
        {
            Step();
            Assert.AreEqual(1, State.EnemiesLeft);
            Assert.AreEqual(0, State.ArenaHuntTarget(a));
            Assert.AreEqual(allocator.Share(marks[a].Ordinal), xp);
            Assert.AreEqual(ArenaRunPhase.Combat, State.ArenaPhase);
            Until(() => State.ArenaHuntTarget(1 - a) > 0);
        }
        Pierce(State.ArenaHuntTarget(1 - a));
        Step();
        Assert.AreEqual(1237, xp);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual(opening.Totals.Kills + 2, State.ArenaTotals.Kills);
        Assert.Zero(State.ArenaWarnings);
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.Zero(State.ArenaHuntTarget(0));
        Assert.AreEqual(29, State.Level);
        var rest = Accept();
        Assert.AreEqual(rest.Totals.Kills, rest.Plan.RequiredBefore);
        Stop();
        Start(rest.Seed, opening: rest);
        Assert.AreEqual(rest.Totals, State.ArenaTotals);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void HuntDeathWinsEvenWithAllMarksAndHealing(bool both)
    {
        var opening = Reach(11, ArenaObjective.Hunt);
        Until(() => State.ArenaHuntTarget(1) > 0);
        _combat.HealPerKill.Base = 100;
        Pierce(State.ArenaHuntTarget(0));
        if (both)
            Pierce(State.ArenaHuntTarget(1));
        LethalShot();
        _world.Dt = .125f;
        Step();
        Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        Assert.AreEqual(opening.Totals.Kills + (both ? 2 : 1), State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.BaseDue, State.ArenaTotals.BaseDue);
        Assert.AreEqual((opening.Build.Level, opening.Build.Xp), (State.Level, State.Xp));
        Assert.Zero(State.PlayerHp);
        Assert.Zero(State.ArenaHuntTarget(1));
    }

    [Test]
    public void WarmHuntRepairAndSimultaneousClearDoNotAllocate()
    {
        var opening = Reach(12, ArenaObjective.Hunt, p =>
            p.Arrivals[0].Role == ArenaRole.Marked && p.Arrivals[1].Role == ArenaRole.Marked);
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .25f;
        _world.HostileClaims = ArenaRules.Capacity(12) - 2;
        Until(() => State.ArenaHuntTarget(1) > 0);
        int cycles = 0;
        void Repair()
        {
            int old = State.ArenaHuntTarget(0);
            _blocked = true;
            Step(missing: old);
            _blocked = false;
            for (int i = 0; i < 10 && State.ArenaHuntTarget(0) == 0; i++)
                Step();
            if (State.ArenaHuntTarget(0) > old)
                cycles++;
        }
        AllocationAssert.None(Repair, 104);
        Assert.AreEqual(105, cycles);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        int pass = 0;
        AllocationAssert.None(() =>
        {
            if (pass++ != 0)
            {
                Pierce(State.ArenaHuntTarget(1));
                Pierce(State.ArenaHuntTarget(0));
            }
            Step();
        }, 1);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual(opening.Totals.Kills + 2, State.ArenaTotals.Kills);
        Assert.AreEqual(30, State.Level);
    }

    [Test]
    public void HuntIdenticalEscortAndRepeatedLoss()
    {
        var opening = Reach(8, ArenaObjective.Hunt, p =>
            p.Arrivals.Any(a => a.Role == ArenaRole.Required && a.Group == 1 &&
                a.Id == p.Arrivals.Single(m => m.Role == ArenaRole.Marked).Id));
        var target = opening.Plan.Arrivals.Single(m => m.Role == ArenaRole.Marked);
        var wrong = opening.Plan.Arrivals.First(a => a.Role == ArenaRole.Required && a.Id == target.Id);
        float xp = 0;
        _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        Until(() => State.ArenaHuntTarget(0) > 0 && State.ArenaEnemyId(wrong.Ordinal) > 0);
        Pierce(State.ArenaEnemyId(wrong.Ordinal));
        Step();
        Assert.AreEqual(1, State.EnemiesLeft);
        Assert.AreEqual(0, xp);
        int id = State.ArenaHuntTarget(0);
        _enemies.ApplyGuardPiercingDamage(id, 4, State.Time, _combat);
        Assert.IsTrue(_enemies.Registry.TryGet(id, out var original));
        float hp = original.Health.Current;
        float warn = -1;
        _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Ordinal == target.Ordinal && e.Progress == 0)
                warn = State.Time;
        });
        for (int i = 0; i < 3; i++)
        {
            if (i > 0)
            {
                original.Health.Heal(i == 1 ? 1 : 100);
                hp = original.Health.Current;
            }
            _blocked = true;
            Step(missing: id);
            Assert.Zero(State.ArenaHuntTarget(0));
            Assert.AreEqual(1, State.EnemiesLeft);
            _blocked = false;
            Until(() => State.ArenaHuntTarget(0) > 0);
            Assert.GreaterOrEqual(State.Time - warn, .999f);
            Assert.AreNotEqual(id, State.ArenaHuntTarget(0));
            id = State.ArenaHuntTarget(0);
            Assert.IsTrue(_enemies.Registry.TryGet(id, out var replacement));
            Assert.AreEqual(hp, replacement.Health.Current);
            original = replacement;
            Assert.AreEqual(id, State.ArenaEnemyId(target.Ordinal));
        }
        _enemies.SpawnSummon(target.Id, Vector3.UnitX * 5);
        var probe = _random.Capture();
        _enemies.Poison(id, 10000, 1);
        Until(() => State.ArenaPhase == ArenaRunPhase.Rest);
        Assert.AreEqual(1231, xp);
        Assert.AreEqual(opening.Totals.Kills + 2, State.ArenaTotals.Kills);
        Assert.AreEqual(0, _enemies.Registry.AliveCount);
        Assert.AreEqual(probe.Offers, _random.Capture().Offers);
        var rest = Accept();
        Stop();
        Start(opening.Seed, opening: opening);
        Assert.AreEqual(1, State.EnemiesLeft);
        Assert.AreEqual(opening.Totals, State.ArenaTotals);
        Until(() => State.ArenaHuntTarget(0) > 0);
        Pierce(State.ArenaHuntTarget(0));
        Step();
        var other = Accept();
        Assert.AreEqual(rest.Plan.Arrivals, other.Plan.Arrivals);
        Assert.AreEqual(rest.Plan.Random, other.Plan.Random);
        Assert.AreEqual(rest.Totals.Kills - 1, other.Totals.Kills);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ExpiryCancelsAReservationAndBrood(bool lethal)
    {
        var opening = Reach(9, ArenaObjective.Survival,
            p => p.Arrivals.Any(a => a.Id.Value == "enemy.brood" && a.Group == 1));
        var parent = opening.Plan.Arrivals.First(a => a.Id.Value == "enemy.brood");
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        Until(() => State.ArenaEnemyId(parent.Ordinal) > 0);
        _blocked = true;
        while (State.ArenaSurvivalRemaining > 1.5f)
        {
            _combat.Health.Heal(100);
            Step();
        }
        _blocked = false;
        Step();
        Assert.Positive(State.ArenaWarnings);
        int released = 0;
        _hub.Subscribe<EnemySpawned>(_ => released++);
        Pierce(State.ArenaEnemyId(parent.Ordinal));
        _combat.Health.Heal(100);
        if (lethal)
            LethalShot();
        _world.Dt = 1.5f;
        Step();
        Assert.Zero(released);
        Assert.Zero(State.ArenaWarnings);
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(lethal ? 8 : 9, State.ArenaTotals.Cleared);
        Assert.AreEqual(lethal ? ArenaOutcome.Death : ArenaOutcome.None, State.ArenaOutcome);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void UnmarkedFamilyAndSummonCannotHoldHunt(int stage)
    {
        var opening = Reach(12, ArenaObjective.Hunt,
            p => p.Arrivals.Any(a => a.Id.Value == "enemy.brood" && a.Group == 1));
        var parent = opening.Plan.Arrivals.First(a => a.Id.Value == "enemy.brood");
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(parent.Ordinal) > 0 && State.ArenaHuntTarget(1) > 0);
        float earned = 0;
        _hub.Subscribe<XpChanged>(e => earned += e.Gained);
        int first = State.ArenaHuntTarget(0);
        int second = State.ArenaHuntTarget(1);
        Assert.IsTrue(_enemies.Registry.TryGet(first, out var marked));
        marked.Health.SetExternalInvulnerable(true);
        Pierce(first);
        Assert.IsTrue(marked.IsAlive);
        marked.Health.SetExternalInvulnerable(false);
        _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * 5);
        if (stage == 0)
        {
            Pierce(second);
            Pierce(first);
        }
        Pierce(State.ArenaEnemyId(parent.Ordinal));
        if (stage > 0)
        {
            Step();
            if (stage == 2)
            {
                Until(() => State.ArenaEnemyId(opening.Plan.Arrivals.Count + 1) > 0);
                Pierce(State.ArenaEnemyId(opening.Plan.Arrivals.Count + 1));
                Step();
            }
            Assert.Zero(earned);
            Assert.AreEqual(2, State.EnemiesLeft);
            Pierce(first);
            Pierce(second);
        }
        Step();
        Assert.AreEqual(664, earned);
        Assert.AreEqual(30, State.Level);
        Assert.AreEqual(opening.Totals.Kills + (stage == 2 ? 4 : 3), State.ArenaTotals.Kills);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.Zero(State.ArenaWarnings);
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.AreEqual(0, State.InFlightProjectiles);
    }

    [TestCase(ArenaObjective.Survival, 7)]
    [TestCase(ArenaObjective.Hunt, 8)]
    public void RejectChangedFactsWithoutDrawing(ArenaObjective card, int wave)
    {
        var saved = Reach(wave, card).Plan;
        var composer = new ArenaComposer(_catalog, _random, _hub);
        var plan = new ArenaWavePlan();
        composer.Restore(saved, plan);
        var original = _random.Capture();
        void Invalid(float duration, ArenaArrival[] rows)
        {
            var broken = new ArenaPlan(wave, card, saved.FloorId, saved.Terrain, duration, saved.Random,
                rows, saved.Bag, saved.Signatures, saved.RecentBosses, saved.RequiredBefore);
            Assert.Throws<ArgumentException>(() => composer.Restore(broken, plan));
            Assert.AreEqual(original, _random.Capture());
            Assert.AreEqual(saved.Arrivals, plan.Freeze().Arrivals);
        }
        if (card == ArenaObjective.Survival)
            Invalid(35, saved.Arrivals.ToArray());
        var changed = saved.Arrivals.ToArray();
        int mark = Array.FindIndex(changed, a => a.Role == ArenaRole.Marked);
        for (int i = 0; i < changed.Length; i++)
        {
            var a = changed[i];
            var role = mark < 0 ? a.Role : i == (mark == 0 ? 1 : 0) ? ArenaRole.Marked : ArenaRole.Required;
            float delay = mark < 0 && a.Group > 1 ? a.Delay + 1 : a.Delay;
            changed[i] = new ArenaArrival(a.Ordinal, a.Group, a.Id, role, a.Sector, a.Elite, delay, a.Price, a.Xp);
        }
        Invalid(saved.Duration, changed);
    }
}
