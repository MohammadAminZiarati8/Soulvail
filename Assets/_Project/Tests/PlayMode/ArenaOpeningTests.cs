#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using VContainer;
using static Soulvail.Tests.PlayMode.BootSmokeTests;

namespace Soulvail.Tests.PlayMode;

/// <summary>Replay disposable files under a new Boot, optionally in a second Editor process.</summary>
[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed partial class ArenaOpeningTests
{
    private static readonly string[] Heroes = { "ranger", "beastmaster", "dervish" };
    private static readonly string[] Slots = { "profile.json", "run.json", "arena.json" };
    private ArenaJourney _game;
    private Gamepad _pad;
    private string _hero, _directory;
    private float _scale, _capture, _warning;
    private int _attacks, _skills;
    private string _marker, _arrival;
    private RunState State => _game.State;
    private AxeMasterCampaignDriver Ui => _game.Controls;
    private RunPause Pause => _game.Scope.Resolve<RunPause>();
    private PlayerView Player => _game.Scope.Resolve<PlayerView>();
    private ArenaSnapshot Saved => Root().Resolve<SavedArena>().Value;
    private static string Live(string name) => Path.Combine(Application.persistentDataPath, name);
    private string Copy(int wave, string name) => Path.Combine(_directory, $"{_path ?? _hero}-{wave}-{name}");

    private void Observe()
    {
        var hub = _game.Scope.Resolve<DomainEventHub>();
        hub.Subscribe<ArenaWaveStarted>(e =>
        {
            _marker = _arrival = null;
            _attacks = _skills = 0;
            _action = null;
            Pause.Pause(PauseReason.Menu);
        });
        hub.Subscribe<ArenaWarning>(e =>
        {
            if (e.Ordinal == 1 && e.Progress == 0)
            {
                _marker = e.Position.ToString();
                _warning = State.Time;
            }
        });
        hub.Subscribe<EnemySpawned>(e =>
        {
            if (_arrival != null)
                return;
            _arrival = e.SpecId.Value + " " + e.Position;
            Assert.GreaterOrEqual(State.Time - _warning, State.ArenaWave % 5 == 0 ? 1.399f : .999f);
            if (State.ArenaWave % 5 == 0)
            {
                bool dune = State.ArenaArrivals[0].Id.Value == "boss.duneclaw";
                Assert.AreEqual(dune ? "enemy.duneclaw" : "enemy.croaker", e.SpecId.Value);
                Assert.IsTrue(Ui.Enemies.Registry.TryGet(e.Id, out var boss));
                Assert.AreEqual(dune ? 1000 : 864, boss.Health.Current);
            }
        });
        hub.Subscribe<PlayerAttacked>(_ => _attacks++);
        hub.Subscribe<CrescentStarted>(_ => _attacks++);
        hub.Subscribe<SkillCast>(e =>
        {
            if (!e.WasAuto && e.SkillId == State.ManualSlotAt(0))
                _skills++;
            if (!e.WasAuto && _path != null)
                _action ??= e.SkillId.Value;
        });
        hub.Subscribe<RunSnapshotTaken>(_ => Assert.Fail("Campaign write during Arena"));
    }

    private void Shot(string label, Component panel = null)
    {
        if (_path == null && (_hero == "ranger" || State.ArenaWave == 6 && label == "action"))
            BondG5Tests.CapturePanel(panel ?? Ui.InScene<SkillArc>(), $"{_hero}-{State.ArenaWave}-{label}", State, true);
    }

    private void CheckFiles(int wave)
    {
        foreach (var name in Slots)
            CollectionAssert.AreEqual(File.ReadAllBytes(Copy(wave, name)), File.ReadAllBytes(Live(name)), name);
        Assert.IsTrue(Saved.Matches(Root().Resolve<ISaveStore>().LoadArena().Result.Value));
        Assert.AreEqual(500, Root().Resolve<ProfileStore>().Current.Shards);
    }

    private void CheckOpening(int wave, string pass)
    {
        var slot = Saved;
        var b = slot.Build;
        Assert.AreEqual(ArenaPhase.Opening, slot.Phase);
        Assert.AreEqual((wave, wave - 1, 3, wave == 6 ? 1 : 0, wave == 6 ? 50L : (wave - 1) * 5L),
            (slot.Totals.Reached, slot.Totals.Cleared, slot.Totals.PreviousBest, slot.Totals.Bosses, slot.Totals.BaseDue));
        Assert.AreEqual(wave * 2, slot.Stamp.Revision);
        Assert.AreEqual(slot.Totals, State.ArenaTotals);
        Assert.AreEqual((b.Level, b.Xp, b.Pending, b.PathId, b.Hp, b.Shield),
            (State.Level, State.Xp, State.SkillPoints, State.PathId, State.PlayerHp, State.PlayerShield));
        Assert.AreEqual(_path == null ? new[] { 1, 3, 5, 8, 11, 13 }[wave - 1] : 30, b.Level);
        Assert.AreEqual(b.Taken, State.TakenNodeIds);
        Assert.AreEqual(b.Manual, State.ManualSkillIds);
        foreach (var id in b.Equipped)
            Assert.AreEqual(!b.Manual.Contains(id), State.IsAutoCast(id));
        if (wave > 1 && _path == null)
            Assert.AreEqual(1, State.ManualSlotCount);
        Assert.AreEqual(b.SimulatedTime.Value, State.Time);
        Assert.AreEqual((float)b.CombatSeconds.Value, State.ArenaCombatSeconds);
        Assert.AreEqual(slot.Plan.Random, _game.Scope.Resolve<IRandom>().Capture());
        Assert.AreEqual(slot.Plan.Arrivals, State.ArenaArrivals.ToArray());
        Assert.AreEqual(slot.Plan.Signatures, State.FreezeArenaPlan().Signatures);
        Assert.AreEqual(slot.Plan.FloorId, _game.Scope.Resolve<ArenaPool>().Active.Id);
        Assert.AreEqual(1, State.StageIndex);
        Assert.AreEqual((b.Position.X, b.Position.Y), (Player.Position.x, Player.Position.z));
        Assert.AreEqual((b.Position.X, b.Position.Y), (State.PlayerPosition.X, State.PlayerPosition.Z));
        Assert.AreEqual((State.PlayerVelocity.X, State.PlayerVelocity.Z), (Player.Velocity.x, Player.Velocity.z));
        if (wave == 6)
            Assert.Positive(State.MovementSkillCooldownFraction);
        if (!Ui.Combat.Charge.IsActive && !State.IsGliding && State.RidePhase == RidePhase.OnFoot)
            Assert.AreEqual((b.Velocity.X, b.Velocity.Y), (Player.Velocity.x, Player.Velocity.z));
        if (State.IsRideDashing)
        {
            Assert.AreEqual(System.Numerics.Vector2.Zero, b.Velocity);
            Assert.AreEqual((float)b.Carry.Single(row => row.Name == "dashVelocity.z").Value, Player.Velocity.z);
            Assert.AreEqual((float)b.Carry.Single(row => row.Name == "dashVelocity.x").Value, Player.Velocity.x);
        }
        var facing = Ui.Combat.Charge.IsActive && !State.IsGliding ? Ui.Combat.Charge.Direction : b.Facing;
        Assert.AreEqual(facing.X, Player.transform.forward.x, .001f);
        Assert.AreEqual(facing.Y, Player.transform.forward.z, .001f);
        Assert.IsFalse(Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar").IsShown);
        var views = _game.Scope.Resolve<BossViews>();
        Assert.AreEqual((0, 0, 0, 0, 0), (views.BeatCount, views.FissureCount,
            views.LaneCount, views.ShockwaveCount, views.TongueCount));
        Assert.AreEqual((0, 0, 0, 0, -1), (State.ArenaWarnings, State.ArenaReleased,
            Ui.Enemies.Registry.AliveCount, State.InFlightProjectiles, Ui.Combat.Targeter.CurrentTargetId));
        Assert.IsNull(_marker);
        Assert.IsNull(_arrival);
        var r = slot.Plan.Random;
        var probe = new SeededRandom(slot.Seed);
        probe.Restore(r);
        string facts = $"{State.PlayerMaxHp:R} {probe.Spawn.NextInt(0, 1000000)} {probe.Misc.NextFloat():R}";
        if (pass == "original")
            File.WriteAllText(Copy(wave, "probe"), facts);
        else
            Assert.AreEqual(File.ReadAllText(Copy(wave, "probe")), facts);
        Debug.Log($"AR17 {_hero} {pass} wave={wave} r={slot.Stamp.Revision} hp={b.Hp:R} max/next={facts} " +
            $"xp={b.Xp:R} points={b.Pending} path={b.PathId} pos={b.Position} time={State.Time:R} " +
            $"streams={r.Spawn}/{r.Offers}/{r.Affixes}/{r.Drops}/{r.Misc}");
        CheckFiles(wave);
    }

    private EnemyAgent FirstBody()
    {
        foreach (var body in Ui.Enemies.Registry.Alive)
            if (body.IsAlive)
                return body;
        return null;
    }

    private IEnumerator Arrival(int wave, bool original)
    {
        Pause.Resume(PauseReason.Menu);
        yield return WaitFor(() => _marker != null, "exact warning");
        Assert.Zero(State.ArenaReleased);
        if (!original && wave == 5)
            Shot("warning");
        yield return WaitFor(() => _arrival != null, "first body");
        string facts = _marker + " / " + _arrival;
        if (original)
            File.WriteAllText(Copy(wave, "arrival"), facts);
        else
            Assert.AreEqual(File.ReadAllText(Copy(wave, "arrival")), facts);
        Debug.Log($"AR17 {_hero} original={original} wave={wave} first={facts}");
        if (wave == 5)
        {
            Assert.IsTrue(Ui.Read<HudPresenter, BossBarView>(Ui.InScene<HudPresenter>(), "_bossBar").IsShown);
            if (!original)
                Shot("boss");
        }
    }

    private IEnumerator Record(ContentId hero)
    {
        yield return _game.Begin(hero);
        yield return _game.Start(hero, 17, Observe);
        _game.Scope.Resolve<DomainEventHub>().Subscribe<ArenaRestStarted>(_ => Pause.Pause(PauseReason.Menu));
        var catalog = Root().Resolve<ContentCatalog>();
        catalog.TryGetTreeFor(hero, out var tree);
        for (int wave = 1; wave <= 6; wave++)
        {
            yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing && State.ArenaWave == wave, "opening before warning");
            Camera.main.aspect = 16f / 9;
            if (wave is 1 or 4 or 5 or 6)
            {
                foreach (var name in Slots)
                    File.Copy(Live(name), Copy(wave, name), true);
                CheckOpening(wave, "original");
                yield return null;
                Shot("original");
                yield return Arrival(wave, true);
            }
            else
                Pause.Resume(PauseReason.Menu);
            if (wave == 6)
                yield break;
            if (wave == 5)
            {
                Ui.Combat.ApplyDamage(42, State.Time);
                Ui.Enemies.ApplyDamage(FirstBody().Id, 73, State.Time, Ui.Combat);
                yield return null;
                Assert.Less(State.ArenaBossHealth, 1);
                Shot("damaged");
                CheckFiles(wave);
            }
            float deadline = State.Time + 30;
            while (State.ArenaPhase != ArenaRunPhase.Rest && State.Time < deadline)
            {
                var body = FirstBody();
                if (body != null)
                    Ui.Enemies.ApplyDamage(body.Id, 10000, State.Time, Ui.Combat);
                yield return null;
            }
            if (_game.Writing)
                yield return _game.Acknowledged();
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            if (wave is 3 or 5)
            {
                foreach (var name in Slots)
                    File.Copy(Live(name), Copy(-wave, name), true);
                Assert.AreEqual(ArenaPhase.Rest, Saved.Phase);
                Assert.AreEqual(State.ArenaBossRecovery, Saved.Recovered);
                Assert.AreEqual(Saved.Build.Hp, State.PlayerHp);
                File.WriteAllText(Copy(-wave, "probe"), Observed());
            }
            Pause.Resume(PauseReason.Menu);
            if (wave == 3)
            {
                var branch = tree.Branches[1];
                for (int tier = 1; tier <= branch.TierCount && State.ManualSlotCount == 0; tier++)
                {
                    var id = _hero == "dervish" ? new ContentId("skill.dervish.crosswind") : branch.Tier(tier)[0];
                    _game.Run.TakeNode(id);
                    if (State.OwnedActiveCount > 0 || State.VolleyEvery > 0)
                        _game.Run.SetAutoCast(id, false);
                }
                Assert.AreEqual(1, State.ManualSlotCount);
                InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.right });
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(_pad, new GamepadState());
            }
            if (wave == 4)
            {
                _game.Run.ChoosePath(State.PathCandidates[0]);
                Shot("preview");
            }
            if (wave == 5)
            {
                Assert.AreEqual(6, State.ArenaRestRemaining);
                Assert.AreEqual(State.PlayerMaxHp * .15f, State.ArenaBossRecovery, .001f);
                var skill = catalog.Path(State.PathId).Skills[0].Ranks;
                _game.Run.TakeNode(skill.Tier(1)[0]);
                Assert.AreEqual(Saved.Build.Taken.Count + 1, State.TakenNodeCount);
                Debug.Log($"AR17 {_hero} recovered={State.ArenaBossRecovery:R} hp={State.PlayerHp:R}");
                Shot("recovery");
                yield return WaitFor(() => State.ArenaRestRemaining < (_hero == "beastmaster" ? 5.3f : 1.4f), "post-boss spend");
                _game.Run.MovementSkill();
            }
        }
    }

    private IEnumerator Act(int wave)
    {
        // Pounce requires a marked target 3–6 m from the Hound. Supply
        // the mark before it closes to melee, then use the real slot.
        if (wave == 5 && _hero == "beastmaster")
        {
            Assert.IsTrue(Ui.Enemies.Mark(FirstBody().Id, 5));
            float until = State.Time + 3;
            while (_skills == 0 && State.Time < until)
            {
                _game.Run.CastSkill(0);
                yield return null;
            }
            Assert.Positive(_skills, "Pounce on marked Croaker");
        }
        var start = Player.Position;
        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = Vector2.left });
        yield return WaitFor(() => Vector3.Distance(start, Player.Position) > .15f, "first movement");
        yield return WaitFor(() => State.MovementSkillReadyCharges > 0, "movement recharge");
        int charges = State.MovementSkillReadyCharges;
        _game.Run.MovementSkill();
        yield return WaitFor(() => State.MovementSkillReadyCharges < charges, "movement skill");
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        var deadline = State.Time + 12;
        while ((_attacks == 0 || State.ArenaTotals.Damage <= Saved.Totals.Damage ||
                wave == 5 && _skills == 0) && State.Time < deadline)
        {
            var enemy = FirstBody();
            if (enemy != null)
            {
                var point = enemy.Position.ToUnity();
                var inward = point.sqrMagnitude < 1 ? Vector3.back : -point.normalized;
                Player.Teleport(point + inward * 2f);
            }
            if (State.ManualSlotCount > 0)
                _game.Run.CastSkill(0);
            yield return null;
        }
        Assert.Positive(_attacks);
        Assert.Greater(State.ArenaTotals.Damage, Saved.Totals.Damage);
        if (wave == 5)
            Assert.Positive(_skills, "restored Manual cast");
        Shot("action");
        if (wave == 4)
        {
            Root().Resolve<ContentCatalog>().TryGetTreeFor(State.CharacterId, out var tree);
            _game.Run.TakeNode(tree.Branches.First(branch => State.IsNodeAvailable(branch.Tier(1)[0])).Tier(1)[0]);
            Assert.AreEqual(Saved.Build.Taken.Count + 1, State.TakenNodeCount);
            var victim = FirstBody();
            if (victim != null)
                Ui.Enemies.ApplyDamage(victim.Id, 10000, State.Time, Ui.Combat);
            yield return null;
            Assert.Greater(State.ArenaTotals.Kills, Saved.Totals.Kills);
        }
        Debug.Log($"AR17 {_hero} wave={wave} attacks={_attacks} skills={_skills} damage={State.ArenaTotals.Damage:R}");
        CheckFiles(wave);
    }

    private IEnumerator Replay()
    {
        foreach (int wave in new[] { 1, 4, 5, 6 })
        {
            Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
            foreach (var name in Slots)
                File.Copy(Copy(wave, name), Live(name), true);
            for (int pass = 0; pass < 2; pass++)
            {
                _game = new ArenaJourney();
                yield return _game.Reopen(Observe);
                Camera.main.aspect = 16f / 9;
                _game.Ticker.Start();
                CheckOpening(wave, pass == 0 ? "reopen" : "repeat");
                yield return null;
                if (pass == 0)
                    Shot("restored");
                yield return Arrival(wave, false);
                if (pass == 0)
                    yield return Act(wave);
                CheckFiles(wave);
                if (pass == 1 && wave == 6)
                {
                    Ui.OpenTree();
                    yield return null;
                    Shot("tree", Ui.InScene<TreeViewPresenter>());
                    Ui.CloseTree();
                    Assert.IsTrue(_game.Ticker.FinishPractice(true));
                    yield return _game.Acknowledged();
                    Assert.AreEqual(550, _game.Settle());
                    yield return _game.Home(true);
                    yield return _game.ContinueCampaign();
                    yield break;
                }
                var old = _game.Scope.Resolve<DomainEventHub>();
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "leave live opening");
                Assert.Throws<ObjectDisposedException>(() => old.Subscribe<ArenaWarning>(_ => { }));
                CheckFiles(wave);
            }
        }
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator Restart([ValueSource(nameof(Heroes))] string hero)
    {
        _path = null;
        _hero = hero;
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .1f;
        _pad = InputSystem.AddDevice<Gamepad>();
        _game = new ArenaJourney();
        string pass = Environment.GetEnvironmentVariable("SOULVAIL_AR17_PASS");
        _directory = pass is "write" or "read" ? Environment.GetEnvironmentVariable("AR17_DIR") :
            Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        try
        {
            if (pass == "read")
                yield return LoadBoot(PlayerProfile.Default);
            if (pass != "read")
            {
                yield return Record(new ContentId("character." + hero));
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "leave continuous run");
            }
            if (pass != "write")
            {
                yield return RestartsAtRest();
                if (hero == "ranger")
                {
                    yield return AlternateCampaign("mode.jungle", 19001);
                    yield return AlternateCampaign("mode.sunscar", 19002);
                }
                yield return Replay();
            }
        }
        finally
        {
            if (pass is not ("write" or "read"))
            {
                foreach (string file in Directory.GetFiles(_directory))
                    File.Delete(file);
                Directory.Delete(_directory);
            }
        }
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.captureDeltaTime = _capture;
        if (_pad != null)
            InputSystem.RemoveDevice(_pad);
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        File.Delete(Live(LocalJsonSaveStore.ArenaFileName));
        yield return RestoreMenu(_scale);
        yield return RestartRoot();
        yield return WaitFor(MenuReady, "restore boot");
    }
}
#endif
