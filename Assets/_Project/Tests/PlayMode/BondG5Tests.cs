using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.TestTools;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BondG5Tests
{
    private float _timeScale;
    private float _capture;
    private Keyboard _keyboard;
#if UNITY_EDITOR
    private InputSettings _original;
#endif

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.timeScale = 1f;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_keyboard != null && _keyboard.added)
            InputSystem.RemoveDevice(_keyboard);
        _keyboard = null;
#if UNITY_EDITOR
        if (_original != null)
        {
            var temporary = InputSystem.settings;
            InputSystem.settings = _original;
            Object.Destroy(temporary);
            _original = null;
        }
#endif
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    [UnityTest]
    public IEnumerator UnloadDuringApexTransition()
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(AxeMasterCampaignDriver.Sunscar);
        yield return game.TestStart(26);
        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        yield return game.Until(() => pets.CanUseBond, "enter combat");
        new DeepBondHandler(pets).Apply(new DeepBond(4), this);
        Assert.That(pets.TryBeginApex(game.State.Time, 10), Is.True);
        yield return game.Until(() => game.Resolve<PetViews>().Active.Single()
            .GetComponentInChildren<Animator>().name.StartsWith("BondFenrir"), "reach Fenrir");
        Assert.That(game.State.ApexRemaining, Is.GreaterThan(0f));
        // TearDown unloads the scene while the return to Dire is still pending.
    }

    [UnityTest]
    public IEnumerator CampaignControls([Values("mode.jungle", "mode.sunscar")] string place,
        [Values("base", "path.packleader", "path.axe-master", "bond")] string build)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        game.Combat.Health.SetExternalInvulnerable(true);
        var arc = game.InScene<SkillArc>();
        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        Assert.That(game.State.PathCandidates[2], Is.EqualTo(new ContentId("path.soul-bond")));
        Assert.That(game.State.PathId, Is.EqualTo(default(ContentId)));
        if (build.StartsWith("path."))
        {
            game.OpenTree();
            var path = new ContentId(build);
            game.Run.ChoosePath(path);
            Assert.That(game.State.PathId, Is.EqualTo(path));
            Assert.That(game.Catalog.TryGetTreeFor(game.State.CharacterId, out var tree), Is.True);
            foreach (var branch in tree.Branches.Concat(game.Catalog.Path(path).Skills.Select(s => s.Ranks)))
                for (int i = 1; i <= branch.TierCount; ++i)
                    game.Run.TakeNode(branch.Tier(i)[0]);
            game.CloseTree();
            game.Resume();
        }
        yield return game.Until(() => pets.CanUseBond, "enter combat");
        Assert.That(arc.GetComponentInChildren<RideControl>(), Is.Null);
        Time.captureDeltaTime = 1f / 30;
        if (build != "bond")
        {
            Capture(arc, place + "-" + build, game.State);
            yield break;
        }

        bool keyboard = place == "mode.jungle";
        if (keyboard)
        {
#if UNITY_EDITOR
            // Batch has no focused Game view. Route the synthetic keyboard there
            // for this case only, without modifying the project settings asset.
            _original = InputSystem.settings;
            var temporary = Object.Instantiate(_original);
            temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = temporary;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }
        else
            new DeepBondHandler(pets).Apply(new DeepBond(4), this);
        int swaps = 0;
        using var swapped = game.Hub.Subscribe<Swapped>(_ => ++swaps);
        var lead = game.Resolve<PetViews>().Active.Single();
        var player = game.Resolve<PlayerView>();
        var origin = player.Position;
        player.Teleport(origin + Vector3.right * 7f);
        yield return null;
        Assert.That(pets.TryBeginApex(game.State.Time, keyboard ? 8 : 10), Is.True);
        yield return null;
        arc.Refresh();
        var ride = arc.GetComponentInChildren<RideControl>();
        var hud = game.Resolve<HudPresenter>();
        var movement = hud.GetComponentInChildren<OnScreenButton>();
        var pointer = new PointerEventData(EventSystem.current) { pointerId = keyboard ? -1 : 8 };
        var other = new PointerEventData(EventSystem.current) { pointerId = 9 };
        Assert.That(ride, Is.Not.Null);
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        Assert.That(ride.GetComponent<UnityEngine.UI.Image>().depth, Is.GreaterThanOrEqualTo(0));
        var hits = new System.Collections.Generic.List<RaycastResult>();
        pointer.position = RectTransformUtility.WorldToScreenPoint(null, ride.transform.position);
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.That(hits, Is.Not.Empty, $"ride {pointer.position} screen {Screen.width} x {Screen.height}");
        Assert.That(hits.First().gameObject, Is.EqualTo(ride.gameObject));
        int slots = game.State.ManualSlotCount;
        int circles = arc.Actives.Count;
        Tap();
        game.OpenPause();
        float frozen = game.State.ApexRemaining;
        yield return null;
        Tap();
        yield return null;
        Assert.That(game.State.ApexRemaining, Is.EqualTo(frozen));
        game.Resume();
        yield return null;
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        ride.OnPointerDown(pointer);
        float until = Time.unscaledTime + .52f;
        yield return game.Until(() => Time.unscaledTime >= until, "hold gesture");
        yield return null;
        Assert.That(ride.transform.Find("Hint").gameObject.activeSelf, Is.True);
        Capture(arc, place + "-hint", game.State);
        ride.OnPointerUp(pointer);
        yield return null;
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Capture(arc, place + "-ready", game.State);
        lead.transform.position = player.Position + Vector3.left * 8f;
        Assert.That(Vector3.Distance(lead.transform.position, player.Position), Is.GreaterThan(6f));
        Tap();
        yield return null;
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.Calling));
        Capture(arc, place + "-calling", game.State);
        Tap();
        yield return null;
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Tap();
        for (int i = 0; i < 90 && game.State.RidePhase != RidePhase.Mounted; i++)
        {
            if (i < 60)
                Capture(arc, $"{place}-seq{i:D2}", game.State, true);
            yield return null;
        }
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.Mounted), "seat after second call");
        Capture(arc, place + "-mounted", game.State);
        var stick = hud.GetComponentInChildren<FloatingStick>();
        other.position = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position);
        stick.OnPointerDown(other);
        other.position += Vector2.up * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnDrag(other);
        yield return null;
        Press();
        yield return game.Until(() => game.State.IsRideDashing, "mounted movement from Space or screen");
        Capture(arc, place + "-dash", game.State);
        Tap();
        yield return null;
        stick.OnPointerUp(other);
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(game.State.IsRideDashing, Is.False);
        Assert.That(game.State.MovementSkillCooldownFraction, Is.Zero);
        yield return null;
        Assert.That(swaps, Is.Zero);
        Release();
        yield return null;
        Press();
        yield return game.Until(() => swaps == 1, "fresh press issues Wild Swap");
        Release();
        yield return null;
        Assert.That(game.State.MovementSkillCooldownFraction, Is.GreaterThan(0f));
        Assert.That(game.State.ManualSlotCount, Is.EqualTo(slots));
        Assert.That(arc.Actives.Count, Is.EqualTo(circles));
        Capture(arc, place + "-swap", game.State);
        yield return game.Until(() => game.State.ApexRemaining <= 0, "Apex expires", 30f);
        yield return null;
        Assert.That(ride.gameObject.activeSelf, Is.False);

        void Tap()
        {
            ride.OnPointerDown(pointer);
            ride.OnPointerUp(pointer);
        }

        void Press()
        {
            if (keyboard)
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            else
                movement.OnPointerDown(pointer);
        }

        void Release()
        {
            if (keyboard)
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            else
                movement.OnPointerUp(pointer);
        }
    }

    internal static void Capture(SkillArc arc, string name, RunState state, bool sequence = false, System.Action beforeRender = null) =>
        CapturePanel(arc, name, state, sequence, beforeRender);

    internal static void CapturePanel(Component panel, string name, RunState state, bool sequence, System.Action beforeRender = null, int widthOverride = 0)
    {
        string path = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        if (string.IsNullOrEmpty(path))
            return;

        Directory.CreateDirectory(path);
        var camera = Camera.main;
        var arc = panel as SkillArc;
        var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
        var mode = canvas.renderMode;
        var world = canvas.worldCamera;
        float plane = canvas.planeDistance;
        var old = camera.targetTexture;
        var active = RenderTexture.active;
        foreach (int height in sequence ? new[] { 720 } : new[] { 720, 1080 })
        {
            int width = widthOverride > 0 ? widthOverride : height * 16 / 9;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 1;
                Canvas.ForceUpdateCanvases();
                arc?.Refresh();
                beforeRender?.Invoke();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(Path.Combine(path, $"{name}-{height}.jpg"), shot.EncodeToJPG(96));
                if (state != null)
                    File.AppendAllText(Path.Combine(path, "frames.csv"),
                        $"{name},{height},{Time.frameCount},{state.Time},{state.RidePhase},{state.ApexRemaining},{state.MovementSkillCooldownFraction}\n");
            }
            finally
            {
                camera.targetTexture = old;
                canvas.planeDistance = plane;
                canvas.worldCamera = world;
                canvas.renderMode = mode;
                Canvas.ForceUpdateCanvases();
                arc?.Refresh();
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(shot);
            }
        }
    }
}
