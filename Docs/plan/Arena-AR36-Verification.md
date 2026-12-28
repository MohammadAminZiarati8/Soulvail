# AR36 · Arena performance and lifetime verification

28 December 2026 · Windows Editor 6000.3.23f1 · graphics enabled · main at `8c5f135f` plus AR36. [Evidence directory](Arena-AR36/) · [implementation plan](Arena-Implementation.md#phase-9--performance).

## Contract and method

A warmed production tick must allocate zero managed bytes through planning, admission, combat, resolution, retirement and the next draw. A frozen snapshot, serialization, an actual disk operation, a UI transition and scene setup have separate costs. Eighteen combined body slots, all current skills, warning lead times, visible shots, major attack arbitration, caps, XP, scoring, G1/G2 and save version 1 remain in force. An exhausted cosmetic pool must never decide who gets hit. AR36 covers runtime ownership. No device tier, camera, balance, settings or package changes.

The Editor was closed and the project unlocked. Used `Tools/UnityChecks.cs`, the installed Unity Test Framework and fresh batch Editor processes. The graphics runs used real Boot, Menu and Run scenes. No computer control, package installs or machine network changes. No Android tests. The default bonus source remained disabled. Fault and provider tests use isolated injected collaborators.

* E0 checked instrumentation. E1 and P0 measured the original build before production edits. E1 used wave-relative combat age, correcting a cumulative-age pilot. P0 covered the first 20 waves, results, Retry, Home and all seven public full-tree Resume cases. P1 measured 100 waves and a separate 20-Retry sequence. P2 exposed late Volley growth. P3 measured the corrected crowd and a second 20-Retry sequence. P4 repeated the first 20 waves with final capacities, caption and writer timing. T5 exercised the broader PlayMode selection. E10 and P6 include the final dodge-label warm-up and boss caption changes. Separate fresh runs are labelled throughout.
* Core used seed 4 and the real content catalog, RunSession, random stream, combat, director, XP, rules and recorder. One continuous attempt per path. The fixture healed the player, supplied close senses after 8 s and assisted damage after 13 s of each combat. Normal progression reached level 30, then the fixture bought 29 ranks after W12. Six builds went through 25 clears each, Bladedancer through 100. No resets inside an attempt. A separate complete warm-up exercised late Mono dispatch before the measured attempt. `ContinuousBuild` calls the repository's `AllocationAssert.None` between recorder boundaries. Its bounded loop stops ticking while a capture is pending. The assertion helper warms its delegate before counting. The independent profiling loop counts every actual step, including first steps after a journal, excluding idle calls. No test assertions, screenshots, JSON or recorder acknowledgements in the measured step.
* Unity Profiler binary logs used allocation call stacks with deep profiling off. Temporary tests opened each trace through ProfilerDriver and RawFrameDataView on thread 0, read GC.Alloc **size metadata** and resolved stacks. Counts from ProfilerRecorder were cross-checked against the trace. Sample duration is never used as bytes. Frames 2–8 in [markers.csv](Arena-AR36/markers.csv) are Marksman, Skirmisher, Echo Archer, Packleader, Axe Master, Soul Bond and Bladedancer. Only markers with allocations appear. [allocations.csv](Arena-AR36/allocations.csv) groups PlayMode samples by nearest resolved Game/Core caller and immediate parent. An engine allocation with such a caller is included. Unattributed Editor samples are excluded from that subtotal. Raw traces, private saves and temporary diagnostics stay outside the repository.
* P1 entered with a prepared seed-4 Ranger via the public Resume control. Real frame updates at 0.05 simulated seconds, healing, 14 s observation on W1–20, 25, 40, 50, 75 and 100 or until resolution, 4 s on other waves, then assisted clearing. Survival still had to expire. Marksman after W12. [waves.csv](Arena-AR36/waves.csv) contains **12,826 observed combat frames**, objective, pre-assist maxima and post-clear cumulative facts. `adds` samples boss summons, `pool` is inactive rings at rest, `release` is the reset release counter. `mainNs` and `gcB` are sums of whole Editor frame counters, including probes. Each row represents that reached and cleared wave. The next wave's preview can already be visible. No claim of an unaided 100-wave win.
* [parity.csv](Arena-AR36/parity.csv) joins E1 and E8 on path and wave. Compared all 15 gameplay columns including objective, step count, maxima, level, kills, bosses, effective damage, base, time and a rolling checksum of ordered actor IDs, HP and spec ID lengths. This checksum is a diagnostic, with independent assertions for totals and planning. Stopwatch percentiles in microseconds cover Step alone under Editor load. [checkpoints.csv](Arena-AR36/checkpoints.csv) combines separate timed and stack-traced repetitions. A blank encode size means unmeasured.

## Corrections and regression measurements

| System | Cause and correction | Before | After | Change | Regression |
|---|---|---:|---:|---:|---|
| Actor preparation | Every registered model received the Campaign count. Size by Arena roster, shared prefab and both bosses | 1,044 EnemyView clones | 102 | −942 (90.2%) | Scene census, FullCrowdUsesPreparedViews |
| Movement and attack stats | First slow resized a list. A second fire-rate reservation displaced Battle Rhythm. Reserve three speed modifiers including depth and haste, and keep both transient sources | E5 64 + 96 B | E6/E8 0 B | −160 B | ContinuousBuild, Stat and enemy tests |
| Frozen acknowledgement | Boxed totals and deep comparisons of the same immutable plan and build. Compare fields and use identity fast paths, with value fallback after decode | E6 301,392 B, 8,682 markers | E8 0 B | −301,392 B | MatchingFrozenAcknowledgementDoesNotWalkOrBoxTheCarry, disk recovery |
| Echo Archer | Crossfire shooters survived the cancelled volley and invalidated carry. Retire only that kind without an expiry burst | E1 blocked at W13 | 25 clears | 13 new rows without baselines | ContinuousBuild, FullTreeResume |
| Ranger Volley | Legacy 14 bodies and landings failed at full target count. Prepare one of each per body in Arena | P2 +4 shots, +4 impacts at runtime | P3 +0, +0 | −8 late creations per stressed Ranger run | FullCrowdUsesPreparedViews |
| Enemy rental hooks | Optional missing components generated Editor error strings. Cache hooks and use TryGetComponent | P0 Horde 12,632 B | P1 0 B for these lookups | −12,632 B | EnemyViews, repeat rentals |
| Player projectiles | Rental names, component arrays, gradient/curve reads and temporary binding material blocks. Prepare reusable looks, restore them on release and skip runtime renaming | P0 pair 784 B | P1 0 B in OnFired and OnBindingCast | −784 B | ProjectileViews, Binding, crowd |
| Duneclaw and fissure | Repeated clip names and hierarchy labels. Cache lengths and retain labels for edit inspection | P0 pair 182 B | P1 0 B | −182 B | Solo and pair |
| Clock | Ordinary float addition eventually crossed the validator's 0.1% envelope. Bound only Arena drift and its stationary mirror | 3,604.89136 s after 1 h at 30 Hz | 3,603.56421 s, valid restart | 1.32715 s less drift | LongClockRemainsResumable |

E1 recorded 154 GC markers including cold paths. The later E5 trace isolated 352 B in six simulation samples. Four 48 B Mono JIT samples belonged to first reflection and mend calls. The other two were the resizes above. E6 and E8 recorded zero simulation bytes. **99,316 actual steps, 250 clears, zero GC markers in E8.** Separate retained assertions cover the same dispatch paths. Game facts matched on **237/237** common rows. The missing 13 are Echo Archer after its baseline failure. See the [original milestone values](Arena-AR36/baseline.csv) and [full comparison](Arena-AR36/parity.csv). W5 paid 50, W20 paid 310 including both bosses, and the W100 Bladedancer totals were identical at 1,839 kills, 24 bosses, 124,102.68729114532 damage, 2,055 due and 2,093.1665 simulated seconds. Different assist timing in PlayMode gave 1,837 kills and 2,055 due at W100.

## Capacity and saturation

| Resource | Previous | Simultaneous requirement and transient allowance | Final | Observed high water | Exhaustion and evidence |
|---|---|---|---|---|---|
| Wave plan and reservations | 40 entries, 7 cards | Current arrivals including split children, bag without replacement, last three boss IDs | Same fixed buffers | 8 warnings, 13 living + warned in E8 | Reject invalid plan, defer blocked pads. ArenaComposer, ArenaMix, ArenaSpawns |
| Enemy registry and snapshot | 64 | 18 active or reserved plus outgoing registered corpses, device budget 28 | 64 | 18 active in P3 | Admission checks both living budget and free registry slots. 1 s lead outlasts 0.6 s corpse. No early damage |
| Enemy models | 29 per prefab | Sum per shared model, cap at 18. Four unrestricted melee looks, one each boss, support and lunger quotas, ranged 3, up to 6 children. Unrostered models need no warm clones | 102 total, 0–18 each | Frog 15, Scorpion 6, Jackal 3, BroodMother 2, each boss 1 | On unexpected shortage create visible overflow and reuse. No late growth in measured runs |
| Shots | Core 32, ordinary arrow 32, Volley 14 | All 32 can remain after the owner dies. One Volley per target | Core 32, arrow 32, Volley 18, other named 14 | 30 natural in P3, 31 in P6, forced 32, Volley 18 | Controlled shot 33 returned no ID, no event or extra view. Core quota unchanged |
| Impacts | 14 per look | Volley landings can coincide across the crowd | Volley 18, others 14 | 20 mixed, 18 Volley, 13 ordinary, 4 ricochet | Independent cosmetic rentals. No effect on collision |
| Threats and rings | 8 rings, 8 arrows | At most 18 reservations or leapers plus 32 airborne marks. Rest previews are disjoint | 18 arrival markers, 18 arrow prewarm, 50 rings | 8 rented rings in P1 | Show overflow. Never consume a threat without a warning. ArenaWarning and P1 |
| Boss effects | 1 beat, 4 shocks, 8 fissures | Both phases can trigger while earlier cues retire | 2, 4, 8 | 1 each in P1 | Fixed owner IDs, cancellation on death and wave cleanup. No forced simultaneous majors |
| Pets and shades | 1 hound, separate boar, 8 shades | Three hounds plus boar, ordinary shades plus volley shooters | 3 + 1 and 8 | 4 pets | Despawn/reset on Finish. No new shade slot or shot on forced retirement |
| Timers and progress | 16 timed effects, 29 nodes, 256 carry fields | Buffs may legally survive rest. No whole-run event history | Unchanged | E8 timer peak 1, rest peak 1, status 2, zone 1, nodes 29 | Session End clears timers. Carry validated at freeze and read |
| Persistence | Accepted checkpoint and at most one frozen successor | Boot writer serializes one intent, waiting stalls admission | Same | No pending recorder after each measured acceptance | Failed save holds successor for retry, never advances twice |

[Per-prefab counters](Arena-AR36/pools.csv) give prewarm, maximum outstanding leases, cumulative construction and terminal activity. Counts aggregate maxima across builds, never sum peaks as simultaneous demand. P0 had no creation counters. The original 36 pools × 29 agree with the 1,044 change in global component count. In P1 the direct sum is **102**, whereas the global census rose by 103 because the global count includes non-pool objects and templates. Use only the pool sum for production creation counts. [P1 milestones](Arena-AR36/milestones.csv) show cumulative creations, active leases at the boundary and the largest individual prefab peak in each family. P1 shots/impacts stayed at 176/56, then 180/60 after the P3 capacity correction. P1 showed no growth but missed the full Volley. P2–P3 isolated and fixed that shortfall. `ViewPool` records issued instances. A duplicate or foreign return cannot duplicate an inactive entry. Destroyed bodies are discarded. The retained 2 → 3 overflow test keeps the third body visible, verifies one reset and reuses the survivors. The contract still requires callers to check the rental's current gameplay ID. A raw component reference alone cannot distinguish a stale caller after a new lease.


## Frame and presentation costs

| Thread-0 GC.Alloc | P0 Horde | P4 Horde | P0 pair | P4 pair |
|---|---:|---:|---:|---:|
| Resolved Game/Core caller including engine work | 30,116 | 10,220 | 27,598 | 11,368 |
| Debug overlay incl. TMP | 16,388 | 9,580 | 16,606 | 8,382 |
| Enemy component misses | 12,632 | 0 | 6,436 | 0 |
| Enemy rental names | 456 | 0 | 234 | 0 |
| OnEnable UI registration | 640 | 640 | 160 | 160 |
| Shot and binding | 0 | 0 | 784 | 0 |
| Boss caption | 0 | 0 | 2,890 | 2,520 |
| Skill button TMP | 0 | 0 | 306 | 306 |
| Duneclaw and fissure | 0 | 0 | 182 | 0 |
| Whole Editor thread including unassigned work | 3,923,606 | 4,474,668 | 3,009,930 | 2,376,174 |

Same 48 observed frame intervals from the start of W6 and W20. P4's attached writer probe and extra Survival healing are outside the traced combat steps. Resolved totals fell 19,896 B (66.1%) and 16,230 B (58.8%). They are not player-build numbers. The larger Editor totals include the Test Runner's ExecuteStep, completion polling, rendering tools and any unresolved stacks. For example, P1 Horde attributed 2,108,106 B to the test job parent alone. Do not infer frame speedup from these totals.

The overlay reuses invariant numeric characters. The old changing hierarchy strings are limited to edit inspection. Projectile gradient, binding width, meshes and property blocks have bounded per-view or scene ownership. Trail tint is cached on first use of a path. Elite badges and the two hunt markers and arrival markers are prepared before their first enemy rental. UI refresh keeps existing event or changed-value gates on HP, counters, statuses, cooldowns and second-based objective readouts. TMP's Editor-only InternalTextBackingArrayToString, Canvas registration and first display remain visible. In P4 the short dense Skirmisher trace also isolated TMP's initial Awake/OnEnable for the dodge pop (9,664 B in one frame), the first Move parameter query on three active enemy animators (3 × 602 B) and Editor text updates (10,436 B). An inactive animator cannot report parameters. Its existing per-body flag retains the result until the body is destroyed. No off-screen activation of hostile simulation for warm-up.

[Frame distributions](Arena-AR36/frames.csv) come from P3, Main Thread nanoseconds converted to milliseconds, one previous-frame sample per update. Each row keeps 293 of 320 frames after the first four, invalid zero samples and the two return frames following each capture or census. The test deliberately advances the simulation faster than real time. Frame pacing clustered at 16.66 ms p50 and 16.67–16.68 ms p95. p99 was 16.69–16.76 ms, worst 21.336 ms. Median total Editor GC was 200,474–270,868 B/frame, including test, Editor and rendering overhead. None of these counters represents device frame time or isolated simulation allocation.

P6 used 0.05 s ticks, 14 s observation on W6 and W20, 3 s elsewhere followed by assisted clearing, with extra healing on W18. The two Skirmisher intervals start at indices 151 and 262 after the 18-target setup. Each trace spans 48 updates. Start and stop can include partial Editor frames at indices 0 and 48. No screenshot was requested inside the traces. These are whole-window bytes.

| P6 source | W6 Horde | W20 pair | Dense | Later dense |
|---|---:|---:|---:|---:|
| Game/Core caller | 9,034 | 13,718 | 12,242 | 10,506 |
| Overlay | 8,394 | 10,770 | 9,612 | 9,592 |
| Image.OnEnable | 640 | 160 | 0 | 0 |
| BossBarView.Identify | 0 | 2,424 | 0 | 0 |
| SkillArcButton.Draw | 0 | 364 | 554 | 554 |
| HudPresenter.WriteHp | 0 | 0 | 270 | 360 |
| EnemyAnimatorView.HasMove | 0 | 0 | 1,806 | 0 |
| RangerAnimatorView.OnDamaged | 0 | 0 | 0 | 0 |
| Whole Editor thread | 4,996,132 | 5,077,060 | 4,672,810 | 4,572,378 |

P0 → P6 saved 21,082 B (70.0%) in Horde and 13,880 B (50.3%) in the pair. Wall-clock overlay cadence varies. Do not attribute the entire difference to changes in the formatter. The pair label uses reusable digits and a StringBuilder. Its activation at index 27 still included TMP backing storage, 96 B less than P4 for the caller. The prewarmed dodge pop removed 9,664 B from the first dense window. In the later dense interval every sample with a Game/Core stack went through TMP_Text.InternalTextBackingArrayToString. No later animator query or rental allocation was seen. P6's separate 320-frame Skirmisher check reached 31 concurrent shots, 18 impacts and three rings. This is the highest natural PlayMode shot count across the pressure runs.


## Builds, warnings and visual review

[pressure.csv](Arena-AR36/pressure.csv) lists every observed cast and the runtime peaks. P3 used all ranks at level 30 in a real Run scene. After the five initial seed-4 admissions and no pending warning, the diagnostic added 13 durable targets via the production summon path to reach the supported limit. The resulting 15 frogs and 3 pitchers are a deliberately artificial distribution. The HUD still counts five objective actors. No authored wave, quota, spawn cadence or hero spec was edited. Healed the player and requested movement at sample 130. The Soul Bond fixture requested Apex and riding. After the natural sample, Echo Archer filled the remaining slots using the production projectile API. Every observed frame matched enemy and projectile views to simulation counts.

| Hero and path | E8 steps | P3 shots / impacts | Pets | Observed behavior |
|---|---:|---:|---:|---|
| Ranger · Marksman | 9,434 | 20 / 18 | 0 | Rain, binding, snare, killshot and volley |
| Ranger · Skirmisher | 9,651 | 30 / 19 | 0 | Ricochet, whirlwind and storm run. Core-only high 32 |
| Ranger · Echo Archer | 9,233 | 21 / 20 | 0 | Mirror, crossfire, hall and volley. Separate saturation to 32 |
| Beastmaster · Packleader | 9,739 | 3 / 2 | 4 | Frenzy, hawk, pounce and boar |
| Beastmaster · Axe Master | 9,765 | 3 / 2 | 1 | Hurl, whirling axes, storm, pounce |
| Beastmaster · Soul Bond | 9,648 | 3 / 2 | 1 | 9.95 s Apex remaining, challenge, maul and pounce |
| Dervish · Bladedancer | 41,846 | 3 / 2 | 0 | Crosswind, fan, dancing blades and thousand cuts |

P1 objective frequencies were Normal 19, Horde 13, Ambush 10, Elite 8, Survival 12, Hunt 10, Hazard 8, Solo Boss 16 and Double Boss 4 (20, 35, 50 and 65). P1 compared registry and enemy views per sampled frame and asserted zero enemy rentals after each clear. W20 showed two arrivals, two bars, both attack shapes, three native adds and one surviving boss. Ordered major attacks retain their recovery gap. Concurrent warnings do not authorize overlapping forced dodges. Rest can preview sectors in a cleared arena. No former-wave attacks appeared in the inspected rest or new-run frames.

Reviewed actual Unity renders in landscape at 1920 × 1080 and 1280 × 720, with reduced contact sheets for small-screen inspection. The level notice temporarily covers part of the central group in the assisted mass grant. Close melee models can overlap, especially behind skill controls. The edge arrow, marked targets, elite badge, hazard strip, boss health bands, ground tells and incoming lob marks were visible in the reviewed frames. View counts and warning tests complement this review. Still images cannot prove readability at every orientation or on physical hardware.

[Maximum crowd at 1080](Arena-AR36/maximum-1080.jpg) · [P6 final boss captions](Arena-AR36/pair-720.jpg) · [simultaneous lob cues](Arena-AR36/cues-720.jpg). [The last assisted clear and fresh combat](Arena-AR36/final.jpg) also show ten registered W12 Horde bodies and six W18 Survival bodies in P4. W18 included enemy healing to prolong pressure. Some bodies are outside the camera, with edge arrows. The Skirmisher Volley frame in the crowd sheet is P2, before moving the same eight rentals to load. Other crowd panels are P3. Objectives and bosses are P1, Retry and Continue are P3.

![All paths in the full crowd](Arena-AR36/crowd.jpg)
![Regular objectives](Arena-AR36/objectives.jpg)
![Bosses and late cleanup](Arena-AR36/bosses.jpg)
![Final Horde, Survival, pair, clear and admission](Arena-AR36/final.jpg)
![Twenty public Retries and Campaign Continue](Arena-AR36/retries.jpg)

## Memory, ownership and asynchronous work

The project lacks the dedicated Memory Profiler package. [memory.csv](Arena-AR36/memory.csv) contains actual point samples via Profiler.GetMonoUsedSizeLong, GetMonoHeapSizeLong, GetTotalAllocatedMemoryLong, GetTotalReservedMemoryLong and GetAllocatedMemoryForGraphicsDriver, all in bytes. Diagnostic GC.Collect ran **only in the disposable test**, before census reads and outside the allocation windows. These are whole Editor counters including caches, profiler buffers and test objects. Total allocated measures Unity allocator use, not a pure native heap. Values overlap and must not be added. Live object counts via Resources.FindObjectsOfTypeAll include inactive instances and asset templates. Compare like scenes within the same process. No object-by-object native ownership or retained heap graph is inferred.

| Series and state | Managed MiB | Unity allocated MiB | Graphics MiB | Transforms | Arena file B |
|---|---:|---:|---:|---:|---:|
| P1 entry | 1,028.25 | 480.26 | 393.76 | 10,029 | 1,676 |
| W1 rest | 1,028.38 | 482.09 | 360.52 | 10,029 | 2,729 |
| W5 | 1,028.41 | 482.14 | 360.46 | 10,029 | 3,448 |
| W10 | 1,028.44 | 615.73 | 362.61 | 10,030 | 3,158 |
| W20 | 1,030.09 | 640.03 | 396.03 | 10,288 | 5,500 |
| W25 | 1,030.11 | 640.05 | 396.06 | 10,288 | 5,727 |
| W40 | 1,030.14 | 640.08 | 395.99 | 10,288 | 6,166 |
| W50 | 1,030.17 | 640.15 | 395.93 | 10,288 | 7,549 |
| W75 | 1,030.18 | 640.21 | 395.77 | 10,288 | 6,093 |
| W100 | 1,030.16 | 640.24 | 395.95 | 10,288 | 6,203 |
| Terminal result | 1,030.47 | 640.73 | 396.12 | 10,372 | 465 |
| P3 warm Run | 1,077.27 | 526.16 | 407.71 | 10,053 | 1,686 |
| Retry 1 | 1,077.62 | 525.98 | 408.06 | 10,053 | 1,689 |
| Retry 5 | 1,078.70 | 527.22 | 408.06 | 10,053 | 1,684 |
| Retry 10 | 1,078.70 | 527.41 | 408.06 | 10,053 | 1,689 |
| Retry 15 | 1,078.95 | 527.68 | 408.06 | 10,053 | 1,690 |
| Retry 20 | 1,078.93 | 529.68 | 408.06 | 10,053 | 1,691 |
| Final Home | 1,071.28 | 449.68 | 444.44 | 1,641 | absent |
| Continue Jungle 2 | 1,120.09 | 735.79 | 442.04 | 55,951 | absent |

* The large first increase coincided with enabling binary profiling at W6. The second included the skill tree after W12 and pair profiling. Use W20 as warmed full build. To W100 managed used moved +77,824 B, Unity allocated +219,277 B and graphics −76,788 B. Managed heap and Unity reserved remained at 1,368,526,848 and 1,039,507,456 B. Enemy, shot and ring component counts were 138/195/55 throughout P1, with 148 materials, 254 textures and 159 animators from W20. P3 has four more Volley shots and four more landing hierarchies. P0 Menu → entry added 54,213 transforms, P1 added 8,409. The much larger Campaign entry uses Campaign's existing all-prefab policy.
* P3 contains one uninterrupted sequence of 20 actual results-button Retries. Every fifth attempt cleared W1, the rest ended without credit. Alternated assisted defeat and Finish. RetryInto also issues competing result actions. Attempts 1–21 had distinct identity transitions and refreshed seeds, same hero, level 1, full HP, reset movement, no purchased build, no stale result, unchanged Campaign bytes, and a wallet of 0 → 5 → 10 → 15 → 20. Final Home retired the slot, then public Continue entered Jungle 2. P1 independently repeated this sequence after a separate W100 result, with fresh test ownership. Home and manual relaunches never count as Retry.
* P3's managed heap stayed at 1,489,534,976 B and reserved Unity memory at 1,191,559,168 B during the sequence. Managed used varies with result state, especially every fifth paid run. The change between Retry 5 and 20 was +237,568 B. Unity allocated rose in steps, including ~2 MiB at Retry 19, with no corresponding hierarchy, material, texture, animator, pool or listener growth. P1 showed a different step pattern. P3 Home fell below the warm run for managed and Unity allocated. Graphics stayed above warm at Home as menu resources loaded. These samples bound the observed run, without assigning every Editor cache byte to a particular owner.
* One loaded scene, live RunScope, player, HUD, EventSystem and synthetic input device per Retry. The Boot writer had four listeners in Run and two on Home. The run hub had three EnemySpawned subscribers, then zero on the disposed hub. Retry 1–20 stayed at 149 materials, 286 textures, 159 animators, 138 enemy, 199 shot and 55 ring components. Final Home had zero RunScopes, players and input devices. Campaign restored one scope and player, one writer listener and three enemy listeners. P3 pressure, P4 timing and the P6 measurement include one extra writer subscriber while the stopwatch is attached. P6 samples Home immediately before removing that observer, with three writer subscribers and zero run scopes. The P3 repeated sequence is the like-for-like listener comparison.
* The run owns its event hub, input actions and views. End clears timed effects, enemy and projectile counts. Scope teardown detaches the recorder and disposes subscriptions, rented and parked scene bodies. New attempts use a new session. One active timer at some rests is legal hero carry. P1 and P3 checked zero on each stopped session. Late completions must match lineage, sequence, GUID and revision. No writer was busy or holding a retired recorder after a Retry. No production forced GC or disabled collection.

## Save staging and numerical limits

The recorder freezes one immutable candidate outside Tick. The writer holds admission until the ordered save and any profile reconciliation complete. A failed operation retains its identity for retry. A decoded equivalent still needs deep comparison. `ArenaSnapshot.Matches` only shortcuts identical immutable references and still checks stamp, outcome, hero, seed, totals, rest and recovery. No changes to DTOs, readers, receipts, version or scoring.

The 49 paired captures at W1, W5, W20 and W100 comprised 22 rests, 22 next openings and five first-boss journals. Two pair clears produced no intermediate journal. Capture remained 404,564 B total, 3,818–18,698 B each. Acknowledgement went from 301,392 B to zero. This includes the recorder operation under its marker, not the whole writer. 204 recorder boundaries in the Bladedancer century. Checksums and gameplay times are independent of wall-clock write latency.

| E8 snapshot | JSON chars | Freeze B / µs | Ack B / µs | Encode B / µs |
|---|---:|---:|---:|---:|
| Ranger W1 rest | 2,685 | 3,994 / 33.5 | 0 / 4.2 | — / 5,208.5 first call |
| W5 rest | 3,424 | 4,358 / 22.1 | 0 / 0.3 | — / 295.4 |
| Marksman W20 first credit | 3,567 | 5,120 / 41.7 | 0 / 0.5 | 10,464 / 86.7 |
| W20 rest | 5,435 | 9,170 / 40.7 | 0 / 0.2 | 19,488 / 103.0 |
| W21 opening | 5,366 | 14,402 / 78.5 | 0 / 0.7 | 19,342 / 121.0 |
| Bladedancer W100 rest | 6,195 | 8,634 / 30.4 | 0 / 0.3 | — / 107.6 |
| W101 opening | 6,131 | 15,786 / 51.0 | 0 / 0.3 | — / 100.0 |

[Writer observations](Arena-AR36/writer.csv) use real disposable files, Busy rising to falling, including worker, scheduling, profile transitions and callbacks. Prepare 32.42–60.02 ms, controlled Finish 41.48–58.20 ms, Home 1.29–2.62 ms. Elapsed wait is distinct from a synchronous frame stall. These include first-use and Editor overhead. E9 LocalWriteLatency, 40 writes with read-back and value comparison, measured p50/p95/max in milliseconds of 11.4905/16.9805/20.5163 overall, 3.1248/3.4878/6.9882 from create through flush, 0.9328/6.6037/9.493 for replacement, 0.1499/0.2105/0.3001 after replacement and 0.5074/0.6444/0.9313 for reload. P4's [45 successive Busy intervals](Arena-AR36/latency.csv) include 40 in-run checkpoints with nearest-rank p50/p95/p99 of 50.11/51.03/51.16 ms, maximum 51.16 ms. W20 journal 48.88 ms, following rest 49.89 ms, terminal with payment 71.99 ms. The terminal in P1 was 465 B with a 770 B receipt-bearing profile, followed by 765 B at Home. The in-game pause during admission is visible in wall time. This measurement includes neither a guaranteed device latency nor a CPU-only measurement.

Two 32-bit positive, monotonic ID streams now fail checked before wrap, retaining no duplicate actors or shots. The last issuable value is 2,147,483,646. A forced boundary test for each verifies state after refusal. At even 32 shots every 60 Hz frame that range lasts about 12.9 days of uninterrupted emission. The registry recycles bodies, never IDs. Summon owners resolve a living ID. Warning slots bind the current wave and ordinal, including child and owner validation. The kill mask covers the bounded 40 ordinals. Checked longs protect attempt sequences, revisions, kills and earned amounts. The score uses double elapsed and damage with finite checks. The integer wave horizon stops further planning. This is bounded operation, without arbitrary-width IDs or a save migration.

The repeatable 108,000-step probe held approaches, then exercised damage, invulnerability expiry, release, save, restore and next admission. Legacy 30/60/120 Hz clocks read 3,604.89136 / 1,802.44568 / 901.222839 s for nominal 3,600 / 1,800 / 900. Corrected readings were 3,603.56421 / 1,801.7821 / 900.891052. The correction keeps the combat clock inside the existing validator while preserving ordinary deadline semantics. Ordinary float increments remain identical up to the guard at 0.099%, with a 9.9 ms floor. Corrections are limited to half through 1.5 times the step on older near-limit openings. The stationary mirror is constrained only in Arena. Score, rest, hazard and wave clocks retain their existing accumulation. At 3,600 s float spacing is about 0.244 ms. Beyond 262,144 s spacing is 31.25 ms and a 120 Hz absolute step can stall. Multi-day single attempts at that scale remain outside the verified range. The short-timer fixture also checks 100 consecutive 50 ms deadlines at both 3,600 and 65,536 s, before, at and twice on each due time.


## Evidence by scenario

All scenarios below are Editor checks. Controlled setups are identified separately from ordinary UI actions.

| ID | Requirement and fixture | Method and observation | Evidence | Result |
|---|---|---|---|---|
| A | Original build · seed 4 | Measured P0 scene entry, two 48-frame windows and E1 deterministic runs before production edits | allocations, memory, parity | Pass |
| B | Warm Core · all paths | AllocationAssert between boundaries plus independent sample counters across 99,316 steps | ContinuousBuild, markers | Pass |
| C | Dense scene · seed 4 | Five admissions + 13 summons, 18 bodies with matching shots, 320 frames each path | pressure, crowd, maximum-1080 | Pass, assisted |
| D | Full builds · three heroes | Earned rank ceiling in Core and granted XP in stress fixture. Public restart restores choices | parity, FullTreeResume, FullCrowdUsesPreparedViews | Pass |
| E | Seven regular objectives · seed 4 | Observed 80 regular clears with warning, release, XP, cleanup and repeated draws | waves, objectives | Pass |
| F | Both solo bosses | Sixteen solo slots, Duneclaw and Croaker with real tells, phase changes and add cleanup | SoloSequence, ArenaFlowTests, bosses | Pass |
| G | Pair · seed 4 | Two arrivals, journal, 261 partial, 310 complete. Opposite kill orders and same-step clears | PairVictory, PairedJournal, RestAndDoubleBoss, final | Pass |
| H | Over-demand | Visible third view in a pool warmed to two, projectile 33 refused before publication, claims defer admissions | ViewPoolTests, P3, ArenaSpawnsTests | Pass |
| I | Cancellation | Kill before lash or ring, interrupted recovery, unload with reservations and hostile cleanup | ArenaWarningTests, UnloadRequestedInsideRecovery, ArenaFlowTests | Pass |
| J | Continuous century | Dervish 41,846 steps and Ranger PlayMode W1–100 with a single identity per journey | parity, waves, memory | Pass, assisted |
| K | Twenty Retry transitions | Alternating Finish and defeat, competing clicks, positive and zero receipts, Home after number 20 | TwentyPublicRetries, P1/P3, retries | Pass |
| L | Persistence | Faults at replacement, interrupted payment, delayed writes across disposal, merge and retry, stale bonuses | ArenaDiskTests, ArenaSettlementTests, RetryFaults, LateReply, checkpoints | Pass |
| M | Retired owners | Old hub empty, stopped session timers zero, fresh scope and controls, all measured pools inactive on Finish | TwentyPublicRetries, pools, memory | Pass |
| N | Near limits | IDs at int.MaxValue − 1, high wave horizon, checked statistics, 108,000 ticks at each rate | EnemyRegistryTests, ProjectileSystemTests, ArenaMixTests, ArenaScoreTests, LongClockRemainsResumable | Pass in tested range |
| O | Campaign sharing | Jungle and Sunscar before and after Arena, Campaign Continue, Test Start excluded from unlock, shared view and summon lifetimes | FirstJungleToRetry, SunscarAndDifferentHeroes, BootSmokeTests, SunscarBrood | Pass |
| P | Gameplay parity | All available baseline rows match. Thirteen additional successful Echo Archer rows lack a counterpart | parity | Pass with stated comparison limit |
| Q | Warm, late, retired and continued | Constant warmed hierarchy, zero retired scopes at Home, fresh Campaign layout | memory, retries | Pass for observed interval |
| R | Final public offline journey | Public unlock, both slots, pause, Save & Home, resume, paid and fresh runs, no live ad or network change | FirstJungleToRetry, FreshBossFinish, RestAndDoubleBoss | Pass |

## Automated verification

Coverage follows Workflow §2. Core changes reach stats, clocks, pooling, AI, skills, views, UI, input and both save paths, so E9 selected 239 affected fixtures including the AR35 regression set. E10 rechecks affected consumers after corrections. PlayMode covers Boot and Campaign, both slots, controls, faults and disposal with real GameObjects. The two selected PairVictory runs use the fixture's `AR28_RUNS` setting for Ranger frog-first and Beastmaster dune-first at seed 4. Gameplay assistance and injected faults are test-only. No optional live integration.

[Every submission with UTC times and filter lists](Arena-AR36/tests.csv) · [latest retained counts per fixture](Arena-AR36/fixtures.csv) · [every unsuccessful or skipped case by exact name](Arena-AR36/exceptions.csv). Each XML start is at or after submission at second resolution. The result count and each requested name were checked against actual test-case entries, including method filters that the CLI's fixture summary cannot count. Latest result per fully qualified parameterized case wins. The temporary diagnostics and the retained regression cases are counted separately.

| Run | Failure and disposition |
|---|---|
| E1 | `ArenaFlowTests.ProfileBuild("ranger.echo-archer")` rejected a Crossfire shooter at rest. Corrected retirement, then completed the path. |
| E2 and E5 | `ArenaFlowTests.ContinuousBuild` on Marksman, Skirmisher, Echo Archer, Packleader and Bladedancer. Cold dispatch and list growth were separated with stacks and fresh matched warm-ups. E6 onward passed. |
| E3 and E4 | Temporary `ArenaFlowTests.TraceCore` had a missing EndSample. `ArenaFlowTests.ReadCore` could not load that bad trace. Discarded it, corrected the marker boundary and read fresh traces directly in TraceCore. The discarded-file reader has no passing result and was removed. |
| E7 | All three `LongClockRemainsResumable` cases exposed stationary time beyond the corrected clock. Constrained the Arena mirror. |
| E8 | `FocusTrackerTests.Blackboard_ReflectsLevel` caught a limit applied to an isolated combat tick starting at zero. Moved the limit exclusively into Arena session simulation. Campaign and isolated timing remain unchanged. |
| E9 | `BondG3Tests.HundredLives_NoNewModelsNoRetainedFormOrCallback` found two extra models in an isolated fixture. Limited extra hound capacity to Arena. Both `ShamanViewTests.ShamanView_DespawnMidCastLeavesNothing` variants exposed a direct bind without OnSpawn. Resolve optional hooks on either first entry or first teardown. Both `EnemyHealthBarTests.Bar_IsSizedInDp` variants reproduced AR01's fractional DPI exact-equality failure. Check both offset vectors to less than 0.00001 reference pixel after RectTransform reconstruction. Width, height and position checks remain in force. |

The 31 unavailable comparisons require external source art outside this checkout, 19 in HudArtTests and 12 in RunEndArtTests. They remain skipped. No replacement reference pixels or device claims.


| Coverage | Total | Passed | Failed | Inconclusive | Skipped |
|---|---:|---:|---:|---:|---:|
| E9 broad EditMode | 4,786 | 4,750 | 5 | 0 | 31 |
| E10 corrected and expanded | 312 | 312 | 0 | 0 | 0 |
| T5 PlayMode | 90 | 90 | 0 | 0 | 0 |
| P6 final PlayMode incl. one diagnostic | 4 | 4 | 0 | 0 | 0 |
| Distinct retained EditMode | 4,788 | 4,757 | 0 | 0 | 31 |
| Distinct retained PlayMode | 91 | 91 | 0 | 0 | 0 |
| **Distinct retained total** | **4,879** | **4,848** | **0** | **0** | **31** |
| Distinct temporary diagnostics, both modes | 17 | 16 | 1 | 0 | 0 |

All five E9 failures have passing E10 results by exact case name. The one unresolved diagnostic is the discarded E4 reader described above. No production or retained test depends on it. T5 used the corrected roster, hook caching and fixed capacities. The last two presentation changes were covered by E10 and P6. The century and repeated-Retry memory snapshots predate those last two changes and are labelled by run. These selections do not represent every test in the repository.

## Public offline loop and Campaign

[Checkpoint observations](Arena-AR36/journeys.csv) record both slots before and after the Campaign trip, after payment and after Retry. These come from disposable saves, without GUIDs. T5 exercised all seven FullTreeResume cases plus the integrated journeys below. Input and public UI actions are automated. Progression through the encounters uses accelerated time, healing or controlled damage as required by the fixture. The opening Arena attack deals real damage without help. Simulated failures, delays and duplicate replies belong to separate persistence cases.

| Campaign | Arena W5, revision 10 | Paid | Fresh Retry |
|---|---|---|---|
| Jungle 90662140, 6 → 7 | Ranger Marksman 90675281 | revision 12 | 90696984 |
| Sunscar 91037718, 2 → 3 | Beastmaster Axe Master 91047421 | revision 12 | 91074140 |
| Sunscar 91081156, 2 → 3 | Dervish Bladedancer 91090765 | revision 12 | 91117593 |

Campaign advanced while Arena stayed byte-identical. Resume restored the level 11, eight-point build and entered solo combat. Finish paid once. Retry created a level 1 opening with zero banked points, a new attempt and no inherited build. Campaign remained independently resumable. Shared cases also exercised protected Campaign unlocks, handoff, pooled bodies, combat frame order and summons.

In T5 PairVictory, Ranger killed Croaker first at a journal time of 86.341 s with Duneclaw still at 700 HP. The pair ended at 155.874 s. Beastmaster killed Duneclaw first at 41.802 s with Croaker still at 378.86 HP and ended at 58.798 s. These are elapsed simulation times in the assisted fixture, with the movement slot held unavailable. Both went from 187 kills, three bosses and 221 due through 188/4/261 to 189/5/310. Each isolated wallet ended at 810 from 500. The interrupted public W20 route instead restarts after the first credit and cashes out at 19 clears, four bosses and 261, once.

After the last runtime edits P6 repeated the new-player lock, first Jungle boss, durable unlock, controls, pause and Save & Home, dual slots, Campaign Continue 6 → 7 (91867718), Marksman Resume at W5 (91881156), Finish for 25 + 25 + 0, Retry (91902593), fresh combat, defeat and Home. Then Campaign defeat and a root restart preserved the unlock. Separate P6 routes exercised the Beastmaster boss shortcut for 50 and interrupted double-boss recovery. No live bonus, ad, network toggle or developer Arena navigation was needed.

![Final offline public journey in P6](Arena-AR36/smoke.jpg)

## Integrity and scope

Recorded each of profile.json, run.json and arena.json plus their .tmp, .bak and .backup siblings before testing. The original profile was parked outside the repository with a separately verified copy. All eleven other paths were absent. PlayMode used SaveShelter and disposable data. After Unity exited there was no shelter, lock or test save in those paths. Restored the original and compared all twelve states to the original manifest. The complete SHA-256 matched and all eleven absences were preserved. Removed the verified extra copy. No owner data, log directories or binary profiler captures are in the evidence.

The remaining measurement limits are the missing reference art, incomplete baseline past Echo Archer W12, whole-Editor rather than retained-object heap data, first-use and TMP costs, fixed sampling windows, and multi-day float precision. AR36 covers the tested runtime and its lifetime contract. Android frame pacing, sustained thermal behavior, GPU and rendering budgets, device tiers and physical verification remain with AR37. No AR37 work was started.
