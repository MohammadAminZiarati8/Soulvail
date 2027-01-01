#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
    [UnityTest, Timeout(300000)]
    public IEnumerator CommanderRentals()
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
            foreach (string sample in new[] { "Hunt", "Shield", "Custom", "Normal", "Survival", "retire" })
            {
                _label = "command-" + sample;
                var file = sample == "retire" ? "Hunt" : sample;
                File.Copy($"Docs/plan/Arena-G3/20/{file}.json", Live("arena.json"), true);
                var disk = new LocalJsonSaveStore(Application.persistentDataPath, Root().Resolve<ContentCatalog>());
                var opening = disk.LoadArena().Result.Value;
                var mark = opening.Plan.Modifiers.Single(m => m.Effect is ArenaPlan.Commander);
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
                    yield return WaitFor(() => State.ArenaEnemyId(n - 1) > 0, "preceding arrival");
                    Assert.Zero(State.ArenaEnemyId(n));
                    CommandFrame("before");
                }
                yield return WaitFor(() => State.ArenaEnemyId(n) > 0, "Commander");
                var flag = BodyAt(n);
                Assert.AreEqual(new Style(Glyph.Pennant, Range: ((ArenaPlan.Commander)mark.Effect).RadiusMetres),
                    CueAt(flag.Id).Style);
                if (sample == "Hunt")
                    CommandFrame("arrival");
                if (sample is "Shield" or "Custom")
                    yield return WaitFor(() => State.ArenaEnemyId(10) > 0, "Frog");
                for (int i = 1; i <= State.ArenaReleased; i++)
                {
                    if (i == n || !Views.TryGet(State.ArenaEnemyId(i), out var peer))
                        continue;
                    peer.transform.position = Player.Position + new Vector3(5 + i % 4 * 2, 0, 7 - i / 4 * 3);
                    Ui.Enemies.Stun(peer.Id, 35);
                }
                flag.transform.position = Player.Position + Vector3.left * 5;
                Ui.Enemies.Stun(flag.Id, sample is "Shield" or "Normal" ? 1 : 35);
                yield return null;
                if (sample == "Hunt")
                    yield return CommanderCrossing(flag);
                else if (sample == "Shield")
                    yield return CommanderLeap(flag);
                else if (sample == "Custom")
                    yield return CommanderOverlap(flag);
                else if (sample == "Normal")
                    yield return CommanderLast(flag);
                else if (sample == "Survival")
                {
                    for (int i = 0; i < 800 && State.ArenaSurvivalRemaining >= .5f; i++)
                        yield return null;
                    Assert.Less(State.ArenaSurvivalRemaining, .5f);
                    flag.transform.position = Player.Position + Vector3.left * 3;
                    BodyAt(1).transform.position = Player.Position + Vector3.left * 5;
                    yield return null;
                    CommandFrame("survive");
                    Assert.True(CueAt(BodyAt(1).Id).Recipient);
                    yield return WaitFor(() => Views.Cues.Count == 0, "retirement");
                    CommandFrame("survived");
                }
                else
                {
                    BodyAt(4).transform.position = Player.Position + Vector3.left * 3;
                    yield return null;
                    CommandFrame("retiring");
                    yield return ReviewCueFade(flag, "frog");
                }
                yield return _game.Acknowledged();
                yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "exit Commander");
                Assert.Zero(pool.Count);
                CollectionAssert.AreEqual(checkpoint, File.ReadAllBytes(Live("run.json")));
            }
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private void CommandFrame(string tag, bool layouts = false)
    {
        Ui.InScene<RunScope>().SendMessage("LateUpdate");
        ReadFloor("cmd-" + tag, layouts);
        Assert.True(Pins.All(p => !p.raycastTarget));
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
        {
            if (!Views.Cues.Read(i, out var frame))
                continue;
            bool active = State.CommanderCoverage(frame.Id, out var position);
            Assert.AreEqual(active, frame.Recipient);
            if (active || frame.Style.Icon == Glyph.Pennant)
                Debug.Log($"G320 {tag} t={State.Time:F3} id={frame.Id} {position} {frame.Style.Icon} r={frame.Style.Range} boost={active}");
        }
    }

    private void CheckPerimeter(EnemyView flag, float radius)
    {
        var batches = Ui.Read<RunScope, object>(Ui.InScene<RunScope>(), "_arenaBatches");
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var world = batches.GetType().GetField("_cues", flags).GetValue(batches);
        var mesh = (Mesh)world.GetType().GetField("_mesh", flags).GetValue(world);
        State.CommanderCoverage(flag.Id, out var source);
        var center = new Vector3(source.X, .025f, source.Z);
        var vertices = mesh.vertices;
        int endpoints = 0;
        for (int i = 0; i < (int)mesh.GetIndexCount(0) / 6 * 4; i += 4)
            if (Mathf.Abs(vertices[i].y - center.y) < .00001f &&
                Mathf.Abs(Vector3.Distance(vertices[i], center) - radius) < .00001f &&
                Mathf.Abs(Vector3.Distance(vertices[i + 1], center) - radius) < .00001f)
                endpoints++;
        Assert.AreEqual(80, endpoints);
    }

    private IEnumerator CommanderCrossing(EnemyView flag)
    {
        var ally = BodyAt(1);
        Vector3 center = Player.Position;
        CommandFrame("alone");
        CheckPerimeter(flag, 6);
        yield return HoldCommand(ally, "outside");
        foreach (var (distance, tag) in new[] { (6.001f, "outside"), (6f, "edge"), (5.999f, "inside"), (4f, "enter"), (7f, "leave") })
        {
            flag.transform.position = new Vector3(-4, 0, -3);
            ally.transform.position = new Vector3(-4 + distance, 0, -3);
            yield return null;
            CommandFrame(tag);
            Assert.AreEqual(distance <= 6, CueAt(ally.Id).Recipient, tag);
            if (distance == 6)
                yield return HoldCommand(ally, "boundary");
        }
        flag.transform.position += Vector3.right * 2;
        yield return null;
        Assert.True(CueAt(ally.Id).Recipient);
        CommandFrame("move-in");
        flag.transform.position -= Vector3.right * 3;
        yield return null;
        Assert.False(CueAt(ally.Id).Recipient);
        CommandFrame("move-out");
        ally.transform.position = flag.Position + Vector3.right * 5;
        yield return null;
        Assert.True(CueAt(ally.Id).Recipient);
        ally.Knockback(Vector2.right, 2);
        for (int i = 0; i < 8; i++)
            yield return null;
        Assert.False(CueAt(ally.Id).Recipient);
        CommandFrame("knockback");
        var armor = BodyAt(8);
        var bolt = BodyAt(4);
        flag.transform.position = center + new Vector3(-3, 0, 1);
        armor.transform.position = center + new Vector3(-5, 0, 3);
        bolt.transform.position = center + new Vector3(-4, 0, -2);
        BodyAt(2).transform.position = center + new Vector3(-7, 0, -.5f);
        BodyAt(5).transform.position = center + new Vector3(.5f, 0, 4);
        ally.transform.position = center + new Vector3(-1, 0, 3);
        yield return null;
        Assert.True(CueAt(bolt.Id).Recipient && CueAt(armor.Id).Recipient && CueAt(BodyAt(2).Id).Recipient);
        Ui.Enemies.ApplyGuardPiercingDamage(armor.Id, 1, State.Time, Ui.Combat);
        for (int i = 0; i < 4; i++)
            yield return null;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Publish(new EnemyLeapAimed(BodyAt(2).Id, BodyAt(2).Position.ToNum(),
            (center + new Vector3(-1, 0, -1.65f)).ToNum(), 1.55f, .5f, .4f));
        _game.Scope.Resolve<TelegraphRings>().Step(.55f);
        CommandFrame("crowd", true);
        CheckMarkers();
        WarmCueViews(flag, motor: true);
        Ui.Enemies.Registry.TryGet(armor.Id, out var armored);
        Ui.Enemies.ApplyGuardPiercingDamage(armor.Id, armored.Health.MaxHp.Value * .75f, State.Time, Ui.Combat);
        yield return null;
        Assert.True(armored.ArenaBinding.Value.ArmorBroken && CueAt(armor.Id).Recipient);
        CommandFrame("break");
        yield return HoldCommand(armor, "inside");
        foreach (int ordinal in new[] { 4, 10 })
        {
            int old = BodyAt(ordinal).Id;
            Assert.True(Ui.Enemies.Despawn(old));
            Assert.False(Views.Cues.Bind(old));
            yield return null;
            CommandFrame("lost" + ordinal);
            yield return WaitFor(() => State.ArenaEnemyId(ordinal) > old, "repair");
            var fresh = BodyAt(ordinal);
            CommandFrame("replaced" + ordinal);
            fresh.transform.position = center + new Vector3(-3, 0, ordinal == 4 ? -2 : 1);
            yield return null;
            CommandFrame("back" + ordinal);
            Assert.True(CueAt(BodyAt(4).Id).Recipient);
        }
        var hasted = BodyAt(4);
        hasted.transform.position = center + new Vector3(-2, 0, -2);
        yield return WaitFor(() => Travel(hasted).sqrMagnitude > 0 && CueAt(hasted.Id).Recipient, "Haste travel");
        CommandFrame("wind");
        int shooter = hasted.Id;
        bool fired = false;
        using var release = hub.Subscribe<ProjectileFired>(shot => fired |= shot.SourceId == shooter);
        var leader = BodyAt(10);
        Ui.Enemies.Stun(leader.Id, 8);
        // Offset the source from both the Elite and the line of fire.
        leader.transform.position = center + new Vector3(-8, 0, -3);
        hasted.transform.position = center + new Vector3(-12, 0, 0);
        yield return WaitFor(() => fired, "ranged attack");
        Assert.True(CueAt(shooter).Recipient);
        Assert.Positive(State.InFlightProjectiles);
        CommandFrame("release");
        for (int i = 0; i < 4; i++)
            yield return null;
        Assert.Positive(State.InFlightProjectiles);
        CommandFrame("shot");
        PierceLive(BodyAt(10).Id);
        yield return null;
        Assert.False(CueAt(shooter).Recipient);
        Assert.Positive(State.InFlightProjectiles);
        CommandFrame("death");
    }

    private IEnumerator HoldCommand(EnemyView ally, string label)
    {
        _label = "cmd-" + label;
        var before = (State.Time, CueAt(ally.Id));
        yield return HoldObjective();
        var hold = typeof(RunPause).GetMethod("HoldSave",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        hold.Invoke(Pause, new object[] { true });
        yield return null;
        yield return null;
        Assert.AreEqual(before, (State.Time, CueAt(ally.Id)));
        hold.Invoke(Pause, new object[] { false });
        yield return null;
        Assert.AreEqual(before.Time + .05f, State.Time, .001f);
        CommandFrame(label + "-resume");
    }

    private IEnumerator CommanderLeap(EnemyView flag)
    {
        var frog = BodyAt(10);
        frog.transform.position = Player.Position + new Vector3(-3, 0, 2);
        flag.transform.position = Player.Position + Vector3.left * 6;
        yield return null;
        Assert.True(CueAt(frog.Id).Recipient);
        CommandFrame("shield");
        Ui.Enemies.Registry.TryGet(frog.Id, out var shield);
        Ui.Enemies.ApplyDamage(frog.Id, shield.Health.GrantedShield + 1, State.Time, Ui.Combat);
        yield return null;
        Assert.True(CueAt(frog.Id).Recipient);
        CommandFrame("shatter");
        Ui.Enemies.Registry.TryGet(flag.Id, out var actor);
        var brain = (ChaserBehaviour)actor.Behaviour;
        var seen = new HashSet<ChaserState>();
        for (int i = 0; i < 140; i++)
        {
            yield return null;
            if (brain.State == ChaserState.Chase && i > 5)
                flag.transform.position = Player.Position + Vector3.left * 6;
            if (brain.State == ChaserState.Air && actor.Position.X is > -4 and < -3)
                CommandFrame("bull-flight");
            if (seen.Add(brain.State))
                CommandFrame("bull-" + brain.State);
            if (seen.Contains(ChaserState.Land))
                break;
        }
        Assert.True(seen.Contains(ChaserState.Air) && seen.Contains(ChaserState.Crouch) && seen.Contains(ChaserState.Land));
    }

    // Admit isolated extra lives with the same wave rules, outside the saved production plan.
    private EnemyView Comparison(int ordinal, string name, ArenaPlan.IEffect payload, float x, float z)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var runtime = typeof(EnemySystem).GetProperty("Arena", flags).GetValue(Ui.Enemies);
        var frog = new ContentId(name == "regeneration" ? "enemy.scorpion" : "enemy.frog");
        var m = new ArenaPlan.Modifier(ordinal, new ContentId("modifier." + name), payload);
        runtime.GetType().GetMethod("Admit", flags).Invoke(runtime, new object[]
            { State.ArenaWave, ordinal, frog, ArenaRole.Required, 0, false, m });
        var a = (EnemyAgent)typeof(EnemySystem).GetMethod("SpawnArrival", flags).Invoke(Ui.Enemies, new object[]
            { frog, (Player.Position + new Vector3(x, 0, z)).ToNum(), ordinal, 0, State.ArenaWave, false, Saved.Plan.RegularGrowth });
        Assert.True(Views.TryGet(a.Id, out var view));
        return view;
    }

    private IEnumerator CommanderOverlap(EnemyView first)
    {
        var center = Player.Position;
        var r = BodyAt(10);
        first.transform.position = center + new Vector3(-4, 0, 2);
        r.transform.position = center + new Vector3(3, 0, -2);
        yield return null;
        Assert.False(CueAt(r.Id).Recipient);
        CommandFrame("ordinary");
        var second = Comparison(40, "commander", new ArenaPlan.Commander(6, .25f, .15f), 4, 2);
        Ui.Enemies.Stun(second.Id, 30);
        foreach (var (x, tag) in new[] { (-6, "onlyA"), (-1, "overlap"), (2, "onlyB"), (-1, "both") })
        {
            r.transform.position = center + new Vector3(x, 0, 2);
            yield return null;
            CommandFrame(tag);
            Assert.True(CueAt(r.Id).Recipient);
            Assert.AreEqual(1, Pins.Count(p => p.EnemyId == r.Id));
            CheckPerimeter(first, 4);
            CheckPerimeter(second, 6);
            if (tag == "overlap")
                yield return HoldCommand(r, tag);
        }
        PierceLive(first.Id);
        yield return null;
        CommandFrame("handoff");
        Assert.True(CueAt(r.Id).Recipient);
        Assert.AreEqual(1, Pins.Count(p => p.EnemyId == r.Id));
        PierceLive(second.Id);
        yield return null;
        CommandFrame("last-source");
        Assert.False(CueAt(r.Id).Recipient);
        var left = Comparison(39, "commander", new ArenaPlan.Commander(6, .25f, .15f), -4, 2);
        var right = Comparison(38, "commander", new ArenaPlan.Commander(6, .25f, .15f), 4, 2);
        Ui.Enemies.Stun(left.Id, 10);
        Ui.Enemies.Stun(right.Id, 10);
        r.transform.position = center + Vector3.forward * 2;
        yield return null;
        Ui.Enemies.Registry.TryGet(r.Id, out var recipient);
        Assert.AreEqual(right.Id, recipient.CommanderId);
        CommandFrame("equal");
        PierceLive(right.Id);
        yield return null;
        Assert.AreEqual(left.Id, recipient.CommanderId);
        Assert.AreEqual(1, Pins.Count(p => p.EnemyId == r.Id));
        CommandFrame("equal-handoff");
        PierceLive(left.Id);
        yield return null;
        Assert.Zero(recipient.CommanderId);
        CommandFrame("equal-end");
    }

    private IEnumerator CommanderLast(EnemyView flag)
    {
        var regen = Comparison(40, "regeneration", new ArenaPlan.Regeneration(2, .05f, .4f), -4, 2);
        var rage = Comparison(39, "berserker", new ArenaPlan.Berserker(.3f, .3f, .2f, 3, 1), -3, -2);
        Ui.Enemies.ApplyDamage(regen.Id, 10, State.Time, Ui.Combat);
        Ui.Enemies.Registry.TryGet(rage.Id, out var berserker);
        Ui.Enemies.ApplyDamage(rage.Id, berserker.Health.MaxHp.Value * .75f, State.Time, Ui.Combat);
        var shaman = Ui.Enemies.SpawnSummon(new ContentId("enemy.shaman"),
            (Player.Position + new Vector3(-6, 0, 2)).ToNum());
        Ui.Enemies.Root(shaman.Id, 5);
        Ui.Enemies.Stun(shaman.Id, 2.5f);
        Ui.Enemies.Registry.TryGet(regen.Id, out var patient);
        Ui.Enemies.Stun(regen.Id, 10);
        Ui.Enemies.Stun(rage.Id, 3);
        yield return null;
        yield return null;
        CommandFrame("rage");
        Ui.Enemies.Registry.TryGet(flag.Id, out var actor);
        var brain = (ChaserBehaviour)actor.Behaviour;
        var seen = new HashSet<ChaserState>();
        bool pulse = false, bite = false;
        for (int i = 0; i < 120; i++)
        {
            yield return null;
            if (seen.Add(brain.State))
                CommandFrame("frog-" + brain.State);
            if (!bite && ((ChaserBehaviour)berserker.Behaviour).State == ChaserState.Strike)
            {
                bite = true;
                Assert.True(CueAt(rage.Id).Recipient);
                CommandFrame("bite");
            }
            if (i == 42)
            {
                Assert.True(CueAt(regen.Id).Recipient && CueAt(regen.Id).Style.Icon == Glyph.Healing);
                CommandFrame("heal");
            }
            if (!pulse && patient.CrowdControl.Has(Ui.Enemies.Statuses.Hasted))
            {
                pulse = true;
                CommandFrame("shaman");
            }
            if (brain.State == ChaserState.Windup && _label != "cmd-windup")
                yield return HoldCommand(flag, "windup");
        }
        Assert.True(pulse, "native haste");
        Assert.True(bite, "recipient attack");
        for (int i = 0; i < 900 && State.EnemiesLeft > 1; i++)
        {
            ClearOthers(flag.Id);
            yield return null;
        }
        Assert.AreEqual(1, State.EnemiesLeft);
        CommandFrame("last");
        PierceLive(flag.Id);
        yield return null;
        Assert.Zero(Views.Cues.Count);
        CommandFrame("recovery");
        yield return _game.Acknowledged();
        yield return WaitFor(() => State.ArenaWave == 27, "successor");
        yield return _game.Acknowledged();
        CommandFrame("fresh");
    }
}
#endif
