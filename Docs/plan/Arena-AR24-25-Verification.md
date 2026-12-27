# AR24–25 verification — Arena objectives and ground strikes

27 December 2026 · `main` at `9019a23f` plus this change · [task card](Arena-Implementation.md#phase-5--encounter-variety)

## Scope and decisions

The seven regular objectives now share the existing wave chip. Hazard is a full-clear wave. A strike has no enemy identity, XP or separate victory condition. The floor is still the neutral AR09 greybox. Public Arena entry and Resume remain disabled. All launches here use the test harness. No changes to hero tuning, Campaign data, save schema, camera, bosses or packages.

### Draw, cost and persistence

- [Composer](../../Assets/_Project/Core/Director/ArenaComposer.Mix.cs) adds Hazard at weight two on refills from W11. Every fifth slot remains a boss. An accepted four- or six-card block finishes with its saved remainder. The next eligible refill uses seven. A restored opening rebuilds the reserve from the wave and objective, with no new saved field, RNG call for placement or saved mid-warning state.
- Threat is integral, so round the 15% reserve **up**. Count it once in planned cost and remove it from concurrent body capacity measured in threat points. Existing body, summon, role, child, XP and kill rules still apply. Seed 298 W11 spends 70 on 11 bodies plus 13 reserved out of 84, leaving one point unused.
- [Draws by wave](Arena-AR24-25/distribution.csv) cover 1,004 seeds (0 through 999, −1, −505 and both signed 32-bit extremes) through W100. Of 100,400 slots, 20,080 were bosses. The 80,320 regulars comprised 17,675 Normal, 13,337 Horde, 10,382 Ambush, 9,873 Elite, 9,878 Survival, 9,776 Hunt and 9,399 Hazard. No early or boss Hazard. The bounded fallback ran 334 times including 39 Hazards.
- The [100-wave control](Arena-AR24-25/century.csv) uses the existing assisted Ranger seed 0 driver with simulated positions, opening restores, healing and controlled kills. All ten Hazard waves finished with body spend equal to the body plan and zero placement stall reports. This measures progression, accounting and cleanup. The Editor walks below exercise physical escape.

### Lock and damage contract

[Core](../../Assets/_Project/Core/Combat/ArenaStrike.cs) owns one strike slot per Arena run. The first attempt is at 1.5 s of combat. An unsafe attempt waits 0.25 s before retrying. An invalidated lock disappears immediately and waits a second before trying again. Only impacts count toward four. The next warning starts at least 4.5 s after the preceding impact. Only unpaused combat advances these clocks.

The 2.5 × 10 m strip stays inside the ±18 m floor and keeps its locked centre and axis. Try both short exits and the orthogonal strip. An exit clears the edge by the hero radius (0.495 m) plus 0.15 m. Pull the destination inward at the corner seam. Both endpoints must be inside the radius-adjusted bounds and the approach must be traversable. Cap the speed at the lower of live walking speed and 3 m/s, below the current 3.1 m/s slowest baseline. Reserve 0.4 s for reaction, reversal and frame boundaries. That leaves at most 3.3 m. An unavailable route query, immobilization or insufficient speed prevents a lock.

At lock and during the warning, protect the selected segment against live bodies, melee reach, imminent leaps, ranged windups, hostile landing discs due through impact and pending reflected attacks. Active lanes, shockwaves, fissures or thorns veto the strike. A new conflict cancels the warning. No retargeting. The guarantee is a reachable walk from the lock point. Players can still choose a different, dangerous route. Conservative vetoes can reduce impact frequency under crowd pressure.

At 1.5 s the inclusive player-centre test reuses `LaneSystem.Contains` on the same dimensions the view receives. One call to `PlayerCombat.ApplyDamage` for 8 base damage uses the existing protection order. The 0.5 s fade cannot damage. Recovery and teardown hide both stages. [Focused cases](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Strike.cs) check the exact boundary and 1 mm misses, four near-limit corners, one open alternative amid shots, four blocked exits, speed and navigation refusal, new threats, zero delta, a 10-point shield leaving two, a roll, prior-hit immunity, spacing, the cap, last kill and teardown.

### Presentation

`HudPresenter` reserves space for the 142 dp Arena chip and refreshes shield absorption. `StageReadout` uses wave number and objective with remaining bodies, designated Hunt targets or ceiling seconds for Survival. During rest it switches to the upcoming wave and a countdown. Existing Hunt markers track identities. English and Pseudo have matching keys. The regular Campaign readout stays on its own path.

`ThreatArrows` projects a broad blade for melee and a fletched dart for ranged. Nearby bearings merge and retain both shapes. Rest sectors become exact arrival rings through `TelegraphRings`. Withdrawal removes the old position before a replacement starts. New graphics ignore raycasts. The top row, stick and skill areas have reserved space. [View](../../Assets/_Project/Game/Views/ArenaStrikeView.cs) reuses the fissure mesh and material source with a procedural split, toothed sides and continuous outline below attack tells. One scoped quad handles warning, impact and fade. No new screen, final art or prefab dependency.

## Editor runs

Windows Unity 6000.3.23f1. No attached project was available through the CLI and the relay tools were absent. Used the repo's [batch runner](../../Tools/UnityChecks.cs) with `--restore-time-manager` on unlocked main. The PlayMode tests run Boot, actual scenes and controllers, the game camera and HUD. These are scripted Editor inputs, capture surfaces and safe-area overrides. No phone, physical rotation or human touch latency measurement.

[WalkAndRead](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Strike.cs) starts a disposable hero with a separate Jungle checkpoint and seed 298. Assisted healing and guard-piercing kills advance W1–10. All three heroes visit every regular type. The W10 rest shows [the next wave and two mixed sectors](Arena-AR24-25/ranger-rest.jpg). The layout matrix uses Ranger, muted audio, both orientations of a 60/8 px simulated cutout with 1% top and 2.5% bottom insets, and the shipped English or Pseudo table bound to the objective readout. Pseudo exercises the changed HUD strings. The rest of the UI retains the normal locale. Camera captures include the game HUD with no debug overlay. The independent pause canvas is outside the captures.

| First shown | Objective | 1080 × 720, left inset, English | 1600 × 720, right inset, Pseudo |
|---|---|---|---|
| W1 | Normal | [Narrow](Arena-AR24-25/ranger-Normal-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Normal-1600-right-pseudo.jpg) |
| W3 | Ambush | [Narrow](Arena-AR24-25/ranger-Ambush-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Ambush-1600-right-pseudo.jpg) |
| W6 | Horde | [Narrow](Arena-AR24-25/ranger-Horde-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Horde-1600-right-pseudo.jpg) |
| W7 | Elite | [Narrow](Arena-AR24-25/ranger-Elite-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Elite-1600-right-pseudo.jpg) |
| W8 | Survival | [Narrow](Arena-AR24-25/ranger-Survival-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Survival-1600-right-pseudo.jpg) |
| W9 | Hunt | [Narrow](Arena-AR24-25/ranger-Hunt-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-Hunt-1600-right-pseudo.jpg) |
| W11 | Hazard | [Narrow](Arena-AR24-25/ranger-lock0-1080-left-en.jpg) | [Wide](Arena-AR24-25/ranger-lock0-1600-right-pseudo.jpg) |

All 56 combinations were captured and reviewed. [Frame inventory](Arena-AR24-25/frames.csv) identifies the retained originals. The [Pseudo Survival countdown](Arena-AR24-25/ranger-Survival-1080-right-pseudo.jpg) fit the narrow chip, and [Hunt](Arena-AR24-25/ranger-Hunt-1600-left-en.jpg) showed a distinct mark. Checks assert one line per field, no overflow, correct number, ceiling for fractional seconds, safe bounds and noninteractive graphics. The header has little spare width for longer translations. Existing health, skill arc and stick remained visible.

### Escape and interruption

For each W11 walk, spend the movement skill before lock and position the hero at the centre or (±17, ±17). Reopen the real saved W11 between corners. Use 50 ms simulation steps. Wait 0.35 s after lock, then walk along X away from the strip via gamepad or the floating stick's pointer down, drag and release in the southeast. No teleport, heal or movement skill during the walk. The centre case opens pause, the skill screen and back during the warning. Combat time and the cue remain at lock until resume.

[Measured walks](Arena-AR24-25/walks.csv) record each starting point, locked strip, position at impact and cooldown values. Positive cooldown at lock and crossing, inactive movement skill throughout, unchanged HP, one impact at 1.500 s and a hidden view after fade on all 15. Dervish recharges before impact, after crossing. A live summoned frog supplies a target for [returning axes](Arena-AR24-25/beastmaster-lock0.jpg) and [crescents](Arena-AR24-25/dervish-trail.jpg). Both sides and the centre split stay visible around the weapons and hound. The [impact](Arena-AR24-25/ranger-impact.jpg) flashes without another damage pulse. Each hero also cycles the same quad through 104 additional warning, fade and hide sequences.

The [northeast leap](Arena-AR24-25/ranger-overlap3.jpg) aims during the warning but lands later. In the southeast a [panther lane](Arena-AR24-25/ranger-overlapLane.jpg) cancels the strip for Ranger and Beastmaster. Reopen again and remove that panther on materialization for their [unobstructed walk](Arena-AR24-25/ranger-overlap4.jpg). Dervish clears the original southeast case. This separates guaranteed withdrawal from the cooldown walk. The production hazard receives no test exception.

### Integration and save compatibility

The three seed 9 victory controls reached W6 and settled at 550 from 500. The integration selection also covers defeats, recovery edges, companion displacement, routing, warning pools, class paths, boot, frame order, Campaign sandbox and save shelter. The [mixed-wave driver](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Mix.cs) writes five branches using `SOULVAIL_AR17_PASS=write` and an external `AR17_DIR`. A separate Editor process reads them with `read`. The W12 promoted pair and W14 Brood cases use seeds 7 and 189 because the previous seed 19 W12 and seed 27 W14 now draw Hazard and Horde. The original seed 19 and 27 controls remain. In the seed 19 W12 Hazard, ten arrivals spent 78 plus 14 reserved out of 92, paid 664/664 XP and completed in 12.70 s without a stall. The successor was Normal.

## Verification record

[Submissions and UTC times](Arena-AR24-25/jobs.csv) · [every filter and matched count](Arena-AR24-25/filters.csv) · [all earlier failed case names](Arena-AR24-25/failures.csv)

Under Workflow §2 the focused set covers the scheduler, combat protection, targeting and hostile timing, deterministic composition, disk and migration callers, XP and settlement, live HUD and presentation, input, and shared Campaign callers. New failures expanded the set to the enemy view pool, model, support views and class skills. Every submitted filter in the ledger matched cases in fresh NUnit XML with start UTC after submission. For fully qualified methods UnityChecks incorrectly prints a zero-fixture diagnostic after the NUnit summary. Counts here use actual test-case names. Two compilation attempts produced no fresh XML and are excluded. They exposed a missing content import and a span enumerator in a coroutine. The final implementation uses a synchronous helper.

| Selection | Total | Passed | Failed | Inconclusive | Skipped |
|---|---:|---:|---:|---:|---:|
| EditMode, 40 fixtures (`finaledit`) | 1316 | 1316 | 0 | 0 | 0 |
| PlayMode, integration and five writers | 119 | 118 | 1 | 0 | 0 |
| PlayMode, independent readers and three walks | 8 | 8 | 0 | 0 | 0 |
| PlayMode, seven skill paths and pool after fix | 8 | 8 | 0 | 0 | 0 |
| EditMode, eight view and HUD fixtures after fix | 132 | 132 | 0 | 0 | 0 |
| **Distinct EditMode cases, latest outcome** | **1382** | **1382** | **0** | **0** | **0** |
| **Distinct PlayMode cases, latest outcome** | **122** | **122** | **0** | **0** | **0** |

The five writer and reader cases have the same names but different branches. Both passed. They exercised 66 waves and eight separate opening replays across the five branches. Focused reruns overlap the larger selections. No whole-suite rerun. All 841 matching AR01 cases kept their passing outcome. None of the unrelated AR01 failures, skips or inconclusive cases was in the final selection. No new unresolved compile, import or Console error in the checked paths.

### Findings and corrections

- Seven-card draws changed the plateau Elite case. Seed 5 supplies W52 Elite in place of seed 7. The claims, summon and 18-body assertions remain intact. Added a six-card compatibility control alongside the existing four-card coverage.
- An enemy removal incorrectly destroyed pooled arrival markers. Disposal now owns destruction. Regression checks retain a mixed marker across despawn, separate the remaining shape on withdrawal, move the bearing, protect the header and release on cancellation and disposal. A 104-cycle ring check keeps attacks live while warnings relocate. The updated indicators point back to the ring even when placed below it. The final images confirm clearance.
- Early walks flagged overly broad windup vetoes. Use earliest potential shot arrival and committed leap time. The later southeast cancellation was correct. The fixture now checks it and separately clears the panther after it actually spawns. The original attempt removed it too early. Dervish needed no intervention.
- `MixedSkills("bladedancer")` exposed an existing Shaman support pulse being reparented during scene deactivation. The view hides it immediately, parks it on normal pool return and releases a detached pulse on destruction. The first EditMode regression used Unity lifecycle messages unsuitable for EditMode. It now invokes the two callbacks directly. Repeated all seven skill cases and the mixed pool, plus Shaman, neighbouring view and HUD fixtures.

### Save isolation and limits

The original profile was copied, hashed and parked outside the live directory before the first run. The two other slots and all nine staging or backup paths were absent. Twelve disposable controls covered profile, Campaign and Arena with plain, .tmp, .bak and .backup names. PlayMode used SaveShelter. Checks during execution matched all twelve sheltered hashes and the Unity owner PID. After exit all controls matched again, the shelter was absent, and both protected copies matched the original SHA-256. Restored the profile, verified its live hash and all eleven original absences. No real save, replay file, identifier or user digest is included.

Whitespace verification on 29 changed C# files, local links and Git whitespace checks passed. The captures establish Editor readability with simulated landscape insets and muted sound. Physical Android readability, device performance and player reaction times remain unmeasured.

**AR24–25 complete.** Phase 5 is complete. 19 of 30 tasks are done, 11 remain. G1 is approved and G2 is pending. AR26 requires separate authorization. Neither Arena entry nor public Resume is enabled.
