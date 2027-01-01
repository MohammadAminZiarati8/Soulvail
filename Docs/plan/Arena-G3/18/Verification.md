# G3-18 · Regeneration

1 January 2027 · Windows Unity 6000.3.23f1 · main `1a9d507b13c23d77efd9cdda8c4d80991bf5fc2c` plus this change. [Card](../../Arena-G3-Improvements.md#phase-c) · [Approved mechanics](../../Arena-G3-Decisions.md#eight-approved-modifiers) · [Timed Bullfrog](healing.png) · [Scorpion](scorpion.png) · [Hunt](crowd-1080-left-en.jpg) · [Pseudo](crowd-1600-right-pseudo.jpg)

## Ownership and ordering

[Runtime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) and [resolver](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) extend the [G3-13 life](../13/Verification.md). ArenaSpawns admits the accepted wave, logical ordinal and frozen effect once. DepthScaling installs the accepted regular factor and resets Health before Bind. First bind reads Health.MaxHp.Value. The rate and original limit are that maximum times the accepted HpPerSecond and LifetimeHp. Repair takes the existing remaining-HP branch and reattaches the new Health reference. No new health component, effect subscription, global clock, damage-credit cap or mid-fight save field.

1. RunSession rejects held, stopped, zero, negative and nonfinite Arena ticks. Simulate advances the run clock and calls ArenaFlow.EnterFrame. During combat it advances wave time, removes missing live bodies and then advances bound lives. A new rental admitted later in the director phase starts at zero live time.
2. At frame entry the already living target receives only `dt − min(dt, remaining delay)` eligible seconds. The delay and rounding carry use doubles. The requested increment is bounded by the remaining allowance and headroom. Health.Heal performs the live clamp. Its positive return feeds the existing EnemyHealed bar update. The budget tracks the difference between actual float HP readings in double precision. This prevents sub-ULP requests consuming credit without moving the bar. Carry rounding error only through continuous healing. Clear it on interruption and at full HP. If the nearest float would exceed the cap, step down. A residual smaller than one representable HP increase ends the effect permanently. No positive gameplay epsilon.
3. Player combat and weapon effects, skills including Killshot, zones and other scheduled effects run after this interval. Enemy ticks include poison before native behaviour, movement intents, Shaman pulses and Priest channels. Minions, pets and projectile impacts follow. At the resolver an unblocked positive Applied or separately measured grant loss is a real hit. A surviving patient immediately stops and receives one fresh delay before accepted-hit observers. A later external fill suppresses the active sample immediately. Lethal damage and true execution go through death and release. A hit already received between ticks precedes the next live interval.
4. The death drain and ArenaFlow.Resolve take friendly and pet HP loss and validate kills against the appointment. Death takes precedence over objective completion. The director and motor keep their existing order. Retirement clears rentals, attacks and targets and emits ArenaWorldRetired. Views read the latest live ID in the existing world and HUD passes. Detached poses own no timers or healing state.

## Numerical checks

[EditMode cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Regeneration.cs) use the real director, recorder, EnemySystem and Health. The ruler substitutes only a disposable Scorpion's base HP (100 / 1.45) in seed 2 W16 Normal, ordinal 1. No shared enemy asset changed. Except where noted, 100/100 HP, 2 s delay, 5 HP/s, 40 HP allowance. Times are seconds since binding. All listed ordinary raw hits were accepted in full. No death, XP or kill occurs in these survival comparisons.

| Measurement | Expected | Actual |
|---|---:|---:|
| HP at 1.999 and 2.000 | 40, 40 | 40, 40 |
| First 1 ms past boundary, gain | 0.005 | 0.005001068 |
| First eligible second, gain | 5 | 5 |
| 0.75 s step with 0.25 s delay, gain | 2.5 | 2.5 |
| Lifetime spend after two interruptions | 40 | 40 |
| Additional spend after another 90 s and damage | 0 | 0 |
| HP credit for 60 damage, 20 restored, 60 damage | 120 | 120 |

### Mandatory 100 HP timeline

Values below are measured to the displayed precision. Requested is the nominal self-heal after the time gate, before the HP clamp. Delay on the final hit has no further healing consequence.

| Sim s | Incoming | HP loss | Delay left | Eligible s | Requested | Self gain | External | HP | Spent | Left | Status |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 100 | 0 | 40 | Full |
| 0 | 60 hero | 60 | 2 | 0 | 0 | 0 | 0 | 40 | 0 | 40 | Waiting |
| 1.999 | 0 | 0 | .001 | 0 | 0 | 0 | 0 | 40 | 0 | 40 | Waiting |
| 2 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 40 | 0 | 40 | Boundary |
| 2.001 | 0 | 0 | 0 | .001 | .005 | .005 | 0 | 40.005 | .005 | 39.995 | Healing |
| 3 | 0 | 0 | 0 | .999 | 4.995 | 4.995 | 0 | 45 | 5 | 35 | Healing |
| 3 | 10 pet | 10 | 2 | 0 | 0 | 0 | 0 | 35 | 5 | 35 | Interrupted |
| 5.5 | 0 | 0 | 0 | .5 | 2.5 | 2.5 | 0 | 37.5 | 7.5 | 32.5 | Healing |
| 5.5 | 10 piercing | 10 | 2 | 0 | 0 | 0 | 0 | 27.5 | 7.5 | 32.5 | Interrupted |
| 14 | 0 | 0 | 0 | 6.5 | 32.5 | 32.5 | 0 | 60 | 40 | 0 | Exhausted |
| 44 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 60 | 40 | 0 | Exhausted |
| 44 | 20 | 20 | 2 | 0 | 0 | 0 | 0 | 40 | 40 | 0 | Exhausted |
| 104 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 40 | 40 | 0 | Exhausted |

### Partition comparison

Each period stops at its event, including a shortened final step when required. Values are actual HP / cumulative self-heal immediately before each new hit. The final 30 and 60 s waits are single controlled steps. The small-tick sum at nominal 14 s was 13.9999997 s. No measurable HP divergence at the checkpoints.

| Schedule | 3 s | 5.5 s | 14 s | 104 s |
|---|---|---|---|---|
| Boundary probes then single 2.5 and 8.5 s steps | 45 / 5 | 37.5 / 7.5 | 60 / 40 | 40 / 40 |
| Uniform 125 ms | 45 / 5 | 37.5 / 7.5 | 60 / 40 | 40 / 40 |
| Alternating 1.75 and .75 s | 45 / 5 | 37.5 / 7.5 | 60 / 40 | 40 / 40 |
| Uniform 5 ms | 45 / 5 | 37.5 / 7.5 | 60 / 40 | 40 / 40 |

### Overheal and external healing

| Controlled input | Nominal self | Actual self | External gain | HP | Spent / left |
|---|---:|---:|---:|---:|---:|
| Full for 25 s, take 2, wait 3 s | 5 | 2 | 0 | 100 | 2 / 38 |
| Full another 30 s | 0 | 0 | 0 | 100 | 2 / 38 |
| Take 10, wait 1 s, external 4, wait 1 s | 0 | 0 | 4 | 94 | 2 / 38 |
| Another .5 s | 2.5 | 2.5 | 0 | 96.5 | 4.5 / 35.5 |
| External 99, wait 20 s | 0 | 0 | 3.5 | 100 | 4.5 / 35.5 |
| Take 50, wait 12 s | 50 | 35.5 | 0 | 85.5 | 40 / 0 |

Isolated native compatibility used a separate summoned caster beside the 100 HP patient after 64 damage. Moss Shaman's actual pulse restored 10 at 2.625 s, HP 49.125 including 3.125 self, and applied native haste. Jackal Priest's Mend restored 1 by .25 s, HP 37 with zero self and 1.75 s delay remaining. Damaging the caster interrupted Mend. The channel uses bounded elapsed time and aggregates its own feedback. Both paths use ShamanBehaviour, with distinct timing. Removing either caster allowed the same remaining self-heal budget to continue. Neither combination was inserted into an accepted recipe.

### Damage, kills and rewards

- A hit at 1.999 s and another exactly at the restarted boundary both reset the clock. Zero, negative, NaN and externally immune guard-piercing attempts left the active binding unchanged. A separate 10-point grant took a raw 20 scaled by .5. The accepted 10 restarted delay despite zero ToHp and zero ToShield. Two simultaneous raw 1 piercing hits at ×1.25 cost 2.5 HP with one 2 s wait. No Shielded co-assignment.
- At 3.75 self-heal spent, the first .5 s of the poison test healed 2.5 before the pulse. Four consecutive 2 HP pulses restarted delay at .5 s spacing. Spent stayed 6.25 through expiry and the next 2 s, reached 8.75 after .5 s, then 9.375 before a 4 HP projectile landed .125 s later and reset the delay.
- On the 100 HP ruler, hero 60 → 6 s → 20 restored → pet 60 produced one enemy death attributed to the pet, one kill, exactly 120 credited damage and one 4 HP player heal on kill. Executing during delay or active healing credited 100 or 120 respectively with one enemy death attributed to the hero each. Repeated lethal calls did nothing. The queue retains the last ID as a record. No live binding, repair, duplicate grant or resurrection followed. **The W16 XP entitlement is zero.** ArenaXpProfile ends its budgets at W12 and this carry is level 30. There was no XpChanged. Earlier positive-share cases guard the normal XP path.
- No edits to Health, Aegis, DamageResult, granted shield sources, HoundHit, native guard, vulnerability, reflection, Killshot, ranger shots or axe attacks. Existing resolver controls cover those entry points. Enemy-owned damage cannot earn friendly credit. The [AR27 owner cleanup](../../Arena-AR27-Verification.md#lifetime-and-accounting) and settlement rules remain intact.
- A lethal 90-point projectile landed in the first eligible 125 ms after 60 damage. The frame restored .625, credited 40.625 more HP damage (100.625 total), counted one kill and produced no later gain in 4 s.

## Admission and scaling

The serialized [Arena asset](../../../../Assets/_Project/Data/Modes/Arena.asset) and ArenaBalance.Initial enable only **Armored, Haste, Shielded and Regeneration**. The first three remain eligible from W11. Regeneration opens at W16, weight 2, limit one. Its target factors are 100% for `enemy.bullfrog` and 50% for `enemy.scorpion`, effective ticket weights 200 and 100. In the two-way tests, Bullfrog tickets 0–299 select Armored, 300–499 Regeneration. Scorpion tickets 0–299 select Haste, 300–399 Regeneration. These are relative weights after filtering. The ordinal roll still decides whether to draw. No reroll, new stream or change to chance, growth, price, pressure cap, timing or spawn order.

Only required regular non-elite bodies qualify. Boss waves including W15, bosses, adds, summons, marked Hunt targets and all other IDs are excluded. The whole recipe is checked for Moss Shaman and Jackal Priest before the first assignment. Either or both, before or after the patient, exclude Regeneration while leaving other legal picks intact. One sustain slot across Armored, Shielded and Regeneration precludes even separate recipients in one wave. Haste can occupy another ordinal within the wave budget. W1/11/16/21/26 start bands of 0/10/15/20/25% with limits 0/1/2/2/3. With the four current gates, at most two can be selected. Berserker, Commander, Enraged and Explosive remain off.

[Composer](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) compared all 16 independent gate combinations including the previous three-switch configuration and the production asset against all-off. Seeds 1, 7, 18, 38, 306, 2, 3, 4, 34, 52 and 269 × W1–26 gave 4,576 paired draws. Identical accepted random snapshots, arrivals including roles, regular scaling, objective, cost and cap. Every enabled subset appeared, no disabled assignment appeared. [Direct tests](../../../../Assets/_Project/Tests/Game/Arena/ArenaMixTests.cs) also check quotas and ticket boundaries.

| Production seed | Wave | Regeneration | Haste |
|---:|---|---|---|
| 269 | 16 Ambush | Scorpion 1 | — |
| 2 | 17 Hazard | Bullfrog 11 | — |
| 306 | 23 Normal | Scorpion 15 | Scorpion 19 |
| 2 | 23 Horde | Bullfrog 7 | Scorpion 9 |
| 52 | 24 Horde | Bullfrog 5 | Frog 6 |
| 2 | 26 Horde | Bullfrog 10 | Scorpion 1 |

Seed 2 also ran from an accepted zero-modifier W16 Normal through real rest, capture, admission and W17 binding. Bullfrog 11 restored 3.77 after 10 damage and 24 × .125 s. W11 seed 38 still drew Shielded Pitcher 9 and W26 seed 18 drew Haste Frog 15 with Shielded Scorpion 17.

Measured on controlled, legal assignments using actual enemy definitions and regular wave growth. These are separate from the natural draws above. The original maximum is base HP × accepted HP factor, before incoming damage. No elite multiplier or shield contribution.

| Seed / wave / ordinal | Body | Maximum | HP/s | Limit | Actual spend at exhaustion |
|---|---|---:|---:|---:|---:|
| 7 / 16 / 1 | Scorpion | 36 × 1.45 = 52.2 | 2.61000013 | 20.8800011 | 20.880001068115234 |
| 82 / 16 / 9 | Bullfrog | 52 × 1.45 = 75.4 | 3.77 | 30.16 | 30.15999984741211 |
| 2 / 26 / 7 | Bullfrog | 52 × 1.75 = 91 | 4.55 | 36.4 | 36.400001525878906 |
| 2 / 51 / 1 | Scorpion | 36 × 2 = 72 | 3.60000014 | 28.8000011 | 28.799999237060547 |

Float values above are rounded for display except the cumulative differences. The last row left less than one representable HP increment.

## Replay, reuse and cleanup

| Path | Observed outcome |
|---|---|
| Opening data | Existing snapshot and disk format. Warning relocation or cancellation cannot start healing. Only binding the admitted live ordinal attaches Health. [Disk replay](../../../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) kept .75 s, .03125/s and .19375 with every gate closed, including the same stamp, carry and accepted draw. No new fields. Legacy writer, malformed assignments, paired writes, disabled selections and Campaign round trip included. |
| Live life | Repeated each replacement twice before damage, after self-fill, during delay, during healing and after exhaustion. Independently changed delay to .75, rate to 3.125 HP/s and allowance to 19.375 on the ruler. Same HP, original max-derived values, elapsed time, delay, spend, active and exhausted flags with only the ID changed. No missing-time progress or new kill. |
| Reuse | During each gap the same agent served as an unbound summon. Stale IDs could neither damage nor bind the replacement. Existing ordinary, Armored, Haste and Shielded pool cases plus the three rendered Scorpion repairs passed. |
| Interrupted opening | Reopening with closed gates restored full HP, zero elapsed healing, zero spend, no delay and a fresh original allowance from the saved assignment. Same gameplay cursor. No stale live budget serialized. |
| Holds | Pause, Skills, tree, application suspend/return and durable save hold during delay, healing and near cap preserved time, HP, binding and frame. No catch-up. Zero, negative and NaN simulation steps produced no progress. |
| Completion | Hunt survivor lost its marker and particles on retirement. Detached fade and immediate ordinary reuse stayed separate. Survival expiry cleared bindings and slots without kill credit. Recovery, rest and next admission started clean. |
| Other exits | Existing runtime and scene controls exercised defeat, finish, end, retry, unload during recovery and disposal. Retirement was silent and repeatable. A real lethal hit removed the live binding permanently. |

Historical controls include the [G3-14 Hunt](../14/Hunt.json) with Haste 4, Armored 8 and Commander 10, and [G3-16 W11](../16/W11.json) and [W26](../16/W26.json) with Haste 5. The old Shielded cases rebuild their accepted lists from prior fixtures as in G3-17, including the 32% W11 grant, 40% W26 grant and Hunt Shielded 10 alongside Haste 4. No prior evidence was rewritten. Armored shell stages, permanent break, Haste travel and native haste, Shielded exact depletion, overflow, one shatter and post-break repair retained their own controls. Old openings remain authoritative until the next undrawn wave.

The 90-step Scorpion comparison with and without the effect matched warnings, at least two attack tells, brain state and timers, movement speed, contact damage, player HP and random state. W16 Survival seed 47 compared presentation absent with Low, Mid and High frame-rate policies at fixed simulation input. The ordered traces matched for bindings, positions, HP, movement intents, warnings, projectiles, heal amounts, totals, phase, XP and RNG through expiry. No quality switch removes the plus or crosses. Campaign depth, native uncapped haste, damage ownership, rewards, player heal-on-kill, shield grants, Aegis, barriers, Bond and projectile controls passed. No changes to player or Campaign configuration.

## Muted camera review

[RegenerationRentals](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Regeneration.cs) reopens two recorder-based W16 Ranger fixtures through the production loader. [Hunt seed 82](Hunt.json) has marks 1 and 4, elite Mossguard 2 and Bullfrog 3, Haste Frog 5 and Regeneration Bullfrog 9. [Normal seed 2](Normal.json) has Regeneration Scorpion 1. Both use a controlled replacement assignment list, legal roles, no native healer and the approved resolved parameters. Real health, AI, views, warning queue, motor, damage and pooled meshes. Hero fire disabled, hero invulnerable, controls and placement staged to isolate the observations. These scripted comparisons do not measure encounter difficulty.

- [Timed Bullfrog](healing.png) and [frame samples](Timing.txt) use 50 ms simulation steps. The four contact sheets and air frame are from pv18e. All 40 logged samples matched activeP18 exactly. The first hit at live time .05 left 30.16 HP. The first two seconds in the sheet are relative to that hit. No movement of the HP bar through step 40. Step 41 gained .18849945 HP. Steps 44, 48, 52 and 60 show the crosses moving upward, fading and replacing one another. HP reached 33.93. At 3.05 the next hit took it to 26.39. The active rim and crosses vanished on impact. The marker stayed attached through approach and crouch. By 5.15 it was healing again during the [real leap and landing warning](air.jpg). The next hit at 6.35 took 31.291 to 23.751 beside the moving Haste Frog. Again only the passive plus remained. At 8.40 HP was 23.9394989 and the rising crosses were back. Near the cap at 13.85, 29.406 spent. At 14.05, 45.24 HP and 30.16 spent. A further hit left 37.70 HP for 4.5 s with no returning icon or particles.
- [Scorpion](scorpion.png) shows an ordinary summon sharing the material with the full patient, a 2 HP self-fill, live repairs, slow, knockback, stun, strip windup and strike, poison and restart, a controlled external fill through Health, exhausted replacement and death. The overhead cross remained distinct from the poison leaf and stun symbols. The red attack strip remained visible. A hit flash can briefly mask the body. The last panel catches the departing mesh after its live binding is gone.
- [Holds](holds.png) show the dimmed world behind Pause during all three intervals. [Hunt completion](retirement.png) shows the still-healing survivor, collider-free fade at approximately .15 s, immediate ordinary Bullfrog reuse with no marks, disappearance by .35 s and the fresh successor. The helper waited for the actual successor write acknowledgement.
- [Compact English](crowd-1080-left-en.jpg) and [wide Pseudo](crowd-1600-right-pseudo.jpg) are representative game-camera frames. Inspected both landscape directions with mirrored 60/8 and 8/60 px horizontal insets, bottom 2.5% and top 1%, at 1080 × 720 and 1600 × 720. Exercised English and Pseudo objective labels in each. Hunt diamonds, elite badges, health, bolt, moving wind, plus, rising crosses, threat cue and controls stayed distinguishable. The extra crowded landing ring was deliberately staged with the regular telegraph event. The separate jump used the Bullfrog brain. No pointer targets added. The [Armored](../15/Verification.md), [Haste](../16/Verification.md) and [Shielded](../17/Verification.md) comparisons used separate legal waves. The generic marker stress case is visual capacity evidence only.
- Review corrections included lifting the pin above the airborne rig instead of leaving it on the ground bar, spacing the crosses farther from the body, letting shared bars resample three frames after the controlled group reposition, and moving other bodies away from the single-target strike. Dense overlap can still obscure individual small crosses. The large plus and changing rim remain available.

## Geometry and allocation

[ArenaCues](../../../../Assets/_Project/Game/Views/ArenaCues.cs) samples the current rental. A full or waiting patient has a green plus and neutral rim. Active healing changes the rim to green and emits five staggered, camera-facing green crosses on the animated body, each repeating every .8 s of live simulation. Damage or a full bar immediately removes motion. Exhaustion, death and retirement remove both. No detached heal history, audio, particles on inactive targets, material mutation, emitter object or added subscriber. The marker uses three bevels of three quads and two bars, 11 UI quads (44 vertices, 22 triangles). The same fixed slots continue to place recipients and Hunt markers.

The [ArenaAlpha batch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) uses 5 × 4 = 20 world quads (80 vertices, 40 triangles) for the outlined crosses. The exclusive sustain slot already reserves 24 × 4 + 6 + 5 × 5 × 2 = 152 quads for Shielded. Preserving that maximum covers either effect. The full bound remains 18 × (80 range + 24 body + 16 pulse) + 40 × 16 detached + 152 = **2,952 quads, 11,808 vertices, 5,904 indexed triangles**. Armored shell 24 or Haste wind 12 fits the body share. Each detached ordinal holds one burst or eight two-part glass shards. No reduction in transient, recipient, warning, body or projectile capacity. No additional pass. The 18 combined body claims and 32 projectile limit remain unchanged.

AllocationAssert.None found zero managed bytes in warmed warning and admission steps, damage, delay crossing, healing, cue reads, release and repeated repair (104 measured cycles plus warmup, 105 replacements and 26.25 HP spent), 24 further damage cycles through exhaustion and 10 clear/end iterations. The rendered healing check repeated release, bind, motor, world and HUD draws 128 times after warmup. Stable counts for GameObjects, meshes, materials and summed death/despawn/armor/shield subscriptions were **10,356 / 911 / 157 / 478** before and after the loop. The standalone rendered run had 10,356 / 911 / 154 / 478. These checks cover measured paths and sampled subscriptions. Total frame costs remain unmeasured.

## Verification record

Used the installed Windows 6000.3.23f1 Editor with graphics, in batch on the unlocked worktree. No open Soulvail Editor was available for a relay run. Used the repository UnityChecks runner with automatic TimeManager restoration and independent log/XML directories. Its fixture-name post-check rejected method names even when NUnit ran them. An ignored local copy accepted the exact regex for Unity and the post-check. No tracked tooling change. [All filters, UTC starts, counts and failed names](Filters.txt) come from the individual logs and XML. Checked nonempty test-case lists, each full name against the submitted filter, case totals and XML start after submission or log creation.

The 519 EditMode cases across 40 fixtures covered healing and damage callers, the earlier modifier controls, authoring, growth, composition, persistence, lifecycle and Campaign. PlayMode covered real camera, timing, shared views, objectives, recovery, scene transitions and Retry. Counts below are total / passed / failed / inconclusive. No skipped cases.

| Run | Result | Scope |
|---|---|---|
| iso18d EditMode | 30/30/0/0 | Controlled mechanics, selection and replay before activating the asset |
| pv18e PlayMode | 1/1/0/0 | Final controlled camera sequence before activation |
| final18 EditMode | 519/519/0/0 | Complete focused filter after correction and the same-step lethal case |
| activeP18 PlayMode | 11/11/0/0 | Arena combat clock, lethal hit, unload, four modifier rental tests, crowd, mixed pool, Shaman chase and objective edges |
| retry18 PlayMode | 2/2/0/0 | ArenaMenuTests.LateReply including pending bonus and new attempts |

### Iterations and corrections

1. A temporary CaptureRegen probe found no qualifying W26 sample for three requested combinations, then still lacked a Bullfrog Hunt on the narrower search. Used real W16 openings for the two controlled comparisons and removed the probe.
2. RegenerationDeathCredit(0,1,2) initially assumed positive late XP and then an empty ordinal. Verified the allocation and retained dead ID semantics. RegenerationInterruptsOnlyOnAcceptedDamage originally read score ahead of the scheduled drain. Moved the assertion after simulation.
3. RegenerationRentals initially ran out of space for the third repair. Cleared earlier live claims. A second setup missed the approach band, so the Bullfrog began the approach at 8 m. Three consecutive isolated passes followed, with the presentation refinements described above.
4. ShieldProductionKeepsRecipesAndSharesTheSustainLimit lacked a natural W16 winner in its first sample. Added seed 269. The test still requires an actual first-wave assignment, both species and a legal pair.
5. The first enabled EditMode pass ran 518/517/1/0. RegenerationProductionSuccessorOfAZeroModifierOpening saw the expected assignment but left earlier W17 groups alive, blocking ordinal 11. Cleared the prior groups through real damage until release. Repeated the entire selection with the additional projectile case.

### Integrity and outstanding work

SaveShelter protected real slots. Disk fixtures used isolated storage. Compared the Campaign checkpoint within the journey, waited for writer acknowledgement before leaving and checked original hashes after verification. No change to Arena v2/rules 2, the v1/rules 1 reader, Campaign v8 or profile v6.

| File | SHA-256 before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json | Absent both times |

Unity import, compilation and Editor log review completed. No project compiler errors or new project warnings. Unity Licensing reported unavailable token and entitlement lookups (404) during startup. The Editor continued and produced fresh test results. Verified changed C# with `dotnet format whitespace --folder --verify-no-changes --include` and reviewed the staged diff with `git diff --cached --check`. TimeManager restored. No package or project settings changes.

G3-24 still needs the integrated prevalence, time-to-kill, attrition and stall comparison, including the [G3-11 Axe Master risk](../11/Verification.md) and required targets that repeatedly escape focus. A finite budget bounds self-healing but does not guarantee a good clear time. No integrated sweep or retune here. G3-68 retains physical phone readability and input, maximum overlap, overdraw, draw calls, triangles and device frame-time profiling. The previous Low Packleader sample already reached 48 draws and 96,746 triangles against <50 and <100k. Editor captures and buffer bounds do not establish device headroom.

**G3-18 passed.** Overall 18/72, A 4/4, B 7/7, C 7/13, four of eight verified and enabled. G3-19 is next on separate instruction. AR38–40 and owner G3 approval remain open. AR41–42 has not started.
