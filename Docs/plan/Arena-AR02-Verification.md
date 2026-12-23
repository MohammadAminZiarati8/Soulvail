# AR02 · Arena mode boundary

[Implementation ledger](Arena-Implementation.md#phase-1--shared-foundations) · [Approved baseline](Arena-AR01-Verification.md) · [Run rules](Arena-Design.md#run-rules)

## 1. Executive summary

Arena has an explicit, validated progression choice. Existing places and Descent retain their stage flows. A configured Arena cannot start through a stage entry point, replace Continue or trigger a Campaign payout. All Arena content used here lives in fixtures. Gameplay, a production mode asset, a floor, unlock persistence and save routing remain deferred.

## 2. Starting repository state

23 December 2026, clean Windows worktree on `main` at `1b898b08f72df7a5fb691d6b88a8c351050fa8df`, synchronized with origin/main. The owner approved AR01 (`535566be`) and authorized AR02 alone. The tests below use the starting revision plus the AR02 changes. No other branch, package, scene, authored asset, project setting or save schema change is part of the task.

## 3. Existing architecture and assumptions

Paths are relative to [Assets/_Project](../../Assets/_Project/).

| Source | Dependency and consequence |
|---|---|
| `Game/Composition/BootInstaller.Install`, `Game/Authoring/ModeDefinition.ToSpec`, `Core/Content/ContentCatalog` | Definitions convert once in boot order. The earlier discriminator was an optional Campaign XP profile. Endless only changes the final depth. A list of arenas already means rooms, including Campaign rooms. Neither endlessness nor room membership identifies Arena. |
| `Core/Run/RunConfig`, `Game/Composition/RunInstaller.CreateRandom`, `RunTicker.Start` | A pending launch carries ids, a seed and optionally a v8 snapshot. The installer restores the five RNG streams and constructs scoped subscribers. Direct Play previously used catalog row zero. The ticker gets the stage from the snapshot or mode. No installer or lifetime changes were needed. |
| `Core/Run/RunSession.Start`, `Core/Director/WaveComposer.Compose`, `Core/Stage/StageFlow` | A populated roster activates stage budgets, scripts and composition before RunStarted. StageFlow handles clear, gates, room changes and advancement. An empty roster still permits an opening RunRecorder snapshot. Both paths need a guard before initialization. |
| `Core/Content/CampaignXpProfile`, `Core/Save/TestStart.At` and `XpBefore` | Campaign replays regular stage budgets and fractional boss XP. Without that profile, Test Start estimates legacy stage XP. The panel cycles the entire catalog, including hidden Descent. An unlisted flag alone cannot protect the shortcut. |
| `Core/Progression/PlaceUnlocks`, `Game/Presentation/MenuPresenter.PickedMode`, `Play` and `Continue` | No prerequisite previously meant open. The fallback could choose the first hidden row. Play persists selection before loading Run. Continue forwards SavedRun to PendingRun. PlaceList draws listed ids in catalog order. |
| `Game/Adapters/SaveWriter`, `ShardWriter`, `PlaceWriter`, `Core/Progression/ClassUnlocks.Earned` | Snapshot events replace Continue, death or victory retires it, and awards can grant Shards, deeds and place progress. Blocking the launch before events avoids all these side effects. These subscribers remain unchanged and still need isolation before real Arena gameplay. |

## 4. Implemented Arena contract

[ModeSpec](../../Assets/_Project/Core/Content/ModeSpec.cs) takes a final optional [ArenaRules](../../Assets/_Project/Core/Content/ArenaRules.cs) argument. `Progression` reports a single derived value. An explicit Arena block and a Campaign profile cannot coexist. Existing callers with neither use `LegacyStages`, including finite test modes. The enum is a runtime classification only. Content identity remains a ContentId.

| Property | Campaign | Descent | Arena fixture |
|---|---|---|---|
| Flow | Campaign | LegacyStages | Arena |
| Duration | 1–30 | Endless stages | Endless waves, no stage membership |
| XP | CampaignXpProfile | Authored legacy XP, uncapped | Authored capped XpCurve, no Campaign budgets |
| Skills | Free pick, level 30, 29 points | Legacy offers | Free pick, path at 11, level 30, 29 points, no Overflow |
| Floor and bosses | Place roster and authored boss stages | Legacy rooms and cycling stage bosses | One fixed floor, boss every fifth wave |
| Places | Jungle, then The Sunscar after Jungle completion | Hidden | Unlisted, excluded from place unlocks |
| Development shortcut | Both places | Still available | Excluded |
| Runtime and checkpoint | Existing stages and v8 Continue | Existing legacy stage support | Unsupported start rejected before any write |

## 5. Configuration and validation

- [ModeDefinition.ToSpec](../../Assets/_Project/Game/Authoring/ModeDefinition.cs) uses a single additional serialized integer, `_arenaBossEveryNWaves`. Zero omits the rules for older assets. Five opts in. Every other interval is rejected. The reserved `mode.arena` id requires rules even if the field is omitted. Routing uses the configuration. Unity wraps argument errors with the asset name.
- `ArenaRules.Validate` requires endless progression from 1, no Campaign XP, free pick and a finite XP cost at the level-30 cap. A finite ending is rejected. As before, the dormant final-stage number is ignored for endless modes. One point for each level gained gives 29. LevelTracker already discards excess XP at the cap. No extra Overflow, gate, point, XP allocation or transition switch was added.
- Exactly one ArenaEntry is required. Existing row and coverage validation checks its id and continuous availability from 1 to the endless bound. The content sweep checks the `arena.` namespace. There is no production floor to resolve yet. Stage boss schedules, scripted stages, Veilrot, Sanctum, Ordeal scheduling and stock are incompatible. Disabled legacy price data stays intact.
- [ContentCatalog](../../Assets/_Project/Core/Content/ContentCatalog.cs) checks any Arena roster ids against registered enemies and requires level 11 on heroes with paths. This matches the property PathFlow reads. Pathless legacy characters stay valid. A disposable Ranger clone at level 12 proves rejection only when Arena is present. Neither an outgoing nor incoming whole-place unlock link is allowed.

## 6. Campaign and Descent compatibility

BootScope order remains Jungle, Descent, Sunscar. PlaceUnlocks.Listed returns Jungle then Sunscar. Hidden Descent retains its original Test Start position and 999-stage development clamp. The existing Descent YAML round-trip still compares the complete reserialized text, permitting only the exact omitted zero defaults for boss stage and Arena interval. Unity restores the original file after this test. No existing GUID, enum ordinal, id, authored hero, profile v5 or checkpoint v8 changed.

## 7. Isolation and unsupported launches

- `MenuPresenter.PickedMode` and `RunTicker.Start` use `FirstStageMode` for fallback. An Arena-only catalog has no valid fallback and fails explicitly. Place taps cannot persist an unlisted mode. A configured Arena snapshot is hidden from stage Continue and the handler also refuses direct invocation.
- `TestStartPanel.SyncSelection` and `CyclePlace` skip Arena in both directions. `TestStart.Guard` rejects direct requests before either XP branch. `ModeSpec.RequireStages` also protects the ticker before input changes, RunSession before construction, WaveComposer before any draw and StageFlow at construction. A snapshot with a different mode id cannot masquerade as a Campaign restore.
- `ResumeFlowTests.Arena_StartAndResumeCannotReplaceRetireOrPayCampaign` uses populated and empty rosters, a real session, recorder, event hub and all three writers over InMemorySaveStore. It seeds a Jungle stage-9 checkpoint and 37 Shards, attempts fresh, resume and mixed-mode launches, then ends the session. Assertions cover unchanged RNG, no RunStarted, no live state, identical checkpoint and profile, one initial write only, zero clears and zero profile writes.

## 8. Automated test results

Unity 6000.3.23f1 (09d2ecc7fb28), Windows 11, Editor with graphics. CLI status listed no open Editor. Verified the unlocked project and pinned executable with `dotnet run --file Tools/UnityChecks.cs -- --check`. Reused the AR01 local wrapper with separate backup and job directories, one Editor at a time. Invocation follows [Workflow §2](../Workflow.md#2-verifying-in-the-editor).

```text
Unity.exe -batchmode -forgetProjectPath -projectPath <root> -runTests
  -testPlatform <mode> -testResults <job>/run.xml -logFile <job>/run.log
  [-testFilter <filter>]
```

Local evidence is under ignored `Logs/AR02/<job>/`. Each job has its own args, UTC submission, log, XML and manifests. Times are UTC on 2026-12-23. Each XML began after submission. Durations are NUnit seconds. Rows overlap and must be read separately.

| Job | Submitted | XML start | XML end | Seconds | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---:|---:|---:|---:|---:|---:|
| shelter · PlayMode | 20:54:24.190 | 20:54:37 | 20:54:37 | 0.322 | 17 | 17 | 0 | 0 | 0 |
| focus · EditMode | 20:59:24.932 | 21:00:34 | 21:00:43 | 8.640 | 514 | 514 | 0 | 0 | 0 |
| edit · full EditMode | 21:02:05.321 | 21:02:21 | 21:03:49 | 87.225 | 9,001 | 8,892 | 17 | 1 | 91 |
| play · focused PlayMode | 21:03:59.934 | 21:04:14 | 21:06:21 | 127.031 | 27 | 27 | 0 | 0 | 0 |
| boundary · final EditMode | 21:06:32.192 | 21:06:56 | 21:07:00 | 3.581 | 303 | 303 | 0 | 0 | 0 |

The independent shelter check used `SaveShelterTests`. The initial focused EditMode filter was

```text
ModeSpecTests;StageFlowTests;ModeDefinitionTests;TestStartPanelTests;ResumeFlowTests;ContentValidationTests;ContentCatalogTests;PlaceUnlocksTests;TestStartTests;RunSessionResumeTests;CampaignBossXpTests;CampaignProgressionTests;WaveComposerTests;RunSessionTests;PlaceListTests;HomeScreenTests;FreePickModeTests;LevelTrackerTests;InstallerTests
```

The first filter matched 18 fixtures. Catalog lookups live in ContentTests, so the ContentCatalogTests token selected no fixture. Full EditMode ran without filters after adding the specialization test and tightening place taps. Expanded EditMode covers shared catalog callers and serialization. Targeted PlayMode covers Boot, Menu, Test Start, both places, checkpoints and teardown. AR02 changes entry validation only, with no combat loop, migration or storage changes requiring a full PlayMode run.

- PlayMode used `BootSmokeTests;DervishCampaignTests.BladedancerCheckpoint;SaveShelterTests`.
- Final EditMode used `ContentTests;ContentValidationTests;ModeSpecTests;ModeDefinitionTests;TestStartPanelTests;ResumeFlowTests;StageFlowTests`. All 29 additions ran again, along with all 34 ContentTests cases.

## 9. Regression classification against AR01

Compared NUnit case multisets by full name, result and label with `Logs/AR01/edit/run.xml`. All 8,972 existing rows matched. All 29 additions passed, comprising ModeSpec 7, StageFlow 1, ModeDefinition 15, ContentValidation 1, ResumeFlow 4 and TestStartPanel 1. The 17 failure messages also matched exactly. No historical failure was fixed or suppressed.

| Existing group | Message or observation |
|---|---|
| LowerControlsArt | Expected inventory length 43, actual 61. |
| HeroGrid | Nine card/page cases threw ArgumentOutOfRangeException for index. Two portrait fits threw NullReferenceException. Roster count expected 4, actual 0. |
| Palette | Expected nine Essence readers, found twelve. Expected no serialized player cyan, found entries including PlaceCard.prefab and Menu.unity. |
| EnemyHealthBar | Both batch DPI comparisons print expected and actual (0.60, 0.60). See [Traps §7](../Traps.md#7-tests-nunit-allocation). |
| Environment | `Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock` remained inconclusive with the Editor clock running. All 91 ignored cases still lack external GeminiSamples UI art inputs. |

Full names of the inherited failures follow.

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

## 10. Unity Editor verification

The Editor rebuilt the assemblies without compiler errors or warnings. The forced reimports in ModeDefinitionTests converted all three shipped assets successfully. The full run passed all 32 content validation cases, 79 JungleTests and 124 SunscarTests. The panel fixture inserted Arena before the real Boot catalog rows and checked selection, filtering in both directions and the actual Begin handler. Both existing stage-25 launches still banked 29 points at level 30.

All 27 selected PlayMode cases also passed in the AR01 full 278/278 baseline. BootSmokeTests passed 8/8, including ordinary Play, both places, scene lifetime and Continue. The existing [checkpoint driver](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs) passed 2/2. SaveShelterTests passed 17/17 again. The checkpoint runs used assisted combat and actual Test Start, passage, Quit, Continue and fresh Play paths.

| Place | Test Start 25 seed | Observed after Continue | Disposable v8 comparison |
|---|---:|---|---|
| Jungle | 34206031 | Stage 26, level 30, HP 187/187 | Two captures match except writtenAt |
| The Sunscar | 34231906 | Stage 26, level 30, HP 187/187 | Two captures match except writtenAt |

Inspected the 1280 × 720 Game view captures in `Logs/AR02/play/`, using `B06c-` and `B06c-Sunscar-` with `Quit1-720.jpg` and `Continue1-Run-720.jpg`. Both menus showed the selected place, Play and Continue at stage 26. The Sunscar card still lacked a thumbnail as in AR01. Each Continue showed the correct environment, level, HP and controls. There was no intentional visual change.

**Console review.** PlayMode emitted the three expected simulated shelter recovery/conflict warnings in isolated folders. No gameplay storage or compilation error appeared. Both full EditMode logs had 61 Debug warning/error entries, including intentional invalid authoring, failed writes, corrupt disposable saves and the direct-Play seed warning. The message summaries differed only in temporary paths and seed. Startup again reported licensing client token/entitlement messages and D3D12 info queue availability. The Editor completed every job.

## 11. Save integrity verification

The only original save was the 870-byte profile.json. Both before and after the checks its SHA-256 was

```text
E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9
```

An independent verified copy remains outside the repository in `%TEMP%\Soulvail-AR02-4c6421db-eca9-4a91-9cc6-6fe4101c5a0b`. Before each launch with Unity closed, the wrapper verified the backup and owner manifests, parked the original outside the live path and installed twelve disposable sentinels. These covered profile, run and arena with bare, tmp, bak and backup suffixes. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) protected these during PlayMode. After each Editor exit the wrapper compared every sentinel hash before restoring and rechecking the original. All five pre/post manifests matched and all five owner manifests matched the starting hash. No run, Arena, staging, backup or pending shelter remained in the live directory.

## 12. Known risks and limitations

The validated floor is a content reference. Scene binding, geometry, gate absence and navigation require the AR09 greybox. AR02 has no Arena launch, wave director or second save slot. Bypassing the guards in later work before isolating subscribers could overwrite Campaign progress. The test evidence covers Editor behavior with graphics and disposable saves. No phone build, full PlayMode rerun or visual redesign was part of this boundary change. The inherited presentation failures and external art exclusions remain open.

## 13. Recommendations

After approval, proceed to AR03. Explicit load outcomes and ordered durable profile writes are prerequisites for adding independent progress safely. Keep the existing guards until the dedicated launch and writer isolation work in AR06 and runtime in AR12. Add the unlisted asset with a neutral temporary floor in AR09. Defer XP allocation to AR14, dedicated visual direction to the owner and cloud integration to its separate workstream.

## 14. Final AR02 acceptance status

**AR02 complete, 2/42, ready for owner review.** No new regression or verification blocker remains. The whitespace gate checked all 19 changed C# files. Local links, the task diff and `git diff --check` were reviewed. Unity's automatic TimeManager reserialization was reverted and its original hash confirmed. No subsequent Arena task has started.
