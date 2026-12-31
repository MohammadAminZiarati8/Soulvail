using System;
using System.Collections.Generic;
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
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;
using static Soulvail.Core.Ai.ArenaEnemyRuntime;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private void StartWithClosedGates(ArenaSnapshot opening)
    {
        var original = _catalog;
        try
        {
            var settings = ArenaBalance.Initial();
            for (int i = 0; i < settings.Modifiers.Length; i++)
                settings.Modifiers[i].Gate = settings.Modifiers[i].Gate with { Enabled = false };
            settings.Effects = settings.Effects with { ShieldHp = 29 };
            _catalog = ArenaDiskTests.WithBalance(original, settings);
            Assert.False(_catalog.Mode(ArenaSnapshot.Mode).Balance.Modifiers.Any(m => m.Gate.Enabled));
            Start(opening.Seed, opening: opening);
        }
        finally
        {
            _catalog = original;
        }
    }

    private ArenaSnapshot ArmorOpening(float reduction = 25, float threshold = 50,
        ArenaObjective objective = ArenaObjective.Normal)
    {
        var original = _catalog;
        var settings = ArenaBalance.Initial();
        settings.Bands[1].ChancePercent = 100;
        settings.Modifiers[2].Gate = settings.Modifiers[2].Gate with { Enabled = false };
        settings.Modifiers[1].Gate = settings.Modifiers[1].Gate with { Enabled = false };
        settings.Effects = settings.Effects with { ArmorReduction = reduction, ArmorBreakHp = threshold };
        ArenaSnapshot opening;
        try
        {
            _catalog = ArenaDiskTests.WithBalance(original, settings);
            opening = Reach(11, objective, p => p.Modifiers.Count == 1 && p.Modifiers[0].Ordinal == 1);
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        Until(() => State.ArenaEnemyId(1) > 0);
        _world.HostileClaims = opening.Plan.Cap - 1;
        Assert.AreEqual(opening.Plan.Modifiers[0], Member(1).ArenaBinding.Value.Modifier);
        return opening;
    }

    [Test]
    public void ArmorProductionSuccessorOfAnUnmodifiedOpening()
    {
        var original = _catalog;
        ArenaSnapshot opening;
        try
        {
            _catalog = ArenaDiskTests.WithTestModifiers(original, ArenaBalance.Initial());
            opening = Reach(11, ArenaObjective.Normal);
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        Assert.AreEqual(1, opening.Seed);
        // Keep the original Armored-only successor as a control for the mixed pool.
        try
        {
            var settings = ArenaBalance.Initial();
            settings.Modifiers[1].Gate = settings.Modifiers[1].Gate with { Enabled = false };
            settings.Modifiers[2].Gate = settings.Modifiers[2].Gate with { Enabled = false };
            _catalog = ArenaDiskTests.WithBalance(original, settings);
            Start(opening.Seed, opening: opening);
        }
        finally
        {
            _catalog = original;
        }
        Assert.IsEmpty(State.FreezeArenaPlan().Modifiers);
        _combat.Weapon.FireRate.Base = 0;
        for (int i = 0; i < 1000 && !_run.OpeningRecorder.NeedsCapture; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        var rest = Accept();
        var assignment = rest.Plan.Modifiers.Single();
        Assert.AreEqual((12, 9, new ArenaPlan.Armored(.25f, .5f)),
            (rest.Plan.Wave, assignment.Ordinal, (ArenaPlan.Armored)assignment.Effect));
        var next = Admit();
        Assert.AreSame(rest.Plan, next.Plan);
        Until(() => State.ArenaEnemyId(9) > 0);
        var target = Member(9);
        Assert.AreEqual("enemy.scorpion", target.Spec.Id.Value);
        Assert.AreEqual(assignment, target.ArenaBinding.Value.Modifier);
        Assert.AreEqual(15, _enemies.ApplyHeroDamage(target.Id, 20, State.Time, _combat).ToHp);
    }

    private EnemyAgent AtHealth(float max, float current)
    {
        var actor = Member(1);
        actor.Health.MaxHp.RemoveAll();
        actor.Health.MaxHp.Base = max;
        actor.Health.Reset();
        actor.Health.ApplyDamage(max - current, State.Time);
        Assert.AreEqual(current, actor.Health.Current);
        return actor;
    }

    [TestCase(100, 100, 20, 15, false)]
    [TestCase(100, 100, 80, 60, true)]
    [TestCase(100, 80, 40, 30, true)]
    [TestCase(100, 50, 4, 4, true)]
    [TestCase(100, 50.000004f, 4, 3, true)]
    [TestCase(100, 49.999996f, 4, 4, true)]
    [TestCase(83.5f, 42.875f, 1.5f, 1.125f, true)]
    [TestCase(100, 100, 100000, 100, true)]
    public void ArmorUsesStrictPreHitHpAndOneWholeHit(float max, float hp, float amount, float expected, bool broken)
    {
        var opening = ArmorOpening();
        var actor = AtHealth(max, hp);
        int id = actor.Id, breaks = 0, events = 0;
        var cursors = _random.Capture();
        using var armor = _hub.Subscribe<ArmorHit>(e => { if (e.Broken) breaks++; });
        using var damage = _hub.Subscribe<EnemyDamaged>(e => events++);
        var result = _enemies.ApplyHeroDamage(id, amount, State.Time, _combat);
        Assert.AreEqual(expected, result.ToHp);
        Assert.AreEqual(hp - expected, actor.Health.Current);
        Assert.AreEqual(broken ? 1 : 0, breaks);
        Assert.AreEqual(1, events);
        Assert.AreEqual(max, actor.Health.MaxHp.Value);
        if (result.Killed)
        {
            Assert.IsNull(actor.ArenaBinding);
            Kill(id);
            Step();
            Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
            Assert.AreEqual(opening.Totals.Damage + hp, State.ArenaTotals.Damage);
            Assert.AreEqual(1, events);
        }
        else
        {
            Assert.AreEqual(broken, actor.ArenaBinding.Value.ArmorBroken);
            actor.Health.Heal(20);
            Assert.Greater(actor.Health.Current, max / 2);
            Assert.AreEqual(broken ? 8 : 6, _enemies.ApplyDamage(id, 8, State.Time, _combat).ToHp);
            actor.Health.Heal(max);
            Assert.AreEqual(max, actor.Health.Current);
            Assert.AreEqual(broken, actor.ArenaBinding.Value.ArmorBroken);
            Assert.AreEqual(broken ? 80 : 60, _enemies.ApplyHeroDamage(id, 80, State.Time, _combat).ToHp);
        }
        Assert.AreEqual(1, breaks);
        Assert.AreEqual(cursors, _random.Capture());
    }

    [Test]
    public void ArmorNativeScalingGrantsAndImmunity()
    {
        ArmorOpening(20, 60);
        var actor = AtHealth(100, 100);
        int id = actor.Id;
        var hits = new List<Hit>();
        var pulses = new List<ArmorHit>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        using var armor = _hub.Subscribe<ArmorHit>(pulses.Add);
        actor.Health.SetExternalInvulnerable(true);
        Assert.True(_enemies.ApplyGuardPiercingDamage(id, 500, State.Time, _combat).Blocked);
        Assert.True(_enemies.ApplyHeroDamage(id, 500, State.Time, _combat).Blocked);
        actor.Health.SetExternalInvulnerable(false);
        Kill(-1);
        _enemies.ApplyDamage(id, 0, State.Time, _combat);
        _enemies.ApplyDamage(id, -1, State.Time, _combat);
        Assert.IsEmpty(hits);
        actor.Health.GrantShield(10, this);
        actor.DamageTaken.Base = .5f;
        _enemies.ApplyDamage(id, 10, State.Time, _combat);
        Assert.AreEqual(4, hits.Single().GrantedAbsorbed);
        Assert.IsEmpty(pulses);
        actor.DamageTaken.Base = 1.25f;
        Assert.AreEqual(40, _enemies.ApplyGuardPiercingDamage(id, 46, State.Time, _combat).ToHp);
        Assert.AreEqual(60, actor.Health.Current);
        Assert.True(pulses.Single().Broken);
        Assert.True(hits[1].Pierce);
        Assert.AreEqual(5, _enemies.ApplyDamageFrom(id, 4, State.Time, _combat, Vector3.Zero).ToHp);
        Assert.AreEqual(DamageOwner.Pet, hits[2].Source);
        Assert.AreEqual(1, pulses.Count);
    }

    [Test]
    public void ArmorPoisonProjectilePetAndExecutionShareOwnership()
    {
        var opening = ArmorOpening();
        var actor = Member(1);
        float hp = actor.Health.Current;
        Assert.AreEqual(actor.Spec.MaxHp * 1.3f, hp);
        int id = actor.Id;
        var hits = new List<Hit>();
        var deaths = new List<EnemyDeath>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        _enemies.Poison(id, 4, 1);
        for (int i = 0; i < 4; i++)
            Step();
        Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), 0,
            actor.Position + Vector3.UnitX, actor.Position, 10, .1f, 4, ShotSide.AtEnemies), State.Time);
        Step();
        _enemies.ApplyDamageFrom(id, 4, State.Time, _combat, Vector3.Zero);
        CollectionAssert.AreEqual(new[] { 1.5f, 3f, 3f }, hits.Select(h => h.Result.ToHp));
        Assert.AreEqual(DamageOwner.Pet, hits[2].Source);
        Assert.AreEqual(hp - 7.5f, actor.Health.Current);
        Assert.True(_enemies.Execute(id, State.Time, _combat).Killed);
        Assert.True(hits.Last().Execute);
        Assert.False(deaths.Single().Binding.Value.ArmorBroken);
        Assert.AreEqual(3, deaths.Single().Binding.Value.ArmorSequence);
        Kill(id);
        Step();
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + hp, State.ArenaTotals.Damage, .001);
    }

    [Test]
    public void ArmorRepairAndInterruptedOpeningHaveDifferentLifetimes()
    {
        var opening = ArmorOpening();
        var actor = Member(1);
        float hp = actor.Health.Current;
        var before = _random.Capture();
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        _enemies.ApplyDamage(actor.Id, 4, State.Time, _combat);
        for (int i = 0; i < 3; i++)
        {
            var owner = actor.ArenaBinding.Value;
            var remaining = actor.Health.Current;
            Step(owner.Id);
            float lost = State.Time;
            Assert.Zero(State.ArenaEnemyId(1));
            var summon = _enemies.SpawnSummon(actor.Spec.Id, Vector3.Zero);
            Assert.AreSame(actor, summon);
            Assert.IsNull(summon.ArenaBinding);
            _enemies.Despawn(summon.Id);
            Until(() => State.ArenaEnemyId(1) > 0);
            actor = Member(1);
            Assert.GreaterOrEqual(State.Time - lost, 1);
            Assert.Greater(actor.Id, owner.Id);
            Assert.AreEqual(owner with { Id = actor.Id }, actor.ArenaBinding.Value);
            Assert.AreEqual(remaining, actor.Health.Current);
            Kill(owner.Id);
            Assert.AreEqual(i == 0 ? 3 : 4, _enemies.ApplyDamage(actor.Id, 4, State.Time, _combat).ToHp);
            if (i == 0)
                _enemies.ApplyGuardPiercingDamage(actor.Id, hp * .65f, State.Time, _combat);
            Assert.True(actor.ArenaBinding.Value.ArmorBroken);
            actor.Health.Heal(hp);
        }
        Assert.IsEmpty(deaths);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        Assert.AreEqual(before, _random.Capture());
        Stop();
        Start(opening.Seed, opening: opening);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(1) > 0);
        var fresh = Member(1);
        Assert.AreEqual(hp, fresh.Health.Current);
        Assert.False(fresh.ArenaBinding.Value.ArmorBroken);
        Assert.Zero(fresh.ArenaBinding.Value.ArmorSequence);
        Assert.AreEqual(opening.Totals.Damage, State.ArenaTotals.Damage);
        Assert.AreEqual(before, _random.Capture());
    }

    [Test]
    public void ArmorSameStepKillUsesLastSourceAndPaysOneShare()
    {
        var opening = ArmorOpening();
        int id = Member(1).Id;
        float hp = Member(1).Health.Current;
        var grants = new List<float>();
        var deaths = new List<EnemyDeath>();
        var pulses = new List<ArmorHit>();
        using var xp = _hub.Subscribe<XpChanged>(e => grants.Add(e.Gained));
        using var watch = _hub.Subscribe<ArmorHit>(pulses.Add);
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float before = State.PlayerHp;
        Assert.AreEqual(.75f * hp, _enemies.ApplyHeroDamage(id, hp, State.Time, _combat).ToHp);
        Assert.True(_enemies.ApplyDamageFrom(id, 999, State.Time, _combat, Vector3.Zero).Killed);
        Pierce(id);
        Assert.True(pulses.Single().Broken);
        Assert.AreEqual((id, DamageOwner.Pet), (deaths.Single().Id, deaths.Single().Source));
        Step();
        Step();
        var allocation = new ArenaXpAllocation(_catalog);
        allocation.Allocate(opening.Plan.Arrivals.ToArray(), opening.Plan.Objective,
            new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp).Budget(11, false));
        Assert.AreEqual(allocation.Share(1), grants.Single());
        Assert.AreEqual(before + 4, State.PlayerHp);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + hp, State.ArenaTotals.Damage, .001);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ArmorSurvivalRetiresWithoutABreakOrKill(bool broken)
    {
        var opening = ArmorOpening(objective: ArenaObjective.Survival);
        var actor = Member(1);
        _blocked = true;
        _combat.Health.SetExternalInvulnerable(true);
        var pulses = new List<ArmorHit>();
        int kills = 0, poses = 0;
        using var armor = _hub.Subscribe<ArmorHit>(pulses.Add);
        using var death = _hub.Subscribe<EnemyDied>(_ => kills++);
        using var pose = _hub.Subscribe<ArenaSurvivorLeaving>(_ => poses++);
        if (broken)
            _enemies.ApplyDamage(actor.Id, actor.Health.Current, State.Time, _combat);
        Assert.AreEqual(broken, actor.ArenaBinding.Value.ArmorBroken);
        Until(() => State.ArenaPhase == ArenaRunPhase.Rest);
        Assert.IsNull(actor.ArenaBinding);
        Assert.AreEqual((0, 1, broken ? 1 : 0), (kills, poses, pulses.Count));
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
    }

    [Test]
    public void ArmorWarmDamageAndBreak()
    {
        ArmorOpening();
        var actor = Member(1);
        int id = actor.Id, pass = 0;
        var cues = new ArenaCues(_run);
        using var watch = _hub.Subscribe<ArmorHit>(cues.OnArmorHit);
        Assert.True(cues.Bind(id));
        bool broken = false;
        void HitAndHeal()
        {
            _enemies.ApplyDamage(id, 1, State.Time, _combat);
            actor.Health.Heal(1);
            broken = actor.ArenaBinding.Value.ArmorBroken;
            cues.Read(0, out _);
        }
        AllocationAssert.None(HitAndHeal);
        Assert.False(broken);
        Assert.True(cues.Read(0, out var sparks));
        Assert.AreEqual(ArenaCues.Pulse.Spark, sparks.Pulse);
        AllocationAssert.None(() =>
        {
            if (pass++ != 0)
                _enemies.ApplyDamage(id, actor.Health.Current, State.Time, _combat);
            HitAndHeal();
        }, 1);
        Assert.True(broken);
        AllocationAssert.None(HitAndHeal);
        Assert.AreEqual(10003, actor.ArenaBinding.Value.ArmorSequence);
        Assert.True(cues.Read(0, out var fragments));
        Assert.AreEqual(ArenaCues.Pulse.Break, fragments.Pulse);
        AllocationAssert.None(() =>
        {
            cues.Release(id);
            cues.Clear();
            cues.Bind(id);
            cues.Read(0, out _);
        });
        Assert.True(cues.Read(0, out var bare));
        Assert.AreEqual(new ArenaCues.Frame(id, default, false, ArenaCues.Pulse.None, 0), bare);
    }
}
