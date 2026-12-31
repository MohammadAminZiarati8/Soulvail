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
using Soulvail.Core.Progression;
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
    private float _earned, _previous;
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
        _earned = _previous = 0;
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
        Assert.AreEqual((1, 0f, 0, 0), (State.Level, State.Xp, State.SkillPoints, State.TakenNodeCount));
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
        hub.Subscribe<XpChanged>(e => _earned += e.Gained);
        hub.Subscribe<ArenaRestStarted>(e => Debug.Log($"AR13 {State.CharacterId} rest={e.PreviewWave} " +
            $"seconds={e.Seconds} elapsed={State.ArenaTotals.Elapsed:F3} combat={State.ArenaCombatSeconds:F3} " +
            $"HP={State.PlayerHp:F1} flow={State.FlowPoints}/{State.TranceRemaining} volley={State.VolleyShotsTowardNext}"));
        hub.Subscribe<ArenaWaveStarted>(e =>
        {
            _peak = 0;
            _starts++;
            Debug.Log($"AR13 {State.CharacterId} wave={e.Wave} {State.ArenaObjective} start={State.Time:F3}");
        });
        hub.Subscribe<ArenaWaveCleared>(e =>
        {
            _clears++;
            Debug.Log($"AR13 {State.CharacterId} clear={e.Wave} time={State.Time:F3} peak={_peak} " +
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
        float hpBase = State.PlayerMaxHp;
        float damageBase = combat.Weapon.Damage.Base;
        hub.Subscribe<ArenaWaveCleared>(e =>
        {
            int levels = State.Level - 1;
            Debug.Log($"AR14 opening {hero} w={e.Wave} xp={_earned - _previous}/{_earned} " +
                $"level={State.Level} carry={State.Xp:R} bank={State.SkillPoints} spent={State.TakenNodeCount} " +
                $"hp={State.PlayerHp:F3}/{State.PlayerMaxHp:F3} weapon={damageBase}/{combat.Weapon.Damage.Value:F4} " +
                $"elapsed={State.ArenaTotals.Elapsed:F3} combat={State.ArenaCombatSeconds:F3} path={State.IsPathChoiceOpen}");
            Assert.AreEqual(new[] { 81, 130, 313, 475 }[e.Wave - 1], _earned - _previous);
            Assert.AreEqual(new[] { 3, 5, 8, 11 }[e.Wave - 1], State.Level);
            Assert.AreEqual(e.Wave == 4, State.IsPathChoiceOpen);
            Assert.AreEqual(levels, State.SkillPoints + State.TakenNodeCount);
            Assert.AreEqual(hpBase * (1 + levels * .03f), State.PlayerMaxHp, .001f);
            _previous = _earned;
        });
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
        bool admitted = false;
        bool progression = false;
        int rests = 0;
        int retirements = 0;
        hub.Subscribe<ArenaWorldRetired>(_ => retirements++);
        int previous = 0;
        float nextTap = 0;
        var catalog = Root().Resolve<ContentCatalog>();
        catalog.TryGetTreeFor(State.CharacterId, out var tree);
        var branch = tree.Branches[1];
        int tier = 1;
        while (_session.IsRunning && _clears < 4 && State.Time < 240)
        {
            Assert.AreSame(floor, pool.Active);
            Assert.AreSame(camera, Camera.main);
            Assert.AreEqual(1, State.StageIndex);
            Assert.AreEqual(1, pool.Count);
            var active = ObserveEnemies(enemies, combat.Targeter.CurrentTargetId);
            _peak = Math.Max(_peak, active.count);
            if (State.ArenaPhase == ArenaRunPhase.Rest)
                Assert.AreEqual(_previous, _earned);
            if (!progression && State.Level >= 5 && active.count > 1)
            {
                BondG5Tests.Capture(reader.InScene<SkillArc>(), hero + "-opening", State, true);
                progression = true;
            }
            if (!sampled && State.Time >= 6)
            {
                Debug.Log($"AR13 {hero} normal t={State.Time:F3} living={active.count} pos={player.Position} " +
                    $"attacks={attacks} tells={tells} damage={_damage:F2} hurt={hurt:F2}");
                sampled = true;
                Time.captureDeltaTime = .05f;
            }
            if (!fight && active.count >= 3 && attacks > 0)
            {
                Capture(camera, hero + "-fight");
                fight = true;
            }
            if (State.ArenaPhase == ArenaRunPhase.Rest && rests < State.ArenaWave)
            {
                rests++;
                Assert.AreEqual(rests, retirements);
                Assert.AreEqual(rests + 1, State.ArenaPreviewWave);
                Assert.AreEqual(0, _marks.Count);
                AssertClean(combat);
                if (rests == 1)
                    Capture(camera, hero + "-rest");
            }
            if (!change && State.ArenaWave == 2 && State.ArenaWarnings > 0)
            {
                Capture(camera, hero + "-transition");
                change = true;
            }
            if (!admitted && State.ArenaWave == 2 && active.count > 0 && combat.Targeter.CurrentTargetId > 5)
            {
                Capture(camera, hero + "-admitted");
                admitted = true;
            }
            if (!mixed && State.ArenaWave == 4 && active.count >= 3 &&
                active.mixed && active.nearest.Blackboard.DistanceToPlayer < 5)
            {
                Capture(camera, hero + "-mixed");
                mixed = true;
            }
            if (State.ArenaPhase == ArenaRunPhase.Combat && State.PlayerHpFraction < .35f)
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
                        Debug.Log($"AR13 {hero} manual {id}");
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
                Debug.Log($"AR13 {hero} t={State.Time} wave={State.ArenaWave} left={State.EnemiesLeft} " +
                    $"position={player.Position} deaths={_kills} attacks={attacks} active={active.count}");
            }
            yield return null;
        }
        var t = State.ArenaTotals;
        Debug.Log($"AR13 {hero} end={State.Time:F3} reached={t.Reached} cleared={t.Cleared} kills={t.Kills} " +
            $"damage={t.Damage:F4} hurt={hurt:F2} healAssist={assist:F2} attacks={attacks} arrows={arrows} " +
            $"axe={outbound}/{back} bites={bites} flow={flow} manual={manual} tells={tells}");
        Assert.IsTrue(admitted);
        Assert.IsTrue(progression);
        Assert.AreEqual((999f, 11, default(ContentId)), (_earned, State.Level, State.PathId));
        Assert.AreEqual((3, 4), (rests, retirements));
        Assert.AreEqual(7.5f, t.Elapsed - State.ArenaCombatSeconds, .001f);
        Assert.AreEqual(((ArenaRunPhase?)ArenaRunPhase.Rest, 5, ArenaObjective.Boss, 2.5f),
            (State.ArenaPhase, State.ArenaPreviewWave, State.ArenaObjective, State.ArenaRestRemaining));
        Assert.IsTrue(_scope.Resolve<RunTicker>().FinishPractice(true));
        Assert.AreEqual((1, 4, 4, 28, 28, 1, 0), (_floors, _starts, _clears, _spawns, _kills, _ends, _legacy));
        Assert.AreEqual(ArenaOutcome.Finish, State.ArenaOutcome);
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

    private static readonly string[] Paths =
    {
        "ranger.marksman", "ranger.skirmisher", "ranger.echo-archer",
        "packleader", "axe-master", "soul-bond", "bladedancer"
    };

    [UnityTest, Timeout(120000)]
    public IEnumerator ControlledPath([ValueSource(nameof(Paths))] string name)
    {
        var catalogId = new ContentId("path." + name);
        string hero = name.StartsWith("ranger.", StringComparison.Ordinal) ? "ranger" :
            name == "bladedancer" ? "dervish" : "beastmaster";
        yield return Launch(hero);
        Time.captureDeltaTime = .05f;
        var driver = new AxeMasterCampaignDriver();
        driver.AttachToRun(_session);
        var stage = Bytes(LocalJsonSaveStore.RunFileName);
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var catalog = Root().Resolve<ContentCatalog>();
        var path = catalog.Path(catalogId);
        Assert.IsTrue(catalog.TryGetTreeFor(State.CharacterId, out var tree));
        int index = State.Character.PathIds.ToList().IndexOf(catalogId);
        var tracker = driver.Read<RunState, LevelTracker>(State, "Progression", true);
        var enemies = driver.Enemies;
        var combat = driver.Combat;
        var panel = driver.InScene<TreeViewPresenter>();
        var cards = driver.Read<TreeViewPresenter, PathCardsView>(panel, "_pathCards");
        var bar = driver.InScene<XpBarView>();
        int choices = 0, levels = 0;
        var hub = _scope.Resolve<DomainEventHub>();
        hub.Subscribe<PathChosen>(_ => choices++);
        hub.Subscribe<LeveledUp>(_ => levels++);

        // The real fourth clear stops practice. Offset the first opening by 918 XP so
        // the five appointed kills cross the same gate with a real rest still ahead.
        tracker.Grant(918);
        yield return null;
        yield return WaitFor(() => State.Level == 10 && State.ArenaReleased == 5, "level ten and five appointments");
        driver.OpenTree();
        driver.Click(cards.Card(index), "preview locked path");
        yield return null;
        Assert.IsFalse(cards.ChooseEnabled);
        Assert.IsFalse(State.IsPathChoiceOpen);
        Assert.AreEqual(9, State.SkillPoints);
        BondG5Tests.CapturePanel(panel, name + "-locked", State, true);
        driver.CloseTree();
        driver.Resume();
        FinishBodies(enemies, combat);
        yield return WaitFor(() => State.ArenaPhase == ArenaRunPhase.Rest, "path gate on last death");
        Assert.AreEqual((11, 10, true, 999f), (State.Level, State.SkillPoints, State.IsPathChoiceOpen, _earned));
        var frozen = (State.Time, State.ArenaRestRemaining, State.PlayerHp, State.MovementSkillCooldownFraction);
        driver.OpenTree();
        driver.Click(cards.Card(index), "preview eligible path");
        yield return null;
        Assert.IsTrue(cards.ChooseEnabled);
        BondG5Tests.CapturePanel(panel, name + "-choice", State, true);
        driver.Click(driver.Read<PathCardsView, UnityEngine.UI.Button>(cards, "_choose"), "choose path");
        Assert.AreEqual((catalogId, 10, 0, 1), (State.PathId, State.SkillPoints, State.TakenNodeCount, choices));
        driver.Learn(path.Skills[0].Ranks, 1);
        Assert.AreEqual((9, 1), (State.SkillPoints, State.TakenNodeCount));
        yield return null;
        Assert.AreEqual(frozen, (State.Time, State.ArenaRestRemaining, State.PlayerHp, State.MovementSkillCooldownFraction));
        driver.CloseTree();
        driver.Resume();
        yield return WaitFor(() => State.ArenaWave == 2, "carry selection and rank");
        Assert.AreEqual((catalogId, 9, 1, 999f), (State.PathId, State.SkillPoints, State.TakenNodeCount, _earned));

        tracker.Grant(8939 - 999);
        yield return null;
        yield return null;
        Assert.AreEqual((30, 28, 29, true, 1f), (State.Level, State.SkillPoints, levels, bar.ShowsMax, bar.Fraction));
        driver.OpenTree();
        foreach (var branch in tree.Branches)
            driver.Learn(branch, branch.TierCount);
        var first = path.Skills[0].Ranks;
        var detail = driver.Read<TreeViewPresenter, TreeDetailCard>(panel, "_card");
        driver.Click(driver.Read<TreeNodeButton, UnityEngine.UI.Button>(driver.TreeRow(first.Tier(1)[0]), "_button"),
            "inspect first skill again");
        for (int rank = 2; rank <= first.TierCount; rank++)
            driver.Click(driver.Read<TreeDetailCard, UnityEngine.UI.Button>(detail, "_learn"), "upgrade first skill");
        foreach (var skill in path.Skills.Skip(1))
            driver.Learn(skill.Ranks, skill.Ranks.TierCount);
        Assert.AreEqual((0, 29), (State.SkillPoints, State.TakenNodeCount));
        yield return null;
        BondG5Tests.CapturePanel(panel, name + "-ranks", State, true);
        driver.CloseTree();
        driver.OpenSkills();
        var active = Enumerable.Range(0, State.OwnedActiveCount).Select(State.SkillIdAt).ToArray();
        var manual = active.First(id => path.TryLocate(id, out _, out _));
        driver.SkillToggle(manual).isOn = false;
        Assert.AreEqual(manual, State.ManualSlotAt(0));
        Assert.IsTrue(active.Any(State.IsAutoCast));
        yield return null;
        BondG5Tests.CapturePanel(driver.InScene<SkillsPresenter>(), name + "-skills", State, true);
        driver.CloseSkills();
        var casts = new System.Collections.Generic.HashSet<ContentId>();
        hub.Subscribe<SkillCast>(e => casts.Add(e.SkillId));
        driver.Resume();
        Move(Vector2.right, true);
        yield return null;
        Move(Vector2.zero);
        float deadline = State.Time + 30;
        bool captured = false;
        while (_session.IsRunning && State.Time < deadline)
        {
            var group = ObserveEnemies(enemies, combat.Targeter.CurrentTargetId);
            Vector2 stick = Vector2.zero;
            if (group.count > 0)
            {
                var delta = group.target.Position - State.PlayerPosition;
                if (delta.Length() > (hero == "dervish" ? 1.4f : 4f))
                    stick = new Vector2(delta.X, delta.Z).normalized;
                if (State.Time % .5f < .051f)
                    driver.ArcPress(manual, false);
                if (!captured && State.ArenaTotals.Damage > 180)
                {
                    BondG5Tests.Capture(driver.InScene<SkillArc>(), name + "-max", State, true);
                    captured = true;
                }
            }
            Move(stick);
            if (captured && State.ArenaWave == 2 && State.ArenaPhase == ArenaRunPhase.Rest)
                break;
            yield return null;
        }
        Debug.Log($"AR14 controlled {name} bank={State.SkillPoints} taken={State.TakenNodeCount} " +
            $"hp={State.PlayerHp}/{State.PlayerMaxHp} weapon={combat.Weapon.Damage.Value} manual={manual} " +
            $"active={string.Join(",", active.Select(id => id.Value))} casts={string.Join(",", casts.Select(id => id.Value))} " +
            $"kills={State.ArenaTotals.Kills} damage={State.ArenaTotals.Damage} t={State.Time:F3}");
        Assert.IsTrue(captured);
        Assert.IsTrue(casts.Any(id => path.TryLocate(id, out _, out _)));
        Assert.Greater(State.ArenaTotals.Kills, 5);
        Assert.AreEqual((30, 0f, 0, 29, 8939f, 29, 1, 0),
            (State.Level, State.Xp, State.SkillPoints, State.TakenNodeCount, _earned, levels, choices, _legacy));
        Assert.AreEqual(manual, State.ManualSlotAt(0));
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.IsFalse(File.Exists(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName)));
    }

    private void AssertClean(PlayerCombat combat)
    {
        Assert.AreEqual((0, 0, 0, 0), (_scope.Resolve<EnemyViews>().Count,
            _scope.Resolve<ProjectileViews>().Count, _scope.Resolve<ProjectileViews>().ImpactCount,
            _scope.Resolve<TelegraphRings>().Count));
        Assert.AreEqual((-1, -1), (combat.Targeter.CurrentTargetId, combat.Targeter.FocusedTargetId));
        Assert.IsTrue(State.InFlightAxes.IsEmpty && State.InFlightCrescents.IsEmpty && State.InFlightGlobs.IsEmpty);
        Assert.AreEqual(0, State.ArenaWarnings);
        var reader = new AxeMasterCampaignDriver();
        if (combat.Crescents != null)
        {
            var pool = reader.InScene<CrescentWaveViews>();
            var meshes = reader.Read<CrescentWaveViews, MeshFilter[]>(pool, "_pool");
            Assert.IsFalse(meshes.Any(mesh => mesh.gameObject.activeSelf));
        }
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var axe in root.GetComponentsInChildren<AxeView>(true))
                Assert.That(axe.Id == 0 && !axe.gameObject.activeSelf);
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator MovingRestsAndHome([ValueSource(nameof(Heroes))] string hero)
    {
        yield return Launch(hero);
        var stage = Bytes(LocalJsonSaveStore.RunFileName);
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var driver = new AxeMasterCampaignDriver();
        var pause = driver.InScene<PausePresenter>();
        var skills = driver.InScene<SkillsPresenter>();
        var tree = driver.InScene<TreeViewPresenter>();
        var gate = _scope.Resolve<RunPause>();
        var scene = LifetimeScope.Find<RunScope>();
        var player = _scope.Resolve<PlayerView>();
        var floor = _scope.Resolve<ArenaPool>().Active;
        var camera = Camera.main;
        camera.aspect = 16f / 9;
        var combat = driver.Read<RunState, PlayerCombat>(State, "Combat", true);
        var enemies = driver.Read<RunState, EnemySystem>(State, "Enemies", true);
        var shots = driver.Read<RunState, ProjectileSystem>(State, "Projectiles", true);
        var hub = _scope.Resolve<DomainEventHub>();
        var pet = hero == "beastmaster" ? _scope.Resolve<PetViews>().Active.Single() : null;
        int retired = 0, shades = 0, catches = 0;
        hub.Subscribe<AxeCaught>(_ => catches++);
        hub.Subscribe<ArenaWorldRetired>(_ => retired++);
        hub.Subscribe<ShadeLoosed>(_ => shades++);
        int subscriptions = hub.SubscriberCount<ArenaWorldRetired>();
        var echo = driver.Read<RunSession, ShadeSystem>(_session, "_shades");

        var views = _scope.Resolve<ProjectileViews>();
        int poolSize = 0;
        int retiredShot = 0;
        for (int wave = 1; wave <= 3; wave++)
        {
            // Normal speed on the first boundary. Later groups still wait for
            // production placement, telegraphs and stagger before the assisted clear.
            if (wave > 1)
                Time.captureDeltaTime = .05f;
            Move(Vector2.zero);
            float limit = State.Time + 25;
            while (State.Time < limit && State.ArenaReleased < State.ArenaArrivals.Length)
            {
                if (wave > 1)
                    FinishBodies(enemies, combat);
                yield return null;
            }
            Assert.AreEqual(State.ArenaArrivals.Length, State.ArenaReleased);
            var held = player.Position.x > 0 ? Vector2.left : Vector2.right;
            Move(held);
            yield return null;
            yield return null;
            if (wave == 1 && hero == "ranger")
            {
                echo.Spawn(ShadeKind.Image, State.PlayerPosition + System.Numerics.Vector3.UnitX,
                    State.Time, 9f, .5f);
                yield return null;
            }
            if (wave == 1 && hero == "beastmaster")
            {
                var axes = driver.Read<PlayerCombat, AxeSystem>(combat, "Axes", true);
                if (State.InFlightAxes.IsEmpty)
                    Assert.IsTrue(axes.TryThrow(State.PlayerPosition,
                        State.PlayerPosition + System.Numerics.Vector3.UnitZ, 1, State.Time));
                yield return WaitFor(() => !State.InFlightAxes.IsEmpty && State.InFlightAxes[0].Pass == AxePass.Back,
                    "return before cleanup");
            }
            int caught = catches;
            // A long-lived hostile shot must vanish before the next body can rent a view.
            var id = shots.Fire(new Projectile(new ContentId("enemy.pitcher"), 1,
                State.PlayerPosition + System.Numerics.Vector3.UnitZ * 5, State.PlayerPosition,
                1f, .3f, 90, ShotSide.AtPlayer), State.Time);
            Assert.Greater(views.Count, 0);
            if (retiredShot != 0)
            {
                int live = views.Count;
                Assert.Greater(id, retiredShot);
                hub.Publish(new ProjectileImpacted(retiredShot, default, true));
                Assert.AreEqual(live, views.Count);
            }
            retiredShot = id;
            if (wave == 1)
                Capture(camera, hero + "-incoming");
            var before = player.Position;
            FinishBodies(enemies, combat);
            yield return WaitFor(() => State.ArenaPhase == ArenaRunPhase.Rest, "living clear");
            Assert.AreEqual(wave, retired);
            Assert.AreEqual(wave, _clears);
            Assert.Greater((player.Position.x - before.x) * held.x, 0);
            AssertClean(combat);
            Assert.AreEqual(caught, catches);
            if (wave == 1)
                poolSize = views.PooledCount;
            else
                Assert.AreEqual(poolSize, views.PooledCount);
            if (wave == 3)
                break;

            var saved = (State.Time, State.ArenaTotals, State.ArenaRestRemaining, player.Position,
                State.MovementSkillCooldownFraction, State.PlayerHp);
            pause.Open();
            pause.OpenSkills();
            Assert.IsTrue(skills.IsOpen);
            pause.OpenTree();
            Assert.IsFalse(tree.IsOpen);
            Assert.Throws<InvalidOperationException>(() => gate.Pause(PauseReason.Tree));
            yield return null;
            skills.Close();
            pause.Close();
            tree.Open();
            Assert.IsTrue(tree.IsOpen);
            Assert.AreEqual(PauseReason.Tree, gate.Holder);
            yield return null;
            yield return null;
            Assert.AreEqual(saved, (State.Time, State.ArenaTotals, State.ArenaRestRemaining, player.Position,
                State.MovementSkillCooldownFraction, State.PlayerHp));
            tree.Close();
            yield return WaitFor(() => State.ArenaRestRemaining < 1.7f, "rest movement");
            Assert.Greater((player.Position.x - saved.Position.x) * held.x, 0);
            if (wave == 1)
            {
                Assert.Greater(_scope.Resolve<ThreatArrows>().Count, 0);
                Capture(camera, hero + "-moving");
            }
            if (pet != null)
                Assert.AreSame(pet, _scope.Resolve<PetViews>().Active.Single());
            if (hero == "ranger" && wave == 1)
                Assert.AreEqual(1, echo.Standing.Length);
            yield return WaitFor(() => State.ArenaRestRemaining <= .09f, "near expiry");
            Assert.AreEqual(wave, State.ArenaWave);
            var frozen = (State.Time, State.ArenaRestRemaining, player.Position);
            scene.SendMessage("OnApplicationPause", true);
            yield return null;
            yield return null;
            scene.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.AreEqual(frozen, (State.Time, State.ArenaRestRemaining, player.Position));
            yield return WaitFor(() => State.ArenaWave == wave + 1, "automatic admission");
            Assert.Greater((player.Position.x - frozen.Position.x) * held.x, 0);
            Assert.AreEqual(wave + 1, _starts);
            Assert.AreEqual(0, State.ArenaReleased);
            Assert.Greater(State.ArenaWarnings, 0);
            Assert.AreSame(floor, _scope.Resolve<ArenaPool>().Active);
            Assert.AreSame(camera, Camera.main);
            Assert.AreEqual(subscriptions, hub.SubscriberCount<ArenaWorldRetired>());
            var t = State.ArenaTotals;
            Assert.AreEqual((saved.ArenaTotals.Kills, saved.ArenaTotals.Damage, saved.PlayerHp),
                (t.Kills, t.Damage, State.PlayerHp));
            Assert.That(t.Elapsed - saved.ArenaTotals.Elapsed, Is.InRange(2.4998f, 2.5501f));
            gate.Pause(PauseReason.Menu);
            yield return null;
            Assert.AreEqual(t, State.ArenaTotals);
            gate.Resume(PauseReason.Menu);
            Assert.AreEqual(0, views.Count);
            Debug.Log($"AR13 moving {hero} wave={wave} elapsed={t.Elapsed:F4} dt={t.Elapsed - saved.ArenaTotals.Elapsed:F4} " +
                $"x={before.x:F2}/{saved.Position.x:F2}/{player.Position.x:F2} hp={State.PlayerHp} kills={t.Kills} subs={subscriptions}");
        }
        Debug.Log($"AR13 {hero} forced retired={retired} shadeShots={shades} pool={poolSize} catches={catches}");
        Move(Vector2.zero);
        pause.Open();
        driver.Read<PausePresenter, UnityEngine.UI.Button>(pause, "_quit").onClick.Invoke();
        yield return WaitFor(MenuReady, "Home during rest");
        Assert.IsFalse(_session.IsRunning);
        Assert.AreEqual((1, 0, 1, 3), (_floors, _legacy, _ends, retired));
        Assert.AreEqual(0, hub.SubscriberCount<ArenaWorldRetired>());
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.IsFalse(File.Exists(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName)));
    }

    private void FinishBodies(EnemySystem enemies, PlayerCombat combat)
    {
        foreach (var a in enemies.Registry.Alive)
            if (a.IsAlive)
                enemies.ApplyDamage(a.Id, 10000, State.Time, combat);
    }

    [UnityTest]
    public IEnumerator UnloadRequestedInsideRecovery()
    {
        yield return Launch("ranger");
        Time.captureDeltaTime = .05f;
        var stage = Bytes(LocalJsonSaveStore.RunFileName);
        var profile = Bytes(LocalJsonSaveStore.ProfileFileName);
        var driver = new AxeMasterCampaignDriver();
        var pool = _scope.Resolve<ArenaPool>();
        var combat = driver.Read<RunState, PlayerCombat>(State, "Combat", true);
        var enemies = driver.Read<RunState, EnemySystem>(State, "Enemies", true);
        var hub = _scope.Resolve<DomainEventHub>();
        AsyncOperation load = null;
        hub.Subscribe<ArenaWorldRetired>(_ =>
        {
            Assert.IsNull(load);
            load = SceneManager.LoadSceneAsync(SceneLoader.Menu);
        });
        yield return WaitFor(() => State.ArenaReleased == 5, "last release");
        FinishBodies(enemies, combat);
        yield return WaitFor(MenuReady, "unload at retirement");
        Assert.IsNotNull(load);
        Assert.AreEqual((1, 1, 1, 0, 0), (_starts, _clears, _ends, _legacy, pool.Count));
        Assert.AreEqual(0, hub.SubscriberCount<ArenaWorldRetired>());
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
    }

    [UnityTest]
    public IEnumerator ArenaRentalClockFollowsMenuSkillsTreeAndSuspension()
    {
        yield return Launch("ranger");
        Time.captureDeltaTime = .025f;
        var ui = new AxeMasterCampaignDriver();
        var pause = ui.InScene<PausePresenter>();
        var tree = ui.InScene<TreeViewPresenter>();
        var skills = ui.InScene<SkillsPresenter>();
        var enemies = ui.Read<RunState, EnemySystem>(State, "Enemies", true);
        ui.Read<RunState, PlayerCombat>(State, "Combat", true).Weapon.FireRate.Base = 0;
        yield return WaitFor(() => State.ArenaReleased > 0, "active ordinal");
        Assert.True(enemies.Registry.TryGet(State.ArenaEnemyId(1), out var actor));
        yield return null;
        var before = actor.ArenaBinding.Value;
        Assert.Positive(before.ActiveSeconds);
        Assert.IsNull(before.Modifier);
        pause.Open();
        yield return null;
        Assert.AreEqual(before, actor.ArenaBinding);
        pause.OpenSkills();
        yield return null;
        Assert.True(skills.IsOpen);
        Assert.AreEqual(before, actor.ArenaBinding);
        skills.Close();
        pause.Close();
        tree.Open();
        yield return null;
        Assert.True(tree.IsOpen);
        Assert.AreEqual(before, actor.ArenaBinding);
        tree.Close();
        var scene = LifetimeScope.Find<RunScope>();
        scene.SendMessage("OnApplicationPause", true);
        yield return null;
        yield return null;
        Assert.AreEqual(before, actor.ArenaBinding);
        scene.SendMessage("OnApplicationPause", false);
        for (int i = 0; i < 10 && actor.ArenaBinding.Value.ActiveSeconds == before.ActiveSeconds; i++)
            yield return null;
        Assert.AreEqual(.025, actor.ArenaBinding.Value.ActiveSeconds - before.ActiveSeconds, .00001);
        yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
        Assert.IsFalse(_session.IsRunning);
        Assert.IsNull(actor.ArenaBinding);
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
        Debug.Log($"AR13 Hound {marked.Key} {marked.Value} -> {replacement} time={State.Time:F3}");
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
        Debug.Log($"AR13 death t={State.Time:F3} kills={end.Kills} damage={end.Damage} arrivals={_spawns}");
        Assert.AreEqual(end, State.ArenaTotals);
        Assert.AreEqual(profile, Bytes(LocalJsonSaveStore.ProfileFileName));
        Assert.AreEqual(stage, Bytes(LocalJsonSaveStore.RunFileName));
        Assert.IsFalse(File.Exists(Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.ArenaFileName)));
    }
}
#endif
