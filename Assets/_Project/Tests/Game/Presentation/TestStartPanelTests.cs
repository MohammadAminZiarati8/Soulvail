using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using UnityEditor;
using UnityEngine;

namespace Soulvail.Tests.Game.Presentation;

[TestFixture]
public sealed class TestStartPanelTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly ContentId Jungle = new("mode.jungle");
    private static readonly ContentId Sunscar = new("mode.sunscar");
    private static readonly ContentId Ranger = new("character.ranger");
    private static readonly ContentId Beastmaster = new("character.beastmaster");

    private ContentCatalog _catalog;
    private GameObject _root;
    private MenuPresenter _menu;
    private TestStartPanel _panel;
    private ProfileStore _profiles;
    private PendingRun _pending;
    private RecordingLoader _loader;

    [OneTimeSetUp]
    public void LoadBootCatalog()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Composition/BootScope.prefab");
        using var boot = new SerializedObject(prefab.GetComponent<BootScope>());
        _catalog = new ContentCatalog(
            Definitions<CharacterDefinition>(boot, "_classSelect").Select(hero => hero.ToSpec()).ToArray(),
            Definitions<EnemyDefinition>(boot, "_enemies").Select(enemy => enemy.ToSpec()).ToArray(),
            Definitions<ModeDefinition>(boot, "_modes").Select(mode => mode.ToSpec()).ToArray(),
            bosses: Definitions<BossDefinition>(boot, "_bosses").Select(boss => boss.ToSpec()).ToArray());
    }

    [SetUp]
    public void InjectBeforeMenuDraws()
    {
        _profiles = new ProfileStore(new InMemorySaveStore());
        _pending = new PendingRun();
        _loader = new RecordingLoader();
        _root = new GameObject("Test start");
        _root.SetActive(false);
        _menu = _root.AddComponent<MenuPresenter>();
        _panel = _root.AddComponent<TestStartPanel>();
        _panel.Construct(_pending, _loader, _catalog, _menu, _profiles);
        _menu.Construct(_pending, new SavedRun(), _loader, new DictionaryLocalizer(), _catalog, _profiles);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    [Test]
    public void ArenaFirst_MenuAndBothArrowDirectionsSkipItAndPreserveStageOrder()
    {
        ModeSpec arena = _catalog.Mode(ArenaSnapshot.Mode);
        var catalog = new ContentCatalog(_catalog.Characters, _catalog.Enemies,
            new[] { arena }.Concat(_catalog.Modes.Where(mode => mode.UsesStages)).ToArray(), bosses: _catalog.Bosses);
        var listed = new ContentId[2];
        Assert.That(PlaceUnlocks.Listed(catalog, listed), Is.EqualTo(2));
        Assert.That(listed, Is.EqualTo(new[] { Jungle, Sunscar }));
        var profile = PlayerProfile.Default.WithSelection(Ranger, arena.Id);
        Assert.That(MenuPresenter.PickedMode(catalog, profile), Is.EqualTo(Jungle));
        var emptyArena = ArenaFixture.Mode();
        var hidden = new ContentCatalog(_catalog.Characters,
            modes: new[] { emptyArena, _catalog.Mode(new ContentId("mode.descent")) });
        Assert.That(MenuPresenter.PickedMode(hidden, profile).Value, Is.EqualTo("mode.descent"));
        Assert.Throws<System.InvalidOperationException>(() => MenuPresenter.PickedMode(
            new ContentCatalog(_catalog.Characters, modes: new[] { emptyArena }), profile));

        _menu.Construct(_pending, new SavedRun(), _loader, new DictionaryLocalizer(), catalog, _profiles);
        _panel.Construct(_pending, _loader, catalog, _menu, _profiles);
        Draw(profile);
        Assert.That(Selection(catalog), Is.EqualTo(Jungle));
        _profiles.Pick(Ranger, Jungle);
        typeof(MenuPresenter).GetMethod("OnPlaceTapped", Private).Invoke(_menu, new object[] { arena.Id });
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Invoke("CyclePlace", -1);
        Assert.That(Selection(catalog), Is.EqualTo(Sunscar));
        Invoke("CyclePlace", 1);
        Assert.That(Selection(catalog), Is.EqualTo(Jungle));
        Invoke("Begin");
        Assert.That(_pending.ModeId, Is.EqualTo(Jungle));
        Assert.That(_loader.Loads, Is.EqualTo(new[] { SceneLoader.Run }));
    }

    [Test]
    public void BeforeFirstDraw_WaitsForResolvedPicksThenFollowsSunscar()
    {
        Assert.That(Invoke("SyncSelection"), Is.False);
        Invoke("Begin");
        Assert.That(_pending.IsSet, Is.False);
        Assert.That(_loader.Loads, Is.Empty);

        Draw(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Sunscar));
        Assert.That(_catalog.Modes[0].Id, Is.Not.EqualTo(Sunscar));
        Assert.That(ShownPlace(), Is.EqualTo(Sunscar));
        Invoke("StepStage", 5);

        _profiles.Pick(Ranger, Jungle);
        _menu.Draw();
        Assert.That(ShownPlace(), Is.EqualTo(Jungle));
        Invoke("Begin");
        Assert.That(_pending.Snapshot.Value.StageIndex, Is.EqualTo(15));
        Assert.That(_pending.ModeId, Is.EqualTo(Jungle));
    }

    [Test]
    public void PlaceArrow_OverridesRepaintsAndStageEditsButUsesLatestOwnedHero()
    {
        Draw(PlayerProfile.Default.WithUnlocked(new[] { Beastmaster }).WithSelection(Ranger, Jungle));
        Invoke("CyclePlace", -1);
        Assert.That(ShownPlace(), Is.EqualTo(Sunscar));
        Invoke("StepStage", -1);
        _profiles.Pick(Beastmaster, Jungle);
        _menu.Draw();
        Assert.That(ShownPlace(), Is.EqualTo(Sunscar));
        Invoke("Begin");

        Assert.That(_pending.ModeId, Is.EqualTo(Sunscar));
        Assert.That(_pending.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(_pending.Snapshot.Value.StageIndex, Is.EqualTo(9));
        Assert.That(_profiles.Current.SelectedModeId, Is.EqualTo(Jungle));
        Assert.That(_menu.SelectedMode, Is.EqualTo(Jungle));
    }

    [Test]
    public void ExplicitPlace_RemainsSelectedWhenMenuChangesCampaign()
    {
        Draw(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Jungle));
        Invoke("CyclePlace", 1);
        ContentId chosen = ShownPlace();
        Assert.That(chosen, Is.Not.EqualTo(Sunscar));

        _profiles.Pick(Ranger, Sunscar);
        _menu.Draw();
        Assert.That(_menu.SelectedMode, Is.EqualTo(Sunscar));
        Assert.That(ShownPlace(), Is.EqualTo(chosen));
        Invoke("Begin");
        Assert.That(_pending.ModeId, Is.EqualTo(chosen));
    }

    [Test]
    public void StageSteps_ClampToTheCurrentPlaceIncludingEndlessAndWrapAround()
    {
        Draw(PlayerProfile.Default.WithFinished(Jungle).WithSelection(Ranger, Sunscar));
        Invoke("StepStage", -5);
        Assert.That(Field("_stage"), Is.EqualTo(5));
        Invoke("StepStage", -5);
        Assert.That(Field("_stage"), Is.EqualTo(1));
        Invoke("StepStage", 1);
        Assert.That(Field("_stage"), Is.EqualTo(2));

        Invoke("CyclePlace", 1);
        Assert.That(ShownPlace(), Is.EqualTo(Jungle));
        Invoke("CyclePlace", 1);
        Assert.That(ShownPlace(), Is.EqualTo(new ContentId("mode.descent")));
        Invoke("StepStage", 1000);
        Assert.That(Field("_stage"), Is.EqualTo(999));
        Invoke("CyclePlace", 1);
        Assert.That(ShownPlace(), Is.EqualTo(Sunscar));
        Assert.That(Field("_stage"), Is.EqualTo(30));
        Invoke("StepStage", 5);
        Assert.That(Field("_stage"), Is.EqualTo(30));
    }

    [Test]
    public void LockedProfilePicks_UseMenusEligibleFallbacks()
    {
        Draw(PlayerProfile.Default.WithSelection(Beastmaster, Sunscar));
        Invoke("Begin");
        Assert.That(_pending.ModeId, Is.EqualTo(Jungle));
        Assert.That(_pending.CharacterId, Is.EqualTo(Ranger));
    }

    [Test]
    public void ExistingReservationBlocksTestStartBeforeAnyProfileEdit()
    {
        Draw(PlayerProfile.Default.WithSelection(Ranger, Jungle));
        _pending.Set(Jungle, Ranger, 17);
        Invoke("Begin");
        Assert.That(_loader.Loads, Is.Empty);
        Assert.That(_pending.Seed, Is.EqualTo(17));
        Assert.That(_profiles.Current.Arena.TestStartSeed, Is.Null);
    }

    [Test]
    public void DisabledPanel_DoesNotStart()
    {
        Draw(PlayerProfile.Default);
        typeof(TestStartPanel).GetField("_on", Private).SetValue(_panel, false);
        Assert.That(_panel.IsShown, Is.False);
        Invoke("Begin");
        Assert.That(_pending.IsSet, Is.False);
        Assert.That(_loader.Loads, Is.Empty);
    }

    [TestCase("mode.jungle")]
    [TestCase("mode.sunscar")]
    public void Stage25_ResumesOnceWithAllEarnedPointsBanked(string mode)
    {
        var place = new ContentId(mode);
        Draw(PlayerProfile.Default.WithFinished(Jungle).WithUnlocked(new[] { Beastmaster })
            .WithSelection(Beastmaster, place));
        Assert.That(ShownPlace(), Is.EqualTo(place));
        Invoke("StepStage", 5);
        Invoke("StepStage", 5);
        Invoke("StepStage", 5);
        Invoke("Begin");
        Invoke("Begin");

        Assert.That(_loader.Loads, Is.EqualTo(new[] { SceneLoader.Run }));
        RunSnapshot snapshot = _pending.Snapshot.Value;
        Assert.That(snapshot.ModeId, Is.EqualTo(place));
        Assert.That(snapshot.CharacterId, Is.EqualTo(Beastmaster));
        Assert.That(snapshot.StageIndex, Is.EqualTo(25));
        Assert.That(snapshot.Random, Is.EqualTo(new SeededRandom(snapshot.Seed).Capture()));
        Assert.That(snapshot.Level, Is.EqualTo(30));
        Assert.That(snapshot.PendingLevelUps, Is.EqualTo(29));
        Assert.That(snapshot.TakenNodeIds, Is.Empty);
    }

    private void Draw(PlayerProfile profile)
    {
        _profiles.Adopt(profile);
        _menu.Draw();
    }

    private ContentId ShownPlace() => Selection(_catalog);

    private ContentId Selection(ContentCatalog catalog)
    {
        Assert.That(Invoke("SyncSelection"), Is.True);
        return catalog.Modes[Field("_modeIndex")].Id;
    }

    private int Field(string name) => (int)typeof(TestStartPanel).GetField(name, Private).GetValue(_panel);

    private object Invoke(string method, params object[] args) =>
        typeof(TestStartPanel).GetMethod(method, Private).Invoke(_panel, args);

    private static IEnumerable<T> Definitions<T>(SerializedObject boot, string field) where T : ScriptableObject
    {
        SerializedProperty rows = boot.FindProperty(field);
        return Enumerable.Range(0, rows.arraySize).Select(i => (T)rows.GetArrayElementAtIndex(i).objectReferenceValue);
    }

    private sealed class RecordingLoader : SceneLoader
    {
        public List<string> Loads { get; } = new();

        public override Task LoadAsync(string sceneName)
        {
            Loads.Add(sceneName);
            return Task.CompletedTask;
        }
    }
}
