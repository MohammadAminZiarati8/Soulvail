# AR15–16 · First playable Arena review

26 December 2026 · main base `53c3838a` plus this change · [Task and gate](Arena-Implementation.md#phase-3--first-playable) · Windows Editor 6000.3.23f1

## How to play the sheltered build

1. Keep all other Soulvail sessions closed. Check for an existing `PlayModeShelter` in `%USERPROFILE%/AppData/LocalLow/Soulvail/Soulvail`. If one exists, recover that earlier session before testing. Keep a separate verified copy of profile.json, run.json, arena.json and any .tmp, .bak or .backup variants. The normal Menu and Test Start are live-save surfaces.
2. In the pinned Editor, open Window → General → Test Runner → PlayMode. In `ArenaJourneyTests`, select one explicit `Review` case by hero and run that case alone. Keep the Game view in landscape. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) parks the user's files before play. The fixture briefly enters and quits Jungle to create a disposable Continue checkpoint. Wait for the bottom **G1** label. Stage 1 is the fixed floor. The label gives the wave.
3. Move using WASD or the stick, use Space for the hero move. Stop to shoot with Ranger. Try the tree with banked points. On reaching 11 choose a path for free even with base points left. Watch the floor during the short break, step across a marker and compare a hop with a tongue strike. Try moving through both breaks. Inspect the boss band and the actual HP recovered.
4. During rest press F, or open Pause and press F in combat. Y confirms Finish. N cancels, then use Resume. Try this **while wave 6 is active**. For the manual test the time limit is 15 minutes. Keep the Editor focused. The short development readout shows the paid wallet before returning Home. Quit leaves an attempt unsettled. The fixtures are disposable and have no live Resume. A living clear of 6 ends the sandbox without a payment command or a seventh plan.
5. Let Test Runner finish and restore the original files. Verify the inventory and hashes again. Do not exit the process during shelter cleanup. Repeat with another hero. The automatic `Victory` and `BossDefeat` cases drive the same scenes. The automated runs do not constitute a human playtest.

## Scope and implementation decisions

- [ArenaBossRules](../../Assets/_Project/Core/Director/ArenaBossRules.cs) classifies positive multiples of five independently from the six-wave implementation limit. Wave 5 has one group and one required appointment, ordinal 1, `boss.croaker` on bare ground. No escort, stage transition, stage reward, portal, second director or random boss draw. The plan holds the BossSpec ID. The live body uses `enemy.croaker`.
- **Phase interpretation.** [CroakerBoss.asset](../../Assets/_Project/Data/Enemies/CroakerBoss.asset) and its content validation require a single opening phase in Jungle. The user requested actual phase transitions in Arena. The Arena-only spec enables the existing two- and three-hop branches at 66% and 33% with no summons, reusing the authored 1.5 s beat. This is a material Arena encounter choice for G1 review. It changes no Campaign asset. The base threat cost is 40. The native BossPhases selects the deepest crossed threshold on a large hit. The beat rejects damage. The next Croaker action is the croak. A pre-armed impact can still fire on its own clock during a beat.
- [EnemySystem](../../Assets/_Project/Core/Ai/EnemySystem.cs) uses its SpawnBoss path, the regular factory, registry, body, colliders, aim, movement and damage. Stage stays 1. Croaker has 864 HP, 12 damage and 1.8 base speed. Native health scaling runs once at unity multipliers. No depth-five scaling, alternate damage target or Campaign XP fraction. The HUD accepts the appointed enemy ID, reads repaired HP, updates by matching damage and retires on death, despawn or end.
- [ArenaSpawns](../../Assets/_Project/Core/Director/ArenaSpawns.cs) prefers (0,0), then the safer of (−6,0) and (+6,0). After 2 s of blocked or displaced placement the scan includes the 12 baked edge entries. It prefers greater separation and resolves ties in stable order. Each exact ring needs a fresh 1.4 s. The player must be at least 6 m away, other bodies at least 2 m or the summed collision envelopes. The 0.968 m Croaker envelope includes skin. The same NavMesh sample, direct trace, cover probes and 2 m walk-out test run through release. A fully unsafe floor reports a stall beyond 3 s and waits. Safety wins over force-spawning.
- [CroakerBehaviour](../../Assets/_Project/Core/Ai/CroakerBehaviour.cs) retains the 8 m slam, 0.9 s locked ground circle, 2.5 m radius, expanding 6 m ring, 0.4 s chain gap, 1.2 s recovery, 0.8 s tongue lane at 3–9 m and native cooldowns. On this convex floor only, inset the locked landing on both axes at ±17.032 m. Move towards that fixed lock using remaining time and the actual sensed pose. The last non-dividing step cannot overshoot. Player movement after lock never retargets the fissure.
- [ArenaComposer](../../Assets/_Project/Core/Director/ArenaComposer.cs) preserves the first four recipes. Wave 6 is one bounded Normal recipe. Five then six arrivals, nine melee and two Pitchers, 50/52 pressure, nine concurrent including reservations. Both Frogs and Scorpions appear. The second group follows the shared minimum 3 s and 45% remaining or 8 s rule. Orientation draws use Spawn, avoiding the two fourth-wave approaches. No Elite, extra roster or scaling increase. The 1.08/1.04 band values are ceilings. Generation ends after 6. The four-card Restore validator stays limited to its historical scope.

## Order and ownership

The Editor-only [driver](../../Assets/_Project/Tests/PlayMode/Support/ArenaJourney.cs) generates a real first plan from the seed. ArenaScore.Prepare and the boot ArenaSaveWriter establish an acknowledged v1 opening with fresh GUID, sequence, lineage and prior best. PendingRun validates the exact slot and owner. RunInstaller gives a new practice run the seed before its draw, avoiding a second draw from the already advanced cursor. RunSession checks the resolved first plan against the fixture. The ordinary launch and live Resume guards stay closed.

1. Pause ownership and application suspension block commands, snapshot and simulation. The first resume frame after suspension is suppressed. A positive snapshot advances one elapsed clock. The same RunTicker and motor keep the existing physics synchronization order. The rest clock uses double accumulation of simulated deltas with the existing deadline tolerance. Extra time in the final step never starts a second combat step.
2. Tick existing combat, skills and timed effects. Resolve due zones, traps, rings, fissures, lanes and thorns before enemy actions, minions, pets, hawk and projectile resolution. Drain deaths and applied damage. Count positive enemy HP loss caused by friendly or pet hits once, capped at pre-hit health. Unappointed bodies can take genuine damage but cannot earn a kill. The active plan, ordinal, live ID, boss role, damage source and kill bit gate eligibility. Missing actors are rewarned with the unspent HP and a fresh ID. Despawn, self-damage, summons and cleanup cannot earn XP or a boss. Arena summon cleanup remains owner-specific.
3. Death freezes the actual totals, including valid boss credit, before XP, growth, points, sustain, clear, heal, movement or rest. Work already resolved in that tick counts. Future impacts leave with the world. A confirmed Finish drains any already resolved physics reports without simulating another frame. Generic End, unload and disposal have no terminal outcome.
4. Living kills drain the integer allocation through LevelTracker. Level growth preserves missing HP. Tree synchronization precedes HealForKills. On the final required kill retire outgoing attacks, dead targets, warnings and hostile work once. Complete the score, then heal `min(missing HP, 0.15 × current derived maximum)` on boss clear only. Health.Heal returns the actual increment. Shields have separate ownership. No pet revive. Draw a preview and begin 2.5 s ordinary or 6 s boss rest. Reached advances at admission alone. Movement, timers and existing companion recovery continue on simulated time.
5. Outside Tick the sheltered fixture writes the actual boundary totals, resolved plan and validated basic build at each edge, sequentially through ArenaSaveWriter. The live terminal supplies outcome and score. Only ArenaSettlement through ProfileStore mutates the wallet, best and receipt. Home retires only the acknowledged matching result. No production capture, hero-specific timers, replay, interruption journal or provider is present. These disposable writes establish valid predecessors for settlement. They are unsuitable for restoring a run.

## Score and progression

| Last event | Reached / cleared | Bosses | Calculation | Base due |
|---|---|---:|---|---:|
| Fourth rest, confirmed Finish | 4 / 4 | 0 | 4 × 5 | 20 |
| Die or Finish before killing Croaker | 5 / 4 | 0 | 4 × 5 | 20 |
| Lethal trade | 5 / 4 | 1 | 4 × 5 + 25 | 45 |
| Living victory, Finish in rest | 5 / 5 | 1 | 5 × 5 + 25 | 50 |
| Finish or die in active 6 | 6 / 5 | 1 | 5 × 5 + 25 | 50 |
| Controlled clear of 6, practice limit | 6 / 6 | 1 | 5 × 5 + 25 + 6 | 56 accrued |

The allocation is 81 / 130 / 313 / 475 / 418 / 792. Cumulative 81 / 211 / 524 / 999 / 1,417 / 2,209 reaches 3 / 5 / 8 / 11 / 13 / 16. The solo receives the entire 418 once. Job f carried 0.4817047 at 11 and 0.6823425 at 13. In active 6 the first kills in this sample added 70 each. Choosing a path costs zero. Earned points equal level minus one, including spent ranks. The cap remains 30 with 29 earned points. No native 300 XP, overflow payment or passive rest XP.

## Coverage by path

The controlled [ArenaFlowTests](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.cs) use the ordinary session and real catalog. Opening damage is controlled, XP comes from consuming appointments. At level 11 the path is free with all 10 points banked. The test buys four ranks in each of two skills, puts the active in Manual and requests slot 0. Six simulated seconds with close-range enemy senses exercise the ordinary attack, passive, companion and skill pipeline. Damage below is the **combined** HP loss before controlled cleanup. The probe does not attribute every point to a particular skill. The controlled finishing hit permits a common carry check even for low output and uses no extra levels. All seven enter 6 with their explicit choice, eight purchased nodes, four banked points, equipped IDs, Manual order, Auto flag, same runner and same pet system. No definitions changed.

| Hero / path | First four ranks | Next four ranks | HP lost from 864 in 6 s | Carry |
|---|---|---|---:|---|
| Ranger · Marksman | Steady Aim | Rain of Arrows | 240.24 | pass |
| Ranger · Skirmisher | Running Shot | Ricochet Shot | 113.10 | pass |
| Ranger · Echo Archer | Echo Arrow | Mirror Image | 279.24 | pass |
| Beastmaster · Packleader | Pack Hounds | Howl | 169.92 | pass |
| Beastmaster · Axe Master | Long Arc | Hurl | 95.40 | pass |
| Beastmaster · Soul Bond | Deep Bond | Maul | 129.60 | pass |
| Dervish · Bladedancer | Blade Mastery | Fan of Blades | 324.24 | pass |

Complementary cases cover the level-10 lock, free and delayed choice, partial and capped builds, all purchases with controlled grants, Manual Volley, shade lifetime, shot sequence, charges, Hound proximity and fallen state, mounted expiry, axe cancellation without a catch, Battle Rhythm, orbit contacts, combo, Flow and Trance. Resource-specific tests include earlier ordinary rests using the same cleanup. The seven cases above apply that cleanup across the actual boss boundary. Only three of the paths are represented in the full scene victories.

## Combat, recovery and replay probes

- At 1.3999 s the reservation is still empty. Entering it cancels that exact marker. Moving a pet onto the alternate forces another full warning. Crossing centre by ±1 cm repeatedly used to alternate the ±6 m markers indefinitely. The expanded scan now releases safely. At the corner in the Unity pilot, a stationary target at (17.49, 17.49) took 12 from a hop with the sensed body at (16.52, 16.52). Separate Core tests lock all four corners and a side, then move the target. Dynamic bodies can prevent the model from reaching the precise centre of its ground impact.
- Loss after 80 damage rewarns and restores 784 HP with a new increasing ID. Extra bosses, summons, old IDs and repeated hits cannot substitute for ordinal 1. Health, hit immunity and deepest threshold are checked with 300 and 610 damage. A kill request during immunity has zero effect. A vulnerable death retires work on movement, wind-up and recovery. A released projectile, tongue lane or fissure already due in the same step can still kill the player. A later impact cannot. In this content ZoneSystem heals players or burns enemies. It has no player-damaging zone type. Fissures, lanes and expanding rings are the timed hostile ground effects.
- Controlled deficits include 0, 1, 14 and 80 missing HP and 1 HP remaining. The test fills to the modified maximum before setting the deficit, adds 25% maximum for the sustain cases and composes flat kill healing with base healing. Growth preserves the deficit, kill sustain reduces it first and only the remainder can be recovered. Shield grants of 7 and 9 survive. A dead player gets none of the three increments. A fallen Hound remains fallen. Ending during cleanup prevents recovery. After the living clear, 35 × 0.17 s leaves 0.05 s. Zero delta changes nothing. A further 0.051 admits exactly once.

## Repeatability and cost

The 1,000-seed [composer sweep](../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) replays from the historical four openings. The fifth plan makes zero draws. The sixth uses one to eight Spawn draws, followed by deterministic fallback if necessary. The next value agrees after restoring 4 and resolving 5 and 6. Offers, Affixes, Drops and Misc stay on their original cursors. The controlled six-wave replay compares complete frames twice per seed including all five streams, score, warnings, releases, level, points and XP. A third pass blocks placements, enters a marker and inserts zero deltas in rests. The time changes. The plans, admission cursors and final streams agree.

| Seed | Baseline / repeat (s) | Delayed (s) | Next Spawn integer below 1,000,000 |
|---:|---:|---:|---:|
| 0 | 41.650 | 46.000 | 90061 |
| 9 | 41.300 | 45.650 | 951545 |
| −505 | 41.300 | 45.650 | 81487 |

Each has one floor, six starts, six clears, 40 kills and 2,228 effective HP damage (984 + 864 + 380) despite large controlled hits. These are logic traces. Unity navigation, frame durations and contact are variable.

Cold start constructs the spec, phase list, fixed wave storage, 18 or fewer warmed ordinary rentals, a separate reserved boss body with modifier capacity, and one BossBehaviour with its native Croaker state machine. All registrations still use the same capacity and ID sequence. The reserved body stays out of the ordinary free stack even during repair. Admission reinitializes it and resets the graph. Ordinary Campaign SpawnBoss still builds on demand. No extra physics sync. No save operations inside Core Tick. The existing bounded view pools and visual factories remain in use. The test readout, logging, screenshots, scene loading and v1 disk boundaries allocate outside that contract.

## Editor runs

The automatic [scenarios](../../Assets/_Project/Tests/PlayMode/ArenaJourneyTests.cs) use Unity scenes, real adapters and a queued gamepad. The inputs have access to enemy coordinates and telegraph events. They are more precise than a player reading pixels. The three winning routes use ordinary frame time (`SOULVAIL_G1_NORMAL=1`, capture delta 0, normal speed outside menus). Defeat, restart and controlled cases use 0.05 simulated seconds per frame for repeatable input. Set `SOULVAIL_CAPTURE` to an empty directory for optional bounded JPEG output. The evidence is a sequence of selected frames, not a continuous recording.

### Combat decisions

All main attempts start at level 1 on seed 9. Six base nodes come through the normal TakeNode command as points arrive. The driver opens the production tree in the fourth rest, previews and selects the free path with four points left, buys four ranks through the panel and closes it. Level and bank are checked at each clear. At 11 that is six spent plus four banked before the path purchase. At 13 it is ten spent plus two banked. The three normal journeys have no injected XP, damage, heals, immunity, warps, cooldown changes or forced kill. A separate set deliberately loses by closing with the boss instead of dodging. The losses are real combat with poor tactics.

| Hero | Base | Path | Settings and intent |
|---|---|---|---|
| Ranger | Volley III, Quick Draw III | Marksman · Steady Aim IV | Auto Volley. Approach to 10 m. Roll on nearby opening enemies and stop to fire. Constant movement on the loss attempt suppresses bow fire. |
| Beastmaster | Heavy Edge, Swift Hands, Cleaving Return, Sharp Claws, Feral Bite, Pounce | Axe Master · Long Arc IV | Default Auto, Hound and returning axes. Close to 5.5 m. The pet can still attack while the hero moves. |
| Dervish | Crosswind III, Flow III | Bladedancer · Blade Mastery IV | Manual Crosswind on the win, cast within 7 m. Approach then sidestep near packs. The loss route keeps default Auto and pursues to 1.5 m. |

The win driver moves toward the centre between packs, seeks (0,−7) before Croaker, steps across the attack line on a tell and requests the movement skill around 0.53 s after lock. It opens Pause and Skills, tests conflicting ownership, opens the tree and sends application pause/resume at each new combat and rest, separately for the boss warning, body and both beats. Assertions compare simulated time, score, position, HP, movement cooldown, rest remaining, warning count, attack counts and AI timer. Recovery is synchronous inside the clear tick. The driver freezes on the first frame after that transaction. A Core callback tests interruption inside cleanup. The script confirms Finish from Pause after at least four seconds and a real wave-6 kill.

Win and loss rows are from job f. Repeat rows are normal-speed victories in job i after the player bar fix. Both runs included the seed 16 restart, with identical outcomes. The tables use seconds. Rest deadlines admit on the first simulation step at or beyond the deadline. Choice happens at the same simulated time as the fourth clear. Menu wall time includes automation, captures in the tree and suspension probes. It excludes loading and human deliberation. Attacks count PlayerAttacked and CrescentStarted, casts count SkillCast. Distance sums sampled position changes. HP lost excludes blocked damage and overkill. Boss duration includes the exact warning. Subtract the body timestamp from the end timestamp for time facing the live boss. The pre-hit HP sample is the EnemyDied callback before XP, sustain and healing.

### Simulated seconds from the first admission

| Route | Combat 1 / 2 / 3 / 4 | 11 and choice | Admit 5 | Body | Wave 5 duration | Kill or death at | Admit 6 | Active 6 |
|---|---|---|---|---|---|---|---|---|
| Ranger win | 16.482 / 14.153 / 16.553 / 22.752 | 77.457 | 79.957 | 81.364 | 39.129 | 119.086 | 125.098 | 4.001 |
| Beastmaster win | 9.162 / 17.573 / 15.735 / 18.887 | 68.892 | 71.392 | 72.804 | 40.142 | 111.534 | 117.550 | 4.933 |
| Dervish win | 9.041 / 13.450 / 18.131 / 21.567 | 69.744 | 72.244 | 73.648 | 26.415 | 98.659 | 104.666 | 4.000 |
| Ranger repeat | 16.499 / 14.117 / 16.550 / 22.767 | 77.432 | 79.932 | 81.341 | 39.158 | 119.090 | 125.102 | 4.000 |
| Beastmaster repeat | 9.151 / 17.550 / 15.700 / 18.885 | 68.807 | 71.323 | 72.731 | 41.289 | 112.612 | 118.620 | 4.850 |
| Dervish repeat | 9.001 / 13.467 / 16.235 / 18.250 | 64.470 | 66.971 | 68.378 | 27.120 | 94.090 | 100.099 | 4.000 |
| Ranger loss | 17.000 / 14.650 / 15.900 / 23.200 | 78.250 | 80.750 | 82.150 | 43.150 | 123.900 | — | — |
| Beastmaster loss | 9.650 / 17.850 / 16.500 / 21.100 | 72.600 | 75.100 | 76.500 | 45.750 | 120.850 | — | — |
| Dervish loss | 10.850 / 15.850 / 18.050 / 20.050 | 72.300 | 74.800 | 76.200 | 11.400 | 86.200 | — | — |

### Wall time in scripted menus and activity

| Route | Choice wall s | Total hold wall s | Elapsed s | Combat s | Metres | Attacks / casts | Hop / Lash tells | 66% / 33% at s |
|---|---|---|---|---|---|---|---|---|
| Ranger win | 0.197 | 1.681 | 129.099 | 113.070 | 174.5 | 96/20 | 7/4 | 92.664 / 106.200 |
| Beastmaster win | 0.180 | 1.710 | 122.483 | 106.432 | 210.8 | 49/4 | 8/4 | 84.335 / 97.385 |
| Dervish win | 0.291 | 2.174 | 108.666 | 92.603 | 231.1 | 107/15 | 6/2 | 80.644 / 89.576 |
| Ranger repeat | 0.194 | 1.600 | 129.102 | 113.090 | 174.7 | 96/20 | 7/4 | 92.640 / 106.190 |
| Beastmaster repeat | 0.178 | 1.648 | 123.470 | 107.425 | 214.4 | 49/4 | 9/4 | 84.260 / 97.294 |
| Dervish repeat | 0.179 | 1.666 | 104.099 | 88.072 | 217.6 | 102/15 | 6/2 | 76.090 / 84.990 |
| Ranger loss | 0.148 | 0.148 | 123.900 | 113.900 | 187.7 | 61/11 | 6/0 | — |
| Beastmaster loss | 0.142 | 0.142 | 120.850 | 110.850 | 243.4 | 31/2 | 8/0 | 108.100 |
| Dervish loss | 0.139 | 0.139 | 86.200 | 76.200 | 176.1 | 88/2 | 2/0 | 82.750 |

### Boss HP accounting

| Route | Entry HP | Dealt | Taken | Before final hit | Growth | Sustain | Heal | At 6 |
|---|---|---|---|---|---|---|---|---|
| Ranger win | 69.000 | 864.00 | 24.00 | 45.000 | 5.4 | 0 | 18.360 | 68.760/122.400 |
| Beastmaster win | 118.000 | 864.00 | 28.50 | 89.500 | 6 | 0 | 20.400 | 115.900/136.000 |
| Dervish win | 106.000 | 864.00 | 24.00 | 82.000 | 6 | 0 | 20.400 | 108.400/136.000 |
| Ranger repeat | 69.000 | 864.00 | 24.00 | 45.000 | 5.4 | 0 | 18.360 | 68.760/122.400 |
| Beastmaster repeat | 118.000 | 864.00 | 28.50 | 89.500 | 6 | 0 | 20.400 | 115.900/136.000 |
| Dervish repeat | 130.000 | 864.00 | 24.00 | 106.000 | 6 | 0 | 20.400 | 132.400/136.000 |
| Ranger loss | 69.000 | 0.00 | 69.00 | 0 at death | 0 | 0 | 0 | 0 |
| Beastmaster loss | 94.000 | 406.35 | 94.00 | 0 at death | 0 | 0 | 0 | 0 |
| Dervish loss | 18.000 | 364.32 | 18.00 | 0 at death | 0 | 0 | 0 | 0 |

### Actual terminal facts and persisted balances

| Route | Reached / clear | Kills / bosses | Dealt / taken | HP | XP / carry | Level / bank | Due | Wallet |
|---|---|---|---|---|---|---|---|---|
| Ranger win | 6/5 | 31/1 | 1920.00/72.00 | 68.760/122.400 | 1557/140.682343 | 13/2 | 50 | 550 |
| Beastmaster win | 6/5 | 30/1 | 1884.00/40.50 | 115.900/136.000 | 1487/70.68234 | 13/2 | 50 | 550 |
| Dervish win | 6/5 | 30/1 | 1884.00/48.00 | 108.400/136.000 | 1487/70.68234 | 13/2 | 50 | 550 |
| Ranger repeat | 6/5 | 31/1 | 1920.00/72.00 | 68.760/122.400 | 1557/140.682343 | 13/2 | 50 | 550 |
| Beastmaster repeat | 6/5 | 30/1 | 1884.00/40.50 | 115.900/136.000 | 1487/70.68234 | 13/2 | 50 | 550 |
| Dervish repeat | 6/5 | 31/1 | 1920.00/24.00 | 132.400/136.000 | 1557/140.682343 | 13/2 | 50 | 550 |
| Ranger loss | 5/4 | 28/0 | 984.00/117.00 | 0.000/117.000 | 999/0.4817047 | 11/0 | 20 | 520 |
| Beastmaster loss | 5/4 | 28/0 | 1390.35/130.00 | 0.000/130.000 | 999/0.4817047 | 11/0 | 20 | 520 |
| Dervish loss | 5/4 | 28/0 | 1348.32/130.00 | 0.000/130.000 | 999/0.4817047 | 11/0 | 20 | 520 |

### Fresh seed 16 after Home and receipt reload

| Hero | Reached / clear | Elapsed s | Kills | Dealt / taken | XP / carry | Level / bank | Due | Wallet |
|---|---|---|---|---|---|---|---|---|
| Ranger | 1/0 | 24.600 | 0 | 0.00/90.00 | 0/0 | 1/0 | 0 | 550 |
| Beastmaster | 1/0 | 29.650 | 1 | 99.00/100.00 | 17/17 | 1/0 | 0 | 550 |
| Dervish | 4/3 | 64.800 | 24 | 848.00/124.00 | 787/124.510117 | 9/8 | 15 | 565 |

### Settlement, separation and controls

The prior per-hero best is 3. Each loss on 5 pays 20 into 500, ending at 520 with best 5. Each Finish in active 6 pays 50 into 500, ending at 550 with best 6. The new attempts have a new identity, zero opening totals and previous best 6. They spend no points and deliberately walk into danger. Their receipts preserve the record. No bonus or provider participates.

Separate **controlled** scene cases use real damage APIs with oversized hits to isolate edge ordering. They never assign score or a wallet result. Each successful terminal checks that input is disabled, RunEnded occurs once, the five live boss cue counts are zero, the band is down and there is no legacy completion, snapshot or ShardsAwarded event.

| Trigger | Reached / cleared / bosses | Expected → observed due | Observed wallet |
|---|---|---|---:|
| Ordinary rest after 4 | 4 / 4 / 0 | 20 → 20 | 520 |
| Pause on boss materialization | 5 / 4 / 0 | 20 → 20 | 520 |
| After a corner landing, partial fight | 5 / 4 / 0 | 20 → 20 | 520 |
| Both lethal hits in one drain | 5 / 4 / 1 | 45 → 45 | 545 |
| Living victory, 0.05 s left on rest | 5 / 5 / 1 | 50 → 50 | 550 |
| Controlled death when first wave-6 body arrives | 6 / 5 / 1 | 50 → 50 | 550 |
| Quit in a displaced warning | Active opening retained | no transaction | 500 |

The lethal exchange freezes 29 kills, 1,848 damage, 999 XP, level 11 and 10 banked with zero health, growth or recovery. The full-health controlled win goes from 117 to 122.4 by growth, zero sustain and zero boss heal. The rest case remains level 13 with 12 unspent and no path.

Each boundary is acknowledged before the next and compared to a fresh read of the Arena slot. A repeat command, duplicate terminal commit, Retry, Menu reload, root restart and repeated retirement cannot pay twice. A stale paid stamp cannot retire or write over the next attempt. Assertions cover the exact receipt GUID, hero, sequence, lineage, reached record, unchanged prior permissions, selection, locale, haptics, hint, stage records, discovery and place completion. A genuine Jungle seed 15016 opening survives byte comparisons at every write and at Home. Each victory series then uses the actual Continue control to reach stage 1 with the same seed and retained wallet. The fixture starts unlocked to satisfy launch policy. Independent access and campaign tests supply negative unlock proof and real Jungle stage-5 coverage. The scenario itself cannot demonstrate a false-to-true unlock on a locked profile.

## G1 review frames

The first fifteen rows are ordered gameplay captures from the three normal-speed repeat victories in job i. Open a column from top to bottom. Images are 1280 × 720 landscape. The last three rows come from the separate fixed-step fresh launch (i) and losses (f). The receipt is verified against the file, with the amount rendered in a temporary development label.

| Moment | Ranger | Beastmaster | Dervish |
|---|---|---|---|
| Opening | [Ranger](Arena-AR15-16/ranger-win-opening-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-opening-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-opening-720.jpg) |
| Level 11, 2.5 s remaining | [Ranger](Arena-AR15-16/ranger-win-rest4-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-rest4-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-rest4-720.jpg) |
| Free choice | [Ranger](Arena-AR15-16/ranger-win-choice-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-choice-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-choice-720.jpg) |
| Purchased ranks | [Ranger](Arena-AR15-16/ranger-win-ranks-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-ranks-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-ranks-720.jpg) |
| Exact circle | [Ranger](Arena-AR15-16/ranger-win-warning-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-warning-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-warning-720.jpg) |
| Materialization and health | [Ranger](Arena-AR15-16/ranger-win-arrival-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-arrival-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-arrival-720.jpg) |
| Locked hop | [Ranger](Arena-AR15-16/ranger-win-hop-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-hop-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-hop-720.jpg) |
| Landing and ring | [Ranger](Arena-AR15-16/ranger-win-landing-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-landing-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-landing-720.jpg) |
| Lash lane | [Ranger](Arena-AR15-16/ranger-win-lash-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-lash-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-lash-720.jpg) |
| First transition | [Ranger](Arena-AR15-16/ranger-win-phase1-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-phase1-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-phase1-720.jpg) |
| Second transition | [Ranger](Arena-AR15-16/ranger-win-phase2-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-phase2-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-phase2-720.jpg) |
| Level 13 and recovery | [Ranger](Arena-AR15-16/ranger-win-victory-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-victory-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-victory-720.jpg) |
| Reposition in the long rest | [Ranger](Arena-AR15-16/ranger-win-rest5-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-rest5-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-rest5-720.jpg) |
| Wave 6 | [Ranger](Arena-AR15-16/ranger-win-six-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-six-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-six-720.jpg) |
| Confirmed Finish and wallet | [Ranger](Arena-AR15-16/ranger-win-paid-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-win-paid-720.jpg) | [Dervish](Arena-AR15-16/dervish-win-paid-720.jpg) |
| After Home with seed 16 | [Ranger](Arena-AR15-16/ranger-early-fresh-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-early-fresh-720.jpg) | [Dervish](Arena-AR15-16/dervish-early-fresh-720.jpg) |
| Separate loss, still fighting | [Ranger](Arena-AR15-16/ranger-loss-last-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-loss-last-720.jpg) | [Dervish](Arena-AR15-16/dervish-loss-last-720.jpg) |
| Death and wallet | [Ranger](Arena-AR15-16/ranger-loss-paid-720.jpg) | [Beastmaster](Arena-AR15-16/beastmaster-loss-paid-720.jpg) | [Dervish](Arena-AR15-16/dervish-loss-paid-720.jpg) |

The controlled corner sequence shows the [approach](Arena-AR15-16/ranger-corner-hop-720.jpg) and [impact](Arena-AR15-16/ranger-corner-landing-720.jpg). Compare the paid outcomes for a [trade](Arena-AR15-16/ranger-trade-paid-720.jpg), [late Finish](Arena-AR15-16/ranger-rest-paid-720.jpg) and [death in 6](Arena-AR15-16/ranger-sixDeath-paid-720.jpg).

## G1 observations

The first normal-speed pass in job f put the free choice at 77.457 / 68.892 / 69.744 s (Ranger / Beastmaster / Dervish). [AR14](Arena-AR14-Verification.md) had 94.363 / 81.312 / 69.509 s with a different input policy and a survival aid used by Ranger. Removing that aid did not bring these runs close to the proposed 150–210 s range. The fixed 999-XP threshold still means a fast opening gives a fast specialization. The next 2.5 s of gameplay admits the boss regardless of how long a player thinks in the tree. First clear at 119.086 / 111.534 / 98.659 s is also well ahead of the proposed 210–300 s. A second set reached 11 at 77.432 / 68.807 / 64.470 s and cleared at 119.090 / 112.612 / 94.090 s. No tuning was made. These are selected scripted outcomes on one layout seed, with no estimate of human success rates.

- Stopping matters. Ranger dealt zero to the boss when constantly moving in the loss attempt. Spacing out the normal shots and using the roll to interrupt pursuit made the whole run possible. At 45 HP before the winning hit, the 18.36 heal alone bought more than one 12-damage hit. The remaining deficit was 53.64 HP.
- Hound pressure continued during movement. Beastmaster's loss still dealt 406.35 to the boss and the win needed only 28.5 HP of boss damage taken. Moving while the Hound works and returning axes connect deserves human comparison with aggressive close play.
- Dervish travelled the furthest and cleared the boss fastest in this sample. The loss approach spent nearly all the health before the boss. Manual Crosswind and movement with safe gaps look promising. Route, casts and movement changed together, so this cannot isolate the cause.
- The short break moves the hero off the last pack without time for a full crossing. A paused tree takes none of the break. The long break allowed a return towards open space. Measured from clear to admission, it took 6.012 / 6.016 / 6.007 s with the variable simulation steps. Recovery made a visible difference for all three and never erased the whole deficit. A more damaged hero still has to choose between the 50 already earned and going into 6.
- The three central warning positions all appeared in job f, at X = +6, −6 and 0. The warning lasted 1.407 / 1.412 / 1.404 s. The second run set used +6, −6 and −6 with 1.409 / 1.408 / 1.407 s. Moving perpendicular to the telegraph was effective in the open. An expanding ring can still reach a hero who avoids the landing. The corner route had fewer directions to exit. Dust and the animated model can extend visually beyond the edge even though the body and damage centre remain inside.
- Inspecting full frames and downscaled landscape sheets at about 375 pixels wide, the body, bar, red landing circle and Lash lane were distinguishable. At the top the boss can overlap its band. At the bottom the body or a pack can be partly behind the skill buttons, development text or stick. White damage flashes and a dimmed phase band can coincide with a pending lane. The spawn marker and small numeric labels are easier to miss at phone scale. The greybox, camera and shipped art remain unchanged. The stage badge still says 1. Only the G1 label reports the logical wave.

**Recommendation for the owner.** Play one run per hero without consulting the timings. Check whether a stationary Ranger has convincing shooting windows, whether the companion makes retreat too safe and whether a late Dervish sidestep reads correctly. Compare a centre dodge with a corner escape, try the tree in the 2.5 s rest, then decide whether the longer break earns its six seconds. Record the first point at which a cue disappears behind the controls. Treat pacing and the Arena-only phased Croaker as review decisions before authorizing AR17. Leave numerical changes for matched playtests and the later balance work.

## Verification record

Windows Unity 6000.3.23f1 was closed and the worktree unlocked before batch launch. Tests used the real Editor with graphics, on 26 December 2026. Job names refer to `Logs/UnityChecks/G1-<letter>` locally. All times below are UTC. Each XML began after its recorded submission and contained matching cases. Jobs overlap in coverage.

| Job | Submitted | XML start → end | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| a Edit | 13:33:12 | 13:33:58 → 13:34:01 | 180 | 180 | 0 | 0 | 0 |
| b Play | 13:37:29 | 13:37:49 → 13:50:25 | 6 | 0 | 6 | 0 | 0 |
| c Edit | 13:50:30 | 13:51:15 → 13:51:28 | 370 | 369 | 1 | 0 | 0 |
| d Play | 13:51:43 | 13:52:01 → 14:00:10 | 13 | 6 | 7 | 0 | 0 |
| e Edit | 14:00:15 | 14:01:00 → 14:01:14 | 442 | 435 | 7 | 0 | 0 |
| f Play | 14:01:29 | 14:01:55 → 14:15:43 | 13 | 13 | 0 | 0 | 0 |
| g Edit | 14:15:49 | 14:17:21 → 14:18:55 | 9449 | 9340 | 17 | 1 | 91 |
| h Play | 14:19:02 | 14:19:17 → 14:31:48 | 108 | 104 | 4 | 0 | 0 |
| i Play | 14:31:54 | 14:32:10 → 14:39:57 | 3 | 3 | 0 | 0 | 0 |
| j Edit | 14:40:01 | 14:40:52 → 14:41:07 | 623 | 623 | 0 | 0 | 0 |
| k Play | 14:41:30 | 14:41:47 → 14:43:50 | 4 | 3 | 1 | 0 | 0 |
| l Play | 14:44:06 | 14:44:22 → 14:44:37 | 1 | 0 | 1 | 0 | 0 |
| m Play | 14:45:11 | 14:45:26 → 14:46:26 | 3 | 3 | 0 | 0 | 0 |

### What changed after failed checks

- **a** covered the composer, spawns, live flow, score and Croaker AI. **b** ran BossDefeat and Victory on Ranger, Beastmaster and Dervish. All six reached the simulation limit at 340.05 s. Ranger kept kiting out of its own firing windows in 3. The other four reproduced a genuine oscillating centre reservation in 5. The fix widens the safe search after two seconds, with a deterministic regression case. Only the scripted inputs changed for Ranger.
- **c** added XP, phase, settlement and StageFlow coverage. `LivingRecoveryAfterGrowthAndSustain("ranger",-1,3,0)` assumed increasing maximum HP refilled the current amount during setup. The corrected test fills before creating the 1 HP fixture and still checks 1 HP and both sources of sustain.
- **d** included the seven controlled scene edges. Ranger lost in 4 at 92.4 s, 26 kills and 889 XP in both BossDefeat and Victory. The next script stops at a longer range and uses the ordinary roll. The five ControlledEdges cases pause, rest, trade, sixDeath and quit checked the replacement after 0.1 s, earlier than the 0.35 s signal interval. They now allow up to one simulated second, still require a newer warning and no body, and check a further full 1.4 s. The two other heroes won and lost in separate attempts. Their fixed-step pilot clear times were 115.3 and 98.9 s. These pilots are excluded from normal-speed pacing.
- **e** added view, body, ring, lane and centre-crossing coverage. Separating the prebuilt Croaker rental from the free stack exposed first-use Stat list growth. `ActiveEffectsAcrossAllRestsDoNotAllocate` and `WarmCombatIncludingDrawsAndTerminal` failed on all three heroes. Reserve the three modifier slots at setup before scaling runs on admission. `ExactBossWarningDisplacesBeforeReleaseAndRepairRetainsDamage` added a debug body during repair but expected release despite the solo cap. Assert the delay, remove the unrelated actor, then verify the repaired body is distinct and still owes its original HP. No allocation threshold or encounter cap changed.
- **f** passed the corrected 13 scene cases. Full-size inspection exposed a presentation issue outside those assertions. The player health text displayed growth but missed subsequent healing. For example, Beastmaster showed 96/136 while the session had 115.9. HudPresenter now refreshes the player bar and digits on ArenaWaveCleared after healing. The win driver also asserts the displayed fraction during the long rest.

- **g** checked all EditMode fixtures. It preceded the HUD redraw fix. **h** covered 16 ArenaCombat, 2 ArenaRouting, 3 ArenaWarning, 1 AxeMasterPause, 2 AxeMasterVisual, 5 BeastmasterEntry, 15 BootSmoke, 13 DervishVisual, 21 FrameOrder, 3 GreyboxTraversal, 6 PoolingLifecycle, 3 RunBody, 17 SaveShelter and 1 ReviewKeys. Four new assertions failed. `ArenaCombatTests.FourWaves` on all three heroes compared a tuple with ArenaRunPhase against one with nullable ArenaRunPhase. Both printed (Rest, 5, Boss, 2.5), but the types differed. Use the same nullable type. `ArenaJourneyTests.ReviewKeys` missed F. Like BondG5Tests, a synthetic keyboard in the unfocused batch Editor requires routing events to Game view. The test checks receipt of each key and temporarily routes the keyboard in memory. No project asset changed.
- **i** repeated all three normal-speed victories with the health-bar assertion, including early losses after Home and actual Continue. Session HP on the first frame of the boss rest was 68.76, 115.9 and 132.4. The captured whole-number labels read 69, 116 and 132. **j** passed 623/623 including the 442 from e, EnemyRegistry, EnemySystem, AxeMasterReward, HP and boss bars, HUD layout, Dervish HUD and table localization.
- **k** reran those four failures. All three FourWaves cases passed. ReviewKeys delivered F, N, Y, F, Y as intended and reached wallet 505. The original InputSettings object was gone in finally. **l** moved restoration before Home and still failed ReviewKeys. The installed InputManager setter calls DestroyImmediate on its transient HideAndDontSave default when replaced. The fix borrows only that transient object, restores the two fields in finally and checks identity and values. A persistent settings asset instead uses a temporary clone. This is confined to the keyboard test.
- **m** passed ReviewKeys and both ArenaRouting cases. The temporary keyboard produced 505 after a cancelled and then confirmed Finish in the first ordinary rest. All 121 distinct PlayMode cases in f and h have a passing result across the runs including targeted reruns. This is not a single 121-case run. The older FourWaves integration test permits a low-health aid and ControlledPath uses direct XP. Neither supplies the unassisted win or defeat rows above.

### Scope and compatibility

Full EditMode was justified by the shared registry return path, EnemySystem boss creation and the run lifecycle. Job g passed all 109 ArenaFlow, 11 ArenaComposer, 37 ArenaSpawns, 4 ArenaXp, 38 ArenaScore, 54 ArenaSettlement, 63 ArenaDisk, 2 ArenaReload, 11 ArenaSnapshot and 29 ArenaLaunch cases. The existing injected recovery and payment cases include interrupted writes and receipt recovery. Scene-level cases also exercise boot recovery of a prepared or unpaid attempt.

Coverage includes EnemyRegistry 17, EnemySystem 32, CroakerBehaviour 19, BossPhases 24, BossDispatch 8, CroakerBody 5, CroakerModel 4, ArenaView 64, ArenaPool 22, SkillRunner 71, StageFlow 77, StageXpAllocation 8, CampaignBossXp 10, CampaignProgression 8, AxeMasterReward 9, WaveComposer 27, TestStart and its panel 10 each and ResumeFlow 50. Jungle's single phase is unchanged. The stage-5 victory, mutual death, nonqualifying defeat, Quit and unlock latching cases run against the existing Campaign rules. Descent keeps its own composer, streams, scaling and director. The evidence covers specific regression cases and the Jungle Continue control. No complete Descent or Jungle campaign playthrough was performed.

The ceiling for wave 6 is nine including reservations and at most two Pitchers. Wave 5 needs one boss and a single warning. BossViews provides one beat, four rings, eight fissures, four tongues and four landing bursts. The native chained hops have a 0.4 s gap in addition to the 0.9 s wind-up. The six-wave and active-effect checks use AllocationAssert.None across 1,400 post-warm-up iterations per hero. Other checks exercise both phase beats and real close-range automatic attacks. Scene reloads verify disposal of the old event hub, cleared dangerous views and fresh counters. This is bounded Editor coverage. It gives no Android frame, draw, thermal, memory-soak or wave-100 result.

**Comparison with earlier work.** Full EditMode exited 2. The complete set of 109 nonpassing rows matches each of the AR01, AR12, AR13 and AR14 XML files by full name, result, label and failure message. The failures concern legacy HUD counts, absent hero cards and portraits, palette assertions and two batch-sensitive enemy bar dimensions. The Editor clock case remains inconclusive. The 91 skipped cases remain outside this run, including external art inputs. No earlier assertion was relaxed to turn these green.

```text
Failed Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
Inconclusive Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock
```

## Save protection and delivery limits

Before Unity runs there was 7.82 GiB free on C. The only live save was profile.json, 870 bytes. SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9` matched the verified independent copy under `%LOCALAPPDATA%/Soulvail-AR15-16-20261226142955`. The shelter's parked profile matched during Play, with eleven absence markers. After verification the live inventory and backup matched the original hash. There was no PlayModeShelter, run.json, arena.json or staging file for any of the three slots. The 59 retained JPEGs total 5,850,145 bytes. Local logs and intermediate images are excluded from the commit. The user profile was never used for payouts.

The 23 C# files passed the whitespace gate. Evidence links and diff whitespace were checked. Unity's generated TimeManager change was restored. The manual Review case is for the owner. No human playtest, phone run, public menu, production Finish screen, resume flow, opening replay, payment provider, additional boss or progression beyond six is claimed. The existing Focus switches, FollowCamera, content assets and project settings are unchanged. Phase 3 engineering stops at G1. Owner acceptance and authorization are still required before AR17.
