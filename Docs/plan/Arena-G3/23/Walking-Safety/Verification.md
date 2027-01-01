# G3-23 walking safety verification

1 January 2027 · main · Unity 6000.3.23f1 · [Card](../../../Arena-G3-Improvements.md#phase-c) · [Decision](../../../Arena-G3-Decisions.md) · [Measurements and bounds](Matrix.md) · [Run filters and failures](Filters.txt)

**Pass.** The seed 392 deflection now has a guarded route from the first decision. All selected checks have passing evidence after correction. Explosive is enabled from W16. G3-23 is complete. Next eligible card is G3-24, unstarted. AR38–40 remain open, G3 remains with the owner and AR41–42 have not begun.

Base `5a4a2b6dfe66e9bce7d9724db2c214710e74b36c`. [The previous block](../Final-Safety/Verification.md) is reproducible on that revision. This change protects the departure at the first opportunity, preserves the real deflection and observes both bites. It does not change player movement, collision handling, attack, deadlines, pause, defeat, defenses, XP, save schema, hero tuning or Campaign content.

## Verification method

The CLI reported no open Soulvail project. With no project lock, each run used the pinned Windows graphics Editor in batch mode. The local wrapper supplied regular expression filters and separate log and XML paths. For each completed run the XML start UTC had to follow launch, the count had to be positive and match the test-case elements and every full name had to match the filter. The ledger records names for all failures and selected cases for the retained runs. Repeated parameter names are counted with their XML multiplicity. Repeats are not additive. No full suites, device build, integrated modifier balance pass or pressure sweep.

The disabled candidate exercised the mechanic, flight, occupancy, controller, save, pre-defense contacts and overlap cases before rollout. The wider EditMode checks cover shared callers, hostile and player projectiles, movement and crowd control, wave composition, modifiers, replay, disk, waves, Hazard, score, rentals, feedback and Campaign sessions. PlayMode covers controller motion, actual AI and attack release, clocks, warnings, pauses, unload and real-slot isolation. Existing [arithmetic and cleanup](../Verification.md), [muted presentation](../Presentation.md), [reachability](../Final-Safety/Matrix.md) and [time bounds](../Remaining-Safety/Clock.md) remain applicable where the damage, presentation, input, controller and time implementation is unchanged. The new checks supersede the earlier guard results for changed routes.

| Run | Scope | Total / passed / failed / inconclusive / skipped |
|---|---|---|
| e5 | Disabled, shared callers and candidate admission | 1768 / 1768 / 0 / 0 / 0 |
| p8 | Disabled, live controller, crowd, corners, effects, shoves, history and timing | 55 / 55 / 0 / 0 / 0 |
| e6 | Air entry and other focused Exit and Explosive controls | 342 / 342 / 0 / 0 / 0 |
| p9 | Shove, crossing, death during flight, full reaction, tangent and fan | 18 / 17 / 1 / 0 / 0 |
| p9b | Distinguish the approach direction from the phase flag | 4 / 3 / 1 / 0 / 0 |
| p9c | Heading retention, mixed timing, joint deadlines and earlier attacks | 10 / 10 / 0 / 0 / 0 |
| e6b | Final pre-activation safety, mechanics, allocation and admission | 342 / 342 / 0 / 0 / 0 |
| e7 | Production gates, compatibility, cues and shared callers | 1771 / 1770 / 1 / 0 / 0 |
| p10 | Production crossing, full-response pairs, fan, late save, five fixed exits, earlier rentals, menu, storage, pause, unload and warnings | 32 / 32 / 0 / 0 / 0 |
| e8 | Historical and production Enraged, Commander replay, Explosive draws and all switch masks | 53 / 53 / 0 / 0 / 0 |

**Effective coverage after corrections.** EditMode 1,772 / 1,772 / 0 / 0 / 0. Of e7, 1,719 cases are outside the e8 filter. Its other 52, including the failure, were replaced by 53 in e8. PlayMode 80 / 80 / 0 / 0 / 0 distinct cases across p8, p9, p9b, p9c and p10, taking the last result per full name. These totals combine runs. The gate changes fresh selection. Frozen tests still replay the same accepted plan. The full-response and air tests supersede the earlier timing assertions. The p9c continuation change affects an unflushed departure, so the focused retest includes prior attacks, the affected flight and staggered cases. The final live run repeats the primary crossing, both deaths and representative affected histories with admission enabled.

The e7 and p10 code and asset tree before documentation was `de93afa39382f1f2f2073c489a42678d60c2e7ea`. The e8 tree including the ten images was `dfe6f050deb989875c5b755b49503e9b7979c610`. The only change under Assets after p10 is the Enraged EditMode fixture. No shipped code, asset, PlayMode test or shared helper changed between p10 and e8.

## Mechanics and compatibility

On genuine death the detached record keeps the actual centre and raw authored base damage outside the rental. Each production warning expires after 1.5 s, then pays once within the inclusive 2.5 m radius for 150% of base damage through normal player defenses. The walking check adds .495 m and reserves after .4 s reaction at no more than 3 m/s. Previously accepted payloads retain their own geometry.

The core cases cover both species, both orders, matched reaction hits with and without a blast, a separate avoidable shot, radius and clock edges, two overdue payments, a second death during reversal, failed extensions, already dead and reused rentals, lethal contact, poison, repairs and cancellation. Base 8 still deals 12 at W16, W26 and W51 regardless of scaled contact. The 5 shield absorbs 5 of 12. Full shields and a correctly timed roll block it. A guard takes 9. The original owner is gone, no chain or secondary enemy damage occurs and the last kill or objective expiry cancels the warning.

**Admission.** e5 exercised the eight-gate candidate while production admission was closed. e6b and p9c finished before activation. In e7 the shipped catalog and validated settings enable only the additional Explosive row. Its weight is 2 from W16 with at most two ordinary eligible Frogs or Scorpions. The 256 enable masks, each with 26 seed-392 waves, exercise 6,656 validated plans. The controls retain the original six- and seven-gate recipes. The checks cover unique recipients, copy and sustain limits, Hazard and offensive exclusions, authored effects, frozen assignments, disabled-gate replay, boss exclusions, draw streams and XP. A zero weight for an enabled row is rejected by model and authoring checks.

| Production seed | Opening | Explosive ordinals |
|---|---|---|
| 5 | W16 Normal | 1 Scorpion |
| 21 | W21 Survival | 1 Scorpion and 12 Frog |
| 392 | W26 Horde | 4 Scorpion and 5 Frog |
| 10 | W28 Horde | 8 Frog and 14 Scorpion |

Each listed assignment costs 4. The comparison with fresh draws suppressing only Explosive preserves arrivals, objective and RNG state. W26 matches the frozen opening's modifiers, arrivals and spawn cursor. Future modifier choices can change when the eligible ticket pool changes.

## Muted visual review

The Ranger replay muted the listener. The ten linked frames are from p10 after activation. In the [narrow left English](Approach.jpg) and [wide right pseudo](Wide.jpg) views the moving Frog overlaps the larger body, while the two red footprints and separate light progress arcs remain distinguishable. Labels and thumb controls fit clear of the encounter. [Step 29](Before.jpg) shows two fills, [30](First.jpg) shows the first burst with the second warning still running, and [35](Second.jpg) shows the second burst as the first fades. The lower edge of the later burst can leave the frame as the player walks away. The [wall](Wall.jpg) hides part of the outside rim behind its raised edge. The interior cue is visible. The [living marker](Alive.jpg) leaves with the last kill and [transition](Cancelled.jpg) shows no burst at that position. The new spawn cue at the edge belongs to the next wave. The [fan](Fan.jpg) shows the lure, separate incoming projectiles and the living bomb on the right. At the last kill the earlier #5 burst counter is already 1. The #4 marker starts at wave time 12.55, cancels on the next step and never adds another burst through the next wave. No UI, audio or camera assets changed.

## Cost and limits

| Measured exercise | Result |
|---|---|
| Full load | 18 bodies, 32 production projectiles, 2 detached warnings. 52 rings return to the pool. |
| Warm guards | 129 guards each including warmup. 32 pending shots take 33 candidates / 2 terrain calls. Two approaches and a moving occupant with 32 remote shots take 37 / 4. |
| Moving calls | Candidate / terrain pairs 106 / 158, 142 / 208 and 143 / 85. Each has 129 refusals and recoveries. |
| Stationary and changing bodies | 135 / 1 for the stationary pressure case. Revalidation uses 44 candidates including 7 rechecks, 27 clearance entries, 314 actor checks and 27 terrain calls. |
| Prior dash and leap with B | 4 / 6 and 3 / 4 across both searches. |
| Managed allocation | AllocationAssert.None observed zero bytes in the warmed measured loops including the new guard paths over 128 repetitions. Setup, snapshots for this report, initial rendering and hardware performance are outside the measurement. |

The two approaches, rental IDs, candidate shots and active shot IDs live in fixed storage. The [previous ceilings](../Final-Safety/Verification.md#10-capacity-and-allocation-measurements) of 144 moving and 137 stationary candidates gain at most one extension and two departure checks per search. Two batches with one retry each plus at most 36 changed-obstruction checks per batch give a loose ceiling of 4 × 147 + 72 = 660 evaluations. At most four walk legs and two approach probes per candidate plus an initial probe per search or recheck give at most 4,036 terrain calls. These are control-flow bounds. The measured peaks above are separate observations. Per eligible update, passage tracking visits at most 18 actors and two approaches, and can retire up to 18 prior occupants. No repeated full search on an unchanged frame.

## Failures and integrity

The early p0 run exposed the lost second deadline and shove on entry. The saved-cross probe also lacked the final .014 step before payment. The guard now extends its unchanged departure and tracks the residual slide. The corrected trace records the entire last interval. p3 and e1 failed compilation without XML. The projectile limit belongs to ArenaBalance (CS0117). A temporary span enumeration in an iterator was removed (CS8344). The abandoned zero-length task locks were cleared after checking Editor exit. p4 and p5 assumed a westward route for the decoy. Contact windows now retain individual projectile IDs and the test follows the actual guarded turn. e2 and e3 exposed a second body with a padded melee edge. A transferred watch can protect the retreat provisionally while the actual strike resolves. p6 expected unconditional acceptance after a miss. The last unflushed .05 still matters. The test checks the phase flag and the actual clearance separately.

In p9, target-crowd-flight showed TimingUncertain after both bites missed. Requiring separate coverage of the phase and the original heading in p9b exposed an actual replacement. The remaining endpoint had zero projection on the reserved northward walk. A landing between the response and first powered flush could select an unrelated ray while velocity was still zero. The solver now rechecks that original heading from the ingested pose, charging all elapsed stationary time. The test still checks the exact prepayment gap, both real bites, the live guard, expiry and recovery.

On activation e7 failed EnragedNaturalHordeRewardsAndReplay. That test used a fresh draw for the old seven-gate W28 seed 1 while requiring Enraged on #7. The fresh eight-gate draw has Explosive #1, Armored #7 and Haste #14. e8 preserves the old seven-gate draw and adds the actual production W27 seed 6 Horde with Shielded #5, Enraged #6 and Haste #9. Both run the stack, reward, removal, closed-gate replay and random cursor comparisons. No change was made to the selection algorithm or the Enraged mechanic.

Sheltered PlayMode runs and isolated EditMode writes left the original file set and SHA-256 values unchanged. Excluding the test runner's XML, the directory contained only the following files. No live run slot or backups were introduced.

```
631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708  arena.json
8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6  profile.json
```

The ledger rechecks 21 fresh XML files from 23 launches including the two compilation stops. All save comparisons matched. Final import and compilation succeeded. The batch logs had no compiler diagnostics on the retained production runs. The licensing client logged entitlement lookup failures and then continued. No interactive Soulvail Console or physical device was available for this review. The Editor logs, actual graphics runs and XML are the verification surfaces. The whitespace gate reported 0 of 13 C# files formatted. Local links, table widths, staged image hashes, diff and whitespace were checked.

**Remaining limits.** A provisional guard prevents new interference while the attack resolves. It never grants immunity or guarantees a miss against arbitrary choices. The finite search does not prove completeness on unmeasured geometry or clock schedules. Any further physically demonstrated but unprotected route warrants reopening this result. The smallest measured full-response wall clearance above the requirement was about 2.1 cm. The two-wall and projectile cases use controlled placements and timing, with no claim of an input-only replay of every placement. No outstanding demonstrated blocker remains in the reviewed families.
