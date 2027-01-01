#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private static readonly string[] Walks = { "centre", "wall", "corner", "only", "stagger" };

    [UnityTest, Timeout(120000)]
    public IEnumerator FixedExit([ValueSource(nameof(Walks))] string layout)
    {
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .05f;
        _pad = InputSystem.AddDevice<Gamepad>();
        var id = new ContentId("character.ranger");
        _game = new ArenaJourney();
        yield return _game.Begin(id);
        yield return _game.Start(id, 298, ObserveFloor);
        yield return WaitFor(() => Pause.IsPaused && !_game.Writing, "opening written");
        var rings = _game.Scope.Resolve<TelegraphRings>();
        Assert.GreaterOrEqual(rings.PooledCount + rings.Count, 52);
        var body = Player.GetComponent<CharacterController>();
        Assert.AreEqual(.495f, body.radius + body.skinWidth, .00001f);
        var where = layout switch
        {
            "wall" => new Vector3(17, 0, 0),
            "corner" => new Vector3(17, 0, 17),
            _ => Vector3.zero
        };
        var world = Ui.Read<RunTicker, WorldSnapshot>(_game.Ticker, "_snapshot");
        var motor = Ui.Read<RunState, PlayerMotor>(State, "Motor", true);
        motor.Speed.Base = 3;
        Ui.Combat.Weapon.FireRate.Base = 0;
        Pause.Resume(PauseReason.Menu);
        Player.Teleport(where);
        float start = State.Time;
        yield return WaitFor(() => State.Time > start + .08f, "ingest setup");
        var from = State.PlayerPosition;
        Assert.Less(Point.Distance(from, new Point(where.x, 0, where.z)), .2f);
        var exits = Ui.Read<RunState, ArenaExits>(State, "DeathWarnings", true);
        var method = typeof(RunSession).GetMethod("ReserveExit", BindingFlags.Instance | BindingFlags.NonPublic);
        void Ask(int ordinal, Point centre)
        {
            var result = method.Invoke(_game.Run, new object[] { world, State.ArenaWave, ordinal, centre,
                new ArenaPlan.Explosive(1.5f, 2.5f, 1.5f) });
            Assert.AreEqual(ArenaExits.Result.Accepted, result, $"{layout} from {from}");
        }

        var clear = world.ClearApproach;
        Assert.False(clear(new Point(17.6f, 0, 0), Point.Zero, .495f));
        if (layout == "only")
            world.ClearApproach = (p, q, r) => p.X >= q.X && p.Z == q.Z && clear(p, q, r);
        Ask(1, from);
        world.ClearApproach = clear;
        float locked = State.Time;
        var promise = exits.Active[0];
        if (layout == "corner")
            Ask(2, from);
        if (layout == "centre")
        {
            yield return FreezeExit();
            Assert.AreEqual(locked, State.Time);
            Assert.AreEqual(promise, exits.Active[0]);
        }
        if (layout == "stagger")
        {
            yield return WaitFor(() => State.Time >= locked + .24f, "next cue");
            Ask(2, from + Point.UnitX * .4f);
            Assert.AreEqual(promise, exits.Active[0]);
            yield return HoldExit(exits);
        }

        var flat = new Point(from.X, 0, from.Z);
        var dir = Point.Normalize(exits.Walk.End - flat);
        EnemyAgent shooter = null;
        if (layout == "only")
        {
            Assert.Null(Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), Point.UnitX * 2));
            shooter = Ui.Enemies.SpawnSummon(new ContentId("enemy.pitcher"), Point.UnitX * 10);
            Assert.NotNull(shooter);
        }
        yield return WaitFor(() => State.Time >= locked + .34f, "allow reaction");
        if (shooter != null)
            Assert.AreEqual(SpitterState.Approach, ((SpitterBehaviour)shooter.Behaviour).State);
        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = new Vector2(dir.X, dir.Z) });
        var first = Point.Zero;
        int previous = exits.Count;
        bool pausedWalking = false;
        bool pausedFinal = false;
        while (exits.Count != 0 && State.Time < locked + 2.5f)
        {
            yield return null;
            if (layout == "stagger" && !pausedWalking && State.Time >= locked + 1.39f)
            {
                pausedWalking = true;
                yield return HoldExit(exits);
            }
            if (layout == "stagger" && !pausedFinal && State.Time >= locked + 1.69f)
            {
                pausedFinal = true;
                yield return HoldExit(exits);
            }
            if (State.Time < locked + .55f && shooter != null)
                Assert.AreNotEqual(SpitterState.Aim, ((SpitterBehaviour)shooter.Behaviour).State);
            if (exits.Count < previous && first == Point.Zero)
            {
                first = State.PlayerPosition;
                if (exits.Count == 1)
                    yield return HoldExit(exits);
            }
            previous = exits.Count;
        }
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        Assert.Zero(exits.Count);
        Assert.Greater(Point.Distance(new Point(first.X, 0, first.Z), flat), 2.995f);
        if (layout == "stagger")
        {
            Assert.True(pausedWalking && pausedFinal);
            Assert.Greater(State.PlayerPosition.X - from.X - .4f, 2.995f);
        }
        Assert.False(Ui.Combat.Charge.IsActive);
        Debug.Log($"G322 {layout} from={from} dir={dir} A={first} final={State.PlayerPosition} elapsed={State.Time - locked:F4}");
        if (shooter != null)
            yield return WaitFor(() => ((SpitterBehaviour)shooter.Behaviour).State == SpitterState.Aim, "resume aim");
        yield return WaitFor(() => !_game.Writing, "finish writes");
    }

    private IEnumerator HoldExit(ArenaExits exits)
    {
        var before = (State.Time, State.PlayerPosition, exits.Count, exits.Active[0], exits.Walk);
        Pause.Pause(PauseReason.Menu);
        yield return null;
        yield return null;
        Assert.AreEqual(before, (State.Time, State.PlayerPosition, exits.Count, exits.Active[0], exits.Walk));
        Pause.Resume(PauseReason.Menu);
    }

    private IEnumerator FreezeExit()
    {
        Ui.OpenPause();
        yield return null;
        Ui.OpenSkills();
        yield return null;
        Ui.CloseSkills();
        Ui.Resume();
        Ui.OpenTree();
        yield return null;
        Ui.CloseTree();
        var scope = Ui.InScene<RunScope>();
        scope.SendMessage("OnApplicationPause", true);
        yield return null;
        scope.SendMessage("OnApplicationPause", false);
        yield return null;
        Ui.Resume();
        var hold = typeof(RunPause).GetMethod("HoldSave", BindingFlags.Instance | BindingFlags.NonPublic);
        hold.Invoke(Pause, new object[] { true });
        yield return null;
        yield return null;
        hold.Invoke(Pause, new object[] { false });
    }
}
#endif
