using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BeastmasterEntryTests
{
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Beastmaster = new("character.beastmaster");
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Sunscar = new("mode.sunscar");

    private float _timeScale;

    [SetUp]
    public void RememberTimeScale() => _timeScale = Time.timeScale;

    [UnityTearDown]
    public IEnumerator CleanUp() => RestoreMenu(_timeScale);

    [UnityTest]
    public IEnumerator LockedHeroAndPlace_DoNotChangeTheCampaignPicks()
    {
        yield return LoadBoot(PlayerProfile.Default.WithSelection(Ranger, Jungle));

        MenuPresenter menu = Menu();
        ProfileStore profiles = Root().Resolve<ProfileStore>();
        OpenTab(menu, Tab.Heroes);
        Button action = InspectHero(menu, Beastmaster);
        Assert.That(action.IsInteractable(), Is.False, "A fresh profile can select Beastmaster.");
        action.onClick.Invoke(); // Also check the handler refuses selection if the UI guard is bypassed.
        Assert.That(menu.SelectedCharacter, Is.EqualTo(Ranger));
        Assert.That(profiles.Current.SelectedCharacterId, Is.EqualTo(Ranger));
        Assert.That(profiles.Current.UnlockedCharacterIds, Has.No.Member(Beastmaster));
        Assert.That(Field<TabBar>(menu, "_tabs").Current, Is.EqualTo(Tab.Heroes));

        OpenTab(menu, Tab.Places);
        PlaceCardView sunscar = Place(menu, Sunscar);
        Assert.That(sunscar.State, Is.EqualTo(PlaceCardState.Locked));
        Assert.That(sunscar.Button.IsInteractable(), Is.False);
        sunscar.Button.onClick.Invoke();
        Assert.That(menu.SelectedMode, Is.EqualTo(Jungle));
        Assert.That(profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(Field<TabBar>(menu, "_tabs").Current, Is.EqualTo(Tab.Places));
        Assert.That(Root().Resolve<PendingRun>().IsSet, Is.False);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneLoader.Menu));
    }

    [UnityTest]
    public IEnumerator OwnedBeastmaster_EntersTheSelectedCampaign(
        [Values("mode.jungle", "mode.sunscar")] string place, [Values(false, true)] bool accelerated)
    {
        var mode = new ContentId(place);
        PlayerProfile profile = PlayerProfile.Default.WithUnlocked(new[] { Beastmaster });
        if (mode == Sunscar)
        {
            profile = profile.WithFinished(Jungle);
        }

        yield return LoadBoot(profile.WithSelection(Ranger, Jungle));

        MenuPresenter menu = Menu();
        OpenTab(menu, Tab.Heroes);
        Tap(InspectHero(menu, Beastmaster));
        Assert.That(Field<TabBar>(menu, "_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(menu.SelectedCharacter, Is.EqualTo(Beastmaster));

        OpenTab(menu, Tab.Places);
        PlaceCardView card = Place(menu, mode);
        Assert.That(card.State, Is.EqualTo(PlaceCardState.Open));
        Tap(card.Button);
        Assert.That(Field<TabBar>(menu, "_tabs").Current, Is.EqualTo(Tab.Play));
        Assert.That(menu.SelectedCharacter, Is.EqualTo(Beastmaster));
        Assert.That(menu.SelectedMode, Is.EqualTo(mode));

        var root = Root();
        var pending = root.Resolve<PendingRun>();
        Assert.That(pending.IsSet, Is.False);
        int stage = accelerated ? 25 : root.Resolve<ContentCatalog>().Mode(mode).StartingStage;
        int level = accelerated ? 30 : 1;
        int points = accelerated ? 29 : 0;

        if (accelerated)
        {
            var panel = Object.FindAnyObjectByType<TestStartPanel>();
            Assert.That(panel != null && panel.IsShown, Is.True, "Menu's development panel is unavailable.");
            Assert.That(InvokePanel(panel, "SyncSelection"), Is.True);
            InvokePanel(panel, "StepStage", stage - Field<int>(panel, "_stage"));
            InvokePanel(panel, "Begin");
        }
        else
        {
            Tap(Field<Button>(menu, "_descend"));
        }

        Assert.That(pending.IsSet, Is.True);
        Assert.That(pending.ModeId, Is.EqualTo(mode));
        Assert.That(pending.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(pending.Snapshot.HasValue, Is.EqualTo(accelerated),
            "Only the development route should enter with a restore snapshot.");
        int seed = pending.Seed;

        yield return WaitFor(RunReady, $"{place} stage {stage} to start");

        var run = Object.FindAnyObjectByType<RunScope>().Container;
        RunState state = run.Resolve<RunSession>().State;
        Assert.That(state.ModeId, Is.EqualTo(mode));
        Assert.That(state.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(state.StageIndex, Is.EqualTo(stage));
        Assert.That(state.IsFreePick, Is.True, "The campaigns use banked skill points.");
        Assert.That(state.Level, Is.EqualTo(level));
        Assert.That(state.Xp, Is.Zero);
        Assert.That(state.PendingLevelUps, Is.EqualTo(points));
        Assert.That(state.SkillPoints, Is.EqualTo(points));
        Assert.That(state.TakenNodeIds, Is.Empty);
        Assert.That(pending.IsSet, Is.False);
        AssertOriginalHound(run, state);

        yield return WaitFor(() => !run.Resolve<SaveWriter>().IsWriting, "the opening checkpoint write");
        var read = root.Resolve<ISaveStore>().LoadRun();
        yield return WaitFor(() => read.IsCompleted, "the opening checkpoint read");
        SaveRead<RunSnapshot> saved = read.GetAwaiter().GetResult();
        Assert.That(saved.HasValue, Is.True, "The start did not write a checkpoint.");
        Assert.That(saved.Value.ModeId, Is.EqualTo(mode));
        Assert.That(saved.Value.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(saved.Value.StageIndex, Is.EqualTo(stage));
        Assert.That(saved.Value.Seed, Is.EqualTo(seed));
        Assert.That(saved.Value.Level, Is.EqualTo(level));
        Assert.That(saved.Value.PendingLevelUps, Is.EqualTo(points));
        Assert.That(saved.Value.TakenNodeIds, Is.Empty);
        SavedRun mirror = root.Resolve<SavedRun>();
        Assert.That(mirror.IsPresent, Is.True, "The ordinary SaveWriter did not expose Continue.");
        Assert.That(mirror.Value.WrittenAt, Is.EqualTo(saved.Value.WrittenAt));
        Assert.That(mirror.Value.Seed, Is.EqualTo(seed));

        if (accelerated)
        {
            var hud = Object.FindAnyObjectByType<HudPresenter>();
            var tree = Field<TreeViewPresenter>(hud, "_treeScreen");
            Assert.That(tree.IsOpen, Is.False);
            Tap(Field<Button>(hud, "_starButton"));
            Assert.That(tree.IsOpen, Is.True, "The level star did not open the banked-points tree.");
            Assert.That(run.Resolve<RunPause>().Holder, Is.EqualTo(PauseReason.Tree));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(state.SkillPoints, Is.EqualTo(29));
            Tap(Field<Button>(tree, "_close"));
            Assert.That(tree.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }

    private static void OpenTab(MenuPresenter menu, Tab tab)
    {
        var bar = Field<TabBar>(menu, "_tabs");
        Tap(Field<Button[]>(bar, "_tabs")[(int)tab]);
        Assert.That(bar.Current, Is.EqualTo(tab));
    }

    private static PlaceCardView Place(MenuPresenter menu, ContentId mode) =>
        Field<PlaceList>(menu, "_places").Cards.Single(card => card.Id == mode);

    // IMGUI calls these handlers directly. The real panel builds the snapshot and loads the scene.
    private static object InvokePanel(TestStartPanel panel, string name, params object[] args)
    {
        MethodInfo method = typeof(TestStartPanel).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"The development panel has no {name} handler.");
        return method.Invoke(panel, args);
    }

    private static void AssertOriginalHound(IObjectResolver run, RunState state)
    {
        PropertyInfo property = typeof(RunState).GetProperty("Pets", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(property, Is.Not.Null);
        var pets = (PetSystem)property.GetValue(state);
        Assert.That(pets, Is.Not.Null);
        Assert.That(pets.Pets.Length, Is.EqualTo(1));
        Assert.That(pets.Pets[0].Kind, Is.EqualTo(PetKind.Hound));
        Assert.That(state.Character.Pet.Id, Is.EqualTo(new ContentId("pet.hound")));
        Assert.That(run.Resolve<PetViews>().Active.Single().Id, Is.EqualTo(pets.Pets[0].Id));
    }
}
