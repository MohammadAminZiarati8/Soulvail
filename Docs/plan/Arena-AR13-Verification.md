# AR13 verification · Combat state through ordinary Arena rests

26 December 2026 · Windows Unity 6000.3.23f1 · clean `main` base `f733c27d` plus this change · [Task and gate](Arena-Implementation.md#phase-3--first-playable)

## Live contract

The [AR12 practice launch](Arena-AR12-Verification.md) remains Editor-only. [RunSession](../../Assets/_Project/Core/Run/RunSession.cs) owns the same hero, clock, enemies, skill runner and motor for the entire run. One [ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs) owns one composer, one reusable plan, one spawn director and one live score. Stage index stays 1. Only the initial arrival selects the [AR09 floor](Arena-AR09-Verification.md). No portal, camera change, navigation rebuild, new roster or second progression path.

| Edge | Order and externally visible state |
|---|---|
| Prepared → Combat | Draw once before RunStarted. The first valid positive snapshot admits wave 1. Reached changes only at admission. ArenaWaveStarted reports the admitted wave. |
| Combat | RunTicker gates held pause and suspension, handles levels and commands, builds the snapshot and ticks Core. Ingest positions, run existing player, skill, timed effect, enemy, companion and projectile work, then drain deaths. Bind effective damage and eligible kills first. A dead hero ends immediately before new XP, kill sustain, clear, preview or motor. Living frames grant existing XP, sync the tree and apply legitimate kill healing once. |
| Combat → Recovery | In the single director slot, require zero outstanding appointments, including later groups, repairs and required children. Recovery is synchronous and consumes no extra time. Cancel reservations, retire the world as below, emit ArenaWorldRetired, commit one clear and emit ArenaWaveCleared. No advancement of the rest on this frame. A fourth living clear instead ends practice at the reserved boss boundary without drawing, previewing or admitting 5. |
| Recovery → Rest | Reuse the plan buffer for the next eligible draw. The rest starts once, with the [ordinary duration](../../Assets/_Project/Core/Content/ArenaRules.cs) of 2.5 seconds. Publish ArenaRestStarted and one coarse centre per distinct sector. ThreatArrows can show off-screen directions. No marker claim or release. [RunState](../../Assets/_Project/Core/Run/RunState.cs) exposes phase, remaining seconds, combat seconds, reached wave, preview number and the current plan's objective and arrivals. During Rest the plan is the preview, reached is the completed wave. |
| Rest → Combat | The same simulation advances self-state and movement on every unpaused positive step. At the end of the first step meeting the deadline, admit the prepared plan and begin exact warnings at zero age. No extra simulation, command poll or RNG draw. The [AR10–11](Arena-AR10-11-Verification.md) one-second warning, safety recheck, relocation and 0.35 s spacing still govern each release. |
| Body and reports | Each surviving frame, including both edges, finishes the same motor slot. RunTicker applies intents and performs the existing single physics sync before charge, cone and probe reports and knockbacks. A legitimate physical death joins the following drain. Ending the run disables input and disposes the flow. A stopped flow cannot start another rest. |

**Time accounting.** The score sums the same positive snapshot deltas as the run clock, including rest. Combat seconds exclude frames that begin in Rest. The double countdown allows 0.1 microsecond for rounded float deltas. The deadline is sampled once per frame. A non-dividing final step belongs entirely to rest, so its overrun is less than one step. The production snapshot caps a step at 50 ms. No second tick or carry of that time into warning age. Non-positive and non-finite Arena snapshots do nothing. Pause ownership stays with RunPause. Skills uses Menu's hold, and a standalone tree owns Tree. The Arena suspension callback also discards the first resumed frame, including when no ticks were delivered in the background.

## Continuity and normalization

The reusable normalization point is the living post-drain recovery in `RunSession.RetireArenaWorld`. By rest start there are no old attack destinations. By admission the hero has had one simulated break. The planned [AR05](Arena-AR05-Verification.md) transition would store post-clear carry plus preview and remaining duration, then the opening would store the post-rest carry before hostile action. A future restored opening must use the same normalized state and post-draw streams, without clearing, awarding, redrawing or healing again. No schema, journal, restore, terminal, wallet or profile implementation is added here. The [AR06](Arena-AR06-Verification.md) launch guards and [AR07–08](Arena-AR07-08-Verification.md) accounting still own those boundaries.

| Owner | Carries and advances on unpaused steps | Cancelled or reset at recovery and why |
|---|---|---|
| Hero and progression | Hero, build, ranks, banked points, equipped slots and Auto/Manual settings, absolute HP and maximum, real healing zones, shield pools, deadlines and modifiers. Movement input, facing, velocity, travel, charge stock and recharge continue. | Enemy poison and pending hostile drift end with their source. No boundary heal, refill, invulnerability or movement lock. A legitimate level gain can change vitals before rest. |
| Targeting and weapon | Stationary focus ramp and normal firing cadence. Cancelling an unfinished draw keeps the next legal swing time. | Drop current, held and pending enemy focus, stale blackboard counts, pending cone and charge hit window, bond shove and old draw. Movement itself continues. Monotonic Arena IDs keep late reports and pooled agents distinct. |
| Ranger | Volley count or ready shot, Echo Arrow counter, Steady Aim, Hit-and-Run distance and speed windows, Storm Run and decoy cooldown. Image, Hall and decoy lifetimes continue. A due shade shot waits for a valid target. | Drop the queued Volley press, pending echo targets, loose arrows, ricochets, binding reports, Killshot wind-up and its hold, delayed Whirlwind rings, damage zones and snares. Empty-world Snare and Whirlwind requests are refused during recovery/rest before cooldown spending. Other skills retain their own cast guards. |
| Beastmaster | Same pets, health, pose, bite cadence, rescue progress, heal-at-heel, buffs, transformation and ride. Keep committed leap travel. Hawk lifetime continues. Splitter pair count, Battle Rhythm, Axe Storm and a live self-centred Whirling Axes timer persist. | Drop quarry, landing victim, Maul lock, globs, last throw and Hawk dive. Recall ordinary flights in either direction silently and end Hurl. No catch, attack credit or refund. No stage spawn or forced pet revival. |
| Dervish | Flow, next stroke, Trance releases, Perfect Rhythm grace and decay, glide, barrier and an active Dancing Blades orbit retain their clocks. | Forget orbit contacts, clear crescents, Finale rings, wind-ups, Fan echo and outstanding Cuts. A cancelled crescent never settles as a hit or miss. No synthetic Flow, stack or Trance event. |
| World and presentation | Reuse enemy agents, views and existing bounded buffers. Preserve valid player, companion, shade and self-effect views. | Cancel claims, despawn remaining bodies and corpses including summons without deaths. Drop bind queues, projectiles, damaging fields, shockwaves, fissures, lanes, thorns and tornadoes. Expire attack zones by ID. The scoped retirement event releases attack views, trails, impacts, cast cues, chain links, rings and warnings. Restore hand props without a catch. Boss layouts remain untested. |

## Editor evidence

[ArenaCombatTests](../../Assets/_Project/Tests/PlayMode/ArenaCombatTests.cs) uses real Boot and Run, RunTicker, Unity input via a virtual gamepad, production combat, view pools, CharacterController and the active greybox. Seed 9 draws Normal → Horde → Ambush → Normal. The independent disposable Campaign checkpoint has seed 12009. No human controls, synthetic boss or wave-six substitution.

**Four-wave series.** No injected kills, XP or stat edits. The script follows the actual target, stops for attacks, uses the movement ability, buys with earned points and taps Manual skills. To keep the series alive the driver can add half maximum HP below 35% during combat. The opening six seconds run at normal speed and later snapshots use a 50 ms capture delta. All nine automatic rests took 50 steps each. The table gives simulated session clock readings in seconds, rounded to milliseconds. The accumulated float clock and the score's double sum can round differently.

| Hero | Clear 1 → 2 | Clear 2 → 3 | Clear 3 → 4 | Fourth clear | HP at three rest starts → final | Damage taken / assisted healing |
|---|---|---|---|---|---|---|
| Ranger | 15.203 → 17.703 | 35.703 → 38.203 | 57.753 → 60.253 | 82.204 | 39.4, 42.1, 48.6 → 43 | 164 / 100.8 |
| Beastmaster | 11.058 → 13.558 | 31.758 → 34.258 | 53.158 → 55.658 | 82.308 | 106, 109, 107 → 54 | 64 / 0 |
| Dervish | 10.853 → 13.353 | 27.802 → 30.302 | 46.652 → 49.152 | 69.302 | 98, 101, 99 → 50 | 68 / 0 |

All three ended with one arrival, four starts, four retirements, four clears, three rests and one end. Cumulative kills / effective damage were 5 / 180, 11 / 388, 19 / 676 and 28 / 984. Final reached and cleared were both 4. Each accrued 20 base due in memory, zero boss credit and no payout. Elapsed minus combat time was 7.5 s. HP at rest start matched the living clear in every log. The assist is external to these transitions.

- **Ranger.** At 6.003 s, four living, four attacks and 49 damage, with no HP loss. The first transition retained three shots toward Volley. In total 55 attack starts, 82 player arrows, nine Manual casts and 34 enemy tells.
- **Beastmaster.** At 6.008 s, four living, two attacks, 43 damage and one tell. In total 36 attack starts, 70 outward and 50 return hit events, 39 pet bites, one Manual Pounce and 32 tells. Hit events count contacts across passes.
- **Dervish.** At 6.003 s, three living, seven attacks, 72 damage and eight HP lost. The first rest began with all three Trance releases. The next two held three and two Flow points respectively. In total 65 attack starts, 40 Flow gains, eight Manual casts and 19 tells.


**Two more crossings per hero.** A separate launch reused the same opening. The fixture waited for real releases, held the stick before the last deaths, injected a slow hostile Pitcher shot and used EnemySystem.ApplyDamage to finish the living bodies. On later waves it also thinned the pack between releases. No direct phase or session clock writes. These are controlled clear outcomes. Each row gives two completed transitions plus the three above, **five per hero, 15 total**. The third controlled clear led to Quit in rest and is excluded.

| Hero | Admission 2 clock (rest duration) | X before clear → rest → admission | Admission 3 clock (rest duration) | X before clear → rest → admission | HP held on each crossing | Retirement listeners |
|---|---|---|---|---|---|---|
| Ranger | 6.4329 (2.5071) | 0.09 → 0.21 → 8.24 | 13.4329 (2.5000) | 8.00 → 7.84 → −0.16 | 95.4, 98.1 | 13 |
| Beastmaster | 6.9977 (2.5085) | 1.84 → 1.95 → 9.73 | 13.9977 (2.5000) | 9.50 → 9.35 → 1.60 | 106, 109 | 10 |
| Dervish | 6.3866 (2.5047) | 0.04 → 0.13 → 7.90 | 13.3866 (2.5000) | 7.67 → 7.52 → −0.23 | 106, 109 | 12 |

- A Menu hold froze active warnings. At the clear edge the test opened Pause and Skills, rejected a conflicting Tree hold, closed both and opened the standalone tree. Time, score, countdown, motor position, HP and movement cooldown were unchanged. At ≤90 ms left, simulated OnApplicationPause callbacks held two frames and the first resumed frame. Held input then carried straight through admission. A new Menu pause froze the admitted score, with warnings already present and zero bodies released. No wall-time compensation. These are Editor callbacks, with no operating system suspend measurement.
- Coarse threat arrows appeared during rest. At each clear the live enemy, shot, impact, telegraph and exact warning counts were zero. There was no active axe, glob, crescent mesh or stale focus. The projectile pool stayed at 176 per run. Replaying a retired shot's impact after a new rental left the live count intact. The extra Ranger Image survived and fired once. The same Beastmaster pet view continued. A returning axe was in flight at clear and produced zero catches. Listener counts stayed fixed across admissions and fell to zero at Home.
- Quit from rest returned to Menu in all three runs. An asynchronous Menu load requested inside recovery also finished with one end and no floor rental. Synchronous disposal during cleanup or rest stopped further transitions. The Hound forced relocation of warning 2 from (16, 0, 9) to (9, 0, −16) at 1.083 s. The separate hero displacement, unload and relaunch case retained exact warning safety. The forced lethal PlayMode case ended at 7.634 s with five arrivals and zero kills or damage credited.

### Inspected camera captures

Real game camera renders on the AR09 floor. Columns one through four follow the four-wave series. The initial wave 2 warning can be off camera. Wave 4 shows live reacquired targets. The last two columns pair the injected shot with movement during the following rest. These camera renders exclude the overlay canvas. Presenter and warning checks cover the UI state separately.

| Hero | Wave 1 | First rest | Wave 2 admission | Wave 4 combat | Before controlled clear | Moving in rest |
|---|---|---|---|---|---|---|
| Ranger | [Focus](Arena-AR13/ranger-fight.png) | [Ranger](Arena-AR13/ranger-rest.png) | [Clear floor](Arena-AR13/ranger-transition.png) | [New focus](Arena-AR13/ranger-mixed.png) | [Arrow and shot](Arena-AR13/ranger-incoming.png) | [Image](Arena-AR13/ranger-moving.png) |
| Beastmaster | [Hound](Arena-AR13/beastmaster-fight.png) | [Same Hound](Arena-AR13/beastmaster-rest.png) | [Pet follows](Arena-AR13/beastmaster-transition.png) | [New pack](Arena-AR13/beastmaster-mixed.png) | [Axe and shot](Arena-AR13/beastmaster-incoming.png) | [Hound](Arena-AR13/beastmaster-moving.png) |
| Dervish | [Crescent](Arena-AR13/dervish-fight.png) | [No old sweep](Arena-AR13/dervish-rest.png) | [No old arc](Arena-AR13/dervish-transition.png) | [New sweep](Arena-AR13/dervish-mixed.png) | [Incoming](Arena-AR13/dervish-incoming.png) | [Clear floor](Arena-AR13/dervish-moving.png) |

The first capture pass exposed a lingering crescent mesh in the clear frame before LateUpdate. CrescentWaveViews now releases synchronously on the retirement event. Inspection of the new rest frame and an active-mesh assertion confirm the old arc is gone. The earlier capture is excluded.

## Core checks

[ArenaFlowTests](../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.cs) uses real RunSession with controlled snapshots and outcomes to isolate cases that cannot be scheduled reliably with navigation and human timing.

- One clear led to one retirement, one rest with two sector directions and one admission. At rest the score held 1 reached, 1 cleared, 5 kills, 180 damage, 5 base and zero bosses. The preview contained six arrivals for wave 2. Level, XP, banked points, HP, maximum and all random streams held. Admission reused the same arrivals and started one warning. A lethal last shot retained 5 kills and 180 damage compared with 4 and 144 without it. Neither death earned the clear or further XP.
- Deadlines took 50 × 50 ms, 250 × 10 ms, 150 × 1/60 s and 76 × 33 ms (2.508 s). A deliberately oversized 3 s Core snapshot admitted once with no catch-up. Zero steps interleaved with positive deltas did no work.
- Hostile poison, deployed traps, burns, pending shots, split reservations, repeatable summons, delayed hits and queued collision reports were exercised across the Arena tests. Fresh IDs exceeded retired IDs. The shield carried 10 immediately and 3 after its shorter grant expired. The friendly zone healed 4 in two pulses. No hostile hit or extra score followed.
- Manual Mirror Image, Hunter's Snare, Whirlwind, Crosswind and Hurl remained ready after an empty request. A fresh request after reacquisition cast once. Ready Volley waited through the gap. A shade expired and another retained its shot deadline. Hit-and-Run's 20% bonus ended on its clock.
- Packleader Howl and Axe Storm kept slot, mode and cooldown, with movement charge and recharge intact. Returning axes and Hurl retired without hit, catch or refund. A fallen Hound held 80% rescue outside range and rose once with partial HP through real proximity. A blocked Soul Bond call stayed put, mounted after clearance and dismounted on natural Apex expiry.
- With and without Trance, cancellation preserved the exact Flow, release count, Perfect Rhythm stacks and next stroke at the edge. Automatic Dancing Blades kept three blades and spent 2.5 seconds of remaining life without recasting.

### Replay and allocations

Two 50 ms passes per seed compared every frame's phase, countdown, preview, released and remaining counts, warning count, totals and full Spawn, Offers, Affixes, Drops and Misc snapshots. A third pass blocked placement for 80 frames, put the hero on a warning and interleaved zero steps during rest. All admission plans, spawn order, admission RNG states and final states matched. The next Spawn value is a post-run probe.

| Seed | Baseline and repeat (s) | Delayed (s) | Next Spawn in all three |
|---|---|---|---|
| 0 | 25.900 | 30.250 | 212231 |
| 9 | 25.550 | 29.900 | 432362 |
| −505 | 25.550 | 29.900 | 2627 |

The first allocation investigation warmed only through clear one. Per-frame diagnostics still flagged Ranger at 7.40 and 10.35 s and Beastmaster at 6.70 s. These included later first-use paths such as shade expiry and another recovery. The diagnostic did not isolate a particular allocator. There were no further flags in that run. As in AR12, warm one complete lifecycle, then start a fresh session and measure from the first live frame. Each hero passed `AllocationAssert.None` over 800 callbacks including four real clears, three rests, cleanup, admission and termination with injected shots, burn, movement skill and Ranger Image. Remaining calls after termination are inert. The existing 900-callback forced series and close-range automatic combat checks also passed. This measures warmed Core work. Cold starts, Unity rendering, GPU cost and phone budgets remain separate.

## Verification scope and failures

Unity 6000.3.23f1 ran with graphics in batch mode on the unlocked Windows project. No interactive Editor instance was attached. Selected fixtures used the repository launcher. The full EditMode invocation omitted the filter. Counts below come from separate Unity XML reports in Logs/UnityChecks. Times are UTC on 26 December, submission → XML start. Iterations overlap and must not be added.

| Mode and log prefix | Submitted → started | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| EditMode opening regression 655b1a1d | 11:46:10 → 11:47:38 | 69 | 69 | 0 | 0 | 0 |
| PlayMode first Arena pass aef09853 | 11:49:13 → 11:49:33 | 8 | 8 | 0 | 0 | 0 |
| EditMode expanded ArenaFlow 0ea5e23a | 11:52:50 → 11:53:13 | 43 | 40 | 3 | 0 | 0 |
| EditMode diagnostics 4eb9061c | 11:54:25 → 11:54:49 | 43 | 41 | 2 | 0 | 0 |
| EditMode focused 80a107ad | 11:55:54 → 11:56:32 | 227 | 227 | 0 | 0 | 0 |
| PlayMode expanded 51e52db1 | 11:58:51 → 11:59:17 | 100 | 100 | 0 | 0 | 0 |
| Full EditMode ar13edit1 | 12:14:39 → 12:15:35 | 9,381 | 9,272 | 17 | 1 | 91 |

The first 69 covered the AR12 ArenaFlow, ArenaSpawns and ArenaComposer checks. The expanded fixture caught two first-use allocation failures in `ActiveEffectsAcrossAllRestsDoNotAllocate` (Ranger and Beastmaster) and an early sample in `CrescentCancellationPreservesStrokeRhythmAndTrance(True)`. The first hit could precede the required rhythm stack. The fixture now waits for both a live Trance and positive rhythm before cancelling an airborne crescent. Diagnostics reproduced only the allocations, investigated above. Focused EditMode then passed ArenaFlow 46, SkillRunner 71, DervishFlow 18, PetSystem 10, AxeSystem 11, ThreatArrows 26 and ProjectileViews 45. Final integration covered the narrowed Arena-only cast guards, callback teardown and synchronous view checks.

**PlayMode.** All passed, including ArenaCombat 9, ArenaRouting 2, ArenaWarning 3, AxeMasterPause 1, AxeMasterVisual 2, BeastmasterEntry 5, BootSmoke 15, DervishVisual 13, FrameOrder 21, GreyboxTraversal 3, PoolingLifecycle 6, RunBody 3 and SaveShelter 17. The selection covers the AR12 suite plus changes to cleanup, hero animation, pooling and pause. It exercises production frame ordering and the motor, greybox movement, exact warnings, Boot, Continue and scene ownership. AR12 passed 80/80 across the original selection. AR13 added four Arena cases and 16 shared character cases. Only the selected Arena screenshots are retained in the report. Temporary JPEGs from unrelated capture sequences were discarded to keep disk space available.

**Full EditMode.** Broad coverage was warranted by shared combat, ordering, effects, views and save compatibility. Selected passing fixture counts follow.

| Area | Passed |
|---|---|
| Arena runtime and save | ArenaFlow 46, ArenaSpawns 37, ArenaComposer 11, ArenaScore 38, ArenaSettlement 54, ArenaSnapshot 11, ArenaDisk 62, ArenaReload 2, ArenaLaunch 29, ArenaEntry 10, ArenaPool 22, ArenaView 64 |
| Combat and stages | EnemySystem 32, PetArenaHunt 7, ShadeSystem 12, WaveComposer 27, SpawnDirector 39, StageFlow 77, RunSession 42, RunSessionResume 58, RunSessionFinish 6 |
| Compatibility | ResumeFlow 50, TestStart 10, TestStartPanel 10, CampaignBossXp 10, CampaignProgression 8, ShardPayout 18, PlaceWriter 9, SaveWriter 19, ShardWriter 16, FirstActiveHint 26 |

The full run exited 2. Comparing every non-passing case by full name, result, label and failure message against both [AR01](Arena-AR01-Verification.md) and [AR12](Arena-AR12-Verification.md) produced zero differences. The 17 inherited failures cover HUD inventory (61 vs 43), legacy hero grid (12), palette readers and serialized colour (2), and batch-sensitive enemy bar sizing (2). The Editor clock case remained inconclusive. The 91 ignored cases require missing sibling art inputs. No unrelated assertions or content changed.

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

### Persistence, isolation and remaining work

The Arena-only branch invokes recovery. StageFlow, original Campaign and Descent random and reward paths, content, camera, packages and project settings are unchanged. Stage transitions retain their previous cleanup. The new guards allow normal stage casts. No Arena progression invokes a stage completion, payout or discovery. Practice launches remain private. No Campaign or Descent end-to-end playthrough is claimed.

SaveShelter ran with disposable data and a separately verified copy outside the live save directory. Before and after testing, the 870-byte profile.json had SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. The two run files run.json and arena.json and all nine .tmp, .bak and .backup variants for the three names were absent. All 12 entries matched the independent inventory. The disposable profile and inactive Campaign checkpoint were compared byte-for-byte in gameplay. No Arena save was created by practice. No shelter, test checkpoint or staging file remained. Unity test results are outside this save inventory.

Formatting verified all 38 touched C# files. Diff whitespace and local evidence links checked. These are scripted desktop Editor observations. No human feel, balance, device performance, full path matrix or arbitrary later-wave claim. AR14 owns faster XP. AR15–16 owns the first boss, its six-second recovery and healing, wave six and the G1 journey. Durable rest and opening replay, live Resume, hero restoration, settlement integration, later HUD and public entry remain deferred. Stop before AR14.
