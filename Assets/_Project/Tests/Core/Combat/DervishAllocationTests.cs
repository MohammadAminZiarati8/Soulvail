using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.DervishPassiveTests;

namespace Soulvail.Tests.Core.Combat;

public sealed class DervishAllocationTests
{
    [TestCase(1.4f, 8f)]
    [TestCase(1.6f, 8f)]
    [TestCase(2f, 8f)]
    [TestCase(20f, 2.5f)]
    public void MovingRankedKitRecyclesDuringRepeatedCastsAndLandings(float rate, float cooldown)
    {
        var intents = new RecordingIntents();
        var hero = Character(rate: rate, speed: 12f, skill: WindGlideTests.Glide());
        var (run, world, _) = Start(new[] { Vector3.UnitZ * 2f, Vector3.UnitZ * 3f, Vector3.UnitX * 5f },
            hero: hero, hp: 1000000f, silent: true, intents: intents);
        Learn(run, 3, cooldown: cooldown);
        Rank(run, PlayerStat.FlowThreshold, -1f);
        Rank(run, PlayerStat.TranceShots, 1f);
        Rank(run, PlayerStat.GrandFinaleDamage, 1f);
        Rank(run, PlayerStat.MoveSpeed, 0.1f, ModifierKind.PercentAdd);
        Rank(run, PlayerStat.MovementSkillCooldown, -0.5f);
        Rank(run, PlayerStat.WindBarrierFraction, 0.15f);
        world.MoveInput = Vector2.UnitX;
        world.TraceWaveCover = (_, _, _) => null;
        var wind = new ContentId("skill.dervish.crosswind");
        var player = Service<PlayerCombat>(run, "Combat");
        var state = run.State;
        int frame = 0, flights = 0, rings = 0, casts = 0, landings = 0, finales = 0;
        bool barrier = false, overlapping = false;
        int lastRing = 0;

        void Step()
        {
            intents.Clear();
            if (++frame % 256 == 0)
                run.MovementSkill();
            if (state.IsSkillReady(0) && frame % 64 == 0)
                run.CastSkillNow(wind);
            Tick(run, world, 1f / 64f);
            if (state.WindBarrierRemaining > 0f && !barrier)
            {
                landings++;
                player.ApplyPulse(landings % 2 == 0 ? 15f : 5f, state.Time);
            }
            barrier = state.WindBarrierRemaining > 0f;
            flights = Math.Max(flights, state.InFlightCrescents.Length);
            rings = Math.Max(rings, state.InFlightFinales.Length);
            foreach (var ring in state.InFlightFinales)
            {
                if (ring.ReleaseId > lastRing)
                {
                    lastRing = ring.ReleaseId;
                    finales++;
                }
            }
            foreach (var wave in state.InFlightCrescents)
            {
                if (wave.Source != CrescentSource.CrosswindCentre)
                    continue;
                if (wave.Travelled == 0f)
                    casts++;
                overlapping |= !state.InFlightFinales.IsEmpty;
            }
        }

        for (int i = 0; i < 1024; i++)
            Step();
        casts = landings = finales = flights = rings = 0;
        overlapping = false;
        AllocationAssert.None(Step, 4096);
        TestContext.WriteLine($"rate={rate} waves={flights} rings={rings} casts={casts} " +
            $"landings={landings} finales={finales} overlap={overlapping}");
        Assert.That(state.PlayerHp, Is.EqualTo(100f));
        Assert.That(casts, Is.GreaterThan(5));
        Assert.That(landings, Is.GreaterThan(10));
        Assert.That(finales, Is.GreaterThan(5));
        // The unranked occupancy below stays fixed. Include the B03 and B04 reserves in both pools.
        Assert.That(CrescentWaveSystem.CapacityFor(hero.Weapon), Is.EqualTo(rate == 20f ? 209 : 185));
        Assert.That(flights, Is.InRange(3, 36));
        Assert.That(flights, Is.EqualTo(rate == 20f ? 16 : 5), "D13 warmed window peak");
        Assert.That(rings, Is.InRange(1, 6));
        Assert.That(overlapping, Is.True);
        run.End();
        Assert.That(state.InFlightCrescents.IsEmpty && state.InFlightFinales.IsEmpty, Is.True);
        Assert.That(state.WindBarrierRemaining, Is.Zero);
    }
}
