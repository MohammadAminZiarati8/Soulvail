---
id: 01M9TW3N9JPP3Q94TD2B0NKDM2
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 3
slug: axe-storm-modifiers
title: Implement Axe Storm's independent timed multipliers
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests
        -testResults Temp/t21-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Effects/AxeStorm.cs
        Assets/_Project/Core/Events/AxeStormChanged.cs
        Assets/_Project/Game/Authoring/AxeStormDefinition.cs
        Assets/_Project/Tests/Core/Effects/AxeStormTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Confirm the test result is fresh and includes simultaneous independent
      modifiers expiring in both orders.
    - Inspect the flight-speed calculation for double application and verify
      that Storm has no direct dependency on pets or the other parallel skill
      handlers.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKK
  - 01M9TW3N9JPP3Q94TD2B0NKDKN
  - 01M9V66MBC3Y6X4S25ARRV69Q7
requires: []
touches:
  - Assets/_Project/Core/Effects/AxeStorm.cs
  - Assets/_Project/Core/Effects/AxeStorm.cs.meta
  - Assets/_Project/Core/Events/AxeStormChanged.cs
  - Assets/_Project/Core/Events/AxeStormChanged.cs.meta
  - Assets/_Project/Game/Authoring/AxeStormDefinition.cs
  - Assets/_Project/Game/Authoring/AxeStormDefinition.cs.meta
  - Assets/_Project/Tests/Core/Effects/AxeStormTests.cs
  - Assets/_Project/Tests/Core/Effects/AxeStormTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Effects/AxeStorm.cs
  - Assets/_Project/Core/Effects/AxeStorm.cs.meta
  - Assets/_Project/Core/Events/AxeStormChanged.cs
  - Assets/_Project/Core/Events/AxeStormChanged.cs.meta
  - Assets/_Project/Game/Authoring/AxeStormDefinition.cs
  - Assets/_Project/Game/Authoring/AxeStormDefinition.cs.meta
  - Assets/_Project/Tests/Core/Effects/AxeStormTests.cs
  - Assets/_Project/Tests/Core/Effects/AxeStormTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-11
  - FR-12
  - FR-19
---

# Implement Axe Storm's independent timed multipliers

## Goal
Implement FR-11's temporary speed and damage multipliers, preserve the paired-flight limits of FR-12 and provide reliable expiry and interruption behavior for FR-19.

## Scope
- Consume t7's learned parameter addresses in `Assets/_Project/Core/Effects/PlayerStat.cs` and t9's qualifying axe damage path in `Assets/_Project/Core/Combat/AxeHitResolver.cs`.
- Add the immutable `AxeStorm` effect and typed handler, `AxeStormDefinition` and `AxeStormChanged` event. Follow the existing `StormRun` approach for attaching the run's status board, holding a timed effect and providing a safe expiry operation. Use a distinct stable status ID for Axe Storm and a read-only active/expiry reading for the later HUD and view integration.
- At rank 1 double otherwise applicable throw rate and axe flight speed for 6 simulated seconds. Rank 2 increases duration to 8 seconds. Rank 3 adds 30% axe damage during those 8 seconds. Use the t7 addresses to derive learned values, keeping base parameters and upgrade deltas in one consistent contract for t28. The authored active cooldown will remain 30 seconds at all ranks.
- Apply a source-owned multiplicative factor to the live rate. `AxeSystem.PaceFactor` already derives flight speed from fire rate. Ensure this relation produces exactly 2× speed, including with another speed modifier present, without multiplying it a second time. Maintain the ordinary pair limit and fixed hover and spin durations.
- Expose the active axe damage factor to t9's resolver or its injection point for t22. Evaluate the Storm bonus at the time of each eligible axe hit, including an axe launched before Storm or still travelling after it expires. Avoid baking the same bonus into launch damage. Leave Hound damage, movement, other weapons and unrelated modifiers unchanged.
- Use the existing simulated clock and source identity. Refresh or remove the matching timer, modifier and status only once. Provide immediate expiry before a combat step that reaches the deadline, plus explicit idempotent interruption cleanup. Preserve another modifier when Storm ends first and preserve Storm when that other modifier ends first. Avoid per-tick allocation or unbounded modifier reservations.
- Add isolated tests and metadata. Do not depend on the parallel Rhythm implementation. Model its rate contribution using an independent source in the tests. Leave run registration to t22, authored ranks to t28 and HUD and visuals to t34 and t38.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, Unity ScriptableObject, VContainer 1.19.0 through existing run ownership and NUnit through Unity Test Framework 1.6.0. Use Unity Profiler and Soulvail AllocationAssert for local diagnostics where applicable. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and 4.1, `Docs/CoreCombat.md` §§4 and 6, `Docs/Invariants.md` §§18.1–18.4, `Docs/Architecture.md` §§7, 11.1 and 11.2, `Docs/GameDesign.md` §§6 and 11. Follow the main-only directive. Use the existing Flat → PercentAdd → PercentMult evaluation order and source-specific removal. Unity renders status changes while Core owns duration and gameplay effects.

## Acceptance
`AxeStormTests` must establish both durations, exact boundary expiry, identical speed factors at all ranks, the rank-3 damage boundary, preservation of independent rate and damage changes, correct status duration and removal, and cleanup during an interrupted activation. Verify that repeated activation/cleanup cannot accumulate modifiers or timers. Include an allocation-free steady-state check and assert that the existing two-axe and hover rules remain intact. Verify the scoped format command and fresh NUnit result.

## Hints
Read `Assets/_Project/Core/Effects/StormRun.cs`, `Core/Combat/TimedEffects.cs`, `Core/Combat/StatusBoard.cs` and `Core/Combat/AxeSystem.cs` beneath `Assets/_Project/`. `TimedEffects.Clear()` forgets held entries without invoking removal, so provide a real release path before run teardown. Reserve modifier capacity before combat. Use t1's mapped Unity Editor executable for the local batch command in this task's worktree and report actual XML test counts and failed names.

## Report — attempt 1 (2026-12-14T23:14:40.805Z)

- Outcome: done — verified
- Sessions: `01a276cf-7c2c-7140-ab51-9dd37c8d58ab` · cost $1.9859 (list price)
- Reported status: done
- Summary: Implemented Axe Storm’s 6/8-second timed effect, doubled throw rate and flight speed, rank-three hit-time damage multiplier, status events and interruption cleanup. Fresh NUnit XML confirmed all 18 tests passed, including independent modifiers expiring in both orders and allocation-free repeated activation. Formatting passed. Inspection confirmed flight speed uses PaceFactor exactly once and Storm has no direct dependency on pets or parallel skill handlers. Run registration and production damage wiring remain with t22 as planned.
- Changed files: `Assets/_Project/Core/Effects/AxeStorm.cs`, `Assets/_Project/Core/Effects/AxeStorm.cs.meta`, `Assets/_Project/Core/Events/AxeStormChanged.cs`, `Assets/_Project/Core/Events/AxeStormChanged.cs.meta`, `Assets/_Project/Game/Authoring/AxeStormDefinition.cs`, `Assets/_Project/Game/Authoring/AxeStormDefinition.cs.meta`, `Assets/_Project/Tests/Core/Effects/AxeStormTests.cs`, `Assets/_Project/Tests/Core/Effects/AxeStormTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile -`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile - (pinned Unity 6000.3.23f1 Editor first on process PATH)`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Effects.AxeStormTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Effects/AxeStorm.cs Assets/_Project/Core/Events/AxeStormChanged.cs Assets/_Project/Game/Authoring/AxeStormDefinition.cs Assets/_Project/Tests/Core/Effects/AxeStormTests.cs`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: feat(combat): implement Axe Storm timed multipliers
- Follow-up: t22 must wire DamageMultiplierAt(now) into qualifying axe contacts through the shared resolver. The current resolver has no multiplier hook, so the isolated tests supply the factor at its input boundary.
- Follow-up: Fresh NUnit XML is retained at Logs/UnityChecks/c37c390052af4da4a77818bb7c739153/results.xml with zero inconclusive tests and no failed names.
- Departure: {"source":"CLAUDE.md","rule":"One class per file.","where":"Assets/_Project/Core/Effects/AxeStorm.cs","why":"The assigned file list provides one Core effect file for both the immutable effect and its typed handler.","instead":"Co-located AxeStorm and AxeStormHandler following the existing StormRun and WhirlingAxes pattern.","must":false}
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed the same arguments and UnityChecks independently confirmed all 18 tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile - (failed before the change too, 11.8 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Effects/AxeStorm.cs Assets/_Project/Core/Events/AxeStormChanged.cs Assets/_Project/Game/Authoring/AxeStormDefinition.cs Assets/_Project/Tests/Core/Effects/AxeStormTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm2.
- Context pack: ~9479 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile -` failed on the work before this task's change too (`1294921e52ed`): not this task's failure.
- Commit `546cb20bee3b` on `phase/03-playable-axe-master`: feat(combat): implement Axe Storm timed multipliers.
- Rules recorded in `.amh/rules.md`: R7, R8.
