# AR06 · Launch routing and Campaign isolation

24 December 2026 · Windows Unity 6000.3.23f1 · `main` at `3a31ce46` plus AR06

## Runtime contract

[BootFlow](../../Assets/_Project/Game/Composition/BootFlow.cs) starts all three typed reads. [BootInstaller](../../Assets/_Project/Game/Composition/BootInstaller.cs) gives the local adapter its content catalog and keeps [SavedRun](../../Assets/_Project/Game/Composition/SavedRun.cs) and [SavedArena](../../Assets/_Project/Game/Composition/SavedArena.cs) at root scope. Profile v6, stage v8 and Arena v1 keep their prior fields, migrations and file names.

- A failed shared profile blocks both launches. A missing or unmigrated identity still needs validated Campaign evidence for the AR04 upgrade. No early initialization can discard the only proof of the Jungle kill.
- With a bound profile, an eligible Arena slot can release Boot while the stage read is outstanding or failed. Stage actions wait for a valid checkpoint or confirmed absence. An unavailable Arena slot never holds Campaign. Late results do not reinitialize the profile, relaunch Menu or change a pending choice. Disposal and retry invalidate obsolete completions.
- A loaded snapshot is evidence. Only a validated opening or rest for an owned hero with acknowledged access, matching lineage, active attempt and next sequence may resume. Missing allows a new Arena request only with no active attempt. Prepared, terminal, stale, unbound, conflicting and unreadable files remain untouched. Reconciliation belongs to AR07–08.
- [PendingRun](../../Assets/_Project/Game/Composition/PendingRun.cs) reserves a single [RunLaunch](../../Assets/_Project/Game/Composition/RunLaunch.cs) across Play, Continue and Test Start. Test Start reserves before awaiting its exclusion write. A failed scene request releases only its own reservation. A stage restore uses the current mirror. The development shortcut keeps its own accelerated snapshot and existing place override. Fresh Play uses the latest valid profile picks, even when a menu card is stale. Only direct Editor Play without a selection supplies a default request.
- [RunInstaller](../../Assets/_Project/Game/Composition/RunInstaller.cs) captures the request for the entire scope. Body, pet, seed, all five stream positions, writers and [RunTicker](../../Assets/_Project/Game/Composition/RunTicker.cs) share it. The ticker rechecks the reservation, profile, slot and seed. [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) also rejects a stage restore for a different hero.
- [SaveWriter](../../Assets/_Project/Game/Adapters/SaveWriter.cs), [ShardWriter](../../Assets/_Project/Game/Adapters/ShardWriter.cs) and [PlaceWriter](../../Assets/_Project/Game/Adapters/PlaceWriter.cs) return before subscribing in an Arena scope. The scope retains this identity after the reservation clears. Stage writers have no Arena write or retirement operation.

**Boundary.** The production catalog has no Arena entry. The test catalog adds one unlisted mode in memory. An Arena launch ends at a typed RunConfig in the Run scene with simulation and input off. No wave, public action, award, settlement, hero-effect restoration or new UI is implemented.

## Verification

The CLI listed no open Editor. [UnityChecks](../../Tools/UnityChecks.cs) launched separate batch jobs in the unlocked project. Each XML start was checked against its UTC submission and fixture membership was verified. The selection covers the changed boot and run scopes, storage compatibility, stage restores, subscribers, menu callers and real scenes. No combat simulation, art or layout changes required full suites.

| Final selection | Submitted / XML start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| EditMode · `81c03c0b` | 15:06:52 / 15:08:19 | 666 | 666 | 0 | 0 | 0 |
| PlayMode · `8a1e05ce` | 15:09:37 / 15:10:02 | 69 | 67 | 2 | 0 | 0 |
| PlayMode · corrected axe fixtures `8a902376` | 20:42:19 / 20:42:33 | 3 | 3 | 0 | 0 | 0 |

Final unique PlayMode coverage was 69/69. The corrected fixtures replace three results in the 69-case selection. Only test setup and synchronization changed after that run. All 466 matching EditMode and 61 matching PlayMode names retained their [AR01](Arena-AR01-Verification.md) results after corrections. The final C# whitespace check covered 28 files. Local links and the task diff passed verification.

**EditMode.** The 663 repository cases used the following fixture filter. Three additional cases used the temporary cross-process probe described below.

```text
ArenaLaunchTests ArenaReloadTests ArenaSnapshotTests ArenaDiskTests InstallerTests
ResumeFlowTests RunSessionResumeTests ClassSelectRosterTests TestStartPanelTests
SaveWriterTests ShardWriterTests PlaceWriterTests ProfileStoreTests AxeMasterResumeTests
AxeMasterSaveCompatibilityTests DervishResumeTests BladedancerResumeTests HomeScreenTests
PlaceListTests RunEndFinishTests AxeMasterRewardTests SaveMigrationTests SavedRunTests
DervishUnlockTests SunscarTests LocalJsonSaveStoreTests
```

**PlayMode.** The fixture filter covers real scene swaps, SaveShelter, direct entry, hero bodies and the accelerated and ordinary launch paths. The old body and axe fixtures now supply owned heroes and, when resuming, a matching checkpoint mirror.

```text
ArenaRoutingTests BootSmokeTests BeastmasterEntryTests RunBodyTests FrameOrderTests
SaveShelterTests AxeMasterPauseTests AxeMasterVisualTests AxeMasterCheckpointTests
```

### Observations

- [ArenaLaunchTests](../../Assets/_Project/Tests/Game/Composition/ArenaLaunchTests.cs) uses real catalog content, independent completion sources and the run installer. It releases either healthy slot first, refuses the unresolved one and completes the second read with a pending launch already reserved. The matrix includes corrupt, unavailable, unsupported, invalid and recovery-required results, shared failure, missing catalog entries, unowned heroes, mixed snapshots, incompatible modes, stale reservations and replaced profiles.
- An Arena scope received RunSnapshotTaken, EnemyDied for Croaker, a 200-Shard award with a discovery and stage-31 deed evidence, ModeFinished, PlayerDied and RunEnded after the reservation cleared. Even Campaign-tagged events left the entire profile and both mirrors unchanged, with zero save, clear or profile operations.
- [ArenaRoutingTests](../../Assets/_Project/Tests/PlayMode/ArenaRoutingTests.cs) staged a real Ranger Arena opening at seed −606, revision 2. Beastmaster Jungle seed 60601 survived Pause → Quit → Continue, then lethal damage retired Campaign. Assisted stage-30 Test Start victory recorded Jungle completion and retired only Campaign again. The Arena bytes and profile binding matched at each check.
- A second Beastmaster run at stage 2, seed 60602, quit to Menu. Twice, a recreated BootScope loaded both files, the test reserved Arena, a competing Continue tap failed to displace it, Run received the exact Ranger opening and five stream positions, then Menu continued Beastmaster at the saved stage. Arena entry and teardown left profile and Campaign bytes identical. Campaign entry and teardown left Arena identical. The restored production catalog had no Arena mode.
- [ArenaReloadTests](../../Assets/_Project/Tests/Game/Adapters/ArenaReloadTests.cs) verified a cleared AppDomain marker after an explicit script reload. A fresh BootFlow routed both snapshots with byte-identical profile v6, Beastmaster Jungle v8 seed 50508 and Ranger Arena rest v1 seed −505.
- A second Editor process read verified copies of the three reload files from an isolated directory. The temporary `AR06ColdProbe` ran once without locks, then once with each slot held through FileShare.None. The locked read returned Unavailable and the other launch succeeded. Before and after SHA-256 values were identical. The local probe was removed after verification.

| Cold file | Bytes | SHA-256 before and after |
|---|---:|---|
| profile.json | 654 | `ECF9C7607F38D7E8C1FDA236E47D86860E0DD06FAA46D29DF7B9DC1D4BB6F0C2` |
| run.json | 542 | `1BA369EFF38B9827F5F2DB9707BD22438783DDEDB6F70036DC5CDD9B722FE05E` |
| arena.json | 1124 | `C68D32C4D021772866B96E7C076C8C7FCFD59DCE5447DFE3A88F6E55AFA4DD18` |

### Iterations and corrections

- Initial focused EditMode passed 192/192. The first PlayMode job passed 61/62. `ArenaRoutingTests.AlternateShelteredRunsAcrossRestart` attempted to register a second singleton catalog. The test now replaces the registration only while creating its disposable root. The isolated rerun passed 1/1.
- EditMode passed 437/440. `ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("lineage")`, the same test with `"locked"` and `ArenaLaunchTests.RejectsMixedWrongAndStalePayloadsBeforeStarting` tried to change lineage or revoke access through WithArena. Independent profiles now supply those inputs. The production guard stayed intact.
- Expanded EditMode passed 662/663. `PlaceListTests.StaleCardsCannotUndoANewerHeroOrPlacePick` exposed a Play handler using an older drawn card. It now resolves the latest profile before reserving. The stale card case and all prior failures passed in the final selection.

- The 69-case PlayMode run exposed two fixture issues. `AxeMasterPauseTests.CampaignPause_FreezesOrdinaryAxeHurlRhythmAndWhirlScenarios` attempted a second restore while the previous run could still advance its checkpoint. The stale reservation guard stopped composition. The subsequent missing injections followed that exception. Both axe fixtures now end the first run before replacing the mirror. `AxeMasterVisualTests.Wave_OverlappingEffectsFreezeAndReuseThenPackleaderStartsClean` sampled trails before BeastmasterAnimatorView.LateUpdate could clear them. It now checks after the view update.
- The first paired rerun passed 2/3. The pause fixture exhausted its 600-frame scene-load allowance in seven seconds on a cold load. It now uses the existing 20-second wall-clock deadline for that load. Simulation frame bounds and all effect assertions remain intact. The pause rerun passed 1/1 and both fixtures passed together.

## Protection and limits

The wrapper for `8a1e05ce` was interrupted after submitting the job. The completed XML and Editor log survived. Before restoring the parked profile, I verified Editor exit, absence of the lock and shelter, all twelve manifest hashes and both original copies. Later jobs verified the same original before and after each run.

The initial live inventory contained only an 870-byte profile. A separate verified backup under `%TEMP%/ar06-soul` remained outside the live directory. Each job parked the original, substituted twelve disposable files covering profile, run and Arena primary, .tmp, .bak and .backup paths, and verified their hashes after Editor exit. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) additionally parked those sentinels during PlayMode. EditMode disk probes used temporary directories. The restored profile and backup matched byte for byte with SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. No run, Arena, staging file or pending shelter remained.

The Windows Editor checks cover controlled restarts, domain reload and read locks. Android storage behavior, abrupt power loss, real Arena combat, recovery of prepared attempts and settlement remain unverified. No package, project setting, scene, production asset or game design change. Work stops before AR07–08.
