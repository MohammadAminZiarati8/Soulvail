#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using V2 = System.Numerics.Vector2;

namespace Soulvail.Tests.PlayMode.Support;

/// <summary>Disposable v1 boundaries only. No live restore, outcome synthesis or payment code.</summary>
internal sealed class ArenaJourney
{
    internal readonly AxeMasterCampaignDriver Controls = new();
    private ProfileStore Profiles => Root().Resolve<ProfileStore>();
    private ArenaSaveWriter Writer => Root().Resolve<ArenaSaveWriter>();
    private ArenaSnapshot Saved => Root().Resolve<SavedArena>().Value;
    private ContentCatalog Catalog => Root().Resolve<ContentCatalog>();
    private ISaveStore Disk => Root().Resolve<ISaveStore>();
    private byte[] _checkpoint;
    private PlayerProfile _before;
    private ArenaSnapshot? _lastPaid;
    private int _boundary;
    private int _campaignSeed;

    internal IObjectResolver Scope { get; private set; }
    internal RunSession Run => Controls.Run;
    internal RunState State => Run.State;
    internal RunTicker Ticker => Scope.Resolve<RunTicker>();

    internal IEnumerator Begin(ContentId hero)
    {
        Assert.IsTrue(Directory.Exists(Path.Combine(Application.persistentDataPath, SaveShelter.FolderName)));
        var profile = PlayerProfile.Default.WithUnlocked(new[] { hero }).WithShards(500)
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(hero, 3) }));
        yield return LoadBoot(profile);
        Disk.SaveProfile(profile).GetAwaiter().GetResult();
        Assert.AreEqual(ArenaState.Empty, Writer.State);

        // Generate a genuine stage-one checkpoint via a fresh Campaign session.
        _campaignSeed = 15016;
        Root().Resolve<PendingRun>().Set(ArenaAccess.Jungle, hero, _campaignSeed);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
        yield return WaitFor(RunReady, "Campaign control");
        yield return WaitFor(() => Disk.LoadRun().Result.HasValue, "Campaign opening");
        Controls.OpenPause();
        var quit = Controls.Read<PausePresenter, Button>(Controls.InScene<PausePresenter>(), "_quit");
        Controls.Click(quit, "preserve Campaign");
        yield return WaitFor(MenuReady, "Campaign Quit");
        _checkpoint = Checkpoint();
        Assert.AreEqual(_campaignSeed, Disk.LoadRun().Result.Value.Seed);
    }

    private static byte[] Checkpoint() =>
        File.ReadAllBytes(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.RunFileName));

    internal IEnumerator Start(ContentId hero, int seed, Action observe)
    {
        _before = Profiles.Current;
        var plan = new ArenaWavePlan();
        using var hub = new DomainEventHub();
        Assert.IsTrue(new ArenaComposer(Catalog, new SeededRandom(seed), hub).TryNext(plan));
        var empty = Array.Empty<ContentId>();
        var build = new ArenaBuild(new V2(0, -6), V2.UnitY, default, Catalog.Character(hero).MaxHp,
            0, 1, 0, 0, default, empty, new ContentId[SkillRunner.MaxManualSlots], empty, empty);
        var prepared = ArenaScore.Prepare(_before.Arena, Guid.NewGuid(), hero, seed, plan.Freeze(), build);
        Commit(prepared);
        var opening = Saved;
        Assert.AreEqual(ArenaState.Active, Writer.State);
        if (_lastPaid is ArenaSnapshot stale)
        {
            Assert.IsFalse(Writer.Retire(stale.Stamp).Result);
            Assert.IsFalse(Writer.Commit(stale).Result);
            Assert.AreEqual(_before.Shards, Profiles.Current.Shards);
        }
        Root().Resolve<PendingRun>().ArenaPractice(opening);
        _boundary = 1;
        void Observe(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneLoader.Run)
                return;
            Scope = LifetimeScope.Find<RunScope>().Container;
            Controls.AttachToRun(Scope.Resolve<RunSession>());
            observe();
        }
        SceneManager.sceneLoaded += Observe;
        try
        {
            yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
            yield return WaitFor(RunReady, "G1 combat");
        }
        finally
        {
            SceneManager.sceneLoaded -= Observe;
        }
        Assert.IsTrue(State.ArenaAttempt.Value.SameAttempt(opening.Stamp));
        var live = State.FreezeArenaPlan();
        Assert.AreEqual(opening.Plan.Random, live.Random);
        CollectionAssert.AreEqual(opening.Plan.Arrivals, live.Arrivals);
        Assert.AreEqual((1, 0, 0, 0L, 0f), (State.Level, State.SkillPoints, State.TakenNodeCount,
            State.ArenaTotals.Kills, State.ArenaBossRecovery));
        Assert.AreEqual((hero, seed, 1), (State.CharacterId, State.Seed, State.StageIndex));
    }

    private void Commit(ArenaSnapshot next)
    {
        Assert.IsTrue(Writer.Commit(next).GetAwaiter().GetResult(), Writer.LastError?.ToString());
        CollectionAssert.AreEqual(_checkpoint, Checkpoint());
        Assert.IsTrue(Saved.Matches(Disk.LoadArena().Result.Value));
    }

    // Called after the real ticker. One test-only copy per edge, never in Core.Tick.
    internal void RecordBoundary()
    {
        if (!Run.IsRunning || State.ArenaWave == 0)
            return;
        var totals = State.ArenaTotals;
        int edge = totals.Reached + totals.Cleared;
        if (_boundary == edge)
            return;
        Assert.AreEqual(_boundary + 1, edge);
        _boundary = edge;
        bool rest = State.ArenaPhase == ArenaRunPhase.Rest;
        var equipped = Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt).ToList();
        if (State.VolleyEvery > 0)
            equipped.Add(new ContentId("skill.ranger.volley"));
        var facing = State.PlayerFacing;
        var build = new ArenaBuild(new V2(State.PlayerPosition.X, State.PlayerPosition.Z),
            new V2(facing.X, facing.Z), new V2(State.PlayerVelocity.X, State.PlayerVelocity.Z),
            State.PlayerHp, State.PlayerShield, State.Level, State.Xp, State.SkillPoints,
            State.PathId, State.TakenNodeIds, State.ManualSkillIds, equipped, Array.Empty<ContentId>());
        Commit(new ArenaSnapshot(Next(), State.CharacterId, State.Seed, rest ? ArenaPhase.Rest : ArenaPhase.Opening,
            totals, State.FreezeArenaPlan(), build, State.ArenaRestRemaining));
        Assert.AreEqual(ArenaState.Active, Writer.State);
        Assert.AreEqual(_before.Shards, Profiles.Current.Shards);
    }

    private ArenaStamp Next()
    {
        var stamp = Saved.Stamp;
        Assert.IsTrue(stamp.SameAttempt(State.ArenaAttempt.Value));
        return new ArenaStamp(stamp.Lineage, stamp.Sequence, stamp.AttemptId, stamp.Revision + 1);
    }

    internal int Settle()
    {
        Assert.IsFalse(Run.IsRunning);
        Assert.AreNotEqual(ArenaOutcome.None, State.ArenaOutcome);
        Assert.IsFalse(Scope.Resolve<InputAdapter>().IsEnabled);
        var terminal = new ArenaSnapshot(Next(), State.CharacterId, State.Seed, ArenaPhase.Terminal,
            State.ArenaTotals, outcome: State.ArenaOutcome);
        Assert.IsFalse(Ticker.FinishPractice(true));
        Run.End();
        Commit(terminal);
        Assert.IsFalse(Writer.Commit(terminal).Result);
        Assert.IsTrue(Writer.Retry().Result);
        _lastPaid = terminal;
        return VerifyPaid();
    }

    private int VerifyPaid()
    {
        var paid = _lastPaid.Value;
        var t = paid.Totals;
        var disk = Disk.LoadProfile().Result.Value;
        Assert.AreEqual(ArenaState.Paid, Writer.State);
        Assert.AreEqual(_before.Shards + t.BaseDue, disk.Shards);
        Assert.AreEqual(disk.Shards, Profiles.Current.Shards);
        Assert.AreEqual(_before.Arena.BestWave(paid.HeroId), t.PreviousBest);
        Assert.AreEqual(Math.Max(t.PreviousBest, t.Reached), disk.Arena.BestWave(paid.HeroId));
        Assert.AreEqual(Math.Max(_before.Arena.HighestWave, t.Reached), disk.Arena.HighestWave);
        var receipt = disk.Arena.Receipt.Value;
        Assert.AreEqual((paid.Stamp.AttemptId, paid.HeroId, t.Reached, (int)t.BaseDue, false),
            (receipt.AttemptId, receipt.HeroId, receipt.Wave, receipt.BasePaid, receipt.BonusClaimed));
        Assert.AreEqual((Guid.Empty, paid.Stamp.Sequence, _before.Arena.Lineage),
            (disk.Arena.ActiveAttempt, disk.Arena.SettledSequence, disk.Arena.Lineage));
        Assert.AreEqual((_before.SelectedCharacterId, _before.SelectedModeId, _before.Locale, _before.HapticsEnabled,
            _before.SeenFirstActiveHint), (disk.SelectedCharacterId, disk.SelectedModeId, disk.Locale,
            disk.HapticsEnabled, disk.SeenFirstActiveHint));
        CollectionAssert.AreEqual(_before.BestStages, disk.BestStages);
        CollectionAssert.AreEqual(_before.UnlockedCharacterIds, disk.UnlockedCharacterIds);
        CollectionAssert.AreEqual(_before.MetArchetypeIds, disk.MetArchetypeIds);
        CollectionAssert.AreEqual(_before.FinishedModeIds, disk.FinishedModeIds);
        CollectionAssert.AreEqual(_checkpoint, Checkpoint());
        return disk.Shards;
    }

    internal IEnumerator Home(bool restart)
    {
        var old = Scope.Resolve<DomainEventHub>();
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "Home");
        Assert.Throws<ObjectDisposedException>(() => old.Subscribe<Core.Events.ArenaWarning>(_ => { }));
        VerifyPaid();
        if (restart)
        {
            yield return RestartRoot();
            yield return WaitFor(MenuReady, "reload receipt");
            VerifyPaid();
        }
        Assert.IsTrue(Writer.Retire(_lastPaid.Value.Stamp).Result);
        Assert.IsFalse(Writer.Retire(_lastPaid.Value.Stamp).Result);
        Assert.AreEqual(SaveStatus.Missing, Disk.LoadArena().Result.Status);
        Assert.AreEqual(_lastPaid.Value.Stamp.Sequence, Profiles.Current.Arena.SettledSequence);
        CollectionAssert.AreEqual(_checkpoint, Checkpoint());
    }

    internal IEnumerator ContinueCampaign()
    {
        var wallet = Profiles.Current.Shards;
        var button = Controls.Read<MenuPresenter, Button>(Menu(), "_continue");
        Controls.Click(button, "Continue after G1");
        yield return WaitFor(RunReady, "Campaign Continue");
        var state = LifetimeScope.Find<RunScope>().Container.Resolve<RunSession>().State;
        Assert.AreEqual((ArenaAccess.Jungle, _campaignSeed, 1), (state.ModeId, state.Seed, state.StageIndex));
        Assert.AreEqual(wallet, Profiles.Current.Shards);
    }
}
#endif
