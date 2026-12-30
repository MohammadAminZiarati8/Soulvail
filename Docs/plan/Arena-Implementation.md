# Arena implementation plan

**29 December 2026 · main at `90254501` plus the AR38–40 candidate · 28 of 30 tasks complete.** The owner approved [AR01](Arena-AR01-Verification.md), [AR02](Arena-AR02-Verification.md) and [AR03](Arena-AR03-Verification.md). [AR04](Arena-AR04-Verification.md), [AR05](Arena-AR05-Verification.md), [AR06](Arena-AR06-Verification.md), [AR07–08](Arena-AR07-08-Verification.md), [AR09](Arena-AR09-Verification.md), [AR10–11](Arena-AR10-11-Verification.md), [AR12](Arena-AR12-Verification.md), [AR13](Arena-AR13-Verification.md), [AR14](Arena-AR14-Verification.md), [AR15–16](Arena-AR15-16-Verification.md), [AR17](Arena-AR17-Verification.md), [AR18](Arena-AR18-Verification.md), [AR19–20](Arena-AR19-20-Verification.md), [AR21–22](Arena-AR21-22-Verification.md), [AR23](Arena-AR23-Verification.md), [AR24–25](Arena-AR24-25-Verification.md), [AR26](Arena-AR26-Verification.md), [AR27](Arena-AR27-Verification.md), [AR28–29](Arena-AR28-29-Verification.md), [AR30](Arena-AR30-Verification.md), [AR31–32](Arena-AR31-32-Verification.md), [AR33–34](Arena-AR33-34-Verification.md), [AR35](Arena-AR35-Verification.md), [AR36](Arena-AR36-Verification.md) and [AR37](Arena-AR37-Verification.md) are verified for engineering. Arena is confirmed for the initial release. Keep Dervish at its current baseline. Nothing here opens B07b or any other Dervish work.

[Decisions](#decisions) · [Floor](#floor) · [Encounters](#encounters) · [Progression and economy](#progression-and-economy) · [Runtime](#runtime) · [Persistence](#persistence) · [Temporary UI](#temporary-ui) · [Execution](#execution) · [Tasks](#tasks) · [Verification matrix](#verification-matrix)

## Decisions

The current working copies of [Game Design sections 4.5–4.7](../GameDesign.md#45-modes) and [Arena design](Arena-Design.md) govern the feature. Retain the owner's session instructions, including low-cost UI and separate cloud development. Use the existing [Dervish plan](Dervish-Implementation.md) for the standard of evidence only. The older [campaign blueprint](../../.amh/blueprint/blueprint.md) describes the shared surfaces. The new mode extends its scope.

| Standing | What to build or test |
|---|---|
| Approved for launch | Campaign teaches and unlocks. Arena is a free, unlimited, offline, endless alternative for farming, experimenting and chasing records. Defeat Jungle's first boss at stage 5 once to open it permanently. No energy, tickets, daily gates, revives or Campaign progress from Arena. |
| Approved for a run | Choose any owned hero. Start at wave 1, level 1. One dedicated environment, both campaign rosters, nine wave types, warnings, automatic rests, a compatible random boss every fifth wave, later pairs, continued pressure after level 30. Use the existing trees, faster XP, path at 11, 29 points, no Overflow, HP carry and limited recovery after boss waves. |
| Approved for progress | Independent Campaign Continue and Arena Resume. Preserve original builds and loadouts. Highest wave reached per hero and overall. Results, Retry, Home, increasing capped rates for clears and boss kills, equal treatment on death and voluntary finish. [Optional doubling](../GameDesign.md#launch-monetization) once per attempt with no separate bonus ceiling. |
| Proposed for playtesting | Numerical values outside approved gates, caps, cadence and G2 decisions. Also rest actions, checkpoint replay semantics, encounter rules, instrumentation and acceptance targets. These are first experiments. Record approved revisions without moving the fixed requirements. |
| Separate releases or workstreams | [Cloud recovery](../GameDesign.md#47-offline-and-cloud-saves) remains a 1.0 requirement. Ads, purchases, Relic systems, Campaign economy changes and cloud integration each have their own delivery dependencies. [Progression ideas](Progression-Ideas.md) confer no approval. No hero changes, new skill ranks or monetization SDK here. |

**Product reviews.** Discuss these choices with the owner in Persian. Keep evidence and instructions in English. A review covers the stated player experience. Routine implementation and testing choices stay with engineering.

**G3 planning follow-up · 31 December 2026.** The [six owner decisions](Arena-G3-Decisions.md) govern the [phased G3 improvements checklist](Arena-G3-Improvements.md). Use that checklist within AR38–40 for task order, tuning, verification and progress. Existing tables remain the comparison baseline. Implementation awaits explicit instruction. AR38–40 engineering acceptance and owner G3 approval remain open.

| Gate | Recommendation and evidence for the owner | Stops |
|---|---|---|
| G0 · Plan | Owner approved AR01 through AR03, accepted AR12 through AR15–16 and authorized opening replay in AR17. Later tasks require separate authorization. Replaying a wave permits another attempt after interruption. A mid-fight restore would require a different save contract. | Phase 3 implementation complete |
| G1 · First playable | **Owner-approved on 26 December 2026.** The owner played the sheltered loop on Ranger, Beastmaster and Dervish and accepted the gameplay for continued development. | AR17 and AR18 verified. G2 and environment direction were approved separately. |
| G2 · Roster and fairness | **Owner-approved on 28 December 2026.** See [the decision](#approved-g2-roster-and-fairness). | Existing roster, pair frequency and tuning retained |
| G3 · Playtest | **Pending owner review.** Use the [playtest protocol](Arena-AR38-40-Verification.md#owner-protocol-for-g3) to compare short and long runs, build timing, healing, dominant strategies, farm rates and restart time. Agree the desired pressure and provisional payout curve. Defer final economy prices until Relics can be measured. | Balance sign-off |
| G4 · Acceptance | After AR41–42, inspect player journeys, device evidence and open limitations. Record the owner's acceptance separately from automation and from other 1.0 dependencies. | Claiming Arena complete |

### Approved G2 roster and fairness

The owner approved all recommendations from [the paired review](Arena-AR28-29-Verification.md). Keep the 17 regular enemies with their existing eligibility waves, Elite restrictions, summon ownership and encounter composition rules.

- Jungle includes Frog, Pitcher, Bullfrog, Panther, Thorn Pitcher, Mossguard and Moss Shaman.
- Sunscar includes Sand Scorpion, Bombardier Beetle, Jackal Slinger, Jackal Priest, Brood Scorpion, Hooktail Scorpion, Glassback Beetle, Sidewinder Viper, Crosswind Viper and Twinshot Bombardier.
- The G2 build uses only Old Croaker and The Duneclaw in solo rotation from wave 5. See the [expanded roster decision](#boss-compatibility) for the planned additions. Ordinary Sunscar enemies and The Duneclaw may appear before the first Campaign visit to Sunscar. The Apex and Buried King stay Campaign-exclusive to protect the final reveals.
- Only Old Croaker + The Duneclaw may pair, with both spawn assignments. Draw 40% of eligible boss slots from wave 20, never consecutive pairs. Each keeps 70% solo HP and receives no additional damage multiplier. Keep 1.25 seconds from major impact to next major commitment while both live and retain the existing paired Croaker warning duration.
- Keep two temporary Duneclaw slabs and three native Scorplings. No external support groups or additional Hazard during Double Boss. Apply one capped 15% heal after a successful boss wave and six seconds of rest.
- Keep current hero and boss balance. Ranger's longer paired fight and the large differences in damage by kill order remain observations for a future balance review.

## Floor

**Owner approval · 28 December 2026.** The Bell Above the Clouds (ناقوس ابرها) is the production direction. A suspended slate sanctuary has an ivory winged bell to the north, twin wings east, low carved feathers south and three wind banners west. This supersedes the December 23 deferral and the combined biome suggestion in the design notes. Keep the AR09 floor identity, geometry and camera.

| Element | Proposed gameplay geometry and later verification |
|---|---|
| Coordinates | Flat XZ floor, ground Y = 0, centre (0,0), legal outer bounds ±18 m. Use a collision margin for actor radii. Start at (0,−6) facing north on wave 1 only. Fit a clear central 16 × 16 m area and a continuous traversable ring from roughly 12 to 16 m along each side. Bevel only the visual corners. Test actual walkable widths at the four turns. |
| Orientation | Check that players can distinguish the four approaches. Keep the playable footprint clear. Verify camera coverage to the furthest visible corner on wide screens and unobstructed views along the foreground. |
| Entries | Four sectors, three markers per edge. Place them at ±16 on the fixed axis with offsets −9, 0, +9 along the edge. Reserve the middle and two tested interior pads around (−6,0) and (+6,0) for boss arrangements. These are candidates subject to clearance. Preserve a safe flank. No portal, gate passage, room swap or camera cut. |
| Movement and sensing | Use a single `ArenaView` in `ArenaPool` with `PlayBounds`, `PlayerStart`, `SpawnPoints` and a baked `NavMeshSurface`. Closed perimeter colliders stop movement, rolls, glides, pushes and projectiles as appropriate. No base cover or decorative collision inside. Test focus, return arcs, pets, line of sight, long dashes and path recovery from every marker. Keep `FollowCamera` and landscape controls unchanged. |
| Special layouts | Duneclaw needs two legible, flat, non-blocking slabs. Validate placements against bounds and both bodies. Stone-dependent bosses require their own tested removable cover, sight lines, attack probes, agent routing and complete cleanup. Enable none of those fights on the bare layout. Never place solid scenery under a unit. No permanent cover unless the owner reopens the floor design. |
| Environment | Use a dedicated prefab with its own GUID. Keep campaign assets and metadata intact. Use dedicated slate, ivory limestone, navy cloth and neutral metal above layered clouds. Confirm scale, rights, mesh reuse and batching during environment production. |
| Phone read | Check all edges, max crowd, friendly trails, paired phases, bright display, muted sound and both orientations. Reserve red-orange for hostile danger, cyan for friendly/health, gold for rewards and violet for existing corruption. Use shape and motion as well as hue. No emissive floor, realtime shadows, expensive particles or camera changes. Follow [art](../GameDesign.md#171-art) and [colour](../GameDesign.md#164-color-language-p1). |

Distances, marker spacing, collision layers and navigation remain engineering and playtest decisions. No concept or production art is needed for the gameplay prototype.

## Encounters

### Drawing a wave

An Arena wave is one scored objective. A group is one set of arrivals inside it. Descent's stage and sub-wave counts have different meanings. Generate only the next plan in fixed storage. Select by stable content order with a named Spawn stream. Persist the resolved plan, recent history and positions after drawing. Neither time on the menu nor device tier enters the draw.

1. Reserve multiples of five for bosses. In each other four-wave block sample eligible cards without replacement using integral weights. For waves 1–4 use Normal, Normal or Horde, Normal or Ambush, then a different approach with ranged pressure. Guarantee at least one group from each campaign by wave 4. Introduce a mechanic alone before combining it.
2. Starting at 6, require at least three distinct types per block and one change of objective across two blocks. Require both places within a block. Forbid adjacent identical cards, leading role plus edge, or exact group templates from the previous two waves when alternatives exist. Save bag state and the last two signatures. Boss draws have their own history.
3. Filter templates for teaching order, terrain, maximum simultaneous threat, summons, target availability, exit lanes and duration. Draw a legal opening, then fill groups from cheapest valid additions within budget. Spend 90–100% where possible. Underfill by less than the cheapest legal unit when discrete costs require it. Track actual cost. No unbounded rejection loops.
4. Use at most eight trial recipes, then a prevalidated alternative in the same objective and band. Relax recency before variety. Safety, cap, target count and boss cadence are hard constraints. Fail validation at author time if no safe fallback exists. Log seed, wave, rejection and fallback in development builds. A boss fallback is an eligible solo. A fallback alone cannot pass Double Boss acceptance.

| Type | Weight from wave 6 when eligible | First test and completion |
|---|---:|---|
| Normal | 4 | From 1. Mixed frontline and backline. Defeat all required planned bodies and finite mandatory children after the final group. |
| Horde | 3 | From 2. At least 75% low-cost melee, 2–4 pulses. Clear all required groups. Avoid a wall of simultaneous lunges. |
| Elite | 2 | From 6. One highlighted advanced unit, later two at most, with cheaper escorts. Clear the group. Never multiply a boss or a child. |
| Survival | 2 | From 7. Stay alive for 25 s, then 30 or 35 deeper. Schedule bounded pulses independent of kills. Cancel the tail at zero. No wait-for-clear or infinite spawner. |
| Hunt | 2 | From 8. Mark 1, later 2 non-summoned targets before entry and keep markers on screen or at its edge. Kill all marked targets. Unmarked escorts cannot hold the wave open. |
| Ambush | 2 | From 3. Two then three distinct signalled flanks at least 2 s apart. Clear every required group. Never close the only exit. |
| Hazard | 2 | From 11. Clear a reduced group during telegraphed ground strikes. Charge the hazard against threat. No boss overlap. |
| Boss | Reserved | Every fifth. Kill the appointed boss. Support is optional pressure. Cancel it on victory. |
| Double Boss | Reserved | Test from 20, at most every other boss wave. Two living, different, independently targetable bosses. Both must die in the same playthrough of the wave. |

**G3 feedback 6 · Presentation approved on 31 December 2026. Implementation on hold at the owner's request.** Keep the existing wave completion rules. Show the objective more clearly at the start of each wave and make Hunt markers more prominent. Briefly display `HUNT COMPLETE` or `SURVIVAL COMPLETE` when the corresponding objective succeeds. Fade out remaining enemies as the wave ends.

**Open observation.** The owner saw living enemies disappear after a kill and the wave advance. [ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) ends Hunt on the last marked kill, Survival at timeout and boss waves on the last appointed boss kill. [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) then retires the remaining enemies. The reported wave type is unknown. A clear while a required enemy is still alive would violate [objective accounting](../../Assets/_Project/Core/Run/ArenaScore.cs).

**Accounting.** Use logical wave, group and spawn ordinals bound to live agent IDs. Pending reinforcements, warned bodies and living required units all count. A corpse, a cancelled warning or a despawn cannot satisfy a kill. Track finite required splits explicitly. Repeatable summons never become blockers. For a lost required unit, repair a placement using the same ordinal, full warning and remaining entitlement. Validate against softlocks, repeated repairs and invulnerable targets.

### Pressure and placement

Use the shipped `EnemySpec.ThreatCost` as a starting currency. Frog and Sand Scorpion cost 4, Bullfrog 6, Pitcher, Beetle and Jackal 7, Panther 9, Thorn Pitcher 10, Mossguard 14 and Shaman or Jackal Priest 16. Verify against the mode and catalog, exclude prototypes and summon-only entries. A boss's authored cost alone cannot price its encounter. Budget its support separately.

| Waves | Total regular budget per wave | Simultaneous bodies including claims and adds | Groups and Elite share of regular bodies | HP / outgoing damage ceilings relative to authored base |
|---|---:|---:|---|---|
| 1–4 | 20, 27, 35, 44 | 6–8 | 1–2, 0% | 1.00 / 1.00 |
| 6–9 | 52, 60, 68, 76 | 9–11 | 2–3, aim 5–10% | 1.08 / 1.04 |
| 11–14 | 84, 92, 100, 108 | 12 | 2–3, 10–15% | 1.16 / 1.08 |
| 16–19 | 116, 124, 132, 140 | 14 | 3–4, 12–18% | 1.24 / 1.12 |
| 21–24 | 148, 154, 160, 166 | 16 | 3–4, 15–20% | 1.30 / 1.16 |
| 26+ | Start 172, add 6 per five-wave block to 202 | 18 | 3–5, 15–25% | 1.35 / 1.20 |

- For waves 26+ use the same total for the four regular slots in a block and vary composition. Interpolate earlier multipliers by band. Keep movement and tell speeds at authored values. Use the same 18-body ceiling on all phones initially, below mid/high capacity. Reserve a boss, second boss, outstanding warnings and worst-case adds before buying escorts. Replace excess quantity with compatible quality at planning time. Never delete paid-for threat on slow phones.
- Start Elites as Arena-only per-spawn variants of non-light, non-boss bodies, starting with Bullfrog and Mossguard. Panther is light and ineligible. Charge ceil(1.6 × cost). Test ×1.2 HP within a combined 1.5 ceiling and a distinctly marked escort formation. Keep damage inside the band. Hard limit two living Elites, one support caster, two simultaneous area controllers and three ranged attackers. Share is a block target, subject to safety. Verify urgent target scoring, immunity and badges. All current enemy assets inspected have `_isElite: 0`. A type label alone would produce an empty pool.
- For pressure, combine an aimed shooter with staggered melee, a guard with an exposed supporter, or a marked target with a flanker. Avoid two healers, chained body blocks, simultaneous predicted landings and an unbroken firing line. No add loops. Use angle changes against passive circling. Preserve a stop-and-fire window for Ranger and a return line for Beastmaster.
- First regular group starts warning at combat entry. Following groups become eligible at 45% of previous required bodies remaining or the scheduled gap, whichever comes first, after a minimum 3 s. Schedule 8 s through W4, 9–10 s on W6–9, then 7–10 s. Expanded Horde and fallback use the lower end of their band. Respect cap and threat windows even when overdue. Survival uses fixed times (0, 8, 16, optionally 24 s with at least 4 s left). No more than five groups, eight bodies per pulse and 40 planned bodies. Keep the final chase short by preferring reachable flanks.
- Preview sectors during rest. At release, use a minimum 1.0 s exact marker, 1.4 s for bosses, 2.5 s between regular warnings and bodies on W2–4 and 0.35 s elsewhere. Check traversability, approach route, line of fire, actor radii, hero distance ≥6 m, mutual spacing ≥2 m and enough time to walk clear. Hold one flank open. If occupied at materialization, cancel the marker, reselect within sector, then a safe alternate edge and warn again. After 2 s blocked, scan all validated pads in stable order. Never force-spawn. Instrument stalls over 3 s. Test camping, body shielding and sprinting into markers.
- Hazard prototype uses a cracked strip of paving, 2.5 × 10 m, warning 1.5 s, one impact for 8 base damage, 0.5 s fade, at least 6 s between impacts, maximum four. Reserve 15% of budget. No homing after lock. Verify a walkable escape with the slowest current hero without a movement skill, including simultaneous shots. Use existing damage, shield, dodge and invulnerability rules. Cancel on completion. Avoid colour-only cues.
- After 30, raise overlap by staging compatible roles earlier, rotate approach patterns and alternate Hunt, movement and survival demands. Introduce one new interaction at a time. At ceilings keep rotating tested combinations and recovery windows. Do not promise infinite numeric growth. Track plateau, stalemates and repetitive draws through wave 100+. No enrage timer on clear waves.

### Boss compatibility

**G3 feedback 5 · Roster approved on 30 December 2026.** The owner approved all ten non-final Campaign bosses for Arena, subject to the compatibility checks below. The Apex and Buried King remain exclusive to Campaign. Only Old Croaker and Duneclaw are currently enabled. G3 sign-off remains pending.

**G3 feedback 5.1 · Solo rotation approved on 30 December 2026, pending implementation.** Each row expands the pool for the rest of the run. Expose each boss's enabled flag, first eligible wave and selection weight in the Unity Inspector.

| First eligible wave | Bosses joining the solo pool | Total when all are enabled |
|---|---|---:|
| 5 | Old Croaker, Duneclaw, Mother Pitcher, Shardback | 4 |
| 10 | Mossguard Warlord, Hierophant | 6 |
| 15 | Thornheart, Sundial Colossus | 8 |
| 20 | Gravemaw, Carrion Matriarch | 10 |

Draw randomly without replacement among eligible solo bosses, using the configured weights. Add newly eligible bosses to the current cycle without bringing back previous draws. Once every eligible boss has appeared, start a fresh random cycle. Exclude the last solo of the previous cycle from the first draw when another eligible boss is available. If only one solo is safe, repeat it and record the coverage gap. Preserve the cycle and the accepted encounter across Arena Resume.

**G3 feedback 5.2 · Pair shortlist approved on 31 December 2026.** The owner approved [12 of the 45 pairs](Arena-Boss-Pair-Review.md#what-to-test-first) for Unity testing. Recheck Old Croaker + Duneclaw, the only enabled pair. Add each of the 11 new candidates to the rotation once it passes its own compatibility checks. Keep the other 33 deferred. Implementation and Unity verification are pending.

**G3 feedback 5.3 · Pair rotation approved on 31 December 2026, pending implementation.** From wave 20, give each eligible boss wave a 40% chance of a pair. Always follow a pair with a solo boss. Expose each verified pair's enabled flag, first eligible wave and relative selection weight in the Unity Inspector. Draw from eligible pairs by weight without replacement until each has appeared. Swapping the two starting positions counts as the same pair.

Prefer bosses absent from the previous boss fight whenever the remaining choices allow it, including the solo after a pair. Carry this preference across cycle boundaries. If every remaining pair shares a boss with the previous fight, allow the overlap to finish the cycle. Use a solo when no verified pair is eligible. Preserve the pair cycle and accepted draw across Arena Resume.

**G2 baseline.** The current build rotates the two verified solos, avoids members of the previous fight where possible and starts without HP growth on bosses. Tune time spent vulnerable and reduce escort pressure first. For a pair use 70% of each solo's HP, no bonus damage and both normal phase sequences. Require two solo options before production acceptance.

| Candidate | Eligibility recommendation | Specific evidence before enablement |
|---|---|---|
| Old Croaker | First solo, from 5 | Hop and lash warnings, landings near the perimeter, viable firing and recovery windows. |
| Duneclaw | Verified second solo from 5 | Two visible, reachable slabs, sweep and slam, extended pin, three Scorplings, phase transitions and removal. |
| Mother Pitcher, Mossguard Warlord, Gravemaw | Hold pending layout review | Respect Mother stones, Warlord charge breaks and four ruins for Gravemaw. Verify each cover query and escape route separately. |
| Thornheart, Shardback | Hold | Centre roots and closing ring, or pillars, shard probes and recovery. No temporary walls left in later waves. |
| Hierophant, Sundial Colossus, Carrion Matriarch | Hold | Seals and wards, rotating lanes, brood ownership and floor visibility require individual validation. Avoid simultaneous terrain control. |
| Apex, Buried King | Campaign only, approved | Preserve final reveals. No prototype or automatic fallback into this pool. |
| Croaker + Duneclaw | [Verified pair](Arena-AR28-29-Verification.md) from 20, approved | Both assignments, two slabs, three native Scorplings, no external support, extra Hazard or cover. Both kill orders passed with movement unavailable for all three heroes. All other combinations remain excluded. |

At wave 15 allow one group costing ≤12 after the first recovery. From 20 cap solo support at 20, never during a beat. The approved rule draws 40% of eligible slots from wave 20. Seeds 4 and 5 give reversed assignments for review. After a pair, both solo candidates are repeats in this starter pool. Prefer the less recently used solo from before the pair. With only two solos enabled in the G2 build a completely fresh pair is impossible. Allow one shared boss when drawing the pair, rotate the preceding solo and avoid consecutive pairs. Log this explicit exception to recency.

For pairs, reserve major attacks **before** their telegraph. Delay the second commitment until the first impact plus a tested 1.25 s recovery and a compatible escape path. Preserve real AI, phase thresholds and already visible timings. No simultaneous forced movements, overlapping arena denial or double invulnerable lockout. Test 66%/33% crossings, both death orders, same-tick deaths, one boss left, remaining summons and movement on cooldown. Review recordings at phone scale. Reject a pair if it needs two immediate dodges, a specific path, disposable healing or a blocked safe region. Require a reviewed playable pair in the shipped pool.

**G3 feedback 4.3 · Deferred by the owner on 30 December 2026.** Revisit the idea of giving individual bosses new abilities in later waves to vary repeat encounters. A radial volley after Old Croaker’s final hop was one example. The moves, unlock waves and tuning remain undecided. Leave new boss abilities out of the current implementation.

## Progression and economy

### First balance sheet

Use [the existing curve](../../Assets/_Project/Core/Content/XpCurve.cs) with `20 + 5.5 × level^1.4` and maximum 30. Sum `ToReach(2..target)`, round the cumulative threshold up once, then subtract the prior threshold. Verify against `LevelTracker` using actual game floats. Use the same initial level-growth increments as Jungle (3% max HP, 2% damage), then measure. Keep the existing [tree rules](../Characters.md#5-tree-structure).

| Wave | Example A, short farming route followed into a longer run | End time | XP budget | Total XP / level |
|---|---|---:|---:|---:|
| 1 | Five Frogs from north, cost 20 | 0:30 | 81 | 81 / 3 |
| 2 | Five Frogs and one east Pitcher, cost 27 | 1:08 | 130 | 211 / 5 |
| 3 | Seven Scorpions and a Beetle, cost 35 | 1:53 | 313 | 524 / 8 |
| 4 | Ambush in two groups, five Frogs, two Pitchers and a Panther, cost 43 | 2:50 | 475 | 999 / 11 |
| 5 | Croaker solo, optional Finish | 4:00 | 418 | 1,417 / 13 |
| 6 | Elite Bullfrog and light escorts | 4:38 | 792 | 2,209 / 16 |
| 7 | Survival with two approach directions | 5:06 | 1,004 | 3,213 / 19 |
| 8 | Hunt a marked shooter | 6:03 | 1,231 | 4,444 / 22 |
| 9 | Staggered Scorpions and Pitchers | 6:55 | 1,473 | 5,917 / 25 |
| 10 | Duneclaw with its own slabs | 8:00 | 1,121 | 7,038 / 27 |
| 11 | Hazard with smaller groups | 8:45 | 1,237 | 8,275 / 29 |
| 12 | Hunt under flank pressure | 9:35 | 664 | 8,939 / 30 |

Times include short rests and exclude paused screens. Treat each row as a target for the end of combat. Survival duration is measured separately from cleanup and the preceding rest. Measure active combat, unpaused elapsed, tree time and real time including restart separately. No forced level, timed kill requirement or XP carry to a new run.

**Allocation.** For clear waves distribute the full budget across finite required bodies by positive weight, using stable integer remainder order. Allocate finite split shares once. Use fixed preallocated integer buffers. For Hunt distribute the budget over marked kills only. For Survival pay at most half via scheduled, finite kills and the remainder at expiry, including the share of skipped bodies. Give the boss budget only to appointed kills. After the cap the wave XP budget is zero. No native XP on top. Never grant XP, Shards or repeated kill-healing for recycled summons, cleanups or infinite reinforcements. Preserve earned skill effects on real kills and test exclusions. At cap still drain counters and allow spending. No card offers, forced path pick, borrowed branch, stat loop or extra currency.

**Recovery.** Try 2.5 s between ordinary waves and 6 s after a boss. Keep movement, existing pet recovery, cooldowns, Flow and effects on the same simulated clock during breaks. No refill at a regular boundary, revive, free skill resets, Sanctum or wave shop. On a living boss-wave clear apply 15% of current maximum HP once, clamp to max, report actual HP recovered. Never heal for a partial pair, a replayed clear or a dead player. Test with empty loadouts, existing sustain builds and blocked pet routes.

### Shards

Index rates by the wave that earned the credit. Use whole Shards. Maintain the sum as the run goes, capture the rules revision, and never reprice earlier waves. Cap the **rates** only. The optional reward equals the full base settlement.

| Waves | Each clear | Each boss | Cumulative at block end, with pair only at 20 | Example time including 30 s restart | Base Shards/min |
|---|---:|---:|---:|---:|---:|
| 1–5 | 5 | 25 | 50 | 4.5 min | 11.1 |
| 6–10 | 6 | 30 | 110 | 8.5 min | 12.9 |
| 11–15 | 8 | 35 | 185 | 12.5 min | 14.8 |
| 16–20 | 9 | 40 | 310 | 17.5 min | 17.7 |
| 21–25 | 10 | 45 | 405 | 22.5 min | 18.0 |
| 26 onward | 10 | 50 | Add 100 per solo block or 150 per pair block | Measure | Measure |

**Example B, record chase.** Beastmaster draws Duneclaw at 5, Croaker at 10 and a supported Duneclaw at 15. Protect the Hound through a Hunt at 17, cross staggered markers at 19, then kill one boss at 20 and fall. Reached 20, cleared 19, four credited bosses, 185 + 36 + 40 = 261. Finish from Pause there earns the same. Clear both instead for 310, or 620 after a single verified double. A solo at 20 would give 270. Compare the extra time and risk of the pair to its 40 extra Shards.

**Example C, interruption.** Ranger finishes 5 and closes during rest. Resume the rest with 50 accrued and one heal already applied. Close during 6, replay 6 from its opening, then fall before clearing it. Record 6 reached, 5 cleared, 50 paid. A preview of 7 alone can never set a record. If the player switched to a Dervish Campaign between visits, Continue still has that Dervish build.

## Runtime

### Integration points

Paths below and in the tasks are relative to [Assets/_Project](../../Assets/_Project/) unless prefixed with Docs. Proposed new types are implementation guidance. Keep the existing assemblies, C# conventions and scoped lifetimes. See [Architecture](../Architecture.md#4-data-flow), [Invariants](../Invariants.md#181-ordering) and [combat checks](../CoreCombat.md#8-combat-verification).

| Observed constraint | Recommended change |
|---|---|
| [ModeDefinition](../../Assets/_Project/Game/Authoring/ModeDefinition.cs) maps `_isCampaign` to `CampaignXpProfile`. [ModeSpec](../../Assets/_Project/Core/Content/ModeSpec.cs) supports endless, free pick and an arena roster. `UnlockedBy` needs a whole place clear. | Add a validated, optional Arena rules reference to the mode. `mode.arena` is endless, non-campaign, free pick, capped curve, one floor. Explicit Arena access policy. Hide the mode from ordinary place selection, default selection and campaign Test Start. Surface a separate action. Keep Veilrot, Sanctum, Ordeals and legacy features disabled by switches. Preserve serialized defaults and enum order. |
| [Descent](../../Assets/_Project/Data/Modes/Descent.asset) uses [WaveComposer](../../Assets/_Project/Core/Director/WaveComposer.cs), `WavePlan`, `ThreatBudget` and [SpawnDirector](../../Assets/_Project/Core/Director/SpawnDirector.cs). Its rules use depth, waves, overlap and a single boss. | Keep Descent unlisted. Share catalog validation, threat costs, bounded arrays, existing spawn intents, claim distances, cooldown and placement math where semantics match. Extract only common pure operations with parity tests. Arena needs objective ordinals, fixed sectors, dual bosses and different accounting. Do not fork Campaign combat or treat every wave as a stage. |
| [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) composes before `RunStarted`, takes an opening snapshot, then drives `StageFlow` for populated rosters. `StageFlow` owns gates, clears, transitions and stage saves. | At Start select exactly one progression flow. Keep shared combat and frame order. Skip legacy composition, recorder, director tick, stage rewards and end payout on the Arena branch. Keep stage index 1 for the fixed floor. Publish one arrival for pooling/senses. Use an Arena wave counter and read-only state on `RunState`. Guard all null/empty-plan paths, commands, pets, axes and teardown. |
| [RunTicker](../../Assets/_Project/Game/Composition/RunTicker.cs), `RunInstaller`, `BootScope` and `RunScope` supply the pending run, named RNG, inputs, senses and event subscribers. | Extend the existing scoped composition. Restore the selected seed and all five streams before draws. Construct subscribers on the ticker dependency chain. Unity supplies snapshot facts, views, storage completions and UI commands. Core owns all outcomes. Never subscribe Core to its own events. |
| [EnemySystem](../../Assets/_Project/Core/Ai/EnemySystem.cs) drains deaths with spec, position and boss flag, awards native XP and can kill **all** summons when a boss dies. `EnemyRegistry.Clear` resets IDs. | Carry the exact victim and ownership in bounded kill facts, distinguish cleanup, split children, marked targets and summoned bodies. Capture positive applied friendly damage once at resolution, including pet and persistent damage, excluding enemy self-damage, overkill and cleanup. Narrow purge to the owner in Arena. Reset stale targets and use generation-aware bindings before ID reuse. |
| `DepthScaling` uses stage depth. [StageXpAllocation](../../Assets/_Project/Core/Director/StageXpAllocation.cs) builds arrays and uses BigInteger. `EnemyRegistry` can allocate agents on demand and `SpawnBoss` constructs behaviours. | Supply capped Arena scaling before spawn notification. Apply authored boss overrides once. Prewarm agents, behaviours, effects, views and reusable allocation buffers. Reuse XP allocation rules with small integer weights for Arena. Keep Campaign exact weights and depth. Profile boss creation as well as steady frames. |
| [HudPresenter](../../Assets/_Project/Game/Presentation/HudPresenter.cs) tracks a single boss ID. Boss cues, pooled props and effects sometimes retire on `StageArrived`. | Bind up to two existing bars by enemy ID and stable side. Retire only the affected cues. Audit every cleanup relying on stage arrival, including projectiles, beats, pending spawns, arrows, slabs and shared hazard systems. No fake stage changes. |

### Simulation contract

1. **Prepare.** Create the floor once. Read valid bounds and spawn facts via `SnapshotBuilder`. Build the first plan before enabling combat. Restore or commit the opening. Use typed commands for start, pause, finish and retry, and struct events for changes. No singleton, frame polling of services, SDK types or string-keyed decisions.
2. **Fight.** Respect held pause → level and command handling → world snapshot → existing combat and death drain. Keep one physics sync. Use snapshot `Dt`, `SimulatedClock`, `Stat` tuning, `ContentId` references, `LocKey` strings and the five existing `IRandom` streams in their current order. Movement does not stop during normal rests. Pause, Skills, tree and suspension freeze all gameplay, warnings, survival time, countdown and cooldowns. Resume without a large first delta.
3. **Decide.** Bind kills and damage before checking terminal death. On a same-frame lethal exchange retain valid boss kills and earlier clears. Death wins over the new clear, timer expiry, XP and healing. If alive, compute the objective edge, award eligible XP through the existing progression drain, sync the tree and apply ordinary kill effects once. Advance the Arena director in the existing director position before the motor. Never let a reinforcement race objective completion.
4. **Recover.** Cancel unresolved hostile work, rewardless despawn, clear dead focus, stop hazards and remove temporary terrain. Keep the hero, movement, pets and timed state alive. Cancel outgoing attacks with no remaining targets at the same transition in live and restored play, silently and without inventing catches, misses or cooldown refunds. Preserve active self-buffs and remaining durations. Apply clear credit and any heal once, precompute next sectors and enter rest. Set reached only on combat start.
5. **Leave.** Finish is a confirmed terminal command from rest or Pause. Suspend/Home preserves the attempt. A scene unload, `RunEnded`, application pause or generic Quit cannot settle. Freeze the terminal summary before teardown. Stop input, discard pending commands and release views, subscriptions, timers and reservations without granting extra kills.

### Performance envelope

Use [device budgets](../GameDesign.md#111-device-tiers) and [runtime targets](../Architecture.md#14-performance-rules). Current `BootInstaller` uses 28 as device cap and 64 snapshot slots. Neither proves 28 active units safe on low tier. Plan against **18 total** with identical gameplay across tiers. Check separate projectile, summon, warning, behaviour, animation, hazard and pooled VFX limits. Precompute high-water counts from the worst supported mix plus simultaneous retirements. A pool shortfall delays an eligible arrival or drops purely cosmetic work, never hides danger.

| Check | Target |
|---|---|
| Simulation | `AllocationAssert.None` after warm-up across draw, warn, spawn, fight, boss phases, cleanup and repeated waves. Core Tick <1 ms on low hardware at 18. No LINQ, growing collections, formatting, JSON, file operations or lazy instantiation inside hot paths. Stage immutable copies and serialization outside Tick. |
| Low Android | 30 FPS, <50 draws and <100k triangles per frame, no realtime lights, shadows or post. |
| Mid/high Android | 60 FPS, <100 draws and <300k triangles, at most one directional light, no realtime shadows. Scale decorative detail only. |
| Long run | Compare warm state to wave 100 and 30 min continuous device use. Stable live counts after repeated Retry/Home. Record p50/p95/p99 frame times, stalls at checkpoint writes, memory trend, thermal state and pool peaks. Profile Android IL2CPP ARM64, including a non-development performance check where available. |

## Persistence

Follow [ADR-0007](../adr/0007-save-store-async-local-first-versioned.md), [save policy](../GameDesign.md#47-offline-and-cloud-saves) and [replaceable sync](../Architecture.md#104-replaceable-cloud-sync). A wave opening is the proposed recovery boundary. In-session Pause resumes at the same instant. Reopening after process loss restarts the interrupted wave. Explain this before leaving for Home. Repeating an unfinished challenge is the cost of this choice.

### Local file contract

| Current evidence | Proposed contract |
|---|---|
| [ISaveStore](../../Assets/_Project/Core/Ports/ISaveStore.cs) has one run API. [LocalJsonSaveStore](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) uses `profile.json` and `run.json`, temp files and replacement. Only confirmed absence allows new data. Failed reads keep the file and block launch. | Keep the asynchronous port and local JSON adapter. Preserve Campaign names and shape. Add typed read, write and retire operations for `arena.json` using the same explicit read outcomes. Update fakes. A wrong slot or failure never becomes an empty writable profile. Preserve unreadable originals. Never auto-select an older active save over newer terminal evidence. |
| [PlayerProfile v5 and RunSnapshot v8](../../Assets/_Project/Core/Save/SaveDtos.cs) have different lifetimes. Campaign saves contain no Arena identity. | Profile v6 adds permanent access, highest reached rows keyed by hero, local profile lineage, active attempt identity, settled sequence and last result receipt with bonus status. Derive overall maximum. Preserve every existing field in every copy/`With…` path. Keep Campaign v8 and legacy `run.json` exclusively for existing modes. Arena uses its own v1 envelope. Reuse shared build capture and validation, never pass Arena to Campaign migration as a stage. |
| [SaveMigrations](../../Assets/_Project/Core/Save/SaveMigrations.cs) supports profile v1–5 and run v1–8. | Add a pure v5→6 migration with empty records, no receipt and no active attempt. Supply a durable new lineage at the adapter boundary on first confirmed initialization, never generate randomness inside migration. Preserve locale, settings, hint, Shards, met enemies, selections, unlocks, completed places, best stages and all valid legacy checkpoints. Include fixtures for every supported version and refuse default, future and invalid values. |
| `BootFlow` joins profile and run outcomes and validates restore before enabling Menu. `PendingRun` forwards one snapshot. `SavedRun` mirrors Continue. | Load and reconcile profile plus both slots before enabling affected actions. Keep Campaign mirror and a typed Arena mirror at boot scope. A pending launch carries exactly one new/restore payload. Validate ownership, catalog, slot, mode and hero together. A delayed or failed Arena load cannot erase or route Campaign. A verified healthy slot remains usable where there is no shared profile fault. |
| [SaveWriter](../../Assets/_Project/Game/Adapters/SaveWriter.cs) retires on `PlayerDied` or `ModeFinished`. [ShardWriter](../../Assets/_Project/Game/Adapters/ShardWriter.cs) applies deeds. `PlaceWriter` updates Campaign progress. [ProfileStore](../../Assets/_Project/Game/Adapters/ProfileStore.cs) orders edits across scenes and tracks both current and acknowledged state. | Bind or guard legacy writers by active run kind **before** events. Serialize profile mutations through one boot-lifetime queue, recomputing from latest state. Preserve order across scene disposal and quick retries. Require durable acknowledgement for access and reward transitions. No stale full-profile overwrite, silent lost reward or Campaign discovery, class unlock, best stage or mode finish from Arena. |

**Unlock proof.** Latch a confirmed kill of the appointed Jungle stage-5 Old Croaker, before leaving that stage or evaluating a later defeat. Persist immediately, even if the run later fails. An arrival, preview, fabricated stage number, Arena boss or stage-5 death without the kill is insufficient. Verify simultaneous victory and hero death by the same kill rule. At upgrade, accept finished Jungle or validated Jungle progression beyond stage 5 (best stage ≥6 or a valid stage-6+ Jungle checkpoint). Never infer from hero ownership, Shards, best 5 or a Sunscar boss. Existing Test Start can leave indistinguishable progress. Document that legacy limitation, use disposable fixtures, and keep new shortcuts out of unlock evidence. If history never stored a kill, there is no reliable way to reconstruct it.

### Opening snapshot and replay

- Store schema and rules revision, profile lineage, increasing attempt sequence, unique attempt ID, write revision, phase, immutable hero and mode IDs, seed, resolved encounter with stable ordinals, groups, roles, sectors, elite flags, objective, terrain, support, timing, price and history. Store positions for Spawn, Offers, Affixes, Drops and Misc **after** the draw and before the first warning. Resume the stored plan without composing again. Preserve consumed draws for future waves. A live safety check can still redirect a spawn when the player moves.
- Capture player transform and facing in floor space, motion and necessary combat state, absolute HP and valid shields, level, fractional XP, pending points, purchased IDs, explicit Arena path even with zero purchased path ranks, Manual IDs, equipped skills, original available loadout, stats derived from ranks, elapsed time, cleared/reached counters, kills, applied damage, boss credits and accrued amount. No Relic system exists to build here. Keep any already implemented equipment frozen per attempt. Empty loadouts are valid. A later Relic integration must extend both versioned snapshots and pass the same isolation tests.
- Inventory time-bearing state by hero. Include movement charges and recharge, skill deadlines, buffs, heals, active pet identity/HP/position/down time, transformation and mount state, Ranger firing and shade windows, axe counters, Dervish Flow, combo and Trance where live. Restore remaining durations against simulated time. Normalize outgoing world attacks at a safe boundary on both live and restored paths. Retain meaningful ongoing hero effects. Never persist stale enemy references, phantom shields, views or animation handles. Test each family against a continuous run.
- Rebuild using existing path, growth, tree and skill registration order. Restore the simulated clock before timed effects, apply validated modifiers once and restore HP last. Reconcile points against the real budget. Restore the hero and pets before the first input frame. A missing required content ID or unsupported rules revision blocks that attempt with a recoverable explanation. Preserve bytes for migration. Never silently reroll, reset the build or pick another hero.
- Determinism means identical opening state, wave script, counters, credits and random streams with identical facts. Compare scripted snapshots and fixed inputs in Core. Unity physics, navigation and new player decisions can diverge. No cross-device bitwise simulation promise.

| Edge | Durable operation and recovery |
|---|---|
| New attempt / Retry | Start only with no active attempt and the preceding result settled. Write a prepared first opening with next sequence and fresh ID. Bind it to the profile atomically within the profile replacement. Recover a matching prepared opening before accepting another start. Reject conflicting identities. Retry uses a fresh seed and the same hero, level 1, empty build and wave 1. |
| Combat start | After rest, freeze the exact opening before the first hostile action and durably commit it. Admission to combat marks that wave reached. Store the attempt best there. The entry view reads the maximum of settled and active reached. Keep the prior settled best for results. A failed opening write holds simulation and offers retry. |
| Interrupt during combat | Reuse that opening. Discard partial regular kills, movement, XP, damage and time since it. Replaying restores the same HP, cooldowns and draw, never adds a heal, extra banked XP or passive time. Mid-wave changes to the build replay from banked points at entry. Explicitly show this rule. Backgrounding flushes pending durable work and pauses. Never depend on an OS shutdown callback. |
| First boss of a pair | Persist a credit against the opening immediately before proceeding. Use a high-water count of appointed kills achieved **in one playthrough** of this wave, with ordinal credit 1 or 2. A restarted pair begins with both alive. Killing the opposite member first still leaves one credit. Only two actual kills in one pass earn the second. Reconcile result totals using that high-water count, with other stats from the accepted playthrough. No extra XP or records from discarded attempts. |
| Clear → rest | Commit completed totals, once-only healing, post-clear carry state, next plan and rest start as a transition record in the same slot. Recovery replays at most that short rest from its saved start. Never reapply clear or healing. Preview cannot grant reached. A new combat opening replaces the transition only after the rest. No mid-fight world serialization. |
| Death / Finish | Freeze once, cancel input and write terminal summary and base due before any scene change. A lethal hit and boss kill in the same tick share the terminal write. Reconcile automatically on boot. Never offer Resume for a committed terminal. A failed write displays saving/retry and keeps the in-memory intent. |
| Home / unload | Leave a live opening or transition intact. After settlement, dismiss results and retire only the matching Arena terminal. A pending clear cannot remove a newer Retry. Keep Campaign byte-identical throughout. |

**Settlement protocol.** Use the same reducer for death and confirmed Finish. Never authorize a second base award from a UI event.

1. Store the terminal intent in the Arena file with identity, highest reached, clears, summary, amounts, prior best and outcome. Check current lineage, exact bound identity and expected sequence. Serialize writes per slot with revision checks. Use same-directory temporary files and verified replacement. Ignore incomplete staging files when a valid committed file exists.
2. In one profile replacement, add the amount, merge highest wave by max, advance the settled sequence, clear the binding and save the result receipt with base paid and bonus unclaimed. Validate with wide arithmetic before changing the current integer wallet. Block and retain an unrepresentable settlement for recovery. Never wrap or silently clip. Publish success only after durable acknowledgement.
3. Reconcile boot and delayed callbacks before new launches. Matching paid receipt means show the existing result without paying. Sequence ≤ settled means no payment or resume. An older retired file never creates an active attempt. A newer unbound, conflicting, missing or broken slot needs explicit recovery, except the valid prepared-first-opening case. A lost acknowledgement triggers reread before retry. Test kill or failure before and after each replace, between files, on cleanup and while leaving results.
4. An optional confirmed bonus changes only the matching paid receipt and balance together, once for the exact base amount. Require positive eligibility and an authoritative success from the future rewarded-ad or Supporter integration. Test with an injected fake. Unavailable, offline without entitlement, skipped, duplicate, cancelled, stale and late callbacks cannot change base rewards. Reject callbacks for replaced attempts. Never block Home or Retry on connectivity. A real entitlement or ad is separate launch work.
5. The local contract prevents ordinary crash, replay and stale-slot duplicates while payment history survives. No offline design can guarantee recovery of a write that never reached disk or detect replacement of **all** local history with an older consistent backup. Interruption before terminal durability may permit replay. Do not promise tamper resistance. Measure forced restarts and disclose this limit at G0.

### Cloud boundary

Keep each file a provider-neutral, versioned game payload. Future sync can decorate `ISaveStore` at boot and reconcile a coherent profile plus two slots with attempt receipts. Keep graphics settings device-local. Separate provider revisions, sign-in state, account IDs, retries and SDK errors from game DTOs. Never sum divergent wallets or combine a paid receipt with a replayable older attempt. Later conflict UI must show both histories and obtain player choice before replacing progress. Test those scenarios in the separate sync project including reconnect, provider disablement and transfer.

Arena runs fully offline in a clean install subject only to the local unlock. No provider, sign-in, Cloud project, Play Console, automatic paid usage, backend, SDK install, networking, leaderboard or conflict UI. Google Play Games Services remains a candidate only. Future services require verified zero operating charges and no automatic overages. Do not make a provider choice here.

## Temporary UI

Use the current Menu and Run scenes, uGUI, TMP, Lilita One, stone/bone controls, Palette, safe areas and the [existing controls](../CoreCombat.md#1-campaign-controls). Reuse available prefabs and presenter lifetimes. Keep English and Pseudo entries paired in `Data/Localisation`. UI reads immutable summaries and sends commands. Replacing the screen must leave rules, persistence, results and tests usable.

| Surface | Minimum interaction |
|---|---|
| Entry | One Arena action beside places. While locked show the Jungle stage-5 requirement. Reuse hero selection with owned heroes only. Show selected hero best, all hero bests through selection, overall best and a separate Campaign Continue destination. No new tab, art dependency, store or mandatory picker. |
| Active attempt | Show Resume with saved hero and wave or rest. A different selected hero affects only a new run. To replace a live attempt resume and explicitly Finish. Prevent double taps and disable conflicting launches during saves. |
| Fight | Repurpose stage text for wave, objective, remaining required bodies, timer or marked targets. Reuse telegraphs and screen-edge arrows with distinguishable melee/ranged shapes. Keep skill controls, HP, XP, pet status, pause and tree visible. Show up to two independently bound boss bars. Avoid obscuring danger with text. |
| Break and pause | Brief sector preview, countdown and optional Finish after bosses. Ignoring it advances play. Pause allows Resume, existing Skills and tree, Save & Home with checkpoint explanation, and confirmed Finish with amount. Freeze the countdown while confirming. Cancel returns to the previous state. No revive. |
| Results | Reuse the results panel. Show hero, cause, reached, cleared, unpaused survival time including rests, total enemy kills with a separate credited boss count, effective damage, Shard breakdown, paid total, previous best and improvement. One optional double when eligible. Retry and Home remain usable without it. |

No new UI framework, permanent navigation replacement, elaborate animation, bespoke illustrations or speculative service menus. Quick/Weekly Arena and Fast Start could later supply distinct rules or opening data. Records and summaries can later inform Mastery, leaderboards, achievements, milestones and Hero Challenges. Relics can later extend the loadout. Add no placeholder features, generic providers or reward listeners for these possibilities.

## Execution

**2 tasks remain. G1 and G2 are owner-approved. Phase 8 and Phase 9 engineering are complete. Physical Android certification remains mandatory before production.** Each checkbox is one task. A range such as AR07–08 combines the original IDs into one deliverable with one set of checks and one evidence entry. The 24 December review merged ten pairs and one group of three, preserving the original scope and review gates.

Complete dependencies in order. **M** crosses a few systems. **L** touches lifecycle, persistence, combat timing or a broad verification surface. Each task gives its objective, implementation, acceptance criteria, automated scenarios, Editor review and main risk. Names for new tests are proposals.

| Phase | Tasks | IDs | Demonstrable exit |
|---|---:|---|---|
| 1 · Shared foundations | 4 | AR01, AR02, AR03, AR04 | Reproducible baseline, validated mode rules and a durable access flag |
| 2 · Two slots and settlement | 3 | AR05, AR06, AR07–08 | Offline fixture can retain both runs and pay once through restart |
| 3 · First playable | 6 | AR09, AR10–11, AR12, AR13, AR14, AR15–16 | Sheltered five-wave loop, rest, boss, defeat and finish, G1 |
| 4 · Save compatibility | 3 | AR17, AR18, AR19–20 | Resume either run, including every hero and interrupted rests |
| 5 · Encounter variety | 3 | AR21–22, AR23, AR24–25 | All seven regular types readable at phone scale |
| 6 · Boss integration | 3 | AR26, AR27, AR28–29 | Random solos, support and a tested pair, G2 |
| 7 · Environment and minimal UI | 3 | AR30, AR31–32, AR33–34 | Approved environment, ordinary entry, pause, results and retry |
| 8 · Integration | 1 | AR35 | Complete offline campaign-to-Arena journeys |
| 9 · Performance | 2 | AR36, AR37 | Allocation, pool, thermal and frame evidence |
| 10 · Balance | 1 | AR38–40 | Repeatable pacing, difficulty and farming report, G3 |
| 11 · Regression and final verification | 1 | AR41–42 | Candidate regression evidence and owner playtest, G4 |

### Verification rules

**Checks on every task.** Follow [Workflow](../Workflow.md#2-verifying-in-the-editor), [Traps](../Traps.md#4-the-unity-mcp) and [local verification](../../.amh/context/repo-map.md#local-review-build-and-tests). Use main only. Inspect status, recent commits and current instructions before changing named files. Preserve unrelated edits, Unity GUIDs, project settings and real saves. Do not start a later phase on the strength of old evidence. Record any material departure, affected requirement and resolution. No hosted CI or package changes.

- Choose coverage under [Workflow §2](../Workflow.md#2-verifying-in-the-editor). Start with the listed scenarios and affected callers. Reuse results for overlapping checks on the same build when they cover the same scenario. Expand for specific risks or failures. Use a full suite when the affected behavior cannot be reliably isolated and record why. Migrations and G1–G4 follow the same rule. AR01–03 record past runs.
- For Unity work use 6000.3.23f1. Refresh, verify compilation separately and inspect Console. Use the open Editor through Unity MCP and CLI as instructed, never the CLI test command. Batch only in an unlocked worktree. Check fresh XML start UTC after submission and confirm the intended cases ran. Record filters or suites, rationale, total/passed/failed/inconclusive, skipped, failing names and differences from AR01 for matching cases. Never describe a blocked check as passed.
- Use [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) extended for all save and staging files before any Arena disk test. Use isolated temporary storage for manual reviews too. Test Start normally writes real data. Confirm original hashes afterwards. Run `dotnet format whitespace --folder --verify-no-changes --include <files>` on touched C#, verify links and `git diff --check`. Check import errors, stale views, Console exceptions and layout in both landscape orientations for visible changes.
- After each verified task add one evidence line under its card with revision, tests, results, saves, seed and device/captures as applicable, remaining risks and next ID. Update totals and gate status. Reopen a task if a later test invalidates it. Keep owner decisions distinct from measured results. Record baseline failures by name and outcome. Investigate every new failure and any existing failure affecting Arena.

## Tasks

### Phase 1 — Shared foundations

- [x] **AR01 · Establish a safe baseline** · M · Depends on G0. Make later regressions measurable.

  **Build** Extend `Tests/PlayMode/Support/SaveShelter.cs` and `SaveShelterTests.cs` to cover Arena, backup and staging paths. Inventory profile and run writers, existing pools and test fixtures. Record baseline at the actual starting revision using [the prior verification](Dervish-B07a-Verification.md) as context.

  **Pass** Owner files remain byte-identical through success, exceptions and interrupted setup. Capture fresh full suites, named failures, current save fixtures and two campaign control runs.

  **Tests** Full suites plus nested shelter refusal, partial setup rollback, missing file, leftovers, restore and sentinel hash checks.

  **Editor** Boot isolated Jungle and Sunscar, inspect Play/Continue and one boss in each. Record scene and Console evidence. **Risk** Running Test Start against real progress.

  **Evidence · 23 December 2026** [AR01 report](Arena-AR01-Verification.md) at `367d1df5` plus test changes, Unity 6000.3.23f1. Shelter 17/17, PlayMode 278/278, EditMode 8,863/8,972 with 17 inherited failures, one inconclusive and 91 ignored. Both 30-stage assisted routes passed (seeds 31021000 and 31136359), including all 12 bosses. Separate stage-26 Continue captures passed 2/2. Owner and twelve sentinel hashes matched. Opening snapshots, death retirement and reward writers share Campaign state. No AR01 blocker remains. Owner approved AR01 and authorized AR02.

- [x] **AR02 · Define the Arena mode boundary** · M · Depends on AR01. Select exactly one progression flow.

  **Build** Extend `Core/Content/ModeSpec.cs`, `Game/Authoring/ModeDefinition.cs` and catalog validation with optional `ArenaRules`. Add unlisted `Data/Modes/Arena.asset` when the floor reference is available in AR09. Use fixtures now. Validate fixed cadence, free pick, capped curve, one floor and incompatible flags.

  **Pass** Old assets deserialize unchanged. No Arena can enter stage composition, ordinary place unlock, Campaign shortcuts or Descent defaults.

  **Tests** ModeSpec, content validation, invalid mixed settings, old serialized defaults, listed-place ordering and Test Start filtering.

  **Editor** Reimport existing modes and inspect both campaign entries and hidden Descent. No visual change expected. **Risk** Treating every endless mode as Arena.

  **Evidence · 23 December 2026** [AR02 report](Arena-AR02-Verification.md) at `1b898b08` plus AR02, Unity 6000.3.23f1. Optional ArenaRules select wave progression explicitly. The menu fallback and Test Start now skip Arena, and stage entry rejects it before snapshots or awards. Full EditMode 8,892/9,001 with all 29 additions passing, the same 17 failures, one inconclusive and 91 ignored. Focused EditMode 514/514 and 303/303, PlayMode 27/27, separate shelter 17/17. Stage-26 Continue captures passed in both places (seeds 34206031 and 34231906). Original and sentinel hashes matched. No AR02 blocker remains. Keep runtime closed pending writer isolation and defer the asset to AR09. The owner approved AR02 and authorized AR03.

- [x] **AR03 · Make local loads and profile writes recoverable** · L · Depends on AR01. Prevent accidental replacement and stale profile writes.

  **Build** Extend `Core/Ports/ISaveStore.cs`, `Game/Adapters/LocalJsonSaveStore.cs`, `ProfileStore.cs`, `Game/Composition/BootFlow.cs` and test stores. Return explicit read outcomes. Queue ordered mutations and durable acknowledgements across scenes. Preserve originals on failed reads and failed replacement.

  **Pass** Only confirmed absence creates new data. Delayed writes cannot undo settings, purchases or progress. Failure is visible and retryable.

  **Tests** LocalJsonSaveStore, ProfileStore and BootFlow fixtures for missing, corrupt, future, locked, delayed, failed and reordered operations, plus full suites.

  **Editor** Boot good and damaged disposable profiles. Verify healthy offline play and safe error/retry feedback. **Risk** Existing tests expecting silent discard need explicit replacement coverage.

  **Evidence · 24 December 2026** [AR03 report](Arena-AR03-Verification.md) at `96f3d7f8` plus AR03, Unity 6000.3.23f1. Boot joins typed reads and checks restore compatibility. Primary files take precedence, failed reads block writes and a sole temporary file needs validation before promotion. Profile edits use the latest state and persist in order across scenes. Retry resubmits the snapshot once without repeating the edit. Profile v5 and Campaign v8 remain unchanged. Final EditMode 8,946/9,055 with the same 17 failures, one inconclusive and 91 ignored. All 63 new cases passed. Final PlayMode 282/282 including four additions. Two earlier intermittent axe failures passed separately and in the full rerun. Focused EditMode 561/561, recovery PlayMode 31/31, dedicated captures 4/4 and independent shelter 17/17 twice. All 13 job manifests matched. No AR03 blocker remains. Process loss before acknowledgement and cross-file settlement remain outside this guarantee. The owner approved AR03 and authorized AR04.

- [x] **AR04 · Migrate profiles and unlock on the actual Jungle kill** · L · Depends on AR02, AR03. Make access permanent.

  **Build** Update `Core/Save/SaveDtos.cs`, `SaveMigrations.cs`, `Core/Run/RunSession.cs`, `Game/Adapters/LocalJsonSaveStore.cs`, `ProfileStore` and the scoped progress writer. Add v6 fields from the file contract. Capture the exact stage-5 appointed boss death and latch once. Apply validated legacy evidence after both reads.

  **Pass** Unlock survives defeat, Quit, restart and later purchases. Preserve unrelated settings, hero deeds and Campaign v8. Best stage 5 by itself never unlocks.

  **Tests** EditMode profile v1–5→6 cases in SaveMigrationTests, SaveDtoTests and PlayerProfileTests, all copy helpers, new/legacy proof matrix, stage 4, killed before boss, mutual kill, rekill, later defeat, wrong mode, debug start and write retry. Cover affected ProfileStore and LocalJsonSaveStore writes. In PlayMode check the stage-5 kill, defeat, normal Campaign retirement and permanent unlock after restart.

  **Editor** Kill Old Croaker on a sheltered run, lose at 6, restart and inspect the saved flag and original progression. **Risk** Unlocking on arrival or losing a deed at teardown.

  **Evidence · 24 December 2026** [AR04 report](Arena-AR04-Verification.md) at `52d3f338` plus AR04, Unity 6000.3.23f1. Profile v6 binds identity and validated legacy proof at boot. The appointed Jungle stage-5 Croaker kill saves immediately. Focused EditMode 599/599, PlayMode 36/36 and final PlayMode recheck 7/7. Sheltered Play seeds 92621406 and 92789609 retained access across Quit, Continue, defeat at 6 and restart. Legacy seed 40506 resumed with Campaign v8 bytes preserved through migration. All five save manifests matched. Old Test Start history can be indistinguishable from earned progress. A process kill before acknowledgement remains outside the guarantee. The owner subsequently authorized AR05 only.

### Phase 2 — Two slots and settlement

- [x] **AR05 · Add the Arena file and typed operations** · L · Depends on AR03, AR04. Preserve two independently readable runs.

  **Build** Add `Core/Save/ArenaSnapshot.cs` and validators, typed `ISaveStore` members and `LocalJsonSaveStore` mapping for the v1 envelope. Use explicit JsonUtility fields and validated array lengths, numeric bounds, IDs, revisions and phases. Stage and replace only the designated file.

  **Pass** Round trips preserve an opening, rest, prepared start and terminal. Each clear touches only its own slot. Wrong payloads remain recoverable.

  **Tests** Real temporary directory read/write/clear both orders, profile v6, run v1–8, Arena v1, unknown versions, malformed arrays, NaN, missing content, torn file and replacement races.

  **Editor** Inspect isolated JSON and reload both slot fixtures after domain reload. No art review. **Risk** Shared temp name or decoder destroys the wrong slot.

  **Evidence · 24 December 2026** [AR05 report](Arena-AR05-Verification.md) at `736febb9` plus AR05, Unity 6000.3.23f1. Arena v1 uses a separate file with guarded revisions and matching terminal retirement. Focused EditMode 470/470 and PlayMode 57/57 passed. Domain reload retained profile v6, Jungle v8 (seed 50508) and Ranger Arena rest v1 (seed −505). Malformed, incompatible and locked files stayed intact. Replacement failures preserved the primary and exact retries succeeded. Owner and sentinel hashes matched. Device power loss remains untested. Stop before AR06.

- [x] **AR06 · Route launches and isolate Campaign writers** · L · Depends on AR02, AR05. Ensure each run owns its lifecycle.

  **Build** Extend `BootFlow`, `BootInstaller`, `SavedRun` and a sibling Arena mirror, `PendingRun`, `RunCharacter`, `RunInstaller`, `RunTicker` and `RunConfig`. Guard `SaveWriter`, `ShardWriter` and `PlaceWriter` before subscribing. Route pending seed, hero and restore payload as one unit.

  **Pass** Campaign death clears only Campaign. Synthetic Arena events never clear Continue, mark a place or award discovery/class progress. No default hero substitution.

  **Tests** ResumeFlowTests, SaveWriterTests, delayed boot order, double launch, empty/mixed slots, stale pending launch, wrong character and disposition matrix.

  **Editor** Alternate fixture launches through Boot/Menu/Run and verify the selected campaign and disk bytes. **Risk** Broad `PlayerDied` subscription retires the wrong run.

  **Evidence · 24 December 2026** [AR06 report](Arena-AR06-Verification.md) at `3a31ce46` plus AR06, Unity 6000.3.23f1. Focused EditMode 666/666 and PlayMode 69/69 passed after corrections. Independent reads, single reservations and scoped writer isolation verified. Boot → Menu → Run alternated Ranger Arena −606 and Beastmaster Jungle 60602 twice. Campaign Quit, Continue, defeat and victory preserved Arena. Domain reload and a second Editor process retained both slots, including read-lock checks. Owner and sentinel hashes matched. Arena stops at launch configuration. No simulation, settlement or public entry.

- [x] **AR07–08 · Score and settle each attempt once** · L · Depends on AR02, AR04, AR05, AR06. Keep records and payouts consistent across restarts.

  **Build** Compute one summary in `Core/Run/ArenaScore.cs` and `ArenaRewards.cs` from validated wave, kill and damage facts. Distinguish reached from cleared, track the previous best, effective damage, all kills, boss kills, unpaused time, base pay and optional bonus. Feed that summary to a Core settlement reducer and boot-scoped `Game/Adapters/ArenaSaveWriter.cs` using `ProfileStore` and `BootFlow`. Guard prepared, bound, terminal, paid and retired transitions by identity and revision. Track eligibility separately from payment.

  **Pass** Examples A–C reconcile. No partial clear, discovery or milestone award. Rates cap while totals keep growing. Ties leave records unchanged. A terminal attempt cannot resume or pay twice. Paid results survive a failed clear. Stale callbacks cannot retire Retry or overwrite newer profiles.

  **Tests** Use table-driven EditMode cases for rate boundaries, waves zero and one, repeated kills, same-frame deaths, assists, overkill, swapped boss order, ties, long runs and overflow. Inject faults around each replace, lost acknowledgement, duplicate Finish, reentrant death, stale files, profile mismatch, busy disk, wallet bound and restart after payment.

  **Editor** Replay recorded traces in a disposable store. Restart at each file transition and compare summary fields, wallet, record, slot hashes and recovery state. **Risk** Counting a preview, cleanup or pair twice, or losing payment between the two file writes.

  **Evidence · 24 December 2026** [AR07–08 report](Arena-AR07-08-Verification.md) at `3a89cfc8` plus AR07–08, Windows Unity 6000.3.23f1. Final focused EditMode 1,077/1,077 and PlayMode 67/67. Examples A–C, pair replay, overflow, write faults, delayed callbacks and once-only optional credit passed. Ranger −505 settled once across three Editor processes with Jungle 50508 byte-identical. BootScope restarts preserved Jungle 70801. Corrected the Campaign spawn-point cache after domain reload. Original and twelve sentinel hashes matched. No schema or public entry change. Android power loss, live gameplay and entitlement remain unverified. Stop before AR09.

### Phase 3 — First playable

- [x] **AR09 · Greybox the fixed floor** · M · Depends on AR02, AR06. Prove space before art.

  **Build** Create `Prefabs/Arenas/Arena_Greybox.prefab`, baked navigation and `Data/Modes/Arena.asset` with stable IDs. Register through existing Boot and Run references, `ArenaView` and `ArenaPool`. Use the proposed geometry and existing plain materials.

  **Pass** Twelve valid entries, one continuous loop, no active gate, no camera clipping, no Campaign prefab edits and one floor instance.

  **Tests** ArenaView validation, marker spacing, navigability and reachability grid, blocked boundary, pool activation and repeated disposal PlayMode cases.

  **Editor** Traverse all edges and corners with each hero, pets, projectiles and movement skills. Capture plain landscape views for G1. **Risk** Art bounds and physical bounds differ.

  **Evidence · 24 December 2026** [AR09 report and captures](Arena-AR09-Verification.md) at `0c82ee59` plus AR09, Windows Unity 6000.3.23f1, seed 909. Focused EditMode 1,475/1,475 and PlayMode 95/95. One unlisted 36 × 36 m floor, clear 16 × 16 m centre, 4 m ring, twelve entries, two pads, 1,225 navigation samples and 756/756 direct routes. Three heroes and pets stayed inside. Camera ratios 1.0 and 2.4, reuse, unload, reload, Continue, Test Start and settlement passed. Original and twelve sentinel hashes matched. Device readability, combat under pressure and final identity remain open. Stop before AR10–11.

- [x] **AR10–11 · Plan and signal safe opening waves** · L · Depends on AR02, AR09. Replay seeded attacks while giving players time to move.

  **Build** Add `Core/Director/ArenaComposer.cs` and bounded `ArenaWavePlan` with stable ordinals, approved roster references, cost validation, history and safe fallback. Reuse shared threat calculations. Start with fixed cards for waves 1–4 and reserve wave 5. In `Core/Director/ArenaSpawns.cs`, share `SpawnDirector` placement checks and extend `WorldSnapshot` and `SnapshotBuilder` as needed. Reserve arrivals, signal with `TelegraphRings`, revalidate before spawning through the existing pipeline and warn again on relocation.

  **Pass** Identical seed and stream state yield identical plans. Every block includes both places, legal entries and a reserved boss slot. Arrivals are marked, reachable, separated and within cap. A blocked marker cannot stall the block. Delays retain each ordinal.

  **Tests** Seed sweeps, budget edges, empty roster, invalid costs, impossible draws, history round trip, draw counts, allocations and Campaign composer and director parity. Check just inside, at and outside distance limits, all pads blocked, changing hero position, warnings at frame boundaries, cap including summons, delayed release, pause and PlayMode marker-to-body alignment.

  **Editor** Inspect ten fixed plans against the real catalog in Test Runner. Sprint through markers and camp an edge with a Hound. Check visible warning time. **Risk** Retries can shift future draws. A player can cross the planned spawn point during a warning.

  **Evidence · 25 December 2026** [AR10–11 report and captures](Arena-AR10-11-Verification.md) at `df33b894` plus this change, Windows Unity 6000.3.23f1. Focused EditMode 999/999 distinct and PlayMode 67/67. Seeds 0–999 reproduced 4,000 plans with 20 fallbacks, both places by wave 3 and 121/126 threat per block. Six warnings measured 1.001534–1.016742 s across three heroes at the two landscape limits. Full warning restarts, blocked-marker recovery, Hound, pools, replay, settlement and original save hashes passed. The isolated fixture keeps RunSession stopped. Device readability, combat integration and wave 5 remain open. Stop before AR12.

- [x] **AR12 · Drive Arena through the existing combat tick** · L · Depends on AR06, AR07–08, AR10–11. Run an endless in-place loop.

  **Build** Add `Core/Run/ArenaFlow.cs`, branch `RunSession.Start/Tick/End` and expose state in `RunState`. Bind death facts and damage ownership in `EnemySystem`. Start one floor, advance required groups, stop at terminal and use the existing motor order. Use fixture boss outcomes until AR15–16.

  **Pass** First four waves progress without a stage reload. Reached, cleared, kills and damage match events. Death never enters Campaign payout.

  **Tests** RunSession traces for pending arrivals, last kill, mutual death, duplicate events, pause, teardown, discovery isolation, Arena boot and affected FrameOrderTests.

  **Editor** Play four mixed waves in the sheltered harness. Inspect one arrival and stable camera/motor. **Risk** Double director ticks or a stage-only guard disables skills.

  **Evidence · 25 December 2026** [AR12 report and captures](Arena-AR12-Verification.md) at `a07047ad` plus AR12, Windows Unity 6000.3.23f1. Full EditMode 9,244/9,353 with all 17 failures, 1 inconclusive and 91 skips matching AR01. Final ArenaFlow 21/21 and focused PlayMode 80/80. Every hero completed four assisted waves on one floor with 28 kills and 984 effective damage. Death took precedence over a simultaneous clear. Replay, allocation, stage isolation and save checks passed. No boss, settlement or public entry. Stop before AR13.

- [x] **AR13 · Preserve combat state through rests** · L · Depends on AR12. Make consecutive waves feel continuous.

  **Build** Extend `ArenaFlow`, `RunSession`, `EnemySystem` and affected projectile, hazard, target, pet and view lifetimes. Add a scoped wave cleanup signal for pooled views. Keep transient self-state, retire unbound attacks safely and advance only unpaused timers.

  **Pass** Rests count down into the next fight. No stale damage, lost movement, ID reuse hit, free healing or cooldown reset.

  **Tests** Repeated clear, cancelled projectile, zone, summon and warning, ID reuse, held input, pause nesting, pet down and revival, Flow, axe and shade continuity.

  **Editor** Cross five boundaries per hero while moving, casting and opening the tree. Watch trails and focus markers. **Risk** Stage cleanup silently resets hero resources.

  **Evidence · 26 December 2026** [AR13 report and captures](Arena-AR13-Verification.md) at `f733c27d` plus AR13. All three heroes crossed five ordinary rests each on the AR09 floor, three through four-wave combat and two with controlled clears. The 2.5 s countdown carried movement and self-state. Recovery retired world attacks once. Replay, warmed allocations and save checks passed. Focused EditMode 227/227 and PlayMode 100/100. Full EditMode 9,272/9,381 with 17 failures, 1 inconclusive and 91 skips unchanged from AR01 and AR12. No boss, faster XP or public entry.

- [x] **AR14 · Accelerate XP and preserve all paths** · M · Depends on AR12. Reach 11 and 30 on the intended schedule.

  **Build** Add `Core/Content/ArenaXpProfile.cs` and bounded shares beside `StageXpAllocation`. Integrate with `EnemySystem`, `LevelTracker`, `LevelUpFlow`, `PathFlow` and `SkillRunner`. Preserve banked points, free selection and existing level growth. Suppress native duplicate XP.

  **Pass** The first sheet matches integer grants across draws. Level 10 previews, 11 chooses for free with unspent base points, 30 keeps 29 earned points. No Overflow.

  **Tests** All seven available paths, multiple level crossings, splits, summons, empty pool, refunds, no spending, mixed Auto/Manual, cap plus 100 waves and Campaign XP parity.

  **Editor** Play to first path and inspect a capped fixture per hero. Review rank spending and HUD at max. **Risk** Campaign boss-fraction XP or legacy offers leak into Arena.

  **Evidence · 26 December 2026** [AR14 report and captures](Arena-AR14-Verification.md) at `f56d4356` plus AR14, Windows Unity 6000.3.23f1. All three heroes earned 81/130/313/475 XP on seed 9 and reached levels 3/5/8/11. Controlled grants verified the twelve-row sheet, all seven paths and 100 additional capped allocations. The 1,000-seed sweep conserved each budget. Expanded PlayMode 107/107 and final EditMode 584/584 including Manual Volley compatibility. Full EditMode 9,305/9,414 with the same 17 failures, 1 inconclusive and 91 skips as AR01, AR12 and AR13. Original saves verified. The scripted gate opened earlier than the balance target. No tuning or later gameplay. AR15–16 remains separate.

- [x] **AR15–16 · Play through the first boss and into wave six** · L · Depends on AR07–08, AR09, AR13, AR14. Deliver the G1 five-wave loop.

  **Build** Start `Core/Director/ArenaBossRules.cs` with Croaker alone. Use `EnemySystem.SpawnBoss`, existing behaviour, phase cues and health APIs. Separate boss credit from clear and apply the longer rest and measured heal. Wire a sheltered driver under `Tests/PlayMode/Support` through `PendingRun` and `RunTicker` to the AR07–08 settlement. Use existing development controls for Finish and the wave readout. Keep public entry and Resume closed.

  **Pass** Each hero can start at wave 1, pick a path, fight Croaker at 5 and continue through one heal and rest into wave 6, finish or lose. No portal, resurrection, duplicate healing or Jungle unlock. Verify the wallet and Campaign control. Use disposable attempts until AR19–20.

  **Tests** First and repeated fifths, kill and death ties, partial/full HP, max-HP modifiers, no heal on interruption and existing Croaker phase cases. Run the five-wave PlayMode route with restart, Home, repeat launch, both terminal outcomes and pause/skill controls.

  **Editor** Record a normal-speed run per hero. Beat and lose to Croaker on each hero, check walkable landings, HP deltas, phase cues and rest length, then demonstrate early death and fresh launch. Present floor and pacing evidence at G1. **Risk** A test shortcut can hide a wiring error or grant Campaign completion.

  **Evidence · 26 December 2026** [AR15–16 report, review instructions and captures](Arena-AR15-16-Verification.md) at `53c3838a` plus AR15–16, Windows Unity 6000.3.23f1. All three heroes beat Croaker twice at normal speed with scripted inputs, reached level 13, recovered once, entered wave 6 and settled 50 Shards. Separate deaths paid 20 and a controlled lethal trade paid 45. All seven paths carried through controlled boss fights. The Arena variant uses native chained hops at 66% and 33% while Jungle stays single phase. Full EditMode 9,340/9,449 with unchanged baseline, final targeted EditMode 623/623. All 121 selected PlayMode cases passed across the documented runs and corrections. Pacing is earlier than the targets. The owner subsequently approved G1 on all three heroes.

### Phase 4 — Save compatibility

- [x] **AR17 · Capture and restore a wave opening** · L · Depends on AR15–16. Restart a wave without redrawing it.

  **Build** Factor reusable build capture from `Core/Save/RunRecorder.cs`. Add `ArenaRecorder` and restore in `RunSession`, `RunInstaller` and `ArenaSaveWriter`. Commit plan, history, clock, player pose, build, wallet delta and all RNG positions before first action. Never overwrite a just-loaded checkpoint on startup.

  **Pass** Restored and live openings compare equal. The next draw and following two waves match under fixed facts. Previously consumed RNG stays consumed.

  **Tests** SeededRandomTests, save before any input, immediately after warning, repeated reopen, selected rank-zero path, manual skills, missing content and unsupported rules.

  **Editor** Restart the Editor play session at waves 1, 4 and 5. Compare JSON, warning sectors, first arrivals and following draw. **Risk** Legacy opening capture shifts RNG or loses a choice.

  **Evidence · 26 December 2026** [AR17 report, restart steps, comparisons and captures](Arena-AR17-Verification.md) at `fcebf59e` plus AR17, Windows Unity 6000.3.23f1. The production writer captured generic openings through wave 6. A second Editor process reopened waves 1, 4, 5 and 6 twice per hero with identical files, warning approaches, first bodies, builds and stream positions. All seven paths passed controlled zero-rank and complete builds. Fixed Core replays matched every supported continuation. Croaker recovery and a single previous boss credit survived wave 6 replay. Hero-specific carry and interruption recovery remain open.

- [x] **AR18 · Restore hero-specific continuity** · L · Depends on AR17. Close resource-reset exploits.

  **Build** Add explicit carry fields and capture/restore methods only in affected `Core/Combat`, pet, progression and skill owners. Complete `ArenaSnapshot` v1 before release. Validate every duration, shield source and active form. Rebind the existing views without replaying casts.

  **Pass** All seven loadouts retain legal combat state with empty Relic slots. Closing repeatedly grants no free HP, rotations, pets, charges, invulnerability or stat stacks.

  **Tests** Per-path continuous versus restored snapshots, buffs expiring exactly at entry, spent movement, shield, pet down, mount, transformation, Trance, Mark, shade, Storm, Manual slots and Campaign v8 semantics.

  **Editor** Compare side-by-side captures and first inputs after restart for every hero and path. **Risk** Derived stats apply twice or a live timed effect becomes permanent.

  **Evidence · 26 December 2026** [AR18 report, field inventory, restart procedure, XML comparisons and captures](Arena-AR18-Verification.md) at `3175a1d7` plus AR18, Windows Unity 6000.3.23f1. Three assisted seed-17 journeys and seven controlled full paths produced 19 genuine openings. A different Editor process reopened each twice with unchanged Arena, Campaign and profile bytes before settlement. Timers, damaged and fallen pets, mounts, transformations, shields, resources, first inputs and all five streams matched. Croaker and post-boss checks passed. All 706 focused EditMode and 156 distinct automated PlayMode cases passed. Full EditMode retained the same 109 nonpassing rows. Later v1 openings missing carry are preserved and blocked. Camera framing can differ on entry. Device profiling and interrupted rest recovery remain separate.

- [x] **AR19–20 · Recover interrupted waves and protect both save slots** · L · Depends on AR07–08, AR17, AR18. Retain earned progress across interruptions and upgrades.

  **Build** Wire `ArenaFlow` transition saves, boss ordinal journal, `RunPause`, `RunTicker` lifecycle and ordered `ArenaSaveWriter` flush. Stop simulation during critical transitions and offer retry on local error. Use two appointed test agents until AR28–29. Extend `Tests/Core/Save`, `Tests/Game/Adapters`, `Tests/Game/Composition/ResumeFlowTests.cs` and `Tests/PlayMode` with golden legacy fixtures and independent run journeys.

  **Pass** Rest resumes with one heal and one clear. Combat resumes at the opening. Two separate first kills never stack. A committed terminal never resumes. Every supported fixture upgrades without data loss and healthy runs reopen offline. Changing hero, settings or build leaves inactive checkpoints untouched.

  **Tests** Interrupt before and after each credit. Test opposite kill order, expiry, tier changes, background time, repeated pause, failed replace, low disk, Finish at countdown zero and repeated terminal events. Cover profile v1–6, run v1–8 and Arena v1, neither/one/both slots, wrong slot, corrupt and future formats, same and different heroes and repeated restore.

  **Editor** Suspend during preview, rest, first boss kill and failed write. Check recovery messaging and amounts. Continue Jungle and Sunscar between Arena restarts with a different hero and path. Compare inactive file hashes before allowing new writes. **Risk** A stale opening can replace a newer clear or enable farming. An early write can conceal a restore error.

  **Evidence** [AR19–20 verification](Arena-AR19-20-Verification.md) covers separate Editor restarts, rest and wave replay for all heroes, controlled appointed credits, interrupted replacements, receipts, legacy saves and independent Campaign Continue in both places.

### Phase 5 — Encounter variety

- [x] **AR21–22 · Mix both enemy rosters and introduce Elites** · M · Depends on AR10–11, AR19–20. Vary legal encounters and make priority targets recognizable.

  **Build** Extend `ArenaRules`, `ArenaComposer`, `Data/Modes/Arena.asset` and validation with bands, role caps, recency, finite splits, Horde and Ambush timings, scaling limits and fallback cards. Enable types only with working handlers. Add a per-spawn Elite flag to `EnemyAgent` and `EnemySystem` spawn facts. Check targeting, `PlayerCombat`, `HurlSystem` and Elite views. Require non-light eligibility, bound modifiers and reset on reuse. Preserve source assets.

  **Pass** Both campaigns contribute to each four-wave block. Preserve opening teaching order, legal costs and group counts. Elite threats have matching markers and target scores. Ordinary, summoned and Campaign versions retain original stats.

  **Tests** At least 1,000 fixed seeds × 100 waves, cap parity, overflow-safe high waves, adversarial sparse pools, weight ranges and reproducible fallback logs. Cover weighted cost, share per band, light/Elite exclusion, protected targets, priority, focus override, pooled reset and seed replay.

  **Editor** Compare two ten-wave draws and repeat one. Inspect approaches and slow cleanup. Identify Elites at phone scale with and without friendly effects. Compare time to defeat and escort pressure. **Risk** Filters can collapse variety. Reused enemies can inherit extra HP or invalid light interactions.

  **Evidence** [AR21–22 verification](Arena-AR21-22-Verification.md) covers 1,004 seeds through 100 waves, 17 eligible primaries across both places, weighted draw and replay, 104 rentals per promoted type, all three heroes and seven paths, W5 and W10 Croaker, historical checkpoints, separate Editor restarts and the full EditMode baseline comparison. Late Elite shares remain below target with the conservative two-per-wave limit.

- [x] **AR23 · Implement Survival and Hunt** · M · Depends on AR13, AR14, AR21–22. Make time and priority targeting matter.

  **Build** Add objective state to `ArenaFlow`, `ArenaSpawns` and XP distribution. Track simulation time and required identities. Add a minimal existing marker binding for Hunt. Cancel pending arrivals and clear survivors silently.

  **Pass** Survival ends once at expiry while alive. Hunt ends at the final designated kill. Neither leftover escorts nor repeated summons can delay or inflate rewards.

  **Tests** Exact and overshot deadlines, paused timer, hero death on expiry, delayed target, wrong target, double kill, spawn cancellation, zero/maximum kills, XP conservation and replay.

  **Editor** Kite without kills, prioritize a marked target in a crowd, then pause and resume each objective. **Risk** Killing the wrong same-spec enemy completes Hunt.

  **Evidence** [AR23 verification](Arena-AR23-Verification.md) covers six-card composition over 100,400 waves, 100 controlled gameplay waves, zero-kill and crowded expiry, exact Hunt identities, both kill orders, repair and pooled markers, separate Editor restarts with historical and current files, XP, settlement and the full EditMode baseline. Desktop captures do not establish device readability.

- [x] **AR24–25 · Show all seven objectives and make hazards avoidable** · M · Depends on AR10–11, AR21–22, AR23. Keep warnings legible at phone scale.

  **Build** Schedule one bounded hazard in Core using existing impact and player damage handling. Check escape routes against speed, bounds, simultaneous attacks and rest before arming. Pool warning and fade in `Game/Views` and `RunScope`. Reuse `StageReadout`, `HudPresenter`, `ThreatArrows`, `TelegraphRings` and existing text controls for objective, count or timer, sector preview, directional melee/ranged shapes and Hunt marker. Update `English.asset` and `Pseudo.asset`.

  **Pass** Each signalled impact strikes once. Reject unsafe schedules. No invisible hits, repeated pulses, stale warnings or attacks after completion. HUD follows relocation and cancellation while preserving attack tells, health and touch controls. No new screen or art dependency.

  **Tests** Geometric edges, warning duration, protected frames, shields, simultaneous hazards, no reachable escape, pause, cleanup and repeated pooled reuse. Cover presenter binding and unbinding, timer rounding, edge projection, grouped warnings, localization key parity, safe areas and PlayMode cycling through every type.

  **Editor** Walk clear from the centre and corners on each hero with the movement skill on cooldown, including under axe and crescent trails. Identify every objective without debug text on narrow and wide landscape screens in both orientations, muted and with Pseudo. **Risk** Warnings can mask attacks, intercept input or disagree with the damage footprint.

  **Evidence · 27 December 2026** [AR24–25 verification and captures](Arena-AR24-25-Verification.md) at `9019a23f` plus this change, Windows Unity 6000.3.23f1. Latest distinct results 1,382/1,382 EditMode and 122/122 PlayMode including targeted reruns. 100,400 draws, 9,399 Hazards, independent save replay, seed 298 with 15 cooldown walks, two lane cancellations and 56 muted objective layouts. Original save hash and absences verified. Physical phone readability remains open. Stop before AR26.

### Phase 6 — Boss integration

- [x] **AR26 · Randomize compatible solo bosses and support** · L · Depends on AR15–16, AR24–25. Bring the second campaign into the boss draw.

  **Build** Extend `ArenaBossRules` and the mode pool. Validate Duneclaw in `DuneclawBehaviour` and `DuneclawView` with actual slab placement and native brood. Add bounded support after recovery. Keep incompatible scenery-dependent candidates excluded.

  **Pass** Two approved solos are reachable, every fifth slot is filled, repeats avoided when eligible, slabs and summons clean up and support never blocks victory.

  **Tests** Eligibility, missing terrain, sole fallback, repeated seed, 66%/33% crossings, three summons with reservations, support timing, Duneclaw slab and Croaker regressions.

  **Editor** Beat each solo with every hero. Record slab bait, failure to bait, natural openings and the next clear floor. **Risk** A boss depends on its original campaign geometry.

  **Evidence · 27 December 2026** [AR26 verification and captures](Arena-AR26-Verification.md) at `2c36866c` plus this change, Windows Unity 6000.3.23f1. Final EditMode 1,448/1,448 and latest distinct PlayMode 32/32. Across 1,004 seeds and 100,400 waves all 20,080 fifth slots filled, with no eligible repeat. Six gameplay victories at wave 5 with seeds 9 and 1. Separate assisted tests verified slab bait and miss, three summons, optional support at 15/20/25, cleanup, interruption and fresh-process replay. Original save hash and absences verified. Device readability remains open. Stop before AR27.

- [x] **AR27 · Scope boss-owned enemies and effects** · L · Depends on AR26. Remove shared single-boss cleanup assumptions.

  **Build** Trace `EnemySystem.KillSummons`, `SpawnSummon`, `IBossAddOwner`, boss phase callbacks, attack systems and `BossViews`. Carry stable owner handles through additions, hazards and teardown. Keep Campaign's verified solo behaviour.

  **Pass** Retiring A cannot kill B's adds, remove B's warning, cancel B's phase or award cleanup XP. Surviving boss behaviour continues.

  **Tests** Owner-scoped adds for two fixture bosses, owner reuse, same-frame deaths, support independence, silent retirement, affected BossAddsDieTests and PlayMode checks for Campaign summon cleanup and the surviving fixture boss.

  **Editor** Defeat either owner first with live adds and verify surviving views, collisions and health. **Risk** Global cleanup writes false player kills.

  **Evidence · 28 December 2026** [AR27 checks and captures](Arena-AR27-Verification.md) at `64364731` plus this change, Windows Unity 6000.3.23f1. Latest distinct EditMode 5,554/5,554 and PlayMode 34/34. Both fixture orders preserved three Scorplings, survivor health, warnings and attacks. Campaign stage 5, six Arena victories on seeds 1 and 9, three losses and fresh-process support replay passed. Real profile hash and absences verified. No phone or G2 review. Stop before AR28–29.

- [x] **AR28–29 · Make Double Boss readable and score both kills** · L · Depends on AR19–20, AR27. Prove counterplay and both kill orders for G2.

  **Build** Extend `ArenaBossRules` and `ArenaFlow` with reviewed unordered pairs, staggered major-attack permissions and distinct target ordinals. Check permission before eligible behaviours commit, preserving signalled attack timing. Bind actual kills to the journal. Connect two pooled `BossBarView` instances through `HudPresenter` and `HudLayout`. Route beat, phase, marker and death events by ID. Record verified combinations in the compatibility list.

  **Pass** Only supported, distinct pairs can enter the draw. Independent health, phase displays and warning priority remain correct after the first death. One kill pays once even on Finish. Both deaths yield one clear and one heal. Require at least one pair meeting movement and recovery criteria.

  **Tests** Every ordered pair and rejection reason, phase races, budget exhaustion, re-entry after partial kill, support prohibition, same-tick deaths, single survivor and both kill orders. Include PlayMode checks for reversed spawn order, simultaneous beats, first kill, stale event, ID reuse, rest cleanup, paired pause/resume and single-bar Campaign parity.

  **Editor** Force wave-20 pairs per hero with the movement skill unavailable. Capture both kill orders, worst overlap, escape paths and time between commitments. Review the pool, spoilers and counterplay with the owner at G2. **Risk** Staggering can prevent one boss from attacking or force damage. Solo fallback can hide a missing pair.

  **Evidence · 28 December 2026** [AR28–29 review, traces and captures](Arena-AR28-29-Verification.md) at `5b9cdbf8` plus this change, Windows Unity 6000.3.23f1. Final focused EditMode 1,198/1,198 and latest distinct PlayMode 54/54. Broader EditMode 7,858/7,875 with 16 failures and one inconclusive matching AR01. Croaker + Duneclaw drew 4,884/12,465 eligible slots. Seeds 4 and 5 produced 12 W20 wins across all three heroes, both pads and both kill orders with movement unavailable. Minimum commitment gap 2.05 s and impact to next commitment 1.25 s. One credit survived opposite-first replay at 261. Both paid 310 with one capped heal and six seconds rest. Verified save hash and absences. The owner subsequently approved the roster, spoilers, frequency and tuning at [G2](#approved-g2-roster-and-fairness).

### Phase 7 — Environment and minimal UI

- [x] **AR30 · Build the dedicated Arena environment** · M · Depends on G1, AR28–29 and explicit owner approval of the visual direction. Give Arena its own silhouette.

  **Build** Dress the AR09 prefab according to the approved visual direction. Keep all floor references stable. Recheck baked navigation, bounds, batch settings, lighting, perimeter and temporary slabs. Change no campaign assets.

  **Pass** All four edges are identifiable without text. No gameplay collision, blocked tell, hidden actor, visible void or hot-path instantiate caused by dressing.

  **Tests** Rerun navigation, spawn clearance, cover, boss layout, prefab integrity, missing reference and reuse tests.

  **Editor** Compare greybox and finished captures at four edges, the narrowest and widest supported landscape crops and maximum VFX. Review Frame Debugger. **Risk** Decorative shapes suggest interactable cover.

  **Evidence · 28 December 2026** [AR30 verification and captures](Arena-AR30-Verification.md) at `95c19306` plus this change. [Greybox](Arena-AR30/BeforeNorth.jpg) → [The Bell Above the Clouds](Arena-AR30/W1North.jpg). Four distinct edges, all turns, two landscape extremes and seven objectives reviewed. Shipped navigation matched the disposable rebuild. All three heroes cleared both solos and both paired kill orders. Retained the AR09 prefab, saves, Campaign isolation and disabled public routes. Verified profile hash and eleven absences. Windows Unity 6000.3.23f1 focused EditMode 954/954 and latest distinct PlayMode 110/110 including three temporary diagnostics. [W32](Arena-AR30/Horde32.jpg) went from 79 to 69 draws and 39,635 to 57,235 triangles. [Peak effects](Arena-AR30/Pressure8.jpg) exceeded the high budget on both surfaces. Frame Debugger unavailable in batch. Device performance remains unverified.

- [x] **AR31–32 · Start, save, resume and finish from the game menus** · M · Depends on AR19–20, AR24–25, AR30. Keep both destinations and exit choices clear.

  **Build** Extend `MenuPresenter`, `PlaceList` or its layout, hero controls and `Menu.unity` bindings. Show locked reason, owned selection, per-hero and overall best, saved hero, Resume and Campaign destination. Use `PausePresenter`, `RunPause`, `SkillsPresenter`, tree controls and existing confirmations for Save & Home, confirmed Finish with amount and the boss-rest shortcut. Localize both tables, including statuses and recovery errors.

  **Pass** Free repeat starts respect hero locks and preserve live attempts. Campaign Continue stays visible and correct. An ignored prompt allows auto-start. Confirmation freezes time and cancellation restores prior state. Save & Home preserves the attempt. Finish prevents revival and resume.

  **Tests** Before and after unlock, active/saved selection mismatch, best and ties, three heroes, rapid taps, Test Start filtering, Menu PlayMode navigation and Pseudo. Cover nested screens, last countdown frame, input spam, focus loss, terminal races, failed save and Campaign Quit regression.

  **Editor** Check fresh and upgraded profiles. Traverse Heroes, Places and Play with both slots present. Touch each exit while moving, during a warning and after a boss. Check focus, countdown and saved amount. **Risk** Menu selection can overwrite Campaign intent or closing a panel can settle an active run.

  **Evidence · 28 December 2026** [AR31–32 verification and captures](Arena-AR31-32-Verification.md) at `4a584474` plus this change. Public Start and Resume through [Places](Arena-AR31-32/both.jpg) for Ranger, Beastmaster and Dervish. Independent Campaign Continue survived restart and Arena settlement. Pause, Skills, tree, acknowledged Save & Home, confirmed Finish and optional boss-rest Finish verified. W20 retained one boss credit across replay and paid 261 once. Clearing both paid 310. English and Pseudo, mirrored safe insets and storage failures checked. Original profile hash and eleven absences restored. Windows Unity 6000.3.23f1 focused EditMode 1400/1400 and latest distinct PlayMode 62/62 including three temporary diagnostics. Device checks remain open.

- [x] **AR33–34 · Show results, apply the optional bonus and retry safely** · L · Depends on AR07–08, AR31–32. Keep payments tied to the finished attempt.

  **Build** Bind the summary to `RunEndPresenter` or a sibling using the existing panel. Restore paid results after interruption. Connect availability and verified completion to the presenter and AR07–08 reducer. Disable the production source until the separate monetization integration. Inject success, cancellation, unavailable and Supporter cases only in tests. Localize both tables including eligibility and paid states. Retire only the matching result and launch Retry through normal pending-run validation with a fresh seed.

  **Pass** All fields match the recorded run and distinguish previous and new best. Allow one additional base amount, including beyond the rate cap. No fabricated entitlement, watch requirement for base pay, revive or network-dependent exit. Retry resets build, counters and wave while preserving wallet, unlocked heroes, both records and Campaign. Track live provider verification separately for launch.

  **Tests** Loss/Finish parity, incomplete pair, tie and improvement, long numbers, duplicate Home/Retry, stale callback, fresh seed and failed scene load. Cover duplicate or late completion, different attempt ID, absent or confirmed entitlement, offline, cancellation, crash before/after bonus write and paid receipt replay.

  **Editor** Compare screenshots to the score trace and wallet. Inspect enabled, unavailable and claimed states with isolated test doubles. Repeat Retry/Home ten times, including offline. **Risk** Late callbacks, receipts or listeners can leak into Retry, duplicate payment or grant a free production reward.

  **Evidence · 28 December 2026** [AR33–34 verification, score trace and captures](Arena-AR33-34-Verification.md) at `b48f5959` plus this change. Public defeat and voluntary Finish show the hero, comparison, combat totals and acknowledged receipt. Places reopens paid results. Six Home and six fresh Retry transitions across all three heroes preserved balances and records. Campaign Continue stayed independent. W20 seed 4 paid 261 or 310. Isolated verified sources doubled those totals once to 522 or 620. A new Editor recovered 620 and retried at W1 with seed 78305921. Production offers remain disabled pending separate advertising and Supporter integrations. Storage recovery, late replies, English, Pseudo and simulated insets checked. Original hash and eleven absences restored. Windows Unity 6000.3.23f1 focused EditMode 1,417 passed, 12 external art comparisons skipped, latest distinct PlayMode 76/76 including six temporary diagnostics. Device performance and physical input remain open.

### Phase 8 — Integration

- [x] **AR35 · Exercise the public offline loop** · L · Depends on AR28–29, AR30, AR31–32, AR33–34. Prove real player journeys outside the development harness.

  **Build** Extend `Tests/PlayMode` with an Arena driver using existing Boot and campaign support. Cover navigation, all objectives, pause, real checkpoint files and retries. Remove temporary AR15–16 presentation hooks that duplicate the ordinary route. Keep isolated test drivers.

  **Pass** Each hero completes the core route offline. No Campaign cross-pay, stuck input, duplicated scene objects, progress loss or dependency on Test Start.

  **Tests** PlayMode route from Boot → Jungle kill → Arena → Home → Campaign Continue → Arena Resume → Finish → Retry → death → Home. Repeat with Sunscar and alternate heroes. Exercise all seven paths and all nine waves using controlled seeds.

  **Editor** Repeat the public route from cold start without shortcuts. Inspect event order, HUD, results, locale switching and active-file hashes. **Risk** Fixture-only success conceals missing serialized references.

  **Evidence · 28 December 2026** [AR35 verification, route matrix, captures and file traces](Arena-AR35-Verification.md) at `f3efa402` plus this change. A fresh Jungle kill unlocked unlimited offline Start through loss and restart. Ranger, Beastmaster and Dervish completed the public loop alongside Jungle or Sunscar. Seven paths restored, seed 4 covered all nine wave types and W20 paid 261 or 310. Separate Editor processes reopened both active slots and a paid result without a second payment. Twelve repeated Home or Retry exits passed. Fixed stuck background drag, initial preview pose and localization coverage. No duplicate practice panel remained. Removed four stale labels and kept isolated fixtures and Campaign Test Start. Windows Unity 6000.3.23f1 latest distinct EditMode 2,034 passed, 12 external art comparisons skipped. PlayMode 75 passed, including five temporary diagnostics. Original profile hash and eleven absences restored. Production bonus disabled. Physical input, network isolation and device budgets remain unverified.

### Phase 9 — Performance

- [x] **AR36 · Eliminate hot-path growth and leaks** · L · Depends on AR35. Verify stable memory across long attempts.

  **Build** Profile `Core/Director`, `RunSession`, `EnemyRegistry`, `EnemySystem`, `Game/Pooling/ViewPool.cs`, `RunScope`, HUD and save staging. Prewarm high-water layouts, behaviours and cues. Resolve measured allocations without changing Campaign timing.

  **Pass** Allocation and pool targets in the [performance envelope](#performance-envelope) hold for dense waves, phase shifts, cancellation and repeated scene disposals. No hidden attack indicators.

  **Tests** AllocationAssert fixtures for each affected hot path, 100-wave simulation, capacity saturation, 20 retries, listener counts, released timers, long-run ID and float-time precision probes. For shared pool changes, check the affected Campaign consumers for stale or leaked objects.

  **Editor** Inspect Profiler allocation call stacks and compare memory snapshots after warmup and repeated Retry. Review the worst visible crowd. **Risk** Pool starvation changes difficulty or a large fixed pool exhausts mobile memory.

  **Evidence · 28 December 2026** [AR36 verification, traces and Unity captures](Arena-AR36-Verification.md) at `8c5f135f` plus this change. Zero measured simulation allocations over 99,316 warmed steps, 250 clears on seven paths and all nine objectives. All 237 common baseline rows matched. Fixed Echo Archer carry and long-clock admission. Frozen acknowledgement fell from 301,392 B to zero across 49 samples. Arena prewarms 102 enemy models instead of 1,044. At 18 bodies the Volley and impact peaks both reached 18 with no growth after sizing. In one continuous assisted 100-wave PlayMode attempt W20–100 held 10,288 transforms and managed used rose 76 KiB. Twenty public Retries held one run scope, stable listeners and no retired timers. Final Home released the run and Campaign Continue worked. Jungle, Sunscar, interrupted payment and the final public offline loop passed. These are Editor measurements. Device and rendering budgets remain unverified.

- [x] **AR37 · Prove device and rendering budgets** · L · Depends on AR36. Verify mobile viability.

  **Build** Use the existing Android build path and isolated device profiles. Profile the floor, draws, particles, nav, GC, checkpoint writes and HUD on low and mid targets, plus high where available. Adjust only measured rendering or adapter bottlenecks. Record evidence under `Docs/plan`.

  **Pass** Performance envelope met on measured target tiers with equivalent plans and outcomes under identical facts. Record absent devices as open checks. No quality-dependent gameplay.

  **Tests** Player smoke, tier-invariant plan and reservation traces, capped crowd with native summons, 30 min soak, repeated background, foreground and forced process restart.

  **Editor** Use Frame Debugger and Profiler to reproduce device hotspots. Review paired boss and Hazard on physical phones, including both landscape orientations and muted touch play. **Risk** Editor frame rates conceal thermal throttling or storage stalls.

  **Engineering evidence · 29 December 2026** [AR37 measurements, captures and device checklist](Arena-AR37-Verification.md) at `eb5cd7be` plus this change. Seed 4, release HUD in Unity. Full-crowd Echo Archer went from 164 draws and 208,176 triangles to 37 and 94,734 on Low. All seven paths peaked at or below 48 and 96,305 across forced policies, 48 and 96,746 with native Low overlays. Passed the 18-body and 32-shot boundary, Hazard, solo and paired bosses, identical-fact replays and zero warmed simulation allocations. EditMode 836 passed, 19 external-art skips. All 180 selected PlayMode cases passed across runs including the Sunscar timeout recheck. Both original saves matched. The 100-wave soak reached 31:19 with stable pools and averaged 54.88 Editor FPS over 30 minutes under build load. CPU skinning and memory growth need device review. Both ARM64 APKs built. Physical FPS, Core Tick, GPU, thermal, battery, touch, storage and lifecycle certification remain mandatory before production. This is the baseline for AR38–40.

### Phase 10 — Balance

- [ ] **AR38–40 · Tune pacing, late pressure and Shard earnings together** · L · Depends on AR37, G1, G2. Use matched playtests to propose rates and balance at G3.

  **Build** Capture fixed-seed timelines and controlled playtests in `Docs/plan`. Compare banked points, normal purchases and a deliberately weak build. Tune opening XP and recovery first, then composition, costs, support, pair timing and warning geometry. Record problem seeds and replays. Use the resulting runs to compare rates and caps, counting deaths, missed clears, restart and tree time, with base pay and eligible doubling reported separately. Limit tuning to Arena data, `ArenaRules`, cards and XP profile. Preserve gates, unlimited entry, shared enemies, heroes, Campaign rewards, shop and permanent progression.

  **Pass** Meet the opening targets below or document measured exceptions for G3. Short attempts can reach a boss and earn Shards. At cap, meet late targets with a playable pair and meaningful decisions, without mandatory double dodges, endless healer stalls, trivial orbits or repeated HP walls. Compare farming targets with confidence limits, sample sizes, viable run lengths, class outliers and proposed revisions.

  **Tests** Regenerate XP and timing sheets for identical seeds. Recheck clear, Hunt and Survival equivalence, health rounding and cap, Campaign XP and health controls. Repeat 100,000 generated waves with high-depth math, deterministic replay, hard caps, stationary/orbit/priority comparisons and escape routes at maximum overlap. Recompute earnings at every boundary, example runs, high depths, one boss of two, overtime/restart, bonus, interruption loops and deliberate finishes.

  **Editor** Play naturally on all heroes with empty Relic slots. Inspect time in the tree, recovery and early mistakes. Compare the same late seeds across seven builds, including slow movement, Ranger firing windows and a crowded pair. Review each unavoidable hit report. Stop at 5, 10 and 15 and chase a record. Verify totals against disk and results. **Risk** Perfect aim, a single build or omitted failures and restart time can distort both difficulty and farming estimates.

  **Balance proposal · 29 December 2026** [AR38–40 verification and G3 protocol](Arena-AR38-40-Verification.md) compares `90254501` with this candidate. 12 paired seeds × seven paths, no Relics. W2–4 regular warning and body intervals 0.35 → 2.5 s. W6–9 non-Survival group deadlines 7–10 → 9–10 s (Horde and fallback 7 → 9). No more than one new Mossguard per recipe. A second shield promotion becomes a Bullfrog. Horde rotates through three sides after W30. This increases early movement and removes repeated guard walls without inflating HP. Existing recipes resume. The Arena rest checkpoint also waits for pending attack leaps to land.

  **Pacing** Normal modeled medians including tree decisions, seconds before → after, are 85 → 101 for path availability, 132 → 146 for W5 clear, 256 → 272 for W10 entry and 334 → 354 for level 30 at W12. Real-time Unity seed 1 Bladedancer was 89 → 119, 131 → 163, 248 → 275 and 326 → 355. These are faster than the initial targets. W5/W10 survivor medians before the heal were 41/43% → 47/41%. Keep the XP profile, 29 points, 15% capped recovery and 2.5/6 s rests for G3. Compare human decision time before slowing the opening again.

  **Pressure** Completed priority regular/solo/pair p90 45.2/28.4/35.6 → 43.8/28.0/35.3 s including assisted regulars. Median basic hits 3 overall, 1–2 on Ranger. Median reached for Marksman 20 → 23, Skirmisher 15 → 16, Echo Archer 13.5 → 13.5, Packleader 14 → 14.5, Axe Master 11 → 12, Soul Bond 13 → 13 and Bladedancer 28 → 28.5. Check Marksman and Bladedancer dominance, passive Packleader and Beastmaster losses beyond W10. Preserve G2 pair timing, 70% each, 1.25 s recovery, 40% nonconsecutive eligibility from W20. In 100,000 draws fallback fell from 332 to 299 and multiple guards from 61,515 to zero.

  **Economy** [All-start modeled base per minute](Arena-AR38-40/earnings.csv) for 5/10/15 was 20.56/22.03/23.27 → 18.89/20.99/22.11. Point gains were +11.09% and +5.36%, with paired 95% intervals of +6.49 to +15.39% and +2.20 to +8.40%. Three real-time Bladedancer stops in Unity earned 18.14/23.96/26.08 base per minute through Retry, one successful start each. Including a timed learning loss on Marksman brought the two W15 starts to 21.87 per minute. The first point estimate clears +10% with uncertainty. The inexperienced proxy loses 8.41% by pressing on and each Beastmaster path loses efficiency at 15. Retain the five-wave clear bands 5/6/8/9/10/10 and boss bands 25/30/35/40/45/50, capped. Keep the optional bonus separate and disabled in production.

  **Engineering acceptance open** Passive circling after earning a full build remains a record strategy. In [unassisted replays](Arena-AR38-40-Verification.md#switching-after-normal-purchases) Packleader switched at W13 to a 12 m circle, reached median W23.5 versus W14.5 and earned 24.61 versus 21.14 base per modeled minute. Cautious firing gave W19.5 and 24.93. Marksman at 15 m reached median W30 with lower earnings. In Unity the separate assisted setups died at W24 and W29. Three Slinger trials raised priority interventions from 77 to 105, 109 or 116 without eliminating the strategy. Six unassisted Unity starts bought ranks normally. Seed 1 died on W12 in all three. On seed 7 the priority pilot reached W14, the circle W18 and cautious firing W20. One eligible seed cannot settle the record risk. Keep this candidate for the owner comparison and revisit placement if the circle beats cautious play with people.

  **G3 pending owner decision** Play ten starts per hero, rotate paths and both landscapes, stop at 5/10/15 and chase a record. Include five late encounters per path. Record wall time to the next warning including tree, failures and Retry. Review direction, objective, walkable exits, sustain and the first boss. Agree the shorter opening or request another pass, judge the outliers and approve provisional rates separately. No human acceptance or Android certification is implied.

### Phase 11 — Regression and final verification

- [ ] **AR41–42 · Verify the release candidate and prepare the G4 playtest** · L · Depends on AR38–40, G3. Use one candidate for regression checks and acceptance evidence.

  **Build** Replay the Arena matrix below on final content. Extend fixtures under `Tests/Core`, `Tests/Game` and `Tests/PlayMode` for discovered failures. Record before/after hashes, case names, fixes and retests. Consolidate revision, configuration, seed list, device evidence, counts, captures, approved values, known limits and external launch dependencies in `Docs/plan/Arena-Implementation.md` and the final verification notes. Update affected invariant and save documentation to match the implemented contracts.

  **Pass** No unexplained regression, data loss, wrong-slot clear, duplicate settlement, softlock, unsafe approved combination or change to hero unlocks. Resolve baseline failures on required paths. Link every matrix row to current evidence. Open checks block their corresponding sign-off. Track local Arena, owner approval, live optional rewards and cloud readiness separately.

  **Tests** Use AR19–20 fixtures for upgrade, stale terminal and bonus receipts, future versions, power-loss windows and concurrent mutations. Check progression and saves at both campaigns’ boss gates and final victory, hidden Descent entry and restore across all paths. After corrections rerun affected cases and relevant steps of the AR35 offline route. Check C# formatting, links, clean task diff, original save integrity and no unapproved asset or settings changes.

  **Editor** Cold boot legacy and current fixtures. Inspect both saves after each scene, stages 5 and 30, pause, fresh attempts and public Retry. Review a natural five-minute run, a resumed late pair and one loss-to-Retry per hero. Corroborate on Android. Provide a concise owner playtest route and record G4 separately. **Risk** Late content changes can invalidate saved plans. Test doubles cannot establish device, provider or owner acceptance.

## Verification matrix

### Playtest scorecard

The values here are hypotheses. Establish baseline on at least 12 paired seeds per hero, rotate all seven specializations, and repeat the same seed across builds. Include new and experienced players when available. Report testers, builds, seed distribution, clear-conditioned and all-attempt results separately. For first tests aim for at least 10 human starts per hero and five late encounters per path. Mark smaller samples exploratory. Use medians, p90, denominators and ranges. Capture local timings and anonymized observations only. No analytics service.

| Concern | Initial review threshold | Response if missed |
|---|---|---|
| Opening and duration | Median path available 2:30–3:30, first boss clear 3:30–5:00, wave 10 about 7–9 min, level 30 in 8–10 min around waves 10–12. Record actual choice separately from availability. | Adjust travel, pulse spacing and total bodies before changing XP. Retest wall-clock time with tree use. |
| Readable pressure | No forced damage in scripted safe-route probes. At least 8 of 10 observed players identify entry direction and objective without help. Aim for ≥1 s readable warning, with no silent off-screen materialization. | Reduce concurrent roles, reposition warnings or postpone an attack. Reject unsafe layouts. |
| Variety | All eligible cards reachable across the sweep, no illegal repeat when alternatives exist, <1% fallback use and zero dead-end plans. Check rare pairs separately. | Add vetted groups of equivalent cost. Fix eligibility before increasing randomness. |
| Recovery | Record HP before and after each boss. At 5 and 10 aim for a median 30–75% HP before the heal among survivors. Review repeated full-HP exits and paths below 20%. | Check unavoidable hits and sustain loops before moving the heal. One grant per boss wave remains fixed. |
| Excess health | At a completed build aim for basic targets in 3–5 representative hits, regular wave p90 <75 s, solo boss p90 <100 s and pair p90 <130 s. Measure invulnerable time separately. | Reduce health and empty travel. Prefer tactical pressure. Preserve unique counterplay. |
| Dominant strategy | Flag a path median reached >20% above peers on matched seeds or passive circling matching purposeful play across three consecutive blocks. Compare HP lost and clear time too. | Change entry angles, role order or priority objectives. Recheck all heroes before suggesting separate class work. |
| Late engagement | Record decisions at 15, 20, 25 and 30+. At least 8 of 10 reviewed late failures should have an identifiable avoidable cause. Track time spent below the player's former record. | Review pressure and fatigue. No forced end, Fast Start, inflation or extra levels. |
| Farming | Compute sum of credited base Shards divided by sum of real minutes across starts, failures and restarts. Target ≥10% improvement from 5 to 10 and no drop from 10 to 15 for comparable play. Measure downside separately for inexperienced players. | Adjust capped per-wave or boss rates. Compare paired runs and time spent retrying. Never pay an incomplete wave. |

### Coverage and release evidence

| Requirement | Task owners | Proof to retain |
|---|---|---|
| Free unlimited access after first Jungle boss, including later loss | AR04, AR31–32, AR35 | Before kill, immediately after, restart after defeat, repeat start with zero wallet, legacy proof and no false unlock |
| Every owned hero and existing specialization | AR14, AR18, AR35 | Ranger — Marksman, Skirmisher, Echo Archer. Beastmaster — Packleader, Axe Master, Soul Bond. Dervish — Bladedancer. Base, selected without ranks, full tree, touch, Auto/Manual and restore for each supported path |
| Campaign independence and hidden legacy content | AR02, AR06, AR19–20, AR41–42 | Both places, same/different hero builds, unchanged inactive checkpoint and campaign deeds, independent retirement, legacy Descent parity |
| Fixed arena, collision, camera and identity | AR09, AR30, AR37 | Four sides, path grid, actual movement skills, pets, cover-free centre, slabs, scene reuse and device captures |
| Controlled endless mixed draws, post-cap challenge | AR10–11, AR12, AR21–22, AR38–40 | 1,000 seeds × 100 waves, budgets, exclusions, cap, first teaching, advancing difficulty and replay trace |
| Normal, Horde, Ambush, Elite | AR10–11, AR21–22, AR24–25 | Counted groups, flank timing, visible variants, no early clear or pooled contamination |
| Survival, Hunt, Hazard | AR23, AR24–25 | Time expiry, designated targets, impact footprints, pauses, pending cancellation and safety checks |
| Boss and Double Boss, compatibility and support | AR15–16, AR26, AR27, AR28–29 | Every fifth, two solo options, one qualifying pair, native mechanics, independent cues, kill order and first-kill retention |
| Direction hints, position fairness, automatic rest and healing | AR10–11, AR13, AR15–16, AR24–25, AR38–40 | Exact warnings, relocation, rest durations, one bounded heal, no full reset, idle countdown |
| Faster levelling and fixed build cap | AR14, AR18, AR38–40 | XP totals, specialization available at 11, banked points, 30/29 plateau and no repeatable awards |
| Voluntary finish, defeat, no revive, rate caps and multiplier | AR07–08, AR19–20, AR31–32, AR33–34, AR38–40 | Matched outcomes, zero partial wave, duplicate callbacks, paid once, full optional bonus, no revive action, live monetization dependency recorded |
| Individual/overall best, results, retry, lightweight UI | AR07–08, AR24–25, AR28–29, AR31–32, AR33–34, AR35 | Reached versus preview, every result field, ties, different heroes, clean new seed, localization and safe-area evidence |
| Pause, offline resume, save compatibility and interruption | AR03, AR04, AR05, AR06, AR07–08, AR17, AR18, AR19–20, AR41–42 | Migration fixtures, restore equivalence, lost acknowledgements, corrupt slot isolation, crash windows, anti-farming and regular offline launches |
| Mobile, pools and final regression | AR01, AR36, AR37, AR41–42 | Baseline deltas, no hot allocations, cap invariance, on-device performance and final evidence index |
| Cloud independence and deferred systems | AR05, AR07–08, AR33–34, AR35, AR41–42 | No provider or paid service dependency. Offline starts and results work. Future sync, live optional double and Relic-loadout checks have explicit separate owners at release planning. |

**Status** G1 is owner-approved. Phase 4 — Save compatibility is complete through [AR19–20](Arena-AR19-20-Verification.md). Phase 5 — Encounter variety is complete through [AR24–25](Arena-AR24-25-Verification.md). Phase 6 engineering is complete through [AR28–29](Arena-AR28-29-Verification.md). **G2 and the AR30 direction are owner-approved.** Phase 7 is complete through [AR30](Arena-AR30-Verification.md), [AR31–32](Arena-AR31-32-Verification.md) and [AR33–34](Arena-AR33-34-Verification.md). Public Arena entry, Resume, results, Home and Retry are enabled alongside independent Campaign Continue. The optional reward boundary is verified with isolated sources. The production provider is disabled. Phase 8 is complete through [AR35](Arena-AR35-Verification.md). Phase 9 engineering is complete through [AR37](Arena-AR37-Verification.md). Physical Android certification is deferred until devices are available and required before production. **Next within AR38–40** · [G3-01, paired Croaker timing](Arena-G3-Improvements.md#phase-a), awaiting explicit instruction. Keep the [earned-build circling exception](Arena-AR38-40-Verification.md#switching-after-normal-purchases) and [owner protocol](Arena-AR38-40-Verification.md#owner-protocol-for-g3) open. Engineering acceptance and G3 approval remain pending. AR41–42 has not started.
