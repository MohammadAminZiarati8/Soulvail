using System;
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
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Effects;

[TestFixture]
public sealed class AxeStormTests
{
    private readonly AxeStorm _effect = new();
    private readonly ContentId _target = new("enemy.frog");
    private RecordingEvents _events;
    private PlayerCombat _player;
    private PlayerStats _stats;
    private EnemySystem _enemies;
    private AxeSystem _axes;
    private EffectRegistry _effects;
    private TimedEffects _timed;
    private SimulatedClock _clock;
    private StatusBoard _status;
    private AxeStormHandler _storm;
    private Stat Rate => _player.Weapon.FireRate;
    private Stat Damage => _player.Weapon.Damage;

    [SetUp]
    public void SetUp()
    {
        _events = new RecordingEvents();
        Build(_events);
    }

    [TestCase(1, 6f, 1f)]
    [TestCase(2, 8f, 1f)]
    [TestCase(3, 8f, 1.3f)]
    public void Ranks_DoubleRateAndPaceUntilExactSimulatedDeadline(int rank, float seconds, float damageFactor)
    {
        Learn(rank);
        _clock.Now = 10f;
        Assert.That(_storm.DamageMultiplierAt(_clock.Now), Is.EqualTo(1f));
        Assert.That(Rate.Value, Is.EqualTo(2f));
        _effects.Apply(_effect, this);
        float until = 10f + seconds;
        Assert.That(_storm.State.Active, Is.True);
        Assert.That(_storm.State.Until, Is.EqualTo(until));
        Assert.That(_events.Single<AxeStormChanged>(), Is.EqualTo(_storm.State));
        Assert.That(_status.Count, Is.EqualTo(1));
        Assert.That(_status[0].Id.Value, Is.EqualTo("status.axe-storm"));
        Assert.That(_status[0].IsBuff, Is.True);
        Assert.That(_status[0].Stacks, Is.EqualTo(1));
        Assert.That(_status[0].Duration, Is.EqualTo(seconds));
        Assert.That(_status[0].Remaining, Is.EqualTo(seconds));
        Assert.That(_stats.Resolve(PlayerStat.MoveSpeed).Value, Is.EqualTo(3.1f));

        _clock.Now = until - 0.125f;
        _status.Tick(seconds - 0.125f);
        _storm.ExpireBeforeCombat();
        Assert.That(_status[0].Remaining, Is.EqualTo(0.125f));
        Assert.That(Rate.Value, Is.EqualTo(4f));
        Assert.That(_axes.PaceFactor, Is.EqualTo(2f));
        Assert.That(_storm.DamageMultiplierAt(_clock.Now), Is.EqualTo(damageFactor));
        Assert.That(Damage.ModifierCount, Is.Zero);

        _clock.Now = until;
        Assert.That(_storm.DamageMultiplierAt(_clock.Now), Is.EqualTo(1f));
        _storm.ExpireBeforeCombat();
        AssertInactive();
        _timed.Tick(until);
        Assert.That(_events.Count<AxeStormChanged>(), Is.EqualTo(2));
        Assert.That(_events.Of<AxeStormChanged>()[1], Is.EqualTo(new AxeStormChanged(false, until)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void IndependentRateAndDamage_ExpireInEitherOrder(bool stormFirst)
    {
        Learn(3);
        var other = new object();
        float otherUntil = stormFirst ? 10f : 3f;
        Hold(new ModifyStat(PlayerStat.FireRate, ModifierKind.PercentAdd, 0.25f));
        Hold(new ModifyStat(PlayerStat.WeaponDamage, ModifierKind.PercentMult, 0.5f));
        _effects.Apply(_effect, this);
        Assert.That(Rate.Value, Is.EqualTo(5f));
        Assert.That(_axes.PaceFactor, Is.EqualTo(2.5f));
        Assert.That(Damage.Value, Is.EqualTo(9f));
        Assert.That(Damage.Value * _storm.DamageMultiplierAt(0f), Is.EqualTo(11.7f).Within(1e-5f));

        StepTo(Math.Min(8f, otherUntil));
        Assert.That(_storm.State.Active, Is.EqualTo(!stormFirst));
        Assert.That(Rate.ModifierCount, Is.EqualTo(1));
        Assert.That(Rate.Value, Is.EqualTo(stormFirst ? 2.5f : 4f));
        Assert.That(_axes.PaceFactor, Is.EqualTo(stormFirst ? 1.25f : 2f));
        Assert.That(Damage.Value, Is.EqualTo(stormFirst ? 9f : 6f));
        Assert.That(_storm.DamageMultiplierAt(_clock.Now), Is.EqualTo(stormFirst ? 1f : 1.3f));
        StepTo(Math.Max(8f, otherUntil));
        AssertInactive();
        Assert.That(Damage.Value, Is.EqualTo(6f));

        void Hold(ModifyStat modifier)
        {
            _effects.Apply(modifier, other);
            _timed.Hold(modifier, other, otherUntil);
        }

        void StepTo(float now)
        {
            _clock.Now = now;
            _storm.ExpireBeforeCombat();
            _timed.Tick(now);
        }
    }

    [TestCase(AxeHitKind.OrdinaryOutbound)]
    [TestCase(AxeHitKind.OrdinaryReturn)]
    [TestCase(AxeHitKind.Additional)]
    [TestCase(AxeHitKind.Skill)]
    public void RankThree_UsesContactTimeAcrossBothLaunchBoundaries(AxeHitKind kind)
    {
        Learn(3);
        _stats.AxeReturnDamage.Base = 1.5f;
        EnemyAgent enemy = _enemies.Spawn(_target, Vector3.UnitX);
        float normal = kind == AxeHitKind.OrdinaryReturn ? 9f : 6f;
        Assert.That(ThrowPair(), Is.EqualTo(2));
        _clock.Now = 1f;
        _effects.Apply(_effect, this);
        Assert.That(Contact(), Is.EqualTo(normal * 1.3f).Within(1e-5f));

        _axes.Recall();
        _clock.Now = 8.99f;
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Assert.That(_axes.InFlight[0].Damage, Is.EqualTo(6f));
        _clock.Now = 9f;
        _storm.ExpireBeforeCombat();
        Assert.That(Contact(), Is.EqualTo(normal).Within(1e-5f));

        // Supply the run's hit-time factor at the shared resolver boundary.
        float Contact()
        {
            Axe axe = _axes.InFlight[0];
            float damage = axe.Damage * axe.DamageMultiplier * _storm.DamageMultiplierAt(_clock.Now);
            return _axes.HitResolver.Resolve(kind, enemy.Id, damage, _clock.Now, _player, _enemies).Applied;
        }
    }

    [Test]
    public void Flight_AcceleratesOnceAndWaitsForBothAxesThroughFullHover()
    {
        _stats.LongArcHoverSeconds.Base = 0.5f;
        _stats.LongArcHoverHits.Base = 2f;
        Rate.Add(new Modifier(ModifierKind.PercentAdd, 0.25f, this));
        Assert.That(ThrowPair(), Is.EqualTo(2));
        Fly(0.2f);
        Assert.That(_axes.InFlight[0].Position.Length(), Is.EqualTo(2f).Within(1e-5f));
        _effects.Apply(_effect, this);
        Fly(0.2f);
        Assert.That(_axes.InFlight[0].Position.Length(), Is.EqualTo(6f).Within(1e-5f));
        Fly(0.101f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Fly(0.498f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Hover));
        Assert.That(ThrowPair(), Is.Zero);
        Assert.That(_axes.InFlight.Length, Is.EqualTo(2));
        Fly(0.002f);
        Assert.That(_axes.InFlight[0].Pass, Is.EqualTo(AxePass.Back));
        Assert.That(ThrowPair(), Is.Zero);
        Fly(0.4f);
        Assert.That(_axes.InHand, Is.EqualTo(2));
        Assert.That(ThrowPair(), Is.EqualTo(2));

        void Fly(float dt)
        {
            _clock.Now += dt;
            _axes.Tick(dt, _clock.Now, Vector3.Zero, _player, _enemies, null);
        }
    }

    [Test]
    public void Refresh_ReplacesDeadlineAndStatusWithoutStacking()
    {
        _effects.Apply(_effect, this);
        _clock.Now = 4f;
        _status.Tick(4f);
        _effects.Apply(_effect, this);
        Assert.That(_status.Count, Is.EqualTo(1));
        Assert.That(_status[0].Remaining, Is.EqualTo(6f));
        Assert.That(_storm.State.Until, Is.EqualTo(10f));
        Assert.That(_timed.Count, Is.EqualTo(1));
        Assert.That(Rate.ModifierCount, Is.EqualTo(1));
        _clock.Now = 6f;
        _timed.Tick(_clock.Now);
        Assert.That(Rate.Value, Is.EqualTo(4f));
        _clock.Now = 10f;
        _timed.Tick(_clock.Now);
        AssertInactive();
        Assert.That(_events.Count<AxeStormChanged>(), Is.EqualTo(3));
    }

    [Test]
    public void Replacement_IgnoresStaleSourceAndEffect_InterruptionClearsOnlyStormOnce()
    {
        Learn(3);
        var otherId = new ContentId("status.other");
        _status.Post(otherId, true, 12f, 2);
        Rate.Add(new Modifier(ModifierKind.PercentAdd, 0.25f, this));
        _effects.Apply(_effect, this);
        var next = new object();
        _clock.Now = 1f;
        _effects.Apply(_effect, next);
        _effects.Remove(_effect, this);
        _effects.Remove(new AxeStorm(), next);
        Assert.That(_timed.Count, Is.EqualTo(1));
        Assert.That(Rate.Value, Is.EqualTo(5f));
        Assert.That(_status.Count, Is.EqualTo(2));

        _events.Clear();
        _clock.Now = 2f;
        _storm.Clear();
        _storm.Clear();
        _effects.Remove(_effect, next);
        _timed.Tick(20f);
        Assert.That(_events.Single<AxeStormChanged>(), Is.EqualTo(new AxeStormChanged(false, 2f)));
        Assert.That(_storm.DamageMultiplierAt(2f), Is.EqualTo(1f));
        Assert.That(_timed.Count, Is.Zero);
        Assert.That(Rate.Value, Is.EqualTo(2.5f));
        Assert.That(_status.Count, Is.EqualTo(1));
        Assert.That(_status[0].Id, Is.EqualTo(otherId));
    }

    [Test]
    public void RepeatedActivationRefreshAndCleanup_AllocateNothingAndLeaveNoHolds()
    {
        Build(new SilentEvents());
        Learn(3);
        AllocationAssert.None(() =>
        {
            _effects.Apply(_effect, this);
            _status.Tick(0.5f);
            _clock.Now += 0.5f;
            _storm.ExpireBeforeCombat();
            _effects.Apply(_effect, this);
            _clock.Now += 8f;
            _storm.ExpireBeforeCombat();
            _timed.Tick(_clock.Now);
            _effects.Apply(_effect, this);
            _storm.Clear();
        }, 1000);
        AssertInactive();
    }

    [Test]
    public void OtherWeapon_CannotCastOrReceiveStorm()
    {
        Build(_events, returningAxe: false);
        Assert.That(_effects.CanCast(_effect, this), Is.False);
        _effects.Apply(_effect, this);
        AssertInactive();
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void InvalidBaseDuration_IsRejected(float seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new AxeStorm(seconds));

    private void AssertInactive()
    {
        Assert.That(_storm.State.Active, Is.False);
        Assert.That(_storm.DamageMultiplierAt(_clock.Now), Is.EqualTo(1f));
        Assert.That(Rate.Value, Is.EqualTo(2f));
        Assert.That(Rate.ModifierCount, Is.Zero);
        Assert.That(_timed.Count, Is.Zero);
        Assert.That(_status.Count, Is.Zero);
    }

    private int ThrowPair() => _axes.TryThrowPair(Vector3.Zero, 8f * Vector3.UnitX, Damage.Value, _clock.Now);

    private void Learn(int rank)
    {
        if (rank >= 2)
        {
            _effects.Apply(new ModifyStat(PlayerStat.AxeStormExtraSeconds, ModifierKind.Flat, 2f), this);
        }

        if (rank >= 3)
        {
            _effects.Apply(new ModifyStat(PlayerStat.AxeStormDamageBonus, ModifierKind.Flat, 0.3f), this);
        }
    }

    private void Build(IDomainEvents events, bool returningAxe = true)
    {
        const int capacity = 8;
        var weapon = returningAxe
            ? new WeaponSpec(WeaponKind.ReturningAxe, 6f, 2f, 8f, 360f, 0.4f,
                shotRadius: 0.3f, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f)
            : new WeaponSpec(WeaponKind.Cone, 6f, 2f, 8f, 120f, 0.4f);
        var character = new CharacterSpec(new ContentId("character.test"),
            new LocKey("character.test.name"), new LocKey("character.test.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            weapon, new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f));
        var frog = new EnemySpec(_target, new LocKey("enemy.frog.name"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.5f, 0.6f, 0.8f, 30f, EnemyBehaviourKind.Static);
        var catalog = new ContentCatalog(new[] { character }, new[] { frog });
        _player = new PlayerCombat(character, events, new RecordingIntents(), capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), capacity);
        _axes = returningAxe ? new AxeSystem(events, _stats, weapon) : null;
        _effects = new EffectRegistry();
        _effects.Register<ModifyStat>(new ModifyStatHandler(_stats));
        _timed = new TimedEffects(_effects);
        _clock = new SimulatedClock();
        _status = new StatusBoard();
        _storm = new AxeStormHandler(_player, _stats, _timed, _clock, events);
        _storm.AttachStatus(_status);
        _effects.Register<AxeStorm>(_storm);
    }
}
