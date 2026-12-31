# G3-10 verification

31 December 2026 · main `069ae40d0a3fc27278dbc0ea6f6ab08df0de02c7` plus G3-10 · Unity 6000.3.23f1 · [Card](../../Arena-G3-Improvements.md#phase-b) · [Combat contract](../../Arena-G3-Improvements.md#combat-contract)

## Acceptance and compatibility

[ArenaPlan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) needs one more supported value of the existing runtime ID. A saved movement factor and cap alone cannot tell whether their consumer was active. Keep the original `Regular` values for equality, re-encoding and recovery. Project only the active values in `RegularGrowth` for spawn. G3-09 gets a value copy with movement 1 and the original G2 zero cap sentinel. No new fields, migration writes or changes to Arena v2/rules 2, Campaign v8 or profile v6.

[Opening comparison](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Growth.cs) used disposable Ranger seed 38, W26 Elite revision 52. All values below are factors of authored base. Haste columns used independent 25% then stronger 45% applications on the same actor.

| Accepted opening | Runtime | HP ordinary / Elite | Damage | Walk | Haste 25% | Haste 45% |
|---|---|---:|---:|---:|---:|---:|
| [Original v1](../08/Fixtures/elite.json) and its normalized v2 round trip | `arena.g2` | 1.35 / 1.50 | 1.20 | 1 | 1.25 | 1.45 |
| [G3-08 v2](../09/Fixtures/elite.json) | `arena.g2-clear-terms` | 1.35 / 1.50 | 1.20 | 1 | 1.25 | 1.45 |
| [G3-09 v2](Fixtures/elite.json) | `arena.regular-growth` | 1.75 / 2.10 | 1.25 | 1 | 1.25 | 1.45 |
| Fresh v2 | `arena.regular-movement` | 1.75 / 2.10 | 1.25 | 1.10 | 1.30 | 1.30 |

The first two fixture writers were [b273f65f](../08/Verification.md#fixtures) and [d84d31ea](../09/Verification.md#acceptance-and-replay). Before production edits, temporary `ArenaFlowTests.CaptureBeforeMovement` called `Reach(26, ArenaObjective.Elite)` and the unchanged production codec via `ArenaDiskTests.Encode` at 069ae40d. Removed the capture method and kept its 5,282-byte output, SHA-256 `18008A6D7C7042F887DA83119A7599713858017152AC440C24E675FDE351AE89`. The two earlier v2 writers both stored 1.10 and 1.30. No player data entered the fixtures.

- Separate temporary stores retained input bytes on read. Live and restored arrivals, flags, groups, roles, sectors, prices, signatures, bag, boss history and all five cursors matched. First prices stayed 23/4/10 for Mossguard, Scorpion and Bullfrog. Only a new draw changes the active rules. A movement-enabled opening rejects a downgraded successor. Rest admission keeps the accepted identity.
- Replaced the catalog after acceptance. W26 stayed as above. W27 used the edited +62/+18/+9 row, one-wave +25/+10/+5 steps, +80/+27/+13 ceilings, 1.30 Elite factor, 2.34 Elite ceiling and +19 combined movement ceiling. All five paths admitted 1.80/2.34 HP, 1.27 damage, 1.13 movement and 1.19 with haste. The edited W1 practice and restored control also agreed at 1.02 and 1.20 with haste.
- Checked every ordinary slot and promotion where eligible at spawn on a reused Bullfrog. W1/6/11/16/21/26 start at 1/1/1.03/1.05/1.08/1.10. W31/36/41/46/51 start at 1.11/1.12/1.13/1.14/1.15. The plateau holds through int.MaxValue. [ArenaBalance](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) remains the sole row and bounded tail calculation. No edits to settings, assets, draw logic or RNG.

## Movement and combat

[EnemySystem](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) binds the accepted movement values after the single HP/damage scaling pass with neutral speed and before absolute HP repair and EnemySpawned. [CrowdControl](../../../../Assets/_Project/Core/Ai/CrowdControl.cs) resolves `min(cap, wave × (1 + direct + Commander + native haste))` from independent inputs. The result owns one PercentMult source. Strongest active slow owns another. The authored base and unrelated sources survive refresh. Three preallocated movement slots cover scaling, positive movement and slow. The two optional inputs are rental-ID checked, bounded by the accepted positive headroom, replaceable independently and zero in gameplay. No affix selection, assignments, aura search or presentation.

- [Controlled tests](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Movement.cs) measured W26 at 1.265 with +15% direct and 1.30 with an additional +15% Commander. With +2/+4/+5% the factor was 1.221, then 1.166 after haste expired, 1.144 after direct removal and 1.10 after Commander removal. A separate −10% modifier survived both saturation and removal.
- A stronger haste replaced a longer weak one. Weaker and shorter applications could not extend it. Equal strength refreshed only to the longer time. At 1/32 s ticks, overlapping 50% and 20% slows yielded 0.65 then 1.04. On tick 3 the first expiry left 0.88 or 1.30. Tick 5 restored 1.10. Each ordering produced exactly seven status events including the two ends. Zero delta froze timers. Stun and root stopped pursuit. Campaign depth 10 retained 1.04 movement with independent uncapped 40% haste and 20% slow.
- W11 repairs covered Normal, Horde, Elite, Ambush and Hazard (seeds 1/3/24/31/4), including finite children. Same ordinal, new ID, absolute remaining HP and wave speed survived. Transient haste, direct and aura contributions, slow and root did not transfer. W6 seed 17 retained the full repair warning and HP inside the spawn event. Reopening instead restarts the immutable opening. W15/20/25/30 escorts (seeds 1/1/0/0) used W14/19/24/29. Native Scorplings and bosses rejected the new inputs and kept base movement. Existing boss phases, recovery, paired HP and accounting remain independent.
- Walk speed feeds chase, Scorpion spread, stalk and flank, shooter approach and retreat, Slinger backoff, Shaman and Priest positioning, flee and Mossguard approach. Existing path, turn, stop and gait multipliers remain local. The shooter code has no independent strafe multiplier. Viper sidewind uses its own authored speed. Compared W1 and saturated W26 with identical sensed positions through Frog hop/rest and strike, Bullfrog crouch and 6 m flight, Panther and both Viper 12 m dashes. State transitions matched tick for tick through recovery, including stand frames. The attacks retain their own travel speeds, locked targets and timers. No change to movement intents, animation, motor, damage resolution, targeting or attack clocks.
- AllocationAssert.None found no allocations over 256 warmed spawn, movement, refresh, control, expiry, despawn and reuse cycles, 104 Hunt repairs or 24,000 mixed frame calls through W55. The 18-body live, warning and reservation cap and 32-projectile limit are unchanged.
- FullDrawAndResume compared 100,400 draws and restores with reversed catalog order (W1–100, seeds 0–999, −1, −505 and both integer extremes). First regular counts after teaching in Normal/Horde/Elite/Survival/Hunt/Ambush/Hazard order were 4035/3610/2441/2114/2219/2493/2164. The pair appeared in 4884 of 12465 eligible slots, Duneclaw first 2406 times. These reproduce [G3-09](../09/Verification.md#unity-runs). Promotion eligibility, rounding, two-live limit, one new Mossguard, budgets, placement, support and terrain remain under the same composer and spawn checks.

## Sheltered chase

[MixedShamanChase](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Movement.cs) ran Boot, a Campaign control and real Arena gameplay under SaveShelter with Ranger seed 21. Disabled hero fire for this probe. Timed the director's W1 ordinal 1 from warning start to EnemySpawned. Then injected two ordinary Mossguard rentals using W1 and W26 resolved rows plus a W26 Moss Shaman via SpawnArrival. The controlled mix isolates speed from wave composition. The W26 guard was an injected rental, so the director warning measurement belongs to the W1 opening. The Shaman timed its own cast during the mixed chase.

Used actual XZ transform displacement through RunTicker → EnemyViews → EnemyView → CharacterController.Move. The motor applies requested velocity directly with gravity and collision resolution. Separate open approaches from ±3 m lateral, 18 m forward, stationary hero, 0.4 s settling and uninterrupted walking avoid turn, contact and hop bias. Each window uses eight 0.05 s snapshots, elapsed tolerance 0.001 s and absolute factor tolerance 0.01. Factor = horizontal displacement / (1.6 m/s × elapsed simulation time).

| Window | Elapsed s | Distance m | Expected | Observed |
|---|---:|---:|---:|---:|
| W1 walk | 0.4000 | 0.64000 | 1 | 1.00000 |
| W26 walk | 0.4000 | 0.70400 | 1.10 | 1.10000 |
| W1 native haste | 0.4000 | 0.80000 | 1.25 | 1.25000 |
| W26 native haste | 0.4000 | 0.83200 | 1.30 | 1.30000 |
| W26 haste and 20% slow | 0.4000 | 0.66560 | 1.04 | 1.04000 |
| Short slow ended | 0.4000 | 0.83200 | 1.30 | 1.30000 |
| Haste ended during second slow | 0.4000 | 0.56320 | 0.88 | 0.88000 |
| Both ended | 0.4000 | 0.70400 | 1.10 | 1.10000 |

The director warning lasted 1.0000 s (minimum 0.999 s with float tolerance, maximum 1.051 s). Shaman began casting 2.0500 s after injection and pulsed at 2.6500 s. The cast lasted the authored 0.6000 s. Haste started at 3.5 s remaining. Two menu pause frames held simulation time, position and haste constant. Removed the caster after its pulse to isolate expiry. The end event occurred after 3.5500 simulated seconds, within one 0.05 s step plus 0.001 s of the authored duration using the existing float countdown. A 1 m forced slide at saturation moved 1.0000 m laterally and 0.0000 m forward in three frames (0.02 m tolerance). EditMode separately verified landing override, wall collision, zero delta, gait and committed attack travel. No collision-heavy chase or device timing claim.

## Unity checks

The CLI listed no open Editor. No Unity MCP tools were connected. Used the pinned batch Editor in the unlocked worktree through [UnityChecks](../../../../Tools/UnityChecks.cs). Fixture filters include partial files. Selected the affected Stat, status, AI, defense, movement, intent, view, director, combat, replay and storage callers. The sheltered PlayMode methods exercise real movement and timing plus the existing badge, promotion, damage and pooled view controls. No full suite or balance milestone.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode CrowdControlTests EnemySystemTests EnemyStatusesTests DepthScalingTests StatTests ShamanBehaviourTests PriestMendTests ChaserBehaviourTests BullfrogLeapTests LungerBehaviourTests SidewinderViperTests ScorpionSkitterTests SpitterBehaviourTests JackalSlingerTests BombardierBeetleTests BulwarkBehaviourTests BroodDropTests GlassbackReflectTests GuardFromSourceTests ProjectileSystemTests PlayerCombatTests ArenaFlowTests ArenaSpawnsTests ArenaBalanceTests ArenaComposerTests ArenaMixTests ArenaSnapshotTests ArenaDiskTests ArenaReloadTests ArenaScoreTests ArenaSettlementTests IntentBufferTests EnemyViewsTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedShamanChase Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedPool Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedDuel
```

| UTC submission → fresh XML start | Filter | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| 14:39:18 → 14:39:39 | EditMode ArenaFlowTests including CaptureBeforeMovement | 351 | 351 | 0 | 0 | 0 |
| 14:43:49 → 14:44:18 | EditMode ArenaFlowTests CrowdControlTests ArenaSpawnsTests ArenaDiskTests | 530 | 529 | 1 | 0 | 0 |
| 14:45:28 → 14:45:46 | PlayMode MixedShamanChase | 1 | 0 | 1 | 0 | 0 |
| 14:46:17 → 14:46:31 | PlayMode MixedShamanChase | 1 | 1 | 0 | 0 | 0 |
| 14:47:35 → 14:49:00 | Final EditMode above | 1244 | 1244 | 0 | 0 | 0 |
| 14:50:32 → 14:50:46 | Final PlayMode above | 4 | 4 | 0 | 0 | 0 |

- `Soulvail.Tests.Core.Ai.CrowdControlTests.CampaignDepthAndUncappedHasteRemainIndependentOfSlow` initially expected a three-frame slow to end exactly after three 1/120 s float subtractions. A positive remainder kept it active. Used 2.5 frames for that Campaign control and exact binary steps for both expiry-order tests. No timer changes.
- `Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedShamanChase` initially injected all three additional actors before the first release. No director arrival had occurred by the pulse. Measured the real release before adding the test actors to preserve the director's pressure checks. Repeated with menu pause added and with MixedPool and both MixedDuel variants.
- Final EditMode ended 14:49:56 UTC with all 33 fixture names in XML, including CrowdControlTests 12, ShamanBehaviourTests 20, ArenaFlowTests 372, ArenaSpawnsTests 40, ArenaMixTests 13 and ArenaDiskTests 115. The wrapper exited 0.
- Final PlayMode ended 14:51:26 UTC. Unity exited 0. The wrapper returned 1 for method filters because its post-check expects fixture names. Verified the four fresh XML cases under Soulvail.Tests.PlayMode.ArenaOpeningTests individually. MixedPool covered 104 rentals each for Bullfrog and Mossguard, checking W51 ordinary, Elite and unscaled reuse on the same body and view. MixedDuel(False) and MixedDuel(True) retained W16 HP 75.40 and 90.48. MixedShamanChase reproduced the measurements above.
- Batch import and compilation succeeded. No C# compiler diagnostics in final logs. Reviewed startup licensing token and entitlement messages and expected injected storage errors. Ran `dotnet format whitespace --folder --verify-no-changes --include` over the 15 changed C# files, 0 formatted. Reviewed diffs, references and local links, and checked working and staged whitespace.

## Save integrity and scope

Original SHA-256 values matched before testing, between runs and after SaveShelter cleanup. No Campaign slot, backup, temporary save or shelter directory remained.

| File | SHA-256 |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

No outstanding selected checks. Editor verification only. No device run, progression tuning, modifier activation, boss scaling or G3-11 measurements. AR38–40 and owner G3 approval remain open. AR41–42 has not started. G3-11 awaits separate instruction.
