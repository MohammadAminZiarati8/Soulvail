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
    public IEnumerator RegenerationRentals()
    {
        _hero = "ranger";
        _label = "regen";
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
            foreach (string sample in new[] { "Hunt", "retire", "Normal" })
            {
                bool hunt = sample != "Normal";
                int ordinal = hunt ? 9 : 1;
                File.Copy("Docs/plan/Arena-G3/18/" + (hunt ? "Hunt" : "Normal") + ".json", Live("arena.json"), true);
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
                Ui.Combat.Health.SetExternalInvulnerable(true);
                var pool = Views.Cues;
                Pause.Resume(PauseReason.Menu);
                for (int i = 0; i < 600 && State.ArenaEnemyId(ordinal) == 0; i++)
                    yield return null;
                var view = BodyAt(ordinal);
                Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
                Assert.AreEqual("enemy." + (hunt ? "bullfrog" : "scorpion"), actor.Spec.Id.Value);
                Assert.AreEqual(Glyph.Plus, CueAt(view.Id).Style.Icon);
                Assert.AreEqual(actor.Health.MaxHp.Value, actor.Health.Current);
                var center = Player.Position;
                for (int i = 1; i < ordinal; i++)
                {
                    var peer = BodyAt(i);
                    peer.transform.position = center + new Vector3(4 + i % 2 * 3, 0, i * 1.5f - 6);
                    if (i != 5)
                        Ui.Enemies.Stun(peer.Id, 35);
                }
                view.transform.position = center + new Vector3(-5, 0, 1);
                if (sample == "retire")
                {
                    Ui.Enemies.Stun(view.Id, 6);
                    Ui.Enemies.ApplyDamage(actor.Id, 20, State.Time, Ui.Combat);
                    yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "survivor healing");
                    RegenFrame(view, "survivor");
                    yield return ReviewCueFade(view);
                }
                else
                {
                    if (hunt)
                        yield return RegenHunt(view, actor);
                    else
                        yield return RegenScorpion(view, actor);
                    yield return _game.Acknowledged();
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "interrupt regeneration");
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

    private void RegenFrame(EnemyView view, string tag, bool layouts = false)
    {
        var b = State.ArenaBinding(view.Id).Value;
        Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
        var frame = CueAt(view.Id);
        Assert.AreEqual(b.Healing ? Glyph.Healing : b.Exhausted ? Glyph.None : Glyph.Plus, frame.Style.Icon);
        Assert.AreEqual(b.Healing, frame.HealingTime > 0);
        Debug.Log($"G318 {tag} t={b.ActiveSeconds:F3} pos={view.Position - Player.Position:F2} hp={actor.Health.Current:R} spent={b.Healed:R} wait={b.HealDelay:F5} icon={frame.Style.Icon}");
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("regen-" + tag, layouts);
        Assert.True(Pins.All(p => !p.raycastTarget));
        Assert.False(b.Exhausted && Pins.Any(p => p.EnemyId == view.Id));
    }

    private IEnumerator RegenScorpion(EnemyView view, EnemyAgent actor)
    {
        var center = Player.Position;
        var peer = Ui.Enemies.SpawnSummon(actor.Spec.Id, (center + new Vector3(-5, 0, -3)).ToNum());
        Assert.True(Views.TryGet(peer.Id, out var normal));
        Assert.AreSame(normal.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial,
            view.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        Ui.Enemies.Stun(peer.Id, 8);
        yield return null;
        yield return null;
        RegenFrame(view, "scorpion");
        Ui.Enemies.ApplyDamage(view.Id, 2, State.Time, Ui.Combat);
        yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "partial heal");
        RegenFrame(view, "partial");
        yield return WaitFor(() => actor.Health.Current == actor.Health.MaxHp.Value, "full");
        Assert.AreEqual(2, actor.ArenaBinding.Value.Healed, .00001);
        RegenFrame(view, "full");
        Ui.Enemies.Despawn(peer.Id);
        Ui.Enemies.ApplyDamage(view.Id, 24, State.Time, Ui.Combat);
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
            Assert.AreEqual((hp, owner with { Id = actor.Id }, kills), (actor.Health.Current, actor.ArenaBinding.Value, State.ArenaTotals.Kills));
            view.transform.position = center + Vector3.left * 6;
            yield return null;
            yield return null;
            RegenFrame(view, tag);
        }
        yield return Repair("repair-delay");
        yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "after repair");
        yield return Repair("repair-active");
        Ui.Enemies.Slow(view.Id, .2f, .5f);
        yield return null;
        RegenFrame(view, "slow");
        view.Knockback(Vector2.left, 1);
        yield return null;
        RegenFrame(view, "knock");
        Ui.Enemies.Stun(view.Id, .25f);
        yield return null;
        RegenFrame(view, "stun");
        var brain = (ChaserBehaviour)actor.Behaviour;
        // Keep the other group off the player during the controlled attack comparison.
        for (int i = 2; i <= State.ArenaReleased; i++)
            if (Views.TryGet(State.ArenaEnemyId(i), out var peerView))
            {
                peerView.transform.position = center + new Vector3(5 + i % 2 * 2, 0, (i - 5) * 1.6f);
                Ui.Enemies.Stun(peerView.Id, 12);
            }
        yield return WaitFor(() => brain.State == ChaserState.Windup, "scorpion tell");
        RegenFrame(view, "tell");
        yield return WaitFor(() => brain.State == ChaserState.Strike, "scorpion attack");
        RegenFrame(view, "strike");
        Ui.Enemies.Poison(view.Id, 2, 1);
        yield return WaitFor(() => actor.ArenaBinding.Value.HealDelay > 0, "poison");
        RegenFrame(view, "poison");
        yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "poison expired");
        RegenFrame(view, "expiry");
        var amount = actor.Health.Heal(100);
        _game.Scope.Resolve<DomainEventHub>().Publish(new EnemyHealed(actor.Id, amount, actor.Health.Fraction));
        RegenFrame(view, "external");
        Ui.Enemies.ApplyDamage(view.Id, 30, State.Time, Ui.Combat);
        yield return WaitFor(() => actor.ArenaBinding.Value.Exhausted, "spent");
        // Clear other live appointments before requesting a third warning in a full room.
        for (int i = 2; i <= State.ArenaReleased; i++)
            if (State.ArenaEnemyId(i) > 0)
                PierceLive(State.ArenaEnemyId(i));
        yield return null;
        yield return null;
        yield return Repair("repair-spent");
        int id = view.Id;
        PierceLive(id);
        Assert.IsNull(State.ArenaBinding(id));
        yield return null;
        ReadFloor("regen-death");
    }

    private IEnumerator RegenHunt(EnemyView view, EnemyAgent actor)
    {
        var center = Player.Position;
        var fast = BodyAt(5);
        var brain = (ChaserBehaviour)actor.Behaviour;
        float max = actor.Health.MaxHp.Value;
        Assert.AreSame(BodyAt(3).GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial,
            view.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        Ui.Enemies.Stun(view.Id, 3.3f);
        yield return null;
        RegenFrame(view, "bullfrog");
        void Hit(float fraction, string tag)
        {
            Ui.Enemies.ApplyHeroDamage(view.Id, max * fraction, State.Time, Ui.Combat);
            Assert.AreEqual(2, actor.ArenaBinding.Value.HealDelay);
            RegenFrame(view, tag);
        }
        IEnumerator Hold(string tag)
        {
            _label = "regen-" + tag;
            var held = (State.Time, actor.Health.Current, actor.ArenaBinding, CueAt(view.Id));
            yield return HoldObjective();
            var hold = typeof(RunPause).GetMethod("HoldSave",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hold.Invoke(Pause, new object[] { true });
            yield return null;
            yield return null;
            Assert.AreEqual(held, (State.Time, actor.Health.Current, actor.ArenaBinding, CueAt(view.Id)));
            hold.Invoke(Pause, new object[] { false });
        }
        Hit(.6f, "hit");
        for (int i = 1; i <= 60; i++)
        {
            yield return null;
            if (i is 10 or 39 or 40 or 41 or 44 or 48 or 52 or 60)
                RegenFrame(view, "step" + i);
            Assert.AreEqual(i > 40, actor.ArenaBinding.Value.Healing);
            if (i is 10 or 48)
                yield return Hold("step" + i);
        }
        Assert.AreEqual(max * .05f, actor.ArenaBinding.Value.Healed, .00001);
        WarmCueViews(view, motor: true);
        Hit(.1f, "interrupt1");
        yield return null;
        RegenFrame(view, "delay1");
        view.transform.position = center + new Vector3(-8, 0, 1);
        for (int i = 0; i < 100 && brain.State != ChaserState.Crouch; i++)
        {
            if (i == 14)
                RegenFrame(view, "chase");
            yield return null;
        }
        Assert.AreEqual(ChaserState.Crouch, brain.State);
        RegenFrame(view, "crouch");
        yield return WaitFor(() => brain.State == ChaserState.Air, "bullfrog air");
        for (int i = 0; i < 4; i++)
            yield return null;
        RegenFrame(view, "air");
        yield return WaitFor(() => brain.State == ChaserState.Land, "impact");
        RegenFrame(view, "land");
        Ui.Enemies.Root(view.Id, 20);
        view.transform.position = center + new Vector3(-4, 0, 2);
        yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "resume 1");
        RegenFrame(view, "resume1");
        for (int i = 0; i < 100; i++)
        {
            fast.transform.position = center + new Vector3(-4, 0, -2);
            yield return null;
            if (Travel(fast) != Vector3.zero)
                break;
        }
        Assert.Positive(Travel(fast).sqrMagnitude);
        for (int i = 1; i <= State.ArenaReleased; i++)
        {
            if (i is 5 or 9 || !Views.TryGet(State.ArenaEnemyId(i), out var peer))
                continue;
            var offset = i switch
            {
                1 => new Vector3(3.2f, 0, 2),
                2 => new Vector3(6, 0, -1.5f),
                3 => new Vector3(6.7f, 0, 2),
                4 => new Vector3(3, 0, -3),
                6 => new Vector3(-2, 0, 5),
                7 => new Vector3(1, 0, 5),
                8 => new Vector3(6, 0, -4),
                _ => new Vector3((i - 11) * 2, 0, 8)
            };
            peer.transform.position = center + offset;
            Ui.Enemies.Stun(peer.Id, 20);
        }
        // Let the shared health bars sample the arranged transforms before rendering.
        for (int i = 0; i < 3; i++)
            yield return null;
        _game.Scope.Resolve<DomainEventHub>().Publish(new EnemyLeapAimed(BodyAt(3).Id, BodyAt(3).Position.ToNum(),
            (center + new Vector3(-.6f, 0, -2.4f)).ToNum(), 1.55f, .5f, .4f));
        _game.Scope.Resolve<TelegraphRings>().Step(.55f);
        RegenFrame(view, "crowd", true);
        CheckMarkers();
        Assert.True(BodyAt(2).HealthBar.EliteVisible && BodyAt(3).HealthBar.EliteVisible);
        Hit(.1f, "interrupt2");
        Assert.AreEqual(Glyph.Bolt, CueAt(fast.Id).Style.Icon);
        Assert.Positive(Travel(fast).sqrMagnitude);
        yield return null;
        RegenFrame(view, "delay2");
        yield return WaitFor(() => actor.ArenaBinding.Value.Healing, "resume 2");
        RegenFrame(view, "resume2");
        yield return WaitFor(() => actor.ArenaBinding.Value.Healed > .39 * max, "near cap");
        RegenFrame(view, "near");
        yield return Hold("near");
        yield return WaitFor(() => actor.ArenaBinding.Value.Exhausted, "cap");
        RegenFrame(view, "spent");
        Assert.AreEqual(max * .4f, actor.ArenaBinding.Value.Healed, .00001);
        Hit(.1f, "again");
        float hp = actor.Health.Current;
        for (int i = 0; i < 90; i++)
            yield return null;
        Assert.AreEqual(hp, actor.Health.Current);
        RegenFrame(view, "late");
    }
}
#endif
