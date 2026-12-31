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
    // Use real growth and the normal admission queue even for the 100 HP ruler.
    // Only the disposable catalog for that ruler has a different Scorpion base.
    private ArenaSnapshot ShieldOpening(bool reference = true, int wave = 11, string body = "scorpion",
        float percent = 40, ArenaObjective objective = ArenaObjective.Normal, bool measure = false)
    {
        var original = _catalog;
        try
        {
            var id = new ContentId("enemy." + body);
            bool Eligible(ArenaArrival row) => row.Id == id && !row.Elite && row.Role == ArenaRole.Required &&
                (!reference || row.Ordinal == 1);
            var source = Reach(wave, objective, p => p.Arrivals.Any(Eligible));
            int ordinal = source.Plan.Arrivals.First(Eligible).Ordinal;
            Stop();
            if (reference)
            {
                var f = original.Enemy(id);
                var ruler = new EnemySpec(id, f.NameKey, 100 / 1.3f, f.MoveSpeed, f.TargetPriority, f.ThreatCost,
                    f.XpValue, false, f.ContactDamage, f.Reach, f.WindupTime, f.RecoverTime, f.AggroRange,
                    f.Behaviour, isLight: f.IsLight, skitter: f.Skitter);
                _catalog = new ContentCatalog(original.Characters,
                    original.Enemies.Select(e => e.Id == id ? ruler : e).ToArray(), original.Modes,
                    original.Skills, original.Trees, original.Bosses, original.Paths);
            }
            var input = ArenaBalance.Initial();
            input.Effects = input.Effects with { ShieldHp = percent };
            var opening = ArenaDiskTests.WithSelection(source, input,
                new ArenaPlan.Assignment(ordinal, new ContentId("modifier.shielded")));
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            _world.Dt = .125f;
            _combat.Health.SetExternalInvulnerable(!reference);
            if (measure)
            {
                Until(() => State.ArenaWarnings > 0);
                _world.HostileClaims = opening.Plan.Cap - 1;
                AllocationAssert.None(() => Step(), 9);
                Assert.Positive(State.ArenaEnemyId(ordinal));
            }
            Until(() => State.ArenaEnemyId(ordinal) > 0);
            _world.HostileClaims = opening.Plan.Cap - 1;
            var actor = Member(ordinal);
            Assert.AreEqual(opening.Plan.Modifiers.Single(), actor.ArenaBinding.Value.Modifier);
            Assert.AreEqual(reference ? 100 : actor.Spec.MaxHp * opening.Plan.RegularGrowth.Value.HpFactor,
                actor.Health.MaxHp.Value);
            Assert.AreEqual(actor.Health.MaxHp.Value, actor.Health.Current);
            Assert.AreEqual(actor.Health.Current * (percent / 100), actor.Health.GrantedShield, .00001);
            Assert.AreEqual(actor.Health.GrantedShield, actor.ArenaBinding.Value.ShieldCapacity);
            Assert.AreEqual(actor.Health.GrantedShield, actor.ArenaBinding.Value.ShieldRemaining);
            return opening;
        }
        finally
        {
            _catalog = original;
        }
    }

    [TestCase(11, "frog", 46.8f, 18.72f)]
    [TestCase(11, "scorpion", 46.8f, 18.72f)]
    [TestCase(16, "frog", 52.2f, 20.88f)]
    [TestCase(26, "pitcher", 49f, 19.6f)]
    [TestCase(51, "scorpion", 72f, 28.8f)]
    public void ShieldCapacityUsesAcceptedGrowth(int wave, string body, float hp, float capacity)
    {
        var opening = ShieldOpening(false, wave, body);
        var actor = Member(opening.Plan.Modifiers.Single().Ordinal);
        Assert.AreEqual(hp, actor.Health.Current, .00001);
        Assert.AreEqual(capacity, actor.Health.GrantedShield, .00001);
        CheckSpeed(actor, opening.Plan.RegularGrowth.Value.MoveFactor);
        Assert.AreEqual(actor.Spec.ContactDamage * opening.Plan.RegularGrowth.Value.DamageFactor,
            actor.ContactDamage.Value, .00001);
        _enemies.ApplyDamage(actor.Id, 1.125f, State.Time, _combat);
        Assert.AreEqual(capacity - 1.125f, actor.ArenaBinding.Value.ShieldRemaining, .00001);
        TestContext.WriteLine($"W{wave} seed={opening.Seed} ordinal={actor.ArenaBinding.Value.Ordinal} {body} HP={actor.Health.Current:R} " +
            $"capacity={actor.ArenaBinding.Value.ShieldCapacity:R} left={actor.Health.GrantedShield:R}");
    }

    [Test]
    public void ShieldOppositeHitsRepairAndPermanentExhaustion()
    {
        var opening = ShieldOpening();
        var actor = Member(1);
        var source = actor.ArenaBinding.Value.Modifier.Value.Effect;
        var breaks = new List<ShieldBroken>();
        var hits = new List<Hit>();
        using var watch = _hub.Subscribe<ShieldBroken>(breaks.Add);
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        var random = _random.Capture();
        void Replace(float hp, float left)
        {
            for (int i = 0; i < 2; i++)
            {
                var binding = actor.ArenaBinding.Value;
                Step(binding.Id);
                float loss = State.Time;
                Assert.Zero(State.ArenaEnemyId(1));
                var bare = _enemies.SpawnSummon(actor.Spec.Id, Vector3.Zero);
                Assert.AreSame(actor, bare);
                Assert.IsNull(bare.ArenaBinding);
                Assert.Zero(bare.Health.GrantedShield);
                _enemies.Despawn(bare.Id);
                Until(() => State.ArenaEnemyId(1) > binding.Id);
                Assert.GreaterOrEqual(State.Time - loss, 1);
                actor = Member(1);
                Pierce(binding.Id);
                Assert.AreEqual(binding with { Id = actor.Id }, actor.ArenaBinding.Value);
                Assert.AreSame(source, actor.ArenaBinding.Value.Modifier.Value.Effect);
                Assert.AreEqual((100f, hp, 40f, left, left),
                    (actor.Health.MaxHp.Value, actor.Health.Current, actor.ArenaBinding.Value.ShieldCapacity,
                        actor.Health.GrantedShield, actor.Health.GrantedShieldOf(source)));
                Assert.False(actor.Health.IsInvulnerable);
                Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
            }
        }
        Replace(100, 40);
        var first = _enemies.ApplyDamageFrom(actor.Id, 10, State.Time, _combat, actor.Position + Vector3.UnitX);
        Assert.AreEqual((0f, 0f, false, false, 10f, 0),
            (first.ToShield, first.ToHp, first.Blocked, first.Killed, hits.Single().GrantedAbsorbed, breaks.Count));
        actor.Health.Heal(100);
        Replace(100, 30);
        Assert.AreEqual(opening.Totals.Damage, State.ArenaTotals.Damage);
        var next = _enemies.ApplyDamageFrom(actor.Id, 45, State.Time, _combat, actor.Position - Vector3.UnitX);
        Assert.AreEqual((0f, 15f, false, false, 30f, 1),
            (next.ToShield, next.ToHp, next.Blocked, next.Killed, hits[1].GrantedAbsorbed, breaks.Count));
        Assert.AreEqual(new ShieldBroken(11, 1, actor.Id), breaks.Single());
        Replace(85, 0);
        Assert.AreEqual(opening.Totals.Damage + 15, State.ArenaTotals.Damage);
        Assert.AreEqual(15, actor.Health.Heal(100));
        Assert.AreEqual(7, _enemies.ApplyHeroDamage(actor.Id, 7, State.Time, _combat).ToHp);
        Assert.Zero(actor.Health.GrantedShield);
        Assert.AreEqual((1, 3), (breaks.Count, hits.Count));
        Assert.AreEqual(random, _random.Capture());
    }

    [TestCase(0f, 40f, 0f)]
    [TestCase(-1f, 40f, 0f)]
    [TestCase(float.NaN, 40f, 0f)]
    [TestCase(39.999996f, .000003814697265625f, 0f)]
    [TestCase(40, 0, 0)]
    [TestCase(40.000004f, 0, .000003814697265625f)]
    [TestCase(50, 0, 10)]
    [TestCase(140, 0, 100)]
    [TestCase(float.MaxValue, 0, 100)]
    public void ShieldSingleHitBoundaries(float amount, float left, float loss)
    {
        var opening = ShieldOpening();
        var actor = Member(1);
        int id = actor.Id;
        var order = new List<string>();
        var hits = new List<Hit>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        using var broken = _hub.Subscribe<ShieldBroken>(_ => order.Add("break"));
        using var died = _hub.Subscribe<EnemyDied>(_ => order.Add("death"));
        var result = _enemies.ApplyHeroDamage(id, amount, State.Time, _combat);
        Assert.AreEqual((0f, loss, false, loss == 100), (result.ToShield, result.ToHp, result.Blocked, result.Killed));
        Assert.AreEqual(left, actor.Health.GrantedShield);
        Assert.AreEqual(100 - loss, actor.Health.Current);
        Assert.AreEqual(amount > 0 ? 1 : 0, hits.Count);
        if (amount > 0)
            Assert.AreEqual(40 - left, hits.Single().GrantedAbsorbed);
        TestContext.WriteLine($"raw={amount:R} granted={40 - left:R} left={actor.Health.GrantedShield:R} " +
            $"native={result.ToShield} hpLoss={result.ToHp:R} hp={actor.Health.Current:R} killed={result.Killed}");
        if (result.Killed)
            Pierce(id);
        Step();
        Assert.AreEqual(result.Killed ? "break,death" : left == 0 ? "break" : "", string.Join(",", order));
        Assert.AreEqual(opening.Totals.Kills + (result.Killed ? 1 : 0), State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + loss, State.ArenaTotals.Damage, .0000001);
    }

    [Test]
    public void ShieldSourceOrderScalingAndSilentRemoval()
    {
        ShieldOpening();
        var actor = Member(1);
        var health = actor.Health;
        int id = actor.Id;
        var cues = new ArenaCues(_run);
        Assert.True(cues.Bind(id));
        var hits = new List<Hit>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        int breaks = 0;
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        health.GrantShield(10, this);
        health.SetExternalInvulnerable(true);
        Assert.True(_enemies.ApplyGuardPiercingDamage(id, 50, State.Time, _combat).Blocked);
        Assert.True(_enemies.ApplyHeroDamage(id, 50, State.Time, _combat).Blocked);
        Assert.IsEmpty(hits);
        health.SetExternalInvulnerable(false);
        actor.DamageTaken.Base = .5f;
        _enemies.ApplyDamageFrom(id, 20, State.Time, _combat, actor.Position + Vector3.UnitZ);
        Assert.AreEqual(10, hits.Single().GrantedAbsorbed);
        Assert.AreEqual(10, health.GrantedShieldOf(this));
        Assert.True(health.RemoveGrantedShield(this));
        Assert.True(cues.Read(0, out var frame));
        Assert.AreEqual(.75f, frame.ShieldFraction);
        Assert.Zero(breaks);
        health.GrantShield(10, this);
        // The replacement exchanges the entire pool, including both source keys
        // and their spend order. Only the older thirty points feed the bubble.
        var source = actor.ArenaBinding.Value.Modifier.Value.Effect;
        Step(id);
        cues.Release(id);
        Until(() => State.ArenaEnemyId(1) > id);
        actor = Member(1);
        id = actor.Id;
        health = actor.Health;
        Assert.AreEqual((30f, 10f, 40f), (health.GrantedShieldOf(source), health.GrantedShieldOf(this), health.GrantedShield));
        Assert.True(cues.Bind(id) && cues.Read(0, out frame));
        Assert.AreEqual(.75f, frame.ShieldFraction);
        Assert.Zero(breaks);
        actor.DamageTaken.Base = 1.25f;
        _enemies.ApplyGuardPiercingDamage(id, 28, State.Time, _combat);
        Assert.True(hits[1].Pierce);
        Assert.AreEqual(35, hits[1].GrantedAbsorbed);
        Assert.AreEqual(5, health.GrantedShieldOf(this));
        Assert.True(cues.Read(0, out frame));
        Assert.Zero(frame.ShieldFraction);
        Assert.AreEqual(1, breaks);
        Assert.AreEqual(5, _enemies.ApplyDamageFrom(id, 8, State.Time, _combat, actor.Position - Vector3.UnitZ).ToHp);
        Assert.AreEqual(1, breaks);
        Stop();
        ShieldOpening();
        actor = Member(1);
        using var again = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        Assert.True(actor.Health.RemoveGrantedShield(actor.ArenaBinding.Value.Modifier.Value.Effect));
        Assert.Zero(actor.ArenaBinding.Value.ShieldRemaining);
        Assert.AreEqual(1, _enemies.ApplyDamage(actor.Id, 1, State.Time, _combat).ToHp);
        Assert.AreEqual(1, breaks);
    }

    [Test]
    public void ShieldPoisonProjectilePierceAndTrueExecute()
    {
        var opening = ShieldOpening();
        var actor = Member(1);
        int id = actor.Id, breaks = 0;
        var hits = new List<Hit>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        _enemies.Poison(id, 4, 1);
        for (int i = 0; i < 4; i++)
            Step();
        Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), 0,
            actor.Position + Vector3.UnitX, actor.Position, 10, .1f, 4, ShotSide.AtEnemies), State.Time);
        Step();
        _enemies.ApplyGuardPiercingDamage(id, 3, State.Time, _combat);
        CollectionAssert.AreEqual(new[] { 2f, 4f, 3f }, hits.Select(h => h.GrantedAbsorbed));
        Assert.AreEqual((100f, 31f), (actor.Health.Current, actor.Health.GrantedShield));
        Assert.True(_enemies.Execute(id, State.Time, _combat).Killed);
        Assert.True(hits.Last().Execute);
        Assert.Zero(hits.Last().GrantedAbsorbed);
        Step();
        Assert.Zero(breaks);
        Assert.AreEqual(opening.Totals.Damage + 100, State.ArenaTotals.Damage);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
    }

    [Test]
    public void ShieldSameStepPetOwnsOneKillAndXpShare()
    {
        var opening = ShieldOpening();
        int id = Member(1).Id, breaks = 0;
        var grants = new List<float>();
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        using var xp = _hub.Subscribe<XpChanged>(e => grants.Add(e.Gained));
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float before = State.PlayerHp;
        for (int i = 0; i < 8; i++)
            Assert.Zero(_enemies.ApplyHeroDamage(id, 5, State.Time, _combat).Applied);
        Assert.AreEqual((1, 0, 0, before), (breaks, deaths.Count, grants.Count, State.PlayerHp));
        Assert.True(_enemies.ApplyDamageFrom(id, 999, State.Time, _combat, Vector3.Zero).Killed);
        Pierce(id);
        Assert.AreEqual((id, DamageOwner.Pet), (deaths.Single().Id, deaths.Single().Source));
        Step();
        Step();
        var xpTable = new ArenaXpAllocation(_catalog);
        xpTable.Allocate(opening.Plan.Arrivals.ToArray(), opening.Plan.Objective,
            new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp).Budget(11, false));
        Assert.AreEqual(xpTable.Share(1), grants.Single());
        Assert.AreEqual(before + 4, State.PlayerHp);
        Assert.AreEqual(1, breaks);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + 100, State.ArenaTotals.Damage);
    }

    [Test]
    public void ShieldInterruptedOpeningRebuildsTheAcceptedGrant()
    {
        var opening = ShieldOpening(false, percent: 32);
        var target = Member(1);
        var first = target.ArenaBinding.Value;
        var hp = target.Health.Current;
        var random = _random.Capture();
        _enemies.ApplyDamage(target.Id, first.ShieldCapacity + 10, State.Time, _combat);
        Assert.Zero(target.Health.GrantedShield);
        Assert.AreEqual(hp - 10, target.Health.Current);
        Stop();
        Start(opening.Seed, opening: opening);
        _combat.Weapon.FireRate.Base = 0;
        int breaks = 0;
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        Until(() => State.ArenaEnemyId(1) > 0);
        var fresh = Member(1);
        Assert.AreEqual((first.Modifier, hp, first.ShieldCapacity, 0, random),
            (fresh.ArenaBinding.Value.Modifier, fresh.Health.Current, fresh.Health.GrantedShield, breaks, _random.Capture()));
        Assert.AreEqual(new ArenaPlan.Shielded(.32f), first.Modifier.Value.Effect);
        Assert.AreEqual(opening.Totals.Damage, State.ArenaTotals.Damage);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
    }

    [TestCase(0)]
    [TestCase(7)]
    [TestCase(1000)]
    public void ShieldWarmGrantDamageRepairAndRetirement(int overflow)
    {
        var opening = ShieldOpening(false, measure: true);
        var cues = new ArenaCues(_run);
        int id = Member(1).Id, repairs = 0, breaks = 0;
        using var watch = _hub.Subscribe<ShieldBroken>(_ => breaks++);
        _combat.Health.SetExternalInvulnerable(true);
        _world.Dt = .25f;
        var start = Member(1).Health.GrantedShield;
        float fraction = 0;
        AllocationAssert.None(() =>
        {
            cues.Bind(id);
            _enemies.ApplyDamage(id, .125f, State.Time, _combat);
            cues.Read(0, out var frame);
            fraction = frame.ShieldFraction;
            Step(id);
            cues.Release(id);
            for (int i = 0; i < 10 && State.ArenaEnemyId(1) == 0; i++)
                Step();
            int next = State.ArenaEnemyId(1);
            if (next > id)
                repairs++;
            id = next;
        }, 104);
        Assert.AreEqual((105, 0), (repairs, breaks));
        float left = start - .125f * 105;
        Assert.AreEqual(left, Member(1).Health.GrantedShield, .00001);
        Assert.AreEqual(left / start, fraction, .00001);
        Assert.AreEqual(opening.Totals.Damage, State.ArenaTotals.Damage);
        var actor = Member(1);
        float hp = actor.Health.Current;
        int pass = 0;
        DamageResult hit = default;
        AllocationAssert.None(() =>
        {
            cues.Bind(id);
            if (pass++ != 0)
                hit = _enemies.ApplyDamage(id, actor.Health.GrantedShield + overflow, State.Time, _combat);
            cues.Read(0, out _);
            Step();
        }, 1);
        Assert.AreEqual(1, breaks);
        Assert.AreEqual(Math.Min(hp, overflow), hit.ToHp, .00001);
        Assert.AreEqual(overflow > hp, hit.Killed);
        AllocationAssert.None(() =>
        {
            cues.Clear();
            _run.End();
        }, 10);
    }
}
