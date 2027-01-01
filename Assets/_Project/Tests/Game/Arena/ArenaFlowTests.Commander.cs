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
    private const string CommanderFixtures = "Docs/plan/Arena-G3/20/";

    [TestCase(ArenaObjective.Normal), TestCase(ArenaObjective.Survival), TestCase(ArenaObjective.Hunt)]
    public void CommanderFrozenOpenings(ArenaObjective objective)
    {
        bool Eligible(ArenaArrival a) => a.Id.Value is "enemy.frog" or "enemy.bullfrog" && a.Role == ArenaRole.Required && !a.Elite;
        var source = Reach(26, objective, p => objective == ArenaObjective.Hunt
            ? p.Random.Equals(ArenaDiskTests.Draw(_catalog, 26, 18).Random)
            : p.Arrivals.Take(10).Any(Eligible));
        Stop();
        var input = ArenaBalance.Initial();
        var path = Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        void Check(string name, params ArenaPlan.Assignment[] rows)
        {
            var opening = ArenaDiskTests.WithSelection(source, input, rows);
            if (!string.IsNullOrEmpty(path))
                File.WriteAllText(Path.Combine(path, name + ".json"), ArenaDiskTests.Encode(_catalog, opening));
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            _combat.Health.SetExternalInvulnerable(true);
            Until(() => State.ArenaEnemyId(rows.Last().Ordinal) > 0);
            foreach (var m in opening.Plan.Modifiers)
                Assert.AreEqual(m, Member(m.Ordinal).ArenaBinding.Value.Modifier);
            Assert.AreEqual(opening.Plan.Random, _random.Capture());
            Stop();
        }
        ArenaPlan.Assignment Row(int n, string key) => new(n, new ContentId("modifier." + key));
        if (objective != ArenaObjective.Hunt)
        {
            Check(objective.ToString(), Row(source.Plan.Arrivals.First(Eligible).Ordinal, "commander"));
            return;
        }
        Check("Hunt", Row(4, "haste"), Row(8, "armored"), Row(10, "commander"));
        Check("Shield", Row(4, "haste"), Row(8, "commander"), Row(10, "shielded"));
        input.Effects = input.Effects with { CommanderRadiusMetres = 4, CommanderDamage = 18, CommanderMove = 7 };
        Check("Custom", Row(8, "commander"));
    }

    private delegate void AdmitAlly(int wave, int ordinal, ContentId id, ArenaRole role, int parent,
        bool elite, ArenaPlan.Modifier? modifier);
    private AdmitAlly _admitAlly;
    private SpawnRental _rentAlly;
    private Func<EnemyAgent, float, float?> _contact;

    // Isolate illegal plan combinations below the selector. Real live rentals and behaviours,
    // with high unused ordinals so these bodies have no claim on the objective or its shares.
    private void CommanderLane()
    {
        var original = _catalog;
        try
        {
            var id = new ContentId("enemy.scorpion");
            var f = original.Enemy(id);
            var ruler = new EnemySpec(id, f.NameKey, 100, 5, f.TargetPriority, f.ThreatCost,
                f.XpValue, false, 10, f.Reach, f.WindupTime, f.RecoverTime, f.AggroRange,
                f.Behaviour, isLight: f.IsLight, skitter: f.Skitter);
            _catalog = new ContentCatalog(original.Characters,
                original.Enemies.Select(e => e.Id == id ? ruler : e).ToArray(), original.Modes,
                original.Skills, original.Trees, original.Bosses, original.Paths);
            MovementLane();
            Step();
            typeof(ArenaEnemyRuntime).GetMethod("Begin", Internal).Invoke(Runtime, new object[] { 26 });
            _admitAlly = (AdmitAlly)typeof(ArenaEnemyRuntime).GetMethod("Admit", Internal)
                .CreateDelegate(typeof(AdmitAlly), Runtime);
            _rentAlly = (SpawnRental)typeof(EnemySystem).GetMethod("SpawnArrival", Internal)
                .CreateDelegate(typeof(SpawnRental), _enemies);
            _contact = (Func<EnemyAgent, float, float?>)typeof(EnemyAgent).GetMethod("CommitContact", Internal)
                .CreateDelegate(typeof(Func<EnemyAgent, float, float?>));
            _world.PlayerPosition = Vector3.UnitZ * 14;
        }
        finally
        {
            _catalog = original;
        }
    }

    private EnemyAgent Ally(int ordinal, float x, string body = "scorpion", string effect = null,
        float movement = 1, float damage = 1, bool elite = false, int parent = 0, ArenaPlan.Commander? custom = null)
    {
        var id = new ContentId("enemy." + body);
        ArenaPlan.IEffect payload = effect switch
        {
            "commander" => custom ?? new ArenaPlan.Commander(6, .25f, .15f),
            "haste" => new ArenaPlan.Haste(.15f),
            "berserker" => new ArenaPlan.Berserker(.3f, .3f, .2f, 3, 1),
            "shielded" => new ArenaPlan.Shielded(.4f),
            "armored" => new ArenaPlan.Armored(.25f, .5f),
            "regeneration" => new ArenaPlan.Regeneration(2, .05f, .4f),
            _ => null
        };
        _admitAlly(26, ordinal, id, ArenaRole.Required, parent, elite,
            payload == null ? null : new ArenaPlan.Modifier(ordinal, new ContentId("modifier." + effect), payload));
        return _rentAlly(id, Vector3.UnitX * x, ordinal, parent, 26, elite,
            new ArenaPlan.RegularRules(1, damage, movement, 1.3f, 1.2f, 2.4f, 1));
    }

    private EnemyAgent Flag(int ordinal = 39, float x = 0) => Ally(ordinal, x, "frog", "commander");

    private void Positions(EnemyAgent a, Vector3 at, EnemyAgent b, Vector3 to, float dt = .025f)
    {
        _world.EnemyCount = 0;
        foreach (var actor in _enemies.Registry.Alive)
        {
            ref var sense = ref _world.AddEnemy();
            sense.Id = actor.Id;
            sense.Position = actor == a ? at : actor == b ? to : actor.Position;
            sense.HasLineOfSight = true;
        }
        _world.Dt = dt;
        _intents.Clear();
        _run.Tick(_world);
    }

    private void Benefit(EnemyAgent actor, int id, float speed, float damage)
    {
        Assert.AreEqual(id, actor.CommanderId);
        Assert.AreEqual(speed, actor.MoveSpeed.Value, .00001);
        Assert.AreEqual(damage, _contact(actor, 1).Value, .00001);
    }

    [Test]
    public void CommanderInclusiveBoundaryAndContinuousMotion()
    {
        CommanderLane();
        var r = Ally(38, -7);
        var a = Flag();
        var cues = new ArenaCues(_run);
        Assert.True(cues.Bind(a.Id) && cues.Bind(r.Id));
        Assert.True(cues.Read(0, out var flag));
        Assert.AreEqual(new ArenaCues.Style(ArenaCues.Glyph.Pennant, Range: 6), flag.Style);
        Assert.Zero(a.CommanderId);
        void Sample(bool inside)
        {
            Benefit(r, inside ? a.Id : 0, inside ? 5.75f : 5, inside ? 12.5f : 10);
            Assert.True(cues.Read(1, out var frame));
            Assert.AreEqual(inside, frame.Recipient);
            var d = a.Position - r.Position;
            TestContext.WriteLine($"t={State.Time:R} A={a.Id} {a.Position} R={r.Id} {r.Position} d={new Vector2(d.X, d.Z).Length():R} source={r.CommanderId} speed={r.MoveSpeed.Value:R} hit={_contact(r, 1):R} pin={frame.Recipient}");
        }
        Sample(false);
        foreach (var direction in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ,
            new Vector3(.6f, 0, .8f), new Vector3(-.6f, 0, -.8f) })
        {
            foreach (float distance in new[] { 6.001f, 6, 5.999f, 6, 6.001f })
            {
                var point = distance * direction;
                if (distance == 6 && direction.X != 0 && direction.Z != 0)
                    point = new Vector3(Math.Sign(direction.X) * 3.6f, 0, Math.Sign(direction.Z) * 4.8f);
                Positions(a, Vector3.UnitY * 8, r, point);
                Sample(distance <= 6);
            }
        }
        Positions(a, r.Position, r, r.Position, .35f);
        Sample(true);
        Positions(a, Vector3.UnitX * 14, r, r.Position, 0);
        Sample(true);
        Positions(a, Vector3.UnitX * 14, r, r.Position, .001f);
        Sample(false);
        Positions(a, -Vector3.UnitX * 14, r, -Vector3.UnitX * 12, .17f);
        Sample(true);
        Pierce(a.Id);
        Sample(false);
    }

    [TestCase(false, false), TestCase(false, true), TestCase(true, true), TestCase(true, false)]
    public void CommanderOverlapHandoffAndRepair(bool reverse, bool removeB)
    {
        CommanderLane();
        var a = Flag(reverse ? 40 : 39, reverse ? 8 : 0);
        var r = Ally(38, 0);
        var b = Flag(reverse ? 39 : 40, reverse ? 0 : 8);
        if (reverse)
            (a, b) = (b, a);
        var cues = new ArenaCues(_run);
        cues.Bind(r.Id);
        foreach (int x in new[] { -7, 0, 4, 8, 15, 8, 4, 0, 8, 4 })
        {
            Positions(r, Vector3.UnitX * x, null, default);
            bool inside = x is >= 0 and <= 8;
            Benefit(r, !inside ? 0 : x == 8 ? b.Id : a.Id, inside ? 5.75f : 5, inside ? 12.5f : 10);
            Assert.True(cues.Read(0, out var frame));
            Assert.AreEqual(inside, frame.Recipient);
        }
        Positions(a, -Vector3.UnitX * 10, b, Vector3.UnitX * 8);
        Benefit(r, b.Id, 5.75f, 12.5f);
        Positions(a, default, b, Vector3.UnitX * 14);
        Benefit(r, a.Id, 5.75f, 12.5f);
        Positions(a, -Vector3.UnitX * 8, b, Vector3.UnitX * 15);
        Benefit(r, 0, 5, 10);
        Positions(a, default, b, Vector3.UnitX * 5);
        Assert.AreEqual((b.Id, a.Id), (a.CommanderId, b.CommanderId));
        Positions(a, default, b, Vector3.UnitX * 8);
        for (int i = 0; i < 3; i++)
        {
            int old = a.Id;
            Assert.True(_enemies.Despawn(old));
            Benefit(r, b.Id, 5.75f, 12.5f);
            var plain = _enemies.SpawnSummon(a.Spec.Id, Vector3.UnitX * 16);
            Assert.AreSame(a, plain);
            Assert.Zero(plain.CommanderId);
            _enemies.Despawn(plain.Id);
            a = Flag();
            Assert.False(_enemies.Despawn(old));
            Assert.False(cues.Bind(old));
            Benefit(r, a.Id, 5.75f, 12.5f);
            old = r.Id;
            _enemies.Despawn(old);
            r = Ally(38, 16);
            Benefit(r, 0, 5, 10);
            _enemies.Despawn(r.Id);
            r = Ally(38, 4);
            Assert.False(cues.Read(0, out _));
            cues.Release(old);
            cues.Bind(r.Id);
            Benefit(r, a.Id, 5.75f, 12.5f);
        }
        Pierce(removeB ? b.Id : a.Id);
        Benefit(r, removeB ? a.Id : b.Id, 5.75f, 12.5f);
        Assert.True(cues.Read(0, out var pin) && pin.Recipient);
        Pierce(removeB ? a.Id : b.Id);
        Benefit(r, 0, 5, 10);
        Assert.True(cues.Read(0, out pin) && !pin.Recipient);
    }

    [TestCase(1f, 5f, 5.75f), TestCase(1.05f, 5.25f, 6.0375f), TestCase(1.08f, 5.4f, 6.21f)]
    [TestCase(1.1f, 5.5f, 6.325f), TestCase(1.15f, 5.75f, 6.5f)]
    public void CommanderGrowthAndIndependentStatus(float wave, float normal, float speed)
    {
        CommanderLane();
        var r = Ally(38, 1, movement: wave);
        var h = Ally(37, 2, effect: "haste", movement: wave);
        Benefit(r, 0, normal, 10);
        Benefit(h, 0, speed, 10);
        var a = Flag();
        Benefit(r, a.Id, speed, 12.5f);
        Benefit(h, a.Id, 6.5f, 12.5f);
        foreach (var target in new[] { r, h })
        {
            _enemies.Haste(target.Id, .2f, .2f);
            _enemies.Slow(target.Id, .2f, .25f);
            Benefit(target, a.Id, 5.2f, 12.5f);
        }
        BerserkStep(.25f);
        Benefit(r, a.Id, speed, 12.5f);
        _enemies.Haste(r.Id, .2f, .25f);
        Pierce(a.Id);
        Benefit(h, 0, speed, 10);
        Benefit(r, 0, Math.Min(6.5f, normal * 1.2f), 10);
        BerserkStep(.25f);
        Benefit(r, 0, normal, 10);
    }

    [TestCase(1.2f, 12, 15, 15.6f, 18.6f), TestCase(1.3f, 13, 16.25f, 16.9f, 20.15f)]
    public void CommanderDirectDamageIsAdditive(float wave, float normal, float buff, float rage, float both)
    {
        CommanderLane();
        var r = Ally(38, 1, effect: "berserker", damage: wave);
        Benefit(r, 0, 5, normal);
        var a = Flag();
        Benefit(r, a.Id, 5.75f, buff);
        _enemies.ApplyDamage(r.Id, 70, State.Time, _combat);
        Benefit(r, a.Id, 6.5f, both);
        _enemies.Haste(r.Id, .2f, .25f);
        _enemies.Slow(r.Id, .2f, .25f);
        Benefit(r, a.Id, 5.2f, both);
        BerserkStep(.25f);
        Pierce(a.Id);
        Benefit(r, 0, 6, rage);
        var b = Flag(40);
        Pierce(r.Id);
        Assert.AreEqual(b.Id, r.CommanderId);
        Pierce(b.Id);
        Assert.AreEqual(DamageOwner.Friendly, r.ArenaBinding.Value.LethalOwner);
        BerserkStep(2.75f);
        Assert.False(r.IsAlive);
        Assert.Zero(r.CommanderId);
    }

    [TestCase("scorpion", 1, "enter"), TestCase("scorpion", 1, "exit"), TestCase("scorpion", 1, "kill")]
    [TestCase("frog", 1, "kill"), TestCase("bullfrog", 1, "kill"), TestCase("panther", 6, "kill")]
    [TestCase("bullfrog", 6, "enter"), TestCase("bullfrog", 6, "exit"), TestCase("bullfrog", 6, "air")]
    public void CommanderRealWindup(string body, int distance, string edge)
    {
        CommanderLane();
        var r = Ally(38, 0, body, damage: 1.2f);
        var a = Flag(39, edge == "enter" ? 9 : -4);
        _enemies.Stun(a.Id, 35);
        _world.PlayerPosition = Vector3.UnitX * distance;
        float hit = 0;
        Observe<Func<Attack, float>>("Committing", attack => hit = attack.Scaled);
        float hp = State.PlayerHp;
        Until(() => hit > 0);
        bool leap = body == "bullfrog" && distance == 6;
        float raw = r.Spec.ContactDamage * (leap ? r.Spec.Leap.DamageMultiplier : 1);
        Assert.AreEqual(raw * (edge == "enter" ? 1.2 : 1.5), hit, .001);
        if (leap)
            Assert.AreEqual(ChaserState.Crouch, ((ChaserBehaviour)r.Behaviour).State);
        if (edge is "exit" or "enter")
            Positions(a, Vector3.UnitX * (edge == "exit" ? 10 : -4), null, default);
        if (edge == "kill")
            Pierce(a.Id);
        if (leap)
        {
            Until(() => r.Behaviour is ChaserBehaviour { State: ChaserState.Air });
            if (edge == "air")
                Pierce(a.Id);
            _world.PlayerPosition = r.Position;
        }
        Until(() => State.PlayerHp < hp);
        Assert.AreEqual(hit, hp - State.PlayerHp, .001);
        TestContext.WriteLine($"{body} {edge} commit={hit:R} received={hp - State.PlayerHp:R}");
        if (body == "scorpion")
        {
            hp = State.PlayerHp;
            Until(() => State.PlayerHp < hp);
            Assert.AreEqual(edge == "enter" ? 15 : 12, hp - State.PlayerHp, .001);
        }
    }

    [TestCase("glassback", false), TestCase("glassback", true)]
    [TestCase("pitcher", false), TestCase("pitcher", true), TestCase("jackal", true)]
    [TestCase("twinshot-bombardier", true), TestCase("thorn_pitcher", true)]
    public void CommanderShotSurvivesCrossingDeathAndReuse(string name, bool inside)
    {
        CommanderLane();
        var shooter = Ally(38, 0, name, damage: 1.2f);
        var a = Flag(39, inside ? -2 : -10);
        _enemies.Stun(a.Id, 30);
        _world.PlayerPosition = Vector3.UnitX * (name is "pitcher" or "thorn_pitcher" ? 12 : 8);
        var shots = new List<ProjectileFired>();
        _hub.Subscribe<ProjectileFired>(shots.Add);
        var commits = new List<Attack>();
        Observe<Func<Attack, float>>("Committing", value => { commits.Add(value); return value.Scaled; });
        if (name == "glassback")
        {
            _combat.Targeter.Focus(shooter.Id);
            Until(() => shooter.Behaviour is ChaserBehaviour { State: ChaserState.Shine });
            Assert.True(_enemies.ApplyHeroDamage(shooter.Id, 5, State.Time, _combat).Blocked);
            Assert.True(commits.Single().Reflection);
            Pierce(a.Id);
        }
        Until(() => shots.Count > 0);
        var hit = commits.Single();
        Assert.AreEqual(hit.Authored * (inside ? 1.5 : 1.2), hit.Scaled, .001);
        if (name != "glassback")
        {
            Positions(a, Vector3.UnitX * (inside ? -10 : -2), null, default);
            Pierce(a.Id);
        }
        Pierce(shooter.Id);
        Assert.True(_enemies.Despawn(shooter.Id));
        var next = _enemies.SpawnSummon(shooter.Spec.Id, Vector3.UnitZ * 10);
        Assert.AreSame(shooter, next);
        Assert.Zero(next.CommanderId);
        float before = State.PlayerHp;
        Read<ProjectileSystem>("Projectiles").Tick(State.Time + 5, shots[0].Target, _combat, _enemies);
        Assert.AreEqual(hit.Scaled, before - State.PlayerHp, .001);
        TestContext.WriteLine($"{name} inside={inside} commit={hit.Scaled:R} received={before - State.PlayerHp:R}");
    }

    [TestCase("hero"), TestCase("pet"), TestCase("pierce"), TestCase("execute"), TestCase("poison")]
    public void CommanderGenuineSourceDeathBeforeCommit(string edge)
    {
        CommanderLane();
        var a = Flag();
        var r = Ally(38, 2);
        var deaths = new List<EnemyDeath>();
        Observe<Action<EnemyDeath>>("Died", deaths.Add);
        if (edge == "pet")
            _enemies.ApplyDamageFrom(a.Id, 999, State.Time, _combat, r.Position);
        else if (edge == "execute")
            _enemies.Execute(a.Id, State.Time, _combat);
        else if (edge == "pierce")
            Pierce(a.Id);
        else if (edge == "poison")
        {
            _enemies.Poison(a.Id, 999, 1);
            BerserkStep(.5f);
        }
        else
            _enemies.ApplyHeroDamage(a.Id, 999, State.Time, _combat);
        Assert.AreEqual(edge == "pet" ? DamageOwner.Pet : DamageOwner.Friendly, deaths.Single().Source);
        Benefit(r, 0, 5, 10);
        Pierce(r.Id);
        Assert.AreEqual(2, deaths.Count);
    }

    [TestCase("shaman", true), TestCase("jackal-priest", true)]
    [TestCase("shaman", false), TestCase("jackal-priest", false)]
    public void CommanderNativeHealingAndExpiry(string type, bool patientIsSource)
    {
        float Native(bool aura)
        {
            CommanderLane();
            var a = aura ? Flag() : Ally(39, 0, "frog");
            var r = Ally(38, 1);
            var patient = patientIsSource ? a : r;
            _enemies.Stun(a.Id, 20);
            _enemies.Stun(r.Id, 20);
            _enemies.ApplyDamage(patient.Id, patient.Health.MaxHp.Value * .65f, State.Time, _combat);
            float hp = patient.Health.Current;
            var healer = _enemies.SpawnSummon(new ContentId("enemy." + type), Vector3.UnitX * 2);
            Assert.Null(healer.ArenaBinding);
            Assert.AreEqual(aura ? a.Id : 0, healer.CommanderId);
            Until(() => patient.Health.Current > hp);
            float gain = patient.Health.Current - hp;
            if (type == "shaman")
            {
                Assert.True(r.CrowdControl.Has(_enemies.Statuses.Hasted));
                if (aura)
                    CheckSpeed(r, 1.3f);
                _enemies.Despawn(healer.Id);
                Until(() => !r.CrowdControl.Has(_enemies.Statuses.Hasted));
                CheckSpeed(r, aura ? 1.15f : 1);
            }
            else
            {
                Assert.AreEqual(patient.Id, ((ShamanBehaviour)healer.Behaviour).MendTargetId);
                _enemies.ApplyDamage(healer.Id, 1, State.Time, _combat);
                Step();
                Assert.AreNotEqual(ShamanState.Mend, ((ShamanBehaviour)healer.Behaviour).State);
            }
            Stop();
            return gain;
        }
        Assert.AreEqual(Native(false), Native(true), .00001);
    }

    [Test]
    public void CommanderCompleteRentalPoolAndCustomChoice()
    {
        CommanderLane();
        var b = Flag(40, 4);
        var a = Ally(39, 0, "bullfrog", "commander", custom: new ArenaPlan.Commander(4, .18f, .07f));
        var r = Ally(38, 4);
        Benefit(r, a.Id, 5.35f, 11.8f);
        Positions(r, Vector3.UnitX * 4.001f, null, default);
        Benefit(r, b.Id, 5.75f, 12.5f);
        var elite = Ally(37, 3, "mossguard", elite: true);
        _enemies.Stun(elite.Id, 3);
        _enemies.Root(elite.Id, 3);
        Assert.True(elite.CrowdControl.IsStunned && elite.CrowdControl.IsRooted);
        Assert.False(_enemies.IsLight(elite.Id));
        var boss = _enemies.SpawnBoss(new ContentId("boss.croaker"), Vector3.UnitX);
        Assert.Zero(boss.CommanderId);
        Assert.True(_enemies.Despawn(boss.Id));
        var child = Ally(36, 1, "scorpling", parent: 999);
        Assert.AreEqual(a.Id, child.CommanderId);
        var cues = new ArenaCues(_run);
        while (_enemies.LivingCount() < ArenaRules.BodyLimit)
            _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX);
        foreach (var actor in _enemies.Registry.Alive)
            Assert.True(actor.CommanderId != 0 && cues.Bind(actor.Id));
        for (int i = 0; i < 18; i++)
            Assert.True(cues.Read(i, out var f) && f.Recipient);
        Pierce(a.Id);
        foreach (var actor in _enemies.Registry.Alive)
            if (actor.IsAlive)
                Assert.AreEqual(actor == b ? 0 : b.Id, actor.CommanderId);
        _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX);
        int covered = 0;
        foreach (var actor in _enemies.Registry.Alive)
            if (actor.IsAlive && actor.CommanderId == b.Id)
                covered++;
        Assert.AreEqual(17, covered);
        Pierce(b.Id);
        foreach (var actor in _enemies.Registry.Alive)
            Assert.Zero(actor.CommanderId);
    }

    [Test]
    public void CommanderWarmAdmissionRepairCommitExitAndReturn()
    {
        CommanderLane();
        var frog = new ContentId("enemy.frog");
        var m = new ArenaPlan.Modifier(39, new ContentId("modifier.commander"), new ArenaPlan.Commander(6, .25f, .15f));
        var rules = new ArenaPlan.RegularRules(1, 1, 1, 1.3f, 1.2f, 2.4f, 1);
        var r = Ally(38, 4);
        var b = Flag(40, 8);
        var cues = new ArenaCues(_run);
        cues.Bind(r.Id);
        var world = new WorldSnapshot(2);
        world.AddEnemy().Id = r.Id;
        float total = 0;
        int n = 0;
        AllocationAssert.None(() =>
        {
            _admitAlly(26, 39, frog, ArenaRole.Required, 0, false, m);
            var a = _rentAlly(frog, default, 39, 0, 26, false, rules);
            cues.Bind(a.Id);
            world.Enemies[0].Position = Vector3.UnitX * 4;
            _enemies.Ingest(world);
            total += _contact(r, 1).Value;
            cues.Read(0, out _);
            cues.Read(1, out _);
            int id = a.Id;
            _enemies.Despawn(id);
            if (r.CommanderId == b.Id)
                n++;
            cues.Release(id);
            world.Enemies[0].Position = Vector3.UnitX * 16;
            _enemies.Ingest(world);
            total += _contact(r, 1).Value;
        }, 128);
        Assert.AreEqual(129, n);
        Assert.AreEqual(129 * 22.5f, total);
        var live = Flag();
        int pass = 0;
        AllocationAssert.None(() =>
        {
            if (pass++ == 0)
                return;
            Pierce(live.Id);
            Pierce(b.Id);
            Pierce(r.Id);
            cues.Clear();
        }, 1);
        Assert.False(r.IsAlive);
    }

    [Test]
    public void CommanderRecipientsAcrossRosterAndReusedSummons()
    {
        CommanderLane();
        var a = Flag();
        int n = 38;
        foreach (var row in _catalog.Mode(ArenaSnapshot.Mode).Roster)
        {
            var ally = Ally(n--, 3, row.SpecId.Value.Substring(6));
            Assert.AreEqual(a.Id, ally.CommanderId, row.SpecId.Value);
            CheckSpeed(ally, 1.15f);
            Assert.AreEqual(ally.ContactDamage.Value * 1.25f, _contact(ally, 1).Value, .00001);
            TestContext.WriteLine($"{row.SpecId} {ally.Spec.Behaviour} {ally.Spec.ContactDamage} => {_contact(ally, 1)}");
        }
        var same = _enemies.Registry.Alive[1];
        typeof(EnemyAgent).GetProperty("IsHidden").SetValue(same, true);
        typeof(EnemyAgent).GetProperty("IsVulnerable").SetValue(same, false);
        _enemies.Ingest(_world);
        Assert.AreEqual(a.Id, same.CommanderId);
        int old = same.Id;
        _enemies.Despawn(old);
        var s = _enemies.SpawnSummon(new ContentId("enemy.frog"), Vector3.UnitX);
        Assert.AreSame(same, s);
        Assert.Null(s.ArenaBinding);
        CheckSpeed(s, 1.15f);
        Assert.AreEqual(s.ContactDamage.Value * 1.25f, _contact(s, 1).Value);
        _enemies.Haste(s.Id, .2f, 3);
        CheckSpeed(s, 1.3f);
        Pierce(a.Id);
        CheckSpeed(s, 1.2f);
        Assert.Zero(s.CommanderId);
        Assert.IsNull(_contact(s, 1));
    }

    [Test]
    public void CommanderIndependentDirectStateAndRentalIdentities()
    {
        CommanderLane();
        var a = Flag();
        var armor = Ally(38, 1, effect: "armored");
        var shield = Ally(37, 2, effect: "shielded");
        var regen = Ally(36, 3, effect: "regeneration");
        _enemies.ApplyDamage(armor.Id, 80, State.Time, _combat);
        _enemies.ApplyDamage(shield.Id, 50, State.Time, _combat);
        _enemies.ApplyDamage(regen.Id, 50, State.Time, _combat);
        Assert.True(armor.ArenaBinding.Value.ArmorBroken);
        Assert.AreEqual((40f, 90f, 0f), (armor.Health.Current, shield.Health.Current, shield.Health.GrantedShield));
        _enemies.Stun(a.Id, 10);
        BerserkStep(2.5f);
        Assert.AreEqual(52.5, regen.Health.Current);
        foreach (var target in new[] { armor, shield, regen })
        {
            Benefit(target, a.Id, 5.75f, 12.5f);
            int old = target.Id;
            var state = target.ArenaBinding.Value;
            var hp = target.Health.Current;
            _enemies.Despawn(old);
            var fresh = Ally(state.Ordinal, 12, effect: state.Modifier.Value.Id.Value.Substring(9));
            Assert.AreEqual(state with { Id = fresh.Id }, fresh.ArenaBinding.Value);
            Assert.AreEqual(hp, fresh.Health.Current);
            Benefit(fresh, 0, 5, 10);
            Assert.False(_enemies.SetCommanderMovementBonus(old, .1f));
            Positions(fresh, Vector3.UnitX, null, default);
            Benefit(fresh, a.Id, 5.75f, 12.5f);
        }
        int source = a.Id;
        _enemies.Despawn(source);
        var haste = Ally(35, 2, "frog", "haste");
        Assert.AreSame(a, haste);
        Assert.Zero(haste.CommanderId);
        CheckSpeed(haste, 1.15f);
        int oldId = shield.Id;
        _enemies.Despawn(oldId);
        var replacement = Flag();
        Assert.AreSame(shield, replacement);
        Assert.Zero(replacement.Health.GrantedShield);
        Assert.AreEqual(replacement.Id, haste.CommanderId);
        CheckSpeed(haste, 1.30f);
        Assert.False(_enemies.Despawn(source));
        Assert.False(_enemies.Despawn(oldId));
    }

    [TestCase("finish"), TestCase("end"), TestCase("defeat"), TestCase("last"), TestCase("simultaneous")]
    public void CommanderObjectiveAndDisposal(string edge)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            File.Copy(CommanderFixtures + "Normal.json", Path.Combine(dir, "arena.json"));
            var store = new LocalJsonSaveStore(dir, _catalog);
            var opening = store.LoadArena().Result.Value;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                StartWithClosedGates(opening);
                _combat.Health.SetExternalInvulnerable(true);
                _combat.Weapon.FireRate.Base = 0;
                Until(() => State.ArenaEnemyId(9) > 0);
                var a = Member(9);
                var r = Member(1);
                Positions(a, Vector3.UnitX * 5, r, Vector3.UnitX * 6);
                Assert.AreEqual(a.Id, r.CommanderId);
                if (attempt == 0)
                {
                    _enemies.ApplyDamage(a.Id, 1, State.Time, _combat);
                    Stop();
                    Assert.Zero(r.CommanderId);
                    Assert.True(opening.Matches(store.LoadArena().Result.Value));
                    continue;
                }
                Assert.AreEqual(a.Health.MaxHp.Value, a.Health.Current);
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
                Assert.Zero(r.CommanderId);
            }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public void CommanderPresentationParity()
    {
        var reference = new List<object>();
        var rate = UnityEngine.Application.targetFrameRate;
        try
        {
            foreach (int quality in new[] { -1, 0, 1, 2 })
            {
                var trace = new List<object>();
                CommanderLane();
                if (quality >= 0)
                    UnityEngine.Application.targetFrameRate = new MobilePresentation((MobilePresentation.Tier)quality).FrameRate(false);
                var cues = new ArenaCues(_run);
                _hub.Subscribe<EnemySpawned>(e => { if (quality >= 0) cues.Bind(e.Id); });
                _hub.Subscribe<EnemyDied>(e => cues.Release(e.Id));
                _hub.Subscribe<EnemyDespawned>(e => cues.Release(e.Id));
                Observe<Func<Attack, float>>("Committing", h => { trace.Add(h); return h.Scaled; });
                Observe<Action<EnemyDeath>>("Died", d => trace.Add((d.Id, d.Source, d.Binding)));
                var a = Flag();
                var b = Flag(40, 8);
                var r = Ally(38, 4, effect: "haste");
                _world.PlayerPosition = Vector3.UnitX * 5;
                _enemies.Stun(b.Id, 40);
                for (int i = 0; i < 72; i++)
                {
                    if (i == 12)
                    {
                        _enemies.Despawn(a.Id);
                        a = Flag();
                    }
                    if (i == 66)
                    {
                        Pierce(a.Id);
                        Pierce(b.Id);
                    }
                    Positions(a, Vector3.UnitX * (i % 5 - 2), r, Vector3.UnitX * (i % 16 < 12 ? 4 : 9), .0625f);
                    for (int j = 0; j <= quality; j++)
                        for (int k = 0; k < 3; k++)
                            cues.Read(k, out _);
                    trace.Add((State.Time, r.CommanderId, r.MoveSpeed.Value, State.PlayerHp, State.ArenaTotals,
                        State.EnemiesLeft, State.Xp, _random.Capture()));
                    foreach (var intent in _intents.EnemyMoves)
                        trace.Add((intent.Id, intent.Velocity, intent.FacingXZ, intent.LandingPosition));
                }
                Assert.True(trace.OfType<Attack>().Any());
                Assert.Less(State.PlayerHp, _combat.Health.MaxHp.Value);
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

    [Test]
    public void CommanderFirstUndrawnAfterHistoricalOpening()
    {
        int seed = Enumerable.Range(1, 500).First(s =>
            ArenaDiskTests.Draw(_catalog, 22, s).Modifiers.Any(m => m.Effect is ArenaPlan.Commander) &&
            ArenaDiskTests.Draw(_catalog, 21, s).Objective == ArenaObjective.Normal);
        var key = ArenaDiskTests.Draw(_catalog, 21, seed).Random;
        var source = Reach(21, ArenaObjective.Normal, p => p.Random.Equals(key));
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
        var mod = rest.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Commander);
        Assert.AreEqual(22, rest.Plan.Wave);
        Assert.AreSame(rest.Plan, Admit().Plan);
        _combat.Weapon.FireRate.Base = 0;
        _combat.Health.SetExternalInvulnerable(true);
        for (int i = 0; i < 1200 && State.ArenaEnemyId(mod.Ordinal) == 0; i++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                    Pierce(actor.Id);
            Step();
        }
        var a = Member(mod.Ordinal);
        Assert.AreEqual(mod, a.ArenaBinding.Value.Modifier);
        Assert.AreEqual(rest.Plan.Random, _random.Capture());
        TestContext.WriteLine($"production successor seed={seed} W22 {mod.Ordinal} {a.Spec.Id}");
    }

    [Test]
    public void CommanderNaturalHordeKeepsRecipientsAcrossTiers()
    {
        // Seed 16 is the G3-20 six-gate draw. Replay the exact accepted trio against current code.
        var current = _catalog;
        ArenaSnapshot opening;
        try
        {
            var settings = ArenaBalance.Initial();
            settings.Modifiers[6].Gate = settings.Modifiers[6].Gate with { Enabled = false };
            settings.Modifiers[7].Gate = settings.Modifiers[7].Gate with { Enabled = false };
            _catalog = ArenaDiskTests.WithBalance(current, settings);
            var draw = ArenaDiskTests.Draw(_catalog, 26, 16);
            opening = Reach(26, ArenaObjective.Horde, p => p.Random.Equals(draw.Random));
            Stop();
        }
        finally
        {
            _catalog = current;
        }
        Assert.AreEqual(16, opening.Seed);
        CollectionAssert.AreEqual(new[] { 11, 13, 17 }, opening.Plan.Modifiers.Select(m => m.Ordinal));
        var baseline = new List<object>();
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
                _hub.Subscribe<EnemyDespawned>(e => cues.Release(e.Id));
                _hub.Subscribe<EnemyDied>(e => cues.Release(e.Id));
                Observe<Func<Attack, float>>("Committing", h => { trace.Add(h); return h.Scaled; });
                Observe<Action<EnemyDeath>>("Died", d => trace.Add((d.Id, d.Source, d.Binding)));
                for (int i = 0; i < 1200 && State.ArenaEnemyId(17) <= 0; i++)
                {
                    foreach (var actor in _enemies.Registry.Alive)
                        if (actor.IsAlive && actor.ArenaBinding?.Modifier == null)
                            Pierce(actor.Id);
                    Step();
                }
                var a = Member(11);
                var regen = Member(13);
                var haste = Member(17);
                Assert.IsInstanceOf<ArenaPlan.Regeneration>(regen.ArenaBinding.Value.Modifier.Value.Effect);
                Assert.IsInstanceOf<ArenaPlan.Haste>(haste.ArenaBinding.Value.Modifier.Value.Effect);
                Positions(a, default, regen, Vector3.UnitX);
                Positions(a, default, haste, -Vector3.UnitX);
                Assert.AreEqual((a.Id, a.Id), (regen.CommanderId, haste.CommanderId));
                CheckSpeed(regen, 1.265f);
                CheckSpeed(haste, 1.30f);
                _enemies.ApplyDamage(regen.Id, 10, State.Time, _combat);
                int old = a.Id;
                for (int i = 0; i < 120; i++)
                {
                    if (i == 5)
                        Step(old);
                    else if (i == 60)
                    {
                        Assert.Greater(State.ArenaEnemyId(11), old);
                        a = Member(11);
                        Positions(a, default, regen, Vector3.UnitX);
                        Assert.AreEqual(a.Id, regen.CommanderId);
                    }
                    else
                        Step();
                    if (i == 80)
                    {
                        _enemies.ApplyDamageFrom(a.Id, 1000, State.Time, _combat, regen.Position);
                        Pierce(haste.Id);
                        Assert.Zero(regen.CommanderId);
                    }
                    for (int sample = 0; sample <= quality; sample++)
                        for (int k = 0; k < ArenaRules.BodyLimit; k++)
                            cues.Read(k, out _);
                    trace.Add((State.Time, regen.CommanderId, regen.MoveSpeed.Value, regen.Health.Current,
                        State.ArenaTotals, State.EnemiesLeft, State.Xp, _random.Capture()));
                    foreach (var move in _intents.EnemyMoves)
                        trace.Add((move.Id, move.Velocity, move.FacingXZ, move.LandingPosition));
                }
                Assert.True(regen.Health.Current > regen.Health.MaxHp.Value - 10);
                Assert.AreEqual(opening.Plan.Random, _random.Capture());
                if (quality >= 0)
                    CollectionAssert.AreEqual(baseline, trace);
                else
                    baseline = trace;
                Stop();
            }
        }
        finally
        {
            UnityEngine.Application.targetFrameRate = rate;
        }
    }

    [Test]
    public void CommanderMovementIntentsAndSameStepPoison()
    {
        CommanderLane();
        var a = Flag();
        var r = Ally(38, 2, "panther");
        float Speed()
        {
            Step();
            return _intents.EnemyMoves.Single(m => m.Id == r.Id).Velocity.Length();
        }
        Step();
        Assert.AreEqual(r.Spec.MoveSpeed * 1.15f, Speed(), .00001);
        _enemies.Stun(r.Id, 2 * _world.Dt);
        _enemies.Root(r.Id, 3 * _world.Dt);
        Assert.Zero(Speed());
        Assert.Zero(Speed());
        Assert.AreEqual(r.Spec.MoveSpeed * 1.15f, Speed(), .00001);
        _enemies.Poison(a.Id, 999, 1);
        _world.Dt = .5f;
        Assert.AreEqual(r.Spec.MoveSpeed, Speed(), .00001);
        Assert.Zero(r.CommanderId);
    }

    [Test]
    public void CommanderWarmSurvivorRetirement()
    {
        CommanderLane();
        var retire = (Action)typeof(EnemySystem).GetMethod("RetireWave", Internal)
            .CreateDelegate(typeof(Action), _enemies);
        var begin = (Action<int>)typeof(ArenaEnemyRuntime).GetMethod("Begin", Internal)
            .CreateDelegate(typeof(Action<int>), Runtime);
        var frog = new ContentId("enemy.frog");
        var m = new ArenaPlan.Modifier(39, new ContentId("modifier.commander"), new ArenaPlan.Commander(6, .25f, .15f));
        var rules = new ArenaPlan.RegularRules(1, 1, 1, 1.3f, 1.2f, 2.4f, 1);
        int clean = 0;
        AllocationAssert.None(() =>
        {
            begin(26);
            _admitAlly(26, 38, frog, ArenaRole.Required, 0, false, null);
            _admitAlly(26, 39, frog, ArenaRole.Required, 0, false, m);
            var r = _rentAlly(frog, default, 38, 0, 26, false, rules);
            var a = _rentAlly(frog, Vector3.UnitX, 39, 0, 26, false, rules);
            if (r.CommanderId == a.Id)
                retire();
            if (r.CommanderId == 0 && _enemies.Registry.AliveCount == 0)
                clean++;
        }, 32);
        Assert.AreEqual(33, clean);
    }
}
