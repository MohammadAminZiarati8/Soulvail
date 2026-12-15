using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Content;

[TestFixture]
[Category("AxeMasterCombat")]
public sealed class AxeMasterCombatTests
{
    internal const float Tolerance = 0.001f;

    [Test]
    public void AuthoredActives_StartInAuto_AndCastInLearnOrderWithHalfSecondSpacing()
    {
        using var run = new CombatRun(Vector3.UnitZ, 12f * Vector3.UnitX, -12f * Vector3.UnitX);
        foreach (string active in new[] { "pounce", "hurl", "whirling-axes", "axe-storm" })
            run.Session.CastSkillNow(ActiveId(active));
        Assert.That(run.Casts, Is.Empty);

        run.World.Pets[0].Position = -3.5f * Vector3.UnitZ;
        run.LearnPounce();
        run.Step();
        Assert.That(run.Casts, Is.Empty, "A nearby unmarked enemy cannot trigger Pounce.");
        run.StepUntil(() => run.State.InFlightAxes.Length == 2, 1f);
        Assert.That(run.Events.Of<AxeHit>(), Is.Empty);

        run.At(0, 0.5f * Vector3.UnitZ);
        run.At(1, 2.4f * Vector3.UnitX);
        run.At(2, -2.4f * Vector3.UnitX);
        foreach (string active in new[] { "hurl", "whirling-axes", "axe-storm" })
        {
            run.Learn(active);
            Assert.That(run.State.IsAutoCast(ActiveId(active)), Is.True, active);
        }

        Assert.That(run.State.OwnedActiveCount, Is.EqualTo(4));
        run.Step();
        Assert.That(run.Events.Single<PetPounced>().EnemyId, Is.EqualTo(run.Id(0)));
        Assert.That(run.Casts.Single().Event.SkillId, Is.EqualTo(ActiveId("pounce")));
        for (int i = 1; i < 4; i++)
        {
            float last = run.Casts[^1].Time;
            run.Advance(0.5f - CombatRun.StepSeconds);
            Assert.That(run.Casts, Has.Count.EqualTo(i));
            run.Step();
            Assert.That(run.Casts, Has.Count.EqualTo(i + 1));
            Assert.That(run.Casts[^1].Time - last, Is.EqualTo(0.5f).Within(Tolerance));
        }

        Assert.That(run.Casts.Select(cast => cast.Event.SkillId), Is.EqualTo(
            new[] { "pounce", "hurl", "whirling-axes", "axe-storm" }.Select(ActiveId)));
        Assert.That(run.Casts.All(cast => cast.Event.WasAuto), Is.True);
        Assert.That(run.Intents.PetLeaps, Has.Count.EqualTo(1));
    }

    [TestCase("hurl", 4, 10f, 8f, true)]
    [TestCase("hurl", 4, 10f, 8f, false)]
    [TestCase("whirling-axes", 3, 12f, 9f, true)]
    [TestCase("whirling-axes", 3, 12f, 9f, false)]
    public void ReadyTapBelowAutoCount_AndMidCooldownUpgradePreservesOriginalDeadline(
        string active, int rank, float original, float upgraded, bool auto)
    {
        using var run = new CombatRun(4f * Vector3.UnitZ);
        run.Move(Vector3.Zero);
        run.Learn(active);
        ContentId id = ActiveId(active);
        string other = active == "hurl" ? "whirling-axes" : "hurl";
        run.Learn(other);
        run.Session.SetAutoCast(id, auto);
        run.Step();
        Assert.That(run.Casts, Is.Empty);

        run.Session.CastSkillNow(id);
        Assert.That(run.Casts.Single().Event.WasAuto, Is.False);
        Assert.That(run.Casts[0].Event.Cooldown, Is.EqualTo(original).Within(Tolerance));
        float first = run.State.Time;
        run.Session.CastSkillNow(id);
        run.Learn(active, rank);
        run.Session.SetAutoCast(id, !auto);
        run.Session.SetAutoCast(id, auto);
        Assert.That(run.State.IsAutoCast(ActiveId(other)), Is.True);
        Assert.That(run.State.OwnedActiveCount, Is.EqualTo(2));
        Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(upgraded).Within(Tolerance));

        run.Advance(original - CombatRun.StepSeconds);
        Assert.That(run.State.IsSkillReady(0), Is.False);
        run.Session.CastSkillNow(id);
        Assert.That(run.Casts, Has.Count.EqualTo(1));
        run.Step();
        Assert.That(run.State.IsSkillReady(0), Is.True);
        run.Session.CastSkillNow(id);
        Assert.That(run.Casts[^1].Time - first, Is.EqualTo(original).Within(Tolerance));
        Assert.That(run.Casts[^1].Event.Cooldown, Is.EqualTo(upgraded).Within(Tolerance));
    }

    [Test]
    public void HurlAuto_CountsLiveReachAndPicksTheCrowdOverAnIsolatedFocus()
    {
        using var run = new CombatRun(new Vector3(3, 0, 0), new Vector3(0, 0, 7.5f),
            new Vector3(0, 0, 8.5f), new Vector3(0.5f, 0, 7.5f));
        run.Move(Vector3.Zero);
        run.Learn("hurl");
        run.World.Enemies[3].BehindCover = true;
        run.Session.FocusTarget(run.World.Enemies[0].Position);
        run.Step();
        Assert.That(run.Casts, Is.Empty, "Two eligible, one beyond base reach and one covered.");

        run.Learn("long-arc");
        run.Step();
        Assert.That(run.Casts.Single().Event.WasAuto, Is.True);
        Assert.That(run.State.HurlFlight.TurnPoint, Is.EqualTo(10f * Vector3.UnitZ));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HurlDensityTie_UsesFocusThenDistance(bool focusFarther)
    {
        using var run = new CombatRun(-6f * Vector3.UnitX, 4f * Vector3.UnitZ);
        run.Move(Vector3.Zero);
        run.Learn("hurl");
        if (focusFarther)
            run.Session.FocusTarget(run.World.Enemies[0].Position);
        run.Step();
        run.Session.CastSkillNow(ActiveId("hurl"));
        Assert.That(run.State.HurlFlight.TurnPoint,
            Is.EqualTo(10f * (focusFarther ? -Vector3.UnitX : Vector3.UnitZ)));
    }

    [TestCase(1, 0, 6f)]
    [TestCase(2, 0, 7.5f)]
    [TestCase(3, 4, 7.5f)]
    public void Hurl_FourSpinPulsesAndOneContactPerReturnTarget(int rank, int rimHits, float damage)
    {
        using var run = new CombatRun(4f * Vector3.UnitZ, 5f * Vector3.UnitZ, 10f * Vector3.UnitZ,
            new Vector3(2.25f, 0, 10f), new Vector3(2.51f, 0, 10f));
        run.Move(Vector3.Zero);
        run.World.Enemies[1].BehindCover = true;
        run.Learn("hurl", rank);
        run.Step();
        run.Session.CastSkillNow(ActiveId("hurl"));
        run.Advance(0.6875f);
        Assert.That(run.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        Assert.That(run.Events.Of<HurlHit>(), Is.Empty);
        Assert.That(run.State.HurlFlight.TurnPoint.Length(), Is.EqualTo(10f).Within(Tolerance));

        run.StepUntil(() => run.State.HurlFlight.Phase == HurlPhase.Return, 1.5625f);
        var pulses = run.Pulses.ToArray();
        Assert.That(pulses.Select(p => p.Event.Number), Is.EqualTo(new[] { 1, 2, 3, 4 }));
        for (int i = 0; i < pulses.Length; i++)
        {
            float elapsed = pulses[i].Time - run.Casts[0].Time;
            Assert.That(elapsed, Is.InRange((10f / 14f) + (i + 1) * 0.375f - Tolerance,
                (10f / 14f) + (i + 1) * 0.375f + CombatRun.StepSeconds + Tolerance));
        }

        HurlHit[] spin = run.Events.Of<HurlHit>().Where(hit => hit.Phase == HurlPhase.Spin).ToArray();
        Assert.That(spin.Count(hit => hit.EnemyId == run.Id(2)), Is.EqualTo(4));
        Assert.That(spin.Count(hit => hit.EnemyId == run.Id(3)), Is.EqualTo(rimHits));
        Assert.That(spin.Any(hit => hit.EnemyId == run.Id(4)), Is.False);
        Assert.That(spin.Select(hit => hit.Amount), Is.All.EqualTo(damage).Within(Tolerance));

        run.StepUntil(() => run.State.HurlFlight.Phase == HurlPhase.Idle, 1f);
        HurlHit[] returning = run.Events.Of<HurlHit>().Where(hit => hit.Phase == HurlPhase.Return).ToArray();
        Assert.That(returning.Select(hit => hit.EnemyId), Is.EquivalentTo(new[] { run.Id(0), run.Id(1), run.Id(2) }));
        Assert.That(returning.Select(hit => hit.Amount), Is.All.EqualTo(damage).Within(Tolerance));
    }

    [TestCase(1, 3)]
    [TestCase(2, 4)]
    public void Whirl_TriggersAtTwoPointFive_HitsAtTwo_AndMovesAtFullSpeed(int rank, int hits)
    {
        using var run = new CombatRun(2f * Vector3.UnitZ, -2.51f * Vector3.UnitZ);
        run.Move(Vector3.Zero);
        run.Learn("whirling-axes", rank);
        run.Advance(0.125f);
        float speed = run.Intents.LastPlayerMove.Velocity.Length();
        Assert.That(speed, Is.EqualTo(3.1f).Within(Tolerance));
        Assert.That(run.Casts, Is.Empty);
        run.At(1, -2.5f * Vector3.UnitZ);
        run.Step();
        Assert.That(run.Casts.Single().Event.WasAuto, Is.True);
        for (int i = 1; i <= 48; i++)
        {
            Vector3 position = i * CombatRun.StepSeconds * speed * Vector3.UnitX;
            run.Move(position);
            run.At(0, position + 2f * Vector3.UnitZ);
            run.At(1, position - 2.5f * Vector3.UnitZ);
            run.Step();
            if (i < 48)
                Assert.That(run.State.WhirlingAxes.Position, Is.EqualTo(position));
        }

        Assert.That(run.Events.Of<EnemyDamaged>().Select(hit => hit.Id), Is.EqualTo(Enumerable.Repeat(run.Id(0), hits)));
        Assert.That(run.Events.Of<EnemyDamaged>().Select(hit => hit.Amount), Is.All.EqualTo(4.8f).Within(Tolerance));
        Assert.That(run.Intents.LastPlayerMove.Velocity.Length(), Is.EqualTo(speed).Within(Tolerance));
        Assert.That(run.Intents.Knockbacks.Select(push => push.Id), Is.EqualTo(Enumerable.Repeat(run.Id(0), hits)));
        Assert.That(run.Intents.Knockbacks.Select(push => push.Distance), Is.All.EqualTo(0.5f).Within(Tolerance));
        Assert.That(run.State.WhirlingAxes.IsActive, Is.False);
        Assert.That(run.Events.Of<AxeThrown>(), Is.Empty);
    }

    [TestCase(AxePass.Out)]
    [TestCase(AxePass.Hover)]
    [TestCase(AxePass.Back)]
    public void Whirl_RecallsOnlyTheAirbornePair_AndHandsResumeLaunching(AxePass pass)
    {
        using var run = new CombatRun(4f * Vector3.UnitZ);
        run.Learn("long-arc", 2);
        run.Learn("whirling-axes");
        run.Learn("hurl");
        run.StepUntil(() => run.State.InFlightAxes.Length == 2 && run.State.InFlightAxes[0].Pass == pass, 3f);
        int[] pair = run.State.InFlightAxes.ToArray().Select(axe => axe.Id).ToArray();
        int hits = run.Events.Count<AxeHit>();
        run.Session.CastSkillNow(ActiveId("hurl"));
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        Assert.That(run.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        Assert.That(run.State.InFlightAxes.Length, Is.Zero);
        Assert.That(run.State.AxesInHand, Is.Zero);
        Assert.That(run.Events.Of<AxeCaught>().Select(catchEvent => catchEvent.Id), Is.EquivalentTo(pair));
        run.Advance(1.5f);
        Assert.That(run.Events.Count<AxeHit>(), Is.EqualTo(hits));
        Assert.That(run.Events.Count<AxeThrown>(), Is.EqualTo(2));
        Assert.That(run.State.AxesInHand, Is.EqualTo(2));
        run.StepUntil(() => run.Events.Count<AxeThrown>() == 4, 2f);
        Assert.That(run.Events.Of<AxeThrown>().Select(axe => axe.Id).Distinct().Count(), Is.EqualTo(4));
    }

    [TestCase(1, 6f, 1f)]
    [TestCase(2, 8f, 1f)]
    [TestCase(3, 8f, 1.3f)]
    public void Storm_RequiresOneEligibleTarget_DoublesPaceAndScalesAxeDamageAtRankThree(
        int rank, float duration, float damageMultiplier)
    {
        using var run = new CombatRun(2f * Vector3.UnitZ);
        run.Learn("axe-storm", rank);
        run.Learn("whirling-axes");
        run.World.Enemies[0].BehindCover = true;
        run.Step();
        Assert.That(run.Casts, Is.Empty);
        run.World.Enemies[0].BehindCover = false;
        run.Step();
        Assert.That(run.Casts.Single().Event.SkillId, Is.EqualTo(ActiveId("axe-storm")));
        Assert.That(run.Casts[0].Event.Cooldown, Is.EqualTo(30f).Within(Tolerance));
        Assert.That(run.State.AxeStorm.Until - run.State.Time, Is.EqualTo(duration).Within(Tolerance));

        run.StepUntil(() => run.State.InFlightAxes.Length == 2, 1f);
        Vector3 launch = run.State.InFlightAxes[0].Position;
        run.Step();
        Assert.That(Vector3.Distance(launch, run.State.InFlightAxes[0].Position),
            Is.EqualTo(28f * CombatRun.StepSeconds).Within(Tolerance));
        Assert.That(run.State.InFlightAxes[0].Damage, Is.EqualTo(6f).Within(Tolerance));
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(1.5f);
        Assert.That(run.Events.Of<EnemyDamaged>().Select(hit => hit.Amount),
            Is.EqualTo(Enumerable.Repeat(4.8f * damageMultiplier, 3)).Within(Tolerance));

        run.Move(Vector3.Zero);
        run.Advance(duration - (run.State.Time - run.Casts[0].Time) - CombatRun.StepSeconds);
        Assert.That(run.State.AxeStorm.Active, Is.True);
        run.Step();
        Assert.That(run.State.AxeStorm.Active, Is.False);
        Assert.That(run.State.IsSkillReady(0), Is.False);
    }

    [Test]
    public void FullBuild_HeavyThirdPairUsesStormAndCleave_WhileHurlKeepsItsOwnFlight()
    {
        var targets = new List<(EnemySpec, Vector3)>
        {
            (CombatRun.Target(), 4f * Vector3.UnitZ),
            (CombatRun.Target(), 9f * Vector3.UnitZ),
        };
        targets.AddRange(Enumerable.Repeat((CombatRun.Target("fragile", hp: 4f), 20f * Vector3.UnitX), 5));
        using var run = new CombatRun(targets.ToArray());
        foreach (var (skill, ranks) in new[]
        {
            ("long-arc", 4), ("hurl", 4), ("splitter", 3), ("battle-rhythm", 3),
            ("whirling-axes", 3), ("axe-storm", 3),
        })
            run.Learn(skill, ranks);
        foreach (string active in new[] { "hurl", "whirling-axes", "axe-storm" })
            run.Session.SetAutoCast(ActiveId(active), false);
        foreach (string passive in new[] { "heavy-edge", "swift-hands", "cleaving-return" })
            run.LearnBase(passive);

        run.StepUntil(() => run.Events.Count<AxeThrown>() == 2, 1f);
        int[] firstPair = run.State.InFlightAxes.ToArray().Select(axe => axe.Id).ToArray();
        run.Session.CastSkillNow(ActiveId("hurl"));
        Assert.That(run.State.InFlightAxes.ToArray().Select(axe => axe.Id), Is.EqualTo(firstPair));
        run.StepUntil(() => run.Events.Count<AxeCaught>() == 4, 5f);
        Assert.That(run.Events.Of<AxeThrown>().Select(axe => axe.IsHeavy),
            Is.EqualTo(new[] { false, false, false, false }));
        run.Move(Vector3.Zero);
        run.StepUntil(() => run.State.IsSkillReady(0), 8f);
        for (int i = 2; i < targets.Count; i++)
            run.At(i, -Vector3.UnitX);
        run.Step();
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(1.5f);
        Assert.That(AxeMasterDefenceTests.RhythmStacks(run), Is.EqualTo(5), run.Context);

        run.Session.CastSkillNow(ActiveId("axe-storm"));
        run.Session.CastSkillNow(ActiveId("hurl"));
        run.World.MoveInput = Vector2.Zero;
        run.World.PlayerVelocity = Vector3.Zero;
        run.StepUntil(() => run.Events.Count<AxeThrown>() == 6, 1f);
        Axe[] heavy = run.State.InFlightAxes.ToArray();
        Assert.That(heavy.Select(axe => axe.IsHeavy), Is.All.True);
        Assert.That(heavy.Select(axe => axe.DamageMultiplier), Is.All.EqualTo(2.5f).Within(Tolerance));
        Assert.That(run.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        Assert.That(heavy.Select(axe => axe.TurnPoint.Length()), Is.All.GreaterThan(8f));
        Vector3 hurlPosition = run.State.HurlFlight.Position;
        run.Step();
        float distance = 14f * (1f + 0.20f + 0.25f) * 2f * CombatRun.StepSeconds;
        Assert.That(Vector3.Distance(heavy[0].Position, run.State.InFlightAxes[0].Position),
            Is.EqualTo(distance).Within(Tolerance), run.Context);
        Assert.That(Vector3.Distance(hurlPosition, run.State.HurlFlight.Position),
            Is.EqualTo(distance).Within(Tolerance), run.Context);

        run.StepUntil(() => run.State.InFlightAxes[0].Pass == AxePass.Hover, 1f);
        float hoverStarted = run.State.Time;
        run.StepUntil(() => run.State.InFlightAxes[0].Pass == AxePass.Back, 1f);
        Assert.That(run.State.Time - hoverStarted, Is.EqualTo(0.5f).Within(CombatRun.StepSeconds + Tolerance));
        run.StepUntil(() => run.Events.Count<AxeCaught>() == 6, 1f);
        Assert.That(run.Events.Count<AxeThrown>(), Is.EqualTo(6), "A new pair must wait for both catches.");
        int[] heavyIds = heavy.Select(axe => axe.Id).ToArray();
        AxeHit[] heavyHits = run.Events.Of<AxeHit>().Where(hit => heavyIds.Contains(hit.Id)).ToArray();
        float boosted = heavy[0].Damage * 2.5f * 1.3f;
        foreach (var (pass, damage) in new[] { (AxePass.Out, boosted), (AxePass.Hover, boosted), (AxePass.Back, boosted * 1.5f) })
        {
            float[] amounts = heavyHits.Where(hit => hit.Pass == pass).Select(hit => hit.Amount).ToArray();
            Assert.That(amounts, Is.Not.Empty, pass.ToString());
            Assert.That(amounts, Is.All.EqualTo(damage).Within(Tolerance), run.Context);
        }

        run.StepUntil(() => run.Events.Count<AxeThrown>() == 8, 1f);
        Assert.That(run.State.InFlightAxes.ToArray().Select(axe => axe.IsHeavy), Is.All.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void StormAndRhythm_ExpireIndependentlyDuringAnOrdinaryFlight(bool stormFirst)
    {
        using var run = new CombatRun(new[]
        {
            (CombatRun.Target(), 4f * Vector3.UnitZ),
            (CombatRun.Target("fragile", hp: 4f), 20f * Vector3.UnitX),
        });
        run.Move(Vector3.Zero);
        run.LearnBase("heavy-edge");
        run.LearnBase("swift-hands");
        run.Learn("battle-rhythm");
        run.Learn("whirling-axes");
        run.Learn("axe-storm", 3);
        run.Session.SetAutoCast(ActiveId("axe-storm"), false);
        run.Session.SetAutoCast(ActiveId("whirling-axes"), false);
        run.Step();
        run.Session.CastSkillNow(ActiveId("axe-storm"));
        float stormEnd = run.State.AxeStorm.Until;
        if (stormFirst)
            run.Advance(6f);

        run.At(1, Vector3.UnitX);
        run.Step();
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(0.5f);
        Assert.That(AxeMasterDefenceTests.RhythmStacks(run), Is.EqualTo(1));
        float rhythmEnd = run.State.Time + 3f;
        float firstExpiry = stormFirst ? stormEnd : rhythmEnd;
        run.Advance(firstExpiry - run.State.Time - 0.25f);
        run.World.MoveInput = Vector2.Zero;
        run.World.PlayerVelocity = Vector3.Zero;
        run.StepUntil(() => run.State.InFlightAxes.Length == 2, 0.1875f);
        AssertFlightStep(run, 14f * 1.25f * 2f);
        run.Advance(firstExpiry - run.State.Time - CombatRun.StepSeconds);
        AssertFlightStep(run, stormFirst ? 14f * 1.25f : 14f * 1.20f * 2f);
        Assert.That(run.State.AxeStorm.Active, Is.EqualTo(!stormFirst));
        Assert.That(AxeMasterDefenceTests.RhythmStacks(run), Is.EqualTo(stormFirst ? 1 : 0));

        run.Move(Vector3.Zero);
        run.StepUntil(() => run.State.InFlightAxes.Length == 0, 1.25f);
        float secondExpiry = stormFirst ? rhythmEnd : stormEnd;
        run.Advance(secondExpiry - run.State.Time - 0.25f);
        run.World.MoveInput = Vector2.Zero;
        run.World.PlayerVelocity = Vector3.Zero;
        run.StepUntil(() => run.State.InFlightAxes.Length == 2, 0.1875f);
        run.Advance(secondExpiry - run.State.Time - CombatRun.StepSeconds);
        AssertFlightStep(run, 14f * 1.20f);
        Assert.That(run.State.AxeStorm.Active, Is.False);
        Assert.That(AxeMasterDefenceTests.RhythmStacks(run), Is.Zero);
    }

    [Test]
    public void Storm_StillWaitsForThrowIntervalWhenBothAxesCatchEarly()
    {
        using var run = new CombatRun(4f * Vector3.UnitZ);
        run.LearnBase("heavy-edge");
        run.LearnBase("swift-hands");
        run.Learn("axe-storm");
        run.Session.CastSkillNow(ActiveId("axe-storm"));
        run.World.TraceCover = (from, _) => from;
        run.StepUntil(() => run.Events.Count<AxeThrown>() == 2, 1f);
        float launch = run.State.Time;
        run.StepUntil(() => run.Events.Count<AxeCaught>() == 2, 0.125f);
        Assert.That(run.State.AxesInHand, Is.EqualTo(2));
        run.StepUntil(() => run.Events.Count<AxeThrown>() == 4, 1f);
        float interval = 1f / (0.8333f * 1.2f * 2f);
        Assert.That(run.State.Time - launch, Is.InRange(interval - Tolerance,
            interval + CombatRun.StepSeconds + Tolerance));
    }

    [Test]
    public void Storm_StillWaitsForTheSecondCatchWhenOneAxeReturnsEarly()
    {
        using var run = new CombatRun(4f * Vector3.UnitZ);
        run.Learn("long-arc", 2);
        run.Learn("axe-storm", 3);
        run.Session.CastSkillNow(ActiveId("axe-storm"));
        run.World.TraceCover = (from, to) => to.X < 0f ? from : null;
        run.StepUntil(() => run.Events.Count<AxeCaught>() == 1, 1f);
        Assert.That(run.State.InFlightAxes.Length, Is.EqualTo(1));
        Assert.That(run.State.AxesInHand, Is.EqualTo(1));
        run.StepUntil(() => run.Events.Count<AxeCaught>() == 2, 1f);
        Assert.That(run.Events.Count<AxeThrown>(), Is.EqualTo(2), run.Context);
        Assert.That(run.State.AxesInHand, Is.EqualTo(2));
        run.StepUntil(() => run.Events.Count<AxeThrown>() == 4, 0.125f);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TappingStormWithoutTargets_StartsTheGapForOtherAuthoredActives(bool auto)
    {
        using var run = new CombatRun(20f * Vector3.UnitZ, 20f * Vector3.UnitX, -20f * Vector3.UnitX);
        run.Move(Vector3.Zero);
        run.Learn("hurl");
        run.Learn("whirling-axes");
        run.Learn("axe-storm");
        run.Session.SetAutoCast(ActiveId("axe-storm"), auto);
        run.Step();
        Assert.That(run.Casts, Is.Empty);

        run.Session.CastSkillNow(ActiveId("axe-storm"));
        Assert.That(run.Casts.Single().Event.SkillId, Is.EqualTo(ActiveId("axe-storm")));
        Assert.That(run.Casts[0].Event.WasAuto, Is.False);
        run.At(0, Vector3.UnitZ);
        run.At(1, Vector3.UnitX);
        run.At(2, -Vector3.UnitX);
        run.Advance(0.5f - CombatRun.StepSeconds);
        Assert.That(run.Casts, Has.Count.EqualTo(1));
        run.Step();
        Assert.That(run.Casts, Has.Count.EqualTo(2));
        Assert.That(run.Casts[^1].Event.SkillId, Is.EqualTo(ActiveId("hurl")));
        run.Advance(0.5f - CombatRun.StepSeconds);
        Assert.That(run.Casts, Has.Count.EqualTo(2));
        run.Step();
        Assert.That(run.Casts, Has.Count.EqualTo(3));
        Assert.That(run.Casts[^1].Event.SkillId, Is.EqualTo(ActiveId("whirling-axes")));
    }

    private static void AssertFlightStep(CombatRun run, float speed)
    {
        Vector3 prior = run.State.InFlightAxes[0].Position;
        run.Step();
        Assert.That(run.State.InFlightAxes[0].Pass, Is.EqualTo(AxePass.Out), run.Context);
        Assert.That(Vector3.Distance(prior, run.State.InFlightAxes[0].Position),
            Is.EqualTo(speed * CombatRun.StepSeconds).Within(Tolerance), run.Context);
    }

    internal static ContentId ActiveId(string slug) => slug == "pounce"
        ? new ContentId("skill.beastmaster.pounce")
        : new ContentId($"skill.axe-master.{slug}");

    internal sealed class CombatRun : IDisposable
    {
        internal const float StepSeconds = 1f / 32f;
        private const int Seed = 7;
        private const int Capacity = 64;
        private readonly IObjectResolver _boot = Boot();
        private readonly DomainEventHub _hub = new();
        private readonly PathDefinition _path = Load<PathDefinition>("Data/Paths/AxeMaster.asset");
        private readonly HashSet<ContentId> _learned = new();
        private readonly int[] _ids;

        internal CombatRun(params Vector3[] positions)
            : this(positions.Select(position => (Target(), position)).ToArray()) { }

        internal CombatRun((EnemySpec Spec, Vector3 Position)[] targets)
        {
            // Use Boot's shipped character, tree, effects and paths. A no-wave arena leaves
            // enemy position, identity and health under the fixture's control.
            ContentCatalog installed = _boot.Resolve<ContentCatalog>();
            var hero = new ContentId(Load<CharacterDefinition>("Data/Characters/Beastmaster.asset").Id);
            ModeSpec jungle = installed.Mode(new ContentId("mode.jungle"));
            var mode = new ModeSpec(new ContentId("mode.combat-test"), new LocKey("mode.combat-test.name"),
                1, true, 0, jungle.Scaling, jungle.Xp, Array.Empty<RosterEntry>(),
                new[] { new ArenaEntry(new ContentId("arena.combat-test")) },
                hasVeilrot: false, hasSanctum: false, hasFreePick: true);
            var catalog = new ContentCatalog(installed.Characters,
                installed.Enemies.Concat(targets.Select(target => target.Spec)
                    .Where(spec => !installed.TryGetEnemy(spec.Id, out _)).GroupBy(spec => spec.Id)
                    .Select(group => group.First())).ToArray(),
                new[] { mode }, installed.Skills, installed.Trees, installed.Bosses, installed.Paths);

            Observe<EnemySpawned>();
            Observe<EnemyDied>();
            Observe<EnemyDamaged>();
            Observe<AxeThrown>();
            Observe<AxeHit>();
            Observe<AxeCaught>();
            Observe<HurlHit>();
            Observe<PetPounced>();
            Observe<PetBit>();
            Observe<RunEnded>();
            Observe<BossPhaseChanged>();
            Observe<HierophantWard>();
            _hub.Subscribe<SkillCast>(evt => Casts.Add((State.Time, evt)));
            _hub.Subscribe<HurlPulsed>(evt => Pulses.Add((State.Time, evt)));

            var random = new SeededRandom(Seed);
            Session = new RunSession(catalog, random, _hub, Intents,
                new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), _hub), Capacity, 28, 8);
            var save = new RunSnapshot(RunSnapshot.CurrentVersion, mode.Id, hero, Seed, 1,
                random.Capture(), 90f, 0f, 0f, DateTimeOffset.UnixEpoch, 29, 0f, 28,
                Array.Empty<ContentId>(), new ContentId[SkillRunner.MaxManualSlots], default,
                Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
            var entries = targets.Select(target => new SpawnPlan.Entry(target.Spec.Id, target.Position)).ToArray();
            Session.Start(new RunConfig(mode.Id, hero, Seed, 1, new SpawnPlan(entries), save));
            _ids = Events.Of<EnemySpawned>().Select(evt => evt.Id).ToArray();
            for (int i = 0; i < targets.Length; i++)
                AddSense(Id(i), targets[i].Position);
            World.PetCount = 1;
            World.Pets[0] = new EnemySense { Id = 1, Position = -20f * Vector3.UnitZ };
            Session.ChoosePath(new ContentId(_path.Id));
        }

        internal RunSession Session { get; }
        internal RunState State => Session.State;
        internal WorldSnapshot World { get; } = new(Capacity);
        internal RecordingIntents Intents { get; } = new();
        internal RecordingEvents Events { get; } = new();
        internal List<(float Time, SkillCast Event)> Casts { get; } = new();
        internal List<(float Time, HurlPulsed Event)> Pulses { get; } = new();
        internal string Context => $"seed {Seed}, dt {StepSeconds}, t {State.Time}, {string.Join(", ", State.TakenNodeIds)}";

        private void Observe<T>() where T : struct => _hub.Subscribe<T>(evt => Events.Publish(evt));

        internal int Id(int index) => _ids[index];

        internal void At(int index, Vector3 position) => World.Enemies[index].Position = position;

        internal void AddSense(int id, Vector3 position) =>
            World.AddEnemy() = new EnemySense { Id = id, Position = position, HasLineOfSight = true };

        internal void Move(Vector3 position)
        {
            World.PlayerPosition = position;
            World.MoveInput = Vector2.UnitX;
            World.PlayerVelocity = 3.1f * Vector3.UnitX;
        }

        internal void Step()
        {
            World.Dt = StepSeconds;
            Session.Tick(World);
            Assert.That(State.InFlightAxes.Length, Is.LessThanOrEqualTo(2), Context);
        }

        internal void Advance(float seconds)
        {
            int steps = (int)MathF.Round(seconds / StepSeconds);
            Assert.That(seconds, Is.EqualTo(steps * StepSeconds).Within(Tolerance), Context);
            for (int i = 0; i < steps; i++)
                Step();
        }

        internal void StepUntil(Func<bool> done, float limit)
        {
            for (int i = 0; i < limit / StepSeconds && !done(); i++)
                Step();
            Assert.That(done(), Is.True, $"Condition exceeded {limit} s, {Context}");
        }

        internal void Learn(string slug, int ranks = 1)
        {
            var row = _path.Skills.Single(skill => skill.Ranks[0].Id == ActiveId(slug).Value);
            foreach (SkillDefinition rank in row.Ranks.Take(ranks))
                Take(new ContentId(rank.Id));
        }

        internal void LearnPounce()
        {
            foreach (string slug in new[] { "sharp-claws", "feral-bite", "pounce" })
                LearnBase(slug);
        }

        internal void LearnBase(string slug) => Take(new ContentId($"skill.beastmaster.{slug}"));

        private void Take(ContentId id)
        {
            if (!_learned.Add(id))
                return;
            Assert.That(State.IsNodeAvailable(id), Is.True, id.Value);
            Session.TakeNode(id);
        }

        public void Dispose()
        {
            if (Session?.IsRunning == true)
                Session.End();
            _hub.Dispose();
            _boot.Dispose();
        }

        internal static EnemySpec Target(string suffix = "durable", float hp = 1000f,
            bool light = true, bool elite = false) =>
            new(new ContentId($"enemy.test-{suffix}"), new LocKey("enemy.combat-test.name"), hp,
                2f, 1, 4, 3f, elite, 1f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Static, isLight: light);
    }
}
