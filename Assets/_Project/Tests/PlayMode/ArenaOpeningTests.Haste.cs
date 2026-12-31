#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Game.Views.ArenaCues;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private Vector3 Travel(EnemyView view) => Ui.Read<EnemyView, Vector3>(view, "TravelDirection", true);

    [UnityTest, Timeout(300000)]
    public IEnumerator HasteRentals()
    {
        _hero = "ranger";
        _label = "haste";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        float volume = AudioListener.volume;
        try
        {
            Time.captureDeltaTime = .05f;
            var hero = new ContentId("character.ranger");
            _game = new ArenaJourney();
            yield return _game.Begin(hero);
            var checkpoint = File.ReadAllBytes(Live("run.json"));
            foreach (string sample in new[] { "plain11", "fast11", "plain26", "fast26", "scorpion", "frog", "hunt" })
            {
                bool plain = sample.StartsWith("plain");
                bool hunt = sample is "hunt" or "frog";
                int ordinal = sample switch { "hunt" => 4, "scorpion" => 1, "frog" => 10, _ => 5 };
                var path = hunt ? "14/Hunt" : sample.EndsWith("26") ? "16/W26" : "16/W11";
                var json = File.ReadAllText("Docs/plan/Arena-G3/" + path + ".json");
                if (sample != "hunt")
                {
                    int start = json.IndexOf("\"modifiers\":[", System.StringComparison.Ordinal);
                    int end = json.IndexOf("],\"regular\"", start, System.StringComparison.Ordinal);
                    var assignment = plain ? "" : "{\"ordinal\":" + ordinal +
                        ",\"id\":\"modifier.haste\",\"effect\":{\"move\":0.15}}";
                    json = json[..start] + "\"modifiers\":[" + assignment + json[end..];
                }
                File.WriteAllText(Live("arena.json"), json);
                var disk = new LocalJsonSaveStore(Application.persistentDataPath, Root().Resolve<ContentCatalog>());
                var opening = disk.LoadArena().Result.Value;
                var stamp = opening.Stamp;
                disk.SaveProfile(PlayerProfile.Default.WithUnlocked(new[] { hero }).WithArena(
                    new ArenaProgress(stamp.Lineage, true, new[] { new ArenaBest(hero, opening.Totals.PreviousBest) },
                        stamp.AttemptId))).GetAwaiter().GetResult();
                _game = new ArenaJourney();
                yield return _game.Reopen(WatchMixed);
                AudioListener.volume = 0;
                Assert.True(opening.Matches(Saved));
                Ui.Combat.Weapon.FireRate.Base = 0;
                Pause.Resume(PauseReason.Menu);
                for (int i = 0; i < 500 && State.ArenaEnemyId(ordinal) == 0; i++)
                {
                    Ui.Combat.Health.Heal(100);
                    yield return null;
                }
                var pool = Views.Cues;
                var view = BodyAt(ordinal);
                Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
                float wave = opening.Plan.RegularGrowth.Value.MoveFactor;
                float factor = wave * (plain ? 1 : sample == "hunt" ? 1.12f : 1.15f);
                Assert.AreEqual(actor.Spec.MoveSpeed * factor, actor.MoveSpeed.Value, .00001f);
                Assert.AreEqual(plain ? Glyph.None : Glyph.Bolt, CueAt(view.Id).Style.Icon);
                Assert.AreEqual(Vector3.zero, Travel(view));
                if (ordinal == 5)
                    yield return PitcherLane(view, actor, sample, factor);
                else if (sample == "hunt")
                    yield return HasteHunt(view, actor);
                else
                    yield return HasteChase(view, actor, sample);
                if (sample != "hunt")
                {
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "interrupt haste");
                }
                Assert.Zero(pool.Count);
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
            }
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private void WindFrame(EnemyView view, string tag, bool moving, bool layouts = false)
    {
        var direction = Travel(view);
        Debug.Log($"G316 {tag} t={State.Time:F3} pos={view.Position - Player.Position:F3} direction={direction:F3}");
        Assert.AreEqual(moving, direction != Vector3.zero, tag);
        Assert.AreEqual(Glyph.Bolt, CueAt(view.Id).Style.Icon);
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("wind-" + tag, layouts);
        Assert.AreEqual(1, Pins.Count(p => p.EnemyId == view.Id && !p.raycastTarget));
    }

    private IEnumerator PitcherLane(EnemyView view, EnemyAgent actor, string sample, float factor)
    {
        var center = Player.Position;
        for (int i = 1; i < 5; i++)
        {
            var other = BodyAt(i);
            other.transform.position = center + new Vector3(8, 0, i * 2);
            Ui.Enemies.Stun(other.Id, 10);
        }
        view.transform.position = center + Vector3.forward * 20;
        yield return null;
        IEnumerator Measure(string phase, float expected)
        {
            var start = view.Position;
            float time = State.Time;
            for (int i = 0; i < 8; i++)
                yield return null;
            float distance = Vector3.ProjectOnPlane(view.Position - start, Vector3.up).magnitude;
            Debug.Log($"G316 {sample} {phase} dt={State.Time - time:F5} speed={actor.MoveSpeed.Value:F5} metres={distance:F6}");
            Assert.AreEqual(.4f, State.Time - time, .001f);
            Assert.AreEqual(actor.Spec.MoveSpeed * expected * .4f, distance, .002f);
        }
        yield return Measure("approach", factor);
        if (sample != "fast26")
            yield break;
        Ui.Enemies.Haste(view.Id, .25f, 1);
        yield return Measure("capped", 1.30f);
        Ui.Enemies.Slow(view.Id, .2f, 2);
        yield return Measure("cap-slow", 1.04f);
        Ui.Enemies.Stun(view.Id, .5f);
        yield return Measure("stun", 0);
        Assert.Zero(Travel(view).sqrMagnitude);
        yield return WaitFor(() => !actor.CrowdControl.IsStunned, "stun ended");
        yield return Measure("expired-slow", 1.012f);
        view.transform.position = center + Vector3.left * 3;
        Assert.Zero(Travel(view).sqrMagnitude);
        yield return null;
        WindFrame(view, "pitcher-left", true);
        Assert.Less(Travel(view).x, -.9f);
        Assert.Greater(view.transform.forward.x, .9f);
        yield return null;
        view.transform.position = center + Vector3.back * 2;
        yield return null;
        WindFrame(view, "pitcher-near", true);
        Assert.Less(Travel(view).z, -.9f);
        view.transform.position = center + Vector3.forward * 2;
        yield return null;
        WindFrame(view, "pitcher-far", true);
        Assert.Greater(Travel(view).z, .9f);
        view.Knockback(Vector2.right, 1);
        var before = view.Position;
        for (int i = 0; i < 3; i++)
        {
            yield return null;
            Assert.Zero(Travel(view).sqrMagnitude);
        }
        Assert.AreEqual(1, view.Position.x - before.x, .02f);
        WindFrame(view, "forced", false);

        // Hold both Pitchers inside the real caster's aura through its first cast.
        // Then let both back away, still facing the same stationary Ranger.
        var peer = Ui.Enemies.SpawnSummon(actor.Spec.Id, (center + new Vector3(2, 0, 3)).ToNum());
        var shaman = Ui.Enemies.SpawnSummon(new ContentId("enemy.shaman"), (center + Vector3.forward * 5).ToNum());
        Assert.True(Views.TryGet(peer.Id, out var normal));
        view.transform.position = center + new Vector3(-2, 0, 3);
        Ui.Enemies.Root(actor.Id, 2.8f);
        Ui.Enemies.Root(peer.Id, 2.8f);
        Ui.Enemies.Root(shaman.Id, 3.5f);
        yield return WaitFor(() => actor.CrowdControl.Has(Ui.Enemies.Statuses.Hasted), "Moss Shaman pulse");
        Assert.True(peer.CrowdControl.Has(Ui.Enemies.Statuses.Hasted));
        yield return WaitFor(() => Travel(view) != Vector3.zero, "back away together");
        Assert.AreEqual(1.3f, actor.MoveSpeed.Value / actor.Spec.MoveSpeed, .00001f);
        Assert.AreEqual(1.25f, peer.MoveSpeed.Value / peer.Spec.MoveSpeed, .00001f);
        Assert.AreEqual(Glyph.None, CueAt(peer.Id).Style.Icon);
        Assert.Zero(Travel(normal).sqrMagnitude);
        Assert.Positive(normal.Velocity.magnitude);
        WindFrame(view, "pulse", true);
        Assert.True(Ui.Enemies.Despawn(shaman.Id));
        Assert.True(actor.CrowdControl.Has(Ui.Enemies.Statuses.Hasted));
    }

    private IEnumerator HasteChase(EnemyView view, EnemyAgent actor, string sample)
    {
        bool frog = sample == "frog";
        var center = Player.Position;
        // Keep objective pins and the second attacker's strip outside the comparison lane.
        if (frog)
            for (int i = 1; i <= 8; i++)
            {
                var other = BodyAt(i);
                other.transform.position = center + new Vector3(4 + i % 2 * 3, 0, i * 1.6f - 6);
                Ui.Enemies.Stun(other.Id, 2);
            }
        var peer = Ui.Enemies.SpawnSummon(actor.Spec.Id, (center + new Vector3(-5, 0, 3)).ToNum());
        Assert.True(Views.TryGet(peer.Id, out var normal));
        Assert.AreSame(normal.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial,
            view.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        view.transform.position = center + new Vector3(-5, 0, -1.5f);
        yield return WaitFor(() => Travel(view) != Vector3.zero, "first step");
        WindFrame(view, sample, true);
        Ui.Enemies.Haste(peer.Id, .25f, .35f);
        Ui.Enemies.Haste(view.Id, .25f, .35f);
        for (int i = 0; i < 3; i++)
            yield return null;
        Assert.AreEqual(Glyph.None, CueAt(peer.Id).Style.Icon);
        Assert.AreEqual(actor.Spec.MoveSpeed * 1.3f, actor.MoveSpeed.Value, .00001f);
        WindFrame(view, sample + "-native", true);
        if (frog)
        {
            yield return WaitFor(() => Travel(view) == Vector3.zero, "hop rest");
            WindFrame(view, "rest", false);
            yield return WaitFor(() => Travel(view) != Vector3.zero, "hop again");
            WindFrame(view, "hop", true);
            PierceLive(view.Id);
            Assert.IsNull(actor.ArenaBinding);
            yield return null;
            ReadFloor("wind-death");
            Assert.False(Pins.Any(p => p.EnemyId == view.Id));
            yield break;
        }
        yield return WaitFor(() => !actor.CrowdControl.Has(Ui.Enemies.Statuses.Hasted), "buff expired");
        WindFrame(view, "expired", true);
        Ui.Enemies.Stun(peer.Id, 4);
        Ui.Enemies.Slow(view.Id, .2f, 1);
        yield return null;
        WindFrame(view, "slow", true);
        Ui.Enemies.Stun(view.Id, .3f);
        yield return null;
        WindFrame(view, "stun", false);
        var stopped = view.Position;
        view.transform.position = center + Vector3.left * 8;
        _label = "stationary";
        yield return HoldObjective();
        view.transform.position = stopped;
        Assert.Zero(Travel(view).sqrMagnitude);
        yield return WaitFor(() => Travel(view) != Vector3.zero, "stun ended");
        WindFrame(view, "again", true);
        var brain = (ChaserBehaviour)actor.Behaviour;
        yield return WaitFor(() => brain.State == ChaserState.Windup, "attack range");
        WindFrame(view, "windup", false);
        yield return WaitFor(() => brain.State == ChaserState.Strike, "attack");
        WindFrame(view, "strike", false);
        yield return null;
        Assert.AreEqual(ChaserState.Recover, brain.State);
        WindFrame(view, "recover", false);
        view.transform.position = center + Vector3.right * 5;
        yield return WaitFor(() => Travel(view) != Vector3.zero, "resumed approach");
        WindFrame(view, "chase", true);
    }

    private IEnumerator HasteHunt(EnemyView view, EnemyAgent actor)
    {
        var pool = Views.Cues;
        var center = Player.Position;
        var style = new Style(Glyph.Bolt);
        Assert.AreEqual(new ArenaPlan.Haste(.12f), actor.ArenaBinding.Value.Modifier.Value.Effect);
        Ui.Enemies.ApplyDamage(actor.Id, 4, State.Time, Ui.Combat);
        float hp = actor.Health.Current;
        long kills = State.ArenaTotals.Kills;
        for (int i = 0; i < 2; i++)
        {
            view.transform.position = center + Vector3.left * (i == 0 ? 7.6f : 4);
            yield return WaitFor(() => Travel(view) != Vector3.zero, "jackal retreat");
            int old = view.Id;
            if (i == 0)
            {
                WindFrame(view, "jackal", true);
                Ui.Enemies.Haste(old, .25f, 4);
                Ui.Enemies.Slow(old, .2f, 3);
                yield return null;
                _label = "moving";
                var held = (State.Time, view.Position, Travel(view), CueAt(old),
                    actor.CrowdControl.Remaining(Ui.Enemies.Statuses.Hasted));
                yield return HoldObjective();
                Assert.AreEqual(held, (State.Time, view.Position, Travel(view), CueAt(old),
                    actor.CrowdControl.Remaining(Ui.Enemies.Statuses.Hasted)));
                yield return null;
                WindFrame(view, "resumed", true);
                Assert.AreEqual(.05f, State.Time - held.Time, .001f);
                var hold = typeof(RunPause).GetMethod("HoldSave",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                hold.Invoke(Pause, new object[] { true });
                var saved = (State.Time, view.Position, Travel(view), CueAt(old));
                yield return null;
                yield return null;
                Assert.AreEqual(saved, (State.Time, view.Position, Travel(view), CueAt(old)));
                hold.Invoke(Pause, new object[] { false });
            }
            Assert.True(Ui.Enemies.Despawn(old));
            Assert.False(pool.Bind(old));
            yield return WaitFor(() => State.ArenaEnemyId(4) > old, "haste replacement");
            view = BodyAt(4);
            Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out actor));
            Assert.AreEqual(hp, actor.Health.Current);
            Assert.AreEqual(kills, State.ArenaTotals.Kills);
            Assert.AreEqual(style, CueAt(view.Id).Style);
            Assert.AreEqual(1.232f, actor.MoveSpeed.Value / actor.Spec.MoveSpeed, .00001f);
            Assert.Zero(Travel(view).sqrMagnitude);
            Assert.Zero(actor.CrowdControl.SlowFraction);
            Assert.False(actor.CrowdControl.Has(Ui.Enemies.Statuses.Hasted));
            Debug.Log($"G316 repair {old}->{view.Id} hp={hp}");
        }
        yield return WaitFor(() => State.ArenaEnemyId(8) != 0, "armor");
        var armor = BodyAt(8);
        var hub = _game.Scope.Resolve<DomainEventHub>();
        foreach (int i in new[] { 1, 2, 3, 5, 6, 7, 8 })
        {
            var body = BodyAt(i);
            body.transform.position = center + (i == 8 ? new Vector3(-4, 0, 3) :
                new Vector3(3 + i % 2 * 3, 0, i * 1.35f - 5));
            Ui.Enemies.Stun(body.Id, 2);
        }
        view.transform.position = center + new Vector3(-3, 0, -1.5f);
        WindFrame(view, "replacement", false);
        yield return WaitFor(() => Travel(view) != Vector3.zero, "replacement walking");
        Assert.AreEqual(3.16f, Ui.Enemies.ApplyHeroDamage(armor.Id, 4, State.Time, Ui.Combat).ToHp, .0001f);
        Assert.AreEqual(Pulse.Spark, CueAt(armor.Id).Pulse);
        hub.Publish(new EnemyLeapAimed(BodyAt(2).Id, BodyAt(2).Position.ToNum(),
            (center + new Vector3(-1, 0, -2.4f)).ToNum(), 1.55f, .5f, .4f));
        _game.Scope.Resolve<TelegraphRings>().Step(.55f);
        yield return null;
        WindFrame(view, "spark", true, true);
        Assert.True(Ui.Enemies.Registry.TryGet(armor.Id, out var bullfrog));
        Ui.Enemies.ApplyDamage(armor.Id, bullfrog.Health.MaxHp.Value * .65f, State.Time, Ui.Combat);
        yield return null;
        Assert.AreEqual(Pulse.Break, CueAt(armor.Id).Pulse);
        WindFrame(view, "break", true, true);
        CheckMarkers();
        WarmCueViews(view, motor: true);
        yield return null;
        Assert.Positive(Travel(view).sqrMagnitude);
        yield return ReviewCueFade(view, "jackal");
        Assert.Zero(Travel(view).sqrMagnitude);
    }
}
#endif
