#if UNITY_EDITOR
using System;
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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private int _placed, _shattered, _native;
    private readonly Vector3[] _rocks = new Vector3[2];
    private DuneclawArmed? _lock;
    private DuneclawImpact? _impact;
    private DuneclawView _lastDune;
    private int _support;

    private void WatchSolo()
    {
        Observe();
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<ArenaWaveStarted>(_ =>
        {
            _placed = _shattered = _native = _support = 0;
            _lock = null;
            _impact = null;
        });
        hub.Subscribe<DuneclawSlabPlaced>(e => _rocks[_placed++] = e.Position.ToUnity());
        hub.Subscribe<DuneclawSlabShattered>(_ => _shattered++);
        hub.Subscribe<DuneclawArmed>(e => _lock = e);
        hub.Subscribe<DuneclawImpact>(e => _impact = e);
        hub.Subscribe<EnemySpawned>(e =>
        {
            if (State.ArenaWave % 5 != 0)
                return;
            if (e.SpecId.Value == "enemy.scorpling")
                _native++;
            else if (e.SpecId.Value is not ("enemy.croaker" or "enemy.duneclaw"))
            {
                _support++;
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(1), out var body));
                Assert.IsFalse(((BossBehaviour)body.Behaviour).IsInBeat);
                Debug.Log($"AR26 W{State.ArenaWave} support={e.SpecId} time={State.Time:F2}");
            }
        });
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator SoloSequence()
    {
        _hero = "ranger";
        _path = null;
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        _game = new ArenaJourney();
        _lastDune = null;
        Time.captureDeltaTime = .1f;
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        var pass = Environment.GetEnvironmentVariable("AR26_PASS");
        _directory = pass is "read" or "write" ? Environment.GetEnvironmentVariable("AR26_DIR") :
            Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _restored = pass == "read";
        try
        {
            if (_restored)
                yield return LoadBoot(PlayerProfile.Default);
            else
            {
                var hero = new ContentId("character.ranger");
                yield return _game.Begin(hero);
                yield return _game.Start(hero, 1, WatchSolo);
            }
            for (int wave = 1; wave <= 25; wave++)
            {
                if (_restored)
                {
                    if (wave < 15 || wave % 5 != 0)
                        continue;
                    foreach (var name in Slots)
                        File.Copy(Copy(wave, name), Live(name), true);
                    _game = new ArenaJourney();
                    _lastDune = null;
                    yield return _game.Reopen(WatchSolo);
                    if (wave == 15)
                    {
                        yield return Arrival(wave, false);
                        Player.Teleport(FirstBody().Position.ToUnity() - Vector3.forward * 3);
                        yield return WaitFor(() => State.ArenaWarnings > 0, "interrupt with active slabs and support");
                        Assert.AreEqual(2, _placed);
                        Pause.Pause(PauseReason.Menu);
                        CheckFiles(wave);
                        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                        yield return WaitFor(MenuReady, "abandon live solo");
                        _game = new ArenaJourney();
                        yield return _game.Reopen(WatchSolo);
                    }
                }
                yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "solo opening " + wave);
                Assert.AreEqual(wave, State.ArenaWave);
                if (!_restored)
                    _game.RecordBoundary();
                if (wave % 5 == 0)
                {
                    Time.captureDeltaTime = .05f;
                    yield return ExerciseSolo(wave);
                    Time.captureDeltaTime = .1f;
                }
                else
                {
                    Pause.Resume(PauseReason.Menu);
                    if (wave % 5 == 1 && wave > 1)
                    {
                        Assert.AreEqual(0, Views.Count);
                        ReadFloor("clean" + wave);
                    }
                    float start = State.Time;
                    while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time < start + 75)
                    {
                        if (FirstBody() is EnemyAgent foe)
                            PierceLive(foe.Id);
                        Ui.Combat.Health.Heal(100);
                        yield return null;
                    }
                    Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
                    yield return _game.Acknowledged();
                    _game.RecordBoundary();
                }
                if (_restored)
                {
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "leave replay");
                }
                else
                    Player.Teleport(new Vector3(0, 0, -7));
            }
        }
        finally
        {
            if (pass is not ("read" or "write"))
                foreach (string file in Directory.GetFiles(_directory))
                    File.Delete(file);
        }
    }

    private IEnumerator ExerciseSolo(int wave)
    {
        MixedBoundary(wave);
        var opening = Saved;
        float start = State.Time;
        yield return Arrival(wave, !_restored);
        var boss = FirstBody();
        var controller = (BossBehaviour)boss.Behaviour;
        var hud = Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar");
        Assert.AreEqual((3, 1f, 1), (hud.SegmentCount, hud.Fraction, State.EnemiesLeft));
        Assert.IsTrue(Views.TryGet(boss.Id, out var owner));
        var view = owner.GetComponent<DuneclawView>();
        if (wave % 10 == 5)
        {
            Assert.NotNull(view);
            if (_lastDune != null)
                Assert.AreSame(_lastDune, view);
            _lastDune = view;
            Assert.AreEqual(2, _placed);
            var slabs = Ui.Read<DuneclawView, Transform[]>(view, "_slabs");
            foreach (var tile in slabs)
            {
                Assert.IsTrue(tile.gameObject.activeInHierarchy);
                Assert.IsEmpty(tile.GetComponentsInChildren<Collider>(true));
                Assert.IsEmpty(tile.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true));
            }
            yield return Bait(wave, boss, view);
        }
        else
        {
            Assert.IsNull(view);
            Player.Teleport(boss.Position.ToUnity() - Vector3.forward * 4);
        }
        if (wave >= 15)
        {
            yield return WaitFor(() => State.ArenaWarnings > 0 || _support > 0, "delayed support");
            ReadFloor("supportCue" + wave);
            yield return WaitFor(() => _support > 0, "live escort");
            Assert.AreEqual(1, State.EnemiesLeft);
            ReadFloor("support" + wave);
        }
        if (view != null)
        {
            float hp = boss.Health.Current;
            if (hp > 650)
                Ui.Enemies.ApplyGuardPiercingDamage(boss.Id, hp - 650, State.Time, Ui.Combat);
            yield return WaitFor(() => controller.IsInBeat, "native beat");
            Assert.AreEqual((1, true, 3), (controller.Phase, hud.IsInBeat, _native));
            ReadFloor("brood" + wave);
            yield return WaitFor(() => !controller.IsInBeat, "resume");
        }
        if (wave == 25)
        {
            yield return WaitFor(() => _support == 4, "re-warn the final escorts after the beat");
            float released = State.Time;
            yield return WaitFor(() => State.Time >= released + 2, "escort approach");
            ReadFloor("pressure25");
        }
        Assert.IsTrue(boss.IsAlive);
        if (controller.IsInBeat)
            yield return WaitFor(() => !controller.IsInBeat, "release");
        Assert.AreEqual(wave switch { 15 => 2, 20 => 1, 25 => 4, _ => 0 }, _support);
        if (wave == 20)
            Assert.AreEqual(1, State.ArenaWarnings);
        long before = State.ArenaTotals.Kills;
        Debug.Log($"AR26 W{wave} restored={_restored} seconds={State.Time - start:F2} support={_support} " +
            $"brood={_native} alive={Views.Count} pending={State.ArenaWarnings} hp={State.PlayerHp:F2}");
        PierceLive(boss.Id);
        yield return WaitFor(() => State.ArenaPhase == ArenaRunPhase.Rest && !_game.Writing, "boss recovery");
        Assert.AreEqual((0, 0, false, before + 1, wave / 5),
            (Views.Count, State.ArenaWarnings, hud.IsShown, State.ArenaTotals.Kills, State.ArenaTotals.Bosses));
        if (view != null)
        {
            Assert.IsFalse(view.IsShowing);
            foreach (var slab in Ui.Read<DuneclawView, Transform[]>(view, "_slabs"))
                Assert.IsFalse(slab.gameObject.activeSelf);
        }
        ReadFloor("rest" + wave);
        CheckCampaign(wave);
        _game.RecordBoundary();
        var next = Saved.Plan;
        var key = Copy(wave, "next");
        string facts = $"{next.Wave}/{next.Random.Spawn}/{next.RecentBosses.Single()}/{Recipe(next)}";
        if (_restored)
            Assert.AreEqual(File.ReadAllText(key), facts);
        else
            File.WriteAllText(key, facts);
    }

    private IEnumerator Bait(int wave, EnemyAgent boss, DuneclawView view)
    {
        bool bait = wave != 15;
        Player.Teleport(boss.Position.ToUnity() - Vector3.forward * 2.8f);
        yield return WaitFor(() => _lock?.Move == DuneclawMove.Sweep, "sweep");
        float armed = State.Time;
        yield return WaitFor(() => State.Time >= armed + .3f, "sweep reaction");
        Assert.IsTrue(view.IsShowing);
        ReadFloor("sweep" + wave, wave == 5);
        // Spend the movement skill during sweep. Set up a fresh target before the
        // slam commits, then walk out using the real pointer path on cooldown.
        var roll = Ui.InScene<SkillButton>().gameObject;
        var press = new PointerEventData(EventSystem.current) { pointerId = 25 };
        Assert.IsTrue(ExecuteEvents.Execute(roll, press, ExecuteEvents.pointerDownHandler));
        yield return null;
        Assert.IsTrue(ExecuteEvents.Execute(roll, press, ExecuteEvents.pointerUpHandler));
        yield return WaitFor(() => State.MovementSkillReadyCharges == 0, "touch roll");
        yield return WaitFor(() => _impact?.Move == DuneclawMove.Sweep && !Ui.Combat.Charge.IsActive, "sweep recovery");
        Assert.AreEqual(.8f, _impact.Value.RecoverySeconds);
        var target = bait ? _rocks[0] : boss.Position.ToUnity() - Vector3.forward * 3.5f;
        Player.Teleport(target);
        yield return WaitFor(() => _lock?.Move == DuneclawMove.Slam, "slam");
        Assert.IsFalse(Ui.Combat.Charge.IsReady);
        Assert.Less(Vector3.Distance(_lock.Value.Target.ToUnity(), target), .3f);
        float locked = State.Time;
        Ui.OpenPause();
        yield return null;
        Ui.OpenSkills();
        yield return null;
        Ui.CloseSkills();
        Assert.AreEqual(locked, State.Time);
        Assert.IsTrue(view.IsShowing);
        Ui.Resume();
        yield return WaitFor(() => State.Time >= locked + .25f, "slam reaction");
        ReadFloor("slam" + wave, wave == 15);
        var stick = Ui.InScene<FloatingStick>();
        var finger = new PointerEventData(EventSystem.current) { pointerId = 26 };
        var knob = Ui.Read<FloatingStick, RectTransform>(stick, "_knob");
        finger.position = RectTransformUtility.WorldToScreenPoint(null, knob.position);
        stick.OnPointerDown(finger);
        finger.position += Vector2.up * 80 * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnDrag(finger);
        float hp = State.PlayerHp;
        yield return WaitFor(() => _impact?.Move == DuneclawMove.Slam, "pinned");
        stick.OnPointerUp(finger);
        Assert.Greater(Vector3.Distance(Player.Position, target), 1.5f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual((bait ? 1 : 0, bait ? 3f : 2f), (_shattered, _impact.Value.RecoverySeconds));
        yield return WaitFor(() => view.State == "Pinned", "visible pin");
        ReadFloor("pinned" + wave);
        Debug.Log($"AR26 W{wave} bait={bait} recovery={_impact.Value.RecoverySeconds} walk={Vector3.Distance(Player.Position, target):F2}");
    }
}
#endif
