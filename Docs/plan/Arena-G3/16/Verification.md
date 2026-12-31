# G3-16 · Haste verification

1 January 2027 · Unity 6000.3.23f1, graphics-enabled Windows Editor, main at `58823da2` plus G3-16. [Timed chase and attack](motion.png) · [Hop, death and reuse](rentals.png) · [Wind and protected hit](spark-1080-left-en.jpg) · [Wind and break](break-1600-right-pseudo.jpg)

## Runtime and eligibility

[ArenaEnemyRuntime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) owns the accepted life by wave and ordinal. ArenaSpawns copies the exact ArenaWavePlan modifier before warnings. EnemySystem installs regular growth once and binds before EnemySpawned. Bind passes the frozen ArenaPlan.Haste.Move into the existing direct slot. Repeated reads and view binds never insert a Stat modifier. The public direct setter refuses to replace this contribution while bound. Release removes only that contribution. Ordinary, native and Campaign rentals never acquire it through speed, rig or status. No change to content stats, clocks, damage, HP, behaviour selection, collision, animator rates, navigation, warning schedule or saves.

The existing CrowdControl calculation is `min(cap, waveFactor × (1 + direct + commander + native))`. The current cap is 1.30. It replaces its own PercentMult only on a changed result. Independent slow then multiplies by one minus the strongest active slow. Other owners survive. Stronger native haste replaces the current timed value, weaker is ignored, equal strength can extend its duration. Expiry removes only the timed contribution. A dead caster does not revoke a delivered pulse. Commander remains an unused input. The regular plateau is +15% at W51. Elite HP remains ×1.20 with a 2.40 combined ceiling.

[Defaults](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) and [serialized settings](../../../../Assets/_Project/Data/Modes/Arena.asset) enable Armored and Haste only. The existing Inspector reads those vetted gates, exposes movement in percent and imports 15 as .15. Edited 13% reimport and unsupported gate rejection were checked. Shielded, Regeneration, Berserker, Commander, Enraged and Explosive remain off. Approved movement is distinct from trial W11, weight 3, 100% weight on each of four targets, one Haste per wave, separate Haste pressure group. Chance/whole-plan maximum stays 0/0 through W10, 10%/1, 15%/2, 20%/2 and 25%/3 from W11, 16, 21 and 26 respectively.

[Composer controls](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) compared production, Haste alone and neither gate for seeds 1, 7, 18, 38, 306, 2, 3, 4, 34 and 52 through W26. The original Armored-only comparison retained all 233 draws, including W51. Same objective, cost, cap, growth, ordered arrivals including appointments and five post-draw cursors. No recipe redraw. Only unpromoted Required bodies entered the pool. No Bullfrog Haste, marked targets, boss encounters or support, native summons, split families, guards, reflectors, healers or specialist attacks. Empty eligibility kept the original body. ArenaMixTests exercised filtered weights, sparse slot boundaries, simultaneous pressure and sustain exclusions.

| Production seed | Wave | Objective | Haste ordinal and type | Direct effects |
|---:|---:|---|---|---:|
| 38 | 11 | Elite | 9 Pitcher, regular escort | 1 |
| 3 | 11 | Horde | 8 Frog | 1 |
| 1 | 13 | Hazard | 5 Pitcher | 1 |
| 7 | 21 | Ambush | 4 Jackal | 2 |
| 18 | 26 | Hunt | 17 Scorpion | 2 |
| 1 | 26 | Hunt | 15 Frog | 2 |

All these Haste payloads were .15. Each two-effect plan had Armored on a different ordinal. Old accepted assignments remain exact even when a fresh weighted choice differs.

## Measured movement

[Core](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Haste.cs) fed the selected Pitcher's movement intent back as the next snapshot position. [PlayMode](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Haste.cs) used actual CharacterController displacement from separate restores of [W11 seed 34](W11.json) and [W26 seed 52](W26.json). These are isolated Ranger Normal openings generated with Reach, WithSelection and the existing ArenaDiskTests encoder. Both put a legal .15 payload on Pitcher 5. The ordinary copy clears only the modifier list. The measurements used equal starting distance 20 m, fixed target, open lane, no auto-fire and eight 50 ms steps after acquisition. Ignore vertical grounding. The target stays outside the 14 m firing band. Core tolerance 0.00002 m, motor tolerance 0.002 m. Clock readings 0.40002 and 0.39990 s reflect float subtraction on long-running clocks.

| Pitcher, base 2.8 m/s | Expected / observed factor | Speed m/s | Expected m | Core m | Motor m |
|---|---|---:|---:|---:|---:|
| W11 ordinary | 1.03 / 1.03 | 2.884 | 1.15360 | 1.153595 | 1.153600 |
| W11 Haste | 1.1845 / 1.1845 | 3.3166 | 1.32664 | 1.326645 | 1.326640 |
| W26 ordinary | 1.10 / 1.10 | 3.080 | 1.23200 | 1.231995 | 1.232000 |
| W26 Haste | 1.265 / 1.265 | 3.542 | 1.41680 | 1.416794 | 1.416800 |
| W26 Haste + native 25% | 1.30 / 1.30 | 3.640 | 1.45600 | Stat checked | 1.456000 |
| Same with 20% slow | 1.04 / 1.04 | 2.912 | 1.16480 | Stat checked | 1.164800 |
| Stunned across native expiry | 0 / 0 travel | 0 | 0 | Stop checked | 0 |
| Resumed with slow | 1.012 / 1.012 | 2.8336 | 1.13344 | Stat checked | 1.133440 |

Both motor ratios are 1.15000. W11 with direct and 20% slow gives .9476. W26 with slow after native expiry gives 1.012 direct or .88 ordinary, returning to 1.265 or 1.10 on slow expiry. W11 ordinary plus 25% native reaches 1.2875 and slows to 1.03. Removing slow at saturation restores 1.30. Stun suppresses travel even though the underlying speed Stat still reads 2.8336 m/s at the last sample. The zero-wave-bonus Frog fixture used fractional base 1.25, preexisting slow and factors 1.2999, 1.3000 and 1.3001 before clamping. The real W51 row saturates direct Haste alone. Overlapping slows, refresh and expiry, combined stun, root, zero delta, a 2.5 s step and independent Stat ownership passed. W10 is a boss slot with no direct rolls.

## Attack comparison

Matched W11 fixed target positions, 50 ms steps from admission. The first AI step acquires the target. Times below are seconds. Each pair is ordinary / direct Haste. The tests compared every state, elapsed state timer, health, contact damage, player HP and RNG through the second tell.

| Type and range | First tell | Tell length | Strike or release | Recover begins | Recover ends | Next tell | Damage |
|---|---|---|---|---|---|---|---|
| Frog 1 m | .10 / .10 | .40 / .40 | .50 / .50 | .55 / .55 | 1.15 / 1.15 | 1.20 / 1.20 | 8.8 / 8.8 |
| Scorpion 1 m | .10 / .10 | .60 / .60 | .70 / .70 | .75 / .75 | 1.55 / 1.55 | 1.60 / 1.60 | 8.8 / 8.8 |
| Pitcher 11 m | .10 / .10 | .70 / .70 | .80 / .80 | .85 / .85 | 3.20 / 3.20 | 3.25 / 3.25 | 13.2 / 13.2 |
| Jackal 10 m | .10 / .10 | .70 / .70 | .80 / .80 | .85 / .85 | 3.20 / 3.20 | 3.25 / 3.25 | 13.2 / 13.2 |

Pitcher and Jackal fired once each at 7 m/s, with respective flight times 1.571429 and 1.428571 s in both runs. Their authored 2.3 s recovery crossed on the same 47th float step. On the separate moving approach Pitcher reached Aim at 2.20 vs 1.95 s in W11 and 2.05 vs 1.80 s in W26. The 250 ms difference comes from reaching range sooner. Regular release warnings remained 1 s within a step. Reoccupation still restarts the full warning.

Frog uses 0.5 s hop / 0.8 s rest gait, with only the moving portion scaled. Scorpion spreads toward its ring then chases and plants for a locked strip. Pitcher approaches or backs away at full gait. Jackal retreats at .7 gait while facing its target, then aims on its existing deadline. Path selection, line of sight, lead, turn and attack playback are unchanged. The forced 1 m slide took three 50 ms steps without wind. Bullfrog attack leap, Panther and Viper dash and recovery controls retained their authored travel. None of those specialist attacks can receive Haste.

## Visual review and pooling

[ArenaCues](../../../../Assets/_Project/Game/Views/ArenaCues.cs) selects G3-14's high-contrast angular Bolt in its existing 34 × 36 reference slot for the live assignment, even during control, attacks and cap saturation. ModifierMarkers still projects and reserves space for the player, bars, Elite and Hunt indicators. There are no new input targets. [EnemyView](../../../../Assets/_Project/Game/Views/EnemyView.cs) records the horizontal direction actually completed by CharacterController.Move for direct Haste rentals. All four supported rigs use ordinary locomotion intents, including backward travel. The sample requires positive alignment with the request. The visual-only thresholds reject jitter below .025 m/s and overshoot above requested speed plus .05 m/s. A changed endpoint, a stationary turn, a blocked step, knockback, landing, unbind or new rental cannot create a trail. Zero delta retains the last valid sample. The camera and model facing never supply travel.

[ArenaCueBatch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) writes three tapered, dark-edged bone streaks into its preallocated vertex prefix, with phase from Arena elapsed seconds. Low Scorpion, broad Frog and narrower ranged rigs use distinct height and span with root scale. The effect occupies 12 quads inside the existing mutually exclusive 24-quad shell allowance. It adds no pass, material, trail history or per-rental subscription. The original ArenaAlpha unmasked material, depth test and order −10 keep hostile cues above decoration. The same geometry runs on Low, Mid and High. No change to 18 combined claims, 32 projectiles, 64 registry slots, 18 cue slots, critical indicators or 40 detached break entries.

The muted Ranger Game camera used real views, simulation, clocks, pooling, animator and motor. Physical staging moved peers out of comparison lanes. The first Jackal center streak appeared detached. Moved its head in, softened the tips and repeated the captures. Moved Hunt pins outside the Frog comparison and separated a second Scorpion's attack. Native white hit flash can briefly wash out the shell center. Overlapping bodies can still obscure each other. Shortening in the camera axis is visible but the two outside streaks and permanent bolt remain distinct.

- [Timed motor steps](motion.png) use original pixel crops. Read each actor's sequence left to right. The Scorpion spreads, slows, stops, resumes, plants for the red strip, strikes and recovers. Moving it outside reach during recovery sets up the return chase. The Pitcher faces the target while retreating left, toward and away from camera. Separate controlled positions reverse the actual motor direction. There is no connecting segment or knockback wake.
- [Gait and lifecycle](rentals.png) shows an ordinary peer above the Frog, the movement and rest portions of the hop, real death, a repaired Jackal and ordinary reuse during detached fade. Green native arrows appear independently. The control pairs use the native status API for short repeatable windows. The separate MixedShamanChase uses the real caster. Cast to pulse was .60 s. After removal, the 3.5 s status expired on the 3.55 s sample, within one 50 ms tick. W26 Mossguard moved .704, .832, .6656, .832, .5632 and .704 m over successive measured .4 s windows at ordinary, cap, slowed cap, restored cap, slow only and recovery.
- [Sparks at 1080 left English](spark-1080-left-en.jpg), [break at 1080 right Pseudo](break-1080-right-pseudo.jpg), [sparks at 1600 left English](spark-1600-left-en.jpg) and [break at 1600 right Pseudo](break-1600-right-pseudo.jpg) use the historical Hunt. Both widths × 720 exercised both inset directions, 60/8 and 8/60 px, 2.5% bottom and 1% top, English and Pseudo. The hostile ring is staged via the existing leap cue. Wind and armour reactions are live. The Ranger, objective, two Hunt pins, Elite diamonds, bars, ground warning and controls remain identifiable. The one-line and raycast checks passed. The separate ModifierCrowd stress case uses synthetic recipient, stack and range channels only. These layouts do not establish production prevalence.

- [Live Moss Shaman pulse](pulse.jpg) compares two moving Pitchers. Controlled placement and rooting kept both in the cast until release. Both show the native arrows. Only the left, W26 direct rental at 1.30, carries Bolt and wind. The unscaled comparison summon on the right is moving at 1.25. Despawning the caster left the delivered status active.
- [Pause during movement and stun](holds.png) shows frozen world geometry. The menu hides the gameplay HUD including pins. The live cue remains bound and reappears with the HUD on resume. The first menu capture obscured the actor, so the repeat placed the pair of test subjects left of the panel.

## Ownership, replay and regressions

| Boundary | Evidence |
|---|---|
| Warning and replacement | No cue before release. Reservation relocation and cancellation keep ordinal and warning capacity. [W26 Hunt](../14/Hunt.json) retained .12 on Jackal 4, factor 1.232, and .21 / .50 on Bullfrog 8. Four damage cost the Jackal 4 and the Bullfrog 3.16. IDs 4 → 5 → 6 retained 45 HP, no kill or timed status, no initial wind. Each subsequent real step restarted wind. Old IDs failed. |
| Missing body versus interruption | RuntimeRepair used three full replacement warnings with 37.8 HP and 6 shield points, a clean native summon on the same agent, no new XP or kills, fresh opening HP and counters on restart. The W11 .12 factor remained 1.1536. ModifierCrowd interrupted and reopened the same disk opening. |
| Holds | Pause, Skills, tree, suspension, durable save hold and zero delta preserved the current sample, position and simulation clock. The resumed Jackal advanced one .05 s step. Stun remained stopped through the menu. No catch-up emission. |
| Damage | Armored reduced a qualifying 80 hit to 60 above half and broke once. Equality, overkill, healing, intact and broken repair, protected sparks, break fragments, execution and shared materials passed. Haste neither grants armour nor changes damage. The Jackal kept moving through the adjacent break. |
| Retirement | Genuine Frog death removed its pin. Hunt ended on two real marks, with immediate pool release and a separate .35 s skin-only survivor fade. Ordinary reuse during fade, empty recovery, W27 and successor acknowledgement passed. RuntimeRetirement covered Survival expiry, defeat, Finish, repeated End and a fresh run. Scene unload disposed the old pool. [Owner-scoped cleanup](../../Arena-AR27-Verification.md#lifetime-and-accounting) and reward attribution are unchanged. |
| Persistence | Arena v1/rules 1, earlier v2 growth consumers, unmodified openings, accepted multiple modifiers under disabled gates, W11 Armored-only successor control, rest facts, pair journal, settlement, receipts, Campaign v8 and profile v6 kept their existing readers. No migration, new DTO or mid-fight serialization. |
| Gate transition | Seed 1 Survival W12 was accepted with only Armored enabled. Restored under production, Scorpion 9 retained 1.03 movement and lost 15 HP to 20 damage. Its new W13 Hazard plan selected Pitcher 5 with 15% Haste. Admission used that same rest plan. Speed was 1.1845 and a hit of 4 cost 4 HP. |
| Determinism | CueOpening compared identical accepted seed 18 runs with sampling off/on through direct and native movement, slow, stun, damage, death and Hunt completion. Equal traces covered rental and ordinal, sensed positions, movement and facing, timers, warnings, projectiles, HP, incoming and outgoing damage, death owner, totals, XP, level, points and Spawn / Offers / Affixes / Drops / Misc. This comparison uses scripted snapshot positions. The separate motor measurements cover real physical displacement. Fixed Ranger Marksman inputs matched Low, Mid and High through W20 including all opening and rest boundaries. |
| Shared callers | Campaign depth, uncapped native haste, slow and damage ownership, Shaman and Priest, guard and reflected hits, player projectiles, poison, Killshot, axes, pets and authored timing controls passed. No edits to those mechanics, economy, Campaign or bosses. |

## Warmed work

AllocationAssert.None measured zero managed allocation in the selected warmed loops. They cover direct bind, native refresh and expiry, slows, root and stun, movement reads and intent, damage, repair, genuine death, pool release and repeated retirement. CueRepair measured 104 replacement iterations. WarmMovement ran 256 cycles. WarmCueViews measured 128 iterations of alternating forward, stationary and backward motor steps, icon, wind and world/HUD submission during armour feedback. Whole-Editor objects / meshes / materials / summed death, despawn and armour subscribers stayed equal within each loop. Separate scenes and prewarming differ. Startup, screenshot encoding, test setup, general canvas rebuilds and unrelated Editor work are outside the measurements.


| WarmCueViews context | Objects | Meshes | Materials | Subscribers |
|---|---:|---:|---:|---:|
| Armored protected | 10163 | 880 | 155 | 478 |
| Armored break | 10356 | 911 | 155 | 478 |
| Haste motor during break | 10356 | 911 | 154 | 477 |
| Modifier crowd | 10356 | 911 | 155 | 477 |
| Haste repeat including live pulse | 10356 | 911 | 156 | 477 |

## Verification record

No ready Editor or Unity MCP route was available. Used an unlocked project, checked the local UnityChecks route, then ran the installed Editor with graphics, D3D11, `-batchmode -forgetProjectPath -runTests`, separate `-testPlatform`, `-testFilter`, `-testResults` and `-logFile` for each run. SOULVAIL_CAPTURE pointed at a run-specific folder. The focused set exercises the shared movement and combat callers, admission, save readers, actual motor, presentation and cleanup. G3-14 and G3-15 provide earlier controls. Partial files belong to ArenaFlowTests and ArenaOpeningTests.

Checked fresh XML start times against submission, actual case names and counts. Times are UTC on 31 December 2026. Results are total / passed / failed / inconclusive. Zero skipped. After isolated verification, enabled the second gate in Core and Arena.asset. Final distinct coverage was **364 / 364 / 0 / 0 EditMode** across 31 fixtures and **9 / 9 / 0 / 0 PlayMode** across two fixtures. Successor adds one case. Motion repeats HasteRentals after expanding the visual checks. Production code did not change between these runs.

| Run | Mode | Submit → XML start | Results |
|---|---|---|---|
| prep | EditMode | 22:29:46 → 22:30:18 | 4 / 4 / 0 / 0 |
| logic | EditMode | 22:31:29 → 22:31:52 | 24 / 23 / 1 / 0 |
| pv | PlayMode | 22:33:34 → 22:33:56 | 1 / 1 / 0 / 0 |
| isolated | PlayMode | 22:58:25 → 22:58:49 | 1 / 1 / 0 / 0 |
| isolatedE | EditMode | 22:59:40 → 23:00:02 | 37 / 37 / 0 / 0 |
| activeE | EditMode | 23:01:07 → 23:02:24 | 363 / 363 / 0 / 0 |
| activeP | PlayMode | 23:03:16 → 23:03:44 | 9 / 9 / 0 / 0 |
| successor | EditMode | 23:08:37 → 23:09:05 | 11 / 11 / 0 / 0 |
| motion | PlayMode | 23:09:15 → 23:09:31 | 1 / 1 / 0 / 0 |

Prep used a temporary HasteCapture producer for the two retained fixture files. The only failed case was `Soulvail.Tests.Game.Arena.ArenaFlowTests.HasteApproachAndControl(11,1.03f,1.1845f,0.9476f)`. Its ordinary control incorrectly assumed saturation. Corrected the expected slowed value from 1.04 to 1.03 because 1.03 × 1.25 is below 1.30. The reruns passed without a balance change. Fixed end-of-file formatting on both new sources. The whitespace gate passed on all 17 C# files. Import, compilation and batch Console log review found no C# errors or warnings. Unity service diagnostics included an unavailable access token, entitlement query 404 and UnityConnect default configuration. All selected checks ran. Git diff whitespace checks passed.

<details>
<summary>Exact Unity test filters</summary>

```text
prep   ArenaFlowTests\.(HasteCapture|RuntimeRepair|CueOpening)
logic   ArenaFlowTests\.(Haste|Runtime|Cue|WarmMovement|NativeHaste)
pv   ArenaOpeningTests\.HasteRentals
isolated   ArenaOpeningTests\.HasteRentals
isolatedE   ArenaFlowTests\.(Haste|Runtime|Cue|WarmMovement|NativeHaste)|EnemyViewsTests\.
activeE   ArenaBalanceTests\.(EffectUnits|InvalidMembers|InvalidWeights|EditedEffects|ApprovedValues|StableOrdering|SnapshotsAndFresh)|ArenaAuthoringTests\.(ProductionDefaults|SelectionEligibility|EffectsSafety|InvalidAfter|MissingBlock|CampaignRound)|ArenaComposerTests\.(ArmoredProduction|HasteProduction|AssignmentsFollow)|ArenaMixTests\.(OrdinalChance|DirectSubsets|WeightedTicket|SwitchesCannot|IdOrder|QuotasInclude)|ArenaSnapshotTests\.(CaptureOwns|OnlyTheAssigned|RejectsMalformed)|ArenaDiskTests\.(OriginalWriter|SelectedOrdinals|DisabledSelections|BothOrders|DormantAssignment|LostPairWrite|AllSupportedRun)|ArenaFlowTests\.(Haste|Armor|Cue|Runtime|OnlyTheUndrawn|GrowthIsVisible|GrowthStarts|NativeHaste|WarmMovement|MovementInputs|ControlStops|OrdinaryMovement|SameFactsPreserve|ContactAndLeap|ObjectiveTransition|ExpiryCancels|UnmarkedFamily|WarmHunt|SurvivorSkin|PoisonPet|PresentationCannotChangeArena.*marksman|TeardownFromRecovery|FiniteSplit|CappedAxeKills)|ArenaSpawnsTests\.(PracticeAndRestored|WarningRelocation|WarningPause|ExactDeadline|RepeatedOccupation|SummonsAndExternal|Cancellation|PlateauElite|WarmWarnings)|ArenaRenderingTests\.|EnemyViewsTests\.|EnemyAnimatorViewTests\.(Walk_Speed|Run_Plays|Hop_Takeoff|Attack_|Forget_|Despawn_)|EnemySystemTests\.(CampaignDamage|Despawn_|Spawn_AppliesDepth|IngestAndTick|Perception_)|CrowdControlTests\.|Combat\.StatTests\.(PercentMult|Order_|RemoveAll_|ValueRead)|ChaserBehaviourTests\.(Chase_|Windup_|Recover_|Chaser_Walks)|SpitterBehaviourTests\.(Approach_|Aim_DoesNotMove|Release_Uses|Recover_Rooted|Tick_Walks)|JackalSlingerTests\.(Backoff_|Release_|Tick_)|ScorpionSkitterTests\.(Spread_|Recover_|Windup_|Strike_InStrip)|BullfrogLeapTests\.(Leap_|Crouch_|Air_)|LungerBehaviourTests\.Lunger_(After|OnCooldown|WindingUp)|ShamanBehaviourTests\.(Cast_|Pulse_|Haste_|Tick_)|PriestMendTests\.(Mend_Heals|Mend_BrokenBy)|ProjectileSystemTests\.(Tick_LandsSeveral|Tick_Allocates)|PlayerProjectileTests\.(Shot_Lands|Shot_AKill|Shot_Tick)|GuardFromSourceTests\.|GlassbackReflectTests\.(Shining_|PetBite|Arrow_|Axe_And|Reflect_NoAlloc)|KillshotTests\.(Fire_Pierces|Fire_BossPhase|Fire_OtherExternal|Execute_)|PoisonTests\.(Pulse_Damage|Kill_ByPoison)|AxeMasterDefenceTests\.(Whirl_Uses|Hurl_Honours|Hound_Follows|OrdinaryPassKill|OverlappingHurl)|ArenaScoreTests\.(FriendlyAssists|ExampleCRest|OppositeFirst)|BossAddsDieTests\.(SameFrameRetirement|OldOwner)
activeP   ArenaOpeningTests\.(HasteRentals|ArmoredRentals|ModifierCrowd|MixedPool|MixedShamanChase|ObjectiveEdges)|ArenaCombatTests\.(ArenaRentalClock|UnloadRequestedInsideRecovery|LethalHostileHit)
successor   ArenaFlowTests\.(Haste|ArmorProduction|OnlyTheUndrawn)|ArenaComposerTests\.HasteProduction
motion   ArenaOpeningTests\.HasteRentals
```

</details>

SaveShelter protected real slots. The test compared the Campaign checkpoint after each interrupted opening and waited for successor acknowledgement before teardown. Local slot SHA-256 values before and after the runs matched.

| Slot | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json | Absent both times |

## Remaining scope

G3-24 still needs the integrated prevalence, time to first attack, attrition and healer pressure comparisons, including [G3-11 Axe Master losses](../11/Verification.md). No integrated draw sweep here. G3-68 retains the Low Packleader budget concern, simultaneous wind, sparks, fragments, telegraphs and fades, draw and triangle peaks, Canvas costs, device frame pacing, memory, thermals and touch. Phone layouts were evaluated in the Editor. Native hit flashes and tight body overlaps remain the main visual limits. AR38–40 and owner G3 approval remain open. AR41–42 has not started. Only Armored and Haste are enabled. Next eligible card is G3-17.
