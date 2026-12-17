using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Ai;

public sealed class BondF5Tests
{
    private readonly ContentId _id = new("enemy.test");
    private readonly ContentId _boss = new("boss.test");
    private RecordingEvents _events;
    private PetSystem _pets;
    private EnemySystem _enemies;
    private CombatBlackboard _board;
    private PetAgent Lead => _pets.Pets[0];

    [SetUp]
    public void Setup()
    {
        _events = new RecordingEvents();
        _board = new CombatBlackboard();
        _pets = new PetSystem(new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1f),
            _events, new RecordingIntents());
        _pets.SpawnBeside(Vector3.UnitZ, 0f);
        var foe = new EnemySpec(_id, new LocKey("enemy.test"), 100f, 1f, 1, 1, 1f, false,
            1f, 1f, 0.1f, 0.1f, 20f, EnemyBehaviourKind.Chaser);
        var boss = new BossSpec(_boss, _id, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.5f) }, 1f);
        _enemies = new EnemySystem(new ContentCatalog(Array.Empty<CharacterSpec>(), new[] { foe },
            bosses: new[] { boss }), _events, new FixedRandom(42), new DepthScaling(Scalings.Design()), 64);
    }

    private EnemyAgent At(float x) => _enemies.Spawn(_id, Lead.Position + new Vector3(x, 100f, 0f));

    private void Read(float now = 0f, int thrown = 0) =>
        _pets.RefreshBondTriggers(_board, now, _enemies.Registry, thrown);

    private static TriggerClause Clause(BondTrigger field) => new(field, new LocKey(field switch
    {
        BondTrigger.MarkedBiteReady => "trigger.markedBiteReady.atLeast",
        BondTrigger.EnemiesWithin3mOfOwner => "trigger.enemiesWithin3mOfOwner.atLeast",
        BondTrigger.ApexOpportunity => "trigger.apexOpportunity.atLeast",
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    }));

    [TestCase(1.3999f, true)]
    [TestCase(1.4f, true)]
    [TestCase(1.4001f, false)]
    public void MarkAndLiveReach_AreRequiredWithoutCommittingQuarry(float distance, bool expected)
    {
        EnemyAgent target = At(distance);
        TriggerClause trigger = Clause(BondTrigger.MarkedBiteReady);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
        _enemies.Mark(target.Id, 5f);
        Read();
        Read();
        Assert.That(trigger.IsMet(_board), Is.EqualTo(expected));
        Assert.That(Lead.QuarryId, Is.Zero);
        Assert.That(_events.Count<PetRetargeted>(), Is.Zero);
        target.Health.ApplyDamage(1000f, 0f);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
    }

    [Test]
    public void MarkedBite_UsesLiveDeadlineAndNewThrow()
    {
        EnemyAgent first = At(1f);
        _enemies.Mark(first.Id, 5f);
        var hero = new CharacterSpec(new ContentId("hero.test"), new LocKey("hero.name"), new LocKey("hero.desc"),
            100f, new MovementSpec(4f, 0.1f, 0.1f, 360f), new TargetingSpec(8f, 1f, 1f, 1f, 0.1f, 0.1f),
            new WeaponSpec(WeaponKind.Cone, 5f, 1f, 2f, 90f, 0.2f), new FocusSpec(1f, 1f, 2f),
            new MovementSkillSpec(MovementSkillKind.Charge, 3f, 0.2f, 3f, 0.1f, 1f, 1f, 0.1f));
        _pets.Tick(0f, 0f, Vector3.Zero, _enemies, new PlayerCombat(hero, _events, new RecordingIntents(), 64));
        Assert.That(_events.Count<PetBit>(), Is.EqualTo(1));
        TriggerClause trigger = Clause(BondTrigger.MarkedBiteReady);
        Read(0.9999f);
        Assert.That(trigger.IsMet(_board), Is.False);
        Read(1f);
        Assert.That(trigger.IsMet(_board), Is.True);
        EnemyAgent far = At(2f);
        _enemies.Mark(far.Id, 5f);
        Read(1f, far.Id);
        Assert.That(trigger.IsMet(_board), Is.False);
        Assert.That(Lead.QuarryId, Is.EqualTo(first.Id));
    }

    [TestCase(2.9999f, true)]
    [TestCase(3f, true)]
    [TestCase(3.0001f, false)]
    public void Challenge_CountsTwoAroundOwner(float distance, bool expected)
    {
        _board.PlayerPosition = Lead.Position + Vector3.UnitX * 16;
        At(16f);
        TriggerClause trigger = Clause(BondTrigger.EnemiesWithin3mOfOwner);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
        EnemyAgent second = At(16f + distance);
        Read();
        Assert.That(trigger.IsMet(_board), Is.EqualTo(expected));
        Assert.That(Clause(BondTrigger.ApexOpportunity).IsMet(_board), Is.False);
        second.Health.ApplyDamage(1000f, 0f);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
    }

    [TestCase(7.9999f, true, true)]
    [TestCase(8f, true, true)]
    [TestCase(8.0001f, true, false)]
    [TestCase(7.9999f, false, true)]
    [TestCase(8f, false, true)]
    [TestCase(8.0001f, false, false)]
    public void Apex_ThreeOrOneBossAroundLead(float distance, bool boss, bool expected)
    {
        _board.PlayerPosition = Lead.Position + Vector3.UnitX * 20f;
        TriggerClause trigger = Clause(BondTrigger.ApexOpportunity);
        if (!boss)
        {
            At(1f);
            At(2f);
        }
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
        EnemyAgent last = boss ? _enemies.SpawnBoss(_boss, Lead.Position + Vector3.UnitX * distance) : At(distance);
        Read();
        Assert.That(trigger.IsMet(_board), Is.EqualTo(expected));
        last.Health.ApplyDamage(10000f, 0f);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
    }

    [TestCase(BondTrigger.MarkedBiteReady, "markedBiteReady")]
    [TestCase(BondTrigger.EnemiesWithin3mOfOwner, "enemiesWithin3mOfOwner")]
    [TestCase(BondTrigger.ApexOpportunity, "apexOpportunity")]
    public void TriggerKeysAndReset(BondTrigger field, string key)
    {
        _enemies.Mark(At(1f).Id, 5f);
        At(2f);
        At(3f);
        Read();
        Assert.That(Clause(field).IsMet(_board), Is.True);
        Assert.That(TriggerText.KeyFor(Clause(field)), Is.EqualTo(new LocKey($"trigger.{key}.atLeast")));
        Assert.That(TriggerText.UnitOf(Clause(field)), Is.EqualTo(TriggerUnit.Count));
        _board.Reset();
        Assert.That(Clause(field).IsMet(_board), Is.False);
    }

    [Test]
    public void BondAndOrdinaryClause_StillRequireBoth()
    {
        var hp = new TriggerClause(TriggerField.HpFraction, TriggerComparison.Below, 0.5f);
        var trigger = new TriggerSpec(new[] { Clause(BondTrigger.MarkedBiteReady), hp });
        Assert.That(TriggerText.KeyFor(hp), Is.EqualTo(TriggerText.KeyFor(hp.Field, hp.Comparison)));
        Assert.That(TriggerText.UnitOf(hp), Is.EqualTo(TriggerUnit.Fraction));
        Assert.That(trigger.IsMet(_board), Is.False);
        _enemies.Mark(At(1f).Id, 5f);
        Read();
        _board.HpFraction = 0.5f;
        Assert.That(trigger.IsMet(_board), Is.False);
        _board.HpFraction = 0.49f;
        Assert.That(trigger.IsMet(_board), Is.True);
    }

    private sealed class Probe : IEffect, IEffectHandler<Probe>, IEffectCastGuard<Probe>
    {
        public PetSystem Pets;
        public int Calls;
        public bool CanCast(Probe effect) => Pets.CanUseBond;
        public void Apply(Probe effect, object source) => Calls++;
        public void Remove(Probe effect, object source) { }
    }

    [Test]
    public void Runner_ManualBypassesCondition_RefusalCostsNothing_AutoWaitsHalfSecond()
    {
        var probe = new Probe { Pets = _pets };
        var effects = new EffectRegistry();
        effects.Register<Probe>(probe);
        var skills = new SkillRunner(effects, _board, _events);
        foreach (BondTrigger field in new[] { BondTrigger.MarkedBiteReady, BondTrigger.EnemiesWithin3mOfOwner,
                     BondTrigger.ApexOpportunity })
        {
            skills.Add(new SkillSpec(new ContentId("skill.test" + skills.Count), new LocKey("skill.name"),
                new LocKey("skill.description"), SkillKind.Active, Array.Empty<IEffect>(),
                new ActiveSpec(10f, new TriggerSpec(new[] { Clause(field) }), new IEffect[] { probe })));
        }

        Read();
        skills.Tick(0f, 0f);
        Assert.That(probe.Calls, Is.Zero);
        _pets.Clear();
        Assert.That(skills.CastNow(skills.IdAt(0), 0f), Is.False);
        Assert.That(skills.IsReady(0), Is.True);
        Assert.That(skills.PaidCasts, Is.Zero);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        _pets.SpawnBeside(Vector3.UnitZ, 0f);
        Assert.That(skills.CastNow(skills.IdAt(0), 0f), Is.True);
        At(0f);
        At(1f);
        At(2f);
        Read();
        skills.Tick(0.4999f, 0.4999f);
        Assert.That(probe.Calls, Is.EqualTo(1));
        skills.Tick(0.0001f, 0.5f);
        Assert.That(skills.IsReady(1), Is.False);
        Assert.That(skills.IsReady(2), Is.True);
        skills.Tick(0.5f, 1f);
        Assert.That(probe.Calls, Is.EqualTo(3));
        Assert.That(_events.Count<SkillCast>(), Is.EqualTo(3));
    }

    [Test]
    public void FullRegistry_StableNoAllocation_FallenClearsReadings()
    {
        _enemies.Mark(At(1f).Id, 5f);
        for (int i = 1; i < 64; i++)
        {
            At(2f);
        }
        TriggerClause trigger = Clause(BondTrigger.ApexOpportunity);
        bool met = false;
        AllocationAssert.None(() =>
        {
            Read();
            met = trigger.IsMet(_board);
        });
        Assert.That(met, Is.True);
        _pets.ApplyDamage(Lead.Id, 1000f, 0f, 1);
        Read();
        Assert.That(trigger.IsMet(_board), Is.False);
        Assert.That(Clause(BondTrigger.MarkedBiteReady).IsMet(_board), Is.False);
        Assert.That(Clause(BondTrigger.EnemiesWithin3mOfOwner).IsMet(_board), Is.False);
    }
}
