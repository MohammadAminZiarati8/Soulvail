using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Game.Authoring;
using VContainer;

namespace Soulvail.Tests.Game.Content;

[TestFixture]
public sealed class AxeMasterBalanceTests
{
    private const int Seed = 12;
    private const float Step = 0.02f;
    private static readonly ContentId Hero = new("character.beastmaster");
    private static readonly ContentId Jungle = new("mode.jungle");
    private IObjectResolver _boot;
    private ContentCatalog _catalog;

    [OneTimeSetUp]
    public void Load()
    {
        _boot = PackleaderPathTests.Boot();
        _catalog = _boot.Resolve<ContentCatalog>();
    }

    [OneTimeTearDown]
    public void Unload() => _boot.Dispose();

    public enum Build
    {
        Ordinary, Edge, Swift, Arc1, Arc2, Arc3, Arc4, Splitter, Rhythm, Storm, Hurl, BaseTree, AxeMaster, Packleader
    }

    private static void Buy(ContentCatalog catalog, RunSession run, Build build)
    {
        Assert.That(run.State.Level, Is.EqualTo(30));
        Assert.That(run.SkillPoints, Is.EqualTo(29));
        if (build == Build.Ordinary)
            return;

        bool full = build is Build.BaseTree or Build.AxeMaster or Build.Packleader;
        if (full)
        {
            Assert.That(catalog.TryGetTreeFor(Hero, out SkillTreeSpec tree), Is.True);
            foreach (var branch in tree.Branches)
                Learn(branch, branch.TierCount);
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(9));
        }
        else
        {
            run.TakeNode(new ContentId("skill.beastmaster.heavy-edge"));
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(1));
            if (build == Build.Edge)
                return;
            run.TakeNode(new ContentId("skill.beastmaster.swift-hands"));
            Assert.That(run.State.TakenNodeCount, Is.EqualTo(2));
        }

        if (build is Build.Swift or Build.BaseTree)
            return;

        var path = catalog.Path(new ContentId(build == Build.Packleader ? "path.packleader" : "path.axe-master"));
        run.ChoosePath(path.Id);
        foreach (var skill in path.Skills)
        {
            var ranks = skill.Ranks;
            int count = ranks.Tier(1)[0].Value switch
            {
                "skill.axe-master.long-arc" => build switch
                {
                    Build.Arc1 => 1,
                    Build.Arc2 => 2,
                    Build.Arc3 => 3,
                    _ => 4
                },
                "skill.axe-master.splitter" when build == Build.Splitter => 3,
                "skill.axe-master.battle-rhythm" when build == Build.Rhythm => 3,
                "skill.axe-master.axe-storm" when build == Build.Storm => 3,
                "skill.axe-master.hurl" when build == Build.Hurl => 4,
                _ => 0
            };
            Learn(ranks, full ? ranks.TierCount : count);
        }

        if (full)
            Assert.That(run.SkillPoints, Is.Zero);

        void Learn(SkillBranchSpec branch, int count)
        {
            for (int i = 1; i <= count; i++)
            {
                ContentId id = branch.Tier(i).Single();
                run.TakeNode(id);
                Assert.That(run.State.TakenNodeIds, Does.Contain(id));
            }
        }
    }

    // Test Start supplies the real growth and points. Only spatial facts are scripted.
    // Keep range targets on their marks except for knockbacks. In live fights
    // integrate boss and summon intents too. Pets always follow Core's intents.
    private sealed class Arena : IDisposable
    {
        private readonly RecordingIntents _intents = new();
        private readonly RunSession _run;
        private readonly int _lead;
        private readonly Build _build;
        private readonly bool _liveFight;
        private readonly HashSet<int> _airborne = new();
        private readonly HashSet<int> _dead = new();
        private readonly float _start;
        private float _lastAuto = float.NegativeInfinity;
        private int _cursor;

        public readonly WorldSnapshot World = new(64);
        public readonly RecordingEvents Events = new();
        public readonly List<float> Launches = new();
        public readonly List<float> Turns = new();
        public readonly List<float> HoverEnds = new();
        public RunState State => _run.State;
        public float Elapsed => State.Time - _start;
        public double Total { get; private set; }
        public double Lead { get; private set; }
        public double Pack { get; private set; }
        public double Boar { get; private set; }
        public double Hawk { get; private set; }
        public double Whirl { get; private set; }
        public int Knockbacks { get; private set; }
        public int PeakStacks { get; private set; }
        public int AxeKills { get; private set; }
        public int Kills => _dead.Count;
        public double Pair => Events.Of<AxeHit>().Sum(h => (double)h.Amount);
        public double Hurl => Events.Of<HurlHit>().Sum(h => (double)h.Amount);
        public double Animals => Lead + Pack + Boar + Hawk;

        public Arena(ContentCatalog catalog, Build build, int stage, Vector3[] positions, string enemy = null,
            bool liveFight = false)
        {
            _build = build;
            _liveFight = liveFight;
            var random = new SeededRandom(Seed);
            var restore = new TestStart(catalog).At(Jungle, Hero, Seed, random.Capture(), stage);
            _run = new RunSession(catalog, random, Events, _intents,
                new RunRecorder(random, new FixedClock(DateTimeOffset.UnixEpoch), Events), 64, 28, 64);

            // One director spawn point for a boss. In wave trials the initial plan supplies
            // the entire sample and no further spawn points are available to the director.
            Vector3 staging = 12f * Vector3.UnitZ;
            var plan = enemy == null ? SpawnPlan.Empty : new SpawnPlan(positions.Select(_ =>
                new SpawnPlan.Entry(new ContentId(enemy), staging)).ToArray());
            _run.Start(new RunConfig(Jungle, Hero, Seed, stage, plan, restore));
            Buy(catalog, _run, build);
            if (enemy == null)
                World.SpawnPoints = new[] { staging };
            World.Dt = StageFlow.ArrivalTime;
            _run.Tick(World);
            World.Dt = Step;
            if (enemy == null)
                _run.Tick(World);

            var spawns = Events.Of<EnemySpawned>();
            Assert.That(spawns.Count, Is.EqualTo(positions.Length));
            Assert.That(spawns.Select(s => s.SpecId.Value),
                Is.All.EqualTo(enemy ?? (stage == 25 ? "enemy.gravemaw" : "enemy.apex")));
            for (int i = 0; i < spawns.Count; i++)
                World.AddEnemy() = Sense(spawns[i].Id, positions[i]);

            var pets = Events.Of<PetSpawned>();
            _lead = pets.Single(p => p.IsLead).Id;
            foreach (var pet in pets)
                World.AddPet() = Sense(pet.Id, pet.Position);
            Assert.That(pets.Count, Is.EqualTo(build == Build.Packleader ? 4 : 1));
            Assert.That(Events.Count<EnemyDamaged>(), Is.Zero);
            Assert.That(Events.Count<SkillCast>(), Is.Zero);
            Events.Clear();
            _start = State.Time;
        }

        private static EnemySense Sense(int id, Vector3 at) => new() { Id = id, Position = at, HasLineOfSight = true };

        public void Cast(ContentId id) => _run.CastSkillNow(id);

        public void Dispose() => _run.End();

        public void Tick()
        {
            _intents.Clear();
            bool spinning = State.WhirlingAxes.IsActive;
            _run.Tick(World);
            if (_liveFight)
            {
                foreach (var move in _intents.EnemyMoves)
                    for (int i = 0; i < World.EnemyCount; i++)
                        if (move.Id == World.Enemies[i].Id)
                            World.Enemies[i].Position += move.Velocity * Step;
                if (_run.IsRunning)
                    foreach (var lane in _intents.LaneProbes)
                        _run.ReportLaneStop(lane.EnemyId, false, lane.Reach);
            }
            foreach (var move in _intents.PetMoves)
                for (int i = 0; i < World.PetCount; i++)
                    if (World.Pets[i].Id == move.Id)
                        World.Pets[i].Position += move.Velocity * Step;
            foreach (var leap in _intents.PetLeaps)
                for (int i = 0; i < World.PetCount; i++)
                    if (World.Pets[i].Id == leap.PetId)
                        World.Pets[i].Position = leap.To;
            foreach (var push in _intents.Knockbacks)
            {
                Knockbacks++;
                for (int i = 0; i < World.EnemyCount; i++)
                    if (World.Enemies[i].Id == push.Id)
                        World.Enemies[i].Position += new Vector3(push.DirectionXZ.X, 0f, push.DirectionXZ.Y) * push.Distance;
            }

            for (int i = 0; i < State.StatusCount; i++)
                if (State.StatusAt(i).Id.Value == BattleRhythm.StatusKey)
                    PeakStacks = Math.Max(PeakStacks, State.StatusAt(i).Stacks);

            // PetBit.Amount is attempted damage. Associate each confirmation with the
            // preceding applied hit. Only Whirling Axes has no per-contact event.
            EnemyDamaged applied = default;
            int launched = 0;
            bool heavy = false;
            for (; _cursor < Events.All.Count; _cursor++)
            {
                switch (Events.All[_cursor])
                {
                    case EnemySpawned spawn:
                        World.AddEnemy() = Sense(spawn.Id, spawn.Position);
                        break;
                    case AxeThrown axe:
                        if (launched++ == 0)
                        {
                            Assert.That(_airborne, Is.Empty, "Both axes must be home");
                            Assert.That(World.MoveInput, Is.EqualTo(Vector2.Zero));
                            Launches.Add(Elapsed);
                            heavy = axe.IsHeavy;
                        }
                        Assert.That(axe.IsHeavy, Is.EqualTo(heavy));
                        Assert.That(_airborne.Add(axe.Id), Is.True);
                        break;
                    case AxeTurned:
                        Turns.Add(Elapsed);
                        break;
                    case AxeHoverEnded:
                        HoverEnds.Add(Elapsed);
                        break;
                    case AxeCaught caught:
                        Assert.That(_airborne.Remove(caught.Id), Is.True);
                        break;
                    case SkillCast cast when cast.WasAuto:
                        Assert.That(Elapsed - _lastAuto, Is.GreaterThanOrEqualTo(0.5f - 1e-5f));
                        _lastAuto = Elapsed;
                        break;
                    case EnemyDamaged damage:
                        CollectWhirl();
                        applied = damage;
                        Total += damage.Amount;
                        break;
                    case AxeHit hit:
                        Assert.That(hit.Amount, Is.EqualTo(applied.Amount));
                        if (applied.Killed)
                            AxeKills++;
                        applied = default;
                        break;
                    case HurlHit hit:
                        Assert.That(hit.Amount, Is.EqualTo(applied.Amount));
                        if (applied.Killed)
                            AxeKills++;
                        applied = default;
                        break;
                    case PetBit bite:
                        Assert.That(bite.EnemyId, Is.EqualTo(applied.Id));
                        if (bite.PetId == _lead)
                            Lead += applied.Amount;
                        else
                            Pack += applied.Amount;
                        applied = default;
                        break;
                    case GlobLanded glob when glob.Hit:
                        Boar += applied.Amount;
                        applied = default;
                        break;
                    case HawkStruck strike:
                        Assert.That(strike.Amount, Is.EqualTo(applied.Amount));
                        Hawk += applied.Amount;
                        applied = default;
                        break;
                    case EnemyDied death:
                        Assert.That(_dead.Add(death.Id), Is.True, "Duplicate kill");
                        break;
                }
            }
            CollectWhirl();
            if (launched != 0)
                Assert.That(launched, Is.EqualTo(2));

            void CollectWhirl()
            {
                if (applied.Amount > 0f)
                {
                    Assert.That(spinning, Is.True, "Unattributed damage");
                    Whirl += applied.Amount;
                    if (applied.Killed)
                        AxeKills++;
                }
            }
        }

        public void Until(Func<bool> done, int limit = 150)
        {
            for (int i = 0; i < limit && !done(); i++)
                Tick();
            Assert.That(done(), Is.True, $"Timed out at {Elapsed:F2}s for {_build}");
        }

        public string Report(bool log = true)
        {
            var hits = Events.Of<AxeHit>();
            foreach (var pass in hits.Where(h => h.Pass != AxePass.Hover).GroupBy(h => (h.Id, h.Pass)))
            {
                Assert.That(pass.Count(), Is.LessThanOrEqualTo(3));
                Assert.That(pass.Select(h => h.EnemyId), Is.Unique);
            }
            Assert.That(Pair + Hurl + Whirl + Animals, Is.EqualTo(Total).Within(1e-8));
            Assert.That(Events.Of<EnemyDamaged>().Count(d => d.Killed), Is.EqualTo(Kills));
            Assert.That(PeakStacks, Is.LessThanOrEqualTo(Math.Min(AxeKills, 5)));
            int Hits(AxePass pass) => hits.Count(h => h.Pass == pass && h.Amount > 0f);
            string row = $"{_build} {Elapsed:F2}s pairs={Launches.Count} " +
                $"out/hover/back={Hits(AxePass.Out)}/{Hits(AxePass.Hover)}/{Hits(AxePass.Back)} " +
                $"pair={Pair:F2} Hurl={Hurl:F2} whirl={Whirl:F2} lead={Lead:F2} pack={Pack:F2} " +
                $"boar={Boar:F2} hawk={Hawk:F2} total={Total:F2} kills={Kills} axeKills={AxeKills} stacks={PeakStacks}";
            if (log)
                TestContext.WriteLine(row);
            return row;
        }
    }

    private Arena Apex(Build build, float distance) =>
        new(_catalog, build, 30, new[] { Vector3.UnitZ * distance });

    private static Vector3? Rock(Vector3 from, Vector3 to) =>
        from.Z < 5f && to.Z >= 5f ? Vector3.Lerp(from, to, (5f - from.Z) / (to.Z - from.Z)) : null;

    [TestCase(3f, false)]
    [TestCase(4f, false)]
    [TestCase(8f, false)]
    [TestCase(9f, false)]
    [TestCase(9.5f, false)]
    [TestCase(10f, false)]
    [TestCase(4f, true)]
    public void FixedApex_FourSecondWindow(float distance, bool cover)
    {
        foreach (var build in new[] { Build.Ordinary, Build.BaseTree, Build.AxeMaster, Build.Packleader })
        {
            string first = Measure(build, true);
            Assert.That(Measure(build, false), Is.EqualTo(first));
        }

        string Measure(Build build, bool log)
        {
            using var arena = Apex(build, distance);
            if (cover)
                arena.World.TraceCover = Rock;
            for (int i = 0; i < 200; i++)
                arena.Tick();

            bool reaches = distance <= 8f || build == Build.AxeMaster;
            Assert.That(arena.Pair > 0f, Is.EqualTo(reaches));
            Assert.That(arena.Launches.Count > 0, Is.EqualTo(reaches));
            if (cover)
            {
                Assert.That(arena.Events.Of<AxeTurned>().First().Position.Z, Is.EqualTo(5f).Within(1e-5f));
                Assert.That(arena.Events.Of<AxeHit>().Any(h => h.Pass == AxePass.Back && h.Amount > 0f), Is.True);
            }
            if (build == Build.Packleader && distance == 3f)
            {
                Assert.That(arena.Lead, Is.Positive);
                Assert.That(arena.Pack, Is.Positive);
                Assert.That(arena.Boar, Is.Positive);
                Assert.That(arena.Hawk, Is.Positive);
            }
            return arena.Report(log);
        }
    }

    [TestCase(3f)]
    [TestCase(8f)]
    [TestCase(9f)]
    [TestCase(10f)]
    public void SameTarget_IsolateReachHoverAndStormOverEightSeconds(float distance)
    {
        var trials = new[]
        {
            (Build.Edge, 8f), (Build.Swift, 8f), (Build.Arc1, 9f), (Build.Arc2, 9f),
            (Build.Arc3, 10f), (Build.Arc4, 10f), (Build.Storm, 10f)
        };
        foreach (var (build, reach) in trials)
        {
            using var arena = Apex(build, distance);
            for (int i = 0; i < 400; i++)
                arena.Tick();
            arena.Report();
            Assert.That(arena.Pair > 0d, Is.EqualTo(distance <= reach));
            bool atTurn = build is Build.Arc2 or Build.Arc3 or Build.Arc4 or Build.Storm
                && distance <= reach && reach - distance <= 1f;
            Assert.That(arena.Events.Of<AxeHit>().Any(h => h.Pass == AxePass.Hover && h.Amount > 0f),
                Is.EqualTo(atTurn));
        }
    }

    [TestCase(Build.Ordinary, 8f, 0f, 0)]
    [TestCase(Build.Edge, 8f, 0f, 0)]
    [TestCase(Build.Swift, 8f, 0f, 0)]
    [TestCase(Build.Arc1, 9f, 0f, 0)]
    [TestCase(Build.Arc2, 9f, 0.3f, 1)]
    [TestCase(Build.Arc3, 10f, 0.3f, 1)]
    [TestCase(Build.Arc4, 10f, 0.5f, 2)]
    [TestCase(Build.Storm, 10f, 0.5f, 2)]
    public void FirstPair_AtTheTurn(Build build, float reach, float pause, int pulses)
    {
        using var arena = Apex(build, reach);
        arena.Until(() => arena.Launches.Count == 1);
        Assert.That(arena.State.InFlightAxes[0].TurnPoint.Length(), Is.EqualTo(reach).Within(1e-4f));
        arena.Tick();
        float speed = arena.State.InFlightAxes[0].Position.Length() / Step;
        float expected = _catalog.Character(Hero).Weapon.AxeSpeed * (build is Build.Ordinary or Build.Edge ? 1f : 1.2f);
        Assert.That(speed, Is.EqualTo(build == Build.Storm ? expected * 2f : expected).Within(1e-4f));
        arena.Until(() => arena.State.AxesInHand == 2);
        Assert.That(arena.Launches.Count, Is.EqualTo(1));
        float returnTime = arena.Elapsed - (pulses == 0 ? arena.Turns[0] : arena.HoverEnds[0]);
        Assert.That(returnTime, Is.EqualTo((reach - AxeSystem.CatchRadius) / speed).Within(Step));
        Assert.That(arena.HoverEnds.Count, Is.EqualTo(pulses == 0 ? 0 : 2));
        if (pulses > 0)
            Assert.That(arena.HoverEnds[0] - arena.Turns[0], Is.EqualTo(pause).Within(Step));
        foreach (var axe in arena.Events.Of<AxeThrown>())
        {
            var hits = arena.Events.Of<AxeHit>().Where(h => h.Id == axe.Id && h.Amount > 0f);
            Assert.That(hits.Select(h => h.Pass), Is.EqualTo(new[] { AxePass.Out }
                .Concat(Enumerable.Repeat(AxePass.Hover, pulses)).Append(AxePass.Back)));
        }
        arena.Report();
        arena.Until(() => arena.Launches.Count == 2);
        TestContext.WriteLine($"Flight speed {speed:F2} m/s, launch interval {arena.Launches[1] - arena.Launches[0]:F2}s");
    }

    [Test]
    public void Splitter_ThirdPairHitsTogetherWithoutDisplacingApex()
    {
        using var arena = Apex(Build.Splitter, 4f);
        arena.Until(() => arena.Launches.Count == 3 && arena.State.AxesInHand == 2, 350);
        Assert.That(arena.Events.Of<AxeThrown>().Select(a => a.IsHeavy),
            Is.EqualTo(new[] { false, false, false, false, true, true }));
        var outbound = arena.Events.Of<AxeHit>().Where(h => h.Pass == AxePass.Out).ToArray();
        Assert.That(outbound.Length, Is.EqualTo(6));
        Assert.That(outbound.Skip(4).Select(h => h.Amount), Is.All.EqualTo(outbound[0].Amount * 2.5f).Within(0.001f));
        Assert.That(arena.Knockbacks, Is.Zero);
        arena.Report();
    }

    [Test]
    public void Hurl_IndependentSpinAndReturnOverlapOrdinaryPairs()
    {
        using var arena = Apex(Build.Hurl, 10f);
        var hurl = new ContentId("skill.axe-master.hurl");
        arena.Until(() => arena.Launches.Count == 1);
        arena.Cast(hurl);
        arena.Until(() => arena.Events.Count<HurlPulsed>() == 4 && arena.State.HurlFlight.Phase == HurlPhase.Idle);
        Assert.That(arena.Events.Of<HurlHit>().Select(h => h.Phase), Is.EqualTo(new[]
        {
            HurlPhase.Spin, HurlPhase.Spin, HurlPhase.Spin, HurlPhase.Spin, HurlPhase.Return
        }));
        Assert.That(arena.Events.Of<HurlHit>().Select(h => h.Amount), Is.All.Positive);
        Assert.That(arena.Launches.Count, Is.EqualTo(2));
        arena.Report();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MovingHand_RedirectsReturnAndPreventsRelaunch(bool move)
    {
        using var arena = new Arena(_catalog, Build.Arc4, 26, new[] { 3f * Vector3.UnitZ }, "enemy.bullfrog");
        arena.Until(() => arena.Launches.Count == 1);
        if (move)
            arena.World.MoveInput = Vector2.UnitX;
        for (int i = 0; i < 110; i++)
        {
            if (move)
                arena.World.PlayerPosition += Vector3.UnitX * 3f * Step;
            arena.Tick();
            if (!move && arena.State.AxesInHand == 2)
                break;
        }
        Assert.That(arena.State.AxesInHand, Is.EqualTo(2));
        Assert.That(arena.Launches.Count, Is.EqualTo(1));
        Assert.That(arena.Events.Of<AxeHit>().Count(h => h.Pass == AxePass.Out), Is.EqualTo(2));
        Assert.That(arena.Events.Of<AxeHit>().Count(h => h.Pass == AxePass.Back), Is.EqualTo(move ? 0 : 2));
        arena.Report();
    }

    [Test]
    public void LostTarget_DuringDrawAndAfterRelease()
    {
        using var arena = Apex(Build.Arc4, 9f);
        arena.Until(() => arena.Events.Count<PlayerAttacked>() == 1);
        arena.World.Enemies[0].Position = 12f * Vector3.UnitZ;
        for (int i = 0; i < 70; i++)
            arena.Tick();
        Assert.That(arena.Launches, Is.Empty);
        arena.World.Enemies[0].Position = 9f * Vector3.UnitZ;
        arena.Until(() => arena.Launches.Count == 1);
        arena.World.Enemies[0].Position = 12f * Vector3.UnitX;
        arena.Until(() => arena.State.AxesInHand == 2);
        Assert.That(arena.Pair, Is.Zero);
        Assert.That(arena.Events.Count<AxeCaught>(), Is.EqualTo(2));
        arena.Report();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ClusteredFrogs_EqualDamageWindowOrClear(bool close)
    {
        var positions = new List<Vector3>();
        for (int row = 0; row < 2; row++)
            for (int column = -2; column <= 2; column++)
                positions.Add(new Vector3(column * 0.8f, 0f, (close ? 1.3f : 8.6f) + row * 0.9f));

        foreach (var build in new[] { Build.Ordinary, Build.BaseTree, Build.Arc4, Build.Rhythm, Build.AxeMaster, Build.Packleader })
        {
            using var arena = new Arena(_catalog, build, 26, positions.ToArray(), "enemy.frog");
            for (int i = 0; i < 400 && arena.Kills < positions.Count; i++)
                arena.Tick();
            arena.Report();
            if (build == Build.AxeMaster)
            {
                if (close)
                {
                    Assert.That(arena.Whirl, Is.Positive);
                    Assert.That(arena.Knockbacks, Is.Positive);
                }
                else
                    Assert.That(arena.Hurl, Is.Positive);
            }
            if (build is Build.Rhythm or Build.AxeMaster && !close)
                Assert.That(arena.PeakStacks, Is.EqualTo(5));
        }
    }

    [Test]
    public void Gravemaw_OnlyTheFirstExposedWindowPays()
    {
        foreach (var build in new[] { Build.Ordinary, Build.BaseTree, Build.AxeMaster, Build.Packleader })
        {
            using var arena = new Arena(_catalog, build, 25, new[] { 12f * Vector3.UnitZ }, liveFight: true);
            arena.Until(() => arena.Events.Count<GravemawRingArmed>() > 0, 500);
            arena.World.MoveInput = -Vector2.UnitY;
            for (int i = 0; i < 50; i++)
            {
                arena.World.PlayerPosition -= Vector3.UnitZ * _catalog.Character(Hero).Movement.Speed * Step;
                arena.Tick();
            }
            arena.World.MoveInput = Vector2.Zero;
            arena.Until(() => arena.Events.Count<GravemawWindow>() > 0);
            Assert.That(arena.Events.Single<GravemawWindow>().Open, Is.True);
            Assert.That(arena.Events.Single<GravemawErupted>().Hit, Is.False);
            Assert.That(arena.Total, Is.Zero);
            float start = arena.Elapsed;
            arena.Until(() => arena.Events.Count<GravemawWindow>() == 2, 500);
            Assert.That(arena.Events.Of<GravemawWindow>().Last().Open, Is.False);
            Assert.That(arena.Pair, Is.Positive);
            double exposed = arena.Total;
            TestContext.WriteLine($"Opening {arena.Elapsed - start:F2}s, damage {exposed:F2}");
            for (int i = 0; i < 50; i++)
                arena.Tick();
            Assert.That(arena.Total, Is.EqualTo(exposed));
            arena.Report();
        }
    }

    [TestCase(Build.AxeMaster, true)]
    [TestCase(Build.Packleader, true)]
    [TestCase(Build.AxeMaster, false)]
    [TestCase(Build.Packleader, false)]
    public void MovingApex_CompareStandingWithSidesteppingWarnings(Build build, bool evade)
    {
        using var arena = new Arena(_catalog, build, 30, new[] { 12f * Vector3.UnitZ }, liveFight: true);
        float speed = _catalog.Character(Hero).Movement.Speed;
        Vector3 dodge = default;
        float stop = 0f;
        int read = 0;
        bool ended = false;
        for (int i = 0; i < 6000 && !ended; i++)
        {
            if (arena.Elapsed >= stop)
                dodge = Vector3.Zero;
            arena.World.MoveInput = new Vector2(dodge.X, dodge.Z);
            arena.World.PlayerVelocity = dodge * speed;
            arena.World.PlayerPosition += arena.World.PlayerVelocity * Step;
            arena.Tick();
            for (; read < arena.Events.All.Count; read++)
            {
                object evt = arena.Events.All[read];
                ended |= evt is RunEnded;
                if (evade && evt is EnemyTelegraph tell && tell.Id == arena.World.Enemies[0].Id)
                {
                    Vector3 away = arena.World.PlayerPosition - arena.World.Enemies[0].Position;
                    dodge = away.LengthSquared() < 1e-5f ? Vector3.UnitX
                        : Vector3.Normalize(new Vector3(away.Z, 0f, -away.X));
                    stop = arena.Elapsed + 1f;
                }
            }
        }
        arena.Report();
        Assert.That(ended, Is.True);
        if (!evade)
        {
            Assert.That(arena.State.PlayerHp, Is.LessThan(arena.State.PlayerMaxHp));
            Assert.That(arena.Events.Count<PlayerDied>(), Is.EqualTo(1));
            return;
        }
        Assert.That(arena.Events.Count<ModeFinished>(), Is.EqualTo(1));
        Assert.That(arena.Events.Single<ModeFinished>().FinalStage, Is.EqualTo(30));
        Assert.That(arena.Events.Of<EnemyDied>().Count(d => d.SpecId.Value == "enemy.apex"), Is.EqualTo(1));
        bool protectedPhase = false;
        foreach (object evt in arena.Events.All)
        {
            if (evt is BossBeatStarted)
                protectedPhase = true;
            if (evt is BossBeatEnded)
                protectedPhase = false;
            if (evt is EnemyDamaged damage && damage.Id == arena.World.Enemies[0].Id && protectedPhase)
                Assert.That(damage.Amount, Is.Zero);
        }
        Assert.That(arena.Events.Count<BossBeatEnded>(), Is.EqualTo(2));
    }

    [Test]
    public void Mossguard_OnlyAnExposedFlankAllowsAThrow()
    {
        foreach (var build in new[] { Build.Ordinary, Build.AxeMaster, Build.Packleader })
        {
            using var arena = new Arena(_catalog, build, 26, new[] { 3f * Vector3.UnitZ }, "enemy.mossguard");
            for (int i = 0; i < 50; i++)
                arena.Tick();
            Assert.That(arena.Launches, Is.Empty);
            Assert.That(arena.Pair, Is.Zero);
            // Present the rear before the guard has turned to face the new position.
            arena.World.PlayerPosition = 6f * Vector3.UnitZ;
            arena.Until(() => arena.Pair > 0f);
            Assert.That(arena.Launches.Count, Is.EqualTo(1));
            Assert.That(arena.Knockbacks, Is.Zero);
            arena.Report();
        }
    }

    [Test]
    public void Storm_EarlyCatchAtCoverCannotReleaseAnotherPair()
    {
        using var arena = Apex(Build.Storm, 4f);
        arena.World.TraceCover = (from, to) => to.X > 0f ? Rock(from, to) : null;
        arena.Until(() => arena.State.AxesInHand == 1);
        Assert.That(arena.Launches.Count, Is.EqualTo(1));
        Assert.That(arena.State.InFlightAxes[0].Pass, Is.EqualTo(AxePass.Back));
        arena.Until(() => arena.State.AxesInHand == 2);
        Assert.That(arena.Launches.Count, Is.EqualTo(1));
        Assert.That(arena.Events.Count<AxeCaught>(), Is.EqualTo(2));
        Assert.That(arena.Events.Of<AxeHit>().Count(h => h.Pass == AxePass.Hover), Is.EqualTo(2));
        arena.Until(() => arena.Launches.Count == 2);
        arena.Report();
    }
}
