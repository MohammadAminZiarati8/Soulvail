using System;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;
using static Soulvail.Tests.Core.Combat.CrosswindTests;
using static Soulvail.Tests.Core.Combat.DervishPassiveTests;
using static Soulvail.Tests.Core.Combat.WindGlideTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class WindBarrierTests
{
    private RunSession _run;
    private WorldSnapshot _world;
    private RecordingEvents _log;
    private PlayerCombat _player;

    [SetUp]
    public void StartRun()
    {
        (_run, _world, _log) = Start(Array.Empty<Vector3>(), skill: Glide());
        _player = Service<PlayerCombat>(_run, "Combat");
        LearnWind(_run);
    }

    private static void LearnWind(RunSession run)
    {
        Rank(run, PlayerStat.MoveSpeed, 0.1f, ModifierKind.PercentAdd);
        Rank(run, PlayerStat.MovementSkillCooldown, -0.5f);
        Rank(run, PlayerStat.WindBarrierFraction, 0.15f);
    }

    private void Advance(float dt) => Tick(_run, _world, dt);

    private void Land()
    {
        _run.MovementSkill();
        Advance(0.5f);
    }

    [Test]
    public void ProtectionEndsBeforeLandingAndPartialLastFrameCountsAgainstTheTimer()
    {
        _run.MovementSkill();
        Advance(0.0625f);
        Assert.That(_player.ApplyDamage(1f, _run.State.Time).Blocked, Is.True);
        Advance(0.0625f);
        Assert.That(_log.Count<WindGlideProtectionEnded>(), Is.EqualTo(1));
        Assert.That(_run.State.WindBarrierRemaining, Is.Zero);
        Assert.That(_player.ApplyDamage(2f, _run.State.Time).ToHp, Is.EqualTo(2f));
        Advance(0.5f);
        Assert.That(_log.Count<WindGlideLanded>(), Is.EqualTo(1));
        Assert.That(_log.Single<WindBarrierGranted>().Seconds, Is.EqualTo(1.875f));
        Assert.That(_log.Single<ShieldGranted>().BondBarrier, Is.False);
        Assert.That(_run.State.WindBarrierRemaining, Is.EqualTo(15f).Within(1e-5f));
        Assert.That(_run.State.PlayerShield, Is.Zero);
        Advance(1.75f);
        Assert.That(_run.State.WindBarrierRemaining, Is.Positive);
        Advance(0.125f);
        Assert.That(_run.State.PlayerGrantedShield, Is.Zero);
        Assert.That(_log.Count<WindBarrierExpired>(), Is.EqualTo(1));
        Assert.That(_log.Count<WindBarrierHit>(), Is.Zero);
    }

    [TestCase(5f, 10f, 0f)]
    [TestCase(15f, 0f, 0f)]
    [TestCase(21f, 0f, 6f)]
    public void DirectProjectileReportsLocalRippleExactBreakAndOverflow(float damage, float remaining, float hpLoss)
    {
        _world.PlayerPosition = Vector3.UnitZ * 5f;
        Land();
        var shot = new Projectile(Enemy, 42, _world.PlayerPosition + Vector3.UnitX * 4f + Vector3.UnitY,
            _world.PlayerPosition, 16f, 0.5f, damage);
        Service<ProjectileSystem>(_run, "Projectiles").Fire(shot, _run.State.Time);
        Advance(0.25f);
        WindBarrierHit hit = _log.Single<WindBarrierHit>();
        Assert.That(hit.TowardSource, Is.EqualTo(Vector3.UnitX));
        Assert.That(hit.Subdued, Is.False);
        Assert.That(hit.Absorbed, Is.EqualTo(damage - hpLoss).Within(1e-5f));
        Assert.That(hit.Remaining, Is.EqualTo(remaining).Within(1e-5f));
        Assert.That(hit.Broke, Is.EqualTo(remaining == 0f));
        Assert.That(_run.State.PlayerGrantedShield, Is.EqualTo(remaining).Within(1e-5f));
        Assert.That(_run.State.PlayerHp, Is.EqualTo(100f - hpLoss).Within(1e-5f));
        Assert.That(_log.Count<PlayerDamaged>(), Is.EqualTo(hpLoss > 0f ? 1 : 0));
        Advance(2f);
        Assert.That(_log.Count<WindBarrierExpired>(), Is.EqualTo(remaining > 0f ? 1 : 0));
        Assert.That(_log.Count<ShieldGrantExpired>(), Is.EqualTo(1));
    }

    [TestCase(4f)]
    [TestCase(15f)]
    [TestCase(20f)]
    public void PulsesUseSubduedFeedbackEvenWhenFullyAbsorbed(float damage)
    {
        Land();
        DamageResult result = _player.ApplyPulse(damage, _run.State.Time);
        var hit = _log.Single<WindBarrierHit>();
        Assert.That(hit.Subdued, Is.True);
        Assert.That(hit.TowardSource, Is.Null);
        Assert.That(hit.Broke, Is.EqualTo(damage >= 15f));
        Assert.That(hit.Absorbed, Is.EqualTo(MathF.Min(damage, 15f)).Within(1e-5f));
        Assert.That(result.ToHp, Is.EqualTo(MathF.Max(damage - 15f, 0f)).Within(1e-5f));
        Assert.That(_log.Count<PlayerDamaged>(), Is.EqualTo(damage > 15f ? 1 : 0));
        if (result.ToHp > 0f)
            Assert.That(_log.Single<PlayerDamaged>().IsPulse, Is.True);
    }

    [Test]
    public void ReplacementKeepsSpendOrderAndExpiryRemovesOnlyItsOwnRemainder()
    {
        object first = new(), last = new();
        _player.Health.GrantShield(4f, first);
        Land();
        _player.Health.GrantShield(7f, last);
        _player.ApplyPulse(3f, _run.State.Time);
        Assert.That(_log.Count<WindBarrierHit>(), Is.Zero);
        _player.ApplyPulse(5f, _run.State.Time);
        Assert.That(_log.Single<WindBarrierHit>().Absorbed, Is.EqualTo(4f));
        Advance(1f);
        _run.MovementSkill();
        Advance(0.0625f);
        Assert.That(_player.ApplyPulse(3f, _run.State.Time).Blocked, Is.True);
        Assert.That(_log.Count<WindBarrierHit>(), Is.EqualTo(1));
        Advance(0.4375f);
        Assert.That(_log.Count<WindBarrierGranted>(), Is.EqualTo(2));
        Assert.That(_run.State.PlayerGrantedShield, Is.EqualTo(22f).Within(1e-5f));
        _player.ApplyDamage(5f, _run.State.Time);
        Assert.That(_player.Health.GrantedShieldOf(last), Is.EqualTo(7f));
        Advance(0.5f);
        Assert.That(_log.Count<WindBarrierExpired>(), Is.Zero);
        Assert.That(_run.State.WindBarrierRemaining, Is.EqualTo(10f).Within(1e-5f));
        Advance(1.5f);
        Assert.That(_log.Single<ShieldGrantExpired>().Removed, Is.EqualTo(10f).Within(1e-5f));
        Assert.That(_run.State.PlayerGrantedShield, Is.EqualTo(7f));
        Assert.That(_player.Health.GrantedShieldOf(last), Is.EqualTo(7f));
    }

    [Test]
    public void BreakingOneSourceDoesNotSpendTheOverflowTwice()
    {
        Land();
        _player.Health.GrantShield(9f, this);
        _player.ApplyDamage(20f, _run.State.Time);
        Assert.That(_log.Single<WindBarrierHit>().Broke, Is.True);
        Assert.That(_log.Single<ShieldGrantExpired>().Total, Is.EqualTo(4f).Within(1e-5f));
        Assert.That(_player.Health.GrantedShieldOf(this), Is.EqualTo(4f).Within(1e-5f));
        Assert.That(_run.State.PlayerHp, Is.EqualTo(100f));
        Assert.That(_log.Count<PlayerDamaged>(), Is.Zero);
    }

    [Test]
    public void ExpiryWinsAgainstProjectileOnTheSameTick()
    {
        Rank(_run, PlayerStat.WindBarrierSeconds, -1f);
        Land();
        var shot = new Projectile(Enemy, 42, Vector3.UnitZ * 8f, Vector3.Zero, 8f, 0.5f, 4f);
        Service<ProjectileSystem>(_run, "Projectiles").Fire(shot, _run.State.Time);
        Advance(1f);
        Assert.That(_run.State.PlayerHp, Is.EqualTo(96f));
        Assert.That(_log.Count<WindBarrierExpired>(), Is.EqualTo(1));
        Assert.That(_log.Count<WindBarrierHit>(), Is.Zero);
        Assert.That(_log.Single<PlayerDamaged>().ToHp, Is.EqualTo(4f));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LethalDamageOrHoldCancelsWithoutLanding(bool death)
    {
        _run.MovementSkill();
        Advance(0.25f);
        if (death)
            _player.ApplyDamage(1000f, _run.State.Time);
        else
            Service<PlayerMotor>(_run, "Motor").Hold(1f);
        if (!death)
            Advance(0.25f);
        Assert.That(_run.State.IsGliding, Is.False);
        Assert.That(_log.Count<WindGlideLanded>() + _log.Count<WindBarrierGranted>(), Is.Zero);
        Assert.That(_run.State.PlayerGrantedShield, Is.Zero);
    }

    [Test]
    public void ClearDiscardsTheGrantSilentlyAndArrivalKeepsWindRanks()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), stages: 2, hp: 15f, skill: Glide());
        LearnWind(run);
        world.SpawnPoints = new[] { Vector3.UnitZ * 12f };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
            Tick(run, world, 0.125f);
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = Vector3.UnitZ, HasLineOfSight = true };
        run.MovementSkill();
        for (int i = 0; i < 20 && log.Count<StageCleared>() == 0; i++)
            Tick(run, world, 0.125f);
        Assert.That(log.Count<WindBarrierGranted>(), Is.EqualTo(1));
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        Assert.That(run.State.PlayerGrantedShield, Is.Zero);
        world.EnemyCount = 0;
        world.HasGate = true;
        Tick(run, world, 12f);
        Tick(run, world, 0.5f);
        Tick(run, world, 0.5f);
        Assert.That(run.State.StageIndex, Is.EqualTo(2));
        Assert.That(run.State.WindBarrierRemaining, Is.Zero);
        Assert.That(log.Count<WindBarrierExpired>() + log.Count<WindBarrierHit>(), Is.Zero);
        Assert.That(Service<PlayerCombat>(run, "Combat").Charge.Cooldown.Value, Is.EqualTo(1.5f));
    }

    [Test]
    public void RunEndSilentlyDiscardsOnlyWindBarrier()
    {
        Land();
        _player.Health.GrantShield(3f, this);
        _run.End();
        Assert.That(_run.State.WindBarrierRemaining, Is.Zero);
        Assert.That(_player.Health.GrantedShieldOf(this), Is.EqualTo(3f));
        Assert.That(_log.Count<WindBarrierExpired>() + _log.Count<WindBarrierHit>(), Is.Zero);
    }

    [Test]
    public void RepeatedLandingsHitsAndExpiryAllocateNothing()
    {
        var sink = new RecordingIntents();
        var (run, world, _) = Start(Array.Empty<Vector3>(), skill: Glide(), silent: true, intents: sink);
        var player = Service<PlayerCombat>(run, "Combat");
        LearnWind(run);
        AllocationAssert.None(() =>
        {
            sink.Clear();
            run.MovementSkill();
            Tick(run, world, 0.5f);
            player.ApplyPulse(5f, run.State.Time);
            Tick(run, world, 2f);
        }, 200);
        Assert.That(run.State.PlayerHp, Is.EqualTo(100f));
    }
}
