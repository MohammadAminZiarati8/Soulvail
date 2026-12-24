# AR04 verification

24 December 2026 · `main` at `52d3f338` plus AR04 · Unity 6000.3.23f1 on Windows

The owner approved AR03 and authorized AR04 only. [AR04](Arena-Implementation.md#phase-1--shared-foundations) completes the shared foundations. Engineering verification is complete. No Arena slot, launch, settlement, UI, content or cloud work started.

## Persistence and access

- [PlayerProfile](../../Assets/_Project/Core/Save/SaveDtos.cs) now requires an immutable [ArenaProgress](../../Assets/_Project/Core/Save/ArenaProgress.cs) in every constructor and carries it through all nine existing copy helpers. The profile stores a local GUID, permanent access, unique per-hero highest waves, active attempt ID, settled sequence and the last receipt with attempt ID, hero, wave, base paid and bonus status. Overall best is derived. The active sequence follows the settled sequence. These are storage fields only.
- [SaveMigrations](../../Assets/_Project/Core/Save/SaveMigrations.cs) upgrades v1–5 in order. The v5 step copies all eleven original fields, starts with empty Arena data and assigns no random identity. [LocalJsonSaveStore](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) strictly reads the v6 fields, preserves unreadable files and rejects a stale write that would relock the same lineage. Campaign remains v8 with the same fields, names, migrations and JSON mapping.
- [BootFlow](../../Assets/_Project/Game/Composition/BootFlow.cs) waits for both reads and checks a checkpoint by restoring it in a temporary simulation. [ProfileStore](../../Assets/_Project/Game/Adapters/ProfileStore.cs) commits the first identity and access in one replacement before enabling play. Fresh installs now write once at confirmed initialization. An unresolved read prevents that write. A failed initialization keeps Boot closed. Retry rereads both files, so an already committed identity survives a lost acknowledgement.
- [Legacy proof](../../Assets/_Project/Core/Save/ArenaAccess.cs) is evaluated only for an unbound profile, including a missing profile with a valid old checkpoint. Finished Jungle, a best within stages 6–30, or a validated living Jungle checkpoint in that range qualifies. A v6 profile never infers access from later progress. Best 5, an impossible stage, Sunscar, ownership, wallet size and synthetic refill snapshots do not qualify.
- [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) verifies a Jungle Campaign run, stage 5, the authored boss appointment, the director's exact agent ID and the dead Croaker body still in the registry. [PlaceWriter](../../Assets/_Project/Game/Adapters/PlaceWriter.cs) handles the synchronous death event. The pending flag prevents repeat writes, including during retry. Only the acknowledged flag grants access. Normal defeat, checkpoint retirement, payout and place history still run independently.
- [Test Start](../../Assets/_Project/Game/Presentation/TestStartPanel.cs) records the excluded Jungle seed before launching at or below stage 5 while locked. This preserves the exclusion through Continue without changing Campaign v8. The original refill snapshot and an unbacked start at stage 5 are also rejected.

## Unity evidence

The CLI listed no open Editor. Each job used the unlocked project's pinned Editor in batch mode, a fresh log and XML, and the same fixture matching convention as [UnityChecks](../../Tools/UnityChecks.cs). XML start times were after submission and case lists were inspected. The focused set covers the schema, callers, boot, scoped combat events and disk lifecycle. The changes leave combat resolution, content and rendering alone. No failure required a full suite.

| Job under ignored Logs/AR04 | Submit UTC | XML start–end UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| edit2, initial EditMode | 13:14:31.184 | 13:15:09–13:15:19 | 596 | 590 | 6 | 0 | 0 |
| play, integration PlayMode | 13:16:37.999 | 13:16:56–13:20:06 | 36 | 36 | 0 | 0 | 0 |
| edit3, final EditMode | 13:20:36.289 | 13:21:06–13:21:14 | 599 | 599 | 0 | 0 | 0 |
| play2, final PlayMode recheck | 13:21:36.902 | 13:21:50–13:22:46 | 7 | 7 | 0 | 0 | 0 |

EditMode filters by fixture, with counts from edit3.

- Core covers SaveMigrationTests 25, SaveDtoTests 63, PlayerProfileTests 11, InMemorySaveStoreTests 6, RunRecorderTests 29, TestStartTests 10, ClassUnlocksTests 21, BeastmasterUnlockTests 8, RunSessionTests 42, RunSessionResumeTests 58 and RunSessionFinishTests 6.
- Game covers LocalJsonSaveStoreTests 80, ProfileStoreTests 18, PlaceWriterTests 9, ShardWriterTests 16, SaveWriterTests 19, HapticsSettingsTests 11, AxeMasterSaveCompatibilityTests 6, DervishUnlockTests 10, BondG10Tests 15, DervishResumeTests 18, ResumeFlowTests 50, InstallerTests 23, AxeMasterRewardTests 9, TestStartPanelTests 9, FirstActiveHintTests 26 and SunscarTests.TestStartPanel_CanStartLockedSunscar 1.

PlayMode selected [BootSmokeTests](../../Assets/_Project/Tests/PlayMode/BootSmokeTests.cs) 15, AxeMasterCheckpointTests 4 and SaveShelterTests 17. After adding the stale-write guard and sharing the existing prior read with the encoder, play2 repeated the four initialization and unlock cases plus RecoverProfileAtBoot, RecoverCheckpointAtBoot and ProfileRetryButtonPersistsExactlyOnceAfterSharingViolation. Repeat cases count once. Against [AR01](Arena-AR01-Verification.md), all 505 matching EditMode names and 29 matching PlayMode names kept their outcomes. None of the 17 inherited EditMode failures was selected.

### Sheltered gameplay

Using the ordinary Play button as Beastmaster, the driver applied assisted damage and moved to real gates through stages 1–4. The on-disk flag was still false at Croaker's spawn. A second listener read the acknowledged flag and the file during the kill notification, before leaving stage 5. Pause → Quit kept the v8 checkpoint. Continue restored the same seed at 6. Lethal player damage retired Campaign. Home and a recreated BootScope retained access, lineage, selections, ownership, settings, discovery, wallet and best stage 6. Reboot left the profile byte-identical. The initial run used seed 92621406 and the final run used 92789609. Both went from 87 to 272 Shards.

A separate v5 fixture had best 5, 1,234 Shards and an owned Beastmaster. Its Jungle v8 checkpoint at stage 6, seed 40506, supplied the proof. Migration preserved the exact checkpoint bytes and the real Continue control resumed that stage. A dev start at 5 followed by Quit, Continue, a kill and a reboot with stage 6 saved stayed locked. EditMode additionally exercised a forged death while the boss lived, an extra Croaker, a mutual kill, rekill, immediate teardown, failed writes, retry and subsequent hero purchase.

### Corrections and checks

The first compile job produced no test XML. The installed NUnit lacked `Is.One` and a Sunscar fixture needed the new injected dependency. Corrected both. The six edit2 failures below all passed in edit3.

- `SaveDtoTests.Profile_HasNoConstructorThatOmitsAField` and `SaveDtoTests.Profile_PropertiesArePinned` now require the twelfth member and forbid optional constructor fields.
- `SaveWriterTests.Writer_VictoryRetiresTheLocalCheckpointAcrossRelaunch` exposed an early read before creating the storage directory. Encoding now uses the validated prior read inside the write.
- `ResumeFlowTests.Arena_StartAndResumeCannotReplaceRetireOrPayCampaign(False)` and `(True)` now compare with an initialized identity.
- `AxeMasterRewardTests.CroakerKillPersistsOnceBeforeQuitOrMutualDeath(True)` now checks the kill write separately from the ordinary end-of-run place write.

The final compilation logs showed no C# errors or warnings. The expected PlayMode fault cases logged a sharing violation, a corrupt checkpoint and an unsupported profile. Unity service entitlement and configuration messages did not interrupt the offline tests. The whitespace gate passed on all 29 changed C# files. Formatting included existing whitespace in ResumeFlowTests. Local links and `git diff --check` passed. Unity's generated TimeManager change was restored. The four pre-existing documentation edits remain in place, including the consolidated task list and testing policy.

## Save protection and limits

Before Unity ran, the only real save was an 870-byte profile. An exclusive backup under `%LOCALAPPDATA%/Soulvail-AR04-52d3f338` matched SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. Each job parked the original outside the live directory and installed twelve disposable files for profile, run and Arena including staging and backup names. PlayMode additionally used [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs). After the compile abort, process and CLI checks confirmed the Editor had exited. The abandoned zero-byte lock was opened exclusively and parked in the ignored job directory before restoration. All five submissions matched all twelve sentinel hashes before and after each job. Every restored manifest matched the original. The final live profile matched the backup byte for byte, with no remaining run, Arena, staging file or pending shelter.

Old Test Start history can look identical to earned progress. A historical kill with no surviving completion, best beyond 5 or qualifying checkpoint cannot be reconstructed. A process kill before a successful disk acknowledgement remains outside the local writer guarantee. Verification used assisted Editor play and root recreation. Physical device and OS power-loss checks were outside AR04. No project settings, real player files or generated job outputs belong in the change.

**Status** AR04 is complete. Work stopped before AR05 at the owner’s request.
