using System;
using System.Collections.Generic;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Views;
using UnityEditor;
using UnityEngine;

namespace Soulvail.Tests.Game.Composition;

/// <summary>
/// RS-05c: which classes class select shows — <c>BootScope</c>'s <i>Class Select</i> list — and the
/// Run scene's fallback class, which follows it.
/// </summary>
[TestFixture]
public sealed class ClassSelectRosterTests
{
    private const string BootScopePath = "Assets/_Project/Prefabs/Composition/BootScope.prefab";
    private const string OathboundPath = "Assets/_Project/Data/Characters/Oathbound.asset";
    private const string GravecallerPath = "Assets/_Project/Data/Characters/Gravecaller.asset";
    private const string RangerPath = "Assets/_Project/Data/Characters/Ranger.asset";
    private const string HuskPath = "Assets/_Project/Data/Enemies/Husk.asset";
    private const string JunglePath = "Assets/_Project/Data/Modes/Jungle.asset";

    private static readonly ContentId Oathbound = new ContentId("character.oathbound");
    private static readonly ContentId Gravecaller = new ContentId("character.gravecaller");
    private static readonly ContentId Ranger = new ContentId("character.ranger");

    // ---- Rule 1: the roster ------------------------------------------------------------------------

    [Test]
    public void Roster_EmptyShowsEveryClassInTheCatalogsOrder()
    {
        var roster = new ClassSelectRoster(Array.Empty<ContentId>());

        IReadOnlyList<CharacterSpec> shown = roster.ShownFrom(Catalog());

        Assert.That(roster.ShowsEveryClass, Is.True);
        Assert.That(Ids(shown), Is.EqualTo(new[] { Oathbound, Gravecaller, Ranger }));
    }

    [Test]
    public void Roster_ShowsItsClassesInItsOwnOrder()
    {
        var roster = new ClassSelectRoster(new[] { Ranger, Oathbound });

        Assert.That(roster.ShowsEveryClass, Is.False);
        Assert.That(Ids(roster.ShownFrom(Catalog())), Is.EqualTo(new[] { Ranger, Oathbound }));
    }

    [Test]
    public void Roster_SkipsAClassTheCatalogDoesNotHold()
    {
        var roster = new ClassSelectRoster(new[] { new ContentId("character.emberwright"), Ranger });

        Assert.That(Ids(roster.ShownFrom(Catalog())), Is.EqualTo(new[] { Ranger }));
    }

    [Test]
    public void Roster_RefusesAnEmptySlotOrAClassTwice()
    {
        Assert.Throws<ArgumentNullException>(() => new ClassSelectRoster(null));
        Assert.Throws<ArgumentException>(() => new ClassSelectRoster(new[] { Ranger, default }));
        Assert.Throws<ArgumentException>(() => new ClassSelectRoster(new[] { Ranger, Ranger }));
        Assert.Throws<ArgumentNullException>(() => new ClassSelectRoster(new[] { Ranger }).ShownFrom(null));
    }

    // ---- Rule 3: the shipped list ------------------------------------------------------------------

    [Test]
    public void Boot_ClassSelectShowsRangerOathboundAndBeastmaster()
    {
        // The owner's ruling of 2026-09-28 showed the Ranger alone; on 2026-11-07 the owner turned the
        // Oathbound back on to playtest melee. The Ranger stays first, so it stays the fallback (rule 4).
        // The other two stay in Characters: hidden, not removed.
        var boot = AssetDatabase.LoadAssetAtPath<GameObject>(BootScopePath).GetComponentInChildren<BootScope>(true);
        var serialized = new SerializedObject(boot);

        SerializedProperty shown = serialized.FindProperty("_classSelect");

        Assert.That(shown, Is.Not.Null, "BootScope has no Class Select list.");
        Assert.That(shown.arraySize, Is.EqualTo(4));
        Assert.That(shown.GetArrayElementAtIndex(0).objectReferenceValue, Is.EqualTo(Load<CharacterDefinition>(RangerPath)));
        Assert.That(shown.GetArrayElementAtIndex(1).objectReferenceValue, Is.EqualTo(Load<CharacterDefinition>(OathboundPath)));
        Assert.That(shown.GetArrayElementAtIndex(2).objectReferenceValue,
            Is.EqualTo(Load<CharacterDefinition>("Assets/_Project/Data/Characters/Beastmaster.asset")));

        SerializedProperty characters = serialized.FindProperty("_characters");

        Assert.That(characters.arraySize, Is.EqualTo(6), "a hidden class was taken out of the catalog.");
    }

    [Test]
    public void Boot_DervishIsTheThirdReleaseHeroAlongsideTheOathboundTest()
    {
        var boot = Load<GameObject>(BootScopePath).GetComponentInChildren<BootScope>(true);
        var serialized = new SerializedObject(boot);
        var definition = Load<CharacterDefinition>("Assets/_Project/Data/Characters/Dervish.asset");
        foreach (string list in new[] { "_characters", "_classSelect" })
        {
            var entries = serialized.FindProperty(list);
            Assert.That(entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue, Is.EqualTo(definition));
        }

        CharacterSpec hero = definition.ToSpec();
        Assert.That(hero.Id.Value, Is.EqualTo("character.dervish"));
        Assert.That(hero.Unlock.ShardPrice, Is.Zero);
        Assert.That(hero.Unlock.DeedBossId.Value, Is.EqualTo("boss.buried_king"));
        Assert.That(hero.Unlock.DeedFinalModeId.Value, Is.EqualTo("mode.sunscar"));
        Assert.That(definition.PathSlots, Has.Count.EqualTo(3));
        Assert.That(definition.PathSlots[0].Id, Is.EqualTo("path.bladedancer"));
        Assert.That(definition.PathSlots[1], Is.Null);
        Assert.That(definition.PathSlots[2], Is.Null);
        Assert.That(hero.PathOpensAtLevel, Is.EqualTo(11));
        Assert.That(hero.Weapon.Kind, Is.EqualTo(WeaponKind.CrescentWave));
        Assert.That(hero.Weapon.SwingsPerSecond, Is.EqualTo(1.4f));
        Assert.That(hero.Weapon.ShotSpeed, Is.EqualTo(12f));
        Assert.That(hero.Weapon.Range / hero.Weapon.ShotSpeed, Is.EqualTo(1f));
        Assert.That(hero.Targeting.AcquireRange, Is.EqualTo(12f));
        Assert.That(hero.Movement.Speed, Is.EqualTo(3.1f));
        Assert.That(hero.Weapon.Damage, Is.EqualTo(10f));
        Assert.That(hero.Weapon.DamageFrame, Is.EqualTo(0.25f));
        Assert.That((hero.Weapon.FlowThreshold, hero.Weapon.TranceShots), Is.EqualTo((5, 3)));
        Assert.That((hero.Weapon.Range, hero.Weapon.ShotRadius, hero.Weapon.TwinHalfWidth), Is.EqualTo((12f, 1f, 1.5f)));
        Assert.That(hero.MovementSkill.Kind, Is.EqualTo(MovementSkillKind.WindGlide));
        Assert.That(hero.Pet, Is.Null);
        CharacterLook look = definition.ToLook();
        Assert.That(AssetDatabase.GetAssetPath(look.Body), Is.EqualTo("Assets/_Project/Prefabs/Characters/Dervish.prefab"));
        Assert.That(look.Body.GetComponent<DervishAnimatorView>(), Is.Not.Null);
        Assert.That(look.Body.GetComponent<Animator>().runtimeAnimatorController.name, Is.EqualTo("AC_Dervish"));
        Assert.That(look.Crescent.name, Is.EqualTo("VFX_Crescent"));
        Assert.That(AssetDatabase.GetAssetPath(look.Portrait), Is.EqualTo("Assets/_Project/Art/UI/Heroes/Portrait_Dervish.png"));
        Assert.That(AssetDatabase.GetAssetPath(look.Emblem), Is.EqualTo("Assets/_Project/Art/UI/Icons/Icon_Dervish.png"));
        Assert.That(look.Projectile, Is.Null);
        Assert.That(look.Pet, Is.Null);
    }

    // ---- Rule 4: the Run scene's fallback ----------------------------------------------------------

    [Test]
    public void RunCharacter_FallsBackToTheFirstClassShown()
    {
        var roster = new ClassSelectRoster(new[] { Ranger });

        Assert.That(RunCharacter.Choose(new PendingRun(), Catalog(), roster), Is.EqualTo(Ranger));
        Assert.That(RunCharacter.Choose(new PendingRun(), Catalog()), Is.EqualTo(Oathbound), "no roster is the catalog's first.");
    }

    [Test]
    public void RunCharacter_APendingRunStillWins()
    {
        // A Continue of a hidden class's run resumes as that class: the roster decides what a player
        // may start, and nothing else.
        var pending = new PendingRun();
        pending.Set(new ContentId("mode.jungle"), Gravecaller, 7);

        Assert.That(
            RunCharacter.Choose(pending, Catalog(), new ClassSelectRoster(new[] { Ranger })),
            Is.EqualTo(Gravecaller));
    }

    // ---- Fixture -----------------------------------------------------------------------------------

    private static ContentCatalog Catalog() => new ContentCatalog(
        new[]
        {
            Load<CharacterDefinition>(OathboundPath).ToSpec(),
            Load<CharacterDefinition>(GravecallerPath).ToSpec(),
            Load<CharacterDefinition>(RangerPath).ToSpec(),
        },
        new[] { Load<EnemyDefinition>(HuskPath).ToSpec() },
        new[] { Load<ModeDefinition>(JunglePath).ToSpec() });

    private static ContentId[] Ids(IReadOnlyList<CharacterSpec> specs)
    {
        var ids = new ContentId[specs.Count];

        for (int i = 0; i < specs.Count; i++)
        {
            ids[i] = specs[i].Id;
        }

        return ids;
    }

    private static T Load<T>(string path)
        where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);

        Assert.That(asset, Is.Not.Null, $"No {typeof(T).Name} at {path}.");

        return asset;
    }
}
