using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Run;

[TestFixture]
public sealed class AxeMasterLifecycleTests
{
    private const int Capacity = 16;
    private static readonly ContentId Hero = new("character.beastmaster");
    private static readonly ContentId Mode = new("mode.test");
    private static readonly ContentId Path = new("path.axe-master");
    private static readonly ContentId Enemy = new("enemy.target");
    private static readonly ContentId PounceId = new("skill.pounce");
    private static readonly ContentId HurlId = new("skill.hurl");
    private static readonly ContentId FasterHurl = new("skill.hurl.faster");
    private static readonly ContentId Rhythm = new("skill.rhythm");
    private static readonly ContentId Whirl = new("skill.whirl");
    private static readonly ContentId Storm = new("skill.storm");
    private static readonly ContentId Longer = new("skill.storm.longer");
    private static readonly ContentId Stronger = new("skill.storm.stronger");
    private static readonly ContentId Arc = new("skill.arc");
    private static readonly ContentId Split = new("skill.split");

    private RecordingEvents _events;
    private RecordingIntents _intents;
    private FixedClock _wallClock;
    private RunSession _session;
    private WorldSnapshot _world;
    private RunState State => _session.State;

    [Test]
    public void NoRanks_OrdinaryPairAndOneHound_ChoiceCanReopen()
    {
        Start(Array.Empty<ContentId>(), hp: 5f);
        _session.ChoosePath(Path);
        _session.CastSkillNow(Whirl);
        Tick(0.125f);
        Tick(0.125f);
        Tick(0.5f);
        Assert.That(_events.Count<PetSpawned>(), Is.EqualTo(1));
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(State.Xp, Is.EqualTo(12f));
        Assert.That(State.StatusCount, Is.Zero);
        _session.End();
        AssertClean();
        Restart(Saved(Array.Empty<ContentId>()));
        Assert.That(State.IsPathChoiceOpen, Is.True);
    }

    [Test]
    public void SimultaneousAuto_PounceFirstThenOneEveryHalfSecond_NewAttacksStartAtZero()
    {
        Start(new[] { PounceId }, count: 3);
        Tick(0.125f);
        Tick(0.125f);
        _session.ChoosePath(Path);
        _session.TakeNode(HurlId);
        _session.TakeNode(Whirl);
        _session.TakeNode(Storm);
        for (int i = 0; i < State.OwnedActiveCount; i++)
        {
            Assert.That(State.IsAutoCast(State.SkillIdAt(i)), Is.True);
        }

        // The airborne pair marks the first target this tick. All four predicates are true.
        _world.Enemies[1].Position = Vector3.UnitX;
        _world.Enemies[2].Position = -Vector3.UnitX;
        Tick(0.5f);
        Assert.That(_events.Single<PetPounced>().EnemyId, Is.EqualTo(_world.Enemies[0].Id));
        Assert.That(_events.Single<SkillCast>().SkillId, Is.EqualTo(PounceId));
        NextAuto(2, HurlId);
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        Assert.That(State.HurlFlight.Position, Is.EqualTo(_world.PlayerPosition));
        NextAuto(3, Whirl);
        Assert.That(State.HurlFlight.Position.Length(), Is.EqualTo(4f).Within(0.001f));
        Assert.That(State.WhirlingAxes.IsActive, Is.True);
        Assert.That(State.WhirlingAxes.ElapsedSeconds, Is.Zero);
        NextAuto(4, Storm);
        Assert.That(State.WhirlingAxes.ElapsedSeconds, Is.EqualTo(0.5f));
        Assert.That(State.AxeStorm.Until, Is.EqualTo(State.Time + 6f));
        Assert.That(State.StatusAt(0).Remaining, Is.EqualTo(6f));
    }

    private void NextAuto(int count, ContentId id)
    {
        Tick(0.375f);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(count - 1));
        Tick(0.125f);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(count));
        SkillCast cast = _events.Of<SkillCast>()[count - 1];
        Assert.That(cast.SkillId, Is.EqualTo(id));
        Assert.That(cast.WasAuto, Is.True);
    }

    [Test]
    public void RejectionConsumesNothing_ManualBypassesCount_UpgradeOnlyChangesNextDeadline()
    {
        Start(new[] { HurlId });
        Move();
        _world.Enemies[0].BehindCover = true;
        Tick(0.125f);
        _session.CastSkillNow(HurlId);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        Assert.That(State.IsSkillReady(0), Is.True);
        _world.Enemies[0].BehindCover = false;
        Tick(0.125f);
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        _session.CastSkillNow(HurlId);
        Assert.That(_events.Single<SkillCast>().WasAuto, Is.False);
        Assert.That(_events.Single<SkillCast>().Cooldown, Is.EqualTo(10f));
        _session.TakeNode(FasterHurl);
        Assert.That(State.SkillCooldownSeconds(0), Is.EqualTo(8f));
        _session.SetAutoCast(HurlId, false);
        _session.SetAutoCast(HurlId, true);
        _session.SetAutoCast(HurlId, false);
        Tick(9.875f);
        _session.CastSkill(0);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
        Assert.That(State.IsSkillReady(0), Is.False);
        Tick(0.125f);
        _session.CastSkill(0);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(2));
        Assert.That(_events.Of<SkillCast>()[1].Cooldown, Is.EqualTo(8f));
    }

    [Test]
    public void RejectedCommandLeavesAutoReady_ManualCastStartsTheSharedGap()
    {
        Start(new[] { HurlId, Storm, Whirl }, count: 3);
        Move();
        _world.Enemies[0].BehindCover = true;
        _world.Enemies[1].BehindCover = true;
        _world.Enemies[2].BehindCover = true;
        Tick(0.125f);
        _session.CastSkillNow(HurlId);
        _world.Enemies[0].BehindCover = false;
        Tick(0.125f);
        Assert.That(_events.Single<SkillCast>().SkillId, Is.EqualTo(Storm));
        _world.Enemies[1].BehindCover = false;
        _world.Enemies[2].BehindCover = false;
        Tick(0.25f);
        _session.CastSkillNow(Whirl);
        Assert.That(_events.Of<SkillCast>()[1].WasAuto, Is.False);
        NextAuto(3, HurlId);
    }

    [Test]
    public void ManualSpin_RecallsPair_PreservesHurlAndBlocksDrawUntilReleased()
    {
        Start(new[] { HurlId, Whirl });
        Tick(0.125f);
        Tick(0.125f);
        Assert.That(State.InFlightAxes.Length, Is.EqualTo(2));
        Assert.That(State.InFlightAxes[0].Position, Is.EqualTo(Vector3.Zero));
        _session.CastSkillNow(HurlId);
        Assert.That(State.InFlightAxes.Length, Is.EqualTo(2));
        _session.CastSkillNow(Whirl);
        Assert.That(_events.Count<AxeCaught>(), Is.EqualTo(2));
        Assert.That(State.InFlightAxes.Length, Is.Zero);
        Assert.That(State.AxesInHand, Is.Zero);
        _world.PlayerPosition = 3f * Vector3.UnitZ;
        _world.TraceCover = (_, _) => 4f * Vector3.UnitZ;
        Tick(0.5f);
        Assert.That(State.WhirlingAxes.Position, Is.EqualTo(_world.PlayerPosition));
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Spin));
        Assert.That(State.HurlFlight.TurnPoint, Is.EqualTo(4f * Vector3.UnitZ));
        Tick(1f);
        Assert.That(State.AxesInHand, Is.EqualTo(2));
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(1));
        Assert.That(_events.Count<AxeThrown>(), Is.EqualTo(2));
        Tick(0.125f);
        Assert.That(_events.Count<PlayerAttacked>(), Is.EqualTo(2));
        _session.End();
        AssertClean();
    }

    [Test]
    public void KillBeforeAuto_RemovesTrigger_OneReward_RhythmAndStormExpireIndependently()
    {
        Start(new[] { Rhythm, HurlId, Storm, Longer, Stronger }, hp: 5f, count: 3);
        _world.Enemies[1].Position = Vector3.UnitX * 5f;
        _world.Enemies[2].Position = -Vector3.UnitX * 5f;
        _session.CastSkillNow(Storm);
        Tick(0.125f);
        Tick(0.125f);
        Tick(0.25f);
        Assert.That(_events.Single<SkillCast>().SkillId, Is.EqualTo(Storm));
        Assert.That(State.IsSkillReady(0), Is.True);
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(State.Xp, Is.EqualTo(12f));
        Assert.That(State.StatusCount, Is.EqualTo(2));
        Assert.That(State.StatusAt(0).Id.Value, Is.EqualTo(AxeStormHandler.StatusKey));
        Assert.That(State.StatusAt(1).Id.Value, Is.EqualTo(BattleRhythm.StatusKey));
        Assert.That(State.StatusAt(1).Stacks, Is.EqualTo(1));
        Assert.That(State.StatusAt(1).Remaining, Is.EqualTo(3f));
        float distance = State.InFlightAxes[0].Position.Length();
        // Pause skips the session entirely. Resume takes only the next simulation step.
        float time = State.Time;
        _wallClock.Advance(TimeSpan.FromMinutes(1));
        Assert.That(State.Time, Is.EqualTo(time));
        Assert.That(State.StatusAt(0).Remaining, Is.EqualTo(7.5f));
        Assert.That(State.SkillCooldownFraction(1), Is.EqualTo(29.5f / 30f));
        Assert.That(State.InFlightAxes[0].Position.Length(), Is.EqualTo(distance));

        Move();
        Tick(0.125f);
        Assert.That(State.Time, Is.EqualTo(time + 0.125f));
        Assert.That(State.StatusAt(1).Remaining, Is.EqualTo(2.875f));
        Assert.That(State.InFlightAxes[0].Position.Length() - distance, Is.EqualTo(2.1f).Within(0.001f));
        Tick(2.875f);
        Assert.That(State.StatusCount, Is.EqualTo(1));
        Assert.That(State.StatusAt(0).Remaining, Is.EqualTo(4.5f));
        Tick(4.5f);
        AssertClean();
    }

    [Test]
    public void StormAtContact_AppliesOnceToAirbornePairHurlAndWhirl_ExpiresBeforeCombat()
    {
        Start(new[] { HurlId, Whirl, Storm, Longer, Stronger });
        _session.SetAutoCast(Storm, false);
        Tick(0.125f);
        Tick(0.125f);
        Assert.That(State.InFlightAxes[0].Damage, Is.EqualTo(6f));
        _session.CastSkill(0);
        Tick(0.25f);
        Assert.That(_events.Of<AxeHit>()[0].Amount, Is.EqualTo(7.8f).Within(0.001f));
        _session.CastSkillNow(HurlId);
        _session.CastSkillNow(Whirl);
        _world.TraceCover = (_, _) => 4f * Vector3.UnitZ;
        _world.PlayerPosition = 3f * Vector3.UnitZ;
        int hits = _events.Count<EnemyDamaged>();
        Tick(0.625f);
        Assert.That(_events.Single<HurlHit>().Amount, Is.EqualTo(7.8f).Within(0.001f));
        Assert.That(_events.Of<EnemyDamaged>()[hits + 1].Amount, Is.EqualTo(6.24f).Within(0.001f));
        Move();
        Tick(6.625f);
        _world.TraceCover = null;
        _world.PlayerPosition = Vector3.Zero;
        _world.MoveInput = Vector2.Zero;
        _world.PlayerVelocity = Vector3.Zero;
        Tick(0.125f);
        Tick(0.125f);
        Assert.That(State.AxeStorm.Active, Is.True);
        Assert.That(State.InFlightAxes[0].Position, Is.EqualTo(Vector3.Zero));
        Tick(0.25f);
        Assert.That(State.AxeStorm.Active, Is.False);
        Assert.That(State.InFlightAxes[0].Position.Length(), Is.EqualTo(2f).Within(0.001f));
        Assert.That(State.InFlightAxes[0].Damage, Is.EqualTo(6f));
        Tick(0.5f);
        Assert.That(_events.Of<AxeHit>()[^1].Amount, Is.EqualTo(6f));
    }

    [Test]
    public void Defeat_StopsAllEffectsAndPaysOnce()
    {
        Start(new[] { Whirl, Storm, HurlId }, lethalChaser: true);
        _world.Enemies[0].Position = Vector3.UnitZ;
        Tick(0.0625f);
        _session.CastSkillNow(HurlId);
        _session.CastSkillNow(Whirl);
        Assert.That(State.AxeStorm.Active && State.WhirlingAxes.IsActive, Is.True);
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        for (int i = 0; i < 20 && _session.IsRunning; i++)
        {
            Tick(0.0625f);
        }
        Assert.That(_session.IsRunning, Is.False);
        Assert.That(State.PlayerHp, Is.Zero);
        AssertClean();
        _session.End();
        Assert.That(_events.Count<ShardsAwarded>(), Is.EqualTo(1));
        Assert.That(_events.Count<RunEnded>(), Is.EqualTo(1));
    }

    [Test]
    public void EndAndRepeatedContinue_ClearTransientState_ReapplyLearnedParametersOnce()
    {
        ContentId[] taken = { Arc, HurlId, FasterHurl, Rhythm, Whirl, Storm, Longer, Stronger };
        Start(taken);
        var saved = Saved(taken, new[] { HurlId, Storm });
        for (int i = 0; i < 2; i++)
        {
            _session.End();
            AssertClean();
            Restart(saved);
            AssertClean();
            Assert.That(State.PathId, Is.EqualTo(Path));
            Assert.That(State.SkillPoints, Is.EqualTo(19 - taken.Length));
            Assert.That(State.PlayerHp, Is.EqualTo(61f));
            Assert.That(State.OwnedActiveCount, Is.EqualTo(3));
            Assert.That(State.SkillCooldownSeconds(0), Is.EqualTo(8f));
            Assert.That(State.IsSkillReady(0), Is.True);
            Assert.That(State.ManualSlotAt(0), Is.EqualTo(HurlId));
            Assert.That(State.ManualSlotAt(1), Is.EqualTo(Storm));
            Tick(0.125f);
            Tick(0.125f);
            Assert.That(State.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(9f).Within(0.001f));
            _session.CastSkill(0);
            _session.CastSkill(1);
            _session.CastSkillNow(Whirl);
            Tick(0.125f);
            Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
            Assert.That(State.WhirlingAxes.IsActive, Is.True);
            Assert.That(State.StatusAt(0).Remaining, Is.EqualTo(7.875f));
        }
        _session.End();
        AssertClean();
        Restart(null);
        AssertClean();
        Assert.That(State.OwnedActiveCount, Is.Zero);
        Assert.That(State.PathId, Is.EqualTo(default(ContentId)));
        Assert.That(State.TakenNodeCount, Is.Zero);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void Clear_InterruptsAttacksAndReleasesStatuses_VictoryOrPassage(int stages)
    {
        Start(new[] { Rhythm, Whirl, HurlId, Storm }, hp: 4f, stages: stages);
        _session.SetAutoCast(HurlId, false);
        _session.SetAutoCast(Storm, false);
        _session.CastSkillNow(Whirl);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        _world.SpawnPoints = new[] { 12f * Vector3.UnitZ };
        for (int i = 0; i < 100 && _events.Count<EnemySpawned>() == 0; i++)
        {
            Tick(0.125f);
        }
        _world.AddEnemy() = Sense(_events.Single<EnemySpawned>().Id, Vector3.UnitZ);
        Tick(0.125f);
        _session.CastSkill(0);
        _session.CastSkill(1);
        _session.CastSkillNow(Whirl);
        Assert.That(State.WhirlingAxes.IsActive, Is.True);
        Assert.That(State.AxeStorm.Active, Is.True);
        Tick(0.5f);
        Assert.That(_events.Count<EnemyDied>(), Is.EqualTo(1));
        Assert.That(_events.Count<StageCleared>(), Is.EqualTo(1));
        AssertClean();
        if (stages == 1)
        {
            Assert.That(_session.IsRunning, Is.False);
            Assert.That(_events.Count<ModeFinished>(), Is.EqualTo(1));
            Assert.That(_events.Count<RunEnded>(), Is.EqualTo(1));
            return;
        }

        _world.EnemyCount = 0;
        _world.HasGate = true;
        Tick(12f);
        Assert.That(State.IsSkillReady(0), Is.True);
        _session.CastSkillNow(Whirl);
        Tick(0.5f);
        _session.CastSkillNow(Whirl);
        Tick(0.5f);
        Assert.That(State.StageIndex, Is.EqualTo(2));
        _session.CastSkillNow(Whirl);
        AssertClean();
        Assert.That(State.PathId, Is.EqualTo(Path));
        Assert.That(State.ManualSlotAt(1), Is.EqualTo(Storm));
        Assert.That(State.IsSkillReady(2), Is.False);
        Assert.That(State.PlayerHp, Is.EqualTo(61f));
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(3));
        Assert.That(_events.Count<HurlPulsed>(), Is.Zero);
        RunSnapshot checkpoint = _events.Of<RunSnapshotTaken>()[^1].Snapshot;
        Assert.That(checkpoint.StageIndex, Is.EqualTo(2));
        Assert.That(checkpoint.TakenNodeIds, Is.EqualTo(State.TakenNodeIds));
        Assert.That(checkpoint.ManualSkillIds, Is.EqualTo(State.ManualSkillIds));
        Tick(2f);
        _session.CastSkillNow(Whirl);
        Assert.That(State.WhirlingAxes.IsActive, Is.True);
    }

    [Test]
    public void OverlappingAttacks_SteadyStateTickDoesNotAllocate()
    {
        Start(new[] { HurlId, Whirl, Storm, Rhythm }, silent: true);
        Move();
        Tick(0.01f);
        _session.CastSkillNow(HurlId);
        _session.CastSkillNow(Whirl);
        Assert.That(State.AxeStorm.Active && State.WhirlingAxes.IsActive, Is.True);
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Outbound));
        AllocationAssert.None(() => Tick(0.001f), 1000);
    }

    private void AssertClean()
    {
        Assert.That(State.InFlightAxes.Length, Is.Zero);
        Assert.That(State.AxesInHand, Is.EqualTo(2));
        Assert.That(State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(State.WhirlingAxes.IsActive, Is.False);
        Assert.That(State.AxeStorm.Active, Is.False);
        Assert.That(State.StatusCount, Is.Zero);
    }

    private void Tick(float dt)
    {
        _intents.Clear();
        _world.Dt = dt;
        _session.Tick(_world);
    }

    private void Move()
    {
        _world.MoveInput = Vector2.UnitX;
        _world.PlayerVelocity = Vector3.UnitX;
    }

    private void Start(ContentId[] taken, float hp = 1000f, int count = 1, int stages = 0, bool silent = false,
        bool lethalChaser = false)
    {
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        IDomainEvents events = silent ? new SilentEvents() : _events;
        var random = new FixedRandom(1, new float[1024]);
        _wallClock = new FixedClock(default);
        _session = new RunSession(Catalog(hp, stages, lethalChaser), random, events, _intents,
            new RunRecorder(random, _wallClock, events), Capacity, Capacity, 8);
        Restart(Saved(taken), stages > 0 ? 0 : count);
    }

    private void Restart(RunSnapshot? snapshot, int count = 1)
    {
        _events.Clear();
        _world = new WorldSnapshot(Capacity);
        var initial = new SpawnPlan.Entry[count];
        for (int i = 0; i < count; i++)
        {
            initial[i] = new SpawnPlan.Entry(Enemy, 4f * Vector3.UnitZ);
            _world.AddEnemy() = Sense(i + 1, initial[i].Position);
        }
        _session.Start(new RunConfig(Mode, Hero, 1, 1, new SpawnPlan(initial), snapshot));
    }

    private static EnemySense Sense(int id, Vector3 position) =>
        new() { Id = id, Position = position, HasLineOfSight = true };

    private static RunSnapshot Saved(ContentId[] taken, ContentId[] manual = null)
    {
        var slots = new ContentId[SkillRunner.MaxManualSlots];
        manual?.CopyTo(slots, 0);
        return new RunSnapshot(RunSnapshot.CurrentVersion, Mode, Hero, 1, 1, new RandomState(0, 0, 0, 0, 0),
            61f, 0f, 120f, default, 20, 0f, 19 - taken.Length, taken, slots, default,
            Array.Empty<ContentId>(), Array.Empty<ContentId>(), Array.Empty<ContentId>());
    }

    private static ContentCatalog Catalog(float hp, int stages, bool lethalChaser)
    {
        var character = new CharacterSpec(Hero, new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 6f, 1f, 8f, 360f, 0f, shotRadius: 0.5f,
                firesWhileMoving: false, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f),
            pathIds: new[] { Path }, pathOpensAtLevel: 11,
            pet: new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f));
        var enemy = new EnemySpec(Enemy, new LocKey("enemy.name"), hp, 2f, 1, 4, 12f, false,
            lethalChaser ? 100f : 8f, 1.2f, 0.4f, 0.6f, 30f,
            lethalChaser ? EnemyBehaviourKind.Chaser : EnemyBehaviourKind.Static);
        var mode = new ModeSpec(Mode, new LocKey("mode.name"), 1, stages == 0, stages,
            Scalings.Design(), Scalings.Xp(), stages == 0 ? Array.Empty<RosterEntry>() : new[] { new RosterEntry(Enemy, 1) },
            new[] { new ArenaEntry(new ContentId("arena.test")) }, hasFreePick: true, hasSanctum: false,
            scriptedStages: stages == 0 ? null : new[] { new ScriptedStage(1, new[] { new ScriptedSpawn(1, Enemy, 1) }) });
        var claws = new ContentId("skill.claws");
        var hide = new ContentId("skill.hide");
        var skills = new[]
        {
            Active(PounceId, 8f, TriggerField.MarkedInPounceReach, 1, new Pounce(3f, 6f, 2f, 0.8f, 0.35f)),
            Node(claws, Flat(PlayerStat.WeaponDamage, 1f)),
            Node(hide, Flat(PlayerStat.MaxHp, 1f)),
            Node(Arc, Flat(PlayerStat.WeaponRange, 1f)),
            Active(HurlId, 10f, TriggerField.EligibleEnemiesInAxeRange, 3, new Hurl()),
            Node(FasterHurl, new ModifySkillCooldown(HurlId, ModifierKind.Flat, -2f), HurlId),
            Node(Split, Flat(PlayerStat.SplitterEvery, 5f)),
            Node(Rhythm, Flat(PlayerStat.BattleRhythmMaxStacks, 3f)),
            Active(Whirl, 12f, TriggerField.EligibleEnemiesWithin2_5m, 2, new WhirlingAxes()),
            Active(Storm, 30f, TriggerField.EligibleEnemiesInAxeRange, 1, new AxeStorm()),
            Node(Longer, Flat(PlayerStat.AxeStormExtraSeconds, 2f), Storm),
            Node(Stronger, Flat(PlayerStat.AxeStormDamageBonus, 0.3f), Longer),
        };
        var tree = new SkillTreeSpec(new ContentId("tree.test"), Hero,
            new[] { Branch(PounceId), Branch(claws), Branch(hide) });
        var path = new PathSpec(Path, Hero, new LocKey("path.name"), new LocKey("path.desc"), new[]
        {
            new PathSkillSpec(Branch(Arc), 11), new PathSkillSpec(Branch(HurlId, FasterHurl), 11),
            new PathSkillSpec(Branch(Split), 14), new PathSkillSpec(Branch(Rhythm), 14),
            new PathSkillSpec(Branch(Whirl), 17), new PathSkillSpec(Branch(Storm, Longer, Stronger), 20),
        });
        return new ContentCatalog(new[] { character }, new[] { enemy }, new[] { mode }, skills,
            new[] { tree }, paths: new[] { path });
    }

    private static SkillBranchSpec Branch(params ContentId[] ids)
    {
        var tiers = new IReadOnlyList<ContentId>[ids.Length];
        for (int i = 0; i < ids.Length; i++)
        {
            tiers[i] = new[] { ids[i] };
        }
        return new SkillBranchSpec(new LocKey(ids[0].Value), tiers);
    }

    private static ModifyStat Flat(PlayerStat stat, float value) => new(stat, ModifierKind.Flat, value);

    private static SkillSpec Node(ContentId id, IEffect effect, ContentId parent = default) =>
        new(id, new LocKey(id.Value + ".name"), new LocKey(id.Value + ".desc"),
            parent == default ? SkillKind.Passive : SkillKind.Upgrade, new[] { effect }, parentId: parent);

    private static SkillSpec Active(ContentId id, float cooldown, TriggerField field, int count, IEffect effect) =>
        new(id, new LocKey(id.Value + ".name"), new LocKey(id.Value + ".desc"), SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(cooldown, new TriggerSpec(new[] { new TriggerClause(field, TriggerComparison.AtLeast, count) }),
                new[] { effect }));
}
