using System;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test]
    public void MatchingFrozenAcknowledgementDoesNotWalkOrBoxTheCarry()
    {
        DevelopOpening("packleader");
        var opening = AdvanceOpening();
        var copy = opening;
        bool matched = true;
        AllocationAssert.None(() => matched &= copy.Matches(opening), 1000);
        Assert.IsTrue(matched);
        var t = opening.Totals;
        var changed = new ArenaTotals(t.Reached, t.Cleared, t.PreviousBest, t.Kills, t.Bosses,
            t.WaveBossCredits, t.Elapsed, t.Damage + 1, t.ClearShards, t.BossShards);
        Assert.IsFalse(opening.Matches(new ArenaSnapshot(opening.Stamp, opening.HeroId, opening.Seed,
            opening.Phase, changed, opening.Plan, opening.Build)));
    }

    [TestCase(30, 3600)]
    [TestCase(60, 1800)]
    [TestCase(120, 900)]
    public void LongClockRemainsResumable(int hz, int seconds)
    {
        const int seed = 4;
        Start(seed, opening: First(new ContentId("character.ranger"), seed));
        _blocked = true;
        _world.Dt = 1f / hz;
        float oldClock = 0;
        for (int i = 0; i < hz * seconds; i++)
        {
            oldClock += _world.Dt;
            Step();
        }
        Assert.Greater(Math.Abs(oldClock - State.ArenaTotals.Elapsed), seconds * .001f);
        Assert.Less(Math.Abs(State.Time - State.ArenaTotals.Elapsed), seconds * .001f);
        TestContext.WriteLine($"{hz} Hz, elapsed {State.ArenaTotals.Elapsed:R}, legacy {oldClock:R}, live {State.Time:R}");

        _combat.ApplyDamage(1, State.Time);
        Assert.IsTrue(_combat.Health.IsInvulnerable);
        for (int i = 0; i < hz * 2; i++)
            Step();
        Assert.IsFalse(_combat.Health.IsInvulnerable);
        _blocked = false;
        _world.Dt = .05f;
        var saved = AdvanceOpening();
        Assert.AreEqual(2, saved.Totals.Reached);
        Stop();
        Start(seed, opening: saved);
        Assert.AreEqual(saved.Build.SimulatedTime, State.Time);
        Until(() => State.ArenaReleased > 0);
    }

    // One session and RNG stream through every admission. Deliberately keep crowds
    // alive before moving their sensed positions into range and assisting the clear.
    [Test]
    public void ContinuousBuild([ValueSource(nameof(Paths))] string key)
    {
        // Mono can compile the first reflection or mend on a late wave.
        // Warm the same dispatch paths, then measure a fresh, uninterrupted run.
        ExerciseBuild(key, false);
        Stop();
        ExerciseBuild(key, true);
    }

    private void ExerciseBuild(string key, bool measured)
    {
        const int seed = 4;
        var path = _catalog.Path(new ContentId("path." + key));
        Start(seed, opening: First(path.CharacterId, seed));
        var recorder = _run.OpeningRecorder;
        var timers = (TimedEffects)typeof(RunSession).GetField("_timed", Internal).GetValue(_run);
        int target = key == "bladedancer" ? 100 : 25;
        int seen = 0, casts = 0, peak = 0;
        using var watch = _hub.Subscribe<SkillCast>(_ => casts++);
        int listeners = _hub.SubscriberCount<EnemySpawned>();
        int lastId = 0;
        bool stale = false;
        using var spawns = _hub.Subscribe<EnemySpawned>(e =>
        {
            stale |= e.Id <= lastId;
            lastId = e.Id;
        });
        float start = 0;

        void Frame()
        {
            if (recorder.Waiting || !_run.IsRunning)
                return;
            float age = State.ArenaCombatSeconds - start;
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive && age > 13)
                    _enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, _combat);
            _combat.Health.Heal(1000);
            Step(close: age > 8);
            peak = Math.Max(peak, _enemies.LivingCount() + State.ArenaWarnings);
        }

        for (int wave = 1; wave <= target; wave++)
        {
            seen |= 1 << (int)State.ArenaObjective;
            start = State.ArenaCombatSeconds;
            for (int boundary = 0; State.ArenaWave == wave; boundary++)
            {
                Assert.Less(boundary, 3, "At most one pair journal, one rest and one opening");
                if (measured)
                    AllocationAssert.None(Frame, 1500);
                else
                    for (int i = 0; i < 1500 && !recorder.Waiting; i++)
                        Frame();
                Assert.IsTrue(recorder.NeedsCapture, $"W{wave} did not reach a boundary");
                var saved = Accept();
                if (saved.Phase == ArenaPhase.Rest)
                {
                    Assert.AreEqual(wave, saved.Totals.Cleared);
                    Assert.AreEqual((0, 0, 0), (State.EnemyCount, State.ArenaWarnings, State.InFlightProjectiles));
                    if (wave is 5 or 20)
                        Assert.AreEqual(wave == 5 ? 50 : 310, saved.Totals.BaseDue);
                }
            }
            if (wave == 12)
            {
                _run.ChoosePath(path.Id);
                _catalog.TryGetTreeFor(State.CharacterId, out var tree);
                foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
                    for (int tier = 1; tier <= branch.TierCount; tier++)
                        _run.TakeNode(branch.Tier(tier)[0]);
                _run.SettleFullTree();
                Assert.AreEqual(29, State.TakenNodeCount);
                casts = 0;
            }
        }
        Assert.AreEqual(511, seen);
        Assert.AreEqual(target, _clears);
        Assert.IsFalse(stale);
        Assert.Positive(casts);
        Assert.LessOrEqual(peak, ArenaRules.BodyLimit);
        Assert.AreEqual(listeners + 1, _hub.SubscriberCount<EnemySpawned>());
        _run.End();
        Assert.Zero(timers.Count);
        Assert.Zero(State.EnemyCount);
        _hub.Dispose();
        Assert.Zero(_hub.SubscriberCount<EnemySpawned>());
    }
}
