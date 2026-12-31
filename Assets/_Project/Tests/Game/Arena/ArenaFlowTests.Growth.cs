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
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Game.Adapters;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test]
    public void OnlyTheUndrawnWaveGetsModifiersAndRestKeepsTheSameSelection()
    {
        var original = _catalog;
        var input = ArenaBalance.Initial();
        input.Bands[^1].ChancePercent = 100;
        var enabled = ArenaDiskTests.WithTestModifiers(original, input, "modifier.haste", "modifier.armored");
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string path = Path.Combine(dir, "arena.json");
            string legacy = ArenaDiskTests.Legacy("elite");
            File.WriteAllText(path, legacy);
            _catalog = enabled;
            var store = new LocalJsonSaveStore(dir, enabled);
            var prior = store.LoadArena().Result.Value;
            Assert.AreEqual(legacy, File.ReadAllText(path));
            Start(prior.Seed, opening: prior);
            Assert.IsEmpty(State.FreezeArenaPlan().Modifiers);
            for (int i = 0; i < 2000 && !_run.OpeningRecorder.NeedsCapture; i++)
            {
                foreach (var actor in _enemies.Registry.Alive)
                    if (actor.IsAlive)
                        Pierce(actor.Id);
                Step();
            }
            var rest = Accept();
            Assert.AreEqual((ArenaPhase.Rest, 27), (rest.Phase, rest.Plan.Wave));
            Assert.IsNotEmpty(rest.Plan.Modifiers);
            TestContext.WriteLine(string.Join(",", rest.Plan.Modifiers.Select(m => $"{m.Ordinal}={m.Id}")));
            ArenaDiskTests.Save(store, rest);
            var opening = Admit();
            Assert.AreSame(rest.Plan, opening.Plan);
            Stop();

            _catalog = original;
            var resumed = new LocalJsonSaveStore(dir, original).LoadArena().Result.Value;
            Assert.True(rest.Matches(resumed));
            Start(resumed.Seed, opening: resumed);
            var actual = Admit();
            CollectionAssert.AreEqual(opening.Plan.Modifiers, actual.Plan.Modifiers);
            Assert.AreEqual(opening.Plan.Random, actual.Plan.Random);
            Assert.True(actual.CanReplace(resumed));
            int ordinal = actual.Plan.Modifiers[0].Ordinal;
            Until(() => State.ArenaEnemyId(ordinal) != 0);
            Assert.AreEqual(rest.Plan.Modifiers[0], Member(ordinal).ArenaBinding.Value.Modifier);
        }
        finally
        {
            _catalog = original;
            Directory.Delete(dir, true);
        }
    }

    private EnemyAgent RentRegular(string name, float distance, int wave, bool elite = false, int ordinal = 0)
    {
        var growth = ArenaPlan.RegularRules.Resolve(_catalog.Mode(ArenaSnapshot.Mode).Balance, wave, false, elite);
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", Internal);
        return (EnemyAgent)spawn.Invoke(_enemies, new object[]
            { new ContentId("enemy." + name), _world.PlayerPosition + Vector3.UnitX * distance, ordinal, 0, wave, elite, growth });
    }

    private static void CheckRegular(EnemyAgent actor, float hp, float damage, float movement = 1)
    {
        Assert.AreEqual(actor.Spec.MaxHp, actor.Health.MaxHp.Base);
        Assert.AreEqual(actor.Spec.ContactDamage, actor.ContactDamage.Base);
        Assert.AreEqual(actor.Spec.MaxHp * hp, actor.Health.MaxHp.Value, .001f);
        Assert.AreEqual(actor.Health.MaxHp.Value, actor.Health.Current);
        Assert.AreEqual(actor.Spec.ContactDamage * damage, actor.ContactDamage.Value, .001f);
        Assert.AreEqual(actor.Spec.MoveSpeed, actor.MoveSpeed.Base);
        CheckSpeed(actor, movement);
    }

    private static void CheckSpeed(EnemyAgent actor, float factor) =>
        Assert.AreEqual(actor.Spec.MoveSpeed * factor, actor.MoveSpeed.Value, .00001f);

    [TestCase(1, 1, 1, 1f)]
    [TestCase(6, 1.15f, 1.05f, 1f)]
    [TestCase(11, 1.30f, 1.10f, 1.03f)]
    [TestCase(16, 1.45f, 1.15f, 1.05f)]
    [TestCase(21, 1.60f, 1.20f, 1.08f)]
    [TestCase(26, 1.75f, 1.25f, 1.10f)]
    [TestCase(31, 1.80f, 1.26f, 1.11f)]
    [TestCase(36, 1.85f, 1.27f, 1.12f)]
    [TestCase(41, 1.90f, 1.28f, 1.13f)]
    [TestCase(46, 1.95f, 1.29f, 1.14f)]
    [TestCase(51, 2, 1.30f, 1.15f)]
    [TestCase(int.MaxValue, 2, 1.30f, 1.15f)]
    public void GrowthIsVisibleAtSpawnAndNeverStacks(int wave, float hp, float damage, float movement)
    {
        Start();
        EnemyAgent pooled = null;
        int seen = 0;
        _hub.Subscribe<EnemySpawned>(e =>
        {
            Assert.True(_enemies.Registry.TryGet(e.Id, out var actor));
            Assert.AreEqual(e.IsElite, actor.IsElite);
            CheckRegular(actor, e.IsElite ? hp * 1.2f : hp, damage, movement);
            seen++;
        });
        int slots = wave == int.MaxValue ? 1 : 4;
        for (int i = 0; i < slots; i++)
            for (int promotion = wave >= 6 ? 1 : 0; promotion >= 0; promotion--)
            {
                var actor = RentRegular("bullfrog", 2, wave + i, promotion == 1);
                Assert.AreSame(pooled ??= actor, actor);
                Assert.True(_enemies.Despawn(actor.Id));
            }
        Assert.AreEqual(slots * (wave >= 6 ? 2 : 1), seen);
    }

    [TestCase("frog", 1, false, 10)]
    [TestCase("panther", 6, false, 17.5f)]
    [TestCase("bullfrog", 6, true, 18.75f)]
    public void ContactAndLeapApplyWaveDamageOnce(string name, int distance, bool elite, float expected)
    {
        Start();
        _blocked = true;
        _combat.Weapon.FireRate.Base = 0;
        var actor = RentRegular(name, distance, 26, elite);
        float before = State.PlayerHp;
        if (elite)
        {
            Until(() => actor.Behaviour is ChaserBehaviour { State: ChaserState.Air });
            _world.PlayerPosition = actor.Position;
        }
        Until(() => State.PlayerHp < before);
        Assert.AreEqual(expected, before - State.PlayerHp, .001f);
    }

    [TestCase("pitcher", 0, 15)]
    [TestCase("twinshot-bombardier", 0, 15)]
    [TestCase("twinshot-bombardier", 1, 15)]
    [TestCase("glassback", 0, 7.5f)]
    public void ReleasedShotKeepsDamageAfterShooterReuse(string name, int index, float expected)
    {
        Start();
        _blocked = true;
        _combat.Weapon.FireRate.Base = 0;
        float distance = name == "pitcher" ? 12 : 8;
        var prior = RentRegular(name, distance, 51);
        Assert.True(_enemies.Despawn(prior.Id));
        var shooter = RentRegular(name, distance, 26);
        Assert.AreSame(prior, shooter);
        int id = shooter.Id;
        var shots = new List<ProjectileFired>();
        _hub.Subscribe<ProjectileFired>(shot =>
        {
            if (shot.SourceId == id)
                shots.Add(shot);
        });
        if (name == "glassback")
        {
            _combat.Targeter.Focus(id);
            Until(() => shooter.Behaviour is ChaserBehaviour { State: ChaserState.Shine });
            Assert.True(_enemies.ApplyHeroDamage(id, 5, State.Time, _combat).Blocked);
        }
        Until(() => shots.Count > index);
        if (index == 1)
            Assert.AreEqual(.9f, shots[1].FlightTime - shots[0].FlightTime, .001f);
        Assert.True(_enemies.Despawn(id));
        var reused = _enemies.SpawnSummon(shooter.Spec.Id, Vector3.UnitZ * 8);
        Assert.AreSame(shooter, reused);
        CheckRegular(reused, 1, 1);
        float before = State.PlayerHp;
        Read<ProjectileSystem>("Projectiles").Tick(State.Time + 5, shots[index].Target, _combat, _enemies);
        Assert.AreEqual(expected, before - State.PlayerHp, .001f);
    }

    [TestCase(ArenaPlan.LegacyRuntime, false)]
    [TestCase(ArenaPlan.LegacyRuntime, true)]
    [TestCase(ArenaPlan.ClearTermsRuntime)]
    [TestCase(ArenaPlan.RegularGrowthRuntime)]
    [TestCase(ArenaPlan.CurrentRuntime)]
    public void GrowthStartsAtTheFirstUndrawnWave(string runtime, bool normalized = false)
    {
        var live = Reach(26, ArenaObjective.Elite);
        Assert.AreEqual(38, live.Seed);
        Assert.AreEqual(ArenaPlan.CurrentRuntime, live.Plan.Runtime.Value);
        Until(() => State.ArenaReleased == 3);
        CheckRegular(Member(1), 2.1f, 1.25f, 1.1f);
        CheckRegular(Member(2), 1.75f, 1.25f, 1.1f);
        CheckRegular(Member(3), 2.1f, 1.25f, 1.1f);
        _enemies.Haste(Member(2).Id, .25f, 3.5f);
        CheckSpeed(Member(2), 1.3f);
        Stop();

        string json = runtime switch
        {
            ArenaPlan.LegacyRuntime => ArenaDiskTests.Legacy("elite"),
            ArenaPlan.ClearTermsRuntime => File.ReadAllText(Path.Combine("Docs", "plan", "Arena-G3", "09", "Fixtures", "elite.json")),
            ArenaPlan.RegularGrowthRuntime => File.ReadAllText(Path.Combine("Docs", "plan", "Arena-G3", "10", "Fixtures", "elite.json")),
            _ => ArenaDiskTests.Encode(_catalog, live)
        };
        var original = _catalog;
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            // Replace the catalog after acceptance. W27 uses the edited one-wave tail and both caps.
            var edit = ArenaBalance.Initial();
            edit.Regular.Rows[^1] = new ArenaBalance.Row(26, 62, 18, 9);
            edit.Regular = edit.Regular with { Interval = 1, Increment = new(25, 10, 5), Ceiling = new(80, 27, 13) };
            edit.CombinedMovePercent = 19;
            edit.EliteFactor = 1.3f;
            edit.EliteCeiling = 2.34f;
            _catalog = ArenaDiskTests.WithBalance(original, edit);
            string path = Path.Combine(directory, "arena.json");
            File.WriteAllText(path, json);
            var store = new LocalJsonSaveStore(directory, _catalog);
            var accepted = store.LoadArena().Result.Value;
            Assert.AreEqual(json, File.ReadAllText(path));
            if (normalized)
            {
                string v2 = ArenaDiskTests.Encode(_catalog, accepted);
                File.WriteAllText(path, v2);
                store = new LocalJsonSaveStore(directory, _catalog);
                var reread = store.LoadArena().Result.Value;
                Assert.True(accepted.Matches(reread));
                Assert.AreEqual(v2, File.ReadAllText(path));
                accepted = reread;
            }
            Assert.AreEqual((2, 2, runtime), (accepted.Version, accepted.RulesRevision, accepted.Plan.Runtime.Value));
            var p = accepted.Plan;
            Assert.AreEqual(live.Plan.Arrivals, p.Arrivals);
            Assert.AreEqual(live.Plan.Random, p.Random);
            Assert.AreEqual(live.Plan.Signatures, p.Signatures);
            Assert.AreEqual(live.Plan.Bag, p.Bag);
            Assert.AreEqual(live.Plan.RecentBosses, p.RecentBosses);
            Assert.AreEqual((23, 4, 10), (p.Arrivals[0].Price, p.Arrivals[1].Price, p.Arrivals[2].Price));
            bool current = runtime == ArenaPlan.CurrentRuntime;
            bool growth = current || runtime == ArenaPlan.RegularGrowthRuntime;
            Assert.AreEqual(growth, p.RegularGrowth.HasValue);
            if (!p.IsLegacy)
                Assert.AreEqual(live.Plan.Regular, p.Regular);
            if (current)
                Assert.True(live.Matches(accepted));
            Start(accepted.Seed, opening: accepted);
            Until(() => State.ArenaReleased == 3);
            CheckRegular(Member(1), growth ? 2.1f : 1.5f, growth ? 1.25f : 1.2f, current ? 1.1f : 1);
            CheckRegular(Member(2), growth ? 1.75f : 1.35f, growth ? 1.25f : 1.2f, current ? 1.1f : 1);
            CheckRegular(Member(3), growth ? 2.1f : 1.5f, growth ? 1.25f : 1.2f, current ? 1.1f : 1);
            var rental = Member(2);
            _enemies.Haste(rental.Id, .25f, 3.5f);
            CheckSpeed(rental, current ? 1.3f : 1.25f);
            _enemies.Haste(rental.Id, .45f, 1);
            CheckSpeed(rental, current ? 1.3f : 1.45f);
            Assert.AreEqual(current, _enemies.SetCommanderMovementBonus(rental.Id, .1f));
            for (int i = 0; i < 2000 && !_run.OpeningRecorder.NeedsCapture; i++)
            {
                foreach (var actor in _enemies.Registry.Alive)
                    if (actor.IsAlive)
                        Pierce(actor.Id);
                Step();
            }
            var rest = Accept();
            Assert.AreEqual((ArenaPhase.Rest, 27, ArenaPlan.CurrentRuntime),
                (rest.Phase, rest.Plan.Wave, rest.Plan.Runtime.Value));
            ArenaDiskTests.Save(store, rest);
            Assert.True(rest.Matches(store.LoadArena().Result.Value));
            var next = Admit();
            Assert.AreEqual(rest.Plan.Regular, next.Plan.Regular);
            if (current)
            {
                // A previously accepted G3-09 preview can still be read, but cannot
                // follow a movement-enabled wave or change identity on admission.
                string oldPreview = ArenaDiskTests.Encode(_catalog, rest)
                    .Replace(ArenaPlan.CurrentRuntime, ArenaPlan.RegularGrowthRuntime);
                File.WriteAllText(path, oldPreview);
                var earlier = new LocalJsonSaveStore(directory, _catalog).LoadArena().Result.Value;
                Assert.False(earlier.CanReplace(accepted));
                Assert.False(next.CanReplace(earlier));
                Assert.AreEqual(oldPreview, File.ReadAllText(path));
            }
            Until(() => State.ArenaReleased == 3);
            for (int i = 1; i <= 3; i++)
                CheckRegular(Member(i), next.Plan.Arrivals[i - 1].Elite ? 2.34f : 1.8f, 1.27f, 1.13f);
            _enemies.Haste(Member(1).Id, .25f, 3.5f);
            CheckSpeed(Member(1), 1.19f);
        }
        finally
        {
            _catalog = original;
            Directory.Delete(directory, true);
        }
    }
}
