# G3-13 · Bind modifier state and genuine combat events

31 December 2026 · main `631978f6d8d828a50e73f2f2a0d3ef2abbeb100d` plus this change · Windows · Unity 6000.3.23f1 · [Phase C](../../Arena-G3-Improvements.md#phase-c)

## Ownership and admission

[ArenaEnemyRuntime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) belongs to one EnemySystem prepared by ArenaSpawns. Campaign never prepares it. There are 40 slots indexed by one-based ordinal, including finite children appended within ArenaPlan.MaxArrivals. The director independently limits live, warned and reserved bodies to 18 at peak. Native summons compete for room but have no ordinal. The installed registry and its death buffer have 64 places including corpses. Projectiles retain their 32 places. No changes to placement, budgets, intents, prices or attack timing.

1. ArenaWavePlan supplies each frozen assignment through ModifierAt. The slot carries the resolved body ID, role, parent, Elite flag and optional typed G3-12 payload. Warning reservation, withdrawal, cancellation and relocation create no life. Tests displaced an occupied warning before and after Resume, cancelled and restarted it, then checked the same assignment on release.
2. Actual release authorizes one matching rental. Repeated Begin with a live wave, bad ordinal, duplicate admission or an incompatible rental is rejected before renting. A repair keeps the first accepted payload. There is no draw, Inspector read, catalogue selection, reboxing or subscription on an agent. The existing split drain reserves finite ordinals. Both warned and native burst paths admit each child under its parent's ID.
3. Registry rental resets the body and installs authored stats. Existing scaling initializes HP, regular growth, Elite or paired terms and movement. Bind restores any parked HP and grants, installs the fresh rental ID and points the agent at its wave owner. EnemySpawned observers can already read the complete value. Only a current ID on that owner resolves. An ordinary appointment has a binding with no modifier. Unappointed bodies and native summons have no binding.
4. Production has eight closed gates and zero eligible draws. The accepted test-only payload survives a catalogue with all gates closed. Promoted Elites, marks, bosses, boss support, summons, split families and children gain no direct assignment. Being a possible future ally has no gameplay effect. The [G3-11 baseline](../11/Verification.md) and [G3-12 selection evidence](../12/Verification.md) still apply. No tuning or production asset changed.

Seed 38, Elite W26, 22 planned arrivals, restored under closed gates. The same setup drives the disk test and the live spawn observer. All other bodies stayed ordinary, including reuse of a previously modified agent.

| Group | Ordinal | Rental | Resolved test payload |
|---:|---:|---:|---|
| 1 | 2 | 2 | Haste move 0.12 |
| 2 | 11 | 11 | Armored reduction 0.21, break fraction 0.50 |
| 3 | 19 | 20 | Commander radius 5 m, damage 0.25, move 0.15 |

## One incoming route

An attempt is a call into [EnemySystem.ResolveDamage](../../../../Assets/_Project/Core/Ai/EnemySystem.cs). Missing or dead IDs return immediately. Ordinary hits still pass native source geometry, guard, damage-taken and ward scaling, invulnerability, mitigation and Health shield/HP resolution. Execute retains its own existing eligibility check and true kill. A bound target emits one synchronous accepted hit after resolution when unblocked and either granted points were consumed or DamageResult.Applied was positive. The value carries the binding, owner, simulation timestamp, requested amount, execute and piercing flags, maximum and before/after HP, granted absorption and the original result. Lethality is Result.Killed. Only that transition banks a death.

| Route | Observed boundary |
|---|---|
| Hero, zero damage, invulnerability | Zero and blocked attempts emit no accepted hit. Piercing also respects unrelated immunity. Existing blocked feedback and reflection remain available. |
| Granted shield | Seed 1 W11 ordinal 1 began at 46.8 HP. Hero 4 against grant 10 produced one accepted hit with 4 granted absorption, unchanged HP and ToShield 0. No extra public damage event. |
| Pet from its own position | 8 consumed the remaining 6 and removed 2 HP. Frontal bite and glob use the pet source. Hawk dive and piercing retain their guard rules. |
| Piercing, poison and projectile | Piercing removed 3, the friendly poison pulse 2 and the friendly projectile 4. The first three accepted hits occurred at the same simulation time. Each next pre-hit HP matched the previous post-hit value. |
| Lethal pet and overkill | 10,000 removed the remaining 35.8 once. Repeating against the corpse produced no hit or death. The six hits cost exactly 46.8 HP. |
| Execute | Eligible non-boss loses exactly its remaining HP. Clearing a remaining grant is zero absorption. Boss and native out-of-reach checks stay upstream. |
| Enemy self-damage | Excluded from friendly damage. A genuine Enemy death is observable and earns no credit. Loss, artificial despawn and cleanup emit no hit or death. |

Health still owns all prevention, shields and HP. Granted absorption is the positive before/after delta of GrantedShield on an ordinary hit, separate from DamageResult.ToShield. Player Aegis and grant ordering are unchanged. DrainFriendlyDamage receives only Friendly or Pet HP loss clamped to pre-hit HP. Effective hits on summons and unappointed bodies still count toward damage. Healing, prevention, shield consumption, overkill and cleanup contribute zero.

## Committed attacks and genuine deaths

The internal commit callback receives a value with the source binding, authored and already scaled damage, and a reflection flag. It defaults to scaled damage. Chaser contact and Scorpion lock at windup, leap at crouch including the native multiplier, Bulwark at bash windup and Lunger at lane windup including pet variants. Spitter locks once at volley release for all projectiles including staggered lobs. Glassback locks its separately scaled fixed bolt when reflection is queued. Later delivery uses the committed value. Campaign retains native contact sampling. No direct bonus, aura, death blast or timing change.

The contact probe replaced the callback after windup with a failing callback and verified the original strike. Seed 34 W11 restricted the isolated Haste pool to Pitcher. Rental 5 committed authored 12, scaled 13.2 and a test-only sentinel of +1 once. After the same agent became summon 6 the projectile delivered 14.2 without another lookup. Existing leap, guard, lane, reflect, pet, delayed shot and volley tests cover native values and ownership.

EnemySystem banks the original EnemyDeath in resolver order, including wave, ordinal, rental ID, binding, owner, position, spec, summon and boss facts. The death observer runs with the binding still readable, then the life releases with no parked HP. Reuse before drain cannot rewrite the fact. The drain keeps insertion order, including simultaneous kills. ArenaFlow.Resolve requires the current wave and bound appointment, matching rental and boss status, a non-summon Friendly or Pet source and ArenaScore.Kill acceptance. Only then do the existing child, XP share, BankArenaKill and objective paths run. A second pause drain pays nothing. Existing kill effects, paired credit and player-death precedence are separate from observation.

Seed 1 returned the pet victim before drain and killed a summon on the same pooled object. Two genuine deaths produced one credited kill. The W1 exclusion test dealt 9 Enemy damage, lost a living frog at 27 HP and killed the replacement by poison. It recorded 17 XP, 4 kill healing and 63 effective damage including 36 on the unappointed frog. The prior fixture expected a lethal self-hit to regenerate a required frog. That conflicts with final death. Lethal Enemy ownership is now exercised on a Hunt escort. No current required Arena body has the native bomber fuse or chain self-kill path. Injecting such a death on a mandatory target would leave its kill requirement unpaid. Revisit objective policy before admitting such content.

## Repair, time and retirement

[Registry.Return](../../../../Assets/_Project/Core/Ai/EnemyRegistry.cs) is the common edge for direct Clear, Despawn and a missing live sensor. It samples absolute HP including intervening healing and exchanges the existing eight-source GrantedShieldPool with an empty preallocated pool. This closes a gap where a hit-time cache could miss healing before direct return. While parked the logical life keeps its original assignment, elapsed eligible time and remaining entitlement. Repair requires that exact lost ID in the slot and positive parked HP. It follows normal safe placement and a full new warning. There is no fresh life on a true death.

Seed 1 Normal W11 ordinal 1, Haste 0.12 accepted but inert, native wave speed factor 1.03. Start 46.8, take 12, heal 3, grant 10 and absorb 4. Each intervening rental of the same object as a summon had no binding or grant.

| Loss | Rental | HP out → in | Same grant | Active seconds at rebind | Warning seconds |
|---|---|---|---:|---:|---:|
| Registry clear | 1 → 3 | 37.8 → 37.8 | 6 | 0.125 | 1 |
| Despawn | 3 → 5 | 37.8 → 37.8 | 6 | 0.250 | 1 |
| Missing sensor | 5 → 7 | 37.8 → 37.8 | 6 | 0.375 | 1 |

Three replacements, zero death callbacks, zero new kills and 12 credited damage. Stale despawn, execute and movement writes failed. Each next live step advanced exactly 0.125. An interrupted restart at the original opening restored the assignment, 46.8 HP, zero grant and zero elapsed life time. No partial fight is serialized.

[ArenaFlow.EnterFrame](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) advances occupied slots in ordinal order once per eligible positive combat delta after sensor losses, before attacks. A newly released body starts at zero. Waiting for placement, zero delta, repeated pause drains, recovery and rest add nothing. The session's existing guards freeze simulation. The W20 pair journal held a surviving boss unchanged through two attempted steps awaiting durable acknowledgement. PlayMode checked W1 on the live scene through pause menu, Skills, tree and application suspension. First resumed delta was 0.025 s with no catch-up. Unloading to Menu ended the session and detached the binding.

| Edge | Observed outcome |
|---|---|
| Full clear and split | Last required loss rewarned. All three finite children had distinct ordinary bindings, owner ID and one entitlement each. Completion waited for them. |
| Hunt | Seed 12 W11 ordinal 1 died to Enemy exactly once despite a repeat hit. No replacement in 2 s, no XP, healing, damage or kill credit. Marks 3 then 2 died in call order. Two credited kills, living escorts silently retired. Seed 7 W12 exercised repeated loss of a mark then simultaneous clear. |
| Survival | Seed 0 W11 expired with living actors and no death callbacks. Pending reservation and brood cancellation, death on the deadline and a final friendly shot retained the existing precedence. |
| Boss and pair | Exact warning and wounded replacement, summon ownership, cleanup and paired journal, race, recovery and terminal cases retained boss credit. |
| Recovery, rest and next admission | The living post-drain path calls BeginRecovery, cancels warnings and retires the world before recovery and preview. No orphan in W12 after W11 expiry. The opening hold froze time. |
| Defeat, Finish, generic End and unload | Terminal paths retire hostiles. Generic disposal clears the registry. Repeated End left zero bodies, no binding, no retained observer or extra kill. A subsequent fresh attempt had a different runtime and ordinary W1 at zero. |

[RunSession.RetireArenaWorld](../../../../Assets/_Project/Core/Run/RunSession.cs) reaches EnemySystem.RetireWave. Both retirement and Clear release rentals and clear wave slots, grants, callbacks, pending damage and death storage. Consumed Arena death entries are also cleared in the session buffer. Owner-scoped projectile retirement, persistent player effects, existing progression, recovery and settlement remain on their original paths.

## Replay, saves and Campaign

The five seed 1 cursors at admission, after three repairs and on interrupted restart matched exactly in Spawn, Offers, Affixes, Drops, Misc order.

```text
6544412051784703543 / 8532598413347077932 / 10614543288064180675 / 4471281059054808960 / 1053500317216825366
```

Seed 38's W26 three-group pass also matched the frozen post-draw state. The legacy W26 opening remained empty and byte-identical on read. Only the next undrawn W27 selected Haste at 1 and Armored at 5. Preview and admission shared the plan. Disk Resume under closed gates retained both rows and cursors, and the first body carried the preview payload. Composer, snapshot and store checks included support pads, bag/history, malformed rows, paired credit and independent save slots. Arena v1/rules 1 reader, v2/rules 2 including arena.regular-movement, Campaign v8 and profile v6 remain unchanged. No DTO, migration, new revision or mid-fight write.

The shared Campaign resolver retained granted absorption, overflow, unrelated immunity, true execute, guard direction, poison, pet ownership and projectile ordering. The explicit two-rental Campaign probe drained Friendly then Pet deaths, wave zero, two kills and twice the authored XP with an empty second drain.

Isolated disk directories and PlayMode SaveShelter protected local saves. SHA-256 before and after matched. run.json was absent both times.

```text
arena.json   631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708
profile.json 8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6
```

## Verification method and iterations

No running Editor, project row or lock at preflight. Unity MCP was unavailable in this session. Used the approved unlocked batch route and the project-pinned Editor. A temporary copy of Tools/UnityChecks.cs accepted method names in XML validation. The final rerun grouped escaped fully qualified names in one anchored alternation. Version, lock, compiler, XML timestamp, filter coverage and exit checks were retained. No tooling change in the repository. Results below use total/passed/failed/inconclusive, UTC on 31 December, zero skipped. IDs identify local Logs/UnityChecks folders.

EditMode selection follows the shared resolver and its callers, the partial ArenaFlowTests fixture, director, replay, ownership and allocation boundaries. ArenaScoreTests ran in full because every appointment passes through it. PlayMode was limited to real pause presenters, application suspension and scene teardown. No balance sweep, visual review or unrelated full suite.

| XML start | Count | Iteration and correction |
|---|---|---|
| 16:11:48 | 7/5/2/0 | EnemyDamageAndUnappointedBodiesCannotFarmXpOrHealing assumed resurrection. Split live loss from lethal Enemy coverage. WarmHuntRepairAndSimultaneousClearDoNotAllocate failed. |
| 19:01:27 | 25/24/1/0 | MixedCombatThroughPlateauWithoutGarbage reported allocations. |
| 19:04:28 | 35/33/2/0 | Same mixed failure. RuntimeHitsAndDeathKeepOneOrderedSourceAfterPoolReturn advanced a projectile into the future before an earlier hit. Corrected the test to step in simulation order. |
| 19:05:31 | 5/4/1/0 | Diagnostic run. WarmHuntRepairAndSimultaneousClearDoNotAllocate failed. Removed the diagnostic grouping. |
| 19:07:21 | 58/57/1/0 | RuntimeCommittedShotSurvivesChangeAndReuse found no Pitcher at ordinal 1. Restricted the isolated eligibility to Pitcher and located its actual first-group ordinal. |
| 19:08:45 | 1/1/0/0 | Initial PlayMode pass. |
| 19:14:36 | 261/261/0/0 | Combined EditMode before clearing retained buffer references on teardown, strengthening execute assertions and adding the contact probe. |

An earlier compile stopped with CS0518 on readonly record syntax. Switched to the repository's supported record struct form. The allocation investigation found occasional cold path failures under narrow filters. No attribution to a specific allocator. Repair keeps the original validated payload and compares stable IDs without whole-payload equality. The mixed scenario now exercises a separate full attempt before measuring the original 24,000 iterations on fresh run pools. The original Hunt assertion remains intact.

AllocationAssert.None observed zero managed allocations in warmed measured sections. Seed 1 covered 104 measured grant, absorb, loss, rewarn, rebind, reuse and tick cycles plus warm-up, followed by a measured execute and death drain. Seed 7 covered 104 Hunt repairs and a measured two-mark clear. Other probes covered warning materialization, movement expiry, poison, reflection, granted shields, mixed combat through 55 clears, bosses and terminal cleanup. No cold-start allocation claim.

## Final checks

| Mode | Submitted | Fresh XML start–end | Total/passed/failed/inconclusive | Batch ID |
|---|---|---|---|---|
| EditMode | 19:17:10 | 19:20:41–19:20:59 | 262/262/0/0 | `7cf2583bba8c41a5a703487f6155aa05` |
| PlayMode | 19:23:00 | 19:23:16–19:23:21 | 1/1/0/0 | `acf0226c07744b4fa9513d06861843e4` |

Both exited successfully, zero skipped, no missing selected cases and no remaining failures. Checked XML names including parameterized rows against the selection. The final EditMode run included every case in the 261-case run plus RuntimeWindupKeepsItsCommittedContactDamage. Import and compilation succeeded. Batch Console logs showed no C# diagnostics or gameplay errors. Unity licensing and connectivity diagnostics did not block either run. The whitespace gate passed on all 20 C# files. Diff, metadata, evidence links and whitespace checked.

PlayMode filter was `Soulvail.Tests.PlayMode.ArenaCombatTests.ArenaRentalClockFollowsMenuSkillsTreeAndSuspension`. For EditMode prepend `Soulvail.Tests.` to each fixture and append the indicated method with a dot. All parameters of each selected method ran.

| Fixture | Cases | Methods |
|---|---:|---|
| `Core.Ai.BloaterBehaviourTests` | 1 | `Fuse_KillsItselfAtTheEnd` |
| `Core.Ai.BossAddsDieTests` | 5 | `BossDeath_RetiresOwnedSummons`, `BossDeath_SummonsPayNothingAndPublishNoDeath`, `OldOwnerCannotReachNewRental`, `SameFrameRetirementPreservesTheOtherOwnerAndEarnedDeaths` |
| `Core.Ai.BulwarkBehaviourTests` | 4 | `Bulwark_Bash_HitsOnlyInFront` |
| `Core.Ai.ChaserBehaviourTests` | 2 | `Chaser_StrikesForScaledDamage`, `KilledMidWindup_NeverStrikes` |
| `Core.Ai.EnemyRegistryTests` | 2 | `ExhaustedIdsCannotRebindAnOldRental`, `Spawn_RecycledAgent_IsFullyReinitialised` |
| `Core.Ai.EnemySystemTests` | 6 | `CampaignDamageAndDeathKeepNativeOwnershipAndRewards`, `Clear_EmptiesWithoutEvents`, `Despawn_PublishesAfterRemoval`, `IngestAndTick_AllocateNothing`, `Spawn_AppliesDepth`, `Spawn_ScaledBeforeAnnounced` |
| `Core.Ai.GlassbackReflectTests` | 6 | `Arrow_ShiningShell_ReflectsThroughProjectileSystem`, `Bolt_Numbers`, `Reflect_NoAlloc` |
| `Core.Ai.GlassbackShineTests` | 1 | `Open_DoublesDamage_ThenRestores` |
| `Core.Ai.GuardFromSourceTests` | 8 | `Bite_AtRaisedBulwark_JudgedFromTheHound`, `Bite_AtWarlordInBeat_Blocked`, `Glob_AtRaisedBulwark_JudgedFromTheGlob`, `HawkDive_AtRaisedGuard_Lands`, `NoGuard_ApplyDamageFrom_SameAsApplyDamage` |
| `Core.Ai.LungerBehaviourTests` | 1 | `Lunger_StandingInTheLane_IsHitOnceAsTheDashLeaves` |
| `Core.Ai.PackHoundTests` | 1 | `PackHoundKill_PaysXp` |
| `Core.Ai.PetSpitTests` | 1 | `Spit_EveryInterval_HitsQuarry` |
| `Core.Ai.PoisonTests` | 3 | `Kill_ByPoison_PaysLikeAHit`, `Pulse_DamageIsStacksTimesDpsTimesHalfSecond`, `Tick_Poisoned_NoAllocation` |
| `Core.Ai.SpitterBehaviourTests` | 1 | `Release_UsesTheDamageStat` |
| `Core.Combat.ConeHitsToDamageTests` | 2 | `ApplyDamage_NothingLanded_PublishesNothing`, `Report_IgnoresUnknownAndDead` |
| `Core.Combat.HealthTests` | 6 | `Health_GrantedShieldAbsorbsFirst`, `Health_GrantedShieldAllocatesNothing`, `Health_GrantedShieldIsInvulnerableSafe`, `Health_ResetClearsThePool`, `Health_SpendsTheOldestGrantFirst`, `Health_SpillsIntoTheAegisThenHp` |
| `Core.Combat.KillshotTests` | 9 | `Execute_GuardStillPaysRewards_AndConsumesFalloff`, `Execute_NeverBoss`, `Execute_NonBossBelowThreshold`, `Fire_BossPhaseBeatStillBlocks`, `Fire_OtherExternalImmunityStillBlocks`, `Fire_PiercesFrontalGuard_WithoutLoweringIt`, `Session_WindUp_HoldsRollAndMovement_ThenDrainsDeaths` |
| `Core.Combat.ProjectileSystemTests` | 4 | `Session_TicksProjectilesAfterBehavioursBeforeDeathCheck`, `Tick_LandsOldestFirstAcrossRemovals`, `Tick_LandsSeveralInFireOrder`, `Tick_ShotOutlivesItsShooter` |
| `Core.Run.ArenaScoreTests` | 48 | Whole fixture |
| `Core.Save.ArenaSnapshotTests` | 11 | `CaptureOwnsRowsHistoryCyclesAndOnlyTheSelectedSettings`, `OnlyTheAssignedPayloadIsRetained`, `PairCreditCannotReplaceTheOpeningOrBeLostAtFinish`, `RejectsMalformedAssignmentsCyclesAndHistory` |
| `Game.Adapters.ArenaDiskTests` | 20 | `AllSupportedRunVersionsRemainIndependent`, `BothOrdersPreserveOtherSlotAndProfile`, `DisabledSelectionsCannotChangeAcceptedSettingsOrReplaceAnEqualRevision`, `OriginalWriterUpgradesOnlyInMemory`, `SelectedOrdinalsSurviveDiskWithAllDrawGatesClosed` |
| `Game.Arena.ArenaComposerTests` | 2 | `AssignmentsFollowAcceptedOrdinalsWithoutChangingTheDraw`, `ReusingScratchAfterCapturePreservesSupportPadsAndPostDrawCursors` |
| `Game.Arena.ArenaFlowTests` | 95 | `CappedAxeKillsStillHealAndStackOnlyOnAppointments`, `ContactAndLeapApplyWaveDamageOnce`, `ControlStopsAChaseAndNoSourceLeaksToTheNextRental`, `DeathWinsEvenWithFinalFriendlyProjectile`, `EnemyDamageAndUnappointedBodiesCannotFarmXpOrHealing`, `ExactBossWarningDisplacesBeforeReleaseAndRepairRetainsDamage`, `ExpiryCancelsAReservationAndBrood`, `FinalBroodPairCannotLoseChildrenOrOutliveDefeat`, `FiniteSplitWaitsForBurstAndAllThreeChildren`, `FullClearWaitsForRepairedLastOrdinal`, `GenericTeardownDoesNotConfirmOrHeal`, `GrowthStartsAtTheFirstUndrawnWave`, `HuntIdenticalEscortAndRepeatedLoss`, `HuntPaysOnlyNamedOrdinals`, `IndividualSharesFollowOrdinalsNotKillOrder`, `LossRewarnsAndPreservesDamageWithoutReusingAnId`, `LostPromotedBodyKeepsDamageOrdinalAndFullWarning`, `MixedCombatThroughPlateauWithoutGarbage`, `MovementInputsResolveFromBaseAndLeaveOtherOwnersAlone`, `NativeHasteAndOverlappingSlowsExpireOnTheirOwnTicks`, `ObjectiveTransition`, `OnlyTheUndrawnWaveGetsModifiersAndRestKeepsTheSameSelection`, `PairedJournal`, `PairedTerminal`, `PairRaceAndRecovery`, `PoisonPetAndSelfDamageHaveSingleOwnership`, `PromotedGuardAndSummonRetainTheirOwnRules`, `ReleasedShotKeepsDamageAfterShooterReuse`, `RepeatableSummonsNeverBlockOrPay`, `RetireHostilesAndStaleReportsButKeepTimedShieldAndHealing`, `RuntimeBindsThreeFrozenAssignmentsAcrossGroupsAndReusesOrdinaryBodies`, `RuntimeCommittedShotSurvivesChangeAndReuse`, `RuntimeEnemyDeathOnAnEscortNeverRepairsOrPays`, `RuntimeHitsAndDeathKeepOneOrderedSourceAfterPoolReturn`, `RuntimeRepairRetainsLiveFactsAndRestartDiscardsThem`, `RuntimeRetirementIsSilentAndIdempotent`, `RuntimeWarmRepairDamageAndDeathAllocateNothing`, `RuntimeWindupKeepsItsCommittedContactDamage`, `SameFrameKillsGrowTwiceAndKeepMissingHealth`, `SurvivalDeathPrecedesExpiry`, `TeardownFromRecoveryOrRestCannotReenter`, `UnmarkedFamilyAndSummonCannotHoldHunt`, `WarmBossGraphAndBothBeats`, `WarmCombatIncludingDrawsAndTerminal`, `WarmHuntRepairAndSimultaneousClearDoNotAllocate`, `WarmMovementRefreshExpiryAndReuseAllocateNothing`, `WarningCannotBeStolenByAThresholdOrLostRental` |
| `Game.Arena.ArenaMixTests` | 14 | `DirectSubsetsAndIndependentUnlocks`, `OrdinalChanceStraddlesEachBand`, `QuotasIncludeFutureGroupsAndPermitCommanderAllies`, `SwitchesCannotShiftAnotherOrdinalOrFillAnEmptySlot` |
| `Game.Arena.ArenaSpawnsTests` | 9 | `CancellationIsIdempotentAndDisposalClosesTheDriver`, `PlateauEliteSharesTheLastTwoPlacesWithSummonsAndClaims`, `PracticeAndRestoredRentalsUseTheSameRow`, `RepeatedOccupationAtReleaseRestartsEntireTellWithoutDrawing`, `SummonsAndExternalClaimsCanWithdrawExistingReservations`, `WarmWarningsMaterializationAndReuseAllocateNothing`, `WarningPauseAndSpacingBoundaries`, `WarningRelocationPreservesSelectedOrdinalBeforeAndAfterResume` |

## Boundary

G3-13 verifies runtime infrastructure only. All eight effects remain off and 0/8 verified. No UI, VFX, audio, production eligibility, individual effect logic or balance milestone. Timers, protection, healing budgets, aura membership, death effects and their own tests remain with later cards. G3-14 is the next eligible task and awaits explicit instruction. AR38–40 and G3 approval remain open. AR41–42 has not started.
