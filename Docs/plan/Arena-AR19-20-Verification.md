# AR19–20 · Interrupted Arena recovery and independent saves

26 December 2026 · Windows · Unity 6000.3.23f1 · AR09 greybox · base `597594c6f1a413c7b75e858654e9681472d2a0c7`. [Task and acceptance criteria](Arena-Implementation.md#phase-4--save-compatibility). G1 remains owner-approved.

## Authority at interruption

The [AR07–08 writer](Arena-AR07-08-Verification.md) already serialized economic transitions against the boot profile. [AR17](Arena-AR17-Verification.md) captured composed openings and [AR18](Arena-AR18-Verification.md) added exact hero continuity. The development journey itself still supplied acknowledgements and settlement. A rest lacked a restorable hero boundary. A score journal alone could not hold a live step. The production ticker now submits these edges, including death and explicit Finish. Journey assertions observe actual receipts.

The durable inventory consists of the shared profile (lineage, binding, sequence, receipt, bests and existing preferences and progression), independent Campaign stage and Arena slot. Each has a primary, sibling temporary and possible backup evidence. In memory, Boot owns the profile queue, acknowledged mirrors, one Arena writer and pending immutable replacement. A Run owns the random streams, run session, recorder, world and pause. Bodies, pooled views, targets, missiles and buffered commands stay in that Run.

| Last accepted state | Legal operation and acknowledgement | Authority after interruption |
| --- | --- | --- |
| Missing or retired | Prepare revision 1 for the unlocked lineage, next sequence and a new attempt | No binding or reached wave until evidence exists |
| Prepared | Validate the actual first opening, acknowledge profile binding, then replace with revision 2 | Reconcile an unbound or bound preparation from the same plan |
| Opening | Play the exact admitted wave. An appointed first kill in a pair may replace it with a credited opening | Restart from the opening, preserving its highest earned ordinal |
| Living clear | Drain resolved facts, apply XP, recovery and one preview composition. Commit rest with the new totals, build, clock and plan | Replay from the previous opening until the rest commits. Once accepted, restore the full short rest without resolving the clear again |
| Rest | Simulate from the saved boundary. Acknowledge the next opening before releasing warnings | Reached stays at the completed wave during preview. A durable successor replaces this rest |
| Death or confirmed Finish | Freeze one terminal with final totals. Commit it before paying the profile | A committed terminal is ineligible for play. Reconcile payment against its exact stamp |
| Paid | Acknowledge the base receipt, optionally persist one verified bonus, retire only this terminal | Reopening an existing receipt cannot pay it again. A later attempt has its own identity |
| Unresolved or conflicting | Preserve source bytes and block affected operations | No implied empty slot, guessed build or automatic rollback from terminal evidence |

[RunSession](../../Assets/_Project/Core/Run/RunSession.cs) guards reentrant ticks and player commands across the transition. Death keeps valid appointed kills, takes precedence over clear, XP and healing, and cannot be displaced by Finish. Confirmed Finish is legal at rest or in paused combat, drains already resolved hits and advances no clock. Plain End, focus change, Quit, unload and Home grant nothing. At the six-wave development horizon the existing stop remains. The recovery route interrupts or ends wave 6 before clearing it.

[ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) restores a resting board, the saved composition and history. It publishes the rest and emits sector previews with the first world pads. The composer checks the saved signature history. No new encounter draw occurs. [ArenaRecorder](../../Assets/_Project/Core/Save/ArenaRecorder.cs) freezes after controller movement and companion pose resolution. Rest stores the actual clamped recovery, 0 on ordinary clears. The short clocks are 2.5 s and 6 s. Reentry can replay at most this interval from the same resources. Rest purchases, casts, movement and legitimate passive ticking become durable at the next opening. Time spent closed has no simulation value.

### Ordering and local failure

1. The session stops accepting commands when a boundary is due. The ticker clears pending skill input and holds simulation. The recorder assigns the next revision from the accepted stamp. Capture, restoration preflight and serialization occur at boundaries.
2. [ArenaSaveWriter](../../Assets/_Project/Game/Adapters/ArenaSaveWriter.cs) registers a single ordered operation before notifying listeners. The live file replacement runs on a worker via the asynchronous store. Guarded [local storage](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) checks lineage, binding, settled sequence and the complete predecessor under the Arena lease. It validates the staged bytes, flushes, replaces and verifies the primary. A Windows replacement denial with both names still present has up to six bounded backoffs (63 ms of requested sleep). Repeated frames never initiate retries.
3. On ambiguous completion the writer rereads and accepts only matching state. A failed operation retains its intent. A valid exact staged retry can finish under the same guard. The acknowledged mirror advances after replacement. ProfileStore serializes pending edits and guarded payment against that slot. The live recorder accepts the matching result after required profile work. Disposal detaches the scene listener while Boot retains the operation.
4. SaveFeedback uses the localized Retry notice. Critical failure holds input, clocks, new transitions and Quit. Retry reconciles the pending operation. The writer exposes failure on the ordered task. No per-frame polling loop requests writes.
5. [RunPause](../../Assets/_Project/Game/Composition/RunPause.cs) keeps one modal owner plus independent storage and background holds. Releasing a modal cannot release either hold. [RunScope](../../Assets/_Project/Game/Composition/RunScope.cs) requests an ordered flush on suspension, focus loss and Quit. Focus loss alone leaves simulation policy unchanged. Foreground skips the first Arena frame. Repeated callbacks join outstanding work. Neither reliable shutdown nor a fixed background execution budget is assumed.

## Compatibility and isolation

[Fourteen hand-authored synthetic JSON inputs](Arena-AR19-20/golden/) are separate from current DTO round trips. Profile v1 starts with haptics, v2 adds the hint, v3 currency, v4 ownership, discovery and locale, v5 progression and selection, v6 a fixed synthetic lineage and settled bonus receipt. Run v1 has identity, five RNG positions, vitals and time. v2 adds progression, v3 manual slots, v4 economy and lists. Later minimal versions share optional-field defaults. These files represent supported shapes, with no claim that they were recovered from shipped players. Earlier reader fixtures separately exercise non-default fields, renamed or missing content and damaged shapes.

`IndependentWireShapesReachBootAndSurviveRepeatedReads` runs the 6 × 8 product twice through local storage, validation and Boot. Each Campaign file remains byte-identical. Profile conversion stabilizes after the first validated commit and retains lineage on reread. Only validated Jungle progression beyond stage 5 or approved equivalent proof can supply legacy access. Arriving at 5, a fabricated invalid stage, Shards, hero ownership, Sunscar and Arena kills provide no independent proof. Indistinguishable historical Test Start progress remains a limitation. Current profiles retain their own access flag.

Arena schema and rules stay at 1. Pristine v1 openings can use their initial state. Later records require the real carry and clocks. A rest also requires actual recovery and the correct duration. Historical insufficient data is preserved and launch refused. Synthetic score-only fixtures can still exercise settlement without becoming a launch path. Unsupported rules, wrong slots, unknown content, corrupt and oversized payloads, conflicting equal revisions and missing-primary backups fail closed. Only a valid initial preparation can be recovered from an orphan Arena temporary. Conflicting newer terminal or journal evidence blocks an older primary. A failed read does not authorize removal.

An independent healthy slot remains available subject to shared profile validity. Campaign retains stage-based RunSnapshot v8, progression and Continue. No Arena flags, carry, payment or journal enter Campaign or hidden Descent. No public Arena button or Resume route was enabled.


## Persisted journeys

[Transitions and raw file fingerprints](Arena-AR19-20/transitions.csv) record 31 acknowledged slot sets. All ten write cases ran in Editor PID 32368 (job `write4`). A separate Editor, PID 16276 (job `read2`), recreated Boot and Run and passed all ten reader cases. Each snapshot consists of a local profile, a Campaign control and an Arena file. The harness keeps independent copies outside Assets. `CheckFiles` compares all three live byte arrays, the decoded Arena mirror and wallet before the first live input. The SHA-256 column for the inactive file therefore applies to both sides of each equality. Different attempts have different timestamps and hashes. The saves themselves are excluded.

The key suffixes 1, 4, 5 and 6 are continuous openings for each hero. Seven additional level-30 wave-5 openings cover Marksman, Skirmisher, Echo Archer, Packleader, Axe Master, Soul Bond and Bladedancer. Double hyphens identify the accepted rests after 3 and 5. Suffixes 13 and 15 are the newly admitted openings after replay of those two rests. These latter runs intentionally omit the original purchases and movement during the interval. Their distinct builds are legitimate. The identical-input control is `RepeatedRestReconstructionMatchesContinuousAdmission`. With minimum signed seed, zero and maximum signed seed it compares all five successive rests ten times for each hero, 150 restored admissions, including first preview, zero duplicated clear events and exact successor equality.

[Hero observations](Arena-AR19-20/heroes.csv) include position, vitals, progression, manual assignments, ranks, observed skill and ordered carry fields. The wall-clock and render state are outside this comparison. [Stream positions](Arena-AR19-20/streams.csv) list unsigned 64-bit cursors as decimal text. Treat them as text when importing. The table computes the next PCG float directly from each saved cursor. Rows marked cloned were cross-checked against the five runtime clone draws to 1e-7. The earlier opening controls compare all cursors, a Spawn integer and a Misc float. Derived-only rows do not imply five additional runtime observations. The probes never advance the live streams.

| Seed 17, sequence 1 | Reached / cleared | Due | Restored or observed behavior |
| --- | --- | --- | --- |
| r2, pristine | 1 / 0 | 0 | Initial build, no live target, warning or projectile |
| r7, ordinary rest | 3 / 3 | 15 | 2.5 s, level 8 with 7 points, no refill, next wave 4 preview |
| r8, opening | 4 / 3 | 15 | Discard partial regular kills, movement and mid-wave point spend on interruption |
| r10, Croaker | 5 / 4 | 20 | One real Croaker at 864 HP after at least 1.4 s warning, with 1 ms assertion allowance. Ordinary warnings use 1 s with the same allowance |
| r11, post-boss rest | 5 / 5 | 50 | One credit, 6 s, level 13 and 0.682342529296875 XP. Replay from the accepted HP |
| r12, next admission | 6 / 5 | 50 | No wave 6 clear. Interrupt after arrival, damage and movement, then reopen before another warning |
| r13, confirmed Finish | 6 / 5 | 50 | Lost post-verification acknowledgement reconciles from disk. Wallet 500 → 550. Duplicate commands and reconciliation leave it at 550 |

Ranger recovered 18.36 to 98.76 of 122.4 HP, Beastmaster and Dervish each recovered 20.4 to 114.4 of 136. These are living clears with room for the full heal. Banked points at r11 were 11, 9 and 11 respectively. Preview did not grant reached, a best, XP or a payment. A simultaneous lethal Croaker exchange instead retains one credit, 5 reached, 4 cleared and 45 due, with no boss heal or clear XP.

The [opening driver](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.cs) uses real composition, controller, warning, body, save, payment and restore paths. It shortens encounters by applying damage, wounds the player, uses gamepad input and sometimes positions the attacker or supplies a mark. [Specialization controls](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Paths.cs) use directed legal purchases, XP and resource setup. They compare two reopens with the continuous owner and exercise movement, attack and a manual skill. The tests cover Volley and images, two-charge recharge, axes, a wounded pack and a fallen companion with 0.7 rescue progress, mount and transformation, orbit and Trance expiry. An action during the discarded interval cannot become a fresh charge, free revival or extra modifier in the accepted build.

[Rest recovery](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Recovery.cs) first reopens each rest with the modal held. It checks full remaining time and cloned hero state, nests background holds, freezes the late countdown in the tree, leaves without a shutdown save, then reopens and admits the next wave. The Ranger r7 → r8 test holds the actual primary open, checks a false ordered result, unchanged primary bytes, no materialization and no progress or Finish across suspension. Releasing the handle and pressing the actual localized Retry control acknowledges that opening and dismisses the notice.

For each of Jungle (19001) and Sunscar (19002), a disposable stage-25 Test Start with Beastmaster buys Axe Master ranks and sets Hurl manual, then shortens the encounter to obtain a genuine stage-26 checkpoint. The driver changes selection and haptics, quits, reloads Ranger Marksman at r10 and clicks Campaign Continue. Stage, seed, path, ranks and manual choice survive. Byte comparisons guard the inactive Arena throughout, including after Continue. The original Arena profile and Campaign controls are isolated per test. This supplies a real Continue interaction while keeping the public Arena route closed.

The [16 integration settlements](Arena-AR19-20/journeys.csv) use the existing G1 driver. The win and loss routes resolve combat with scripted input and fixed simulation steps. All three heroes finished at 6/5 for 550 and lost at 5/4 for 520 in separate attempts. The early routes start from the previous 550. The controlled edge and review-key fixtures shorten encounters. The table derives the prior balance by subtracting the due amount from the observed wallet. The fixture independently asserts the balance, receipt and inactive Campaign. The unpaid Quit route has no payment row.

## Credit and settlement

The shared [score](../../Assets/_Project/Core/Run/ArenaScore.cs) counts unique appointed ordinals in this playthrough. Live resolution checks the assigned body, role, owner and summon status. Duplicate notifications, despawns, stale waves and unappointed bodies cannot supply the second kill. The durable count is the greater of the opening credit and this pass's appointed kill count. A journal keeps opening time, ordinary kills, damage, plan and build. Only the credit and amount advance. Two resolved in one drain can flow directly into clear or terminal. The lethal branch does not run the clear.

[Paired files](Arena-AR19-20/pairs.csv) cover controlled wave-20 data with two appointments. `AppointedTestAgentsRestartTogether` spawns two actual test agents, kills A or B first, drains real deaths, rejects duplicate ordinals and respawns both, including both-in-one-step cases. `OfflineOrdinalAndReceipt` uses controlled ordinal inputs to the same score and actual local persistence in separate EditMode processes (`core4` write and `core5` read). These later-wave fixtures exercise economics only. Double Boss gameplay, AI and presentation remain with AR28–29.

- Each order reached r41 with one current credit, 20 reached, 19 cleared, 23 ordinary opening kills, 190 damage and 261 due. One write failed halfway and retried. The other lost completion after verification. Both restart with the same files and wallet 500.
- Ten reopens per order alternate first kills. One credit stays one. Taking both in the same pass and dying yields 301 due and wallet 801. A living clear is 310 due. Delayed journal tests join the same suspended flush ten times, block concurrent retry and verify that advancing time alone cannot complete a pair. This encounter has no independent timeout rule. Timed resource and countdown expiry are exercised separately.
- A one-credit death or Finish at r42 pays 261 once, wallet 761. Unpaid and already paid cases each reopen ten times per order. The terminal stays unplayable. Rate tiers, capped 505 base through 30, verified optional bonus, overflow and newer-attempt rejection use controlled score and storage tests. There is no ad or purchase integration.

## Interruptions and disk evidence

[Interruption map](Arena-AR19-20/windows.csv) separates 19 logical windows from the [50 actual filesystem fault cases](Arena-AR19-20/faults.csv). These are independent cases, each on sequence 1 with wallet 500 and a Campaign control. Eight operations × six fault locations plus two retirement edges give 31 explicit retries and 19 reconciled successes. All end on a fresh Boot with wallet 510, the single 5 base and 5 verified bonus, receipt retained and terminal retired. Revision 0 denotes absence. A dash in a hash column denotes a missing file. File samples are taken at the fault, except for partial and flushed writes which are sampled after the stream closes and the failure handler runs. An intact initial preparation may already have been recovered in the latter sample.

Permission denial and disk full are isolated exceptions. The partial case writes half the real bytes before throwing. Other cases include real Windows sharing denial, missing parent creation, a locked stale temporary, cleanup, exact retry, competing revisions, an inaccessible primary, readback loss, stale retirement, task cancellation, boot disposal and simultaneous profile updates. [Eight interrupted operations](Arena-AR19-20/reboot.csv) separately abandon the prior owner before retry and compare both files across another Boot. A failed payment reconciles to 505 from the terminal. Failed bonus or retirement does not repeat the base.

[Two disposable process exits](Arena-AR19-20/abrupt.csv) exercised the OS boundary independently. A private PowerShell child in a new temporary directory verified its own PID against a parent-issued unique gate. It wrote the production fixture bytes, called FileStream.Flush(true), closed the stream, called File.Replace, then killed only itself without returning an acknowledgement. Both exited −1. The first replaced the credited Arena file with an unpaid terminal. The second replaced the bound profile with the corresponding paid receipt. Their SHA-256 values match the original production outputs. This isolates process loss at the filesystem edge. Both Unity PlayMode processes exited normally. No Editor was killed. A preliminary harness attempt passed an empty backup path from PowerShell and stopped before replacement. The successful children used a typed null backup in a separate directory.


## Editor review

Original 1280 × 720 landscape camera captures are linked below. The existing greybox HUD uses its stage placeholder. Use the transition rows for the logical Arena wave and the tests for amounts and timing. The G1 development readout observes the confirmed wallet. Controlled pair ordinals and the hidden terminal state have no public panel.

| Review | Frames | What to compare |
| --- | --- | --- |
| Ordinary rest and return | [Rest after 3](Arena-AR19-20/ranger-3-rest-replay.jpg) · [Combat after restore](Arena-AR19-20/ranger-4-action.jpg) | Clear field, then first attack and spent movement |
| Storage hold | [Locked file](Arena-AR19-20/ranger-4-local-error.jpg) · [After Retry](Arena-AR19-20/ranger-4-retried.jpg) | Readable notice, cyan button, no hostile body before acknowledgement |
| Wave 5 | [Warning](Arena-AR19-20/ranger-5-warning.jpg) · [Croaker](Arena-AR19-20/ranger-5-boss.jpg) | Marker before the single boss appears |
| Preview after 5 | [Living clear](Arena-AR19-20/ranger-5-recovery.jpg) · [Reopened rest](Arena-AR19-20/ranger-5-rest-replay.jpg) | Same rounded 99/122 HP, level 13, 11 points, no second level-up |
| Wave 6 | [Reopened](Arena-AR19-20/ranger-6-restored.jpg) · [Tree paused](Arena-AR19-20/ranger-6-tree.jpg) | Movement still recharging, Marksman with 10 points after one spend |
| Developed heroes | [Packleader](Arena-AR19-20/packleader-restored.jpg) · [Bladedancer](Arena-AR19-20/bladedancer-restored.jpg) | Companion views, shield, skills, orbit and visible timers |
| G1 settlement readout | [Finish](Arena-AR19-20/ranger-rest-paid.jpg) · [Lethal exchange](Arena-AR19-20/ranger-trade-paid.jpg) · [Wave 6 defeat](Arena-AR19-20/ranger-sixDeath-paid.jpg) | Seed 9. Wallet 550, 545 and 550 on three independent disposable attempts |
| Campaign Continue | [Jungle](Arena-AR19-20/mode.jungle-continue.jpg) · [Sunscar](Arena-AR19-20/mode.sunscar-continue.jpg) | Stage 26, level 30 and matching Axe Master controls |

### Reproduction

Use an unlocked checkout and the pinned Editor. Before any run inventory and back up the primary, temporary and both backup names of each slot. Verify the backup independently, park real data outside persistentDataPath, use disposable sentinels and confirm [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) owns the correct PID and bytes. Never replace an unrelated shelter. Check each process exit, new XML start, expected case count, restored sentinels and released lock before continuing. Use temporary output directories outside the project. These commands illustrate the separate-process route from the repository root in PowerShell.

```powershell
$review = Join-Path $env:TEMP ([guid]::NewGuid().ToString('N'))
$env:AR17_DIR = Join-Path $review 'fixtures'
$env:SOULVAIL_CAPTURE = Join-Path $review 'captures'
New-Item -ItemType Directory -Path $env:AR17_DIR, $env:SOULVAIL_CAPTURE
$env:SOULVAIL_AR17_PASS = 'write'
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaSettlementTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaOpeningTests
$env:SOULVAIL_AR17_PASS = 'read'
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaSettlementTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaOpeningTests
Remove-Item Env:SOULVAIL_AR17_PASS, Env:AR17_DIR, Env:SOULVAIL_CAPTURE
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode 20758
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode Soulvail
```

Read `Logs/UnityChecks/<job>/results.xml` and the matching Editor log. Inspect the rest, locked-file, retried and Continue captures before removing disposable data. Verify all returned sentinels before restoring the original inventory. Preserve the independent backup. These steps reproduce normal separate-process loading and the injected windows. The optional child-exit experiment is described above and does not run inside Unity.

## Cost and limits

The focused `core5` run measured 40 successive local replacements and reads in the desktop Editor. Milliseconds below use observed sorted samples 20, 38 and 40. The write includes validation, encoding, staging, replacement and primary verification. Components have independent percentiles.

| Operation | p50 ms | p95 ms | Maximum ms |
| --- | ---: | ---: | ---: |
| Whole local save | 9.914 | 16.743 | 24.425 |
| Temporary create through flush | 3.034 | 3.477 | 8.285 |
| Replace | 0.906 | 7.478 | 16.047 |
| After replace through return | 0.146 | 0.235 | 0.310 |
| Fresh read | 0.489 | 0.655 | 0.680 |

Over 20 warm samples the next opening capture averaged 18.47 µs and the basic restore fixture 303.60 µs. Developed encode, decode and reconstruction averaged 97.61, 811.60 and 457.78 µs. These fixture timings include test setup where applicable. Disk latency varies with flush, Windows contention and validation. No separate microbenchmark isolates cold initialization, migration, rest reconstruction, journal construction, queue delay, Retry or visual latency. Test durations include those operations. There is no Android frame-time inference.

Measured Arena bytes range from 1,660–1,666 pristine to 6,747 for the developed Packleader. Ordinary rests span 2,896–4,022 and boss rests 3,398–4,667. The larger payload retains hero timers, registration and companion facts. The controlled credited opening is 1,309 bytes, terminal 431–432 and its bound and paid profiles 717 and 758. JSON reads are bounded. The writer holds one immutable intent and does not copy, serialize or issue disk requests each simulation frame. Warm allocation assertions exercise restored warnings, rest steps, repeated combat and hero mechanics. Repeated reopens check disposed event owners, body counts, companions and effects. These checks do not constitute a native heap audit.

Local durability ends at what the filesystem retained. A never-written transition can be lost. Torn or contradictory evidence can require explicit recovery outside this task, particularly an uncommitted terminal stage after process loss. Consistent rollback of all files, malicious editing, physical power failure and Android lifecycle or device performance remain outside this proof. No cross-device bitwise physics or animation guarantee is implied.


## Verification record

[Submission ledger](Arena-AR19-20/tests.csv) includes unsuccessful development runs, submission and XML start times in UTC, result counts, complete failing names and XML hashes. [Fixture counts](Arena-AR19-20/scope.csv) identify the focused selection and affected parts of the full suite. Totals below count each test once per job. The same opening test names participate in writing and reading.

- `core1` exposed nine launch cases with a synthetic later opening lacking continuity. They now use a valid prepared opening. Explicit rejection cases preserve the legacy incompatibility contract. `core2` exposed the same issue in a domain reload fixture, now using a real captured Marksman rest. Another case hit a transient Windows replacement denial before its intended payment fault. The bounded Windows backoff was widened.
- `write1` observed the countdown one tick after the acknowledged boundary in three cases. Taking a test modal at the rest event made it possible to compare the original clock exactly without changing gameplay duration. `write2` selected zero cases with a short method filter. It provides no passing evidence. `write3` and `read1` used the fully qualified method prefix and each passed three cases.
- `core3` found three terminal retry failures when the fault decorator could not validate the exact staged candidate. The decorator now forwards the same guarded store operation. The generic fallback refuses ambiguous reads. `core4` passed 675/675 and `core5` passed 976/976. The latter covers all 19 selected fixtures, including allocation checks and all 48 independent migration pairs.
- `write4`, `read2` and `read3` passed 10/10 each. PID 32116 repeated the complete reader after the later storage and disposal guards. The integration job passed 146 of 149 with zero failures and inconclusive cases. The three skipped `ArenaJourneyTests.Review` cases are interactive owner sessions for Ranger, Beastmaster and Dervish. This gives 156 distinct automated PlayMode passes. No owner approval is inferred from automation.
- The full project runs exercise shared save, boot, localization and runtime callers outside the Arena fixtures. The initial full run found three new localization failures in the pseudo-language row for `ui.save.arena`. Its length, generator match and font coverage were incorrect. The row now uses the generator's exact padded output and escaped characters. The English message did not change.


The intermediate job named `final` added the simultaneous corrupt Campaign and unsupported Arena case, plus two alternations of Ranger Marksman at a captured rest and Ranger Skirmisher in a controlled Campaign checkpoint. The first version of the latter test incorrectly assigned passive Running Shot to a manual slot. It now uses the level-11 active Ricochet Shot. Both cases pass in `verified`. The simultaneous-fault test refuses both launches and issues no write. The same-hero test uses different seeds, vitals, times, manual assignments and builds and compares both inactive files byte-for-byte. The existing campaign has no independent Arena equipment system. Loadout, purchased and equipped IDs use their respective supported formats.

The definitive `verified` run used the separate-process pair inputs including both abrupt exits. Both `OfflineOrdinalAndReceipt` cases passed, including repeated reconciliation and retirement. Full EditMode exited with code 2, **9,680 total, 9,571 passed, 17 failed, 1 inconclusive, 91 skipped**. [Exact names and messages](Arena-AR19-20/nonpassing.csv) and [seven historical XML comparisons](Arena-AR19-20/baselines.csv) show zero differences in all 109 nonpassing rows by full name, result, label and failure message against AR01, AR12, AR13, AR14, AR15–16, AR17 and AR18. Failures are the existing HUD art count, HeroGrid, palette and bar sizing cases. The inconclusive test depends on the Editor animation clock. Compared with AR18 the suite has 127 more passing cases. A single old pre-carry test name became two parameterized cases for rest and opening. No known new failure remains.

## Save integrity and scope

The initial live inventory consisted of one 1,242-byte profile. The other eleven tracked primary, temporary and backup paths were absent. Free space was about 52.83 GiB. The profile was independently copied, hash-verified and parked before testing. Only disposable sentinels occupied these paths. In the write, read, integration and repeated read sessions the shelter owner PID matched Unity and all twelve sheltered hashes matched. After Unity exited there was no project lock or shelter. All twelve returned sentinels matched their controls before removal. The original profile was restored and matched the independent copy by SHA-256 and length. All eleven originally absent paths remained absent. The independent backup remains outside the checkout. The evidence contains synthetic fixture fingerprints only.

All 111 disposable checkpoint files were compared against the ledgers before removal. The two child outputs also matched their expected hashes. No disposable JSON remains in the temporary verification tree. Only selected review frames are included here. Project settings, packages, camera, balance, focus switches and public navigation are unchanged.

**16 of 30 complete, 14 remaining.** Phase 4 is complete. G1 is owner-approved. No G2 decision was made. Phase 5 begins with AR21–22, mixed rosters and Elites, subject to separate authorization. No additional wave, production pair, public Resume, monetization service or device performance work is included.
