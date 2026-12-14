---
id: 01M9TW3N9JPP3Q94TD2B0NKDMV
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 3
slug: playmode-checkpoint-journey
title: Exercise the complete checkpoint journey in PlayMode
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode
        -testFilter AxeMasterCheckpointTests -testResults
        Logs/AxeMasterCheckpointTests.xml -logFile
        Logs/AxeMasterCheckpointTests.log
      timeoutSec: 570
      expectExitCode: 0
  checks:
    - The results show separate successful Jungle and Sunscar stage-25 to
      stage-26 journeys through the real scene and save flow.
    - The restored tree, cyan appearance, Hound and casting choices match the
      saved build after repeated Continue, with no inherited temporary combat
      state.
    - Victory, defeat, Home and fresh replay produce the expected checkpoint
      availability and no duplicate reward.
    - SaveShelter restores the original profile and run files or their original
      absence, and no test changes remain in the owner's local progress.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKE
  - 01M9TW3N9JPP3Q94TD2B0NKDMH
  - 01M9TW3N9JPP3Q94TD2B0NKDMR
  - 01M9TW3N9JPP3Q94TD2B0NKDMS
requires: []
touches:
  - Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs.meta
  - Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs
  - Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs.meta
resources:
  - unity:playmode
  - unity:saves
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs.meta
  - Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs
  - Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs.meta
needs: []
needsUserInput: false
evidence: []
---

# Exercise the complete checkpoint journey in PlayMode

## Goal
Exercise the real Boot-to-Continue journey for Axe Master in both campaigns and verify the outcome transitions through Unity PlayMode. Cover FR-4, FR-5, FR-13, FR-15–FR-21 and FR-23 through the existing game interfaces.

## Scope
Add `AxeMasterCheckpointTests` and a narrowly scoped `Support/AxeMasterCampaignDriver` in the PlayMode assembly. Use t3's working development panel, t35's Pause and Skills controls, t41's ranked stage passage and t42's terminal settlement. Do not add a gameplay cheat, debug interface, scene, package or production test hook.

Decorate every new fixture with `[PrebuildSetup(typeof(SaveShelter))]` and `[PostBuildCleanup(typeof(SaveShelter))]`. Use the real sheltered profile and run store. Seed eligibility only in the isolated test profile before the journey. Keep test cases independent even when BootScope survives a scene load.

Implement a bounded journey for Jungle and Sunscar using shared driver steps.

1. Load Boot and wait for Menu. Select an eligible Beastmaster through the current Heroes flow, select the place, and use the existing Test start (dev) controls at stage 25. Check the chosen hero and mode, level 30 and 29 unspent points.
2. Open the paused tree, confirm Axe Master freely, purchase the nine base nodes and twenty ordered ranks through the existing tree actions, and verify zero banked points, six completed skill rows, the original Hound and the four distinct owned actives including Pounce.
3. Set different casting modes through Pause → Skills and the skill arc. Verify both displays agree, the simulation stays frozen during inspection and the selected Manual IDs are present before the clear.
4. Exercise the real stage-25 encounter, including an active effect near the boundary. Drive deterministic encounter inputs or narrowly controlled test facts to shorten combat where necessary. Let the production session determine deaths, stage clear, checkpoint creation and gate entry. Never fabricate the next checkpoint or call presenter completion handlers directly to stand in for the transition.
5. Cross the north gate and wait for stage 26. Check the retained live build, clean transient state, visible held axes and absence of old-room hits. Quit through Pause, verify Play offers Continue at stage 26, then activate it and inspect the new RunScope. Compare the hero, place, stage, tree, points, ranked effects, cyan look and manual modes with the saved build. Repeat Continue once to expose duplicated restores.
6. Cover terminal outcomes with short independent cases using the existing campaign/test-start flow. Verify death and a final-stage victory settle normally, Home returns to Play, the completed attempt is unavailable to Continue, and the next fresh start has no inherited choice or combat state. Use the shortest representative route for these cases.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, Soulvail TestStartPanel, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore and NUnit through Unity Test Framework 1.6.0. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7, 10.3, 12 and 15, and `Docs/GameDesign.md` §§5, 7 and 16. The approved verification requirement calls for this focused PlayMode journey. Preserve main-only development and the existing landscape interface. Match the repository's fixture-level save shelter contract.

## Acceptance
Run only AxeMasterCheckpointTests. Require successful discovered scenarios for both places, terminal results and replay. Bound all waits with unscaled time and diagnose failures with the scene, stage and action. Check for unexpected exceptions, broken scene references and stale scope callbacks. Verify the prior presence and bytes of the owner's save files are restored after PlayMode, including after a failed case. Keep total automated execution below the command timeout.

## Hints
Under `Assets/_Project/`, read t3's `Game/Presentation/TestStartPanel.cs`, t35's `Game/Presentation/SkillsPresenter.cs`, `Game/Presentation/PausePresenter.cs` and `Game/Controls/SkillRow.cs`, t41's `Core/Run/RunSession.cs`, `Game/Views/PathLookView.cs` and `Tests/Game/Composition/AxeMasterResumeTests.cs`, and t42's `Game/Adapters/SaveWriter.cs`. Follow `Tests/PlayMode/BootSmokeTests.cs`, `Tests/PlayMode/Support/SaveShelter.cs` and `Tests/PlayMode/SaveShelterTests.cs`. The panel uses IMGUI. Exercise its production selection and Begin path without assuming it is a uGUI button. Prefer the actual wired controls and guard checks over searching for the first Button. Resolve the pinned Editor through the onboarding map. Use the equivalent PlayMode TestRunnerApi filter when the matching copy is already open. Keep all PlayMode activity exclusive to the shared save directory for its duration.
