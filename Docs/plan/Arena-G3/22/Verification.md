# G3-22 · Protected walking exits

1 January 2027 · Windows · Unity 6000.3.23f1 · main `1d6036d93c440bf86ebe33ddfc3a1b85bfffde51` plus G3-22. [Card](../../Arena-G3-Improvements.md#phase-c) · [Run record](Filters.txt) · [Hazard reference](../../Arena-AR24-25-Verification.md#lock-and-damage-contract)

## Scope and ownership

The production code admits **controlled fixed circles**. It has no death producer, damage, explosion visuals, sound or chain action. Explosive stays off. Seven modifiers remain verified. This evidence establishes the safety mechanism. It cannot certify every genuine death in live play.

* [ArenaPlan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) freezes warning seconds, radius and base-damage factor. Geometry validation is shared with the existing save check. The safety reader never applies the factor. [ArenaBalance](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) and [Arena.asset](../../../../Assets/_Project/Data/Modes/Arena.asset) give 1.5 s, 2.5 m, 150%, 0.4 s and 3 m/s. The latter two remain current validated safety settings on the session, including for restores. Hazard and the boss-pair probe have separate settings. With a copied catalog at 2 s / 2 m / 0.5 s / 2.5 m/s the resolved walk was 3.675 m. An older 1.5 s / 2.5 m request failed there without borrowing the new duration.
* [RunSession](../../../../Assets/_Project/Core/Run/RunSession.cs) checks the active attempt, durable hold and shared ground systems. Its internal ReserveExit takes the current snapshot, wave, logical ordinal, fixed centre and frozen payload. Tests bind that entry directly. [ArenaFlow](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) checks the combat phase, wave and objective. [ArenaExits](../../../../Assets/_Project/Core/Combat/ArenaExits.cs) lives on the Arena enemy runtime, with two detached value slots, a per-wave used-ordinal mask and one [ArenaWalk](../../../../Assets/_Project/Core/Combat/ArenaWalk.cs). Copies keep full XYZ and absolute wave start and impact times. Sorting by impact then ordinal is stable. Registration commits after all checks. A failed trial leaves previous promises and the protected walk intact. Duplicate ordinals stay spent through expiry. No actor, view or physics object is retained.
* **Invariant.** From the ingested player pose, one continuous XZ walk at the conservative speed must fit the floor and every swept segment, avoid damaging commitments and have **strictly positive** separation beyond each radius plus 0.495 m at that circle's own deadline. No payment from HP, shields, immunity, a dash, a kill or a skill is admissible. Future commitments must leave this route open. No automatic movement. Walking elsewhere, starting an optional hold or failing to react can spend the opportunity. Checking the corridor again tests the reserved geometry. It never gives elapsed time back or promises rescue from the player's new pose.
* Core advances only through a valid, unheld Arena step. RunSession records player position and advances combat time. EnterFrame advances double wave seconds, retires all due slots in chronological order and removes missing appointments. Enemy perception then ingests the current census and remaining knockback. AdvanceLives can resolve a deferred lethal. Status, combat, skills and ground systems precede enemy decisions. Minion, pet and projectile work precedes the death drain. The existing Resolve checks wave, binding, current rental, role, owner and once-only kill credit. **Future integration** must submit the accepted genuine death batch there with the ingested world before Direct. Exits.Due supplies each immutable value once at the first step crossing its deadline. There is no damage consumer here. Defeat wins over completion. Recovery clears promises before retirement. Direct does repair, placement and warning release. TickBody and the Unity intent flush follow. The final movement check also covers an intent emitted before reservation in that step.
* No independent timer. Wave seconds also govern staggered starts. Pause, Skills, tree, suspension, durable save hold and menu suppress the ticker. Invalid delta and recorder holds return before advancement. A frozen frame supplies no movement, retries or catch-up. Wave-end cancellation is authoritative even when the last death would otherwise have time left.

## Walking model and measurements

[PlayerMotor](../../../../Assets/_Project/Core/Combat/PlayerMotor.cs) ramps velocity linearly. Cap by the lesser of actual speed and the configured ceiling (at most 3). Do not rely on an expiring positive modifier or improvement when a slow ends. A motor/combat hold allows stationary safety only, even if it might expire. Active charge, ride dash or drift fails closed. For an already moving hero only the actual velocity may continue, with no free reversal. Overspeed is a conservative rejection. From rest allow the 0.4 s reaction, then integrate the full 0.06 s acceleration ramp. This spends 0.03 s of cruise distance. A turn brakes over the last 0.08 s before the earlier deadline and accelerates again from rest. The continuous model uses the full ramp even at partial stick. The real motor updates velocity before integrating each step.

| Reference | Expected | Actual |
|---|---|---|
| A · centre | 1.1 s × 3 = 3.300 m, strictly beyond 2.995, geometric margin 0.305 | +X 3.210 m, margin 0.215, boundary crossed after 1.42833 s, about 71.7 ms left |
| B · speed | geometric minimum strictly above 2.722727 m/s | ramp-aware threshold about 2.79906542 m/s, see adjacent floats below |
| C · offset | outward additional distance strictly above 2.995 − d while inside | for d = 0, .5, 1, 2, 2.49, 2.5, 2.9, 2.99499 and 2.995, x at impact = d + 3.210. At 2.99501 and 8, stay put |
| D · remaining | no second reaction or time credit | 1.5, 1.4, 1.2, 1, .5, .4, .39999 s retained the original departure and end. Zero and −.01 retired. At 1 s remaining x = .21. At .4 s remaining x = 2.01 |
| E · simultaneous | one trajectory for both | coincident centres took one 3.21 m walk. Opposing ±1 m centres in an X-only lane failed jointly in either order |
| F · stagger | preserve both absolute deadlines | offsets 0, 1/60, .1, .25, .5, .75, 1, 1.499, 1.5 and 1.501 s passed, including same-step retirement and immediate reuse. Reversal below |

### Walking speed from rest

Metres, seconds and m/s. The budget and first margin are geometric. The last margin includes the ramp. No positive comparison tolerance. Double precision checks both displacement and the independent travel bound so rounding a diagonal cannot buy a pass.

| Actual | Effective | Remaining | Reaction | Budget | Required | Margin | After ramp | Expected | Actual and reason |
|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| 0 | 0 | 1.5 | .4 | 0 | >2.995 | −2.995 | −2.995 | fail | stationary inside |
| 1 | 1 | 1.5 | .4 | 1.1 | >2.995 | −1.895 | −1.925 | fail | too short |
| 2 | 2 | 1.5 | .4 | 2.2 | >2.995 | −.795 | −.855 | fail | too short |
| 2.5 | 2.5 | 1.5 | .4 | 2.75 | >2.995 | −.245 | −.320 | fail | too short |
| 2.7 | 2.7 | 1.5 | .4 | 2.97 | >2.995 | −.025 | −.106 | fail | too short |
| 2.8 | 2.8 | 1.5 | .4 | 3.08 | >2.995 | +.085 | +.001 | pass | 2.996 |
| 3 | 3 | 1.5 | .4 | 3.3 | >2.995 | +.305 | +.215 | pass | 3.210 |
| 3.5 | 3 | 1.5 | .4 | 3.3 | >2.995 | +.305 | +.215 | pass | 3.210 |
| 5 | 3 | 1.5 | .4 | 3.3 | >2.995 | +.305 | +.215 | pass | 3.210 |

The threshold itself (2.995 / 1.07) is excluded. In single precision the lower neighbour 2.79906511 and nominal boundary input 2.79906535 failed. The next float 2.79906559 passed. This is a geometry boundary, never a device latency allowance. A 10% slow on 3 failed. A .1 s or 2 s hold failed at centre, passed outside. An active roll failed and the subsequent cooldown allowed walking.

### Geometry

Coordinates are (X,Z) in metres, with Y ignored after a finite check. A zero-length query validates the actual origin. Both endpoints must lie in the convex ±17.505 m centre box. Each nonzero leg uses [SnapshotBuilder.ClearApproach](../../../../Assets/_Project/Game/Adapters/SnapshotBuilder.cs) at .495 m, including exact NavMesh placement, ray and cover sweeps. The regular surface is bare. Slabs belong to boss layouts. Controlled passage tests add restrictions to the delegate. The swept point/disc checks reuse ArenaStrike.Intersects, with point containment for a stationary segment. Tangency blocks. The tests independently sample 150 intervals of returned paths and check the analytic bounds at the impact instants.

| Start | Floor / blockers | Fixed centre(s) | Radius / player | Endpoint | Length | Minimum gap at impact | Due | Result |
|---|---|---|---|---|---:|---|---:|---|
| (0,0) | open | start | 2.5 / .495 | (3.21,0) | 3.21 | .215 | 1.5 | accept |
| (17.505,0) | east edge | start and .995 × start | 2.5 / .495 | (17.505,3.21) | 3.21 | .215 | 1.5 | accept |
| (−17.505,0) | west edge | same rule | 2.5 / .495 | (−14.295,0) | 3.21 | .1275 | 1.5 | accept |
| (0,±17.505) | north / south | same rule | 2.5 / .495 | (3.21,±17.505) | 3.21 | .215 | 1.5 | accept both |
| (±17.49,±17.49) | four corners | same rule | 2.5 / .495 | (14.28,17.49), (−14.28,17.49), (17.49,−14.28), (−14.28,−17.49) | 3.21 | .12877 | 1.5 | accept all |
| (17.506,0) | beyond east edge | origin | 2.5 / .495 | none | — | wall −.001 | 1.5 | invalid |
| (0,0) | only east, post at (1.5,.496) | start | 2.5 / .495 | (3.21,0) | 3.21 | post .001, circle .215 | 1.5 | accept |
| (0,0) | same post at .495 or .494 | start | 2.5 / .495 | none | — | post 0 or −.001 | 1.5 | reject even with open endpoints |
| (0,0) | only east, living body at (1.6,0) | start | 2.5 / .495 | none until dead | — | body overlap | 1.5 | reject |
| (0,0) | zero speed, only point query succeeds | (0,2.99501) | 2.5 / .495 | (0,0) | 0 | .00001 | 1.5 | accept |

### Joint warnings

Times relative to A's request. Both use radius 2.5. Gaps subtract 2.995. An identical impact time uses the same point twice. No circle adds travel time. Reversing registration preserved the simultaneous result and endpoint. Sorting also puts a later-registered earlier deadline first.

| A centre @ due | B centre @ due | Start / threats | A alone | B alone | Joint | Segments and impact points A / B | Gaps A / B | Result |
|---|---|---|---|---|---|---|---|---|
| (0,0) @1.5 | (0,0) @1.5 | (0,0) clear | yes | yes | yes | +X to (3.21,0) twice | .215 / .215 | two identities, candidate 2 |
| (.001,0) @1.5 | (0,0) @1.5 | (0,0) clear | yes | yes | yes | +X to (3.21,0) twice | .214 / .215 | accept |
| (0,0) @1.5 | (3.2,0) @1.5 | (0,0) partial overlap | yes | yes | yes | diagonal (1.2284,2.9657) twice | .215 / .5662 | candidate 5 |
| (2.5,0) @1.5 | (−2.5,0) @1.5 | (0,0) tangent blasts | yes | yes | yes | diagonal (1.2284,2.9657) twice | .2318 / 1.7690 | accept |
| (4,0) @1.5 | (−4,0) @1.5 | (0,0) between | yes | yes | yes | stay at origin twice | 1.005 / 1.005 | candidate 1 |
| (0,0) @1.5 | (6,0) @1.5 | (0,0) inside one | yes | yes | yes | (2.9657,1.2284) twice | .215 / .2786 | also reversed |
| (1,0) @1.5 | (−1,0) @1.5 | (0,0) X only | yes | yes | no | opposing exits individually | no joint gap | needs >3.995 in either direction |
| (0,0) @1.5 | (3.09,0) @2.75 | (0,0) elbow at x 3–3.25 | yes | yes | yes | brake at (3.09,0), restart north to (3.09,3.66) | .095 / .665 | candidate 36, custom second duration |
| (0,0) @1.5 | (4.2,0) @2.25 | (0,0) X only, moving at x=.96 when B starts at .75 | yes | yes | yes | brake at (3.09,0), reverse to (.93,0) | .095 / .275 | returns through expired A |

While still waiting, an unchanged continuation from the same start can use the original departure. A changed input from rest gets a fresh reaction at B. While walking, coast at the measured speed and direction. A change at the first impact requires the reaction interval plus braking before the pivot. Further progress after A belongs to the interval before B. A player remaining at centre until t=1.25 cannot borrow time from a later harmless B. The trial fails and A still expires at 1.5.

### Real collision and timing

[PlayMode](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Exits.cs), Ranger W1 seed 298, Boot, actual floor, NavMesh and PlayerView.CharacterController. Controller radius plus skin measured .495 m. Set initial pose and 3 m/s speed, supplied a gamepad direction after .35 s for the next .05 s step. No subsequent teleport, skill, dash or protection. The .4 s allowance includes delivery on the simulation boundary as in AR24. Real discrete acceleration moved .125 m in the first powered frame and .15 m per full frame. There is no extra free frame in the budget. The narrow lane additionally restricts the live delegate to east. The corner tests the outer NavMesh seam. A request at x=17.6 with this footprint failed the real adapter.

| Layout | Start | First impact, t=1.50 | Final | Minimum measured gap |
|---|---|---|---|---:|
| Centre with pause, Skills, tree, suspension, save hold | (0,0) | (3.275,0) | same | .280 |
| Wall | (17,0) | (17,3.275) | same | .280 |
| Corner, two coincident cues | (17,17) | (13.725,17) | same | .280 |
| One east lane plus denied summon and competing Pitcher | (0,0) | (3.275,0) | same | .280 |
| B at (.4,0) after .25 | (0,0) | (3.275,0) | (4.025,0) at 1.75 | .280, then .630 |

No presented explosion exists to judge here. Muted readability, filled circle, deadline and burst review remain with 23. The two-leg examples above are deterministic Core measurements.

## Body, shot and attack coverage

The regular roster uses Chaser (including Skitter, Leap and Shine), Bulwark, Lunger, Spitter and Shaman. The snapshot supplies each sensed body's real position. Reserve its authored radius × 1.1 as in ArenaSpawns, plus the hero radius, through both segments. This blocks an overlapping body even while rooted, stunned, slowed or guarded. Elite HP, native haste, direct Haste, aura and rage speed have no special geometric exemption. No credit for the possibility of a body moving away. Once its new position clears the sweep it can cease to block. Death takes it out of the census immediately. Missing appointed actors leave on ingest and repair as new rentals. Future physical occupants must pass the same footprint test.

* [EnemySystem](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) uses its existing movement gate, after movement modifiers. Expand the current body or commitment bound by the requested step length, in any direction, which also covers slides. Reject only a conflicting step, preserving facing. [RunTicker](../../../../Assets/_Project/Game/Composition/RunTicker.cs) checks again on flush. Already applied knockback contributes all outstanding travel, and a requested shove includes any movement since ingest. A committed leap or dash already reserved its full envelope and keeps flying. The controlled one-lane tests covered Frog, Scorpion, Pitcher, Bullfrog, Mossguard, Viper, Scorpling and Shaman. The simultaneous control effects and summons in these cases are isolated threats.
* Existing windups reserve full reach, including Skitter length plus half-width, the guard strike, the complete lunge and the possible Bullfrog landing disc at maximum range. This covers a landing on the actual body after a blocked flight. Ranged aim reserves every reachable landing, expanding by shot speed × remaining possible flight after windup, plus radius. A pending reflection, lane, shockwave, fissure or thorn vetoes admission conservatively. Expired commitments release their claim. An active displaced player and queued drift both fail. The external player drift producer, TornadoField, is excluded with Storm Caller before a Blast assignment. Boss holds are outside the eligible encounters. Optional player actions can spend the walk.
* [ProjectileSystem](../../../../Assets/_Project/Core/Combat/ProjectileSystem.cs) tests a hostile shot once at the target, XZ distance ≤ shot radius. Its tracer has no contact hit. Safety adds the player's .495 m and sweeps only the possible landing interval, split at a turn. For remaining combat delay d, use wave time plus [max(0, d/1.5 − .05), 2d + .05]. This brackets NextTime's .5–1.5 rate and the live snapshot step. Shots against enemies or a challenged pet cannot hit the hero. An ordinary dead and returned shooter leaves the released payload and timing intact. Native summon teardown keeps its own cancellation contract.
* With only +X open, radius .1 landing at x = 0 after .1 s blocked reaction. At x = 1.5 after .1 s it passed, at .93 s it blocked. At x = .1 after 1.45 s it passed. At x = 3.21 both 1.499 and 1.501 s blocked conservatively, 3 s passed. A tracer crossing a stationary player toward x = 5 passed. With both X directions open, all 64 shots at −2 after 1.1 s left +X. Moving just the last landing to +2 closed both. All 64 remained in flight. Two opposed landings plus two flanking bodies gave the same refusal in an X-only lane and the same open-floor route and candidate count in both enumeration orders.

### Future commitments

Each row starts with a controlled centre cue and a protected east exit unless specified. Positions are metres along X with z = 0. No rerouting of a committed attack. An alternative here is another legal action or placement. The protected walk itself stays reserved.

| Active / exit | New request | Conflict | Decision / alternative | Original kept | Recovery |
|---|---|---|---|---|---|
| 2 s / east | Frog −1.18, Scorpion −1.4, Mossguard −1.45 | melee envelope | wait before Windup, approach or stand | yes | no tell for first .5 s, then exactly one on eligibility |
| 2 s / east | Bullfrog −4, Panther −5 | leap or lane | wait before Crouch or Windup, including flank | yes | normal first tell resumes |
| 2 s / east | Pitcher −11 | Aim can reach walk | withhold Aim before tell | yes | acquires normally later |
| 1.5 s / east | Pitcher −13.9 | outside possible flight | allow Aim immediately | yes | one tell, corridor still clear |
| 1.5 s / east | hasted Frog, x = 3.21 + .495 + 1.1 × body radius + .001 | .1 s step could enter | zero displacement, x = 9 can move | yes | resumes away from corridor |
| 1.5 s / east | shove 2 m from 4.5 | reaches segment | refuse, 1 m from 9 allowed | yes | outstanding 2 m from 5 vetoed new cue until gone |
| 1.5 s / east | native summon at 2 | would block | refuse, −6 works | yes | normal spawning outside sweep |
| 3 s / east from 9.5 | new pad at 16 | 7.71 m walk crosses pad | use −16 if open, otherwise wait | yes | east-only pad warns and releases after expiry |
| 3 s / same | missing ordinal on alternative pad | return needs safe pad | normal repair and fresh physical ID | yes | one body, all five objective places retained |
| pad already warning at 16 | 3 s cue from 9.5 | east unavailable | select another heading for the cue | yes | pad opens once, ordinal 1 released on original 1 s timing |
| 6 s / W26 replay | finite child of ordinal 5 | test every candidate pad | child outside corridor | yes | child retains parent ID and logical place |

The longer frozen cues deliberately exercise reach beyond normal pad separation. A default 3.21 m escape from rest cannot reach a new pad at the ordinary 6 m minimum. [ArenaSpawns.Safe](../../../../Assets/_Project/Core/Director/ArenaSpawns.cs) also gates relocation and rewarning. An existing marker counts before admission. Its own normal displacement rules still apply. No new debt, pad, reroll or extra body. Reflection is checked before queuing the landing. The six combat cases above also ran in reverse order of commitment, opening the attack first. The circle lost admission, the existing timer continued and no second tell appeared.

## Composition, assignments and replay

[ModifierPressure](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) scans the whole schedule, including unreleased occupants. The shared copy limit is two. W16, weight 2, Frog and Scorpion at weight 100 each. One direct effect per appointment. No Blast with Hazard, bosses, forced displacement or the offensive group (Berserker, Commander, Enraged). Elite, marked and split-family members remain ineligible as direct sources. The single sustain quota and healer exclusion for Regeneration remain. Controlled W26 draws with two Blast assignments passed separately with Armored on Bullfrog, Haste on Pitcher, Shielded on Pitcher and Regeneration on Bullfrog. Ordinary bodies and native abilities continue to use their normal owners.

Production before and after has only Armored, Haste, Shielded, Regeneration, Berserker, Commander and Enraged enabled. The existing authoring guard rejects activation of Explosive. No new exclusions, chance bands, target weights, empty-pool fallback or draw order. Only the literal cap was shared and the existing frozen geometry predicate factored out. [G3-21](../21/Verification.md) covers the unchanged 128 production masks. Reran direct subsets, quotas, bands, ordering, switches, production draws, restore and dormant payloads. No RNG call in search or admission. Reverse circle order, equivalent threats, repeated queries, expiry, blocked pads, successful repair and opening restart preserve the tested cursor or match their reference.

Focused regressions included permanent armor break and death, positive movement ceiling and control, shield grant and shatter, healing delay and budget, deferred lethal and retirement, Commander movement and handoff, Enraged eligibility at 8 m, five gains, refresh at cap, 8 s expiry, repair, commitments and simultaneous order. A controlled request at the released Brood's position in the [W26 Normal opening](../21/Normal.json) left one stack on ordinal 9. This isolates ownership from composition. Enraged and Blast cannot be drawn together. The same opening restarted with its assignments and RNG and no reservations. Existing absent/Low/Mid/High presentation parity cases passed. No cue reader decides safety.

Arena historical v1 and v2 openings including zero assignments, all seven enabled payloads, dormant Blast and custom frozen values retain the existing disk and validation paths. No transient route, timer, spent bit or actor enters a save. Campaign has no Arena gates and retains the existing checkpoint and profile formats. The standalone preview can release an enemy before a session exists. Its optional binding lookup now tolerates that state. The view and all seven modifier cues are unchanged.

## Lifetime and cleanup

| Edge | Verification and outcome |
|---|---|
| Identity and invalid input | Wave plus logical ordinal within the current attempt. Stale wave → Inactive. Invalid ordinal, mismatched pose, invalid floor, missing clearance, NaN or infinite coordinates, invalid radii and durations fail closed. Resolve separately checks stale physical IDs and the death latch. The safety seam takes a logical request, never a rental notification. |
| Two identical cues | Reverse ordinals 2 then 1 gave 1 then 2 at impact. Request 3 returned Full without overwrite. Duplicate 2 refused even with another centre. Duplicate 1 remained refused after expiry. Ordinal 3 could reuse the slot immediately. |
| No valid step | Zero, negative and non-finite delta left both promises, departure and protected walk unchanged. Repeated corridor queries cannot restart reaction. |
| Due crossing | 60 Hz, 30 Hz, .125 s, irregular deltas around 1.5 s, and one 3 s step. Exactly due retires. Earlier of 1.5 and 1.75 retires first, second retains its deadline. Same step can drain both once. Last clears the walk. |
| Menu, Skills, tree, suspension, durable save | Real ticker holds after admission, during reaction, while walking, just before A, between impacts and one .05 s step before B. Time, pose, warning count and identity froze through the tested holds. Both impacts stayed on their simulation boundaries. No new AI or pad tick while stopped. |
| Death, return, reuse and missing body | Dead body excluded immediately. Fresh rental got a different ID. No inheritance or removal of the fixed cue. Repair keeps the logical ordinal. Repeated reports cannot pay twice. Finite child was admitted off the protected walk. |
| Last kill, Hunt marks and Survival timeout | Last hit alone left the slot intact until authoritative completion. Recovery cancelled all outstanding promises before survivor retirement. Rest and acknowledged successor had no old walk. |
| Defeat, simultaneous last kill, Finish, End | Defeat took priority. No remaining block. Repeated End and repeated wave clear were safe. No new XP, score, rewards, target count or damage path. |
| Retry, interruption, unload and disposal | Core interruption with a pending cue released the old state. W26 replay began empty. Existing PlayMode retry, unload, relaunch, recovery interruption and save-fault tests exercised scope teardown. ArenaFlow.Dispose and runtime retirement both clear the slots, walk, ordinal mask and due consumer. No actor, delayed callback or movement restriction survives. |

## Hazard regression

[ArenaStrike](../../../../Assets/_Project/Core/Combat/ArenaStrike.cs) is unchanged. First attempt at 1.5 s, unavailable retry after .25 s, .4 s reaction, walk capped at 3 m/s, warning 1.5 s, fade .5 s. A locked 2.5 × 10 m strip stays clamped to the ±18 m floor. Across depends on impact count and axis trial, testing positive then negative exit. A new danger may still withdraw this strip with a 1 s retry. This separate contract remains in [AR24–25](../../Arena-AR24-25-Verification.md#lock-and-damage-contract).

| ArenaFlowTests method | Passed | Preserved result |
|---|---:|---|
| CornerNeedsOnlyAWalk | 4 | walk from all four corners, no dash |
| CancelUnpaidStrikeOnLastKill | 1 | wave end retires the cue |
| FullVolleyRequiresAWalkableExit | 2 | accept the open side, reject closure |
| AvoidOneLandingAndRejectFourBlockedExits | 1 | axis and landing checks |
| StrikeIsOneLockedInclusiveLane | 4 | immutable strip and inclusive hit, 8 base damage |
| StrikeUsesCombatProtection | 3 | normal protection |
| FourImpactsAreSpacedAndStop | 1 | ≥6 s between impacts, maximum four |
| NoRouteNoStrikeAndNewDangerCancels | 1 | no route and later cancellation |

## Bounded work and capacity

One admission tries a still-valid unchanged departure first if a previous cue is in reaction. Then try stationary, 16 full-speed directions starting +X in 22.5° increments toward +Z, then the same at half speed. For distinct deadlines, try 8 first directions × 8 second directions, 45° apart, in that order. The first valid walk wins. A moving start permits only current velocity, straight or with one of eight turns. No graph, recursion, random samples or ongoing planner. No per-frame terrain probes when idle.

| Resource | Bound | Direct check or derivation |
|---|---|---|
| Fixed cues | 2 | One preallocated array. Each entry has 40 bytes of fields. A 64-bit mask covers 40 possible ordinals. |
| Walk | 1 value, ≤2 segments, ≤2 circle impact times | Three Vector3, six doubles, one float, 88 bytes of fields. Sizes exclude headers, layout padding and owner fields. Other threats use their own windows. |
| Appointments, terrain and actors | 40 appointments, 12 regular pads, 18 living, 64 snapshot/registry capacity | Existing markers, bodies and their commitments are scanned in place. No growing collection or cached body reference. |
| Shared rings | 52 prewarmed in Arena | 18 occupant cues including arriving bodies or leapers, 32 released projectiles, 2 detached warnings. Real pool checked in all five layouts. Rest previews are disjoint. No new visible effect. |
| Trials | 33 ordinary straight/stationary, 97 with turns, ≤98 with continuation | Up to two impact checks per trial. At most 1 + 34 + 128 = 163 ClearApproach calls including initial point and optional continuation. Static and threat vetoes precede segment queries. A recheck uses ≤2 segment queries. |
| Threat work | O(candidates × (appointments + registry + shots)) | ≤98 × (40 + 64 + 32) = 13,328 slot visits in production, ≤16,464 with the injected 64-shot store. Up to two swept segment tests per visited threat. Ground-system presence is checked once before search. |
| Warm Core | 128 measured iterations after warm-up, **0 managed bytes** | ExitWarmMaximum used 18 live Frog/Pitcher bodies and 64 hostile shots. Each loop requested a single cue then two, passed only at candidate 97, rechecked, expired 1.5 then 2.75, reused storage, blocked every second-cue candidate, preserved the first and cleared twice. AllocationAssert.None encloses the production operations. |
| Inactive | no search | Gate exits on absent Arena or zero count. Warm movement, combat, expiry and pool tests passed. No device throughput or Unity native-allocation inference from these Core results. |

## Impossible cases and rollout restriction

Reproduce with [ArenaFlowTests.Exits](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Exits.cs), Floor(), seed 9, Ranger. Unless overridden here the player starts at rest at (0,0), free control, 3 m/s, A at the player for 1.5 s, no B, bodies, shots or attacks. Available 3.30 m geometric, 3.21 m after ramp. Required separation strictly above 2.995 m per impact. Coordinates in XZ. These are deterministic arrangements injected into the real safety entry, independent of production draw eligibility.

| Arrangement | Budget and obstruction | Result and reason | Earlier prevention / consequence for 23 |
|---|---|---|---|
| 2.7 m/s, including 10% slow from 3 | 2.970 / 2.889 | physically too short even before ramp | protect speed and reachable positions before a lethal can occur. No reliance on a temporary boost |
| Zero speed or 2 s hold | 0 | physically trapped at centre. Holding .1 s also fails conservatively | exclude overlapping control before the event. Do not remove control early |
| Each (±17.49,±17.49), B = .98 × start, same due | only .015 m left toward either wall. Maximum B distance with ramp ≈2.883335 | impossible. Best axis grazes one wall while spending the remaining distance inward on the other | static assignment caps cannot prevent this. Protect relative positions before two deaths or keep disabled |
| X-only, A at (1,0), B at (−1,0) | needs >3.995 m, both single trials clear | physically incompatible, second trial refused in either order | preserve space on another axis before locking the lane. Do not drop either genuine death |
| East only, post (1.5,.495) | grazing post closes last passage | no admissible sweep. A living body at (1.6,0) also blocks until it actually clears | keep the last passage clear before occupancy. No assumption of later death |
| Landing on start at .1 s, radius .1 | player still reacting | unavoidable under the timing assumption | prevent the earlier shot commitment if necessary. A released shot must land normally |
| X-only, 63 landings at −2 and one at +2 at 1.1 s | both swept windows conflict | no certified walk. Conservative interval can exceed the physical hit time | preflight volleys. No projectile cancellation |
| Already signalled attacks from the six positions above, 2 s circle | 4.71 m after ramp, threatened origin or active lane | NoWalk or GroundAttack. Conservative full commitment bounds | protect before telegraph, never rewrite the tell |
| Still at centre after 1.25 s, B at (0,10) | at most .75 m by A | impossible after voluntary delay | prior A stays due, later cue cannot buy time |
| Drift, active dash, or current velocity above safety cap | no certified ordinary walk from this state | ForcedMotion or NoWalk. May have a solution outside the model | constrain earlier incompatible commitments. No reliance on a special move |

A refusal is a determination about a **trial before a promise**. It is never a cancellation policy. The search can miss a narrower direction, intermediate input, different braking instant or a route with more turns. Broad attack bounds, time brackets, a short hold and checking already traversed parts of the protected corridor can also reject feasible layouts. Accepted trajectories assume timely input and the stated static floor. The work gives no general pathfinding or arbitrary frame-latency guarantee.

**Hold rollout.** Composition excludes known pressure conflicts and the runtime protects accepted exits against subsequent decisions. Neither alone can guarantee a safe future lethal at any requested pose. A production integration must establish that protection before genuine deaths, including same-step batches, controls, corners and existing commitments. Reject any configuration where that cannot be demonstrated. Never suppress an unsafe genuine death, reattach a warning to a rental, move it, delay it or depend on HP. Retire only on impact or authoritative termination. Bind to the validated G3-13 death fact, retain raw base damage separately and respect the existing defeat and cancellation order.

For a repeatable hard walk use seed 298, the actual corner (17,17), two coincident cues, walk west, no movement ability. Repeat the one-lane conflict and the .25 s stagger with the same seed. The smallest practical Core margin sampled was .001 m at 2.8 m/s. The narrow elbow and the .75 s reversal stress two different deadlines. The four .98 corners, X-only opposition and reaction landing are negative controls. Live deaths, impact defenses and the muted visual pass belong to G3-23 and remain unstarted.

## Verification

Starting main and origin/main matched the revision above. A and B complete. Confirmed G3-13 through G3-21 in order at `eac418bd`, `5e61965b`, `58823da2`, `2ea472d5`, `1a9d507b`, `d0241f3c`, `6900b52f`, `fb727727` and `1d6036d9`. G3-22 was open with 13 and 14 satisfied.

No running Soulvail Editor or connected Unity MCP session at preflight. Used the project check and graphics-enabled local batchmode only with the project unlocked. [Filters.txt](Filters.txt) records submitted UTC, fresh XML start and end, exact expressions, counts, failures, selected fixtures, ArenaFlow methods, PlayMode names and measurements. Verified test-case count, filter membership and start after submission. Final runs below supersede overlapping development runs.

| Mode | Submitted / start / end UTC | Total / passed / failed / inconclusive / skipped | Why selected |
|---|---|---|---|
| EditMode | 13:00:54 / 13:02:06 / 13:03:48 | 1362 / 1362 / 0 / 0 / 0 | 449 ArenaFlow including 122 Exit and 17 Hazard. Also composition, authoring, disk, replay, state API, XP, AI, movement, commitments, control, projectiles, spawns and shared pool callers |
| PlayMode | 13:04:42 / 13:05:06 / 13:07:33 | 15 / 15 / 0 / 0 / 0 | Five gamepad walks, four combat/teardown cases, three menu/save cases, three hero warning/release cases |

Final Unity import and compilation succeeded. No C# warnings, compiler errors, unexpected test logs or failed cases in the final runs. No required check unavailable. No G3-11 sweep, eight-effect balance review, future boss/pair matrix, device profiling or new presentation review. Existing behavior and pooled capacity were checked through the affected fixtures. The 28 changed C# files passed `dotnet format whitespace --folder --verify-no-changes --include`. Reviewed the task diff and ran `git diff --check`. No ProjectSettings, package or historical evidence changes.

### Failures and corrections

* Initial compilation stopped on unsupported IsExternalInit in the new value record. Replaced with a readonly struct. First PlayMode compilation stopped at the ambiguous query keyword in a point expression. Used an explicit flat point. Neither attempt produced a test result.
* Initial ArenaFlow run had five failures. The near-threshold diagonal exposed rounding. Used double distance and a travel bound. The four .98 corner cases had incorrect success expectations. The independent wall bound above proves the rejection. Added nearby accepted .995 cases.
* The first single-lane walk expected a Pitcher at 11 m to remain blocked after its reachable window had shrunk. Placed it at 10 m, checked Approach through conflict and Aim on recovery.
* Twelve development Exit failures covered invalid synthetic pad coordinates, ordinary shot lifetime tested through summon teardown and an ambiguous Clear reflection lookup. Used the baked pads with clearance controls, a real ordinary shooter followed by rental reuse, and the exact zero-argument overload.
* Three standalone hero previews caught a pre-session null binding lookup. Guarded that optional read and retired logical appointments in fixture cleanup after physical despawn. The existing public-state contract test rejected exposing the live reservation owner. Restricted it to Core and exposed count and boolean queries. Preserved original assertions.
* The expanded EditMode run logged an unavailable Unity pipeline command `editor status` in four cases. Reran the same 1,362-case selection without code or expectation changes. All passed. Every failed case name is retained in the run record.

### Storage

Used isolated stores and the existing sheltered PlayMode journeys. Waited for writes including the accepted successor acknowledgement before teardown. Local save SHA-256 values matched before and after the final run.

| Slot | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| run.json | absent |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

No matching backup added or lost. No migration. G3-22 completes safety infrastructure only. 22/72, A 4/4, B 7/7, C 11/13. Seven of eight verified and enabled. Explosive disabled. G3-23 awaits a separate instruction. AR38–40 and owner G3 approval stay open. AR41–42 have not started.
