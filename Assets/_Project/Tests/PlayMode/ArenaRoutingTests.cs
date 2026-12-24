using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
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
using Vector2 = System.Numerics.Vector2;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class ArenaRoutingTests
{
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Frog = new("enemy.frog");
    private static readonly ContentId Floor = new("arena.fixture");
    private static string PathFor(string name) => Path.Combine(Application.persistentDataPath, name);
    private float _timeScale;

    [UnityTest]
    public IEnumerator AlternateShelteredRunsAcrossRestart()
    {
        _timeScale = Time.timeScale;
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(ArenaAccess.Jungle);
        var source = game.Catalog;
        var jungle = source.Mode(ArenaAccess.Jungle);
        var mode = new ModeSpec(ArenaSnapshot.Mode, new LocKey("mode.arena.name"), 1, true, 0,
            jungle.Scaling, jungle.Xp, new[] { new RosterEntry(Frog, 1) },
            arenas: new[] { new ArenaEntry(Floor) }, hasVeilrot: false, hasSanctum: false,
            hasFreePick: true, isListed: false, arenaRules: new ArenaRules(5));
        var catalog = new ContentCatalog(source.Characters, source.Enemies, source.Modes.Append(mode).ToArray(),
            source.Skills, source.Trees, source.Bosses, source.Paths);
        var disk = new LocalJsonSaveStore(Application.persistentDataPath, catalog);
        var progress = new ArenaProgress(game.Profile.Current.Arena.Lineage, true, Array.Empty<ArenaBest>(), Guid.NewGuid());
        game.Profile.Update(p => p.WithArena(progress)).GetAwaiter().GetResult();
        Assert.That(File.Exists(PathFor(LocalJsonSaveStore.ArenaFileName)), Is.False);
        disk.SaveArena(Attempt(progress, 1)).GetAwaiter().GetResult();
        disk.SaveArena(Attempt(progress, 2)).GetAwaiter().GetResult();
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
            yield return RestartRoot(catalog);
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
            Assert.That(run.Resolve<RunSession>().IsRunning || pending.IsSet, Is.False);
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

    private static ArenaSnapshot Attempt(ArenaProgress progress, int revision)
    {
        var plan = new ArenaPlan(1, ArenaObjective.Normal, Floor, ArenaTerrain.Bare, 0,
            new RandomState(61, 62, 63, 64, 65), new[]
            {
                new ArenaArrival(1, 1, Frog, ArenaRole.Required, ArenaSector.North, false, 0, 4, 81)
            }, Array.Empty<ArenaObjective>(), Array.Empty<ulong>(), Array.Empty<ContentId>());
        var build = new ArenaBuild(Vector2.Zero, Vector2.UnitY, Vector2.Zero, 75, 0, 1, 0, 0, default,
            Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], Array.Empty<ContentId>(), Array.Empty<ContentId>());
        return new ArenaSnapshot(new ArenaStamp(progress.Lineage, 1, progress.ActiveAttempt, revision),
            Ranger, -606, revision == 1 ? ArenaPhase.Prepared : ArenaPhase.Opening,
            new ArenaTotals(revision - 1, 0, 0, 0, 0, 0, 0, 0, 0, 0), plan, build);
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Assert.That(Directory.Exists(PathFor(SaveShelter.FolderName)), Is.True);
        File.Delete(PathFor(LocalJsonSaveStore.ArenaFileName));
        yield return RestoreMenu(_timeScale);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore production catalog");
        Assert.That(Root().Resolve<ContentCatalog>().TryGetMode(ArenaSnapshot.Mode, out _), Is.False);
    }
}
