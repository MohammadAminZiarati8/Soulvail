using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using Soulvail.Tests.Core.Fakes;
using UnityEditor;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Authoring;

[TestFixture]
public sealed class BondF14Tests
{
    private const float Epsilon = 0.0001f;
    private readonly ContentId _boss = new("boss.test");
    private readonly ContentId _foe = new("enemy.test");
    private readonly string[] _files = { "DeepBond", "Maul", "SharedBlood", "Challenge", "LastStand", "ApexForm" };
    private readonly string[] _slugs = { "deep-bond", "maul", "shared-blood", "challenge", "last-stand", "apex-form" };
    private readonly int[] _levels = { 11, 11, 14, 14, 17, 20 };
    private PathDefinition _asset;
    private PathSpec _path;
    private ContentCatalog _catalog;
    private CharacterSpec _hero;
    private ModeSpec _mode;
    private PetSystem _pets;
    private PlayerCombat _combat;
    private EnemySystem _enemies;
    private RecordingEvents _events;
    private EffectRegistry _effects;
    private SkillRunner _runner;
    private SimulatedClock _clock;
    private PetAgent Lead => _pets.Pets[0];

    [OneTimeSetUp]
    public void CombatCatalog()
    {
        using IObjectResolver boot = Boot();
        var live = boot.Resolve<ContentCatalog>();
        var beastmaster = Load<CharacterDefinition>("Data/Characters/Beastmaster.asset");
        Assert.That(beastmaster.PathSlots.Count, Is.EqualTo(3));
        _asset = Load<PathDefinition>("Data/Paths/SoulBond.asset");
        Assert.That(beastmaster.PathSlots[2], Is.SameAs(_asset));
        CharacterSpec hero = live.Character(new ContentId("character.beastmaster"));
        Assert.That(hero.PathIds.Select(id => id.Value), Is.EqualTo(new[] { "path.packleader", "path.axe-master", "path.soul-bond" }));
        _path = _asset.ToSpec(hero.Id);
        Assert.That(live.TryGetPath(_path.Id, out _), Is.True);
        SkillSpec[] ranks = _asset.Skills.SelectMany(s => s.Ranks).Select(r => r.ToSpec()).ToArray();
        Assert.That(ranks.All(r => live.TryGetSkill(r.Id, out _)), Is.True);

        // Keep the combat fixture isolated while using the published skills.
        _hero = new CharacterSpec(hero.Id, hero.NameKey, hero.DescriptionKey, hero.MaxHp, hero.Movement,
            hero.Targeting, hero.Weapon, hero.Focus, hero.MovementSkill, pathIds: new[] { _path.Id },
            pathOpensAtLevel: hero.PathOpensAtLevel, pet: hero.Pet);
        ModeSpec jungle = live.Mode(new ContentId("mode.jungle"));
        _mode = new ModeSpec(new ContentId("mode.test"), jungle.NameKey, 1, false, 1,
            jungle.Scaling, jungle.Xp, Array.Empty<RosterEntry>(), hasVeilrot: false, hasSanctum: false,
            hasFreePick: true);
        SkillTreeSpec tree = live.Trees.Single(t => t.CharacterId == hero.Id);
        var target = new EnemySpec(_foe, new LocKey("enemy.test"), 100f, 2f, 1, 4, 5f, false,
            8f, 1.2f, 0.4f, 0.6f, 30f, EnemyBehaviourKind.Chaser, isLight: true);
        var boss = new BossSpec(_boss, _foe, new[] { new BossPhaseSpec(1f), new BossPhaseSpec(0.5f) }, 1f);
        _catalog = new ContentCatalog(new[] { _hero }, new[] { target }, modes: new[] { _mode }, bosses: new[] { boss },
            skills: live.Skills.ToArray(), trees: new[] { tree }, paths: new[] { _path });
    }

    private SkillSpec Skill(int slot, int rank = 1) => _catalog.Skill(_path.Skills[slot].Ranks.Tier(rank)[0]);

    [Test]
    public void ReferencesResolveInOrderAndRoundTrip()
    {
        Assert.That(_path.Id.Value, Is.EqualTo("path.soul-bond"));
        Assert.That(_path.NameKey.Key, Is.EqualTo("path.soul-bond.name"));
        Assert.That(_path.DescriptionKey.Key, Is.EqualTo("path.soul-bond.description"));
        Assert.That(_path.NodeCount, Is.EqualTo(20));
        Assert.That(_path.Skills.Count, Is.EqualTo(6));
        var ids = new HashSet<ContentId>();
        var guids = new HashSet<string>();
        void Check(UnityEngine.Object asset, string relative)
        {
            string path = "Assets/_Project/Data/" + relative + ".asset";
            Assert.That(AssetDatabase.GetAssetPath(asset), Is.EqualTo(path));
            string guid = AssetDatabase.AssetPathToGUID(path);
            Assert.That(guids.Add(guid), Is.True, path);
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
        }

        Check(_asset, "Paths/SoulBond");
        for (int i = 0; i < _files.Length; i++)
        {
            PathSkillSpec row = _path.Skills[i];
            Assert.That(row.UnlockLevel, Is.EqualTo(_levels[i]));
            Assert.That(row.Ranks.TierCount, Is.EqualTo(i < 2 ? 4 : 3));
            ContentId parent = default;
            for (int r = 1; r <= row.Ranks.TierCount; r++)
            {
                string name = _files[i] + (r == 1 ? "" : r.ToString());
                SkillDefinition def = _asset.Skills[i].Ranks[r - 1];
                Check(def, "Skills/SoulBond/" + name);
                SkillSpec spec = Skill(i, r);
                string root = "skill.soul-bond." + _slugs[i];
                Assert.That(spec.Id.Value, Is.EqualTo(root + (r == 1 ? "" : "-" + r)));
                Assert.That(spec.NameKey.Key, Is.EqualTo(spec.Id.Value + ".name"));
                Assert.That(spec.DescriptionKey.Key, Is.EqualTo(spec.Id.Value + ".description"));
                Assert.That(ids.Add(spec.Id), Is.True);
                Assert.That(_path.TryLocate(spec.Id, out int slot, out int rank), Is.True);
                Assert.That((slot, rank), Is.EqualTo((i, r)));
                Assert.That(spec.ParentId, Is.EqualTo(parent));
                bool cast = r == 1 && i % 2 == 1;
                Assert.That(spec.Kind, Is.EqualTo(r > 1 ? SkillKind.Upgrade : cast ? SkillKind.Active : SkillKind.Passive));
                using var serialized = new SerializedObject(def);
                SerializedProperty effects = serialized.FindProperty(cast ? "_onCast" : "_effects");
                bool cooldown = (i == 1 && r == 4) || (i == 3 && r == 3);
                Assert.That(effects.arraySize, Is.EqualTo(cooldown ? 2 : 1));
                Check(effects.GetArrayElementAtIndex(0).objectReferenceValue, "Effects/SoulBond/" + name);
                if (cooldown)
                {
                    Check(effects.GetArrayElementAtIndex(1).objectReferenceValue, "Effects/SoulBond/" + _files[i] + "Cooldown");
                }
                parent = spec.Id;
            }
        }
        Assert.That(ids.Count, Is.EqualTo(20));
        Assert.That(guids.Count, Is.EqualTo(43));
    }

    private RunSession Start(int level)
    {
        var random = new FixedRandom(42);
        var events = new RecordingEvents();
        var run = new RunSession(_catalog, random, events, new RecordingIntents(),
            new RunRecorder(random, new FixedClock(default), events), 16, 16, 16);
        var empty = Array.Empty<ContentId>();
        var save = new RunSnapshot(RunSnapshot.CurrentVersion, _mode.Id, _hero.Id, 42, 1, random.Capture(),
            100f, 0f, 12f, DateTimeOffset.UnixEpoch, level, 0f, level - 1, empty, new ContentId[6],
            default, empty, empty, empty);
        run.Start(new RunConfig(_mode.Id, _hero.Id, 42, 1, SpawnPlan.Empty, save));
        run.ChoosePath(_path.Id);
        Assert.That(run.SkillPoints, Is.EqualTo(level - 1));
        Assert.That(run.State.PathId, Is.EqualTo(level < 11 ? default(ContentId) : _path.Id));
        return run;
    }

    [TestCase(10)]
    [TestCase(11)]
    [TestCase(13)]
    [TestCase(14)]
    [TestCase(16)]
    [TestCase(17)]
    [TestCase(19)]
    [TestCase(20)]
    [TestCase(21)]
    public void GatesAndEachPurchaseCost(int level)
    {
        RunSession run = Start(level);
        for (int slot = 0; slot < 6; slot++)
        {
            Assert.That(run.State.IsNodeAvailable(Skill(slot).Id), Is.EqualTo(level >= _levels[slot]));
            Assert.That(run.State.IsNodeAvailable(Skill(slot, 2).Id), Is.False);
        }
        if (level < 21)
        {
            for (int slot = 0; slot < _levels.Length; slot++)
            {
                if (_levels[slot] == level)
                {
                    int before = run.SkillPoints;
                    run.TakeNode(Skill(slot).Id);
                    Assert.That(run.SkillPoints, Is.EqualTo(before - 1));
                    Assert.That(run.State.IsNodeAvailable(Skill(slot, 2).Id), Is.True);
                }
            }
        }
        else
        {
            int spent = 0;
            foreach (PathSkillSpec row in _path.Skills)
            {
                for (int rank = 1; rank <= row.Ranks.TierCount; rank++)
                {
                    ContentId id = row.Ranks.Tier(rank)[0];
                    Assert.That(run.State.IsNodeAvailable(id), Is.True, id.Value);
                    run.TakeNode(id);
                    spent++;
                    Assert.That(run.SkillPoints, Is.EqualTo(20 - spent), id.Value);
                    Assert.That(run.State.TakenNodeCount, Is.EqualTo(spent));
                    Assert.That(run.State.IsNodeAvailable(id), Is.False);
                }
            }
            Assert.That(run.SkillPoints, Is.Zero);
            Assert.That(run.State.SkillCooldownSeconds(0), Is.EqualTo(8f));
            Assert.That(run.State.SkillCooldownSeconds(1), Is.EqualTo(11f));
            Assert.That(run.State.SkillCooldownSeconds(2), Is.EqualTo(30f));
        }
        run.End();
    }

    private void Combat()
    {
        _events = new RecordingEvents();
        var intents = new RecordingIntents();
        _clock = new SimulatedClock();
        _pets = new PetSystem(_hero.Pet, _events, intents);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        _combat = new PlayerCombat(_hero, _events, intents, 16);
        _enemies = new EnemySystem(_catalog, _events, new FixedRandom(42), new DepthScaling(_mode.Scaling), 16);
        _effects = new EffectRegistry();
        _runner = new SkillRunner(_effects, _combat.Blackboard, _events);
        _effects.Register<DeepBond>(new DeepBondHandler(_pets));
        _effects.Register<SharedBlood>(new SharedBloodHandler(_pets));
        _effects.Register<LastStand>(new LastStandHandler(_pets));
        _effects.Register<Maul>(new MaulHandler(_pets, _enemies, _combat, _clock));
        _effects.Register<Challenge>(new ChallengeHandler(_pets, _enemies, _clock));
        _effects.Register<ApexForm>(new ApexFormHandler(_pets, _clock, _enemies));
        _effects.Register<ModifySkillCooldown>(new ModifySkillCooldownHandler(_runner));
    }

    private void Learn(int slot, int rank)
    {
        for (int r = 1; r <= rank; r++)
        {
            SkillSpec skill = Skill(slot, r);
            if (skill.Kind == SkillKind.Active)
            {
                _runner.Add(skill);
            }
            foreach (IEffect effect in skill.Effects)
            {
                _effects.Apply(effect, skill);
            }
        }
    }

    private EnemyAgent Target(float distance = 1f) =>
        _enemies.Spawn(_foe, Lead.Position + Vector3.UnitX * distance);

    [TestCase(1, 80.5f, 7.7f)]
    [TestCase(2, 91f, 8.4f)]
    [TestCase(3, 101.5f, 9.1f)]
    [TestCase(4, 112f, 9.8f)]
    public void Growth(int rank, float hp, float damage)
    {
        Combat();
        Learn(0, rank);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(hp).Within(Epsilon));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(damage).Within(Epsilon));
        Assert.That(Lead.Reach.Value, Is.EqualTo(rank == 4 ? 1.8f : 1.4f).Within(Epsilon));
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.FormId.Value, Is.EqualTo(rank == 4 ? "hound.dire" : "hound.wild"));
    }

    [TestCase(1, 3, 10f)]
    [TestCase(2, 4, 10f)]
    [TestCase(3, 4, 10f)]
    [TestCase(4, 4, 8f)]
    public void MaulHits(int rank, int hits, float cooldown)
    {
        Combat();
        Learn(1, rank);
        Assert.That(_runner.CastNow(Skill(1).Id, 0f), Is.False);
        EnemyAgent enemy = Target(1.4f);
        Assert.That(_runner.CastNow(Skill(1).Id, 0f), Is.True);
        Assert.That(_runner.EffectiveCooldownOf(0), Is.EqualTo(cooldown));
        _pets.Tick(0.6f, 0.6f, default, _enemies, _combat);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(hits));
        Assert.That(enemy.Health.Current, Is.EqualTo(100f - 10.5f * hits).Within(Epsilon));
        Assert.That(enemy.CrowdControl.Remaining(_enemies.Statuses.Stunned), Is.EqualTo(rank >= 3 ? 1f : 0f));
    }

    [TestCase(1, 0.7f, 0f)]
    [TestCase(2, 1.05f, 0f)]
    [TestCase(3, 1.4f, 0.35f)]
    public void Blood(int rank, float healed, float share)
    {
        Combat();
        Learn(2, rank);
        _pets.ApplyDamage(Lead.Id, 20f, 0f, 1);
        _combat.Health.ApplyDamage(20f, 0f);
        EnemyAgent target = Target();
        _pets.Tick(0f, 1f, default, _enemies, _combat);
        Assert.That(target.Health.Current, Is.EqualTo(93f).Within(Epsilon));
        Assert.That(Lead.Health.Current, Is.EqualTo(50f + healed).Within(Epsilon));
        Assert.That(_combat.Health.Current, Is.EqualTo(80f + share).Within(Epsilon));
    }

    [TestCase(1, 4f, 3f, 14f)]
    [TestCase(2, 5f, 3f, 14f)]
    [TestCase(3, 5f, 4f, 11f)]
    public void IndividualRoarEffects(int rank, float radius, float duration, float cooldown)
    {
        Combat();
        Target(radius);
        Target(radius + 0.001f);
        SkillSpec spec = Skill(3, rank);
        var roar = (Challenge)(rank == 1 ? spec.Active.OnCast[0] : spec.Effects[0]);
        Assert.That(roar.CooldownSeconds, Is.EqualTo(cooldown));
        Learn(3, rank);
        Assert.That(_events.Count<ChallengeChanged>(), Is.Zero);
        Assert.That(_runner.CastNow(Skill(3).Id, 0f), Is.True);
        Assert.That(_events.Single<SkillCast>().Cooldown, Is.EqualTo(cooldown));
        ChallengeChanged change = _events.Single<ChallengeChanged>();
        Assert.That(change.TargetCount, Is.EqualTo(1));
        Assert.That(change.Until, Is.EqualTo(duration));
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, duration - Epsilon, 1).Applied, Is.EqualTo(6f).Within(Epsilon));
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, duration, 1).Applied, Is.EqualTo(10f));
        _clock.Now = cooldown - Epsilon;
        Assert.That(_runner.CastNow(Skill(3).Id, _clock.Now), Is.False);
        _clock.Now = cooldown;
        Assert.That(_runner.CastNow(Skill(3).Id, _clock.Now), Is.True);
    }

    [TestCase(1, 1.5f, 1)]
    [TestCase(2, 2.5f, 1)]
    [TestCase(3, 2.5f, 2)]
    public void LethalHits(int rank, float duration, int uses)
    {
        Combat();
        Learn(4, rank);
        float now = 1f;
        for (int i = 0; i < uses; i++)
        {
            Assert.That(_pets.ApplyDamage(Lead.Id, 100f, now, 1).Killed, Is.False);
            Assert.That(Lead.Health.Current, Is.EqualTo(1f));
            now += duration;
            _pets.Tick(0f, now - Epsilon, Lead.Position, _enemies, _combat);
            Assert.That(_pets.ApplyDamage(Lead.Id, 100f, now - Epsilon, 1).Blocked, Is.True);
            _pets.Tick(0f, now, Lead.Position, _enemies, _combat);
        }
        Assert.That(_pets.ApplyDamage(Lead.Id, 100f, now, 1).Killed, Is.True);
    }

    [TestCase(1, 8f, 7f)]
    [TestCase(2, 10f, 7f)]
    [TestCase(3, 10f, 9.1f)]
    public void Fenrir(int rank, float duration, float bite)
    {
        Combat();
        Learn(5, rank);
        Target(4f);
        Assert.That(_events.Count<ApexEntry>(), Is.Zero);
        Assert.That(_runner.CastNow(Skill(5).Id, 0f), Is.True);
        Assert.That(_runner.EffectiveCooldownOf(0), Is.EqualTo(30f));
        Assert.That(Lead.Health.Current, Is.EqualTo(105f).Within(Epsilon));
        Assert.That(Lead.ContactDamage.Value, Is.EqualTo(bite).Within(Epsilon));
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.ApexRemaining, Is.EqualTo(duration));
        Assert.That(_events.Count<ApexEntry>(), Is.EqualTo(rank == 3 ? 1 : 0));
        Assert.That(_pets.ResistsStunAndKnockdown(Lead.Id, duration - Epsilon), Is.True);
        _pets.Tick(duration, duration, default, _enemies, _combat);
        Assert.That(Lead.MaxHp.Value, Is.EqualTo(70f).Within(Epsilon));
    }

    [Test]
    public void MountedParametersBelongToApexAndMatchTheMountedAttackAndDash()
    {
        Combat();
        var apex = Load<ApexFormDefinition>("Data/Effects/SoulBond/ApexForm.asset");
        Assert.That(apex.RampageBonus, Is.EqualTo(0.5f));
        Assert.That(apex.DashDistance, Is.EqualTo(3f));
        Assert.That(apex.DashSeconds, Is.EqualTo(0.2f));
        Assert.That(apex.DashCooldown, Is.EqualTo(3f));
        Learn(5, 1);
        CheckRide(apex, 7f);
    }

    [TestCase(-0.1f, 3f, 0.2f, 3f)]
    [TestCase(0.5f, 0f, 0.2f, 3f)]
    [TestCase(0.5f, 3f, 0f, 3f)]
    [TestCase(0.5f, 3f, 0.2f, 0f)]
    [TestCase(0.5f, 3f, float.NaN, 3f)]
    public void InvalidRideTuningIsRejected(float bonus, float distance, float duration, float cooldown)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ApexForm(1, bonus, distance, duration, cooldown));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void MountedAttackAndDashUseTheRootAssetEvenAfterUpgrades(int rank)
    {
        Combat();
        var apex = UnityEngine.Object.Instantiate(Load<ApexFormDefinition>("Data/Effects/SoulBond/ApexForm.asset"));
        var root = UnityEngine.Object.Instantiate(_asset.Skills[5].Ranks[0]);
        try
        {
            using var tuning = new SerializedObject(apex);
            tuning.FindProperty("_rampageBonus").floatValue = 0.75f;
            tuning.FindProperty("_dashDistance").floatValue = 4.5f;
            tuning.FindProperty("_dashSeconds").floatValue = 0.5f;
            tuning.FindProperty("_dashCooldown").floatValue = 2f;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            using var skill = new SerializedObject(root);
            skill.FindProperty("_onCast").GetArrayElementAtIndex(0).objectReferenceValue = apex;
            skill.ApplyModifiedPropertiesWithoutUndo();
            _runner.Add(root.ToSpec());
            for (int r = 2; r <= rank; r++)
            {
                SkillSpec upgrade = Skill(5, r);
                _effects.Apply(upgrade.Effects.Single(), upgrade);
            }
            CheckRide(apex, rank == 3 ? 9.1f : 7f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(apex);
        }
    }

    private void CheckRide(ApexFormDefinition apex, float bite)
    {
        Assert.That(_runner.CastNow(Skill(5).Id, 0f), Is.True);
        Assert.That(_pets.SetRide(true, 0f), Is.True);
        _pets.Tick(0.1f, 0.1f, default, _enemies, _combat);
        Assert.That(_pets.Ride.Mounted, Is.True);
        EnemyAgent enemy = Target();
        _pets.Tick(0.9f, 1f, default, _enemies, _combat);
        Assert.That(100f - enemy.Health.Current, Is.EqualTo(bite * (1f + apex.RampageBonus)).Within(Epsilon));

        var motor = new PlayerMotor(_hero.Movement, Vector3.UnitZ);
        RideState ride = _pets.Ride;
        ride.RequestDash(1f);
        float half = apex.DashSeconds / 2f;
        motor.TickMounted(half, 1f, Vector2.UnitX, ride);
        Assert.That(ride.Dashing, Is.True);
        float distance = motor.Velocity.X * half;
        Assert.That(distance, Is.EqualTo(apex.DashDistance / 2f).Within(Epsilon));
        motor.TickMounted(half, 1f + half, Vector2.UnitX, ride);
        Assert.That(ride.Dashing, Is.False);
        Assert.That(distance + motor.Velocity.X * half, Is.EqualTo(apex.DashDistance).Within(Epsilon));
        float readyAt = 1f + apex.DashCooldown;
        ride.RequestDash(readyAt - Epsilon);
        motor.TickMounted(half, readyAt - Epsilon, Vector2.UnitX, ride);
        Assert.That(ride.Dashing, Is.False);
        ride.RequestDash(readyAt);
        motor.TickMounted(half, readyAt, Vector2.UnitX, ride);
        Assert.That(ride.Dashing, Is.True);
    }

    [Test]
    public void UpgradesDuringRoarLeaveItsDeadlineAndTargetsAlone()
    {
        Combat();
        Learn(3, 1);
        Target(4f);
        Target(5f);
        Assert.That(_runner.CastNow(Skill(3).Id, 0f), Is.True);
        Assert.That(_events.Single<ChallengeChanged>().TargetCount, Is.EqualTo(1));
        _clock.Now = 2f;
        for (int rank = 2; rank <= 3; rank++)
        {
            SkillSpec upgrade = Skill(3, rank);
            foreach (IEffect effect in upgrade.Effects)
            {
                _effects.Apply(effect, upgrade);
            }
            Assert.That(_events.Count<ChallengeChanged>(), Is.EqualTo(1));
        }
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, 3f - Epsilon, 1).Applied, Is.EqualTo(6f).Within(Epsilon));
        Assert.That(_pets.ApplyDamage(Lead.Id, 10f, 3f, 1).Applied, Is.EqualTo(10f));
        Assert.That(_events.Of<ChallengeChanged>().Last().Active, Is.False);
        _clock.Now = 14f;
        Assert.That(_runner.CastNow(Skill(3).Id, _clock.Now), Is.True);
        ChallengeChanged next = _events.Of<ChallengeChanged>().Last();
        Assert.That(next.TargetCount, Is.EqualTo(2));
        Assert.That(next.Until, Is.EqualTo(18f));
        Assert.That(_events.Of<SkillCast>().Last().Cooldown, Is.EqualTo(11f));
    }

    private void AutoTick(float now)
    {
        _clock.Now = now;
        _pets.RefreshBondTriggers(_combat.Blackboard, now, _enemies.Registry, 0);
        _runner.Tick(0f, now);
    }

    [Test]
    public void AutoMaulWaitsForBothMarkAndBite()
    {
        Combat();
        Learn(1, 1);
        EnemyAgent target = Target();
        AutoTick(0f);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        _pets.Tick(0f, 0f, default, _enemies, _combat);
        Assert.That(Lead.NextBiteAt, Is.EqualTo(1f));
        _enemies.Mark(target.Id, 4f);
        AutoTick(1f - Epsilon);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        AutoTick(1f);
        Assert.That(_events.Single<SkillCast>().WasAuto, Is.True);
        _pets.Tick(0.6f, 1.6f, default, _enemies, _combat);
        Assert.That(_events.Count<MaulHit>(), Is.EqualTo(3));
    }

    [Test]
    public void AutoChallengeCountsFromTheOwner()
    {
        Combat();
        Learn(3, 1);
        _pets.SpawnBeside(Vector3.UnitX * 10f, 0f);
        Target();
        Target(2f);
        _enemies.Spawn(_foe, Vector3.UnitX * (3f + Epsilon));
        _enemies.Spawn(_foe, Vector3.UnitX * 3f);
        AutoTick(0f);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        _enemies.Spawn(_foe, -Vector3.UnitX * 3f);
        AutoTick(0f);
        Assert.That(_events.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(_events.Single<ChallengeChanged>().TargetCount, Is.EqualTo(2));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AutoApexCountsFromTheHound(bool boss)
    {
        Combat();
        Learn(5, 1);
        _pets.SpawnBeside(Vector3.UnitX * 12f, 0f);
        if (boss)
        {
            _enemies.SpawnBoss(_boss, Lead.Position + Vector3.UnitX * (8f + Epsilon));
        }
        else
        {
            Target();
            Target(2f);
            Target(8f + Epsilon);
        }
        AutoTick(0f);
        Assert.That(_events.Count<SkillCast>(), Is.Zero);
        if (boss)
        {
            _enemies.SpawnBoss(_boss, Lead.Position + Vector3.UnitX * 8f);
        }
        else
        {
            Target(8f);
        }
        AutoTick(0f);
        Assert.That(_events.Single<SkillCast>().WasAuto, Is.True);
        Assert.That(_pets.ReadPose(Lead.Id, 0f).Bond.ApexRemaining, Is.EqualTo(8f));
    }

    [Test]
    public void BothTablesCoverThePathEveryRankAndAllThreeConditions()
    {
        var english = Load<LocalizationTable>("Data/Localisation/English.asset").ToDictionary();
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset").ToDictionary();
        var keys = new HashSet<LocKey>();
        void Check(LocKey key)
        {
            Assert.That(keys.Add(key), Is.True, key.Key);
            Assert.That(string.IsNullOrWhiteSpace(english[key]), Is.False, key.Key);
            Assert.That(pseudo[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(english[key])), key.Key);
        }

        Check(_path.NameKey);
        Check(_path.DescriptionKey);
        foreach (SkillSpec spec in _asset.Skills.SelectMany(s => s.Ranks).Select(r => r.ToSpec()))
        {
            Check(spec.NameKey);
            Check(spec.DescriptionKey);
            if (spec.Kind == SkillKind.Active)
            {
                Check(TriggerText.KeyFor(spec.Active.Trigger.Clauses.Single()));
            }
        }
        Assert.That(keys.Count, Is.EqualTo(45));
    }

    [TestCase(1, "Bite ready against a Marked target")]
    [TestCase(3, "At least 2 enemies within 3 m of you")]
    [TestCase(5, "At least 3 enemies or a boss within 8 m of your Hound")]
    public void RowShowsTheWholeConditionWithoutAnExtraThreshold(int slot, string expected)
    {
        var go = new UnityEngine.GameObject("Skill", typeof(UnityEngine.RectTransform));
        try
        {
            var label = go.AddComponent<TMPro.TextMeshProUGUI>();
            var row = go.AddComponent<SkillRow>();
            using var data = new SerializedObject(row);
            data.FindProperty("_trigger").objectReferenceValue = label;
            data.ApplyModifiedPropertiesWithoutUndo();
            var english = Load<LocalizationTable>("Data/Localisation/English.asset");
            var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset");
            var localizer = new TableLocalizer(new[] { english, pseudo }, string.Empty);
            row.Show(Skill(slot), 10f, true, 0, localizer, (_, _) => { });
            Assert.That(label.text, Is.EqualTo(expected));
            localizer.SetLocale(LocalisationSweepTests.PseudoLocale);
            row.Show(Skill(slot), 10f, true, 0, localizer, (_, _) => { });
            Assert.That(label.text, Is.EqualTo(LocalisationSweepTests.Pseudolocalise(expected)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void BondConditionsReadTheActualBlackboard()
    {
        Combat();
        TriggerClause bite = Skill(1).Active.Trigger.Clauses.Single();
        TriggerClause roar = Skill(3).Active.Trigger.Clauses.Single();
        TriggerClause apex = Skill(5).Active.Trigger.Clauses.Single();
        CombatBlackboard board = _combat.Blackboard;
        void Refresh() => _pets.RefreshBondTriggers(board, 0f, _enemies.Registry, 0);

        EnemyAgent target = Target();
        Refresh();
        Assert.That(bite.IsMet(board), Is.False);
        Assert.That(roar.IsMet(board), Is.False);
        _enemies.Mark(target.Id, 4f);
        _enemies.Spawn(_foe, Vector3.UnitX * 3f);
        Refresh();
        Assert.That(bite.IsMet(board), Is.True);
        Assert.That(roar.IsMet(board), Is.True);
        Assert.That(apex.IsMet(board), Is.False);
        Target(8f);
        Refresh();
        Assert.That(apex.IsMet(board), Is.True);
    }

    [TestCase(1, BondTrigger.MarkedBiteReady)]
    [TestCase(3, BondTrigger.EnemiesWithin3mOfOwner)]
    [TestCase(5, BondTrigger.ApexOpportunity)]
    public void AutoConditionReachesSkillSpec(int slot, BondTrigger expected)
    {
        TriggerClause clause = Skill(slot).Active.Trigger.Clauses.Single();
        Assert.That(clause.Bond, Is.EqualTo(expected));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void PurchaseDoesNotRoarAndNextCastUsesLearnedRank(int rank)
    {
        Combat();
        Learn(3, rank);
        Assert.That(_runner.EffectiveCooldownOf(0), Is.EqualTo(rank == 3 ? 11f : 14f));
        Assert.That(_events.Count<ChallengeChanged>(), Is.Zero, "A purchase must not cast Challenge.");
        Target(5f);
        Assert.That(_runner.CastNow(Skill(3).Id, 0f), Is.True);
        ChallengeChanged change = _events.Single<ChallengeChanged>();
        Assert.That(change.TargetCount, Is.EqualTo(rank == 1 ? 0 : 1));
        Assert.That(change.Until, Is.EqualTo(rank == 3 ? 4f : 3f));
    }
}
