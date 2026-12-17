using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Ai;

public sealed class BondF6Tests
{
    private readonly ContentId _id = new("skill.maul");
    private readonly ContentId _foe = new("enemy.test");
    private readonly ContentId _boss = new("boss.test");
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f);
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private SimulatedClock _clock;
    private EffectRegistry _effects;
    private SkillRunner _skills;
    private MaulHandler _handler;
    private PetAgent Lead => _pets.Pets[0];

    [SetUp]
    public void Setup()
    {
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        _clock = new SimulatedClock();
        _pets = new PetSystem(_hound, _events, _intents);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        _combat = new PlayerCombat(Hero(), _events, _intents, 16);
        var boss = new BossSpec(_boss, _foe, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.5f) }, 1f);
        var catalog = new ContentCatalog(new[] { Hero() }, new[] { Foe() }, bosses: new[] { boss });
        _enemies = new EnemySystem(catalog, _events, new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        _handler = new MaulHandler(_pets, _enemies, _combat, _clock);
        _effects = new EffectRegistry();
        _effects.Register<Maul>(_handler);
        _skills = new SkillRunner(_effects, _combat.Blackboard, _events);
        _effects.Register<ModifySkillCooldown>(new ModifySkillCooldownHandler(_skills));
        _skills.Add(Active());
    }

    private EnemySpec Foe(float hp = 100f, bool elite = false) => new(_foe, new LocKey("enemy.test"),
        hp, 2f, 1, 4, 5f, elite, 8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser, isLight: !elite);

    private CharacterSpec Hero(ContentId[] paths = null) => new(new ContentId("hero.bond"),
        new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
        new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
        new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
        new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
        pathIds: paths, pathOpensAtLevel: paths == null ? 0 : 11, pet: _hound);

    private SkillSpec Active()
    {
        var cast = new Maul(1);
        var key = new LocKey("skill.test");
        var clause = new TriggerClause(BondTrigger.MarkedBiteReady, new LocKey("trigger.markedBiteReady.atLeast"));
        return new SkillSpec(_id, key, key, SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(cast.Cooldown, new TriggerSpec(new[] { clause }), new IEffect[] { cast }));
    }

    private void Upgrade(int rank)
    {
        foreach (IEffect effect in Maul.UpgradeEffects(_id, rank))
        {
            _effects.Apply(effect, this);
        }
    }

    private void Rank(int rank)
    {
        for (int i = 2; i <= rank; i++)
        {
            Upgrade(i);
        }
    }

    private EnemyAgent At(float x = 1f) => _enemies.Spawn(_foe, Lead.Position + Vector3.UnitX * x);

    private bool Cast() => _skills.CastNow(_id, _clock.Now);

    private void Tick(float now)
    {
        float dt = now - _clock.Now;
        _clock.Now = now;
        _pets.Tick(dt, now, Vector3.Zero, _enemies, _combat);
    }

    [TestCase(1, 3, 10f)]
    [TestCase(2, 4, 10f)]
    [TestCase(3, 4, 10f)]
    [TestCase(4, 4, 8f)]
    public void Ranks_ExactEdgesEachContactAndCooldown(int rank, int count, float cooldown)
    {
        Rank(rank);
        EnemyAgent target = At(1.4f);
        Assert.That(Cast(), Is.True);
        Assert.That(_skills.EffectiveCooldownOf(0), Is.EqualTo(cooldown));
        Assert.That(_skills.IsReady(0), Is.False);
        float[] times = count == 3 ? new[] { 0.2f, 0.4f, 0.6f } : new[] { 0.15f, 0.3f, 0.45f, 0.6f };
        for (int i = 0; i < count; i++)
        {
            Tick(times[i] - 0.0001f);
            Assert.That(_events.Count<MaulHit>(), Is.EqualTo(i));
            Assert.That(target.CrowdControl.IsStunned, Is.False);
            Tick(times[i]);
            Tick(times[i]);
            var hits = _events.Of<MaulHit>();
            Assert.That(hits.Count, Is.EqualTo(i + 1));
            Assert.That(hits[i].Ordinal, Is.EqualTo(i + 1));
            Assert.That(hits[i].Count, Is.EqualTo(count));
            Assert.That(hits[i].PetId, Is.EqualTo(Lead.Id));
            Assert.That(hits[i].EnemyId, Is.EqualTo(target.Id));
            Assert.That(hits[i].DueAt, Is.EqualTo(times[i]));
            Assert.That(hits[i].Damage, Is.EqualTo(10.5f));
            Assert.That(hits[i].Applied, Is.EqualTo(10.5f));
            Assert.That(target.Health.Current, Is.EqualTo(100f - 10.5f * (i + 1)));
        }

        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(rank >= 3 ? 1f : 0f));
        Tick(0.9999f);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
        Tick(1f);
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        _clock.Now = cooldown - 0.0001f;
        Assert.That(Cast(), Is.False);
        _clock.Now = cooldown;
        Assert.That(Cast(), Is.True);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(2));
    }

    [Test]
    public void AutoRequiresMarkAndReplacesBite_ManualIgnoresBiteTimer()
    {
        EnemyAgent target = At();
        _pets.RefreshBondTriggers(_combat.Blackboard, 0f, _enemies.Registry, 0);
        _skills.Tick(0f, 0f);
        Assert.That(_skills.IsReady(0), Is.True);
        _enemies.Mark(target.Id, 4f);
        _pets.RefreshBondTriggers(_combat.Blackboard, 0f, _enemies.Registry, 0);
        _skills.Tick(0f, 0f);
        Assert.That(_skills.IsReady(0), Is.False);
        Tick(0f);
        Tick(0.6f);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(3));
        Tick(10f);
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        Assert.That(Cast(), Is.True);
    }

    [Test]
    public void InvalidRequests_DoNotSpend_ManualCanUseNearbyUnmarkedTarget()
    {
        Assert.That(Cast(), Is.False);
        EnemyAgent far = At(1.4001f);
        _enemies.Mark(far.Id, 3f);
        Assert.That(Cast(), Is.False);
        At().Health.ApplyDamage(1000f, 0f);
        Assert.That(Cast(), Is.False);
        Assert.That(_skills.IsReady(0), Is.True);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        EnemyAgent near = At();
        Assert.That(Cast(), Is.True);
        Assert.That(_handler.CanCast(new Maul(1)), Is.False);
        Tick(0.6f);
        Assert.That(near.Health.Current, Is.EqualTo(68.5f));
        Assert.That(far.Health.Current, Is.EqualTo(100f));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Hitch_LockedTarget_OrderedHits_StunExceptBoss(bool boss)
    {
        Rank(4);
        EnemyAgent target = boss ? _enemies.SpawnBoss(_boss, Lead.Position)
            : _enemies.Registry.Spawn(Foe(elite: true), Lead.Position);
        float before = target.Health.Current;
        _clock.Now = 12f;
        Assert.That(Cast(), Is.True);
        EnemyAgent other = At(0.5f);
        _enemies.Mark(other.Id, 5f);
        Tick(12.8f);
        var hits = _events.Of<MaulHit>();
        Assert.That(hits.Count, Is.EqualTo(4));
        for (int i = 0; i < hits.Count; i++)
        {
            Assert.That(hits[i].Ordinal, Is.EqualTo(i + 1));
            Assert.That(hits[i].DueAt, Is.EqualTo(12f + (i + 1) * 0.15f).Within(0.00001f));
            Assert.That(hits[i].EnemyId, Is.EqualTo(target.Id));
        }
        Assert.That(target.Health.Current, Is.EqualTo(before - 42f));
        Assert.That(other.Health.Current, Is.EqualTo(100f));
        Assert.That(target.CrowdControl.IsStunned, Is.EqualTo(!boss));
        Assert.That(_events.Count<PetBit>(), Is.Zero);
    }

    [TestCase("swap")]
    [TestCase("fall")]
    [TestCase("heel")]
    [TestCase("stand")]
    [TestCase("stage")]
    [TestCase("range")]
    [TestCase("dead")]
    public void Cancel_NoGhostWhenAvailableAgain_NoRefund(string reason)
    {
        Rank(3);
        EnemyAgent target = At();
        Assert.That(Cast(), Is.True);
        Tick(0.15f);
        switch (reason)
        {
            case "swap":
                _pets.SwapTo(Vector3.Zero, 0.16f, 0.1f);
                break;
            case "fall":
                _pets.ApplyDamage(Lead.Id, 1000f, 0.16f, target.Id);
                break;
            case "heel":
                _pets.ApplyDamage(Lead.Id, 68f, 0.16f, target.Id);
                break;
            case "stand":
                new LastStandHandler(_pets).Apply(new LastStand(1), this);
                _pets.ApplyDamage(Lead.Id, 1000f, 0.16f, target.Id);
                break;
            case "stage":
                _pets.Clear();
                _pets.SpawnBeside(Vector3.Zero, 0.16f);
                break;
            case "range":
                Vector3 start = Lead.Position;
                MoveLead(start - Vector3.UnitX * 0.4001f);
                Tick(0.17f);
                MoveLead(start);
                break;
            case "dead":
                target.Health.ApplyDamage(1000f, 0.16f);
                break;
        }
        At(0.1f);
        Tick(0.3f);
        Tick(0.8f);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(1));
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Assert.That(_skills.IsReady(0), Is.False);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
    }

    private void MoveLead(Vector3 position)
    {
        var snapshot = new WorldSnapshot(16);
        ref EnemySense sense = ref snapshot.AddPet();
        sense.Id = Lead.Id;
        sense.Position = position;
        _pets.Ingest(snapshot);
    }

    [Test]
    public void CloakingAfterAcceptance_CancelsAndRefusesFreshCast()
    {
        var stalker = new StalkerSpec(2f, 0.05f, 1f, 45f, 3f, 8f, 0.5f, 1f, 2f);
        var spec = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Stalker, stalker: stalker);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { spec }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        EnemyAgent target = enemies.Spawn(_foe, Lead.Position);
        var handler = new MaulHandler(_pets, enemies, _combat, _clock);
        var cast = new Maul(3);
        Assert.That(handler.CanCast(cast), Is.True);
        handler.Apply(cast, this);
        // Start exactly at the stalker's lurk point, two metres behind a north-facing hero.
        var snapshot = new WorldSnapshot(16) { PlayerPosition = Lead.Position + Vector3.UnitZ * 2f };
        ref EnemySense sense = ref snapshot.AddEnemy();
        sense.Id = target.Id;
        sense.Position = Lead.Position;
        sense.HasLineOfSight = true;
        var shots = new ProjectileSystem(_events, 16);
        var lanes = new LaneSystem(_events);
        for (int i = 1; i <= 3; i++)
        {
            enemies.Ingest(snapshot);
            enemies.Tick(new EnemyTickContext(0.04f, i * 0.04f, _combat, _intents, _events, shots, enemies,
                lanes: lanes, playerFacing: Vector2.UnitY));
        }
        Assert.That(target.IsHidden, Is.True);
        _pets.Tick(0.12f, 0.12f, snapshot.PlayerPosition, enemies, _combat);
        Assert.That(handler.CanCast(cast), Is.False);
        Assert.That(target.Health.Current, Is.EqualTo(100f));
        enemies.ApplyDamage(target.Id, 1f, 0.13f, _combat);
        Assert.That(target.IsHidden, Is.False);
        _pets.Tick(0.48f, 0.6f, snapshot.PlayerPosition, enemies, _combat);
        Assert.That(_events.Count<MaulHit>(), Is.Zero);
        Assert.That(target.Health.Current, Is.EqualTo(99f));
    }

    [Test]
    public void DireReachAndDamage_AreLiveDuringApex()
    {
        new DeepBondHandler(_pets).Apply(new DeepBond(4), this);
        Assert.That(_pets.TryBeginApex(0f, 8f), Is.True);
        EnemyAgent far = At(1.8001f);
        Assert.That(Cast(), Is.False);
        EnemyAgent target = At(1.8f);
        Assert.That(Cast(), Is.True);
        Tick(0.6f);
        Assert.That(target.Health.Current, Is.EqualTo(100f - 3 * 9.8f * 1.5f).Within(0.0001f));
        Assert.That(far.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void JumpAndMaul_CannotOverlap_InEitherOrder()
    {
        var pounce = new Pounce(3f, 6f, 2f, 0.8f, 0.35f);
        At();
        _enemies.Mark(At(4f).Id, 5f);
        Assert.That(_pets.TryPounce(pounce, 0f, _enemies, _combat), Is.True);
        Assert.That(Cast(), Is.False);
        Tick(0.35f);
        At();
        Assert.That(Cast(), Is.True);
        _enemies.Mark(At(4f).Id, 5f);
        Assert.That(_pets.TryPounce(pounce, 0.35f, _enemies, _combat), Is.False);
        Assert.That(_events.Count<PetPounced>(), Is.EqualTo(1));
    }

    [Test]
    public void LethalSecondContact_OnlyActualDamageShared_NoFollowThrough()
    {
        new SharedBloodHandler(_pets).Apply(new SharedBlood(3), this);
        Lead.Health.ApplyDamage(20f, 0f);
        _combat.Health.ApplyDamage(20f, 0f);
        EnemyAgent target = At();
        target.Health.ApplyDamage(90f, 0f);
        target.Health.GrantShield(5f, this);
        Assert.That(Cast(), Is.True);
        Tick(0.6f);
        var hits = _events.Of<MaulHit>();
        Assert.That(hits.Count, Is.EqualTo(2));
        Assert.That(hits[1].Applied, Is.EqualTo(4.5f));
        Assert.That(Lead.Health.Current, Is.EqualTo(53f).Within(0.0001f));
        Assert.That(_combat.Health.Current, Is.EqualTo(80.75f).Within(0.0001f));
    }

    [Test]
    public void FeralBite_EverySecondContact_LongerStunWins()
    {
        Rank(3);
        _pets.LeadStats.Resolve(PlayerStat.PetBiteStunEvery).Base = 2f;
        _pets.LeadStats.Resolve(PlayerStat.PetBiteStunSeconds).Base = 1.5f;
        EnemyAgent target = At();
        Assert.That(Cast(), Is.True);
        Tick(0.15f);
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Tick(0.3f);
        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(1.5f));
        Tick(0.6f);
        Assert.That(target.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(1.5f));
    }

    [Test]
    public void BlockedFinalHit_NoStun()
    {
        Rank(3);
        EnemyAgent target = At();
        Assert.That(Cast(), Is.True);
        Tick(0.45f);
        target.Health.SetExternalInvulnerable(true);
        Tick(0.6f);
        Assert.That(target.CrowdControl.IsStunned, Is.False);
        Assert.That(_events.Of<MaulHit>()[3].Applied, Is.Zero);
    }

    [Test]
    public void UpgradeDuringCast_OnlyChangesNextCast()
    {
        At();
        Assert.That(Cast(), Is.True);
        Rank(4);
        Tick(0.6f);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(3));
        _clock.Now = 8f;
        Assert.That(Cast(), Is.False);
        _clock.Now = 10f;
        Assert.That(Cast(), Is.True);
        Tick(10.6f);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(7));
    }

    [TestCase(0)]
    [TestCase(5)]
    public void InvalidRankRejected(int rank) => Assert.Throws<ArgumentOutOfRangeException>(() => new Maul(rank));

    [Test]
    public void DrainFullSequence_NoAllocation()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { Foe(1000000f) }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        EnemyAgent target = enemies.Spawn(_foe, pets.Pets[0].Position);
        var handler = new MaulHandler(pets, enemies, _combat, _clock);
        var cast = new Maul(4);
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            if (handler.CanCast(cast))
            {
                handler.Apply(cast, this);
            }
            pets.Tick(0.7f, _clock.Now + 0.7f, Vector3.Zero, enemies, _combat);
            _clock.Now += 10f;
        });
        Assert.That(target.Health.Current, Is.LessThan(1000000f));
    }

    [TestCase(10, false)]
    [TestCase(11, false)]
    [TestCase(11, true)]
    public void Session_GatePurchaseAndReplay(int level, bool replay)
    {
        var pathId = new ContentId("path.bond");
        CharacterSpec hero = Hero(new[] { pathId });
        var mode = new ModeSpec(new ContentId("mode.test"), new LocKey("mode.name"), 1, false, 1,
            Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>(), hasVeilrot: false, hasSanctum: false,
            hasFreePick: true);
        var skills = new SkillSpec[7];
        var branches = new SkillBranchSpec[3];
        var key = new LocKey("skill.test");
        for (int i = 0; i < branches.Length; i++)
        {
            var id = new ContentId("skill.base" + i);
            skills[i] = new SkillSpec(id, key, key, SkillKind.Passive,
                new IEffect[] { new ModifyStat(PlayerStat.MaxHp, ModifierKind.Flat, 1f) });
            branches[i] = new SkillBranchSpec(key, new[] { new[] { id } });
        }

        var ids = new ContentId[4];
        var ranks = new ContentId[ids.Length][];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = i == 0 ? _id : new ContentId("skill.maul" + (i + 1));
            ranks[i] = new[] { ids[i] };
            skills[3 + i] = i == 0 ? Active() : new SkillSpec(ids[i], key, key, SkillKind.Upgrade,
                Maul.UpgradeEffects(_id, i + 1), parentId: ids[i - 1]);
        }

        var tree = new SkillTreeSpec(new ContentId("tree.test"), hero.Id, branches);
        var path = new PathSpec(pathId, hero.Id, key, key,
            new[] { new PathSkillSpec(new SkillBranchSpec(key, ranks), 11) });
        var catalog = new ContentCatalog(new[] { hero }, modes: new[] { mode }, skills: skills,
            trees: new[] { tree }, paths: new[] { path });
        var random = new FixedRandom(42);
        var run = new RunSession(catalog, random, _events, _intents,
            new RunRecorder(random, new FixedClock(default), _events), 16, 16, 16);
        var empty = Array.Empty<ContentId>();
        var save = new RunSnapshot(RunSnapshot.CurrentVersion, mode.Id, hero.Id, 42, 1, random.Capture(),
            100f, 0f, 12f, DateTimeOffset.UnixEpoch, level, 0f, replay ? level - 5 : level - 1,
            replay ? ids : empty, new ContentId[6], default, empty, empty, empty);
        run.Start(new RunConfig(mode.Id, hero.Id, 42, 1, SpawnPlan.Empty, save));
        if (!replay)
        {
            run.ChoosePath(pathId);
            Assert.That(run.State.IsNodeAvailable(_id), Is.EqualTo(level >= 11));
            if (level >= 11)
            {
                foreach (ContentId id in ids)
                {
                    Assert.That(run.State.IsNodeAvailable(id), Is.True);
                    run.TakeNode(id);
                }
            }
        }

        if (level >= 11)
        {
            Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(8f));
            run.CastSkillNow(_id);
            Assert.That(run.State.IsSkillReady(0), Is.True);
            Assert.That(_events.Count<SkillCast>(), Is.Zero);
        }
        run.End();
    }
}
