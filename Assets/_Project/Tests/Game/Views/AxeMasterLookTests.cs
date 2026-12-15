using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Fakes;
using UnityEngine;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;
using Object = UnityEngine.Object;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

public sealed class AxeMasterLookTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly ContentId Master = new("path.axe-master");
    private static readonly ContentId Pack = new("path.packleader");
    private static readonly ContentId Hurl = new("skill.axe-master.hurl");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Rhythm = new("status.battle-rhythm");
    private static readonly ContentId StormStatus = new("status.axe-storm");
    private static readonly ContentId Poison = new("status.poisoned");

    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private RunSession _run;
    private ContentCatalog _catalog;
    private GameObject _root;
    private GameObject _body;
    private AxeViews _views;
    private PathLookView _look;
    private BeastmasterAnimatorView _motion;
    private MeshRenderer[] _hands;
    private PlayerCombat _combat;
    private AxeSystem _axes;
    private WorldSnapshot _world;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        _catalog = _boot.Resolve<ContentCatalog>();
        var seed = new SeededRandom(7);
        var clock = new FixedClock(DateTimeOffset.UnixEpoch);
        _run = new RunSession(_catalog, seed, _hub, new RecordingIntents(),
            new RunRecorder(seed, clock, _hub), 64, 28, 8);
        _root = new GameObject("Axe Master look");
        _body = Object.Instantiate(Load<CharacterDefinition>("Data/Characters/Beastmaster.asset").ToLook().Body,
            _root.transform);
        _look = _body.GetComponent<PathLookView>();
        _motion = _body.GetComponent<BeastmasterAnimatorView>();
        typeof(BeastmasterAnimatorView).GetMethod("Awake", Private).Invoke(_motion, null);
        _motion.Construct(_hub, _catalog);
        _body.GetComponent<AxeSpinView>().Construct(_run);
        _hands = _body.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "axe_1handed").ToArray();
        Assert.That(_hands, Has.Length.EqualTo(2));
        _views = new AxeViews(_hub, Load<AxeView>("Prefabs/Projectiles/Axe.prefab"), _root.transform,
            () => _run.State.InFlightAxes, () => _run.State.HurlFlight);
        _look.Construct(_hub, _run, null, axes: _views);
    }

    [TearDown]
    public void TearDown()
    {
        _run?.End();
        _views?.Dispose();
        Object.DestroyImmediate(_root);
        _hub?.Dispose();
        _boot?.Dispose();
    }

    [TestCase("path.axe-master", true)]
    [TestCase("path.packleader", false)]
    public void RealHandsAndLiveFlight_PickUpOnlyTheirOwnPathLook(string path, bool edged)
    {
        Start(Array.Empty<ContentId>());
        Material[][] plainHands = _hands.Select(h => h.sharedMaterials).ToArray();
        Material[] plainFlight = Load<AxeView>("Prefabs/Projectiles/Axe.prefab")
            .GetComponentInChildren<MeshRenderer>(true).sharedMaterials;
        Throw();
        Assert.That(_look.Look, Is.Null);
        Assert.That(_hands.All(h => !h.gameObject.activeSelf), Is.True);
        Assert.That(ActiveAxes().All(a => a.GetComponentInChildren<MeshRenderer>().sharedMaterials.SequenceEqual(plainFlight)),
            Is.True, "Unchosen flight keeps the projectile prefab's materials.");

        var pathId = new ContentId(path);
        _run.ChoosePath(pathId);
        var asset = Load<PathDefinition>(edged ? "Data/Paths/AxeMaster.asset" : "Data/Paths/Packleader.asset");
        Assert.That(_look.Look, Is.SameAs(asset.Look));
        Assert.That(_look.IsShimmering, Is.True);
        MeshRenderer[] flying = ActiveAxes().Select(a => a.GetComponentInChildren<MeshRenderer>()).ToArray();
        if (edged)
        {
            foreach (var renderer in _hands.Concat(flying))
                AssertEdge(renderer);
        }
        else
        {
            for (int i = 0; i < _hands.Length; i++)
                Assert.That(_hands[i].sharedMaterials, Is.EqualTo(plainHands[i]));
            Assert.That(flying.All(r => r.sharedMaterials.SequenceEqual(plainFlight)), Is.True);
        }
        foreach (AxeView axe in ActiveAxes())
        {
            TrailRenderer trail = axe.GetComponentsInChildren<TrailRenderer>().Single(t => t.emitting);
            Assert.That(trail.startColor, Is.EqualTo(Palette.Player));
            Assert.That(trail == axe.GetComponent<TrailRenderer>(), Is.EqualTo(!edged));
            if (edged)
            {
                Assert.That(trail.sharedMaterial, Is.SameAs(asset.Look.AxeSpinTrail));
                Assert.That(trail.time, Is.InRange(0.05f, 0.15f));
            }
        }
    }

    [Test]
    public void RankedStart_DressesTheHeldPairWithoutTheChoiceFlourish()
    {
        Start(Ranks(Master));
        Assert.That(_run.State.TakenNodeCount, Is.EqualTo(20));
        Assert.That(_run.State.PathId, Is.EqualTo(Master));
        Assert.That(_look.IsShimmering, Is.False);
        Assert.That(_hands.All(h => h.gameObject.activeInHierarchy), Is.True);
        foreach (MeshRenderer hand in _hands)
            AssertEdge(hand);
        Assert.That(ActiveAxes(), Is.Empty);
    }

    [TestCase(AxePass.Out)]
    [TestCase(AxePass.Hover)]
    [TestCase(AxePass.Back)]
    public void WhirlingAxes_RecallsEitherHandFromEveryFlightPass(AxePass pass)
    {
        Start(Ranks(Master));
        Throw();
        Step(0.02f);
        for (int tick = 0; tick < 40 && !_run.State.InFlightAxes.ToArray().All(a => a.Pass == pass); tick++)
            Step(0.04f);
        Assert.That(_run.State.InFlightAxes.ToArray().Select(a => a.Pass), Is.EqualTo(new[] { pass, pass }));
        Assert.That(_hands.All(h => !h.gameObject.activeSelf), Is.True);

        _run.CastSkillNow(Whirl);
        Step(0.05f);
        Assert.That(_run.State.WhirlingAxes.IsActive, Is.True);
        Assert.That(ActiveAxes(), Is.Empty);
        Assert.That(_hands.All(h => h.gameObject.activeSelf), Is.True);
        Assert.That(_body.GetComponentsInChildren<TrailRenderer>().All(t => t.emitting), Is.True);
    }

    [Test]
    public void StormAndHurl_KeepTheirReadingsThroughHeavyCoverTurnAndRecall()
    {
        Start(Ranks(Master));
        var row = Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab"), _root.transform)
            .GetComponentInChildren<StatusRow>(true);
        row.Construct(_run, new TableLocalizer(Load<LocalizationTable>("Data/Localisation/English.asset")));

        TrailRenderer[] streaks = _body.GetComponentsInChildren<TrailRenderer>(true);
        Assert.That(streaks, Has.Length.EqualTo(2));
        _run.CastSkillNow(Storm);
        for (int pair = 1; pair <= 3; pair++)
        {
            Throw();
            Step(0.04f);
            Assert.That(streaks.All(t => t.emitting && t.time < 0.1f), Is.True);
            Assert.That(streaks.Select(t => t.startWidth), Is.All.EqualTo(pair == 3 ? 0.21f : 0.15f));
            if (pair < 3)
            {
                for (int step = 0; step < 20 && !_run.State.InFlightAxes.IsEmpty; step++)
                    Step(0.1f);
                Assert.That(_hands.All(h => h.gameObject.activeSelf), Is.True);
            }
        }

        var foes = Read<EnemySystem>(_run.State, "Enemies");
        ContentId frog = new("enemy.frog");
        foes.Spawn(frog, Point.UnitZ * 5f);
        var victim = foes.Spawn(frog, Point.UnitX * 5f);
        Assert.That(_axes.HitResolver.Resolve(AxeHitKind.Additional, victim.Id, 999f, _run.State.Time,
            _combat, foes).Killed, Is.True);
        Read<StatusBoard>(_run.State, "Status").Post(Poison, false, 12f, 2);
        _run.CastSkillNow(Hurl);
        Step(0.02f);
        var hurl = _root.GetComponentInChildren<HurlView>();
        Assert.That(hurl, Is.Not.Null);
        Assert.That(hurl.transform.position, Is.EqualTo(_run.State.HurlFlight.Position.ToUnity()));
        AxeView[] heavy = ActiveAxes();
        Assert.That(heavy, Has.Length.EqualTo(2));
        Assert.That(heavy.Select(a => a.transform.GetChild(0).localScale.x), Is.All.EqualTo(1.4f));
        Assert.That(hurl.transform.GetChild(0).localScale.x, Is.GreaterThan(1.4f));
        Assert.That(heavy.Any(a => a.transform.position == hurl.transform.position), Is.False);
        Assert.That(_hands.All(h => !h.gameObject.activeSelf), Is.True);

        int first = _run.State.InFlightAxes[0].Id;
        float side = _run.State.InFlightAxes[0].TurnPoint.X;
        _world.TraceCover = (from, to) => side * to.X > 0f ? Point.Lerp(from, to, 0.5f) : null;
        Step(0.04f);
        _world.TraceCover = null;
        AxeView hovering = heavy.Single(a => a.Id == first);
        Point turn = _run.State.InFlightAxes[0].TurnPoint;
        Assert.That(_run.State.InFlightAxes[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_run.State.InFlightAxes[1].Pass, Is.EqualTo(AxePass.Out));
        Assert.That(streaks.Count(t => t.emitting), Is.EqualTo(1));
        Quaternion spin = hovering.transform.GetChild(0).localRotation;
        Step(0.12f);
        Assert.That(hovering.transform.position, Is.EqualTo(turn.ToUnity()));
        Assert.That(hovering.transform.GetChild(0).localRotation, Is.Not.EqualTo(spin));
        Assert.That(hovering.transform.GetChild(0).localScale.x, Is.EqualTo(1.4f));
        DrawStatuses(row);
        Assert.That(row.Icon(FindStatus(Rhythm)).sprite.name, Is.EqualTo("Icon_BattleRhythm"));
        Assert.That(row.Stacks(FindStatus(Rhythm)).text, Is.EqualTo("\u00d71"));
        Assert.That(row.Icon(FindStatus(StormStatus)).sprite.name, Is.EqualTo("Icon_AxeStorm"));
        Assert.That(row.Stacks(FindStatus(StormStatus)).enabled, Is.False);
        Assert.That(row.Rim(FindStatus(Poison)).color, Is.EqualTo(StatusRow.DebuffRim));

        Step(0.4f);
        Assert.That(_run.State.InFlightAxes.ToArray().Single(a => a.Id == first).Pass, Is.EqualTo(AxePass.Back));
        _run.CastSkillNow(Whirl);
        _world.PlayerPosition = Point.UnitX;
        _body.transform.position = _world.PlayerPosition.ToUnity();
        Step(0.08f);
        Assert.That(ActiveAxes(), Is.Empty);
        Assert.That(_hands.All(h => h.gameObject.activeSelf), Is.True);
        Assert.That(hurl.gameObject.activeSelf, Is.True, "Recall leaves the independent Hurl flight alive.");
        Assert.That(streaks.All(t => t.emitting), Is.True);
        Vector3 centre = (streaks[0].transform.position + streaks[1].transform.position) / 2f;
        Assert.That(Vector3.Distance(centre, _body.transform.position + 0.7f * Vector3.up), Is.LessThan(0.001f));
        Step(1.6f);
        Assert.That(_run.State.WhirlingAxes.IsActive, Is.False);
        Throw();
        Step(0.02f);
        Assert.That(ActiveAxes().Select(a => a.transform.GetChild(0).localScale), Is.All.EqualTo(Vector3.one));

        Step(2f);
        DrawStatuses(row);
        Assert.That(FindStatus(Rhythm), Is.EqualTo(-1));
        Assert.That(row.IsShown(FindStatus(StormStatus)), Is.True);
        Step(5f);
        DrawStatuses(row);
        Assert.That(_run.State.AxeStorm.Active, Is.False);
        Assert.That(streaks.All(t => !t.emitting && t.positionCount == 0), Is.True);
        Assert.That(row.IsShown(1), Is.False);
        Assert.That(row.Timer(1).text, Is.Empty);
        Assert.That(row.Stacks(FindStatus(Poison)).text, Is.EqualTo("2"));
    }

    private void Start(ContentId[] ranks)
    {
        ContentId mode = new("mode.jungle");
        ContentId hero = new("character.beastmaster");
        var snapshot = new RunSnapshot(RunSnapshot.CurrentVersion, mode, hero, 7, 1,
            new SeededRandom(7).Capture(), 100f, 0f, 0f, DateTimeOffset.UnixEpoch, 30, 0f,
            29 - ranks.Length, ranks, new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        _run.Start(new RunConfig(mode, hero, 7, 1, SpawnPlan.Empty, snapshot));
        _combat = Read<PlayerCombat>(_run.State, "Combat");
        _axes = Read<AxeSystem>(_combat, "Axes");
        foreach (ContentId skill in new[] { Hurl, Storm, Whirl })
        {
            if (ranks.Contains(skill))
                _run.SetAutoCast(skill, false);
        }
        _world = new WorldSnapshot(64) { SpawnPoints = new[] { Point.UnitZ * 20f } };
        Step(StageFlow.ArrivalTime);
    }

    private void Throw() => Assert.That(_axes.TryThrowPair(_world.PlayerPosition, Point.UnitZ, 0f, _run.State.Time),
        Is.EqualTo(2));

    private void Step(float seconds)
    {
        _world.Dt = seconds;
        _run.Tick(_world);
        _views.Draw(seconds);
        typeof(BeastmasterAnimatorView).GetMethod("Update", Private).Invoke(_motion, null);
        typeof(BeastmasterAnimatorView).GetMethod("LateUpdate", Private).Invoke(_motion, null);
    }

    private AxeView[] ActiveAxes() => _root.GetComponentsInChildren<AxeView>();

    private ContentId[] Ranks(ContentId path) => _catalog.Path(path).Skills
        .SelectMany(row => Enumerable.Range(1, row.Ranks.TierCount).SelectMany(rank => row.Ranks.Tier(rank))).ToArray();

    private static T Read<T>(object source, string member) =>
        (T)source.GetType().GetProperty(member, Private).GetValue(source);

    private static void AssertEdge(MeshRenderer renderer)
    {
        var edge = Load<Material>("Materials/Characters/M_AxeMasterEdge.mat");
        Assert.That(renderer.sharedMaterials[1], Is.SameAs(edge));
        Assert.That((Color32)edge.GetColor("_BaseColor"), Is.EqualTo((Color32)Palette.Player));
        Assert.That(renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount, Is.EqualTo(2));
    }

    private int FindStatus(ContentId id)
    {
        for (int i = 0; i < _run.State.StatusCount; i++)
        {
            if (_run.State.StatusAt(i).Id == id)
                return i;
        }
        return -1;
    }

    private void DrawStatuses(StatusRow row)
    {
        for (int i = 0; i < _run.State.StatusCount; i++)
        {
            StatusEntry entry = _run.State.StatusAt(i);
            row.Draw(i, entry);
            Assert.That(row.Sweep(i).fillAmount, Is.EqualTo(entry.Fraction).Within(0.001f));
        }
        row.HideFrom(_run.State.StatusCount);
    }
}
