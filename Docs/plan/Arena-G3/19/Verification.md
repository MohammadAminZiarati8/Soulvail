# G3-19 · Berserker with Unyielding

1 January 2027 · main at `d0241f3c` plus this change · Unity 6000.3.23f1 on Windows · Arena only. [Exact filters and fresh NUnit runs](Filters.txt) · [camera samples and resource counts](Timing.txt).

## Runtime contract

An accepted `ArenaPlan.Berserker` carries five resolved numbers. The Arena asset and initial settings use 30% trigger HP, 30% more outgoing damage, 20% more direct movement, 3 seconds of protection and a 1 HP lethal floor. The replay control uses 24%, 21%, 12%, 1.75 seconds and 0.625 HP with draw gates closed. No version, save field, generator stream or new balance table was needed.

* `ArenaEnemyRuntime` owns one life per wave and arrival ordinal. Each living ID is a replaceable handle. Bind records the line as a float after regular growth, `resolved MaxHp × TriggerHp`. This keeps comparisons at Health precision on Mono. Neither current HP before the hit nor base HP is the denominator.
* `EnemySystem.ResolveDamage` checks the current live target. The normal route preserves guard / pierce rules, damage taken, ward, existing armor and immunity checks. `Health` spends granted capacity first, then native shield. Only lethal HP overflow for a current Berserker before or during protection uses the internal Arena floor. The result is `min(HP before, floor)`. Nonlethal damage can leave less than 1. A lethal at 0.375 stays at 0.375. The floor never adds health or grants survival immunity.
* A real HP loss ending at or below the line or an intercepted lethal sets `BerserkAt` once, installs movement and records the first prevented lethal's owner if present. All of this precedes accepted-hit observation and damage feedback. Shield-only, rejected, blocked and invalid input cannot trigger. No heal, second crossing or replacement restarts the clock. `LethalOwner` stays independent of HP. The first axe lethal also retains its existing kill callback on the logical life.
* `DamageResult` keeps its existing meanings. `ToShield` is native absorption, `ToHp` is actual HP lost, `Applied` is their sum, and granted absorption is separate. At the floor a valid lethal produces zero loss, `Blocked=false`, `Killed=false` and an accepted hit with `LethalPrevented=true`. It creates no invented damage number, proc based on positive loss, score or kill. The shared player survival branch still grants its usual immunity.
* True execution retains boss and reach restrictions and bypasses ordinary mitigation, immunity and shields. Interception consumes only the HP above the floor, leaving grants intact. Killshot still publishes its hit and pierces to the next target. Only a genuine immediate execution emits `KillshotExecuted`, before ordinary damage feedback. A delayed death never emits a second execution. With a protected first target and an ordinary second one, hits were 2 and successes 1. After protection the same pair gave 2 and 2.
* Expiry without a latch only ends protection. With a latch, the live ID is checked again, HP is cleared and `FinishDeath` uses the usual bank, status cleanup, death event and eligible kill effects once. No fabricated hit is sent. The death carries the original source even after healing. Retirement discards the life, including the callback.

## Clock and order

1. After simulation holds, `RunSession` supplies the current simulation time and snapshot to `ArenaFlow.EnterFrame`. Combat reconciles missing bodies first. Only bound live ordinals advance, in ordinal order. A positive finite delta adds to double `ActiveSeconds`. Age is the difference from the activation stamp rounded once to the float precision used for the duration and step. Remaining time is `max(0, duration − age)`. No epsilon or view clock participates.
2. On the first eligible step reaching the deadline, pending deaths resolve before new combat work. With 0.125 s left in a 0.5 s step, only 0.125 s is protected and 0.375 s is outside it. There are no sub-frame attacks. The existing discrete simulation publishes at the step boundary. An already committed impact due there sees a dead target or a survivor with no floor. The 4 s crossing with 2 s left consumes 2 s of protection and leaves 2 s outside it.
3. Player combat and skills including Killshot, zones and hazards, enemy logic including poison, minions, pets and projectiles retain their order. A hit activating during this work receives the full duration, even on a 125 ms projectile tick. Further hits in that step share the stamp. At the next exact deadline a projectile credited 0 additional HP against a pending target or the final 30 against an unlatched one, for totals 99 and 100.
4. Deferred removals and death collection feed Arena scoring, XP, kill healing and objective resolution. Player defeat wins over a simultaneous clear. Success retires survivors and moves to recovery and the acknowledged successor. The post-simulation view samples the live binding. No pending state is serialized.

### 100 HP references

The W16 ruler substitutes only the Scorpion's authored stats, with `100 / 1.45` base HP, 5 m/s and 10 contact damage. It uses a real accepted arrival, Health, EnemySystem, RunSession, hit events and the Arena drain.

| Reference | Expected | Observed |
|---|---|---|
| A · nonlethal | 69 leaves 31 idle, 1 leaves 30 active, 10 at 1 s leaves 20, heal 60 to 80, survive at 3 | 31 → 30 → 20 → 80, 2 s left at heal, no owner or reward at 3. Back to 29 without a new burst or floor. A final 50 took 29, one ordinary kill, 160 HP credited overall |
| B · hero first | 150 leaves 1, pet cannot steal, heal to 50, hit to 40, alive at 2.999, hero death at 3 | 99 + 0 + 10 credited, 3 accepted hits, 1 hero kill, +4 player HP, 0 XP due, no second death at 3.5 |
| C · pet during protection | 70 leaves 30, pet 100 at 1.25 leaves 1 with 1.75 s left, pet owns death at 3 | 70 + 29 credited, later axe, execution, pet, piercing and poison at the floor gave 0. Even a full heal immediately before expiry preserved one pet kill |
| D · boundary | 30.001 off, 30 and 29.999 on, no refresh, ordinary death after expiry | All three matched. A lethal first hit activated. Full healing and recrossing kept the old deadline. 0.375 HP stayed positive through lethal damage and execution. An unassigned target executed immediately |

### Protected damage ledger

Times in seconds from trigger, except pre-trigger setup. Shield is actual absorption across both pools. Prevented is the otherwise payable HP retained by the floor. B's first 150 contains 50 overkill plus 1 prevented, and its repeat contains 149 overkill plus 1 prevented. Credit is incremental HP eligible for the later Arena drain. Death count is cumulative within each example. H = Friendly, P = Pet, Y = active. Execute requests are shown as the available HP bypassing mitigation.

| Case / time | Source | Raw | After mitigation | Shield | HP lost to hit | Prevented | HP left | Seconds left | Active | Pending | First owner | Credited | Deaths | Kill / reward |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|---|---|---:|---:|---|
| A pre | hero | 69 | 69 | 0 | 69 | 0 | 31 | 0 | no | no | – | 69 | 0 | – |
| A 0 | hero | 1 | 1 | 0 | 1 | 0 | 30 | 3 | Y | no | – | 1 | 0 | – |
| A 1 | hero | 10 | 10 | 0 | 10 | 0 | 20 | 2 | Y | no | – | 10 | 0 | – |
| A 1 | heal +60 | – | – | 0 | 0 | 0 | 80 | 2 | Y | no | – | 0 | 0 | – |
| A 3 | expiry | – | – | 0 | 0 | 0 | 80 | 0 | Y | no | – | 0 | 0 | – |
| A 3 | hero | 51 | 51 | 0 | 51 | 0 | 29 | 0 | Y | no | – | 51 | 0 | – |
| A 3 | hero | 50 | 50 | 0 | 29 | 0 | 0 | 0 | ended | no | – | 29 | 1 | H once |
| B 0 | hero | 150 | 150 | 0 | 99 | 1 | 1 | 3 | Y | yes | H | 99 | 0 | – |
| B 1 | pet | 150 | 150 | 0 | 0 | 1 | 1 | 2 | Y | yes | H | 0 | 0 | – |
| B 2 | heal +49 | – | – | 0 | 0 | 0 | 50 | 1 | Y | yes | H | 0 | 0 | – |
| B 2.5 | hero | 10 | 10 | 0 | 10 | 0 | 40 | .5 | Y | yes | H | 10 | 0 | – |
| B 2.999 | observe | – | – | 0 | 0 | 0 | 40 | .001 | Y | yes | H | 0 | 0 | – |
| B 3 | forced death | – | – | 0 | 0 | 0 | 0 | 0 | ended | spent | H | 0 | 1 | H once, +4 HP |
| C 0 | friendly | 70 | 70 | 0 | 70 | 0 | 30 | 3 | Y | no | – | 70 | 0 | – |
| C 1.25 | pet | 100 | 100 | 0 | 29 | 1 | 1 | 1.75 | Y | yes | P | 29 | 0 | – |
| C 1.25 | piercing | 10000 | 10000 | 0 | 0 | 1 | 1 | 1.75 | Y | yes | P | 0 | 0 | – |
| C 2.999 | execute | all | 1 | 0 | 0 | 1 | 1 | .001 | Y | yes | P | 0 | 0 | – |
| C 2.999 | heal +99 | – | – | 0 | 0 | 0 | 100 | .001 | Y | yes | P | 0 | 0 | – |
| C 3 | forced death | – | – | 0 | 0 | 0 | 0 | 0 | ended | spent | P | 0 | 1 | P once |
| D pre | immune, pierce | 150 | blocked | 0 | 0 | 0 | 100 | 0 | no | no | – | 0 | 0 | – |
| D pre | hero ×0.5 | 20 | 10 | 10 | 0 | 0 | 100 | 0 | no | no | – | 0 | 0 | – |
| D 0 | fractional hit | 99.625 | 99.625 | 0 | 99.625 | 0 | .375 | 3 | Y | no | – | 99.625 | 0 | – |
| D 0 | friendly | 100 | 100 | 0 | 0 | .375 | .375 | 3 | Y | yes | H | 0 | 0 | – |
| E 0 | execute through 50 grant | all | 100 | 0 | 99 | 1 | 1 | 3 | Y | yes | H | 99 | 0 | – |
| E 2.999 | execute after full heal | all | 100 | 0 | 99 | 1 | 1 | .001 | Y | yes | H | 99 | 0 | – |
| E 3 | forced death | – | – | 0 | 0 | 0 | 0 | 0 | ended | spent | H | 0 | 1 | H once |
| F 0 | pet ×0.5 | 300 | 150 | 10 | 99 | 1 | 1 | 3 | Y | yes | P | 99 | 0 | – |
| F 2.875 | after full heal, friendly ×0.5 | 10 | 5 | 0 | 5 | 0 | 95 | .125 | Y | yes | P | 5 | 0 | – |
| F 3 | forced death then execute | – | rejected | 0 | 0 | 0 | 0 | 0 | ended | spent | P | 0 | 1 | P once |

With a 160 opening hit in F, 80 after mitigation spent 10 granted and 70 HP. A heal and 5 further damage left 95. At exactly 3 s the unlatched survivor executed for 95, giving 170 total credit. Forced removal of healed HP in B, C and F never increases score.

### Partition comparison for B

Each schedule stops at the same damage and heal events. The final millisecond is its own step. The 5 ms schedule splits the 499 ms interval at 495 ms. Values below report the measured float remainder at the 2.999 s observation.

| Steps between events | Remaining at 2.999 | HP there | Age at death | Deaths / HP credit / XP |
|---|---:|---:|---:|---|
| 1, 1, .5, .499, .001 s | .0009999275 | 40 | 3 | 1 / 109 / 0 |
| uniform 125 ms plus event tails | .0009999275 | 40 | 3 | 1 / 109 / 0 |
| uniform 5 ms plus event tails | .00100016594 | 40 | 3 | 1 / 109 / 0 |
| uneven 333 ms plus event tails | .0009999275 | 40 | 3 | 1 / 109 / 0 |

### Ownership and reward comparison

| First lethal or disposition | Subsequent work | Result |
|---|---|---|
| Hero | pet, heal, damage | Friendly, one eligible kill and +4 player HP at expiry |
| Pet | axe, execute, hero piercing, poison, full heal | Pet, one eligible kill and no stolen axe effect |
| Poison pulse | repeated lethals and heal | Friendly, one kill and 99 HP credit including initial 70 |
| Guard piercing | same controls | Friendly, one kill and 99 credit |
| True execution | immunity and 50 granted, heal, execute again | Friendly, one kill, 198 credit from two 99 HP losses |
| Axe | more axe hits, other sources | Friendly, one deferred axe callback and one kill. Zero callbacks on competing first owners |
| Priest / Shaman healing | pending at 1 | Priest to 2 at .25 s, Shaman to 11 at 2.625 s. Both died on schedule. Native haste hit the cap |
| Heal without a lethal | recross below the line | no pending kill. Ordinary final lethal pays normally |
| Hunt / Survival survivor | objective wins before deadline | silent retirement, no later payment |

The W16 ruler is already at the level cap. The profile's W16 allocation and measured gain are both **0 XP**. The kill still counts. Earlier positive-share controls check entitlement, including pet ownership. Friendly and pet HP losses feed the existing damage accumulator, with no shield, restored HP, prevention, overkill or forced-death credit. Real loss after a heal is eligible again. The two native supports are controlled summon comparisons. They do not change production role or healer restrictions.

## Attacks, growth and control

Commit samples the current binding once, after normal wave scaling and any attack-specific multiplier. The result is `scaled × (1 + Damage)` only for an active life. The underlying authored and scaled contact stats stay unchanged. Current casts, air paths, timing, projectile velocity, hit areas and prior releases keep their original facts.

| Attack commitment | Ordinary | Committed before, hit after trigger | First committed after trigger | After healing / expiry |
|---|---:|---:|---:|---:|
| W16 Scorpion ruler, authored 10 | 11.5 | 11.5 player HP lost | 14.95 | 14.95 |
| Same with frozen 21% | 11.5 | 11.5 | 13.915 | 13.915 |
| W16 Bullfrog jump, 1.5× | 17.25 | 17.25 if triggered in crouch | 22.425 if triggered before crouch | the crouch commitment survives flight |
| Previously released ranged attacks | original wave value | retained after shooter reuse | no ranged body eligible | shared projectile regression |

Real growth controls use accepted assignments on required Horde ordinals. At 0.25 HP above the line each stayed idle. Damage to the line started 3 s of protection. Base HP is 36 for Frog and Scorpion and 52 for Bullfrog. Regular health factors here are 1.45, 1.75 and 2.00. Values below are rounded for display.

| Wave / seed / ordinal | Enemy | Max / trigger HP | Contact before → committed after | Base → active m/s |
|---|---|---:|---:|---:|
| 16 / 7 / 4 | Frog | 52.2 / 15.66 | 9.2 → 11.96 | 1.25 → 1.575 |
| 16 / 7 / 1 | Scorpion | 52.2 / 15.66 | 9.2 → 11.96 | 2.2 → 2.772 |
| 16 / 7 / 5 | Bullfrog | 75.4 / 22.62 | 11.5 → 14.95 | 1.4 → 1.764 |
| 26 / 2 / 11 | Frog | 63 / 18.9 | 10 → 13 | 1.25 → 1.625 |
| 51 / 2 / 5 | Bullfrog | 104 / 31.2 | 13 → 16.9 | 1.4 → 1.82 |

Direct movement uses the existing CrowdControl source. The positive factor is `min(1.30, wave × (1 + direct + native haste + existing ally bonus))`. Slow applies after the cap. A 20% native haste and 20% slow produced 6.5 then 5.2 on the 5 m/s ruler. Expiring both restored the correct active row. Root, stun and physical knockback still work, and do not pause the clock.

| 5 m/s comparison | Before | Uncapped active | Capped expected | Actual active and after 3 s |
|---|---:|---:|---:|---:|
| 0% control | 5 | 6 | 6 | 6 |
| 5% W16 | 5.25 | 6.30 | 6.30 | 6.30 |
| 10% W26 | 5.50 | 6.60 | 6.50 | 6.50 |
| 15% W51 | 5.75 | 6.90 | 6.50 | 6.50 |

## Admission and replay

`ArenaBalance.Initial()` and the serialized Arena mode enable Armored, Haste, Shielded, Regeneration and Berserker. Commander, Enraged and Explosive remain off. The existing eight IDs, Inspector fields, ModeDefinition conversion, rule validation, effect snapshot and ordinal selector are reused. The new production gate was opened after the controlled combat and rendered checks. W16 starts weight 2, one copy, with equal 100% target weights (200 tickets each) on `enemy.frog`, `enemy.scorpion` and `enemy.bullfrog` only. The 500-ticket Bullfrog control selected Armored at 0 and 299, Berserker at 300 and 499.

The 32 switch masks compared 11 seeds over W1–26 against all-off draws, **9,152 paired plans**. Compositions, accepted rows, objectives, cost, cap, growth and random cursors matched. The unchanged chance / limit bands are W1 0% / 0, W11 10% / 1, W16 15% / 2, W21 20% / 2, W26 25% / 3. W15 and boss waves excluded. Only non-elite required regular bodies qualify. Marked Hunt targets, supports, summons, bosses and other IDs do not qualify. One assignment per body, one offensive slot, no offensive draw on Hazard. Existing exclusions with Commander, Enraged and Explosive and single sustain capacity held. A healer bars Regeneration, while Berserker remains legal. Empty pools, stable ID order, ordinal chance, copy limits and no extra redraw were checked separately. Historical subsets still run with their original enabled effects.

| Natural seed | Wave / objective | Berserker | Other draws on separate bodies |
|---:|---|---|---|
| 2 | 16 Normal | Bullfrog 12 | Armored Bullfrog 15 |
| 1 | 18 Horde | Bullfrog 15 | Regeneration Scorpion 4 |
| 1 | 23 Survival, healer | Scorpion 13 | Armored Bullfrog 12 |
| 2 | 22 Ambush, healer | Frog 15 | Armored Frog 12 |
| 7 | 24 Hunt | Scorpion 21 | Haste Jackal 4 |
| 1 | 27 Normal, healer | Bullfrog 12 | Armored Bullfrog 10 and Haste Frog 16 |
| 1 | 28 Horde | Bullfrog 11 | Shielded Scorpion 1 and Haste Scorpion 7 |

Seed 77 resumed an accepted W16 Normal with zero modifiers. Fresh W17 naturally selected Bullfrog 16. The acknowledged plan was admitted unchanged and an actual piercing lethal left 1 HP and 3 seconds. Original writer, versioned openings and earlier Armored, Haste, Shielded and Regeneration selections replayed under closed gates. Frozen non-default Berserker round-tripped including all five fields. Live repair retained the 0.625 floor, 1.75 deadline and 1.176 movement factor. Restart rebuilt the opening with full HP, no activation, no pending source and the same accepted modifier. The matched 26-tick traces with views absent and all three presentation tiers compared bindings, attacks, movement intents, player HP, deaths, phase, totals, XP and gameplay random cursors.

## Muted Unity review

The contact sheets come from the controlled `play3` run through the game camera and HUD at 720 px height, with the original simulation stamps in [Timing.txt](Timing.txt). The production PlayMode selection repeated the same fixture. All 52 sampled lines matched, including time, position, HP, owner and cue fields. Independently reviewed the production sequences too. Pixels can vary with animation sampling. [Hunt](Hunt.json) and [Frog](Frog.json) use seed 82 W16 with different legal assignments. [Normal](Normal.json) uses seed 2 W16, [Armor](Armor.json) and [Shield](Shield.json) use seed 18 W26. Only accepted assignments were varied from earlier openings. These are controlled reproductions, separate from the natural draws above. Rangers held fire, nearby actors were positioned or stunned for comparisons, and damage was delivered through Core. The presentation was driven by the live rental. The two inset directions emulate landscape left and right in the Editor.

* [Bullfrog timeline](Activation.png) shows full HP, 23.62 idle, 22.62 activation, the burst at 0 / 50 / 150 / 300 / 400 ms, healing, warning, leap, landing, expiry and the second crossing. The initial white hit flash clears to a recognizable green body. White crossed blades with separate guards and hilts stand out on a dark red pin. A continuous soft red halo follows the rig. The outward pointed burst ends at 320 ms. Eight animated red and hot inner flame shapes frame the body during protection. The ground landing area and adjacent player remain visible.
* The full fire sample remains 1 at 2.95 s. At exactly 3 it falls to .65, then .47 at 3.05 and .29 at 3.10, ending at 3.18. This short shrink and fade is visual only. By 3.20 the halo and swords are the only Berserker treatment. Neither healing, a second crossing nor repair replays activation. A death clears all attached geometry immediately.
* [Frog and Scorpion](Combat.png) shows motion, windup and strike, a healing neighbor, protected replacement, lethal first hit, repeated hit at 1, stun, root, knockback, replacement with the same pending owner, slow and healing to 31. [W26 comparisons](Combined.png) show the bolt, plates and bubble beside fire and the separate breaks. The native colors of bystanders stay intact. The neutral pre-trigger body has no swords, fire or halo.
* [Narrow landscape](Layouts1080.png) and [wide landscape](Layouts1600.png) cover 1080×720 and 1600×720, 60/8 and 8/60 side insets, bottom 2.5% and top 1%, English and Pseudo. Hunt diamonds, elite pins, HP, the Haste bolt, swords, lower controls and the danger circle are separable at phone size. Pins can shift sideways in a cluster. The pin graphics remain non-raycast targets. No new text or control was added.
* [Held and resumed](Holds.png) compares .15, 1.50, 2.95 and a pending 1.25 s. [End of life](Lifecycle.png) shows the required Scorpion at 2.95, clear and recovery at 3, acknowledged rest, W17, Hunt retirement with a latch, borrowed ordinary skin, fade completion and fresh admission.

Earlier review found a prominent overlay during close contact, a low bar during the leap and a missing bar after replacement. Moving the glow back, framing the body with split flames and following the animated center on a wounded Berserker corrected these. The bar is seeded from live HP on bind and cleared on pool return. Another early capture sampled the old mesh before the late submission. The capture now waits for simulation and explicitly runs the same LateUpdate submission before reading the frame. Revised images were inspected after these corrections. Very tight overlaps, the short native hit flash and real screen contrast remain device review points.

## Cleanup matrix

| Path | Observed state / check |
|---|---|
| Pause, Skills, tree, suspension, durable save hold and zero delta | frozen session, binding and cue. Same elapsed time at resume, no extra hit or burst |
| Physical loss before activation | release drops the ID. Missing time does not count. Replacement restores current HP and accepted line |
| During protection / latch / heal / near expiry | replacement keeps logical age, grants, direct bonus once and original lethal owner. Repeated repair and stale execute / despawn rejected |
| After unlatched expiry | bonus, halo and swords retained, no fresh protection or burst |
| Ordinary lethal or due death | binding released and cues cleared. A pending last required body stayed alive through 2.95, then one death, one clear at 3, no duplicate |
| Simultaneous last deaths | earlier banked death then due ordinal, two kills and one clear. Same-frame player death kept cleared wave 15 and counted zero clears |
| Hunt success with latch | retirement discards pending payment. Survivor fade has no modifier treatment and frees the ordinary view for reuse |
| Survival timer earlier than expiry | one objective clear with zero survivor kills, registry empty, no later kill after next admission and 4 s |
| Recovery, rest and next wave | no old slots or callbacks. Waited for successor write acknowledgement before leaving sheltered runs |
| Defeat, Finish, End / disposal | pending life retired silently and repeated cleanup safe |
| Retry and interrupted opening | late response controls preserve the new attempt. Replay starts fresh from the accepted opening |
| Scene unload | real unload and recovery teardown coverage, no stale views or pending operation on the next scene |
| Native summon | same physical agent reused during repair, no binding and ordinary speed. Old ID has no effect |
| Ordinary, Armored, Haste, Shielded, Regeneration and fresh Berserker | same Scorpion object after retirement, higher ID, full HP, correct new speed and grant. No swords, flame, pending owner, bonus leak or death past the old deadline |

## Capacity, regressions and scope

`ArenaCues` reads the logical stamp, with no second timer. `ModifierMarker` uses a 46-unit sword pin in the existing placement pass. `ArenaCueBatch` uses the shared ArenaAlpha submission and camera-facing vertex colors without changing a shared material. Maximum extra cost is 24 × 2 halo quads, 8 × 5 fire quads and 8 × 2 burst quads = **104** for the single permitted offensive slot. The existing 152-quad sustain allowance, 18 × 120 body budget and 40 × 16 detached fragments remain available. Total bound **3,056 quads, 12,224 vertices, 6,112 triangles**. The separate HUD swords occupy three bevels of three quads plus two swords of five, **19 UI quads / 76 vertices** before auxiliary indicators. The 18 marker slots and 57 placement rectangles are unchanged. Each generic world slot budgets 80 range quads, 24 for the shell or 12 for wind, and 16 for feedback. The 152 sustain quads cover 96 shell strips, 6 accents and 50 crack segments or the smaller 20-quad Regeneration treatment. Each of the 40 detached slots has 16 quads available for the break or shatter. Even simultaneous range, shell, burst and previous breaks fit while sustain and offense are in use. The fading flames reuse the same 40 quads. Runtime has 40 ordinal entries, 18 living cue slots and 40 detached slots, independent of the current chance band. The 18 combined body / warning / reservation limit, 32 projectiles, physical registry and warning pools are unchanged. Burst geometry is attached and consumes no detached event or new object. There is no separate per-frame allocation or subscription for fire.

Warmed zero-byte checks cover both opening hits, 128 repeated heal / damage / cue iterations including protected execution, 32 measured repairs plus warmup, 22 measured simulation steps plus warmup through attack commitment and both expiry outcomes, and repeated cleanup. The rendered loop repeated release, bind, motor and world / HUD draws 128 times after warmup. The W16 Bullfrog and both W26 comparisons held **10,163 objects / 880 meshes / 154 materials / 478 sampled subscriptions** across their warmed loops in the controlled run. These are process counts for the tested scene and event types. They are not frame-time or whole-game allocation measurements.

Campaign ownership, depth, immediate death, ordinary execution, boss immunity, guard, reflection, poison, pets, player kill healing, grants, Aegis, barrier and projectile tests passed. Armored still breaks once, Haste uses its original speed and control path, Shielded still spends and shatters its own pool and Regeneration keeps its delay, cap, healer and sustain restrictions. No shared hero settings, camera, audio, packages, project settings or saved format changed.

## Check record

The project was closed and unlocked at the start. Used graphics-enabled Windows batch Unity through a temporary copy of `Tools/UnityChecks.cs` with exact method regex support in both launch and result validation, separate logs and XML, and TimeManager restoration. The runner declined one overlapping launch during Editor shutdown. Retried after the lock disappeared. No tracked runner change. Fresh UTC starts, nonzero case lists, counts and full test names were checked against each filter. No skipped or unavailable required cases. The [run record](Filters.txt) gives the individual filters, failures and case counts. Repeated runs overlap and are not additive.

| Scope | Total | Passed | Failed | Inconclusive | Skipped |
|---|---:|---:|---:|---:|---:|
| Controlled combat after corrections | 102 | 102 | 0 | 0 | 0 |
| Controlled camera after corrections | 1 | 1 | 0 | 0 | 0 |
| First production EditMode | 714 | 714 | 0 | 0 | 0 |
| Final production EditMode | 731 | 731 | 0 | 0 | 0 |
| Final production PlayMode | 14 | 14 | 0 | 0 | 0 |

* The first `BerserkerRentals` run waited for a Haste-only travel indicator on a Frog. Checking real displacement fixed the observation. The second run passed. The third includes the bar and post-submission corrections described above.
* `BerserkerGrowthAndControl(26,"frog",1.3f)` and `BerserkerRepairKeepsFrozenFactsAndFirstOwner(True)` initially missed equality at 63 × .30 and 100 × .24. Persisting the resolved comparison line at the same precision as current HP corrected both cases without an epsilon.
* Import, compilation and the Editor logs were checked. No compiler error, compiler warning or unexpected gameplay exception in the final runs. The Editor reported background licensing entitlement lookups during startup and proceeded with the tests. The whitespace gate passed on all 23 changed C# files after formatting two test initializers. Git whitespace checks passed.
* SaveShelter protected the live slots. After the runs, presence and SHA-256 matched the originals. `arena.json` = `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708`, `profile.json` = `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`. Campaign `run.json` was absent before and after.

G3-24 still needs the integrated balance review of a three-second last-target delay, late movement saturation, healing, pressure and combinations. G3-68 still needs device frame time, batching, overdraw, memory, thermal and sustained crowd measurements. No full pressure or balance sweep was run. AR38–40 remains open and G3 approval stays with the owner. The next eligible card is G3-20, awaiting separate instruction.
