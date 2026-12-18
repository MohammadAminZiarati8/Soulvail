using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Composition;

public sealed class BondG9Tests
{
    private readonly ContentId _bond = new("path.soul-bond");
    private IObjectResolver _boot;
    private DomainEventHub _hub;
    private ContentCatalog _catalog;
    private CharacterDefinition _hero;

    [SetUp]
    public void SetUp()
    {
        _boot = Boot();
        _hub = new DomainEventHub();
        _catalog = _boot.Resolve<ContentCatalog>();
        _hero = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
    }

    [TearDown]
    public void TearDown()
    {
        _hub.Dispose();
        _boot.Dispose();
    }

    private static IEnumerable<TestCaseData> Ranks()
    {
        string[] names = { "deep-bond", "maul", "shared-blood", "challenge", "last-stand", "apex-form" };
        int[] gates = { 11, 11, 14, 14, 17, 20 };
        for (int i = 0; i < names.Length; ++i)
            for (int rank = 1; rank <= (i < 2 ? 4 : 3); ++rank)
                yield return new TestCaseData(i, names[i], gates[i], rank);
    }

    [TestCaseSource(nameof(Ranks))]
    public void Purchase(int slot, string name, int gate, int rank)
    {
        var row = _catalog.Path(_bond).Skills[slot];
        var id = new ContentId("skill.soul-bond." + name + (rank == 1 ? "" : "-" + rank));
        Assert.That(row.UnlockLevel, Is.EqualTo(gate));
        Assert.That(row.Ranks.Tier(rank), Is.EqualTo(new[] { id }));
        var below = StartRun(_catalog, _hub, _hero, gate - 1);
        below.ChoosePath(_bond);
        Assert.That(below.State.PathId, Is.EqualTo(gate == 11 ? default : _bond));
        Assert.That(below.State.IsNodeAvailable(id), Is.False);
        Assert.Throws(gate == 11 ? typeof(KeyNotFoundException) : typeof(InvalidOperationException),
            () => below.TakeNode(id));
        Assert.That(below.SkillPoints, Is.EqualTo(gate - 2));
        Assert.That(below.State.TakenNodeIds, Is.Empty);

        foreach (int balance in new[] { rank - 1, rank })
        {
            var run = StartRun(_catalog, _hub, _hero, gate, points: balance);
            Assert.That(run.State.IsPathChoiceOpen, Is.True);
            run.ChoosePath(_bond);
            Assert.That(run.State.PathId, Is.EqualTo(_bond));
            Assert.That(run.SkillPoints, Is.EqualTo(balance));
            for (int i = 1; i < rank; ++i)
            {
                Assert.Throws<InvalidOperationException>(() => run.TakeNode(id));
                run.TakeNode(row.Ranks.Tier(i)[0]);
            }
            Assert.That(run.State.IsNodeAvailable(id), Is.True);
            if (balance == rank)
                run.TakeNode(id);
            Assert.Throws<InvalidOperationException>(() => run.TakeNode(id));
            Assert.That(run.SkillPoints, Is.Zero);
            Assert.That(run.State.TakenNodeIds, Is.EqualTo(Enumerable.Range(1, balance).Select(i => row.Ranks.Tier(i)[0])));
        }
    }

    [TestCase("path.packleader")]
    [TestCase("path.axe-master")]
    [TestCase("path.soul-bond")]
    public void OnlyOnePathWithBaseAndAllTwentyPurchases(string path)
    {
        var run = StartRun(_catalog, _hub, _hero, 30);
        var chosen = new ContentId(path);
        var choices = new List<ContentId>();
        using var subscription = _hub.Subscribe<PathChosen>(evt => choices.Add(evt.PathId));
        Assert.That(run.State.PathCandidates.Select(id => id.Value),
            Is.EqualTo(new[] { "path.packleader", "path.axe-master", "path.soul-bond" }));
        Assert.That(_catalog.Characters.Where(c => c.PathIds.Contains(_bond)).Select(c => c.Id.Value),
            Is.EqualTo(new[] { _hero.Id }));
        var baseNode = new ContentId("skill.beastmaster.heavy-edge");
        run.TakeNode(baseNode);
        run.ChoosePath(chosen);
        var expected = new List<ContentId> { baseNode };
        foreach (var candidate in run.State.PathCandidates)
        {
            run.ChoosePath(candidate);
            foreach (var row in _catalog.Path(candidate).Skills)
            {
                for (int i = 1; i <= row.Ranks.TierCount; ++i)
                {
                    var id = row.Ranks.Tier(i)[0];
                    int points = run.SkillPoints;
                    if (candidate == chosen)
                    {
                        run.TakeNode(id);
                        expected.Add(id);
                        Assert.That(run.SkillPoints, Is.EqualTo(points - 1));
                        Assert.Throws<InvalidOperationException>(() => run.TakeNode(id));
                    }
                    else
                    {
                        Assert.Throws<KeyNotFoundException>(() => run.TakeNode(id));
                        Assert.That(run.SkillPoints, Is.EqualTo(points));
                    }
                    Assert.That(run.State.TakenNodeIds, Is.EqualTo(expected));
                }
            }
        }
        Assert.That(choices, Is.EqualTo(new[] { chosen }));
        Assert.That(run.State.PathId, Is.EqualTo(chosen));
        Assert.That(run.SkillPoints, Is.EqualTo(8));
    }
}
