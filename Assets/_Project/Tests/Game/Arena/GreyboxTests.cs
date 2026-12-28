using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Authoring;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Game.Adapters;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using VContainer;
using Object = UnityEngine.Object;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Arena;

public sealed class GreyboxTests
{
    private const string Root = "Assets/_Project/";
    private const string Path = Root + "Prefabs/Arenas/Arena_Greybox.prefab";
    private const string Mode = Root + "Data/Modes/Arena.asset";
    private static ArenaView Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(Path).GetComponent<ArenaView>();

    [Test]
    public void ReimportResolvesOneUnlistedFloorOutsideEveryStageRoster()
    {
        AssetDatabase.ImportAsset(Mode, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
        Assert.That(AssetDatabase.AssetPathToGUID(Mode), Is.EqualTo("8ae14c4d91314193bc53e5569fc26cd3"));
        Assert.That(AssetDatabase.AssetPathToGUID(Path), Is.EqualTo("8f6267080e189764cae8f16cb793630f"));
        Assert.That(AssetDatabase.GetAssetPath(Prefab.Surface.navMeshData),
            Is.EqualTo(Root + "Prefabs/Arenas/NavMeshArena_Greybox.asset"));
        Assert.That(Prefab.GetComponentsInChildren<Component>(true).Any(c => c == null), Is.False);
        Assert.That(Prefab.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterial != null), Is.True);
        Assert.That(Prefab.Id.Value, Is.EqualTo("arena.greybox"));
        var catalog = ArenaDiskTests.Catalog();
        var mode = catalog.Mode(ArenaSnapshot.Mode);
        Assert.That(mode.Progression, Is.EqualTo(ModeProgression.Arena));
        Assert.That(mode.Arena.BossEveryNWaves, Is.EqualTo(5));
        Assert.That(mode.IsListed || mode.UsesStages || mode.HasSanctum || mode.HasVeilrot, Is.False);
        Assert.That(mode.IsEndless && mode.HasFreePick, Is.True);
        Assert.That(mode.Xp.MaxLevel, Is.EqualTo(30));
        Assert.That(mode.LevelGrowth.MaxHp, Is.EqualTo(.03f));
        Assert.That(mode.LevelGrowth.Damage, Is.EqualTo(.02f));
        var curve = new XpCurve(20, 5.5f, 1.4f, 30);
        for (int level = 2; level <= 30; level++)
            Assert.That(mode.Xp.ToReach(level), Is.EqualTo(curve.ToReach(level)));
        Assert.That(mode.Arenas.Single().ArenaId, Is.EqualTo(Prefab.Id));
        Assert.That(catalog.FirstStageMode().Id, Is.EqualTo(ArenaAccess.Jungle));
        Assert.That(catalog.Modes.Where(m => m.IsListed).Select(m => m.Id.Value),
            Is.EqualTo(new[] { "mode.jungle", "mode.sunscar" }));
        foreach (var other in catalog.Modes.Where(m => m.UsesStages))
            Assert.That(other.Arenas.Any(a => a.ArenaId == Prefab.Id), Is.False, other.Id.Value);
        Assert.Throws<NotSupportedException>(() => new TestStart(catalog).At(mode.Id,
            new ContentId("character.ranger"), 909, default, 1));
    }

    [Test]
    public void SanctuaryUsesOpaqueSharedGeometryOutsideTheSimulation()
    {
        var floor = Prefab;
        Assert.AreEqual("864468b187b33ec419d541078d0472aa",
            AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(floor.Surface.navMeshData)));
        Assert.AreEqual(NavMeshCollectGeometry.PhysicsColliders, floor.Surface.useGeometry);
        Assert.IsEmpty(floor.GetComponentsInChildren<NavMeshModifier>(true));
        Assert.IsEmpty(floor.GetComponentsInChildren<NavMeshModifierVolume>(true));
        Assert.IsEmpty(floor.GetComponentsInChildren<NavMeshLink>(true));
        Assert.IsEmpty(floor.GetComponentsInChildren<NavMeshObstacle>(true));
        Assert.IsEmpty(floor.GetComponentsInChildren<Light>(true));
        var renderers = floor.GetComponentsInChildren<Renderer>(true);
        var material = renderers.SelectMany(r => r.sharedMaterials).Distinct().Single();
        Assert.AreEqual("Soulvail/Cloud Bell", material.shader.name);
        Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
        Assert.Less(material.renderQueue, (int)UnityEngine.Rendering.RenderQueue.Transparent);
        long triangles = 0;
        int vertices = 0;
        foreach (var renderer in renderers)
        {
            Assert.IsTrue(renderer.enabled && renderer.gameObject.activeSelf, renderer.name);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode);
            Assert.AreEqual(1, renderer.sharedMaterials.Length);
            CollectionAssert.AreEquivalent(new[] { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer) },
                renderer.GetComponents<Component>().Select(c => c.GetType()), renderer.name);
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh, renderer.name);
            Assert.AreEqual(1, mesh.subMeshCount);
            Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color));
            Assert.IsFalse(mesh.isReadable);
            triangles += mesh.GetIndexCount(0) / 3;
            vertices += mesh.vertexCount;
        }
        TestContext.WriteLine($"Sanctuary {renderers.Length} renderers, {triangles} triangles, {vertices} vertices");

        Bounds BoundsOf(string name) => floor.transform.Find(name).GetComponent<MeshRenderer>().localBounds;
        var slate = BoundsOf("Slate");
        Assert.That(slate.max.y, Is.EqualTo(0).Within(.001f));
        Assert.That(slate.size.x, Is.EqualTo(36).Within(.001f));
        Assert.That(slate.size.z, Is.EqualTo(36).Within(.001f));
        Assert.GreaterOrEqual(BoundsOf("WingedBell").min.z, 18);
        Assert.GreaterOrEqual(BoundsOf("TwinWings").min.x, 18);
        Assert.LessOrEqual(BoundsOf("WindBanners").max.x, -18);
        Assert.LessOrEqual(BoundsOf("SouthFrieze").max.z, -18);
        Assert.Less(BoundsOf("SouthFrieze").max.y, .35f);
        Assert.Less(BoundsOf("CloudSea").max.y, 0);
    }

    [Test]
    public void RebuildingFromDressedPrefabPreservesBakedWalkableSurface()
    {
        var floor = Object.Instantiate(Prefab);
        var surface = floor.Surface;
        var baked = surface.navMeshData;
        try
        {
            Physics.SyncTransforms();
            var before = NavMesh.CalculateTriangulation();
            Assert.IsNotEmpty(before.vertices);
            surface.BuildNavMesh();
            Assert.AreNotSame(baked, surface.navMeshData);
            var after = NavMesh.CalculateTriangulation();
            CollectionAssert.AreEquivalent(before.vertices, after.vertices);
            CollectionAssert.AreEquivalent(before.areas, after.areas);
            foreach (var spawn in floor.SpawnPoints)
                Assert.IsFalse(NavMesh.Raycast(spawn, floor.PlayerStart, out _, NavMesh.AllAreas));
        }
        finally
        {
            var rebuilt = surface.navMeshData;
            Object.DestroyImmediate(floor.gameObject);
            if (rebuilt != baked)
                Object.DestroyImmediate(rebuilt);
        }
    }

    [Test]
    public void ClosedFloorHasOnlyPerimeterCollisionAndOrderedSectorMarkers()
    {
        var floor = Object.Instantiate(Prefab);
        try
        {
            Physics.SyncTransforms();
            Assert.That(floor.DescribeFaults(), Is.Null);
            Assert.That(floor.HasGate || floor.HasEntry, Is.False);
            Assert.That(floor.HazardCount, Is.Zero);
            Assert.That(floor.PlayBounds, Is.EqualTo(new Rect(-18, -18, 36, 36)));
            Assert.That(floor.PlayerStart, Is.EqualTo(Vector3.back * 6));
            Assert.That(floor.transform.Find("PlayerStart").forward, Is.EqualTo(Vector3.forward));
            Assert.That(floor.GetComponentsInChildren<Collider>(true), Has.Length.EqualTo(5));
            Assert.That(floor.SpawnPoints, Has.Count.EqualTo(12));
            Assert.That(floor.BossPadCount, Is.EqualTo(2));
            Assert.That(floor.BossPad(0), Is.EqualTo(Vector3.left * 6));
            Assert.That(floor.BossPad(1), Is.EqualTo(Vector3.right * 6));
            int i = 0;
            foreach (var normal in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                var tangent = normal.x == 0 ? Vector3.right : Vector3.forward;
                foreach (int offset in new[] { -9, 0, 9 })
                    Assert.That(floor.SpawnPoints[i++], Is.EqualTo(16 * normal + offset * tangent));
                for (int m = -18; m <= 18; m++)
                {
                    Assert.That(Physics.Raycast(Vector3.up + tangent * (m * .999f), normal,
                        out var hit, 19, LayerMask.GetMask("Cover")), Is.True);
                    Assert.That(hit.distance, Is.EqualTo(18).Within(.001f));
                }
            }

            float radius = 0;
            foreach (string name in new[] { "Frog", "Croaker", "Duneclaw" })
            {
                var look = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Root + $"Data/Enemies/{name}.asset").ToLook();
                var controller = look.Body.GetComponent<CharacterController>();
                float margin = (controller.radius + controller.skinWidth) * look.BodyScale *
                    Mathf.Max(controller.transform.localScale.x, controller.transform.localScale.z);
                TestContext.WriteLine($"{name} controller including skin {margin:F3}");
                radius = Mathf.Max(radius, margin);
            }
            Assert.That(radius, Is.LessThanOrEqualTo(1.15f));
            var pads = floor.SpawnPoints.Concat(new[] { floor.BossPad(0), floor.BossPad(1), Vector3.zero }).ToArray();
            foreach (var point in pads)
            {
                Assert.That(Vector3.Distance(point, floor.PlayerStart), Is.AtLeast(6));
                Assert.That(Physics.CheckSphere(point + Vector3.up, radius, LayerMask.GetMask("Cover")), Is.False);
                foreach (var other in pads)
                    if (other != point)
                        Assert.That(Vector3.Distance(point, other), Is.AtLeast(2 * radius + 1));
            }
            // Reserve both boss envelopes. Check the initial south escape and both side routes
            // all the way to the ring, without a roll or cutting through a marker.
            foreach (var exit in new[] { Vector3.back * 14, new Vector3(-14, 0, -6), new Vector3(14, 0, -6) })
            {
                Assert.That(NavMesh.Raycast(floor.PlayerStart, exit, out _, NavMesh.AllAreas), Is.False);
                var heading = exit - floor.PlayerStart;
                foreach (var pad in pads)
                {
                    float t = Mathf.Clamp01(Vector3.Dot(pad - floor.PlayerStart, heading) / heading.sqrMagnitude);
                    Assert.That(Vector3.Distance(pad, floor.PlayerStart + t * heading), Is.AtLeast(radius + .495f));
                }
            }
            Assert.That(Physics.CheckBox(Vector3.up, new Vector3(17.99f, .99f, 17.99f)), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(floor.gameObject);
        }
    }

    [Test]
    public void GridAndAllOrderedRoutesAreOpenIncludingFourMetreTurns()
    {
        var floor = Object.Instantiate(Prefab);
        try
        {
            var points = new List<Vector3>(floor.SpawnPoints)
            {
                floor.PlayerStart, Vector3.zero, floor.BossPad(0), floor.BossPad(1)
            };
            foreach (int r in new[] { 12, 14, 16 })
                foreach (int x in new[] { -r, r })
                    foreach (int z in new[] { -r, r })
                        points.Add(new Vector3(x, 0, z));

            var path = new NavMeshPath();
            float minEdge = float.MaxValue;
            for (int x = -17; x <= 17; x++)
                for (int z = -17; z <= 17; z++)
                {
                    var p = new Vector3(x, 0, z);
                    Assert.That(NavMesh.SamplePosition(p, out var sample, .2f, NavMesh.AllAreas), Is.True, p.ToString());
                    Assert.That(Vector2.Distance(new Vector2(x, z), new Vector2(sample.position.x, sample.position.z)),
                        Is.LessThan(.001f));
                    Assert.That(NavMesh.Raycast(p, Vector3.zero, out _, NavMesh.AllAreas), Is.False, p.ToString());
                    Assert.That(NavMesh.FindClosestEdge(p, out var edge, NavMesh.AllAreas), Is.True);
                    minEdge = Mathf.Min(minEdge, Mathf.Max(Mathf.Abs(edge.position.x), Mathf.Abs(edge.position.z)));
                }
            TestContext.WriteLine($"Minimum baked half width {minEdge:F3}");
            Assert.That(minEdge, Is.GreaterThanOrEqualTo(17.3f));
            foreach (var a in points)
                foreach (var b in points)
                {
                    if (a == b)
                        continue;
                    Assert.That(NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path), Is.True);
                    Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
                    if (NavMesh.Raycast(a, b, out var obstruction, NavMesh.AllAreas))
                        Assert.Fail($"{a} to {b} stopped at {obstruction.position:F3}, mask {obstruction.mask}, path {string.Join(", ", path.corners)}");
                }
            foreach (var dir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            {
                Assert.That(NavMesh.Raycast(Vector3.zero, dir * 22, out var hit, NavMesh.AllAreas), Is.True);
                TestContext.WriteLine($"Boundary {hit.position:F3}");
                Assert.That(hit.distance, Is.InRange(17.3f, 17.601f));
            }
        }
        finally
        {
            Object.DestroyImmediate(floor.gameObject);
        }
    }

    [Test]
    public void AxesReturnAndCoverSensitiveShotsStopAtEveryWall()
    {
        var floor = Object.Instantiate(Prefab);
        try
        {
            Physics.SyncTransforms();
            var catalog = ArenaDiskTests.Catalog();
            var hero = catalog.Character(new ContentId("character.beastmaster"));
            var mode = catalog.Mode(ArenaSnapshot.Mode);
            var events = new RecordingEvents();
            var player = new PlayerCombat(hero, events, new RecordingIntents(), 8);
            var stats = new PlayerStats(player, new PlayerMotor(hero.Movement, V3.UnitZ),
                new LevelTracker(mode.Xp, events));
            var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(mode.Scaling), 8);
            var axes = new AxeSystem(events, stats, hero.Weapon);
            var sight = new LineOfSightSense(8, LayerMask.GetMask("Cover"), new PathRefreshBudget(10, 4));
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            var trace = (Func<V3, V3, V3?>)typeof(LineOfSightSense).GetMethod("TraceCover", Hidden)
                .CreateDelegate(typeof(Func<V3, V3, V3?>), sight);
            var shots = new ProjectileSystem(events, 8, traceCover: trace);
            foreach (var dir in new[] { V3.UnitX, -V3.UnitX, V3.UnitZ, -V3.UnitZ })
            {
                events.Clear();
                var hand = dir * 16;
                Assert.That(axes.TryThrow(hand, dir * 24, 10, 0), Is.True);
                for (int i = 1; i <= 30; i++)
                    axes.Tick(.05f, i * .05f, hand, player, enemies, trace);
                Assert.That(V3.Distance(events.Single<AxeTurned>().Position, dir * 18), Is.LessThan(.001f));
                Assert.That(events.Count<AxeCaught>(), Is.EqualTo(1));
                var shot = new Projectile(hero.Id, 0, hand, dir * 24, 20, .1f, 10, ShotSide.AtEnemies);
                typeof(ProjectileSystem).GetMethod("FireRicochet", Hidden)
                    .Invoke(shots, new object[] { shot, 3, 0f });
                shots.Tick(.2f, hand, player, enemies);
                Assert.That(V3.Distance(events.Single<ProjectileImpacted>().Position, dir * 18), Is.LessThan(.001f));
            }
        }
        finally
        {
            Object.DestroyImmediate(floor.gameObject);
        }
    }

    [Test]
    public void AlternatingParkAndRaiseKeepsOneSurfaceAndReleasesItOnDisposal()
    {
        var parent = new GameObject("Pool test");
        try
        {
            using var resolver = new ContainerBuilder().Build();
            using var hub = new DomainEventHub();
            var body = new GameObject("Player");
            body.transform.SetParent(parent.transform);
            var player = body.AddComponent<PlayerView>();
            var other = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Arenas/Arena_Pillars.prefab")
                .GetComponent<ArenaView>();
            int baseline = NavMeshSurface.activeSurfaces.Count;
            for (int n = 0; n < 3; n++)
            {
                using var pool = new ArenaPool(resolver, new[] { Prefab, other }, parent.transform, hub, player);
                hub.Publish(new StageArrived(1, Prefab.Id));
                var original = pool.Active;
                for (int i = 0; i < 10; i++)
                {
                    hub.Publish(new StageArrived(1, other.Id));
                    Assert.That(NavMeshSurface.activeSurfaces.Contains(original.Surface), Is.False);
                    hub.Publish(new StageArrived(1, Prefab.Id));
                    Assert.That(pool.Active, Is.SameAs(original));
                    Assert.That(pool.Count, Is.EqualTo(2));
                    Assert.That(pool.SpawnPoints, Has.Count.EqualTo(12));
                    Assert.That(player.Position, Is.EqualTo(original.PlayerStart));
                    Assert.That(NavMeshSurface.activeSurfaces.Count, Is.EqualTo(baseline + 1));
                    Assert.That(NavMesh.SamplePosition(Vector3.zero, out _, .2f, NavMesh.AllAreas), Is.True);
                }
                pool.Dispose();
                Assert.That(original == null, Is.True);
                Assert.That(NavMeshSurface.activeSurfaces.Count, Is.EqualTo(baseline));
                Assert.That(NavMesh.SamplePosition(Vector3.zero, out _, .2f, NavMesh.AllAreas), Is.False);
            }
        }
        finally
        {
            Object.DestroyImmediate(parent);
        }
    }
}
