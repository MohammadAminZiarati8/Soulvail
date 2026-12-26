using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using UnityEngine;

namespace Soulvail.Game.Adapters;

/// <summary>Compare the accepted slot and profile binding under the replacement lease.</summary>
public interface IArenaBoundaryStore : ISaveStore
{
    Task SaveBoundary(ArenaSnapshot snapshot, ArenaSnapshot? expected, ArenaProgress owner);
}

/// <summary>Versioned local JSON. A failed read never authorizes replacement.</summary>
public sealed class LocalJsonSaveStore : IArenaBoundaryStore
{
#if UNITY_EDITOR
    // Isolated storage tests can interrupt an actual replacement without changing
    // permissions or filling the drive. The player has no callback surface.
    public enum WriteStep { Create, Partial, Flushed, Replace, Replaced, Verified, Retire, Retired }
    public Action<string, WriteStep> ObserveWrite { private get; set; }
#endif
    /// <summary>The run snapshot's file name, under the store's directory.</summary>
    public const string RunFileName = "run.json";
    public const string ArenaFileName = "arena.json";

    /// <summary>The player profile's file name, under the store's directory.</summary>
    public const string ProfileFileName = "profile.json";

    /// <summary>
    /// What a half-written file is called while it is being written. Appended to the target's own
    /// name so the two always sit in one directory, which is what makes the rename atomic.
    /// </summary>
    private const string TempSuffix = ".tmp";

    private readonly string _directory;
    private readonly string _runPath;
    private readonly string _profilePath;
    private readonly string _arenaPath;
    private readonly ArenaJson _arena;

    /// <param name="directory">
    /// Where the files live. Created on the first write rather than here: a fresh install has
    /// no save directory, and a constructor that made one would put a folder on disk for a player
    /// who has never saved anything.
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is null, empty or blank.</exception>
    /// <param name="arenaCatalog">Required to resolve an Arena payload. Legacy callers can omit it.</param>
    public LocalJsonSaveStore(string directory, ContentCatalog arenaCatalog = null)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException(
                "A save store needs a directory to write into — Application.persistentDataPath in " +
                "the container, a temporary folder in a test.",
                nameof(directory));
        }

        _directory = directory;
        _runPath = Path.Combine(directory, RunFileName);
        _profilePath = Path.Combine(directory, ProfileFileName);
        _arenaPath = Path.Combine(directory, ArenaFileName);
        _arena = new ArenaJson(arenaCatalog);
    }

    /// <inheritdoc />
    public Task<SaveRead<PlayerProfile>> LoadProfile()
    {
        return Task.FromResult(Read<PlayerProfile>(_profilePath, DecodeProfile));
    }

    /// <inheritdoc />
    public Task SaveProfile(PlayerProfile profile)
    {
        if (profile.Version != PlayerProfile.CurrentVersion)
            return Task.FromException(new ArgumentException("Cannot save an unsupported profile."));

        return Write(_profilePath, prior => EncodeProfile(profile, prior), DecodeProfile);
    }

    private static string EncodeProfile(PlayerProfile profile, SaveRead<PlayerProfile> prior)
    {
        ArenaProgress arena = profile.Arena;
        ArenaProgress previous = prior.HasValue ? prior.Value.Arena : ArenaProgress.Empty;
        if (arena.Lineage == Guid.Empty)
        {
            // Standalone saves without a boot scope must retain any existing identity and deed.
            arena = previous.Lineage == Guid.Empty
                ? new ArenaProgress(Guid.NewGuid(), false, Array.Empty<ArenaBest>())
                : previous;
        }
        if (previous.Lineage == arena.Lineage && previous.Unlocked && !arena.Unlocked)
            throw new IOException("A stale profile cannot revoke Arena access.");
        if (previous.Lineage == arena.Lineage &&
            (arena.SettledSequence < previous.SettledSequence ||
             arena.SettledSequence == previous.SettledSequence &&
             (previous.ActiveAttempt != Guid.Empty && arena.ActiveAttempt != previous.ActiveAttempt ||
              previous.Receipt?.AttemptId != arena.Receipt?.AttemptId ||
              previous.Receipt?.BonusClaimed == true && arena.Receipt?.BonusClaimed != true)))
            throw new IOException("A stale profile cannot replace Arena progress.");

        var mirror = new ProfileMirror
        {
            version = profile.Version,
            hapticsEnabled = profile.HapticsEnabled,
            seenFirstActiveHint = profile.SeenFirstActiveHint,
            shards = profile.Shards,
            unlockedCharacterIds = ToStrings(profile.UnlockedCharacterIds),
            metArchetypeIds = ToStrings(profile.MetArchetypeIds),
            locale = profile.Locale,
            finishedModeIds = ToStrings(profile.FinishedModeIds),
            bestStageModeIds = ToBestModeIds(profile.BestStages),
            bestStages = ToBestStages(profile.BestStages),
            selectedCharacterId = profile.SelectedCharacterId.Value ?? string.Empty,
            selectedModeId = profile.SelectedModeId.Value ?? string.Empty,
            lineage = arena.Lineage.ToString("N"),
            arenaUnlocked = arena.Unlocked,
            arenaHeroIds = new string[arena.Bests.Count],
            arenaBestWaves = new int[arena.Bests.Count],
            arenaActiveAttempt = arena.ActiveAttempt.ToString("N"),
            arenaSettledSequence = arena.SettledSequence,
            arenaReceiptAttempt = (arena.Receipt?.AttemptId ?? Guid.Empty).ToString("N"),
            arenaReceiptHero = arena.Receipt?.HeroId.Value ?? string.Empty,
            arenaReceiptWave = arena.Receipt?.Wave ?? 0,
            arenaBasePaid = arena.Receipt?.BasePaid ?? 0,
            arenaBonusClaimed = arena.Receipt?.BonusClaimed ?? false,
            hasTestStartSeed = arena.TestStartSeed.HasValue,
            testStartSeed = arena.TestStartSeed.GetValueOrDefault(),
        };
        for (int i = 0; i < arena.Bests.Count; i++)
        {
            mirror.arenaHeroIds[i] = arena.Bests[i].HeroId.Value;
            mirror.arenaBestWaves[i] = arena.Bests[i].Wave;
        }

        return JsonUtility.ToJson(mirror);
    }

    /// <inheritdoc />
    public Task<SaveRead<RunSnapshot>> LoadRun()
    {
        return Task.FromResult(Read<RunSnapshot>(_runPath, DecodeRun));
    }

    /// <inheritdoc />
    public Task SaveRun(RunSnapshot run)
    {
        if (!SaveMigrations.CanReadRun(run.Version) || run.ModeId.Value == null ||
            run.ModeId == ArenaSnapshot.Mode || run.CharacterId.Value == null)
            return Task.FromException(new ArgumentException("Cannot save an unsupported or unidentified checkpoint."));

        var mirror = new RunMirror
        {
            version = run.Version,
            modeId = run.ModeId.Value ?? string.Empty,
            characterId = run.CharacterId.Value ?? string.Empty,
            seed = run.Seed,
            stageIndex = run.StageIndex,
            randomSpawn = run.Random.Spawn,
            randomOffers = run.Random.Offers,
            randomAffixes = run.Random.Affixes,
            randomDrops = run.Random.Drops,
            randomMisc = run.Random.Misc,
            playerHp = run.PlayerHp,
            playerShield = run.PlayerShield,
            runTime = run.RunTime,

            // Normalised to UTC on the way out, so the file records an instant rather than an
            // instant plus wherever the phone happened to be standing. Round-trip format, invariant
            // culture: a save written under a Turkish locale must be readable under an English one.
            writtenAt = run.WrittenAt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),

            level = run.Level,
            xp = run.Xp,
            pendingLevelUps = run.PendingLevelUps,
            takenNodeIds = ToStrings(run.TakenNodeIds),
            manualSkillIds = ToStrings(run.ManualSkillIds),

            // v4's eight, flattened rather than nested — `randomSpawn`'s treatment exactly, and for
            // its reason: JsonUtility serialises a nested [Serializable] class, and this mirror's
            // whole job is to be a flat document a human can read in a bug report (M6-01b rule 6).
            essence = run.Economy.Essence,
            veilrot = run.Economy.Veilrot,
            rerollsBought = run.Economy.RerollsBought,
            rerollsSpent = run.Economy.RerollsSpent,
            claimed = run.Economy.Claimed,
            banishedNodeIds = ToStrings(run.BanishedNodeIds),
            pactedNodeIds = ToStrings(run.PactedNodeIds),
            ordealIds = ToStrings(run.OrdealIds),
        };

        return Write(_runPath, _ => JsonUtility.ToJson(mirror), DecodeRun);
    }

    public Task ClearRun()
    {
        try
        {
            RequireResolved(Read(_runPath, DecodeRun));
            // Never leave an older temporary checkpoint eligible for resurrection.
            RemoveStaleTemporary(_runPath + TempSuffix, DecodeRun);
            File.Delete(_runPath);
            return Task.CompletedTask;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            return Task.FromException(exception);
        }
    }

    public Task<SaveRead<ArenaSnapshot>> LoadArena()
    {
        try
        {
            using var lease = AcquireArena();
            var read = Read(_arenaPath, _arena.Decode);
            if (read.HasValue)
                CheckArenaEvidence(read.Value, null);
            return Task.FromResult(read);
        }
        catch (Exception error) when (IsStorageFailure(error))
        {
            return Task.FromResult(SaveRead<ArenaSnapshot>.Failed(
                error is InvalidDataException ? SaveStatus.RecoveryRequired : SaveStatus.Unavailable, error.Message));
        }
    }

    public Task SaveArena(ArenaSnapshot snapshot) => SaveBoundary(snapshot, null, null);

    // Check the exact predecessor inside the same lease as replacement. A second
    // producer can have the same revision and different build or journal facts.
    public Task SaveBoundary(ArenaSnapshot snapshot, ArenaSnapshot? expected, ArenaProgress owner)
    {
        try
        {
            using var lease = AcquireArena();
            if (owner != null)
            {
                var profile = Read(_profilePath, DecodeProfile);
                if (!profile.HasValue || profile.Value.Arena.Lineage != owner.Lineage ||
                    profile.Value.Arena.SettledSequence != owner.SettledSequence ||
                    profile.Value.Arena.ActiveAttempt != owner.ActiveAttempt || !profile.Value.Arena.Unlocked)
                    throw new IOException("Arena binding changed before replacement.");
            }
            string json = _arena.Encode(snapshot);
            return Write(_arenaPath, prior =>
            {
                if (owner != null && (prior.HasValue != expected.HasValue ||
                    prior.HasValue && !prior.Value.Matches(expected.Value)))
                    throw new IOException("Arena predecessor changed before replacement.");
                if (!snapshot.CanReplace(prior.HasValue ? prior.Value : null))
                    throw new IOException("Conflicting Arena attempt or revision.");
                if (prior.HasValue)
                    CheckArenaEvidence(prior.Value, json);
                return json;
            }, _arena.Decode);
        }
        catch (Exception error) when (IsStorageFailure(error) || error is ArgumentException)
        {
            return Task.FromException(error);
        }
    }

    public Task ClearArena(ArenaStamp expected)
    {
        try
        {
            using var lease = AcquireArena();
            var prior = Read(_arenaPath, _arena.Decode);
            RequireResolved(prior);
            if (!prior.HasValue)
                return Task.CompletedTask;
            if (!prior.Value.CanRetire(expected))
                throw new IOException("Only the expected Arena terminal can be retired.");
            CheckArenaEvidence(prior.Value, null);
            RemoveStaleTemporary(_arenaPath + TempSuffix, _arena.Decode);
#if UNITY_EDITOR
            ObserveWrite?.Invoke(ArenaFileName, WriteStep.Retire);
#endif
            File.Delete(_arenaPath);
#if UNITY_EDITOR
            ObserveWrite?.Invoke(ArenaFileName, WriteStep.Retired);
#endif
            return Task.CompletedTask;
        }
        catch (Exception error) when (IsStorageFailure(error))
        {
            return Task.FromException(error);
        }
    }

    // Include independent store instances in the compare/write/retire exclusion window.
    // The named handle lives only for this synchronous operation. Contention is retryable.
    private Mutex AcquireArena()
    {
        var lease = new Mutex(false, "Soulvail.Arena." + Path.GetFullPath(_arenaPath).ToUpperInvariant().GetHashCode(),
            out bool created);
        if (created)
            return lease;
        lease.Dispose();
        throw new IOException("Arena storage is busy.");
    }

    private void CheckArenaEvidence(ArenaSnapshot prior, string retry)
    {
        foreach (string suffix in new[] { TempSuffix, ".bak", ".backup" })
        {
            string path = _arenaPath + suffix;
            if (!Present(path))
                continue;
            var other = DecodeFile(path, _arena.Decode);
            if (!other.HasValue)
                continue;
            ArenaSnapshot candidate = other.Value;
            bool same = candidate.Stamp.SameAttempt(prior.Stamp);
            if (same && candidate.Stamp.Revision == prior.Stamp.Revision && !candidate.Matches(prior))
                throw new InvalidDataException($"Ambiguous Arena revision at {path}.");
            if (same && candidate.Stamp.Revision <= prior.Stamp.Revision &&
                (candidate.Phase != ArenaPhase.Terminal || prior.Phase == ArenaPhase.Terminal))
                continue;
            if (suffix == TempSuffix && retry != null && File.ReadAllText(path) == retry)
                continue;
            if (!same || candidate.Phase == ArenaPhase.Terminal || prior.Phase == ArenaPhase.Terminal ||
                candidate.Totals.WaveBossCredits > prior.Totals.WaveBossCredits ||
                suffix != TempSuffix || !candidate.CanReplace(prior))
                throw new InvalidDataException($"Conflicting Arena evidence at {path}.");
        }
    }

    private Task Write<T>(string path, Func<SaveRead<T>, string> encode, Func<string, T> decode) where T : struct
    {
        string temporary = path + TempSuffix;
        try
        {
            Directory.CreateDirectory(_directory);
            // Also protect direct callers and files changed since boot.
            SaveRead<T> prior = Read(path, decode);
            RequireResolved(prior);
            string json = encode(prior);
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            // A retry can commit an intact staged terminal directly. Never delete that evidence
            // to create an identical temporary file.
            bool retry = path == _arenaPath && prior.HasValue && Present(temporary) &&
                new FileInfo(temporary).Length == bytes.Length && File.ReadAllBytes(temporary).AsSpan().SequenceEqual(bytes);
            if (!retry)
            {
                if (prior.HasValue)
                    RemoveStaleTemporary(temporary, decode);
                Stage(temporary, bytes);
            }

            if (path == _arenaPath || path == _profilePath)
            {
                RequireResolved(DecodeFile(temporary, decode));
                VerifyBytes(temporary, bytes);
            }
#if UNITY_EDITOR
            ObserveWrite?.Invoke(Path.GetFileName(path), WriteStep.Replace);
#endif
            Rename(temporary, path, prior.HasValue);
#if UNITY_EDITOR
            ObserveWrite?.Invoke(Path.GetFileName(path), WriteStep.Replaced);
#endif
            if (path == _arenaPath || path == _profilePath)
                VerifyBytes(path, bytes);
#if UNITY_EDITOR
            ObserveWrite?.Invoke(Path.GetFileName(path), WriteStep.Verified);
#endif
            return Task.CompletedTask;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            return Task.FromException(exception);
        }
    }

    private void Stage(string temporary, byte[] bytes)
    {
#if UNITY_EDITOR
        string name = Path.GetFileNameWithoutExtension(temporary);
        ObserveWrite?.Invoke(name, WriteStep.Create);
#endif
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            {
                int offset = 0;
#if UNITY_EDITOR
                if (ObserveWrite != null)
                {
                    offset = bytes.Length / 2;
                    stream.Write(bytes, 0, offset);
                    ObserveWrite(name, WriteStep.Partial);
                }
#endif
                stream.Write(bytes, offset, bytes.Length - offset);
                stream.Flush(true);
#if UNITY_EDITOR
                ObserveWrite?.Invoke(name, WriteStep.Flushed);
#endif
            }
        }
        catch (Exception error) when (IsStorageFailure(error))
        {
            // Keep complete bytes if flush or close failed after the write.
            if (new FileInfo(temporary).Length < bytes.Length)
                File.Delete(temporary);
            throw;
        }
    }

    private static void VerifyBytes(string path, byte[] bytes)
    {
        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            throw new IOException($"Save verification failed at {path}.");
    }

    private static void RemoveStaleTemporary<T>(string temporary, Func<string, T> decode) where T : struct
    {
        if (!Present(temporary))
            return;

        // A primary already exists. Stale or torn staging data can be reclaimed, but
        // never destroy a future writer's format or mistake a read error for stale data.
        var candidate = DecodeFile(temporary, decode);
        if (candidate.Status != SaveStatus.Corrupt)
            RequireResolved(candidate);
        File.Delete(temporary);
    }

    private static void RequireResolved<T>(SaveRead<T> read) where T : struct
    {
        if (!read.Resolved)
            throw new IOException($"Refusing to overwrite an unresolved save ({read.Status}) — {read.Diagnostic}");
    }

    // File.Exists also returns false for access errors. Only a missing leaf in an
    // accessible directory means absence. An inaccessible save root is an I/O failure.
    private static bool Present(string path)
    {
        try
        {
            File.GetAttributes(path);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }

    private static SaveRead<T> Read<T>(string path, Func<string, T> decode) where T : struct
    {
        string source = path;
        try
        {
            if (!Present(path))
            {
                // Older backups may predate a terminal clear. Never guess which one won.
                if (Present(path + ".bak") || Present(path + ".backup"))
                    return SaveRead<T>.Failed(SaveStatus.RecoveryRequired, $"Backup without primary at {path}.");

                source += TempSuffix;
                if (!Present(source))
                    return SaveRead<T>.Missing;
            }

            var result = DecodeFile(source, decode);
            if (source != path && result.HasValue)
            {
                if (result.Value is ArenaSnapshot staged && staged.Phase != ArenaPhase.Prepared)
                    return SaveRead<T>.Failed(SaveStatus.RecoveryRequired, "Orphan Arena successor without predecessor.");
                File.Move(source, path);
            }

            return result;
        }
        catch (Exception error) when (IsStorageFailure(error))
        {
            return SaveRead<T>.Failed(SaveStatus.Unavailable, $"{source} — {error.Message}");
        }
    }

    private static SaveRead<T> DecodeFile<T>(string source, Func<string, T> decode) where T : struct
    {
        try
        {
            if (new FileInfo(source).Length > 1024 * 1024)
                throw new FormatException("Oversized local save.");
            string json = new System.Text.UTF8Encoding(false, true).GetString(File.ReadAllBytes(source));
            return SaveRead<T>.Loaded(decode(json.TrimStart('\uFEFF')));
        }
        catch (Exception error)
        {
            SaveStatus status = error switch
            {
                Newtonsoft.Json.JsonException or System.Text.DecoderFallbackException => SaveStatus.Corrupt,
                NotSupportedException => SaveStatus.Unsupported,
                _ when IsStorageFailure(error) => SaveStatus.Unavailable,
                _ => SaveStatus.Invalid
            };
            return SaveRead<T>.Failed(status, $"{source} — {error.Message}");
        }
    }

    private static void Rename(string temporary, string path, bool replace)
    {
        if (replace)
        {
            // Windows can briefly deny removal even after two 1 ms retries. Back off
            // for up to 63 ms in requested sleeps, only while both names still exist.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    File.Replace(temporary, path, destinationBackupFileName: null);
                    return;
                }
                catch (IOException) when (Path.DirectorySeparatorChar == '\\' && attempt < 6 &&
                    File.Exists(temporary) && File.Exists(path))
                {
                    System.Threading.Thread.Sleep(1 << attempt);
                }
            }
        }

        File.Move(temporary, path);
    }

    private static RunSnapshot DecodeRun(string json)
    {
        var doc = new SaveDocument(json, RunSnapshot.CurrentVersion);
        if (doc.Has("attemptId") || doc.Has("hapticsEnabled") || doc.Id("modeId") == ArenaSnapshot.Mode)
            throw new FormatException("Wrong checkpoint slot.");
        // Pre-v8 fixtures can predate the optional Sanctum and Veilrot fields.
        int economy = doc.Version < 8 && !doc.Has("essence") && !doc.Has("veilrot") &&
            !doc.Has("rerollsBought") && !doc.Has("rerollsSpent") ? 8 : 4;
        int lists = doc.Version < 8 && !doc.Has("banishedNodeIds") &&
            !doc.Has("pactedNodeIds") && !doc.Has("ordealIds") ? 8 : 4;
        var decoded = new RunSnapshot(
            doc.Version, doc.Id("modeId"), doc.Id("characterId"), doc.Integer("seed"),
            doc.Integer("stageIndex"),
            new RandomState(doc.Stream("randomSpawn"), doc.Stream("randomOffers"),
                doc.Stream("randomAffixes"), doc.Stream("randomDrops"), doc.Stream("randomMisc")),
            doc.Number("playerHp"), doc.Number("playerShield"), doc.Number("runTime"),
            DateTimeOffset.Parse(doc.Text("writtenAt"), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind).ToUniversalTime(),
            doc.Integer("level", 2, 1), doc.Number("xp", 2), doc.Integer("pendingLevelUps", 2),
            doc.Ids("takenNodeIds", 2),
            // A missing layout historically means all Auto, even on a v8 checkpoint.
            !doc.Has("manualSkillIds") || doc.Version < 3
                ? new ContentId[SkillRunner.MaxManualSlots] : doc.Ids("manualSkillIds", 3, slots: true),
            new RunEconomy(doc.Integer("essence", economy), doc.Number("veilrot", economy),
                doc.Integer("rerollsBought", economy), doc.Integer("rerollsSpent", economy),
                doc.Flag("claimed", doc.Has("claimed") ? 4 : 8)),
            doc.Ids("banishedNodeIds", lists), doc.Ids("pactedNodeIds", lists), doc.Ids("ordealIds", lists));

        return SaveMigrations.MigrateRun(doc.Version, decoded);
    }

    private static PlayerProfile DecodeProfile(string json)
    {
        var doc = new SaveDocument(json, PlayerProfile.CurrentVersion);
        if (doc.Has("attemptId") || doc.Has("stageIndex"))
            throw new FormatException("Wrong profile slot.");
        int details = doc.Version == 4 && !doc.Has("unlockedCharacterIds") &&
            !doc.Has("metArchetypeIds") && !doc.Has("locale") ? 5 : 4;
        var decoded = new PlayerProfile(
            doc.Version, doc.Flag("hapticsEnabled"), doc.Flag("seenFirstActiveHint", 2),
            doc.Integer("shards", 3), doc.Ids("unlockedCharacterIds", details),
            doc.Ids("metArchetypeIds", details), doc.Text("locale", details),
            doc.Ids("finishedModeIds", 5), doc.BestStages(),
            doc.Selection("selectedCharacterId"), doc.Selection("selectedModeId"), doc.Arena());

        return SaveMigrations.MigrateProfile(doc.Version, decoded);
    }

    private static string[] ToBestModeIds(IReadOnlyList<ModeBest> rows)
    {
        var ids = new string[rows.Count];

        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = rows[i].ModeId.Value;
        }

        return ids;
    }

    private static int[] ToBestStages(IReadOnlyList<ModeBest> rows)
    {
        var stages = new int[rows.Count];

        for (int i = 0; i < stages.Length; i++)
        {
            stages[i] = rows[i].Stage;
        }

        return stages;
    }

    private static string[] ToStrings(IReadOnlyList<ContentId> ids)
    {
        if (ids.Count == 0)
        {
            return Array.Empty<string>();
        }

        var values = new string[ids.Count];

        for (int i = 0; i < ids.Count; i++)
        {
            values[i] = ids[i].Value ?? string.Empty;
        }

        return values;
    }

    private static bool IsStorageFailure(Exception exception) =>
        exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException;

    // JsonUtility serializes these fields by name and declaration order.
    [Serializable]
    private sealed class RunMirror
    {
        public int version;
        public string modeId;
        public string characterId;
        public int seed;
        public int stageIndex;
        public ulong randomSpawn;
        public ulong randomOffers;
        public ulong randomAffixes;
        public ulong randomDrops;
        public ulong randomMisc;
        public float playerHp;
        public float playerShield;
        public float runTime;
        public string writtenAt;

        public int level = 1;
        public float xp;
        public int pendingLevelUps;
        public string[] takenNodeIds = Array.Empty<string>();

        public string[] manualSkillIds = new string[SkillRunner.MaxManualSlots];

        public int essence;
        public float veilrot;
        public int rerollsBought;
        public int rerollsSpent;
        public bool claimed;

        public string[] banishedNodeIds = Array.Empty<string>();
        public string[] pactedNodeIds = Array.Empty<string>();
        public string[] ordealIds = Array.Empty<string>();
    }

    [Serializable]
    private sealed class ProfileMirror
    {
        public int version;
        public bool hapticsEnabled;

        public bool seenFirstActiveHint;

        public int shards;

        public string[] unlockedCharacterIds = Array.Empty<string>();
        public string[] metArchetypeIds = Array.Empty<string>();
        public string locale = string.Empty;

        public string[] finishedModeIds = Array.Empty<string>();
        public string[] bestStageModeIds = Array.Empty<string>();
        public int[] bestStages = Array.Empty<int>();
        public string selectedCharacterId = string.Empty;
        public string selectedModeId = string.Empty;
        public string lineage;
        public bool arenaUnlocked;
        public string[] arenaHeroIds;
        public int[] arenaBestWaves;
        public string arenaActiveAttempt;
        public long arenaSettledSequence;
        public string arenaReceiptAttempt;
        public string arenaReceiptHero;
        public int arenaReceiptWave;
        public int arenaBasePaid;
        public bool arenaBonusClaimed;
        public bool hasTestStartSeed;
        public int testStartSeed;
    }
}
