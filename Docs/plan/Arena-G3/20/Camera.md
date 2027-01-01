# Commander · muted camera review

[PlayMode sequence](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Commander.cs) in the real Ranger Run camera. Each link gives the Editor frame and combat clock in seconds. Separate W26 reopens reset combat time. Captures are original JPEGs at 720 px high. Reviewed downscaled at phone width, with larger checks on the shot. Run phone4 throughout except for the four Jackal firing frames from phone5. The comparison uses .05 s steps, invulnerable Ranger, disabled auto fire, positioned or held actors and real Core membership. No audio or debug labels needed. Roll eligibility is measured separately in [production](Verification.md#production-and-replay).

## Admission and crossing

| Frames | Reading |
|---|---|
| [before · 348 · 325.1441 s](Camera/before.jpg) → [arrival · 355 · 325.494 s](Camera/arrival.jpg) → [alone · 356 · 325.544 s](Camera/alone.jpg) | Hunt ordinal 10 materializes at the east edge. The square forked pennant and a partial circle arrive together. Isolated at left, the full outline is visible. No self boost. |
| [outside · 365 · 325.644 s](Camera/outside.jpg) → [edge · 366 · 325.694 s](Camera/edge.jpg) → [inside · 375 · 325.794 s](Camera/inside.jpg) | Scorpion at 6.001, 6.000 and 5.999 m. Watch the small upward chevron next to the Hunt mark. The millimetre displacement is subpixel. Core and rendered pin presence resolve the difference. |
| [enter · 376 · 325.844 s](Camera/enter.jpg) → [leave · 377 · 325.894 s](Camera/leave.jpg) → [move-in · 378 · 325.9439 s](Camera/move-in.jpg) → [move-out · 379 · 325.9939 s](Camera/move-out.jpg) → [knockback · 388 · 326.4438 s](Camera/knockback.jpg) | Recipient moves to 4 m then 7 m. Commander moves 2 m toward the stationary ally and 3 m away. A separate 2 m view knockback from 5 m also ended outside. Ring and pin follow the sampled ownership. |
| [outside-pause · 357 · 325.544 s](Camera/outside-pause.jpg) → [outside-resume · 364 · 325.594 s](Camera/outside-resume.jpg) · [boundary-pause · 367 · 325.694 s](Camera/boundary-pause.jpg) → [boundary-resume · 374 · 325.744 s](Camera/boundary-resume.jpg) · [inside-pause · 395 · 326.7437 s](Camera/inside-pause.jpg) → [inside-resume · 402 · 326.7937 s](Camera/inside-resume.jpg) | The modal intentionally masks part of the world. The menu, Skills, tree, suspension and durable hold sequence kept the cue and clock frozen until one resumed step. |

The ground plane carries a thin, broken bone line with a dark edge, no fill. The 40 short chords follow X/Z at Y .025. Each has two quads on opposite sides of the true radius, up to .055 m per side. The live mesh yielded 80 shared-edge samples per source with both endpoints within .00001 m at 4 and 6 m. A 6 m chord bows inward by about .0046 m at its midpoint. Perspective compresses the circle vertically. The world mesh uses the ingested center even while a rig rises. The narrow line is deliberately less prominent than the red danger disks and strips.

## Legal three-effect Hunt and layout stress

At the same instant, Commander Frog 10 covers Armored Bullfrog 8, Haste Jackal 4, an Elite and a marked Scorpion. Stuns hold the grouping. The controlled leap warning adds a red landing disk over the floor. The regular Hunt indicators, native status stamps and HP rows remain visible. The objective readout uses English and the Pseudo table. Landscape cutout at left or right, 60 / 8 px mirrored horizontally, 1% top and 2.5% bottom.

| Width | Cutout | English | Pseudo |
|---:|---|---|---|
| 1080 | left | [crowd-1080-left-en · 393 · 326.6938 s](Camera/crowd-1080-left-en.jpg) | [crowd-1080-left-pseudo · 393 · 326.6938 s](Camera/crowd-1080-left-pseudo.jpg) |
| 1080 | right | [crowd-1080-right-en · 393 · 326.6938 s](Camera/crowd-1080-right-en.jpg) | [crowd-1080-right-pseudo · 393 · 326.6938 s](Camera/crowd-1080-right-pseudo.jpg) |
| 1600 | left | [crowd-1600-left-en · 393 · 326.6938 s](Camera/crowd-1600-left-en.jpg) | [crowd-1600-left-pseudo · 393 · 326.6938 s](Camera/crowd-1600-left-pseudo.jpg) |
| 1600 | right | [crowd-1600-right-en · 393 · 326.6938 s](Camera/crowd-1600-right-en.jpg) | [crowd-1600-right-pseudo · 393 · 326.6938 s](Camera/crowd-1600-right-pseudo.jpg) |

All eight kept the objective chip and controls clear of the main group. The black-backed white flag remains larger than the boost, which shares its pin with a direct cue. The dark-edged chevron stays distinct from a green plus, shield, bolt, crossed swords and orange Hunt diamond. The original small pennant and chevron were hard to distinguish. Widened the flag to 44 units and boost allocation to 26, forked the fly and reserved more vertical space at Elite bars and raised bodies. No marker receives raycasts. Bodies in the parked cluster at right still overlap. In wide views placement can shift the flag above adjacent pins to avoid the Hunt diamond. Direct owner association takes more attention there.

## Repair, attack and death

| Frames | Reading |
|---|---|
| [break · 394 · 326.7437 s](Camera/break.jpg) | White break fragments at the upper left of the group. Armor pin gone, boost remains. |
| [lost4 · 403 · 326.8437 s](Camera/lost4.jpg) → [replaced4 · 425 · 327.9435 s](Camera/replaced4.jpg) → [back4 · 426 · 327.9934 s](Camera/back4.jpg) | Missing Jackal, new bolt at far left outside range, boost returns with approach. Old cue ID rejected. |
| [lost10 · 427 · 328.0434 s](Camera/lost10.jpg) → [replaced10 · 447 · 329.0432 s](Camera/replaced10.jpg) → [back10 · 448 · 329.0932 s](Camera/back10.jpg) | Old circle vanishes. New flag and partial circle at far right, then back at center left. No retained boost at the old location. |
| [wind · 455 · 329.1432 s](Camera/wind.jpg) → [release · 471 · 329.943 s](Camera/release.jpg) → [shot · 475 · 330.1429 s](Camera/shot.jpg) → [death · 476 · 330.1929 s](Camera/death.jpg) | Jackal has wind streaks while moving. The orange projectile leaves the covered shooter and continues one frame beyond source death. Haste bolt remains when flag, boost and line vanish. The final placement separates the source from the Elite in the firing lane. |
| [shield · 743 · 325.594 s](Camera/shield.jpg) → [shatter · 744 · 325.644 s](Camera/shatter.jpg) | Shielded Frog keeps its chevron across the bubble break. A red hostile disk and strip cross the ring. |
| [bull-Chase · 745 · 325.694 s](Camera/bull-Chase.jpg) → [bull-Crouch · 784 · 327.6435 s](Camera/bull-Crouch.jpg) → [bull-Air · 796 · 328.2434 s](Camera/bull-Air.jpg) → [bull-flight · 800 · 328.4433 s](Camera/bull-flight.jpg) → [bull-Land · 806 · 328.7433 s](Camera/bull-Land.jpg) | Bullfrog approaches, loads, rises and lands beside Ranger. Flag clears the raised rig. The outline follows ground travel. The landing disk stays red and distinct. |

## Isolated overlap

[ordinary · 1076 · 325.594 s](Camera/ordinary.jpg) shows a plain Frog below and to the right of Ranger, outside a Bullfrog's 4 m radius. A second 6 m Commander was admitted directly into a spare ordinal. This bypasses the production copy limit for observation.

| Frames | Reading |
|---|---|
| [onlyA · 1077 · 325.644 s](Camera/onlyA.jpg) → [overlap · 1078 · 325.694 s](Camera/overlap.jpg) → [overlap-pause · 1079 · 325.694 s](Camera/overlap-pause.jpg) → [overlap-resume · 1086 · 325.744 s](Camera/overlap-resume.jpg) → [onlyB · 1087 · 325.794 s](Camera/onlyB.jpg) | Travel from the smaller left circle through both into the right circle. One uninterrupted indicator on the moving Frog, including across pause and resume. |
| [both · 1088 · 325.844 s](Camera/both.jpg) → [handoff · 1089 · 325.894 s](Camera/handoff.jpg) → [last-source · 1090 · 325.9439 s](Camera/last-source.jpg) | Three consecutive frames. Remove the left flag then the right. One chevron remains after the first death. None after the second. |
| [equal · 1091 · 325.9939 s](Camera/equal.jpg) → [equal-handoff · 1092 · 326.0439 s](Camera/equal-handoff.jpg) → [equal-end · 1093 · 326.0939 s](Camera/equal-end.jpg) | Two fresh 6 m sources 8 m apart. At the midpoint the right source wins first by ordinal. Killing it leaves one marker without flicker. Last death clears both the marker and remaining perimeter. Corpses have no cues. |

## Isolated offense, native abilities and cleanup

| Frames | Reading |
|---|---|
| [rage · 1361 · 347.3387 s](Camera/rage.jpg) → [frog-Chase · 1378 · 348.1885 s](Camera/frog-Chase.jpg) → [heal · 1404 · 349.4882 s](Camera/heal.jpg) | W26 Normal with extra controlled Berserker Frog, regenerating Scorpion and native Shaman summon. Deliberately exceeds the pressure and healer rules. The red burst becomes fire. Green healing motes share space with a single boost. |
| [frog-Windup · 1434 · 350.9878 s](Camera/frog-Windup.jpg) → [windup-pause · 1435 · 350.9878 s](Camera/windup-pause.jpg) → [windup-resume · 1442 · 351.0378 s](Camera/windup-resume.jpg) → [frog-Strike · 1449 · 351.3877 s](Camera/frog-Strike.jpg) → [bite · 1466 · 352.2375 s](Camera/bite.jpg) → [shaman · 1469 · 352.3875 s](Camera/shaman.jpg) | Moving Frog source bites, then its boosted melee ally attacks. Shaman's native haste registered on the Scorpion. The green plus, chevrons, native status row and swords remain distinct. At point blank the two Frogs can briefly obscure part of Ranger. |
| [last · 1665 · 362.1851 s](Camera/last.jpg) → [recovery · 1666 · 362.2351 s](Camera/recovery.jpg) → [fresh · 1719 · 364.7345 s](Camera/fresh.jpg) | One required Commander left. One step after its death there is no flag or range. The acknowledged W27 opening carries no old indicator. |
| [survive · 2513 · 353.7372 s](Camera/survive.jpg) → [survived · 2522 · 354.187 s](Camera/survived.jpg) | Multiple boosts before time expires. Fading bodies remain after success with no pins or circle. |
| [retiring · 2817 · 325.594 s](Camera/retiring.jpg) → [hunt-reuse · 2825 · 325.794 s](Camera/hunt-reuse.jpg) → [hunt-clean · 2830 · 326.0439 s](Camera/hunt-clean.jpg) → [hunt-fresh · 2872 · 328.1434 s](Camera/hunt-fresh.jpg) | Hunt target completion. Ordinary Frogs use returned rentals beside the fading silhouettes. No attached or detached Commander art survives, including into W27. No tint transfer to ordinary bodies. |

The simulated layouts exercise camera projection and safe areas in the Editor. They leave physical thumb occlusion and actual device readability for hardware review. Native indicators and small pins can be harder to track in superimposed groups. No stale perimeter, doubled boost, input intercept or shared tint appeared in the inspected sequences.
