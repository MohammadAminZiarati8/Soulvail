#if UNITY_EDITOR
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
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using V2 = System.Numerics.Vector2;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BladedancerMotionTests : DervishVisualFixture
{
    private const float Dt = 1f / 120f;

    [UnityTest, Timeout(600000)]
    public IEnumerator ThousandCutsAndOverlap([Values("mode.jungle", "mode.sunscar")] string mode)
    {
        yield return Start(mode);
        var look = UnityEditor.AssetDatabase.LoadAssetAtPath<PathLook>("Assets/_Project/Data/Paths/BladedancerLook.asset");
        _pose.GetComponent<PathLookView>().Apply(look, false);
        var fans = _pose.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("WarFan."))
            .OrderBy(f => f.name).ToArray();
        Assert.That(fans.Length, Is.EqualTo(2));
        var grips = fans.Select(f => (f.transform.parent, f.transform.localPosition, f.transform.localRotation)).ToArray();
        var skills = _game.Read<RunState, SkillRunner>(State, "Skills", true);
        void Add(string name, ActiveSpec spec)
        {
            var id = new ContentId("skill.bladedancer." + name);
            skills.Add(new SkillSpec(id, new LocKey("skill.name"), new LocKey("skill.desc"),
                SkillKind.Active, System.Array.Empty<IEffect>(), spec));
            _game.Run.SetAutoCast(id, false);
        }
        Add("dancingblades", new DancingBlades().Active());
        Add("fanofblades", new FanOfBlades().Active());
        Add("thousandcuts", new ThousandCuts().Active());
        var views = _game.Resolve<EnemyViews>();
        var flashes = new Dictionary<EnemyHitFeedback, System.Action<float>>();
        var tick = typeof(EnemyHitFeedback).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance);
        var origin = _player.Position + Vector3.forward * (mode == "mode.jungle" ? 5.5f : 0f);
        bool capture = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));
        var cast = _animator.GetLayerIndex(DervishAnimatorView.CastLayer);
        var strikes = _animator.GetLayerIndex(DervishAnimatorView.StrikeLayer);
        var crowd = new Dictionary<int, EnemyView>();
        Aim();
        _body.transform.position = origin + Vector3.forward * 3.2f;
        crowd.Add(_target.Id, _body);
        var hits = new List<BladeCut>();
        int finale = -1, peak = 0, contacts = 0;
        bool pending = false;
        using var cuts = _game.Hub.Subscribe<BladeCut>(hits.Add);
        using var ring = _game.Hub.Subscribe<GrandFinaleStarted>(e => finale = e.Ring.ReleaseId);
        using var orbit = _game.Hub.Subscribe<OrbitHit>(_ => contacts++);
        using var draw = _game.Hub.Subscribe<CrescentStarted>(e =>
            pending = State.TranceRemaining == 2 && Mathf.Abs(e.SwingSeconds - 1f / 1.75f) < 0.0001f);
        using var bake = new BladePoseSamples(_pose, fans, mode);
        for (int pass = 0; pass < 2; pass++)
        {
            bool mixed = pass == 1;
            if (mixed)
            {
                ApplyPassives();
                for (int i = 2; i <= 4; i++)
                    _effects.Apply(new FanOfBladesUpgrade(i), this);
                for (int i = 2; i <= 3; i++)
                    _effects.Apply(new DancingBladesUpgrade(i), this);
                foreach (var offset in new[] { new Vector3(-2, 0, 3.9f), new Vector3(2, 0, 3.9f),
                    new Vector3(-1.3f, 0, 1.95f), new Vector3(1.3f, 0, 1.95f) })
                {
                    var agent = _game.Enemies.Spawn(new ContentId("enemy.frog"), (origin + offset).ToNum());
                    agent.Health.MaxHp.Base = 10000;
                    agent.Health.Heal(10000);
                    Assert.That(views.TryGet(agent.Id, out var view), Is.True);
                    crowd.Add(agent.Id, view);
                }
            }
            var source = new object();
            for (int rank = 1; rank <= 3; rank++)
            {
                if (rank > 1)
                    _effects.Apply(new ThousandCutsUpgrade(rank), source);
                for (int motion = 0; motion < (mixed ? 3 : 1); motion++)
                {
                    string label = $"{(mixed ? "Mix" : "Solo")}{rank}-{motion}";
                    _world.MoveInput = V2.Zero;
                    _player.Teleport(origin - Vector3.right * (motion == 0 ? 0f : motion == 1 ? 1.6f : 2f));
                    Frames(30, crowd, Dt, true);
                    if (mixed)
                    {
                        pending = false;
                        for (int i = 0; i < 1600 && !pending; i++)
                            Frames(1, crowd, Dt, true);
                        Assert.That(pending, Is.True, label);
                        // Let the penultimate Twin release and enter recovery. The three
                        // gestures then reserve the next draw immediately before Finale.
                        Frames(54, crowd, Dt, true);
                        Assert.That(State.TranceRemaining, Is.EqualTo(1), label);
                        Assert.That(State.PerfectRhythmStacks, Is.EqualTo(5));
                    }
                    skills.Reset();
                    hits.Clear();
                    _shots.Clear();
                    finale = -1;
                    int first = mixed ? 96 : 18;
                    bool forward = false, glided = false;
                    int count = mixed ? 360 : 240;
                    for (int frame = 0; frame < count; frame++)
                    {
                        if (mixed && frame == 18)
                            _game.Run.CastSkill(0);
                        if (mixed && frame == 57)
                            _game.Run.CastSkill(1);
                        if (frame == first)
                        {
                            _game.Run.CastSkill(2);
                            if (motion == 1)
                                _world.MoveInput = V2.UnitX;
                        }
                        if (frame == first + 12 && motion == 2)
                        {
                            _world.MoveInput = V2.UnitX;
                            _game.Run.MovementSkill();
                        }
                        if (frame == first + 72 && motion == 2)
                            _world.MoveInput = V2.Zero;
                        StepFlashes(views, flashes, tick, Dt);
                        Frames(1, crowd, Dt, true);
                        peak = Mathf.Max(peak, _batch.vertexCount);
                        if (frame >= first && frame < first + 38)
                            glided |= State.IsGliding;
                        if (frame == first + 24)
                        {
                            Assert.That(_animator.GetLayerWeight(cast), Is.EqualTo(1f), label);
                            Assert.That(_animator.GetCurrentAnimatorStateInfo(cast).IsName("Thousand Cuts"), Is.True);
                            Assert.That(glided, Is.EqualTo(motion == 2));
                            var frozen = (State.Time, State.Orbit.Angle, hits.Count, _animator.GetFloat("Crosswind Time"));
                            yield return null;
                            Assert.That((State.Time, State.Orbit.Angle, hits.Count, _animator.GetFloat("Crosswind Time")), Is.EqualTo(frozen));
                        }
                        if (frame >= first - 6 && frame < first + 174)
                            bake.Sample(label, frame, State);
                        if (mixed && !forward && finale > 0)
                        {
                            Assert.That(_shots.Any(w => w.ReleaseId == finale && w.Source == CrescentSource.Trance), Is.True);
                            Assert.That(_animator.GetLayerWeight(cast), Is.Zero);
                            Assert.That(_animator.GetLayerWeight(strikes), Is.EqualTo(1f));
                            Assert.That(_animator.GetFloat("Grand Finale Time"), Is.EqualTo(0.25f));
                            Assert.That(State.InFlightFinales.Length, Is.EqualTo(1));
                            Assert.That(State.Orbit.Count, Is.EqualTo(5));
                            Assert.That(hits.Count, Is.InRange(1, 4));
                            Assert.That(_shots.Count(w => w.Source == CrescentSource.Razor), Is.EqualTo(3));
                            Assert.That(_shots.Count(w => w.Source == CrescentSource.Fan), Is.EqualTo(14));
                            Assert.That(State.InFlightCrescents.ToArray().Any(w => w.Source == CrescentSource.Fan), Is.True);
                            forward = true;
                        }
                        if (frame % 5 == 0)
                        {
                            if (capture)
                            {
                                string key = $"{label}-{frame / 5:D2}";
                                yield return Capture(key);
                                if (mode == "mode.sunscar" && frame >= first - 6 && frame < first + 174)
                                    Detail(key);
                            }
                            else if (!Application.isBatchMode)
                            {
                                _warning.Bind(_player.Position + new Vector3(0.74f, 0f, 1.62f), 1.94f, 1f, true, Palette.Danger);
                                _warning.Step(0.82f);
                                yield return new WaitForSecondsRealtime(5f * Dt);
                            }
                        }
                    }
                    Assert.That(hits.Count, Is.EqualTo(rank == 1 ? 8 : rank == 2 ? 12 : 13), label);
                    Assert.That(hits.Count(h => h.Finisher), Is.EqualTo(rank == 3 ? 1 : 0));
                    Assert.That(hits.Select(h => h.EnemyId).Distinct().Count(), Is.EqualTo(mixed ? 5 : 1));
                    Assert.That(forward, Is.EqualTo(mixed));
                    Assert.That(_animator.GetLayerWeight(cast), Is.Zero);
                    for (int i = 0; i < fans.Length; i++)
                    {
                        var grip = fans[i].transform;
                        Assert.That((grip.parent, grip.localPosition, grip.localRotation), Is.EqualTo(grips[i]));
                        Assert.That(fans[i].sharedMesh, Is.SameAs(look.Materials[1].Mesh));
                    }
                    TestContext.WriteLine($"{label} hits={hits.Count} finale={finale} vertices={peak}");
                    _world.MoveInput = V2.Zero;
                    Frames(170, crowd, 0.02f, true);
                    Assert.That(State.Orbit.Count, Is.Zero);
                }
            }
            for (int i = 2; i <= 3; i++)
                _effects.Remove(new ThousandCutsUpgrade(i), source);
        }
        TestContext.WriteLine($"{mode} orbit contacts={contacts} peak vertices={peak}");
        Assert.That(contacts, Is.Positive);
        Assert.That(peak, Is.InRange(1, 8192));
        _game.Run.End();
        Frames(1);
        Assert.That(_pool.Any(w => w.gameObject.activeSelf), Is.False);
        Assert.That(_batch.vertexCount, Is.Zero);
    }

    private void Detail(string key)
    {
        var camera = Camera.main;
        float fov = camera.fieldOfView;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        try
        {
            camera.fieldOfView = fov * 0.32f;
            BondG5Tests.Capture(_game.InScene<SkillArc>(), "Detail-" + key, State, true);
            camera.transform.rotation = Quaternion.Euler(12, 90, 0);
            camera.transform.position = _player.Position + Vector3.up * 0.95f - camera.transform.forward * 10f;
            BondG5Tests.Capture(_game.InScene<SkillArc>(), "Side-" + key, State, true);
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
        }
    }
}
#endif
