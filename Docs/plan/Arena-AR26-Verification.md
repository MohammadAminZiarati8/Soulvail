# AR26 verification — Arena solo bosses

Windows Editor 6000.3.23f1, graphics enabled, local main based on `2c36866c`. Public Arena entry and Resume remain disabled. The tests enter the real Boot and Run scenes through the sheltered practice route. The floor is the neutral greybox. This work covers single bosses only. AR27 and G2 remain pending.

## Encounter decisions

- [Mode data](../../Assets/_Project/Data/Modes/Arena.asset) lists Old Croaker and Duneclaw separately from Campaign schedules. [ArenaBossRules](../../Assets/_Project/Core/Director/ArenaBossRules.cs) checks the floor, slab capability and native phase and summon contract. Bare-floor Croaker is mandatory. Missing or incompatible second content leaves only Croaker and reports a fallback. Unknown IDs, scenery bosses, prototypes and Campaign finales cannot enter the draw.
- A fifth-wave appointment keeps both preceding regular signatures and the remaining bag. For the first draw I used the low bit of the existing seed and wave permutation from ModeSpec. Each operation is invertible over 32-bit words, so each side gets exactly half the seed space. This leaves Spawn and the other four cursors untouched and preserves regular recipes. With two compatible solos, excluding the previous one fixes each subsequent choice. In 1,004 seeds the first slot split 511 Croaker to 493 Duneclaw. [The sweep](../../Assets/_Project/Tests/Game/Arena/ArenaMixTests.cs) compares independent catalogs and restored successors through wave 100, covering 100,400 plans and 20,080 appointments.
- The accepted opening carries the selected ID, terrain, support rows and history in existing fields. Restore verifies the recipe without redrawing. The old prefix and late lone Croaker remain valid even where a new draw would include support. An incompatible saved boss or terrain fails validation. Temporary slab positions follow the final safe spawn and player position, just as a warning can move after a replay.
- The two Arena behaviour graphs share one dedicated body and reset on rental. At base depth Croaker has 864 HP and Duneclaw 1,000. No boss growth, hero edits, Campaign data changes or new save version. Arena retains its existing phased Croaker and the Campaign Duneclaw mechanics, models and effects.
- [Admission](../../Assets/_Project/Core/Director/ArenaSpawns.cs) checks both slabs together, including on the release frame. Start 3.5 m laterally from the boss and rotate in 45° steps if necessary. Keep centres within ±16 m, at least 3 m from each other and both bodies. Require unobstructed NavMesh routes to the hero and boss. Lost clearance withdraws the marker. Never replace a saved Duneclaw with a different boss at runtime.
- Waves 5 and 10 have no escorts. Waves 15 and 20 use a Frog and Bullfrog for 10 of 12 points. I kept the lower ceiling at 20 because the plan raises it after 20. From 25 a Sand Scorpion and another Frog bring the group to 18 of 20. One melee group approaches from one seeded flank. Native brood has separate capacity and no escort cost. The Duneclaw opening reserves all three children. A phase beat cancels outstanding markers and forces a complete warning before release. Ordinary one-second markers, 0.35 s spacing, displacement, escape and population checks still apply.
- The live director and score both require the appointed boss alone. Genuine escort kills can count, with zero share of boss XP. A lethal boss hit stops enemy actions and the normal recovery drain retires remaining bodies and attacks silently. The usual six-second rest and one capped 15% heal follow a living clear.

## Gameplay evidence

The following are automated gameplay victories. The driver starts at wave 1, buys available ranks and chooses Marksman, Axe Master or Bladedancer. It uses movement, ordinary attacks and skills with 50 ms simulation steps. No injected damage, healing, teleportation or XP in these fights. Times are simulation seconds from wave 5 admission including the warning. The phase columns show the first and second changes. Damage is HP lost in the boss wave. The heal excludes level growth. Croaker times come from the first gameplay run. Duneclaw times use the rerun after adjusting native spawn clearance. Each hero reached wave 6, fought again, finished through Pause and settled 50 Shards once (500 → 550).

| Hero | Boss | Seed | Clear | 66% | 33% | Brood | HP lost | Heal |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ranger | Croaker | 9 | 45.65 | 12.95 | 26.65 | 0 | 36 | 18.36 |
| Beastmaster | Croaker | 9 | 40.25 | 13.05 | 26.15 | 0 | 48 | 20.40 |
| Dervish | Croaker | 9 | 26.70 | 8.60 | 18.35 | 0 | 24 | 20.40 |
| Ranger | Duneclaw | 1 | 48.40 | 16.90 | 33.35 | 3 | 0 | 18.36 |
| Beastmaster | Duneclaw | 1 | 47.60 | 15.65 | 31.65 | 3 | 0 | 0 |
| Dervish | Duneclaw | 1 | 30.60 | 9.25 | 20.25 | 3 | 0 | 0 |

Croaker started 10/8/6 hops and 4/4/2 lashes in hero order. The 1.2 s recovery after the hop chain left time to stop firing or move back towards the middle. The [Ranger lane](Arena-AR26/ranger-win-lash-720.jpg) extends across the open floor. The boss can overlap the skill arc at the lower right. The [Beastmaster landing](Arena-AR26/beastmaster-win-landing-720.jpg) and [Dervish sidestep](Arena-AR26/dervish-win-hop-720.jpg) show the expanding danger and the initial lock. The G1 test caption at the bottom of these three frames is development-only.

The Duneclaw driver walks tangentially during the committed tell. The initial 0.8 s sweep recovery gives a chance to move onto a slab. In the last phase a 0.35 s gap connects the sweep to its own fresh slam warning. This gap cannot authorize support. On a normal miss the tail stays down for a 2 s recovery. Each 1.5 s phase beat can interrupt an earlier attack or opening. The phase bar dims during a beat. The existing HUD prefab has seams switched off. The three phases and transition cues remain in use.

## Controlled probes

These checks use a separate Ranger run with assisted clears, healing and position setup. They test mechanics and scene integration and are excluded from the gameplay table.

- The [EditMode probes](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Solos.cs) deny a slab route, invalidate a held warning, require a fresh 1.4 seconds, then measure both centres. They exercise corners, pin duration, phase changes with a pending reservation, interruption, living and pending escorts, a real escort kill, silent removal and rest replay. Campaign slab tests and view tests also exercise stationary placement, particle reset and absence of collision or navigation modifiers.
- [SoloSequence](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Solos.cs) uses seed 1. It checks the same Duneclaw rental at 5, 15 and 25. An ordinary pointer drag moves out of the committed 1.5 m circle after a 0.25 s delay. Position setup ends before lock. Pause and Skills freeze the tell. The controlled phase hit calls in three native Scorplings. Direct damage ends the encounter with survivors. The next wave admits on the same floor with no old bodies or warnings.

- At 661 → 660 HP the first 1.5 s beat starts, all three Scorplings appear and any pending support is withdrawn. At 331 → 330 HP the second beat clears surviving brood. The Croaker tests use adjacent whole HP around each fractional threshold. Admission holds if a prior claim would leave fewer than three free places for brood. Arena keeps the native 3 m ring when clear. It searches around that ring and then at 4.5 m if blocked, maintaining a 2 m gap to the player and clearance from the perimeter and other actors.

| Wave | Setup and result before the killing blow | Capture |
| ---: | --- | --- |
| 5 | Trigger Roll through the touch button during sweep. [Aim at the slab](Arena-AR26/floor-ranger-slam5-720.jpg), walk 2.27 m on cooldown without damage. One breaks, pin lasts 3 s. | [Broken slab](Arena-AR26/floor-ranger-pinned5-720.jpg) |
| 10 | Croaker alone. No slab, native add or external release. | Same run, no assisted claim of a gameplay win |
| 15 | Walk 1.91 m on cooldown without damage. [Both slabs survive](Arena-AR26/floor-ranger-pinned15-720.jpg), pin lasts 2 s. Frog and Bullfrog release at 143.90 and 144.25 s on the run clock. | [Brood and support](Arena-AR26/floor-ranger-brood15-720.jpg) and [wave 16](Arena-AR26/floor-ranger-clean16-720.jpg) |
| 20 | Kill Croaker with one live Frog and the next arrival warned. Clear both, credit only the boss. | [Flank warning](Arena-AR26/floor-ranger-supportCue20-720.jpg) and [wave 21](Arena-AR26/floor-ranger-clean21-720.jpg) |
| 25 | Repeat the 2.27 m bait and 3 s pin. Releases at 309.80, 310.15, 312.85 and 313.20 s bracket the first beat and fresh warning. Wait another 2 s. The initial write had six bodies at 140.30 HP. The replay shown here had five at 124.30 HP. | [Pressure](Arena-AR26/floor-ranger-pressure25-720.jpg) and [rest](Arena-AR26/floor-ranger-rest25-720.jpg) |

The old tell, slabs, brood, escorts, health bar and pending warnings were gone by rest. The triangles and patch beside NEXT 26 are the next Survival preview. Each assisted boss clear advanced kills by exactly one from the pre-hit count. Separate EditMode cases kill an escort first and verify the accepted totals after reloading rest.

### Screen checks

The Ranger sweep at 5 and the slam at 15 each ran at 1080×720 and 1600×720 with mirrored 60/8 px safe insets, English and pseudo-localized, for 16 layouts. The [narrow left sweep](Arena-AR26/floor-ranger-sweep5-1080-left-en-720.jpg), [narrow right sweep](Arena-AR26/floor-ranger-sweep5-1080-right-pseudo-720.jpg), [wide left slam](Arena-AR26/floor-ranger-slam15-1600-left-en-720.jpg) and [wide right slam](Arena-AR26/floor-ranger-slam15-1600-right-pseudo-720.jpg) keep the cone or circle between the movement stick and skill buttons. Both stones remain distinct. The movement icon dims after the roll. Boss and hero can overlap at close range and a peripheral direction marker can sit near a control or the HP strip. The mirrored layouts and pointer events simulate landscape touch in the Editor. They do not measure thumb occlusion or device performance.

The [Ranger slam](Arena-AR26/ranger-dune-Slam-720.jpg) leaves both cracked stones visible away from the locked circle. In the [Beastmaster sweep](Arena-AR26/beastmaster-dune-trail-Sweep-4-720.jpg) the pet and boss overlap the origin and a cyan axe returns at the rim. The open side and outer arc remain visible. [Three adds and the axes](Arena-AR26/beastmaster-dune-phase1-720.jpg) are distinct despite the dimmed bar. In the [Dervish sweep](Arena-AR26/dervish-dune-trail-Sweep-5-720.jpg) and [slam](Arena-AR26/dervish-dune-trail-Slam-1-720.jpg) the white crescent crosses the red area. It covers part of the fill briefly and leaves the outer edge legible.

## Checkpoints

The write pass used the normal practice save writer through wave 25. A fresh Editor loaded the saved profile, Campaign and Arena files for 15, 20 and 25 (revisions 30, 40 and 50). At 15 I also unloaded the scene with both slabs and a pending escort marker, checked the files and reopened the same accepted wave. Each opening checked the file bytes, build, HP, shield, time, totals, arrivals, history, bag, all five random cursors and their next values. No leftover projectile, view or warning was present before admission. First warning and first arrival matched. The next wave number, Spawn cursor, recent boss and arrival recipe were compared after clearing each encounter.

The first write preceded the final brood placement change. The same opening produced the same release times and pin durations in the fresh process. At 25 the later in-fight sample differed by one surviving body and 16 HP. The [persistence contract](Arena-Implementation.md#persistence) covers the opening and subsequent draws. It allows Unity navigation and live combat to diverge. I repeated the fresh-process replay on the final code. All 16 logged arrival, support, pin and pre-kill observations matched the preceding final-code replay exactly, including five bodies and 124.30 HP at 25.

Before testing I copied and parked the only live save outside the player data folder. I checked the PlayMode shelter owner and 12 absence flags. After the last Editor exited I checked that the shelter and test slots were gone, verified both copies against the original SHA-256, moved the original profile back and verified the restored 1,242 bytes against the same hash. All 11 other slot paths remained absent. No private save or digest is included.

## Verification runs

Unity status had no connected project and the relay was unavailable. The project was unlocked. I used the repository's `Tools/UnityChecks.cs` with `--restore-time-manager` and the installed graphics-enabled Editor. The impact spans the shared enemy driver, boss presentation, generated plans and the reward ledger. I widened EditMode to the Arena fixtures, shared boss, Croaker, Duneclaw, Campaign progression and stages, world queries, targeting, mode data, controls, RNG and save migration. PlayMode covers scene behaviour, the disk boundary, routes, warnings and save shelter. No full-suite or device claim.

Times below are UTC on 27 December. Each XML start is later than submission. Counts are total / passed / failed / inconclusive / skipped. For method filters the wrapper's class-name check cannot match those methods. Counts come from the named NUnit cases in the fresh per-run XML.

| Scope | Submit → start | Counts |
| --- | --- | --- |
| First EditMode selection | 21:43:20 → 21:43:57 | 386 / 380 / 6 / 0 / 0 |
| Both sets of gameplay victories | 21:44:43 → 21:45:08 | 6 / 3 / 3 / 0 / 0 |
| Expanded EditMode | 21:50:57 → 21:53:07 | 1,438 / 1,432 / 6 / 0 / 0 |
| DuneVictory and first assisted sequence | 21:54:45 → 21:55:05 | 4 / 4 / 0 / 0 / 0 |
| Focused EditMode with corner and button cases | 21:59:59 → 22:00:40 | 518 / 516 / 2 / 0 / 0 |
| Assisted write, warnings, routing and shelter | 22:02:40 → 22:02:56 | 23 / 23 / 0 / 0 / 0 |
| Final expanded EditMode, 45 fixtures | 22:14:30 → 22:16:57 | 1,448 / 1,448 / 0 / 0 / 0 |
| DuneVictory, fresh replay and WalkAndRead | 22:19:31 → 22:19:47 | 7 / 7 / 0 / 0 / 0 |
| Independent repeat of SoloSequence on final code | 22:26:54 → 22:27:07 | 1 / 1 / 0 / 0 / 0 |

Latest results by full case name are **1,448/1,448 EditMode and 32/32 PlayMode**, with zero failures, inconclusive cases or skips. The latter comprise six journey victories, one assisted sequence run in separate processes, three WalkAndRead, three warning, two routing and 17 shelter cases. Seed 298 exercised all seven regular objectives across the opening and Hazard, including 15 centre or corner walks on cooldown and two forced lane cancellations. The 22 C# files passed the whitespace gate. Both the staged diff and local evidence links were checked.

### Failures investigated

- `LostPromotedBodyKeepsDamageOrdinalAndFullWarning` and `RepeatedRestReconstructionMatchesContinuousAdmission("ranger",int.MinValue)` assumed Croaker HP or identity. Check the actual appointment.
- `MixedCenturyWithActualSplitsAndCheckpoints`, `MixedCombatThroughPlateauWithoutGarbage` and `NoKillsOrReleasesRequired(16,30,0.125f)` and `(21,35,0)` exposed a second all-arrivals requirement in scoring. Require the one appointed kill at both clear and settlement.
- `DuneVictory` for Ranger, Beastmaster and Dervish counted the entire prewarmed view pool. Resolve the live view by enemy ID. The interrupted run also exposed a real slab reparent error on scene unload. Disable dust and tiles without reparenting to a dying hierarchy.
- `EscortClaimsWaitThroughRecoveryAndBeatsThenRetire` at 15, 20, 25 and 30 needed matching nullable phase types and adjacent whole HP around Croaker's fractional thresholds. `SlabAimControlsOnlyTheSlamRecovery(False)` could aim at a rotated slab. Aim perpendicular to the actual offset. `Descent_EveryYamlKeyBindsToAField` now accounts for Unity serializing the new empty pool and disabled terrain flag on old definitions.
- `CornerBroodRespectsRoomAndLostRentalCanRecover` at (17,17) and (−17,−17) exposed two children instead of three when the player occupied the ring. Refine the angles and allow a wider second search. Cover all four corners, including the inward diagonal, sibling clearance and re-rental at 660 HP.

### Limits

Each gameplay pair was sampled on one deterministic seed. Three damage-free Duneclaw kills with timed movement are evidence that attacks can be evaded. They cannot establish difficulty or the distribution of human clear times. Later support pressure was exercised with assisted setup. Physical Android touch, sustained frame time and independent readability still need device and player feedback. No changes to the camera, hero tuning, Campaign balance or public access. No pair implementation, G2 review or shipping roster decision.
