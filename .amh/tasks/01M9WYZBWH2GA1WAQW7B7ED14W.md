---
id: 01M9WYZBWH2GA1WAQW7B7ED14W
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 8
slug: fix-checks-verify-axe-visual-lifecycle
title: Verify Axe Master visuals with the pinned Unity Editor
stage: fix
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture
      timeoutSec: 6
      expectExitCode: 0
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults
        Library/t40-editmode.xml -logFile Library/t40-editmode.log'
      timeoutSec: 249
      expectExitCode: 0
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform PlayMode
        -assemblyNames Soulvail.Tests.PlayMode -testCategory
        AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile
        Library/t40-playmode.log'
      timeoutSec: 278
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs
        Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs
        Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs
      timeoutSec: 58
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore
      timeoutSec: 6
      expectExitCode: 0
  checks:
    - Fresh Library/t40-editmode.xml confirms all seven AxeMasterLookTests cases
      passed with zero failures, skips or inconclusive results.
    - Fresh Library/t40-playmode.xml confirms all four AxeMasterVisualLifecycle
      cases passed with zero failures, skips or inconclusive results.
    - Both Editor checks retain graphics support and the original test selection.
    - The unchanged three-file whitespace verification passes.
    - ProjectSettings/TimeManager.asset matches its original bytes and the
      temporary snapshot is removed after successful restoration.
    - The original presence and hashes of profile.json and run.json are
      preserved.
    - Verification leaves no tracked repository changes or staged diagnostic
      artifacts.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMP
  - 01M9WX6FA3EKP17JN5C0CK8TYH
requires: []
touches:
  - Library/t40-editmode.xml
  - Library/t40-editmode.log
  - Library/t40-playmode.xml
  - Library/t40-playmode.log
  - Logs/UnityChecks/TimeManager.snapshot
  - ProjectSettings/TimeManager.asset
resources:
  - unity:playmode
parallelSafe: true
estimate: xs
filesHint: []
needs: []
needsUserInput: false
evidence: []
---

# Verify Axe Master visuals with the pinned Unity Editor

## Goal

Clear the phase 4 visual lifecycle verification failure for pull request 210 by running the existing EditMode and PlayMode checks with Unity Editor 6000.3.23f1. Preserve the original test coverage, graphics support, formatting check, project settings and shared saves during session and independent harness verification.

## Scope

Use the visual and pooling fixtures delivered by `01M9TW3N9JPP3Q94TD2B0NKDMP` and the existing `Tools/UnityTimeManagerCleanup.cs` helper delivered by `01M9WX6FA3EKP17JN5C0CK8TYH`.

The previous session established that bare Unity invokes the management CLI and exits with code 2 before running NUnit. The pinned Editor passed all seven EditMode and four PlayMode cases. Formatting passed and the original settings and saves were preserved. The correction belongs in this task's harness acceptance commands. No tracked repository changes are expected.

Run the five acceptance commands in order from the project root. Capture the original settings once before launching either Editor check. Run both graphics-enabled Editor checks using the absolute Unity.com path and PowerShell call operator, verify formatting, then restore the original settings. Use this same sequence for independent harness verification.

Hold `unity:playmode` throughout verification to protect shared saves. Retain the fixtures' existing SaveShelter setup and cleanup. Compare the original and final presence and hashes of profile.json and run.json.

If verification stops after a successful capture, run the existing restore operation before concluding the session. Report cleanup failures and preserve any unexpected settings changes and outstanding snapshot for diagnosis. Do not overwrite an existing snapshot.

Do not change gameplay, visual assets, test fixtures, tooling, global executable resolution or unrelated project files. Report any independent failure with its evidence without expanding this task's scope.

## Directives

Local diagnostics and performance — Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert

Repository and development tooling — Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

## Conventions

- `AGENTS.md`
- `CLAUDE.md`
- `Docs/Characters.md`
- `Docs/CoreCombat.md`
- `Docs/Invariants.md`
- `Docs/Architecture.md`
- `Docs/GameDesign.md`

Respect `.amh/rules.md` and the approved `.amh/blueprint/blueprint.md`. This verification introduces no new project rules or product behavior.

## Acceptance

All five commands exit successfully. Fresh NUnit XML confirms seven passing EditMode cases and four passing PlayMode cases with zero failures, skips or inconclusive results. Preserve every original Editor argument, the 255-second EditMode and 285-second PlayMode limits and the unchanged three-file whitespace check.

Confirm that `ProjectSettings/TimeManager.asset` matches its original bytes, successful restoration removes the temporary snapshot, and both shared save files retain their original contents or original absence. Leave no tracked verification changes.

## Hints

Use the pinned `Unity.com` executable directly in both acceptance entries. A session-local alias or PATH change will not survive independent harness verification. Keep graphics enabled and retain the existing assembly names, test filter, category, XML paths and log paths. Inspect the fresh XML and Editor logs before reporting results. The previous successful run provides the expected case counts.


## Report — attempt 1 (2026-12-15T13:44:33.020Z)

- Outcome: blocked — its plan needs a change: Replace the leading Unity in both acceptance commands with & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" including the PowerShell call operator. Preserve every existing argument, graphics support, the 255-second EditMode and 285-second PlayMode limits, expected exit codes and unchanged formatting check. Run dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture before both Editor checks and dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore after verification. Both corrected Editor commands passed locally with fresh XML covering all 11 cases. Use the existing PlayMode resource to protect shared saves.
- Sessions: `01a279ef-c7f8-7b72-990f-155cfd67fb1d` · cost $0.9131 (list price)
- Reported status: failed
- Summary: Reproduced both failures. Bare Unity resolves to the management CLI, which rejects -batchmode. The pinned Unity Editor 6000.3.23f1 passed all 7 EditMode and 4 PlayMode tests with zero failures, skips or inconclusive results. Formatting passed. Both save files retained their original hashes, and TimeManager.asset was restored byte-for-byte. No repository changes were necessary. The harness must revise its acceptance commands.
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore`, `git diff --exit-code HEAD -- . ':(exclude).amh'`
- Tests: 11 passed, 0 failed, 0 skipped
- Blocker: The harness-owned acceptance commands select the Unity management CLI. Correcting executable selection within this session cannot persist into independent harness verification.
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9wyzbwh2ga1waqw7b7ed14w.
- Context pack: ~11730 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T13:51:03.472Z)

- Outcome: done — verified
- Sessions: `01a279f4-9b12-77f1-b6bf-5bc2fd29f52c` · cost $0.7022 (list price)
- Reported status: done
- Summary: All five acceptance commands passed with Unity Editor 6000.3.23f1. Fresh NUnit XML confirms 7 EditMode and 4 PlayMode cases passed, with zero failures, skips or inconclusive results. Both runs retained the original test selection and Direct3D 12 graphics support. The three-file whitespace check passed. TimeManager.asset was restored byte-for-byte, the snapshot was removed, and both saves retained their original SHA-256 hashes. No tracked verification changes or staged artifacts remain. The initial sandbox permission error was resolved by running the existing helper with normal local permissions.
- Commands run: `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore`, `git diff --cached --exit-code`, `git diff --exit-code HEAD -- . ':(exclude).amh'`
- Tests: 11 passed, 0 failed, 0 skipped
- Commit message: test(unity): verify Axe Master visuals with pinned Editor
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture (exit 0, 0.4 s)
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log (exit 0, 20.1 s)
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log (exit 0, 58.3 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs (exit 0, 1.6 s)
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore (exit 0, 1.1 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9wyzbwh2ga1waqw7b7ed14w.
- Context pack: ~11039 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- No files changed: nothing to commit.
