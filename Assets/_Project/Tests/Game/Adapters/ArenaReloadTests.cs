using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using UnityEditor;
using UnityEngine.TestTools;

namespace Soulvail.Tests.Game.Adapters;

public sealed class ArenaReloadTests
{
    private const string Key = "Soulvail.ArenaReloadTests";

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
            var sample = ArenaDiskTests.Snapshot(1);
            var progress = new ArenaProgress(sample.Stamp.Lineage, true,
                new[] { new ArenaBest(sample.HeroId, sample.Totals.PreviousBest) }, sample.Stamp.AttemptId);
            var stage = ArenaDiskTests.Campaign(catalog);
            var owner = PlayerProfile.Default.WithUnlocked(new[] { stage.CharacterId }).WithShards(505);
            store.SaveProfile(owner.WithArena(progress)).GetAwaiter().GetResult();
            store.SaveRun(stage).GetAwaiter().GetResult();
            for (int i = 1; i <= 3; i++)
                ArenaDiskTests.Save(store, ArenaDiskTests.Snapshot(i));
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
