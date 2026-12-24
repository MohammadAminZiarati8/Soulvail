using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using VContainer;
using static Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Composition;

public sealed class BondG10Tests
{
    private readonly ContentId _hero = new("character.beastmaster");
    private readonly ContentId _bond = new("path.soul-bond");
    private string _directory;
    private LocalJsonSaveStore _disk;

    [SetUp]
    public void SetUp()
    {
        _directory = TemporaryDirectory();
        _disk = new LocalJsonSaveStore(_directory);
        _disk.SaveProfile(PlayerProfile.Default.WithUnlocked(new[] { _hero })).GetAwaiter().GetResult();
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [TestCase(-1, false)]
    [TestCase(0, false)]
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(3, false)]
    [TestCase(4, false)]
    [TestCase(5, false)]
    [TestCase(0, true)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(4, true)]
    [TestCase(5, true)]
    public void DeriveFromPurchasesOnly(int row, bool max)
    {
        using var boot = Boot();
        var path = boot.Resolve<ContentCatalog>().Path(_bond);
        var initial = Snapshot(_hero, 30, 29);
        ContentId[] purchases;
        using (var scope = ResumeScope(boot, initial))
        {
            var run = scope.Resolve<RunSession>();
            Start(run, initial);
            run.TakeNode(new ContentId("skill.beastmaster.heavy-edge"));
            run.ChoosePath(_bond);
            Assert.That(run.State.PathId, Is.EqualTo(_bond));
            if (row >= 0)
            {
                var branch = path.Skills[row].Ranks;
                int count = max ? branch.TierCount : 1;
                for (int i = 1; i <= count; ++i)
                    run.TakeNode(branch.Tier(i)[0]);
            }
            purchases = run.State.TakenNodeIds.ToArray();
            using var capture = scope.Resolve<DomainEventHub>().Subscribe<RunSnapshotTaken>(evt =>
                _disk.SaveRun(evt.Snapshot).GetAwaiter().GetResult());
            scope.Resolve<RunRecorder>().Take(run.State, 2);
            run.End();
        }
        CheckReplay(boot, purchases, new ContentId[6], row >= 0, row == 0 && max);
    }

    [TestCase(4)]
    [TestCase(6)]
    public void DiskSlotsKeepHolesAndOrder(int length)
    {
        using var boot = Boot();
        var path = boot.Resolve<ContentCatalog>().Path(_bond);
        var ranks = path.Skills.SelectMany(s => Enumerable.Range(1, s.Ranks.TierCount)
            .Select(i => s.Ranks.Tier(i).Single())).ToArray();
        var slots = new ContentId[6];
        slots[1] = new ContentId("skill.soul-bond.maul");
        slots[length - 1] = new ContentId("skill.soul-bond.apex-form");
        _disk.SaveRun(Snapshot(_hero, 30, 9, ranks, slots, stage: 2)).GetAwaiter().GetResult();
        // The DTO pads four to six on construction. Exercise the actual old wire shape.
        var file = Path.Combine(_directory, LocalJsonSaveStore.RunFileName);
        string json = File.ReadAllText(file);
        int start = json.IndexOf('[', json.IndexOf("\"manualSkillIds\"", StringComparison.Ordinal));
        int end = json.IndexOf(']', start);
        string wire = string.Join(",", slots.Take(length).Select(id => "\"" + id.Value + "\""));
        File.WriteAllText(file, json.Substring(0, start + 1) + wire + json.Substring(end));
        CheckReplay(boot, ranks, slots, true, true);
    }

    private void CheckReplay(IObjectResolver boot, ContentId[] taken, ContentId[] slots, bool ranked, bool dire)
    {
        string profile = Path.Combine(_directory, LocalJsonSaveStore.ProfileFileName);
        byte[] before = File.ReadAllBytes(profile);
        Assert.That(_disk.LoadProfile().GetAwaiter().GetResult().Value.Version, Is.EqualTo(6));
        for (int attempt = 0; attempt < 3; ++attempt)
        {
            var loaded = _disk.LoadRun().GetAwaiter().GetResult().Value;
            Assert.That(loaded.Version, Is.EqualTo(8));
            Assert.That(loaded.StageIndex, Is.EqualTo(2));
            Assert.That(loaded.TakenNodeIds, Is.EqualTo(taken));
            Assert.That(loaded.ManualSkillIds, Is.EqualTo(slots));
            using var scope = ResumeScope(boot, loaded);
            var run = scope.Resolve<RunSession>();
            var hub = scope.Resolve<DomainEventHub>();
            int changes = 0;
            int starts = 0;
            using var choice = hub.Subscribe<PathChosen>(_ => ++changes);
            using var form = hub.Subscribe<HoundFormChanged>(_ => ++changes);
            using var ride = hub.Subscribe<RideChanged>(_ => ++changes);
            using var started = hub.Subscribe<RunStarted>(_ =>
            {
                ++starts;
                Assert.That(run.State.TakenNodeIds, Is.EqualTo(taken));
                Assert.That(run.State.ManualSkillIds, Is.EqualTo(slots));
            });
            Start(run, loaded);
            try
            {
                var state = run.State;
                Assert.That(starts, Is.EqualTo(1));
                Assert.That(changes, Is.Zero);
                Assert.That(state.PathId, Is.EqualTo(ranked ? _bond : default));
                Assert.That(state.IsPathChoiceOpen, Is.EqualTo(!ranked));
                Assert.That(state.SkillPoints, Is.EqualTo(29 - taken.Length));
                Assert.That(state.RidePhase, Is.EqualTo(RidePhase.OnFoot));
                Assert.That(state.ApexRemaining, Is.Zero);
                Assert.That(state.IsRideDashing || state.CanChangeRide, Is.False);
                Assert.That(state.InFlightAxes.Length, Is.Zero);
                Assert.That(state.AxesInHand, Is.EqualTo(2));
                Assert.That(state.StatusCount, Is.Zero);
                Assert.That(state.PetHealthFraction(1), Is.EqualTo(1f));
                var pose = state.ReadPetPose(1);
                Assert.That(pose.Bond.FormId.Value, Is.EqualTo(dire ? "hound.dire" : "hound.wild"));
                Assert.That(pose.RescueProgress, Is.Zero);
                for (int i = 0; i < state.OwnedActiveCount; ++i)
                {
                    Assert.That(state.IsSkillReady(i), Is.True);
                    Assert.That(state.IsAutoCast(state.SkillIdAt(i)), Is.EqualTo(!slots.Contains(state.SkillIdAt(i))));
                }
                if (taken.Length == 20)
                {
                    Assert.That(state.OwnedActiveCount, Is.EqualTo(3));
                    Assert.That(Enumerable.Range(0, 3).Select(state.SkillCooldownSeconds), Is.EqualTo(new[] { 8f, 11f, 30f }));
                }
            }
            finally
            {
                run.End();
            }
        }
        Assert.That(File.ReadAllBytes(profile), Is.EqualTo(before));
    }
}
