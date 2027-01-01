using System;
using System.Collections.Generic;
using System.Linq;
using static Soulvail.Core.Ai.ArenaEnemyRuntime;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Effects;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private ArenaSnapshot BerserkerOpening(bool custom = false, int movePercent = 5)
    {
        var original = _catalog;
        try
        {
            var id = new ContentId("enemy.scorpion");
            var source = Reach(16, ArenaObjective.Normal, p => p.Arrivals[0].Id == id &&
                p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
            Stop();
            var f = original.Enemy(id);
            var ruler = new EnemySpec(id, f.NameKey, 100 / 1.45f, 5, f.TargetPriority, f.ThreatCost,
                f.XpValue, false, 10, f.Reach, f.WindupTime, f.RecoverTime, f.AggroRange,
                f.Behaviour, isLight: f.IsLight, skitter: f.Skitter);
            _catalog = new ContentCatalog(original.Characters,
                original.Enemies.Select(e => e.Id == id ? ruler : e).ToArray(), original.Modes,
                original.Skills, original.Trees, original.Bosses, original.Paths);
            var settings = ArenaBalance.Initial();
            for (int i = 0; i < settings.Regular.Rows.Length; i++)
                settings.Regular.Rows[i].MoveOrCut = movePercent;
            if (custom)
                settings.Effects = settings.Effects with
                {
                    BerserkerTriggerHp = 24,
                    BerserkerDamage = 21,
                    BerserkerMove = 12,
                    ProtectionSeconds = 1.75f,
                    LethalFloorHp = .625f
                };
            var opening = ArenaDiskTests.WithSelection(source, settings,
                new ArenaPlan.Assignment(1, new ContentId("modifier.berserker")));
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            _world.Dt = .125f;
            Until(() => State.ArenaEnemyId(1) > 0);
            _world.HostileClaims = opening.Plan.Cap - 1;
            var actor = Member(1);
            Assert.AreEqual((100f, 100f, 0f), (actor.Health.Current, actor.Health.MaxHp.Value, actor.Health.GrantedShield));
            Assert.AreEqual(opening.Plan.Modifiers.Single(), actor.ArenaBinding.Value.Modifier);
            return opening;
        }
        finally
        {
            _catalog = original;
        }
    }

    private void BerserkStep(float dt)
    {
        _world.Dt = dt;
        Step();
    }

    [Test]
    public void BerserkerAOnlyLethalsAreProtected()
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        var h = a.Health;
        DamageResult Hit(float n) => _enemies.ApplyHeroDamage(a.Id, n, State.Time, _combat);
        Assert.AreEqual(5.25f, a.MoveSpeed.Value, .0001);
        Hit(69);
        Assert.AreEqual(31, h.Current);
        Assert.Null(a.ArenaBinding.Value.BerserkAt);
        Hit(1);
        var activated = a.ArenaBinding.Value;
        Assert.AreEqual((30f, 3f, 0d), (h.Current, activated.ProtectionLeft, activated.BerserkAt.Value));
        Assert.False(_enemies.SetDirectMovementBonus(a.Id, 0));
        Assert.AreEqual(6.3, a.MoveSpeed.Value, .0001);
        BerserkStep(1);
        Assert.AreEqual(10, Hit(10).ToHp);
        Assert.AreEqual(20, h.Current);
        Assert.AreEqual(60, h.Heal(60));
        Assert.AreEqual(2, a.ArenaBinding.Value.ProtectionLeft);
        Assert.Null(a.ArenaBinding.Value.LethalOwner);
        BerserkStep(2);
        Assert.AreEqual((80f, 0f, opening.Totals.Kills), (h.Current, a.ArenaBinding.Value.ProtectionLeft, State.ArenaTotals.Kills));
        Hit(51);
        Assert.AreEqual((29f, activated.BerserkAt, 0f), (h.Current, a.ArenaBinding.Value.BerserkAt, a.ArenaBinding.Value.ProtectionLeft));
        Assert.AreEqual(6.3, a.MoveSpeed.Value, .0001);
        Assert.True(Hit(50).Killed);
        Step();
        Assert.AreEqual((opening.Totals.Kills + 1, opening.Totals.Damage + 160), (State.ArenaTotals.Kills, State.ArenaTotals.Damage));
    }

    [TestCase(0), TestCase(1), TestCase(2), TestCase(3)]
    public void BerserkerBFirstHeroLethalSurvivesHealingAndTickPartitions(int partition)
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        int id = a.Id;
        var deaths = new List<EnemyDeath>();
        var hits = new List<Hit>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float hp = State.PlayerHp, xp = 0;
        using var watch = _hub.Subscribe<XpChanged>(e => xp += e.Gained);
        void Advance(int ms)
        {
            while (ms > 0)
            {
                int n = Math.Min(ms, partition switch { 0 => ms, 1 => 125, 2 => 5, _ => 333 });
                BerserkStep(n / 1000f);
                ms -= n;
            }
        }
        void Check(float current, float left)
        {
            var b = a.ArenaBinding.Value;
            Assert.True(a.IsAlive && State.IsEnemyAlive(id) && !a.Health.IsInvulnerable);
            Assert.AreEqual((current, DamageOwner.Friendly, 0d), (a.Health.Current, b.LethalOwner.Value, b.BerserkAt.Value));
            Assert.AreEqual(left, b.ProtectionLeft, .000001);
            Assert.AreEqual((0, opening.Totals.Kills, hp), (deaths.Count, State.ArenaTotals.Kills, State.PlayerHp));
            TestContext.WriteLine($"P{partition} t={b.ActiveSeconds:R} left={b.ProtectionLeft:R} hp={current}");
        }
        Assert.AreEqual(99, _enemies.ApplyHeroDamage(id, 150, State.Time, _combat).ToHp);
        Check(1, 3);
        Advance(1000);
        var repeat = _enemies.ApplyDamageFrom(id, 150, State.Time, _combat, a.Position);
        Assert.False(repeat.Killed || repeat.Blocked);
        Assert.Zero(repeat.Applied);
        Assert.True(hits[1].LethalPrevented);
        Check(1, 2);
        Advance(1000);
        a.Health.Heal(49);
        Check(50, 1);
        Advance(500);
        Assert.AreEqual(10, _enemies.ApplyHeroDamage(id, 10, State.Time, _combat).ToHp);
        Check(40, .5f);
        Advance(499);
        Check(40, .001f);
        Advance(1);
        Assert.False(a.IsAlive);
        Assert.IsNull(a.ArenaBinding);
        Advance(500);
        Assert.AreEqual((DamageOwner.Friendly, 3f), (deaths.Single().Source, deaths.Single().Binding.Value.BerserkAge));
        Assert.AreEqual((3, hp + 4, opening.Totals.Kills + 1, opening.Totals.Damage + 109),
            (hits.Count, State.PlayerHp, State.ArenaTotals.Kills, State.ArenaTotals.Damage));
        var table = new ArenaXpAllocation(_catalog);
        table.Allocate(opening.Plan.Arrivals.ToArray(), opening.Plan.Objective,
            new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp).Budget(16, false));
        Assert.AreEqual(table.Share(1), xp);
        TestContext.WriteLine($"xp={xp} damage=109 deaths={deaths.Count}");
    }

    [TestCase("pet"), TestCase("poison"), TestCase("pierce"), TestCase("execute"), TestCase("axe")]
    public void BerserkerCFirstSourceWins(string source)
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        int id = a.Id, axes = 0;
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        var stats = new PlayerStats(_combat, Read<PlayerMotor>("Motor"), Read<LevelTracker>("Progression"));
        var axe = new AxeSystem(_hub, stats, _catalog.Character(new ContentId("character.beastmaster")).Weapon,
            _ => axes++).HitResolver;
        DamageResult Chop() => axe.Resolve(AxeHitKind.Skill, id, 100, State.Time, _combat, _enemies);
        _enemies.ApplyDamage(id, 70, State.Time, _combat);
        Assert.Null(a.ArenaBinding.Value.LethalOwner);
        BerserkStep(.75f);
        if (source == "poison")
            _enemies.Poison(id, 200, 1);
        BerserkStep(.5f);
        if (source == "pet")
            Assert.AreEqual(29, _enemies.ApplyDamageFrom(id, 100, State.Time, _combat, a.Position).ToHp);
        if (source == "execute")
            Assert.AreEqual(29, _enemies.Execute(id, State.Time, _combat).ToHp);
        if (source == "pierce")
            Pierce(id);
        if (source == "axe")
            Assert.AreEqual(29, Chop().ToHp);
        var owner = source == "pet" ? DamageOwner.Pet : DamageOwner.Friendly;
        Assert.AreEqual((1f, 1.75f, owner), (a.Health.Current, a.ArenaBinding.Value.ProtectionLeft, a.ArenaBinding.Value.LethalOwner.Value));
        Assert.Zero(Chop().Applied);
        Assert.Zero(_enemies.Execute(id, State.Time, _combat).Applied);
        _enemies.ApplyDamageFrom(id, 100, State.Time, _combat, a.Position);
        Pierce(id);
        _enemies.Poison(id, 200, 1);
        BerserkStep(1.749f);
        Assert.Zero(axes);
        Assert.Zero(deaths.Count);
        Assert.AreEqual(1, a.Health.Current);
        Assert.False(_enemies.Execute(id, State.Time, _combat).Killed);
        Assert.AreEqual(99, a.Health.Heal(200));
        BerserkStep(.001f);
        Assert.AreEqual(owner, deaths.Single().Source);
        Assert.AreEqual(source == "axe" ? 1 : 0, axes);
        Assert.AreEqual((opening.Totals.Kills + 1, opening.Totals.Damage + 99), (State.ArenaTotals.Kills, State.ArenaTotals.Damage));
        Assert.Zero(_enemies.Execute(id, State.Time, _combat).Applied);
    }

    [TestCase(30.001f, false), TestCase(30f, true), TestCase(29.999f, true), TestCase(.375f, true)]
    public void BerserkerDBoundaryAndFractionalFloor(float hp, bool active)
    {
        BerserkerOpening();
        var a = Member(1);
        var h = a.Health;
        int id = a.Id;
        h.SetExternalInvulnerable(true);
        Assert.True(_enemies.ApplyGuardPiercingDamage(id, 150, State.Time, _combat).Blocked);
        h.SetExternalInvulnerable(false);
        foreach (float n in new[] { -5f, 0, float.NaN })
            Assert.Zero(_enemies.ApplyDamage(id, n, State.Time, _combat).Applied);
        h.GrantShield(10, this);
        a.DamageTaken.Base = .5f;
        _enemies.ApplyHeroDamage(id, 20, State.Time, _combat);
        Assert.AreEqual(100, h.Current);
        Assert.Null(a.ArenaBinding.Value.BerserkAt);
        _enemies.ApplyDamage(id, 10, State.Time, _combat);
        Assert.AreEqual(5, h.Heal(20));
        a.DamageTaken.Base = 1;
        _enemies.ApplyHeroDamage(id, 100 - hp, State.Time, _combat);
        Assert.AreEqual(hp, h.Current, .00001);
        Assert.AreEqual(active, a.ArenaBinding.Value.BerserkAt.HasValue);
        if (hp < 1)
        {
            Assert.Zero(_enemies.ApplyDamage(id, 100, State.Time, _combat).ToHp);
            Assert.AreEqual(hp, h.Current);
            Assert.Zero(_enemies.Execute(id, State.Time, _combat).Applied);
            Assert.AreEqual(hp, h.Current);
        }
        h.Heal(1000);
        BerserkStep(1);
        _enemies.ApplyDamage(id, 80, State.Time, _combat);
        Assert.AreEqual(active ? 2 : 3, a.ArenaBinding.Value.ProtectionLeft);
        BerserkStep(4);
        Assert.AreEqual(hp >= 1, a.IsAlive);
        Assert.AreEqual(hp >= 1, _enemies.Execute(id, State.Time, _combat).Killed);
    }

    [TestCase(false), TestCase(true)]
    public void BerserkerRepairKeepsFrozenFactsAndFirstOwner(bool custom)
    {
        var opening = BerserkerOpening(custom);
        var actor = Member(1);
        int deaths = 0;
        Observe<Action<EnemyDeath>>("Died", d =>
        {
            deaths++;
            Assert.AreEqual(DamageOwner.Pet, d.Source);
        });
        void Replace()
        {
            int id = actor.Id;
            var before = actor.ArenaBinding.Value;
            float hp = actor.Health.Current;
            _world.Dt = .125f;
            Step(id);
            var summon = _enemies.SpawnSummon(actor.Spec.Id, Vector3.Zero);
            Assert.AreSame(actor, summon);
            Assert.Null(summon.ArenaBinding);
            CheckSpeed(summon, 1);
            _enemies.Despawn(summon.Id);
            Until(() => State.ArenaEnemyId(1) > id);
            actor = Member(1);
            Assert.AreEqual(before with { Id = actor.Id }, actor.ArenaBinding.Value);
            Assert.AreEqual(hp, actor.Health.Current);
            CheckSpeed(actor, !before.BerserkAt.HasValue ? 1.05f : custom ? 1.176f : 1.26f);
            Assert.False(_enemies.Despawn(id));
            Assert.Zero(_enemies.Execute(id, State.Time, _combat).Applied);
        }
        Replace();
        _enemies.ApplyDamage(actor.Id, 75, State.Time, _combat);
        Assert.AreEqual(!custom, actor.ArenaBinding.Value.BerserkAt.HasValue);
        _enemies.ApplyDamage(actor.Id, 1, State.Time, _combat);
        Assert.AreEqual(custom ? 1.75 : 3, actor.ArenaBinding.Value.ProtectionLeft);
        Replace();
        BerserkStep(.5f);
        Replace();
        _enemies.ApplyDamageFrom(actor.Id, 50, State.Time, _combat, actor.Position);
        Assert.AreEqual(custom ? .625 : 1, actor.Health.Current);
        Replace();
        actor.Health.Heal(100);
        Replace();
        BerserkStep(custom ? 1.125f : 2.375f);
        Replace();
        Replace();
        Assert.Zero(deaths);
        _run.ResolveArenaPause();
        BerserkStep(0);
        Assert.AreEqual(.125, actor.ArenaBinding.Value.ProtectionLeft);
        BerserkStep(.125f);
        Assert.AreEqual(1, deaths);
        Assert.IsNull(actor.ArenaBinding);
        Stop();
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(1) > 0);
        Assert.Null(Member(1).ArenaBinding.Value.BerserkAt);
        Assert.Null(Member(1).ArenaBinding.Value.LethalOwner);
        Assert.AreEqual(opening.Plan.Modifiers.Single(), Member(1).ArenaBinding.Value.Modifier);
    }

    [TestCase(false), TestCase(true)]
    public void BerserkerCommitmentAcrossActivationAndExpiry(bool custom)
    {
        BerserkerOpening(custom);
        var actor = Member(1);
        _world.Dt = .05f;
        _blocked = true;
        _world.PlayerPosition = actor.Position + Vector3.UnitX;
        var commits = new List<float>();
        Observe<Func<Attack, float>>("Committing", attack =>
        {
            commits.Add(attack.Scaled);
            return attack.Scaled;
        });
        float hp = State.PlayerHp;
        Until(() => commits.Count > 0);
        Assert.AreEqual(11.5, commits.Single(), .0001);
        _enemies.ApplyDamage(actor.Id, 80, State.Time, _combat);
        actor.Health.Heal(100);
        Until(() => State.PlayerHp < hp);
        Assert.AreEqual(11.5, hp - State.PlayerHp, .001);
        hp = State.PlayerHp;
        Until(() => State.PlayerHp < hp);
        Assert.AreEqual(custom ? 13.915 : 14.95, hp - State.PlayerHp, .001);
        Until(() => actor.ArenaBinding.Value.ProtectionLeft == 0);
        int n = commits.Count;
        Until(() => commits.Count > n);
        Assert.AreEqual(custom ? 13.915 : 14.95, commits.Last(), .0001);
        TestContext.WriteLine("commit " + string.Join(" ", commits));
    }

    [TestCase("shaman"), TestCase("jackal-priest")]
    public void BerserkerNativeSupportNeverRescindsADeath(string body)
    {
        BerserkerOpening();
        var a = Member(1);
        var healer = _enemies.SpawnSummon(new ContentId("enemy." + body), a.Position);
        Assert.Null(healer.ArenaBinding);
        Pierce(a.Id);
        Until(() => a.Health.Current > 1 || !a.IsAlive);
        Assert.True(a.IsAlive);
        var b = a.ArenaBinding.Value;
        TestContext.WriteLine($"{body} hp={a.Health.Current} elapsed={b.BerserkAge}");
        Assert.AreEqual(DamageOwner.Friendly, b.LethalOwner);
        if (body == "shaman")
            CheckSpeed(a, 1.3f);
        else
            Assert.AreEqual(a.Id, ((ShamanBehaviour)healer.Behaviour).MendTargetId);
        BerserkStep(b.ProtectionLeft);
        Assert.False(a.IsAlive);
    }

    [TestCase(16, "frog", 1.26f), TestCase(16, "scorpion", 1.26f), TestCase(16, "bullfrog", 1.26f)]
    [TestCase(26, "frog", 1.30f), TestCase(51, "bullfrog", 1.30f)]
    public void BerserkerGrowthAndControl(int wave, string body, float factor)
    {
        bool Eligible(ArenaArrival a) => a.Id.Value == "enemy." + body && !a.Elite && a.Role == ArenaRole.Required;
        var source = Reach(wave, ArenaObjective.Horde, p => p.Arrivals.Any(Eligible));
        Stop();
        int n = source.Plan.Arrivals.First(Eligible).Ordinal;
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(n, new ContentId("modifier.berserker")));
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        Until(() => State.ArenaEnemyId(n) > 0);
        var a = Member(n);
        float max = a.Health.MaxHp.Value;
        float trigger = max * .3f;
        float Commit() => (float)typeof(EnemyAgent).GetMethod("CommitContact", Internal)
            .Invoke(a, new object[] { 1f });
        float ordinary = Commit();
        Assert.AreEqual(a.ContactDamage.Value, ordinary);
        CheckSpeed(a, opening.Plan.RegularGrowth.Value.MoveFactor);
        _enemies.ApplyHeroDamage(a.Id, max - trigger - .25f, State.Time, _combat);
        Assert.Null(a.ArenaBinding.Value.BerserkAt);
        _enemies.ApplyHeroDamage(a.Id, a.Health.Current - trigger, State.Time, _combat);
        Assert.AreEqual(trigger, a.Health.Current);
        Assert.AreEqual(3, a.ArenaBinding.Value.ProtectionLeft);
        CheckSpeed(a, factor);
        float boosted = Commit();
        Assert.AreEqual(ordinary * 1.3, boosted, .0001);
        TestContext.WriteLine($"seed={source.Seed} W{wave} {body} {n} max={max:R} trigger={trigger:R} speed={a.MoveSpeed.Value:R} contact={ordinary:R} boosted={boosted:R}");
        _enemies.Haste(a.Id, .2f, .25f);
        CheckSpeed(a, 1.3f);
        _enemies.Slow(a.Id, .2f, .5f);
        CheckSpeed(a, 1.04f);
        _enemies.Stun(a.Id, .125f);
        _enemies.Root(a.Id, .5f);
        Assert.True(a.CrowdControl.IsStunned && a.CrowdControl.IsRooted);
        BerserkStep(.25f);
        CheckSpeed(a, factor * .8f);
        BerserkStep(.25f);
        CheckSpeed(a, factor);
        Assert.AreEqual(2.5, a.ArenaBinding.Value.ProtectionLeft);
    }

    [TestCase(0, 5f, 6f), TestCase(5, 5.25f, 6.3f)]
    [TestCase(10, 5.5f, 6.5f), TestCase(15, 5.75f, 6.5f)]
    public void BerserkerMovement(int wavePercent, float normal, float active)
    {
        BerserkerOpening(movePercent: wavePercent);
        var a = Member(1);
        Assert.AreEqual(normal, a.MoveSpeed.Value, .00001);
        _enemies.ApplyDamage(a.Id, 70, State.Time, _combat);
        Assert.AreEqual(active, a.MoveSpeed.Value, .00001);
        _enemies.Haste(a.Id, .2f, .5f);
        Assert.AreEqual(6.5, a.MoveSpeed.Value, .00001);
        _enemies.Slow(a.Id, .2f, .25f);
        Assert.AreEqual(5.2, a.MoveSpeed.Value, .00001);
        BerserkStep(.5f);
        Assert.AreEqual(active, a.MoveSpeed.Value, .00001);
        BerserkStep(2.5f);
        Assert.AreEqual(active, a.MoveSpeed.Value, .00001);
    }

    [TestCase(true), TestCase(false)]
    public void BerserkerKillshotStillExecutesTheNextTarget(bool protectedFirst)
    {
        BerserkerOpening();
        var a = Member(1);
        _enemies.ApplyDamage(a.Id, 90, State.Time, _combat);
        if (!protectedFirst)
            BerserkStep(3);
        _world.PlayerPosition = a.Position - Vector3.UnitX * 3;
        BerserkStep(.05f);
        var other = _enemies.SpawnSummon(a.Spec.Id, a.Position + Vector3.UnitX * 3);
        _enemies.ApplyDamage(other.Id, other.Health.Current * .9f, State.Time, _combat);
        var executions = new List<int>();
        var hits = new List<int>();
        using var e = _hub.Subscribe<KillshotExecuted>(v => executions.Add(v.EnemyId));
        using var h = _hub.Subscribe<KillshotHit>(v => hits.Add(v.EnemyId));
        var shot = (KillshotHandler)typeof(RunSession).GetField("_killshot", Internal).GetValue(_run);
        shot.Apply(new Killshot(.1f, 1, 25, 8, .15f, .4f, .15f, 1), this);
        BerserkStep(.125f);
        CollectionAssert.AreEqual(new[] { a.Id, other.Id }, hits);
        CollectionAssert.AreEqual(protectedFirst ? new[] { other.Id } : hits.ToArray(), executions);
        Assert.False(other.IsAlive);
        Assert.AreEqual(protectedFirst, a.IsAlive);
        if (protectedFirst)
        {
            Assert.AreEqual(1, a.Health.Current);
            BerserkStep(3);
            Assert.False(a.IsAlive);
            Assert.AreEqual(1, executions.Count);
        }
    }

    [TestCase(false), TestCase(true)]
    public void BerserkerExecuteBypassesShieldAndImmunityWithoutEarlyDeath(bool threshold)
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        if (threshold)
            _enemies.ApplyHeroDamage(a.Id, 70, State.Time, _combat);
        a.Health.GrantShield(50, this);
        a.Health.SetExternalInvulnerable(true);
        var result = _enemies.Execute(a.Id, State.Time, _combat);
        Assert.AreEqual(threshold ? 29 : 99, result.ToHp);
        Assert.False(result.Killed || result.Blocked);
        Assert.AreEqual(50, a.Health.GrantedShield);
        Assert.True(_enemies.ApplyHeroDamage(a.Id, 100, State.Time, _combat).Blocked);
        Assert.AreEqual((1f, 3f, DamageOwner.Friendly), (a.Health.Current, a.ArenaBinding.Value.ProtectionLeft, a.ArenaBinding.Value.LethalOwner.Value));
        BerserkStep(2.999f);
        a.Health.Heal(99);
        Assert.Zero(_enemies.Execute(a.Id, State.Time, _combat).ToShield);
        BerserkStep(.001f);
        Assert.AreEqual((opening.Totals.Kills + 1, opening.Totals.Damage + 198), (State.ArenaTotals.Kills, State.ArenaTotals.Damage));
    }

    [TestCase(true), TestCase(false)]
    public void BerserkerActivationInsideTickAndDueBeforeImpacts(bool lethal)
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        var shots = Read<ProjectileSystem>("Projectiles");
        void Fire(float damage) => shots.Fire(new Projectile(new ContentId("shot.test"), 0,
            a.Position + Vector3.UnitX, a.Position, 10, .1f, damage, ShotSide.AtEnemies), State.Time);
        Fire(lethal ? 150 : 70);
        BerserkStep(.125f);
        Assert.AreEqual(3, a.ArenaBinding.Value.ProtectionLeft);
        BerserkStep(2.875f);
        Fire(100);
        BerserkStep(.125f);
        Assert.False(a.IsAlive);
        Assert.AreEqual((opening.Totals.Kills + 1, opening.Totals.Damage + (lethal ? 99 : 100)),
            (State.ArenaTotals.Kills, State.ArenaTotals.Damage));
    }

    [TestCase(false), TestCase(true)]
    public void BerserkerSimultaneousFinalDeaths(bool defeat)
    {
        BerserkerOpening();
        _world.HostileClaims = 0;
        _combat.Health.SetExternalInvulnerable(true);
        var a = Member(1);
        Until(() =>
        {
            if (State.EnemiesLeft <= 2 && _enemies.LivingCount() == 2)
                return true;
            foreach (var other in _enemies.Registry.Alive)
                if (other.IsAlive && other.Id != a.Id && State.EnemiesLeft > 2)
                {
                    Pierce(other.Id);
                    break;
                }
            return false;
        });
        var last = _enemies.Registry.Alive.ToArray().Single(o => o.IsAlive && o.Id != a.Id);
        var before = State.ArenaTotals;
        Pierce(a.Id);
        BerserkStep(2.875f);
        Assert.AreEqual((before.Kills, 2), (State.ArenaTotals.Kills, State.EnemiesLeft));
        var deaths = new List<int>();
        using var watch = _hub.Subscribe<EnemyDied>(d => deaths.Add(d.Id));
        int id = a.Id, second = last.Id;
        _enemies.Execute(second, State.Time, _combat);
        if (defeat)
        {
            _combat.Health.SetExternalInvulnerable(false);
            LethalShot();
        }
        BerserkStep(.125f);
        CollectionAssert.AreEqual(new[] { second, id }, deaths);
        Assert.AreEqual(before.Kills + 2, State.ArenaTotals.Kills);
        Assert.AreEqual(defeat ? 0 : 1, _clears);
        Assert.AreEqual(defeat ? ArenaOutcome.Death : ArenaOutcome.None, State.ArenaOutcome);
        Assert.AreEqual(defeat ? 15 : 16, State.ArenaTotals.Cleared);
    }

    [TestCase(true), TestCase(false)]
    public void BerserkerWarmHitsRepairExpiryAndDrain(bool lethal)
    {
        var opening = BerserkerOpening();
        _combat.Health.SetExternalInvulnerable(true);
        var cues = new ArenaCues(_run);
        int id = Member(1).Id, repairs = 0, pass = 0;
        _blocked = true;
        _world.PlayerPosition = Member(1).Position + Vector3.UnitX;
        AllocationAssert.None(() =>
        {
            if (pass++ != 0)
                _enemies.ApplyHeroDamage(id, lethal ? 150 : 70, State.Time, _combat);
            cues.Bind(id);
            cues.Read(0, out _);
            Step();
        }, 1);
        Assert.AreEqual(2.875, Member(1).ArenaBinding.Value.ProtectionLeft);
        AllocationAssert.None(() =>
        {
            _enemies.Registry.TryGet(id, out var a);
            a.Health.Heal(.125f);
            _enemies.ApplyHeroDamage(id, .125f, State.Time, _combat);
            if (lethal)
            {
                _enemies.Execute(id, State.Time, _combat);
                _enemies.ApplyDamageFrom(id, 50, State.Time, _combat, a.Position);
            }
            cues.Read(0, out _);
        }, 128);
        _blocked = false;
        AllocationAssert.None(() =>
        {
            Step(id);
            cues.Release(id);
            for (int i = 0; i < 16 && State.ArenaEnemyId(1) == 0; i++)
                Step();
            if (State.ArenaEnemyId(1) > id)
                repairs++;
            id = State.ArenaEnemyId(1);
            cues.Bind(id);
            cues.Read(0, out _);
        }, 32);
        Assert.AreEqual(33, repairs);
        _world.PlayerPosition = Member(1).Position + Vector3.UnitX;
        AllocationAssert.None(() => Step(), 22);
        Assert.AreEqual(!lethal, State.IsEnemyAlive(id));
        Assert.AreEqual(opening.Totals.Kills + (lethal ? 1 : 0), State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + (lethal ? 99 : 70) + 129 * .125, State.ArenaTotals.Damage);
        AllocationAssert.None(() => { cues.Clear(); _run.End(); }, 8);
    }

    [TestCase(false), TestCase(true)]
    public void BerserkerLeapCommitment(bool activateBeforeCrouch)
    {
        var source = Reach(16, ArenaObjective.Horde, p => p.Arrivals.Any(r =>
            r.Id.Value == "enemy.bullfrog" && !r.Elite && r.Group == 1));
        Stop();
        int n = source.Plan.Arrivals.First(r => r.Id.Value == "enemy.bullfrog" && !r.Elite).Ordinal;
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(n, new ContentId("modifier.berserker")));
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(n) > 0);
        var a = Member(n);
        foreach (var other in _enemies.Registry.Alive)
            if (other.Id != a.Id)
                _enemies.Stun(other.Id, 10);
        _blocked = true;
        _world.PlayerPosition = a.Position + Vector3.UnitX * 6;
        if (activateBeforeCrouch)
            _enemies.ApplyHeroDamage(a.Id, 60, State.Time, _combat);
        Until(() => a.Behaviour is ChaserBehaviour { State: ChaserState.Crouch });
        float before = State.PlayerHp;
        if (!activateBeforeCrouch)
            _enemies.ApplyHeroDamage(a.Id, 60, State.Time, _combat);
        Until(() => a.Behaviour is ChaserBehaviour { State: ChaserState.Air });
        _world.PlayerPosition = a.Position;
        Until(() => State.PlayerHp < before);
        Assert.AreEqual(activateBeforeCrouch ? 22.425 : 17.25, before - State.PlayerHp, .001);
    }

    [Test]
    public void BerserkerSurvivalRetiresPendingWithoutCredit()
    {
        var source = Reach(16, ArenaObjective.Survival, p => p.Arrivals[0].Id.Value == "enemy.scorpion");
        Stop();
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(1, new ContentId("modifier.berserker")));
        StartWithClosedGates(opening);
        _combat.Health.SetExternalInvulnerable(true);
        _combat.Weapon.FireRate.Base = 0;
        _world.Dt = .125f;
        Until(() => State.ArenaEnemyId(1) > 0);
        _blocked = true;
        Until(() => State.ArenaSurvivalRemaining <= .5f);
        var a = Member(1);
        Pierce(a.Id);
        Assert.AreEqual(3, a.ArenaBinding.Value.ProtectionLeft);
        Until(() => State.ArenaPhase == ArenaRunPhase.Rest);
        Assert.AreEqual(1, _clears);
        Assert.IsNull(a.ArenaBinding);
        Assert.Zero(_enemies.Registry.AliveCount);
        Accept();
        Admit();
        BerserkStep(4);
        Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
    }

    [Test]
    public void BerserkerPresentationParity()
    {
        var opening = BerserkerOpening();
        Stop();
        var reference = new List<object>();
        var rate = UnityEngine.Application.targetFrameRate;
        try
        {
            foreach (int quality in new[] { -1, 0, 1, 2 })
            {
                bool show = quality >= 0;
                if (show)
                    UnityEngine.Application.targetFrameRate = new MobilePresentation((MobilePresentation.Tier)quality).FrameRate(false);
                var trace = new List<object>();
                StartWithClosedGates(opening);
                _combat.Weapon.FireRate.Base = 0;
                _world.Dt = .125f;
                var cues = new ArenaCues(_run);
                _hub.Subscribe<EnemySpawned>(e => { if (show) cues.Bind(e.Id); });
                _hub.Subscribe<EnemyDied>(e => cues.Release(e.Id));
                Observe<Func<Attack, float>>("Committing", attack => { trace.Add(attack); return attack.Scaled; });
                Observe<Action<EnemyDeath>>("Died", death => trace.Add(death));
                Until(() => State.ArenaEnemyId(1) > 0);
                var a = Member(1);
                _world.HostileClaims = opening.Plan.Cap - 1;
                _world.PlayerPosition = a.Position + Vector3.UnitX;
                _enemies.ApplyDamageFrom(a.Id, 200, State.Time, _combat, a.Position);
                for (int tick = 0; tick < 26; tick++)
                {
                    if (tick == 6)
                    {
                        a.Health.Heal(25);
                        _enemies.Slow(a.Id, .2f, .5f);
                    }
                    if (show)
                    {
                        if (tick % 4 == 0)
                            _run.ResolveArenaPause();
                        cues.Read(0, out _);
                    }
                    trace.Add((a.Id, a.Health.Current, a.ArenaBinding, a.MoveSpeed.Value));
                    Step();
                    foreach (var intent in _intents.EnemyMoves)
                        trace.Add((intent.Id, intent.Velocity, intent.FacingXZ, intent.LandingPosition));
                    trace.Add((State.Time, State.PlayerHp, State.ArenaTotals, State.ArenaPhase, State.Xp, _random.Capture()));
                }
                Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
                Assert.Zero(cues.Count);
                if (show)
                    CollectionAssert.AreEqual(reference, trace);
                else
                    reference = trace;
                Stop();
            }
        }
        finally
        {
            UnityEngine.Application.targetFrameRate = rate;
        }
    }

    [Test]
    public void BerserkerNextDrawAfterHistoricalZeroOpening()
    {
        int seed = Enumerable.Range(1, 200).First(s =>
            ArenaDiskTests.Draw(_catalog, 17, s).Modifiers.Any(m => m.Effect is ArenaPlan.Berserker) &&
            ArenaDiskTests.Draw(_catalog, 16, s).Objective == ArenaObjective.Normal);
        var key = ArenaDiskTests.Draw(_catalog, 16, seed).Random;
        var source = Reach(16, ArenaObjective.Normal, p => p.Random.Equals(key));
        Stop();
        var original = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial());
        Start(seed, opening: original);
        Assert.IsEmpty(State.FreezeArenaPlan().Modifiers);
        for (int i = 0; i < 2000 && !_run.OpeningRecorder.NeedsCapture; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        var rest = Accept();
        var mod = rest.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Berserker);
        Assert.AreEqual(17, rest.Plan.Wave);
        Assert.AreSame(rest.Plan, Admit().Plan);
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        for (int i = 0; i < 800 && State.ArenaEnemyId(mod.Ordinal) == 0; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        var a = Member(mod.Ordinal);
        Assert.AreEqual(mod, a.ArenaBinding.Value.Modifier);
        Pierce(a.Id);
        Assert.AreEqual((1f, 3f), (a.Health.Current, a.ArenaBinding.Value.ProtectionLeft));
        TestContext.WriteLine($"production successor seed={seed} W17 {mod.Ordinal} {a.Spec.Id}");
    }

    [TestCase(null), TestCase("armored"), TestCase("haste"), TestCase("shielded")]
    [TestCase("regeneration"), TestCase("berserker")]
    public void BerserkerRetirementClearsTheSameRentalForEverySuccessor(string next)
    {
        var opening = BerserkerOpening();
        var body = Member(1);
        int prior = body.Id, deaths = 0;
        Observe<Action<EnemyDeath>>("Died", _ => deaths++);
        var cues = new ArenaCues(_run);
        Assert.True(cues.Bind(prior));
        Pierce(prior);
        Assert.True(cues.Read(0, out var flame));
        Assert.AreEqual((ArenaCues.Glyph.Swords, 1f), (flame.Style.Icon, flame.Flame));
        Assert.AreEqual(DamageOwner.Friendly, body.ArenaBinding.Value.LethalOwner);

        ArenaPlan.Modifier? assignment = next == null ? null :
            ArenaDiskTests.WithSelection(opening, ArenaBalance.Initial(),
                new ArenaPlan.Assignment(1, new ContentId("modifier." + next))).Plan.Modifiers.Single();
        typeof(EnemySystem).GetMethod("RetireWave", Internal).Invoke(_enemies, null);
        cues.Release(prior);
        typeof(ArenaEnemyRuntime).GetMethod("Begin", Internal).Invoke(Runtime, new object[] { 16 });
        typeof(ArenaEnemyRuntime).GetMethod("Admit", Internal).Invoke(Runtime,
            new object[] { 16, 1, body.Spec.Id, ArenaRole.Required, 0, false, assignment });
        var fresh = RentRegular("scorpion", 6, 16, ordinal: 1);
        Assert.AreSame(body, fresh);
        Assert.Greater(fresh.Id, prior);
        Assert.False(cues.Bind(prior));
        Assert.True(cues.Bind(fresh.Id));
        Assert.Zero(_enemies.Execute(prior, State.Time, _combat).Applied);
        typeof(ArenaEnemyRuntime).GetMethod("Advance", Internal).Invoke(Runtime,
            new object[] { 4f, State.Time + 4, _enemies, _combat });
        var state = fresh.ArenaBinding.Value;
        Assert.AreEqual(assignment, state.Modifier);
        Assert.Null(state.BerserkAt);
        Assert.Null(state.LethalOwner);
        Assert.Zero(state.ProtectionLeft);
        Assert.AreEqual(100, fresh.Health.Current);
        Assert.AreEqual(next == "shielded" ? 40 : 0, fresh.Health.GrantedShield);
        CheckSpeed(fresh, next == "haste" ? 1.2075f : 1.05f);
        if (cues.Read(0, out var frame))
        {
            Assert.AreNotEqual(ArenaCues.Glyph.Swords, frame.Style.Icon);
            Assert.Zero(frame.Flame);
        }
        Assert.Zero(deaths);
    }

    [TestCase(true), TestCase(false)]
    public void BerserkerShieldOverflowAndExecutionAtDeadline(bool latched)
    {
        var opening = BerserkerOpening();
        var a = Member(1);
        int id = a.Id;
        var hits = new List<Hit>();
        var deaths = new List<EnemyDeath>();
        Observe<Action<Hit>>("AcceptedHit", hits.Add);
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        a.Health.GrantShield(10, this);
        a.DamageTaken.Base = .5f;
        var first = _enemies.ApplyDamageFrom(id, latched ? 300 : 160, State.Time, _combat, a.Position);
        Assert.AreEqual((0f, latched ? 99f : 70f, false, false),
            (first.ToShield, first.ToHp, first.Blocked, first.Killed));
        Assert.AreEqual(10, hits.Single().GrantedAbsorbed);
        Assert.AreEqual(latched, hits.Single().LethalPrevented);
        Assert.AreEqual(3, a.ArenaBinding.Value.ProtectionLeft);
        BerserkStep(2.875f);
        a.Health.Heal(100);
        Assert.AreEqual(5, _enemies.ApplyDamage(id, 10, State.Time, _combat).ToHp);
        Assert.AreEqual(.125, a.ArenaBinding.Value.ProtectionLeft);
        BerserkStep(.125f);
        Assert.AreEqual(!latched, _enemies.Execute(id, State.Time, _combat).Killed);
        Assert.AreEqual(latched ? DamageOwner.Pet : DamageOwner.Friendly, deaths.Single().Source);
        BerserkStep(.125f);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        Assert.AreEqual(opening.Totals.Damage + (latched ? 104 : 170), State.ArenaTotals.Damage);
    }
}
