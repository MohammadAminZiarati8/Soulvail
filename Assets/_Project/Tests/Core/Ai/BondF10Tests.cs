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

public sealed class BondF10Tests
{
    private readonly ContentId _id = new("skill.apex");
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
    private ApexFormHandler _handler;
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
        _handler = new ApexFormHandler(_pets, _clock);
        _effects = new EffectRegistry();
        _effects.Register<ApexForm>(_handler);
        _skills = new SkillRunner(_effects, _combat.Blackboard, _events);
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
        var cast = new ApexForm(1);
        var key = new LocKey("skill.test");
        var clause = new TriggerClause(BondTrigger.ApexOpportunity, new LocKey("trigger.apexOpportunity.atLeast"));
        return new SkillSpec(_id, key, key, SkillKind.Active, Array.Empty<IEffect>(),
            new ActiveSpec(cast.Cooldown, new TriggerSpec(new[] { clause }), new IEffect[] { cast }));
    }

    private void Upgrade(int rank)
    {
        foreach (IEffect effect in ApexForm.UpgradeEffects(rank))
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

    [TestCase(1, false)]
    [TestCase(1, true)]
    [TestCase(2, false)]
    [TestCase(2, true)]
    [TestCase(3, false)]
    [TestCase(3, true)]
    public void Ranks_DeltaOnce_ExpiresToBase_ExactCooldown(int rank, bool dire)
    {
        if (dire)
        {
            new DeepBondHandler(_pets).Apply(new DeepBond(4), this);
        }
        Rank(rank);
        float hp = dire ? 112f : 70f;
        float damage = dire ? 9.8f : 7f;
        float duration = rank == 1 ? 8f : 10f;
        Lead.Health.ApplyDamage(10f, 0f);
        Assert.That(Cast(), Is.True);
        Assert.That(_skills.EffectiveCooldownOf(0), Is.EqualTo(30f));
        Assert.That(_handler.CanCast(new ApexForm(1)), Is.False);
        _handler.Apply(new ApexForm(3), this);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(hp * 1.5f).Within(0.0001f));
        Assert.That(Lead.Health.Current, Is.EqualTo(hp * 1.5f - 10f).Within(0.0001f));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(damage * (rank == 3 ? 1.3f : 1f)).Within(0.0001f));
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.FormId.Value, Is.EqualTo("hound.fenrir"));
        Tick(0f);
        Tick(0f);
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.ApexRemaining, Is.EqualTo(duration));
        Tick(duration - 0.0001f);
        Assert.That(_pets.ResistsStunAndKnockdown(Lead.Id, _clock.Now), Is.True);
        Assert.That(_pets.ResistsStunAndKnockdown(Lead.Id, duration), Is.False);
        Tick(duration);
        Tick(duration);
        var pose = _pets.ReadPose(Lead.Id, duration).Bond;
        Assert.That(pose.FormId.Value, Is.EqualTo(dire ? "hound.dire" : "hound.wild"));
        Assert.That(pose.LastExit, Is.EqualTo(ApexExitReason.Expired));
        Assert.That(Lead.Health.Current, Is.EqualTo(hp).Within(0.0001f));
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(hp).Within(0.0001f));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(damage).Within(0.0001f));
        Assert.That(_events.Count<PetHurt>(), Is.Zero);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(dire ? 3 : 2));
        _clock.Now = 29.9999f;
        Assert.That(Cast(), Is.False);
        _clock.Now = 30f;
        Assert.That(Cast(), Is.True);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(hp * 1.5f).Within(0.0001f));
    }

    [Test]
    public void LearnWhilePaused_ReturnsToCurrentBase_DoesNotRefreshOrShare()
    {
        Assert.That(Cast(), Is.True);
        Rank(3);
        new DeepBondHandler(_pets).Apply(new DeepBond(4), this);
        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        Assert.That(_pets.Pets[1].MaxHp.Value, Is.EqualTo(35f).Within(0.0001f));
        Assert.That(_pets.ResistsStunAndKnockdown(_pets.Pets[1].Id, 1f), Is.False);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(168f).Within(0.0001f));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(9.8f).Within(0.0001f));
        _pets.ApplyDamage(Lead.Id, 80f, 8f, 1);
        Assert.That(Lead.Health.Current, Is.EqualTo(32f).Within(0.0001f));
        Assert.That(_pets.ReadPose(Lead.Id, 8f).Bond.FormId.Value, Is.EqualTo("hound.dire"));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(2));
    }

    [Test]
    public void Death_CleansUpWithoutRevivalOrAdditionalCharge()
    {
        Assert.That(Cast(), Is.True);
        Assert.That(_pets.ApplyDamage(Lead.Id, 110f, 1f, 1).Killed, Is.True);
        _clock.Now = 30f;
        Assert.That(Cast(), Is.False);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(70f));
        Assert.That(Lead.Health.Current, Is.Zero);
        Assert.That(_pets.ReadPose(Lead.Id, 30f).Bond.LastExit, Is.EqualTo(ApexExitReason.Fallen));
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(1));
    }

    [Test]
    public void Stage_AndMissingLead_NoResidualPowerOrPayment()
    {
        Rank(3);
        Assert.That(Cast(), Is.True);
        _pets.Clear();
        _clock.Now = 30f;
        Assert.That(Cast(), Is.False);
        _pets.SpawnBeside(Vector3.Zero, 30f);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(70f));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(7f));
        Assert.That(Cast(), Is.True);
    }

    [TestCase(2f, 0f, true)]
    [TestCase(2.0001f, 0f, false)]
    [TestCase(1f, 1f, true)]
    [TestCase(1f, -1f, true)]
    [TestCase(1f, -1.0001f, false)]
    [TestCase(1f, 1.0001f, false)]
    [TestCase(-1f, 0f, false)]
    [TestCase(0f, 0f, true)]
    public void Cone_InclusiveXZ_OneBite(float x, float z, bool hit)
    {
        EnemyAgent primary = At();
        _enemies.Mark(primary.Id, 3f);
        EnemyAgent other = _enemies.Spawn(_foe, Lead.Position + new Vector3(x, 100f, z));
        Assert.That(Cast(), Is.True);
        Tick(0f);
        Tick(0f);
        Assert.That(primary.Health.Current, Is.EqualTo(93f));
        Assert.That(other.Health.Current, Is.EqualTo(hit ? 93f : 100f));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
    }

    [TestCase(false, 1.4001f)]
    [TestCase(true, 1.8001f)]
    public void Cone_DoesNotExtendBiteStart(bool dire, float distance)
    {
        if (dire)
        {
            new DeepBondHandler(_pets).Apply(new DeepBond(4), this);
        }
        At(distance);
        Assert.That(Cast(), Is.True);
        Tick(0f);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
    }

    [Test]
    public void CoincidentQuarry_UsesLastFacing()
    {
        EnemyAgent first = At();
        Assert.That(Cast(), Is.True);
        Tick(0f);
        EnemyAgent centre = At(0f);
        _enemies.Mark(centre.Id, 4f);
        EnemyAgent behind = At(-1f);
        Tick(1f);
        Assert.That(first.Health.Current, Is.EqualTo(86f));
        Assert.That(centre.Health.Current, Is.EqualTo(93f));
        Assert.That(behind.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void Maul_EveryTapSharesActualDamage_FeralCountsOnlyPrimary()
    {
        new SharedBloodHandler(_pets).Apply(new SharedBlood(3), this);
        _pets.LeadStats.Resolve(PlayerStat.PetBiteStunEvery).Base = 2f;
        Lead.Health.ApplyDamage(20f, 0f);
        _combat.Health.ApplyDamage(20f, 0f);
        EnemyAgent primary = At();
        _enemies.Mark(primary.Id, 4f);
        EnemyAgent side = At(2f);
        EnemyAgent wounded = At(1.6f);
        wounded.Health.ApplyDamage(98f, 0f);
        wounded.Health.GrantShield(3f, this);
        EnemyAgent immune = At(1.7f);
        immune.Health.SetExternalInvulnerable(true);
        Assert.That(Cast(), Is.True);
        new MaulHandler(_pets, _enemies, _combat, _clock).Apply(new Maul(1), this);
        Tick(0.2f);
        Assert.That(primary.CrowdControl.IsStunned, Is.False);
        Tick(0.6f);
        Assert.That(primary.CrowdControl.IsStunned, Is.True);
        Assert.That(side.CrowdControl.IsStunned, Is.False);
        Assert.That(primary.Health.Current, Is.EqualTo(68.5f));
        Assert.That(side.Health.Current, Is.EqualTo(68.5f));
        Assert.That(wounded.IsAlive, Is.False);
        Assert.That(immune.Health.Current, Is.EqualTo(100f));
        Assert.That(Lead.Health.Current, Is.EqualTo(98.6f).Within(0.0001f));
        Assert.That(_combat.Health.Current, Is.EqualTo(83.4f).Within(0.0001f));
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(3));
        Assert.That(_events.Count<PetBit>(), Is.Zero);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Automatic_RequiresBossOrThree(bool boss)
    {
        At();
        At(2f);
        _pets.RefreshBondTriggers(_combat.Blackboard, 0f, _enemies.Registry, 0);
        _skills.Tick(0f, 0f);
        Assert.That(_skills.IsReady(0), Is.True);
        if (boss)
        {
            _enemies.SpawnBoss(_boss, Lead.Position + Vector3.UnitX * 8f);
        }
        else
        {
            At(8f);
        }
        _pets.RefreshBondTriggers(_combat.Blackboard, 0f, _enemies.Registry, 0);
        _skills.Tick(0f, 0f);
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
    }

    [TestCase(0)]
    [TestCase(4)]
    public void RejectInvalidRank(int rank) => Assert.Throws<ArgumentOutOfRangeException>(() => new ApexForm(rank));

    [Test]
    public void FullRegistry_CastConeAndExpiry_NoAllocation()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { Foe(1000000f) }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 64);
        EnemyAgent target = null;
        for (int i = 0; i < 64; i++)
        {
            target = enemies.Spawn(_foe, pets.Pets[0].Position + Vector3.UnitX);
        }
        var handler = new ApexFormHandler(pets, _clock);
        var cast = new ApexForm(2);
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            handler.Apply(cast, this);
            pets.Tick(0f, _clock.Now, Vector3.Zero, enemies, _combat);
            pets.Tick(0f, _clock.Now + 10f, Vector3.Zero, enemies, _combat);
            _clock.Now += 30f;
        });
        Assert.That(target.Health.Current, Is.LessThan(1000000f));
    }

    [Test]
    public void HiddenSecondary_IsSkippedEvenAtCentre()
    {
        var stalker = new StalkerSpec(2f, 0.05f, 1f, 45f, 3f, 8f, 0.5f, 1f, 2f);
        var spec = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Stalker, stalker: stalker);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { spec }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        EnemyAgent target = enemies.Spawn(_foe, Lead.Position);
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
        EnemyAgent primary = enemies.Spawn(_foe, Lead.Position + Vector3.UnitZ);
        Assert.That(Cast(), Is.True);
        _pets.Tick(0.12f, 0.12f, snapshot.PlayerPosition, enemies, _combat);
        Assert.That(primary.Health.Current, Is.EqualTo(93f));
        Assert.That(target.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void DireRankThree_ConeEndsOnDeadline()
    {
        new DeepBondHandler(_pets).Apply(new DeepBond(4), this);
        Rank(3);
        Assert.That(Cast(), Is.True);
        EnemyAgent primary = At(1.8f);
        EnemyAgent secondary = At(2f);
        Tick(1f);
        Assert.That(primary.Health.Current, Is.EqualTo(87.26f).Within(0.0001f));
        Assert.That(secondary.Health.Current, Is.EqualTo(87.26f).Within(0.0001f));
        Tick(10f);
        Assert.That(primary.Health.Current, Is.EqualTo(77.46f).Within(0.0001f));
        Assert.That(secondary.Health.Current, Is.EqualTo(87.26f).Within(0.0001f));
    }

    [TestCase(19, false)]
    [TestCase(20, false)]
    [TestCase(20, true)]
    public void Session_GatePurchaseAndReplay(int level, bool replay)
    {
        var pathId = new ContentId("path.bond");
        CharacterSpec hero = Hero(new[] { pathId });
        var mode = new ModeSpec(new ContentId("mode.test"), new LocKey("mode.name"), 1, false, 1,
            Scalings.Design(), Scalings.Xp(), Array.Empty<RosterEntry>(), hasVeilrot: false, hasSanctum: false,
            hasFreePick: true);
        var skills = new SkillSpec[6];
        var branches = new SkillBranchSpec[3];
        var key = new LocKey("skill.test");
        for (int i = 0; i < branches.Length; i++)
        {
            var id = new ContentId("skill.base" + i);
            skills[i] = new SkillSpec(id, key, key, SkillKind.Passive,
                new IEffect[] { new ModifyStat(PlayerStat.MaxHp, ModifierKind.Flat, 1f) });
            branches[i] = new SkillBranchSpec(key, new[] { new[] { id } });
        }

        var ids = new ContentId[3];
        var ranks = new ContentId[ids.Length][];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = i == 0 ? _id : new ContentId("skill.apex" + (i + 1));
            ranks[i] = new[] { ids[i] };
            skills[3 + i] = i == 0 ? Active() : new SkillSpec(ids[i], key, key, SkillKind.Upgrade,
                ApexForm.UpgradeEffects(i + 1), parentId: ids[i - 1]);
        }

        var tree = new SkillTreeSpec(new ContentId("tree.test"), hero.Id, branches);
        var path = new PathSpec(pathId, hero.Id, key, key,
            new[] { new PathSkillSpec(new SkillBranchSpec(key, ranks), 20) });
        var catalog = new ContentCatalog(new[] { hero }, modes: new[] { mode }, skills: skills,
            trees: new[] { tree }, paths: new[] { path });
        var random = new FixedRandom(42);
        var run = new RunSession(catalog, random, _events, _intents,
            new RunRecorder(random, new FixedClock(default), _events), 16, 16, 16);
        var empty = Array.Empty<ContentId>();
        var save = new RunSnapshot(RunSnapshot.CurrentVersion, mode.Id, hero.Id, 42, 1, random.Capture(),
            100f, 0f, 12f, DateTimeOffset.UnixEpoch, level, 0f, replay ? level - 4 : level - 1,
            replay ? ids : empty, new ContentId[6], default, empty, empty, empty);
        run.Start(new RunConfig(mode.Id, hero.Id, 42, 1, SpawnPlan.Empty, save));
        if (!replay)
        {
            run.ChoosePath(pathId);
            Assert.That(run.State.IsNodeAvailable(_id), Is.EqualTo(level >= 20));
            if (level >= 20)
            {
                foreach (ContentId id in ids)
                {
                    Assert.That(run.State.IsNodeAvailable(id), Is.True);
                    run.TakeNode(id);
                }
            }
        }

        if (level >= 20)
        {
            Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(30f));
            run.CastSkillNow(_id);
            Assert.That(run.State.IsSkillReady(0), Is.False);
            Assert.That(_events.Count<SkillCast>(), Is.EqualTo(1));
        }
        run.End();
    }
}
