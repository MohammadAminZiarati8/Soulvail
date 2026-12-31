# G3-14 · Pool readable modifier cues

31 December 2026 · main `eac418bdd3acad46222ca97fe90c0a38df3ca954` plus this change · Windows · Unity 6000.3.23f1 · D3D11 · [Phase C](../../Arena-G3-Improvements.md#phase-c)

## Scope and ownership

This card provides reusable presentation channels. The eight rows in Arena.asset still have enabled = 0, so fresh production eligibility is empty. No effect registration, rule, gameplay event, balancing, input, camera, scene, prefab, material asset or persistence change. A production W1 control and an isolated W26 Hunt use the same scene.

- [RunState](../../../../Assets/_Project/Core/Run/RunState.cs) exposes one read-only live lookup. Its registry was internal to Core. The result is the existing [G3-13](../13/Verification.md) binding including wave, logical ordinal, rental ID, accepted modifier with its resolved payload and eligible active time. No new gameplay store. [EnemyViews](../../../../Assets/_Project/Game/Views/EnemyViews.cs) binds only after its body exists, in the Arena branch of the scoped census. Campaign has no cue pool. RunInstaller and the existing Session registration already supply the necessary owner.
- [ArenaCues](../../../../Assets/_Project/Game/Views/ArenaCues.cs) reserves by current rental. Present checks the living binding for a direct assignment. Callers can supply a glyph, accent, range, count and a numbered activation or break. A separate recipient bit also works on a living ordinary, summon or Elite. It has no authority over source selection or membership. The test driver alone supplies positive styles. No material, position, enemy type, mutable setting, draw eligibility or random choice supplies identity.
- A pulse expands for a trial 0.32 active seconds. Increasing event numbers are per logical life. Repeated samples update persistent channels without restarting a pulse. A repair loses the physical presentation and keeps only the last consumed number. The caller can resample current state. An old ID cannot address the replacement. Death and despawn release idempotently. Retirement, end and disposal clear the wave and its watermarks. All listeners belong to the run, with no per-agent subscriptions. The existing [AR27 ownership rule](../../Arena-AR27-Verification.md#lifetime-and-accounting) applies.

## Capacity and rendering

| Resource | Bound and reason |
|---|---|
| Appointments | 40 one-based ordinals including finite children, hence 40 event watermarks. Replacements reuse an ordinal. Native summons have no ordinal. |
| Claims | 18 combined live, warned and reserved including pending births. Only bodies rent slots. The 64-entry registry can also hold departing corpses. A dead slot can be reclaimed. An over-limit bind returns false without evicting any live actor. |
| HUD | 18 noninteractive graphics including all potential recipients. Icon, number and chevron share a slot, sufficient for the trial three direct actors and direct plus recipient. Two existing Hunt pins, two live Elite badges, 18 health-bar ordering places and 18 arrival markers retain independent capacity. |
| Combat | 32 projectile places, 64 enemy movement intents, existing warning reservations indexed by 40 appointments and ordinary ring prewarm of 18 + 32 remain independent. No effect competes for a warning, projectile or intent slot. |
| World | One extra dynamic mesh and renderer, fixed index topology, 18 × (80 dash quads + 4 accent quads + 8 rays), 6,624 vertices at capacity. Only the occupied prefix is submitted. No active styles means no world draw. The separate 18 detached survivor poses are unchanged. |

[RunScope](../../../../Assets/_Project/Game/Composition/RunScope.cs) drives the existing late Arena pass. [ArenaCueBatch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) is prepared with ArenaBatches after its source census. It borrows ArenaAlpha's existing unmasked shader path with zero mask coordinates. One shared output sits at sorting order −10, alpha blended, depth tested and without depth writes. The floor channel is a broken bone and ink perimeter at 0.025 m, beneath hostile rings at 0.07 m. No solid fill, growing damage deadline or additive light. Mirrored steel facets and eight short rays follow the scaled capsule transform. Break fragments fall, activation rays expand. Native skins, hit flashes, animation and material property blocks stay untouched. Hidden bars suppress the channels with their owner. The survivor sampler sees only the original posed skin.

[ModifierMarkers](../../../../Assets/_Project/Game/Presentation/ModifierMarkers.cs) runs after Hunt tracking in ThreatArrows. It uses the camera viewport, root canvas and safe-area arrow lane. The empty regular-wave boss band gives headroom below the objective. Preferred anchors follow the health root. A bounded 45-position search reserves the player, Hunt pins, body and health areas, then places direct marks before ally-only marks. It minimizes conflicts with a deterministic fallback. Edge actors stay inside the inset and thumb clearances. Off-camera direction belongs to Hunt and threat arrows. The new graphics are first siblings beneath them. They never move existing indicators.

[ModifierMarker](../../../../Assets/_Project/Game/Presentation/ModifierMarker.cs) uses ink bevels, a bone shield, white bolt or flag silhouettes, compact numeric strokes and a separate upward ally chevron. Digits 1–5 require no strings, font or texture generation. Zero removes the numeric portion. Colour is supplementary. No new cyan, hostile red-orange, healing green, gold or violet meaning. The original HUD, controls, enemy bars and Elite diamonds remain standard. The same critical channels run on all tiers.

## Controlled encounter and visual review

[Hunt.json](Hunt.json) is a synthetic v2/rules 2 opening created by ArenaFlowTests.CueOpening using the existing [G3-12](../12/Verification.md) ThreeModifiers test catalogue and ArenaDiskTests.Encode. Recreate by encoding the snapshot returned by Reach before restoring the catalogue. The fixture contains no player data. Ranger seed 18, wave 26, 24 arrivals, 18 body ceiling, groups 1 and 2. Boot loads the isolated opening with the production catalogue. No enabled assets or unsupported production effect are needed.

| Ordinal | Appointment | Controlled display |
|---|---|---|
| 1, 5 | Marked scorpion and Twinshot Bombardier | Original Hunt pins, including edge direction |
| 2, 3 | Promoted Bullfrogs | Native Elite badges and bars, 2 also receives an ally chevron |
| 4 | Jackal, accepted Haste 0.12 | Bolt, accent, recipient, numeric test sequence 1, 2, 3, 4, 5, 3, 0, 5 |
| 6 | Ordinary Panther | Ally-only marker |
| 8 | Bullfrog, accepted Armored 0.21 / 0.50 | Crest, accent, one break and an extra 3 m range for overlap stress |
| 10 | Frog, accepted Commander 5 m / 0.25 / 0.15 | Flag and the accepted 5 m perimeter |

The draw and repair are legal gameplay. The [PlayMode fixture](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Cues.cs) holds simulation to arrange real views, injects an existing telegraph and leap-ring presentation, then restores transforms before every simulation step. Extra ranges, stacks, ally status and pulses are controlled channel samples. They make no claim about future modifier combinations or gameplay. Native shots and approach cues remain present. The camera, bodies, spawn facts, attack clocks and controls retain production settings. The capture helper temporarily sets the output aspect, renders the game camera with HUD and restores it.

Muted inspection used both mirrored landscape layouts at 1080 × 720 and 1600 × 720, with left/right insets 60/8 and 8/60 pixels, 2.5% bottom and 1% top. English and Pseudo were exercised in both layouts through ReadFloor, including one-line and overflow checks. Selected camera frames follow.

| Observation | Capture |
|---|---|
| Normal W1 approach, no modifier presentation | [Production](ordinary.jpg) |
| Hold and repaired ordinal 4 with a count of one | [Pause](pause.jpg) · [Replacement](repaired.jpg) |
| Count five, three enhanced actors, two nearby marks, two Elite badges, ally chevrons, filling danger, hostile projectiles and approach indicators | [Left English](crowd-1080-left-en.jpg) · [Right Pseudo](crowd-1600-right-pseudo.jpg) |
| Bodies deliberately intersect, separate labels, two perimeters, Hunt edge direction | [Right Pseudo](overlap-1080-right-pseudo.jpg) · [Left English](overlap-1600-left-en.jpg) |
| Break after resuming, then the same anchors past expiry | [Moving fragments](resumed.jpg) · [Expired](expired.jpg) |
| Hunt success, ordinary reuse beside detached survivors, empty rest, next objective | [Reuse](reuse.jpg) · [Clean](clean.jpg) · [W27](fresh.jpg) |

The first capture exposed white hit flashes masking the test actors, a label over its body and accent geometry left at the last physics sync during held relocation. Waited for native flashes to finish, reserved projected body rectangles and allowed more headroom below the objective. The batch now transforms the local capsule centre directly. Repeated the affected captures. Bolt, crest, flag and count are distinguishable without hue. The icons contrast with the grey floor. The edge Hunt marker remains distinct over the bright rim. The dashed range crosses a hostile disc without replacing its red boundary. Distinct Hunt diamonds, Elite badges and bars remain visible. Forced co-location can partially hide a model behind another model. The icons separate and the player remains identifiable. In the 1600 × 720 left-inset overlap frame, the existing locked skill button covers part of a far-right incoming spawn circle. Its red edge and direction arrow remain visible. No modifier graphic occupies that area. The active danger near the player remains clear. No camera, character scale or density adjustment.

Each pin has raycastTarget false. EventSystem.RaycastAll at the rendered pin centres returned no modifier hits. The existing pause, Skills, tree and Resume controls worked with a live pulse. Movement and combat input have no new handlers or colliders.

## Lifecycle and compatibility

| Boundary | Evidence |
|---|---|
| Reservation / relocation / cancellation | No body or presentation before EnemySpawned. Warnings can move or withdraw. ArenaSpawnsTests preserved ordinal, spacing, capacity and replay independently of the visual slots. |
| Admission / refresh | The controlled draw used groups 1 and 2. Binding twice did not duplicate slots. The same Bullfrog skin material served the enhanced and Elite bodies throughout. Positive counts, decreasing counts, clearing, simultaneous recipients and repeated refresh used the same pins. |
| Repair / stale ID | W26 rental 4 disappeared without a death. The full replacement warning preceded rental 11 for ordinal 4. Its accepted payload survived. Old style and ally writes failed. Repeating consumed sequence 1 did not reactivate. The seed 1 W11 repair probe separately exercised 104 warmed missing-rental cycles. |
| Pause / Skills / tree / suspension / save / zero dt | A live activation retained its sample through menu, Skills, tree and application suspension. The next simulated frame consumed 50 ms. Exercised the production save hold directly in the fixture and checked zero-delta samples in EditMode. No independent wall clock or suspension catch-up. |
| Death / artificial release / reuse | A genuine kill makes the slot unreadable before pool return. A missing view cannot draw. Death, loss and reset create no presentation-driven combat events. A capacity probe gave one accepted actor and 17 native summons a recipient each, without granting assignments. Finite brood, marked, promoted and boss exclusions remain with the accepted plan. |
| Hunt / survivor fade | Two genuine kills, unchanged player HP and zero live views or cue slots at rest. The modified Bullfrog lost its bound ID and collider registration. The same EnemyView returned under a fresh ordinary summon ID during the old 0.35 s pose. The 0.15 s sample showed the detached fade and success, no floating icon, count or perimeter. The poses had no colliders. Zero poses remained after expiry. The red sector preview belongs to recovery. W27 started clean. |
| Survival / boss / recovery | [G3-04](../04/Verification.md) retains the separate success and reward rules, including boss adds. ObjectiveTransition, RuntimeRetirement and ObjectiveEdges exercise the shared cleanup path, rest and new admission. |
| Defeat / Finish / end / Retry / unload | RuntimeRetirement covers each terminal edge, double End and fresh W1 with an independent owner. The scene test interrupted an active W26, checked the old pool was empty and reloaded its opening twice. The replacement run started with no presentation history. Existing [G3-03](../03/Verification.md) and [G3-10](../10/Verification.md) remain the objective and pooled movement references. |

[CueOpening](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Cues.cs) compared the restored encounter with and without style sampling. Equal traces covered composition, IDs, positions, bindings, HP, contact damage, telegraph times, kill and reward totals, player HP, XP, level, skill points, objective, phase and all five SeededRandom cursors (Spawn, Offers, Affixes, Drops, Misc). Runtime ownership and late damage checks ran alongside it. The Ranger Marksman tier replay checked Low, Mid and High fixed-input outcomes and boundaries. The stored W26 cursors in that order were `12011325559400399244 / 6888482813928642033 / 6503013548312569297 / 7888896204222388598 / 964379365423128165`. No new RNG consumption, save DTO or migration. Existing legacy, zero-assignment and regular-movement openings retain their readers. Profile v6 and Campaign v8 remain independent.

## Verification procedure

The CLI listed no ready Editor. There was no Unity process or project lock. Tools/UnityChecks.cs --check found the pinned installation. Ran separate local batch processes, graphics enabled, with `-batchmode -forgetProjectPath -projectPath <root> -force-d3d11 -screen-width 1280 -screen-height 720 -runTests -testPlatform <mode> -testFilter <regex> -testResults <xml> -logFile <log>`. Set SOULVAIL_CAPTURE outside Assets. Used fresh per-run XML and log paths, checked UTC start times after submission and inspected the actual NUnit names. The focused selection covers the shared census, bar and HUD paths, accepted identity, warning safety, rendering, lifecycle, clock and Campaign controls. No balance sweep.

```text
EditMode
ArenaFlowTests\.(Cue|Runtime|ObjectiveTransition|SurvivorSkin|ExpiryCancels|UnmarkedFamily|WarmHunt)|ArenaSpawnsTests\.(WarningRelocation|SummonsAndExternal|Cancellation|PlateauElite|WarmWarnings)|ArenaDiskTests.SelectedOrdinals|ArenaRenderingTests\.|EnemyViewsTests\.|ThreatArrowsTests\.(MixedBearing|Arrow_Respects|Arrow_Avoids|Arrow_Released|Arrows_Prewarm)|EnemyHealthBarTests\.Bar_(Elite|Unbind|IsUnbound|ShowsOnDamage)|ArenaFlowTests\.(PresentationCannotChangeArena.*marksman|OnlyTheUndrawn|FiniteSplit|TeardownFromRecovery)|ArenaMixTests\.(DirectSubsets|SwitchesCannot|QuotasInclude)|ArenaDiskTests\.(OriginalWriter|BothOrders)|ThreatArrowsTests\.Arrows_Allocate|EnemyHealthBarTests\.Tick_Allocate|EnemySystemTests\.CampaignDamage
PlayMode
ArenaOpeningTests\.(ModifierCrowd|MixedPool|ObjectiveEdges)|ArenaCombatTests\.(ArenaRentalClock|UnloadRequestedInsideRecovery|LethalHostileHit)
PlayMode focused repeat
ArenaOpeningTests.ModifierCrowd
```


| Run | Submission → XML start UTC | Total / passed / failed / inconclusive | Skipped |
|---|---|---|---|
| EditMode | 21:18:03 → 21:18:38 | 87 / 87 / 0 / 0 | 0 |
| PlayMode selection | 21:18:58 → 21:19:15 | 6 / 5 / 1 / 0 | 0 |
| PlayMode corrected ModifierCrowd | 21:22:42 → 21:23:00 | 1 / 1 / 0 / 0 | 0 |

Final distinct coverage after the focused repeat is 87 EditMode and 6 PlayMode passes. EditMode counts by fixture were EnemySystemTests 1, ArenaDiskTests 11, ArenaFlowTests 31, ArenaMixTests 10, ArenaRenderingTests 3, ArenaSpawnsTests 5, ThreatArrowsTests 7, EnemyHealthBarTests 7 and EnemyViewsTests 12. PlayMode passed ArenaCombatTests.ArenaRentalClockFollowsMenuSkillsTreeAndSuspension, LethalHostileHitFreezesAndLeavesBothSlotsAlone and UnloadRequestedInsideRecovery, plus ArenaOpeningTests.MixedPool, ObjectiveEdges and ModifierCrowd. The five unaffected passes used the same runtime. Only the ordering of holds within ModifierCrowd changed for the repeat. ObjectiveEdges observed three Hunt escorts and ten Survival bodies at 0.15 s opacity 0.5714, zero at 0.35 s and no success chip at 1.2 s.

### Iteration and limits

- Two one-case EditMode fixture searches passed. Seed 1 had its third assignment at 19. Seed 18 gives the earlier crowd. EditMode 57/56/1/0 and isolated 1/0/1/0 failed ArenaFlowTests.CueRepairRejectsOldEventsAndWarmsEveryChannel under the allocation constraint. The slot-only loop passed. Added eight advance/repair warm-up cycles before measuring the full 104, preserving the assertion. The precise cold allocation was not attributed. Focused repeat 2/2/0/0 and final selection passed.
- Initial PlayMode singles 1/0/1/0 each failed ArenaOpeningTests.ModifierCrowd. The fixture first tried replacing a bound lineage, then supplied current reached instead of previous best. Used a fresh sheltered profile and the saved previous best. Three successful 1/1/0/0 iterations covered layout corrections, warm measurements and exact physical reuse. The expanded selection failed ModifierCrowd when the driver pressed Pause in the same frame as releasing its synthetic save hold, before the button became interactable. Exercised the menu chain first and then applied the hold. All iterations had zero skipped and inconclusive.
- AllocationAssert.None reported zero managed allocations for 10,000 warm presentation/rebind cycles, 104 repair cycles including stack changes, and 10,000 repeated clear, bind, pulse and release cycles. In PlayMode the same helper measured 128 repeated live release, acquire, counter, accent, pulse, range, recipient, world-buffer and HUD-projection updates. Whole-Editor counts before and after were 10,356 / 911 / 154 / 476 GameObjects, meshes, materials and summed EnemyDied plus EnemyDespawned subscribers respectively. These are stability measurements. They exclude cold setup, canvas rebuilds outside the measured call, snapshot encoding and image capture.
- C# formatting passed for 13 files after normalizing new-file line endings. Unity import and compilation succeeded. Batch Editor logs showed no C# errors, compiler warnings or unexpected runtime exceptions in passing checks. Git diff and whitespace checks passed. No unavailable selected checks.
- SaveShelter guarded PlayMode. The generated Campaign checkpoint matched byte for byte. Original SHA-256 before and after matched for arena.json `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` and profile.json `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`. No original run.json and none left afterwards.
- Later cards own final artwork, animation, timing, effects, ally membership, detached death warning capacity and escape validation. No death warning can be owned by a recycled cue slot. G3-68 still needs peak measurements of the extra world draw, UI rebuilds, worst-case layout search, concurrent fades and warning load. Low Packleader was already close to its draw and triangle budgets. Device frame time, cutouts, touch, thermals and memory remain unverified. No hardware or universal overlap guarantee.

**Next eligible task is G3-15.** All eight gates remain off, 0/8 effects verified. AR38–40 and owner G3 review stay open. No later work started.
