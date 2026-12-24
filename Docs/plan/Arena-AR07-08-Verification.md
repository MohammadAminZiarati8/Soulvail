# AR07–08 · Score and settle each attempt once

24 December 2026 · Windows Unity 6000.3.23f1 · `main` at `3a89cfc8` plus this change

## Scope and calculation

[AR07–08](Arena-Implementation.md#phase-2--two-slots-and-settlement) is one consolidated task. The [score](../../Assets/_Project/Core/Run/ArenaScore.cs) consumes controlled facts for a resolved plan. No production Arena mode, entry, simulation, ad, entitlement source, cloud service or UI was added. The existing profile v6, Arena v1 rules 1 and stage v8 files suffice. No migration or serialized field change.

- A prepared first draw has reached zero. Opening admits a wave. Rest saves the completed count and a preview. Death and confirmed Finish freeze the same counters. Death takes precedence over Finish. The caller supplies resolved hits and deaths before choosing that edge. Closing the score forbids another clear or accumulation.
- Count distinct kills by wave and appointment ordinal, including eligible support. Exclude cleanup and stale or duplicate ordinals. Only a planned boss earns boss pay. Effective damage sums positive friendly applied damage limited by remaining HP, including assists. The clock accepts unpaused simulation deltas including rest. Presentation rounding does not enter the stored totals.
- First kill of a pair can journal a high-water credit while keeping the opening counters, plan and build. After interruption the other member dying first still earns only one credit. Two kills in one pass earn two. A mutual kill keeps credits but grants no new clear. Actual combat attribution, live ID binding, blocking simulation on writes and replay of hero effects belong to later tasks.
- For positive wave `w`, use `b = (w - 1) / 5` with integer division. [Rules 1](../../Assets/_Project/Core/Run/ArenaRewards.cs) implement the plan's rate table as `min(10, roundHalfUp(5 + 1.25b))` per clear and `min(50, 25 + 5b)` per appointed boss. Clamp the band first. The half at 7.5 gives 8. No fractional accumulation or total cap. Recheck stored sums in bounded time using capped blocks and possible pair counts. The only pre-cap pair discounts relative to 50 are 10 at 20 or 5 at 25. Adjacent pairs are excluded.
- Amounts accumulate in checked 64-bit integers. Wallet and receipt conversion is checked. An unrepresentable result stays terminal and can be retried after capacity becomes available. A failed bonus never changes the base payment. Per-hero rows merge by maximum, overall is derived. The prior settled hero best stays in the terminal.

| Trace | Reached / cleared | Expected and observed base Shards |
|---|---|---|
| A · first block, second block, end of wave 12 | 5/5, 10/10, 12/12 | 25 + 25 = 50, then 110, then 126 |
| B · first appointed kill at 20, death or Finish | 20/19 | 131 clears + 130 bosses = 261 for four credited bosses |
| B · both die with the player | 20/19 | 301, no extra 9 |
| B · solo or both cleared alive | 20/20 | 270 solo, 310 pair, 620 with one verified bonus on the pair |
| C · saved rest after 5, replay 6 and die before clearing | 6/5 | 50, with interrupted regular facts discarded |
| Pair at 20, solo through 25, 30 and 1,000 | 25/25, 30/30, 1,000/1,000 | 405, 505, 19,905 |

## Durable transitions and recovery

[BootFlow](../../Assets/_Project/Game/Composition/BootFlow.cs) joins the typed Arena read with the bound profile independently of Campaign. [ArenaSettlement](../../Assets/_Project/Core/Save/ArenaSettlement.cs) classifies the durable pair. The [boot writer](../../Assets/_Project/Game/Adapters/ArenaSaveWriter.cs) holds one in-flight transition and retains the exact failed intent. The caller waits for acknowledgement. It rejects competing requests while held. The same reducer runs on boot and retry.

| Evidence | Decision |
|---|---|
| Missing Arena, no binding | Empty or retired according to settled sequence. Allow a fresh ID at the next sequence. |
| Prepared revision 1, next sequence and matching lineage, owned hero and previous best | Bind in one profile replacement, then persist opening revision 2 before admission. A bound prepared file skips the first write. |
| Bound opening, credit journal or rest | Resume the exact boundary. No payout or redraw. A rest preview never enters the record. |
| Matching unpaid terminal | Never resume. Merge wallet, hero best, settled sequence, removed binding and unclaimed receipt in one profile replacement. |
| Matching paid terminal | Retain results without a second base award. Require an exact terminal stamp, positive unclaimed receipt and verified completion for a single additional base amount. Tests inject this input. |
| Dismissal | Retire the matching paid terminal only. Keep the profile receipt and settled sequence. A failed delete leaves the result available. |
| Missing bound slot, unresolved read, mismatched lineage, identity, hero, revision, amount, phase or stale sequence | Refuse the operation. Preserve evidence and keep a healthy Campaign usable. A shared profile fault blocks both. |
| Lost acknowledgement | Reread the durable payload. Accept the exact committed operation, otherwise keep the retry guard. A sole valid staged creation can recover under AR05. Conflicting terminal evidence blocks the older primary. |

[ProfileStore](../../Assets/_Project/Game/Adapters/ProfileStore.cs) keeps an unacknowledged Arena delta private. Ordinary edits still apply immediately. A purchase or Campaign write accepted while payment is pending carries the same guarded settlement in its queued snapshot. The profile queue verifies the exact Arena boundary and the acknowledged or uncertain profile before replacing. The adapter verifies staged and committed profile bytes. Successful settlement exposes the receipt and balance together. Within the acknowledged lineage, a stale full profile cannot remove a binding, reduce the settled sequence or reverse a claimed bonus.

## Fault injection

[ArenaSettlementTests](../../Assets/_Project/Tests/Game/Adapters/ArenaSettlementTests.cs) places a fault either before the real operation or after the underlying local store succeeds. Each edge was exercised in both directions. Recreated stores and BootFlow instances read the same isolated files. Every case compares the Campaign SHA-256 in teardown.

| Interrupted operation | Before replacement | After replacement with lost acknowledgement |
|---|---|---|
| Prepared creation | No admission, retry the same ID | Reread prepared, bind and open |
| Bind | Unbound prepared survives, boot binds once | Reread binding, open once |
| First opening | Bound prepared survives | Revision 2 recovered |
| Clear to rest | Prior opening retained | Exactly one clear, preview only |
| Rest to combat | Rest retained | Next opening reached once |
| First appointed credit | Retry the exact opening update | High-water credit survives replay in reverse kill order |
| Terminal | Live intent held for retry. A cold boot before commit can replay the previous opening. | Reread terminal and pay once |
| Base profile write | Terminal retained. Next boot pays. | Acknowledge the exact receipt without adding again |
| Bonus | Base remains paid, bonus unclaimed on restart | Claim persists. Subsequent requests refuse. |
| Retirement | Result retained and deletion retryable | Confirm absence and keep the receipt |

The delayed tests hold the terminal, profile, bonus or retirement operation open. Duplicate requests, disposal, stale stamps and a competing purchase cannot launch a second settlement. A 6,000 wallet minus a 5,000 Beastmaster purchase plus 91 unrelated Shards and 5 for Arena ended at 1,096 with ownership, locale, hint, haptics, completion, stage and record intact. Another case loses both the payment acknowledgement and its first readback, then merges a later 10-Shard spend. Cancellation, skipped and unavailable inputs pay nothing. A Windows read handle denied a real replacement. Both primaries were unchanged before the exact retry. Conflicting and unreadable files were preserved.

## Restart evidence

[ArenaReloadTests](../../Assets/_Project/Tests/Game/Adapters/ArenaReloadTests.cs) forced an Editor script reload between terminal and profile replacement and verified loss of the AppDomain marker. Two fresh boots produced one receipt and identical paid bytes. [ArenaRoutingTests](../../Assets/_Project/Tests/PlayMode/ArenaRoutingTests.cs) recreated real BootScopes around prepared, terminal and bonus writes. The wallet moved 100 → 105 → 110. Dismissal removed only Arena and preserved Beastmaster Jungle seed 70801. The fixture removed its unlisted test catalog on exit.

A temporary local probe also spanned three distinct Editor processes. Job `0621ca6e` exited with a committed Ranger Finish and unpaid profile. Job `e07681c4` reconciled the files. Job `ffd36751` reopened the paid result. The probe passed in all three and was removed. Expected and observed were seed −505, sequence 1, revision 4, attempt `00000001000000000000000000000000`, reached 1, cleared 1, prior best 17 retained, 3 kills, 0 bosses, 12.5 seconds, 74.125 damage, 5 due, wallet 500 → 505 → 505. The active ID cleared and the receipt held the same ID, settled sequence 1, base 5 and no bonus.

| File | Bytes | SHA-256 |
|---|---:|---|
| Unpaid profile | 654 | `D63DE01AD42A5797FC67DFBF6C64ED485337BDD73E3F097B7564AB798B52D00C` |
| Paid profile, unchanged on third launch | 670 | `E18175AEEFB3B84513F1630068462289CEA343A5CE6EEFC74C19ECD046BBE964` |
| Arena terminal, all launches | 424 | `A54D0087072659AB36E1570FB59C3D8D04D357096CCABD30F3B5C96364F89FC5` |
| Jungle v8 seed 50508, all launches | 542 | `1BA369EFF38B9827F5F2DB9707BD22438783DDEDB6F70036DC5CDD9B722FE05E` |

## Selection and iterations

The Unity CLI reported no open project. [UnityChecks](../../Tools/UnityChecks.cs) launched one pinned Editor at a time in the unlocked worktree. XML start times were checked against UTC submission and test names against the filters. [Workflow §2](../Workflow.md#2-verifying-in-the-editor) guided scope. Storage, boot, launch, wallet, class and place access, Campaign and legacy compatibility, Test Start, resume and writer callers were selected. The shared reload failure warranted both Campaign content sets, spawn marker, snapshot and pooling checks. No change to combat calculations, package versions, UI or level assets warranted an unfiltered suite.

| Job | Mode and purpose | Submitted / XML start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| `3251f5b6` | Edit · existing storage and launch callers | 21:11:59 / 21:12:49 | 263 | 263 | 0 | 0 | 0 |
| `03847ac8` | Edit · initial score and fault matrix | 21:15:23 / 21:15:47 | 79 | 79 | 0 | 0 | 0 |
| `7d6ab35e` | Play · scenes, boot, shelter, campaign controls | 21:17:35 / 21:17:52 | 67 | 67 | 0 | 0 | 0 |
| `0621ca6e` | Edit · added private pending balance, reload, process probe and journal | 21:22:36 / 21:23:18 | 110 | 109 | 1 | 0 | 0 |
| `e07681c4` | Edit · broader callers and second process | 21:24:20 / 21:26:05 | 901 | 898 | 3 | 0 | 0 |
| `ffd36751` | Edit · architecture correction, stage 30 and third process | 21:27:22 / 21:27:54 | 115 | 115 | 0 | 0 | 0 |
| `477b9f3c` | Edit · combined repository selection | 21:28:37 / 21:30:20 | 900 | 898 | 2 | 0 | 0 |
| `5e75daea` | Edit · trace after script reload | 21:31:42 / 21:32:12 | 179 | 177 | 2 | 0 | 0 |
| `d0fd254d` | Edit · isolate marker cache | 21:33:00 / 21:33:28 | 126 | 124 | 2 | 0 | 0 |
| `2df9c32a` | Edit · shared cache correction and expanded callers | 21:34:00 / 21:35:53 | 1,076 | 1,075 | 1 | 0 | 0 |
| `c89493ae` | Edit · final selection including locked bonus | 21:37:24 / 21:39:16 | 1,077 | 1,077 | 0 | 0 | 0 |
| `a3f4ca71` | Play · final scene and save checks | 21:40:25 / 21:40:39 | 67 | 67 | 0 | 0 | 0 |

Final unique total was **1,144/1,144**. All 785 matching EditMode and 58 matching PlayMode results agreed with the [AR01 baseline](Arena-AR01-Verification.md). The final logs had no C# errors or warnings. Injected storage failures produced the expected diagnostics. The 16 touched C# files passed the whitespace gate.

### Failures and corrections

- `ArenaSettlementTests.ReplacedProfileOrChangedSlotCannotBeOverwritten` failed its Campaign-ready precondition. The replacement fixture had omitted ownership of the checkpoint's Beastmaster. Restored that ownership in the fixture, renamed the profile case `ReplacedProfileCannotBeOverwritten` and tested newer-slot protection separately.
- `ClassUnlocksTests.Profile_CarriesNoNumberThatAffectsARun` identified a new profile reader outside Core.Save. Moved the reducer into Core.Save beside the access and profile code. Scoring takes boundary facts and never reads a PlayerProfile. The architecture assertion is unchanged.
- `SunscarTests.Stage30_EitherEntrySpawnsOnlyTheBuriedKingAndFinishesSunscarOnce(29)` and the same method with `(30)` passed alone. The fixture-name check in UnityChecks returned nonzero for the method filter in `ffd36751`. XML confirmed both names passed. Full fixture selection reproduced both failures after two domain reloads, including with only ArenaReloadTests and SunscarTests. A temporary trace showed 160 simulated seconds with zero enemies. The Dunes prefab retained a cached count of eight and returned a list of zero points. Unity had restored the integer and lost its read-only view. [ArenaView](../../Assets/_Project/Game/Arena/ArenaView.cs) now compares marker count with the collection it returns. The new reload test checks all eight Dunes markers before and after reload. Temporary diagnostics were removed. The original Sunscar assertions, simulation limits and assets are unchanged. This shared cache repair is the only change outside settlement and its callers. It adds no AR09 content.

- `ArenaSettlementTests.ReplacementEdges(Rest,True)` recovered the simulated rest acknowledgement, then Windows reported “Unable to remove the file to be replaced” on a real profile bonus replacement. The previous two 1 ms sleeps did not cover this transient failure. Windows now requests 1, 2, 4 and 8 ms backoff only on an I/O failure while both files still exist. Persistent locks still fail closed. Added a real locked-profile bonus case that checks both file hashes, the unspent base and a successful exact retry after release.

### Final filters

EditMode includes [ArenaScoreTests](../../Assets/_Project/Tests/Core/Run/ArenaScoreTests.cs) and the storage cases above.

```text
ArenaScoreTests ArenaSettlementTests ArenaLaunchTests ArenaReloadTests ArenaSnapshotTests
ArenaDiskTests ProfileStoreTests LocalJsonSaveStoreTests InMemorySaveStoreTests SaveDtoTests
SaveMigrationTests PlayerProfileTests InstallerTests ResumeFlowTests RunSessionResumeTests
ClassSelectRosterTests TestStartTests TestStartPanelTests SaveWriterTests ShardWriterTests
PlaceWriterTests AxeMasterResumeTests AxeMasterSaveCompatibilityTests DervishResumeTests
BladedancerResumeTests HomeScreenTests PlaceListTests RunEndFinishTests AxeMasterRewardTests
SavedRunTests DervishUnlockTests SunscarTests ClassUnlocksTests PlaceUnlocksTests
HapticsSettingsTests ShardPayoutTests ArenaPoolTests ArenaViewTests SnapshotBuilderTests
JungleTests JungleArenaRotationTests
```

PlayMode used the following fixtures.

```text
SaveShelterTests BootSmokeTests ArenaRoutingTests BeastmasterEntryTests
RunBodyTests FrameOrderTests AxeMasterCheckpointTests
```

## Protection and limits

The initial live inventory contained a single 870-byte `profile.json`. A separately hashed copy lives under `%TEMP%/ar0708-soul/original`. Before each job the wrapper checked the unlocked project, parked the original outside the live folder and substituted twelve hashed disposable primary, .tmp, .bak and .backup files for profile, run and Arena. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) additionally parked those files for PlayMode. EditMode disk tests and the cold probe used separate temporary directories.

The last wrapper session was interrupted. The completed XML and Editor log survived. After confirming Editor exit and absence of the lock and shelter, I verified all twelve sentinel hashes, the parked profile and its independent backup. I moved the verified sentinels to `%TEMP%/ar0708-soul/verified-a3f4` and restored the original. The live profile and backup matched the initial SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. No live checkpoint, staging file or pending shelter remained.

The guarantee assumes one boot writer and intact local history. A crash before terminal durability may allow replay. The existing profile binds the active attempt by GUID and sequence. Its receipt stores the last paid identity, hero, wave, base and bonus flag. The Arena file supplies the full summary and revision. Offline files cannot prove authenticity or detect rollback of a complete consistent history. Windows process restarts and sharing failures do not establish physical power-loss behavior or Android durability. No live entitlement, provider, gameplay or public Arena launch was tested or enabled. Stop before AR09.
