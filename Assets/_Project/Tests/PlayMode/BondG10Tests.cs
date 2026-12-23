using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer.Unity;
using static Soulvail.Tests.PlayMode.Support.AxeMasterCampaignDriver;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BondG10Tests
{
    private readonly ContentId _bond = new("path.soul-bond");
    private readonly ContentId _apex = new("skill.soul-bond.apex-form");
    private readonly ContentId _challenge = new("skill.soul-bond.challenge");
    private readonly ContentId _maul = new("skill.soul-bond.maul");
    private AxeMasterCampaignDriver _game;
    private float _timeScale;
    private float _capture;
    private RunState State => _game.State;
    private PetSystem Pets => _game.Read<RunState, PetSystem>(State, "Pets", true);
    private PetAgent Lead => Pets.Pets[0];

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
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    private IEnumerator Begin(ContentId place, int? stage, bool ranked = true)
    {
        yield return _game.Boot(place);
        yield return _game.TestStart(stage ?? _game.Catalog.Mode(place).FinalStage);
        _game.Combat.Health.SetExternalInvulnerable(true);
        _game.OpenTree();
        var cards = _game.Read<TreeViewPresenter, PathCardsView>(_game.InScene<TreeViewPresenter>(), "_pathCards");
        Assert.That(cards.Card(2).IsInteractable(), Is.True);
        cards.Card(2).onClick.Invoke();
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(State.PathId, Is.EqualTo(_bond));
        if (ranked)
        {
            foreach (var row in _game.Catalog.Path(_bond).Skills)
                _game.Learn(row.Ranks, row.Ranks.TierCount);
            Assert.That(State.TakenNodeCount, Is.EqualTo(20));
            foreach (var active in new[] { _maul, _challenge, _apex })
                _game.Run.SetAutoCast(active, false);
        }
        _game.CloseTree();
        _game.Resume();
        Time.captureDeltaTime = 1f / 30;
        yield return _game.Until(() => Pets.CanUseBond, "enter waves");
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Value.TakenNodeIds, Is.Empty);
    }

    private IEnumerator Mount()
    {
        _game.Run.CastSkillNow(_apex);
        Assert.That(State.ApexRemaining, Is.GreaterThan(0f));
        Assert.That(_game.Run.SetRide(true), Is.True);
        yield return _game.Until(() => State.RidePhase == RidePhase.Mounted, "seat rider");
        yield return null;
        Assert.That(State.ReadPetPose(Lead.Id).Bond.FormId.Value, Is.EqualTo("hound.fenrir"));
    }

    private void CheckRider(bool mounted)
    {
        var scope = _game.InScene<RunScope>();
        var rider = scope.GetComponentsInChildren<Animator>(true).Single(a => a.name.StartsWith("BondRider"));
        var tack = scope.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Tack");
        var skin = _game.InScene<BeastmasterAnimatorView>().GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(rider.gameObject.activeSelf, Is.EqualTo(mounted));
        Assert.That(tack.gameObject.activeSelf, Is.EqualTo(mounted));
        Assert.That(skin.forceRenderingOff, Is.EqualTo(mounted));
    }

    private IEnumerator CheckEntryModel(string name, bool dire)
    {
        yield return _game.Until(() => Pets.CanUseBond, "enter the next arena");
        var lead = _game.Resolve<PetViews>().Active.Single();
        string model = lead.GetComponentsInChildren<Animator>().Single().name;
        // An unranked Continue reopens the path choice and uses the original Hound prefab.
        if (State.PathId == default)
            Assert.That(model, Is.EqualTo("Model"));
        else
            Assert.That(model, Does.StartWith(dire ? "BondDire" : "BondWild"));
        CheckRider(false);
        Capture(name);
    }

    private void Capture(string name) =>
        BondG5Tests.Capture(_game.InScene<SkillArc>(), "checkpoint-" + name, State);

    private static void AssertOnFoot(RunState state)
    {
        Assert.That(state.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        Assert.That(state.ApexRemaining, Is.Zero);
        Assert.That(state.IsRideDashing || state.CanChangeRide, Is.False);
        Assert.That(state.InFlightAxes.Length, Is.Zero);
    }

    private void CheckStart(bool ranked, bool continued)
    {
        AssertOnFoot(State);
        CheckRider(false);
        Assert.That(State.PathId, Is.EqualTo(ranked || !continued ? _bond : default));
        Assert.That(State.IsPathChoiceOpen, Is.EqualTo(!ranked && continued));
        Assert.That(State.TakenNodeCount, Is.EqualTo(ranked ? 20 : 0));
        Assert.That(Lead.State, Is.Not.EqualTo(PetState.Fallen));
        Assert.That(Lead.Health.Fraction, Is.EqualTo(1f));
        Assert.That(_game.Read<PetAgent, bool>(Lead, "RecoveringAtHeel", true), Is.False);
        Assert.That(Lead.RescueProgress, Is.Zero);
        Assert.That(State.ReadPetPose(Lead.Id).Bond.FormId.Value, Is.EqualTo(ranked ? "hound.dire" : "hound.wild"));
        Assert.That(State.AxesInHand, Is.EqualTo(2));
        Assert.That(State.StatusCount, Is.Zero);
        Assert.That(_game.Resolve<PetViews>().Active.Single().Id, Is.EqualTo(Lead.Id));
        if (ranked)
        {
            Assert.That(State.ManualSkillIds.Take(3), Is.EqualTo(new[] { _maul, _challenge, _apex }));
            Assert.That(_game.InScene<PathLookView>().Look.name, Is.EqualTo("SoulBondLook"));
            if (continued)
            {
                Assert.That(_game.InScene<PathLookView>().IsShimmering, Is.False);
                Assert.That(Enumerable.Range(0, 3).All(State.IsSkillReady), Is.True);
            }
        }
        else
            Assert.That(State.ManualSlotCount, Is.Zero);
    }

    private void CheckDamageReceiver()
    {
        float hero = State.PlayerHp;
        float pet = Lead.Health.Current;
        _game.Combat.Health.SetExternalInvulnerable(false);
        _game.Combat.ApplyPulse(3f, State.Time);
        Assert.That(State.PlayerHp, Is.EqualTo(hero - 3f).Within(.001f));
        Assert.That(Lead.Health.Current, Is.EqualTo(pet));
    }

    [UnityTest]
    public IEnumerator GateAndRepeatedContinue([Values("unranked", "mounted", "fallen")] string scenario)
    {
        bool ranked = scenario != "unranked";
        yield return Begin(scenario == "fallen" ? Sunscar : Jungle, 25, ranked);
        int oldId = Lead.Id;
        float max = Lead.MaxHp.Value;
        float damage = Lead.ContactDamage.Value;
        var writes = new List<RunSnapshot>();
        var phases = new List<RidePhase>();
        int saves = 0;
        bool challenge = false;
        using var rescued = _game.Hub.Subscribe<LastStandTriggered>(_ => saves++);
        using var changed = _game.Hub.Subscribe<RideChanged>(evt => phases.Add(evt.Phase));
        using var challenged = _game.Hub.Subscribe<ChallengeChanged>(evt => challenge = evt.Active);
        using var recorded = _game.Hub.Subscribe<RunSnapshotTaken>(evt => writes.Add(evt.Snapshot));
        if (scenario == "mounted")
        {
            yield return Mount();
            _game.Run.CastSkillNow(_challenge);
            Assert.That(challenge, Is.True);
            float hp = State.PlayerHp;
            float pet = Lead.Health.Current;
            _game.Combat.ApplyPulse(10f, State.Time);
            Assert.That(State.PlayerHp, Is.EqualTo(hp));
            Assert.That(Lead.Health.Current, Is.EqualTo(pet - 6f).Within(.001f));
            CheckRider(true);
            Capture("mounted");
        }
        if (scenario == "fallen")
        {
            for (int i = 0; i < 2; i++)
            {
                Pets.ApplyDamage(oldId, 99999f, State.Time, 17);
                Assert.That(saves, Is.EqualTo(i + 1));
                float until = State.Time + 2.6f;
                yield return _game.Until(() => State.Time >= until, "expire Last Stand");
            }
            Pets.ApplyDamage(oldId, 99999f, State.Time, 17);
            Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
            Capture("fallen");
        }
        yield return _game.ShortenEncounter(() => writes.Count > 0);
        var checkpoint = writes.Single();
        Assert.That(State.StageIndex, Is.EqualTo(25));
        Assert.That(checkpoint.StageIndex, Is.EqualTo(26));
        Assert.That(checkpoint.TakenNodeIds, Is.EqualTo(State.TakenNodeIds));
        Assert.That(checkpoint.ManualSkillIds, Is.EqualTo(State.ManualSkillIds));
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Value.StageIndex, Is.EqualTo(26));
        AssertOnFoot(State);
        Assert.That(challenge, Is.False);
        if (scenario == "mounted")
        {
            Assert.That(phases, Is.EqualTo(new[] { RidePhase.Calling, RidePhase.Mounted, RidePhase.OnFoot }));
            Assert.That(State.ReadPetPose(oldId).Bond.LastExit, Is.EqualTo(ApexExitReason.Stage));
            CheckRider(false);
            Capture("clear");
        }
        // Gravemaw's throw can still be moving the controller when Clear starts.
        // Wait for that motion to finish before placing the player in the doorway.
        var motion = _game.InScene<ChargeMotion>();
        yield return _game.Until(() => !motion.IsActive, "finish the boss throw");
        _game.MoveToGate();
        yield return _game.Until(() => State.StageIndex == 26, "cross gate");
        Assert.That(writes.Count, Is.EqualTo(1));
        Assert.That(Lead.Id, Is.Not.EqualTo(oldId));
        CheckStart(ranked, false);
        if (!ranked)
            yield return CheckEntryModel("unranked-live", false);
        if (scenario == "mounted")
        {
            Assert.That(State.IsSkillReady(2), Is.False, "Live crossing retains the Apex deadline.");
            yield return CheckEntryModel("arrival", true);
        }
        if (scenario == "fallen")
        {
            Pets.ApplyDamage(Lead.Id, 99999f, State.Time, 17);
            Assert.That(saves, Is.EqualTo(3), "New stage restores the exhausted quota.");
            Assert.That(Lead.Health.Current, Is.EqualTo(1f));
        }
        for (int attempt = 0; attempt < 2; attempt++)
        {
            yield return _game.QuitAndContinue(26);
            yield return null;
            CheckStart(ranked, true);
            Assert.That(State.TakenNodeIds, Is.EqualTo(checkpoint.TakenNodeIds));
            Assert.That(State.ManualSkillIds, Is.EqualTo(checkpoint.ManualSkillIds));
            Assert.That(Lead.MaxHp.Value, Is.EqualTo(max).Within(.001f));
            Assert.That(Lead.ContactDamage.Value, Is.EqualTo(damage).Within(.001f));
            Assert.That(_game.Profile.Current.Shards, Is.Zero);
            CheckDamageReceiver();
            if (attempt == 0)
                yield return CheckEntryModel(scenario + "-continue", ranked);
            if (scenario == "fallen" && attempt == 1)
            {
                int restored = 0;
                using var fresh = _game.Hub.Subscribe<LastStandTriggered>(_ => restored++);
                for (int i = 1; i <= 2; i++)
                {
                    Pets.ApplyDamage(Lead.Id, 99999f, State.Time, 17);
                    Assert.That(restored, Is.EqualTo(i));
                    float until = State.Time + 2.6f;
                    yield return _game.Until(() => State.Time >= until, "expire restored Last Stand");
                }
                Pets.ApplyDamage(Lead.Id, 99999f, State.Time, 17);
                Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
                Assert.That(restored, Is.EqualTo(2));
            }
        }
    }

    [UnityTest]
    public IEnumerator QuitAtClearBeforeCrossing()
    {
        yield return Begin(Sunscar, 25);
        yield return Mount();
        RunSnapshot? written = null;
        using var recorded = _game.Hub.Subscribe<RunSnapshotTaken>(evt => written = evt.Snapshot);
        yield return _game.ShortenEncounter(() => written.HasValue);
        Assert.That(State.StageIndex, Is.EqualTo(25));
        Assert.That(written.Value.StageIndex, Is.EqualTo(26));
        AssertOnFoot(State);
        yield return _game.QuitAndContinue(26);
        yield return null;
        CheckStart(true, true);
        Assert.That(State.TakenNodeIds, Is.EqualTo(written.Value.TakenNodeIds));
        Assert.That(State.ManualSkillIds, Is.EqualTo(written.Value.ManualSkillIds));
        CheckDamageReceiver();
    }

    [UnityTest]
    public IEnumerator QuitBeforeClear([Values("calling", "dash", "rampage")] string interruption)
    {
        yield return Begin(Jungle, 26);
        var old = State;
        if (interruption == "calling")
        {
            var owner = _game.Resolve<PlayerView>();
            owner.Teleport(owner.Position + Vector3.right * 7f);
            yield return null;
            _game.Run.CastSkillNow(_apex);
            Assert.That(_game.Run.SetRide(true), Is.True);
            yield return null;
            Assert.That(State.RidePhase, Is.EqualTo(RidePhase.Calling));
        }
        else
        {
            yield return Mount();
            if (interruption == "dash")
            {
                _game.Run.MovementSkill();
                yield return _game.Until(() => State.IsRideDashing, "begin mounted dash");
            }
            else
            {
                var target = _game.Enemies.SpawnSummon(new ContentId("enemy.beetle"),
                    Lead.Position + System.Numerics.Vector3.UnitZ);
                bool hit = false;
                using var bite = _game.Hub.Subscribe<PetBit>(evt =>
                {
                    if (evt.EnemyId == target.Id && !evt.IsLanding && State.RidePhase == RidePhase.Mounted)
                        hit = evt.Amount > Lead.ContactDamage.Value;
                });
                yield return _game.Until(() => hit, "land a mounted Rampage bite");
            }
        }
        Capture(interruption);
        yield return _game.QuitAndContinue(26);
        AssertOnFoot(old);
        CheckStart(false, true);
        CheckDamageReceiver();
    }

    [UnityTest]
    public IEnumerator TerminalExitSettlesOnce([Values(false, true)] bool victory)
    {
        yield return Begin(Jungle, victory ? null : 25);
        var payments = new List<ShardsAwarded>();
        int deaths = 0;
        int finishes = 0;
        using var paid = _game.Hub.Subscribe<ShardsAwarded>(evt => payments.Add(evt));
        using var died = _game.Hub.Subscribe<PlayerDied>(_ => deaths++);
        using var finished = _game.Hub.Subscribe<ModeFinished>(_ => finishes++);
        yield return Mount();
        if (victory)
            yield return _game.ShortenEncounter(() => !_game.Run.IsRunning);
        else
        {
            _game.Combat.ApplyPulse(99999f, State.Time);
            Assert.That(State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
            Assert.That(Lead.Health.Current, Is.EqualTo(1f));
            _game.Combat.Health.SetExternalInvulnerable(false);
            _game.Combat.ApplyPulse(99999f, State.Time);
        }
        yield return _game.Until(() => !_game.Run.IsRunning && _game.InScene<RunEndPresenter>().IsShown,
            "settle terminal checkpoint");
        AssertOnFoot(State);
        Assert.That(deaths, Is.EqualTo(victory ? 0 : 1));
        Assert.That(finishes, Is.EqualTo(victory ? 1 : 0));
        Assert.That(_game.Resolve<PetViews>().Active, Is.Empty);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Status, Is.EqualTo(SaveStatus.Missing));
        yield return _game.Home();
        Assert.That(payments.Single().Total, Is.Positive);
        Assert.That(_game.Profile.Current.Shards, Is.EqualTo(payments.Single().Total));
        Assert.That(_game.Profile.Current.FinishedModeIds.Contains(Jungle), Is.EqualTo(victory));
    }
}
