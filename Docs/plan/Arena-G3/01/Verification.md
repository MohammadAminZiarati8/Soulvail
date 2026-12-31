# G3-01 · Old Croaker's paired hop

**Passed on 31 December 2026.** Tested the changes in this commit against main `c10d4a5e`, Unity 6000.3.23f1 on Windows. The roster, pair chance, stats, cooldowns, phase thresholds, hero data and Campaign settings are unchanged. [Next eligible task](../../Arena-G3-Improvements.md#phase-a) is G3-02.

## What changed

The old warning started the natural 0.90 s Slam while movement used all 2.15 s. Movement could also restart Locomotion. The [AR28–29 warning](../../Arena-AR28-29-Verification.md#counterplay) and [boundary capture](../../Arena-AR28-29/hop.jpg) establish the intended escape space. The old seed 5 trace recorded a lock at 32.802 s and impact at 35.002 s. It did not measure foot contact.

Each paired hop now announces one 2.15 s threat, locks one point and arms the 2.5 m fissure and 6 m perimeter together. The model samples the existing Slam crouch while stationary for 1.25 s. It plays frames 0–27 at 30 fps over the final 0.90 s. Position uses only elapsed flight time. The fissure's absolute deadline also drives the pose, landing and ring. The normal controller reports velocity on open floor. The existing placement intent holds takeoff, crosses overlapping bodies and places the landing. The separate 1.25 s impact-to-commitment interval remains in the pair coordinator.

## Focused checks

The project was unlocked. The pinned Editor ran with `-batchmode -runTests` and filtered NUnit XML. Both processes exited 0. The final logs had no compiler warnings, compiler errors, animation state errors or test exceptions. Times below are UTC. Counts are total / passed / failed / inconclusive. Neither run skipped any cases.

| Mode | Submitted → XML start | Result | Selection and purpose |
|---|---|---|---|
| EditMode | 00:22:54 → 00:23:54 | 69 / 69 / 0 / 0 | `CroakerBehaviourTests` (19) for native combat and chains, `CroakerBodyTests` (7) for authored contact and pooled reset, `EnemyAnimatorViewTests` (28) for shared animation callers, and 15 Arena cases below |
| PlayMode | 00:21:42 → 00:21:58 | 2 / 2 / 0 / 0 | `ArenaOpeningTests.CroakerLanding(False)` and `(True)` for the solo control and live paired rig, controller, hazards and HUD |

The `ArenaFlowTests` methods were `PairedHopSharesTheFissureDeadline`, `PairedHopDiesWithItsOwner`, `PairRaceAndRecovery`, `WarningCannotBeStolenByAThresholdOrLostRental`, `HopLocksInsideTheRimAndDeathRetiresIt` and `PersistentKillRetiresLashOrRingBeforeAnotherHit`. Seed 4 locked at 235.7598 s. The exact case used 62.5 ms steps trimmed to the deadline. The uneven case alternated 73 and 39 ms, crossing takeoff and impact and killing Duneclaw during gather. Checks include a zero step, no retarget, deferred phase, owner death at gather and flight, both pair orders, independent safety interval, rim clamps and late rental events.

## Unity observations

Boot → Menu → Run under SaveShelter, audio muted, Ranger, 50 ms combat steps. The test reused the [AR28 pair setup](../../Arena-AR28-29-Verification.md#editor-method) and its disposable acknowledged W20 opening generated in this session. Seed 4 opened at level 30 with 29 unspent points and 604.8 / 700 boss HP. Controlled placement and 420 damage induced phase three. The harness moved the player between targets, healed between hops and killed Duneclaw at wave time 11.501 s. It kept the player on the slab through impact. These controlled trials measure timing only.

| Hop | Wave lock → impact (s) | Locked XZ (m) | XZ error (m) | Damage, fissure and ring frame | Completed pose sample |
|---|---|---|---:|---:|---:|
| Corner | 5.650 → 7.800 | −16.50, −16.50 | 0.0000 | 1825 | 1826 |
| Slab | 9.051 → 11.201 | 3.43, 2.37 | 0.0000 | 1893 | 1894 |
| Survivor | 12.451 → 14.601 | 3.43, 7.37 | 0.0000 | 1962 | 1963 |

[Pose and body samples](poses.txt) use simulation seconds from lock, metres and Unity frame numbers. The first physics pass following LateUpdate reads the completed pose before the next simulation update. In every paired case the preceding pose was 25.50 with the left foot still raised, then 27.00 at 2.1501 s. Each hit took 12 HP. The first completed sample was within one rendered frame. The body stayed within 0.1 m through 0.30 s of recovery while the visible ring grew by more than 1.5 m. No early touchdown, retarget or post-impact sliding was observed. Pausing mid-gather held simulation time, position and clip frame.

- Corner at [lock](chain-1-0000ms.jpg), [0.60 s](chain-1-0600ms.jpg), [1.25 s](chain-1-1250ms.jpg), [1.95 s](chain-1-1950ms.jpg), [2.10 s](chain-1-2100ms.jpg), [2.15 s](chain-1-2150ms.jpg) and [2.45 s](chain-1-2450ms.jpg).
- Slab at [lock](chain-2-0000ms.jpg), [2.10 s](chain-2-2100ms.jpg) and [impact](chain-2-2150ms.jpg). The 27.45 m test relocation puts takeoff off camera. The perimeter remains visible. Croaker obscures the player standing directly under it at contact.
- Survivor at [0.60 s](chain-3-0600ms.jpg), [1.95 s](chain-3-1950ms.jpg), [impact](chain-3-2150ms.jpg) and [ring expansion](chain-3-2450ms.jpg).
- Inspected [left inset, English](floor-ranger-gather-1080-left-en.jpg) and [right inset, Pseudo](floor-ranger-gather-1600-right-pseudo.jpg). Both inset directions and both languages passed at 1080×720 and 1600×720. The wall masks short parts of the perimeter at the corner. The open side and controls remain clear.

The [W5 solo](solo-1-0900ms.jpg) used seed 9. A separate control on the original production sources with this test harness passed 1 / 1 / 0 / 0 (00:09:28 → 00:09:49 UTC). Both builds covered 5 m in 0.9001 s with zero final XZ error, no outer preview and matching foot heights. Both reported Locomotion at the sampled solo instants. The paired Slam override is deliberately absent there. Campaign coverage used the native behaviour and rig tests.

## Corrections and limits

- Initial EditMode failures in `PairedHopSharesTheFissureDeadline(False/True)` required comparing the stored float deadline and acknowledging the first-kill journal. `PairedSlamCannotFollowTheBodyThroughThePool(False/True)` now invokes the pose method directly because EditMode rejected the lifecycle message.
- The first `CroakerLanding(False)` placed the player in the solo controller's path. Moving 2 m off centre kept the player inside the fissure and enabled the baseline comparison. `CroakerLanding(True)` initially failed to reserve at −17.4, −17.4. The test used a reachable corner and checked the paused clip directly, allowing 1 cm for foot variation. Controller deflections of 0.222 m at the player and 0.102 m near Duneclaw led to the crossing check, including Duneclaw's 1.10 m radius and 0.04 m skin. Repeated the affected checks after correction.
- SaveShelter restored the original SHA-256 values for `arena.json` (`631adc0e4788768322b1305a72939702bf26819930f89b108413c769c4008708`) and `profile.json` (`8a50e5a2bee45670f25f59f6654efad9a8bbf9575b64392c9d39fc03df63a6a6`). The absent `run.json` stayed absent. No shelter remained.
- No required check is outstanding. The trial uses simulated safe areas and scripted positions. Body-crossing steps use direct placement, which reports zero velocity for those steps. Recheck clearance if the Duneclaw controller changes. Device feel and broader balance are untested. Full suites, balance runs, seven paths and the 12-case reference matrix were outside this check. Pair admission remains at G3-55.
