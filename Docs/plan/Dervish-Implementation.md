# Dervish and Bladedancer implementation plan

**Approved plan · baseline main at `ee35c516` · 2026-12-20.** Start with **D01** in the first implementation session. The checkboxes below are the task list. Keep the IDs stable. Finish and playtest base Dervish before starting Bladedancer.

## Scope and decisions

- Follow [Characters §§3.8–3.9.1](../Characters.md#38-dervish), [progression and Continue](../Characters.md#5-tree-structure), [Core Combat §§2–6](../CoreCombat.md#24-acceleration-and-facing), [the visual brief](../../art/Dervish/Concept/Reference.md) and [the launch scope](../GameDesign.md#google-play-10). The owner has approved the base appearance, animations, effects and both skill tables. Dervish is a working display name. Keep the IDs stable if it changes.
- **Owner decision in this planning session** — clear both Flow and remaining Trance charges at the end of each stage. Live arrival and Continue start equally empty. Within a stage, idle time, movement, damage, menus and pausing never drain them. **Every completed Trance returns to Right Slash**, including a Grand Finale.
- Release roster position three belongs to Dervish. Keep the Oathbound melee test, existing heroes, hidden content, campaigns, early unlocks and saves intact. Dervish unlocks permanently by defeating the Buried King at stage 30 of The Sunscar. No price, extra condition or claim. Removing the existing Beastmaster purchase shortcut belongs to launch progression work.
- Deliver only Bladedancer here. Reserve the two other path slots. Sandweaver and Windwalker await gameplay review of this build. No skills, ranks, art or fake purchases for either. **The owner must approve the specialization appearance immediately before its art begins** (B01 → B02).
- [Arena and Relics](../GameDesign.md#google-play-10) belong to 1.0. Keep run state scoped and modifiers removable by source. Defer their implementation, the wider UI rework, campaign recovery, tutorial, revive, audio production, monetization and economy tuning to their own workstreams. [Future proposals](../GameDesign.md#proposals-for-future-review) carry no dependencies here.

## What main actually does

Paths in code spans below are relative to [Assets/_Project](../../Assets/_Project/) unless they start with `Tools/`, `Assets/` or `Docs/`. Names marked **new** are proposed files or fixtures. Keep existing Unity metadata, add matching .meta files for new assets and scripts, and keep original third-party sources untouched. Reuse the surrounding assembly and folder. See [architecture](../Architecture.md), [ordering and invariants](../Invariants.md), [build guide](../../README.md) and [regression checklist](ROADMAP.md). The older Axe Master scope in the tooling notes describes a predecessor.

| Area | Evidence on main | Decision |
|---|---|---|
| Boot and run | [BootScope.prefab](../../Assets/_Project/Prefabs/Composition/BootScope.prefab) has five character definitions and a separate visible list of Ranger, Oathbound, Beastmaster. [BootInstaller](../../Assets/_Project/Game/Composition/BootInstaller.cs) builds the catalog and icon book. [RunScope.RaiseBody](../../Assets/_Project/Game/Composition/RunScope.cs) injects the selected look under the existing player and connects `PathLookView`. | Add a body prefab and definition. Preserve Ranger as fallback and current roster entries. No new scene, camera, service locator or persistent hero singleton. |
| Combat | [PlayerCombat](../../Assets/_Project/Core/Combat/PlayerCombat.cs) already separates fire while moving, movement rate, aim, focus and damage frames. [Weapon](../../Assets/_Project/Core/Combat/Weapon.cs) uses absolute deadlines. Ranger has 30 m/s arrows and a 0.3 release fraction. Beastmaster's returning pair has its own resolver. Both assets disable ordinary firing on the move. | Reuse the weapon clock, target scoring, tap focus, lead and ordinary damage routing. Give Dervish full moving fire, rate factor 1 and neutral Focus from level 1. No ammo, pet, return, Mark, Volley or stationary bonus. |
| Flight and movement | [ProjectileSystem](../../Assets/_Project/Core/Combat/ProjectileSystem.cs) stops and resolves a landing or ricochet. Boot's ordinary projectile capacity is 32. [ChargeSkill](../../Assets/_Project/Core/Combat/ChargeSkill.cs) protects through travel plus a tail. [ChargeMotion](../../Assets/_Project/Game/Views/ChargeMotion.cs) locks heading. | Use a separate bounded wave simulation and continuous glide movement. Borrow contact ordering from `AxeSystem` and cover checks from `HurlSystem`. Avoid changing arrow, axe, enemy projectile or roll semantics. |
| Lessons from six paths | Marksman uses `SteadyAim` and `KillshotLine`. Skirmisher uses moving fire, `HitAndRun` and delayed `WhirlwindHandler` rings. Echo Archer uses `ShadeSystem` and queued echoes. Packleader adds pets to `PetSystem`. [AxeMasterCombat](../../Assets/_Project/Core/Combat/AxeMasterCombat.cs) groups handlers, expiry and cleanup. Soul Bond uses typed triggers, `RideState` and alternate looks. | Follow Axe Master's small run-owned coordinator and Soul Bond's typed eligibility pattern. Reuse ring timing ideas and independent movement. Keep hero-specific effects isolated. A returning weapon, a pet or a clone would give the wrong hit and lifecycle rules. |
| Trees and controls | [CharacterDefinition](../../Assets/_Project/Game/Authoring/CharacterDefinition.cs) requires exactly three path slots and filters nulls. `CharacterSpec` requires gate 0 when all are empty. `TreeViewPresenter` enters ranked layout only at a positive gate. [PathCardsView](../../Assets/_Project/Game/Presentation/PathCardsView.cs) supports disabled empty cards. `SkillRunner` has six Manual slots and a 0.5 s Auto gap. | Ensure the three grouped base icons work before any path exists. Later attach one real path at 11. Reuse the six-button arc, with at most four actives plus the movement button. |
| Persistence | [SaveDtos](../../Assets/_Project/Core/Save/SaveDtos.cs) has `PlayerProfile` v5 and `RunSnapshot` v8. `RunRecorder` captures the next stage on Clear. [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) restores path before ranks, owned actives before Manual choices. | Reuse character, mode, unlocked and finished IDs, purchases and Manual slots. Expect no schema bump. Never serialize flying waves, animation, temporary shields, combo, Flow, Trance or path combat state. |
| Art | Ranger's definition points to [Player/Bodies/Ranger](../../Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab), Beastmaster's to [Characters/Beastmaster](../../Assets/_Project/Prefabs/Characters/Beastmaster.prefab). [AC_Ranger](../../Assets/_Project/Animation/Controllers/AC_Ranger.controller) uses a local-velocity blend, reversed retreat and two masked layers. [AC_Beastmaster](../../Assets/_Project/Animation/Controllers/AC_Beastmaster.controller) uses a masked Throw over simpler locomotion. | Base the controller on Ranger's layering and timing inputs. Author a Dervish mask against her actual hierarchy. Avoid bow parameters, swapping hands on throw and importing the Hound dependencies. |

## Execution order and shared contracts

**Shortest route to play** — D01 proves one complete attack loop with collision in tests. D02–D03 make the level-1 kit work. D04 can start from the approved art before combat is ready. Model review comes before final rigging. D05b joins them in Boot for a real playable pass before the full tree or final animation polish. D06–D10 finish base combat, presentation and progression. D11 is the base acceptance gate. B01–B07 then finish one path. Dependencies below indicate what must already work. Keep each change buildable.

**28 tasks · 17 base and 11 specialization.** D05, D08, D09, B06 and B07 are group IDs. Each lettered checkbox is a separate task with its own tests. A group is complete when all its letters are checked. After the required project instructions, read the current checkbox, the shared contract and the relevant dependency results. Reuse earlier fixtures and captures. Run the full verification matrix at the two acceptance gates.

**Frame contract.** Work in pure C# 10 and System.Numerics in Core. Extend `WeaponKind`, `MovementSkillKind`, `PlayerStat` and trigger choices by appending only where needed. Preserve Unity's serialized enum values. Use `ContentId` for identity, `Stat` for tuning and source-owned modifiers, `LocKey` for player strings. Instantiate the Dervish coordinator and its buffers only for the new wave weapon. Follow the existing Core and Game assembly boundaries. Use the existing scoped clock, `DomainEventHub`, snapshot, intent and view lifetimes.

1. Keep input polling, snapshot building and the single physics sync in [RunTicker](../../Assets/_Project/Game/Composition/RunTicker.cs). Freeze simulation with the existing pause and tree screens. During combat update expiry and glide protection before incoming damage. Refresh eligible targets and facing before attacks.
2. Process the previous damage frame before advancing a new stroke if `Weapon.Tick` reports both. Track preparation, release and contact separately. Animation receives a stroke, timing and facing from Core. Only an actual release advances the combo or spends a Trance charge. A dropped target during preparation cannot spend a charge on an unfired attack.
3. Step previously released waves once with the snapshot, before death and XP drains. Keep newly emitted waves stationary until the next tick, including Manual casts requested before combat. Refresh triggers before `SkillRunner.Tick`, then advance owned timed skills once. Revalidate Manual requests at acceptance. Preserve existing status aging, kill credit, boss phases, movement and checkpoint order.
4. Use struct events for starts, impacts and ends, and read-only state for sustained HUD and views. Clear active work silently on Clear, transition, arrival, death, run end and disposal. A cancelled wave never becomes a miss, an impact or a reward. Preserve learned ranks, Manual settings and live path choice across stages. Keep existing cooldown policy.

## Base Dervish

### D01–D05 · First playable build

- [x] **D01 · Crescent Dance and contact resolution** — first task, high complexity. No art dependency.

  **Build** in `Core/Content/WeaponSpec.cs`, `CharacterSpec.cs`, `Core/Combat/PlayerCombat.cs`, `Weapon.cs`, `Targeter.cs`, `Core/Run/RunSession.cs` and `RunState.cs`. New `Core/Combat/DervishCombat.cs`, `CrescentWaveSystem.cs` and `Core/Events/DervishEvents.cs`. Supply test specs directly. Reuse `ProjectileLead.Solve` for forward aim. Repeat Right Slash → Left Slash → Twin Slash → Right Slash with equal mirrored singles and one wider, stronger Twin wave with a higher hit limit. Give waves medium-to-long range, slower travel than arrows and greater width than arrows and axes. Maintain full-strength attacks from level 1 with identical damage, speed, width, reach, cadence and piercing through stops, reversals and strafing.

  **Prove** with new `Tests/Core/Combat/CrescentDanceTests.cs` and `CrescentWaveTests.cs`. Drive real `RunSession` snapshots through empty range, target switches, tap focus, mixed frame lengths, high speed and same-tick release/start. Sweep the XZ cutting edge against body radii, resolve nearest contacts first with deterministic ties, deduplicate per wave and stop at hit limit, cover or exact range. Include a moving target, several contacts in one step, a wall before/behind a target and a grazing corner. Test blocked, hidden, dead, airborne and invulnerable targets, kill credit and no returns. Compare stationary and moving release logs. Retain Ranger and Beastmaster regression fixtures.

  **Geometry decision.** `WorldSnapshot.TraceCover` is a centre ray through `Game/Adapters/LineOfSightSense.cs`. It can miss a wall touched by a wide blade. Add a cached, width-aware non-allocating cover query through `WorldSnapshot`, `SnapshotBuilder` and that adapter. Return the earliest obstruction along travel, including initial overlap. Test in Unity against real cover and narrow gaps. Keep collision, damage and termination decisions in Core. Use `EnemySystem.ApplyHeroDamage` with source direction when relevant and count positive `DamageResult.Applied`, including shield damage. Never bypass guards by calling Health directly.

  **Evidence · 5733a2e8** — Unity 6000.3.23f1 Windows batch. Full EditMode 8,592 total, 8,482 passed, 18 failed, 1 inconclusive, 91 ignored. All 8,571 baseline outcomes matched `721224d1` by case name and result. All 21 additions passed (CrescentDanceTests, CrescentWaveTests and SnapshotBuilderTests.WaveCover). PlayMode 34/34 passed (SaveShelterTests, BootSmokeTests, FrameOrderTests), saves unchanged. Format and diff checks passed. Test specs only, no art or device review required. No D01 blockers. Next **D02**.

- [x] **D02 · Wind Glide** — needs D01. High complexity.

  **Build** a steerable movement kind in `Core/Content/MovementSkillSpec.cs`, `ChargeSkill.cs`, `PlayerCombat.cs`, `PlayerMotor.cs`, `RunSession.TickBody`, `Core/Run/PlayerMoveIntent.cs` and `Game/Views/PlayerView.cs`. Reuse request buffering, cooldown and `RunState` readiness. Add a separate opening protection duration strictly shorter than travel. Route Glide through per-tick player movement, bypassing the charge early return, one-shot `ChargeIntent` and post-charge stop. Start immediately on tap or Space, use facing on neutral start and retain the last travel heading on stick release. Allow turns throughout, independently of target-facing. Preserve normal steering and aim on landing.

  **Prove** in new `WindGlideTests` and PlayMode `WindGlideMotionTests`, alongside `ChargeSkillTests`, `PlayerMotorTests`, `ChargeMotionSwapTests` and `ChargeMotionThrowTests`. Use the 0.15 s buffer, test duration edges and a partial last frame. Pass through Enemy only for actual travel, restore the controller's previous exclusion mask even on interruption, keep walls, cover, ground hazards and shadow solidly grounded. Check landing inside a crowd, forced movement, imminent lethal hits, cooldown rejection, no sweep damage and no roll guard. Test protected and vulnerable travel against direct hits and pulses. A nonlethal hit leaves Glide and basics running. A view lift must never move the collider. Keep protection-end and travel-end signals separate. Today `PlayerCombat.TickCharge` publishes `ChargeEnded` when protection expires. Do not start a landing or grant a shield from that signal.

  **Evidence · 3682dece** — Unity 6000.3.23f1 Windows batch. Full EditMode 8,614 total, 8,504 passed, 18 failed, 1 inconclusive, 91 ignored. All 8,592 D01 outcomes matched by case name, result and label. All 22 additions passed (20 WindGlideTests and 2 InputAdapterTests). PlayMode 40/40 passed (WindGlideMotionTests, SaveShelterTests, BootSmokeTests, FrameOrderTests), saves unchanged. Format and diff checks passed. Test tuning only (6 m in 0.5 s, 0.125 s protection, 2 s cooldown, 0.15 s buffer). Forced throws cancel travel silently. Grounded tornado pulses and pull remain active after protection. No D02 blockers. Next **D03**.

- [x] **D03 · Innate Flow, Trance and HUD** — needs D01. Verify with D02.

  **Build** new `Core/Combat/DervishFlow.cs` plus D01's release/contact events, `RunState`, `Game/Presentation/HudPresenter.cs`, `HudLayout.cs` and `Prefabs/UI/Hud.prefab`. Add a Flow bar beneath cyan health and a legible remaining-shot count during Trance, visible only for this hero. Keep the granted-shield display separate. Give each basic a release ID and record whether it was a Trance shot. The first successful basic contact grants Flow once. Full Flow automatically makes subsequent basics Twin A, B, A… at normal cadence. No charge drains on idle. Exclude all skill effects, extra blades and old flights that cross a Trance boundary from new Flow credit. The last release immediately restores Flow eligibility for new normal attacks and resets the next strike to Right.

  **Prove** in new `DervishFlowTests` and `DervishHudTests`. Check one hit, many hits, misses, simultaneous waves, a late normal contact during Trance, a late Trance contact after expiry, interrupted draws, pause, steering, damage and extended target loss. Ignore Trance-origin waves for Flow even after the last charge. Enter Trance on threshold, reconcile a stroke already preparing with the new Twin cue without adding a delay, count down on release even on a miss, and check Clear with partially filled Flow and with charges remaining.

  **Evidence · a7adad66** — Unity 6000.3.23f1 Windows batch. Full EditMode 8,638 total, 8,528 passed, 18 failed, 1 inconclusive, 91 ignored. All 8,614 D02 outcomes matched by full name, result and label. All 24 additions passed (18 DervishFlowTests and 6 DervishHudTests). PlayMode 40/40 matched D02 (WindGlideMotionTests, SaveShelterTests, BootSmokeTests, FrameOrderTests). Saves unchanged. Format and diff checks passed. Initial tuning is five successful basics for three Trance shots. Verified Crescent Dance and Wind Glide, silent stage resets and the HUD at 432 and 840 dp safe widths. Reviewed local Unity renders of partial Flow and Trance with a granted shield. Device review remains at the campaign gate. No D03 blockers. Next **D04**, with owner approval of the unrigged model before rigging.

- [x] **D04 · Base body, both War Fans and import** — independent of combat. High visual risk.

  **Model** directly in Blender with new `Tools/Blender/dervish.py`. Use [KayKit Rig_Medium](../../Assets/ThirdParty/KayKit/VERSIONS.md) as a proportion and socket guide. Build clean low-poly geometry around joints and keep the ponytail, sash tails and reusable War Fan prop distinct. Consider TRELLIS only for a difficult form if it saves work after cleanup. Follow the [Mossguard repair process](../../Tools/Blender/README.md) for any generated source. Keep final fans and rig geometry under direct control.

  **Inspect** the [left outfit only](../../art/Dervish/Concept/Outfit-Lineup.png), [turnaround](../../art/Dervish/Concept/Dervish-Turnaround.png) and [gameplay views](../../art/Dervish/Concept/Dervish-Gameplay-Views.png). Match the high black ponytail, wine ribbons and veil, ivory headband and diagonal sash, silver forehead and hip sundials, charcoal trousers, bracers and low-poly proportions. Attach permanently open fans to `handslot.l` and `handslot.r` with mirrored grips. Exactly seven broad silver blades each, one central and three pairs, burgundy centre and ivory arc. No physical cyan. Blade count has no combat meaning.

  **Owner checkpoint.** Show the unrigged model in colour from the front, side and back, plus a 57° phone-scale view with both fans positioned in hand. Compare proportions with Ranger and Beastmaster. Review fidelity to the approved concept. Wait for explicit owner approval of the model before final rigging, skinning or animation work.

  **Rig and import after approval.** Follow [Mossguard's rig workflow](../../Tools/Blender/mossguard.py). Copy the Generic Rig_Medium hierarchy, preserving bone paths, bind pose, scale and hand slots. Add short auxiliary chains for the ponytail, ribbons and split sash. Skin and check shoulders, wrists, knees and waist through extreme poses. Use modest skin weights and shared opaque materials. Export deterministically with headless Blender 4.1 and `PYTHONHASHSEED=0`. Deliver FBXs under `Art/Characters/Dervish/`, `Materials/Characters/M_Dervish.mat`, an atlas under `Art/Characters/Textures/`, the fan prop and `Prefabs/Characters/Dervish.prefab`. Preserve Unity GUIDs on reimport.

  **Prove** with new `Tests/Game/Art/DervishBodyTests.cs` and an import round trip. Assert rig paths, sockets, two props, blade geometry, materials, bounds, no missing dependencies or root motion. Compare front/profile/back plus a full rotation at the Run camera's 57° pitch, actual phone size on both terrains. Correct tangles, thin edge-on blades, clipping and contrasts before polishing clips.

  **Evidence · 038b8465** — The owner approved the coloured unrigged turnaround, both fans, 57° studies and comparison with Ranger and Beastmaster before rigging. [Blender source](../../Tools/Blender/dervish.py) with `-- build` reproduced both FBXs and the atlas byte for byte. Unity 6000.3.23f1 retained all 197 object IDs across forced reimport. [Dervish.prefab](../../Assets/_Project/Prefabs/Characters/Dervish.prefab) uses 8,210 body triangles, two instances of one 834-triangle seven-blade prop, one opaque atlas material and at most two influences per vertex. Reviewed front, profile, back, joint extremes and 24 headings per terrain at 57° in 2340 × 1080 Editor renders of Clearing and Dunes. Adjusted grip tilt and thigh attachment of the short panels. No device claim.

  **Rig handoff** — The imported FBX preserves all 23 KayKit rest transforms, including the hand slots. The prefab poses the hips, knees and ankles to fit the approved longer legs. Generic clips key translations on those joints. When sampling a stock stride, add the prefab-minus-FBX local position offsets as exercised in [DervishBodyTests](../../Assets/_Project/Tests/Game/Art/DervishBodyTests.cs). Keep the upper-body fan pose independent. No controller, roster, gameplay or save changes.

  **Tests** — Full EditMode 8,647 total, 8,537 passed, 18 failed, 1 inconclusive, 91 ignored. All 8,638 D03 outcomes matched by full name, result and label. All nine additions passed. A temporary file replacement failed in AxeMasterResumeTests on the first run. Its eight cases passed on retry and the full rerun matched. All 40 D03 PlayMode cases passed. Full PlayMode 144 total, 109 passed, 35 failed, none inconclusive or skipped. The same 35 failed in matched focused runs on `179df397` and D04 (29 RangerSandboxTests, 3 RunBodyTests, 2 AxeMasterPoolStressTests, 1 BeastmasterEntryTests). Save file set and SHA-256 unchanged. Format and repository diff gates passed. Next **D05a**.

#### D05 · Unlock and first playable run

- [x] **D05a · Permanent unlock rule** — needs D01. Use a test catalog before adding the hero to Boot.

  **Unlock** through `Core/Content/UnlockSpec.cs`, `Core/Progression/ClassUnlocks.cs`, `CharacterDefinition.ToSpec`, `Game/Adapters/ShardWriter.cs`, `PlaceWriter.cs` and `ProfileStore.cs`. Zero price currently drops the unlock spec, while its constructor rejects zero. Support an explicit deed-only requirement and refuse every purchase path. Bind to `mode.sunscar` and its final `boss.buried_king` in [Sunscar.asset](../../Assets/_Project/Data/Modes/Sunscar.asset). Reuse `PublishPayout` and `Earned` for new wins. Victory reports depth 31, death at 30 reports 30. Use the existing finished-mode evidence in `ClassUnlocks.IsUnlocked` for old profiles, preserving explicit unlocked IDs. Never infer victory from best depth. Make repeat clears idempotent and avoid an extra profile writer. Capture the change in ownership during payout so D09c can distinguish a new unlock from a replay when `ModeFinished` arrives.

  **Prove** with new `DervishUnlockTests` modeled on `BeastmasterUnlockTests`, plus `ShardWriterTests` and `PlaceWriterTests`. Check high Shards, wrong boss/place, death, Quit, first victory, repeat, old completion and reload. Preserve prior purchases. Only a new unlock may produce the reward notice.

  **Evidence** — The test catalog maps `character.dervish` to a zero shard price, `boss.buried_king` and final mode `mode.sunscar`. It verifies Sunscar's authored stage 30 and drives the real run payout at depths 30 (defeat) and 31 (victory). The tests cover the wrong mode, wrong boss, an earlier boss, Quit, purchase refusal at maximum Shards, existing Beastmaster purchases, explicit ownership, prior Sunscar completion, repeat clears and JSON reload. Saved completion is sufficient for prior clears. Best stage alone leaves the hero locked. Profile v5 and checkpoint v8 retain their formats.

  **Handoff** — In D05b, author `_unlockShardPrice: 0`, `_unlockDeedBossId: boss.buried_king` and `_unlockDeedFinalModeId: mode.sunscar` on the character definition. For D09c, read the run-scoped `ShardWriter.NewlyUnlockedCharacterIds` when `ModeFinished` arrives. It contains Dervish on the first qualifying payout and excludes her on replay or when completion was already on file. The existing Shard and place writers persist the award and completion.

  **Tests** — Unity 6000.3.23f1 Windows batch. Full EditMode 8,660 total, 8,550 passed, 18 failed, 1 inconclusive and 91 ignored. All 8,647 D04 cases matched by full name, result and label, and all 13 additions passed. A temporary file replacement in `AxeMasterRewardTests` failed in the first run and passed in the full rerun. Full PlayMode 144 total, 109 passed and the same 35 failed, with no inconclusive or skipped cases. All 144 D04 outcomes matched and all 40 D03-equivalent cases passed. Case comparisons are in local `Logs/D05a-EditMode.csv` and `Logs/D05a-PlayMode.csv`. The live save file set and SHA-256 matched before and after the suites. The formatting and Git diff checks passed. Next **D05b**.

- [x] **D05b · Boot and first playable run** — needs D01–D04 and D05a.

  **Connect** new `Data/Characters/Dervish.asset` (`character.dervish`) through `Game/Authoring/CharacterDefinition.cs`, `CharacterLook`, `Prefabs/Composition/BootScope.prefab` and `RunScope`. Add localized identity, attack and movement data. Supply a peaceful default pose and a pooled, accurately sized silver wave in new `Game/Views/CrescentWaveViews.cs` and `Prefabs/Vfx/VFX_Crescent.prefab`. Wire the real body and controls before animation polish. Sample an existing Rig_Medium run loop for this first pass. Keep the tree absent until D09a. Use the existing three empty path slots and gate 0 in this intermediate build. Include the exact localized lock condition in Heroes.

  **Prove** with `ClassSelectRosterTests`, `HeroesTabTests` and `BootSmokeTests`. Check locked inspection and a genuine clear separately from a sheltered already-owned profile. From Boot → Heroes → Places → Play run a level-1 moving combo, enter Trance and steer Glide in both campaigns. Confirm no default body, bow, axe, Hound or Focus disc. Keep this early pass independent of a stage-30 playthrough.

  **Evidence · 5dfcd725** — Boot adds `character.dervish` after Beastmaster, retaining Ranger as fallback and the Oathbound test. Heroes shows the D04 body with both open fans and the English and Pseudo deed. A sheltered Beastmaster Test Start at Sunscar 30 defeated the spawned Buried King with accelerated damage. The normal payout persisted Dervish once and enabled selection after Home. Fixed disposal when Home unloads the King's rig before RunScope.

  **Playable pass** — Separate owned profiles used Boot → Heroes → Places → Play at stage 1 in Jungle and The Sunscar. The HUD stick and movement button drove Right → Left → Twin, a mid-Glide turn and Trance after five successful basics. Tests restored enemy HP after actual hits to stay at level 1. Reviewed 720p Editor captures in local `Logs/D05b-Captures/`. The pooled silver edges span 2 m and 3 m. Running_A preserves the D04 leg offsets and fan pose. Three empty slots and gate 0 remain. Remove the Dervish-only tree and portrait test exceptions in D09a and D09c respectively.

  **Tests** — Unity 6000.3.23f1 Windows batch. Focused BootSmokeTests and SaveShelterTests passed 16/16. Full EditMode 8,664 total, 8,554 passed, 18 failed, 1 inconclusive and 91 ignored. Full PlayMode 147 total, 112 passed, 35 failed, none inconclusive or skipped. All 8,660 EditMode and 144 PlayMode D05a outcomes matched by full name, result and label. All seven new cases passed. Local comparisons are in `Logs/D05b-EditMode.csv` and `Logs/D05b-PlayMode.csv`. Save file set and SHA-256 unchanged. Format and diff checks passed. No device claim or D05b blockers. Next **D06**.

### D06–D11 · Finished base kit

- [x] **D06 · Crosswind and the casting window** — needs D05b.

  **Build** new `Core/Effects/Crosswind.cs`, corresponding `Game/Authoring/CrosswindDefinition.cs` and a Dervish cast state. Register a typed handler and `IEffectCastGuard` through `EffectRegistry`. Extend `CombatBlackboard`, `Core/Content/TriggerSpec.cs`, `TriggerText.cs`, `SkillDefinition.cs` and `Game/Controls/SkillRow.cs`. Current clauses are ANDed. Express **group OR eligible boss** as one typed condition with localized text and a tunable threshold. Use filtered live targets and `DensestPoint` when selecting a group. Share eligibility with Manual, which can cast on a single legal target below the Auto count. Reject unusable casts before spending the cooldown.

  **Resolve timing** by preserving the pending stroke and shifting its deadlines through the short cast. Skipping ticks alone lets absolute deadlines elapse. Test a 0.3–0.4 s starting pause from [Core Combat §6](../CoreCombat.md#6-skill-casting--auto-cast-per-skill). Keep steering, Glide and existing flights live. Aim two trajectories from separated release points through the same target position at release and continue beyond it. Each pierces and stops independently at cover. No separate X hit.

  **Prove** all three cumulative ranks in new `CrosswindTests` and trigger tests. R1 gives two diagonal hits even on one enemy. R2 increases damage and width. R3 keeps those gains, shortens cooldown and adds a distinct straight centre wave. Check near-zero distance, one obstructed side, target loss, Manual before combat vs Auto after it, an in-progress draw, last Trance shot, no Flow gain, no lost charge, no double release and no cooldown reset on upgrade.

  **Evidence · 78abc827** — Crosswind holds the pending stroke and recovery for 0.375 s while steering, Glide and earlier waves continue. Auto checks a tunable group (three targets within 3 m of a centre in tests) or a targetable boss. Both modes prefer an eligible boss, otherwise the densest legal group. A tap can use one target. Refusal costs nothing. Release reacquires from live positions. Losing every target after acceptance spends the cooldown without firing. At four attacks per second over two seconds against one enemy, R1 raised damage from 95 to 110 and from 120 to 135 during Trance.

  **D09a handoff** — Use `CrosswindDefinition` rank 1 on cast, ranks 2 and 3 on purchase, plus `ModifySkillCooldown` at rank 3. Test values are 1.5× weapon damage and 0.75 m half-width per diagonal, then 2× and 1.25 m, then the same values with a straight centre wave and an 8 → 6 s cooldown. Set `_groupOrBoss` and `_threshold` on one trigger clause. English and Pseudo both format the threshold. D06 supplies test skills only. Boot and the save schema are unchanged.

  **Tests** — Unity 6000.3.23f1 Windows batch. Focused EditMode 209/209 including CrosswindTests, CrosswindTriggerTests, CrosswindDefinitionTests and warmed allocation checks. Focused PlayMode 43/43 (SaveShelterTests, BootSmokeTests, FrameOrderTests and WindGlideMotionTests). Full EditMode 8,696 total, 8,586 passed, 18 failed, 1 inconclusive and 91 ignored. Full PlayMode 147 total, 112 passed, 35 failed, none inconclusive or skipped. All 8,664 EditMode and 147 PlayMode D05b cases matched by full name, result and label. All 32 additions passed. Local comparisons and failing names are in `Logs/D06-EditMode.csv`, `Logs/D06-PlayMode.csv` and `Logs/D06-Results.md`. Save file set and SHA-256 unchanged. Format and diff checks passed. No device claim or D06 blockers. Next **D07**.

- [x] **D07 · Passive ranks and defensive feedback** — needs D05b. Independent of D06.

  **Build** with `Core/Effects/PlayerStat.cs` (`PlayerStats.Resolve` and `Has`), `ModifyStat`, D02–D03, `Core/Combat/Health.cs`, `GrantedShieldPool.cs`, `Core/Ai/EnemySystem.cs`, `EnemyKnockbackIntent` and typed impact events.

  | Branch | Rank 1 | Rank 2 | Rank 3 |
  |---|---|---|---|
  | Flow | Inner Rhythm lowers required successful basics. | Deep Trance increases shots per Trance. | Grand Finale adds one expanding damaging circular wave to the last forward Twin. Push light enemies only. |
  | Wind | Featherstep increases ordinary move speed only. | Second Breath reduces Glide cooldown. | Wind Barrier grants one temporary damage pool on actual landing. |

  **Prove** with new `DervishPassiveTests` and `WindBarrierTests`. Check threshold changes while partly charged, successive Trances, no double credit, ring contacts once per enemy, light vs heavy/boss immunity to push, cover, forward Twin retained and next Right on schedule. Compare Glide distance and speed with and without Featherstep. Grant a single source-owned shield on landing, refresh by replacement, preserve other grants and distinguish absorption, overflow, exact break and timed expiry. `PlayerDamaged` lacks contact position. Supply a source direction or impact fact for the local ripple where available and a subdued fallback for directionless pulses. Test simultaneous expiry/damage and cancellation without a fake landing.

  **Evidence · 8829f60e** — Inner Rhythm keeps partial Flow and starts Trance immediately if the new threshold is met. Deep Trance sets the shot count at entry. Grand Finale shares the last Twin's release ID, sweeps out from the launch point over 0.25 s and leaves the next Right on schedule, including after Crosswind. Each exposed enemy takes at most one ring hit. Only light survivors move. Wind Barrier starts on landing, replaces its own grant and expires before damage at the deadline. The HUD follows partial absorption. `WindBarrierHit` reports the amount, remaining pool, break and direction when known. Directionless hits use subdued feedback. Natural expiry has its own signal. Stage cleanup is silent.

  **D09a handoff** — Apply `ModifyStat` by rank. Flow uses flat `FlowThreshold` −1 (5 → 4), `TranceShots` +1 (3 → 4) and `GrandFinaleDamage` +1 (1× weapon damage, 4 m radius, 1.5 m push). Wind uses `MoveSpeed` PercentAdd +0.10, flat `MovementSkillCooldown` −0.5 s (2 → 1.5 s) and flat `WindBarrierFraction` +0.15 (15% max HP for 2 s). Glide still covers 6 m at 12 m/s. These are test effects. Boot and save formats are unchanged. The spin and visual effects remain with D08c and D10.

  **Tests** — Unity 6000.3.23f1 Windows batch. Focused EditMode 392/392 including DervishPassiveTests, WindBarrierTests, DervishHudTests, Crosswind, stat validation and warmed allocation checks. Focused PlayMode 43/43 (SaveShelterTests, BootSmokeTests, FrameOrderTests and WindGlideMotionTests). Full EditMode 8,727 total, 8,617 passed, 18 failed, 1 inconclusive and 91 ignored. Full PlayMode 147 total, 112 passed, 35 failed, none inconclusive or skipped. All 8,696 EditMode and 147 PlayMode D06 outcomes matched by full name, result and label. All 31 additions passed. Temporary file replacement errors in AxeMasterRewardTests and DervishUnlockTests cleared on focused and full reruns with a separate process temp directory. Local comparisons and failing names are in `Logs/D07-EditMode.csv`, `Logs/D07-PlayMode.csv` and `Logs/D07-Results.md`. Save file set and SHA-256 unchanged. Format and diff checks passed. No device claim or D07 blockers. Next **D08a**.

#### D08 · Action clips and layered animation

- [x] **D08a · Locomotion, stance and mask** — needs D05b.

  **Build** new `Tools/Blender/dervish_actions.py`, `Animation/Clips/A_Dervish.fbx`, `Animation/Controllers/AC_Dervish.controller`, `Animation/Masks/AM_DervishUpperBody.mask` and `Game/Views/DervishAnimatorView.cs`. Use [roll.py](../../Tools/Blender/roll.py) for armature-only takes and [RangerAnimatorView](../../Assets/_Project/Game/Views/RangerAnimatorView.cs) for local stride inputs. The actual Ranger mask is [AM_RangerUpperBody](../../Assets/_Project/Animation/Masks/AM_RangerUpperBody.mask). Keep root motion, aim IK and damage Animation Events off.

  Sample [Rig_Medium](../../Assets/ThirdParty/KayKit/Animations/Rig_Medium/) MovementBasic `Running_A/B`, reverse the better fit for retreat and use MovementAdvanced `Running_Strafe_Left/Right`. Tune stride at hero scale. Create Peaceful Idle with low fans and Combat Idle with bent knees and one fan raised. Carry low angled-back fans out of combat, raise them smoothly on acquisition.

  **Prove** with new `DervishAnimatorTests` following `RangerRunShotTests`. Verify local direction, foot contact, target acquisition, both hand slots and mask exclusions for hips and feet. Check root stability and smooth turns at the Run camera angle. Keep this rig for Bladedancer.

  **Evidence · 438fff11** — [Blender source](../../Tools/Blender/dervish_actions.py) reproduced the armature-only FBX byte for byte. Running_A approached the floor more closely than B on D04 (10 vs 30 mm before correction). Retimed A, reversed retreat and both strafes share a 2.8 m cycle before the 0.66 scale. Four diagonal takes reduced foot penetration during turns. The [view](../../Assets/_Project/Game/Views/DervishAnimatorView.cs) raises the masked guard in 0.18 s and lowers it in 0.26 s. Reviewed the idle poses, both grips, acquisition and turns at 57° on Clearing and Dunes in 2340 × 1080 Editor renders and sheltered stage-one runs in both campaigns. The sampled turn reached 8.9 mm below ground. Local captures and measurements are in `Logs/D08a/Review.md`. No device claim.

  **Tests** — Unity 6000.3.23f1 Windows batch. Focused EditMode 294/294 including [DervishAnimatorTests](../../Assets/_Project/Tests/Game/Views/DervishAnimatorTests.cs), DervishBodyTests, RangerRunShotTests, roster, combat and persistence. Focused PlayMode 43/43 (SaveShelterTests, BootSmokeTests, FrameOrderTests and WindGlideMotionTests). Full EditMode 8,740 total, 8,630 passed, 18 failed, 1 inconclusive and 91 ignored. Full PlayMode 147 total, 112 passed, 35 failed, none inconclusive or skipped. All 8,727 EditMode and 147 PlayMode D07 outcomes matched by full name, result and label. All 13 additions passed. Temporary file replacement errors in DervishUnlockTests, AxeMasterResumeTests and AxeMasterRewardTests cleared on a 46/46 save rerun and full EditMode rerun with fresh process temp directories outside the checkout. Local comparisons and failing names are in `Logs/D08a-EditMode.csv`, `Logs/D08a-PlayMode.csv` and `Logs/D08a-Results.md`. Save file set and SHA-256 unchanged. Format and diff checks passed. No D08a blockers. Next **D08b**.

- [x] **D08b · Paired fan strikes and Trance** — needs D08a.

  Extend the D08a action file, controller and animator view. Author Right Slash and mirrored Left Slash with mid-sweep release, Twin Slash A outside-in and Twin Slash B inside-out. Use A for normal third hits and first Trance shot. Alternate A/B thereafter with identical timing and wave. Blend the hands directly into the next stroke at the live rate. Add the opening torso and fan lift without delaying A. Review KayKit's one-handed slices as motion references only.

  **Prove** with new PlayMode `DervishMotionTests`. Match Core releases frame by frame through steering, point-blank turns and maximum-rate crossfades. Check both fans, feet, hair and sash in slow playback. Use keyed follow-through and a small clamped local bone response for turns if needed. Avoid cloth simulation. Freeze and reset secondary motion with the run.

  **Evidence · 23bba57e** — Reviewed KayKit's horizontal and diagonal one-handed slices. [Blender source](../../Tools/Blender/dervish_actions.py) reproduced the FBX byte for byte. Mirrored singles, inward Twin A, outward Twin B and the opening lift variation of A share frame 15 of 60. The [view](../../Assets/_Project/Game/Views/DervishAnimatorView.cs) pins that pose to Core's release, including a replacement draw or a simultaneous start. A separate strike mask adds the free sash to D08a's spine coverage. Keyed follow-through sufficed. Reviewed both grips, feet, hair and sash at 57° on Clearing and Dunes with 120 Hz samples, slow playback and sheltered campaign captures. The turning pass reached 6.2 mm below ground. The existing wave sometimes projects over the legs. Local review in `Logs/D08b/Review.md` and `Logs/D08b/Playback.html`. No device claim.

  **Tests** — Unity 6000.3.23f1 Windows batch. Focused EditMode 295/295 and PlayMode 49/49 including [DervishMotionTests](../../Assets/_Project/Tests/PlayMode/DervishMotionTests.cs) at 2 and 20 strikes/s, 5–50 ms steps, point-blank reversals, late Flow, lost target, rate change, pause and Clear. Full EditMode 8,741 total, 8,631 passed, 18 failed, 1 inconclusive and 91 ignored. Full PlayMode 153 total, 118 passed, 35 failed, none inconclusive or skipped. All 8,740 EditMode and 147 PlayMode D08a cases matched by full name, result and label. All seven additions passed. Local comparisons and failing names in `Logs/D08b-EditMode.csv`, `Logs/D08b-PlayMode.csv` and `Logs/D08b-Results.md`. Save file set and SHA-256 unchanged. Format and diff checks passed. No D08b blockers. Next **D08c**.

- [ ] **D08c · Wind Glide, Crosswind and Grand Finale** — needs D08b, D06 and D07.

  Author Wind Glide dip, 20–30 cm visual lift, leaning wings with trailing asymmetric legs, soft landing into run or idle. Allow upper strikes through all phases. Author Crosswind lean, chest-level crossed arms and sharp outward sweep. Create a final Twin variation with a full 360° visual turn only for Grand Finale. Keep gameplay heading and forward release stable. Use KayKit's two-handed spin as a reference for the turn.

  **Prove** in `DervishMotionTests`. Record a strike in each Glide phase, a mid-glide cast and the last Twin with and without Finale. Confirm attack priority, grounded shadow, uninterrupted steering, no forced idle and the next Right Slash at normal cadence.

- [ ] **D08d · Flinch and death** — needs D08c.

  Test General `Hit_A/B` on a short shoulder/head layer only for direct HP loss. Skip blocked, fully absorbed and periodic hits. Adapt `Death_A/B` or key the missing fall. Ground first, lower arms, kneel, bow, touch both fans down and fall sideways holding both. Settle the hair and cloth and hold the final pose.

  **Prove** with cases modeled on `RangerFlinchPoseTests` and extend `DervishMotionTests`. Apply direct, blocked, shielded, periodic and lethal hits during an attack and Glide. Confirm nonlethal reactions preserve cadence, steering and charges. Inspect the final pose with both fans held. Leave dust, wisps and overlay timing to D10.

#### D09 · Nine ranks and player interface

- [ ] **D09a · Base definitions and rank effects** — needs D06–D07. Can precede D08 polish.

  **Author** `Data/Trees/Dervish.asset` (`tree.dervish`), nine `Data/Skills/Dervish/` definitions and their effect subassets. Follow `Data/Trees/Beastmaster.asset` and `Data/Skills/Ranger/QuickDraw2.asset` for tiers and parents. Register the tree and all base skills in Boot's `_trees` and `_skills`. Use `skill.dervish.crosswind`, `skill.dervish.flow`, `skill.dervish.wind` plus `-2` and `-3`. Only Crosswind R1 adds an active. Use `ModifySkillCooldown` for its reduction and `PlayerStat.MovementSkillCooldown` for Second Breath. Add English and Pseudo skill and rank rows alongside the definitions.

  **Prove** with `SkillTreeValidationTests` and new `DervishTreeTests`. Buy each rank individually, interleave all three branches, reject skips, duplicates and insufficient points. Verify each cumulative change and nine points at level 10. Check `LevelUpFlow.IsFull` and preserve surplus points for a future path in interim saves.

- [ ] **D09b · Tree, icons and combat controls** — needs D09a.

  Show three grouped icons in `TreeViewPresenter` even with no candidate paths. Hide the choice panel until B06a. Add Wind Glide and three branch sprites under `Art/UI/Icons/`. Connect `TreeDetailCard.cs`, `SkillArc.cs` and `SkillsPresenter.cs` in `Game/Presentation/`. Localize trigger, cooldown and upgrade text in both tables.

  **Prove** with new `DervishControlTests` and `DervishLocalisationTests`. Check pause from the star and Pause → View Tree, rank changes, effective cooldown, tap, hold without cast, Auto/Manual persistence and mirrored layout. Keep passive skills off the active arc.

- [ ] **D09c · Heroes, portrait and victory notice** — needs D09b and D08a.

  **Present** through `Game/Presentation/HeroesTabPresenter.cs`, `HeroDetailCard.cs`, `CharacterPreview.cs` and `RunEndPresenter.cs`. The current Heroes detail model shows attack and movement names. Add inspectable branch details for a locked or owned Dervish using the same definitions, reusing `HeroSheet.Build` where useful. Use the D05a ownership change for the first-victory notice without overwriting the place reward. Preview disables child MonoBehaviours, so fans and default stance must work without run injection. Use `Editor/Heroes/PortraitBaker.cs` framing for `Art/UI/Heroes/Portrait_Dervish.png`, preserve other portraits and add the emblem under `Art/UI/Icons/`.

  **Prove** with `CharacterPreviewTests`, `HeroesTabTests`, `RunEndFinishTests` and both locales. Check locked and owned details, scroll, rotation, Home selection, first victory and replay.

- [ ] **D10 · Approved base effects and death presentation** — needs D08d and D09c.

  **Finish** D05b's wave view and add pooled `Game/Views/DervishEffectsView.cs`, `WindBarrierView.cs`, materials and `Prefabs/Vfx/` assets. Use silver-white wind with a narrow cyan rim, cyan health, and shared hit, level-up and optional haptic feedback. Keep physical blades silver outside the brief glint and active magic cues. Use [the detailed effects brief](../Characters.md#383-combat-effects) and these shot checks.

  | Reference | Visible acceptance |
  |---|---|
  | [Crescent Dance](../../art/Dervish/Concept/Crescent-Dance.png) | Mirror slim tapered edges and short wisps. Twin is one broad symmetric cut with two fine inner streaks. Brief slash, sparks and slightly stronger Twin hits. Local fragments on wall contact, smooth range fade, no false burst. Match the damaging width. |
  | [Wind Glide](../../art/Dervish/Concept/Wind-Glide.png) | Small takeoff ring, dust and wisps. Pearl outline only during opening protection. Two longer turning tip trails, faint foot wind, grounded shadow and quiet landing ripple. Safe-looking trail. Barrier only at Wind R3. |
  | [Flow and Trance](../../art/Dervish/Concept/Flow-Trance.png) | One increasingly bright glint per granted Flow. Entry pulse and cloth lift, silver fan edges, wrist strands, short hand trails, sparse motes and brighter same-width Twins. Fade on last release. Finale adds a readable expanding ring that fragments at range while retaining the forward wave. |
  | [Crosswind](../../art/Dervish/Concept/Crosswind.png) | Meeting glint, long sharp diagonal tips, narrow trails, a local X flash only where both waves actually cross, visibly wider R2 and distinct centre at R3. |
  | [Wind Barrier](../../art/Dervish/Concept/Wind-Barrier.png) | Two strands spiral up at landing. Transparent sphere clear of fans and outline. Local hit ripple, silver break flecks on depletion, gentle timeout fade. No flinch on full absorption. |

  **Prove** in new PlayMode `DervishVisualTests`. Capture each state over both ground palettes at game resolution during warning overlap. Verify the lethal frame clears combat magic, grounds Glide, leaves dying fan wisps and dust at the fall, and holds both fans visibly. `RunEndPresenter` currently shows results on payout. Check that the fall remains readable behind the overlay and adjust presentation timing only if necessary. Keep terminal payout and checkpoint retirement immediate. Leave a stable held pose and reset point for future Campaign revive.

- [ ] **D11 · Base acceptance and checkpoint rehearsal** — needs D10. Stop here for base gameplay review.

  **Verify** the shared matrix below using new `Tests/Game/Composition/DervishResumeTests.cs`, `Tests/PlayMode/DervishCampaignTests.cs` and `Tests/Core/Combat/DervishAllocationTests.cs`. Extend existing test helpers only where they assume Beastmaster. Check normal and accelerated runs, partial trees, all nine ranks, full moving fire, target switching, vulnerable Glide, all shield endings, simultaneous Finale and Crosswind, and live passage vs Continue in each campaign. Capture a level-1 and level-10 baseline against groups and lone bosses. Record problems and tune only obvious blockers.

  **Dervish Definition of Done.** Unlock and old completion work. The level-1 loop and nine ranks are independently playable, readable and localized on the approved body, both campaigns save and restore correctly, and the base regression and performance checks have evidence. No dependency on path selection, healing, Relics or revive. Review feel and visibility before moving on. Outstanding device checks must remain marked open.

## Bladedancer

- [ ] **B01 · Owner appearance approval** — needs D11. No production art in this task.

  Show the [provisional comparison](../../art/Dervish/Concept/Bladedancer-Draft.png) beside Dervish as actually played, from the same camera at phone scale. Review the right-hand silhouette, headpiece, armour, cloth, fan scale and physical blade arrangement as one visual decision. The draft's larger fans could obscure warnings and clip the ponytail. Record the owner's chosen appearance here. **Wait for explicit approval immediately before B02.** Approval of this plan does not approve the draft.

- [ ] **B02 · Approved specialization assets** — needs B01 approval. Use the same skeleton, sockets, controller, clip timing and collision sizes.

  **Build** the approved variant from D04 sources, new `Data/Paths/BladedancerLook.asset`, shared materials and required prop or mesh variants. Reuse `Game/Authoring/PathLook.cs` and `Game/Views/PathLookView.cs`. It swaps skinned meshes and socket props. Its rigid mesh replacement is currently axe-specific. If the approved fans change, support a reversible fan mesh swap with the original grips and trail anchors. Check for duplicate props, material leaks and cyan tint baked into equipment.

  **Prove** with new `BladedancerLookTests` using direct look application, restore and reapply. Compare idle, strafe, all strokes, spin, Glide, Barrier and death with base at identical angles. Defer real `PathChosen` wiring to B06a. No new gameplay modifiers from the appearance.

- [ ] **B03 · Blade Mastery, Razor Dance and Perfect Rhythm** — needs B02 and the base combat pipeline.

  **Build** on `DervishCombat`, `CrescentWaveSystem`, `PlayerStat.cs`, `Targeter.cs`, `StatusBoard.cs` and new `Core/Combat/PerfectRhythm.cs`. Exercise all ten passive ranks through test effects before publishing the path.

  | Gate | Skill | Cumulative changes in rank order |
  |---|---|---|
  | 11 | Blade Mastery · 4 | Increase basic damage → increase attack speed → raise per-wave hit limit → increase width and range. Apply to both singles and Twin. Align acquisition, focus, release and rendered range with the live reach. |
  | 14 | Razor Dance · 3 | One centre blade on every Twin → add two side blades → increase extra damage and penetration. Include normal, Trance A/B and final Twin. No independent Flow or Rhythm credit. |
  | 17 | Perfect Rhythm · 3 | One speed stack per successful basic and lose one per complete miss → raise maximum → bonus damage at full stacks. Clamp stacks. Preserve through movement and Glide, decay out of combat independently of Flow. |

  **Prove** in new `BladedancerPassiveTests` and `PerfectRhythmTests`. Use D01's release IDs to settle a basic once. Grant on first applied primary-wave damage, subtract only on terminal miss. Test late and out-of-order contacts, a side blade hitting alone, no-target idle, blocked shots, multiple victims, Trance hits, full-stack gain/loss, decay, pause and cleanup. Reserve the temporary fire-rate modifier slot before combat as `BattleRhythm` does. Use D01's hit outcome instead of the axe kill trigger. Keep the full-stack damage multiplier scoped to its source and remove it on stack loss. Check static `TargetingSpec.AcquireRange` cannot silently cap Mastery R4. Use the ordinary scorer, preserving axe targeting.

- [ ] **B04 · Fan of Blades and Dancing Blades** — needs B03.

  **Build** new `Core/Effects/FanOfBlades.cs`, `DancingBlades.cs`, matching authoring definitions and an orbit state owned by Dervish. Reuse D06 cast guards and eligibility, D01 flights and D08 layer priorities. Add a short adapted Crosswind release for Fan and a moving summoning gesture for Dancing Blades.

  | Gate | Skill | Cumulative changes in rank order | Auto |
  |---|---|---|---|
  | 11 | Fan of Blades · 4 | Five narrow energy blades → seven → each can pierce multiple enemies → a second seven-blade fan at a slight angle. | Group or targetable boss in range. |
  | 14 | Dancing Blades · 3 | Three temporary orbiting blades damaging nearby enemies while moving → five → greater orbit radius and duration. | Nearby eligible threat. |

  **Prove** with new `BladePatternTests` and `DancingBladesTests`. Assert counts and angles at each rank, per-blade victim lists, independent cover stops, no signature credit and stable cast costs. Sweep orbit arcs with the moving centre, including fast Glide, low frame rate and pause. Prevent per-frame repeat damage during continuous overlap, check re-entry, expiry, blocked targets and cleanup. Pool narrow blade views for Fan, Razor and orbit. Keep summoned blades visually distinct from the physical fans.

- [ ] **B05 · Thousand Cuts and overlapping skills** — needs B04. High visual and timing risk.

  **Build** new `Core/Effects/ThousandCuts.cs`, `Game/Authoring/ThousandCutsDefinition.cs`, a bounded schedule in Dervish combat and pooled cut effects. At **20**, R1 delivers rapid multi-angle cuts distributed across a group or concentrated on a lone boss. R2 increases count and area. R3 adds one heavy X-shaped finish. Auto needs a large group or vulnerable boss in range. Support Manual for all three path actives using D06's tap and guard rules. Keep a dedicated moving sequence on the action layer. Never teleport or hold the motor.

  **Prove** in new `ThousandCutsTests` and PlayMode `BladedancerMotionTests`. Check moving player, Glide, front guard, dying group, boss alone, exiting range, invulnerability, untargetable phases and no valid target. Re-evaluate each cut using eligible enemies within the cast area and deterministic ties. Skip invalid victims. Test exact counts, heavy finish once, no bonus Flow, no duplicate rewards and no pending strike after Clear. Capture all three actives with accelerated Twins, visible forward Finale, continuing orbit and enemy warnings. Mastery and Rhythm use no new action clips. Razor rides either Twin.

#### B06 · Path publication, interface and Continue

- [ ] **B06a · Path definitions and level gates** — needs B02–B05.

  **Author** `Data/Paths/Bladedancer.asset` (`path.bladedancer`), link it to B02’s approved look and create twenty `Data/Skills/Bladedancer/` definitions. Use `skill.bladedancer.<slug>` plus numbered suffixes like [Hurl R2](../../Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset). Chain every upgrade to the previous rank. Use the approved display order and gates below. Supply English and Pseudo names, descriptions and rank deltas with the assets. Assign the first character slot and set `_pathOpensAtLevel` to 11 together. `BootInstaller` discovers path ranks through the character. Avoid duplicate base registrations.

  | Order | Skill | Gate | Kind | Ranks |
  |---|---|---|---|---|
  | 1 | Blade Mastery | 11 | Passive | 4 |
  | 2 | Fan of Blades | 11 | Active | 4 |
  | 3 | Razor Dance | 14 | Passive | 3 |
  | 4 | Dancing Blades | 14 | Active | 3 |
  | 5 | Perfect Rhythm | 17 | Passive | 3 |
  | 6 | Thousand Cuts | 20 | Active | 3 |

  **Prove** with new `BladedancerPathTests` and `BladedancerProgressionTests`. Check the real catalog through `Game/Authoring/PathDefinition.cs`, `Core/Content/PathSpec.cs`, `Core/Progression/PathFlow.cs`, `TreeRules.cs` and `SkillTree.cs`. Use existing path indices after the three base branches. Reject confirmation and purchase at 10. Confirm freely at 11 with zero or nine base ranks, keep unspent points and reject repeat, empty or foreign choices. Test 13/14, 16/17, 19/20, mixed purchase order, exactly 20 path purchases, 9 + 20 = 29 at level 30 and no extra spend.

- [ ] **B06b · Path presentation and controls** — needs B06a.

  Connect `TreeViewPresenter`, Heroes details, `PathCardsView`, `StatusRow`, `SkillArcInput` and `SkillsPresenter`. Add six branch icons, status art in `Data/StatusIconBook.asset` and localized trigger and status rows. Show current stacks and decay separately from Flow. Check the eight-entry `StatusBoard` under combined buffs and debuffs. `SkillsPresenter.BondRank` only handles Bond triggers, so derive any displayed Dervish ranks from the tree. Show all four actives with cooldown, trigger, mode and upgrade changes. Keep Glide separate. Preserve ordinary skills, even if acquired after path selection. On choice apply the look once with a brief shimmer.

  **Prove** with new `BladedancerControlTests` and D09’s UI checks. Inspect the path on a locked hero, preview at 10 and choose at 11. Check all four buttons in both modes, separate movement, visible rank changes, status expiry and localization on narrow screens.

- [ ] **B06c · Path restoration and save compatibility** — needs B06b.

  Verify `PathFlow.TryDerive`, `RunSession`, `RunRecorder` and `PathLookView` with new `BladedancerResumeTests`. Extend D11’s sheltered fixtures. Check a base-only checkpoint, an unranked choice, one purchased rank and a full build with Manual settings. On restore dress silently from `RunStarted`.

  **Pass** when the path restoration row below holds after repeated Continue, including appearance and modifiers applied exactly once. Compare restored stats with a live build and confirm temporary effects clear. Keep the existing schema unless a failing fixture demonstrates a missing persistent field.

#### B07 · Combined playtest, performance and balance

- [ ] **B07a · Campaign and regression runs** — needs B06c.

  Run new `BladedancerCampaignTests` and the full local suites. Follow the matrix for controls, checkpoints, compatibility and existing heroes. Reuse B06c’s fixtures. Capture the normal and accelerated routes in both places, including repeated Home and Continue. Resolve gameplay, input and readability failures before profiling.

- [ ] **B07b · Pool capacity and Android performance** — needs B07a.

  Add `BladedancerPoolStressTests` and `BladedancerAllocationTests`. Reproduce the densest B07a encounters with overlapping full-rank effects. Verify bounded occupancy, zero hot-path allocations and clean recycling. Record the physical phone measurements below against the D11 baseline. Keep missing device evidence open.

- [ ] **B07c · Balance and final acceptance** — needs B07a–B07b.

  Compare pre-path, partial and full builds across both campaigns with the same seeds and progression. Use the tuning checks below. Keep revisions to authored values with matching assertions. Preserve the approved effects and rank order. Rerun affected tests and encounters after each adjustment. Verify the final revision against the acceptance matrix and repeat performance checks if load changed.

  **Bladedancer Definition of Done.** Owner-approved appearance works on choice and Continue. All six skills and twenty cumulative ranks pass independently and together. Four Auto/Manual buttons and Glide remain usable during combat. Both campaign victories, losses, interruptions, stage changes and restore flows work. Base Dervish, existing heroes and profiles pass regression. Visual and device evidence supports the chosen values, with unresolved checks explicitly left open. This completes the first specialization only.

## Verification matrix and release risks

Use the task checkboxes above as the only progress ledger for this plan. In the next session read the current instructions, check the branch and diff, then resume the first approved unchecked task with satisfied dependencies. Tick it only after its checks pass. Append one evidence line there with revision, test filter and counts, captures or device, remaining blockers and next ID. No calendar estimates or duplicate task briefs.

**Owner instruction for future sessions.** After verifying each completed task, commit only its files on `main` and push to `origin/main` without waiting for another request. Use `ALLOW_DIRECT_COMMIT=1` for the commit as required by the local hook. Preserve unrelated work, never force-push and verify the remote commit.

### Testing and evidence

| Check | Required evidence at D11 and across B07a–B07c |
|---|---|
| Local gates | Follow [Workflow §§2–3](../Workflow.md#2-verifying-in-the-editor), [Traps](../Traps.md) and [the local test guide](../../.amh/context/repo-map.md#local-review-build-and-tests). Format touched C# with `dotnet format whitespace --folder --verify-no-changes --include <files>`. Use Unity 6000.3.23f1, active Editor through MCP when available, batch `Tools/UnityChecks.cs` only in an unlocked worktree. Run focused EditMode and PlayMode fixtures per change and full suites at gates. Confirm fresh XML start times, total/passed/failed/inconclusive, skipped and failing names. Record unavailable checks explicitly. |
| Safe campaign runs | [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) around every PlayMode fixture. [AxeMasterCampaignDriver](../../Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs) hardcodes Beastmaster in Boot. Parameterize that narrow setup while preserving existing callers. Follow [SoulBondCampaignTests](../../Assets/_Project/Tests/PlayMode/SoulBondCampaignTests.cs) and [Axe Master review](AxeMasterReview.md). Test Start uses the ordinary profile and rewards. Protect the owner's saves for manual review too. Repeat Sunscar starts after Home to check the previously observed stall. |
| Campaign and saves | Boot normally and via Test Start in Jungle and The Sunscar. Check 1, 24, 25 and 30, all boss gates at 5-stage intervals and full progression through a campaign per place. Stage 25 supplies level 30 and 29 points. Verify purchase → Clear → enter 26 → Quit → repeated Continue, interrupted passage, application suspend/kill, Home, fresh run, defeat and victory. Compare the disk checkpoint before the restored scope can overwrite it. |
| Compatibility | Exercise `SaveMigrations`, `LocalJsonSaveStore`, `RunRecorder`, `SavedRun`, `SaveWriter` and `ResumeFlowTests`. Include fresh and prior v5 profiles, v8 runs and existing migration fixtures, interim base-only Dervish saves, old Ranger and Beastmaster builds, invalid ranks and stale Manual IDs. Preserve locale, settings, Shards, unlocks, selections, best stages, mode, seed and stream positions, XP, points, HP and persistent shield. Never persist Wind Barrier. No version change expected. If persistence requirements change, add versioned migrations and old fixtures before shipping. |
| Path restoration | Unranked choice survives live passage. A checkpoint with no purchased path rank can reopen selection. Derive a ranked path before restoring purchases, rebuild actives before Manual slots and apply each modifier once. Test first path rank alone and fully funded 25 → 26. New runs start empty. Quit retains the last checkpoint. Death and final victory retire it exactly once. |
| Modes and text | Auto is default. Test tap in either mode, hold without cast, toggling in Pause → Skills, cooldown preservation on upgrade, learned order and simultaneous ready skills. Apply the existing cooldown floor. Cover hero, deed and result, basic attack, movement, paths, branch names, every rank and delta, status, counts, triggers and cooldowns in [English](../../Assets/_Project/Data/Localisation/English.asset) and [Pseudo](../../Assets/_Project/Data/Localisation/Pseudo.asset). Verify key and placeholder parity, no fallback keys, truncation or formatting per tick. |
| Game view and phone | Review both landscape orientations, narrow and wide safe areas, mirrored controls, 48 dp targets, notch and gesture margins. Move, focus, cast and Glide simultaneously with touch, then repeat with keyboard. Capture normal-size and slow-motion transitions over foliage, pale sand, sandstorms, Matriarch air/ground phases, the King's leap, spin and returning scepter. Test overlapping threat rings while muted. |
| Existing behavior | Rerun `ProjectileSystemTests`, `SkillRunnerTests`, `PathInstallTests`, `CampaignProgressionTests`, unlock and save suites. Smoke Ranger Volley and roll, Marksman, Skirmisher and Echo Archer. Check Beastmaster returning axes, marks, Hound rescue and Swap, Packleader, Axe Master and Soul Bond riding. Keep the Oathbound test selectable and existing hidden content hidden. |

### Performance and balancing

- **Bound the worst case before authoring pools.** Compute maximum concurrent flights from fastest modified cadence × longest flight lifetime, rounded up with same-frame headroom. Include one main plus up to three Razor blades per Twin, both Fan volleys (14), three Crosswind waves, five orbiters, Finale and overlapping cut visuals. Include recast overlap under cooldown reductions. Size per-wave victim history from its hit cap. Prewarm only the selected hero's pools. Assert high-water marks and overflow with maximum-rank tests. Never drop gameplay hits to fit a visual budget.
- **Measure hot paths.** Avoid LINQ, boxing, closures, recurring collection growth, repeated component searches and per-frame UI formatting. Use warmed `AllocationAssert.None` with a non-recording event sink on sustained attacks, stack transitions, casts, expiry and recycling. Test Unity CPU/GPU, GC, physics query count, render batches, overdraw, pool reuse and memory after repeated runs. Update TMP only on value changes. No runtime Instantiate during a wave. Prefer a few shared mesh cuts, short trails and capped secondary particles over full transparent layers.
- **Phone gates** follow [Game Design §11](../GameDesign.md#111-device-tiers). At 18 enemies target 30 FPS, under 50 draws and 100k triangles per frame on low-end devices. At 28 target 60 FPS, under 100 draws and 300k triangles on mid-range. These are whole-frame budgets. Measure frame-time distributions, heat, memory and battery in repeated dense runs including a 20-minute soak. Reduce decorative density first. Keep hit geometry, timing, protection boundaries and warning visibility identical.
- **Tune after play.** At matched stages and empty Relic loadouts compare Ranger and Beastmaster against moving and stationary Dervish. Log time to clear, damage taken, single-target vs group damage by source, basic success rate, Flow fill and Trance uptime, percentage of shots at max Rhythm, misses after retarget, Crosswind cast cost vs skipped basics and Glide escape rate. Start from the shared basic-enemy 3–5 hit benchmark. Compare each active in Auto, Manual and held back. If speed stacking or Razor dominates, adjust one authored value at a time and repeat the same encounters. Do not nerf moving fire or retune other heroes silently.

### Open playtest readings and handoffs

| Issue | Recommended first reading and verification |
|---|---|
| Perfect Rhythm and late hits | Score the main basic wave once. Extra-only contacts give no credit. Settle a loss at actual expiry, cover or last possible contact. Review side-only hits and auto-aim misses with the owner if the penalty feels unfair. Keep Flow independent. |
| Cast conflicts and orbit damage | Start with one short foreground gesture at a time. Never spend cooldown on a refused cast. Let ongoing orbit and scheduled cuts continue while steering. Test overlapping Glide and Trance. Start orbit damage with one contact per blade per pass. Tune retouch rules, group thresholds, durations, counts and stack caps from recorded play. |
| Visual and platform risk | Wide fans, the full turn and overlapping white cuts can conceal threats. Prioritize readable warnings, ground shadow and precise protection cues. Review the final path effects at phone scale before polishing. A successful Editor run cannot establish Android thermal or touch performance. |
| Other launch work | Supply stable attack, cast, damage, death and landing events for sound and optional haptics, and expose moving-fire rules to future tutorial copy. Keep the standard health, revive and run-end hooks available. Arena must later isolate Continue. Relic effects need their own owner review. Final display naming remains open. |

**Remaining visual approvals.** D04 requires owner approval of the modeled base hero before final rigging. B01 separately covers Bladedancer’s appearance.
