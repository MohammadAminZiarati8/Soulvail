---
id: 01M9TW3N9JPP3Q94TD2B0NKDKD
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 1
slug: campaign-home-frame
title: Integrate the campaign frame and correct the Continue stage
stage: mobile
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode HomeScreenTests
      timeoutSec: 490
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/MenuPresenter.cs
        Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - The landscape Play tab retains the approved frame, rotatable hero,
      destination, currency and safe-area actions in the Game view.
    - Continue shows the exact checkpoint stage above Play and resumes that
      attempt. Returning to Menu still opens Play.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Game/Presentation/MenuPresenter.cs
  - Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Game/Presentation/MenuPresenter.cs
  - Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs
needs: []
needsUserInput: false
preview: The landscape campaign home shows the selected hero and destination,
  with Continue displaying the exact saved stage.
covers:
  - FR-18
  - FR-19
  - FR-20
builds:
  - android_game
  - play_home
  - home_menu
---

# Integrate the campaign frame and correct the Continue stage

## Goal
Make the existing campaign home accurately identify the stage that Continue will load. Preserve the landscape frame and ordinary entry and return routes for FR-18, FR-19 and FR-20.

## Scope
Use t1's `.amh/context/repo-map.md`, updated `CLAUDE.md`, baseline and `Tools/UnityChecks.cs` to work within the existing Boot, Menu and SavedRun flow.

### Soulvail campaign game (`android_game`)
Way in from the approved blueprint. Launch Soulvail in either landscape orientation. Boot restores the local profile and opens the Play tab. Unity Editor uses the same game screens in its Game view.

The menu has a stone top bar with the current title, Soul Shards and existing settings icon, plus a bottom bar ordered Heroes, Play, Places. The active tab lights cyan. A run replaces the menu with a full-screen arena and safe-area HUD. Pause, the skill tree and Skills appear over the frozen arena. Quit and the results Home button return to Play. Progress belongs to the local player throughout.

### Play and Continue (`play_home`)
Start a campaign with the selected hero and place or resume the saved attempt. This is also the game's title screen and return destination.

A large rotatable hero occupies the illustrated stage. The place pill shows destination and best stage, and Info opens Heroes. Center the green Play action above the bottom tabs, with blue Continue and its saved stage immediately above when available.

### Title and campaign home (`home_menu`)
A recognizable home shows the selected hero, destination and persistent currency, with immediate access to a new run or a saved attempt.

Keep the `unlock_and_enter`, `choose_axe_master`, `checkpoint_return` and `finish_and_replay` paths intact. Boot arrives at Play, Heroes and Places return there, Play starts Campaign arena (`arena`) with the current picks, and Continue resumes the saved attempt. Quit and results Home return there.

Correct the localized Continue stage in `MenuPresenter.DressButtons`. The snapshot's `StageIndex` is already one-based. Display exactly the value sent through `PendingRun.Resume`, including a checkpoint written on arrival at a subsequent stage. Preserve the existing no-save state, fresh Play behavior, input guards and localized fallback.

Update `HomeScreenTests` to exercise the real Menu scene with a recording loader and isolated saves. Cover a missing checkpoint, first stage, a representative middle stage, a later arrival and the final campaign stage. Assert that the displayed stage and pending resumed snapshot agree. Preserve the existing assertions about the tab labels, destination, selected hero, controls and button dressing. Include landscape safe-area geometry in the relevant layout checks.

Do not change checkpoint creation, saved schemas, progression, other presenters, scene assets, or the battle HUD.

## Directives
Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64. Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format.

Use VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers and Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset. Preserve Unity Audio + AudioSource + AudioClip and Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8. Verify with NUnit through Unity Test Framework 1.6.0 and Unity Test Runner EditMode tests.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md` as relevant to the menu and persistence. Follow `.amh/blueprint/blueprint.md` and the landscape decision in `.amh/decisions.md`. Keep scene-bound MonoBehaviours in block namespaces. Keep save interpretation in the established run flow and presentation in the presenter. Use the existing palette and localization keys.

## Acceptance
Run the focused `HomeScreenTests` and verify whitespace in the two edited C# files. For stage 11 the Continue label and pending snapshot both identify stage 11. The corresponding boundary cases never display stage 31 for a stage-30 save. Fresh Play uses current picks independently of the checkpoint. Inspect the landscape Menu for intact stone bars, visible currency, selected tab and correctly separated actions.

## Hints
Read `Assets/_Project/Scenes/Boot.unity`, `Assets/_Project/Scenes/Menu.unity`, `Assets/_Project/Game/Presentation/MenuPresenter.cs`, the existing `HomeScreenTests.PlayTab_SavePresent_ShowsBlueContinueAndGreenPlay`, `Assets/_Project/Core/Save/SaveDtos.cs` and `Assets/_Project/Core/Run/RunSession.cs`. The current `StageIndex + 1` expression and the stage-12 expectation for a stage-11 snapshot are the discrepancy. Reuse `ui.menu.continue.stage`. The tests already supply `InMemorySaveStore`, `SavedRun`, a scene fixture and a recording loader.

## Report — attempt 1 (2026-12-14T19:35:58.003Z)

- Outcome: done — verified
- Sessions: `01a275ff-3301-7841-ba45-d8081466a5d9` · cost $5.2974 (list price)
- Reported status: done
- Summary: Continue now displays and resumes the exact saved stage, including stages 1, 11, 12 and 30. Fresh Play uses the current hero and destination independently of the checkpoint. Verified that returning to Menu opens Play. The landscape Game view retains the stone frame, currency, selected tab and separated actions. The hero preview and Info were repositioned beside the centered actions because the original landscape layout collapsed the preview. All 22 focused tests and 97 broader integration tests passed, along with whitespace verification. Visual inspection used the Unity Editor's Game view renderer in EditMode.
- Changed files: `Assets/_Project/Game/Presentation/MenuPresenter.cs`, `Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode HomeScreenTests`, `dotnet run --file Tools/UnityChecks.cs -- EditMode HomeScreenTests MenuLayoutTests ResumeFlowTests PausePresenterTests RunEndPresenterTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/MenuPresenter.cs Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs`, `git diff --check -- Assets/_Project/Game/Presentation/MenuPresenter.cs Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs`
- Tests: 22 passed, 0 failed, 0 skipped
- Commit message: fix(menu): show the saved Continue stage and fit landscape actions
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode HomeScreenTests (exit 0, 45.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/MenuPresenter.cs Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs (exit 0, 1.6 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkd.
- Context pack: ~9643 tokens (trimmed: progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.
- Commit `7fe9bb802f8e` on `phase/01-scaffold`: fix(menu): show the saved Continue stage and fit landscape actions.
- Changed outside `touches`: .vscode/settings.json.
