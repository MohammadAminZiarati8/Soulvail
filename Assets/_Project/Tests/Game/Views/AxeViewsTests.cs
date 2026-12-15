using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;
using Point = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Views;

[Category("AxeMasterLook")]
public sealed class AxeViewsTests
{
    private const string Root = "Assets/_Project/";
    private GameObject _parent;
    private DomainEventHub _hub;
    private PlayerStats _stats;
    private AxeSystem _axes;
    private AxeViews _views;
    private PathLook Look => AssetDatabase.LoadAssetAtPath<PathLook>(Root + "Data/Paths/AxeMasterLook.asset");

    [SetUp]
    public void SetUp()
    {
        _parent = new GameObject("Axe views test");
        _hub = new DomainEventHub();
        var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var combat = new PlayerCombat(character, _hub, new IntentBuffer(), 1);
        var motor = new PlayerMotor(character.Movement, Point.UnitZ);
        _stats = new PlayerStats(combat, motor, new LevelTracker(new XpCurve(1f, 1f, 1f), _hub));
        _axes = new AxeSystem(_hub, _stats, character.Weapon);
        var prefab = AssetDatabase.LoadAssetAtPath<AxeView>(Root + "Prefabs/Projectiles/Axe.prefab");
        Assert.That(prefab, Is.Not.Null);
        _views = new AxeViews(_hub, prefab, _parent.transform, () => _axes.InFlight);
    }

    [TearDown]
    public void TearDown()
    {
        _views?.Dispose();
        _hub.Dispose();
        Object.DestroyImmediate(_parent);
    }

    [Test]
    public void Thrown_SpawnsOneView_AtCorePosition()
    {
        AxeView view = Throw();
        _axes.Tick(0.1f, 0.1f, Point.Zero, null, null, null);
        _views.Draw(0.1f);
        Assert.That(view.transform.position, Is.EqualTo(_axes.InFlight[0].Position.ToUnity()));
        Assert.That(_parent.GetComponentsInChildren<AxeView>(), Has.Length.EqualTo(1));
    }

    [Test]
    public void Caught_ReturnsToPool()
    {
        AxeView view = Throw();
        _axes.Tick(1f, 1f, Point.Zero, null, null, null);
        _axes.Tick(1f, 2f, new Point(1f, 0f, 1f), null, null, null);
        Assert.That(view.gameObject.activeSelf, Is.False);
        Assert.That(Throw(), Is.SameAs(view));
    }

    [Test]
    public void StageChange_ClearsAll()
    {
        Throw();
        _hub.Publish(new StageTransitionStarted(1, 0.5f));
        Assert.That(_parent.GetComponentsInChildren<AxeView>(), Is.Empty);
        Assert.That(_parent.GetComponentsInChildren<AxeView>(true), Has.Length.EqualTo(AxeSystem.Capacity));
    }

    [Test]
    public void Trail_IsPlayerCyan()
    {
        AxeView view = Throw();
        var trail = view.GetComponent<TrailRenderer>();
        Assert.That(trail.startColor, Is.EqualTo(Palette.Player));
        _hub.Publish(new AxeTurned(view.Id, _axes.InFlight[0].Position));
        Assert.That(trail.startColor, Is.EqualTo(Palette.Wind));
        _views.Draw(0.11f);
        Assert.That(trail.startColor, Is.EqualTo(Palette.Player));
    }

    [Test]
    public void HeavyPair_CoverAndRangeHoverIndependently_ThenReuseAtNormalScale()
    {
        _views.Apply(Look);
        _stats.SplitterEvery.Base = 1f;
        _stats.LongArcHoverSeconds.Base = 0.3f;
        _stats.LongArcHoverHits.Base = 1f;
        Assert.That(_axes.TryThrowPair(Point.Zero, Point.UnitZ, 0f, 0f), Is.EqualTo(2));
        AxeView[] pair = _parent.GetComponentsInChildren<AxeView>();
        Assert.That(pair, Has.Length.EqualTo(2));
        Transform first = pair[0].transform.GetChild(0);
        Transform second = pair[1].transform.GetChild(0);
        Vector3 heavy = first.localScale;
        Assert.That(heavy.x, Is.GreaterThan(1f));
        Assert.That(second.localScale, Is.EqualTo(heavy));
        float side = _axes.InFlight[0].TurnPoint.X;
        _axes.Tick(0.2f, 0.2f, Point.Zero, null, null, (from, to) => side * to.X > 0f ? to * 0.5f : null);
        _views.Draw(0.2f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_axes.InFlight[1].Pass, Is.EqualTo(AxePass.Out));
        Vector3 cover = _axes.InFlight[0].TurnPoint.ToUnity();
        Assert.That(cover.magnitude, Is.EqualTo(1.4f).Within(0.001f));
        Assert.That(pair[0].transform.position, Is.EqualTo(cover));
        Quaternion spin = first.localRotation;
        Vector3 tip = first.GetComponentInChildren<TrailRenderer>().transform.position;
        _axes.Tick(0.1f, 0.3f, Point.Zero, null, null, null);
        _views.Draw(0.1f);
        Assert.That(pair[0].transform.position, Is.EqualTo(cover));
        Assert.That(first.localRotation, Is.Not.EqualTo(spin));
        Assert.That(first.GetComponentInChildren<TrailRenderer>().transform.position, Is.Not.EqualTo(tip));
        Assert.That(first.localScale, Is.EqualTo(heavy));
        Assert.That(second.localScale, Is.EqualTo(heavy));

        Point hand = new Point(2f, 0f, -1f);
        _axes.Tick(0.15f, 0.45f, hand, null, null, null);
        _views.Draw(0.15f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Assert.That(pair[0].transform.position, Is.EqualTo(_axes.InFlight[0].Position.ToUnity()));
        Assert.That(pair[0].transform.position, Is.Not.EqualTo(cover));
        Assert.That(first.localScale, Is.EqualTo(heavy));
        _axes.Tick(0.2f, 0.65f, hand, null, null, null);
        _views.Draw(0.2f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(pair[1].transform.position, Is.EqualTo(_axes.InFlight[0].TurnPoint.ToUnity()));
        Assert.That(second.localScale, Is.EqualTo(heavy));
        _axes.Tick(1f, 1.65f, hand, null, null, null);
        AssertReset(pair);

        _stats.SplitterEvery.Base = 3f;
        Assert.That(_axes.TryThrowPair(hand, Point.UnitZ, 0f, 2f), Is.EqualTo(2));
        foreach (AxeView view in pair)
        {
            Assert.That(view.Id, Is.Positive);
            Assert.That(view.transform.GetChild(0).localScale, Is.EqualTo(Vector3.one));
            Assert.That(view.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(Look.AxeMesh));
        }
    }

    [Test]
    public void FlashAndTrails_ResetOnSilentRecallAndStageEvents()
    {
        _views.Apply(Look);
        AxeView[] pool = _parent.GetComponentsInChildren<AxeView>(true);
        for (int i = 0; i < 4; i++)
        {
            AxeView view = Throw();
            Assert.That(view, Is.SameAs(pool[0]));
            Transform pivot = view.transform.GetChild(0);
            var trail = pivot.GetComponentInChildren<TrailRenderer>();
            Assert.That(trail.emitting, Is.True);
            Assert.That(trail.startColor, Is.EqualTo(Palette.Player));
            Assert.That(trail.sharedMaterial, Is.SameAs(Look.AxeSpinTrail));
            Assert.That(trail.time, Is.InRange(0.05f, 0.15f));
            Assert.That(view.GetComponent<TrailRenderer>().emitting, Is.False);
            trail.AddPosition(Vector3.one);
            _hub.Publish(new AxeTurned(view.Id, default));
            _views.Draw(0.01f);
            Assert.That(pivot.localScale.x, Is.GreaterThan(1f));
            Assert.That(trail.startColor, Is.EqualTo(Palette.Wind));
            _axes.Clear();
            if (i == 0)
            {
                _views.Draw(0f);
            }
            else if (i == 1)
            {
                _hub.Publish(new StageCleared(1, default, default));
            }
            else if (i == 2)
            {
                _hub.Publish(new StageTransitionStarted(1, 0.5f));
            }
            else
            {
                _hub.Publish(new StageArrived(2, default));
            }
            AssertReset(new[] { view });
        }
        Assert.That(_parent.GetComponentsInChildren<AxeView>(true), Is.EqualTo(pool));
        Throw();
        _views.Dispose();
        _views = null;
        Assert.That(_parent.GetComponentsInChildren<AxeView>(true), Is.Empty);
        Assert.That(_hub.SubscriberCount<AxeThrown>(), Is.Zero);
        Assert.That(_hub.SubscriberCount<StageCleared>(), Is.Zero);
    }

    private static void AssertReset(AxeView[] views)
    {
        var source = AssetDatabase.LoadAssetAtPath<AxeView>(Root + "Prefabs/Projectiles/Axe.prefab");
        foreach (AxeView view in views)
        {
            Assert.That(view.Id, Is.Zero);
            Assert.That(view.gameObject.activeSelf, Is.False);
            Transform pivot = view.transform.GetChild(0);
            Assert.That(pivot.localScale, Is.EqualTo(Vector3.one));
            Assert.That(pivot.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(pivot.GetComponentInChildren<MeshFilter>(true).sharedMesh,
                Is.SameAs(source.GetComponentInChildren<MeshFilter>(true).sharedMesh));
            Assert.That(pivot.GetComponentInChildren<MeshRenderer>(true).sharedMaterials,
                Is.EqualTo(source.GetComponentInChildren<MeshRenderer>(true).sharedMaterials));
            foreach (TrailRenderer trail in view.GetComponentsInChildren<TrailRenderer>(true))
            {
                Assert.That(trail.emitting, Is.False);
                Assert.That(trail.positionCount, Is.Zero);
                Assert.That(trail.startColor, Is.EqualTo(Palette.Player));
            }
        }
    }

    [Test]
    public void Marked_ShowsGlyph_Unmarked_Hides()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(Root + "Prefabs/Vfx/MarkGlyph.prefab");
        Assert.That(prefab, Is.Not.Null);
        var body = new GameObject("Enemy");
        body.transform.SetParent(_parent.transform);
        var collider = body.AddComponent<CapsuleCollider>();
        var enemy = body.AddComponent<EnemyView>();
        var statuses = new EnemyStatuses();
        using var glyphs = new MarkGlyphViews(_hub, prefab, _parent.transform, _parent.transform,
            id => id == 1 ? enemy : null, prewarm: 1);

        _hub.Publish(new EnemyStatusChanged(1, statuses.Marked, 4f, 1));
        _hub.Publish(new EnemyStatusChanged(1, statuses.Marked, 4f, 1));
        _hub.Publish(new EnemyStatusChanged(1, statuses.Stunned, 1f, 1));
        SpriteRenderer[] visible = _parent.GetComponentsInChildren<SpriteRenderer>();
        Assert.That(visible, Has.Length.EqualTo(1));
        Assert.That(visible[0].color, Is.EqualTo(Palette.Player));
        Assert.That(visible[0].transform.position.y, Is.GreaterThan(collider.bounds.max.y));

        _hub.Publish(new EnemyStatusChanged(1, statuses.Marked, 0f, 1));
        Assert.That(_parent.GetComponentsInChildren<SpriteRenderer>(), Is.Empty);
    }

    [Test]
    public void Icon_MarkedInStatusIconBook()
    {
        var book = AssetDatabase.LoadAssetAtPath<StatusIconBook>(Root + "Data/StatusIconBook.asset");
        Sprite icon = book.For(new ContentId(EnemyStatuses.MarkedKey));
        Assert.That(icon, Is.Not.Null);
        Assert.That(AssetDatabase.GetAssetPath(icon), Is.EqualTo(Root + "Art/UI/Icons/Status_Marked.png"));
    }

    private AxeView Throw()
    {
        // Zero damage isolates presentation from enemy hit resolution while core flies and catches.
        Assert.That(_axes.TryThrow(new Point(1f, 0f, 1f), Point.UnitZ, 0f, 0f), Is.True);
        AxeView[] active = _parent.GetComponentsInChildren<AxeView>();
        Assert.That(active, Has.Length.EqualTo(1));
        Assert.That(active[0].transform.position, Is.EqualTo(_axes.InFlight[0].Position.ToUnity()));
        return active[0];
    }
}
