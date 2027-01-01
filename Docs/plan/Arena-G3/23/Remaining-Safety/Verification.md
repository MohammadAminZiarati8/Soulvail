# G3-23 remaining walking safety

1 January 2027 · main · Unity 6000.3.23f1 · [Decision](../../../Arena-G3-Decisions.md) · [Checklist](../../../Arena-G3-Improvements.md) · [Prior evidence](../Contract-Correction/Verification.md) · [Disposition, commitments and controller](Matrix.md) · [Clock and Panther](Clock.md) · [Exact filters and XML cases](Filters.txt)

**Hold rollout.** G3-23 remains the next eligible card. Explosive stays disabled. Overall 22/72, Phase A 4/4, B 7/7, C 11/13. Verified and enabled production modifiers both 7/8. No new approval is needed. The unchanged admission guard still rejects fresh activation. No subsequent card, approval, full pressure sweep, integrated balance or device profiling.

The late Panther trace now has a proved remaining route before the strip fires. The NE Scorpion pocket cannot meet the required separation in the reproduced input history. The disappearing first flight step uncovered in p7 is fixed. These results do not settle the earlier landing if the hero starts on the marker, changing bodies, joint paths through narrow intervals, tracking or delayed contact and small-margin controller timing. The [last section of the matrix](Matrix.md#what-remains-to-establish) describes the smallest next checks. No failed search is used to establish impossibility.

## Revision and preserved rules

Base and pre-push upstream `732868db6cc81311eb1841d22853214196743700`. Source trees below exclude this evidence and the two plan links.

| Source tree | Runs and scope |
|---|---|
| `53d124bd4cde72cc17a07ce3af8616c86972b8da` | Broad p6, including previous 49 PlayMode controls. Initial passage and clock changes. |
| `c27b4351ba90f248816184a910a66189a69c1314` | e4 and p7 add direct reversal continuation, provisional landing and native wall return. |
| `a79b12e9eae13a254b44cf62c7e24d9c61cd83e0` | Final p8 and e5. Preserve first flight step, check actual landing coordinate, add two motor directions and two allocation probes. |

[Reservation](../../../../../Assets/_Project/Core/Combat/ArenaExits.cs) and [motion](../../../../../Assets/_Project/Core/Combat/ArenaWalk.cs) are local to the warning. No changes to damage calculation, inputs, clocks, RNG, assignment data, art, sound, slot formats or ProjectSettings. The game always arms genuine deaths in place with detached frozen payloads, using ordinary defense routing and authoritative cancellation on defeat or wave completion. 1.5 s, .4 s reaction, 3 m/s ceiling, 2.5 m inclusive damage at 150% raw, .495 m body, strict clearance >2.995. No movement or extra immunity supplied. A genuine failure to extend does not withdraw either warning or an earlier valid walk.

## 8. Capacity and allocation measurements

| Editor exercise | Measured work and outcome |
|---|---|
| Production limits | 40 logical appointments, 18 combined live/warned/reserved bodies, 32 projectiles, 2 detached warnings. No array or pool growth. |
| ExplosiveWarm | 16 other bodies and two genuine lethals at 39/40 under 32 hostile shots. Delivery and cancellation, reset and immediate rental reuse. Including warmup, 258 accepted pairs and 258 burst events. |
| ExitWarmMaximum | 18 bodies with 64 synthetic hostile shots. Late acceptance at 97, refusal, double clear and recovery. |
| ExitCrowdMaximum | Stationary 135 candidates with 1 terrain callback. Retained earlier walk on 129 refusals including warmup. |
| ExitMovingPressureAndRecovery | 18 bodies and 32 hostile shots. Original 106 candidates / 158 terrain callbacks reproduced. Moving tangent pressure 142 / 206. Prior reversal with B 143 / 83. Each layout 129 refusals with previous walk preserved, 129 recoveries and both deadlines released. |
| ExitWarmPassage | With 32 hostile shots and staggered B, dash tell 4 candidates / 6 terrain calls across the two searches. Crouch 3 / 4. Both accepted. |
| ExplosiveCapacityAndReuse | 18 arrival rings + 32 attacks + 2 detached cues = 52. All 52 returned, zero live. |
| Warmed managed allocations | AllocationAssert.None, zero bytes in measured loops, 128 repetitions for search and rental exercises and 64 for the ring exercise. Setup, first-use rendering and screenshots excluded. |
| Logged p6 searches | 33 sampled searches. Candidate count × occurrences was 1×2, 2×13, 3×1, 6×3, 10×1, 33×4, 34×5, 36×1, 40×2, 47×1. Selected controls, including multiple searches on some layouts. No production frequency estimate. |

**Deterministic bounds per search.** The 36 extra moving rays cover a demonstrated gap after braking. One additional continuation avoids losing an in-progress reversal at B. Moving maximum 1 continuation + 1 coast + 8 earlier pivots + 1 reverse + 32 full/partial rays + 64 turns + 36 body tangent intervals = 143. Stationary maximum 1 continuation + 1 rest + 1 lane + 32 rays + 64 turns + 36 intervals = 135. A single melee flank cannot coincide with two different deadlines. The stationary and moving continuations are mutually exclusive. At most 36 stack angles from 18 bodies, no navigation graph or frame-by-frame search.

Terrain totals include the initial position. Moving upper bound without passage is 1 + 2 + 1 + 8×2 + 2 + 32×2 + 64×3 + 36×2 = 350. With one passage test per candidate, at most 493. Stationary has at most two legs per candidate plus one passage and the initial point. Each candidate short-circuits clearance, checks at most two blast circles, 32 production shots, the lane buffer, pad/repair occupancy and 18 actors, with at most one more actor pass for a passage. The slot count bounds genuine rescheduling. One change-triggered retry per changed death batch on control return, loss of a body, a finished strike or proof of a pending lane. At most four searches for two staggered deaths, at most 572 moving candidates across those searches. No repeated search simply because another frame arrived. Pending lanes use a bounded strip check. These are Editor measurements and code bounds only.

## 9. Production composition and switches

| Check | Result |
|---|---|
| [Arena.asset](../../../../../Assets/_Project/Data/Modes/Arena.asset) | Unchanged, off. First W16, weight 2, limit 2, enemy.frog and enemy.scorpion at 100 each. No live enabled draw. |
| All 256 real masks | All 128 with Explosive off admitted. All 128 with it on rejected. |
| Cloned candidate catalog | 256 masks × waves 1–26 = 6,656 plans with seed 392. Earlier draws, duplicate ordinals, excess copies, Hazard or offense overlap excluded. Arrival order and random cursor checks retained. |
| Candidate draws only | Seed 5 W16 Scorpion #1. Seed 21 W21 Scorpion #1 and Frog #12. Seed 392 W26 Scorpion #4 and Frog #5. Seed 10 W28 Frog #8 and Scorpion #14. |
| Restrictions | Whole-plan boss, forced displacement, Hazard and offensive exclusions. Direct elite, marked and split-family exclusions. One direct effect per appointment. Fallback, sustain, healer and offense quotas retained. |
| Seven existing modifiers | Armored, Haste, Shielded, Regeneration, Berserker with Unyielding, Commander and Enraged pass. Historical zero, seven and dormant assignments load. |
| Hazard 17/17 | CornerNeedsOnlyAWalk ×4, CancelUnpaidStrikeOnLastKill, FullVolleyRequiresAWalkableExit ×2, AvoidOneLandingAndRejectFourBlockedExits, StrikeIsOneLockedInclusiveLane ×4, StrikeUsesCombatProtection ×3, FourImpactsAreSpacedAndStop, NoRouteNoStrikeAndNewDangerCancels. |

## 10. Unity verification

There was no ready Soulvail Editor or matching MCP route. The CLI showed a different project. No calls were sent to that Editor. The pinned tooling check located 6000.3.23f1. All runs used graphics-enabled batch mode, D3D12, after checking the Soulvail worktree was unlocked. [Filters.txt](Filters.txt) gives the exact arguments, total matches and actual names, with full-name set differences for reruns. Each XML start is after submission and all returned test cases match the filter. All times UTC on 1 January 2027. Counts are total / passed / failed / inconclusive / skipped.

| Run | Submitted | XML start → end | Counts |
|---|---|---|---|
| p1 NE history | 18:12:34 | 18:12:56 → 18:13:15 | 1 / 1 / 0 / 0 / 0 |
| p2 NE and waiting | 18:15:18 | 18:15:34 → 18:16:04 | 2 / 2 / 0 / 0 / 0 |
| p3 prior attacks and wall | 18:20:38 | 18:21:06 → 18:22:48 | 7 / 4 / 3 / 0 / 0 |
| e1 focused | 18:22:57 | 18:23:24 → 18:23:29 | 268 / 267 / 1 / 0 / 0 |
| p4 corrected p3 | 18:23:39 | 18:23:58 → 18:25:23 | 7 / 7 / 0 / 0 / 0 |
| e2 pressure | 18:25:31 | 18:25:49 → 18:25:54 | 275 / 274 / 1 / 0 / 0 |
| p5 marker and pocket | 18:27:08 | 18:27:26 → 18:27:52 | 2 / 2 / 0 / 0 / 0 |
| e3 focused | 18:28:00 | 18:28:19 → 18:28:26 | 282 / 282 / 0 / 0 / 0 |
| p6 broad PlayMode | 18:29:53 | 18:30:14 → 18:42:47 | 60 / 60 / 0 / 0 / 0 |
| e4 extensions | 18:42:58 | 18:43:41 → 18:43:47 | 296 / 296 / 0 / 0 / 0 |
| p7 affected PlayMode | 18:44:00 | 18:44:15 → 18:47:53 | 19 / 18 / 1 / 0 / 0 |
| p8 affected PlayMode | 18:48:19 | 18:48:47 → 18:49:50 | 6 / 6 / 0 / 0 / 0 |
| e5 broad EditMode | 18:49:55 | 18:50:32 → 18:51:35 | 1,726 / 1,726 / 0 / 0 / 0 |

**Failure record.** p3 ExplosiveWalk("lunge-stagger") got NoWalk after the same death consumed the new retry. Gate by search time and the still-pending strip. ExplosiveWalk("leap") and ("flight") timed out waiting for crouch because approach from −8 crossed minimum range during initial cooldown. Start at −10.5 with target −3. All three passed p4, p6, p7 and p8. e1 ExplosiveWarm reflected the old Protect signature. Update its delegate, rerun e2 through e5. e2 ExitMovingPressureAndRecovery(True) still had an occupant on the 5.25 m coast after reopening. Offset the ring by half an interval at 4.8, keeping all 18 bodies and 32 shots. Original arrangement remains a separate control. Passed e3 onward.

p7 ExplosiveWalk("targeted") measured 2.493 against the required 1.925. During TickCrouch the first Fly intent is emitted before the queued state change becomes visible. The movement guard suppressed .568 m of travel, moving the actual landing from −3 to −3.568. Preserve that already committed step in both movement checks. Keep the 1.925 assertion and require the actual landing x=−3 in all three leap layouts. p8 restored direct landing at the original point and step, 0 loss. The corrected off-axis crouch minimum is 4.925. The earlier 5.493 was spurious.

The shared AI, walk, lane and projectile changes warrant combat, save, composition, Campaign, wave, view and pool integration in addition to focused controls. The broad selections cover all 49 previous PlayMode names and all previous EditMode cases with the original moving-pressure test now parameterized. p7 adds the native wall case. Across the PlayMode runs 61 distinct cases have a passing last result. The final rerun targets the affected crouch and flight, active dash, native wall and pending-lane extension. It is not a new 61-case batch. e5 includes the full selected EditMode set on the last code. No failed case is left without a passing rerun.

No compiler errors or C# warnings in the batch logs. The broad checks include the undressed Arena test warning and five simulated scene exit failures in recovery tests. Unity also logged licensing token/entitlement messages and an unavailable D3D12 info queue. Rendering and test discovery completed. No live Editor Console or device measurements available. C# whitespace gate and Git whitespace checks passed.

## 11. Save integrity

SaveShelter protected real-slot runs with the existing [Pair](../Pair.json). Real replays use Input System events, PlayerMotor, PlayerView, CharacterController, arena terrain/navigation, AI, live kills and normal resolution. The harness waits for pending acknowledgements before teardown and checks live checkpoints. The runner compared original file names and SHA-256 before and after each run, including failed runs. No residual shelter. The pre-existing shared Unity TestResults.xml is outside the save set.

| File | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| run.json | Absent both times |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| Existing slot backups | None before or after |

**Cleanup.** Verified all 13 XML case sets against their records, inspected the six captures, checked their hashes and LFS pointers, checked link targets and compared the original save hashes. The dedicated Soulvail-G323-732868db temp directory contained only task-owned runners, file inventories, temporary Git indexes, logs, XML, case lists and captures. Confirmed resolved paths, no links or active file handles and no project lock. Removed 404 files totalling 61,495,642 bytes (58.65 MiB) and the empty directories. Verified the task directory was absent and the saves were unchanged. Shared caches and original evidence were left in place.

**Muted captures.** The [pocket](Pocket.jpg) is from p6. The [staggered lane](LungePair.jpg), [flight](Flight.jpg), [dash](Dash.jpg), [direct landing](Landing.jpg) and [native wall turn](Wall.jpg) are from p8. Each retained 1280×720 JPEG was inspected and compared with the source by hash. Single Panther, reversal, prior UI, corpse, corner and cleanup controls reuse [earlier evidence](../Contract-Correction/Verification.md) and [presentation](../Presentation.md). No HUD, audio or art changes.
