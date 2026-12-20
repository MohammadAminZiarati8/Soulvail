using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using static Soulvail.Tests.Core.Combat.CrescentDanceTests;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class CrosswindTests
{
    private static readonly ContentId Id = new("skill.dervish.crosswind");
    private const float Window = 0.375f;
    private static Vector3 At(float z, float x = 0f) => new(x, 0f, z);

    internal static T Service<T>(RunSession run, string name) =>
        (T)typeof(RunState).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run.State);

    // D06 supplies the future tree's effects directly to the real run-owned runner and registry.
    internal static void Learn(RunSession run, int rank = 1, bool auto = false, int threshold = 3, float cooldown = 8f)
    {
        var trigger = new TriggerSpec(new[] { TriggerClause.GroupOrBoss(threshold) });
        Service<SkillRunner>(run, "Skills").Add(new SkillSpec(Id, new LocKey("skill.name"), new LocKey("skill.desc"),
            SkillKind.Active, Array.Empty<IEffect>(), new ActiveSpec(cooldown, trigger, new IEffect[] { new Crosswind() })));
        run.SetAutoCast(Id, auto);
        if (rank >= 2)
            Service<EffectRegistry>(run, "Effects").Apply(new CrosswindUpgrade(0.5f, 0.5f, false), new object());
        if (rank >= 3)
            ThirdRank(run);
    }

    private static void ThirdRank(RunSession run)
    {
        var effects = Service<EffectRegistry>(run, "Effects");
        var source = new object();
        effects.Apply(new CrosswindUpgrade(0f, 0f, true), source);
        effects.Apply(new ModifySkillCooldown(Id, ModifierKind.Flat, -2f), source);
    }

    private static CrescentWave[] Blades(RecordingEvents log) =>
        log.Of<CrescentReleased>().Select(e => e.Wave).Where(w => IsSkill(w.Source)).ToArray();

    private static bool IsSkill(CrescentSource source) =>
        source is CrescentSource.Crosswind or CrescentSource.CrosswindCentre;

    [TestCase(1, 2, 15f, 0.75f, 8f)]
    [TestCase(2, 2, 20f, 1.25f, 8f)]
    [TestCase(3, 3, 20f, 1.25f, 6f)]
    public void Ranks_CrossAtLivePointAndPierceWithoutAnExtraHit(int rank, int count,
        float damage, float width, float cooldown)
    {
        var (run, world, log) = Start(new[] { At(4) });
        Learn(run, rank);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Assert.That(log.Single<SkillCast>().Cooldown, Is.EqualTo(cooldown));
        Assert.That(log.Single<CrosswindStarted>().Target, Is.EqualTo(At(4)));
        world.PlayerPosition = At(1, 2);
        world.Enemies[0].Position = At(5, 2);
        Tick(run, world, Window);
        Vector3 target = world.Enemies[0].Position;
        Assert.That(log.Single<CrosswindEnded>().Target, Is.EqualTo(target));
        CrescentWave[] waves = Blades(log);
        Assert.That(waves.Length, Is.EqualTo(count));
        Assert.That(waves[0].Origin.X, Is.GreaterThan(2f));
        Assert.That(waves[1].Origin.X, Is.LessThan(2f));
        Assert.That(waves[0].Direction.X, Is.EqualTo(-waves[1].Direction.X).And.Negative);
        foreach (var wave in waves)
        {
            float distance = Vector3.Distance(wave.Origin, target);
            Assert.That(Vector3.Distance(wave.Origin + wave.Direction * distance, target), Is.LessThan(1e-5f));
            Assert.That(wave.Range, Is.GreaterThan(distance));
            Assert.That((wave.Damage, wave.HalfWidth), Is.EqualTo((damage, width)));
        }
        if (rank == 3)
        {
            Assert.That(waves[2].Source, Is.EqualTo(CrescentSource.CrosswindCentre));
            Assert.That(waves[2].Direction, Is.EqualTo(Vector3.UnitZ));
        }
        Assert.That(run.State.InFlightCrescents.ToArray().All(w => w.Travelled == 0f), Is.True);
        Tick(run, world, 0.375f);
        Assert.That(log.Count<CrescentHit>(), Is.EqualTo(count));
        Assert.That(log.Of<CrescentHit>().Sum(h => h.Damage.Applied), Is.EqualTo(count * damage));
        Assert.That(log.Count<EnemyDamaged>(), Is.EqualTo(count));
        Assert.That(run.State.FlowPoints, Is.Zero);
        Assert.That(run.State.InFlightCrescents.ToArray().Count(w => IsSkill(w.Source) && w.Travelled > 5f), Is.EqualTo(count));
    }

    [TestCase(0f)]
    [TestCase(0.00001f)]
    [TestCase(12f)]
    public void ContactAndRangeEdges_AllThreeDirectionsAreFiniteAndHit(float distance)
    {
        var (run, world, log) = Start(new[] { At(distance) });
        Learn(run, 3);
        Tick(run, world, 0.125f);
        run.CastSkillNow(Id);
        Tick(run, world, Window);
        foreach (var wave in Blades(log))
            Assert.That(wave.Direction.Length(), Is.EqualTo(1f).Within(1e-5f));
        Tick(run, world, 1f);
        Assert.That(log.Of<CrescentHit>().Count(h => IsSkill(h.Source)), Is.EqualTo(3));
    }

    [Test]
    public void OneBlockedEdge_TheOtherPiercesPastTheCrossingAndStopsIndependently()
    {
        var (run, world, log) = Start(new[] { At(4), At(6) });
        Learn(run);
        world.TraceWaveCover = (from, _, _) => from.X > 0f ? 1f : null;
        Tick(run, world, 0.125f);
        run.CastSkillNow(Id);
        Tick(run, world, Window);
        Tick(run, world, 1f);
        var ends = log.Of<CrescentEnded>().Where(e => IsSkill(e.Wave.Source)).ToArray();
        Assert.That(ends.Length, Is.EqualTo(2));
        Assert.That((ends[0].Reason, ends[0].Wave.Hits), Is.EqualTo((CrescentEnd.Cover, 0)));
        Assert.That((ends[1].Reason, ends[1].Wave.Hits), Is.EqualTo((CrescentEnd.Range, 2)));
        Assert.That(log.Of<CrescentHit>().Select(h => h.EnemyId), Is.EqualTo(new[] { 1, 2 }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ManualBeforeCombatAndAutoAfterCombat_SuspendDrawAndRecoveryExactlyOnce(bool auto)
    {
        var (run, world, log) = Start(new[] { At(4), At(5), At(6) });
        Learn(run, auto: auto);
        Tick(run, world, 0.125f);
        if (!auto)
            run.CastSkill(0);
        run.CastSkillNow(Id);
        Assert.That(log.Single<SkillCast>().WasAuto, Is.EqualTo(auto));
        Assert.That(log.Single<CrosswindStarted>().Duration, Is.EqualTo(Window));
        Tick(run, world, Window - 0.0625f);
        Assert.That(log.Count<CrescentReleased>(), Is.Zero);
        Tick(run, world, 0.0625f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(2));
        Assert.That(run.State.InFlightCrescents[0].Travelled, Is.Zero);
        Tick(run, world, 0.0625f);
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(2));
        Tick(run, world, 0.0625f);
        Assert.That(log.Of<CrescentReleased>()[2].Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
        Tick(run, world, 0.3125f);
        Assert.That(log.Count<CrescentStarted>(), Is.EqualTo(1));
        Tick(run, world, 0.0625f);
        Assert.That(log.Of<CrescentStarted>()[1].Stroke, Is.EqualTo(CrescentStroke.Left));
        Assert.That(log.Count<CrescentReleased>(), Is.EqualTo(3));
    }

    [Test]
    public void LastTranceDraw_ChargeSurvivesCastAndLateFrameReleasesOnlyOneTwin()
    {
        var (run, world, log) = Start(new[] { At(2) }, hero: Character(flowThreshold: 1, tranceShots: 1));
        Learn(run, 3);
        for (int i = 0; i < 5; i++)
            Tick(run, world, 0.125f);
        Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(CrescentStroke.Twin));
        run.CastSkill(0);
        Tick(run, world, Window);
        Assert.That(run.State.TranceRemaining, Is.EqualTo(1));
        Assert.That(log.Count<TranceEnded>(), Is.Zero);
        Tick(run, world, 0.5f);
        Assert.That(log.Count<TranceEnded>(), Is.EqualTo(1));
        Assert.That(log.Of<CrescentReleased>().Count(e => e.Wave.Source == CrescentSource.Trance), Is.EqualTo(1));
        Assert.That(log.Of<CrescentStarted>()[^1].Stroke, Is.EqualTo(CrescentStroke.Right));
        Assert.That(run.State.TranceRemaining, Is.Zero);
        Assert.That(log.Count<FlowGained>(), Is.EqualTo(1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void GlideTurnsAndEarlierFlightsStayLiveDuringCast(bool glideFirst)
    {
        var glide = new MovementSkillSpec(MovementSkillKind.WindGlide, 6f, 0.5f, 2f, 0.15f,
            0f, 0f, 0f, openingProtection: 0.125f);
        var (run, world, log) = Start(new[] { At(2) }, skill: glide);
        Learn(run);
        Tick(run, world, 0.125f);
        if (glideFirst)
            run.MovementSkill();
        world.MoveInput = Vector2.UnitX;
        Tick(run, world, 0.125f);
        Assert.That(run.State.IsGliding, Is.EqualTo(glideFirst));
        run.CastSkill(0);
        if (!glideFirst)
            run.MovementSkill();
        Tick(run, world, 0.125f);
        Assert.That(log.Single<FlowGained>().ReleaseId, Is.EqualTo(1));
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(12f * Vector3.UnitX));
        world.MoveInput = -Vector2.UnitX;
        Tick(run, world, 0.125f);
        Assert.That(run.State.PlayerVelocity, Is.EqualTo(-12f * Vector3.UnitX));
        Tick(run, world, 0.125f);
        Assert.That(Blades(log).Length, Is.EqualTo(2));
        Tick(run, world, 0.125f);
        Assert.That(run.State.FlowPoints, Is.EqualTo(1));
    }

    [Test]
    public void LostTarget_FizzleDoesNotSpendThePendingBasicOrRetryLater()
    {
        var (run, world, log) = Start(new[] { At(4) });
        Learn(run);
        Tick(run, world, 0.125f);
        run.CastSkillNow(Id);
        world.Enemies[0].BehindCover = true;
        Tick(run, world, Window);
        Assert.That(log.Single<CrosswindEnded>().Released, Is.False);
        Assert.That(run.State.IsSkillReady(0), Is.False);
        world.Enemies[0].BehindCover = false;
        Tick(run, world, 0.125f);
        Assert.That(log.Single<CrescentReleased>().Wave.Stroke, Is.EqualTo(CrescentStroke.Right));
    }

    [Test]
    public void UpgradeDuringCooldown_KeepsOriginalDeadlineAndManualSlot_ThenShortensNextWait()
    {
        var (run, world, log) = Start(new[] { At(4) });
        Learn(run, 2);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Tick(run, world, Window);
        ThirdRank(run);
        Assert.That(run.State.OwnedActiveCount, Is.EqualTo(1));
        Assert.That(run.State.ManualSlotAt(0), Is.EqualTo(Id));
        Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(6f));
        Tick(run, world, 7.5f);
        run.CastSkill(0);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Assert.That(log.Of<SkillCast>().Select(c => c.Cooldown), Is.EqualTo(new[] { 8f, 6f }));
        Tick(run, world, Window);
        Assert.That(Blades(log).Length, Is.EqualTo(5));
    }

    [Test]
    public void ShortCooldown_ForegroundGuardDoesNotSpendAgainUntilRelease()
    {
        var (run, world, log) = Start(new[] { At(3) });
        Learn(run, cooldown: 0.125f);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        Assert.That(run.State.IsSkillReady(0), Is.True);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(1));
        Tick(run, world, 0.25f);
        run.CastSkill(0);
        Assert.That(log.Count<SkillCast>(), Is.EqualTo(2));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DeathOrQuitCancelsSilently(bool death)
    {
        var (run, world, log) = Start(new[] { At(4) });
        Learn(run);
        Tick(run, world, 0.125f);
        run.CastSkill(0);
        if (death)
            Service<PlayerCombat>(run, "Combat").ApplyDamage(1000f, run.State.Time);
        else
            run.End();
        Assert.That(log.Count<CrosswindEnded>(), Is.Zero);
        Assert.That(log.Count<CrescentReleased>(), Is.Zero);
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
    }

    [Test]
    public void EarlierBasicClearsStageDuringGesture_NoLateReleaseOrRefund()
    {
        var (run, world, log) = Start(Array.Empty<Vector3>(), stages: 2, hp: 4f);
        Learn(run);
        world.SpawnPoints = new[] { At(12) };
        for (int i = 0; i < 100 && log.Count<EnemySpawned>() == 0; i++)
            Tick(run, world, 0.125f);
        world.AddEnemy() = new EnemySense { Id = log.Single<EnemySpawned>().Id, Position = At(2), HasLineOfSight = true };
        for (int i = 0; i < 10 && log.Count<CrescentReleased>() == 0; i++)
            Tick(run, world, 0.125f);
        run.CastSkill(0);
        Assert.That(log.Count<CrosswindStarted>(), Is.EqualTo(1));
        Tick(run, world, 0.125f);
        Assert.That(log.Count<StageCleared>(), Is.EqualTo(1));
        world.EnemyCount = 0;
        Tick(run, world, Window);
        Assert.That(log.Count<CrosswindEnded>(), Is.Zero);
        Assert.That(run.State.IsSkillReady(0), Is.False);
        Assert.That(run.State.ManualSlotAt(0), Is.EqualTo(Id));
        Assert.That(run.State.InFlightCrescents.Length, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DoubleSpeed_OneCastAddsDamageEvenWithTheSkippedBasics(bool trance)
    {
        float Measure(bool cast)
        {
            var hero = Character(rate: 4f, flowThreshold: trance ? 1 : 100, tranceShots: 20);
            var (run, world, log) = Start(new[] { At(2) }, hero: hero);
            Learn(run);
            for (int i = 0; i < 20; i++)
                Tick(run, world, 1f / 64f);
            Assert.That(run.State.TranceRemaining > 0, Is.EqualTo(trance));
            log.Clear();
            if (cast)
                run.CastSkill(0);
            for (int i = 0; i < 128; i++)
                Tick(run, world, 1f / 64f);
            return log.Of<CrescentHit>().Sum(h => h.Damage.Applied);
        }

        float baseline = Measure(false);
        float withCast = Measure(true);
        TestContext.WriteLine($"4 strikes/s over 2 s, Trance {trance}, basics {baseline}, with R1 {withCast}");
        Assert.That(withCast, Is.GreaterThan(baseline));
    }

    [Test]
    public void RepeatedCastsAtTheWindowLimit_ReuseBuffersWithoutAllocating()
    {
        var intents = new RecordingIntents();
        var (run, world, _) = Start(new[] { At(3), At(4), At(5) }, rate: 20f, hp: 1000000f,
            silent: true, intents: intents);
        Learn(run, 3, cooldown: 0.25f);
        world.TraceWaveCover = (_, _, _) => null;
        void Step()
        {
            intents.Clear();
            Tick(run, world, 0.0625f);
            run.CastSkillNow(Id);
        }
        for (int i = 0; i < 100; i++)
            Step();
        Assert.That(run.State.InFlightCrescents.Length, Is.GreaterThanOrEqualTo(6));
        AllocationAssert.None(Step, 500);
    }
}
