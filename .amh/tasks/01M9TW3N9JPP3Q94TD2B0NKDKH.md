---
id: 01M9TW3N9JPP3Q94TD2B0NKDKH
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 5
slug: verify-campaign-entry
title: Exercise both campaign entry routes in Unity
stage: test
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests
      timeoutSec: 220
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests
        BeastmasterEntryTests SaveShelterTests
      timeoutSec: 320
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/PlayMode/BootSmokeTests.cs
        Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs
        Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs
      timeoutSec: 45
      expectExitCode: 0
  checks:
    - Both ordinary and accelerated entry reach the real run with Beastmaster in
      Jungle and Sunscar. Stage 25 supplies level 30 and 29 unspent points in
      each campaign.
    - The current Heroes tab is exercised, locked selections remain unavailable,
      and a repeated start cannot load a second run.
    - The original local profile and checkpoint are restored byte-for-byte or
      remain absent, the shelter is cleaned up and no test-owned scene or
      time-scale state leaks between cases.
    - Fresh Unity test results identify the requested fixtures and the Console
      contains no new entry or teardown errors.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKE
  - 01M9TW3N9JPP3Q94TD2B0NKDKG
requires: []
touches:
  - Assets/_Project/Tests/PlayMode/BootSmokeTests.cs
  - Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs
  - Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs.meta
  - Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs
resources:
  - unity:player-saves
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/PlayMode/BootSmokeTests.cs
  - Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs
  - Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs.meta
  - Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs
needs: []
needsUserInput: false
---

# Exercise both campaign entry routes in Unity

## Goal
Verify the existing campaign and Editor entry routes together through the actual Unity scenes. Protect the owner's saves while exercising Beastmaster eligibility, ordinary starts and accelerated starts in Jungle and Sunscar. This is focused regression coverage for FR-18, FR-20, FR-21 and FR-22.

## Scope
Use t3's `Assets/_Project/Game/Presentation/TestStartPanel.cs` and `Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs` for the development selection and snapshot contract. Use t5's `Assets/_Project/Data/Characters/Beastmaster.asset`, `Assets/_Project/Game/Presentation/HeroesTabPresenter.cs`, `HeroesTabTests.cs` and `PlaceListTests.cs` for the real roster and place-selection flow. Follow the inherited t2 Menu frame and t1 baseline and local `Tools/UnityChecks.cs` launcher.

1. Update `BootSmokeTests` to follow the current Heroes tab and Play entry. Replace obsolete assumptions about opening the legacy HeroGrid and ClassSelectPresenter where the actual Menu now opens `HeroesTabPresenter`. Preserve coverage for Boot reaching Menu, the chosen eligible hero and mode, a single Run load under a second tap, and clean teardown. Retain unrelated smoke assertions.
2. Add `BeastmasterEntryTests` and its Unity `.meta` in the PlayMode assembly. Use the existing scene setup and teardown patterns and the real Boot, Menu and Run scenes. Exercise a profile without Beastmaster, an eligible profile with Beastmaster and the campaign completion state needed to open Sunscar. Demonstrate that inspecting a locked hero or place cannot silently select it. Use the real selection callbacks to choose an owned Beastmaster and a valid campaign.
3. For each of Jungle and Sunscar, exercise ordinary Play at the starting stage and the development panel at stage 25. Verify the mode, hero, starting stage and ordinary progression source in the resulting run. The accelerated run must contain level 30, 29 banked points, no purchased nodes and the existing original Hound. Confirm the tree becomes available through the normal pending-point route. Verify the development start uses the ordinary checkpoint mechanism and the selected campaign. Do not require the later Axe Master path to be enabled yet.
4. Extend `CampaignProgressionTests` to compare Beastmaster's `TestStart` results with ordinary campaign progression for both authored modes, including the starting stage and the stage-25 boundary. Use the existing campaign budgets and progression replay so a mismatch is observable. Preserve the existing Ranger cases.
5. Put `[PrebuildSetup(typeof(SaveShelter))]` and `[PostBuildCleanup(typeof(SaveShelter))]` on each PlayMode fixture that needs them, including the new fixture. Follow `SaveShelterTests.EveryFixture_SheltersTheSaves`. Only create temporary profiles after shelter setup. Ensure test cases are independent even when the runner shares a Play session. Await scene readiness and teardown with bounded condition-based waits. Restore time scale, scene state and any test-owned listeners, objects and transient files even on failure. Confirm pre-existing `profile.json` and `run.json` are restored byte-for-byte, or remain absent if they were absent originally. Avoid logging save contents.

Restrict edits to the four assigned test paths. Do not introduce gameplay hooks, bypass production eligibility, change save formats, modify real unlocks, rebuild content or implement later combat features. Report a newly exposed production defect with reproducible evidence for its owning task.

## Directives
Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64. Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel. Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format.

Exercise the existing Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem, VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub, and Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow. Keep the real scene adapters for Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool, Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas and Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset.

Use Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8 and NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review. Use existing local diagnostics from Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert where relevant to setup or teardown failures.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Use `.amh/blueprint/blueprint.md` for the two entry routes and `.amh/decisions.md` for current landscape behavior. Keep the existing Core, Game and PlayMode assembly boundaries. The shared player save directory requires the PlayMode shelter even when running a single fixture. Observe the actual scoped run instead of recreating its state in the test.

## Acceptance
The scoped EditMode command proves both campaigns' progression calculations for the selected Beastmaster. The PlayMode command proves the current Menu flow, ordinary and accelerated starts, input guarding, save protection and clean scene exit. Verify fresh XML per invocation and inspect the Console for new exceptions. Compare any failure with t1's recorded baseline. The format command covers the three edited or created scripts.

## Hints
Start with `Assets/_Project/Tests/PlayMode/BootSmokeTests.cs`, `Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs`, `Assets/_Project/Tests/PlayMode/SaveShelterTests.cs`, `Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs` and `Assets/_Project/Core/Save/TestStart.cs`. The development panel is IMGUI, so exercise its existing handler using the repository's fixture techniques when ordinary uGUI events are unavailable. Keep actual campaign scene loading in the test. The existing smoke test's second-tap and unload assertions are valuable regressions.

## Report — attempt 1 (2026-12-15T05:48:03.932Z)

- Outcome: done — verified
- Sessions: `01a27833-4b52-7f02-ace9-26a807533e40` · cost $1.3042 (list price)
- Reported status: done
- Summary: Verified ordinary Play and accelerated Test Start with Beastmaster in the real Jungle and Sunscar scenes. Ordinary Play began at stage 1. Both stage-25 starts reached level 30 with 29 unspent points, no purchased nodes, and the original Hound. The HUD level star opened the skill tree, and the ordinary checkpoint writer saved the selected campaign. The current Heroes and Places tabs rejected locked selections, a second Play tap loaded only one Run scene, and teardown disposed the Run scope and restored time scale. Fresh Unity XML recorded 8 EditMode and 18 PlayMode passes. Formatting passed. The Editor logs showed no new entry or teardown errors and retained the baseline Animator warning. The existing profile was restored byte-for-byte, the previously absent checkpoint remained absent, and the save shelter and temporary files were cleared.
- Changed files: `Assets/_Project/Tests/PlayMode/BootSmokeTests.cs`, `Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs`, `Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs.meta`, `Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs`, `git diff --check -- Assets/_Project/Tests`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: test(campaign): verify ordinary and accelerated Beastmaster entry
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests (exit 0, 20.1 s)
  - ✓ dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests (exit 0, 43.2 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkh.
- Context pack: ~10344 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `8b65bb7f1f6d` on `phase/01-scaffold`: test(campaign): verify ordinary and accelerated Beastmaster entry.
