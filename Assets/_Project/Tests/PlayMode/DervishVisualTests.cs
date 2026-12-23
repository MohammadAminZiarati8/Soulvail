using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer.Unity;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class DervishVisualTests
{
    private const float Step = 0.01f;
    private readonly List<CrescentWave> _shots = new();
    private AxeMasterCampaignDriver _game;
    private WorldSnapshot _world;
    private IntentBuffer _intents;
    private PlayerView _player;
    private DervishAnimatorView _pose;
    private Animator _animator;
    private DervishEffectsView _wind;
    private CrescentWaveViews _waves;
    private MeshFilter[] _pool;
    private Mesh _batch;
    private SkinnedMeshRenderer _outline;
    private TelegraphRingView _warning;
    private EffectRegistry _effects;
    private EnemyAgent _target;
    private EnemyView _body;
    private float _timeScale;
    private string _mode;
    private bool _blocked;
    private RunState State => _game.State;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _timeScale = Time.timeScale;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        _game = new AxeMasterCampaignDriver();
        _shots.Clear();
        _blocked = false;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_warning != null)
            Object.DestroyImmediate(_warning.gameObject);
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    private IEnumerator Start(string mode)
    {
        _mode = mode;
        yield return _game.Boot(new ContentId(mode), new ContentId("character.dervish"));
        yield return _game.StartSeeded(1, 17);
        yield return _game.Until(() => State.Time >= 2.15f, "complete stage arrival");
        yield return null;
        _game.Resolve<RunPause>().Pause(PauseReason.Menu);
        _player = _game.Resolve<PlayerView>();
        _pose = _player.GetComponentInChildren<DervishAnimatorView>();
        _animator = _pose.GetComponent<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _wind = _game.InScene<DervishEffectsView>();
        _outline = _game.Read<DervishEffectsView, SkinnedMeshRenderer>(_wind, "_outline");
        _waves = _game.InScene<CrescentWaveViews>();
        _pool = _game.Read<CrescentWaveViews, MeshFilter[]>(_waves, "_pool");
        _batch = _wind.GetComponent<MeshFilter>().sharedMesh;
        _effects = _game.Read<RunState, EffectRegistry>(State, "Effects", true);
        _intents = _game.Resolve<IntentBuffer>();
        _world = new WorldSnapshot(_game.Enemies.Registry.Capacity);
        _game.Hub.Subscribe<CrescentReleased>(e => _shots.Add(e.Wave));
        var ring = _game.Read<RunScope, TelegraphRingView>(_game.InScene<RunScope>(), "_telegraphRingPrefab");
        _warning = Object.Instantiate(ring);
        _warning.OnSpawn();
    }

    // Advance the paused Run scope one snapshot at a time. Fixed senses keep the
    // target still while Core drives contact, piercing, ranks, charge spend and retirement.
    private void Frames(int count, Dictionary<int, EnemyView> crowd = null, float dt = Step)
    {
        for (int i = 0; i < count; i++)
        {
            if (_game.Run.IsRunning)
            {
                _world.Dt = dt;
                _world.PlayerPosition = _player.Position.ToNum();
                _world.PlayerVelocity = _player.Velocity.ToNum();
                _world.EnemyCount = 0;
                foreach (var enemy in _game.Enemies.Registry.Alive)
                {
                    bool target = enemy == _target;
                    _world.AddEnemy() = new EnemySense
                    {
                        Id = enemy.Id,
                        HasLineOfSight = target,
                        BehindCover = !target,
                        Position = crowd != null && crowd.TryGetValue(enemy.Id, out var view)
                            ? view.Position.ToNum() : target ? _body.Position.ToNum() : V3.UnitX * 100f
                    };
                }
                _intents.Clear();
                _game.Run.Tick(_world);
                if (_intents.HasPlayerMove)
                    _player.Apply(_intents.PlayerMove, dt);
            }
            _pose.Step(dt);
            _animator.Update(dt);
            _waves.Draw();
            _wind.Draw();
            Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
        }
    }

    private void Aim()
    {
        _target = _game.Enemies.Spawn(new ContentId("enemy.frog"), _player.Position.ToNum() + V3.UnitZ * 3.2f);
        Assert.That(_game.Resolve<EnemyViews>().TryGet(_target.Id, out _body), Is.True);
        _target.Health.MaxHp.Base = 10000;
        _target.Health.Heal(10000);
    }

    private IEnumerator Capture(string name)
    {
        if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
            yield break;

        // Let Unity skin the live pose and refresh the HUD on a fresh render frame.
        yield return null;
        var follow = Camera.main.GetComponent<FollowCamera>();
        follow.enabled = false;
        follow.enabled = true;

        Vector3 offset = name == "RangeFade" ? Vector3.forward * 10f : Vector3.zero;
        follow.transform.position += offset;
        float reach = name.StartsWith("Crosswind") ? 3f : 1.62f;
        _warning.Bind(_player.Position + offset + new Vector3(0.74f, 0f, reach), 1.94f, 1f, true, Palette.Danger);
        _warning.Step(0.82f);

        var results = _game.InScene<RunEndPresenter>().GetComponentInParent<Canvas>().rootCanvas;
        var mode = results.renderMode;
        var camera = results.worldCamera;
        float plane = results.planeDistance;
        try
        {
            results.renderMode = RenderMode.ScreenSpaceCamera;
            results.worldCamera = Camera.main;
            results.planeDistance = Camera.main.nearClipPlane + 0.5f;
            BondG5Tests.Capture(_game.InScene<SkillArc>(), _mode + "-" + name, State, true);
        }
        finally
        {
            results.renderMode = mode;
            results.worldCamera = camera;
            results.planeDistance = plane;
        }
    }

#if UNITY_EDITOR
    // Test-only route to the approved skin and the ten passive ranks before path publication.
    [UnityTest]
    public IEnumerator BladedancerAtSpeed([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        var look = UnityEditor.AssetDatabase.LoadAssetAtPath<PathLook>("Assets/_Project/Data/Paths/BladedancerLook.asset");
        var costume = _pose.GetComponent<PathLookView>();
        costume.Apply(look, false);
        var fans = _pose.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("WarFan.")).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        var grips = fans.Select(f => (f.transform.parent, f.transform.localPosition, f.transform.localRotation)).ToArray();
        ApplyPassives();

        var crowd = new Dictionary<int, EnemyView>();
        var ring = new EnemyAgent[16];
        var views = _game.Resolve<EnemyViews>();
        // Leave room for the southern targets at the Jungle entrance.
        if (mode == "mode.jungle")
            _player.Teleport(_player.Position + Vector3.forward * 5.5f);
        var centre = _player.Position.ToNum();
        var flashes = new Dictionary<EnemyHitFeedback, System.Action<float>>();
        var tick = typeof(EnemyHitFeedback).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int i = 0; i < ring.Length; i++)
        {
            float angle = i * Mathf.PI / 8;
            var point = centre + new V3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (i % 2 == 0 ? 3.2f : 4.5f);
            var agent = _game.Enemies.Spawn(new ContentId("enemy.frog"), point);
            agent.Health.MaxHp.Base = 10000;
            agent.Health.Heal(10000);
            Assert.That(views.TryGet(agent.Id, out var body), Is.True);
            crowd.Add(agent.Id, body);
            ring[i] = agent;
        }

        bool capture = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));
        var pause = _game.Resolve<RunPause>();
        int peak = 0, fast = 0, primaries = 0, gliding = 0, releases = 0;
        var takes = new HashSet<string>();
        var directions = new HashSet<int>();
        var stride = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        var layer = _animator.GetLayerIndex(DervishAnimatorView.StrikeLayer);
        bool trance = false;
        int finale = -1;
        using var last = _game.Hub.Subscribe<GrandFinaleStarted>(e => finale = e.Ring.ReleaseId);
        using var timing = _game.Hub.Subscribe<CrescentStarted>(e =>
        {
            if (Mathf.Abs(e.SwingSeconds - 1f / 1.75f) < 0.0001f)
                fast++;
            Assert.That(e.DrawSeconds, Is.EqualTo(e.SwingSeconds / 4));
        });
        for (int frame = 0; frame < 1600; frame++)
        {
            int index = Mathf.Clamp((frame - 480) / 65, 0, 15);
            _target = ring[index];
            _body = crowd[_target.Id];
            float angle = (frame - 1000) * Mathf.PI / 100;
            _world.MoveInput = frame < 1000 ? V2.Zero : new V2(Mathf.Sin(angle), Mathf.Cos(angle));
            if (frame == 1110)
                _game.Run.MovementSkill();
            // The ordinary stage can also spawn bodies during this replay.
            StepFlashes(views, flashes, tick);
            Frames(1, crowd);
            peak = Mathf.Max(peak, State.InFlightCrescents.Length);
            if (State.IsGliding)
                gliding++;

            for (; releases < _shots.Count; releases++)
            {
                var shot = _shots[releases];
                if (shot.Source == CrescentSource.Razor)
                    continue;
                primaries++;
                if (State.PerfectRhythmStacks == 5)
                    directions.Add(index);
                string take = shot.Stroke switch
                {
                    _ when shot.ReleaseId == finale => "Grand Finale",
                    CrescentStroke.Right => "Right Slash",
                    CrescentStroke.Left => "Left Slash",
                    CrescentStroke.TwinB => "Twin Slash B",
                    _ => shot.Source == CrescentSource.Trance && !trance ? "Trance Opening" : "Twin Slash A",
                };
                trance = shot.Source == CrescentSource.Trance;
                takes.Add(take);
                Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
                Assert.That(_animator.GetFloat(take + " Time"), Is.EqualTo(0.25f), take);
                Assert.That(shot.Range, Is.EqualTo(14));
                for (int i = 0; i < fans.Length; i++)
                {
                    var grip = fans[i].transform;
                    Assert.That((grip.parent, grip.localPosition, grip.localRotation), Is.EqualTo(grips[i]));
                    Assert.That(fans[i].sharedMesh, Is.SameAs(look.Materials[1].Mesh));
                }
            }

            for (int i = 0; i < State.InFlightCrescents.Length; i++)
            {
                var wave = State.InFlightCrescents[i];
                var filter = _pool[i];
                Assert.That(filter.gameObject.activeSelf, Is.True);
                Assert.That(Vector3.Distance(filter.transform.position,
                    wave.Position.ToUnity() + Vector3.up * 0.72f), Is.LessThan(0.001f));
                Assert.That(filter.sharedMesh.name == "Razor Dance", Is.EqualTo(wave.Source == CrescentSource.Razor));
            }
            if (frame == 430)
            {
                Assert.That(State.PerfectRhythmStacks, Is.EqualTo(5));
                var frozen = (State.Time, State.InFlightCrescents[0].Travelled, State.PerfectRhythmStacks);
                foreach (var reason in new[] { PauseReason.Menu, PauseReason.Tree })
                {
                    pause.Resume(pause.Holder.Value);
                    pause.Pause(reason);
                    yield return null;
                    yield return null;
                    Assert.That((State.Time, State.InFlightCrescents[0].Travelled, State.PerfectRhythmStacks), Is.EqualTo(frozen));
                }
                pause.Resume(PauseReason.Tree);
                pause.Pause(PauseReason.Menu);
            }
            if (frame % 5 == 0)
            {
                if (capture)
                {
                    yield return Capture($"B03-{frame / 5:D3}");
                    if (mode == "mode.sunscar" && frame >= 400 && frame < 1280)
                    {
                        // Additional inspection frames only. Restore the Run camera before the next tick.
                        var camera = Camera.main;
                        float fov = camera.fieldOfView;
                        try
                        {
                            camera.fieldOfView = fov * 0.26f;
                            BondG5Tests.Capture(_game.InScene<SkillArc>(), $"Detail-{frame / 5:D3}", State, true);
                        }
                        finally
                        {
                            camera.fieldOfView = fov;
                        }
                    }
                }
                else if (!Application.isBatchMode)
                    yield return new WaitForSecondsRealtime(0.05f);
            }
        }
        TestContext.WriteLine($"{mode} attacks={primaries} extras={releases - primaries} peak={peak} fast={fast} glide={gliding} targets={directions.Count}");
        Assert.That(directions.Count, Is.EqualTo(16));
        Assert.That(fast, Is.GreaterThanOrEqualTo(16));
        Assert.That(peak, Is.GreaterThanOrEqualTo(6));
        Assert.That(takes.Count, Is.EqualTo(6));
        Assert.That(gliding, Is.Positive);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(stride));
        Assert.That(_game.Read<CrescentWaveViews, MeshFilter[]>(_waves, "_pool"), Is.SameAs(_pool));
        _game.Run.End();
        Frames(1);
        Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);
        Assert.That(State.PerfectRhythmStacks, Is.Zero);
        Assert.That(_batch.vertexCount, Is.Zero);
    }

    // A sheltered, clocked preview. Only the ordinary run, look and effect registry are needed.
    [UnityTest, Timeout(600000)]
    public IEnumerator BladedancerActives([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        var look = UnityEditor.AssetDatabase.LoadAssetAtPath<PathLook>("Assets/_Project/Data/Paths/BladedancerLook.asset");
        _pose.GetComponent<PathLookView>().Apply(look, false);
        var fans = _pose.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("WarFan."))
            .OrderBy(f => f.name).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        var grips = fans.Select(f => (f.transform.parent, f.transform.localPosition, f.transform.localRotation)).ToArray();
        ApplyPassives();
        Aim();
        var skills = _game.Read<RunState, SkillRunner>(State, "Skills", true);
        var views = _game.Resolve<EnemyViews>();
        var flashes = new Dictionary<EnemyHitFeedback, System.Action<float>>();
        var tick = typeof(EnemyHitFeedback).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance);
        var origin = _player.Position + Vector3.forward * (mode == "mode.jungle" ? 5.5f : 0f);
        bool capture = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));
        var cast = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        const float dt = 1f / 120f;
        int ends = 0, contacts = 0;
        using var ended = _game.Hub.Subscribe<BladeCastEnded>(e => { if (e.Released) ends++; });
        using var hits = _game.Hub.Subscribe<OrbitHit>(_ => contacts++);
        using var bake = new BladePoseSamples(_pose, fans, mode);
        for (int skill = 0; skill < 2; skill++)
        {
            bool fan = skill == 0;
            var id = new ContentId(fan ? "skill.bladedancer.fanofblades" : "skill.bladedancer.dancingblades");
            var active = fan ? new FanOfBlades().Active() : new DancingBlades().Active();
            skills.Add(new SkillSpec(id, new LocKey("skill.name"), new LocKey("skill.desc"),
                SkillKind.Active, System.Array.Empty<IEffect>(), active));
            _game.Run.SetAutoCast(id, false);
            for (int rank = 1; rank <= (fan ? 4 : 3); rank++)
            {
                if (rank > 1)
                    _effects.Apply(fan ? new FanOfBladesUpgrade(rank) : new DancingBladesUpgrade(rank), new object());
                for (int motion = 0; motion < 3; motion++)
                {
                    string label = $"{(fan ? "Fan" : "Dance")}{rank}-{motion}";
                    _world.MoveInput = V2.Zero;
                    _player.Teleport(origin - Vector3.right * (motion == 0 ? 0f : motion == 1 ? 1.4f : 2f));
                    _body.transform.position = origin + Vector3.forward * (fan ? 4.8f : rank == 3 ? 2.85f : 2.15f);
                    Frames(30, dt: dt);
                    skills.Reset(); // Independent preview takes. EditMode checks real cooldowns.
                    _shots.Clear();
                    int before = ends;
                    bool glided = false;
                    for (int frame = 0; frame < 180; frame++)
                    {
                        if (frame == 0 && motion == 1)
                            _world.MoveInput = V2.UnitX;
                        if (frame == 18)
                            _game.Run.CastSkillNow(id);
                        if (frame == 32 && motion == 2)
                        {
                            _world.MoveInput = V2.UnitX;
                            _game.Run.MovementSkill();
                        }
                        if (frame == 92 && motion == 2)
                            _world.MoveInput = V2.Zero;
                        StepFlashes(views, flashes, tick, dt);
                        Frames(1, dt: dt);
                        if (frame >= 18 && frame <= 55)
                            glided |= State.IsGliding;
                        if (frame == 42)
                        {
                            Assert.That(_animator.GetLayerWeight(cast), Is.EqualTo(1f), label);
                            Assert.That(_animator.GetCurrentAnimatorStateInfo(cast).IsName(
                                fan ? "Crosswind" : "Dancing Blades"), Is.True, label);
                        }
                        if (frame >= 12 && frame < 108)
                            bake.Sample(label, frame, State);
                        if (frame == 80)
                        {
                            Assert.That(ends, Is.EqualTo(before + 1), label);
                            Assert.That(State.Orbit.Count, Is.EqualTo(fan ? 0 : rank == 1 ? 3 : 5), label);
                            Assert.That(_shots.Count(w => w.Source == CrescentSource.Fan),
                                Is.EqualTo(!fan ? 0 : rank == 1 ? 5 : rank == 4 ? 14 : 7), label);
                            Assert.That(glided, Is.EqualTo(motion == 2), label);
                            var frozen = (State.Time, State.Orbit.Angle, State.InFlightCrescents.Length);
                            yield return null;
                            Assert.That((State.Time, State.Orbit.Angle, State.InFlightCrescents.Length), Is.EqualTo(frozen));
                        }
                        for (int i = 0; i < State.InFlightCrescents.Length; i++)
                        {
                            var wave = State.InFlightCrescents[i];
                            Assert.That(_pool[i].sharedMesh.name == "Fan of Blades", Is.EqualTo(wave.Source == CrescentSource.Fan));
                            Assert.That(Vector3.Distance(_pool[i].transform.position,
                                wave.Position.ToUnity() + Vector3.up * 0.72f), Is.LessThan(0.001f));
                        }
                        if (frame % 5 == 0)
                        {
                            if (capture)
                            {
                                yield return Capture($"{label}-{frame / 5:D2}");
                                if (mode == "mode.sunscar" && frame < 100)
                                {
                                    var camera = Camera.main;
                                    float fov = camera.fieldOfView;
                                    var position = camera.transform.position;
                                    var rotation = camera.transform.rotation;
                                    try
                                    {
                                        camera.fieldOfView = fov * 0.32f;
                                        BondG5Tests.Capture(_game.InScene<SkillArc>(), $"Detail-{label}-{frame / 5:D2}", State, true);
                                        if (frame >= 15 && frame < 85)
                                        {
                                            camera.transform.rotation = Quaternion.Euler(12, 90, 0);
                                            camera.transform.position = _player.Position + Vector3.up * 0.95f
                                                - camera.transform.forward * 10f;
                                            BondG5Tests.Capture(_game.InScene<SkillArc>(), $"Side-{label}-{frame / 5:D2}", State, true);
                                        }
                                    }
                                    finally
                                    {
                                        camera.transform.SetPositionAndRotation(position, rotation);
                                        camera.fieldOfView = fov;
                                    }
                                }
                            }
                            else if (!Application.isBatchMode)
                            {
                                _warning.Bind(_player.Position + new Vector3(0.74f, 0f, 1.62f), 1.94f, 1f, true, Palette.Danger);
                                _warning.Step(0.82f);
                                yield return new WaitForSecondsRealtime(5f * dt);
                            }
                        }
                    }
                    Assert.That(_animator.GetLayerWeight(cast), Is.Zero);
                    for (int i = 0; i < fans.Length; i++)
                    {
                        var grip = fans[i].transform;
                        Assert.That((grip.parent, grip.localPosition, grip.localRotation), Is.EqualTo(grips[i]));
                        Assert.That(fans[i].sharedMesh, Is.SameAs(look.Materials[1].Mesh));
                    }
                    _world.MoveInput = V2.Zero;
                    Frames(fan ? 60 : 220, dt: 1f / 50f);
                    Assert.That(State.Orbit.Count, Is.Zero);
                }
            }
        }
        TestContext.WriteLine($"{mode} releases={ends} orbit hits={contacts}");
        Assert.That(contacts, Is.Positive);
        Assert.That(ends, Is.EqualTo(21));
        Assert.That(_game.Read<CrescentWaveViews, MeshFilter[]>(_waves, "_pool"), Is.SameAs(_pool));
        _game.Run.End();
        Frames(1);
        Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);
        Assert.That(_batch.vertexCount, Is.Zero);
    }

    private void ApplyPassives()
    {
        void Add(PlayerStat stat, float value, ModifierKind kind = ModifierKind.Flat) =>
            _effects.Apply(new ModifyStat(stat, kind, value), this);
        Add(PlayerStat.BladeDamage, 0.12f, ModifierKind.PercentAdd);
        Add(PlayerStat.FireRate, 0.10f, ModifierKind.PercentAdd);
        Add(PlayerStat.BladeExtraHits, 1);
        Add(PlayerStat.BladeWidth, 0.15f, ModifierKind.PercentAdd);
        Add(PlayerStat.BladeReach, 2);
        Add(PlayerStat.RazorDamage, 0.35f);
        Add(PlayerStat.RazorSides, 1);
        Add(PlayerStat.RazorHits, 1);
        Add(PlayerStat.PerfectRhythmLimit, 5);
        Add(PlayerStat.PerfectRhythmBonus, 0.08f);
        Add(PlayerStat.GrandFinaleDamage, 1);
        Add(PlayerStat.WindBarrierFraction, 0.15f);
    }

    private void StepFlashes(EnemyViews views, Dictionary<EnemyHitFeedback, System.Action<float>> clocks, MethodInfo tick, float dt = Step)
    {
        foreach (var enemy in _game.Enemies.Registry.Alive)
        {
            if (!views.TryGet(enemy.Id, out var view) || view.Feedback == null)
                continue;
            var feedback = view.Feedback;
            if (!clocks.TryGetValue(feedback, out var flash))
            {
                flash = (System.Action<float>)tick.CreateDelegate(typeof(System.Action<float>), feedback);
                clocks.Add(feedback, flash);
            }
            flash(dt);
        }
    }
#endif

    [UnityTest]
    public IEnumerator DanceAndFinale([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        Aim();
        _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        int grants = 0;
        int contacts = 0;
        using var flow = _game.Hub.Subscribe<FlowGained>(_ => grants++);
        using var hit = _game.Hub.Subscribe<CrescentHit>(_ => contacts++);
        for (int i = 0; i < 8; i++)
        {
            for (int k = 0; k < 70 && _shots.Count <= i; k++)
                Frames(1);
            Assert.That(_shots.Count, Is.EqualTo(i + 1), $"time {State.Time} target {_target.Position} hero {State.PlayerPosition}");
            Frames(12);
            var shot = _shots[i];
            Assert.That(_pool.Length, Is.EqualTo(CrescentWaveSystem.CapacityFor(State.Character.Weapon)));
            Assert.That(_pool.Count(w => w.gameObject.activeSelf), Is.EqualTo(State.InFlightCrescents.Length));
            Assert.That(State.InFlightCrescents[^1].Travelled, Is.EqualTo(1.44f).Within(0.001f));
            MeshFilter edge = _pool.Last(w => w.gameObject.activeSelf);
            var position = State.InFlightCrescents[^1].Position.ToUnity();
            Assert.That(edge.transform.position.y, Is.EqualTo(position.y + 0.72f).Within(0.001f));
            Assert.That(Vector2.Distance(new Vector2(edge.transform.position.x, edge.transform.position.z),
                new Vector2(position.x, position.z)), Is.LessThan(0.001f));
            Assert.That(Mathf.Abs(edge.transform.localScale.x) * edge.sharedMesh.bounds.size.x,
                Is.EqualTo(2f * shot.HalfWidth).Within(0.001f));
            if (i < 3 || i == 5 || i == 7)
                yield return Capture(i == 7 ? "Finale" : i == 5 ? "Trance" : shot.Stroke.ToString());
            if (i == 7)
            {
                Assert.That(State.InFlightFinales.Length, Is.EqualTo(1));
                Assert.That(State.TranceRemaining, Is.Zero);
                Assert.That(_pool.Any(w => w.gameObject.activeSelf && w.sharedMesh.name == "Trance"), Is.True);
                Frames(16);
                Assert.That(State.InFlightFinales.Length, Is.Zero);
                Assert.That(_batch.vertexCount, Is.Positive);
                yield return Capture("Fragments");
                break;
            }
            Frames(15);
            Assert.That(contacts, Is.EqualTo(i + 1));
            Assert.That(grants, Is.EqualTo(Mathf.Min(i + 1, 5)));
            Assert.That(_batch.vertexCount, Is.Positive);
            if (i < 5)
                yield return Capture("Flow" + grants);
            _body.Feedback.ResetVisuals();
            if (i == 0 || i == 2)
            {
                Frames(6);
                yield return Capture(i == 0 ? "Impact" : "TwinImpact");
            }
        }
        Assert.That(_game.Read<CrescentWaveViews, MeshFilter[]>(_waves, "_pool"), Is.SameAs(_pool));
        _game.Run.End();
        _waves.Draw();
        Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);
        Assert.That(_batch.vertexCount, Is.Zero);
    }

    [UnityTest]
    public IEnumerator CrosswindAndCover([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        Aim();
        _game.Combat.Weapon.FireRate.Base = 0.01f;
        Frames(2);
        Vector3 aim = _body.Position;
        _world.TraceWaveCover = (from, to, width) => _blocked && from.X > aim.x + 0.7f && from.Z < aim.z ? 0f : null;
        for (int rank = 1; rank <= 4; rank++)
        {
            if (rank == 2)
                _effects.Apply(new CrosswindUpgrade(0.5f, 0.5f, false), this);
            if (rank == 3)
                _effects.Apply(new CrosswindUpgrade(0f, 0f, true), this);
            _shots.Clear();
            _effects.Apply(new Crosswind(), this);
            Frames(20);
            Assert.That(_batch.vertexCount, Is.Positive);
            if (rank == 1)
                yield return Capture("Preparation");
            Frames(19);
            Assert.That(_shots.Count(w => w.Source == CrescentSource.Crosswind), Is.EqualTo(2));
            Assert.That(_shots.Select(w => (w.Speed, w.Range)), Is.All.EqualTo((12f, 14f)));
            Assert.That(_shots[0].HalfWidth, Is.EqualTo(rank == 1 ? 0.75f : 1.25f));
            Assert.That(_shots.Count(w => w.Source == CrescentSource.CrosswindCentre), Is.EqualTo(rank >= 3 ? 1 : 0));
            _blocked = rank == 4;
            // Sidestep after lock. The X follows the real intersection independently of damage.
            _body.transform.position = aim + Vector3.right * 4f;

            Frames(4);
            if (_blocked)
            {
                Assert.That(State.InFlightCrescents.Length, Is.EqualTo(2));
                yield return Capture("Wall");
            }
            Frames(25);
            if (!_blocked)
            {
                Assert.That(_batch.vertexCount, Is.Positive);
                yield return Capture("Crosswind" + rank);
            }
            else
                Assert.That(_batch.vertexCount, Is.Zero, "A single diagonal cannot produce a crossing flash.");
            Frames(16);
            Assert.That(_batch.vertexCount, Is.Zero);
            Frames(61);
            var edge = _pool.First(w => w.gameObject.activeSelf);
            var props = new MaterialPropertyBlock();
            edge.GetComponent<MeshRenderer>().GetPropertyBlock(props);
            Assert.That(props.GetFloat("_Opacity"), Is.InRange(0.01f, 0.98f));
            if (rank == 1)
                yield return Capture("RangeFade");
            Frames(14);
            Assert.That(_batch.vertexCount, Is.Zero);
            Assert.That(State.InFlightCrescents.Length, Is.Zero);
            Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);

            _body.transform.position = aim;
            Frames(1);
        }
    }

    [UnityTest]
    public IEnumerator GlideBarrierAndFall([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        var results = _game.InScene<RunEndPresenter>();
        bool paid = false;
        using var payout = _game.Hub.Subscribe<ShardsAwarded>(_ => paid = true);
        _world.MoveInput = V2.UnitY;
        Frames(2);
        _game.Run.MovementSkill();
        Frames(6);
        Assert.That(_outline.enabled, Is.True);
        yield return Capture("Takeoff");
        Frames(12);
        Assert.That(State.IsGliding && !_outline.enabled, Is.True);
        _world.MoveInput = V2.UnitX;
        Frames(9);
        yield return Capture("Turn");
        Frames(27);
        Assert.That(State.WindBarrierRemaining, Is.Zero);
        yield return Capture("Landing");
        _world.MoveInput = V2.Zero;
        Frames(160);

        _effects.Apply(new ModifyStat(PlayerStat.WindBarrierFraction, ModifierKind.Flat, 0.15f), this);
        _world.MoveInput = -V2.UnitX;
        _game.Run.MovementSkill();
        Frames(61);
        _world.MoveInput = V2.Zero;
        Assert.That(State.WindBarrierRemaining, Is.Positive);
        yield return Capture("Formation");
        Frames(29);
        yield return Capture("Barrier");
        var damage = typeof(PlayerCombat).GetMethod("ApplyDamageFrom", BindingFlags.Instance | BindingFlags.NonPublic);
        damage.Invoke(_game.Combat, new object[] { 3f, State.Time, State.PlayerPosition + V3.UnitX });
        Frames(5);
        Assert.That(State.WindBarrierRemaining, Is.EqualTo(12f));
        Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.FlinchLayer)), Is.Zero);
        yield return Capture("Ripple");
        Frames(60);
        _game.Combat.ApplyDamage(12f, State.Time);
        Frames(4);
        Assert.That(State.WindBarrierRemaining, Is.Zero);
        Assert.That(_batch.vertexCount, Is.Positive);
        yield return Capture("Break");
        Frames(65);
        _world.MoveInput = V2.UnitY;
        _game.Run.MovementSkill();
        Frames(52);
        _world.MoveInput = V2.Zero;
        Assert.That(State.WindBarrierRemaining, Is.Positive);
        Frames(183);
        yield return Capture("Expiry");
        Frames(19);
        Assert.That(State.WindBarrierRemaining, Is.Zero);
        Assert.That(_batch.vertexCount, Is.Zero);

        var snapshot = new TestStart(_game.Catalog).At(State.ModeId, State.CharacterId, 17,
            new SeededRandom(17).Capture(), 1);
        _game.Hub.Publish(new RunSnapshotTaken(snapshot));
        Assert.That(_game.Saved.IsPresent, Is.True);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult(), Is.Not.Null);
        _world.MoveInput = V2.UnitX;
        _game.Run.MovementSkill();
        Frames(22);
        Assert.That(State.IsGliding && !State.HasGlideProtection, Is.True);
        Assert.That(_batch.vertexCount, Is.Positive);
        Assert.That(_game.Combat.ApplyDamage(10000f, State.Time).Killed, Is.True);
        Frames(1);
        Assert.That(_game.Run.IsRunning, Is.False);
        Assert.That(paid, Is.True);
        Assert.That(_game.Saved.IsPresent, Is.False);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult(), Is.Null);
        Assert.That(results.IsShown, Is.False);
        Assert.That(_batch.vertexCount, Is.Zero);
        Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);
        yield return Capture("Lethal");
        Frames(16);
        Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.GlideLayer)), Is.Zero);
        yield return Capture("Grounded");
        Frames(34);
        Assert.That(_batch.vertexCount, Is.Positive);
        yield return Capture("Wisps");
        Frames(100);
        Assert.That(_batch.vertexCount, Is.Positive);
        yield return Capture("Dust");
        Frames(34);
        Assert.That(_batch.vertexCount, Is.Zero);
        Assert.That(_pose.PresentingDeath, Is.True);
        Assert.That(results.IsShown, Is.False);
        yield return Capture("Hold");
        var fans = _pose.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("WarFan.")).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        var held = fans.Select(r => r.transform.position).ToArray();
        Frames(30);
        yield return null;
        yield return null;
        Assert.That(results.IsShown, Is.True);
        yield return Capture("Results");
        for (int i = 0; i < fans.Length; i++)
        {
            Assert.That(fans[i].enabled, Is.True);
            Assert.That(Vector3.Distance(held[i], fans[i].transform.position), Is.LessThan(0.001f));
        }
    }

    [UnityTest]
    public IEnumerator GlidePearl_FollowsTemporarySkinAndRestoration()
    {
        yield return Start("mode.jungle");
        var skin = _outline.transform.parent.GetComponent<SkinnedMeshRenderer>();
        var original = skin.sharedMesh;
        var paint = skin.sharedMaterial;
        var rig = skin.bones;
        var root = skin.rootBone;
        var controller = _animator.runtimeAnimatorController;
        var rim = _outline.sharedMaterial;
        var replacement = Object.Instantiate(original);
        var alternate = Object.Instantiate(paint);
        var look = ScriptableObject.CreateInstance<PathLook>();
        var swap = new PathLook.MaterialSwap();
        void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        Set(swap, "_renderer", skin.name);
        Set(swap, "_material", alternate);
        Set(swap, "_mesh", replacement);
        Set(look, "_materials", new[] { swap });
        var view = _pose.gameObject.AddComponent<PathLookView>();
        void Check(Mesh mesh, Material material)
        {
            _wind.Draw();
            Assert.That(skin.sharedMesh, Is.SameAs(mesh));
            Assert.That(skin.sharedMaterial, Is.SameAs(material));
            Assert.That(skin.bones, Is.EqualTo(rig));
            Assert.That(skin.rootBone, Is.SameAs(root));
            Assert.That(_animator.runtimeAnimatorController, Is.SameAs(controller));
            Assert.That(_animator.layerCount, Is.EqualTo(7));
            Assert.That(_outline.sharedMesh, Is.SameAs(mesh));
            Assert.That(_outline.sharedMaterial, Is.SameAs(rim));
            Assert.That(_outline.rootBone, Is.SameAs(skin.rootBone));
            Assert.That(_outline.bones, Is.EqualTo(skin.bones));
            Assert.That(_outline.localBounds, Is.EqualTo(skin.localBounds));
            Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
        }
        try
        {
            Check(original, paint);
            view.Apply(look, false);
            _world.MoveInput = V2.UnitX;
            _game.Run.MovementSkill();
            Frames(1);
            Assert.That(State.HasGlideProtection, Is.True);
            Check(replacement, alternate);
            view.Apply(null, false);
            Check(original, paint);
            view.Apply(look, true);
            Check(replacement, alternate);
            Frames(15);
            Assert.That(State.HasGlideProtection, Is.False);
            view.Dispose();
            Check(original, paint);
        }
        finally
        {
            view.Dispose();
            Object.DestroyImmediate(view);
            Object.DestroyImmediate(look);
            Object.DestroyImmediate(alternate);
            Object.DestroyImmediate(replacement);
        }
    }

    [UnityTest]
    public IEnumerator GlidePearl_DisableAndReset([Values(false, true)] bool disable)
    {
        yield return Start("mode.jungle");
        var skin = _outline.transform.parent.GetComponent<SkinnedMeshRenderer>();
        var original = skin.sharedMesh;
        var replacement = Object.Instantiate(original);
        try
        {
            _game.Run.MovementSkill();
            Frames(1);
            Assert.That(State.HasGlideProtection && _outline.enabled, Is.True);
            if (disable)
            {
                _wind.enabled = false;
                Assert.That(_outline.enabled, Is.False, "Pearl still visible while wind is disabled");
                skin.sharedMesh = replacement;
                _wind.enabled = true;
                Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
                Assert.That(_outline.sharedMesh, Is.SameAs(replacement), "Activation retained old mesh");
                _wind.Draw();
                Assert.That(_outline.enabled, Is.EqualTo(State.HasGlideProtection));
            }
            else
            {
                skin.sharedMesh = replacement;
                _wind.Draw();
                Assert.That(_outline.sharedMesh, Is.SameAs(replacement));
            }
            skin.sharedMesh = original;
            _game.Run.End();
            Assert.That(_outline.enabled, Is.False);
            Assert.That(_outline.sharedMesh, Is.SameAs(original), "Reset retained the temporary mesh");
            Assert.That(_outline.localBounds, Is.EqualTo(skin.localBounds));
            Assert.That(_batch.vertexCount, Is.Zero);
        }
        finally
        {
            skin.sharedMesh = original;
            _wind.enabled = true;
            Object.DestroyImmediate(replacement);
        }
    }
}
