using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Tests.PlayMode.Support;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter)), PostBuildCleanup(typeof(SaveShelter))]
public sealed partial class ArenaMenuTests
{
    private static readonly string[] Heroes = { "ranger", "beastmaster", "dervish" };
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Beast = new("character.beastmaster");
    private readonly AxeMasterCampaignDriver _ui = new();
    private float _capture;
    private static IObjectResolver Scope => LifetimeScope.Find<RunScope>().Container;
    private static ArenaSaveWriter Writer => Root().Resolve<ArenaSaveWriter>();
    private static ArenaSnapshot Saved => Root().Resolve<SavedArena>().Value;
    private static ProfileStore Profiles => Root().Resolve<ProfileStore>();
    private PausePresenter Pause => _ui.InScene<PausePresenter>();
    private static RunState State => Scope.Resolve<RunSession>().State;
    private static string Live(string name) => Path.Combine(Application.persistentDataPath, name);
    private static Button Control(string name) => GameObject.Find(name).GetComponent<Button>();

    private static void VerifyHit(Button target)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)target.transform;
        var centre = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = centre }, hits);
        Assert.IsNotEmpty(hits, target.name);
        Assert.AreSame(target, hits[0].gameObject.GetComponentInParent<Button>(),
            $"{target.name} at {centre} hit {hits[0].gameObject.name}");
    }
    private static void Press(object screen, string field) => Tap(Field<Button>(screen, field));
    private static void Shot(Component control, string name) => BondG5Tests.CapturePanel(control, name, null, true);
    private static void MenuShot(string name) => Shot(Field<Button>(Menu(), "_descend"), name);
    private void PauseShot(string name) => Shot(Field<Button>(Pause, "_icon"), name);
    private void HudShot(string name) => Shot(_ui.InScene<SkillArc>(), name);

    [SetUp]
    public void Remember() => _capture = Time.captureDeltaTime;

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.captureDeltaTime = _capture;
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        yield return RestoreMenu(1);
        File.Delete(Live("arena.json"));
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore Boot");
    }

    private static IEnumerator Setup(ContentId hero, bool pseudo = false)
    {
        var profile = PlayerProfile.Default.WithUnlocked(Heroes.Select(id => new ContentId("character." + id)).ToArray())
            .WithSelection(hero, ArenaAccess.Jungle).WithLocale(pseudo ? "qps-ploc" : "")
            .WithArena(new ArenaProgress(Guid.NewGuid(), true, new[] { new ArenaBest(Beast, pseudo ? int.MaxValue : 23),
                new ArenaBest(Ranger, pseudo ? int.MaxValue : 23) }));
        yield return LoadBoot(profile);
        Root().Resolve<Soulvail.Core.Ports.ISaveStore>().SaveProfile(profile).GetAwaiter().GetResult();
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "public Menu");
    }

    private IEnumerator Launch()
    {
        var start = Control("ArenaAction");
        Tap(start);
        start.onClick.Invoke();
        yield return _ui.Until(RunReady, "Arena through Places");
        _ui.AttachToRun(Scope.Resolve<RunSession>());
        yield return WaitFor(() => !Scope.Resolve<RunPause>().IsPaused, "admit opening");
        Assert.AreEqual(Saved.Stamp, State.ArenaAttempt);
        Assert.AreEqual((Saved.HeroId, Saved.Seed, Saved.Totals.Reached), (State.CharacterId, State.Seed, State.ArenaWave));
    }

    private IEnumerator SaveHome()
    {
        var before = Saved;
        int wallet = Profiles.Current.Shards;
        Press(Pause, "_quit");
        // New graphics need a rendered frame before the raycaster can see their depth.
        yield return null;
        PauseShot("save-" + before.Phase);
        var confirm = Control("ConfirmExit");
        VerifyHit(confirm);
        VerifyHit(Control("CancelExit"));
        Tap(confirm);
        confirm.onClick.Invoke();
        yield return WaitFor(MenuReady, "Save and Home");
        Assert.AreEqual(wallet, Profiles.Current.Shards);
        Assert.IsTrue(before.Matches(Saved));
        Assert.IsTrue(before.Matches(Root().Resolve<Soulvail.Core.Ports.ISaveStore>().LoadArena().Result.Value));
    }

    private IEnumerator End(string tag)
    {
        long amount = State.ArenaTotals.BaseDue;
        int wallet = Profiles.Current.Shards;
        var id = Saved.Stamp;
        Assert.That(Field<TMP_Text>(Pause, "_question").text, Does.Contain(amount.ToString()));
        yield return null;
        PauseShot(tag + "-confirm");
        var confirm = Control("ConfirmExit");
        VerifyHit(confirm);
        VerifyHit(Control("CancelExit"));
        Tap(confirm);
        confirm.onClick.Invoke();
        yield return WaitFor(() => _ui.InScene<RunEndPresenter>().IsShown, "paid Home screen");
        var result = _ui.InScene<RunEndPresenter>();
        Assert.AreEqual(ArenaState.Paid, Writer.State);
        Assert.AreEqual(ArenaOutcome.Finish, Saved.Outcome);
        Assert.AreEqual(amount, Saved.Totals.BaseDue);
        Assert.AreEqual(wallet + amount, Profiles.Current.Shards);
        Assert.AreEqual(id.AttemptId, Profiles.Current.Arena.Receipt.Value.AttemptId);
        Assert.IsFalse(Scope.Resolve<RunTicker>().FinishArena(true));
        Shot(Field<Button>(result, "_return"), tag + "-paid");
        Press(result, "_return");
        yield return WaitFor(MenuReady, "paid Home");
        Assert.AreEqual(ArenaState.Retired, Writer.State);
        Assert.AreEqual(wallet + amount, Profiles.Current.Shards);
    }

    [UnityTest]
    public IEnumerator Locked()
    {
        yield return LoadBoot(PlayerProfile.Default);
        Tap(Control("OpenArena"));
        MenuShot("locked");
        var button = Control("ArenaAction");
        Assert.IsFalse(button.IsInteractable());
        button.onClick.Invoke();
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.IsFalse(File.Exists(Live("arena.json")));
    }

    [UnityTest]
    public IEnumerator PublicLoop([ValueSource(nameof(Heroes))] string hero)
    {
        var id = new ContentId("character." + hero);
        yield return Setup(id);
        yield return null;
        yield return null;
        MenuShot(hero + "-play");
        Tap(Control("OpenArena"));
        yield return null;
        MenuShot(hero + "-entry");
        VerifyHit(Control("ArenaHero"));
        VerifyHit(Control("ArenaAction"));
        Assert.AreEqual(0, Profiles.Current.Shards);
        Assert.That(GameObject.Find("Overall").GetComponent<TMP_Text>().text, Does.Contain("23"));
        Assert.That(GameObject.Find("Personal").GetComponent<TMP_Text>().text,
            Does.Contain(hero == "dervish" ? "None yet" : "23"));
        yield return Launch();
        Assert.AreEqual((id, 1, 1, 0), (State.CharacterId, State.ArenaWave, State.Level, Profiles.Current.Shards));
        yield return WaitFor(() => State.ArenaWarnings > 0, "live warning");
        HudShot(hero + "-start");
        var first = Saved;
        var stick = _ui.InScene<FloatingStick>();
        var finger = new PointerEventData(EventSystem.current) { pointerId = 24, position = new Vector2(220, 100) };
        stick.OnPointerDown(finger);
        finger.position += Vector2.right * 90;
        stick.OnDrag(finger);
        Assert.AreNotEqual(Vector2.zero, Field<Vector2>(stick, "_reported"));
        _ui.OpenPause();
        stick.OnDrag(finger);
        Assert.AreEqual(Vector2.zero, Field<Vector2>(stick, "_reported"));
        yield return null;
        VerifyHit(Field<Button>(Pause, "_quit"));
        VerifyHit(Control("Finish"));
        PauseShot(hero + "-pause");
        float now = State.Time;
        Press(Pause, "_skills");
        yield return null;
        var skills = _ui.InScene<SkillsPresenter>();
        Shot(Field<Button>(skills, "_close"), hero + "-skills");
        Press(skills, "_close");
        Assert.AreEqual(PauseReason.Menu, Scope.Resolve<RunPause>().Holder);
        Press(Pause, "_viewTree");
        yield return null;
        var tree = _ui.InScene<TreeViewPresenter>();
        Shot(Field<Button>(tree, "_close"), hero + "-tree");
        var scope = _ui.InScene<RunScope>();
        scope.SendMessage("OnApplicationPause", true);
        Press(tree, "_close");
        scope.SendMessage("OnApplicationPause", false);
        yield return null;
        Assert.AreEqual(PauseReason.Menu, Scope.Resolve<RunPause>().Holder);
        Tap(Control("Finish"));
        scope.SendMessage("OnApplicationFocus", false);
        scope.SendMessage("OnApplicationPause", true);
        yield return null;
        scope.SendMessage("OnApplicationPause", false);
        scope.SendMessage("OnApplicationFocus", true);
        yield return null;
        Tap(Control("CancelExit"));
        Assert.IsTrue(Pause.IsOpen);
        Assert.AreEqual(now, State.Time);
        PauseShot("cancel");
        yield return SaveHome();
        yield return null;
        yield return null;
        MenuShot("saved-play");
        Tap(Control("OpenArena"));
        Tap(Control("ArenaHero"));
        var other = id == Ranger ? Beast : Ranger;
        var choose = InspectHero(Menu(), other);
        yield return null;
        MenuShot(hero + "-choose");
        Tap(choose);
        Assert.AreEqual(other, Menu().SelectedCharacter);
        MenuShot(hero + "-mismatch");
        yield return Launch();
        Assert.IsTrue(first.Matches(Saved));
        Assert.AreEqual(id, State.CharacterId);
        Assert.AreEqual(first.Build.Level, State.Level);
        Assert.AreEqual(first.Build.Taken, State.TakenNodeIds);
        yield return WaitFor(() => _ui.Enemies.Registry.AliveCount > 0, "replayed enemies");
        HudShot(hero + "-resume");
        _ui.OpenPause();
        Tap(Control("Finish"));
        yield return End(hero);
        Tap(Control("OpenArena"));
        yield return Launch();
        Assert.AreNotEqual(first.Stamp.AttemptId, Saved.Stamp.AttemptId);
        Assert.AreEqual(other, State.CharacterId);
        _ui.OpenPause();
        Tap(Control("Finish"));
        yield return End(hero + "-repeat");
    }

    [UnityTest]
    public IEnumerator BothSlotsAndStorageFaults()
    {
        yield return Setup(Beast);
        Press(Menu(), "_descend");
        yield return _ui.Until(RunReady, "Campaign from Play");
        int seed = State.Seed;
        _ui.OpenPause();
        Press(Pause, "_quit");
        yield return WaitFor(MenuReady, "Campaign Quit");
        byte[] campaign = File.ReadAllBytes(Live("run.json"));
        Tap(Control("OpenArena"));
        Tap(Control("ArenaHero"));
        Tap(InspectHero(Menu(), Ranger));
        yield return Launch();
        _ui.OpenPause();
        Press(Pause, "_quit");
        using (File.Open(Live("arena.json"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Tap(Control("ConfirmExit"));
            yield return null;
            Assert.IsTrue(Pause.IsOpen);
            Assert.AreEqual(ArenaState.Active, Writer.State);
            PauseShot("home-error");
        }
        Tap(Control("ConfirmExit"));
        yield return WaitFor(MenuReady, "verified retry");
        var opening = Saved;
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restart both slots");
        yield return null;
        yield return null;
        MenuShot("both-play");
        Tap(Control("OpenArena"));
        MenuShot("both");
        CollectionAssert.AreEqual(campaign, File.ReadAllBytes(Live("run.json")));
        Tap(Control("CampaignContinue"));
        yield return _ui.Until(RunReady, "independent Continue");
        Assert.AreEqual((Beast, seed, ArenaAccess.Jungle), (State.CharacterId, State.Seed, State.ModeId));
        _ui.OpenPause();
        Press(Pause, "_quit");
        yield return WaitFor(MenuReady, "Campaign preserved");
        // Campaign can refresh its own checkpoint upon arrival. Compare inactive bytes per interval.
        campaign = File.ReadAllBytes(Live("run.json"));
        Assert.IsTrue(opening.Matches(Saved));
        Tap(Control("OpenArena"));
        yield return Launch();
        _ui.OpenPause();
        Tap(Control("Finish"));
        using (File.Open(Live("arena.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Tap(Control("ConfirmExit"));
            yield return WaitFor(() => Writer.RequiresRetry, "failed terminal");
            Assert.IsFalse(Scope.Resolve<RunSession>().IsRunning);
            Assert.IsFalse(_ui.InScene<RunEndPresenter>().IsShown);
            Assert.AreEqual(0, Profiles.Current.Arena.SettledSequence);
            Shot(Control("Retry save"), "terminal-error");
        }
        Tap(Control("Retry save"));
        yield return WaitFor(() => _ui.InScene<RunEndPresenter>().IsShown, "terminal retry");
        Assert.AreEqual(1, Profiles.Current.Arena.SettledSequence);
        Press(_ui.InScene<RunEndPresenter>(), "_return");
        yield return WaitFor(MenuReady, "Home");
        yield return null;
        yield return null;
        MenuShot("after-finish");
        CollectionAssert.AreEqual(campaign, File.ReadAllBytes(Live("run.json")));
        Press(Menu(), "_continue");
        yield return _ui.Until(RunReady, "Continue after settlement");
        Assert.AreEqual((Beast, seed), (State.CharacterId, State.Seed));
        HudShot("campaign");
    }

    private IEnumerator ClearToRest(int wave)
    {
        float start = State.Time;
        while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time < start + 80)
        {
            Assert.AreEqual(wave, State.ArenaWave);
            _ui.Combat.Health.Heal(100);
            // Let the damage resolver distinguish frontal shields from phase immunity.
            // A stationary driver facing a Bulwark can otherwise wait forever.
            foreach (var actor in _ui.Enemies.Registry.Alive.ToArray())
                if (actor.IsAlive)
                    _ui.Enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, _ui.Combat);
            yield return null;
        }
        yield return WaitFor(() => Writer.State == ArenaState.Active && !Writer.Busy && Saved.Phase == ArenaPhase.Rest,
            "rest checkpoint " + wave);
        Assert.AreEqual(wave, Saved.Totals.Reached);
        Assert.AreEqual(wave + 1, State.ArenaPreviewWave);
    }

    private void CaptureShortcut(int wave)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
            return;
        // Pause and the countdown live on separate overlay canvases.
        var overlay = Control("BossFinish").GetComponentInParent<Canvas>().rootCanvas;
        var mode = overlay.renderMode;
        var camera = overlay.worldCamera;
        float plane = overlay.planeDistance;
        try
        {
            BondG5Tests.CapturePanel(_ui.InScene<SkillArc>(), "shortcut-" + wave, State, true, () =>
            {
                overlay.renderMode = RenderMode.ScreenSpaceCamera;
                overlay.worldCamera = Camera.main;
                overlay.planeDistance = Camera.main.nearClipPlane + .9f;
            });
        }
        finally
        {
            overlay.planeDistance = plane;
            overlay.worldCamera = camera;
            overlay.renderMode = mode;
        }
    }

    private IEnumerator NextWave(int wave)
    {
        yield return WaitFor(() => State.ArenaWave == wave && !Writer.Busy && State.ArenaPhase == ArenaRunPhase.Combat,
            "admission " + wave);
        yield return null;
        Assert.IsFalse(Field<Button>(Pause, "_shortcut").gameObject.activeSelf);
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator RestAndDoubleBoss()
    {
        yield return Setup(Ranger);
        // Fixed draw for the two solos and pair. All entries use the real Resume button.
        Assert.IsTrue(Writer.Prepare(Ranger, 4, Guid.NewGuid()).Result);
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .2f;
        var objectives = new System.Collections.Generic.HashSet<ArenaObjective>();
        for (int wave = 1; wave < 20; wave++)
        {
            objectives.Add(State.ArenaObjective);
            yield return ObserveWave(wave);
            if (wave % 5 == 0)
            {
                yield return WaitFor(() => State.ArenaReleased > 0, "solo arrival");
                _ui.OpenPause();
                Tap(Control("Finish"));
                PauseShot("solo-" + wave);
                Tap(Control("CancelExit"));
                _ui.Resume();
            }
            var before = State.ArenaTotals;
            yield return ClearToRest(wave);
            Assert.AreEqual(wave, Saved.Totals.Cleared);
            Assert.Greater(Saved.Totals.BaseDue, before.BaseDue);
            Assert.Zero(_ui.Enemies.Registry.AliveCount);
            if (wave == 1 || wave == 5)
            {
                HudShot("rest-hud-" + wave);
                _ui.OpenPause();
                yield return SaveHome();
                Tap(Control("OpenArena"));
                MenuShot("rest-" + wave);
                float hp = Saved.Build.Hp;
                yield return Launch();
                Assert.AreEqual(hp, State.PlayerHp);
                Assert.AreEqual(wave, State.ArenaWave);
            }
            if (wave % 5 == 0)
            {
                Assert.AreEqual(6, Saved.RestSeconds);
                yield return WaitFor(() => Field<Button>(Pause, "_shortcut").gameObject.activeSelf, "boss shortcut");
                var shortcut = Control("BossFinish");
                CaptureShortcut(wave);
                if (wave == 10)
                {
                    yield return WaitFor(() => State.ArenaRestRemaining <= .11f, "last frame");
                    float remaining = State.ArenaRestRemaining;
                    Tap(shortcut);
                    yield return null;
                    Assert.AreEqual(remaining, State.ArenaRestRemaining);
                    PauseShot("last-frame");
                    Tap(Control("CancelExit"));
                    Assert.IsFalse(Pause.IsOpen);
                }
                yield return NextWave(wave + 1);
                shortcut.onClick.Invoke();
                Assert.IsFalse(Pause.IsOpen);
            }
            else
            {
                Assert.IsFalse(Field<Button>(Pause, "_shortcut").gameObject.activeSelf);
                yield return NextWave(wave + 1);
            }
        }
        Assert.AreEqual(ArenaObjective.DoubleBoss, State.ArenaObjective);
        objectives.Add(State.ArenaObjective);
        CollectionAssert.AreEquivalent(Enum.GetValues(typeof(ArenaObjective)), objectives);
        _ui.OpenPause();
        yield return SaveHome();
        Tap(Control("OpenArena"));
        yield return Launch();
        yield return ObserveWave(20);
        yield return WaitFor(() => State.ArenaReleased == 2, "both bosses");
        _ui.OpenPause();
        Tap(Control("Finish"));
        PauseShot("double");
        Tap(Control("CancelExit"));
        _ui.Resume();
        _ui.Enemies.ApplyGuardPiercingDamage(State.ArenaEnemyId(1), 10000, State.Time, _ui.Combat);
        _ui.OpenPause();
        yield return WaitFor(() => !Writer.Busy && Saved.Totals.WaveBossCredits == 1, "one journal credit");
        Assert.AreEqual(261, Saved.Totals.BaseDue);
        _ui.Resume();
        yield return null;
        yield return null;
        HudShot("one-boss");
        _ui.OpenPause();
        yield return SaveHome();
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "first kill journal");
        Tap(Control("OpenArena"));
        MenuShot("pair-save");
        yield return Launch();
        Assert.AreEqual(261, State.ArenaTotals.BaseDue);
        yield return Finish();
        CheckResult("pair-paid", 0);
        Assert.AreEqual((19, 4, 261), (Saved.Totals.Cleared, Saved.Totals.Bosses, Profiles.Current.Shards));
        yield return ReturnHome();
    }

    [UnityTest]
    public IEnumerator FreshBossFinish()
    {
        yield return Setup(Beast);
        Tap(Control("OpenArena"));
        yield return Launch();
        Time.captureDeltaTime = .1f;
        for (int wave = 1; wave <= 5; wave++)
        {
            yield return ClearToRest(wave);
            if (wave < 5)
                yield return NextWave(wave + 1);
        }
        yield return WaitFor(() => Field<Button>(Pause, "_shortcut").gameObject.activeSelf, "optional Finish");
        Assert.AreEqual(50, State.ArenaTotals.BaseDue);
        Tap(Control("BossFinish"));
        yield return End("boss");
        Assert.AreEqual(50, Profiles.Current.Shards);
    }

    private sealed class FailedScene : SceneLoader
    {
        public override System.Threading.Tasks.Task LoadAsync(string sceneName) =>
            System.Threading.Tasks.Task.FromException(new IOException("simulated scene failure"));
    }

    [UnityTest]
    public IEnumerator FailedLoadAndInterruptedPayment()
    {
        yield return Setup(Ranger);
        Tap(Control("OpenArena"));
        var loader = typeof(MenuPresenter).GetField("_loader",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        loader.SetValue(Menu(), new FailedScene());
        Tap(Control("ArenaAction"));
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.AreEqual(ArenaState.Active, Writer.State);
        var attempt = Saved;
        MenuShot("failed-launch");
        loader.SetValue(Menu(), Root().Resolve<SceneLoader>());
        yield return Launch();
        Assert.IsTrue(attempt.Matches(Saved));
        _ui.Combat.ApplyDamage(State.PlayerMaxHp * 2, State.Time);
        Assert.IsFalse(Scope.Resolve<RunTicker>().FinishArena(true));
        yield return WaitFor(() => _ui.InScene<RunEndPresenter>().IsShown, "defeat");
        Assert.AreEqual(ArenaOutcome.Death, Saved.Outcome);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "paid recovery");
        Tap(Control("OpenArena"));
        MenuShot("recovered");
        Assert.AreEqual(ArenaState.Paid, Writer.State);
        Tap(Control("ArenaAction"));
        yield return null;
        var panel = _ui.InScene<RunEndPresenter>();
        Assert.IsTrue(panel.IsShown);
        Shot(Field<Button>(panel, "_return"), "recovered-defeat");
        yield return ReturnHome();
        Assert.AreEqual(ArenaState.Retired, Writer.State);
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Assert.AreEqual(1, Profiles.Current.Arena.SettledSequence);
    }

    [UnityTest]
    public IEnumerator InvalidSlotBlocksOnlyArena()
    {
        yield return Setup(Ranger);
        File.WriteAllText(Live("arena.json"), "{bad");
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "Campaign despite bad Arena");
        Tap(Control("OpenArena"));
        MenuShot("recovery");
        Assert.IsFalse(Control("ArenaAction").IsInteractable());
        Control("ArenaAction").onClick.Invoke();
        Assert.IsFalse(Root().Resolve<PendingRun>().IsSet);
        Tap(Field<Button[]>(_ui.InScene<TabBar>(), "_tabs")[(int)Tab.Play]);
        Press(Menu(), "_descend");
        yield return _ui.Until(RunReady, "Campaign still playable");
        Assert.AreEqual("{bad", File.ReadAllText(Live("arena.json")));
    }

    [UnityTest]
    public IEnumerator PseudoLandscape()
    {
        yield return Setup(Beast, true);
        yield return null;
        yield return null;
        var home = Field<Button>(Menu(), "_descend");
        var safe = (RectTransform)Menu().transform.Find("Safe");
        Landscape(home, safe, "play", () => Menu().Layout(1, false));
        Tap(Control("OpenArena"));
        Assert.That(Control("ArenaAction").GetComponentInChildren<TMP_Text>().text, Does.StartWith("["));
        Landscape(home, safe, "places");
        yield return Launch();
        _ui.OpenPause();
        var quit = Field<Button>(Pause, "_quit");
        safe = (RectTransform)Pause.GetComponentInChildren<SafeAreaFitter>(true).transform;
        void FitPhone() => Pause.UsePixelsPerDp(safe.rect.height / 340f);
        Landscape(quit, safe, "pause", FitPhone);
        Tap(Control("Finish"));
        Landscape(quit, safe, "finish", FitPhone);
        Tap(Control("CancelExit"));
        Press(Pause, "_quit");
        Landscape(quit, safe, "save", FitPhone);
        // Return the live overlay to its screen density before testing the actual pointer target.
        Pause.UsePixelsPerDp(0);
        yield return null;
        Tap(Control("CancelExit"));
        Tap(Control("Finish"));
        yield return End("pseudo");
    }

    // Mirror an asymmetric cutout between the two landscape directions. Use the same
    // safe parent and scale-with-screen convention as the production canvases.
    private static void Landscape(Button source, RectTransform safe, string name, Action layout = null)
    {
        var canvas = source.GetComponentInParent<Canvas>(true).rootCanvas;
        var scale = canvas.scaleFactor;
        var min = safe.anchorMin;
        var max = safe.anchorMax;
        try
        {
            foreach (int width in new[] { 960, 1600 })
            {
                bool left = width == 960;
                string tag = "pseudo-" + name + (left ? "-left" : "-right");
                void Check(float factor)
                {
                    var reference = canvas.GetComponent<CanvasScaler>().referenceResolution;
                    canvas.scaleFactor = factor * Mathf.Sqrt(width * 720f / (reference.x * reference.y));
                    safe.anchorMin = new Vector2(left ? .05f : 0, .025f);
                    safe.anchorMax = new Vector2(left ? 1 : .95f, .975f);
                    Canvas.ForceUpdateCanvases();
                    layout?.Invoke();
                    Canvas.ForceUpdateCanvases();
                    foreach (var label in canvas.GetComponentsInChildren<TMP_Text>())
                    {
                        if (label.GetComponentInParent<Button>() == null && label.name != "ExitMessage" &&
                            label.name != "Personal" && label.name != "Overall" && label.name != "Status")
                            continue;
                        label.ForceMeshUpdate();
                        Assert.IsFalse(label.isTextOverflowing, tag + " " + label.text);
                    }
                }
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
                {
                    // Simulate the same reference-unit rectangle in a test runner of any resolution.
                    canvas.scaleFactor = scale;
                    Canvas.ForceUpdateCanvases();
                    var size = ((RectTransform)safe.parent).rect.size * scale;
                    float factor = Mathf.Min(size.x / width, size.y / 720f);
                    Check(factor);
                }
                else
                    BondG5Tests.CapturePanel(source, tag, null, true, () => Check(1), width);
            }
        }
        finally
        {
            canvas.scaleFactor = scale;
            safe.anchorMin = min;
            safe.anchorMax = max;
            Canvas.ForceUpdateCanvases();
            layout?.Invoke();
            Canvas.ForceUpdateCanvases();
        }
    }

    [UnityTest]
    public IEnumerator UnsupportedAndUnownedHeroesCannotStart()
    {
        var other = new ContentId("character.oathbound");
        var profile = PlayerProfile.Default.WithUnlocked(new[] { other })
            .WithSelection(other, ArenaAccess.Jungle).WithArena(new ArenaProgress(Guid.NewGuid(), true, Array.Empty<ArenaBest>()));
        yield return LoadBoot(profile);
        Tap(Control("OpenArena"));
        Assert.AreEqual(other, Menu().SelectedCharacter);
        MenuShot("unsupported");
        Assert.IsFalse(Control("ArenaAction").IsInteractable());
        Tap(Control("ArenaHero"));
        var choose = InspectHero(Menu(), Beast);
        Assert.IsFalse(choose.IsInteractable());
        Assert.AreEqual(other, Menu().SelectedCharacter);
    }
}
