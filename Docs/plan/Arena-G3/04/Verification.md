# G3-04 · Objective success and survivor fade

**31 December 2026 · main `6c316d49` plus G3-04 · Unity 6000.3.23f1 on Windows.** The [G3-02 trace](../02/Verification.md) distinguishes retirement from a clear. [G3-03](../03/Verification.md) supplies the entry and marker controls. This change keeps the same draws, balance, timings, rewards, content and save formats.

## Event order

- [RunSession](../../../../Assets/_Project/Core/Run/RunSession.cs) reaches recovery only on the living path after the death drain. For every still-living registry entry it publishes a synchronous sample request before the existing retirement. Corpses retain the normal EnemyDied feedback and release order. Death and confirmed Finish can publish ArenaWorldRetired without a sample or clear.
- [EnemyViews](../../../../Assets/_Project/Game/Views/EnemyViews.cs) resolves each ID during that callback. [ArenaAlpha](../../../../Assets/_Project/Game/Views/ArenaAlpha.cs) bakes the posed skin, transform and tint into one of 18 reusable render slots. These slots have no EnemyView, collider, agent, warning or identity. The simulation clock includes pending pet travel and rest and stops during pause and save holds. Run end clears the outputs and scope disposal releases the meshes and material copies.
- [ArenaFlow](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) waits for any pending attack landing and applies the existing score and boss recovery. ArenaWaveCleared now carries the objective before the next draw mutates the plan. [StageReadout](../../../../Assets/_Project/Game/Presentation/StageReadout.cs) remembers a matching clear and uses its following rest countdown for the 1.2 s label. A restored rest has no preceding clear. Preview, countdown, level feedback and the 1.5 s opening emphasis have separate lifetimes.

## Transition controls

[ObjectiveTransition](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Objectives.cs) used real W11 openings, a Ranger with automatic fire disabled, assisted healing and a final 125 ms step. Hunt killed both marks on that step. Survival held further placements after one release. Each lethal branch fired a lethal hostile projectile. All four advanced simulation, elapsed and combat by the same 0.125 s and retired the world once with zero bodies or warnings. The two living branches sampled one survivor each and previewed W12. Both lethal branches sampled zero, stayed at ten clears and emitted no clear. No branch granted boss healing.

| Seed and edge | Elapsed / combat / simulation (s) | Kills | Step XP | Base Shards | HP | Rest (s) |
|---|---|---:|---:|---:|---:|---:|
| 5 Hunt clear | 119.650 / 87.650 / 119.653 | 70 | 1,237 | 118 | 165.6 | 2.5 |
| 5 Hunt death | 119.650 / 87.650 / 119.653 | 70 | 0 | 110 | 0 | 0 |
| 0 Survival clear | 152.150 / 120.150 / 152.153 | 69 | 1,237 | 118 | 165.6 | 2.5 |
| 0 Survival death | 152.150 / 120.150 / 152.153 | 69 | 0 | 110 | 0 | 0 |

## Verification

The local project was unlocked. The pinned Editor ran with graphics, `-batchmode -runTests`, separate log and XML paths and the following exact `-testFilter` values. Times are UTC. Counts are total / passed / failed / inconclusive.

The final EditMode selection covers the two transition clocks, surviving escorts, simultaneous deaths, finite children, last mark, expiry, pet landing, boss recovery, retirement and rest. It also checks the two tables, nine opening objectives, Campaign readout, HUD layout, arrows and rental pools.

```text
^Soulvail\.Tests\.Game\.(?:Arena\.ArenaFlowTests\.(?:SurvivorSkinIsTheBodyAcrossTheRoster|LivingRecoveryAfterGrowthAndSustain|ObjectiveTransition|ObjectiveChipOnAdmissionAndReplay|HuntPaysOnlyNamedOrdinals|HuntDeathWinsEvenWithAllMarksAndHealing|WarmHuntRepairAndSimultaneousClearDoNotAllocate|ExpiryCancelsAReservationAndBrood|SurvivalDeathPrecedesExpiry|NoKillsOrReleasesRequired|RestHasOneDeadlineAndOneDraw|LastKillDuringPounceCanResumeWithNoSwapOrExtraKill|TeardownFromRecoveryOrRestCannotReenter|DeathWinsEvenWithFinalFriendlyProjectile|EscortClaimsWaitThroughRecoveryAndBeatsThenRetire|PairedTerminal|LethalExchangeKeepsOnlyEarnedCredits)(?:\(|$)|Presentation\.(?:StageReadoutTests|HudLayoutTests|ThreatArrowsTests)\.|Views\.EnemyViewsTests\.|LocalisationSweepTests\.)
```

The first two EditMode runs used this narrower filter before the review added a check against every authored body and five boss heal controls.

```text
^Soulvail\.Tests\.Game\.(?:Arena\.ArenaFlowTests\.(?:ObjectiveTransition|ObjectiveChipOnAdmissionAndReplay|HuntPaysOnlyNamedOrdinals|HuntDeathWinsEvenWithAllMarksAndHealing|WarmHuntRepairAndSimultaneousClearDoNotAllocate|ExpiryCancelsAReservationAndBrood|SurvivalDeathPrecedesExpiry|NoKillsOrReleasesRequired|RestHasOneDeadlineAndOneDraw|LastKillDuringPounceCanResumeWithNoSwapOrExtraKill|TeardownFromRecoveryOrRestCannotReenter|DeathWinsEvenWithFinalFriendlyProjectile|EscortClaimsWaitThroughRecoveryAndBeatsThenRetire|PairedTerminal|LethalExchangeKeepsOnlyEarnedCredits)(?:\(|$)|Presentation\.(?:StageReadoutTests|HudLayoutTests|ThreatArrowsTests)\.|Views\.EnemyViewsTests\.|LocalisationSweepTests\.)
```

PlayMode exercises Boot, the real ticker, saved openings, terminal writes, scene disposal, pooled bodies, the HUD and both landscape layouts through [ObjectiveEdges and ObjectivePresentation](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Objectives.cs).

```text
^Soulvail\.Tests\.PlayMode\.ArenaOpeningTests\.(?:ObjectiveEdges|ObjectivePresentation)$
```

| Mode | Submit → XML start → end | Counts | Result |
|---|---|---|---|
| EditMode | 11:43:13 → 11:43:45 → 11:43:47 | 151 / 149 / 2 / 0 | ObjectiveTransition(Survival,False) and ObjectiveTransition(Survival,True) lost the test survivor to automatic fire. Disabled it for the comparison. |
| EditMode | 11:44:13 → 11:44:38 → 11:44:41 | 151 / 151 / 0 / 0 | Corrected control. |
| PlayMode | 11:46:32 → 11:46:48 → 11:48:37 | 2 / 0 / 2 / 0 | ObjectiveEdges required a banner object on a restored rest where none had been created. Check for visible messages instead. ObjectivePresentation found a zero-opacity boss add still enabled at 0.350 s and a destroyed renderer during teardown, which timed out. Use the double elapsed clock for poses, the relative rest clock for text and guard destroyed outputs at unload. |
| PlayMode | 11:49:33 | No XML | CS0246 in the revised null check. Imported the controls namespace for SafeAreaFitter. |
| PlayMode | 11:51:37 → 11:52:21 → 11:54:38 | 2 / 1 / 1 / 0 | ObjectiveEdges reached simultaneous death and expiry but its direct final tick bypassed RunTicker input shutdown. ArenaJourney.Settle detected enabled input. Switched this branch to the real final ticker frame. ObjectivePresentation passed with a controlled owner-bound Frog. |
| EditMode | 11:55:11 → 11:55:39 → 11:55:42 | **157 / 157 / 0 / 0** | 57 ArenaFlow, 14 localization, 31 layout, 16 readout, 28 threat arrow and 11 EnemyViews cases. |
| PlayMode | 11:55:53 → 11:56:10 → 12:00:01 | **2 / 2 / 0 / 0** | Both methods, fresh openings and replays, with native boss summons and a healing deficit. |

The initial PlayMode run wrote disposable seed 24 openings with `SOULVAIL_AR17_PASS=write`. The two intervening attempts used `read` against those same test files. The final run used the default single-pass record and replay. Fresh XML started after each submission that reached NUnit. Both final runs exited 0 with all intended methods present and no skips. Final Editor logs had no compiler warnings, compiler errors, test exceptions or missing glyph reports. Unity logged licensing token, client validation, entitlement and D3D12 info queue diagnostics at startup. The ten changed C# paths passed `dotnet format whitespace --folder --verify-no-changes --include`. Diff review, local links and `git diff --check` passed. No required checks remain.

The final [body check](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Presentation.cs) compared all 18 current roster and child IDs against the renderer used by EnemyHitFeedback. Each has a single-submesh body with a base tint. This explicitly checks the assumption behind sampling the first skin and excluding extra attack overlays. Future multi-part bodies would need a new capture rule. Supporting EditMode seeds were 9 for early waves and W5 recovery, 4 for Beastmaster pounce, 6/3/0/3/13 for W7/9/11/16/21 timers, 24 for W9 Brood cancellation, 7 for W12 Hunt repair and 1/1/0/0 for W15/20/25/30 escorts. The W11 entry controls used 1/3/2/31/4/5/0 for Normal/Horde/Elite/Ambush/Hazard/Hunt/Survival, with 0 for W15 Boss and W20 Double Boss.

## Muted landscape review

[ReadFloor](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Strike.cs) rendered the world and selected HUD with the listener muted. It checked the English and Pseudo readout in both orientations at 1080 × 720 and 1600 × 720. The cutout moved between 60 px left and right with 8 px opposite, 1% top and 2.5% bottom. These are Editor captures with test safe areas and local HUD rebinding. They do not measure device performance or switch the entire application locale.

The 50 ms ticker control reproduced [G3-02](../02/Verification.md) on seed 24. W8 ended at 4.000 combat seconds with four live before the final hit, one kill and 1,231 XP. W9 ended at 25.000 s with fourteen kills, 736 kill XP and 737 expiry XP. A separate one-kill replay paid 68 + 1,405 XP. There was no change to the 62 → 68 → 74 base Shard progression.

| Assisted Ranger sample | Transition and review | Selected captures |
|---|---|---|
| Seed 24 W8 Hunt | Brought the four real rentals into the crop before killing marked Jackal ID 3. Frog, Scorpion and Mossguard faded. The Frog view was immediately reused under a new ID and returned while its old pose stayed fixed. Kills 43 → 44, XP +1,231, 68 due, HP 129.14. One HUNT COMPLETE appeared over the W9 Survival preview. | [Start](Hunt-1080-left-en.jpg) · [150 ms](Hunt-fade-1600-right-pseudo.jpg) · [1.2 s](Hunt-rest-1080-right-en.jpg) |
| Seed 24 W9 Survival | Left one reservation with 0.200 s remaining and submitted a 0.250 s final snapshot. Four arrivals stayed four. All ten living poses faded, including extra test summons used to block later pulses. Kills stayed 44, XP +1,473, 74 due, HP 140.24. One SURVIVAL COMPLETE appeared above the W10 Boss preview. | [Start](Survival-1080-right-pseudo.jpg) · [150 ms](Survival-fade-1600-left-en.jpg) · [1.2 s](Survival-rest-1080-left-en.jpg) |
| Seed 29 W5 Boss | Dealt 340 to Duneclaw and waited out the phase beat. After a controlled 40 HP deficit, the lethal hit killed only the boss. All three native Scorplings faded, with no success message. Kills 28 → 29, XP +418, 50 due, 18.36 healing (15% of 122.4), HP 100.76 and W6 Horde next. | [Start](Boss-1080-right-en.jpg) · [150 ms](Boss-fade-1080-left-pseudo.jpg) · [1.2 s](Boss-rest-1600-left-en.jpg) |

The review supplied a 50 ms final snapshot for Hunt and Boss and the deliberate overshoot for Survival, then invoked the ticker's submission half. All three sampled the living body before release. At return, the registry, view map, hostile warnings, telegraph count and projectiles were empty, both target IDs were −1 and the sampled collider no longer resolved. Killed Jackal and boss entered their existing dissolve before cleanup. Neither received a survivor pose. All sampled poses had geometry and no collider or EnemyView.

| Simulation seconds from retirement | Sampled pose alpha | Active poses (Hunt / Survival / Boss) | Matching success labels | Regular / boss rest left |
|---:|---:|---:|---:|---:|
| 0.00 | 1.0000 | 3 / 10 / 3 | 1 | 2.50 / 6.00 |
| 0.15 | 0.5714 | 3 / 10 / 3 | 1 | 2.35 / 5.85 |
| 0.30 | 0.1429 | 3 / 10 / 3 | 1 | 2.20 / 5.70 |
| 0.35 | off | 0 / 0 / 0 | 1 | 2.15 / 5.65 |
| 1.15 | off | 0 / 0 / 0 | 1 | 1.35 / 4.85 |
| 1.20 | off | 0 / 0 / 0 | 0 | 1.30 / 4.80 |

These are sampled material property values and renderer counts. The real ticker advanced rest in 50 ms steps. Two extra paused frames at 150 ms preserved alpha and elapsed time. Combat time, kills and Shards did not advance during the samples. No boss sample showed a success label. Both localized labels fit on one line inside the safe area, rejected input and left health, preview, movement and skill controls clear. Red perimeter cues and arrows during rest correspond to the next sector preview. The level notice can overlap a departing pose in the crowded Survival setup. The success label remains separate.

Player death on the W8 mark and the W9 final 50 ms expiry step, plus paused Finish on each wave, retired once with no clear, sample or banner. Death and Finish retained 62 / 68 due respectively by wave. Home disposed the HUD. Interrupted attempts, including the pending split and late warning, had no stale feedback on reopen. Rest revision 17 restored the W9 preview and admitted the same plan without repeating W8 success. The Campaign checkpoint and return passed.

Seed 29 also retained W5 boss bars, W8 timed emphasis and the W12 two-mark replay. The pulse ranged from 1.561 to 1.903 with 153.6 canvas units of separation. Focus, edge return, pause, rewarning and repair from ID 2 to 5 passed. The final run produced 72 muted transition frames across three scenarios, three time samples, two widths, both cutout sides and two locales. Nine selected originals are linked above.

## Save integrity and scope

[SaveShelter](../../../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) isolated the disposable attempts. The original slot hashes matched before the first invocation and after verification. Both times `run.json` and backup files were absent.

| Slot | SHA-256 |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

Phase A is complete. G3-05 requires separate instruction. AR38–40 and owner approval remain open. No Phase B work or AR41–42 started.
