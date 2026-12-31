#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

public sealed partial class ArenaOpeningTests
{
    private float _began, _first, _hurt, _attack;
    private int _peak, _stalls;
    private float _earned, _previousSpawn, _shortest;
    private int _materialized, _threat, _spawnCost;
    private bool InRange()
    {
        foreach (var actor in Ui.Enemies.Registry.Alive)
            if (actor.IsAlive && actor.IsVulnerable &&
                System.Numerics.Vector3.Distance(State.PlayerPosition, actor.Position) <= Ui.Combat.Weapon.Range.Value)
                return true;
        return false;
    }

    private bool _restored;
    private bool Historical => Environment.GetEnvironmentVariable("AR23_HISTORY") == "1";
    private string _label;
    private EnemyViews Views => _game.Scope.Resolve<EnemyViews>();

    private void WatchMixed()
    {
        Observe();
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<ArenaWaveStarted>(_ =>
        {
            _began = State.Time;
            _first = _attack = -1;
            _peak = _stalls = 0;
            _hurt = _earned = _previousSpawn = 0;
            _shortest = float.PositiveInfinity;
            _materialized = _threat = _spawnCost = 0;
        });
        hub.Subscribe<XpChanged>(e => _earned += e.Gained);
        hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Progress == 0 && State.ArenaObjective is ArenaObjective.Survival or ArenaObjective.Hunt)
                Debug.Log($"AR23 warning={e.Ordinal} time={State.Time - _began:F3} pos={e.Position}");
        });
        hub.Subscribe<ArenaWaveStarted>(e => _threat = e.Cost);
        hub.Subscribe<PlayerDamaged>(e => _hurt += e.ToHp);
        hub.Subscribe<ArenaPlacementStalled>(_ => _stalls++);
        hub.Subscribe<EnemySpawned>(e =>
        {
            if (_first < 0)
                _first = State.Time - _began;
            Assert.IsTrue(Ui.Enemies.Registry.TryGet(e.Id, out var agent));
            Assert.AreEqual(e.IsElite, agent.IsElite);
            if (!agent.IsSummon)
            {
                if (State.ArenaObjective is ArenaObjective.Survival or ArenaObjective.Hunt)
                    Debug.Log($"AR23 body={e.Id} type={e.SpecId.Value} time={State.Time - _began:F3} elite={e.IsElite}");
                if (_materialized++ != 0)
                    _shortest = Math.Min(_shortest, State.Time - _previousSpawn);
                _previousSpawn = State.Time;
                if (agent.OwnerId == 0)
                    _spawnCost += ArenaRules.Price(agent.Spec, agent.IsElite);
            }
            if (State.ArenaWave % 5 == 0 || agent.IsSummon)
                return;
            var growth = Saved.Plan.RegularGrowth;
            Assert.AreEqual(agent.Spec.MaxHp * (growth?.Hp(e.IsElite) ?? ArenaRules.Hp(State.ArenaWave, e.IsElite)),
                agent.Health.MaxHp.Value, .001f);
            Assert.AreEqual(agent.Spec.ContactDamage * (growth?.DamageFactor ?? ArenaRules.Damage(State.ArenaWave)),
                agent.ContactDamage.Value, .001f);
        });
    }

    private void FrameMixed(string tag)
    {
        if (_label == "repeat" && tag != "pressure" && tag != "one-left" && tag != "recovered")
            return;
        BondG5Tests.CapturePanel(Ui.InScene<SkillArc>(),
            $"mix-{_label}-{State.ArenaWave}-{tag}", State, true,
            _game.Scope.Resolve<ThreatArrows>().LateTick);
    }

    private void VerifyBodies()
    {
        int elites = 0, count = 0;
        foreach (var actor in Ui.Enemies.Registry.Alive)
        {
            if (!actor.IsAlive)
                continue;
            count++;
            Assert.IsTrue(Views.TryGet(actor.Id, out var view));
            if (actor.Behaviour is BossBehaviour)
            {
                Assert.IsFalse(actor.IsElite);
                Assert.IsTrue(Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar").IsShown);
                continue;
            }
            var bar = view.HealthBar;
            Assert.IsNotNull(bar, actor.Spec.Id.Value);
            Assert.AreEqual(actor.IsElite, bar.EliteVisible);
            if (actor.IsElite)
            {
                Assert.IsFalse(Ui.Enemies.IsLight(actor.Id));
                Assert.IsFalse(actor.IsSummon);
                elites++;
            }
        }
        _peak = Math.Max(_peak, count + State.ArenaWarnings);
        Assert.LessOrEqual(elites, 2);
        Assert.LessOrEqual(count + State.ArenaWarnings, ArenaRules.Capacity(State.ArenaWave));
    }

    private ArenaPlan.RegularRules Growth(int wave) => ArenaPlan.RegularRules.Resolve(
        Root().Resolve<ContentCatalog>().Mode(ArenaSnapshot.Mode).Balance, wave, false, true);

    private void PoolCycles()
    {
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (string key in new[] { "enemy.bullfrog", "enemy.mossguard" })
        {
            var id = new ContentId(key);
            EnemyView original = null;
            EnemyAgent agent = null;
            for (int i = 0; i < 104; i++)
            {
                bool elite = i % 4 is 0 or 1;
                var point = State.PlayerPosition + System.Numerics.Vector3.UnitZ * 4;
                var actor = i % 4 == 3 ? Ui.Enemies.Spawn(id, point) :
                    (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[] { id, point, 1, 0, 51, elite, Growth(51) });
                Assert.IsTrue(Views.TryGet(actor.Id, out var view));
                if (i == 0)
                {
                    original = view;
                    agent = actor;
                }
                Assert.AreSame(original, view);
                Assert.AreSame(agent, actor);
                var bar = view.GetComponent<EnemyHealthBar>();
                Assert.AreEqual(elite, bar.EliteVisible);
                Assert.AreEqual(elite, actor.IsElite);
                float factor = i % 4 == 3 ? 1 : elite ? 2.4f : 2;
                Assert.AreEqual(factor * actor.Spec.MaxHp, actor.Health.Current, .001f);
                Assert.AreEqual(actor.Spec.ContactDamage * (i % 4 == 3 ? 1 : 1.3f), actor.ContactDamage.Value, .001f);
                Assert.AreEqual(actor.Spec.MoveSpeed * (i % 4 == 3 ? 1 : 1.15f), actor.MoveSpeed.Value, .00001f);
                Assert.AreEqual(0, actor.OwnerId);
                Assert.IsTrue(actor.IsVulnerable);
                if (i == 103)
                    FrameMixed(key + "-reused");
                Assert.IsTrue(Ui.Enemies.Despawn(actor.Id));
                Assert.IsFalse(view.gameObject.activeInHierarchy);
                Assert.IsFalse(bar.EliteVisible);
            }
        }
    }

    private static string Recipe(ArenaPlan p) => string.Join("|", p.Arrivals.Select(a =>
        $"{a.Ordinal}/{a.Group}/{a.Sector}/{a.Delay}/{a.Id.Value}/{a.Elite}/{a.Price}/{a.Xp}"));

    private void MixedBoundary(int wave)
    {
        var slot = Saved;
        var build = slot.Build;
        Assert.AreEqual((wave, wave - 1, 2L * wave), (State.ArenaWave, State.ArenaTotals.Cleared, slot.Stamp.Revision));
        Assert.AreEqual(slot.Totals, State.ArenaTotals);
        Assert.AreEqual((build.Hp, build.Shield, build.Xp, build.Pending, build.Level, build.PathId),
            (State.PlayerHp, State.PlayerShield, State.Xp, State.SkillPoints, State.Level, State.PathId));
        Assert.AreEqual(build.Taken, State.TakenNodeIds);
        Assert.AreEqual(build.Manual, State.ManualSkillIds);
        Assert.AreEqual((0, 0, 0, 0), (State.ArenaWarnings, State.ArenaReleased, Views.Count, State.InFlightProjectiles));
        Assert.AreEqual(build.SimulatedTime.Value, State.Time);
        var plan = State.FreezeArenaPlan();
        Assert.AreEqual(slot.Plan.Arrivals, plan.Arrivals);
        Assert.AreEqual((slot.Plan.Objective, slot.Plan.Duration, slot.Plan.RequiredBefore),
            (plan.Objective, plan.Duration, plan.RequiredBefore));
        if (wave >= 5)
            Assert.AreEqual(slot.Totals.Kills, plan.RequiredBefore);
        Assert.AreEqual(plan.Duration, State.ArenaSurvivalRemaining);
        if (plan.Objective == ArenaObjective.Hunt)
            Assert.AreEqual(plan.Arrivals.Count(a => a.Role == ArenaRole.Marked), State.EnemiesLeft);
        Assert.AreEqual(slot.Plan.Bag, plan.Bag);
        Assert.AreEqual(slot.Plan.Signatures, plan.Signatures);
        Assert.AreEqual(slot.Plan.Random, _game.Scope.Resolve<IRandom>().Capture());
        var probe = new SeededRandom(slot.Seed);
        probe.Restore(plan.Random);
        string facts = $"{probe.Spawn.NextFloat():R},{probe.Offers.NextFloat():R},{probe.Affixes.NextFloat():R}," +
            $"{probe.Drops.NextFloat():R},{probe.Misc.NextFloat():R}";
        if (!_restored)
        {
            foreach (var name in Slots)
                File.Copy(Live(name), Copy(wave, name), true);
            File.WriteAllText(Copy(wave, "streams"), facts);
        }
        else
            Assert.AreEqual(File.ReadAllText(Copy(wave, "streams")), facts);
        CheckFiles(wave);
    }

    private IEnumerator MixedCombat(int wave)
    {
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing && State.ArenaWave == wave,
            "mixed opening " + wave);
        Camera.main.aspect = 16f / 9;
        MixedBoundary(wave);
        if (!_restored)
            _game.RecordBoundary();
        var opening = Saved;
        var plan = opening.Plan;
        bool objective = plan.Objective is ArenaObjective.Hunt or ArenaObjective.Survival;
        if (objective)
            FrameMixed(_restored ? "restored" : "entry");
        yield return Arrival(wave, !_restored);
        Assert.GreaterOrEqual(_first, wave % 5 == 0 ? 1.39f : .99f);
        float start = _began;
        bool framed = false, grouped = false, split = false;
        int previous = 0;
        float last = 0, sampled = State.Time, outOfReach = 0;
        var origin = Player.Position;
        float travel = 0;
        string times = "";
        bool late = false, middle = false, ending = false, focused = false;
        int alive = 0, pending = 0;
        float killXp = 0;
        var markers = Markers;
        Assert.AreEqual(2, markers.Length);
        float markTime = -1, markDamage = -1, markKill = -1;
        int marked = 0;
        while (State.ArenaPhase == ArenaRunPhase.Combat && State.Time < start + 80)
        {
            float t = State.Time - start;
            alive = Ui.Enemies.LivingCount();
            pending = State.ArenaWarnings;
            killXp = _earned;
            if (plan.Objective == ArenaObjective.Survival)
            {
                if (!middle && t >= 8.15f)
                {
                    FrameMixed("second");
                    middle = true;
                }
                if (!late && t >= 16.15f)
                {
                    FrameMixed("third");
                    late = true;
                }
                if (!ending && State.ArenaSurvivalRemaining <= .5f)
                {
                    FrameMixed("expiry");
                    ending = true;
                }
            }
            if (plan.Objective == ArenaObjective.Hunt)
            {
                int count = 0;
                for (int i = 0; i < 2; i++)
                {
                    int target = State.ArenaHuntTarget(i);
                    if (target == 0 || !Ui.Enemies.Registry.TryGet(target, out var mob) || !mob.IsAlive)
                        continue;
                    count++;
                    if (markTime < 0)
                        markTime = t;
                    if (mob.Health.Current < mob.Health.MaxHp.Value && markDamage < 0)
                        markDamage = t;
                    if (!focused && t > 2.75f)
                    {
                        _game.Run.FocusTarget(mob.Position);
                        focused = true;
                    }
                }
                if (count > marked || count < marked && count > 0)
                {
                    if (count < marked)
                        markKill = t;
                    marked = count;
                    CheckMarkers();
                    FrameMixed(count == 2 ? "two" : markKill < 0 ? "one" : "remaining");
                }
            }
            if (!InRange())
                outOfReach += State.Time - sampled;
            sampled = State.Time;
            travel += Vector3.Distance(origin, Player.Position);
            origin = Player.Position;
            if (State.ArenaReleased > previous)
            {
                previous = State.ArenaReleased;
                last = t;
                times += $"{t:F2}|";
            }
            if (_attack < 0 && State.ArenaTotals.Damage > opening.Totals.Damage)
                _attack = t;
            VerifyBodies();
            var actor = FirstBody();
            if (!framed && actor != null && t > 2.4f)
            {
                var point = actor.Position.ToUnity();
                if (wave % 5 != 0)
                    Player.Teleport(point - point.normalized * 4);
                yield return null;
                yield return null;
                FrameMixed(_restored ? "recovered" : "first");
                framed = true;
            }
            if (wave >= 6 && !grouped && State.ArenaReleased >= plan.Arrivals.Count / 2 && actor != null)
            {
                FrameMixed("pressure");
                grouped = true;
            }
            if (actor != null && actor.Spec.Id.Value == "enemy.scorpling" && !split)
            {
                split = true;
                var point = actor.Position.ToUnity();
                if (wave % 5 != 0)
                    Player.Teleport(point - point.normalized * 4);
                yield return null;
                FrameMixed("split");
            }
            if (actor != null && actor.IsAlive && t > (wave == 5 || wave == 10 ? 8 : 6))
                Ui.Enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, Ui.Combat);
            if (State.PlayerHp < State.PlayerMaxHp * .5f)
                Ui.Combat.Health.Heal(50);
            yield return null;
        }
        if (_game.Writing)
            yield return _game.Acknowledged();
        Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase, $"stalled wave {wave}");
        Assert.AreEqual(wave + 1, State.ArenaPreviewWave);
        Assert.AreEqual(0, Views.Count);
        Assert.AreEqual(wave / 5, State.ArenaTotals.Bosses);
        if (wave == 10)
            Assert.AreEqual(110, State.ArenaTotals.BaseDue);
        CheckCampaign(wave);
        _game.RecordBoundary();
        if (objective)
        {
            double seconds = Saved.Build.CombatSeconds.Value - opening.Build.CombatSeconds.Value;
            if (plan.Objective == ArenaObjective.Survival)
                Assert.That(seconds, Is.InRange((double)plan.Duration, plan.Duration + .051));
            Assert.IsTrue(markers.All(m => m.EnemyId == 0 && !m.gameObject.activeSelf));
            Assert.Zero(State.ArenaWarnings);
            Assert.AreEqual(State.ArenaTotals.Kills, Saved.Plan.RequiredBefore);
            if (!_restored)
                foreach (var name in Slots)
                    File.Copy(Live(name), Copy(-wave, name), true);
            Debug.Log($"AR23 edge={_label} wave={wave} card={plan.Objective} live={alive} warnings={pending} " +
                $"beforeXp={killXp} totalXp={_earned} firstMark={markTime:F2} markDamage={markDamage:F2} " +
                $"firstKill={markKill:F2} combat={seconds:F3} kills={State.ArenaTotals.Kills - opening.Totals.Kills}");
        }
        if (objective || wave is 5 or 6 or 10 || plan.Objective == ArenaObjective.Elite)
            FrameMixed("rest");
        if (objective)
            Assert.That(_spawnCost, Is.InRange(1, _threat));
        else
            Assert.AreEqual(_threat, _spawnCost + (plan.Objective == ArenaObjective.Hazard
                ? (ArenaRules.Budget(wave) * 15 + 99) / 100 : 0));
        int expected = new ArenaXpProfile(Root().Resolve<ContentCatalog>().Mode(ArenaSnapshot.Mode).Xp).Budget(wave, false);
        Assert.AreEqual(expected, _earned);
        Assert.GreaterOrEqual(_shortest, .349f);
        Debug.Log($"AR22 replay={_label} wave={wave} count={_materialized} planned={_threat} actual={_spawnCost} " +
            $"xp={_earned}/{expected} gap={_shortest:F3} travel={travel:F2} outside={outOfReach:F2}");
        var next = Saved.Plan;
        string future = $"{next.Wave}/{next.Objective}/{next.Random.Spawn}/{Recipe(next)}";
        if (!Historical)
            future += $"/{next.Duration}/{string.Join("|", next.Bag)}/{string.Join("|", next.Arrivals.Select(a => a.Role))}";
        if (_restored && wave >= 10 && wave % 5 == 0 && plan.Bag.Count == 0)
        {
            // Historical control stops at the last four-card block. The subsequent
            // refill uses the new vocabulary from the saved Spawn cursor.
            using var hub = new DomainEventHub();
            var composer = new ArenaComposer(Root().Resolve<ContentCatalog>(), new SeededRandom(opening.Seed), hub);
            var expectedPlan = new ArenaWavePlan();
            composer.Restore(plan, expectedPlan);
            Assert.IsTrue(composer.TryNext(expectedPlan));
            Assert.AreEqual(6, next.Bag.Count);
            Assert.AreEqual(expectedPlan.Freeze().Arrivals, next.Arrivals);
            Assert.AreEqual(expectedPlan.Freeze().Random, next.Random);
        }
        else if (_restored)
            Assert.AreEqual(File.ReadAllText(Copy(wave, "future")), future);
        else
            File.WriteAllText(Copy(wave, "future"), future);
        Debug.Log($"AR21 {_label} {wave} {plan.Objective} peak={_peak} first={_first:F2} hit={_attack:F2} hurt={_hurt:F2} " +
            $"elapsed={State.Time - start:F2} tail={State.Time - start - last:F2} stalls={_stalls} times={times} " +
            $"xp={State.Level}/{State.Xp:R} kills={State.ArenaTotals.Kills} damage={State.ArenaTotals.Damage:R} " +
            $"due={State.ArenaTotals.BaseDue} next={next.Random.Spawn}");
    }

    private void CheckCampaign(int wave) =>
        CollectionAssert.AreEqual(File.ReadAllBytes(Copy(wave, "run.json")), File.ReadAllBytes(Live("run.json")));

    private IEnumerator InterruptMixed(int wave, string incident)
    {
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "paused replay");
        MixedBoundary(wave);
        string resources = Observed();
        if (incident == "warning")
        {
            Pause.Resume(PauseReason.Menu);
            yield return WaitFor(() => State.ArenaWarnings > 0, "live reservation");
            Assert.Zero(State.ArenaReleased);
        }
        else
        {
            yield return Arrival(wave, false);
            int ordinal = incident switch
            {
                "split" or "pulse" => 6,
                "pair" => 3,
                "summon" or "damaged" or "boss" => 1,
                _ => 2
            };
            yield return WaitFor(() => State.ArenaReleased >= ordinal, incident);
            Assert.IsTrue(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(ordinal), out var body));
            if (incident == "split")
            {
                Assert.AreEqual("enemy.brood", body.Spec.Id.Value);
                Ui.Enemies.ApplyGuardPiercingDamage(body.Id, 10000, State.Time, Ui.Combat);
                yield return null;
                Assert.IsTrue(body.BroodPending);
                Assert.GreaterOrEqual(State.EnemiesLeft, 3);
            }
            if (incident == "summon")
            {
                var summon = Ui.Enemies.SpawnSummon(new ContentId("enemy.frog"), State.PlayerPosition +
                    System.Numerics.Vector3.UnitX * 4);
                Assert.IsTrue(summon.IsSummon && !summon.IsElite);
            }
            if (incident is "damaged" or "boss")
            {
                Assert.AreEqual(incident == "damaged", body.IsElite);
                Ui.Enemies.ApplyGuardPiercingDamage(body.Id, 10, State.Time, Ui.Combat);
                Assert.IsTrue(body.IsAlive && body.Health.Current < body.Health.MaxHp.Value);
            }
            if (incident is "escort" or "leader" or "pair")
            {
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(State.ArenaEnemyId(1), out var leader));
                Assert.IsTrue(leader.IsElite && leader.IsAlive);
                Assert.AreEqual(incident == "pair", body.IsElite);
                if (incident != "pair")
                {
                    bool keepLeader = incident == "escort";
                    var victim = keepLeader ? body : leader;
                    Ui.Enemies.ApplyGuardPiercingDamage(victim.Id, 10000, State.Time, Ui.Combat);
                    yield return null;
                    Assert.IsTrue((keepLeader ? leader : body).IsAlive);
                    Assert.AreEqual(Saved.Totals.Kills + 1, State.ArenaTotals.Kills);
                }
            }
        }
        Pause.Pause(PauseReason.Menu);
        yield return null;
        CheckFiles(wave);
        Debug.Log($"AR22 interrupted={incident} wave={wave} released={State.ArenaReleased} " +
            $"warnings={State.ArenaWarnings} alive={Ui.Enemies.LivingCount()} kills={State.ArenaTotals.Kills}");
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "abandon combat");
        // Recreate Boot against the same live files. No fixture copy between reopens.
        CheckFiles(wave);
        _game = new ArenaJourney();
        yield return _game.Reopen(WatchMixed);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing, "reopened admission");
        MixedBoundary(wave);
        Assert.AreEqual(resources, Observed());
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator MixedDraw([ValueSource(nameof(MixedLabels))] string label)
    {
        _label = label;
        _path = "mix-" + label;
        _hero = label is "other" or "family" ? "beastmaster" : label == "repeat" ? "dervish" : "ranger";
        var hero = new ContentId("character." + _hero);
        // Preserve the original teaching controls. The seven-card refill
        // changes which seeds exercise the promoted pair and the Brood escort.
        int seed = label switch
        {
            "edges" => 24,
            "other" => 27,
            "pair" or "repeat" when !Historical => 7,
            "family" => 189,
            _ => 19
        };
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .1f;
        _pad = InputSystem.AddDevice<Gamepad>();
        string mode = Environment.GetEnvironmentVariable("SOULVAIL_AR17_PASS");
        if (label == "edges" && Historical)
            mode = null;
        _directory = mode is "write" or "read" ? Environment.GetEnvironmentVariable("AR17_DIR") :
            Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _restored = mode == "read";
        try
        {
            if (_restored)
            {
                yield return LoadBoot(PlayerProfile.Default);
                if (label == "edges")
                {
                    yield return ReplayEdges();
                    yield break;
                }
                int[] selection = Historical
                    ? label == "first" ? new[] { 6, 7, 8, 9, 10, 11, 12, 13 } : new[] { 9 }
                    : label switch
                    {
                        "first" => new[] { 7, 8, 10, 11 },
                        "other" => new[] { 8 },
                        "family" => new[] { 14 },
                        _ => new[] { 12 }
                    };
                foreach (int wave in selection)
                {
                    if (!Historical && wave != 10)
                        yield return PersistedRest(wave);
                    _game = new ArenaJourney();
                    foreach (var name in Slots)
                        File.Copy(Copy(wave, name), Live(name), true);
                    yield return _game.Reopen(WatchMixed);
                    if (Historical && label == "first")
                    {
                        if (wave == 6)
                        {
                            yield return InterruptMixed(wave, "warning");
                            yield return InterruptMixed(wave, "summon");
                        }
                        if (wave == 7)
                            yield return InterruptMixed(wave, "split");
                        if (wave == 8)
                            yield return InterruptMixed(wave, "pulse");
                        if (wave == 9)
                        {
                            yield return InterruptMixed(wave, "damaged");
                            yield return InterruptMixed(wave, "leader");
                            yield return InterruptMixed(wave, "escort");
                        }
                        if (wave == 10)
                            yield return InterruptMixed(wave, "boss");
                        if (wave == 13)
                            yield return InterruptMixed(wave, "pair");
                    }
                    if (!Historical && wave != 10)
                        yield return InterruptObjectives(wave);
                    yield return MixedCombat(wave);
                    yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
                    yield return WaitFor(MenuReady, "leave mixed replay");
                }
            }
            else
            {
                _game = new ArenaJourney();
                yield return _game.Begin(hero);
                yield return _game.Start(hero, seed, WatchMixed);
                int end = label == "edges" ? 10 : label is "repeat" or "pair" ? 12 : 14;
                for (int wave = 1; wave <= end; wave++)
                {
                    yield return MixedCombat(wave);
                    Player.Teleport(new Vector3(0, 0, -6));
                    if (wave == 4)
                    {
                        string key = _hero == "ranger" ? "ranger.marksman" : _hero == "beastmaster" ? "axe-master" : "bladedancer";
                        var path = Root().Resolve<ContentCatalog>().Path(new ContentId("path." + key));
                        _game.Run.ChoosePath(path.Id);
                    }
                }
                yield return WaitFor(() => State.ArenaWave == end + 1 && !_game.Writing, "continuation");
                Assert.IsTrue(_game.Ticker.FinishPractice(true));
                yield return _game.Acknowledged();
                Assert.AreEqual(500 + State.ArenaTotals.BaseDue, _game.Settle());
                yield return _game.Home(false);
                if (label == "edges")
                    yield return ReplayEdges();
            }
        }
        finally
        {
            if (mode is not ("write" or "read"))
            {
                foreach (string file in Directory.GetFiles(_directory))
                    File.Delete(file);
                Directory.Delete(_directory);
            }
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator MixedSkills([ValueSource(nameof(Paths))] string key)
    {
        _label = key;
        _path = key;
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .05f;
        _game = new ArenaJourney();
        var path = Root().Resolve<ContentCatalog>().Path(new ContentId("path." + key));
        _hero = path.CharacterId.Value.Substring("character.".Length);
        yield return _game.Begin(path.CharacterId);
        yield return _game.Start(path.CharacterId, 17, Observe);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu, "before first tell");
        _arrival = "injected";
        Ui.Read<RunState, LevelTracker>(State, "Progression", true).Grant(10000);
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => State.IsPathChoiceOpen && !_game.Writing, "level and tree synchronized");
        Pause.Pause(PauseReason.Menu);
        Develop(path);
        // Controlled pressure before the first wave can release. No forced damage
        // or modified health. These rentals have no objective ordinals.
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", BindingFlags.Instance | BindingFlags.NonPublic);
        EnemyAgent Rent(string name, float x, float z, bool elite = false)
        {
            var id = new ContentId("enemy." + name);
            var point = State.PlayerPosition + new System.Numerics.Vector3(x, 0, z);
            return (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[] { id, point, 0, 0, 26, elite, Growth(26) });
        }
        var front = Rent("bullfrog", 0, 3, true);
        Rent("shaman", -3, 5);
        Rent("jackal", 3, 5);
        Rent("scorpling", -2, 2);
        Ui.Combat.Targeter.Focus(front.Id);
        yield return null;
        VerifyBodies();
        FrameMixed("line");
        Pause.Resume(PauseReason.Menu);
        float start = State.Time;
        bool framed = false;
        while (State.Time < start + 3 && State.PlayerHp > 0)
        {
            if (State.Time > start + .1f && _action == null)
            {
                if (key == "axe-master")
                {
                    Cast("axe-master.axe-storm");
                    Cast("axe-master.whirling-axes");
                }
                else if (key == "bladedancer")
                    Cast("bladedancer.dancing-blades");
                else if (key == "packleader")
                    Cast("packleader.frenzy");
                else
                    for (int slot = 0; slot < State.ManualSlotCount && _action == null; slot++)
                        _game.Run.CastSkill(slot);
            }
            if (!framed && _action != null && State.Time >= start + .4f)
            {
                FrameMixed("cast");
                framed = true;
            }
            yield return null;
        }
        Debug.Log($"AR22 path={key} skill={_action} attacks={_attacks} dealt={State.ArenaTotals.Damage:R} hp={State.PlayerHp:R}");
        Assert.IsNotNull(_action, key);
        Assert.Greater(State.ArenaTotals.Damage, 0);
        Assert.Zero(State.ArenaTotals.Kills);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave pressure probe");
    }

    // Controlled rentals at the same distance and band, with live auto-fire and
    // no scripted damage or healing. Ordinal zero excludes both from the score.
    [UnityTest, Timeout(120000)]
    public IEnumerator MixedDuel([ValueSource(nameof(Promotions))] bool elite)
    {
        _hero = "ranger";
        _label = elite ? "promoted" : "ordinary";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .05f;
        _game = new ArenaJourney();
        var hero = new ContentId("character.ranger");
        yield return _game.Begin(hero);
        yield return _game.Start(hero, 21, Observe);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu, "before first tell");
        _arrival = "injected";
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", BindingFlags.Instance | BindingFlags.NonPublic);
        var point = State.PlayerPosition + System.Numerics.Vector3.UnitZ * 4;
        var id = new ContentId("enemy.bullfrog");
        var actor = (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[] { id, point, 0, 0, 16, elite, Growth(16) });
        float hp = actor.Health.Current;
        int target = actor.Id;
        Ui.Combat.Targeter.Focus(target);
        float start = State.Time, hurt = 0;
        _game.Scope.Resolve<DomainEventHub>().Subscribe<PlayerDamaged>(e => hurt += e.ToHp);
        Pause.Resume(PauseReason.Menu);
        bool frame = false;
        while (actor.Id == target && actor.IsAlive && State.Time < start + 20)
        {
            if (!frame && _attacks > 0)
            {
                FrameMixed("shot");
                frame = true;
            }
            yield return null;
        }
        Assert.IsTrue(frame);
        Assert.IsFalse(actor.Id == target && actor.IsAlive);
        Debug.Log($"AR22 duel elite={elite} hp={hp:F3} hitLoss={hurt:F2} attacks={_attacks} elapsed={State.Time - start:F2}");
        Assert.Zero(State.ArenaTotals.Kills);
        Assert.Zero(State.Xp);
        var summon = Ui.Enemies.SpawnSummon(new ContentId("enemy.shaman"), point);
        Assert.IsTrue(summon.IsSummon && !summon.IsElite);
        yield return null;
        yield return null;
        FrameMixed("summon");
        VerifyBodies();
        Assert.IsTrue(Ui.Enemies.Despawn(summon.Id));
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave duel probe");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator MixedPool()
    {
        _label = "pool";
        _hero = "ranger";
        _path = "pool";
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .1f;
        _game = new ArenaJourney();
        var hero = new ContentId("character.ranger");
        yield return _game.Begin(hero);
        yield return _game.Start(hero, 21, Observe);
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu, "before first tell");
        _arrival = "injected";
        PoolCycles();
        // Direct rentals in paused practice isolate the badge from combat timing.
        var spawn = typeof(EnemySystem).GetMethod("SpawnArrival", BindingFlags.Instance | BindingFlags.NonPublic);
        var actors = new EnemyAgent[4];
        for (int i = 0; i < actors.Length; i++)
        {
            var id = new ContentId(i < 2 ? "enemy.bullfrog" : "enemy.mossguard");
            var point = State.PlayerPosition + new System.Numerics.Vector3((i - 1.5f) * 3, 0, 3);
            actors[i] = (EnemyAgent)spawn.Invoke(Ui.Enemies, new object[] { id, point, i + 1, 0, 16, i % 2 == 1, Growth(16) });
        }
        yield return null;
        yield return null;
        foreach (var actor in actors)
        {
            Assert.IsTrue(Views.TryGet(actor.Id, out var view));
            Assert.AreEqual(actor.IsElite, view.HealthBar.EliteVisible);
        }
        foreach (int width in new[] { 1080, 1600 })
        {
            Camera.main.aspect = width / 720f;
            BondG5Tests.CapturePanel(Ui.InScene<SkillArc>(), $"mix-compare-{width}", State, true, widthOverride: width);
        }
        Camera.main.aspect = 16f / 9;
        foreach (var actor in actors)
            Ui.Enemies.Despawn(actor.Id);
        Assert.Zero(Views.Count);
        Assert.Zero(State.ArenaTotals.Kills);
        Assert.Zero(State.ArenaTotals.Damage);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
        yield return WaitFor(MenuReady, "leave pool probe");
    }

    private static readonly bool[] Promotions = { false, true };
    private static string[] MixedLabels => Environment.GetEnvironmentVariable("AR23_HISTORY") == "1"
        ? new[] { "first", "other", "repeat" }
        : new[] { "first", "other", "repeat", "pair", "family" };
}
#endif
