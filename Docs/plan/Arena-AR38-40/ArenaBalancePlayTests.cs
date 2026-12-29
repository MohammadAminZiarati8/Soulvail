#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using UnityEngine.SceneManagement;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using TMPro;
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
public sealed class ArenaBalancePlayTests
{
    private ArenaJourney _game;
    private RunState State => _game.State;
    private AxeMasterCampaignDriver Ui => _game.Controls;
    private string _dir, _key;
    private ContentCatalog Catalog => Root().Resolve<ContentCatalog>();
    private PathSpec _path;
    private Gamepad _pad;
    private double _start, _tree, _choice, _available, _cap;
    private double Now => Time.realtimeSinceStartupAsDouble - _start;
    private bool _timed;

    private IEnumerator Think(float seconds)
    {
        if (_timed)
            yield return new WaitForSecondsRealtime(seconds);
        else
            yield return null;
    }

    private IEnumerator Shop()
    {
        var before = Now;
        var panel = Ui.InScene<TreeViewPresenter>();
        var cards = Ui.Read<TreeViewPresenter, PathCardsView>(panel, "_pathCards");
        Ui.OpenTree();
        yield return Think(1.5f);
        if (State.IsPathChoiceOpen)
        {
            Ui.Click(cards.Card(State.Character.PathIds.ToList().IndexOf(_path.Id)), "preview");
            yield return Think(5);
            Ui.Click(Ui.Read<PathCardsView, Button>(cards, "_choose"), "confirm");
            _choice = Now;
        }
        var card = Ui.Read<TreeViewPresenter, TreeDetailCard>(panel, "_card");
        foreach (var branch in ArenaPilot.Branches(Catalog, _path, State))
            for (int tier = 1; tier <= branch.TierCount && State.SkillPoints > 0; tier++)
            {
                var id = branch.Tier(tier)[0];
                if (!State.IsNodeAvailable(id))
                    continue;
                var row = Ui.TreeRow(branch.Tier(1)[0]);
                Ui.Click(Ui.Read<TreeNodeButton, Button>(row, "_button"), "inspect");
                yield return Think(1.25f);
                Ui.Click(Ui.Read<TreeDetailCard, Button>(card, "_learn"), "learn");
                Assert.Contains(id, State.TakenNodeIds.ToArray());
            }
        Ui.CloseTree();
        Ui.Resume();
        yield return null;
        _tree += Now - before;
    }

    private void Capture(string label)
    {
        if (Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE") == null)
            return;
        var arc = Ui.InScene<SkillArc>();
        var fit = arc.GetComponentInParent<Canvas>().rootCanvas.GetComponentsInChildren<SafeAreaFitter>(true);
        Assert.IsNotEmpty(fit);
        foreach (bool left in new[] { true, false })
        {
            var restore = fit.Select(f => (r: (RectTransform)f.transform, lo: ((RectTransform)f.transform).anchorMin,
                hi: ((RectTransform)f.transform).anchorMax)).ToArray();
            BondG5Tests.CapturePanel(arc, _key + "-" + label + (left ? "-L" : "-R"), State, true, () =>
            {
                foreach (var box in restore)
                {
                    box.r.anchorMin = new Vector2(left ? .05f : 0, .025f);
                    box.r.anchorMax = new Vector2(left ? 1 : .95f, .975f);
                }
            });
            foreach (var box in restore)
            {
                box.r.anchorMin = box.lo;
                box.r.anchorMax = box.hi;
            }
        }
    }

    [UnityTest, Timeout(3600000)]
    public IEnumerator Earned([Values("1-normal", "1-orbit", "1-kite", "7-normal", "7-orbit", "7-kite")] string arm)
        => Play("packleader", arm);

    [UnityTest, Timeout(3600000)]
    public IEnumerator Natural([Values("ranger.marksman", "ranger.skirmisher", "ranger.echo-archer",
        "packleader", "axe-master", "soul-bond", "bladedancer")] string key)
        => Play(key, null);

    private IEnumerator Play(string key, string arm)
    {
        _game = new ArenaJourney();
        yield return LoadBoot(PlayerProfile.Default);
        _key = key;
        _dir = Environment.GetEnvironmentVariable("BALANCE");
        _path = Catalog.Path(new ContentId("path." + key));
        int seed = int.Parse(arm?.Split('-')[0] ?? Environment.GetEnvironmentVariable("SEEDS"));
        if (arm != null)
            _dir = Directory.CreateDirectory(Path.Combine(_dir, arm)).FullName;
        int stop = int.Parse(Environment.GetEnvironmentVariable("STOP") ?? "15");
        _timed = Environment.GetEnvironmentVariable("TIMED") == "1";
        var old = Time.captureDeltaTime;
        var scale = Time.timeScale;
        _pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            Time.captureDeltaTime = _timed ? 0 :
                Environment.GetEnvironmentVariable("FAST") == "1" ? .1f : .05f;
            yield return _game.Begin(_path.CharacterId);
            _start = Time.realtimeSinceStartupAsDouble;
            _tree = _available = _choice = _cap = 0;
            var writer = Root().Resolve<ArenaSaveWriter>();
            Assert.True(writer.Prepare(_path.CharacterId, seed, Guid.NewGuid()).Result);
            Root().Resolve<PendingRun>().Resume(Root().Resolve<SavedArena>().Value);
            yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
            yield return WaitFor(RunReady, "Arena");
            var scope = LifetimeScope.Find<RunScope>().Container;
            Ui.AttachToRun(scope.Resolve<RunSession>());
            Assert.AreEqual(_path.CharacterId, State.CharacterId);
            var hub = scope.Resolve<DomainEventHub>();
            string policy = arm != null ? "normal" : Environment.GetEnvironmentVariable("POLICY") ?? "normal";
            bool orbit = policy == "carry-orbit";
            var pilot = new ArenaPilot(_game.Run, Ui.Enemies, hub, orbit ? "orbit" : policy);
            int wave = 0, bought = 0, attacks = 0;
            var current = State.ArenaObjective;
            float hurt = 0, start = 0, retreatUntil = 0;
            bool shot = false;
            hub.Subscribe<PlayerAttacked>(_ => attacks++);
            hub.Subscribe<CrescentStarted>(_ => attacks++);
            hub.Subscribe<PlayerDamaged>(x => hurt += x.ToHp);
            string file = Path.Combine(_dir, key + ".csv");
            File.WriteAllText(file, "path,seed,wave,card,event,elapsed,combat,wall,tree,available,choice,cap,level,ranks,hp,max,heal,hurt,base,attacks\n");
            void Log(string edge)
            {
                string row = FormattableString.Invariant($"{key},{seed},{State.ArenaWave},{current},{edge},{State.ArenaTotals.Elapsed:F3},{State.ArenaCombatSeconds:F3},{Now:F3},{_tree:F3},{_available:F3},{_choice:F3},{_cap:F3},{State.Level},{State.TakenNodeCount},{State.PlayerHp:F2},{State.PlayerMaxHp:F2},{State.ArenaBossRecovery:F2},{hurt:F2},{State.ArenaTotals.BaseDue},{attacks}");
                File.AppendAllText(file, row + "\n");
                Debug.Log("AR38 " + row);
            }
            while (_game.Run.IsRunning)
            {
                if (_game.Writing)
                {
                    yield return null;
                    continue;
                }
                int w = State.ArenaWave;
                if (State.Level >= 11 && _available == 0)
                    _available = Now;
                if (State.Level == 30 && _cap == 0)
                    _cap = Now;
                if (w != wave)
                {
                    wave = w;
                    if (arm != null && w == 13)
                    {
                        Assert.AreEqual(29, State.TakenNodeCount);
                        policy = arm.Split('-')[1];
                        if (policy != "normal")
                            pilot = new ArenaPilot(_game.Run, Ui.Enemies, hub, policy);
                    }
                    current = State.ArenaObjective;
                    shot = false;
                    start = State.ArenaCombatSeconds;
                    Log("open");
                }
                if (!shot && State.ArenaPhase == ArenaRunPhase.Combat && (w is 3 or 5 or 10 or 20 ||
                    State.ArenaObjective is ArenaObjective.Hazard or ArenaObjective.DoubleBoss) && State.ArenaCombatSeconds - start >= 3)
                {
                    shot = true;
                    Capture(w.ToString());
                }
                if (State.ArenaPhase == ArenaRunPhase.Rest && bought != w)
                {
                    bought = w;
                    Log("clear");
                    if (w == stop)
                    {
                        Assert.True(scope.Resolve<RunTicker>().FinishArena(true));
                        break;
                    }
                    if (State.SkillPoints > 0)
                        yield return Shop();
                }
                if (State.ArenaCombatSeconds - start > 165)
                {
                    Log("timeout");
                    Ui.OpenPause();
                    Assert.True(scope.Resolve<RunTicker>().FinishArena(true));
                    break;
                }
                // Separate physics check for a completed passive build. Only
                // W13 onward counts, with unassisted health carried thereafter.
                if (orbit && w <= 12)
                {
                    ClearSetup();
                    yield return null;
                    continue;
                }
                if (orbit)
                    Assert.AreEqual(29, State.TakenNodeCount);
                var v = pilot.Move();
                if (policy == "edge")
                {
                    var p = State.PlayerPosition;
                    if (Math.Abs(p.X) > 16 && p.X * v.X > 0 || Math.Abs(p.Z) > 16 && p.Z * v.Y > 0)
                        retreatUntil = State.Time + .9f;
                    if (State.Time < retreatUntil)
                        v = System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(-p.X, -p.Z));
                }
                if (Time.frameCount % 200 == 0)
                    Debug.Log($"pilot {key} {State.CharacterId} {State.Time} {State.PlayerPosition} {State.PlayerHp} {v} {attacks}");
                InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = new Vector2(v.X, v.Y) });
                yield return null;
            }
            double end = Now;
            Log("end");
            var result = Ui.InScene<RunEndPresenter>();
            yield return WaitFor(() => result.IsShown && !_game.Writing, "paid");
            var retry = Ui.Read<RunEndPresenter, Button>(result, "_retry");
            yield return WaitFor(() => retry.IsInteractable(), "Retry available");
            var store = Root().Resolve<ISaveStore>();
            var receipt = store.LoadProfile().Result.Value;
            var saved = store.LoadArena().Result.Value;
            Assert.AreEqual(ArenaState.Paid, writer.State);
            Assert.AreEqual(State.ArenaTotals, saved.Totals);
            Assert.AreEqual(saved.Stamp.AttemptId, receipt.Arena.Receipt.Value.AttemptId);
            Assert.AreEqual(State.ArenaTotals.BaseDue, receipt.Arena.Receipt.Value.BasePaid);
            var balance = receipt.Shards;
            var root = Ui.Read<RunEndPresenter, Button>(result, "_return").transform.parent;
            string Read(string path) => root.Find(path).GetComponent<TMP_Text>().text;
            var t = State.ArenaTotals;
            Assert.AreEqual(t.BaseDue.ToString(), Read("Rewards/base/Value"));
            Assert.AreEqual(t.BaseDue.ToString(), Read("credited/Value"));
            Assert.AreEqual(t.ClearShards.ToString(), Read("Rewards/wavePay/Value"));
            Assert.AreEqual(t.BossShards.ToString(), Read("Rewards/bossPay/Value"));
            Assert.AreEqual(500 + t.BaseDue, balance);
            Log("paid");
            yield return Think(2);
            Ui.Click(retry, "Retry");
            yield return WaitFor(() => result == null && RunReady(), "next opening");
            yield return WaitFor(() => LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>().State.ArenaWarnings > 0, "fresh warning");
            File.AppendAllText(Path.Combine(_dir, "settled.csv"), FormattableString.Invariant($"{key},{seed},{t.Reached},{t.Cleared},{t.BaseDue},{balance},{end:F3},{Now - end:F3},{Now:F3}\n"));
        }
        finally
        {
            Time.captureDeltaTime = old;
            InputSystem.RemoveDevice(_pad);
            Time.timeScale = scale;
        }
    }

    private void ClearSetup()
    {
        Ui.Combat.Health.Heal(10000);
        foreach (var actor in Ui.Enemies.Registry.Alive)
            if (actor.IsAlive)
                Ui.Enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, Ui.Combat);
    }

    [UnityTearDown]
    public IEnumerator Clean()
    {
        Assert.True(Directory.Exists(Path.Combine(Application.persistentDataPath, SaveShelter.FolderName)));
        yield return RestoreMenu(1);
        File.Delete(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName));
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore");
    }
}
#endif
