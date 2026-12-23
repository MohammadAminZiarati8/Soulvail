using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Soulvail.Tests.PlayMode;

public abstract class DervishCampaignFixture
{
    private protected readonly ContentId _hero = new("character.dervish");
    private protected readonly ContentId _wind = new("skill.dervish.crosswind");
    private protected AxeMasterCampaignDriver _game;
    private float _scale, _step, _volume;
    private protected RunState State => _game.State;

    [SetUp]
    public void SetUp()
    {
        _scale = Time.timeScale;
        _step = Time.captureDeltaTime;
        _volume = AudioListener.volume;
        AudioListener.volume = 0f;
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0.1f;
        _game = new AxeMasterCampaignDriver();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        AudioListener.volume = _volume;
        Time.captureDeltaTime = _step;
        yield return BootSmokeTests.RestoreMenu(_scale);
    }

    private protected void CaptureLook(string name, bool sequence = false)
    {
        if (!Capturing)
            return;
        var arc = _game.InScene<SkillArc>();
        if (!sequence)
            BondG5Tests.Capture(arc, name + "-Run", State);
        var player = _game.Resolve<PlayerView>();
        var body = player.GetComponentInChildren<PathLookView>().transform;
        var camera = Camera.main;
        float fov = camera.fieldOfView;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        try
        {
            camera.fieldOfView = fov * 0.3f;
            camera.transform.rotation = Quaternion.Euler(16, body.eulerAngles.y + 160, 0);
            camera.transform.position = player.Position + Vector3.up * 0.95f - camera.transform.forward * 10f;
            BondG5Tests.Capture(arc, name, State, sequence);
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
        }
    }

    private protected static bool Capturing => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE"));

    private protected void ChooseBladedancer()
    {
        var cards = _game.InScene<PathCardsView>();
        _game.Click(cards.Card(0), "preview Bladedancer");
        _game.Click(_game.Read<PathCardsView, Button>(cards, "_choose"), "choose Bladedancer");
        Assert.That(State.PathId.Value, Is.EqualTo("path.bladedancer"));
    }

    // Compare at Clear and again in Menu before the next RunScope writes on startup.
    private protected void CheckDisk(RunSnapshot expected)
    {
        var disk = _game.Disk.LoadRun().GetAwaiter().GetResult().Value;
        Assert.That(disk.WrittenAt, Is.EqualTo(_game.Saved.Value.WrittenAt));
        Assert.That(disk.Version, Is.EqualTo(8));
        Assert.That(disk.Random, Is.EqualTo(_game.Saved.Value.Random));
        Assert.That(disk.Level, Is.EqualTo(expected.Level));
        Assert.That(disk.Xp, Is.EqualTo(expected.Xp).Within(0.001f));
        Assert.That(disk.PendingLevelUps, Is.EqualTo(expected.PendingLevelUps));
        Assert.That(disk.RunTime, Is.EqualTo(expected.RunTime).Within(0.001f));
        Assert.That(disk.StageIndex, Is.EqualTo(expected.StageIndex));
        Assert.That(disk.ModeId, Is.EqualTo(expected.ModeId));
        Assert.That(disk.CharacterId, Is.EqualTo(_hero));
        Assert.That(disk.Seed, Is.EqualTo(expected.Seed));
        Assert.That(disk.Random, Is.EqualTo(expected.Random));
        Assert.That(disk.TakenNodeIds, Is.EqualTo(expected.TakenNodeIds));
        Assert.That(disk.ManualSkillIds, Is.EqualTo(expected.ManualSkillIds));
        Assert.That(disk.PlayerHp, Is.EqualTo(expected.PlayerHp).Within(0.001f));
        Assert.That(disk.PlayerShield, Is.EqualTo(expected.PlayerShield));
        Assert.That(disk.Economy, Is.EqualTo(expected.Economy));
        Assert.That(disk.BanishedNodeIds, Is.EqualTo(expected.BanishedNodeIds));
        Assert.That(disk.PactedNodeIds, Is.EqualTo(expected.PactedNodeIds));
        Assert.That(disk.OrdealIds, Is.EqualTo(expected.OrdealIds));
        if (Capturing)
        {
            string folder = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
            string source = System.IO.Path.Combine(Application.persistentDataPath, LocalJsonSaveStore.RunFileName);
            System.IO.File.Copy(source, System.IO.Path.Combine(folder, $"{disk.ModeId}-{disk.WrittenAt.Ticks}.json"), true);
        }
    }

    private protected IEnumerator Defeat()
    {
        int deaths = 0, payouts = 0;
        using var death = _game.Hub.Subscribe<PlayerDied>(_ => deaths++);
        using var reward = _game.Hub.Subscribe<ShardsAwarded>(_ => payouts++);
        _game.Combat.Health.SetExternalInvulnerable(false);
        _game.Combat.ApplyPulse(99999f, State.Time);
        yield return Results();
        Assert.That(deaths, Is.EqualTo(1));
        Assert.That(payouts, Is.EqualTo(1));
    }

    private protected IEnumerator Results()
    {
        var results = _game.InScene<RunEndPresenter>();
        yield return _game.Until(() => !_game.Run.IsRunning && results.IsShown, "show results");
        Assert.That(_game.Saved.IsPresent, Is.False);
        Assert.That(_game.Disk.LoadRun().GetAwaiter().GetResult().Status, Is.EqualTo(SaveStatus.Missing));
        if (Capturing)
            BondG5Tests.CapturePanel(results, $"B07a-{State.ModeId}-results-{State.StageIndex}", State, true);
        yield return _game.Home();
    }

    private protected EnemyAgent Boss(int stage)
    {
        Assert.That(_game.Catalog.Mode(State.ModeId).TryGetBossFor(stage, out var boss), Is.True);
        var body = _game.Catalog.Boss(boss).EnemySpecId;
        foreach (var agent in _game.Enemies.Registry.Alive)
            if (agent.IsAlive && agent.Spec.Id == body)
                return agent;
        return null;
    }

    private protected IEnumerator ClearAndCheckDisk(int next)
    {
        var writes = new List<RunSnapshot>();
        using var saved = _game.Hub.Subscribe<RunSnapshotTaken>(e => writes.Add(e.Snapshot));
        yield return _game.ShortenEncounter(() => writes.Count > 0);
        var writer = _game.Resolve<SaveWriter>();
        yield return _game.Until(() => !writer.IsWriting, "flush checkpoint before leaving");
        AssertClean();
        var expected = writes.Single();
        Assert.That(expected.StageIndex, Is.EqualTo(next));
        Assert.That(expected.TakenNodeIds, Is.EqualTo(State.TakenNodeIds));
        Assert.That(expected.ManualSkillIds, Is.EqualTo(State.ManualSkillIds));
        CheckDisk(expected);
    }

    private protected IEnumerator Cross(int next, bool record = false)
    {
        var motion = _game.InScene<ChargeMotion>();
        yield return _game.Until(() => !motion.IsActive, "finish knockback");
        _game.MoveToGate();
        int frame = 0;
        yield return _game.Until(() =>
        {
            if (record)
                BondG5Tests.Capture(_game.InScene<SkillArc>(), $"B07a-{State.ModeId}-gate-{frame++:D3}", State, true);
            return State.StageIndex == next;
        }, $"cross into {next}");
    }

    private protected void AssertEmpty()
    {
        AssertClean();
        Assert.That(State.TakenNodeIds, Is.Empty);
        Assert.That(State.OwnedActiveCount, Is.Zero);
        Assert.That(State.ManualSkillIds.All(id => id == default), Is.True);
    }

    private protected void AssertClean()
    {
        Assert.That(State.PathCandidates, Is.EqualTo(new[] { new ContentId("path.bladedancer") }));
        Assert.That(State.FlowPoints, Is.Zero);
        Assert.That(State.TranceRemaining, Is.Zero);
        Assert.That(State.PerfectRhythmStacks, Is.Zero);
        Assert.That(State.Orbit.Count, Is.Zero);
        Assert.That(State.HasGlideProtection, Is.False);
        Assert.That(State.WindBarrierRemaining, Is.Zero);
        Assert.That(State.PlayerGrantedShield, Is.Zero);
        Assert.That(State.InFlightCrescents.IsEmpty && State.InFlightFinales.IsEmpty, Is.True);
        Assert.That(State.IsGliding || _game.Combat.Targeter.HasFocus, Is.False);
    }

    private protected IEnumerator ObserveWarnings(int stage, bool ranked)
    {
        var seen = new HashSet<string>();
        var pending = new Queue<string>();
        void Mark(string pose)
        {
            if (seen.Add(pose))
                pending.Enqueue(pose);
        }
        using var matriarch = _game.Hub.Subscribe<MatriarchFlightChanged>(e => Mark(e.Airborne ? "air" : "land"));
        using var tell = _game.Hub.Subscribe<MatriarchArmed>(e => Mark(e.Move.ToString()));
        using var king = _game.Hub.Subscribe<BuriedKingStateChanged>(e => Mark(e.Pose.ToString()));
        yield return _game.Until(() => Boss(stage) != null, "spawn Sunscar boss");
        var boss = Boss(stage);
        var hero = _game.Resolve<PlayerView>();
        Vector3 start = hero.Position;
        Vector3 origin = new(boss.Position.X, start.y, boss.Position.Z);
        Vector3 inward = (start - origin).normalized;
        Time.captureDeltaTime = 1f / 30;
        string[] required = stage == 25 ? new[] { "air", "land" } :
            new[] { "LungeTravel", "Returning", "SpinActive" };
        hero.Teleport(origin + inward * (stage == 25 ? 4f : 6f));
        bool crossed = false;
        int slow = 0;
        string shot = "";
        for (int frame = 0; frame < 1200 && boss.IsAlive; frame++)
        {
            yield return null;
            if (pending.Count != 0)
            {
                shot = pending.Dequeue();
                if (!ranked)
                    Capture(shot);
                slow = 3;
            }
            else if (slow > 0)
            {
                if (!ranked)
                    Capture(shot + "-" + slow);
                slow--;
            }
            if (ranked && Capturing)
                BondG5Tests.Capture(_game.InScene<SkillArc>(), $"B07a-boss{stage}-{frame:D4}", State, true);
            Time.captureDeltaTime = slow == 0 ? 1f / 30 : 1f / 120;
            if (required.All(seen.Contains) && slow == 0)
                break;
            if (stage == 25 && seen.Contains("air") && !seen.Contains("FeatherRain"))
                hero.Teleport(origin + inward * 6f);
            if (stage == 30 && seen.Contains("LungeRecovery") && !seen.Contains("CastTell"))
                hero.Teleport(start);
            if (!crossed && (stage == 25 ? frame > 60 : seen.Contains("Returning")))
            {
                crossed = true;
                _game.Enemies.ApplyDamage(boss.Id, boss.Health.MaxHp.Value * 0.4f, State.Time, _game.Combat);
            }
            if (stage == 25 && seen.Contains("FeatherRain") && !seen.Contains("land"))
                foreach (var add in _game.Enemies.Registry.Alive.ToArray())
                    if (add.Id != boss.Id)
                        _game.Enemies.ApplyDamage(add.Id, add.Health.MaxHp.Value * 2f, State.Time, _game.Combat);
        }
        TestContext.WriteLine($"stage={stage} seen={string.Join(",", seen)}");
        Assert.That(seen, Is.SupersetOf(required));
    }

    private protected void Capture(string name) =>
        BondG5Tests.Capture(_game.InScene<SkillArc>(), $"D11-{State.ModeId}-{State.StageIndex}-{name}", State, true);
}
