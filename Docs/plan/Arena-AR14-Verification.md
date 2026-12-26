# AR14 · Accelerated XP and all seven specializations

26 December 2026 · Windows Unity 6000.3.23f1 · clean main base `f56d4356` plus AR14 · [Implementation plan](Arena-Implementation.md#phase-3--first-playable)

## What changed

[ArenaXpProfile](../../Assets/_Project/Core/Content/ArenaXpProfile.cs) prices the twelve target levels once per run. It sums the actual float costs from the mode's [XpCurve](../../Assets/_Project/Core/Content/XpCurve.cs) in double precision, takes one ceiling at each cumulative target and subtracts the previous ceiling. The formula remains 20 + 5.5 × level^1.4. The profile returns zero beyond the sheet and at any admission already at level 30. Only the first four encounters exist.

[ArenaXpAllocation](../../Assets/_Project/Core/Director/ArenaXpAllocation.cs) uses the resolved arrival's integral XP as its weight. This preserves the authored relative value of bodies without changing the saved plan, threat costs, combat or draws. Frog and Scorpion weigh 18, Pitcher 21. Only finite required bodies participate in ordinary waves. For each, take the integer quotient of budget × weight divided by total weight. Give one leftover unit to each largest remainder, taking the earliest in plan order on ties. The 81 XP opening therefore pays 17, 16, 16, 16 and 16 by ordinal, including in reverse kill order. No RNG. The four reused arrays hold 40 entries each. Products of two positive Int32 values and sums of 40 weights fit Int64. A residual scan is bounded by the body count. Empty pools pay zero. Bad ordinals, nonpositive eligible weights and over-capacity splits fail before release. Campaign keeps exact [StageXpAllocation](../../Assets/_Project/Core/Director/StageXpAllocation.cs) weights.

The allocation reserves finite children immediately after their parent in the calculation. When AR12 assigns live child ordinals at the split, each indexes the already priced share of its parent group. The test substitutes Brood for one Frog before admission. Four Frogs receive 14 each, the parent 19 and three Scorplings 2 each. Both 50 ms and 1 s death steps finish at 81. A delayed or relocated warning, missing body, cancelled placement or reissued ordinal never draws a new share.

[ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) allocates at admission and validates each death against the current ID, ordinal, friendly or pet source, summon flag and score bit. Effective friendly damage still counts once up to HP removed, including attacks on summons. Only accepted kills bank XP and the kill-heal count. The Arena branch bypasses native and Campaign boss XP in [EnemySystem](../../Assets/_Project/Core/Ai/EnemySystem.cs). [AxeHitResolver](../../Assets/_Project/Core/Combat/AxeHitResolver.cs) also gates Battle Rhythm on an appointed non-summon in Arena. Enemy self-damage, cleanup, unappointed deaths and stale reports cannot pay. The current source vocabulary has Friendly, Pet, Enemy and Cleanup. No environmental encounter exists. The non-friendly cases exercise the exclusion without adding a hazard.

[RunSession](../../Assets/_Project/Core/Run/RunSession.cs) retains its single director, single floor, frame order and physics synchronization. A lethal exchange records kills and damage first, then disposes without XP, kill sustain, clear or recovery. A living frame drains once, syncs the tree and applies legitimate kill healing before recovery. Same-frame shares coalesce into one grant. Disposal discards pending rewards. Reaching the cap keeps the drain and spending live. XP has no connection to Shards or the settlement ledger.

## Tracker results

These are whole-budget grants to the production tracker. The last column is XP carried toward the next threshold. At cap the tracker clears the residual and displays a full bar. All twelve integer totals and levels matched the proposed sheet.

| Wave | XP | Cumulative | Level | Bank if unspent | Carry |
|---:|---:|---:|---:|---:|---:|
| 1 | 81 | 81 | 3 | 2 | 0.8799591 |
| 2 | 130 | 211 | 5 | 4 | 0.225257874 |
| 3 | 313 | 524 | 8 | 7 | 0.7172241 |
| 4 | 475 | 999 | 11 | 10 | 0.481719971 |
| 5 | 418 | 1,417 | 13 | 12 | 0.682373047 |
| 6 | 792 | 2,209 | 16 | 15 | 0.916778564 |
| 7 | 1,004 | 3,213 | 19 | 18 | 0.6044922 |
| 8 | 1,231 | 4,444 | 22 | 21 | 0.01687622 |
| 9 | 1,473 | 5,917 | 25 | 24 | 0.73828125 |
| 10 | 1,121 | 7,038 | 27 | 26 | 0.353759766 |
| 11 | 1,237 | 8,275 | 29 | 28 | 0.0264892578 |
| 12 | 664 | 8,939 | 30 | 29 | 0 |

Individual grants in the live opening produced 0.8799591, 0.225257874, 0.7172241 and 0.4817047 on all three heroes. Float addition and subtraction at different grant boundaries explain the roughly 0.000015 difference at level 11. No rounding of live XP or adjustment to level took place.

**Growth.** Each level adds 0.03 to the pooled maximum HP percentage and 0.02 to weapon damage, after flat additions and before multiplicative factors. With no other modifiers the factors at 3, 5, 8, 11 and 30 are 1.06/1.04, 1.12/1.08, 1.21/1.14, 1.30/1.20 and 1.87/1.58. Growth heals the hero and existing lead pet by their actual increase in maximum HP. A controlled five-kill grant crossed two levels with 20 HP missing and left 20 missing through rest. The damage check with additional modifiers gave (base + 3) × 1.14 × 1.25. One point and one level event per threshold. No extra heal or XP at recovery.

**Plateau.** After the twelve grants, one warm-up and 100 measured allocations (waves 13–113) each used 40 controlled finite slots. All 4,040 shares were zero. Attempted extra grants of 10,000 also left level 30, 0 XP, 29 banked points, a full bar, 29 level events and 12 XP events. No substitute reward. Future-role arithmetic covered only marked Hunt targets, only appointed boss roles, and an 81 XP Survival pool with 20 + 20 for kills and 61 left if one was skipped. No expiry or later encounter was played.

## Real opening combat

[ArenaCombatTests.FourWaves](../../Assets/_Project/Tests/PlayMode/ArenaCombatTests.cs) in capture run `45fb3505` used seed 9 and the production RunTicker, session, greybox, Unity sensing, motor, camera and views. Scripted stick input followed the target, stopped in range and used the movement skill. The driver spent on existing base skills and pressed Manual. No kills, XP or levels were injected. The survival aid below 35% HP could heal half maximum HP. Only Ranger used it. The first six simulated seconds used normal time, followed by 50 ms capture steps. The table records the clear event before any subsequent input. Clock readings are unpaused elapsed / combat in seconds.

| Hero | Wave | XP / total | Level | Bank / spent | HP / max | Weapon damage | Elapsed / combat |
|---|---:|---:|---:|---:|---:|---:|---:|
| Ranger | 1 | 81 / 81 | 3 | 1 / 1 | 39.4 / 95.4 | 13.52 | 15.263 / 15.263 |
| | 2 | 130 / 211 | 5 | 3 / 1 | 76.5 / 100.8 | 14.04 | 39.313 / 36.813 |
| | 3 | 313 / 524 | 8 | 6 / 1 | 89.7 / 108.9 | 14.82 | 59.663 / 54.663 |
| | 4 | 475 / 999 | 11 | 9 / 1 | 73.8 / 117 | 15.60 | 94.363 / 86.863 |
| Beastmaster | 1 | 81 / 81 | 3 | 1 / 1 | 106 / 106 | 6.24 | 11.012 / 11.012 |
| | 2 | 130 / 211 | 5 | 1 / 3 | 112 / 112 | 6.48 | 31.762 / 29.262 |
| | 3 | 313 / 524 | 8 | 4 / 3 | 113 / 121 | 6.84 | 53.012 / 48.012 |
| | 4 | 475 / 999 | 11 | 7 / 3 | 78 / 130 | 7.20 | 81.312 / 73.812 |
| Dervish | 1 | 81 / 81 | 3 | 1 / 1 | 90 / 106 | 10.40 | 10.259 / 10.259 |
| | 2 | 130 / 211 | 5 | 3 / 1 | 96 / 112 | 10.80 | 27.309 / 24.809 |
| | 3 | 313 / 524 | 8 | 6 / 1 | 89 / 121 | 11.40 | 47.259 / 42.259 |
| | 4 | 475 / 999 | 11 | 9 / 1 | 50 / 130 | 12.00 | 69.509 / 62.009 |

At normal speed around 6 s, Ranger had made four attacks with 49 damage, Beastmaster two with 43 and Dervish seven with 72. At the end Ranger had launched 77 arrows, Beastmaster had 67 outbound and 49 returning axe contacts plus 37 bites, and Dervish had 39 Flow gains. HP reconciled to base + growth − HP damage + assistance. Ranger 90 + 27 − 144 + 100.8 = 73.8, Beastmaster 100 + 30 − 52 = 78 and Dervish 100 + 30 − 80 = 50.

Each reached the specialization gate on the fourth clear with 28 kills, 984 effective damage and 20 accrued Shards. Three automatic rests added exactly 7.5 s. The first eligible times of 94.363, 81.312 and 69.509 s all precede the proposed 150–210 s range. These are three scripted examples on one seed. No encounter adjustment. No path was chosen here because the practice session ends on that tick before wave 5.

The expanded PlayMode repeat without captures reached the same levels and carries at 94.353, 81.253 and 68.603 s. Final HP was 73.8, 86 and 70. The opening frames use real Editor deltas, so contact timing and injuries can differ. The deterministic comparison below uses identical snapshots in Core.

## Controlled path and cap checks

Seven new sheltered launches used the same production floor and opening director. The test called the run's LevelTracker.Grant with 918 XP, let the session sync the tree and opened Pause → View Tree during combat. Each preview was locked at 10 with nine points. After resuming, the driver finished all five released bodies with EnemySystem damage. Their 81 XP opened the choice at 11 in the first ordinary rest. Scripted confirmation happened on the frozen rest clock at 4.033–4.044 s. This timestamp measures the fixture only. It has no bearing on the opening balance times.

The UI confirmed exactly once for free with ten unspent points and zero ranks. One path purchase left nine points. The rank, path and bank survived admission. During wave 2 a controlled grant of 7,940 brought the total to 8,939. Each hero spent the remaining 28 points through the tree, changed one toggle to Manual in Skills and used the on-screen skill arc. Auto remained on for the others. Wave 2 then cleared through actual combat with scripted movement. Every row ended at 11 kills and 388 effective damage to display precision, 29 level events, 0 XP carried and no extra points or legacy payout.

| Path | Locked 10 / free 11 / partial | Base + path ranks | Manual S1 | Other observed casts | Max HP / weapon | Legacy refund / invalid duplicate |
|---|---|---|---|---|---:|---|
| Ranger · Marksman | Pass | 9 + 20 | Rain of Arrows | Binding Shot, Hunter's Snare, Killshot | 168.3 / 20.54 | 1 / refused |
| Ranger · Skirmisher | Pass | 9 + 20 | Ricochet Shot | Storm Run, Whirlwind, Volley | 168.3 / 20.54 | 1 / refused |
| Ranger · Echo Archer | Pass | 9 + 20 | Mirror Image | Crossfire, Hall of Mirrors | 168.3 / 20.54 | 1 / refused |
| Beastmaster · Packleader | Pass | 9 + 20 | Howl | Frenzy | 197 / 10.2 | 1 / refused |
| Beastmaster · Axe Master | Pass | 9 + 20 | Hurl | Axe Storm, Pounce | 197 / 10.2 | 1 / refused |
| Beastmaster · Soul Bond | Pass | 9 + 20 | Maul | No other cast observed in this window | 197 / 10.2 | 1 / refused |
| Dervish · Bladedancer | Pass | 9 + 20 | Fan of Blades | Dancing Blades | 187 / 15.8 | 1 / refused |

These combat values include purchased modifiers. For example, the unspent Beastmaster at 30 has 187 HP and 9.48 weapon damage. The completed build has 197 and 10.2. The matrix records representative casts. It makes no claim that every automatic trigger fired.

For each path [ArenaFlowTests](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.cs) also ran all twelve grants without any spending or choice, then selected and spent all 29 at cap. Separate cases covered base-only, partial, explicitly chosen with no path ranks, unlocks at 11/11/14/14/17/20, prerequisite failures, foreign nodes, repeated purchases, overspending and stable Manual positions after freeing a lower slot. The existing ArenaBuild and ArenaSnapshot validators accepted controlled live values including fractional XP, explicit path, ordered purchases, equipped actives, Manual slots and the unspent and spent cap. These checks use a synthetic envelope in memory. AR17–20 still own live snapshot capture, restoration and interrupted-wave replay.

**Refund scope.** The current free tree has no live respec. Each path used the supported Campaign v8 recovery operation. One valid root and one removed higher rank at level 11 changed eight pending points to nine, preserving one purchase. Replaying the surviving purchase kept nine. A duplicated removed rank was refused. The existing clamp test also protects the cap. No Arena refund command or save migration was added.

**Manual Volley.** Review of the opening Ranger's slot found a gap in v1 content validation. RunSession registers Volley from a passive affecting the player's VolleyEvery stat. SkillRunner can put it in a Manual slot, while the original validator accepted only SkillKind.Active in Equipped. [ArenaBuild](../../Assets/_Project/Core/Save/ArenaBuild.cs) now also recognizes that purchased passive in the hero's own base tree when the hero has Volley. Starting loadout rules remain unchanged. The future recorder needs to include Volley in Equipped alongside ordinary actives when it occupies a slot. No fields, versions or Campaign rules changed.

### Inspected captures

These are 1280 × 720 Editor camera and canvas captures. The opening column shows level 5, banked points and growth feedback in the genuine runs. The other columns show controlled states. Compare the [locked Marksman preview at 10](Arena-AR14/ranger.marksman-locked.jpg) with the enabled choice one level later. The same three base rows remain available. Filled pips, rank details and the zero bank show the completed trees. The top strip is full and reads MAX. The existing stage label still reads Stage 1. Dervish still has two unavailable path placeholders.

| Hero | Opening | Free choice | Full ranks | Auto / Manual | Level 30 combat |
|---|---|---|---|---|---|
| Ranger | [Volley](Arena-AR14/ranger-opening.jpg) | [Marksman](Arena-AR14/ranger.marksman-choice.jpg) | [Killshot](Arena-AR14/ranger.marksman-ranks.jpg) | [Rain of Arrows](Arena-AR14/ranger.marksman-skills.jpg) | [Marksman](Arena-AR14/ranger.marksman-max.jpg) |
| Beastmaster | [Hound](Arena-AR14/beastmaster-opening.jpg) | [Axe Master](Arena-AR14/axe-master-choice.jpg) | [Axe Storm](Arena-AR14/axe-master-ranks.jpg) | [Hurl](Arena-AR14/axe-master-skills.jpg) | [Axes and Hound](Arena-AR14/axe-master-max.jpg) |
| Dervish | [Crosswind](Arena-AR14/dervish-opening.jpg) | [Bladedancer](Arena-AR14/bladedancer-choice.jpg) | [Thousand Cuts](Arena-AR14/bladedancer-ranks.jpg) | [Fan of Blades](Arena-AR14/bladedancer-skills.jpg) | [Fan and orbit](Arena-AR14/bladedancer-max.jpg) |

## Integrity and performance

- On a simultaneous last kill and player death, the previous four kills had earned 65 XP, level 2 and one point. The fifth kill brought damage to 180 and kills to five. The level, XP and points stayed unchanged, with zero clear credit, no pending XP or kill sustain and a single end. A missing or repeatedly despawned ordinal received only its original 17 on the final valid kill. The poison, pet, projectile, unappointed, self-damage, synthetic event and stale ID probes separately exercised ownership. Three repeated summons gave no Battle Rhythm, XP, kill credit or healing. An appointed axe kill at cap still produced a stack and four HP with the test sustain modifier.
- The AR13 checks exercise both moving edges, frozen Menu, Skills and Tree holds, conflicting pause requests, suspension, Home, Quit, recovery teardown and repeated launch. The same camera, stage index and floor persisted. The tests retain Volley and shade timers, Hound recovery, ride and transformation, axe resources, Flow, Trance and ongoing self-effects. World attacks and stale targeting retire once. A late five-level grant with a running Axe Storm and queued movement already consumed preserved the exact cooldowns, charges, axes, effect reading and lead Hound.
- [ArenaComposerTests](../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) checked 1,000 seeds, 4,000 plans and their replays, 9,034 Spawn draws, 477 Hordes and 503 Ambushes. Every plan conserved its assigned budget with equal per-ordinal shares on replay. The controlled session traces compare XP, level, points, score, phase, warnings and all five streams each frame. Delayed placement, relocation and a zero-delta hold extended time by 4.35 s without moving future draws. The next Spawn samples for seeds 0, 9 and −505 remained 212231, 432362 and 2627.
- [ArenaXpTests](../../Assets/_Project/Tests/Game/Arena/ArenaXpTests.cs) covered fractional carry, exact and quarter-point-below thresholds, several grants in one frame, a large finite grant, maximum weights and invalid inputs. AllocationAssert.None passed 200 full 40-slot apportionments with Int32 maximum budget and weights, the cap loop, late growth, and the per-hero AR13 combat, active effect, death, recovery, rest, admission and terminal loops. These are warmed Core measurements. Construction, initial import, skill menu purchases, rendering and test captures are outside them. The 40 appointments are logical capacity, never a claim of 40 concurrent enemies or device frame time.

## Verification record

The CLI reported no open Editor and the worktree was unlocked. These runs used the pinned Windows Editor in batch mode. Focused runs used Tools/UnityChecks.cs. The full run used the same executable without a fixture filter. Each job wrote a fresh NUnit XML under Logs/UnityChecks. Times are UTC on 26 December 2026. Job counts overlap.

| Job and mode | Submitted | XML start → end | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| c32e414c Edit | 12:38:39 | 12:39:24 → 12:39:28 | 134 | 134 | 0 | 0 | 0 |
| d1fa4a4f Edit | 12:42:06 | 12:42:42 → 12:42:46 | 114 | 114 | 0 | 0 | 0 |
| 45fb3505 Play with captures | 12:44:23 | 12:44:40 → 12:49:18 | 16 | 16 | 0 | 0 | 0 |
| 0d1b5eb5 Edit | 12:49:27 | 12:50:39 → 12:50:45 | 172 | 172 | 0 | 0 | 0 |
| ar14edit1 full Edit | 12:51:06 | 12:51:50 → 12:53:44 | 9,414 | 9,305 | 17 | 1 | 91 |
| 4f061c97 expanded Play | 12:53:50 | 12:54:16 → 13:06:55 | 107 | 107 | 0 | 0 | 0 |
| 1515d903 final Edit | 13:07:01 | 13:08:13 → 13:08:26 | 584 | 584 | 0 | 0 | 0 |

The full run preceded the narrow Manual Volley validation fix. The final selection checked that change and affected callers. [ArenaDiskTests](../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) passed 63/63 including JSON round-trip of purchased Volley in the second Manual slot, refusal in starting loadouts and rejection of an unrelated passive. ArenaFlow validated live Manual Volley with each capped Ranger path. Also included ArenaReload, ArenaSnapshot, ArenaLaunch, ArenaSettlement, ArenaScore, ArenaXp, ArenaComposer, ArenaSpawns, SkillRunner, RunSessionResume, StageFlow, PlayerCombat, CampaignProgression, CampaignBossXp and StageXpAllocation.

The first selection covered ArenaFlow, ArenaComposer, ArenaSpawns, EnemySystem and StageXpAllocation. A subsequent compilation attempt `8cf33d7a` stopped before tests with CS0136 in the new composer sweep. Renaming a shadowing ordinal fixed the test. After verifying the failed Editor had exited, its stale empty lock was cleared. The 114 added the XP, level and Campaign boss checks to the opening flow and composer selection. The captured PlayMode fixture exercised all 16 ArenaCombat cases. The 172 comprised ArenaFlow 75, ArenaXp 4, ArenaComposer 11, ArenaSnapshot 11, RunSessionResume 58 and PathInstall 13.

**Why widen.** EnemySystem and the axe kill callback have callers throughout combat. The full EditMode suite checked those callers, all progression systems, stage and checkpoint compatibility, presentation and storage. Confirmed passing counts include EnemySystem 32, SkillRunner 71, LevelTracker 24, LevelGrowth 13, AxeMasterReward 9, StageXpAllocation 8, CampaignBossXp 10, CampaignProgression 8, WaveComposer 27, SpawnDirector 39, StageFlow 77, RunSession 42, ResumeFlow 50, TestStart and its panel 10 each. ArenaScore 38, ArenaSettlement 54, ArenaDisk 62, ArenaReload 2, ArenaLaunch 29, ArenaEntry 10, ArenaSpawns 37, PlaceWriter 9, SaveWriter 19 and ShardWriter 16 passed. Campaign and Descent retain native/stage allocation, boss rules, growth, choices and existing saves. These are regression and integration checks. No full Campaign or Descent playthrough is claimed.

**PlayMode.** The expanded selection repeated the AR13 coverage with the seven new path cases. ArenaCombat 16, ArenaRouting 2, ArenaWarning 3, AxeMasterPause 1, AxeMasterVisual 2, BeastmasterEntry 5, BootSmoke 15, DervishVisual 13, FrameOrder 21, GreyboxTraversal 3, PoolingLifecycle 6, RunBody 3 and SaveShelter 17 all passed. It covers the production tick, frame ordering and movement, scene and save ownership, re-entry and affected character views. Unity service entitlement messages and a graphics upload buffer warning appeared in the Editor logs. The offline checks completed and the captured frames were readable.

**Baseline investigation.** Full EditMode exited 2. Comparing the complete 109 non-passing cases by full name, result, label and failure message against the local [AR01](Arena-AR01-Verification.md), [AR12](Arena-AR12-Verification.md) and [AR13](Arena-AR13-Verification.md) XML produced zero differences in each comparison. The HUD count was 61 versus 43. The 12 legacy hero grid failures involve absent cards, portraits and roster counts. Two palette expectations and two batch-sensitive enemy bar sizes remain unchanged. The Editor clock case stayed inconclusive. The 91 skips still need external art inputs. No baseline assertions were relaxed.

```text
Failed Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
Inconclusive Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock
```

## Protection and limits

The initial disk check showed 7.84 GiB free. Sixteen selected JPEGs total 2,362,004 bytes. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) protected PlayMode. The 870-byte profile.json and a separately verified backup had SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. During Play, the parked file had that same hash and the shelter held eleven absence markers. The controlled and opening runs checked their disposable profile and inactive Campaign checkpoint byte for byte. Practice wrote no Arena slot. The user's profile came back unchanged. The original run.json, arena.json and all nine .tmp, .bak and .backup variants remained absent after testing, with no shelter or test saves left.

All 13 touched C# files passed the whitespace gate. Local evidence links and diff whitespace were checked. Unity's generated TimeManager change was restored.

This evidence is from scripted desktop Editor runs. It establishes neither human balance nor Android timing, thermals or device performance. No later encounter, boss recovery, public entry, new HUD, settlement journey or live Resume was implemented. The first boss, wave six and the G1 journey remain in AR15–16. G1 is pending. Stop here.
