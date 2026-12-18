using System.Collections;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BondG9Tests
{
    private float _timeScale;
    private float _capture;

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
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    [UnityTest]
    public IEnumerator BuyFromThirdCardAndRide([Values("mode.jungle", "mode.sunscar")] string place,
        [Values(false, true)] bool deep)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        game.Combat.Health.SetExternalInvulnerable(true);
        var state = game.State;
        var path = game.Catalog.Path(new ContentId("path.soul-bond"));
        var apex = new ContentId("skill.soul-bond.apex-form");
        game.OpenTree();
        int points = state.SkillPoints;
        var tree = game.InScene<TreeViewPresenter>();
        var cards = game.Read<TreeViewPresenter, PathCardsView>(tree, "_pathCards");
        Assert.That(cards.CardText(2), Is.EqualTo("Soul Bond"));
        Assert.That(cards.Card(2).IsInteractable(), Is.True);
        cards.Card(2).OnPointerClick(new PointerEventData(EventSystem.current));
        Assert.That(state.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(cards.ChooseEnabled, Is.True);
        cards.Confirm();
        Assert.That(state.PathId, Is.EqualTo(path.Id));
        Assert.That(state.SkillPoints, Is.EqualTo(points));
        Assert.That(state.IsPathChoiceOpen, Is.False);
        Assert.That(game.InScene<PathLookView>().Look.name, Is.EqualTo("SoulBondLook"));
        Assert.That(game.Catalog.TryGetTreeFor(state.CharacterId, out var basic), Is.True);
        foreach (var row in path.Skills.Skip(deep ? 0 : 1))
            game.Learn(row.Ranks, row.Ranks.TierCount);
        foreach (var branch in basic.Branches)
            game.Learn(branch, branch.TierCount);
        Assert.That(state.SkillPoints, Is.EqualTo(points - (deep ? 20 : 16) - 9));
        Assert.That(state.TakenNodeIds, Is.Unique);
        game.Run.SetAutoCast(apex, false);
        game.CloseTree();
        game.Resume();
        Time.captureDeltaTime = 1f / 30;
        var pets = game.Read<RunState, PetSystem>(state, "Pets", true);
        yield return game.Until(() => pets.CanUseBond, "enter combat");
        var lead = game.Resolve<PetViews>().Active.Single();
        var arc = game.InScene<SkillArc>();
        string build = place + (deep ? "-dire" : "-wild");
        if (deep)
            yield return game.Until(() => lead.GetComponentInChildren<Animator>().name.StartsWith("BondDire"), "show Dire");
        BondG5Tests.Capture(arc, build, state);
        game.ArcPress(apex, hold: false);
        yield return game.Until(() => state.ApexRemaining > 0, "activate purchased Apex");
        Assert.That(game.Run.SetRide(true), Is.True);
        yield return game.Until(() => state.RidePhase == RidePhase.Mounted, "mount Fenrir");
        yield return game.Until(() => lead.GetComponentInChildren<Animator>().name.StartsWith("BondFenrir"), "show Fenrir");
        BondG5Tests.Capture(arc, build + "-mounted", state);
        Assert.That(game.Run.SetRide(false), Is.True);
        Assert.That(state.RidePhase, Is.EqualTo(RidePhase.OnFoot));
    }
}
