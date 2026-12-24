# AR05 · Independent Arena storage

24 December 2026 · Windows Editor 6000.3.23f1 · `main` at `736febb9` plus AR05

## Contract

[ArenaSnapshot v1](../../Assets/_Project/Core/Save/ArenaSnapshot.cs) carries rules revision 1, mode, hero, lineage, attempt sequence and GUID, write revision, seed, phase and totals. [ArenaPlan](../../Assets/_Project/Core/Save/ArenaPlan.cs) freezes the resolved arrivals, objective, floor, terrain, timing, history and five post-draw stream positions. [ArenaBuild](../../Assets/_Project/Core/Save/ArenaBuild.cs) copies the pose, velocity, vitals, level, fractional XP, point budget, explicit path, ordered purchases, Manual slots, equipped skills and starting loadout.

| Boundary | Stored meaning |
|---|---|
| Prepared | Only creation allowed in an empty slot. Revision 1 holds the first draw at level 1 with zero waves reached. |
| Opening | Admission retains the saved draw and marks the wave reached. A boss credit update keeps the opening and replay counters intact. |
| Rest | Cleared equals reached. Carry state, remaining break and the next draw are saved together. The preview earns no record. |
| Terminal | Death or confirmed Finish freezes the summary, prior best and checked 64-bit amount due. No resumable boundary. Only the exact terminal stamp can retire it. |

[ISaveStore](../../Assets/_Project/Core/Ports/ISaveStore.cs) adds asynchronous `LoadArena`, `SaveArena` and `ClearArena`. [LocalJsonSaveStore](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) keeps `arena.json` and its own staging path separate from `run.json` v8 and `profile.json` v6. No legacy schema or migration changed. [ArenaJson](../../Assets/_Project/Game/Adapters/ArenaJson.cs) writes explicit JsonUtility fields and reads required types through [SaveDocument](../../Assets/_Project/Game/Adapters/SaveDocument.cs). Resolving an Arena payload requires an Arena-enabled catalog. Tests use the AR02 fixture mode with shipped content. A missing catalog or referenced item blocks that payload.

The adapter excludes competing Arena operations by path and rechecks the primary before mutation. Updates require the same attempt, hero and seed, the next revision and a legal transition. Staging uses exclusive creation, flush, decode and byte comparison before rename, followed by byte verification. A failed replace retains the committed file. Conflicting terminal evidence blocks the older active read. An exact retry can commit an intact staged terminal directly. A sole valid temporary can recover, while backup evidence without a primary requires recovery. Invalid primaries and refused orphans stay in place.

## Verification

The project was unlocked. [UnityChecks](../../Tools/UnityChecks.cs) launched separate batch Editor runs. The selected fixtures cover the storage port, validators, migrations, direct callers, affected doubles and Campaign lifecycle. No unrelated gameplay or rendering changes required broader suites. XML start times were checked against UTC submission and fixture names were verified.

| Final selection | Submitted / started UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| EditMode · `4ba601bb` | 14:12:04 / 14:13:12 | 470 | 470 | 0 | 0 | 0 |
| PlayMode · `b0d9eaa5` | 13:48:33 / 13:48:50 | 57 | 57 | 0 | 0 | 0 |

EditMode selected [ArenaSnapshotTests](../../Assets/_Project/Tests/Core/Save/ArenaSnapshotTests.cs) 11, [ArenaDiskTests](../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) 62, [ArenaReloadTests](../../Assets/_Project/Tests/Game/Adapters/ArenaReloadTests.cs) 1, LocalJsonSaveStoreTests 80, InMemorySaveStoreTests 6, PlayerProfileTests 11, RunRecorderTests 29, SaveDtoTests 63, SaveMigrationTests 25, ProfileStoreTests 18, HapticsSettingsTests 11, PlaceWriterTests 9, SaveWriterTests 19, ShardWriterTests 16, ResumeFlowTests 50, PausePresenterTests 25 and SkillsPresenterTests 34.

PlayMode selected [BootSmokeTests](../../Assets/_Project/Tests/PlayMode/BootSmokeTests.cs) 15, SaveShelterTests 17, FrameOrderTests 21 and AxeMasterCheckpointTests 4. Only EditMode tests changed after this run. All 309 matching EditMode and 50 matching PlayMode names retained their [AR01](Arena-AR01-Verification.md) outcomes. No inherited failure was selected.

Earlier EditMode runs passed 86/86, 50/51 and 465/465. The sole failure was `ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"velocityZ\":-1","\"velocityZ\":1e60")`. Replacing part of `-1.0` produced malformed JSON and correctly returned Corrupt. Replacing the complete `81.5` token with `1e60` tested float overflow and returned Invalid. Both final runs had zero failures. Unity reported no C# compiler errors or warnings in those logs. Formatting passed on all 21 touched C# files.

### Observations

- Independent temporary directories exercised both write and clear orders, Campaign versions 1–8, profile v6, all four Arena phases, corrupt and swapped data, missing content, unsupported versions, locked reads, invalid orphans, stale revisions, simultaneous writes and terminal backup conflicts. Two stores competing to save a rest and a death from the same opening produced one winner.
- Windows read-sharing locks denied replacement after staging for both slots. Campaign kept its original while Arena advanced without disturbing `run.json.tmp`. Arena kept its original for a failed rest and a failed terminal. A staged terminal prevented replay. Exact retries succeeded.
- An explicit Editor domain reload cleared the in-memory marker. A fresh store read all three files byte-identically. The JSON in the test output showed 505 Shards and matching profile and Arena identity, Beastmaster Jungle stage 1 with seed 50508, and Ranger Arena seed −505 at revision 3. Rest showed 1 reached, 1 cleared, 5 due, 2.5 seconds, wave 2 preview, Marksman selected with no path ranks and nine unspent points.
- Sheltered Jungle seed 94594359 recorded the Croaker kill, Quit, Continue, defeat at stage 6 and restart. Campaign retired, the profile retained access and 272 Shards, and the future Arena v99 sentinel remained byte-identical.

## Protection and limits

The only original save was an 870-byte profile. Its SHA-256 was `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. Each job parked the original outside the live directory and used twelve disposable primary, temporary and backup sentinels. PlayMode also used [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs). The PlayMode wrapper was interrupted after Unity ran. After confirming Editor exit, no lock or shelter, and matching hashes for all twelve sentinels and the parked profile, the original was restored. All five before/after inventories matched. Final bytes matched the separate backup with no run, Arena, staging or pending shelter left.

Storage checks do not reconcile the live profile, authorize launches, award Shards or capture hero-specific effects. Those remain with AR06, AR07–08 and AR17–20. The tests cover the Windows Editor. Physical power loss, Android durability and deliberate replacement of all local history remain unverified. Work stops before AR06.
