# AR35 · The public offline loop

28 December 2026 · main based on `f3efa402` · [Phase 8](Arena-Implementation.md#phase-8--integration) · Windows Unity 6000.3.23f1, graphics enabled

## What was exercised

[Fresh player](Arena-AR35/unlock.jpg) · [Jungle and Arena](Arena-AR35/loop.jpg) · [Sunscar and two different Arena heroes](Arena-AR35/sun.jpg) · [Slot trace](Arena-AR35/slots.csv)

The [public PlayMode driver](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.Offline.cs) extends [ArenaMenuTests](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.cs) and its [results checks](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.Results.cs). The fixture shares BootSmokeTests for root reconstruction, Menu readiness and pointer clicks. It reuses the [Campaign driver](../../Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs) for place and hero selection, ranks, Skills and controlled combat. Its place picker is now shared with ArenaMenuTests. Each run uses local JSON, the shipped scenes and SaveShelter. Tests wait for state changes and check the actual first raycast hit on important controls. Repeated direct onClick calls challenge the exit latch after the real pointer tap.

Each main case runs without a profile reset between modes. The first loads an empty disk through Boot. Sunscar starts with owned heroes, Jungle completion, Arena access, Ranger and Beastmaster records of 23 and zero Shards. Selecting a hero in the menu does not change either checkpoint. The Menu already has Ranger selected on first install, so its detail card correctly says Picked. Separate owned-profile runs explicitly switch to Ranger.

**Assistance.** The player actions are automated. The gate helper moves the player to the real gate. The tests accelerate simulation with captureDeltaTime, shorten encounters with damage to living enemies, heal the hero during selected encounters and deliver controlled lethal hits. Defenses, actual deaths, objectives, XP, advancement, rest, HUD, saves and payments run in the game. Each principal Arena route waits for positive damage before the first assisted clear. No direct unlock, Test Start, PendingRun injection, generated checkpoint or XP grant in the fresh route. Combat restores intentionally replay the accepted opening. Spending during rest is tested across the next admitted wave. These runs cannot establish unaided difficulty.

## Runtime order and isolation

1. [BootScope](../../Assets/_Project/Prefabs/Composition/BootScope.prefab) supplies the catalog, class roster and both language tables. BootInstaller registers the local store and DisabledArenaBonus. [BootFlow](../../Assets/_Project/Game/Composition/BootFlow.cs) reads profile and both slots, prepares a compatible profile, validates and reconciles Arena and publishes the Campaign mirror. Locale selection occurs at Boot. The checks use a profile language followed by Boot reconstruction. There is no live language picker.
2. SceneLoader loads single scenes. [Menu](../../Assets/_Project/Scenes/Menu.unity) binds the Campaign list, Arena frame and shared RunEnd prefab. MenuPresenter and ArenaMenu derive the action from access, ownership, the acknowledged slot and the receipt. Campaign Continue uses SavedRun. Arena Start prepares, binds and opens through ArenaSaveWriter. Resume reserves the exact SavedArena. PendingRun validates identity, content and ownership. RunLaunch carries one request into [Run](../../Assets/_Project/Scenes/Run.unity).
3. RunScope wires the player, floor pool, HUD, Pause and results. RunTicker validates and consumes the reservation, enables input, starts RunSession and restores movement and pets. ArenaFlow owns objectives and progression. The stage recorder, place and Shard subscriptions stay on the Campaign side. PlaceWriter checks the qualifying Jungle death while the kill is being dispatched. Scene disposal releases writers and listeners. Each new entry checks for an empty reservation and one active scope, player, arc, end presenter and EventSystem.
4. ArenaRecorder takes the clear, admission and boss journal boundaries. The ticker holds gameplay while the writer acknowledges them. ProfileStore serializes profile mutations. ArenaSettlement checks the terminal against lineage, sequence, identity and receipt. RunEndPresenter waits for acknowledgement and the death presentation. The recovered Menu panel reads the same data. Home retires the terminal. Retry reserves a fresh opening for the finished hero and leaves the receipt intact.
5. The production route used the disabled bonus source. No connection check, sign-in, ad, entitlement or remote data loader was needed. No machine network change or physical disconnection. Provider decisions and file replacement faults below belong to isolated tests. Live advertising, purchases, Supporter verification and cloud sync remain unavailable.

**Development surface.** Searched code, scenes and prefabs for practice entry and presentation. The real Menu and Run references above replace the old presentation. No AR15–16 launcher or duplicate panel remains to remove. PendingRun.ArenaPractice and FinishPractice still have test callers in ArenaCombatTests and ArenaJourneyTests. Their Editor-only entry and isolated driver stay, as does Campaign Test Start. Four unreferenced provisional labels were removed from both tables after checking all uses.

## Evidence from the continuous routes

All values below come from the same three runs. [The trace](Arena-AR35/slots.csv) includes SHA-256, sequence-specific attempt IDs, payment data and build fields from actual disposable files. Prefixes here identify full hashes in the trace. The driver also compares byte arrays. The terminal intentionally drops the playable build.

| Campaign | Before and after first Arena visit | After Campaign play and through Arena Finish, Retry and loss | Inactive Arena before and after Campaign Continue |
|---|---|---|---|
| Jungle · Ranger · 81563000 | Stage 6, L9 · 5E3C308A | Stage 7, L10 · 9CFFADBA | 17D393D9 · Ranger |
| Sunscar · Ranger · 81654828 | Stage 2, L2 · 351E61C3 | Stage 3, L4 · 1ADB62EB | 555BE943 · Beastmaster |
| Sunscar · Ranger · 81712093 | Stage 2, L2 · E6D26E14 | Stage 3, L4 · C7992975 | E2BEE971 · Dervish |

| Arena hero | Opening before and after Resume | Seed → Retry | Personal best before → after | Overall after |
|---|---|---|---|---|
| Ranger | e5541271 · Marksman | 81577359 → 81606281 | none → 5 | 5 |
| Beastmaster | 6d9466b6 · Axe Master | 81663203 → 81696875 | 23 → 23 | 23 |
| Dervish | 36055978 · Bladedancer | 81724031 → 81769375 | none → 5 | 23 |

Each W5 opening was revision 10 with four clears, 28 kills, 984 damage, level 11, two ranks and eight banked points. The Manual skill, XP and build survived. W5 completion raised the level. All three paid 25 for waves and 25 for the boss, zero bonus, taking the wallet from 0 to 50. The receipt and displayed statistics matched the terminal. Sequence 2 started at revision 2, level 1, W1, full health, empty path, zero bank and ready movement. The controlled W1 defeat paid zero and left 50. The later Jungle stage 7 loss paid 220 Campaign Shards, taking the wallet to 270 with the Arena record and last receipt intact.

## Process boundaries and adverse cases

[Reopened files](Arena-AR35/cold.jpg) · [Layout extremes](Arena-AR35/layout.jpg) · [Translated journey](Arena-AR35/trans.jpg)

The first successful public run copied only disposable data out of SaveShelter before teardown. Its Editor exited. A separate batch Editor with a new root copied each protected set back under its own shelter, loaded Boot and compared presence and every byte of the three primaries before interacting. This tests process restart using copies. Device power loss remains untested. Temporary export and import code is excluded from delivery.

- Live pair of saves. The Menu offered Campaign Continue and Arena Resume. Resumed Marksman at W5, saved again, continued Ranger at Jungle 6, lost that stage and compared the inactive Arena bytes. Campaign paid 210. The same opening still resumed and a voluntary Finish credited the four clears for 20, taking 210 to 230.
- Post-loss profile alone. Stage 7 best and 270 survived. Free Start admitted a new W1.
- Paid terminal plus stage 7. Continued Campaign before viewing the pending result and returned with the terminal byte-identical. The result still showed 29 kills, one boss, 1848 damage, 30 seconds displayed and 50 paid. Balance stayed at 50. Retry produced sequence 2, attempt 31865a7b, seed 82076843. No extra grant or change to Campaign.
- Pseudo. Reopened the live pair with the expanded table, checked both actions, boss HUD, earned tree, Skills, confirmation, payment, recovered payment, Retry and Home. The layout probe uses 960 × 720 with a 5% left inset and 1600 × 720 with a 5% right inset, each also inset vertically by 2.5%. The checks render the production canvas and camera with the existing capture helper. The large results are artificial statistics and an isolated bonus source. They are separate from all real-wallet examples. Images show selected canvases, so independent overlay canvases can be absent. Landscape simulation can rescale the preview texture. Phone-size sheets and full-size inspection complement TMP overflow checks. Neither substitutes for touch on a device.

## Integration fixes

| Observation before | Cause and correction | Regression evidence |
|---|---|---|
| A held stick still reported (0.99, 0.14) after either focus loss or suspension and an old drag | FloatingStick released on pointer up or disable. A background touch can end without either. Both callbacks now use Release on loss, clearing the owned pointer and virtual device. | Both BackgroundReleasesDrag inputs fail before and pass after. Old drag stays at zero and a new pointer is accepted. Pause also freezes time, position and the movement cooldown. |
| [First frame](Arena-AR35/before-fresh.jpg) showed a bind pose with the arms cut off | The preview camera could render the body before the first Animator update. Only Dervish had an initial sample. All active previews with a controller now evaluate at zero time. Framing and gameplay animation stay unchanged. | [Fresh Boot](Arena-AR35/fresh.jpg) and CharacterPreviewTests check initialization. |
| Two localization tests failed on the starting revision | 64 Pseudo rows diverged from the generator. Dynamic menu and result keys also escaped the LocKey sweep. Applied the generator's exact expected rows, passed typed keys at call sites and removed unused ui.arena.dismiss, retryHome, finished and wave entries. | Both tables now contain 799 rows. The normal and expanded layout runs use the corrected data. No validator exception or key allowlist. |

## Progression, input and continuity

The [seven-path sheet](Arena-AR35/paths.jpg) pairs the full production tree, Skills and resumed combat. [Cast and result log](Arena-AR35/paths.txt). FullTreeResume starts through the public hero selector, clears W1, then gives the production tracker 10,000 XP to reach the cap. This grant is a fixture. The card preview, free selection with no ranks, each partial rank and bank deduction through all 29 purchases, Auto to Manual toggle and checkpoint at W2 are real. Re-entering through Boot checked level, XP, bank, path, every purchased rank and Manual slots. Movement, a movement skill, a path cast, additional combat at cap, result, fresh Retry, defeat and Home follow. Each of these rows paid 5 then 0. No second grant of points.

| Hero | Path | Public Start seed | Manual cast observed after Resume | Other observed casts during the sample |
|---|---|---:|---|---|
| Ranger | Marksman | 82396312 | Rain of Arrows | Binding Shot |
| Ranger | Skirmisher | 82433609 | Ricochet Shot | Storm Run |
| Ranger | Echo Archer | 82474187 | Mirror Image | Crossfire |
| Beastmaster | Packleader | 82514140 | Howl | — |
| Beastmaster | Axe Master | 82555203 | Hurl | Axe Storm |
| Beastmaster | Soul Bond | 82590296 | Maul | — |
| Dervish | Bladedancer | 82624562 | Fan of Blades | — |

The public driver dispatches pointer down, drag and up through the live stick and movement button with separate pointer IDs. It measures movement and cooldown, interrupts a drag with Pause and checks the frozen position and clocks. Application pause and focus changes are simulated Unity messages. In the existing public loop, Skills and the tree return to the same Pause holder, the confirmation can be cancelled and suspension does not dismiss an overlay. Focus alone flushes storage. Actual application suspension also gates simulation. A storage hold and an end-of-run overlay have separate lifetimes.

The win branch uses a protected stage-30 Campaign checkpoint prepared by the existing TestStart snapshot factory with seed 35, then normal Boot and Continue. It buys the full Marksman build while Arena retains two Marksman ranks. The victory removed only the Campaign checkpoint and paid 835. Arena resumed with two ranks, then paid 20 for four clears, ending at 855. This assisted final-stage probe is separate from the first-ever unlock. A second first-install run used Jungle 82288312 and Arena 82311093, with fresh Retry 82356015. It reproduced the public loop, including the later loss and free re-entry.

## Objectives and payment

[Combat frames](Arena-AR35/waves.jpg) · [Boss attacks and both outcomes](Arena-AR35/bosses.jpg) · [Wave observations](Arena-AR35/waves.txt) · [Strike impact](Arena-AR35/hazard-impact.jpg)

RestAndDoubleBoss uses the same protected seed 4 as the earlier boss fixture. It enters via Places and Resume. The runtime environment ID remains `arena.greybox`. The shipped floor is The Bell Above the Clouds. Every wave was admitted from a real opening with the matching objective. At the sample, the driver's pause held simulation time, releases, counters, Survival time and the strike cue. Each W1–19 clear had more base due, an acknowledged rest, no live enemies and a subsequent admission. W1 and W5 also reopened from rest. W5, W10 and W15 exposed the optional shortcut and returned to combat automatically when left alone.

| Type and waves | In-game observation | Supporting checks |
|---|---|---|
| Normal 1–4, 8, 17 | W1 showed five required with just three released. L1 → L3 and 0 → 5 due. | Count includes pending arrivals. |
| Horde 6, 12 | W6 had 4 of 11 released. W12 had 6 of 18. | Reinforcements held the clear. |
| Ambush 7, 19 | W7 opened in a group with 3 of 5 released. | Directional cues, warning lifetime, off-screen approach and controls. |
| Elite 16 | Promoted body and marker, then ordinary W17. | Eligibility, single kill credit, pool return and reset. |
| Survival 14, 18 | Countdown held at 26.9 seconds during pause. No kill quota. | Expiry, cleanup and XP limits. |
| Hunt 9, 13 | W9 had one marked target among ten arrivals. W13 showed two targets among eleven. | Marked kills finish the wave. Support cleanup pays nothing. |
| Hazard 11 | [Warning](Arena-AR35/wave-11-Hazard.jpg), frozen during pause, then the strike at the same footprint. | Cancellation, single hit, exclusion and cleanup. |
| Boss 5, 10, 15 | Old Croaker ring and Duneclaw frontal attack. One bar each. W5 carried 20 in and 50 out. | Phase and summon rules, recovery, boss credit and shortcut. |
| Double Boss 20 | Two independent bars. One remaining after Croaker. | Separate journal and full-clear outcomes below. |

The combat driver samples live cues and shortens the fights. Phase transitions, adds, overlapping warnings, eligibility, no early clear and exact XP edge cases are checked with focused ArenaFlow, ArenaSpawns, ArenaXp, AI and view fixtures. Screenshots establish presentation at sampled frames. They cannot establish every timing rule. The first W11 sample was outside the warning window. A repeat waits for the Warning and Fade events and records both frames.

At W20 the live due was 221 with three earlier bosses. These branches used independent copies of attempt `7395e3330da744f8b7d9602073864c8d`, seed 4. Both started with an empty wallet and an existing best of 23. The first branch rebuilt Boot after Save & Home. The second branch used a temporary reader of the protected W20 opening, entered from Places, cleared the pair and used the rest shortcut.

| Branch | Reached / cleared | Kills / bosses | Seconds | Damage | Wave + boss + extra | Wallet | Best |
|---|---|---|---:|---:|---|---|---|
| [One credit and Finish](Arena-AR35/pair-paid.jpg) | 20 / 19 | 187 / 4 | 229.191 | 11284.18 | 131 + 130 + 0 | 0 → 261 | 23 |
| [Both and Finish](Arena-AR35/both-paid.jpg) | 20 / 20 | 189 / 5 | 234.774 | 12588.98 | 140 + 170 + 0 | 0 → 310 | 23 |

The first kill added 40. Clearing the pair added another 40 and 9 for the wave. [Retry](Arena-AR35/both-retry.jpg) returned to W1. The displayed caps apply to reward rates. The actual paid values matched the base receipt. No branch cashed the same receipt twice.

## Repeated exits, storage faults and service isolation

[All twelve results](Arena-AR35/cycles.jpg) · [Attempt, seed and wallet trace](Arena-AR35/cycles.txt) · [Pause, confirmation and error states](Arena-AR35/controls.jpg)

OfflineCycles ran four consecutive attempts per hero, six Home and six Retry exits in total. The first defeat returned to Home. A second free Start led to zero-reward Finish and Retry. Defeat at W2 after five kills paid 5 and offered Retry again. W1 Finish kept the wallet at 5. All twelve opened and settled through the disabled production source. Dervish went from no best to 1, tied 1, improved to 2, then kept 2. Ranger and Beastmaster kept 23. The menu, earlier result and inactive slot did not leak into the new run. Conflicting taps did not start a second transition. These observations cover visible scene and subscriber effects. They do not measure retained memory.

BackAndDefeatAfterThreeClears used a virtual keyboard with temporary batch focus routing. Escape closed Skills, the tree and the Finish dialog separately. Pause retained time and rejected Space. One more Escape resumed combat. A held drag survived neither focus loss nor the scene change. Save & Home and Resume restored the opening with a neutral stick. Movement and the movement skill worked again. [Defeat on W4](Arena-AR35/wave-four-loss.jpg) with seed 84686171 and attempt c2725af8-6fe6-48c6-aae8-ae69941cfe5e showed three clears, 19 kills, 690.82 damage and 23 seconds. The wallet moved from 0 to 15. Best remained 23.

The disk-fault cases locked disposable files during Save & Home, terminal write and profile payment. An observer threw at retirement and at the create and replace steps of Retry. The tests also simulated an interrupted launch, an unsupported slot and payment recovery after Boot. The retryable error blocked unsafe actions until acknowledgement. The inactive Campaign remained available. Opening recovery, regular and boss rest, partial journal, outstanding terminal, paid receipt and new W1 were checked separately.

The existing isolated provider fixtures exercised unavailable or throwing initialization, missing entitlement, cancellation, skip, verification, stale callbacks, late replies after navigation and profile write failure. For example, the fake Supporter source paid 5 + 5. The recovered result still showed 10. The optional reward route never enabled in an ordinary run. These fixtures simulate service outcomes without a live provider or a change to the host network.

## Character state across restart

[Seed 17 combat](Arena-AR35/carry.jpg) · [Original and two reopened observations](Arena-AR35/carry.txt)

PathRestart is a separate assisted fixture. It prepares full builds, positions, casts, cooldowns and pet damage, then compares the accepted W5 opening to two reloads, including random state. Movement and attacks ran on the original and the first reload. The disposed event hub rejected new listeners after leaving. The tests used real combat and direct session inputs in this fixture.

- Ranger restored Manual Volley ready at three shots, then spent it. Skirmisher had zero of two movement charges and a 0.46668 remaining fraction. Echo Archer retained three images and a decoy with their own expiries.
- Beastmaster restored a damaged Hound, Frenzy and a fallen Pack Hound at 0 HP with 0.70 rescue progress. Axe Master restored zero axes in hand, active Axe Storm and the Whirling Axes timer. Hurl fired again. Soul Bond was mounted with 7.55 seconds of Apex left. Movement invulnerability and ride dash ended normally.
- Bladedancer restored zero Flow, three Trance releases, five orbiting blades and a 0.685 remaining fraction for Dancing Blades. A basic attack consumed Trance. The separate ArenaFlow and Dervish tests cover the hit sequence, combo timing and cancellation.


## Journey matrix

UI denotes production control handlers in PlayMode. Controlled damage includes the lethal hit. Each row points to a new run or its related diagnostic. The same execution can satisfy several rows.

| Requirement | Hero, mode or seed | Method | Observation and evidence | Status |
|---|---|---|---|---|
| A · fresh unlock | Ranger Jungle 81563000 | FirstJungleToRetry · UI and controlled clears | [Locked](Arena-AR35/locked.jpg) until [Old Croaker](Arena-AR35/qualifier.jpg) died. The kill subscriber observed durable access during the notification. [Free Start](Arena-AR35/jungle-unlocked.jpg) at zero. | Pass |
| B · later defeat | Same profile, stage 7 | UI, lethal hit, Boot and separate process | [Wallet 270 and unlocked](Arena-AR35/cold.jpg), new W1 admitted. | Pass |
| C · Jungle | Ranger with Ranger | Single continuous public route | [Slots](Arena-AR35/jungle-both.jpg), [Continue](Arena-AR35/jungle-continue.jpg), W5 Resume, Finish, Retry, loss and Home. | Pass |
| D · Sunscar | Ranger 81654828 and 81712093 | Protected ownership, public selection and play | [Stage 2 to 3](Arena-AR35/sun.jpg) with the other file unchanged in both rows. | Pass |
| E · Ranger | 81577359 | UI and real auto attack, assisted progression | [Marksman](Arena-AR35/ranger.marksman-build.jpg), Manual Rain of Arrows. W5 paid, Retry and defeat. | Pass |
| F · Beastmaster | 81663203 | Same route, movement and companion | [Hound and axes](Arena-AR35/axe-master-combat.jpg), Axe Master with Manual Hurl. [Rest Finish](Arena-AR35/axe-master-paid.jpg), Retry and defeat. | Pass |
| G · Dervish | 81724031 | Same route, movement and fall gate | [Crescents](Arena-AR35/bladedancer-combat.jpg), Manual Fan of Blades. [First record](Arena-AR35/bladedancer-paid.jpg), Retry and defeat. | Pass |
| H · independent heroes | Ranger → Beastmaster → Dervish and Ranger → Dervish → Beastmaster | Menu switches while both saves exist | [Selection differs from saved hero](Arena-AR35/axe-master-both.jpg). Continue, Resume and Retry followed their stored identities. | Pass |
| I · builds | Three earned paths and seven capped cases | Public tree and Skills plus explicit XP fixture | [W5 build trace](Arena-AR35/slots.csv), [full trees](Arena-AR35/paths.jpg), restored ranks, bank, Manual slots and clean Retry. | Pass |
| J · all objectives | Ranger 4 | Fixed first draw via writer, public Resume, combat, pause, assisted kills | [Wave sequence](Arena-AR35/waves.jpg) and [event trace](Arena-AR35/waves.txt). | Pass |
| K · solo | Beastmaster, plus seeded Ranger | Public shortcut and confirmation | [Boss rest](Arena-AR35/rest.jpg), 25 + 25 once, fresh W1. | Pass |
| L · one boss | Ranger 4, W20 | Resume, controlled kill, Save & Home, reconstruct Boot, Resume and Finish | [Journal](Arena-AR35/one-boss.jpg) preserved one new credit, [261](Arena-AR35/pair-paid.jpg). | Pass |
| M · both bosses | Same protected W20 | Separate copy, public Resume, two kills, rest, Finish and Retry | [310](Arena-AR35/both-paid.jpg), W20 cleared once. | Pass |
| N · cold live slots | Jungle 6 and Arena 5 | ColdBothAndLoss in a later process | [Both actions](Arena-AR35/cold-both.jpg), same attempt, Save & Home, [stage 6](Arena-AR35/cold-continue.jpg). | Pass |
| O · cold paid | Jungle 7 and terminal | ColdPaid in a later process | [Paid result](Arena-AR35/cold-paid.jpg), still 50, [new W1](Arena-AR35/cold-retry.jpg). | Pass |
| P · free repeat | All three | OfflineCycles with production source | [Repeated results](Arena-AR35/cycles.jpg), zero starts, ties, improvement, no second grant. | Pass |
| Q · input and overlays | Three heroes | Pointer events, raycasts, focus and suspension messages | [Pause, Skills, tree and exit](Arena-AR35/controls.jpg), no stale drag or simulation behind pause. | Pass |
| R · Campaign outcomes | Ranger with live Marksman opening | Defeat at stage 6, separate protected final-stage victory | [Victory](Arena-AR35/campaign-victory.jpg) paid 835, same path with a different build. [Resume and Finish](Arena-AR35/after-victory.jpg) paid only 20. | Pass |

## Verification method

The project was unlocked. The repository runner started the pinned Unity Editor in batch mode with graphics, with a unique Editor log and NUnit XML per submission. All runs used `dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager` followed by the mode and filters. [Run filters and case counts](Arena-AR35/tests.csv) include both fixture and method selections. Per run the XML start time was checked against UTC submission, every requested fixture or method had at least one match, every case matched a filter and the case count equalled the XML total. The wrapper's fixture-only summary flags method names as absent. The actual XML method and parameter names were checked directly. P3 is excluded because no XML was produced.

The selection covered Arena simulation, score, composition, warning presentation, both bosses, XP, skill use, pause, localization, Campaign progression, Boot, save compatibility and recovery, payment, menu, preview and results. PlayMode covered the scene boundaries and timing, input, public ArenaMenuTests (FirstJungleToRetry includes the separate Locked assertions), the existing routing and warning drivers, character state and protected-file handling. It also covered the negative Test Start, Continue and ownership cases. These are targeted regressions. No whole-project suite or performance benchmark was run.

Times are UTC on 28 December 2026. E denotes EditMode and P denotes PlayMode. [PlayMode case names](Arena-AR35/playmode.txt) include repeated attempts for audit.

| Run | Sent | XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| E1 | 17:18:35 | 17:20:46 | 1607 | 1593 | 2 | 0 | 12 |
| P1 | 17:22:59 | 17:23:22 | 5 | 0 | 5 | 0 | 0 |
| P2 | 17:25:48 | 17:26:08 | 8 | 8 | 0 | 0 | 0 |
| P3 | 17:30:22 | no XML | — | — | — | — | — |
| P4 | 17:33:19 | 17:33:54 | 5 | 4 | 1 | 0 | 0 |
| P5 | 17:37:59 | 17:38:31 | 8 | 8 | 0 | 0 | 0 |
| P6 | 17:44:49 | 17:45:22 | 2 | 2 | 0 | 0 | 0 |
| E2 | 17:47:58 | 17:52:34 | 580 | 580 | 0 | 0 | 0 |
| P7 | 17:54:40 | 17:55:28 | 46 | 46 | 0 | 0 | 0 |
| P8 | 18:08:49 | 18:09:16 | 7 | 7 | 0 | 0 | 0 |
| P9 | 18:14:31 | 18:14:53 | 1 | 1 | 0 | 0 | 0 |
| E3 | 18:17:00 | 18:17:45 | 188 | 188 | 0 | 0 | 0 |
| P10 | 18:18:09 | 18:18:32 | 1 | 1 | 0 | 0 | 0 |

Latest outcome per fully qualified case gives **2,046 distinct EditMode cases, 2,034 passed and 12 skipped**, and **75 distinct PlayMode cases, all passed**. No remaining failures or inconclusive results. Of these 75, 70 are retained and five were temporary diagnostics (ColdBothAndLoss, ColdPaid, PseudoReopen, VictoryBesideArena and VerifyCompletePair). Retained PlayMode coverage includes 34 ArenaMenuTests cases, seven PathRestart cases, five routing and warning cases, seven Boot cases and 17 SaveShelter cases. P3 attempted ColdBothAndLoss, ColdPaid, RestAndDoubleBoss and FullTreeResume. It contributes no cases.

### Failures and diagnostic corrections

Exact method names are relative to `Soulvail.Tests.Game.LocalisationSweepTests` for E1 and `Soulvail.Tests.PlayMode.ArenaMenuTests` for P1 and P4.

| Run | Failed case | Diagnosis and retest |
|---|---|---|
| E1 | `Pseudo_IsTheGeneratorsOutput`, `Sweep_EveryAuthoredAssetKeyIsAlreadyCovered` | Inherited drift and untraceable keys above. Both passed E2. |
| P1 | `BackgroundReleasesDrag("OnApplicationFocus")`, `BackgroundReleasesDrag("OnApplicationPause")` | Held movement survived the interruption. Fixed in FloatingStick and passed P2. |
| P1 | `FirstJungleToRetry` | The new driver tapped the disabled Picked action. It now checks selection, then returns to Play. Passed P2 and P5. |
| P1 | `SunscarAndDifferentHeroes("axe-master")`, `SunscarAndDifferentHeroes("bladedancer")` | The trace expected a playable build in a terminal. Null-safe reporting passed P2. |
| P3 | No test result | A temporary cold reader unloaded the initial runner scene. The Editor kept ticking without advancing the test. Stopped the batch Editor, checked shelter recovery and loaded Boot before reconstructing the root. Recovered coverage in P4–P6. |
| P4 | `RestAndDoubleBoss` | The stationary helper filtered a frontal Mossguard before calling guard-piercing damage at W7. It now submits live targets to the existing resolver, which retains phase protection. Passed P6. |

The twelve skips are one `RunEndArt_Glow_IsByteForByteTheScript` and eleven `RunEndArt_IsByteForByteTheCut` cases in RunEndArtTests. External reference images under `../Soulvail_GeminiSamples/UI_v5/png` were unavailable. No skip was counted as a pass. [Exact non-passing cases](Arena-AR35/exceptions.txt).

## Save integrity and remaining scope

Before testing, the original profile was copied, checked and moved outside the live directory. SaveShelter isolated the disposable runs. After Unity exited there was no active lock or shelter, and all twelve live paths were absent. Both protected copies matched the original. The original was moved back and all twelve paths were compared with the preflight manifest.

| Path | Before and after |
|---|---|
| profile.json | SHA-256 `94558336A964831DB311ECB9C374948AB290C72FEEBB437EADE51C77BABEAB4C` |
| run.json and arena.json | Both absent |
| .tmp, .bak and .backup for each of the three primaries | All nine absent |

Only disposable traces and visual evidence are included. No owner save, settings or package changes. The test scope excludes physical touch, device suspension, physical network isolation, power cuts, live services and unaided balance. English and Pseudo are verified on the sampled Windows Editor layouts. The batch screenshots use the game camera and selected UI canvases. AR35 completes Phase 8 with 26 of 30 consolidated tasks complete. Four remain. AR36, Eliminate hot-path growth and leaks, is next and unstarted. Device budgets remain with AR37.
