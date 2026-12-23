using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BladedancerCampaignTests : DervishCampaignFixture
{
    private readonly ContentId _path = new("path.bladedancer");

    [UnityTest]
    public IEnumerator EarnAndSpendAcrossEveryGate([Values("mode.jungle", "mode.sunscar")] string place)
    {
        var mode = new ContentId(place);
        yield return _game.Boot(mode, _hero);
        yield return _game.Play();
        AssertEmpty();
        var rig = new DervishLookCheck(_game);
        var clears = new List<int>();
        var bosses = new List<ContentId>();
        int choices = 0, wins = 0, payouts = 0;
        using var chosen = _game.Hub.Subscribe<PathChosen>(_ => choices++);
        using var clear = _game.Hub.Subscribe<StageCleared>(e => clears.Add(e.Stage));
        using var finish = _game.Hub.Subscribe<ModeFinished>(_ => wins++);
        using var reward = _game.Hub.Subscribe<ShardsAwarded>(_ => payouts++);
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        var skills = _game.Catalog.Path(_path).Skills;
        // Advance the three base branches together. Reverse path priority on the second map.
        var order = new List<ContentId>();
        for (int tier = 1; tier <= 3; tier++)
            foreach (var branch in tree.Branches)
                order.Add(branch.Tier(tier)[0]);
        foreach (var skill in place == "mode.jungle" ? skills.AsEnumerable() : skills.Reverse())
            for (int tier = 1; tier <= skill.Ranks.TierCount; tier++)
                order.Add(skill.Ranks.Tier(tier)[0]);
        Assert.That(order.Distinct().Count(), Is.EqualTo(29));

        for (int stage = 1; stage <= 30; stage++)
        {
            Assert.That((State.ModeId, State.StageIndex), Is.EqualTo((mode, stage)));
            AssertClean();
            Assert.That(State.SkillPoints + State.TakenNodeCount, Is.EqualTo(State.Level - 1));
            if (stage == 1)
            {
                Assert.That(State.Level, Is.EqualTo(1));
                yield return Opening();
            }
            _game.Combat.Health.SetExternalInvulnerable(true);
            _game.Combat.Health.Heal(State.PlayerMaxHp);
            bool choosing = State.IsPathChoiceOpen;
            if (choosing)
            {
                Assert.That(State.Level, Is.GreaterThanOrEqualTo(11));
                _game.OpenTree();
                ChooseBladedancer();
                _game.CloseTree();
                _game.Resume();
            }
            while (State.SkillPoints > 0)
            {
                var node = order.First(id => State.IsNodeAvailable(id));
                Assert.That(State.Level, Is.GreaterThanOrEqualTo(State.UnlockLevelOf(node)));
                int points = State.SkillPoints;
                _game.Run.TakeNode(node);
                Assert.That(State.SkillPoints, Is.EqualTo(points - 1));
                Assert.That(State.IsNodeAvailable(node), Is.False);
                rig.CheckEquipment(State.PathId == _path);
            }
            Assert.That(State.TakenNodeCount, Is.EqualTo(State.Level - 1));
            if (State.Level >= 11)
                Assert.That(State.PathId, Is.EqualTo(_path));
            if (State.Level == 30)
            {
                Assert.That(State.IsTreeFull, Is.True);
                Assert.That(State.TakenNodeIds, Is.EquivalentTo(order));
                Assert.That(State.OwnedActiveCount, Is.EqualTo(4));
            }
            if (choosing)
            {
                yield return Film("choice", 24, close: true);
                rig.CheckLiveChoice();
            }
            if (stage % 5 == 0)
            {
                yield return _game.Until(() => Boss(stage) != null, $"spawn boss {stage}");
                bosses.Add(Boss(stage).Spec.Id);
                TestContext.WriteLine($"boss {stage} {bosses.Last()}");
            }
            TestContext.WriteLine($"{place} seed={State.Seed} stage={stage} level={State.Level} bought={State.TakenNodeCount}");
            if (stage == 10 || stage == 24 || stage == 30)
            {
                yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "spawn encounter");
                _game.MoveNear(_game.Enemies.Registry.Alive[0]);
                yield return Film($"stage{stage}", 120);
            }
            if (stage == 30)
                break;
            yield return ClearAndCheckDisk(stage + 1);
            Assert.That(clears.Count, Is.EqualTo(stage));
            var checkpoint = _game.Saved.Value;
            if (stage == 25)
            {
                Assert.That(checkpoint.TakenNodeIds.Count, Is.EqualTo(29));
                yield return Film("clear", 15);
            }
            yield return Cross(stage + 1, record: stage == 25 && Capturing);
            Assert.That(State.TakenNodeIds, Is.EqualTo(checkpoint.TakenNodeIds));
            Assert.That(State.SkillPoints, Is.EqualTo(checkpoint.PendingLevelUps));
            Assert.That(State.PathId == _path, Is.EqualTo(choices == 1));
        }
        Assert.That(clears, Is.EqualTo(Enumerable.Range(1, 29)));
        Assert.That(bosses, Has.Count.EqualTo(6));
        Assert.That(State.IsTreeFull, Is.True);
        yield return _game.ShortenEncounter(() => !_game.Run.IsRunning);
        yield return Results();
        Assert.That((choices, wins, payouts), Is.EqualTo((1, 1, 1)));
        var profile = _game.Disk.LoadProfile().GetAwaiter().GetResult().Value;
        Assert.That(profile.BestStage(mode), Is.EqualTo(31));
        Assert.That(profile.FinishedModeIds, Does.Contain(mode));
        Assert.That(profile.Shards, Is.Positive);
        yield return _game.Play();
        AssertEmpty();
        rig.Check(false);
        yield return Defeat();
        yield return _game.TestStart(1);
        AssertEmpty();
        rig.Check(false);
    }

    private IEnumerator Opening()
    {
        // No invulnerability, relocation, extra targets, XP, healing or injected damage.
        int releases = 0;
        using var stroke = _game.Hub.Subscribe<CrescentReleased>(e =>
        {
            if (e.Wave.Source == CrescentSource.Basic)
                releases++;
        });
        yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "first wave");
        float start = State.Time;
        yield return Film("opening", 120);
        TestContext.WriteLine($"unassisted {State.ModeId} seed={State.Seed} elapsed={State.Time - start:F3} " +
            $"HP={State.PlayerHp:F2} XP={State.Xp:F2} level={State.Level} releases={releases}");
        Assert.That(_game.Run.IsRunning, Is.True);
    }

    private IEnumerator Film(string name, int frames, bool close = false)
    {
        float step = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 30;
        var arc = _game.InScene<SkillArc>();
        for (int frame = 0; frame < frames; frame++)
        {
            yield return null;
            if (!Capturing)
                continue;
            string shot = $"B07a-{State.ModeId}-{name}-{frame:D3}";
            if (close)
                CaptureLook(shot, true);
            else
                BondG5Tests.Capture(arc, shot, State, frame != frames / 2);
        }
        Time.captureDeltaTime = step;
    }

    [UnityTest]
    public IEnumerator FullyRankedBossWarnings([Values(25, 30)] int stage)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Sunscar, _hero);
        yield return _game.TestStart(stage);
        _game.Combat.Health.SetExternalInvulnerable(true);
        var rig = new DervishLookCheck(_game);
        _game.OpenTree();
        ChooseBladedancer();
        Assert.That(_game.Catalog.TryGetTreeFor(_hero, out var tree), Is.True);
        foreach (var branch in tree.Branches.Concat(_game.Catalog.Path(_path).Skills.Select(s => s.Ranks)))
            _game.Learn(branch, branch.TierCount, () => rig.CheckEquipment(true));
        Assert.That(State.IsTreeFull, Is.True);
        _game.CloseTree();
        _game.Resume();
        TestContext.WriteLine($"Test Start stage={stage} seed={State.Seed}");
        var casts = new HashSet<ContentId>();
        using var cast = _game.Hub.Subscribe<SkillCast>(e => casts.Add(e.SkillId));
        yield return ObserveWarnings(stage, true);
        TestContext.WriteLine($"Auto casts: {string.Join(",", casts)}");
        Assert.That(casts, Is.Not.Empty);
    }

    [UnityTest]
    public IEnumerator RangerAfterBladedancer([Values("marksman", "skirmisher", "echo-archer")] string name)
    {
        yield return _game.Boot(AxeMasterCampaignDriver.Jungle, _hero);
        yield return _game.TestStart(25);
        _game.OpenTree();
        ChooseBladedancer();
        _game.CloseTree();
        _game.Resume();
        yield return Defeat();

        var ranger = new ContentId("character.ranger");
        _game.SelectHero(ranger);
        yield return _game.TestStart(24);
        _game.Combat.Health.SetExternalInvulnerable(true);
        var path = new ContentId("path.ranger." + name);
        Assert.That(State.PathCandidates, Does.Contain(path));
        var volley = new ContentId("skill.ranger.volley");
        _game.Run.TakeNode(volley);
        _game.Run.ChoosePath(path);
        var rank = _game.Catalog.Path(path).Skills[0].Ranks.Tier(1)[0];
        _game.Run.TakeNode(rank);
        Assert.That(State.PathId, Is.EqualTo(path));
        var player = _game.Resolve<PlayerView>();
        Assert.That(player.GetComponentInChildren<RangerAnimatorView>(), Is.Not.Null);
        Assert.That(player.GetComponentInChildren<DervishAnimatorView>(), Is.Null);
        bool basic = false, fan = false, rolled = false;
        using var fired = _game.Hub.Subscribe<ProjectileFired>(e =>
        {
            if (e.SpecId != ranger || e.ShotOrigin != ShotOrigin.Ranger)
                return;
            basic |= !e.IsVolley;
            fan |= e.IsVolley;
        });
        using var roll = _game.Hub.Subscribe<ChargeStarted>(_ => rolled = true);
        yield return _game.Until(() => _game.Enemies.Registry.AliveCount > 0, "spawn Ranger targets");
        var target = _game.Enemies.Registry.Alive[0];
        target.Health.MaxHp.Base = 10000;
        target.Health.Heal(10000);
        _game.MoveNear(target);
        Time.captureDeltaTime = 1f / 30;
        var arc = _game.InScene<SkillArc>();
        for (int i = 0; i < 360 && !fan; i++)
        {
            yield return null;
            if (Capturing && name == "marksman")
                BondG5Tests.Capture(arc, $"B07a-ranger-{i:D3}", State, true);
        }
        Assert.That(basic && fan, Is.True, $"Ranger basic={basic}, Volley={fan}");
        _game.Run.MovementSkill();
        yield return Film(name, 24);
        Assert.That(rolled, Is.True);
        Time.captureDeltaTime = 0.1f;
        yield return _game.ShortenEncounter(() => _game.Saved.Value.StageIndex == 25);
        var writer = _game.Resolve<SaveWriter>();
        yield return _game.Until(() => !writer.IsWriting, "flush Ranger checkpoint");
        yield return _game.QuitAndContinue(25, () =>
        {
            var disk = _game.Disk.LoadRun().GetAwaiter().GetResult().Value;
            Assert.That(disk.CharacterId, Is.EqualTo(ranger));
            Assert.That(disk.StageIndex, Is.EqualTo(25));
            Assert.That(disk.TakenNodeIds, Is.EqualTo(new[] { volley, rank }));
        });
        Assert.That(State.PathId, Is.EqualTo(path));
        Assert.That(State.VolleyEvery, Is.Positive);
        Assert.That(_game.Resolve<PlayerView>().GetComponentInChildren<PathLookView>().Look, Is.Not.Null);
    }
}
