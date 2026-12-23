# AR03 · Recoverable local loads and ordered profile writes

[Implementation ledger](Arena-Implementation.md#phase-1--shared-foundations) · [AR01](Arena-AR01-Verification.md) · [AR02](Arena-AR02-Verification.md) · [Local save ADR](../adr/0007-save-store-async-local-first-versioned.md)

## 1. Executive summary

A failed read now keeps the file and stops launch. Boot resolves the profile and Campaign checkpoint together. Profile edits take effect once on the Unity thread, then one boot-lifetime writer persists them in order. The player can retry a read or a failed write without deleting progress or replaying a purchase. The only visible addition is localized loading and recovery feedback.

## 2. Starting repository state

23 December 2026, clean Windows worktree on `main` at `96f3d7f81de92326a97d756a4f0119e3e8a89654`, synchronized with origin/main. The owner approved AR01 and AR02 and authorized AR03 only. Tests used that revision plus the local AR03 changes. No project settings, package, scene, prefab, existing GUID, game balance, content id, save version or enum ordering changed.

## 3. Previous failure scenarios

The local adapter completed synchronously. Its nullable return could hide an access failure. File.Exists could report false on unreadable paths. Decode and migration failures could delete the original, and malformed rows could disappear during a later save. Boot started two independent continuations and immediately allowed Menu. A slow profile could overwrite a purchase, and a late checkpoint could arrive after a new opening snapshot. Each profile writer replaced Current before the disk acknowledged its copy. A second asynchronous write could finish first. The last completion could then undo settings, selection, a debit, Shards or place progress.

## 4. Inventory of persistent state

Paths start at [Assets/_Project](../../Assets/_Project/). Test-only setup uses disposable data.

| Source and methods | Dependency and effect |
|---|---|
| `Core/Ports/ISaveStore`, `Core/Save/SaveRead`, `SaveDtos`, `SaveMigrations` | Typed reads, asynchronous writes and run retirement. Immutable PlayerProfile and RunSnapshot validate fields and copy lists. MigrateProfile and MigrateRun upgrade supported values in memory. |
| `Game/Composition/BootScope.Configure`, `BootInstaller.Install` | Root VContainer registrations own the catalog, LocalJsonSaveStore at persistentDataPath, ProfileStore, PendingRun, SavedRun, HapticsSettings and localizer. BootFlow and SaveFeedback are root entry points. |
| `Game/Adapters/LocalJsonSaveStore`, `SaveDocument` | Sole production filesystem path. LoadProfile and LoadRun check evidence and decode. SaveProfile and SaveRun stage and replace. ClearRun retires the Campaign file. |
| `Composition/BootFlow.Start`, `Load`, `Retry` | Sole launch reader. Initializes the profile, applies locale through TableLocalizer and populates the Continue mirror only after the joined decision. |
| `Adapters/ProfileStore.Initialize`, `Adopt`, `Update`, `Pick`, `Unlock`, `Retry` | Initialization alone installs a baseline. The only production caller of SaveProfile owns the wallet and ownership edit together. ClassUnlocks.CanBuy checks current affordability and ownership. |
| `Presentation/MenuPresenter.Play`, `OnPlaceTapped`, `ClassSelectPresenter`, `HeroesTabPresenter` | Resolve displayed ownership, place availability and saved choices. Hero select and place taps use Pick with the other choice from Current. Play resolves both again to prevent stale cards reverting a newer selection. Buy handlers use Unlock. Play records the chosen pair and sets PendingRun. Continue uses SavedRun.Value and PendingRun.Resume. |
| `Adapters/HapticsSettings.Enabled`, `Presentation/FirstActiveHint`, `TableLocalizer` | Persistent settings use WithHaptics and WithSeenFirstActiveHint. Locale is read at boot and carried through every copy. There is no separate production locale writer. |
| `Presentation/TestStartPanel.Begin`, `Core/Save/TestStart.At`, `Composition/RunInstaller.CreateRandom`, `RunTicker.Start` | Test Start uses the same resume payload and writes real progress outside the shelter. Restore recreates the seed and five streams. The ticker consumes PendingRun after Start. Direct Editor entry also waits for boot. |
| `Core/Run/RunSession.Start`, `Tick`, `PublishPayout`, `Core/Stage/StageFlow`, `Core/Save/RunRecorder.Take` | Opening checkpoint before composition, then next-stage checkpoint at nonfinal Clear. Death and victory compute existing rewards. Pause and Quit preserve Continue. |
| `Game/Adapters/SaveWriter.OnSnapshotTaken`, `RetireCheckpoint` | Scoped subscriber mirrors snapshots in SavedRun and chains SaveRun then ClearRun on death or victory. RunEnded alone leaves the checkpoint. PausePresenter.Quit and RunTicker.Dispose do not award or delete. |
| `Adapters/ShardWriter.OnShardsAwarded`, `Award` | Adds Shards, merges discoveries and applies ClassUnlocks.Earned in one edit. Previously met archetypes come from Current. |
| `Adapters/PlaceWriter.OnShardsAwarded`, `OnModeFinished`, `OnRunEnded`, `Apply` | Holds event facts until RunEnded. One edit records best stage and actual completion on top of the latest award. Empty teardown does nothing. |
| `Tests/Core/Fakes/InMemorySaveStore`, fixture stores, `Tests/PlayMode/Support/SaveShelter` | Fakes use explicit outcomes. Controlled task sources hold individual operations. PlayMode setup parks originals and cleans up after leaving Play. Independent disk tests use unique temporary directories. |

## 5. Read outcomes

`ISaveStore.LoadProfile` and `LoadRun` return `Task<SaveRead<T>>`. A failure carries a diagnostic, with the path and cause supplied by the adapter. Only Loaded exposes Value. Even the default struct fails closed. Status is runtime information only.

| Status | Meaning | Boot behavior |
|---|---|---|
| Loaded | Supported version, decoded and migrated DTO | Use the profile or validate the checkpoint against the catalog and restore rules. |
| Missing | Confirmed absence of the primary and recovery candidates | Use fresh in-memory defaults or no Continue after both reads resolve. No initialization write. |
| Corrupt | Empty, truncated, malformed, duplicate-key or invalid UTF-8 input | Keep bytes. Stop and offer Retry. |
| Unsupported | Version outside the supported range | Keep bytes. Explain that a compatible version is needed. |
| Invalid | Missing required key, wrong field type, bad id, DTO invariant, failed migration or incompatible checkpoint | Keep bytes and diagnostic. No lossy repair. |
| Unavailable | Access, sharing or other I/O error, including a failed recovery move. Boot also converts thrown, cancelled and faulted reads. | No default. Retry when accessible. |
| RecoveryRequired | Backup evidence without a primary | Leave candidates alone. Restore the right file before retrying. |

## 6. File replacement and recovery policy

`LocalJsonSaveStore.Read` probes attributes. Only FileNotFoundException means a missing leaf. An inaccessible parent is not evidence of absence. `DecodeFile` reads strict UTF-8. `SaveDocument` checks JSON tokens, duplicate keys, primitive types, array entries and required fields with the already available Newtonsoft.Json assembly. This avoids silent zero initialization and numeric coercion. JsonUtility still writes the two original mirrors. No package was added.

1. An existing primary decides the read. A newer temporary file cannot override it. A bad primary blocks overwrite and retirement even if a candidate looks valid.
2. With no primary, `.bak` or `.backup` blocks automatic recovery. Historical backups can precede a completed run. There is no local evidence that proves which copy should win.
3. With only `.tmp`, decode, construct and migrate first. Move those original bytes to the absent primary without overwriting. The next read uses the primary. A refused candidate stays in place. Checkpoint content compatibility is a separate boot check before Menu.
4. Save and clear recheck the target. With a valid primary, stale or torn staging data can be reclaimed. An inaccessible or unsupported temporary file blocks replacement. Stage with CreateNew, exclusive access and a flush, then File.Move for creation or File.Replace for replacement. Windows retains the existing bounded retries. There is no fallback that deletes a good target to create space.
5. On staging failure only the incomplete file created by that call can be removed. Complete staged data survives a failed replacement. Retirement removes stale staging before deleting the live checkpoint so it cannot return on the next boot. No new suffix, rotating backup, automatic downgrade or destructive reset was added.

## 7. Boot and retry

```text
Start -> launch profile + checkpoint reads -> join on Unity context
      -> validate checkpoint -> initialize both mirrors and locale -> Menu once
      -> either failure -> feedback with no launch -> Retry -> fresh pair of reads
```

Start subscribes once. A Boot scene arriving during a load waits. A later Boot scene reuses a ready root. Each attempt starts both requests before awaiting either. Retry is ignored during an attempt, after success and after disposal. The disposed flow cannot install a late result. Independent status properties identify which read failed. A writable profile is published only when both outcomes resolve. The read-only presentation fallback has no permission to mutate.

`RunInstaller.ValidateCheckpoint` runs the actual RunSession.Start restore guards in isolation with a private event hub, random generator, recorder, empty spawn plan and no writers or scene objects. This reuses the shipped rules for content, stage boundaries, rank prerequisites, retired skills, slots and point counts. No launch, payout, live RNG draw or save escapes the probe. Test Start, Play and Continue are guarded. Menu and Run entered directly in the Editor wait for initialization.

`SaveFeedback` uses the root localizer, TMP, a uGUI button and a temporary input module when Boot has none. It hides after recovery and unsubscribes at disposal. No recovery UI is constructed on a healthy synchronous launch. Retry never clears a save.

## 8. Profile ordering and persistence

```text
A purchase -> Current A  -> write A
B reward   -> Current AB -> wait for A -> write AB
C finish   -> Current ABC -> wait for AB -> write ABC
A failed   -> A receipt false -> AB can still commit A+B -> C can commit A+B+C
last failed -> dirty Current ABC -> Retry writes ABC once -> clean on acknowledgement
```

`ProfileStore.Update` rejects off-thread, nested and unresolved edits. A change runs immediately against the latest Current. Only its immutable result enters the write chain. `LastWrite` is the latest receipt. Each accepted write returns a Task of bool and waits for its predecessor to settle. The local adapter completes synchronously. Asynchronous operations resume on the Unity synchronization context. There are no waits on the main thread for an incomplete task, worker-side Unity UI calls, per-frame persistence polls or global queues.

## 9. Acknowledgement and failure matrix

Current drives UI, settings, ownership and discovery accounting. Persisted is the last acknowledged profile, initially empty on a fresh install. An edit becomes dirty immediately. A false receipt means that attempt did not confirm durability. A later full snapshot can include the edit even after a false receipt. LastError drives feedback. A successful latest write clears dirty state. Retry reuses a pending receipt or writes Current again. It never reruns a mutation. A refused purchase changes nothing.

| Condition | Original file | In memory | Durable progress | Allowed actions | Retry | Automated coverage |
|---|---|---|---|---|---|---|
| Both absent | Absent | Fresh, no Continue | None | Normal Menu | First change saves | FreshInstallDoesNotWriteUntilSettingsChange |
| Either read delayed | Untouched | Neither published | Prior data | Wait | In-flight attempt reused | Boot_JoinsBothReadsBeforePublishing, Boot_DirectMenuCannotLaunchWhileCheckpointIsUnresolved |
| Bad or future profile | Preserved | Unresolved | Original bytes | Recovery only | Reread both | RecoverProfileAtBoot, MalformedProfileFieldsCannotBeSilentlyDropped |
| Bad or incompatible run | Preserved | No writable Menu | Original bytes | Recovery only | Reread both | RecoverCheckpointAtBoot, Boot_FaultOrIncompatibleRunCannotReachMenu |
| Migration collision | Preserved | Invalid | Original bytes | Recovery only | Correct source or build | FailedMigrationCannotRemoveSource |
| Both fail | Preserved | No initialization | Original bytes | Recovery only | New attempt | Boot_FailedReadBlocksMenuUntilSuccessfulRetry |
| Locked or denied | Preserved | Unresolved on load, dirty on edit | Prior acknowledgement | Recover read or keep session open | Release lock and retry | ExclusiveLockIsUnavailableThenRetryReadsOriginal, ProfileRetryButtonPersistsExactlyOnceAfterSharingViolation |
| Staging or replace fails | Good primary kept | Dirty profile | Last confirmed state | Keep playing and retry | Stage latest snapshot | DeniedReadAndStagingFailureAreRetryable, ReplacementDeniedAfterStagingPreservesPrimary |
| Orphan or backup conflict | Only candidate retained or validated and moved | Loaded or blocked | Preserved bytes | Play only after resolution | Recheck evidence | TemporaryOnlyIsValidatedAndRecoveredOnce, BackupConflictRequiresRecovery, UnusableTemporaryIsNeverOverwritten |
| Failed first or middle edit | Last known good | Later edits include earlier ones | Advances on later success | Continue editing | Automatic next queued snapshot | FailedWriteCannotBlockLaterChanges, LaterMutationAfterFailureCommitsBothWithoutReplaying |
| Repeated failure across scenes | Prior state | All accepted edits retained | Last acknowledgement | Keep session open | Single retry of latest snapshot | PurchaseAndSceneAwardsSurviveDisposalFailuresAndRepeatedRetry |
| Late obsolete boot | Untouched | New root unchanged | New root decision | Normal Menu | None | Boot_DisposedAttemptCannotReplaceLaterBoot |

## 10. Scene lifetime and asynchronous completion

Run disposal stops subscribers. Accepted snapshots stay with the root until their tasks settle. No outstanding write can replace a newer acknowledgement because the next operation is issued only after its predecessor finishes. A scene change does not clear an error. On process loss, memory-only edits can be lost. The next boot uses readable disk evidence and never replays a payment from a volatile queue. A storage provider must eventually complete its Task and report the actual operation result. AR03 adds no timeout that could start a competing write.

## 11. Compatibility

Profile v1–5 and run v1–8 still migrate through SaveMigrations. Keep existing legacy omission rules for v4 profile details, pre-v8 economy fields, old arrays and claimed state. Missing Manual layout means Auto, including v8. Explicitly malformed occupied slots are refused. Four-slot and current layouts, hidden heroes, Descent and removed-rank recovery retain their existing semantics. The profile's unknown but well-formed legacy ids survive. The catalog determines usable selections. AR02 still rejects Arena before a stage launch, snapshot or award. No Arena DTO, unlock proof, slot, receipt, gameplay, content, cloud or account work was added.

## 12. Automated verification

Unity 6000.3.23f1 (09d2ecc7fb28), Windows Editor with graphics, unlocked project. Unity CLI status showed no attached Editor. `dotnet run --file Tools/UnityChecks.cs -- --check` found the pinned installation. One Editor at a time used the [unlocked worktree procedure](../Workflow.md#2-verifying-in-the-editor) with a protective wrapper. No network service participates in game persistence. Checks were local.

```text
Unity.exe -batchmode -forgetProjectPath -projectPath <root> -runTests
  -testPlatform <EditMode|PlayMode> -testResults <job>/run.xml -logFile <job>/run.log
  [-testFilter <filter>]
```

Local, ignored evidence under `Logs/AR03/<job>/` contains args, submission time, log, XML and manifests. Times are UTC on 2026-12-23. Each XML start postdates its submission. Durations are NUnit seconds. Rows overlap.

| Job | Submit | Start | End | Seconds | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---:|---:|---:|---:|---:|---:|
| shelter | 21:21:16.693 | 21:21:30 | 21:21:31 | 0.338 | 17 | 17 | 0 | 0 | 0 |
| focus | 21:29:57.369 | 21:30:54 | 21:31:06 | 11.778 | 550 | 457 | 93 | 0 | 0 |
| focus2 | 21:32:57.332 | 21:33:53 | 21:34:06 | 12.817 | 561 | 561 | 0 | 0 | 0 |
| shelter2 | 21:34:38.905 | 21:34:53 | 21:34:54 | 0.342 | 17 | 17 | 0 | 0 | 0 |
| recovery | 21:35:04.505 | 21:35:18 | 21:37:31 | 132.883 | 31 | 31 | 0 | 0 | 0 |
| edit | 21:38:50.741 | 21:39:11 | 21:40:34 | 82.868 | 9047 | 8932 | 23 | 1 | 91 |
| edit2 | 21:41:55.143 | 21:42:15 | 21:43:37 | 81.933 | 9054 | 8945 | 17 | 1 | 91 |
| capture | 21:43:54.420 | 21:44:08 | 21:44:25 | 16.795 | 4 | 4 | 0 | 0 | 0 |
| play | 21:44:29.354 | 21:44:42 | 22:22:27 | 2264.189 | 282 | 280 | 2 | 0 | 0 |
| repeat | 22:24:28.702 | 22:25:00 | 22:26:32 | 91.197 | 2 | 2 | 0 | 0 | 0 |
| edit3 | 22:26:36.713 | 22:26:48 | 22:28:09 | 80.771 | 9055 | 8946 | 17 | 1 | 91 |
| play2 | 22:28:27.053 | 22:28:40 | 23:02:32 | 2031.404 | 282 | 282 | 0 | 0 | 0 |

- shelter and shelter2 ran PlayMode `SaveShelterTests` independently before and after the contract change. The second run preceded the first scene job.
- compile was submitted at 21:28:00.150 for the first eight focus tokens. Two CS1503 errors in AxeMasterCheckpointTests stopped compilation before NUnit produced XML. Its AssertSnapshot helper now takes the typed result. An explicit discard at the Play call site removed CS4014. The root observes that receipt.
- focus and focus2 ran EditMode with the following filter.

```text
ProfileStoreTests;ResumeFlowTests;HapticsSettingsTests;ShardWriterTests;PlaceWriterTests;SaveWriterTests;InMemorySaveStoreTests;SaveDtoTests;LocalJsonSaveStoreTests;AxeMasterSaveCompatibilityTests;SaveMigrationTests;FirstActiveHintTests;TableLocalizerTests;InstallerTests;ContentValidationTests;TestStartPanelTests;HomeScreenTests;ClassSelectPresenterTests;HeroesTabTests;DervishUnlockTests;RunEndFinishTests;PausePresenterTests;AxeMasterControlTests;AxeMasterRewardTests
```

- recovery used PlayMode `BootSmokeTests;DervishCampaignTests.BladedancerCheckpoint;SaveShelterTests`. The final recovery capture filter was `BootSmokeTests.FreshInstall;BootSmokeTests.Recover;BootSmokeTests.ProfileRetryButton`.
- edit, edit2 and edit3 ran unfiltered EditMode. play and play2 ran unfiltered PlayMode. Between them repeat ran PlayMode `AxeMasterPoolStressTests.PackleaderBaseline;AxeMasterVisualTests.Wave_OverlappingEffectsFreezeAndReuseThenPackleaderStartsClean`.

**Iteration findings.** The first focus run exposed 93 failures. Version was initially read through a helper gated on an as-yet unset version and reported unsupported version 0. This blocked valid reads, replacement and retirement tests. The probe also exposed an incomplete Descent test catalog missing enemy.spitter. Several fixtures attempted profile writes before initialization. Reading the version directly, using the shipped Boot catalog and explicitly initializing those isolated fixtures resolved these failures. Expanded focus2 passed 561/561.

The first full EditMode run exposed six additional failures beyond AR02. The missing Manual layout rule was restored for Bladedancer. AxeMasterRoster and PlaceList fixtures now initialize their disposable profiles before action. The nine new Pseudo rows were corrected to match the project's generator and expansion test. No production unlock or balance rule changed. See the case index below.

## 13. Intentional changes to test contracts

The nullable port assertions in SaveDtoTests and callers in EditMode and PlayMode now check explicit Missing or Loaded outcomes. Value access on failure throws. Existing implementations, recording stores, throwing and hanging fakes, stubs and fixture wrappers all use the same contract.

| Previous passing case in AR02 | Replacement and rationale |
|---|---|
| LocalJsonSaveStoreTests.Store_LoadWithNoFile_IsNull | Store_LoadWithNoFile_IsMissing checks both statuses and an empty directory. |
| Store_CorruptJson_DeletesAndReturnsNull, Store_UnknownVersion_DeletesAndReturnsNull, Store_NewerVersion_DeletesAndReturnsNull | RefusedRunPreservesBytes keeps malformed input, v0 and v99. It checks read status, failed Value access, refused write and clear, then compares bytes. |
| Store_CorruptProfile_DoesNotTakeTheRunWithIt | Parameterized cases keep the original syntax failure and verify refused profile writes, intact bytes and a separately readable stage 3. |
| Store_AMalformedBestRowIsDroppedNotFatal | MalformedProfileFieldsCannotBeSilentlyDropped checks bad stage values, array length, repeated ids and invalid selection. Dropping rows would turn the next save into a lossy rewrite. |
| Store_AnUnparseableIdIsDroppedNotFatal | Store_AnUnparseableIdPreservesTheEntireLegacyProfile rejects invalid entries and preserves the full wallet and list bytes. |
| ResumeFlowTests.Boot_UnreadableSave_IsAbsent | Boot_FailedReadBlocksMenuUntilSuccessfulRetry supplies actual failure statuses. The old stub supplied null, indistinguishable from first launch. |
| Boot_FaultedRunLoad_StillReachesTheMenu | Boot_FaultOrIncompatibleRunCannotReachMenu proves a faulted Task and an unknown mode both block navigation and all writes. |

No inherited failure was modified to pass. Legacy omitted keys with defined defaults remain covered. Comparing edit2 with AR02 gave nine superseded passing identities and 62 passing additions (47 LocalJsonSaveStore, six ProfileStore, nine ResumeFlow), a net 53. Final edit3 added `PlaceListTests.StaleCardsCannotUndoANewerHeroOrPlacePick` for 63 passing additions and a net increase of 54. All 11 PlaceList tests passed. Four new BootSmoke cases cover first launch and settings after restart, both load-recovery paths and retry of a real failed write.

## 14. Regression classification

AR02 full EditMode had 9,001 total, 8,892 passed, 17 failed, one inconclusive and 91 ignored. Compared multisets by full test name, result, NUnit label and failure message. Every inherited failure matched exactly in edit2 and edit3. No new failed, inconclusive or ignored row appeared. The 17 messages fall into these groups.

- LowerControlsArt expected 43 HUD pieces and counted 61.
- HeroGrid had nine ArgumentOutOfRangeException index errors, two NullReferenceException portrait fits and a roster count of zero instead of four.
- Palette expected nine Essence readers and found twelve. Its serialized cyan search found existing entries including PlaceCard.prefab and Menu.unity.
- Both EnemyHealthBar DPI assertions printed expected and actual (0.60, 0.60). [Traps §7](../Traps.md#7-tests-nunit-allocation) records this batch-sensitive sizing issue.
- PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock remained inconclusive with the Editor clock running. The 91 Ignored rows still depend on absent external GeminiSamples UI artwork.

**Inherited failures by full name**

```text
Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
```

AR01 PlayMode passed 278/278. The first unfiltered AR03 job passed 280/282, including the four new cases. All 278 existing identities remained. Two formerly passing tests failed, with no persistence exception at either failure.

- `Soulvail.Tests.PlayMode.AxeMasterPoolStressTests.PackleaderBaseline` timed out trying to warm and intercept an ordinary pair in Run stage 26. Expected less than 222.235916f, observed 222.250809f. The wait requires hits, early turns and two outgoing axes together. Test Start uses a changing clock seed which this case does not print. The isolated rerun passed in 82.036 s with 112 pair hits, 18 early turns and zero residual tracked objects or timers at stage 26. AR01 records an earlier timeout in the sibling MaximumRankAxeMaster case.
- `Soulvail.Tests.PlayMode.AxeMasterVisualTests.Wave_OverlappingEffectsFreezeAndReuseThenPackleaderStartsClean` expected True and got False at AxeMasterVisualTests.cs line 145. The assertion checks stopped, empty trails immediately after simulation and Hurl conditions clear. BeastmasterAnimatorView.LateUpdate draws or clears them. The coroutine can observe simulation before that presentation pass. The isolated rerun passed in 9.056 s using the same game seed 7. The exact failing frame was not captured.

Both failures are consistent with timing or encounter sensitivity. Neither trace shows a changed progression result. No axe, frame-order, deadline or assertion change was made. NUnit seeds for the two cases in order were 1281719188 and 1625311068 in play, 277298606 and 1147741625 in repeat. Those are distinct from the in-game seeds.

The final unfiltered play2 job passed **282/282**. Case comparison with AR01 found only the four passing additions. Both intermittent cases passed again in the complete run, in 80.550 s and 34.589 s (NUnit seeds 366059887 and 962890996). Treat the first two failures as nondeterministic observations. No reproducible regression attributable to AR03 remains.

## 15. Unity Editor verification

- ContentValidation 32/32, localization sweep 14/14, Jungle 79/79 and Sunscar 124/124 passed in edit3. SaveDto 62/62, SaveMigration 25/25, PlayerProfile 10/10, InMemorySaveStore 6/6, LocalJsonSaveStore 78/78, ProfileStore 17/17, ResumeFlow 38/38, SaveWriter 19/19, ShardWriter 16/16 and PlaceWriter 9/9 passed. The AR02 entry refusals and Descent regression cases stayed green.
- Delayed and reordered operations use controlled TaskCompletionSource instances in Editor EditMode. The store cannot finish an unissued write, and a duplicate completion is refused. Real Windows temporary directories reproduce exclusive read locks, denied staging, a destination readable but locked against replacement, stale files, orphan recovery and conflicting backups. A real v5 to v6 run migration collides in the Manual-slot guard after the third-axe rename. These tests do not simulate device power loss.
- The four dedicated BootSmoke tests recreated the VContainer root and used real Boot, Menu and Run scenes. A fresh install stayed file-free until changing HapticsSettings. A second boot read the disabled value. A disposable future profile and truncated checkpoint each blocked Menu twice. Correcting only the failed file and tapping Retry restored 456 Shards and Ranger's Jungle stage 3 (seed 30317). The actual Continue button entered that stage. A sharing violation left 42 Shards acknowledged and 52 visible. Retry saved exactly 52. Tests exercised the settings adapter directly.
- Inspected the landscape Editor captures under `Logs/AR03/capture/` for the failure panel, pending notice and recovered Menu. The original capture pass needed an explicit render of the existing character preview camera. The corrected captures show the Ranger preview, place and stage label. Retry fits beside its message. No scene or prefab layout changed. The panel capture isolates its canvas.
- The focused checkpoint driver used Test Start at stage 25 with Jungle seed 36075390 and Sunscar seed 36102265. Both restored level 30 and 187 HP after Quit and Continue at stage 26. The tests use assisted combat and real control handlers.

Campaign seeds in Jungle and Sunscar order for EarnAndSpendAcrossEveryGate and BladedancerCheckpoint were 31021000 / 31136359 and 31791781 / 31813703 in AR01, then 36831500 / 36954140 and 37731406 / 37758093 in play. Final play2 used 39527984 / 39643140 and 40283546 / 40304125. BootSmoke passed 12/12, both AxeMaster checkpoint and pause fixtures passed 5/5 combined, BladedancerCampaign 7/7, DervishCampaign 17/17 and SoulBondCampaign 16/16. The full routes covered death, retirement, victory, progression, hero and place choices and continued play.

Final compilation succeeded. The Editor logs contained no C# errors or warnings in edit3 or play2. PlayMode logged the expected sharing violation, two corrupt checkpoint reads and two unsupported profile reads during deliberate failures. The same three Event System warnings and direct-entry seed warning occurred in AR01. Shelter recovery tests exercised abandoned records and conflicting disposable files. EditMode includes deliberate failed reads, failed writes and malformed content fixtures. No unexpected save error remained on a healthy path. `dotnet format whitespace --folder --verify-no-changes --include <files>` passed on all 48 changed C# files. `git diff --check` passed.

## 16. Save integrity verification

With Unity and Soulvail closed, inspected the actual save directory, checked for pending shelter records, opened the sole original exclusively and made a separate verified copy in `%LOCALAPPDATA%\Soulvail-AR03-96f3d7f8`. The current inventory matched the previous baseline independently.

| Starting file | Bytes | SHA-256 |
|---|---:|---|
| profile.json | 870 | `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9` |

There was no run, Arena, temporary or backup save. Before each job the wrapper compared both manifests, refused an active process, lock or pending recovery, parked the original outside the live path and installed twelve disposable sentinels. SaveShelter already covers profile.json, run.json and arena.json with bare, .tmp, .bak and .backup names. The wrapper verified all twelve hashes after exit before moving the sentinels aside and restoring the original. Protection also covered the independent shelter runs and EditMode.

The compiler-aborted job left a zero-byte UnityLockfile. The wrapper stopped safely. Confirmed no Editor via process list and CLI, obtained exclusive access to the stale lock and parked it in the ignored job folder. Verified the parked original, independent copy and all sentinels before completing that restoration. No ambiguous owner data appeared.

Audited all 13 submissions including the compile abort. All 13 pre/post sentinel manifests matched and all 13 restored manifests matched the starting manifest. The final live inventory contained only the original 870-byte profile among save files. SHA-256 matched the table above and direct byte comparison against the protected copy succeeded. No live temporary, backup, checkpoint or pending shelter remained. The verified backup stays outside the worktree. No player data or job output is included in the commit.

## 17. Known risks and limitations

- Recovery protects files under one local writer. Concurrent external editing, device storage failure, sudden power loss and a process kill before acknowledgement are outside the guarantee. No persistent journal or multi-file transaction was introduced.
- A readable primary wins. Without a primary, conflicting backup evidence intentionally requires external correction. Unsupported versions need a compatible build. Retry alone cannot repair permanent corruption.
- Scoped SaveWriter retains its existing checkpoint queue and log-on-failure behavior. Cross-scope asynchronous **run** ordering, retirement versus payout crash windows, two-slot routing and exactly-once settlement across process failure remain separate work. The root queue serializes the whole **profile**. It cannot atomically commit two different files.
- Compatibility probing instantiates a temporary simulation on a saved launch. Editor verification covers authored gameplay, temporary files and landscape captures. No Android player, physical rotation, actual OS kill, thermal or phone performance measurement was performed.

## 18. Recommendation

After approval, proceed to AR04. The first-boss evidence and v5 to v6 profile migration will need the ordered writer and explicit acknowledgement established here. Preserve independent checkpoint routing and settlement for their own tasks. No AR04 work started.

## 19. Acceptance

**AR03 complete, ready for owner approval.** All 63 new EditMode case identities and four new PlayMode cases passed. The full suites finished, inherited EditMode failures were unchanged, both intermittent PlayMode cases passed in isolation and in the final suite, and the original save was restored byte-for-byte. No acceptance blocker remains. AR04 requires separate approval.

<details>
<summary>New passing test identities by method (number of cases)</summary>

```text
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.BackupConflictRequiresRecovery  (2)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.DefaultDtosCannotReplaceProgress  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.DeniedReadAndStagingFailureAreRetryable  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.ExclusiveLockIsUnavailableThenRetryReadsOriginal  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.FailedMigrationCannotRemoveSource  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped  (8)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.NewerTempCannotWinOrResurrectRetiredCheckpoint  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes  (7)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunPreservesBytes  (6)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.ReplacementDeniedAfterStagingPreservesPrimary  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_AnUnparseableIdPreservesTheEntireLegacyProfile  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt  (11)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_LoadWithNoFile_IsMissing  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.TemporaryOnlyIsValidatedAndRecoveredOnce  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.UnsupportedTemporaryDoesNotDisplacePrimaryOrGetDeleted  (1)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.UnusableTemporaryIsNeverOverwritten  (3)
Soulvail.Tests.Game.Adapters.ProfileStoreTests.FailedWriteCannotBlockLaterChanges  (2)
Soulvail.Tests.Game.Adapters.ProfileStoreTests.LaterMutationAfterFailureCommitsBothWithoutReplaying  (1)
Soulvail.Tests.Game.Adapters.ProfileStoreTests.NoMutationBeforeInitialization  (1)
Soulvail.Tests.Game.Adapters.ProfileStoreTests.PurchaseAndSceneAwardsSurviveDisposalFailuresAndRepeatedRetry  (1)
Soulvail.Tests.Game.Adapters.ProfileStoreTests.SelectionSettingsAndHintAwaitEachEarlierWrite  (1)
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_DirectMenuCannotLaunchWhileCheckpointIsUnresolved  (1)
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_DisposedAttemptCannotReplaceLaterBoot  (1)
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_FailedReadBlocksMenuUntilSuccessfulRetry  (3)
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_FaultOrIncompatibleRunCannotReachMenu  (2)
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_JoinsBothReadsBeforePublishing  (2)
Soulvail.Tests.Game.Presentation.PlaceListTests.StaleCardsCannotUndoANewerHeroOrPlacePick  (1)
Soulvail.Tests.PlayMode.BootSmokeTests.FreshInstallDoesNotWriteUntilSettingsChange  (1)
Soulvail.Tests.PlayMode.BootSmokeTests.ProfileRetryButtonPersistsExactlyOnceAfterSharingViolation  (1)
Soulvail.Tests.PlayMode.BootSmokeTests.RecoverCheckpointAtBoot  (1)
Soulvail.Tests.PlayMode.BootSmokeTests.RecoverProfileAtBoot  (1)
```

</details>

<details>
<summary>Resolved failures from development iterations</summary>

The first focus run failed these cases before correction. The full edit iteration also contained the 17 inherited names listed above.

```text
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.ChoiceWithoutRanksReopensAtEligibleLevel
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.PreChangeRunKeepsProgressAndMigratesOnlyRenamedRanks
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.ProfilePreservesHistoryAndCampaignFields(False)
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.ProfilePreservesHistoryAndCampaignFields(True)
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.PartialAxeMaster_RepeatedlyRestoresFromSameJson
Soulvail.Tests.Game.Adapters.AxeMasterSaveCompatibilityTests.FullAxeMaster_RepeatedlyRestoresFromSameJson
Soulvail.Tests.Game.Adapters.DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(False)
Soulvail.Tests.Game.Adapters.DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(True)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.DeniedReadAndStagingFailureAreRetryable
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.ExclusiveLockIsUnavailableThenRetryReadsOriginal
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.FailedMigrationCannotRemoveSource
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V1Profile_DecodesToTheExpectedProfile
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V1Run_DecodesToTheExpectedSnapshot
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V2Profile_DecodesToTheExpectedProfile
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V2Run_DecodesToTheExpectedSnapshot
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V3Run_CarryingAnEconomy_StillGetsV3sMeaning
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V3Run_DecodesToTheExpectedSnapshot
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V4Run_DecodesToTheExpectedSnapshot
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Fixture_V4Run_WithoutTheNewArrays_Decodes
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.LockedDestinationKeepsLastCheckpointAndAllowsNextWrite
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("\"bestStages\":[12]","\"bestStages\":[0]")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("\"bestStages\":[12]","\"bestStages\":[]")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("\"bestStages\":[12]","\"bestStages\":[7,9,0,3]")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("\"finishedModeIds\":[\"mode.jungle\"]","\"finishedModeIds\":[\"mode.jungle\",\"mode.jungle\"]")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("character.ranger","Not An Id")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("enemy.husk","")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("220","-1")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.MalformedProfileFieldsCannotBeSilentlyDropped("220","2147483648")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.NewerTempCannotWinOrResurrectRetiredCheckpoint
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Profile_V5_RoundTrips
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("mode.descent","Not an id")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("character.oathbound","")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("\"stageIndex\":4","\"stageIndex\":0")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("\"seed\":-20260912,","")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("\"randomMisc\":18446744073709551615","\"randomMisc\":-1")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("72.5","-1")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunFieldPreservesBytes("2026-09-12T08:30:00.0000000+00:00","yesterday")
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RefusedRunPreservesBytes("{\"version\":1}",Invalid)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.RepeatedReplacementAlwaysReadsTheLatestStage
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.ReplacementDeniedAfterStagingPreservesPrimary
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Roundtrip_PreservesTheHole
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_ADocumentWithoutTheNewFieldsDecodes
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_AnUnparseableIdPreservesTheEntireLegacyProfile
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_AV4FileWithoutTheFieldReadsFalse
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_ClearDeletesTheRunFile
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CompletesSynchronously
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{ not json",Corrupt)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("",Corrupt)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{\"version\":5,",Corrupt)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{\"version\":5}",Invalid)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{\"version\":6}",Unsupported)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{\"version\":1,\"hapticsEnabled\":1}",Invalid)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_CorruptProfile_DoesNotTakeTheRunWithIt("{\"version\":1,\"version\":2}",Corrupt)
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_ReadsTheV3ProfileLiteral
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_ReadsTheV4ProfileLiteral
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsAProfile
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsARun
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsClaimed
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsMaxUlongStreamState
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_RoundTripsTheTimestamp
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_SaveReplaces
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.Store_StrayTempFileIsIgnored
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.TemporaryOnlyIsValidatedAndRecoveredOnce
Soulvail.Tests.Game.Adapters.LocalJsonSaveStoreTests.UnusableTemporaryIsNeverOverwritten("{}",Invalid)
Soulvail.Tests.Game.Adapters.SaveWriterTests.Writer_VictoryRetiresTheLocalCheckpointAcrossRelaunch
Soulvail.Tests.Game.Composition.ResumeFlowTests.Boot_LoadsBeforeLeavingBoot
Soulvail.Tests.Game.Composition.ResumeFlowTests.Continue_AfterAQuitResumesTheRunJustPlayed
Soulvail.Tests.Game.Composition.ResumeFlowTests.Continue_IsHiddenAfterADeath
Soulvail.Tests.Game.Content.AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock
Soulvail.Tests.Game.Presentation.AxeMasterControlTests.HurlFirstHint_WaitsForCombatAndDismissesOnce(False)
Soulvail.Tests.Game.Presentation.AxeMasterControlTests.HurlFirstHint_WaitsForCombatAndDismissesOnce(True)
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.FreePicks_KeepFirstActiveArmedAcrossLaterPicksWithoutAnOffer
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_ClosedOfferWaitsForTheTickerToReleasePause
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_DismissesOnItsOwn
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_DismissesOnTap
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_IgnoresANonFiniteDwell
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_ShowsOnTheFirstActive
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_SpendsTheFlagOnShow
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_SurvivesARestart
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_TakesNoTouches
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.Hint_WaitsForTheScreenToClose
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.HurlBeforePounce_WaitsForCombatAfterTreeClose(False)
Soulvail.Tests.Game.Presentation.FirstActiveHintTests.HurlBeforePounce_WaitsForCombatAfterTreeClose(True)
Soulvail.Tests.Game.Presentation.HeroesTabTests.HeroDetailCard_Show_DisplaysPickedBadgeInPlayerColor
Soulvail.Tests.Game.Presentation.HomeScreenTests.Play_StartsWithPicks
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_LandscapeSafeArea_SeparatesHeroAndActions(914,411,True)
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_LandscapeSafeArea_SeparatesHeroAndActions(780,360,True)
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_LaterCheckpoint_ResumesAtArrivalStage
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_SavePresent_ShowsBlueContinueAndGreenPlay(1)
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_SavePresent_ShowsBlueContinueAndGreenPlay(11)
Soulvail.Tests.Game.Presentation.HomeScreenTests.PlayTab_SavePresent_ShowsBlueContinueAndGreenPlay(30)
Soulvail.Tests.Game.Presentation.PausePresenterTests.Quit_LeavesTheRunOnDisk
Soulvail.Tests.Game.Presentation.RunEndFinishTests.ApexDeed_UnlocksBeastmasterOnlyAfterVictory
```

The six additional failures from the first full EditMode run were

```text
Soulvail.Tests.Game.Composition.BladedancerResumeTests.StaleSlotsLeaveHolesAndUnlistedActivesRemainAuto(True)
Soulvail.Tests.Game.Content.AxeMasterRosterTests.OrdinaryEligibilityAndOathboundSelectionProgressionAndCombat
Soulvail.Tests.Game.LocalisationSweepTests.Pseudo_IsLongerThanEnglish
Soulvail.Tests.Game.LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput
Soulvail.Tests.Game.Presentation.PlaceListTests.PlaceList_LockedAndSoon_IgnoreTaps
Soulvail.Tests.Game.Presentation.PlaceListTests.PlaceList_RendersListedAndSoonAndReusesPool
```

</details>
