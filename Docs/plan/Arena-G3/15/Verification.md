# G3-15 · Armored

31 December 2026 · main `5e61965beb421e66b5f2e9acf96c9c1cc64d3f02` plus this task · Windows Editor 6000.3.23f1 · [Phase C](../../Arena-G3-Improvements.md#phase-c)

## Combat and ownership

[EnemySystem.ResolveDamage](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) still resolves every ordinary hit. It rejects absent and dead IDs. The existing native DamageTaken and ward factors apply once. The intact [binding](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) supplies the accepted Armored payload. The resolver compares pre-hit current HP strictly against pre-hit MaxHp × BreakHp, then multiplies the entire eligible amount by 1 − Reduction. No epsilon, split hit, extra HP, new shield or protection interval. The native shoulder or Health path retains its guard and immunity checks, granted absorption, ordinary shield, HP clamp and lethal handling. The arithmetic before a blocked result has no side effects. A genuine execution keeps its direct branch, with no armour contact or artificial break.

Positive HP damage at or below the threshold latches ArmorBroken once before accepted-hit and death observations. The crossing replaces the spark with a break. The synchronous value event names wave, ordinal, rental and a monotonic per-life sequence. Sequence counts protected contacts and the one break. Health recovery cannot reset either field. The existing death record captures the updated binding before release. A parked life keeps its HP, grants and binding through replacement. Only the transient view is released. No save or random operation in the hit path.

[Focused cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Armored.cs) use an accepted W11 ordinal, then close the draw gates for replay. The arithmetic fixture resets only its test Health and establishes pre-hit HP independently. Production maximums remain authored and scaled.

| Max / before | Request | HP lost / remaining | Result |
|---|---:|---:|---|
| 100 / 100 | 20 | 15 / 85 | Intact. Healing to full retains protection |
| 100 / 100 | 80 | 60 / 40 | One break. Heal 20, hit 8 loses 8. Heal to 100, hit 80 loses 80 |
| 100 / 80 | 40 | 30 / 50 | Equality breaks once. Same healing sequence retains the break |
| 100 / 50 | 4 | 4 / 46 | No pre-hit protection |
| 100 / one float above or below 50 | 4 | 3 or 4 respectively | Adjacent single-precision inputs, both end broken |
| 83.5 / 42.875 | 1.5 | 1.125 / 41.75 | Exact fractional equality |
| 100 / 100 | 100000 | 100 / 0 | One break, one death and one kill, 100 credited |
| 100 / 100, 20% reduction, 60% break | 10 then 46 | 0 then 40 / 60 | ×0.5 native scaling spends 4 granted points, ×1.25 on the piercing hit spends 6 then 40 HP. Pet request 4 then loses 5 |
| Scaled W11 | Poison pulse 2, arrow 4, pet 4 | 1.5 + 3 + 3 | Execute removes remainder. One kill, no break on execution |

Negative, zero, stale, invulnerable and blocked requests generated no accepted HP damage or armour event. On a same-step hero hit for current HP then pet overkill, the first hit removed 75%, the pet owned the death, and a third hit did nothing. One XP grant matched ArenaXpAllocation, one kill heal restored 4 and total credit equalled starting HP. [ArenaFlow](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) retains source, current ID and appointment checks. Shield loss, prevention, healing, self damage, cleanup and excess damage add no friendly HP credit. Split children, summons, Hunt escort shares and the [AR27 owner rule](../../Arena-AR27-Verification.md#lifetime-and-accounting) are unchanged.

PlayerCombat swings, returning axe passes via AxeHitResolver, repeated CutSequence hits and ProjectileSystem contacts enter ApplyHeroDamage. Poison, zones, traps, shades and minions use ApplyDamage. HoundHit and PetSpit supply direction to ApplyDamageFrom. Hawk and ordinary Killshot hits pierce frontal guards only. Killshot execution bypasses scaling. Focused controls cover guard arcs, immunity, reflection, mitigation, vulnerability, granted shields, Shaman haste and Priest healing, projectile order and XP, overlapping Hurl and Whirl and Campaign damage. Marking, poison scheduling, native flashes, timed attacks, boss pairing and Croaker were untouched.

## Production and replay

The [asset](../../../../Assets/_Project/Data/Modes/Arena.asset) and [Core defaults](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) enable only Armored. The existing Inspector derives its vetted toggle from the initial validated rows. It still edits first wave, targets, percentages, weight and limit. Import and reimport tests check the settings including edited 21% and 52% values. Unsupported Haste, Shielded, Regeneration, Berserker with Unyielding, Commander, Enraged and Explosive remain disabled. Enabling each fails validation. Approved 25% and 50% are distinct from trial W11, weight 3, one direct copy, 100% target weights and the existing sparse bands.

[Production comparison](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) drew seeds 1, 7, 18, 38, 306, 2, 3 and 4 through W26, seed 1 through W51. The 233 draws matched an all-disabled control on ordered arrivals, objective, cap, cost and five post-draw cursors. No modifier through W10 or on any fifth wave. Only non-Elite Required Frog, Scorpion or Bullfrog rows received the frozen 0.25 / 0.50 payload. One sustain maximum also respects the direct and simultaneous limits. ArenaMixTests exercised filtered tickets, independent gates, exclusions and quotas under isolated configurations. No direct marked, promoted, support, boss, summon, split family, child, guard, reflection, healer or other specialist assignment.

| Seed | W11 | W12 | W16 | W21 | W26 | W51 |
|---:|---|---|---|---|---|---|
| 1 | None | Scorpion 9 | None | Frog 14 | Scorpion 7 | Bullfrog 24 |
| 7 | None | None | Scorpion 12 | Frog 19 | Scorpion 1 | — |
| 306 | Bullfrog 10 | None | None | Frog 5 | Frog 6 | — |
| 18 | None | Scorpion 14 | None | Scorpion 1 | Frog 15 | — |

The [G3-14 W26 Hunt opening](../14/Hunt.json) remains unchanged. Its accepted Bullfrog 8 carries 0.21 / 0.50 and takes 3.16 from 4. Fresh seed 18 W26 instead draws Frog 15. Closed-gate restore and changed settings preserve accepted effects and ordering without rerolling. [G3-12](../12/Verification.md) still compares all-disabled against isolated multi-effect draws. [G3-13](../13/Verification.md) and G3-14 closed-gate tests use explicit disabled catalogues. Arena v2/rules 2, v1/rules 1, previous regular-growth and movement openings, Campaign v8 and profile v6 keep their readers. No DTO, migration, settlement, receipt or rest changes. Combined movement cap 1.30, Elite factor 1.20 and ceiling 2.40 remain intact.

The production successor test restored a zero-assignment W11 Normal opening from a closed catalogue, cleared it, acknowledged rest, and admitted the same new W12 plan. Its Scorpion 9 lost 15 on an actual 20-point hero hit. The legacy disk and growth tests separately exercised old v1 and earlier v2 payloads and unchanged bytes.

## Presentation and rental boundaries

[EnemyViews](../../../../Assets/_Project/Game/Views/EnemyViews.cs) prewarms the animated back anchor once on each relevant rig. The paired sides of three overlapping bevelled metal bands follow the frog spine or the lower, narrower scorpion body, using the model's rotation and scale. The Bullfrog shares the frog skeleton at 1.30 scale. [ArenaCueBatch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) writes the existing dynamic vertex buffer. It retains ArenaAlpha's shared material, depth testing and existing order below hostile cues. There is no new draw pass, cloned skin, VFX object, collider, text, camera change or input handler. The compact G3-14 crest and the shell disappear together. Native white flash, enemy bar, Elite diamond, Hunt indicator and telegraphs continue independently.

[ArenaCues](../../../../Assets/_Project/Game/Views/ArenaCues.cs) uses the existing simulation elapsed time. Repeated hits within 160 ms finish a single eight-ray spray. A break takes priority and throws eight two-tone rotating metal pieces in an expanding arc for 320 ms. The event watermark rejects duplicate delivery. Lethal crossing snapshots the center, scale and original start when the view dies. Only those values outlive the slot. A later death during an existing break keeps its original deadline. Wave retirement clears the whole buffer, including unfinished decoration. This preserves the immediate success and teardown boundary even on a final kill.

| Edge | Observation |
|---|---|
| Warnings and admission | Relocation and cancellation retain ordinal and capacity. No style before live bind. Repeated bind keeps the current sample. Only the accepted payload grants a crest |
| Repair above and below half | W26 Bullfrog lost its body twice. ID 8 → 9 retained 84.67999 HP, sequence 5, intact. ID 9 → 10 retained 34.79149 HP, sequence 7, broken. Each new ID started without a pulse. A 4-point piercing hit on the first replacement lost 3.16. Healing the second to full then hitting for 4 lost 4 |
| Missing body and reuse | W11 repeated three full warnings of at least 1 s. Old IDs failed, native summon reuse of the same agent had no binding. Replacement could immediately take damage. No repair XP or kills. Real deaths remain spent |
| Freeze and resume | The break reached 50 ms, held the same sample through Pause, Skills, tree and suspension, then reached 100 ms on one resumed frame. Two durable-hold frames stayed frozen. Zero-delta samples and repeated reads did not advance time |
| Hunt and Survival | Both intact and broken Survival actors retired with one pose and no artificial kill or break. Two marked Hunt deaths cleared the crowd, with no survivor heal or credit. The 350 ms detached fade includes skin only. ObjectiveEdges recorded 3 Hunt and 10 Survival poses at 150 ms with alpha 0.5714, zero at 350 ms and the banner gone at 1.2 s. Immediate ordinary summon reuse returned the same view with no armour. Empty rest and W27 started clean |
| End, defeat, Finish, Retry and unload | RuntimeRetirement, ObjectiveEdges and ArenaCombatTests exercise the common retirement, terminal and recovery paths. The run-scoped listener is disposed with EnemyViews. Interrupting a live scene empties the old pool. Restarting the accepted W11 opening restored full HP, sequence zero, starting totals and cursors. No mid-fight state persisted |

The W26 CueOpening control compared presentation sampling on/off through a protected hit, crossing, kill and Hunt completion. Equal traces include positions, contact damage, attack telegraphs, identity, HP, bindings, event timing, death source, totals, XP, level, points, objective, phase and Spawn / Offers / Affixes / Drops / Misc cursors. The fixed-input Ranger Marksman replay compared Low, Mid and High through W20. All tiers submit the same armour channels. Intended reduced damage differs from ordinary combat. Rendering uses no gameplay RNG.

## Muted game camera review

[ArmoredRentals](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Armored.cs) uses the actual Ranger camera, EnemyViews and damage resolver. The original save supplies the Bullfrog. Two isolated copies replace only the assignment array with one legal 25% payload at Frog 10 or Scorpion 12. These two copies demonstrate supported rigs. Only production draws inform frequency. The fixture holds simulation and arranges real views for comparisons, restoring positions before active simulation. The companion [ModifierCrowd](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Cues.cs) stress pass retains G3-14's extra styles, counts, recipients, ground range and overlapping danger. Its synthetic channel pulse uses sequence 2 because the first real hit now consumes 1. Those samples do not enable other effects.

- [Armour, protected hits, break and healing](armor.png) uses original-resolution crops. The first probe exposed the scorpion's bands sinking into its back. Raised and widened the facets, spread the break further and moved live sparks and fragments to the animated anchor. The narrow plates leave the tail and claws exposed. Broad plates follow both frog sizes and leave their eyes clear. The crest and stepped geometry remain distinct without hue. Native white flash briefly reduces central contrast. The tapered rays remain visible beyond it. At 200 ms the separate metal pieces have moved and rotated, leaving the shell and crest absent. At 350 ms only the bare actor remains.
- [Pause, retirement, reuse and next admission](lifecycle.png) combines muted game-camera frames. The same Bullfrog skin material remained shared with the unarmoured Elite. The live crest disappeared at the crossing. Neither healing nor a new rental replayed the break. The lethal sample shows fragments during ordinary death with no live binding.
- [Crowd, 1080 left English](crowd-1080-left-en.jpg) and [1600 right Pseudo](crowd-1600-right-pseudo.jpg) show the control layout. [Crossing, 1080 right Pseudo](crossing-1080-right-pseudo.jpg) and [1600 left English](crossing-1600-left-en.jpg) show the real transition. ReadFloor exercised both landscape orientations at both widths × 720, left/right 60/8 and 8/60 px, bottom 2.5% and top 1%, English and Pseudo throughout. The objective stayed within one line. No modifier raycast hits. Player, bars, two Hunt pins, Elite diamonds, directional warnings, ground danger and controls remain identifiable. Close physical overlap can still hide part of a body or bar. The bounded markers avoid adding a new input surface.

## Verification procedure

The CLI showed no ready Editor and there was no live Unity process. The pinned installation passed `dotnet run --file Tools/UnityChecks.cs -- --check`. Used separate, unlocked, graphics-enabled local batches with `-batchmode -forgetProjectPath -projectPath <root> -force-d3d11 -screen-width 1280 -screen-height 720 -runTests -testPlatform <mode> -testFilter <regex> -testResults <xml> -logFile <log>`. SOULVAIL_CAPTURE was outside Assets. Compared submission times against fresh XML UTC start times and checked the selected NUnit case names. The filters target the changed shared resolver and native callers, production content import, assignment and replay, physical rental boundaries, paused clocks, visual layering and performance. No full suite or large balance sweep.

```text
EditMode final
ArenaBalanceTests\.(EffectUnits|InvalidMembers|InvalidWeights|EditedEffects|ApprovedValues|StableOrdering|SnapshotsAndFresh)|ArenaAuthoringTests\.(ProductionDefaults|SelectionEligibility|EffectsSafety|InvalidAfter|MissingBlock|CampaignRound)|ArenaComposerTests\.(ArmoredProduction|AssignmentsFollow)|ArenaMixTests\.(OrdinalChance|DirectSubsets|WeightedTicket|SwitchesCannot|IdOrder|QuotasInclude)|ArenaSnapshotTests\.(CaptureOwns|OnlyTheAssigned|RejectsMalformed)|ArenaDiskTests\.(OriginalWriter|SelectedOrdinals|DisabledSelections|BothOrders|DormantAssignment|LostPairWrite|AllSupportedRun)|ArenaFlowTests\.(Armor|Cue|Runtime|OnlyTheUndrawn|GrowthIsVisible|GrowthStarts|NativeHaste|WarmMovement|ObjectiveTransition|ExpiryCancels|UnmarkedFamily|WarmHunt|SurvivorSkin|PoisonPet|PresentationCannotChangeArena.*marksman|TeardownFromRecovery|FiniteSplit|CappedAxeKills)|ArenaSpawnsTests\.(WarningRelocation|SummonsAndExternal|Cancellation|PlateauElite|WarmWarnings)|ArenaRenderingTests\.|EnemyViewsTests\.|EnemySystemTests\.(CampaignDamage|Despawn_)|HealthTests\.(Damage_|ExternalInvulnerable_|Health_GrantedShieldIsInvulnerableSafe)|GuardFromSourceTests\.|GlassbackReflectTests\.(Shining_|PetBite|Arrow_|Axe_And|Reflect_NoAlloc)|KillshotTests\.(Fire_Pierces|Fire_BossPhase|Fire_OtherExternal|Execute_)|ProjectileSystemTests\.(Tick_LandsSeveral|Tick_Allocates)|PlayerProjectileTests\.(Shot_Lands|Shot_AKill|Shot_Tick)|PoisonTests\.(Pulse_Damage|Kill_ByPoison)|AxeSystemTests\.(OutPass_Hits|Turn_Clears|Back_Damage)|AxeMasterDefenceTests\.(Whirl_Uses|Hurl_Honours|Hound_Follows|OrdinaryPassKill|OverlappingHurl)|ShamanBehaviourTests\.(Pulse_Heals|Haste_Strongest)|PriestMendTests\.(Mend_Heals|Mend_BrokenBy)|ArenaScoreTests\.(FriendlyAssists|ExampleCRest|OppositeFirst)|BossAddsDieTests\.(SameFrameRetirement|OldOwner)

PlayMode final selection
ArenaOpeningTests\.(ArmoredRentals|ModifierCrowd|MixedPool|ObjectiveEdges)|ArenaCombatTests\.(ArenaRentalClock|UnloadRequestedInsideRecovery|LethalHostileHit)

PlayMode additional held-frame review
ArenaOpeningTests.ArmoredRentals
```

| Run | Submitted → XML start UTC | Total / passed / failed / inconclusive | Skipped |
|---|---|---|---:|
| PlayMode ModifierCrowd rig probe | 21:37:04 → 21:37:24 | 1 / 1 / 0 / 0 | 0 |
| EditMode isolated Armor, Cue, Runtime | 21:41:07 → 21:41:34 | 26 / 26 / 0 / 0 | 0 |
| PlayMode ArmoredRentals and ModifierCrowd | 21:42:24 → 21:42:42 | 2 / 1 / 1 / 0 | 0 |
| PlayMode corrected ArmoredRentals | 21:53:14 → 21:53:35 | 1 / 1 / 0 / 0 | 0 |
| EditMode isolated Armor expanded | 21:54:10 → 21:54:30 | 15 / 15 / 0 / 0 | 0 |
| EditMode activation | 21:57:58 → 21:58:56 | 245 / 245 / 0 / 0 | 0 |
| EditMode final | 22:00:08 → 22:01:13 | 253 / 253 / 0 / 0 | 0 |
| PlayMode activation | 22:01:55 → 22:02:13 | 7 / 4 / 3 / 0 | 0 |
| PlayMode corrected selection | 22:03:32 → 22:03:49 | 7 / 7 / 0 / 0 | 0 |
| PlayMode extra held frames | 22:07:34 → 22:07:50 | 1 / 1 / 0 / 0 | 0 |

The final EditMode selection includes 16 dedicated Armor cases in ArenaFlowTests and one ArmoredProduction case in ArenaComposerTests, plus configuration, save, rendering and shared combat controls. The PlayMode selection uses ArenaCombatTests.ArenaRentalClockFollowsMenuSkillsTreeAndSuspension, LethalHostileHitFreezesAndLeavesBothSlotsAlone and UnloadRequestedInsideRecovery, plus ArenaOpeningTests.ArmoredRentals, MixedPool, ModifierCrowd and ObjectiveEdges. The extra review adds a visible paused actor beside the menu and separate broken replacement and unprotected hit frames. Counts for repeats are separate.

- Initial compile attempts stopped before XML on CS0843 (C# 10 struct property initialization) and CS1612 (assigning into a copied gate in a test). Explicit defaults and whole-gate assignment resolved both.
- The first ArmoredRentals run attempted the UI Pause action in the same frame as a held capture's release. Allowed one active frame and asserted its exact progress before opening the menu.
- The grouped PlayMode activation run failed ArenaOpeningTests.MixedPool, ArenaOpeningTests.ModifierCrowd and ArenaOpeningTests.ObjectiveEdges at setup. Boot reported an orphan Arena successor. Teardown could remove the sheltered primary during the new W27 write. ReviewCueFade now waits for production acknowledgement before leaving. Repeated the entire affected selection without weakening the recovery check.
- Final Unity compilation and import succeeded. No C# compiler warnings, errors or unexpected runtime exceptions in passing runs. Batch logs include Unity service entitlement diagnostics. SaveShelter guarded real slots. Campaign checkpoint bytes matched, original run.json remained absent, arena.json SHA-256 stayed `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` and profile.json stayed `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`. C# whitespace gate passed on 17 files. Diff and link checks passed.

## Resource limits and follow-up

AllocationAssert.None found zero managed allocations across 10,000 warmed protected hits with event consumption, the measured crossing, 10,000 unprotected hits, inspection, and 10,000 release, clear and bind cycles. The existing probes also covered 104 repair cycles, repeated warning materialization and cleanup, and warmed Hunt retirement. The PlayMode helper measured 128 world and HUD updates per sample with live rebind, accents, icon, sparks or moving fragments and marker changes. Whole-Editor GameObjects / meshes / materials / summed EnemyDied, EnemyDespawned and ArmorHit subscribers stayed equal before and after each measurement.

| Sample | Counts |
|---|---|
| Protected volley | 10163 / 882 / 155 / 478 |
| Live break | 10356 / 913 / 155 / 478 |
| Crowded channel stress | 10356 / 911 / 154 / 477 |

The table records the corrected seven-case PlayMode run. These are distinct scene samples with different live populations. No resource growth within a loop. Startup rig lookup, prewarming, screenshots, disk encoding and unrelated canvas rebuilds are outside these probes. The fixed batch reserves 18 × (80 range + 24 shell + 16 burst quads) plus 40 × 16 detached quads, 11,200 vertices at capacity. Only the occupied prefix is submitted. The 40 entries correspond to logical ordinals, with at most one sustain selection under the current rules. No change to 18 combined bodies and reservations, 32 projectiles, 64 registry slots, critical warnings or recipient capacity.

G3-24 retains prevalence, support overlap, time to first action, Axe Master losses and late sustain comparisons against [G3-11](../11/Verification.md). G3-68 retains peak draw and triangle counts with concurrent warnings, effects and fades, UI rebuilds, device frame time, memory, thermals and touch. The Low Packleader baseline was already close to budget. No new balance sweep, platform build or hardware certification. No outstanding selected Editor check. AR38–40, owner G3 review and AR41–42 remain open.

**Next eligible ID is G3-16.** Only Armored is enabled and verified.
