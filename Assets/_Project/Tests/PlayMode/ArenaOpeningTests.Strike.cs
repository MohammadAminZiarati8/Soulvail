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
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using TMPro;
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
    private ArenaStrikeCue _strike;
    private int _fired;

    private void ObserveFloor()
    {
        _strike = default;
        _fired = 0;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<ArenaWaveStarted>(_ => Pause.Pause(PauseReason.Menu));
        hub.Subscribe<EnemyLeapAimed>(e =>
        {
            if (_strike.Phase == StrikePhase.Warning)
                Debug.Log($"AR24 leap during warning at {_strike.Progress:F3}, landing {e.Target}");
        });
        hub.Subscribe<ArenaStrikeCue>(cue =>
        {
            _strike = cue;
            if (cue.Phase == StrikePhase.Fade && cue.Progress == 0)
                _fired++;
        });
    }

    private void ReadFloor(string name, bool layouts = false, bool? emphasis = null, string success = null)
    {
        var chip = Ui.InScene<StageReadout>();
        var caption = Ui.Read<StageReadout, TMP_Text>(chip, "_stageText");
        var line = Ui.Read<StageReadout, TMP_Text>(chip, "_waveText");
        if (emphasis.HasValue)
            Assert.AreEqual(emphasis.Value, line.color == Palette.Player, name);
        var safe = (RectTransform)chip.GetComponentInParent<SafeAreaFitter>().transform;
        var min = safe.anchorMin;
        var max = safe.anchorMax;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        var local = Root().Resolve<TableLocalizer>();
        int subscriptions = hub.SubscriberCount<StageArrived>();
        var arc = Ui.InScene<SkillArc>();
        var stick = Ui.InScene<FloatingStick>();
        var old = Camera.main.aspect;
        try
        {
            foreach (int width in layouts ? new[] { 1080, 1600 } : new[] { 1280 })
            {
                Camera.main.aspect = width / 720f;
                foreach (bool right in layouts ? new[] { false, true } : new[] { false })
                {
                    if (layouts)
                    {
                        safe.anchorMin = new Vector2((right ? 8 : 60) / (float)width, .025f);
                        safe.anchorMax = new Vector2(1 - (right ? 60 : 8) / (float)width, .99f);
                    }
                    foreach (bool pseudo in layouts ? new[] { false, true } : new[] { false })
                    {
                        var words = local;
                        if (pseudo)
                        {
                            LocalizationTable Table(string key) => UnityEditor.AssetDatabase.LoadAssetAtPath<LocalizationTable>(
                                $"Assets/_Project/Data/Localisation/{key}.asset");
                            words = new TableLocalizer(new[] { Table("English"), Table("Pseudo") }, "qps-ploc");
                        }
                        if (State.ArenaObjective == ArenaObjective.DoubleBoss)
                            LocalizePair(words);
                        chip.Construct(hub, _game.Run, words);
                        Assert.AreEqual(subscriptions, hub.SubscriberCount<StageArrived>());
                        chip.SendMessage("Update");
                        var suffix = layouts ? $"-{width}-{(right ? "right" : "left")}-{(pseudo ? "pseudo" : "en")}" : "";
                        BondG5Tests.CapturePanel(arc, $"floor-{_hero}-{name}{suffix}", State, true, () =>
                        {
                            if (State.ArenaObjective == ArenaObjective.DoubleBoss)
                                ValidateBands(safe, pseudo);
                            stick.SendMessage("LateUpdate");
                            Arrows.LateTick();
                        }, width);
                        Canvas.ForceUpdateCanvases();
                        line.ForceMeshUpdate();
                        caption.ForceMeshUpdate();
                        Assert.AreEqual(pseudo, line.text.StartsWith("["), line.text);
                        Assert.IsFalse(line.raycastTarget || caption.raycastTarget);
                        Assert.IsFalse(line.isTextOverflowing || caption.isTextOverflowing, line.text);
                        Assert.AreEqual(1, line.textInfo.lineCount, line.text);
                        Assert.AreEqual(1, caption.textInfo.lineCount, caption.text);
                        if (success != null)
                        {
                            var message = Ui.Read<StageReadout, TMP_Text>(chip, "_success");
                            Assert.IsTrue(message.gameObject.activeInHierarchy);
                            Assert.AreEqual(1, safe.GetComponentsInChildren<RectTransform>().Count(r =>
                                r.name == "Objective complete"));
                            message.ForceMeshUpdate();
                            string translated = success == "HUNT COMPLETE" ? "[HÛÑT ÇÔMPLÉTÉ ·····]" :
                                "[SÛRVÎVÁL ÇÔMPLÉTÉ ······]";
                            Assert.AreEqual(pseudo ? translated : success, message.text);
                            Assert.IsFalse(message.raycastTarget || message.isTextOverflowing);
                            Assert.AreEqual(1, message.textInfo.lineCount);
                            var bounds = new Vector3[4];
                            message.rectTransform.GetWorldCorners(bounds);
                            foreach (var corner in bounds)
                                Assert.IsTrue(safe.rect.Contains(safe.InverseTransformPoint(corner)));
                        }
                        bool rest = State.ArenaPhase == ArenaRunPhase.Rest;
                        int value = rest ? Mathf.CeilToInt(State.ArenaRestRemaining) :
                            State.ArenaObjective == ArenaObjective.Survival ? Mathf.CeilToInt(State.ArenaSurvivalRemaining) : State.EnemiesLeft;
                        StringAssert.Contains(value.ToString(), line.text);
                        StringAssert.Contains((rest ? State.ArenaPreviewWave : State.ArenaWave).ToString(), caption.text);
                        if (!pseudo)
                        {
                            string label = State.ArenaObjective == ArenaObjective.DoubleBoss ? "DUO" :
                                State.ArenaObjective == ArenaObjective.Survival ? "SURVIVE" :
                                State.ArenaObjective.ToString().ToUpperInvariant();
                            if (line.color == Palette.Player && State.ArenaObjective != ArenaObjective.Survival)
                                StringAssert.EndsWith(label, caption.text);
                            else
                                StringAssert.StartsWith(label, line.text);
                        }
                        if (emphasis.HasValue)
                            Assert.AreEqual(emphasis.Value, line.color == Palette.Player, name);
                        var corners = new Vector3[4];
                        line.rectTransform.GetWorldCorners(corners);
                        foreach (var corner in corners)
                            Assert.IsTrue(safe.rect.Contains(safe.InverseTransformPoint(corner)), line.text);
                        foreach (var arrow in safe.GetComponentsInChildren<ArrivalMarker>())
                            Assert.IsFalse(arrow.raycastTarget);
                    }
                }
            }
        }
        finally
        {
            safe.anchorMin = min;
            safe.anchorMax = max;
            Camera.main.aspect = old;
            if (State.ArenaObjective == ArenaObjective.DoubleBoss)
                LocalizePair(local);
            chip.Construct(hub, _game.Run, local);
            chip.SendMessage("Update");
            stick.SendMessage("LateUpdate");
            Arrows.LateTick();
        }
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator WalkAndRead([ValueSource(nameof(Heroes))] string hero)
    {
        _hero = hero;
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .05f;
        _pad = InputSystem.AddDevice<Gamepad>();
        var listener = AudioListener.volume;
        try
        {
            var id = new ContentId("character." + hero);
            _game = new ArenaJourney();
            yield return _game.Begin(id);
            yield return _game.Start(id, 298, ObserveFloor);
            AudioListener.volume = 0;
            var seen = new System.Collections.Generic.HashSet<ArenaObjective>();
            for (int wave = 1; wave <= 10; wave++)
            {
                yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "opening " + wave);
                Assert.AreEqual(wave, State.ArenaWave);
                var card = State.ArenaObjective;
                bool first = seen.Add(card);
                Pause.Resume(PauseReason.Menu);
                float start = State.Time;
                while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time < start + 60)
                {
                    if (first && State.Time > start + 1.8f &&
                        (card != ArenaObjective.Hunt || State.ArenaHuntTarget(0) > 0))
                    {
                        if (hero == "ranger" && card != ArenaObjective.Boss)
                            ReadFloor(card.ToString(), true);
                        first = false;
                    }
                    if (!first)
                    {
                        var body = FirstBody();
                        if (body != null)
                            PierceLive(body.Id);
                    }
                    Ui.Combat.Health.Heal(100);
                    yield return null;
                }
                Assert.IsFalse(first);
                Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
                Assert.Zero(_fired);
                if (wave == 10)
                {
                    yield return null;
                    ReadFloor("rest");
                }
            }
            yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "W11");
            Assert.AreEqual(ArenaObjective.Hazard, State.ArenaObjective);
            Assert.AreEqual(7, seen.Count);
            // SE also exercises a live Lunger cancellation for the two heroes
            // whose auto-attacks leave it alive. Reopen for a clear walk as well.
            bool lane = hero != "dervish";
            for (int i = 0; i < (lane ? 6 : 5); i++)
            {
                if (i > 0)
                {
                    Pause.Pause(PauseReason.Menu);
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "abandon strike");
                    _game = new ArenaJourney();
                    yield return _game.Reopen(ObserveFloor);
                    yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "replayed W11");
                    AudioListener.volume = 0;
                }
                yield return Escape(i == 5 ? 4 : i, lane && i == 4, i == 5);
            }
        }
        finally
        {
            AudioListener.volume = listener;
        }
    }

    private bool ClearLunger()
    {
        foreach (var actor in Ui.Enemies.Registry.Alive)
            if (actor.IsAlive && actor.Spec.Behaviour == EnemyBehaviourKind.Lunger)
            {
                PierceLive(actor.Id);
                return true;
            }
        return false;
    }

    private IEnumerator Escape(int corner, bool cancel, bool removeLunger)
    {
        var view = _game.Scope.Resolve<ArenaStrikeView>();
        Assert.IsNotNull(view.Strip);
        Assert.IsFalse(view.Strip.gameObject.activeSelf);
        var where = corner == 0 ? Vector3.zero : new Vector3(corner <= 2 ? -17 : 17, 0, corner % 2 == 0 ? -17 : 17);
        float start = State.Time;
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.Time >= start + .75f, "spend move");
        _game.Run.MovementSkill();
        yield return WaitFor(() => !Ui.Combat.Charge.IsActive && !Ui.Combat.Charge.IsReady, "cooldown");
        Player.Teleport(where);
        yield return WaitFor(() => _strike.Phase == StrikePhase.Warning || State.Time > start + 3, "lock");
        Assert.AreEqual(StrikePhase.Warning, _strike.Phase, $"{corner} at {Player.Position}");
        Assert.Less(Vector3.Distance(where, Player.Position), .35f);
        Assert.IsFalse(Ui.Combat.Charge.IsReady);
        Assert.IsFalse(Ui.Combat.Charge.IsActive);
        Assert.IsTrue(view.Strip.gameObject.activeSelf);
        Assert.AreEqual(2.5f, view.Strip.localScale.x);
        Assert.AreEqual(10, view.Strip.localScale.y);
        float locked = State.Time;
        float hp = State.PlayerHp;
        Vector3 centre = view.Strip.position;
        Assert.IsFalse(_strike.Across);
        if (corner == 0)
        {
            Ui.OpenPause();
            yield return null;
            Ui.OpenSkills();
            yield return null;
            Ui.CloseSkills();
            Assert.AreEqual(locked, State.Time);
            Assert.AreEqual(0, _strike.Progress);
            Ui.Resume();
            // A live target puts real returning axes and crescent trails across the strip.
            if (_hero != "ranger")
            {
                var target = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), Point.UnitZ * 5);
                Ui.Combat.Targeter.Focus(target.Id);
            }
        }
        yield return WaitFor(() => State.Time >= locked + .32f, "reaction");
        string suffix = cancel ? "Lane" : corner.ToString();
        ReadFloor("lock" + suffix, corner == 0 && _hero == "ranger");
        float sign = where.x > 0 ? -1 : 1;
        var stick = Ui.InScene<FloatingStick>();
        var finger = new PointerEventData(EventSystem.current) { pointerId = 24 };
        if (corner == 4)
        {
            var knob = Ui.Read<FloatingStick, RectTransform>(stick, "_knob");
            finger.position = RectTransformUtility.WorldToScreenPoint(null, knob.position);
            stick.OnPointerDown(finger);
            finger.position += Vector2.right * sign * 80 * StickShaper.PixelsPerDp(Screen.dpi);
            stick.OnDrag(finger);
            Assert.Less(Ui.Read<FloatingStick, Vector2>(stick, "_reported").x, -.99f);
        }
        else
            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.right * sign });
        bool crossed = false, trail = false, overlap = false;
        while (State.Time < locked + 1.65f && _fired == 0)
        {
            yield return null;
            // The panther materializes partway through this warning.
            if (removeLunger)
                removeLunger = !ClearLunger();
            Assert.AreEqual(centre, view.Strip.position);
            if (!trail && corner == 0 && State.Time >= locked + .52f)
            {
                trail = true;
                ReadFloor("trail");
            }
            Assert.IsFalse(Ui.Combat.Charge.IsActive);
            if (!overlap && corner >= 3 && State.Time >= locked + 1.3f)
            {
                overlap = true;
                ReadFloor("overlap" + suffix);
            }
            if (!crossed && Mathf.Abs(Player.Position.x - centre.x) > 1.25f)
            {
                Assert.IsFalse(Ui.Combat.Charge.IsReady);
                crossed = true;
                ReadFloor("clear" + suffix);
            }
        }
        if (corner == 4)
            stick.OnPointerUp(finger);
        else
            InputSystem.QueueStateEvent(_pad, new GamepadState());
        Assert.IsTrue(crossed);
        if (cancel)
        {
            Assert.Zero(_fired);
            Assert.AreEqual(StrikePhase.Hidden, _strike.Phase);
            Assert.IsFalse(view.Strip.gameObject.activeSelf);
            yield break;
        }
        Assert.AreEqual(1, _fired);
        Assert.AreEqual(StrikePhase.Fade, _strike.Phase);
        Assert.AreEqual(hp, State.PlayerHp);
        if (corner == 0)
            ReadFloor("impact");
        Assert.That(State.Time - locked, Is.InRange(1.499f, 1.551f));
        Debug.Log($"AR24 {_hero} corner={corner} lock={where} centre={centre} end={Player.Position} elapsed={State.Time - locked:F3} hp={hp}");
        yield return WaitFor(() => _strike.Phase == StrikePhase.Hidden, "fade complete");
        Assert.IsFalse(view.Strip.gameObject.activeSelf);
        if (corner == 4)
        {
            var hub = _game.Scope.Resolve<DomainEventHub>();
            var same = view.Strip;
            for (int i = 0; i < 104; i++)
            {
                hub.Publish(new ArenaStrikeCue(StrikePhase.Warning, Point.Zero, true, 2.5f, 10, .5f));
                Assert.AreSame(same, view.Strip);
                Assert.IsTrue(same.gameObject.activeSelf);
                hub.Publish(new ArenaStrikeCue(StrikePhase.Fade, Point.Zero, true, 2.5f, 10, .9f));
                hub.Publish(default(ArenaStrikeCue));
                Assert.IsFalse(same.gameObject.activeSelf);
            }
        }
    }
}
#endif
