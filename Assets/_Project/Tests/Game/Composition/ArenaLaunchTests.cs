using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Tests.Game.Adapters;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Soulvail.Tests.Game.Composition;

public sealed class ArenaLaunchTests
{
    private ContentCatalog _catalog;
    private TableLocalizer _text;
    private Store _disk;
    private SavedRun _campaign;
    private SavedArena _arena;
    private ProfileStore _profiles;
    private PendingRun _pending;
    private BootFlow _flow;
    private Loader _loader;
    private RunSnapshot _stage;
    private ArenaSnapshot _wave;
    private PlayerProfile _owner;
    private int _rate;
    private float _scale;

    [OneTimeSetUp]
    public void Catalog()
    {
        _catalog = ArenaDiskTests.Catalog();
        _text = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(
            "Assets/_Project/Data/Localisation/English.asset"));
    }

    [SetUp]
    public void Setup()
    {
        _rate = Application.targetFrameRate;
        _scale = Time.timeScale;
        _stage = ArenaDiskTests.Campaign(_catalog);
        var sample = ArenaDiskTests.Snapshot(3);
        using var hub = new DomainEventHub();
        var prepared = ArenaRecorder.Prepare(_catalog,
            new ArenaProgress(sample.Stamp.Lineage, true, new[] { new ArenaBest(sample.HeroId, 17) }),
            sample.Stamp.AttemptId, sample.HeroId, new SeededRandom(sample.Seed), hub);
        _wave = new ArenaScore(prepared).Open(prepared.Build);
        _owner = PlayerProfile.Default.WithUnlocked(new[] { _stage.CharacterId })
            .WithSelection(_stage.CharacterId, _stage.ModeId).WithShards(37)
            .WithArena(new ArenaProgress(_wave.Stamp.Lineage, true,
                new[] { new ArenaBest(_wave.HeroId, 17) }, _wave.Stamp.AttemptId));
        _disk = new Store { Profile = _owner };
        _loader = new Loader();
        _campaign = new SavedRun();
        _arena = new SavedArena();
        _profiles = new ProfileStore(_disk);
        _pending = new PendingRun(_catalog, _profiles, _campaign, _arena);
        _flow = new BootFlow(_loader, _disk, _profiles, _campaign, _text, _catalog, _arena);
    }

    [TearDown]
    public void Cleanup()
    {
        _flow.Dispose();
        Application.targetFrameRate = _rate;
        Time.timeScale = _scale;
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task FirstHealthySlotDoesNotWaitForOrGetReplacedByTheOther(bool campaignFirst)
    {
        _flow.Start();
        Assert.That(_disk.Reads, Is.EqualTo(3));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
        if (campaignFirst)
            _disk.Run.SetResult(SaveRead<RunSnapshot>.Loaded(_stage));
        else
            _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Loaded(_wave));
        await Task.Yield();
        Assert.That(_flow.Ready, Is.True);
        Assert.That(_flow.CampaignReady, Is.EqualTo(campaignFirst));
        Assert.That(_flow.Attempt.IsCompleted, Is.False);
        if (campaignFirst)
        {
            Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
            _pending.Resume(_campaign.Value);
            _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Loaded(_wave));
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => _pending.Set(_stage.ModeId, _stage.CharacterId, 1));
            _pending.Resume(_arena.Value);
            _disk.Run.SetResult(SaveRead<RunSnapshot>.Loaded(_stage));
        }
        await _flow.Attempt;
        Assert.That(_pending.Seed, Is.EqualTo(campaignFirst ? _stage.Seed : _wave.Seed));
        Assert.That(_pending.CharacterId, Is.EqualTo(campaignFirst ? _stage.CharacterId : _wave.HeroId));
        Assert.That(_campaign.Value, Is.EqualTo(_stage));
        Assert.That(_arena.Value, Is.EqualTo(_wave));
        Assert.That(_loader.Loads, Is.EqualTo(new[] { SceneLoader.Menu }));
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public void SlotFaultOnlyBlocksItsOwnLaunch([Values] bool campaign,
        [Values(SaveStatus.Unavailable, SaveStatus.Corrupt, SaveStatus.Unsupported,
            SaveStatus.Invalid, SaveStatus.RecoveryRequired)] SaveStatus status)
    {
        if (campaign)
            LogAssert.Expect(LogType.Error, new Regex("Could not load the run"));
        _disk.Run.SetResult(campaign ? SaveRead<RunSnapshot>.Failed(status, "run") : SaveRead<RunSnapshot>.Loaded(_stage));
        _disk.Arena.SetResult(campaign ? SaveRead<ArenaSnapshot>.Loaded(_wave) : SaveRead<ArenaSnapshot>.Failed(status, "arena"));
        _flow.Start();
        Assert.That(_flow.Ready, Is.True);
        Assert.That(_flow.CampaignReady, Is.EqualTo(!campaign));
        Assert.That(campaign ? _flow.RunStatus : _flow.ArenaStatus, Is.EqualTo(status));
        if (campaign)
        {
            Assert.Throws<InvalidOperationException>(() => _pending.Resume(_stage));
            _pending.Resume(_wave);
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
            _pending.Resume(_stage);
        }
        Assert.That(_pending.IsSet, Is.True);
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public void BothDamagedSlotsStayBlocked()
    {
        LogAssert.Expect(LogType.Error, new Regex("Could not load the run"));
        _disk.Run.SetResult(SaveRead<RunSnapshot>.Failed(SaveStatus.Corrupt, "run"));
        _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Failed(SaveStatus.Unsupported, "arena"));
        _flow.Start();
        Assert.AreEqual((false, SaveStatus.Corrupt, SaveStatus.Unsupported),
            (_flow.CampaignReady, _flow.RunStatus, _flow.ArenaStatus));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_stage));
        Assert.IsFalse(_pending.IsSet);
        Assert.Zero(_disk.Writes);
    }

    [Test]
    public void MissingCatalogReferencesBlockOnlyTheAffectedSlot()
    {
        var unknown = new ArenaSnapshot(_wave.Stamp, new ContentId("character.absent"), _wave.Seed,
            _wave.Phase, _wave.Totals, _wave.Plan, _wave.Build, _wave.RestSeconds);
        _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Loaded(unknown));
        _disk.Run.SetResult(SaveRead<RunSnapshot>.Loaded(_stage));
        _flow.Start();
        Assert.That(_flow.ArenaStatus, Is.EqualTo(SaveStatus.Invalid));
        Assert.That(_arena.IsPresent, Is.False);
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(unknown));
        _pending.Resume(_stage);
        Assert.That(_pending.CharacterId, Is.EqualTo(_stage.CharacterId));
    }

    [Test]
    public void BadSharedProfileBlocksBothSlots()
    {
        _disk.Profile = default;
        LogAssert.Expect(LogType.Error, new Regex("Could not load the player profile"));
        StartBoth();
        Assert.That(_flow.Ready || _profiles.IsReady, Is.False);
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_stage));
        Assert.That(_loader.Loads, Is.Empty);
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public void UnownedCampaignHeroIsNotSubstituted()
    {
        _disk.Profile = _owner.WithUnlocked(Array.Empty<ContentId>());
        LogAssert.Expect(LogType.Error, new Regex("Could not load the run"));
        StartBoth();
        Assert.That(_campaign.IsPresent, Is.False);
        Assert.That(_flow.RunStatus, Is.EqualTo(SaveStatus.Invalid));
        Assert.Throws<InvalidOperationException>(() => _pending.Set(ArenaSnapshot.Mode, _stage.CharacterId, 1));
        _pending.Resume(_arena.Value);
        Assert.That(_pending.CharacterId, Is.EqualTo(_wave.HeroId));
    }

    [TestCase("prepared")]
    [TestCase("terminal")]
    [TestCase("unbound")]
    [TestCase("lineage")]
    [TestCase("attempt")]
    [TestCase("settled")]
    [TestCase("future")]
    [TestCase("locked")]
    [TestCase("missing")]
    public void NoResumeOrNewRunOverUnresolvedAttempt(string reason)
    {
        var stamp = _wave.Stamp;
        if (reason == "prepared")
            _wave = ArenaDiskTests.Snapshot(1);
        if (reason == "terminal")
            _wave = ArenaDiskTests.Snapshot(3, outcome: ArenaOutcome.Death);
        if (reason == "future")
            _wave = ArenaDiskTests.Snapshot(3, 2);
        var profile = PlayerProfile.Default.WithUnlocked(new[] { _stage.CharacterId });
        _disk.Profile = profile.WithArena(new ArenaProgress(reason == "lineage" ? Guid.NewGuid() : stamp.Lineage,
            reason != "locked", Array.Empty<ArenaBest>(),
            reason is "locked" or "unbound" ? Guid.Empty : reason == "attempt" ? Guid.NewGuid() : stamp.AttemptId,
            reason == "settled" ? 1 : 0));
        StartBoth(reason == "missing");
        Assert.Catch<Exception>(() => _pending.Resume(_wave));
        Assert.Throws<InvalidOperationException>(() => _pending.Set(ArenaSnapshot.Mode, _wave.HeroId, 1));
        _pending.Resume(_campaign.Value);
        Assert.That(_pending.Snapshot, Is.EqualTo(_stage));
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public void AForeignHeroCannotTakeOverAStageRestore()
    {
        StartBoth();
        _pending.Resume(_stage);
        using var root = Root();
        using var scope = root.CreateScope(RunInstaller.Install);
        var session = scope.Resolve<RunSession>();
        Assert.Throws<ArgumentException>(() => session.Start(new RunConfig(_stage.ModeId, _wave.HeroId,
            _stage.Seed, _stage.StageIndex, SpawnPlan.Empty, _stage)));
        Assert.That(session.State, Is.Null);
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public async Task DisposedBootDropsLateArenaWithoutChangingCampaign()
    {
        _disk.Run.SetResult(SaveRead<RunSnapshot>.Loaded(_stage));
        _flow.Start();
        _pending.Resume(_stage);
        _flow.Dispose();
        _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Loaded(_wave));
        await _flow.Attempt;
        Assert.That(_arena.IsPresent, Is.False);
        Assert.That(_pending.Snapshot, Is.EqualTo(_stage));
        Assert.That(_loader.Loads.Count, Is.EqualTo(1));
    }

    [Test]
    public void EmptySlotsPermitOneFreshRequestOnly()
    {
        _disk.Profile = _owner.WithArena(new ArenaProgress(_wave.Stamp.Lineage, true, Array.Empty<ArenaBest>()));
        _disk.Run.SetResult(SaveRead<RunSnapshot>.Missing);
        _disk.Arena.SetResult(SaveRead<ArenaSnapshot>.Missing);
        _flow.Start();
        Assert.Throws<InvalidOperationException>(() => _pending.Set(ArenaSnapshot.Mode, new ContentId("character.dervish"), 6));
        Assert.Throws<InvalidOperationException>(() => _pending.Set(_stage.ModeId, new ContentId("character.absent"), 6));
        Assert.Throws<InvalidOperationException>(() => _pending.Set(new ContentId("mode.sunscar"), _wave.HeroId, 6));
        _pending.Set(ArenaSnapshot.Mode, _wave.HeroId, 6);
        Assert.Throws<InvalidOperationException>(() => _pending.Set(_stage.ModeId, _stage.CharacterId, 7));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
        Assert.That(_pending.Seed, Is.EqualTo(6));
        Assert.That(_pending.Snapshot.HasValue || _pending.Arena.HasValue, Is.False);
        _pending.Clear();
        _pending.Set(_stage.ModeId, _stage.CharacterId, 7);
        Assert.That(_pending.Seed, Is.EqualTo(7));
    }

    [Test]
    public void RejectsMixedWrongAndStalePayloadsBeforeStarting()
    {
        StartBoth();
        Assert.Throws<ArgumentException>(() => new RunConfig(_wave.ModeId, _wave.HeroId, _wave.Seed, 1,
            SpawnPlan.Empty, _stage, arenaRestore: _wave));
        foreach (var other in new[] { _stage.CharacterId, _wave.HeroId })
            Assert.Throws<ArgumentException>(() => new RunConfig(_wave.ModeId, other,
                other == _wave.HeroId ? 5 : _wave.Seed, 1, SpawnPlan.Empty, null, arenaRestore: _wave));
        Assert.Throws<ArgumentException>(() => new RunConfig(_stage.ModeId, _wave.HeroId, _wave.Seed, 1,
            SpawnPlan.Empty, null, arenaRestore: _wave));
        Assert.Throws<InvalidOperationException>(() => _pending.Resume(ArenaDiskTests.Snapshot(2)));
        _pending.Resume(_stage);
        _campaign.Clear();
        using var root = Root();
        using var stale = root.CreateScope(RunInstaller.Install);
        Assert.Catch<Exception>(() => stale.Resolve<RunLaunch>());
        _pending.Clear();
        _pending.Set(_stage.ModeId, _stage.CharacterId, 17);
        _campaign.Set(_stage);
        using var late = root.CreateScope(RunInstaller.Install);
        Assert.Catch<Exception>(() => late.Resolve<RunLaunch>());
        _pending.Clear();
        _pending.Resume(_wave);
        _profiles.Adopt(PlayerProfile.Default.WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>())));
        using var replaced = root.CreateScope(RunInstaller.Install);
        Assert.Catch<Exception>(() => replaced.Resolve<RunLaunch>());
        Assert.That(_disk.Writes, Is.Zero);
    }

    [Test]
    public void ArenaScopeIgnoresEvenCampaignTaggedLifecycleEvents()
    {
        StartBoth();
        _pending.Resume(_wave);
        using var root = Root();
        using var scope = root.CreateScope(RunInstaller.Install);
        var hub = scope.Resolve<DomainEventHub>();
        var shards = scope.Resolve<ShardWriter>();
        scope.Resolve<PlaceWriter>();
        scope.Resolve<SaveWriter>();
        _pending.Clear();
        Assert.That(scope.Resolve<IRandom>().Capture(), Is.EqualTo(_wave.Plan.Random));
        hub.Publish(new RunSnapshotTaken(_stage));
        hub.Publish(new EnemyDied(1, new ContentId("enemy.croaker"), default));
        hub.Publish(new ShardsAwarded(200, 31, 6, new[] { new ContentId("enemy.frog") }, _stage.ModeId));
        hub.Publish(new ModeFinished(_stage.ModeId, 30));
        hub.Publish(new PlayerDied(2));
        hub.Publish(new RunEnded(2));
        Assert.That(_profiles.Current, Is.EqualTo(_owner));
        Assert.That(_campaign.Value, Is.EqualTo(_stage));
        Assert.That(_arena.Value, Is.EqualTo(_wave));
        Assert.That(shards.NewlyUnlockedCharacterIds, Is.Empty);
        Assert.That(_disk.Writes, Is.Zero);
    }

    [TestCase(3)]
    [TestCase(4)]
    public void PreCarryLaterOpeningBlocksOnlyArena(int revision)
    {
        _wave = ArenaDiskTests.Snapshot(revision);
        StartBoth();
        Assert.IsTrue(_arena.IsPresent);
        var failure = Assert.Throws<InvalidOperationException>(() => _pending.Resume(_wave));
        StringAssert.Contains("hero continuity", failure.InnerException.Message);
        Assert.AreEqual(SaveStatus.Invalid, _arena.Status);
        Assert.IsFalse(_pending.IsSet);
        Assert.Throws<InvalidOperationException>(() => _pending.Set(ArenaSnapshot.Mode, _wave.HeroId, 1));
        _pending.Resume(_campaign.Value);
        Assert.AreEqual(_stage, _pending.Snapshot);
        Assert.Zero(_disk.Writes);
    }

    private void StartBoth(bool missing = false)
    {
        _disk.Run.SetResult(SaveRead<RunSnapshot>.Loaded(_stage));
        _disk.Arena.SetResult(missing ? SaveRead<ArenaSnapshot>.Missing : SaveRead<ArenaSnapshot>.Loaded(_wave));
        _flow.Start();
    }

    private IObjectResolver Root()
    {
        var builder = new ContainerBuilder();
        builder.RegisterInstance(_pending);
        builder.RegisterInstance(_campaign);
        builder.RegisterInstance(_catalog);
        builder.RegisterInstance(_profiles);
        builder.RegisterInstance<ISaveStore>(_disk);
        builder.Register<UnityClock>(Lifetime.Singleton).As<IClock>();
        return builder.Build();
    }

    private sealed class Loader : SceneLoader
    {
        public override string Active => Boot;
        public List<string> Loads { get; } = new();
        public override Task LoadAsync(string sceneName)
        {
            Loads.Add(sceneName);
            return Task.CompletedTask;
        }
    }

    private sealed class Store : ISaveStore
    {
        public PlayerProfile Profile;
        public int Reads;
        public int Writes;
        public readonly TaskCompletionSource<SaveRead<RunSnapshot>> Run = new();
        public readonly TaskCompletionSource<SaveRead<ArenaSnapshot>> Arena = new();

        public Task<SaveRead<PlayerProfile>> LoadProfile()
        {
            Reads++;
            return Task.FromResult(SaveRead<PlayerProfile>.Loaded(Profile));
        }

        public Task<SaveRead<RunSnapshot>> LoadRun() { Reads++; return Run.Task; }
        public Task<SaveRead<ArenaSnapshot>> LoadArena() { Reads++; return Arena.Task; }
        public Task SaveRun(RunSnapshot run) => Write();
        public Task ClearRun() => Write();
        public Task SaveProfile(PlayerProfile profile) => Write();
        public Task SaveArena(ArenaSnapshot snapshot) => Write();
        public Task ClearArena(ArenaStamp expected) => Write();

        private Task Write()
        {
            Writes++;
            return Task.CompletedTask;
        }
    }
}
