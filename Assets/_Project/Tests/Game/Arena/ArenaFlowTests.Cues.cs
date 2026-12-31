using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;
using Soulvail.Game.Views;
using Soulvail.Tests.Core.Support;
using Soulvail.Tests.Game.Adapters;
using static Soulvail.Game.Views.ArenaCues;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test]
    public void CueOpening() => CompareCueOpening(false);

    [Test]
    public void ShieldCueOpening() => CompareCueOpening(true);

    private void CompareCueOpening(bool shield)
    {
        var original = _catalog;
        ArenaSnapshot opening;
        try
        {
            _catalog = ArenaDiskTests.ThreeModifiers(original);
            opening = Reach(26, ArenaObjective.Hunt, p => p.Modifiers.Count == 3 &&
                p.Modifiers[2].Ordinal <= 12 && p.Arrivals.Take(10).Any(a => a.Elite) &&
                p.Arrivals.Count(a => a.Role == ArenaRole.Marked) == 2);
            Stop();
        }
        finally
        {
            _catalog = original;
        }
        Assert.AreEqual(18, opening.Seed);
        CollectionAssert.AreEqual(new[] { 4, 8, 10 }, opening.Plan.Modifiers.Select(m => m.Ordinal));
        Assert.AreEqual(new ArenaPlan.Armored(.21f, .5f), opening.Plan.Modifiers[1].Effect);
        if (shield)
        {
            var input = ArenaBalance.Initial();
            input.Effects = input.Effects with { HasteMove = 12 };
            opening = ArenaDiskTests.WithSelection(opening, input,
                new ArenaPlan.Assignment(4, new ContentId("modifier.haste")),
                new ArenaPlan.Assignment(10, new ContentId("modifier.shielded")));
        }
        var traces = new List<object>();
        foreach (bool show in new[] { false, true })
        {
            StartWithClosedGates(opening);
            _combat.Weapon.FireRate.Base = 0;
            var cues = new ArenaCues(_run);
            using var spawn = _hub.Subscribe<EnemySpawned>(e =>
            {
                if (!show)
                    return;
                Assert.True(cues.Bind(e.Id));
                Assert.True(cues.Bind(e.Id));
                var b = State.ArenaBinding(e.Id);
                Assert.AreEqual(b?.Modifier != null, cues.Present(e.Id, new Style(Glyph.Bolt, true, 5, 2)));
                Assert.True(cues.SetRecipient(e.Id, true));
                if (b?.Modifier is { } m)
                    Assert.Contains(m, opening.Plan.Modifiers.ToArray());
            });
            using var gone = _hub.Subscribe<EnemyDespawned>(e => cues.Release(e.Id));
            using var retired = _hub.Subscribe<ArenaWorldRetired>(_ => cues.Clear());
            var trace = new List<object>();
            using var broken = _hub.Subscribe<Soulvail.Core.Ai.ArenaEnemyRuntime.ShieldBroken>(e => trace.Add((State.Time, e)));
            Observe<System.Action<Soulvail.Core.Ai.ArenaEnemyRuntime.Hit>>("AcceptedHit", h => trace.Add(h));
            using var warning = _hub.Subscribe<ArenaWarning>(e => trace.Add((State.Time, e)));
            using var shot = _hub.Subscribe<ProjectileFired>(e => trace.Add((State.Time, e)));
            using var impact = _hub.Subscribe<ProjectileImpacted>(e => trace.Add((State.Time, e)));
            using var attack = _hub.Subscribe<EnemyTelegraph>(e => trace.Add((State.Time, e.Id, e.Duration)));
            using var armor = _hub.Subscribe<Soulvail.Core.Ai.ArenaEnemyRuntime.ArmorHit>(e =>
            {
                trace.Add((State.Time, e));
                if (show)
                    cues.OnArmorHit(e);
            });
            Observe<System.Action<Soulvail.Core.Ai.EnemyDeath>>("Died", d => trace.Add((d.Id, d.Source, d.Binding)));
            Until(() => State.ArenaEnemyId(10) > 0);
            Assert.AreEqual(show ? _enemies.LivingCount() : 0, cues.Count);
            var target = Member(shield ? 10 : 8);
            var jackal = Member(4);
            CheckSpeed(jackal, 1.232f);
            CheckSpeed(target, 1.1f);
            _enemies.Haste(jackal.Id, .25f, .8f);
            _enemies.Haste(target.Id, .25f, .8f);
            _enemies.Slow(jackal.Id, .2f, 1);
            _enemies.Stun(jackal.Id, .25f);
            CheckSpeed(jackal, 1.04f);
            CheckSpeed(target, 1.3f);
            for (int n = 0; n < 32; n++)
            {
                if (n == 0)
                    _enemies.ApplyDamage(target.Id, 4, State.Time, _combat);
                if (n == 2)
                    _enemies.ApplyDamage(target.Id, target.Health.Current, State.Time, _combat);
                if (n == 28)
                    Pierce(target.Id);
                foreach (var actor in _enemies.Registry.Alive)
                    trace.Add((actor.Id, actor.Spec.Id, actor.Health.Current, actor.ContactDamage.Value,
                        actor.Position, actor.ArenaBinding, actor.MoveSpeed.Value, actor.CrowdControl.SlowFraction,
                        actor.CrowdControl.IsStunned, actor.CrowdControl.Remaining(_enemies.Statuses.Hasted)));
                if (show)
                    for (int i = 0; i < ArenaRules.BodyLimit; i++)
                        cues.Read(i, out _);
                _combat.Health.Heal(100);
                Step();
                foreach (var move in _intents.EnemyMoves)
                    trace.Add((move.Id, move.Velocity, move.FacingXZ, move.LandingPosition));
                trace.Add((State.Time, State.PlayerHp, State.ArenaTotals, _random.Capture()));
            }
            CheckSpeed(jackal, 1.232f);
            Pierce(State.ArenaHuntTarget(0));
            Pierce(State.ArenaHuntTarget(1));
            Step();
            Assert.Zero(cues.Count);
            trace.Add((State.ArenaTotals, State.ArenaPhase, State.ArenaObjective, State.PlayerHp,
                State.Xp, State.Level, State.SkillPoints, _random.Capture()));
            if (show)
                CollectionAssert.AreEqual(traces, trace);
            else
                traces = trace;
            Stop();
        }
    }

    [Test]
    public void CueRecipientsFitEveryLivingRentalAndNeverBecomeAssignments()
    {
        ModifiedOpening();
        var pool = new ArenaCues(_run);
        int first = Member(1).Id;
        Assert.True(pool.Bind(first));
        Assert.True(pool.Present(first, new Style(Glyph.Pennant, true, 5, 5)));
        Assert.True(pool.SetRecipient(first, true));
        for (int i = 1; i < ArenaRules.BodyLimit; i++)
        {
            var actor = _enemies.SpawnSummon(new ContentId("enemy.frog"), System.Numerics.Vector3.Zero);
            Assert.True(pool.Bind(actor.Id));
            Assert.True(pool.SetRecipient(actor.Id, true));
            Assert.False(pool.Present(actor.Id, new Style(Glyph.Bolt)));
        }
        Assert.AreEqual(ArenaRules.BodyLimit, pool.Count);
        for (int i = 0; i < ArenaRules.BodyLimit; i++)
        {
            Assert.True(pool.Read(i, out var frame));
            Assert.True(frame.Recipient);
            Assert.AreEqual(i == 0 ? 5 : 0, frame.Style.Stacks);
        }
        Pierce(first);
        Assert.False(pool.Read(0, out _));
        pool.Release(first);
        Assert.False(pool.SetRecipient(first, true));
        pool.Clear();
        Assert.Zero(pool.Count);
    }

    [Test]
    public void CueRepairRejectsOldEventsAndWarmsEveryChannel()
    {
        var opening = ModifiedOpening();
        _world.HostileClaims = opening.Plan.Cap - 1;
        var pool = new ArenaCues(_run);
        int id = Member(1).Id;
        var style = new Style(Glyph.Crest, true, 6, 1);
        Assert.True(pool.Bind(id));
        Assert.True(pool.Present(id, style, Pulse.Activate, 1));
        Step();
        pool.Present(id, style, Pulse.Activate, 1);
        Assert.True(pool.Read(0, out var active));
        Assert.Positive(active.Progress);
        _world.Dt = 0;
        Step();
        Assert.True(pool.Read(0, out var held));
        Assert.AreEqual(active, held);
        _world.Dt = .25f;
        Step();
        Assert.True(pool.Read(0, out var expired));
        Assert.AreEqual(Pulse.None, expired.Pulse);
        int sequence = 1, repaired = 0;
        AllocationAssert.None(() =>
        {
            pool.Present(id, style, Pulse.Break, ++sequence);
            pool.Read(0, out _);
            pool.Release(id);
            pool.Bind(id);
        });
        void Repair()
        {
            pool.SetRecipient(id, true);
            pool.Present(id, style, Pulse.Break, ++sequence);
            for (int j = 5; j >= 0; j--)
            {
                pool.Present(id, style with { Stacks = j }, Pulse.Break, sequence);
                pool.Read(0, out _);
            }
            Step(id);
            pool.Release(id);
            for (int i = 0; i < 10 && State.ArenaEnemyId(1) == 0; i++)
                Step();
            int next = State.ArenaEnemyId(1);
            pool.Bind(next);
            pool.Present(next, style, Pulse.Break, sequence);
            if (next > id && !pool.Present(id, style) && !pool.SetRecipient(id, true) &&
                pool.Read(0, out var frame) && frame.Pulse == Pulse.None && !frame.Recipient)
                repaired++;
            id = next;
            Step();
        }
        for (int warm = 0; warm < 8; warm++)
            Repair();
        repaired = 0;
        AllocationAssert.None(Repair, 104);
        Assert.AreEqual(105, repaired);
        AllocationAssert.None(() =>
        {
            pool.Clear();
            pool.Clear();
            pool.Bind(id);
            pool.Present(id, style, Pulse.Break, 1);
            pool.Read(0, out _);
            pool.Release(id);
        });
        Assert.Zero(pool.Count);
    }
}
