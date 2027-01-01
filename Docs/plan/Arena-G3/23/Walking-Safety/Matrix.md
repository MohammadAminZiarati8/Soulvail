# G3-23 walking safety on the W26 opening

[Run record](Verification.md) · [Earlier matrix and reachability](../Final-Safety/Matrix.md) · [Original reproduction](../Final-Safety/Verification.md) · [Frozen opening](../Pair.json)

## The crossing

Ranger, Horde, seed 392. The PlayMode fixture restores the accepted opening in sheltered storage, positions genuine rentals, suppresses unrelated automatic fire, uses the live kill path and drives the stick after putting the movement skill on cooldown. The player starts at (−3, 0) in XZ. The two Bullfrogs start 7.5 m either side and lock the player. A smaller moving Frog starts at (−6, .5). Scorpion #4 dies at the player. These are controlled placements using production controllers, attacks, damage and collisions. The exact synchronized poses are not claimed to come from an unassisted run.

The old passage check treated a third body on either approach as a veto. Retrying after Land left an interval in which the game could admit another conflict. A straight flight prediction also missed the observed .694 m diversion. The new [passage checks](../../../../../Assets/_Project/Core/Combat/ArenaExits.Passages.cs) preserve both commitments. The search tries the two normals of the line between the leapers, preferring the offset occupant's side. All candidates still face the blast, occupancy, terrain and attack checks. An obstructed approach can protect a departure provisionally. A trial requires positive clearance.

The first possible contact splits the swept approach. The remaining distance can be spent in any direction or end short. The disc at that contact and the approach capsule exclude new conflicts. Each ingested pose updates the remaining span, direction, outstanding displacement and live occupants before further admission. Only a previously intersecting rental can continue its ordinary motion inside the approach. Its permission expires on separation, removal or replacement. The walk itself, new commitments and shoves remain checked. No steering, invulnerability, damage reduction or change to flight time.

| 20 Hz observation | Before | Current |
|---|---|---|
| First decision at +.05 s | NoWalk, 35 candidates, no guard | LandingUncertain, 37 candidates, endpoint (−3, 3.21). Summon at P₀ + 2Z rejected. Both leap shoves and the occupant shove refused. |
| Steps 4, 8, 16, 20 | No guard | Guard on every pre-landing step. Both initial flight moves are .568 m. P.z = 1.175 at 16. Left body (−4.820607, −.656745) at 20. |
| Step 21 at 1.05 s | First guard | Same [landing](Landing.jpg). Left (−4.257347, −.694004), right (−3, 0), moving Frog (−4.394111, .255899). P.z = 1.925. Both true bite gaps 2.905186 and 1.925 exceed 1.6. Remaining route accepted. |
| Step 30 at 1.5 s | 3.275 m | Same 3.275 m before the view moves to 3.425. Required >2.995. No HP loss. The refused summon succeeds after expiration. |

The full response control holds through .400 before any stick input. The original reproduction includes the motor step ending at .400. In both runs movement is capped at 3 m/s. Only the ingested pose counts at payment. A conservative phase flag on a valid remaining path continues blocking conflicts until the last unflushed step is resolved.

| Variant | Bite gaps in metres | Ingested blast clearance in metres |
|---|---|---|
| Mirrored Frog | 2.905186 / 1.925, both lateral offsets inverted | 3.275 |
| Rotated axis (.8, .6) | 2.905185 / 1.925 | 3.275 |
| Hero +.15 after lock | 2.909 / 2.075 | 3.275 |
| 30 Hz | 2.904008 / 1.955556 | 3.255556 |
| Full .4 wait | 2.886290 / 1.775 | 3.125 |
| Added .95 and 1.15 s lobs | 2.905186 / 1.925, provisional through Land | 3.275 |
| Scorpion #4 then Frog #5 at +.25 | 2.905186 / 1.925 | 3.275 / 6.098774 |
| Same deaths after a full .4 wait | 2.886290 / 1.775 | 3.125 / 5.948830 |
| Death already in flight, P.z = 1.75, full .4 wait | 2.864332 / 1.75 | 3.125 |

For the second death, the solver can extend the unchanged straight leg through the later deadline after checking its new segment. The original departure, first payment, prior owners and outstanding contacts remain in force. A failed replacement leaves A alone. The tests check both warning records, the guarded end time, both payments and subsequent admission. The [earlier controls](../Final-Safety/Matrix.md#7-moving-starts-and-joint-routes) cover failed, simultaneous and staggered alternatives.

At the full wait the model after Land has 2.975 along the guarded heading one step before A and 3.125 at A, including with B. In the flight variant, both bites miss at +.45 before the first powered flush. The recheck keeps the north heading. From that snapshot, the model has 2.91 and 3.06 respectively. In both situations a geometric acceptance still carries TimingUncertain. The earlier guard survives. The strict replay measures the true ingested 3.125 at A.

## Displacement, history, shots and terrain

**Displacement.** The current residual shove inflates the approach. During crouch the path converges back on the locked target. In air it follows the actual remaining direction. A blocked slide can stop early. An outgoing route can stay guarded while the slide consumes a flight step. No landing is inferred from the nominal knockback endpoint.

In target-shove and target-shove-block, the same nominal 1 m push yields launch x = −9.68 and −8.9635 respectively at +.55 s. Both land at −3, gap 1.925. When the push and takeoff share the first .05 s step, launch x = −9.013333, landing x = −4.869334 at +.55, gap 2.294334. Each blocks a new summon and shove from step 1, retains the guard, clears by 3.275 m with zero loss and permits the summon afterward.

**Saved geometry.** The fixture changes the frozen effects in an isolated copy and loads through validation. The separate 2.8 m/s speed tests keep their original meaning. At a 1.5 s deadline a walk from rest can have a continuous ramp estimate of 3.21 and a cruise ceiling of 3.30. The guard can use that outer envelope to prevent new interference. It never certifies a trial or supplies damage credit.

| Fixture | First powered interval | Last flushed position available to payment | Criterion |
|---|---|---|---|
| saved-cross, radius 2.80 | .385–.435, first .125 | 3.272 at 1.484, 3.314 at 1.498 | >3.295, assisted by the frame straddling .4. Excluded as a full-reaction witness. |
| saved-full, radius 2.80 | .400–.450, first .125 | 3.272 at 1.499 | <3.295 despite missing damage. The 3.422 flush on payment is too late. |
| saved-late, radius 2.77, clock 65536 | .400–.450, first .125 | 3.272 at 1.499 | >3.265 under the full reaction. |

All three keep the guard and original deadline across pause and resume. For the strict from-rest 3 m/s motor with no drift, even ideal cruise after .4 covers only 3.30 m. Acceleration costs at least .025 m in the rectangular motor steps. Consider the first step taking total powered time to at least .01 s. With prior duration s < .01 and step d in [.01 − s, .05], the loss is at least s(3 − 50s) + d(3 − 50(s + d)). This is concave in d. At either endpoint the minimum over s is at least .025. Thus even allowing the entire last interval gives at most 3.275 m before numerical roundoff. This bound applies to the stated motor, centre and initial velocity only. It cannot excuse a search failure with a different starting pose or incoming motion.

**Overlapping projectiles.** The conservative float contact windows from the [clock analysis](../Remaining-Safety/Clock.md) still govern admission. For a shot crossing that window the solver can guard a departure or an actual turn with nominal point clearance. Distinct projectile IDs survive buffer compaction. Only observations before defenses can clear them. Any hit prevents promotion. The controlled 2- and 32-shot cases include a hit and misses. A locked approach and two unresolved shots can coexist through the first landing. No shot is removed or retimed by this work.

The real Thorn Pitcher fan and Jackal release four lobs after a stun delay. At .8497925 s the hero centre is .425, lead 3.425. With a decoy both locks use .5. The guarded turn follows west for the hero and obliquely for the decoy. In p8 at payment the true distances are 4.325 and 3.096. Two of four impacts remain after the blast. All four finish and none hit. In p9 the incoming input persists for a full .4 and the last prepayment flush is at 1.499. The gaps are 4.173 and 3.093. All four shots have landed at the payment step with zero contacts in both runs. [Decoy and incoming shots](Fan.jpg).

**Wall passage.** The changed watch can follow the same incoming velocity through a bend and transfer to the next occupant. It keeps original response, pivot and impact times. A changed input invalidates that rebase. The tangent at wall contact uses a provisional envelope. A failed joint check retains the earlier reservation.

At C = (17.4, 17.4) the earlier voluntary diagonal reaches only 2.932866 despite zero loss. Taking the tangent instead gives 3.027101. In slide-pair a nearby moving Frog and a second death at (17, 14) at +.45 leave the same first outcome. B clears at 5.309312. Its original deadline survives the overhang and A's expiration. The [wall view](Wall.jpg) shows the two hazards on the controller skin. In slide-full, changing stick only after .400 and flushing at 1.499 yields 3.015886 and 5.306349. The first margin is only .020886 m. These are measured opportunities at these input phases.

The EditMode bend control releases two different occupants in order. With the second Frog at 15.8, a padded melee interval reaches the path. The solver protects a retreat outside true reach and waits for the real contact. The two configurations preserve the response and reach a guarded turn through bounded rechecks.

## Scope of the evidence

The p8 negative controls reproduced the original NE #4 result of 1.526011 and 12 damage, NE #5 at .812457 during defense, capped SE #4 at 2.355314 and 12 and inset #5 at 2.340799 and 12. The earlier independent bounds on the respective capped walks are 2.930, 2.92226, 2.438053 and 2.36953 m. All are below 2.995. No damage credit comes from the earlier defense.

The tests use the status meanings in the [previous verification](../Final-Safety/Verification.md). A provisional route actually excludes future conflicts. It cannot certify a contact in advance. NoWalk remains inconclusive. The [independent wall and commitment bounds](../Final-Safety/Matrix.md) and [corner analysis](../Safety-Resolution/Feasibility.md) apply to the same unchanged controls and collision geometry. The historical negative controls include voluntary exposure, already unavoidable attacks and mutually incompatible deadlines. No new exception is drawn from a failed search, a last render pose or zero damage. The fixtures do not exhaust arbitrary terrain, clock histories or player inputs.
