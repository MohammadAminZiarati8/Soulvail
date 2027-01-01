using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;
using static Soulvail.Core.Ai.ArenaEnemyRuntime;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private const string RageFiles = "Docs/plan/Arena-G3/21/";
    private EnemyAgent Rage(int n = 40, float x = 0, string name = "scorpion", float wave = 1, float damage = 1)
    {
        var id = new ContentId("enemy." + name);
        var m = new ArenaPlan.Modifier(n, new ContentId("modifier.enraged"), new ArenaPlan.Enraged(8, .1f, .05f, 5, 8));
        _admitAlly(26, n, id, ArenaRole.Required, 0, false, m);
        return _rentAlly(id, x * Vector3.UnitX, n, 0, 26, false, new ArenaPlan.RegularRules(1, damage, wave, 1.3f, 1.2f, 2.4f, 1));
    }

    private void AgeLives(float dt) => typeof(ArenaEnemyRuntime).GetMethod("Advance", Internal)
        .Invoke(Runtime, new object[] { dt, State.Time + dt, _enemies, _combat });

    private void CheckRage(EnemyAgent a, int stacks, float speed, float damage, double? deadline)
    {
        var life = a.ArenaBinding.Value;
        Assert.AreEqual(stacks, life.Stacks);
        Assert.AreEqual(deadline, life.LastGain + 8);
        Benefit(a, 0, speed, damage);
        TestContext.WriteLine($"t={life.ActiveSeconds:R} id={a.Id} at={a.Position} stacks={stacks} " +
            $"deadline={deadline} speed={a.MoveSpeed.Value:R} attack={_contact(a, 1):R}");
    }

    [Test]
    public void EnragedProgressionAndCapRefresh()
    {
        CommanderLane();
        var a = Rage();
        var cues = new ArenaCues(_run);
        Assert.True(cues.Bind(a.Id));
        Assert.False(_enemies.SetDirectMovementBonus(a.Id, .2f));
        CheckRage(a, 0, 5, 10, null);
        Observe<Action<EnemyDeath>>("Died", d => TestContext.WriteLine($"victim={d.Id} position={d.Position} {d.Source}"));
        for (int i = 1; i <= 5; i++)
        {
            if (i > 1)
                AgeLives(1);
            Pierce(Ally(39 - i, i).Id);
            CheckRage(a, i, 5 + .25f * i, 10 + i, 7 + i);
            Assert.True(cues.Read(0, out var frame));
            Assert.AreEqual(new ArenaCues.Style(ArenaCues.Glyph.Ember, Stacks: i), frame.Style);
        }
        AgeLives(7.5f);
        var sixth = Ally(33, 8);
        Pierce(sixth.Id);
        CheckRage(a, 5, 6.25f, 15, 19.5);
        AgeLives(.5f);
        Pierce(sixth.Id);
        Pierce(Ally(32, 8.001f).Id);
        Pierce(_enemies.SpawnSummon(a.Spec.Id, default).Id);
        _enemies.Despawn(Ally(31, 1).Id);
        CheckRage(a, 5, 6.25f, 15, 19.5);
        AgeLives(7.4990234375f);
        CheckRage(a, 5, 6.25f, 15, 19.5);
        AgeLives(1f / 1024);
        CheckRage(a, 0, 5, 10, null);
        Assert.True(cues.Read(0, out var cold));
        Assert.Zero(cold.Style.Stacks);
        AgeLives(.5f);
        Pierce(Ally(30, 2).Id);
        CheckRage(a, 1, 5.25f, 11, 28);
    }

    [TestCase(0), TestCase(1), TestCase(2)]
    public void EnragedSharedClock(int schedule)
    {
        CommanderLane();
        var a = Rage();
        void Advance(float dt)
        {
            if (schedule == 1)
                while (dt >= .03125f)
                {
                    AgeLives(.03125f);
                    dt -= .03125f;
                }
            if (schedule == 2 && dt >= 1)
            {
                AgeLives(.375f);
                AgeLives(.0625f);
                dt -= .4375f;
            }
            AgeLives(dt);
        }
        Pierce(Ally(39, 2).Id);
        CheckRage(a, 1, 5.25f, 11, 8);
        Advance(3);
        Pierce(Ally(38, 2).Id);
        CheckRage(a, 2, 5.5f, 12, 11);
        Advance(4);
        Pierce(Ally(37, 2).Id);
        foreach (float dt in new[] { 0, 1, 3, 3.9990234375f })
        {
            Advance(dt);
            CheckRage(a, 3, 5.75f, 13, 15);
        }
        Advance(1f / 1024);
        CheckRage(a, 0, 5, 10, null);
        Pierce(Ally(36, 1).Id);
        CheckRage(a, 1, 5.25f, 11, 23);
        Advance(7.9990234375f);
        Pierce(Ally(35, 1).Id);
        Advance(1f / 1024);
        CheckRage(a, 2, 5.5f, 12, 30.9990234375);
        Advance(10);
        CheckRage(a, 0, 5, 10, null);
    }

    [TestCase(1, 0), TestCase(-1, 0), TestCase(0, 1), TestCase(0, -1), TestCase(.6f, .8f), TestCase(-.8f, .6f)]
    public void EnragedDistance(float x, float z)
    {
        CommanderLane();
        var a = Rage();
        int n = 39;
        foreach (bool active in new[] { false, true })
            foreach (float distance in new[] { 7.999f, 8, 8.001f })
            {
                AgeLives(8);
                if (active)
                    Pierce(Ally(n--, 1).Id);
                var victim = Ally(n--, distance > 8 ? 2 : 11);
                Positions(a, default, victim, new Vector3(x * distance, 10, z * distance));
                double? before = a.ArenaBinding.Value.LastGain;
                Pierce(victim.Id);
                var life = a.ArenaBinding.Value;
                TestContext.WriteLine($"at {victim.Position} ground={new Vector2(victim.Position.X, victim.Position.Z).Length():R}");
                Assert.AreEqual((active ? 1 : 0) + (distance <= 8 ? 1 : 0), life.Stacks);
                Assert.AreEqual(distance <= 8 ? life.ActiveSeconds : before, life.LastGain);
            }
    }

    [TestCase(false), TestCase(true)]
    public void EnragedMassKill(bool reverse)
    {
        CommanderLane();
        var a = Rage();
        var victims = new[] { Ally(39, 1), Ally(38, 2), Ally(37, 3), Ally(36, 8), Ally(35, 9),
            _enemies.SpawnSummon(a.Spec.Id, default), Ally(34, 1) };
        if (reverse)
            Array.Reverse(victims);
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        foreach (var v in victims)
        {
            if (v == victims[reverse ? 0 : 6])
                _enemies.Despawn(v.Id);
            else
                Pierce(v.Id);
        }
        Assert.AreEqual(6, deaths.Count);
        TestContext.WriteLine(string.Join(" ", deaths.Select(d => d.Id)));
        CheckRage(a, 4, 6, 14, 8);
        AgeLives(1);
        for (int i = 33; i >= 31; i--)
            Pierce(Ally(i, 1).Id);
        CheckRage(a, 5, 6.25f, 15, 9);
        foreach (int i in new[] { 30, 29 })
        {
            AgeLives(1);
            Pierce(Ally(i, 1).Id);
            CheckRage(a, 5, 6.25f, 15, 40 - i);
        }
        Pierce(a.Id);
        Pierce(Ally(28, 1).Id);
        Assert.Null(a.ArenaBinding);
        Assert.AreEqual(5, a.MoveSpeed.Value);
    }

    [TestCase(1.05f, 1.15f, 5.25f, 5.5125f, 6.0375f, 6.5f)]
    [TestCase(1.08f, 1.2f, 5.4f, 5.67f, 6.21f, 6.5f)]
    [TestCase(1.1f, 1.25f, 5.5f, 5.775f, 6.325f, 6.5f)]
    [TestCase(1.1f, 1.2f, 5.5f, 5.775f, 6.325f, 6.5f)]
    [TestCase(1.15f, 1.3f, 5.75f, 6.0375f, 6.5f, 6.5f)]
    public void EnragedGrowth(float wave, float damage, float zero, float one, float three, float five)
    {
        CommanderLane();
        var a = Rage(wave: wave, damage: damage);
        int n = 39;
        CheckRage(a, 0, zero, 10 * damage, null);
        foreach (var (count, speed) in new[] { (1, one), (3, three), (5, five) })
        {
            while (a.ArenaBinding.Value.Stacks < count)
                Pierce(Ally(n--, 1).Id);
            CheckRage(a, count, speed, (10 + count) * damage, 8);
        }
        _enemies.Haste(a.Id, .25f, 12);
        AgeLives(8);
        CheckRage(a, 0, 6.5f, 10 * damage, null);
    }

    [TestCase("Normal"), TestCase("Survival"), TestCase("Hunt"), TestCase("Shield"), TestCase("Custom")]
    public void EnragedReplay(string file)
    {
        var opening = RageOpening(file);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            StartWithClosedGates(opening);
            _combat.Health.SetExternalInvulnerable(true);
            _combat.Weapon.FireRate.Base = 0;
            var mark = opening.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Enraged);
            Until(() => State.ArenaEnemyId(Math.Max(6, mark.Ordinal)) > 0);
            var a = Member(mark.Ordinal);
            Assert.AreEqual(mark, a.ArenaBinding.Value.Modifier);
            Assert.Zero(a.ArenaBinding.Value.Stacks);
            Assert.Null(a.ArenaBinding.Value.LastGain);
            Assert.AreEqual(opening.Plan.Random, _random.Capture());
            if (file == "Custom")
            {
                foreach (int n in new[] { 2, 3, 4, 5, 6 })
                {
                    var v = Member(n);
                    Positions(a, default, v, Vector3.UnitX * (n == 2 ? 4.001f : 4));
                    Pierce(v.Id);
                    Assert.AreEqual(Math.Min(n - 2, 3), a.ArenaBinding.Value.Stacks);
                }
                CheckSpeed(a, 1.199f);
                var contact = (Func<EnemyAgent, float, float?>)typeof(EnemyAgent).GetMethod("CommitContact", Internal)
                    .CreateDelegate(typeof(Func<EnemyAgent, float, float?>));
                Assert.AreEqual(a.ContactDamage.Value * 1.21f, contact(a, 1), .0001);
                AgeLives(2.5f);
                Assert.Zero(a.ArenaBinding.Value.Stacks);
            }
            else
            {
                var other = Member(mark.Ordinal == 1 ? 2 : 1);
                Positions(a, default, other, Vector3.UnitX);
                Pierce(other.Id);
                Assert.AreEqual(1, a.ArenaBinding.Value.Stacks);
            }
            Stop();
        }
    }

    private ArenaSnapshot RageOpening(string file)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            File.Copy(RageFiles + file + ".json", Path.Combine(dir, "arena.json"));
            return new LocalJsonSaveStore(dir, _catalog).LoadArena().Result.Value;
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [TestCase("scorpion"), TestCase("frog")]
    public void EnragedWindup(string body)
    {
        CommanderLane();
        var a = Rage(name: body);
        _world.PlayerPosition = Vector3.UnitX;
        float hit = 0;
        Observe<Func<Attack, float>>("Committing", h => hit = h.Scaled);
        int n = 39;
        foreach (var (before, after) in new[] { (0, 1), (1, 5), (5, 5), (5, 0), (0, 0), (0, -1) })
        {
            float hp = State.PlayerHp;
            hit = 0;
            Until(() => hit > 0);
            Assert.AreEqual(before, a.ArenaBinding.Value.Stacks);
            Assert.AreEqual(a.Spec.ContactDamage * (1 + before / 10f), hit, .0001);
            Assert.AreEqual(ChaserState.Windup, ((ChaserBehaviour)a.Behaviour).State);
            if (after < 0)
            {
                Pierce(a.Id);
                for (int i = 0; i < 32; i++)
                    Step();
                Assert.AreEqual(hp, State.PlayerHp);
                break;
            }
            if (before > after)
                AgeLives(8);
            else
                for (int i = 0; i < (before == 5 ? 1 : after - before); i++)
                    Pierce(Ally(n--, -3).Id);
            Until(() => State.PlayerHp < hp);
            Assert.AreEqual(after, a.ArenaBinding.Value.Stacks);
            Assert.AreEqual(hit, hp - State.PlayerHp, .0001);
            TestContext.WriteLine($"{body} {before}->{after} commit={hit:R} received={hp - State.PlayerHp:R}");
        }
    }

    [TestCase(true), TestCase(false)]
    public void EnragedDelayedDeathAfterIngest(bool inside)
    {
        CommanderLane();
        var a = Rage(39, 0);
        var b = Ally(38, inside ? 10 : 4, effect: "berserker");
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        Pierce(Ally(37, 1).Id);
        AgeLives(5);
        _enemies.ApplyDamageFrom(b.Id, 999, State.Time, _combat, default);
        Pierce(b.Id);
        Assert.AreEqual(1, deaths.Count);
        CheckRage(a, 1, 5.25f, 11, 8);
        Positions(a, Vector3.UnitX * 1, b, Vector3.UnitX * (inside ? 9 : 9.001f), 3);
        Assert.AreEqual(2, deaths.Count);
        Assert.AreEqual(DamageOwner.Pet, deaths.Last().Source);
        Assert.AreEqual(b.Position, deaths.Last().Position);
        if (inside)
            CheckRage(a, 1, 5.25f, 11, 16);
        else
            CheckRage(a, 0, 5, 10, null);
        Step();
        Assert.AreEqual(2, deaths.Count);
    }

    [Test]
    public void EnragedIndependentSourcesRepairsAndStaleDeaths()
    {
        CommanderLane();
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        Pierce(Ally(37, 1).Id);
        var a = Rage();
        int old = a.Id;
        _enemies.Despawn(old);
        a = Rage();
        var b = Rage(39, 12);
        Pierce(Ally(36, 20.001f).Id);
        Assert.Zero(a.ArenaBinding.Value.Stacks + b.ArenaBinding.Value.Stacks);
        Pierce(Ally(35, 6).Id);
        var v = Ally(34, 1);
        AgeLives(1);
        Pierce(v.Id);
        var duplicate = deaths.Last();
        AgeLives(1);
        void Repeat() => Runtime.GetType().GetMethod("Death", Internal).Invoke(Runtime, new object[] { v, duplicate });
        Repeat();
        _enemies.Despawn(v.Id);
        var replacement = _enemies.SpawnSummon(a.Spec.Id, default);
        Assert.AreSame(v, replacement);
        Repeat();
        Pierce(replacement.Id);
        CheckRage(a, 2, 5.5f, 12, 9);
        CheckRage(b, 1, 5.25f, 11, 8);
        foreach (int i in new[] { 33, 32, 31 })
            Pierce(Ally(i, 1).Id);
        _enemies.ApplyDamage(a.Id, 11, State.Time, _combat);
        AgeLives(6);
        CheckRage(b, 0, 5, 10, null);
        CheckRage(a, 5, 6.25f, 15, 10);
        foreach (int i in new[] { 30, 29 })
        {
            old = a.Id;
            _enemies.Despawn(old);
            Pierce(Ally(i, 6).Id);
            Pierce(old);
            AgeLives(1);
            a = Rage(x: 8);
            Assert.AreNotEqual(old, a.Id);
            Assert.AreEqual(89, a.Health.Current);
            if (i == 30)
                CheckRage(a, 5, 6.25f, 15, 10);
            else
                CheckRage(a, 0, 5, 10, null);
        }
        Pierce(b.Id);
        CheckRage(a, 1, 5.25f, 11, 18);
        Pierce(a.Id);
        Assert.Null(a.ArenaBinding);
        Assert.Null(b.ArenaBinding);
    }

    [Test]
    public void EnragedCommanderControlAndHandoff()
    {
        CommanderLane();
        var a = Rage();
        var first = Flag(39, 7);
        var second = Flag(38, 9);
        Benefit(a, 0, 5, 10);
        Positions(first, Vector3.UnitX * 5, a, Vector3.UnitX);
        Benefit(a, first.Id, 5.75f, 12.5f);
        Positions(second, Vector3.UnitX * 4, a, Vector3.UnitX * 2);
        for (int i = 1; i <= 5; i++)
        {
            Pierce(Ally(38 - i, 0).Id);
            Benefit(a, second.Id, Math.Min(6.5f, 5.75f + .25f * i), 12.5f + i);
        }
        _enemies.Haste(a.Id, .12f, .25f);
        _enemies.Slow(a.Id, .2f, .25f);
        _enemies.Slow(a.Id, .1f, .125f);
        Benefit(a, second.Id, 5.2f, 17.5f);
        BerserkStep(.25f);
        Benefit(a, second.Id, 6.5f, 17.5f);
        Positions(second, Vector3.UnitX * 12, a, default);
        Benefit(a, first.Id, 6.5f, 17.5f);
        Positions(first, Vector3.UnitX * 9, a, default);
        Benefit(a, 0, 6.25f, 15);
        Positions(first, Vector3.UnitX * 2, a, default);
        AgeLives(8);
        Benefit(a, first.Id, 5.75f, 12.5f);
        Pierce(first.Id);
        Benefit(a, 0, 5.25f, 11);
        Pierce(second.Id);
        Benefit(a, 0, 5.25f, 11);
    }

    [Test]
    public void EnragedGenuineOwnersAndModifiedVictims()
    {
        CommanderLane();
        var a = Rage();
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        var armor = Ally(39, 1, effect: "armored");
        var shield = Ally(38, 1, effect: "shielded");
        var regen = Ally(37, 1, effect: "regeneration");
        var haste = Ally(36, 1, effect: "haste");
        var elite = Ally(35, 1, "bullfrog", elite: true);
        _enemies.ApplyHeroDamage(armor.Id, 80, State.Time, _combat);
        _enemies.ApplyDamage(shield.Id, 40, State.Time, _combat);
        _enemies.ApplyDamage(regen.Id, 50, State.Time, _combat);
        AgeLives(3);
        Assert.AreEqual(55, regen.Health.Current);
        Assert.True(armor.ArenaBinding.Value.ArmorBroken);
        Assert.Zero(shield.Health.GrantedShield);
        Assert.Zero(a.ArenaBinding.Value.Stacks);
        _enemies.ApplyHeroDamage(armor.Id, 80, State.Time, _combat);
        _enemies.ApplyDamageFrom(shield.Id, 999, State.Time, _combat, default);
        _enemies.Execute(regen.Id, State.Time, _combat);
        Pierce(elite.Id);
        _enemies.Poison(haste.Id, 999, 1);
        BerserkStep(.5f);
        Assert.AreEqual(5, a.ArenaBinding.Value.Stacks);
        CollectionAssert.AreEqual(new[] { DamageOwner.Friendly, DamageOwner.Pet, DamageOwner.Friendly,
            DamageOwner.Friendly, DamageOwner.Friendly }, deaths.Select(d => d.Source));
        AgeLives(8);
        var child = Ally(34, 3, "scorpling", parent: 999);
        Assert.False(child.IsSummon);
        var shots = Read<ProjectileSystem>("Projectiles");
        shots.Fire(new Projectile(new ContentId("shot.test"), 0, child.Position + Vector3.UnitX,
            child.Position, 10, .1f, 999, ShotSide.AtEnemies, isCrit: true), State.Time);
        BerserkStep(.125f);
        Assert.AreEqual(child.Id, deaths.Last().Id);
        Assert.AreEqual(1, a.ArenaBinding.Value.Stacks);
        int n = 33;
        foreach (string name in new[] { "shaman", "jackal-priest", "mossguard", "glassback", "pitcher", "brood" })
        {
            var v = Ally(n--, 5, name);
            Pierce(v.Id);
            Assert.AreEqual(v.Id, deaths.Last().Id);
        }
        Assert.AreEqual(5, a.ArenaBinding.Value.Stacks);
        Assert.AreEqual(100, a.Health.Current);
    }

    [Test]
    public void EnragedWarmPool()
    {
        CommanderLane();
        var retire = (Action)typeof(EnemySystem).GetMethod("RetireWave", Internal)
            .CreateDelegate(typeof(Action), _enemies);
        var begin = (Action<int>)typeof(ArenaEnemyRuntime).GetMethod("Begin", Internal)
            .CreateDelegate(typeof(Action<int>), Runtime);
        var advance = (Action<float, float, EnemySystem, PlayerCombat>)typeof(ArenaEnemyRuntime).GetMethod("Advance", Internal)
            .CreateDelegate(typeof(Action<float, float, EnemySystem, PlayerCombat>), Runtime);
        var id = new ContentId("enemy.scorpion");
        var m = new ArenaPlan.Modifier(40, new ContentId("modifier.enraged"), new ArenaPlan.Enraged(8, .1f, .05f, 5, 8));
        var rules = new ArenaPlan.RegularRules(1, 1, 1, 1.3f, 1.2f, 2.4f, 1);
        var cues = new ArenaCues(_run);
        int clean = 0;
        EnemyAgent Rent(int n)
        {
            _admitAlly(26, n, id, ArenaRole.Required, 0, false, n == 40 ? m : null);
            return _rentAlly(id, default, n, 0, 26, false, rules);
        }
        AllocationAssert.None(() =>
        {
            begin(26);
            var a = Rent(40);
            cues.Bind(a.Id);
            for (int i = 1; i <= 6; i++)
            {
                Pierce(Rent(i).Id);
                cues.Read(0, out _);
            }
            cues.Release(a.Id);
            _enemies.Despawn(a.Id);
            a = Rent(40);
            float hot = _contact(a, 1).Value;
            advance(8, 8, _enemies, _combat);
            float cold = _contact(a, 1).Value;
            Pierce(a.Id);
            retire();
            cues.Clear();
            if (hot == 15 && cold == 10 && _enemies.Registry.AliveCount == 0)
                clean++;
        }, 64);
        Assert.AreEqual(65, clean);
    }

    [TestCase("finish"), TestCase("end"), TestCase("defeat"), TestCase("last"), TestCase("simultaneous")]
    public void EnragedCleanup(string edge)
    {
        var opening = RageOpening("Normal");
        StartWithClosedGates(opening);
        _combat.Health.SetExternalInvulnerable(true);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(9) > 0);
        var a = Member(9);
        for (int i = 1; i <= 5; i++)
        {
            var v = Member(i);
            Positions(a, default, v, Vector3.UnitX);
            Pierce(v.Id);
        }
        Step();
        Assert.AreEqual(5, a.ArenaBinding.Value.Stacks);
        Assert.AreEqual(opening.Totals.Kills + 5, State.ArenaTotals.Kills);
        if (edge is "last" or "simultaneous")
        {
            for (int i = 0; i < 1200 && State.EnemiesLeft > 1; i++)
            {
                foreach (var other in _enemies.Registry.Alive)
                    if (other.IsAlive && other.Id != a.Id)
                        Pierce(other.Id);
                Step();
            }
            Assert.AreEqual(1, State.EnemiesLeft);
            long kills = State.ArenaTotals.Kills;
            Pierce(a.Id);
            if (edge == "simultaneous")
            {
                _combat.Health.SetExternalInvulnerable(false);
                LethalShot();
            }
            BerserkStep(.125f);
            Assert.AreEqual(kills + 1, State.ArenaTotals.Kills);
            Assert.AreEqual(edge == "last" ? 1 : 0, _clears);
            Assert.AreEqual(edge == "last" ? ArenaOutcome.None : ArenaOutcome.Death, State.ArenaOutcome);
        }
        if (edge == "finish")
            Assert.True(_run.FinishArena(true, true));
        if (edge == "defeat")
        {
            _combat.Health.SetExternalInvulnerable(false);
            _combat.ApplyDamage(999, State.Time);
            Step();
            Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        }
        _run.End();
        _run.End();
        Assert.Zero(_enemies.Registry.AliveCount);
        Assert.Null(a.ArenaBinding);
    }

    [Test]
    public void EnragedActualBroodAndControl()
    {
        var opening = RageOpening("Normal");
        StartWithClosedGates(opening);
        _combat.Health.SetExternalInvulnerable(true);
        _combat.Weapon.FireRate.Base = 0;
        Until(() => State.ArenaEnemyId(9) > 0);
        var a = Member(9);
        var parent = Member(5);
        Positions(a, default, parent, Vector3.UnitX);
        int next = opening.Plan.Arrivals.Count + 1;
        int parentId = parent.Id;
        Pierce(parentId);
        Assert.AreEqual(1, a.ArenaBinding.Value.Stacks);
        Until(() => State.ArenaEnemyId(next) > 0);
        var child = Member(next);
        Assert.False(child.IsSummon);
        Assert.AreEqual(parentId, child.OwnerId);
        Positions(a, default, child, Vector3.UnitZ * 8);
        Pierce(child.Id);
        Assert.AreEqual(2, a.ArenaBinding.Value.Stacks);
        CheckSpeed(a, 1.21f);
        _world.Dt = .0625f;
        _enemies.Haste(a.Id, .2f, .25f);
        CheckSpeed(a, 1.3f);
        _enemies.Stun(a.Id, .1f);
        _enemies.Root(a.Id, .2f);
        float Speed()
        {
            Step();
            return _intents.EnemyMoves.Single(m => m.Id == a.Id).Velocity.Length();
        }
        Assert.Zero(Speed());
        Assert.Zero(Speed());
        Assert.Zero(Speed());
        Step();
        Step();
        Assert.False(a.CrowdControl.Has(_enemies.Statuses.Hasted));
        _world.PlayerPosition = Vector3.UnitZ * 12;
        float hop = 0;
        for (int i = 0; i < 40 && hop == 0; i++)
            hop = Speed();
        CheckSpeed(a, 1.21f);
        Assert.AreEqual(a.MoveSpeed.Value * (a.Spec.HopTime + a.Spec.HopRestTime) / a.Spec.HopTime, hop, .0001);
    }

    [Test]
    public void EnragedHuntPresentationParity() => CompareHuntTiers(false);

    [Test]
    public void EnragedSourceDeathPresentationParity() => CompareHuntTiers(true);

    private void CompareHuntTiers(bool killSource)
    {
        var opening = RageOpening("Hunt");
        var reference = new List<object>();
        var rate = UnityEngine.Application.targetFrameRate;
        try
        {
            foreach (int quality in new[] { -1, 0, 1, 2 })
            {
                if (quality >= 0)
                    UnityEngine.Application.targetFrameRate = new MobilePresentation((MobilePresentation.Tier)quality).FrameRate(false);
                var trace = new List<object>();
                StartWithClosedGates(opening);
                _combat.Health.SetExternalInvulnerable(true);
                _combat.Weapon.FireRate.Base = 0;
                var cues = new ArenaCues(_run);
                _hub.Subscribe<EnemySpawned>(e => { if (quality >= 0) cues.Bind(e.Id); });
                _hub.Subscribe<EnemyDied>(e => cues.Release(e.Id));
                _hub.Subscribe<EnemyDespawned>(e => cues.Release(e.Id));
                Observe<Func<Attack, float>>("Committing", h => { trace.Add(h); return h.Scaled; });
                Observe<Action<EnemyDeath>>("Died", d => trace.Add((d.Id, d.Position, d.Source, d.Binding, State.ArenaBinding(State.ArenaEnemyId(10)))));
                Until(() => State.ArenaEnemyId(10) > 0);
                var a = Member(10);
                void Sample()
                {
                    for (int pass = 0; pass <= quality; pass++)
                        for (int j = 0; j < ArenaRules.BodyLimit; j++)
                            cues.Read(j, out _);
                    trace.Add((State.Time, State.PlayerHp, State.Xp, State.EnemiesLeft, State.ArenaTotals, _random.Capture()));
                    foreach (var actor in _enemies.Registry.Alive)
                        trace.Add((actor.Id, actor.ArenaBinding, actor.Health.Current, actor.MoveSpeed.Value));
                    foreach (var move in _intents.EnemyMoves)
                        trace.Add((move.Id, move.Velocity));
                }
                _world.PlayerPosition = Vector3.UnitX;
                foreach (int n in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })
                {
                    var v = Member(n);
                    _enemies.Stun(v.Id, 35);
                    Positions(a, default, v, Vector3.UnitX * (n == 9 ? 9 : 4));
                }
                foreach (int n in new[] { 2, 3, 4, 6, 7 })
                    Pierce(Member(n).Id);
                Step();
                Sample();
                Assert.AreEqual(5, a.ArenaBinding.Value.Stacks);
                foreach (int n in new[] { 8, 9 })
                    Pierce(Member(n).Id);
                Sample();
                int old = a.Id;
                Step(old);
                Until(() => State.ArenaEnemyId(10) > old);
                a = Member(10);
                Assert.AreEqual(5, a.ArenaBinding.Value.Stacks);
                Positions(a, default, null, default);
                float hp = State.PlayerHp;
                _combat.Health.SetExternalInvulnerable(false);
                Until(() => State.PlayerHp < hp);
                Sample();
                _combat.Health.SetExternalInvulnerable(true);
                for (int i = 0; i < 340 && a.ArenaBinding.Value.Stacks > 0; i++)
                {
                    Step();
                    Sample();
                }
                Assert.Zero(a.ArenaBinding.Value.Stacks);
                foreach (int n in new[] { 1, 5 })
                    _enemies.ApplyDamageFrom(Member(n).Id, 9999, State.Time, _combat, default);
                Assert.AreEqual(2, a.ArenaBinding.Value.Stacks);
                if (killSource)
                    Pierce(a.Id);
                Step();
                Assert.Null(a.ArenaBinding);
                Assert.AreEqual(opening.Totals.Kills + (killSource ? 10 : 9), State.ArenaTotals.Kills);
                Sample();
                var rest = Accept();
                var next = Admit();
                trace.Add((rest.Totals, next.Totals, next.Plan.Random));
                trace.AddRange(next.Plan.Modifiers.Cast<object>());
                Assert.True(trace.OfType<Attack>().Any(h => h.Source.Stacks > 0));
                if (quality >= 0)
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

    [TestCase(null), TestCase("summon"), TestCase("haste"), TestCase("enraged")]
    public void EnragedImmediateReuse(string next)
    {
        CommanderLane();
        var ordinary = Ally(39, 2);
        _enemies.Despawn(ordinary.Id);
        var a = Rage();
        Assert.AreSame(ordinary, a);
        var cues = new ArenaCues(_run);
        int prior = a.Id;
        Assert.True(cues.Bind(prior));
        Pierce(Ally(38, 1).Id);
        Assert.True(cues.Read(0, out var frame));
        Assert.AreEqual(1, frame.Style.Stacks);
        _enemies.Despawn(prior);
        cues.Release(prior);
        var fresh = next switch
        {
            "summon" => _enemies.SpawnSummon(a.Spec.Id, default),
            "enraged" => Rage(37),
            _ => Ally(37, 2, effect: next)
        };
        Assert.AreSame(a, fresh);
        Assert.AreNotEqual(prior, fresh.Id);
        Assert.False(cues.Bind(prior));
        Assert.Zero(_enemies.Execute(prior, State.Time, _combat).Applied);
        Assert.True(cues.Bind(fresh.Id));
        cues.Release(prior);
        Assert.True(cues.Read(0, out frame));
        Assert.AreEqual(0, frame.Style.Stacks);
        Assert.AreEqual(next == "haste" ? ArenaCues.Glyph.Bolt : next == "enraged" ?
            ArenaCues.Glyph.Ember : ArenaCues.Glyph.None, frame.Style.Icon);
        Assert.Null(fresh.ArenaBinding?.LastGain);
        Assert.AreEqual(next == "haste" ? 5.75f : 5, fresh.MoveSpeed.Value, .0001);
        _enemies.Registry.Clear();
        Assert.Null(fresh.ArenaBinding);
        Assert.False(cues.Read(0, out _));
    }

    [Test]
    public void EnragedPendingRetirementAndMovingVictims()
    {
        CommanderLane();
        var a = Rage();
        var v = Ally(39, 10);
        var b = Ally(38, 4, effect: "berserker");
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        Positions(a, Vector3.UnitX * 2, v, new Vector3(9, 8, 0), .25f);
        Pierce(v.Id);
        CheckRage(a, 1, 5.25f, 11, 8.25);
        var far = Ally(37, 1);
        Positions(a, -Vector3.UnitX, far, Vector3.UnitX * 7.001f, .25f);
        Pierce(far.Id);
        CheckRage(a, 1, 5.25f, 11, 8.25);
        Pierce(b.Id);
        Assert.AreEqual(DamageOwner.Friendly, b.ArenaBinding.Value.LethalOwner);
        typeof(EnemySystem).GetMethod("RetireWave", Internal).Invoke(_enemies, null);
        AgeLives(8);
        Assert.AreEqual(2, deaths.Count);
        Assert.Null(a.ArenaBinding);
        Assert.Null(b.ArenaBinding);
    }

    [TestCase(1, 28, 7, false)]
    [TestCase(6, 27, 6, true)]
    public void EnragedNaturalHordeRewardsAndReplay(int seed, int wave, int ordinal, bool explosive)
    {
        // Keep the accepted G3-21 opening and exercise a fresh eight-gate
        // Horde. Replay both against the current catalog and closed gates.
        var current = _catalog;
        var fresh = ArenaDiskTests.Draw(current, wave, seed);
        ArenaSnapshot opening;
        try
        {
            if (!explosive)
                _catalog = WithoutBlast();
            var draw = ArenaDiskTests.Draw(_catalog, wave, seed);
            opening = Reach(wave, ArenaObjective.Horde, p => p.Random.Equals(draw.Random));
            Stop();
            Assert.AreEqual(seed, opening.Seed);
            CollectionAssert.AreEqual(draw.Modifiers, opening.Plan.Modifiers);
            Assert.AreEqual(fresh.Random, draw.Random);
            CollectionAssert.AreEqual(fresh.Arrivals, draw.Arrivals);
        }
        finally
        {
            _catalog = current;
        }
        TestContext.WriteLine($"fresh seed={seed} W{wave} " +
            string.Join(" ", fresh.Modifiers.Select(m => $"{m.Ordinal}={m.Id.Value}")));
        Assert.AreEqual(ordinal, opening.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Enraged).Ordinal);
        var control = ArenaDiskTests.WithSelection(opening, ArenaBalance.Initial(),
            opening.Plan.Modifiers.Where(m => m.Ordinal != ordinal)
                .Select(m => new ArenaPlan.Assignment(m.Ordinal, m.Id)).ToArray());
        var reference = new List<object>();
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (attempt == 2)
                StartWithClosedGates(opening);
            else
                Start(opening.Seed, opening: attempt == 0 ? control : opening);
            _combat.Health.SetExternalInvulnerable(true);
            _combat.Weapon.FireRate.Base = 0;
            var trace = new List<object>();
            Observe<Action<EnemyDeath>>("Died", d => trace.Add((d.Id, d.Position, d.Source)));
            Until(() => State.ArenaEnemyId(ordinal) > 0);
            var source = Member(ordinal);
            Assert.AreEqual("enemy.scorpion", source.Spec.Id.Value);
            Assert.Zero(source.ArenaBinding.Value.Stacks);
            var other = Member(1);
            Positions(source, default, other, Vector3.UnitX * 8);
            _enemies.ApplyDamageFrom(other.Id, 9999, State.Time, _combat, default);
            Assert.AreEqual(attempt == 0 ? 0 : 1, source.ArenaBinding.Value.Stacks);
            Step();
            trace.Add((State.Xp, State.ArenaTotals, State.EnemiesLeft, _random.Capture()));
            Pierce(source.Id);
            Step();
            Assert.AreEqual(opening.Totals.Kills + 2, State.ArenaTotals.Kills);
            Assert.AreEqual(opening.Plan.Random, _random.Capture());
            trace.Add((State.Xp, State.ArenaTotals, State.EnemiesLeft, _random.Capture()));
            Assert.AreEqual(4, trace.Count);
            if (attempt == 0)
                reference = trace;
            else
                CollectionAssert.AreEqual(reference, trace);
            Stop();
        }
    }
}
