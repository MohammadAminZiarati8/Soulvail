#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;
using static Soulvail.Tests.PlayMode.ArenaWarningTests;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class ArenaCombatTests
{
    private static readonly string[] Heroes = { "ranger", "beastmaster", "dervish" };
    private float _scale, _capture;
    private Gamepad _pad;
    private RunSession _session;
    private IObjectResolver _scope;
    private readonly System.Collections.Generic.Dictionary<int, Vector3> _marks = new();
    private int _floors, _starts, _clears, _spawns, _kills, _legacy, _ends, _peak, _warnings;
    private double _damage;
    private RunState State => _session.State;

    [UnitySetUp]
    public IEnumerator Setup()
    {
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.captureDeltaTime = _capture;
        InputSystem.RemoveDevice(_pad);
        yield return RestoreMenu(_scale);
    }

    private IEnumerator Launch(string name)
    {
        var hero = new ContentId("character." + name);
        var profile = PlayerProfile.Default.WithUnlocked(new[] { hero })
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>()));
        yield return LoadBoot(profile);
        var root = Root();
        var disk = root.Resolve<ISaveStore>();
        disk.SaveProfile(profile).GetAwaiter().GetResult();
        var stage = new TestStart(root.Resolve<ContentCatalog>()).At(ArenaAccess.Jungle, hero, 12009, default, 1);
        disk.SaveRun(stage).GetAwaiter().GetResult();
        root.Resolve<SavedRun>().Set(stage);
        _floors = _starts = _clears = _spawns = _kills = _legacy = _ends = _peak = _warnings = 0;
        _damage = 0;
        _marks.Clear();
        root.Resolve<PendingRun>().ArenaPractice(hero, 9);
        SceneManager.sceneLoaded += Observe;
        try
        {
            yield return SceneManager.LoadSceneAsync(SceneLoader.Run);
            yield return WaitFor(RunReady, "Arena combat start");
        }
        finally
        {
            SceneManager.sceneLoaded -= Observe;
        }
        Assert.AreEqual(1, _floors);
        Assert.AreEqual(ArenaSnapshot.Mode, State.ModeId);
        Assert.AreEqual(hero, State.CharacterId);
        Assert.IsTrue(_scope.Resolve<InputAdapter>().IsEnabled);
    }

    private void Observe(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneLoader.Run)
            return;
        _scope = LifetimeScope.Find<RunScope>().Container;
        _session = _scope.Resolve<RunSession>();
        var hub = _scope.Resolve<DomainEventHub>();
        hub.Subscribe<StageArrived>(_ => _floors++);
        hub.Subscribe<RunSnapshotTaken>(_ => _legacy++);
        hub.Subscribe<StageCleared>(_ => _legacy++);
        hub.Subscribe<ModeFinished>(_ => _legacy++);
        hub.Subscribe<ShardsAwarded>(_ => _legacy++);
        hub.Subscribe<RunEnded>(_ => _ends++);
        hub.Subscribe<ArenaWarning>(w =>
        {
            if (w.Progress == 0)
                _warnings++;
            if (w.Progress < 0)
                _marks.Remove(w.Ordinal);
            else
                _marks[w.Ordinal] = w.Position.ToUnity();
        });
        hub.Subscribe<EnemySpawned>(_ => _spawns++);
        hub.Subscribe<EnemyDied>(_ => _kills++);
        hub.Subscribe<EnemyDamaged>(e => _damage += e.Amount);
        hub.Subscribe<ArenaWaveStarted>(e =>
        {
            _peak = 0;
            _starts++;
            Debug.Log($"AR12 {State.CharacterId} wave={e.Wave} {State.ArenaObjective} start={State.Time:F3}");
        });
        hub.Subscribe<ArenaWaveCleared>(e =>
        {
            _clears++;
            Debug.Log($"AR12 {State.CharacterId} clear={e.Wave} time={State.Time:F3} peak={_peak} " +
                $"arrivals={_spawns} deaths={_kills} damage={_damage:F4} warnings={_warnings} HP={State.PlayerHp:F1}");
        });
    }

    private static byte[] Bytes(string file) => File.ReadAllBytes(Path.Combine(Application.persistentDataPath, file));

    private void Move(Vector2 direction, bool dash = false)
    {
        var input = new GamepadState { leftStick = direction };
        InputSystem.QueueStateEvent(_pad, input.WithButton(GamepadButton.South, dash));
    }

    private (int count, bool mixed, EnemyAgent nearest, EnemyAgent target) ObserveEnemies(
        EnemySystem enemies, int targetId)
    {
        int count = 0;
        bool mixed = false;
        EnemyAgent nearest = null, target = null;
        float distance = float.PositiveInfinity;
        foreach (var a in enemies.Registry.Alive)
        {
            if (!a.IsAlive)
                continue;
            count++;
            mixed |= nearest != null && a.Spec.Id != nearest.Spec.Id;
            if (a.Id == targetId)
                target = a;
            float d = System.Numerics.Vector3.DistanceSquared(a.Position, State.PlayerPosition);
            if (d < distance)
            {
                nearest = a;
                distance = d;
            }
        }
        return (count, mixed, nearest, target ?? nearest);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator FourWaves([ValueSource(nameof(Heroes))] string hero)
    {
        yield return Launch(hero);
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var stage = Bytes(LocalJsonSaveStore.RunFileName);
        var pool = _scope.Resolve<ArenaPool>();
        var floor = pool.Active;
        var camera = Camera.main;
        camera.aspect = 16f / 9;
        var player = _scope.Resolve<PlayerView>();
        var pause = _scope.Resolve<RunPause>();
        var hub = _scope.Resolve<DomainEventHub>();
        var reader = new AxeMasterCampaignDriver();
        var enemies = reader.Read<RunState, EnemySystem>(State, "Enemies", true);
        var combat = reader.Read<RunState, PlayerCombat>(State, "Combat", true);
        int attacks = 0, arrows = 0, bites = 0, outbound = 0, back = 0, flow = 0, manual = 0, tells = 0;
        float hurt = 0, assist = 0;
        hub.Subscribe<EnemyTelegraph>(_ => tells++);
        hub.Subscribe<PlayerDamaged>(e => hurt += e.ToHp);
        hub.Subscribe<PlayerAttacked>(_ => attacks++);
        hub.Subscribe<CrescentStarted>(_ => attacks++);
        hub.Subscribe<SkillCast>(e => { if (!e.WasAuto) manual++; });
        hub.Subscribe<ProjectileFired>(e => { if (e.SourceId == 0) arrows++; });
        hub.Subscribe<PetBit>(_ => bites++);
        hub.Subscribe<AxeHit>(e => { if (e.Pass == AxePass.Out) outbound++; else if (e.Pass == AxePass.Back) back++; });
        hub.Subscribe<FlowGained>(_ => flow++);

        Move(Vector2.right);
        yield return WaitFor(() => State.Time > .25f && State.ArenaWarnings > 0, "active tell");
        var frozen = (State.Time, State.ArenaTotals, State.ArenaWarnings, player.Position);
        pause.Pause(PauseReason.Menu);
        yield return null;
        yield return null;
        Assert.AreEqual(frozen, (State.Time, State.ArenaTotals, State.ArenaWarnings, player.Position));
        pause.Resume(PauseReason.Menu);
        yield return null;
        yield return null;
        Assert.That(State.Time - frozen.Time, Is.InRange(.00001f, .101f));
        Assert.Greater(player.Position.x, frozen.Position.x);
        Move(Vector2.right, true);
        yield return null;
        Move(Vector2.zero);
        yield return WaitFor(() => State.MovementSkillCooldownFraction > 0, "movement ability");

        bool fight = false, change = false, mixed = false, sampled = false;
        int previous = 0;
        float nextTap = 0;
        var catalog = Root().Resolve<ContentCatalog>();
        catalog.TryGetTreeFor(State.CharacterId, out var tree);
        var branch = tree.Branches[1];
        int tier = 1;
        while (_session.IsRunning && State.Time < 240)
        {
            Assert.AreSame(floor, pool.Active);
            Assert.AreSame(camera, Camera.main);
            Assert.AreEqual(1, State.StageIndex);
            Assert.AreEqual(1, pool.Count);
            var active = ObserveEnemies(enemies, combat.Targeter.CurrentTargetId);
            _peak = Math.Max(_peak, active.count);
            if (!sampled && State.Time >= 6)
            {
                Debug.Log($"AR12 {hero} normal t={State.Time:F3} living={active.count} pos={player.Position} " +
                    $"attacks={attacks} tells={tells} damage={_damage:F2} hurt={hurt:F2}");
                sampled = true;
                Time.captureDeltaTime = .05f;
            }
            if (!fight && active.count >= 3 && attacks > 0)
            {
                Capture(camera, hero + "-fight");
                fight = true;
            }
            if (!change && State.ArenaWave == 2 && State.ArenaWarnings > 0)
            {
                Capture(camera, hero + "-transition");
                change = true;
            }
            if (!mixed && State.ArenaWave == 4 && active.count >= 3 &&
                active.mixed && active.nearest.Blackboard.DistanceToPlayer < 5)
            {
                Capture(camera, hero + "-mixed");
                mixed = true;
            }
            if (State.PlayerHpFraction < .35f)
                assist += combat.Health.Heal(State.PlayerMaxHp * .5f);
            if (State.SkillPoints > 0 && State.ManualSlotCount == 0 && tier <= branch.TierCount)
            {
                var id = hero == "dervish" ? new ContentId("skill.dervish.crosswind") : branch.Tier(tier)[0];
                if (State.IsNodeAvailable(id))
                {
                    _session.TakeNode(id);
                    tier++;
                    if (State.OwnedActiveCount > 0 || State.VolleyEvery > 0)
                    {
                        _session.SetAutoCast(id, false);
                        Debug.Log($"AR12 {hero} manual {id}");
                    }
                }
            }
            if (active.count > 0 && State.Time >= nextTap && State.ManualSlotCount > 0 &&
                (State.IsVolleyReady || State.OwnedActiveCount > 0 && State.IsSkillReady(0)))
            {
                _session.CastSkill(0);
                nextTap = State.Time + .75f;
            }
            Vector2 stick = Vector2.zero;
            if (active.count > 0)
            {
                // A higher-priority shooter can hold auto-aim outside weapon
                // range even while a lower-priority melee target is close.
                var delta = active.target.Position - State.PlayerPosition;
                if (delta.Length() > (hero == "dervish" ? 1.4f : 5f))
                    stick = new Vector2(delta.X, delta.Z).normalized;
            }
            Move(stick);
            if ((int)State.Time / 30 > previous)
            {
                previous++;
                Debug.Log($"AR12 {hero} t={State.Time} wave={State.ArenaWave} left={State.EnemiesLeft} " +
                    $"position={player.Position} deaths={_kills} attacks={attacks} active={active.count}");
            }
            yield return null;
        }
        var t = State.ArenaTotals;
        Debug.Log($"AR12 {hero} end={State.Time:F3} reached={t.Reached} cleared={t.Cleared} kills={t.Kills} " +
            $"damage={t.Damage:F4} hurt={hurt:F2} healAssist={assist:F2} attacks={attacks} arrows={arrows} " +
            $"axe={outbound}/{back} bites={bites} flow={flow} manual={manual} tells={tells}");
        Assert.AreEqual((1, 4, 4, 28, 28, 1, 0), (_floors, _starts, _clears, _spawns, _kills, _ends, _legacy));
        Assert.IsTrue(State.ArenaBossReserved);
        Assert.AreEqual((4, 4, 28L, 20L), (t.Reached, t.Cleared, t.Kills, t.BaseDue));
        Assert.AreEqual(_damage, t.Damage, .001);
        Assert.AreEqual(State.Time, t.Elapsed, .02);
        Assert.Greater(attacks, 0);
        Assert.Greater(manual, 0);
        if (hero == "ranger")
            Assert.Greater(arrows, 0);
        if (hero == "beastmaster")
            Assert.IsTrue(outbound > 0 && back > 0 && bites > 0);
        if (hero == "dervish")
            Assert.Greater(flow, 0);
        Assert.IsFalse(_scope.Resolve<InputAdapter>().IsEnabled);
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.IsFalse(File.Exists(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName)));
    }

    [UnityTest]
    public IEnumerator HoundAndHeroDisplaceWarningsThenUnloadAndRelaunch()
    {
        yield return Launch("beastmaster");
        Time.captureDeltaTime = .025f;
        var scene = LifetimeScope.Find<RunScope>();
        var camera = Camera.main;
        camera.aspect = 16f / 9;
        var pool = _scope.Resolve<ArenaPool>();
        var pet = _scope.Resolve<PetViews>().Active.Single();
        var player = _scope.Resolve<PlayerView>();
        yield return WaitFor(() => _spawns > 0 && _marks.Count > 0, "live enemy and exact warning");
        var marked = _marks.First();
        var before = (State.Time, State.ArenaTotals);
        scene.SendMessage("OnApplicationPause", true);
        yield return null;
        yield return null;
        Assert.AreEqual(before, (State.Time, State.ArenaTotals));
        scene.SendMessage("OnApplicationPause", false);
        pet.transform.position = marked.Value;
        yield return null;
        yield return null;
        Assert.That(!_marks.TryGetValue(marked.Key, out var next) || next != marked.Value);
        Assert.AreEqual(0, State.ArenaEnemyId(marked.Key));
        yield return WaitFor(() => _marks.ContainsKey(marked.Key), "Hound forced replacement tell");
        var replacement = _marks[marked.Key];
        Assert.AreNotEqual(marked.Value, replacement);
        Debug.Log($"AR12 Hound {marked.Key} {marked.Value} -> {replacement} time={State.Time:F3}");
        var direction = replacement.normalized;
        player.Teleport(replacement - direction * 7.5f);
        for (int i = 0; i < 10; i++)
            yield return null;
        Capture(camera, "hound-warning");
        Move(new Vector2(direction.x, direction.z));
        yield return WaitFor(() => Vector3.Distance(player.Position, replacement) < 1, "walk through displaced warning");
        Assert.That(!_marks.TryGetValue(marked.Key, out var moved) || moved != replacement);
        Capture(camera, "edge-camp");
        yield return WaitFor(() => State.ArenaWarnings > 0 && _spawns >= 2, "further safe entry");
        var run = _session;
        var original = Bytes(LocalJsonSaveStore.RunFileName);
        Move(Vector2.zero);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return null;
        Assert.IsFalse(run.IsRunning);
        Assert.AreEqual(0, run.State.ArenaWarnings);
        Assert.AreEqual(0, pool.Count);
        Assert.AreEqual(original, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.AreEqual(0, _legacy);
        yield return Launch("ranger");
        Assert.AreEqual(1, State.StageIndex);
        Assert.AreEqual(0L, State.ArenaTotals.Kills);
        Assert.AreEqual(1, _scope.Resolve<ArenaPool>().Count);
        yield return WaitFor(() => State.ArenaWarnings > 0, "fresh warning before Home");
        var checkpoint = Bytes(LocalJsonSaveStore.RunFileName);
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var driver = new AxeMasterCampaignDriver();
        var pause = driver.InScene<PausePresenter>();
        pause.Open();
        driver.Read<PausePresenter, UnityEngine.UI.Button>(pause, "_quit").onClick.Invoke();
        yield return WaitFor(MenuReady, "Home during warning");
        Assert.IsFalse(_session.IsRunning);
        Assert.AreEqual(0, State.ArenaWarnings);
        Assert.AreEqual(checkpoint, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(0, _legacy);
    }

    [UnityTest]
    public IEnumerator LethalHostileHitFreezesAndLeavesBothSlotsAlone()
    {
        yield return Launch("ranger");
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var stage = Bytes(LocalJsonSaveStore.RunFileName);
        var camera = Camera.main;
        camera.aspect = 16f / 9;
        var combat = new AxeMasterCampaignDriver().Read<RunState, PlayerCombat>(State, "Combat", true);
        Time.captureDeltaTime = .05f;
        combat.ApplyDamage(State.PlayerHp - 1, State.Time);
        while (_session.IsRunning && State.Time < 20)
        {
            Move(Vector2.right);
            yield return null;
        }
        Assert.IsFalse(_session.IsRunning);
        Assert.AreEqual(0, State.PlayerHp);
        Assert.AreEqual((1, 0, 0, 0), (_ends, _clears, _legacy, State.ArenaWarnings));
        var end = State.ArenaTotals;
        _session.End();
        for (int i = 0; i < 12; i++)
            yield return null;
        Capture(camera, "death");
        Debug.Log($"AR12 death t={State.Time:F3} kills={end.Kills} damage={end.Damage} arrivals={_spawns}");
        Assert.AreEqual(end, State.ArenaTotals);
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.IsFalse(File.Exists(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName)));
    }
}
#endif
