---
id: 01M9WYFXBE6VGRNVBEJG4FKENX
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 15
slug: fix-checks-verify-active-combinations
title: Verify Axe Master combat checks with the pinned Unity Editor
stage: fix
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture
      timeoutSec: 7
      expectExitCode: 0
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -nographics -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml
        -logFile Logs/AxeMasterCombat-editor.log'
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs
        Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs
        Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs
      timeoutSec: 75
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore
      timeoutSec: 7
      expectExitCode: 0
  checks:
    - Fresh Logs/AxeMasterCombat.xml confirms all 38 cases across
      AxeMasterCombatTests, AxeMasterDefenceTests and SkillRunnerTests passed
      with zero failures, skips or inconclusive results.
    - The original three-file whitespace verification passes unchanged.
    - Independent harness verification captures the original settings before
      Unity and restores them after verification.
    - ProjectSettings/TimeManager.asset matches its original bytes and the
      temporary snapshot is removed after successful restoration.
    - No tracked repository changes or staged diagnostic artifacts result from
      verification.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMD
  - 01M9WX6FA3EKP17JN5C0CK8TYH
requires: []
touches:
  - Logs/AxeMasterCombat.xml
  - Logs/AxeMasterCombat-editor.log
  - Logs/UnityChecks/TimeManager.snapshot
  - ProjectSettings/TimeManager.asset
resources: []
parallelSafe: true
estimate: xs
filesHint: []
needs: []
needsUserInput: false
---

# Verify Axe Master combat checks with the pinned Unity Editor

## Goal

Clear the phase 3 combat verification failure for pull request 209 by running the existing AxeMasterCombat category with Unity Editor 6000.3.23f1. Preserve the original formatting gate and project settings during both session and independent harness verification.

## Scope

Use the combat fixtures delivered by `01M9TW3N9JPP3Q94TD2B0NKDMD` and the existing `Tools/UnityTimeManagerCleanup.cs` helper delivered by `01M9WX6FA3EKP17JN5C0CK8TYH`.

The previous session established that bare Unity invokes the management CLI and exits with code 2 before running NUnit. The pinned Editor passed all 38 category cases twice, and formatting passed. The correction belongs in this task's acceptance commands. No tracked repository changes are expected.

Run the four acceptance commands in order from the project root. Capture the original settings before launching Unity, run the pinned Editor, verify formatting and restore the original settings. Use the same sequence for independent harness verification. If verification stops after capture, run the existing restore operation before concluding the session and report any cleanup failure. Preserve unexpected edits and outstanding snapshots.

Keep game code, fixtures, tooling, tracked settings, environment configuration and Git hooks unchanged. Do not stage diagnostic files or project settings. Do not modify other tasks or rely on later-phase work.

## Directives

Local diagnostics and performance — Unity Profiler

Repository and development tooling — Existing single Unity project with Git base branch main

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

Respect `.amh/rules.md` and the approved `.amh/blueprint/blueprint.md`. This verification requires no changes to project rules or product behavior.

## Acceptance

1. Capture `ProjectSettings/TimeManager.asset` with `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`.
2. Run the exact pinned Editor command specified in acceptance, retaining the leading PowerShell call operator, the AxeMasterCombat category, the XML and Editor log paths, the 510-second timeout and expected exit code zero.
3. Confirm fresh NUnit XML contains all 38 passing cases across AxeMasterCombatTests, AxeMasterDefenceTests and SkillRunnerTests, with zero failures, skips or inconclusive results.
4. Run the unchanged three-file whitespace verification with its original 75-second timeout.
5. Run `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore` and confirm byte-for-byte restoration and snapshot removal. Leave no tracked changes from verification.

## Hints

The executable is `C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com`, matching `ProjectSettings/ProjectVersion.txt`. Preserve the explicit executable and leading `&` in the harness command. Process-local PATH changes cannot persist into separate harness runs. The existing cleanup helper creates `Logs/UnityChecks/TimeManager.snapshot` and refuses to overwrite an outstanding snapshot. Report the fresh test counts, formatting result and cleanup outcome.


## Report — attempt 1 (2026-12-15T13:35:45.008Z)

- Outcome: blocked — its plan needs a change: Replace the first acceptance command of this fix task with exactly: & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml -logFile Logs/AxeMasterCombat-editor.log. Preserve the leading PowerShell call operator &, the 510-second timeout, expected exit code 0 and unchanged formatting check. Use the existing `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture` before Unity and `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore` after verification to preserve project settings during independent harness runs. The corrected invocation passed all 38 category cases across the three fixtures.
- Sessions: `01a279e8-0c41-79d1-b74a-49baff8eb879` · cost $1.2356 (list price)
- Reported status: failed
- Summary: Reproduced the failure. Bare Unity launches the management CLI, which rejects -batchmode. The pinned Unity Editor 6000.3.23f1 passed all 38 combat tests twice, with zero failures, skips or inconclusive results. Formatting passed and the original project settings were verified. No repository changes were necessary. The harness must revise its acceptance command.
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml -logFile Logs/AxeMasterCombat-editor.log`, `$env:PATH = "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor;$env:PATH"; Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore`, `git status --short`
- Tests: 38 passed, 0 failed, 0 skipped
- Blocker: The harness-owned acceptance command selects the Unity management CLI. Process-local executable selection succeeds but cannot persist into independent harness verification.
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9wyfxbe6vgrnvbejg4fkenx.
- Context pack: ~11628 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T13:39:46.191Z)

- Outcome: done — verified
- Sessions: `01a279ec-458e-7701-aaad-8d2ca9d05fb4` · cost $0.7044 (list price)
- Reported status: done
- Summary: Unity Editor 6000.3.23f1 passed all 38 AxeMasterCombat tests in fresh Logs/AxeMasterCombat.xml, including 26 AxeMasterCombatTests, 10 AxeMasterDefenceTests and 2 SkillRunnerTests. Zero failures, skips or inconclusive results. The unchanged whitespace check passed. TimeManager.asset was restored byte-for-byte, its SHA-256 matched the original, and the snapshot was removed. The revised harness acceptance sequence includes capture and restore for independent verification. No tracked changes or staged artifacts resulted from verification. Existing harness metadata remained untouched.
- Commands run: `git status --short`, `git diff`, `git diff --cached`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml -logFile Logs/AxeMasterCombat-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore`, `Get-FileHash ProjectSettings/TimeManager.asset`, `git diff --cached --name-only`, `git diff --exit-code -- . ':(exclude).amh'`
- Tests: 38 passed, 0 failed, 0 skipped
- Commit message: test(combat): verify Axe Master checks with pinned Unity Editor
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture (exit 0, 0.4 s)
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml -logFile Logs/AxeMasterCombat-editor.log (exit 0, 18.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs (exit 0, 1.6 s)
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore (exit 0, 0.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9wyfxbe6vgrnvbejg4fkenx.
- Context pack: ~10754 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- No files changed: nothing to commit.
