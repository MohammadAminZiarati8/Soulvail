using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using Object = UnityEngine.Object;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class ArenaWarningTests
{
    private static readonly string[] Heroes = { "character.ranger", "character.beastmaster", "character.dervish" };
    private float _scale;

    [UnityTearDown]
    public IEnumerator Cleanup() => RestoreMenu(_scale);

    [UnityTest]
    public IEnumerator WarnMoveReleaseAndUnload([ValueSource(nameof(Heroes))] string id)
    {
        _scale = Time.timeScale;
        var hero = new ContentId(id);
        var profile = PlayerProfile.Default.WithUnlocked(new[] { hero })
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>()));
        yield return LoadBoot(profile);
        var catalog = Root().Resolve<ContentCatalog>();
        var mode = catalog.Mode(ArenaSnapshot.Mode);
        Root().Resolve<PendingRun>().Set(mode.Id, hero, 100);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
        yield return null;
        var run = LifetimeScope.Find<RunScope>().Container;
        var hub = run.Resolve<DomainEventHub>();
        var pool = run.Resolve<ArenaPool>();
        var player = run.Resolve<PlayerView>();
        var builder = run.Resolve<SnapshotBuilder>();
        var views = run.Resolve<EnemyViews>();
        var rings = run.Resolve<TelegraphRings>();
        var arrows = run.Resolve<ThreatArrows>();
        var world = new WorldSnapshot(64);
        var camera = Camera.main;
        Assert.IsFalse(run.Resolve<RunSession>().IsRunning);
        hub.Publish(new StageArrived(1, mode.Arenas.Single().ArenaId));
        var random = new SeededRandom(0);
        var enemies = new EnemySystem(catalog, hub, random, new DepthScaling(mode.Scaling), 28);
        using var spawns = new ArenaSpawns(enemies, hub);
        var composer = new ArenaComposer(catalog, random, hub);
        var promised = new V3[ArenaPlan.MaxArrivals];
        var warned = new double[ArenaPlan.MaxArrivals];
        double elapsed = 0;
        using var promises = hub.Subscribe<ArenaWarning>(warning =>
        {
            if (warning.Progress == 0)
            {
                promised[warning.Ordinal - 1] = warning.Position;
                warned[warning.Ordinal - 1] = elapsed;
            }
        });
        var plan = new ArenaWavePlan();
        composer.TryNext(plan);
        void Sense(float dt)
        {
            Physics.SyncTransforms();
            builder.Build(world, dt);
            enemies.Ingest(world);
        }
        void Clear()
        {
            spawns.Cancel();
            while (enemies.Registry.AliveCount != 0)
                enemies.Despawn(enemies.Registry.Alive[0].Id);
            // A missing physical rental retains its ordinal for repair. Retire
            // that logical wave too before the standalone director starts another.
            enemies.Clear();
            Assert.AreEqual(0, views.Count);
            Assert.AreEqual(0, rings.Count);
        }
        Sense(.05f);
        foreach (var pad in world.SpawnPoints)
            Assert.IsTrue(world.ClearApproach(pad, world.PlayerPosition, .44f), pad.ToString());
        Assert.IsFalse(world.ClearApproach(new V3(18, 0, 0), world.PlayerPosition, .44f));
        Assert.IsTrue(world.ClearApproach(new V3(0, 0, 16), world.PlayerPosition, 1.999f));
        Assert.IsTrue(world.ClearApproach(new V3(0, 0, 16), world.PlayerPosition, 2f));
        Assert.IsFalse(world.ClearApproach(new V3(0, 0, 16), world.PlayerPosition, 2.001f));

        var lead = world.SpawnPoints[1];
        camera.aspect = 2.4f;
        yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
            new Vector2(.5f, .5f)) < .01f, "Settle at start");
        yield return null;
        Assert.Greater(camera.WorldToViewportPoint(lead.ToUnity()).y, 1);
        spawns.Begin(plan, world);
        Assert.AreEqual(1, spawns.Pending);
        Assert.AreEqual(1, rings.Count);
        arrows.LateTick();
        Assert.AreEqual(1, arrows.Count);
        spawns.Cancel();
        arrows.LateTick();
        Assert.AreEqual(0, arrows.Count);
        int stock = rings.PooledCount;
        for (int i = 0; i < 12; i++)
        {
            spawns.Begin(plan, world);
            Assert.AreEqual(1, rings.Count);
            spawns.Cancel();
            Assert.AreEqual(stock, rings.PooledCount);
        }

        player.Teleport(Vector3.forward * 8);
        yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
            new Vector2(.5f, .5f)) < .01f, "Settle at north approach");
        foreach (float aspect in new[] { 601f / 600, 2.4f })
        {
            camera.aspect = aspect;
            yield return null;
            Sense(.05f);
            spawns.Begin(plan, world);
            var first = Live().Single();
            Assert.IsTrue(first.IsDrawable);
            Assert.That(first.Fill, Is.GreaterThan(.5f));
            AssertAligned(first.transform.position, lead);
            string size = aspect > 2 ? "Wide" : "Narrow";
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Sense(0);
                spawns.Tick(world);
                rings.Step(0);
                Assert.That(first.Fill, Is.EqualTo(.55f));
            }
            if (id == Heroes[0])
                Capture(camera, "Warning" + size);
            double started = Time.realtimeSinceStartupAsDouble;
            double prior = started;
            double simulated = 0;
            int frames = 0;
            while (spawns.Released == 0 && frames < 3000)
            {
                Assert.IsTrue(first.IsLive && first.gameObject.activeInHierarchy);
                var point = camera.WorldToViewportPoint(first.transform.position);
                Assert.That(point.x, Is.InRange(.05f, .95f));
                Assert.That(point.y, Is.InRange(.05f, .95f));
                yield return null;
                frames++;
                double now = Time.realtimeSinceStartupAsDouble;
                Sense((float)(now - prior));
                prior = now;
                simulated += world.Dt;
                spawns.Tick(world);
                rings.Step(world.Dt);
            }
            double seconds = prior - started;
            TestContext.WriteLine($"{id} {size} visible={seconds:F6} sim={simulated:F6} frames={frames}");
            Assert.That(seconds, Is.GreaterThanOrEqualTo(1));
            Assert.That(simulated, Is.InRange(1, 1.051));
            Assert.IsTrue(views.TryGet(spawns.EnemyId(1), out var body));
            AssertAligned(body.Position, lead);
            Assert.That(rings.Count, Is.EqualTo(spawns.Pending));
            if (id == Heroes[0])
                Capture(camera, "Release" + size);
            Clear();
        }

        // Move at 10 m/s through the promised point. A later withdrawal may reuse the same pooled view.
        Sense(.05f);
        spawns.Begin(plan, world);
        elapsed = 0;
        for (int i = 0; i < 17; i++)
        {
            elapsed += .05f;
            player.Apply(new PlayerMoveIntent(V3.UnitZ * 10, V3.UnitZ), .05f);
            Sense(.05f);
            spawns.Tick(world);
            yield return null;
        }
        Assert.That(world.PlayerPosition.Z, Is.GreaterThan(16));
        Assert.That(spawns.Relocations, Is.GreaterThanOrEqualTo(1));
        Assert.AreEqual(0, spawns.Released);
        Assert.IsTrue(Live().All(r => Vector3.Distance(r.transform.position, lead.ToUnity()) >= 6));
        yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
            new Vector2(.5f, .5f)) < .01f, "Settle at occupied marker");
        if (id == Heroes[1])
        {
            var occupied = Live().First().transform.position;
            hub.Publish(new PetSpawned(1, new V3(occupied.x, 0, occupied.z), isLead: true, kind: PetKind.Hound));
            int before = spawns.Relocations;
            elapsed += .05f;
            Sense(.05f);
            Assert.AreEqual(1, world.PetCount);
            spawns.Tick(world);
            Assert.Greater(spawns.Relocations, before);
            Assert.IsTrue(Live().All(r => Vector3.Distance(r.transform.position, occupied) >= 2));
            Capture(camera, "Hound");
        }
        else if (id == Heroes[0])
            Capture(camera, "Relocation");
        for (int i = 0; i < 200 && spawns.Released < 5; i++)
        {
            int before = spawns.Released;
            Sense(.05f);
            elapsed += world.Dt;
            spawns.Tick(world);
            if (before == spawns.Released)
                continue;
            Assert.GreaterOrEqual(elapsed - warned[before], 1);
            Assert.IsTrue(views.TryGet(spawns.EnemyId(before + 1), out var relocated));
            AssertAligned(relocated.Position, promised[before]);
            if (before == 0)
                TestContext.WriteLine($"Relocated {promised[0]} after {elapsed - warned[0]:F6} simulated seconds");
        }
        Assert.AreEqual(5, spawns.Released);
        Assert.AreEqual(0, rings.Count);
        Clear();

        player.Teleport(Vector3.forward * 8);
        yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
            new Vector2(.5f, .5f)) < .01f, "Settle for mixed approach");
        while (composer.Wave < 4 && composer.TryNext(plan))
        {
            var saved = plan.Freeze();
            if (plan.Wave == 4)
            {
                var front = world.SpawnPoints[(int)saved.Arrivals[0].Sector * 3 + 1].ToUnity();
                player.Teleport(front * .55f);
                yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
                    new Vector2(.5f, .5f)) < .01f, "Settle for the fourth lead");
            }
            Sense(.05f);
            spawns.Begin(plan, world);
            int seen = 0;
            // Allow the whole queue plus time for a displaced marker to re-warn.
            int ticks = Mathf.CeilToInt(((plan.Count - 1) * ArenaRules.OpeningInterval + 6) / .05f);
            for (int i = 0; i < ticks && seen < plan.Count; i++)
            {
                Sense(.05f);
                elapsed += world.Dt;
                spawns.Tick(world);
                Assert.LessOrEqual(views.Count + rings.Count, plan.Cap);
                if (seen == spawns.Released)
                    continue;
                seen++;
                Assert.IsTrue(views.TryGet(spawns.EnemyId(seen), out var view));
                Assert.IsTrue(enemies.Registry.TryGet(spawns.EnemyId(seen), out var actor));
                Assert.AreEqual(saved.Arrivals[seen - 1].Id, actor.Spec.Id);
                AssertAligned(view.Position, actor.Position);
                AssertAligned(view.Position, promised[seen - 1]);
                Assert.GreaterOrEqual(elapsed - warned[seen - 1], 1);
                if (seen == plan.Cap)
                    enemies.Despawn(spawns.EnemyId(1));
                if (id == Heroes[2] && plan.Wave == 4 && seen == 5)
                {
                    yield return null;
                    Capture(camera, "Mixed");
                }
            }
            Assert.AreEqual(plan.Count, seen);
            Clear();
        }
        camera.ResetAspect();
        Assert.IsFalse(run.Resolve<RunSession>().IsRunning);
        spawns.Begin(plan, world);
        Assert.Greater(rings.Count, 0);
        spawns.Dispose();
        Assert.AreEqual(0, rings.Count);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return null;
        Assert.AreEqual(0, pool.Count);
        Assert.That(Live(), Is.Empty);
    }

    private static TelegraphRingView[] Live() =>
        Object.FindObjectsByType<TelegraphRingView>(FindObjectsSortMode.None).Where(r => r.IsLive).ToArray();

    private static void AssertAligned(Vector3 position, V3 marker) =>
        Assert.Less(Vector2.Distance(new Vector2(position.x, position.z), new Vector2(marker.X, marker.Z)), .001f);

    internal static void Capture(Camera camera, string name)
    {
        string directory = Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        if (string.IsNullOrEmpty(directory))
            return;
        Directory.CreateDirectory(directory);
        const int height = 600;
        int width = Mathf.RoundToInt(height * camera.aspect);
        var target = RenderTexture.GetTemporary(width, height, 24);
        var old = (camera.targetTexture, RenderTexture.active);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            (camera.targetTexture, RenderTexture.active) = old;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
    }
}
