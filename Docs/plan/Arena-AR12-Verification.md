# AR12 · Four opening waves in the combat tick

25 December 2026 · main at `a07047ad` plus AR12 · Windows Unity 6000.3.23f1 · [implementation plan](Arena-Implementation.md)

**Scope.** The three heroes each cleared four continuous waves on the [AR09 greybox](Arena-AR09-Verification.md) using the production session. The fourth clear stops practice at the reserved boss boundary. Wave 5 is never reached or drawn. Public entry stays disabled. G1 is pending.

## Ownership and ordering

- The Editor-only `PendingRun.ArenaPractice` request is fresh and uses the existing validation, catalog, hero, scope, seed, input and writer routing. `RunTicker` consumes it once. Ordinary Arena start and stored Resume retain the [AR06](Arena-AR06-Verification.md) boundary. No new UI or attempt write. The Run scene uses Boot, the real mode and an unlocked disposable profile.
- [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) chooses [ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) in place of the stage composer, SpawnDirector and StageFlow. It composes before RunStarted, publishes one StageArrived at index 1 and announces the pet. The same ArenaPool, active floor and main camera were checked each frame. No portal, stage counter advance, discovery, checkpoint, unlock, Campaign achievements or payout. Stage-only debug boss injection is closed. RunState exposes logical wave, objective, read-only planned arrivals and totals, warning/release counts, ordinal lookup and the boss boundary.
- Held pause or application suspension gates practice. Level and command handling, SnapshotBuilder, a single session tick, motor application, the existing physics sync and physical hit reports retain their order. Only positive finite snapshot time advances the clock. Admission marks reached once and starts accounting for the whole plan. The shared tick runs targeting, attacks, abilities, effects, AI, pets and shots. Physical reports banked between frames join that tick's death drain.
- Resolve effective damage and eligible deaths before deciding player death. Death ends the session immediately, retaining those facts and earlier clears. It skips new clear credit, XP, kill healing, directors and motor. Alive ticks drain existing XP, sync the tree and apply existing kill effects. The one director slot either clears, starts warnings or advances arrivals. A clear consumes that slot. The next positive tick admits the next plan. There is no rest or boundary reset between these waves. The last clear stops before another motor pass.
- End withdraws reservations, disables further progression and lets the existing teardown clear combat. The ticker discards terminal intents and disables input. Repeated End is harmless. Scene disposal, Home, suspension and RunEnded have no settlement authority. Practice keeps [AR07–08](Arena-AR07-08-Verification.md) counters and arithmetic in memory, without creating a durable attempt or synthesizing a boss result.

## Objective and combat facts

[ArenaSpawns](../../Assets/_Project/Core/Director/ArenaSpawns.cs) retains the [AR10–11](Arena-AR10-11-Verification.md) composition, capped pressure, geometry checks, 1 s exact warnings and 0.35 s spacing. Second groups wait at least 3 s from the first signal, then need at most 45% of the first group remaining or the 8 s deadline. Capacity and safety still apply. The plan associates wave, group and ordinal with each slot. A live ID binds the slot on release. Outstanding work includes later groups, queued, reserved, warned and living bodies. A zero-live interval with six hostile claims kept wave 2 open for 11 s with two arrivals due. The last confirmed kill cleared it on the drain tick.

A missing live body is removed before it can act from stale coordinates. Losing a required body, clearing the registry or despawning it preserves its obligation. The slot warns again at full duration with its remaining HP and a new monotonically increasing ID. Pooled agents reset ownership. A resolved corpse stays available for the drain. The score bit set and current binding reject duplicate and stale kills. A controlled replacement of one entry by a Brood tested native delay, three required child ordinals, their parent ID and the final child clear, including a 1 s step across the burst deadline. The opening catalog never draws that split. Repeatable summons contribute no required kill, native XP or kill heal. Remaining summons leave without credit on clear.

[EnemySystem](../../Assets/_Project/Core/Ai/EnemySystem.cs) banks bounded facts with victim, parent, summon flag, ordinal, spec, position, boss flag and damage owner. The shared resolution path adds positive friendly HP loss once, capped by pre-hit HP, including pets, weapons, returning axes, executes and poison. Enemy fuses, cleanup and display callbacks cannot add damage. Friendly hits on summons still count as real damage. In a forced fixture one 36 HP summon and five Frogs gave 216 damage and five kills. Pet damage of 6 plus two poison ticks of 2 gave 10, then execute reached 36. A lost Frog wounded for 9, repaired twice and hit repeatedly still gave 36 and one kill.

A controlled hostile projectile killed the hero with four Frogs dead (144 damage). Adding a friendly lethal shot in the same frame yielded five kills and 180 damage. Both retained reached 1, cleared 0, base due 0, unchanged level and XP, one end, no warning or movement intent and frozen totals. Repeated End and a rejected post-terminal tick gave no further credit.

## Editor combat

[ArenaCombatTests](../../Assets/_Project/Tests/PlayMode/ArenaCombatTests.cs) used seed 9 for each fresh run. The separate Campaign checkpoint used seed 12009. A virtual gamepad held movement across a menu pause, triggered the movement skill, then followed the hero's actual target. The test spent earned points and used manual skill commands. It did not force kills, award XP or change enemy stats. AI movement, attack telegraphs, damage, deaths and wave transitions came from the live simulation. The harness healed half max HP below 35% and logged actual HP restored. The opening six seconds used normal game time. Subsequent frames used Unity capture delta 0.05 s. All times below are simulated seconds.

F = Frog, S = Sand Scorpion, P = Pitcher. The dot separates groups. The sectors are planned approaches before safety relocation. Counts and damage are cumulative. Times show admission → clear, followed by peak sampled live bodies in parentheses.

| Wave and plan | Cost / budget, cap | Arrivals = deaths, damage | Ranger | Beastmaster | Dervish |
|---|---|---|---|---|---|
| 1 Normal, East FFFFF | 20/20, 6 | 5, 180 | 0.017 → 15.205 (5) | 0.017 → 11.051 (5) | 0.017 → 10.503 (4) |
| 2 Horde, South FFFF · South F + East P | 27/27, 6 | 11, 388 | 15.255 → 33.254 (4) | 11.101 → 29.951 (4) | 10.553 → 25.053 (4) |
| 3 Ambush, West SSSS · South SSSS | 32/35, 7 | 19, 676 | 33.304 → 52.854 (7) | 30.001 → 50.551 (5) | 25.103 → 42.702 (4) |
| 4 Normal, North FSFSP · East SFSP | 42/44, 8 | 28, 984 | 52.904 → 74.855 (7) | 50.601 → 77.151 (7) | 42.752 → 63.802 (6) |

Each run reported one arrival, four starts, four clears, one end, reached 4, cleared 4 and 20 base Shards due in memory. No payment occurred. The 25 melee bodies at 36 HP and three Pitchers at 28 HP explain 984. Damage events were counted independently in the harness and matched the score. Warnings started 28, 28 and 30 times respectively. Dervish had two extra tells with the same 28 releases.

| Hero | Normal-speed sample | Full run | Incoming HP loss / fixture healing / final HP |
|---|---|---|---|
| Ranger | 6.005 s, 4 live, 4 attacks, 49 damage, 0 taken | 55 attacks, 82 player projectiles, 9 manual Volley casts, 34 hostile telegraphs | 164 / 100.8 / 43 |
| Beastmaster | 6.001 s, 4 live, 2 attacks, 43 damage, 0 taken | 39 attacks, 71 outgoing and 51 returning axe hits, 37 Hound bites, 1 manual Pounce, 36 hostile telegraphs | 88 / 59 / 89 |
| Dervish | 6.003 s, 3 live, 7 attacks, 72 damage, 8 taken | 69 attack starts including crescents, 41 Flow gains, 8 manual Crosswinds, 21 hostile telegraphs | 84 / 59 / 93 |

Menu pause held the clock, totals, pending tell count and motor position across two frames. Held input moved again within the two-frame resume check (positive delta ≤0.101 s). A separate suspension callback test froze time and score. With a live Frog present the test placed the owned Hound on warning 2. At 1.108 s the replacement moved from (16, 0, 9) to (9, 0, −16) with no release at the blocked marker. The fixture repositioned the player 7.5 m back, then walked through the replacement with the gamepad. That tell moved again and safe arrivals continued. Unload released the floor and warnings. A new Ranger launch began empty and Pause → Quit returned to Menu without a write.

A separate Ranger at 1 HP (fixture damage) held right against the wall until an enemy hit killed her at 7.633 s, with five arrivals, zero kills and zero damage dealt. The final state stayed frozen for 12 more frames and a second End request.

### Camera evidence

Inspected 1067 × 600 main-camera renders from the final run. Screen-space overlay UI is outside these captures. The edge of the follow view can crop enemies and offscreen warnings. The transition frame still shows the outgoing Frog. The trace and floor identity assertions establish the next wave.

| Hero | First fight | Mixed fourth wave |
|---|---|---|
| Ranger | [Target ring and nearby warning](Arena-AR12/ranger-fight.png) | [Frogs, Scorpions and Pitcher](Arena-AR12/ranger-mixed.png) |
| Beastmaster | [Hound closing on a Frog](Arena-AR12/beastmaster-fight.png) | [Hound and mixed flank](Arena-AR12/beastmaster-mixed.png) |
| Dervish | [Close approach and crescent](Arena-AR12/dervish-fight.png) | [Crescent and hostile projectile](Arena-AR12/dervish-mixed.png) |

[Wave 1 → 2](Arena-AR12/ranger-transition.png) · [Replacement warning after Hound interference](Arena-AR12/hound-warning.png) · [South edge crossing](Arena-AR12/edge-camp.png) · [Terminal hit at the wall](Arena-AR12/death.png)

## Replay and allocation

[ArenaFlowTests](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.cs) used 50 ms scripted snapshots and forced damage on living bodies. Two identical passes compared releases, remaining work, warnings, totals and all five states every tick. A third held approaches blocked for 80 frames and moved the hero onto a warning. Every pass compared arrival arrays, materialization order and Spawn, Offers, Affixes, Drops and Misc at each opening and at the final boundary. The extra Spawn probe below ran only after the comparison.

| Seed | First and repeat time | Blocked time | Next Spawn integer in [0, 1000000) |
|---|---|---|---|
| 0 | 18.550 | 22.900 | 212231 |
| 9 | 18.200 | 22.550 | 432362 |
| −505 | 18.200 | 22.550 | 2627 |

All nine passes gave 28 kills and 984 damage. Placement used no random draws. Live Unity runs can differ with frame timing and movement.

The registry prewarms up to 18 chaser/spitter bodies for practice. Opening caps are 6–8. The 40-slot arrival and HP buffers, the score bit set and registry-sized death buffer are reused. Level modifiers reserve space before simulation. `AllocationAssert.None` passed per hero across 600 callbacks after warm-up, spanning warnings, spawning, forced damage, XP, subsequent draws, clears and termination. The remaining callbacks after termination return immediately. The first draw occurs during setup. These probes exclude Unity rendering, captures and test instrumentation.

## Verification and investigation

The project was unlocked with no connected Editor. Used the pinned Unity Editor in graphics-enabled batch mode, one process at a time. Focused runs used `Tools/UnityChecks.cs`. The unfiltered EditMode run used the same Editor with `-runTests -testPlatform EditMode`. XML start times were checked against submission, then cases and counts against the selection. Times are UTC on 25 December unless marked 24 Dec. Job IDs below are local log prefixes.

Shared changes reach RunSession ordering, AI, pooled bodies, damage, death, XP, healing, stage guards and profile hints. That justified a full EditMode comparison after the focused checks. PlayMode concentrated on the real floor, hero bodies, routing, Continue, boot, warnings, motor and physics order, view pooling and teardown. No campaign tuning, boss content, UI layouts or scenes changed.

| Job | Submitted → XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| Full EditMode ar12edit1 | 00:44:30 → 00:45:11 | 9353 | 9244 | 17 | 1 | 91 |
| Selected PlayMode 6d8467d0 | 00:46:46 → 00:47:00 | 80 | 80 | 0 | 0 | 0 |

EditMode passed all 18 ArenaFlow cases in that run, plus ArenaComposer 11, ArenaSpawns 37, ArenaScore 38, ArenaSettlement 54, ArenaSnapshot 11, ArenaDisk 62, ArenaReload 2, ArenaLaunch 29, ArenaEntry 10, ArenaPool 22 and ArenaView 64. Stage compatibility included EnemySystem 32, WaveComposer 27, SpawnDirector 39, StageFlow 77, RunSession 42, RunSessionResume 58, RunSessionFinish 6, ResumeFlow 50, TestStart 10, TestStartPanel 10, CampaignBossXp 10, CampaignProgression 8, ShardPayout 18, PlaceWriter 9, SaveWriter 19, ShardWriter 16 and FirstActiveHint 26. Campaign and Descent retain the stage branch, original random and spawn paths, checkpoint and payout rules. Existing recovery, ownership and settlement tests ran with the suite.

PlayMode passed ArenaCombat 5, ArenaRouting 2, ArenaWarning 3, BeastmasterEntry 5, BootSmoke 15, FrameOrder 21, GreyboxTraversal 3, PoolingLifecycle 6, RunBody 3 and SaveShelter 17. This selection did not repeat full campaign playthroughs.

**Baseline comparison.** Compared the full XML to local `Logs/AR01/edit/run.xml` by fully qualified case, result, label and failure message. Every non-passing row matched [AR01, including the complete list of names](Arena-AR01-Verification.md#7-failed-test-classification). Of the passing rows, 20 older names disappeared across SaveMigration, LocalJsonSaveStore, ResumeFlow and ArenaView and 401 names appeared. No new failure. The inherited failures are one LowerControlsArt HUD count, twelve HeroGrid layout/interaction expectations, two Palette reader/serialization expectations and the two batch-sensitive EnemyHealthBar size cases. PlayerAnimatorView's Editor clock case remained inconclusive. The 91 ignored cases require missing sibling UI art inputs. No unrelated fixes, test exclusions or changes to the baseline.

### Iterations

Diagnostic reruns below overlap the final selection. Counts are total / passed / failed. Each completed diagnostic had zero inconclusive and zero skipped.

| Job | Submitted → XML start | Counts | Finding and action |
|---|---|---|---|
| Edit 28089405 · 24 Dec | 23:47:03 → 23:47:40 | 178 / 178 / 0 | Existing composition, arrivals, score, resume and session checks. |
| Play f419ca6a · 24 Dec | 23:49:22 → 23:49:40 | 3 / 0 / 3 | All three FourWaves cases encountered the stage existence guard. Kept it on stage modes only. |
| Play 1df12016 · 24 Dec | 23:50:15 → 23:50:30 | 3 / 2 / 1 | FourWaves(dervish) cleared the waves but its attack assertion missed CrescentStarted. Instrumented that event. Added genuine manual slot use for Volley and Pounce through earned prerequisites. |
| Edit 34d2fca2 · 24 Dec | Before NUnit | — | CS0200 on an inaccessible fuse setter. Set the controlled fuse via test reflection. Checked for a closed Editor and an unowned empty stale lock before retrying. |
| Edit 95b9f6e3 · 24 Dec | 23:53:04 → 23:53:28 | 90 / 89 / 1 | WarmCombatIncludingAllFourDrawsAndTerminal caught level modifier list growth. Reserved capacity for the hero and lead pet. |
| Edit 072bfccd · 24 Dec | 23:54:18 → 23:54:45 | 110 / 110 / 0 | All three allocation probes and related stat, scoring and arrival cases passed. |
| Play 5935ed8c · 24 Dec | 23:56:45 → 23:57:05 | 5 / 2 / 3 | Ranger stayed near a lower-priority enemy while aiming at a distant shooter, stalling at 25/28. Corrected scripted movement and manual tap cadence. Beastmaster and Dervish finished but FirstActiveHint changed a profile flag. Guarded the hint in Arena. |
| Play c93c · 25 Dec | 00:41:16 → 00:41:33 | 5 / 5 / 0 | All three FourWaves cases, warning interference/relaunch and lethal hit passed with unchanged fixture saves. |
| Edit 446877d0 | 00:55:15 → 00:55:36 | 21 / 18 / 3 | Added WarmAutomaticCombatAtCloseRange after the full suite. All three detected allocations when measuring from the first close encounter. |
| Edit 59c3aae2 | 00:56:12 → 00:56:32 | 21 / 20 / 1 | After 80 frames the Dervish still reported allocation. |
| Edit ca2339ab | 00:56:59 → 00:57:20 | 21 / 18 / 3 | A fixed-pose script following the oldest target failed to reach wave 2 in all three cases. Supply enemies within range and sustain player HP explicitly. |
| Edit f325b7fe | 00:57:36 → 00:57:56 | 21 / 20 / 1 | Measuring from wave 2 still caught a Dervish allocation. |
| Edit 4d6b65e4 | 00:58:27 → 00:58:48 | 21 / 21 / 0 | After warming through the first two waves, all heroes delivered further damage with zero recorded allocations for 120 ticks. |
| Edit 169fc342 | 00:59:04 → 00:59:24 | 21 / 21 / 0 | Also measured the first 160 ticks on a fresh session per hero in the warmed runtime. All three dealt damage with zero recorded allocations. |

The focused follow-up adds three distinct cases to the full EditMode selection. Across the two final EditMode jobs that gives 9,356 distinct cases, 9,247 passed, 17 inherited failures, one inconclusive and 91 skipped. The close-range test supplies synthetic enemy positions and player healing. Attacks and damage resolve normally. The fresh-session check separates runtime warm-up from repeatable session growth. It does not identify the exact cold allocation sites or guarantee zero allocation on first use.

## Save integrity and limits

The initial live inventory held only a single 870-byte `profile.json`. An independent copy outside the checkout and live save directory was verified before testing. SaveShelter protected profile, run and Arena plus .tmp, .bak and .backup variants during PlayMode. The shelter held the same profile hash and eleven absence markers. The combat fixtures compared disposable profile and Campaign bytes after clears, death and Home, checked the Campaign checkpoint through scene removal and verified no new Arena slot on completion or death. The final live inventory matched all twelve original states. No PlayModeShelter folder, temporary save or test checkpoint remained. Live and independent backup SHA-256 both matched the original.

```text
E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9
```

This evidence covers assisted Editor gameplay. Human control quality, balance, phone readability, device frame time and long-run memory remain unverified. A permanently unsafe floor intentionally waits for safe space. The whitespace gate passed on all 20 C# files. Local links and the staged diff were checked. No changes to camera, arena geometry, packages, project settings, content, hero baseline or save schemas. Rest, continuity, recovery, accelerated XP, actual bosses, wave six, live checkpoint Resume, full settlement and Finish remain deferred to their planned tasks. AR13 is next and has not started.
