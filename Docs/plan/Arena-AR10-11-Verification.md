# AR10–11 verification · Opening plans and safe arrivals

25 December 2026 · Windows Unity 6000.3.23f1 · clean `main` base `df33b894` plus this change · [Implementation task](Arena-Implementation.md#phase-3--first-playable)

## Scope and reading

AR10–11 is one consolidated task. The [first run examples](Arena-Design.md#the-first-ten-waves) give the teaching order. The [pressure table](Arena-Implementation.md#pressure-and-placement) gives budgets and limits. The fixed recipes below are engineering choices within those ranges. The owner has deferred visual identity. The floor, markers, baked surface, GUIDs, controls and FollowCamera are unchanged.

[AR02](Arena-AR02-Verification.md) keeps the stage boundary. [AR03](Arena-AR03-Verification.md) and [AR04](Arena-AR04-Verification.md) govern failed reads and access. [AR05](Arena-AR05-Verification.md) supplies the frozen draw. [AR06](Arena-AR06-Verification.md) and [AR07–08](Arena-AR07-08-Verification.md) own routing and settlement. [AR09](Arena-AR09-Verification.md) supplies the test floor. The production session remains stopped for Arena. Only isolated fixtures run these components.

## Catalog and pressure

[Arena.asset](../../Assets/_Project/Data/Modes/Arena.asset) keeps `mode.arena`, `arena.greybox`, the existing Frog and the unlisted flag. The roster's introduction field records first wave eligibility on this fixed floor. The mode still has no stage progression. [ArenaComposer](../../Assets/_Project/Core/Director/ArenaComposer.cs) checks the source rosters by ID, the opening whitelist, exact costs, behaviour, split and Elite exclusions, radius, integral native XP and base-depth scaling. There is no prototype, summon, caster, boss or Elite slot. No XP allocation, reward or score decision was added.

| Source | ID | Introduction | Threat | Native XP |
|---|---|---:|---:|---:|
| [Jungle](../../Assets/_Project/Data/Modes/Jungle.asset) | `enemy.frog` (F) | 1 | 4 | 18 |
| Jungle | `enemy.pitcher` (P) | 2 | 7 | 21 |
| [Sunscar](../../Assets/_Project/Data/Modes/Sunscar.asset) | `enemy.scorpion` (S) | 3 | 4 | 18 |

| Wave and card | Ordered groups | Lead and change | Cap | Paid / budget | Utilization |
|---|---|---|---:|---:|---:|
| 1 Normal | FFFFF | One side | 6 | 20 / 20 | 100% |
| 2 Normal | FFF · PFF | Adjacent to the first lead. P enters from a neighbouring side. | 6 | 27 / 27 | 100% |
| 2 Horde | FFFF · FP | Same angles. Five of six low-cost melee, two pulses. | 6 | 27 / 27 | 100% |
| 3 Normal | SSSS · SSSS | A new lead, same edge for both groups | 7 | 32 / 35 | 91.43% |
| 3 Ambush | SSSS · SSSS | A new lead and a distinct adjacent flank | 7 | 32 / 35 | 91.43% |
| 4 Normal | FSFSP · SFSP | Change the lead again, then swing to an adjacent edge. One Pitcher trails each line. | 8 | 42 / 44 | 95.45% |
| 5 | Reserved | No plan or random draw | — | — | — |

The three and two remaining points cannot buy the cheapest eligible addition. A block spends 121 / 126 (96.03%) on 28 bodies. Threat uses the shipped integer costs. [ThreatBudget](../../Assets/_Project/Core/Director/ThreatBudget.cs) checks 1.00 HP, damage and speed at depth one. Stage counts, Ordeal adjustments and depth budgets do not enter these cards. The concurrent limits apply to active hostiles including summons, reservations and additional outstanding hostile claims. Registry capacity also protects unrecycled bodies. The director checks live plus reserved cost and a three-shooter ceiling before admission. The second group can wait for headroom even after it becomes eligible.

## Determinism and persistence

[ArenaWavePlan](../../Assets/_Project/Core/Director/ArenaWavePlan.cs) holds at most 40 entries. Wave, group and spawn ordinals are one-based. The first group starts at zero. The second has a stored schedule of 8 s, eligible earlier at ≤45% of the previous required count after 3 s. Unreleased entries count as remaining. Timing starts at the first possible signal, so an initially blocked floor cannot compress the Ambush.

Waves 2 and 3 each take one binary card draw. Each wave takes one to eight Spawn draws for rotations and reflections. The second lead is adjacent to the first. The third avoids both earlier leads. The fourth avoids both Ambush edges or the last two leads for Normal. Repeated direction rejection triggers a stable scan of the same validated card. At most two of four directions are excluded. Orientation exhaustion is therefore unreachable for valid history. Authoring lacking a legal recipe fails before any draw. Retry events carry seed, wave, draw count, selection and fallback status.

The last two signatures encode template wave, objective and orientation in chronological order. There is no later-wave bag or boss history yet. `Freeze` copies into the existing [ArenaPlan](../../Assets/_Project/Core/Save/ArenaPlan.cs) at a save boundary. Restore validates the stored template and history, copies resolved ordinals, restores all five positions and spends zero draws. Earlier AR05 fixture records still pass their own storage and settlement checks. The new director only accepts supported opening templates. It never silently substitutes a draw. Profile v6, Campaign v8 and Arena v1 rules 1 are unchanged.

### Measured opening sweep

[ArenaComposerTests](../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) drew seeds 0–999 in the Unity Test Runner against the Boot catalog. All 4,000 plans matched a parallel simulation restored after each draw. All four leading edges appeared at each wave. All blocks included both places by wave 3 and reserved wave 5. Wave 2 had 523 Normal and 477 Horde. Wave 3 had 497 Normal and 503 Ambush. Total spend was 121,000 / 126,000. There were 9,034 Spawn draws, 1,459 plans with retries and 20 fallbacks (0.50%). No dead ends. The final sweep includes the fourth-wave Ambush flank exclusion. The earlier 24-fallback measurement predates that refinement.

The fixture advanced an independent stream by the recorded draw count and compared every post-draw state and the next sample. Offers, Affixes, Drops and Misc did not advance. A forced constant draw spent eight failed trials plus one card draw on wave 2 and resolved the East Normal fallback at 27. Empty, missing, summon-only, prototype, invalid price and corrupted saved-template probes refused unsafe inputs. Disk replay of seed −505 covered revisions 1–8 through the fourth opening, including two-entry history.

### Ten Test Runner traces

Numbers in parentheses are Spawn draws. Arrows mark the other sector used by the Pitcher on wave 2 or the second group on waves 3 and 4. Each column uses the exact ordinal sequence, cost and timing above. For seed 0, wave 4 ordinals 1–5 are East F, S, F, S, P at group time 0 and 6–9 are South S, F, S, P at group time 8. None of these ten used the fallback.

| Seed | 1 Normal | 2 | 3 | 4 Normal |
|---:|---|---|---|---|
| 0 | N (1) | Normal E→N (3) | Ambush W→N (5) | E→S (1) |
| 1 | E (1) | Normal N→W (2) | Normal S (4) | W→S (7) |
| 2 | W (1) | Horde N→W (2) | Normal S (4) | W→S (2) |
| 3 | W (1) | Normal S→E (2) | Ambush E→S (7) | W→N (2) |
| 4 | E (1) | Normal S→W (3) | Normal N (2) | E→S (3) |
| 5 | S (1) | Normal E→S (2) | Ambush W→N (2) | S→E (1) |
| 6 | S (1) | Horde W→S (2) | Normal N (6) | S→W (1) |
| 7 | W (1) | Horde S→W (3) | Normal N (3) | E→N (1) |
| 8 | E (1) | Normal S→E (3) | Ambush N→E (2) | W→S (1) |
| 9 | E (1) | Horde S→E (2) | Ambush W→S (3) | N→E (2) |

## Placement

[ArenaSpawns](../../Assets/_Project/Core/Director/ArenaSpawns.cs) copies each wave at admission, owns a bounded reservation per ordinal and binds the returned agent ID. It uses [SpawnDirector](../../Assets/_Project/Core/Director/SpawnDirector.cs) XZ geometry and constants. Placement takes zero random draws. The immutable saved sector remains a preference through every retry.

- Require the 12 AR09 positions in North, East, South, West triples at ±16 and offsets −9, 0, +9. The centre and boss pads are excluded. Rotate the first candidate by ordinal. Search the preferred side, then clockwise, counterclockwise and opposite. The last two first-wave Frogs initially wait for their side to open. After 2 s use pad order 0–11. A blocked request over 3 s emits one stall event. A later reservation yields if it holds the only recoverable pad or slot.
- [SnapshotBuilder](../../Assets/_Project/Game/Adapters/SnapshotBuilder.cs) supplies the current bounds, exact navigation samples within 1 mm horizontally, a clear NavMesh ray, direct sight and a swept cover check. The director rechecks on each unpaused tick and immediately before spawning. Hero clearance is ≥6 m, mutual spacing ≥2 m or the summed radii if larger. Enemy envelopes include 10% skin. Escape checks use a 0.495 m hero and conservative 0.6 m companion envelopes. At least one edge remains unwarned and a cardinal 2 m walk must be open past living bodies, pets and minions. A released pad cools down for 1 s.
- A reservation signals for at least 1 s. The next warning and next release each have a separate 0.35 s minimum gap. Unsafe reservations are withdrawn and a replacement starts from zero with the same ordinal. Paused frames retain the frozen warning. Cancel, disposal and scene teardown retire it. [TelegraphRings](../../Assets/_Project/Game/Views/TelegraphRings.cs) draws a visible 55% starting diameter growing to the full 2 m. [ThreatArrows](../../Assets/_Project/Game/Presentation/ThreatArrows.cs) projects off-camera warnings with the existing danger arrow.
- [ArenaSpawnsTests](../../Assets/_Project/Tests/Game/Arena/ArenaSpawnsTests.cs) covered both sides and equality at the 6 m, 2 m, 1 s and 0.35 s limits, partial, repeated and complete blockage, one-pad recovery, a late first Ambush, closed exits, invalid floor, summons, pressure and claims. Repeated occupation preserved the next stream state. AllocationAssert.None passed 10,000 four-wave compositions and 1,000 warmed spawn, warning and cleanup cycles. Snapshot freezing and JSON are outside those loops.

## Editor review

[ArenaWarningTests](../../Assets/_Project/Tests/PlayMode/ArenaWarningTests.cs) uses a sheltered Boot profile, the disabled Arena launch route, one real floor from ArenaPool and independent Core components. A test event raises the floor. The normal RunSession stays stopped. The driver syncs transforms, builds the snapshot, ingests positions, advances reservations and checks the actual EnemyViews and pooled rings. At cap the fixture removes the first body to provide headroom. It makes no kill, clear or score assertion.

The movement probe drives the player controller north at 10 m/s through the centre warning to the edge, then holds position. Beastmaster's Hound occupies a second promised pad. Both withdrawals must happen before materialization. A replacement gets a full countdown. The test records the latest promise for each ordinal and compares actual XZ positions within 1 mm. All twelve real NavMesh approaches are queried. The bounds probes include the 2 m wall margin at 1.999, 2 and 2.001 m. Each scene repeats twelve rent/cancel cycles, checks a zero-delta hold, disposes with a reservation up, unloads and checks for surviving views.

| Capture from the test camera | Observation |
|---|---|
| [Narrow first signal](Arena-AR10-11/WarningNarrow.png) and [release](Arena-AR10-11/ReleaseNarrow.png) | At 601 × 600 the initial red-orange disc has a distinct outline on the grey floor. The Frog occupies its centre between the two remaining signals. |
| [Wide first signal](Arena-AR10-11/WarningWide.png) and [release](Arena-AR10-11/ReleaseWide.png) | At 1440 × 600 the marker retains its height and the two wings are clearly separated. |
| [Ranger at the centre marker](Arena-AR10-11/Relocation.png) | The threatened centre has gone clear. Warnings remain on the wings. |
| [Beastmaster camping with Hound](Arena-AR10-11/Hound.png) | The right marker now holds the Hound. Its ring is gone and the left marker remains visible. |
| [Dervish at the mixed opening](Arena-AR10-11/Mixed.png) | East-side Frog and Sand Scorpion visible. The follow view covers part of the encounter. The catalog and view assertions cover every ordinal, including the Pitchers outside this crop. |

The PNGs are game-camera renders. They exclude screen-space overlays. The fixture separately verifies the existing off-camera arrow count on warning and cancellation with a settled projection. Both landscape rotations share the same projection. Hardware rotation, cutouts, touch ergonomics and human recognition under fire remain unverified.

### Iterations and investigation

- EditMode `31e86738` reported 180/182. `GreyboxTests.AxesReturnAndCoverSensitiveShotsStopAtEveryWall` and `GreyboxTests.ReimportResolvesOneUnlistedFloorOutsideEveryStageRoster` failed because the shared authoring contract rejects three introductions at stage 1. Assigned the three intended introduction ordinals to Arena alone. No change to ModeSpec. A test helper then used an unavailable NUnit constraint (`25aeb371`, no tests ran). Replaced it with supported equality alternatives. After confirming Editor exit the orphaned lock went to the temporary backup directory.
- EditMode `0f0d00fc` passed 341/341 and `bd4b4ec0` passed 383/383. Review found that a later warning could occupy the only pad available to the first ordinal. It now yields the reservation. A regression test leaves exactly that pad clear. Additional checks exercise live threat, first signal delays and early group overlap.
- PlayMode `c36e1dd7` reported 17/20. `ArenaWarningTests.WarnMoveReleaseAndUnload` failed for character.ranger, character.beastmaster and character.dervish. The fixture checked the off-camera arrow before the camera had followed the player. It now waits for the real camera and verifies the marker is outside the viewport before checking the arrow. All three passed on `fb6c53e7`. The final run adds per-ordinal checks and clearance boundaries.

### Warning duration

The fixture measures realtime between active frames with the first ring drawable, in view and live until the body exists. It excludes the separate three-frame pause and capture setup. Simulation uses the same deltas capped by SnapshotBuilder. All six final samples lasted 61 frames and met the ≥1.0 s requirement. The timed check uses a settled Ranger, Beastmaster or Dervish at (0,8) and the North centre marker (0,16). The movement pass uses scripted 50 ms steps.

| Hero | 601 × 600 visible and simulated seconds | 1440 × 600 visible and simulated seconds | First replacement XZ | Simulated warning after restart |
|---|---:|---:|---|---:|
| Ranger | 1.001587 | 1.001534 | (9,16) | 1.000000 s |
| Beastmaster with Hound in the movement pass | 1.016569 | 1.016742 | (16,0) | 1.000000 s |
| Dervish | 1.016418 | 1.016662 | (9,16) | 1.000000 s |

## Verification scope

The worktree was unlocked and Unity status showed no open project. [UnityChecks](../../Tools/UnityChecks.cs) launched separate local batch jobs. XML times are UTC on 24 December, local date 25 December. The selected fixtures cover the new rules, shared callers, real authoring, rendering, state and disk boundaries. They isolate this scope without a full release suite.

- EditMode `2270a783` covered 37 fixtures. Core coverage included ModeSpec, SpawnDirector, StageXpAllocation, ThreatBudget, WaveComposer, WavePlan, ArenaScore, RunSessionResume, WorldSnapshot, ArenaSnapshot, TestStart and StageFlow. Game coverage included ArenaDisk, ArenaReload, ArenaSettlement, LineOfSightSense, OpenGroundSense, PlaceWriter, SaveWriter, SeededRandom, ShardWriter, SnapshotBuilder, ArenaComposer, ArenaEntry, ArenaPool, ArenaSpawns, ArenaView, Greybox, ContentValidation, ModeDefinition, ArenaLaunch, Installer, ResumeFlow, CampaignProgression, TestStartPanel, ThreatArrows and TelegraphRings. Append `Tests` to each fixture name.
- PlayMode `ef662cb0` covered ArenaRoutingTests (2), ArenaWarningTests (3), BootSmokeTests (15), FrameOrderTests (21), GreyboxTraversalTests (3), PoolingLifecycleTests (6) and SaveShelterTests (17). These include Test Start, Continue, original hero selection, inactive checkpoint bytes, prepared recovery, paid settlement, Boot and Run recreation, movement skills and pets. The isolated materialization pass exercises the real spawn and view pipeline with seed 0. No production combat tick was added.
- [AR01](Arena-AR01-Verification.md) recorded failures outside this selection. None of the selected final cases failed or needed an exclusion. The Campaign and Descent composers, their draw order, pricing, timing and release paths remain unchanged. The only change inside SpawnDirector exposes its existing pure squared-distance helper to its assembly.

### Final counts

| Mode and XML directory prefix | Submitted UTC | XML start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| EditMode · `2270a783` | 23:22:23 | 23:24:14 | 986 | 986 | 0 | 0 | 0 |
| PlayMode · `ef662cb0` | 23:30:41 | 23:31:02 | 67 | 67 | 0 | 0 | 0 |
| EditMode · `1463332c` | 23:36:10 | 23:36:34 | 63 | 63 | 0 | 0 | 0 |

The final EditMode extension covered ArenaSpawnsTests (37), ArenaComposerTests (11) and SnapshotBuilderTests (15). It added 13 cases and repeated 50. De-duplicating by full NUnit name gives **999 EditMode and 67 PlayMode passes**, 1,066 distinct cases. No failing, skipped or inconclusive case remains in these filters. No new compiler diagnostic or unexpected Console exception was observed in the final jobs.

The first extension run `c157ccf4` passed 62/63. `ArenaSpawnsTests.OneEscapeLaneNeedsTheCombinedControllerRadii(0.0f,True)` computed its nominal contact in one expression. Rounding the skin-inclusive envelope to the same float passed to the lane check gives 0.440000027 m and a combined 0.935000062 m. The revised fixture tested 0.9340001, 0.935000062 and 0.936000049 m with the expected blocked, open and open results. Production geometry was unchanged. Other additions covered the cooldown either side of 1 s, scan at 2 s, stall strictly after 3 s, and comparing subsequent cards after full blockage, pet relocation and release. The final sweep logged all 20 fallback seeds, including seed 28 wave 2, seed 172 wave 3 and seed 247 wave 4.

## Save integrity and remaining work

The initial live inventory contained only an 870-byte `profile.json`. A separate verified copy remains at `%TEMP%/ar1011-soul-c28701/backup`. The original was parked outside the live directory. Twelve disposable sentinels covered the three slots and their .tmp, .bak and .backup paths. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) protected those paths in PlayMode. Disk probes used temporary directories. After Editor exit all twelve hashes matched. The restored profile and independent backup both matched the initial SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. No Campaign or Arena checkpoint, staging file or pending shelter remained.

The whitespace gate passed on 13 C# files. Local links and the Git whitespace diff were checked. No project settings, packages, production environment art or save schema changes. The safety checks describe current positions and navigation on AR09. They cannot promise future AI paths or damage-free combat. A permanently obstructed floor deliberately waits. Complete gameplay, real progression and kill attribution, boss mechanics, later-wave generation, device performance and player readability tests remain outside this task. Public Arena entry stays disabled. Stop before AR12.
