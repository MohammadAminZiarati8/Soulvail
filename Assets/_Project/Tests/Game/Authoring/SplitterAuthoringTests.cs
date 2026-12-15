using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Progression;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Authoring;

public sealed class SplitterAuthoringTests
{
    private const string Root = "Assets/_Project/";
    private const string Folder = Root + "Data/Skills/AxeMaster/";
    private readonly string[] _paths = { Folder + "Splitter.asset", Folder + "Splitter2.asset", Folder + "Splitter3.asset" };
    private readonly SkillSpec[] _ranks = new SkillSpec[3];

    [OneTimeSetUp]
    public void ReimportRanks()
    {
        foreach (string path in _paths)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        for (int i = 0; i < _paths.Length; i++)
        {
            _ranks[i] = Load<SkillDefinition>(_paths[i]).ToSpec();
        }
    }

    [Test]
    public void Ranks_LinkOnePassiveChainWithLocalPlayerModifiers()
    {
        var icon = Load<Sprite>(Root + "Art/UI/Icons/Icon_Splitter.png");
        SkillDefinition parent = null;
        for (int i = 0; i < _paths.Length; i++)
        {
            string path = _paths[i];
            var definition = Load<SkillDefinition>(path);
            SkillSpec skill = _ranks[i];
            string id = i == 0 ? "skill.axe-master.splitter" : $"skill.axe-master.splitter-{i + 1}";
            Assert.That(skill.Id, Is.EqualTo(new ContentId(id)));
            Assert.That(skill.NameKey, Is.EqualTo(new LocKey(id + ".name")));
            Assert.That(skill.DescriptionKey, Is.EqualTo(new LocKey(id + ".description")));
            Assert.That(definition.Icon, Is.EqualTo(icon), path);
            Assert.That(skill.Kind, Is.EqualTo(i == 0 ? SkillKind.Passive : SkillKind.Upgrade), path);
            Assert.That(skill.ParentId, Is.EqualTo(i == 0 ? default(ContentId) : _ranks[i - 1].Id), path);
            Assert.That(skill.Active, Is.Null, path);
            Assert.That(skill.HasPact, Is.False, path);

            using var serialized = new SerializedObject(definition);
            Assert.That(serialized.FindProperty("_parent").objectReferenceValue, Is.EqualTo(parent), path);
            Assert.That(serialized.FindProperty("_trigger").arraySize, Is.Zero, path);
            Assert.That(serialized.FindProperty("_onCast").arraySize, Is.Zero, path);
            var effects = serialized.FindProperty("_effects");
            Assert.That(skill.Effects.Count, Is.EqualTo(i == 1 ? 1 : 2), path);
            for (int j = 0; j < skill.Effects.Count; j++)
            {
                Object asset = effects.GetArrayElementAtIndex(j).objectReferenceValue;
                Assert.That(asset, Is.TypeOf<ModifyStatDefinition>(), path);
                Assert.That(AssetDatabase.IsSubAsset(asset), Is.True, path);
                Assert.That(AssetDatabase.GetAssetPath(asset), Is.EqualTo(path));
                var modifier = (ModifyStat)skill.Effects[j];
                Assert.That(modifier.Target, Is.EqualTo(StatTarget.Player), path);
                Assert.That(modifier.Kind, Is.EqualTo(ModifierKind.Flat), path);
                Assert.That(modifier.Stat, Is.EqualTo(PlayerStat.SplitterEvery).Or.EqualTo(PlayerStat.SplitterDamageBonus), path);
            }

            parent = definition;
        }
    }

    [Test]
    public void NamesAndDescriptions_ResolveInBothTables()
    {
        var english = Load<LocalizationTable>(LocalisationSweepTests.EnglishPath);
        var pseudo = Load<LocalizationTable>(LocalisationSweepTests.PseudoPath);
        var localizer = new TableLocalizer(new[] { english, pseudo }, english.Locale);
        foreach (string locale in new[] { english.Locale, LocalisationSweepTests.PseudoLocale })
        {
            localizer.SetLocale(locale);
            Assert.That(localizer.Locale, Is.EqualTo(locale));
            foreach (SkillSpec skill in _ranks)
            {
                foreach (LocKey key in new[] { skill.NameKey, skill.DescriptionKey })
                {
                    Assert.That(localizer.Has(key), Is.True, key.Key);
                    Assert.That(localizer.Get(key), Is.Not.Empty, key.Key);
                }
            }
        }
    }

    [Test]
    public void ReplayingAllRanks_OnFreshStatsRestoresOnlySplitterBonuses()
    {
        var learned = Learn(_ranks.Length).Stats;
        var replay = Learn(_ranks.Length).Stats;
        Assert.That(replay.SplitterEvery.Value, Is.EqualTo(learned.SplitterEvery.Value));
        Assert.That(replay.SplitterDamageBonus.Value, Is.EqualTo(learned.SplitterDamageBonus.Value));
    }

    [TestCase(0, 0, 1f)]
    [TestCase(1, 5, 2f)]
    [TestCase(2, 4, 2f)]
    [TestCase(3, 3, 2.5f)]
    public void OrdinaryPairs_BothAxesDealHeavyDamageOnlyOnSchedule(int rank, int every, float multiplier)
    {
        var (stats, hero, combat, events, intents) = Learn(rank);
        Assert.That(stats.SplitterEvery.Value, Is.EqualTo(every));
        Assert.That(1f + stats.SplitterDamageBonus.Value, Is.EqualTo(multiplier));

        var axes = new AxeSystem(events, stats, hero.Weapon, intents: intents);
        var frog = Load<EnemyDefinition>(Root + "Data/Enemies/Frog.asset").ToSpec();
        var jungle = Load<ModeDefinition>(Root + "Data/Modes/Jungle.asset").ToSpec();
        var catalog = new ContentCatalog(new[] { hero }, new[] { frog });
        var enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(jungle.Scaling), 8);
        Vector3 target = Vector3.UnitX * hero.Weapon.Range;
        EnemyAgent enemy = enemies.Spawn(frog.Id, target);
        enemy.Health.MaxHp.Base = 1000f;
        enemy.Health.Reset();
        float damage = stats.Resolve(PlayerStat.WeaponDamage).Value;
        int pairs = every == 0 ? 10 : 2 * every;
        for (int pair = 1; pair <= pairs; pair++)
        {
            events.Clear();
            intents.Clear();
            bool heavy = every > 0 && pair % every == 0;
            float factor = heavy ? multiplier : 1f;
            float now = 2f * pair;
            Assert.That(axes.TryThrowPair(Vector3.Zero, target, damage, now), Is.EqualTo(2));
            var launches = events.Of<AxeThrown>();
            Assert.That(launches.Count, Is.EqualTo(2));
            // An ordinary return begins on the tick after the turn.
            axes.Tick(1f, now + 1f, Vector3.Zero, combat, enemies, null);
            axes.Tick(1f, now + 2f, Vector3.Zero, combat, enemies, null);
            Assert.That(axes.InHand, Is.EqualTo(2));
            foreach (AxeThrown axe in launches)
            {
                Assert.That(axe.IsHeavy, Is.EqualTo(heavy), $"Pair {pair}, axe {axe.Id}");
                var hits = events.Of<AxeHit>().Where(hit => hit.Id == axe.Id);
                Assert.That(hits.Select(hit => hit.Pass), Is.EqualTo(new[] { AxePass.Out, AxePass.Back }));
                Assert.That(hits.Select(hit => hit.Amount), Is.All.EqualTo(damage * factor), $"Pair {pair}");
            }

            Assert.That(intents.Knockbacks.Count, Is.EqualTo(heavy ? 4 : 0));
            Assert.That(intents.Knockbacks.Select(push => push.Distance), Is.All.EqualTo(1f));
        }
    }

    private (PlayerStats Stats, CharacterSpec Hero, PlayerCombat Combat, RecordingEvents Events, RecordingIntents Intents)
        Learn(int rank)
    {
        var events = new RecordingEvents();
        var intents = new RecordingIntents();
        var hero = Load<CharacterDefinition>(Root + "Data/Characters/Beastmaster.asset").ToSpec();
        var combat = new PlayerCombat(hero, events, intents, 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, Vector3.UnitZ),
            new LevelTracker(new XpCurve(20f, 12f, 1.4f), events));
        var handler = new ModifyStatHandler(stats);
        for (int i = 0; i < rank; i++)
        {
            foreach (ModifyStat modifier in _ranks[i].Effects)
            {
                handler.Apply(modifier, _ranks[i]);
            }
        }

        Assert.That(stats.Resolve(PlayerStat.WeaponDamage).Value, Is.EqualTo(hero.Weapon.Damage));
        Assert.That(stats.Resolve(PlayerStat.FireRate).Value, Is.EqualTo(hero.Weapon.SwingsPerSecond));
        return (stats, hero, combat, events, intents);
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Assert.That(asset, Is.Not.Null, path);
        return asset;
    }
}
