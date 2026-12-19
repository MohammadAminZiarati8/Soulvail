using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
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
public sealed class SoulBondCampaignTests
{
    private const int Seed = 290001;
    private readonly ContentId _bond = new("path.soul-bond");
    private readonly ContentId _apex = new("skill.soul-bond.apex-form");
    private AxeMasterCampaignDriver _game;
    private Keyboard _keyboard;
#if UNITY_EDITOR
    private InputSettings _inputSettings;
#endif
    private float _timeScale;
    private float _capture;
    private RunState State => _game.State;
    private PetSystem Pets => _game.Read<RunState, PetSystem>(State, "Pets", true);
    private PetAgent Lead => Pets.Pets[0];
    private SkillArc Arc => _game.InScene<SkillArc>();

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.timeScale = 1f;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
        _game = new AxeMasterCampaignDriver();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_keyboard != null && _keyboard.added)
            InputSystem.RemoveDevice(_keyboard);
        _keyboard = null;
#if UNITY_EDITOR
        if (_inputSettings != null)
        {
            var temporary = InputSystem.settings;
            InputSystem.settings = _inputSettings;
            Object.Destroy(temporary);
            _inputSettings = null;
        }
#endif
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    [UnityTest]
    public IEnumerator BuildFocusAndContinue(
        [Values("mode.jungle", "mode.sunscar")] string place,
        [Values("base", "path.packleader", "path.axe-master", "path.soul-bond")] string build)
    {
        yield return Begin(place, 25);
        _game.OpenTree();
        if (build != "base")
        {
            ContentId pathId = new(build);
            Choose(pathId);
            var path = _game.Catalog.Path(pathId);
            foreach (var row in path.Skills)
                _game.Learn(row.Ranks, row.Ranks.TierCount);
            Assert.That(State.TakenNodeCount, Is.EqualTo(20));
            Assert.That(State.TakenNodeIds, Is.Unique);
        }
        Assert.That(_game.Catalog.TryGetTreeFor(State.CharacterId, out var basic), Is.True);
        foreach (var branch in basic.Branches)
            _game.Learn(branch, branch.TierCount);
        var ranks = State.TakenNodeIds.ToArray();
        Assert.That(ranks, Has.Length.EqualTo(build == "base" ? 9 : 29));
        ContentId pathBefore = State.PathId;
        _game.CloseTree();
        _game.Resume();
        yield return _game.Until(() => Pets.CanUseBond, "enter combat");
        Assert.That(Arc.GetComponentInChildren<RideControl>(), Is.Null);
        BondG5Tests.Capture(Arc, place + "-" + build, State);

        yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "spawn focus target");
        var target = _game.Enemies.Registry.Alive[0];
        _game.MoveNear(target);
        _game.Run.FocusTarget(target.Position);
        yield return _game.Until(() => _game.Combat.Targeter.FocusedTargetId == target.Id, "focus enemy");
        _game.OpenPause();
        float pausedAt = State.Time;
        yield return null;
        Assert.That(State.Time, Is.EqualTo(pausedAt));
        Assert.That(_game.Combat.Targeter.FocusedTargetId, Is.EqualTo(target.Id));
        _game.Resume();
        _game.Run.ClearFocus();
        yield return _game.Until(() => !_game.Combat.Targeter.HasFocus, "clear focus");

        bool saved = false;
        using var checkpoint = _game.Hub.Subscribe<RunSnapshotTaken>(evt => saved = evt.Snapshot.StageIndex == 26);
        yield return _game.ShortenEncounter(() => saved);
        var writer = _game.Resolve<SaveWriter>();
        yield return _game.Until(() => !writer.IsWriting, "write stage-26 checkpoint");
        var disk = _game.Disk.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(disk.Seed, Is.EqualTo(Seed));
        Assert.That(disk.StageIndex, Is.EqualTo(26));
        Assert.That(disk.TakenNodeIds, Is.EqualTo(ranks));
        yield return _game.QuitAndContinue(26);
        Assert.That(State.ModeId.Value, Is.EqualTo(place));
        Assert.That(State.Seed, Is.EqualTo(Seed));
        Assert.That(State.PathId, Is.EqualTo(pathBefore));
        Assert.That(State.TakenNodeIds, Is.EqualTo(ranks));
        Assert.That(State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(State.ApexRemaining, Is.Zero);
        Assert.That(_game.Combat.Targeter.HasFocus, Is.False);
        Assert.That(_game.Profile.Current.Shards, Is.Zero);
    }

    [UnityTest]
    public IEnumerator MountedDamageAndInterruption(
        [Values("mode.jungle", "mode.sunscar")] string place,
        [Values("Space", "HUD")] string input,
        [Values(false, true)] bool dire)
    {
        if (input == "Space")
            AddKeyboard();
        yield return Begin(place, 26);
        _game.OpenTree();
        Choose(_bond);
        var path = _game.Catalog.Path(_bond);
        if (dire)
        {
            var deep = path.Skills.Single(row => row.Ranks.Tier(1)[0].Value == "skill.soul-bond.deep-bond");
            _game.Learn(deep.Ranks, 4);
        }
        var apex = path.Skills.Single(row => row.Ranks.Tier(1)[0] == _apex);
        _game.Learn(apex.Ranks, dire ? 3 : 1);
        _game.Run.SetAutoCast(_apex, false);
        _game.CloseTree();
        _game.Resume();
        yield return _game.Until(() => Pets.CanUseBond, "enter combat");
        Assert.That(State.ReadPetPose(Lead.Id).Bond.FormId.Value, Is.EqualTo(dire ? "hound.dire" : "hound.wild"));

        var player = _game.Resolve<PlayerView>();
        var leadView = _game.Resolve<PetViews>().Active.Single();
        var phases = new List<RidePhase>();
        int swaps = 0;
        int throws = 0;
        int heroHits = 0;
        float petDamage = 0f;
        using var rideChanges = _game.Hub.Subscribe<RideChanged>(evt => phases.Add(evt.Phase));
        using var swapped = _game.Hub.Subscribe<Swapped>(_ => swaps++);
        using var axes = _game.Hub.Subscribe<AxeThrown>(_ => throws++);
        using var heroHurt = _game.Hub.Subscribe<PlayerDamaged>(_ => heroHits++);
        using var petHurt = _game.Hub.Subscribe<PetHurt>(evt => petDamage += evt.Amount);

        _game.ArcPress(_apex, hold: false);
        yield return _game.Until(() => State.ApexRemaining > 0f, "cast Apex");
        float apexRemaining = State.ApexRemaining;
        Assert.That(apexRemaining, Is.InRange((dire ? 10f : 8f) - .1f, dire ? 10f : 8f));
        var ride = Arc.GetComponentInChildren<RideControl>();
        Assert.That(ride, Is.Not.Null);
        var pointer = new PointerEventData(EventSystem.current) { pointerId = 8 };
        Vector3 outside = player.Position + Vector3.left * 7f;
        leadView.transform.position = outside;
        Assert.That(Vector3.Distance(leadView.transform.position, player.Position), Is.GreaterThan(6f));
        ride.OnPointerDown(pointer);
        ride.OnPointerUp(pointer);
        yield return null;
        Assert.That(State.RidePhase, Is.EqualTo(RidePhase.Calling));
        float calledAt = State.Time;
        yield return _game.Until(() => State.RidePhase == RidePhase.Mounted, "Fenrir arrives and seats rider");
        Assert.That(State.ApexRemaining, Is.LessThan(apexRemaining));
        Assert.That(State.ReadPetPose(Lead.Id).Bond.FormId.Value, Is.EqualTo("hound.fenrir"));
        TestContext.WriteLine($"seed={Seed}, call={calledAt:F3}, seat={State.Time:F3}, remaining={State.ApexRemaining:F3}");
        int mountedThrows = throws;

        var health = _game.Combat.Health;
        health.SetExternalInvulnerable(false);
        health.GrantShield(16f, this);
        float heroHp = State.PlayerHp;
        float shield = health.GrantedShield;
        float fenrirHp = Lead.Health.Current;
        _game.Combat.ApplyDamage(10f, State.Time);
        Assert.That(Lead.Health.Current, Is.EqualTo(fenrirHp - 10f).Within(.001f));
        HitBoth(10f, 17, petFirst: true);
        Assert.That(Lead.Health.Current, Is.EqualTo(fenrirHp - 20f).Within(.001f));
        Assert.That(petDamage, Is.EqualTo(20f).Within(.001f));

        float poisonFraction = 10f / (health.MaxHp.Value * Poison.PulseSeconds);
        Assert.That(_game.Combat.ApplyPoison(poisonFraction, .65f, 1), Is.True);
        _game.OpenPause();
        float pausedAt = State.Time;
        float remaining = State.ApexRemaining;
        yield return null;
        yield return null;
        Assert.That(State.Time, Is.EqualTo(pausedAt));
        Assert.That(State.ApexRemaining, Is.EqualTo(remaining));
        Assert.That(petDamage, Is.EqualTo(20f).Within(.001f));
        _game.Resume();
        yield return _game.Until(() => _game.Combat.PoisonStacks == 0, "poison pulse and expiry");
        Assert.That(Lead.Health.Current, Is.EqualTo(fenrirHp - 30f).Within(.001f));
        Assert.That(petDamage, Is.EqualTo(30f).Within(.001f));
        Assert.That(State.PlayerHp, Is.EqualTo(heroHp));
        Assert.That(health.GrantedShield, Is.EqualTo(shield));
        Assert.That(heroHits, Is.Zero);

        var hud = _game.Resolve<HudPresenter>();
        var stick = hud.GetComponentInChildren<FloatingStick>();
        var movement = hud.GetComponentInChildren<OnScreenButton>();
        var drag = new PointerEventData(EventSystem.current) { pointerId = 9 };
        drag.position = RectTransformUtility.WorldToScreenPoint(null, stick.transform.Find("Base").position);
        stick.OnPointerDown(drag);
        drag.position += Vector2.up * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
        stick.OnDrag(drag);
        Vector3 standing = player.Position;
        yield return _game.Until(() => Vector3.Distance(standing, player.Position) > .05f, "drive Fenrir by joystick");
        if (_keyboard != null)
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
        else
            movement.OnPointerDown(pointer);
        yield return _game.Until(() => State.IsRideDashing, "dash via " + input);
        if (input == "HUD" && dire)
            BondG5Tests.Capture(Arc, place + "-mounted-dash", State);
        Assert.That(swaps, Is.Zero);
        Assert.That(throws, Is.EqualTo(mountedThrows));
        HitBoth(10000f, 18, petFirst: false);
        Assert.That(phases, Is.EqualTo(new[] { RidePhase.Calling, RidePhase.Mounted, RidePhase.OnFoot }));
        Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
        Assert.That(State.IsRideDashing, Is.False);
        Assert.That(State.ApexRemaining, Is.Zero);
        Assert.That(State.PlayerHp, Is.EqualTo(heroHp));
        Assert.That(health.GrantedShield, Is.EqualTo(shield));
        Assert.That(heroHits, Is.Zero);
        Assert.That(health.RemoveGrantedShield(this), Is.True);
        Assert.That(_game.Combat.ApplyPulse(3f, State.Time).ToHp, Is.EqualTo(3f));
        Assert.That(heroHits, Is.EqualTo(1));
        if (_keyboard != null)
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        else
            movement.OnPointerUp(pointer);
        stick.OnPointerUp(drag);
        yield return null;
        Assert.That(swaps, Is.Zero);
        yield return _game.QuitAndContinue(26);
        Assert.That(State.Seed, Is.EqualTo(Seed));
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(State.TakenNodeCount, Is.Zero);
        Assert.That(State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(State.ApexRemaining, Is.Zero);
        Assert.That(_game.Combat.PoisonStacks, Is.Zero);
        Assert.That(Lead.State, Is.Not.EqualTo(PetState.Fallen));
    }

    private IEnumerator Begin(string place, int stage)
    {
        yield return _game.Boot(new ContentId(place));
        yield return _game.StartSeeded(stage, Seed);
        Time.captureDeltaTime = 1f / 30;
        _game.Combat.Health.SetExternalInvulnerable(true);
    }

    private void HitBoth(float damage, int source, bool petFirst)
    {
        RideImpact impact = default;
        if (petFirst)
        {
            Pets.ApplyDamage(Lead.Id, damage, State.Time, source, ref impact);
            _game.Combat.ApplyPulse(damage, State.Time, ref impact, source);
            return;
        }
        _game.Combat.ApplyDamage(damage, State.Time, ref impact, source);
        Pets.ApplyDamage(Lead.Id, damage, State.Time, source, ref impact);
        _game.Combat.ApplyPulse(damage, State.Time, ref impact, source);
    }

    private void Choose(ContentId path)
    {
        var cards = _game.Read<TreeViewPresenter, PathCardsView>(_game.InScene<TreeViewPresenter>(), "_pathCards");
        int slot = State.PathCandidates.ToList().IndexOf(path);
        Assert.That(slot, Is.GreaterThanOrEqualTo(0));
        Assert.That(cards.Card(slot).IsInteractable(), Is.True);
        int points = State.SkillPoints;
        cards.Card(slot).OnPointerClick(new PointerEventData(EventSystem.current));
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(State.PathId, Is.EqualTo(path));
        Assert.That(State.SkillPoints, Is.EqualTo(points));
        Assert.That(State.IsPathChoiceOpen, Is.False);
    }

    private void AddKeyboard()
    {
#if UNITY_EDITOR
        _inputSettings = InputSystem.settings;
        var temporary = Object.Instantiate(_inputSettings);
        temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        temporary.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = temporary;
#endif
        _keyboard = InputSystem.AddDevice<Keyboard>();
    }
}
