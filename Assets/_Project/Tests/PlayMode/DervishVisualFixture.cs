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

public abstract class DervishVisualFixture
{
    private protected const float Step = 0.01f;
    private protected readonly List<CrescentWave> _shots = new();
    private protected AxeMasterCampaignDriver _game;
    private protected WorldSnapshot _world;
    private protected IntentBuffer _intents;
    private protected PlayerView _player;
    private protected DervishAnimatorView _pose;
    private protected Animator _animator;
    private protected DervishEffectsView _wind;
    private protected CrescentWaveViews _waves;
    private protected MeshFilter[] _pool;
    private protected Mesh _batch;
    private protected SkinnedMeshRenderer _outline;
    private protected TelegraphRingView _warning;
    private protected EffectRegistry _effects;
    private protected EnemyAgent _target;
    private protected EnemyView _body;
    private protected float _timeScale;
    private protected string _mode;
    private protected bool _blocked;
    private protected RunState State => _game.State;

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

    private protected IEnumerator Start(string mode)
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
    private protected void Frames(int count, Dictionary<int, EnemyView> crowd = null, float dt = Step, bool targetCrowd = false)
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
                    bool target = enemy == _target || (targetCrowd && crowd.ContainsKey(enemy.Id));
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

    private protected void Aim()
    {
        _target = _game.Enemies.Spawn(new ContentId("enemy.frog"), _player.Position.ToNum() + V3.UnitZ * 3.2f);
        Assert.That(_game.Resolve<EnemyViews>().TryGet(_target.Id, out _body), Is.True);
        _target.Health.MaxHp.Base = 10000;
        _target.Health.Heal(10000);
    }

    private protected IEnumerator Capture(string name)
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
    private protected void ApplyPassives()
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

    private protected void StepFlashes(EnemyViews views, Dictionary<EnemyHitFeedback, System.Action<float>> clocks, MethodInfo tick, float dt = Step)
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
}
