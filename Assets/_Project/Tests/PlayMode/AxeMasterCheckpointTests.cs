using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Soulvail.Tests.PlayMode.Support.AxeMasterCampaignDriver;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class AxeMasterCheckpointTests
{
    private AxeMasterCampaignDriver _game;

    [SetUp]
    public void SetUp() => _game = new AxeMasterCampaignDriver();

    [UnityTearDown]
    public IEnumerator LeaveRun()
    {
        // Also dispose a run left paused by a failed assertion before the next case seeds saves.
        if (SceneManager.GetActiveScene().name == SceneLoader.Run)
        {
            SceneManager.LoadSceneAsync(SceneLoader.Menu);
            yield return _game.Until(() => SceneManager.GetActiveScene().name == SceneLoader.Menu,
                "dispose RunScope after the case");
        }
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator Jungle_Stage25To26_RepeatedContinue() => CheckpointJourney(Jungle);

    [UnityTest]
    public IEnumerator Sunscar_Stage25To26_RepeatedContinue() => CheckpointJourney(Sunscar);

    [UnityTest]
    public IEnumerator Defeat_HomeAndFreshReplay() => TerminalJourney(victory: false);

    [UnityTest]
    public IEnumerator FinalStageVictory_HomeAndFreshReplay() => TerminalJourney(victory: true);

    private IEnumerator CheckpointJourney(ContentId place)
    {
        yield return _game.Boot(place);
        yield return _game.TestStart(25);
        Assert.That(_game.State.ModeId, Is.EqualTo(place));
        Assert.That(_game.State.Level, Is.EqualTo(30));
        Assert.That(_game.State.SkillPoints, Is.EqualTo(29));

        _game.OpenTree();
        _game.ChooseAxeMaster();
        var path = _game.Catalog.Path(AxeMaster);
        Assert.That(_game.Catalog.TryGetTreeFor(Beastmaster, out var tree), Is.True);
        Assert.That(tree.Branches.Sum(branch => branch.TierCount), Is.EqualTo(9));
        Assert.That(path.Skills, Has.Count.EqualTo(6));
        Assert.That(path.NodeCount, Is.EqualTo(20));
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
            _game.Learn(branch, branch.TierCount);
        Assert.That(_game.State.SkillPoints, Is.Zero);
        Assert.That(_game.State.TakenNodeCount, Is.EqualTo(29));
        AssertCompletedRows(path);
        AssertHound();
        Assert.That(_game.State.OwnedActiveCount, Is.EqualTo(4));
        CollectionAssert.AreEquivalent(new[] { Pounce, Hurl, Whirl, Storm },
            Enumerable.Range(0, _game.State.OwnedActiveCount).Select(_game.State.SkillIdAt));

        _game.CloseTree();
        _game.OpenSkills();
        float pausedAt = _game.State.Time;
        AssertSkills();
        _game.SkillToggle(Hurl).isOn = false;
        _game.SkillToggle(Storm).isOn = false;
        _game.CloseSkills();
        Assert.That(_game.InScene<PausePresenter>().IsOpen, Is.True);
        yield return null;
        Assert.That(_game.State.Time, Is.EqualTo(pausedAt), "Skills and its close must keep combat frozen.");
        AssertArc(Hurl, Storm);
        _game.Resume();
        _game.ArcPress(Whirl, hold: true);
        yield return _game.Until(() => !_game.State.IsAutoCast(Whirl), "switch Whirling Axes on the battle arc");
        Assert.That(_game.State.WhirlingAxes.IsActive, Is.False, "Long press also cast Whirling Axes.");
        _game.OpenPause();
        _game.OpenSkills();
        AssertSkills(Hurl, Storm, Whirl);
        _game.CloseSkills();
        _game.Resume();
        yield return _game.Until(() => !_game.InScene<PathLookView>().IsShimmering, "finish the specialization shimmer");
        AssertCyan();
        AssertManual(Hurl, Storm, Whirl);
        var ranked = RankedReadings();

        var mode = _game.Catalog.Mode(place);
        Assert.That(mode.TryGetBossFor(25, out var bossId), Is.True);
        ContentId bossBody = _game.Catalog.Boss(bossId).EnemySpecId;
        var deaths = new List<int>();
        var clears = new List<int>();
        var transitions = new List<int>();
        var writes = new List<RunSnapshot>();
        var oldRoom = new HashSet<int>();
        var lateHits = new List<int>();
        bool foughtBoss = false;
        bool stormAtBossDeath = false;
        using var onDamage = _game.Hub.Subscribe<EnemyDamaged>(evt =>
        {
            if (clears.Count == 0)
                oldRoom.Add(evt.Id);
            else if (oldRoom.Contains(evt.Id))
                lateHits.Add(evt.Id);
        });
        using var onSpawn = _game.Hub.Subscribe<EnemySpawned>(evt =>
        {
            if (clears.Count == 0)
                oldRoom.Add(evt.Id);
        });
        using var onAxe = _game.Hub.Subscribe<AxeHit>(evt =>
        {
            if (_game.Enemies.Registry.TryGet(evt.EnemyId, out var enemy) && enemy.Spec.Id == bossBody && evt.Amount > 0f)
                foughtBoss = true;
        });
        using var onDeath = _game.Hub.Subscribe<EnemyDied>(evt =>
        {
            deaths.Add(evt.Id);
            if (evt.SpecId == bossBody)
                stormAtBossDeath = _game.State.AxeStorm.Active;
        });
        using var onClear = _game.Hub.Subscribe<StageCleared>(evt => clears.Add(evt.Stage));
        using var onTransition = _game.Hub.Subscribe<StageTransitionStarted>(evt => transitions.Add(evt.Stage));
        using var onSave = _game.Hub.Subscribe<RunSnapshotTaken>(evt => writes.Add(evt.Snapshot));

        yield return _game.Until(() => FindBoss(bossBody) != null, $"spawn {bossId}");
        var boss = FindBoss(bossBody);
        _game.MoveNear(boss);
        yield return _game.Until(() => foughtBoss, $"land an ordinary axe hit on {bossId}");
        Assert.That(_game.Enemies.IsMarked(boss.Id), Is.True);
        _game.ArcPress(Storm, hold: false);
        yield return _game.Until(() => _game.State.AxeStorm.Active, "cast Axe Storm");
        float remaining = _game.State.AxeStorm.Until - _game.State.Time;
        Assert.That(remaining, Is.InRange(7.8f, 8.01f), "Ranked Storm should last eight seconds.");
        _game.OpenPause();
        _game.OpenSkills();
        pausedAt = _game.State.Time;
        yield return null;
        Assert.That(_game.State.AxeStorm.Until - _game.State.Time, Is.EqualTo(remaining));
        Assert.That(_game.State.Time, Is.EqualTo(pausedAt));
        Assert.That(StatusVisible(), Is.True);
        _game.CloseSkills();
        _game.Resume();

        yield return _game.ShortenEncounter(() => writes.Count > 0);
        Assert.That(clears, Is.EqualTo(new[] { 25 }));
        Assert.That(deaths, Does.Contain(boss.Id));
        Assert.That(deaths, Is.Unique);
        Assert.That(stormAtBossDeath, Is.True, "Boss must die while Storm is still active.");
        var checkpoint = writes.Single();
        Assert.That(checkpoint.StageIndex, Is.EqualTo(26));
        Assert.That(checkpoint.TakenNodeIds, Is.EqualTo(_game.State.TakenNodeIds));
        Assert.That(checkpoint.ManualSkillIds, Is.EqualTo(_game.State.ManualSkillIds));
        Assert.That(_game.State.StageIndex, Is.EqualTo(25), "The checkpoint precedes crossing the gate.");
        AssertSnapshot(_game.Disk.LoadRun().GetAwaiter().GetResult(), checkpoint);

        _game.MoveToGate();
        yield return _game.Until(() => _game.State.StageIndex == 26, "enter stage 26 through the north gate");
        yield return null;
        Assert.That(transitions, Is.EqualTo(new[] { 25 }));
        Assert.That(lateHits, Is.Empty, "An old-room enemy took damage after stage clear.");
        Assert.That(writes, Has.Count.EqualTo(1));
        AssertBuild(checkpoint, ranked);

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            yield return _game.QuitAndContinue(26);
            yield return null;
            AssertBuild(checkpoint, ranked);
            AssertSnapshot(_game.Disk.LoadRun().GetAwaiter().GetResult(), checkpoint);
            _game.OpenTree();
            AssertCompletedRows(path);
            _game.CloseTree();
            _game.OpenSkills();
            AssertSkills(Hurl, Storm, Whirl);
            _game.CloseSkills();
            _game.Resume();
        }
    }

    private IEnumerator TerminalJourney(bool victory)
    {
        yield return _game.Boot(Jungle);
        var mode = _game.Catalog.Mode(Jungle);
        int stage = victory ? mode.FinalStage : 25;
        yield return _game.TestStart(stage);
        _game.OpenTree();
        _game.ChooseAxeMaster();
        _game.Learn(_game.Catalog.Path(AxeMaster).Skills.Single(skill => skill.Ranks.Tier(1)[0] == Storm).Ranks, 1);
        _game.CloseTree();
        _game.Resume();
        Assert.That(_game.Saved.IsPresent, Is.True);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Value.StageIndex, Is.EqualTo(stage));

        var payouts = new List<ShardsAwarded>();
        var finishes = new List<ModeFinished>();
        int playerDeaths = 0;
        using var paid = _game.Hub.Subscribe<ShardsAwarded>(evt => payouts.Add(evt));
        using var finished = _game.Hub.Subscribe<ModeFinished>(evt => finishes.Add(evt));
        using var died = _game.Hub.Subscribe<PlayerDied>(_ => playerDeaths++);
        Assert.That(mode.TryGetBossFor(stage, out var bossId), Is.True);
        ContentId bossBody = _game.Catalog.Boss(bossId).EnemySpecId;
        yield return _game.Until(() => FindBoss(bossBody) != null, $"spawn {bossId} for terminal case");
        _game.ArcPress(Storm, hold: true);
        yield return _game.Until(() => !_game.State.IsAutoCast(Storm), "set Storm to Manual before results");
        _game.ArcPress(Storm, hold: false);
        yield return _game.Until(() => _game.State.AxeStorm.Active, "activate a temporary effect before results");
        if (victory)
            yield return _game.ShortenEncounter(() => !_game.Run.IsRunning);
        else
            _game.Combat.ApplyDamage(_game.State.PlayerMaxHp * 2f, _game.State.Time);

        var results = _game.InScene<RunEndPresenter>();
        yield return _game.Until(() => results.IsShown && !_game.Run.IsRunning, "settle the result");
        Assert.That(playerDeaths, Is.EqualTo(victory ? 0 : 1));
        Assert.That(finishes, Has.Count.EqualTo(victory ? 1 : 0));
        if (victory)
        {
            Assert.That(finishes[0].ModeId, Is.EqualTo(Jungle));
            Assert.That(finishes[0].FinalStage, Is.EqualTo(stage));
        }
        var localizer = _game.Resolve<ILocalizer>();
        string title = victory
            ? localizer.Format(new LocKey("ui.runend.finished"), localizer.Get(mode.NameKey))
            : localizer.Get(new LocKey("ui.death.title"));
        Component label = _game.Read<RunEndPresenter, Component>(results, "_title");
        Assert.That(label.GetType().GetProperty("text").GetValue(label), Is.EqualTo(title));

        var payout = payouts.Single();
        int depth = victory ? stage + 1 : stage;
        Assert.That(payout.DeepestStage, Is.EqualTo(depth));
        Assert.That(payout.BossesKilled, Is.EqualTo(ShardPayout.BossesKilled(depth, mode)));
        int reward = payout.Total;
        Assert.That(reward, Is.Positive);
        Assert.That(_game.Saved.IsPresent, Is.False);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Status, Is.EqualTo(SaveStatus.Missing));
        Assert.That(_game.State.AxeStorm.Active, Is.False);
        yield return _game.Home();
        Assert.That(_game.Profile.Current.Shards, Is.EqualTo(reward));
        Assert.That(_game.Profile.Current.FinishedModeIds.Contains(Jungle), Is.EqualTo(victory));

        yield return _game.TestStart(25);
        Assert.That(_game.State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(_game.State.IsPathChoiceOpen, Is.True);
        Assert.That(_game.State.TakenNodeIds, Is.Empty);
        Assert.That(_game.State.SkillPoints, Is.EqualTo(29));
        Assert.That(_game.State.OwnedActiveCount, Is.Zero);
        Assert.That(_game.InScene<PathLookView>().Look, Is.Null);
        AssertManual();
        AssertClean();
        _game.OpenTree();
        var tree = _game.InScene<TreeViewPresenter>();
        var cards = _game.Read<TreeViewPresenter, PathCardsView>(tree, "_pathCards");
        Assert.That(cards.gameObject.activeInHierarchy, Is.True);
        Assert.That(cards.Card(0).IsInteractable() && cards.Card(1).IsInteractable(), Is.True);
        _game.CloseTree();
        _game.Resume();
        Assert.That(payouts, Has.Count.EqualTo(1));
        Assert.That(_game.Disk.LoadProfile().GetAwaiter().GetResult().Value.Shards, Is.EqualTo(reward));
    }

    private EnemyAgent FindBoss(ContentId id)
    {
        foreach (var enemy in _game.Enemies.Registry.Alive)
            if (enemy.Spec.Id == id && enemy.IsAlive)
                return enemy;
        return null;
    }

    private float[] RankedReadings() => new[]
    {
        _game.State.PlayerMaxHp, _game.Combat.Weapon.Range.Value, _game.Combat.Weapon.FireRate.Value,
        _game.Combat.Weapon.Damage.Value,
    }.Concat(Enumerable.Range(0, _game.State.OwnedActiveCount).Select(_game.State.SkillCooldownSeconds)).ToArray();

    private void AssertBuild(RunSnapshot checkpoint, float[] ranked)
    {
        var state = _game.State;
        Assert.That(state.ModeId, Is.EqualTo(checkpoint.ModeId));
        Assert.That(state.CharacterId, Is.EqualTo(checkpoint.CharacterId));
        Assert.That(state.StageIndex, Is.EqualTo(checkpoint.StageIndex));
        Assert.That(state.Level, Is.EqualTo(checkpoint.Level));
        Assert.That(state.SkillPoints, Is.EqualTo(checkpoint.PendingLevelUps));
        Assert.That(state.PathId, Is.EqualTo(AxeMaster));
        Assert.That(state.IsPathChoiceOpen, Is.False);
        Assert.That(state.TakenNodeIds, Is.EqualTo(checkpoint.TakenNodeIds));
        Assert.That(state.ManualSkillIds, Is.EqualTo(checkpoint.ManualSkillIds));
        Assert.That(RankedReadings(), Is.EqualTo(ranked).Within(0.001f));
        Assert.That(state.OwnedActiveCount, Is.EqualTo(4));
        AssertHound();
        AssertCyan();
        AssertArc(Hurl, Storm, Whirl);
        AssertClean();
    }

    private static void AssertSnapshot(SaveRead<RunSnapshot> actual, RunSnapshot expected)
    {
        Assert.That(actual.HasValue, Is.True, "Checkpoint is missing from disk.");
        Assert.That(actual.Value.ModeId, Is.EqualTo(expected.ModeId));
        Assert.That(actual.Value.CharacterId, Is.EqualTo(expected.CharacterId));
        Assert.That(actual.Value.StageIndex, Is.EqualTo(expected.StageIndex));
        Assert.That(actual.Value.Level, Is.EqualTo(expected.Level));
        Assert.That(actual.Value.PendingLevelUps, Is.EqualTo(expected.PendingLevelUps));
        Assert.That(actual.Value.TakenNodeIds, Is.EqualTo(expected.TakenNodeIds));
        Assert.That(actual.Value.ManualSkillIds, Is.EqualTo(expected.ManualSkillIds));
    }

    private void AssertCompletedRows(PathSpec path)
    {
        foreach (var skill in path.Skills)
        {
            var row = _game.TreeRow(skill.Ranks.Tier(1)[0]);
            Assert.That(row.FilledPips, Is.EqualTo(skill.Ranks.TierCount), row.Node.ToString());
            Assert.That(row.IsTakeable, Is.False);
        }
        var tree = _game.InScene<TreeViewPresenter>();
        Assert.That(_game.Read<TreeViewPresenter, PathCardsView>(tree, "_pathCards").gameObject.activeSelf, Is.False);
    }

    private void AssertSkills(params ContentId[] manual)
    {
        CollectionAssert.AreEquivalent(new[] { Pounce, Hurl, Whirl, Storm }, _game.SkillRows().Select(row => row.SkillId));
        foreach (var row in _game.SkillRows())
            Assert.That(_game.SkillToggle(row.SkillId).isOn, Is.EqualTo(!manual.Contains(row.SkillId)), row.SkillId.ToString());
    }

    private void AssertArc(params ContentId[] manual)
    {
        foreach (ContentId id in new[] { Pounce, Hurl, Whirl, Storm })
            Assert.That(_game.ArcButton(id).AutoBadge, Is.EqualTo(!manual.Contains(id)), id.ToString());
    }

    private void AssertManual(params ContentId[] manual) =>
        CollectionAssert.AreEquivalent(manual, _game.State.ManualSkillIds.Where(id => id != default));

    private void AssertHound()
    {
        var hound = _game.Resolve<PetViews>().Active.Single();
        Assert.That(hound.gameObject.activeInHierarchy, Is.True);
        Assert.That(_game.State.PetHealthFraction(hound.Id), Is.Positive);
        Assert.That(_game.State.Character.Pet.Id, Is.EqualTo(new ContentId("pet.hound")));
    }

    private void AssertCyan()
    {
        var view = _game.InScene<PathLookView>();
        Assert.That(view.Look, Is.Not.Null);
        Assert.That(view.Look.HasAxeEdge, Is.True);
        Color edge = view.Look.AxeEdge.GetColor("_BaseColor");
        Assert.That(edge.g, Is.GreaterThan(edge.r));
        Assert.That(edge.b, Is.GreaterThan(edge.r));
    }

    private bool StatusVisible() =>
        Enumerable.Range(0, StatusBoard.Capacity).Any(_game.InScene<StatusRow>().IsShown);

    private void AssertClean()
    {
        var state = _game.State;
        Assert.That(state.InFlightAxes.Length, Is.Zero);
        Assert.That(state.AxesInHand, Is.EqualTo(2));
        Assert.That(state.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(state.WhirlingAxes.IsActive || state.AxeStorm.Active, Is.False);
        Assert.That(state.StatusCount, Is.Zero);
        Assert.That(StatusVisible(), Is.False);
        Assert.That(state.InFlightProjectiles, Is.Zero);
        var held = _game.InScene<PathLookView>().GetComponentsInChildren<MeshRenderer>()
            .Where(renderer => renderer.name == "axe_1handed" && renderer.enabled).ToArray();
        Assert.That(held, Has.Length.EqualTo(2));
        if (state.PathId == AxeMaster)
            foreach (var handle in held)
                Assert.That(handle.sharedMaterials[1], Is.SameAs(_game.InScene<PathLookView>().Look.AxeEdge));
    }
}
