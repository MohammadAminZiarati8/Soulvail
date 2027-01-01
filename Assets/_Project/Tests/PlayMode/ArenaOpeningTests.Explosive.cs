#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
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
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private static readonly string[] BlastLayouts = { "centre", "wall", "corner", "only", "stagger", "stay", "shield",
        "reverse", "inset", "native", "last", "unload", "defeat", "crowd" };

    [UnityTest, Timeout(180000)]
    public IEnumerator ExplosiveWalk([ValueSource(nameof(BlastLayouts))] string layout)
    {
        _hero = "ranger";
        _label = "blast-" + layout;
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        float volume = AudioListener.volume;
        try
        {
            Time.captureDeltaTime = .05f;
            var hero = new ContentId("character.ranger");
            _game = new ArenaJourney();
            yield return _game.Begin(hero);
            var checkpoint = File.ReadAllBytes(Live("run.json"));
            File.Copy("Docs/plan/Arena-G3/23/Pair.json", Live("arena.json"), true);
            var disk = new LocalJsonSaveStore(Application.persistentDataPath, Root().Resolve<ContentCatalog>());
            var opening = disk.LoadArena().Result.Value;
            var stamp = opening.Stamp;
            disk.SaveProfile(PlayerProfile.Default.WithUnlocked(new[] { hero }).WithArena(
                new ArenaProgress(stamp.Lineage, true, new[] { new ArenaBest(hero, opening.Totals.PreviousBest) },
                    stamp.AttemptId))).GetAwaiter().GetResult();
            _game = new ArenaJourney();
            yield return _game.Reopen(ObserveFloor);
            AudioListener.volume = 0;
            Assert.True(opening.Matches(Saved));
            Assert.AreEqual(392, Saved.Seed);
            var motor = Ui.Read<RunState, PlayerMotor>(State, "Motor", true);
            if (layout != "native")
                motor.Speed.Base = 3;
            var body = Player.GetComponent<CharacterController>();
            Assert.AreEqual(.495f, body.radius + body.skinWidth, .00001f);
            var pool = _game.Scope.Resolve<TelegraphRings>();
            var slots = Ui.Read<TelegraphRings, (int Ordinal, TelegraphRingView Ring)[]>(pool, "_blasts");
            var exits = Ui.Read<RunState, ArenaExits>(State, "DeathWarnings", true);
            var world = Ui.Read<RunTicker, WorldSnapshot>(_game.Ticker, "_snapshot");
            int bursts = 0;
            _game.Scope.Resolve<DomainEventHub>().Subscribe<ArenaExits.Cue>(e =>
            {
                if (e.Burst)
                    bursts++;
                if (e.Burst || e.Progress == 0)
                    Debug.Log($"G323 {layout} t={State.Time:R} #{e.Warning.Ordinal} centre={e.Warning.Centre} start={e.Warning.Start:F5} due={e.Warning.Impact:F5} burst={e.Burst} player={State.PlayerPosition} hp={State.PlayerHp}");
            });
            float normalRate = Ui.Combat.Weapon.FireRate.Base;
            Ui.Combat.Weapon.FireRate.Base = 0;
            Pause.Resume(PauseReason.Menu);
            yield return WaitFor(() => State.ArenaEnemyId(5) > 0, "two Blast rentals");
            var a = BodyAt(4);
            var b = BodyAt(5);
            _game.Run.MovementSkill();
            yield return WaitFor(() => !Ui.Combat.Charge.IsActive && !Ui.Combat.Charge.IsReady, "cooldown");
            var origin = layout switch
            {
                "wall" => new Vector3(17, 0, 0),
                "corner" => new Vector3(17, 0, 17),
                "inset" or "native" => new Vector3(17.49f, 0, 17.49f),
                _ => Vector3.zero
            };
            Player.Teleport(origin);
            bool crowd = layout == "crowd", stagger = layout == "stagger" || crowd, reverse = layout == "reverse";
            bool pair = stagger || reverse || layout is "corner" or "stay";
            bool stay = layout is "stay" or "shield";
            bool pictures = stagger || layout is "corner" or "wall" or "stay" or "reverse" or "last" or "inset" or "native";
            void Snap(string tag, bool both = false)
            {
                if (!pictures)
                    return;
                Ui.InScene<RunScope>().SendMessage("LateUpdate");
                Arrows.LateTick();
                Debug.Log($"G323 frame {_label}-{tag} t={State.Time:R} hp={State.PlayerHp} active={exits.Count} bursts={bursts}");
                ReadFloor(_label + "-" + tag, both);
            }
            if (stagger)
            {
                a.transform.position = new Vector3(-3, 0, 2);
                b.transform.position = new Vector3(3, 0, 2);
                BodyAt(1).transform.position = new Vector3(-5, 0, 4);
                BodyAt(2).transform.position = new Vector3(5, 0, 4);
                if (crowd)
                {
                    // Stress the production views with additional ordinary bodies,
                    // an actual hostile landing and one controlled pad cue.
                    for (int i = 0; i < 8; i++)
                    {
                        var pos = new Point(i % 4 * 2 - 3, 0, i < 4 ? -5 : 6);
                        var spec = new ContentId(i % 2 == 0 ? "enemy.frog" : "enemy.scorpion");
                        Assert.NotNull(Ui.Enemies.SpawnSummon(spec, pos));
                    }
                    var target = new Point(-3.6f, 0, -.5f);
                    var shots = Ui.Read<RunState, ProjectileSystem>(State, "Projectiles", true);
                    shots.Fire(new Projectile(new ContentId("enemy.pitcher"), BodyAt(1).Id,
                        target + Point.UnitZ * 7, target, 5, 1, 10, ShotSide.AtPlayer), State.Time);
                    _game.Scope.Resolve<DomainEventHub>().Publish(new ArenaWarning(40, new Point(4, 0, 2), .75f));
                }
                yield return null;
                Snap("alive", true);
            }
            Assert.AreEqual(ArenaCues.Glyph.Bomb, CueAt(a.Id).Style.Icon);
            Assert.AreEqual(ArenaCues.Glyph.Bomb, CueAt(b.Id).Style.Icon);
            if (layout == "last")
            {
                for (int i = 0; i < 900 && State.EnemiesLeft > 1; i++)
                {
                    ClearOthers(a.Id);
                    yield return null;
                }
                Assert.AreEqual(1, State.EnemiesLeft);
                Snap("alive");
                int previous = bursts;
                PierceLive(a.Id);
                Assert.AreEqual(1, exits.Count);
                Snap("opening");
                yield return null;
                Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
                Assert.Zero(exits.Count);
                Assert.Zero(Views.Cues.Count);
                Assert.True(slots.All(s => s.Ring == null));
                Snap("cancelled");
                yield return _game.Acknowledged();
                yield return WaitFor(() => State.ArenaWave == 27, "successor");
                yield return _game.Acknowledged();
                Assert.Zero(exits.Count);
                Assert.AreEqual(previous, bursts);
                Snap("next");
                yield break;
            }
            if (layout is "inset" or "native")
            {
                // A separated living body near an open corner. Let the actual
                // Ranger pick, fire and kill the already wounded Frog.
                b.transform.position = new Vector3(15.22f, 0, 15.22f);
                Assert.True(Ui.Enemies.Registry.TryGet(b.Id, out var victim));
                Ui.Enemies.ApplyHeroDamage(b.Id, victim.Health.Current - 1, State.Time, Ui.Combat);
                Ui.Combat.Weapon.FireRate.Base = normalRate;
                yield return WaitFor(() => exits.Count > 0, "automatic shot");
                var death = exits.Active[0];
                float before = State.PlayerHp;
                Debug.Log($"G323 {layout} player={State.PlayerPosition} centre={death.Centre} safety={exits.Protection} speed={motor.Speed.Value:R}");
                Assert.AreEqual(5, death.Ordinal);
                Assert.AreEqual(ArenaExits.Result.NoWalk, exits.Protection);
                Assert.False(Ui.Combat.Charge.IsReady);
                Snap("warning");
                for (int i = 1; i <= 30; i++)
                {
                    yield return null;
                    if (i == 7)
                        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.left });
                    if (i < 30)
                        Assert.AreEqual(before, State.PlayerHp);
                }
                Assert.Zero(exits.Count);
                Snap("impact");
                var separation = State.PlayerPosition - death.Centre;
                separation.Y = 0;
                Debug.Log($"G323 {layout} position={State.PlayerPosition} separation={separation.Length():R} loss={before - State.PlayerHp}");
                Assert.Less(separation.Length(), 2.995f);
                Assert.AreEqual(layout == "native" ? 0 : 12, before - State.PlayerHp);
                Assert.AreEqual(1, bursts);
                yield return _game.Acknowledged();
                yield break;
            }
            a.transform.position = origin;
            if (pair)
                b.transform.position = origin + (reverse ? Vector3.right * 4.5f :
                    stagger ? Vector3.forward * 1.8f : layout == "stay" ? Vector3.right * 1.35f : Vector3.zero);
            yield return null;
            var clear = world.ClearApproach;
            var builder = Ui.Read<RunTicker, SnapshotBuilder>(_game.Ticker, "_builder");
            var approach = typeof(SnapshotBuilder).GetField("_approach", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            if (layout == "only" || reverse)
            {
                world.ClearApproach = (p, q, r) => p.Z == q.Z && (reverse || p.X >= q.X) && clear(p, q, r);
                approach.SetValue(builder, world.ClearApproach);
            }
            var from = State.PlayerPosition;
            float hp = State.PlayerHp, start = State.Time;
            Assert.False(Ui.Combat.Charge.IsReady);
            Assert.False(Ui.Combat.Health.IsInvulnerable);
            if (layout == "shield")
                Ui.Combat.Health.GrantShield(5, this);
            int original = a.Id;
            PierceLive(original);
            if (pair && !reverse && !stagger)
                PierceLive(b.Id);
            Assert.AreEqual(4, exits.Active[0].Ordinal);
            var first = exits.Active[0];
            var ring = slots.Single(s => s.Ordinal == 4).Ring;
            Assert.AreEqual(2.5f, ring.Radius);
            Assert.Zero(ring.Fill);
            Assert.AreEqual(5, ring.transform.localScale.x);
            var anchor = ring.transform.position;
            Snap("death");
            if (layout == "stay")
            {
                Assert.True(Ui.Enemies.Despawn(original));
                var fresh = Ui.Enemies.SpawnSummon(new ContentId("enemy.scorpion"), new Point(-5, 0, 4));
                Assert.True(a.IsBound);
                Assert.AreEqual(fresh.Id, a.Id);
                Assert.AreNotEqual(original, a.Id);
                Assert.False(Views.Cues.Present(a.Id, new ArenaCues.Style(ArenaCues.Glyph.Bomb)));
                Assert.AreEqual(first, exits.Active[0]);
                Snap("reuse");
            }
            if (layout is "unload" or "defeat")
            {
                if (layout == "defeat")
                {
                    Ui.Combat.ApplyDamage(10000, State.Time);
                    yield return null;
                    Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
                    Assert.Zero(exits.Count);
                    Assert.False(ring.IsLive);
                }
                yield return _game.Acknowledged();
                yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "exit with pending warning");
                Assert.Zero(exits.Count);
                Assert.Zero(pool.Count);
                Assert.Zero(bursts);
                yield break;
            }
            if (layout == "centre")
            {
                yield return FreezeExit();
                Assert.AreEqual(start, State.Time);
                Assert.Zero(ring.Fill);
            }
            EnemyAgent shooter = null;
            Point secondCentre = default;
            for (int step = 1; step <= (stagger ? 35 : reverse ? 45 : 30); step++)
            {
                yield return null;
                Assert.AreEqual(.05f * step, State.Time - start, .002f, $"t{step}");
                Assert.False(Ui.Combat.Charge.IsActive);
                Assert.AreEqual(52, pool.PooledCount + pool.Count);
                if (step < 30)
                {
                    Assert.AreEqual(hp, State.PlayerHp);
                    Assert.AreEqual(anchor, ring.transform.position);
                    Assert.AreEqual(step / 30f, ring.Fill, .00001f);
                }
                if (step == 1 && layout == "only")
                {
                    Assert.Null(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), Point.UnitX * 2));
                    shooter = Ui.Enemies.SpawnSummon(new ContentId("enemy.pitcher"), Point.UnitX * 10);
                    Assert.NotNull(shooter);
                }
                if (stagger && step == 5 || reverse && step == 15)
                {
                    PierceLive(b.Id);
                    Assert.AreEqual(2, exits.Count);
                    Assert.AreEqual(first, exits.Active[0]);
                    secondCentre = exits.Active[1].Centre;
                    Snap("second");
                }
                if (step == 2 || step == 6 && stagger || step == 16 && reverse)
                {
                    Debug.Log($"G323 {layout} protection={exits.Protection} speed={motor.Speed.Value:R} from={from} turn={exits.Walk.Turn} end={exits.Walk.End}");
                    Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                    if (reverse && step == 16)
                    {
                        Assert.AreEqual(0, exits.Walk.End.Z);
                        Assert.Less(exits.Walk.End.X, exits.Walk.Turn.X);
                    }
                }
                if (step == 7 && !stay)
                {
                    var dir = Point.Normalize(exits.Walk.End - new Point(from.X, 0, from.Z));
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = new Vector2(dir.X, dir.Z) });
                }
                if (reverse && step == 27)
                    InputSystem.QueueStateEvent(_pad, new GamepadState());
                if (reverse && step == 30)
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.left });
                if (stagger && step is 6 or 16 or 29 or 31 or 34)
                {
                    float fill = ring.Fill;
                    if (step == 16)
                    {
                        Ui.OpenPause();
                        yield return null;
                        Snap("paused");
                        Ui.Resume();
                    }
                    else
                        yield return HoldExit(exits);
                    Assert.AreEqual(fill, ring.Fill);
                    Snap("resume" + step);
                }
                if (step is 8 or 15 or 22 or 29 or 30 or 35 or 45)
                    Snap("step" + step, stagger && step is 15 or 30);
                if (crowd && step == 15)
                {
                    Debug.Log($"G323 crowd bodies={Views.Count} rings={pool.Count}");
                    _game.Scope.Resolve<DomainEventHub>().Publish(new ArenaWarning(40, default, -1));
                }
                if (step is 7 or 8 or 15 or 22 or 29 or 30 or 35 or 45)
                    Debug.Log($"G323 {layout} step={step} position={State.PlayerPosition} hp={State.PlayerHp} bursts={bursts}");
                if (step == 30 && !stay)
                    Assert.Greater(Point.Distance(new Point(State.PlayerPosition.X, 0, State.PlayerPosition.Z),
                        new Point(first.Centre.X, 0, first.Centre.Z)), 2.995f);
                if ((stagger && step == 35) || (reverse && step == 45))
                {
                    var delta = State.PlayerPosition - secondCentre;
                    delta.Y = 0;
                    Assert.Greater(delta.Length(), 2.995f);
                }
                if (shooter != null && step < 10)
                    Assert.AreNotEqual(SpitterState.Aim, ((SpitterBehaviour)shooter.Behaviour).State);
            }
            world.ClearApproach = clear;
            if (layout == "only" || reverse)
                approach.SetValue(builder, clear);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            Assert.Zero(exits.Count);
            Assert.AreEqual(pair ? 2 : 1, bursts);
            Assert.AreEqual(stay ? layout == "shield" ? 7 : 12 : 0, hp - State.PlayerHp);
            Assert.True(slots.All(s => s.Ring == null));
            if (shooter != null)
                yield return WaitFor(() => ((SpitterBehaviour)shooter.Behaviour).State == SpitterState.Aim, "resume aim");
            for (int i = 0; i < 9; i++)
                yield return null;
            Snap("clean");
            yield return _game.Acknowledged();
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "exit Blast");
            Assert.Zero(pool.Count);
            CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }
}
#endif
