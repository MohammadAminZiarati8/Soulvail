using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Soulvail.Tests.Game.Adapters;

/// <summary>
/// The one holder of the live profile, and the only thing in the app that writes one (M3-09c rules
/// 3, 4 and 5).
/// </summary>
/// <remarks>
/// <para>
/// <b>What these rows are about is the copy-through</b> — that a write moves the field it was given
/// and carries every other one with it — and the shape that stops a second writer from existing.
/// The field a second writer used to erase is pinned from the other side, in
/// <c>HapticsSettingsTests.Haptics_ToggleKeepsTheHintFlag</c>, because that is the writer it
/// happened to.
/// </para>
/// <para>
/// <c>InMemorySaveStore</c> behind a <see cref="CountingStore"/>: the fake answers and counts
/// writes, and the wrapper adds the one thing it does not count — reads — because
/// <see cref="Store_StartsAtDefault"/> is a claim about the disk not being touched at all.
/// </para>
/// </remarks>
[TestFixture]
public sealed class ProfileStoreTests
{
    private InMemorySaveStore _inner;
    private CountingStore _store;
    private ProfileStore _profiles;

    [SetUp]
    public void CreateStore()
    {
        _inner = new InMemorySaveStore();
        _store = new CountingStore(_inner);
        _profiles = new ProfileStore(_store);
        _profiles.Adopt(PlayerProfile.Default);
    }

    [Test]
    public void Construct_NullStore_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ProfileStore(null));
    }

    [Test]
    public void Store_StartsAtDefault()
    {
        var waiting = new ProfileStore(_store);
        Assert.That(waiting.IsReady, Is.False);
        PlayerProfile current = waiting.Current;

        // GD §16.3's answers rather than version 0's invalid ones, so a reader that arrives before
        // BootFlow's continuation gets something true rather than something unwritten.
        Assert.That(current.Version, Is.EqualTo(PlayerProfile.CurrentVersion));
        Assert.That(current.HapticsEnabled, Is.True);
        Assert.That(current.SeenFirstActiveHint, Is.False);
        Assert.That(current.Shards, Is.Zero, "a player who has never died has never been paid.");

        // **And it asked the disk for nothing.** A store that loaded at construction would have to
        // block on I/O or return before the value it promised had arrived — BootFlow owns the one
        // read, and hands the result over through Adopt.
        Assert.That(_store.ProfileReadCount, Is.EqualTo(0));
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(0));
    }

    [Test]
    public void Store_AdoptDoesNotWrite()
    {
        var loaded = new PlayerProfile(
            PlayerProfile.CurrentVersion, hapticsEnabled: false, seenFirstActiveHint: true, shards: 0, Array.Empty<ContentId>(), Array.Empty<ContentId>(), locale: "", Array.Empty<ContentId>(), Array.Empty<ModeBest>(), default, default, ArenaProgress.Empty);

        _profiles.Adopt(loaded);

        Assert.That(_profiles.Current.HapticsEnabled, Is.False);
        Assert.That(_profiles.Current.SeenFirstActiveHint, Is.True);

        // Rule 4: a load that immediately re-saves is a load that can corrupt what it just read, and
        // on a fresh install — where BootFlow substitutes PlayerProfile.Default for a file that does
        // not exist — it would put a profile on disk for a player who has changed nothing.
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(0));
    }

    [Test]
    public void Store_SaveWritesAndUpdates()
    {
        var profile = new PlayerProfile(
            PlayerProfile.CurrentVersion, hapticsEnabled: false, seenFirstActiveHint: true, shards: 0, Array.Empty<ContentId>(), Array.Empty<ContentId>(), locale: "", Array.Empty<ContentId>(), Array.Empty<ModeBest>(), default, default, ArenaProgress.Empty);

        _profiles.Update(_ => profile);

        Assert.That(_store.ProfileWriteCount, Is.EqualTo(1), "one call, not one per field.");

        // The live profile and the disk agree, which is the whole promise of there being one holder.
        Assert.That(_profiles.Current.HapticsEnabled, Is.False);
        Assert.That(_profiles.Current.SeenFirstActiveHint, Is.True);

        PlayerProfile written = _inner.LoadProfile().GetAwaiter().GetResult().Value;

        Assert.That(written.HapticsEnabled, Is.False);
        Assert.That(written.SeenFirstActiveHint, Is.True);
        Assert.That(written.Version, Is.EqualTo(PlayerProfile.CurrentVersion));
    }

    [Test]
    public void Store_CopiesThroughOneFieldAtATime()
    {
        _profiles.Adopt(new PlayerProfile(
            PlayerProfile.CurrentVersion, hapticsEnabled: true, seenFirstActiveHint: false,
            shards: 0, Array.Empty<ContentId>(), Array.Empty<ContentId>(), locale: "", Array.Empty<ContentId>(), Array.Empty<ModeBest>(), default, default, ArenaProgress.Empty));

        _profiles.Update(current => current.WithSeenFirstActiveHint(true));
        _profiles.Update(current => current.WithHaptics(false));

        // **Three features as of M4-05b**, and the third is the one that would have proved the rule
        // expensive: `ShardWriter` knows nothing about haptics or the hint, and a write that reset
        // either would do it on the frame the player died.
        _profiles.Update(current => current.WithShards(220));

        // Three writes, and none erased another's field. This is the shape the whole task is for:
        // `Current` is read, one field is moved, and the result is handed back.
        PlayerProfile written = _inner.LoadProfile().GetAwaiter().GetResult().Value;

        Assert.That(written.SeenFirstActiveHint, Is.True);
        Assert.That(written.HapticsEnabled, Is.False);
        Assert.That(written.Shards, Is.EqualTo(220));
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(3));
    }

    [Test]
    public void Store_SaveFailureIsLoggedNotThrown()
    {
        _inner.FailNextWrite();

        LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));

        var profile = new PlayerProfile(
            PlayerProfile.CurrentVersion, hapticsEnabled: true, seenFirstActiveHint: true, shards: 0, Array.Empty<ContentId>(), Array.Empty<ContentId>(), locale: "", Array.Empty<ContentId>(), Array.Empty<ModeBest>(), default, default, ArenaProgress.Empty);

        // Rule 5: a profile write that fails must not take down a run, and the smallest possible
        // consequence in the project is a hint shown twice because a disk was full.
        Assert.DoesNotThrow(() => _profiles.Update(_ => profile));

        // And `Current` stays moved. The hint the player has already seen has already been seen; a
        // store that rolled back to match the disk would disagree with them about what happened in
        // front of them.
        Assert.That(_profiles.Current.SeenFirstActiveHint, Is.True);
    }

    // ---- M6-09a: buying a class --------------------------------------------------------------------

    /// <summary>M6-09b's name for M6-09a's row: one save, and both fields moved in it.</summary>
    [Test]
    public void Store_UnlockSpendsAndOwnsInOneWrite()
    {
        _profiles.Adopt(PlayerProfile.Default.WithShards(4000).WithHaptics(false));

        _profiles.Unlock(Emberwright, ShippedCatalog());

        // GD §14.2's 3 500 off the balance and the class on the list, in one write: a purchase in
        // two saves would leave a crash between them charging for nothing.
        Assert.That(_profiles.Current.Shards, Is.EqualTo(500));
        Assert.That(_profiles.Current.UnlockedCharacterIds, Is.EqualTo(new[] { Emberwright }));
        Assert.That(_profiles.Current.HapticsEnabled, Is.False, "and nothing else moved.");
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(1));
    }

    [Test]
    public void Store_UnlockRefusesWhatCanBuyRefuses()
    {
        ContentCatalog catalog = ShippedCatalog();

        _profiles.Adopt(PlayerProfile.Default.WithShards(3499));

        // Short by one, the starter, and — after a purchase — the same class twice.
        Assert.Throws<InvalidOperationException>(() => _profiles.Unlock(Emberwright, catalog));
        Assert.Throws<InvalidOperationException>(() => _profiles.Unlock(new ContentId("character.oathbound"), catalog));

        _profiles.Adopt(PlayerProfile.Default.WithShards(9000));
        _profiles.Unlock(Emberwright, catalog);

        Assert.Throws<InvalidOperationException>(() => _profiles.Unlock(Emberwright, catalog));
        Assert.That(_profiles.Current.Shards, Is.EqualTo(5500), "a refused purchase charges nothing.");
        Assert.Throws<ArgumentNullException>(() => _profiles.Unlock(Emberwright, null));
    }

    // ---- M6-09b: the purchase the class-select screen makes ------------------------------------------

    [Test]
    public void Store_UnlockRefusesWhatCannotBeBought()
    {
        _profiles.Update(_ => PlayerProfile.Default.WithShards(3_499));

        Assert.Throws<InvalidOperationException>(() => _profiles.Unlock(Emberwright, ShippedCatalog()));

        // The disk, not only Current: a refusal wrote nothing, so the file still reads 3 499.
        PlayerProfile written = _inner.LoadProfile().GetAwaiter().GetResult().Value;

        Assert.That(written.Shards, Is.EqualTo(3_499));
        Assert.That(written.UnlockedCharacterIds, Is.Empty);
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(1), "the refusal wrote.");
    }

    [Test]
    public void Store_UnlockRefusesWhatIsOwned()
    {
        _profiles.Adopt(PlayerProfile.Default.WithShards(9_000).WithUnlocked(new[] { Emberwright }));

        Assert.Throws<InvalidOperationException>(() => _profiles.Unlock(Emberwright, ShippedCatalog()));

        Assert.That(_profiles.Current.Shards, Is.EqualTo(9_000), "an owned class was charged for twice.");
        Assert.That(_store.ProfileWriteCount, Is.Zero);
    }

    [Test]
    public void Store_UnlockTouchesNothingElse()
    {
        var met = new[] { new ContentId("enemy.husk"), new ContentId("enemy.spitter") };

        _profiles.Adopt(new PlayerProfile(
            PlayerProfile.CurrentVersion, hapticsEnabled: false, seenFirstActiveHint: true,
            shards: 4_000, new[] { new ContentId("character.gravecaller") }, met, locale: "en", Array.Empty<ContentId>(), Array.Empty<ModeBest>(), default, default, ArenaProgress.Empty));

        _profiles.Unlock(Emberwright, ShippedCatalog());

        PlayerProfile after = _profiles.Current;

        Assert.That(after.HapticsEnabled, Is.False);
        Assert.That(after.SeenFirstActiveHint, Is.True);
        Assert.That(after.MetArchetypeIds, Is.EqualTo(met));
        Assert.That(after.Locale, Is.EqualTo("en"));

        // Appended, not replaced: the Gravecaller a v3 profile kept is still owned.
        Assert.That(
            after.UnlockedCharacterIds,
            Is.EqualTo(new[] { new ContentId("character.gravecaller"), Emberwright }));
    }

    [Test]
    public async Task ArenaAccessAwaitsAcknowledgementAndSurvivesRetryAndPurchase()
    {
        _profiles.Adopt(PlayerProfile.Default.WithShards(4000));
        Guid lineage = _profiles.Current.Arena.Lineage;
        _inner.FailNextWrite();
        LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
        Assert.That(await _profiles.Update(p => p.WithArena(p.Arena.Unlock())), Is.False);
        Assert.That(_profiles.Current.Arena.Unlocked, Is.True);
        Assert.That(_profiles.ArenaUnlocked, Is.False);
        Assert.That(await _profiles.Retry(), Is.True);
        Assert.That(await _profiles.Retry(), Is.True);
        Assert.That(_profiles.ArenaUnlocked, Is.True);
        Assert.That(await _profiles.Unlock(Emberwright, ShippedCatalog()), Is.True);
        var persisted = (await _inner.LoadProfile()).Value;
        Assert.That(persisted.Arena.Lineage, Is.EqualTo(lineage));
        Assert.That(persisted.Arena.Unlocked, Is.True);
        Assert.That(persisted.Shards, Is.EqualTo(500));
        Assert.That(persisted.UnlockedCharacterIds, Does.Contain(Emberwright));
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(3));
    }

    [Test]
    public async Task LaterMutationAfterFailureCommitsBothWithoutReplaying()
    {
        _inner.FailNextWrite();
        LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
        Assert.That(await _profiles.Update(p => p.WithShards(p.Shards + 19)), Is.False);
        Assert.That(_profiles.Persisted.Value.Shards, Is.Zero);
        Assert.That(await _profiles.Update(p => p.WithLocale("fr")), Is.True);
        Assert.That(_profiles.Persisted.Value.Shards, Is.EqualTo(19));
        Assert.That((await _inner.LoadProfile()).Value.Locale, Is.EqualTo("fr"));
        Assert.That(_profiles.LastError, Is.Null);
        Assert.That(_store.ProfileWriteCount, Is.EqualTo(2));
    }

    [Test]
    public void NoMutationBeforeInitialization()
    {
        var waiting = new ProfileStore(_store);
        Assert.That(waiting.IsReady, Is.False);
        Assert.Throws<InvalidOperationException>(() => waiting.Pick(Emberwright, default));
        Assert.Throws<InvalidOperationException>(() => waiting.Update(p => p.WithShards(1)));
        Assert.That(waiting.Persisted, Is.Null);
        Assert.That(_store.ProfileWriteCount, Is.Zero);
    }

    [Test]
    public async Task SelectionSettingsAndHintAwaitEachEarlierWrite()
    {
        var disk = new ControlledStore();
        var profile = new ProfileStore(disk);
        profile.Adopt(PlayerProfile.Default.WithLocale("fr").WithShards(73));
        var mode = new ContentId("mode.jungle");
        Task<bool> first = profile.Pick(Emberwright, mode);
        HapticsSettings.FromStore(profile).Enabled = false;
        Task<bool> second = profile.LastWrite;
        Task<bool> third = profile.Update(p => p.WithSeenFirstActiveHint(true));

        Assert.That(disk.Requests, Has.Count.EqualTo(1));
        Assert.That(profile.Current.SeenFirstActiveHint, Is.True);
        Assert.That(profile.Persisted.Value.SelectedCharacterId, Is.EqualTo(default(ContentId)));
        Assert.That(profile.IsDirty, Is.True);
        Assert.That(profile.Retry(), Is.SameAs(third));
        Assert.Throws<InvalidOperationException>(() => profile.Adopt(PlayerProfile.Default));
        Assert.That(disk.Finish(1), Is.False, "Cannot complete an unissued write out of order.");
        Assert.That(disk.Finish(0), Is.True);
        Assert.That(await first, Is.True);
        await disk.Started(1);
        Assert.That(profile.Persisted.Value.HapticsEnabled, Is.True);
        Assert.That(disk.Finish(0), Is.False);
        Assert.That(disk.Finish(1), Is.True);
        Assert.That(await second, Is.True);
        await disk.Started(2);
        Assert.That(profile.Persisted.Value.SeenFirstActiveHint, Is.False);
        Assert.That(disk.Finish(2), Is.True);
        Assert.That(await third, Is.True);
        Assert.That(disk.Durable, Is.EqualTo(profile.Current));
        Assert.That(disk.Durable.SelectedCharacterId, Is.EqualTo(Emberwright));
        Assert.That(disk.Durable.SelectedModeId, Is.EqualTo(mode));
        Assert.That(disk.Durable.HapticsEnabled, Is.False);
        Assert.That(disk.Durable.SeenFirstActiveHint, Is.True);
        Assert.That(disk.Durable.Locale, Is.EqualTo("fr"));
        Assert.That(disk.Durable.Shards, Is.EqualTo(73));
        Assert.That(profile.IsDirty, Is.False);
    }

    [TestCase(0)]
    [TestCase(1)]
    public async Task FailedWriteCannotBlockLaterChanges(int failed)
    {
        var disk = new ControlledStore();
        var profile = new ProfileStore(disk);
        profile.Adopt(PlayerProfile.Default);
        var receipts = new Task<bool>[3];
        for (int i = 0; i < receipts.Length; i++)
            receipts[i] = profile.Update(p => p.WithShards(p.Shards + 10));

        for (int i = 0; i < receipts.Length; i++)
        {
            await disk.Started(i);
            if (i == failed)
                disk.Fail(i);
            else
                Assert.That(disk.Finish(i), Is.True);

            Assert.That(await receipts[i], Is.EqualTo(i != failed));
            Assert.That(profile.Current.Shards, Is.EqualTo(30));
            Assert.That(profile.Persisted.Value.Shards, Is.EqualTo((i == failed ? i : i + 1) * 10));
        }

        Assert.That(disk.Durable.Shards, Is.EqualTo(30));
        Assert.That(profile.LastError, Is.Null);
        Assert.That(profile.IsDirty, Is.False);
    }

    [Test]
    public async Task PurchaseAndSceneAwardsSurviveDisposalFailuresAndRepeatedRetry()
    {
        var disk = new ControlledStore();
        var profile = new ProfileStore(disk);
        profile.Adopt(PlayerProfile.Default.WithShards(4000));
        ContentCatalog catalog = ShippedCatalog();
        var mode = new ContentId("mode.jungle");
        var enemy = new ContentId("enemy.frog");
        var purchase = profile.Unlock(Emberwright, catalog);
        Assert.Throws<InvalidOperationException>(() => profile.Unlock(Emberwright, catalog));

        for (int scene = 0; scene < 2; scene++)
        {
            using var hub = new DomainEventHub();
            using var shards = new ShardWriter(profile, hub, catalog);
            using var places = new PlaceWriter(profile, hub);
            hub.Publish(new ShardsAwarded(100, 31, 6, new[] { enemy }, mode));
            hub.Publish(new ModeFinished(mode, 30));
            hub.Publish(new RunEnded(10f));
        }

        Task<bool> last = profile.LastWrite;
        Assert.That(profile.Current.Shards, Is.EqualTo(700));
        Assert.That(disk.Requests.Count, Is.EqualTo(1));
        for (int i = 0; i < 5; i++)
        {
            await disk.Started(i);
            disk.Fail(i);
        }

        Assert.That(await purchase, Is.False);
        Assert.That(await last, Is.False);
        Assert.That(profile.LastError, Is.TypeOf<IOException>());
        Assert.That(profile.Persisted.Value.Shards, Is.EqualTo(4000));
        Assert.That(profile.IsDirty, Is.True);
        Task<bool> retry = profile.Retry();
        Assert.That(profile.Retry(), Is.SameAs(retry));
        Assert.That(disk.Finish(5), Is.True);
        Assert.That(await retry, Is.True);
        Assert.That(await profile.Retry(), Is.True);
        Assert.That(disk.Requests.Count, Is.EqualTo(6));
        Assert.That(disk.Durable, Is.EqualTo(profile.Current));
        Assert.That(profile.Persisted, Is.EqualTo(profile.Current));
        Assert.That(disk.Durable.Shards, Is.EqualTo(700));
        Assert.That(disk.Durable.UnlockedCharacterIds, Is.EqualTo(new[] { Emberwright }));
        Assert.That(disk.Durable.MetArchetypeIds, Is.EqualTo(new[] { enemy }));
        Assert.That(disk.Durable.FinishedModeIds, Is.EqualTo(new[] { mode }));
        Assert.That(disk.Durable.BestStage(mode), Is.EqualTo(31));
        Assert.That(profile.LastError, Is.Null);
    }

    private sealed class ControlledStore : ISaveStore
    {
        private readonly List<TaskCompletionSource<bool>> _writes = new();
        private TaskCompletionSource<bool> _started = new();

        public List<PlayerProfile> Requests { get; } = new();
        public PlayerProfile Durable { get; private set; }

        public Task Started(int index) => Requests.Count > index ? Task.CompletedTask : _started.Task;

        public bool Finish(int index)
        {
            if (index >= Requests.Count || _writes[index].Task.IsCompleted)
                return false;

            Durable = Requests[index];
            return _writes[index].TrySetResult(true);
        }

        public void Fail(int index)
        {
            LogAssert.Expect(LogType.Error, new Regex("Could not save the player profile"));
            _writes[index].SetException(new IOException("Simulated storage failure"));
        }

        public Task SaveProfile(PlayerProfile profile)
        {
            var write = new TaskCompletionSource<bool>();
            Requests.Add(profile);
            _writes.Add(write);
            var started = _started;
            _started = new TaskCompletionSource<bool>();
            started.SetResult(true);
            return write.Task;
        }

        public Task<SaveRead<PlayerProfile>> LoadProfile() => throw new NotSupportedException();
        public Task<SaveRead<RunSnapshot>> LoadRun() => throw new NotSupportedException();
        public Task SaveRun(RunSnapshot run) => throw new NotSupportedException();
        public Task<SaveRead<ArenaSnapshot>> LoadArena() => Task.FromResult(SaveRead<ArenaSnapshot>.Missing);
        public Task SaveArena(ArenaSnapshot snapshot) => throw new System.NotSupportedException();
        public Task ClearArena(ArenaStamp expected) => throw new System.NotSupportedException();

        public Task ClearRun() => throw new NotSupportedException();
    }

    private static readonly ContentId Emberwright = new ContentId("character.emberwright");

    /// <summary>The three shipped classes, converted as boot converts them.</summary>
    private static ContentCatalog ShippedCatalog()
    {
        string[] classes = { "Oathbound", "Gravecaller", "Emberwright" };
        var characters = new CharacterSpec[classes.Length];

        for (int i = 0; i < classes.Length; i++)
        {
            characters[i] = AssetDatabase
                .LoadAssetAtPath<CharacterDefinition>($"Assets/_Project/Data/Characters/{classes[i]}.asset")
                .ToSpec();
        }

        return new ContentCatalog(characters);
    }

    /// <summary>An <see cref="ISaveStore"/> that counts the profile calls its inner one does not.</summary>
    private sealed class CountingStore : ISaveStore
    {
        private readonly InMemorySaveStore _inner;

        public CountingStore(InMemorySaveStore inner)
        {
            _inner = inner;
        }

        public int ProfileReadCount { get; private set; }

        public int ProfileWriteCount => _inner.ProfileWriteCount;

        public Task<SaveRead<PlayerProfile>> LoadProfile()
        {
            ProfileReadCount++;
            return _inner.LoadProfile();
        }

        public Task SaveProfile(PlayerProfile profile) => _inner.SaveProfile(profile);

        public Task<SaveRead<RunSnapshot>> LoadRun() => _inner.LoadRun();

        public Task SaveRun(RunSnapshot run) => _inner.SaveRun(run);

        public Task<SaveRead<ArenaSnapshot>> LoadArena() => _inner.LoadArena();
        public Task SaveArena(ArenaSnapshot snapshot) => _inner.SaveArena(snapshot);
        public Task ClearArena(ArenaStamp expected) => _inner.ClearArena(expected);

        public Task ClearRun() => _inner.ClearRun();
    }
}
