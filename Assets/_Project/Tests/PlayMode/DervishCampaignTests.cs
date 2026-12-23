using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class DervishCampaignTests
{
    private readonly ContentId _hero = new("character.dervish");
    private readonly ContentId _wind = new("skill.dervish.crosswind");
    private AxeMasterCampaignDriver _game;
    private float _scale, _step, _volume;
    private RunState State => _game.State;

    [SetUp]
    public void SetUp()
    {
        _scale = Time.timeScale;
        _step = Time.captureDeltaTime;
        _volume = AudioListener.volume;
        AudioListener.volume = 0f;
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0.1f;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        _game = new AxeMasterCampaignDriver();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        AudioListener.volume = _volume;
        Time.captureDeltaTime = _step;
        yield return BootSmokeTests.RestoreMenu(_scale);
    }

    [UnityTest]
    public IEnumerator BladedancerChoiceAndEquipment([Values(7, 25)] int stage)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Jungle, _hero);
        yield return _game.TestStart(stage);
        _game.Combat.Health.SetExternalInvulnerable(true);
        var player = _game.Resolve<PlayerView>();
        var view = player.GetComponentsInChildren<PathLookView>(true).Single();
        var body = view.transform;
        var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "Dervish_Body");
        var bones = skin.bones;
        var root = skin.rootBone;
        var fans = body.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("WarFan.")).ToArray();
        Assert.That(fans, Has.Length.EqualTo(2));
        var gear = fans.Select(f => (f.transform.parent, f.transform.localScale)).ToArray();
        var scale = body.localScale;
        var id = new ContentId("path.bladedancer");
        int confirmations = 0;
        using var chosen = _game.Hub.Subscribe<PathChosen>(_ => confirmations++);
        var path = _game.Catalog.Path(id);
        var look = _game.Read<PathLookView, CharacterDefinition>(view, "_character").PathSlots[0].Look;
        var cards = _game.InScene<PathCardsView>();
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);

        if (stage == 7)
        {
            // Drive the normal XP and tree sync on either side of the gate without a stage transition.
            var progression = _game.Read<RunState, LevelTracker>(State, "Progression", property: true);
            yield return null;
            Assert.That(State.Level, Is.EqualTo(10));
            _game.OpenTree();
            _game.Click(cards.Card(0), "preview the locked path");
            Assert.That(cards.ChooseEnabled, Is.False);
            yield return null;
            CaptureTree("B06b-Locked");
            cards.Confirm();
            Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(view.Look, Is.Null);
            _game.CloseTree();
            _game.Resume();
            progression.Grant((progression.XpToNext - progression.Xp + 0.01f) / progression.XpGain.Value);
            yield return _game.Until(() => State.IsPathChoiceOpen, "sync level 11");
            Assert.That(State.Level, Is.EqualTo(11));
            var badge = _game.InScene<PointBadge>();
            yield return _game.Until(() => !badge.ToastVisible, "clear level toast");
            CaptureLook("B06b-Base");
        }
        else
        {
            Assert.That(State.Level, Is.EqualTo(30));
            yield return null;
        }

        _game.OpenTree();
        Assert.That(cards.CardText(0), Is.EqualTo("Bladedancer"));
        Assert.That(cards.Card(1).interactable || cards.Card(2).interactable, Is.False);
        _game.Click(cards.Card(0), "preview Bladedancer");
        Assert.That(view.Look, Is.Null);
        Assert.That(cards.ChooseEnabled, Is.True);
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        yield return null;
        if (stage == 7)
            CaptureTree("B06b-Selection");
        int points = State.SkillPoints;
        _game.Click(_game.Read<PathCardsView, UnityEngine.UI.Button>(cards, "_choose"), "choose Bladedancer");
        cards.Confirm();
        Assert.That(confirmations, Is.EqualTo(1));
        Assert.That(State.PathId, Is.EqualTo(id));
        Assert.That(State.SkillPoints, Is.EqualTo(points));
        Assert.That(cards.gameObject.activeInHierarchy, Is.False);
        Assert.That(view.IsShimmering, Is.True);
        CheckLook();
        yield return null;
        Assert.That(view.IsShimmering, Is.True, "paused tree must not spend the shimmer");
        if (stage == 7)
            CaptureTree("B06b-Chosen");
        if (stage == 25)
        {
            foreach (var branch in path.Skills.Select(s => s.Ranks).Concat(tree.Branches))
                _game.Learn(branch, branch.TierCount, CheckLook);
            Assert.That(State.IsTreeFull, Is.True);
            Assert.That(State.TakenNodeCount, Is.EqualTo(29));
            Assert.That(State.SkillPoints, Is.Zero);
            Assert.That(State.OwnedActiveCount, Is.EqualTo(4));
            yield return null;
            CaptureTree("B06b-Full");
        }
        _game.CloseTree();
        if (stage == 25)
        {
            yield return null;
            CapturePanel<PausePresenter>("B06b-Pause");
            BondG5Tests.Capture(_game.InScene<SkillArc>(), "B06b-HudAuto", State);
            _game.OpenSkills();
            yield return null;
            Assert.That(_game.SkillRows(), Has.Length.EqualTo(4));
            CapturePanel<SkillsPresenter>("B06b-Auto");
            foreach (var row in _game.SkillRows())
                _game.SkillToggle(row.SkillId).OnPointerClick(new PointerEventData(EventSystem.current));
            Assert.That(State.ManualSlotCount, Is.EqualTo(4));
            yield return null;
            CapturePanel<SkillsPresenter>("B06b-Manual");
            _game.CloseSkills();
            if (Capturing)
            {
                var text = _game.Resolve<TableLocalizer>();
                string locale = text.Locale;
                try
                {
                    text.SetLocale("qps-ploc");
                    _game.OpenSkills();
                    yield return null;
                    CapturePanel<SkillsPresenter>("B06b-PseudoSkills");
                    _game.CloseSkills();
                }
                finally
                {
                    text.SetLocale(locale);
                }
            }
        }
        Assert.That(PathLookView.ShimmerDuration, Is.EqualTo(0.4f));
        Time.captureDeltaTime = 0.05f;
        _game.Resume();
        float start = Time.time;
        yield return _game.Until(() =>
        {
            float elapsed = Time.time - start;
            if (stage == 7 && elapsed >= 0.1f && elapsed < 0.15f)
                CaptureLook("B06b-Shimmer");
            return !view.IsShimmering;
        }, "finish the Bladedancer shimmer");
        Assert.That(Time.time - start, Is.EqualTo(0.4f).Within(0.06f));
        Assert.That(confirmations, Is.EqualTo(1));
        yield return null;
        CheckLook();
        if (stage == 25)
            yield return CombatControls();
        else
            CaptureLook("B06b-Look");

        void CheckLook()
        {
            if (State.TakenNodeCount == 5)
            {
                CaptureTree("B06b-Compare");
                CaptureCompactTree();
            }
            Assert.That(view.Look, Is.SameAs(look));
            Assert.That(body.localScale, Is.EqualTo(scale));
            Assert.That(skin.bones, Is.EqualTo(bones));
            Assert.That(skin.rootBone, Is.SameAs(root));
            Assert.That(skin.sharedMesh, Is.SameAs(look.Materials[0].Mesh));
            Assert.That(skin.sharedMaterial, Is.SameAs(look.Materials[0].Material));
            Assert.That(body.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("WarFan.")), Is.EqualTo(fans));
            for (int i = 0; i < fans.Length; i++)
            {
                var fan = fans[i];
                var swap = look.Materials.Single(m => m.Renderer == fan.name);
                Assert.That((fan.transform.parent, fan.transform.localScale), Is.EqualTo(gear[i]));
                Assert.That(fan.sharedMesh, Is.SameAs(swap.Mesh));
                Assert.That(fan.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(swap.Material));
            }
        }
    }

    private void CaptureLook(string name, bool sequence = false)
    {
        if (!Capturing)
            return;
        var arc = _game.InScene<SkillArc>();
        if (!sequence)
            BondG5Tests.Capture(arc, name + "-Run", State);
        var player = _game.Resolve<PlayerView>();
        var body = player.GetComponentInChildren<PathLookView>().transform;
        var camera = Camera.main;
        float fov = camera.fieldOfView;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        try
        {
            camera.fieldOfView = fov * 0.3f;
            camera.transform.rotation = Quaternion.Euler(16, body.eulerAngles.y + 160, 0);
            camera.transform.position = player.Position + Vector3.up * 0.95f - camera.transform.forward * 10f;
            BondG5Tests.Capture(arc, name, State, sequence);
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
        }
    }

    private IEnumerator CombatControls()
    {
        Time.captureDeltaTime = 1f / 30f;
        var arc = _game.InScene<SkillArc>();
        var ids = arc.Actives.Select(b => b.Id).ToArray();
        Assert.That(ids.Length, Is.EqualTo(4));
        Assert.That(arc.Actives.All(b => !b.IsLocked && !b.AutoBadge), Is.True);
        var casts = new List<SkillCast>();
        using var sub = _game.Hub.Subscribe<SkillCast>(casts.Add);
        yield return _game.Until(() => Boss(25) != null, "spawn Croaker");
        BondG5Tests.Capture(arc, "B06b-HudManual", State);
        // Keep a legal target in reach through the Croaker's underground phases.
        var player = _game.Resolve<PlayerView>();
        _game.Combat.Health.SetExternalInvulnerable(true);
        var origin = player.Position + Vector3.forward * 3f;
        player.Teleport(origin);
        foreach (var offset in new[] { new Vector3(-2, 0, 3), new Vector3(2, 0, 3),
            new Vector3(-1, 0, 2), new Vector3(1, 0, 2), new Vector3(0, 0, 4) })
        {
            var enemy = _game.Enemies.Spawn(new ContentId("enemy.frog"), (origin + offset).ToNum());
            enemy.Health.MaxHp.Base = 10000;
            enemy.Health.Heal(10000);
        }
        yield return _game.Until(() => State.FlowPoints > 0, "gain Flow");
        bool frames = Capturing;
        int peak = 0;
        bool trance = false;
        int next = 0;
        // Start orbit and the field first, then layer the two fans and Crosswind.
        int[] order = { 2, 3, 1, 0 };
        for (int i = 0; i < 210; i++)
        {
            _game.Combat.Health.Heal(State.PlayerMaxHp);
            if (i % 15 == 0 && next < order.Length)
            {
                _game.ArcPress(ids[order[next]], hold: false);
            }
            yield return null;
            next = casts.Count;
            peak = Mathf.Max(peak, State.PerfectRhythmStacks);
            trance |= State.TranceRemaining > 0;
            if (frames)
            {
                BondG5Tests.Capture(arc, $"B06b-Combat-{i:D3}", State, true);
                System.IO.File.AppendAllText(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"), "rhythm.csv"),
                    $"{i},{State.PerfectRhythmStacks},{State.FlowPoints},{State.TranceRemaining},{casts.Count}\n");
            }
        }
        Assert.That(casts.Select(c => c.SkillId), Is.EqualTo(order.Select(i => ids[i])));
        Assert.That(casts.All(c => !c.WasAuto), Is.True);
        Assert.That(peak, Is.EqualTo(5));
        Assert.That(trance, Is.True);
        Assert.That(State.StatusRefused, Is.False);
        _game.ArcPress(ids[1], hold: true);
        yield return null;
        Assert.That(State.IsAutoCast(ids[1]), Is.True);
        Assert.That(casts.Count, Is.EqualTo(4));
        yield return _game.Until(() => casts.Count > 4, "auto-cast the fan after its existing cooldown");
        Assert.That(casts[4].SkillId, Is.EqualTo(ids[1]));
        Assert.That(casts[4].WasAuto, Is.True);
    }

    private static bool Capturing => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));

    private void CaptureCompactTree()
    {
        if (!Capturing)
            return;
        var text = _game.Resolve<TableLocalizer>();
        var tree = _game.InScene<TreeViewPresenter>();
        string locale = text.Locale;
        try
        {
            text.SetLocale("qps-ploc");
            var safe = (RectTransform)tree.GetComponentInChildren<SafeAreaFitter>().transform;
            CapturePanel<TreeViewPresenter>("B06b-Compact", () => tree.UsePixelsPerDp(safe.rect.height / 320f));
        }
        finally
        {
            text.SetLocale(locale);
            tree.UsePixelsPerDp(0f);
        }
    }

    private void CaptureTree(string name) => CapturePanel<TreeViewPresenter>(name);

    private void CapturePanel<T>(string name, System.Action beforeRender = null) where T : Component
    {
        if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
            return;
        var canvas = _game.InScene<T>().GetComponentInParent<Canvas>().rootCanvas;
        var mode = canvas.renderMode;
        var camera = canvas.worldCamera;
        float plane = canvas.planeDistance;
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = Camera.main.nearClipPlane + 0.5f;
            BondG5Tests.Capture(_game.InScene<SkillArc>(), name, State, beforeRender: beforeRender);
        }
        finally
        {
            canvas.renderMode = mode;
            canvas.worldCamera = camera;
            canvas.planeDistance = plane;
        }
    }

    [UnityTest]
    public IEnumerator PlayThroughEveryGate([Values("mode.jungle", "mode.sunscar")] string place)
    {
        var mode = new ContentId(place);
        yield return _game.Boot(mode, _hero);
        yield return _game.Play();
        Assert.That(State.Level, Is.EqualTo(1));
        AssertEmpty();
        var clears = new List<int>();
        var bosses = new List<ContentId>();
        int wins = 0, rewards = 0;
        using var clear = _game.Hub.Subscribe<StageCleared>(e => clears.Add(e.Stage));
        using var finish = _game.Hub.Subscribe<ModeFinished>(_ => wins++);
        using var payout = _game.Hub.Subscribe<ShardsAwarded>(_ => rewards++);
        var pool = _game.InScene<CrescentWaveViews>();
        var meshes = _game.Read<CrescentWaveViews, MeshFilter[]>(pool, "_pool").ToArray();
        for (int stage = 1; stage <= 30; stage++)
        {
            Assert.That(State.ModeId, Is.EqualTo(mode));
            Assert.That(State.StageIndex, Is.EqualTo(stage));
            // Transition can release external protection. Keep this routing pass independent of damage.
            _game.Combat.Health.SetExternalInvulnerable(true);
            _game.Combat.Health.Heal(State.PlayerMaxHp);
            AssertClean();
            if (stage == 10 || stage == 24)
            {
                Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
                foreach (var branch in tree.Branches)
                    for (int i = stage == 10 ? 1 : 2; i <= (stage == 10 ? 1 : 3); i++)
                        _game.Run.TakeNode(branch.Tier(i)[0]);
                Assert.That(State.TakenNodeCount, Is.EqualTo(stage == 10 ? 3 : 9));
            }
            if (stage % 5 == 0)
            {
                yield return _game.Until(() => Boss(stage) != null, $"spawn boss {stage}");
                bosses.Add(Boss(stage).Spec.Id);
            }
            if (stage == 1 || stage == 24)
            {
                yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "spawn group");
                _game.MoveNear(_game.Enemies.Registry.Alive[0]);
                yield return _game.Until(() => !State.InFlightCrescents.IsEmpty, "release a wave");
                if (stage == 24)
                {
                    Time.captureDeltaTime = 1f / 30;
                    yield return ProfileGroup();
                    Time.captureDeltaTime = 0.1f;
                }
                Capture("group");
            }
            if (stage == 30)
                break;
            yield return _game.ShortenEncounter(() => clears.Count == stage);
            Assert.That(clears.Last(), Is.EqualTo(stage));
            Assert.That(_game.Saved.Value.StageIndex, Is.EqualTo(stage + 1));
            yield return Cross(stage + 1);
            Assert.That(_game.Read<CrescentWaveViews, MeshFilter[]>(pool, "_pool"), Is.EqualTo(meshes));
        }
        yield return _game.ShortenEncounter(() => !_game.Run.IsRunning);
        Assert.That(bosses, Has.Count.EqualTo(6));
        yield return Results();
        Assert.That(wins, Is.EqualTo(1));
        Assert.That(rewards, Is.EqualTo(1));
        var profile = _game.Disk.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(profile.FinishedModeIds, Does.Contain(mode));
        // Payout counts stages strictly below its depth, including the last cleared room.
        Assert.That(profile.BestStage(mode), Is.EqualTo(_game.Catalog.Mode(mode).FinalStage + 1));
        Assert.That(profile.Shards, Is.Positive);
        yield return _game.Play();
        AssertEmpty();
    }

    [UnityTest]
    public IEnumerator BladedancerCheckpoint([Values("mode.jungle", "mode.sunscar")] string place)
    {
        bool allManual = place == "mode.jungle";
        yield return _game.Boot(new ContentId(place), _hero);
        yield return _game.TestStart(25);
        _game.Combat.Health.SetExternalInvulnerable(true);
        var rig = new DervishLookCheck(_game);
        var path = _game.Catalog.Path(new ContentId("path.bladedancer"));
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        Assert.That((State.Level, State.SkillPoints), Is.EqualTo((30, 29)));
        string prefix = allManual ? "B06c" : "B06c-Sunscar";
        yield return null;
        yield return null;
        CaptureLook(prefix + "-Base");
        _game.OpenTree();
        if (allManual)
            LearnBase();
        ChooseBladedancer();
        foreach (var skill in path.Skills)
            _game.Learn(skill.Ranks, skill.Ranks.TierCount);
        if (!allManual)
            LearnBase();
        Assert.That(State.TakenNodeCount, Is.EqualTo(29));
        Assert.That(State.IsTreeFull, Is.True);
        var actives = Enumerable.Range(0, 4).Select(State.SkillIdAt).ToArray();
        _game.CloseTree();
        _game.OpenSkills();
        foreach (var id in actives.Reverse())
            if (allManual || id == _wind || id == actives[1])
                _game.SkillToggle(id).isOn = false;
        Assert.That(State.ManualSlotCount, Is.EqualTo(allManual ? 4 : 2));
        _game.CloseSkills();
        _game.Resume();
        yield return _game.Until(() => Boss(25) != null, "spawn stage 25 boss");
        yield return ClearAndCheckDisk(26);
        var checkpoint = _game.Saved.Value;
        TestContext.WriteLine($"{place} seed {checkpoint.Seed}, HP {checkpoint.PlayerHp}, shield {checkpoint.PlayerShield}, " +
            $"level {checkpoint.Level}, XP {checkpoint.Xp}, points {checkpoint.PendingLevelUps}, " +
            $"nodes {string.Join(",", checkpoint.TakenNodeIds)}, slots {string.Join(",", checkpoint.ManualSkillIds)}");
        yield return Cross(26);
        CheckProgress(checkpoint);
        Assert.That(State.PathId, Is.EqualTo(path.Id));
        yield return null;
        CaptureLook(prefix + "-BeforeQuit");
        if (Capturing)
            yield return FilmLook(prefix + "-Passage");

        for (int cycle = 1; cycle <= 2; cycle++)
        {
            // A change since Clear belongs to this attempt only.
            _game.Run.SetAutoCast(_wind, true);
            yield return _game.QuitAndContinue(26, () =>
            {
                CheckDisk(checkpoint);
                if (Capturing)
                {
                    var menu = _game.InScene<MenuPresenter>();
                    BondG5Tests.CapturePanel(menu, prefix + "-Quit" + cycle, State, true, () =>
                    {
                        var preview = _game.Read<MenuPresenter, CharacterPreview>(menu, "_preview");
                        var image = _game.Read<MenuPresenter, RawImage>(menu, "_classPreview");
                        Vector2 size = image.rectTransform.rect.size * image.canvas.scaleFactor;
                        preview.Resize(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y));
                        image.texture = preview.Texture;
                        _game.Read<CharacterPreview, Camera>(preview, "_camera").Render();
                    });
                }
            });
            CheckProgress(checkpoint);
            Assert.That(State.PathId, Is.EqualTo(path.Id));
            Assert.That(State.IsTreeFull, Is.True);
            Assert.That(State.StatusCount, Is.Zero);
            Assert.That(State.PlayerPoisonStacks, Is.Zero);
            Assert.That(State.MovementSkillReadyCharges, Is.EqualTo(State.MovementSkillMaxCharges));
            Assert.That(_game.Combat.Weapon.IsSwinging, Is.False);
            rig.Check(true);
            _game.Combat.Health.SetExternalInvulnerable(true);
            yield return null;
            yield return null;
            CaptureLook(prefix + "-Continue" + cycle);
            if (Capturing)
                yield return FilmLook(prefix + "-Arrival" + cycle);
            _game.OpenTree();
            foreach (var branch in tree.Branches.Concat(path.Skills.Select(s => s.Ranks)))
                Assert.That(_game.TreeRow(branch.Tier(1)[0]).FilledPips, Is.EqualTo(branch.TierCount));
            yield return null;
            if (cycle == 1)
                CaptureTree(prefix + "-Tree");
            _game.CloseTree();
            _game.OpenSkills();
            yield return null;
            Assert.That(_game.SkillRows().Select(r => r.SkillId), Is.EqualTo(actives));
            for (int i = 0; i < actives.Length; i++)
            {
                var id = actives[i];
                bool auto = !checkpoint.ManualSkillIds.Contains(id);
                Assert.That(State.SkillIdAt(i), Is.EqualTo(id));
                Assert.That(State.IsSkillReady(i), Is.True);
                Assert.That(State.IsAutoCast(id), Is.EqualTo(auto));
                Assert.That(_game.SkillToggle(id).isOn, Is.EqualTo(auto));
                Assert.That(_game.ArcButton(id).AutoBadge, Is.EqualTo(auto));
            }
            if (cycle == 1)
                CapturePanel<SkillsPresenter>(prefix + "-Skills");
            _game.CloseSkills();
            _game.Resume();
            if (cycle == 1)
                yield return MovingAfterContinue(rig, prefix, allManual);
        }

        yield return Defeat();
        yield return _game.Play();
        AssertEmpty();
        rig.Check(false);
        yield return null;
        yield return null;
        CaptureLook(prefix + "-Fresh");

        void LearnBase()
        {
            foreach (var branch in tree.Branches)
                _game.Learn(branch, branch.TierCount);
        }
    }

    private IEnumerator FilmLook(string name)
    {
        float step = Time.captureDeltaTime;
        var view = _game.Resolve<PlayerView>().GetComponentInChildren<PathLookView>();
        try
        {
            Time.captureDeltaTime = 1f / 30;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                Assert.That(view.IsShimmering, Is.False);
                CaptureLook($"{name}-{i:D3}", sequence: true);
            }
        }
        finally
        {
            Time.captureDeltaTime = step;
        }
    }

    private void ChooseBladedancer()
    {
        var cards = _game.InScene<PathCardsView>();
        _game.Click(cards.Card(0), "preview Bladedancer");
        _game.Click(_game.Read<PathCardsView, Button>(cards, "_choose"), "choose Bladedancer");
        Assert.That(State.PathId.Value, Is.EqualTo("path.bladedancer"));
    }

    // Compare at Clear and again in Menu before the next RunScope writes on startup.
    private void CheckDisk(RunSnapshot expected)
    {
        var disk = _game.Disk.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(disk.WrittenAt, Is.EqualTo(_game.Saved.Value.WrittenAt));
        Assert.That(disk.Version, Is.EqualTo(8));
        Assert.That(disk.Random, Is.EqualTo(_game.Saved.Value.Random));
        Assert.That(disk.Level, Is.EqualTo(expected.Level));
        Assert.That(disk.Xp, Is.EqualTo(expected.Xp).Within(0.001f));
        Assert.That(disk.PendingLevelUps, Is.EqualTo(expected.PendingLevelUps));
        Assert.That(disk.RunTime, Is.EqualTo(expected.RunTime).Within(0.001f));
        Assert.That(disk.StageIndex, Is.EqualTo(expected.StageIndex));
        Assert.That(disk.ModeId, Is.EqualTo(expected.ModeId));
        Assert.That(disk.CharacterId, Is.EqualTo(_hero));
        Assert.That(disk.Seed, Is.EqualTo(expected.Seed));
        Assert.That(disk.Random, Is.EqualTo(expected.Random));
        Assert.That(disk.TakenNodeIds, Is.EqualTo(expected.TakenNodeIds));
        Assert.That(disk.ManualSkillIds, Is.EqualTo(expected.ManualSkillIds));
        Assert.That(disk.PlayerHp, Is.EqualTo(expected.PlayerHp).Within(0.001f));
        Assert.That(disk.PlayerShield, Is.EqualTo(expected.PlayerShield));
        Assert.That(disk.Economy, Is.EqualTo(expected.Economy));
        Assert.That(disk.BanishedNodeIds, Is.EqualTo(expected.BanishedNodeIds));
        Assert.That(disk.PactedNodeIds, Is.EqualTo(expected.PactedNodeIds));
        Assert.That(disk.OrdealIds, Is.EqualTo(expected.OrdealIds));
        if (Capturing)
        {
            string folder = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
            string source = System.IO.Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.RunFileName);
            System.IO.File.Copy(source, System.IO.Path.Combine(folder, $"{disk.ModeId}-{disk.WrittenAt.Ticks}.json"), true);
        }
    }

    private IEnumerator MovingAfterContinue(DervishLookCheck rig, string prefix, bool allManual)
    {
        Time.captureDeltaTime = 1f / 30;
        var arc = _game.InScene<SkillArc>();
        var stick = _game.Resolve<HudPresenter>().GetComponentInChildren<FloatingStick>();
        var drag = new PointerEventData(EventSystem.current) { pointerId = 9 };
        drag.position = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position);
        stick.OnPointerDown(drag);
        drag.position = _game.Read<FloatingStick, Vector2>(stick, "_originPx") +
            Vector2.up * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnDrag(drag);
        var attacks = new List<CrescentStroke>();
        using var release = _game.Hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source == CrescentSource.Basic)
                attacks.Add(e.Wave.Stroke);
        });
        try
        {
            yield return _game.Until(() => State.PlayerVelocity.LengthSquared() > 0, "move after Continue");
            int frame = 0;
            while (attacks.Count == 0 && frame < 180)
            {
                if (frame == 105 && _game.Enemies.Registry.AliveCount > 0)
                    _game.MoveNear(_game.Enemies.Registry.Alive[0]);
                yield return null;
                Film();
            }
            Assert.That(attacks, Is.Not.Empty);
            Assert.That(attacks[0], Is.EqualTo(CrescentStroke.Right));
            Assert.That(State.PlayerVelocity.LengthSquared(), Is.Positive);
            _game.Run.MovementSkill();
            yield return null;
            Film();
            // The coroutine resumes before the view's LateUpdate. Observe the first
            // protected frame after the view has actually rendered it.
            Assert.That(State.HasGlideProtection, Is.True);
            yield return null;
            Film();
            Assert.That(State.HasGlideProtection && rig.Pearl.enabled, Is.True);
            while (State.IsGliding && frame < 210)
            {
                yield return null;
                Film();
            }
            Assert.That(rig.Pearl.enabled, Is.False);
            Assert.That(State.PlayerGrantedShield, Is.Positive);
            Assert.That(State.WindBarrierRemaining, Is.Positive);
            if (allManual)
            {
                // Supply reachable targets even when Glide took us past the last wave.
                var origin = _game.Resolve<PlayerView>().Position;
                for (int i = -2; i <= 2; i++)
                {
                    var enemy = _game.Enemies.Spawn(new ContentId("enemy.frog"), (origin + new Vector3(i, 0, 3)).ToNum());
                    enemy.Health.MaxHp.Base = 10000;
                    enemy.Health.Heal(10000);
                }
                yield return null;
                Film();
                var skills = arc.Actives.Select(b => b.Id).ToArray();
                _game.ArcPress(skills[2], hold: false);
                for (int i = 0; i < 32; i++)
                {
                    if (i == 15)
                        _game.ArcPress(skills[3], hold: false);
                    yield return null;
                    Film();
                }
                Assert.That(State.Orbit.Count, Is.EqualTo(5));
                Assert.That(State.IsSkillReady(3), Is.False);
            }
            _game.Combat.Health.SetExternalInvulnerable(false);
            Assert.That(_game.Combat.ApplyPoison(0.01f, 4f, 2), Is.True);
            Assert.That(State.PlayerPoisonStacks, Is.Positive);

            void Film()
            {
                if (Capturing)
                    BondG5Tests.Capture(arc, $"{prefix}-Motion-{frame:D3}", State, true);
                frame++;
            }
        }
        finally
        {
            stick.OnPointerUp(drag);
            Time.captureDeltaTime = 0.1f;
        }
    }

    [UnityTest]
    public IEnumerator ChoiceAcrossPassage([Values(0, 1, 2)] int ranks)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Jungle, _hero);
        int start = ranks == 2 ? 29 : 24;
        yield return _game.TestStart(start);
        _game.Combat.Health.SetExternalInvulnerable(true);
        var rig = new DervishLookCheck(_game);
        _game.OpenTree();
        ChooseBladedancer();
        var path = _game.Catalog.Path(State.PathId);
        if (ranks > 0)
            _game.Learn(path.Skills[1].Ranks, ranks);
        _game.CloseTree();
        _game.Resume();
        yield return ClearAndCheckDisk(start + 1);
        var checkpoint = _game.Saved.Value;
        if (ranks == 0)
        {
            yield return Cross(start + 1);
            Assert.That(State.PathId, Is.EqualTo(path.Id));
            Assert.That(State.IsPathChoiceOpen, Is.False);
        }
        else
            Assert.That(State.StageIndex, Is.EqualTo(start));
        yield return _game.QuitAndContinue(start + 1, () => CheckDisk(checkpoint));
        CheckProgress(checkpoint);
        Assert.That(State.PathId, Is.EqualTo(ranks == 0 ? default : path.Id));
        Assert.That(State.IsPathChoiceOpen, Is.EqualTo(ranks == 0));
        Assert.That(State.OwnedActiveCount, Is.EqualTo(ranks == 0 ? 0 : 1));
        rig.Check(ranks != 0);
        if (ranks != 2)
            yield break;

        int wins = 0, rewards = 0;
        using var finish = _game.Hub.Subscribe<ModeFinished>(_ => wins++);
        using var payout = _game.Hub.Subscribe<ShardsAwarded>(_ => rewards++);
        _game.Combat.Health.SetExternalInvulnerable(true);
        yield return _game.ShortenEncounter(() => !_game.Run.IsRunning);
        yield return Results();
        Assert.That((wins, rewards), Is.EqualTo((1, 1)));
        foreach (var hero in new[] { AxeMasterCampaignDriver.Beastmaster, new ContentId("character.ranger"), _hero })
        {
            _game.SelectHero(hero);
            yield return _game.Play();
            Assert.That(State.TakenNodeIds, Is.Empty);
            Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(State.ManualSlotCount, Is.Zero);
            if (hero == _hero)
                rig.Check(false);
            else
                yield return Defeat();
        }
    }

    [UnityTest]
    public IEnumerator RankedPassageAndRepeatedContinue([Values("mode.jungle", "mode.sunscar")] string place)
    {
        yield return _game.Boot(new ContentId(place), _hero);
        yield return _game.TestStart(25);
        Assert.That(State.Level, Is.EqualTo(30));
        Assert.That(State.SkillPoints, Is.EqualTo(29));
        _game.Combat.Health.SetExternalInvulnerable(true);
        Buy(3);
        Assert.That(State.TakenNodeIds, Is.Unique);
        Assert.That(State.SkillPoints, Is.EqualTo(20));
        yield return _game.Until(() => Boss(25) != null, "enter boss arena");
        _game.MoveNear(Boss(25));
        yield return _game.Until(() => State.FlowPoints > 0, "earn Flow on the boss");
        _game.ArcPress(_wind, hold: false);
        yield return _game.Until(() => !State.IsSkillReady(0), "accept Manual Crosswind");
        _game.OpenPause();
        float fraction = State.SkillCooldownFraction(0);
        int flow = State.FlowPoints;
        yield return null;
        Assert.That(State.SkillCooldownFraction(0), Is.EqualTo(fraction));
        Assert.That(State.FlowPoints, Is.EqualTo(flow));
        _game.Resume();
        yield return ClearAndCheckDisk(26);
        var before = _game.Saved.Value;
        yield return Cross(26);
        CheckArrival(before);
        for (int i = 0; i < 2; i++)
        {
            _game.Run.SetAutoCast(_wind, true);
            Assert.That(State.IsAutoCast(_wind), Is.True);
            yield return _game.QuitAndContinue(26);
            CheckArrival(before);
            Assert.That(State.IsSkillReady(0), Is.True);
            Assert.That(State.SkillCooldownSeconds(0), Is.EqualTo(6f));
            Assert.That(_game.ArcButton(_wind).AutoBadge, Is.False);
            Assert.That(_game.Profile.Current.Shards, Is.Zero);
        }
    }

    [UnityTest]
    public IEnumerator InterruptedPartialTreeAndReplay([Values("mode.jungle", "mode.sunscar")] string place)
    {
        yield return _game.Boot(new ContentId(place), _hero);
        yield return _game.TestStart(24);
        _game.Combat.Health.SetExternalInvulnerable(true);
        Buy(1);
        yield return ClearAndCheckDisk(25);
        var before = _game.Saved.Value;
        Assert.That(State.StageIndex, Is.EqualTo(24));
        yield return _game.QuitAndContinue(25);
        CheckArrival(before);
        Assert.That(State.TakenNodeCount, Is.EqualTo(3));
        Assert.That(State.SkillCooldownSeconds(0), Is.EqualTo(8f));
        yield return Defeat();
        foreach (int stage in new[] { 30, 1, 25 })
        {
            yield return _game.TestStart(stage);
            Assert.That(State.ModeId.Value, Is.EqualTo(place));
            AssertEmpty();
            yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "reach combat after Home");
            if (stage != 25)
                yield return Defeat();
        }
    }

    [UnityTest]
    public IEnumerator FocusCastAndGlideTogether([Values(false, true)] bool keyboard)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Jungle, _hero);
        yield return _game.StartSeeded(25, 17);
        Time.captureDeltaTime = 1f / 60f;
        Buy(3);
        yield return _game.Until(() => Boss(25) != null, "spawn Croaker");
        var target = Boss(25);
        _game.MoveNear(target);
        yield return _game.Until(() => State.FlowPoints > 0, "acquire the exposed boss before input");
        var hud = _game.Resolve<HudPresenter>();
        var stick = hud.GetComponentInChildren<FloatingStick>();
        var move = hud.GetComponentInChildren<OnScreenButton>();
        var drag = new PointerEventData(EventSystem.current) { pointerId = 9 };
        var tap = new PointerEventData(EventSystem.current) { pointerId = 10 };

        Keyboard device = null;
#if UNITY_EDITOR
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var routing = settings.editorInputBehaviorInPlayMode;
#endif
        try
        {
            if (keyboard)
            {
                // Batch mode has no focused Game view. Restore the original routing in finally.
#if UNITY_EDITOR
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                device = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(device, new KeyboardState(Key.D));
            }
            else
            {
                drag.position = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position);
                stick.OnPointerDown(drag);
                drag.position = _game.Read<FloatingStick, Vector2>(stick, "_originPx") +
                    Vector2.right * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
                stick.OnDrag(drag);
            }
            yield return _game.Until(() => State.PlayerVelocity.X > 0f, "move right");
            _game.Run.FocusTarget(target.Position);
            _game.ArcPress(_wind, hold: false);
            if (keyboard)
                InputSystem.QueueStateEvent(device, new KeyboardState(Key.D, Key.Space));
            else
                move.OnPointerDown(tap);
            yield return _game.Until(() => State.IsGliding, "start Glide");
            Assert.That(State.IsSkillReady(0), Is.False, "Crosswind did not start with Glide");
            Assert.That(_game.Combat.Targeter.FocusedTargetId, Is.EqualTo(target.Id));
            Assert.That(State.HasGlideProtection, Is.True);
            // A pulse isolates protection from the boss hit cooldown.
            Assert.That(_game.Combat.ApplyPulse(1f, State.Time).Blocked, Is.True);
            yield return _game.Until(() => !State.HasGlideProtection, "leave protected opening");
            Assert.That(State.IsGliding, Is.True);
            Assert.That(_game.Combat.ApplyPulse(1f, State.Time).ToHp, Is.Positive);
            yield return _game.Until(() => State.WindBarrierRemaining > 0, "land with barrier");
            Assert.That(State.PlayerGrantedShield, Is.Positive);
        }
        finally
        {
            if (device != null)
                InputSystem.RemoveDevice(device);
            if (keyboard)
            {
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = routing;
                settings.backgroundBehavior = background;
#endif
            }
            else
            {
                move.OnPointerUp(tap);
                stick.OnPointerUp(drag);
            }
        }
    }

    [UnityTest]
    public IEnumerator SunscarWarnings([Values(25, 30)] int stage)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Sunscar, _hero);
        yield return _game.StartSeeded(stage, 17);
        _game.Combat.Health.SetExternalInvulnerable(true);
        Buy(3);
        _game.Run.SetAutoCast(_wind, true);
        var seen = new HashSet<string>();
        var pending = new Queue<string>();
        void Mark(string pose)
        {
            if (seen.Add(pose))
                pending.Enqueue(pose);
        }
        using var matriarch = _game.Hub.Subscribe<MatriarchFlightChanged>(e => Mark(e.Airborne ? "air" : "land"));
        using var tell = _game.Hub.Subscribe<MatriarchArmed>(e => Mark(e.Move.ToString()));
        using var king = _game.Hub.Subscribe<BuriedKingStateChanged>(e => Mark(e.Pose.ToString()));
        yield return _game.Until(() => Boss(stage) != null, "spawn Sunscar boss");
        var boss = Boss(stage);
        var hero = _game.Resolve<PlayerView>();
        Vector3 start = hero.Position;
        Vector3 origin = new(boss.Position.X, start.y, boss.Position.Z);
        Vector3 inward = (start - origin).normalized;
        Time.captureDeltaTime = 1f / 30;
        string[] required = stage == 25 ? new[] { "air", "land" } :
            new[] { "LungeTravel", "Returning", "SpinActive" };
        hero.Teleport(origin + inward * (stage == 25 ? 4f : 6f));
        bool crossed = false;
        int slow = 0;
        string shot = "";
        for (int frame = 0; frame < 1200 && boss.IsAlive; frame++)
        {
            yield return null;
            if (pending.Count != 0)
            {
                shot = pending.Dequeue();
                Capture(shot);
                slow = 3;
            }
            else if (slow > 0)
                Capture(shot + "-" + slow--);
            Time.captureDeltaTime = slow == 0 ? 1f / 30 : 1f / 120;
            if (required.All(seen.Contains) && slow == 0)
                break;
            if (stage == 25 && seen.Contains("air") && !seen.Contains("FeatherRain"))
                hero.Teleport(origin + inward * 6f);
            if (stage == 30 && seen.Contains("LungeRecovery") && !seen.Contains("CastTell"))
                hero.Teleport(start);
            if (!crossed && (stage == 25 ? frame > 60 : seen.Contains("Returning")))
            {
                crossed = true;
                _game.Enemies.ApplyDamage(boss.Id, boss.Health.MaxHp.Value * 0.4f, State.Time, _game.Combat);
            }
            if (stage == 25 && seen.Contains("FeatherRain") && !seen.Contains("land"))
                foreach (var add in _game.Enemies.Registry.Alive.ToArray())
                    if (add.Id != boss.Id)
                        _game.Enemies.ApplyDamage(add.Id, add.Health.MaxHp.Value * 2f, State.Time, _game.Combat);
        }
        TestContext.WriteLine($"stage={stage} seen={string.Join(",", seen)}");
        Assert.That(seen, Is.SupersetOf(required));
    }

    private void Buy(int count)
    {
        _game.OpenTree();
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        foreach (var branch in tree.Branches)
            _game.Learn(branch, count);
        Assert.That(State.IsAutoCast(_wind), Is.True);
        _game.CloseTree();
        _game.OpenSkills();
        _game.SkillToggle(_wind).isOn = false;
        _game.CloseSkills();
        _game.Resume();
        Assert.That(State.ManualSlotAt(0), Is.EqualTo(_wind));
    }

    private IEnumerator Defeat()
    {
        int deaths = 0, payouts = 0;
        using var death = _game.Hub.Subscribe<PlayerDied>(_ => deaths++);
        using var reward = _game.Hub.Subscribe<ShardsAwarded>(_ => payouts++);
        _game.Combat.Health.SetExternalInvulnerable(false);
        _game.Combat.ApplyPulse(99999f, State.Time);
        yield return Results();
        Assert.That(deaths, Is.EqualTo(1));
        Assert.That(payouts, Is.EqualTo(1));
    }

    private IEnumerator Results()
    {
        var results = _game.InScene<RunEndPresenter>();
        yield return _game.Until(() => !_game.Run.IsRunning && results.IsShown, "show results");
        Assert.That(_game.Saved.IsPresent, Is.False);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult(), Is.Null);
        yield return _game.Home();
    }

    private EnemyAgent Boss(int stage)
    {
        Assert.That(_game.Catalog.Mode(State.ModeId).TryGetBossFor(stage, out var boss), Is.True);
        var body = _game.Catalog.Boss(boss).EnemySpecId;
        foreach (var agent in _game.Enemies.Registry.Alive)
            if (agent.IsAlive && agent.Spec.Id == body)
                return agent;
        return null;
    }

    private IEnumerator ClearAndCheckDisk(int next)
    {
        var writes = new List<RunSnapshot>();
        using var saved = _game.Hub.Subscribe<RunSnapshotTaken>(e => writes.Add(e.Snapshot));
        yield return _game.ShortenEncounter(() => writes.Count > 0);
        var writer = _game.Resolve<SaveWriter>();
        yield return _game.Until(() => !writer.IsWriting, "flush checkpoint before leaving");
        AssertClean();
        var expected = writes.Single();
        Assert.That(expected.StageIndex, Is.EqualTo(next));
        Assert.That(expected.TakenNodeIds, Is.EqualTo(State.TakenNodeIds));
        Assert.That(expected.ManualSkillIds, Is.EqualTo(State.ManualSkillIds));
        CheckDisk(expected);
    }

    private IEnumerator Cross(int next)
    {
        var motion = _game.InScene<ChargeMotion>();
        yield return _game.Until(() => !motion.IsActive, "finish knockback");
        _game.MoveToGate();
        yield return _game.Until(() => State.StageIndex == next, $"cross into {next}");
    }

    private void CheckArrival(RunSnapshot checkpoint)
    {
        CheckProgress(checkpoint);
        Assert.That(State.ManualSlotAt(0), Is.EqualTo(_wind));
        Assert.That(State.OwnedActiveCount, Is.EqualTo(1));
        Assert.That(State.FlowThreshold, Is.EqualTo(4));
    }

    private void CheckProgress(RunSnapshot checkpoint)
    {
        AssertClean();
        Assert.That(State.StageIndex, Is.EqualTo(checkpoint.StageIndex));
        Assert.That(State.ModeId, Is.EqualTo(checkpoint.ModeId));
        Assert.That(State.Seed, Is.EqualTo(checkpoint.Seed));
        Assert.That(State.Level, Is.EqualTo(checkpoint.Level));
        Assert.That(State.Xp, Is.EqualTo(checkpoint.Xp).Within(0.001f));
        Assert.That(State.SkillPoints, Is.EqualTo(checkpoint.PendingLevelUps));
        Assert.That(State.PlayerHp, Is.EqualTo(checkpoint.PlayerHp).Within(0.001f));
        Assert.That(State.PlayerShield, Is.EqualTo(checkpoint.PlayerShield));
        Assert.That(State.TakenNodeIds, Is.EqualTo(checkpoint.TakenNodeIds));
        Assert.That(State.ManualSkillIds, Is.EqualTo(checkpoint.ManualSkillIds));
        Assert.That(_game.Enemies.Depth, Is.EqualTo(checkpoint.StageIndex));
    }

    private void AssertEmpty()
    {
        AssertClean();
        Assert.That(State.TakenNodeIds, Is.Empty);
        Assert.That(State.OwnedActiveCount, Is.Zero);
        Assert.That(State.ManualSkillIds.All(id => id == default), Is.True);
    }

    private void AssertClean()
    {
        Assert.That(State.PathCandidates, Is.EqualTo(new[] { new ContentId("path.bladedancer") }));
        Assert.That(State.FlowPoints, Is.Zero);
        Assert.That(State.TranceRemaining, Is.Zero);
        Assert.That(State.PerfectRhythmStacks, Is.Zero);
        Assert.That(State.Orbit.Count, Is.Zero);
        Assert.That(State.HasGlideProtection, Is.False);
        Assert.That(State.WindBarrierRemaining, Is.Zero);
        Assert.That(State.PlayerGrantedShield, Is.Zero);
        Assert.That(State.InFlightCrescents.IsEmpty && State.InFlightFinales.IsEmpty, Is.True);
        Assert.That(State.IsGliding || _game.Combat.Targeter.HasFocus, Is.False);
    }

    // Sample complete Editor frames separately from the rendered captures. A missing
    // counter on this graphics backend must stay distinguishable from a measured zero.
    private IEnumerator ProfileGroup()
    {
        using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 180);
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 180);
        using var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 180);
        using var queries = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics Queries", 180);
        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 180);
        using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 180);
        using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 180);
        using var gpu = ProfilerRecorder.StartNew(ProfilerCategory.Render, "GPU Frame Time", 180);
        int peak = 0, waves = 0;
        for (int i = 0; i < 180; i++)
        {
            yield return null;
            peak = Mathf.Max(peak, _game.Enemies.Registry.AliveCount);
            waves = Mathf.Max(waves, State.InFlightCrescents.Length);
        }
        TestContext.WriteLine($"{State.ModeId} stage={State.StageIndex} enemies={peak} waves={waves} " +
            $"main(ns)={Read(main)} gc(B)={Read(gc)} memory(B)={Read(memory)} queries={Read(queries)} " +
            $"batches={Read(batches)} draws={Read(draws)} triangles={Read(triangles)} gpu={Read(gpu)}");

        static string Read(ProfilerRecorder recorder)
        {
            if (!recorder.Valid || recorder.Count == 0)
                return "unavailable";
            var values = recorder.ToArray().Select(s => s.Value).OrderBy(n => n).ToArray();
            return $"{values.Length}:{values[values.Length / 2]}/{values[values.Length * 95 / 100]}/{values.Last()}";
        }
    }

    private void Capture(string name) =>
        BondG5Tests.Capture(_game.InScene<SkillArc>(), $"D11-{State.ModeId}-{State.StageIndex}-{name}", State, true);
}
