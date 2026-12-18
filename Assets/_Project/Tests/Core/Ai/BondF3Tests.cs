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

public sealed class BondF3Tests
{
    private const float Epsilon = 0.0001f;
    private readonly ContentId _enemyId = new("enemy.bond");
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 40f, 1f, 1.4f, 1.5f);
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private SharedBloodHandler _handler;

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
        _handler = new SharedBloodHandler(_pets);
    }

    private CharacterSpec Hero(ContentId[] paths = null) => new(new ContentId("hero.bond"),
        new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
        new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
        new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
        new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
        pathIds: paths, pathOpensAtLevel: paths == null ? 0 : 11, pet: _hound);

    private void Learn(int rank) => _handler.Apply(new SharedBlood(rank), this);

    private EnemyAgent Target() => _enemies.Spawn(_enemyId, Lead.Position + Vector3.UnitX);

    private void Wound()
    {
        _pets.ApplyDamage(Lead.Id, 20f, 0f, 1);
        _combat.Health.ApplyDamage(20f, 0f);
    }

    private void Tick(float now = 1f) => _pets.Tick(0f, now, Vector3.Zero, _enemies, _combat);

    [TestCase(0, 0f, 0f)]
    [TestCase(1, 4f, 0f)]
    [TestCase(2, 6f, 0f)]
    [TestCase(3, 8f, 2f)]
    public void Bite_PaysOncePerEffectiveHit(int rank, float pet, float owner)
    {
        Wound();
        for (int i = rank; i > 0; i--)
        {
            Learn(i);
            Learn(i);
        }

        var target = Target();
        Tick();
        Tick();
        Assert.That(target.Health.Current, Is.EqualTo(60f));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        Assert.That(Lead.Health.Current, Is.EqualTo(50f + pet).Within(Epsilon));
        Assert.That(_combat.Health.Current, Is.EqualTo(80f + owner).Within(Epsilon));
    }

    [TestCase(0f, 0f)]
    [TestCase(0f, 1f)]
    [TestCase(2f, 0f)]
    [TestCase(2f, 1f)]
    public void BloodReportsOnlyActualGains(float pet, float owner)
    {
        Learn(3);
        Lead.Health.ApplyDamage(pet, 0f);
        _combat.Health.ApplyDamage(owner, 0f);
        Target();
        Tick();
        if (pet + owner == 0f)
        {
            Assert.That(_events.Count<BloodShared>(), Is.Zero);
            return;
        }
        var gain = _events.Single<BloodShared>();
        Assert.That(gain.PetId, Is.EqualTo(Lead.Id));
        Assert.That(gain.PetHeal, Is.EqualTo(pet));
        Assert.That(gain.OwnerHeal, Is.EqualTo(owner));
    }

    [Test]
    public void SequentialRanks_PersistAcrossEmptyStageAndRespawn()
    {
        Learn(1);
        Learn(2);
        Learn(3);
        _pets.Clear();
        _pets.SpawnBeside(Vector3.Zero, 1f);
        Wound();
        Tick();
        Assert.That(Lead.Health.Current, Is.EqualTo(50f));
        Target();
        Tick(2f);
        Assert.That(Lead.Health.Current, Is.EqualTo(58f));
        Assert.That(_combat.Health.Current, Is.EqualTo(82f));
    }

    [TestCase(0)]
    [TestCase(4)]
    public void InvalidRank(int rank) => Assert.Throws<ArgumentOutOfRangeException>(() => Learn(rank));

    [TestCase(0f)]
    [TestCase(1f)]
    public void OwnerShare_PrecedesPetCap(float missing)
    {
        Learn(3);
        Lead.Health.ApplyDamage(missing, 0f);
        _combat.Health.ApplyDamage(10f, 0f);
        Target();
        Tick();
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
        Assert.That(_combat.Health.Current, Is.EqualTo(92f));
    }

    [TestCase(1f, 100f)]
    [TestCase(100f, 0f)]
    public void Owner_CapsAndNeverRevives(float damage, float remaining)
    {
        Learn(3);
        _combat.Health.ApplyDamage(damage, 0f);
        Target();
        Tick();
        Assert.That(_combat.Health.Current, Is.EqualTo(remaining));
    }

    [TestCase(0f)]
    [TestCase(5f)]
    [TestCase(40f)]
    public void Overkill_CountsOnlyHpAndSpentShield(float shield)
    {
        Learn(3);
        Wound();
        var target = Target();
        target.Health.ApplyDamage(90f, 0f);
        if (shield > 0f)
        {
            target.Health.GrantShield(shield, this);
        }
        Tick();
        float effective = MathF.Min(40f, 10f + shield);
        Assert.That(target.Health.Current, Is.EqualTo(10f + shield - effective));
        Assert.That(target.Health.GrantedShield, Is.Zero);
        Assert.That(Lead.Health.Current, Is.EqualTo(50f + effective * 0.2f).Within(Epsilon));
        Assert.That(_combat.Health.Current, Is.EqualTo(80f + effective * 0.05f).Within(Epsilon));
    }

    [Test]
    public void SeveralTargets_DeadBlockedAndReducedHitsPayOnlyTheirShare()
    {
        Learn(3);
        Wound();
        var dead = Target();
        dead.Health.ApplyDamage(100f, 0f);
        var blocked = Target();
        blocked.Health.SetExternalInvulnerable(true);
        Tick();
        Assert.That(blocked.Health.Current, Is.EqualTo(100f));
        Assert.That(Lead.Health.Current, Is.EqualTo(50f));
        Assert.That(_combat.Health.Current, Is.EqualTo(80f));
        blocked.Health.SetExternalInvulnerable(false);
        blocked.DamageTaken.Base = 0.5f;
        Tick(2f);
        Assert.That(blocked.Health.Current, Is.EqualTo(80f));
        blocked.Health.ApplyDamage(80f, 2f);
        var healthy = Target();
        Tick(3f);
        Assert.That(dead.Health.Current, Is.Zero);
        Assert.That(healthy.Health.Current, Is.EqualTo(60f));
        Assert.That(Lead.Health.Current, Is.EqualTo(62f));
        Assert.That(_combat.Health.Current, Is.EqualTo(83f));
    }

    [Test]
    public void PackAndHeroDamage_DoNotShare()
    {
        Learn(3);
        Wound();
        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        var pack = _pets.Pets[1];
        pack.Health.ApplyDamage(5f, 0f);
        float packBefore = pack.Health.Current;
        var target = _enemies.Spawn(_enemyId, pack.Position);
        _enemies.ApplyHeroDamage(target.Id, 40f, 1f, _combat);
        Assert.That(target.Health.Current, Is.EqualTo(60f));
        Assert.That(Lead.Health.Current, Is.EqualTo(50f));
        Tick();
        Assert.That(pack.Health.Current, Is.EqualTo(packBefore));
        bool inReach = Vector3.Distance(pack.Position, Lead.Position) <= Lead.Reach.Value;
        Assert.That(target.Health.Current, Is.EqualTo(60f - pack.ContactDamage.Value - (inReach ? 40f : 0f)));
        Assert.That(Lead.Health.Current, Is.EqualTo(inReach ? 58f : 50f));
        Assert.That(_combat.Health.Current, Is.EqualTo(inReach ? 82f : 80f));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Pounce_OnlyLivingTargetAtLanding(bool dies)
    {
        Learn(3);
        Wound();
        var target = _enemies.Spawn(_enemyId, Lead.Position + Vector3.UnitX * 4f);
        _enemies.Mark(target.Id, 5f);
        var jump = new Pounce(minReach: 2f, maxReach: 6f, leapSeconds: 0.35f, biteMultiplier: 2f, knockdownSeconds: 0.8f);
        Assert.That(_pets.TryPounce(jump, 1f, _enemies, _combat), Is.True);
        if (dies)
        {
            target.Health.ApplyDamage(100f, 1f);
        }

        Tick(1f + jump.LeapSeconds - Epsilon);
        Assert.That(Lead.Health.Current, Is.EqualTo(50f));
        Tick(1f + jump.LeapSeconds);
        float applied = dies ? 0f : MathF.Min(100f, 40f * jump.BiteMultiplier);
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(dies ? 0 : 1));
        Assert.That(Lead.Health.Current, Is.EqualTo(50f + applied * 0.2f).Within(Epsilon));
        Assert.That(_combat.Health.Current, Is.EqualTo(80f + applied * 0.05f).Within(Epsilon));
    }

    [Test]
    public void HealingBites_DoNotAllocate()
    {
        var events = new SilentEvents();
        var pets = new PetSystem(_hound, events, _intents);
        pets.SpawnBeside(Vector3.Zero, 0f);
        new SharedBloodHandler(pets).Apply(new SharedBlood(3), this);
        var target = new EnemySpec(_enemyId, new LocKey("enemy.bond.name"), 1000000f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Static);
        var enemies = new EnemySystem(new ContentCatalog(new[] { Hero() }, new[] { target }), events,
            new FixedRandom(42), new DepthScaling(Scalings.Design()), 16);
        enemies.Spawn(_enemyId, pets.Pets[0].Position + Vector3.UnitX * 1f);
        float now = 0f;
        PetAgent lead = pets.Pets[0];
        AllocationAssert.None(() =>
        {
            _intents.Clear();
            lead.Health.ApplyDamage(8f, now);
            _combat.Health.ApplyDamage(2f, now);
            pets.Tick(0.1f, now, Vector3.Zero, enemies, _combat);
            now += 1f;
        });
        Assert.That(lead.Health.Current, Is.EqualTo(70f));
        Assert.That(_combat.Health.Current, Is.EqualTo(100f));
    }

    [TestCase(13, false)]
    [TestCase(14, false)]
    [TestCase(14, true)]
    public void Session_GatesAndReplaysRanksBeforeSpawn(int level, bool replay)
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
            ids[i] = new ContentId("skill.bond" + (i + 1));
            ranks[i] = new[] { ids[i] };
            skills[3 + i] = new SkillSpec(ids[i], key, key, i == 0 ? SkillKind.Passive : SkillKind.Upgrade,
                new IEffect[] { new SharedBlood(i + 1) }, parentId: i == 0 ? default : ids[i - 1]);
        }

        var tree = new SkillTreeSpec(new ContentId("tree.test"), hero.Id, branches);
        var path = new PathSpec(pathId, hero.Id, key, key,
            new[] { new PathSkillSpec(new SkillBranchSpec(key, ranks), 14) });
        var catalog = new ContentCatalog(new[] { hero }, modes: new[] { mode }, skills: skills,
            trees: new[] { tree }, paths: new[] { path });
        var random = new FixedRandom(42);
        _events.Clear();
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
            Assert.That(run.State.IsNodeAvailable(ids[0]), Is.EqualTo(level >= 14));
            if (level >= 14)
            {
                foreach (ContentId id in ids)
                {
                    Assert.That(run.State.IsNodeAvailable(id), Is.True);
                    run.TakeNode(id);
                }
            }
        }

        Assert.That(_events.Count<PetSpawned>(), Is.EqualTo(1));
        Assert.That(run.State.IsNodeAvailable(ids[0]), Is.False);
        run.End();
    }
}
