#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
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
    private ThreatArrows Arrows => _game.Scope.Resolve<ThreatArrows>();
    private HuntMarker[] Markers => Ui.Read<ThreatArrows, RectTransform>(Arrows, "_parent")
        .GetComponentsInChildren<HuntMarker>(true);

    private void CheckMarkers()
    {
        Arrows.LateTick();
        var markers = Markers;
        Assert.AreEqual(2, markers.Length);
        for (int i = 0; i < 2; i++)
        {
            int id = State.ArenaHuntTarget(i);
            var marker = markers[i];
            Assert.AreEqual(id, marker.EnemyId);
            Assert.AreEqual(id > 0, marker.gameObject.activeSelf);
            Assert.IsFalse(marker.raycastTarget);
            if (id > 0)
                Assert.IsTrue(Views.TryGet(id, out var view) && view.Id == id);
        }
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator ObjectivePresentation()
    {
        _hero = "ranger";
        _label = "objectives";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        var volume = AudioListener.volume;
        try
        {
            Time.captureDeltaTime = .2f;
            var hero = new ContentId("character.ranger");
            _game = new ArenaJourney();
            yield return _game.Begin(hero);
            // This draw puts a timed wave before the two leading W12 marks.
            yield return _game.Start(hero, 29, WatchMixed);
            AudioListener.volume = 0;
            bool timed = false;
            for (int wave = 1; wave <= 12; wave++)
            {
                yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "opening " + wave);
                yield return null;
                Assert.AreEqual(wave, State.ArenaWave);
                var card = State.ArenaObjective;
                Debug.Log($"G3-03 W{wave} {card} left={State.EnemiesLeft} time={State.ArenaSurvivalRemaining}");
                CheckMarkers();
                if (wave == 12)
                    break;
                bool clock = !timed && card == ArenaObjective.Survival;
                if (wave == 5 || clock)
                {
                    Time.captureDeltaTime = .05f;
                    ReadFloor(clock ? "timer" : "boss", true, true);
                }
                Pause.Resume(PauseReason.Menu);
                if (wave == 5)
                {
                    yield return WaitFor(() => State.ArenaReleased == 1, "boss bar");
                    Assert.IsTrue(Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar").IsShown);
                    ReadFloor("boss-bar", true, true);
                    // Cross Duneclaw's first threshold, then kill only the boss after the beat.
                    int boss = State.ArenaEnemyId(1);
                    Assert.IsTrue(Ui.Enemies.Registry.TryGet(boss, out var owner));
                    float rate = Ui.Combat.Weapon.FireRate.Base;
                    Ui.Combat.Weapon.FireRate.Base = 0;
                    Ui.Enemies.ApplyGuardPiercingDamage(boss, 340, State.Time, Ui.Combat);
                    yield return WaitFor(() => Ui.Enemies.LivingCount() == 4 &&
                        !((BossBehaviour)owner.Behaviour).IsInBeat, "Duneclaw's three adds");
                    Ui.Combat.Health.ApplyPulse(40, State.Time);
                    yield return ReviewTransition(ArenaObjective.Boss, boss);
                    Assert.AreEqual(State.PlayerMaxHp * .15f, State.ArenaBossRecovery, .001f);
                    Ui.Combat.Weapon.FireRate.Base = rate;
                }
                if (clock)
                {
                    timed = true;
                    yield return WaitFor(() => State.Time - _began >= 1.1f, "timer tick");
                    Assert.AreEqual(Saved.Plan.Duration - 1, Mathf.CeilToInt(State.ArenaSurvivalRemaining));
                    ReadFloor("timer-tick", true, true);
                    yield return WaitFor(() => State.Time - _began >= 1.6f, "compact timer");
                    ReadFloor("timer-steady", true, false);
                }
                Time.captureDeltaTime = .2f;
                while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time - _began < 75)
                {
                    if (FirstBody() is EnemyAgent foe)
                        PierceLive(foe.Id);
                    Ui.Combat.Health.Heal(100);
                    yield return null;
                }
                Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
                yield return _game.Acknowledged();
                if (wave == 11)
                {
                    yield return null;
                    CheckMarkers();
                    ReadFloor("preview", true, false);
                }
                Player.Teleport(new Vector3(0, 0, -6.5f));
            }
            Assert.IsTrue(timed);
            Assert.AreEqual(ArenaObjective.Hunt, State.ArenaObjective);
            ReadFloor("hunt", true, true);
            var saved = Saved;
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "interrupt Hunt");
            _game = new ArenaJourney();
            Time.captureDeltaTime = .05f;
            yield return _game.Reopen(WatchMixed);
            AudioListener.volume = 0;
            yield return null;
            Assert.IsTrue(saved.Matches(Saved));
            Assert.AreEqual(2, State.EnemiesLeft);
            CheckMarkers();
            Assert.IsFalse(Ui.InScene<HudPresenter>().GetComponentInChildren<StageCardView>(true).gameObject.activeSelf);
            ReadFloor("replay", true, true);
            yield return MarkedPair();
            Assert.IsTrue(_game.Ticker.FinishPractice(true));
            yield return _game.Acknowledged();
            _game.Settle();
            yield return _game.Home(true);
            yield return _game.ContinueCampaign();
            Assert.IsTrue(Ui.InScene<StageCardView>().gameObject.activeInHierarchy);
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private IEnumerator MarkedPair()
    {
        Ui.Combat.Weapon.FireRate.Base = 0;
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaWarnings > 0, "Hunt warnings");
        ReadFloor("warning", true, true);
        yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "two Hunt rentals");
        yield return null; // Let the new Elite's world bar finish its first LateUpdate before rendering.
        CheckMarkers();
        ReadFloor("marked", true, true);
        int first = State.ArenaHuntTarget(0);
        int second = State.ArenaHuntTarget(1);
        Assert.Positive(first);
        var marker = Markers[0];
        float at = State.ArenaCombatSeconds;
        float min = float.MaxValue, max = 0;
        while (State.ArenaCombatSeconds - at < .7f)
        {
            min = Mathf.Min(min, marker.transform.localScale.x);
            max = Mathf.Max(max, marker.transform.localScale.x);
            yield return null;
        }
        Assert.Greater(max / min, 1.15f);
        CheckMarkers();
        var held = marker.transform.localScale;
        yield return HoldObjective();
        CheckMarkers();
        Assert.AreEqual(held, marker.transform.localScale);
        var actor = Actor(first);
        var p = actor.Position.ToUnity();
        Player.Teleport(p - p.normalized * 4);
        yield return null;
        yield return null;
        _game.Run.FocusTarget(actor.Position);
        yield return null;
        Assert.AreEqual(first, Ui.Combat.Targeter.FocusedTargetId);
        // A held arrow requires the weapon to select another target during focus grace.
        // Give it an unmarked body in range instead of leaving the mark as the nearest fallback.
        Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), new Point(12, 0, p.z + 3));
        Player.Teleport(new Vector3(15, 0, p.z));
        float away = State.Time;
        yield return WaitFor(() => State.Time - away >= .6f, "held focus outside the camera");
        CheckMarkers();
        Debug.Log($"G3-03 away={State.PlayerPosition} first={actor.Position} " +
            $"current={Ui.Combat.Targeter.CurrentTargetId} focus={Ui.Combat.Targeter.FocusedTargetId}");
        Assert.AreEqual(first, Ui.Read<ThreatArrows, int>(Arrows, "_heldFocusId"));
        Assert.Greater(marker.transform.up.x, .9f);
        ReadFloor("outside", true, false);
        Player.Teleport(p - p.normalized * 4);
        yield return WaitFor(() => State.Time - away >= 1.2f, "return to focus");
        CheckMarkers();
        Assert.AreEqual(first, Ui.Combat.Targeter.CurrentTargetId);
        Assert.AreEqual(first, Ui.Combat.Targeter.FocusedTargetId);
        ReadFloor("focus", true, false);
        Pause.Pause(PauseReason.Menu);
        Assert.IsTrue(Views.TryGet(first, out var a));
        Assert.IsTrue(Views.TryGet(second, out var b));
        var original = (a.Position, b.Position);

        // Move only the two live views while the simulation is held. Bring them back to
        // their exact registered positions before allowing the next physics step.
        var centre = Player.Position + Vector3.back * 2 + Vector3.right * 4;
        a.transform.position = centre - Vector3.right * .6f;
        b.transform.position = centre + Vector3.right * .6f;
        yield return null;
        CheckMarkers();
        float gap = Vector3.Distance(marker.transform.localPosition, Markers[1].transform.localPosition);
        Assert.Greater(gap, 56 * marker.transform.localScale.x);
        ReadFloor("together", true, false);
        a.transform.position -= Vector3.right * 4;
        b.transform.position -= Vector3.right * 4;
        yield return null;
        CheckMarkers();
        var root = (RectTransform)marker.canvas.rootCanvas.transform;
        Vector2 Project(Vector3 point)
        {
            Vector2 v = Camera.main.WorldToViewportPoint(point + Vector3.up);
            return root.rect.min + Vector2.Scale(v, root.rect.size);
        }
        foreach (var pin in Markers)
        {
            Assert.IsTrue(Views.TryGet(pin.EnemyId, out var view));
            var target = root.TransformPoint(Project(view.Position));
            Assert.Greater(Vector3.Dot(-pin.transform.up, (target - pin.transform.position).normalized), .98f);
            Vector2 location = root.InverseTransformPoint(pin.transform.position);
            Assert.Greater(Vector2.Distance(location, Project(Player.Position)), 60 * pin.transform.localScale.x);
        }
        ReadFloor("close", true, false);
        (a.transform.position, b.transform.position) = original;
        yield return null;
        CheckMarkers();
        Pause.Resume(PauseReason.Menu);
        Assert.IsTrue(Ui.Enemies.Despawn(second));
        Assert.Zero(Markers[1].EnemyId);
        yield return null;
        CheckMarkers();
        Assert.Zero(State.ArenaHuntTarget(1));
        yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "replacement mark");
        CheckMarkers();
        int replacement = State.ArenaHuntTarget(1);
        Assert.AreNotEqual(second, replacement);
        Assert.AreEqual(2, State.EnemiesLeft);
        PierceLive(first);
        yield return null;
        CheckMarkers();
        Assert.Zero(marker.EnemyId);
        Assert.AreEqual(1, State.EnemiesLeft);
        ReadFloor("one-left", true, false);
        PierceLive(replacement);
        yield return WaitFor(() => State.ArenaPhase == ArenaRunPhase.Rest, "Hunt clear");
        yield return _game.Acknowledged();
        CheckMarkers();
        Debug.Log($"G3-03 marks={first},{second} replacement={replacement} pulse={min:F3}..{max:F3} gap={gap:F1}");
    }

    private void Landscape(string tag)
    {
        foreach (int width in new[] { 1080, 1600 })
        {
            Camera.main.aspect = width / 720f;
            BondG5Tests.CapturePanel(Ui.InScene<SkillArc>(), $"hunt-{_label}-{State.ArenaWave}-{tag}-{width}",
                State, true, CheckMarkers, width);
        }
        Camera.main.aspect = 16f / 9;
    }

    private IEnumerator HoldObjective()
    {
        Ui.OpenPause();
        var before = (State.Time, State.ArenaSurvivalRemaining, State.ArenaHuntTarget(0),
            State.ArenaHuntTarget(1), State.ArenaWarnings, State.PlayerPosition, State.ArenaTotals);
        yield return null;
        CheckMarkers();
        BondG5Tests.CapturePanel(Ui.InScene<PausePresenter>(), $"mix-{_label}-{State.ArenaWave}-pause",
            State, true, CheckMarkers);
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
        Assert.AreEqual(before, (State.Time, State.ArenaSurvivalRemaining, State.ArenaHuntTarget(0),
            State.ArenaHuntTarget(1), State.ArenaWarnings, State.PlayerPosition, State.ArenaTotals));
        Ui.Resume();
    }

    private IEnumerator ReopenObjective(int wave, string incident)
    {
        if (!Pause.IsPaused)
            Pause.Pause(PauseReason.Menu);
        CheckFiles(wave);
        Debug.Log($"AR23 interrupted={incident} hero={_hero} wave={wave} time={State.ArenaSurvivalRemaining:F3} " +
            $"first={State.ArenaHuntTarget(0)} second={State.ArenaHuntTarget(1)} alive={Ui.Enemies.LivingCount()} " +
            $"warnings={State.ArenaWarnings} kills={State.ArenaTotals.Kills} xp={_earned}");
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "abandon objective");
        CheckFiles(wave);
        _game = new ArenaJourney();
        yield return _game.Reopen(WatchMixed);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "reopen objective");
        MixedBoundary(wave);
        CheckMarkers();
        NoFeedback();
    }

    private IEnumerator InterruptObjectives(int wave)
    {
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "saved objective");
        MixedBoundary(wave);
        if (_label is "first" or "pair")
        {
            yield return InterruptMixed(wave, "warning");
            yield return Arrival(wave, false);
            if (wave == 7)
            {
                yield return ReopenObjective(wave, "first-body");
                yield return Arrival(wave, false);
                PierceLive(State.ArenaEnemyId(1));
                yield return null;
                Assert.Greater(_earned, 0);
                yield return ReopenObjective(wave, "paid-kill");
                yield return Arrival(wave, false);
                yield return Kite(wave);
            }
            else if (wave == 11)
            {
                yield return WaitFor(() => State.ArenaReleased >= 2, "Elite pressure");
                Ui.Enemies.ApplyGuardPiercingDamage(State.ArenaEnemyId(2), 8, State.Time, Ui.Combat);
                yield return ReopenObjective(wave, "damaged-elite");
            }
            else if (wave == 8)
            {
                Assert.Zero(State.ArenaHuntTarget(0));
                yield return ReopenObjective(wave, "delayed");
                yield return Arrival(wave, false);
                yield return WaitFor(() => State.ArenaHuntTarget(0) > 0, "shooter");
                yield return HoldObjective();
                yield return HuntFocus(wave, 4);
            }
            else
            {
                yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "two live targets");
                CheckMarkers();
                Landscape("pair");
                RecycleTargets();
                yield return ReopenObjective(wave, "two-alive");
                yield return Arrival(wave, false);
                PierceLive(State.ArenaHuntTarget(0));
                yield return null;
                Assert.AreEqual(1, State.EnemiesLeft);
                Assert.Zero(State.ArenaHuntTarget(1));
                yield return ReopenObjective(wave, "one-paid");
                yield return Arrival(wave, false);
                yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "promoted target");
                yield return HuntFocus(wave, 2);
                yield return Arrival(wave, false);
                yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "double kill");
                yield return RetryObjective(wave, true);
            }
        }
        else
        {
            yield return Arrival(wave, false);
            if (wave == 8)
            {
                yield return WaitFor(() => State.ArenaReleased >= 4, "identical Bullfrogs");
                int right = State.ArenaHuntTarget(0);
                int wrong = State.ArenaEnemyId(4);
                Assert.AreEqual(Saved.Plan.Arrivals[0].Id, Saved.Plan.Arrivals[3].Id);
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(right, out var leader));
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(wrong, out var twin));
                var midpoint = (leader.Position + twin.Position).ToUnity() * .5f;
                Player.Teleport(midpoint - midpoint.normalized * 3);
                yield return null;
                CheckMarkers();
                Landscape("identical");
                Assert.IsTrue(leader.IsAlive && twin.IsAlive);
                PierceLive(wrong);
                yield return null;
                Assert.AreEqual(right, State.ArenaHuntTarget(0));
                Assert.Zero(_earned);
                Assert.AreEqual(1, State.EnemiesLeft);
                yield return ReopenObjective(wave, "wrong-twin");
            }
            else
            {
                yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "two marks");
                if (wave == 14)
                {
                    yield return WaitFor(() => State.ArenaReleased == 4, "Hunt Brood");
                    Assert.IsTrue(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(4), out var parent));
                    Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), Point.UnitZ * 5);
                    PierceLive(parent.Id);
                    yield return null;
                    Assert.IsTrue(parent.BroodPending);
                    Assert.AreEqual(2, State.EnemiesLeft);
                    yield return ReopenObjective(wave, "escort-family");
                    yield return Arrival(wave, false);
                    yield return WaitFor(() => State.ArenaHuntTarget(1) > 0, "Jackal again");
                }
                int index = _label == "repeat" ? 1 : 0;
                PierceLive(State.ArenaHuntTarget(index));
                yield return null;
                CheckMarkers();
                Assert.AreEqual(1, State.EnemiesLeft);
                FrameMixed("one-left");
                yield return ReopenObjective(wave, "one-left");
            }
        }
    }

    private void PierceLive(int id) =>
        Ui.Enemies.ApplyGuardPiercingDamage(id, 10000, State.Time, Ui.Combat);

    private IEnumerator HuntFocus(int wave, int ordinal)
    {
        int id = State.ArenaEnemyId(ordinal);
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out var actor));
        Ui.Enemies.ApplyGuardPiercingDamage(id, 4, State.Time, Ui.Combat);
        float hp = actor.Health.Current;
        Assert.Positive(hp);
        Assert.IsTrue(Ui.Enemies.Despawn(id));
        yield return null;
        Assert.Zero(State.ArenaEnemyId(ordinal));
        CheckMarkers();
        yield return ReopenObjective(wave, "repair");
        yield return Arrival(wave, false);
        yield return WaitFor(() => State.ArenaEnemyId(ordinal) > 0, "marked again");
        id = State.ArenaEnemyId(ordinal);
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out actor));
        Ui.Enemies.ApplyGuardPiercingDamage(id, 4, State.Time, Ui.Combat);
        hp = actor.Health.Current;
        float lost = State.Time;
        Assert.IsTrue(Ui.Enemies.Despawn(id));
        yield return null;
        yield return WaitFor(() => State.ArenaEnemyId(ordinal) > 0, "repair placement");
        int fresh = State.ArenaEnemyId(ordinal);
        Assert.AreNotEqual(id, fresh);
        Assert.GreaterOrEqual(State.Time - lost, 1);
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(fresh, out actor));
        Assert.AreEqual(hp, actor.Health.Current);
        Debug.Log($"AR23 repair={wave} ordinal={ordinal} old={id} new={fresh} hp={hp} delay={State.Time - lost:F2}");
        CheckMarkers();
        Landscape("edge");
        var p = actor.Position.ToUnity();
        Player.Teleport(p - p.normalized * 4);
        yield return null;
        yield return null;
        _game.Run.FocusTarget(actor.Position);
        yield return null;
        CheckMarkers();
        Landscape("focus");
        Assert.AreEqual(fresh, Ui.Combat.Targeter.FocusedTargetId);
        yield return WaitFor(() => State.ArenaReleased >= 4, "escort");
        int escort = State.ArenaEnemyId(3);
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(escort, out var guard));
        Player.Teleport(guard.Position.ToUnity() * .75f);
        yield return null;
        _game.Run.FocusTarget(guard.Position);
        yield return null;
        Assert.AreEqual(escort, Ui.Combat.Targeter.FocusedTargetId);
        CheckMarkers();
        FrameMixed("escort-focus");
        yield return ReopenObjective(wave, "focus");
    }

    private IEnumerator Kite(int wave)
    {
        // Only this disposable interruption suppresses firing. Production movement,
        // AI, collision, elapsed time, progression and the disk writer remain live.
        Ui.Combat.Weapon.FireRate.Base = 0;
        Player.Teleport(new Vector3(12, 0, 12));
        float distance = 0;
        var last = Player.Position;
        while (State.ArenaSurvivalRemaining > .15f)
        {
            float t = State.Time - _began;
            var stick = ((int)(t / 3) % 4) switch
            {
                0 => Vector2.left, 1 => Vector2.down, 2 => Vector2.right, _ => Vector2.up
            };
            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick });
            Ui.Combat.Health.Heal(100);
            yield return null;
            distance += Vector3.Distance(last, Player.Position);
            last = Player.Position;
        }
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        Assert.AreEqual(Saved.Totals.Kills, State.ArenaTotals.Kills);
        Assert.Greater(distance, 5);
        Assert.Positive(Ui.Enemies.LivingCount());
        yield return HoldObjective();
        FrameMixed("kite");
        Debug.Log($"AR23 kite={wave} distance={distance:F2} alive={Ui.Enemies.LivingCount()} remaining={State.ArenaSurvivalRemaining:F3}");
        yield return ReopenObjective(wave, "near-expiry");
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(wave, false);
        var summon = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), State.PlayerPosition + Point.UnitZ * 5);
        while (State.ArenaSurvivalRemaining > .2f)
        {
            Ui.Combat.Health.Heal(100);
            yield return null;
        }
        Assert.AreEqual(Saved.Totals.Kills, State.ArenaTotals.Kills);
        Assert.Positive(Ui.Enemies.LivingCount());
        FrameMixed("zero-kill");
        Assert.IsTrue(summon.IsAlive);
        yield return RetryObjective(wave, false);
    }
    private void SenseLiveEnemies(WorldSnapshot world)
    {
        world.EnemyCount = 0;
        foreach (var actor in Ui.Enemies.Registry.Alive)
        {
            ref var sense = ref world.AddEnemy();
            sense.Id = actor.Id;
            sense.Position = actor.Position;
            sense.HasLineOfSight = true;
        }
    }

    private void RecycleTargets()
    {
        // Accelerated simulation through the same session and Unity event subscribers.
        // Keep only the two first claims available, at their real authored pads.
        var pads = new Point[12];
        for (int i = 0; i < 3; i++)
        {
            pads[i] = new Point(i * 9 - 9, 0, 16);
            pads[i + 3] = new Point(16, 0, i * 9 - 9);
            pads[i + 6] = new Point(i * 9 - 9, 0, -16);
            pads[i + 9] = new Point(-16, 0, i * 9 - 9);
        }
        var world = new WorldSnapshot(64)
        {
            PlayerPosition = State.PlayerPosition, Dt = .25f, HostileClaims = ArenaRules.Capacity(State.ArenaWave) - 2,
            SpawnPoints = pads, ClearApproach = (_, _, _) => true
        };
        var sink = _game.Scope.Resolve<IntentBuffer>();
        Ui.Combat.Weapon.FireRate.Base = 0;
        var kills = State.ArenaTotals.Kills;
        for (int index = 0; index < 2; index++)
        {
            int id = State.ArenaHuntTarget(index);
            Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out var agent));
            Assert.IsTrue(Views.TryGet(id, out var view));
            Assert.AreEqual(index == 1, agent.IsElite);
            for (int n = 0; n < 104; n++)
            {
                Assert.IsTrue(Ui.Enemies.Despawn(id));
                Assert.Zero(Markers[index].EnemyId);
                Assert.IsFalse(view.gameObject.activeSelf);
                int old = id;
                for (int frame = 0; id == old || id == 0; frame++)
                {
                    Assert.Less(frame, 12);
                    SenseLiveEnemies(world);
                    sink.Clear();
                    _game.Run.Tick(world);
                    id = State.ArenaHuntTarget(index);
                }
                Assert.Greater(id, old);
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out var replacement));
                Assert.IsTrue(Views.TryGet(id, out var rental));
                Assert.AreSame(agent, replacement);
                Assert.AreSame(view, rental);
                CheckMarkers();
                Assert.AreEqual(kills, State.ArenaTotals.Kills);
            }
            Debug.Log($"AR23 rentals={agent.Spec.Id.Value} elite={agent.IsElite} cycles=104 final={id}");
        }
        sink.Clear();
    }

    private IEnumerator RetryObjective(int wave, bool hunt)
    {
        var writer = Root().Resolve<ArenaSaveWriter>();
        using (File.Open(Live("arena.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (hunt)
            {
                PierceLive(State.ArenaHuntTarget(0));
                PierceLive(State.ArenaHuntTarget(1));
            }
            yield return WaitFor(() => writer.RequiresRetry, "locked objective clear");
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            CheckFiles(wave);
            CheckMarkers();
            Assert.Zero(Views.Count);
            Assert.Zero(Ui.Enemies.LivingCount());
            Assert.Zero(State.ArenaWarnings);
            var held = (State.Time, State.ArenaTotals, State.Level, State.SkillPoints);
            yield return null;
            yield return null;
            Assert.AreEqual(held, (State.Time, State.ArenaTotals, State.Level, State.SkillPoints));
            Assert.IsFalse(_game.Ticker.FinishPractice(true));
        }
        Ui.Click(GameObject.Find("Save feedback/Notice/Retry save").GetComponent<UnityEngine.UI.Button>(),
            "retry objective boundary");
        yield return _game.Acknowledged();
        Assert.AreEqual(ArenaPhase.Rest, Saved.Phase);
        Assert.AreEqual(wave, Saved.Totals.Cleared);
        Assert.AreEqual(hunt ? 664 : 1004, _earned);
        Assert.AreEqual(Saved.Totals.Kills, Saved.Plan.RequiredBefore);
        Debug.Log($"AR23 retry={wave} revision={Saved.Stamp.Revision} kills={Saved.Totals.Kills} earned={_earned} due={Saved.Totals.BaseDue}");
        FrameMixed("retry");
        var rest = Saved;
        CheckCampaign(wave);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave rest");
        _game = new ArenaJourney();
        yield return _game.Reopen(() =>
        {
            WatchMixed();
            _game.Scope.Resolve<DomainEventHub>().Subscribe<ArenaRestStarted>(_ => Pause.Pause(PauseReason.Menu));
        });
        Assert.IsTrue(rest.Matches(Saved));
        Assert.AreEqual(rest.Totals, State.ArenaTotals);
        Assert.AreEqual(rest.Plan.Arrivals, State.FreezeArenaPlan().Arrivals);
        CheckCampaign(wave);
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaWave == wave + 1 && !_game.Writing, "next opening");
        Assert.AreEqual(rest.Plan.Arrivals, Saved.Plan.Arrivals);
        Assert.AreEqual(rest.Plan.Random, Saved.Plan.Random);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "restore control");
        foreach (var name in Slots)
            File.Copy(Copy(wave, name), Live(name), true);
        _game = new ArenaJourney();
        yield return _game.Reopen(WatchMixed);
        MixedBoundary(wave);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator ObjectiveEdges() => MixedDraw("edges");

    private MeshRenderer[] Poses() => Ui.InScene<StageReadout>().gameObject.scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true))
        .Where(r => r.name == "Arena survivor" && r.enabled).ToArray();

    private void NoFeedback()
    {
        Assert.IsEmpty(Poses());
        var hud = Ui.InScene<StageReadout>().GetComponentInParent<SafeAreaFitter>();
        Assert.IsFalse(hud.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Objective complete"));
    }

    private void FinalSnapshot(float seconds)
    {
        _game.Scope.Resolve<IntentBuffer>().Clear();
        var final = new WorldSnapshot(64) { Dt = seconds, PlayerPosition = State.PlayerPosition };
        SenseLiveEnemies(final);
        _game.Run.Tick(final);
        Assert.IsTrue(_game.Run.OpeningRecorder.NeedsCapture);
        _game.Ticker.GetType().GetMethod("SubmitBoundary",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(_game.Ticker, null);
    }

    private IEnumerator ReviewTransition(ArenaObjective objective, int victim = 0)
    {
        NoFeedback();
        float delta = Time.captureDeltaTime;
        float volume = AudioListener.volume;
        AudioListener.volume = 0;
        Time.captureDeltaTime = .05f;
        string tag = "complete-" + objective;
        string message = objective == ArenaObjective.Hunt ? "HUNT COMPLETE" :
            objective == ArenaObjective.Survival ? "SURVIVAL COMPLETE" : null;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        var before = State.ArenaTotals;
        int samples = 0, clears = 0, deaths = 0;
        using var sample = hub.Subscribe<ArenaSurvivorLeaving>(e =>
        {
            Assert.AreNotEqual(victim, e.Id);
            Assert.IsTrue(Views.TryGet(e.Id, out var view) && view.IsBound);
            samples++;
        });
        using var cleared = hub.Subscribe<ArenaWaveCleared>(e =>
        {
            Assert.AreEqual(objective, e.Objective);
            Assert.AreEqual(before.Reached, e.Wave);
            clears++;
        });
        using var died = hub.Subscribe<EnemyDied>(_ => deaths++);
        try
        {
            if (victim != 0)
            {
                Assert.IsTrue(Views.TryGet(victim, out var killed));
                PierceLive(victim);
                Assert.IsTrue(Ui.Read<EnemyHitFeedback, bool>(killed.Feedback, "_dissolving"));
            }
            int living = Ui.Enemies.LivingCount();
            Assert.Positive(living);
            var actor = FirstBody();
            var spec = actor.Spec.Id;
            int id = actor.Id;
            Assert.IsTrue(Views.TryGet(id, out var rental));
            var collider = rental.Body;
            FinalSnapshot(victim == 0 ? .25f : .05f);
            Pause.Pause(PauseReason.Menu);
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            Assert.AreEqual((living, 1, victim == 0 ? 0 : 1), (samples, clears, deaths));
            Assert.AreEqual(before.Kills + deaths, State.ArenaTotals.Kills);
            Assert.AreEqual((0, 0, 0, 0), (Views.Count, Ui.Enemies.Registry.AliveCount,
                State.ArenaWarnings, State.InFlightProjectiles));
            Assert.Zero(_game.Scope.Resolve<TelegraphRings>().Count);
            Assert.AreEqual((-1, -1), (Ui.Combat.Targeter.CurrentTargetId, Ui.Combat.Targeter.FocusedTargetId));
            Assert.IsFalse(Views.TryGetId(collider, out _) || Views.TryGet(id, out _) || rental.IsBound);
            Assert.IsFalse(rental.gameObject.activeSelf);
            Assert.AreEqual(objective == ArenaObjective.Boss ? 6f : 2.5f, State.ArenaRestRemaining);
            float start = State.ArenaTotals.Elapsed;
            float combat = State.ArenaCombatSeconds;
            var totals = State.ArenaTotals;
            yield return _game.Acknowledged();
            yield return null;
            CheckMarkers();
            var chip = Ui.InScene<StageReadout>();
            var banner = Ui.Read<StageReadout, RectTransform>(chip, "_successChip");
            var poses = Poses();
            Assert.AreEqual(living, poses.Length);
            var block = new MaterialPropertyBlock();
            float Alpha(MeshRenderer r)
            {
                r.GetPropertyBlock(block);
                return block.GetColor("_BaseColor").a;
            }
            foreach (var pose in poses)
            {
                Assert.IsNull(pose.GetComponent<Collider>());
                Assert.IsNull(pose.GetComponent<EnemyView>());
                Assert.Positive(pose.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                Assert.AreEqual(1, Alpha(pose), .001f);
            }
            Assert.AreEqual(message != null, banner.gameObject.activeSelf);
            ReadFloor(tag, true, false, message);
            if (objective == ArenaObjective.Hunt)
            {
                // Force the very same rental back into service before the pose expires.
                var positions = poses.Select(p => p.transform.position).ToArray();
                var next = Ui.Enemies.SpawnSummon(spec, Player.Position.ToNum());
                Assert.IsTrue(Views.TryGet(next.Id, out var reused));
                Assert.AreSame(rental, reused);
                Assert.AreNotEqual(id, next.Id);
                Assert.IsTrue(reused.Body.enabled);
                Assert.IsTrue(Ui.Enemies.Despawn(next.Id));
                CollectionAssert.AreEqual(positions, poses.Select(p => p.transform.position));
            }
            foreach (float at in new[] { .15f, .30f, .35f, 1.15f, 1.20f })
            {
                Pause.Resume(PauseReason.Menu);
                yield return WaitFor(() => State.ArenaTotals.Elapsed - start >= at - .001f, "rest " + at);
                Pause.Pause(PauseReason.Menu);
                yield return null;
                float age = State.ArenaTotals.Elapsed - start;
                Assert.AreEqual(at, age, .001f);
                Assert.AreEqual(combat, State.ArenaCombatSeconds);
                Assert.AreEqual(totals.Kills, State.ArenaTotals.Kills);
                Assert.AreEqual(totals.BaseDue, State.ArenaTotals.BaseDue);
                Assert.AreEqual(message != null && at < 1.2f, banner.gameObject.activeSelf);
                int active = Poses().Length;
                float alpha = active > 0 ? Alpha(poses[0]) : 0;
                Debug.Log($"G3-04 {objective} living={living} +{age:F4} poses={active} alpha={alpha:F4} " +
                    $"banner={banner.gameObject.activeSelf} rest={State.ArenaRestRemaining:F3} next={State.ArenaObjective} " +
                    $"hp={State.PlayerHp} recovery={State.ArenaBossRecovery} xp={_earned} kills={totals.Kills} due={totals.BaseDue}");
                Assert.AreEqual(at < .35f ? living : 0, active);
                Assert.AreEqual(Mathf.Max(0, 1 - at / .35f), alpha, .001f);
                if (at == .15f)
                {
                    yield return null;
                    yield return null;
                    Assert.AreEqual(age, State.ArenaTotals.Elapsed - start);
                    Assert.AreEqual(alpha, Alpha(poses[0]));
                    ReadFloor(tag + "-fade", true, false, message);
                }
                if (at == 1.2f)
                    ReadFloor(tag + "-rest", true, false);
            }
            Assert.AreEqual(1, clears);
            NoFeedback();
            Pause.Resume(PauseReason.Menu);
        }
        finally
        {
            Time.captureDeltaTime = delta;
            AudioListener.volume = volume;
        }
    }

    private IEnumerator EdgeOpening(int wave)
    {
        foreach (var name in Slots)
            File.Copy(Copy(wave, name), Live(name), true);
        _game = new ArenaJourney();
        yield return _game.Reopen(WatchMixed);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "edge opening");
        MixedBoundary(wave);
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(wave, false);
    }

    private int Fill(int count)
    {
        int last = 0;
        while (Ui.Enemies.LivingCount() < count)
            last = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), new Point(-12, 0, 10)).Id;
        return last;
    }

    private IEnumerator ReplayEdges()
    {
        _restored = true;
        yield return PersistedRest(8);
        yield return EdgeOpening(8);
        yield return WaitFor(() => State.ArenaHuntTarget(0) > 0 && State.ArenaReleased >= 4, "Hunt escorts");
        // Bring the whole group into the phone crop, keeping the real rentals and mark.
        for (int i = 1; i <= 4; i++)
        {
            Assert.IsTrue(Views.TryGet(State.ArenaEnemyId(i), out var view));
            view.transform.position = Player.Position + new Vector3((i - 2.5f) * 3, 0, 3);
        }
        yield return null;
        yield return ReviewTransition(ArenaObjective.Hunt, State.ArenaHuntTarget(0));
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave Hunt rest");
        yield return EdgeOpening(8);
        Fill(ArenaRules.Capacity(8));
        float first = State.Time;
        while (State.Time < first + 2)
            yield return null;
        Assert.AreEqual(1, State.ArenaReleased);
        Assert.Zero(State.ArenaHuntTarget(0));
        yield return ReopenObjective(8, "blocked-summons");
        yield return Arrival(8, false);
        yield return WaitFor(() => State.ArenaHuntTarget(0) > 0, "Jackal");
        int id = State.ArenaHuntTarget(0);
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out var marked));
        marked.Health.SetExternalInvulnerable(true);
        PierceLive(id);
        Assert.IsTrue(marked.IsAlive);
        CheckMarkers();
        yield return ReopenObjective(8, "protected");
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(8, false);
        yield return WaitFor(() => State.ArenaHuntTarget(0) > 0, "Jackal rental");
        yield return CompareRentals();
        yield return ReopenObjective(8, "unmarked-rental");
        yield return Arrival(8, false);
        yield return WaitFor(() => State.ArenaHuntTarget(0) > 0, "last target");
        yield return SettleEdge(false);
        yield return EdgeOpening(8);
        yield return SettleEdge(true);

        yield return EdgeOpening(9);
        yield return WaitFor(() => State.ArenaReleased == 4, "Survival Brood");
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(4), out var parent));
        PierceLive(parent.Id);
        yield return null;
        Assert.IsTrue(parent.BroodPending);
        yield return ReopenObjective(9, "pending-split");
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(9, false);
        yield return WaitFor(() => State.ArenaReleased == 4, "first group");
        Fill(ArenaRules.Capacity(9));
        while (State.ArenaSurvivalRemaining > 12.5f)
        {
            Ui.Combat.Health.Heal(100);
            yield return null;
        }
        Assert.AreEqual(4, State.ArenaReleased);
        Assert.Zero(State.ArenaWarnings);
        // Stress the hard registry limit only while held, without simulating an
        // over-cap encounter or asking the director to create an illegal plan.
        Pause.Pause(PauseReason.Menu);
        Fill(Ui.Enemies.Registry.Capacity);
        Assert.AreEqual(Ui.Enemies.Registry.Capacity, Ui.Enemies.Registry.AliveCount);
        yield return ReopenObjective(9, "full-midway");
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(9, false);
        yield return DelayUntilLastStep();
        yield return SettleEdge(false);
        yield return EdgeOpening(9);
        yield return SettleEdge(true);
        yield return EdgeOpening(9);
        PierceLive(State.ArenaEnemyId(1));
        yield return null;
        float paid = _earned;
        Assert.That(paid, Is.InRange(1f, 736f));
        while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time - _began < 26)
        {
            Ui.Combat.Health.Heal(100);
            yield return null;
        }
        yield return _game.Acknowledged();
        Assert.AreEqual(9, Saved.Totals.Cleared);
        Assert.AreEqual(45, Saved.Totals.Kills);
        Assert.AreEqual(1473, _earned);
        Debug.Log($"AR23 partial=9 kills=1 paid={paid} expiry={_earned - paid} due={Saved.Totals.BaseDue}");
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave partial clear");
        yield return EdgeOpening(9);
        yield return DelayUntilLastStep();
        CheckFiles(9);
        FrameMixed("cancel");
        yield return ReopenObjective(9, "last-step");
        Ui.Combat.Weapon.FireRate.Base = 0;
        yield return Arrival(9, false);
        yield return DelayUntilLastStep();
        int releases = _materialized;
        FrameMixed("reserved");
        // Overshoot on purpose. The ordinary ticker clamps its delta below the
        // remaining warning time, so supply just the final snapshot directly.
        yield return ReviewTransition(ArenaObjective.Survival);
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.Zero(State.ArenaWarnings);
        Assert.Zero(Ui.Enemies.LivingCount());
        Assert.AreEqual(releases, _materialized);
        Assert.AreEqual(9, Saved.Totals.Cleared);
        Assert.AreEqual(1473, _earned);
        FrameMixed("cancelled");
        CheckCampaign(9);
        Debug.Log($"AR23 cancelled=9 released={releases} earned={_earned} next={Saved.Plan.Objective}");
        Assert.IsTrue(_game.Ticker.FinishPractice(true));
        yield return _game.Acknowledged();
        Assert.AreEqual(500 + State.ArenaTotals.BaseDue, _game.Settle());
        yield return _game.Home(true);
        yield return _game.ContinueCampaign();
        yield return null;
        Assert.IsEmpty(Ui.InScene<SkillArc>().GetComponentInParent<Canvas>().rootCanvas
            .GetComponentsInChildren<HuntMarker>(true));
        BondG5Tests.CapturePanel(Ui.InScene<SkillArc>(), "edge-jungle", null, true);
    }

    private IEnumerator CompareRentals()
    {
        // Recreate a tight formation on the real floor while held. The extra Jackals
        // are controlled rentals and never enter a simulated step or score a kill.
        Pause.Pause(PauseReason.Menu);
        int id = State.ArenaHuntTarget(0);
        Assert.IsTrue(Views.TryGet(id, out var view));
        Assert.IsTrue(Ui.Enemies.Registry.TryGet(id, out var marked));
        var spec = marked.Spec.Id;
        var centre = Player.Position + Vector3.forward * 3;
        view.transform.position = centre + Vector3.left * 2;
        Ui.Enemies.SpawnSummon(spec, (centre + Vector3.right * 2).ToNum());
        yield return null;
        Landscape("same-spec");
        Assert.IsTrue(Ui.Enemies.Despawn(id));
        CheckMarkers();
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var ordinary = (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[]
            { spec, (centre + Vector3.left * 2).ToNum(), 0, 0, 8, false, Growth(8) });
        Assert.AreSame(marked, ordinary);
        Assert.IsTrue(Views.TryGet(ordinary.Id, out var reused));
        Assert.AreSame(view, reused);
        Assert.IsFalse(ordinary.IsSummon || ordinary.IsElite);
        yield return null;
        CheckMarkers();
        Assert.Zero(State.ArenaHuntTarget(0));
        Assert.AreEqual(1, State.EnemiesLeft);
        Assert.Zero(_earned);
        Assert.AreEqual(Saved.Totals.Kills, State.ArenaTotals.Kills);
        FrameMixed("ordinary-reuse");
    }

    private IEnumerator DelayUntilLastStep()
    {
        yield return WaitFor(() => State.ArenaReleased == 4, "hold last two pulses");
        int extra = Fill(ArenaRules.Capacity(9));
        while (State.ArenaSurvivalRemaining > 1.18f)
        {
            Ui.Combat.Health.Heal(100);
            yield return null;
        }
        Assert.IsTrue(Ui.Enemies.Despawn(extra));
        yield return null;
        Assert.Positive(State.ArenaWarnings);
        while (State.ArenaSurvivalRemaining > .2f)
        {
            Ui.Combat.Health.Heal(100);
            yield return null;
        }
        Assert.Positive(State.ArenaWarnings);
    }

    private IEnumerator SettleEdge(bool finish)
    {
        var before = Saved.Totals;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        int clears = 0, samples = 0, retired = 0;
        hub.Subscribe<ArenaWaveCleared>(_ => clears++);
        hub.Subscribe<ArenaSurvivorLeaving>(_ => samples++);
        hub.Subscribe<ArenaWorldRetired>(_ => retired++);
        if (finish)
        {
            Assert.IsFalse(_game.Ticker.FinishPractice(true));
            Ui.OpenPause();
            Assert.IsFalse(_game.Ticker.FinishPractice(false));
            Assert.IsTrue(_game.Ticker.FinishPractice(true));
        }
        else if (State.ArenaObjective == ArenaObjective.Survival)
        {
            // Let the real ticker handle both terminal input shutdown and the save.
            while (State.ArenaSurvivalRemaining > .05001f)
                yield return null;
            float left = State.ArenaSurvivalRemaining;
            Assert.That(left, Is.InRange(.001f, .05f));
            Assert.IsTrue(Ui.Combat.Health.ApplyPulse(State.PlayerMaxHp * 2, State.Time).Killed);
            float combat = State.ArenaCombatSeconds;
            yield return null;
            float step = State.ArenaCombatSeconds - combat;
            Assert.GreaterOrEqual(step + .00001f, left);
            Assert.Zero(_earned);
            Debug.Log($"G3-04 lethal expiry left={left:F4} dt={step:F4} xp={_earned}");
        }
        else
        {
            PierceLive(State.ArenaHuntTarget(0));
            Ui.Combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
        }
        yield return WaitFor(() => !_game.Run.IsRunning, "objective terminal");
        yield return _game.Acknowledged();
        Assert.AreEqual((0, 0, 1), (clears, samples, retired));
        NoFeedback();
        Assert.AreEqual(finish ? ArenaOutcome.Finish : ArenaOutcome.Death, State.ArenaOutcome);
        Assert.IsTrue(Markers.All(m => m.EnemyId == 0 && !m.gameObject.activeSelf));
        Assert.AreEqual(before.Cleared, State.ArenaTotals.Cleared);
        Assert.AreEqual(before.BaseDue, State.ArenaTotals.BaseDue);
        Assert.AreEqual(500 + before.BaseDue, _game.Settle());
        Debug.Log($"AR23 terminal={State.ArenaOutcome} wave={before.Reached} due={before.BaseDue}");
        var banner = Ui.InScene<StageReadout>();
        yield return _game.Home(true);
        Assert.IsTrue(banner == null);
    }

    private IEnumerator PersistedRest(int wave)
    {
        foreach (var name in Slots)
            File.Copy(Copy(-wave, name), Live(name), true);
        _game = new ArenaJourney();
        yield return _game.Reopen(() =>
        {
            WatchMixed();
            _game.Scope.Resolve<DomainEventHub>().Subscribe<ArenaRestStarted>(_ => Pause.Pause(PauseReason.Menu));
        });
        CheckFiles(-wave);
        NoFeedback();
        var rest = Saved;
        Assert.AreEqual(rest.Totals, State.ArenaTotals);
        Assert.AreEqual(rest.Plan.Arrivals, State.FreezeArenaPlan().Arrivals);
        Assert.AreEqual(rest.Plan.Random, _game.Scope.Resolve<Soulvail.Core.Ports.IRandom>().Capture());
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaWave == wave + 1 && !_game.Writing, "admit after interrupted rest");
        Assert.AreEqual(rest.Plan.Arrivals, Saved.Plan.Arrivals);
        Assert.AreEqual(rest.Plan.Random, Saved.Plan.Random);
        Assert.AreEqual(rest.Totals.Kills, Saved.Totals.Kills);
        CheckCampaign(wave);
        Debug.Log($"AR23 rest={wave} revision={rest.Stamp.Revision} next={Saved.Plan.Objective} due={rest.Totals.BaseDue}");
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave reopened rest");
    }
}
#endif
