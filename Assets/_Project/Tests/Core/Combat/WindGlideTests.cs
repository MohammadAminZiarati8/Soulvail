using System;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Ai;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class WindGlideTests
{
    internal static MovementSkillSpec Glide(float opening = 0.125f, float trail = 0f, float damage = 0f) =>
        new(MovementSkillKind.WindGlide, 6f, 0.5f, 2f, 0.15f, damage, 0f, trail, openingProtection: opening);

    private static T Service<T>(RunSession run, string name) =>
        (T)typeof(RunState).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run.State);

    [TestCase(0f)]
    [TestCase(-0.1f)]
    [TestCase(0.5f)]
    [TestCase(0.6f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void ProtectionMustBeInsideTravel(float opening) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Glide(opening));

    [Test]
    public void RejectsRollPayloadAndProtectionOnOtherKinds()
    {
        Assert.Throws<ArgumentException>(() => Glide(trail: 0.1f));
        Assert.Throws<ArgumentException>(() => Glide(damage: 1f));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MovementSkillSpec(MovementSkillKind.Charge, 6f, 0.5f, 2f, 0.15f, 0f, 0f, 0f,
                openingProtection: 0.1f));
    }

    [Test]
    public void NeutralLaunchUsesFacingThenSteersAndCoastsIndependentlyOfAim()
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(new[] { Vector3.UnitX * 5f }, rate: 8f, intents: sink, skill: Glide());
        Tick(run, world, 0.125f);
        Assert.That(run.State.PlayerFacing, Is.EqualTo(Vector3.UnitX));
        run.MovementSkill();
        Tick(run, world, 0.0625f);
        Assert.That(log.Single<WindGlideStarted>().Direction, Is.EqualTo(Vector2.UnitX));
        Assert.That(sink.LastPlayerMove.Velocity, Is.EqualTo(Vector3.UnitX * 12f));
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.EqualTo(0.0625f));
        Assert.That(run.State.HasGlideProtection, Is.True);
        world.MoveInput = -Vector2.UnitY * 0.25f;
        Tick(run, world, 0.0625f);
        Assert.That(run.State.HasGlideProtection, Is.False);
        Assert.That(log.Count<WindGlideProtectionEnded>(), Is.EqualTo(1));
        Assert.That(log.Count<WindGlideLanded>(), Is.Zero);
        Assert.That(run.State.PlayerShield, Is.Zero);
        world.MoveInput = Vector2.Zero;
        Tick(run, world, 0.125f);
        Assert.That(sink.LastPlayerMove.Velocity, Is.EqualTo(-Vector3.UnitZ * 12f));
        Assert.That(sink.LastPlayerMove.Facing, Is.EqualTo(Vector3.UnitX));
        world.MoveInput = Vector2.UnitY;
        Tick(run, world, 0.125f);
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(Vector3.UnitZ * 12f));
        Tick(run, world, 0.125f);
        Assert.That(run.State.IsGliding, Is.False);
        Assert.That(log.Count<WindGlideLanded>(), Is.EqualTo(1));
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.EqualTo(0.125f));
        Assert.That(sink.LastPlayerMove.Velocity.Z, Is.EqualTo(3.1f));
        Assert.That(sink.LastPlayerMove.Facing, Is.EqualTo(Vector3.UnitX));
        Assert.That(sink.Charges, Is.Empty);
        Assert.That(sink.PlayerMoves.Count, Is.EqualTo(6));
        Assert.That(log.Count<ChargeStarted>() + log.Count<ChargeEnded>(), Is.Zero);
    }

    [Test]
    public void PartialLanding_ClipsTravelAndResumesWithoutLosingAFrame()
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), intents: sink, skill: Glide());
        world.MoveInput = Vector2.UnitX;
        run.MovementSkill();
        float distance = 0f;
        foreach (float dt in new[] { 0.03f, 0.1f, 0.2f, 0.15f, 0.05f })
        {
            Tick(run, world, dt);
            PlayerMoveIntent move = sink.LastPlayerMove;
            distance += move.GlideVelocity.X * move.GlideSeconds;
        }
        Assert.That(distance, Is.EqualTo(6f).Within(1e-5f));
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.EqualTo(0.02f).Within(1e-5f));
        Assert.That(sink.LastPlayerMove.WalkVelocity.X, Is.EqualTo(3.1f));
        world.MoveInput = -Vector2.UnitX;
        Tick(run, world, 0.125f);
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.Zero);
        Assert.That(sink.LastPlayerMove.Velocity.X, Is.EqualTo(-3.1f));
        Assert.That(log.Count<WindGlideLanded>(), Is.EqualTo(1));
    }

    [TestCase(1.85f, true)]
    [TestCase(1.849f, false)]
    public void BufferRespectsDeadlineAndCooldown(float pressAt, bool accepted)
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), intents: sink, skill: Glide());
        run.MovementSkill();
        Tick(run, world, 0.05f);
        Assert.That(run.State.MovementSkillReadyCharges, Is.Zero);
        Assert.That(run.State.MovementSkillCooldownFraction, Is.EqualTo(0.975f).Within(1e-5f));
        run.MovementSkill();
        Tick(run, world, 0.95f);
        Tick(run, world, pressAt - 1f);
        Assert.That(log.Count<WindGlideStarted>(), Is.EqualTo(1));
        run.MovementSkill();
        Tick(run, world, 1.99f - pressAt);
        Assert.That(run.State.IsGliding, Is.False);
        Tick(run, world, 0.04f);
        Assert.That(run.State.IsGliding, Is.EqualTo(accepted));
        Assert.That(run.State.MovementSkillReadyCharges, Is.EqualTo(accepted ? 0 : 1));
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.EqualTo(accepted ? 0.03f : 0f).Within(1e-5f));
        Assert.That(sink.LastPlayerMove.GlideOffset, Is.EqualTo(accepted ? 0.01f : 0f).Within(1e-5f));
    }

    [TestCase(0.0625f, true)]
    [TestCase(0.125f, false)]
    public void ImminentLethalProjectile_UsesOpeningBeforeDamageAndCancelsSilently(float flight, bool survives)
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), intents: sink, skill: Glide());
        Service<ProjectileSystem>(run, "Projectiles").Fire(
            new Projectile(Enemy, 1, Vector3.UnitZ, Vector3.Zero, 1f / flight, 1f, 500f), 0f);
        run.MovementSkill();
        Tick(run, world, 0.0625f);
        if (!survives)
        {
            sink.Clear();
            Tick(run, world, 0.0625f);
            Assert.That(sink.PlayerMoves, Is.Empty);
        }
        Assert.That(run.State.InFlightProjectiles, Is.Zero);
        Assert.That(run.IsRunning, Is.EqualTo(survives));
        Assert.That(run.State.IsGliding, Is.EqualTo(survives));
        Assert.That(log.Count<PlayerDied>(), Is.EqualTo(survives ? 0 : 1));
        run.End();
        Assert.That(run.State.IsGliding || run.State.HasGlideProtection, Is.False);
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(Vector3.Zero));
        Assert.That(log.Count<WindGlideLanded>(), Is.Zero);
        Assert.That(log.Count<WindGlideProtectionEnded>(), Is.EqualTo(survives ? 0 : 1));
    }

    [Test]
    public void BufferedAtExactRecharge_StartsProtectionWithoutBorrowingTravel()
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), intents: sink, skill: Glide());
        run.MovementSkill();
        Tick(run, world, 0.125f);
        Tick(run, world, 1.75f);
        run.MovementSkill();
        Tick(run, world, 0.125f);
        Assert.That(log.Count<WindGlideStarted>(), Is.EqualTo(2));
        Assert.That(run.State.HasGlideProtection, Is.True);
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.Zero);
        Tick(run, world, 0.0625f);
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.EqualTo(0.0625f));
        Assert.That(run.State.HasGlideProtection, Is.True);
    }

    [Test]
    public void DirectHitsAndPulses_AfterOpeningKeepComboCadenceAndSteering()
    {
        var (run, world, log) = Start(new[] { Vector3.UnitZ * 8f }, rate: 8f, skill: Glide());
        var player = Service<PlayerCombat>(run, "Combat");
        run.MovementSkill();
        for (int i = 1; i <= 8; i++)
        {
            world.MoveInput = i <= 3 ? Vector2.UnitX : -Vector2.UnitX;
            Tick(run, world, 0.0625f);
            if (i <= 2)
            {
                Assert.That(player.ApplyDamage(10f, run.State.Time).Blocked, Is.EqualTo(i == 1));
                Assert.That(player.ApplyPulse(5f, run.State.Time).Blocked, Is.EqualTo(i == 1));
            }
            if (i == 4)
            {
                Assert.That(run.State.PlayerVelocity, Is.EqualTo(-Vector3.UnitX * 12f));
            }
            Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(i / 2));
        }
        Assert.That(run.State.PlayerHp, Is.EqualTo(85f));
        var releases = log.Of<CrescentReleased>();
        Assert.That(releases[0].Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(releases[1].Wave.Stroke, Is.EqualTo(CrescentStroke.Left));
        Assert.That(releases[2].Wave.Stroke, Is.EqualTo(CrescentStroke.Twin));
        Assert.That(releases[3].Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
    }

    [Test]
    public void EvenWithModifiers_NoSweepGuardOrOrdinarySpeedScaling()
    {
        var (run, world, _) = Start(new[] { Vector3.UnitX }, hp: 1f, skill: Glide());
        var player = Service<PlayerCombat>(run, "Combat");
        player.Charge.Damage.Add(new Modifier(ModifierKind.Flat, 100f, this));
        player.Charge.RollGuardSeconds.Add(new Modifier(ModifierKind.Flat, 1f, this));
        Service<PlayerMotor>(run, "Motor").Speed.Add(new Modifier(ModifierKind.Flat, 1f, this));
        run.MovementSkill();
        Tick(run, world, 0.05f);
        run.ReportChargeHits(new[] { 1 });
        Assert.That(run.State.IsEnemyAlive(1), Is.True);
        Assert.That(run.State.PlayerVelocity.Length(), Is.EqualTo(12f));
        Tick(run, world, 0.5f);
        Assert.That(player.Charge.IsGuarding, Is.False);
        Assert.That(player.ApplyDamage(10f, run.State.Time).Applied, Is.EqualTo(10f));
    }

    [Test]
    public void ForcedHoldInterruptsTravelWithoutLandingOrRestoringCooldown()
    {
        var sink = new RecordingIntents();
        var (run, world, log) = Start(Array.Empty<Vector3>(), intents: sink, skill: Glide());
        run.MovementSkill();
        Tick(run, world, 0.15f);
        Service<PlayerMotor>(run, "Motor").Hold(0.125f);
        Tick(run, world, 0.0625f);
        Assert.That(sink.LastPlayerMove.GlideSeconds, Is.Zero);
        Assert.That(run.State.IsGliding, Is.False);
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(Vector3.Zero));
        run.MovementSkill();
        world.MoveInput = Vector2.UnitX;
        Tick(run, world, 0.0625f);
        Tick(run, world, 0.4f);
        Assert.That(run.State.MovementSkillReadyCharges, Is.Zero);
        Assert.That(run.State.PlayerVelocity.X, Is.EqualTo(3.1f));
        Assert.That(log.Count<WindGlideLanded>(), Is.Zero);
    }

    [Test]
    public void TornadoPulseAndPull_StillReachGroundedGlide()
    {
        var arena = new StormCallerBehaviourTests.Arena(hero: Character(skill: Glide()));
        arena.Rise();
        arena.StartSpaceMove();
        arena.Player.Tick(0.25f, arena.Now + 0.25f, arena.Snapshot, ReadOnlySpan<EnemyAgent>.Empty, Vector3.UnitZ);
        arena.Step(0.5f, Vector3.UnitZ * 3.6f);
        arena.Motor.Tick(0.5f, Vector2.Zero, null);
        Assert.That(arena.Player.Charge.IsActive, Is.True);
        Assert.That(arena.Player.Health.Current, Is.EqualTo(95f));
        Assert.That(arena.Motor.Velocity.Z, Is.LessThan(0f));
    }

    [Test]
    public void ClearCancelsGlideAndPassageCannotCarryInputIntoArrival()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), stages: 2, hp: 4f, skill: Glide());
        world.SpawnPoints = new[] { Vector3.UnitZ * 12f };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
        {
            Tick(run, world, 0.125f);
        }

        world.AddEnemy() = new EnemySense
        {
            Id = log.Single<EnemySpawned>().Id,
            Position = Vector3.UnitZ,
            HasLineOfSight = true,
        };
        Tick(run, world, 0.125f);
        Tick(run, world, 0.125f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(1));
        run.MovementSkill();
        Tick(run, world, 0.0625f);
        Assert.That(log.Count<WindGlideStarted>(), Is.EqualTo(1));
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        Assert.That(run.State.IsGliding, Is.False);
        Assert.That(Service<PlayerCombat>(run, "Combat").Health.IsInvulnerable, Is.False);
        Assert.That(run.State.MovementSkillReadyCharges, Is.EqualTo(1));
        world.EnemyCount = 0;
        world.HasGate = true;
        run.MovementSkill();
        Tick(run, world, 12f);
        Tick(run, world, 0.5f);
        Tick(run, world, 0.5f);
        Assert.That(run.State.StageIndex, Is.EqualTo(2));
        Assert.That(log.Count<WindGlideStarted>(), Is.EqualTo(1));
        Assert.That(log.Count<WindGlideLanded>() + log.Count<WindGlideProtectionEnded>(), Is.Zero);
    }

    [Test]
    public void RepeatedStartsSteeringAndLandings_AllocateNothing()
    {
        var sink = new RecordingIntents();
        var (run, world, _) = Start(Array.Empty<Vector3>(), silent: true, intents: sink, skill: Glide());
        world.MoveInput = Vector2.UnitX;
        AllocationAssert.None(() =>
        {
            sink.Clear();
            run.MovementSkill();
            world.MoveInput = -world.MoveInput;
            Tick(run, world, 0.03125f);
        }, 500);
    }
}
