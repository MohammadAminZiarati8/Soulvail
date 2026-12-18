using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Run;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.Support.AxeMasterCampaignDriver;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BondG3Tests
{
    private float _timeScale;

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        Time.timeScale = 1f;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
    }

    [UnityTearDown]
    public IEnumerator TearDown() => BootSmokeTests.RestoreMenu(_timeScale);

    [UnityTest]
    public IEnumerator Campaign_LeadOnlyAndDetachedForms([Values("mode.jungle", "mode.sunscar")] string place,
        [Values("base", "path.packleader", "path.axe-master", "bond")] string build)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        var views = game.Resolve<PetViews>();
        var lead = views.Active.Single();
        var body = lead.GetComponentInChildren<Animator>();
        var hp = lead.GetComponentInChildren<Canvas>();
        int id = lead.Id;
        game.Combat.Health.SetExternalInvulnerable(true);
        Assert.That(game.State.PathCandidates[2], Is.EqualTo(new ContentId("path.soul-bond")));
        Assert.That(game.State.PathId, Is.EqualTo(default(ContentId)));
        if (build.StartsWith("path."))
        {
            game.OpenTree();
            var path = new ContentId(build);
            game.Run.ChoosePath(path);
            Assert.That(game.State.PathId, Is.EqualTo(path));
            Assert.That(game.Catalog.TryGetTreeFor(Beastmaster, out var tree), Is.True);
            foreach (var branch in tree.Branches.Concat(game.Catalog.Path(path).Skills.Select(s => s.Ranks)))
                for (int i = 1; i <= branch.TierCount; ++i)
                    game.Run.TakeNode(branch.Tier(i)[0]);
            game.CloseTree();
            game.Resume();
        }
        yield return game.Until(() => game.State.Time > 0.6f, "advance simulation");
        Assert.That(lead.GetComponentInChildren<Animator>(), Is.SameAs(body));
        foreach (var pet in views.Active)
            Assert.That(pet.GetComponentsInChildren<Animator>(true).Single().name, Does.Not.StartWith("Bond"));
        Capture(lead, place + "-" + build);
        if (build != "bond")
            yield break;

        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        Assert.That(pets.TryBeginApex(game.State.Time, 1.4f), Is.True);
        if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
        {
            float start = game.State.Time;
            for (int i = 0; i < 17; i++)
            {
                yield return game.Until(() => game.State.Time >= start + i / 30f, "sample transition");
                Capture(lead, $"{place}-seq{i:D2}", true);
            }
        }
        yield return game.Until(() => Model().name.StartsWith("BondFenrir"), "Wild to Fenrir");
        Capture(lead, place + "-Apex");
        yield return game.Until(() => Model().name.StartsWith("BondWild"), "Fenrir to Wild");
        game.OpenPause();
        new DeepBondHandler(pets).Apply(new DeepBond(4), this);
        yield return null;
        Assert.That(Model().name, Does.StartWith("BondWild"));
        game.Resume();
        yield return game.Until(() => Model().name.StartsWith("BondDire"), "Wild to Dire");
        Capture(lead, place + "-Dire");
        Assert.That(pets.TryBeginApex(game.State.Time, 1.4f), Is.True);
        yield return game.Until(() => Model().name.StartsWith("BondFenrir"), "Dire to Fenrir");
        Capture(lead, place + "-DeepApex");
        yield return game.Until(() => Model().name.StartsWith("BondDire"), "Fenrir to Dire");
        Assert.That(views.Active.Single(), Is.SameAs(lead));
        Assert.That(lead.Id, Is.EqualTo(id));
        Assert.That(lead.GetComponentsInChildren<Canvas>().Single(), Is.SameAs(hp));
        Assert.That(game.State.ReadPetPose(id).Bond.FormId.Value, Is.EqualTo("hound.dire"));

        Animator Model() => lead.GetComponentsInChildren<Animator>().Single();
    }

    internal static void Capture(PetView lead, string name, bool sequence = false)
    {
        string path = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        if (string.IsNullOrEmpty(path))
            return;

        Directory.CreateDirectory(path);
        var camera = Camera.main;
        var old = camera.targetTexture;
        var active = RenderTexture.active;
        foreach (int height in sequence ? new[] { 720 } : new[] { 720, 1080 })
        {
            int width = height * 16 / 9;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(Path.Combine(path, $"{name}-{height}.jpg"), shot.EncodeToJPG(95));
                File.AppendAllText(Path.Combine(path, "frames.csv"),
                    $"{name},{height},{Time.frameCount},{Time.time},{camera.WorldToViewportPoint(lead.transform.position)}\n");
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(shot);
            }
        }
    }
}
