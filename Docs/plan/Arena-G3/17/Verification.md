# G3-17 · Shielded verification

1 January 2027 · Windows Unity 6000.3.23f1, D3D11 · main at `2ea472d564c500fa8b809b41e8002d7fad60861e` plus G3-17. [Damage and lethal shatter](damage.png) · [Movement](motion.png) · [Pauses](holds.png) · [Hunt](crowd-1080-left-en.jpg) · [Overflow](overflow-1600-right-pseudo.jpg) · [Retirement](retirement.png)

## Ownership and damage

[EnemySystem.Spawn](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) installs the accepted regular multipliers and resets health before [ArenaEnemyRuntime.Bind](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) and EnemySpawned. The later escort bonus belongs to native escorts without a direct assignment. The new first-bind branch uses `MaxHp.Value × Shielded.Hp` without rounding. The frozen IEffect reference already exists in ArenaPlan.Modifier and serves as the source key within this Health. A compiled effect can be shared across plans. Each grant belongs to one pool and cannot outlive the logical rental chain. No boxing at bind, new source registry, repeating grant or secondary absorption path.

The binding keeps initial capacity. Reading a current binding samples GrantedShieldOf for that exact key. On release the existing logical wave and ordinal park absolute HP and exchange the whole eight-source pool. Replacement restores HP, then exchanges the pool back with source identity and FIFO order intact. A spent source stays at zero. Reset and retirement clear the pools. The fresh opening path starts clean. No change to Health, GrantedShieldPool, DamageResult, player shields, save fields, enemy assets, collision, clocks, camera or RNG.

[Resolver contract](../13/Verification.md#one-incoming-route) remains in effect. Missing and dead rentals return immediately. Source geometry determines guard bypass. DamageTaken, ward and applicable Armored scaling precede native Health checks. Guard piercing bypasses the relevant frontal guard, preserving unrelated immunity. Health applies the accepted hit once to oldest grants, native shield and then HP. Existing protected damage may floor HP and grant immunity to its own callers. Shielded adds no protection after exhaustion. The ordinary hit publishes one ShieldBroken on a positive-to-zero transition of this source, before death drain. A later hit sees zero. Execute instead uses EnemySystem.Execute, which checks eligibility and restores health to zero directly. There is no Health.Execute method in this revision. It clears grants without consuming them. Source removal and cleanup likewise produce no shatter.

GrantedShield before minus after measures total granted absorption on an ordinary hit. The existing accepted-hit hook includes positive absorption even if ToShield and ToHp are both zero. Blocked stays false in that case. No extra EnemyDamaged, hit flash, HP threshold, score, XP or kill occurs on a grant-only hit. DamageResult.Applied stays ToShield + ToHp. Native Aegis and existing skills that test Applied keep their rules. HoundHit already includes spent grants in Shared Blood's effective hit with a separate delta. That intentional heal is covered by BondF3Tests. No new life-steal rule. ArenaFlow drains only friendly or pet ToHp capped at pre-hit HP. Enemy self damage and despawn have no friendly damage entitlement.

### Measured comparisons

[Shielded cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Shielded.cs) use real accepted plans, EnemySystem and Health. The 100 HP ruler uses a disposable Scorpion spec with base 100 / 1.30 on W11 Normal seed 1, ordinal 1. Other cases below use shipped stats. Expected and observed tuples give **remaining modifier grant / HP / cumulative effective HP damage / breaks**. Independent rows start at 100 HP plus 40 unless marked otherwise.

| Input | Expected | Observed |
|---|---|---|
| First hit 10 from +X | 30 / 100 / 0 / 0 | 30 / 100 / 0 / 0 |
| Then 45 from −X | 0 / 85 / 15 / 1 | 0 / 85 / 15 / 1 |
| Exact 40 | 0 / 100 / 0 / 1 | 0 / 100 / 0 / 1 |
| Overflow 50 | 0 / 90 / 10 / 1 | 0 / 90 / 10 / 1 |
| Lethal 140 | 0 / 0 / 100 / 1 | 0 / 0 / 100 / 1 |
| float.MaxValue | 0 / 0 / 100 / 1 | 0 / 0 / 100 / 1 |

**Reference total** · 55 accepted, 40 granted absorption, 15 effective HP damage, 85 HP, zero grant and one break. The opposite-side pair uses the directional pet entry point. The separate ±Z comparison exercises mitigation and vulnerability. Additional hits use the normal path. Healing 85 → 100 then taking 7 left 93 with zero grant and no new break.

| Case | Raw → accepted | Granted spent | Native / ToShield | HP loss / ToHp | HP credit | Grant left | HP left | New breaks | Death and reward |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Zero, negative or NaN | 0, −1, NaN → 0 | 0 | 0 | 0 | 0 | 40 | 100 | 0 | None, ignored |
| External immunity, hero or pierce | 50 → 0 | 0 | 0 | 0 | 0 | 40 + 10 | 100 | 0 | None, blocked |
| Pet +X | 10 → 10 | 10 | 0 | 0 | 0 | 30 | 100 | 0 | None |
| Pet −X next | 45 → 45 | 30 | 0 | 15 | 15 | 0 | 85 | 1 | None |
| Below 40 | 39.9999962 | 39.9999962 | 0 | 0 | 0 | 0.00000381469727 | 100 | 0 | None |
| Exact | 40 | 40 | 0 | 0 | 0 | 0 | 100 | 1 | None |
| Above 40 | 40.0000038 | 40 | 0 | 0.00000381469727 | 0.00000381469727 | 0 | 100¹ | 1 | None |
| Hero overflow | 50 | 40 | 0 | 10 | 10 | 0 | 90 | 1 | None |
| Hero lethal | 140 | 40 | 0 | 100 | 100 | 0 | 0 | 1 | One friendly kill |
| Extreme overkill | 3.40282347e38 | 40 | 0 | 100 | 100 | 0 | 0 | 1 | One friendly kill |
| Eight hero hits in one step | 8 × 5 | 40 | 0 | 0 | 0 | 0 | 100 | 1 | No XP or kill heal |
| Pet then redundant pierce | 999 then ignored | 0 | 0 | 100 | 100 | 0 | 0 | 0 | One pet kill, one ordinal XP share and 4 HP kill heal |
| Pet +Z, mitigation | 20 → 10 | 10 | 0 | 0 | 0 | 30 + 10 | 100 | 0 | None |
| Pierce after independent grant removal and replacement | 28 → 35 | 35 | 0 | 0 | 0 | 0 + 5 | 100 | 1 | None |
| Pet −Z next | 8 → 10 | 5 | 0 | 5 | 5 | 0 | 95 | 0 | None |
| Poison, projectile, pierce | 2 + 4 + 3 | 9 | 0 | 0 | 0 | 31 | 100 | 0 | None |
| True execute next | Bypass | 0 | 0 | 100 | 100 | 0 cleared | 0 | 0 | One friendly kill |
| Player control, 140 HP + 35 grant + 30 Aegis | 80 | 35 | 30 | 15 | — | 0 | 125 | 0 | No enemy score |

¹ Health returns the float remainder as ToHp. Subtracting that half-ULP from 100 rounds the stored HP back to 100. The existing ledger uses the returned ToHp. No gameplay epsilon or shared arithmetic change. All ordinary positive rows without immunity were unblocked. Independent source removal alone kept the 75% bubble. Removing the actual modifier grant outside combat left the next hit unshielded without a break. Health controls also covered replacement in place, eight-source capacity, expiry, shielding before Aegis, recharge of the native pool only, Wind Barrier, Bond Barrier and Bulwark.

### Accepted growth

| Wave / seed / ordinal | Enemy | Multiplier | Max and starting HP | Initial grant | After 1.125 |
|---|---|---:|---:|---:|---:|
| 11 / 1 / 6 | Frog | 1.30 | 46.8 | 18.72 | 17.595 |
| 11 / 1 / 1 | Scorpion | 1.30 | 46.8 | 18.72 | 17.595 |
| 16 / 2 / 8 | Frog | 1.45 | 52.2 | 20.8800011 | 19.7550011 |
| 26 / 7 / 7 | Pitcher | 1.75 | 49 | 19.6 | 18.475 |
| 51 / 0 / 1 | Scorpion | 2.00 | 72 | 28.8000011 | 27.6750011 |

These are controlled Required assignments on the actual curve. Measurement tolerance 0.00001. None changed current or maximum HP, contact damage or movement. The matched W11 controls compared both runs at every 50 ms step through the second tell. Frog seed 126 and Scorpion seed 1 at 1 m started windup at .10 s, hit at .50 and .70 and next warned at 1.20 and 1.60 respectively. Pitcher seed 34 at 11 m aimed at .10, released at .80 and aimed again at 3.25. Speed 7 m/s, flight 1.57142854 s. Identical recovery, state timers, damage, HP and RNG, with one-second release warnings. No changes to the positive speed cap 1.30, Elite multiplier 1.20 or combined ceiling 2.40.

## Selection and replay

[Core admission](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) and [Arena.asset](../../../../Assets/_Project/Data/Modes/Arena.asset) enable Armored, Haste and Shielded. Regeneration, Berserker, Commander, Enraged and Explosive remain off and rejected if enabled. No new settings. The existing ModeDefinition Inspector uses the verified initial gates and shows Shield HP (%) with 40 at spawn, 100 maximum. The disposable import accepted 42 as .42 and rejected zero. The approved mechanic is 40% of resolved maximum with no recharge. Trial settings are first wave 11, relative weight 2, one direct copy, 100% weight on each of Frog, Scorpion and Pitcher. No promotions, marked targets, boss encounters, support roles, summons, split families, Bullfrog, Jackal, specialist, healer, guard or reflector can roll Shielded.

[Composer controls](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) covered all eight subsets of the three gates, seeds 1, 7, 18, 38, 306, 2, 3, 4, 34 and 52, W1–26. Each of 2,080 candidate waves matched its unmodified control for the ordered arrivals including appointments and roles, objective, cost, cap, growth and post-draw random state. No missing or extra enabled types. Existing sparse chance and whole-plan maximum bands remain 0/0 through W10, 10%/1 at W11, 15%/2 at W16, 20%/2 at W21, 25%/3 at W26. One assignment per body. The simultaneous cap of three is an upper bound. Armored and Shielded share the one Sustain place, so at most two of today's effects fit. Both legal Haste combinations occurred. ArenaMixTests covered weights at ticket boundaries, chance, pressure, per-type limits and empty eligibility. No redraw.

| Production seed | Wave and objective | Shielded ordinal, body and resolved fraction | Other assignment |
|---:|---|---|---|
| 38 | 11 Elite | 9 Pitcher .40, unpromoted Required | None |
| 1 | 13 Hazard | 5 Pitcher .40 | None |
| 7 | 13 Horde | 4 Scorpion .40 | None |
| 4 | 16 Elite | 9 Frog .40, unpromoted Required | None |
| 1 | 21 Ambush | 5 Pitcher .40 | 14 Frog Haste |
| 38 | 23 Horde | 5 Frog .40 | 9 Scorpion Haste |
| 18 | 26 Hunt | 17 Scorpion .40 | 15 Frog Haste |
| 306 | 26 Horde | 6 Frog .40 | 7 Frog Haste |

- **Accepted versus fresh** · The unchanged [seed 18 Hunt](../14/Hunt.json) still binds .12 Haste to Jackal 4 and .21 reduction at .50 HP to Bullfrog 8. The third payload is the historical Commander fixture at Frog 10. Its disabled production gate stays closed. The separate Shielded comparison replaces the entire modifier list in memory with only Jackal 4 and Frog 10. The G3-16 [W11 seed 34](../16/W11.json) and [W26 seed 52](../16/W26.json) each hold Pitcher 5 with .15 Haste. Test copies replace the list with one selected Shielded enemy. Every comparison ran through the actual disk reader and accepted opening. No historical evidence was edited.
- **Repair** · Two complete loss and warning cycles at each of 100/40, 100/30 and 85/0 retained the same source, assignment, HP, starting capacity and remaining grant. Each replacement got a newer ID and at least a full second of warning. Old IDs failed. Reusing the actor for a native summon gave zero grant and no binding. No invulnerability, kills, XP or extra shatter. Warnings can relocate or cancel before admission. No reservation grants health.
- **Interruption** · Seed 1 W11 Scorpion retained .32 under closed draw gates and a current setting of .29. Max 46.8, capacity 14.976. Breaking with 10 overflow then reopening under production restored full HP and exactly one original grant with no event, score or cursor replay. ArenaDiskTests separately round-tripped .42 and rejected malformed data. No live balance, fragment, timer, pin or geometry was serialized. Arena v2/rules 2, v1/rules 1 reader, earlier zero-modifier and growth openings, pair history, rest facts, Campaign v8 and profile v6 retain the established readers.
- **Successor** · Seed 1 W12 accepted Armored Scorpion 9 retained 1.03 movement and lost 15 HP to 20 damage. With the historical two gates its W13 successor was a .15 Haste Pitcher at ordinal 5. Under current production the undrawn W13 chose Shielded at the same ordinal. The same rest plan was admitted, with 36.4 HP, 14.56 grant, 1.03 movement and 10.56 remaining after 4 damage.
- **Determinism** · ShieldCueOpening compared the same accepted Hunt with cue sampling off and on. The trace matched rental, ordinal, binding and grant, accepted damage and break events, native haste, slow and stun, positions, movement and facing, warnings, attacks, projectile events, HP, deaths, owners, XP, points, objective completion and totals. Spawn, Offers, Affixes, Drops and Misc matched. These are scripted Core facts. CharacterController movement was also inspected in PlayMode. The Marksman tier replay compared identical inputs across Low, Mid and High through W20. Presentation uses no random stream or quality-specific shield branch.
- **Controls** · Armored's pre-hit >50% rule took 60 from 80 at 100 HP, broke at 40, also broke at equality and stayed broken through healing and repair. Sparks, lethal fragments and the crest retained the [G3-15 control](../15/armor.png). Haste gave 1.1845 at W11, 1.265 at W26, 1.30 with saturation and 1.04 after a 20% slow. [Historical movement](../16/motion.png), stun, native expiry, recovery, warning and shared-material controls were repeated. Neither effect acquired a shield. Shielded contributes no armour or direct speed. Campaign damage, death and XP, uncapped haste, authored settings and checkpoint preservation passed. Guard, reflection, piercing projectile, poison, Killshot, axes, pets, Shaman and Priest used their existing callers. Glassback reflects eligible blocked hero hits, and frontal guards test approach. Neither body can roll Shielded. These are separate compatibility controls.

## Presentation and lifetime

[EnemyViews](../../../../Assets/_Project/Game/Views/EnemyViews.cs) owns one additional scoped subscription, disposed with the pool. [ArenaCues](../../../../Assets/_Project/Game/Views/ArenaCues.cs) samples only the live modifier's remaining fraction. There is no dedicated Shielded glyph. Glyph.None preserves the overhead lane. The [existing batch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) uses a depth-tested translucent front hemisphere, graded opacity, ink edge, pearl rim and six highlights. Local radii in root scale are 1.13 for the low Scorpion, .94 for Frog and .84 for Pitcher. The first two use their prewarmed animated back anchor. Pitcher uses a raised root centre. No new texture, shader, lighting, collider, UI or per-rental material.

One to five forked two-tone cracks grow around the shell with lost fraction. A direct jump reads the final stage immediately. A genuine break detaches eight translucent triangular splinters at the current view position with a fading outer edge. The live slot drops its bubble synchronously, including lethal hits. The detached slot is keyed by ordinal and independent of later movement and reuse. It expires after .32 s of Arena time or earlier on world retirement. No final-frame delay to death, XP or objective completion.

| Inspection | Findings |
|---|---|
| [Timed damage](damage.png) | Real .32 Scorpion grant at full, 95%, 75%, 50%, 25%, 3% and zero. Visible stage count 0, 1, 2, 3, 4, 5, then no dome. For the controlled partial heal, temporarily lowering and restoring the rental's max created HP headroom behind an intact grant. Healing and replacement kept 75%. Exact exhaustion left full HP. Start, +150 and +400 ms show outward separation and disappearance. Subsequent repair, six HP lost and healed left no cracks. The last row shows Pitcher fire and lethal break with the body already released from combat. |
| [Motion and identity](motion.png) | Scorpion and ordinary peer shared the identical skin material. Spread, native haste plus slow, stun, strip and strike, Frog hop and rest, Pitcher retreat, slide and projectile retained their silhouettes. A normal focus ring can appear beneath the bubble. No Bolt or wind from native haste. |
| [Pause](holds.png) | Pause at intact, 75% and +50 ms of shatter. Skills, tree, suspension and durable save hold kept the same frame and simulation time. Resume advanced .05 s. No catch-up, repeated grant or new break. Zero delta and a large 2.5 s step preserved a partial grant in Core. |
| [1080 left English](crowd-1080-left-en.jpg) · [1080 right Pseudo](overflow-1080-right-pseudo.jpg) · [1600 left English](crowd-1600-left-en.jpg) · [1600 right Pseudo](overflow-1600-right-pseudo.jpg) | Controlled Hunt positions and a staged hostile ring. Frog 10 had 63 HP and 25.2 grant. Damage 20 left 5.2, then 8.2 broke it and cost 3 HP. Moving Jackal 4 kept wind and lightning in both frames. Player, Hunt pins, Elite diamonds, hostile strip and ring, body bars, objective, stick and buttons were distinguishable. Both widths × 720, both left/right inset pairs 60/8 and 8/60 px, bottom 2.5%, top 1%, English and Pseudo. Game camera, muted, no new input targets. One-line and raycast assertions passed. The separate ModifierCrowd fixture stresses synthetic channels only. |
| [Retirement](retirement.png) | Interrupted Hunt reopened at full grant. After 14 damage the live survivor had 11.2. Killing the two marks released views immediately and paid those two kills. The .35 s detached skin had no bubble, cracks, shatter or collider. Ordinary reuse during the fade, empty recovery and W27 followed. The test awaited the successor write before sheltered teardown. |
| Other exits | Survival timeout, defeat, Finish, repeated End, fresh attempt, recovery/rest unload and scene disposal cleared bindings without combat feedback or false credit. The [AR27 owner controls](../../Arena-AR27-Verification.md#lifetime-and-accounting) preserved unrelated owners and already-earned deaths. No changes to settlement or Retry construction. |

The initial Scorpion rim clipped the tail in some poses. Increased its radius, shifted the animated centre and moved fractures away from the bar. Separated physical comparison lanes, sampled actual hop rest and moved the paused subject clear of the menu. Repeated the captures. The shell reads by shape and changing fractures in addition to colour. The native white impact flash still briefly washes out the body on HP overflow. At 1600 wide with the left inset, an existing edge warning touches the locked skill control. The central attack strip and ring stay clear. Close crossings, screen edges and an attack extending past the rim can reduce contrast. No camera or native material changes.

## Capacity and warmed costs

- **Authoritative state** · One initial capacity per binding and a read-time remainder. The original source fits in the existing eight slots. Replacement recovered both a 30-point Shielded balance and a later independent 10-point grant, in order. A 35-point accepted hit exhausted Shielded once and left 5 on the other source. Its bubble read zero. Both keys survived the exchange.
- **Pool limits** · [G3-14 capacities](../14/Verification.md#capacity-and-rendering) are intact. There are 18 combined claims including warnings and pending births, 64 physical entries, 32 projectiles, 40 appointment indices and 18 + 32 ordinary ring places. The 18 cue slots and 18 marker places including recipients are separate from Hunt, Elite, arrival and HP indicators. There are still 18 detached survivor poses. None takes a shield slot.
- **World geometry** · One existing ArenaAlpha batch at order −10, depth test on, writes off. It uploads only the used prefix. Allow 18 × (80 range + 24 body + 16 pulse) quads plus 40 × 16 for overlapping detached breaks. Wind costs 12 within the body allowance. The Armored shell costs 24. In the stress fixture, two accent plates add four quads to wind. Each logical ordinal has at most one direct effect so the eight two-part glass shards fit beside all other ordinals without replacing an unrelated burst. Accepted and replay pressure allow only one sustain effect, including on edited inputs. Add 24 × 4 + 6 = 102 for the intact bubble and 5 × 5 × 2 = 50 for all forks. Total reserve 2,952 quads, 11,808 vertices and 5,904 indexed triangles, including degenerate triangles. No extra pass or draw beyond the shared cue draw when active. Nothing displaces hostile tells or gameplay slots.
- **Core** · AllocationAssert.None passed for first admission and grant, binding queries, accepted absorption, release and repeated replacement, exact exhaustion, +7 overflow, +1,000 lethal overflow, break delivery and cleanup. The repeat started at 18.72 and ended at 5.595 after one warm-up and 104 measured spends of .125, each with a replacement. Repeated End and cue clear were safe. Existing Armored, Haste, general warm combat and pool controls passed.
- **PlayMode** · The warmed world and HUD draw, motor and cue rebind loop ran 128 measured iterations each with the damaged Frog and with its detached shatter. Zero managed allocation in the measured sections. In each sample the before and after counts matched at 10,163 GameObjects, 880 meshes, 157 materials and 479 combined EnemyDied, EnemyDespawned, ArmorHit and ShieldBroken subscriptions. These are Editor-wide resource counts and the scoped hub's four listener totals. Startup, prewarming, screenshots and editor activity outside the probes are excluded.

## Verification record

The CLI found no attached Editor and Unity MCP was unavailable. The project lock and UnityChecks preflight were checked before using the installed Unity 6000.3.23f1 Editor in unlocked, sequential graphics-enabled Windows batch runs with `-batchmode -forgetProjectPath -force-d3d11 -runTests`, explicit platform, filter, log and output paths. Reviewed fresh XML start times, enumerated test-case full names and checked logs. Project import and compilation passed with no C# errors or warnings, shader errors, unexpected exceptions or assertion failures on the final runs. Unity service diagnostics included licensing validation, unavailable access token, entitlement 404 and UnityConnect default configuration. All final Editor processes exited 0. The whitespace gate passed on all 17 changed C# files. Diff review and git diff --check passed. Restored Unity's TimeManager reserialization.

**Final distinct cases** · EditMode **477/477/0/0** in 39 fixtures. PlayMode **10/10/0/0** in two fixtures. Zero skipped, unavailable or failed. The last nine EditMode cases include seven repeats and two additional cases. Only tests changed after activeP. The rerun covered both successor configurations, grants across repair and delayed retirement versus Retry. The selection covers the common resolver and shield callers, saved and fresh plans, pooled presentation and the real session boundaries affected by this card. Health was unchanged. Only the relevant Health methods ran.

| Stage | Mode | Submission UTC | XML start UTC | Total / passed / failed / inconclusive | Skipped |
|---|---|---|---|---|---:|
| logic2 | EditMode | 23:28:59 | 23:29:19 | 23/6/17/0 | 0 |
| logic3 | EditMode | 23:30:48 | 23:31:10 | 23/22/1/0 | 0 |
| pv | PlayMode | 23:31:17 | 23:31:32 | 1/1/0/0 | 0 |
| iso | EditMode | 23:33:35 | 23:33:55 | 81/81/0/0 | 0 |
| pv2 | PlayMode | 23:34:03 | 23:34:17 | 1/1/0/0 | 0 |
| pv3 | PlayMode | 23:36:51 | 23:37:08 | 1/1/0/0 | 0 |
| clocks | EditMode | 23:37:44 | 23:37:59 | 9/9/0/0 | 0 |
| activeE | EditMode | 23:46:52 | 23:48:23 | 475/475/0/0 | 0 |
| activeP | PlayMode | 23:49:20 | 23:49:34 | 10/10/0/0 | 0 |
| successor | EditMode | 23:54:59 | 23:55:20 | 9/9/0/0 | 0 |

All UTC timestamps are on 31 December 2026, local date 1 January 2027. Through clocks, Shielded used controlled accepted assignments with its production gate closed. The final three runs used the enabled asset and defaults, with isolated historical settings where specified. Captures here come from activeP. The sheets use labelled native-pixel crops. In-game Scorpion times for 95%, 75%, 50%, 25%, 3% and exhaustion were 125.103, 125.253, 126.553, 126.703, 126.853 and 127.003 s. Replacement and holds account for the longer interval after 75%. Shards separated at 127.153 and were gone by 127.403. The Hunt comparison took place at 325.994 and 326.044 s.

### Exact Unity test filters

```text
logic2, logic3   ArenaFlowTests\.(Shield|ArmorWarmDamage|RuntimeHits)
pv, pv2, pv3   ArenaOpeningTests\.ShieldedRentals
iso   ArenaFlowTests\.(Shield|Armor|Cue|Runtime|Haste)|EnemyViewsTests\.
clocks   ArenaFlowTests\.(ShieldExecution|HasteExecution|HasteApproach)
activeE   ArenaBalanceTests\.(EffectUnits|InvalidMembers|InvalidWeights|EditedEffects|ApprovedValues|StableOrdering|SnapshotsAndFresh)|ArenaAuthoringTests\.(ProductionDefaults|SelectionEligibility|EffectsSafety|InvalidAfter|MissingBlock|CampaignRound)|ArenaComposerTests\.(ShieldProduction|ArmoredProduction|HasteProduction|AssignmentsFollow)|ArenaMixTests\.(OrdinalChance|DirectSubsets|WeightedTicket|SwitchesCannot|IdOrder|QuotasInclude)|ArenaSnapshotTests\.(CaptureOwns|OnlyTheAssigned|RejectsMalformed)|ArenaDiskTests\.(OriginalWriter|SelectedOrdinals|DisabledSelections|BothOrders|DormantAssignment|LostPairWrite|AllSupportedRun)|ArenaFlowTests\.(Shield|Haste|Armor|Cue|Runtime|OnlyTheUndrawn|GrowthIsVisible|GrowthStarts|NativeHaste|WarmMovement|MovementInputs|ControlStops|OrdinaryMovement|SameFactsPreserve|ContactAndLeap|ObjectiveTransition|ExpiryCancels|UnmarkedFamily|WarmHunt|SurvivorSkin|PoisonPet|PresentationCannotChangeArena.*marksman|TeardownFromRecovery|FiniteSplit|CappedAxeKills)|ArenaSpawnsTests\.(PracticeAndRestored|WarningRelocation|WarningPause|ExactDeadline|RepeatedOccupation|SummonsAndExternal|Cancellation|PlateauElite|WarmWarnings)|ArenaRenderingTests\.|EnemyViewsTests\.|EnemyAnimatorViewTests\.(Walk_Speed|Run_Plays|Hop_Takeoff|Attack_|Forget_|Despawn_)|EnemySystemTests\.(CampaignDamage|Despawn_|Spawn_AppliesDepth|IngestAndTick|Perception_)|CrowdControlTests\.|Combat\.StatTests\.(PercentMult|Order_|RemoveAll_|ValueRead)|ChaserBehaviourTests\.(Chase_|Windup_|Recover_|Chaser_Walks)|SpitterBehaviourTests\.(Approach_|Aim_DoesNotMove|Release_Uses|Recover_Rooted|Tick_Walks)|JackalSlingerTests\.(Backoff_|Release_|Tick_)|ScorpionSkitterTests\.(Spread_|Recover_|Windup_|Strike_InStrip)|BullfrogLeapTests\.(Leap_|Crouch_|Air_)|LungerBehaviourTests\.Lunger_(After|OnCooldown|WindingUp)|ShamanBehaviourTests\.(Cast_|Pulse_|Haste_|Tick_)|PriestMendTests\.(Mend_Heals|Mend_BrokenBy)|ProjectileSystemTests\.(Tick_LandsSeveral|Tick_Allocates)|PlayerProjectileTests\.(Shot_Lands|Shot_AKill|Shot_Tick)|GuardFromSourceTests\.|GlassbackReflectTests\.(Shining_|PetBite|Arrow_|Axe_And|Reflect_NoAlloc)|KillshotTests\.(Fire_Pierces|Fire_BossPhase|Fire_OtherExternal|Execute_)|PoisonTests\.(Pulse_Damage|Kill_ByPoison)|AxeMasterDefenceTests\.(Whirl_Uses|Hurl_Honours|Hound_Follows|OrdinaryPassKill|OverlappingHurl)|ArenaScoreTests\.(FriendlyAssists|ExampleCRest|OppositeFirst)|BossAddsDieTests\.(SameFrameRetirement|OldOwner)|Combat\.HealthTests\.(Health_(Grant|Spends|Spills|Remove|Refresh|TwoSources|HealDoes|Aegis|ResetClears)|Shield_Recharge)|GrantShieldTests\.(Handler_Apply|Handler_Remove|Handler_Expiry|Cast_Alloca|Bulwark_)|WindBarrierTests\.(DirectProjectile|PulsesUse|ReplacementKeeps)|BondBarrierTests\.(Swap_|Barrier_With|Hit_Bigger|Expiry_)|BondF3Tests\.(Overkill|Bite_Pays|SeveralTargets|HealingBites)|CrescentWaveTests\.(ShieldOnly|HiddenAirborne)|CrosswindTests\.(Ranks_Cross|OneBlockedEdge)|ArenaFlowTests\.(EnemyDamageAndUnappointed|HuntPaysOnly|RetireHostiles|DeathWinsEven|WarmCombatIncludingDraws|IndividualShares|PairedJournal|SurvivalDeathPrecedes|SameFrameKills)
activeP   ArenaOpeningTests\.(ShieldedRentals|HasteRentals|ArmoredRentals|ModifierCrowd|MixedPool|MixedShamanChase|ObjectiveEdges)|ArenaCombatTests\.(ArenaRentalClock|UnloadRequestedInsideRecovery|LethalHostileHit)
successor   ArenaFlowTests\.(ShieldProductionSuccessor|HasteProductionSuccessor|ArmorProductionSuccessor|OnlyTheUndrawn|ShieldSourceOrder|ShieldOppositeHits|RuntimeRepair)|ArenaComposerTests\.ShieldProduction|ArenaSettlementTests\.DelayedBonusAndRetirementNeverRaceRetry
```

### Corrections

The first logic submission at 23:28:11 UTC used the logic2 filter. It stopped before XML with CS1654 in the closed-gates helper. Switched from mutating a foreach value to indexed array updates. After confirming the Editor was gone and the leftover lock was exclusively accessible, cleared the stale lock and waited on the Editor process directly on subsequent runs.

In logic2, sixteen cases assumed an unavailable first arrival. The controlled reference now uses ordinal 1 Scorpion. Growth cases take the first matching eligible ordinal. W51 failed in logic2 and logic3 because expected 28.7999992 differed from measured 28.8000011 by one float step. Corrected the measurement tolerance only. All of these cases passed in iso and activeE. The XML names below use the runner's rounded parameter display for the floats immediately around 40.

```text
logic2
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldCapacityUsesAcceptedGrowth(11,"frog",46.8f,18.72f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldCapacityUsesAcceptedGrowth(16,"frog",52.2f,20.88f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldCapacityUsesAcceptedGrowth(26,"pitcher",49.0f,19.6f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldCapacityUsesAcceptedGrowth(51,"scorpion",72.0f,28.8f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldOppositeHitsRepairAndPermanentExhaustion
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldPoisonProjectilePierceAndTrueExecute
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSameStepPetOwnsOneKillAndXpShare
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(0.0f,40.0f,0.0f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(-1.0f,40.0f,0.0f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(float.NaN,40.0f,0.0f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(40.0f,3.814697E-06f,0.0f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(40,0,0)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(40.0f,0,3.814697E-06f)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(50,0,10)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(140,0,100)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSingleHitBoundaries(float.MaxValue,0,100)
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldSourceOrderScalingAndSilentRemoval

logic3
Soulvail.Tests.Game.Arena.ArenaFlowTests.ShieldCapacityUsesAcceptedGrowth(51,"scorpion",72.0f,28.8f)
```

### Persistence and remaining work

SaveShelter protected live disk work. The Campaign checkpoint bytes stayed identical during all four Shielded openings. The recovery path waited for asynchronous successor acknowledgement before teardown. DelayedBonusAndRetirementNeverRaceRetry also passed. Original and final SHA-256 values matched.

| Slot | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json | Absent both times |

G3-24 still needs the combined prevalence, time to kill, support pressure and attrition comparison, including the [G3-11 Axe Master risk](../11/Verification.md). No balance retune or integrated sweep here. G3-68 remains responsible for peak draws, triangle counts, transparency fill and overdraw alongside other effects, hardware frame time, touch and device readability. Low Packleader previously reached 48 draws and 96,746 triangles against <50 and <100k. Mid and High target <100 draws and <300k. The geometry calculation above is a buffer bound. These Editor captures do not establish device performance. AR38–40 and owner G3 approval stay open. AR41–42 has not started. Only Armored, Haste and Shielded are enabled. Next eligible card is G3-18 on separate instruction.
