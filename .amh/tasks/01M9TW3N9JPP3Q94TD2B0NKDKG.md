---
id: 01M9TW3N9JPP3Q94TD2B0NKDKG
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 4
slug: beastmaster-campaign-selection
title: Complete Beastmaster's existing hero and place selection flow
stage: mobile
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode HeroesTabTests
        PlaceListTests
      timeoutSec: 490
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/HeroesTabPresenter.cs
        Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs
        Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Beastmaster's compact detail card shows Returning Axes, Wild Swap, the
      Jungle Apex condition and the existing 5,000-Shard alternative without raw
      localization keys.
    - The Heroes and Places tabs retain the approved landscape frame,
      recognizable selection states and readable campaign records in English and
      Pseudo.
    - An owned Beastmaster remains selected after choosing an available place.
      Ranger and Oathbound retain their existing selection flow, and Axe Master
      has no roster entry.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKD
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
requires: []
touches:
  - Assets/_Project/Data/Characters/Beastmaster.asset
  - Assets/_Project/Game/Presentation/HeroesTabPresenter.cs
  - Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs
  - Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Characters/Beastmaster.asset
  - Assets/_Project/Game/Presentation/HeroesTabPresenter.cs
  - Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs
  - Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs
needs: []
needsUserInput: false
preview: Beastmaster's Heroes card explains Returning Axes, Wild Swap and both
  unlock routes, and the selected hero carries through campaign selection.
covers:
  - FR-1
  - FR-20
  - FR-22
builds:
  - heroes
  - places
  - hero_roster
  - campaign_selection
---

# Complete Beastmaster's existing hero and place selection flow

## Goal
Complete Beastmaster's presentation and eligibility through the existing campaign selection flow for FR-1, FR-20 and FR-22. Keep Axe Master exclusively an in-run specialization.

## Scope
Use the landscape campaign frame, Play entry and selected-pick behavior integrated by t2 in `Assets/_Project/Game/Presentation/MenuPresenter.cs`. Consume the Beastmaster attack, movement and unlock vocabulary from t4's `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`, using the contracts in `AxeMasterLocalisationTests.cs`. Use t1's inherited project map and local test launcher.

### Heroes (`heroes`) on Soulvail campaign game (`android_game`)
Inspect and select Beastmaster, Ranger or Oathbound. Beastmaster's locked state explains the Jungle Apex victory and 5,000-Shard alternatives. Selecting an owned hero returns to Play.

A horizontal portrait strip sits above the rotatable hero. The compact lower card presents name, role, health, damage, speed, attack and movement skill, then the lock condition and Unlock or Select action. Axe Master has no roster tile.

### Places (`places`) on Soulvail campaign game (`android_game`)
Choose an available campaign while retaining the hero. Jungle opens Sunscar on completion, and both support Beastmaster's path choice.

Use the existing vertically scrolling illustrated cards for Jungle and Sunscar, followed by the muted future-place card. Show the selected border, best stage, completion or lock condition directly on each card. An available selection returns to Play.

### Hero selection and unlocks (`hero_roster`)
Players can inspect fighting styles, see unlock conditions and select an owned hero before entering combat.

### Campaign selection and records (`campaign_selection`)
Each place shows its availability, best progress and completion state. Clearing a campaign can open the next one.

Preserve `unlock_and_enter` from Play and Continue through Heroes and Places back to Play and Continue, then Campaign arena. Preserve ordinary Editor review through the same tabs and the selected eligible hero available to Test start (dev).

Populate the currently empty `_attackNameKey`, `_attackDescriptionKey`, `_spaceNameKey` and `_spaceDescriptionKey` fields in `Beastmaster.asset` with t4's Returning Axes and Wild Swap keys. Reuse the existing appropriate Wild Swap sprite for the empty movement icon where the character presentation consumes it. Preserve all IDs, GUIDs, stats, Hound references, unlock data and path slots.

In `HeroesTabPresenter`, make the actual detail model resolve Beastmaster's authored combat labels and display the localized Apex condition and existing numeric price when locked. Reuse `ClassUnlocks`, `ProfileStore`, the current roster, `CharacterLookBook` and the existing Picked and Unlocked events. Preserve the distinction between inspecting, unlocking and selecting a hero. Guard against duplicate purchases. A valid selection keeps the eligible mode and returns to Play. Selecting an open place keeps the hero. A locked hero or campaign cannot become the active pick through inspection or a stale saved selection.

Extend `HeroesTabTests` using the real Beastmaster definition and presentation keys. Cover locked inspection, the existing Jungle Apex deed route, 4,999 versus 5,000 Shards, one charge, owned and picked states, hero selection and Ranger/Oathbound compatibility. Extend `PlaceListTests` for the two real campaigns, completion gate, best-stage and completion display, selected border, locked and future cards, and retention of the selected Beastmaster through the existing selection callback. Use isolated profiles.

Keep the existing PlaceList implementation and menu routes where they already deliver the behavior. Do not enable the second path slot in this task, add a hero, introduce a separate unlock or modify balances, rewards or progression.

## Directives
Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64. Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format.

Use Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers, and Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset. Preserve Unity Universal Render Pipeline 17.3.0, Unity Audio + AudioSource + AudioClip and Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8. Verify with NUnit through Unity Test Framework 1.6.0 and Unity Test Runner EditMode tests.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Follow `.amh/blueprint/blueprint.md` for the landscape menu layout. Keep the established player cyan, stone panels, readable type and 48 dp touch targets. Core owns eligibility, the injected presenter displays its result, and all player-facing strings use authored `LocKey` values. Keep the scene-referenced presenter in a block namespace.

## Acceptance
Run the two focused EditMode fixtures and verify whitespace for the edited scripts. Confirm Beastmaster's detail card has meaningful attack and movement labels in both catalogs, both existing unlock routes remain valid, and selection survives changing campaigns. Verify Jungle and Sunscar record and lock presentation without altering production saves. Inspect the two tabs in the landscape Game view using the existing frame.

## Hints
Read `Assets/_Project/Game/Presentation/HeroesTabPresenter.cs` methods `BuildDetailModel`, `DeedLine` and `OnActionTapped`, `Assets/_Project/Game/Presentation/PlaceList.cs`, `Assets/_Project/Core/Progression/ClassUnlocks.cs`, `Assets/_Project/Data/Characters/Beastmaster.asset`, `Assets/_Project/Data/Modes/Jungle.asset` and `Assets/_Project/Data/Modes/Sunscar.asset`. Check `Assets/_Project/Art/UI/Icons/Icon_Swap.png` and its importer before referencing it. Keep `_unlockDeedBossId` equal to `boss.apex`, `_unlockShardPrice` equal to 5000 and the existing Packleader slot untouched.

## Report — attempt 1 (2026-12-15T00:44:01.149Z)

- Outcome: done — verified
- Sessions: `01a27719-4d85-70a2-b4ec-e36b66b714ee` · cost $5.9215 (list price)
- Reported status: done
- Summary: Completed Beastmaster’s Heroes and Places flow. The detail card resolves Returning Axes, Wild Swap, the Jungle Apex condition and the 5,000-Shard alternative in English and Pseudo. Both unlock routes work, duplicate purchases are guarded, and Beastmaster remains selected when changing campaigns. Ranger and Oathbound retain their selection flow. Axe Master has no roster entry, and its path slot remains untouched. Reviewed both tabs in Unity’s 1902×914 landscape Game view and verified layout at 16:9 and 20:9. All 28 focused tests and whitespace checks passed. Production saves were untouched.
- Changed files: `Assets/_Project/Data/Characters/Beastmaster.asset`, `Assets/_Project/Game/Presentation/HeroesTabPresenter.cs`, `Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs`, `Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode HeroesTabTests PlaceListTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/HeroesTabPresenter.cs Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -forgetProjectPath -projectPath . -screen-width 1280 -screen-height 720 -runTests -testPlatform EditMode -testFilter CampaignLandscapeReview -testResults Logs/CampaignLandscapeReview.xml -logFile Logs/CampaignLandscapeReview.log`, `git diff --check -- Assets`
- Tests: 28 passed, 0 failed, 0 skipped
- Commit message: fix(menu): complete Beastmaster unlock and campaign selection flow
- Follow-up: Sunscar retains its existing plain card background because its mode asset has no illustration assigned.
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode HeroesTabTests PlaceListTests (exit 0, 24.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/HeroesTabPresenter.cs Assets/_Project/Tests/Game/Presentation/HeroesTabTests.cs Assets/_Project/Tests/Game/Presentation/PlaceListTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkg.
- Context pack: ~10413 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `ee392786b667` on `phase/01-scaffold`: fix(menu): complete Beastmaster unlock and campaign selection flow.
- Changed outside `touches`: .vscode/settings.json.
