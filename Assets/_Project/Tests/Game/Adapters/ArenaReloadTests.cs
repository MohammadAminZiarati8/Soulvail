using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using UnityEditor;
using UnityEngine.TestTools;

namespace Soulvail.Tests.Game.Adapters;

public sealed class ArenaReloadTests
{
    private const string Key = "Soulvail.ArenaReloadTests";

    [UnityTest]
    public IEnumerator TerminalBeforeProfileReplacementSettlesOnceAfterDomainReload()
    {
        if (SessionState.GetString(Key, "") == "")
        {
            CheckFloorMarkers();
            string token = Guid.NewGuid().ToString("N");
            SessionState.SetString(Key, token);
            AppDomain.CurrentDomain.SetData(Key, token);
            var catalog = ArenaDiskTests.Catalog();
            var store = new LocalJsonSaveStore(DirectoryFor(token), catalog);
            var first = ArenaDiskTests.DiskBoundary(catalog, 1);
            var progress = new ArenaProgress(first.Stamp.Lineage, true,
                new[] { new ArenaBest(first.HeroId, 17) }, first.Stamp.AttemptId);
            var stage = ArenaDiskTests.Campaign(catalog);
            store.SaveProfile(PlayerProfile.Default.WithUnlocked(new[] { stage.CharacterId })
                .WithArena(progress).WithShards(500)).GetAwaiter().GetResult();
            store.SaveRun(stage).GetAwaiter().GetResult();
            for (int i = 1; i <= 3; i++)
                ArenaDiskTests.Save(store, ArenaDiskTests.DiskBoundary(catalog, i));
            ArenaDiskTests.Save(store, ArenaDiskTests.DiskBoundary(catalog, 4, outcome: ArenaOutcome.Finish));
            foreach (string file in Directory.GetFiles(DirectoryFor(token)))
                File.Copy(file, file + ".expected");
            EditorUtility.RequestScriptReload();
        }
        yield return new WaitForDomainReload();

        Assert.That(AppDomain.CurrentDomain.GetData(Key), Is.Null);
        CheckFloorMarkers();
        string directory = DirectoryFor(SessionState.GetString(Key, ""));
        int rate = UnityEngine.Application.targetFrameRate;
        float scale = UnityEngine.Time.timeScale;
        try
        {
            byte[] paid = null;
            for (int i = 0; i < 2; i++)
            {
                var catalog = ArenaDiskTests.Catalog();
                var store = new LocalJsonSaveStore(directory, catalog);
                var profiles = new ProfileStore(store);
                var mirror = new SavedArena();
                var writer = new ArenaSaveWriter(store, profiles, mirror, catalog);
                var text = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(
                    "Assets/_Project/Data/Localisation/English.asset"));
                using var boot = new BootFlow(new ReloadLoader(), store, profiles, new SavedRun(), text,
                    catalog, mirror, writer);
                boot.Start();
                Assert.That(writer.State, Is.EqualTo(ArenaState.Paid));
                var p = store.LoadProfile().Result.Value;
                Assert.That(p.Shards, Is.EqualTo(505));
                Assert.That(p.Arena.BestWave(mirror.Value.HeroId), Is.EqualTo(17));
                Assert.That(p.Arena.Receipt.Value.AttemptId, Is.EqualTo(mirror.Value.Stamp.AttemptId));
                string path = Path.Combine(directory, "profile.json");
                paid ??= File.ReadAllBytes(path);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(paid));
                Assert.That(paid, Is.Not.EqualTo(File.ReadAllBytes(path + ".expected")));
            }
            foreach (string name in new[] { "run.json", "arena.json" })
            {
                string path = Path.Combine(directory, name);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes(path + ".expected")));
            }
        }
        finally
        {
            UnityEngine.Application.targetFrameRate = rate;
            UnityEngine.Time.timeScale = scale;
        }
    }

    [UnityTest]
    public IEnumerator BothSlotsSurviveDomainReload()
    {
        if (SessionState.GetString(Key, "") == "")
        {
            string token = Guid.NewGuid().ToString("N");
            SessionState.SetString(Key, token);
            AppDomain.CurrentDomain.SetData(Key, token);
            var catalog = ArenaDiskTests.Catalog();
            var store = new LocalJsonSaveStore(DirectoryFor(token), catalog);
            var saves = new Arena.ArenaFlowTests().MarksmanRest(-505);
            var sample = saves[0];
            var progress = new ArenaProgress(sample.Stamp.Lineage, true,
                new[] { new ArenaBest(sample.HeroId, sample.Totals.PreviousBest) }, sample.Stamp.AttemptId);
            var stage = ArenaDiskTests.Campaign(catalog);
            var owner = PlayerProfile.Default.WithUnlocked(new[] { stage.CharacterId }).WithShards(505);
            store.SaveProfile(owner.WithArena(progress)).GetAwaiter().GetResult();
            store.SaveRun(stage).GetAwaiter().GetResult();
            foreach (var snapshot in saves)
                ArenaDiskTests.Save(store, snapshot);
            foreach (string file in Directory.GetFiles(DirectoryFor(token)))
                File.Copy(file, file + ".expected");
            EditorUtility.RequestScriptReload();
        }
        yield return new WaitForDomainReload();

        Assert.That(AppDomain.CurrentDomain.GetData(Key), Is.Null, "The original domain is still live.");
        string directory = DirectoryFor(SessionState.GetString(Key, ""));
        var reloaded = ArenaDiskTests.Catalog();
        var fresh = new LocalJsonSaveStore(directory, reloaded);
        var profiles = new ProfileStore(fresh);
        var campaign = new SavedRun();
        var mirror = new SavedArena();
        var text = new TableLocalizer(AssetDatabase.LoadAssetAtPath<LocalizationTable>(
            "Assets/_Project/Data/Localisation/English.asset"));
        using var boot = new BootFlow(new ReloadLoader(), fresh, profiles, campaign, text, reloaded, mirror);
        int rate = UnityEngine.Application.targetFrameRate;
        float scale = UnityEngine.Time.timeScale;
        try
        {
            boot.Start();
            Assert.That(boot.CampaignReady, Is.True);
            var pending = new PendingRun(reloaded, profiles, campaign, mirror);
            pending.Resume(campaign.Value);
            Assert.That(pending.Seed, Is.EqualTo(50508));
            pending.Clear();
            pending.Resume(mirror.Value);
            Assert.That(pending.Seed, Is.EqualTo(-505));
        }
        finally
        {
            UnityEngine.Application.targetFrameRate = rate;
            UnityEngine.Time.timeScale = scale;
        }
        var profile = fresh.LoadProfile().Result.Value;
        Assert.That(profile.Shards, Is.EqualTo(505));
        Assert.That(fresh.LoadRun().Result.Value.Seed, Is.EqualTo(50508));
        var arena = fresh.LoadArena().Result.Value;
        Assert.That(arena.Stamp.Lineage, Is.EqualTo(profile.Arena.Lineage));
        Assert.That(arena.Stamp.AttemptId, Is.EqualTo(profile.Arena.ActiveAttempt));
        Assert.That(arena.Phase, Is.EqualTo(ArenaPhase.Rest));
        Assert.That(arena.Build.PathId.Value, Is.EqualTo("path.ranger.marksman"));
        Assert.That(arena.Plan.Wave, Is.EqualTo(2));
        Assert.That(arena.Totals.Reached, Is.EqualTo(1));
        foreach (string name in new[] { "profile.json", "run.json", "arena.json" })
        {
            string path = Path.Combine(directory, name);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes(path + ".expected")));
            TestContext.WriteLine($"{name} after domain reload {File.ReadAllText(path)}");
        }
    }

    private static void CheckFloorMarkers()
    {
        var floor = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
            "Assets/_Project/Prefabs/Arenas/Arena_Greybox.prefab").GetComponent<ArenaView>();
        Assert.That(floor.SpawnPoints.Count, Is.EqualTo(12));
        Assert.That(floor.BossPadCount, Is.EqualTo(2));
        Assert.That(floor.Surface.navMeshData, Is.Not.Null);
        var dunes = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
            "Assets/_Project/Prefabs/Arenas/Sunscar/Arena_Dunes.prefab").GetComponent<ArenaView>();
        Assert.That(dunes.SpawnPoints.Count, Is.EqualTo(8), "Reload lost the Campaign spawn markers.");
    }

    private sealed class ReloadLoader : SceneLoader
    {
        public override string Active => Menu;
    }

    [TearDown]
    public void Clean()
    {
        string token = SessionState.GetString(Key, "");
        SessionState.EraseString(Key);
        if (token.Length != 0 && Directory.Exists(DirectoryFor(token)))
            Directory.Delete(DirectoryFor(token), recursive: true);
    }

    private static string DirectoryFor(string token) =>
        Path.Combine(Path.GetTempPath(), "arena-reload-" + Guid.ParseExact(token, "N").ToString("N"));
}
