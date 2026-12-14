using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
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
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

/// <summary>BT-01: two axes at once, attack speed sets the cadence, Swift Hands. BT-09a: the pair closes on its target.</summary>
[TestFixture]
[Category("AxeLiveTargeting")]
public sealed class AxePairTests
{
    private const int EnemyCapacity = 8;
    private const float Damage = 6f;
    private const float Rate = 0.8333f;
    private const float Range = 8f;
    private const float Speed = 14f;
    private const float Dt = 0.01f;
    private static readonly ContentId CharacterId = new("character.beastmaster");
    private static readonly ContentId EnemyId = new("enemy.husk");
    private static readonly ContentId ModeId = new("mode.descent");
    private static readonly ContentId SwiftHandsId = new("skill.beastmaster.swift-hands");

    [TestCase(7f)]
    [TestCase(0.5f)]
    public void Session_SpreadUsesActualDistance_BothOutboundAxesHit(float distance)
    {
        var events = new RecordingEvents();
        Vector3 hand = new(1f, 0f, -2f);
        Vector3 target = hand + new Vector3(distance, 5f, 0f);
        RunSession session = Session(events, Character(), hand + Vector3.UnitZ, out WorldSnapshot snapshot);
        snapshot.PlayerPosition = hand;
        TickUntil(session, snapshot, () => events.Count<PlayerAttacked>() == 1, 1f);
        snapshot.Enemies[0].Position = target;
        TickUntil(session, snapshot, () => events.Count<AxeTurned>() == 2, 1f);

        Assert.That(events.Count<AxeThrown>(), Is.EqualTo(2));
        foreach (AxeThrown axe in events.Of<AxeThrown>())
        {
            Vector3 line = axe.TurnPoint - hand;
            Assert.That(line.Length(), Is.EqualTo(8f).Within(1e-4f));
            Assert.That(line.Y, Is.Zero);
            float angle = MathF.Atan2(MathF.Abs(line.Z), line.X);
            if (distance == 7f)
                Assert.That(distance * MathF.Sin(angle), Is.EqualTo(0.25f).Within(1e-4f));
            else
                Assert.That(angle, Is.EqualTo(8f * MathF.PI / 180f).Within(1e-4f));
        }

        Assert.That(events.Count<AxeHit>(), Is.EqualTo(2));
        foreach (AxeHit hit in events.Of<AxeHit>())
        {
            Assert.That(hit.EnemyId, Is.EqualTo(snapshot.Enemies[0].Id));
            Assert.That(hit.Pass, Is.EqualTo(AxePass.Out));
            Assert.That(hit.Amount, Is.EqualTo(Damage));
        }
    }

    [TestCase(8f)]
    [TestCase(9f)]
    [TestCase(10f)]
    public void LiveRange_InclusiveForSelectionLaunchAndAcquireCount(float reach)
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(events);
        var snapshot = new WorldSnapshot(EnemyCapacity);
        player.Weapon.Range.Add(new Modifier(ModifierKind.Flat, reach - Range, this));
        EnemyAgent beyond = enemies.Registry.Spawn(Husk(), (reach + 0.001f) * Vector3.UnitZ);
        player.Targeter.Focus(beyond.Id);
        player.Tick(Dt, 0f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(-1));
        Assert.That(player.Weapon.IsSwinging, Is.False);
        Assert.That(player.Blackboard.EnemiesInAcquireRange, Is.Zero);

        EnemyAgent edge = enemies.Registry.Spawn(Husk(), new Vector3(0f, 20f, reach));
        player.Tick(Dt, Dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        player.Tick(Dt, 2f * Dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.FocusedTargetId, Is.EqualTo(beyond.Id));
        Assert.That(player.LastThrowTargetId, Is.EqualTo(edge.Id));
        Assert.That(player.Blackboard.EnemiesInAcquireRange, Is.EqualTo(1));
        Assert.That(player.Blackboard.EnemiesWithin6m, Is.Zero);
        Assert.That(player.Blackboard.EnemiesWithin8m, Is.EqualTo(reach == Range ? 1 : 0));
        Assert.That(axes.InFlight.Length, Is.EqualTo(2));
        foreach (Axe axe in axes.InFlight)
            Assert.That(axe.TurnPoint.Length(), Is.EqualTo(reach).Within(1e-4f));
    }

    [Test]
    public void LiveRange_RemovedDuringDraw_RedirectsPairToBaseRangeWhileFocusPersists()
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(events);
        var snapshot = new WorldSnapshot(EnemyCapacity);
        EnemyAgent focused = enemies.Registry.Spawn(Husk(), 10f * Vector3.UnitZ);
        EnemyAgent fallback = enemies.Registry.Spawn(Husk(), Range * Vector3.UnitX);
        player.Weapon.Range.Add(new Modifier(ModifierKind.Flat, 2f, this));
        player.Targeter.Focus(focused.Id);
        player.Tick(Dt, 0f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(focused.Id));
        Assert.That(player.Weapon.IsSwinging, Is.True);

        player.Weapon.Range.RemoveAll(this);
        player.Tick(Dt, Dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.FocusedTargetId, Is.EqualTo(focused.Id));
        Assert.That(player.LastThrowTargetId, Is.EqualTo(fallback.Id));
        Assert.That(player.Blackboard.EnemiesInAcquireRange, Is.EqualTo(1));
        Assert.That(axes.InFlight.Length, Is.EqualTo(2));
        foreach (Axe axe in axes.InFlight)
        {
            Assert.That(axe.TurnPoint.Length(), Is.EqualTo(Range).Within(1e-4f));
            Assert.That(Vector3.Distance(axe.TurnPoint, fallback.Position), Is.LessThan(0.26f));
        }
    }

    [TestCase("missing")]
    [TestCase("covered")]
    [TestCase("blocked")]
    [TestCase("moving")]
    [TestCase("removed")]
    [TestCase("zero")]
    [TestCase("negative")]
    [TestCase("overflow")]
    public void Draw_InvalidAtRelease_NoThrowOrChangeToLastTarget(string cause)
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(events);
        var snapshot = new WorldSnapshot(EnemyCapacity);
        EnemyAgent first = enemies.Registry.Spawn(Husk(), Vector3.UnitX);
        player.Tick(Dt, 0f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        player.Tick(Dt, Dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        int previous = player.LastThrowTargetId;
        Assert.That(previous, Is.EqualTo(first.Id));
        Assert.That(previous, Is.Positive);
        axes.Clear();
        enemies.Registry.Despawn(first.Id);
        player.Weapon.Range.Add(new Modifier(ModifierKind.Flat, 2f, this));
        EnemyAgent next = enemies.Registry.Spawn(Husk(), 9f * Vector3.UnitZ);
        player.Targeter.Focus(next.Id);
        player.Tick(Dt, 2f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(events.Count<PlayerAttacked>(), Is.EqualTo(2));
        switch (cause)
        {
            case "blocked":
                typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.IsVulnerable)).SetValue(next, false);
                break;
            case "missing":
                enemies.Registry.Despawn(next.Id);
                break;
            case "covered":
                next.Blackboard.IsBehindCover = true;
                break;
            case "moving":
                snapshot.MoveInput = Vector2.UnitX;
                break;
            case "removed":
                player.Weapon.Range.RemoveAll(this);
                break;
            case "zero":
                player.Weapon.Range.Base = -2f;
                break;
            case "negative":
                player.Weapon.Range.Base = -3f;
                break;
            case "overflow":
                player.Weapon.Range.Add(new Modifier(ModifierKind.PercentAdd, float.MaxValue, this));
                break;
        }

        player.Tick(Dt, 2f + Dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(axes.InFlight.Length, Is.Zero);
        Assert.That(player.LastThrowTargetId, Is.EqualTo(previous));
        if (cause == "blocked")
        {
            Assert.That(player.Blackboard.CurrentTargetId, Is.EqualTo(next.Id));
            Assert.That(player.Blackboard.IsTargetBlocked, Is.True);
        }

        if (cause == "removed")
        {
            Assert.That(player.Targeter.FocusedTargetId, Is.EqualTo(next.Id));
            Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(-1));
            Assert.That(player.Blackboard.EnemiesInAcquireRange, Is.Zero);
        }
    }

    [Test]
    public void LiveSelectionAndThrow_AllocateNothingAfterWarmup()
    {
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(new SilentEvents());
        var snapshot = new WorldSnapshot(EnemyCapacity);
        enemies.Registry.Spawn(Husk(100000f), 7f * Vector3.UnitZ);
        float now = 0f;
        AllocationAssert.None(() =>
        {
            for (int i = 0; i < 150; i++)
            {
                now += Dt;
                player.Tick(Dt, now, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
                axes.Tick(Dt, now, Vector3.Zero, player, enemies, null);
            }
        }, iterations: 50);
        Assert.That(player.LastThrowTargetId, Is.Positive);
    }

    [TestCase("active")]
    [TestCase("broken")]
    [TestCase("dead")]
    [TestCase("hidden")]
    [TestCase("covered")]
    [TestCase("untargetable")]
    [TestCase("outside")]
    public void Hierophant_FocusOverridesLiveWard_OnlyEligiblePriestKeepsPriority(string state)
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, _, _) = Build(events);
        EnemySystem enemies = OpenWard(player, events);
        EnemyAgent boss = enemies.Registry.Alive[0];
        EnemyAgent priest = enemies.Registry.Alive[1];
        EnemyAgent slinger = enemies.Registry.Alive[2];
        var snapshot = new WorldSnapshot(EnemyCapacity);
        snapshot.AddEnemy() = new EnemySense { Id = boss.Id, Position = Vector3.UnitX };
        snapshot.AddEnemy() = new EnemySense { Id = priest.Id, Position = 5f * Vector3.UnitZ };
        snapshot.AddEnemy() = new EnemySense { Id = slinger.Id, Position = -7f * Vector3.UnitX };
        enemies.Ingest(snapshot);
        Assert.That(enemies.ApplyDamage(boss.Id, 10f, 6f, player).Applied, Is.EqualTo(5f));

        snapshot.MoveInput = Vector2.UnitX;
        player.FocusAt(slinger.Position, enemies.Registry.Alive);
        player.Tick(Dt, 6f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(slinger.Id));
        player.ClearFocus();
        snapshot.MoveInput = Vector2.Zero;
        player.Tick(Dt, 6.01f, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(priest.Id));
        Assert.That(player.Weapon.IsSwinging, Is.True);

        switch (state)
        {
            case "broken":
                enemies.ApplyDamage(priest.Id, 1f, 6.02f, player);
                Assert.That(events.Of<HierophantWard>()[^1].Active, Is.False);
                Assert.That(enemies.ApplyDamage(boss.Id, 10f, 6.02f, player).Applied, Is.EqualTo(10f));
                break;
            case "dead":
                enemies.Execute(priest.Id, 6.02f, player);
                break;
            case "hidden":
                typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.IsHidden)).SetValue(priest, true);
                break;
            case "covered":
                priest.Blackboard.IsBehindCover = true;
                break;
            case "untargetable":
                typeof(EnemyAgent).GetProperty(nameof(EnemyAgent.IsVulnerable)).SetValue(priest, false);
                break;
            case "outside":
                snapshot.Enemies[1].Position = 8.001f * Vector3.UnitZ;
                enemies.Ingest(snapshot);
                break;
        }

        // A broken ward changes rank at the next selection. A lost target invalidates immediately.
        float dt = state == "broken" ? 0.1f : Dt;
        player.Tick(dt, 6.01f + dt, snapshot, enemies.Registry.Alive, Vector3.UnitZ);
        int expected = state == "active" ? priest.Id : boss.Id;
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(expected));
        Assert.That(player.LastThrowTargetId, Is.EqualTo(expected));
        Assert.That(events.Count<AxeThrown>(), Is.EqualTo(2));
    }

    private static EnemySystem OpenWard(PlayerCombat player, RecordingEvents events)
    {
        EnemySpec Body(string id) => new(new ContentId(id), new LocKey(id + ".name"),
            2000f, 2f, 3, 10, 20f, false, 12f, 3.2f, 1f, 0.8f, 40f, EnemyBehaviourKind.Static);
        EnemySpec body = Body("enemy.hierophant");
        var boss = new BossSpec(new ContentId("boss.hierophant"), body.Id,
            new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.66f) }, 1.5f);
        var catalog = new ContentCatalog(new[] { Character() },
            new[] { body, Body("enemy.jackal-priest"), Body("enemy.jackal") }, bosses: new[] { boss });
        var enemies = new EnemySystem(catalog, events, new FixedRandom(0.5f), new DepthScaling(Scalings.Design()),
            EnemyCapacity, (agent, _) => new HierophantBehaviour(agent, new HierophantStats()));
        EnemyAgent owner = enemies.SpawnBoss(boss.Id, Vector3.Zero);
        var behaviour = (HierophantBehaviour)((BossBehaviour)owner.Behaviour).Inner;
        var intents = new RecordingIntents();
        var projectiles = new ProjectileSystem(events, EnemyCapacity);
        float now = 0f;
        void Step(float dt)
        {
            now += dt;
            behaviour.Tick(new EnemyTickContext(dt, now, player, intents, events, projectiles, enemies));
        }

        owner.Blackboard.PlayerPosition = 20f * Vector3.UnitZ;
        Step(0f);
        Step(1.3f);
        owner.Blackboard.PlayerPosition = 2f * Vector3.UnitZ;
        Step(1.5f);
        Step(1f);
        Step(1.25f);
        Assert.That(events.Single<HierophantWard>().Active, Is.True);
        return enemies;
    }

    [TestCase(true, false)]
    [TestCase(true, true)]
    [TestCase(false, false)]
    public void Glassback_ShineAllowsAimAndLaunch_BlocksBothHitsAndLimitsBolts(bool shiningAtDraw, bool focus)
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, _, AxeSystem axes) = Build(events);
        var shine = new ShineSpec(0.5f, 2f, 1f, 4f, 12f, 2f, 6f, 14f, 0.8f, 0.3f, 0.4f);
        var spec = new EnemySpec(new ContentId("enemy.glassback"), new LocKey("enemy.glassback.name"),
            200f, 2.2f, 1, 4, 18f, false, 8f, 1.5f, 0.6f, 0.8f, 30f, EnemyBehaviourKind.Chaser, shine: shine);
        var catalog = new ContentCatalog(new[] { Character() }, new[] { spec, Husk() });
        var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), EnemyCapacity);
        EnemyAgent beetle = enemies.Spawn(spec.Id, 2f * Vector3.UnitZ);
        var chaser = (ChaserBehaviour)beetle.Behaviour;
        var projectiles = new ProjectileSystem(events, EnemyCapacity);
        var intents = new RecordingIntents();
        const float frame = 1f / 32f;
        var snapshot = new WorldSnapshot(EnemyCapacity) { Dt = frame, MoveInput = Vector2.UnitX };
        float now = 0f;
        void Step()
        {
            now += frame;
            enemies.Ingest(snapshot, now: now);
            intents.Clear();
            enemies.Tick(new EnemyTickContext(frame, now, player, intents, events, projectiles, enemies));
        }

        void Aim() => player.Tick(frame, now, snapshot, enemies.Registry.Alive, Vector3.UnitZ);

        // Being targeted triggers the glint. Keep moving so the first draw can be timed
        // on either side of the transition to shine.
        Aim();
        for (int i = 0; i < 32 && chaser.State != ChaserState.Glint; i++)
            Step();
        Assert.That(chaser.State, Is.EqualTo(ChaserState.Glint));
        for (int i = 0; i < 15; i++)
            Step();

        if (shiningAtDraw)
        {
            Step();
            Assert.That(chaser.State, Is.EqualTo(ChaserState.Shine));
            beetle.Blackboard.IsBehindCover = true;
            Aim();
            Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(-1));
            beetle.Blackboard.IsBehindCover = false;
            snapshot.PlayerPosition = -6.01f * Vector3.UnitZ;
            Aim();
            Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(-1));
            snapshot.PlayerPosition = Vector3.Zero;

            if (focus)
            {
                enemies.Spawn(EnemyId, -1.5f * Vector3.UnitZ);
                Aim();
                Assert.That(player.Targeter.CurrentTargetId, Is.Not.EqualTo(beetle.Id), "Shine gives no priority.");
                player.FocusAt(beetle.Position, enemies.Registry.Alive);
            }
        }

        snapshot.MoveInput = Vector2.Zero;
        Aim();
        Assert.That(player.Targeter.CurrentTargetId, Is.EqualTo(beetle.Id));
        Assert.That(player.Targeter.HasFocus, Is.EqualTo(focus));
        Assert.That(player.Targeter.IsCurrentBlocked, Is.False);
        Assert.That(player.Weapon.IsSwinging, Is.True);
        Assert.That(axes.InFlight.Length, Is.Zero);
        Step();
        Assert.That(chaser.State, Is.EqualTo(ChaserState.Shine));
        Aim();
        Assert.That(player.LastThrowTargetId, Is.EqualTo(beetle.Id));
        Assert.That(axes.InFlight.Length, Is.EqualTo(2));
        float hp = beetle.Health.Current;
        axes.Tick(0.125f, now, Vector3.Zero, player, enemies, null);
        Assert.That(events.Count<AxeHit>(), Is.EqualTo(2));
        foreach (AxeHit hit in events.Of<AxeHit>())
            Assert.That(hit.Amount, Is.Zero);
        Step();
        Assert.That(events.Count<EnemyReflected>(), Is.EqualTo(1));
        Assert.That(events.Count<ProjectileFired>(), Is.EqualTo(1));
        for (int i = 0; i < 12; i++)
            Step();
        enemies.ApplyHeroDamage(beetle.Id, Damage, now, player); // 0.375 seconds since the bolt
        Step();
        Assert.That(events.Count<EnemyReflected>(), Is.EqualTo(1));
        enemies.ApplyHeroDamage(beetle.Id, Damage, now, player); // 0.40625 seconds
        Step();
        Assert.That(chaser.State, Is.EqualTo(ChaserState.Shine));
        Assert.That(events.Count<EnemyReflected>(), Is.EqualTo(2));
        Assert.That(events.Count<ProjectileFired>(), Is.EqualTo(2));
        Assert.That(beetle.Health.Current, Is.EqualTo(hp));
    }

    [Test]
    public void Carry_ModifierPastTwo_StaysTwo()
    {
        (_, PlayerStats stats, _, AxeSystem axes) = Build(new RecordingEvents());
        stats.AxeCarry.Base = 5f;
        axes.Clear();

        Assert.That(axes.InHand, Is.EqualTo(AxeSystem.MaxCarry));
        Assert.That(axes.TryThrowPair(Vector3.Zero, Vector3.UnitZ, Damage, 0f), Is.EqualTo(2));
    }

    [Test]
    public void ThrowPair_TwoInHand_BothFlySpread()
    {
        var events = new RecordingEvents();
        (_, _, _, AxeSystem axes) = Build(events);

        Assert.That(axes.TryThrowPair(Vector3.Zero, 3f * Vector3.UnitZ, Damage, 0f), Is.EqualTo(2));

        IReadOnlyList<AxeThrown> thrown = events.Of<AxeThrown>();
        Assert.That(thrown, Has.Count.EqualTo(2));
        float spread = MathF.Asin(AxeSystem.PairCloseOffset / 3f);
        float side = Range * MathF.Sin(spread);
        float ahead = Range * MathF.Cos(spread);
        Assert.That(MathF.Abs(thrown[0].TurnPoint.X), Is.EqualTo(side).Within(1e-4f));
        Assert.That(thrown[0].TurnPoint.X, Is.EqualTo(-thrown[1].TurnPoint.X).Within(1e-4f));
        Assert.That(thrown[0].TurnPoint.Z, Is.EqualTo(ahead).Within(1e-4f));
        Assert.That(thrown[1].TurnPoint.Z, Is.EqualTo(ahead).Within(1e-4f));
        Assert.That(axes.InHand, Is.Zero);
    }

    [Test]
    public void ThrowPair_FarTarget_BothHitIt()
    {
        var events = new RecordingEvents();
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(events);
        EnemyAgent frog = enemies.Registry.Spawn(Husk(100000f), new Vector3(0f, 0f, 7f));

        Assert.That(axes.TryThrowPair(Vector3.Zero, frog.Position, Damage, 0f), Is.EqualTo(2));
        IReadOnlyList<AxeThrown> thrown = events.Of<AxeThrown>();
        float now = 0f;
        while (events.Count<AxeTurned>() < 2 && now < 5f)
        {
            now += Dt;
            axes.Tick(Dt, now, Vector3.Zero, player, enemies, null);
        }

        int outHits = 0;
        foreach (AxeHit hit in events.Of<AxeHit>())
        {
            if (hit.Pass == AxePass.Out && hit.EnemyId == frog.Id)
            {
                outHits++;
            }
        }

        Assert.That(thrown, Has.Count.EqualTo(2));
        Assert.That(outHits, Is.EqualTo(2), "Both axes reach the Frog on the way out.");
    }

    [Test]
    public void ThrowPair_FarTarget_LinesPassWithinOffset()
    {
        var events = new RecordingEvents();
        (_, _, _, AxeSystem axes) = Build(events);
        Vector3 hand = new(1f, 0f, -2f);
        Vector3 target = hand + new Vector3(4.2f, 0.7f, 5.6f);

        axes.TryThrowPair(hand, target, Damage, 0f);

        foreach (AxeThrown thrown in events.Of<AxeThrown>())
        {
            var from = new Vector2(thrown.From.X, thrown.From.Z);
            Vector2 line = Vector2.Normalize(new Vector2(thrown.TurnPoint.X, thrown.TurnPoint.Z) - from);
            Vector2 toTarget = new Vector2(target.X, target.Z) - from;
            float off = MathF.Abs((line.X * toTarget.Y) - (line.Y * toTarget.X));
            Assert.That(off, Is.LessThanOrEqualTo(AxeSystem.PairCloseOffset + 1e-4f));
            Assert.That(off, Is.EqualTo(AxeSystem.PairCloseOffset).Within(1e-3f), "Spread, not stacked.");
        }
    }

    [Test]
    public void ThrowPair_NearTarget_KeepsFullSpread()
    {
        var events = new RecordingEvents();
        (_, _, _, AxeSystem axes) = Build(events);

        axes.TryThrowPair(Vector3.Zero, 0.2f * Vector3.UnitZ, Damage, 0f);

        float spread = AxeSystem.PairSpreadDegrees * MathF.PI / 180f;
        foreach (AxeThrown thrown in events.Of<AxeThrown>())
        {
            float angle = MathF.Atan2(MathF.Abs(thrown.TurnPoint.X), thrown.TurnPoint.Z);
            Assert.That(angle, Is.EqualTo(spread).Within(1e-4f));
        }
    }

    [Test]
    public void ThrowPair_OneInHand_FliesStraight()
    {
        var events = new RecordingEvents();
        (_, PlayerStats stats, _, AxeSystem axes) = Build(events);
        stats.AxeCarry.Base = 1f;
        axes.Clear();

        Assert.That(axes.TryThrowPair(Vector3.Zero, 3f * Vector3.UnitZ, Damage, 0f), Is.EqualTo(1));
        Assert.That(events.Single<AxeThrown>().TurnPoint, Is.EqualTo(Range * Vector3.UnitZ));
        Assert.That(axes.TryThrowPair(Vector3.Zero, Vector3.UnitZ, Damage, 0f), Is.Zero, "Nothing left in hand.");
    }

    [Test]
    public void ThrowPair_CloseTarget_TurnsAtFullRange()
    {
        var events = new RecordingEvents();
        (_, _, _, AxeSystem axes) = Build(events);
        Vector3 hand = new(1f, 0f, 1f);

        axes.TryThrowPair(hand, hand + (0.5f * Vector3.UnitX), Damage, 0f);

        foreach (AxeThrown thrown in events.Of<AxeThrown>())
        {
            Assert.That(Vector3.Distance(thrown.From, thrown.TurnPoint), Is.EqualTo(Range).Within(1e-4f));
        }
    }

    [Test]
    public void OneAxeHome_NoSwing()
    {
        // Aim close for the full 8° spread, then move the hand 6 m sideways. The axes still
        // travel the full 20 m, leaving a measurable window with exactly one axe home.
        var events = new RecordingEvents();
        RunSession session = Session(events, Character(range: 20f), Vector3.UnitZ, out WorldSnapshot snapshot);
        TickUntil(session, snapshot, () => events.Count<AxeThrown>() == 2, 1f);
        snapshot.PlayerPosition = new Vector3(6f, 0f, 0f);

        int swingsAtThrow = events.Count<PlayerAttacked>();
        int ticksWithOneHome = 0;
        for (int i = 0; i < 600 && events.Count<AxeCaught>() < 2; i++)
        {
            session.Tick(snapshot);
            if (events.Count<AxeCaught>() == 1)
            {
                ticksWithOneHome++;
                Assert.That(events.Count<PlayerAttacked>(), Is.EqualTo(swingsAtThrow), "No swing with one axe home.");
            }
        }

        Assert.That(ticksWithOneHome, Is.GreaterThan(5), "The fixture really had one axe home for a while.");
        TickUntil(session, snapshot, () => events.Count<AxeThrown>() == 4, 0.1f);
        Assert.That(events.Count<PlayerAttacked>(), Is.EqualTo(swingsAtThrow + 1), "Both home, he throws again.");
    }

    [Test]
    public void Cadence_Base_OneThrowPer1_2s()
    {
        AssertCadence(swiftHands: false, expected: 1.2f);
    }

    [Test]
    public void Cadence_SwiftHands_OneThrowPerSecond()
    {
        AssertCadence(swiftHands: true, expected: 1f);
    }

    [Test]
    public void Pace_PlusTwentyPercent_FlightTwentyPercentFaster()
    {
        (PlayerCombat player, PlayerStats stats, EnemySystem enemies, AxeSystem axes) = Build(new RecordingEvents());
        Assert.That(axes.PaceFactor, Is.EqualTo(1f).Within(1e-5f));

        stats.Resolve(PlayerStat.FireRate).Base = Rate * 1.2f;
        Assert.That(axes.PaceFactor, Is.EqualTo(1.2f).Within(1e-5f));
        axes.TryThrowPair(Vector3.Zero, Vector3.UnitZ, Damage, 0f);
        axes.Tick(0.1f, 0.1f, Vector3.Zero, player, enemies, null);

        float travelled = axes.InFlight[0].Position.Length();
        Assert.That(travelled, Is.EqualTo(Speed * 1.2f * 0.1f).Within(1e-4f));
    }

    [TestCase(1f)]
    [TestCase(1.2f)]
    [TestCase(2f)]
    [TestCase(3.5f)]
    public void Pace_BothBackBeforeNextThrow(float bonus)
    {
        (PlayerCombat player, PlayerStats stats, EnemySystem enemies, AxeSystem axes) = Build(new RecordingEvents());
        Stat fireRate = stats.Resolve(PlayerStat.FireRate);
        fireRate.Base = Rate * bonus;
        float interval = 1f / fireRate.Value;

        axes.TryThrowPair(Vector3.Zero, Vector3.UnitZ, Damage, 0f);
        float now = 0f;
        while (axes.InHand < AxeSystem.MaxCarry && now < 10f)
        {
            now += Dt;
            axes.Tick(Dt, now, Vector3.Zero, player, enemies, null);
        }

        Assert.That(axes.InHand, Is.EqualTo(AxeSystem.MaxCarry));
        Assert.That(now, Is.LessThan(interval), $"Home at {now:F2} s, the next throw is due at {interval:F2} s.");
    }

    [Test]
    public void Moving_NoThrow_AxesStillReturn()
    {
        var events = new RecordingEvents();
        RunSession session = Session(events, Character(), new Vector3(0f, 0f, 5f), out WorldSnapshot snapshot);
        TickUntil(session, snapshot, () => events.Count<AxeThrown>() == 2, 1f);

        snapshot.MoveInput = Vector2.UnitX;
        snapshot.PlayerVelocity = 5f * Vector3.UnitX;
        for (int i = 0; i < 300; i++)
        {
            snapshot.PlayerPosition += snapshot.PlayerVelocity * Dt;
            session.Tick(snapshot);
        }

        Assert.That(events.Count<AxeCaught>(), Is.EqualTo(2), "Both came home to the moving hand.");
        Assert.That(events.Count<AxeThrown>(), Is.EqualTo(2), "And none left while he moved.");
    }

    [Test]
    public void Dps_StandingFrog_TwoThrowsKill()
    {
        (PlayerCombat player, _, EnemySystem enemies, AxeSystem axes) = Build(new RecordingEvents());
        EnemyAgent frog = enemies.Registry.Spawn(Husk(36f), new Vector3(0f, 0f, 3f));
        float now = 0f;

        for (int throws = 1; throws <= 2; throws++)
        {
            Assert.That(axes.TryThrowPair(Vector3.Zero, frog.Position, Damage, now), Is.EqualTo(2));
            while (axes.InFlight.Length > 0)
            {
                now += Dt;
                axes.Tick(Dt, now, Vector3.Zero, player, enemies, null);
            }

            Assert.That(frog.IsAlive, Is.EqualTo(throws == 1), $"After throw {throws}.");
        }
    }

    private static void AssertCadence(bool swiftHands, float expected)
    {
        var events = new RecordingEvents();
        RunSession session = Session(events, Character(), new Vector3(0f, 0f, 5f), out WorldSnapshot snapshot, swiftHands);
        var throwTimes = new List<float>();
        int thrown = 0;
        for (int i = 0; i < 700; i++)
        {
            session.Tick(snapshot);
            if (events.Count<AxeThrown>() > thrown)
            {
                Assert.That(events.Count<AxeThrown>() - thrown, Is.EqualTo(2), "The pair leaves together.");
                thrown = events.Count<AxeThrown>();
                throwTimes.Add(session.State.Time);
            }
        }

        Assert.That(throwTimes, Has.Count.GreaterThanOrEqualTo(4));
        for (int i = 1; i < throwTimes.Count; i++)
        {
            Assert.That(throwTimes[i] - throwTimes[i - 1], Is.EqualTo(expected).Within(Dt * 1.5f), $"Gap {i}.");
        }
    }

    private static void TickUntil(RunSession session, WorldSnapshot snapshot, Func<bool> done, float seconds)
    {
        for (int i = 0; i < seconds / Dt && !done(); i++)
        {
            session.Tick(snapshot);
        }

        Assert.That(done(), Is.True, "The fixture reached its condition.");
    }

    private static RunSession Session(
        RecordingEvents events, CharacterSpec character, Vector3 enemyAt, out WorldSnapshot snapshot, bool swiftHands = false)
    {
        SkillSpec swift = SwiftHands();
        SkillSpec other = Filler("skill.test.other");
        SkillSpec third = Filler("skill.test.third");
        var tree = new SkillTreeSpec(new ContentId("tree.test.beastmaster"), character.Id, new[]
        {
            Branch("tree.test.a", swift.Id),
            Branch("tree.test.b", other.Id),
            Branch("tree.test.c", third.Id),
        });
        var catalog = new ContentCatalog(new[] { character }, new[] { Husk(100000f) }, new[] { Mode() },
            new[] { swift, other, third }, new[] { tree });

        const int seed = 99;
        var random = new FixedRandom(seed);
        var session = new RunSession(catalog, random, events, new RecordingIntents(),
            new RunRecorder(random, new FixedClock(default), events), EnemyCapacity, EnemyCapacity, 8);
        RunSnapshot? restore = swiftHands
            ? new RunSnapshot(RunSnapshot.CurrentVersion, ModeId, CharacterId, seed, 1,
                new RandomState(0, 0, 0, 0, 0), 100f, 0f, 0f, default, 2, 0f, 0,
                new[] { swift.Id }, new ContentId[SkillRunner.MaxManualSlots], default,
                Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>())
            : null;
        session.Start(new RunConfig(ModeId, CharacterId, seed, 1,
            new SpawnPlan(new[] { new SpawnPlan.Entry(EnemyId, enemyAt) }), restore));

        snapshot = new WorldSnapshot(EnemyCapacity) { Dt = Dt };
        snapshot.AddEnemy() = new EnemySense
        {
            Id = events.Single<EnemySpawned>().Id,
            Position = enemyAt,
            HasLineOfSight = true,
        };
        return session;
    }

    private static (PlayerCombat, PlayerStats, EnemySystem, AxeSystem) Build(IDomainEvents events)
    {
        CharacterSpec character = Character();
        var player = new PlayerCombat(character, events, new RecordingIntents(), EnemyCapacity);
        var motor = new PlayerMotor(character.Movement, Vector3.UnitZ);
        var stats = new PlayerStats(player, motor, new LevelTracker(Scalings.Xp(), events));
        var enemies = new EnemySystem(Catalog(), events, new FixedRandom(), new DepthScaling(Scalings.Design()), EnemyCapacity);
        var axes = new AxeSystem(events, stats, character.Weapon);
        // Mirror RunSession's internal wiring without exposing the live system to game views.
        typeof(PlayerCombat).GetProperty("Axes", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, axes);
        return (player, stats, enemies, axes);
    }

    /// <summary>The shipped Beastmaster's weapon numbers (Beastmaster.asset).</summary>
    private static CharacterSpec Character(float range = Range) => new(
        CharacterId, new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"),
        100f, new MovementSpec(5f, 0.06f, 0.08f, 720f), new TargetingSpec(Range, 3f, 2f, 1f, 1.5f, 0.1f),
        new WeaponSpec(WeaponKind.ReturningAxe, Damage, Rate, range, 360f, 0f,
            shotRadius: 0.5f, firesWhileMoving: false, axeSpeed: Speed, axeCarry: 2, axeHitsPerPass: 3),
        new FocusSpec(0.4f, 1f, 1f),
        new MovementSkillSpec(MovementSkillKind.Charge, 6f, 0.22f, 2.5f, 0.15f, 0f, 0f, 0.05f),
        null, 0.5f);

    private static SkillSpec SwiftHands() => new(SwiftHandsId, new LocKey("skill.beastmaster.swift-hands.name"),
        new LocKey("skill.beastmaster.swift-hands.description"), SkillKind.Passive,
        new IEffect[] { new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, 0.2f) });

    private static SkillSpec Filler(string id) => new(new ContentId(id), new LocKey("skill.test.name"),
        new LocKey("skill.test.desc"), SkillKind.Passive,
        new IEffect[] { new ModifyStat(PlayerStat.MaxHp, ModifierKind.Flat, 1f) });

    private static SkillBranchSpec Branch(string id, ContentId node) =>
        new(new LocKey(id), new IReadOnlyList<ContentId>[] { new[] { node } });

    private static EnemySpec Husk(float hp = 100f) => new(
        EnemyId, new LocKey("enemy.husk.name"), hp, 3.5f, 1, threatCost: 4, xpValue: 12f,
        isElite: false, 8f, 1.2f, 0.4f, 0.6f, aggroRange: 30f, EnemyBehaviourKind.Static);

    private static ModeSpec Mode() => new(ModeId, new LocKey("mode.descent.name"), 1, true, 0,
        Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>());

    private static ContentCatalog Catalog() => new(new[] { Character() }, new[] { Husk() }, new[] { Mode() });
}
