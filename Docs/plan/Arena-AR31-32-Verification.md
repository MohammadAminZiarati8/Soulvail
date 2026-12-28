# AR31–32 · Arena in the ordinary menus

28 December 2026 · main at 4a584474 plus this change · Unity 6000.3.23f1 on Windows · [task](Arena-Implementation.md#phase-7--environment-and-minimal-ui)

## Entry

The Play shortcut opens Places. The Campaign list stays on the left with its own Continue action when a stage is saved. The right-hand card shows Arena access, the selected hero’s and overall records and one action. Continue names the checkpoint’s place and stage on both surfaces. A saved Arena names its own hero and wave or rest even if the player changes the hero used for future attempts.

| Before | Public route |
|---|---|
| [Play](Arena-AR31-32/beforePlay.jpg) | [Play with both slots](Arena-AR31-32/bothPlay.jpg) |
| [Heroes](Arena-AR31-32/beforeHeroes.jpg) | [Select from Arena](Arena-AR31-32/choose.jpg) |
| [Places](Arena-AR31-32/beforePlaces.jpg) | [Locked](Arena-AR31-32/locked.jpg) · [Free start](Arena-AR31-32/entry.jpg) · [Both destinations](Arena-AR31-32/both.jpg) |
| [Campaign Continue](Arena-AR31-32/beforeContinue.jpg) | [Different saved hero](Arena-AR31-32/mismatch.jpg) · [After Arena Finish](Arena-AR31-32/after.jpg) |
| [Pause](Arena-AR31-32/beforePause.jpg) | [Arena Pause](Arena-AR31-32/pause.jpg) · [Skills](Arena-AR31-32/skills.jpg) · [Tree](Arena-AR31-32/tree.jpg) |

- [MenuPresenter](../../Assets/_Project/Game/Presentation/MenuPresenter.cs) owns the reservation and scene change. [ArenaMenu](../../Assets/_Project/Game/Presentation/ArenaMenu.cs) builds once from the Campaign scroll rect and existing frame bound in [Menu.unity](../../Assets/_Project/Scenes/Menu.unity). It reuses button faces, pressed states, font, Palette, safe parent and Heroes tab. Selecting from Arena returns to Places. The Arena mode stays outside Campaign picks and Test Start.
- Access follows the acknowledged profile flag from [AR04](Arena-AR04-Verification.md). The appointed Jungle stage 5 Croaker kill qualifies independently of later defeat. Legacy migration can accept a completed Jungle or validated progress beyond five. Stage five alone, an invalid stage, other destinations and filtered Test Start progress do not qualify. The historical ambiguity of indistinguishable old saves remains.
- Hero eligibility comes from the same supported heroes and skill trees used by ArenaRecorder plus roster and ownership checks. ArenaSettlement.BestWave includes the active attempt’s reached wave. Previewing a wave grants no record. Ties display independently. Empty records read “None yet”.
- Fresh start calls ArenaSaveWriter.Prepare with a new attempt ID and the existing tick seed source. After binding and opening acknowledgement it uses the same PendingRun.Resume path as Resume. A failed scene request releases its reservation and leaves the accepted opening available. A healthy Arena can launch while the Campaign slot is unavailable.
- A live attempt offers only Resume. A terminal with payment pending follows the writer’s recovery path. After a restart a paid result can be dismissed from Places by exact stamp. [Failed load](Arena-AR31-32/failedLaunch.jpg) · [Blocked evidence](Arena-AR31-32/recovery.jpg) · [Recovered payment](Arena-AR31-32/recovered.jpg)

## Pause, Home and settlement

[PausePresenter](../../Assets/_Project/Game/Presentation/PausePresenter.Arena.cs) uses the current panel and RunPause holder. The two bottom actions share the previous Quit row. Campaign keeps its usual Quit. Skills returns to Menu ownership. The free tree hands ownership back even under a background hold. Escape backs out one level. The stick releases its touch and queued skills clear at pause. The release frame cannot deliver a second gameplay command. Storage and background holds remain independent.

[Save & Home](Arena-AR31-32/save.jpg) explains opening replay. [Rest](Arena-AR31-32/saveRest.jpg) restarts from the committed rest with the already-applied recovery. Movement and purchases during rest commit at the next opening. The writer joins ordered work and checks the current profile and complete accepted snapshot against disk before leaving. There is no mid-wave snapshot, payment or retirement. A failed check leaves the panel open with [Retry and Cancel](Arena-AR31-32/homeError.jpg).

[Finish](Arena-AR31-32/confirm.jpg) quotes ArenaTotals.BaseDue. RunSession resolves already-reported physics hits at pause so an appointed kill can enter the journal before the quote. The existing Finish command checks life, phase, pause and storage. Death wins a lethal race. The original terminal and profile receipt must both be durable before RunEndPresenter displays the existing wave, boss and Shard rows with Home. Retirement uses the exact terminal stamp. [Cancellation](Arena-AR31-32/cancel.jpg) returns to Pause or to the running rest, according to where the dialog opened.

The [optional shortcut](Arena-AR31-32/shortcut.jpg) reads the completed wave and existing boss cadence. It appears only during a live boss rest. The click rechecks phase and remaining time. No new timer or recovery runs in the UI. [Last frame](Arena-AR31-32/last.jpg) · [Boss confirmation](Arena-AR31-32/bossConfirm.jpg) · [Paid](Arena-AR31-32/bossPaid.jpg)

## Public journeys

[PlayMode](../../Assets/_Project/Tests/PlayMode/ArenaMenuTests.cs) sends pointer clicks to enabled production controls in Boot, Menu and Run. Profile fixtures establish access, ownership and tied records. There is no PendingRun injection in these journeys. The runs use actual simulation, navigation, warnings, saves, scenes and rewards. Input is automated. Later waves use controlled enemy damage, healing and accelerated steps. These checks do not measure difficulty or unaided win rate.

| Journey | Observation |
|---|---|
| A and F | Each hero started at level 1, W1, zero wallet, opened Skills and tree, saved during warnings, changed selection, resumed the same opening, seed, hero and build, finished at zero and repeated for free with the newly selected hero. [After saving](Arena-AR31-32/saved.jpg) |
| B | Campaign Play as Beastmaster, Quit with a Jungle checkpoint, Ranger Arena, Save & Home, restart, Campaign Continue, Quit, Arena Resume. Compared inactive bytes around each Arena interval. [Campaign after settlement](Arena-AR31-32/campaign.jpg) |
| C | A protected seed-4 opening entered through public Resume. Ordinary rest and W5 boss rest survived Home and Resume. Ignoring Finish admitted W6. [Ordinary](Arena-AR31-32/rest.jpg) · [Boss](Arena-AR31-32/bossRest.jpg) |
| D | At W10 the shortcut held the final fraction of the countdown. Cancel allowed W11 to start. A stale click after transition did nothing. |
| E | Fresh Beastmaster start through Places, W5 rest, Finish, 50 due and paid once. |
| G | W20 opened at 221. First boss credit raised the amount to 261. Save & Home, Resume and Finish retained 261 with four bosses and no W20 clear. [Fight](Arena-AR31-32/pair.jpg) · [Resume](Arena-AR31-32/pairSave.jpg) · [Confirm](Arena-AR31-32/pairConfirm.jpg) · [Payment](Arena-AR31-32/pairPaid.jpg) |

| Hero | Public entry | Public Resume |
|---|---|---|
| Ranger | [Start](Arena-AR31-32/rangerStart.jpg) | [Restored](Arena-AR31-32/rangerResume.jpg) |
| Beastmaster | [Start](Arena-AR31-32/beastmasterStart.jpg) | [Restored](Arena-AR31-32/beastmasterResume.jpg) |
| Dervish | [Start](Arena-AR31-32/dervishStart.jpg) | [Restored](Arena-AR31-32/dervishResume.jpg) |

Three additional disposable diagnostics ran with SaveShelter. SecondProcess reloaded the exact three synthetic files from the both-slots journey in another Unity process, checked their bytes after boot, continued Beastmaster, quit, resumed Ranger and finished. BothDefeated reopened a protected W20 from AR28–29 through Places. Killing both bosses gave [the shortcut](Arena-AR31-32/shortcut20.jpg), a quote of 310 and [one payment of 310](Arena-AR31-32/bothPaid.jpg). BackAndRewardSize sent Escape through the Input System at the menu, tree, Skills and confirmation and checked the [large amount layout](Arena-AR31-32/maxPreview.jpg). The 2,147,483,647 preview was a text stress case only.

## Display and interaction

The 33 new rows bring both English and Pseudo to 765 unique matching keys. The new format arguments match. Wave and stage numbers are labels. Amounts follow the currency name, avoiding count-dependent nouns. Checked empty, equal and maximum 32-bit wave records and an [unsupported hero](Arena-AR31-32/unsupported.jpg). Pseudo includes the longer Beastmaster name. The tests force TMP measurement on the active buttons, message, record and status labels.

| Pseudo | 960 × 720, left inset | 1600 × 720, right inset |
|---|---|---|
| Play | [4:3](Arena-AR31-32/playLeft.jpg) | [20:9](Arena-AR31-32/playRight.jpg) |
| Places | [4:3](Arena-AR31-32/placesLeft.jpg) | [20:9](Arena-AR31-32/placesRight.jpg) |
| Pause | [4:3](Arena-AR31-32/pauseLeft.jpg) | [20:9](Arena-AR31-32/pauseRight.jpg) |
| Save | [4:3](Arena-AR31-32/saveLeft.jpg) | [20:9](Arena-AR31-32/saveRight.jpg) |
| Finish | [4:3](Arena-AR31-32/finishLeft.jpg) | [20:9](Arena-AR31-32/finishRight.jpg) |

The captures use the running Unity camera and the relevant production canvas via BondG5Tests.CapturePanel. The shortcut includes the HUD and pause surfaces together. The [terminal storage overlay](Arena-AR31-32/terminalError.jpg) is shown separately. Baseline and ordinary captures use 1280 × 720. The Pseudo cases simulate the two landscape directions with a 5% side inset, 2.5% vertical insets and a 340 dp safe height for pause. Reviewed contact sheets at phone scale and key frames at full size. Reduced extra styling on the ink message, fitted role, destination and currency labels, and centred the paid panel including its emblem. The portrait preview behind Play can stretch in the offscreen aspect simulation.

The test drives the ordinary Button handlers and checks the first EventSystem raycast at the centre of the hero, launch, exit, confirm and cancel buttons. It drags the floating stick into pause, closes the tree while suspended, changes focus during confirmation and submits duplicate commands. W5 and W15 advance without a click. At [W10](Arena-AR31-32/shortcut10.jpg) the hold began with at most 0.11 seconds remaining during accelerated play. The six-second rest and the existing capped 15% heal are unchanged.

## Faults and corrections

- The first PublicLoop("ranger"), PublicLoop("beastmaster") and PublicLoop("dervish") hit a null reference. Arena controls now build in Start before the first pause and are reused. The three reruns exercised the full loop.
- BothSlotsAndStorageFaults originally compared Campaign bytes across active Campaign play. Campaign can legitimately update its own checkpoint. The corrected comparison covers each inactive interval separately and verifies the resumed hero, place and seed. Exclusive file access prevented Home, and a denied terminal replacement prevented results. Unlocking the files and retrying completed the respective operations.
- The first two BackAndRewardSize diagnostics failed on batch keyboard focus and then on restoring a transient InputSettings instance. The passing diagnostic routed the virtual keyboard to the game and restored the original settings in place when transient. No input asset changed.
- Without capture, PseudoLandscape missed the ConfirmExit raycast. Restoring screen density and allowing a frame after the simulated resize fixed that case. The next full run exposed the same timing assumption elsewhere. All three PublicLoop cases saw no hit for ArenaHero. FreshBossFinish and RestAndDoubleBoss hit the scrim at ConfirmExit. A capture renders the newly enabled graphics. A synchronous raycast in the frame that activates them can still see the previous surface. The checks now wait for a live frame before querying the frontmost target. Duplicate command probes still run immediately after the first click.
- A boss hit may arrive between a simulation tick and Pause. Resolving those deaths before quoting lets the existing writer journal the single credit without advancing time. The W20 test pauses in the same frame as the hit. Delayed journal tests also check that Home waits and rejects a stale predecessor.

## Lifetime and scope

The menu refreshes on selection and persistence events. The presenter removes the shared subscriptions on disable. The run presenters unsubscribe on destruction. The buttons live with their scene. The existing pause update checks Back and the boss offer. Text changes on transitions. There is no extra ticking presenter or storage worker.

In the captured PlayMode batch each PublicLoop returned from three Run scenes. The Editor reported 495.8 → 496.6 → 496.8 MB on those returns for Ranger, 497.5 → 497.7 → 497.8 MB for Beastmaster and 507.5 → 507.3 → 507.3 MB for Dervish. The subsequent clean Menu was 413.1 MB. These are scene unload log samples with capture and asset caches. The repeat starts produced one fresh identity and one payment each. These short runs cannot establish a device memory ceiling or rule out slow leaks.

The Editor checks cover synthetic pointer events, keyboard Escape and application lifecycle messages. Physical Android Back, device rotation, touch latency, frame budgets, a long soak and abrupt OS termination remain unmeasured. No changes to the environment, Moss Shaman rendering, camera, balance, checkpoint schema or reward rates. AR33–34 owns the full results design, optional bonus and new-attempt Retry. The Retry shown here only repeats a storage operation.

## Verification record

Unity CLI status found no attached Editor. Used the unlocked project procedure in [Workflow §2](../Workflow.md#2-verifying-in-the-editor) with Tools/UnityChecks.cs and one Windows Editor at a time. Checked the NUnit XML start against each UTC submission and inspected the selected cases. The scope follows the shared launch, input, pause, save, migration, scoring, localization and settlement callers, plus scene routing and development controls. These were focused runs. The [AR01](Arena-AR01-Verification.md) full-suite baseline remains separate.

| Selection | Submitted UTC | XML start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| Original menu captures, temporary | 13:40:06 | 13:40:30 | 1 | 1 | 0 | 0 | 0 |
| PlayMode regression | 13:58:50 | 13:59:07 | 43 | 43 | 0 | 0 | 0 |
| PlayMode with BothDefeated and first keyboard diagnostic | 14:05:23 | 14:05:54 | 13 | 12 | 1 | 0 | 0 |
| SecondProcess and keyboard cleanup | 14:12:50 | 14:13:36 | 2 | 1 | 1 | 0 | 0 |
| Corrected keyboard, Pseudo and fresh boss | 14:14:33 | 14:15:18 | 3 | 3 | 0 | 0 | 0 |
| PlayMode ArenaMenuTests, retained | 14:16:36 | 14:17:53 | 11 | 11 | 0 | 0 | 0 |
| EditMode, 39 fixtures | 14:22:55 | 14:28:18 | 1400 | 1400 | 0 | 0 | 0 |
| PlayMode development checks and Pseudo without capture | 14:31:21 | 14:31:50 | 6 | 5 | 1 | 0 | 0 |
| PlayMode first full run without capture | 14:33:53 | 14:34:14 | 11 | 6 | 5 | 0 | 0 |
| PlayMode final ArenaMenuTests without capture | 14:36:08 | 14:36:24 | 11 | 11 | 0 | 0 | 0 |

Latest distinct outcomes excluding baseline captures and repeat runs were **1400/1400 EditMode** and **62/62 PlayMode**. Zero failed, inconclusive or skipped in that selection. The 59 retained PlayMode cases comprise the 11 menu cases, 43 regression cases (SaveShelter, BootSmoke, BeastmasterEntry, ArenaWarning, ArenaRouting and AxeMasterPause), three MovingRestsAndHome cases, LethalHostileHitFreezesAndLeavesBothSlotsAlone and ReviewKeys. The other three were the disposable diagnostics above. Method filters were verified by test-case name in XML because the wrapper also checks filter strings as fixture names.

EditMode fixtures included ArenaDiskTests, ArenaEntryTests, ArenaFlowTests, ArenaLaunchTests, ArenaPoolTests, ArenaReloadTests, ArenaScoreTests, ArenaSettlementTests, ArenaSnapshotTests, ArenaViewTests, AxeMasterRewardTests, AxeMasterSaveCompatibilityTests, ClassSelectPresenterTests, ClassSelectRosterTests, ClassUnlocksTests, FloatingStickTests, HeroesTabTests, HomeScreenTests, InputAdapterTests, LocalJsonSaveStoreTests, MenuLayoutTests, PausePresenterTests, PlaceListTests, PlayerProfileTests, ProfileStoreTests, ResumeFlowTests, RunEndPresenterTests, RunPauseTests, SaveDtoTests, SaveMigrationTests, SaveWriterTests, SavedRunTests, ShardWriterTests, SkillArcTests, SkillsPresenterTests, TableLocalizerTests, TestStartPanelTests, TestStartTests, TreeViewPresenterTests.

Before the baseline and all subsequent sessions the original profile was parked outside the game directory with an independently checked copy. SaveShelter isolated the disposable runs. After Unity exited, all twelve live paths were empty before restoration. The restored profile matched the original SHA-256 and the eleven absences matched for run.json, arena.json and the .tmp, .bak and .backup siblings of all three files. The TimeManager change made by Unity was restored. Formatting and whitespace checks passed.

**Status** Public Arena start and Resume are enabled. Campaign Continue remains independent. AR31–32 is complete. AR33–34 is next.
