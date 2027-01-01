using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;
using static Soulvail.Core.Ai.ArenaEnemyRuntime;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private ArenaEnemyRuntime Runtime =>
        (ArenaEnemyRuntime)typeof(EnemySystem).GetProperty("Arena", Internal).GetValue(_enemies);

    private void Observe<T>(string name, T callback) =>
        typeof(ArenaEnemyRuntime).GetProperty(name, Internal).SetValue(Runtime, callback);

    private ArenaSnapshot ModifiedOpening(ArenaObjective card = ArenaObjective.Normal, string body = null)
    {
        var original = _catalog;
        var settings = ArenaBalance.Initial();
        settings.Bands[1].ChancePercent = 100;
        if (body != null)
            settings.Modifiers[1].Eligible = new[] { new ArenaBalance.Eligibility(new ContentId(body)) };
        settings.Effects = settings.Effects with { HasteMove = 12 };
        ArenaSnapshot opening;
        try
        {
            _catalog = ArenaDiskTests.WithTestModifiers(original, settings, "modifier.haste");
            opening = Reach(11, card, p => p.Modifiers.Count == 1 &&
                (body == null ? p.Modifiers[0].Ordinal == 1 : p.Arrivals[p.Modifiers[0].Ordinal - 1].Group == 1));
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        Assert.AreEqual(8, original.Mode(ArenaSnapshot.Mode).Balance.Modifiers.Count);
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        int ordinal = opening.Plan.Modifiers[0].Ordinal;
        Until(() => State.ArenaEnemyId(ordinal) > 0);
        Assert.AreEqual(new ArenaPlan.Modifier(ordinal, new ContentId("modifier.haste"), new ArenaPlan.Haste(.12f)),
            Member(ordinal).ArenaBinding.Value.Modifier);
        Assert.Zero(Member(ordinal).ArenaBinding.Value.ActiveSeconds);
        return opening;
    }

    [Test]
    public void RuntimeBindsThreeFrozenAssignmentsAcrossGroupsAndReusesOrdinaryBodies()
    {
        var original = _catalog;
        ArenaSnapshot opening;
        try
        {
            _catalog = ArenaDiskTests.ThreeModifiers(original);
            opening = Reach(26, ArenaObjective.Elite);
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        CollectionAssert.AreEqual(new[] { 2, 11, 19 }, opening.Plan.Modifiers.Select(m => m.Ordinal));
        Start(opening.Seed, opening: opening);
        _combat.Weapon.FireRate.Base = 0;
        var seen = new List<ArenaPlan.Modifier>();
        var groups = new HashSet<int>();
        var bodies = new HashSet<EnemyAgent>();
        int reused = 0;
        _hub.Subscribe<EnemySpawned>(e =>
        {
            Assert.True(_enemies.Registry.TryGet(e.Id, out var actor));
            var b = actor.ArenaBinding.Value;
            Assert.AreEqual((26, e.Id, 0d), (b.Wave, b.Id, b.ActiveSeconds));
            if (b.Modifier is { } m)
            {
                Assert.False(e.IsElite);
                Assert.AreEqual(ArenaRole.Required, b.Role);
                Assert.AreEqual(b.Ordinal, m.Ordinal);
                seen.Add(m);
                groups.Add(opening.Plan.Arrivals[m.Ordinal - 1].Group);
                bodies.Add(actor);
                TestContext.WriteLine($"W26 group={opening.Plan.Arrivals[m.Ordinal - 1].Group} id={e.Id} {m}");
            }
            else if (bodies.Contains(actor))
                reused++;
        });
        for (int i = 0; i < 1600 && seen.Count < 3; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        CollectionAssert.AreEqual(opening.Plan.Modifiers, seen);
        Assert.Greater(groups.Count, 1);
        Assert.Positive(reused);
        Assert.AreEqual(opening.Plan.Random, _random.Capture());
    }

    [Test]
    public void RuntimeRepairRetainsLiveFactsAndRestartDiscardsThem()
    {
        var opening = ModifiedOpening();
        var before = _random.Capture();
        var actor = Member(1);
        var full = actor.Health.Current;
        var grant = new object();
        var id = actor.Id;
        var original = actor.ArenaBinding.Value;
        Assert.AreEqual(original, actor.ArenaBinding.Value);
        CheckSpeed(actor, 1.1536f);
        Assert.False(_enemies.SetDirectMovementBonus(id, 0));
        _world.HostileClaims = opening.Plan.Cap - 1;
        _enemies.ApplyHeroDamage(id, 12, State.Time, _combat);
        actor.Health.Heal(3);
        actor.Health.GrantShield(10, grant);
        _enemies.ApplyDamage(id, 4, State.Time, _combat);
        Step();
        double elapsed = actor.ArenaBinding.Value.ActiveSeconds;
        Assert.AreEqual(.125, elapsed);
        _world.Dt = 0;
        Step();
        _run.ResolveArenaPause();
        _run.ResolveArenaPause();
        Assert.AreEqual(elapsed, actor.ArenaBinding.Value.ActiveSeconds);
        _world.Dt = .125f;
        int deaths = 0, spawns = 0;
        Observe<Action<EnemyDeath>>("Died", _ => deaths++);
        _hub.Subscribe<EnemySpawned>(e =>
        {
            if (!_enemies.Registry.TryGet(e.Id, out var a) || a.ArenaBinding is not { } b)
                return;
            Assert.AreEqual(original with { Id = e.Id, ActiveSeconds = elapsed }, b);
            Assert.AreEqual(full - 9, a.Health.Current);
            Assert.AreEqual(6, a.Health.GrantedShieldOf(grant));
            spawns++;
        });
        int previous = id;
        for (int i = 0; i < 3; i++)
        {
            _enemies.Haste(previous, .25f, 4);
            _enemies.Slow(previous, .2f, 3);
            CheckSpeed(actor, 1.04f);
            if (i == 0)
                _enemies.Registry.Clear();
            if (i == 1)
                _enemies.Despawn(previous);
            Step(previous);
            float lostAt = State.Time;
            Assert.Zero(State.ArenaEnemyId(1));
            Assert.IsNull(actor.ArenaBinding);
            var reuse = _enemies.SpawnSummon(actor.Spec.Id, Vector3.Zero);
            Assert.AreSame(actor, reuse);
            Assert.IsNull(reuse.ArenaBinding);
            CheckSpeed(reuse, 1);
            Assert.Zero(reuse.Health.GrantedShield);
            _enemies.Despawn(reuse.Id);
            Until(() => State.ArenaEnemyId(1) > 0);
            actor = Member(1);
            CheckSpeed(actor, 1.1536f);
            Assert.False(actor.CrowdControl.Has(_enemies.Statuses.Hasted));
            Assert.Zero(actor.CrowdControl.SlowFraction);
            Assert.Greater(actor.Id, previous);
            Assert.GreaterOrEqual(State.Time - lostAt, 1);
            Assert.False(_enemies.Despawn(id));
            Assert.Zero(_enemies.Execute(previous, State.Time, _combat).Applied);
            Assert.IsFalse(_enemies.SetDirectMovementBonus(previous, .1f));
            Assert.AreEqual(full - 9, actor.Health.Current);
            TestContext.WriteLine($"repair {previous} -> {actor.Id} HP {full - 9} -> {actor.Health.Current}, " +
                $"shield={actor.Health.GrantedShield}, active={elapsed}, warning={State.Time - lostAt}");
            previous = actor.Id;
            Step();
            elapsed += .125;
            Assert.AreEqual(elapsed, actor.ArenaBinding.Value.ActiveSeconds);
        }
        Assert.AreEqual((3, 0), (spawns, deaths));
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + 12, State.ArenaTotals.Damage);
        Assert.AreEqual(before, _random.Capture());
        TestContext.WriteLine($"streams={before.Spawn}/{before.Offers}/{before.Affixes}/{before.Drops}/{before.Misc}");
        Stop();
        Assert.IsNull(actor.ArenaBinding);
        Start(opening.Seed, opening: opening);
        Until(() => State.ArenaReleased == 1);
        Assert.AreNotSame(actor, Member(1));
        Assert.AreEqual(full, Member(1).Health.Current);
        Assert.Zero(Member(1).Health.GrantedShield);
        Assert.AreEqual(original, Member(1).ArenaBinding.Value);
        Assert.AreEqual(before, _random.Capture());
    }

    [Test]
    public void RuntimeHitsAndDeathKeepOneOrderedSourceAfterPoolReturn()
    {
        var opening = ModifiedOpening();
        var hits = new List<Hit>();
        var deaths = new List<EnemyDeath>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        Observe<Action<EnemyDeath>>("Died", death =>
        {
            Assert.True(_enemies.Registry.TryGet(death.Id, out var victim));
            Assert.AreEqual(victim.ArenaBinding, death.Binding);
            deaths.Add(death);
        });
        var actor = Member(1);
        int id = actor.Id;
        float hp = actor.Health.Current;
        var identity = actor.ArenaBinding.Value;
        actor.Health.SetExternalInvulnerable(true);
        Assert.True(_enemies.ApplyHeroDamage(id, 5, State.Time, _combat).Blocked);
        Assert.True(_enemies.ApplyGuardPiercingDamage(id, 5, State.Time, _combat).Blocked);
        actor.Health.SetExternalInvulnerable(false);
        _enemies.ApplyDamage(id, 0, State.Time, _combat);
        Assert.IsEmpty(hits);
        actor.Health.GrantShield(10, this);
        Assert.Zero(_enemies.ApplyHeroDamage(id, 4, State.Time, _combat).Applied);
        _enemies.ApplyDamageFrom(id, 8, State.Time, _combat, Vector3.Zero);
        _enemies.ApplyGuardPiercingDamage(id, 3, State.Time, _combat);
        _enemies.Poison(id, 4, 1);
        for (int i = 0; i < 4; i++)
            Step();
        var shots = Read<ProjectileSystem>("Projectiles");
        shots.Fire(new Projectile(new ContentId("shot.test"), 0, actor.Position + Vector3.UnitX,
            actor.Position, 10, .1f, 4, ShotSide.AtEnemies), State.Time);
        Step();
        Assert.AreEqual(5, hits.Count);
        Assert.AreEqual((hp, hp, 4f, 0f), (hits[0].Before, hits[0].After, hits[0].GrantedAbsorbed,
            hits[0].Result.ToShield));
        Assert.AreEqual((DamageOwner.Pet, 6f, hp - 2), (hits[1].Source, hits[1].GrantedAbsorbed, hits[1].After));
        Assert.True(hits[2].Pierce);
        Assert.AreEqual((2f, 4f), (hits[3].Result.ToHp, hits[4].Result.ToHp));
        Assert.AreEqual(hp - 11, actor.Health.Current, .0001f);
        var atDeath = actor.ArenaBinding.Value;
        Assert.True(_enemies.ApplyDamageFrom(id, 10000, State.Time, _combat, Vector3.Zero).Killed);
        Assert.IsNull(actor.ArenaBinding);
        Kill(id);
        Assert.AreEqual(6, hits.Count);
        Assert.AreEqual(hits[^1].Before, hits[^1].Result.ToHp);
        Assert.AreEqual(0, hits[^1].After);
        for (int i = 0; i < hits.Count; i++)
        {
            Assert.AreEqual(identity.Modifier, hits[i].Target.Modifier);
            Assert.AreEqual(hp, hits[i].MaxHp);
            Assert.AreEqual(i == 0 ? hp : hits[i - 1].After, hits[i].Before);
            Assert.AreEqual(i is 1 or 5 ? DamageOwner.Pet : DamageOwner.Friendly, hits[i].Source);
        }
        _enemies.Despawn(id);
        var other = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitZ * 10);
        Assert.AreSame(actor, other);
        Kill(other.Id);
        Assert.AreEqual(2, deaths.Count);
        Assert.AreEqual((id, 11, 1, DamageOwner.Pet, atDeath),
            (deaths[0].Id, deaths[0].Wave, deaths[0].Ordinal, deaths[0].Source, deaths[0].Binding.Value));
        Assert.True(deaths[1].IsSummon);
        Assert.IsNull(deaths[1].Binding);
        _run.ResolveArenaPause();
        _run.ResolveArenaPause();
        Step();
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + hp + other.Spec.MaxHp, State.ArenaTotals.Damage, .001);
        Assert.AreEqual(id, State.ArenaEnemyId(1));
        Assert.AreEqual(2, deaths.Count);
    }

    [Test]
    public void RuntimeWindupKeepsItsCommittedContactDamage()
    {
        ModifiedOpening();
        var actor = Member(1);
        _blocked = true;
        _world.PlayerPosition = actor.Position + Vector3.UnitX;
        float hp = State.PlayerHp;
        int commits = 0;
        Observe<Func<Attack, float>>("Committing", attack =>
        {
            Assert.AreEqual(actor.ArenaBinding.Value, attack.Source);
            Assert.AreEqual(actor.Spec.ContactDamage, attack.Authored);
            Assert.AreEqual(actor.ContactDamage.Value, attack.Scaled);
            commits++;
            return attack.Scaled + 1;
        });
        Until(() => commits > 0);
        Assert.AreEqual(1, commits);
        Assert.AreEqual(hp, State.PlayerHp);
        Observe<Func<Attack, float>>("Committing", _ => throw new AssertionException("Late lookup"));
        Until(() => State.PlayerHp < hp);
        Assert.AreEqual(actor.ContactDamage.Value + 1, hp - State.PlayerHp, .001f);
    }

    [Test]
    public void RuntimeCommittedShotSurvivesChangeAndReuse()
    {
        var opening = ModifiedOpening(body: "enemy.pitcher");
        int ordinal = opening.Plan.Modifiers[0].Ordinal;
        var actor = Member(ordinal);
        int id = actor.Id;
        foreach (var otherActor in _enemies.Registry.Alive)
            if (otherActor.Id != id)
                _enemies.Stun(otherActor.Id, 30);
        _blocked = true;
        _world.PlayerPosition = actor.Position + Vector3.UnitX * 10;
        int commits = 0;
        Attack attack = default;
        Observe<Func<Attack, float>>("Committing", value =>
        {
            attack = value;
            commits++;
            return value.Scaled + 1; // Sentinel to detect a missed or repeated lookup.
        });
        ProjectileFired? fired = null;
        _hub.Subscribe<ProjectileFired>(shot =>
        {
            if (shot.SourceId == id)
                fired = shot;
        });
        Until(() => fired.HasValue);
        Assert.AreEqual(1, commits);
        Assert.AreEqual((id, ordinal, false), (attack.Source.Id, attack.Source.Ordinal, attack.Reflection));
        Assert.AreEqual(actor.Spec.ContactDamage, attack.Authored);
        Assert.AreEqual(attack.Authored * 1.10f, attack.Scaled, .001f);
        Observe<Func<Attack, float>>("Committing", _ => throw new AssertionException("Late lookup"));
        _enemies.Despawn(id);
        var other = _enemies.SpawnSummon(actor.Spec.Id, Vector3.UnitZ * 10);
        Assert.AreSame(actor, other);
        Assert.IsNull(other.ArenaBinding);
        float before = State.PlayerHp;
        Read<ProjectileSystem>("Projectiles").Tick(State.Time + 5, fired.Value.Target, _combat, _enemies);
        Assert.AreEqual(attack.Scaled + 1, before - State.PlayerHp, .001f);
        TestContext.WriteLine($"shot {id} -> {other.Id}, {attack.Authored} / {attack.Scaled} / {before - State.PlayerHp}");
    }

    [Test]
    public void RuntimeEnemyDeathOnAnEscortNeverRepairsOrPays()
    {
        var opening = ModifiedOpening(ArenaObjective.Hunt);
        var actor = Member(1);
        int id = actor.Id;
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float hp = State.PlayerHp;
        var damage = typeof(EnemySystem).GetMethod("SelfDamage", Internal);
        damage.Invoke(_enemies, new object[] { id, 1000f, State.Time, _combat });
        damage.Invoke(_enemies, new object[] { id, 1000f, State.Time, _combat });
        for (int i = 0; i < 16; i++)
            Step();
        Assert.AreEqual(id, State.ArenaEnemyId(1));
        Assert.False(_enemies.Registry.TryGet(id, out _));
        Assert.AreEqual((id, DamageOwner.Enemy), (deaths.Single().Id, deaths.Single().Source));
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage, State.ArenaTotals.Damage);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.Zero(_enemies.PendingXp);
        Until(() => State.ArenaHuntTarget(1) > 0);
        int first = State.ArenaHuntTarget(0), second = State.ArenaHuntTarget(1);
        Assert.IsNull(Member(2).ArenaBinding.Value.Modifier);
        int living = _enemies.LivingCount();
        Pierce(second);
        _enemies.Execute(first, State.Time, _combat);
        Step();
        Assert.Greater(living, 2);
        CollectionAssert.AreEqual(new[] { id, second, first }, deaths.Select(d => d.Id));
        Assert.AreEqual(opening.Totals.Kills + 2, State.ArenaTotals.Kills);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.Zero(_enemies.Registry.AliveCount);
    }

    [TestCase("defeat")]
    [TestCase("finish")]
    [TestCase("end")]
    [TestCase("expiry")]
    public void RuntimeRetirementIsSilentAndIdempotent(string edge) => CheckRetirement(edge, false);

    [TestCase("defeat")]
    [TestCase("finish")]
    [TestCase("end")]
    [TestCase("expiry")]
    public void ShieldRetirementIsSilentAndIdempotent(string edge) => CheckRetirement(edge, true);

    [TestCase("defeat")]
    [TestCase("finish")]
    [TestCase("end")]
    public void RegenerationRetirementIsSilentAndIdempotent(string edge) => CheckRetirement(edge, false, true);

    [TestCase("defeat")]
    [TestCase("finish")]
    [TestCase("end")]
    public void BerserkerRetirementIsSilentAndIdempotent(string edge) => CheckRetirement(edge, false, berserker: true);

    private void CheckRetirement(string edge, bool shield, bool regen = false, bool berserker = false)
    {
        var objective = edge == "expiry" ? ArenaObjective.Survival : ArenaObjective.Normal;
        var opening = berserker ? BerserkerOpening() : regen ? RegenOpening() : shield ? ShieldOpening(objective: objective) : ModifiedOpening(objective);
        var actor = Member(1);
        int breaks = 0;
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        if (berserker)
        {
            Pierce(actor.Id);
            Assert.AreEqual(DamageOwner.Friendly, actor.ArenaBinding.Value.LethalOwner);
        }
        if (regen)
        {
            _enemies.ApplyDamage(actor.Id, 10, State.Time, _combat);
            AdvanceRegen(2.5f);
            Assert.True(actor.ArenaBinding.Value.Healing);
        }
        if (shield)
        {
            _enemies.ApplyDamage(actor.Id, 10, State.Time, _combat);
            _world.Dt = 0;
            Step();
            _world.Dt = 2.5f;
            Step();
            _world.Dt = .125f;
            Assert.AreEqual(30, actor.Health.GrantedShield);
        }
        var runtime = Runtime;
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        if (edge == "expiry")
        {
            _blocked = true;
            _combat.Health.SetExternalInvulnerable(true);
            Until(() => State.ArenaPhase == ArenaRunPhase.Rest);
            Assert.True(_run.OpeningRecorder.Waiting);
            float now = State.Time;
            Step();
            Assert.AreEqual(now, State.Time);
            Assert.Zero(_enemies.Registry.AliveCount);
            Assert.IsNull(actor.ArenaBinding);
            Accept();
            var next = Admit();
            Assert.IsEmpty(next.Plan.Modifiers);
            _blocked = false;
            Until(() => State.ArenaReleased > 0);
            Assert.AreEqual(12, Member(1).ArenaBinding.Value.Wave);
            Assert.IsNull(Member(1).ArenaBinding.Value.Modifier);
        }
        else if (edge == "finish")
        {
            Assert.True(_run.FinishArena(true, true));
            Assert.AreEqual(ArenaOutcome.Finish, State.ArenaOutcome);
        }
        else if (edge == "defeat")
        {
            _combat.ApplyDamage(10000, State.Time);
            Step();
            Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        }
        _run.End();
        _run.End();
        Assert.Zero(breaks);
        Assert.IsNull(actor.ArenaBinding);
        Assert.IsEmpty(deaths);
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
        Assert.IsNull(typeof(ArenaEnemyRuntime).GetProperty("Died", Internal).GetValue(runtime));
        Stop();
        Start();
        Assert.AreNotSame(runtime, Runtime);
        Until(() => State.ArenaReleased == 1);
        Assert.AreEqual((1, 1, 0d), (Member(1).ArenaBinding.Value.Wave, Member(1).ArenaBinding.Value.Ordinal,
            Member(1).ArenaBinding.Value.ActiveSeconds));
        Assert.IsNull(Member(1).ArenaBinding.Value.Modifier);
    }

    [Test]
    public void RuntimeWarmRepairDamageAndDeathAllocateNothing()
    {
        var opening = ModifiedOpening();
        _world.Dt = .25f;
        _world.HostileClaims = opening.Plan.Cap - 1;
        int count = 0, lost = 0, deaths = 0;
        Hit last = default;
        Observe<Action<Hit>>("AcceptedHit", hit =>
        {
            last = hit;
            count++;
        });
        Observe<Action<EnemyDeath>>("Died", _ => deaths++);
        var grant = new object();
        int id = State.ArenaEnemyId(1);
        AllocationAssert.None(() =>
        {
            _enemies.Registry.TryGet(id, out var a);
            a.Health.GrantShield(2, grant);
            _enemies.ApplyDamage(id, 1, State.Time, _combat);
            Step(id);
            for (int i = 0; i < 10 && State.ArenaEnemyId(1) == 0; i++)
                Step();
            int next = State.ArenaEnemyId(1);
            if (next > id)
                lost++;
            id = next;
            Step();
        }, 104);
        Assert.AreEqual((105, 105, 0), (count, lost, deaths));
        Assert.AreEqual(1, Member(1).Health.GrantedShieldOf(grant));
        int pass = 0;
        AllocationAssert.None(() =>
        {
            if (pass++ != 0)
                _enemies.Execute(id, State.Time, _combat);
            Step();
        }, 1);
        Assert.AreEqual((106, 1), (count, deaths));
        Assert.True(last.Execute && last.Result.Killed);
        Assert.AreEqual((DamageOwner.Friendly, 0f, 0f), (last.Source, last.GrantedAbsorbed, last.After));
        Assert.AreEqual(last.Before, last.Result.ToHp);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
    }
}
