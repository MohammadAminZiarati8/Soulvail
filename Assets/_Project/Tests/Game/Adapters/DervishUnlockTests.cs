using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using Vector3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Adapters;

[TestFixture]
public sealed class DervishUnlockTests
{
    private const int FinalStage = 30;
    private const int Capacity = 32;

    internal static readonly ContentId Dervish = new("character.dervish");
    internal static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId BuriedKing = new("boss.buried_king");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Oathbound = new("character.oathbound");
    private static readonly ContentId BossBody = new("enemy.test_boss");
    private static readonly ContentId Executioner = new("enemy.executioner");

    [Test]
    public void AuthoredDeedOnlyUnlock_RefusesPurchaseAtAnyBalance()
    {
        ContentCatalog catalog = TestCatalog();
        UnlockSpec unlock = catalog.Character(Dervish).Unlock;
        var profiles = new ProfileStore(new InMemorySaveStore());
        profiles.Adopt(PlayerProfile.Default.WithShards(int.MaxValue));

        Assert.That(unlock.ShardPrice, Is.Zero);
        Assert.That(unlock.DeedBossId, Is.EqualTo(BuriedKing));
        Assert.That(unlock.DeedFinalModeId, Is.EqualTo(Sunscar));
        Assert.That(ClassUnlocks.IsUnlocked(Dervish, profiles.Current, catalog), Is.False);
        Assert.That(ClassUnlocks.CanBuy(Dervish, profiles.Current, catalog), Is.False);
        Assert.Throws<InvalidOperationException>(() => profiles.Unlock(Dervish, catalog));
        Assert.That(profiles.Current.Shards, Is.EqualTo(int.MaxValue));
        Assert.That(profiles.Current.UnlockedCharacterIds, Is.Empty);

        profiles.Adopt(PlayerProfile.Default.WithShards(5000));
        profiles.Unlock(Beastmaster, catalog);
        Assert.That(profiles.Current.Shards, Is.Zero);
        Assert.That(profiles.Current.UnlockedCharacterIds, Is.EqualTo(new[] { Beastmaster }));
    }

    [TestCase("mode.sunscar", "boss.buried_king", FinalStage, false, 31, true)]
    [TestCase("mode.sunscar", "boss.warden", FinalStage, false, 31, false)]
    [TestCase("mode.jungle", "boss.buried_king", FinalStage, false, 31, false)]
    [TestCase("mode.sunscar", "boss.buried_king", FinalStage, true, 30, false)]
    public void FinalStagePayout_RequiresClearingTheNamedCampaignAndFinalBoss(
        string modeId, string bossId, int bossStage, bool dies, int expectedDepth, bool earnsDervish)
    {
        ContentCatalog catalog = RunCatalog(new ContentId(modeId), new ContentId(bossId), bossStage);
        var events = new RecordingEvents();
        RunSession session = StartRun(catalog, events, dies);
        var snapshot = new WorldSnapshot(Capacity)
        {
            Dt = 1f / 60f,
            SpawnPoints = new[] { new Vector3(0f, 0f, 10f) },
        };
        var hits = new int[1];

        for (int i = 0; i < 600 && session.IsRunning; i++)
        {
            if (!dies && events.Count<EnemySpawned>() == 1 && events.Count<EnemyDied>() == 0)
            {
                EnemySpawned enemy = events.Single<EnemySpawned>();
                snapshot.PlayerPosition = enemy.Position - Vector3.UnitZ;
                hits[0] = enemy.Id;
                session.Tick(snapshot);
                session.ReportConeHits(hits);
            }
            else
            {
                session.Tick(snapshot);
            }
        }

        Assert.That(events.Count<ModeFinished>(), Is.EqualTo(dies ? 0 : 1));
        ShardsAwarded payout = events.Single<ShardsAwarded>();
        Assert.That(payout.DeepestStage, Is.EqualTo(expectedDepth));
        var earned = new ContentId[catalog.Characters.Count];
        int count = ClassUnlocks.Earned(payout.DeepestStage, catalog.Mode(payout.ModeId), PlayerProfile.Default, catalog, earned);
        Assert.That(earned.AsSpan(0, count).ToArray(),
            Is.EqualTo(earnsDervish ? new[] { Dervish } : Array.Empty<ContentId>()));
    }

    [Test]
    public void SameBossEarlierInSunscar_DoesNotProveTheFinalBossDeed()
    {
        ContentCatalog catalog = RunCatalog(Sunscar, BuriedKing, FinalStage - 1);
        var earned = new ContentId[catalog.Characters.Count];

        Assert.That(ClassUnlocks.Earned(31, catalog.Mode(Sunscar), PlayerProfile.Default, catalog, earned), Is.Zero);
        Assert.That(ClassUnlocks.IsUnlocked(Dervish, PlayerProfile.Default.WithFinished(Sunscar), catalog), Is.False);
    }

    [Test]
    public void QuitAtFinalStage_HasNoPayoutOrCompletion()
    {
        var events = new RecordingEvents();
        RunSession session = StartRun(RunCatalog(Sunscar, BuriedKing, FinalStage), events, dies: false);
        session.End();

        Assert.That(events.Count<RunEnded>(), Is.EqualTo(1));
        Assert.That(events.Count<ShardsAwarded>(), Is.Zero);
        Assert.That(events.Count<ModeFinished>(), Is.Zero);
    }

    [Test]
    public void Ownership_RecognizesCompletionAndExplicitIds()
    {
        ContentCatalog catalog = TestCatalog();
        PlayerProfile atDepth = PlayerProfile.Default.WithBestStage(Sunscar, 31);

        Assert.That(ClassUnlocks.IsUnlocked(Dervish, atDepth, catalog), Is.False);
        Assert.That(ClassUnlocks.IsUnlocked(Dervish, atDepth.WithFinished(new ContentId("mode.jungle")), catalog), Is.False);
        Assert.That(ClassUnlocks.IsUnlocked(Dervish, PlayerProfile.Default.WithFinished(Sunscar), catalog), Is.True);
        Assert.That(ClassUnlocks.IsUnlocked(Dervish, PlayerProfile.Default.WithUnlocked(new[] { Dervish }), catalog), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(bool priorCompletion)
    {
        string directory = Path.Combine(Path.GetTempPath(), "soulvail-dervish-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            // Version 5 data written before Dervish existed.
            File.WriteAllText(Path.Combine(directory, "profile.json"),
                "{\"version\":5,\"shards\":42,\"hapticsEnabled\":false,\"seenFirstActiveHint\":true," +
                "\"locale\":\"en\",\"selectedCharacterId\":\"character.beastmaster\",\"selectedModeId\":\"mode.sunscar\"," +
                "\"unlockedCharacterIds\":[\"character.beastmaster\"],\"metArchetypeIds\":[\"enemy.husk\"]," +
                "\"bestStageModeIds\":[\"mode.sunscar\"],\"bestStages\":[30],\"finishedModeIds\":" +
                (priorCompletion ? "[\"mode.sunscar\"]}" : "[]}"));
            var saves = new LocalJsonSaveStore(directory);
            var profiles = new ProfileStore(saves);
            profiles.Adopt((await saves.LoadProfile()).Value);
            ContentCatalog catalog = TestCatalog();
            using var hub = new DomainEventHub();
            using var shards = new ShardWriter(profiles, hub, catalog);
            using var places = new PlaceWriter(profiles, hub);

            Assert.That(ClassUnlocks.IsUnlocked(Dervish, profiles.Current, catalog), Is.EqualTo(priorCompletion));

            hub.Publish(new ShardsAwarded(100, 31, 1, null, Sunscar));
            hub.Publish(new ModeFinished(Sunscar, FinalStage));
            hub.Publish(new RunEnded(10f));

            PlayerProfile reloaded = (await new LocalJsonSaveStore(directory).LoadProfile()).Value;
            Assert.That(reloaded.Version, Is.EqualTo(5));
            Assert.That(reloaded.Shards, Is.EqualTo(142));
            Assert.That(reloaded.HapticsEnabled, Is.False);
            Assert.That(reloaded.SeenFirstActiveHint, Is.True);
            Assert.That(reloaded.Locale, Is.EqualTo("en"));
            Assert.That(reloaded.SelectedCharacterId, Is.EqualTo(Beastmaster));
            Assert.That(reloaded.SelectedModeId, Is.EqualTo(Sunscar));
            Assert.That(reloaded.MetArchetypeIds, Is.EqualTo(new[] { new ContentId("enemy.husk") }));
            Assert.That(reloaded.FinishedModeIds, Is.EqualTo(new[] { Sunscar }));
            Assert.That(reloaded.BestStage(Sunscar), Is.EqualTo(31));
            Assert.That(reloaded.UnlockedCharacterIds,
                Is.EqualTo(priorCompletion ? new[] { Beastmaster } : new[] { Beastmaster, Dervish }));
            Assert.That(ClassUnlocks.IsUnlocked(Dervish, reloaded, catalog), Is.True);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    internal static ContentCatalog TestCatalog()
    {
        ModeSpec sunscar = LoadMode("Sunscar");
        Assert.That(sunscar.Id, Is.EqualTo(Sunscar));
        Assert.That(sunscar.FinalStage, Is.EqualTo(FinalStage));
        Assert.That(sunscar.TryGetBossFor(FinalStage, out ContentId boss), Is.True);
        Assert.That(boss, Is.EqualTo(BuriedKing));
        return new ContentCatalog(TestCharacters(), modes: new[] { sunscar });
    }

    private static CharacterSpec[] TestCharacters()
    {
        CharacterDefinition starter = LoadCharacter("Oathbound");
        CharacterDefinition definition = UnityEngine.Object.Instantiate(starter);
        try
        {
            using var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = Dervish.Value;
            serialized.FindProperty("_unlockDeedBossId").stringValue = BuriedKing.Value;
            serialized.FindProperty("_unlockDeedFinalModeId").stringValue = Sunscar.Value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return new[] { starter.ToSpec(), LoadCharacter("Beastmaster").ToSpec(), definition.ToSpec() };
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(definition);
        }
    }

    private static CharacterDefinition LoadCharacter(string name) =>
        AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"Assets/_Project/Data/Characters/{name}.asset");

    private static ModeSpec LoadMode(string name) =>
        AssetDatabase.LoadAssetAtPath<ModeDefinition>($"Assets/_Project/Data/Modes/{name}.asset").ToSpec();

    private static ContentCatalog RunCatalog(ContentId modeId, ContentId bossId, int bossStage)
    {
        ModeSpec authored = LoadMode("Sunscar");
        var mode = new ModeSpec(
            modeId, authored.NameKey, startingStage: 1, isEndless: false, FinalStage,
            authored.Scaling, authored.Xp, new[] { new RosterEntry(Executioner, 1) },
            bossRoster: new[] { new BossRosterEntry(bossId, everyNStages: 0, atStage: bossStage) },
            hasVeilrot: false, hasSanctum: false);

        return new ContentCatalog(
            TestCharacters(),
            new[]
            {
                new EnemySpec(BossBody, new LocKey("enemy.test_boss.name"), 1f, 1f, 1, 4, 1f, false, 1f, 1f, 1f, 1f, 30f, EnemyBehaviourKind.Boss),
                new EnemySpec(Executioner, new LocKey("enemy.executioner.name"), 500f, 3.5f, 1, 4, 12f, false, 400f, 2f, 0.05f, 0.6f, 30f, EnemyBehaviourKind.Chaser),
            },
            new[] { mode },
            bosses: new[] { new BossSpec(bossId, BossBody, new[] { new BossPhaseSpec(1f) }, 1f) });
    }

    private static RunSession StartRun(ContentCatalog catalog, RecordingEvents events, bool dies)
    {
        var random = new FixedRandom();
        var session = new RunSession(
            catalog, random, events, new RecordingIntents(),
            new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), events), Capacity, Capacity, 8);
        SpawnPlan plan = dies
            ? new SpawnPlan(new[] { new SpawnPlan.Entry(Executioner, Vector3.Zero) })
            : SpawnPlan.Empty;
        session.Start(new RunConfig(catalog.Modes[0].Id, Oathbound, random.Seed, FinalStage, plan, restore: null));
        return session;
    }
}
