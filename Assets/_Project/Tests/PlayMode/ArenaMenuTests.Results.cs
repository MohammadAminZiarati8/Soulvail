using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaMenuTests
{
    private RunEndPresenter Panel => _ui.InScene<RunEndPresenter>();
    private Button Home => Field<Button>(Panel, "_return");
    private Button Retry => Field<Button>(Panel, "_retry");
    private Button Bonus => Field<Button>(Panel, "_bonus");
    private static ISaveStore Disk => Root().Resolve<ISaveStore>();

    private static void Replace(object owner, string name, object value) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

    private sealed class Source : IArenaBonusSource
    {
        public ArenaOffer Kind = ArenaOffer.Reward;
        public bool InitializationFailure;
        public bool? SupporterConfirmed;
        public TaskCompletionSource<(ArenaStamp, ArenaBonus)> Completion;
        public int Requests;
        public CancellationToken Lifetime;
        public ArenaOffer Offer(ArenaStamp result) =>
            InitializationFailure ? throw new IOException() :
            Kind == ArenaOffer.Supporter && SupporterConfirmed != true ? ArenaOffer.Unavailable : Kind;

        public Task<(ArenaStamp, ArenaBonus)> Request(ArenaStamp result, CancellationToken cancellation)
        {
            Requests++;
            Lifetime = cancellation;
            Completion = new();
            return Completion.Task; // Even a non-cooperative provider can deliver a late reply.
        }
    }

    private void CheckResult(string tag, int startingBalance)
    {
        var terminal = Disk.LoadArena().Result.Value;
        var profile = Disk.LoadProfile().Result.Value;
        Assert.IsTrue(Saved.Matches(terminal));
        Assert.AreEqual(Writer.State, ArenaState.Paid);
        var receipt = profile.Arena.Receipt.Value;
        var t = terminal.Totals;
        Assert.AreEqual((terminal.Stamp.Lineage, terminal.Stamp.Sequence, terminal.Stamp.AttemptId),
            (profile.Arena.Lineage, profile.Arena.SettledSequence, receipt.AttemptId));
        Assert.AreEqual(terminal.HeroId, receipt.HeroId);
        Assert.AreEqual(t.BaseDue, receipt.BasePaid);
        Assert.AreEqual(profile.Shards, Profiles.Current.Shards);
        Assert.AreEqual(profile.Shards - startingBalance, receipt.TotalPaid);
        Assert.AreEqual(Math.Max(t.PreviousBest, t.Reached), profile.Arena.BestWave(receipt.HeroId));
        var parent = Home.transform.parent;
        string Read(string path) => parent.Find(path).GetComponent<TMP_Text>().text;
        Assert.AreEqual(t.Reached.ToString(), Read("reached/Value"));
        Assert.AreEqual(t.Cleared.ToString(), Read("Combat/cleared/Value"));
        Assert.AreEqual(t.Kills.ToString(), Read("Combat/kills/Value"));
        Assert.AreEqual(t.Bosses.ToString(), Read("Combat/bosses/Value"));
        Assert.AreEqual(t.Damage.ToString("0.##"), Read("Combat/damage/Value"));
        long seconds = (long)t.Elapsed;
        Assert.AreEqual($"{seconds / 3600:00}:{seconds % 3600 / 60:00}:{seconds % 60:00}", Read("Combat/time/Value"));
        Assert.AreEqual(t.ClearShards.ToString(), Read("Rewards/wavePay/Value"));
        Assert.AreEqual(t.BossShards.ToString(), Read("Rewards/bossPay/Value"));
        Assert.AreEqual(t.BaseDue.ToString(), Read("Rewards/base/Value"));
        Assert.AreEqual(receipt.BonusPaid.ToString(), Read("Rewards/bonus/Value"));
        Assert.AreEqual(receipt.TotalPaid.ToString(), Read("credited/Value"));
        Assert.That(Read("Previous"), Does.Contain(t.PreviousBest == 0 ? "None" : t.PreviousBest.ToString()));
        Assert.That(Read("Record"), Does.Contain(t.PreviousBest == 0 ? "First" :
            t.PreviousBest == t.Reached ? "tied" : t.PreviousBest > t.Reached ? "stands" : "+" + (t.Reached - t.PreviousBest)));
        var title = Field<TMP_Text>(Panel, "_title").text;
        Assert.That(title, Does.Contain(terminal.Outcome == ArenaOutcome.Death ? "defeat" : "Voluntary finish"));
        Assert.That(title.ToLowerInvariant(), Does.Contain(terminal.HeroId.Value.Split('.')[1]));
        VerifyHit(Home);
        VerifyHit(Retry);
        if (Bonus.isActiveAndEnabled)
            VerifyHit(Bonus);
        AssertFit(Panel);
        Shot(Home, tag);
        Debug.Log($"AR33 {tag} {terminal.HeroId} {terminal.Stamp.Sequence} {terminal.Stamp.AttemptId} seed {terminal.Seed} " +
            $"{terminal.Outcome} {t.Reached}/{t.Cleared} prior {t.PreviousBest} {t.Elapsed:F3}s kills {t.Kills}/{t.Bosses} " +
            $"damage {t.Damage} {t.ClearShards}+{t.BossShards}+{receipt.BonusPaid} wallet {startingBalance}->{profile.Shards}");
    }

    private static void AssertFit(RunEndPresenter panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>())
        {
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing || label.isTextTruncated, label.text);
        }
    }

    private IEnumerator Finish(bool shortcut = false)
    {
        if (shortcut)
            Tap(Control("BossFinish"));
        else
        {
            _ui.OpenPause();
            Tap(Control("Finish"));
        }
        yield return null;
        VerifyHit(Control("ConfirmExit"));
        Tap(Control("ConfirmExit"));
        yield return WaitFor(() => Panel.IsShown, "paid voluntary result");
        Assert.AreEqual(ArenaOutcome.Finish, Saved.Outcome);
        yield return null;
    }

    private IEnumerator Defeat()
    {
        _ui.Combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
        Assert.IsFalse(Scope.Resolve<RunTicker>().FinishArena(true));
        Assert.IsTrue(_ui.Combat.IsDead, "the controlled hit must be lethal");
        var panel = Panel;
        var fall = Field<Soulvail.Game.Views.DervishAnimatorView>(panel, "_fall");
        float start = Time.realtimeSinceStartup;
        yield return _ui.Until(() => Writer.State == ArenaState.Paid, "terminal and receipt");
        bool animated = fall != null && fall.PresentingDeath;
        if (animated)
            Assert.IsFalse(panel.IsShown, "the fall owns presentation until its hold ends");
        yield return _ui.Until(() => panel.IsShown, "completed death presentation");
        if (fall != null)
        {
            Assert.IsFalse(fall.PresentingDeath);
            Debug.Log($"AR33 fall {fall.DeathAge:F3}s, elapsed {Time.realtimeSinceStartup - start:F3}s");
        }
        Assert.AreEqual(ArenaOutcome.Death, Saved.Outcome);
        yield return null;
    }

    private IEnumerator RetryInto(string tag)
    {
        var old = Panel;
        var terminal = Saved;
        var profile = Profiles.Current;
        var home = Home;
        var retry = Retry;
        VerifyHit(retry);
        Tap(retry);
        retry.onClick.Invoke();
        home.onClick.Invoke();
        yield return _ui.Until(() => old == null && RunReady(), "new Run scene after Retry");
        _ui.AttachToRun(Scope.Resolve<RunSession>());
        yield return WaitFor(() => State.ArenaWarnings > 0, "fresh warning");
        Assert.IsFalse(Scope.Resolve<RunPause>().IsPaused);
        Assert.AreEqual(ArenaState.Active, Writer.State);
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.AreEqual(Saved.Stamp, State.ArenaAttempt);
        Assert.AreEqual(terminal.Stamp.Sequence + 1, Saved.Stamp.Sequence);
        Assert.AreNotEqual(terminal.Stamp.AttemptId, Saved.Stamp.AttemptId);
        Assert.AreNotEqual(terminal.Seed, State.Seed);
        Assert.AreEqual(terminal.HeroId, State.CharacterId);
        Assert.AreEqual((1, 1, 0f, 0), (State.ArenaWave, State.Level, State.Xp, State.SkillPoints));
        Assert.AreEqual((0, 0, 0L, 0L, 0d), (Saved.Totals.Cleared, Saved.Totals.Bosses,
            Saved.Totals.Kills, Saved.Totals.BaseDue, Saved.Totals.Damage));
        Assert.AreEqual(State.PlayerMaxHp, State.PlayerHp);
        Assert.AreEqual(default(ContentId), State.PathId);
        Assert.IsEmpty(Saved.Build.Taken);
        Assert.IsEmpty(Saved.Build.Carry);
        Assert.AreEqual(0, State.MovementSkillCooldownFraction);
        Assert.IsFalse(Panel.IsShown);
        Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RunEndPresenter>(FindObjectsSortMode.None).Length);
        var disk = Disk.LoadProfile().Result.Value;
        Assert.AreEqual(profile.Shards, disk.Shards);
        Assert.AreEqual(profile.Arena.Receipt, disk.Arena.Receipt);
        Assert.AreEqual(profile.Arena.HighestWave, disk.Arena.HighestWave);
        Assert.AreEqual(profile.Arena.BestWave(State.CharacterId), Saved.Totals.PreviousBest);
        Assert.AreEqual(Saved.Stamp.AttemptId, disk.Arena.ActiveAttempt);
        Assert.AreEqual(profile.UnlockedCharacterIds, disk.UnlockedCharacterIds);
        Assert.IsTrue(disk.Arena.Unlocked);
        HudShot(tag);
    }

    private IEnumerator ReturnHome()
    {
        var old = Panel;
        var home = Home;
        var retry = Retry;
        int balance = Profiles.Current.Shards;
        VerifyHit(home);
        Tap(home);
        home.onClick.Invoke();
        retry.onClick.Invoke();
        yield return WaitFor(() => old == null && MenuReady(), "Home after payment");
        Assert.AreEqual(ArenaState.Retired, Writer.State);
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.AreEqual(balance, Disk.LoadProfile().Result.Value.Shards);
        Assert.IsFalse(File.Exists(Live("arena.json")));
        yield return null;
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator OfflineCycles([ValueSource(nameof(Heroes))] string hero)
    {
        var id = new ContentId("character." + hero);
        yield return Setup(id);
        Assert.IsInstanceOf<DisabledArenaBonus>(Root().Resolve<IArenaBonusSource>());
        Tap(Control("OpenArena"));
        yield return Launch();
        yield return WaitFor(() => State.ArenaWarnings > 0, "opening attack");
        for (int i = 1; i <= 4; i++)
        {
            int wallet = Profiles.Current.Shards;
            if (i == 3)
            {
                Time.captureDeltaTime = .15f;
                yield return ClearToRest(1);
                yield return NextWave(2);
            }
            if (i % 2 == 1)
                yield return Defeat();
            else
                yield return Finish();
            Assert.AreEqual(id, Saved.HeroId);
            Assert.AreEqual(i, Saved.Stamp.Sequence);
            Assert.IsFalse(Bonus.gameObject.activeSelf);
            CheckResult(hero + "-cycle" + i, wallet);
            Assert.AreEqual(State.ArenaTotals, Saved.Totals);
            Assert.IsFalse(_ui.Run.IsRunning);
            Pause.Open();
            Assert.IsFalse(Pause.IsOpen);
            float stopped = State.Time;
            _ui.InScene<RunScope>().SendMessage("OnApplicationPause", true);
            yield return null;
            _ui.InScene<RunScope>().SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.AreEqual(stopped, State.Time);
            if (i is 1 or 4)
            {
                yield return ReturnHome();
                Tap(Control("OpenArena"));
                MenuShot(hero + "-home" + i);
                if (i == 1)
                    yield return Launch();
            }
            else
                yield return RetryInto(hero + "-retry" + i);
        }
    }

    private IEnumerator RecoverResult()
    {
        var terminal = Saved;
        var wallet = Profiles.Current.Shards;
        yield return RestartRoot();
        yield return WaitFor(() => MenuReady() && Writer.State == ArenaState.Paid, "reopen paid attempt");
        Tap(Control("OpenArena"));
        yield return null;
        MenuShot("view-" + wallet);
        Tap(Control("ArenaAction"));
        yield return null;
        Assert.IsTrue(terminal.Matches(Saved));
        Assert.AreEqual(wallet, Profiles.Current.Shards);
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator VerifiedRewardAndRecovery()
    {
        yield return Setup(Beast);
        Tap(Control("OpenArena"));
        yield return Launch();
        var provider = new Source { InitializationFailure = true };
        Replace(Panel, "_bonusSource", provider);
        Time.captureDeltaTime = .2f;
        for (int wave = 1; wave <= 5; wave++)
        {
            yield return ClearToRest(wave);
            if (wave < 5)
                yield return NextWave(wave + 1);
        }
        yield return WaitFor(() => Field<Button>(Pause, "_shortcut").gameObject.activeSelf, "boss rest");
        yield return Finish(true);
        Assert.IsFalse(Bonus.gameObject.activeSelf);
        VerifyHit(Home);
        VerifyHit(Retry);
        provider.InitializationFailure = false;
        Assert.IsTrue(Profiles.Update(p => p).Result);
        yield return null;
        Assert.AreEqual(50, Profiles.Current.Shards);
        CheckResult("offer", 0);
        var stamp = Saved.Stamp;
        int requests = 0;
        foreach (var answer in new[] { "cancelled", "skipped", "failed", "wrong-profile", "wrong-id", "wrong-revision", "verified" })
        {
            Tap(Bonus);
            Bonus.onClick.Invoke();
            yield return null;
            Assert.AreEqual(++requests, provider.Requests);
            Assert.IsFalse(Bonus.gameObject.activeSelf);
            VerifyHit(Home);
            VerifyHit(Retry);
            Shot(Home, "waiting");
            var reply = new ArenaStamp(answer == "wrong-profile" ? Guid.NewGuid() : stamp.Lineage,
                stamp.Sequence, answer == "wrong-id" ? Guid.NewGuid() : stamp.AttemptId,
                answer == "wrong-revision" ? stamp.Revision + 1 : stamp.Revision);
            if (answer == "failed")
                provider.Completion.SetException(new IOException("no service"));
            else
                provider.Completion.SetResult((reply, answer == "skipped" ? ArenaBonus.Skipped :
                    answer == "cancelled" ? ArenaBonus.Cancelled : ArenaBonus.Verified));
            Assert.IsFalse(provider.Completion.TrySetResult((stamp, ArenaBonus.Verified)));
            yield return null;
            yield return WaitFor(() => !Writer.Busy && (Bonus.gameObject.activeSelf ||
                Profiles.Current.Arena.Receipt.Value.BonusClaimed), "provider result");
            yield return null;
            CheckResult(answer, 0);
            Assert.AreEqual(answer == "verified" ? 100 : 50, Disk.LoadProfile().Result.Value.Shards);
        }
        Assert.IsFalse(Bonus.gameObject.activeSelf);
        Bonus.onClick.Invoke();
        Assert.AreEqual(requests, provider.Requests);
        yield return RecoverResult();
        Assert.IsFalse(Bonus.gameObject.activeSelf);
        CheckResult("claimed-again", 0);
        yield return RetryInto("boss-retry");
        yield return Finish();
        CheckResult("after-bonus", 100);
        yield return ReturnHome();
        MenuShot("wallet100");
    }

    [UnityTest]
    public IEnumerator LateReply([Values] bool retry)
    {
        yield return Setup(Ranger);
        Tap(Control("OpenArena"));
        yield return Launch();
        var provider = new Source();
        Replace(Panel, "_bonusSource", provider);
        Time.captureDeltaTime = .2f;
        yield return ClearToRest(1);
        yield return Finish();
        var stamp = Saved.Stamp;
        Tap(Bonus);
        provider.Completion.SetResult((stamp, ArenaBonus.Cancelled));
        yield return null;
        yield return WaitFor(() => Bonus.gameObject.activeSelf, "cancel without payment");
        Assert.AreEqual(5, Profiles.Current.Shards);
        var first = provider;
        if (!retry)
            Tap(Bonus);
        if (retry)
            yield return RetryInto("cancel-retry");
        else
        {
            yield return ReturnHome();
            Assert.IsTrue(provider.Lifetime.IsCancellationRequested);
            Tap(Control("OpenArena"));
            yield return Launch();
            first.Completion.SetResult((stamp, ArenaBonus.Verified));
            yield return null;
            Assert.AreEqual(5, Disk.LoadProfile().Result.Value.Shards);
        }
        yield return ClearToRest(1);
        provider = new Source();
        Replace(Panel, "_bonusSource", provider);
        yield return Finish();
        stamp = Saved.Stamp;
        Tap(Bonus);
        yield return RetryInto("pending-retry");
        Assert.IsTrue(provider.Lifetime.IsCancellationRequested);
        var opening = Saved;
        provider.Completion.SetResult((stamp, ArenaBonus.Verified));
        yield return null;
        Assert.AreEqual(10, Disk.LoadProfile().Result.Value.Shards);
        Assert.IsFalse(Profiles.Current.Arena.Receipt.Value.BonusClaimed);
        Assert.IsTrue(opening.Matches(Saved));
        Assert.IsFalse(Panel.IsShown);
    }

    [UnityTest]
    public IEnumerator RecordAndSupporterWithCampaign()
    {
        yield return Setup(Beast);
        Press(Menu(), "_descend");
        yield return _ui.Until(RunReady, "Campaign from Play");
        int seed = State.Seed;
        _ui.OpenPause();
        Press(Pause, "_quit");
        yield return WaitFor(MenuReady, "saved Campaign");
        byte[] campaign = File.ReadAllBytes(Live("run.json"));
        Tap(Control("OpenArena"));
        Tap(Control("ArenaHero"));
        Tap(InspectHero(Menu(), new ContentId("character.dervish")));
        yield return Launch();
        yield return Finish();
        yield return ReturnHome();
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .2f;
        yield return ClearToRest(1);
        yield return NextWave(2);
        var source = new Source { Kind = ArenaOffer.Supporter };
        Replace(Panel, "_bonusSource", source);
        yield return Finish();
        foreach (bool? entitlement in new bool?[] { null, false, true })
        {
            source.SupporterConfirmed = entitlement;
            Assert.IsTrue(Profiles.Update(p => p).Result);
            yield return null;
            Assert.AreEqual(entitlement == true, Bonus.gameObject.activeSelf);
            if (entitlement != true)
            {
                Bonus.onClick.Invoke();
                Assert.AreEqual(0, source.Requests);
                Assert.AreEqual(5, Disk.LoadProfile().Result.Value.Shards);
            }
        }
        CheckResult("supporter", 0);
        Tap(Bonus);
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save the player profile"));
        using (File.Open(Live("profile.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            source.Completion.SetResult((Saved.Stamp, ArenaBonus.Verified));
            yield return WaitFor(() => Writer.RequiresRetry, "bonus blocked by locked profile");
            Assert.AreEqual(5, Disk.LoadProfile().Result.Value.Shards);
            Assert.AreEqual("5", Home.transform.parent.Find("credited/Value").GetComponent<TMP_Text>().text);
            Assert.IsFalse(Retry.IsInteractable());
            yield return null;
            Shot(Control("Retry save"), "bonus-error");
        }
        Tap(Control("Retry save"));
        yield return WaitFor(() => Writer.State == ArenaState.Paid && !Writer.Busy, "durable bonus");
        yield return null;
        CheckResult("supporter-paid", 0);
        Assert.AreEqual(10, Profiles.Current.Shards);
        CollectionAssert.AreEqual(campaign, File.ReadAllBytes(Live("run.json")));
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "both saves");
        Tap(Control("OpenArena"));
        MenuShot("new-record");
        Assert.That(GameObject.Find("Personal").GetComponent<TMP_Text>().text, Does.Contain("2"));
        Tap(Control("CampaignContinue"));
        yield return _ui.Until(RunReady, "Campaign while Arena is paid");
        Assert.AreEqual((Beast, seed), (State.CharacterId, State.Seed));
        _ui.OpenPause();
        Press(Pause, "_quit");
        yield return WaitFor(MenuReady, "back to paid result");
        campaign = File.ReadAllBytes(Live("run.json"));
        Tap(Control("OpenArena"));
        Tap(Control("ArenaHero"));
        Tap(InspectHero(Menu(), Beast));
        Assert.AreEqual(Beast, Menu().SelectedCharacter);
        Tap(Control("ArenaAction"));
        yield return null;
        CheckResult("recovered-record", 0);
        yield return RetryInto("different-selection");
        _ui.OpenPause();
        yield return SaveHome();
        CollectionAssert.AreEqual(campaign, File.ReadAllBytes(Live("run.json")));
        Press(Menu(), "_continue");
        yield return _ui.Until(RunReady, "Continue after Retry and Save");
        Assert.AreEqual((Beast, seed), (State.CharacterId, State.Seed));
        HudShot("continued");
    }

#if UNITY_EDITOR
    [UnityTest]
    public IEnumerator RetryFaults([Values] bool failPreparation)
    {
        yield return Setup(Ranger);
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .15f;
        yield return ClearToRest(1);
        yield return Finish();
        var terminal = Saved;
        var store = (LocalJsonSaveStore)Disk;
        try
        {
            store.ObserveWrite = (_, step) =>
            {
                if (step == LocalJsonSaveStore.WriteStep.Retire)
                    throw new IOException("injected retirement failure");
            };
            Tap(Retry);
            yield return null;
            Assert.IsTrue(Disk.LoadArena().Result.Value.Matches(terminal));
            Assert.AreEqual(ArenaState.Paid, Writer.State);
            Shot(Home, "retire-failed");
            int replacements = 0;
            store.ObserveWrite = (file, step) =>
            {
                var edge = failPreparation ? LocalJsonSaveStore.WriteStep.Create : LocalJsonSaveStore.WriteStep.Replace;
                if (file == "arena.json" && step == edge && ++replacements == (failPreparation ? 1 : 2))
                    throw new IOException("injected opening failure");
            };
            Tap(Retry);
            yield return WaitFor(() => Writer.RequiresRetry, "bound opening fault");
            if (failPreparation)
            {
                Assert.AreEqual(SaveStatus.Missing, Disk.LoadArena().Result.Status);
                Assert.AreEqual(Guid.Empty, Disk.LoadProfile().Result.Value.Arena.ActiveAttempt);
            }
            else
            {
                Assert.AreEqual(ArenaPhase.Prepared, Disk.LoadArena().Result.Value.Phase);
                Assert.AreEqual(Saved.Stamp.AttemptId, Disk.LoadProfile().Result.Value.Arena.ActiveAttempt);
            }
            Assert.IsFalse(Retry.IsInteractable());
        }
        finally
        {
            store.ObserveWrite = null;
        }
        Tap(Control("Retry save"));
        yield return WaitFor(() => Writer.State == ArenaState.Active && !Writer.Busy, "recovered opening");
        Replace(Panel, "_loader", new FailedScene());
        Tap(Retry);
        yield return null;
        var fresh = Saved;
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.IsTrue(Disk.LoadArena().Result.Value.Matches(fresh));
        Assert.AreNotEqual(terminal.Stamp.AttemptId, fresh.Stamp.AttemptId);
        Assert.AreEqual(5, Profiles.Current.Shards);
        Shot(Home, "launch-failed");
        if (failPreparation)
        {
            Replace(Panel, "_loader", Root().Resolve<SceneLoader>());
            Tap(Retry);
            yield return _ui.Until(RunReady, "same opening after rejected load");
            _ui.AttachToRun(Scope.Resolve<RunSession>());
        }
        else
        {
            Tap(Home);
            yield return null;
            Assert.IsTrue(Home.IsInteractable());
            Assert.IsTrue(fresh.Matches(Saved));
            yield return RestartRoot();
            yield return WaitFor(MenuReady, "restart after failed scene");
            Tap(Control("OpenArena"));
            MenuShot("prepared-retry");
            yield return Launch();
        }
        Assert.IsTrue(fresh.Matches(Saved));
        HudShot("retry-recovered");
        yield return Finish();
        Replace(Panel, "_loader", new FailedScene());
        Tap(Home);
        yield return null;
        Assert.AreEqual(ArenaState.Retired, Writer.State);
        Replace(Panel, "_loader", Root().Resolve<SceneLoader>());
        yield return ReturnHome();
    }

#endif

    [UnityTest]
    public IEnumerator LargeResult([Values] bool pseudo)
    {
        yield return Setup(Beast, pseudo);
        const int cleared = 50000000;
        const int bosses = cleared / 5;
        int previous = Profiles.Current.Arena.BestWave(Beast);
        var stamp = new ArenaStamp(Profiles.Current.Arena.Lineage, 1, Guid.NewGuid(), 3L + cleared * 2);
        var totals = new ArenaTotals(cleared + 1, cleared, previous, long.MaxValue, bosses, 0,
            12345678, 9876543210123, 140 + (cleared - 20) * 10L, 175 + (bosses - 5) * 50L);
        var terminal = new ArenaSnapshot(stamp, Beast, 17, ArenaPhase.Terminal, totals, outcome: ArenaOutcome.Death);
        var bound = Profiles.Current.WithArena(new ArenaProgress(stamp.Lineage, true,
            Profiles.Current.Arena.Bests, stamp.AttemptId));
        Disk.SaveProfile(bound).GetAwaiter().GetResult();
        var codec = Field<object>(Disk, "_arena");
        var json = (string)codec.GetType().GetMethod("Encode").Invoke(codec, new object[] { terminal });
        File.WriteAllText(Live("arena.json"), json);
        yield return RestartRoot();
        yield return WaitFor(() => MenuReady() && Writer.State == ArenaState.Paid, "recover large terminal");
        var source = new Source();
        Replace(Menu(), "_bonusSource", source);
        Tap(Control("OpenArena"));
        Tap(Control("ArenaAction"));
        yield return null;
        Assert.AreEqual(totals, Saved.Totals);
        string tag = pseudo ? "expanded" : "large";
        AssertFit(Panel);
        if (!pseudo)
            CheckResult(tag, 0);
        Landscape(Home, (RectTransform)Home.transform.parent, tag, () => AssertFit(Panel));
        yield return null;
        VerifyHit(Bonus);
        Tap(Bonus);
        source.Completion.SetResult((stamp, ArenaBonus.Verified));
        yield return WaitFor(() => Profiles.Current.Arena.Receipt.Value.BonusClaimed, "full bonus");
        yield return null;
        Assert.AreEqual(totals.BaseDue * 2, Disk.LoadProfile().Result.Value.Shards);
        Assert.AreEqual(Profiles.Current.Shards.ToString(), Field<TMP_Text>(Panel, "_credited").text);
        Landscape(Home, (RectTransform)Home.transform.parent, tag + "-paid", () => AssertFit(Panel));
        yield return null;
        yield return ReturnHome();
    }
}
