using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Stage;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

[TestFixture]
[Category("AxeMasterCatalog")]
public sealed class AxeMasterPathTests
{
    private static readonly ContentId AxeMaster = new("path.axe-master");
    private static readonly ContentId Packleader = new("path.packleader");
    private static readonly ContentId LongArc = new("skill.axe-master.long-arc");
    private static CharacterDefinition Beastmaster => Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");

    [Test]
    public void Boot_DiscoversBeastmastersSecondPathAndAllTwentyRanks()
    {
        using IObjectResolver boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var icons = boot.Resolve<SkillIconBook>();
        var asset = Load<PathDefinition>("Data/Paths/AxeMaster.asset");
        var packleader = Load<PathDefinition>("Data/Paths/Packleader.asset");
        Assert.That(Beastmaster.PathSlots, Is.EqualTo(new[] { packleader, asset, Load<PathDefinition>("Data/Paths/SoulBond.asset") }));
        Assert.That(asset.Look, Is.SameAs(Load<PathLook>("Data/Paths/AxeMasterLook.asset")));

        PathSpec path = catalog.Path(AxeMaster);
        Assert.That(path.CharacterId, Is.EqualTo(new ContentId("character.beastmaster")));
        Assert.That(path.NameKey.Key, Is.EqualTo("path.axe-master.name"));
        Assert.That(path.DescriptionKey.Key, Is.EqualTo("path.axe-master.description"));
        CharacterSpec hero = catalog.Character(path.CharacterId);
        Assert.That(hero.PathOpensAtLevel, Is.EqualTo(11));
        Assert.That(hero.PathIds, Is.EqualTo(new[] { Packleader, AxeMaster, new ContentId("path.soul-bond") }));
        Assert.That(catalog.Characters.Where(c => c.PathIds.Contains(AxeMaster)), Is.EqualTo(new[] { hero }));
        Assert.That(catalog.Skills.Count, Is.EqualTo(183));

        var rows = new[]
        {
            ("LongArc", "long-arc", 11, 4, SkillKind.Passive),
            ("Hurl", "hurl", 11, 4, SkillKind.Active),
            ("Splitter", "splitter", 14, 3, SkillKind.Passive),
            ("BattleRhythm", "battle-rhythm", 14, 3, SkillKind.Passive),
            ("WhirlingAxes", "whirling-axes", 17, 3, SkillKind.Active),
            ("AxeStorm", "axe-storm", 20, 3, SkillKind.Active)
        };
        Assert.That(path.Skills.Count, Is.EqualTo(rows.Length));
        Assert.That(path.NodeCount, Is.EqualTo(20));
        for (int i = 0; i < rows.Length; i++)
        {
            var (file, slug, gate, count, kind) = rows[i];
            PathSkillSpec row = path.Skills[i];
            Assert.That(row.UnlockLevel, Is.EqualTo(gate), slug);
            Assert.That(row.Ranks.TierCount, Is.EqualTo(count), slug);
            ContentId parent = default;
            for (int rank = 1; rank <= count; rank++)
            {
                string suffix = rank == 1 ? "" : rank.ToString();
                var definition = Load<SkillDefinition>($"Data/Skills/AxeMaster/{file}{suffix}.asset");
                var id = new ContentId($"skill.axe-master.{slug}" + (rank == 1 ? "" : "-" + suffix));
                Assert.That(asset.Skills[i].Ranks[rank - 1], Is.SameAs(definition));
                Assert.That(row.Ranks.Tier(rank), Is.EqualTo(new[] { id }));
                SkillSpec skill = catalog.Skill(id);
                Assert.That(skill.Kind, Is.EqualTo(rank == 1 ? kind : SkillKind.Upgrade), id.Value);
                Assert.That(skill.ParentId, Is.EqualTo(parent), id.Value);
                Assert.That(definition.Icon, Is.Not.Null, id.Value);
                Assert.That(icons.For(id), Is.SameAs(definition.Icon), id.Value);
                parent = id;
            }
        }
    }

    [Test]
    public void LevelTen_PreviewLocksRanksAndRefusesConfirmationAndPurchase()
    {
        using IObjectResolver boot = Boot();
        using var hub = new DomainEventHub();
        using var pause = new RunPause();
        RunSession session = StartRun(boot.Resolve<ContentCatalog>(), hub, Beastmaster, level: 10);
        GameObject screen = OpenTree(boot, session, pause);
        try
        {
            var cards = screen.GetComponentInChildren<PathCardsView>();
            cards.Card(0).onClick.Invoke();
            cards.Card(1).onClick.Invoke();
            Assert.That(cards.Card(1).GetComponentsInChildren<TMP_Text>().Select(label => label.text), Does.Contain("Lv 11"));
            Assert.That(cards.ChooseEnabled, Is.False);
            cards.Confirm();
            session.ChoosePath(AxeMaster);

            var cells = screen.GetComponentsInChildren<TreeNodeButton>()
                .Where(cell => cell.Node.Value.StartsWith("skill.axe-master.", System.StringComparison.Ordinal)).ToArray();
            Assert.That(cells.Length, Is.EqualTo(6));
            Assert.That(cells.All(cell => cell.State == NodeState.Locked && !cell.IsTakeable), Is.True);
            Tap(cells.Single(cell => cell.Node == LongArc), "_button");
            var detail = screen.GetComponentInChildren<TreeDetailCard>();
            Assert.That(detail.LearnInteractable, Is.False);
            Tap(detail, "_learn");
            Assert.That(session.State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(session.State.TreeNodeCount, Is.EqualTo(9));
            Assert.That(session.State.TakenNodeCount, Is.Zero);
            Assert.That(session.SkillPoints, Is.EqualTo(9));
        }
        finally
        {
            Object.DestroyImmediate(screen);
        }
    }

    [TestCase("mode.jungle", 10)]
    [TestCase("mode.sunscar", 0)]
    public void LevelEleven_ChooseIsFreeAndExclusiveAndAppliesLookBeforeLearning(string mode, int points)
    {
        using IObjectResolver boot = Boot();
        using var hub = new DomainEventHub();
        using var pause = new RunPause();
        RunSession session = StartRun(boot.Resolve<ContentCatalog>(), hub, Beastmaster, 11, mode, points);
        GameObject screen = OpenTree(boot, session, pause);
        GameObject body = Object.Instantiate(Beastmaster.ToLook().Body);
        try
        {
            var view = body.GetComponent<PathLookView>();
            view.Construct(hub, session, null);
            var cards = screen.GetComponentInChildren<PathCardsView>();
            cards.Card(1).onClick.Invoke();
            Assert.That(session.State.PathId, Is.EqualTo(default(ContentId)));
            Assert.That(view.Look, Is.Null);
            Assert.That(cards.ChooseEnabled, Is.True);
            cards.Confirm();
            Assert.That(session.State.PathId, Is.EqualTo(AxeMaster));
            Assert.That(session.State.IsPathChoiceOpen, Is.False);
            Assert.That(session.SkillPoints, Is.EqualTo(points));
            Assert.That(session.State.TakenNodeCount, Is.Zero);
            Assert.That(session.State.TreeNodeCount, Is.EqualTo(29));
            Assert.That(session.State.IsNodeAvailable(new ContentId("skill.beastmaster.heavy-edge")), Is.True);
            Assert.That(cards.gameObject.activeSelf, Is.False);
            var block = screen.GetComponentInChildren<TreeBlockView>();
            Assert.That(block.GetComponentsInChildren<TMP_Text>().Select(label => label.text), Does.Contain("Axe Master"));
            Assert.That(view.Look, Is.SameAs(Load<PathLook>("Data/Paths/AxeMasterLook.asset")));
            Assert.That(view.Look.HasAxeEdge, Is.True);
            Assert.That(view.Look.PetMaterials, Is.Empty);
            session.ChoosePath(Packleader);
            Assert.That(session.State.PathId, Is.EqualTo(AxeMaster));

            var cell = block.GetComponentsInChildren<TreeNodeButton>().Single(button => button.Node == LongArc);
            Tap(cell, "_button");
            var detail = screen.GetComponentInChildren<TreeDetailCard>();
            Assert.That(detail.LearnInteractable, Is.EqualTo(points > 0));
            if (points > 0)
            {
                Tap(detail, "_learn");
                Assert.That(session.State.TakenNodeIds, Is.EqualTo(new[] { LongArc }));
                Assert.That(cell.FilledPips, Is.EqualTo(1));
            }
        }
        finally
        {
            Object.DestroyImmediate(body);
            Object.DestroyImmediate(screen);
        }
    }

    [Test]
    public void LearnedStorm_ActivatesInCombatAndKeepsTheOriginalHound()
    {
        using IObjectResolver boot = Boot();
        using var hub = new DomainEventHub();
        RunSession session = StartRun(boot.Resolve<ContentCatalog>(), hub, Beastmaster, level: 20);
        var storm = new ContentId("skill.axe-master.axe-storm");
        session.ChoosePath(AxeMaster);
        session.TakeNode(storm);

        // The campaign holds axe casts until the arrival beat ends.
        session.Tick(new WorldSnapshot(64)
        {
            Dt = StageFlow.ArrivalTime,
            SpawnPoints = new[] { System.Numerics.Vector3.UnitZ * 10f }
        });
        session.CastSkillNow(storm);
        Assert.That(session.State.AxeStorm.Active, Is.True);
        Assert.That(session.State.AxeStorm.Until, Is.EqualTo(session.State.Time + 6f));
        Assert.That(session.State.PetHealthFraction(1), Is.Not.Null);
        Assert.That(session.State.PetHealthFraction(2), Is.Null);
    }

    private static void Tap(Component owner, string field)
    {
        using var serialized = new SerializedObject(owner);
        var button = (Button)serialized.FindProperty(field).objectReferenceValue;
        button.onClick.Invoke();
    }
}
