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
    private void Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_game.Run.IsRunning)
            {
                _world.Dt = Step;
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
                        Position = target ? _body.Position.ToNum() : V3.UnitX * 100f
                    };
                }
                _intents.Clear();
                _game.Run.Tick(_world);
                if (_intents.HasPlayerMove)
                    _player.Apply(_intents.PlayerMove, Step);
            }
            _pose.Step(Step);
            _animator.Update(Step);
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
            Assert.That(_pool.Length, Is.EqualTo(36));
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
