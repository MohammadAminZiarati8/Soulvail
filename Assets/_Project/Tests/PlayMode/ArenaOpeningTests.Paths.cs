#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Progression;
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

public sealed partial class ArenaOpeningTests
{
    private static readonly string[] Paths =
    {
        "ranger.marksman", "ranger.skirmisher", "ranger.echo-archer",
        "packleader", "axe-master", "soul-bond", "bladedancer"
    };

    private string _path, _action;
    private PetSystem Pets => Ui.Read<RunState, PetSystem>(State, "Pets", true);
    private void Cast(string name) => _game.Run.CastSkillNow(new ContentId("skill." + name));

    private void Develop(PathSpec path)
    {
        _game.Run.ChoosePath(path.Id);
        Root().Resolve<ContentCatalog>().TryGetTreeFor(State.CharacterId, out var tree);
        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
            for (int tier = 1; tier <= branch.TierCount; tier++)
                _game.Run.TakeNode(branch.Tier(tier)[0]);
        Assert.AreEqual(29, State.TakenNodeCount);
        if (State.VolleyEvery > 0)
            _game.Run.SetAutoCast(new ContentId("skill.ranger.volley"), false);
        for (int i = 0; i < State.OwnedActiveCount; i++)
            _game.Run.SetAutoCast(State.SkillIdAt(i), false);
    }

    private IEnumerator WritePath(PathSpec path)
    {
        yield return _game.Begin(path.CharacterId);
        yield return _game.Start(path.CharacterId, 17, Observe);
        bool prepared = false;
        for (int wave = 1; wave <= 4; wave++)
        {
            yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing && State.ArenaWave == wave, "paused admission");
            Pause.Resume(PauseReason.Menu);
            float limit = State.Time + 40;
            while (State.ArenaPhase != ArenaRunPhase.Rest && State.Time < limit)
            {
                var body = FirstBody();
                if (body != null)
                {
                    if (wave == 4 && _path == "bladedancer" && !prepared)
                    {
                        // One controlled durable target for real crescent hits. Never save a modified enemy.
                        prepared = true;
                        body.Health.MaxHp.Base = 1000;
                        body.Health.Heal(1000);
                        var origin = Player.Position;
                        var target = body.Position.ToUnity();
                        Player.Teleport(target - target.normalized * 2);
                        while (State.TranceRemaining == 0 && body.IsAlive && State.Time < limit)
                            yield return null;
                        Assert.Positive(State.TranceRemaining);
                        Player.Teleport(origin);
                    }
                    if (wave == 4 && State.EnemiesLeft == 1 && _path is "ranger.echo-archer" or "bladedancer")
                    {
                        var point = body.Position.ToUnity();
                        Player.Teleport(point - point.normalized * 2);
                        yield return null;
                        Cast(_hero == "ranger" ? "echo-archer.mirror-image" : "bladedancer.dancing-blades");
                        for (int i = 0; i < 12 && body.IsAlive; i++)
                            yield return null;
                    }
                    if (body.IsAlive)
                        Ui.Enemies.ApplyDamage(body.Id, 10000, State.Time, Ui.Combat);
                }
                yield return null;
            }
            if (_game.Writing)
                yield return _game.Acknowledged();
            Assert.AreEqual(ArenaRunPhase.Rest, State.ArenaPhase);
            if (wave == 3)
            {
                Ui.Read<RunState, LevelTracker>(State, "Progression", true).Grant(10000);
                yield return null;
                Develop(path);
            }
        }

        Ui.Combat.ApplyDamage(18, State.Time);
        if (_path == "ranger.marksman")
            Ui.Combat.SteadyAim.OnLoose();
        if (_hero == "ranger")
            for (int i = 0; i < State.VolleyEvery && !State.IsVolleyReady; i++)
                Ui.Combat.Volley.Loose();
        if (_path == "soul-bond")
        {
            Cast("soul-bond.apex-form");
            Assert.IsTrue(_game.Run.SetRide(true));
        }
        yield return WaitFor(() => State.ArenaRestRemaining <= .7f, "late rest");
        if (_path == "bladedancer")
            _game.Run.MovementSkill();
        if (_path == "ranger.skirmisher")
        {
            Cast("skirmisher.storm-run");
            _game.Run.MovementSkill();
        }
        if (_path == "axe-master")
        {
            Cast("axe-master.axe-storm");
            Cast("axe-master.whirling-axes");
        }
        if (_path == "packleader")
        {
            Cast("packleader.frenzy");
            Cast("packleader.hawk");
            Pets.ApplyDamage(Pets.Pets[1].Id, 10000, State.Time, 0);
        }
        yield return WaitFor(() => State.ArenaRestRemaining <= .15f, "last rest steps");
        if (_hero == "beastmaster")
            Pets.ApplyDamage(1, 12, State.Time, 0);
        if (_path is not ("bladedancer" or "ranger.marksman"))
            _game.Run.MovementSkill();
        yield return WaitFor(() => Pause.Holder == PauseReason.Menu && !_game.Writing && State.ArenaWave == 5, "developed opening");
        foreach (var name in Slots)
            File.Copy(Live(name), Copy(5, name), true);
    }

    private string Observed()
    {
        var r = _game.Scope.Resolve<IRandom>();
        var next = new SeededRandom(r.Seed);
        next.Restore(r.Capture());
        var skills = string.Join("|", Enumerable.Range(0, State.OwnedActiveCount)
            .Select(i => $"{State.SkillIdAt(i)}={State.SkillCooldownFraction(i):R}"));
        string pets = "";
        if (_hero == "beastmaster")
        {
            var views = _game.Scope.Resolve<PetViews>();
            Assert.AreEqual(Pets.Pets.Length, views.Active.Count);
            foreach (var pet in Pets.Pets)
            {
                var v = views.Active.Single(view => view.Id == pet.Id);
                Assert.Less(Vector3.Distance(v.transform.position, pet.Position.ToUnity()), .01f);
                pets += $"{pet.Kind}/{pet.Id}/{pet.State}/{pet.Health.Current:R}/{pet.MaxHp.Value:R}/" +
                    $"{pet.RescueProgress:R}/{pet.Position}/{Pets.IsFrenzied(pet.Id, State.Time)}|";
            }
        }
        string shades = string.Join("|", Ui.Read<RunSession, ShadeSystem>(_game.Run, "_shades").Standing.ToArray()
            .Select(s => $"{s.Kind}/{s.Position}/{s.ExpiresAt:R}"));
        return $"weapon={Ui.Combat.Weapon.Damage.Value:R}/{Ui.Combat.Weapon.FireRate.Value:R} " +
            $"movement={State.MovementSkillReadyCharges}/{State.MovementSkillMaxCharges}/{State.MovementSkillCooldownFraction:R} " +
            $"immune={Ui.Combat.Health.IsInvulnerable} shield={State.PlayerGrantedShield:R} skills={skills} " +
            $"volley={State.VolleyShotsTowardNext}/{State.IsVolleyReady} shades={shades} pets={pets} " +
            $"ride={State.RidePhase}/{State.IsRideDashing}/{State.ApexRemaining:R} axes={State.AxesInHand}/{State.AxeStorm.Active} " +
            $"flow={State.FlowPoints}/{State.TranceRemaining}/{State.Orbit.Count} " +
            $"next={next.Spawn.NextFloat():R}/{next.Offers.NextFloat():R}/{next.Affixes.NextFloat():R}/{next.Drops.NextFloat():R}/{next.Misc.NextFloat():R}";
    }

    private void Frame(string label, Component panel = null) =>
        BondG5Tests.CapturePanel(panel ?? Ui.InScene<SkillArc>(), $"{_path}-{label}", State, true);

    private IEnumerator InspectPath(int pass)
    {
        Camera.main.aspect = 16f / 9;
        _game.Ticker.Start();
        CheckOpening(5, pass == 0 ? "original" : "reopen");
        Assert.AreEqual("path." + _path, State.PathId.Value);
        Assert.Greater(Saved.Build.Carry.Count, 0);
        if (_path == "bladedancer")
            Assert.Positive(State.TranceRemaining);
        Assert.IsNull(_action);
        Assert.Zero(_attacks);
        var facts = Observed();
        if (pass == 0)
            File.WriteAllText(Copy(5, "facts"), facts);
        else
            Assert.AreEqual(File.ReadAllText(Copy(5, "facts")), facts);
        Debug.Log($"AR18 {_path} pass={pass} {facts}");
        yield return null;
        if (pass != 2)
            Frame(pass == 0 ? "continuous" : "restored");
        if (pass == 2)
            yield break;
        yield return Arrival(5, pass == 0);
        var start = Player.Position;
        InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = start.x < -10 ? Vector2.right : Vector2.left });
        yield return WaitFor(() => Vector3.Distance(start, Player.Position) > .05f, "walk");
        InputSystem.QueueStateEvent(_pad, new GamepadState());
        var until = State.Time + 8;
        while ((_attacks == 0 || _action == null) && State.Time < until && FirstBody() != null)
        {
            var point = FirstBody().Position.ToUnity();
            Player.Teleport(point + Vector3.back * 2);
            for (int slot = 0; slot < State.ManualSlotCount && _action == null; slot++)
                _game.Run.CastSkill(slot);
            yield return null;
        }
        Assert.IsNotNull(_action, _path);
        Assert.Positive(_attacks, _path);
        Assert.IsFalse(Ui.Combat.Charge.IsInvulnerable);
        Assert.IsFalse(State.IsRideDashing);
        if (_path == "ranger.marksman")
            Assert.IsFalse(State.IsVolleyReady);
        if (_path == "bladedancer")
        {
            // Crosswind starts crescents too. Only a basic release spends Trance.
            int releases = (int)Saved.Build.Carry.Single(row => row.Name == "trance").Value;
            while (State.TranceRemaining == releases && State.Time < until && FirstBody() != null)
            {
                Player.Teleport(FirstBody().Position.ToUnity() + Vector3.back * 2);
                yield return null;
            }
            Assert.Less(State.TranceRemaining, Saved.Build.Carry.Single(row => row.Name == "trance").Value);
        }
        if (_path == "axe-master")
            Assert.IsFalse(State.WhirlingAxes.IsActive);
        if (_path == "soul-bond")
            Assert.AreEqual(RidePhase.OnFoot, State.RidePhase);
        if (pass == 0)
            File.WriteAllText(Copy(5, "skill"), _action);
        else
        {
            Assert.AreEqual(File.ReadAllText(Copy(5, "skill")), _action);
            Frame("action");
            Ui.OpenTree();
            yield return null;
            Frame("tree", Ui.InScene<TreeViewPresenter>());
            Ui.CloseTree();
        }
        Debug.Log($"AR18 {_path} pass={pass} walk attacks={_attacks} skill={_action} time={State.Time:R}");
        CheckFiles(5);
    }

    [UnityTest, Timeout(360000)]
    public IEnumerator PathRestart([ValueSource(nameof(Paths))] string key)
    {
        _path = key;
        _hero = key.StartsWith("ranger.", StringComparison.Ordinal) ? "ranger" :
            key == "bladedancer" ? "dervish" : "beastmaster";
        Assert.IsTrue(Directory.Exists(Live(SaveShelter.FolderName)));
        _scale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.captureDeltaTime = .1f;
        _pad = InputSystem.AddDevice<Gamepad>();
        string mode = Environment.GetEnvironmentVariable("SOULVAIL_AR17_PASS");
        _directory = mode is "write" or "read" ? Environment.GetEnvironmentVariable("AR17_DIR") :
            Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        try
        {
            if (mode == "read")
                yield return LoadBoot(PlayerProfile.Default);
            for (int pass = mode == "read" ? 1 : 0; pass <= (mode == "write" ? 0 : 2); pass++)
            {
                _game = new ArenaJourney();
                if (pass == 0)
                    yield return WritePath(Root().Resolve<ContentCatalog>().Path(new ContentId("path." + key)));
                else
                {
                    if (pass == 1)
                        foreach (var name in Slots)
                            File.Copy(Copy(5, name), Live(name), true);
                    yield return _game.Reopen(Observe);
                }
                yield return InspectPath(pass);
                var old = _game.Scope.Resolve<DomainEventHub>();
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneLoader.Menu);
                yield return WaitFor(MenuReady, "leave path opening");
                Assert.Throws<ObjectDisposedException>(() => old.Subscribe<ArenaWarning>(_ => { }));
                CheckFiles(5);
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
}
#endif
