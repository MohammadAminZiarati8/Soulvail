using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class GreyboxTraversalTests
{
    private float _scale;
    private const float Step = .05f;

    [UnityTearDown]
    public IEnumerator Cleanup() => RestoreMenu(_scale);

    [UnityTest]
    public IEnumerator TraverseAndUnload([ValueSource(nameof(Heroes))] string id)
    {
        _scale = Time.timeScale;
        var hero = new ContentId(id);
        var profile = PlayerProfile.Default.WithUnlocked(new[] { hero })
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>()));
        yield return LoadBoot(profile);
        var catalog = Root().Resolve<ContentCatalog>();
        var mode = catalog.Mode(ArenaSnapshot.Mode);
        var character = catalog.Character(hero);
        Assert.That(Menu().SelectedMode, Is.Not.EqualTo(mode.Id));
        // Reserve privately, bypassing Menu. The ticker consumes the request but must stay idle.
        Root().Resolve<PendingRun>().Set(mode.Id, hero, 909);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
        yield return null;
        var run = LifetimeScope.Find<RunScope>().Container;
        var session = run.Resolve<RunSession>();
        Assert.That(session.IsRunning, Is.False);
        Assert.That(run.Resolve<RunTicker>().Config.CharacterId, Is.EqualTo(hero));
        var hub = run.Resolve<DomainEventHub>();
        var pool = run.Resolve<ArenaPool>();
        var player = run.Resolve<PlayerView>();
        var charge = run.Resolve<ChargeMotion>();
        var pets = run.Resolve<PetViews>();
        Assert.That(pool.Count, Is.Zero);
        hub.Publish(new StageArrived(1, mode.Arenas.Single().ArenaId));
        var floor = pool.Active;
        Assert.That(player.Position, Is.EqualTo(floor.PlayerStart));
        Assert.That(pool.Count, Is.EqualTo(1));
        Physics.SyncTransforms();
        var world = new WorldSnapshot(64);
        run.Resolve<SnapshotBuilder>().Build(world, Step);
        Assert.That(world.HasGate || world.HasEntry, Is.False);
        Assert.That(world.SpawnPoints.Count, Is.EqualTo(12));
        foreach (var point in world.SpawnPoints)
            Assert.That(world.TraceCover(world.PlayerPosition, point), Is.Null);
        Assert.That(NavMesh.SamplePosition(Vector3.zero, out _, .2f, NavMesh.AllAreas), Is.True);
        var agent = new GameObject("Route probe").AddComponent<NavMeshAgent>();
        try
        {
            var path = new NavMeshPath();
            foreach (var marker in floor.SpawnPoints)
            {
                Assert.That(agent.Warp(marker), Is.True);
                Assert.That(agent.CalculatePath(floor.PlayerStart, path), Is.True);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            }
        }
        finally
        {
            UnityEngine.Object.Destroy(agent.gameObject);
        }
        var sky = floor.transform.Find("CloudSea").GetComponent<MeshRenderer>().bounds;
        var camera = Camera.main;
        Assert.That(camera.GetComponent<FollowCamera>(), Is.Not.Null);
        if (character.MovementSkill.Kind == MovementSkillKind.Swap)
        {
            foreach (var kind in new[] { PetKind.Hound, PetKind.PackHound, PetKind.Boar })
                hub.Publish(new PetSpawned(pets.Active.Count + 1, new V3(2 * (pets.Active.Count - 1), 0, -2),
                    isLead: kind == PetKind.Hound, kind: kind));
            Assert.That(pets.Active.Count, Is.EqualTo(3));
        }

        // Walk a full circuit, including every turn. Push and use the hero's own movement
        // toward the outside at each station, then walk back to the route.
        Walk(player, character, Vector3.zero);
        yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
            new Vector2(.5f, .5f)) < .01f, "FollowCamera at centre");
        CheckCamera(camera, player.Position, sky);
        foreach (var dir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
        {
            var next = Quaternion.Euler(0, 90, 0) * dir;
            foreach (var normal in new[] { dir, dir + next })
            {
                var station = normal * 16;
                Walk(player, character, station);
                var direction = normal.normalized;
                var forward = new V2(direction.x, direction.z);
                var trace = world.TraceCover(station.ToNum(), (normal * 25).ToNum());
                Assert.That(trace.HasValue, Is.True);
                Assert.That(Vector3.Distance(trace.Value.ToUnity(), 18 * normal), Is.LessThan(.01f));

                var skill = character.MovementSkill;
                if (skill.Kind == MovementSkillKind.Swap)
                {
                    ExercisePets(pets, normal);
                    Walk(player, character, normal * 11);
                }
                yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
                    new Vector2(.5f, .5f)) < .01f, "FollowCamera before movement");
                if (skill.Kind == MovementSkillKind.WindGlide)
                {
                    var v = direction.ToNum() * (skill.Distance / skill.Duration);
                    for (int i = 0; i < Mathf.RoundToInt(skill.Duration / Step); i++)
                        player.Apply(new PlayerMoveIntent(v, v, default, v, 0, Step), Step);
                }
                else
                {
                    float distance = skill.Distance;
                    var origin = Flat(player.Position);
                    if (skill.Kind == MovementSkillKind.Swap)
                    {
                        var hound = pets.Active.Single(p => p.Id == 1);
                        distance = Vector3.Distance(origin, Flat(hound.transform.position));
                        Assert.That(distance, Is.LessThanOrEqualTo(skill.Distance));
                        pets.ApplyLeaps(new[] { new PetLeapIntent(hound.Id, origin.ToNum(), skill.Duration) });
                    }
                    charge.Begin(new ChargeIntent(forward, distance, skill.Duration,
                        passesCover: skill.Kind == MovementSkillKind.Swap), session);
                    Complete(charge, pets);
                    if (skill.Kind == MovementSkillKind.Swap)
                        Assert.That(Flat(pets.Active.Single(p => p.Id == 1).transform.position), Is.EqualTo(origin));
                }
                CheckContact(player, normal, skill.Kind == MovementSkillKind.Swap ? 17.4f : 17.55f);
                TestContext.WriteLine($"{skill.Kind} {normal:F0} landed at {player.Position:F4}");
                yield return null;
                Walk(player, character, station);
                charge.Throw(new PlayerThrowIntent(forward, 10, .25f));
                Complete(charge);
                CheckContact(player, normal, 17.55f);
                TestContext.WriteLine($"Push {normal:F0} stopped at {player.Position:F4}");
                Walk(player, character, station);
                for (int i = 0; i < 24; i++)
                    player.Apply(new PlayerMoveIntent(direction.ToNum() * character.Movement.Speed, direction.ToNum()), Step);
                CheckContact(player, normal, 17.55f);
                TestContext.WriteLine($"Walk {normal:F0} stopped at {player.Position:F4}");
                yield return WaitFor(() => Vector2.Distance(camera.WorldToViewportPoint(player.Position),
                    new Vector2(.5f, .5f)) < .01f, "FollowCamera to settle");
                foreach (float aspect in new[] { 1f, 2.4f })
                {
                    camera.aspect = aspect;
                    yield return null;
                    CheckCamera(camera, player.Position, sky);
                }
                camera.ResetAspect();
                Walk(player, character, station);
            }
        }
        Walk(player, character, Vector3.forward * 16);
        Assert.That(pool.Active, Is.SameAs(floor));
        Assert.That(pool.Count, Is.EqualTo(1));
        Assert.That(session.IsRunning, Is.False);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return null;
        Assert.That(floor == null, Is.True);
        Assert.That(pool.Count, Is.Zero);
        Assert.That(pets.Active, Is.Empty);
        Assert.That(NavMesh.SamplePosition(Vector3.zero, out _, .2f, NavMesh.AllAreas), Is.False);
    }

    private static readonly string[] Heroes = { "character.ranger", "character.beastmaster", "character.dervish" };

    private static Vector3 Flat(Vector3 p) => new(p.x, 0, p.z);

    private static void Walk(PlayerView view, CharacterSpec hero, Vector3 destination)
    {
        for (int i = 0; i < 240; i++)
        {
            Vector3 delta = destination - Flat(view.Position);
            if (delta.magnitude < .015f)
                return;
            var speed = Vector3.ClampMagnitude(delta / Step, hero.Movement.Speed);
            view.Apply(new PlayerMoveIntent(speed.ToNum(), delta.normalized.ToNum()), Step);
        }
        Assert.Fail($"Walk to {destination} stopped at {view.Position}");
    }

    private static void Complete(ChargeMotion charge, PetViews pets = null)
    {
        for (int i = 0; i < 20 && charge.IsActive; i++)
        {
            charge.Step(Step);
            pets?.ApplyMoves(Array.Empty<EnemyMoveIntent>(), Step);
        }
        Assert.That(charge.IsActive, Is.False);
    }

    private static void CheckContact(PlayerView player, Vector3 normal, float expected)
    {
        Vector3 p = Flat(player.Position);
        Assert.That(Vector3.Distance(p, expected * normal), Is.LessThan(.1f), p.ToString("F4"));
        Assert.That(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), Is.LessThanOrEqualTo(17.6f));
        Assert.That(Mathf.Abs(player.Position.y), Is.LessThan(.1f));
    }

    private static void ExercisePets(PetViews pets, Vector3 normal)
    {
        var leaps = pets.Active.Select(p => new PetLeapIntent(p.Id,
            (normal * (p.Id == 1 ? 22 : 17 - 2 * p.Id)).ToNum(), .25f)).ToArray();
        pets.ApplyLeaps(leaps);
        var moves = pets.Active.Select(p => new EnemyMoveIntent(p.Id, normal.ToNum() * 5, V2.UnitY)).ToArray();
        for (int i = 0; i < 40; i++)
            pets.ApplyMoves(moves, Step);
        foreach (var pet in pets.Active)
            Assert.That(Vector3.Distance(pet.transform.position, normal * 17.4f), Is.LessThan(.01f));
        pets.ApplyLeaps(leaps);
        for (int i = 0; i < 5; i++)
            pets.ApplyMoves(Array.Empty<EnemyMoveIntent>(), Step);
    }

    private static void CheckCamera(Camera camera, Vector3 player, Bounds sky)
    {
        foreach (var point in new[] { player, player + Vector3.up * 2 })
        {
            var screen = camera.WorldToViewportPoint(point);
            Assert.That(screen.x, Is.InRange(.35f, .65f));
            Assert.That(screen.y, Is.InRange(.35f, .7f));
        }
        float extent = 0;
        foreach (float x in new[] { 0f, 1f })
            foreach (float y in new[] { 0f, 1f })
            {
                var ray = camera.ViewportPointToRay(new Vector3(x, y));
                Assert.That(new Plane(Vector3.up, Vector3.up * sky.min.y).Raycast(ray, out float d), Is.True);
                var p = ray.GetPoint(d);
                extent = Mathf.Max(extent, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)));
                Assert.That(p.x, Is.InRange(sky.min.x, sky.max.x));
                Assert.That(p.z, Is.InRange(sky.min.z, sky.max.z));
                Assert.That(d, Is.LessThan(camera.farClipPlane));
            }
        TestContext.WriteLine($"Camera {camera.aspect:F3} max extent {extent:F3}");
    }
}
