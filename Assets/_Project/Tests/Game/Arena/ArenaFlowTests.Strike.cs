using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    private ArenaStrikeCue _cue;
    private int _locks, _strikes;

    private void Hazard()
    {
        Reach(11, ArenaObjective.Hazard);
        _locks = _strikes = 0;
        _cue = default;
        _world.PlayerPosition = Vector3.Zero;
        _world.Dt = .125f;
        _world.ClearApproach = (p, _, _) => p.Length() < 5;
        _hub.Subscribe<ArenaStrikeCue>(e =>
        {
            _cue = e;
            if (e.Phase == StrikePhase.Warning && e.Progress == 0)
                _locks++;
            if (e.Phase == StrikePhase.Fade && e.Progress == 0)
                _strikes++;
        });
    }

    [TestCase(-17.49f, -17.49f)]
    [TestCase(-17.49f, 17.49f)]
    [TestCase(17.49f, -17.49f)]
    [TestCase(17.49f, 17.49f)]
    public void CornerNeedsOnlyAWalk(float x, float z)
    {
        Hazard();
        var origin = new Vector3(x, 0, z);
        _world.PlayerPosition = origin;
        Vector3 exit = default;
        _world.ClearApproach = (p, target, radius) =>
        {
            if (Vector3.Distance(p, origin) > 3.3f || Math.Abs(p.X) + radius > 18 || Math.Abs(p.Z) + radius > 18)
                return false;
            exit = p;
            return true;
        };
        Until(() => _locks == 1);
        Assert.LessOrEqual(Math.Abs(_cue.Centre.X) + 1.25f, 18);
        Assert.LessOrEqual(Math.Abs(_cue.Centre.Z) + 5, 18);
        Assert.LessOrEqual(Vector3.Distance(exit, origin), 3 * (1.5f - .4f));
        Assert.Greater(Math.Abs(exit.X - _cue.Centre.X), 1.25f + .495f);
        float hp = State.PlayerHp;
        _world.PlayerPosition = exit;
        Until(() => _strikes == 1);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    [Test]
    public void CancelUnpaidStrikeOnLastKill()
    {
        Hazard();
        _combat.Weapon.FireRate.Base = 0;
        _world.ClearApproach = (_, _, _) => true;
        for (int step = 0; step < 200 && State.EnemiesLeft > 1; step++)
        {
            foreach (var actor in _enemies.Registry.Alive)
                if (actor.IsAlive)
                {
                    Pierce(actor.Id);
                    break;
                }
            Step();
        }
        Assert.AreEqual(1, State.EnemiesLeft);
        Until(() => _enemies.LivingCount() == 1 && _cue.Phase == StrikePhase.Warning);
        int strikes = _strikes;
        foreach (var actor in _enemies.Registry.Alive)
            if (actor.IsAlive)
                Pierce(actor.Id);
        Step();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
        Accept();
        for (int i = 0; i < 13; i++)
            Step();
        Assert.AreEqual(strikes, _strikes);
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FullVolleyRequiresAWalkableExit(bool closeLastExit)
    {
        Hazard();
        var shots = Read<ProjectileSystem>("Projectiles");
        Read<PlayerMotor>("Motor").Speed.Base = 2;
        for (int i = 0; i < 11; i++)
            Step();
        // Thirty-two landings one second out. Only the negative X lane is free.
        for (int i = 0; i < 32; i++)
        {
            var axis = (i % 3) switch { 0 => Vector3.UnitZ, 1 => -Vector3.UnitZ, _ => Vector3.UnitX };
            var end = (i == 31 && closeLastExit ? -Vector3.UnitX : axis) * 1.8f;
            shots.Fire(new Projectile(new ContentId("shot.test"), 1,
                end + Vector3.UnitZ * 5, end, 5, .4f, 1, ShotSide.AtPlayer), State.Time);
        }
        Assert.AreEqual(32, shots.InFlightCount);
        float hp = State.PlayerHp;
        Step();
        Assert.AreEqual(closeLastExit ? 0 : 1, _locks);
        if (!closeLastExit)
        {
            Assert.IsFalse(_cue.Across);
            for (int i = 0; i < 12; i++)
            {
                if (i >= 4)
                    _world.PlayerPosition -= Vector3.UnitX * (.125f * 2);
                Step();
            }
            Assert.AreEqual(1, _strikes);
            Assert.AreEqual(hp, State.PlayerHp);
        }
    }

    [Test]
    public void AvoidOneLandingAndRejectFourBlockedExits()
    {
        Hazard();
        var shots = Read<ProjectileSystem>("Projectiles");
        void Block(Vector3 end) => shots.Fire(new Projectile(new ContentId("shot.test"), 1,
            end + Vector3.UnitZ * 5, end, 5, .4f, 1, ShotSide.AtPlayer), State.Time);
        for (int i = 0; i < 11; i++)
            Step();
        Block(Vector3.UnitX * 1.8f);
        Block(-Vector3.UnitX * 1.8f);
        Block(Vector3.UnitZ * 1.8f);
        Block(-Vector3.UnitZ * 1.8f);
        Step();
        Assert.Zero(_locks);
        for (int i = 0; i < 7; i++)
            Step();
        Block(Vector3.UnitX * 1.8f);
        Step();
        Assert.AreEqual(1, _locks);
        float hp = State.PlayerHp;
        _world.PlayerPosition = -Vector3.UnitX * 2;
        Until(() => _strikes == 1);
        Assert.AreEqual(hp, State.PlayerHp);
    }

    [TestCase(1.25f, 5, true)]
    [TestCase(-1.25f, -5, true)]
    [TestCase(1.251f, 0, false)]
    [TestCase(0, -5.001f, false)]
    public void StrikeIsOneLockedInclusiveLane(float x, float z, bool hit)
    {
        Hazard();
        Until(() => _locks == 1);
        Assert.AreEqual(Vector3.Zero, _cue.Centre);
        Assert.AreEqual(2.5f, _cue.Width);
        Assert.AreEqual(10, _cue.Length);
        Assert.IsFalse(_cue.Across);
        float hp = State.PlayerHp;
        _world.PlayerPosition = new Vector3(x, 0, z);
        for (int i = 0; i < 11; i++)
            Step();
        float progress = _cue.Progress;
        _world.Dt = 0;
        Step();
        Assert.AreEqual(progress, _cue.Progress);
        Assert.AreEqual(11f / 12, progress, .00001);
        Assert.AreEqual(Vector3.Zero, _cue.Centre);
        Assert.AreEqual(hp, State.PlayerHp);
        _world.Dt = .125f;
        Step();
        Assert.AreEqual(1, _strikes);
        Assert.AreEqual(StrikePhase.Fade, _cue.Phase);
        for (int i = 0; i < 3; i++)
            Step();
        Assert.AreEqual(.75f, _cue.Progress);
        Step();
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
        Assert.AreEqual(hit ? hp - 8 : hp, State.PlayerHp);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void StrikeUsesCombatProtection(int protection)
    {
        Hazard();
        Until(() => _locks == 1);
        for (int i = 0; i < 11; i++)
            Step();
        if (protection == 0)
            _combat.Health.GrantShield(10, this);
        else if (protection == 1)
            _run.MovementSkill();
        else
            _combat.ApplyDamage(1, State.Time);
        float hp = State.PlayerHp;
        Step();
        Assert.AreEqual(1, _strikes);
        Assert.AreEqual(hp, State.PlayerHp);
        if (protection == 0)
            Assert.AreEqual(2, _combat.Health.GrantedShield);
        else
            Assert.IsTrue(_combat.Health.IsInvulnerable);
    }

    [Test]
    public void FourImpactsAreSpacedAndStop()
    {
        Hazard();
        for (int i = 1; i <= 4; i++)
        {
            Until(() => _strikes == i);
            for (int j = 0; j < 47; j++)
                Step();
            Assert.AreEqual(i, _strikes);
        }
        AllocationAssert.None(() => Step(), 100);
        Assert.AreEqual(4, _locks);
        Assert.AreEqual(4, _strikes);
    }

    [Test]
    public void NoRouteNoStrikeAndNewDangerCancels()
    {
        Hazard();
        var motor = Read<PlayerMotor>("Motor");
        motor.Speed.Base = .1f;
        for (int i = 0; i < 20; i++)
            Step();
        Assert.Zero(_locks);
        motor.Speed.Base = 3;
        _world.ClearApproach = (_, _, _) => false;
        for (int i = 0; i < 8; i++)
            Step();
        Assert.Zero(_locks);
        _world.ClearApproach = (p, _, _) => p.Length() < 5;
        void Shot(Vector3 target) => Read<ProjectileSystem>("Projectiles").Fire(new Projectile(
            new ContentId("shot.test"), 1, target + Vector3.UnitZ * 5, target, 5, .6f, 1, ShotSide.AtPlayer), State.Time);
        Shot(Vector3.Zero);
        for (int i = 0; i < 6; i++)
            Step();
        Assert.Zero(_locks);
        Until(() => _locks == 1);
        Shot(Vector3.UnitX);
        Step();
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
        Until(() => _locks == 2);
        SystemOf<LaneSystem>("_lanes").Open(Vector3.Zero, Vector3.UnitX, 4, 1, 1, 2, State.Time);
        Step();
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
        Assert.Zero(_strikes);
        Until(() => _locks == 3);
        _run.End();
        Assert.AreEqual(StrikePhase.Hidden, _cue.Phase);
    }
}
