using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Progression;
using Soulvail.Core.Run;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Combat;

[TestFixture]
public sealed class BattleRhythmTests
{
    private const float BaseRate = 2f;
    private static readonly ContentId Target = new("enemy.frog");
    private PlayerCombat _player;
    private PlayerStats _stats;
    private EnemySystem _enemies;
    private AxeSystem _axes;
    private PetSystem _pets;
    private StatusBoard _status;
    private BattleRhythm _rhythm;
    private Stat Rate => _player.Weapon.FireRate;

    [SetUp]
    public void SetUp()
    {
        const int capacity = 8;
        var events = new RecordingEvents();
        var intents = new RecordingIntents();
        var character = new CharacterSpec(new ContentId("character.beastmaster"),
            new LocKey("character.beastmaster.name"), new LocKey("character.beastmaster.description"), 100f,
            new MovementSpec(3.1f, 0.06f, 0.08f, 720f), new TargetingSpec(8f, 3f, 2f, 1f, 1.5f, 0.1f),
            new WeaponSpec(WeaponKind.ReturningAxe, 6f, BaseRate, 8f, 360f, 0.4f,
                shotRadius: 0.3f, axeSpeed: 8f, axeCarry: 2, axeHitsPerPass: 3, markSeconds: 4f),
            new FocusSpec(0.4f, 1f, 1f),
            new MovementSkillSpec(MovementSkillKind.Swap, 8f, 0.25f, 6f, 0.15f, 0f, 0f, 0.2f),
            pet: new PetSpec(new ContentId("pet.hound"), 70f, 4f, 7f, 1f, 1.4f, 1.5f));
        var frog = new EnemySpec(Target, new LocKey("enemy.frog.name"), 12f, 2f, 1, 4, 5f, false,
            8f, 1.5f, 0.6f, 0.8f, 30f, EnemyBehaviourKind.Static);
        var catalog = new ContentCatalog(new[] { character }, new[] { frog });
        _player = new PlayerCombat(character, events, intents, capacity);
        _stats = new PlayerStats(_player, new PlayerMotor(character.Movement, Vector3.UnitZ),
            new LevelTracker(Scalings.Xp(), events));
        _enemies = new EnemySystem(catalog, events, new FixedRandom(), new DepthScaling(Scalings.Design()), capacity);
        _pets = new PetSystem(character.Pet, events, intents);
        _status = new StatusBoard();
        _rhythm = new BattleRhythm(_stats, _status);
        _axes = new AxeSystem(events, _stats, character.Weapon, onAxeKill: _rhythm.OnAxeKill);
    }

    [Test]
    public void Unlearned_IgnoresConfirmedKill_ThenReadsLiveCap()
    {
        _rhythm.OnAxeKill(1f);
        AssertInactive();
        _stats.BattleRhythmMaxStacks.Add(new Modifier(ModifierKind.Flat, 3f, this));
        _rhythm.OnAxeKill(2f);
        AssertActive(1, 3f);
    }

    [TestCase(3, 0.15f)]
    [TestCase(4, 0.20f)]
    [TestCase(5, 0.25f)]
    public void AtCap_EachKillRefreshesThreeSecondsWithoutReplacingModifier(int cap, float bonus)
    {
        _stats.BattleRhythmMaxStacks.Base = cap;
        for (int i = 1; i <= cap; i++)
        {
            _rhythm.OnAxeKill(0f);
            AssertActive(i, 3f);
        }

        var modifiers = new List<Modifier>();
        Rate.CopyModifiersTo(modifiers);
        Assert.That(modifiers[0].Source, Is.SameAs(_rhythm));
        Assert.That(modifiers[0].Kind, Is.EqualTo(ModifierKind.PercentAdd));
        Assert.That(modifiers[0].Value, Is.EqualTo(bonus).Within(1e-6f));

        int changes = 0;
        Rate.Changed += _ => changes++;
        for (int i = 1; i <= 4; i++)
        {
            Advance(2.5f, i * 2.5f);
            AssertActive(cap, 0.5f);
            _rhythm.OnAxeKill(i * 2.5f);
            AssertActive(cap, 3f);
        }

        Assert.That(changes, Is.Zero);
        Advance(2.875f, 12.875f);
        AssertActive(cap, 0.125f);
        Advance(0.125f, 13f);
        AssertInactive();
    }

    [TestCase(6.999f, 3)]
    [TestCase(7f, 1)]
    [TestCase(8f, 1)]
    public void KillBeforeNextTick_ChecksOldDeadlineFirst(float now, int expected)
    {
        _stats.BattleRhythmMaxStacks.Base = 5f;
        _rhythm.OnAxeKill(4f);
        _rhythm.OnAxeKill(4f);
        _rhythm.OnAxeKill(now);
        AssertActive(expected, 3f);
    }

    [Test]
    public void Pair_TwoHitsPerDefeat_CountsDistinctKillsOnceAndIgnoresCorpses()
    {
        _stats.BattleRhythmMaxStacks.Base = 5f;
        EnemyAgent first = _enemies.Spawn(Target, 3f * Vector3.UnitX);
        EnemyAgent second = _enemies.Spawn(Target, 5f * Vector3.UnitX);
        Assert.That(_axes.TryThrowPair(Vector3.Zero, first.Position, 6f, 0f), Is.EqualTo(2));
        Advance(1f, 1f);
        _axes.Tick(1f, 1f, Vector3.Zero, _player, _enemies, null);
        Assert.That(first.IsAlive || second.IsAlive, Is.False);
        AssertActive(2, 3f);
        Advance(1f, 2f);
        _axes.Tick(1f, 2f, Vector3.Zero, _player, _enemies, null);
        _axes.HitResolver.Resolve(AxeHitKind.Skill, first.Id, 12f, 2f, _player, _enemies);
        AssertActive(2, 2f);
    }

    [TestCase(AxeHitKind.OrdinaryReturn)]
    [TestCase(AxeHitKind.Additional)]
    [TestCase(AxeHitKind.Skill)]
    public void OnlyLethalContactCounts_EvenWithoutXp(AxeHitKind kind)
    {
        _stats.BattleRhythmMaxStacks.Base = 3f;
        EnemyAgent enemy = _enemies.SpawnSummon(Target, Vector3.UnitX);
        enemy.Health.SetExternalInvulnerable(true);
        Assert.That(_axes.HitResolver.Resolve(kind, enemy.Id, 12f, 0f, _player, _enemies).Blocked, Is.True);
        enemy.Health.SetExternalInvulnerable(false);
        _axes.HitResolver.Resolve(kind, enemy.Id, 6f, 1f, _player, _enemies);
        AssertInactive();
        Assert.That(_axes.HitResolver.Resolve(kind, enemy.Id, 6f, 2f, _player, _enemies).Killed, Is.True);
        Assert.That(_enemies.DrainXp(), Is.Zero);
        AssertActive(1, 3f);
    }

    [Test]
    public void HoundBite_PounceAndOtherDamage_PayXpWithoutRefreshingRhythm()
    {
        _stats.BattleRhythmMaxStacks.Base = 3f;
        _rhythm.OnAxeKill(0f);
        _pets.SpawnBeside(Vector3.Zero, 0f);
        Vector3 lead = _pets.Pets[0].Position;
        EnemyAgent bitten = _enemies.Spawn(Target, lead);
        _pets.Tick(0.1f, 0f, Vector3.Zero, _enemies, _player);
        Advance(1f, 1f);
        _pets.Tick(1f, 1f, Vector3.Zero, _enemies, _player);
        Assert.That(bitten.IsAlive, Is.False);
        EnemyAgent marked = _enemies.Spawn(Target, lead + 4f * Vector3.UnitX);
        _enemies.Mark(marked.Id, 4f);
        var pounce = new Pounce(3f, 6f, 2f, 0.8f, 0.25f);
        Assert.That(_pets.TryPounce(pounce, 1f, _enemies, _player), Is.True);
        Advance(0.25f, 1.25f);
        _pets.Tick(0.25f, 1.25f, Vector3.Zero, _enemies, _player);
        Assert.That(marked.IsAlive, Is.False);
        EnemyAgent other = _enemies.Spawn(Target, Vector3.UnitZ);
        _enemies.ApplyDamage(other.Id, 12f, 1.25f, _player);
        Assert.That(_enemies.DrainXp(), Is.EqualTo(15f));
        AssertActive(1, 1.75f);
    }

    [Test]
    public void PauseAndUpgrade_KeepRemainingTimeUntilNextKill()
    {
        _stats.BattleRhythmMaxStacks.Base = 3f;
        _rhythm.OnAxeKill(10f);
        _rhythm.OnAxeKill(10f);
        _rhythm.OnAxeKill(10f);
        Advance(2f, 12f);
        _stats.BattleRhythmMaxStacks.Add(new Modifier(ModifierKind.Flat, 1f, this));
        Advance(0f, 12f);
        AssertActive(3, 1f);
        _rhythm.OnAxeKill(12f);
        AssertActive(4, 3f);
        Advance(1f, 13f);
        AssertActive(4, 2f);
    }

    [TestCase(true, false)]
    [TestCase(false, false)]
    [TestCase(true, true)]
    [TestCase(false, true)]
    public void SwiftHandsAndStorm_SurviveExpiryOrResetInEitherOrder(bool stormFirst, bool reset)
    {
        _stats.BattleRhythmMaxStacks.Base = 5f;
        var storm = new object();
        var multiplier = new Modifier(ModifierKind.PercentMult, 1f, storm);
        var other = new ContentId("status.other");
        _status.Post(other, true, 10f, 1);
        Rate.Add(new Modifier(ModifierKind.PercentAdd, 0.2f, this));
        if (stormFirst)
        {
            Rate.Add(multiplier);
        }

        _rhythm.OnAxeKill(0f);
        _rhythm.OnAxeKill(0f);
        if (!stormFirst)
        {
            Rate.Add(multiplier);
        }

        Assert.That(Rate.ModifierCount, Is.EqualTo(3));
        AssertPace(2.6f);
        if (reset)
        {
            _rhythm.Reset();
            _rhythm.Reset();
        }
        else
        {
            _rhythm.Tick(3f);
        }

        Assert.That(_rhythm.Stacks, Is.Zero);
        Assert.That(_rhythm.RemainingSeconds, Is.Zero);
        Assert.That(_status.Count, Is.EqualTo(1));
        Assert.That(_status[0].Id, Is.EqualTo(other));
        Assert.That(Rate.ModifierCount, Is.EqualTo(2));
        AssertPace(2.4f);

        _rhythm.OnAxeKill(4f);
        Rate.RemoveAll(storm);
        AssertPace(1.25f);
        _rhythm.Tick(7f);
        AssertPace(1.2f);
    }

    [Test]
    public void FullBoard_CannotPreventRefreshOrExpiry()
    {
        _stats.BattleRhythmMaxStacks.Base = 3f;
        for (int i = 0; i < StatusBoard.Capacity; i++)
        {
            _status.Post(new ContentId($"status.other{i}"), true, 10f, 1);
        }

        _rhythm.OnAxeKill(0f);
        Advance(2f, 2f);
        _rhythm.OnAxeKill(2f);
        Assert.That(_status.HasRefused, Is.True);
        Advance(1f, 3f);
        Assert.That(_rhythm.RemainingSeconds, Is.EqualTo(2f));
        AssertPace(1.1f);
        Advance(2f, 5f);
        Assert.That(_status.Count, Is.EqualTo(StatusBoard.Capacity));
        Assert.That(_rhythm.Stacks, Is.Zero);
        AssertPace(1f);
    }

    [Test]
    public void FreshRun_HasNoSharedStacksOrTimer()
    {
        _stats.BattleRhythmMaxStacks.Base = 5f;
        _rhythm.OnAxeKill(1f);
        BattleRhythm previous = _rhythm;
        SetUp();
        AssertInactive();
        Assert.That(previous.Stacks, Is.EqualTo(1));
    }

    [Test]
    public void StackRefreshAndExpiry_AllocateNothingAfterWarmup()
    {
        _stats.BattleRhythmMaxStacks.Base = 5f;
        AllocationAssert.None(() =>
        {
            for (int i = 0; i < 6; i++)
            {
                Advance(1f, i);
                _rhythm.OnAxeKill(i);
                _ = Rate.Value;
            }

            Advance(3f, 8f);
        });
        AssertInactive();
    }

    private void Advance(float dt, float now)
    {
        _status.Tick(dt);
        _rhythm.Tick(now);
    }

    private void AssertActive(int stacks, float seconds)
    {
        Assert.That(_rhythm.Stacks, Is.EqualTo(stacks));
        Assert.That(_rhythm.RemainingSeconds, Is.EqualTo(seconds));
        Assert.That(Rate.ModifierCount, Is.EqualTo(1));
        AssertPace(1f + stacks * 0.05f);
        Assert.That(_status.Count, Is.EqualTo(1));
        StatusEntry entry = _status[0];
        Assert.That(entry.Id.Value, Is.EqualTo("status.battle-rhythm"));
        Assert.That(entry.IsBuff, Is.True);
        Assert.That(entry.Stacks, Is.EqualTo(stacks));
        Assert.That(entry.Duration, Is.EqualTo(3f));
        Assert.That(entry.Remaining, Is.EqualTo(seconds));
    }

    private void AssertInactive()
    {
        Assert.That(_rhythm.Stacks, Is.Zero);
        Assert.That(_rhythm.RemainingSeconds, Is.Zero);
        Assert.That(_status.Count, Is.Zero);
        Assert.That(Rate.ModifierCount, Is.Zero);
        AssertPace(1f);
    }

    private void AssertPace(float factor)
    {
        Assert.That(Rate.Value, Is.EqualTo(BaseRate * factor).Within(1e-6f));
        Assert.That(_axes.PaceFactor, Is.EqualTo(factor).Within(1e-6f));
    }
}
