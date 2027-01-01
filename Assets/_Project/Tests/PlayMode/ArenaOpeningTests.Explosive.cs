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
        "reverse", "inset", "native", "native30", "native60", "paced", "angle30", "angle60",
        "last", "unload", "defeat", "crowd",
        "perimeter", "chase-frog", "chase-scorpion", "chase-inset", "chase-cap", "chase-north", "windup",
        "moving", "partial", "native-turn", "landing", "moving-pair", "lunge", "chase-wait",
        "lunge-pair", "lunge-stagger", "lunge30", "lunge60", "lunge120", "leap", "flight", "dash", "wall-turn", "wall-native", "targeted",
        "target30", "target60", "target120", "target-mix", "target-cross", "target-pair", "target-air", "target-late",
        "target-body", "target-crowd", "target-crowd-mirror", "target-crowd30", "target-crowd-full",
        "target-crowd-volley", "target-crowd-flight", "target-crowd-stagger", "target-crowd-pair",
        "target-crowd-angle", "target-crowd-offset", "target-shove", "target-shove-block", "target-shove-air",
        "slide", "slide-native", "slide-corner", "slide-late", "slide-rest", "slide-tangent", "slide-pair", "slide-full",
        "fan-hero", "fan-decoy", "saved-cross", "saved-full", "saved-late", "margin20", "margin30", "margin60", "margin120", "margin-mix" };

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
            bool saved = layout.StartsWith("saved-", System.StringComparison.Ordinal);
            const string pairFile = "Docs/plan/Arena-G3/23/Pair.json";
            if (saved)
            {
                var json = File.ReadAllText(pairFile).Replace("\"radiusMetres\":2.5",
                    layout == "saved-late" ? "\"radiusMetres\":2.77" : "\"radiusMetres\":2.8");
                if (layout == "saved-late")
                    json = json.Replace("\"elapsed\":320.15,", "\"elapsed\":65536,")
                        .Replace("\"elapsedSeconds\":320.15000477060676", "\"elapsedSeconds\":65536")
                        .Replace("\"simulatedTime\":320.145355", "\"simulatedTime\":65536");
                File.WriteAllText(Live("arena.json"), json);
            }
            else
                File.Copy(pairFile, Live("arena.json"), true);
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
            bool inset = layout is "inset" or "native" or "native30" or "native60" or "paced" or "angle30" or "angle60";
            if (layout == "perimeter" || layout.StartsWith("chase-", System.StringComparison.Ordinal))
            {
                Pause.Resume(PauseReason.Menu);
                Assert.AreEqual(3.2f, motor.Speed.Value);
                if (layout == "perimeter")
                    yield return BlastPerimeter(motor);
                else
                    yield return BlastChase(layout, motor);
                yield return _game.Acknowledged();
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
                yield break;
            }
            if (layout is not ("windup" or "native-turn" or "wall-native" or "slide-native") && (!inset || layout == "inset"))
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
                _ when inset => new Vector3(17.49f, 0, 17.49f),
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
            bool lunge = layout.StartsWith("lunge", System.StringComparison.Ordinal);
            bool directed = layout.StartsWith("target", System.StringComparison.Ordinal) && layout != "targeted";
            bool slide = layout.StartsWith("slide", System.StringComparison.Ordinal);
            bool margin = layout.StartsWith("margin", System.StringComparison.Ordinal);
            bool fan = layout is "fan-hero" or "fan-decoy";
            if (directed || slide || margin || fan || saved || lunge || layout is "windup" or "moving" or "partial" or "native-turn" or "landing" or "moving-pair" or
                "leap" or "flight" or "dash" or "wall-turn" or "wall-native" or "targeted")
            {
                if (fan)
                    yield return BlastFan(exits, layout == "fan-decoy");
                else if (saved)
                    yield return BlastSaved(layout, exits, world);
                else if (directed || margin)
                    yield return BlastTiming(layout, exits, world, motor, directed);
                else if (slide)
                    yield return BlastSlide(layout, exits, motor);
                else if (lunge)
                    yield return BlastLunge(layout, exits);
                else if (layout is "leap" or "flight" or "dash" or "targeted")
                    yield return BlastPassage(layout, exits);
                else if (layout is "wall-turn" or "wall-native")
                    yield return BlastWallTurn(layout, exits, motor);
                else if (layout == "windup")
                    yield return BlastWindup(exits);
                else
                    yield return BlastResponse(layout, exits, motor);
                bool twoBursts = layout is "moving-pair" or "lunge-pair" or "lunge-stagger" or "target-pair" or "target-air" or
                    "target-late" or "target-crowd-pair" or "target-crowd-stagger" or "slide-pair" or "slide-full";
                Assert.AreEqual(twoBursts ? 2 : 1, bursts);
                Assert.True(slots.All(s => s.Ring == null));
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
                yield return _game.Acknowledged();
                yield break;
            }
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
            if (inset)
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
                Assert.AreEqual(15.99208f, death.Centre.X, .001f);
                Assert.AreEqual(15.96641f, death.Centre.Z, .001f);
                int rate = layout switch { "native30" or "angle30" => 30, "native60" or "angle60" => 60, _ => 20 };
                var stick = layout switch
                {
                    "paced" => Vector2.left * (3f / 3.2f),
                    "angle30" => new Vector2(-1, .004f).normalized,
                    "angle60" => new Vector2(-1, .015f).normalized,
                    _ => Vector2.left
                };
                int frames = rate * 3 / 2;
                Time.captureDeltaTime = 1f / rate;
                for (int i = 1; i <= frames; i++)
                {
                    yield return null;
                    Assert.AreEqual(1f / rate, world.Dt, .00001f);
                    if (i == rate * 2 / 5 - 1)
                        BlastStick(stick);
                    if (i < frames)
                        Assert.AreEqual(before, State.PlayerHp);
                }
                Assert.Zero(exits.Count);
                Snap("impact");
                var separation = State.PlayerPosition - death.Centre;
                separation.Y = 0;
                Debug.Log($"G323 {layout} position={State.PlayerPosition} separation={separation.Length():R} loss={before - State.PlayerHp}");
                Assert.Less(separation.Length(), 2.995f);
                Assert.AreEqual(layout is "inset" or "paced" ? 3f : 3.2f, motor.Velocity.Length(), .0001f);
                // A partial throw caps the target but still accelerates at native speed / .06.
                float travel = 0;
                for (int tick = 1; tick <= frames - rate * 2 / 5; tick++)
                    travel += motor.Speed.Value * Mathf.Min(stick.magnitude, tick / (rate * .06f)) / rate;
                Assert.AreEqual(17.49f - travel, State.PlayerPosition.X, .001f);
                Assert.AreEqual(17.49f + travel * stick.normalized.y, State.PlayerPosition.Z, .001f);
                Assert.AreEqual(layout is "native" or "angle30" or "angle60" ? 0 : 12, before - State.PlayerHp);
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
                Assert.False(a.GetComponent<CharacterController>().enabled);
                Assert.True(Ui.Enemies.Despawn(original));
                var fresh = Ui.Enemies.SpawnSummon(new ContentId("enemy.scorpion"), new Point(-5, 0, 4));
                Assert.True(a.IsBound);
                Assert.AreEqual(fresh.Id, a.Id);
                Assert.True(a.GetComponent<CharacterController>().enabled);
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
                    Debug.Log($"G323 {layout} protection={exits.Protection} speed={motor.Speed.Value:R} from={from} turn={exits.Walk.Turn} end={exits.Walk.End} trials={exits.Candidates}");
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

    // Send ordinary stick input, including a partial throw after the Input System dead zone.
    private void BlastStick(Vector2 input)
    {
        var settings = InputSystem.settings;
        if (input.sqrMagnitude is > 0 and < 1)
            input = input.normalized * Mathf.Lerp(settings.defaultDeadzoneMin, settings.defaultDeadzoneMax, input.magnitude);
        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = input });
    }

    private IEnumerator BlastPerimeter(PlayerMotor motor)
    {
        var world = Ui.Read<RunTicker, WorldSnapshot>(_game.Ticker, "_snapshot");
        var body = Player.GetComponent<CharacterController>();
        Assert.AreEqual(.45f, body.radius, .00001f);
        Assert.AreEqual(.045f, body.skinWidth, .00001f);
        yield return null;
        foreach (int i in new[] { 1, 0, -1 })
            foreach (int j in new[] { 1, 0, -1 })
            {
                if (i == 0 && j == 0)
                    continue;
                var axis = new Vector3(i, 0, j);
                var direction = new Vector2(i, j).normalized;
                Player.Teleport(axis * 16.9f);
                BlastStick(direction);
                for (int k = 1; k <= 10; k++)
                {
                    yield return null;
                    if (k == 1)
                        Assert.AreEqual(3.2f * .05f / .06f, motor.Velocity.Length(), .0001f);
                }
                Assert.IsTrue(body.isGrounded);
                Assert.IsTrue((body.collisionFlags & CollisionFlags.Sides) != 0);
                var stop = State.PlayerPosition;
                float limit = i == 0 || j == 0 ? 17.505f : 17.51818f;
                Assert.AreEqual(limit * i, stop.X, .001f);
                Assert.AreEqual(limit * j, stop.Z, .001f);
                if (i == 0 || j == 0)
                {
                    var origin = axis * 17 + Vector3.up * .5f + Vector3.Cross(axis, Vector3.up);
                    Assert.True(Physics.Raycast(origin, axis, out var wall, 2));
                    Assert.AreEqual(1, wall.distance, .001f, wall.collider.name);
                    Debug.Log($"G323 barrier {wall.collider.name} face={wall.point:F5}");
                }
                BlastStick(Vector2.zero);
                yield return null;
                Assert.AreEqual(1.2f, motor.Velocity.Length(), .0001f);
                yield return null;
                Assert.Zero(motor.Velocity.Length());
                Assert.Less(Point.Distance(stop, State.PlayerPosition), .001f);
                Debug.Log($"G323 stop {i},{j} contact={stop} rest={State.PlayerPosition}");
                foreach (float x in new[] { 17.49f, 17.505f, 17.506f, 17.6f })
                {
                    Point p = new(i * x, 0, j * x);
                    Assert.True(UnityEngine.AI.NavMesh.SamplePosition(axis * x, out var hit, .12f, UnityEngine.AI.NavMesh.AllAreas));
                    Assert.AreEqual(p.X, hit.position.x, .001f);
                    Assert.AreEqual(p.Z, hit.position.z, .001f);
                    Assert.AreEqual(x <= 17.505f, world.ClearApproach(p, Point.Zero, .495f), p.ToString());
                }
            }
    }

    // From the frozen opening all the way to impact. No teleport, stat change,
    // wound, target selection, forced release or direct damage in these chases.
    private IEnumerator BlastChase(string layout, PlayerMotor motor)
    {
        int ordinal = layout == "chase-frog" ? 5 : 4;
        bool south = layout is "chase-inset" or "chase-cap" or "chase-north";
        int sign = south ? -1 : 1;
        var exits = Ui.Read<RunState, ArenaExits>(State, "DeathWarnings", true);
        var hub = _game.Scope.Resolve<DomainEventHub>();
        int shots = 0, bursts = 0;
        float hpAtBurst = 0;
        hub.Subscribe<ProjectileFired>(shot => { if (shot.SourceId == 0 && shot.ShotOrigin == ShotOrigin.Ranger) shots++; });
        hub.Subscribe<PlayerDamaged>(hit =>
        {
            if (exits.Count != 0 || bursts != 0)
                Debug.Log($"G323 {layout} #{ordinal} t={State.Time:R} loss={hit.ToHp} blocked={hit.Blocked}");
        });
        hub.Subscribe<ArenaExits.Cue>(cue =>
        {
            if (cue.Burst && cue.Warning.Ordinal == ordinal)
            {
                bursts++;
                hpAtBurst = State.PlayerHp;
            }
        });
        Assert.AreEqual(0, State.PlayerPosition.X);
        Assert.AreEqual(-6, State.PlayerPosition.Z);
        // Release to shoot while standing, resume the approach, then trim the
        // final centimetres with one small stick throw after braking.
        BlastStick(new Vector2(1, south ? -.55f : 1).normalized);
        for (int step = 1; step <= 320; step++)
        {
            yield return null;
            if (ordinal == 4 && step == (south ? 60 : 100))
                BlastStick(Vector2.zero);
            if (ordinal == 4 && step == (south ? 113 : 143))
                BlastStick(new Vector2(1, south ? -.76f : 1).normalized);
            if (State.PlayerPosition.X >= 17.4f && sign * State.PlayerPosition.Z >= 17.4f)
                break;
        }
        if (south)
            for (int k = 0; k < 4; k++)
                yield return null;
        BlastStick(Vector2.zero);
        for (int k = 0; k < 3; k++)
            yield return null;
        var stop = State.PlayerPosition;
        BlastStick(new Vector2(17.49f - stop.X, sign * 17.49f - stop.Z) / (.05f * motor.Speed.Value));
        yield return null;
        BlastStick(Vector2.zero);
        yield return WaitFor(() => exits.Count > 0, "automatic lethal in the corner");
        var death = exits.Active[0];
        var from = State.PlayerPosition;
        Debug.Log($"G323 {layout} #{ordinal} t={death.Start:F5} P={from} C={death.Centre} hp={State.PlayerHp} shots={shots} result={exits.Protection} trials={exits.Candidates}");
        Assert.AreEqual(ordinal, death.Ordinal);
        Assert.AreEqual(17.49f, from.X, .001f);
        Assert.AreEqual(sign * 17.49f, from.Z, .001f);
        Assert.Zero(motor.Velocity.Length());
        Assert.GreaterOrEqual(shots, 4);
        Assert.AreEqual(ArenaExits.Result.NoWalk, exits.Protection);
        // A flank and at most two tangent boundaries per nearby body
        // supplement the original 33 trials on a crowded floor.
        Assert.That(exits.Candidates, Is.InRange(33, 34 + 2 * ArenaRules.BodyLimit));
        bool pocket = layout is "chase-scorpion" or "chase-wait";
        if (pocket)
        {
            Assert.AreEqual(40, exits.Candidates);
            Assert.AreEqual(14.35, death.Start, .0001);
            Assert.AreEqual(17.15388f, death.Centre.X, .001f);
            Assert.AreEqual(16.04845f, death.Centre.Z, .001f);
            var weapon = Ui.Combat.Weapon;
            float next = Ui.Read<Weapon, float>(weapon, "_nextSwingAt") - State.Time;
            Assert.Greater(next, .55f);
            Assert.Greater(weapon.DrawSeconds, .27f);
            // At 20 Hz the first possible new draw begins on step 12.
            // Even an undisturbed draw cannot loose before step 18.
            Assert.GreaterOrEqual(Mathf.CeilToInt(next / .05f) + Mathf.CeilToInt(weapon.DrawSeconds / .05f), 18);
            float west = .8f + 3 * (1.5f - .9f);
            float dx = from.X - death.Centre.X, dz = from.Z - death.Centre.Z;
            // Relax even the circular path-length constraint to a box.
            Assert.Less(new Vector2(Mathf.Max(west - dx, dx + .015f),
                Mathf.Max(3.3f - dz, dz + .015f)).magnitude, 2.995f);
            Assert.AreEqual(4, shots);
            Debug.Log($"G323 pocket ready={next} draw={weapon.DrawSeconds} interval={weapon.SwingSeconds} damage={weapon.Damage.Value} shots={shots}");
            Assert.Zero(Ui.Read<RunState, ProjectileSystem>(State, "Projectiles", true).InFlightCount);
            CheckPocket(from, 0);
        }
        Assert.AreEqual(1.5, death.Impact - death.Start, .00001);
        if (south)
        {
            Assert.AreEqual(4, shots);
            Assert.AreEqual(15.90373f, death.Centre.X, .001f);
            Assert.AreEqual(-15.94772f, death.Centre.Z, .001f);
            Assert.AreEqual(10.15, death.Start, .0001);
        }
        if (ordinal == 5 || south)
        {
            // Even instant acceleration at 3 m/s fails. Bound the outer corner
            // and both arc ends, relaxing the wall by two skins for the SE case.
            float x = from.X - death.Centre.X, z = sign * (from.Z - death.Centre.Z);
            Assert.Greater(Mathf.Min(x, z), .1f);
            float h = (south ? 17.595f : 17.505f) - Mathf.Min(from.X, sign * from.Z);
            float required = death.Radius + (south ? 0 : .495f);
            Assert.Less(new Vector2(x + h, z + h).magnitude, required);
            Assert.Less(new Vector2(x - 3.3f, z + h).magnitude, required);
            Assert.Less(new Vector2(x + h, z - 3.3f).magnitude, required);
        }
        var escape = layout switch
        {
            "chase-cap" => Vector2.up * (3f / 3.2f),
            "chase-north" => Vector2.up,
            _ => Vector2.left
        };
        for (int k = 1; k <= 30; k++)
        {
            yield return null;
            if (k == (layout == "chase-wait" ? 17 : 7))
                BlastStick(escape);
            if (pocket && k <= 18)
            {
                CheckPocket(from, k);
                if (k == 12 && layout == "chase-scorpion")
                    ReadFloor("blast-pocket");
                if (k == 18)
                    Debug.Log($"G323 {layout} pocket +.90 player={State.PlayerPosition} shots={shots}");
            }
            if (ordinal == 4 && escape == Vector2.left && k == 29)
                ReadFloor("blast-" + layout);
            if (k < 30)
                Assert.Zero(bursts);
        }
        var delta = State.PlayerPosition - death.Centre;
        delta.Y = 0;
        Debug.Log($"G323 {layout} #{ordinal} impact={State.PlayerPosition} distance={delta.Length():R} hp={hpAtBurst}->{State.PlayerHp}");
        Assert.AreEqual(1, bursts);
        Assert.AreEqual(layout == "chase-cap" ? 3f : 3.2f, motor.Velocity.Length(), .0001f);
        Assert.Less(delta.Length(), 2.995f);
        if (layout == "chase-north")
            Assert.Greater(delta.Length(), 2.5f);
        else
            Assert.Less(delta.Length(), 2.5f);
        Assert.AreEqual(ordinal == 5 || layout == "chase-north" ? 0 : 12, hpAtBurst - State.PlayerHp);
    }

    private void CheckPocket(Point player, int step)
    {
        // A cut at x=-.8 relative to P. Even instant 3 m/s travel cannot
        // go below z=-1.5 by +.90. No assumption about either body later.
        float bottom = .015f;
        foreach (int ordinal in new[] { 14, 7 })
        {
            Assert.True(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(ordinal), out var actor));
            Assert.True(actor.IsAlive);
            var offset = actor.Position - player;
            float radius = .495f + actor.Spec.BodyRadius * 1.1f;
            float dx = -.8f - offset.X;
            float half = Mathf.Sqrt(radius * radius - dx * dx);
            Assert.Greater(offset.Z + half, bottom);
            bottom = offset.Z - half;
            var chaser = (ChaserBehaviour)actor.Behaviour;
            Assert.False(actor.CrowdControl.IsStunned || actor.CrowdControl.IsRooted);
            Assert.Zero(Ui.Read<EnemyAgent, float>(actor, "RemainingShove", true));
            if (step is 0 or 1 or 8 or 18)
                Debug.Log($"G323 pocket step={step} #{ordinal} offset={offset} hp={actor.Health.Current} {chaser.State} timer={actor.Blackboard.StateTimer} bottom={bottom}");
        }
        Assert.Less(bottom, -1.5f);
    }

    // Real release order, three-lob spread and lead. The same turn with
    // a lure must retain the actual fixed landing points.
    private IEnumerator BlastFan(ArenaExits exits, bool decoy)
    {
        var hub = _game.Scope.Resolve<DomainEventHub>();
        var fired = new System.Collections.Generic.List<ProjectileFired>();
        int impacts = 0, contacts = 0;
        var victim = BodyAt(4);
        victim.transform.position = Vector3.left * 10;
        if (decoy)
            Ui.Read<RunState, LureSystem>(State, "Lures", true).Drop(.5f * Point.UnitX, State.Time, 3);
        var fan = Ui.Enemies.SpawnSummon(new ContentId("enemy.thorn_pitcher"), new Point(10.6f, 0, 0));
        var lead = Ui.Enemies.SpawnSummon(new ContentId("enemy.jackal"), new Point(10, 0, -3));
        hub.Subscribe<ProjectileFired>(shot =>
        {
            if (shot.SourceId == fan.Id || shot.SourceId == lead.Id)
                fired.Add(shot);
        });
        hub.Subscribe<ProjectileImpacted>(shot =>
        {
            if (fired.Any(f => f.Id == shot.Id))
            {
                impacts++;
                if (shot.Hit)
                    contacts++;
            }
        });
        yield return WaitFor(() => fan.Behaviour is SpitterBehaviour { State: SpitterState.Aim } &&
            lead.Behaviour is SpitterBehaviour { State: SpitterState.Aim }, "locked fan");
        float aim = State.Time;
        Assert.True(Ui.Enemies.Stun(fan.Id, .15f));
        Assert.True(Ui.Enemies.Stun(lead.Id, .15f));
        yield return WaitFor(() => fan.Blackboard.StateTimer >= .49f, "delayed release");
        victim.transform.position = new Vector3(2.8f, 0, 0);
        BlastStick(Vector2.right);
        yield return WaitFor(() => fired.Count == 4, "fan and lead");
        float delay = State.Time - aim;
        var centre = fired.First(s => s.SourceId == fan.Id);
        var target = fired.Single(s => s.SourceId == lead.Id);
        Debug.Log($"G323 fan decoy={decoy} delay={delay:R} centre={centre.Target} lead={target.Target} player={State.PlayerPosition} flight={centre.FlightTime:R},{target.FlightTime:R}");
        Assert.Greater(delay, .75f);
        Assert.AreEqual(decoy ? .5f : State.PlayerPosition.X, centre.Target.X, .001f);
        Assert.AreEqual(decoy ? 0 : 3, target.Target.X - centre.Target.X, .001f);
        var hp = State.PlayerHp;
        PierceLive(victim.Id);
        var death = exits.Active[0];
        Vector2 direction = default;
        for (int tick = 1; tick <= 37; tick++)
        {
            Time.captureDeltaTime = tick == 30 ? .049f : .05f;
            if (tick == 9)
                BlastStick(direction == Vector2.left ? direction : Vector2.zero);
            if (tick == 11)
                BlastStick(direction);
            yield return null;
            if (tick is 1 or 15 or 27 or 31)
                Debug.Log($"G323 fan tick={tick} pose={State.PlayerPosition} death={death.Centre} plan={exits.Walk.End} safety={exits.Protection} impacts={impacts} hits={contacts}");
            if (tick == 1)
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                var exit = exits.Walk.End - exits.Walk.At(death.Impact - .1);
                direction = new Vector2(exit.X, exit.Z).normalized;
                Assert.Greater(direction.sqrMagnitude, .99f);
            }
            if (tick < 31)
            {
                Assert.True(exits.Blocks(State.PlayerPosition, 0), $"guard at {tick}");
                Assert.AreEqual(death, exits.Active[0]);
            }
            if (tick == 9)
                ReadFloor("blast-fan-" + decoy);
            if (tick == 31)
            {
                Assert.Zero(exits.Count);
                var delta = death.Centre - State.PlayerPosition;
                delta.Y = 0;
                Assert.Greater(delta.Length(), 2.995f);
            }
        }
        Assert.AreEqual(4, impacts);
        Assert.Zero(contacts);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastSaved(string layout, ArenaExits exits, WorldSnapshot world)
    {
        bool crossing = layout == "saved-cross";
        var victim = BodyAt(4);
        victim.transform.position = Player.transform.position;
        yield return null;
        PierceLive(victim.Id);
        var death = exits.Active[0];
        Assert.AreEqual(layout == "saved-late" ? 2.77f : 2.8f, death.Radius);
        if (layout == "saved-late")
            Assert.Greater(State.Time, 65536);
        double elapsed = 0;
        for (int i = 1; i <= 32; i++)
        {
            Time.captureDeltaTime = i == 8 && crossing ? .035f : i == 30 ? .049f : i == 31 && crossing ? .014f : .05f;
            if (i == 9)
                BlastStick(Vector2.right);
            yield return null;
            elapsed += world.Dt;
            if (i is 1 or 8 or 9 or 30 or 31)
                Debug.Log($"G323 {layout} tick={i} t={elapsed:F6} dt={world.Dt} ingested={State.PlayerPosition.X:R} flushed={Player.transform.position.x:R} safety={exits.Protection} guarded={exits.Blocks(Point.UnitX * 2, .2f)}");
            if (i < 30)
            {
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                Assert.True(exits.Blocks(Point.UnitX * 2, .2f));
                Assert.AreEqual(death, exits.Active[0]);
            }
            if (i == 8)
                yield return HoldExit(exits);
            if (exits.Count != 0)
                continue;
            float gap = State.PlayerPosition.X - death.Centre.X;
            Debug.Log($"G323 {layout} ingested at payment={gap:R}");
            Assert.AreEqual(crossing ? 3.314 : 3.272, gap, .001);
            Assert.AreEqual(crossing ? 32 : 31, i);
            Assert.AreEqual(layout != "saved-full", gap > death.Radius + .495f);
            break;
        }
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastTiming(string layout, ArenaExits exits, WorldSnapshot world, PlayerMotor motor, bool leap)
    {
        int second = layout switch { "target-pair" or "target-crowd-pair" or "target-crowd-stagger" => 5, "target-air" => 15, "target-late" => 20, _ => 0 };
        float dt = layout switch
        {
            "target30" or "target-crowd30" or "margin30" => 1f / 30,
            "target60" or "margin60" => 1f / 60,
            "target120" or "margin120" => 1f / 120,
            _ => .05f
        };
        bool mixed = layout is "target-mix" or "margin-mix";
        bool crowd = layout.StartsWith("target-crowd", System.StringComparison.Ordinal);
        bool fullResponse = layout is "target-crowd-full" or "target-crowd-flight" or "target-crowd-stagger";
        bool shove = layout.StartsWith("target-shove", System.StringComparison.Ordinal);
        float side = layout == "target-crowd-mirror" ? -1 : 1;
        var axis = layout == "target-crowd-angle" ? new Point(.8f, 0, .6f) : Point.UnitX;
        var direction = new Point(-axis.Z, 0, axis.X) * side;
        var centre = -3 * Point.UnitX;
        float Next(int tick) => mixed ? (tick % 4) switch { 0 => .011f, 1 => .05f, 2 => .017f, _ => .033f } : dt;
        var a = BodyAt(4);
        var b = BodyAt(5);
        EnemyAgent actor = null, other = null, blocker = null;
        Player.Teleport(new Vector3(-3, 0, 0));
        a.transform.position = Vector3.forward * 9;
        if (leap)
        {
            actor = Ui.Enemies.SpawnSummon(new ContentId("enemy.bullfrog"), centre - 7.5f * axis);
            if (layout == "target-cross" || crowd)
                other = Ui.Enemies.SpawnSummon(new ContentId("enemy.bullfrog"), centre + 7.5f * axis);
            yield return WaitFor(() => ((ChaserBehaviour)actor.Behaviour).State == ChaserState.Crouch, "locked leap");
            if (layout == "target-body")
                blocker = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), -6 * Point.UnitX);
            if (crowd)
                blocker = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), centre - 3 * axis + .5f * direction);
            if (layout == "target-crowd-offset")
                Player.Teleport(new Vector3(-3, 0, .15f));
            if (shove)
            {
                Assert.True(Views.TryGet(actor.Id, out var view));
                if (layout == "target-shove-block")
                    blocker = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), actor.Position - Point.UnitX * 1.25f);
                if (layout == "target-shove-air")
                    for (int i = 0; i < 10; i++)
                        yield return null;
                view.Knockback(Vector2.left, 1);
            }
            if (other != null)
                Assert.AreEqual(ChaserState.Crouch, ((ChaserBehaviour)other.Behaviour).State);
            if (layout == "target-crowd-flight")
            {
                yield return WaitFor(() => actor.Behaviour is ChaserBehaviour { State: ChaserState.Air },
                    "crossing already in flight");
                Player.Teleport(new Vector3(-3, 0, 1.75f));
            }
        }
        else
            motor.Speed.Base = 2.8f;
        a.transform.position = Player.transform.position;
        if (second > 0)
            b.transform.position = a.transform.position + (crowd ? Vector3.back : Vector3.forward) * 2;
        yield return null;
        float hp = State.PlayerHp;
        if (layout == "target-crowd-volley")
        {
            var shots = Ui.Read<RunState, ProjectileSystem>(State, "Projectiles", true);
            foreach (float flight in new[] { .95f, 1.15f })
                shots.Fire(new Projectile(new ContentId("enemy.pitcher"), BodyAt(1).Id,
                    centre + Point.UnitZ * 7, centre, 7 / flight, 1.4f, 1, ShotSide.AtPlayer), State.Time);
        }
        PierceLive(a.Id);
        var first = exits.Active[0];
        var guard = first.Centre + (other == null ? Point.UnitX : direction) * 2;
        ArenaExits.Warning later = default;
        double elapsed = 0;
        bool airborne = false, landed = false, moving = false;
        int tick = 0;
        while (exits.Count != 0 && tick < 360)
        {
            Time.captureDeltaTime = Next(tick);
            if (!moving && elapsed + (fullResponse ? 0 : Next(tick)) >= .399999)
            {
                BlastStick(other == null ? Vector2.right : new Vector2(direction.X, direction.Z));
                moving = true;
            }
            tick++;
            yield return null;
            elapsed += world.Dt;
            if (tick == 1)
            {
                Debug.Log($"G323 {layout} plan={exits.Walk.End} start={State.PlayerPosition} safety={exits.Protection} trials={exits.Candidates}");
                if (crowd || shove)
                {
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, exits.Protection);
                    Assert.False(State.CanShove(actor.Id, actor.Position, 2));
                    Assert.IsNull(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), guard));
                    if (crowd)
                    {
                        Assert.False(State.CanShove(other.Id, other.Position, 2));
                        Assert.False(State.CanShove(blocker.Id, blocker.Position, .1f));
                    }
                    Debug.Log($"G323 {layout} guarded={exits.Blocks(guard, .2f)}");
                }
                else if (layout == "target-body")
                {
                    Assert.NotNull(blocker);
                    Debug.Log($"G323 body start={blocker.Position} guarded={exits.Blocks(-Point.UnitX, .2f)}");
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, exits.Protection);
                    Assert.True(exits.Blocks(-Point.UnitX, .2f));
                }
                else if (other != null)
                {
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, exits.Protection);
                    Assert.True(exits.Blocks(first.Centre + Point.UnitZ * 2, .2f));
                    Assert.False(State.CanShove(actor.Id, actor.Position, 2));
                    Assert.False(State.CanShove(other.Id, other.Position, 2));
                }
                else
                {
                    Assert.AreEqual(leap ? ArenaExits.Result.LandingUncertain : ArenaExits.Result.TimingUncertain, exits.Protection);
                    Assert.True(exits.Blocks(-Point.UnitX, .2f));
                }
                if (layout == "margin60")
                    yield return HoldExit(exits);
            }
            if ((crowd || shove) && tick is 4 or 8 or 16 or 20)
            {
                Debug.Log($"G323 {layout} tick={tick} actor={actor.Position} P={State.PlayerPosition} safety={exits.Protection} guarded={exits.Blocks(guard, .2f)}");
                if (shove && !landed && actor.Behaviour is not ChaserBehaviour { State: ChaserState.Land })
                {
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, exits.Protection);
                    Assert.True(exits.Blocks(-Point.UnitX, .2f));
                }
                if (crowd && tick == 16)
                    ReadFloor("blast-" + layout + "-approach", layout == "target-crowd-pair");
            }
            if (tick == second)
            {
                PierceLive(b.Id);
                Assert.AreEqual(2, exits.Count);
                Assert.AreEqual(first, exits.Active[0]);
                later = exits.Active[1];
                Assert.AreEqual(elapsed, later.Impact - first.Impact, .00001);
            }
            if (leap && actor.Behaviour is ChaserBehaviour { State: ChaserState.Air } && !airborne)
            {
                airborne = true;
                Debug.Log($"G323 {layout} launch={elapsed:F6} x={actor.Position.X:R}");
                if (crowd && layout != "target-crowd-flight")
                {
                    Assert.True(Views.TryGet(actor.Id, out var left));
                    Assert.True(Views.TryGet(other.Id, out var right));
                    float stride = world.Dt * 5.68f / actor.Spec.Leap.AirSeconds;
                    Assert.AreEqual(stride, Vector3.Distance(left.transform.position,
                        new Vector3(actor.Position.X, actor.Position.Y, actor.Position.Z)), .001f);
                    Assert.AreEqual(stride, Vector3.Distance(right.transform.position,
                        new Vector3(other.Position.X, other.Position.Y, other.Position.Z)), .001f);
                }
            }
            if (leap && actor.Behaviour is ChaserBehaviour { State: ChaserState.Land } && !landed)
            {
                landed = true;
                float distance = new Vector2(State.PlayerPosition.X - actor.Position.X,
                    State.PlayerPosition.Z - actor.Position.Z).magnitude;
                if (other != null)
                {
                    Assert.AreEqual(ChaserState.Land, ((ChaserBehaviour)other.Behaviour).State);
                    Debug.Log($"G323 crossing A={actor.Position} B={other.Position} player={State.PlayerPosition}");
                    Point delta = State.PlayerPosition - other.Position;
                    delta.Y = 0;
                    Assert.Greater(delta.Length(), other.Spec.Leap.Radius);
                    if (crowd)
                    {
                        Assert.AreEqual(-3, other.Position.X, .001f);
                        Assert.AreEqual(0, other.Position.Z, .001f);
                        Assert.Less(Point.Dot(actor.Position - centre, direction), -.5f);
                        if (layout is "target-crowd" or "target-crowd-mirror" or "target-crowd-pair")
                        {
                            Assert.AreEqual(-4.257347f, actor.Position.X, .001f);
                            Assert.AreEqual(-.694004f * side, actor.Position.Z, .001f);
                            Assert.AreEqual(-4.394111f, blocker.Position.X, .001f);
                            Assert.AreEqual(.255899f * side, blocker.Position.Z, .001f);
                        }
                        Debug.Log($"G323 {layout} gaps={distance:R},{delta.Length():R}");
                    }
                }
                Debug.Log($"G323 {layout} land={elapsed:F6} x={actor.Position.X:R} gap={distance:R} safety={exits.Protection} loss={hp - State.PlayerHp}");
                Assert.Greater(distance, actor.Spec.Leap.Radius);
                if (blocker != null)
                {
                    Debug.Log($"G323 body end={blocker.Position} guarded={exits.Blocks(-Point.UnitX, .2f)}");
                    if (!crowd && !shove)
                    {
                        Assert.Less(actor.Position.X, -4);
                        Assert.Greater(blocker.Position.X, -5);
                    }
                }
                if (layout == "target-crowd-volley")
                {
                    Assert.AreEqual(ArenaExits.Result.LandingUncertain, exits.Protection);
                    Assert.True(exits.Blocks(guard, .2f));
                }
                else if (mixed || fullResponse)
                {
                    // This bite missed. The remaining coast clears at the
                    // deadline, but a full unflushed step could still matter.
                    var away = crowd ? direction : Point.UnitX;
                    float early = Point.Dot(exits.Walk.At(first.Impact - .05) - first.Centre, away);
                    float due = Point.Dot(exits.Walk.At(first.Impact) - first.Centre, away);
                    Debug.Log($"G323 {layout} remaining={exits.Reservation} early={early:R} due={due:R}");
                    Assert.AreEqual(ArenaExits.Result.Accepted, exits.Reservation);
                    Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                    Assert.Less(early, 2.995f);
                    Assert.Greater(due, 2.995f);
                    Assert.True(exits.Blocks(exits.Walk.End, .2f));
                }
                else
                    Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                if (layout is "target-air" or "target-mix" or "target-cross" or "target-body" || crowd || shove)
                    ReadFloor("blast-" + layout);
            }
            if (layout == "target-crowd-volley" && tick == 25)
                Assert.AreEqual(ArenaExits.Result.Accepted, exits.Reservation);
            if (elapsed < 1.49999 && !landed)
            {
                Assert.True(exits.Blocks(guard, .2f), $"reservation at {elapsed}");
                if (crowd || shove)
                    Assert.Greater(Point.Dot(exits.Walk.End - first.Centre, crowd ? direction : Point.UnitX), 2.995f);
            }
            if (second > 0 && tick > second)
            {
                if (crowd && exits.Count != 0)
                    Assert.AreEqual(later.Impact, exits.Walk.Until);
                if (crowd && tick is 29 or 30 or 35)
                    ReadFloor("blast-" + layout + "-" + tick);
                if (exits.Count == 0)
                {
                    Point delta = State.PlayerPosition - later.Centre;
                    delta.Y = 0;
                    Debug.Log($"G323 {layout} second gap={delta.Length():R}");
                    Assert.Greater(delta.Length(), 2.995f);
                }
            }
            if (elapsed >= 1.5 && elapsed - world.Dt < 1.5)
            {
                float gap = other == null ? State.PlayerPosition.X - first.Centre.X : Point.Dot(State.PlayerPosition - first.Centre, direction);
                var position = Player.transform.position;
                float flushed = other == null ? position.x - first.Centre.X :
                    Vector2.Dot(new Vector2(position.x - first.Centre.X, position.z - first.Centre.Z), new Vector2(direction.X, direction.Z));
                Debug.Log($"G323 {layout} impact={elapsed:F6} gap={gap:R} flushed={flushed:R} loss={hp - State.PlayerHp}");
                if (layout == "margin-mix")
                {
                    Assert.AreEqual(2.918486f, gap, .001f);
                    Assert.Greater(Player.transform.position.x - first.Centre.X, 2.995f);
                }
                else
                    Assert.Greater(gap, 2.995f);
            }
        }
        Assert.AreEqual(leap, landed && airborne);
        if (crowd || shove)
        {
            Assert.False(exits.Blocks(guard, .2f));
            Assert.NotNull(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), guard));
        }
        Assert.Zero(exits.Count);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastSlide(string layout, ArenaExits exits, PlayerMotor motor)
    {
        bool full = layout == "slide-full";
        bool pair = full || layout == "slide-pair";
        bool tangent = pair || layout == "slide-tangent";
        bool corner = layout == "slide-corner" || tangent;
        bool rest = layout == "slide-rest";
        bool late = rest || layout == "slide-late";
        var dir = corner ? Vector2.one.normalized : new Vector2(.8f, .6f);
        Player.Teleport(new Vector3(16.2f, 0, corner ? 16.2f : 0));
        BlastStick(dir);
        for (int i = 0; i < (late ? 13 : 5); i++)
            yield return null;
        if (rest)
        {
            BlastStick(Vector2.zero);
            yield return null;
            yield return null;
            dir = Vector2.right;
        }
        var victim = BodyAt(4);
        victim.transform.position = new Vector3(17.4f, 0, corner ? 17.4f : late ? 3f : 1.9f);
        EnemyAgent nearby = null;
        if (pair)
        {
            nearby = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), new Point(14, 0, 15));
            BodyAt(5).transform.position = new Vector3(17, 0, 14);
        }
        yield return null;
        float hp = State.PlayerHp;
        PierceLive(victim.Id);
        var death = exits.Active[0];
        float min = float.MaxValue;
        ArenaExits.Warning second = default;
        // Wait the entire .4 before changing stick in the full-response
        // control. Flush at 1.499 just before the original deadline.
        int firstPayment = full ? 31 : 30;
        int lastPayment = pair ? firstPayment + 9 : firstPayment;
        for (int i = 1; i <= lastPayment; i++)
        {
            if (full)
                Time.captureDeltaTime = i == 30 ? .049f : .05f;
            yield return null;
            min = Mathf.Min(min, new Vector2(State.PlayerPosition.X - death.Centre.X, State.PlayerPosition.Z - death.Centre.Z).magnitude);
            if (i == 1 && !late)
            {
                Assert.AreEqual(corner ? ArenaExits.Result.TimingUncertain : ArenaExits.Result.Accepted, exits.Protection);
                if (!corner)
                {
                    Assert.LessOrEqual(exits.Walk.Speed, 3);
                    Assert.True(exits.Blocks(new Point(17.505f, 0, 1.1f), .1f));
                }
            }
            if (i is 1 or 7 or 8 or 9 or 10 or 29)
                Debug.Log($"G323 {layout} step={i} position={State.PlayerPosition} safety={exits.Protection} plan={exits.Walk.End} bend={exits.Walk.At(death.Start + .46)}");
            if (late && i == 1)
            {
                Assert.Greater(State.PlayerPosition.X, 17.505f);
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                Assert.True(exits.Blocks(State.PlayerPosition, 0));
                Assert.True(exits.Blocks(new Point(16, 0, rest ? 1.3f : .8f), .1f));
            }
            if (late && i == 10)
            {
                Assert.Less(State.PlayerPosition.X, 17.505f);
                Assert.True(exits.Blocks(new Point(16, 0, rest ? 1.3f : .8f), .1f));
            }
            if (i == (full ? 8 : 7))
                BlastStick((tangent ? Vector2.left : -dir) * (3 / motor.Speed.Value));
            if (tangent && i < firstPayment)
                Assert.True(exits.Blocks(new Point(15, 0, 17.5f), .1f), $"wall guard {i}");
            if (nearby != null && i == 9)
            {
                Assert.Greater(nearby.Position.X, 14);
                PierceLive(BodyAt(5).Id);
                second = exits.Active[1];
                Assert.AreEqual(death, exits.Active[0]);
                Assert.Greater(State.PlayerPosition.Z, 17.505f);
            }
            if (nearby != null && i is 10 or 32)
                Assert.AreEqual(second.Impact, exits.Walk.Until);
            if (tangent && (i == firstPayment || i == lastPayment))
            {
                Point delta = State.PlayerPosition - (i == firstPayment ? death.Centre : second.Centre);
                delta.Y = 0;
                Debug.Log($"G323 {layout} payment={i} gap={delta.Length():R}");
                Assert.Greater(delta.Length(), 2.995f);
            }
            if (i == 9)
                ReadFloor("blast-" + layout);
        }
        float gap = new Vector2(State.PlayerPosition.X - death.Centre.X, State.PlayerPosition.Z - death.Centre.Z).magnitude;
        Debug.Log($"G323 {layout} impact={State.PlayerPosition} flush={Player.transform.position:F5} gap={gap:R} min={min:R} loss={hp - State.PlayerHp}");
        if (corner && !tangent)
        {
            Assert.AreEqual(2.932866f, gap, .001f);
            Assert.Less(gap, 2.995f);
        }
        else
            Assert.Greater(gap, 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastWallTurn(string layout, ArenaExits exits, PlayerMotor motor)
    {
        Player.Teleport(new Vector3(16, 0, 0));
        BlastStick(Vector2.right);
        for (int i = 0; i < 5; i++)
            yield return null;
        var victim = BodyAt(4);
        victim.transform.position = new Vector3(17.4f, 0, 1.4f);
        yield return null;
        float hp = State.PlayerHp;
        PierceLive(victim.Id);
        var death = exits.Active[0];
        for (int i = 1; i <= 30; i++)
        {
            yield return null;
            if (i == 1)
            {
                Debug.Log($"G323 wall start={State.PlayerPosition} centre={death.Centre} protection={exits.Protection} end={exits.Walk.End}");
                Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                Assert.True(exits.Blocks(Point.UnitX * 17.505f, 0));
            }
            if (i == 7)
                BlastStick(Vector2.left * (3 / motor.Speed.Value));
            if (i == 8)
                Assert.AreEqual(17.505f, State.PlayerPosition.X, .001f);
            if (i == 22)
                ReadFloor("blast-" + layout);
        }
        float gap = new Vector2(State.PlayerPosition.X - death.Centre.X, State.PlayerPosition.Z - death.Centre.Z).magnitude;
        Debug.Log($"G323 wall turn impact={State.PlayerPosition} separation={gap} loss={hp - State.PlayerHp}");
        Assert.Greater(gap, 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastPassage(string layout, ArenaExits exits)
    {
        bool dash = layout == "dash", targeted = layout == "targeted";
        Player.Teleport(new Vector3(-3, 0, 0));
        var actor = Ui.Enemies.SpawnSummon(new ContentId(dash ? "enemy.panther" : "enemy.bullfrog"),
            (dash ? -8 : -10.5f) * Point.UnitX);
        Assert.NotNull(actor);
        var victim = BodyAt(4);
        victim.transform.position = Vector3.forward * 9;
        if (dash)
            yield return WaitFor(() => ((LungerBehaviour)actor.Behaviour).State == LungerState.Windup, "locked dash");
        else
            yield return WaitFor(() => ((ChaserBehaviour)actor.Behaviour).State == ChaserState.Crouch, "locked leap");
        // Set the death scene away from the locked target, before contact.
        if (!targeted)
            Player.Teleport(dash ? Vector3.forward * 3 : Vector3.zero);
        if (dash)
            yield return WaitFor(() => ((LungerBehaviour)actor.Behaviour).State == LungerState.Dash, "active dash");
        if (layout == "flight")
            yield return WaitFor(() => ((ChaserBehaviour)actor.Behaviour).State == ChaserState.Air, "active leap");
        victim.transform.position = Player.transform.position + Vector3.forward * (targeted ? 0 : 1.4f);
        yield return null;
        var from = State.PlayerPosition;
        float hp = State.PlayerHp;
        PierceLive(victim.Id);
        var warning = exits.Active[0];
        float min = float.MaxValue;
        bool finished = false;
        float landing = 0;
        for (int i = 1; i <= 30; i++)
        {
            yield return null;
            if (i == 1)
            {
                Debug.Log($"G323 {layout} from={from} body={actor.Position} centre={warning.Centre} safety={exits.Protection} end={exits.Walk.End} trials={exits.Candidates}");
                Assert.AreEqual(targeted ? ArenaExits.Result.LandingUncertain : ArenaExits.Result.Accepted, exits.Protection);
                Assert.True(exits.Blocks(exits.Walk.End, .1f));
                Assert.False(State.CanShove(actor.Id, actor.Position, 3));
                if (targeted)
                {
                    var crossing = from + Point.UnitX * 2;
                    Assert.True(exits.Blocks(crossing, .1f));
                    Assert.Null(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), crossing));
                }
            }
            if (i == 7)
            {
                var heading = exits.Walk.End - exits.Walk.Start;
                BlastStick(targeted ? Vector2.right : new Vector2(heading.X, heading.Z).normalized);
            }
            if (i == (layout == "leap" ? 15 : 5))
                ReadFloor("blast-" + layout);
            if (i < 30)
                Assert.AreEqual(warning, exits.Active[0]);
            finished |= actor.Behaviour is ChaserBehaviour { State: ChaserState.Land } or LungerBehaviour { State: LungerState.Recover };
            if (actor.Behaviour is ChaserBehaviour { State: ChaserState.Land })
            {
                landing = new Vector2(State.PlayerPosition.X - actor.Position.X, State.PlayerPosition.Z - actor.Position.Z).magnitude;
                Debug.Log($"G323 {layout} land step={i} position={actor.Position} P={State.PlayerPosition} distance={landing} safety={exits.Protection}");
                // The tell predates the death. Even its first airborne step
                // must reach the controller, including on a provisional walk.
                Assert.AreEqual(-3, actor.Position.X, .001f);
                if (targeted)
                {
                    Assert.AreEqual(21, i);
                    Assert.AreEqual(1.925f, landing, .001f);
                    Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                    Assert.True(exits.Blocks(exits.Walk.End, .1f));
                    ReadFloor("blast-targeted-land");
                }
            }
            min = Mathf.Min(min, new Vector2(State.PlayerPosition.X - actor.Position.X, State.PlayerPosition.Z - actor.Position.Z).magnitude);
        }
        float gap = new Vector2(State.PlayerPosition.X - warning.Centre.X, State.PlayerPosition.Z - warning.Centre.Z).magnitude;
        Debug.Log($"G323 {layout} impact={State.PlayerPosition} distance={gap} min={min} loss={hp - State.PlayerHp}");
        Assert.True(finished);
        if (!dash)
            Assert.Greater(landing, actor.Spec.Leap.Radius);
        Assert.Greater(gap, 2.995f);
        Assert.Greater(min, .495f + actor.Spec.BodyRadius * 1.1f);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastLunge(string layout, ArenaExits exits)
    {
        // Ordinary hostile AI on real terrain. The only setup is the controlled
        // rental and placement before the tell. Walk across its locked bearing.
        var panther = Ui.Enemies.SpawnSummon(new ContentId("enemy.panther"), -5 * Point.UnitX);
        Assert.NotNull(panther);
        var behaviour = (LungerBehaviour)panther.Behaviour;
        var scorpion = BodyAt(4);
        scorpion.transform.position = Vector3.zero;
        var frog = BodyAt(5);
        if (layout is "lunge-pair" or "lunge-stagger")
            frog.transform.position = Vector3.forward * 2.5f;
        yield return WaitFor(() => behaviour.State == LungerState.Windup, "committed lunge");
        Assert.Zero(panther.Blackboard.StateTimer);
        Assert.AreEqual(1, panther.Blackboard.LungeDirection.X, .001f);
        float hp = State.PlayerHp;
        float opened = State.Time;
        float fired = -1;
        _game.Scope.Resolve<DomainEventHub>().Subscribe<LaneFired>(_ =>
        {
            fired = State.Time - opened;
            Debug.Log($"G323 {layout} release t={fired:R} pose={State.PlayerPosition} status={exits.Protection}");
        });
        PierceLive(scorpion.Id);
        if (layout == "lunge-pair")
            PierceLive(frog.Id);
        var death = exits.Active[0];
        bool dashed = false;
        float min = float.MaxValue;
        int rate = layout switch { "lunge30" => 30, "lunge60" => 60, "lunge120" => 120, _ => 20 };
        int frames = rate * 3 / 2;
        var world = Ui.Read<RunTicker, WorldSnapshot>(_game.Ticker, "_snapshot");
        Time.captureDeltaTime = 1f / rate;
        for (int i = 1; i <= (layout == "lunge-stagger" ? 35 : frames); i++)
        {
            yield return null;
            Assert.AreEqual(1f / rate, world.Dt, .00001f);
            if (i == 1)
            {
                Debug.Log($"G323 lunge start={State.PlayerPosition} centre={death.Centre} result={exits.Protection} trials={exits.Candidates}");
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                Assert.AreEqual(-3.21f, exits.Walk.End.Z, .001f);
                Assert.True(exits.Blocks(Point.UnitX * 4, .4f));
                yield return HoldExit(exits);
            }
            if (i == 5 && layout == "lunge-stagger")
                PierceLive(frog.Id);
            if (i == 6 && layout == "lunge-stagger")
            {
                Assert.AreEqual(2, exits.Count);
                Assert.AreEqual(death.Impact + .25, exits.Active[1].Impact, .0001);
                Assert.AreEqual(-3.21f, exits.Walk.End.Z, .001f);
            }
            if (i < frames)
                Assert.True(exits.Blocks(-Point.UnitZ * 2, .4f));
            if (i == rate * 2 / 5 - 1)
                BlastStick(Vector2.down);
            if (i == Mathf.CeilToInt(.85f * rate))
            {
                Assert.Less(fired, 0);
                Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                Assert.Greater(-State.PlayerPosition.Z, 1.095f);
                ReadFloor("blast-" + layout);
            }
            if (i == 30 && layout == "lunge-stagger")
                Assert.True(exits.Blocks(exits.Walk.End, .1f));
            if (i < frames)
                Assert.AreEqual(death, exits.Active[0]);
            var separation = State.PlayerPosition - panther.Position;
            separation.Y = 0;
            min = Mathf.Min(min, separation.Length());
            dashed |= behaviour.State == LungerState.Dash;
            if (i == rate * 9 / 10 || i == rate * 9 / 10 + 1)
                Debug.Log($"G323 lunge step={i} position={State.PlayerPosition} body={panther.Position} state={behaviour.State}");
        }
        var delta = State.PlayerPosition - death.Centre;
        delta.Y = 0;
        Debug.Log($"G323 {layout} opened={opened:R} fired={fired:R} impact={State.PlayerPosition} distance={delta.Length():R} min={min:R} loss={hp - State.PlayerHp}");
        Assert.That(fired, Is.InRange(.9f, .951f));
        Assert.True(dashed);
        Assert.False(exits.Blocks(Point.UnitX * 4, .4f));
        Assert.Greater(min, .495f + panther.Spec.BodyRadius * 1.1f);
        Assert.Greater(delta.Length(), 2.995f);
        Assert.AreEqual(hp, State.PlayerHp);
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastResponse(string layout, ArenaExits exits, PlayerMotor motor)
    {
        bool shot = layout == "landing", pair = layout == "moving-pair";
        float initial = shot ? 0 : layout == "partial" ? 1.5f : motor.Speed.Value;
        BlastStick(Vector2.right * (initial / motor.Speed.Value));
        yield return null;
        var a = BodyAt(4);
        var b = BodyAt(5);
        var origin = Player.transform.position;
        a.transform.position = origin + Vector3.right * (shot ? 0 : 2);
        if (pair)
            b.transform.position = origin + Vector3.right * 3.2f;
        yield return null;
        var start = State.PlayerPosition;
        Assert.AreEqual(initial, motor.Velocity.X, .0001f);
        Assert.AreEqual(origin.x, start.X, .0001f);
        Assert.False(Ui.Combat.Charge.IsReady);
        float hp = State.PlayerHp;
        if (shot)
        {
            var shots = Ui.Read<RunState, ProjectileSystem>(State, "Projectiles", true);
            shots.Fire(new Projectile(new ContentId("enemy.pitcher"), BodyAt(1).Id,
                start + Point.UnitZ, start, 10, .1f, 1, ShotSide.AtPlayer), State.Time);
        }
        PierceLive(a.Id);
        if (pair)
            PierceLive(b.Id);
        var death = exits.Active[0];
        Assert.False(a.GetComponent<CharacterController>().enabled);
        Assert.AreEqual(shot ? 0 : 2, death.Centre.X - start.X, .001f);
        Assert.AreEqual(1.5, death.Impact - death.Start);
        ArenaWalk route = default;
        for (int i = 1; i <= 30; i++)
        {
            yield return null;
            if (i == 1)
            {
                route = exits.Walk;
                Debug.Log($"G323 {layout} speed={initial:R} start={start} plan={route.End} trials={exits.Candidates}");
                Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                Assert.AreEqual(3, route.Speed);
                Assert.AreEqual(death.Impact, route.Until);
                Assert.True(exits.Blocks(route.End, .1f));
                Assert.Greater(shot ? route.End.X - start.X : start.X - route.End.X, 1);
            }
            if (i == 7)
                BlastStick((shot ? Vector2.right : Vector2.left) * (3 / motor.Speed.Value));
            if (layout == "moving" && i is 8 or 29)
                ReadFloor("blast-moving-" + i);
            if (i < 30)
            {
                Assert.AreEqual(death, exits.Active[0]);
                Assert.True(exits.Blocks(route.End, .1f));
            }
            if (shot && i == 2)
                Assert.That(hp - State.PlayerHp, Is.EqualTo(0).Or.EqualTo(1));
            else
                Assert.AreEqual(shot && i >= 3 ? 1 : 0, hp - State.PlayerHp);
        }
        var delta = State.PlayerPosition - death.Centre;
        delta.Y = 0;
        Debug.Log($"G323 {layout} dx={State.PlayerPosition.X - start.X:R} gap={delta.Length():R} loss={hp - State.PlayerHp}");
        Assert.Greater(delta.Length(), 2.995f);
        if (layout is "moving" or "moving-pair")
            Assert.AreEqual(-1.875f, State.PlayerPosition.X - start.X, .001f);
        Assert.AreEqual(shot ? 1 : 0, hp - State.PlayerHp);
        Assert.Zero(exits.Count);
        Assert.False(exits.Blocks(route.End, .1f));
        BlastStick(Vector2.zero);
    }

    private IEnumerator BlastWindup(ArenaExits exits)
    {
        yield return WaitFor(() => State.ArenaEnemyId(6) > 0, "ordinary Frog");
        var frog = BodyAt(6);
        Assert.True(Ui.Enemies.Registry.TryGet(frog.Id, out var actor));
        frog.transform.position = Vector3.left * 1.15f;
        yield return WaitFor(() => ((ChaserBehaviour)actor.Behaviour).State == ChaserState.Windup, "Frog tell");
        // TickChase emits one final hop on entry. Set the controlled windup
        // pose after that intent is flushed, before the timer starts advancing.
        frog.transform.position = Vector3.left * 1.15f;
        for (int i = 0; i < 5; i++)
            yield return null;
        var scorpion = BodyAt(4);
        scorpion.transform.position = Vector3.right * 1.6f;
        yield return null;
        Assert.AreEqual(.3f, actor.Blackboard.StateTimer, .0001f);
        Assert.AreEqual(-1.15f, actor.Position.X, .001f);
        Assert.AreEqual(0, actor.Position.Z, .001f);
        Assert.AreEqual(0, State.PlayerPosition.X, .001f);
        Assert.AreEqual(0, State.PlayerPosition.Z, .001f);
        float hp = State.PlayerHp;
        Ui.Enemies.ApplyHeroDamage(scorpion.Id, 999, State.Time, Ui.Combat);
        var death = exits.Active[0];
        Assert.AreEqual(1.6f, death.Centre.X, .001f);
        Assert.AreEqual(0, death.Centre.Z, .001f);
        for (int i = 1; i <= 30; i++)
        {
            yield return null;
            if (i == 1)
            {
                Assert.AreEqual(ArenaExits.Result.Accepted, exits.Protection);
                Assert.AreEqual(-3.21f, exits.Walk.End.Z, .0001f);
                Assert.Null(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), -Point.UnitZ * 2));
            }
            if (i < 30)
                Assert.True(exits.Blocks(-Point.UnitZ * 2, .4f));
            if (i == 7)
                BlastStick(Vector2.down * (3f / 3.2f));
            Assert.AreEqual(i == 1 ? 0 : 10, hp - State.PlayerHp, $"step {i}");
        }
        Assert.Zero(exits.Count);
        var delta = State.PlayerPosition - death.Centre;
        delta.Y = 0;
        Debug.Log($"G323 windup centre={death.Centre} impact={State.PlayerPosition} distance={delta.Length():R} loss={hp - State.PlayerHp}");
        Assert.Greater(delta.Length(), 2.995f);
    }
}
#endif
