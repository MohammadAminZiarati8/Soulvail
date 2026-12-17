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

public sealed class BondF2Tests
{
    private const float Epsilon = 0.0001f;
    private readonly ContentId _enemyId = new("enemy.bond");
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f);
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private DeepBondHandler _handler;

    private PetAgent Lead => _pets.Pets[0];

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        _intents = new RecordingIntents();
        var hero = Hero();
        var target = new EnemySpec(_enemyId, new LocKey("enemy.bond.name"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Static);
        _enemies = new EnemySystem(new ContentCatalog(new[] { hero }, new[] { target }), _events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        _combat = new PlayerCombat(hero, _events, _intents, 16);
        var boar = new PetSpec(new ContentId("pet.boar"), 40f, 4f, 6f, 1f, 2f, 1.5f, isRanged: true);
        _pets = new PetSystem(_hound, boar, _events, _intents);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        _handler = new DeepBondHandler(_pets);
    }

    private CharacterSpec Hero(ContentId[] paths = null) => new(new ContentId("hero.bond"),
        new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
        new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
        new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
        new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
        pathIds: paths, pathOpensAtLevel: paths == null ? 0 : 11, pet: _hound);

    private void Learn(int rank) => _handler.Apply(new DeepBond(rank), this);

    [TestCase(1, 80.5f, 7.7f)]
    [TestCase(2, 91f, 8.4f)]
    [TestCase(3, 101.5f, 9.1f)]
    [TestCase(4, 112f, 9.8f)]
    public void AbsoluteRank_AppliesOnceAndPreservesWounds(int rank, float hp, float bite)
    {
        _pets.ApplyDamage(Lead.Id, 10f, 0f, 1);
        Learn(rank);
        Learn(rank);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(hp).Within(Epsilon));
        Assert.That(Lead.Health.Current, Is.EqualTo(hp - 10f).Within(Epsilon));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(bite).Within(Epsilon));
        Assert.That(Lead.Reach.Value, Is.EqualTo(rank == 4 ? 1.8f : 1.4f).Within(Epsilon));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(rank == 4 ? 1 : 0));
        Assert.That(_events.Count<PetSpawned>(), Is.EqualTo(1));
    }

    [Test]
    public void SequentialReplay_ReplacesOneSource_StageKeepsDire()
    {
        int id = Lead.Id;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int rank = 1; rank <= 4; rank++)
            {
                Learn(rank);
            }
        }

        Assert.That(Lead.Id, Is.EqualTo(id));
        Assert.That(Lead.Health.Current, Is.EqualTo(112f).Within(Epsilon));
        Assert.That(Lead.MaxHp.ModifierCount, Is.EqualTo(1));
        Assert.That(Lead.ContactDamage.ModifierCount, Is.EqualTo(1));
        Assert.That(Lead.Reach.ModifierCount, Is.EqualTo(1));
        Assert.That(_events.Single<HoundFormChanged>().PetId, Is.EqualTo(id));
        Assert.That(_events.Single<HoundFormChanged>().FormId.Value, Is.EqualTo("hound.dire"));
        Assert.That(_events.Count<PetSpawned>(), Is.EqualTo(1));
        _pets.SpawnBeside(Vector3.Zero, 1f);
        Assert.That(_pets.ReadPose(Lead.Id, 1f).Bond.FormId.Value, Is.EqualTo("hound.dire"));
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(112f).Within(Epsilon));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
    }

    [TestCase(3, 1.4f, true)]
    [TestCase(3, 1.401f, false)]
    [TestCase(4, 1.799f, true)]
    [TestCase(4, 1.8f, true)]
    [TestCase(4, 1.801f, false)]
    public void PoseAndBite_UseSameReach(int rank, float distance, bool hits)
    {
        Learn(rank);
        EnemyAgent enemy = _enemies.Spawn(_enemyId, Lead.Position + Vector3.UnitX * distance);
        float before = enemy.Health.Current;
        _pets.Tick(0.1f, 0f, Vector3.Zero, _enemies, _combat);
        PetPoseReading pose = _pets.ReadPose(Lead.Id, 0f);
        Assert.That(pose.TargetId, Is.EqualTo(enemy.Id));
        Assert.That(pose.Reach, Is.EqualTo(rank == 4 ? 1.8f : 1.4f).Within(Epsilon));
        Assert.That(_intents.PetMoves[0].Velocity.Length() > 0f, Is.EqualTo(!hits));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(hits ? 1 : 0));
        Assert.That(before - enemy.Health.Current, Is.EqualTo(hits ? Lead.ContactDamage.Value : 0f).Within(Epsilon));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void GrowthAndPack_OnlyOrdinaryBonusesAreShared(bool packFirst)
    {
        if (!packFirst)
        {
            Learn(4);
        }

        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        _pets.LeadStats.Resolve(PlayerStat.BoarCount).Base = 1f;
        if (packFirst)
        {
            Learn(4);
        }

        Assert.That(_pets.Pets.Length, Is.EqualTo(3));
        var pack = _pets.Pets[1];
        var boar = _pets.Pets[2];
        Assert.That(Lead.Reach.Value, Is.EqualTo(1.8f).Within(Epsilon));
        Assert.That(boar.Reach.Value, Is.EqualTo(2f));
        Assert.That(pack.Reach.Value, Is.EqualTo(1.4f));
        Assert.That(_pets.ReadPose(pack.Id, 0f).Bond, Is.EqualTo(default(BondReading)));
        Assert.That(pack.MaxHp.Value, Is.EqualTo(35f).Within(Epsilon));
        Assert.That(boar.MaxHp.Value, Is.EqualTo(40f).Within(Epsilon));
        Lead.MaxHp.Add(new Modifier(ModifierKind.PercentAdd, 0.1f, this));
        Lead.ContactDamage.Add(new Modifier(ModifierKind.Flat, 1f, this));
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(123.2f).Within(Epsilon));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(11.2f).Within(Epsilon));
        Assert.That(pack.MaxHp.Value, Is.EqualTo(38.5f).Within(Epsilon));
        Assert.That(pack.ContactDamage.Value, Is.EqualTo(4f).Within(Epsilon));
        Assert.That(boar.MaxHp.Value, Is.EqualTo(44f).Within(Epsilon));
        Assert.That(boar.ContactDamage.Value, Is.EqualTo(6f * 8f / 7f).Within(Epsilon));
    }

    [Test]
    public void PurchaseDuringApex_ChangesOnlyReturnDestination()
    {
        Assert.That(_pets.TryBeginApex(1f, 8f), Is.True);
        Learn(4);
        BondReading pose = _pets.ReadPose(Lead.Id, 6f).Bond;
        Assert.That(pose.BaseFormId.Value, Is.EqualTo("hound.dire"));
        Assert.That(pose.FormId.Value, Is.EqualTo("hound.fenrir"));
        Assert.That(pose.ApexRemaining, Is.EqualTo(3f));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
        _pets.Tick(3f, 9f, Vector3.Zero, _enemies, _combat);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(2));
        Assert.That(_events.Of<HoundFormChanged>()[1].FormId.Value, Is.EqualTo("hound.dire"));
        Assert.That(_pets.TryBeginApex(10f, 8f), Is.True);
        _pets.Tick(8f, 18f, Vector3.Zero, _enemies, _combat);
        Assert.That(_pets.ReadPose(Lead.Id, 18f).Bond.FormId.Value, Is.EqualTo("hound.dire"));
    }

    [Test]
    public void InvalidRankMissingPetAndFallen_NoRevival()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Learn(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Learn(5));
        new DeepBondHandler(null).Apply(new DeepBond(4), this);
        _pets.ApplyDamage(Lead.Id, 1000f, 0f, 1);
        Learn(4);
        Assert.That(Lead.Health.Current, Is.Zero);
        Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
        _pets.Clear();
        Learn(4);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
    }

    [Test]
    public void DireBitesAndReads_DoNotAllocate()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        new DeepBondHandler(pets).Apply(new DeepBond(4), this);
        var target = new EnemySpec(_enemyId, new LocKey("enemy.bond.name"), 1000000f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Static);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { target }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        enemies.Spawn(_enemyId, pets.Pets[0].Position + Vector3.UnitX * 1.7f);
        float now = 0f;
        PetPoseReading pose = default;
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            pets.Tick(0.1f, now, Vector3.Zero, enemies, _combat);
            pose = pets.ReadPose(pets.Pets[0].Id, now);
            now += 1f;
        });
        Assert.That(pose.Reach, Is.EqualTo(1.8f).Within(Epsilon));
    }

    [TestCase(10, false)]
    [TestCase(11, false)]
    [TestCase(11, true)]
    public void Session_GatesAndReplaysRanksBeforeSpawn(int level, bool replay)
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
        var ranks = new ContentId[4][];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = new ContentId("skill.bond" + (i + 1));
            ranks[i] = new[] { ids[i] };
            skills[3 + i] = new SkillSpec(ids[i], key, key, i == 0 ? SkillKind.Passive : SkillKind.Upgrade,
                new IEffect[] { new DeepBond(i + 1) }, parentId: i == 0 ? default : ids[i - 1]);
        }

        var tree = new SkillTreeSpec(new ContentId("tree.test"), hero.Id, branches);
        var path = new PathSpec(pathId, hero.Id, key, key,
            new[] { new PathSkillSpec(new SkillBranchSpec(key, ranks), 11) });
        var catalog = new ContentCatalog(new[] { hero }, modes: new[] { mode }, skills: skills,
            trees: new[] { tree }, paths: new[] { path });
        var random = new FixedRandom(42);
        _events.Clear();
        var run = new RunSession(catalog, random, _events, _intents,
            new RunRecorder(random, new FixedClock(default), _events), 16, 16, 16);
        var empty = Array.Empty<ContentId>();
        var save = new RunSnapshot(RunSnapshot.CurrentVersion, mode.Id, hero.Id, 42, 1, random.Capture(),
            100f, 0f, 12f, DateTimeOffset.UnixEpoch, level, 0f, replay ? 6 : level - 1,
            replay ? ids : empty, new ContentId[6], default, empty, empty, empty);
        run.Start(new RunConfig(mode.Id, hero.Id, 42, 1, SpawnPlan.Empty, save));
        if (!replay)
        {
            Assert.That(run.State.IsPathChoiceOpen, Is.EqualTo(level >= 11));
            if (level >= 11)
            {
                run.ChoosePath(pathId);
                foreach (ContentId id in ids)
                {
                    Assert.That(run.State.IsNodeAvailable(id), Is.True);
                    run.TakeNode(id);
                }
            }
        }

        int leadId = _events.Single<PetSpawned>().Id;
        Assert.That(run.State.ReadPetPose(leadId).Reach, Is.EqualTo(level >= 11 ? 1.8f : 0f).Within(Epsilon));
        Assert.That(run.State.ReadPetPose(leadId).Bond.FormId.Value,
            Is.EqualTo(level >= 11 ? "hound.dire" : "hound.wild"));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(!replay && level >= 11 ? 1 : 0));
        run.End();
    }
}
