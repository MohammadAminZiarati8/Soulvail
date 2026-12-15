---
id: 01M9TW3N9JPP3Q94TD2B0NKDMV
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 3
slug: playmode-checkpoint-journey
title: Exercise the complete checkpoint journey in PlayMode
stage: test
acceptance:
  commands:
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter
        AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml
        -logFile Logs/AxeMasterCheckpointTests.log'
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
Retain the completed `AxeMasterCheckpointTests` fixture, its `Support/AxeMasterCampaignDriver` and both `.meta` files from the previous attempt. All four scenarios previously passed twice with the pinned Editor. The required correction is the acceptance invocation. Preserve the existing implementation and assertions, with changes confined to the four listed files if necessary to retain the completed coverage.

Use `01M9TW3N9JPP3Q94TD2B0NKDKE`'s working development panel, `01M9TW3N9JPP3Q94TD2B0NKDMH`'s Pause and Skills controls, `01M9TW3N9JPP3Q94TD2B0NKDMR`'s ranked stage passage and `01M9TW3N9JPP3Q94TD2B0NKDMS`'s terminal settlement. Do not add a gameplay cheat, debug interface, scene, package or production test hook.

Keep `[PrebuildSetup(typeof(SaveShelter))]` and `[PostBuildCleanup(typeof(SaveShelter))]` on every fixture. Use the real sheltered profile and run store. Seed eligibility only in the isolated test profile before the journey. Keep test cases independent even when BootScope survives a scene load.

Preserve the bounded journeys for Jungle and Sunscar using shared driver steps.

1. Load Boot and wait for Menu. Select an eligible Beastmaster through the current Heroes flow, select the place, and use the existing Test start (dev) controls at stage 25. Check the chosen hero and mode, level 30 and 29 unspent points.
2. Open the paused tree, confirm Axe Master freely, purchase the nine base nodes and twenty ordered ranks through the existing tree actions, and verify zero banked points, six completed skill rows, the original Hound and the four distinct owned actives including Pounce.
3. Set different casting modes through Pause → Skills and the skill arc. Verify both displays agree, the simulation stays frozen during inspection and the selected Manual IDs are present before the clear.
4. Exercise the real stage-25 encounter, including an active effect near the boundary. Drive deterministic encounter inputs or narrowly controlled test facts to shorten combat where necessary. Let the production session determine deaths, stage clear, checkpoint creation and gate entry. Never fabricate the next checkpoint or call presenter completion handlers directly to stand in for the transition.
5. Cross the north gate and wait for stage 26. Check the retained live build, clean transient state, visible held axes and absence of old-room hits. Quit through Pause, verify Play offers Continue at stage 26, then activate it and inspect the new RunScope. Compare the hero, place, stage, tree, points, ranked effects, cyan look and manual modes with the saved build. Repeat Continue once to expose duplicated restores.
6. Cover terminal outcomes with short independent cases using the existing campaign/test-start flow. Verify death and a final-stage victory settle normally, award shards exactly once, return through Home to Play, remove Continue for the completed attempt and allow a fresh start without inherited choice or combat state.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, Soulvail TestStartPanel, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Retain the Existing single Unity project with Git base branch main.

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
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7, 10.3, 12 and 15, and `Docs/GameDesign.md` §§5, 7 and 16. Apply `.amh/rules.md`, particularly R4–R9 for transient cleanup and checkpoint settlement. Preserve the approved blueprint's landscape interface, main-only development and the repository's fixture-level save shelter contract.

## Acceptance
Run only `AxeMasterCheckpointTests` using the exact pinned Editor command in `acceptance.commands`, including the leading PowerShell call operator `&`. Keep the 570-second timeout and expected exit code 0.

Inspect `Logs/AxeMasterCheckpointTests.xml` and `Logs/AxeMasterCheckpointTests.log`. Require four discovered and successful scenarios covering Jungle, Sunscar, victory and defeat, with no failed or skipped cases. Preserve all four acceptance checks. Bound all waits with unscaled time and diagnose failures with the scene, stage and action. Check for unexpected exceptions, broken scene references and stale scope callbacks. Verify the prior presence and bytes of the owner's save files are restored after PlayMode, including after a failed case. Keep total automated execution below the command timeout.

## Hints
The previous verification failed before loading the project because bare `Unity` resolved to `C:\Users\mazia\AppData\Local\Unity\bin\unity.exe`. Invoke the pinned `Unity.com` directly without changing PATH or installing another Editor. The project version is recorded in `ProjectSettings/ProjectVersion.txt`.

Under `Assets/_Project/`, consult `Game/Presentation/TestStartPanel.cs`, `Game/Presentation/SkillsPresenter.cs`, `Game/Presentation/PausePresenter.cs`, `Game/Controls/SkillRow.cs`, `Core/Run/RunSession.cs`, `Game/Views/PathLookView.cs`, `Tests/Game/Composition/AxeMasterResumeTests.cs` and `Game/Adapters/SaveWriter.cs`. Follow `Tests/PlayMode/BootSmokeTests.cs`, `Tests/PlayMode/Support/SaveShelter.cs` and `Tests/PlayMode/SaveShelterTests.cs`. The panel uses IMGUI. Preserve its production selection and Begin path. Keep PlayMode activity exclusive to the shared save directory for its duration.


## Report — attempt 1 (2026-12-15T08:16:03.184Z)

- Outcome: blocked — its plan needs a change: Replace the acceptance command with exactly: & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log. Preserve the leading PowerShell call operator & and the 570-second timeout. Retain the completed fixture and all acceptance checks. The pinned invocation passed all four cases, and a second run using the pinned Editor first on the process PATH confirmed the same result.
- Sessions: `01a278b6-7d93-7060-bb4d-e3e3561fb9c5`, `01a278c2-933e-70a0-9bc5-83fd05a4889c` · cost $8.0310 (list price)
- Reported status: blocked
- Summary: All four PlayMode scenarios passed twice with Unity Editor 6000.3.23f1, including the exact acceptance command with the Editor first on the process PATH. Jungle and Sunscar both advanced from stage 25 to 26 and continued twice with the complete ranked tree, cyan axes, Hound and casting choices intact. Temporary combat state cleared correctly. Victory and defeat each awarded shards once, removed Continue and allowed clean replay after Home. SaveShelter restored both owner files byte-for-byte, including after failed cases. The harness requires an acceptance-command correction because bare Unity resolves to the standalone management CLI.
- Changed files: `Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs`, `Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs.meta`, `Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs`, `Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs.meta`
- Commands run: `Get-Command Unity -All`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log`, `$env:PATH = 'C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor;' + $env:PATH; Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs`, `git diff --exit-code HEAD -- ProjectSettings`
- Tests: 4 passed, 0 failed, 0 skipped
- Commit message: test(playmode): cover Axe Master checkpoint journeys
- Blocker: The read-only acceptance command resolves Unity to C:\Users\mazia\AppData\Local\Unity\bin\unity.exe, which rejects -batchmode before loading the project. Both pinned Editor runs exited 0 with four passing tests.
- Verification round 0: failed
  - ✗ Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log (exit 2, 1.2 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmv.
- Context pack: ~9894 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T08:25:01.864Z)

- Outcome: done — verified
- Sessions: `01a278c8-878f-7db0-9708-84e55cda1f2d` · cost $0.4573 (list price)
- Reported status: done
- Summary: Retained the checkpoint fixture and driver. The exact Unity 6000.3.23f1 command exited 0 after retrying with normal Windows access for licensing. All four scenarios passed in 58 seconds. Jungle and Sunscar both advanced from stage 25 to 26 through the campaign gate, and two Continues per campaign restored all 29 purchases, ranked effects, cyan axes, the Hound and casting choices with no temporary combat state. Victory and defeat each awarded shards once, removed Continue and allowed a fresh run after Home. SaveShelter restored both owner saves byte-for-byte and removed its temporary folder. The previous attempt also verified restoration after a failed case. The Editor log contained existing animator warnings and showed no unexpected gameplay exceptions, broken scene references or stale scope callbacks.
- Changed files: `Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs`, `Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs.meta`, `Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs`, `Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs.meta`
- Commands run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/AxeMasterCheckpointTests.cs Assets/_Project/Tests/PlayMode/Support/AxeMasterCampaignDriver.cs`, `git diff --exit-code HEAD -- ProjectSettings`, `git diff --check -- Assets/_Project/Tests/PlayMode`
- Tests: 4 passed, 0 failed, 0 skipped
- Commit message: test(playmode): cover Axe Master checkpoint journeys
- Verification round 0: passed
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterCheckpointTests.xml -logFile Logs/AxeMasterCheckpointTests.log (exit 0, 75.5 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdmv.
- Context pack: ~11298 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `00a35780f4e2` on `phase/05-checkpoint-and-gameplay-review`: test(playmode): cover Axe Master checkpoint journeys.
