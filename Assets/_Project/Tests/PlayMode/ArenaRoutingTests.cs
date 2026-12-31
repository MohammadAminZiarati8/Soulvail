using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class ArenaRoutingTests
{
    private static readonly ContentId Ranger = new("character.ranger");
    private static string PathFor(string name) => Path.Combine(Application.persistentDataPath, name);
    private float _timeScale;

    [UnityTest]
    public IEnumerator RecoverPreparedAndUnpaidThenDismissInDifferentRoots()
    {
        _timeScale = Time.timeScale;
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(ArenaAccess.Jungle);
        var catalog = game.Catalog;
        var disk = new LocalJsonSaveStore(Application.persistentDataPath, catalog);
        var owner = game.Profile.Current;
        var progress = owner.Arena.Unlock();
        disk.SaveProfile(owner.WithArena(progress).WithShards(100)).GetAwaiter().GetResult();
        var stage = new TestStart(catalog).At(ArenaAccess.Jungle, AxeMasterCampaignDriver.Beastmaster, 70801, default, 1);
        disk.SaveRun(stage).GetAwaiter().GetResult();
        var checkpoint = File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName));
        using var hub = new DomainEventHub();
        var first = ArenaRecorder.Prepare(catalog, progress, Guid.NewGuid(), Ranger, new SeededRandom(-606), hub);
        disk.SaveArena(first).GetAwaiter().GetResult();
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "bind prepared");
        var writer = Root().Resolve<ArenaSaveWriter>();
        var mirror = Root().Resolve<SavedArena>();
        Assert.That(writer.State, Is.EqualTo(ArenaState.Active));
        Assert.That(mirror.Value.Stamp.AttemptId, Is.EqualTo(first.Stamp.AttemptId));
        var score = new ArenaScore(mirror.Value);
        foreach (var target in first.Plan.Arrivals)
            score.Kill(1, target.Ordinal);
        var buffer = new ArenaWavePlan();
        var composer = new ArenaComposer(catalog, new SeededRandom(first.Seed), hub);
        composer.Restore(first.Plan, buffer);
        composer.TryNext(buffer);
        Assert.That(writer.Commit(score.Clear(buffer.Freeze(), first.Build, 2.5f, 0)).Result, Is.True);
        var terminal = new ArenaScore(mirror.Value).End(false, true);
        disk.SaveArena(terminal).GetAwaiter().GetResult();
        Assert.That(disk.LoadProfile().Result.Value.Shards, Is.EqualTo(100));
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "recover terminal");
        writer = Root().Resolve<ArenaSaveWriter>();
        Assert.That(writer.State, Is.EqualTo(ArenaState.Paid));
        Assert.That(disk.LoadProfile().Result.Value.Shards, Is.EqualTo(105));
        Assert.That(writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.True);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "recover paid receipt");
        writer = Root().Resolve<ArenaSaveWriter>();
        Assert.That(writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        Assert.That(writer.Retire(terminal.Stamp).Result, Is.True);
        Assert.That(disk.LoadArena().Result.Status, Is.EqualTo(SaveStatus.Missing));
        Assert.That(disk.LoadProfile().Result.Value.Shards, Is.EqualTo(110));
        Assert.That(File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName)), Is.EqualTo(checkpoint));
        Assert.That(Root().Resolve<SavedRun>().Value.Seed, Is.EqualTo(70801));
    }

#if UNITY_EDITOR
    [UnityTest]
    public IEnumerator MixedVersionResumeAdmitsFrozenPreviewAndPreservesCampaignContinue()
    {
        _timeScale = Time.timeScale;
        Assert.True(Directory.Exists(PathFor(SaveShelter.FolderName)));
        string path = PathFor(LocalJsonSaveStore.ArenaFileName);
        string legacy = File.ReadAllText(Path.Combine("Docs", "plan", "Arena-G3", "08", "Fixtures", "rest.json"));
        var hero = AxeMasterCampaignDriver.Beastmaster;
        var progress = new ArenaProgress(Guid.Parse("3837853847f54173bef49a088e152b6e"), true,
            new[] { new ArenaBest(Ranger, 17) }, Guid.Parse("d2b22dd2529a494ab805912efb2a4ff2"));
        var owner = PlayerProfile.Default.WithUnlocked(new[] { hero }).WithSelection(hero, ArenaAccess.Jungle)
            .WithArena(progress).WithShards(505);
        yield return LoadBoot(owner);
        var catalog = Root().Resolve<ContentCatalog>();
        var store = new LocalJsonSaveStore(Application.persistentDataPath, catalog);
        store.SaveProfile(owner).GetAwaiter().GetResult();
        var stage = new TestStart(catalog).At(ArenaAccess.Jungle, hero, 50508, new SeededRandom(50508).Capture(), 2);
        store.SaveRun(stage).GetAwaiter().GetResult();
        byte[] campaign = File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName));
        File.WriteAllText(path, legacy);
        var rest = store.LoadArena().Result.Value;
        var preview = rest.Plan;
        Assert.True(preview.IsLegacy);
        for (int pass = 0; pass < 2; pass++)
        {
            yield return RestartRoot();
            yield return WaitFor(MenuReady, "mixed slots");
            var accepted = Root().Resolve<SavedArena>().Value;
            if (pass == 0)
                Assert.AreEqual(legacy, File.ReadAllText(path));
            Assert.AreEqual(pass == 0 ? ArenaPhase.Rest : ArenaPhase.Opening, accepted.Phase);
            Tap(GameObject.Find("OpenArena").GetComponent<Button>());
            Tap(GameObject.Find("ArenaAction").GetComponent<Button>());
            yield return WaitFor(RunReady, "Resume Arena");
            var run = LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>();
            yield return WaitFor(() => run.State.ArenaWave == 2 && !run.OpeningRecorder.Waiting, "admit W2");
            var opening = store.LoadArena().Result.Value;
            Assert.True(opening.Matches(run.OpeningRecorder.Accepted));
            Assert.AreEqual((4L, 2, 1, 5L), (opening.Stamp.Revision, opening.Totals.Reached,
                opening.Totals.Cleared, opening.Totals.BaseDue));
            Assert.True(opening.Plan.IsLegacy);
            Assert.AreEqual(preview.Arrivals, opening.Plan.Arrivals);
            Assert.AreEqual(preview.Random, opening.Plan.Random);
            Assert.AreEqual(rest.Build.Hp, opening.Build.Hp);
            StringAssert.Contains("\"version\":2,\"rulesRevision\":2", File.ReadAllText(path));
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "return to Continue");
            CollectionAssert.AreEqual(campaign, File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName)));
            Assert.AreEqual(505, store.LoadProfile().Result.Value.Shards);
        }
        byte[] preserved = File.ReadAllBytes(path);
        Tap(Field<Button>(Menu(), "_continue"));
        yield return WaitFor(RunReady, "Campaign Continue");
        var state = LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>().State;
        Assert.AreEqual((hero, ArenaAccess.Jungle, 2, 50508), (state.CharacterId, state.ModeId, state.StageIndex, state.Seed));
        CollectionAssert.AreEqual(preserved, File.ReadAllBytes(path));
    }
#endif

    [UnityTest]
    public IEnumerator AlternateShelteredRunsAcrossRestart()
    {
        _timeScale = Time.timeScale;
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(ArenaAccess.Jungle);
        var catalog = game.Catalog;
        var mode = catalog.Mode(ArenaSnapshot.Mode);
        var jungle = catalog.Mode(ArenaAccess.Jungle);
        var disk = new LocalJsonSaveStore(Application.persistentDataPath, catalog);
        var progress = new ArenaProgress(game.Profile.Current.Arena.Lineage, true, Array.Empty<ArenaBest>(), Guid.NewGuid());
        var bound = game.Profile.Current.WithArena(progress);
        disk.SaveProfile(bound).GetAwaiter().GetResult();
        game.Profile.Adopt(bound);
        Assert.That(File.Exists(PathFor(LocalJsonSaveStore.ArenaFileName)), Is.False);
        using var hub = new DomainEventHub();
        var prepared = ArenaRecorder.Prepare(catalog,
            new ArenaProgress(progress.Lineage, true, progress.Bests), progress.ActiveAttempt,
            Ranger, new SeededRandom(-606), hub);
        disk.SaveArena(prepared).GetAwaiter().GetResult();
        disk.SaveArena(new ArenaScore(prepared).Open(prepared.Build)).GetAwaiter().GetResult();
        var original = File.ReadAllBytes(PathFor(LocalJsonSaveStore.ArenaFileName));

        void Unchanged()
        {
            Assert.That(File.ReadAllBytes(PathFor(LocalJsonSaveStore.ArenaFileName)), Is.EqualTo(original));
            Assert.That(disk.LoadProfile().Result.Value.Arena.ActiveAttempt, Is.EqualTo(progress.ActiveAttempt));
        }

        yield return game.StartSeeded(1, 60601);
        yield return game.QuitAndContinue(1, Unchanged);
        Assert.That(game.State.Seed, Is.EqualTo(60601));
        Unchanged();
        yield return game.Until(() => game.Enemies.Registry.AliveCount > 0, "live enemies");
        game.Combat.ApplyDamage(game.State.PlayerMaxHp * 2f, game.State.Time);
        yield return game.Until(() => !game.Run.IsRunning && game.InScene<RunEndPresenter>().IsShown, "defeat");
        yield return game.Home();
        Unchanged();

        yield return game.TestStart(30);
        yield return game.ShortenEncounter(() => !game.Run.IsRunning);
        yield return game.Until(() => game.InScene<RunEndPresenter>().IsShown, "victory");
        yield return game.Home();
        Assert.That(game.Profile.Current.FinishedModeIds, Does.Contain(jungle.Id));
        Unchanged();

        yield return game.StartSeeded(2, 60602);
        game.OpenPause();
        Tap(Field<Button>(game.InScene<PausePresenter>(), "_quit"));
        yield return WaitFor(MenuReady, "Quit");
        Unchanged();

        for (int i = 0; i < 2; i++)
        {
            byte[] checkpoint = File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName));
            byte[] profile = File.ReadAllBytes(PathFor(LocalJsonSaveStore.ProfileFileName));
            yield return RestartRoot();
            yield return WaitFor(MenuReady, "fixture Boot to Menu");
            Assert.That(Menu().SelectedMode, Is.EqualTo(jungle.Id));
            Assert.That(Menu().SelectedCharacter, Is.EqualTo(AxeMasterCampaignDriver.Beastmaster));
            var arena = Root().Resolve<SavedArena>().Value;
            var pending = Root().Resolve<PendingRun>();
            pending.Resume(arena);
            Tap(Field<Button>(Menu(), "_continue"));
            Assert.That(pending.Arena, Is.EqualTo(arena));
            yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
            yield return null;
            var run = LifetimeScope.Find<RunScope>().Container;
            var config = run.Resolve<RunTicker>().Config;
            Assert.That(config.ModeId, Is.EqualTo(mode.Id));
            Assert.That(config.CharacterId, Is.EqualTo(Ranger));
            Assert.That(config.Seed, Is.EqualTo(-606));
            Assert.That(config.ArenaRestore, Is.EqualTo(arena));
            Assert.That(config.Restore, Is.Null);
            Assert.That(run.Resolve<IRandom>().Capture(), Is.EqualTo(arena.Plan.Random));
            Assert.IsTrue(run.Resolve<RunSession>().IsRunning);
            Assert.IsFalse(pending.IsSet);
            Assert.AreEqual(arena.Stamp, run.Resolve<RunSession>().State.ArenaAttempt);
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "leave fixture");
            Assert.That(File.ReadAllBytes(PathFor(LocalJsonSaveStore.RunFileName)), Is.EqualTo(checkpoint));
            Assert.That(File.ReadAllBytes(PathFor(LocalJsonSaveStore.ProfileFileName)), Is.EqualTo(profile));
            Unchanged();

            Tap(Field<Button>(Menu(), "_continue"));
            yield return WaitFor(RunReady, "Campaign Continue");
            var state = LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>().State;
            Assert.That((state.CharacterId, state.StageIndex, state.Seed),
                Is.EqualTo((AxeMasterCampaignDriver.Beastmaster, 2, 60602)));
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "return from Campaign");
            Unchanged();
        }
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Assert.That(Directory.Exists(PathFor(SaveShelter.FolderName)), Is.True);
        File.Delete(PathFor(LocalJsonSaveStore.ArenaFileName));
        yield return RestoreMenu(_timeScale);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore production catalog");
        Assert.That(Root().Resolve<ContentCatalog>().Mode(ArenaSnapshot.Mode).IsListed, Is.False);
    }
}
