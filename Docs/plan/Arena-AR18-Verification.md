# AR18 · Hero continuity at Arena openings

## Ownership inventory

The opening follows the final unpaused rest step. An ordinary rest lasts 2.5 seconds and a living boss clear heals once before six seconds of rest. Death wins before recovery. No dead hero has a playable opening. Permanent stats come from the character, level growth, original loadout, explicit path and ordered ranks. New ranks can improve an ability during its cooldown. Keep committed deadlines and cast-time parameters where a later purchase could change them.

| Owner | Persisted authority and constraints | Derived, retired or presentation state |
|---|---|---|
| ArenaBuild, LevelTracker, SkillTree, LevelUpFlow | AR17 clocks, pose, walk velocity, HP, native shield, level, fractional XP, points, ordered ranks, path and six Manual slots. Bank plus ranks equals level minus one. | Caps, growth, damage, passives, max HP, active registration and Auto complement rebuild once. All three native shield caps are zero. |
| Health, PlayerCombat | Hit protection deadline. Swap barrier amount up to the owned fraction of max HP and expiry. | External immunity follows movement. Break and expiry remove the source. Poison, delayed shove, charge hit reports, cone, target focus and incoming attacks belong to the old world. |
| ChargeSkill, PlayerMotor, ChargeMotion | Spent count, next sequential refill, active interval, direction, distance, trail, Second Wind guard and remaining controller travel. Separate walk inertia from Glide and Ride. | Capacity and speed derive from ranks. Rebuild guard, protection and stop-on-exit. Buffered presses are commands, discarded on both sides. No hostile throw or residual drift survives a full rest. |
| Weapon, FocusTracker, Targeter | Swing deadline, stationary time and selection cadence. | Derive Focus level. Retire held target, incomplete draw and attack work without refund. Read standing and fire eligibility from the next facts. |
| SkillRunner, TimedEffects, StatusBoard | Per-equipped-active cooldown, shared Auto gap. Timed owners below keep absolute expiry against SimulatedClock. | Register once, restore source identities and status displays. No cast, payment or ready event. No Veilrot. |
| Volley, SteadyAim, HitAndRun | Ordinary shots, standing stacks, moving distance buckets and previous sample, speed deadline. | Ready follows purchased threshold, guard follows stacks. Volley burst is synchronous. Discard requested shot and delayed enemy-bound Echo work. |
| PlayerCombat, ShadeSystem, StormRunHandler | Echo cycle, decoy deadline, bounded ordered shades with kind, position, damage, lifetime and shot deadline. Storm Run expiry. | Rebuild decoy lure and recharge modifier. Clear arrows, Mark, Killshot, Whirlwind, traps and hostile zones. No targets survive. |
| PetSystem, PetAgent, PackFormation | Original arrival bearing, last formation heading and player sample, ordered lead, followers and Boar with stable IDs, position, facing, HP, heel recovery, fallen rescue fraction, bite cadence and counters, Frenzy per standing animal, swap leap and immunity. | Derive count, archetypes, shared growth and maxima before HP. Healing integrates dt at heel. Rescue advances only in radius or via head start. No independent down clock. Retire quarry, hunters, globs and Maul lock. Pounce and Apex entry finish before admission. |
| BondState, RideState | Last Stand uses, retreat, immunity, Challenge mitigation, Apex cast rank and expiry, mount phase and dash phase/cooldown. | Deep Bond and base form follow ranks. Rebuild transformation modifiers without healing or jumping. Expiry or fall dismounts. No taunted target survives. |
| HawkSystem, AxeSystem, Splitter, BattleRhythm, WhirlingAxesHandler, AxeStormHandler | Hawk orbit, lifetime and dive cadence. Pair counter, kill stacks and expiry, spin phase and hit schedule, Storm expiry. | Cancel dive, Hurl and ordinary flights at clear. Recall silently, retain pair progress. Derive axes in hand after reserving a live spin. No catch or launch. |
| DervishFlow, PerfectRhythm, WindBarrier, DancingOrbit | Points below threshold or Trance releases remaining, next stroke, stacks and grace/decay, undepleted wind grant and expiry, orbit geometry, hit and elapsed phase. | Trance is release-counted. No passive Flow decay. Drop crescents, Finale, Cuts, Fan echo, target wind-ups and orbit contacts. Preserve Crosswind cooldown. |
| Unity | Resolve final poses and outstanding controller travel. | Rebuild visuals from owners. Never persist scene, collider, subscription, animation, pool, targeting or navigation handles. |
| Other content | No Relic slots, pet shield, independent timed healing cast, permanent shield grant or alternate class mechanics on these seven paths. | Oathbound shield and healing zones, other heroes, B07b, mid-wave world replay and interrupted rests are outside this contract. |

### Wire field index

Read the scalar groups below alongside the inventory. Coordinates expand to x/z for unit directions and x/y/z for world samples. Each active, companion and shade group repeats in owner order. The same Health field belongs to its enclosing player or pet. Header and source tokens include the exact content ID. Conditional fields occur only when their parent state requires them.

| Owner | Keys in boundary.carry |
|---|---|
| HeroCarry | hero.&lt;character ID&gt;, path.&lt;path ID or empty&gt; |
| BondState | stands, retreat, apex, formExpiry, challenge, challengeExpiry |
| HawkSystem | hawk, dive, circle, hawkPose |
| PetSystem | packOrigin, packSample, formation, leadFacing, swapLeap, swapProtection, landing, leapSample, leapFrom, pack, Hound / PackHound / Boar (ID), pet, petHp, fallen, heel, rescue, bite, bites, frenzy, bonus |
| RideState | ride, dashReady, dash, rideVelocity |
| BattleRhythm | rhythm, rhythmExpiry |
| ChargeSkill | spent, refill, travel, protection, guard, controller, destination, heading, swap |
| DancingOrbit | orbit, blades, radius, life, age, angle, hit, centre |
| DervishFlow | flow, trance, stroke |
| FocusTracker | stationary |
| Health | hitProtection |
| HitAndRun | sample, speed, buckets, move, metres |
| PerfectRhythm | perfect, grace, decay |
| PlayerCombat | echo, decoyReady, bondShield, bondExpiry |
| PlayerMotor | rideSample, dashVelocity |
| ShadeSystem | shades, kind, fade, arrow, power, shade |
| SkillRunner | cast, &lt;equipped active ID&gt; |
| Splitter | pairs |
| SteadyAim | steady |
| Targeter | selection |
| Volley | volley |
| Weapon | swing |
| WindBarrier | windShield, windExpiry |
| AxeStorm | axeStorm |
| StormRun | stormRun |
| WhirlingAxes | whirl, pulses, spin |

## Production contract

**Capture order.** The same AR17 recorder remains attached to the accepted attempt. Combat resolves deaths, XP and score. On a living clear the session retires the outgoing world and completes the wave, applies the boss heal where due and composes the next plan with all its draws. The Rest revision records that preview as the ordered predecessor. Rest permits purchases and normal simulation. On its last step the director admits that plan with reached credit. There is still no new warning, target, hostile, Auto opportunity or new-wave movement command. After applying that frame's intents, RunTicker samples controller travel, pet positions and the lead's leap interpolation, then passes resolved player XZ to the save writer. Core freezes the shared build, clock, plan and hero owners once. The existing pending value is reused while waiting for acknowledgement. The preceding preview never becomes an extra playable wave.

**World boundary.** RunSession.RetireArenaWorld is shared by the continuous and replay routes. Enemies and their Mark stacks, shots, zones, traps, hazards, target locks and pending target-dependent damage do not cross it. This includes the Hawk's dive target and the victim of a delayed arrow. The hit cadence of a still living source survives. Retired axe flights already return to inventory by this rule. Neither reconstruction nor presentation awards a hit. Unaccepted presses die at admission on both routes. A move already accepted on the last rest frame retains charge cost, direction, immunity and outstanding travel. An actual controller sample can be ahead of the Core end clock by the slice already applied. Store both clocks. Restored walking never incorporates the Ride dash sample. The Hound reuses the saved takeoff, landing and elapsed arc time.

**Storage.** ArenaBuild adds an immutable ordered copy of at most 256 named numeric fields to v1. The wire representation is `boundary.carry`. Each row has an explicit name (1–128 characters) and a finite number. Names are schema tokens, never member names selected through reflection. Timers preserve their owner's precision, including double orbit age and float absolute deadlines. Zero denotes an inactive deadline. The shared Auto gap has a separate inactive marker of −1. Each owner traverses its fields in the same order during capture and reconstruction. Header tokens bind the hero and path, active keys follow registration order and variable sections carry counts or activation flags. Repeated keys are legal inside declared groups such as companions. A missing, extra, reordered, mistyped or out-of-range field fails the traversal. Matching includes every field. The reader resolves the actual owned effect and old cast rank where relevant. Hawk, Storm Run, Axe Storm and Apex must still be cooling down and cannot outlive the committed cooldown. It never imports arbitrary stat modifiers or serialized type names.

**Compatibility.** Keep rules revision 1. Prepared and pristine wave-1 snapshots have no preceding combat state and use the original initial resources. An absent carry is equivalent to empty only for that playable opening. Prior v1 later openings lack enough information to infer charge spend, companions and deadlines. The structural reader can inspect those records, but private admission rejects them before scene reservation. PendingRun reports an invalid slot requiring recovery and leaves all files intact. Structural, unsupported-version, torn, staged, stale or foreign-slot failures still use the existing reader and writer rules. Neither a fresh roll nor a substitute hero is a recovery action. Rest and terminal records are not playable openings. No Campaign v8 or profile format changes. No change to public entry, Resume, Test Start, Descent or the acknowledgement protocol.

**Restore order.**

1. Boot reads independent saves. PendingRun checks the bound lineage, attempt and current slot. RunInstaller probes the actual RunSession on private RNG streams with a private event hub before it reserves a launch. Invalid carry can touch only unpublished owners. The production scope uses the saved seed and all five cursors.
2. Resolve immutable content and the frozen opening. Construct the player, motor, gear, health, pets, handlers and simulated clock. Use saved time for pet placement and all deadlines. Attach the status owners before applying ranks. Restore level, precise XP and bank, then growth, tree eligibility, explicit path, ordered purchases and original equipment. Verify active order and the six Manual slots. Auto is their complement.
3. Check caps and apply actual player HP and native shield. No supported temporary effect changes the player's HP cap. Restore position and combat facts, skill gates, movement, health protection, target cadence, Focus and weapon. Restore the applicable hero owners in the inventory above. Use the existing timed-effect registry and source identities without invoking cast handlers. Shield pools receive only unconsumed grants. Status labels are rebuilt from remaining time and stack count. Original HUD post order and transient damage flashes are cosmetic. Install Apex without its growth heal before applying current Hound HP. Rebuild the legal pack before assigning saved IDs, vitals, rescue, buffs and poses. Reconcile motor samples last.
4. Restore the encounter and check RNG again. Publish the completed state, RunStarted and StageArrived. Opening-specific view binding replaces fresh pet initialization. ArenaPetBound, ArenaShadeBound and ArenaHeroBound bind life bars, rescue, leap, frenzy, form, charge, active indicators and existing pooled effects. These messages supply view data without publishing PetSpawned, ShadeAppeared, DecoySpawned, StormRunChanged, ShieldGranted, HoundFormChanged, ChargeStarted or SkillCast. The replay fixtures listen before startup. Pose and controller continuation finish synchronously before a playable tick. Do not emit a cast, summon command, hit, heal, payment or charge spend for presentation.
5. The accepted opening already owns this revision. Starting the ticker again cannot request another capture. Paused comparisons run before any gameplay opportunity. Resume drives the first legal warning and first attacks normally. Disposal releases the old run hub and the views' subscriptions. Only the next real boundary can produce the next snapshot.

Deadline tests use simulated time exclusively. Readiness starts at the deadline. Hit guards and timed buffs end there. Sequential movement refill commits the next deadline, including when Storm Run changes the rate. Orbit, Whirl and Ride retain elapsed phase or remaining motion separately. Flow advances once per qualifying basic release. Its threshold immediately becomes Trance. Trance has no expiry clock and consumes releases even if they miss. A saved last release therefore expires on the next release, never by idling through a rest. Rescue is proximity-driven. An already fallen animal can remain down indefinitely away from its owner.

## Reproducing the Editor comparison

Use Unity 6000.3.23f1 on this checkout with enough free space for the importer and logs. Back up the entire save inventory independently. The tests use SaveShelter before entering Play. In the Editor Test Runner, run the PlayMode fixture `Soulvail.Tests.PlayMode.ArenaOpeningTests` without pass variables for a single-session review with fresh Boot and Run scopes. The existing G1 review remains separate. Public Arena entry and public Resume stay disabled.

For a real restart, close the project first and verify there is no Unity process or project lock. From the project root in PowerShell, use fresh disposable directories and run these two commands sequentially. Check each resulting XML and the shelter before continuing. Never put the fixture directory inside live saves.

```powershell
$review = Join-Path $env:TEMP ([guid]::NewGuid().ToString('N'))
$env:AR17_DIR = Join-Path $review 'fixtures'
$env:SOULVAIL_CAPTURE = Join-Path $review 'captures'
New-Item -ItemType Directory -Path $env:AR17_DIR, $env:SOULVAIL_CAPTURE
$env:SOULVAIL_AR17_PASS = 'write'
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaOpeningTests
$env:SOULVAIL_AR17_PASS = 'read'
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaOpeningTests
Remove-Item Env:SOULVAIL_AR17_PASS, Env:AR17_DIR, Env:SOULVAIL_CAPTURE
```

The same writer, LocalJsonSaveStore, Boot, PendingRun, launch checks, installer, ticker, views and AR09 floor are used on both routes. Pausing on ArenaWaveStarted permits inspection at the acknowledged opening before any warning. The second process reads the fixture files. For every opening it then discards the scene and recreates Boot and Run a second time without replacing the live files in between. The second load checks for accumulated changes after gameplay. A duplicate ticker Start, file comparisons, fresh deserialization, hub disposal and the next legal inputs exercise lifecycle boundaries. No frame-by-frame save polling was added to the game.

### What the fixtures control

* All samples use seed 17. The three base journeys use real wave XP, assisted clears through the enemy damage API, a scripted stick, a purchased Manual slot before wave 4, explicit path selection before wave 5 and a path purchase in boss rest. The wave-5 control applies 42 damage to the player and 73 to the boss before the assisted kill. The engine resolves mitigation, growth and recovery. No opening HP was patched. On the first restored pass the driver spends a move, attacks, buys another node and kills a victim at 4, tests the Manual slot at 5 and waits for movement recharge at 6. Pounce uses an explicit valid mark.
* The seven additional journeys use a controlled 10,000 XP grant after wave 3 to reach level 30 and purchase all 29 ranks via the normal commands. Manual slots and original actives have separate checks. The driver assists outgoing clears, applies player and pet damage, advances Volley and standing shot counters using their owners and requests legal skills. A controlled durable wave-4 target allows actual crescent hits to earn Trance. This target is retired before capture. Core timing fixtures additionally heal controlled targets and the player to isolate release sequences. No balance or authored data changed.
* Each developed opening is the wave-5 boss admission at revision 10. The stick points inward when near the west wall. After materialization the fixture moves into range with a controlled teleport and tries Manual slots, through the regular input owners, until a legal skill and attack occur. Crosswind's own projectile is insufficient evidence of Trance consumption. Inspect the next basic release too. The repeat load stops at the original state before further play. This is assisted integration coverage, with no inference about unassisted survival or balance.

### Reading the evidence

[Opening records](Arena-AR18/openings.csv) contain all 19 original samples, the SHA-256 of each Arena, profile and Campaign JSON, exact slot order, bank, purchases, vitals, score, first placement, five stream positions and the ordered wire fields. Read stream positions as unsigned decimal text. Empty Manual positions are retained between delimiters. `continuousObservations` reports weapon damage/rate, movement ready/max/cooldown fraction, immunity and grants, cooldown fractions by skill, Volley, shades, pets, form, axes, Flow/Trance/blades and the five next float probes for developed builds. Deadline minus simulated time gives remaining seconds for a nonzero deadline. Probe RNG is a separate clone. For each file trio the test checks full bytes, including lineage and attempt, while the evidence excludes save bodies and identifiers.

| Opening | Level | XP remainder | Bank Ranger / Beastmaster / Dervish | HP and cap in the same order | Cleared / bosses / base due |
|---|---:|---:|---|---|---|
| 1 · r2 | 1 | 0 | 0 / 0 / 0 | 90 of 90, 100 of 100, 100 of 100 | 0 / 0 / 0 |
| 4 · r8 | 8 | .7172241 | 6 / 4 / 6 | 108.9 of 108.9, 121 of 121, 121 of 121 | 3 / 0 / 15 |
| 5 · r10 | 11 | .4817047 | 9 / 7 / 9 | 117 of 117, 130 of 130, 130 of 130 | 4 / 0 / 20 |
| 6 · r12 | 13 | .6823425 | 10 / 8 / 10 | 98.76 of 122.4, 114.4 of 136, 114.4 of 136 | 5 / 1 / 50 |

The first enemy on 1, 4 and 6 follows at least one second of warning. Wave 5 appoints one Croaker with 864 HP after at least 1.4 seconds of warning (1 ms test tolerance). Damage done to a discarded boss is absent on restart. A living clear applies 15% once, 18.36 / 20.4 / 20.4, before six seconds of rest. Movement spent in that rest is still cooling at 6. The checkpoint retains previous best 3 and wallet 500 until deliberate settlement. The repeat pass at 6 finishes for 50, verifies 550 and continues the independent Campaign.

## Editor comparisons

All seven builds start damaged. All three Rangers have 150.30 / 168.30 HP and three Volley shots banked. The Beastmasters have 169 / 197 HP. Bladedancer has 153 / 187 HP. All are level 30 with zero bank and empty Relic slots. The action column names the accepted Manual skill. The arrows and axes visible during combat are new work. The previous wave leaves no hostile actor, marker, projectile, target or boss bar. The comparison uses game-space poses and timers. Camera follow, temporary level-up text, particle fades and transitional poses can differ in a paused frame. FollowCamera was untouched.

| Path | Continuous | Restored | Action | Tree | Opening observations and use |
|---|---|---|---|---|---|
| Marksman | [Live](Arena-AR18/ranger.marksman-continuous-720.jpg) | [Load](Arena-AR18/ranger.marksman-restored-720.jpg) | [Rain of Arrows](Arena-AR18/ranger.marksman-action-720.jpg) | [Ranks](Arena-AR18/ranger.marksman-tree-720.jpg) | One standing stack and a full roll. The ready Manual Volley is spent after reopening. |
| Skirmisher | [Live](Arena-AR18/ranger.skirmisher-continuous-720.jpg) | [Load](Arena-AR18/ranger.skirmisher-restored-720.jpg) | [Whirlwind](Arena-AR18/ranger.skirmisher-action-720.jpg) | [Ranks](Arena-AR18/ranger.skirmisher-tree-720.jpg) | 0/2 rolls, .467 refill fraction. Storm Run has 7.30 s left. The roll and its protection end. |
| Echo Archer | [Live](Arena-AR18/ranger.echo-archer-continuous-720.jpg) | [Load](Arena-AR18/ranger.echo-archer-restored-720.jpg) | [Crossfire](Arena-AR18/ranger.echo-archer-action-720.jpg) | [Ranks](Arena-AR18/ranger.echo-archer-tree-720.jpg) | 0/1 roll, three Images and one Decoy. Mirror Image remains on cooldown. The lure keeps its own expiry. |
| Packleader | [Live](Arena-AR18/packleader-continuous-720.jpg) | [Load](Arena-AR18/packleader-restored-720.jpg) | [Howl](Arena-AR18/packleader-action-720.jpg) | [Ranks](Arena-AR18/packleader-tree-720.jpg) | 0/1 swap and 49.25 barrier. Hound 129.50/137.90, one fallen hound at .70 rescue, one standing follower and a Boar. Hawk and three Frenzy buffs remain. |
| Axe Master | [Live](Arena-AR18/axe-master-continuous-720.jpg) | [Load](Arena-AR18/axe-master-restored-720.jpg) | [Hurl](Arena-AR18/axe-master-action-720.jpg) | [Ranks](Arena-AR18/axe-master-tree-720.jpg) | 0/1 swap and 49.25 barrier. Hound 125.90/137.90. Whirl holds both axes at .70 s, then releases them. Axe Storm still modifies fire rate. |
| Soul Bond | [Live](Arena-AR18/soul-bond-continuous-720.jpg) | [Load](Arena-AR18/soul-bond-restored-720.jpg) | [Challenge](Arena-AR18/soul-bond-action-720.jpg) | [Ranks](Arena-AR18/soul-bond-tree-720.jpg) | Mounted and dashing at 15 m/s, zero walk inertia. Apex has 7.50 s left and Hound 318.96/330.96 HP. Dismount on expiry precedes the accepted action. |
| Bladedancer | [Live](Arena-AR18/bladedancer-continuous-720.jpg) | [Load](Arena-AR18/bladedancer-restored-720.jpg) | [Crosswind](Arena-AR18/bladedancer-action-720.jpg) | [Ranks](Arena-AR18/bladedancer-tree-720.jpg) | 0/1 Glide, 28.05 Wind Barrier, four Perfect Rhythm stacks, three Trance releases and five blades at age 2.80 s. The next basic release consumes Trance. |

The restored mounted pair uses the sampled controller ground clearance. The Dervish wind arcs resume at the elapsed formation phase. At the west edge some effects overlap the joystick in the fresh camera framing. The restored charges, HUD segments, status counters, orbit and Hound state are also checked separately from the JPEGs.

| Ranger | Live | Reopen | Input |
|---|---|---|---|
| 1 | [Opening](Arena-AR18/ranger-1-original-720.jpg) | Byte-identical image | [Action](Arena-AR18/ranger-1-action-720.jpg) |
| 4 | [Opening](Arena-AR18/ranger-4-original-720.jpg) | [Opening](Arena-AR18/ranger-4-restored-720.jpg) | [Action](Arena-AR18/ranger-4-action-720.jpg) |
| 5 | [Opening](Arena-AR18/ranger-5-original-720.jpg) | [Opening](Arena-AR18/ranger-5-restored-720.jpg) | [Action](Arena-AR18/ranger-5-action-720.jpg) |
| 6 | [Opening](Arena-AR18/ranger-6-original-720.jpg) | [Opening](Arena-AR18/ranger-6-restored-720.jpg) | [Action](Arena-AR18/ranger-6-action-720.jpg) |

See the [preview](Arena-AR18/ranger-4-preview-720.jpg), [damaged boss](Arena-AR18/ranger-5-damaged-720.jpg), [replayed warning](Arena-AR18/ranger-5-warning-720.jpg), [fresh Croaker](Arena-AR18/ranger-5-boss-720.jpg), [recovery](Arena-AR18/ranger-5-recovery-720.jpg) and [post-boss tree](Arena-AR18/ranger-6-tree-720.jpg). Wave 6 also shows [Beastmaster](Arena-AR18/beastmaster-6-action-720.jpg) and [Dervish](Arena-AR18/dervish-6-action-720.jpg) in combat.

## Core replay, limits and negative cases

* `DevelopedOpeningMatchesRepeatedSimulation` compares a continuous trace against three new sessions per specialization. Each trace samples 231 states at 50 ms intervals. Deliberately blocked placement makes the timer experiment independent of incoming fire. Repeat movement requests and controlled damage test eligibility, depletion and expiry. It checks attack stats and modifier counts, status count, movement, skills, shields, Volley, stacks, shades, companions, axes, Ride, Apex, orbit and Trance. Later mutation does not alter the copied field sequence. A separate warm restored run uses AllocationAssert.None.
* Recharge and Storm Run are sampled at −1 ms, exactly due and +1 ms. The same offsets cover an expiring Wind Barrier on the first restored step. Short and long Glide samples retain direction and protection, grant the landing shield once and lose it on schedule. Separate swap cases compare partially depleted and broken grants. Manual/Auto changes during cooldown preserve the deadline. The 0.5 s Auto gap rejects early use even after reload.
* Volley tests include zero, partial, one short, ready Manual and Auto, spent and a stale request. A four-pair rank-one Splitter followed by an upgrade retains its next heavy pair exactly once. Outgoing throws retire before admission. Axe kills exercise Battle Rhythm. Last Stand keeps both uses spent, the second protection expires and a third lethal hit drops the Hound. A fallen lead with half rescue cannot advance outside the radius. The final fraction revives it exactly once at proximity. The pack sample also exercises damaged, fallen and full companions simultaneously.
* Core crescent traces reach one hit short of Flow, activation and the last Trance release with durable targets. They continue attacking after reconstruction. Repeated 50 ms samples compare subsequent Flow, remaining releases and in-flight counts. A maximum Flow bar is an instantaneous transition. There is no independent Trance countdown, pet down timeout, periodic owner healing skill, pet shield, separate axe recharge timer or surviving enemy Mark on these paths.
* Seed 9 starts with unrelated streams deliberately advanced in Core. `HeroInputAndNextComposition` covers three classes with matching movement, close target facts, assisted kills and the next fully equal opening. Inputs and the first attack opportunity do not draw from any stream. The next composition advances Spawn alone. No supported hero skill directly consumes an RNG stream. A skill-specific nonzero draw cannot be demonstrated without changing game behavior. `BoundReplayEverySuffixAndNextDraw` additionally compares all remaining waves and next draws at 0, −505 and both signed 32-bit extremes. This establishes determinism under equal Core facts. Unity animation and navigation are not claimed bit-identical.
* Semantic checks cover identity and order, rank budget, activation rights, cooldown/effect dependencies, deadline ranges, normalized directions, charge stock, guard, shield amount and expiry, pack identity and counts, valid health, down and rescue, form, mount, dash speed, ability-specific phase, counts and source keys. Negative tests reject absent, duplicate-tail, foreign, impossible, oversized and nonfinite fields. A pre-carry later v1 fails in the private launch probe while Campaign still resumes. Structural malformed cases prove that loading, stale saving and clearing cannot erase source bytes. This is format and state validation. It cannot authenticate an arbitrary edit that substitutes another internally legal state.

## Investigation log

[Batch ledger with UTC submission, XML start and finish, counts and full failed case names](Arena-AR18/tests.csv). Each XML is under `Logs/UnityChecks/<xml>/results.xml`. Totals are per job, including repeats. A name filter for a method or namespace can make UnityChecks report that it could not find a fixture with that literal name. Use the actual XML fixture and case names, start after submission and positive match counts to distinguish that wrapper diagnostic from an empty run.

* Write A used the Campaign driver's uninitialized catalog reference for all seven developed cases. Resolve the real Boot catalog. The base journeys passed.
* Flow A exposed float cancellation in the relationship between charge and trail deadlines and a test victim that died before Trance. Compare the relationship with a 0.1 ms tolerance while retaining exact saved float values. The test target can now survive repeated hits. Flow B passed.
* Write B sent a westward stick into the west wall for Echo Archer and Bladedancer. Aim toward the interior. Write C uncovered a test assumption that a mounted dash is walk inertia. Assert a separate 15 m/s dash sample and a zero walk vector instead. The three base records from write C and the seven developed records from write D supplied the first restart comparisons. The final paired run below regenerated every input after validation and view changes.
* Read A exposed a 0.045 m difference on the mounted lead. Stage restore placed the controller on the floor, then the mount followed it. Restoring sampled clearance before binding fixed it without relaxing the pose test. Review also exposed shield formation restarting, so the wind arcs use the elapsed part of the grant. Read B reached all seven paths but its added Trance assertion sampled the earlier Crosswind projectile. Wait for the next legal basic release. The intervening validation run also identified exponent overflow as a corrupt numeric token. The added test now requires that exact reader classification and verifies unchanged source bytes, a blocked write and a blocked clear.

**Read C passed all ten cases.** The three base journeys supplied 12 accepted openings. The seven developed journeys supplied seven more. Each of the 19 had two matching loads in a fresh Editor process, 38 in total. The final [interaction ledger](Arena-AR18/interactions.csv) records the first pass under the new process and the action checkpoint on the original where applicable. Each path accepted the same Manual skill. The slightly later observation time for Bladedancer on read C includes waiting for the basic release. The other six developed action samples matched to the logged simulated time. For the three partial builds at wave 5 the restored attack counters were 5 / 1 / 1 and Manual casts were 1 / 1 / 1. Slot hashes were recomputed against the archived disposable inputs before removing them. The identical pair of wave-1 Ranger images is stored once.

All developed samples retained Spawn 11147709331100892990, Offers 14073345182758510294, Affixes 15589448731620106227, Drops 4883564143358019500 and Misc 17139983820980495544. The next float probes were .878903031, .828222036, .389591277, .9588736 and .8644875 respectively. At base wave 6 the Spawn cursor was 1020105020798548672 and its next integer in [0, 1000000) was 884803. The remaining four streams stayed unchanged.

## Progression, integration and lifetime

The ordinary six clears award cumulative XP of 81, 211, 524, 999, 1417 and 2209. The corresponding levels are 3, 5, 8, 11, 13 and 16. The level-10 lock and level-11 choice, an explicitly deferred path, selected paths without ranks, partial purchases, max level 30 and the 29-point cap use separate progression and replay fixtures. Later budget rows are arithmetic fixtures only. There is no seventh encounter. An unspent point stays banked. Reopening retains both the integer level and fractional XP and applies growth once. In particular a late path purchase cannot refund an existing cooldown. The first Pack Hounds purchase immediately after a turn reproduces the original formation position. Refreshed Hit and Run expires at admission or on the next tick as scheduled.

The shared combat, skill and pet owners and the JSON reader justified a full project EditMode run alongside the focused runs. The 706-case pass covered Arena flow, launch, disk, snapshot, scoring, settlement, composition, spawns, seeded randomness, StageFlow, ChargeSkill, Health, SkillRunner, TimedEffects and PetSystem. The full run also covers the shared build, all supported Campaign save versions, Test Start, routing, boss XP, Jungle, Sunscar, legacy Descent cadence, award ownership and failure paths. Only Arena opening configuration invokes hero carry. Campaign retains its own stage semantics. Disk tests compare both inactive slots, including replacement and staged failure cases. In PlayMode the independent Jungle checkpoint uses seed 15016. The fixture checks the inactive Campaign across combat, home and settlement and then continues it after wave 6.

The separate integration batch ran 149 cases across ArenaCombat (16), ArenaJourney (17), ArenaRouting (2), ArenaWarning (3), AxeMasterVisual (2), BeastmasterEntry (5), BondG5 (9), BootSmoke (15), DervishVisual (13), FrameOrder (21), RangerSandbox (29) and SaveShelter (17). All 146 automated cases passed. The three interactive `ArenaJourneyTests.Review` cases for Ranger, Beastmaster and Dervish were skipped. These are the previous owner review. The wrapper returned nonzero with those skips. This batch preceded the last opening-only binding and validation changes. The final paired run exercises those changes separately.

Scene replacement and fresh Boot scopes discard the previous Run. Old event hubs reject new subscribers. The development cases compare one active view per saved companion ID within 1 cm of its authoritative pose and compare the observable effects of skills, modifiers, pets and cooldowns again after play. Existing pooled view owners dispose their new subscriptions. Binding adds no static registry, per-wave event sink or new native allocation API. The replay checks detect duplicate participants and repeated gameplay consequences. They are bounded lifetime checks, with no long-duration native heap or device soak.

## Storage and measurement

| Seed 17 sample | Whole Arena JSON bytes | Named fields |
|---|---:|---:|
| Unbuilt wave 1 | 1660–1666 | 0 |
| Partially developed heroes at waves 4–6 | 2066–5100 | 20–65 |
| Marksman, Skirmisher, Echo Archer | 3416, 4050, 4804 | 27, 39, 59 |
| Packleader with four companions, Hawk, Frenzy and swap | 6746 | 114 |
| Axe Master with two timed actives and swap | 5273 | 72 |
| Mounted Soul Bond with Apex and dash | 4614 | 63 |
| Bladedancer with Trance, shield and orbit | 3894 | 34 |

The [AR17 measurements](Arena-AR17-Verification.md) spanned 1373–2747 bytes, including differences in the appointed enemy list. Later openings now include explicit keys, full precision deadlines, 3D poses, per-actor combat details and active skill data. Max-rank samples also include all 29 purchases. The largest observed payload used 114 of 256 rows. These byte counts vary with encounter and build.

Capture freezes lists once at the boundary. Encoding, disk acknowledgement, cold content and actor setup, parse, private validation, published reconstruction and Unity presentation happen off the recurring combat path. Validation intentionally constructs unpublished owners before admission. The fixture restore measurement includes Core construction and validation inside Start. It excludes the separate launch probe, filesystem latency, Editor import, scene load, pooling, binding and the first visible frame. Those phases have no independent timings here. A warm-up iteration precedes 20 measured iterations per operation.

Warm AllocationAssert.None checks include restored movement and timed owners across all seven paths with placement blocked, warning and materialization, active skill and close-range combat, boss beats, recovery and rest transitions through terminal on the three heroes. The assist and blocked-placement loops isolate different costs. Only the measured recurring Core steps are covered by the no-allocation result. JSON, snapshots, cold startup and view construction can allocate. No Android or cross-device performance claim follows from this Windows Editor run.

## Final restart evidence

Windows Unity 6000.3.23f1, AR09 greybox, main at `3175a1d7` plus AR18, 26 December 2026 UTC. Batch started from the unlocked project. No interactive Editor was attached. After the last opening changes the writer (PID 16644, `ca94fc5c53014e1c806f2f425ea44890`) passed all ten cases, exited and released the project. The reader (PID 27804, `cf5325a454b54bf7aa630080fbf97112`) then passed the same ten cases. Both logs ended with no leaked weak pointers. There are 156 distinct automated PlayMode passes across integration and opening coverage. Counting each write and read separately gives 166 passes plus three skips across these three batches.

All 57 JSON files in the 19 save triplets were regenerated by the final writer. Their hashes were recomputed for the ledger. One example is the 6746-byte Packleader r10 Arena file with SHA-256 `797AD48539CBC756840F0F522400B74F64E5CB5133FB443FD4DACDBF90C4E4AB`. Its initial and repeat loads both retained four pets, .70 rescue and the damaged lead. There were 38 matching loads across 12 base and seven developed openings. Each load used an independent runtime scope. All 38 loads ran in one new reader process. Boot, a second ticker Start, presentation, play and subsequent reopen left all three files byte-identical up to intentional settlement. All seven developed first-action observations matched the continuous attack count, Manual skill and logged time, including Bladedancer. The final images were reviewed in opening, action and tree groups. The 47 linked JPEGs total 4,751,928 bytes.

The write and read commands above reproduce the two distinct processes. For the full EditMode result clear the pass variables and use `dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode Soulvail`. The [selected fixture counts](Arena-AR18/scope.csv) come from that full run. See the [complete job ledger](Arena-AR18/tests.csv) for the precise per-submission results, XML fingerprints and unsuccessful case names.

## Final EditMode result and cost

Each of the 18 submissions has an XML start time later than submission and at least one case. Full EditMode exited with Unity code 2. Comparing full test names with AR17 found 64 additions, all passing, and no removals. For all six earlier runs, the 109 nonpassing rows match by exact full name, result, label and failure message. The comparison uses the XML failure field. The moving Editor clock's inconclusive diagnostic is separate.

| EditMode run | Total | Passed | Failed | Inconclusive | Skipped | Changed nonpassing rows vs AR18 |
|---|---:|---:|---:|---:|---:|---:|
| AR01 | 8972 | 8863 | 17 | 1 | 91 | 0 |
| AR12 | 9353 | 9244 | 17 | 1 | 91 | 0 |
| AR13 | 9381 | 9272 | 17 | 1 | 91 | 0 |
| AR14 | 9414 | 9305 | 17 | 1 | 91 | 0 |
| AR15–16 | 9449 | 9340 | 17 | 1 | 91 | 0 |
| AR17 | 9489 | 9380 | 17 | 1 | 91 | 0 |
| AR18 final | 9553 | 9444 | 17 | 1 | 91 | — |

The unresolved failures are the LowerControls art count (61 vs 43), twelve HeroGrid card, portrait and roster assumptions, two Palette reader and source checks and two EnemyHealthBar exact size assertions in batch. The PlayerAnimatorView Editor-clock test was inconclusive because the clock advanced. The 91 skipped cases include external art dependencies. Their assertions remain unchanged. The full names are in the final row of tests.csv. Baseline sources are `Logs/AR01/edit/run.xml` and `Logs/UnityChecks/<id>/results.xml` for `ar12edit1`, `ar13edit1`, `ar14edit1`, `G1-g` and `3890017c4a2745fd9f2c8bad1c9ee1fd`.

The same Ranger diagnostic measured **11.41 µs** mean second-opening capture and **266.34 µs** first-opening fixture construction and restore, versus 9.26 and 320.74 µs at AR17. Capture now traverses the hero fields. The first opening has empty carry and the fixture timings vary between runs. In the developed Packleader fixture, mean JSON encoding took **119.51 µs**, decoding **1105.58 µs**, and Core construction with restoration **704.42 µs**. That fixture resolves a full tree, companions, timed actives and their source validation. The differences include fixture composition and normal Editor variability. They do not isolate the cost of a single owner.

## Save protection and boundaries

Before gameplay the live inventory had one 1242-byte profile. The other eleven primary, staged and backup paths were absent. The original was parked outside the save directory and independently copied and verified. Only disposable sentinels, test profiles and test checkpoints participated. SaveShelter held the twelve sentinels during PlayMode. In both final processes their hashes matched inside the shelter. After the last Unity exit no lock or shelter remained. All twelve returned sentinels matched before removal from the live directory. The original profile returned with its exact size and SHA-256, with a second verified backup retained outside the checkout. The other eleven paths remain absent. The 57 isolated checkpoint files were checked against the evidence hashes and removed. There is no test save in the live inventory. No user save or private identifier is included here. The drive had about 7.4 GiB free before verification and over 5 GiB at the final run. UnityChecks restored TimeManager and the ProjectSettings diff is empty.

This closes hero continuity at accepted openings on the current three heroes and seven paths. G1 stays owner-approved. Public entry, public Resume, interrupted rest recovery, crash and migration coverage, paired-slot recovery, boss journals and terminal retries across interruptions remain gated by the plan. AR19–20 requires separate authorization. No balance, campaign format, encounter horizon, camera or environment-art change is included.
