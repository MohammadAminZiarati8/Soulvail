#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
using Soulvail.Tests.PlayMode.Support;
using TMPro;
using Soulvail.Game.Views;
using UnityEngine;
using UnityEngine.EventSystems;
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
    private string _pairLabel, _danger;
    private readonly HashSet<string> _captured = new();
    private float _beganPair, _committed, _impactAt, _damageTaken, _lastHit;
    private int _dead, _croaker, _dune, _owner, _target;
    private Vector2 _walk;
    private Point _origin;
    private BossBarView[] _bars;
    private static Vector2 Flat(Point p) => new(p.X, p.Z);

    private EnemyAgent Actor(int id) => Ui.Enemies.Registry.TryGet(id, out var a) && a.IsAlive ? a : null;
    private void PairLog(string what)
    {
        if (State.ArenaWave != 20)
            return;
        var t = State.ArenaTotals;
        int children = 0;
        foreach (var actor in Ui.Enemies.Registry.Alive)
            if (actor.IsAlive && actor.IsSummon)
                children++;
        Debug.Log(FormattableString.Invariant(
            $"AR28 {_pairLabel} {State.Time - _beganPair:F3} {what} hero={State.PlayerHp:F2} c={Actor(_croaker)?.Health.Current:F2} d={Actor(_dune)?.Health.Current:F2} adds={children} cd={State.MovementSkillCooldownFraction:F3} at={State.PlayerPosition} hurt={_damageTaken:F2} shots={_attacks} kills={t.Kills} bosses={t.Bosses} due={t.BaseDue} xp={State.Xp} dealt={t.Damage:F2}"));
    }

    private void FramePair(string tag, Component panel = null)
    {
        if (_captured.Add(tag))
            BondG5Tests.CapturePanel(panel ?? Ui.InScene<SkillArc>(), _pairLabel + "-" + tag, State, true);
    }

    private void WatchPair()
    {
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<ArenaWaveStarted>(e =>
        {
            Pause.Pause(PauseReason.Menu);
            if (State.ArenaWave != 20)
                return;
            _committed = _lastHit = -10;
            _impactAt = -10;
            _danger = null;
            _attacks = _placed = _native = _dead = _owner = _croaker = _dune = 0;
            _damageTaken = 0;
            _beganPair = State.Time;
        });
        hub.Subscribe<PlayerAttacked>(_ => _attacks++);
        hub.Subscribe<CrescentStarted>(_ => _attacks++);
        hub.Subscribe<PlayerDamaged>(x =>
        {
            if (State.ArenaWave == 20 && x.ToHp > 0)
            {
                _damageTaken += x.ToHp;
                PairLog("hurt");
            }
        });
        hub.Subscribe<BossPhaseChanged>(e =>
        {
            if (State.ArenaWave == 20)
                PairLog($"phase-{e.EnemyId}-{e.Phase}");
        });
        hub.Subscribe<DuneclawSlabPlaced>(x =>
        {
            if (State.ArenaWave == 20)
            {
                _rocks[x.Slot] = x.Position.ToUnity();
                _placed++;
                PairLog($"slab-{x.Slot}-{x.Position}");
            }
        });
        hub.Subscribe<EnemySpawned>(x =>
        {
            if (State.ArenaWave != 20)
                return;
            switch (x.SpecId.Value)
            {
                case "enemy.croaker": _croaker = x.Id; break;
                case "enemy.duneclaw": _dune = x.Id; break;
                case "enemy.scorpling": _native++; break;
                default: Assert.Fail("Unreviewed pair support " + x.SpecId); break;
            }
            PairLog($"spawn-{x.Id}-{x.SpecId}-{x.Position}");
        });
        hub.Subscribe<EnemyDied>(x =>
        {
            if (State.ArenaWave == 20 && (x.Id == _croaker || x.Id == _dune))
            {
                _dead++;
                PairLog("dead-" + x.Id);
                if (x.Id == _owner)
                {
                    _owner = 0;
                    _danger = null;
                }
            }
        });
        hub.Subscribe<FissureArmed>(x => LockPair(_croaker, "hop", x.ArmSeconds, x.At));
        hub.Subscribe<LaneArmed>(x => LockPair(x.OwnerId, "lash", x.ArmSeconds, x.Origin,
            new Vector2(-x.Direction.Y, x.Direction.X)));
        hub.Subscribe<DuneclawArmed>(x => LockPair(x.BossId, x.Move.ToString(), x.Seconds,
            x.Move == DuneclawMove.Sweep ? x.Origin : x.Target));
        hub.Subscribe<DuneclawImpact>(x => PairImpact(x.RecoverySeconds));
        hub.Subscribe<LaneFired>(_ => PairImpact(0));
        hub.Subscribe<ShockwaveEmitted>(_ => PairImpact(0));
    }

    private void LockPair(int owner, string move, float duration, Point origin, Vector2 along = default)
    {
        if (State.ArenaWave != 20)
            return;
        Assert.Zero(_owner);
        if (_dead == 0)
            Assert.GreaterOrEqual(State.Time - _lastHit, 1.249f);
        _owner = owner;
        _origin = origin;
        _committed = State.Time;
        _impactAt = State.Time + duration;
        _danger = move;
        var here = Flat(State.PlayerPosition);
        _walk = move == "Sweep" ? (here - Flat(origin)).normalized :
            move == "lash" ? along : (Flat(Actor(_target)?.Position ?? default) - here).normalized;
        if (_walk == default)
            _walk = Vector2.right;
        if (move != "Sweep" && (Vector2.Dot(_walk, here) > 0 && here.magnitude > 7 || move == "lash" && Vector2.Dot(_walk, here) > 0))
            _walk = -_walk;
        if (move == "hop" || move == "Slam")
            _walk = OpenSide(here, move == "hop" ? 6.6f : 2.5f);
        PairLog("lock-" + move);
    }

    // Steer on visible positions only. Prefer a clear line across the floor,
    // away from bodies, instead of walking into the charging boss.
    private Vector2 OpenSide(Vector2 here, float length)
    {
        float best = float.NegativeInfinity;
        var direction = Vector2.zero;
        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI / 12;
            var step = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var end = here + step * length;
            float score = -end.magnitude;
            if (Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) > 16.8f)
                continue;
            foreach (var actor in Ui.Enemies.Registry.Alive)
            {
                if (!actor.IsAlive)
                    continue;
                var delta = Flat(actor.Position) - here;
                float along = Vector2.Dot(step, delta);
                if (along <= 0)
                    continue;
                float gap = (delta - step * Mathf.Min(along, length)).magnitude;
                score -= 20 * Mathf.Max(0, actor.Spec.BodyRadius + 1 - gap);
            }
            if (score > best)
            {
                best = score;
                direction = step;
            }
        }
        return direction;
    }

    private void PairImpact(float recovery)
    {
        if (State.ArenaWave != 20)
            return;
        PairLog($"hit-{_danger}-{recovery:F2}");
        _lastHit = State.Time;
        _owner = 0;
    }

    private IEnumerator PreparePair(string hero, int seed, int openingWave = 20)
    {
        _captured.Clear();
        _target = 0;
        _hero = hero;
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .2f;
        _pad = InputSystem.AddDevice<Gamepad>();
        var id = new ContentId("character." + hero);
        _game = new ArenaJourney();
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        var cache = openingWave == 20 ? Environment.GetEnvironmentVariable("AR28_CACHE") : null;
        var saved = cache == null ? null : Path.Combine(cache, id.Value + "-" + seed);
        if (saved != null && File.Exists(Path.Combine(saved, "arena.json")))
        {
            yield return LoadBoot(PlayerProfile.Default);
            foreach (var name in Slots)
                File.Copy(Path.Combine(saved, name), Live(name), true);
            yield return _game.Reopen(WatchPair);
        }
        else
        {
        yield return _game.Begin(id);
        yield return _game.Start(id, seed, WatchPair);
        for (int wave = 1; wave < openingWave; wave++)
        {
            yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "setup " + wave);
            Assert.AreEqual(wave, State.ArenaWave);
            Pause.Resume(PauseReason.Menu);
            float start = State.Time;
            while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time < start + 75)
            {
                if (FirstBody() is EnemyAgent foe)
                {
                    if (wave is 5 or 10 && hero == "ranger")
                        FramePair("solo" + wave);
                    PierceLive(foe.Id);
                }
                Ui.Combat.Health.Heal(100);
                yield return null;
            }
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            yield return _game.Acknowledged();
            Player.Teleport(new Vector3(0, 0, -6.5f));
        }
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "pair opening");
        if (saved != null)
        {
            Directory.CreateDirectory(saved);
            foreach (var name in Slots)
                File.Copy(Live(name), Path.Combine(saved, name), true);
        }
        }
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "accepted pair");
        Assert.AreEqual((id, seed), (State.CharacterId, State.Seed));
        Time.captureDeltaTime = .05f;
        if (openingWave == 5)
        {
            Assert.AreEqual(5, State.ArenaWave);
            yield break;
        }
        Assert.AreEqual((20, 19, 3, 221L), (State.ArenaWave, State.ArenaTotals.Cleared, State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
        Assert.AreEqual(ArenaObjective.DoubleBoss, State.ArenaObjective);
        Assert.AreEqual(0, State.TakenNodeCount);
        Assert.AreEqual(30, State.Level);
    }

    private IEnumerator ArrivePair()
    {
        var hud = Ui.InScene<HudPresenter>();
        _bars = new[] { Ui.Read<HudPresenter, BossBarView>(hud, "_bossBar"),
            Ui.Read<HudPresenter, BossBarView>(hud, "_partner") };
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaWarnings == 2, "two marked pads");
        FramePair("arrival");
        yield return WaitFor(() => State.ArenaReleased == 2, "two living bosses");
        Assert.AreEqual(2, _placed);
        Assert.AreEqual(604.8f, Actor(_croaker).Health.Current, .01);
        Assert.AreEqual(700, Actor(_dune).Health.Current);
        Assert.IsTrue(_bars.All(x => x.IsShown));
        FramePair("both");
        PairLog("both");
    }

    private void CheckPair()
    {
        for (int i = 0; i < 2; i++)
        {
            var actor = Actor(State.ArenaEnemyId(i + 1));
            var bar = _bars[i];
            Assert.AreEqual(actor != null, bar.IsShown);
            if (actor == null)
                continue;
            var boss = (BossBehaviour)actor.Behaviour;
            Assert.AreEqual(actor.Health.Fraction, bar.Fraction, .001f);
            Assert.AreEqual(boss.Phase, bar.Phase);
            Assert.AreEqual(boss.IsInBeat, bar.IsInBeat);
            if (boss.IsInBeat)
                FramePair((actor.Id == _croaker ? "c" : "d") + boss.Phase);
        }
        Assert.IsFalse(_bars.All(x => x.IsInBeat));
    }

    private void WalkPair(Vector2 input) => InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = input });

    [UnityTest, Timeout(600000)]
    public IEnumerator PairVictory([ValueSource(nameof(PairRuns))] string run)
    {
        var parts = run.Split('-');
        _pairLabel = run;
        bool frogFirst = parts[1] == "frog";
        int seed = int.Parse(parts[2]);
        var volume = AudioListener.volume;
        try
        {
            AudioListener.volume = 0;
            yield return PreparePair(parts[0], seed);
            // Keep the movement slot empty without granting travel, i-frames or
            // an on-use proc. Only the test controls recharge. PairInterruption
            // separately spends the real ability and measures its natural refill.
            var charge = Ui.Combat.Charge;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            charge.GetType().GetField("_spentCharges", flags).SetValue(charge, charge.MaxCharges);
            var refill = charge.GetType().GetField("_readyAt", flags);
            refill.SetValue(charge, State.Time + charge.Cooldown.Value);
            yield return ArrivePair();
            _target = frogFirst ? _croaker : _dune;
            bool journal = false;
            while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time - _beganPair < 260)
            {
                Assert.IsFalse(charge.IsReady);
                refill.SetValue(charge, State.Time + charge.Cooldown.Value);
                CheckPair();
                if (_dead == 1 && !journal)
                {
                    Assert.IsNull(Actor(_target), run);
                    yield return _game.Acknowledged();
                    Assert.AreEqual((1, 261L, 19), (Saved.Totals.WaveBossCredits, Saved.Totals.BaseDue, Saved.Totals.Cleared));
                    PairLog("journal");
                    FramePair("survivor");
                    journal = true;
                    _target = frogFirst ? _dune : _croaker;
                }
                Assert.IsFalse(Ui.Combat.Charge.IsActive);
                var target = Actor(_target);
                if (target == null)
                    break;
                if (Ui.Combat.Targeter.FocusedTargetId != target.Id)
                    _game.Run.FocusTarget(target.Position);
                var delta = Flat(target.Position - State.PlayerPosition);
                var stick = delta.magnitude > (_hero == "ranger" ? 5 : 2.45f) ? delta.normalized : Vector2.zero;
                if (_danger != null && State.Time > _committed + .15f &&
                    State.Time < _impactAt + (_danger == "hop" ? .95f : .05f))
                {
                    stick = _walk;
                    if (_danger == "hop" && Flat(State.PlayerPosition - _origin).magnitude > 6.4f)
                        stick = Vector2.zero;
                    if (State.Time > _committed + .4f && _native > 0 && _dead == 0)
                        FramePair("brood-" + _danger);
                    if (State.Time > _committed + .4f)
                        FramePair((_dead == 0 ? "duo-" : "last-") + _danger);
                    if (_danger == "hop" && State.Time > _impactAt + .65f)
                        FramePair("escape");
                }
                WalkPair(stick);
                yield return null;
            }
            WalkPair(Vector2.zero);
            PairLog("end");
            if (State.ArenaOutcome == ArenaOutcome.Death)
                yield return _game.Acknowledged();
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            Assert.IsTrue(journal);
            Assert.AreEqual(Math.Min(State.PlayerMaxHp * .15f, State.PlayerMaxHp - State.PlayerHp + State.ArenaBossRecovery),
                State.ArenaBossRecovery, .01);
            PairLog($"heal-{State.ArenaBossRecovery:F2}");
            yield return _game.Acknowledged();
            Assert.AreEqual((5, 310L, 20, 6f), (Saved.Totals.Bosses, Saved.Totals.BaseDue, Saved.Totals.Cleared, Saved.RestSeconds));
            Assert.IsTrue(_bars.All(x => !x.IsShown));
            Assert.Zero(Views.Count);
            FramePair("rest");
            yield return WaitFor(() => State.ArenaWave == 21 && !_game.Writing, "clean following wave");
            Pause.Resume(PauseReason.Menu);
            yield return WaitFor(() => State.ArenaWarnings > 0, "fresh warning");
            FramePair("next");
            Ui.OpenPause();
            Assert.IsTrue(_game.Ticker.FinishPractice(true));
            yield return _game.Acknowledged();
            Assert.AreEqual(810, _game.Settle());
            Debug.Log($"AR28 {run} settled=810");
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private void LocalizePair(TableLocalizer words)
    {
        var hud = Ui.InScene<HudPresenter>();
        typeof(HudPresenter).GetField("_localizer", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic).SetValue(hud, words);
        // A language preview must not inject a combat phase change into the
        // live animation, which would clear the armed sweep.
        foreach (int id in new[] { _croaker, _dune })
        {
            var boss = (BossBehaviour)Actor(id).Behaviour;
            hud.SendMessage("OnBossPhaseChanged", new BossPhaseChanged(id, boss.Phase, boss.PhaseCount));
        }
    }

    private void ValidateBands(RectTransform safe, bool pseudo)
    {
        float prior = float.NegativeInfinity;
        for (int i = 0; i < 2; i++)
        {
            var bar = _bars[i];
            var caption = bar.GetComponentInChildren<TMP_Text>();
            caption.ForceMeshUpdate();
            Assert.AreEqual(pseudo, caption.text.StartsWith("["));
            if (!pseudo)
                StringAssert.Contains(State.ArenaEnemyId(i + 1) == _croaker ? "Croaker" : "Duneclaw", caption.text);
            Assert.IsFalse(caption.isTextOverflowing || caption.raycastTarget);
            Assert.AreEqual(1, caption.textInfo.lineCount);
            var corners = new Vector3[4];
            ((RectTransform)bar.transform).GetWorldCorners(corners);
            foreach (var point in corners)
                Assert.IsTrue(safe.rect.Contains(safe.InverseTransformPoint(point)));
            Assert.Greater(corners[0].x, prior);
            prior = corners[2].x;
        }
    }

    // Controlled interruptions, real movement recharge and simulated stale callbacks.
    [UnityTest, Timeout(600000)]
    public IEnumerator PairInterruption([ValueSource(nameof(Heroes))] string hero)
    {
        _pairLabel = "control-" + hero;
        _label = _pairLabel;
        yield return PreparePair(hero, hero == "beastmaster" ? 5 : 4);
        var opening = Saved;
        yield return ArrivePair();
        var hub = _game.Scope.Resolve<DomainEventHub>();
        var first = Actor(_croaker);
        var other = Actor(_dune);
        Assert.IsTrue(Views.TryGet(first.Id, out var a) && a.Body.enabled);
        Assert.IsTrue(Views.TryGet(other.Id, out var b) && b.Body.enabled);
        Assert.AreNotSame(a.Body, b.Body);

        // Spend the ability outside both ranges. Move to the sweep only after
        // travel ends. No teleport, skill, shield grant or healing after lock.
        Player.Teleport(new Vector3(0, 0, -12));
        yield return null;
        _game.Run.MovementSkill();
        yield return WaitFor(() => !Ui.Combat.Charge.IsActive && !Ui.Combat.Charge.IsReady, "spent mobility");
        Player.Teleport(other.Position.ToUnity() - Vector3.forward * 2.8f);
        yield return WaitFor(() => _danger != null, "counterplay");
        Assert.AreEqual("Sweep", _danger);
        Assert.IsFalse(Ui.Combat.Charge.IsReady);
        if (hero == "ranger")
            ReadFloor("pair", true);
        float hp = State.PlayerHp;
        var start = State.PlayerPosition;
        yield return HoldObjective();
        Assert.AreEqual(start, State.PlayerPosition);
        Assert.IsTrue(b.GetComponent<DuneclawView>().IsShowing);
        FramePair("resume");
        while (_owner != 0 && State.Time < _committed + 2)
        {
            Assert.IsFalse(Ui.Combat.Charge.IsActive);
            if (State.Time - _committed >= .25f)
                WalkPair(_walk);
            yield return null;
        }
        WalkPair(Vector2.zero);
        Assert.Zero(_owner);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.Greater(Point.Distance(start, State.PlayerPosition), 1);
        PairLog("escaped");
        FramePair("walk");

        // A threshold race enters only one protected beat. Both bars must still
        // route simultaneous presentation events without sharing the dim state.
        hub.Publish(new BossBeatStarted(_croaker, 1));
        hub.Publish(new BossBeatStarted(_dune, 1));
        Assert.IsTrue(_bars.All(x => x.IsInBeat));
        hub.Publish(new BossBeatEnded(_dune));
        Assert.IsTrue(_bars[State.ArenaEnemyId(1) == _croaker ? 0 : 1].IsInBeat);
        hub.Publish(new BossBeatEnded(_croaker));
        Ui.Enemies.ApplyGuardPiercingDamage(_dune, other.Health.Current * .42f, State.Time, Ui.Combat);
        Ui.Enemies.ApplyGuardPiercingDamage(_croaker, first.Health.Current * .42f, State.Time, Ui.Combat);
        for (int i = 0; i < 150; i++)
        {
            yield return null;
            CheckPair();
            if (_native == 3 && !((BossBehaviour)first.Behaviour).IsInBeat &&
                ((BossBehaviour)first.Behaviour).Phase == 1)
                break;
        }
        Assert.AreEqual(3, _native);
        Assert.AreEqual(1, ((BossBehaviour)first.Behaviour).Phase);
        FramePair("brood");
        int fallen = first.Id;
        PierceLive(fallen);
        yield return null;
        yield return _game.Acknowledged();
        Assert.AreEqual(261, Saved.Totals.BaseDue);
        var journal = Saved;
        Assert.AreEqual(opening.Totals.Kills, journal.Totals.Kills);
        Assert.AreEqual(opening.Totals.Damage, journal.Totals.Damage);
        Assert.AreEqual(opening.Totals.Elapsed, journal.Totals.Elapsed);
        Assert.AreEqual(opening.Plan.Random, journal.Plan.Random);
        Assert.IsTrue(journal.Matches(Root().Resolve<Soulvail.Core.Ports.ISaveStore>().LoadArena().Result.Value));
        hub.Publish(new BossPhaseChanged(fallen, 2, 3));
        hub.Publish(new BossBeatStarted(fallen, 1));
        hub.Publish(new EnemyDamaged(fallen, 8, .1f, false));
        hub.Publish(new EnemyDied(fallen, first.Spec.Id, first.Position));
        CheckPair();
        FramePair("credited");
        Pause.Pause(PauseReason.Menu);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave partial pair");
        _game = new ArenaJourney();
        yield return _game.Reopen(WatchPair);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "replay partial pair");
        Assert.IsTrue(Saved.Matches(journal));
        Assert.AreEqual(opening.Build.Hp, State.PlayerHp, .01);
        yield return ArrivePair();
        FramePair("replayed");
        PierceLive(_dune);
        yield return null;
        yield return _game.Acknowledged();
        Assert.AreEqual(261, State.ArenaTotals.BaseDue);
        Assert.IsTrue(Saved.Matches(journal));
        CheckPair();
        FramePair("opposite");
        Ui.OpenPause();
        Assert.IsTrue(_game.Ticker.FinishPractice(true));
        yield return _game.Acknowledged();
        Assert.AreEqual(761, _game.Settle());
        Debug.Log($"AR28 {_pairLabel} opposite=261 settled=761");
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator PairPin([ValueSource(nameof(Heroes))] string hero)
    {
        _pairLabel = "pin-" + hero;
        yield return PreparePair(hero, hero == "beastmaster" ? 5 : 4);
        var hub = _game.Scope.Resolve<DomainEventHub>();
        _impact = null;
        _shattered = 0;
        hub.Subscribe<DuneclawSlabShattered>(_ => _shattered++);
        hub.Subscribe<DuneclawImpact>(x => _impact = x);
        yield return ArrivePair();
        var target = Mathf.Abs(_rocks[0].x) > Mathf.Abs(_rocks[1].x) ? _rocks[0] : _rocks[1];
        Player.Teleport(target);
        yield return WaitFor(() => _danger == "Slam" && _owner == _dune, "slab bait");
        Assert.Less(Vector2.Distance(Flat(_origin), new Vector2(target.x, target.z)), .3f);
        yield return WaitFor(() => State.Time >= _committed + .25f, "slam reaction");
        FramePair("locked");
        var stick = Ui.InScene<FloatingStick>();
        var finger = new PointerEventData(EventSystem.current) { pointerId = 27 };
        var knob = Ui.Read<FloatingStick, RectTransform>(stick, "_knob");
        finger.position = RectTransformUtility.WorldToScreenPoint(null, knob.position);
        stick.OnPointerDown(finger);
        finger.position += Vector2.right * Mathf.Sign(target.x) * 80 * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnDrag(finger);
        float hp = State.PlayerHp;
        yield return WaitFor(() => _impact?.Move == DuneclawMove.Slam, "slam impact");
        stick.OnPointerUp(finger);
        Assert.Greater(Vector3.Distance(Player.Position, target), 1.5f);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.AreEqual((1, 3f), (_shattered, _impact.Value.RecoverySeconds));
        Assert.IsTrue(Views.TryGet(_dune, out var body));
        var view = body.GetComponent<DuneclawView>();
        yield return WaitFor(() => view.State == "Pinned", "paired pin");
        FramePair("pinned");
        CheckPair();

        // Force a real rental loss. Keep the survivor and send old callbacks
        // after the new instance has bound to the same ordinal and band.
        int lost = _dune, live = _croaker;
        float remaining = Actor(lost).Health.Current;
        Assert.IsTrue(Ui.Enemies.Despawn(lost));
        yield return WaitFor(() => _dune != lost, "repaired Duneclaw");
        Assert.AreEqual(live, _croaker);
        Assert.AreEqual(remaining, Actor(_dune).Health.Current, .01);
        Assert.AreEqual(4, _placed);
        hub.Publish(new EnemyDamaged(lost, 10, .1f, false));
        hub.Publish(new BossBeatStarted(lost, 1));
        hub.Publish(new BossPhaseChanged(lost, 2, 3));
        hub.Publish(new EnemyDespawned(lost));
        CheckPair();
        Assert.Zero(State.ArenaTotals.WaveBossCredits);
        FramePair("repaired");
        Ui.OpenPause();
        Assert.IsTrue(_game.Ticker.FinishPractice(true));
        yield return _game.Acknowledged();
        Assert.AreEqual(721, _game.Settle());
    }

    private static readonly bool[] CroakerModes = { false, true };

    [UnityTest, Timeout(600000)]
    public IEnumerator CroakerLanding([ValueSource(nameof(CroakerModes))] bool paired)
    {
        float volume = AudioListener.volume;
        try
        {
            AudioListener.volume = 0;
            _pairLabel = paired ? "chain" : "solo";
            yield return PreparePair("ranger", paired ? 4 : 9, paired ? 20 : 5);
            if (paired)
                yield return ArrivePair();
            else
            {
                Pause.Resume(PauseReason.Menu);
                yield return WaitFor(() => State.ArenaReleased == 1, "solo Croaker");
                _croaker = FirstBody().Id;
            }

            var boss = (BossBehaviour)Actor(_croaker).Behaviour;
            var hop = (CroakerBehaviour)boss.Inner;
            Assert.IsTrue(Views.TryGet(_croaker, out var body));
            var animator = body.GetComponentInChildren<Animator>();
            var foot = animator.GetComponentsInChildren<Transform>().Single(x => x.name == "foot.l");
            Assert.IsFalse(animator.applyRootMotion);
            var hub = _game.Scope.Resolve<DomainEventHub>();
            var hazards = _game.Scope.Resolve<BossViews>();
            int waveId = 0;
            int locks = 0, impacts = 0, fired = -1, hit = -1, ring = -1;
            float start = -1;
            Vector3 from = default;
            FissureArmed marker = default;
            hub.Subscribe<FissureArmed>(x =>
            {
                Assert.AreEqual(_croaker, x.OwnerId);
                Assert.AreEqual((2.5f, paired ? 6f : 0f, paired ? 2.15f : .9f), (x.Radius, x.WaveRadius, x.ArmSeconds));
                start = State.Time;
                marker = x;
                from = body.Position;
                locks++;
            });
            hub.Subscribe<PlayerDamaged>(x => { if (x.ToHp > 0) hit = Time.frameCount; });
            hub.Subscribe<FissureFired>(x =>
            {
                Assert.AreEqual(marker.Id, x.Id);
                fired = Time.frameCount;
            });
            hub.Subscribe<ShockwaveEmitted>(x =>
            {
                Assert.AreEqual((_croaker, marker.At, 7f, 6f), (x.OwnerId, x.Origin, x.Speed, x.MaxRadius));
                waveId = x.Id;
                ring = Time.frameCount;
                impacts++;
            });

            // Controlled setup only. Use real movement, hazards and the pooled rig throughout each hop.
            if (paired)
            {
                body.transform.position = new Vector3(-12, 0, -13);
                Player.Teleport(new Vector3(-16.5f, 0, -16.5f));
                Ui.Enemies.ApplyGuardPiercingDamage(_croaker, 420, State.Time, Ui.Combat);
            }
            else
                Player.Teleport(body.Position + Vector3.forward * 5);

            var next = new WaitForFixedUpdate();
            int count = paired ? 3 : 1;
            for (int n = 1; n <= count; n++)
            {
                yield return WaitFor(() => locks == n, "hop " + n);
                Assert.AreEqual(count, hop.HopCount);
                Assert.IsTrue(hazards.TryGetFissure(marker.Id, out var crack));
                Assert.IsTrue(crack.IsDrawable && crack.IsArming);
                Assert.AreEqual((2.5f, marker.ArmSeconds), (crack.Radius, crack.ArmSeconds));
                var at = marker.At.ToUnity();
                if (paired && n == 1)
                    Assert.Less(Vector3.Distance(at, new Vector3(-16.5f, 0, -16.5f)), .01f);
                if (n == 2)
                    Assert.Less(Vector3.Distance(at, _rocks[1]), .1f);
                if (n == 3)
                    Assert.IsNull(Actor(_dune));
                // Stand inside the fissure. Stay on the slab for the second
                // landing to exercise a player directly under the jumper.
                if (n != 2)
                    Player.Teleport(at + Vector3.right * 2f);
                bool paused = false;
                float high = 0, previous = -1, maxError = 0, rest = 0;
                // The first physics pass after LateUpdate sees the completed render pose
                // before the following Update can advance the simulation.
                for (int sample = 0; sample < 100; sample++)
                {
                    do { yield return next; } while (previous == State.Time);
                    previous = State.Time;
                    float age = State.Time - start;
                    float distance = Vector2.Distance(Flat(body.Position.ToNum()), Flat(marker.At));
                    float height = foot.position.y - body.Position.y;
                    if (sample == 0)
                        rest = height;
                    high = Mathf.Max(height, high);
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    float frame = state.normalizedTime * state.length * 30;
                    bool landed = impacts == n;
                    if (paired)
                    {
                        Assert.IsTrue(state.IsName("Base Layer.Attack.Slam"), $"Hop {n} age {age} state {state.shortNameHash}");
                        float t = Mathf.Clamp01((age - 1.25f) / .9f);
                        var expected = Vector3.Lerp(from, at, t);
                        float error = Vector2.Distance(Flat(body.Position.ToNum()), Flat(expected.ToNum()));
                        maxError = Mathf.Max(error, maxError);
                        Assert.Less(error, .1f, $"Hop {n} at {age}");
                        if (n == 3 && age > 1.3f && age < 2)
                            Assert.AreEqual(5 / .9f, body.Velocity.magnitude, .02f, "Open flight must report motion.");
                        if (age >= 1.25f)
                            Assert.AreEqual(t * 27, frame, .1f);
                        if (!landed && high > 1)
                            Assert.Greater(height - rest, .005f, $"Early touchdown at {age}");
                        if (n == 1 && !paused && age >= .55f)
                        {
                            Assert.That(frame, Is.InRange(7f, 10f));
                            ReadFloor("gather", true);
                            var frozen = (State.Time, body.Position, Foot: foot.position);
                            Ui.OpenPause();
                            yield return null;
                            yield return null;
                            Assert.AreEqual((frozen.Time, frozen.Position), (State.Time, body.Position));
                            Assert.AreEqual(frame, 45 * animator.GetCurrentAnimatorStateInfo(0).normalizedTime, .001f);
                            Assert.Less(Vector3.Distance(frozen.Foot, foot.position), .01f);
                            Ui.Resume();
                            paused = true;
                        }
                    }
                    if (sample == 0 || landed || Mathf.Abs(age - .6f) < .02f ||
                        Mathf.Abs(age - 1.25f) < .02f || Mathf.Abs(age - 1.6f) < .02f || Mathf.Abs(age - 1.95f) < .02f ||
                        Mathf.Abs(age - marker.ArmSeconds + .05f) < .02f)
                    {
                        FramePair($"{n}-{Mathf.RoundToInt(age * 1000):D4}ms");
                        Debug.Log(FormattableString.Invariant(
                            $"G301 {_pairLabel} {n} t={age:F4} pose={frame:F2} foot={height:F3} dist={distance:F4} maxErr={maxError:F4} mark={at} body={body.Position} frame={Time.frameCount} hurt={hit} crack={fired} ring={ring} locomotion={state.IsName("Locomotion")}"));
                    }
                    if (!landed)
                        continue;
                    Assert.AreEqual(locks, impacts);
                    Assert.AreEqual(marker.ArmSeconds, age, .051f);
                    Assert.AreEqual(ring, fired);
                    Assert.AreEqual(ring, hit);
                    Assert.AreEqual(1, Time.frameCount - ring, "First physics sample after the impact render.");
                    Assert.AreEqual(n, hop.HopsLanded);
                    Assert.Less(distance, .1f);
                    if (paired)
                    {
                        Assert.Greater(high, 1);
                        Assert.AreEqual(27, frame, .01f);
                        Assert.AreEqual(rest, height, .015f);
                        Assert.IsTrue(hazards.TryGetShockwave(waveId, out var wave));
                        Assert.IsTrue(wave.IsDrawable && wave.IsLive);
                        float radius = wave.Radius;
                        do
                        {
                            yield return next;
                            Assert.Less(Vector3.Distance(body.Position, at), .1f, $"Hop {n} post-impact drift");
                        } while (State.Time < start + 2.45f);
                        Assert.Greater(wave.Radius, radius + 1.5f);
                        FramePair($"{n}-{Mathf.RoundToInt((State.Time - start) * 1000):D4}ms");
                    }
                    break;
                }
                Assert.AreEqual(n, impacts);
                if (paired && n == 1)
                    Player.Teleport(_rocks[1]);
                if (n == 2)
                {
                    PierceLive(_dune);
                    Player.Teleport(at + Vector3.forward * 5);
                }
                Ui.Combat.Health.Heal(100);
            }
            yield return WaitFor(() => !_game.Writing, "first kill acknowledged");
            Ui.OpenPause();
            Assert.IsTrue(_game.Ticker.FinishPractice(true));
            yield return _game.Acknowledged();
            _game.Settle();
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private static string[] PairRuns => Environment.GetEnvironmentVariable("AR28_RUNS")?.Split(',') ?? new[]
    {
        "ranger-frog-4", "ranger-dune-5", "beastmaster-frog-5", "beastmaster-dune-4",
        "dervish-frog-4", "dervish-dune-5",
        "ranger-frog-5", "ranger-dune-4", "beastmaster-frog-4", "beastmaster-dune-5",
        "dervish-frog-5", "dervish-dune-4"
    };
}
#endif
