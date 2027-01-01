# G3-20 · Commander

1 January 2027 · Windows, Unity 6000.3.23f1, graphics-enabled batch · main `6900b52f` plus G3-20. The initial worktree was clean and unlocked. Phases A and B complete. Dependencies 14 and 16 and the intervening releases were checked against 5e61965b, 58823da2, 2ea472d5, 1a9d507b, d0241f3c and 6900b52f. The CLI showed no running project Editor. [Run record](Filters.txt) and [camera review](Camera.md).

## Authority and timing

[Runtime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) owns the accepted wave and ordinal, frozen boxed effect, current rental ID and live source count. No new collection, subscription, save field or clock. Only the current physical [agent](../../../../Assets/_Project/Core/Ai/EnemyAgent.cs) holds the selected Commander ID and outgoing fraction. CrowdControl owns its movement input. At most 18 live allies scan up to 40 ordinal slots each, skipping empty IDs, self, other effects and dead or unregistered sources. The registry also holds corpses. With zero sources the normal ingest does no scan. Losing the last source reconciles existing recipients immediately.

1. Pause, Skills, tree and suspension hold the ticker. Invalid/zero delta, a stopped session or a durable hold cannot advance simulation. EnterFrame advances eligible combat time, despawns missing appointed bodies, advances own-life healing and resolves due Berserker deaths. A missing source loses authority at return. No attack or movement decision uses the previous pose between this stage and ingestion.
2. EnemySystem.Ingest installs the complete snapshot before reconciling coverage, perception and any hero, pet or enemy attacks. Positions are the last physical facts, including grounded X/Z travel during leaps. SpawnDirector.DistanceSquaredXZ compares squared separation with the squared accepted radius, inclusively. No Y, animation, sight, polling, easing or epsilon. Crossing between two sampled positions has no extra substep. Movement intents change the next reported position. This also applies to knockback.
3. Death through normal damage, poison, execution or a projectile invalidates the source synchronously. A lethal hit reconciles before observers can commit another attack. Genuine deaths still bank once with their original owner and binding before release. Poison and timed control run before behaviour decisions. Native abilities use their own timers. A pending Berserker remains alive through protection. Later hits and a later source death cannot revise an earlier commitment.
4. Behaviours precede projectile impacts. The director admits new arrivals after combat and the objective drain. On bind, wave growth and direct state are installed first. A new source refreshes the group and any new recipient checks current sources before EnemySpawned. This includes finite child admission after the Brood reservation and native summon creation. Warnings and unborn reservations have no live ID. A new body can display coverage immediately and act at the next behaviour opportunity.
5. The living objective path retires survivors. A simultaneous player loss wins. Presentation reads live IDs and Core positions after simulation. The ground contour follows the last ingested position even if a rendered motor has already started its next step. A frozen display never extends a gameplay effect. The next positive step consumes its own delta only.

**Eligibility.** Direct rolls are narrower than recipients. All 17 regular roster entries accepted the boost, including both healers, guarded Mossguard, Glassback, marked Hunt targets, other modifiers and promoted Elites. Elite keeps full Stun and Root and is excluded from light displacement. A hidden or temporarily untargetable living body retains gameplay eligibility. The existing hidden-view gate still protects concealment. Ordinary escorts follow the same living ally rule if appointed or registered as native summons. Finite Scorplings have their own ordinal. Native enemy summons can receive the effect without a logical assignment or XP share. They keep authored scaling and use a neutral wave movement factor with the covering source's accepted cap. Boss waves cannot roll Commander, so native summons were compared in isolation. Unappointed ordinary rentals, bosses, corpses, missing or retired lives, hero, friendly pets and minions are excluded. In isolated multi-source cases one Commander can boost another. Only self is excluded. Lowest covering accepted ordinal supplies **one complete payload**, even across reversed physical IDs. No independent maxima.

## Reference measurements

[Core fixture](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Commander.cs) uses real EnemySystem admission, movement stats, commitment, behaviours, damage and pooled returns. The isolated lane uses free ordinals and a controlled Scorpion with 100 HP, speed 5 and contact 10. Its bodies cannot satisfy objective shares. The opening and objective tests use real saved recipes separately.

| Reference | Expected damage / m/s | Observed |
|---|---|---|
| A · outside → inside → outside → inside → last death | 10/5 → 12.5/5.75 → 10/5 → 12.5/5.75 → 10/5 | 10/5 → 12.5/5.75 → 10/5 → 12.5/5.75 → 10/5 |
| B · 5.999 / 6.000 / 6.001 m | on / on / off | 12.5/5.75, 12.5/5.75, 10/5 |
| C · x = −7 / 0 / 4 / 8 / 15 m | off / A / one / B / off | 10/5, 12.5/5.75, 12.5/5.75, 12.5/5.75, 10/5 |
| Custom · 4 m, +18%, +7% | 11.8/5.35 | 11.8/5.35 even with a stronger second source |

### Membership trace

Seconds rounded for display. Source #2, recipient #1, X/Z in metres. Committed values use the production contact path. The pin column is the live cue sample. [Full boundary trace](Boundary.txt) includes Y = 8, both directions, ±X, ±Z and both diagonal signs, including (3.6,4.8). Each direction measured 6.001 → 6.000 → 5.999 → 6.000 → 6.001.

| t | A ID | R ID | A X/Z | R X/Z | d | A state | R state | Covering | Selected | Move | Damage | m/s | Commit | Pin |
|---:|---:|---:|---|---|---:|---|---|---:|---|---:|---:|---:|---:|---|
| .03125 | 2 | 1 | 0,0 | −7,0 | 7 | live | live | 0 | – | 0 | 0 | 5 | 10 | off |
| .05625 | 2 | 1 | 0,0 | 6.001,0 | 6.001 | live | live | 0 | – | 0 | 0 | 5 | 10 | off |
| .08125 | 2 | 1 | 0,0 | 6,0 | 6 | live | live | 1 | 2 | 15% | 25% | 5.75 | 12.5 | on |
| .10625 | 2 | 1 | 0,0 | 5.999,0 | 5.999 | live | live | 1 | 2 | 15% | 25% | 5.75 | 12.5 | on |
| .15625 | 2 | 1 | 0,0 | 6.001,0 | 6.001 | live | live | 0 | – | 0 | 0 | 5 | 10 | off |
| 1.13125 | 2 | 1 | −3.6006,−4.8008 | −3.6006,−4.8008 | 0 | live | live | 1 | 2 | 15% | 25% | 5.75 | 12.5 | on |
| 1.13225 | 2 | 1 | 14,0 | −3.6006,−4.8008 | 18.2436 | live | live | 0 | – | 0 | 0 | 5 | 10 | off |
| 1.30225 | 2 | 1 | −14,0 | −12,0 | 2 | live | live | 1 | 2 | 15% | 25% | 5.75 | 12.5 | on |
| 1.30225 | 2 | 1 | −14,0 | −12,0 | 2 | dead | live | 0 | – | 0 | 0 | 5 | 10 | off |

### Handoff comparison

A at (0,0), ordinal 39. B at (8,0), ordinal 40. Repeated forwards and backwards, both rental orders, both removal orders, simultaneous movement, both leaving, both dying without a tick, three source and recipient repairs per order, stale IDs rejected. At x = 4 the same recipient pin remains through handoff. A source at 5 m from the other also received exactly one benefit.

| R x / event | Covering | Selected | Damage | m/s | Boost pins |
|---|---:|---|---:|---:|---:|
| −7 | 0 | – | 10 | 5 | 0 |
| 0 | 1 | A | 12.5 | 5.75 | 1 |
| 4 | 2 | A | 12.5 | 5.75 | 1 |
| 8 | 1 | B | 12.5 | 5.75 | 1 |
| 15 | 0 | – | 10 | 5 | 0 |
| 4, A removed | 1 | B | 12.5 | 5.75 | 1 |
| 4, B removed first instead | 1 | A | 12.5 | 5.75 | 1 |
| 4, neither remains | 0 | – | 10 | 5 | 0 |


## Combat comparisons

Outgoing is authored attack × wave factor × (1 + active direct damage fraction + one Commander damage fraction). Wave/depth scaling has already happened exactly once at spawn. The stat itself, recovery, windup and projectile speed stay unchanged. With authored 10, the four real commitment samples ordinary / Commander / active Berserker / both were **12 / 15 / 15.6 / 18.6** at +20% and **13 / 16.25 / 16.9 / 20.15** at +30%. The final combination is isolated from the production selector.

### Commitment and delivery

| Path, +20% wave | At commitment | After commitment | Committed | Received |
|---|---|---|---:|---:|
| Scorpion strip | outside | enter | 12 | 12 |
| Scorpion strip | inside | exit | 15 | 15 |
| Scorpion strip | inside | kill source | 15 | 15 |
| Next Scorpion swing | outside after exit or death | stay out | 12 | 12 |
| Next Scorpion swing | inside after entry | stay in | 15 | 15 |
| Frog bite | inside | kill source | 12 | 12 |
| Bullfrog bite | inside | kill source | 15 | 15 |
| Bullfrog crouch | outside | enter in crouch | 18 | 18 |
| Bullfrog crouch | inside | exit in crouch or lose source in air | 22.5 | 22.5 |
| Panther lane | inside | kill source | 21 | 21 |
| Pitcher | outside | enter, kill source and reuse shooter | 14.4 | 14.4 |
| Pitcher | inside | exit, kill source and reuse shooter | 18 | 18 |
| Jackal, Thorn Pitcher, Twinshot | inside | exit, kill source and reuse shooter | 18 | 18 each |
| Glassback fixed bolt | outside / inside | lose source before firing, reuse shooter | 7.2 / 9 | 7.2 / 9 |

Received values rounded to .001 HP. Chaser snapshots at windup or crouch, Lunger when opening the lane, Bulwark on bash commitment. Spitter snapshots once at release before the fan or delayed second lob. ProjectileSystem consumes the stored amount after shooter death and physical reuse. Glassback caches its already scaled bolt when accepting the blocked hit. The committed shot needs no live source lookup. The regular roster maps to Chaser, Lunger, Bulwark, Spitter and Shaman. The fixed Glassback bolt uses its own authored 6, independent of contact 12. Healers have zero contact. No extra multiplier at the target, no change to guard, reflection, wards, pet/player mitigation, vulnerability, immunity, healing, shields or timers. Campaign's null Arena path keeps its original delivery timing. No future blast or boss-only attack rules were introduced.

### Movement

CrowdControl computes one positive factor from the accepted wave factor times (1 + direct + Commander + native haste), limited to 1.30 here. The strongest slow multiplies afterwards. Independent movement owners remain installed. Replacing the contribution recomputes from inputs even at saturation. Values below are m/s on the 5 m/s ruler. Earlier wave factors are controlled inputs below the W21 direct gate.

| Representative factor | Ordinary actual | Commander before cap | Commander actual | Haste + Commander before cap | Haste + Commander actual | Capped with 20% slow |
|---|---:|---:|---:|---:|---:|---:|
| W1 · 1 | 5 | 5.75 | 5.75 | 6.5 | 6.5 | 5.2 |
| W16 · 1.05 | 5.25 | 6.0375 | 6.0375 | 6.825 | 6.5 | 5.2 |
| W21 · 1.08 | 5.4 | 6.21 | 6.21 | 7.02 | 6.5 | 5.2 |
| W26 · 1.10 | 5.5 | 6.325 | 6.325 | 7.15 | 6.5 | 5.2 |
| W51 · 1.15 | 5.75 | 6.6125 | 6.5 | 7.475 | 6.5 | 5.2 |

### Compatibility matrix

| Ally or source | Observed |
|---|---|
| Armored | 80 incoming at 100 HP cost 60. The permanent break and 40 HP survived repair. The outgoing boost persisted across the break. |
| Haste | +15% independently. Direct-only speed equals the Commander-only column. Wind during motion, no additional wind ownership. |
| Shielded | 40 granted at 100 HP. A 50 hit left 90 HP, zero grant, one shatter. No refill on aura or repair. |
| Regeneration | 50 HP became 52.5 at 2.5 s. Repair kept delay and lifetime facts. No healing from coverage. |
| Berserker | At 30/100, 6.5 m/s covered, 6 after exit. With native haste and 20% slow, 5.2. Lethal pending stayed eligible until genuine death, original owner preserved and no extension beyond 3 s. |
| Shaman and Priest | Compared first heal with and without Commander for both source and ally. Amount unchanged. Shaman haste expired while covered. Removing Commander during native +20% left 6 m/s at neutral wave until expiry. Priest chose the wounded target and HP loss interrupted Mend. |
| Elite, Mossguard, hidden, airborne | Living eligibility independent of targeting and guard. No light promotion. Chaser air travel and Lunger lanes kept their committed movement. |
| Finite children and native summons | Finite parent link and growth separate from boost. Summon has no assignment. A reused Frog summon gained +15%, capped with haste, then retained native +20% alone. |
| Ownership | Hero, pet, poison, guard-piercing and execute lethals each produced one death with the real owner. A simultaneous recipient death produced the second. Aura edges never call damage, healing, XP or settlement. |
| Campaign | Shared EnemySystem depth, unbound behaviour, contact, projectile, reflection, control, native abilities, player and pet mitigation/ownership cases selected in the run record. No changes to Campaign rules or saves. |

## Production and replay

After controlled combat and camera checks, enabled only the existing `modifier.commander` row in [Initial](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) and [Arena.asset](../../../../Assets/_Project/Data/Modes/Arena.asset). ModeDefinition converts the existing 6/25/15 author values to 6/.25/.15. The Inspector and validation follow the vetted gate. W21, weight 1, limit one, 100 tickets each for `enemy.frog` and `enemy.bullfrog`. Exclude Scorpion and all other IDs, Elite, marked, support, summon, child and boss-wave rolls. All living eligible allies may receive it. Offense limit one with Berserker and Enraged, excluded on Hazard and separated from Explosive. One sustain, Regeneration barred with either healer. One direct assignment per body. The six enabled IDs are Armored, Haste, Shielded, Regeneration, Berserker and Commander. Enraged and Explosive remain closed.

[Composer](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) compared 64 masks × 11 seeds × 26 waves = **18,304 paired plans** with all-off controls. Seeds 1, 7, 18, 38, 306, 2, 3, 4, 34, 52 and 269. Each mask reached exactly its enabled set. Ordered arrivals, price, objective, cap, growth and random cursors matched. The unchanged band chance/limit pairs are 0/0, 10%/1, 15%/2, 20%/2 and 25%/3. No redraw on an empty pool. With Armored and Commander only, first-ordinal W21 Bullfrog MODW tickets 0/299/300/399 from seeds 422/996/2/114 selected Armored/Armored/Commander/Commander. W20 rejected.

| Natural seed | Wave | Objective | Accepted direct ordinals |
|---:|---:|---|---|
| 306 | 21 | Ambush | Jackal Haste 4, Frog Commander 5 |
| 20 | 21 | Ambush | Bullfrog Commander 15 |
| 7 | 23 | Survival | Jackal Haste 6, Bullfrog Commander 17 |
| 1 | 27 | Normal, healer present | Bullfrog Commander 10, Bullfrog Armored 12, Frog Haste 16 |
| 3 | 27 | Normal, healer present | Frog Commander 9, Frog Shielded 13, Frog Haste 23 |
| 16 | 26 | Horde | Frog Commander 11, Scorpion Regeneration 13, Frog Haste 17 |

Seed 5 replayed a controlled historical zero-assignment W21 Normal, drew W22 Bullfrog Commander 20, retained the same plan through rest acknowledgment and admission and bound the same payload. Legacy G2 and existing dormant, Armored, Haste, Shielded, Regeneration and Berserker cases retained their original openings. [G3-14 Hunt](../14/Hunt.json) carries a 5 m Commander. No old fixture edited. No new schema, migration, mid-fight state or spatial serialization.

The five new JSON files are **controlled** valid W26 openings from real draws with separate accepted assignments. [Hunt](Hunt.json) uses Haste 4, Armored 8 and Commander 10. [Shield](Shield.json) has Haste 4, Commander 8 and Shielded 10. [Custom](Custom.json) has Commander 8 with 4 m, +18% and +7%. [Normal](Normal.json) and [Survival](Survival.json) use ordinals 9 and 5. Closed gates, changed live settings and interrupted replay retained resolved payloads and cursors. Reopening restored the original HP and rebuilt coverage from new live positions.


## Cleanup and lifecycle

| Edge | Observed result |
|---|---|
| Out of range or same-step handoff | No damage, event, owner, XP or lifetime change. Last loss removes both contributions. A remaining covering ID replaces the previous one in the same pass. |
| Source or recipient death | Dead source immediately excluded. Genuine kill and pending shot preserved. Dead recipient releases physical state. Subsequent reuse starts clean. Poison killed the source before the covered Panther's next movement decision. |
| Missing source | Old ID fails lookup. The accepted ordinal keeps its own combat state. Rebinding publishes its new range from its new position. No coverage while parked. |
| Missing recipient | New ID reevaluated before spawn notification. HP, broken armor, spent shield, regeneration schedule and direct modifier retained independently. A later bind inside restores just the spatial effect. |
| Stale operations and swaps | Rejected late return and old cue bind. Same physical agent tested as Commander → Haste, Shielded → Commander and regular → summon. No transferred boost or grant. |
| Paused outside, on boundary, inside, in overlap or during windup | Menu, Skills, tree, suspension and durable save hold preserved the clock and sampled cue. First resumed step +.05 s. Zero delta owned by the shared ticker. |
| Last required death | +1 kill and one clear. Live cues empty in recovery. Acknowledged successor opening and clean W27. Simultaneous player lethal kept the kill and resolved defeat with zero clears. |
| Hunt and Survival success | Surviving bodies retire without a kill. Live cues drop before the independent survivor fade. Ordinary reuse during fade has no pennant, range or boost. |
| Death, Finish, Retry, End and unload | Terminal paths and double End released registry state. Menu, late acknowledgments, new attempt and recovery unload cases cover surrounding scene transitions. The saved opening was also replayed after interruption for each Core exit case. |
| Campaign and disposal | Clearing the registry drains physical ownership even during partial teardown. No extra event subscription. Closed Arena and ordinary Campaign sessions have no live source table to sample. |

## Fixed costs and parity

The 64-slot physical registry and snapshot include space for returning bodies. Arena continues to limit combined live, warning and reserved bodies to 18. The 40 accepted ordinal records are reused. One integer counts bound Commanders. No per-pair history. There is one selected ID and damage field per pooled agent, with movement in the existing control channel. The body pool test measured 17 recipients with one source and all 18 covered with two close, reciprocally eligible sources. The other 16 bodies received one boost each. Boss exclusion was exercised before filling the pool. Repeated handoff and empty-scene checks cover return to zero.

- [Marker](../../../../Assets/_Project/Game/Presentation/ModifierMarker.cs) geometry uses 12 quads per flag and 4 per boost. One flag and 17 boosts cost 80 UI quads. Two flags and 18 boosts cost 96. A boosted direct pin combines both in one slot. Even a synthetic 18 flags plus 18 boosts would use 288 UI quads across 18 graphics. Swords cost 19 plus 4 if covered. Existing shield, bolt, plus and synthetic stack marks retain their geometry. The 57 placement rectangles cover player, two Hunt indicators and 18 each for bodies, bars including Elite badges, and pins. Two Elites in Hunt. No new canvas or pooled object.
- [World batch](../../../../Assets/_Project/Game/Views/ArenaCueBatch.cs) uses 40 double dashes per source, 80 quads for one and 160 for two. The existing limit covers 18 × (80 range + 24 shell or 12 wind + 16 feedback), 40 × 16 detached break or shatter fragments, 152 sustain quads for Shielded or the smaller Regeneration effect and 104 for Berserker halo, fire and burst. Total **3,056 quads / 12,224 vertices / 18,336 indices**. The protected allowances cover more than a legal selection. No extra detached range or flag. The independent survivor fade pool, 32 projectiles and motion buffers are unchanged.
- Core zero managed bytes after warmup over 128 admission, overlap, two commitment, read, repair, handoff, exit and reuse iterations. Separate measured triple lethal and cue clear, plus 32 admission and live survivor retirement cycles. No subscription or collection growth required. Rendering is measured separately below.
- Equal fixed-input traces with presentation absent and Low, Mid and High target settings and zero, one, two or three samples per step. Compared time, positions via movement intents, source choice, speed, committed attacks, real player damage, death bindings, totals, remaining enemies, XP and all random cursors across overlap, replacement and simultaneous source removal. A second trace used the legal seed 16 Horde, including both direct recipients, a missing source and repair, regeneration, lethal damage and departure. W26 speed factors 1.265 and 1.30. Both traces retained the same outcomes. This exercises the presentation interface with fixed input timing. Device frame pacing is deferred.


The 128 warmed view cycles released and rebound a real Commander, moved its motor, sampled its allies and submitted the world mesh and placed the HUD graphics. AllocationAssert.None passed. Before and after were **10,356 GameObjects, 911 meshes, 154 materials and 478 subscriptions** across the sampled event types. These are scene counts for the measured loop. Rebuilding the test harness, capturing JPEGs, logging and Editor asset imports are outside the allocation windows.

## Verification record

[Filters, UTC run boundaries, failures and selected cases](Filters.txt). Fresh XML checked against each submission time and regex. Counts below are total / passed / failed / inconclusive. Zero skipped. The shared damage, movement and physical lifecycle changes justified coverage of native attacks and support, guards and mitigation, Campaign, player and pet paths, grants, statuses, projectiles, content and Inspector validation, Arena draw, replay, disk, settlement, spawns, rendering, health bars and views. PlayMode covered actual menu transitions, clocks, unloading, objective edges, mixed crowds, all six modifier rentals and compatibility with the generic stress fixture.

| Scope | Results and corrections |
|---|---|
| Controlled openings | fixture 3/1/2/0. Normal and Survival lacked an eligible early Frog in the restricted search. Use either approved species in the first ten arrivals. fixtures 3/3/0/0. |
| Controlled combat | core1 15/15/0/0. core2 67/65/2/0. Corrected the Elite expectation to existing Stun and Root behaviour and placed Thorn Pitcher at 12 m to avoid retreat. core3 152/152/0/0 before activation. |
| Controlled camera | phone1 and phone2 each 1/0/1/0. Separated the Shielded Frog and held the Bullfrog at leap distance through approach. Waited for the actual Survival timer with a frame bound. Improved symbol separation and sampled after initial layout. phone3 1/1/0/0 before activation. |
| Production EditMode | e1 814/812/2/0. Two older Armored and Haste subsets unintentionally included the new sixth modifier. Explicitly disabled later rows in those historical controls and kept the assertions. e2 61/61/0/0 reran both, related draw cases and Commander tests including three additional coverage cases. **817 distinct cases passed** using the last result for each name. |
| Production PlayMode | p1 16/15/1/0. The added live shot comparison allowed the Jackal to leave coverage before release. Placed it at 12 m with the source in range. phone4 and phone5 each 1/1/0/0 including a clearer sightline and post-death flight check. **16 distinct cases passed** using the last result for each name. |

Unity imported and compiled the changed scripts and mode. No C# diagnostics or unexpected gameplay exceptions in the production logs. Editor startup also reported token and entitlement lookups, a D3D12 info queue query failure and an undersized upload buffer message. Graphics, tests and captures completed. The C# whitespace gate and Git whitespace checks passed.

Save work used temporary directories and PlayMode SaveShelter. Waited for acknowledged writes before unloading. The Campaign checkpoint created inside the shelter matched byte-for-byte on every reopen. Original and final SHA-256 values matched. No original or final run.json and no remaining shelter.

| File | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

## Remaining work

G3-24 owns encounter balance, especially coverage uptime in dense groups, burst pressure with several ranged recipients, healer protection, Haste saturation and time to remove a late-wave source. G3-68 owns device frame times, sustained allocations, pool pressure, UI rebuild cost, overdraw and thermal behaviour. Neither sweep ran here. AR38–40 and G3 approval remain open. Next eligible card G3-21 awaits instruction.
