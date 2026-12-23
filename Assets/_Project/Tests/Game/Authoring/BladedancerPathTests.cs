using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Game.Authoring;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

public sealed class BladedancerPathTests
{
    [Test]
    public void Boot_DiscoversAllRanksOnceInDisplayOrderWithLocalisedChanges()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var definition = Load<CharacterDefinition>("Data/Characters/Dervish.asset");
        var asset = Load<PathDefinition>("Data/Paths/Bladedancer.asset");
        var hero = catalog.Character(new ContentId("character.dervish"));
        var path = catalog.Path(new ContentId("path.bladedancer"));
        Assert.That(definition.PathSlots, Is.EqualTo(new[] { asset, null, null }));
        Assert.That(asset.Look, Is.SameAs(Load<PathLook>("Data/Paths/BladedancerLook.asset")));
        Assert.That(hero.PathOpensAtLevel, Is.EqualTo(11));
        Assert.That(hero.PathIds, Is.EqualTo(new[] { path.Id }));
        Assert.That(path.CharacterId, Is.EqualTo(hero.Id));
        Assert.That(catalog.Characters.Where(c => c.PathIds.Contains(path.Id)), Is.EqualTo(new[] { hero }));
        Assert.That(path.NodeCount, Is.EqualTo(20));
        Assert.That(catalog.Skills.Count(s => s.Id.Value.StartsWith("skill.bladedancer.", System.StringComparison.Ordinal)), Is.EqualTo(20));

        var english = Load<LocalizationTable>("Data/Localisation/English.asset").ToDictionary();
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset").ToDictionary();
        string Text(LocKey key, string expected)
        {
            Assert.That(key.Key, Is.EqualTo(expected));
            Assert.That(english[key], Is.Not.Empty);
            Assert.That(pseudo[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(english[key])), expected);
            return english[key];
        }

        Assert.That(Text(path.NameKey, "path.bladedancer.name"), Is.EqualTo("Bladedancer"));
        Text(path.DescriptionKey, "path.bladedancer.description");
        var rows = new[]
        {
            ("Blade Mastery", 11, 4, SkillKind.Passive),
            ("Fan of Blades", FanOfBlades.UnlockLevel, FanOfBlades.MaxRank, SkillKind.Active),
            ("Razor Dance", 14, 3, SkillKind.Passive),
            ("Dancing Blades", DancingBlades.UnlockLevel, DancingBlades.MaxRank, SkillKind.Active),
            ("Perfect Rhythm", 17, 3, SkillKind.Passive),
            ("Thousand Cuts", ThousandCuts.UnlockLevel, ThousandCuts.MaxRank, SkillKind.Active)
        };
        Assert.That(path.Skills.Count, Is.EqualTo(rows.Length));
        for (int i = 0; i < rows.Length; i++)
        {
            var (name, gate, count, kind) = rows[i];
            var row = path.Skills[i];
            Assert.That(row.UnlockLevel, Is.EqualTo(gate));
            Assert.That(row.Ranks.TierCount, Is.EqualTo(count));
            ContentId previous = default;
            string description = null;
            for (int rank = 1; rank <= count; rank++)
            {
                string slug = name.ToLowerInvariant().Replace(' ', '-');
                var id = new ContentId($"skill.bladedancer.{slug}" + (rank == 1 ? "" : $"-{rank}"));
                Assert.That(row.Ranks.Tier(rank), Is.EqualTo(new[] { id }));
                var skill = catalog.Skill(id);
                Assert.That(skill.Kind, Is.EqualTo(rank == 1 ? kind : SkillKind.Upgrade));
                Assert.That(skill.ParentId, Is.EqualTo(previous));
                Assert.That(Text(skill.NameKey, id.Value + ".name"), Is.EqualTo(rank == 1 ? name : $"{name} {rank}"));
                string change = Text(skill.DescriptionKey, id.Value + ".description");
                Assert.That(change, Is.Not.EqualTo(description));
                description = change;
                previous = id;
            }
        }
    }

    [Test]
    public void PassiveRanks_AddOnlyTheirOwnChanges()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var path = catalog.Path(new ContentId("path.bladedancer"));
        void Check(int row, int rank, params (PlayerStat, ModifierKind, float)[] expected)
        {
            var skill = catalog.Skill(path.Skills[row].Ranks.Tier(rank).Single());
            var changes = skill.Effects.Cast<ModifyStat>().ToArray();
            Assert.That(changes.All(effect => effect.Target == StatTarget.Player), Is.True);
            Assert.That(changes.Select(effect => (effect.Stat, effect.Kind, effect.Value)),
                Is.EquivalentTo(expected), skill.Id.Value);
        }

        const ModifierKind flat = ModifierKind.Flat;
        const ModifierKind percent = ModifierKind.PercentAdd;
        Check(0, 1, (PlayerStat.BladeDamage, percent, 0.12f));
        Check(0, 2, (PlayerStat.FireRate, percent, 0.10f));
        Check(0, 3, (PlayerStat.BladeExtraHits, flat, 1f));
        Check(0, 4, (PlayerStat.BladeWidth, percent, 0.15f), (PlayerStat.BladeReach, flat, 2f));
        Check(2, 1, (PlayerStat.RazorDamage, flat, 0.25f));
        Check(2, 2, (PlayerStat.RazorSides, flat, 1f));
        Check(2, 3, (PlayerStat.RazorDamage, flat, 0.1f), (PlayerStat.RazorHits, flat, 1f));
        Check(4, 1, (PlayerStat.PerfectRhythmLimit, flat, 3f));
        Check(4, 2, (PlayerStat.PerfectRhythmLimit, flat, 2f));
        Check(4, 3, (PlayerStat.PerfectRhythmBonus, flat, 0.08f));
    }

    [Test]
    public void ActiveAssets_MatchCombatDefaultsAndReadIndependentTargets()
    {
        using var boot = Boot();
        var catalog = boot.Resolve<ContentCatalog>();
        var path = catalog.Path(new ContentId("path.bladedancer"));
        TriggerSpec Trigger(int row, ActiveSpec expected)
        {
            var branch = path.Skills[row].Ranks;
            SkillSpec skill = catalog.Skill(branch.Tier(1)[0]);
            Assert.That(skill.Effects, Is.Empty);
            Assert.That(skill.Active.Cooldown, Is.EqualTo(expected.Cooldown));
            Assert.That(skill.Active.OnCast.Single().GetType(), Is.EqualTo(expected.OnCast.Single().GetType()));
            for (int rank = 2; rank <= branch.TierCount; rank++)
            {
                var upgrade = catalog.Skill(branch.Tier(rank)[0]).Effects.Single();
                int actual = upgrade switch
                {
                    FanOfBladesUpgrade fan when row == 1 => fan.Rank,
                    DancingBladesUpgrade dance when row == 3 => dance.Rank,
                    ThousandCutsUpgrade cuts when row == 5 => cuts.Rank,
                    _ => 0
                };
                Assert.That(actual, Is.EqualTo(rank));
            }
            return skill.Active.Trigger;
        }

        var fan = Trigger(1, new FanOfBlades().Active());
        var dance = Trigger(3, new DancingBlades().Active());
        var cuts = Trigger(5, new ThousandCuts().Active());
        var board = new CombatBlackboard { FanGroupSize = 2, CutGroupSize = 4, WaveGroupSize = 8, NearestEnemyDistance = 4f };
        Assert.That(fan.IsMet(board) || dance.IsMet(board) || cuts.IsMet(board), Is.False);
        board.FanGroupSize++;
        Assert.That(fan.IsMet(board), Is.True);
        Assert.That(cuts.IsMet(board), Is.False);
        board.CutGroupSize++;
        board.NearestEnemyDistance = 3.99f;
        Assert.That(cuts.IsMet(board) && dance.IsMet(board), Is.True);
        Assert.That(fan.IsMet(new CombatBlackboard { HasEligibleFanBoss = true }), Is.True);
        Assert.That(cuts.IsMet(new CombatBlackboard { HasEligibleCutBoss = true }), Is.True);
    }
}
