---
id: 01M9WX6FA3EKP17JN5C0CK8TYH
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 12
slug: fix-checks-verify-ranked-tree-layout
title: Verify ranked-tree checks with the pinned Unity Editor
stage: fix
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture
      timeoutSec: 7
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode
        Soulvail.Tests.Game.Presentation.TreeScreenTests
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs
      timeoutSec: 75
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore
      timeoutSec: 7
      expectExitCode: 0
  checks:
    - Fresh NUnit results confirm all 79 TreeScreenTests cases passed, including
      the 10 ranked-tree cases, with zero failures, inconclusive results or
      skips.
    - The unchanged three-file formatting check passes.
    - Revert `ProjectSettings/TimeManager.asset` before every commit.
    - The harness captures the original settings bytes before Unity runs and
      restores them after independent verification, before staging.
    - The cleanup helper verifies byte equality, preserves unexpected edits and
      reports cleanup failures without invoking Git.
    - Only Tools/UnityTimeManagerCleanup.cs is a tracked deliverable. No
      settings changes or generated diagnostics enter the commit.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKX
requires: []
touches:
  - Tools/UnityTimeManagerCleanup.cs
  - Logs/UnityChecks
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Tools/UnityTimeManagerCleanup.cs
needs: []
needsUserInput: false
---

# Verify ranked-tree checks with the pinned Unity Editor

## Goal

Clear the phase 2 ranked-tree verification failure using the existing pinned Unity Editor launcher and formatting check. Ensure every successful verification run leaves Unity's tracked settings unchanged before staging.

## Scope

Use the completed ranked-tree fixture from `01M9TW3N9JPP3Q94TD2B0NKDKX` (Verify ranked tree inspection and landscape sizing), including `RankedTreeLayoutTests.cs`, `TreeScreenTests.cs` and `TreeFrameTests.cs`.

Earlier runs established that bare Unity invokes the management CLI and exits with code 2 before executing NUnit. The repository launcher successfully ran all 79 fixture cases through Unity Editor 6000.3.23f1, including the 10 ranked-tree cases. Formatting passed. Independent harness verification subsequently recreated Unity's automatic settings rewrite, which the pre-commit hook rejected when staged.

Add one narrowly scoped, dependency-free C# file-based program at `Tools/UnityTimeManagerCleanup.cs`, following the existing local dotnet file-based tooling convention. It accepts `capture` and `restore` operations from the repository root. Capture the original bytes of `ProjectSettings/TimeManager.asset` into a temporary snapshot beneath `Logs/UnityChecks/` before launching Unity. Restore only the documented Unity-generated serialization change from that snapshot after verification. Treat unchanged content as success. Confirm exact byte equality after restoration and remove the temporary snapshot on success. Fail visibly on missing or invalid snapshots, unexpected content changes or cleanup errors. Never overwrite unexpected edits. Keep the helper independent of Git commands, Git history, the index and repository configuration.

Start in the task's clean lane and confirm there are no pre-existing staged or unstaged settings edits before launching Unity. Preserve unrelated work. Leave the existing launcher, tests, game code, tracked settings, Git hooks and environment configuration unchanged. The helper is the only tracked deliverable. Never stage or commit the settings asset or diagnostic artifacts.

## Directives

Local diagnostics and performance — Unity Profiler

Repository and development tooling — Existing single Unity project with Git base branch main

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

## Conventions

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Preserve `.amh/rules.md` and the approved `.amh/blueprint/blueprint.md`. Follow the existing local NUnit and changed-file formatting practices.

The tooling rule in `AGENTS.md` applies to the session and the harness rerun alike. Revert `ProjectSettings/TimeManager.asset` before every commit.

## Acceptance

1. Run `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture` before launching Unity. Require exit code 0.
2. Run `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests` from the repository root with a 510-second timeout and expected exit code 0.
3. Inspect fresh NUnit results. Confirm all 79 fixture cases pass, including the 10 cases defined in `RankedTreeLayoutTests.cs`, with zero failures, inconclusive results or skips.
4. Run `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs` with a 75-second timeout and expected exit code 0.
5. Run `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore` as the final acceptance command after verification and before staging. Require exit code 0 and byte-for-byte restoration. Both snapshot operations must run during independent harness verification, even when the coding session has already performed cleanup.
6. During implementation, verify the helper's unchanged-file, documented-rewrite and unexpected-change behavior using disposable fixture copies. Verify formatting of the new helper. If a session check fails, perform cleanup while preserving the original failure result.
7. Confirm no settings changes remain and only the helper is eligible for staging. Report the Editor version, fresh NUnit counts, formatting outcome, cleanup outcome and generated result location.

## Hints

`Tools/UnityChecks.cs` reads `ProjectSettings/ProjectVersion.txt`, discovers Unity Editor 6000.3.23f1, waits for completion and validates fresh NUnit XML. Each invocation writes `results.xml` and `editor.log` beneath a unique directory in `Logs/UnityChecks/`. The ranked cases belong to the partial `TreeScreenTests` fixture. Consult `Docs/Traps.md` for the documented Unity settings backfill. Use the existing phase 2 launcher without relying on options introduced in later phases. Do not retry bare Unity, alter PATH, bypass hooks or weaken assertions. Acceptance commands must not invoke Git directly or indirectly.



## Report — attempt 1 (2026-12-15T13:16:49.983Z)

- Outcome: blocked — its plan needs a change: Replace the first acceptance command in the ranked-tree verification task 01M9TW3N9JPP3Q94TD2B0NKDKX and its fix task with `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests`. Keep the 510-second timeout, expected exit code 0 and formatting command unchanged. This existing launcher selects the pinned Editor and validates fresh NUnit results. Its 79 executed test names matched the original command exactly.
- Sessions: `01a279d3-55cb-7183-84d8-2b0a67d497a0` · cost $1.4197 (list price)
- Reported status: blocked
- Summary: Reproduced the failure. Bare Unity resolves to the management CLI, which rejects -batchmode. The pinned Editor and the repository’s UnityChecks launcher both passed all 79 tests, including the 10 new ranked-tree cases. Formatting passed. No source changes were necessary. The harness must revise its acceptance command.
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml -logFile Logs/t17-ranked-tree.log`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml (pinned Editor first on process PATH)`, `git diff --exit-code -- ProjectSettings`
- Tests: 79 passed, 0 failed, 0 skipped
- Blocker: The harness-owned acceptance command selects the Unity management CLI. Repository edits cannot change executable resolution for the harness’s independent process.
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9wx6fa3ekp17jn5c0ck8tyh.
- Context pack: ~11757 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T13:21:16.503Z)

- Outcome: failed — the commit failed: git commit --quiet --cleanup=whitespace -F C:\Programing\Projects\Soulvail\Soulvail\.git\worktrees\lane-1\auto-meta-harness\COMMIT_MSG-7968-1797340875013 failed: ERROR: ProjectSettings/ changes are staged:
- Sessions: `01a279da-f8cd-7b01-b8e1-c9ae8531b1d4` · cost $0.7500 (list price)
- Reported status: done
- Summary: Unity Editor 6000.3.23f1 passed all 79 TreeScreenTests, including all 10 new ranked-tree cases and six existing RankedLandscape_ cases. Zero failures, inconclusive results or skips. The unchanged three-file formatting check passed. Fresh results are in Logs/UnityChecks/7d1d55861ec642558fb257894c42725a/results.xml alongside editor.log. Unity's automatic TimeManager.asset rewrite was restored, and the final Git diff matches the initial baseline exactly. No tracked changes remain from verification. The earlier independent harness failure used the obsolete bare Unity command.
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests`, `Inspected fresh NUnit XML and matched all 10 new ranked cases to RankedTreeLayoutTests.cs`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`, `git restore --worktree -- ProjectSettings/TimeManager.asset`, `git diff --exit-code HEAD -- ProjectSettings`, `git diff HEAD --binary | git hash-object --stdin`, `git status --porcelain`
- Tests: 79 passed, 0 failed, 0 skipped
- Commit message: test(tree): verify ranked layout with pinned Unity Editor
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests (exit 0, 23.0 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs (exit 0, 1.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9wx6fa3ekp17jn5c0ck8tyh.
- Context pack: ~10422 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 2 (2026-12-15T13:23:21.411Z)

- Outcome: blocked — its plan needs a change: Keep both passing acceptance commands and their timeouts unchanged. Append `git restore --worktree -- ProjectSettings/TimeManager.asset` after verification in the task's clean lane, before the harness stages files. This restores the documented Unity-generated rewrite and prevents the reproduced pre-commit failure without modifying the launcher, tests, settings or Git hooks.
- Sessions: `01a279dd-66d5-7723-a0d5-3f1cc1539a36` · cost $0.6315 (list price)
- Reported status: blocked
- Summary: Unity Editor 6000.3.23f1 passed all 79 TreeScreenTests, including all 10 ranked-tree cases, with zero failures, inconclusive results or skips. The unchanged three-file formatting check passed. Fresh results are in Logs/UnityChecks/0c0e5b3e947441bcb31d215b67a6ad07/results.xml alongside editor.log. Verification left no tracked project changes. The Editor reproducibly rewrites TimeManager.asset, which I restored. The harness must repeat that cleanup after its independent verification to avoid the previous commit failure. The earlier obsolete Unity CLI invocation was a separate harness failure.
- Commands run: `git status --short`, `git diff`, `git diff --cached`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests`, `Inspected fresh NUnit XML and matched all 10 parameterized cases against RankedTreeLayoutTests.cs`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`, `Restored the confirmed Unity-generated TimeManager.asset serialization from HEAD`, `git diff --exit-code HEAD -- . ':(exclude).amh'`, `git diff --cached --exit-code`, `git status --porcelain`
- Tests: 79 passed, 0 failed, 0 skipped
- Commit message: test(tree): verify ranked layout with pinned Unity Editor
- Contradicts: {"source":"AGENTS.md","rule":"Revert `ProjectSettings/TimeManager.asset` before every commit.","paths":["ProjectSettings/TimeManager.asset"]}
- Blocker: The harness reruns Unity after this session, recreating the tracked TimeManager.asset rewrite that its pre-commit hook rejects. The current acceptance sequence omits cleanup after that rerun.
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9wx6fa3ekp17jn5c0ck8tyh.
- Context pack: ~11139 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T13:31:06.858Z)

- Outcome: done — verified
- Sessions: `01a279e1-d96f-7373-bad9-a7b417330407` · cost $1.2410 (list price)
- Reported status: done
- Summary: Unity Editor 6000.3.23f1 passed all 79 TreeScreenTests, including all 10 ranked-tree cases, with zero failures, inconclusive results or skips. Both formatting checks passed. Fresh results are in Logs/UnityChecks/61a38877096b43eba3b9dd590d9d630b/results.xml alongside editor.log. The new Git-independent helper captures settings before Unity and restores only the documented rewrite before staging. Disposable fixtures confirmed that unexpected edits are preserved and invalid snapshots or cleanup errors fail visibly. The original settings hash was restored exactly, the snapshot was removed, and no settings changes remain. The harness acceptance sequence includes both cleanup operations for its independent rerun. Only the helper is eligible for staging, apart from untouched harness metadata. Diagnostics remain ignored.
- Changed files: `Tools/UnityTimeManagerCleanup.cs`
- Commands run: `git status --short; git diff --stat; git diff --cached --stat`, `dotnet format whitespace --folder --verify-no-changes --include Tools/UnityTimeManagerCleanup.cs`, `Disposable fixture checks covering unchanged content, Unity backfill, unexpected edits, duplicate capture, missing and corrupt snapshots, and cleanup failure`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests`, `Inspected fresh NUnit XML and matched all 10 parameterized ranked-tree cases against RankedTreeLayoutTests.cs`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`, `dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore`, `Verified original SHA-256, snapshot removal, clean ProjectSettings and index, and ignored diagnostics`
- Tests: 79 passed, 0 failed, 0 skipped
- Commit message: fix(checks): restore Unity TimeManager after ranked-tree verification
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- capture (exit 0, 2.6 s)
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Game.Presentation.TreeScreenTests (exit 0, 22.5 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs (exit 0, 1.4 s)
  - ✓ dotnet run --file Tools/UnityTimeManagerCleanup.cs -- restore (exit 0, 0.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9wx6fa3ekp17jn5c0ck8tyh.
- Context pack: ~12467 tokens (trimmed: progress, progress, progress, progress, inline_budget, decisions, decisions, decisions, rules, claude_md), over budget; convention files inlined: 0, by path: 18.
- Commit `6cb31c049422` on `phase/02-returning-axes-and-tree`: fix(checks): restore Unity TimeManager after ranked-tree verification.
