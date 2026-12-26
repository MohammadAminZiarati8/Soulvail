using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Composition;

/// <summary>
/// The resume path end to end on the Unity side: Boot reads the disk, the Menu offers what it
/// found, the installer puts the generator back, and the ticker builds the config — and clears the
/// pending run, which is a promise M0-12 made and nothing kept until M2-14b.
/// </summary>
/// <remarks>
/// <para>
/// <b>One fixture for four classes</b>, matching <c>InstallerTests</c>' convention: they are one
/// path through the app rather than four units, and the rows read as the sequence a player walks.
/// </para>
/// <para>
/// <b>The one thing this file does not do is tap the buttons.</b> Both handlers load a scene
/// through <c>SceneLoader</c>, and <c>SceneManager.LoadSceneAsync</c> cannot be driven from an
/// EditMode test without taking the Editor's open scene with it. So the rows here assert the two
/// halves the tap is made of — the button's visibility, and what <c>PendingRun</c> ends up
/// holding — and the tap itself is the owner's manual step 2. See the task's <i>As built</i>.
/// <para>
/// <b>What has changed since is that the loader is no longer <c>sealed</c></b> (M3-09a):
/// <c>LoadAsync</c> is <c>virtual</c>, so <c>PausePresenterTests</c> hands its presenter a loader
/// that records instead of loading. These rows were deliberately left as they are — they are about
/// what the Menu decides, not about the load — but a task that wants to tap these two buttons now
/// can. <b>M6-11a did</b>: <c>Continue_AfterAQuitResumesTheRunJustPlayed</c> taps Continue through
/// a recording loader, because the bug it pins lives between the Menu's two reads — the button's
/// visibility and the snapshot the tap hands over. <b>So did RS-03f</b>:
/// <c>Menu_ContinueRefusesASecondTap</c> taps it for the guard.
/// </para>
/// </para>
/// </remarks>
[TestFixture]
public sealed class ResumeFlowTests
{
    private const string OathboundPath = "Assets/_Project/Data/Characters/Oathbound.asset";
    private const string HuskPath = "Assets/_Project/Data/Enemies/Husk.asset";
    private const string DescentPath = "Assets/_Project/Data/Modes/Descent.asset";

    private static readonly ContentId OathboundId = new ContentId("character.oathbound");
    private static readonly ContentId DescentId = new ContentId("mode.descent");

    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly DateTimeOffset Instant =
        new DateTimeOffset(2026, 9, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly List<IDisposable> _disposables = new List<IDisposable>();
    private readonly List<Object> _created = new List<Object>();

    [TearDown]
    public void TearEverythingDown()
    {
        for (int i = _disposables.Count - 1; i >= 0; i--)
        {
            _disposables[i].Dispose();
        }

        _disposables.Clear();

        for (int i = 0; i < _created.Count; i++)
        {
            // Unity's ==: a pool disposed above has already destroyed some of these, and a
            // destroyed object is a live reference that only compares equal to null through the
            // engine's operator.
            if (_created[i] != null)
            {
                Object.DestroyImmediate(_created[i]);
            }
        }

        _created.Clear();
    }

    // ---- Boot states the baseline (M3-08a rule 13) ----------------------------------------------

    [Test]
    public void Boot_StatesTheTimeScaleBaseline()
    {
        // **Domain reload is disabled on Play**, so a Play session ended mid-pause leaves
        // Time.timeScale at 0 and the next one would start frozen with nothing to say why. RunPause
        // restores what it found, and this is the belt to that braces: the baseline is *stated* once
        // at boot, beside the frame-rate line, for the same reason a baseline is written down at all.
        float restore = Time.timeScale;

        try
        {
            Time.timeScale = 0f;

            RunBootFlow(new StubStore(), new SavedRun());

            Assert.That(Time.timeScale, Is.EqualTo(1f), "boot must not inherit a frozen clock.");
        }
        finally
        {
            Time.timeScale = restore;
        }
    }

    // ---- Boot reads the disk (rule 6) -----------------------------------------------------------

    [Test]
    public void Boot_LoadsBeforeLeavingBoot()
    {
        var store = new StubStore { Run = Snapshot(stage: 3) };
        var saved = new SavedRun();

        RunBootFlow(store, saved);

        // A completed local read still resolves within Start. The delayed cases below
        // assert the same ordering for stores that resume on a later Unity frame.
        Assert.That(
            saved.IsPresent,
            Is.True,
            "The run has to be on hand before the Menu exists, or the Continue button appears a "
                + "frame after the thumb that was already moving toward Descend.");

        Assert.That(saved.Value.StageIndex, Is.EqualTo(3));
        Assert.That(store.RunLoads, Is.EqualTo(1), "Read once per launch, not per asker.");
    }

    [Test]
    public void Boot_NoSavedRun_IsAbsent()
    {
        var store = new StubStore { Run = null };
        var saved = new SavedRun();

        Assert.DoesNotThrow(() => RunBootFlow(store, saved));

        Assert.That(saved.IsPresent, Is.False, "A fresh install offers nothing to continue.");
    }

    [Test]
    public async Task Boot_DirectMenuCannotLaunchWhileCheckpointIsUnresolved()
    {
        var store = new StubStore();
        store.Delay();
        var loader = new RecordingLoader();
        var profiles = new ProfileStore(store);
        var saved = new SavedRun();
        var pending = new PendingRun();
        var catalog = BootCatalog();
        using var flow = new BootFlow(loader, store, profiles, saved, Localizer(), catalog);
        flow.Start();
        store.ProfileSource.SetResult(SaveRead<PlayerProfile>.Missing);
        var menu = Menu(saved, out Button play, out Button resume, pending, loader);
        menu.Construct(pending, saved, loader, Passthrough(), catalog, profiles);
        Enable(menu);
        Assert.That(play.interactable || resume.gameObject.activeSelf, Is.False);
        Invoke(menu, "Play");
        Invoke(menu, "Continue");
        Assert.That(pending.IsSet, Is.False);
        Assert.That(loader.Asked, Is.Empty);
        Assert.That(store.RunWrites + store.ProfileSaves, Is.Zero);

        store.RunSource.SetResult(SaveRead<RunSnapshot>.Loaded(Snapshot(4)));
        await flow.Attempt;
        Assert.That(play.interactable && resume.gameObject.activeSelf, Is.True);
        Assert.That(saved.Value.StageIndex, Is.EqualTo(4));
        Assert.That(store.RunWrites, Is.Zero);
        Assert.That(store.ProfileSaves, Is.EqualTo(1));
    }

    [Test]
    public void IndependentWireShapesReachBootAndSurviveRepeatedReads(
        [NUnit.Framework.Range(1, 6)] int profile, [NUnit.Framework.Range(1, 8)] int stage)
    {
        string directory = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "arena-legacy-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string fixtures = System.IO.Path.Combine(Application.dataPath, "../Docs/plan/Arena-AR19-20/golden");
            var store = new LocalJsonSaveStore(directory);
            string checkpoint = System.IO.Path.Combine(directory, "run.json");
            string wallet = System.IO.Path.Combine(directory, "profile.json");
            System.IO.File.Copy(System.IO.Path.Combine(fixtures, $"profile-{profile}.json"), wallet);
            System.IO.File.Copy(System.IO.Path.Combine(fixtures, $"run-{stage}.json"), checkpoint);
            byte[] runBytes = System.IO.File.ReadAllBytes(checkpoint);
            byte[] profileBytes = System.IO.File.ReadAllBytes(wallet);
            var catalog = BootCatalog();
            Guid lineage = default;
            for (int pass = 0; pass < 2; pass++)
            {
                var profiles = new ProfileStore(store);
                var saved = new SavedRun();
                using var boot = new BootFlow(new RecordingLoader(), store, profiles, saved, Localizer(), catalog);
                boot.Start();
                boot.Attempt.GetAwaiter().GetResult();
                Assert.IsTrue(boot.CampaignReady);
                var p = profiles.Current;
                Assert.AreEqual((6, false, profile >= 2, profile >= 3 ? 507 : 0, profile >= 4 ? "en" : ""),
                    (p.Version, p.HapticsEnabled, p.SeenFirstActiveHint, p.Shards, p.Locale));
                Assert.AreEqual(profile >= 5, p.Arena.Unlocked);
                Assert.AreEqual(profile >= 5 ? 7 : 0, p.BestStage(ArenaAccess.Jungle));
                Assert.AreNotEqual(Guid.Empty, p.Arena.Lineage);
                if (profile == 6)
                {
                    Assert.IsTrue(p.Arena.Receipt.Value.BonusClaimed);
                    Assert.AreEqual((1L, 6, 50), (p.Arena.SettledSequence, p.Arena.HighestWave, p.Arena.Receipt.Value.BasePaid));
                }
                var run = saved.Value;
                Assert.AreEqual((8, 193, 1, 64f, 4.25f, stage >= 2 ? 2 : 1, stage >= 2 ? 1 : 0),
                    (run.Version, run.Seed, run.StageIndex, run.PlayerHp, run.RunTime, run.Level, run.PendingLevelUps));
                Assert.AreEqual(new RandomState(11, 22, 33, 44, 55), run.Random);
                Assert.AreEqual(6, run.ManualSkillIds.Count);
                CollectionAssert.AreEqual(runBytes, System.IO.File.ReadAllBytes(checkpoint));
                if (pass > 0 || profile == 6)
                    CollectionAssert.AreEqual(profileBytes, System.IO.File.ReadAllBytes(wallet));
                if (pass > 0)
                    Assert.AreEqual(lineage, p.Arena.Lineage);
                profileBytes = System.IO.File.ReadAllBytes(wallet);
                lineage = p.Arena.Lineage;
                Assert.AreEqual(SaveStatus.Missing, store.LoadArena().Result.Status);
            }
        }
        finally
        {
            System.IO.Directory.Delete(directory, true);
        }
    }

    private static PlayerProfile BoundProfile() =>
        PlayerProfile.Default.WithArena(new ArenaProgress(Guid.NewGuid(), false, Array.Empty<ArenaBest>()));

    [TestCase("mode.jungle", 4, false, 0, false)]
    [TestCase("mode.jungle", 5, false, 5, false)]
    [TestCase("mode.jungle", 6, false, 0, true)]
    [TestCase("mode.jungle", 30, false, 0, true)]
    [TestCase("mode.jungle", 999, false, 0, false)]
    [TestCase("mode.jungle", 0, true, 0, true)]
    [TestCase("mode.jungle", 0, false, 6, true)]
    [TestCase("mode.sunscar", 30, true, 6, false)]
    public void Boot_UpgradesOnlyWithValidatedLegacyProof(string place, int best, bool finished, int stage, bool expected)
    {
        var mode = new ContentId(place);
        var legacy = PlayerProfile.Default.WithShards(5000).WithUnlocked(new[] { new ContentId("character.beastmaster") });
        if (best > 0)
            legacy = legacy.WithBestStage(mode, best);
        if (finished)
            legacy = legacy.WithFinished(mode);
        var store = new StubStore { Profile = legacy, Run = stage == 0 ? null : Snapshot(stage, mode: mode) };
        var profiles = new ProfileStore(store);
        var saved = new SavedRun();
        using var boot = new BootFlow(new RecordingLoader(), store, profiles, saved, Localizer(), BootCatalog());
        boot.Start();
        Assert.That(boot.Ready, Is.True);
        Assert.That(profiles.ArenaUnlocked, Is.EqualTo(expected));
        Assert.That(profiles.Current.Shards, Is.EqualTo(5000));
        Assert.That(profiles.Current.BestStages, Is.EqualTo(legacy.BestStages));
        Assert.That(saved.IsPresent, Is.EqualTo(stage != 0));
        Assert.That(store.ProfileSaves, Is.EqualTo(1));
        Assert.That(store.RunWrites, Is.Zero);
    }

    [Test]
    public void Boot_BadJungleCheckpointCannotTriggerOrCommitUpgrade()
    {
        var store = new StubStore
        {
            Profile = PlayerProfile.Default.WithBestStage(ArenaAccess.Jungle, 5),
            Run = Snapshot(31, mode: ArenaAccess.Jungle)
        };
        var profiles = new ProfileStore(store);
        using var boot = new BootFlow(new RecordingLoader(), store, profiles, new SavedRun(), Localizer(), BootCatalog());
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not load the run in progress"));
        boot.Start();
        Assert.That(boot.RunStatus, Is.EqualTo(SaveStatus.Invalid));
        Assert.That(boot.Ready || profiles.ArenaUnlocked, Is.False);
        Assert.That(store.ProfileSaves + store.RunWrites, Is.Zero);
    }

    [Test]
    public void Boot_CheckpointAloneCanProveLegacyProgressButSyntheticRefillsCannot()
    {
        ContentCatalog catalog = BootCatalog();
        var jungle = ArenaAccess.Jungle;
        var synthetic = new TestStart(catalog).At(jungle, new ContentId("character.ranger"), 47,
            new SeededRandom(47).Capture(), 6);
        foreach (var run in new[] { synthetic, Snapshot(6, mode: jungle) })
        {
            var store = new StubStore { Run = run };
            var profiles = new ProfileStore(store);
            using var boot = new BootFlow(new RecordingLoader(), store, profiles, new SavedRun(), Localizer(), catalog);
            boot.Start();
            Assert.That(boot.Ready, Is.True);
            Assert.That(profiles.ArenaUnlocked, Is.EqualTo(run.Seed != 47));
            Assert.That(store.ProfileSaves, Is.EqualTo(1));
            Assert.That(store.RunWrites, Is.Zero);
        }
    }

    [Test]
    public void Boot_CurrentProfileNeverInfersFromANewerStageOrCompletion()
    {
        var store = new StubStore
        {
            Profile = BoundProfile().WithBestStage(ArenaAccess.Jungle, 20).WithFinished(ArenaAccess.Jungle),
            Run = Snapshot(6, mode: ArenaAccess.Jungle)
        };
        var profiles = new ProfileStore(store);
        using var boot = new BootFlow(new RecordingLoader(), store, profiles, new SavedRun(), Localizer(), BootCatalog());
        boot.Start();
        Assert.That(boot.Ready, Is.True);
        Assert.That(profiles.ArenaUnlocked, Is.False);
        Assert.That(store.ProfileSaves, Is.Zero);
    }

    [Test]
    public void Boot_UpgradeWaitsForWriteAndRetriesWithoutReapplyingAfterLostAcknowledgement()
    {
        var store = new StubStore
        {
            Profile = PlayerProfile.Default.WithBestStage(ArenaAccess.Jungle, 6),
            LoseAcknowledgement = true
        };
        var profiles = new ProfileStore(store);
        using var boot = new BootFlow(new RecordingLoader(), store, profiles, new SavedRun(), Localizer(), BootCatalog());
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not load the player profile"));
        boot.Start();
        Assert.That(profiles.IsReady || profiles.ArenaUnlocked || boot.Ready, Is.False);
        var identity = store.Profile.Value.Arena.Lineage;
        Assert.That(identity, Is.Not.EqualTo(Guid.Empty));
        boot.Retry();
        Assert.That(boot.Ready && profiles.ArenaUnlocked, Is.True);
        Assert.That(profiles.Current.Arena.Lineage, Is.EqualTo(identity));
        Assert.That(store.ProfileSaves, Is.EqualTo(1));
    }

    private ContentCatalog BootCatalog() =>
        Track(Authoring.PackleaderPathTests.Boot()).Resolve<ContentCatalog>();

    [TestCase(true)]
    [TestCase(false)]
    public async Task Boot_JoinsBothReadsBeforePublishing(bool profileFirst)
    {
        var store = new StubStore();
        store.Delay();
        var loader = new RecordingLoader();
        var profiles = new ProfileStore(store);
        var saved = new SavedRun();
        using var flow = new BootFlow(loader, store, profiles, saved, Localizer(), BootCatalog());
        flow.Start();
        flow.Start();
        var profile = SaveRead<PlayerProfile>.Loaded(BoundProfile().WithShards(500));
        var run = SaveRead<RunSnapshot>.Loaded(Snapshot(3));
        if (profileFirst)
            store.ProfileSource.SetResult(profile);
        else
            store.RunSource.SetResult(run);

        flow.Retry();
        Assert.That(flow.Loading, Is.True);
        Assert.That(loader.Asked, Is.Empty);
        Assert.That(store.RunLoads, Is.EqualTo(1));
        Assert.That(profiles.IsReady, Is.False);
        Assert.That(profiles.Persisted, Is.Null);
        Assert.Throws<InvalidOperationException>(() => profiles.Pick(OathboundId, DescentId));
        Assert.That(saved.IsPresent, Is.False);
        if (profileFirst)
            store.RunSource.SetResult(run);
        else
            store.ProfileSource.SetResult(profile);

        await flow.Attempt;
        flow.Retry();
        Assert.That(flow.Ready, Is.True);
        Assert.That(profiles.Current.Shards, Is.EqualTo(500));
        Assert.That(saved.Value.StageIndex, Is.EqualTo(3));
        Assert.That(store.ProfileSaves, Is.Zero);
        Assert.That(loader.Asked, Is.EqualTo(new[] { SceneLoader.Menu }));
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task Boot_FailedReadBlocksMenuUntilSuccessfulRetry(bool badProfile, bool badRun)
    {
        var store = new StubStore();
        var loader = new RecordingLoader();
        var profiles = new ProfileStore(store);
        var saved = new SavedRun();
        using var flow = new BootFlow(loader, store, profiles, saved, Localizer(), BootCatalog());
        for (int i = 0; i < 2; i++)
        {
            store.Delay();
            if (i == 0)
                flow.Start();
            else
                flow.Retry();

            if (badProfile)
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not load the player profile"));
            if (badRun)
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not load the run"));

            store.ProfileSource.SetResult(badProfile
                ? SaveRead<PlayerProfile>.Failed(SaveStatus.Unsupported, "future")
                : SaveRead<PlayerProfile>.Loaded(PlayerProfile.Default.WithShards(75)));
            store.RunSource.SetResult(badRun
                ? SaveRead<RunSnapshot>.Failed(SaveStatus.Corrupt, "truncated")
                : SaveRead<RunSnapshot>.Loaded(Snapshot(5)));
            await flow.Attempt;
            Assert.That(flow.Ready || flow.Loading || profiles.IsReady || saved.IsPresent, Is.False);
            Assert.That(flow.ProfileStatus, Is.EqualTo(badProfile ? SaveStatus.Unsupported : SaveStatus.Loaded));
            Assert.That(flow.RunStatus, Is.EqualTo(badRun ? SaveStatus.Corrupt : SaveStatus.Loaded));
            Assert.That(loader.Asked, Is.Empty);
        }

        var obsolete = store.ProfileSource;
        store.Delay();
        flow.Retry();
        Assert.That(obsolete.TrySetResult(SaveRead<PlayerProfile>.Missing), Is.False);
        store.RunSource.SetResult(SaveRead<RunSnapshot>.Loaded(Snapshot(6)));
        store.ProfileSource.SetResult(SaveRead<PlayerProfile>.Loaded(BoundProfile().WithShards(80)));
        await flow.Attempt;
        Assert.That(store.RunLoads, Is.EqualTo(3));
        Assert.That(profiles.Persisted.Value.Shards, Is.EqualTo(80));
        Assert.That(saved.Value.StageIndex, Is.EqualTo(6));
        Assert.That(loader.Asked, Is.EqualTo(new[] { SceneLoader.Menu }));
        Assert.That(store.ProfileSaves + store.RunWrites, Is.Zero);
    }

    [Test]
    public async Task Boot_DisposedAttemptCannotReplaceLaterBoot()
    {
        var slow = new StubStore();
        slow.Delay();
        var loader = new RecordingLoader();
        var profiles = new ProfileStore(slow);
        var saved = new SavedRun();
        var obsolete = new BootFlow(loader, slow, profiles, saved, Localizer(), BootCatalog());
        obsolete.Start();
        obsolete.Dispose();

        using var flow = new BootFlow(loader, new StubStore(), profiles, saved, Localizer(), BootCatalog());
        flow.Start();
        await flow.Attempt;
        slow.ProfileSource.SetResult(SaveRead<PlayerProfile>.Loaded(PlayerProfile.Default.WithShards(75)));
        slow.RunSource.SetResult(SaveRead<RunSnapshot>.Loaded(Snapshot(3)));
        await obsolete.Attempt;
        Assert.That(profiles.Current.Shards, Is.Zero);
        Assert.That(profiles.Persisted.Value.Arena.Lineage, Is.Not.EqualTo(Guid.Empty));
        Assert.That(profiles.IsReady, Is.True);
        Assert.That(saved.IsPresent, Is.False);
        Assert.That(loader.Asked, Is.EqualTo(new[] { SceneLoader.Menu }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Boot_FaultOrIncompatibleRunCannotReachMenu(bool fault)
    {
        var store = new StubStore { FaultRunLoad = fault, Run = Snapshot(1, mode: new ContentId("mode.unknown")) };
        var saved = new SavedRun();
        var loader = new RecordingLoader();
        var profiles = new ProfileStore(store);
        using var flow = new BootFlow(loader, store, profiles, saved, Localizer(), BootCatalog());
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not load the run in progress"));
        flow.Start();
        Assert.That(flow.RunStatus, Is.EqualTo(fault ? SaveStatus.Unavailable : SaveStatus.Invalid));
        Assert.That(saved.IsPresent || profiles.IsReady, Is.False);
        Assert.That(loader.Asked, Is.Empty);
        Assert.That(store.ProfileSaves + store.RunWrites, Is.Zero);
    }

    // ---- The Menu offers it (rule 7) ------------------------------------------------------------

    [Test]
    public void Menu_ContinueHiddenWithNoSave()
    {
        var saved = new SavedRun();

        MenuPresenter menu = Menu(saved, out Button descend, out Button @continue);

        Enable(menu);

        Assert.That(
            @continue.gameObject.activeSelf,
            Is.False,
            "A greyed-out Continue on a fresh install advertises a feature the player cannot use "
                + "and cannot find out how to.");

        Assert.That(descend.gameObject.activeSelf, Is.True, "Descend is always there.");
    }

    [Test]
    public void Menu_ContinueShownWithASave()
    {
        var saved = new SavedRun();
        saved.Set(Snapshot(stage: 9));

        MenuPresenter menu = Menu(saved, out _, out Button @continue);

        Enable(menu);

        Assert.That(@continue.gameObject.activeSelf, Is.True);
    }

    [Test]
    public void Menu_VisibilityIsDecidedOnEveryEnable()
    {
        // The Menu is the screen the app comes back to after a death, so the answer changes while
        // this object is alive. Reading it once at injection would leave a Continue on screen for a
        // run that has just been cleared from disk.
        var saved = new SavedRun();
        saved.Set(Snapshot(stage: 9));

        MenuPresenter menu = Menu(saved, out _, out Button @continue);

        Enable(menu);
        Assert.That(@continue.gameObject.activeSelf, Is.True);

        Disable(menu);
        saved.Clear();
        Enable(menu);

        Assert.That(
            @continue.gameObject.activeSelf,
            Is.False,
            "A death clears the saved run, and the next trip through the Menu must not still be "
                + "offering it.");
    }

    [Test]
    public void Menu_ContinueSetsThePendingRun()
    {
        // What the Continue handler does before it awaits anything, asserted on the two objects it
        // does it with. The tap itself is manual step 2 — see the fixture's remarks.
        var pending = new PendingRun();
        RunSnapshot snapshot = Snapshot(stage: 9);

        pending.Resume(snapshot);

        Assert.That(pending.IsSet, Is.True);
        Assert.That(pending.Snapshot.HasValue, Is.True);
        Assert.That(pending.Snapshot.Value.StageIndex, Is.EqualTo(9));

        // Mode, class and seed all come off the snapshot rather than being chosen, which is what
        // makes a resume unable to disagree with the run it is resuming.
        Assert.That(pending.ModeId, Is.EqualTo(snapshot.ModeId));
        Assert.That(pending.CharacterId, Is.EqualTo(snapshot.CharacterId));
        Assert.That(pending.Seed, Is.EqualTo(snapshot.Seed));
    }

    [Test]
    public void Menu_DescendStartsFresh()
    {
        var pending = new PendingRun();
        var saved = new SavedRun();
        saved.Set(Snapshot(stage: 9));

        // A Continue offered and then declined must not leave its snapshot behind.
        pending.Resume(saved.Value);
        Assert.Throws<InvalidOperationException>(() => pending.Set(DescentId, OathboundId, seed: 11));
        pending.Clear();
        pending.Set(DescentId, OathboundId, seed: 11);

        Assert.That(pending.Snapshot, Is.Null, "Descend starts a fresh run, not a resume.");
        Assert.That(pending.Seed, Is.EqualTo(11));

        // **And the saved run is untouched.** The file is overwritten by the new run's opening
        // write on its first frame (M2-14a rule 1), never by the Menu — which is what keeps an
        // ISaveStore and a fire-and-forget delete out of a presenter.
        Assert.That(saved.IsPresent, Is.True);
        Assert.That(saved.Value.StageIndex, Is.EqualTo(9));
    }

    // ---- Continue refuses a second tap (RS-03f rule 4) ------------------------------------------

    /// <summary>
    /// A tap on Continue takes both buttons down until the load answers: a second Continue would
    /// start a second load, and a Descend would open class select over it.
    /// </summary>
    /// <remarks>
    /// Until RS-03f, <c>BootSmokeTests</c>' Descend row asserted this by accident, on a machine
    /// with a save, where the first <c>Button</c> under the Menu is Continue. Here it is asserted on
    /// purpose, over a recording loader, so no scene loads and no file on disk decides the answer.
    /// </remarks>
    [Test]
    public void Menu_ContinueRefusesASecondTap()
    {
        var saved = new SavedRun();
        saved.Set(Snapshot(stage: 9));

        var loader = new RecordingLoader();

        MenuPresenter menu = Menu(saved, out Button descend, out Button @continue, new PendingRun(), loader);

        Enable(menu);

        @continue.onClick.Invoke();

        Assert.That(loader.Asked, Is.EqualTo(new[] { SceneLoader.Run }), "the tap never reached the load.");

        Assert.That(
            @continue.interactable,
            Is.False,
            "Continue stayed interactable while the run was loading, so a second touch would start "
                + "a second load.");

        Assert.That(
            descend.interactable,
            Is.False,
            "Descend stayed interactable while a resumed run was loading, so a touch would open "
                + "class select over the load.");
    }

    // ---- The installer puts the generator back (rule 3) -----------------------------------------

    [Test]
    public void Installer_RestoresTheGeneratorState()
    {
        const int Seed = 4_242;
        const int Draws = 500;

        // A run that got five hundred draws into its Spawn stream, and the value it would have
        // drawn next.
        var original = new SeededRandom(Seed);

        for (int i = 0; i < Draws; i++)
        {
            original.Spawn.NextFloat();
        }

        RandomState captured = original.Capture();
        float next = original.Spawn.NextFloat();

        IObjectResolver boot = BuildBoot();
        boot.Resolve<ProfileStore>().Adopt(PlayerProfile.Default);
        var saved = boot.Resolve<SavedRun>();
        saved.Set(Snapshot(stage: 9, seed: Seed, random: captured));
        boot.Resolve<PendingRun>().Resume(saved.Value);

        var random = Track(boot.CreateScope(RunInstaller.Install)).Resolve<IRandom>();

        Assert.That(random.Seed, Is.EqualTo(Seed), "The seed selects the sequence; the state is the position on it.");

        Assert.That(
            random.Spawn.NextFloat(),
            Is.EqualTo(next),
            "A resumed run's first draw must be the one the interrupted run was about to make. "
                + "This is the half of ledger row 1 that lives outside core.");
    }

    [Test]
    public void Installer_FreshRunDoesNotRestore()
    {
        const int Seed = 4_242;

        IObjectResolver boot = BuildBoot();
        boot.Resolve<ProfileStore>().Adopt(PlayerProfile.Default);
        boot.Resolve<PendingRun>().Set(DescentId, OathboundId, Seed);

        var random = Track(boot.CreateScope(RunInstaller.Install)).Resolve<IRandom>();

        Assert.That(random.Seed, Is.EqualTo(Seed));

        // At draw 0, which is what a generator built from a seed and left alone stands at.
        Assert.That(random.Spawn.NextFloat(), Is.EqualTo(new SeededRandom(Seed).Spawn.NextFloat()));
    }

    // ---- The ticker builds the config, and clears the slot (rules 9, 11) ------------------------

    [Test]
    public void Ticker_BuildsTheResumedConfig()
    {
        const int Seed = 4_242;

        RunSnapshot snapshot = Snapshot(stage: 9, seed: Seed);

        var pending = new PendingRun();
        pending.Resume(snapshot);

        RecordingSession session = StartTicker(pending, new SeededRandom(Seed));

        RunConfig config = session.Config;

        Assert.That(config, Is.Not.Null, "The ticker never started a run.");
        Assert.That(config.ModeId, Is.EqualTo(DescentId));
        Assert.That(config.CharacterId, Is.EqualTo(OathboundId));
        Assert.That(config.Seed, Is.EqualTo(Seed));

        // The saved depth, never the mode's StartingStage — that is the whole difference between
        // a Continue and a Descend on this line.
        Assert.That(config.StageIndex, Is.EqualTo(9));

        Assert.That(config.Restore.HasValue, Is.True);
        Assert.That(config.Restore.Value.StageIndex, Is.EqualTo(9));
        Assert.That(config.Restore.Value.PlayerHp, Is.EqualTo(snapshot.PlayerHp));
        Assert.That(config.Restore.Value.PlayerShield, Is.EqualTo(9f));
    }

    [Test]
    public void Ticker_BuildsTheFreshConfigFromTheMode()
    {
        var pending = new PendingRun();
        pending.Set(DescentId, OathboundId, seed: 11);

        RunConfig config = StartTicker(pending, new SeededRandom(11)).Config;

        Assert.That(config.Restore, Is.Null);

        // GD §4.5: the depth a fresh run begins at is the mode's to state, and nothing in the
        // composition root knows the number itself.
        Assert.That(config.StageIndex, Is.EqualTo(LoadDescent().ToSpec().StartingStage));
    }

    [Test]
    public void Ticker_ClearsThePendingRun()
    {
        var pending = new PendingRun();
        pending.Set(DescentId, OathboundId, seed: 11);

        StartTicker(pending, new SeededRandom(11));

        // **Ledger row 10.** PendingRun.Clear's own doc has said "called once the run has started"
        // since M0-12, and until now nothing called it — so a second trip through the Run scene
        // silently reused the previous run's seed.
        Assert.That(pending.IsSet, Is.False);
        Assert.That(pending.Snapshot, Is.Null);
    }

    [Test]
    public void Ticker_ClearsAfterTheSessionStarted()
    {
        var pending = new PendingRun();
        pending.Resume(Snapshot(stage: 9, seed: 4_242));

        RecordingSession session = StartTicker(pending, new SeededRandom(4_242), spy: pending);

        // Cleared *after* Start returned, never before. RunInstaller.CreateRandom resolves this
        // object while IRandom is first built — during RunSession's construction, upstream of the
        // ticker — so clearing in the installer would pull the seed out from under the config being
        // assembled.
        Assert.That(
            session.PendingWasSetAtStart,
            Is.True,
            "The pending run was already cleared when the session was asked to start, which means "
                + "Clear is running above the line that reads it.");

        Assert.That(pending.IsSet, Is.False, "And it is cleared by the time Start returns.");
    }

    [Test]
    public void Arena_MenuRefusesStageContinueWithoutConsumingTheSnapshot()
    {
        ModeSpec arena = ArenaFixture.Mode();
        var saved = new SavedRun();
        saved.Set(Snapshot(1, mode: arena.Id));
        var pending = new PendingRun();
        var loader = new RecordingLoader();
        MenuPresenter menu = Menu(saved, out _, out Button button, pending, loader);
        menu.Construct(pending, saved, loader, Passthrough(),
            new ContentCatalog(Catalog().Characters, modes: new[] { arena, LoadDescent().ToSpec() }));
        Enable(menu);
        Assert.That(button.gameObject.activeSelf, Is.False);
        button.onClick.Invoke();
        Assert.That(pending.IsSet, Is.False);
        Assert.That(loader.Asked, Is.Empty);
        Assert.That(saved.Value.ModeId, Is.EqualTo(arena.Id));
    }

    [Test]
    public void Arena_TickerSkipsItOnDirectPlayAndRejectsAnExplicitRequest()
    {
        ModeSpec arena = ArenaFixture.Mode();
        var catalog = new ContentCatalog(Catalog().Characters, modes: new[] { arena, LoadDescent().ToSpec() });
        var pending = new PendingRun();
        var random = new SeededRandom(17);
        Assert.That(StartTicker(pending, random, catalog: catalog).Config.ModeId, Is.EqualTo(DescentId));
        Assert.Throws<NotSupportedException>(() => pending.Set(arena.Id, OathboundId, random.Seed));
        Assert.That(pending.IsSet, Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Arena_StartAndResumeCannotReplaceRetireOrPayCampaign(bool populated)
    {
        ModeSpec arena = populated
            ? ArenaFixture.Mode(new RosterEntry(LoadHusk().ToSpec().Id, 1))
            : ArenaFixture.Mode();
        ModeSpec jungle = AssetDatabase.LoadAssetAtPath<ModeDefinition>(
            "Assets/_Project/Data/Modes/Jungle.asset").ToSpec();
        var catalog = new ContentCatalog(Catalog().Characters, Catalog().Enemies, new[] { arena, jungle });
        var store = new InMemorySaveStore();
        var profiles = new ProfileStore(store);
        PlayerProfile profile = BoundProfile().WithSelection(OathboundId, jungle.Id).WithShards(37);
        profiles.Adopt(profile);
        var saved = new SavedRun();
        RunSnapshot checkpoint = Snapshot(9, mode: jungle.Id);
        await store.SaveRun(checkpoint);
        saved.Set(checkpoint);
        using var hub = new DomainEventHub();
        using var writer = new SaveWriter(store, hub, saved);
        using var shards = new ShardWriter(profiles, hub, catalog);
        using var places = new PlaceWriter(profiles, hub);
        int started = 0;
        using var listener = hub.Subscribe<RunStarted>(_ => started++);
        var random = new SeededRandom(checkpoint.Seed);
        RandomState before = random.Capture();
        var session = new RunSession(catalog, random, hub, new RecordingIntents(),
            new RunRecorder(random, new FixedClock(Instant), hub), 32, 28, 8);
        RunConfig Config(ContentId id, RunSnapshot? restore) =>
            new RunConfig(id, OathboundId, random.Seed, 1, SpawnPlan.Empty, restore);

        RunSnapshot foreign = Snapshot(1, mode: arena.Id);
        Assert.Throws<NotSupportedException>(() => session.Start(Config(arena.Id, null)));
        Assert.Throws<NotSupportedException>(() => session.Start(Config(arena.Id, foreign)));
        Assert.Throws<ArgumentException>(() => session.Start(Config(jungle.Id, foreign)));
        session.End();
        Assert.That(started, Is.Zero);
        Assert.That(session.IsRunning, Is.False);
        Assert.That(session.State, Is.Null);
        Assert.That(random.Capture(), Is.EqualTo(before));
        Assert.That(saved.Value, Is.EqualTo(checkpoint));
        Assert.That((await store.LoadRun()).Value, Is.EqualTo(checkpoint));
        Assert.That(store.RunWriteCount, Is.EqualTo(1));
        Assert.That(store.ClearCount, Is.Zero);
        Assert.That(store.ProfileWriteCount, Is.Zero);
        Assert.That(profiles.Current, Is.EqualTo(profile));
    }

    [Test]
    public void DirectPlay_ResumesNothing()
    {
        // Neither singleton set: pressing Play with the Run scene already open, which is how this
        // game is iterated on (M0-12 rule 6). The resume path lives entirely in BootScope and the
        // Menu, so this run is fresh, unseeded and warned about exactly as M0-12 left it.
        var pending = new PendingRun();

        RunConfig config = StartTicker(pending, new SeededRandom(Environment.TickCount)).Config;

        Assert.That(config.Restore, Is.Null, "A run nobody chose cannot be a resume.");
        Assert.That(config.ModeId, Is.EqualTo(DescentId), "The fallback is the first mode the catalog holds.");
        Assert.That(config.CharacterId, Is.EqualTo(OathboundId));
        Assert.That(config.StageIndex, Is.EqualTo(LoadDescent().ToSpec().StartingStage));
    }

    // ---- Twice from one snapshot (rule 10) ------------------------------------------------------

    [Test]
    public void Resume_TwiceFromOneSnapshot()
    {
        var saved = new SavedRun();
        var pending = new PendingRun();

        saved.Set(Snapshot(stage: 9, seed: 4_242));

        // First resume: the Menu hands the snapshot over and the run starts.
        pending.Resume(saved.Value);
        StartTicker(pending, new SeededRandom(4_242));

        // The player is interrupted again before reaching a boundary, so nothing new was written
        // and nothing was deleted. Back at the Menu, the same run is still on offer.
        Assert.That(
            saved.IsPresent,
            Is.True,
            "Resuming must not consume the save. Deleting on read means a second phone call loses "
                + "the run outright, which is the failure GD §7.3 is written about.");

        pending.Resume(saved.Value);

        RunConfig second = StartTicker(pending, new SeededRandom(4_242)).Config;

        Assert.That(second.Restore.HasValue, Is.True);
        Assert.That(second.Restore.Value.StageIndex, Is.EqualTo(9));
        Assert.That(second.Restore.Value.PlayerHp, Is.EqualTo(saved.Value.PlayerHp));
        Assert.That(second.Restore.Value.PlayerShield, Is.EqualTo(9f));
    }

    // ---- Continue offers the run last written, not the one read at boot (M6-11a) ----------------

    [Test]
    public void Continue_AfterAQuitResumesTheRunJustPlayed()
    {
        // M6-11's instrument B lost a stage-30 run exactly this way: boot read an abandoned run,
        // nothing after boot wrote SavedRun, so Continue restored the abandoned run — and its
        // opening write overwrote the real save. Rule 4: BootFlow still seeds, and only at boot.
        IObjectResolver boot = BuildBoot();
        var saved = boot.Resolve<SavedRun>();

        RunBootFlow(new StubStore { Run = Snapshot(stage: 10, seed: 1) }, saved);

        Assert.That(saved.Value.Seed, Is.EqualTo(1), "the fixture's premise: boot read run A.");

        PlayARun(boot, hub => hub.Publish(new RunSnapshotTaken(Snapshot(stage: 31, seed: 2))));

        var pending = new PendingRun();
        var loader = new RecordingLoader();

        MenuPresenter menu = Menu(saved, out _, out Button @continue, pending, loader);

        // The Menu's two reads: IsPresent on enable, Value on the tap.
        Enable(menu);

        Assert.That(@continue.gameObject.activeSelf, Is.True);

        @continue.onClick.Invoke();

        Assert.That(loader.Asked, Is.EqualTo(new[] { SceneLoader.Run }), "the tap never reached the load.");
        Assert.That(pending.Snapshot.HasValue, Is.True, "Continue did not hand over a snapshot.");
        Assert.That(
            pending.Seed,
            Is.EqualTo(2),
            "Continue resumed the run boot read, not the one just played.");
        Assert.That(pending.Snapshot.Value.StageIndex, Is.EqualTo(31));
    }

    [Test]
    public void Continue_IsHiddenAfterADeath()
    {
        // Rule 2, through the Menu: the death screen returns here, and a Continue left on screen
        // would resume a run the player has already lost — boot's copy of the file, which the
        // writer deleted a moment ago.
        IObjectResolver boot = BuildBoot();
        var saved = boot.Resolve<SavedRun>();

        RunBootFlow(new StubStore { Run = Snapshot(stage: 10, seed: 1) }, saved);

        Assert.That(saved.IsPresent, Is.True, "the fixture's premise: boot read run A.");

        PlayARun(boot, hub => hub.Publish(new PlayerDied(95f)));

        MenuPresenter menu = Menu(saved, out _, out Button @continue);

        Enable(menu);

        Assert.That(@continue.gameObject.activeSelf, Is.False);
    }

    // ---- Wiring ----------------------------------------------------------------------------------

    [Test]
    public void Boot_SavedRun_IsSingleton()
    {
        IObjectResolver boot = BuildBoot();

        Assert.That(boot.Resolve<SavedRun>(), Is.SameAs(boot.Resolve<SavedRun>()));
    }

    [Test]
    public void Boot_SavedRunAndPendingRun_AreDifferentObjects()
    {
        IObjectResolver boot = BuildBoot();

        // Rule 8, as a registration: they answer different questions and the first
        // Continue-then-back-out would find a single object disagreeing with itself.
        Assert.That((object)boot.Resolve<SavedRun>(), Is.Not.SameAs(boot.Resolve<PendingRun>()));
    }

    [Test]
    public void BootFlow_NullDependency_Throws()
    {
        var loader = new SceneLoader();
        var store = new StubStore();

        // ProfileStore rather than HapticsSettings as of M3-09c: boot hands the loaded profile to
        // the one object that holds a whole one, not to one field's holder.
        var profiles = new ProfileStore(store);
        var saved = new SavedRun();
        TableLocalizer localizer = Localizer();

        Assert.Throws<ArgumentNullException>(() => new BootFlow(null, store, profiles, saved, localizer, Catalog()));
        Assert.Throws<ArgumentNullException>(() => new BootFlow(loader, null, profiles, saved, localizer, Catalog()));
        Assert.Throws<ArgumentNullException>(() => new BootFlow(loader, store, null, saved, localizer, Catalog()));
        Assert.Throws<ArgumentNullException>(() => new BootFlow(loader, store, profiles, null, localizer, Catalog()));
        Assert.Throws<ArgumentNullException>(() => new BootFlow(loader, store, profiles, saved, null, Catalog()));
    }

    // ---- Boot reads the profile's language, once (M6-10 rules 6, 7) ----------------------------

    [Test]
    public void Boot_TheProfilesLocaleWins()
    {
        var store = new StubStore { Profile = PlayerProfile.Default.WithLocale("qps-ploc") };
        TableLocalizer localizer = Localizer();

        Assert.That(localizer.Locale, Is.Empty, "the fixture's premise: the device's language is English.");

        RunBootFlow(store, new SavedRun(), localizer);

        // Inside Start, and LeaveBoot is Start's last statement — so a locale that is set here was
        // set before the Menu scene was asked for, which is before any label was written.
        Assert.That(localizer.Locale, Is.EqualTo("qps-ploc"));
        Assert.That(localizer.Get(new LocKey("a.b")), Is.EqualTo("[á.ƀ]"), "the pseudo table is being read.");
    }

    [Test]
    public void Boot_AnEmptyProfileLocaleLeavesTheDevices()
    {
        var store = new StubStore { Profile = PlayerProfile.Default };
        TableLocalizer localizer = Localizer(start: "qps-ploc");

        Assert.That(PlayerProfile.Default.Locale, Is.Empty, "the fixture's premise.");

        RunBootFlow(store, new SavedRun(), localizer);

        // Empty means "the device's", and the device's is whatever the installer started on — here
        // standing in as the pseudo-locale, so an accidental SetLocale("") would be visible.
        Assert.That(localizer.Locale, Is.EqualTo("qps-ploc"));
    }

    /// <summary>
    /// Rule 7 at the boot: a language this build does not ship reads English, and the profile is
    /// left as the player wrote it.
    /// </summary>
    [Test]
    public void Boot_AnUnshippedProfileLocaleReadsEnglishAndKeepsTheProfile()
    {
        var store = new StubStore { Profile = BoundProfile().WithLocale("de") };
        var profiles = new ProfileStore(store);
        TableLocalizer localizer = Localizer();

        Assert.DoesNotThrow(() => RunBootFlow(store, new SavedRun(), localizer, profiles));

        Assert.That(localizer.Locale, Is.Empty, "no German table ships, so English is read.");
        Assert.That(localizer.Get(new LocKey("a.b")), Is.EqualTo("words"));

        // Not rewritten, so the language comes back the day the table does.
        Assert.That(profiles.Current.Locale, Is.EqualTo("de"));
        Assert.That(store.ProfileSaves, Is.Zero, "boot wrote the profile back.");
    }

    // ---- Fixture ---------------------------------------------------------------------------------

    /// <summary>
    /// Runs <c>BootFlow.Start</c> and disposes it, refusing to run at all if the Editor's open
    /// scene is Boot.
    /// </summary>
    /// <remarks>
    /// The guard is a safety interlock rather than a behaviour claim. <c>Start</c> hands off to the
    /// Menu when the active scene is Boot, and an EditMode test cannot survive
    /// <c>SceneManager.LoadSceneAsync</c> taking the Editor's open scene with it. The active scene
    /// during a test run is whichever one the owner has open, so this is checked rather than
    /// assumed.
    /// </remarks>
    private void RunBootFlow(
        ISaveStore store, SavedRun saved, TableLocalizer localizer = null, ProfileStore profiles = null)
    {
        if (SceneManager.GetActiveScene().name == SceneLoader.Boot)
        {
            Assert.Ignore(
                "The Boot scene is open in the Editor, so running BootFlow here would load the "
                    + "Menu over it. Open any other scene and re-run.");
        }

        var flow = new BootFlow(
            new SceneLoader(), store, profiles ?? new ProfileStore(store), saved, localizer ?? Localizer(), BootCatalog());

        try
        {
            flow.Start();
        }
        finally
        {
            // Drops the sceneLoaded subscription. A fixture that leaked one would leave a dead
            // BootFlow reacting to every later scene load in the Editor.
            flow.Dispose();
        }
    }

    /// <summary>A presenter with both buttons wired and injected by hand.</summary>
    /// <remarks>
    /// The root is built <em>inactive</em>, so adding the component cannot fire <c>OnEnable</c>
    /// before the fields it guards have been assigned — which would make the fixture fail on the
    /// guard doing its job. <c>OnEnable</c> is then invoked explicitly, at the moment a row wants
    /// the menu to go on screen. The children keep their own <c>activeSelf</c> flags, which is what
    /// the visibility rows read. A row that taps <c>Continue</c> passes a recording loader, so the
    /// tap records the Run scene instead of loading it.
    /// </remarks>
    private MenuPresenter Menu(
        SavedRun saved,
        out Button descend,
        out Button @continue,
        PendingRun pending = null,
        SceneLoader loader = null)
    {
        var root = new GameObject("Menu");

        root.SetActive(false);

        Keep(root);

        var presenter = root.AddComponent<MenuPresenter>();

        descend = NewButton("Descend", root);
        @continue = NewButton("Continue", root);

        // Assigned through reflection because they are [SerializeField] private, which is what the
        // scene does for them — the same route ReticleViewTests takes for the same reason.
        Set(presenter, "_descend", descend);
        Set(presenter, "_continue", @continue);

        // M5-07: OnEnable refuses a menu with no class-select screen, for the reason it refuses one
        // with no Descend button — without it there is no way into a run. Dressed as a bare
        // component because these rows are about the Continue button's visibility and never open it;
        // ClassSelectPresenterTests is what drives the screen itself.
        Set(presenter, "_classSelect", root.AddComponent<ClassSelectPresenter>());

        // The ContentCatalog left this signature at M5-07 with the two methods that read it — the
        // class-select screen resolves its own.
        presenter.Construct(pending ?? new PendingRun(), saved, loader ?? new SceneLoader(), Passthrough());

        return presenter;
    }

    /// <summary>
    /// One run through a real run scope, then a quit: the writer and the hub come from
    /// <c>RunInstaller</c> and <see cref="SavedRun"/> from the boot container above it — so a
    /// <c>SavedRun</c> registered per run would leave the Menu reading boot's copy, and the Continue
    /// rows would fail (M6-11a rule 5).
    /// </summary>
    /// <remarks>
    /// The store is shadowed in the run scope because boot's is a <c>LocalJsonSaveStore</c> over
    /// <c>persistentDataPath</c>: the owner's own <c>run.json</c>. Disposing the scope is the quit.
    /// </remarks>
    private static void PlayARun(IObjectResolver boot, Action<DomainEventHub> play)
    {
        var disk = new StubStore();

        using IScopedObjectResolver run = boot.CreateScope(builder =>
        {
            RunInstaller.Install(builder);
            builder.RegisterInstance<ISaveStore>(disk);
        });

        Assert.That(
            run.Resolve<ISaveStore>(),
            Is.SameAs(disk),
            "The run scope reached boot's store, and this row would have written the real run.json.");

        // Resolved to be constructed, which is when it subscribes — RunTicker's constructor is what
        // does this in the real scope.
        run.Resolve<SaveWriter>();

        play(run.Resolve<DomainEventHub>());
    }

    private Button NewButton(string name, GameObject parent)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        child.transform.SetParent(parent.transform, false);

        Keep(child);

        return child.AddComponent<Button>();
    }

    /// <summary>
    /// Builds a <c>RunTicker</c> over a recording session, starts it, and disposes it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every dependency below is guarded by the constructor, so all of them have to be real even
    /// though <c>Start</c> touches four. That is the price of the guard doing its job, and it buys
    /// EditMode its first <c>RunTicker</c> fixture — which <c>ProjectileViewsTests</c> noted the
    /// absence of.
    /// </para>
    /// <para>
    /// The session is a fake rather than a real <c>RunSession</c>, deliberately: the rows here are
    /// about what the ticker <em>hands over</em> and what it does afterwards, and a real session
    /// would answer with a run instead of with the config it was given.
    /// </para>
    /// </remarks>
    private RecordingSession StartTicker(PendingRun pending, IRandom random, PendingRun spy = null,
        ContentCatalog catalog = null)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");

        Assert.That(enemyLayer, Is.GreaterThanOrEqualTo(0), "The project has no Enemy layer.");

        var builder = new ContainerBuilder();
        IObjectResolver container = Track(builder.Build());

        var hub = Track(new DomainEventHub());
        var session = new RecordingSession(spy);

        var root = new GameObject("Player");

        Keep(root);

        // PlayerView first: adding it brings the CharacterController it requires.
        PlayerView player = root.AddComponent<PlayerView>();
        player.Construct(hub);

        ChargeMotion charge = root.AddComponent<ChargeMotion>();

        var enemyViews = Track(new EnemyViews(
            container,
            Template<EnemyView>("EnemyTemplate", enemyLayer),
            null,
            hub,
            new EnemyLookBook(new Dictionary<ContentId, EnemyLook>()),
            prewarm: 0));

        // Empty, and it stays that way: this fixture plays the Oathbound, which raises nothing.
        // It is here because the ticker takes one (M5-05a) — and being on that constructor is what
        // guarantees the census is listening before a run can raise anything.
        var minionViews = Track(new MinionViews(
            container, Template<MinionView>("MinionTemplate"), null, hub, prewarm: 0));

        var projectileViews = Track(new ProjectileViews(
            container, Template<ProjectileView>("ProjectileTemplate"), null, hub));

        var rings = Track(new TelegraphRings(
            container, Template<TelegraphRingView>("RingTemplate"), null, hub, prewarm: 0));

        // Empty, on the rings' terms: nothing in this fixture casts a skill, so no zone is ever
        // spawned. It is here because the ticker takes one (M3-11c).
        var zones = Track(new ZoneViews(
            container, Template<ZoneView>("ZoneTemplate"), null, hub, prewarm: 0));

        // Empty on the zones' terms, and with a null arena pool besides: nothing in this fixture
        // reaches a boss, so no ring, crack or shell is ever rented. It is here because the ticker
        // takes one (M4-03).
        var boss = Track(new BossViews(
            container,
            Template<ShockwaveView>("ShockwaveTemplate"),
            Template<FissureView>("FissureTemplate"),
            Template<BossBeatView>("BeatTemplate"),
            null,
            hub,
            enemyViews,
            null,
            shockwavePrewarm: 0,
            fissurePrewarm: 0,
            beatPrewarm: 0));

        // Empty on the zones' terms: this fixture plays the Oathbound, which has no Shroudstep, so
        // nothing ever drops a corpse. It is here because the ticker takes one (M5-05b).
        var decoys = Track(new DecoyViews(
            container, Template<DecoyView>("DecoyTemplate"), null, hub, prewarm: 0));

        var input = Track(new InputAdapter());

        var cameraObject = new GameObject("Camera");

        Keep(cameraObject);

        var cone = new ConeOverlapQuery(ConeOverlapQuery.DefaultCapacity, 1 << enemyLayer, enemyViews);

        charge.Construct(enemyViews, 1 << enemyLayer);

        var pause = new RunPause();

        var ticker = new RunTicker(
            session,
            session,
            session,
            pause,
            pending,
            catalog ?? Catalog(),
            random,
            new WorldSnapshot(8),
            new SnapshotBuilder(player, input, enemyViews, minionViews, null, null, null, null),
            new IntentBuffer(),
            player,
            charge,
            enemyViews,
            minionViews,
            projectileViews,
            rings,
            zones,
            boss,
            decoys,
            Track(new SaveWriter(new StubStore(), hub, new SavedRun())),

            // M4-05b's writer, on the constructor for the line above's reason. Nothing here dies,
            // so it banks nothing — but a Scoped registration nobody resolves is never constructed,
            // which is exactly what this parameter exists to prevent in the real scope.
            Track(new ShardWriter(new ProfileStore(new StubStore()), hub, catalog ?? Catalog())),
            input,
            SpawnPlan.Empty,
            new TapToFocusAdapter(input, session, cameraObject.AddComponent<Camera>()),

            // M3-10a's second poller in CommandPhase. Nothing here presses a slot — these rows are
            // about what Start hands over — but the constructor guards every argument, which is what
            // makes this a compile-forced line rather than a choice.
            new SkillArcInput(session),
            cone);

        try
        {
            ticker.Start();
        }
        finally
        {
            // Restores Screen.sleepTimeout and disables the input adapter. Left undone, every later
            // row in the suite would run with the Editor's sleep timeout changed.
            ticker.Dispose();

            // The same argument for the two globals RunPause writes. Nothing here pauses, so this is
            // belt and braces — and it is the cheap half of a failure that would show up as an
            // unrelated fixture timing out.
            pause.Dispose();
        }

        return session;
    }

    private T Template<T>(string name, int layer = 0)
        where T : Component
    {
        var root = new GameObject(name) { layer = layer };

        // Inactive first, so neither Awake nor Start runs on the template — VContainer deactivates
        // a prefab before instantiating and injects the copy while it is off.
        root.SetActive(false);

        Keep(root);

        return root.AddComponent<T>();
    }

    private IObjectResolver BuildBoot()
    {
        var builder = new ContainerBuilder();

        // The two M3-02b lists are empty because nothing ships in Data/ until M3-12 (rule 7), which
        // is also what BootScope.prefab carries — so this container is the shipped one.
        BootInstaller.Install(
            builder,
            new[] { LoadOathbound() },
            new[] { LoadHusk() },
            new[] { LoadDescent() },
            Array.Empty<SkillDefinition>(),
            Array.Empty<SkillTreeDefinition>(),
            EmptyTable());

        return Track(builder.Build());
    }

    private static ContentCatalog Catalog() => new ContentCatalog(
        new[] { LoadOathbound().ToSpec() },
        new[] { LoadHusk().ToSpec() },
        new[] { LoadDescent().ToSpec() });

    private static CharacterDefinition LoadOathbound() =>
        AssetDatabase.LoadAssetAtPath<CharacterDefinition>(OathboundPath);

    private static EnemyDefinition LoadHusk() =>
        AssetDatabase.LoadAssetAtPath<EnemyDefinition>(HuskPath);

    private static ModeDefinition LoadDescent() =>
        AssetDatabase.LoadAssetAtPath<ModeDefinition>(DescentPath);

    private static RunSnapshot Snapshot(int stage, int seed = 4_242, RandomState random = default,
        ContentId? mode = null) =>
        new RunSnapshot(
            RunSnapshot.CurrentVersion,
            mode ?? DescentId,
            OathboundId,
            seed,
            stage,
            random,
            playerHp: 62f,
            playerShield: 9f,
            runTime: 412.5f,
            writtenAt: Instant,
            level: 1,
            xp: 0f,
            pendingLevelUps: 0,
            takenNodeIds: Array.Empty<ContentId>(),
            manualSkillIds: new ContentId[SkillRunner.MaxManualSlots],
            default,
            Array.Empty<ContentId>(),
            Array.Empty<ContentId>(),
            Array.Empty<ContentId>());

    private static void Set(MenuPresenter presenter, string field, Object value) =>
        typeof(MenuPresenter).GetField(field, Private).SetValue(presenter, value);

    private static void Enable(MenuPresenter presenter) => Invoke(presenter, "OnEnable");

    private static void Disable(MenuPresenter presenter) => Invoke(presenter, "OnDisable");

    private static void Invoke(MenuPresenter presenter, string method) =>
        typeof(MenuPresenter).GetMethod(method, Private).Invoke(presenter, null);

    /// <remarks>
    /// Two names rather than two overloads: C# refuses methods that differ only by a type
    /// parameter's constraints, so <c>Track&lt;T&gt; where T : IDisposable</c> and
    /// <c>Track&lt;T&gt; where T : Object</c> cannot coexist.
    /// </remarks>
    private T Track<T>(T disposable)
        where T : IDisposable
    {
        _disposables.Add(disposable);

        return disposable;
    }

    private T Keep<T>(T o)
        where T : Object
    {
        _created.Add(o);

        return o;
    }

    /// <summary>
    /// A store that answers from fields and counts what it was asked. Nothing here touches a disk:
    /// <c>LocalJsonSaveStoreTests</c> owns the medium.
    /// </summary>
    private sealed class StubStore : ISaveStore
    {
        public RunSnapshot? Run { get; set; }

        /// <summary>What the disk says about the profile. Null is a fresh install.</summary>
        public PlayerProfile? Profile { get; set; }

        public TaskCompletionSource<SaveRead<PlayerProfile>> ProfileSource { get; private set; }
        public TaskCompletionSource<SaveRead<RunSnapshot>> RunSource { get; private set; }
        public int RunWrites { get; private set; }

        public void Delay()
        {
            ProfileSource = new();
            RunSource = new();
        }

        public bool FaultRunLoad { get; set; }

        public int RunLoads { get; private set; }

        public int ProfileSaves { get; private set; }
        public bool LoseAcknowledgement { get; set; }

        public Task<SaveRead<PlayerProfile>> LoadProfile() => ProfileSource?.Task ?? Task.FromResult(Profile.HasValue ? SaveRead<PlayerProfile>.Loaded(Profile.Value) : SaveRead<PlayerProfile>.Missing);

        public Task SaveProfile(PlayerProfile profile)
        {
            ProfileSaves++;
            Profile = profile;
            if (LoseAcknowledgement)
                return Task.FromException(new System.IO.IOException("lost acknowledgement"));

            return Task.CompletedTask;
        }

        public Task<SaveRead<RunSnapshot>> LoadRun()
        {
            RunLoads++;

            // Faults the *task*, the way real I/O fails — never throwing from the call, which a
            // caller could pass with a try and still crash on a device.
            if (RunSource != null)
                return RunSource.Task;

            return FaultRunLoad
                ? Task.FromException<SaveRead<RunSnapshot>>(new System.IO.IOException("The fixture failed this read."))
                : Task.FromResult(Run.HasValue ? SaveRead<RunSnapshot>.Loaded(Run.Value) : SaveRead<RunSnapshot>.Missing);
        }

        public Task SaveRun(RunSnapshot run)
        {
            RunWrites++;
            return Task.CompletedTask;
        }

        public Task<SaveRead<ArenaSnapshot>> LoadArena() => Task.FromResult(SaveRead<ArenaSnapshot>.Missing);
        public Task SaveArena(ArenaSnapshot snapshot) => throw new System.NotSupportedException();
        public Task ClearArena(ArenaStamp expected) => throw new System.NotSupportedException();

        public Task ClearRun() => Task.CompletedTask;
    }

    /// <summary>A loader that records rather than loading — <c>PausePresenterTests</c>' shape.</summary>
    private sealed class RecordingLoader : SceneLoader
    {
        public override string Active => Boot;
        public List<string> Asked { get; } = new List<string>();

        public override Task LoadAsync(string sceneName)
        {
            Asked.Add(sceneName);

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// A run, as far as the ticker is concerned: it remembers the config it was handed and, if it
    /// was given one to watch, whether the pending run was still set at that moment.
    /// </summary>
    private sealed class RecordingSession : IRunSession, IPlayerCommands, IProgressionCommands
    {
        private readonly PendingRun _spy;

        public RecordingSession(PendingRun spy)
        {
            _spy = spy;
        }

        public RunConfig Config { get; private set; }

        public bool PendingWasSetAtStart { get; private set; }

        public bool IsRunning { get; private set; }

        /// <summary>
        /// Null, and nothing here reads it. <c>RunState</c>'s constructor is <c>internal</c> and
        /// this assembly has no <c>InternalsVisibleTo</c> — deliberately (AR §18.2) — so a fake
        /// session cannot produce one, and the rows in this file are about the config that is
        /// handed over rather than the run it builds.
        /// </summary>
        public RunState State => null;

        public void Start(RunConfig config)
        {
            Config = config;
            PendingWasSetAtStart = _spy is not null && _spy.IsSet;
            IsRunning = true;
        }

        public void Tick(WorldSnapshot snapshot)
        {
        }

        public void End()
        {
            IsRunning = false;
        }

        public void ReportConeHits(ReadOnlySpan<int> enemyIds)
        {
        }

        public void ReportBindAnchor(int targetId, bool hit, System.Numerics.Vector3 point) { }
        public void ReportShardbackStop(in ShardbackStop report) { }
        public void ReportLaneStop(int enemyId, bool hit, float distance) { }

        public void ReportChargeHits(ReadOnlySpan<int> enemyIds)
        {
        }

        public void FocusTarget(System.Numerics.Vector3 worldPoint)
        {
        }

        public void ClearFocus()
        {
        }

        public void MovementSkill()
        {
        }

        // M3-07a grew IPlayerCommands. Empty like the three above: this fake exists to be resolved
        // from the container, not to be commanded.
        public void CastSkillNow(ContentId skillId) => CastSkill(0);

        public void CastSkill(int slot)
        {
        }

        public void SetAutoCast(ContentId skillId, bool auto)
        {
        }

        // M3-08a made this fake an IProgressionCommands too, because RunTicker now takes that port
        // and this file builds one. Inert like the commands above: the rows here are about the
        // RunConfig a resume hands over, and a level-up has no part in that — IsLevelUpPending
        // answering false is what keeps the phase a no-op for every row in this file.
        public bool IsLevelUpPending => false;

        public bool HasOffer => false;

        public void OpenLevelUp()
        {
        }

        public void ChooseOffer(int index)
        {
        }

        // And M5-07a-ii grew it again, with CH §5.4's moment. Inert like the four above, for their
        // reason: the rows here are about the RunConfig a resume hands over, and IsSplashPending
        // answering false is what keeps the level-up phase a no-op for every one of them.
        public bool IsSplashPending => false;

        public bool IsSplashOpen => false;

        public void OpenSplash()
        {
        }

        public void ChoosePath(ContentId pathId)
        {
        }

        public void ChooseSplash(ContentId characterId, int branch)
        {
        }

        // M6-02a's pair, inert for the same reason: nothing here reaches a stage's end.
        public bool IsSanctumOpen => false;

        public void LeaveSanctum()
        {
        }

        // M6-02b's five, inert for the same reason: nothing here opens a shop.
        public int PriceOf(Soulvail.Core.Progression.SanctumService service) => 0;

        public bool CanBuy(Soulvail.Core.Progression.SanctumService service) => false;

        public void Buy(Soulvail.Core.Progression.SanctumService service)
        {
        }

        public void Banish(ContentId skillId)
        {
        }

        public int BanishableInto(Span<ContentId> destination) => 0;

        // UI-03a's three, inert like the rest: SkillPoints answering 0 keeps the level-up phase a
        // no-op for every row in this file.
        public int SkillPoints => 0;

        public void TakeNode(ContentId id)
        {
        }

        public void SettleFullTree()
        {
        }
    }

    /// <summary>
    /// A localisation table for a container build. Empty, because nothing in these rows reads a
    /// word — what they assert is that <c>BootInstaller</c> takes one and registers the port.
    /// </summary>
    private static LocalizationTable EmptyTable() =>
        ScriptableObject.CreateInstance<LocalizationTable>();

    /// <summary>The real adapter over an empty table: every key resolves to itself.</summary>
    private static ILocalizer Passthrough() => new TableLocalizer(EmptyTable());

    /// <summary>
    /// English and a pseudo-locale, one row each, started on <paramref name="start"/> — what the
    /// installer builds, small enough to read.
    /// </summary>
    private TableLocalizer Localizer(string start = "")
    {
        var english = Keep(ScriptableObject.CreateInstance<LocalizationTable>());
        var pseudo = Keep(ScriptableObject.CreateInstance<LocalizationTable>());

        english.name = "English";
        pseudo.name = "Pseudo";

        Author(english, string.Empty, "a.b", "words");
        Author(pseudo, "qps-ploc", "a.b", "[á.ƀ]");

        return new TableLocalizer(new[] { english, pseudo }, start);
    }

    /// <summary>One row and a locale, through the Inspector's own route.</summary>
    private static void Author(LocalizationTable table, string locale, string key, string text)
    {
        var serialized = new SerializedObject(table);

        serialized.FindProperty("_locale").stringValue = locale;

        SerializedProperty rows = serialized.FindProperty("_rows");

        rows.arraySize = 1;
        rows.GetArrayElementAtIndex(0).FindPropertyRelative("_key").stringValue = key;
        rows.GetArrayElementAtIndex(0).FindPropertyRelative("_text").stringValue = text;

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
