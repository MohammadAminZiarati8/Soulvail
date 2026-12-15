using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using AxeStormHandler = Soulvail.Core.Effects.AxeStormHandler;
using static Soulvail.Tests.PlayMode.Support.AxeMasterCampaignDriver;
#if UNITY_EDITOR
using UnityEditorInternal;
#endif

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class AxeMasterPoolStressTests
{
    private const int StartStage = 26;
    private const int DenseTargets = 8;
    private const int Cycles = 3;
    private const float CombatSeconds = 9f;
    private static readonly ContentId Packleader = new("path.packleader");
    private static readonly ContentId Husk = new("enemy.husk");
    private static readonly ContentId RhythmId = new(BattleRhythm.StatusKey);
    private static readonly ContentId StormId = new(AxeStormHandler.StatusKey);

    private AxeMasterCampaignDriver _game;
    private Gamepad _pad;
    private GameObject _cover;

    [UnityTearDown]
    public IEnumerator LeaveRun()
    {
        if (_pad != null && _pad.added)
            InputSystem.RemoveDevice(_pad);
        if (_cover != null)
            UnityEngine.Object.Destroy(_cover);
        if (SceneManager.GetActiveScene().name == SceneLoader.Run)
        {
            SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return _game.Until(() => SceneManager.GetActiveScene().name == SceneLoader.Menu,
                "dispose the profiled RunScope");
        }
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator PackleaderBaseline() => ProfileBuild(Packleader);

    [UnityTest]
    public IEnumerator MaximumRankAxeMaster() => ProfileBuild(AxeMaster);

    private IEnumerator ProfileBuild(ContentId pathId)
    {
        bool rankedAxes = pathId == AxeMaster;
        _game = new AxeMasterCampaignDriver();
        _pad = InputSystem.AddDevice<Gamepad>();
        yield return _game.Boot(Jungle);
        yield return _game.TestStart(StartStage);
        var state = _game.State;
        var combat = _game.Combat;
        var player = _game.Resolve<PlayerView>();
        var timed = _game.Read<RunSession, TimedEffects>(_game.Run, "_timed");
        var director = _game.Read<RunSession, SpawnDirector>(_game.Run, "_director");
        var views = new PoolReadings(_game);
        _game.OpenTree();
        if (rankedAxes)
            _game.ChooseAxeMaster();
        else
            _game.Run.ChoosePath(pathId);
        Assert.That(state.PathId, Is.EqualTo(pathId));
        Assert.That(_game.Catalog.TryGetTreeFor(Beastmaster, out var tree), Is.True);
        var path = _game.Catalog.Path(pathId);
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
        {
            for (int rank = 1; rank <= branch.TierCount; rank++)
                _game.Run.TakeNode(branch.Tier(rank)[0]);
        }
        Assert.That(state.TakenNodeCount, Is.EqualTo(9 + path.NodeCount));
        if (rankedAxes)
        {
            Assert.That(path.NodeCount, Is.EqualTo(20));
            Assert.That(state.SkillPoints, Is.Zero);
            Assert.That(state.SkillCooldownSeconds(SkillIndex(Hurl)), Is.EqualTo(8f));
            Assert.That(state.SkillCooldownSeconds(SkillIndex(Whirl)), Is.EqualTo(9f));
            Assert.That(state.SkillCooldownSeconds(SkillIndex(Storm)), Is.EqualTo(30f));
            _game.Run.SetAutoCast(Hurl, false);
            _game.Run.SetAutoCast(Whirl, false);
            _game.Run.SetAutoCast(Storm, false);
        }
        _game.CloseTree();
        _game.Resume();
        combat.Health.SetExternalInvulnerable(true);
        yield return _game.Until(() => !_game.InScene<PathLookView>().IsShimmering, "finish the specialization shimmer");

        int baseModifiers = combat.Weapon.FireRate.ModifierCount;
        int baseTimers = timed.Count;
        int hits = 0, earlyTurns = 0, hurlHits = 0, pulses = 0, lateHits = 0;
        int lastLaunch = 0, retiredLaunch = 0;
        bool hurlLaunchedInRoom = false;
        bool clearedDuringOverlap = false;
        var passedEnemies = new HashSet<int>(_game.Enemies.Registry.Capacity);
        var roomEnemies = new HashSet<int>(_game.Enemies.Registry.Capacity);
        var currentLaunches = new Dictionary<int, System.Numerics.Vector3>(AxeSystem.MaxCarry);
        using var onSpawn = _game.Hub.Subscribe<EnemySpawned>(evt =>
        {
            // The stage advance clears the registry and its ID counter. This ID belongs to
            // the new spawn from here on, even if the previous room used the same number.
            passedEnemies.Remove(evt.Id);
            roomEnemies.Add(evt.Id);
        });
        using var onThrow = _game.Hub.Subscribe<AxeThrown>(evt =>
        {
            lastLaunch = evt.Id;
            currentLaunches[evt.Id] = evt.TurnPoint;
        });
        using var onCatch = _game.Hub.Subscribe<AxeCaught>(evt => currentLaunches.Remove(evt.Id));
        using var onTurn = _game.Hub.Subscribe<AxeTurned>(evt =>
        {
            if (currentLaunches.TryGetValue(evt.Id, out var turn) &&
                System.Numerics.Vector3.Distance(turn, evt.Position) > 0.1f)
                earlyTurns++;
        });
        using var onPair = _game.Hub.Subscribe<AxeHit>(evt =>
        {
            hits++;
            if (evt.Id <= retiredLaunch)
                lateHits++;
        });
        using var onHurlPhase = _game.Hub.Subscribe<HurlPhaseChanged>(evt =>
        {
            if (evt.Flight.Phase == HurlPhase.Outbound)
                hurlLaunchedInRoom = true;
        });
        using var onHurl = _game.Hub.Subscribe<HurlHit>(_ =>
        {
            hurlHits++;
            if (!hurlLaunchedInRoom)
                lateHits++;
        });
        using var onPulse = _game.Hub.Subscribe<HurlPulsed>(_ => pulses++);
        using var onClear = _game.Hub.Subscribe<StageCleared>(evt =>
        {
            clearedDuringOverlap = state.AxeStorm.Active && state.WhirlingAxes.IsActive &&
                state.HurlFlight.Phase != HurlPhase.Idle && TryStatus(RhythmId, out _);
            retiredLaunch = lastLaunch;
            hurlLaunchedInRoom = false;
            passedEnemies.Clear();
            passedEnemies.UnionWith(roomEnemies);
            roomEnemies.Clear();
            currentLaunches.Clear();
        });
        using var onDamage = _game.Hub.Subscribe<EnemyDamaged>(evt =>
        {
            if (passedEnemies.Contains(evt.Id))
                lateHits++;
        });

        string label = rankedAxes ? "AxeMaster" : "Packleader";
        for (int cycle = 0; cycle < Cycles; cycle++)
        {
            int stage = StartStage + cycle;
            bool interrupt = cycle == Cycles - 1;
            yield return _game.Until(() => state.EnemyCount > 0, $"spawn room {stage}", 20f);
            // Leave the final authored arrivals standing. The stress targets alone do not gate
            // the director's waves, so keep those arrivals alive until we request the clear.
            yield return _game.ShortenEncounter(() => director.Unspawned == 0);
            ProtectFinalWave();

            var origin = _game.Resolve<ArenaPool>().Active.PlayerStart;
            player.Teleport(origin);
            PrepareCrowd(origin);
            int startHits = hits, startTurns = earlyTurns, startHurl = hurlHits, startPulses = pulses;
            yield return _game.Until(() => hits > startHits && earlyTurns > startTurns &&
                state.InFlightAxes.Length == AxeSystem.MaxCarry && state.InFlightAxes[0].Pass == AxePass.Out,
                "warm and intercept an ordinary pair");
            views.AssertPairAndHands(AxeSystem.MaxCarry, 0);

            // The first complete encounter warms the real views, status text and both builds.
            // Equivalent windows start with an airborne pair and the same crowd and motion.
            using var profile = new FrameProfile(label, cycle + 1, capture: cycle > 0);
            float start = state.Time;
            if (rankedAxes)
            {
                _game.Run.CastSkillNow(Storm);
                _game.Run.CastSkillNow(Hurl);
                yield return null;
                Assert.That(state.HurlFlight.Phase, Is.Not.EqualTo(HurlPhase.Idle));
                Assert.That(views.Hurl.gameObject.activeSelf, Is.True);
                views.AssertPairAndHands(AxeSystem.MaxCarry, 0);
                _game.Run.CastSkillNow(Whirl);
            }
            else
                _game.Run.CastSkillNow(Pounce);

            var position = player.Position;
            Push(Vector2.left);
            var fragileIds = new List<int>(3);
            foreach (var offset in new[] { -0.5f, 0.5f, 0f })
                fragileIds.Add(SpawnHusk(origin + new Vector3(offset, 0f, 0.9f), 1f));

            yield return SampleUntil(profile, () => state.Time >= start + 0.22f, "move during combat");
            Push(Vector2.zero);
            Assert.That(Vector3.Distance(player.Position, position), Is.GreaterThan(0.1f));

            if (rankedAxes)
            {
                yield return SampleUntil(profile, () => TryStatus(RhythmId, out _) && pulses > startPulses,
                    "overlap a confirmed axe kill with Hurl and Storm", 3f);
                Assert.That(state.WhirlingAxes.IsActive, Is.True);
                Assert.That(state.WhirlingAxes.Position.X, Is.LessThan(position.x - 0.1f));
                Assert.That(state.AxeStorm.Active, Is.True);
                Assert.That(state.HurlFlight.Phase, Is.EqualTo(HurlPhase.Spin));
                Assert.That(hurlHits, Is.GreaterThan(startHurl));
                Assert.That(pulses, Is.GreaterThan(startPulses));
                Assert.That(TryStatus(RhythmId, out var rhythm), Is.True);
                Assert.That(fragileIds.Any(id => !state.IsEnemyAlive(id)), Is.True,
                    "A nearby target must disappear while the attacks are active.");
                Assert.That(rhythm.Stacks, Is.InRange(1, 5));
                Assert.That(rhythm.Remaining, Is.InRange(0.01f, 3f));
                Assert.That(TryStatus(StormId, out var storm), Is.True);
                Assert.That(storm.Remaining, Is.InRange(6f, 8f));
                views.AssertPeak();
                Assert.That(combat.Weapon.FireRate.ModifierCount, Is.EqualTo(baseModifiers + 2));
                Assert.That(timed.Count, Is.EqualTo(baseTimers + 1));
                float earlier = storm.Remaining;
                float sweep = views.Status.Sweep(StatusIndex(StormId)).fillAmount;
                profile.TraceBriefly("overlap");
                yield return SampleUntil(profile, () => state.Time >= start + 1.15f, "watch the HUD countdown");
                Assert.That(TryStatus(StormId, out storm), Is.True);
                Assert.That(storm.Remaining, Is.LessThan(earlier));
                Assert.That(views.Status.Sweep(StatusIndex(StormId)).fillAmount, Is.LessThan(sweep));
                TestContext.WriteLine($"{label} room {stage} peak: ordinary 0/{AxeSystem.Capacity}, " +
                    $"Hurl 1/1, emitting spin trails 2/2, status cells 2/{StatusBoard.Capacity}, " +
                    $"temporary rate modifiers 2, timed effects +1, Rhythm {rhythm.Stacks} stacks");
            }

            if (!rankedAxes)
                profile.TraceBriefly("overlap");
            float until = start + (interrupt ? 1.2f : CombatSeconds);
            yield return SampleUntil(profile, () => state.Time >= until, "finish the combat window");
            Assert.That(_game.Run.IsRunning, Is.True);
            if (rankedAxes && !interrupt)
            {
                yield return SampleUntil(profile, () => !TryStatus(RhythmId, out _), "expire Battle Rhythm");
                AssertExpired(timed, baseTimers, baseModifiers);
                views.AssertExpiredVisuals();
                Assert.That(pulses - startPulses, Is.EqualTo(HurlEffectPulses));
            }
            if (rankedAxes && interrupt)
            {
                Assert.That(state.AxeStorm.Active, Is.True);
                Assert.That(state.WhirlingAxes.IsActive, Is.True);
                Assert.That(views.Hurl.gameObject.activeSelf, Is.True);
            }

            UnityEngine.Object.Destroy(_cover);
            // Here the real director, gate and scene adapters clear the room. Keep their work in
            // the trace and summarize those frames independently from steady combat.
            profile.EndTrace();
            profile.TraceBriefly("clear");
            yield return SampleUntil(profile, () => FinishRoom(stage + 1),
                $"clear room {stage}", transition: true);
            yield return null;
            views.AssertClean();
            if (rankedAxes)
            {
                AssertExpired(timed, baseTimers, baseModifiers);
                if (interrupt)
                    Assert.That(clearedDuringOverlap, Is.True, "The clear must interrupt all four live effects.");
            }
            if (rankedAxes && !interrupt)
            {
                profile.EndTrace();
                int stormIndex = SkillIndex(Storm);
                yield return _game.Until(() => state.IsSkillReady(stormIndex), "wait out ranked Storm cooldown", 40f);
            }
            _game.MoveToGate();
            yield return SampleUntil(profile, () => state.StageIndex == stage + 1,
                $"cross the gate from {stage}", transition: true);
            yield return null;
            views.AssertClean();
            Assert.That(lateHits, Is.Zero, "An attack or an enemy from a cleared room received a late hit.");
            profile.Report();
            TestContext.WriteLine($"{label} room {stage}: {hits - startHits} pair hits, " +
                $"{earlyTurns - startTurns} early turns, {hurlHits - startHurl} Hurl hits. " +
                $"After cleanup: 0/{AxeSystem.Capacity} ordinary, 0/1 Hurl, 0/2 spin trails, " +
                $"0/{StatusBoard.Capacity} status cells, {timed.Count - baseTimers} extra timers.");
        }

        var run = _game.Run;
        var hub = _game.Hub;
        yield return _game.Until(() => state.EnemyCount > 0, "spawn the disposal encounter");
        var finalOrigin = _game.Resolve<ArenaPool>().Active.PlayerStart;
        player.Teleport(finalOrigin);
        PrepareCrowd(finalOrigin);
        yield return _game.Until(() => state.InFlightAxes.Length == AxeSystem.MaxCarry,
            "launch a pair before disposing the run");
        views.AssertPairAndHands(AxeSystem.MaxCarry, 0);
        run.End();
        yield return null;
        views.AssertClean();
        SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return _game.Until(() => SceneManager.GetActiveScene().name == SceneLoader.Menu, "dispose the completed stress run");
        yield return null;
        views.AssertDestroyed();
        Assert.That(run.IsRunning, Is.False);
        Assert.Throws<ObjectDisposedException>(() => hub.Subscribe<AxeHit>(_ => { }));
        Assert.That(lateHits, Is.Zero);
    }

    private const int HurlEffectPulses = Soulvail.Core.Effects.Hurl.SpinHits;

    private void PrepareCrowd(Vector3 origin)
    {
        // A test-owned collider lets both builds exercise the real cover query each room.
        // The extra targets use the real registry, adapters and enemy view pool.
        _cover = new GameObject("Stress test cover") { layer = LayerMask.NameToLayer(ArenaView.CoverLayerName) };
        _cover.transform.position = origin + new Vector3(0f, 1f, 4f);
        _cover.AddComponent<BoxCollider>().size = new Vector3(8f, 2f, 0.25f);
        Physics.SyncTransforms();
        for (int i = 0; i < DenseTargets; i++)
            SpawnHusk(origin + new Vector3((i % 4 - 1.5f) * 0.65f, 0f, i < 4 ? 1.7f : 3.3f), 10000f);
    }

    private int SpawnHusk(Vector3 position, float hp)
    {
        var enemy = _game.Enemies.Spawn(Husk, new System.Numerics.Vector3(position.x, position.y, position.z));
        SetTargetHealth(enemy, hp);
        return enemy.Id;
    }

    private void ProtectFinalWave()
    {
        int living = 0;
        foreach (var enemy in _game.Enemies.Registry.Alive)
        {
            if (!enemy.IsAlive)
                continue;
            SetTargetHealth(enemy, 10000f);
            living++;
        }
        Assert.That(living, Is.Positive, "A final-wave enemy must keep the stage open.");
    }

    private static void SetTargetHealth(EnemyAgent enemy, float hp)
    {
        enemy.MoveSpeed.Base = 0f;
        enemy.ContactDamage.Base = 0f;
        enemy.Health.MaxHp.RemoveAll();
        enemy.Health.MaxHp.Base = hp;
        enemy.Health.Reset();
    }

    private bool FinishRoom(int nextStage)
    {
        if (_game.Saved.IsPresent && _game.Saved.Value.StageIndex == nextStage)
            return true;

        // These are non-boss rooms. Execute advances their normal death and wave accounting
        // without waiting for a frontal guard or temporary shield to accept a damage hit.
        // Take an ID snapshot because resolving one death can retire or summon other enemies.
        var registry = _game.Enemies.Registry;
        Span<int> targets = stackalloc int[registry.Capacity];
        int count = 0;
        foreach (var enemy in registry.Alive)
        {
            if (enemy.IsAlive)
                targets[count++] = enemy.Id;
        }
        for (int i = 0; i < count; i++)
            _game.Enemies.Execute(targets[i], _game.State.Time, _game.Combat);
        return false;
    }

    private IEnumerator SampleUntil(FrameProfile profile, Func<bool> done, string action,
        float timeout = 20f, bool transition = false)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!done())
        {
            if (Time.realtimeSinceStartup >= deadline || !_game.Run.IsRunning)
                Assert.Fail($"Could not {action}. {_game.Context}, {_game.Enemies.LivingCount()} living, " +
                    $"{_game.State.EnemiesLeft} remaining.");
            yield return null;
            if (transition)
                profile.SampleTransition();
            else
                profile.SampleCombat();
        }
    }

    private void Push(Vector2 stick) => InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick });

    private int SkillIndex(ContentId id)
    {
        for (int i = 0; i < _game.State.OwnedActiveCount; i++)
        {
            if (_game.State.SkillIdAt(i) == id)
                return i;
        }
        throw new InvalidOperationException($"Missing active {id}.");
    }

    private int StatusIndex(ContentId id)
    {
        for (int i = 0; i < _game.State.StatusCount; i++)
        {
            if (_game.State.StatusAt(i).Id == id)
                return i;
        }
        return -1;
    }

    private bool TryStatus(ContentId id, out StatusEntry entry)
    {
        int index = StatusIndex(id);
        entry = index < 0 ? default : _game.State.StatusAt(index);
        return index >= 0;
    }

    private void AssertExpired(TimedEffects timed, int baseTimers, int baseModifiers)
    {
        Assert.That(_game.State.AxeStorm.Active, Is.False);
        Assert.That(_game.State.WhirlingAxes.IsActive, Is.False);
        Assert.That(_game.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(TryStatus(StormId, out _), Is.False);
        Assert.That(TryStatus(RhythmId, out _), Is.False);
        Assert.That(timed.Count, Is.EqualTo(baseTimers));
        Assert.That(_game.Combat.Weapon.FireRate.ModifierCount, Is.EqualTo(baseModifiers));
    }

    private sealed class PoolReadings
    {
        private readonly GameObject _root;
        private readonly AxeView[] _pair;
        private readonly AxeSpinView _spin;
        private readonly TrailRenderer[] _spinTrails;
        private readonly TrailRenderer[] _flightTrails;
        private readonly GameObject[] _hands;
        private readonly GameObject[] _cells;
        internal HurlView Hurl { get; }
        internal StatusRow Status { get; }

        internal PoolReadings(AxeMasterCampaignDriver game)
        {
            _root = game.Read<AxeViews, GameObject>(game.Resolve<AxeViews>(), "_root");
            _pair = _root.GetComponentsInChildren<AxeView>(true);
            Hurl = _root.GetComponentInChildren<HurlView>(true);
            _spin = game.InScene<AxeSpinView>();
            _spinTrails = _spin.GetComponentsInChildren<TrailRenderer>(true)
                .Where(trail => trail.name == "Axe streak").ToArray();
            _flightTrails = _root.GetComponentsInChildren<TrailRenderer>(true);
            var animator = game.InScene<BeastmasterAnimatorView>();
            _hands = new[]
            {
                game.Read<BeastmasterAnimatorView, GameObject>(animator, "_leftAxe"),
                game.Read<BeastmasterAnimatorView, GameObject>(animator, "_rightAxe"),
            };
            Status = game.InScene<StatusRow>();
            _cells = Enumerable.Range(0, StatusBoard.Capacity).Select(i => Status.Rim(i).gameObject).ToArray();
            Assert.That(_pair, Has.Length.EqualTo(AxeSystem.Capacity));
            Assert.That(Hurl, Is.Not.Null);
            Assert.That(_spinTrails, Has.Length.EqualTo(2));
            Assert.That(_flightTrails, Has.Length.EqualTo(2 * AxeSystem.Capacity + 1));
            Assert.That(Status.transform.childCount, Is.EqualTo(StatusBoard.Capacity));
            TestContext.WriteLine($"Warm capacities: ordinary {_pair.Length}, Hurl 1, spin trails {_spinTrails.Length}, " +
                $"flight trails {_flightTrails.Length}, status cells {_cells.Length}.");
        }

        internal void AssertPairAndHands(int active, int hands)
        {
            Assert.That(_pair.Count(view => view.gameObject.activeSelf), Is.EqualTo(active));
            Assert.That(_pair.Count(view => view.Id != 0), Is.EqualTo(active));
            Assert.That(_hands.Count(hand => hand.activeSelf), Is.EqualTo(hands));
        }

        internal void AssertPeak()
        {
            AssertIdentities();
            AssertPairAndHands(0, AxeSystem.MaxCarry);
            Assert.That(_spinTrails.Count(trail => trail.emitting), Is.EqualTo(2));
            Assert.That(_cells.Count(cell => cell.activeSelf), Is.EqualTo(2));
        }

        internal void AssertClean()
        {
            AssertIdentities();
            AssertPairAndHands(0, AxeSystem.MaxCarry);
            Assert.That(Hurl.gameObject.activeSelf, Is.False);
            Assert.That(Hurl.GetComponentInChildren<LineRenderer>(true).enabled, Is.False);
            foreach (var trail in _flightTrails.Concat(_spinTrails))
            {
                Assert.That(trail.emitting, Is.False);
                Assert.That(trail.positionCount, Is.Zero);
            }
            for (int i = 0; i < StatusBoard.Capacity; i++)
            {
                Assert.That(Status.IsShown(i), Is.False);
                Assert.That(Status.Sweep(i).enabled, Is.False);
            }
        }

        internal void AssertExpiredVisuals()
        {
            Assert.That(Hurl.gameObject.activeSelf, Is.False);
            Assert.That(_spinTrails.All(trail => !trail.emitting && trail.positionCount == 0), Is.True);
            Assert.That(_cells.All(cell => !cell.activeSelf), Is.True);
        }

        internal void AssertDestroyed()
        {
            Assert.That(_root == null && Hurl == null && _spin == null && Status == null, Is.True);
            Assert.That(_pair.All(view => view == null), Is.True);
            Assert.That(_flightTrails.Concat(_spinTrails).All(trail => trail == null), Is.True);
            Assert.That(_cells.All(cell => cell == null), Is.True);
        }

        private void AssertIdentities()
        {
            CollectionAssert.AreEquivalent(_pair, _root.GetComponentsInChildren<AxeView>(true));
            CollectionAssert.AreEqual(new[] { Hurl }, _root.GetComponentsInChildren<HurlView>(true));
            CollectionAssert.AreEquivalent(_flightTrails, _root.GetComponentsInChildren<TrailRenderer>(true));
            CollectionAssert.AreEquivalent(_spinTrails, _spin.GetComponentsInChildren<TrailRenderer>(true)
                .Where(trail => trail.name == "Axe streak").ToArray());
            Assert.That(Status.transform.childCount, Is.EqualTo(_cells.Length));
            for (int i = 0; i < _cells.Length; i++)
                Assert.That(Status.Rim(i).gameObject, Is.SameAs(_cells[i]));
        }
    }

    private sealed class FrameProfile : IDisposable
    {
        private const int TraceFrames = 16;
        private readonly string _label;
        private readonly string _tracePrefix;
        private readonly bool _enabledBefore;
        private readonly bool _binaryBefore;
        private readonly string _fileBefore;
        private readonly ProfilerRecorder _main;
        private readonly ProfilerRecorder _gc;
        private readonly Samples _combat = new();
        private readonly Samples _transition = new();
        private readonly List<string> _traces = new(2);
        private int _traceStart = -1;
        private int _traceChangedAt = -1;
        private int _lastFrame;

        internal FrameProfile(string build, int cycle, bool capture)
        {
            _label = $"{build} cycle {cycle}";
            if (!capture)
                return;
            _main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            _enabledBefore = Profiler.enabled;
            _binaryBefore = Profiler.enableBinaryLog;
            _fileBefore = Profiler.logFile;
            _tracePrefix = Path.GetFullPath($"Logs/{build}-cycle-{cycle}");
            _lastFrame = Time.frameCount;
        }

        internal void TraceBriefly(string phase)
        {
            if (_tracePrefix == null)
                return;
            EndTrace();
            string path = $"{_tracePrefix}-{phase}.raw";
            _traces.Add(path);
            Profiler.logFile = path;
            Profiler.enableBinaryLog = true;
            Profiler.enabled = true;
            _traceStart = Time.frameCount;
            _traceChangedAt = _traceStart;
        }

        internal void EndTrace()
        {
            if (_traceStart < 0)
                return;
            Profiler.enabled = false;
            Profiler.enableBinaryLog = _binaryBefore;
            Profiler.logFile = _fileBefore;
            Profiler.enabled = _enabledBefore;
            _traceStart = -1;
            _traceChangedAt = Time.frameCount;
        }

        internal void SampleCombat() => Sample(_combat);
        internal void SampleTransition() => Sample(_transition);

        private void Sample(Samples samples)
        {
            if (_tracePrefix == null || _lastFrame == Time.frameCount)
                return;
            _lastFrame = Time.frameCount;
            // Both the delta and the recorders describe completed frames. Keep every sample
            // in the distribution and also report spikes away from starting or flushing a trace.
            bool nearTraceChange = _traceChangedAt >= 0 && _lastFrame - _traceChangedAt <= 2;
            samples.Add(Time.unscaledDeltaTime * 1000f,
                _main.Valid ? _main.LastValue / 1e6 : -1d, _gc.Valid ? _gc.LastValue : -1L, nearTraceChange);
            if (_traceStart >= 0 && _lastFrame - _traceStart >= TraceFrames)
                EndTrace();
        }

        internal void Report()
        {
            if (_tracePrefix == null)
                return;
            EndTrace();
            _combat.Report(_label, "combat");
            _transition.Report(_label, "transition");
            foreach (string trace in _traces)
            {
                TestContext.WriteLine($"Unity Profiler trace {trace}");
#if UNITY_EDITOR
                if (Application.isBatchMode)
                    ReviewTrace(trace);
#endif
            }
        }

        public void Dispose()
        {
            if (_tracePrefix == null)
                return;
            EndTrace();
            _main.Dispose();
            _gc.Dispose();
        }

#if UNITY_EDITOR
        private static void ReviewTrace(string trace)
        {
            Assert.That(File.Exists(trace) && ProfilerDriver.LoadProfile(trace, false), Is.True,
                $"Could not load CPU samples for {Path.GetFileName(trace)}.");

            var totals = new Dictionary<string, (int Count, double Milliseconds)>();
            int frames = 0;
            for (int i = ProfilerDriver.firstFrameIndex; i >= 0 && i <= ProfilerDriver.lastFrameIndex; i++)
            {
                using var frame = ProfilerDriver.GetRawFrameDataView(i, 0);
                if (!frame.valid)
                    continue;
                frames++;
                for (int sample = 0; sample < frame.sampleCount; sample++)
                {
                    string name = frame.GetSampleName(sample);
                    if (name != "GC.Alloc" && !name.Contains("RunTicker") && !name.Contains("AxeViews") &&
                        !name.Contains("BeastmasterAnimatorView") && !name.Contains("StatusRow") &&
                        !name.StartsWith("Canvas.", StringComparison.Ordinal) &&
                        !name.Contains("EntryPointDispatcher") && !name.Contains("ScriptRunBehaviour") &&
                        !name.StartsWith("VContainer", StringComparison.Ordinal))
                        continue;
                    totals.TryGetValue(name, out var previous);
                    totals[name] = (previous.Count + 1, previous.Milliseconds + frame.GetSampleTimeMs(sample));
                }
            }

            Assert.That(frames, Is.Positive, $"Missing main-thread samples in {Path.GetFileName(trace)}.");
            TestContext.WriteLine($"Profiler main thread in {Path.GetFileName(trace)}, {frames} frames: " +
                string.Join("; ", totals.Select(pair =>
                    $"{pair.Key} {pair.Value.Count} samples/{pair.Value.Milliseconds:F2} ms inclusive")));
        }
#endif

        private sealed class Samples
        {
            private readonly List<double> _wall = new(4096);
            private readonly List<double> _cpu = new(4096);
            private readonly List<double> _bytes = new(4096);
            private double _elapsed;
            private double _maxCpuAwayFromTraceChange;

            internal void Add(double wall, double cpu, long bytes, bool nearTraceChange)
            {
                _wall.Add(wall);
                _elapsed += wall;
                if (cpu > 0d)
                    _cpu.Add(cpu);
                if (!nearTraceChange)
                    _maxCpuAwayFromTraceChange = Math.Max(_maxCpuAwayFromTraceChange, cpu);
                if (bytes >= 0L)
                    _bytes.Add(bytes);
            }

            internal void Report(string label, string phase)
            {
                TestContext.WriteLine($"{label} {phase}: {_wall.Count} frames / {_elapsed / 1000:F2} wall seconds. " +
                    $"Frame ms {Distribution(_wall)}, main thread ms {Distribution(_cpu)}, " +
                    $"main thread max outside trace boundaries {_maxCpuAwayFromTraceChange:F2} ms, " +
                    $"whole-frame managed bytes {Distribution(_bytes)}.");
            }

            private static string Distribution(List<double> values)
            {
                if (values.Count == 0)
                    return "unavailable";
                values.Sort();
                return $"p50 {At(0.5):F2}, p95 {At(0.95):F2}, max {values[^1]:F2}";

                double At(double percentile) => values[(int)Math.Ceiling(values.Count * percentile) - 1];
            }
        }
    }
}
