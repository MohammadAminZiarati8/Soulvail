using System;
using System.Collections.Generic;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;

namespace Soulvail.Core.Save;

/// <summary>
/// Whether a file this build did not write can still be read, and what it becomes. See AR §11.6
/// and <see href="../../../../Docs/adr/0007-save-store-async-local-first-versioned.md">ADR-0007</see>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Static, and not a violation of the no-statics rule.</b> What ADR-0002 and AR §13 ban is
/// static <em>mutable</em> state and service location — reachable-from-anywhere handles that make
/// composition a lie. This class has no fields to mutate, nothing to reset under a disabled domain
/// reload, and ADR-0007 specifies migrations as <em>"pure core functions"</em> in as many words.
/// <c>Migrations_HoldsNoState</c> is what keeps that true rather than remembered.
/// </para>
/// <para>
/// <b>The run chain has three steps as of M6-01b, and M3-07b is where more than one of them first
/// ran on one document.</b> It shipped at v1 with nothing to migrate, on the strength of
/// <c>Chain_IsUnbrokenFromOldestToCurrent</c> — the row that fails the day a
/// <c>CurrentVersion</c> is bumped without a step being written, and the only mechanism in the
/// project that makes AR §11.6's promise self-enforcing rather than remembered. It is also the trap
/// ledger row 2 exists for: <b>a field and its step must ship in one PR</b>, because a PR with only
/// the field merges green — a v1 file still decodes.
/// </para>
/// <para>
/// <b>The profile chain has three steps as of M6-09a, and its third is the one migration in the
/// project that writes content rather than an empty opening state</b> — see the v3 → v4 step.
/// M4-05b is where it first ran more than one step on one document.
/// <see cref="MigrateProfile"/> was the identity from M2-13b until v2, on the strength of the same
/// self-enforcing row — and <b>the two formats version
/// independently</b>, so the profile gaining Shards at v3 left
/// <see cref="RunSnapshot.CurrentVersion"/> alone and touched no run on any device (M2-13b, M3-09c
/// rule 2, M4-05b rule 4). <b>M6-01b is where the two numbers part company</b> — the run reaches 4
/// and the profile stays at 3 until M6-09a — which is what their having been equal between M4-05b
/// and here was always a coincidence of arithmetic about.
/// </para>
/// <para>
/// <b>The steps run in order and each rebuilds at its own version</b>, which is what lets a v1
/// document walk through all three and arrive at v4 rather than at v2 with a v4 number on it. Each
/// step reads <c>current</c> — never <c>decoded</c> — so each is handed what the one before it
/// produced; that is the single line of discipline the whole chain rests on, and
/// <c>Migrate_V1_RunsEveryStepInOrder</c> is the row that notices if a later step is ever written
/// against the original instead.
/// </para>
/// <para>
/// <b>The signature takes and returns the current DTO</b>, so a future version that only
/// <em>adds</em> fields is decoded with documented defaults and fixed up by its step. A version
/// that renames or retypes a field needs a versioned mirror in the adapter and a wider signature
/// than this, and that is a deliberate future change this shape does not pretend to have solved.
/// </para>
/// </remarks>
public static class SaveMigrations
{
    /// <summary>The oldest run format on disk this build still understands.</summary>
    public const int OldestSupportedRunVersion = 1;

    /// <summary>The oldest profile format on disk this build still understands.</summary>
    public const int OldestSupportedProfileVersion = 1;

    /// <summary>
    /// Whether there is an unbroken chain of steps from <paramref name="version"/> up to
    /// <see cref="RunSnapshot.CurrentVersion"/>.
    /// </summary>
    /// <remarks>
    /// False for 0 — the version <c>default(RunSnapshot)</c> carries and no writer can produce, so
    /// it means <em>never written</em> — false for anything below
    /// <see cref="OldestSupportedRunVersion"/>, and false for anything <em>newer</em> than this
    /// build writes. The last of those is the one worth saying out loud: a downgraded build must
    /// refuse a v2 file rather than read it as though the fields it does not know were absent.
    /// </remarks>
    public static bool CanReadRun(int version)
    {
        return version >= OldestSupportedRunVersion && version <= RunSnapshot.CurrentVersion;
    }

    /// <summary>
    /// Whether there is an unbroken chain of steps from <paramref name="version"/> up to
    /// <see cref="PlayerProfile.CurrentVersion"/>. Mirrors <see cref="CanReadRun"/> exactly.
    /// </summary>
    /// <remarks>
    /// A second method rather than one taking a version floor, because the two formats version
    /// independently: the profile gaining Shards at v3 (M4-05b) had no reason to bump the run
    /// format, and the run reaching v4 at M6-01b has none to bump the profile — M6-09a is the
    /// profile's own one bump. A shared gate would make every reader guess which number it was being
    /// asked about, which is the confusion the two <c>CurrentVersion</c>s both reading 3 for one
    /// milestone invited.
    /// </remarks>
    public static bool CanReadProfile(int version)
    {
        return version >= OldestSupportedProfileVersion && version <= PlayerProfile.CurrentVersion;
    }

    /// <summary>
    /// Brings a decoded run of <paramref name="version"/> up to
    /// <see cref="RunSnapshot.CurrentVersion"/>. The identity at the current version.
    /// </summary>
    /// <param name="version">The format <paramref name="decoded"/> was read in.</param>
    /// <param name="decoded">The snapshot as the adapter decoded it.</param>
    /// <exception cref="NotSupportedException">
    /// <see cref="CanReadRun"/> is false for <paramref name="version"/>. A throw rather than a
    /// null, because by here the caller has already asked the gate: reaching this with a refused
    /// version is a bug in the adapter, not a corrupt file.
    /// </exception>
    public static RunSnapshot MigrateRun(int version, in RunSnapshot decoded)
    {
        if (!CanReadRun(version))
        {
            throw new NotSupportedException(
                $"Run format version {version} cannot be read by this build, which understands " +
                $"{OldestSupportedRunVersion} to {RunSnapshot.CurrentVersion}. Ask CanReadRun " +
                "before migrating.");
        }

        RunSnapshot current = decoded;

        // **v1 → v2: a run that was unlevelled by construction.** v1 had no level, no experience,
        // no picks owed and no tree, so its v2 form is the opening state of a run: level 1 and
        // nothing earned. Written unconditionally rather than from what the adapter decoded — a v1
        // document that somehow carried a level is still a v1 document, and gets v1's meaning
        // (M3-01b rule 3). Every v1 field is kept exactly as it was read.
        //
        // Each later version adds one `if (version < n) { ... }` below this, in order, rebuilding
        // at n so the next step is handed the shape it expects — and a fixture test beside it.
        if (version < 2)
        {
            current = new RunSnapshot(
                2,
                current.ModeId,
                current.CharacterId,
                current.Seed,
                current.StageIndex,
                current.Random,
                current.PlayerHp,
                current.PlayerShield,
                current.RunTime,
                current.WrittenAt,
                level: 1,
                xp: 0f,
                pendingLevelUps: 0,
                Array.Empty<ContentId>(),
                new ContentId[SkillRunner.MaxManualSlots],
                default,
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>());
        }

        // **v2 → v3: a run that had no loadout by construction.** v2 had no Auto/Manual state at
        // all, so its v3 form is four empty slots — every skill on Auto, which is also CC §6.1's
        // default. That is what makes a migrated run indistinguishable from a fresh one on this
        // axis and needs no special case anywhere above the DTO. Written unconditionally rather
        // than from what the adapter decoded, for the step above's reason (M3-01b rule 3): a v2
        // document that somehow carried slots is still a v2 document. Every v2 field is kept as it
        // was read — including the four v1 → v2 wrote a moment ago, which is what makes this the
        // first chain in the project that actually runs two steps in sequence.
        if (version < 3)
        {
            current = new RunSnapshot(
                3,
                current.ModeId,
                current.CharacterId,
                current.Seed,
                current.StageIndex,
                current.Random,
                current.PlayerHp,
                current.PlayerShield,
                current.RunTime,
                current.WrittenAt,
                current.Level,
                current.Xp,
                current.PendingLevelUps,
                current.TakenNodeIds,
                new ContentId[SkillRunner.MaxManualSlots],
                default,
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>());
        }

        // **v3 → v4: a run that had no economy by construction.** v3 had no Essence, no Veilrot, no
        // reroll counters, no banishes, no Pacts and no Ordeals — none of the mechanics existed — so
        // its v4 form is `default(RunEconomy)` and three empty lists, which is exactly the opening
        // state of a fresh run. That is what makes this step one token per field rather than an
        // arithmetic problem (M6-01b rule 5). Written unconditionally rather than from what the
        // adapter decoded, for the two steps above's reason (M3-01b rule 3): a v3 document that
        // somehow carried an Essence field is still a v3 document and gets v3's meaning. Every v3
        // field is kept as it was read — including the ones the two earlier steps may have written a
        // moment ago, which is what makes the chain three deep rather than three separate answers.
        if (version < 4)
        {
            current = new RunSnapshot(
                4,
                current.ModeId,
                current.CharacterId,
                current.Seed,
                current.StageIndex,
                current.Random,
                current.PlayerHp,
                current.PlayerShield,
                current.RunTime,
                current.WrittenAt,
                current.Level,
                current.Xp,
                current.PendingLevelUps,
                current.TakenNodeIds,
                current.ManualSkillIds,
                default,
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>());
        }

        if (version < 5)
        {
            // v5 expands the manual identity list from four slots to six arc circles.
            current = new RunSnapshot(5, current.ModeId, current.CharacterId, current.Seed,
                current.StageIndex, current.Random, current.PlayerHp, current.PlayerShield,
                current.RunTime, current.WrittenAt, current.Level, current.Xp,
                current.PendingLevelUps, current.TakenNodeIds, current.ManualSkillIds,
                current.Economy, current.BanishedNodeIds, current.PactedNodeIds, current.OrdealIds);
        }

        if (version < 6)
        {
            // v6: BT-01 turned the Beastmaster's Third Axe into Swift Hands. Same node, new id, so
            // a run that took it keeps it under its new name; every other id is left alone.
            current = new RunSnapshot(6, current.ModeId, current.CharacterId, current.Seed,
                current.StageIndex, current.Random, current.PlayerHp, current.PlayerShield,
                current.RunTime, current.WrittenAt, current.Level, current.Xp,
                current.PendingLevelUps, Renamed(current.TakenNodeIds), Renamed(current.ManualSkillIds),
                current.Economy, Renamed(current.BanishedNodeIds), Renamed(current.PactedNodeIds),
                current.OrdealIds);
        }

        if (version < 7)
        {
            // v7: BT-06b put Frenzy in Stampede's Lv-20 slot. Same three ranks, new ids, so a run
            // holding Stampede ranks loads holding the same Frenzy ranks.
            current = new RunSnapshot(7, current.ModeId, current.CharacterId, current.Seed,
                current.StageIndex, current.Random, current.PlayerHp, current.PlayerShield,
                current.RunTime, current.WrittenAt, current.Level, current.Xp,
                current.PendingLevelUps, Frenzied(current.TakenNodeIds), Frenzied(current.ManualSkillIds),
                current.Economy, Frenzied(current.BanishedNodeIds), Frenzied(current.PactedNodeIds),
                current.OrdealIds);
        }

        if (version < 8)
        {
            // v8: BT-07b put Boar in Pack Tactics' Lv-14 slot. Same three ranks, new ids, so a run
            // holding Pack Tactics ranks loads holding the same Boar ranks.
            current = new RunSnapshot(8, current.ModeId, current.CharacterId, current.Seed,
                current.StageIndex, current.Random, current.PlayerHp, current.PlayerShield,
                current.RunTime, current.WrittenAt, current.Level, current.Xp,
                current.PendingLevelUps, Boared(current.TakenNodeIds), Boared(current.ManualSkillIds),
                current.Economy, Boared(current.BanishedNodeIds), Boared(current.PactedNodeIds),
                current.OrdealIds);
        }

        return current;
    }

    private static IReadOnlyList<ContentId> Boared(IReadOnlyList<ContentId> ids)
    {
        if (ids is null)
        {
            return ids;
        }

        var renamed = new ContentId[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            ContentId id = ids[i];
            renamed[i] = id == PackTactics ? Boar : id == PackTactics2 ? Boar2 : id == PackTactics3 ? Boar3 : id;
        }

        return renamed;
    }

    private static IReadOnlyList<ContentId> Frenzied(IReadOnlyList<ContentId> ids)
    {
        if (ids is null)
        {
            return ids;
        }

        var renamed = new ContentId[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            ContentId id = ids[i];
            renamed[i] = id == Stampede ? Frenzy : id == Stampede2 ? Frenzy2 : id == Stampede3 ? Frenzy3 : id;
        }

        return renamed;
    }

    private static IReadOnlyList<ContentId> Renamed(IReadOnlyList<ContentId> ids)
    {
        if (ids is null)
        {
            return ids;
        }

        var renamed = new ContentId[ids.Count];
        for (int i = 0; i < ids.Count; i++)
        {
            renamed[i] = ids[i] == ThirdAxe ? SwiftHands : ids[i];
        }

        return renamed;
    }

    /// <summary>
    /// Brings a decoded profile of <paramref name="version"/> up to
    /// <see cref="PlayerProfile.CurrentVersion"/>. The identity at the current version.
    /// </summary>
    /// <param name="version">The format <paramref name="decoded"/> was read in.</param>
    /// <param name="decoded">The profile as the adapter decoded it.</param>
    /// <exception cref="NotSupportedException">
    /// <see cref="CanReadProfile"/> is false for <paramref name="version"/>.
    /// </exception>
    public static PlayerProfile MigrateProfile(int version, in PlayerProfile decoded)
    {
        if (!CanReadProfile(version))
        {
            throw new NotSupportedException(
                $"Profile format version {version} cannot be read by this build, which understands " +
                $"{OldestSupportedProfileVersion} to {PlayerProfile.CurrentVersion}. Ask " +
                "CanReadProfile before migrating.");
        }

        if (decoded.Version != version)
            throw new ArgumentException("Expected a profile in the declared format.", nameof(decoded));

        PlayerProfile current = decoded;

        // **v1 → v2: a player who has not seen the hint.** A v1 profile was written by a build with
        // no skills in it at all, so there was no first Active to be told about and the callout
        // cannot have been shown — `seenFirstActiveHint: false` is not a default standing in for an
        // unknown, it is the truth about that player. Written unconditionally rather than from what
        // the adapter decoded, for the run chain's reason (M3-01b rule 3): a v1 document that
        // somehow carried the flag is still a v1 document. `hapticsEnabled` is kept exactly as it
        // was read, because that one *is* something the player chose.
        //
        // Each later version adds one `if (version < n) { ... }` below this, in order, rebuilding at
        // n so the next step is handed the shape it expects — and a fixture test beside it.
        if (version < 2)
        {
            current = new PlayerProfile(
                2,
                current.HapticsEnabled,
                seenFirstActiveHint: false,
                shards: 0,
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>(),
                locale: string.Empty,
                Array.Empty<ContentId>(),
                Array.Empty<ModeBest>(),
                default,
                default,
                ArenaProgress.Empty);
        }

        // **v2 → v3: a player who has never been paid for dying.** A v2 profile was written by a
        // build with no payout in it at all — `ShardPayout` is M4-05a's and `ShardsAwarded` had
        // nowhere to land until this task — so `shards: 0` is the truth about that player rather
        // than a default standing in for an unknown. Written unconditionally rather than from what
        // the adapter decoded, for the step above's reason (M3-01b rule 3): a v2 document that
        // somehow carried a number is still a v2 document. Both v2 fields are kept exactly as they
        // were read — including the one v1 → v2 wrote a moment ago, which is what makes this the
        // first profile chain that actually runs two steps in sequence (M4-05b rule 4).
        //
        // The `shards: 0` above is not this step repeated: the v1 → v2 step has to name *every*
        // field the constructor takes, and naming the one it knows nothing about with the value
        // this step would write anyway is what keeps the two steps independent of each other's
        // order. `Migrate_V1RunsEveryStepInOrder` is the row that would notice either way.
        if (version < 3)
        {
            current = new PlayerProfile(
                3,
                current.HapticsEnabled,
                current.SeenFirstActiveHint,
                shards: 0,
                Array.Empty<ContentId>(),
                Array.Empty<ContentId>(),
                locale: string.Empty,
                Array.Empty<ContentId>(),
                Array.Empty<ModeBest>(),
                default,
                default,
                ArenaProgress.Empty);
        }

        // **v3 → v4: a player who owns what their build let them pick — and the one step in this
        // project that is not empty.** A v3 profile has no unlock list, and the shape-driven reading
        // (M3-01b rule 3: a v3 document is a v3 document) would give it an empty one — which takes
        // the Gravecaller away from an install that has been playing it since the `m5` tag. That is
        // `Shards`' failure direction exactly (M4-05b rule 8): **a thing not written is data
        // destroyed.** So this writes the classes a v3 build could pick beside the starter, which
        // needs no entry (M6-09a rule 3), and keeps every v3 field as it was read.
        //
        // **The Emberwright is deliberately not here.** It was free to pick for four unmerged tasks
        // inside M6 and no build played outside that branch ever had it, so grandfathering it would
        // gate nothing in the only install that exists. Two literal ids in a migration is the right
        // amount of content in one, and it is bounded: this step runs once per install and never
        // again mentions a class (M6-09a rule 10).
        //
        // The archetype set and the locale are written empty unconditionally, for the earlier
        // steps' reason: no v3 build recorded a meeting or chose a language. An empty set
        // over-pays on the next Husk rather than under-paying (GD §14.1).
        if (version < 4)
        {
            current = new PlayerProfile(
                4,
                current.HapticsEnabled,
                current.SeenFirstActiveHint,
                current.Shards,
                GrandfatheredCharacterIds,
                Array.Empty<ContentId>(),
                locale: string.Empty,
                Array.Empty<ContentId>(),
                Array.Empty<ModeBest>(),
                default,
                default,
                ArenaProgress.Empty);
        }

        // **v4 → v5: a player who has finished no place and picked nothing.** v4 had no places to
        // finish — the campaign's "choose a place" shape arrived with v5 — so empty lists and no
        // picks are the truth about every v4 install rather than a default standing in for an
        // unknown. Every v4 field is kept exactly as it was read, which is the Shards rule again:
        // the step adds, it never rebuilds what the player already earned.
        if (version < 5)
        {
            current = new PlayerProfile(
                5,
                current.HapticsEnabled,
                current.SeenFirstActiveHint,
                current.Shards,
                current.UnlockedCharacterIds,
                current.MetArchetypeIds,
                current.Locale,
                Array.Empty<ContentId>(),
                Array.Empty<ModeBest>(),
                default,
                default,
                ArenaProgress.Empty);
        }

        // Only boot can validate the separate checkpoint. Leave lineage unbound until then.
        if (version < 6)
        {
            current = new PlayerProfile(
                6, current.HapticsEnabled, current.SeenFirstActiveHint, current.Shards,
                current.UnlockedCharacterIds, current.MetArchetypeIds, current.Locale,
                current.FinishedModeIds, current.BestStages, current.SelectedCharacterId, current.SelectedModeId, ArenaProgress.Empty);
        }

        return current;
    }

    /// <summary>
    /// What a v3 build let an install pick besides the starter — the v3 → v4 step's list.
    /// </summary>
    /// <remarks>
    /// A read-only array, so the one instance can be handed to every migrated profile; the
    /// profile's constructor copies it regardless.
    /// </remarks>
    private static readonly ContentId ThirdAxe = new("skill.beastmaster.third-axe");
    private static readonly ContentId SwiftHands = new("skill.beastmaster.swift-hands");
    private static readonly ContentId Stampede = new("skill.packleader.stampede");
    private static readonly ContentId Stampede2 = new("skill.packleader.stampede-2");
    private static readonly ContentId Stampede3 = new("skill.packleader.stampede-3");
    private static readonly ContentId Frenzy = new("skill.packleader.frenzy");
    private static readonly ContentId Frenzy2 = new("skill.packleader.frenzy-2");
    private static readonly ContentId Frenzy3 = new("skill.packleader.frenzy-3");
    private static readonly ContentId PackTactics = new("skill.packleader.pack-tactics");
    private static readonly ContentId PackTactics2 = new("skill.packleader.pack-tactics-2");
    private static readonly ContentId PackTactics3 = new("skill.packleader.pack-tactics-3");
    private static readonly ContentId Boar = new("skill.packleader.boar");
    private static readonly ContentId Boar2 = new("skill.packleader.boar-2");
    private static readonly ContentId Boar3 = new("skill.packleader.boar-3");

    private static readonly IReadOnlyList<ContentId> GrandfatheredCharacterIds =
        Array.AsReadOnly(new[] { new ContentId("character.gravecaller") });
}
