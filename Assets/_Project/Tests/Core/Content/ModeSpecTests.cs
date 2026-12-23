using System;
using System.Collections.Generic;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Core.Content;

/// <summary>
/// <c>ModeSpec</c> and <c>RosterEntry</c>: which stages a mode has, which archetypes it may spawn
/// at each depth, and the two authoring mistakes GD §8.2 makes illegal.
/// </summary>
/// <remarks>
/// Its own fixture rather than a section of <c>ContentTests</c>, unlike the catalog row that
/// looks a mode up: this type has behaviour — a filter, a schedule and a bounds check — where the
/// other specs are records with guards. <c>ContentTests</c> owns "the catalog indexes it like
/// everything else"; this owns what a mode <em>means</em>.
/// </remarks>
[TestFixture]
public sealed class ModeSpecTests
{
    private const string DescentId = "mode.descent";
    private const string HuskId = "enemy.husk";
    private const string SpitterId = "enemy.spitter";
    private const string BloaterId = "enemy.bloater";

    /// <summary>GD §8.2's first three rows: Husk 1, Spitter 2, Bloater 4.</summary>
    private static readonly RosterEntry[] DesignRoster =
    {
        new RosterEntry(new ContentId(HuskId), 1),
        new RosterEntry(new ContentId(SpitterId), 2),
        new RosterEntry(new ContentId(BloaterId), 4),
    };

    [Test]
    public void Progression_DependsOnAuthoredRulesEvenForEndlessModes()
    {
        ModeSpec legacy = Mode(DesignRoster);
        var campaign = new ModeSpec(new ContentId("mode.campaign"), Name(), 1, false, 30,
            Scalings.Design(), default, DesignRoster, campaignXp: new CampaignXpProfile());
        ModeSpec arena = ArenaFixture.Mode();

        Assert.That(legacy.IsEndless && arena.IsEndless, Is.True);
        Assert.That(legacy.Progression, Is.EqualTo(ModeProgression.LegacyStages));
        Assert.That(campaign.Progression, Is.EqualTo(ModeProgression.Campaign));
        Assert.That(legacy.UsesStages && campaign.UsesStages, Is.True);
        Assert.That(legacy.Arena, Is.Null);
        Assert.That(campaign.Arena, Is.Null);
        Assert.That(arena.Progression, Is.EqualTo(ModeProgression.Arena));
        Assert.That(arena.CampaignXp, Is.Null);
        Assert.That(arena.HasStage(1), Is.False);
        Assert.That(arena.HasFreePick, Is.True);
        Assert.That(arena.Arena.BossEveryNWaves, Is.EqualTo(5));
        Assert.That(arena.ArenaFor(1, 9), Is.EqualTo(arena.ArenaFor(50, 42)));

        var levels = new LevelTracker(arena.Xp, new RecordingEvents());
        levels.Grant(100000f);
        levels.Grant(100000f);
        Assert.That(levels.Level, Is.EqualTo(30));
        Assert.That(levels.PendingLevelUps, Is.EqualTo(29));
        Assert.That(levels.Xp, Is.Zero);
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(4)]
    [TestCase(6)]
    public void Arena_RequiresEveryFifthWave(int interval) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArenaRules(interval));

    [Test]
    public void Arena_NoStageShortcutsOrPlaceDependencies()
    {
        ModeSpec mode = ArenaFixture.Mode();
        var catalog = new ContentCatalog(Array.Empty<CharacterSpec>(), modes: new[] { mode });
        var start = new TestStart(catalog);
        Assert.Throws<NotSupportedException>(() => start.XpBefore(mode.Id, 1));
        Assert.Throws<NotSupportedException>(() => start.At(mode.Id, new ContentId("hero.test"), 7, default, 1));
        Assert.That(PlaceUnlocks.IsUnlocked(mode.Id, PlayerProfile.Default, catalog), Is.False);
        Assert.That(PlaceUnlocks.Listed(catalog, Array.Empty<ContentId>()), Is.Zero);
        Assert.Throws<InvalidOperationException>(() => catalog.FirstStageMode());

        var locked = new ModeSpec(Id(), Name(), 1, false, 30, Scalings.Design(), Scalings.Xp(),
            DesignRoster, unlockedBy: mode.Id);
        Assert.Throws<ArgumentException>(() => new ContentCatalog(Array.Empty<CharacterSpec>(),
            modes: new[] { locked, mode }));
        Assert.Throws<ArgumentException>(() => new ContentCatalog(Array.Empty<CharacterSpec>(),
            modes: new[] { ArenaFixture.Mode(DesignRoster) }));
    }

    [Test]
    public void Arena_RejectsStageContentAndLegacySchedules()
    {
        ModeSpec mode = ArenaFixture.Mode();
        ModeSpec Mixed(BossRosterEntry[] bosses = null, ScriptedStage[] stages = null,
            OrdealScheduleSpec schedule = default, OrdealSpec[] ordeals = null) =>
            new ModeSpec(mode.Id, mode.NameKey, 1, true, 0, mode.Scaling, mode.Xp, DesignRoster,
                mode.Arenas, bosses, ordealSchedule: schedule, ordeals: ordeals, hasVeilrot: false,
                hasSanctum: false, hasFreePick: true, isListed: false, scriptedStages: stages,
                arenaRules: mode.Arena);

        Assert.Throws<ArgumentException>(() => Mixed(bosses: new[] { new BossRosterEntry(new ContentId("boss.test"), 5) }));
        var stage = new ScriptedStage(1, new[] { new ScriptedSpawn(1, DesignRoster[0].SpecId, 1) });
        Assert.Throws<ArgumentException>(() => Mixed(stages: new[] { stage }));
        Assert.Throws<ArgumentException>(() => Mixed(schedule: new OrdealScheduleSpec(25, 10)));
        var ordeal = new OrdealSpec(new ContentId("ordeal.test"), Name(), Name(), concurrencyBonus: 1);
        Assert.Throws<ArgumentException>(() => Mixed(ordeals: new[] { ordeal }));
    }

    [Test]
    public void Roster_FiltersByStage()
    {
        ModeSpec mode = Mode(DesignRoster);
        var buffer = new RosterEntry[8];

        int count = mode.RosterFor(3, buffer);

        // The Bloater is not eligible until 4, which is the whole of GD §8.2's pacing: a stage-3
        // wave is composed from a vocabulary of two.
        Assert.That(count, Is.EqualTo(2));
        Assert.That(buffer[0].SpecId, Is.EqualTo(new ContentId(HuskId)));
        Assert.That(buffer[1].SpecId, Is.EqualTo(new ContentId(SpitterId)));

        // The boundary is inclusive: introduced *at* 4 means eligible at 4.
        Assert.That(mode.RosterFor(4, buffer), Is.EqualTo(3));

        // And stage 1 is the Husk alone, which is what a first wave has to be.
        Assert.That(mode.RosterFor(1, buffer), Is.EqualTo(1));
        Assert.That(buffer[0].SpecId, Is.EqualTo(new ContentId(HuskId)));
    }

    [Test]
    public void Roster_OrderIsRosterOrder()
    {
        // Authored out of stage order on purpose. The composer reads this list to pick what to
        // spawn, so "in roster order" has to mean the order a designer typed rather than the
        // order the stages happen to run in — otherwise the answer would silently depend on how
        // the schedule was sorted, and two authorings of the same mode would compose differently.
        ModeSpec mode = Mode(new[]
        {
            new RosterEntry(new ContentId(BloaterId), 4),
            new RosterEntry(new ContentId(HuskId), 1),
            new RosterEntry(new ContentId(SpitterId), 2),
        });

        var buffer = new RosterEntry[8];

        int count = mode.RosterFor(9, buffer);

        Assert.That(count, Is.EqualTo(3));
        Assert.That(buffer[0].SpecId, Is.EqualTo(new ContentId(BloaterId)));
        Assert.That(buffer[1].SpecId, Is.EqualTo(new ContentId(HuskId)));
        Assert.That(buffer[2].SpecId, Is.EqualTo(new ContentId(SpitterId)));

        Assert.That(mode.Roster[0].SpecId, Is.EqualTo(new ContentId(BloaterId)),
            "And the property agrees with the fill.");
    }

    [Test]
    public void Roster_DestinationTooSmall_Throws()
    {
        ModeSpec mode = Mode(DesignRoster);
        var buffer = new RosterEntry[2];

        // Three eligible at stage 4, room for two. Refused rather than truncated: a short buffer
        // would quietly narrow the wave's vocabulary, and a director that silently stops being
        // allowed to spawn a Bloater is a balance bug with no symptom.
        Assert.Throws<ArgumentException>(() => mode.RosterFor(4, buffer));

        // Counted before anything is written, so the caller's buffer is untouched by the refusal.
        Assert.That(buffer[0].SpecId.Value, Is.Null);
        Assert.That(buffer[1].SpecId.Value, Is.Null);
    }

    [Test]
    public void Roster_ExactlySizedBuffer_Fits()
    {
        // The other side of the boundary, and the case the composer actually uses: a buffer sized
        // to the roster is never short, so the guard above must not fire on equality.
        ModeSpec mode = Mode(DesignRoster);
        var buffer = new RosterEntry[3];

        Assert.That(mode.RosterFor(4, buffer), Is.EqualTo(3));
    }

    [Test]
    public void Roster_AllocatesNothing()
    {
        ModeSpec mode = Mode(DesignRoster);

        // A heap array rather than a stackalloc, because a lambda cannot close over a ref struct
        // (Traps §7). It converts to Span<RosterEntry> at the call site inside the measured body,
        // which is the part being measured — that the fill walks the array by index and creates
        // no enumerator.
        var buffer = new RosterEntry[8];

        AllocationAssert.None(() => mode.RosterFor(4, buffer));
    }

    [Test]
    public void Roster_DuplicateId_Throws()
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() => Mode(new[]
        {
            new RosterEntry(new ContentId(HuskId), 1),
            new RosterEntry(new ContentId(HuskId), 3),
        }));

        Assert.That(ex.Message, Does.Contain(HuskId));
    }

    [Test]
    public void Roster_TwoIntroductionsAtOneStage_Throws()
    {
        // GD §8.2: "New enemies arrive one at a time, in a wave where they're the only new
        // thing." It is a design rule before it is a data rule, and it is what lets
        // TryGetIntroduction answer with a single id instead of a list.
        ArgumentException ex = Assert.Throws<ArgumentException>(() => Mode(new[]
        {
            new RosterEntry(new ContentId(SpitterId), 2),
            new RosterEntry(new ContentId(BloaterId), 2),
        }));

        Assert.That(ex.Message, Does.Contain(BloaterId));
    }

    [Test]
    public void Roster_DefaultEntry_Throws()
    {
        // default(RosterEntry) carries a zeroed id straight past the struct's own constructor —
        // a struct always has a zeroed form — so the check is repeated in the spec (AR §18.3).
        Assert.Throws<ArgumentException>(() => Mode(new[] { default(RosterEntry) }));
    }

    [Test]
    public void RosterEntry_Guards()
    {
        Assert.Throws<ArgumentException>(() => new RosterEntry(default, 1));

        // Stages are numbered from 1, so "eligible from the start" is spelled 1 rather than 0.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RosterEntry(new ContentId(HuskId), 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RosterEntry(new ContentId(HuskId), -1));

        var entry = new RosterEntry(new ContentId(HuskId), 4);
        Assert.That(entry.SpecId, Is.EqualTo(new ContentId(HuskId)));
        Assert.That(entry.IntroducedAtStage, Is.EqualTo(4));
    }

    [Test]
    public void Introduction_AtStage()
    {
        ModeSpec mode = Mode(DesignRoster);

        Assert.That(mode.TryGetIntroduction(2, out ContentId specId), Is.True);
        Assert.That(specId, Is.EqualTo(new ContentId(SpitterId)));

        Assert.That(mode.TryGetIntroduction(1, out specId), Is.True);
        Assert.That(specId, Is.EqualTo(new ContentId(HuskId)));
    }

    [Test]
    public void Introduction_None()
    {
        ModeSpec mode = Mode(DesignRoster);

        // Most stages introduce nothing — GD §8.2 names ten out of an endless run — so the false
        // branch is the common one rather than the error case.
        Assert.That(mode.TryGetIntroduction(3, out ContentId specId), Is.False);
        Assert.That(specId.Value, Is.Null);

        Assert.That(mode.TryGetIntroduction(99, out _), Is.False);
    }

    [Test]
    public void HasStage_Endless()
    {
        ModeSpec mode = Mode(DesignRoster);

        Assert.That(mode.IsEndless, Is.True);
        Assert.That(mode.HasStage(1), Is.True);
        Assert.That(mode.HasStage(9999), Is.True);

        // int.MaxValue rather than the authored number, so every comparison reads the same way
        // and nothing has to branch on IsEndless to ask whether a stage exists.
        Assert.That(mode.FinalStage, Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void HasStage_Finite()
    {
        var mode = new ModeSpec(
            new ContentId("mode.trial"),
            new LocKey("mode.trial.name"),
            1,
            false,
            10,
            Scalings.Design(),
            Scalings.Xp(),
            DesignRoster);

        Assert.That(mode.IsEndless, Is.False);
        Assert.That(mode.FinalStage, Is.EqualTo(10));
        Assert.That(mode.HasStage(10), Is.True);
        Assert.That(mode.HasStage(11), Is.False);
    }

    [Test]
    public void HasStage_BeforeStart()
    {
        var mode = new ModeSpec(
            new ContentId("mode.deep"),
            new LocKey("mode.deep.name"),
            3,
            true,
            0,
            Scalings.Design(),
            Scalings.Xp(),
            DesignRoster);

        Assert.That(mode.StartingStage, Is.EqualTo(3));
        Assert.That(mode.HasStage(2), Is.False);
        Assert.That(mode.HasStage(3), Is.True);
    }

    [Test]
    public void Ctor_UnlockedBySelf_Throws()
    {
        // UI-11b rule 4: a place opened by itself could never be opened.
        Assert.Throws<ArgumentException>(
            () => new ModeSpec(
                Id(), Name(), 1, false, 30, Scalings.Design(), Scalings.Xp(), DesignRoster,
                unlockedBy: Id()));
    }

    [Test]
    public void Ctor_Guards()
    {
        Assert.Throws<ArgumentException>(
            () => new ModeSpec(default, Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ModeSpec(Id(), Name(), 0, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster));

        // A finite mode whose last stage is before its first has no stages at all — which would
        // otherwise be a run that starts and immediately has nowhere to be.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ModeSpec(Id(), Name(), 5, false, 4, Scalings.Design(), Scalings.Xp(), DesignRoster));

        Assert.Throws<ArgumentNullException>(
            () => new ModeSpec(Id(), Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), null));

        // The scaling is required as of M2-03, and null rather than a default is the one shape
        // that could arrive: a mode with no difficulty model affords nothing at every depth and
        // its enemies never get harder, which reads as a director bug rather than as content.
        Assert.Throws<ArgumentNullException>(
            () => new ModeSpec(Id(), Name(), 1, true, 0, null, Scalings.Xp(), DesignRoster));

        // The endless flag wins over the number beside it: an endless mode ignores finalStage
        // rather than being refused for it, because "endless" is what the designer said.
        Assert.DoesNotThrow(
            () => new ModeSpec(Id(), Name(), 5, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster));
    }

    [Test]
    public void Scaling_IsWhatItWasGiven()
    {
        // The mode's, not the game's — GD §4.5's rule, and the reason the curves sit here rather
        // than in the director: a Boss Rush would have a flat budget and no concurrency ramp.
        ScalingSpec scaling = Scalings.Design();

        ModeSpec mode = new ModeSpec(Id(), Name(), 1, true, 0, scaling, Scalings.Xp(), DesignRoster);

        Assert.That(mode.Scaling, Is.SameAs(scaling),
            "Held, not copied: a ScalingSpec is immutable, so sharing one is what a spec does.");
    }

    // ---- GD §15's income, the mode's as of M6-01a -------------------------------------------------

    [Test]
    public void Essence_IsWhatItWasGiven()
    {
        // Beside the Overflow block and last after it, for that block's reason: what a mode *pays*
        // is as much a statement about itself as how fast it levels you (GD §4.5, M6-01a rule 2).
        ModeSpec mode = new ModeSpec(
            Id(), Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster,
            essence: new EssenceSpec(11, 3, 7, 41));

        Assert.That(mode.Essence.PerStageBase, Is.EqualTo(11));
        Assert.That(mode.Essence.PerStageDepth, Is.EqualTo(3));
        Assert.That(mode.Essence.PerElite, Is.EqualTo(7), "authored with no payer — rule 2.");
        Assert.That(mode.Essence.PerBoss, Is.EqualTo(41));
    }

    // ---- GD §13.3's shop, the mode's as of M6-02b ------------------------------------------------

    [Test]
    public void Sanctum_RefusesANegativePriceOrAZeroMagnitude()
    {
        // Each field in turn, and each refusal names it — a designer reads the parameter name, not
        // the position. Negative for the four prices; zero, negative, NaN and infinity for the two
        // magnitudes, because a heal worth NaN is found by a player paying for it.
        AssertRefuses("rerollPrice", () => new SanctumSpec(-1, 40, 40, 30f, 60, 15f));
        AssertRefuses("banishPrice", () => new SanctumSpec(25, -1, 40, 30f, 60, 15f));
        AssertRefuses("healPrice", () => new SanctumSpec(25, 40, -1, 30f, 60, 15f));
        AssertRefuses("cleansePrice", () => new SanctumSpec(25, 40, 40, 30f, -1, 15f));

        foreach (float bad in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
        {
            AssertRefuses("healAmount", () => new SanctumSpec(25, 40, 40, bad, 60, 15f));
            AssertRefuses("cleanseAmount", () => new SanctumSpec(25, 40, 40, 30f, 60, bad));
        }

        // A free service is a legal statement, like a mode that pays nothing: prices may be zero.
        Assert.DoesNotThrow(() => new SanctumSpec(0, 0, 0, 30f, 0, 15f));

        // And the block rides on the mode, optional and last, exactly as given.
        ModeSpec mode = new ModeSpec(
            Id(), Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster,
            sanctum: new SanctumSpec(25, 40, 40, 30f, 60, 15f));

        Assert.That(mode.Sanctum.RerollPrice, Is.EqualTo(25));
        Assert.That(mode.Sanctum.CleanseAmount, Is.EqualTo(15f));
        Assert.That(Mode(DesignRoster).Sanctum.HealPrice, Is.Zero, "omitted, it is default — rule 1.");
    }

    private static void AssertRefuses(string field, TestDelegate construct)
    {
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(construct, field);

        Assert.That(thrown.ParamName, Is.EqualTo(field));
    }

    [Test]
    public void Mode_WithoutABlockIsUnchanged()
    {
        // **Optional and last, which is placement rather than importance** (M6-01a rule 2):
        // `new ModeSpec(...)` has sixty-three call sites across forty-four files, so placing
        // `essence` anywhere but last would have moved every one of them for a block only the
        // shipped asset fills. Omitted it is `default(EssenceSpec)` — a mode that pays nothing,
        // which is the honest reading of a mode that never mentioned an economy, and legal content
        // rather than a hole (so the constructor makes no second check of it).
        ModeSpec mode = Mode(DesignRoster);

        Assert.That(mode.Essence.PerStageBase, Is.Zero);
        Assert.That(mode.Essence.PerStageDepth, Is.Zero);
        Assert.That(mode.Essence.PerElite, Is.Zero);
        Assert.That(mode.Essence.PerBoss, Is.Zero);

        // And the other half of the claim, which is the half a defaulted argument can break: every
        // property this mode had before the widening still says what it said. A row that only
        // checked the four zeroes would pass against a constructor that had quietly dropped the
        // overflow block into the essence slot.
        Assert.That(mode.Id, Is.EqualTo(Id()));
        Assert.That(mode.NameKey, Is.EqualTo(Name()));
        Assert.That(mode.StartingStage, Is.EqualTo(1));
        Assert.That(mode.IsEndless, Is.True);
        Assert.That(mode.FinalStage, Is.EqualTo(int.MaxValue));
        Assert.That(mode.Scaling, Is.Not.Null);
        Assert.That(mode.Xp.IsAuthored, Is.True);
        Assert.That(mode.Roster.Count, Is.EqualTo(3));
        Assert.That(mode.Arenas, Is.Empty);
        Assert.That(mode.BossRoster, Is.Empty);
    }

    [Test]
    public void Ctor_CopiesRoster()
    {
        var list = new List<RosterEntry>(DesignRoster);

        ModeSpec mode = Mode(list);
        list.Clear();

        Assert.That(mode.Roster.Count, Is.EqualTo(3));
    }

    [Test]
    public void Ctor_EmptyRoster_IsLegal()
    {
        // Legal on purpose: a mode whose arena content comes entirely from its spawn plan has
        // nothing to schedule, and RosterFor already answers 0 for any stage before the first
        // introduction — so an empty roster is not a new shape for a caller to handle.
        ModeSpec mode = Mode(Array.Empty<RosterEntry>());

        Assert.That(mode.Roster, Is.Empty);
        Assert.That(mode.RosterFor(9, new RosterEntry[4]), Is.Zero);
        Assert.That(mode.TryGetIntroduction(1, out _), Is.False);
    }

    [Test]
    public void Roster_CannotBeWrittenThrough()
    {
        // The property is a wrapper, not the array. Exposed as the array it is, an
        // IReadOnlyList<T> casts straight back to RosterEntry[] and the copy above protects
        // nothing — the same guard ContentCatalog and SpawnPlan make.
        ModeSpec mode = Mode(DesignRoster);

        Assert.That(mode.Roster as RosterEntry[], Is.Null);
    }

    // ---- Arenas (M2-11a rule 3) ----------------------------------------------------------------

    [Test]
    public void ArenaFor_IsStableForAStage()
    {
        ModeSpec mode = WithArenas(8);

        ContentId first = mode.ArenaFor(4, 7);

        Assert.That(mode.ArenaFor(4, 7), Is.EqualTo(first));
        Assert.That(mode.ArenaFor(4, 7), Is.EqualTo(first),
            "A pure function of the seed and the depth — which is what lets a run resumed at stage " +
            "7 land in the arena stage 7 always had, with no saved state at all.");
    }

    [Test]
    public void ArenaFor_DiffersBySeed()
    {
        // A distribution row rather than an identity one: with eight arenas two seeds agreeing on
        // one stage would be a one-in-eight coincidence, and these two do not.
        ModeSpec mode = WithArenas(8);

        Assert.That(mode.ArenaFor(4, 7), Is.Not.EqualTo(mode.ArenaFor(4, 8)));
    }

    [Test]
    public void ArenaFor_NeverRepeatsConsecutively()
    {
        // Two arenas, twenty stages: the strictest version of the rule, because with a roster this
        // narrow every raw collision has to be stepped away from.
        ModeSpec mode = WithArenas(2);

        ContentId previous = default;

        for (int stage = 1; stage <= 20; stage++)
        {
            ContentId arena = mode.ArenaFor(stage, 99);

            Assert.That(arena, Is.Not.EqualTo(previous),
                $"Stage {stage} repeats the room stage {stage - 1} was fought in.");

            previous = arena;
        }
    }

    [Test]
    public void ArenaFor_SingleEntryRosterRepeats()
    {
        // The one case the no-repeat rule cannot apply to, and it answers rather than throwing:
        // there is nowhere else to go.
        ModeSpec mode = WithArenas(1);

        Assert.That(mode.ArenaFor(1, 3), Is.EqualTo(mode.ArenaFor(2, 3)));
    }

    [Test]
    public void ArenaFor_EmptyRoster_IsDefault()
    {
        // A mode with no arena roster leaves every stage in whatever the scene was dressed with —
        // every M0 and M1 grey box, and every core fixture.
        Assert.That(Mode(DesignRoster).ArenaFor(1, 7).Value, Is.Null);
    }

    [Test]
    public void ArenaFor_StageBelowOne_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WithArenas(2).ArenaFor(0, 7));
    }

    [Test]
    public void ArenaFor_AllocatesNothing()
    {
        ModeSpec mode = WithArenas(8);

        AllocationAssert.None(() => mode.ArenaFor(4, 7), 10_000);
    }

    [Test]
    public void Ctor_CopiesArenas()
    {
        var list = new List<ArenaEntry>
        {
            new ArenaEntry(new ContentId("arena.a")),
            new ArenaEntry(new ContentId("arena.b")),
        };

        ModeSpec mode = WithArenas(list);

        list.Clear();

        Assert.That(mode.Arenas.Count, Is.EqualTo(2));
        Assert.That(mode.Arenas as ArenaEntry[], Is.Null,
            "And handed out as a wrapper rather than as the array, like the roster beside it.");
    }

    [Test]
    public void Ctor_BadArena_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => WithArenas(new ArenaEntry[1]),
            "An entry that names no arena is a row somebody left blank.");

        Assert.Throws<ArgumentException>(
            () => WithArenas(new[] { new ArenaEntry(new ContentId("arena.a")), new ArenaEntry(new ContentId("arena.a")) }),
            "ArenaFor steps by index to avoid repeating a room, so a duplicate would let it step " +
            "onto itself.");
    }

    // ---- Spans (M7-05d) --------------------------------------------------------------------------

    [Test]
    public void ArenaEntry_OmittedSpanIsEveryStage()
    {
        var entry = new ArenaEntry(new ContentId("arena.a"));

        Assert.That(entry.FirstStage, Is.EqualTo(1));
        Assert.That(entry.LastStage, Is.EqualTo(ArenaEntry.NoLastStage));
        Assert.That(entry.IsOpenAt(1), Is.True);
        Assert.That(entry.IsOpenAt(10_000), Is.True,
            "Omitted, a span is what every arena row meant before spans existed (rule 1).");
    }

    [Test]
    public void ArenaEntry_RefusesABadSpan()
    {
        var id = new ContentId("arena.a");

        Assert.Throws<ArgumentOutOfRangeException>(() => new ArenaEntry(id, 0),
            "Stages are numbered from 1.");
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArenaEntry(id, 5, 4),
            "A span that ends before it starts is a room nobody can be sent to.");
        Assert.Throws<ArgumentException>(() => new ArenaEntry(default, 1, 4));
    }

    [Test]
    public void Ctor_DefaultArenaEntry_Throws()
    {
        // default(ArenaEntry) never passed the constructor above, so the roster copy is the other
        // end of AR §18.3's both-ends rule.
        Assert.Throws<ArgumentException>(
            () => WithArenas(new[] { new ArenaEntry(new ContentId("arena.a")), default }));
    }

    [Test]
    public void ArenaFor_OnlyPicksRoomsOpenAtTheStage()
    {
        ModeSpec mode = WithArenas(SmallThenLarge());

        for (int seed = 0; seed < 40; seed++)
        {
            for (int stage = 1; stage <= 12; stage++)
            {
                string arena = mode.ArenaFor(stage, seed).Value;

                if (stage > 4)
                {
                    Assert.That(arena, Is.Not.EqualTo("arena.small"),
                        $"Seed {seed} sent stage {stage} to a room that closes after stage 4.");
                }

                if (stage < 5)
                {
                    Assert.That(arena, Is.Not.EqualTo("arena.late"),
                        $"Seed {seed} sent stage {stage} to a room that opens at stage 5.");
                }
            }
        }
    }

    [Test]
    public void ArenaFor_NeverRepeatsAcrossAWindowEdge()
    {
        // Two rooms are open at every stage of this roster, so the no-repeat rule applies at every
        // stage — including 4 → 5, where the room the walk is stepping away from may have closed.
        ModeSpec mode = WithArenas(SmallThenLarge());

        for (int seed = 0; seed < 40; seed++)
        {
            ContentId previous = default;

            for (int stage = 1; stage <= 30; stage++)
            {
                ContentId arena = mode.ArenaFor(stage, seed);

                Assert.That(arena, Is.Not.EqualTo(previous),
                    $"Seed {seed}: stage {stage} repeats the room stage {stage - 1} was fought in.");

                previous = arena;
            }
        }
    }

    [Test]
    public void ArenaFor_ALoneOpenRoomRepeats()
    {
        ModeSpec mode = WithArenas(new[]
        {
            new ArenaEntry(new ContentId("arena.first"), 1, 3),
            new ArenaEntry(new ContentId("arena.rest"), 4),
        });

        for (int stage = 1; stage <= 3; stage++)
        {
            Assert.That(mode.ArenaFor(stage, 11).Value, Is.EqualTo("arena.first"),
                "One room open, so it is the room — repeating, as a roster of one always has.");
        }

        Assert.That(mode.ArenaFor(4, 11).Value, Is.EqualTo("arena.rest"));
    }

    [TestCase(2, 1, "1010101010101010")]
    [TestCase(2, 7, "0101010101010101")]
    [TestCase(2, 99, "1010101010101010")]
    [TestCase(2, -5, "0101010101010101")]
    [TestCase(2, 123456, "1010101010101010")]
    [TestCase(3, 1, "2020101212021202")]
    [TestCase(3, 7, "1202121201012101")]
    [TestCase(3, 99, "2021201202021020")]
    [TestCase(3, -5, "2012101202020202")]
    [TestCase(3, 123456, "2102010120212012")]
    [TestCase(8, 1, "7013720543210272")]
    [TestCase(8, 7, "4756375301210601")]
    [TestCase(8, 99, "5126505231204527")]
    [TestCase(8, -5, "6136173601567626")]
    [TestCase(8, 123456, "7361012305076470")]
    public void ArenaFor_AnOpenRosterPicksWhatItPickedBefore(int count, int seed, string before)
    {
        // Recorded from the pre-span walk on 2026-09-27, stages 1-16, one digit per stage: the row
        // index of the room picked. Rule 3 — a roster that never mentions a span, which is Descent's,
        // lands every seed where it always did, so no saved run resumes in a different room.
        ModeSpec mode = WithArenas(count);

        var picked = new System.Text.StringBuilder();

        for (int stage = 1; stage <= 16; stage++)
        {
            string id = mode.ArenaFor(stage, seed).Value;
            picked.Append(id[^1]);
        }

        Assert.That(picked.ToString(), Is.EqualTo(before));
    }

    [Test]
    public void Ctor_AGapBetweenWindowsThrows()
    {
        var thrown = Assert.Throws<ArgumentException>(() => WithArenas(new[]
        {
            new ArenaEntry(new ContentId("arena.a"), 1, 4),
            new ArenaEntry(new ContentId("arena.b"), 6),
        }));

        StringAssert.Contains("stage 5", thrown.Message,
            "The message names the stage with no room, which is what a designer has to widen.");
    }

    [Test]
    public void Ctor_AnEndlessModeWhoseRoomsCloseThrows()
    {
        var thrown = Assert.Throws<ArgumentException>(
            () => WithArenas(new[] { new ArenaEntry(new ContentId("arena.a"), 1, 10) }));

        StringAssert.Contains("stage 11", thrown.Message);
    }

    [Test]
    public void Ctor_AFiniteModeNeedsOnlyItsOwnStages()
    {
        // A trial of ten stages whose one room closes after its tenth is complete, not short.
        var arenas = new[] { new ArenaEntry(new ContentId("arena.a"), 1, 10) };

        Assert.That(
            () => new ModeSpec(Id(), Name(), 1, false, 10, Scalings.Design(), Scalings.Xp(), DesignRoster, arenas),
            Throws.Nothing);
    }

    [Test]
    public void Ctor_AModeStartingDeepNeedsNoRoomBeforeIt()
    {
        // The coverage check starts at the mode's first stage, so a mode entered at 5 is not refused
        // for having nothing open at 1-4 — and the walk carries no room through those stages.
        var arenas = new[]
        {
            new ArenaEntry(new ContentId("arena.a"), 5),
            new ArenaEntry(new ContentId("arena.b"), 5),
        };

        var mode = new ModeSpec(Id(), Name(), 5, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster, arenas);

        Assert.That(mode.ArenaFor(5, 3).Value, Is.Not.Null);
        Assert.That(mode.ArenaFor(2, 3).Value, Is.Null, "No room is open at a stage the mode does not have.");
    }

    [Test]
    public void ArenaFor_WithWindows_AllocatesNothing()
    {
        ModeSpec mode = WithArenas(SmallThenLarge());

        AllocationAssert.None(() => mode.ArenaFor(9, 7), 10_000);
    }

    [Test]
    public void BossRow_CycleOrStage_NeverBoth()
    {
        var id = new ContentId("boss.croaker");
        Assert.That(new BossRosterEntry(id, 5).AtStage, Is.Zero);
        Assert.That(new BossRosterEntry(id, 0, 10).EveryNStages, Is.Zero);
        Assert.That(new BossRosterEntry(id, 0, 10).AtStage, Is.EqualTo(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossRosterEntry(id, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossRosterEntry(id, 5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossRosterEntry(id, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossRosterEntry(id, -1, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossRosterEntry(id, 5, -1));
        Assert.Throws<ArgumentException>(() => BossMode(new[] { default(BossRosterEntry) }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BossRoster_StageRowWins_WhateverTheOrder(bool reverse)
    {
        var croaker = new ContentId("boss.croaker");
        var mother = new ContentId("boss.mother");
        var rows = new[] { new BossRosterEntry(croaker, 5), new BossRosterEntry(mother, 0, 10) };
        if (reverse)
        {
            Array.Reverse(rows);
        }

        ModeSpec mode = BossMode(rows);
        foreach (int stage in new[] { 5, 10, 15, 20 })
        {
            Assert.That(mode.TryGetBossFor(stage, out ContentId boss), Is.True);
            Assert.That(boss, Is.EqualTo(stage == 10 ? mother : croaker));
        }
    }

    [Test]
    public void BossRoster_RefusesTwoOnAStage_OrAStageItLacks()
    {
        var first = new ContentId("boss.first");
        var second = new ContentId("boss.second");
        Assert.Throws<ArgumentException>(() => BossMode(new[]
        {
            new BossRosterEntry(first, 0, 10), new BossRosterEntry(second, 0, 10),
        }));
        Assert.Throws<ArgumentException>(() => BossMode(new[] { new BossRosterEntry(first, 0, 99) }));
        Assert.Throws<ArgumentException>(() => BossMode(new[] { new BossRosterEntry(first, 0, 1) }, startingStage: 2));
        Assert.Throws<ArgumentException>(() => BossMode(new[]
        {
            new BossRosterEntry(first, 5), new BossRosterEntry(second, 5),
        }));
        Assert.That(() => BossMode(new[]
        {
            new BossRosterEntry(first, 0, 10), new BossRosterEntry(second, 0, 20),
        }), Throws.Nothing, "Stage rows do not share a cycle interval of zero.");
    }

    [Test]
    public void BossRoster_ScriptOnAStageRow_IsRefused()
    {
        var stage = new ScriptedStage(10, new[] { new ScriptedSpawn(1, DesignRoster[0].SpecId, 1) });
        Assert.Throws<ArgumentException>(() => BossMode(
            new[] { new BossRosterEntry(new ContentId("boss.mother"), 0, 10) }, new[] { stage }));
    }

    [TestCase(false, "boss.warden")]
    [TestCase(true, "boss.croaker")]
    public void BossRoster_CycleOnly_AnswersAsBefore(bool finite, string bossId)
    {
        var id = new ContentId(bossId);
        var mode = new ModeSpec(Id(), Name(), 1, !finite, finite ? 30 : 0,
            Scalings.Design(), Scalings.Xp(), DesignRoster,
            bossRoster: new[] { new BossRosterEntry(id, 5) });
        for (int stage = 1; stage <= 40; stage++)
        {
            bool found = mode.TryGetBossFor(stage, out ContentId boss);
            Assert.That(found, Is.EqualTo(stage % 5 == 0), $"Stage {stage}");
            Assert.That(boss, Is.EqualTo(found ? id : default));
        }
    }

    [Test]
    public void Roster_RetiredEntryLeavesFromItsStage()
    {
        ModeSpec mode = Mode(new[]
        {
            new RosterEntry(new ContentId(HuskId), 1, 21),
            new RosterEntry(new ContentId(SpitterId), 2),
        });
        var buffer = new RosterEntry[4];

        Assert.That(mode.RosterFor(20, buffer), Is.EqualTo(2));
        Assert.That(buffer[0].SpecId, Is.EqualTo(new ContentId(HuskId)));

        // Retired *at* 21 means gone at 21: the boundary is exclusive, the mirror of introduction.
        Assert.That(mode.RosterFor(21, buffer), Is.EqualTo(1));
        Assert.That(buffer[0].SpecId, Is.EqualTo(new ContentId(SpitterId)));
        Assert.That(mode.Roster[0].RetiredAtStage, Is.EqualTo(21));
        Assert.That(mode.Roster[1].RetiredAtStage, Is.Zero, "0 = never retired.");
    }

    [Test]
    public void Roster_RefusesRetireAtOrBeforeIntro()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RosterEntry(new ContentId(HuskId), 21, 21));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RosterEntry(new ContentId(HuskId), 21, 20));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RosterEntry(new ContentId(HuskId), 21, -1));
        Assert.DoesNotThrow(() => new RosterEntry(new ContentId(HuskId), 21, 22));
    }

    [Test]
    public void Roster_SharedStageNeedsAScript()
    {
        RosterEntry[] shared =
        {
            new RosterEntry(new ContentId(HuskId), 1),
            new RosterEntry(new ContentId(SpitterId), 4),
            new RosterEntry(new ContentId(BloaterId), 4),
        };
        var script = new ScriptedStage(4, new[]
        {
            new ScriptedSpawn(1, new ContentId(SpitterId), 2),
            new ScriptedSpawn(2, new ContentId(BloaterId), 2),
        });

        Assert.DoesNotThrow(() => new ModeSpec(Id(), Name(), 1, true, 0, Scalings.Design(),
            Scalings.Xp(), shared, scriptedStages: new[] { script }));

        // Unscripted, GD §8.2's refusal stands, and a script on another stage does not excuse it.
        Assert.Throws<ArgumentException>(() => Mode(shared));
        var elsewhere = new ScriptedStage(3, new[] { new ScriptedSpawn(1, new ContentId(HuskId), 2) });
        Assert.Throws<ArgumentException>(() => new ModeSpec(Id(), Name(), 1, true, 0,
            Scalings.Design(), Scalings.Xp(), shared, scriptedStages: new[] { elsewhere }));
    }

    private ModeSpec BossMode(
        BossRosterEntry[] rows, ScriptedStage[] scripts = null, int startingStage = 1) =>
        new ModeSpec(Id(), Name(), startingStage, false, 30, Scalings.Design(), Scalings.Xp(),
            DesignRoster, bossRoster: rows, scriptedStages: scripts);

    private static ContentId Id() => new ContentId(DescentId);

    private static LocKey Name() => new LocKey("mode.descent.name");

    private static ModeSpec Mode(IReadOnlyList<RosterEntry> roster) =>
        new ModeSpec(Id(), Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), roster);

    /// <summary>A mode with <paramref name="count"/> open arenas named <c>arena.a0</c> onwards.</summary>
    private static ModeSpec WithArenas(int count)
    {
        var arenas = new ArenaEntry[count];

        for (int i = 0; i < count; i++)
        {
            arenas[i] = new ArenaEntry(new ContentId($"arena.a{i}"));
        }

        return WithArenas(arenas);
    }

    /// <summary>An endless mode from stage 1 with exactly these arena rows.</summary>
    private static ModeSpec WithArenas(IReadOnlyList<ArenaEntry> arenas) =>
        new ModeSpec(Id(), Name(), 1, true, 0, Scalings.Design(), Scalings.Xp(), DesignRoster, arenas);

    /// <summary>
    /// A small room for stages 1–4, one open throughout, and one from stage 5 — the Jungle's shape
    /// with a room that never closes, so two are open at every stage.
    /// </summary>
    private static ArenaEntry[] SmallThenLarge() => new[]
    {
        new ArenaEntry(new ContentId("arena.small"), 1, 4),
        new ArenaEntry(new ContentId("arena.open")),
        new ArenaEntry(new ContentId("arena.late"), 5),
    };
}
