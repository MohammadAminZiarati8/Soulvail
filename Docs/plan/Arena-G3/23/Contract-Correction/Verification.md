# G3-23 · Walking safety contract correction

1 January 2027 · main · Unity 6000.3.23f1 on Windows · base `00a8f9e6e747849c6a2921ad1f5b921345eb916f` plus this change. [Checklist](../../../Arena-G3-Improvements.md) · [Decisions](../../../Arena-G3-Decisions.md) · [Safety matrix and controller measurements](Matrix.md) · [Exact filters and XML cases](Filters.txt)

**G3-23 remains open. Explosive stays disabled.** The owner approved the [scope correction](../Safety-Resolution/Feasibility.md#owner-decision). The old corner counterexamples now qualify where their bounds apply. The corrected reversal and matched Frog cases both have protected exits. A real late-clock Panther crossing still has only provisional protection, and some conservative rejections lack proof. Neither the decision nor a passing test for an expected rejection establishes release safety. No further owner ruling is needed.

The source tree for e4 and p5, excluding documentation, was `82f7cb5b2d504fc2540536e8ccc0f7dc022d1918`. The two subsequent EditMode test changes give tree `d3e68d4a69e78585b27a6e39f4275c27f3a05ccc` against the same base. Gameplay, data and PlayMode sources are identical across those trees.

## Previous and revised contract

| Question | Earlier acceptance reading | Approved contract applied here |
|---|---|---|
| Every genuine death | Arm and require no forced hit in all arrangements | Arm unconditionally in place. Find and defend a physically available ordinary walk. Demonstrable pre-existing impossibility can still cost HP. |
| Prior commitment | Any unavoidable incoming damage could defeat the whole test | Let an independently unavoidable attack resolve. Still protect the blast walk and check all other threats and movement consequences. No credit for immunity, defense or surviving the hit. |
| Multiple deaths | Common walk required even where physically impossible | Seek one trajectory through each original deadline whenever feasible. Keep the prior valid corridor if extension fails. No new reaction credit for A. |
| Responsibility | Inset and reaction hits both stopped rollout | Geometry, prior confinement, control, locked attacks or incompatible deadlines need independent evidence. Prevent new avoidable conflicts. The player chooses whether to follow the opportunity. |
| Geometry and timing | 1.5 s, .4 s reaction, 3 m/s ceiling, .495 m body, 2.5 m inclusive, 150% raw | Unchanged, including the distinction between avoiding damage and exceeding 2.995 m. Existing accepted frozen payloads remain authoritative. |

The original [G3-22](../../22/Verification.md), [implementation verification](../Verification.md), [presentation](../Presentation.md), [Pair opening](../Pair.json) and [safety investigation](../Safety-Resolution/Verification.md) remain historical evidence. The universal interpretation and the old refusal expectations expressly identified below are superseded. No numeric alternative was adopted.

## Implementation and safety invariant

1. **Commit before searching.** A genuine death owns exactly one immutable value by wave and ordinal. Neither failed admission, rental return nor future input can move it, alter its payload or reset its clock. At most two survive, ordered by impact then ordinal. Damage uses the stored raw contact value times its frozen factor through normal player defenses. Resolution, objective credit and authoritative wave cancellation are unchanged.
2. **Preserve a witness.** [ArenaWalk](../../../../../Assets/_Project/Core/Combat/ArenaWalk.cs) integrates the incoming velocity, response, braking or direct reversal, acceleration and a possible pivot before B. It checks each swept leg against bodies, terrain, pads, fixed impacts and locked strips. Native speed excess adds uncertainty to clearance instead of increasing the budget. A short hold may expire within reaction. Active forced movement cannot certify a walk.
3. **Search only on a changed promise or controlled request.** [ArenaExits](../../../../../Assets/_Project/Core/Combat/ArenaExits.cs) tries unchanged continuation where valid, coast, moving pivot, direct opposite stick, locked lane or melee flank as applicable, full and partial directions, then turns. A stationary miss also tries midpoints between sorted body tangents, bounded by 36 stack floats. No per-frame path search or new random draw. A failed trial changes no promises. A genuine failed extension reports the joint result separately from the prior live reservation.
4. **Separate prior strikes from future requests.** Earlier tells keep their target, timer and ordinary resolution. Read the actual shape and target where available. Account for the still-pending actor step during poison processing. Only a fixed response within the real hit shape qualifies for the independent-hit path, with movement-changing commitments kept separate. The damage system never consults that classification. Projectile landings retain their receiver and time. LaneSystem supplies the armed rectangle, while the dash body must also fit. Hazard keeps its original ground veto.
5. **Protect against later conflicts.** Existing step, movement flush, arrival, repair, summon, tell and shove checks use the live corridor until expiry. The isolated locked Panther case also protects its body passage so a new obstacle cannot redirect the dash across the walk. It releases when the commitment ends. The dead view vacates walking space while a blast is pending. Its damage collider already had separate death handling. Pool return restores the controller. Player movement, attacks, AI clocks, active dash and flight remain authoritative.

**Interpretation at runtime.** Accepted stores a positive witness. NoWalk describes bounded rejection only. ForcedMotion, Invalid and GroundAttack remain distinct. TimingUncertain keeps a nominal-clock corridor on genuine death when no earlier walk would be displaced. It cannot admit a controlled request. Physical impossibility, voluntary abandonment and the causal attribution of damage require evidence external to these return values. This avoids inferring a design exception from a finite set of directions.

## Remaining safety gate

The W26 control starts a Panther windup at (−5,0) on +X and kills #4 at O with the player stationary. Windup .90, length 12, half width .6. The prior global veto gave no route. The real controller cleared south at +.4 and took no damage. The first corrected replay still missed the route. With the locked passage and lane checks, the south walk is reserved, conflicting placements fail and the dash proceeds. The observed closest body separation was 2.233971.

The lane pays on an absolute float combat deadline. The warning uses double wave time. At about 323 combat seconds the allowed cumulative drift is about .32 s. The conservative lower bound takes the greater of remaining delay divided by 1.5 and remaining delay less possible clock lead, then subtracts one .05 s step. In this case it admits a strike as early as roughly +.56, when the continuous walk has moved only about .39. At nominal +.85 it has moved 1.26 and clears the required 1.095. One sampled frame sequence cannot rule out the wider bound. The trace is explicitly TimingUncertain. A previous valid path takes precedence over that provisional fallback.

**Smallest next correction.** Bound the remaining clock divergence from the actual step and release semantics at the locked lane, then verify both sides of the contact frame at early and late elapsed times while keeping the existing combat clock unchanged. Verify the same distinction for a B extension. Narrow the unresolved prior leap, active dash and volley envelopes against reachable traces. Check moving turns near walls and gaps after occupants move. The stationary body-gap search and finite pivot set cannot demonstrate completeness for these cases. No exemption for unresolved cases, no rollout, and no new design approval requested.

## Production composition and switches

| Check | Result |
|---|---|
| [Arena.asset](../../../../../Assets/_Project/Data/Modes/Arena.asset) and admission | Unchanged. Explosive disabled, first W16, weight 2, limit two, Frog and Scorpion at 100 each. All other rows unchanged. |
| 256 production masks | 128 without Explosive accepted, 128 enabling it rejected. No enabled production draw was made. |
| Copied catalog with test switches | 256 × W1–26 = 6,656 composed plans, seed 392. No early assignments, duplicate ordinal, excess copies, Hazard or offense overlap. W26 arrivals and random cursor checks retained. |
| Candidate draws only | Seed 5 W16 Normal #1 Scorpion. Seed 21 W21 Survival #1 Scorpion and #12 Frog. Seed 392 W26 Horde #4 Scorpion and #5 Frog. Seed 10 W28 Horde #8 Frog and #14 Scorpion. Compared with disabled controls. |
| Whole-plan restrictions | Forced displacement, bosses, Hazard and the offensive group excluded. Elite, marked and split-family direct sources excluded. One direct effect per appointment. Sustain, healer, offensive quotas and fallback recipe preserved. |
| Existing seven | Armored, Haste, Shielded, Regeneration, Berserker with Unyielding, Commander and Enraged pass their selected regression and compatibility checks. Frozen zero, seven and dormant assignments still load. |
| Hazard 17/17 | CornerNeedsOnlyAWalk 4, CancelUnpaidStrikeOnLastKill 1, FullVolleyRequiresAWalkableExit 2, AvoidOneLandingAndRejectFourBlockedExits 1, StrikeIsOneLockedInclusiveLane 4, StrikeUsesCombatProtection 3, FourImpactsAreSpacedAndStop 1, NoRouteNoStrikeAndNewDangerCancels 1. |

## Unity verification

The pinned tooling check found the required Editor. No ready project instance or Unity MCP route was available. Each graphics-enabled batch launch required an unlocked Soulvail project. D3D12 import and compilation ran locally. Selection includes both modes of walking and explosion tests, affected AI, combat and view callers, all seven modifiers, Hazard, composition, saves, Campaign, pools, real Arena controls and cancellation. The run deliberately excludes unrelated long suites, balance sweeps and device profiling.

| Run | UTC submission | XML start → end | Total / passed / failed / inconclusive / skipped |
|---|---|---|---|
| e1 focused EditMode | 17:26:03 | 17:26:48 → 17:26:52 | 240 / 231 / 9 / 0 / 0 |
| p1 focused PlayMode | 17:27:14 | 17:27:32 → 17:28:44 | 6 / 4 / 2 / 0 / 0 |
| p2 movement and chases | 17:33:02 | 17:33:19 → 17:35:43 | 11 / 10 / 1 / 0 / 0 |
| p3 occupancy and lunge investigation | 17:39:05 | 17:39:21 → 17:39:46 | 2 / 2 / 0 / 0 / 0 |
| e2 focused EditMode | 17:41:52 | 17:42:13 → 17:42:17 | 246 / 243 / 3 / 0 / 0 |
| p4 interaction controls | 17:43:24 | 17:43:43 → 17:44:36 | 5 / 5 / 0 / 0 / 0 |
| e3 focused EditMode | 17:46:25 | 17:46:43 → 17:46:47 | 252 / 252 / 0 / 0 / 0 |
| e4 widened EditMode | 17:47:56 | 17:48:41 → 17:49:48 | 1678 / 1677 / 1 / 0 / 0 |
| p5 final PlayMode | 17:50:11 | 17:50:26 → 18:01:01 | 49 / 49 / 0 / 0 / 0 |
| e5 final EditMode | 18:01:07 | 18:02:06 → 18:03:27 | 1679 / 1679 / 0 / 0 / 0 |

All timestamps 1 January 2027 UTC. The XML was checked against submission, filter, names, case count and outcomes, including the p2 XML recovered after the shell stopped reporting. [Filters.txt](Filters.txt) gives exact names for every failure. No interactive Console check was available.

The final runs exited 0. PlayMode includes 32 ExplosiveWalk layouts and five FixedExit controls. EditMode includes 124 Explosive and 129 Exit cases in ArenaFlowTests plus the direct test of the disabled controller, duplicate release and immediate reuse. No compiler diagnostics, shader errors, script exceptions or failed assertions appeared in the final batch logs. Licensing client token and entitlement lookups and a D3D12 info-queue query reported failures during successful initialization. The folder-mode dotnet format whitespace verification passed on all 16 changed C# files. Git whitespace checks passed.

### Corrections made during verification

- e1 identified obsolete rejection expectations. ExitHold now checks actual short expiry and retains the long-hold control. ExitLandingTime and the renamed ExplosiveProtectionKeepsPromises check the fixed early landing, brief hold and moving escape, with unchanged negative controls. ExplosiveCommittedFrog checks the south reservation through damage. The renamed ExplosiveMovingTowardDeathProtectsReversal verifies two candidates, the turning point, the original motor endpoint, protective refusal and subsequent release. ExitDistantAimAndExpiredLane and ExitPreserveCommitment distinguish remote or clear locked lanes from a blanket veto.
- p1 measured −1.930044 in both reversal layouts instead of −1.875. The controller on the fading owner could push the player after its damage collider had gone. Removing it from the walk and restoring it at rental return recovered the exact displacement.
- p2 reproduced a changed work count on NE #4, 34 with the added flank instead of 33. The final body-gap pass adds six more. The test checks 40 there, the finite bound elsewhere and retains geometry, damage, shot and timing checks. p3 exposed the prior lunge miss even though that diagnostic replay passed. p4 requires live provisional protection.
- e2 repeated a departure that had no earlier reaction benefit. Skip the redundant trial to restore the prior 97th-candidate case. Let the remote-lane trial expire before testing a new independent request. In the reverse-species test move the second staged rental from 1.5 to 1.75 to isolate order from an already committed Scorpion attack. Keep the prior-attack negative case separately.
- e4's stress arrangement returned 133 trials. The east body at 3.9 intruded on the already protected 3.21 corridor and was denied. Place the ring at 4.3, exclude unrelated arrivals during setup and assert every summon plus the full census.

## Capacity and warmed allocations

| Measured path | Bound, iterations and result |
|---|---|
| Logical appointments and physical occupants | 40 appointments. 18 total live, warned and reserved. 32 production projectiles. Two detached warnings with two same-step copies. |
| ExplosiveWarm | 16 other bodies, two lethals at ordinals 39/40, 32 hostile landings. 128 measured iterations after warmup, delivered and cancelled cycles. Including warmup, 258 accepted pairs and 258 burst events. |
| ExitWarmMaximum | 18 bodies, 64 synthetic hostile shots, success at 97, refusal, double clear and reuse over 128 measured repetitions. |
| ExitMovingPressureAndRecovery | 18 bodies, 32 hostile shots. 106 trials and 158 terrain callbacks at maximum in this setup. 129 refusals and 129 recoveries including warmup. Previous warning survives, accepted retry then releases at 1.5 and 1.75. |
| ExitBetweenOccupiedHeadings | 34 trials, two terrain callbacks including the initial point. Same result in either rental order. |
| ExitCrowdMaximum | 18 live bodies, prior departure, a remote lane and two distinct deadlines. 135 trials with only the initial terrain callback in this arrangement. All 129 extension attempts including warmup refused, earlier walk retained. |
| ExplosiveCapacityAndReuse | 64 measured iterations with 18 arrival rings, 32 attacks and two detached cues. Peak 52, all 52 returned, zero live. |

Zero warmed managed bytes detected for ExplosiveWarm, ExitWarmMaximum, ExitMovingPressureAndRecovery, ExitCrowdMaximum and ExplosiveCapacityAndReuse. The separate angular-gap and PlayMode samples are functional checks.

Prior search limits were 33 straight, 97 with turns and 98 with continuation. The moving bound is 1 coast + 8 earlier pivots + 1 reverse + 32 straight + 64 turning = 106. The stationary bound with two deadlines is 1 continuation + 1 rest + 1 lane + 32 straight + 64 turning + 36 body edges = 135. A single melee flank cannot coincide with two different deadlines. The extra work addresses demonstrated moving and angular misses. Terrain counts are calls through ClearApproach, including the initial point. Short-circuiting avoids a cast per rejected heading. These are Editor measurements using AllocationAssert.None for the warmed loops. They exclude import, setup, capture, first-use presentation and device frame cost.

## Save integrity

SaveShelter surrounded real-slot work. The last-kill case waits for the successor write acknowledgement. No transient path or blast state is serialized. Arena schema v2, v1, historical opening validation, round trip and Campaign resume, finish and profile checks are included.

| Original | SHA-256 before | After |
|---|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` | Identical |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` | Identical |
| run.json and slot backups | Absent | Absent |

Verified the retained images against their source bytes and checked the evidence links before cleanup. After confirming the task paths, inventory, closed handles, absent project lock, completed shelter restoration and original slot hashes, removed 293 files (47,018,161 bytes, 44.84 MiB) under Logs/G323Contract. Verified the directory was gone. The existing runner report and shared Unity caches remain in place.

## Gameplay and muted visual review

The PlayMode replay uses the real loader, simulated gamepad events, motor, PlayerView, CharacterController, arena terrain and approach checks, AI, death events and normal damage delivery. Setup details and synthetic restrictions are flagged in the [matrix](Matrix.md). The five chases used only movement input and automatic fire. The SE Scorpion died with the fourth shot at 10.15 and exploded at 11.65 in all three trials. NE Frog #5 measured .812457 at impact and 38.30 → 38.30 after earlier losses of 20 and 10. Its previous .840776 changed after removing corpse contact. NE Scorpion #4 measured 1.526011 and 118.30 → 106.30. The fixed-occupant bound in the matrix cannot establish what happens if a body vacates during the walk.

- [Moving at +.40](Moving-08.jpg) and [return at +1.45](Moving-29.jpg) show the player near the fading Scorpion and later clear on the left. The ring fills at the same world location, x=2.125. The controller started at x=.125 and reached −1.75, matching the original relative −1.875. The other living Frog keeps its own marker.
- [Committed lunge at +.85](Lunge.jpg) shows the horizontal attack through the fixed circle. The player has left the strip while the circle is still filling. The visual confirms overlap and timing on this replay. The clock uncertainty is recorded separately.
- Rechecked the alive icons, distinct staggered fills, first burst with the second still armed, coincident corner, 15-body crowd with four rings, cleanup and last-kill cancellation. The corner wall occludes part of the outer ring. The inward arc remains visible. Coincident circles read as one footprint. No stale bomb marker or post-clear blast observed. Reuse the [earlier matched views](../Presentation.md) for unchanged layouts. No audio or HUD changes.

The 23 logged PlayMode search samples gave 1 trial twice, 2 eleven times, 6 three times, 10 once, 33 three times, 34 once, 40 once and 47 once. These are selected layouts, with two searches on some staggered pairs. They give no estimate of production frequency.

## Status

The guard and production switches remain unchanged. The next eligible task is **G3-23**. Overall 22/72, Phase A 4/4, B 7/7, C 11/13. Seven of eight modifiers verified and enabled. No G3-24 work or later review started.
