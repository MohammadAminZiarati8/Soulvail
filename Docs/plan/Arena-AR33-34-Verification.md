# AR33–34 · Arena results, optional bonus and Retry

28 December 2026 · main at `b48f5959` plus this change · [Phase 7](Arena-Implementation.md#phase-7--environment-and-minimal-ui) · Windows Editor 6000.3.23f1

## What the player sees

The result fits on one landscape screen. A slate defeat ribbon or a voluntary Finish ribbon names the hero who actually played. The wave and **Soul Shards paid** lead the two columns. The comparison below the wave uses the hero’s previous settled record. The combat ledger and the currency breakdown remain visible with Home, the bonus state and Retry. Home uses the grey face, Retry the green face and an eligible test offer the blue face. No revive, Continue, interstitial or automatic double.

| Surface | Before | After |
|---|---|---|
| Arena defeat | [W1](Arena-AR33-34/before-death.jpg) | [W1](Arena-AR33-34/ranger-cycle1.jpg) · [W6 after five clears](Arena-AR33-34/wave-six.jpg) |
| Voluntary Finish | [Confirmation](Arena-AR33-34/before-confirm.jpg) · [W5 result](Arena-AR33-34/before-finish.jpg) | [Boss confirmation](Arena-AR33-34/boss-confirm.jpg) · [W5 with disabled provider](Arena-AR33-34/boss-paid.jpg) |
| Paid result in Places | [Close only](Arena-AR33-34/before-recovery.jpg) | [View results](Arena-AR33-34/recovered.jpg) · [restored defeat](Arena-AR33-34/recovered-defeat.jpg) · [claimed payment](Arena-AR33-34/claimed-again.jpg) |
| Campaign | [Defeat](Arena-AR33-34/before-loss.jpg) · [Sunscar victory](Arena-AR33-34/before-win.jpg) | [Defeat](Arena-AR33-34/campaign-loss.jpg) · [Jungle victory](Arena-AR33-34/campaign-win.jpg) with paid Arena pending |

[Baseline contact sheet](Arena-AR33-34/baseline.jpg) · [Results and gameplay](Arena-AR33-34/results.jpg) · [Isolated provider states](Arena-AR33-34/providers.jpg) · [Layout extremes](Arena-AR33-34/layout.jpg)

### Field definitions and authority

- [RunEndPresenter](../../Assets/_Project/Game/Presentation/RunEndPresenter.cs) still handles Campaign awards. Its [Arena binding](../../Assets/_Project/Game/Presentation/RunEndPresenter.Arena.cs) checks the launching attempt, waits for the terminal and acknowledged receipt, and respects the existing death pose gate. [MenuPresenter](../../Assets/_Project/Game/Presentation/MenuPresenter.cs) reserves the menu and instantiates the same [prefab](../../Assets/_Project/Prefabs/UI/RunEnd.prefab) on demand from Places. Recovery needs no Run scene or simulation.
- [Layout](../../Assets/_Project/Game/Presentation/RunEndPresenter.Layout.cs) reads the frozen [ArenaTotals](../../Assets/_Project/Core/Save/ArenaSnapshot.cs). Reached counts combat admissions. Cleared counts completed objectives. Rest previews are excluded. Survival uses recorded simulation seconds including rests, displayed as whole hours, minutes and seconds. Pauses, confirmations, storage holds and result viewing do not advance it. The separate kill and boss-credit rows come straight from the journal. Adding them together would double count kills. A replay can retain a boss credit while rolling the kill counter back to the opening. Damage uses effective damage, shown to two decimal places at most, with scientific notation for very large magnitudes.
- The previous best is the terminal’s PreviousBest, captured before settlement. [First](Arena-AR33-34/dervish-cycle1.jpg), [tie](Arena-AR33-34/dervish-cycle2.jpg), [improvement](Arena-AR33-34/dervish-cycle3.jpg) and [below best](Arena-AR33-34/dervish-cycle4.jpg) all used the same Dervish profile. Only an improvement shows a positive difference. The menu shows personal and overall records independently.
- Wave and boss amounts are ClearShards and BossShards. BaseDue is their existing sum. The two displayed maximum unit rates come from [ArenaRewards](../../Assets/_Project/Core/Run/ArenaRewards.cs). They limit individual credits. The optional amount is the entire paid base. [ArenaReceipt](../../Assets/_Project/Core/Save/ArenaProgress.cs) exposes computed bonus and total properties with a wide sum. These add no serialized fields. A spend between payments can make a cumulative total wider than the wallet.
- The amount paid comes exclusively from the acknowledged profile receipt for this lineage, sequence and attempt. The terminal must pass the existing content and settlement checks. The screen never infers payment from the current wallet. [ArenaSaveWriter](../../Assets/_Project/Game/Adapters/ArenaSaveWriter.cs) still guards the exact disk predecessor and routes all economic changes through ProfileStore and [ArenaSettlement](../../Assets/_Project/Core/Save/ArenaSettlement.cs). A base write failure keeps the terminal out of play and hides results until recovery. The save feedback and its storage Retry stay above the game.

## Optional reward boundary

[BootInstaller](../../Assets/_Project/Game/Composition/BootInstaller.cs) registers only [DisabledArenaBonus](../../Assets/_Project/Game/Adapters/DisabledArenaBonus.cs). It offers nothing and refuses a direct request. No ad SDK, store, network probe, entitlement service or free production success path was added. **All available, Supporter, pending and doubled examples below use isolated test sources.** Live advertising and actual Supporter verification remain separate launch dependencies.

[IArenaBonusSource](../../Assets/_Project/Game/Adapters/IArenaBonusSource.cs) distinguishes an unavailable source, a reward offer and confirmed Supporter access. An offer alone cannot pay. The source must complete the request with a verified decision carrying the exact terminal stamp, including revision. Both paths use the same guarded reducer. The UI also checks positive base, receipt, available wallet capacity and one request at a time. The production offline and zero states leave both exits available.

- [Offer](Arena-AR33-34/offer.jpg) → [waiting](Arena-AR33-34/waiting.jpg) → [cancelled](Arena-AR33-34/cancelled.jpg), [skipped](Arena-AR33-34/skipped.jpg), [failed](Arena-AR33-34/failed.jpg) or [verified](Arena-AR33-34/verified.jpg). [Wrong lineage](Arena-AR33-34/wrong-profile.jpg), [ID](Arena-AR33-34/wrong-id.jpg) and [revision](Arena-AR33-34/wrong-revision.jpg), a repeated tap, second completion and post-claim click all left the wallet unchanged. The test only reached 100 after the matching response. [Places after restart](Arena-AR33-34/view-100.jpg) used the doubled amount. [Menu wallet](Arena-AR33-34/wallet100.jpg) remained 100 after the [free next attempt](Arena-AR33-34/after-bonus.jpg).
- [Confirmed test Supporter](Arena-AR33-34/supporter.jpg) → [blocked profile replacement](Arena-AR33-34/bonus-error.jpg) → [acknowledged bonus](Arena-AR33-34/supporter-paid.jpg). A Windows read handle denied replacement. Both disk and UI stayed at 5. Storage Retry finished the pending write and exposed 10 once. The request did not need to be repeated. The base-only and claimed states were compared against real disposable profile files.
- Home and Retry invalidate a pending request before retirement. Cancellation also releases the scene’s wait if an external source never replies. A late reply after Home, after [Retry](Arena-AR33-34/pending-retry.jpg) or after Boot replacement cannot touch the new attempt. Once the verified local write begins, the save boundary owns completion. [Cancellation followed by Retry](Arena-AR33-34/cancel-retry.jpg) kept the base.

## Retry and recovery

1. Both actions share one exit latch. Home retires only the exact terminal through the existing guarded deletion. It leaves the receipt, settled sequence, records, hero selection and Campaign checkpoint intact.
2. Retry uses the finished hero and a fresh GUID and seed. It rechecks access, hero support and ownership, and uses the existing Prepare → profile binding → opening operation. A seed collision with the last attempt is explicitly avoided. Only the matching new opening goes to PendingRun.Resume, normal validation, SceneLoader.Run and ArenaPool.
3. [Failed deletion](Arena-AR33-34/retire-failed.jpg) retained the original paid result. A failed first create left an empty slot and no active profile binding. A fault at the second Arena replacement left a prepared file and matching binding. Storage Retry completed that opening. A [rejected Run scene request](Arena-AR33-34/launch-failed.jpg) released its own reservation. Repeating Retry can use the accepted opening. After restarting, [ordinary Resume](Arena-AR33-34/prepared-retry.jpg) opened [that same attempt](Arena-AR33-34/retry-recovered.jpg). A failed Menu load allowed Home again without repeating retirement.
4. An interruption after deletion but before preparation leaves the paid profile with a free fresh start. After preparation, Boot reconciles prepared or bound state. An accepted opening survives an interrupted load. An unpaid terminal can only settle, and a paid terminal can only display its receipt. A missing, conflicting, stale, unsupported or [corrupt slot](Arena-AR33-34/recovery.jpg) never authorizes speculative payment.

[AR07–08](Arena-AR07-08-Verification.md) and [AR19–20](Arena-AR19-20-Verification.md) remain the persistence contract. The selected [settlement tests](../../Assets/_Project/Tests/Game/Adapters/ArenaSettlementTests.cs) interrupt preparation, binding, opening, rest, journal, terminal, base, bonus and deletion, including lost acknowledgements and delayed profile work. They compare disk identity, receipts and balances, cover capacity, replay and replacement, and retain independent Campaign bytes. An interruption before a durable bonus leaves only the base unless recovery finds the committed profile. There is no independent ledger of external completions.

## Public journeys and wallet traces

[Menu tests](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.cs) and [result tests](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.Results.cs) load Boot, Menu and Run. They send pointer clicks to live controls, wait for a rendered frame before testing newly activated graphics and inspect the first EventSystem hit. Direct extra onClick invocations deliberately bypass the interactable flag to test the latch. Ordinary entry and Retry never inject a PendingRun. Scene and storage faults use isolated doubles or an Editor-only interruption of the real local write.

| Journey | Route and observation |
|---|---|
| A, B, K | [Start](Arena-AR33-34/ranger-start.jpg), warnings, controlled lethal hit, result, Home, fresh public start, Pause, Finish, confirm, result, Retry. The same route covered [Beastmaster](Arena-AR33-34/beastmaster-start.jpg) and [Dervish](Arena-AR33-34/dervish-start.jpg). All three used the disabled source and returned to [Home](Arena-AR33-34/after-finish.jpg). No network service was required. |
| C, D | Dervish’s first W1 then W1 again showed a tie. Reaching W2 with one clear improved the hero by one. [Places](Arena-AR33-34/new-record.jpg) showed 2 while the existing overall record remained 23. |
| E | Fresh Beastmaster, accelerated W1–5, shortcut and confirmation. Paid 50, then [fresh W1](Arena-AR33-34/boss-retry.jpg) after recovering a verified payment. Separate death at W6 kept five clears and the same base. |
| F, G | Public Resume of a protected seed-4 W20 [pair](Arena-AR33-34/two-bosses.jpg). One kill, journal, Save & Home, public Resume, Finish. Separately restored the same pre-fight fixture and killed both, then used the [rest shortcut](Arena-AR33-34/shortcut-20.jpg). |
| H, I, J | Verified reward, cancellation and repeated response checks used the isolated source. Interrupted storage used both controlled file failures and the existing before/after replacement tests. |
| L | Beastmaster Campaign Play and Quit, Dervish Arena, Finish and bonus, restart, Campaign Continue while the paid result waited, Quit, change selection, [recover](Arena-AR33-34/recovered-record.jpg), [Retry as Dervish](Arena-AR33-34/different-selection.jpg), Save & Home and [Continue as Beastmaster](Arena-AR33-34/continued.jpg). Compared bytes while inactive and hero, seed and destination after re-entry. Separate Campaign defeat and Test Start victory preserved a paid terminal byte for byte. |
| M, N | Recovered both causes via Places. Retried from a paid result and delivered late replies after navigation. A rejected scene load left exactly one fresh resumable identity. |

The following amounts were checked against disposable disk files. Each row is an independent example. For the two W20 rows the overall record and personal record are separate. The two W20 branches deliberately start from identical copies of the protected opening with a 500 balance.

| Result | Reached / cleared | Waves + bosses | Base | Extra | Paid | Wallet |
|---|---:|---:|---:|---:|---:|---:|
| [Zero Finish](Arena-AR33-34/ranger-cycle2.jpg) | 1 / 0 | 0 + 0 | 0 | 0 | 0 | 0 → 0 |
| [Ordinary defeat](Arena-AR33-34/ranger-cycle3.jpg) | 2 / 1 | 5 + 0 | 5 | 0 | 5 | 0 → 5 |
| [Supporter test](Arena-AR33-34/supporter-paid.jpg) | 2 / 1 | 5 + 0 | 5 | 5 | 10 | 0 → 5 → 10 |
| [Defeat after solo](Arena-AR33-34/wave-six.jpg) | 6 / 5 | 25 + 25 | 50 | 0 | 50 | 0 → 50 |
| [Solo test bonus](Arena-AR33-34/verified.jpg) | 5 / 5 | 25 + 25 | 50 | 50 | 100 | 0 → 50 → 100 |
| [One of two](Arena-AR33-34/one.jpg) · [test bonus](Arena-AR33-34/522.jpg) | 20 / 19 | 131 + 130 | 261 | 261 | 522 | 500 → 761 → 1022 |
| [Both](Arena-AR33-34/both.jpg) · [test bonus](Arena-AR33-34/620.jpg) | 20 / 20 | 140 + 170 | 310 | 310 | 620 | 500 → 810 → 1120 |
| [Large fixture](Arena-AR33-34/large.jpg) · [test bonus](Arena-AR33-34/pseudo-large-paid-right.jpg) | 50000001 / 50000000 | 499999940 + 499999925 | 999999865 | 999999865 | 1999999730 | 0 → 999999865 → 1999999730 |

The W20 partial branch read 187 kills, four credited bosses, 215.9 seconds and 11284.18 effective damage. The completed branch read 189 kills, five bosses, 217.38 seconds and 12588.98 damage. The first kill retained its independent boss credit across replay. The storage and rate tests also check zero rewards, partial waves, saturation of the two rates and refusal of a payment too large for the wallet.

### Scope of play evidence

The simulation, attack timings, waves, rest transitions, HUD, scene changes, persistence and button wiring are real. Input is automated. Profile fixtures establish ownership, access and prior records. Later waves use accelerated frames, controlled enemy damage and healing. Defeats use controlled lethal damage. The pair diagnostic reused the sheltered AR28–29 opening. The large fixture supplied a validated terminal directly to the disk reader. These are engineering checks, with no claim about unaided difficulty, production monetization, physical mobile input or frame budgets.

### Layout and input

- Both tables have 803 unique keys including 38 new pairs. All keys and placeholder lists match. Count labels stay independent of singular/plural inflection. Lilita One, existing stone, ribbon, tower, Shard and button artwork and SafeAreaFitter remain in use. The primary buttons occupy 15% of the safe height, 51 dp at a 340 dp safe height.
- Compared Unity captures at 1280 × 720, simulated 960 × 720 with 5% left inset and 1600 × 720 with 5% right inset. Both simulations inset the vertical edges 2.5%. Reviewed [English narrow](Arena-AR33-34/pseudo-large-left.jpg), [wide](Arena-AR33-34/pseudo-large-right.jpg), [expanded narrow](Arena-AR33-34/pseudo-expanded-left.jpg) and [expanded wide](Arena-AR33-34/pseudo-expanded-paid-right.jpg) with the long Beastmaster label, 19-digit kills, 13-digit damage, 3429:21:18 and a 10-digit prior best. The capture helper prefixes both landscape simulations with “pseudo”. The “expanded” files use Pseudo text. Additional layout captures show [wide Pseudo before payment](Arena-AR33-34/pseudo-expanded-right.jpg) and both narrow paid variants in [English](Arena-AR33-34/pseudo-large-paid-left.jpg) and [Pseudo](Arena-AR33-34/pseudo-expanded-paid-left.jpg). All large-value bonus controls use the isolated source. Captures render Camera.main and the selected production canvas, so the high-priority storage overlay is shown separately.
- Pause, Skills, tree close, focus loss, application pause, held stick release, active warnings, last-frame boss confirmation, terminal Escape, blocked re-pause, rapid conflicting clicks and first-hit raycasts were exercised. RunTicker exits when the session stops and clears input at the terminal. The result uses the existing scrim. No extra pause holder or Update loop was introduced.

### Twelve offline transitions

[All twelve results](Arena-AR33-34/stress.jpg) · [score and payment trace](Arena-AR33-34/trace.csv). The trace uses disposable identities. Each row gives the wallet before the attempt and at capture, so multiple rows of one attempt are observations of the same balance. The W20 fixture was restored separately for the two branches.

Each hero used a separate profile with the shipped disabled source. Each group ran through the four results in order, without resetting Boot or the profile between them.

| Hero | Defeat 1 → Home | Finish 1 → Retry | Defeat 2 → Retry | Finish 1 → Home |
|---|---|---|---|---|
| Ranger | [Result](Arena-AR33-34/ranger-cycle1.jpg) | [Opening](Arena-AR33-34/ranger-retry2.jpg) | [Opening](Arena-AR33-34/ranger-retry3.jpg) | [Result](Arena-AR33-34/ranger-cycle4.jpg) · [Places](Arena-AR33-34/ranger-home4.jpg) |
| Beastmaster | [Result](Arena-AR33-34/beastmaster-cycle1.jpg) | [Result](Arena-AR33-34/beastmaster-cycle2.jpg) · [Opening](Arena-AR33-34/beastmaster-retry2.jpg) | [Result](Arena-AR33-34/beastmaster-cycle3.jpg) · [opening](Arena-AR33-34/beastmaster-retry3.jpg) | [Result](Arena-AR33-34/beastmaster-cycle4.jpg) · [Places](Arena-AR33-34/beastmaster-home4.jpg) |
| Dervish | [Result](Arena-AR33-34/dervish-cycle1.jpg) | [Opening](Arena-AR33-34/dervish-retry2.jpg) | [Opening](Arena-AR33-34/dervish-retry3.jpg) | [Places](Arena-AR33-34/dervish-home4.jpg) |

- Six Home and six Retry actions, twelve distinct attempt IDs and seeds. Each hero’s balance followed 0 → 0 → 0 → 5 → 5. Ranger and Beastmaster kept 23. Dervish went from no personal record to 1, tied, improved to 2 and kept 2. Each third run had one completed wave, five kills, zero bosses and 180 damage.
- Checked the disk receipt and settlement sequence at each result. A new Start followed the first Home. Each Retry destroyed the old panel and left one presenter, an active matching disk identity, a consumed launch and a running W1 warning. The hero had full HP, level 1, zero XP and skill points, no chosen path, empty build and carry, ready movement and zero previous combat totals. Wallet, prior record, receipt, overall best and unlocked roster survived. Each Home removed the matching Arena file. The Campaign coexistence case additionally checks a populated checkpoint.
- Repeated taps and conflicting controls caused no second launch, retirement or payment. The live controls remained reachable. Shutdown unsubscribes writer and profile events, unwires the buttons and cancels outstanding requests. There is no provider event subscription. Initialization failure left [both exits available](Arena-AR33-34/init-failed.jpg). A late completion [after disposal](Arena-AR33-34/after-disposal.jpg) left 5. A [terminal write failure](Arena-AR33-34/terminal-error.jpg) exercised the separate storage feedback.

### Recovery across Editor processes

A temporary diagnostic copied the disposable profile, Campaign and Arena files after a verified **test** reward at W20. Another Unity process booted with those files under SaveShelter, compared all three byte arrays, opened [the claimed receipt](Arena-AR33-34/cold-claimed.jpg) from Places and found no available claim. The balance stayed 1120. Retry took Ranger from seed 4 to 78305921, sequence 1 to 2, with Campaign unchanged. [W1 warning](Arena-AR33-34/cold-game.jpg) → [live combat](Arena-AR33-34/cold-combat.jpg) → [new Finish](Arena-AR33-34/cold-fresh.jpg) kept the previous best of 20 and paid zero. The same test balances appear on the menu after [one boss](Arena-AR33-34/home522.jpg) and [both bosses](Arena-AR33-34/home620.jpg). The disabled-source [partial result](Arena-AR33-34/pair-paid.jpg) remains at 261.

### Performance and limits

The summary creates its labels, dividers and buttons once per result and reuses a plain text material for the labels on the frame. Only payment and controls need refreshing on storage or request events. It uses anchored RectTransforms and TMP sizing, without a new layout loop, per-frame formatting, polling, network work or persistent overlay. The forced canvas refreshes belong to the test harness.

The Editor’s last scene-unload memory readings before each recorded result were 0.71, 0.69, 0.69 and 0.70 GB for Ranger, 0.70 GB four times for Beastmaster and 0.71 GB four times for Dervish. The next recovered Menu measured 412.1 MB. This short sample showed no sustained increase across the twelve transitions. It cannot establish a leak bound or device performance. No changes to rendering, Moss Shaman, the camera, the environment or combat.

Physical rotation, touch targets on hardware, Android Back, frame timing, an abrupt device power cut and a real external service delivery are unverified. Desktop Escape and simulated safe insets exercise the local application paths. Rewarded advertising and Supporter verification require separate live integrations before launch. The wider public offline exercise belongs to AR35 and has not started.

## Automated checks

The selection follows the modified payment reader, result controls, profile ordering and both scene callers. EditMode covers Arena access, launch, flow, disk, reload, score, settlement, snapshots, pooling, profile migration, persistence, Campaign awards and resume, ownership, menus, pause, localization, skills, input and RunEnd. PlayMode covers the public routes, boot, shelter, entry, warning, routing, pause and selected Arena development checks. Disposable diagnostic code was removed before the final regression pass. Retained result tests use the same local writer and shipped scenes.

Windows Unity ran through [UnityChecks](../../Tools/UnityChecks.cs) with an unlocked project. Checked each fresh NUnit XML start in UTC against submission and checked the selected test-case names. For method filters the wrapper additionally looks for fixtures named after the methods and prints a missing-fixture warning. The counts here use the actual NUnit cases. Repeated runs are listed individually and are not additive.

| Run | Sent UTC | Start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| Baseline | 16:07:13 | 16:07:49 | 4 | 4 | 0 | 0 | 0 |
| First pass | 16:12:00 | 16:12:26 | 2 | 2 | 0 | 0 | 0 |
| EditMode | 16:14:01 | 16:15:49 | 1429 | 1416 | 1 | 0 | 12 |
| Layout and navigation | 16:17:17 | 16:17:36 | 10 | 8 | 2 | 0 | 0 |
| Layout rerun and diagnostics | 16:20:40 | 16:21:00 | 7 | 7 | 0 | 0 | 0 |
| Public and diagnostic captures | 16:22:25 | 16:22:42 | 26 | 25 | 1 | 0 | 0 |
| Restart and expanded cases | 16:30:46 | 16:31:04 | 8 | 8 | 0 | 0 | 0 |
| PlayMode regression | 16:34:01 | 16:34:19 | 70 | 64 | 6 | 0 | 0 |
| Focused PlayMode rerun | 17:00:04 | 17:01:14 | 7 | 7 | 0 | 0 | 0 |
| EditMode regression | 17:04:02 | 17:05:54 | 1429 | 1417 | 0 | 0 | 12 |

### Failures investigated

- `ArenaSettlementTests.ProductionSourceNeverGrantsDoubling` created a terminal in memory and asserted payment against an active slot. The test now commits that terminal before challenging the disabled source. No payment rule changed.
- `ArenaMenuTests.LargeResult(True)` and `LargeResult(False)` reported overflow on the expanded survival label and maximum kill count. The landscape probe had imposed Menu’s 411 × 914 scale on the 1080 × 1920 result canvas. It now reads the actual reference resolution. Retested both extremes and checked every visible label for TMP truncation and overflow. Refined the header, column spacing, stone backing and button inset. Rechecked the table encodings, placeholder parity and glyph logs after correcting an early text encoding issue.
- `OfflineCycles("dervish")` timed out once on a combined five-second death and payment wait. The exact cause was not isolated. The check now asserts the lethal hit, waits separately for the receipt and cached panel with the existing scene harness, and rejects an early reveal during the fall. The two measured holds ended at 2.050 simulation seconds, with 2.101 s real time at normal speed and 0.277 s accelerated in the capture run. All three four-result groups subsequently passed with and without capture.
- `LateReply(True)` and `LateReply(False)` failed their first bonus tap in the regression run. Extending the initialization-failure fixture had also disabled the source in these two cases. Restored a responding source there and kept the throwing probe in `VerifiedRewardAndRecovery`.
- `BothSlotsAndStorageFaults` timed out restoring Boot in teardown. `PublicLoop("beastmaster")` timed out on Save and Home, then `PublicLoop("dervish")` and `RecordAndSupporterWithCampaign` on Boot handoff. The regression log included Run loads of 13.96 and 20.68 seconds. Reran these methods with the existing deadlines in a fresh Editor, including the Ranger parameter.
- The twelve skipped EditMode cases are unchanged reference-image comparisons. `RunEndArt_Glow_IsByteForByteTheScript` and eleven `RunEndArt_IsByteForByteTheCut` inputs (two ribbons, two emblems and seven icons) require the absent sibling directory `../Soulvail_GeminiSamples/UI_v5/png`. They do not verify runtime settlement. No reference art changed.

### Save protection

The original profile was copied independently and parked outside the Editor save directory before testing. The initial SHA-256 was `94558336A964831DB311ECB9C374948AB290C72FEEBB437EADE51C77BABEAB4C`. The eleven absent paths were run.json, arena.json and all .tmp, .bak and .backup siblings for the three files. PlayMode used SaveShelter and disposable data. No owner save or test save is part of the evidence.

After all Editor processes exited, the shelter was gone and all twelve paths were empty. Both protected copies matched the original hash. Restored the parked profile. The final hash and all eleven absences matched the original manifest byte for byte.

### Final assessment

The final EditMode selection across 40 fixtures produced 1,429 total, 1,417 passed, zero failed, zero inconclusive and twelve skipped. All 121 settlement cases passed. The seven PlayMode reruns passed, including every failing case in the 70-case regression run. The latest result per distinct PlayMode case was 76 passed, zero failed, zero inconclusive and zero skipped. This includes 22 retained Arena menu cases, 48 related checks and six temporary diagnostics (AfterBossAndCampaign, both PairPayments branches, ProviderEdges, TerminalBack and PaidColdRestart). The former unparameterized RetryFaults is superseded by its two separate fault cases. Baseline-only probes are excluded.

The final logs had no compiler, missing glyph or missing reference errors. The deliberately rejected scene requests and storage failures were expected. Editor licensing diagnostics did not prevent the runs. All fourteen changed C# files passed the repository whitespace gate. No package, ProjectSettings or save schema changes. AR33–34 completes Phase 7. AR35 remains the next task.
