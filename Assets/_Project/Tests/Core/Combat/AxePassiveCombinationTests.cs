using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture, Category("AxePassiveCompatibility")]
public sealed class AxePassiveCombinationTests
{
    private const int Capacity = 24;
    private const float Frame = 0.01f;
    private const float BaseRate = 1f / 1.2f;
    private const float Damage = 6f;
    private const float WallX = 4f;
    private static readonly ContentId Light = new("enemy.light");
    private static readonly ContentId Resistant = new("enemy.resistant");
    private static readonly ContentId Fragile = new("enemy.fragile");
    private static readonly ContentId Quarry = new("enemy.quarry");
    private static readonly ContentId Boss = new("boss.passives");
    private static readonly ContentId BossBody = new("enemy.boss_body");
    private static readonly ContentId Mode = new("mode.passives");
    private static readonly Vector3 Aim = 8f * Vector3.UnitX;

    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PlayerCombat _combat;
    private PlayerStats _stats;
    private CharacterSpec _character;
    private EnemySystem _enemies;
    private AxeSystem _axes;
    private StatusBoard _status;
    private BattleRhythm _rhythm;
    private float _now;

    [SetUp]
    public void SetUp()
    {
        _now = 0f;
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        _character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, Damage, BaseRate, 8f, 360f, 0f,
                shotRadius: 0.3f, firesWhileMoving: false, axeSpeed: 14f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f),
            pet: new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f));
        _combat = new PlayerCombat(_character, _events, _intents, Capacity);
        _stats = new PlayerStats(_combat, new PlayerMotor(_character.Movement, Vector3.UnitX),
            new LevelTracker(Scalings.Xp(), _events));
        _enemies = new EnemySystem(Catalog(), _events, new FixedRandom(), new DepthScaling(Scalings.Design()), Capacity);
        _status = new StatusBoard();
        _rhythm = new BattleRhythm(_stats, _status);
        _axes = new AxeSystem(_events, _stats, _character.Weapon, _rhythm.OnAxeKill, _intents);
    }

    [TestCase(0f, 2f, 8f)]
    [TestCase(1f, 8.75f, 9f)]
    [TestCase(2f, 9.75f, 10f)]
    public void LiveAim_ThrowsFullReachFromRest_AndCatchesAtMovingHand(float extraReach, float distance, float reach)
    {
        RunSession session = StartSession((reach + 0.05f) * Vector3.UnitX,
            new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, extraReach));
        var snapshot = new WorldSnapshot(Capacity) { Dt = Frame };
        snapshot.AddEnemy() = new EnemySense
        {
            Id = _events.Single<EnemySpawned>().Id,
            Position = (reach + 0.05f) * Vector3.UnitX,
            HasLineOfSight = true,
        };
        for (int i = 0; i < 15; i++)
        {
            session.Tick(snapshot);
        }

        Assert.That(_events.Count<PlayerAttacked>(), Is.Zero);
        snapshot.Enemies[0].Position = distance * Vector3.UnitX;
        snapshot.MoveInput = Vector2.UnitY;
        for (int i = 0; i < 15; i++)
        {
            session.Tick(snapshot);
        }

        Assert.That(_events.Count<AxeThrown>(), Is.Zero);
        snapshot.MoveInput = Vector2.Zero;
        RunUntil(session, snapshot, () => _events.Count<AxeThrown>() >= 2);
        var thrown = _events.Of<AxeThrown>();
        Assert.That(thrown, Has.Count.EqualTo(2));
        Assert.That(thrown[0].TurnPoint.Z, Is.GreaterThan(0f));
        Assert.That(thrown[1].TurnPoint.Z, Is.LessThan(0f));
        foreach (AxeThrown axe in thrown)
        {
            Assert.That(axe.TurnPoint.Length(), Is.EqualTo(reach).Within(0.0001f));
            Assert.That(MathF.Abs(axe.TurnPoint.Z) / reach * distance, Is.EqualTo(0.25f).Within(0.0001f));
        }

        RunUntil(session, snapshot, () => _events.Count<AxeTurned>() == 2);
        Assert.That(_events.Of<AxeTurned>().Select(turn => turn.Position),
            Is.EqualTo(thrown.Select(axe => axe.TurnPoint)));
        Assert.That(_events.Of<AxeHit>().Where(hit => hit.Pass == AxePass.Out).Select(hit => hit.Id),
            Is.EqualTo(thrown.Select(axe => axe.Id)));

        snapshot.MoveInput = Vector2.UnitY;
        snapshot.PlayerPosition = 3f * Vector3.UnitZ;
        float distanceBefore = Vector3.Distance(session.State.InFlightAxes[0].Position, snapshot.PlayerPosition);
        snapshot.PlayerPosition += 4f * Frame * Vector3.UnitZ;
        session.Tick(snapshot);
        Assert.That(Vector3.Distance(session.State.InFlightAxes[0].Position, snapshot.PlayerPosition),
            Is.LessThan(distanceBefore));
        RunUntil(session, snapshot, () => _events.Count<AxeCaught>() == 2, Vector3.UnitZ * 4f);
        Assert.That(_events.Of<AxeCaught>().Select(catchEvent => catchEvent.Id),
            Is.EquivalentTo(thrown.Select(axe => axe.Id)));
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
    }

    [TestCase(1, 9f, 0f, 0)]
    [TestCase(2, 9f, 0.3f, 1)]
    [TestCase(3, 10f, 0.3f, 1)]
    [TestCase(4, 10f, 0.5f, 2)]
    public void AsymmetricCover_KeepsEachAxesPassBudgetAndHoverWindow(int rank, float reach, float hold, int pulses)
    {
        LongArcTests.Learn(_stats, rank);
        Launch(2f * Vector3.UnitX);
        Axe early = _axes.InFlight[0];
        Axe late = _axes.InFlight[1];
        Vector3 wall = early.TurnPoint * (WallX / early.TurnPoint.X);
        var earlyLine = Vector3.Normalize(wall);
        var lateLine = Vector3.Normalize(late.TurnPoint);
        int[] front = SpawnLine(earlyLine, 3f, 3.3f, 3.6f, 3.9f);
        int[] far = SpawnLine(lateLine, reach - 1.3f, reach - 0.9f, reach - 0.5f, reach - 0.1f);
        var inside = _enemies.Spawn(Light, wall + 1.49f * Vector3.UnitZ);
        var outside = _enemies.Spawn(Light, wall + 1.51f * Vector3.UnitZ);
        var turnTimes = new Dictionary<int, float>();
        var hoverEndTimes = new Dictionary<int, float>();
        var earlyPulses = new List<float>();
        var latePulses = new List<float>();
        int nextEvent = 0;
        bool triedWithOneInHand = false;
        int outboundTraces = 0;
        Vector3? Trace(Vector3 from, Vector3 to)
        {
            Assert.That(to.X, Is.GreaterThanOrEqualTo(from.X), "A return sweep traced cover.");
            outboundTraces++;
            return HalfWall(from, to);
        }

        for (int i = 0; i < 250 && _axes.InFlight.Length > 0; i++)
        {
            Fly(Frame, Trace);
            for (; nextEvent < _events.All.Count; nextEvent++)
            {
                switch (_events.All[nextEvent])
                {
                    case AxeTurned turn:
                        turnTimes.Add(turn.Id, _now);
                        break;
                    case AxeHoverEnded end:
                        hoverEndTimes.Add(end.Id, _now);
                        break;
                    case AxeHit hit when hit.Pass == AxePass.Hover && hit.Id == early.Id && hit.EnemyId == inside.Id:
                        earlyPulses.Add(_now);
                        break;
                    case AxeHit hit when hit.Pass == AxePass.Hover && hit.Id == late.Id && hit.EnemyId == far[^1]:
                        latePulses.Add(_now);
                        break;
                }
            }

            if (_axes.InHand == 1 && !triedWithOneInHand)
            {
                Assert.That(_axes.TryThrowPair(Vector3.Zero, Aim, Damage, _now), Is.Zero);
                triedWithOneInHand = true;
            }
        }

        Assert.That(_axes.InHand, Is.EqualTo(2));
        Assert.That(triedWithOneInHand, Is.True);
        Assert.That(outboundTraces, Is.Positive);
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
        Assert.That(_events.Of<AxeCaught>().Select(caught => caught.Id), Is.EqualTo(new[] { early.Id, late.Id }));
        var turns = _events.Of<AxeTurned>();
        Assert.That(turns.Select(turn => turn.Id), Is.EqualTo(new[] { early.Id, late.Id }));
        Assert.That(Vector3.Distance(turns[0].Position, wall), Is.LessThan(0.0001f));
        Assert.That(turns[1].Position.Length(), Is.EqualTo(reach).Within(0.0001f));
        Assert.That(turns[1].Position, Is.EqualTo(late.TurnPoint));
        Assert.That(turnTimes[late.Id], Is.GreaterThan(turnTimes[early.Id]));
        Assert.That(Contacts(early.Id, AxePass.Out), Is.EqualTo(front.Take(3)));
        Assert.That(Contacts(late.Id, AxePass.Out), Is.EqualTo(far.Take(3)));
        Assert.That(Contacts(early.Id, AxePass.Back), Is.EqualTo(front.Reverse().Take(3)));
        Assert.That(Contacts(late.Id, AxePass.Back), Is.EqualTo(far.Reverse().Take(3)));
        Assert.That(Contacts(early.Id, AxePass.Hover),
            Is.EquivalentTo(Enumerable.Range(0, pulses).SelectMany(_ => front.Append(inside.Id))));
        Assert.That(Contacts(late.Id, AxePass.Hover),
            Is.EquivalentTo(Enumerable.Range(0, pulses).SelectMany(_ => far)));
        Assert.That(_events.Of<AxeHit>().Any(hit => hit.EnemyId == outside.Id), Is.False);
        AssertPulseTimes(earlyPulses, turnTimes[early.Id], hold, pulses);
        AssertPulseTimes(latePulses, turnTimes[late.Id], hold, pulses);
        Assert.That(hoverEndTimes.Count, Is.EqualTo(pulses == 0 ? 0 : 2));
        foreach (var end in hoverEndTimes)
        {
            Assert.That(end.Value - turnTimes[end.Key], Is.EqualTo(hold).Within(Frame + 0.0001f));
        }
    }

    [TestCase(5, 2f)]
    [TestCase(4, 2f)]
    [TestCase(3, 2.5f)]
    public void Splitter_OnlySuccessfulPairsCount_HeavyEdgeAndCleavingComposeAcrossBothFlights(int every, float multiplier)
    {
        LongArcTests.Learn(_stats, 4);
        Modify(PlayerStat.SplitterEvery, every);
        Modify(PlayerStat.SplitterDamageBonus, multiplier - 1f);
        Modify(PlayerStat.WeaponDamage, 0.12f, ModifierKind.PercentAdd);
        Modify(PlayerStat.AxeReturnDamage, 0.5f);
        Modify(PlayerStat.AxeReturnSlow, 0.25f);
        EnemyAgent contact = _enemies.Spawn(Resistant, Aim);
        for (int i = 1; i < every; i++)
        {
            _events.Clear();
            Launch(Aim);
            Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.All.False, $"Pair {i}");
            Assert.That(_axes.TryThrowPair(Vector3.Zero, Aim, Damage, _now), Is.Zero);
            Fly(2f);
            Assert.That(_events.Count<AxeHit>(), Is.Positive);
            Assert.That(_events.Count<AxeCaught>(), Is.EqualTo(2));
        }

        _enemies.Registry.Despawn(contact.Id);
        _events.Clear();
        Launch(2f * Vector3.UnitX);
        Axe early = _axes.InFlight[0];
        Axe late = _axes.InFlight[1];
        Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.All.True);
        var light = _enemies.Spawn(Light, early.TurnPoint * (WallX / early.TurnPoint.X));
        var resistant = _enemies.Spawn(Resistant, late.TurnPoint);
        resistant.DamageTaken.Base = 0.5f;
        var protectedBoss = _enemies.SpawnBoss(Boss, late.TurnPoint);
        protectedBoss.Health.SetExternalInvulnerable(true);
        float protectedHp = protectedBoss.Health.Current;

        Fly(0.75f, HalfWall);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_axes.InFlight[1].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(light.CrowdControl.SlowFraction, Is.Zero);
        Assert.That(resistant.CrowdControl.SlowFraction, Is.Zero);
        Fly(0.4f, HalfWall);
        Assert.That(_events.Single<AxeCaught>().Id, Is.EqualTo(early.Id));
        Assert.That(_axes.InFlight[0].Id, Is.EqualTo(late.Id));
        Assert.That(_axes.InFlight[0].DamageMultiplier, Is.EqualTo(multiplier));
        Assert.That(_axes.TryThrowPair(Vector3.Zero, Aim, Damage, _now), Is.Zero);
        Fly(1f, HalfWall);

        Assert.That(_axes.InHand, Is.EqualTo(2));
        Assert.That(_events.Of<AxeCaught>().Select(caught => caught.Id), Is.EqualTo(new[] { early.Id, late.Id }));
        float heavyDamage = Damage * 1.12f * multiplier;
        CheckHeavyContacts(early.Id, light.Id, heavyDamage);
        CheckHeavyContacts(late.Id, resistant.Id, heavyDamage * 0.5f);
        Assert.That(light.CrowdControl.SlowFraction, Is.EqualTo(0.25f));
        Assert.That(resistant.CrowdControl.SlowFraction, Is.EqualTo(0.25f));
        Assert.That(protectedBoss.Health.Current, Is.EqualTo(protectedHp));
        Assert.That(_enemies.IsMarked(protectedBoss.Id), Is.False);
        Assert.That(_events.Of<AxeHit>().Count(hit => hit.EnemyId == protectedBoss.Id && hit.Amount == 0f), Is.EqualTo(4));
        Assert.That(_intents.Knockbacks.Select(push => (push.Id, push.Distance)),
            Is.EqualTo(Enumerable.Repeat((light.Id, 1f), 4)));
        Assert.That(_intents.Knockbacks.Select(push => push.DirectionXZ),
            Is.All.EqualTo(Vector2.Normalize(new Vector2(light.Position.X, light.Position.Z))));

        _events.Clear();
        Launch(Aim);
        Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.All.False);
    }

    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void Rhythm_RealOutboundAndHoverKillsStackOnce_RefreshAtCap_AndExpireTogether(int cap)
    {
        LongArcTests.Learn(_stats, 4);
        Modify(PlayerStat.BattleRhythmMaxStacks, cap);
        Modify(PlayerStat.FireRate, 0.2f, ModifierKind.PercentAdd);
        var outbound = _enemies.Spawn(Fragile, 2f * Vector3.UnitX);
        var hover = _enemies.Spawn(Fragile, new Vector3(9.9f, 0f, 1.1f));
        var protectedTarget = _enemies.Spawn(Fragile, new Vector3(9.9f, 0f, -1.1f));
        protectedTarget.Health.SetExternalInvulnerable(true);
        _enemies.ApplyDamage(hover.Id, 6f, _now, _combat);
        Launch(Aim);
        Fly(0.25f);
        Assert.That(_events.Single<EnemyDied>().Id, Is.EqualTo(outbound.Id));
        AssertRhythm(1, 3f);
        Fly(0.75f);
        Assert.That(_events.Of<AxeHit>().Single(hit => hit.EnemyId == hover.Id).Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(_events.Of<AxeHit>().Any(hit => hit.EnemyId == protectedTarget.Id && hit.Amount == 0f), Is.True);
        Assert.That(protectedTarget.IsAlive, Is.True);
        Assert.That(_events.Of<EnemyDied>().Select(death => death.Id), Is.EqualTo(new[] { outbound.Id, hover.Id }));
        Assert.That(_axes.HitResolver.Resolve(AxeHitKind.OrdinaryReturn, hover.Id, Damage, _now, _combat, _enemies).Killed,
            Is.False, "The defeated target is still registered.");
        AssertCredits(2);
        AssertRhythm(2, 3f);
        Fly(0.625f);
        Assert.That(_axes.InHand, Is.EqualTo(2));

        for (int i = 3; i <= cap + 1; i++)
        {
            float before = _rhythm.RemainingSeconds;
            var target = _enemies.Spawn(Fragile, 2f * Vector3.UnitX);
            Launch(Aim);
            Fly(0.25f);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(before, Is.LessThan(3f));
            AssertCredits(1);
            AssertRhythm(Math.Min(i, cap), 3f);
            if (i <= cap)
            {
                Fly(1.375f);
                Assert.That(_axes.InHand, Is.EqualTo(2));
            }
        }

        Advance(2.875f);
        AssertRhythm(cap, 0.125f);
        Advance(0.125f);
        AssertRhythm(0, 0f);
        AssertCredits(0);
    }

    [Test]
    public void Cleanup_DiscardsInFlightHoverAndSplitterProgress_AndKeepsSwiftHands()
    {
        LongArcTests.Learn(_stats, 4);
        Modify(PlayerStat.SplitterEvery, 3f);
        Modify(PlayerStat.SplitterDamageBonus, 1.5f);
        Modify(PlayerStat.BattleRhythmMaxStacks, 3f);
        Modify(PlayerStat.FireRate, 0.2f, ModifierKind.PercentAdd);
        Launch(Aim);
        Fly(2f);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        var target = _enemies.Spawn(Fragile, 2f * Vector3.UnitX);
        Launch(Aim);
        Fly(0.75f);
        Assert.That(target.IsAlive, Is.False);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        AssertRhythm(1, 3f);

        _axes.Clear();
        _rhythm.Reset();
        _events.Clear();
        Fly(0.5f);
        Assert.That(_events.All, Is.Empty);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        AssertRhythm(0, 0f);
        for (int pair = 1; pair <= 3; pair++)
        {
            _events.Clear();
            Launch(Aim);
            Assert.That(_events.Of<AxeThrown>().Select(axe => axe.IsHeavy), Is.EqualTo(new[] { pair == 3, pair == 3 }));
            Fly(2f);
            Assert.That(_axes.InHand, Is.EqualTo(2));
        }
    }

    [TestCase(0f)]
    [TestCase(0.15f)]
    public void CombatCadence_WaitsForBothAxesEvenWhenFireRateIsReady(float rhythmBonus)
    {
        // Feed the launch path the same PercentAdd value as capped Rhythm. Attribution and expiry
        // are exercised on the separately wired live kill callback above.
        RunSession session = StartSession(2f * Vector3.UnitX,
            new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, 0.2f),
            new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, rhythmBonus),
            new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, 2f),
            new ModifyStat(PlayerStat.LongArcHoverSeconds, ModifierKind.Flat, 0.5f),
            new ModifyStat(PlayerStat.LongArcHoverHits, ModifierKind.Flat, 2f));
        var snapshot = new WorldSnapshot(Capacity) { Dt = Frame, TraceCover = HalfWall };
        snapshot.AddEnemy() = new EnemySense
        {
            Id = _events.Single<EnemySpawned>().Id,
            Position = 2f * Vector3.UnitX,
            HasLineOfSight = true,
        };
        RunUntil(session, snapshot, () => _events.Count<AxeThrown>() == 2);
        float started = session.State.Time;
        RunUntil(session, snapshot, () => _events.Count<AxeCaught>() == 1);
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(1));
        RunUntil(session, snapshot, () => _events.Count<AxeCaught>() == 2);
        float caught = session.State.Time;
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(1));
        Assert.That(caught - started, Is.GreaterThan(1f / (BaseRate * (1.2f + rhythmBonus))));
        Assert.That(caught - started, Is.EqualTo(0.5f + 19.7f / (14f * (1.2f + rhythmBonus))).Within(2f * Frame));
        RunUntil(session, snapshot, () => _events.Count<AxeThrown>() == 4);
        Assert.That(session.State.Time - caught, Is.InRange(Frame * 0.9f, 3f * Frame));
    }

    [Test]
    public void Hound_PrioritizesLastAimedMark_ThenNearestMarked_ThenNearestToPlayer()
    {
        var aimedAt = 6f * Vector3.UnitX;
        var nearestMarked = 3f * Vector3.UnitX;
        var otherMarked = 5f * Vector3.UnitX;
        var nearestPlayer = 2f * Vector3.UnitZ;
        var spawns = new[]
        {
            new SpawnPlan.Entry(Quarry, aimedAt),
            new SpawnPlan.Entry(Light, nearestMarked),
            new SpawnPlan.Entry(Light, otherMarked),
            new SpawnPlan.Entry(Light, nearestPlayer),
        };
        RunSession session = StartSession(spawns,
            new ModifyStat(PlayerStat.WeaponRange, ModifierKind.Flat, 1f),
            new ModifyStat(PlayerStat.LongArcHoverSeconds, ModifierKind.Flat, 0.3f),
            new ModifyStat(PlayerStat.LongArcHoverHits, ModifierKind.Flat, 1f));
        var spawned = _events.Of<EnemySpawned>();
        int aimedId = spawned[0].Id;
        int markedId = spawned[1].Id;
        int nearestId = spawned[3].Id;
        int hound = _events.Single<PetSpawned>().Id;
        var snapshot = new WorldSnapshot(Capacity) { Dt = Frame, MoveInput = Vector2.UnitY };
        for (int i = 0; i < spawns.Length; i++)
        {
            snapshot.AddEnemy() = new EnemySense { Id = spawned[i].Id, Position = spawned[i].Position, HasLineOfSight = true };
        }

        snapshot.AddPet() = new EnemySense { Id = hound, Position = -3f * Vector3.UnitZ };
        session.Tick(snapshot);
        Assert.That(_events.Of<PetRetargeted>()[^1].EnemyId, Is.EqualTo(nearestId));
        session.FocusTarget(aimedAt);
        snapshot.MoveInput = Vector2.Zero;
        RunUntil(session, snapshot, () => _events.Count<AxeThrown>() == 2);
        snapshot.MoveInput = Vector2.UnitY;
        RunUntil(session, snapshot, () => _events.Count<AxeCaught>() == 2);
        Assert.That(_events.Of<AxeHit>().Where(hit => hit.Pass == AxePass.Back).Select(hit => hit.EnemyId),
            Is.EquivalentTo(new[] { aimedId, aimedId, markedId, markedId, spawned[2].Id, spawned[2].Id }));
        Assert.That(_events.Of<PetRetargeted>()[^1].EnemyId, Is.EqualTo(aimedId));

        snapshot.Pets[0].Position = aimedAt;
        RunUntil(session, snapshot, () => _events.Count<PetBit>() == 1);
        Assert.That(_events.Single<PetBit>().EnemyId, Is.EqualTo(aimedId));
        Assert.That(_events.Single<EnemyDied>().Id, Is.EqualTo(aimedId));
        snapshot.Pets[0].Position = nearestMarked;
        RunUntil(session, snapshot, () => _events.Of<PetRetargeted>()[^1].EnemyId == markedId);

        // The Hound is still closer to the former quarry when the last marks wear off.
        Assert.That(Vector3.Distance(snapshot.Pets[0].Position, nearestPlayer), Is.GreaterThan(3f));
        RunUntil(session, snapshot, () => _events.Of<PetRetargeted>()[^1].EnemyId == nearestId, maxFrames: 500);
        Assert.That(_events.Of<PetRetargeted>().Select(target => target.EnemyId),
            Is.EqualTo(new[] { nearestId, aimedId, markedId, nearestId }));
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
    }

    private void AssertRhythm(int stacks, float remaining)
    {
        Assert.That(_rhythm.Stacks, Is.EqualTo(stacks));
        Assert.That(_rhythm.RemainingSeconds, Is.EqualTo(remaining).Within(0.0001f));
        Assert.That(_combat.Weapon.FireRate.Value, Is.EqualTo(BaseRate * (1.2f + 0.05f * stacks)).Within(0.0001f));
        Assert.That(_status.Count, Is.EqualTo(stacks == 0 ? 0 : 1));
        if (stacks > 0)
        {
            Assert.That(_status[0].Id.Value, Is.EqualTo(BattleRhythm.StatusKey));
            Assert.That(_status[0].Stacks, Is.EqualTo(stacks));
            Assert.That(_status[0].Remaining, Is.EqualTo(remaining).Within(0.0001f));
        }
    }

    private static void AssertPulseTimes(List<float> times, float turnedAt, float hold, int pulses)
    {
        Assert.That(times, Has.Count.EqualTo(pulses));
        for (int i = 0; i < pulses; i++)
        {
            Assert.That(times[i] - turnedAt, Is.EqualTo(hold * (i + 1) / pulses).Within(Frame + 0.0001f));
        }
    }

    private void AssertCredits(int count)
    {
        var deaths = new EnemyDeath[Capacity];
        Assert.That(_enemies.DrainDeaths(deaths), Is.EqualTo(count));
        Assert.That(_enemies.DrainXp(), Is.EqualTo(5f * count));
        Assert.That(_enemies.DrainDeaths(deaths), Is.Zero);
        Assert.That(_enemies.DrainXp(), Is.Zero);
    }

    private void CheckHeavyContacts(int axe, int enemy, float damage)
    {
        var hits = _events.Of<AxeHit>().Where(hit => hit.Id == axe && hit.EnemyId == enemy).ToArray();
        Assert.That(hits.Select(hit => hit.Pass), Is.EqualTo(new[] { AxePass.Out, AxePass.Hover, AxePass.Hover, AxePass.Back }));
        foreach (AxeHit hit in hits)
        {
            float expected = hit.Pass == AxePass.Back ? damage * 1.5f : damage;
            Assert.That(hit.Amount, Is.EqualTo(expected).Within(0.0001f));
        }
    }

    private IEnumerable<int> Contacts(int axe, AxePass pass) =>
        _events.Of<AxeHit>().Where(hit => hit.Id == axe && hit.Pass == pass).Select(hit => hit.EnemyId);

    private int[] SpawnLine(Vector3 line, params float[] distances) =>
        distances.Select(distance => _enemies.Spawn(Light, line * distance).Id).ToArray();

    private void Modify(PlayerStat stat, float value, ModifierKind kind = ModifierKind.Flat) =>
        new ModifyStatHandler(_stats).Apply(new ModifyStat(stat, kind, value), this);

    private void Launch(Vector3 target) =>
        Assert.That(_axes.TryThrowPair(Vector3.Zero, target, _combat.Weapon.Damage.Value, _now), Is.EqualTo(2));

    private void Fly(float dt, Func<Vector3, Vector3, Vector3?> trace = null)
    {
        Advance(dt);
        _axes.Tick(dt, _now, Vector3.Zero, _combat, _enemies, trace);
    }

    private void Advance(float dt)
    {
        _now += dt;
        _status.Tick(dt);
        _rhythm.Tick(_now);
    }

    private static Vector3? HalfWall(Vector3 from, Vector3 to) =>
        from.X < WallX && to.X >= WallX && to.Z > 0f
            ? Vector3.Lerp(from, to, (WallX - from.X) / (to.X - from.X))
            : null;

    private RunSession StartSession(Vector3 target, params IEffect[] effects) =>
        StartSession(new[] { new SpawnPlan.Entry(Light, target) }, effects);

    private RunSession StartSession(SpawnPlan.Entry[] spawns, params IEffect[] effects)
    {
        var skill = new SkillSpec(new ContentId("skill.test.axe-passives"), new LocKey("skill.test.name"),
            new LocKey("skill.test.description"), SkillKind.Passive, effects);
        var tree = new SkillTreeSpec(new ContentId("tree.test.beastmaster"), _character.Id, new[]
        {
            Branch("tree.test.axes", skill.Id),
            Branch("tree.test.beasts", new ContentId("skill.test.beast")),
            Branch("tree.test.wild", new ContentId("skill.test.wild")),
        });
        var catalog = Catalog(new[] { skill, Filler("skill.test.beast"), Filler("skill.test.wild") }, new[] { tree });
        var random = new FixedRandom(99);
        var session = new RunSession(catalog, random, _events, _intents,
            new RunRecorder(random, new FixedClock(default), _events), Capacity, Capacity, Capacity);
        var learned = new RunSnapshot(RunSnapshot.CurrentVersion, Mode, _character.Id, 99, 1,
            new RandomState(0, 0, 0, 0, 0), 100f, 0f, 0f, default, 2, 0f, 0, new[] { skill.Id },
            new ContentId[SkillRunner.MaxManualSlots], default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
        session.Start(new RunConfig(Mode, _character.Id, 99, 1, new SpawnPlan(spawns), learned));
        return session;
    }

    private static SkillBranchSpec Branch(string key, ContentId id) =>
        new(new LocKey(key), new IReadOnlyList<ContentId>[] { new[] { id } });

    private static void RunUntil(RunSession session, WorldSnapshot snapshot, Func<bool> done, Vector3 velocity = default,
        int maxFrames = 250)
    {
        snapshot.PlayerVelocity = velocity;
        for (int i = 0; i < maxFrames && !done(); i++)
        {
            snapshot.PlayerPosition += velocity * Frame;
            session.Tick(snapshot);
        }

        Assert.That(done(), Is.True, $"The run reached its expected event within {maxFrames * Frame} simulated seconds.");
    }

    private ContentCatalog Catalog(SkillSpec[] skills = null, SkillTreeSpec[] trees = null) =>
        new(new[] { _character },
            new[] { Body(Light, 1000f), Body(Resistant, 1000f), Body(Fragile, 12f), Body(Quarry, 30f),
                Body(BossBody, 1000f, EnemyBehaviourKind.Boss) },
            new[] { new ModeSpec(Mode, new LocKey("mode.passives.name"), 1, true, 0,
                Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>()) },
            skills, trees, bosses: new[] { new BossSpec(Boss, BossBody, new[] { new BossPhaseSpec(1f) }, 1.5f) });

    private static SkillSpec Filler(string id) => new(new ContentId(id), new LocKey(id + ".name"),
        new LocKey(id + ".description"), SkillKind.Passive,
        new IEffect[] { new ModifyStat(PlayerStat.MaxHp, ModifierKind.Flat, 1f) });

    private static EnemySpec Body(ContentId id, float hp, EnemyBehaviourKind kind = EnemyBehaviourKind.Static) =>
        new(id, new LocKey(id.Value + ".name"), hp, 2f, 1, 4, 5f, false, 8f, 1.5f, 0.6f, 0.8f,
            30f, kind, bodyRadius: 0.05f, isLight: id == Light);
}
