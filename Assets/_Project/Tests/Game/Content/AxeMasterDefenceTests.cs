using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using static Soulvail.Tests.Game.Content.AxeMasterCombatTests;

namespace Soulvail.Tests.Game.Content;

[TestFixture]
[Category("AxeMasterCombat")]
public sealed class AxeMasterDefenceTests
{
    [Test]
    public void Whirl_UsesDamageTaken_MarksValidHitsAndMovesOnlyLightSurvivors()
    {
        using var run = new CombatRun(new[]
        {
            (CombatRun.Target(), Vector3.UnitZ),
            (CombatRun.Target("heavy", light: false), -Vector3.UnitZ),
            (CombatRun.Target("elite", light: false, elite: true), Vector3.UnitX),
            (CombatRun.Target("immune"), -Vector3.UnitX),
        });
        EnemySystem enemies = Enemies(run);
        Agent(run, 1).DamageTaken.Add(new Modifier(ModifierKind.PercentMult, -0.5f, this));
        Agent(run, 3).Health.SetExternalInvulnerable(true);
        run.Move(Vector3.Zero);
        run.Learn("whirling-axes");
        run.Session.SetAutoCast(ActiveId("whirling-axes"), false);
        run.Step();
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(0.5f);
        Assert.That(enemies.Remaining(run.Id(0), enemies.Statuses.Marked.Id),
            Is.EqualTo(4f).Within(CombatRun.StepSeconds + Tolerance));
        Assert.That(enemies.IsMarked(run.Id(3)), Is.False);
        run.Advance(0.25f);
        Assert.That(enemies.Remaining(run.Id(0), enemies.Statuses.Marked.Id), Is.LessThan(3.8f));
        run.Advance(0.25f);
        Assert.That(enemies.Remaining(run.Id(0), enemies.Statuses.Marked.Id),
            Is.EqualTo(4f).Within(CombatRun.StepSeconds + Tolerance));
        run.Advance(0.5f);

        AssertDamage(run, run.Id(0), 3, 4.8f);
        AssertDamage(run, run.Id(1), 3, 2.4f);
        AssertDamage(run, run.Id(2), 3, 4.8f);
        AssertDamage(run, run.Id(3), 3, 0f, blocked: true);
        Assert.That(run.Intents.Knockbacks.Select(push => push.Id), Is.EqualTo(Enumerable.Repeat(run.Id(0), 3)));
        Assert.That(run.Intents.Knockbacks.Select(push => push.Distance), Is.All.EqualTo(1.5f).Within(Tolerance));
    }

    [Test]
    public void Hurl_HonoursAuthoredFrontalGuardAndBossPhaseProtection()
    {
        using var run = new CombatRun(5f * Vector3.UnitZ);
        EnemySystem enemies = Enemies(run);
        EnemyAgent guard = enemies.Spawn(new ContentId("enemy.mossguard"), 4f * Vector3.UnitZ);
        EnemyAgent boss = enemies.SpawnBoss(new ContentId("boss.warden"), 5f * Vector3.UnitZ);
        run.AddSense(guard.Id, 4f * Vector3.UnitZ);
        run.AddSense(boss.Id, 5f * Vector3.UnitZ);
        boss.Health.ApplyDamage(boss.Health.MaxHp.Value * 0.4f, run.State.Time);

        run.Move(Vector3.Zero);
        run.Learn("hurl");
        run.Session.SetAutoCast(ActiveId("hurl"), false);
        run.World.TraceCover = (_, to) => to.Z >= 4f ? new Vector3(0, 0, 4f) : null;
        run.Step();
        Assert.That(run.Events.Of<BossPhaseChanged>().Any(evt => evt.EnemyId == boss.Id && evt.Phase == 1), Is.True);
        Assert.That(boss.Health.IsInvulnerable, Is.True);
        Assert.That(guard.Health.IsInvulnerable, Is.True);

        EnemySpawned[] summons = run.Events.Of<EnemySpawned>().Where(evt => evt.SpecId.Value == "enemy.husk").ToArray();
        Assert.That(summons, Has.Length.EqualTo(3));
        Assert.That(enemies.Registry.TryGet(summons[0].Id, out EnemyAgent add), Is.True);
        add.Health.ApplyDamage(add.Health.Current - 2f, run.State.Time);
        run.AddSense(add.Id, 4f * Vector3.UnitZ);
        float xp = run.State.Xp;
        run.Session.CastSkillNow(ActiveId("hurl"));
        run.StepUntil(() => run.Events.Of<HurlHit>().Any(hit => hit.EnemyId == boss.Id), 1f);
        AssertDamage(run, guard.Id, 1, 0f, blocked: true);
        AssertDamage(run, boss.Id, 1, 0f, blocked: true);
        Assert.That(run.Events.Of<EnemyDied>().Count(evt => evt.Id == add.Id), Is.EqualTo(1));
        Assert.That(run.State.Xp, Is.EqualTo(xp).Within(Tolerance));
        Assert.That(enemies.IsMarked(boss.Id), Is.False);
        Assert.That(enemies.IsMarked(guard.Id), Is.False);
        run.StepUntil(() => run.Events.Of<HurlHit>().Any(hit => hit.EnemyId == boss.Id && hit.Amount > 0f), 1.5f);
        Assert.That(enemies.IsMarked(boss.Id), Is.True);
        Assert.That(run.Intents.Knockbacks, Is.Empty);
    }

    [Test]
    public void HurlDensityTie_PrefersAnActiveWardingPriestOverTheCloserEnemy()
    {
        using var run = new CombatRun(3f * Vector3.UnitX);
        EnemySystem enemies = Enemies(run);
        EnemyAgent boss = enemies.SpawnBoss(new ContentId("boss.hierophant"), 20f * Vector3.UnitZ);
        run.AddSense(boss.Id, boss.Position);
        run.Move(Vector3.Zero);
        run.Learn("hurl");
        run.Session.SetAutoCast(ActiveId("hurl"), false);
        run.StepUntil(() => run.Events.Count<HierophantWard>() > 0, 30f);
        EnemySpawned priest = run.Events.Of<EnemySpawned>().Single(evt => evt.SpecId.Value == "enemy.jackal-priest");
        run.AddSense(priest.Id, 6f * Vector3.UnitZ);
        run.Step();
        run.Session.CastSkillNow(ActiveId("hurl"));
        Assert.That(run.Casts.Single().Event.WasAuto, Is.False);
        Assert.That(run.State.HurlFlight.TurnPoint, Is.EqualTo(10f * Vector3.UnitZ));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Hound_FollowsTheMarkAndBitesForTheSameDamageDuringStorm(bool storm)
    {
        using var run = new CombatRun(new Vector3(0, 0, 4), new Vector3(1, 0, 4));
        run.Learn("battle-rhythm");
        if (storm)
        {
            run.Learn("axe-storm", 3);
            run.Session.CastSkillNow(ActiveId("axe-storm"));
        }

        // First axe grazes only the throw target. The Hound then sees both enemies
        // inside bite reach, with the unmarked enemy closer.
        run.At(1, new Vector3(2f, 0, 4));
        run.StepUntil(() => run.Events.Of<AxeHit>().Any(hit => hit.EnemyId == run.Id(0)), 1f);
        run.At(1, new Vector3(1f, 0, 4));
        run.World.Pets[0].Position = run.World.Enemies[1].Position;
        run.Step();
        PetBit bite = run.Events.Single<PetBit>();
        Assert.That(bite.PetId, Is.EqualTo(1));
        Assert.That(bite.EnemyId, Is.EqualTo(run.Id(0)));
        Assert.That(bite.Amount, Is.EqualTo(7f).Within(Tolerance));
        Assert.That(run.Events.Of<EnemyDamaged>()[^1].Amount, Is.EqualTo(7f).Within(Tolerance));
        Assert.That(run.State.AxeStorm.Active, Is.EqualTo(storm));
    }

    [TestCase(AxePass.Out)]
    [TestCase(AxePass.Hover)]
    public void OrdinaryPassKill_GrantsOneStackAndOneXpCredit(AxePass pass)
    {
        Vector3 position = pass == AxePass.Out ? 4f * Vector3.UnitZ : new Vector3(1.5f, 0, 9f);
        using var run = new CombatRun(new[]
        {
            (CombatRun.Target(), 4f * Vector3.UnitZ),
            (CombatRun.Target("fragile", hp: 4f), position),
        });
        run.Learn("battle-rhythm");
        if (pass == AxePass.Hover)
            run.Learn("long-arc", 2);

        float before = run.State.Xp;
        run.StepUntil(() => run.Events.Count<EnemyDied>() > 0, 2f);
        Assert.That(run.Events.Single<EnemyDied>().Id, Is.EqualTo(run.Id(1)));
        Assert.That(run.Events.Of<AxeHit>().Where(hit => hit.EnemyId == run.Id(1))
            .Select(hit => hit.Pass), Is.EqualTo(new[] { pass }));
        Assert.That(RhythmStacks(run), Is.EqualTo(1));
        Assert.That(run.State.Xp - before, Is.EqualTo(3f).Within(Tolerance));
    }

    [Test]
    public void OverlappingHurlAndWhirl_SettleEachDeathOnce_AndSummonsPayZeroXp()
    {
        using var run = new CombatRun(new[]
        {
            (CombatRun.Target("fragile", hp: 4f), Vector3.UnitZ),
            (CombatRun.Target("fragile", hp: 4f), -Vector3.UnitZ),
        });
        EnemyAgent summon = Enemies(run).SpawnSummon(Agent(run, 0).Spec.Id, Vector3.UnitX);
        run.AddSense(summon.Id, Vector3.UnitX);
        run.Move(Vector3.Zero);
        run.Learn("battle-rhythm");
        run.Learn("hurl");
        run.Learn("whirling-axes", 2);
        run.Session.SetAutoCast(ActiveId("hurl"), false);
        run.Session.SetAutoCast(ActiveId("whirling-axes"), false);
        run.World.TraceCover = (from, _) => from;
        run.Step();
        float before = run.State.Xp;
        int points = run.State.SkillPoints;
        run.Session.CastSkillNow(ActiveId("hurl"));
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(0.375f);

        Assert.That(run.Pulses, Has.Count.EqualTo(1));
        Assert.That(run.Events.Of<HurlHit>().Select(hit => hit.EnemyId),
            Is.EquivalentTo(new[] { run.Id(0), run.Id(1), summon.Id }));
        Assert.That(run.Events.Of<EnemyDied>().Select(evt => evt.Id),
            Is.EquivalentTo(new[] { run.Id(0), run.Id(1), summon.Id }));
        Assert.That(run.Events.Of<EnemyDamaged>().Count(hit => hit.Killed), Is.EqualTo(3));
        Assert.That(RhythmStacks(run), Is.EqualTo(3));
        Assert.That(run.State.Xp - before, Is.EqualTo(6f).Within(Tolerance));
        Assert.That(run.State.SkillPoints, Is.EqualTo(points));
        run.Advance(1.125f);
        Assert.That(run.Events.Count<EnemyDied>(), Is.EqualTo(3));
        Assert.That(run.State.Xp - before, Is.EqualTo(6f).Within(Tolerance));
    }

    [Test]
    public void WhirlKills_RefreshCappedRhythm_WhileHoundKillsDoNot()
    {
        using var run = new CombatRun(new[]
        {
            (CombatRun.Target("fragile", hp: 4f), Vector3.UnitZ),
            (CombatRun.Target("fragile", hp: 4f), -Vector3.UnitZ),
            (CombatRun.Target("fragile", hp: 4f), -Vector3.UnitX),
            (CombatRun.Target("fragile", hp: 4f), 8f * Vector3.UnitX),
            (CombatRun.Target("fragile", hp: 4f), 8f * Vector3.UnitZ),
        });
        run.Move(Vector3.Zero);
        run.Learn("battle-rhythm");
        run.Learn("whirling-axes");
        run.Step();
        run.Advance(0.5f);
        Assert.That(RhythmStacks(run), Is.EqualTo(3));
        run.At(3, Vector3.UnitX);
        run.Advance(0.5f);
        Assert.That(run.Events.Of<EnemyDied>()[^1].Id, Is.EqualTo(run.Id(3)));
        Assert.That(RhythmStacks(run), Is.EqualTo(3));
        Assert.That(run.State.StatusAt(0).Remaining, Is.EqualTo(3f).Within(Tolerance));
        run.World.Pets[0].Position = run.World.Enemies[4].Position;
        run.Advance(0.25f);
        Assert.That(run.Events.Single<PetBit>().EnemyId, Is.EqualTo(run.Id(4)));
        Assert.That(run.Events.Of<EnemyDied>()[^1].Id, Is.EqualTo(run.Id(4)));
        Assert.That(RhythmStacks(run), Is.EqualTo(3));
        Assert.That(run.State.StatusAt(0).Remaining, Is.EqualTo(2.75f).Within(Tolerance));
        run.Advance(2.75f);
        Assert.That(RhythmStacks(run), Is.Zero);
    }

    [Test]
    public void RemovedLaunchTargetDoesNotRetargetHurl_AndEndClearsEveryActiveAttack()
    {
        using var run = new CombatRun(4f * Vector3.UnitZ, 4f * Vector3.UnitX);
        run.Move(Vector3.Zero);
        run.Learn("hurl");
        run.Learn("whirling-axes");
        run.Learn("axe-storm");
        run.Session.SetAutoCast(ActiveId("axe-storm"), false);
        run.Step();
        run.Session.CastSkillNow(ActiveId("hurl"));
        Assert.That(run.State.HurlFlight.TurnPoint, Is.EqualTo(10f * Vector3.UnitZ));
        Assert.That(Enemies(run).Despawn(run.Id(0)), Is.True);
        run.World.Enemies[0] = run.World.Enemies[1];
        run.World.EnemyCount = 1;
        run.Session.CastSkillNow(ActiveId("axe-storm"));
        run.Session.CastSkillNow(ActiveId("whirling-axes"));
        run.Advance(0.375f);
        Assert.That(run.State.HurlFlight.TurnPoint, Is.EqualTo(10f * Vector3.UnitZ));
        Assert.That(run.State.WhirlingAxes.IsActive && run.State.AxeStorm.Active, Is.True);
        Assert.That(run.Events.Of<HurlHit>(), Is.Empty);

        run.Session.End();
        Assert.That(run.State.HurlFlight.Phase, Is.EqualTo(HurlPhase.Idle));
        Assert.That(run.State.WhirlingAxes.IsActive || run.State.AxeStorm.Active, Is.False);
        Assert.That(run.State.InFlightAxes.Length, Is.Zero);
        Assert.That(run.State.AxesInHand, Is.EqualTo(2));
        Assert.That(run.State.StatusCount, Is.Zero);
        Assert.That(run.Events.Count<RunEnded>(), Is.EqualTo(1));
    }

    internal static int RhythmStacks(CombatRun run)
    {
        for (int i = 0; i < run.State.StatusCount; i++)
        {
            if (run.State.StatusAt(i).Id.Value == BattleRhythm.StatusKey)
                return run.State.StatusAt(i).Stacks;
        }

        return 0;
    }

    private static void AssertDamage(CombatRun run, int id, int count, float amount, bool blocked = false)
    {
        EnemyDamaged[] hits = run.Events.Of<EnemyDamaged>().Where(hit => hit.Id == id).ToArray();
        Assert.That(hits, Has.Length.EqualTo(count), run.Context);
        Assert.That(hits.Select(hit => hit.Blocked), Is.All.EqualTo(blocked), run.Context);
        Assert.That(hits.Select(hit => hit.Amount), Is.All.EqualTo(amount).Within(Tolerance), run.Context);
    }

    // These are fixture setup and observations of defenses that have no view-facing command.
    // Every attack and reward in the assertions goes through RunSession.
    internal static EnemySystem Enemies(CombatRun run) =>
        (EnemySystem)typeof(RunState).GetProperty("Enemies", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(run.State);

    private static EnemyAgent Agent(CombatRun run, int index)
    {
        Assert.That(Enemies(run).Registry.TryGet(run.Id(index), out EnemyAgent agent), Is.True);
        return agent;
    }
}
