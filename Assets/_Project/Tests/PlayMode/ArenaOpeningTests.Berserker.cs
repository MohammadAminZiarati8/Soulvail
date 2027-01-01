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
    public IEnumerator BerserkerRentals()
    {
        _hero = "ranger";
        _label = "berserk";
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
            foreach (string sample in new[] { "Hunt", "Frog", "Normal", "Armor", "Shield", "retire" })
            {
                int ordinal = sample switch { "Normal" => 1, "Frog" => 5, "Armor" => 10, "Shield" => 8, _ => 9 };
                string file = sample == "retire" ? "Hunt" : sample;
                File.Copy($"Docs/plan/Arena-G3/19/{file}.json", Live("arena.json"), true);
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
                yield return WaitFor(() => State.ArenaEnemyId(sample == "Normal" ? 1 : sample is "Armor" or "Shield" ? 10 : 9) > 0, "Berserker arrival");
                var view = BodyAt(ordinal);
                Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
                Assert.AreEqual(Glyph.None, CueAt(view.Id).Style.Icon);
                Assert.AreEqual(actor.Health.MaxHp.Value, actor.Health.Current);
                for (int i = 1; i <= State.ArenaReleased; i++)
                {
                    if (i == ordinal || !Views.TryGet(State.ArenaEnemyId(i), out var peer))
                        continue;
                    var offset = i switch
                    {
                        1 => new Vector3(3.2f, 0, 2),
                        2 => new Vector3(6, 0, -1.5f),
                        3 => new Vector3(6.7f, 0, 2),
                        4 => new Vector3(3, 0, -3),
                        5 or 9 => new Vector3(-3, 0, 4),
                        6 => new Vector3(1, 0, 5),
                        7 => new Vector3(8, 0, -4),
                        _ => new Vector3((i - 11) * 2, 0, 8)
                    };
                    peer.transform.position = Player.Position + offset;
                    Ui.Enemies.Stun(peer.Id, 35);
                }
                view.transform.position = Player.Position + Vector3.left * 5;
                yield return null;
                if (sample == "retire")
                {
                    PierceLive(view.Id);
                    yield return null;
                    BerserkFrame(view, "retiring");
                    yield return ReviewCueFade(view);
                }
                else
                {
                    if (sample is "Armor" or "Shield")
                    {
                        var sustain = BodyAt(sample == "Armor" ? 8 : 10);
                        sustain.transform.position = Player.Position + Vector3.left * 2;
                        BodyAt(4).transform.position = Player.Position + Vector3.right * 2;
                        Ui.Enemies.Stun(view.Id, 2);
                        PierceLive(view.Id);
                        yield return null;
                        Assert.AreEqual(Glyph.Bolt, CueAt(BodyAt(4).Id).Style.Icon);
                        BerserkFrame(view, sample);
                        WarmCueViews(view, motor: true);
                        PierceLive(sustain.Id);
                        for (int i = 0; i < 3; i++)
                            yield return null;
                        BerserkFrame(view, sample + "-break");
                    }
                    if (sample == "Hunt")
                        yield return UnyieldingBullfrog(view, actor);
                    if (sample == "Frog")
                        yield return UnyieldingFrog(view, actor);
                    if (sample == "Normal")
                        yield return UnyieldingLast(view, actor);
                    yield return _game.Acknowledged();
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "leave Berserker encounter");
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

    private void BerserkFrame(EnemyView view, string tag, bool layouts = false)
    {
        var b = State.ArenaBinding(view.Id).Value;
        var frame = CueAt(view.Id);
        Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out var actor));
        Assert.AreEqual(b.BerserkAt.HasValue ? Glyph.Swords : Glyph.None, frame.Style.Icon);
        if (b.ProtectionLeft > 0)
        {
            Assert.AreEqual(1, frame.Flame);
            if (actor.Health.Fraction < 1)
                Assert.True(view.HealthBar.IsShown);
        }
        Debug.Log($"G319 {tag} {actor.Id} t={b.BerserkAge:F3} pos={view.Position - Player.Position:F2} hp={actor.Health.Current:R} left={b.ProtectionLeft:F3} owner={b.LethalOwner} icon={frame.Style.Icon} burst={frame.Pulse} fire={frame.Flame:F2}");
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("rage-" + tag, layouts);
        Assert.True(Pins.All(p => !p.raycastTarget));
    }

    private IEnumerator HoldBerserker(EnemyView view, string tag)
    {
        _label = "rage-" + tag;
        int id = view.Id;
        var before = (State.Time, State.ArenaBinding(id), CueAt(id));
        yield return HoldObjective();
        var hold = typeof(RunPause).GetMethod("HoldSave",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        hold.Invoke(Pause, new object[] { true });
        yield return null;
        yield return null;
        Assert.AreEqual(before, (State.Time, State.ArenaBinding(id), CueAt(id)));
        hold.Invoke(Pause, new object[] { false });
        BerserkFrame(view, tag + "-resume");
    }

    private void HealBerserker(EnemyAgent actor, float hp)
    {
        var amount = actor.Health.Heal(hp);
        _game.Scope.Resolve<DomainEventHub>().Publish(new EnemyHealed(actor.Id, amount, actor.Health.Fraction));
    }

    private IEnumerator UnyieldingBullfrog(EnemyView view, EnemyAgent actor)
    {
        var brain = (ChaserBehaviour)actor.Behaviour;
        var center = Player.Position;
        Assert.AreSame(BodyAt(3).GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial,
            view.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
        Ui.Enemies.Stun(view.Id, 1.35f);
        view.transform.position = center + Vector3.left * 6;
        yield return null;
        BerserkFrame(view, "full");
        float max = actor.Health.MaxHp.Value;
        Ui.Enemies.ApplyDamage(actor.Id, max - (max * .3f + 1), State.Time, Ui.Combat);
        yield return null;
        BerserkFrame(view, "above");
        Ui.Enemies.ApplyDamage(actor.Id, actor.Health.Current - max * .3f, State.Time, Ui.Combat);
        Assert.AreEqual(max * .3f, actor.Health.Current);
        Assert.AreEqual(3, actor.ArenaBinding.Value.ProtectionLeft);
        BerserkFrame(view, "activate");
        WarmCueViews(view, motor: true);
        for (int i = 1; i <= 66; i++)
        {
            yield return null;
            var b = actor.ArenaBinding.Value;
            Assert.AreEqual(Mathf.Max(0, 3 - i * .05f), b.ProtectionLeft, .00001);
            if (i is 1 or 3 or 6 or 8 or 15 or 24 or 30 or 40 or 50 or 59 or 60 or 61 or 62 or 64 or 66)
                BerserkFrame(view, "t" + i);
            if (i is 3 or 30 or 59)
                yield return HoldBerserker(view, "t" + i);
            if (i == 9)
            {
                HealBerserker(actor, 100);
                _game.Scope.Resolve<DomainEventHub>().Publish(new EnemyLeapAimed(BodyAt(3).Id, BodyAt(3).Position.ToNum(),
                    (center + new Vector3(-.6f, 0, -2.4f)).ToNum(), 1.55f, .5f, .4f));
                _game.Scope.Resolve<TelegraphRings>().Step(.55f);
                BerserkFrame(view, "crowd", true);
                CheckMarkers();
                Assert.True(BodyAt(2).HealthBar.EliteVisible && BodyAt(3).HealthBar.EliteVisible);
                Assert.AreEqual(Glyph.Bolt, CueAt(BodyAt(5).Id).Style.Icon);
            }
            if (brain.State is ChaserState.Crouch or ChaserState.Air or ChaserState.Land)
                if (brain.State == ChaserState.Land || i % 5 == 0)
                    BerserkFrame(view, brain.State.ToString() + i);
        }
        Assert.Zero(CueAt(view.Id).Flame);
        Ui.Enemies.ApplyHeroDamage(view.Id, max * .8f, State.Time, Ui.Combat);
        Assert.AreEqual(Pulse.None, CueAt(view.Id).Pulse);
        Assert.Zero(actor.ArenaBinding.Value.ProtectionLeft);
        yield return null;
        BerserkFrame(view, "recross");
        int old = view.Id;
        Ui.Enemies.Despawn(old);
        yield return WaitFor(() => State.ArenaEnemyId(9) > old, "post-expiry repair");
        view = BodyAt(9);
        view.transform.position = center + Vector3.left * 5;
        yield return null;
        BerserkFrame(view, "spent-repair");
        PierceLive(view.Id);
        Assert.Null(State.ArenaBinding(view.Id));
        yield return null;
        ReadFloor("rage-ordinary-death");
    }

    private IEnumerator UnyieldingFrog(EnemyView view, EnemyAgent actor)
    {
        Ui.Enemies.ApplyDamage(BodyAt(9).Id, 20, State.Time, Ui.Combat);
        Ui.Enemies.Stun(view.Id, 2.2f);
        yield return WaitFor(() => CueAt(BodyAt(9).Id).Style.Icon == Glyph.Healing, "healing beside Frog");
        view.transform.position = Player.Position + Vector3.left * 3;
        Ui.Enemies.ApplyDamage(actor.Id, actor.Health.Current * .8f, State.Time, Ui.Combat);
        yield return null;
        BerserkFrame(view, "frog-regen");
        Ui.Enemies.Slow(view.Id, .2f, .4f);
        var start = view.Position;
        yield return WaitFor(() => Vector3.Distance(view.Position, start) > .12f, "frog chase");
        BerserkFrame(view, "frog-move");
        view.transform.position = Player.Position + Vector3.left;
        var brain = (ChaserBehaviour)actor.Behaviour;
        yield return WaitFor(() => brain.State == ChaserState.Windup, "Frog windup");
        BerserkFrame(view, "frog-tell");
        yield return WaitFor(() => brain.State == ChaserState.Strike, "Frog strike");
        BerserkFrame(view, "frog-strike");
        int old = view.Id;
        var state = actor.ArenaBinding.Value;
        Assert.Positive(state.ProtectionLeft);
        Ui.Enemies.Despawn(old);
        yield return WaitFor(() => State.ArenaEnemyId(5) > old, "active repair");
        view = BodyAt(5);
        Assert.AreEqual(state with { Id = view.Id }, State.ArenaBinding(view.Id).Value);
        view.transform.position = Player.Position + Vector3.left * 5;
        yield return null;
        BerserkFrame(view, "frog-repair");
    }

    private IEnumerator UnyieldingLast(EnemyView view, EnemyAgent actor)
    {
        IEnumerator Repair(string tag)
        {
            var owner = actor.ArenaBinding.Value;
            float hp = actor.Health.Current;
            Assert.True(Ui.Enemies.Despawn(owner.Id));
            Assert.False(Views.Cues.Bind(owner.Id));
            yield return WaitFor(() => State.ArenaEnemyId(1) > owner.Id, "replacement");
            view = BodyAt(1);
            Assert.True(Ui.Enemies.Registry.TryGet(view.Id, out actor));
            Assert.AreEqual((hp, owner with { Id = actor.Id }), (actor.Health.Current, actor.ArenaBinding.Value));
            view.transform.position = Player.Position + Vector3.left * 4;
            yield return null;
            BerserkFrame(view, tag);
        }
        yield return Repair("unused");
        for (int i = 0; i < 900 && State.EnemiesLeft > 1; i++)
        {
            ClearOthers(view.Id);
            yield return null;
        }
        Assert.AreEqual(1, State.EnemiesLeft);
        var kills = State.ArenaTotals.Kills;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        int clears = 0, deaths = 0;
        using var clear = hub.Subscribe<ArenaWaveCleared>(_ => clears++);
        using var death = hub.Subscribe<EnemyDied>(_ => deaths++);
        Ui.Enemies.Stun(view.Id, .3f);
        view.transform.position = Player.Position + Vector3.left * 5;
        yield return null;
        PierceLive(view.Id);
        Assert.AreEqual(1, actor.Health.Current);
        BerserkFrame(view, "lethal");
        yield return null;
        PierceLive(view.Id);
        BerserkFrame(view, "repeat");
        yield return null;
        BerserkFrame(view, "stun");
        Ui.Enemies.Root(view.Id, .5f);
        for (int i = 0; i < 6; i++)
            yield return null;
        BerserkFrame(view, "root");
        view.Knockback(Vector2.left, 1);
        yield return null;
        BerserkFrame(view, "knock");
        yield return Repair("pending");
        Ui.Enemies.Slow(view.Id, .2f, .65f);
        var start = view.Position;
        yield return WaitFor(() => Vector3.Distance(view.Position, start) > .12f, "scorpion chase");
        BerserkFrame(view, "slow");
        HealBerserker(actor, 30);
        BerserkFrame(view, "healed");
        view.transform.position = Player.Position + Vector3.left;
        var brain = (ChaserBehaviour)actor.Behaviour;
        yield return WaitFor(() => brain.State == ChaserState.Windup, "Scorpion windup");
        BerserkFrame(view, "warning");
        yield return WaitFor(() => brain.State == ChaserState.Strike, "Scorpion strike");
        BerserkFrame(view, "strike");
        yield return HoldBerserker(view, "pending");
        yield return WaitFor(() => actor.ArenaBinding.Value.ProtectionLeft < .051f, "final protected frame");
        Assert.AreEqual((kills, 0, 0, 1), (State.ArenaTotals.Kills, deaths, clears, State.EnemiesLeft));
        Assert.Positive(actor.ArenaBinding.Value.ProtectionLeft);
        BerserkFrame(view, "last");
        yield return null;
        Assert.AreEqual((kills + 1, 1, 1), (State.ArenaTotals.Kills, deaths, clears));
        Assert.Zero(Views.Cues.Count);
        // Capture at the same post-batch boundary as every live sample.
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("rage-expired");
        yield return _game.Acknowledged();
        ReadFloor("rage-rest");
        yield return WaitFor(() => State.ArenaWave == 17, "clean successor");
        yield return _game.Acknowledged();
        Assert.AreEqual((kills + 1, 1, 1), (State.ArenaTotals.Kills, deaths, clears));
        ReadFloor("rage-successor");
    }

    private void ClearOthers(int id)
    {
        foreach (var actor in Ui.Enemies.Registry.Alive)
            if (actor.Id != id && actor.IsAlive)
                PierceLive(actor.Id);
    }
}
#endif
