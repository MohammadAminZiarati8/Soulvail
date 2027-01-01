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
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private ArenaSnapshot RegenOpening(float delay = 2, float rate = 5, float limit = 40, bool measure = false)
    {
        var original = _catalog;
        try
        {
            var id = new ContentId("enemy.scorpion");
            var source = Reach(16, ArenaObjective.Normal, p => p.Arrivals[0].Id == id &&
                p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
            Stop();
            var f = original.Enemy(id);
            var ruler = new EnemySpec(id, f.NameKey, 100 / 1.45f, f.MoveSpeed, f.TargetPriority, f.ThreatCost,
                f.XpValue, false, f.ContactDamage, f.Reach, f.WindupTime, f.RecoverTime, f.AggroRange,
                f.Behaviour, isLight: f.IsLight, skitter: f.Skitter);
            _catalog = new ContentCatalog(original.Characters,
                original.Enemies.Select(e => e.Id == id ? ruler : e).ToArray(), original.Modes,
                original.Skills, original.Trees, original.Bosses, original.Paths);
            var settings = ArenaBalance.Initial();
            settings.Effects = settings.Effects with { RegenDelaySeconds = delay, RegenHpPerSecond = rate, RegenLifetimeHp = limit };
            var opening = ArenaDiskTests.WithSelection(source, settings,
                new ArenaPlan.Assignment(1, new ContentId("modifier.regeneration")));
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            _world.Dt = .125f;
            if (measure)
            {
                Until(() => State.ArenaWarnings > 0);
                _world.HostileClaims = opening.Plan.Cap - 1;
                AllocationAssert.None(() => Step(), 9);
            }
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

    private void AdvanceRegen(float dt)
    {
        _world.Dt = dt;
        Step();
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void RegenerationTimeline(int partition)
    {
        var opening = RegenOpening();
        var actor = Member(1);
        var random = _random.Capture();
        var cues = new ArenaCues(_run);
        Assert.True(cues.Bind(actor.Id));
        double healed = 0;
        using var watch = _hub.Subscribe<EnemyHealed>(e => healed += e.Amount);
        void Check(float hp, float spent, float wait, bool active)
        {
            var state = actor.ArenaBinding.Value;
            Assert.AreEqual((5f, 40f, active, spent == 40), (state.HealRate, state.HealLimit, state.Healing, state.Exhausted));
            Assert.AreEqual(wait, state.HealDelay, .000001);
            Assert.AreEqual(spent, state.Healed, .00001);
            Assert.AreEqual(spent, healed, .00001);
            Assert.AreEqual(hp, actor.Health.Current, .00001);
            Assert.True(cues.Read(0, out var frame));
            Assert.AreEqual(active ? ArenaCues.Glyph.Healing : spent == 40 ? ArenaCues.Glyph.None : ArenaCues.Glyph.Plus,
                frame.Style.Icon);
            Assert.AreEqual(active, frame.HealingTime > 0);
            TestContext.WriteLine($"t={state.ActiveSeconds:F7} hp={actor.Health.Current:R} spent={state.Healed:R} wait={state.HealDelay:F7} active={active}");
        }
        void Period(int millis)
        {
            int i = 0;
            while (millis > 0)
            {
                int n = Math.Min(millis, partition switch { 0 => millis, 1 => 125, 2 => i++ % 2 == 0 ? 1750 : 750, _ => 5 });
                AdvanceRegen(n / 1000f);
                millis -= n;
            }
        }
        Check(100, 0, 0, false);
        _enemies.ApplyHeroDamage(actor.Id, 60, State.Time, _combat);
        Check(40, 0, 2, false);
        if (partition == 0)
        {
            AdvanceRegen(1.999f);
            Check(40, 0, .001f, false);
            AdvanceRegen(.001f);
            Check(40, 0, 0, false);
            AdvanceRegen(.001f);
            Check(40.005f, .005f, 0, true);
            AdvanceRegen(.999f);
        }
        else
            Period(3000);
        Check(45, 5, 0, true);
        _enemies.ApplyDamageFrom(actor.Id, 10, State.Time, _combat, actor.Position);
        Check(35, 5, 2, false);
        Period(2500);
        Check(37.5f, 7.5f, 0, true);
        _enemies.ApplyGuardPiercingDamage(actor.Id, 10, State.Time, _combat);
        Check(27.5f, 7.5f, 2, false);
        Period(8500);
        Check(60, 40, 0, false);
        AdvanceRegen(30);
        Check(60, 40, 0, false);
        _enemies.ApplyDamage(actor.Id, 20, State.Time, _combat);
        AdvanceRegen(60);
        Check(40, 40, 0, false);
        Assert.AreEqual(opening.Totals.Damage + 100, State.ArenaTotals.Damage);
        Assert.AreEqual(random, _random.Capture());
    }

    [Test]
    public void RegenerationClampsAndRespectsExternalHealing()
    {
        RegenOpening();
        var actor = Member(1);
        AdvanceRegen(25);
        _enemies.ApplyHeroDamage(actor.Id, 2, State.Time, _combat);
        AdvanceRegen(3);
        AdvanceRegen(30);
        Assert.AreEqual((100f, 2d, false), (actor.Health.Current, actor.ArenaBinding.Value.Healed, actor.ArenaBinding.Value.Healing));
        _enemies.ApplyHeroDamage(actor.Id, 10, State.Time, _combat);
        AdvanceRegen(1);
        Assert.AreEqual(4, actor.Health.Heal(4));
        AdvanceRegen(1);
        Assert.AreEqual((94f, 2d, 0d), (actor.Health.Current, actor.ArenaBinding.Value.Healed, actor.ArenaBinding.Value.HealDelay));
        AdvanceRegen(.5f);
        Assert.True(actor.ArenaBinding.Value.Healing);
        Assert.AreEqual(3.5f, actor.Health.Heal(99));
        Assert.False(actor.ArenaBinding.Value.Healing);
        AdvanceRegen(20);
        Assert.AreEqual(4.5, actor.ArenaBinding.Value.Healed);
        _enemies.ApplyHeroDamage(actor.Id, 50, State.Time, _combat);
        AdvanceRegen(12);
        Assert.AreEqual((85.5f, 40d, true), (actor.Health.Current, actor.ArenaBinding.Value.Healed, actor.ArenaBinding.Value.Exhausted));
    }

    [TestCase("shaman")]
    [TestCase("jackal-priest")]
    public void RegenerationAndNativeHealingAreIndependent(string body)
    {
        RegenOpening();
        var actor = Member(1);
        var caster = _enemies.SpawnSummon(new ContentId("enemy." + body), actor.Position);
        _enemies.ApplyDamage(actor.Id, 64, State.Time, _combat);
        int pulses = 0;
        using var watch = _hub.Subscribe<EnemyHealed>(e => pulses++);
        Until(() => actor.Health.Current > 36 + actor.ArenaBinding.Value.Healed + .01);
        var b = actor.ArenaBinding.Value;
        TestContext.WriteLine($"{body} hp={actor.Health.Current} own={b.Healed} delay={b.HealDelay}");
        Assert.AreEqual(Math.Max(0, b.ActiveSeconds - 2) * 5, b.Healed, .00001);
        if (body == "jackal-priest")
        {
            var priest = (ShamanBehaviour)caster.Behaviour;
            Assert.AreEqual(actor.Id, priest.MendTargetId);
            _enemies.ApplyHeroDamage(caster.Id, 1, State.Time, _combat);
            Assert.AreNotEqual(ShamanState.Mend, priest.State);
        }
        else
        {
            Assert.Positive(pulses);
            Assert.Positive(actor.CrowdControl.Remaining(_enemies.Statuses.Hasted));
        }
        _enemies.Despawn(caster.Id);
        AdvanceRegen(3);
        Assert.Greater(actor.ArenaBinding.Value.Healed, b.Healed);
    }

    [TestCase(2, 5, 40)]
    [TestCase(.75f, 5, 40)]
    [TestCase(2, 3.125f, 40)]
    [TestCase(2, 5, 19.375f)]
    public void RegenerationRepairAndFrozenOpening(float delay, float rate, float cap)
    {
        var opening = RegenOpening(delay, rate, cap);
        var actor = Member(1);
        var binding = actor.ArenaBinding.Value;
        var random = _random.Capture();
        void Replace()
        {
            for (int i = 0; i < 2; i++)
            {
                var old = actor.ArenaBinding.Value;
                float hp = actor.Health.Current;
                _world.Dt = .125f;
                Step(old.Id);
                var other = _enemies.SpawnSummon(actor.Spec.Id, Vector3.Zero);
                Assert.AreSame(actor, other);
                Assert.IsNull(other.ArenaBinding);
                _enemies.Despawn(other.Id);
                Until(() => State.ArenaEnemyId(1) > old.Id);
                actor = Member(1);
                Pierce(old.Id);
                Assert.AreEqual(old with { Id = actor.Id }, actor.ArenaBinding.Value);
                Assert.AreEqual(hp, actor.Health.Current);
                Assert.False(actor.Health.IsInvulnerable);
            }
        }
        Replace();
        _enemies.ApplyDamage(actor.Id, 1, State.Time, _combat);
        AdvanceRegen(delay + 1);
        Replace();
        _enemies.ApplyDamage(actor.Id, 70, State.Time, _combat);
        AdvanceRegen(.5f);
        Assert.AreEqual(delay - .5f, actor.ArenaBinding.Value.HealDelay);
        Replace();
        AdvanceRegen(delay);
        Assert.AreEqual(30 + rate * .5, actor.Health.Current, .00001);
        Replace();
        AdvanceRegen(20);
        Assert.AreEqual(29 + cap, actor.Health.Current, .00001);
        Replace();
        _enemies.ApplyDamage(actor.Id, 1, State.Time, _combat);
        AdvanceRegen(30);
        Assert.AreEqual(28 + cap, actor.Health.Current, .00001);
        Assert.AreEqual((random, opening.Totals.Kills, opening.Totals.Damage + 72),
            (_random.Capture(), State.ArenaTotals.Kills, State.ArenaTotals.Damage));
        Stop();
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(1) > 0);
        actor = Member(1);
        var fresh = actor.ArenaBinding.Value;
        Assert.AreEqual(binding.Modifier, fresh.Modifier);
        Assert.AreEqual((0d, 0d, false, random), (fresh.Healed, fresh.HealDelay, fresh.Exhausted, _random.Capture()));
        Assert.AreEqual(actor.Health.MaxHp.Value, actor.Health.Current);
        Assert.AreEqual(actor.Health.Current * (cap / 100), fresh.HealLimit, .00001);
    }

    [Test]
    public void RegenerationInterruptsOnlyOnAcceptedDamage()
    {
        var opening = RegenOpening();
        var actor = Member(1);
        int id = actor.Id;
        _enemies.ApplyDamage(id, 50, State.Time, _combat);
        AdvanceRegen(1.999f);
        _enemies.ApplyDamage(id, 1, State.Time, _combat);
        AdvanceRegen(2);
        Assert.Zero(actor.ArenaBinding.Value.Healed);
        _enemies.ApplyDamage(id, 1, State.Time, _combat);
        AdvanceRegen(2.5f);
        var before = actor.ArenaBinding.Value;
        Assert.True(before.Healing);
        foreach (float amount in new[] { float.NaN, 0, -1 })
            _enemies.ApplyDamage(id, amount, State.Time, _combat);
        actor.Health.SetExternalInvulnerable(true);
        Assert.True(_enemies.ApplyGuardPiercingDamage(id, 10, State.Time, _combat).Blocked);
        Assert.AreEqual(before, actor.ArenaBinding.Value);
        actor.Health.SetExternalInvulnerable(false);
        actor.Health.GrantShield(10, this);
        actor.DamageTaken.Base = .5f;
        var hit = _enemies.ApplyHeroDamage(id, 20, State.Time, _combat);
        Assert.AreEqual((0f, 0f, false, 0f), (hit.ToShield, hit.ToHp, hit.Blocked, actor.Health.GrantedShield));
        Assert.AreEqual((false, 2d), (actor.ArenaBinding.Value.Healing, actor.ArenaBinding.Value.HealDelay));
        actor.DamageTaken.Base = 1.25f;
        for (int i = 0; i < 2; i++)
            Assert.AreEqual(1.25f, _enemies.ApplyGuardPiercingDamage(id, 1, State.Time, _combat).ToHp);
        Assert.AreEqual(2, actor.ArenaBinding.Value.HealDelay);

        AdvanceRegen(0);
        AdvanceRegen(float.NaN);
        AdvanceRegen(-1);
        AdvanceRegen(2.25f);
        Assert.AreEqual(opening.Totals.Damage + 54.5, State.ArenaTotals.Damage);
        Assert.AreEqual(3.75, actor.ArenaBinding.Value.Healed);
        actor.DamageTaken.Base = 1;
        _enemies.Poison(id, 4, 2);
        for (int i = 0; i < 4; i++)
        {
            AdvanceRegen(.5f);
            Assert.AreEqual(2, actor.ArenaBinding.Value.HealDelay);
            Assert.AreEqual(6.25, actor.ArenaBinding.Value.Healed);
        }
        AdvanceRegen(2);
        Assert.False(actor.ArenaBinding.Value.Healing);
        AdvanceRegen(.5f);
        Assert.AreEqual(8.75, actor.ArenaBinding.Value.Healed);
        Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), 0,
            actor.Position + Vector3.UnitX, actor.Position, 10, .1f, 4, ShotSide.AtEnemies), State.Time);
        AdvanceRegen(.125f);
        Assert.AreEqual((2d, 9.375d), (actor.ArenaBinding.Value.HealDelay, actor.ArenaBinding.Value.Healed));
    }

    [Test]
    public void RegenerationBeforeLethalProjectileIsInTheSameStepsCredit()
    {
        var opening = RegenOpening();
        var actor = Member(1);
        _enemies.ApplyDamage(actor.Id, 60, State.Time, _combat);
        AdvanceRegen(2);
        Read<ProjectileSystem>("Projectiles").Fire(new Projectile(new ContentId("shot.test"), 0,
            actor.Position + Vector3.UnitX, actor.Position, 10, .1f, 90, ShotSide.AtEnemies), State.Time);
        double gain = 0;
        using var watch = _hub.Subscribe<EnemyHealed>(e => gain += e.Amount);
        AdvanceRegen(.125f);
        Assert.AreEqual(.625, gain);
        Assert.AreEqual(opening.Totals.Damage + 100.625, State.ArenaTotals.Damage);
        Assert.AreEqual(opening.Totals.Kills + 1, State.ArenaTotals.Kills);
        AdvanceRegen(4);
        Assert.AreEqual(.625, gain);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void RegenerationDeathCredit(int execute)
    {
        var opening = RegenOpening();
        var actor = Member(1);
        int deaths = 0, grants = 0, id = actor.Id;
        float xp = 0;
        _combat.HealPerKill.Base = 4;
        _combat.ApplyDamage(20, State.Time);
        float hp = State.PlayerHp;
        Observe<Action<EnemyDeath>>("Died", d =>
        {
            deaths++;
            Assert.AreEqual(execute == 0 ? DamageOwner.Pet : DamageOwner.Friendly, d.Source);
        });
        using var watch = _hub.Subscribe<XpChanged>(e => { grants++; xp += e.Gained; });
        _enemies.ApplyHeroDamage(id, 60, State.Time, _combat);
        AdvanceRegen(execute == 1 ? 1 : 6);
        Assert.AreEqual((0, 0, opening.Totals.Damage + 60), (deaths, grants, State.ArenaTotals.Damage));
        float expected = execute == 1 ? 40 : 60;
        Assert.AreEqual(expected, actor.Health.Current);
        var lethal = execute > 0 ? _enemies.Execute(id, State.Time, _combat) :
            _enemies.ApplyDamageFrom(id, 60, State.Time, _combat, actor.Position);
        Assert.True(lethal.Killed);
        Assert.AreEqual(expected, lethal.ToHp);
        Pierce(id);
        AdvanceRegen(.125f);
        Step();
        var table = new ArenaXpAllocation(_catalog);
        table.Allocate(opening.Plan.Arrivals.ToArray(), opening.Plan.Objective,
            new ArenaXpProfile(_catalog.Mode(ArenaSnapshot.Mode).Xp).Budget(16, false));
        // The W16 carry is already capped. One kill still earns one on-kill heal.
        Assert.AreEqual((30, hp + 4), (State.Level, State.PlayerHp));
        Assert.AreEqual((1, 0, opening.Totals.Kills + 1, opening.Totals.Damage + 60 + expected),
            (deaths, grants, State.ArenaTotals.Kills, State.ArenaTotals.Damage));
        Assert.AreEqual(table.Share(1), xp);
        // The queue retains the last ID as a tombstone. No live binding or repair survives.
        AdvanceRegen(3);
        Assert.AreEqual(id, State.ArenaEnemyId(1));
        Assert.False(State.IsEnemyAlive(id));
        Assert.IsNull(State.ArenaBinding(id));
        TestContext.WriteLine($"credited={60 + expected} xp={xp}");
    }

    [TestCase(16, "scorpion")]
    [TestCase(26, "bullfrog")]
    [TestCase(51, "scorpion")]
    public void RegenerationGrowth(int wave, string body)
    {
        bool Eligible(ArenaArrival a) => a.Id.Value == "enemy." + body && !a.Elite && a.Role == ArenaRole.Required;
        var source = Reach(wave, ArenaObjective.Horde, p => p.Arrivals.Any(Eligible) &&
            p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
        Stop();
        int n = source.Plan.Arrivals.First(Eligible).Ordinal;
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(n, new ContentId("modifier.regeneration")));
        StartWithClosedGates(opening);
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        Until(() => State.ArenaEnemyId(n) > 0);
        var actor = Member(n);
        float max = actor.Spec.MaxHp * opening.Plan.RegularGrowth.Value.HpFactor;
        var b = actor.ArenaBinding.Value;
        CheckSpeed(actor, opening.Plan.RegularGrowth.Value.MoveFactor);
        Assert.AreEqual((max, max, max * .05f, max * .4f),
            (actor.Health.MaxHp.Value, actor.Health.Current, b.HealRate, b.HealLimit));
        _enemies.ApplyDamage(actor.Id, max * .625f, State.Time, _combat);
        for (int i = 0; i < 1001; i++)
            AdvanceRegen(.01f);
        b = actor.ArenaBinding.Value;
        Assert.True(b.Exhausted);
        Assert.LessOrEqual(b.Healed, b.HealLimit);
        Assert.AreEqual(b.HealLimit, b.Healed, .00001);
        TestContext.WriteLine($"seed={source.Seed} W{wave} ordinal={n} max={max:R} rate={b.HealRate:R} cap={b.HealLimit:R} actual={b.Healed:R}");
    }

    [Test]
    public void RegenerationProductionSuccessorOfAZeroModifierOpening()
    {
        var source = Reach(16, ArenaObjective.Normal, p => p.Arrivals[0].Id.Value == "enemy.scorpion" &&
            p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
        Stop();
        Assert.AreEqual(2, source.Seed);
        var original = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial());
        Start(original.Seed, opening: original);
        Assert.IsEmpty(State.FreezeArenaPlan().Modifiers);
        for (int i = 0; i < 2000 && !_run.OpeningRecorder.NeedsCapture; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        var rest = Accept();
        var mod = rest.Plan.Modifiers.Single();
        Assert.AreEqual((17, 11), (rest.Plan.Wave, mod.Ordinal));
        Assert.AreEqual(new ArenaPlan.Regeneration(2, .05f, .4f), mod.Effect);
        Assert.AreSame(rest.Plan, Admit().Plan);
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        // Clear the earlier groups to free their real pressure and spawn-pad claims.
        for (int i = 0; i < 600 && State.ArenaEnemyId(11) == 0; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        Assert.Positive(State.ArenaEnemyId(11));
        var bullfrog = Member(11);
        Assert.AreEqual("enemy.bullfrog", bullfrog.Spec.Id.Value);
        Assert.AreEqual(mod, bullfrog.ArenaBinding.Value.Modifier);
        _enemies.ApplyDamage(bullfrog.Id, 10, State.Time, _combat);
        for (int i = 0; i < 24; i++)
            AdvanceRegen(.125f);
        Assert.AreEqual(3.77, bullfrog.ArenaBinding.Value.Healed, .00001);
    }

    [Test]
    public void RegenerationLeavesTheAttackClockAndWarningAlone()
    {
        var source = Reach(16, ArenaObjective.Normal, p => p.Arrivals[0].Id.Value == "enemy.scorpion" &&
            p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
        var reference = new System.Collections.Generic.List<object>();
        foreach (bool regen in new[] { false, true })
        {
            Stop();
            var input = ArenaBalance.Initial();
            var opening = regen ? ArenaDiskTests.WithSelection(source, input,
                new ArenaPlan.Assignment(1, new ContentId("modifier.regeneration"))) :
                ArenaDiskTests.WithSelection(source, input);
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            var trace = new System.Collections.Generic.List<object>();
            int tells = 0;
            _hub.Subscribe<ArenaWarning>(e => trace.Add((State.Time, e.Ordinal, e.Position, e.Progress)));
            Until(() => State.ArenaEnemyId(1) > 0);
            _blocked = true;
            var actor = Member(1);
            _enemies.ApplyDamage(actor.Id, 25, State.Time, _combat);
            _world.PlayerPosition = actor.Position + Vector3.UnitX;
            _hub.Subscribe<EnemyTelegraph>(e =>
            {
                if (e.Id == actor.Id)
                {
                    tells++;
                    trace.Add((State.Time, e.Duration));
                }
            });
            for (int i = 0; i < 90; i++)
            {
                Step();
                trace.Add((State.Time, ((ChaserBehaviour)actor.Behaviour).State, actor.Blackboard.StateTimer,
                    actor.MoveSpeed.Value, actor.ContactDamage.Value, State.PlayerHp, _random.Capture()));
            }
            Assert.GreaterOrEqual(tells, 2);
            Assert.AreEqual(regen, actor.ArenaBinding.Value.Healing);
            if (regen)
                CollectionAssert.AreEqual(reference, trace);
            else
                reference = trace;
        }
    }

    [Test]
    public void RegenerationSurvivalParity()
    {
        var source = Reach(16, ArenaObjective.Survival, p => p.Arrivals[0].Id.Value == "enemy.scorpion" &&
            p.Arrivals.All(a => a.Id.Value is not ("enemy.shaman" or "enemy.jackal-priest")));
        Stop();
        var opening = ArenaDiskTests.WithSelection(source, ArenaBalance.Initial(),
            new ArenaPlan.Assignment(1, new ContentId("modifier.regeneration")));
        var reference = new System.Collections.Generic.List<object>();
        var rate = UnityEngine.Application.targetFrameRate;
        try
        {
            foreach (int quality in new[] { -1, 0, 1, 2 })
            {
                bool show = quality >= 0;
                if (show)
                    UnityEngine.Application.targetFrameRate = new MobilePresentation((MobilePresentation.Tier)quality).FrameRate(false);
                var trace = new System.Collections.Generic.List<object>();
                StartWithClosedGates(opening);
                _combat.Health.SetExternalInvulnerable(true);
                _combat.Weapon.FireRate.Base = 0;
                _world.Dt = .125f;
                var cues = new ArenaCues(_run);
                _hub.Subscribe<ArenaWarning>(e => trace.Add((State.Time, e.Ordinal, e.Position, e.Progress)));
                _hub.Subscribe<ProjectileFired>(e => trace.Add((State.Time, e.Id, e.Origin, e.Target, e.FlightTime)));
                _hub.Subscribe<EnemyHealed>(e => trace.Add((State.Time, e.EnemyId, e.Amount, e.HpFraction)));
                _hub.Subscribe<EnemySpawned>(e => { if (show) cues.Bind(e.Id); });
                _hub.Subscribe<ArenaWorldRetired>(_ => cues.Clear());
                Until(() => State.ArenaEnemyId(1) > 0);
                var actor = Member(1);
                _enemies.ApplyHeroDamage(actor.Id, 35, State.Time, _combat);
                bool active = false;
                for (int tick = 0; tick < 600 && !_run.OpeningRecorder.NeedsCapture; tick++)
                {
                    if (tick == 24)
                        _enemies.ApplyGuardPiercingDamage(actor.Id, 2.5f, State.Time, _combat);
                    if (show)
                        for (int i = 0; i < ArenaRules.BodyLimit; i++)
                            cues.Read(i, out _);
                    active |= actor.ArenaBinding is { Healing: true };
                    foreach (var a in _enemies.Registry.Alive)
                        trace.Add((a.Id, a.Spec.Id, a.Position, a.Health.Current, a.ArenaBinding, a.MoveSpeed.Value));
                    Step();
                    foreach (var intent in _intents.EnemyMoves)
                        trace.Add((intent.Id, intent.Velocity, intent.FacingXZ, intent.LandingPosition));
                    trace.Add((State.Time, State.PlayerHp, State.ArenaTotals, State.ArenaPhase, State.Xp, _random.Capture()));
                }
                Assert.True(active && _run.OpeningRecorder.NeedsCapture);
                Assert.IsNull(actor.ArenaBinding);
                Assert.Zero(cues.Count);
                Assert.AreEqual(opening.Totals.Kills, State.ArenaTotals.Kills);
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
    public void RegenerationWarmRepairAndRetirement()
    {
        RegenOpening(measure: true);
        _combat.Health.SetExternalInvulnerable(true);
        var cues = new ArenaCues(_run);
        int id = Member(1).Id, repairs = 0;
        AllocationAssert.None(() =>
        {
            cues.Bind(id);
            _enemies.ApplyDamage(id, .25f, State.Time, _combat);
            AdvanceRegen(2.03125f);
            cues.Read(0, out _);
            AdvanceRegen(.125f);
            Step(id);
            cues.Release(id);
            for (int i = 0; i < 16 && State.ArenaEnemyId(1) == 0; i++)
                Step();
            if (State.ArenaEnemyId(1) > id)
                repairs++;
            id = State.ArenaEnemyId(1);
        }, 104);
        Assert.AreEqual(105, repairs);
        Assert.AreEqual(26.25, Member(1).ArenaBinding.Value.Healed);
        AllocationAssert.None(() =>
        {
            _enemies.ApplyDamage(id, 1, State.Time, _combat);
            AdvanceRegen(3);
        }, 24);
        Assert.True(Member(1).ArenaBinding.Value.Exhausted);
        AllocationAssert.None(() => { cues.Clear(); _run.End(); }, 10);
    }
}
