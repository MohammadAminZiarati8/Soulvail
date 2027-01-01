#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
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
    [UnityTest, Timeout(420000)]
    public IEnumerator EnragedRentals()
    {
        _hero = "ranger";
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
            foreach (string sample in new[] { "Hunt", "Shield", "Normal", "Survival", "retire" })
            {
                _label = "ember-" + sample;
                var file = sample == "retire" ? "Hunt" : sample;
                File.Copy($"Docs/plan/Arena-G3/21/{file}.json", Live("arena.json"), true);
                var disk = new LocalJsonSaveStore(Application.persistentDataPath, Root().Resolve<ContentCatalog>());
                var opening = disk.LoadArena().Result.Value;
                var mark = opening.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Enraged);
                var stamp = opening.Stamp;
                disk.SaveProfile(PlayerProfile.Default.WithUnlocked(new[] { hero }).WithArena(
                    new ArenaProgress(stamp.Lineage, true, new[] { new ArenaBest(hero, opening.Totals.PreviousBest) },
                        stamp.AttemptId))).GetAwaiter().GetResult();
                _game = new ArenaJourney();
                yield return _game.Reopen(WatchMixed);
                AudioListener.volume = 0;
                Assert.True(opening.Matches(Saved));
                Ui.Combat.Weapon.FireRate.Base = 0;
                Ui.Combat.Health.SetExternalInvulnerable(true);
                var pool = Views.Cues;
                Pause.Resume(PauseReason.Menu);
                int n = mark.Ordinal;
                if (sample == "Hunt")
                {
                    yield return WaitFor(() => State.ArenaEnemyId(9) > 0, "approach");
                    EmberFrame("before");
                }
                yield return WaitFor(() => State.ArenaEnemyId(n) > 0, "arrival");
                var a = BodyAt(n);
                Assert.AreEqual(new Style(Glyph.Ember), CueAt(a.Id).Style);
                if (sample != "retire")
                    EmberFrame(sample + "-arrival", a);
                yield return WaitFor(() => State.ArenaEnemyId(9) > 0, "crowd");
                for (int i = 1; i <= State.ArenaReleased; i++)
                {
                    if (i == n || !Views.TryGet(State.ArenaEnemyId(i), out var peer))
                        continue;
                    peer.transform.position = Player.Position + new Vector3(3 + i % 4 * 2, 0, 6 - i / 4 * 3);
                    Ui.Enemies.Stun(peer.Id, 35);
                }
                a.transform.position = Player.Position + Vector3.left * 4;
                Ui.Enemies.Stun(a.Id, sample is "Shield" or "Normal" ? 1 : 35);
                Ui.Enemies.ApplyGuardPiercingDamage(a.Id, 2, State.Time, Ui.Combat);
                yield return null;
                if (sample == "Hunt")
                    yield return EmberHunt(a);
                else if (sample is "Shield" or "Normal")
                    yield return EmberAttack(a, sample == "Shield");
                else if (sample == "Survival")
                {
                    for (int i = 0; i < 800 && State.ArenaSurvivalRemaining >= 1; i++)
                        yield return null;
                    Assert.Less(State.ArenaSurvivalRemaining, 1);
                    a.transform.position = Player.Position + Vector3.left * 4;
                    BodyAt(2).transform.position = Player.Position + Vector3.left * 6;
                    yield return null;
                    PierceLive(BodyAt(2).Id);
                    yield return null;
                    EmberFrame("survive", a, 1);
                    yield return WaitFor(() => Views.Cues.Count == 0, "retire");
                    EmberFrame("timeout");
                }
                else
                {
                    foreach (int i in new[] { 2, 3, 4, 6, 8 })
                        BodyAt(i).transform.position = Player.Position + new Vector3(-2 - i % 3 * 2, 0, i < 5 ? 2 : -2);
                    yield return null;
                    foreach (int i in new[] { 2, 3, 4, 6, 8 })
                        PierceLive(BodyAt(i).Id);
                    yield return null;
                    EmberFrame("retiring", a, 5);
                    yield return ReviewCueFade(a, "frog");
                }
                yield return _game.Acknowledged();
                yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "exit Enraged");
                Assert.Zero(pool.Count);
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
            }
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private void EmberFrame(string tag, EnemyView a = null, int count = 0, bool layouts = false)
    {
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        Arrows.LateTick();
        if (a)
        {
            var life = State.ArenaBinding(a.Id).Value;
            Assert.AreEqual(count, life.Stacks, tag);
            Assert.AreEqual(new Style(Glyph.Ember, Stacks: count), CueAt(a.Id).Style, tag);
            Assert.True(Ui.Enemies.Registry.TryGet(a.Id, out var actor));
            Debug.Log($"G321 {tag} t={life.ActiveSeconds:F5} id={a.Id} at={actor.Position} stacks={count} last={life.LastGain:F5} speed={actor.MoveSpeed.Value:R}");
        }
        else
            Debug.Log($"G321 {tag} sim={State.Time:R} live={Views.Cues.Count}");
        ReadFloor("ember-" + tag, layouts);
        Assert.True(Pins.All(p => !p.raycastTarget));
    }

    private IEnumerator HoldEmber(EnemyView a, string tag)
    {
        _label = "ember-" + tag;
        int id = a.Id;
        var before = (State.Time, State.ArenaBinding(id), CueAt(id));
        yield return HoldObjective();
        var hold = typeof(RunPause).GetMethod("HoldSave",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        hold.Invoke(Pause, new object[] { true });
        yield return null;
        yield return null;
        Assert.AreEqual(before, (State.Time, State.ArenaBinding(id), CueAt(id)));
        hold.Invoke(Pause, new object[] { false });
        yield return null;
        Assert.AreEqual(before.Time + .05f, State.Time, .001f);
    }

    private IEnumerator EmberHunt(EnemyView a)
    {
        var center = Player.Position;
        void At(int i, float x, float z) => BodyAt(i).transform.position = center + new Vector3(x, 0, z);
        At(1, 3, 3);
        At(2, 1, -3);
        At(3, -7, 3);
        At(4, -5, -3);
        At(5, 6, 1);
        At(6, 4, 0);
        At(7, -2, 4);
        At(8, -2, -2);
        At(9, 3, -3);
        yield return null;
        EmberFrame("inactive", a);
        yield return HoldEmber(a, "cold");
        var summon = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), (center + Vector3.left * 7).ToNum());
        yield return null;
        EmberFrame("ordinary", a);
        PierceLive(summon.Id);
        yield return null;
        EmberFrame("summon", a);
        Ui.Enemies.Despawn(BodyAt(7).Id);
        yield return null;
        EmberFrame("despawn", a);
        var pushed = BodyAt(9);
        Ui.Enemies.Registry.TryGet(pushed.Id, out var displaced);
        Assert.AreEqual(3, displaced.Position.X, .01);
        pushed.Knockback(Vector2.right, 1);
        for (int i = 0; i < 4; i++)
            yield return null;
        Assert.AreEqual(4, displaced.Position.X, .02);
        EmberFrame("pushed", a);
        PierceLive(BodyAt(9).Id);
        yield return null;
        EmberFrame("outside", a);
        var armor = BodyAt(8);
        Ui.Enemies.Registry.TryGet(armor.Id, out var plate);
        Ui.Enemies.ApplyDamage(armor.Id, plate.Health.MaxHp.Value * .75f, State.Time, Ui.Combat);
        yield return null;
        Assert.True(plate.ArenaBinding.Value.ArmorBroken);
        EmberFrame("break", a);
        yield return WaitFor(() => State.ArenaEnemyId(7) > 0 && Views.TryGet(State.ArenaEnemyId(7), out _), "peer repair");
        At(7, -2, 4);
        Ui.Enemies.Stun(BodyAt(7).Id, 20);
        yield return null;
        int count = 0;
        foreach (int i in new[] { 6, 7, 3, 2, 8, 4 })
        {
            Ui.Enemies.Registry.TryGet(a.Id, out var source);
            Ui.Enemies.Registry.TryGet(BodyAt(i).Id, out var victim);
            var offset = source.Position - victim.Position;
            float distance = Mathf.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            Debug.Log($"G321 ally={victim.Id} at={victim.Position} ground={distance:R}");
            if (i == 6)
                Assert.AreEqual(8, distance, .00001);
            PierceLive(victim.Id);
            count++;
            yield return null;
            EmberFrame("gain" + count, a, Mathf.Min(count, 5));
            if (count == 1)
            {
                yield return HoldEmber(a, "one");
                var hub = _game.Scope.Resolve<DomainEventHub>();
                hub.Publish(new EnemyLeapAimed(BodyAt(2).Id, BodyAt(2).Position.ToNum(),
                    (center + new Vector3(1, 0, -1)).ToNum(), 1.55f, .5f, .4f));
                _game.Scope.Resolve<TelegraphRings>().Step(.65f);
                yield return null;
                EmberFrame("crowd", a, 1, true);
            }
            if (count == 5)
            {
                WarmCueViews(a, motor: true);
                for (int j = 0; j < 65; j++)
                    yield return null;
                EmberFrame("cap", a, 5);
            }
            for (int j = 0; j < 5; j++)
                yield return null;
        }
        double Age() => State.ArenaBinding(a.Id).Value.ActiveSeconds - State.ArenaBinding(a.Id).Value.LastGain.Value;
        yield return HoldEmber(a, "cap");
        yield return WaitFor(() => Age() > 5, "old expiry");
        EmberFrame("refreshed", a, 5);
        yield return WaitFor(() => Age() > 7.94, "before expiry");
        EmberFrame("before-expiry", a, 5);
        yield return HoldEmber(a, "deadline");
        EmberFrame("expired", a);
        At(1, -6, 0);
        yield return null;
        PierceLive(BodyAt(1).Id);
        yield return null;
        EmberFrame("restart", a, 1);
        foreach (int expected in new[] { 1, 0 })
        {
            if (expected == 0)
                yield return WaitFor(() => Age() > 7.8, "due in repair");
            int id = a.Id;
            Assert.True(Ui.Enemies.Despawn(id));
            Assert.False(Views.Cues.Bind(id));
            if (expected == 0)
                for (int i = 0; i < Ui.Enemies.Registry.AliveCount; i++)
                {
                    var actor = Ui.Enemies.Registry.Alive[i];
                    if (actor.IsAlive && actor.Id != State.ArenaHuntTarget(0) && actor.Id != State.ArenaHuntTarget(1))
                        PierceLive(actor.Id);
                }
            yield return null;
            EmberFrame("lost" + expected);
            Debug.Log($"G321 repair request old={id} current={State.ArenaEnemyId(10)} phase={State.ArenaPhase} pause={Pause.Holder}");
            yield return WaitFor(() => State.ArenaEnemyId(10) > id, "repair");
            a = BodyAt(10);
            a.transform.position = center + Vector3.left * 4;
            Ui.Enemies.Stun(a.Id, 12);
            yield return null;
            EmberFrame("repair" + expected, a, expected);
        }
    }

    private IEnumerator EmberAttack(EnemyView a, bool scorpion)
    {
        string body = scorpion ? "scorpion" : "frog";
        var center = Player.Position;
        Ui.Enemies.Registry.TryGet(a.Id, out var actor);
        var brain = (ChaserBehaviour)actor.Behaviour;
        var peer = BodyAt(scorpion ? 9 : 1);
        peer.transform.position = center + new Vector3(-2, 0, 3);
        yield return null;
        EmberFrame(body + "-cold", a);
        if (scorpion)
        {
            Ui.Enemies.Registry.TryGet(peer.Id, out var shield);
            Ui.Enemies.ApplyDamage(peer.Id, shield.Health.GrantedShield + 1, State.Time, Ui.Combat);
            yield return null;
            EmberFrame("shatter", a);
        }
        float start = a.Position.x;
        yield return WaitFor(() => a.Position.x > start + .3f, "move");
        EmberFrame(body + "-move", a);
        yield return WaitFor(() => brain.State == ChaserState.Windup, "windup");
        EmberFrame(body + "-windup", a);
        PierceLive(peer.Id);
        yield return null;
        EmberFrame(body + "-gain", a, 1);
        yield return HoldEmber(a, body);
        yield return WaitFor(() => brain.State == ChaserState.Strike, "strike");
        EmberFrame(body + "-strike", a, 1);
        a.transform.position = center + Vector3.left * 6;
        Ui.Enemies.Haste(a.Id, .2f, 4);
        start = a.Position.x;
        yield return WaitFor(() => a.Position.x > start + .3f, "haste");
        EmberFrame(body + "-haste", a, 1);
        Ui.Enemies.Slow(a.Id, .3f, 3);
        yield return null;
        EmberFrame(body + "-slow", a, 1);
        Ui.Enemies.Root(a.Id, .5f);
        a.Knockback(Vector2.right, 1);
        yield return null;
        EmberFrame(body + "-root", a, 1);
        if (scorpion)
        {
            yield return WaitFor(() => State.ArenaBinding(a.Id).Value.ActiveSeconds - State.ArenaBinding(a.Id).Value.LastGain > 3, "long chase");
            a.transform.position = center + Vector3.left * 14;
            yield return WaitFor(() => State.ArenaBinding(a.Id).Value.ActiveSeconds - State.ArenaBinding(a.Id).Value.LastGain > 7.7, "late travel");
            start = a.Position.x;
            yield return null;
            EmberFrame("moving", a, 1);
            yield return WaitFor(() => CueAt(a.Id).Style.Stacks == 0, "travel expiry");
            EmberFrame("moving-expiry", a);
            Assert.Greater(a.Position.x, start + .3f);
            var victim = BodyAt(6);
            a.transform.position = center + Vector3.left;
            victim.transform.position = center + Vector3.left * 3;
            Ui.Enemies.Stun(a.Id, 7.8f);
            yield return null;
            PierceLive(victim.Id);
            yield return WaitFor(() => brain.State == ChaserState.Windup, "last windup");
            EmberFrame("due-windup", a, 1);
            yield return WaitFor(() => CueAt(a.Id).Style.Stacks == 0, "windup expiry");
            Assert.AreEqual(ChaserState.Windup, brain.State);
            EmberFrame("expired-windup", a);
            yield break;
        }
        Ui.Enemies.Stun(a.Id, 5);
        a.transform.position = center + Vector3.left * 3;
        var other = Comparison(40, "enraged", new ArenaPlan.Enraged(8, .1f, .05f, 5, 8), 4, 1);
        var leader = Comparison(39, "commander", new ArenaPlan.Commander(6, .25f, .15f), -8, 2);
        var rage = Comparison(38, "berserker", new ArenaPlan.Berserker(.3f, .3f, .2f, 3, 1), -8, -3);
        var regen = Comparison(37, "regeneration", new ArenaPlan.Regeneration(2, .05f, .4f), 1, -3);
        foreach (var v in new[] { other, leader, rage, regen })
            Ui.Enemies.Stun(v.Id, 10);
        PierceLive(rage.Id);
        Ui.Enemies.ApplyDamage(regen.Id, 12, State.Time, Ui.Combat);
        foreach (int n in new[] { 2, 3, 4, 6 })
            BodyAt(n).transform.position = center + new Vector3(n == 6 ? 7 : -1, 0, n % 3 * 2 + 1);
        yield return null;
        EmberFrame("overlap", a, 1);
        foreach (int n in new[] { 2, 3, 4, 6 })
            PierceLive(BodyAt(n).Id);
        yield return null;
        EmberFrame("mixed", a, 4);
        Assert.AreEqual(4, CueAt(other.Id).Style.Stacks);
        yield return WaitFor(() => CueAt(regen.Id).Style.Icon == Glyph.Healing, "healing");
        EmberFrame("contrast", a, 4);
        yield return WaitFor(() => !rage.IsBound || !State.ArenaBinding(rage.Id).HasValue, "delayed");
        EmberFrame("maximum", a, 5);
        PierceLive(other.Id);
        PierceLive(leader.Id);
        PierceLive(regen.Id);
        for (int i = 0; i < 900 && State.EnemiesLeft > 1; i++)
        {
            ClearOthers(a.Id);
            yield return null;
        }
        Assert.AreEqual(1, State.EnemiesLeft);
        EmberFrame("last", a, CueAt(a.Id).Style.Stacks);
        PierceLive(a.Id);
        yield return null;
        Assert.Zero(Views.Cues.Count);
        EmberFrame("recovery");
        yield return _game.Acknowledged();
        yield return WaitFor(() => State.ArenaWave == 27, "successor");
        yield return _game.Acknowledged();
        EmberFrame("fresh");
    }
}
#endif
