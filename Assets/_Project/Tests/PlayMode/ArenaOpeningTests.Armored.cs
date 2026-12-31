#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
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
    public IEnumerator ArmoredRentals()
    {
        _hero = "ranger";
        _label = "armor";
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
            var json = File.ReadAllText("Docs/plan/Arena-G3/14/Hunt.json");
            foreach (int ordinal in new[] { 10, 12, 8 })
            {
                // Isolate the other two approved rigs with one legal Required assignment
                // each. The final pass loads the unchanged three-assignment draw.
                string sample = json;
                if (ordinal != 8)
                {
                    int start = json.IndexOf("\"modifiers\":[", System.StringComparison.Ordinal);
                    int end = json.IndexOf("],\"regular\"", start, System.StringComparison.Ordinal);
                    sample = json[..start] + "\"modifiers\":[{\"ordinal\":" + ordinal +
                        ",\"id\":\"modifier.armored\",\"effect\":{\"reduction\":0.25,\"breakHp\":0.5}}" + json[end..];
                }
                File.WriteAllText(Live("arena.json"), sample);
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
                for (int i = 0; i < 600 && State.ArenaEnemyId(ordinal) == 0; i++)
                {
                    Ui.Combat.Health.Heal(100);
                    yield return null;
                }
                var pool = Views.Cues;
                var view = BodyAt(ordinal);
                int id = view.Id;
                Assert.True(Ui.Enemies.Registry.TryGet(id, out var actor));
                Assert.AreEqual(new ArenaPlan.Armored(ordinal == 8 ? .21f : .25f, .5f),
                    actor.ArenaBinding.Value.Modifier.Value.Effect);
                Assert.AreEqual(0, actor.ArenaBinding.Value.ArmorSequence);
                var intact = new Style(Glyph.Crest, true);
                Assert.AreEqual(intact, CueAt(id).Style);
                Assert.AreEqual(Pulse.None, CueAt(id).Pulse);
                int breaks = 0;
                using var watch = _game.Scope.Resolve<DomainEventHub>().Subscribe<ArenaEnemyRuntime.ArmorHit>(
                    e => { if (e.Broken) breaks++; });
                yield return InspectArmor(ordinal, "intact" + ordinal);
                Assert.AreEqual(ordinal == 8 ? 3.16f : 3f,
                    Ui.Enemies.ApplyHeroDamage(id, 4, State.Time, Ui.Combat).ToHp, .0001f);
                Assert.AreEqual(Pulse.Spark, CueAt(id).Pulse);
                if (ordinal == 8)
                {
                    for (int i = 0; i < 4; i++)
                        Ui.Enemies.ApplyDamage(id, 1, State.Time, Ui.Combat);
                    yield return InspectArmor(ordinal, "volley");
                    WarmCueViews(BodyAt(4));
                    yield return RepairArmor(actor, intact);
                    view = BodyAt(ordinal);
                    id = view.Id;
                    Assert.True(Ui.Enemies.Registry.TryGet(id, out actor));
                    Assert.AreEqual(3.16f, Ui.Enemies.ApplyGuardPiercingDamage(id, 4, State.Time, Ui.Combat).ToHp, .0001f);
                    for (int i = 0; i < 5; i++)
                        yield return null;
                    yield return InspectArmor(ordinal, "repaired-intact");
                    float hp = actor.Health.Current;
                    float amount = actor.Health.MaxHp.Value * .65f;
                    Ui.Enemies.ApplyGuardPiercingDamage(id, amount, State.Time, Ui.Combat);
                    Assert.AreEqual(hp - amount * .79f, actor.Health.Current, .0001f);
                    Assert.True(actor.ArenaBinding.Value.ArmorBroken);
                    var broken = CueAt(id);
                    Assert.AreEqual((default(Style), Pulse.Break), (broken.Style, broken.Pulse));
                    Assert.True(pool.Bind(id));
                    yield return InspectArmor(ordinal, "crossing", true);
                    yield return null;
                    var paused = CueAt(id);
                    Assert.AreEqual(.05f / .32f, paused.Progress, .001f);
                    // Keep the frozen fragments visible beside the modal. Restore before simulation resumes.
                    var location = view.Position;
                    view.transform.position = Player.Position + Vector3.right * 8;
                    yield return HoldObjective();
                    view.transform.position = location;
                    Assert.AreEqual(paused, CueAt(id));
                    yield return null;
                    Assert.AreEqual(.10f / .32f, CueAt(id).Progress, .001f);
                    var hold = typeof(RunPause).GetMethod("HoldSave",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    hold.Invoke(Pause, new object[] { true });
                    var frozen = CueAt(id);
                    yield return null;
                    yield return null;
                    Assert.AreEqual(frozen, CueAt(id));
                    hold.Invoke(Pause, new object[] { false });
                    yield return null;
                    yield return null;
                    yield return InspectArmor(ordinal, "fragments");
                    WarmCueViews(BodyAt(4));
                    yield return WaitFor(() => CueAt(id).Pulse == Pulse.None, "armor expired");
                    yield return InspectArmor(ordinal, "bare");
                    yield return RepairArmor(actor, default);
                    id = BodyAt(ordinal).Id;
                    Assert.True(Ui.Enemies.Registry.TryGet(id, out actor));
                    yield return InspectArmor(ordinal, "repaired-bare");
                    actor.Health.Heal(actor.Health.MaxHp.Value);
                    Assert.AreEqual(4, Ui.Enemies.ApplyDamage(id, 4, State.Time, Ui.Combat).ToHp);
                    Assert.AreEqual((default(Style), Pulse.None), (CueAt(id).Style, CueAt(id).Pulse));
                    yield return InspectArmor(ordinal, "unprotected");
                    for (int i = 0; i < 5; i++)
                        yield return null;
                    yield return InspectArmor(ordinal, "healed");
                    Assert.AreEqual(1, breaks);
                    yield return ReviewCueFade(BodyAt(ordinal));
                }
                else
                {
                    yield return InspectArmor(ordinal, "spark" + ordinal);
                    if (ordinal == 12)
                    {
                        // Move the real view only for the held camera sample.
                        Pause.Pause(PauseReason.Menu);
                        var old = view.Position;
                        var cluster = new System.Collections.Generic.Dictionary<EnemyView, Vector3>();
                        for (int j = 1; j <= 8; j++)
                        {
                            var peer = BodyAt(j);
                            cluster.Add(peer, peer.Position);
                            peer.transform.position = Player.Position + new Vector3(-7 + j % 2 * 2, 0, j * 1.5f - 6);
                        }
                        view.transform.position = Player.Position + Vector3.right * 3;
                        PierceLive(id);
                        Assert.IsNull(State.ArenaBinding(id));
                        Assert.AreEqual(1, breaks);
                        yield return null;
                        ReadFloor("lethal");
                        foreach (var pair in cluster)
                            pair.Key.transform.position = pair.Value;
                        view.transform.position = old;
                        Pause.Resume(PauseReason.Menu);
                    }
                    yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "interrupt armor");
                    Assert.Zero(pool.Count);
                }
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
            }
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private IEnumerator RepairArmor(EnemyAgent actor, Style style)
    {
        var owner = actor.ArenaBinding.Value;
        float hp = actor.Health.Current;
        long kills = State.ArenaTotals.Kills;
        Assert.True(Ui.Enemies.Despawn(owner.Id));
        Assert.False(Views.Cues.Present(owner.Id, style));
        yield return WaitFor(() => State.ArenaEnemyId(owner.Ordinal) > owner.Id, "armor replacement");
        var next = BodyAt(owner.Ordinal);
        Assert.True(Ui.Enemies.Registry.TryGet(next.Id, out var fresh));
        Assert.AreEqual(hp, fresh.Health.Current);
        Assert.AreEqual(owner.ArmorBroken, fresh.ArenaBinding.Value.ArmorBroken);
        Assert.AreEqual(owner.ArmorSequence, fresh.ArenaBinding.Value.ArmorSequence);
        Assert.AreEqual((style, Pulse.None), (CueAt(next.Id).Style, CueAt(next.Id).Pulse));
        Assert.AreEqual(kills, State.ArenaTotals.Kills);
        Debug.Log($"G3-15 {owner.Id}->{next.Id} HP {hp} broken={owner.ArmorBroken} seq={owner.ArmorSequence}");
    }

    private IEnumerator InspectArmor(int ordinal, string tag, bool layouts = false)
    {
        Pause.Pause(PauseReason.Menu);
        var body = BodyAt(ordinal);
        var old = body.Position;
        var poses = new System.Collections.Generic.Dictionary<EnemyView, Vector3>();
        for (int i = 1; i <= 8; i++)
        {
            if (i == ordinal || !Views.TryGet(State.ArenaEnemyId(i), out var nearby))
                continue;
            poses.Add(nearby, nearby.Position);
            nearby.transform.position = Player.Position + new Vector3(i % 2 == 0 ? 6 : -7, 0, i * 1.6f - 6);
        }
        body.transform.position = Player.Position + new Vector3(-3.4f, 0, -.5f);
        yield return null;
        ReadFloor(tag, layouts);
        Assert.AreEqual(CueAt(body.Id).Style.Accent, Pins.Any(p => p.EnemyId == body.Id));
        foreach (var pair in poses)
            pair.Key.transform.position = pair.Value;
        body.transform.position = old;
        Pause.Resume(PauseReason.Menu);
    }
}
#endif
