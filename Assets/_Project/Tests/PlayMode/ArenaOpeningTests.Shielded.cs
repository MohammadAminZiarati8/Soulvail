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
    [UnityTest, Timeout(300000)]
    public IEnumerator ShieldedRentals()
    {
        _hero = "ranger";
        _label = "shield";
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
            foreach (string sample in new[] { "scorpion", "pitcher", "frog", "retire" })
            {
                bool hunt = sample is "frog" or "retire";
                int ordinal = hunt ? 10 : sample == "pitcher" ? 5 : 1;
                string path = hunt ? "14/Hunt" : ordinal == 1 ? "16/W11" : "16/W26";
                var json = File.ReadAllText("Docs/plan/Arena-G3/" + path + ".json");
                // Replace the entire list in memory. Keep the two sustain effects exclusive.
                int start = json.IndexOf("\"modifiers\":[", System.StringComparison.Ordinal);
                int end = json.IndexOf("],\"regular\"", start, System.StringComparison.Ordinal);
                string haste = hunt ? "{\"ordinal\":4,\"id\":\"modifier.haste\",\"effect\":{\"move\":0.12}}," : "";
                string hp = ordinal == 1 ? "0.32" : "0.4";
                var assignment = "{\"ordinal\":" + ordinal + ",\"id\":\"modifier.shielded\",\"effect\":{\"hp\":" + hp + "}}";
                File.WriteAllText(Live("arena.json"), json[..start] + "\"modifiers\":[" + haste + assignment + json[end..]);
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
                int breaks = 0;
                var pool = Views.Cues;
                var hub = _game.Scope.Resolve<DomainEventHub>();
                using var watch = hub.Subscribe<ArenaEnemyRuntime.ShieldBroken>(_ => breaks++);
                Pause.Resume(PauseReason.Menu);
                for (int i = 0; i < 500 && State.ArenaEnemyId(ordinal) == 0; i++)
                {
                    Ui.Combat.Health.Heal(100);
                    yield return null;
                }
                var view = BodyAt(ordinal);
                Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
                Assert.AreEqual("enemy." + (hunt ? "frog" : sample), actor.Spec.Id.Value);
                Assert.AreEqual(actor.Health.MaxHp.Value * (ordinal == 1 ? .32f : .4f), actor.Health.GrantedShield);
                Assert.AreEqual(1, CueAt(view.Id).ShieldFraction);
                Assert.AreEqual(Glyph.None, CueAt(view.Id).Style.Icon);
                var center = Player.Position;
                for (int i = 1; i < ordinal; i++)
                {
                    var peer = BodyAt(i);
                    peer.transform.position = center + new Vector3(4 + i % 2 * 3, 0, i * 1.5f - 6);
                    if (i != 4 || !hunt)
                        Ui.Enemies.Stun(peer.Id, 4);
                }
                view.transform.position = center + new Vector3(-5, 0, -1.5f);
                if (sample == "retire")
                {
                    Ui.Enemies.ApplyDamage(actor.Id, 14, State.Time, Ui.Combat);
                    yield return null;
                    ShieldFrame(view, "survivor");
                    yield return ReviewCueFade(view, "frog");
                    Assert.Zero(breaks);
                }
                else
                {
                    if (hunt)
                        yield return BubbleHunt(view, actor);
                    else if (ordinal == 1)
                        yield return BubbleScorpion(view, actor);
                    else
                        yield return BubblePitcher(view, actor);
                    Assert.AreEqual(1, breaks);
                    yield return _game.Acknowledged();
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "interrupt shield");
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

    private void ShieldFrame(EnemyView view, string tag, bool layouts = false)
    {
        var frame = CueAt(view.Id);
        Debug.Log($"G317 {tag} t={State.Time:F3} pos={view.Position - Player.Position:F2} fraction={frame.ShieldFraction:F4}");
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("shield-" + tag, layouts);
        Assert.False(Pins.Any(p => p.EnemyId == view.Id));
    }

    private IEnumerator HoldBubble(EnemyView view, string tag)
    {
        _label = "shield-" + tag;
        var original = view.Position;
        if (tag == "full")
            view.transform.position += Vector3.left * 1.5f;
        var held = CueAt(view.Id);
        var time = State.Time;
        yield return HoldObjective();
        var hold = typeof(RunPause).GetMethod("HoldSave",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        hold.Invoke(Pause, new object[] { true });
        yield return null;
        yield return null;
        Assert.AreEqual((held, time), (CueAt(view.Id), State.Time));
        view.transform.position = original;
        hold.Invoke(Pause, new object[] { false });
        yield return null;
        Assert.AreEqual(.05f, State.Time - time, .001f);
    }

    private IEnumerator BubbleScorpion(EnemyView view, EnemyAgent actor)
    {
        var center = Player.Position;
        var peer = Ui.Enemies.SpawnSummon(actor.Spec.Id, (center + new Vector3(-5, 0, 3)).ToNum());
        Assert.True(Views.TryGet(peer.Id, out var normal));
        Assert.AreSame(normal.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial,
            view.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        Ui.Enemies.Stun(peer.Id, 6);
        for (int i = 0; i < 3; i++)
            yield return null;
        ShieldFrame(view, "spread");
        Ui.Enemies.Haste(actor.Id, .25f, .5f);
        Ui.Enemies.Slow(actor.Id, .2f, 1);
        yield return null;
        ShieldFrame(view, "native-slow");
        Ui.Enemies.Stun(actor.Id, .3f);
        yield return null;
        ShieldFrame(view, "stun");
        yield return HoldBubble(view, "full");
        var brain = (ChaserBehaviour)actor.Behaviour;
        yield return WaitFor(() => brain.State == ChaserState.Windup, "scorpion tell");
        ShieldFrame(view, "tell");
        yield return WaitFor(() => brain.State == ChaserState.Strike, "scorpion attack");
        ShieldFrame(view, "strike");
        Ui.Enemies.Despawn(peer.Id);
        float max = actor.Health.Current;
        float capacity = actor.Health.GrantedShield;
        IEnumerator Repair(string tag)
        {
            var owner = actor.ArenaBinding.Value;
            var hp = actor.Health.Current;
            long kills = State.ArenaTotals.Kills;
            Assert.True(Ui.Enemies.Despawn(owner.Id));
            Assert.False(Views.Cues.Bind(owner.Id));
            yield return WaitFor(() => State.ArenaEnemyId(1) > owner.Id, "replacement");
            view = BodyAt(1);
            Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out actor));
            Assert.AreEqual((hp, capacity, owner.ShieldRemaining, kills),
                (actor.Health.Current, actor.ArenaBinding.Value.ShieldCapacity, actor.Health.GrantedShield, State.ArenaTotals.Kills));
            Assert.AreEqual(owner.ShieldRemaining / capacity, CueAt(view.Id).ShieldFraction);
            Ui.Enemies.Root(view.Id, 5);
            view.transform.position = center + Vector3.left * 6;
            yield return null;
            ShieldFrame(view, tag);
        }
        yield return Repair("intact");
        foreach (float fraction in new[] { .95f, .75f, .5f, .25f, .03f, 0 })
        {
            var result = Ui.Enemies.ApplyHeroDamage(view.Id, actor.Health.GrantedShield - capacity * fraction,
                State.Time, Ui.Combat);
            Assert.AreEqual((0f, false, max), (result.Applied, result.Blocked, actor.Health.Current));
            Assert.AreEqual(fraction, CueAt(view.Id).ShieldFraction, .00001);
            ShieldFrame(view, "left" + Mathf.RoundToInt(fraction * 100));
            if (fraction == .75f)
            {
                // Make room for a real heal without spending this grant.
                float authored = actor.Health.MaxHp.Base;
                actor.Health.MaxHp.Base = authored * .8f;
                actor.Health.MaxHp.Base = authored;
                Assert.Positive(actor.Health.Heal(100));
                Assert.AreEqual(.75f, CueAt(view.Id).ShieldFraction, .00001);
                yield return Repair("partial");
                yield return HoldBubble(view, "partial");
            }
            if (fraction > 0)
                for (int i = 0; i < 3; i++)
                    yield return null;
        }
        yield return null;
        yield return HoldBubble(view, "shatter");
        yield return null;
        ShieldFrame(view, "middle");
        for (int i = 0; i < 5; i++)
            yield return null;
        ShieldFrame(view, "spent");
        yield return Repair("broken");
        Assert.AreEqual(6, Ui.Enemies.ApplyGuardPiercingDamage(view.Id, 6, State.Time, Ui.Combat).ToHp);
        yield return null;
        ShieldFrame(view, "wound");
        actor.Health.Heal(6);
        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.Zero(actor.Health.GrantedShield);
        ShieldFrame(view, "healed");
    }

    private IEnumerator BubblePitcher(EnemyView view, EnemyAgent actor)
    {
        view.transform.position = Player.Position + Vector3.left * 3;
        for (int i = 0; i < 4; i++)
            yield return null;
        ShieldFrame(view, "retreat");
        view.Knockback(Vector2.left, 1);
        yield return null;
        ShieldFrame(view, "slide");
        var brain = (SpitterBehaviour)actor.Behaviour;
        yield return WaitFor(() => brain.State == SpitterState.Aim, "pitcher aim");
        ShieldFrame(view, "aim");
        yield return WaitFor(() => brain.State == SpitterState.Release, "pitcher release");
        yield return null;
        ShieldFrame(view, "shot");
        int id = view.Id;
        PierceLive(id);
        Assert.IsNull(State.ArenaBinding(id));
        for (int i = 0; i <= 8; i++)
        {
            if (i is 0 or 3 or 8)
            {
                Ui.InScene<RunScope>().SendMessage("LateUpdate");
                ReadFloor("shield-lethal" + i);
            }
            yield return null;
        }
    }

    private IEnumerator BubbleHunt(EnemyView view, EnemyAgent actor)
    {
        var center = Player.Position;
        var jackal = BodyAt(4);
        var before = view.Position;
        yield return WaitFor(() => Vector3.Distance(view.Position, before) > .1f, "hop");
        ShieldFrame(view, "hop");
        yield return WaitFor(() => actor.Blackboard.StateTimer > actor.Spec.HopTime + .05f, "rest");
        var last = view.Position;
        yield return null;
        Assert.Less(Vector3.ProjectOnPlane(view.Position - last, Vector3.up).sqrMagnitude, .000001f);
        ShieldFrame(view, "rest");
        Ui.Enemies.Root(view.Id, 8);
        jackal.transform.position = center + new Vector3(-3.7f, 0, -2);
        for (int i = 0; i < 100 && Travel(jackal) == Vector3.zero; i++)
        {
            Ui.Combat.Health.Heal(100);
            jackal.transform.position = center + new Vector3(-3.7f, 0, -2);
            yield return null;
        }
        Assert.Positive(Travel(jackal).sqrMagnitude);
        Assert.AreEqual(Glyph.Bolt, CueAt(jackal.Id).Style.Icon);
        for (int i = 1; i <= State.ArenaReleased; i++)
        {
            if (i == 4 || i == 10 || !Views.TryGet(State.ArenaEnemyId(i), out var body))
                continue;
            var spot = i switch
            {
                2 => new Vector3(3.6f, 0, -4),
                3 => new Vector3(7, 0, 1),
                5 => new Vector3(2.8f, 0, 2),
                6 => new Vector3(6.6f, 0, -2),
                1 => new Vector3(1, 0, -4),
                _ => new Vector3(-7 + (i - 7) * 3, 0, 6)
            };
            body.transform.position = center + spot;
            Ui.Enemies.Stun(body.Id, 2);
        }
        view.transform.position = center + new Vector3(-4, 0, 2);
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Publish(new EnemyLeapAimed(BodyAt(2).Id, BodyAt(2).Position.ToNum(),
            (center + new Vector3(-1, 0, -2.4f)).ToNum(), 1.55f, .5f, .4f));
        _game.Scope.Resolve<TelegraphRings>().Step(.55f);
        Ui.Enemies.ApplyDamage(actor.Id, 20, State.Time, Ui.Combat);
        yield return null;
        ShieldFrame(view, "crowd", true);
        CheckMarkers();
        WarmCueViews(jackal, motor: true);
        float left = actor.Health.GrantedShield;
        Assert.AreEqual(3, Ui.Enemies.ApplyDamage(actor.Id, left + 3, State.Time, Ui.Combat).ToHp, .00001);
        yield return null;
        ShieldFrame(view, "overflow", true);
        Assert.AreEqual(Glyph.Bolt, CueAt(jackal.Id).Style.Icon);
        Assert.Positive(Travel(jackal).sqrMagnitude);
        WarmCueViews(jackal, motor: true);
    }
}
#endif
