# G3-23 · Safety matrix after the owner correction

1 January 2027 · [Decision and run record](Verification.md) · [Earlier analysis](../Safety-Resolution/Matrix.md) · [G3-22 controls](../../22/Verification.md) · [Original G3-23](../Verification.md)

**Reading the tables.** Fresh production selection excludes Explosive in every row. The real loader and combat path still accept historical assignments. I means input alone from [Pair](../Pair.json), W26 Horde, seed 392, Ranger. R means controlled replay from that opening, including repositioning or a lethal against a live rental. V uses a validated variation in memory. T means a controlled trial of the shared production code without a required Explosive draw. S marks synthetic geometry, stats, timing or load. Only I establishes natural occurrence of that exact history. A case can exercise real AI without establishing its frequency. Coordinates are XZ, O is the origin. Distances are metres and times seconds relative to death unless indicated.

A means Accepted, N means NoWalk, F means ForcedMotion, G means GroundAttack, U means TimingUncertain. A repeated letter means the same outcome before and after. An em dash marks no earlier measurement or no damage consumer in a trial. A is an available reservation under the implementation model. N by itself carries **no** impossibility or immunity credit. U preserves a provisional path and fails the rollout gate. No forced movement is supplied. A pass in the last column applies to the specific arrangement only.

## Solver results before and after

| Case | Previous | Revised | Independent check and scope |
|---|---|---|---|
| R, +3 approaching C=(2,0) | 1 coast, N | 2, A | Reversal after reaction. Both outgoing and returning segments block placement. The real walk clears 3.875. |
| R, partial +1.5 or native +3.2 approaching C | Coast only or overspeed veto | 2, A | Actual reversal clears at the cap on return. No bonus distance is credited. |
| T, eight Frog bodies surrounding O | 33 headings including rest miss by construction | 34, A in either order | Inflated .935 at 2.6 casts half-angle asin(.935/2.6) ≈21.08°. Spacing 45° starting at −11.25° leaves a gap centred at 11.25°. Every full fixed heading is blocked, half speed is too short. Measured end (3.148321,.626240). |
| R, #6 Frog already striking | N | A | Independent hit and blast separation checked separately. No reliance on defense. |
| R/T, released centre landing at +.10 | N | A | Entire landing interval within stationary response. Other incoming attacks still checked. |
| R/T, .1 motor hold | N | A | Hold expires inside reaction, no modification to the hold. Two seconds still fails at O. |
| T, remote lane and R, Panther at −5 | G | A remote, A short clock, U late clock | Full-width locked geometry, time bounds and body travel checked separately. |
| R, prior Pitcher at +10 | N | A | Remaining flight budget matters. The longer T request at −11 still rejects. |
| R/I, inset corners | N | N | Physical bounds below justify the stated exceptions. No gameplay changes to blast timing or damage. |

## Moving starts and reversal measurements

At +3 the .4 response spends 1.20. Opposite input uses MoveTowards at 3/.06 and reaches zero at +.46, x=1.29. The next .06 accelerates west. The continuous endpoint is 1.29 − 3 × (1.5 − .46 − .03) = −1.74. Release instead uses .08 to brake before a new direction. This distinguishes reversing from an instantaneous turn. The 50 ms motor integrates the new velocity each step. Input queued at +.35 is consumed for +.40, with the ingested controller pose one step behind. The motor stays player driven. Early p1 exposed a second physical blocker, the fading dead owner's CharacterController.

| Setup | Protected plan | Movement at deadline | Loss and result |
|---|---|---|---|
| R, +3, #4 at +2 | x=−1.74 | Δx=−1.875, separation 3.875 | 0. Core feedback and Unity agree. |
| R, +3, #4 at +2 and #5 at +3.2 | Same reversal for both | Δx=−1.875, distances 3.875 and 5.075 | 0. Both clear. |
| R, +1.5 | Coast then reverse | Δx=−2.600, distance 4.600 | 0. Partial stick before reaction. |
| R, Ranger +3.2 | Max credited 3, margin for overspeed | Δx=−1.800, distance 3.800 | 0. Return input targets 3. |
| T, Ranger 3.2, Beastmaster and Dervish 3.1 | x=−1.74 each | Motor feedback −1.800, −1.8375, −1.8375 | No damage consumer. Native speeds verified on all three, controller traces on Ranger. |
| R, stationary #4 plus #6 windup | z=−3.21 | z=−3.283334, distance 3.652435 | 10 from #6, 0 added by blast. |
| R, stationary #4 plus released landing | east 3.21 | x=3.275 | 1 from landing, 0 from blast. |
| R, stationary #4 plus Panther | south 3.21 provisional | z=−3.275, closest observed body 2.233971 | 0, including the lane. Timing uncertainty remains. |

## Existing commitments and prevention

| Commitment and reachability | Prior → revised protection | Consequence, measurement and remaining risk |
|---|---|---|
| R, ordinary Frog #6 at (−1.15,0), #4 death at (1.6,0) | N → A | Matched with and without Explosive. At +.10 stationary and in actual reach. Both lose 10. South survives, a summon there fails. A separate landing at (0,−1.75) around +1 rejects south and finds a joint alternative. Only 10 lost. |
| R/T, new or already told Frog −1.18, Scorpion −1.4 and Mossguard −1.45 | Future A → A, prior N → N at tell | New conflicts wait and resume. Locked melee reach, Skitter strip and bash facing are respected. Actual unavoidable contact needs the true shape inside fixed response, no unresolved shove or current stun. Early broad bounds may still reject an avoidable late strike. No exception inferred. |
| R/T, Bullfrog −4 | A → A before tell, N → N in crouch | Existing takeoff and landing stand. Radial body travel, possible short landing and impact still conservative. A missed joint route here remains unresolved. |
| R/T, Panther −5 on +X and live lane | G → A or U | Lane and body are separate hazards. A clear, single locked dash path is kept free of new movement, knockback and arrivals. The lane fires normally. Active dash, another conflicting flyer or obstruction can prevent certification. Already spent and remote lanes do not globally veto. |
| R/T, Pitcher Aim at +10, −11 or remote −13.9 | N → A at +10 in R, N → N at −11 for 2 s, remote A | Prior Aim ticks. Range, scatter and time to landing limit its threat. New conflicting Aim waits. Distant Aim proceeds. Tracking, future stuns and the conservative envelope leave uncertainty. |
| T/R, fixed hostile landing, shooter returned | Centre N → A, others unchanged | A tracer alone does no damage. East blocked for x=1.5 at .93 and x=3.21 at 1.499 or 1.501. Early distant and late harmless landings pass. Player shots and pet payloads stay separate. No hostile shot removed. |
| T/R S, 31 at −2 plus one at +2 on X, +1.1 | N → N, also 63+1 in test buffer | Time envelopes close both directions. No impossibility finding. Released damage stands. |
| T, Glassback, fan, support and special ground attacks | Global pending bolt veto → local landing check | Check queued bolt against the sweep, reject a new conflicting reflection before enqueue. Fan, native support, healing, summons, challenge targets and crowd control retain their own resolution. Shockwaves, fissures and thorns retain G. No general clearance claim for special encounters. |
| T/R, movement, knockback, prior shove, roots | Occupancy and pending distance retained | Count existing displacement, refuse conflicting new shoves, slides and movement flush. A committed dash or flight continues. A strike changing control cannot be discharged as harmless early contact. Ordinary future motion elsewhere continues. |
| R/T, future lethal arrow, next lethal poison pulse | A → A on protected examples | Guard the reaction point before decisions, re-evaluate after actual death. Nonlethal controls continue. No prediction of every future skill or damage combination. |
| T, six future attack classes | A → A | Ten .05 s steps without a conflicting tell, then a normal tell on recovery. Genuine-death trials also sample both sides of admission. No universal starvation claim. |

## Independent physical bounds

Use the [original derivation and full frame-rate controls](../Safety-Resolution/Geometry.md). For an inset stationary start, mirror both axes toward the occupied corner. Put (a,b)=P−C, h=17.505−17.49 and L=3×(1.5−.4)=3.30. Maximise the length of (a+u,b+v) over u²+v²≤L² and u,v≤h. On each wall the squared distance is convex. On the arc the unrestricted outward maximum violates the walls. Evaluate (h,h), (h,−√(L²−h²)) and its transpose. This relaxes acceleration and occupancy. Damage uses ≤2.5. Certification needs **strictly greater than 2.995**. Native movement beyond the cap never supplies the proof.

| Case | Independent bound | Approved treatment |
|---|---|---|
| R, NE #5 C=(15.99208,15.96641) | ≤2.36953 at cap | Damage unavoidable under the rule. Timed setup controlled. A native miss still lacks clearance. |
| I, SE #4 C=(15.90373,−15.94772) | ≈2.377714, even ≈2.438053 with h=.105 | Genuine automatic fourth shot at 10.15, due 11.65. Unavoidable under the rule. |
| I, NE #5 C=(17.01045,16.74025) | ≤2.92226 | Required clearance impossible. Does not prove a paid hit. |
| R S, A=P and B=.98P, four sign pairs | ≤2.972635 even at cruise, ≈2.883335 with ramp | No joint clearance. Actual radius may be cleared. |
| R/T S, X only at ±1 | Must reach beyond ±3.995 for both, ±3.5 even for damage | Impossible at 3.30. No such permanent tunnel asserted. |
| R S, A=−1 then B=4.5 on X after .10 | At A need x>1.995, at B x<1.505. Other branches out of range. Δx>.49 in .10 exceeds .30 | Joint clearance impossible. Keep A. A safe, B costs 12 when staying at A's endpoint. |
| S, zero speed or continuous hold past impact at O, or an occupied sole lane | No displacement or no connected route | Existing restriction only for its demonstrated duration. Re-evaluate shorter holds. |
| S, 2.7 maximum at O | ≤2.97 even without ramp | Clearance impossible. May leave gameplay radius. |

**NE #4 occupancy check.** Relative to P, the first three surrounding live centres are (−.698305,−2.199115), (−1.050510,−1.047186), (−1.700455,−.248285), with inflated radii .935, .935, 1.001. The first disc reaches the east wall across .713305, the last reaches the north wall across .263285. Adjacent gaps 1.20457 and 1.02989 are shorter than the radius sums. Join the centres and their wall projections, closing at (.015,.015). The segments are occupied and P is enclosed. All vertices lie within 1.996 of C=(−.33612,−1.44155) relative to P. Convexity bounds the entire pocket. This proves confinement with these occupants fixed. Movement can open a gap. The trace alone cannot certify confinement for the entire deadline, so this remains unresolved.

## Revised safety matrix

Rows below combine with the attack, movement and pair tables above and below. Distances without an HP entry in a T row are clearance checks only. An unresolved row cannot justify rollout.

| Arrangement and source | Before → after | Feasibility, observed movement and damage | Decision |
|---|---|---|---|
| R/T, centre, east, west, north, south, four corners | A → A | Centre and wall 3.275, coincident corner 3.275, no loss. Perimeter controller stops ±17.505 on axes, ±17.51818 diagonally. Four-sign .995 pairs safe. | Pass within bounds. |
| T/R, exact and nearby edges | A inside, Invalid outside, unchanged | 17.49 and 17.505 pass approach. 17.506 and 17.6 fail despite mesh samples. 2.5 inclusive costs 12. Outside 2.5 no blast debit. At 2.995 require movement, at 2.99501 rest suffices. | Overhang remains outside the certificate. |
| R, inset #5 | N → N | West 3 gives 2.340799 and 12. Partial on native 2.347131 and 12. Full 3.2 gives 2.510578 and 0. At 30/60 Hz west 2.494125/2.475399 and 12 each, shallow 2.502611/2.507267 and 0. | Proven cap exception. |
| I, SE #4, three chases | N → N | Full west 2.452659 and 12, north targeting 3 gives 2.355314 and 12, full north 2.514527 and 0. | Proven cap exception. |
| I, NE #5 then separate NE #4 replay | N → N | Automatic kills at 19.65 and 14.35. See final trace in [verification](Verification.md). Prior damage gives no safety credit. | #5 clearance impossible. #4 dynamic occupancy unresolved. |
| R/T S, east-only, post tangency and living body | A or N unchanged | Open lane walks 3.275 without loss. At (1.5,.495) tangent blocks, .496 clears. Body at (1.6,0) blocks until gone. | Existing obstruction only. New entry refused until expiry. |
| T/R S, spawn warning and pending repair | A → A | 3 s custom walk from x=9.5 avoids existing pad at 16 on its original timer. New pad uses −16 or waits, recovers and repairs with original identity, no RNG drift. | Pass. Ordinary pad floor 6 exceeds 3.21. |
| R/T S, zero through 2.7 and 10% slow on 3 | N → N | At 2.7 ramp 2.889. Exposed stationary replay loses 12. Temporary bonus excluded. | Proven clearance bound. Exact slow on Pair unestablished. |
| R/T S, 2.8, 3 and higher | A → A | 2.996 and 3.21 planned with 0 loss on endpoints. 2.7990654 fails, 2.7990656 passes. 4 still capped. | .001 margin at 2.8 is fragile. |
| R/T, short/long hold | N → A / N → N | .1 expires inside reaction. 2 s prevents movement. Outside blast stationary possible. Killshot can create a voluntary hold on another build. | Only demonstrated long confinement excepted. |
| T/R S, drift, active roll, roll cooling down | F → F, cooldown A → A | Queued and spent drift checked, normal walk resumes. Storm Caller excluded, regular schedule excludes boss control. No forced input or roll used. | Active forced motion gives no witness. Remaining ordinary budget after an expiring action unresolved. |
| V S, historical radius 2.8 at O | N → N | Accepted 1.5 s payload, requires >3.295. Continuous ramp 3.21 and measured 20 Hz model 3.275 insufficient. Standing loses 12. | No blanket impossibility claim across step alignments. |
| V/T, other historical geometry | Unchanged | Frozen 2 s / 2 m and percentage variants retain values. Copied .5 reaction and 2.5 cap give 3.675. Old cue cannot borrow the extra time. | Compatibility pass, no change to valid saves. |
| R, voluntary stay, return or wait to 1.25 | A then N unchanged on late wait | ≤.75 left after waiting. A hits for 12, remote B adds zero. Shield 5 leaves 7 in standing control. | Prior available route abandoned. Normal defenses only. |

## Simultaneous and staggered explosions

Each genuine pair retains both immutable promises with impact at its own start +1.5, unless the wave terminates. Earlier impact first, ordinal breaks ties. A test asking for a hypothetical exit alone cannot deal damage. Timing and actual HP trials are separated where indicated.

| Pair and source | Joint feasibility and result | Deadlines, protection and damage |
|---|---|---|
| R S, (0,0), (.001,0), (0,3.2), (±2.5), (±4), (0,6), (±1) along X | Open floor A → A in both death orders. Coincident, near, overlapping, tangent and separated. | Same protected walk for both orders. #4 then #5 bursts, 0 at shared endpoint. |
| V, Scorpion/Scorpion #4/#7, Frog/Frog #5/#6, both orders of #4/#5 | New A, O and z=1.75, simultaneous and .25 stagger | Eight combinations of order and time. Both bursts match warnings, stable ties and earlier deadline, 0 following route. |
| R, both at O with .0, 1/60, .1, .25, .5, .75, 1, 1.499, 1.5, 1.501 delays | T companion follows first walk, asks at current point, A → A at every offset | No second reaction for A. During reaction keep departure. At or after impact only B remains. R standing control gets both bursts and 12 total below .5, 24 otherwise. No route credit for blocked damage. |
| R, stagger after .25 | A → A, continue east | 2.95→4.45 and 3.20→4.70. x=3.275 then 4.025, 0. |
| R S, X only, reverse after .75 stagger | A → A, brake for A, reverse to clear B | 2.90→4.40 and 3.65→5.15. x=3.03125 then .95625, 0. First margin only .03625. T also tests a longer elbow. |
| R S, opposing ±1 on X, four .98 and .995 corner pairs | N → N for opposed and .98, A → A for .995 | Two bursts even without a joint walk. .98 standing loses 12, .995 at endpoint 0. See proof above. |
| R S, second death cannot extend A | New N with earlier A retained | B .10 later. A unchanged and still blocks conflicting summon until due. 0 at A then 12 at B. |
| R, two at O and x=1.35 | A → A north, player stays | Both inside, two normal attempts. Only first costs 12. |
| R, moving pair, prior bodies, tells or repair | See movement and commitment tables | Existing attack plus independent landing checked in a single death. No exhaustive cross-product of two deaths with all dynamic hazards. Conservative or incomplete searches remain open. |
