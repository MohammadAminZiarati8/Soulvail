using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using UnityEditor;
using Step = Soulvail.Game.Adapters.LocalJsonSaveStore.WriteStep;
using UnityEngine;
using UnityEngine.TestTools;

namespace Soulvail.Tests.Game.Adapters;

public sealed class ArenaSettlementTests
{
    private ContentCatalog _catalog;
    private TableLocalizer _text;
    private string _root;
    private string Arena => Path.Combine(_root, "arena.json");
    private string Profile => Path.Combine(_root, "profile.json");
    private string Run => Path.Combine(_root, "run.json");
    private string _campaignHash;
    private BootFlow _boot;
    private SavedRun _campaign;
    private SavedArena _saved;
    private ProfileStore _profiles;
    private ArenaSaveWriter _writer;
    private FaultStore _disk;
    private int _rate;
    private float _scale;
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private PlayerProfile Owner => _disk.LoadProfile().Result.Value;

    [OneTimeSetUp]
    public void Catalog()
    {
        _catalog = ArenaDiskTests.Catalog();
        _text = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(
            "Assets/_Project/Data/Localisation/English.asset"));
    }

    [SetUp]
    public void Create()
    {
        _rate = Application.targetFrameRate;
        _scale = Time.timeScale;
        _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "arena-pay-" + Guid.NewGuid().ToString("N"))).FullName;
        var store = new LocalJsonSaveStore(_root, _catalog);
        var stage = ArenaDiskTests.Campaign(_catalog);
        store.SaveRun(stage).GetAwaiter().GetResult();
        _campaignHash = Hash(Run);
        var progress = new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(Beastmaster, 8) },
            testStartSeed: 472);
        var profile = PlayerProfile.Default.WithArena(progress).WithShards(500)
            .WithUnlocked(new[] { Beastmaster }).WithSelection(Beastmaster, stage.ModeId)
            .WithBestStage(stage.ModeId, 6).WithMetArchetypes(new[] { new ContentId("enemy.frog") });
        store.SaveProfile(profile).GetAwaiter().GetResult();
        Restart();
    }

    private void Restart()
    {
        _boot?.Dispose();
        _disk = new FaultStore(new LocalJsonSaveStore(_root, _catalog));
        _profiles = new ProfileStore(_disk);
        _campaign = new SavedRun();
        _saved = new SavedArena();
        _writer = new ArenaSaveWriter(_disk, _profiles, _saved, _catalog);
        _boot = new BootFlow(new Loader(), _disk, _profiles, _campaign, _text, _catalog, _saved, _writer);
        _boot.Start();
        _boot.Attempt.GetAwaiter().GetResult();
        Assert.That(_boot.CampaignReady, Is.True);
        Assert.That(_campaign.Value.Seed, Is.EqualTo(50508));
    }

    [TearDown]
    public void Cleanup()
    {
        _boot?.Dispose();
        Application.targetFrameRate = _rate;
        Time.timeScale = _scale;
        Assert.That(Hash(Run), Is.EqualTo(_campaignHash));
        Directory.Delete(_root, true);
    }

    private static string Hash(string file)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-", "");
    }

    [Test]
    public void RealOpeningSurvivesFreshStoreAndProfileSelection()
    {
        Assert.AreEqual(Beastmaster, Owner.SelectedCharacterId);
        Assert.IsTrue(_writer.Prepare(Ranger, int.MinValue, Guid.NewGuid()).Result);
        var original = _saved.Value;
        var bytes = Hash(Arena);
        var bound = Hash(Profile);
        Assert.AreEqual((Ranger, 2L, 500), (original.HeroId, original.Stamp.Revision, Owner.Shards));
        for (int i = 0; i < 3; i++)
        {
            Restart();
            var pending = new PendingRun(_catalog, _profiles, _campaign, _saved);
            pending.Resume(original);
            Assert.AreEqual(Ranger, pending.CharacterId);
            Assert.IsTrue(_saved.Value.Matches(original));
            Assert.IsFalse(_writer.Commit(original).Result);
            Assert.IsFalse(_writer.Prepare(Beastmaster, 1, Guid.NewGuid()).Result);
            Assert.AreEqual((bytes, bound), (Hash(Arena), Hash(Profile)));
        }
    }

    [Test]
    public void OriginalV1WithoutExactClocksLoadsWithoutRewriting()
    {
        Assert.IsTrue(_writer.Prepare(Ranger, 17, Guid.NewGuid()).Result);
        var slot = _saved.Value;
        string source = ArenaDiskTests.Legacy("opening")
            .Replace("3837853847f54173bef49a088e152b6e", slot.Stamp.Lineage.ToString("N"))
            .Replace("d2b22dd2529a494ab805912efb2a4ff2", slot.Stamp.AttemptId.ToString("N"))
            .Replace("\"previousBest\":17", "\"previousBest\":0");
        string legacy = Regex.Replace(source, "\"clocks\":true,.*?\"combatSeconds\":[^,]+,", "");
        Assert.AreNotEqual(source, legacy);
        File.WriteAllText(Arena, legacy);
        Restart();
        var pending = new PendingRun(_catalog, _profiles, _campaign, _saved);
        pending.Resume(_saved.Value);
        Assert.IsNull(pending.Arena.Value.Build.SimulatedTime);
        Assert.AreEqual(legacy, File.ReadAllText(Arena));
    }

    [TestCase("hp", "9999")]
    [TestCase("x", "24")]
    [TestCase("combatSeconds", "5")]
    [TestCase("elapsedSeconds", "40")]
    [TestCase("simulatedTime", "-5")]
    [TestCase("price", "8")]
    [TestCase("role", "\"Support\"")]
    [TestCase("objective", "\"Elite\"")]
    public void CorruptOpeningBlocksOnlyArenaAndPreservesSource(string field, string replacement)
    {
        Assert.IsTrue(_writer.Prepare(Ranger, 9, Guid.NewGuid()).Result);
        var source = File.ReadAllText(Arena);
        var pattern = new Regex("\"" + field + "\":[^,}]+");
        var changed = pattern.Replace(source, "\"" + field + "\":" + replacement, 1);
        Assert.AreNotEqual(source, changed);
        File.WriteAllText(Arena, changed);
        var profile = Hash(Profile);
        Restart();
        var pending = new PendingRun(_catalog, _profiles, _campaign, _saved);
        if (_saved.IsPresent)
            Assert.Throws<InvalidOperationException>(() => pending.Resume(_saved.Value));
        Assert.AreEqual(SaveStatus.Invalid, _saved.Status);
        Assert.IsFalse(pending.IsSet);
        Assert.IsFalse(_writer.Prepare(Ranger, 17, Guid.NewGuid()).Result);
        pending.Resume(_campaign.Value);
        Assert.AreEqual((changed, profile), (File.ReadAllText(Arena), Hash(Profile)));
    }

    private ArenaSnapshot Prepare(int seed = 708)
    {
        using var hub = new DomainEventHub();
        return ArenaRecorder.Prepare(_catalog, _profiles.Current.Arena, Guid.NewGuid(), Ranger, new SeededRandom(seed), hub);
    }

    private ArenaSnapshot Rest()
    {
        var score = new ArenaScore(_saved.Value);
        score.Damage(120, 74.125, true);
        score.Advance(12.5f, false);
        foreach (var target in _saved.Value.Plan.Arrivals)
            score.Kill(1, target.Ordinal);
        return score.Clear(NextPlan(1), _saved.Value.Build, 2.5f, 0);
    }

    private void Save(ArenaSnapshot slot) =>
        Assert.That(_writer.Commit(slot).Result, Is.True, _writer.LastError?.ToString());

    private ArenaSnapshot ToTerminal()
    {
        Save(Prepare());
        Save(Rest());
        Save(new ArenaScore(_saved.Value).Open(_saved.Value.Build));
        return new ArenaScore(_saved.Value).End(false, true);
    }

    private void Paid(ArenaSnapshot terminal, bool bonus = false)
    {
        var profile = Owner;
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Paid));
        Assert.That(_disk.LoadArena().Result.Value.Matches(terminal), Is.True);
        Assert.That(profile.Shards, Is.EqualTo(bonus ? 510 : 505));
        Assert.That(profile.Arena.ActiveAttempt, Is.EqualTo(Guid.Empty));
        Assert.That(profile.Arena.SettledSequence, Is.EqualTo(1));
        Assert.That(profile.Arena.Receipt.Value, Is.EqualTo(
            new ArenaReceipt(terminal.Stamp.AttemptId, Ranger, 2, 5, bonus)));
        Assert.That((profile.Arena.BestWave(Ranger), profile.Arena.HighestWave), Is.EqualTo((2, 8)));
        Assert.That(profile.Arena.TestStartSeed, Is.EqualTo(472));
        Assert.That(profile.BestStage(ArenaAccess.Jungle), Is.EqualTo(6));
        Assert.That(profile.MetArchetypeIds, Is.EqualTo(new[] { new ContentId("enemy.frog") }));
        Assert.That(profile.UnlockedCharacterIds, Is.EqualTo(new[] { Beastmaster }));
        Assert.That(profile.SelectedCharacterId, Is.EqualTo(Beastmaster));
        Assert.That(profile.FinishedModeIds, Is.Empty);
        var pending = new PendingRun(_catalog, _profiles, _campaign, _saved);
        Assert.Throws<ArgumentException>(() => pending.Resume(terminal));
        Assert.Throws<InvalidOperationException>(() => pending.Set(ArenaSnapshot.Mode, Ranger, 0));
        pending.Resume(_campaign.Value);
    }

    public enum Point { None, Prepare, Bind, Open, Rest, Next, Terminal, Pay, Bonus, Retire, Journal }

    [Test]
    public void ReplacementEdges([Values(Point.Prepare, Point.Bind, Point.Open, Point.Rest, Point.Next,
        Point.Terminal, Point.Pay, Point.Bonus, Point.Retire)] Point point, [Values] bool lostAck)
    {
        Exercise(point, lostAck);
    }

    [Test]
    public void ActualFileEdges([Values(Point.Prepare, Point.Bind, Point.Open, Point.Rest, Point.Next,
        Point.Terminal, Point.Pay, Point.Bonus)] Point point,
        [Values(Step.Create, Step.Partial, Step.Flushed, Step.Replace, Step.Replaced, Step.Verified)] Step step)
    {
        _disk.Interrupt = step;
        bool durable = step is Step.Replaced or Step.Verified || point == Point.Prepare && step is Step.Flushed or Step.Replace;
        Exercise(point, durable);
    }

    [TestCase(Step.Retire)]
    [TestCase(Step.Retired)]
    public void ActualRetirementEdges(Step step)
    {
        _disk.Interrupt = step;
        Exercise(Point.Retire, step == Step.Retired);
    }

    private void Exercise(Point point, bool lostAck)
    {
        _disk.PointToFail = point;
        _disk.After = lostAck;
        _disk.AtFault = () =>
        {
            string Digest(string file) => File.Exists(file) ? Hash(file) : "-";
            Assert.AreEqual(_campaignHash, Hash(Run));
            TestContext.WriteLine($"AR19 files {point} {_disk.Interrupt} {Digest(Arena)} {Digest(Profile)} " +
                $"{Digest(Arena + ".tmp")} {Digest(Profile + ".tmp")} {_campaignHash}");
        };
        if (!lostAck && point is Point.Bind or Point.Pay or Point.Bonus)
            LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));

        void Check(Task<bool> task, Point edge)
        {
            if (edge != point)
            {
                Assert.That(task.Result, Is.True, _writer.LastError?.ToString());
                return;
            }
            Assert.That(_disk.Fired, Is.True);
            Assert.That(task.Result, Is.EqualTo(lostAck));
            if (_disk.Interrupt is Step.Partial or Step.Flushed)
                _disk.AtFault(); // the failing stream has now closed
            if (lostAck)
                return;
            if (point == Point.Retire)
            {
                Assert.That(_writer.State, Is.EqualTo(ArenaState.Paid));
                Assert.That(_writer.Retire(_saved.Value.Stamp).Result, Is.True);
                return;
            }
            if (point == Point.Terminal)
            {
                Assert.That(_writer.State, Is.EqualTo(ArenaState.Blocked));
                Assert.That(_writer.Commit(new ArenaScore(_saved.Value).End(true, false)).Result, Is.False);
            }
            Assert.That(_writer.Retry().Result, Is.True, _writer.LastError?.ToString());
        }

        var first = Prepare();
        Check(_writer.Commit(first), point is Point.Bind or Point.Open ? point : Point.Prepare);
        Assert.That(Owner.Arena.ActiveAttempt, Is.EqualTo(first.Stamp.AttemptId));
        Check(_writer.Commit(Rest()), Point.Rest);
        Check(_writer.Commit(new ArenaScore(_saved.Value).Open(_saved.Value.Build)), Point.Next);
        var terminal = new ArenaScore(_saved.Value).End(false, true);
        Check(_writer.Commit(terminal), point == Point.Pay ? Point.Pay : Point.Terminal);
        Paid(terminal);
        Check(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified), Point.Bonus);
        Paid(terminal, true);
        Check(_writer.Retire(terminal.Stamp), Point.Retire);
        Assert.That(_disk.Fired, Is.True);
        Restart();
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Retired));
        Assert.That(Owner.Shards, Is.EqualTo(510));
        Assert.That(Owner.Arena.Receipt.Value.BonusClaimed, Is.True);
        Assert.That(File.Exists(Arena), Is.False);
    }

    [TestCase(Point.Bind), TestCase(Point.Open), TestCase(Point.Rest), TestCase(Point.Next)]
    [TestCase(Point.Terminal), TestCase(Point.Pay), TestCase(Point.Bonus), TestCase(Point.Retire)]
    public void ColdBootAfterInterruptedStep(Point point)
    {
        _disk.PointToFail = point;
        if (point is Point.Bind or Point.Pay or Point.Bonus)
            LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
        var first = Prepare();
        bool ok = _writer.Commit(first).Result;
        if (ok)
            ok = _writer.Commit(Rest()).Result;
        if (ok)
            ok = _writer.Commit(new ArenaScore(_saved.Value).Open(_saved.Value.Build)).Result;
        ArenaSnapshot terminal = default;
        if (ok)
        {
            terminal = new ArenaScore(_saved.Value).End(true, false);
            ok = _writer.Commit(terminal).Result;
        }
        if (ok)
            ok = point == Point.Bonus ? _writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result :
                _writer.Retire(terminal.Stamp).Result;
        Assert.That(ok, Is.False);
        var before = Hash(Arena);
        Restart();
        if (point is Point.Pay or Point.Bonus or Point.Retire)
            Paid(terminal);
        else
        {
            Assert.That(_writer.State, Is.EqualTo(ArenaState.Active));
            Assert.That(Owner.Arena.ActiveAttempt, Is.EqualTo(first.Stamp.AttemptId));
            Assert.That(_saved.Value.Phase, Is.EqualTo(point == Point.Next ? ArenaPhase.Rest : ArenaPhase.Opening));
            Assert.That(Owner.Shards, Is.EqualTo(500));
        }
        if (point is not (Point.Bind or Point.Open))
            Assert.That(Hash(Arena), Is.EqualTo(before));
        var after = (Hash(Arena), Hash(Profile));
        Restart();
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(after));
        TestContext.WriteLine($"{point} {_writer.State} wallet {Owner.Shards} revision {_saved.Value.Stamp.Revision} " +
            $"profile {after.Item2} Arena {after.Item1} Campaign {_campaignHash}");
    }

    [Test]
    public void ReplayAndLateCallbacksCannotAlterTheNextAttempt()
    {
        var terminal = ToTerminal();
        var prior = _saved.Value;
        byte[] oldActive = File.ReadAllBytes(Arena);
        Save(terminal);
        var hashes = (Hash(Arena), Hash(Profile));
        Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That(_writer.Commit(new ArenaScore(prior).End(true, false)).Result, Is.False);
        Assert.That(_writer.Bonus(prior.Stamp, ArenaBonus.Verified).Result, Is.False);
        Assert.That(_writer.Retire(prior.Stamp).Result, Is.False);
        foreach (ArenaBonus input in new[] { ArenaBonus.Unavailable, ArenaBonus.Skipped, ArenaBonus.Cancelled })
            Assert.That(_writer.Bonus(terminal.Stamp, input).Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Restart();
        Paid(terminal);
        Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.True);
        Restart();
        Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        Paid(terminal, true);
        Assert.That(_writer.Retire(terminal.Stamp).Result, Is.True);
        Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        File.WriteAllBytes(Arena, oldActive);
        Restart();
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Blocked));
        Assert.That(Owner.Shards, Is.EqualTo(510));
        File.Delete(Arena);
        Restart();
        Save(Prepare(709));
        var next = _saved.Value;
        Assert.That(next.Stamp.Sequence, Is.EqualTo(2));
        Assert.That(next.Totals.PreviousBest, Is.EqualTo(2));
        Assert.That(next.Stamp.AttemptId, Is.Not.EqualTo(prior.Stamp.AttemptId));
        hashes = (Hash(Arena), Hash(Profile));
        Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        Assert.That(_writer.Retire(terminal.Stamp).Result, Is.False);
        Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Save(new ArenaScore(next).End(true, false));
        Assert.That(Owner.Arena.BestWave(Ranger), Is.EqualTo(2));
        Assert.That(Owner.Arena.Receipt.Value.BasePaid, Is.Zero);
        Assert.That(_writer.Bonus(_saved.Value.Stamp, ArenaBonus.Verified).Result, Is.False);
    }

    [TestCase("missing"), TestCase("corrupt"), TestCase("future"), TestCase("conflict")]
    [TestCase("sequence"), TestCase("hero"), TestCase("lineage"), TestCase("amount"), TestCase("revision")]
    public void UnresolvedSlotIsPreserved(string problem)
    {
        var terminal = ToTerminal();
        _disk.SaveArena(terminal).GetAwaiter().GetResult();
        string json = File.ReadAllText(Arena);
        string bad = problem switch
        {
            "missing" => null,
            "corrupt" => "{",
            "future" => json.Replace("\"version\":2", "\"version\":9"),
            "conflict" => json.Replace(terminal.Stamp.AttemptId.ToString("N"), Guid.NewGuid().ToString("N")),
            "sequence" => json.Replace("\"sequence\":1", "\"sequence\":2"),
            "hero" => json.Replace(Ranger.Value, Beastmaster.Value),
            "lineage" => json.Replace(terminal.Stamp.Lineage.ToString("N"), Guid.NewGuid().ToString("N")),
            "amount" => json.Replace("\"clearShards\":5", "\"clearShards\":9").Replace("\"baseDue\":5", "\"baseDue\":9"),
            _ => json.Replace("\"revision\":5", "\"revision\":55")
        };
        Assert.That(bad, Is.Not.EqualTo(json));
        if (bad == null)
            File.Delete(Arena);
        else
            File.WriteAllText(Arena, bad);
        string hash = Hash(Profile);
        Restart();
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Blocked));
        Assert.That(Hash(Profile), Is.EqualTo(hash));
        Assert.That(File.Exists(Arena) ? File.ReadAllText(Arena) : null, Is.EqualTo(bad));
    }

    [Test]
    public void WalletOverflowLeavesTerminalForRecovery([Values] bool bonus)
    {
        var terminal = ToTerminal();
        Assert.That(_profiles.Update(p => p.WithShards(int.MaxValue - (bonus ? 5 : 4))).Result, Is.True);
        if (bonus)
        {
            Save(terminal);
            Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        }
        else
            Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That(_writer.LastError, Is.TypeOf<OverflowException>());
        var hashes = (Hash(Arena), Hash(Profile));
        Restart();
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Assert.That(_writer.State, Is.EqualTo(bonus ? ArenaState.Paid : ArenaState.Terminal));
        Assert.That(_profiles.Update(p => p.WithShards(p.Shards - 10)).Result, Is.True);
        Assert.That(bonus ? _writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result : _writer.Retry().Result, Is.True);
        Assert.That(Owner.Shards, Is.EqualTo(int.MaxValue - (bonus ? 5 : 9)));
    }

    [Test]
    public async Task CancelledBoundaryRetainsIntentAcrossSceneDisposal()
    {
        var terminal = ToTerminal();
        var before = Hash(Arena);
        _disk.Delay = Point.Terminal;
        var payment = _writer.Commit(terminal);
        var flush = _writer.FlushPending();
        Assert.AreSame(flush, _writer.FlushPending());
        Assert.IsFalse(flush.IsCompleted);
        _boot.Dispose();
        _disk.Release.SetCanceled();
        Assert.IsFalse(await payment);
        Assert.IsFalse(await flush);
        Assert.IsTrue(_writer.RequiresRetry);
        Assert.AreEqual(before, Hash(Arena));
        Assert.AreEqual(500, Owner.Shards);
        _disk.Delay = default;
        Assert.IsTrue(await _writer.Retry());
        Restart();
        Assert.AreEqual(500 + terminal.Totals.BaseDue, Owner.Shards);
        Assert.AreEqual(ArenaState.Paid, _writer.State);
    }

    [Test]
    public async Task DelayedWritesSurviveDisposalAndMergeConcurrentChanges([Values] bool delayProfile)
    {
        var terminal = ToTerminal();
        await _profiles.Update(p => p.WithUnlocked(Array.Empty<ContentId>()).WithShards(6000));
        _disk.Delay = delayProfile ? Point.Pay : Point.Terminal;
        var payment = _writer.Commit(terminal);
        Assert.That(payment.IsCompleted, Is.False);
        Assert.That(await _writer.Commit(terminal), Is.False);
        Assert.That(await _writer.Retire(terminal.Stamp), Is.False);
        Assert.That(_profiles.Persisted.Value.Arena.Receipt, Is.Null);
        Assert.That(_profiles.Current.Arena.Receipt, Is.Null);
        Assert.That(_profiles.Current.Shards, Is.EqualTo(6000));
        _boot.Dispose();
        var purchase = _profiles.Unlock(Beastmaster, _catalog);
        var other = _profiles.Update(p => p.WithLocale("fr").WithHaptics(false).WithShards(p.Shards + 91)
            .WithSeenFirstActiveHint(true).WithBestStage(ArenaAccess.Jungle, 14).WithFinished(ArenaAccess.Jungle));
        _disk.Release.SetResult(true);
        Assert.That(await payment && await purchase && await other, Is.True);
        Restart();
        var p = Owner;
        Assert.That((p.Shards, p.Locale, p.HapticsEnabled, p.SeenFirstActiveHint), Is.EqualTo((1096, "fr", false, true)));
        Assert.That(p.BestStage(ArenaAccess.Jungle), Is.EqualTo(14));
        Assert.That(p.FinishedModeIds, Does.Contain(ArenaAccess.Jungle));
        Assert.That(p.UnlockedCharacterIds, Does.Contain(Beastmaster));
        Assert.That(p.Arena.Receipt.Value.AttemptId, Is.EqualTo(terminal.Stamp.AttemptId));
        Assert.That(p.Arena.BestWave(Ranger), Is.EqualTo(2));
    }


    [Test]
    public void JournalAndCapThroughDisk([Values] bool lostAck, [Values] bool partial)
    {
        Save(Prepare(4));
        for (int wave = 1; wave <= 30; wave++)
        {
            var score = new ArenaScore(_saved.Value);
            Assert.That(ArenaSettlement.BestWave(Owner, _saved.Value, _catalog, Ranger), Is.EqualTo(wave));
            Assert.That(ArenaSettlement.BestWave(Owner, _saved.Value, _catalog), Is.EqualTo(Math.Max(8, wave)));
            score.Advance(Math.Max(10, _saved.Value.Plan.Duration), false);
            score.Damage(15, 10, true);
            score.Kill(wave, 1);
            if (wave != 20)
                for (int i = 2; i <= _saved.Value.Plan.Arrivals.Count; i++)
                    score.Kill(wave, i);
            if (wave == 20)
            {
                _disk.PointToFail = Point.Journal;
                _disk.After = lostAck;
                var journal = score.Journal().Value;
                Assert.That(_writer.Commit(journal).Result, Is.EqualTo(lostAck));
                if (!lostAck)
                    Assert.That(_writer.Retry().Result, Is.True);
                var hash = Hash(Arena);
                Restart();
                Assert.That(Hash(Arena), Is.EqualTo(hash));
                Assert.That(_saved.Value.Matches(journal), Is.True);
                score = new ArenaScore(_saved.Value);
                score.Kill(wave, 2);
                Assert.That(score.Journal(), Is.Null);
                if (partial)
                {
                    Save(score.End(true, false));
                    Assert.That(Owner.Shards, Is.EqualTo(761));
                    Assert.That(Owner.Arena.HighestWave, Is.EqualTo(20));
                    Assert.That(_saved.Value.Totals.Damage, Is.EqualTo(190));
                    return;
                }
                score.Kill(wave, 1);
            }
            var preview = NextPlan(wave);
            Save(score.Clear(preview, _saved.Value.Build, _saved.Value.Plan.Terms.RestSeconds, 0));
            if (wave == 20)
                Assert.That(_saved.Value.Totals.BaseDue, Is.EqualTo(310));
            if (wave < 30)
                Save(new ArenaScore(_saved.Value).Open(_saved.Value.Build));
        }
        var result = new ArenaScore(_saved.Value).End(false, true);
        Save(result);
        Assert.That(Owner.Arena.HighestWave, Is.EqualTo(30));
        Assert.That(Owner.Shards, Is.EqualTo(1005));
        Assert.That(_writer.Bonus(result.Stamp, ArenaBonus.Verified).Result, Is.True);
        Assert.That(Owner.Shards, Is.EqualTo(1510));
        Assert.That(Owner.Arena.Receipt.Value.BasePaid, Is.EqualTo(505));
    }

    private ArenaPlan NextPlan(int wave) => ArenaDiskTests.Draw(_catalog, wave + 1, _saved.Value.Seed);

    private void ToPair()
    {
        Save(Prepare(4));
        for (int wave = 1; wave <= 19; wave++)
        {
            var current = new ArenaScore(_saved.Value);
            current.Advance(Math.Max(10, _saved.Value.Plan.Duration), false);
            current.Damage(10, 10, true);
            foreach (var entry in _saved.Value.Plan.Arrivals)
                Assert.IsTrue(current.Kill(wave, entry.Ordinal));
            var preview = NextPlan(wave);
            Save(current.Clear(preview, _saved.Value.Build, _saved.Value.Plan.Terms.RestSeconds, 0));
            Save(new ArenaScore(_saved.Value).Open(_saved.Value.Build));
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    public async Task SuspendBetweenCreditAndAcknowledgement(int first)
    {
        ToPair();
        var before = Hash(Arena);
        var play = new ArenaScore(_saved.Value);
        Assert.IsTrue(play.Kill(20, first));
        var journal = play.Journal().Value;
        _disk.Delay = Point.Journal;
        var previous = _saved.Value;
        var pending = _writer.Commit(journal);
        var home = _writer.ConfirmHome(journal);
        var stale = _writer.ConfirmHome(previous);
        Assert.IsFalse(home.IsCompleted || stale.IsCompleted);
        var flush = _writer.FlushPending();
        using var pause = new RunPause();
        pause.Pause(PauseReason.Menu);
        for (int i = 0; i < 10; i++)
        {
            Assert.AreSame(flush, _writer.FlushPending());
            Assert.IsFalse(await _writer.Retry());
            play.Advance(120, pause.IsPaused);
            Assert.AreEqual(journal.Totals.Elapsed, play.Totals.Elapsed);
            Assert.AreEqual(before, Hash(Arena));
        }
        _disk.Release.SetResult(true);
        Assert.IsTrue(await pending && await flush);
        Assert.IsTrue(await home);
        Assert.IsFalse(await stale);
        pause.Resume(PauseReason.Menu);
        Restart();
        Assert.IsTrue(journal.Matches(_saved.Value));
        var replay = new ArenaScore(_saved.Value);
        Assert.IsTrue(replay.Kill(20, 3 - first));
        replay.Advance(120, false);
        Assert.IsNull(replay.Journal());
        Assert.Throws<InvalidOperationException>(() => replay.Clear(NextPlan(20), journal.Build, 6));
        Assert.AreEqual(261, replay.Totals.BaseDue);
        Assert.IsTrue(replay.Kill(20, first));
        Save(replay.End(true, false));
        Restart();
        Assert.AreEqual(801, Owner.Shards);
        Assert.AreEqual(2, _saved.Value.Totals.WaveBossCredits);
        Assert.IsFalse(await _writer.Commit(journal));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void OfflineOrdinalAndReceipt(int first)
    {
        string mode = Environment.GetEnvironmentVariable("SOULVAIL_AR17_PASS");
        string path = mode is "write" or "read" ? Environment.GetEnvironmentVariable("AR17_DIR") :
            Path.Combine(_root, "restart");
        Directory.CreateDirectory(path);
        string FileFor(string tag, string file) => Path.Combine(path, $"pair-{first}-{tag}-{Path.GetFileName(file)}");
        void Keep(string tag)
        {
            foreach (string file in new[] { Profile, Run, Arena })
                File.Copy(file, FileFor(tag, file), true);
        }
        void Reload(string tag)
        {
            foreach (string file in new[] { Profile, Run, Arena })
                File.Copy(FileFor(tag, file), file, true);
            _campaignHash = Hash(FileFor(tag, Run));
            Restart();
            Assert.AreEqual(Hash(FileFor(tag, Arena)), Hash(Arena));
            Assert.AreEqual(_campaignHash, Hash(Run));
        }
        if (mode != "read")
        {
            ToPair();
            long priorKills = _saved.Value.Totals.Kills;
            var score = new ArenaScore(_saved.Value);
            score.Advance(2, false);
            score.Damage(8, 8, true);
            Assert.IsTrue(score.Kill(20, first));
            var journal = score.Journal().Value;
            _disk.PointToFail = Point.Journal;
            _disk.Interrupt = first == 1 ? Step.Partial : Step.Verified;
            Assert.AreEqual(first == 2, _writer.Commit(journal).Result);
            if (first == 1)
                Assert.IsTrue(_writer.Retry().Result);
            Keep("credit");
            Assert.AreEqual((1, priorKills, 190d, 261L), (journal.Totals.WaveBossCredits, journal.Totals.Kills,
                journal.Totals.Damage, journal.Totals.BaseDue));
            var terminal = new ArenaScore(journal).End(first == 1, first == 2);
            _disk.SaveArena(terminal).GetAwaiter().GetResult();
            Keep("terminal");
            Restart();
            Assert.AreEqual(761, Owner.Shards);
            Keep("paid");
            if (mode == "write")
                return;
        }
        Reload("credit");
        var credited = _saved.Value;
        for (int repeat = 0; repeat < 10; repeat++)
        {
            Restart();
            Assert.AreEqual(500, Owner.Shards);
            Assert.AreEqual(ArenaState.Active, _writer.State);
            Assert.AreEqual(Hash(FileFor("credit", Arena)), Hash(Arena));
            Assert.AreEqual(Hash(FileFor("credit", Profile)), Hash(Profile));
            Assert.IsTrue(credited.Matches(_saved.Value));
            var replay = new ArenaScore(_saved.Value);
            int next = repeat % 2 == 0 ? 3 - first : first;
            Assert.IsTrue(replay.Kill(20, next));
            Assert.IsNull(replay.Journal());
            Assert.AreEqual(261, replay.Totals.BaseDue);
            if (repeat == 9)
            {
                Assert.IsTrue(replay.Kill(20, 3 - next));
                Save(replay.End(true, false));
                Assert.AreEqual(801, Owner.Shards);
            }
        }
        foreach (var tag in new[] { "terminal", "paid" })
        {
            Reload(tag);
            for (int repeat = 0; repeat < 10; repeat++)
            {
                Assert.AreEqual(ArenaState.Paid, _writer.State);
                Assert.AreEqual((761, 261, 20), (Owner.Shards, Owner.Arena.Receipt.Value.BasePaid, Owner.Arena.HighestWave));
                Assert.AreEqual(Hash(FileFor("paid", Profile)), Hash(Profile));
                Assert.IsFalse(_writer.Commit(credited).Result);
                Restart();
            }
            var stamp = _saved.Value.Stamp;
            Assert.IsTrue(_writer.Retire(stamp).Result);
            Restart();
            Assert.AreEqual(ArenaState.Retired, _writer.State);
            Assert.IsFalse(_writer.Retire(stamp).Result);
        }
    }

    [TestCase(20, 20, 310, 5, 0, 140, 170)]
    [TestCase(25, 25, 410, 6, 0, 190, 220)]
    [TestCase(30, 30, 555, 8, 0, 240, 315)]
    public void TieAndDoubleAcrossBossRateChanges(int reached, int cleared, int due,
        int bosses, int credit, long clears, long bossPay)
    {
        var stamp = new ArenaStamp(Owner.Arena.Lineage, 1, Guid.NewGuid(), 2L + reached + cleared);
        var active = Owner.WithArena(new ArenaProgress(stamp.Lineage, true,
            new[] { new ArenaBest(Ranger, reached) }, stamp.AttemptId));
        var t = new ArenaTotals(reached, cleared, reached, 100, bosses, credit, 1000, 5000, clears, bossPay);
        var result = new ArenaSnapshot(stamp, Ranger, 17, ArenaPhase.Terminal, t, outcome: ArenaOutcome.Finish);
        var paid = ArenaSettlement.Reconcile(active, result, _catalog);
        Assert.That(paid.Arena.Bests, Is.EqualTo(active.Arena.Bests));
        Assert.That(paid.Shards, Is.EqualTo(active.Shards + due));
        Assert.That(ArenaSettlement.Reconcile(paid, result, _catalog), Is.EqualTo(paid));
        var bonus = ArenaSettlement.Bonus(paid, result, stamp, _catalog, ArenaBonus.Verified);
        Assert.That(bonus.Shards - active.Shards, Is.EqualTo(2 * due));
        Assert.AreEqual(0, paid.Arena.Receipt.Value.BonusPaid);
        Assert.AreEqual(due, paid.Arena.Receipt.Value.TotalPaid);
        Assert.AreEqual(due, bonus.Arena.Receipt.Value.BonusPaid);
        Assert.AreEqual(bonus.Shards - active.Shards, bonus.Arena.Receipt.Value.TotalPaid);
        Assert.That(ArenaSettlement.Bonus(bonus, result, stamp, _catalog, ArenaBonus.Verified), Is.EqualTo(bonus));
    }

    [Test]
    public void ProductionSourceNeverGrantsDoubling()
    {
        IArenaBonusSource source = new DisabledArenaBonus();
        var terminal = ToTerminal();
        Save(terminal);
        Assert.That(source.Offer(terminal.Stamp), Is.EqualTo(ArenaOffer.Unavailable));
        var answer = source.Request(terminal.Stamp, default).Result;
        Assert.AreEqual(terminal.Stamp, answer.Result);
        Assert.AreEqual(ArenaBonus.Unavailable, answer.Decision);
        Assert.IsFalse(_writer.Bonus(answer.Result, answer.Decision).Result);
        Paid(terminal);
    }

    [Test]
    public void ReceiptCanShowTwoFullPaymentsEvenIfSpentBetweenThem()
    {
        var receipt = new ArenaReceipt(Guid.NewGuid(), Ranger, 1, int.MaxValue, true);
        Assert.AreEqual(4294967294L, receipt.TotalPaid);
        Assert.AreEqual(10, ArenaRewards.MaxClearRate);
        Assert.AreEqual(50, ArenaRewards.MaxBossRate);
    }

    [Test]
    public void MaximumWaveHasWideAmountsAndCannotWrapWalletOrSequence()
    {
        const int reached = int.MaxValue;
        const int cleared = reached - 1;
        const int bosses = cleared / 5;
        var stamp = new ArenaStamp(Owner.Arena.Lineage, 1, Guid.NewGuid(), 2L + reached + cleared);
        var t = new ArenaTotals(reached, cleared, 0, cleared, bosses, 0, 1000, 5000,
            140 + (cleared - 20) * 10L, 175 + (bosses - 5) * 50L);
        var result = new ArenaSnapshot(stamp, Ranger, 17, ArenaPhase.Terminal, t, outcome: ArenaOutcome.Death);
        var active = Owner.WithArena(new ArenaProgress(stamp.Lineage, true, Owner.Arena.Bests, stamp.AttemptId));
        Assert.That(ArenaRewards.Valid(result), Is.True);
        Assert.Throws<OverflowException>(() => ArenaSettlement.Reconcile(active, result, _catalog));
        var max = new ArenaProgress(stamp.Lineage, true, Owner.Arena.Bests, settledSequence: long.MaxValue);
        Assert.Throws<OverflowException>(() => ArenaScore.Prepare(max, Guid.NewGuid(), Ranger, 10,
            ArenaDiskTests.Snapshot(1).Plan, ArenaDiskTests.Snapshot(1).Build));
    }

    [Test]
    public void ReplacedProfileCannotBeOverwritten()
    {
        var terminal = ToTerminal();
        var other = PlayerProfile.Default.WithUnlocked(new[] { Beastmaster })
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>()));
        _disk.SaveProfile(other).GetAwaiter().GetResult();
        var before = (Hash(Arena), Hash(Profile));
        Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That(_writer.Retry().Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(before));
        Restart();
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Blocked));
    }

    [Test]
    public void LostPaymentAndReadbackThenPurchasePreservesReceipt()
    {
        var terminal = ToTerminal();
        _disk.PointToFail = Point.Pay;
        _disk.After = true;
        _disk.LoseReadback = true;
        LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
        Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That(_profiles.Current.Shards, Is.EqualTo(500));
        Assert.That(Owner.Shards, Is.EqualTo(505));
        Assert.That(_profiles.Update(p => p.WithShards(p.Shards - 10).WithLocale("fr")).Result, Is.True);
        Assert.That(_writer.Retry().Result, Is.True);
        Restart();
        Assert.That(Owner.Shards, Is.EqualTo(495));
        Assert.That(Owner.Locale, Is.EqualTo("fr"));
        Assert.That(Owner.Arena.Receipt.Value.AttemptId, Is.EqualTo(terminal.Stamp.AttemptId));
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Paid));
    }

    [Test]
    public void NewerSlotBlocksOldResultOperations()
    {
        var terminal = ToTerminal();
        Save(terminal);
        _disk.ClearArena(terminal.Stamp).GetAwaiter().GetResult();
        var next = Prepare(709);
        _disk.SaveArena(next).GetAwaiter().GetResult();
        var hashes = (Hash(Arena), Hash(Profile));
        Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        Assert.That(_writer.Retire(terminal.Stamp).Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Restart();
        Assert.That(Owner.Arena.ActiveAttempt, Is.EqualTo(next.Stamp.AttemptId));
    }

    [Test]
    public async Task DelayedBonusAndRetirementNeverRaceRetry()
    {
        var terminal = ToTerminal();
        Save(terminal);
        _disk.Delay = Point.Bonus;
        var payment = _writer.Bonus(terminal.Stamp, ArenaBonus.Verified);
        Assert.That(payment.IsCompleted, Is.False);
        Assert.That(_profiles.Current.Shards, Is.EqualTo(505));
        Assert.That(_profiles.Current.Arena.Receipt.Value.BonusClaimed, Is.False);
        Assert.That(await _writer.Bonus(terminal.Stamp, ArenaBonus.Verified), Is.False);
        Assert.That(await _writer.Retire(terminal.Stamp), Is.False);
        _disk.Release.SetResult(true);
        Assert.That(await payment, Is.True);
        Restart();
        Paid(terminal, true);
        _disk.Delay = Point.Retire;
        var clear = _writer.Retire(terminal.Stamp);
        Assert.That(clear.IsCompleted, Is.False);
        var next = Prepare(709);
        Assert.That(await _writer.Commit(next), Is.False);
        Assert.That(await _writer.Retire(terminal.Stamp), Is.False);
        _disk.Release.SetResult(true);
        Assert.That(await clear, Is.True);
        Save(next);
        Assert.That(await _writer.Retire(terminal.Stamp), Is.False);
        Assert.That(Owner.Arena.ActiveAttempt, Is.EqualTo(next.Stamp.AttemptId));
    }

#if UNITY_EDITOR_WIN
    [Test]
    public void LockedProfileRetainsBaseUntilBonusReplacementSucceeds()
    {
        var terminal = ToTerminal();
        Save(terminal);
        var hashes = (Hash(Arena), Hash(Profile));
        LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
        using (File.Open(Profile, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.That(_writer.Bonus(terminal.Stamp, ArenaBonus.Verified).Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Assert.That(_profiles.Current.Shards, Is.EqualTo(505));
        Assert.That(_profiles.Current.Arena.Receipt.Value.BonusClaimed, Is.False);
        Assert.That(_writer.Retry().Result, Is.True, _writer.LastError?.ToString());
        Restart();
        Paid(terminal, true);
    }

    [Test]
    public void LockedPrimaryKeepsTerminalIntentUntilExactRetry()
    {
        var terminal = ToTerminal();
        var hashes = (Hash(Arena), Hash(Profile));
        using (File.Open(Arena, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.That(_writer.Commit(terminal).Result, Is.False);
        Assert.That((Hash(Arena), Hash(Profile)), Is.EqualTo(hashes));
        Assert.That(_writer.State, Is.EqualTo(ArenaState.Blocked));
        Assert.That(_writer.Retry().Result, Is.True, _writer.LastError?.ToString());
        Paid(terminal);
    }
#endif

    private sealed class Loader : SceneLoader
    {
        public override string Active => Menu;
    }

    private sealed class FaultStore : IArenaBoundaryStore
    {
        private readonly ISaveStore _inner;
        public FaultStore(ISaveStore inner) => _inner = inner;
        public Point PointToFail;
        public Step? Interrupt;
        public Action AtFault;
        public bool After;
        public bool Fired;
        public Point Delay;
        public readonly TaskCompletionSource<bool> Release = new();

        private async Task Write(Point point, Func<Task> replace)
        {
            if (point == Delay)
                await Release.Task;
            if (point != PointToFail || Fired)
            {
                await replace();
                return;
            }
            if (Interrupt is Step step)
            {
                var store = (LocalJsonSaveStore)_inner;
                store.ObserveWrite = (file, at) =>
                {
                    if (at != step)
                        return;
                    Fired = true;
                    if (at is not (Step.Partial or Step.Flushed))
                        AtFault?.Invoke();
                    TestContext.WriteLine($"AR19 {point} {file} {at}");
                    if (at == Step.Create)
                        throw new UnauthorizedAccessException("simulated denied create");
                    throw new IOException(at == Step.Partial ? "simulated disk full" : "interrupted " + at);
                };
                try
                {
                    await replace();
                }
                finally
                {
                    store.ObserveWrite = null;
                }
                return;
            }
            Fired = true;
            if (After)
                await replace();
            throw new IOException("Injected " + point);
        }

        public bool LoseReadback;
        public Task<SaveRead<PlayerProfile>> LoadProfile()
        {
            if (!Fired || !LoseReadback)
                return _inner.LoadProfile();
            LoseReadback = false;
            return Task.FromResult(SaveRead<PlayerProfile>.Failed(SaveStatus.Unavailable, "readback"));
        }
        public Task<SaveRead<RunSnapshot>> LoadRun() => _inner.LoadRun();
        public Task<SaveRead<ArenaSnapshot>> LoadArena() => _inner.LoadArena();
        public Task SaveProfile(PlayerProfile p) => Write(p.Arena.Receipt is ArenaReceipt r
            ? r.BonusClaimed ? Point.Bonus : Point.Pay : Point.Bind, () => _inner.SaveProfile(p));
        public Task SaveArena(ArenaSnapshot s) => SaveBoundary(s, null, null);
        public Task SaveBoundary(ArenaSnapshot s, ArenaSnapshot? expected, ArenaProgress owner) => Write(s.Phase switch
        {
            ArenaPhase.Prepared => Point.Prepare,
            ArenaPhase.Terminal => Point.Terminal,
            ArenaPhase.Rest => Point.Rest,
            _ => s.Totals.WaveBossCredits > 0 ? Point.Journal : s.Totals.Reached == 1 ? Point.Open : Point.Next
        }, () => ((IArenaBoundaryStore)_inner).SaveBoundary(s, expected, owner));
        public Task ClearArena(ArenaStamp expected) => Write(Point.Retire, () => _inner.ClearArena(expected));
        public Task SaveRun(RunSnapshot run) => throw new AssertionException("Unexpected Campaign write");
        public Task ClearRun() => throw new AssertionException("Unexpected Campaign retirement");
    }
}
