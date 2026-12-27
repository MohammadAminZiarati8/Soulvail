# AR23 آ· Survival and Hunt

27 December 2026 آ· [Implementation plan](Arena-Implementation.md#phase-5--encounter-variety) آ· [AR21â€“22 baseline](Arena-AR21-22-Verification.md) آ· main from `5e04bf6c8d2da69034239b519d3eceb75cb3e0ff`. All playable tests use local disposable attempts on the AR09 floor. G1 remains owner-approved. G2 is pending.

## Decisions and production flow

[Composition](../../Assets/_Project/Core/Director/ArenaComposer.Mix.cs) previously exhausted a four-card bag every block. [Live play](../../Assets/_Project/Core/Run/ArenaFlow.cs) required a complete ordinal mask even though the save type and XP allocator already understood duration and marked roles. Counting every planned body as killed would have invented score at the next opening. The director now hands the composer the actual post-drain total. The public composition-only overload still models a full harvest for offline simulations.

The W1â€“4 teaching prefix is unchanged, with the original optional Horde on 2 and Ambush on 3, both places and ranged pressure on 4. Every fifth slot remains a solo Old Croaker with its own history. After teaching, put all six cards in a mask at the first regular slot. Filter locked and last-regular cards for this draw only, sum integer weights, take one bounded Spawn roll, subtract weights in Normal, Horde, Ambush, Elite, Survival, Hunt order and remove the winner. W6 therefore excludes W4 Normal. W7 can draw Survival and W8 can draw Hunt without resetting earlier choices. Four different regular cards are drawn. Keep both leftovers through the boss, then refill. The example W7 Survival and W8 Hunt are possible, never forced. Boss slots consume no pick. No Hazard.

| Card | First legal wave | Weight once eligible | Success |
|---|---:|---:|---|
| Normal | 1 | 4 | All finite bodies |
| Horde | 2 | 3 | All finite bodies |
| Ambush | 3 | 2 | All finite bodies |
| Elite | 6 | 2 | All finite bodies |
| Survival | 7 | 2 | Alive at deadline |
| Hunt | 8 | 2 | All designated deaths |

Lead sectors avoid the last two regular leads across bosses. At W6 also avoid the last teaching flank. A distinct lead rules out repeating the whole ordered recipe. Up to eight trials precede a deterministic same-card fallback. Fallback trials are checked at initialization against every supported budget through the plateau. Their remaining ordinary melee fillers bypass random-candidate enumeration. Every mixed opening buys a Jungle body and a Sunscar Scorpion. [ArenaRules](../../Assets/_Project/Core/Content/ArenaRules.cs) retains absolute capacity 18 including claims, two promotions, one support, three shooters, two area controllers and at most one lunger in a recipe. A pulse has up to eight bodies, a plan up to five groups and forty bodies including finite children. No body can be promoted except a Bullfrog or Mossguard. Promotion still costs ceil(1.6 أ— authored threat), with أ—1.2 HP and a combined أ—1.5 ceiling. Damage, speed, telegraphs, placement, manual skills, camera and hero balance retain their previous rules.

### Survival

| Regular band | Budget | Body cap | Seconds | Eligible seconds |
|---|---|---|---:|---|
| 6â€“9, starting at 7 | 52/60/68/76 | 9â€“11 | 25 | 0, 8, 16 |
| 11â€“14 | 84/92/100/108 | 12 | 30 | 0, 8, 16 |
| 16â€“19 | 116/124/132/140 | 14 | 30 | 0, 8, 16, 24 |
| 21â€“24 | 148/154/160/166 | 16 | 35 | 0, 8, 16, 24 |
| 26+ | 172 + 6 per block to 202 | 18 | 35 | 0, 8, 16, 24 |

The first duration increase comes with the 12-body band. The 16-body band adds the last five seconds. The fourth pulse needs both a four-group band and at least four seconds remaining. W1â€“4 keep budgets 20/27/35/44. Neither new objective adds promotions in the introductory band.

Combat admission initializes the elapsed counter exactly once. Positive finite snapshot deltas accumulate in double precision only on eligible simulation steps. The first step counts even when it also establishes the first warning. A rest-ending step belongs to rest. Save holds, menus, tree, Skills, suspension and the held return frame cannot tick the counter. [ArenaSpawns](../../Assets/_Project/Core/Director/ArenaSpawns.cs) checks saved absolute delays against the same elapsed time. The first signal is scheduled at zero and observed on the first director pass. The old 45% kill shortcut has no effect on these pulses. A delayed group does not reset the clock. One ordered queue shares occupancy, cooldown, separation, route, exit and role checks with other waves. A displacement requires another complete warning. No new warning starts if its minimum one second would reach expiry. The last combat step still resolves hits. Expiry preempts the director's release pass even on an overshoot.

### Hunt

The [target matrix](Arena-AR23/targets.csv) includes all seventeen primaries. Eligible targets include light chasers, lungers, shooters, area shooters, casters, guards and eligible promoted variants. Temporary protection and shield facing still apply. Keep reflective Glassbacks as escorts to avoid a reflection lesson on a priority kill. Keep Brood as escorts so a parent and its finite children never share a designation. Children, repeatable summons, off-roster units, prototypes and bosses cannot enter the primary draw. The unchanged [catalog audit](Arena-AR21-22/eligibility.csv) lists costs, geometry and excluded content.

Select one opening-pulse primary on W8â€“9, then two from W11 so pre-cap play exercises divided XP. A partial shuffle draws without replacement on Spawn after the groups are fixed. Fallback uses a stable candidate order. The first two primaries are always eligible. All marks fit within the initial capacity and precede later groups and child claims. Ordered placement can delay a later mark. If a later reservation occupies the only legal pad or slot, the existing head reclaim withdraws it. A blocked floor cannot force an unsafe placement.

The durable key is wave, group and ordinal. Marked roles, ID, price, XP weight, sector and delay are in the accepted plan. A slot acquires its live ID only on release. The death drain checks that ID, ordinal, friendly or pet source, boss status and the once-only score bit. An escort can earn kill credit but cannot decrement the target count. Missing agents are re-warned with their original ordinal, classification and health, including a support heal before despawn. The ordinal keeps its unpaid entitlement. Cancellation clears reservations and the scope's two markers. No marker, view, registry index or content ID decides a kill.

The existing Targeter and TargetScorer retain manual focus, reach and visibility checks, priority channels, vulnerability, Elite bonus, finisher, hysteresis and lowest-ID ties. Axe acquisition, Hurl, companion AI, orbit and movement remain hero-owned. The mark grants no priority, immunity or stat. [ThreatArrows](../../Assets/_Project/Game/Presentation/ThreatArrows.cs) projects two reusable [double chevrons](../../Assets/_Project/Game/Presentation/HuntMarker.cs) from currently bound views, hides them on death or despawn and disposes them with the run. The arrows use the safe HUD root, face the body or edge and ignore input. [StageReadout](../../Assets/_Project/Game/Presentation/StageReadout.cs) reuses the stage chip for the localized objective and ceil seconds or target count during combat.

### Ordering, credit and persistence

[RunSession](../../Assets/_Project/Core/Run/RunSession.cs) runs the existing hero, enemy, companion, projectile and death passes. Friendly effective damage and confirmed kills bind before terminal death. A lethal exchange retains real counters and previous credits. It cannot grant current-frame XP, heal, revive, clear or admit rest. On the living path, [XP shares](../../Assets/_Project/Core/Director/ArenaXpAllocation.cs) and unpaid expiry XP use the same progression grant before tree sync and existing kill sustain. Survival prices all finite primaries and children against floor(budget/2). At expiry pay budget minus actual credited shares. Hunt divides the full budget across marked weights using stable largest remainders. Hunt children have no share slots. A real escort kill still counts for normal kill effects. Repeat summons, cancellations and cleanup receive nothing. No new rewards, drops or multipliers. W12 reaches level 30 and 29 bankable points. Later budgets stay zero.

The successful step closes the queue, retires the world silently, clears hostile and outgoing attacks and focus, credits once, composes the successor and enters the normal 2.5 s rest. The continuing hero, companion, effects, charges and cooldowns use the existing AR13/18 contract. Only a living boss clear heals up to 15% and enters a six-second rest. No new settlement path. The recorder freezes the transition until the exact write succeeds. Reopening an opening discards partial progress, including elapsed objective time, damage to targets and prior kills within that wave. Reopening rest preserves the composed successor and granted totals.

Schema and rules remain 1. The codec already carries duration, roles, group delays, history, Int64 requiredBefore and all five cursors. The regular digest additionally binds each marked ordinal. The saved schedule, duration, roles, band, count, roster, history and budget validate before the scoped draw resumes. A live mixed plan requires exact equality of historical kills with totals, subject to bounded plausibility checks. The teaching prefix retains its fixed counts. Earlier six-wave saves without expanded boss history keep the exact historical validator, including the 11-body W6 Normal. At regular slot s a historical bag has 4âˆ’s leftovers and a new one has 6âˆ’s. At a boss they have zero and two. The historical mask rejects new cards. Finish that accepted four-card block with its old vocabulary and switch only at refill. W5 opens a fresh block. No history is reconstructed from new RNG. These checks detect inconsistent data, without authenticating local files.

## Composition audit

[ArenaMixTests](../../Assets/_Project/Tests/Game/Arena/ArenaMixTests.cs) drew seeds 0 through 999 plus âˆ’1, âˆ’505 and both signed Int32 extremes through W100. The production draws, repeat controls and restored successors cover 100,400 slots, with 20,080 solo bosses. The separate ceiling fixture resumes immediately below Int32.MaxValue, accepts the last representable regular slots and refuses to advance beyond that wave. Prices, XP weights, roles, births, history, unlocks, reservations and draws remain bounded. Invalid authoring fails roster or fallback preparation. The changed-duration, changed-delay and moved-mark fixtures check rejection without mutating the accepted plan or cursor.

| Regular card | All 80,320 | W6+ | Fallback | Longest missed regular run from unlock in mixed play |
|---|---:|---:|---:|---:|
| Normal | 19,026 | 15,994 | 68 | 24 |
| Horde | 14,874 | 14,395 | 50 | 28 |
| Ambush | 12,045 | 11,540 | 43 | 43 |
| Elite | 11,611 | 11,611 | 46 | 50 |
| Survival | 11,324 | 11,324 | 47 | 33 |
| Hunt | 11,440 | 11,440 | 38 | 40 |

The W6+ column excludes the 1,004 W4 Normals. The 77,308 mixed plans include those 1,004, leaving 76,304 regular slots after teaching.

[Distribution by card and band](Arena-AR23/distribution.csv) uses band 0 for teaching and bands 1â€“5 from the table above. Percentages use all regular waves in that band. The availability column restricts the denominator to actual legal draws, including the bag and last-card filter. [Observed versus expected](Arena-AR23/weights.csv) conditions on the entire legal set. The largest absolute standardized deviation was 2.356. No objective disappeared from an eligible band. [Longest gaps](Arena-AR23/recency.csv) include Hunt on seed 669 ending at W63, available in 39 of 40 missed slots, and Survival on seed 808 ending at W99, available in 32 of 33. Across the 76 expanded slots per seed the observed minimums were four Hunts and five Survivals. Four picks from six leave real tails, especially among weight-two cards. The longest gaps include slots excluded by the current bag and ignore bosses. There is no guaranteed maximum gap. A pity draw would change the approved weights and history.

The [roster breakdown](Arena-AR23/roster.csv) counts 886,064 Jungle and 897,037 Sunscar primaries, plus 254,397 finite child obligations. Every mixed wave bought both places. The 561 early Survival rolls lasted 25 seconds, 1,220 lasted 30 and 9,543 lasted 35. Exactly 1,169 used three pulses and 10,155 used four. Hunt produced 470 singles and 10,970 pairs. The [band breakdown](Arena-AR23/marks.csv) separates promoted marks with a star. Of 22,410 marks, 7,595 were Elite. There were 759 pairs of the same species. All fifteen eligible primaries were marked at least once.

The spend was 13,608,223 of 13,720,664 (99.18%, previously 99.16%). Of 79,553 rejected trials, seven failed recipe checks and the remainder failed lead recency. [Retry samples](Arena-AR23/fallback.csv) include the invalid masks and representative fallback recipes. Fallback occurred 292 times (0.364% versus 317 or 0.395% previously). A W6 rotation can retain handedness while avoiding the teaching flank. No lead relaxation was necessary. The longest teaching streak was four. Teaching contributed all 1,281 adjacent card repeats and 181 recent lead matches. Across bosses from W6, longest same-card streak was one. No exact ordered template or lead repeated within the previous two regular encounters. Every seed produced 76 distinct expanded regular templates, previously 75â€“76. W51â€“100 produced 40,044 distinct templates in 40,160 regular slots, previously 40,017. Template identity includes group, delay, sector, ordered types, promotions and marks. [Seed samples](Arena-AR23/samples.csv) use group, sector, seconds and enemy in order. A star means Elite and an exclamation means marked.

## Controlled gameplay

[The 100-wave ledger](Arena-AR23/century.csv) uses Ranger seed 0. [The fixture](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.cs) restarts from each accepted opening, steps the real session with fixed pads and sensed actors at their simulated positions, heals by 100 each frame and applies controlled lethal guard-piercing hits after twelve seconds. No XP injection. It measures admissions and captures separately. Peak reservations reached eight and peak occupancy twelve. Live pressure reached two Elites, three ranged, two area and one support. The maximum measured concurrent price was 131. The eleven placement reports after three seconds were W3 Ambush, eight Hordes and two Elites. Delayed ordered queues released as claims cleared. All finished, with no stall on either new objective.

Ten Survival waves spent all 1,858 planned threat and released all 57 finite children. Ten Hunts spent 948 of 1,929 before the last mark. They recorded 103 deaths and avoided 981 planned threat. Four reservations were still visible in the last pre-clear samples. The whole run accounted for 1,866 kills, 225 released children, 8,939 of 8,939 XP, level 30 with 29 points, 20 bosses and 1,865 Shards due. All twenty new objectives in this seed were after cap. The pre-cap evidence comes from other seeds. `aliveAtEnd` and `pendingAtEnd` are samples before the successful step and can include its victims. `groups` counts groups that actually signalled. The difference between potential and materialized children includes unissued parents.

| Verified consecutive pair | Wave of first card |
|---|---:|
| Normal â†’ Survival | 17 |
| Boss â†’ Survival | 20 |
| Survival â†’ Elite | 37 |
| Hunt â†’ Horde | 42 |
| Hunt â†’ Survival | 48 |
| Survival â†’ Boss | 49 |
| Survival â†’ Hunt at plateau | 57 |
| Boss â†’ Hunt | 65 |
| Elite â†’ Hunt | 93 |
| Hunt â†’ Boss | 94 |

[Objective tests](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Objectives.cs) reach legal plans by seed, then step combat. On the same W9 at 125 ms per step, zero, two and maximum kills all triggered first signals at steps 1, 64 and 128, reached 1,473 XP at step 200 and left no active enemy or warning. The maximum paid 736 before expiry. Fully blocked W7/9/11/16/21 with no releases earned only the living expiry entitlement. Exact and overshot lethal shots, a pending Brood, existing warnings, missing bodies, duplicate hits, both orders of the pair, a simultaneous drain, unmarked families before and during child release and synthetic summons cover the other completion edges. Lethal exchange tests include a large on-kill heal. Earlier full-clear tests still require every child.


## Editor play and persistence

Unity 6000.3.23f1, batch PlayMode, production Boot, AR09 greybox, local JSON and disposable profiles with separate Campaign checkpoints. The [opening driver](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Mix.cs) plays every intervening wave. The [interruption driver](../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Objectives.cs) checks disk bytes at the interruption and again across teardown, re-enters from Boot, checks the admitted state before play, then plays against the stored plan. The test installs the three fixture files at the start of an independent branch. Reopening an abandoned attempt and following rest to the next opening use live files directly.

| Control | Hero and path | Cleared | Survival | Hunt |
|---|---|---:|---|---|
| first, 19 | Ranger, Marksman | 14 | 7, 11 | 8, 12 |
| other, 27 | Beastmaster, Axe Master | 14 | 7, 12 | 8, 14 |
| repeat, 19 | Dervish, Bladedancer | 12 | 7, 11 | 8, 12 |
| edges, 24 | Ranger, Marksman | 10 | 9 | 8 |

These are assisted runs. The driver teleports toward a body after 2.4 s and toward split children, places the player back near center during rest, focuses a live mark and heals by 50 below half HP. It permits ordinary attacks, companion and AI simulation before using 10,000 piercing damage on an available enemy after six seconds (eight for W5/10). It picks the path after W4. No XP injection in these sequences. All reached genuine solo Croaker on W5 and W10. W10 paid 110 cumulative Shards due. The separate seven-path probes use developed builds and controlled XP. Their injected melee, ranged and promoted rentals isolate skill interactions and do not claim a naturally attained build on each objective. The [hero probes](Arena-AR23/heroes.csv) include paired same-distance auto-fire duels at 64.480 HP and 77.376 HP. The ordinary and promoted targets fell after five and six attacks in 4.20 and 5.15 seconds, with 22.40 and 33.60 HP lost. Those isolated rentals use no scripted damage or healing. The path set is Marksman, Skirmisher, Echo Archer, Axe Master, Packleader, Soul Bond and Bladedancer.

### How to read the measurements

- [Wave ledger](Arena-AR23/gameplay.csv) combines frame samples and the opening/rest JSON. `combatSec` is the difference of authoritative combat clocks. `elapsed` ends at the post-write sample, typically one extra 50 ms rest step. `first` is first body, `hit` first sampled increase in effective damage, `hurt` HP lost, `tail` time from last observed release to that post-write sample. `peak` includes reservations. `outside` is time without any vulnerable enemy in weapon range, an approximation that ignores line of sight. `travel` includes teleports. `live` and `warnings` are last pre-transition samples. `firstKill` detects a drop from two marks to one. A negative time means no separate sample, including a one-shot or single final kill. Final death and living expiry enter recovery and rest in the same simulation step. Save acknowledgement runs asynchronously.
- [Warnings and materializations](Arena-AR23/events.csv) record relative seconds, warning ordinals and pad positions, then live IDs, species and promotions for the continuous objectives. [Accepted boundaries](Arena-AR23/boundaries.csv) give the exact planned groups, saved cooldown resources, ordinals, roles, approach, price, XP weight, history, starting stats, balances due and file digests. Negative case suffixes denote rest, where the plan already points to the successor. `nextFloats` is the Spawn, Offers, Affixes, Drops, Misc order from a cloned generator. Historical non-mixed probes use their original resource controls. The hashes identify disposable test artifacts only.
- [Interruption evidence](Arena-AR23/interruption.csv) separates paused scene exits, retry revisions, kiting, repair IDs, repeated rentals and terminal outcomes. Alongside the per-run XML, this distinguishes replay of persisted bytes in another process from same-process Boot recreation. Fault cases use an exclusive replacement conflict on the real Arena destination. No public Resume or entry route was enabled.

### Objective observations

Ranger W7 first warnings arrived at 0.050, 8.000 and 16.001 seconds. First bodies arrived at 1.050, 9.001 and 17.001. Rapid clearing never advanced the scheduled pulses. Nine kills paid 502 and expiry paid 502 at 25 seconds. W11 ended at 30 seconds with 618 + 619 XP. At W9 on seed 24 all 14 finite kills including children paid 736 and expiry paid 737. The seed-24 final partial-kill branch used one piercing hit, no automatic fire and controlled healing. It paid 68 for the kill and 1,405 at expiry, reaching 45 total kills and 74 due. The opposite W7 branch suppresses firing, uses a scripted gamepad circuit from a corner and heals to isolate motion. It traveled 75.74 m after placement and paused with 0.15 s left and nine alive. A fresh reopening, again suppressing fire, ended with no kills, live enemies and a summoned Frog. The locked clear held at rest, with no views, enemies or warnings. Retry persisted revision 15, 39 cumulative kills, 1,004 XP and 62 due. The next Boot preserved the successor and did not repay.

Seed 24 delayed Hunt's third ordinal using ten occupied places, then interrupted again with that Jackal protected. In Survival, the test interrupted with a pending Brood after one eligible kill worth 74, held group two behind capacity, and filled the 64-entry registry only while paused at halfway. This is a storage stress probe. The legal live limit remained eleven. For the cancellation case it freed a place near expiry and captured ten live bodies with one warning. It reloaded and repeated, preserving the bodies in a final controlled 250 ms snapshot with 200 ms remaining. This single oversized step exercises expiry ahead of a mature warning. It used the real ticker's boundary submission after the directly supplied snapshot. Four finite releases, no extra birth, 1,473 XP, rest and W10 Boss preview. Death and paused confirmed Finish each settled only previous credit (62 on W8 and 68 on W9). The terminal checks exercise duplicate rejection, receipt persistence after restarting Boot, retirement and Campaign Continue.

On seed 19 W8, the first three were escorts. The marked Pitcher at ordinal 4 arrived at 2.10 s. The clear used 26 of 67 threat, 1,231 XP, with one warning still sampled before success. On seed 27 W8, Bullfrog 4 died without changing Bullfrog 1's designation or granting XP. In the control the target alone died and success used 35 of 65 threat. On seed 19 W12, Scorpion 1 and promoted Mossguard 2 split 664 as 249 and 415. Both orders and the simultaneous lethal pair were exercised. The Ranger control saw first damage at 3.55 s and first death at 5.40 s. It cleared at 6.05 s with three living escorts and 57 of 92 threat delivered. The locked double clear persisted revision 25 on retry with 75 kills and 126 due. Beastmaster W14 released 46 of 107 threat, finished on the second designated death and earned zero XP at cap.

Removing the damaged Pitcher and Mossguard yielded new IDs 5 and 3 from 4 and 2, respectively, after 1.05 seconds. They returned with 26.24 and 121.28 HP. A separate accelerated loop used 250 ms snapshots, fixed AR09 pads, clear approaches and ten hostile claims to hold space for only the two marks. It asserted identical agent and view instances through 104 returns each for ordinary Scorpion and promoted Mossguard. Replacement IDs changed through 106 and 210. Markers detached before re-rent. No extra kill was recorded.


### Editor restarts and historical boundaries

The [submission log](Arena-AR23/submissions.csv) gives UTC submission, XML start and end, local results path, XML hash and the observed shelter owner PID. Jobs `old` and `historical` used separate Editor processes 6868 and 30996. The first ran the actual pre-change writer at `5e04bf6c` before editing production. The second exercised 35 stored boundaries. They include all three base heroes at W1, W4, W5 and W6, rests after W3 and W5, seven developed W5 paths and ten mixed openings. Historical seed 19 includes W6 Normal, W7 Ambush with Brood, W8 Horde, W9 Elite, W10 Croaker and W11â€“13 including the two-Elite W13. The W6â€“9 remainder went from three cards to zero. Historical W10 rightly diverges from its old W11 four-card control. The test restores the old W10 into the new composer, requires five leftovers at W11 and compares the new arrivals and cursors. Separately, a synthetic earlier W6 without expanded history preserves the old eleven rows, consumes Normal and continues through W11. Replaying a historical opening cannot redraw that opening.

For new attempts, `write` (16700) captured 40 openings and twelve objective rests. `read` (30128) exercised eight openings, including W10, and seven rests in a new Editor. Cases compare the three live files with control bytes, saved hero fields, total credit, admission and first warning/body. The next-draw probes matched on all five streams, and the same next recipe, roles, duration, bag and Spawn cursor followed. The eight replayed waves matched kills, progression, Shards due and release counts. Scripted playback still varied in damage taken, travel, first attack, target hit times and by one step on Beastmaster W8. This is deterministic composition and recovery evidence. It does not imply deterministic Unity physics.

The seed-24 control in `edges` reached W10 before a test expectation failed during a later terminal probe. `edgeRead` reopened the same W8 and W9 files in process 4840 and completed those fault cases. Other interruptions inside each reader are fresh Boot instances in that same process. Visits to a paused opening cannot grant resources or advance random state. Path tests compare movement charges, skill cooldowns, weapons, shields, pets and views, shades, ride, axes, Flow and orbit where applicable. These are representative comparisons, without a Cartesian product of every skill, hero, objective and interrupt.


A further separate reader, `repeat` (34768), reran the eight openings and seven rests from the same directory. It measured combat seconds directly, repeated Pause, Skills, tree and suspension holds, replayed the same recovery branches, and added Beastmaster W14 with one dead unmarked Brood, pending children, a synthetic summon and both marks alive. W7 and W11 cleared exactly at 25.000 and 30.000 seconds. W8 Ranger cleared at 6.150 seconds, W12 at 6.050 and W14 Beastmaster at 6.100. The repeated W8 Beastmaster clear at 4.300 was 50 ms faster than the control. RNG positions, next draws and next plans still matched. Resource strings and file digests are recorded before continuing each branch.

## Visual review

The linked frames are original JPEG frames rendered by the Editor camera. Captures used the existing panel harness at 1280 أ— 720, with 1080 أ— 720 and 1600 أ— 720 comparisons. The pause modal and gameplay canvas are captured separately. A red-orange and white double chevron on dark ink distinguishes a required enemy from the hollow Elite diamond, cyan focus, ordinary single threat arrow, red floor warning and friendly effects. In early captures the upper clamp put the tip over a Mossguard's health. The corrected marker points from beside the body when the stack has no space, reserves the lower control regions and separates the second chevron after clamping. The remaining-target and edge frames show the result.

The controlled comparison freezes two Jackal views in a static pose just after spawn. On the left is the real W8 mark, moved for the photograph. On the right is a synthetic same-type summon. Re-renting the marked agent and view as an ordinary unmarked Jackal removes the chevron, with one designation still owed. Neither extra rental participates in a live simulation step. The actual wrong-kill proof uses the planned Bullfrogs in a separate live run.

The controller can still cover an ordinary enemy and an existing level-up toast can briefly cover the player. A target partly outside the frame can be under the stage chip while the pointer remains inside. At extreme aspect ratios the existing movement stick can clip in this offscreen capture harness. These are review risks for later HUD work. Pause samples prove the panel state. The hold assertions establish frozen gameplay. The rest frames retain the existing practice stage chip. Full objective HUD work, physical safe-area insets, orientation changes and Android readability have not been verified here.

| Scenario | Camera captures |
|---|---|
| Survival, Ranger 19 | [admission](Arena-AR23/mix-first-7-entry.jpg) آ· [restored](Arena-AR23/mix-first-7-restored.jpg) آ· [first group](Arena-AR23/mix-first-7-first.jpg) آ· [second signal](Arena-AR23/mix-first-7-second.jpg) آ· [third signal](Arena-AR23/mix-first-7-third.jpg) آ· [later Elite](Arena-AR23/mix-first-11-first.jpg) |
| Survival deadline | [pause near expiry](Arena-AR23/mix-first-7-pause.jpg) آ· [corner circuit](Arena-AR23/mix-first-7-kite.jpg) آ· [no kills](Arena-AR23/mix-first-7-zero-kill.jpg) آ· [successful retry](Arena-AR23/mix-first-7-retry.jpg) آ· [late signal](Arena-AR23/mix-edges-9-third.jpg) آ· [warning pending](Arena-AR23/mix-edges-9-reserved.jpg) آ· [cancellation and rest](Arena-AR23/mix-edges-9-cancelled.jpg) آ· [next Croaker](Arena-AR23/mix-edges-10-first.jpg) |
| Hunt, Ranger 19 | [admission](Arena-AR23/mix-first-8-entry.jpg) آ· [restored pair](Arena-AR23/mix-first-12-restored.jpg) آ· [pause](Arena-AR23/mix-first-8-pause.jpg) آ· [Pitcher among escorts](Arena-AR23/mix-first-8-recovered.jpg) آ· [off screen](Arena-AR23/hunt-first-8-edge-1080.jpg) آ· [marked focus](Arena-AR23/hunt-first-8-focus-1600.jpg) آ· [escort focus](Arena-AR23/mix-first-8-escort-focus.jpg) |
| Two marks and Elite | [pair at the edge](Arena-AR23/hunt-first-12-pair-1080.jpg) آ· [above skills](Arena-AR23/hunt-first-12-edge-1080.jpg) آ· [repaired Elite](Arena-AR23/hunt-first-12-focus-1600.jpg) آ· [both in view](Arena-AR23/mix-first-12-recovered.jpg) آ· [last target](Arena-AR23/mix-first-12-remaining.jpg) آ· [clean rest](Arena-AR23/mix-first-12-rest.jpg) آ· [next ordinary wave](Arena-AR23/mix-first-13-first.jpg) |
| Other heroes | [Beastmaster and Hound](Arena-AR23/mix-other-8-recovered.jpg) آ· [marked Bullfrog](Arena-AR23/hunt-other-8-identical-1080.jpg) آ· [post-cap pair](Arena-AR23/mix-other-14-recovered.jpg) آ· [unmarked Elite](Arena-AR23/mix-other-14-remaining.jpg) آ· [Dervish](Arena-AR23/mix-repeat-12-recovered.jpg) آ· [opposite kill order](Arena-AR23/mix-repeat-12-one-left.jpg) |
| Path probes | [Axe Storm](Arena-AR23/mix-axe-master-1-cast.jpg) آ· [Dancing Blades](Arena-AR23/mix-bladedancer-1-cast.jpg) |
| Controlled comparison | [narrow](Arena-AR23/hunt-edges-8-same-spec-1080.jpg) آ· [wide](Arena-AR23/hunt-edges-8-same-spec-1600.jpg) آ· [same view unmarked](Arena-AR23/mix-edges-8-ordinary-reuse.jpg) آ· [Campaign Continue](Arena-AR23/edge-jungle.jpg) |

## Verification and reproduction

### Local procedure

1. Use the pinned Editor and a clean, unlocked main worktree. Check disk space, Unity processes, the CLI status, lock and shelter first. Hash the live inventory, keep a separate verified backup, park the originals outside the project and install disposable controls covering the three canonical files, their staging and backup names. Never run these checks on personal progression.
2. Run `dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode Soulvail` for full coverage. Set `AR21_DIR` to an existing external diagnostics directory to emit sweep, century and codec CSV. The focused set in [fixtures](Arena-AR23/fixtures.csv) covers Arena, the two HUD callers, localization, combat, AI, skills, checkpoints, settlement, campaign and timing. A full EditMode run checks additional shared callers.
3. For the historical control use an isolated clean checkout of `5e04bf6c`, its own disposable output directory in `AR17_DIR` and `SOULVAIL_AR17_PASS=write`. Select the fully qualified methods `Soulvail.Tests.PlayMode.ArenaOpeningTests.Restart`, `PathRestart` and `MixedDraw` with that same prefix. On AR23 set `AR23_HISTORY=1` and pass `read` with the historical directory. Remove the history flag for new plans.
4. For current controls choose fresh external directories in `AR17_DIR` and `SOULVAIL_CAPTURE`. Run `dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedDraw` with the pass set to `write`. Wait for process exit and verified cleanup. Hash the fixture directory. Start a new process with `read` and the same paths. Repeat with `ObjectiveEdges` and its own directory. Keep files immutable between processes. The test only changes the disposable live copies. A run without a pass uses temporary local fixtures.
5. For integration use the PlayMode fixtures in the submission ledger. The method filters select all parameters of the named methods. Always inspect the new XML, including UTC start, case names, parameters, counts and outcome. The helper's post-run fixture-name check can print â€œNo tests executed for fixtureâ€‌ on a method filter even with matching test cases. The XML was checked directly. Each PlayMode job requires an owned shelter, restoration of identical controls and an absent shelter on exit. Verify hashes before removing only the known controls, restore the original inventory and recheck all absences.
6. For a visual review compare time and group in the event ledger with the capture rows. Follow the marked Pitcher through repair, both focus states and the final award. Compare Elite, focus and Hunt indicators on the two-target run. Use the W9 cancellation pair and verify the W10 successor. Practice and tests remain sheltered. No player-facing entry point was added.

## Results and limitations

### Test submissions

| Job | Mode | Scope | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| old | PlayMode | 5e04bf6c historical control | 13 | 13 | 0 | 0 | 0 |
| initial | EditMode | Initial composition and combat | 283 | 276 | 7 | 0 | 0 |
| sweep | EditMode | Second draw and flow pass | 243 | 239 | 4 | 0 | 0 |
| historical | PlayMode | Historical file replay | 13 | 13 | 0 | 0 | 0 |
| writer | PlayMode | Initial teaching assertion | 3 | 0 | 3 | 0 | 0 |
| write | PlayMode | New three-hero controls | 3 | 3 | 0 | 0 | 0 |
| read | PlayMode | New cross-process replay | 3 | 3 | 0 | 0 | 0 |
| full | EditMode | First full EditMode | 9727 | 9616 | 19 | 1 | 91 |
| edges | PlayMode | Seed 24 control and first fault passes | 1 | 0 | 1 | 0 | 0 |
| focused | EditMode | Targeted EditMode after fixes | 1327 | 1327 | 0 | 0 | 0 |
| edgeRead | PlayMode | Seed 24 terminal and expiry replay | 1 | 1 | 0 | 0 | 0 |
| repeat | PlayMode | Three heroes, second replay | 3 | 3 | 0 | 0 | 0 |
| integration | PlayMode | Shared integration | 95 | 94 | 1 | 0 | 0 |
| rentals | PlayMode | Controlled view reuse and partial expiry | 1 | 1 | 0 | 0 | 0 |
| final | EditMode | Final full EditMode | 9728 | 9619 | 17 | 1 | 91 |
| pool | PlayMode | Ordinary and Elite re-rental after fix | 1 | 1 | 0 | 0 | 0 |

[All failing test case names](Arena-AR23/failures.csv) include early attempts and reruns. [Full baseline comparisons](Arena-AR23/baselines.csv) and the [final nonpassing rows](Arena-AR23/nonpassing.csv) compare full name, result, label and exact failure message against AR01, AR12, AR13, AR14, AR15â€“16, AR17, AR18, AR19â€“20 and AR21â€“22. Repeated jobs overlap. The fixture table gives every focused and PlayMode fixture plus Arena, relevant HUD, localization and nonpassing fixtures for full runs.

1. Initial EditMode exposed the missing restored boss bag through the century, sweep, arithmetic and disk tests. Reapply the accepted leftovers after reconstructing the boss. The new draw also moved the W6 two-Brood case and the W52 promoted case. Seeds 536 and 7 preserve these actual pressure requirements. The second pass still had the Brood cases and two Survival conditions with incidental automatic kills. The corrected probe isolates the controlled deaths by suppressing automatic fire. It retains the full-budget and exact-pulse checks.
2. The first mixed writer compared the expanded cumulative field in the teaching prefix. Teaching uses fixed counts. The check now runs from W5 and the earlier admission assertions remain. The first full run added two localization failures. The English captions now have the generated accented and padded pseudo strings. Both localization checks passed in the focused rerun.
3. The first seed-24 terminal probe attempted Finish in unpaused combat. The production guard correctly refused. The corrected test asserts that refusal, opens Pause, checks rejection without confirmation and confirms Finish. The earlier saved W8 and W9 files stayed intact.

4. Integration reproduced a health-cache error in MixedPool. Reusing an ordinal for a full-health promoted Bullfrog inherited 70.2 HP instead of its 78 maximum after an ordinary rental. Full health now clears the cached amount. Injured appointments still refresh from current HP before release, including a partial or complete support heal. The test continues to require the correct maximum on each of 104 rentals per species.

### Cost and allocation

These are desktop Unity diagnostics at 10,000,000 Stopwatch ticks per second. [Timing distributions](Arena-AR23/timing.csv) give sample counts, median, nearest-rank p95 and worst observed times in microseconds. [Codec samples](Arena-AR23/codec.csv) are raw ticks and bytes for synthetic snapshots using production plans through W60. Observed file sizes were 1286â€“5348 bytes. The separately replayed current openings and rests reached 4655 bytes. No size claim is made for every possible hero build.

| Operation | Median آµs | p95 آµs | Maximum آµs |
|---|---:|---:|---:|
| Fresh composer | 602.15 | 624.5 | 721.8 |
| Normal draw | 8.6 | 12.0 | 152.2 |
| Survival draw | 9.1 | 12.7 | 167.3 |
| Hunt draw | 10.1 | 14.0 | 205.7 |
| Fallback including retries | 4.9 | 7.5 | 17.7 |
| Plateau regular draw | 9.5 | 13.1 | 171.7 |
| Plan validation and restore | 22.2 | 39.8 | 13738.4 |
| Mean step per Survival wave | 3.763 | 4.62 | 4.62 |
| Mean step per Hunt wave | 6.311 | 8.383 | 8.383 |
| Survival completion step | 17.35 | 26.7 | 26.7 |
| Hunt completion step | 24.25 | 25.6 | 25.6 |
| First warning step | 29.05 | 52.3 | 194.6 |
| Opening capture and acknowledgement | 49.35 | 115.4 | 321.5 |
| Rest capture and acknowledgement | 50.95 | 88.2 | 257.0 |
| Session restart including hero and encounter | 1852.1 | 3544.0 | 26794.6 |
| Encode | 116.3 | 143.0 | 775.5 |
| Decode | 612.35 | 849.6 | 940.0 |
| Local replacement | 12952.45 | 15442.1 | 17323.4 |

The [prior full run](Arena-AR21-22/timing.csv) reported 1,191.9 آµs median for construction, 2,365.95 for session reconstruction and 23.7 for plan validation. The fallback filler no longer rescans every enemy choice, while still validating complete recipes. Startup samples construct new composers with a loaded catalog. They exclude cold Editor launch. Session samples include teardown and hero and plan reconstruction together. Ten waves per objective are a small sample. Disk latency and isolated slow frames are machine-sensitive.

The project GC constraint measures warmed Core code. It covers repeated 100-wave composition, 24,000 calls across assisted combat through W55, blocked and restored simulation, 104 measured Hunt repair cycles after warm-up and a measured simultaneous two-kill completion. Elapsed-time stepping, delayed pulses, kills, materialization, finite splits, silent cleanup and ordinary rest execute on these paths. The view reuse probes verify identities and subscriptions by lifecycle behavior. Rendering, file I/O, capture and test logging are outside the zero-allocation claim. This is not a device benchmark.


### Regression assessment

All 109 nonpassing EditMode rows matched each of the nine baselines. The inherited 17 failures are one LowerControlsArt count, twelve HeroGrid cases, two Palette checks and both EnemyHealthBar size cases. The final run added 25 passing cases over AR21â€“22. The 95-case PlayMode integration run initially passed 94. The isolated [pool rerun](Arena-AR23/reuse.jpg) passed after the cache fix, including 104 cycles each on Bullfrog and Mossguard. Across submissions there were 109 distinct passing PlayMode cases and no unresolved new failure. The 95-case selection was not rerun wholesale. The other PlayMode submissions cover historical compatibility, movement, warning displacement, interruption, all three heroes and the seven paths. Interactive owner-review cases and the complete unfiltered PlayMode suite were outside this run.

### Save protection and scope

Before gameplay, C had 54,969,704,448 free bytes. The live save inventory contained only one 1,242-byte profile. Campaign, Arena and the corresponding staging and backup paths were absent. Independently hashed copies and the parked original stayed outside Unity. Twelve distinct disposable controls occupied the three canonical paths and their .tmp, .bak and .backup variants. All eleven PlayMode submissions had a live Unity owner PID and verified parked controls. After a session interruption the seed-24 reader XML, clean Editor exit, missing shelter and hashes were verified directly. A later empty lock was parked outside the worktree only after checking the Editor process list, CLI and exclusive access. No running Editor was terminated.

At completion the historical 361 files, three-hero 276 files and seed-24 66 files still matched the initial fixture digests. All Unity test processes had exited. The lock and shelter were absent. Each of the twelve live controls matched before removal. The original profile was restored and matched both its initial SHA-256 and the retained independent backup. Eleven initially absent paths remained absent. No temporary gameplay files remained in the live directory. Unity telemetry and its generated TestResults.xml are separate from save data. No personal file, identifier or profile digest is in the evidence.

**AR23 complete.** The consolidated count is 18 complete and 12 remaining. G1 is owner-approved. Phase 4 is complete, Phase 5 continues, and G2 remains pending. AR24â€“25 owns the full objective presentation and hazards, subject to separate authorization. Public Arena entry and Resume remain disabled. No hero retuning, later boss work, new economy, camera changes or publishing work is included.
