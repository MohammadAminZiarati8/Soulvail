using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class AxeMasterAllocationTests
{
    private const float Step = 1f / 32f;
    private const int CycleTicks = 32 * 32;
    private const int FodderPerCycle = 6;
    private const int DurableCount = 6;
    private const int Samples = 3;
    private static readonly ContentId Hero = new("character.beastmaster");
    private static readonly ContentId Mode = new("mode.test");
    private static readonly ContentId Path = new("path.axe-master");
    private static readonly ContentId Durable = new("enemy.durable");
    private static readonly ContentId Fodder = new("enemy.fodder");
    private static readonly ContentId Arc = new("skill.axe-master.long-arc");
    private static readonly ContentId HurlId = new("skill.axe-master.hurl");
    private static readonly ContentId Splitter = new("skill.axe-master.splitter");
    private static readonly ContentId Rhythm = new("skill.axe-master.battle-rhythm");
    private static readonly ContentId Whirl = new("skill.axe-master.whirling-axes");
    private static readonly ContentId Storm = new("skill.axe-master.axe-storm");

    [Test]
    public void RepeatedMaximumRankCombatTicks_AllocateNothing()
    {
        var catalog = Catalog();
        var events = new CombatCounts();
        var intents = new RecordingIntents();
        var random = new FixedRandom(12, new float[64]);
        var spawns = new SpawnPlan.Entry[DurableCount + (Samples + 1) * FodderPerCycle];
        int interceptions = 0;
        var world = new WorldSnapshot(64) { Dt = Step, TraceCover = TraceCover };
        for (int i = 0; i < spawns.Length; i++)
        {
            bool durable = i < DurableCount;
            Vector3 position = durable
                ? new Vector3((i % 3 - 1) * 0.6f, 0f, i < 3 ? 1.7f : 4f)
                : new Vector3(20f + i, 0f, 20f);
            spawns[i] = new SpawnPlan.Entry(durable ? Durable : Fodder, position);
            world.AddEnemy() = new EnemySense { Id = i + 1, Position = position, HasLineOfSight = true };
        }

        var run = new RunSession(catalog, random, events, intents,
            new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), events), 64, 16, 16);
        var saved = new RunSnapshot(RunSnapshot.CurrentVersion, Mode, Hero, 12, 1, random.Capture(),
            100f, 0f, 0f, default, 30, 0f, 29, Array.Empty<ContentId>(),
            new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        run.Start(new RunConfig(Mode, Hero, 12, 1, new SpawnPlan(spawns), saved));
        try
        {
            // These six nodes fold the authored ranks into their final parameters. The PlayMode
            // fixture separately buys the actual twenty ranks through the authored catalog.
            run.ChoosePath(Path);
            foreach (var skill in catalog.Path(Path).Skills)
                run.TakeNode(skill.Ranks.Tier(1)[0]);
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(6));
            run.SetAutoCast(HurlId, false);
            run.SetAutoCast(Whirl, false);
            run.SetAutoCast(Storm, false);
            world.AddPet() = new EnemySense { Id = 1, Position = new Vector3(-20f, 0f, 0f) };

            var rhythmId = new ContentId(BattleRhythm.StatusKey);
            int tick = 0, heavyHits = 0, spinDamage = 0, overlap = 0, stormExpiries = 0, rhythmRefreshes = 0;
            float previousRhythm = 0f;
            Action fight = () =>
            {
                int step = tick % CycleTicks;
                int cycle = tick / CycleTicks;
                // Feed reachable targets to real axe contacts. All agents were rented before
                // sampling and remain registered until production resolves their deaths.
                if (step < FodderPerCycle * 32 && step % 32 == 0)
                    world.Enemies[DurableCount + cycle * FodderPerCycle + step / 32].Position = Vector3.UnitZ;

                intents.Clear();
                if (step == 16)
                    run.CastSkillNow(Storm);
                if (step == 32 || step == 448)
                    run.CastSkillNow(HurlId);
                if (step == 48 || step == 352)
                    run.CastSkillNow(Whirl);

                bool stormWasActive = run.State.AxeStorm.Active;
                int damageBefore = events.Damage;
                int pairHitsBefore = events.PairHits;
                var previousFlight = run.State.InFlightAxes;
                bool heavyInFlight = !previousFlight.IsEmpty && previousFlight[0].IsHeavy;
                bool isolatedSpin = run.State.WhirlingAxes.IsActive && run.State.HurlFlight.Phase == HurlPhase.Idle;
                run.Tick(world);
                if (heavyInFlight)
                    heavyHits += events.PairHits - pairHitsBefore;
                if (isolatedSpin)
                    spinDamage += events.Damage - damageBefore;
                if (stormWasActive && !run.State.AxeStorm.Active)
                    stormExpiries++;
                if (run.State.AxeStorm.Active && run.State.WhirlingAxes.IsActive &&
                    run.State.HurlFlight.Phase != HurlPhase.Idle)
                    overlap++;
                float remaining = 0f;
                for (int i = 0; i < run.State.StatusCount; i++)
                {
                    var status = run.State.StatusAt(i);
                    if (status.Id == rhythmId)
                        remaining = status.Remaining;
                }
                if (previousRhythm > 0f && remaining > previousRhythm)
                    rhythmRefreshes++;
                previousRhythm = remaining;
                tick++;
            };

            // Warm a complete cycle, including all cast, damage, expiry and kill paths.
            // AllocationAssert also warms the first tick of each subsequent cycle.
            for (int i = 0; i < CycleTicks; i++)
            {
                fight();
                if (i == 1)
                {
                    Assert.That(run.State.InFlightAxes.Length, Is.EqualTo(AxeSystem.MaxCarry));
                    Assert.That(run.State.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(10f).Within(0.001f));
                }
            }
            for (int sample = 0; sample < Samples; sample++)
            {
                int hits = events.PairHits, hurlHits = events.HurlHits, pulses = events.HurlPulses;
                int hover = events.Hovers, throws = events.Throws, deaths = events.Deaths, casts = events.Casts;
                int previousHeavy = heavyHits, previousSpin = spinDamage, previousOverlap = overlap;
                int previousInterceptions = interceptions;
                int previousExpiry = stormExpiries, previousRefresh = rhythmRefreshes;
                AllocationAssert.None(fight, CycleTicks - 1);
                Assert.That(run.IsRunning, Is.True);
                Assert.That(events.Throws - throws, Is.GreaterThanOrEqualTo(6));
                Assert.That(events.PairHits - hits, Is.Positive);
                Assert.That(events.Hovers - hover, Is.Positive);
                Assert.That(heavyHits - previousHeavy, Is.Positive);
                Assert.That(interceptions - previousInterceptions, Is.Positive);
                Assert.That(events.HurlHits - hurlHits, Is.Positive);
                Assert.That(events.HurlPulses - pulses, Is.EqualTo(8));
                Assert.That(spinDamage - previousSpin, Is.Positive);
                Assert.That(overlap - previousOverlap, Is.Positive);
                Assert.That(events.Casts - casts, Is.EqualTo(5));
                Assert.That(events.Deaths - deaths, Is.Positive);
                Assert.That(rhythmRefreshes - previousRefresh, Is.Positive);
                Assert.That(stormExpiries - previousExpiry, Is.EqualTo(1));
                Assert.That(run.State.StatusCount, Is.Zero);
                TestContext.WriteLine($"Core sample {sample + 1}: {CycleTicks - 1} measured ticks, " +
                    $"pair hits {events.PairHits - hits}, Hurl hits {events.HurlHits - hurlHits}, " +
                    $"hover completions {events.Hovers - hover}, casts {events.Casts - casts}, " +
                    $"kills {events.Deaths - deaths}, Rhythm refreshes {rhythmRefreshes - previousRefresh}");
            }
        }
        finally
        {
            // Terminal rewards and the run snapshot are outside the combat sample.
            run.End();
        }

        Vector3? TraceCover(Vector3 from, Vector3 to)
        {
            if (from.Z >= 4f || to.Z < 4f)
                return null;
            interceptions++;
            return Vector3.Lerp(from, to, (4f - from.Z) / (to.Z - from.Z));
        }
    }

    private static ContentCatalog Catalog()
    {
        var character = new CharacterSpec(Hero, new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 6f, 1f / 1.2f, 8f, 360f, 0f, shotRadius: 0.5f,
                firesWhileMoving: false, axeSpeed: 14f, axeCarry: AxeSystem.MaxCarry, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f),
            pathIds: new[] { Path }, pathOpensAtLevel: 11,
            pet: new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f));
        var mode = new ModeSpec(Mode, new LocKey("mode.name"), 1, true, 0, Scalings.Design(), Scalings.Xp(),
            Array.Empty<RosterEntry>(), new[] { new ArenaEntry(new ContentId("arena.test")) },
            hasFreePick: true, hasSanctum: false);
        var health = new ContentId("skill.health");
        var speed = new ContentId("skill.speed");
        var power = new ContentId("skill.power");
        var skills = new[]
        {
            Passive(health, Flat(PlayerStat.MaxHp, 1f)),
            Passive(speed, Flat(PlayerStat.FireRate, 0.1f)),
            Passive(power, Flat(PlayerStat.WeaponDamage, 1f)),
            Passive(Arc, Flat(PlayerStat.WeaponRange, 2f), Flat(PlayerStat.LongArcHoverSeconds, 0.5f),
                Flat(PlayerStat.LongArcHoverHits, 2f)),
            Active(HurlId, 8f, new Hurl(), TriggerField.EligibleEnemiesInAxeRange, 3,
                Flat(PlayerStat.HurlDamageBonus, 0.25f), Flat(PlayerStat.HurlRadiusBonus, 0.5f)),
            Passive(Splitter, Flat(PlayerStat.SplitterEvery, 3f), Flat(PlayerStat.SplitterDamageBonus, 1.5f)),
            Passive(Rhythm, Flat(PlayerStat.BattleRhythmMaxStacks, 5f)),
            Active(Whirl, 9f, new WhirlingAxes(), TriggerField.EligibleEnemiesWithin2_5m, 2,
                Flat(PlayerStat.WhirlingAxesExtraHits, 1f)),
            Active(Storm, 30f, new AxeStorm(), TriggerField.EligibleEnemiesInAxeRange, 1,
                Flat(PlayerStat.AxeStormExtraSeconds, 2f), Flat(PlayerStat.AxeStormDamageBonus, 0.3f)),
        };
        var path = new PathSpec(Path, Hero, new LocKey("path.name"), new LocKey("path.desc"), new[]
        {
            Branch(Arc), Branch(HurlId), Branch(Splitter), Branch(Rhythm), Branch(Whirl), Branch(Storm),
        });
        return new ContentCatalog(new[] { character }, new[] { Enemy(Durable, 100000f), Enemy(Fodder, 1f) },
            new[] { mode }, skills, new[] { new SkillTreeSpec(new ContentId("tree.test"), Hero,
                new[] { Ranks(health), Ranks(speed), Ranks(power) }) },
            paths: new[] { path });
    }

    private static EnemySpec Enemy(ContentId id, float hp) =>
        new(id, new LocKey("enemy.name"), hp, 0f, 1, 4, 1f, false, 0f, 1.2f, 0.4f, 0.6f, 30f,
            EnemyBehaviourKind.Static);

    private static ModifyStat Flat(PlayerStat stat, float value) => new(stat, ModifierKind.Flat, value);

    private static SkillBranchSpec Ranks(ContentId id) =>
        new(new LocKey(id.Value), new[] { new[] { id } });

    private static PathSkillSpec Branch(ContentId id) => new(Ranks(id), 11);

    private static SkillSpec Passive(ContentId id, params IEffect[] effects) =>
        new(id, new LocKey(id.Value), new LocKey(id.Value), SkillKind.Passive, effects);

    private static SkillSpec Active(ContentId id, float cooldown, IEffect cast, TriggerField field, int count,
        params IEffect[] effects) =>
        new(id, new LocKey(id.Value), new LocKey(id.Value), SkillKind.Active, effects,
            new ActiveSpec(cooldown, new TriggerSpec(new[] { new TriggerClause(field, TriggerComparison.AtLeast, count) }),
                new[] { cast }));

    // RecordingEvents boxes payloads. These counters observe the same events without boxing or
    // retaining a history that would grow during the allocation sample.
    private sealed class CombatCounts : IDomainEvents
    {
        internal int Throws { get; private set; }
        internal int PairHits { get; private set; }
        internal int Hovers { get; private set; }
        internal int HurlHits { get; private set; }
        internal int HurlPulses { get; private set; }
        internal int Damage { get; private set; }
        internal int Casts { get; private set; }
        internal int Deaths { get; private set; }

        public void Publish<T>(in T evt) where T : struct
        {
            Type type = typeof(T);
            if (type == typeof(AxeThrown))
                Throws++;
            if (type == typeof(AxeHit))
                PairHits++;
            if (type == typeof(AxeHoverEnded))
                Hovers++;
            if (type == typeof(HurlHit))
                HurlHits++;
            if (type == typeof(HurlPulsed))
                HurlPulses++;
            if (type == typeof(EnemyDamaged))
                Damage++;
            if (type == typeof(SkillCast))
                Casts++;
            if (type == typeof(EnemyDied))
                Deaths++;
        }
    }
}
