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
        "moving", "partial", "native-turn", "landing", "moving-pair", "lunge" };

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
            if (layout is not ("windup" or "native-turn") && (!inset || layout == "inset"))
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
            if (layout is "windup" or "moving" or "partial" or "native-turn" or "landing" or "moving-pair" or "lunge")
            {
                if (layout == "lunge")
                    yield return BlastLunge(exits);
                else if (layout == "windup")
                    yield return BlastWindup(exits);
                else
                    yield return BlastResponse(layout, exits, motor);
                Assert.AreEqual(layout == "moving-pair" ? 2 : 1, bursts);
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
        if (layout == "chase-scorpion")
        {
            Assert.AreEqual(40, exits.Candidates);
            LogBlastOccupants(from);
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
            if (k == 7)
                BlastStick(escape);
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

    private void LogBlastOccupants(Point player)
    {
        foreach (var actor in Ui.Enemies.Registry.Alive)
        {
            var offset = actor.Position - player;
            offset.Y = 0;
            if (actor.IsAlive && offset.Length() < 5)
                Debug.Log($"G323 body {actor.Spec.Id} delta={offset} distance={offset.Length():R} exclusion={.495f + actor.Spec.BodyRadius * 1.1f:R}");
        }
    }

    private IEnumerator BlastLunge(ArenaExits exits)
    {
        // Ordinary hostile AI on real terrain. The only setup is the controlled
        // rental and placement before the tell. Walk across its locked bearing.
        var panther = Ui.Enemies.SpawnSummon(new ContentId("enemy.panther"), -5 * Point.UnitX);
        Assert.NotNull(panther);
        var behaviour = (LungerBehaviour)panther.Behaviour;
        var scorpion = BodyAt(4);
        scorpion.transform.position = Vector3.zero;
        yield return WaitFor(() => behaviour.State == LungerState.Windup, "committed lunge");
        Assert.Zero(panther.Blackboard.StateTimer);
        Assert.AreEqual(1, panther.Blackboard.LungeDirection.X, .001f);
        float hp = State.PlayerHp;
        PierceLive(scorpion.Id);
        var death = exits.Active[0];
        bool dashed = false;
        float min = float.MaxValue;
        for (int i = 1; i <= 30; i++)
        {
            yield return null;
            if (i == 1)
            {
                Debug.Log($"G323 lunge start={State.PlayerPosition} centre={death.Centre} result={exits.Protection} trials={exits.Candidates}");
                Assert.AreEqual(ArenaExits.Result.TimingUncertain, exits.Protection);
                Assert.AreEqual(-3.21f, exits.Walk.End.Z, .001f);
                Assert.True(exits.Blocks(Point.UnitX * 4, .4f));
            }
            if (i < 30)
                Assert.True(exits.Blocks(-Point.UnitZ * 2, .4f));
            if (i == 7)
                BlastStick(Vector2.down);
            if (i == 17)
                ReadFloor("blast-lunge");
            if (i < 30)
                Assert.AreEqual(death, exits.Active[0]);
            var separation = State.PlayerPosition - panther.Position;
            separation.Y = 0;
            min = Mathf.Min(min, separation.Length());
            dashed |= behaviour.State == LungerState.Dash;
            if (i is 18 or 19)
                Debug.Log($"G323 lunge step={i} position={State.PlayerPosition} body={panther.Position} state={behaviour.State}");
        }
        var delta = State.PlayerPosition - death.Centre;
        delta.Y = 0;
        Debug.Log($"G323 lunge impact={State.PlayerPosition} distance={delta.Length():R} min={min:R} loss={hp - State.PlayerHp}");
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
