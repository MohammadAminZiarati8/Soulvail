#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Game.Views.ArenaCues;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private ModifierMarker[] Pins => Ui.Read<ThreatArrows, RectTransform>(Arrows, "_parent")
        .GetComponentsInChildren<ModifierMarker>(true);

    private EnemyView BodyAt(int ordinal)
    {
        Assert.True(Views.TryGet(State.ArenaEnemyId(ordinal), out var body), $"Missing ordinal {ordinal}");
        return body;
    }

    private Frame CueAt(int id)
    {
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
            if (Views.Cues.Read(i, out var frame) && frame.Id == id)
                return frame;
        throw new AssertionException($"Missing rental {id}");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ModifierCrowd()
    {
        _hero = "ranger";
        _label = "cues";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        _pad = InputSystem.AddDevice<Gamepad>();
        float volume = AudioListener.volume;
        try
        {
            var hero = new ContentId("character.ranger");
            Time.captureDeltaTime = .05f;
            _game = new ArenaJourney();
            yield return _game.Begin(hero);
            yield return _game.Start(hero, 18, WatchMixed);
            AudioListener.volume = 0;
            yield return WaitFor(() => Pause.Holder == PauseReason.Menu, "W1");
            Assert.Zero(Saved.Plan.Modifiers.Count);
            Ui.Combat.Weapon.FireRate.Base = 0;
            Pause.Resume(PauseReason.Menu);
            yield return WaitFor(() => State.ArenaReleased >= 2 && State.ArenaCombatSeconds > 8, "ordinary rentals");
            yield return null;
            Assert.True(Pins.All(p => p.EnemyId == 0));
            ReadFloor("ordinary");
            yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return WaitFor(MenuReady, "leave ordinary opening");

            // Load the isolated CueOpening draw into SaveShelter with its own matching lineage.
            var disk = new LocalJsonSaveStore(Application.persistentDataPath, Root().Resolve<ContentCatalog>());
            var campaign = File.ReadAllBytes(Live("run.json"));
            File.Copy("Docs/plan/Arena-G3/14/Hunt.json", Live("arena.json"), true);
            var opening = disk.LoadArena().Result.Value;
            var stamp = opening.Stamp;
            var profile = PlayerProfile.Default.WithUnlocked(new[] { hero }).WithArena(new ArenaProgress(stamp.Lineage, true,
                new[] { new ArenaBest(hero, opening.Totals.PreviousBest) }, stamp.AttemptId));
            disk.SaveProfile(profile).GetAwaiter().GetResult();
            for (int pass = 0; pass < 2; pass++)
            {
                _game = new ArenaJourney();
                yield return _game.Reopen(WatchMixed);
                AudioListener.volume = 0;
                Assert.True(opening.Matches(Saved));
                Assert.Zero(Views.Cues.Count);
                Ui.Combat.Weapon.FireRate.Base = 0;
                Pause.Resume(PauseReason.Menu);
                yield return WaitFor(() => State.ArenaWarnings > 0, "reservation");
                Assert.Zero(Views.Cues.Count);
                yield return WaitFor(() => State.ArenaEnemyId(4) > 0, "bolt");
                int id = State.ArenaEnemyId(4);
                Assert.AreEqual(new Style(Glyph.Bolt), CueAt(id).Style);
                Assert.AreEqual(Pulse.None, CueAt(id).Pulse);
                if (pass == 1)
                    break;
                var old = Views.Cues;
                Assert.True(old.Present(id, new Style(Glyph.Bolt), Pulse.Activate, 1));
                yield return SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "interrupt");
                Assert.Zero(old.Count);
                Assert.False(old.Present(id, new Style(Glyph.Crest)));
            }
            for (int i = 0; i < 600 && State.ArenaEnemyId(10) == 0; i++)
            {
                Ui.Combat.Health.Heal(100);
                yield return null;
            }
            yield return null;
            var cues = Views.Cues;
            var bolt = BodyAt(4);
            var crest = BodyAt(8);
            var flag = BodyAt(10);
            int oldId = bolt.Id;
            var owner = State.ArenaBinding(oldId).Value;
            Assert.AreEqual(new ArenaPlan.Haste(.12f), owner.Modifier.Value.Effect);
            Assert.AreEqual(18, Pins.Length);
            Assert.False(cues.Present(BodyAt(1).Id, new Style(Glyph.Bolt)));
            Assert.False(cues.Present(BodyAt(2).Id, new Style(Glyph.Bolt)));
            var style = new Style(Glyph.Bolt, true);
            Assert.True(cues.Present(oldId, style, Pulse.Activate, 1));
            var before = CueAt(oldId);
            yield return HoldObjective();
            Assert.AreEqual(before, CueAt(oldId));
            yield return null;
            before = CueAt(oldId);
            Assert.AreEqual(.05f / .32f, before.Progress, .001f);
            var hold = typeof(RunPause).GetMethod("HoldSave",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            hold.Invoke(Pause, new object[] { true });
            yield return null;
            yield return null;
            Assert.AreEqual(before, CueAt(oldId));
            hold.Invoke(Pause, new object[] { false });
            CheckMarkers();
            Assert.True(Ui.Enemies.Despawn(oldId));
            Assert.False(cues.Present(oldId, style));
            Assert.False(cues.SetRecipient(oldId, true));
            for (int i = 0; i < 150 && State.ArenaEnemyId(4) <= oldId; i++)
            {
                Ui.Combat.Health.Heal(100);
                yield return null;
            }
            bolt = BodyAt(4);
            Assert.Greater(bolt.Id, oldId);
            Assert.AreEqual(owner.Modifier, State.ArenaBinding(bolt.Id).Value.Modifier);
            Assert.True(cues.Present(bolt.Id, style, Pulse.Activate, 1));
            Assert.AreEqual(Pulse.None, CueAt(bolt.Id).Pulse);
            Debug.Log($"G3-14 W26 {oldId}->{bolt.Id} live={Views.Count}, t={State.Time}");
            yield return CrowdLayout(bolt, crest, flag);
            yield return ReviewCueFade(crest);
            CollectionAssert.AreEqual(campaign, File.ReadAllBytes(Live("run.json")));
        }
        finally
        {
            AudioListener.volume = volume;
        }
    }

    private IEnumerator CrowdLayout(EnemyView bolt, EnemyView crest, EnemyView flag)
    {
        var cues = Views.Cues;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        var center = Player.Position;
        var poses = new Dictionary<EnemyView, Vector3>();
        void Place(int ordinal, float x, float z)
        {
            var view = BodyAt(ordinal);
            poses.TryAdd(view, view.Position);
            view.transform.position = center + new Vector3(x, 0, z);
        }
        var metal = crest.GetComponentInChildren<SkinnedMeshRenderer>();
        var ordinary = BodyAt(2).GetComponentInChildren<SkinnedMeshRenderer>();
        var material = metal.sharedMaterial;
        Assert.AreSame(material, ordinary.sharedMaterial);
        var shield = new Style(Glyph.Crest, true);
        var range = ((ArenaPlan.Commander)State.ArenaBinding(flag.Id).Value.Modifier.Value.Effect).RadiusMetres;
        Assert.True(cues.Present(flag.Id, new Style(Glyph.Pennant, false, range)));
        Assert.True(cues.Present(crest.Id, shield));
        foreach (int n in new[] { 2, 4, 6 })
            Assert.True(cues.SetRecipient(BodyAt(n).Id, true));
        foreach (int n in new[] { 4, 8, 10 })
            Ui.Enemies.ApplyGuardPiercingDamage(BodyAt(n).Id, 1, State.Time, Ui.Combat);
        for (int i = 0; i < 5; i++)
            yield return null;
        Pause.Pause(PauseReason.Menu);
        // Only the held presentation changes. Restore every transform before the next simulation step.
        Place(1, 3, 2);
        Place(5, 4.35f, 2.3f);
        Place(2, 2.6f, -2);
        Place(3, 6, .1f);
        Place(4, -2.8f, -.8f);
        Place(6, -5.5f, -2.3f);
        Place(7, 7, 5);
        Place(8, -5.5f, 2.4f);
        Place(10, -2.1f, 4);
        Place(9, 0, 5);
        hub.Publish(new EnemyTelegraph(BodyAt(1).Id, .8f));
        hub.Publish(new EnemyLeapAimed(BodyAt(2).Id, BodyAt(2).Position.ToNum(),
            (center + new Vector3(-1, 0, -1.65f)).ToNum(), 1.55f, .5f, .4f));
        var rings = _game.Scope.Resolve<TelegraphRings>();
        Assert.Positive(rings.Count);
        rings.Step(.65f);
        yield return null;
        Assert.True(BodyAt(2).HealthBar.EliteVisible);
        Assert.True(BodyAt(3).HealthBar.EliteVisible);
        foreach (int n in new[] { 1, 2, 3, 4, 5, 3, 0, 5 })
        {
            Assert.True(cues.Present(bolt.Id, new Style(Glyph.Bolt, true, 0, n)));
            yield return null;
            CheckMarkers();
            var pins = Pins;
            Assert.AreEqual(n, CueAt(bolt.Id).Style.Stacks);
            Assert.AreEqual(1, pins.Count(p => p.EnemyId == bolt.Id));
            Assert.True(pins.All(p => !p.raycastTarget));
            Assert.AreSame(material, metal.sharedMaterial);
            Assert.AreSame(material, ordinary.sharedMaterial);
            if (n == 1)
                ReadFloor("repaired");
        }
        ReadFloor("crowd", true);
        CheckCueSpacing();
        var events = EventSystem.current;
        var hits = new List<RaycastResult>();
        foreach (var pin in Pins.Where(p => p.EnemyId > 0))
        {
            events.RaycastAll(new PointerEventData(events) { position =
                RectTransformUtility.WorldToScreenPoint(null, pin.transform.position) }, hits);
            Assert.False(hits.Any(hit => hit.gameObject.GetComponent<ModifierMarker>()));
        }
        Place(4, -4.7f, 2.5f);
        Place(5, 17, 1);
        Place(10, -7.2f, .8f);
        // The real protected hit consumed sequence 1. Keep this isolated channel stress sample separate.
        Assert.True(cues.Present(crest.Id, shield with { Range = 3 }, Pulse.Break, 2));
        yield return null;
        ReadFloor("overlap", true);
        CheckCueSpacing();
        WarmCueViews(bolt);
        foreach (var pair in poses)
            pair.Key.transform.position = pair.Value;
        Pause.Resume(PauseReason.Menu);
        yield return null;
        yield return null;
        Assert.True(cues.Present(crest.Id, shield, Pulse.Break, 2));
        Assert.Positive(CueAt(crest.Id).Progress);
        foreach (string name in new[] { "resumed", "expired" })
        {
            if (name == "expired")
                yield return WaitFor(() => CueAt(crest.Id).Pulse == Pulse.None, "break expired");
            Pause.Pause(PauseReason.Menu);
            poses.Clear();
            Place(4, -3, 2);
            Place(8, -5.8f, 1.3f);
            Place(10, -10.9f, -1.1f);
            Place(1, 4, .5f);
            Place(2, 7, 1);
            Place(3, 2, 3);
            yield return null;
            ReadFloor(name);
            foreach (var pair in poses)
                pair.Key.transform.position = pair.Value;
            Pause.Resume(PauseReason.Menu);
        }
    }

    private void CheckCueSpacing()
    {
        CheckMarkers();
        var pins = Pins.Where(p => p.EnemyId > 0).ToArray();
        Assert.AreEqual(5, pins.Length);
        var rects = new List<Rect>();
        foreach (var pin in pins)
        {
            var rect = pin.rectTransform;
            Vector2 size = rect.sizeDelta * rect.localScale.x;
            var bounds = new Rect((Vector2)rect.localPosition - size / 2, size);
            Assert.False(rects.Any(r => bounds.Overlaps(r)));
            Assert.False(Markers.Any(m => bounds.Contains(m.rectTransform.localPosition)));
            rects.Add(bounds);
        }
    }

    private void WarmCueViews(EnemyView bolt, bool motor = false)
    {
        // PlayMode has no assembly reference to the Editor-only allocation helper.
        // Resolve it and the two internal render passes once outside measurement.
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var batches = Ui.Read<RunScope, object>(Ui.InScene<RunScope>(), "_arenaBatches");
        var world = batches.GetType().GetField("_cues", flags).GetValue(batches);
        var ui = Ui.Read<ThreatArrows, object>(Arrows, "_modifiers");
        var drawWorld = (Action<Camera, EnemyViews>)world.GetType().GetMethod("Draw", flags)
            .CreateDelegate(typeof(Action<Camera, EnemyViews>), world);
        var drawHud = (Action<HuntMarker[], Vector3>)ui.GetType().GetMethod("Draw", flags)
            .CreateDelegate(typeof(Action<HuntMarker[], Vector3>), ui);
        var none = (Action<Action, int>)Type.GetType("Soulvail.Tests.Core.Support.AllocationAssert, Soulvail.Tests.Core", true)
            .GetMethod("None").CreateDelegate(typeof(Action<Action, int>));
        var views = Views;
        var cues = views.Cues;
        var hunt = Markers;
        var position = Player.Position;
        var camera = Camera.main;
        var hub = _game.Scope.Resolve<DomainEventHub>();
        int id = bolt.Id, n = 0;
        var start = bolt.Position;
        (int, int, int, int) ResourcesUsed() => (Resources.FindObjectsOfTypeAll<GameObject>().Length,
            Resources.FindObjectsOfTypeAll<Mesh>().Length, Resources.FindObjectsOfTypeAll<Material>().Length,
            hub.SubscriberCount<EnemyDied>() + hub.SubscriberCount<EnemyDespawned>() +
            hub.SubscriberCount<Soulvail.Core.Ai.ArenaEnemyRuntime.ArmorHit>() +
            hub.SubscriberCount<Soulvail.Core.Ai.ArenaEnemyRuntime.ShieldBroken>());
        void Cycle()
        {
            cues.Release(id);
            cues.Bind(id);
            if (motor)
            {
                var axis = (n++ % 4) switch { 0 => Vector3.forward, 2 => Vector3.back, _ => Vector3.zero };
                bolt.Apply(new EnemyMoveIntent(id, axis.ToNum(), default), .01f);
            }
            else
            {
                cues.Present(id, new Style(Glyph.Bolt, true, 4, n++ % 6), Pulse.Activate, n);
                cues.SetRecipient(id, true);
            }
            drawWorld(camera, views);
            drawHud(hunt, position);
        }
        Cycle();
        var resources = ResourcesUsed();
        none(Cycle, 128);
        Assert.AreEqual(resources, ResourcesUsed());
        Debug.Log($"G3-14 stable objects/meshes/materials/subscribers {resources}");
        cues.Release(id);
        cues.Bind(id);
        if (motor)
        {
            bolt.transform.position = start;
            return;
        }
        cues.SetRecipient(id, true);
        cues.Present(id, new Style(Glyph.Bolt, true, 0, 5));
    }

    private IEnumerator ReviewCueFade(EnemyView crest, string body = "bullfrog")
    {
        int successor = State.ArenaWave + 1;
        int id = crest.Id;
        var hp = State.PlayerHp;
        var kills = State.ArenaTotals.Kills;
        PierceLive(State.ArenaHuntTarget(0));
        PierceLive(State.ArenaHuntTarget(1));
        FinalSnapshot(.05f);
        Pause.Pause(PauseReason.Menu);
        Assert.AreEqual(kills + 2, State.ArenaTotals.Kills);
        Assert.AreEqual(hp, State.PlayerHp);
        Assert.Zero(Views.Count);
        Assert.Zero(Views.Cues.Count);
        Assert.False(crest.IsBound || crest.gameObject.activeSelf || Views.TryGetId(crest.Body, out _));
        yield return _game.Acknowledged();
        yield return null;
        Assert.True(Pins.All(p => p.EnemyId == 0));
        Assert.True(Poses().All(r => !r.GetComponent<Collider>()));
        var elapsed = State.ArenaTotals.Elapsed;
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaTotals.Elapsed - elapsed >= .149f, "fade");
        Pause.Pause(PauseReason.Menu);
        Assert.Positive(Poses().Length);
        var ids = new List<int>();
        for (int i = 0; i < 4 && !crest.IsBound; i++)
        {
            var next = Ui.Enemies.SpawnSummon(new ContentId("enemy." + body),
                Player.Position.ToNum() + System.Numerics.Vector3.UnitX * (3 + i * 2));
            ids.Add(next.Id);
            Assert.False(Views.Cues.Present(next.Id, new Style(Glyph.Crest)));
        }
        Assert.True(crest.IsBound);
        Assert.AreNotEqual(id, crest.Id);
        Assert.Zero(Views.Cues.Count);
        Assert.Zero(Travel(crest).sqrMagnitude);
        yield return null;
        ReadFloor("reuse");
        foreach (int rental in ids)
            Ui.Enemies.Despawn(rental);
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.ArenaTotals.Elapsed - elapsed >= .349f, "retire");
        yield return null;
        Assert.Zero(Poses().Length);
        ReadFloor("clean");
        yield return WaitFor(() => State.ArenaWave == successor, "next wave");
        Assert.Zero(Views.Cues.Count);
        ReadFloor("fresh");
        // Let the successor replace the sheltered primary before teardown removes it.
        yield return _game.Acknowledged();
    }
}
#endif
