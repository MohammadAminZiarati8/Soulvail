# AR01 · Safe Arena development baseline

[Implementation plan](Arena-Implementation.md#phase-1--shared-foundations) · [Previous verification](Dervish-B07a-Verification.md#local-test-record--v9) · [Save policy](../adr/0007-save-store-async-local-first-versioned.md)

## 1. Executive summary

**Ready for owner review.** PlayMode passed 278/278 including all 17 shelter cases. EditMode reproduced all 17 B07a failures with identical messages and no new failures. Assisted Unity Editor runs completed both campaigns and four stage-26 Continue cycles in the full suite. The original profile and all twelve disposable files matched their starting hashes after every job.

## 2. Starting repository state

23 December 2026, Windows, `main` at `367d1df5b68444bb6c79174c8db8f109c9063a7a`, in sync with origin/main. The previously verified gameplay commit was `4ba66060`. AR01 was unchecked. The working tree already contained modified Architecture.md and GameDesign.md and untracked Arena-Design.md, Arena-Implementation.md and Progression-Ideas.md. Only the implementation plan was edited among those drafts. The owner confirmed Arena for launch and authorized AR01 alone.

The two changed C# files belong to the PlayMode tests. Production code, v5/v8 schemas, assets, Unity metadata, packages and project settings stay at the starting revision. There is no Arena gameplay, slot, migration, cloud provider or art change.

## 3. Save architecture inventory

Paths below start at [Assets/_Project](../../Assets/_Project/). See [architecture §10](../Architecture.md#103-persistent-survives-app-kill) and [ordering invariants](../Invariants.md#181-ordering).

| Source and entry point | Observed behavior and interference risk |
|---|---|
| `Core/Ports/ISaveStore.cs`, `Core/Save/SaveDtos.cs`, `SaveMigrations.cs` | One profile and one run. Pure migrations accept profile v1–5 and run v1–8. The run carries the hero, mode, stage, clock, seed, five RNG positions, health, build, Manual slots and economy. No second identity or settlement receipt exists. |
| [LocalJsonSaveStore](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) · `Read`, `Discard`, `Write`, `Rename`, `ClearRun` | Synchronous local I/O behind Task APIs. JsonUtility mirrors write to the target plus `.tmp`, then move or replace without a backup. Windows replacement retries twice under the guarded conditions. Read failures can look like absence. Invalid or unsupported JSON can be deleted. Clear deletes only run.json. Never use a real save for corruption tests. |
| `Game/Composition/BootInstaller.Install`, `BootFlow.Start`, `LoadProfile`, `LoadRun` | Boot registers the store at persistentDataPath, ProfileStore, SavedRun and PendingRun. It starts independent reads and loads Menu. A missing profile yields defaults. A loaded run seeds Continue. A truly delayed adapter could race the menu. |
| [ProfileStore](../../Assets/_Project/Game/Adapters/ProfileStore.cs) · `Adopt`, `Save`, `Pick`, `Unlock` | Adopt replaces memory only. Save advances memory before completion and logs faults. Selection, purchases, HapticsSettings, FirstActiveHint and run results share whole-profile updates. No queue across delayed writers. A stale completion could undo another change. |
| `Game/Presentation/MenuPresenter.Play`, `Continue`, `TestStartPanel.Begin` | Play persists selection and calls PendingRun.Set with a fresh seed. Continue passes SavedRun.Value to PendingRun.Resume. Test Start fabricates a snapshot via TestStart.At and uses the same Resume path. It can write actual progression. SavedRun is the boot-lifetime Continue mirror. PendingRun is the launch payload. |
| `Game/Composition/RunInstaller.CreateRandom`, `RunTicker.Start`, [RunSession.Start](../../Assets/_Project/Core/Run/RunSession.cs) | Restore seed and stream positions before draws. Start validates the payload, captures opening RNG before composition, rebuilds path, progression, growth, tree and Manual slots and restores HP last. RunStarted precedes the opening RunRecorder.Take and SpawnAll. PendingRun.Clear follows successful Start. Even a fresh start can replace Continue immediately. |
| `Core/Stage/StageFlow.Tick`, `Advance`, `Core/Run/RunSession.Tick`, `Core/Save/RunRecorder.Take` | A populated roster activates stage composition. Nonfinal Clear records the next stage before gate passage. Advance sweeps enemies, attacks and the director. Victory ends without a new checkpoint. Stage changes would reset state that a continuous fight might need. |

### Writers and settlement

`Game/Composition/RunInstaller.Install` registers scoped writers. RunTicker constructor dependencies establish subscriptions before Start. These subscribers do not distinguish a future Arena attempt.

| Subscriber in Game/Adapters | Event and effect |
|---|---|
| [SaveWriter](../../Assets/_Project/Game/Adapters/SaveWriter.cs) | `OnSnapshotTaken` handles RunSnapshotTaken, sets SavedRun and enqueues SaveRun. PlayerDied or ModeFinished invokes `RetireCheckpoint`, unsubscribes, clears memory and queues ClearRun behind pending writes. The chain belongs to this writer. A failed operation logs an error. A new scope does not inherit the queue. |
| [ShardWriter.OnShardsAwarded](../../Assets/_Project/Game/Adapters/ShardWriter.cs) | ShardsAwarded increments the wallet, merges discoveries, evaluates ClassUnlocks.Earned and saves the profile. Reusing the event can grant Campaign deeds and repeated payment. |
| [PlaceWriter](../../Assets/_Project/Game/Adapters/PlaceWriter.cs) | `OnShardsAwarded` remembers depth, `OnModeFinished` remembers completion, `OnRunEnded` flushes pending best stage and finished mode into the latest profile. A plain scene teardown has no pending award. |

- Death publishes PlayerDied → ShardsAwarded → RunEnded. Victory publishes ShardsAwarded → ModeFinished → RunEnded. `RunSession.PublishPayout` uses current stage on death and final stage + 1 on victory. `Core/Run/ShardPayout.For` pays 10 per depth, 50 per scheduled boss below it and 25 per new introduction. A stage number cannot prove a particular kill.
- `PausePresenter.Quit` closes Pause and leaves for Menu. `RunTicker.Dispose` calls `RunSession.End`. RunEnded alone neither pays nor retires Continue. A durable run clear and a durable reward write are separate operations.

## 4. Save protection changes

[SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) runs before Play and after leaving Play. Unity creates different callback instances. [SaveShelterTests](../../Assets/_Project/Tests/PlayMode/SaveShelterTests.cs) audits the per-fixture attributes, including fixtures run alone.

- Exact names are `profile.json`, `run.json` and `arena.json`, each bare or followed by `.tmp`, `.bak` or `.backup`. Only `.tmp` is written today. The other suffixes are defensive test coverage. No wildcard deletion. The shelter never decodes these files.
- Setup creates an exclusive owner record with the Editor process ID, moves each original into `PlayModeShelter` or records absence with an empty `.absent` marker. A directory, link or access error cannot silently become an absent file. A second setup refuses a live owner. A failed parking pass attempts rollback immediately.
- Cleanup consumes the parked file or absence marker last. No record means untouched or already restored. The same operation can resume after an interrupted move. Conflicting records stop restoration for that path. Unknown entries prevent nonrecursive folder removal.
- A later setup recovers a dead Editor's records or a legacy shelter first. Conflicting live bytes move to a separately named `PlayModeShelter-recovered-<guid>` directory for inspection. Recovery cannot tell disposable writes from progress made after a crash. Keep that directory until reviewed.
- All destructive cases run in a unique temporary folder. Seven additions cover two complete cycles with every path present or absent, nested refusal, rollback after both main files move, a thrown test with only an orphan temp, interruption partway through cleanup and contradictory evidence. The updated prior recovery case checks both parked originals and both conflicting live files. The process-exit simulation substitutes an unused PID. No Editor was killed.

## 5. Existing technical dependencies

### Pools and limits at the starting revision

| Source | Capacity and failure mode |
|---|---|
| `Game/Composition/BootInstaller`, `RunInstaller.Install`, `Core/Director/SpawnDirector.CapWeight` | 28 device cap, 64 snapshot/registry slots. Pending arrivals and brood reservations count toward composition pressure. Neither limit proves phone performance. The [low-tier budget](../Architecture.md#14-performance-rules) is 18. |
| `Core/Ai/EnemyRegistry.Spawn` and `Clear`, `EnemySystem.SpawnBoss`, `KillSummons` | Registry grows agents on demand until full, then throws. Clear recycles IDs. Boss creation can allocate behaviors. Killing a boss can remove all live summons, regardless of which boss created them. |
| `Game/Pooling/ViewPool<T>.Get` and `Release`, `Game/Composition/RunScope.PrewarmCount`, `Game/Views/EnemyViews` | Empty pool calls Create. Prewarm is zero without a dummy spec, otherwise max(dressed count, 28) + 1 for the shared and configured enemy body pools. A prewarm count is no hard cap. |
| `Game/Arena/ArenaPool.OnStageCleared`, `OnStageArrived`, `Obtain` | Caches room instances by ID, prepares the next room at clear and raises the selected view at arrival. This already serves Campaign. A fixed floor cannot rely on another arrival for cleanup. |
| `Core/Combat/ProjectileSystem.Fire`, `RunScope`, `ProjectileViews`, `AxeViews` | 32 projectile slots. Full returns NoProjectile. Default projectile view prewarm 32, class prewarm 14 (2 × 7), separate impacts. Eight axe slots. ConeOverlapQuery defaults to 32. |
| `Core/Ai` and `Core/Combat` system constants, `RunScope.Configure`, `BossViews` | Minions 8, pets 4, shades 8, lures 2, traps 2, thorns 12, zones 8, lanes 4, shockwaves 4, fissures 8. Threat arrows and telegraph rings prewarm 8 each, beat 1, chain links 16. Simultaneous bosses can exhaust cues independently of body count. |
| `Game/Presentation/HudPresenter.OnBossPhaseChanged`, `Game/Views/BossViews.ClearBossLeftovers` | One tracked boss ID. Several effects depend on StageArrived or individual retirement. Check for hidden attacks, stale IDs and leaked props before pairing bosses. |

### Reusable tests and drivers

Each count below is a passing subset of the full suite. Fixture names omit the Tests suffix.

| Area | Fixtures |
|---|---|
| EditMode contracts | SaveDto 62, SaveMigration 25, InMemorySaveStore 6, LocalJsonSaveStore 38, PlayerProfile 10, ProfileStore 11 |
| EditMode checkpoints and rewards | RunRecorder 29, SavedRun 6, SaveWriter 19, ShardPayout 18, ShardWriter 16, PlaceWriter 9, RunSessionResume 58, ResumeFlow 27 |
| EditMode control and lifetime | TestStart 10, TestStartPanel 8, RunPause 13, PausePresenter 25, StageFlow 76, ViewPool 4, ArenaPool 22 |
| PlayMode | BootSmoke 8, AxeMasterCheckpoint 4, AxeMasterPause 1, AxeMasterPoolStress 2, BladedancerCampaign 7, DervishCampaign 17, PoolingLifecycle 6, SoulBondCampaign 16, SaveShelter 17 |

`Tests/Core/Fakes/InMemorySaveStore` and `RecordingEvents` support isolated persistence and event-order tests. Use `Tests/Core/Support/AllocationAssert.None` for hot paths. LocalJsonSaveStoreTests uses disposable disk paths. For real scenes use `Tests/PlayMode/Support/AxeMasterCampaignDriver` and `DervishCampaignFixture` below. StartSeeded can reproduce a Test Start. Ordinary Play and Test Start use changing seeds.

## 6. Automated test results

Unity 6000.3.23f1 (09d2ecc7fb28), Windows Editor with graphics, main at `367d1df5` plus the AR01 test changes. Unity CLI status showed no attached Editor and the project was unlocked. Used the [unlocked worktree procedure](../../.amh/context/repo-map.md#local-review-build-and-tests), one Editor at a time. The shelter filter ran first because every scene test relies on it. Both full suites were unfiltered. The capture run repeats existing cases separately.

```text
Unity.exe -batchmode -forgetProjectPath -projectPath <root> -runTests
  -testPlatform <PlayMode|EditMode> -testResults <job>/run.xml -logFile <job>/run.log
```

Local evidence in ignored `Logs/AR01/<job>/` includes args, submit, run.xml, run.log and save manifests. Every XML start was checked against its own UTC submission. Duration is NUnit wall time in seconds. Reruns are excluded from full-suite counts.

All times UTC on 2026-12-23. The two comparison rows are the previous full runs from [B07a](Dervish-B07a-Verification.md#local-test-record--v9).

| Job | Submitted | XML start | XML end | Seconds | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---:|---:|---:|---:|---:|---:|
| shelter · PlayMode filter SaveShelterTests | 20:05:57.982 | 20:06:13 | 20:06:14 | 0.358 | 17 | 17 | 0 | 0 | 0 |
| play · full PlayMode | 20:06:33.323 | 20:06:47 | 20:41:19 | 2071.859 | 278 | 278 | 0 | 0 | 0 |
| edit · full EditMode | 20:41:24.846 | 20:41:37 | 20:43:05 | 87.677 | 8972 | 8863 | 17 | 1 | 91 |
| capture · PlayMode filter DervishCampaignTests.BladedancerCheckpoint | 20:43:11.455 | 20:43:25 | 20:44:15 | 50.205 | 2 | 2 | 0 | 0 | 0 |
| B07a play | 15:50:52 | 15:51:11 | 16:28:22 | 2230.606 | 271 | 270 | 1 | 0 | 0 |
| B07a edit2 | 15:46:42 | 15:46:55 | 15:48:27 | 91.227 | 8972 | 8863 | 17 | 1 | 91 |

## 7. Failed test classification

Compared case multisets by fully qualified name, result and NUnit label with the local B07a `edit2` and `play` XML. All 8,972 EditMode triples matched, including all 17 failure messages checked separately. PlayMode retained 270 passing triples, added seven passing shelter rows and changed one previous failure to a pass. No AR01 regression was found.

| Classification | Evidence and relevance |
|---|---|
| Existing HUD inventory, 1 | LowerControlsArt expected 43 pieces and counted 61. Revisit when inventory changes during UI work. |
| Existing legacy hero grid, 12 | Nine card/page cases threw ArgumentOutOfRangeException (index out of range), both portrait fits threw NullReferenceException and roster count expected 4 but got 0. Keep live Heroes routing in integration checks. |
| Existing palette, 2 | Expected 9 Essence readers, found 12, including newer card and top-bar readers. Expected no serialized player cyan, found entries including PlaceCard.prefab and Menu.unity. Relevant to future UI color verification. |
| Existing batch-sensitive sizing, 2 | Both enemy bar comparisons printed expected and actual (0.60, 0.60). [Traps §7](../Traps.md#7-tests-nunit-allocation) records DPI sensitivity. Check real display sizing before using this as an Arena HUD gate. |
| Environment exclusions | `Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock` was inconclusive because the Editor clock had advanced. All 91 skips were Ignored, missing sibling Soulvail_GeminiSamples art inputs under UI_v2/png (49), UI_v3/png (17), UI_v4/png (13) and UI_v5/png (12). |
| Historical PlayMode timeout | `Soulvail.Tests.PlayMode.AxeMasterPoolStressTests.MaximumRankAxeMaster` had timed out at stage 26 in B07a. This time it passed in 119.118 s with 195 pair hits, 22 early turns, 32 Hurl hits and zero residual tracked objects/timers in that room. Keep seed sensitivity as a risk. No timeout or combat tuning changed. |

**Failed cases in this baseline** (EditMode only)

```text
Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
```

## 8. Campaign gameplay verification

[Campaign driver](../../Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs) · [Full routes](../../Assets/_Project/Tests/PlayMode/BladedancerCampaignTests.cs) · [Checkpoint routes](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs) · [Disk and results assertions](../../Assets/_Project/Tests/PlayMode/DervishCampaignFixture.cs)

**Editor control runs.** `BladedancerCampaignTests.EarnAndSpendAcrossEveryGate` used the existing Dervish build. `AxeMasterCampaignDriver.Boot` checked the shelter, reset the launch and save mirrors and wrote an eligible disposable profile. The Sunscar fixture flags Jungle complete. Boot loaded Menu. The driver clicked interactable Heroes, hero card, Select, Places, place card and Play controls through pointer events. Both fresh runs started without Continue. `BootSmokeTests.Boot_ReachesMenu_WithinFiveSeconds` also passed. Boot reloads share the existing boot container.

| Full PlayMode observation | Jungle | The Sunscar |
|---|---|---|
| Play seed, test duration | 31021000, 115.411 s | 31136359, 153.796 s |
| First 4 s at 30 Hz, standing still | 100 HP, 0 XP, level 1, 4 basic releases | 100 HP, 0 XP, level 1, 2 basic releases |
| Bosses 5 / 10 / 15 | Old Croaker / Mother Pitcher / Mossguard Warlord | Duneclaw / Shardback / Hierophant |
| Bosses 20 / 25 / 30 | Thornheart / Gravemaw / Apex | Sundial Colossus / Carrion Matriarch / Buried King |
| Level and purchased ranks at stages 5, 7, 8, 25 | 8/7, 10/9, 12/11, 30/29 | 8/7, 10/9, 12/11, 30/29 |
| Nonfinal writes read back at Clear | 29, stages 2–30 | 29, stages 2–30 |
| Victory | One finish, one payout, positive balance, best 31 | One finish, one payout, positive balance, best 31 |
| Separate Test Start 25 → 26 seed, full suite | 31791781 | 31813703 |
| Manual slots at Continue | Cuts, Dancing, Fan, Crosswind | Crosswind, Dancing |

After the unassisted openings the driver used protection, healing, accelerated stepping, repositioning and direct damage against spawned enemies. It checked the configured boss bodies at all six stages, actual clear events and one write per nonfinal stage. `ClearAndCheckDisk` waited for SaveWriter, then checked the v8 payload against the mirror. Both victories retired Continue in memory and on disk. Results → Home returned to Play, fresh Play started an empty build, an injected defeat paid once, Home succeeded again and Test Start 1 worked. These are assisted integration checks.

**Pause and restoration.** `DervishCampaignTests.BladedancerCheckpoint` used the real Test Start handlers and a full build at 25. OpenPause and OpenTree checked the panel and zero time scale. Resume allowed the boss encounter and passage. Both places ran two Pause → Quit → Menu → Continue cycles at 26. The driver checked disposal, the localized Continue stage and disk content before the next scope could write, then verified restored state, ordered skills, clean temporary effects, movement after Resume, defeat, Home and fresh Play. Each checkpoint had level 30, HP 187 as printed, zero shield, XP and spare points and 29 purchased nodes.

**Repeat evidence.** The focused run set `SOULVAIL_CAPTURE` to an empty job directory. The existing driver produced 435 JPEGs and four disposable v8 checkpoints in `Logs/AR01/capture/`. The two JSON payloads for each place matched exactly after removing only writtenAt. These are separate runs from the table above.

| Captured checkpoint | Jungle | The Sunscar |
|---|---:|---:|
| Seed | 32881734 | 32906671 |
| Spawn | 12949844327552342461 | 15122541703782401070 |
| Offers | 8027972833915152114 | 9914717239789047011 |
| Affixes | 16212282824066911385 | 15842501210367342916 |
| Drops | 12819305116152964878 | 12704204293178246034 |
| Misc | 10475244786275584185 | 17437513747110237288 |

Inspected the 1280 × 720 images in both places. Use prefix `B06c-` for Jungle and `B06c-Sunscar-` for The Sunscar. `Quit1-720.jpg` shows the selected place, Dervish and Continue at stage 26. The Sunscar place row has no thumbnail in this sample. `Continue1-Run-720.jpg` shows stage 26 at level 30 with 187/187 HP and four skills. `B07a-mode.jungle-results-26-720.jpg` and `B07a-mode.sunscar-results-26-720.jpg` show defeat with five bosses and 735 / 860 Shards respectively. Test Start skipped earlier bosses, illustrating the depth-based calculation. `Fresh-Run-720.jpg` shows stage 1, level 1 and 100/100 HP. Prefixes come from the reused drivers. The files are local evidence and are excluded from Git.

**Console.** Full PlayMode logged the duplicate EventSystem during `FrameOrderTests.Arc_CircleReceivesUiRaycasts`, the direct-Play fallback seed warning and the expected simulated shelter recovery/conflict warnings in disposable folders. No gameplay save error or compiler error was seen in this run. Batch logs included licensing client token/entitlement messages and a D3D12 info queue warning at startup. The Editor completed the suite. Evidence comes from Editor PlayMode with graphics, without a phone or manual input.

## 9. Save integrity verification

Owner profile SHA-256, 870 bytes

```text
E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9
```

Before Unity started, the save directory contained only profile.json among save files. No run.json, arena.json, staging or backup files or pending shelter existed. The hash matches the B07a record. A separately verified copy is outside the repository in `%TEMP%\Soulvail-AR01-9d59b5034b6d457e9f8e86c53c6ac262`.

For each job, with Unity closed, the local wrapper moved the original profile out of the test path, verified the parked hash and installed twelve distinct disposable JSON sentinels. PlayMode then sheltered the sentinels. The wrapper waited for the Editor process to exit, rejected leftover shelters, compared every name and SHA-256, moved the sentinels aside, returned the original and checked the owner manifest. `pre.txt` and `post.txt` match per job, and every `after.txt` matches `before.txt`. Final inspection found the original profile alone and no pending shelter. No personal save content is included here.

## 10. Known risks and limitations

- The shelter protects attributed PlayMode fixtures. Ordinary Play, Test Start outside the runner and a standalone player use real storage. Never run another writer against the same directory. Same-machine process IDs identify live Editors conservatively. A reused PID may delay recovery. An abandoned run in a still-open Editor requires cleanup or closing that Editor before recovery.
- If interrupted, stop other writers, copy the complete save directory including PlayModeShelter, then recover with the shelter fixture before ordinary play. Inspect any recovered conflicts and compare original hashes. An invalid owner, contradictory marker or filesystem obstacle requires inspection. Retain all copies. New filename conventions must extend the allowlist and tests before disk testing.
- The tests simulate interruptions between filesystem operations. They do not measure storage loss on power failure, device suspension, physical touch, sustained phone performance or balance. The current adapter still discards some invalid saves. UI failures remain relevant to later entry, HUD and results checks.

## 11. Recommendations for upcoming Arena tasks

After owner approval, start **AR02**. Make the mode boundary explicit before sharing launch or event paths. A populated roster currently enters Campaign-style stage flow and even an empty one still takes the opening snapshot. Endless alone also describes Descent. Preserve listed-place order and exclude the new mode from Campaign shortcuts. Later save work should compare both slots and the latest profile across failures, including delayed callbacks and death. Keep cloud integration separate. Keep the neutral greybox until the owner approves a dedicated visual identity.

## 12. Final AR01 acceptance status

**AR01 complete, 1/42.** Both full suites and the two campaign controls are recorded. All new tests passed, the save checks matched and no AR01 blocker remains. The historical failures and environment gaps above remain open. Both C# files passed the whitespace gate. The Editor's automatic TimeManager reserialization was restored and its starting hash verified. Local links, whitespace and the final task diff were checked. Await owner approval before AR02.
