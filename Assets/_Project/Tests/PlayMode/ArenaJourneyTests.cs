#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class ArenaJourneyTests
{
    private static readonly string[] Heroes = { "ranger", "beastmaster", "dervish" };
    private ArenaJourney _game;
    private AxeMasterCampaignDriver Ui => _game.Controls;
    private RunState State => _game.State;
    private Gamepad _pad;
    private string _hero, _label;
    private float _scale, _capture, _elapsed, _hurt, _preKill, _xp, _warning, _cast, _pause, _travel;
    private Vector3 _marker;
    private Vector2 _sidestep;
    private int _attacks, _skills, _hops, _lashes, _phases, _ends, _move, _legacy;
    private readonly HashSet<string> _frames = new();
    private Text _readout;
    private SkillArc _arc;
    private BossBarView _bar;
    private bool _confirming, _sand;
    private int _brood, _slabs;
    private float _armedAt;
    private DuneclawMove _tell;
    private bool _armed;
    private Soulvail.Game.Views.DuneclawView _sandView;

    [UnitySetUp]
    public IEnumerator Setup()
    {
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _game = new ArenaJourney();
        _sand = false;
        _pad = InputSystem.AddDevice<Gamepad>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.captureDeltaTime = _capture;
        InputSystem.RemoveDevice(_pad);
        Assert.IsTrue(Directory.Exists(Path.Combine(Application.persistentDataPath, SaveShelter.FolderName)));
        File.Delete(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName));
        yield return RestoreMenu(_scale);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore boot");
    }

    private void Trace(string edge)
    {
        var t = State.ArenaTotals;
        Debug.Log($"G1 {_hero} {_label} {edge} seed={State.Seed} t={t.Elapsed:F3} combat={State.ArenaCombatSeconds:F3} " +
            $"w={t.Reached}/{t.Cleared} kills={t.Kills}/{t.Bosses} damage={t.Damage:F2} hurt={_hurt:F2} " +
            $"hp={State.PlayerHp:F3}/{State.PlayerMaxHp:F3} xp={_xp}/{State.Xp:R} lvl={State.Level} " +
            $"bank={State.SkillPoints} due={t.BaseDue} shots={_attacks} skills={_skills} move={_travel:F1} " +
            $"hop={_hops} lash={_lashes} phases={_phases} paused={_pause:F3}");
    }

    private void Observe()
    {
        _elapsed = _hurt = _preKill = _xp = _pause = _travel = _warning = 0;
        _attacks = _skills = _hops = _lashes = _phases = _ends = _move = _legacy = 0;
        _frames.Clear();
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<RunEnded>(_ => _ends++);
        hub.Subscribe<StageCleared>(_ => _legacy++);
        hub.Subscribe<ModeFinished>(_ => _legacy++);
        hub.Subscribe<ShardsAwarded>(_ => _legacy++);
        hub.Subscribe<RunSnapshotTaken>(_ => _legacy++);
        hub.Subscribe<XpChanged>(e => _xp += e.Gained);
        hub.Subscribe<PlayerDamaged>(e => _hurt += e.ToHp);
        hub.Subscribe<PlayerAttacked>(_ => _attacks++);
        hub.Subscribe<CrescentStarted>(_ => _attacks++);
        hub.Subscribe<SkillCast>(_ => _skills++);
        hub.Subscribe<ArenaWarning>(e =>
        {
            if (State.ArenaWave != 5 || e.Progress != 0)
                return;
            _warning = State.Time;
            _marker = e.Position.ToUnity();
            Trace($"warn {e.Position}");
        });
        hub.Subscribe<ArenaWaveStarted>(e =>
        {
            _elapsed = State.ArenaCombatSeconds;
            Trace("admit");
        });
        hub.Subscribe<ArenaWaveCleared>(e =>
        {
            Trace($"clear duration={State.ArenaCombatSeconds - _elapsed:F3} before={_preKill:F3} recovery={State.ArenaBossRecovery:F3}");
            Assert.AreEqual(new[] { 81, 211, 524, 999, 1417, 2209 }[e.Wave - 1], _xp);
            Assert.AreEqual(new[] { 3, 5, 8, 11, 13, 16 }[e.Wave - 1], State.Level);
            Assert.AreEqual(State.Level - 1, State.SkillPoints + State.TakenNodeCount);
        });
        hub.Subscribe<BossPhaseChanged>(e =>
        {
            _armed = false;
            Assert.AreEqual(State.ArenaEnemyId(1), e.EnemyId);
            Assert.AreEqual(_phases++, e.Phase);
            Assert.AreEqual(3, e.OfPhases);
            Assert.GreaterOrEqual(State.Time - _warning, 1.3999f);
            Trace("phase" + e.Phase);
        });
        hub.Subscribe<DuneclawSlabPlaced>(e =>
        {
            _slabs++;
            Trace($"slab {e.Slot} {e.Position}");
        });
        hub.Subscribe<DuneclawArmed>(e =>
        {
            _armed = true;
            _armedAt = State.Time;
            _tell = e.Move;
            Trace($"arm {e.Move}");
        });
        hub.Subscribe<DuneclawImpact>(e =>
        {
            _armed = false;
            Trace($"impact {e.Move} recovery={e.RecoverySeconds}");
        });
        hub.Subscribe<EnemySpawned>(e =>
        {
            if (e.SpecId.Value == "enemy.scorpling" && State.ArenaWave == 5)
                _brood++;
        });
        hub.Subscribe<EnemyTelegraph>(e =>
        {
            if (State.ArenaWave != 5)
                return;
            _cast = State.Time;
            var at = State.PlayerPosition;
            var delta = Nearest().Position - at;
            _sidestep = new Vector2(-delta.Z, delta.X).normalized;
            if (_sidestep == Vector2.zero)
                _sidestep = Vector2.right;
            if (Vector2.Dot(_sidestep, new Vector2(at.X, at.Z)) > 0)
                _sidestep = -_sidestep;
            _move = e.Move;
            if (e.Move == CroakerBehaviour.SlamMove)
                _hops++;
            if (e.Move == CroakerBehaviour.LashMove)
                _lashes++;
            Trace($"tell={e.Move} at={State.PlayerPosition}");
        });
        hub.Subscribe<EnemyDied>(e =>
        {
            if (State.ArenaWave == 5 && e.Id == State.ArenaEnemyId(1))
            {
                _preKill = State.PlayerHp;
                Trace("boss death");
            }
        });
    }

    private IEnumerator Launch(string label, int seed = 9)
    {
        _label = label;
        Move(Vector2.zero);
        yield return _game.Start(new ContentId("character." + _hero), seed, Observe);
        _arc = Ui.InScene<SkillArc>();
        _bar = Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar");
        Assert.IsFalse(_bar.IsShown);
        var parent = _arc.GetComponentInParent<Canvas>().rootCanvas;
        var panel = new GameObject("G1 development only", typeof(RectTransform), typeof(Text), typeof(Outline));
        panel.transform.SetParent(parent.transform, false);
        _readout = panel.GetComponent<Text>();
        _readout.font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        _readout.raycastTarget = false;
        _readout.alignment = TextAnchor.MiddleCenter;
        _readout.resizeTextForBestFit = true;
        _readout.resizeTextMaxSize = 38;
        var rect = _readout.rectTransform;
        rect.anchorMin = new Vector2(.24f, .02f);
        rect.anchorMax = new Vector2(.76f, .10f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        if (label == "review")
        {
            // Keep the keyboard confirmation readable above Pause.
            var overlay = panel.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = short.MaxValue;
            _confirming = false;
        }
        Camera.main.aspect = 16f / 9;
    }

    private void Capture(string name, Component panel = null)
    {
        if (!_frames.Add(name) || _label != "win" && _label != "dune" && name != "defeat" && name != "paid" && name != "fresh" && name != "last" && _label != "corner")
            return;
        BondG5Tests.CapturePanel(panel ?? _arc, $"{_hero}-{_label}-{name}", State, true);
    }

    private void Move(Vector2 stick, bool dash = false) =>
        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick }.WithButton(GamepadButton.South, dash));

    private EnemyAgent Nearest()
    {
        EnemyAgent nearest = null;
        float min = float.MaxValue;
        foreach (var enemy in Ui.Enemies.Registry.Alive)
        {
            if (!enemy.IsAlive)
                continue;
            float d = (enemy.Position - State.PlayerPosition).LengthSquared();
            if (d >= min)
                continue;
            nearest = enemy;
            min = d;
        }
        return nearest;
    }

    private IEnumerator Choose()
    {
        var before = Time.realtimeSinceStartup;
        var id = new ContentId(_hero switch
        {
            "ranger" => "path.ranger.marksman",
            "beastmaster" => "path.axe-master",
            _ => "path.bladedancer"
        });
        Assert.IsTrue(State.IsPathChoiceOpen);
        var panel = Ui.InScene<TreeViewPresenter>();
        var cards = Ui.Read<TreeViewPresenter, PathCardsView>(panel, "_pathCards");
        Ui.OpenTree();
        Ui.Click(cards.Card(State.Character.PathIds.ToList().IndexOf(id)), "preview at 11");
        yield return null;
        Capture("choice", panel);
        int points = State.SkillPoints;
        Ui.Click(Ui.Read<PathCardsView, Button>(cards, "_choose"), "free specialization");
        Assert.AreEqual((id, points), (State.PathId, State.SkillPoints));
        var skill = Root().Resolve<ContentCatalog>().Path(id).Skills[0].Ranks;
        Ui.Learn(skill, Math.Min(points, skill.TierCount));
        yield return null;
        Capture("ranks", panel);
        Ui.CloseTree();
        Ui.Resume();
        _pause += Time.realtimeSinceStartup - before;
        Trace($"choiceWall={Time.realtimeSinceStartup - before:F3} path={id} bought={string.Join(",", State.TakenNodeIds)}");
    }

    private IEnumerator Freeze(string label)
    {
        float before = Time.realtimeSinceStartup;
        var scope = LifetimeScope.Find<RunScope>();
        var gate = _game.Scope.Resolve<RunPause>();
        var tree = Ui.InScene<TreeViewPresenter>();
        var pause = Ui.InScene<PausePresenter>();
        var skills = Ui.InScene<SkillsPresenter>();
        var enemy = Nearest();
        object Frozen() => (State.Time, State.ArenaTotals, State.PlayerPosition, State.PlayerHp,
            State.ArenaRestRemaining, State.MovementSkillCooldownFraction, State.ArenaWarnings,
            enemy?.Position, enemy?.Blackboard.StateTimer, _phases, _hops, _lashes);
        var saved = Frozen();
        pause.Open();
        Assert.IsFalse(_game.Ticker.FinishPractice(false));
        pause.OpenSkills();
        Assert.IsTrue(skills.IsOpen);
        Assert.Throws<InvalidOperationException>(() => gate.Pause(PauseReason.Tree));
        yield return null;
        skills.Close();
        pause.Close();
        tree.Open();
        Assert.IsTrue(tree.IsOpen);
        Assert.IsFalse(_game.Ticker.FinishPractice(true));
        yield return null;
        tree.Close();
        scope.SendMessage("OnApplicationPause", true);
        yield return null;
        Assert.IsFalse(_game.Ticker.FinishPractice(true));
        scope.SendMessage("OnApplicationPause", false);
        yield return null;
        Assert.AreEqual(saved, Frozen(), label);
        _pause += Time.realtimeSinceStartup - before;
    }

    private IEnumerator Fight(bool lose)
    {
        var hpBar = Ui.InScene<HpBarView>();
        var frozen = new HashSet<string>();
        Root().Resolve<ContentCatalog>().TryGetTreeFor(State.CharacterId, out var tree);
        bool chosen = false;
        float start6 = -1, nextRoll = 0;
        double damage6 = 0;
        var last = State.PlayerPosition;
        while (_game.Run.IsRunning && State.Time < 210)
        {
            if (_game.Writing)
                yield return _game.Acknowledged();
            _game.RecordBoundary();
            int w = State.ArenaWave;
            _travel += (State.PlayerPosition - last).Length();
            last = State.PlayerPosition;
            bool rest = State.ArenaPhase == ArenaRunPhase.Rest;
            _readout.text = rest ? $"G1   Rest {State.ArenaRestRemaining:F1}   Next {State.ArenaPreviewWave}   +{State.ArenaBossRecovery:F1} HP" :
                $"G1   Wave {w}   {State.ArenaObjective}   |   {State.ArenaTotals.BaseDue} Shards";
            if (w == 1 && State.Time > 5)
                Capture("opening");
            if (w < 5 && State.SkillPoints > 0 && State.TakenNodeCount < 6)
            {
                int i = State.TakenNodeCount;
                var branch = tree.Branches[_hero == "ranger" ? 1 - i / 3 : i / 3];
                var node = branch.Tier(1 + i % 3)[0];
                if (State.IsNodeAvailable(node))
                {
                    _game.Run.TakeNode(node);
                    if (!lose && _hero == "dervish" && i == 0)
                        _game.Run.SetAutoCast(node, false);
                }
            }
            if (rest && w == 4 && !chosen)
            {
                Capture("rest4");
                yield return Choose();
                chosen = true;
            }
            var enemy = Nearest();
            if (_sand && w == 5 && !rest && Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(1), out var sand))
            {
                if (_sandView == null)
                {
                    Assert.IsTrue(_game.Scope.Resolve<Soulvail.Game.Views.EnemyViews>().TryGet(sand.Id, out var view));
                    _sandView = view.GetComponent<Soulvail.Game.Views.DuneclawView>();
                    Assert.NotNull(_sandView);
                }
                if (_armed && _hero != "ranger" && _phases == 1 && State.Time - _armedAt < .95f)
                    Capture($"trail-{_tell}-{Mathf.FloorToInt((State.Time - _armedAt) * 6)}");
                if (_armed && State.Time - _armedAt > .5f)
                {
                    Assert.IsTrue(_sandView.IsShowing || State.Time - _armedAt >= .9f);
                    Capture(_tell.ToString());
                }
                if (_sandView.State == "Pinned")
                    Capture("pin");
                Assert.AreEqual(sand.Health.Fraction, _bar.Fraction, .001f);
            }
            if (w == 5 && !rest)
            {
                if (enemy == null && State.Time - _warning > .65f)
                    Capture("warning");
                if (enemy != null)
                {
                    Assert.IsTrue(_bar.IsShown);
                    if (!_sand)
                        Assert.AreEqual(enemy.Health.Fraction, _bar.Fraction, .001f);
                    Assert.LessOrEqual(Math.Abs(enemy.Position.X), 17.2f);
                    Assert.LessOrEqual(Math.Abs(enemy.Position.Z), 17.2f);
                    Capture("arrival");
                    if (lose && State.PlayerHp < 25)
                        Capture("last");
                    if (Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(1), out var owner) &&
                        owner.Behaviour is BossBehaviour { IsInBeat: true } boss)
                        Capture("phase" + boss.Phase);
                    if (_move == CroakerBehaviour.SlamMove && State.Time - _cast > .44f)
                        Capture(State.Time - _cast < .9f ? "hop" : "landing");
                    if (_move == CroakerBehaviour.LashMove && State.Time - _cast > .42f)
                        Capture("lash");
                }
            }
            if (w == 5 && rest)
            {
                Assert.IsFalse(_bar.IsShown);
                CheckCues();
                Assert.AreEqual(State.PlayerHpFraction, hpBar.Fraction, .0001f);
                if (_sand)
                {
                    Assert.AreEqual((2, 3), (_slabs, _brood));
                    Assert.IsFalse(_sandView.isActiveAndEnabled || _sandView.IsShowing);
                }
                Capture("victory");
                if (State.ArenaRestRemaining < 3)
                    Capture("rest5");
            }
            if (!lose)
            {
                string key = rest ? "rest" + w : w == 5 ? "boss" + _phases : "wave" + w;
                if (w > 0 && frozen.Add(key))
                    yield return Freeze(key);
            }
            Vector2 stick = Vector2.zero;
            bool dash = false;
            if (enemy != null)
            {
                var offset = enemy.Position - State.PlayerPosition;
                var toward = new Vector2(offset.X, offset.Z).normalized;
                var side = new Vector2(-toward.y, toward.x);
                float d = offset.Length();
                if (d > (_hero == "dervish" ? 1.5f : _hero == "ranger" ? 10f : 5.5f))
                    stick = toward;
                if (!lose && _hero == "dervish")
                {
                    if (State.ManualSlotCount > 0 && State.IsSkillReady(0) && d < 7)
                        _game.Run.CastSkill(0);
                    stick = d > 5.5f ? toward : Vector2.zero;
                    if (w != 5 && d < 3.5f)
                    {
                        stick = (-toward + side).normalized;
                        if ((last + new System.Numerics.Vector3(stick.x, 0, stick.y) * 4).Length() > 15)
                            stick = new Vector2(-last.X, -last.Z).normalized;
                    }
                }
                if (w < 5 && _hero == "ranger" && d < 3.2f && State.Time >= nextRoll)
                {
                    nextRoll = State.Time + 2.65f;
                    dash = true;
                    stick = (-toward + side).normalized;
                    if ((State.PlayerPosition + new System.Numerics.Vector3(stick.x, 0, stick.y) * 4).Length() > 15)
                        stick = new Vector2(-State.PlayerPosition.X, -State.PlayerPosition.Z).normalized;
                }
                if (w == 5 && _sand && _armed && State.Time - _armedAt < .8f)
                    stick = side;
                if (w == 5 && lose)
                    stick = d > .9f ? toward : side;
                else if (w == 5 && _move is CroakerBehaviour.SlamMove or CroakerBehaviour.LashMove &&
                    State.Time - _cast < 1.25f)
                {
                    stick = _sidestep;
                    dash = State.Time - _cast is >= .53f and < .63f;
                }
            }
            if (rest || w == 5 && enemy == null)
            {
                var goal = w == 4 || w == 5 && !rest ? new Vector2(0, -7) : Vector2.zero;
                var to = goal - new Vector2(last.X, last.Z);
                stick = to.magnitude > .35f ? to.normalized : Vector2.zero;
            }
            if (w == 6)
            {
                Assert.IsFalse(_bar.IsShown);
                if (start6 < 0)
                {
                    start6 = State.Time;
                    damage6 = State.ArenaTotals.Damage;
                }
                if (State.Time - start6 > 4 && State.ArenaTotals.Damage > damage6 && State.ArenaTotals.Kills > 29)
                {
                    Capture("six");
                    Assert.IsFalse(_game.Ticker.FinishPractice(true));
                    Ui.OpenPause();
                    Assert.IsFalse(_game.Ticker.FinishPractice(false));
                    Assert.IsTrue(_game.Ticker.FinishPractice(true));
                    break;
                }
            }
            Move(stick, dash);
            yield return null;
        }
        Trace("outcome=" + State.ArenaOutcome);
        Assert.IsTrue(chosen, "Fell or stopped before specialization");
        var t = State.ArenaTotals;
        Assert.AreEqual(lose ? (5, 4, 0, 20L, ArenaOutcome.Death) : (6, 5, 1, 50L, ArenaOutcome.Finish),
            (t.Reached, t.Cleared, t.Bosses, t.BaseDue, State.ArenaOutcome));
        if (!_sand)
            Assert.Greater(_hops, 0);
        if (!lose)
            Assert.AreEqual(3, _phases);
        yield return Pay(lose ? 520 : 550, true);
    }

    private void CheckCues()
    {
        var views = _game.Scope.Resolve<Soulvail.Game.Views.BossViews>();
        Assert.AreEqual((0, 0, 0, 0, 0), (views.BeatCount, views.FissureCount,
            views.LaneCount, views.ShockwaveCount, views.TongueCount));
    }

    private IEnumerator Pay(int balance, bool restart)
    {
        Move(Vector2.zero);
        var pause = Ui.InScene<PausePresenter>();
        if (pause.IsOpen)
            pause.Close();
        if (State.ArenaOutcome == ArenaOutcome.Death)
            Capture("defeat");
        CheckCues();
        Assert.IsFalse(_bar.IsShown);
        yield return _game.Acknowledged();
        int wallet = _game.Settle();
        Assert.AreEqual(balance, wallet);
        Assert.AreEqual((1, 0), (_ends, _legacy));
        _readout.text = $"G1   {State.ArenaOutcome}   +{State.ArenaTotals.BaseDue}   Wallet {wallet}";
        Trace("paid=" + wallet);
        yield return null;
        Capture("paid");
        yield return _game.Home(restart);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator DuneVictory([ValueSource(nameof(Heroes))] string hero)
    {
        _hero = hero;
        _sand = true;
        _slabs = _brood = 0;
        _sandView = null;
        yield return _game.Begin(new ContentId("character." + hero));
        Time.captureDeltaTime = .05f;
        yield return Launch("dune", 1);
        _readout.enabled = false;
        yield return Fight(false);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator Victory([ValueSource(nameof(Heroes))] string hero)
    {
        _hero = hero;
        yield return _game.Begin(new ContentId("character." + hero));
        Time.captureDeltaTime = Environment.GetEnvironmentVariable("SOULVAIL_G1_NORMAL") == "1" ? 0 : .05f;
        yield return Launch("win");
        _readout.enabled = false;
        yield return Fight(false);
        Time.captureDeltaTime = .05f;
        yield return Launch("early", 16);
        yield return WaitFor(() => State.Time > .1f, "fresh clock");
        Assert.AreEqual((1, 0L, 6), (State.ArenaWave, State.ArenaTotals.BaseDue, State.ArenaTotals.PreviousBest));
        Capture("fresh");
        while (_game.Run.IsRunning && State.Time < 160 && State.ArenaWave < 5)
        {
            if (_game.Writing)
                yield return _game.Acknowledged();
            _game.RecordBoundary();
            var enemy = Nearest();
            if (_hero == "dervish" && enemy != null)
            {
                var delta = enemy.Position - State.PlayerPosition;
                Move(new Vector2(delta.X, delta.Z).normalized);
            }
            else
                Move(Vector2.right);
            yield return null;
        }
        Trace("early");
        Assert.Less(State.ArenaWave, 5);
        Assert.AreEqual(ArenaOutcome.Death, State.ArenaOutcome);
        Assert.AreEqual(State.ArenaWave - 1, State.ArenaTotals.Cleared);
        yield return Pay(550 + (int)State.ArenaTotals.BaseDue, false);
        yield return _game.ContinueCampaign();
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator BossDefeat([ValueSource(nameof(Heroes))] string hero)
    {
        _hero = hero;
        yield return _game.Begin(new ContentId("character." + hero));
        Time.captureDeltaTime = .05f;
        yield return Launch("loss");
        yield return Fight(true);
    }
    [UnityTest, Timeout(180000)]
    public IEnumerator ControlledEdges([ValueSource(nameof(Edges))] string edge)
    {
        _hero = "ranger";
        yield return _game.Begin(new ContentId("character.ranger"));
        Time.captureDeltaTime = .05f;
        yield return Launch(edge);
        var writer = Root().Resolve<ArenaSaveWriter>();
        var scope = Ui.InScene<RunScope>();
        bool suspended = false;
        int interruptions = 0;
        void Background()
        {
            if (!writer.Busy || State.ArenaTotals.Bosses != 1)
                return;
            writer.Changed -= Background;
            scope.SendMessage("OnApplicationPause", true);
            scope.SendMessage("OnApplicationPause", true);
            suspended = true;
            interruptions++;
        }
        IEnumerator Foreground()
        {
            var frozen = (State.Time, State.ArenaTotals, State.ArenaRestRemaining);
            yield return _game.Acknowledged();
            Assert.Zero(Time.timeScale);
            Assert.AreEqual(frozen, (State.Time, State.ArenaTotals, State.ArenaRestRemaining));
            scope.SendMessage("OnApplicationPause", false);
            suspended = false;
        }
        if (edge is "trade" or "rest")
            writer.Changed += Background;
        bool displaced = false;
        int deaths = 0;
        var player = _game.Scope.Resolve<Soulvail.Game.Views.PlayerView>();
        _game.Scope.Resolve<DomainEventHub>().Subscribe<EnemyDied>(_ => deaths++);
        while (_game.Run.IsRunning && State.Time < 120)
        {
            if (_game.Writing)
                yield return _game.Acknowledged();
            _game.RecordBoundary();
            if (suspended)
                yield return Foreground();
            int w = State.ArenaWave;
            if (edge == "ordinary" && w == 4 && State.ArenaPhase == ArenaRunPhase.Rest ||
                edge == "rest" && w == 5 && State.ArenaPhase == ArenaRunPhase.Rest && State.ArenaRestRemaining < .06f)
            {
                Assert.IsFalse(_game.Ticker.FinishPractice(false));
                Assert.IsTrue(_game.Ticker.FinishPractice(true));
                break;
            }
            if (edge == "corner" && w == 4 && State.ArenaPhase == ArenaRunPhase.Rest && !displaced)
            {
                displaced = true;
                player.Teleport(new Vector3(17.49f, 0, 17.49f));
            }
            if (edge == "corner" && w == 5)
            {
                var body = Nearest();
                if (body != null)
                {
                    Assert.Less(Math.Abs(body.Position.X), 17.2f);
                    Assert.Less(Math.Abs(body.Position.Z), 17.2f);
                    if (_hops > 0 && State.Time - _cast > .4f)
                        Capture("hop");
                    if (_hops > 0 && State.Time - _cast > 1f)
                    {
                        Trace($"corner body={body.Position}");
                        Assert.Greater(body.Position.X, 14f);
                        Assert.Greater(body.Position.Z, 14f);
                        Capture("landing");
                        Ui.OpenPause();
                        Assert.IsTrue(_game.Ticker.FinishPractice(true));
                        break;
                    }
                }
                yield return null;
                continue;
            }
            if (w == 5 && !displaced && State.ArenaWarnings > 0)
            {
                displaced = true;
                var first = _warning;
                player.Teleport(_marker);
                while (_warning == first && State.Time - first < 1)
                    yield return null;
                Assert.Greater(_warning, first);
                Assert.AreEqual(0, State.ArenaReleased);
            }
            if (w == 5 && edge == "quit" && displaced)
            {
                var old = Root().Resolve<SavedArena>().Value;
                Ui.OpenPause();
                Ui.Click(Ui.Read<PausePresenter, Button>(Ui.InScene<PausePresenter>(), "_quit"), "leave live warning");
                yield return WaitFor(MenuReady, "Quit without settlement");
                Assert.IsFalse(_game.Run.IsRunning);
                Assert.AreEqual(ArenaOutcome.None, State.ArenaOutcome);
                Assert.AreEqual(500, Root().Resolve<ProfileStore>().Current.Shards);
                Assert.IsTrue(old.Matches(Root().Resolve<Soulvail.Core.Ports.ISaveStore>().LoadArena().Result.Value));
                Assert.AreEqual(ArenaState.Active, Root().Resolve<ArenaSaveWriter>().State);
                _game = new ArenaJourney();
                yield return _game.Reopen(() => _game.Scope.Resolve<DomainEventHub>()
                    .Subscribe<ArenaWaveStarted>(_ => _game.Scope.Resolve<RunPause>().Pause(PauseReason.Menu)));
                Assert.AreEqual((5, 0, 0, 0), (State.ArenaWave, State.ArenaReleased, State.ArenaWarnings,
                    Ui.Enemies.Registry.AliveCount));
                Assert.AreEqual(old.Totals, State.ArenaTotals);
                Assert.IsTrue(old.Matches(Root().Resolve<SavedArena>().Value));
                var resumed = Ui.InScene<RunScope>();
                resumed.SendMessage("OnApplicationFocus", false);
                resumed.SendMessage("OnApplicationFocus", true);
                _game.Scope.Resolve<RunPause>().Resume(PauseReason.Menu);
                yield return WaitFor(() => State.ArenaWarnings > 0, "fresh warning after Quit");
                Assert.Zero(State.ArenaReleased);
                Assert.IsTrue(old.Matches(Root().Resolve<Soulvail.Core.Ports.ISaveStore>().LoadArena().Result.Value));
                yield break;
            }
            var actor = Nearest();
            if (actor != null)
            {
                if (w == 5 && edge == "pause")
                {
                    Ui.OpenPause();
                    Assert.IsTrue(_game.Ticker.FinishPractice(true));
                    break;
                }
                if (w == 5 && edge == "trade" || w == 6 && edge == "sixDeath")
                    Ui.Combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
                if (w != 6)
                    Ui.Enemies.ApplyDamage(actor.Id, 10000, State.Time, Ui.Combat);
            }
            yield return null;
        }
        if (suspended)
            yield return Foreground();
        if (edge is "trade" or "rest")
            Assert.AreEqual(1, interruptions);
        var t = State.ArenaTotals;
        Assert.AreEqual(deaths, t.Kills);
        Assert.AreEqual(edge is "trade" or "sixDeath" ? ArenaOutcome.Death : ArenaOutcome.Finish, State.ArenaOutcome);
        int due = edge switch { "ordinary" or "pause" or "corner" => 20, "trade" => 45, _ => 50 };
        Assert.AreEqual(due, t.BaseDue);
        Assert.AreEqual(edge == "ordinary" ? 4 : edge == "sixDeath" ? 6 : 5, t.Reached);
        Assert.AreEqual(edge is "rest" or "sixDeath" ? 13 : 11, State.Level);
        if (edge == "trade")
            Assert.AreEqual((0f, 4, 1, 999f), (State.ArenaBossRecovery, t.Cleared, t.Bosses, _xp));
        yield return Pay(500 + due, false);
    }

    private static readonly string[] Edges = { "ordinary", "pause", "rest", "trade", "sixDeath", "quit", "corner" };

    private bool ReviewInput(PausePresenter pause, SkillsPresenter skills, TreeViewPresenter tree)
    {
        if (skills.IsOpen || tree.IsOpen)
        {
            _confirming = false;
            _readout.text = "";
            return false;
        }
        var keyboard = Keyboard.current;
        bool rest = State.ArenaPhase == ArenaRunPhase.Rest;
        if (keyboard?.fKey.wasPressedThisFrame == true && (pause.IsOpen || rest))
        {
            if (!pause.IsOpen)
                pause.Open();
            _confirming = pause.IsOpen;
        }
        else if (!pause.IsOpen || keyboard?.nKey.wasPressedThisFrame == true)
            _confirming = false;
        else if (_confirming && keyboard?.yKey.wasPressedThisFrame == true && _game.Ticker.FinishPractice(true))
            return true;
        _readout.text = _confirming ? $"G1   Finish for {State.ArenaTotals.BaseDue}?   Y / N" :
            rest ? $"G1   Rest {State.ArenaRestRemaining:F1}   Next {State.ArenaPreviewWave} {State.ArenaObjective}   +{State.ArenaBossRecovery:F1} HP   F to finish" :
            $"G1   Wave {State.ArenaWave}   {State.ArenaObjective}   |   Pause + F to finish";
        return false;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator ReviewKeys()
    {
        _hero = "ranger";
        yield return _game.Begin(new ContentId("character.ranger"));
        yield return Launch("review");
        var pause = Ui.InScene<PausePresenter>();
        var skills = Ui.InScene<SkillsPresenter>();
        var tree = Ui.InScene<TreeViewPresenter>();
        // As in BondG5Tests, the batch Editor has no focused Game view.
        var original = InputSystem.settings;
        // InputManager destroys its transient default on replacement. Borrow
        // that instance in place. Clone persistent assets to keep them clean.
        var temporary = original.hideFlags == HideFlags.HideAndDontSave
            ? original : UnityEngine.Object.Instantiate(original);
        var background = original.backgroundBehavior;
        var editor = original.editorInputBehaviorInPlayMode;
        Keyboard keyboard = null;
        try
        {
            temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = temporary;
            keyboard = InputSystem.AddDevice<Keyboard>();
            Time.captureDeltaTime = .05f;
            while (State.ArenaPhase != ArenaRunPhase.Rest && State.Time < 10)
            {
                var actor = Nearest();
                if (actor != null)
                    Ui.Enemies.ApplyDamage(actor.Id, 10000, State.Time, Ui.Combat);
                yield return null;
            }
            if (_game.Writing)
                yield return _game.Acknowledged();
            _game.RecordBoundary();
            Assert.AreEqual(1, State.ArenaTotals.Cleared);
            foreach (var key in new[] { Key.F, Key.N, Key.Y, Key.F, Key.Y })
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                Assert.IsTrue(keyboard[key].isPressed, $"Missing {key}");
                if (ReviewInput(pause, skills, tree))
                    break;
                Assert.IsTrue(pause.IsOpen);
                Assert.AreEqual(key == Key.F, _confirming);
                Assert.IsTrue(_game.Run.IsRunning);
            }
            Assert.AreEqual(ArenaOutcome.Finish, State.ArenaOutcome);
        }
        finally
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            if (temporary == original)
            {
                original.backgroundBehavior = background;
                original.editorInputBehaviorInPlayMode = editor;
            }
            else
            {
                InputSystem.settings = original;
                if (temporary != null)
                    UnityEngine.Object.Destroy(temporary);
            }
        }
        Assert.AreSame(original, InputSystem.settings);
        Assert.AreEqual((background, editor), (original.backgroundBehavior, original.editorInputBehaviorInPlayMode));
        yield return Pay(505, false);
    }

    [UnityTest, Explicit("Select one sheltered hero for hands-on G1 review in the Editor."), Timeout(900000)]
    public IEnumerator Review([ValueSource(nameof(Heroes))] string hero)
    {
        if (Application.isBatchMode)
            Assert.Ignore("The hands-on review needs an interactive Game view.");
        _hero = hero;
        yield return _game.Begin(new ContentId("character." + hero));
        Time.captureDeltaTime = 0;
        yield return Launch("review");
        var pause = Ui.InScene<PausePresenter>();
        var skills = Ui.InScene<SkillsPresenter>();
        var tree = Ui.InScene<TreeViewPresenter>();
        while (_game.Run.IsRunning)
        {
            if (_game.Writing)
                yield return _game.Acknowledged();
            _game.RecordBoundary();
            if (ReviewInput(pause, skills, tree))
                break;
            yield return null;
        }
        if (State.ArenaOutcome == ArenaOutcome.None)
            yield break;
        if (pause.IsOpen)
            pause.Close();
        yield return _game.Acknowledged();
        var balance = _game.Settle();
        _readout.text = $"G1   {State.ArenaOutcome}   +{State.ArenaTotals.BaseDue}   Wallet {balance}";
        yield return new WaitForSecondsRealtime(4);
        yield return _game.Home(false);
    }
}
#endif
