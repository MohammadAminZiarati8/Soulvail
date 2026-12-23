using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.BladePatternTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class DancingBladesTests
{
    [TestCase(1, 3, 2.15f, 3f)]
    [TestCase(2, 5, 2.15f, 3f)]
    [TestCase(3, 5, 2.85f, 4.5f)]
    public void Auto_NearbyOnlyEvenSpacingAndExactExpiry(int rank, int count, float radius, float life)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 4 }, rate: 0.04f);
        Equip(run, Dance, rank, auto: true);
        Tick(run, world, 0.01f);
        world.Enemies[0].Position = Vector3.UnitZ * radius;
        var body = Service<EnemySystem>(run, "Enemies").Registry.Alive[0];
        body.Health.SetExternalInvulnerable(true);
        Tick(run, world, 0.01f);
        body.Health.SetExternalInvulnerable(false);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, 0.01f);
        Assert.That(log.Count<SkillCast>(), Is.Zero);
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 0.01f);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(log.Single<SkillCast>().Cooldown, Is.EqualTo(10f));
        Tick(run, world, Window);
        var ring = run.State.Orbit;
        Assert.That((ring.Count, ring.Remaining), Is.EqualTo((count, life)));
        Assert.That(ring.Radius, Is.EqualTo(radius).Within(1e-5f));
        for (int i = 0; i < count; i++)
        {
            float a = i * MathF.PI * 2 / count;
            Assert.That(Vector3.Distance(ring.Position(i), new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * radius),
                Is.LessThan(1e-5f));
        }
        Tick(run, world, life - 0.0625f);
        Assert.That(run.State.Orbit.Remaining, Is.EqualTo(0.0625f));
        Tick(run, world, 1f);
        Assert.That(log.Count<OrbitEnded>(), Is.EqualTo(1));
        Assert.That(run.State.Orbit.Count, Is.Zero);
        Assert.That(log.Count<OrbitHit>(), Is.EqualTo(count * life / 1.5f + 1));
        Assert.That(log.Of<OrbitHit>().All(h => h.Damage.Applied == 5.5f), Is.True);
        Assert.That((run.State.FlowPoints, run.State.PerfectRhythmStacks), Is.EqualTo((0, 0)));
    }

    [Test]
    public void ContinuousContactDoesNotRepeatUntilSeparation()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2.15f });
        Equip(run, Dance, 1);
        Tick(run, world, 0.01f);
        run.CastSkillNow(Dance);
        Tick(run, world, Window);
        for (int i = 0; i < 60; i++)
        {
            world.Enemies[0].Position = run.State.Orbit.Position(0);
            Tick(run, world, 0.01f);
        }
        Assert.That(log.Single<OrbitHit>().Blade, Is.Zero);
        world.Enemies[0].Position *= 2f;
        Tick(run, world, 0.01f);
        world.Enemies[0].Position = run.State.Orbit.Position(0);
        Tick(run, world, 0.01f);
        Assert.That(log.Of<OrbitHit>().Select(h => h.Blade), Is.EqualTo(new[] { 0, 0 }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void MovingCentre_GlideAcrossABodyInOneFrame(bool wall)
    {
        // The second body is on blade zero at 125 ms and clear of both end poses.
        var victim = new Vector3(3.075f, 0, 1.862f);
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2.15f, victim }, skill: WindGlideTests.Glide());
        Equip(run, Dance, 1);
        Tick(run, world, 0.01f);
        run.CastSkillNow(Dance);
        Tick(run, world, Window);
        world.MoveInput = Vector2.UnitX;
        run.MovementSkill();
        world.PlayerPosition = Vector3.UnitX * 4;
        Assert.That(Vector3.Distance(run.State.Orbit.Position(0), victim), Is.GreaterThan(0.74f));
        world.TraceCover = (_, _) => wall ? Vector3.Zero : null;
        Tick(run, world, 0.25f);
        Assert.That(run.State.IsGliding, Is.True);
        Assert.That(run.State.Orbit.Centre, Is.EqualTo(world.PlayerPosition));
        Assert.That(Vector3.Distance(run.State.Orbit.Position(0), victim), Is.GreaterThan(0.74f));
        Assert.That(log.Of<OrbitHit>().Count(h => h.EnemyId == 2 && h.Blade == 0), Is.EqualTo(wall ? 0 : 1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EndAndDeathDropOrbitAndPendingEchoSilently(bool death)
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 2 });
        Equip(run, Dance, 3);
        Equip(run, Fan, 4);
        Tick(run, world, 0.01f);
        run.CastSkillNow(Dance);
        Tick(run, world, Window);
        run.CastSkillNow(Fan);
        Tick(run, world, Window);
        Assert.That(run.State.Orbit.Count, Is.EqualTo(5));
        Assert.That(run.State.InFlightCrescents.Length, Is.EqualTo(7));
        if (death)
            Service<PlayerCombat>(run, "Combat").ApplyDamage(1000f, run.State.Time);
        else
            run.End();
        Assert.That(run.State.Orbit.Count, Is.Zero);
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
        Assert.That(log.Count<OrbitEnded>(), Is.Zero);
    }
}
