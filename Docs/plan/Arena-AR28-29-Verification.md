# AR28–29 · Double Boss review

28 December 2026 · Windows Unity 6000.3.23f1 · main at `5b9cdbf8` plus this change. [Implementation card](Arena-Implementation.md#phase-6--boss-integration) · [G2 evidence](Arena-AR28-29/)

**Recommendation for G2** Keep Old Croaker and The Duneclaw as the two eligible solos and their combination as the only reviewed pair. Keep the 40% eligible draw, 70% health and 1.25 s recovery for owner playtesting. Judge Ranger pacing and the brood overlap before locking those numbers. I recommend allowing ordinary Sunscar opponents and the reviewed non-final boss before that Campaign visit, and protecting both finale reveals. This discloses the slab, pin and brood mechanics early. The owner decides spoilers, shipping roster, frequency and feel. G2 is open. Public entry and public Resume stay off. The greybox, camera, heroes, packages and project settings are unchanged.

## Compatibility and scheduling

| Candidate | Engineering decision | Conditions |
|---|---|---|
| Old Croaker | Solo from 5 | Existing Arena 66% and 33% chains and native solo timing |
| The Duneclaw | Solo from 5 | Two reachable slabs, sweep, slam, extended pin and three Scorplings |
| Croaker + Duneclaw in either order | Eligible from 20 | Two distinct appointments, 80 threat, five places including brood, slabs only, no escorts or extra Hazard |
| Duplicate, unknown, missing or malformed candidate | Reject | No substitute body. Fall back to the verified rotating solo at draw time. Reject incompatible saved openings |
| Mother Pitcher, Warlord, Gravemaw, Thornheart, Shardback | Hold all combinations | Stones, charge breaks, ruins, closing roots or pillar geometry need dedicated route and cover checks |
| Hierophant, Colossus, Matriarch | Hold all combinations | Seals, rotating lanes and additional brood need separate timing, ownership and visibility review |
| Apex, Buried King | Recommend Campaign only | Final reveals, outside the draw and fallback |

The rules validate the actual body, phase and summon contract. The ordered catalog cross product admits exactly two assignments. The composer keeps every fifth slot. Starting at 20 it tests `ModeSpec.Mix(wave, seed) % 5 < 2` unless the preceding boss slot was a pair. Parity swaps pads. This consumes no extra regular RNG. A pair necessarily shares one boss with the last solo. The selection event records that exception. The existing recent-boss list holds the previous solo followed by both ordered appointments through the four intervening waves. The next solo rotates away from that previous solo. Accepted single-entry histories still load. Seats, RNG, recipes and successors round-trip through the existing codec. Live Unity navigation can differ on replay.

Across 1,004 seeds and 100,400 waves there were 20,080 boss slots, 12,465 eligible and 4,884 pairs (39.18% eligible, 24.32% of boss slots). Duneclaw led 2,406. No back-to-back pairs. The assisted 100-wave run reached 25 boss kills and 2,105 due. The solo escort limits remain 12 at 15 and 20 thereafter with the existing recovery and beat checks.

The two 1.4 s warnings require both appointments, reserved brood capacity, separated reachable pads, safe player exits and reachable slabs. Temporary obstruction holds or relocates the telegraphs before admission. A missing rental warns again under its own ordinal with a fresh ID. A real kill stays dead. Each prewarmed body owns its AI, collision, phase, health and AR27 descendants. Cleanup removes only its own effects and children. The last death drains the floor.

## Counterplay

All paired hops, lashes, sweeps and slams request permission before publishing the cue. A waiting in-range contender renews priority. An absent, stunned or retired contender cannot hold it indefinitely. The check tests 16 headings against the floor, bodies and predicted circle, cone or lane, allowing 0.30 s for reaction and acceleration at a conservative 3.1 m/s. A blocked commitment waits. The real impact starts the 1.25 s interval while both live. A visible commitment keeps its clock through a threshold or stun. Owner death retires that attack. The survivor runs its own recovery and attack cycle without alternating turns. Its paired HP and readable hop duration persist.

Crossings are consumed in order. A waiting boss remains vulnerable while its partner beats. Duneclaw also waits for room for all three children and for the preceding ring to pass before introducing the brood. The phase rules keep a second invulnerability window from starting on top of the first. No solo damage or timing changed.

The original 0.9 s hop plus a 6 m ring expanding at 7 m/s leaves less than the walking time from the centre at 3.1 m/s. An early 1.7 s trial with direct pursuit won Ranger/Croaker-first in 164.422 s with 128 damage but lost Duneclaw-first at 49.903 s. Walking into a body or brood blocked the escape. The pair now marks the full 6 m boundary alongside the 2.5 m fissure, gives 2.15 s before landing and checks the exit including body clearance. The test driver turns toward visible open floor. It can still take hits, particularly on a reversal into a ring. No damage reduction, consumables, required specialization or camera change.

## Editor method

The protected PlayMode route runs Boot, Menu and Run under SaveShelter. Seed 4 puts Croaker at x = −6 and Duneclaw at +6. Seed 5 reverses them. Both z = 0. The player starts at z = −6.5. Wave 20 opens with 19 clears, three bosses and 221 due. Croaker starts at 604.8 HP and Duneclaw at 700. Seed and opening selection live in tests only.

Waves 1–19 use accelerated simulation, lethal setup hits, healing and positioning. Repeats can restore the resulting acknowledged opening from a disposable external directory. The heroes are level 30 with all 29 points unspent. The complete wave-20 victories use gamepad movement, target focus, real attacks, pets and hero mechanics at 0.05 s simulation steps with audio muted. No teleport, supplied damage or heal during these fights. These are automated Editor victories. The controller reads the same cue geometry and actor positions used by the views and reacts after 0.15 s. It has precise timing and steering. Human reaction, finger occlusion and frame pacing still need review.

The first six victories left the movement button unused. The crossed run below also forces its slot empty by holding recharge in the test. A separate controlled trial spends the real ability, positions before lock, freezes through the overlays and walks out after 0.25 s with natural recharge. Controlled threshold damage, deaths, lost rentals and interruption checks are excluded from the victory totals.

## Wave 20 victories

All 12 combinations reached rest, entered wave 21 and settled once. The middle token is the boss killed first. The number is the seed. Times are seconds from wave start, including arrival. HP columns give hero at opening, hero and remaining boss at the first death, then hero after healing. Locks count Croaker and Duneclaw while both live, then the survivor alone. Gaps give minimum lock to lock and impact to next lock while both live. Attacks count player attack or Crescent events.

| Hero, first kill, seed | Start HP | First death | Hero HP | Survivor HP | Locks C / D / last | Gaps (s) | Clear (s) | Hurt | Heal | End HP | Attacks |
|---|---:|---:|---:|---:|---|---|---:|---:|---:|---:|---:|
| beastmaster-dune-4 | 187.00 | 37.402 | 179.00 | 391.50 | 5 / 8 / 5 | 2.05 / 1.25 | 53.949 | 44.00 | 28.05 | 171.05 | 22 |
| beastmaster-dune-5 | 187.00 | 46.603 | 183.00 | 291.96 | 6 / 9 / 4 | 2.25 / 1.25 | 59.704 | 28.00 | 28.00 | 187.00 | 19 |
| beastmaster-frog-4 | 187.00 | 39.502 | 187.00 | 627.32 | 7 / 6 / 13 | 2.25 / 1.25 | 69.695 | 0.00 | 0.00 | 187.00 | 20 |
| beastmaster-frog-5 | 187.00 | 39.802 | 187.00 | 578.34 | 7 / 6 / 10 | 2.25 / 1.25 | 65.004 | 4.00 | 4.00 | 187.00 | 20 |
| dervish-dune-4 | 187.00 | 31.552 | 187.00 | 225.60 | 4 / 6 / 3 | 2.25 / 1.25 | 41.952 | 12.00 | 12.00 | 187.00 | 49 |
| dervish-dune-5 | 187.00 | 30.802 | 183.00 | 265.10 | 5 / 6 / 4 | 2.05 / 1.25 | 42.703 | 16.00 | 16.00 | 187.00 | 50 |
| dervish-frog-4 | 187.00 | 28.102 | 187.00 | 518.30 | 4 / 5 / 9 | 2.25 / 1.25 | 50.35 | 4.00 | 4.00 | 187.00 | 59 |
| dervish-frog-5 | 187.00 | 28.102 | 187.00 | 518.30 | 4 / 5 / 9 | 2.25 / 1.25 | 50.353 | 4.00 | 4.00 | 187.00 | 59 |
| ranger-dune-4 | 168.30 | 80.793 | 124.30 | 604.80 | 15 / 15 / 15 | 2.05 / 1.25 | 138.828 | 104.00 | 25.25 | 89.54 | 84 |
| ranger-dune-5 | 168.30 | 83.455 | 124.30 | 604.80 | 15 / 17 / 17 | 2.05 / 1.25 | 147.193 | 116.00 | 25.25 | 77.54 | 95 |
| ranger-frog-4 | 168.30 | 82.092 | 168.30 | 679.46 | 14 / 15 / 25 | 2.05 / 1.25 | 143.777 | 12.00 | 12.00 | 168.30 | 86 |
| ranger-frog-5 | 168.30 | 111.602 | 168.30 | 638.38 | 19 / 20 / 24 | 2.05 / 1.25 | 175.286 | 8.00 | 8.00 | 168.30 | 102 |

[Event measurements for every victory](Arena-AR28-29/trace.csv) include spawn IDs, locations, slab positions, HP, zero-based phases, live summons, commitments, impacts, deaths, credited journal, end and healing. A hit suffix is Duneclaw's native recovery or zero for a Croaker cue. Pair spacing is measured separately. Cooldown is fraction remaining. Death events precede the score drain. Journal and end rows show the corresponding accepted amounts. All twelve saw both phase crossings per boss and three native births. XP stayed at zero at the cap. Each attempt added two genuine kills and 1,334.80 effective damage including the brood. Totals for seeds 4 and 5 ended at 189 and 155 kills respectively.

**Worst observed pressure** Ranger, seed 5, Duneclaw first. Three Scorplings and the [lash lane](Arena-AR28-29/lash.jpg) at 28.502 s, impact at 29.302. [Sweep](Arena-AR28-29/sweep.jpg) at 30.552 with two children, impact at 31.552. [Hop boundary](Arena-AR28-29/hop.jpg) at 32.802, landing at 35.002. [Slam](Arena-AR28-29/slam.jpg) at 36.252, impact at 37.252. Recovery was 1.250 s at each handoff. The player moves across the lane, out of the cone and beyond the ring. [A clear route past the expanding edge](Arena-AR28-29/escape.jpg) shows why the outer mark matters. Crowded bodies can cover part of the near cue. The open side and major perimeter remain visible. Minor hits still occur. These trials found no required dodge or hidden timing dependency. They cannot prove all positions safe under human input.

Ranger took 104–116 damage with Duneclaw first and 8–12 with Croaker first. The longer ranged fights and the large order effect deserve particular attention at G2. Beastmaster finished one fight without damage. Dervish finished in 42–51 seconds. These are unspent builds with scripted target preference, a small sample for tuning.

## HUD and visual review

[Arrival](Arena-AR28-29/arrival.jpg) · [Croaker left](Arena-AR28-29/both.jpg) · [Duneclaw left](Arena-AR28-29/reversed.jpg) · [Croaker beat](Arena-AR28-29/croakerBeat.jpg) · [Duneclaw beat](Arena-AR28-29/duneBeat.jpg) · [late phase](Arena-AR28-29/late.jpg)

[Croaker survives](Arena-AR28-29/survivingCroaker.jpg) · [Duneclaw survives](Arena-AR28-29/survivingDuneclaw.jpg) · [rest with preview](Arena-AR28-29/rest.jpg) · [wave 21](Arena-AR28-29/next.jpg)

The presenter prepares two reusable bands in Arena. Identity follows the appointed ordinal and the current rental ID, independent of subsequent crossings on the floor. Each label shows the localized name and phase count. Health, segmented thresholds, temporary dimming and retirement follow the exact owner. The survivor keeps its side. Solo keeps the original centred bar. The stage counter reads DUO 2 then DUO 1. Red floor cues, cyan friendly marks and neutral bands keep the existing colour rules.

The live sweep was rendered at 1080×720 and 1600×720 with left and right landscape insets in English and Pseudo, eight combinations. Bounds, one-line text, overflow, order and raycast checks passed. Reviewed at phone scale with muted combat. Compact names and a tall Croaker silhouette can coincide near the top edge. The captions remain distinct but small. These are simulated safe areas.

[Narrow left](Arena-AR28-29/narrow.jpg) · [narrow right Pseudo](Arena-AR28-29/narrowPseudo.jpg) · [wide left](Arena-AR28-29/wideEnglish.jpg) · [wide right Pseudo](Arena-AR28-29/wide.jpg)

## Natural cooldown and interruption

These are separate controlled W20 sweeps. The stick starts after 0.25 s. Distances are horizontal metres from lock to impact. All three kept full HP at impact. Later damage while stationary in a scripted threshold probe is outside this measurement.

| Hero | Seed | Sweep lock → hit (s) | Recharge fraction left | Walk | HP |
|---|---|---|---|---|---|
| Ranger | 4 | 1.900 → 2.900 | .860 → .460 | 2.21 | 168.30 |
| Beastmaster | 5 | 1.850 → 2.850 | .950 → .783 | 2.14 | 187 |
| Dervish | 4 | 2.050 → 3.050 | .725 → .225 | 2.14 | 187 |

[Pause](Arena-AR28-29/pause.jpg) · [same sweep after resume](Arena-AR28-29/resume.jpg) · [walked clear](Arena-AR28-29/walk.jpg) · [controlled threshold race](Arena-AR28-29/race.jpg)

Pause, Skills, tree and application pause held time, position, totals and warning state. Synthetic concurrent beat signals checked both independent dim states. Real thresholds serialize protection. After the first death a stale phase, beat, damage and death callback could neither resurrect the old band nor remove its partner.

## Credit and replay

| W20 result | Cleared | Boss credits in run | Base due | Recovery |
|---|---:|---:|---:|---|
| Opening | 19 | 3 | 221 | None |
| First kill, including death or Finish | 19 | 4 | 261 | None |
| Restore, kill either one first again | 19 | 4 | 261 | None |
| Both in one attempt with simultaneous player death | 19 | 5 | 301 | None |
| Both in one attempt, living | 20 | 5 | 310 | Once, 15% capped, six seconds rest |

The death drain requires current rental, appointed ordinal, role, genuine player or pet source and an unset kill bit. Only eligible effective damage counts. Summons, support cleanup, cancellation, stale events and lost rentals cannot create boss credit. The existing journal blocks play until the first new credit is acknowledged. It writes the opening's build, time, effective damage, kill total, plan and random state with the higher credit. Real deaths and damage in the surviving attempt advance the live ledger. A repeated first kill cannot earn that credit again. Repeating the interruption three times in each assignment and first-ordinal case preserves the high-water mark. Both bosses must die in the same attempt for the second 40 and the 9 clear. A same-drain double kill can commit directly.

[One credited](Arena-AR28-29/credited.jpg) · [both back](Arena-AR28-29/replayed.jpg) · [opposite first](Arena-AR28-29/opposite.jpg)

For each hero the controlled scene probe accepted the first-kill write, read it back, left Run, reopened via Menu, confirmed both full HP values, killed the other boss first and finished at 761 from 500. The complete fights finish after the next warning at 810. The EditMode cases include a pet lethal hit and same-frame player kill, player death priority, recovery from 50 HP, a two-point cap, restored rest without a repeat heal, second Finish refusal and the existing settlement, record, independent slot and migration checks. No schema or payment path changed.

## Solo, terrain and ownership regressions

| W5 victory | Seed | Ranger (s) | Beastmaster (s) | Dervish (s) |
|---|---:|---:|---:|---:|
| [Croaker](Arena-AR28-29/soloCroaker.jpg) and [landing](Arena-AR28-29/soloLanding.jpg) | 9 | 45.65 | 40.25 | 26.70 |
| [Duneclaw](Arena-AR28-29/soloDune.jpg) and [native brood](Arena-AR28-29/soloBrood.jpg) | 1 | 48.40 | 47.60 | 30.60 |

Six ordinary solo victories using the existing G1 driver, all with one central band, wave 6 and 550 settled from 500. The AR27 Campaign Sunscar fixture checks the single-bar path and two controlled owners, including death during a beat. Both survivor orders kept the other owner's effects and attacks.

The W20 [slab setup](Arena-AR28-29/slab.jpg) deliberately places the hero on the outer slab before lock, accepting the opening sweep. With real touch-stick events after 0.25 s the heroes walked 2.14–2.21 m clear of the 1.5 m slam. One slab broke and the [pinned recovery](Arena-AR28-29/pinned.jpg) lasted three seconds. Lock was 3.950 s and impact 4.950 s. Forced removal then [rebound the band](Arena-AR28-29/repaired.jpg) at 6.750 s with retained HP and a new rental ID. Delayed callbacks for the old ID left both appointments intact with zero wave credits. ID reuse across a new Run is isolated by its scoped hub. Within a run a recycled body receives a new ID.

## Verification scope and corrections

The connected Editor was unavailable. The project was unlocked, so the repository UnityChecks runner launched the actual Editor in batch mode with graphics. The filters cover generation, live damage, AI, pools, both HUD paths and save writers. Shared combat, presentation and settlement warranted expanding EditMode to Core plus Game Arena, Adapters, Composition, Presentation and Views. Scene coverage includes ownership, save routing and shelter, warning movement, six solo victories, support, all regular cards and Hazard, paired victories and controlled probes. Development seeds, disposable opening cache and captures are confined to tests. No production selector was added.

Early failures and fixes

- First focused EditMode 383 / 380 / 3 / 0. The solo rotation test now checks the next solo after a possible intervening pair. The century simulation admits two markers and the disk fixture includes completed pair prices. A test namespace typo stopped compilation and left a stale exclusive lock. Retried after verifying the Editor had exited.
- Next focused EditMode 370 / 368 / 2 / 0. The century driver now acknowledges the first-kill journal before continuing. The bar contract permits a nonserialized localized label with no raw name field. A later test-only call to an internal plan comparator was replaced by public field comparisons.
- First PlayMode pilot 6 / 1 / 5 / 0. One loss and four subsequent fixture failures while the terminal write was pending. Waited for acknowledgment on loss and changed the paired hop preview, timing and walking controller as described above. The next six victories passed. The first interruption run exposed a language preview publishing a synthetic phase to the live view and clearing its sweep. The test now targets the presenter alone. All three interrupted sweeps then passed.
- A legacy four- or six-card W19 can reach a newly drawn pair before its next bag refill. W20 accepts the carried remainder. W21 refills normally. A rejected early opening cannot alter the active pair rotation. The teardown path clears perimeter references after pool disposal and releases active views at wave retirement.


Unity XML counts are **total / passed / failed / inconclusive**. Zero skipped. Times below are UTC, starting on 27 December and crossing midnight. Each XML start followed its launch timestamp. The runner's fixture-name check reports unmatched filters when passed namespaces or method names. Verified the full case names and counts directly in NUnit XML.

| Run | UTC | Counts | Evidence |
|---|---|---|---|
| Broad EditMode | 23:27:32–23:29:02 | 7871 / 7854 / 16 / 1 | All nonpasses match AR01 by full name |
| Focused EditMode | 23:43:01–23:43:55 | 1073 / 1073 / 0 / 0 | Both phase and rental orders, pet and simultaneous lethals, 282 ArenaFlow, pool, HUD, AI, save and score |
| PlayMode pilot retest | 23:29:31–23:38:07 | 6 / 6 / 0 / 0 | Two natural attack wins per hero, no movement input to the ability |
| PlayMode interruption and regressions | 23:38:46–23:41:35 | 29 / 28 / 1 / 0 | Ranger preview issue above, four Campaign ownership, two routing, three warnings and 17 shelter checks |
| PlayMode W20 final | 23:44:41–23:53:12 | 15 / 15 / 0 / 0 | All 12 victories with movement unavailable and three corrected interruption cases |
| PlayMode regressions and pin | 23:56:50–00:09:39 | 13 / 13 / 0 / 0 | Six solo wins, three paired pins, solo sequence, three WalkAndRead |
| Final focused EditMode | 00:11:34–00:12:32 | 1198 / 1198 / 0 / 0 | Added two older bag cases, 25 migration and 98 resume tests |

Latest by NUnit full name gives **7,875 / 7,858 / 16 / 1 EditMode** and **54 / 54 / 0 / 0 PlayMode**. The final focused runs had no failures. The 120-revision codec exercise, independent Campaign and Arena saves, settlement, the 24,000-step allocation check and paired recovery allocation probes passed. No compiler error in the final logs. The assisted seed 1 sequence saw solo support at 15, 20 and 25, two seconds on a missed slab at 15 and three on successful baits at 5 and 25. Seed 298 covered the regular objectives and W11 Hazard for all three heroes, including centre, corners and interrupted warnings.

### Existing nonpasses

Every name below also appears in [AR01](Arena-AR01-Verification.md). HeroGrid asserts an older menu and portrait layout. Palette tests cover the existing Essence reader list and serialized player cyan. EnemyHealthBar has two batch DPI size discrepancies. The animator test needs a stationary Editor clock. These sit outside the new boss bands and were left unchanged.

- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame`
- Failed `Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun`
- Failed `Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo`
- Failed `Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild`
- Failed `Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)`
- Failed `Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)`
- Inconclusive `Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock`

### Integrity and limits

The original 1,242-byte profile was copied and parked outside the game directory before Editor testing. All 12 live slot paths and the shelter were clear after the final Editor closed. Restored the original and checked SHA-256 against the initial digest and backup. All 11 other main, backup and temporary paths remained absent. No save files or personal hashes are in the evidence. UnityChecks restored the Editor's TimeManager rewrite. The 37 touched C# files passed the whitespace gate.

The Editor evidence establishes a playable pair in both orders. It does not measure phone frame time, thermal behaviour, touch comfort on hardware or unscripted player success. This price and timing proposal remains subject to G2. Phase 6 engineering is complete, 22 of 30 consolidated tasks done and eight remaining. Stop for owner review before further work.
