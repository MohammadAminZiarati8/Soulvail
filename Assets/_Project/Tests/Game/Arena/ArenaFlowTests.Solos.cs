using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [TestCase(0, -6)]
    [TestCase(17, 17)]
    [TestCase(0, 0)]
    public void SlabsNeedTwoReachableRoutesAndAFullWarning(float x, float z)
    {
        Start(1);
        BeforeBoss();
        _world.PlayerPosition = new Vector3(x, 0, z);
        var slabs = new List<Vector3>();
        _hub.Subscribe<DuneclawSlabPlaced>(e => slabs.Add(e.Position));
        // Permit boss approach and short walks only.
        _world.ClearApproach = (p, target, r) => r > 1 || Vector3.Distance(p, target) < 2.1f;
        Until(() => State.ArenaWave == 5);
        for (int i = 0; i < 50; i++)
            Step();
        Assert.Zero(State.ArenaReleased);
        Assert.IsEmpty(slabs);
        _world.ClearApproach = (_, _, _) => true;
        Until(() => State.ArenaWarnings == 1);
        _world.ClearApproach = (_, _, _) => false;
        Step();
        Assert.Zero(State.ArenaWarnings);
        _world.ClearApproach = (_, _, _) => true;
        Until(() => State.ArenaWarnings == 1);
        float start = State.Time;
        Until(() => State.ArenaReleased == 1);
        Assert.GreaterOrEqual(State.Time - start, 1.399f);
        Assert.AreEqual(2, slabs.Count);
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(1), out var boss));
        foreach (var p in slabs)
        {
            Assert.Zero(p.Y);
            Assert.LessOrEqual(Math.Abs(p.X), 16);
            Assert.LessOrEqual(Math.Abs(p.Z), 16);
            Assert.GreaterOrEqual(Vector3.Distance(p, _world.PlayerPosition), 3);
            Assert.AreEqual(3.5f, Vector3.Distance(p, boss.Position), .001);
        }
        Assert.GreaterOrEqual(Vector3.Distance(slabs[0], slabs[1]), 3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SlabAimControlsOnlyTheSlamRecovery(bool bait)
    {
        Start(1);
        BeforeBoss();
        Vector3 slab = default;
        var impacts = new List<DuneclawImpact>();
        int broken = 0;
        _hub.Subscribe<DuneclawSlabPlaced>(e => slab = e.Position);
        _hub.Subscribe<DuneclawImpact>(e => impacts.Add(e));
        _hub.Subscribe<DuneclawSlabShattered>(_ => broken++);
        Until(() => State.ArenaReleased == 1 && State.ArenaWave == 5);
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(1), out var body));
        var inner = (DuneclawBehaviour)((BossBehaviour)body.Behaviour).Inner;
        _world.PlayerPosition = body.Position + Vector3.UnitZ * 3;
        Until(() => inner.IsArmed);
        // Follow the chosen layout even when the centre pad was unavailable.
        Vector3 offset = slab - body.Position;
        _world.PlayerPosition = bait ? slab : body.Position + new Vector3(offset.Z, 0, -offset.X);
        Until(() => impacts.Count == 1);
        Assert.AreEqual((DuneclawMove.Sweep, .8f), (impacts[0].Move, impacts[0].RecoverySeconds));
        Until(() => inner.IsArmed);
        _world.PlayerPosition = new Vector3(15, 0, 15);
        Until(() => impacts.Count == 2);
        Assert.AreEqual((DuneclawMove.Slam, bait ? 3f : 2f, bait ? 1 : 0),
            (impacts[1].Move, impacts[1].RecoverySeconds, broken));
        float pinned = State.Time;
        Until(() => !inner.IsRecovering);
        Assert.AreEqual(impacts[1].RecoverySeconds, State.Time - pinned, .051f);
    }

    [TestCase(17f, 17f)]
    [TestCase(-17f, -17f)]
    [TestCase(17f, -17f)]
    [TestCase(-17f, 17f)]
    public void CornerBroodRespectsRoomAndLostRentalCanRecover(float x, float z)
    {
        Start(1);
        BeforeBoss();
        int placed = 0, deaths = 0;
        _hub.Subscribe<DuneclawSlabPlaced>(_ => placed++);
        _hub.Subscribe<EnemyDied>(_ => deaths++);
        _world.HostileClaims = 1;
        Until(() => State.ArenaWave == 5);
        for (int i = 0; i < 40; i++)
            Step();
        Assert.Zero(State.ArenaWarnings);
        Assert.Zero(State.ArenaReleased);
        _world.HostileClaims = 0;
        Until(() => State.ArenaReleased == 1);
        int original = State.ArenaEnemyId(1);
        var corner = new Vector3(x, 0, z);
        bool diagonal = Math.Sign(x) != Math.Sign(z);
        _world.PlayerPosition = corner - (diagonal ? Vector3.Normalize(corner) : Vector3.UnitX * Math.Sign(x)) * 3;
        _enemies.ApplyGuardPiercingDamage(original, 340, State.Time, _combat);
        _world.EnemyCount = 0;
        ref var sensed = ref _world.AddEnemy();
        sensed.Id = original;
        sensed.Position = corner;
        _intents.Clear();
        _run.Tick(_world);
        Assert.AreEqual(4, _enemies.LivingCount());
        foreach (var actor in _enemies.Registry.Alive)
        {
            if (!actor.IsSummon)
                continue;
            Assert.Less(Math.Abs(actor.Position.X), 18);
            Assert.Less(Math.Abs(actor.Position.Z), 18);
            float distance = Vector3.Distance(actor.Position, corner);
            Assert.IsTrue(Math.Abs(distance - 3f) < .001f || (diagonal && Math.Abs(distance - 4.5f) < .001f));
            foreach (var other in _enemies.Registry.Alive)
                if (other.Id != actor.Id)
                    Assert.GreaterOrEqual(Vector3.Distance(actor.Position, other.Position), .88f);
            Assert.GreaterOrEqual(Vector3.Distance(actor.Position, _world.PlayerPosition), 2f);
        }
        Step(missing: original);
        Assert.Zero(_enemies.LivingCount());
        Until(() => State.ArenaReleased == 1);
        int replacement = State.ArenaEnemyId(1);
        Assert.AreNotEqual(original, replacement);
        Assert.IsTrue(_enemies.Registry.TryGet(replacement, out var renewed));
        Assert.AreEqual(660, renewed.Health.Current);
        Assert.AreEqual((4, 0), (placed, deaths));
        Step();
        Assert.AreEqual(4, _enemies.LivingCount());
    }

    [TestCase(15, true, true)]
    [TestCase(20, false, false)]
    [TestCase(25, true, false)]
    [TestCase(30, false, true)]
    public void EscortClaimsWaitThroughRecoveryAndBeatsThenRetire(int wave, bool dune, bool killEscort)
    {
        var opening = Reach(wave, ArenaObjective.Boss, p => (p.Terrain == ArenaTerrain.Slabs) == dune);
        if (wave == 15)
        {
            // Make W14 and W15 distinguishable. Only the former governs support.
            Stop();
            var edit = ArenaBalance.Initial();
            edit.Regular.Rows[3] = new ArenaBalance.Row(15, 49, 17, 5);
            opening = ArenaDiskTests.WithSelection(opening, edit);
            Start(opening.Seed, opening: opening);
        }
        _world.PlayerPosition = -Vector3.UnitZ * 7;
        Until(() => State.ArenaReleased == 1);
        Assert.IsTrue(_enemies.Registry.TryGet(State.ArenaEnemyId(1), out var actor));
        var boss = (BossBehaviour)actor.Behaviour;
        Assert.AreEqual(dune ? 1000 : 864, actor.Health.Current);
        Assert.AreEqual(actor.Spec.ContactDamage, actor.ContactDamage.Value);
        Assert.False(_enemies.SetCommanderMovementBonus(actor.Id, .15f));
        CheckSpeed(actor, 1);
        Assert.AreEqual(1, State.EnemiesLeft);
        int deaths = 0, adds = 0, releases = 0;
        var signals = new Dictionary<int, float>();
        _hub.Subscribe<EnemyDied>(_ => deaths++);
        _hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Progress == 0)
                signals[e.Ordinal] = State.Time;
        });
        _hub.Subscribe<EnemySpawned>(e =>
        {
            Assert.True(_enemies.Registry.TryGet(e.Id, out var spawned));
            if (e.SpecId.Value == "enemy.scorpling")
            {
                CheckRegular(spawned, 1, 1);
                Assert.False(_enemies.SetDirectMovementBonus(spawned.Id, .15f));
                adds++;
            }
            else
            {
                var preceding = _catalog.Mode(ArenaSnapshot.Mode).Balance.Regular.At(wave - 1);
                CheckRegular(spawned, 1 + preceding.Hp, 1 + preceding.Damage, 1 + preceding.MoveOrCut);
                Assert.IsFalse(boss.IsInBeat);
                Assert.GreaterOrEqual(State.Time - signals[++releases + 1], .998f);
            }
        });
        _world.PlayerPosition = actor.Position + Vector3.UnitZ * (dune ? 3 : 5);
        bool Recovering() => boss.Inner is CroakerBehaviour { State: CroakerState.Recover }
            or DuneclawBehaviour { IsRecovering: true };
        Until(Recovering);
        Assert.IsEmpty(signals);
        float recovery = State.Time;
        Until(() => State.ArenaWarnings > 0);
        Assert.GreaterOrEqual(State.Time - recovery, dune ? .798f : 1.198f);
        _world.Dt = 0;
        Step();
        Assert.AreEqual((1, 1), (State.ArenaWarnings, State.ArenaReleased));
        _world.Dt = .05f;
        _world.PlayerPosition = new Vector3(16, 0, 16);

        void Cross(float fraction, int phase)
        {
            // Duneclaw crosses exactly at 660/330. Use adjacent whole HP
            // values for Croaker, whose thresholds fall between integers.
            float hp = MathF.Floor(actor.Health.MaxHp.Value * fraction);
            _enemies.ApplyGuardPiercingDamage(actor.Id, actor.Health.Current - hp - 1, State.Time, _combat);
            Step();
            Assert.AreEqual(phase - 1, boss.Phase);
            _enemies.ApplyGuardPiercingDamage(actor.Id, 1, State.Time, _combat);
            Step();
            Assert.AreEqual((phase, true, 0), (boss.Phase, boss.IsInBeat, State.ArenaWarnings));
            Assert.AreEqual(hp, actor.Health.Current, .001f);
            Assert.Zero(releases);
        }

        Cross(.66f, 1);
        Assert.AreEqual(dune ? 3 : 0, adds);
        Assert.AreEqual(1 + adds, _enemies.LivingCount());
        foreach (var child in _enemies.Registry.Alive)
            if (child.IsSummon)
                Assert.AreEqual(actor.Id, child.OwnerId);
        Until(() => !boss.IsInBeat);
        Assert.Zero(releases);
        if (!killEscort)
        {
            Cross(.33f, 2);
            Assert.AreEqual(1, _enemies.LivingCount());
            Until(() => !boss.IsInBeat);
        }
        Until(() => releases == 1);
        Assert.Positive(State.ArenaWarnings);
        if (killEscort)
        {
            Pierce(State.ArenaEnemyId(2));
            Step();
            Assert.AreEqual(1, State.EnemiesLeft);
            Until(() => releases == 2);
        }
        Assert.Greater(_enemies.LivingCount(), 1);
        Pierce(actor.Id);
        Step();
        Assert.AreEqual((0, 0, (ArenaRunPhase?)ArenaRunPhase.Rest, 6f),
            (_enemies.Registry.AliveCount, State.ArenaWarnings, State.ArenaPhase, State.ArenaRestRemaining));
        Assert.AreEqual(killEscort ? 2 : 1, deaths);
        Assert.AreEqual(opening.Totals.Kills + deaths, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Bosses + 1, State.ArenaTotals.Bosses);
        var rest = Accept();
        Assert.AreEqual(rest.Totals.Kills, rest.Plan.RequiredBefore);
        Stop();
        Start(rest.Seed, opening: rest);
        Assert.AreEqual(rest.Totals, State.ArenaTotals);
        Assert.AreEqual(wave + 1, Admit().Plan.Wave);
    }
}
