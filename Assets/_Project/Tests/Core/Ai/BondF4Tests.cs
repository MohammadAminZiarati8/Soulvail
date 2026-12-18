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

public sealed class BondF4Tests
{
    private const float Epsilon = 0.0001f;
    private readonly ContentId _enemyId = new("enemy.bond");
    private readonly PetSpec _hound = new(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1f);
    private RecordingEvents _events;
    private RecordingIntents _intents;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private PlayerCombat _combat;
    private LastStandHandler _handler;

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
        _handler = new LastStandHandler(_pets);
    }

    private CharacterSpec Hero(ContentId[] paths = null) => new(new ContentId("hero.bond"),
        new LocKey("hero.name"), new LocKey("hero.desc"), 100f,
        new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
        new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
        new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f),
        pathIds: paths, pathOpensAtLevel: paths == null ? 0 : 11, pet: _hound);

    private void Learn(int rank) => _handler.Apply(new LastStand(rank), this);

    private DamageResult Hit(float now, float amount = 100f) => _pets.ApplyDamage(Lead.Id, amount, now, 1);

    private void Tick(float now, float dt = 0f) => _pets.Tick(dt, now, Lead.Position, _enemies, _combat);

    [TestCase(1, 1.5f, 1)]
    [TestCase(2, 2.5f, 1)]
    [TestCase(3, 2.5f, 2)]
    public void LethalHit_ProtectsUntilExactBoundary_ThenFallsAndRescues(int rank, float seconds, int uses)
    {
        Learn(rank);
        float now = 1f;
        int id = Lead.Id;
        for (int i = 0; i < uses; i++)
        {
            DamageResult saved = Hit(now, Lead.Health.Current);
            Assert.That(saved.Killed || saved.Blocked, Is.False);
            Assert.That(saved.ToHp, Is.EqualTo(i == 0 ? 69f : 0f));
            Assert.That(Lead.Health.Current, Is.EqualTo(1f));
            Assert.That(Lead.State, Is.EqualTo(PetState.Heel));
            Assert.That(Lead.Health.IsInvulnerable, Is.True);
            Assert.That(Hit(now).Blocked, Is.True);
            Tick(now);
            Assert.That(Hit(now + seconds - Epsilon).Blocked, Is.True);
            now += seconds;
            Tick(now);
            Assert.That(Lead.Health.IsInvulnerable, Is.False);
            Assert.That(_events.Count<PetFell>(), Is.Zero);
            Assert.That(_events.Count<PetRose>(), Is.Zero);
            Assert.That(_events.Count<PetHeeled>(), Is.EqualTo(1));
            Assert.That(_events.Count<PetHurt>(), Is.EqualTo(1));
            Assert.That(_events.Count<LastStandTriggered>(), Is.EqualTo(i + 1));
            var stand = _events.Of<LastStandTriggered>()[i];
            Assert.That(stand.PetId, Is.EqualTo(id));
            Assert.That(stand.Seconds, Is.EqualTo(seconds));
            Assert.That(Lead.RescueProgress, Is.Zero);
        }

        Assert.That(Hit(now).Killed, Is.True);
        Assert.That(Lead.State, Is.EqualTo(PetState.Fallen));
        Assert.That(Hit(now).Killed, Is.False);
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(1));
        Lead.RescueSeconds.Base = 2f;
        Tick(now + 1f, 1f);
        Assert.That(Lead.RescueProgress, Is.EqualTo(0.5f));
        Tick(now + 2f, 1f);
        Assert.That(Lead.Id, Is.EqualTo(id));
        Assert.That(Lead.State, Is.EqualTo(PetState.Heel));
        Assert.That(Lead.Health.Current, Is.EqualTo(Lead.MaxHp.Value * _hound.RiseFraction).Within(Epsilon));
        Assert.That(_events.Count<PetRose>(), Is.EqualTo(1));
        Assert.That(Hit(now + 2f).Killed, Is.True);
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(2));
    }

    [TestCase(69.999f, false)]
    [TestCase(70f, true)]
    [TestCase(70.001f, true)]
    public void OnlyLethalDamageSpendsProtection(float amount, bool lethal)
    {
        Learn(1);
        DamageResult hit = Hit(0f, amount);
        Assert.That(hit.Killed, Is.False);
        Assert.That(Lead.Health.IsInvulnerable, Is.EqualTo(lethal));
        Assert.That(Lead.Health.Current, Is.EqualTo(lethal ? 1f : 70f - amount).Within(Epsilon));
        if (!lethal)
        {
            Assert.That(Hit(0f).Applied, Is.Zero);
            Assert.That(Lead.Health.Current, Is.EqualTo(1f));
            Assert.That(Lead.Health.IsInvulnerable, Is.True);
        }
    }

    [Test]
    public void ReductionAndGrantedShield_ComeBeforeLethalDecision()
    {
        Learn(1);
        _pets.LeadStats.Resolve(PlayerStat.PetDamageTaken).Base = 0.5f;
        Lead.Health.GrantShield(10f, this);
        Assert.That(Hit(1f, 150f).Applied, Is.EqualTo(65f));
        Assert.That(Lead.Health.Current, Is.EqualTo(5f));
        Assert.That(Lead.Health.GrantedShield, Is.Zero);
        Assert.That(Lead.Health.IsInvulnerable, Is.False);
        Lead.Health.GrantShield(2f, this);
        Assert.That(Hit(1f, 14f).ToHp, Is.EqualTo(4f));
        Assert.That(Lead.Health.GrantedShield, Is.Zero);
        Assert.That(Lead.Health.Current, Is.EqualTo(1f));
        Assert.That(_events.Count<PetFell>(), Is.Zero);
    }

    [Test]
    public void ImmuneAndEmptyHits_CannotSpendProtection()
    {
        Learn(1);
        Lead.Health.SetExternalInvulnerable(true);
        Assert.That(Hit(0f).Blocked, Is.True);
        Lead.Health.SetExternalInvulnerable(false);
        Assert.That(Hit(0f, 0f).Applied, Is.Zero);
        Assert.That(Hit(0f, float.NaN).Applied, Is.Zero);
        Assert.That(_pets.SwapTo(Vector3.Zero, 1f, 0.3f), Is.True);
        Assert.That(Hit(1.5f - Epsilon).Blocked, Is.True);
        Assert.That(Lead.Health.Current, Is.EqualTo(70f));
        Assert.That(Hit(1.5f).ToHp, Is.EqualTo(69f));
        Assert.That(Hit(3f).Killed, Is.True);
    }

    [Test]
    public void SwapCannotShortenOrExtendTheStandTimer()
    {
        Learn(1);
        Hit(1f);
        _pets.SwapTo(Vector3.Zero, 1.1f, 0.3f);
        Assert.That(Hit(1.2f).Blocked, Is.True);
        Assert.That(Hit(1.7f).Blocked, Is.True);
        Assert.That(Hit(2.5f).Killed, Is.True);
    }

    [Test]
    public void Upgrade_KeepsSpentUsesAndCurrentDeadline()
    {
        Learn(1);
        Hit(0f);
        Learn(2);
        Learn(3);
        Learn(3);
        Learn(1);
        Assert.That(Hit(1.5f - Epsilon).Blocked, Is.True);
        Assert.That(Hit(1.5f).Blocked, Is.False);
        Assert.That(Lead.Health.Current, Is.EqualTo(1f));
        Assert.That(Hit(4f - Epsilon).Blocked, Is.True);
        Learn(3);
        Assert.That(Hit(4f).Killed, Is.True);
    }

    [Test]
    public void StageSpawn_ResetsUsesAndImmunity_PackSpawnDoesNot()
    {
        Learn(1);
        int old = Lead.Id;
        Hit(1f);
        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        Assert.That(Hit(2.5f).Killed, Is.True);
        _pets.Clear();
        _pets.Clear();
        _pets.SpawnBeside(Vector3.Zero, 3f);
        Assert.That(Lead.Id, Is.Not.EqualTo(old));
        Assert.That(_pets.ApplyDamage(old, 100f, 3f, 1).Applied, Is.Zero);
        Assert.That(Hit(3f).ToHp, Is.EqualTo(69f));
        _pets.SpawnBeside(Vector3.Zero, 3.1f);
        Assert.That(Lead.Health.IsInvulnerable, Is.False);
        Assert.That(Hit(3.1f).ToHp, Is.EqualTo(69f));
        Assert.That(Hit(5f).Killed, Is.True);
    }

    [Test]
    public void ForcedHeel_DropsTargetAndKeepsExistingRegenerationAndReturn()
    {
        Learn(1);
        var target = _enemies.Spawn(_enemyId, Lead.Position);
        Tick(0f);
        Assert.That(Lead.QuarryId, Is.EqualTo(target.Id));
        Hit(0.1f);
        Assert.That(Lead.QuarryId, Is.Zero);
        Assert.That(Lead.State, Is.EqualTo(PetState.Heel));
        Lead.HeelRegen.Base = 0.1f;
        Lead.ReturnAt.Base = 0.5f;
        Tick(1.1f, 1f);
        Assert.That(Lead.Health.Current, Is.EqualTo(8f).Within(Epsilon));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        Assert.That(_events.Count<PetHeeled>(), Is.EqualTo(1));
        _pets.Howl(0.5f, 1.1f);
        Tick(1.1f);
        Assert.That(_events.Count<PetReturned>(), Is.EqualTo(1));
        Assert.That(Lead.QuarryId, Is.EqualTo(target.Id));
        Assert.That(Hit(1.1f).Blocked, Is.True);
    }

    [Test]
    public void LethalDuringPounce_CancelsLandingAndPreventsNewPounce()
    {
        Learn(2);
        var target = _enemies.Spawn(_enemyId, Lead.Position + Vector3.UnitX * 4f);
        _enemies.Mark(target.Id, 5f);
        var jump = new Pounce(minReach: 2f, maxReach: 6f, leapSeconds: 0.35f, biteMultiplier: 2f, knockdownSeconds: 0.8f);
        Assert.That(_pets.TryPounce(jump, 0f, _enemies, _combat), Is.True);
        Hit(0.2f);
        Tick(0.5f);
        Assert.That(_events.Count<PetLanded>(), Is.Zero);
        Assert.That(_events.Count<PetBit>(), Is.Zero);
        Assert.That(_pets.TryPounce(jump, 0.5f, _enemies, _combat), Is.False);
        Assert.That(target.Health.Current, Is.EqualTo(100f));
    }

    [Test]
    public void PackBoarOwnerEnemyAndOrdinaryHealth_StillDie()
    {
        Learn(3);
        _pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 1f;
        _pets.LeadStats.Resolve(PlayerStat.BoarCount).Base = 1f;
        Assert.That(_pets.Pets.Length, Is.EqualTo(3));
        for (int i = 1; i < 3; i++)
        {
            Assert.That(_pets.ApplyDamage(_pets.Pets[i].Id, 100f, 1f, 1).Killed, Is.True);
        }

        Assert.That(_events.Count<PetFell>(), Is.EqualTo(2));
        var target = _enemies.Spawn(_enemyId, Vector3.Zero);
        Assert.That(_enemies.ApplyDamage(target.Id, 100f, 1f, _combat).Killed, Is.True);
        Assert.That(_combat.ApplyDamage(100f, 1f).Killed, Is.True);
        var health = new Health(new Stat(10f), null, 0.5f);
        Assert.That(health.ApplyDamage(9f, 0f).ToHp, Is.EqualTo(9f));
        Assert.That(health.ApplyDamage(1f, 0.4f).Blocked, Is.True);
        Assert.That(health.ApplyDamage(1f, 0.5f).Killed, Is.True);
        health.Reset();
        Assert.That(health.ApplyPulse(10f, 0f).Killed, Is.True);
        Assert.That(Hit(1f).ToHp, Is.EqualTo(69f));
    }

    [Test]
    public void Apex_FallsOnlyAfterLastStandIsSpent()
    {
        Learn(1);
        Assert.That(_pets.TryBeginApex(0f, 8f), Is.True);
        Assert.That(Hit(1f).Killed, Is.False);
        Assert.That(_events.Count<PetFell>(), Is.Zero);
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(1));
        Assert.That(Hit(2.5f).Killed, Is.True);
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(1));
        Assert.That(_events.Count<HoundFormChanged>(), Is.EqualTo(2));
        Assert.That(_pets.ReadPose(Lead.Id, 2.5f).Bond.LastExit, Is.EqualTo(ApexExitReason.Fallen));
        Assert.That(_pets.SwapTo(Vector3.Zero, 3f, 0.3f), Is.True);
        Assert.That(Lead.RescueProgress, Is.EqualTo(0.5f));
        _pets.AddRescueHeadStart(Lead.Id, 0.5f);
        Assert.That(_events.Count<PetRose>(), Is.EqualTo(1));
        Assert.That(Hit(3.1f).Killed, Is.True);
    }

    [Test]
    public void NoRankAndMissingPet_StayInert()
    {
        new LastStandHandler(null).Apply(new LastStand(1), this);
        Assert.That(Hit(0f).Killed, Is.True);
        Learn(3);
        Assert.That(Hit(0f).Applied, Is.Zero);
        Assert.That(Lead.Health.IsDead, Is.True);
        Assert.That(_events.Count<PetFell>(), Is.EqualTo(1));
    }

    [TestCase(0)]
    [TestCase(4)]
    public void InvalidRank(int rank) => Assert.Throws<ArgumentOutOfRangeException>(() => Learn(rank));

    [Test]
    public void SaveAndBlockRepeatedHits_DoNotAllocate()
    {
        var pets = new PetSystem(_hound, new SilentEvents(), _intents);
        new LastStandHandler(pets).Apply(new LastStand(3), this);
        DamageResult last = default;
        AllocationAssert.None(() =>
        {
            pets.SpawnBeside(Vector3.Zero, 0f);
            int id = pets.Pets[0].Id;
            pets.ApplyDamage(id, 100f, 0f, 1);
            last = pets.ApplyDamage(id, 100f, 0f, 2);
        });
        Assert.That(last.Blocked, Is.True);
        Assert.That(pets.Pets[0].Health.Current, Is.EqualTo(1f));
    }

    [TestCase(16, false)]
    [TestCase(17, false)]
    [TestCase(17, true)]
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
                new IEffect[] { new LastStand(i + 1) }, parentId: i == 0 ? default : ids[i - 1]);
        }

        var tree = new SkillTreeSpec(new ContentId("tree.test"), hero.Id, branches);
        var path = new PathSpec(pathId, hero.Id, key, key,
            new[] { new PathSkillSpec(new SkillBranchSpec(key, ranks), 17) });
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
            Assert.That(run.State.IsNodeAvailable(ids[0]), Is.EqualTo(level >= 17));
            if (level >= 17)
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
