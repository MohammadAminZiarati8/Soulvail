using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG5Tests
{
    [TestCase(432, 240)]
    [TestCase(456, 252)]
    [TestCase(480, 280)]
    [TestCase(600, 320)]
    [TestCase(914, 411)]
    public void RidePlusSixNeverOverlap(int width, int height)
    {
        for (int count = 1; count <= 6; count++)
        {
            var c = new HudLayout.SkillCorner(new Vector2(width, height), count, true);
            var boxes = new List<Rect>();
            Add(c.Roll, c.RollSize);
            Add(c.Ride, c.ActiveSize);
            for (int i = 0; i < count; ++i)
                Add(c.ArcCentreDp(i), c.ActiveSize);
            for (int i = 0; i < 11; ++i)
                Add(c.PassiveCentreDp(i), c.PassiveSize);
            Assert.That(c.ActiveSize, Is.GreaterThanOrEqualTo(48));

            void Add(Vector2 centre, float side)
            {
                var rect = new Rect(centre - Vector2.one * side / 2, Vector2.one * side);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-width * .55f));
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(0f));
                Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(height - HudLayout.BossTopDp - BossBarView.HeightDp));
                foreach (var other in boxes)
                    Assert.That(rect.Overlaps(other), Is.False, $"{rect} vs {other}");
                boxes.Add(rect);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void OnlyOnePointerAndOneRequestPerPhase(bool mouse)
    {
        using var boot = Boot();
        using var hub = new DomainEventHub();
        using var pause = new RunPause();
        var catalog = boot.Resolve<ContentCatalog>();
        var run = StartRun(catalog, hub, Load<CharacterDefinition>("Data/Characters/Beastmaster.asset"), 30);
        var pets = (PetSystem)typeof(RunState).GetProperty("Pets", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(run.State);
        var input = new SkillArcInput(run, run, pause: pause);
        var hud = Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab"));
        var events = new GameObject("Events", typeof(EventSystem));
        try
        {
            var arc = hud.GetComponentInChildren<SkillArc>(true);
            arc.Construct(run, catalog, boot.Resolve<SkillIconBook>(), boot.Resolve<CharacterLookBook>(),
                input, boot.Resolve<ILocalizer>());
            Assert.That(hud.GetComponentInChildren<RideControl>(true), Is.Null);
            var snapshot = new WorldSnapshot(64)
            {
                Dt = 0.1f,
                SpawnPoints = new[]
            {
                new System.Numerics.Vector3(12, 0, 0), new System.Numerics.Vector3(-12, 0, 0),
                new System.Numerics.Vector3(0, 0, 12)
            }
            };
            for (int i = 0; i < 50 && !pets.CanUseBond; ++i)
                run.Tick(snapshot);
            Assert.That(pets.CanUseBond, Is.True);
            Assert.That(pets.TryBeginApex(run.State.Time, 8), Is.True);
            arc.Refresh();
            var ride = hud.GetComponentInChildren<RideControl>();
            var a = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = mouse ? -1 : 7 };
            var b = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 8 };
            ride.OnPointerDown(a);
            ride.OnPointerDown(b);
            ride.OnPointerUp(b);
            input.Poll();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
            ride.OnPointerUp(a);
            pause.Pause(PauseReason.Menu);
            pause.Resume(PauseReason.Menu);
            input.Poll();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
            Tap();
            Tap();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
            input.Poll();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.Calling));
            ride.OnPointerDown(a);
            ride.OnPointerExit(a);
            ride.OnPointerUp(a);
            input.Poll();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.Calling));
            Tap();
            input.Poll();
            Assert.That(run.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
            Assert.That(run.State.ApexRemaining, Is.EqualTo(8).Within(.0001f));
            Assert.That(run.State.ManualSlotCount, Is.Zero);

            void Tap()
            {
                ride.OnPointerDown(a);
                ride.OnPointerUp(a);
            }
        }
        finally
        {
            Object.DestroyImmediate(events);
            Object.DestroyImmediate(hud);
        }
    }
}
