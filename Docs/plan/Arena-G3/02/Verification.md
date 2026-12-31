# G3-02 · What ended the wave?

**31 December 2026 · main `35896935` · Unity 6000.3.23f1 on Windows.** The [reported incident](../../Arena-G3-Decisions.md#6-enemies-disappearing-at-wave-end) has no known objective or seed. We reproduced living enemies disappearing on legitimate completion. No selected case cleared with a required kill or time still owed. The original incident remains unclassified. Only EditMode tests and documentation changed. Draws, combat, balance, shared content, Campaign, saves and presentation are unchanged.

## From death to retirement

1. [ArenaFlow.Admit and Resolve](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) track the [objective](../../Arena-Implementation.md#drawing-a-wave) chosen at admission. A death must match the current rental ID, ordinal and boss role, come from a friendly or pet source and pass [ArenaScore.Kill](../../../../Assets/_Project/Core/Run/ArenaScore.cs) once for this wave. Enemy damage, stale IDs, summons, despawns and duplicate reports cannot pay for an objective.
2. [ArenaSpawns](../../../../Assets/_Project/Core/Director/ArenaSpawns.cs) schedules groups and warnings. An empty floor can still owe later groups, withheld placements or a replacement for a missing body. Repair keeps the ordinal and rewarns. A Brood death reserves its children's ordinals before the burst. In full clears the parent subtracts one and adds the finite children immediately.
3. [RunSession](../../../../Assets/_Project/Core/Run/RunSession.cs) drains deaths before checking player death. A lethal exchange retains real kills and earned boss credit, skips that step's XP, sustain, clear and recovery, and ends the run. The living path grants XP and sustain, then calls `BeginRecovery`. Success closes the queue before another release. `RetireArenaWorld` clears bodies, attacks and targets. [EnemySystem](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) publishes despawns and [EnemyViews](../../../../Assets/_Project/Game/Views/EnemyViews.cs) immediately returns rentals to the pool. Cleanup grants no kills or rewards.
4. `ArenaFlow.Direct` can wait for a pending pet landing. Live `ArenaScore.Complete` checks the required kill bits, marked ordinals, duration or appointments before credit, boss healing, `ArenaWaveCleared` and the next plan. Death and confirmed Finish in combat also retire the world. The retirement event alone does not establish success.

## All nine objectives

The [new cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Objectives.cs) use Ranger, actual W11 plans, 50 ms steps, automatic fire disabled, controlled healing and friendly piercing damage. They leave only the final ordinal alive, omit its physical ID and block repair with 12 external claims. In every row there were zero live enemies, zero warnings, one outstanding kill and zero retirements. Releasing capacity produced one warning and a new rental. A hit on the old ID had no effect. `ResolveArenaPause` counted the replacement's death without advancing the wave. The next living tick retired the world once and entered rest with exactly the listed kills.

| W11 objective | Seed | Primaries + finite children | Required ordinals | Last rental IDs | Kills |
|---|---:|---:|---|---|---:|
| Normal | 1 | 10 + 6 | 1–16 | 72 → 73 | 16 |
| Horde | 3 | 14 + 0 | 1–14 | 89 → 90 | 14 |
| Elite | 24 | 7 + 3 | 1–10 | 71 → 72 | 10 |
| Ambush | 31 | 11 + 3 | 1–14 | 87 → 88 | 14 |
| Hazard | 4 | 8 + 3 | 1–11 | 69 → 70 | 11 |

- **Pending groups and splits.** Seed 9 W2 held two arrivals for 220 steps with no living enemy or warning. Seed 536 W6 owed six children from two dead Broods while placement was blocked. It cleared when the sixth child died at ordinal 13. Horde's current filler cost limit excludes Brood. The common finite split path also ran with a synthetic W1 parent and both short and oversized steps. Hazard's pending strike cancelled on the final kill.
- **Hunt.** Seed 27 W8 still owed mark 1 after an identical escort died and after repeated repairs. Seed 5 W11 required marks 1 and 2 in either order or together. W12 seeds 7 and 11 covered repaired marks 1/2 and marks 1/6 with an unmarked family and summon. A real escort kill counts but pays no mark XP. Unreleased escorts, unmarked children and repeat summons cannot delay completion.
- **Survival.** Blocked W7/9/11/16/21 with seeds 6/3/0/3/13 cleared only at or beyond 25/25/30/30/35 combat seconds. Seed 9 W9 kept the same pulses for zero, two and all scheduled kills. Seed 24 W9 cancelled a pending warning and split on expiry. Player death took precedence on the expiry step.
- **Boss.** W15/20/25/30 with seeds 1/1/0/0 required ordinal 1. Killing support could not finish the wave. Living escorts and outstanding warnings retired on boss death.
- **Double Boss.** Seeds 0 and 4 W20 exercised both appointment orders, loss and repair. An owner's summons can leave with that owner while its partner keeps fighting. A first kill left one appointment due and 261 base Shards. Replaying and reversing the first kill could not stack credit. Both appointments in one pass yielded 310 and one six-second rest when alive, or 301 with W19 still the last clear on simultaneous player death. Lethal exchanges also prevented success in W1, solo W5, Hunt and Survival.

## PlayMode comparison with AR23

Since AR23, the [ticker](../../../../Assets/_Project/Game/Composition/RunTicker.cs) has gained a death drain on menu entry for physics hits reported after the tick. It also holds the frame when the menu closes. Recovery can now wait for a pet. We reran [ObjectiveEdges](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Objectives.cs) for the runtime ordering and checked the pounce separately in EditMode. The assisted Ranger Marksman run used seed 24, Boot, disposable attempts and the existing [driver](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Mix.cs).

- **W8 Hunt.** The third arrival, a marked Jackal, appeared at 1.75 s. Four living enemies and zero warnings were sampled before the final step. At 4.000 s the only kill completed Hunt. The three escorts disappeared, all views cleared and kills advanced from 43 to 44. XP rose by 1,231 and base due from 62 to 68. These match the [AR23 edges rows](../../Arena-AR23/gameplay.csv). Delivered threat was 29 in both runs, out of 68 planned now and 66 then. Pre-clear samples can include the final victim.
- **W9 Survival.** Fourteen kills including the three children paid 736 XP and expiry paid 737 at 25.000 s. A separate one-kill branch paid 68 + 1,405. In the [late-warning control](../../Arena-AR23-Verification.md#objective-observations), the interrupted sample had 0.200 s left, ten alive and one warning. After reopening and repeating the setup, a direct 250 ms final snapshot followed by ticker submission left releases at four, no enemies or warnings, 1,473 XP and a W10 Boss preview. The overshoot was deliberately injected.
- **Exits.** Death and paused Finish kept the previous clear and 62/68 due on W8/W9 respectively. The harness also checked Campaign continuity. These controlled observations establish the cleanup mechanism. They cannot identify the owner's wave or rule out an unseen combination.

## Verification

The project was unlocked. The pinned Editor ran locally with `-batchmode -runTests` and the exact `-testFilter` values below. Both successful runs exited 0. Fresh NUnit XML matched all selected methods. Times are UTC on 31 December 2026. Counts are total / passed / failed / inconclusive. No tests were skipped and all required checks ran.

| Mode | Submitted → XML start → end | Result | Scope |
|---|---|---|---|
| PlayMode | 10:30:46 → 10:31:21 → 10:33:53 | 1 / 1 / 0 / 0 | Seed 24 on `35896935` before the new EditMode cases. Runtime, PlayMode harness and settings identical throughout. |
| EditMode | 10:35:02 → 10:35:45 → 10:35:49 | 78 / 78 / 0 / 0 | Same revision plus G3-02 tests. 64 flow, 3 spawn queue and 11 score cases for the boundaries above. |

```text
^Soulvail\.Tests\.PlayMode\.ArenaOpeningTests\.ObjectiveEdges$
```

```text
^Soulvail\.Tests\.(?:Game\.Arena\.(?:ArenaFlowTests\.(?:FullClearWaitsForRepairedLastOrdinal|EmptyGapAndOverdueClaimsDoNotClear|FinalBroodPairCannotLoseChildrenOrOutliveDefeat|FiniteSplitWaitsForBurstAndAllThreeChildren|CancelUnpaidStrikeOnLastKill|LossRewarnsAndPreservesDamageWithoutReusingAnId|EnemyDamageAndUnappointedBodiesCannotFarmXpOrHealing|RepeatableSummonsNeverBlockOrPay|DeathWinsEvenWithFinalFriendlyProjectile|LastKillDuringPounceCanResumeWithNoSwapOrExtraKill|RestHasOneDeadlineAndOneDraw|NoKillsOrReleasesRequired|SurvivalDeathPrecedesExpiry|PulseScheduleDoesNotFollowKills|ExpiryCancelsAReservationAndBrood|HuntPaysOnlyNamedOrdinals|HuntDeathWinsEvenWithAllMarksAndHealing|WarmHuntRepairAndSimultaneousClearDoNotAllocate|HuntIdenticalEscortAndRepeatedLoss|UnmarkedFamilyAndSummonCannotHoldHunt|EscortClaimsWaitThroughRecoveryAndBeatsThenRetire|LethalExchangeKeepsOnlyEarnedCredits|PairedJournal|PairedTerminal|WarningCannotBeStolenByAThresholdOrLostRental)|ArenaSpawnsTests\.(?:GroupWaitsForMinimumThenSurvivorsOrSchedule|SummonsAndExternalClaimsCanWithdrawExistingReservations))|Core\.Run\.ArenaScoreTests\.(?:ExampleBPartialPair|OppositeFirstKillAcrossReplayCannotStack|AlternatingOrdinalsRequireBothInOnePass|FriendlyAssistsAndOneKillOnly))(?:\(|$)
```

Other controls used seed 9 for early waves and W5, 4 for Beastmaster pounce, 12 for group timing, fixed Spawn 0 with enemy seed 909 for withdrawn reservations and 17 for synthetic score plans.

The first EditMode compile at 10:34:12 stopped before NUnit with CS1061 on the new test's inaccessible `EnemyAgent.ArenaOrdinal`. Using public `RunState.ArenaEnemyId` resolved it. No accounting defect reproduced, so no production fix was needed. Final Editor logs had no compiler errors, compiler warnings or test exceptions. Unity logged licensing and D3D12 diagnostic messages at startup. The whitespace gate checked the one changed C# file. Diff and local links reviewed.

[SaveShelter](../../../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) restored the original slots. SHA-256 matched before and after each invocation for `arena.json` (`631adc0e…c4008708`) and `profile.json` (`8a50e5a2…df63a6a6`). `run.json` and backup files were absent both before and after each run. No selected check remains open. [G3-03](../../Arena-G3-Improvements.md#phase-a) is next and requires separate instruction.
