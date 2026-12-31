using System;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Game.Adapters;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private EnemyAgent Member(int ordinal)
    {
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(ordinal), out var actor));
        return actor;
    }

    [TestCase(true)]
    [TestCase(false)]
    public void MixedVersionPairRestUsesTheClearedWaveOnly(bool legacy)
    {
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string file = Path.Combine(directory, "arena.json");
            var store = new LocalJsonSaveStore(directory, _catalog);
            File.WriteAllText(file, ArenaDiskTests.Legacy("pair"));
            var source = store.LoadArena().Result.Value;
            if (!legacy)
            {
                var settings = ArenaBalance.Initial();
                settings.BossHealPercent = 23;
                settings.Timing = settings.Timing with { BossRestSeconds = 7, RegularRestSeconds = 4 };
                settings.PairedHpPercent = 62;
                source = ArenaDiskTests.WithSelection(source, settings);
                File.WriteAllText(file, ArenaDiskTests.Encode(_catalog, source));
            }
            var accepted = store.LoadArena().Result.Value;
            Start(accepted.Seed, opening: accepted);
            Until(() => State.ArenaReleased == 2);
            // Pair HP and boss progression are still dormant even with custom parameters.
            Assert.AreEqual(1304.8, Member(1).Health.Current + Member(2).Health.Current, .01);
            Pierce(Member(1).Id);
            Step();
            ArenaSnapshot Commit()
            {
                var recorder = _run.OpeningRecorder;
                var proposed = recorder.Capture(_world.PlayerPosition);
                ArenaDiskTests.Save(store, proposed);
                var actual = store.LoadArena().Result.Value;
                recorder.Acknowledge(actual);
                Assert.True(proposed.Matches(recorder.Accepted));
                return actual;
            }
            var journal = Commit();
            Assert.AreEqual(261, journal.Totals.BaseDue);
            Stop();
            Start(journal.Seed, opening: journal);
            Until(() => State.ArenaReleased == 2);
            Pierce(Member(2).Id);
            Step();
            Assert.False(_run.OpeningRecorder.Waiting);
            Assert.AreEqual(261, State.ArenaTotals.BaseDue);
            _combat.Health.ApplyDamage(State.PlayerHp - 50, State.Time);
            Pierce(Member(1).Id);
            Step();
            var rest = Commit();
            Assert.AreEqual(310, rest.Totals.BaseDue);
            Assert.AreEqual(accepted.Plan.Terms, rest.Applied);
            Assert.AreEqual(legacy ? 6 : 7, rest.RestSeconds);
            Assert.AreEqual(State.PlayerMaxHp * (legacy ? .15f : .23f), rest.Recovered.Value, .001f);
            Assert.AreEqual(50 + rest.Recovered.Value, rest.Build.Hp, .001f);
            Assert.False(rest.Plan.IsLegacy);
            Assert.AreEqual(new ArenaPlan.ClearTerms(2.5f, 0), rest.Plan.Terms);
            Assert.AreEqual(journal.Plan.SpentPairs, rest.Plan.SpentPairs);
            Assert.AreEqual(journal.Plan.SpentSolos, rest.Plan.SpentSolos);
            var expected = Admit();
            Stop();
            Start(rest.Seed, opening: rest);
            Assert.AreEqual(rest.Build.Hp, State.PlayerHp);
            Assert.AreEqual(rest.RestSeconds, State.ArenaRestRemaining);
            Until(() => _run.OpeningRecorder.NeedsCapture);
            var opening = Commit();
            Assert.True(expected.Matches(opening));
            Assert.AreEqual(rest.Build.Hp, opening.Build.Hp);
            Assert.IsNull(opening.Applied);
            Assert.AreEqual(rest.Plan.Random, opening.Plan.Random);
            Assert.AreEqual(rest.Plan.Signatures, opening.Plan.Signatures);
            Assert.AreEqual(rest.Plan.Arrivals, opening.Plan.Arrivals);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [TestCase(true, 1)]
    [TestCase(true, 2)]
    [TestCase(false, 1)]
    [TestCase(false, 2)]
    public void PairedJournal(bool reverse, int first)
    {
        var opening = Reach(20, ArenaObjective.DoubleBoss, p => reverse == (p.Arrivals[0].Id.Value == "boss.duneclaw"));
        _world.HostileClaims = 1;
        Step();
        Assert.Zero(State.ArenaWarnings);
        _world.HostileClaims = 0;
        _blocked = true;
        Step();
        Assert.Zero(State.ArenaWarnings);
        _blocked = false;
        Until(() => State.ArenaWarnings == 2);
        Until(() => State.ArenaReleased == 2);
        var a = Member(first);
        var b = Member(3 - first);
        Assert.AreNotSame(a, b);
        Assert.AreNotEqual(a.Id, b.Id);
        Assert.AreNotSame(a.Behaviour, b.Behaviour);
        Assert.AreNotEqual(a.Position, b.Position);
        Assert.AreEqual(opening.Plan.Arrivals[first - 1].Id, ((BossBehaviour)a.Behaviour).Spec.Id);
        Assert.AreEqual(1304.8, a.Health.Current + b.Health.Current, .01);
        float before = State.PlayerHp;
        Pierce(a.Id);
        Step();
        Assert.AreEqual(1, State.EnemiesLeft);
        Assert.IsTrue(b.IsAlive);
        Assert.AreEqual(before, State.PlayerHp);
        Assert.AreEqual(1, State.ArenaBossFraction(3 - first));
        Assert.True(_run.OpeningRecorder.Waiting);
        var held = b.ArenaBinding.Value;
        Assert.IsNull(held.Modifier);
        Step();
        Step();
        Assert.AreEqual(held, b.ArenaBinding);
        var journal = Accept();
        Assert.AreEqual((261L, 19, 4, 1), (journal.Totals.BaseDue, journal.Totals.Cleared,
            journal.Totals.Bosses, journal.Totals.WaveBossCredits));
        Assert.AreEqual(opening.Build, journal.Build);
        Assert.AreEqual(opening.Totals.Damage, journal.Totals.Damage);
        Assert.AreEqual(opening.Totals.Kills, journal.Totals.Kills);
        Assert.AreEqual(opening.Totals.Elapsed, journal.Totals.Elapsed);
        for (int i = 0; i < 3; i++)
        {
            Stop();
            Start(opening.Seed, opening: journal);
            Until(() => State.ArenaReleased == 2);
            Assert.AreEqual(1, State.ArenaBossFraction(1));
            Assert.AreEqual(1, State.ArenaBossFraction(2));
            Pierce(Member(i % 2 == 0 ? 3 - first : first).Id);
            Step();
            Assert.IsFalse(_run.OpeningRecorder.Waiting);
            Assert.AreEqual(261, State.ArenaTotals.BaseDue);
        }
        _combat.Health.ApplyDamage(State.PlayerHp - 50, State.Time);
        Pierce(Member(first).Id);
        Step();
        var rest = Accept();
        Assert.AreEqual((310L, 20, 5, 0, 6f, 1), (rest.Totals.BaseDue, rest.Totals.Cleared,
            rest.Totals.Bosses, rest.Totals.WaveBossCredits, rest.RestSeconds, _clears));
        Assert.AreEqual(opening.Totals.Kills + 2, rest.Totals.Kills);
        Assert.AreEqual(50 + State.PlayerMaxHp * .15f, State.PlayerHp, .001);
        Stop();
        Start(opening.Seed, opening: rest);
        Until(() => State.ArenaWave == 21);
        Assert.AreEqual(310, Accept().Totals.BaseDue);
        Assert.AreEqual(50 + State.PlayerMaxHp * .15f, State.PlayerHp, .001);
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void PairedTerminal(bool both, bool die)
    {
        Reach(20, ArenaObjective.DoubleBoss);
        Until(() => State.ArenaReleased == 2);
        if (!die)
            _combat.Health.ApplyDamage(2, State.Time);
        // A pet lands the first lethal hit. The player can still kill the
        // other appointment before the same death drain.
        _enemies.ApplyDamageFrom(Member(1).Id, 2000, State.Time, _combat, Vector3.Zero);
        if (both)
            Pierce(Member(2).Id);
        if (die)
            LethalShot();
        Step();
        if (!die)
        {
            Accept();
            Assert.AreEqual(both ? 2 : 0, State.ArenaBossRecovery, .01);
            Assert.IsTrue(_run.FinishArena(true, true));
            Assert.IsFalse(_run.FinishArena(true, true));
        }
        var end = Accept();
        Assert.AreEqual(both ? die ? 301 : 310 : 261, end.Totals.BaseDue);
        Assert.AreEqual(both && !die ? 20 : 19, end.Totals.Cleared);
        Assert.AreEqual(both ? 5 : 4, end.Totals.Bosses);
        Assert.AreEqual(die ? ArenaOutcome.Death : ArenaOutcome.Finish, end.Outcome);
        if (die)
            Assert.Zero(State.ArenaBossRecovery);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void WarningCannotBeStolenByAThresholdOrLostRental(bool reverse)
    {
        Reach(20, ArenaObjective.DoubleBoss, p => reverse == (p.Arrivals[0].Id.Value == "boss.duneclaw"));
        Until(() => State.ArenaReleased == 2);
        int slot = reverse ? 1 : 2;
        var dune = Member(slot);
        var frog = Member(3 - slot);
        var boss = (BossBehaviour)dune.Behaviour;
        float start = -1, impact = -1;
        _hub.Subscribe<DuneclawArmed>(x => start = State.Time);
        _hub.Subscribe<DuneclawImpact>(x => impact = State.Time);
        _blocked = true;
        _world.PlayerPosition = dune.Position - Vector3.UnitZ * 2.8f;
        for (int i = 0; i < 40; i++)
            Step();
        Assert.AreEqual(-1, start);
        _blocked = false;
        Until(() => start > 0);
        _world.HostileClaims = 1;
        _enemies.ApplyGuardPiercingDamage(dune.Id, 300, State.Time, _combat);
        _enemies.Stun(dune.Id, 1);
        Until(() => impact > 0);
        Assert.AreEqual(1, impact - start, .055);
        Assert.AreEqual(0, boss.Phase);
        for (int i = 0; i < 30; i++)
            Step();
        Assert.Zero(boss.AddCount);
        _world.HostileClaims = 0;
        Until(() => boss.IsInBeat);
        Assert.AreEqual(3, boss.AddCount);
        int lost = dune.Id;
        float remaining = dune.Health.Current;
        long kills = State.ArenaTotals.Kills;
        Step(missing: lost);
        Assert.AreEqual(1, _enemies.LivingCount());
        Assert.IsTrue(frog.IsAlive);
        Until(() => State.ArenaReleased == 2);
        var renewed = Member(slot);
        Assert.AreNotEqual(lost, renewed.Id);
        Assert.AreEqual(remaining, renewed.Health.Current);
        Assert.IsFalse(_enemies.Despawn(lost));
        Assert.AreEqual(kills, State.ArenaTotals.Kills);
        Assert.Zero(State.ArenaTotals.WaveBossCredits);
        Until(() => ((BossBehaviour)renewed.Behaviour).AddCount == 3);
        foreach (var actor in _enemies.Registry.Alive)
            if (actor.IsSummon && actor.IsAlive)
                Assert.AreEqual(renewed.Id, actor.OwnerId);
        Pierce(frog.Id);
        Step();
        Assert.AreEqual(4, _enemies.LivingCount());
        Assert.AreEqual(261, Accept().Totals.BaseDue);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PairedHopSharesTheFissureDeadline(bool uneven)
    {
        var opening = Reach(20, ArenaObjective.DoubleBoss, p => p.Arrivals[0].Id.Value == "boss.croaker");
        Until(() => State.ArenaReleased == 2);
        var frog = Member(1);
        var boss = (BossBehaviour)frog.Behaviour;
        var hop = (CroakerBehaviour)boss.Inner;
        var from = frog.Position;
        var target = _world.PlayerPosition = from + Vector3.UnitZ * 5;
        int warnings = 0, rings = 0, hits = 0, cracks = 0;
        float start = -1;
        _hub.Subscribe<EnemyTelegraph>(x =>
        {
            if (x.Id != frog.Id || x.Move != CroakerBehaviour.SlamMove)
                return;
            warnings++;
            start = State.Time;
            Assert.AreEqual(2.15f, x.Duration);
            Assert.AreEqual(1.25f, x.GatherSeconds);
            Assert.AreEqual(.9f, x.TravelSeconds, .00001f);
        });
        _hub.Subscribe<FissureArmed>(x =>
        {
            Assert.AreEqual(start, State.Time);
            Assert.AreEqual((target, 2.5f, 6f, 2.15f), (x.At, x.Radius, x.WaveRadius, x.ArmSeconds));
        });
        _hub.Subscribe<ShockwaveEmitted>(x =>
        {
            Assert.AreEqual((target, 7f, 6f), (x.Origin, x.Speed, x.MaxRadius));
            rings++;
        });
        _hub.Subscribe<FissureFired>(_ => cracks++);
        _hub.Subscribe<PlayerDamaged>(_ => hits++);
        Until(() => start >= 0);
        TestContext.WriteLine($"Paired hop seed {opening.Seed}, lock {start}");
        float deadline = start + 2.15f;
        Assert.AreEqual(start + 8, hop.NextSlamAt);
        _world.Dt = 0;
        Step();
        Assert.AreEqual(start, State.Time);
        Assert.IsEmpty(_intents.EnemyMoves);
        _enemies.ApplyGuardPiercingDamage(frog.Id, 230, State.Time, _combat);
        if (uneven)
            Pierce(Member(2).Id);

        var position = from;
        for (int i = 0; i < 60 && rings == 0; i++)
        {
            _world.Dt = uneven ? (i % 2 == 0 ? .073f : .039f) : Math.Min(.0625f, deadline - State.Time);
            _world.PlayerPosition = State.Time - start < 1 ? target + Vector3.UnitX * 4 : target;
            _world.EnemyCount = 0;
            foreach (var actor in _enemies.Registry.Alive)
            {
                ref var sense = ref _world.AddEnemy();
                sense.Id = actor.Id;
                sense.Position = actor == frog ? position : actor.Position;
                sense.HasLineOfSight = true;
            }
            _intents.Clear();
            _run.Tick(_world);
            if (_run.OpeningRecorder.NeedsCapture)
                Assert.AreEqual(261, Accept().Totals.BaseDue);
            var move = _intents.EnemyMoves.Single(m => m.Id == frog.Id);
            position += move.Velocity * _world.Dt;
            float t = Math.Clamp((State.Time - start - 1.25f) / .9f, 0, 1);
            Assert.Less(Vector3.Distance(Vector3.Lerp(from, target, t), position), .001f);
            int due = State.Time >= deadline ? 1 : 0;
            Assert.AreEqual((1, 0, due, due, due, due), (warnings, boss.Phase, hits, cracks, rings, hop.HopsLanded),
                $"Step {i} at {State.Time:R}, due {deadline:R}");
            if (t > 0f && t <= .5f)
                Assert.IsNull(move.LandingPosition, "Keep measured velocity on open ground.");
            if (move.LandingPosition.HasValue || due == 1)
                Assert.AreEqual(position, move.LandingPosition);
        }
        Assert.AreEqual(1, rings);
        _world.Dt = .05f;
        Step();
        Assert.IsTrue(boss.IsInBeat);
    }

    [TestCase(.6f)]
    [TestCase(1.7f)]
    public void PairedHopDiesWithItsOwner(float age)
    {
        Reach(20, ArenaObjective.DoubleBoss, p => p.Arrivals[0].Id.Value == "boss.croaker");
        Until(() => State.ArenaReleased == 2);
        var frog = Member(1);
        _world.PlayerPosition = frog.Position + Vector3.UnitZ * 5;
        float start = -1;
        int impacts = 0;
        _hub.Subscribe<FissureArmed>(_ => start = State.Time);
        _hub.Subscribe<FissureFired>(_ => impacts++);
        _hub.Subscribe<ShockwaveEmitted>(_ => impacts++);
        Until(() => start >= 0 && State.Time >= start + age);
        Pierce(frog.Id);
        Step();
        Assert.AreEqual(261, Accept().Totals.BaseDue);
        Until(() => State.Time > start + 2.2f);
        Assert.Zero(impacts);
        Assert.AreEqual(1, State.EnemiesLeft);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void PairRaceAndRecovery(bool reverse)
    {
        Reach(20, ArenaObjective.DoubleBoss, p => reverse == (p.Arrivals[0].Id.Value == "boss.duneclaw"));
        Until(() => State.ArenaReleased == 2);
        var dune = Member(reverse ? 1 : 2);
        var frog = Member(reverse ? 2 : 1);
        var sand = (BossBehaviour)dune.Behaviour;
        var croak = (BossBehaviour)frog.Behaviour;
        _enemies.ApplyDamage(dune.Id, 280, State.Time, _combat);
        _enemies.ApplyDamage(frog.Id, 230, State.Time, _combat);
        Step();
        Assert.AreNotEqual(sand.IsInBeat, croak.IsInBeat);
        for (int i = 0; i < 90; i++)
        {
            Assert.IsFalse(sand.IsInBeat && croak.IsInBeat);
            Step();
        }
        Assert.AreEqual((1, 1, 3), (sand.Phase, croak.Phase, sand.AddCount));
        int d = 0, c = 0, owner = 0;
        float last = -10;
        void Commit(int id)
        {
            Assert.Zero(owner);
            Assert.GreaterOrEqual(State.Time - last, 1.249f);
            owner = id;
        }
        void Hit()
        {
            owner = 0;
            last = State.Time;
        }
        _hub.Subscribe<DuneclawArmed>(x => { d++; Commit(x.BossId); });
        _hub.Subscribe<DuneclawImpact>(_ => Hit());
        _hub.Subscribe<EnemyTelegraph>(x =>
        {
            if (x.Id == frog.Id && x.Move != CroakerBehaviour.CroakMove)
            {
                c++;
                Commit(x.Id);
            }
        });
        _hub.Subscribe<ShockwaveEmitted>(_ => Hit());
        _hub.Subscribe<LaneFired>(_ => Hit());
        for (int i = 0; i < 600; i++)
        {
            _combat.Health.Heal(100);
            Step(close: true);
        }
        Assert.GreaterOrEqual(d, 2);
        Assert.GreaterOrEqual(c, 2);
        AllocationAssert.None(() => Step(close: true), 10);
    }
}
