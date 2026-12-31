#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    [UnityTest, Timeout(120000)]
    public IEnumerator MixedShamanChase()
    {
        _hero = "ranger";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .05f;
        _game = new ArenaJourney();
        var hero = new ContentId("character.ranger");
        yield return _game.Begin(hero);
        yield return _game.Start(hero, 21, Observe);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu, "before first tell");
        Ui.Combat.Weapon.FireRate.Base = 0;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        float warning = -1, cast = -1, pulse = -1, expiry = -1;
        hub.Subscribe<EnemySpawned>(_ =>
        {
            if (warning < 0)
                warning = State.Time - _warning;
        });
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaReleased == 1, "first director release");
        Assert.NotNull(_marker);

        // The real director still warns and releases its first group. Use two extra
        // walkers with uninterrupted approach gait on separate open paths to the hero.
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", BindingFlags.Instance | BindingFlags.NonPublic);
        EnemyAgent Rent(string name, int wave, float x, float z)
        {
            var point = State.PlayerPosition + new System.Numerics.Vector3(x, 0, z);
            return (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[]
                { new ContentId("enemy." + name), point, 0, 0, wave, false, Growth(wave) });
        }
        var normal = Rent("mossguard", 1, -3, 18);
        var scaled = Rent("mossguard", 26, 3, 18);
        var caster = Rent("shaman", 26, 0, 20);
        Assert.True(Views.TryGet(normal.Id, out var control));
        Assert.True(Views.TryGet(scaled.Id, out var body));
        hub.Subscribe<ShamanCast>(e =>
        {
            if (e.ShamanId == caster.Id)
                cast = State.Time;
        });
        hub.Subscribe<ShamanPulsed>(e =>
        {
            if (e.ShamanId == caster.Id)
                pulse = State.Time;
        });
        hub.Subscribe<EnemyStatusChanged>(e =>
        {
            if (e.EnemyId == scaled.Id && e.Status.Value == EnemyStatuses.HastedKey && e.Seconds == 0)
                expiry = State.Time;
        });

        Vector2 Position(EnemyView view) => new(view.transform.position.x, view.transform.position.z);
        void Measure(string phase, EnemyView view, float expected, float elapsed, Vector2 from)
        {
            float distance = Vector2.Distance(from, Position(view));
            float factor = distance / (scaled.Spec.MoveSpeed * elapsed);
            Debug.Log($"G310 {phase} dt={elapsed:F4} metres={distance:F5} expected={expected:F3} observed={factor:F5}");
            Assert.AreEqual(.4f, elapsed, .001f);
            Assert.AreEqual(expected, factor, .01f, phase);
        }
        IEnumerator Sample(string phase, float expected, float baseline = 0)
        {
            var from = Position(body);
            var reference = Position(control);
            float start = State.Time;
            for (int i = 0; i < 8; i++)
                yield return null;
            Measure(phase, body, expected, State.Time - start, from);
            if (baseline > 0)
                Measure(phase + " W1", control, baseline, State.Time - start, reference);
        }

        float began = State.Time;
        yield return WaitFor(() => State.Time >= began + .4f, "settled approach");
        yield return Sample("ordinary", 1.10f, 1);
        yield return WaitFor(() => pulse > 0, "native pulse");
        Debug.Log($"G310 warning={warning:F4} cast={cast - began:F4} pulse={pulse - began:F4}");
        Assert.AreEqual(1, warning, .051f);
        Assert.GreaterOrEqual(warning, .999f);
        Assert.AreEqual(.6f, pulse - cast, .051f);
        Assert.AreEqual(3.5f, scaled.CrowdControl.Remaining(Ui.Enemies.Statuses.Hasted), .001f);
        Assert.True(Ui.Enemies.Despawn(caster.Id));
        Pause.Pause(PauseReason.Menu);
        var held = Position(body);
        yield return null;
        yield return null;
        Assert.AreEqual(pulse, State.Time);
        Assert.AreEqual(held, Position(body));
        Assert.AreEqual(3.5f, scaled.CrowdControl.Remaining(Ui.Enemies.Statuses.Hasted), .001f);
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.Time > pulse, "approach resumed");
        yield return Sample("haste", 1.30f, 1.25f);
        Ui.Enemies.Slow(scaled.Id, .2f, .75f);
        yield return Sample("haste and slow", 1.04f);
        yield return WaitFor(() => scaled.CrowdControl.SlowFraction == 0, "short slow expiry");
        yield return Sample("haste restored", 1.30f);
        Ui.Enemies.Slow(scaled.Id, .2f, 2.7f);
        yield return WaitFor(() => expiry > 0, "haste expiry");
        Debug.Log($"G310 haste duration={expiry - pulse:F4}");
        Assert.AreEqual(3.5f, expiry - pulse, .051f);
        yield return Sample("slow only", .88f);
        yield return WaitFor(() => scaled.CrowdControl.SlowFraction == 0, "long slow expiry");
        yield return Sample("recovered", 1.10f);

        // A forced slide takes precedence over ordinary chase even at saturation.
        Ui.Enemies.Haste(scaled.Id, .25f, 1);
        var before = Position(body);
        body.Knockback(Vector2.right, 1);
        for (int i = 0; i < 3; i++)
            yield return null;
        var slide = Position(body) - before;
        Debug.Log($"G310 forced slide x={slide.x:F4} z={slide.y:F4}");
        Assert.AreEqual(1, slide.x, .02f);
        Assert.AreEqual(0, slide.y, .02f);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave chase");
    }
}
#endif
