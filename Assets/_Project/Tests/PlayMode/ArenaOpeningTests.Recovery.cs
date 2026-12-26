#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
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

namespace Soulvail.Tests.PlayMode;

/// <summary>Replay disposable files under a new Boot, optionally in a second Editor process.</summary>
public sealed partial class ArenaOpeningTests
{
    private IEnumerator RestartsAtRest()
    {
        foreach (int wave in new[] { 3, 5 })
        {
            foreach (var name in Slots)
                File.Copy(Copy(-wave, name), Live(name), true);
            for (int repeat = 0; repeat < 2; repeat++)
            {
                _game = new ArenaJourney();
                int previews = 0;
                yield return _game.Reopen(() =>
                {
                    Observe();
                    var hub = _game.Scope.Resolve<DomainEventHub>();
                    hub.Subscribe<ArenaRestStarted>(_ => Pause.Pause(PauseReason.Menu));
                    hub.Subscribe<ArenaSectorPreview>(_ => previews++);
                    hub.Subscribe<ArenaWaveCleared>(_ => Assert.Fail("clear repeated during rest"));
                });
                Camera.main.aspect = 16f / 9;
                CheckFiles(-wave);
                Assert.AreEqual((wave, wave, wave + 1, wave == 5 ? 50L : 15L, wave == 5 ? 1 : 0),
                    (State.ArenaWave, State.ArenaTotals.Cleared, State.ArenaPreviewWave,
                    State.ArenaTotals.BaseDue, State.ArenaTotals.Bosses));
                Assert.AreEqual(Saved.Totals, State.ArenaTotals);
                Assert.AreEqual((Saved.Build.Hp, Saved.Build.Shield, Saved.Build.Level, Saved.Build.Xp,
                    Saved.Build.Pending, Saved.Build.PathId, Saved.Recovered.Value, Saved.RestSeconds),
                    (State.PlayerHp, State.PlayerShield, State.Level, State.Xp,
                    State.SkillPoints, State.PathId, State.ArenaBossRecovery, State.ArenaRestRemaining));
                Assert.AreEqual(Saved.Build.Taken, State.TakenNodeIds);
                Assert.AreEqual(Saved.Build.Manual, State.ManualSkillIds);
                Assert.AreEqual(File.ReadAllText(Copy(-wave, "probe")), Observed());
                var scope = Ui.InScene<RunScope>();
                float now = State.Time;
                scope.SendMessage("OnApplicationPause", true);
                scope.SendMessage("OnApplicationPause", true);
                Pause.Resume(PauseReason.Menu);
                yield return null;
                Assert.IsTrue(Pause.IsPaused);
                Assert.Zero(Time.timeScale);
                scope.SendMessage("OnApplicationPause", false);
                scope.SendMessage("OnApplicationPause", false);
                yield return null;
                Assert.AreEqual(now, State.Time);
                yield return WaitFor(() => previews > 0, "restored preview");
                Assert.LessOrEqual(State.Time - now, .101f);
                Shot("rest-replay");
                if (repeat == 0)
                {
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.left });
                    yield return WaitFor(() => State.ArenaRestRemaining < .25f, "late preview");
                    InputSystem.QueueStateEvent(_pad, new GamepadState());
                    Ui.OpenTree();
                    float remaining = State.ArenaRestRemaining;
                    yield return null;
                    Assert.AreEqual(remaining, State.ArenaRestRemaining);
                    Ui.CloseTree();
                    CheckFiles(-wave);
                }
                else
                {
                    if (wave == 3 && _hero == "ranger")
                        yield return LockedAdmission(wave);
                    yield return WaitFor(() => State.ArenaWave == wave + 1 && !_game.Writing, "next opening");
                    Assert.AreEqual(wave * 2 + 2, Saved.Stamp.Revision);
                    Assert.AreEqual(wave, Saved.Totals.Cleared);
                    Assert.AreEqual(wave + 1, Saved.Totals.Reached);
                    Assert.AreEqual(0, State.ArenaWarnings);
                    foreach (var name in Slots)
                        File.Copy(Live(name), Copy(10 + wave, name), true);
                    CheckFiles(10 + wave);
                    Pause.Resume(PauseReason.Menu);
                    yield return WaitFor(() => _arrival != null, "post-rest materialization");
                    if (wave == 5)
                    {
                        Ui.Combat.ApplyDamage(12, State.Time);
                        _game.Run.MovementSkill();
                        yield return null;
                        CheckFiles(15);
                    }
                }
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "rest interruption");
            }
            if (wave == 5)
            {
                _game = new ArenaJourney();
                yield return _game.Reopen(Observe);
                CheckFiles(15);
                Assert.AreEqual(Saved.Build.Hp, State.PlayerHp);
                Assert.AreEqual((6, 5, 1, 50L), (State.ArenaWave, State.ArenaTotals.Cleared,
                    State.ArenaTotals.Bosses, State.ArenaTotals.BaseDue));
                var disk = (LocalJsonSaveStore)Root().Resolve<ISaveStore>();
                bool replaced = false;
                disk.ObserveWrite = (file, step) =>
                {
                    if (file != LocalJsonSaveStore.ArenaFileName || step != LocalJsonSaveStore.WriteStep.Verified)
                        return;
                    replaced = true;
                    throw new IOException("Terminal acknowledgement lost");
                };
                try
                {
                    Assert.IsTrue(_game.Ticker.FinishPractice(true));
                    yield return _game.Acknowledged();
                    Assert.IsTrue(replaced);
                    Assert.IsTrue(_game.Ticker.OrderedSave.Result);
                }
                finally
                {
                    disk.ObserveWrite = null;
                }
                Assert.AreEqual(550, _game.Settle());
                yield return _game.Home(true);
            }
        }
    }

    private IEnumerator LockedAdmission(int wave)
    {
        var writer = Root().Resolve<ArenaSaveWriter>();
        var scope = Ui.InScene<RunScope>();
        using (File.Open(Live("arena.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            yield return WaitFor(() => writer.RequiresRetry, "failed opening replacement");
            Assert.IsFalse(_game.Ticker.OrderedSave.Result);
            Assert.AreEqual(ArenaPhase.Rest, Saved.Phase);
            CheckFiles(-wave);
            var frozen = (State.Time, State.ArenaTotals, State.MovementSkillReadyCharges);
            scope.SendMessage("OnApplicationPause", true);
            scope.SendMessage("OnApplicationPause", false);
            _game.Run.MovementSkill();
            Assert.IsFalse(_game.Ticker.FinishPractice(true));
            yield return null;
            yield return null;
            Assert.AreEqual(frozen, (State.Time, State.ArenaTotals, State.MovementSkillReadyCharges));
            Assert.IsTrue(writer.RequiresRetry);
            Assert.Zero(State.ArenaWarnings);
        }
        var retry = GameObject.Find("Save feedback/Notice/Retry save").GetComponent<UnityEngine.UI.Button>();
        Shot("local-error", retry);
        Ui.Click(retry, "retry exact frozen opening");
        yield return _game.Acknowledged();
        Assert.IsFalse(writer.RequiresRetry);
        Assert.IsTrue(_game.Ticker.OrderedSave.Result);
        Assert.IsNull(GameObject.Find("Save feedback"));
        Shot("retried");
    }

    private IEnumerator AlternateCampaign(string mode, int seed)
    {
        foreach (var name in Slots)
            File.Copy(Copy(5, name), Live(name), true);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "start independent Campaign");
        var root = Root();
        var hero = AxeMasterCampaignDriver.Beastmaster;
        var place = new ContentId(mode);
        var profiles = root.Resolve<ProfileStore>();
        var store = root.Resolve<ISaveStore>();
        var catalog = root.Resolve<ContentCatalog>();
        var before = File.ReadAllBytes(Live("arena.json"));
        void Unchanged() => CollectionAssert.AreEqual(before, File.ReadAllBytes(Live("arena.json")));
        Assert.IsTrue(profiles.Update(p => p.WithHaptics(!p.HapticsEnabled).WithFinished(ArenaAccess.Jungle)
            .WithUnlocked(new[] { hero }).WithSelection(hero, place)).Result);
        Unchanged();
        var stage = new TestStart(catalog).At(place, hero, seed, new SeededRandom(seed).Capture(), 25);
        var campaign = root.Resolve<SavedRun>();
        campaign.Set(stage);
        root.Resolve<PendingRun>().Resume(stage);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Run);
        yield return WaitFor(RunReady, "other hero Test Start");
        var scope = Ui.InScene<RunScope>().Container;
        var run = scope.Resolve<RunSession>();
        Ui.AttachToRun(run);
        Ui.OpenTree();
        Ui.ChooseAxeMaster();
        var path = catalog.Path(AxeMasterCampaignDriver.AxeMaster);
        catalog.TryGetTreeFor(hero, out var tree);
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
            Ui.Learn(branch, branch.TierCount);
        Ui.CloseTree();
        run.SetAutoCast(AxeMasterCampaignDriver.Hurl, false);
        Ui.Resume();
        yield return Ui.ShortenEncounter(() => campaign.Value.StageIndex == 26);
        yield return WaitFor(() => !scope.Resolve<SaveWriter>().IsWriting, "Campaign stage write");
        var control = store.LoadRun().Result.Value;
        Assert.AreEqual(26, control.StageIndex);
        Unchanged();
        Ui.OpenPause();
        Ui.Click(Ui.Read<PausePresenter, UnityEngine.UI.Button>(Ui.InScene<PausePresenter>(), "_quit"), "Quit");
        yield return WaitFor(MenuReady, "after other hero");
        Unchanged();
        _game = new ArenaJourney();
        yield return _game.Reopen(Observe);
        Assert.AreEqual(("character.ranger", 5, Saved.Build.PathId), (State.CharacterId.Value, State.ArenaWave, State.PathId));
        Assert.AreNotEqual(path.Id, State.PathId);
        Assert.AreEqual(control.TakenNodeIds, Root().Resolve<SavedRun>().Value.TakenNodeIds);
        Unchanged();
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "Campaign Continue button");
        Ui.Click(Ui.Read<MenuPresenter, UnityEngine.UI.Button>(Menu(), "_continue"), "Continue other hero");
        yield return WaitFor(RunReady, "Campaign Continue between Arena restarts");
        var state = Ui.InScene<RunScope>().Container.Resolve<RunSession>().State;
        Assert.AreEqual((hero, place, path.Id, 26, seed),
            (state.CharacterId, state.ModeId, state.PathId, state.StageIndex, state.Seed));
        Assert.AreEqual(control.TakenNodeIds, state.TakenNodeIds);
        Assert.AreEqual(control.ManualSkillIds, state.ManualSkillIds);
        Assert.IsFalse(state.IsAutoCast(AxeMasterCampaignDriver.Hurl));
        Unchanged();
        // Give the player view and following camera a rendered frame after Continue.
        yield return null;
        yield return null;
        Unchanged();
        BondG5Tests.CapturePanel(Ui.InScene<SkillArc>(), mode + "-continue", state, true);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "return to Arena");
        Unchanged();
        Debug.Log($"AR19 {mode} seed={seed} {state.PathId} Continue 26, inactive Arena identical");
    }
}
#endif
