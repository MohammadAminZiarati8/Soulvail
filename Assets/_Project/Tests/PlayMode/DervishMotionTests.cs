using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class DervishMotionTests
{
    private const float BaseRate = 1.4f;
    private const float Period = 1f / BaseRate;
    private const float Draw = Period * 0.25f;
    private readonly ContentId _hero = new("character.dervish");
    private readonly List<CrescentWave> _shots = new();
    private DomainEventHub _hub;
    private RunSession _run;
    private EffectRegistry _effects;
    private int _finaleId;
    private PlayerCombat _combat;
    private WorldSnapshot _world;
    private IntentBuffer _intents;
    private PlayerView _player;
    private Animator _animator;
    private DervishAnimatorView _view;
    private GameObject _reference;
    private Dictionary<string, Transform> _bones;
    private Dictionary<string, Transform> _sample;
    private int _layer;
    private float _timeScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _timeScale = Time.timeScale;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(AxeMasterCampaignDriver.Jungle, _hero);

        // A separate run lets us deliver one exact snapshot per Animator evaluation,
        // including sub-frame draws and the tick that releases and starts together.
        _shots.Clear();
        _hub = new DomainEventHub();
        var random = new SeededRandom(17);
        _intents = new IntentBuffer();
        _run = new RunSession(game.Catalog, random, _hub, _intents,
            new RunRecorder(random, new UnityClock(), _hub), 64, 28, 32);
        var target = new SpawnPlan.Entry(new ContentId("enemy.frog"), V3.UnitZ);
        _run.Start(new RunConfig(AxeMasterCampaignDriver.Jungle, _hero, 17, 1, new SpawnPlan(new[] { target }), null));
        _combat = game.Read<RunState, PlayerCombat>(_run.State, "Combat", true);
        _effects = game.Read<RunState, EffectRegistry>(_run.State, "Effects", true);
        _finaleId = -1;
        _lastId = 0;
        _deadline = 0;
        _hub.Subscribe<CrescentStarted>(e => _deadline = _run.State.Time + e.DrawSeconds);
        _hub.Subscribe<CrosswindStarted>(e => _deadline += e.Duration);
        _hub.Subscribe<BladeCastStarted>(e => _deadline += e.Duration);
        _hub.Subscribe<CrescentReleased>(e =>
        {
            Assert.That(e.Wave.ReleaseId, Is.EqualTo(++_lastId));
        });
        _hub.Subscribe<GrandFinaleStarted>(e => _finaleId = e.Ring.ReleaseId);
        var enemies = game.Read<RunState, EnemySystem>(_run.State, "Enemies", true);
        _hub.Subscribe<CrescentHit>(e =>
        {
            if (enemies.Registry.TryGet(e.EnemyId, out var enemy))
                enemy.Health.Heal(e.Damage.ToHp);
        });
        _hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source is CrescentSource.Basic or CrescentSource.Trance)
                _shots.Add(e.Wave);
        });
        _world = new WorldSnapshot(64);
        _world.AddEnemy() = new EnemySense { Id = 1, HasLineOfSight = true, Position = V3.UnitZ };

        var body = LifetimeScope.Find<BootScope>().Container.Resolve<CharacterLookBook>().For(_hero).Body;
        _player = new GameObject("Fan motion").AddComponent<PlayerView>();
        _player.Teleport(Vector3.zero);
        _view = Object.Instantiate(body, _player.transform).GetComponent<DervishAnimatorView>();
        _view.Construct(_hub, _player, _run);
        _animator = _view.GetComponent<Animator>();
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        _animator.Rebind();
        _animator.Update(0f);
        _layer = _animator.GetLayerIndex(DervishAnimatorView.StrikeLayer);
        _bones = _view.GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
        _reference = Object.Instantiate(body);
        _reference.SetActive(false);
        _sample = _reference.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        _run?.End();
        if (_player != null)
            Object.DestroyImmediate(_player.gameObject);
        Object.DestroyImmediate(_reference);
        _hub?.Dispose();
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    private float _deadline;
    private int _lastId;

    [TestCase(1, 0.08f)]
    [TestCase(2, 0.25f)]
    [TestCase(3, 0.12f)]
    public void MovingCast_RestoresPendingPhaseAndReleasesOnce(int rank, float delay)
    {
        BeginDraw();
        float start = _run.State.Time;
        _world.MoveInput = V2.UnitX;
        const float dt = 0.005f;
        for (int i = 0; i < Mathf.RoundToInt(delay / dt); i++)
            Frame(dt);
        if (rank >= 2)
            _effects.Apply(new CrosswindUpgrade(0.5f, 0.5f, false), this);
        if (rank == 3)
            _effects.Apply(new CrosswindUpgrade(0f, 0f, true), this);
        var waves = new List<CrescentWave>();
        _hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source is CrescentSource.Crosswind or CrescentSource.CrosswindCentre)
                waves.Add(e.Wave);
        });
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        float phase = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        float held = _run.State.Time;
        _effects.Apply(new Crosswind(), this);
        for (int i = 0; i < 80 && waves.Count == 0; i++)
        {
            Frame(dt);
            if (i == 39)
            {
                Assert.That(_bones["handslot.r"].position.x, Is.LessThan(_bones["handslot.l"].position.x));
                Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
                var wrist = _bones["wrist.r"].position;
                _view.Step(0);
                _animator.Update(0);
                Assert.That(Vector3.Distance(_bones["wrist.r"].position, wrist), Is.LessThan(0.0001f));
            }
        }
        Assert.That(_run.State.Time - held, Is.EqualTo(0.375f).Within(dt + 0.0001f));
        Assert.That(waves.Count, Is.EqualTo(rank == 3 ? 3 : 2));
        Assert.That(waves.Count(w => w.Source == CrescentSource.Crosswind), Is.EqualTo(2));
        Assert.That(waves.Select(w => w.HalfWidth), Is.All.EqualTo(rank == 1 ? 0.75f : 1.25f));
        Assert.That(waves.Select(w => (w.Range, w.Speed)), Is.All.EqualTo((14f, 12f)));
        Assert.That(_animator.GetFloat("Crosswind Time"), Is.EqualTo(22f / 30).Within(0.001f));
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1));
        float reaction = _animator.GetLayerWeight(5);
        var combined = _bones["head"].localRotation;
        _animator.SetLayerWeight(5, 0);
        _animator.Update(0);
        var clip = _animator.runtimeAnimatorController.animationClips.Single(c => c.name == "Crosswind");
        clip.SampleAnimation(_reference, clip.length * 22f / 30);
        foreach (string bone in new[] { "wrist.l", "wrist.r", "Longsash1", "chest", "Ponytail2" })
            Assert.That(Quaternion.Angle(_bones[bone].localRotation, _sample[bone].localRotation), Is.LessThan(0.2f));
        Assert.That(_bones["handslot.r"].position.x - _bones["handslot.l"].position.x, Is.GreaterThan(0.5f));
        _animator.SetLayerWeight(5, reaction);
        _animator.Update(0);
        Assert.That(Quaternion.Angle(combined, _bones["head"].localRotation), Is.LessThan(0.1f));
        while (_shots.Count == 0 && _run.State.Time - start < 0.6f)
            Frame(dt);
        if (delay < Draw)
            Assert.That(_run.State.Time - start, Is.EqualTo(Draw + 0.375f).Within(0.006f));
        Assert.That(_shots.Single().Stroke, Is.EqualTo(CrescentStroke.Right));
        for (int i = 0; i < 22; i++)
            Frame(dt);
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(phase));
    }

    [Test]
    public void ThresholdDuringDraw_ChargesSnapshotAndSpendOnlyOnRelease()
    {
        BeginDraw();
        for (int i = 0; i < 700 && !(_run.State.FlowPoints == 4 && _deadline > _run.State.Time); i++)
            Frame(0.005f);
        Assert.That(_shots.Count, Is.EqualTo(4));
        _effects.Apply(new ModifyStat(PlayerStat.FlowThreshold, ModifierKind.Flat, -1), this);
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(3));
        _world.Enemies[0].BehindCover = true;
        for (int i = 0; i < 160; i++)
            Frame(0.005f);
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(3));
        _world.Enemies[0].BehindCover = false;
        _combat.Weapon.FireRate.Base = 2;
        for (int i = 0; i < 450 && _shots.Count < 8; i++)
            Frame(0.005f);
        Assert.That(_shots.Skip(4).Select(s => s.Stroke), Is.EqualTo(new[]
            { CrescentStroke.Twin, CrescentStroke.TwinB, CrescentStroke.Twin, CrescentStroke.Right }));
        Assert.That(_run.State.TranceRemaining, Is.Zero);
    }

#if UNITY_EDITOR
    [TestCase(BladeGesture.Fan, 1)]
    [TestCase(BladeGesture.Fan, 2)]
    [TestCase(BladeGesture.Fan, 3)]
    [TestCase(BladeGesture.Fan, 4)]
    [TestCase(BladeGesture.Summon, 1)]
    [TestCase(BladeGesture.Summon, 2)]
    [TestCase(BladeGesture.Summon, 3)]
    [TestCase(BladeGesture.Cuts, 1)]
    [TestCase(BladeGesture.Cuts, 2)]
    [TestCase(BladeGesture.Cuts, 3)]
    public void BladeTiming_PreservesReleasesThroughRateChangesAndGlide(BladeGesture gesture, int rank)
    {
        bool fan = gesture == BladeGesture.Fan;
        bool cuts = gesture == BladeGesture.Cuts;
        _view.GetComponent<PathLookView>().Apply(UnityEditor.AssetDatabase.LoadAssetAtPath<PathLook>(
            "Assets/_Project/Data/Paths/BladedancerLook.asset"), false);
        var game = new AxeMasterCampaignDriver();
        var target = game.Read<RunState, EnemySystem>(_run.State, "Enemies", true).Registry.Alive[0];
        target.Health.MaxHp.Base = 100000;
        target.Health.Heal(100000);
        for (int i = 2; i <= rank; i++)
            _effects.Apply(cuts ? new ThousandCutsUpgrade(i) : fan ? new FanOfBladesUpgrade(i) : new DancingBladesUpgrade(i), new object());
        IEffect skill = cuts ? new ThousandCuts() : fan ? new FanOfBlades() : new DancingBlades();
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        int releases = 0, projectiles = 0, dropped = 0, mixed = 0;
        float start = 0f, duration = 0f;
        _hub.Subscribe<BladeCastStarted>(e =>
        {
            start = _run.State.Time;
            duration = e.Duration;
        });
        _hub.Subscribe<BladeCastEnded>(e =>
        {
            if (e.Released)
                releases++;
            else
                dropped++;
        });
        _hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source == CrescentSource.Fan)
            {
                projectiles++;
                Assert.That((e.Wave.Speed, e.Wave.Range, e.Wave.HalfWidth), Is.EqualTo((12f, 12f, 0.24f)));
            }
        });
        BeginDraw(); // Wait for stage arrival before requesting the first Glide.
        int scenario = 0;
        foreach (float rate in new[] { BaseRate, 1.6f, 2f, 20f })
        {
            _combat.Weapon.FireRate.Base = rate;
            foreach (float dt in new[] { 0.005f, 0.01f, 0.025f, 0.05f })
            {
                _world.Enemies[0].Position = V3.UnitZ * 2.15f;
                _world.MoveInput = V2.UnitX;
                _run.MovementSkill();
                float offset = scenario % 3 == 0 ? 0.06f : scenario % 3 == 1 ? 0.27f : 0.48f;
                // Split the last approach frame so 480 ms cannot round to the landing at 500 ms.
                for (float elapsed = 0; elapsed < offset - 0.00001f; elapsed += dt)
                    Frame(Mathf.Min(dt, offset - elapsed));
                Assert.That(_run.State.IsGliding, Is.True, $"scenario {scenario}");
                Assert.That(_run.State.GlideProgress, Is.EqualTo(offset * 2f).Within(0.001f));
                int shots = _shots.Count;
                int left = _run.State.TranceRemaining;
                _effects.Apply(skill, this);
                Assert.That(start, Is.EqualTo(_run.State.Time));
                for (int i = 0; i < 80; i++)
                {
                    if (i == 1)
                    {
                        _world.Enemies[0].Position *= -1;
                        _world.MoveInput *= -1;
                    }
                    Frame(dt);
                    if (releases > scenario)
                        break;
                    Assert.That(_shots.Count, Is.EqualTo(shots));
                    if (left > 0)
                        Assert.That(_run.State.TranceRemaining, Is.EqualTo(left));
                    var frozen = _bones["hand.r"].position;
                    _view.Step(0);
                    _animator.Update(0);
                    Assert.That(Vector3.Distance(_bones["hand.r"].position, frozen), Is.LessThan(0.0001f));
                }
                Assert.That(releases, Is.EqualTo(++scenario));
                Assert.That(_run.State.Time - start, Is.EqualTo(duration).Within(dt + 0.0001f));
                Assert.That(_animator.GetFloat("Crosswind Time"), Is.EqualTo(cuts ? 19f / 25f : fan ? 22f / 30f : 0.13f).Within(0.001f));
                if (_shots.Count > shots)
                    mixed++;
                else
                    Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
                Assert.That(_run.State.Orbit.Count, Is.EqualTo(fan || cuts ? 0 : rank == 1 ? 3 : 5));
                for (int i = 0; i < Mathf.CeilToInt(0.85f / dt); i++)
                    Frame(dt);
                Assert.That(_shots.Count, Is.GreaterThan(shots));
                Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
                Assert.That(projectiles, Is.EqualTo(scenario * (!fan ? 0 : rank == 1 ? 5 : rank == 4 ? 14 : 7)));
                // Advance the actual Glide recharge and active lifetime before the next sample.
                for (int i = 0; i < 100 && (_run.State.Orbit.Count > 0 || _run.State.MovementSkillCooldownFraction > 0); i++)
                    Frame(0.05f);
                Assert.That(_run.State.Orbit.Count, Is.Zero);
                Assert.That(_run.State.MovementSkillCooldownFraction, Is.Zero);
            }
        }
        _effects.Apply(skill, this);
        _world.Enemies[0].BehindCover = true;
        for (int i = 0; i < 12; i++)
            Frame(0.05f);
        Assert.That(dropped, Is.EqualTo(1));
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
        TestContext.WriteLine($"gesture={gesture} rank={rank} casts={releases} sameFrame={mixed} primary={_shots.Count} flights={projectiles}");
    }
#endif

    [Test]
    public void LiveSweep_MaskedComboWithCastAndRetarget()
    {
        var skin = _view.GetComponentInChildren<SkinnedMeshRenderer>();
        var verts = new List<Vector3>();
        var source = _bones["WarFan.l"].GetComponent<MeshFilter>().sharedMesh;
        Assert.That(_bones["WarFan.r"].GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(source));
        var mesh = new Mesh();
        try
        {
            BeginDraw();
            const float delta = 1f / 120;
            for (int i = 0; i < 980; i++)
            {
                if (i == 9 || i == 417)
                    _effects.Apply(new Crosswind(), this);
                _world.MoveInput = i < 35 || i >= 890 ? V2.Zero : i % 60 < 30 ? V2.UnitX : -V2.UnitX;
                _world.Enemies[0].Position = i % 160 < 80 ? V3.UnitZ : -V3.UnitZ;
                _world.Enemies[0].BehindCover = i >= 870;
                Frame(delta);
                skin.BakeMesh(mesh, true);
                mesh.GetVertices(verts);
                var bounds = skin.localBounds;
                foreach (var vertex in verts)
                    if (!bounds.Contains(vertex))
                        Assert.Fail($"Skin escaped bounds at sample {i}, {vertex}");
            }
            Assert.That(_shots.Count, Is.GreaterThanOrEqualTo(9));
            Assert.That(_animator.GetLayerWeight(4), Is.Zero);
            Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
        }
        finally
        {
            Object.DestroyImmediate(mesh);
        }
    }

    [Test]
    public void LiveSweep_FourChargesReturnToRight() => LastTwin_OnlyFinaleTurnsThenRightOnBeat(false);

    [Test]
    public void DestroyDuringCast_DetachesClearFromSurvivingAnimator()
    {
        BeginDraw();
        _effects.Apply(new Crosswind(), this);
        for (int i = 0; i < 16; i++)
            Frame(0.01f);
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
        Object.DestroyImmediate(_view);
        // A leaked StageCleared subscription would reset both sentinel weights.
        _animator.SetLayerWeight(layer, 0.75f);
        _animator.SetLayerWeight(_layer, 0.25f);
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(0.75f));
        Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(0.25f));
        Assert.That(_shots, Is.Empty);
    }

    [Test]
    public void ReactionFilter([Values("idle", "run", "draw", "cut", "cast", "glide", "finale")] string phase,
        [Values("direct", "blocked", "shield", "overflow", "periodic")] string kind)
    {
        _world.Enemies[0].Position = V3.UnitZ * 4;
        if (phase == "finale")
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        BeginDraw();
        if (phase == "idle" || phase == "run")
        {
            _world.Enemies[0].BehindCover = true;
            if (phase == "run")
                _world.MoveInput = V2.UnitX;
            for (int i = 0; i < 80; i++)
                Frame(0.01f);
        }
        if (phase == "cast")
        {
            _effects.Apply(new Crosswind(), this);
            for (int i = 0; i < 16; i++)
                Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(4), Is.Positive);
        }
        if (phase == "cut")
            for (int i = 0; i < 16; i++)
                Frame(0.01f);
        if (phase == "glide")
        {
            _world.MoveInput = V2.UnitX;
            _run.MovementSkill();
            for (int i = 0; i < 18; i++)
                Frame(0.01f);
            Assert.That(_run.State.IsGliding && !_run.State.HasGlideProtection, Is.True);
        }
        if (phase == "finale")
        {
            for (int i = 0; i < 560 && _finaleId < 0; i++)
                Frame(0.01f);
            Assert.That(_finaleId, Is.Positive);
        }
        if (kind == "shield" || kind == "overflow")
            _combat.Health.GrantShield(kind == "shield" ? 6f : 2f, this);
        if (kind == "blocked")
            _combat.Health.SetExternalInvulnerable(true);
        var hit = kind == "periodic" ? _combat.ApplyPulse(5, _run.State.Time) : _combat.ApplyDamage(5, _run.State.Time);
        Assert.That(hit.ToHp, Is.EqualTo(kind is "shield" or "blocked" ? 0f : kind == "overflow" ? 3f : 5f));
        for (int i = 1; i <= 27; i++)
        {
            Frame(0.01f);
            bool recoil = i < 25 && (kind is "direct" or "overflow");
            Assert.That(_animator.GetLayerWeight(5), Is.EqualTo(recoil ? 1f : 0f));
            if (i == 6)
            {
                var before = _bones["head"].position;
                _view.Step(0);
                _animator.Update(0);
                Assert.That(Vector3.Distance(before, _bones["head"].position), Is.LessThan(0.001f));
            }
        }
        if (kind == "direct")
        {
            for (int i = 0; i < 50; i++)
                Frame(0.01f);
            Assert.That(_combat.ApplyDamage(2, _run.State.Time).ToHp, Is.Positive);
            Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(5), Is.EqualTo(1));
        }
    }

    [Test]
    public void ChargePairs([Values(3, 4)] int charges, [Values(false, true)] bool finale)
    {
        if (charges == 4)
            _effects.Apply(new ModifyStat(PlayerStat.TranceShots, ModifierKind.Flat, 1f), this);
        if (finale)
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        int rings = 0;
        _hub.Subscribe<GrandFinaleStarted>(_ => rings++);
        BeginDraw();
        int last = 5 + charges;
        float fired = 0;
        for (int i = 0; i < 850 && _shots.Count <= last; i++)
        {
            int before = _shots.Count;
            Frame(0.01f);
            if (before == last - 1 && _shots.Count == last)
            {
                fired = _run.State.Time;
                Assert.That(_run.State.TranceRemaining, Is.Zero);
                Assert.That(_shots[^1].Source, Is.EqualTo(CrescentSource.Trance));
                Assert.That(_shots[^1].Stroke, Is.EqualTo(charges == 3 ? CrescentStroke.Twin : CrescentStroke.TwinB));
                Assert.That(_finaleId, Is.EqualTo(finale ? _shots[^1].ReleaseId : -1));
                // Remove the target from this wave's path after the real cut.
                _world.Enemies[0].Position = V3.UnitX * 5;
            }
        }
        Assert.That(rings, Is.EqualTo(finale ? 1 : 0));
        Assert.That(_shots.Count, Is.EqualTo(last + 1));
        Assert.That(_shots[^1].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(_run.State.Time - fired, Is.EqualTo(Period).Within(0.011f));
        Assert.That(Mathf.DeltaAngle(_view.transform.localEulerAngles.y, 0), Is.EqualTo(0f).Within(.01f));
    }


    private void Frame(float dt)
    {
        _world.Dt = dt;
        _intents.Clear();
        int before = _shots.Count;
        if (_run.IsRunning)
        {
            _run.Tick(_world);
            _player.Apply(_intents.PlayerMove, dt);
        }
        _view.Step(dt);
        _animator.Update(dt);
        Assert.That(Vector3.Distance(_bones["root"].position, _player.transform.position), Is.LessThan(0.001f));
        if (before == _shots.Count)
            return;

        var shot = _shots[before];
        string take = shot.Stroke switch
        {
            _ when shot.ReleaseId == _finaleId => "Grand Finale",
            CrescentStroke.Right => "Right Slash",
            CrescentStroke.Left => "Left Slash",
            CrescentStroke.TwinB => "Twin Slash B",
            _ => shot.Source == CrescentSource.Trance && (before == 0 || _shots[before - 1].Source != CrescentSource.Trance)
                ? "Trance Opening" : "Twin Slash A",
        };
        Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f), take);
        Assert.That(_animator.GetFloat(take + " Time"), Is.EqualTo(0.25f), take);
        // Check the actual blended skeleton against the authored cutting frame.
        var clip = _animator.runtimeAnimatorController.animationClips.First(c => c.name == take);
        clip.SampleAnimation(_reference, 0.25f * clip.length);
        bool recoiling = _animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.FlinchLayer)) > 0f;
        foreach (string bone in new[] { "spine", "chest", "upperarm.l", "upperarm.r", "hand.l", "hand.r", "Ponytail2", "Longsash1" })
        {
            if (recoiling && bone is "chest" or "Ponytail2" or "Longsash1")
                continue;
            Assert.That(Quaternion.Angle(_bones[bone].localRotation, _sample[bone].localRotation),
                Is.LessThan(0.2f), $"release {before + 1}, {take}, {bone}");
        }
    }

    private float PendingStrike(int releases, bool glide, bool protectedOpening = false)
    {
        // Keep the frog outside melee range so only the test hit can start i-frames.
        _world.Enemies[0].Position = V3.UnitZ * 5f;
        BeginDraw();
        for (int i = 0; i < 400 && _shots.Count < releases; i++)
            Frame(0.01f);
        Assert.That(_shots.Count, Is.EqualTo(releases));
        float last = _run.State.Time;
        _world.MoveInput = V2.UnitX;
        int midDraw = Mathf.RoundToInt((Period - Draw / 2f) / 0.01f);
        for (int i = 0; i < midDraw; i++)
        {
            if (glide && i == midDraw - (protectedOpening ? 4 : 22))
                _run.MovementSkill();
            Frame(0.01f);
        }
        Assert.That(_run.State.IsGliding, Is.EqualTo(glide));
        Assert.That(_combat.Weapon.IsSwinging, Is.True);
        return last;
    }

    [TestCase("Direct", false)]
    [TestCase("Direct", true)]
    [TestCase("Blocked", false)]
    [TestCase("Blocked", true)]
    [TestCase("Shield", false)]
    [TestCase("Shield", true)]
    [TestCase("Pulse", false)]
    [TestCase("Pulse", true)]
    public void MidDrawDamage_OnlyDirectHpLossFlinchesAndTheNextCutStaysOnBeat(string hit, bool glide)
    {
        int releases = glide ? 5 : 1;
        float last = PendingStrike(releases, glide, hit == "Blocked");
        int flow = _run.State.FlowPoints;
        int charges = _run.State.TranceRemaining;
        Assert.That(glide ? charges : flow, Is.EqualTo(glide ? 3 : 1));
        if (hit == "Shield")
            _combat.Health.GrantShield(10f, this);
        if (hit == "Blocked" && !glide)
            _combat.Health.SetExternalInvulnerable(true);
        float now = _run.State.Time;
        DamageResult damage = hit == "Pulse" ? _combat.ApplyPulse(5f, now) : _combat.ApplyDamage(5f, now);
        Assert.That(damage.Blocked, Is.EqualTo(hit == "Blocked"));
        Assert.That(damage.ToHp, Is.EqualTo(hit is "Pulse" or "Direct" ? 5f : 0f));
        if (hit == "Shield")
            Assert.That(_combat.Health.GrantedShieldOf(this), Is.EqualTo(5f));
        int flinch = _animator.GetLayerIndex(DervishAnimatorView.FlinchLayer);
        _world.MoveInput = -V2.UnitX;
        float released = 0f;
        for (int i = 1; i <= 27; i++)
        {
            Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(flinch), Is.EqualTo(hit == "Direct" && i < 25 ? 1f : 0f));
            // Walking reverses through two 60 ms ramps. Glide steers immediately.
            float expected = glide ? -12f : Mathf.Lerp(3.1f, -3.1f, i / 12f);
            Assert.That(_player.Velocity.x, Is.EqualTo(expected).Within(0.001f));
            if (_shots.Count == releases)
            {
                Assert.That(_run.State.FlowPoints, Is.EqualTo(flow));
                Assert.That(_run.State.TranceRemaining, Is.EqualTo(charges));
            }
            else if (released == 0f)
                released = _run.State.Time;
        }
        Assert.That(released - last, Is.EqualTo(Period).Within(0.011f));
        Assert.That(_shots[releases].Stroke, Is.EqualTo(glide ? CrescentStroke.Twin : CrescentStroke.Left));
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(glide ? charges - 1 : 0));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void WindBarrier_OnlyOverflowRecoilsAndClearDropsThePausedPose(bool overflow)
    {
        _effects.Apply(new ModifyStat(PlayerStat.WindBarrierFraction, ModifierKind.Flat, 0.15f), this);
        PendingStrike(1, true);
        for (int i = 0; i < 30; i++)
            Frame(0.01f);
        float barrier = _run.State.WindBarrierRemaining;
        Assert.That(barrier, Is.Positive);
        float excess = overflow ? 3f : 0f;
        var damage = _combat.ApplyDamage(barrier + excess, _run.State.Time);
        Assert.That(damage.ToHp, Is.EqualTo(excess).Within(0.001f));
        Assert.That(_run.State.WindBarrierRemaining, Is.Zero);
        Frame(0.03f);
        int layer = _animator.GetLayerIndex(DervishAnimatorView.FlinchLayer);
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(overflow ? 1f : 0f));
        var head = _bones["head"].localRotation;
        _view.Step(0f);
        _animator.Update(0f);
        Assert.That(Quaternion.Angle(head, _bones["head"].localRotation), Is.LessThan(0.1f));
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        _view.Step(0.01f);
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LethalMidDraw_LandsKneelsBowsAndHoldsBothFansAfterRunEnd(bool glide)
    {
        PendingStrike(5, glide);
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(3));
        Assert.That(_combat.ApplyDamage(10000f, _run.State.Time).Killed, Is.True);
        int death = _animator.GetLayerIndex(DervishAnimatorView.DeathLayer);
        int flinch = _animator.GetLayerIndex(DervishAnimatorView.FlinchLayer);
        float Height(string name) => _bones[name].position.y - _player.Position.y;
        for (int i = 1; i <= 190; i++)
        {
            Frame(0.01f);
            Assert.That(_animator.GetLayerWeight(flinch), Is.Zero);
            if (i == 16)
            {
                Assert.That(_animator.GetLayerWeight(death), Is.EqualTo(1f));
                Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
                Assert.That(_bones["Glide Shadow"].GetComponent<SpriteRenderer>().enabled, Is.False);
                Assert.That(Height("foot.l"), Is.InRange(0.088f, 0.132f));
                Assert.That(Height("hand.l"), Is.GreaterThan(0.85f));
            }
            if (i == 70)
            {
                Assert.That(Height("lowerleg.l"), Is.LessThan(0.1714f));
                Assert.That(Height("lowerleg.r"), Is.LessThan(0.1714f));
                Assert.That(Height("head"), Is.GreaterThan(0.75f));
            }
            if (i == 100)
                Assert.That(Height("head"), Is.InRange(0.66f, 0.791f));
        }
        Assert.That(_run.IsRunning, Is.False);
        Assert.That(_shots.Count, Is.EqualTo(5));
        Assert.That(_run.State.TranceRemaining, Is.Zero);
        Assert.That(_run.State.InFlightCrescents.Length, Is.Zero);
        Assert.That(Height("head"), Is.EqualTo(0.38347f).Within(0.002f));
        Assert.That(Mathf.Abs(_player.transform.InverseTransformPoint(_bones["head"].position).x), Is.GreaterThan(0.6f));
        foreach (string side in new[] { ".l", ".r" })
        {
            var fan = _bones["WarFan" + side];
            Assert.That(fan.parent, Is.EqualTo(_bones["handslot" + side]));
            Assert.That(Height(fan.name), Is.EqualTo(side == ".l" ? 0.12986f : 0.29676f).Within(0.002f));
        }
        var final = _bones.ToDictionary(p => p.Key, p => p.Value.position);
        Frame(2f);
        foreach (var bone in _bones)
            Assert.That(Vector3.Distance(bone.Value.position, final[bone.Key]), Is.LessThan(0.001f), bone.Key);
    }

    [Test]
    public void TakeoffFlightAndLanding_EachReleaseOverSteerableLegs()
    {
        BeginDraw();
        _combat.Weapon.FireRate.Add(new Modifier(ModifierKind.Flat, 5f - BaseRate, this));
        // Start on a fresh five-per-second beat after the original swing.
        for (int i = 0; i < Mathf.FloorToInt(Period / 0.01f); i++)
            Frame(0.01f);
        int first = _shots.Count;
        var phases = new List<float>();
        _run.MovementSkill();
        for (int i = 0; i < 64; i++)
        {
            _world.MoveInput = i < 17 || i >= 35 ? V2.UnitX : -V2.UnitX;
            int before = _shots.Count;
            Frame(0.01f);
            if (_shots.Count != before)
                phases.Add(_run.State.GlideProgress);
            if (_run.State.IsGliding)
                Assert.That(_player.Velocity.x, Is.EqualTo(12f * _world.MoveInput.X).Within(0.001f));
            Assert.That(_animator.GetFloat("MoveX"), Is.Not.Zero, $"frame {i}");
            Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f), $"frame {i}");
        }
        Assert.That(phases.Count, Is.EqualTo(3));
        Assert.That(phases[0], Is.InRange(0.01f, 0.25f));
        Assert.That(phases[1], Is.InRange(0.35f, 0.65f));
        Assert.That(phases[2], Is.InRange(0.8f, 0.99f));
        Assert.That(_shots.Skip(first).Select(s => s.Stroke), Is.EqualTo(new[]
            { CrescentStroke.Left, CrescentStroke.Twin, CrescentStroke.Right }));
        Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.GlideLayer)), Is.Zero);
        Assert.That(_player.Velocity.x, Is.EqualTo(3.1f).Within(0.001f));
    }

    [Test]
    public void Glide_DipsSpreadsAndSettlesOverGroundShadow()
    {
        BeginDraw();
        _world.Enemies[0].BehindCover = true;
        for (int i = 0; i < 60; i++)
            Frame(0.01f);
        var shadow = _bones["Glide Shadow"].GetComponent<SpriteRenderer>();
        float Height(string name) => _bones[name].position.y - _player.Position.y;
        float standing = Height("hips");
        _world.MoveInput = V2.UnitY;
        _run.MovementSkill();
        for (int i = 1; i <= 65; i++)
        {
            if (i == 36)
                _world.MoveInput = V2.Zero;
            Frame(0.01f);
            if (i < 50)
            {
                Assert.That(shadow.enabled, Is.True);
                Assert.That(shadow.sprite, Is.Not.Null);
                Assert.That(shadow.sharedMaterial, Is.Not.Null);
                Assert.That(Vector3.Distance(shadow.transform.position, _player.Position + Vector3.up * GroundLift.Height),
                    Is.LessThan(0.001f));
            }
            if (i == 5 || i == 48)
                Assert.That(Height("hips"), Is.LessThan(standing - 0.04f));
            if (i != 25)
                continue;
            Assert.That(Height("hips") - standing, Is.InRange(0.2f, 0.3f));
            Assert.That(Height("foot.r") - Height("foot.l"), Is.GreaterThan(0.05f));
            foreach (string side in new[] { ".l", ".r" })
            {
                Assert.That(_player.transform.InverseTransformPoint(_bones["foot" + side].position).z, Is.LessThan(-0.2f));
                Assert.That(Height("hand" + side), Is.GreaterThan(Height("chest")));
            }
        }
        Assert.That(shadow.enabled, Is.False);
        Assert.That(Height("hips"), Is.EqualTo(standing).Within(0.025f));
        Assert.That(_animator.GetFloat("MoveZ"), Is.Zero);
    }

    [Test]
    public void MidGlideCrosswind_CrossesThenSweepsAndRestoresPendingRight()
    {
        BeginDraw();
        float start = _run.State.Time;
        _world.MoveInput = V2.UnitX;
        _run.MovementSkill();
        for (int i = 0; i < 9; i++)
            Frame(0.01f);
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        int waves = 0;
        _hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source == CrescentSource.Crosswind)
                waves++;
        });
        _effects.Apply(new Crosswind(), this);
        for (int i = 0; i < 42 && waves == 0; i++)
        {
            _world.MoveInput = i < 18 ? V2.UnitX : -V2.UnitX;
            Frame(0.01f);
            Assert.That(_shots, Is.Empty);
            Assert.That(_player.Velocity.x, Is.EqualTo(12f * _world.MoveInput.X).Within(0.001f));
            if (i == 19)
            {
                Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
                Assert.That(_bones["handslot.r"].position.x, Is.LessThan(_bones["handslot.l"].position.x));
                Assert.That(_bones["handslot.l"].position.y, Is.EqualTo(_bones["chest"].position.y).Within(0.22f));
            }
        }
        Assert.That(waves, Is.EqualTo(2));
        Assert.That(_animator.GetFloat("Crosswind Time"), Is.EqualTo(22f / 30f).Within(0.001f));
        Assert.That(_run.State.IsGliding, Is.True);
        Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
        Assert.That(_bones["handslot.r"].position.x - _bones["handslot.l"].position.x, Is.GreaterThan(0.5f));
        for (int i = 0; i < 10 && _shots.Count == 0; i++)
            Frame(0.01f);
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
        Assert.That(_shots.Single().Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(_run.State.Time - start, Is.EqualTo(Draw + 0.375f).Within(0.011f));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LastTwin_OnlyFinaleTurnsThenRightOnBeat(bool finale)
    {
        _effects.Apply(new ModifyStat(PlayerStat.FlowThreshold, ModifierKind.Flat, -1f), this);
        _effects.Apply(new ModifyStat(PlayerStat.TranceShots, ModifierKind.Flat, 1f), this);
        if (finale)
            _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        BeginDraw();
        float turn = 0f;
        float last = 0f;
        for (int i = 0; i < 620 && _shots.Count < 9; i++)
        {
            _world.MoveInput = i % 40 < 20 ? V2.UnitX : V2.UnitY;
            float previous = _view.transform.localEulerAngles.y;
            int before = _shots.Count;
            Frame(0.01f);
            float yaw = _view.transform.localEulerAngles.y;
            if (before < 8)
                Assert.That(Mathf.DeltaAngle(0f, yaw), Is.EqualTo(0f).Within(0.01f));
            if (_shots.Count == 8 && before == 7)
                last = _run.State.Time;
            turn += Mathf.DeltaAngle(previous, yaw);
            Assert.That(_player.transform.forward.z, Is.EqualTo(1f).Within(0.001f));
            if (before >= 8)
            {
                Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f));
                Assert.That(_player.Velocity.magnitude, Is.Positive);
            }
        }
        Assert.That(_shots.Count, Is.EqualTo(9));
        Assert.That(_shots[7].Source, Is.EqualTo(CrescentSource.Trance));
        Assert.That(_shots[7].Stroke, Is.EqualTo(CrescentStroke.TwinB));
        Assert.That(_shots[7].Direction, Is.EqualTo(V3.UnitZ));
        Assert.That(_finaleId, Is.EqualTo(finale ? _shots[7].ReleaseId : -1));
        Assert.That(turn, Is.EqualTo(finale ? 360f : 0f).Within(0.1f));
        Assert.That(_shots[8].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(_run.State.Time - last, Is.EqualTo(Period).Within(0.011f));
    }

    [Test]
    public void CrosswindWithoutTarget_UnwindsWithoutAReleaseOrAFalseCut()
    {
        BeginDraw();
        _effects.Apply(new Crosswind(), this);
        _world.Enemies[0].BehindCover = true;
        int layer = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        bool? fired = null;
        _hub.Subscribe<CrosswindEnded>(e => fired = e.Released);
        for (int i = 0; i < 60; i++)
        {
            Frame(0.01f);
            Assert.That(_animator.GetFloat("Crosswind Time"), Is.LessThan(22f / 30f));
            if (i == 25)
                Assert.That(_animator.GetLayerWeight(layer), Is.EqualTo(1f));
        }
        Assert.That(fired, Is.False);
        Assert.That(_animator.GetLayerWeight(layer), Is.Zero);
        Assert.That(_shots, Is.Empty);
    }

    [Test]
    public void FinaleDuringGlide_PauseFreezesAndClearResetsBoth()
    {
        _effects.Apply(new ModifyStat(PlayerStat.GrandFinaleDamage, ModifierKind.Flat, 1f), this);
        BeginDraw();
        for (int i = 0; i < 550 && _finaleId < 0; i++)
            Frame(0.01f);
        Assert.That(_finaleId, Is.Positive);
        _world.MoveInput = V2.UnitX;
        _run.MovementSkill();
        for (int i = 0; i < Mathf.RoundToInt((Period - Draw) * 50f); i++)
            Frame(0.01f);
        Assert.That(_view.transform.localEulerAngles.y, Is.InRange(140f, 210f));
        Assert.That(_player.Velocity.x, Is.EqualTo(12f));
        var hand = _bones["hand.l"].position;
        var shadow = _bones["Glide Shadow"].GetComponent<SpriteRenderer>();
        Assert.That(shadow.enabled, Is.True);
        _view.Step(0f);
        _animator.Update(0f);
        Assert.That(Vector3.Distance(hand, _bones["hand.l"].position), Is.LessThan(0.001f));
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        Assert.That(_animator.GetLayerWeight(_animator.GetLayerIndex(DervishAnimatorView.GlideLayer)), Is.Zero);
        Assert.That(shadow.enabled, Is.False);
        Assert.That(_view.transform.localRotation, Is.EqualTo(Quaternion.identity));
    }

    [TestCase(BaseRate, 0.01f)]
    [TestCase(1.6f, 0.01f)]
    [TestCase(2f, 0.01f)]
    [TestCase(20f, 0.005f)]
    [TestCase(20f, 0.05f)]
    public void SteeringAndPointBlankReversals_MatchEveryRelease(float rate, float dt)
    {
        _combat.Weapon.FireRate.Add(new Modifier(ModifierKind.Flat, rate - BaseRate, this));
        float firstPhase = _animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        bool blended = false;
        // At one whole swing per tick, the sixth normal release precedes
        // contact from the fifth wave. Trance then replaces draw seven.
        int firstTwin = dt >= 1f / rate ? 6 : 5;
        for (int i = 0; i < 1000 && _shots.Count < firstTwin + 4; i++)
        {
            _world.MoveInput = i % 36 < 18 ? V2.UnitX : -V2.UnitX;
            _world.Enemies[0].Position = (_shots.Count % 2 == 0 ? 0.1f : -0.1f) * V3.UnitZ;
            Frame(dt);
            blended |= _animator.IsInTransition(_layer);
            if (_shots.Count > 0)
                Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f), $"frame {i}");
        }
        Assert.That(_shots.Take(3).Select(s => s.Stroke), Is.EqualTo(new[]
            { CrescentStroke.Right, CrescentStroke.Left, CrescentStroke.Twin }));
        Assert.That(_shots.Skip(firstTwin).Select(s => s.Stroke), Is.EqualTo(new[]
        {
            CrescentStroke.Twin, CrescentStroke.TwinB, CrescentStroke.Twin, CrescentStroke.Right,
        }));
        Assert.That(_shots.Skip(firstTwin).Take(3).Select(s => s.Source), Is.All.EqualTo(CrescentSource.Trance));
        var a = _shots[firstTwin];
        var b = _shots[firstTwin + 1];
        Assert.That(b.Damage, Is.EqualTo(a.Damage));
        Assert.That(b.HalfWidth, Is.EqualTo(a.HalfWidth));
        Assert.That(_shots.Select(shot => (shot.Speed, shot.Range)), Is.All.EqualTo((12f, 12f)));
        Assert.That(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, Is.GreaterThan(firstPhase));
        if (dt < 0.25f / rate)
            Assert.That(blended, Is.True);
    }

    [Test]
    public void LateContact_ReplacesDrawWithoutRestartingIt()
    {
        _world.Enemies[0].Position = V3.UnitZ * 8f;
        bool replaced = false;
        float start = 0f;
        _hub.Subscribe<CrescentStarted>(_ => start = _run.State.Time);
        _hub.Subscribe<TranceStarted>(e => replaced = e.ReplacementStroke.HasValue);
        for (int i = 0; i < 650 && _shots.Count < 6; i++)
            Frame(0.01f);
        Assert.That(_shots, Has.Count.EqualTo(6));
        Assert.That(replaced, Is.True);
        Assert.That(_shots[5].Source, Is.EqualTo(CrescentSource.Trance));
        Assert.That(_run.State.Time - start, Is.InRange(Draw, Draw + 0.011f));
    }

    private void BeginDraw()
    {
        for (int i = 0; i < 250 && !_combat.Weapon.IsSwinging; i++)
            Frame(0.01f);
        Assert.That(_combat.Weapon.IsSwinging, Is.True);
    }

    [Test]
    public void LostTarget_LowersTheDrawAndRetriesRightAtTheNewRate()
    {
        BeginDraw();
        _world.Enemies[0].BehindCover = true;
        _combat.Weapon.FireRate.Add(new Modifier(ModifierKind.Flat, 8f - BaseRate, this));
        for (int i = 0; i < Mathf.CeilToInt(Period / 0.01f) + 1; i++)
        {
            Frame(0.01f);
            Assert.That(_animator.GetFloat("Right Slash Time"), Is.LessThan(0.25f));
        }
        Assert.That(_shots, Is.Empty);
        Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
        _world.Enemies[0].BehindCover = false;
        BeginDraw();
        Assert.That(_combat.Weapon.SwingSeconds, Is.EqualTo(0.125f));
        for (int i = 0; i < 20; i++)
            Frame(0.01f);
        Assert.That(_shots.Select(s => s.Stroke), Is.EqualTo(new[] { CrescentStroke.Right, CrescentStroke.Left }));
    }

    [Test]
    public void PauseAndClear_FreezeThenDropSecondaryMotionAndPendingDraw()
    {
        BeginDraw();
        for (int i = 0; i < 9; i++)
            Frame(0.01f);
        Assert.That(_animator.GetLayerWeight(_layer), Is.EqualTo(1f));
        var hair = _bones["Ponytail2"].localRotation;
        var sash = _bones["Longsash1"].localRotation;
        var hand = _bones["hand.r"].localRotation;
        _view.Step(0f);
        _animator.Update(0f);
        Assert.That(Quaternion.Angle(hair, _bones["Ponytail2"].localRotation), Is.LessThan(0.1f));
        Assert.That(Quaternion.Angle(sash, _bones["Longsash1"].localRotation), Is.LessThan(0.1f));
        Assert.That(Quaternion.Angle(hand, _bones["hand.r"].localRotation), Is.LessThan(0.1f));
        _hub.Publish(new StageCleared(1, V3.Zero, default));
        _view.Step(0.01f);
        _animator.Update(0.01f);
        Assert.That(_animator.GetLayerWeight(_layer), Is.Zero);
        Assert.That(_shots, Is.Empty);
    }
}
