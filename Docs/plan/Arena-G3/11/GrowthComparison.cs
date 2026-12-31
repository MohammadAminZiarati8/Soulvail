using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;

namespace Soulvail.Tests.Game.Arena;

// A dedicated fixture keeps UnityChecks' class filter off unrelated partial tests.
public sealed class GrowthComparison
{
    [Test, Timeout(900000)]
    public void Balance()
    {
        var driver = new ArenaFlowTests();
        driver.ReadContent();
        driver.Balance();
    }
}

public sealed partial class ArenaFlowTests
{
    private bool _observe = true;
    private readonly StringBuilder _trace = new();
    private int _sample, _frame, _boss, _immuneFrames, _waitFrames, _oneLeft, _first;
    private float _lowest;
    private ulong _digest;
    private readonly Dictionary<int, Body> _liveTrace = new();

    private sealed class Body
    {
        internal Vector3 Position;
        internal float Distance, MinSpeed = float.MaxValue, MaxSpeed, Hp;
        internal int Haste, Slow, Held, Guard, Focus, Alone, Close, Steps;
        internal string Last;
    }

    private void Note(string tag, params object[] fields)
    {
        if (_sample != 0)
            _trace.Append(_sample).Append('\t').Append(_frame).Append('\t').Append(tag)
                .Append('\t').AppendJoin("\t", fields).Append('\n');
    }

    // Same audit on both passes, including order and all five streams.
    private void DigestFrame()
    {
        void Mix(ulong x) => _digest = unchecked((_digest ^ x) * 1099511628211UL);
        void Number(float x) => Mix((uint)BitConverter.SingleToInt32Bits(x));
        void Point(Vector3 p)
        { Number(p.X); Number(p.Z); }
        var r = _random.Capture();
        Mix(r.Spawn);
        Mix(r.Offers);
        Mix(r.Affixes);
        Mix(r.Drops);
        Mix(r.Misc);
        Number(_world.MoveInput.X);
        Number(_world.MoveInput.Y);
        Point(_world.PlayerPosition);
        Point(_world.PlayerVelocity);
        Number(State.PlayerHp);
        Number((float)State.ArenaTotals.Damage);
        Number(_combat.Targeter.CurrentTargetId);
        Number(State.ArenaWarnings);
        foreach (var a in _enemies.Registry.Alive)
        {
            Number(a.Id);
            Point(a.Position);
            Point(a.Velocity);
            Number(a.Health.Current);
            foreach (char ch in a.Spec.Id.Value)
                Mix(ch);
        }
    }

    private void SkipDraws()
    {
        // Only lab-cap. Draw from the existing composer during W12 rest.
        // No simulated clears, grants, artificial attacks or timer ticks in W13–50.
        var flow = Read<object>("Arena");
        var plan = (ArenaWavePlan)flow.GetType().GetProperty("Plan", Internal).GetValue(flow);
        var composer = (ArenaComposer)flow.GetType().GetField("_composer", Internal).GetValue(flow);
        var score = (ArenaScore)flow.GetType().GetField("_score", Internal).GetValue(flow);
        Assert.AreEqual(13, plan.Wave);
        int bosses = State.ArenaTotals.Bosses;
        while (plan.Wave < 51)
        {
            if (plan.Objective == ArenaObjective.Boss)
                bosses++;
            if (plan.Objective == ArenaObjective.DoubleBoss)
                bosses += 2;
            Assert.True(composer.TryNext(plan));
        }
        var t = State.ArenaTotals;
        var boundary = new ArenaTotals(50, 50, 0, t.Kills, bosses, 0, t.Elapsed, t.Damage, t.ClearShards, t.BossShards);
        typeof(ArenaScore).GetField("_boundary", Internal).SetValue(score, boundary);
    }

    private void Describe(ArenaPlan p)
    {
        if (_sample == 0)
            return;
        Assert.AreEqual(_sample, p.Wave);
        var r = p.Random;
        Note("plan", p.Objective, p.Arrivals.Count, r.Spawn, r.Offers, r.Affixes, r.Drops, r.Misc,
            string.Join("|", p.Arrivals.Select(x => $"{x.Ordinal}:{x.Id}:{x.Elite}:{x.Group}:{x.Role}:{x.Sector}:{x.Delay:R}:{x.Price}:{x.Xp}")));
#if HISTORICAL
        if (p.BossCount == 0)
            Note("rules", "AR40", ArenaRules.Budget(p.Wave), ArenaRules.Hp(p.Wave, false),
                ArenaRules.Damage(p.Wave), 1, ArenaRules.Hp(p.Wave, true));
#else
        Assert.AreEqual("arena.regular-movement", p.Runtime.Value);
        Assert.Zero(p.Modifiers.Count);
        var balance = _catalog.Mode(ArenaSnapshot.Mode).Balance;
        Assert.AreEqual(8, balance.Modifiers.Count);
        Assert.False(balance.Modifiers.Any(m => m.Gate.Enabled));
        if (p.BossCount == 0)
        {
            var g = p.RegularGrowth.Value;
            Assert.AreEqual(ArenaPlan.RegularRules.Resolve(balance, p.Wave, false, p.Arrivals.Any(x => x.Elite)), g);
            Note("rules", p.Runtime, p.Budget, g.HpFactor, g.DamageFactor, g.MoveFactor,
                ArenaPlan.RegularRules.Resolve(balance, p.Wave, false, true).Hp(true), g.CombinedMoveCap);
        }
        else
            Note("boss", p.Runtime);
#endif
    }

    // Classify synchronous damage routes without changing owners or looking up targets.
    private static string Route()
    {
        return string.Join("/", new System.Diagnostics.StackTrace(false).GetFrames()
            .Select(f => f.GetMethod()).Where(m => m.DeclaringType?.Namespace?.StartsWith("Soulvail.Core") == true)
            .Select(m => m.DeclaringType.Name + "." + m.Name).Take(7));
    }

    private void Listen(int first)
    {
#if !HISTORICAL
        foreach (int wave in new[] { 1, 6, 11, 16, 21, 26, 31, 51, 56, int.MaxValue })
        {
            var g = ArenaPlan.RegularRules.Resolve(_catalog.Mode(ArenaSnapshot.Mode).Balance, wave, false, true);
            _trace.Append($"0\t{wave}\tsettings\t{g.HpFactor}\t{g.DamageFactor}\t{g.MoveFactor}\t{g.Hp(true)}\t{g.CombinedMoveCap}\n");
        }
#endif
        _first = first;
        _hub.Subscribe<ArenaWaveStarted>(x =>
        {
            _sample = x.Wave >= _first ? x.Wave : 0;
            _frame = _boss = _immuneFrames = _waitFrames = _oneLeft = 0;
            _liveTrace.Clear();
            _lowest = State.PlayerHpFraction;
            Note("start", x.Cost, State.PlayerHp, State.PlayerMaxHp, State.Level, State.SkillPoints,
                State.TakenNodeCount, State.PlayerPosition.X, State.PlayerPosition.Z,
                _run.ArenaElapsedSeconds, Resources(), string.Join("|", State.TakenNodeIds));
            if (x.Wave == 1)
                _frame++;
        });
        _hub.Subscribe<ArenaWarning>(x =>
        {
            if (x.Progress <= 0)
                Note("warning", x.Ordinal, x.Progress, x.Position.X, x.Position.Z);
        });
        _hub.Subscribe<ArenaPlacementStalled>(x => Note("stall", x.Ordinal, x.Seconds));
        _hub.Subscribe<EnemySpawned>(x =>
        {
            if (_sample == 0)
                return;
            Assert.True(_enemies.Registry.TryGet(x.Id, out var a));
            int ordinal = (int)typeof(EnemyAgent).GetProperty("ArenaOrdinal", Internal).GetValue(a);
            if (a.Spec.Behaviour == EnemyBehaviourKind.Boss)
                _boss = x.Id;
            _liveTrace.Add(x.Id, new Body { Position = x.Position, Hp = a.Health.Current });
            Note("release", x.Id, ordinal, x.SpecId, x.IsElite, a.IsSummon, a.OwnerId, a.Spec.Behaviour,
                a.Spec.MaxHp, a.Health.MaxHp.Value, a.Health.Current, a.Spec.ContactDamage, a.ContactDamage.Value,
                a.Spec.MoveSpeed, a.MoveSpeed.Value, x.Position.X, x.Position.Z, Vector3.Distance(x.Position, State.PlayerPosition));
        });
        _hub.Subscribe<EnemyTelegraph>(x => Note("tell", x.Id, x.Duration, x.Move));
        _hub.Subscribe<EnemyAimDropped>(x => Note("drop", x.Id));
        _hub.Subscribe<ProjectileFired>(x => Note("shot", x.SourceId, x.Id, x.SpecId, x.FlightTime, x.IsVolley, x.IsRicochet, x.IsCrit));
        _hub.Subscribe<ProjectileImpacted>(x => Note("impact", x.Id, x.Hit));
        _hub.Subscribe<EnemyExploded>(x => Note("blast", x.Id, x.HitPlayer));
        _hub.Subscribe<EnemyReflected>(x => Note("reflect", x.Id));
        _hub.Subscribe<DuneclawArmed>(x => Note("arm", x.BossId, x.Move, x.Seconds));
        _hub.Subscribe<DuneclawImpact>(x => Note("action", x.BossId, x.Move));
        _hub.Subscribe<FissureFired>(x => Note("action", _boss, "fissure"));
        _hub.Subscribe<LaneFired>(x => Note("action", _boss, "lash"));
        _hub.Subscribe<ShamanCast>(x => Note("cast", x.ShamanId, x.Seconds));
        _hub.Subscribe<ShamanPulsed>(x => Note("pulse", x.ShamanId, x.Touched));
        _hub.Subscribe<PriestMendStarted>(x => Note("mend", x.Id, x.AllyId, x.Seconds));
        _hub.Subscribe<PriestMendEnded>(x => Note("endMend", x.Id, x.AllyId, x.Reason));
        _hub.Subscribe<EnemyHealed>(x => Note("heal", x.EnemyId, x.Amount, x.HpFraction));
        _hub.Subscribe<EnemyStatusChanged>(x => Note("status", x.EnemyId, x.Status, x.Seconds, x.Stacks));
        _hub.Subscribe<EnemyDamaged>(x =>
        {
            if (_sample == 0)
                return;
            Assert.True(_enemies.Registry.TryGet(x.Id, out var a));
            Assert.False(a.Health.HasShield);
            ObserveHeal(a, x.Amount);
            Note("hit", x.Id, x.Amount, a.Health.Current, x.Killed, x.Blocked, Route());
        });
        _hub.Subscribe<EnemyDied>(x => Note("death", x.Id, Route()));
        _hub.Subscribe<EnemyDespawned>(x => Note("out", x.Id));
        _hub.Subscribe<PlayerDamaged>(x => Note("hurt", x.ToHp, x.ToShield, x.Blocked, x.HpFraction,
            State.PlayerPosition.X, State.PlayerPosition.Z, State.InFlightProjectiles, Route(),
            string.Join("|", _enemies.Registry.Alive.ToArray().Where(a => a.IsAlive)
                .Select(a => $"{a.Id}:{Vector3.Distance(a.Position, State.PlayerPosition):F2}"))));
        _hub.Subscribe<AxeHit>(x => Note("axe", x.EnemyId, x.Id, x.Pass, x.Amount));
        _hub.Subscribe<SkillCast>(x => Note("skill", x.SkillId, x.WasAuto));
        _hub.Subscribe<ArenaStrikeCue>(x =>
        {
            if (x.Progress == 0)
                Note("strip", x.Phase);
        });
    }

    // Mend reports can be batched. Track actual gains between loss events.
    private void ObserveHeal(EnemyAgent a, float loss)
    {
        var b = _liveTrace[a.Id];
        float delta = a.Health.Current + loss - b.Hp;
        Assert.GreaterOrEqual(delta, -.001f);
        if (delta > .001f)
            Note("gain", a.Id, delta);
        b.Hp = a.Health.Current;
    }

    private void BeforeFrame()
    {
        _frame++;
        if (_combat.Health.IsInvulnerable)
            _immuneFrames++;
        if (_enemies.LivingCount() == 0 && _liveTrace.Count > 0)
            _waitFrames++;
        _oneLeft = _enemies.LivingCount() == 1 ? _oneLeft + 1 : 0;
    }

    private void AfterFrame()
    {
        _lowest = Math.Min(_lowest, State.PlayerHpFraction);
        foreach (var a in _enemies.Registry.Alive)
        {
            if (!_liveTrace.TryGetValue(a.Id, out var b))
                continue;
            var phase = a.Behaviour switch
            {
                ChaserBehaviour c => c.State.ToString(),
                LungerBehaviour l => l.State.ToString(),
                BulwarkBehaviour g => g.State.ToString(),
                StalkerBehaviour s => s.State.ToString(),
                SpitterBehaviour p => p.State.ToString(),
                ShamanBehaviour h => h.State.ToString(),
                _ => "-"
            };
            if (phase != b.Last)
            {
                Note("phase", a.Id, phase);
                b.Last = phase;
            }
            if (!a.IsAlive)
                continue;
            ObserveHeal(a, 0);
            b.Distance += Vector3.Distance(a.Position, b.Position);
            b.Position = a.Position;
            b.MinSpeed = Math.Min(b.MinSpeed, a.MoveSpeed.Value);
            b.MaxSpeed = Math.Max(b.MaxSpeed, a.MoveSpeed.Value);
            b.Steps++;
            if (a.CrowdControl.Has(_enemies.Statuses.Hasted))
                b.Haste++;
            if (a.CrowdControl.SlowFraction > 0)
                b.Slow++;
            if (a.CrowdControl.IsStunned || a.CrowdControl.IsRooted)
                b.Held++;
            if (a.Behaviour is BulwarkBehaviour && !a.IsVulnerable)
                b.Guard++;
            if (_combat.Targeter.CurrentTargetId == a.Id)
                b.Focus++;
            if (_enemies.LivingCount() == 1)
                b.Alone++;
            if (b.Close == 0 && Vector3.Distance(a.Position, State.PlayerPosition) <= 3)
                b.Close = _frame;
        }
    }

    private void FinishSample(bool clear, int w)
    {
        if (w != _sample)
            return;
        var r = _random.Capture();
        Note("finish", clear, State.PlayerHp, State.PlayerMaxHp, _lowest, _immuneFrames, _waitFrames, _oneLeft,
            State.ArenaTotals.Damage, r.Spawn, r.Offers, r.Affixes, r.Drops, r.Misc, _run.IsRunning);
        foreach (var pair in _liveTrace)
        {
            var b = pair.Value;
            Note("motion", pair.Key, b.Steps, b.Distance, b.MinSpeed, b.MaxSpeed, b.Haste,
                b.Slow, b.Held, b.Guard, b.Focus, b.Alone, b.Close);
        }
    }
}
