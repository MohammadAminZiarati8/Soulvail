# G3-23 · Explosive · 1 January 2027

**Blocked.** Base `3dde6e9896d2b620585d2be84c65cc86dbe67596` on main plus this change. Unity 6000.3.23f1 on Windows. The seven verified rows remain enabled. Explosive stays disabled in the asset and rejected by validation. G3-23 remains next at 22/72, A 4/4, B 7/7, C 11/13. No later review or acceptance is implied.

## Reproduce the blocker

Use [Pair.json](Pair.json), the [PlayMode layouts](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Explosive.cs) and [EditMode cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Explosive.cs). [Filters, exact UTC windows and measured traces](Filters.txt) and [muted images](Presentation.md) accompany this report. Dates and coordinates below use the wave clock and XZ metres unless labelled otherwise.

* W26 Horde, seed 392, Ranger, 32 appointments. The real selector ran against a copy with all switches open. The resulting v2 opening was loaded by the regular save adapter. Today the live seven-switch draw cannot originate this assignment. A valid accepted opening can replay it. The tests control initial positions and wounds. They do not measure naturally occurring frequency.
* In `inset` and `native`, spend the roll before the trial. Place the player at (17.49,17.49), #5 Frog at (15.22,15.22), leave it 1 HP and restore the weapon's normal rate. Let targeting, enemy movement, projectile collision and lethal damage run. The player stands still for the allowed reaction then holds west. The blast remains due even on NoWalk.
* A separate commitment failure needs no wall. In `ExplosiveCommittedFrog` the real #6 Frog at (−1.15,0) has spent .30 of its .40 s windup when #4 Scorpion dies at (1.6,0). At 3.2 m/s, the 10 damage lands .10 s later inside the .40 s reaction interval. The fixed explosion survives and can subsequently miss. The response allowance makes the prior hit unavoidable. The player can still avoid the blast itself.
* Earlier decisions can withhold some new tells. They cannot retract a previous commitment, predict arbitrary direct lethals or constrain future player positions. A general release would need a demonstrated pre-death invariant for **every** accepted opening, including free movement into corners, control loss and two successive kills. A narrow next decision is whether encounter design may reserve separation from corners and restrict conflicting windups **before** a body can be killed, including during player movement. No such restriction is assumed here. A faster search alone cannot supply missing distance. No skipped, moved, delayed or weakened blast, artificial immunity, automatic input or change to accepted recipes.

## Ownership and step order

1. [RunSession](../../../../Assets/_Project/Core/Run/RunSession.cs) validates the step, ingests the snapshot and uses [ArenaFlow](../../../../Assets/_Project/Core/Run/ArenaFlow.cs)'s existing double wave time. EnterFrame advances [ArenaExits](../../../../Assets/_Project/Core/Combat/ArenaExits.cs), removes expired protection, queues due values in deadline then ordinal order and publishes progress for the others. The float run time still governs normal defenses.
2. On the genuine alive-to-dead edge the existing [EnemySystem](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) fact now includes immutable `victim.Spec.ContactDamage`. [ArenaEnemyRuntime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) checks the active physical binding, wave, ID, ordinal and dead state before release. For a bound Friendly or Pet kill on Explosive, the same synchronous latch that owns Rally banks the warning immediately, including a late cone or a death before pause. The normal death queue, ownership, XP, objective and kill effects continue independently. Cleanup, a returned body, a summon or an unborn appointment has no qualifying death. A deferred Berserker lethal is still pending until its genuine resolution. One direct assignment excludes Berserker on an Explosive body.
3. Two value slots, a spent-ordinal bitset and two bounded due copies live in the attempt's wave runtime. Only wave, ordinal, position, radius, raw damage, frozen factor and absolute times survive. No actor, view, collider, asset or mutable stat is retained. The initial cue is synchronous with the promise. Impossible data fails explicitly. A safety refusal never retracts it. A duplicate after release cannot re-enter the binding. The spent bit also outlasts impact.
4. After poison and before behaviour decisions, then again after the ordinary death drain, evaluate changed promises together using the [G3-22 search](../22/Verification.md). A waiting player can keep an unchanged original departure. New input must respect the later reaction and remaining original deadlines. A failed joint search retains any earlier unexpired walk. No manufactured route protects a refused first request. The controlled ReserveExit seam still refuses unsafe trials before acceptance.
5. Existing hostile hits and objective credit resolve first. On the first step reaching the deadline, completed objectives and a dead player cancel outstanding impacts. Otherwise each due value emits one progress-1 burst, including misses and blocks, then tests the current snapshot point and passes raw × factor to `PlayerCombat.ApplyDamage`. A lethal first blast ends eligibility for the second. Normal death, recovery, retirement and Direct follow. Retirement clears pending, due, clock, protection, predicted contact, spent bits, markers and pooled rings, including any cosmetic tail on a terminal frame.

## Raw damage

[ArenaBalance](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) validates warning 1.5–60 s, radius .01–18 m, percentage >0 through 150, reaction .4–60 s and walk ceiling .01–3 m/s, with a strict distance budget. New draws convert percentage to a multiplier once. The [frozen plan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) supplies duration, radius and multiplier. Replay uses current valid reaction and walk limits. The actual motor can provide less. Neither Hazard nor a boss pair supplies any of these values.

| Enemy | Wave and setup | Raw | Scaled contact | Other outgoing change | Frozen % | Expected | Actual | Result |
|---|---|---:|---:|---|---:|---:|---:|---|
| enemy.scorpion #1 | W16 Normal seed 2 | 8 | 9.2 | mutable base 91, then reused at 99 | 150 | 12 | 12 | pass |
| enemy.scorpion #1 | W26 Normal seed 0 | 8 | 10 | same | 150 | 12 | 12 | pass |
| enemy.scorpion #1 | W51 Normal seed 0 | 8 | 10.4 | same at growth ceiling | 150 | 12 | 12 | pass |
| enemy.scorpion #4 | W26 seed 392 | 8 | 10 | none | 150 | 12 | 12 | pass |
| enemy.frog #5 | W26 seed 392 | 8 | 10 | none | 150 | 12 | 12 | pass |
| enemy.scorpion #4 | W26 custom | 8 | 10 | 2 s, 2 m | 125 / 118.75 | 10 / 9.5 | 10 / 9.5 | pass |
| enemy.frog #38 | W26 isolated | 8 | 10 | Commander +25%, attack 12.5 | 150 | 12 | 12 | pass |
| enemy.frog #38 | W26 isolated | 8 | 10 | two Enraged stacks, attack 12 | 150 | 12 | 12 | pass |
| enemy.frog #38 | W26 isolated | 8 | 10 | Berserker active, attack 13 | 150 | 12 | 12 | pass |
| enemy.scorpion #38 | W26 replacement spec | 10 | 12.5 | synthetic raw | 150 | 15 | 15 | pass |

The growth fixtures assign an eligible body in a controlled opening. Each returns the source immediately, reuses the same agent with a fresh ID, mutates its stat and confirms one kill. The last four rows measure CommitContact and feed the genuine death fact directly to the detached consumer in isolation. No illegal double assignment is accepted. Berserker first held the lethal, with zero facts until expiry. Contact composition remains intact. No integer rounding. A zero raw product is inert through normal Health. Invalid factors and non-finite products are rejected. Zero is not a live eligible authored example.

## Impact geometry

The visual quad is 5 m across, the danger test uses double-precision squared XZ distance ≤6.25, and conservative travel requires **strictly more than 2.995 m**. The live controller's radius plus skin measured .495 m, used once for clearance. The source at Y=7 and player at Y=−6 exercise vertical independence.

| Offset or transition | Expected and observed HP loss |
|---|---|
| Centre, (2.4999998,0), (2.5,0), (0,−2.5), (1.5,2) | 12 each |
| (2.5000002,0), (0,2.50001), (−1.50001,−2) | 0 each |
| Leave to x=5, return just inside before due, move after due | 12 once |
| Leave before due, return to centre after due | 0 with no retry |
| Coincident, .001 apart, overlapping, tangent at ±2.5, separated at ±4, only one covering start | both values survive, same walk and ordinal impact order under reversed deaths, audited endpoints miss |
| Invalid request geometry | G3-22 invalid trial checks still pass. Non-finite real source is a contract error. Non-finite player cannot pass containment. No legitimate scene supplied a malformed pose. |

## Defense interactions

| Condition at impact | Observed |
|---|---|
| Bare Ranger | 12 HP |
| Granted shield 5 / 12 / 17 | 7 / 0 / 0 HP, 0 / 0 / 5 left |
| Steady Aim full, .25 guard | 9 HP |
| Roll active or previous hit .125 s ago | 0, one burst, no retry |
| Previous hit exactly .5 s ago | 12, protection expired |
| Ordinary hostile landing in this step | 1 from landing, burst blocked |
| Dead before due / lethal blast at 5 HP | no burst / single burst and ordinary defeat |
| Two simultaneous eligible hits | two bursts, 12 total via ordinary post-hit immunity |
| Staggered | 12 total below .5 s, 24 at .5 s or later when crossed in different steps |

The blast has one target. No enemy query, blast knockback, recursive kill or extra kill credit. Bond and Wind barriers, roll guard, normal mitigation and established mounted redirect remain on the existing damage path. Their shared suites are regression coverage. No new direct pet, minion or enemy damage. Minions use the same Friendly ApplyDamage door exercised here. The ownership fixture also uses hero weapon, actual projectile, guard pierce, pet-origin hit, execute, poison and overkill. Shield depletion and invulnerable hits do not arm. Repeated lethal calls, a repeated notification after release and stale notification after physical reuse yield one fact, one credit and one burst. Full pet/minion AI playthroughs and every individual skill animation were outside these focused cases.

## Warning and impact timing

| Input | Observation |
|---|---|
| Death at t0 | cue at progress 0, no damage, position copied before release |
| 60 / 30 Hz, .125 / .001 s | first impact on steps 90 / 45 / 12 / 1500 |
| .75 + .74999 + .00002 s | last sample before deadline clean, next sample one impact |
| 1.5 or 3 s step | once at crossing, no substep retry |
| 0, negative, NaN, +infinity dt | ignored, original deadline intact |
| Starts at 2²⁶ and +.125 s, next sample +2 s | detached clock deadlines +1.5 and +1.625 retained, #5 then #4, one HP debit via immunity |
| Second death at 0, 1/60, .1, .25, .5, .75, 1, 1.499, 1.5, 1.501 s | original intervals retained, two bursts, two credits. At equal due time lower ordinal first |
| Live .05 s steps | initial full footprint, progress n/30 through frame 29, transition on 30. A .25 s stagger resolves B on 35, .75 s on 45. Float run-time display can differ by sub-ms from the absolute wave clock. |
| Pause and resume | menu, Skills, tree, application pause callback and durable hold immediately after death. Additional pauses at +.30, .80, 1.45, 1.55, 1.70 s. Frozen pose, time, cue progress and reservations across holds. No catch-up, extra walk, repeated impact or clock restart. Editor callbacks simulate suspension. |

## Joint warnings and measured walking

At the default cap, 1.5 − .4 = 1.1 s, giving 3.30 m and .305 m margin before acceleration. Core integrates the .06 s ramp, leaving 3.21 and .215. Unity sampled .125 m in the first powered frame then .15 m per full frame. The snapshot reports the previous controller move. It measured 3.275 and .280. At 2.8 the Core endpoint was 2.996, margin .001. The nominal threshold 2.995 / 1.07 is excluded. Float inputs 2.799065 and 2.7990654 failed, 2.7990656 passed with 2.99500012. Resting 4 still plans at 3. No borrowed temporary bonuses.

W26 seed 392 unless indicated. A is #4 enemy.scorpion and B #5 enemy.frog. Default origin O=(0,0). Death occurs by genuine guard-piercing lethal against the selected live rental except for the automatic Ranger rows. Positions are controlled only before each trial. The actual CharacterController, collision, nav clearance, motor, gamepad, snapshot and impact consumer run throughout. The roll was spent before setup, on cooldown at death. No extra protection, special move or teleport during the walk. Standard walks queue input at +.35 for +.40, 50 ms steps. HP before is 168.3.

| Layout | Start, centres | Death → due | Protected route | Measured at impact, conservative margin | HP after |
|---|---|---|---|---|---:|
| Centre | O, A=O | 2.90 → 4.40 | east 3.21 | (3.275,0), +.280 | 168.3 |
| Wall | (17,0), A there | 2.90 → 4.40 | north 3.21 | (17,3.275), +.280 | 168.3 |
| Corner | (17,17), A=B there | 2.90 → 4.40 | west to x=13.79 | (13.725,17), +.280 twice | 168.3 |
| Only lane | O, A=O | 2.90 → 4.40 | east only, 3.21 | (3.275,0), +.280 with Pitcher and denied summon | 168.3 |
| Stagger | O, A=O, B=(−.102875,1.485025) | 2.95 → 4.45, 3.20 → 4.70 | continue east to 3.96 | x=3.275 then 4.025, +.280 / +1.392 | 168.3 twice |
| Reversal | O, A=O, B=(4.269543,−.273306) | 2.90 → 4.40, 3.65 → 5.15 | X only, brake at A then reverse, planned 3.155 → .995 | x=3.03125 then .95625, +.03625 / +.32955 | 168.3 twice |
| Stand inside two | O, A=O, B=(1.35,0) | 2.90 → 4.40 | north available, declined | O, both hit tests true | 156.3 after each |
| Shield 5 | O, A=O | 2.90 → 4.40 | east available, declined | O | 161.3 |
| Inset, 3 m/s | (17.49,17.49), B=(15.99208,15.96641) | 4.25 → 5.75 | NoWalk, tried west | (14.215,17.49), distance 2.340799, −.65420 | 156.3 |
| Native, unmodified 3.2 | same | 4.25 → 5.75 | NoWalk, tried west | (13.99667,17.49), distance 2.510578, −.48442 | 168.3 |

The one-lane and reversal setups intersect real approach checks with a stricter axis constraint. This models a controlled passage. The regular floor is open. On reversal, x was 1.025 at +.75, 2.075 at +1.10. Release queued at +1.35, west queued at +1.50. At +1.75 x=2.45625, safely returning through expired A. The measured first margin was smaller than the continuous witness because the motor brakes in discrete frames. Holding east would enter B. Core independently samples witness paths. Only the Unity rows above are measured controller walks. Seed 298 reruns the original W1 controlled geometry without an Explosive draw.

### Geometric counterexample

Apply the existing ±17.505 centre bounds to the inset test. Let (u,v) be travel from P, (a,b)=P−B=(1.49792,1.52359), h=.015. Even with instant acceleration the player has u²+v² ≤ L², u,v ≤ h. Maximise (a+u)²+(b+v)². On the circular arc this maximises au+bv, whose unrestricted maximum lies beyond both walls. The remaining arc has its maximum at an endpoint. On either straight edge the quadratic is convex. Thus check (h,h), (h,−√(L²−h²)) and (−√(L²−h²),h). For L=3.30 the maximum distance is **2.36953 m or less**, inside the actual 2.5 m footprint. This bound even ignores enemies and acceleration. At the native 3.2 speed L=3.52 gives at most **2.54086 m**, still short of required conservative clearance. Native actually avoided damage by .01058 m. This distinction is why NoWalk alone is insufficient to infer an unavoidable hit. The impossibility proof assumes the approved arena bounds, reaction and walking cap. The exact 3 m/s fixture uses the approved cap as a controlled speed. Natural occurrence of this exact speed is unproven.

## Impossible-case register

“Replay” below means a state exercised from a valid opening with controlled geometry. The live draw gate excludes **every** new Explosive assignment today. Production reachability refers to the remaining composition and mechanics if that gate alone were opened. No frequency or natural occurrence is inferred from fixture positions. All genuine deaths keep both their original cues and their damage attempt unless the wave terminates.

| Situation | Physical meaning and reachability | Prevention, outcome and release consequence |
|---|---|---|
| Centre at 2.7, including synthetic 10% slow on 3 | 2.97 even without ramp, 2.889 with it. Clearance impossible, actual miss may be possible. Speed injection in replay, natural source here unproven | NoWalk, stationary control loses 12. Cannot assume a buff. Blocks a general guarantee |
| Zero speed or 2 s hold | truly trapped at centre. Injected control in replay. No proof this exact long hold occurs naturally | 12 when staying, exclude overlapping control in advance or hold release |
| .1 s hold, expiring bonus | conservative refusal, actual motion may recover. Controlled G3-22 and death trials | early control awareness required. Never clear a hold or count expiring speed |
| All four signs at (±17.49,±17.49), A there, B=.98 P | G3-22 maximum ramp separation ≈2.883335 from B. Conservative requirement impossible. Near-coincident bodies artificially arranged in replay | NoWalk at all four .98 corners, both promises retained. .995 succeeds in all four, walk audited and damage avoided. No proof of natural pair occupancy |
| Inset single, as above | admissible separated body, actual automatic shot, actual native replay and controlled cap | limits arise before AI can choose a replacement lane. Blocks release even without a second death |
| X only, ±1 | each alone escapable. Needs >3.995 to clear both along X. Synthetic restriction on replay | preserve another axis before locking passage. Both impacts occur even when no joint walk exists |
| East only, tangent post at (1.5,.495) | synthetic swept obstacle, no clearance. Regular floor lacks this post. A body can also occupy a lane | prevent future entry, cannot remove current obstruction |
| Hostile landing on O at +.1 | fixed shot already committed during reaction. Controlled release, timing plausible, exact seed occurrence unproven | projectile lands normally. Later block by immunity gives no safety credit |
| X only volley, 31 at −2, one at +2 at +1.1 | injected 32 live shots, plus historical 64 test. Conservative time brackets close both. Natural saturation unproven | NoWalk. No cancellation. Earlier admission needed |
| Already signalled melee, guard, strip, ranged, leap or lunge | ordinary native actions, controlled positions. Six preserved commitment trials. #6 reaction hit reproduced on legal W26 | timer continues. Existing broad bounds may over-reject. Predictable new conflicts constrained, already locked impact still possible |
| Wait 1.25 s at O | voluntary abandonment of a valid route. Only .75 m geometric travel left to A | B cannot buy time. Keep A, ordinary damage. Distinct from a forced failure |
| Drift, live dash, above-cap moving 3.2 | ForcedMotion / NoWalk. Ordinary movement and optional roll available. Storm Caller displacement excluded by schedule, synthetic drift still exercised | no ordinary witness claimed. Preserve input and commitments |
| B during reaction, near A, at A or after A | controlled genuine kills at listed offsets. Continued path can work. A late new direction cannot retroactively help | deadlines and damage order verified. No universal shared path |
| B requires turn | constrained X passage in replay. Physically achieved for one stagger | real reversal above, limited margin. No extrapolation to all angles or frame rates |

## Attack and spawn protection

| Stage | Evidence | Constraint and recovery |
|---|---|---|
| Before encounter | draw and saved schedule checks | reject unsafe combinations up front, no change to accepted prices, timing or appointments |
| Before new tell | ExplosiveEarlierAdmission, ExplosiveNextPulse | only while bound Explosive actors exist, predict first player projectile contact for this sweep and the next possible poison pulse against current HP near the player. Reserve the reaction point before AI. Lethal arrow or pending lethal pulse prevents a new Frog windup, nonlethal shot control and weak or expired poison allow it. The actual damage pass remains authoritative |
| After a lethal | ExplosiveCommittedFrog, BeforeAndAfterTell, ExitPreserveCommitment | leave the earlier timer and telegraph alone. Prior impacts and flight continue. An unprotected promise stays due |
| Future attacks | G3-22 refusal and recovery plus genuine death cases | Frog −1.18, Scorpion −1.4, Mossguard −1.45, Bullfrog −4, Panther −5, Pitcher +10. On prior commitment five cases returned NoWalk, Panther returned GroundAttack. Conservative attack bounds before Windup, Crouch or Aim. Harmless distant Aim allowed. Real Pitcher at +10 waits then recovers |
| Occupancy | ExitLivingAndReturned, ExitMovingAndShove, ExitIngestsOutstandingKnockback | include inflated body size and outstanding shove. Test steps and new shoves before entry. Existing dash and flight remain committed. Distant movement proceeds. Native and direct Haste, Elite size, guards, control, Commander and Enraged movement use existing coverage, offensive combinations only in isolation |
| Released projectiles | ExitLandingTime, ExitVolley, ExitStaticAndParallelShots, ExplosiveRefusalKeepsPromises | retain flight and time bounds. The reaction hit and full closing volley refuse protection. No projectile removed |
| Native summon | preflight and active walk, actual PlayMode lane | deny x=2, allow a safe remote body. Core x=2 succeeds again after expiry |
| Pad / repair | ExitPadsAndRepair, ExitExistingPadKeepsTime, ArenaSpawnsTests | existing pad at 16 keeps identity and time. Longer custom trial from x=9.5 can choose −16 or wait. Repair, relocation and finite children use established legal pads. The default 3.21 m path is shorter than new-pad separation |

The early prediction is deliberately local. It does not certify future lethal combinations, hits through multiple targets, arbitrary skill release, future velocity, defense changes or a clear route. It may conservatively suppress a tell for a potential hit that ultimately fails. It never vetoes the lethal itself. Ordinary enemy updates proceed. The six attack classes and longer-pad controls complement the shield, guard, movement and native ability suites. No universal starvation or geometry proof follows from these examples.

## Cleanup

| Edge | Evidence and result |
|---|---|
| Genuine death, physical return, immediate reuse | detached centre and deadline survive. In `stay` the same Scorpion view is rebound to a new summon ID without the bomb, both original warnings remain. EditMode also changes stats on the reused agent |
| Damage refused or absorbed, shield or armor break, pending lethal | no death cue on status change. Deferred resolution belongs to Berserker. No legal double assignment |
| Duplicate, stale, wrong wave, missing live body | binding and live-state checks, repair preserves logical ordinal and new rental. One real credit. Plain despawn, retired survivor, native summon removal and unspawned appointment lack a qualifying fact |
| Ordinary, blocked or dodged impact | remove exactly once. Cosmetic fade only, no second damage check or stale refusal |
| Two deadlines | first retirement leaves B. Equal deadlines drain in stable order. No accumulated tail beyond two wave assignments |
| Last required death, including same-step due | ordinary credit reaches completion first. W26 last #4 cue 12.55 → 14.05 cancelled by rest at next step. No additional damage or burst, W27 starts clean after write acknowledgement |
| Hunt, Survival | W26 seeds 14 (marks 2,5) and 3. Pending effect cancelled at objective completion. Counts +3 and +1 respectively, no survivor deaths |
| Simultaneous success and defeat | lethal hostile hit wins ordinary defeat. Due explosion cancelled, ordinary objective/defeat ordering intact |
| Lethal blast / earlier defeat | standard defeat once / no after-death blast |
| Finish, End twice, interrupted restart | zero old reservations, walk, cue or blocker. Replay starts from accepted totals and RNG, ordinal may trigger afresh |
| Scope disposal, unload, retry | live pending unload and defeat return all rings. Recovery unload and retry/save faults rerun through existing PlayMode coverage. Retry coverage uses the shared scene path with live production switches |

## Production composition and switches

| Input | Observation |
|---|---|
| Unchanged Arena.asset and validation | Armored, Haste, Shielded, Regeneration, Berserker, Commander, Enraged on. Explosive off. No authoring, Inspector or activation guard bypass in runtime |
| Production validation, all 256 masks | 128 without Explosive accepted, 128 enabling it rejected. Separate copied selector exercises all 256 masks over W1–26 with seed 392, 6,656 plans, no early copy, no duplicate ordinal, ≤2 per wave |
| Selector constraints | W16 first, weight 2, Frog and Scorpion weight 100 each. One direct effect per body. No Elite, marked, boss or split-family source, Hazard, Storm Caller displacement or Berserker/Commander/Enraged coexistence. One sustain, one offense, Regeneration/healer exclusion, chance bands, ordinal order and empty-pool fallback unchanged |
| Candidate seed 5 W16 Normal | #1 Scorpion |
| Candidate seed 21 W21 Survival | #1 Scorpion, #12 Frog |
| Candidate seed 392 W26 Horde | #4 Scorpion, #5 Frog beside #1 Armored, Elites and ordinary appointments |
| Candidate seed 10 W28 Horde | #8 Frog, #14 Scorpion |
| Disabled controls | no Explosive assignment. Each of the four copied draws matches the same-seed recipe including roles, Elite flags, prices, XP, objective and all random streams. Each chosen source costs 4. W26 saved arrivals and assignments match the candidate. Existing Blast coexistence covers legal Armored, Haste, Shielded and Regeneration arrangements |

The controlled draw uses the existing tests' WithTestModifiers catalog copy. The accepted [opening](Pair.json) is replayed through the real loader with the draw gate shut. Unlike a seed-only draw, the run used to reach this save already advanced other streams. Compare the Spawn cursor there and all cursors between like-for-like draws and between replay traces. No new RNG source. Absent cue bindings and Low/Mid/High presentation targets (30/60/60) gave the same death, warning, payload, deadline, protection, blocking, burst, HP, XP, totals, remaining enemies and random trace. This establishes presentation parity for the sampled Editor traces.

Arena schema v2, explicit v1, historical zero and seven-effect snapshots, old dormant payloads, custom frozen values, current fresh draws and rest admission retain their existing formats. No transient route or pending damage is saved. Campaign v8 resume, finish and profile v6 coverage included. No historical JSON changed. All seven modifier groups and their compatibility cases passed, including Unyielding, Commander handoff and Enraged 8 m eligibility, stack cap refresh, expiry, repair, movement and committed attacks.

### Hazard

ArenaStrike is unchanged. All 17 original cases passed again. CornerNeedsOnlyAWalk 4, CancelUnpaidStrikeOnLastKill 1, FullVolleyRequiresAWalkableExit 2, AvoidOneLandingAndRejectFourBlockedExits 1, StrikeIsOneLockedInclusiveLane 4, StrikeUsesCombatProtection 3, FourImpactsAreSpacedAndStop 1, NoRouteNoStrikeAndNewDangerCancels 1. Its retry and cancellation rules are separate.

## Worst-case capacity and warmed allocations

| Layer | Bound and measured work | Result |
|---|---|---|
| Logical / physical | 40 appointments. Existing combined 18 live, warned and reserved limit. 32 production projectiles. No change to attack storage | Blast has two value slots independent of arrival places, two same-step copies and one spent bit per ordinal |
| ExplosiveWarm | 16 other bodies and two dying bodies, ordinals 39/40, 32 active hostile landings in the larger test buffer. 128 measured iterations each doing one delivered and one cancelled cycle after warmup | 0 warmed managed bytes via AllocationAssert.None. 258 accepted pairs and 258 burst events including warmup. Real rental, cue bind/release, lethal, protection, progress, impact and retirement inside loop |
| ExitWarmMaximum | unchanged 18 bodies and 64 hostile shots, 128 iterations through worst bounded search, refusal and reuse | 0 warmed managed bytes |
| ExplosiveCapacityAndReuse | 64 measured iterations. 18 arrival rings + 32 attack rentals + two detached. Progress, A converts to flash beside B, Step then double retirement | peak 52, 52 returned, 0 live, 0 warmed managed bytes. A third simultaneous detached visual would exceed the two-assignment rule |
| Presentation | real step-by-step 52-ring census. One 896² RGBA32 procedural atlas on first eligible wave per scope, no mipmaps, discard CPU copy, destroy on disposal | 3,211,264 texel bytes before driver overhead. View property block and sorting restored on pool return. No new prefab, package, audio or permanent HUD |

Warmed scopes exclude first import, atlas creation, Editor capture, assertions and test setup. No claim for phone performance, first-use cost, all renderer tiers on physical devices or arbitrary step latencies. The safety counterexamples alone are sufficient to keep this card open. No pressure sweep, integrated balance, device profiling, path review or boss matrix was run.

## Final verification and integrity

| Graphics-enabled batch | UTC submission | XML start → end | Total / passed / failed / inconclusive / skipped |
|---|---|---|---|
| e8 EditMode | 16:04:39 | 16:05:21 → 16:06:23 | 1628 / 1628 / 0 / 0 / 0 |
| p5 PlayMode | 15:55:49 | 15:56:06 → 16:02:38 | 30 / 30 / 0 / 0 / 0 |
| p6 PlayMode additional crowd | 16:03:23 | 16:03:38 → 16:03:52 | 1 / 1 / 0 / 0 / 0 |

All times 1 January 2027. The 115 EditMode cases with Explosive method names and 14 PlayMode layouts are included in these counts. The second PlayMode selection is disjoint. The later edit concerned only the competing Pitcher setup in EditMode. [Exact filters and corrections](Filters.txt) include intermediate failures. The gated negative controls assert the unsafe results. A green run does not mean rollout passed.

The project was unlocked and no ready Editor was attached. Pinned tooling check, Unity import and compilation ran locally. Final batch logs exited 0 without C# diagnostics, script exceptions or shader errors. Unity licensing entitlement lookup messages also appeared during successful imports. No interactive Console session. Checked dotnet format whitespace in folder verification mode for the changed C# files and git diff --check. No ProjectSettings change.

Real-slot runs use SaveShelter. Waited for the successor write before leaving the last-kill fixture. Campaign bytes compared in scene. Original files before and after the final runs were compared with SHA-256.

| File | Both readings |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json and backup files | absent before and after |

**Decision.** Keep the production gate closed. The enforced walking guarantee fails even in the single-corner replay. The existing commitment example separately fails the safe reaction requirement. Resolving both without restricting input, weakening the damage contract or retracting a committed action remains open in G3-23.
