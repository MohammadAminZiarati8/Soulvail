# AR17 · Capture and restore a wave opening

26 December 2026 · Windows Unity 6000.3.23f1 · main based on `fcebf59e` · [Implementation plan](Arena-Implementation.md)

The owner played Ranger, Beastmaster and Dervish in the sheltered G1 loop and approved continued development. This leaves balance and final environment art open. Phase 4 starts with generic combat openings for waves 1–6. Public entry, public Resume, recovery from Rest and wave seven remain closed.

## Production path

At AR15–16 the development driver built the first checkpoint and sampled later boundaries. Practice composed wave one again, accepted only revision two and compared the result. Typed Arena launch stopped before running combat. Composer restore stopped at four. The [driver](../../Assets/_Project/Tests/PlayMode/Support/ArenaJourney.cs) now requests a production attempt and observes the writer. It still supplies sheltered controls and submits a genuine terminal result for settlement.

### Capture and acknowledgement

1. [ArenaSaveWriter](../../Assets/_Project/Game/Adapters/ArenaSaveWriter.cs) checks the clean profile and slot. [ArenaRecorder.Prepare](../../Assets/_Project/Core/Save/ArenaRecorder.cs) resolves wave one once from the original seed and freezes its post-draw cursors. The character spec supplies starting vitals. The AR09 start is (0, −6) facing north, stationary, level one with no purchases. `ArenaScore.Prepare` freezes previous best and the next sequence. The existing writer persists Prepared revision 1, binds the profile, then opens revision 2. First launch loads that accepted opening.
2. On subsequent living clears the existing drain, XP, growth, retirement and score completion run first. A boss clear heals once. [ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) resolves the next plan and previews it during rest. The required Rest predecessor records the clear. Preview grants no reach. The last rest frame includes the player's allowed rest movement and purchases. Admission sets reach, allocates the wave XP and publishes the wave start. For bound attempts the director defers the first warning to the next positive gameplay frame.
3. [RunTicker](../../Assets/_Project/Game/Composition/RunTicker.cs) finishes applying intents and reads the controller's resolved position after the final rest move. Outside Core Tick the recorder freezes the plan, checks all five positions against the draw, copies the build and verifies the successor against the accepted snapshot. No extra physics sync. The same mechanism writes the required Rest and Opening edges. The simulation and command path wait for the exact acknowledgement. A failed write holds the boundary. Recovery UX is deferred.
4. The recorder starts with the accepted Opening. Only a change between Rest and combat creates work. One outstanding immutable snapshot consumes the edge. The writer checks attempt, prior revision and disk ownership. The recorder requires a matching acknowledgement before advancing the live stamp. Duplicate captures and acknowledgements fail. No recorder subscribes to RunStarted, StageArrived or wave events. Re-entering `RunTicker.Start` has no effect. Startup cannot repay, reopen the sequence, increment a revision or overwrite JSON.

### Restore order and ownership

1. Boot reads independent slots. `PendingRun` checks ownership, unlock, lineage, profile readiness, acknowledged content and the entire requested snapshot. A different Menu selection cannot substitute a hero. [RunInstaller](../../Assets/_Project/Game/Composition/RunInstaller.cs) preflights the same session code with private streams, hub and no live views before reserving the scene. The probe ends before live construction. Invalid content or state blocks Arena and preserves source bytes. Scene start rechecks the reservation.
2. The composition root creates a scoped generator with the original seed and installs the five saved positions once. [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) validates the header, rewards, clocks, position and content. It constructs one combat, motor, progression and Arena director. Facing and walking inertia enter the motor. The simulated deadline clock is ready before timed handlers. A fresh companion starts beside the saved pose where applicable.
3. The unpublished state gets the level, XP carry and bank, then growth once, tree level, explicit path even at zero ranks and the ordered legal purchases. No missing-rank refund is allowed. Original equipped starter actives and purchased actives register once. Volley uses the existing passive-to-slot bridge. Manual holes, membership and active order must agree. HP and supported shield amounts are applied after maximums and modifiers. Position also enters the combat blackboard.
4. [ArenaComposer.Load](../../Assets/_Project/Core/Director/ArenaComposer.cs) checks the stored signature history and compares the deterministic rules-1 template against every saved entry. It copies the accepted entries, restores previous and current signatures and recovers budget, cap and cost. No `TryNext` or random draw occurs here. The fixed recipes also constrain prior kill counts. Score and combat clocks resume from the opening. The session checks cursors again before publishing state.
5. RunStarted and StageArrived bind stage 1 and `arena.greybox`. ArenaPool places PlayerView, rotation and velocity at the stored pose before input. Companion presentation follows. Restored admission initializes XP distribution, required bodies and fresh reservations without adding reach. Only the next positive simulation frame can warn. The same route serves typed opening Resume and Editor practice. Unbound greybox drills still have no persistence.

| Data | Authority and representation |
|---|---|
| Identity | ArenaSnapshot v1, rules 1, phase, outcome, mode, hero and seed. ArenaStamp owns profile lineage, sequence, GUID and revision. ArenaProgress and the acknowledged profile own binding, previous best at start, high water and receipt. |
| Encounter | Resolved floor, bare terrain, objective, duration, ordered ordinals, groups, IDs, roles, sectors, elite flags, delays, price and XP weight. Signatures encode card, wave, rotation and reflection. Bag and recent bosses stay empty under current rules. Reinforcement gates and caps follow the validated recipe. |
| Random | ArenaPlan stores Spawn, Offers, Affixes, Drops and Misc after composition. Placement, relocation and cancellation never redraw the card. |
| Accounting | ArenaScore owns reached, cleared, previous best, effective damage, kills, bosses, current-wave credits, elapsed, clear and boss Shards. Base due is their sum. Current solo openings require zero in-wave credits. Existing pair journal arithmetic stays in the reducer. Only terminal reconciliation can pay. |
| Time | RunState.Time is the float used for deadlines. Score elapsed and combat-only time accumulate in doubles, with rest excluded from combat. The additive v1 boundary group `clocks`, `simulatedTime`, `elapsedSeconds` and `combatSeconds` preserves these distinct readings. Rounded elapsed must match ArenaTotals. Original v1 without this group falls back to its only clock, so old files cannot recover lost precision or separate prior rest. No wall-clock catch-up. |
| Player | XZ in floor space, normalized facing and walk velocity from motor and controller, Health current HP and generic shield. Maximum HP, weapon stats and permanent modifiers derive from the hero, growth and ranks. No temporary movement impulse becomes walking inertia. |
| Build | LevelTracker level, fractional XP and bank. Tree purchase IDs encode ranks in order. Path ID is independent. Equipped IDs, original available loadout and six ordered Manual positions include empty slots. Other equipped skills are Auto. Empty loadouts and empty Relic slots need no new equipment model. |
| Other modes | [BuildCapture](../../Assets/_Project/Core/Save/BuildCapture.cs) borrows vitals, progression, ranks and Manual slots only for construction. Each destination owns copies. Campaign RunRecorder keeps RunSnapshot v8, its pre-composition positions, stage semantics, path handling, clock and progression. Arena uses its own post-draw boundary. No Descent composer, Campaign boss room, portal, profile schema or reward changes. |

## Continuous versus restarted

[ArenaOpeningTests](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.cs) uses real Boot, scene loading, controller, Gamepad input, content, enemies, progression, local store and profile reconciliation. In the write process each hero began with a disposable 500-Shard profile, previous best 3, a genuine Jungle stage-one checkpoint (seed 15016) and an independent seed-17 Arena attempt (sequence 1). The test paused at each wave start. It retained acknowledged bytes at waves 1, 4, 5 and 6 plus independent next-draw probes and first-arrival observations. The read process loaded the saved triplets, recreated Boot and Run twice **per opening**, and compared all three files byte for byte before and after combat. It did not recopy between the two launches of a given opening.

**Assistance.** The recording pass used scripted movement, real purchases and assisted kills through EnemySystem.ApplyDamage. It granted no XP directly. For Croaker it applied 42 damage to the player and 73 to the boss before the assisted finish. Replay exercised an actual left-stick move and movement charge before close-range positioning assistance for attacks. Pounce used a controlled mark. The separate G1 Victory cases used scripted controls and naturally resolved combat. Controlled grants, status setup, arithmetic tests and the restarted local files answer different questions.

[Opening evidence](Arena-AR17/openings.csv) lists 12 accepted JSON sizes (1,373–2,747 bytes), SHA-256 values for Arena and Campaign, builds, clocks, plans, signatures, first markers and independent probes. No raw profile, GUID or playable save is included. Each row represents the continuous opening and both equal reloads. Values below are rounded for display.

| Wave / revision | Reached / cleared | Kills / effective damage | Bosses / clear + boss Shards | Level / actual carry | Elapsed / combat seconds |
|---|---|---|---|---|---|
| 1 / 2 | 1 / 0 | 0 / 0 | 0 / 0 + 0 | 1 / 0 | 0 / 0 |
| 4 / 8 | 4 / 3 | 19 / 676 | 0 / 15 + 0 | 8 / 0.7172241 | 20.90 / 13.40 |
| 5 / 10 | 5 / 4 | 28 / 984 | 0 / 20 + 0 | 11 / 0.4817047 | 28.55 / 18.55 |
| 6 / 12 | 6 / 5 | 29 / 1848 | 1 / 25 + 25 | 13 / 0.6823425 | 36.10 / 20.10 |

| Hero | HP at 1, 4, 5 | HP / max at 6 | Points at 1, 4, 5, 6 | Manual slot 0 from 4 | Selected at 5, first purchase at 6 |
|---|---|---|---|---|---|
| Ranger | 90, 108.9, 117 | 98.76 / 122.4 | 0, 6, 9, 10 | Volley | Marksman, Steady Aim |
| Beastmaster | 100, 121, 130 | 114.4 / 136 | 0, 4, 7, 8 | Pounce | Packleader, Pack Hounds |
| Dervish | 100, 121, 130 | 114.4 / 136 | 0, 6, 9, 10 | Crosswind | Bladedancer, Blade Mastery |

All started facing north. Later XZ positions were approximately (0.35333, −6) for Ranger and (0.34229, −6) for the other two. The Editor checked exact pose, velocity, current health, level, bank, fractional XP, ranks, Manual slots, path, score, clocks and cursors against the accepted boundary. The Core moving fixture separately exercised nonzero inertia. Wave 4's extra purchase, kill and resulting progress disappeared on the next launch. Each wave 5 replay started with one centre appointment at 864 HP after the full warning. Reopening discarded damage and never credited that attempt. On the continuous living clear, growth preceded recovery of 18.36 / 20.4 / 20.4 HP, then six seconds of rest. Wave 6 retained that heal once and no Croaker cues. The wallet stayed at 500 until confirmed Finish at 6. The existing terminal reducer paid 50 once, recorded best 6 and a matching receipt. Duplicate terminal, retry, Home, cold Boot and retirement checks protected the 550 balance. Campaign Continue then opened Jungle stage 1.

### Encounter and random evidence

| Wave | History | Groups in order | Spawn position | Next integer in [0, 1000000) | First warning and body XZ |
|---|---|---|---|---|---|
| 1 | 263 | West ×5 | 15713623486650238308 | 284655 | frog (−16, 0) |
| 4 | 768, 1031 | West ×5, South ×4 | 11147709331100892990 | 878903 | frog (−16, 0) |
| 5 | 1031, 1336 | Centre ×1 | 11147709331100892990 | 878903 | Old Croaker (0, 0) |
| 6 | 1336, 1540 | North ×5, West ×6 | 1020105020798548672 | 884803 | frog (0, 16) |

Offers `14073345182758510294`, Affixes `15589448731620106227`, Drops `4883564143358019500` and Misc `17139983820980495544` were unchanged across these openings. Next Misc was 0.8644875. Probes used independent copies. The fixed centre boss consumes no draw. Retaining wave 4's signature through the wave 5 load permits the existing avoidance rule for 6. Each marker preceded the first body by at least 1 s ordinary or 1.4 s boss. Existing ArenaSpawns tests exercise clearance, occupation, re-warning, cancellation, navigation failure, release gates and relocation without advancing composition.

`BoundReplayEverySuffixAndNextDraw` pre-consumed all four non-Spawn streams, used seeds −2147483648, 2147483647, 0 and −505, and saved all six openings. Each restart just after the first warning reset to zero warnings, releases and bodies. Replaying all remaining supported openings under fixed deltas and damage facts matched the uninterrupted snapshots, including the next two wherever available, the one remaining from 5 and direct probes of all five streams at 6. The JSON composer case independently reloads revisions 1–12. There is no seventh wave. This establishes deterministic Core behavior under equivalent facts. Unity navigation, physics and different inputs can produce different live placements and outcomes.

### Progression coverage

| Hero and path | Explicit path, zero ranks | Complete 29 purchases | Restarted Editor build |
|---|---|---|---|
| Ranger · Marksman | Pass | Pass | Partial |
| Ranger · Skirmisher | Pass | Pass | Core only |
| Ranger · Echo Archer | Pass | Pass | Core only |
| Beastmaster · Packleader | Pass | Pass | Partial |
| Beastmaster · Axe Master | Pass | Pass | Core only |
| Beastmaster · Soul Bond | Pass | Pass | Core only |
| Dervish · Bladedancer | Pass | Pass | Partial |

The 14 controlled Core comparisons used 999 or 10000 XP, legal free choices and purchases. They compared each live build to a fresh session after changing the original, checked HP, weapon damage, modifier and active counts, Manual holes, Auto flags, movement reversal and positive damage. The unspent suffix runs chose no path. A separate starter Pounce remained in slot 3 through earning the same node. AR14 checks retain the level-10 lock, free level-11 choice, rank gates and level-30 cap with 29 points. After **clears** 1–6 the approved cumulative XP / level pairs remain 81 / 3, 211 / 5, 524 / 8, 999 / 11, 1417 / 13 and 2209 / 16. The last pair is a completion check. The restarted sixth opening is level 13. Fractional remainders can differ slightly between whole grants and per-kill additions. Replay compares the actual saved float. Controlled 1, 89.99 and 90 HP openings survived three reloads without a heal.

## Isolation, limitations and reproduction

**Isolation.** ArenaRoutingTests held a Ranger opening at seed −606 with Beastmaster selected. Jungle seeds 60601 and 60602, Quit, Continue, defeat, accelerated stage 30 victory and repeated Boot left the Arena bytes unchanged. The typed Arena reservation won over an unrelated Continue tap and retained the Ranger and his own streams. The reverse check used Campaign bytes throughout the seed-17 recordings, action, replay and settlement. BootSmokeTests and FrameOrderTests cover Campaign unlock proof, Test Start, migrated saves, Jungle and Sunscar movement and shared command / snapshot / act order. Full EditMode adds shared progression, Campaign Croaker, stage allocation, boss fractions, Descent and persistence coverage. No new Descent route or human Descent playthrough was used.

**Refusal.** Wrong mode, missing hero or content, unsupported version or rules, truncation, malformed price, role, objective, ordinal or history, foreign and illegal ranks, budgets, missing active registration, invalid vitals, position, clocks or totals, stale attempts and wrong profile fail closed. Disk and launch tests preserve source bytes, allow the healthy slot and reject replacement. The current roster and solo appointment constrain the checks. The score reducer's wider compatibility fixtures do not authorize new encounter types. Earlier tests also cover delayed callbacks, replacement profiles, writer retries, locked files, lost acknowledgements and paid or retired attempts.

**AR18 remains open.** Hero-specific resources can still reset on replay. The generic clock is a reference for future deadlines. The following owners still need continuous-versus-restored comparisons.

- Movement charges, recharge deadlines, dash and glide phases, invulnerability, skill cooldowns, Auto spacing, buffs, heals, timed modifier sources, shield grants, depletion and expiry.
- Ranger attack cadence, firing and focus, Volley shot count, ready / request state and burst timing, Shade and Echo windows and related timed skills.
- Beastmaster Hound and pack identities, positions, health, fall time, rescue progress, return and leap state, mount, ride dash, Apex transformation, axe inventory and returns, Battle Rhythm, bond and ongoing pet effects. A normal new companion spawn cannot recover those states.
- Dervish Flow, Trance, combo timing, orbit, crescent and movement or drift phases. Ongoing hero effects need an explicit carry rule. Hostile IDs, in-flight world attacks, warning progress, bodies, pooled objects, targets and animation handles are excluded.

**AR19–20 remains open.** Rest is written only as the required predecessor for a later opening. Recovering interrupted rest and choices, background or termination flush, live write-failure recovery, user-facing retry and resume, paired boss ordinal journaling, crash windows, migrations and the complete two-slot interruption matrix remain separate. The bound writer holds play if acknowledgement fails. There is no public launch or Resume control. No seventh wave, endless generation, balance work, camera, environment, package or project settings changes are included.

### Review in Unity

1. Use 6000.3.23f1, start out of Play and keep only one Editor on this project. Back up the save directory separately. Use the PlayMode Test Runner fixture `Soulvail.Tests.PlayMode.ArenaOpeningTests`. With no pass variables the fixture records disposable runs and reopens each under recreated Boot and Run owners within that Editor. SaveShelter parks and restores all primary and staging paths. Do not copy test saves into a live profile.
2. Watch the Game view in landscape. The fixture pauses at admission, resumes for the warning and first arrival, then drives the actions. Check the Console lines beginning `AR17`, the saved path, points and HP, the centre boss and the empty floor on reopening. The existing `ArenaJourneyTests.Review` cases remain the manual G1 controls.
3. For the stronger process boundary used here, close Unity and use the following PowerShell in an unlocked checkout. The unique directory contains only disposable fixtures and images. Compare fresh XML for three passing cases on each pass. Keep the write files unchanged until read completes. Check the original file inventory after each process. The review does not require the owner's saves.

```powershell
$env:AR17_DIR = Join-Path $env:TEMP ([guid]::NewGuid().ToString("N"))
$env:SOULVAIL_CAPTURE = Join-Path $env:AR17_DIR "captures"
try {
    foreach ($pass in "write", "read") {
        $env:SOULVAIL_AR17_PASS = $pass
        dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaOpeningTests
        if ($LASTEXITCODE -ne 0) { throw "Inspect this run's XML before continuing" }
    }
} finally {
    Remove-Item Env:SOULVAIL_AR17_PASS, Env:SOULVAIL_CAPTURE, Env:AR17_DIR
}
```

## Verification method

The unlocked Editor batch runs used graphics and fresh NUnit files. UTC times are from submission records and XML. Every counted run started later than submission and had nonzero matches. Job IDs locate `Logs/UnityChecks/<id>/results.xml` locally. Counts overlap across corrections and repeated passes.

- **EditMode.** The first 241 cases covered RunRecorder, ArenaDisk, ArenaComposer, ArenaFlow and ArenaLaunch. The expanded selection adds SeededRandom, RunSessionResume, StageFlow, ArenaScore, ArenaSnapshot, ArenaReload, ArenaSettlement, ArenaSpawns, ArenaXp, SaveDto, SaveMigration, LocalJsonSaveStore, ProfileStore, ResumeFlow, TestStart and TestStartPanel. The broader run was justified by changes shared with Campaign construction, progression, registration, clocks and capture.
- **PlayMode.** The first selection covered ArenaJourney and ArenaRouting, including the three automated wins, defeats, controlled edges and review key wiring. The three explicit interactive `ArenaJourneyTests.Review` cases for ranger, beastmaster and dervish were skipped. The wrapper rejected the skips. The owner had already completed G1. The next selection passed all 74 cases across ArenaCombat (16), ArenaRouting (2), ArenaWarning (3), BootSmoke (15), FrameOrder (21) and SaveShelter (17). ArenaOpeningTests separately used three parameterized cases for the two-process matrix. The first recording was replaced with partial builds supporting all three Manual skills.
- **Allocation.** The recorder has no per-frame event subscriptions. Immutable copies, validation and JSON work occur at cold start or the two boundary phases. Warmed blocked placement in a restored session passed `AllocationAssert.None` with 40 iterations. Existing checks also cover warnings, materialization, automatic combat, active effects through rests, boss beats, draws, XP and termination. The 831-case run averaged 9.54 µs for the second opening capture and 291.23 µs for complete Core fixture construction and restore over 20 measured passes after warm-up. These are desktop Editor samples. They exclude JSON and disk latency, cold scene loading and live frame timing. Serialization and admission were exercised without an isolated timing claim. There was no Android, thermal or long-session benchmark.

### Corrections during development

- `Soulvail.Tests.Core.Run.RunSessionResumeTests.State_TheFourReadsAnswerWithoutASystem` caught the recorder exposed on RunState. It is now internal there. The ticker accesses the scoped session.
- `Soulvail.Tests.Game.Arena.ArenaFlowTests.RankZeroOrCompleteLoadout` initially failed for `("ranger.marksman",False)`, `("ranger.skirmisher",False)`, `("ranger.echo-archer",False)`, `("packleader",False)`, `("axe-master",False)`, `("axe-master",True)` and `("soul-bond",False)`. The moving fixture held the stick and sensed the target relative to the world origin. Releasing it and sensing from the restored position enabled the original positive-damage assertion. All 14 combinations passed.
- `Soulvail.Tests.PlayMode.ArenaOpeningTests.Restart` failed for `("ranger")`, `("beastmaster")` and `("dervish")` on the first read. The test clicked Pause in the same frame it released a synthetic pause. The icon needed its Update. Opening the tree after the observed arrival let the real UI own pause through Finish.
- On the second read `Soulvail.Tests.PlayMode.ArenaOpeningTests.Restart("beastmaster")` failed the added Manual cast assertion. Pounce needs a marked target 3–6 m from the Hound. The test supplies the mark at materialization before the Hound closes, requests the real slot and checks the non-Auto SkillCast ID. No cooldown, range, damage or gameplay rule was changed.

## Editor captures

The 1280 × 720 JPEGs use the actual Editor camera and HUD. The first column is the acknowledged continuous opening held before input. The two rest images below precede the next opening write. The live camera can already be following the player while a fresh camera is settling. Compare floor coordinates in the CSV. Floating level feedback, animation poses and the rest preview are transient. The HUD rounds health and can still be updating its badge in the rest frame.

| Ranger | Continuous | First restart before warning | Restored action |
|---|---|---|---|
| Wave 1 | [Opening](Arena-AR17/ranger-1-original-720.jpg) | Identical JPEG¹ | [Combat](Arena-AR17/ranger-1-action-720.jpg) |
| Wave 4 | [Opening](Arena-AR17/ranger-4-original-720.jpg) | [Reopened](Arena-AR17/ranger-4-restored-720.jpg) | [Combat](Arena-AR17/ranger-4-action-720.jpg) |
| Wave 5 | [Opening](Arena-AR17/ranger-5-original-720.jpg) | [Reopened](Arena-AR17/ranger-5-restored-720.jpg) | [Combat](Arena-AR17/ranger-5-action-720.jpg) |
| Wave 6 | [Opening](Arena-AR17/ranger-6-original-720.jpg) | [Reopened](Arena-AR17/ranger-6-restored-720.jpg) | [Combat](Arena-AR17/ranger-6-action-720.jpg) |

- [Rest before 5](Arena-AR17/ranger-4-preview-720.jpg), [original damaged boss](Arena-AR17/ranger-5-damaged-720.jpg), [fresh centre warning](Arena-AR17/ranger-5-warning-720.jpg) and [full-health Croaker](Arena-AR17/ranger-5-boss-720.jpg). A boss bar appears only on actual materialization.
- [Recovery before 6](Arena-AR17/ranger-5-recovery-720.jpg), [restored Marksman tree](Arena-AR17/ranger-6-tree-720.jpg), [Beastmaster combat](Arena-AR17/beastmaster-6-action-720.jpg) and [Dervish](Arena-AR17/dervish-6-action-720.jpg). Opening assertions also check no previous target, body, release, warning, projectile, boss bar, beat, fissure, lane, shockwave or tongue.

¹ The two independently recorded wave-one images had SHA-256 `4F9D74C5B2A70692CF8FA721665DCDB99C4B1106C6AA18F6081C1A043F320B93`. One copy is retained.

## Test results

| Job | Local XML directory | Submitted UTC | XML UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|---|---|
| a | c019aa30b3854dc8add9d0d03b8c670f | 15:27:50 | 15:28:31–15:28:36 | 241 | 241 | 0 | 0 | 0 |
| play1 | 445ab67af46a4f4ca90ae3e7ae4cd9cc | 15:28:54 | 15:29:08–15:39:01 | 19 | 16 | 0 | 0 | 3 |
| write1 | 8cfa059c6fcc4a589eec931012640c63 | 15:39:06 | 15:39:32–15:40:47 | 3 | 3 | 0 | 0 | 0 |
| edit2 | f4ef10a6247a4d51b4df254b8622600a | 15:40:51 | 15:42:58–15:43:23 | 830 | 822 | 8 | 0 | 0 |
| write2 | 469b1df7a6064df9928ee7458f7a2666 | 15:51:04 | 15:51:19–15:52:30 | 3 | 3 | 0 | 0 | 0 |
| read1 | d0ccb7d155ab4535bd30462ba93f9423 | 15:52:35 | 15:53:00–15:55:24 | 3 | 0 | 3 | 0 | 0 |
| edit3 | 8c15f88cb1244145883f91b4d50c11d5 | 15:56:33 | 15:57:47–15:58:06 | 831 | 831 | 0 | 0 | 0 |
| read2 | 6ba54d3d69b84c39b8e84f90ce1dad36 | 15:58:34 | 15:58:49–16:01:21 | 3 | 2 | 1 | 0 | 0 |
| play2 | 2da0ef05871b419aa7f7995ea597f23d | 16:01:26 | 16:01:43–16:09:34 | 74 | 74 | 0 | 0 | 0 |
| write3 | ea1903ee3e374e9dac4fcb8ac1fefd27 | 16:09:39 | 16:09:56–16:11:07 | 3 | 3 | 0 | 0 | 0 |
| read3 | 59c7a4cd2f56485fbb2e17ad0166fa3e | 16:11:12 | 16:11:26–16:14:04 | 3 | 3 | 0 | 0 | 0 |
| full | 3890017c4a2745fd9f2c8bad1c9ee1fd | 16:14:09 | 16:14:47–16:16:21 | 9489 | 9380 | 17 | 1 | 91 |

The final pair `write3` and `read3` supplied the CSV and captures. The 12 original observations matched 12 first and 12 repeat loads. The wave-5 action log recorded five attacks and one Manual cast for Ranger, one and one for Beastmaster, one and one for Dervish. The combined PlayMode selections cover 91 distinct automated cases with passing results (74, 14 additional Journey cases and 3 opening cases), plus the three skipped manual reviews.

**Full EditMode comparison.** The `Soulvail` namespace filter ran all project cases. The wrapper also tried to match a literal fixture called Soulvail and printed a missing-fixture warning. XML comparison against G1 verified every previous case, with one renamed and extended from fourth to sixth opening, plus 40 new cases. All 835 cases across the final 21 focused fixtures passed, including original v1 and malformed clocks. The full run measured 9.26 µs capture and 320.74 µs fixture restore. Unity exited 2 with the inherited failures.

| Earlier XML | Total | Passed | Failed | Inconclusive | Skipped | Changed nonpassing rows |
|---|---|---|---|---|---|---|
| AR01 · Logs/AR01/edit/run.xml | 8972 | 8863 | 17 | 1 | 91 | 0 |
| AR12 · ar12edit1 | 9353 | 9244 | 17 | 1 | 91 | 0 |
| AR13 · ar13edit1 | 9381 | 9272 | 17 | 1 | 91 | 0 |
| AR14 · ar14edit1 | 9414 | 9305 | 17 | 1 | 91 | 0 |
| AR15–16 · G1-g | 9449 | 9340 | 17 | 1 | 91 | 0 |

All 109 nonpassing rows matched each earlier XML by full name, result, label and failure message. The failures concern legacy HUD counts, absent hero cards and portraits, palette assumptions and two batch-sensitive enemy bar dimensions. The Editor animator clock remains inconclusive. The 91 skipped cases include external art inputs. These checks remain unresolved. No assertions were relaxed.

```text
Failed Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
Inconclusive Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock
```

## Save protection and final inventory

Before gameplay verification the profile was the only present file among profile, run and arena JSON with primary, .tmp, .bak and .backup variants. The 1,242-byte original and an independent backup had SHA-256 `94558336A964831DB311ECB9C374948AB290C72FEEBB437EADE51C77BABEAB4C`. The original stayed parked outside the live directory through all Editor jobs. Twelve disposable sentinels protected every path. SaveShelter moved them before Play, including the two separate processes. All 12 sentinel hashes were also verified inside the active shelter during the final read. No owner profile participated in a launch or a payment.

The Editor was closed. A stale empty lock was parked after checking the project was idle and the lock exclusively accessible. Batch runs used the pinned Editor with graphics and restored Unity's generated TimeManager change. Free space was about 7.71 GiB before verification and 7.65 GiB after. The retained CSV and 19 JPEGs occupy about 1.5 MB. No earlier evidence was removed.

After the final process exited there was no Editor lock or PlayModeShelter. All 12 live sentinels matched before removal. The parked original was returned. Profile size and SHA-256 again matched the independent backup. The other eleven paths were absent. Disposable checkpoint triplets and probe files were removed. The independent backup was retained outside the repository. The 27 changed C# files passed the whitespace gate.
