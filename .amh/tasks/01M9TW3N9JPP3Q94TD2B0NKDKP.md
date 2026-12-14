---
id: 01M9TW3N9JPP3Q94TD2B0NKDKP
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 4
slug: long-arc-flight
title: Implement Long Arc's range and turning-point hover
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/AxeSystem.cs
        Assets/_Project/Core/Events/AxeEvents.cs
        Assets/_Project/Tests/Core/Combat/LongArcTests.cs
        Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml
        -logFile Logs/t10-unity.log
      timeoutSec: 540
      expectExitCode: 0
  checks:
    - The filtered NUnit result contains LongArcTests and AxeCoverTests,
      including all rank states and interception cases.
    - Every hover pulse uses the actual turn point, with no change to ordinary
      outbound and return caps or Cleaving Return eligibility.
    - Existing throw, turn and catch consumers still compile. The new read-only
      phase can distinguish a stationary hover from a moving return.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKK
  - 01M9TW3N9JPP3Q94TD2B0NKDKM
  - 01M9TW3N9JPP3Q94TD2B0NKDKN
  - 01M9V66MBC3Y6X4S25ARRV69Q7
requires: []
touches:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Events/AxeEvents.cs
  - Assets/_Project/Tests/Core/Combat/LongArcTests.cs
  - Assets/_Project/Tests/Core/Combat/LongArcTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Events/AxeEvents.cs
  - Assets/_Project/Tests/Core/Combat/LongArcTests.cs
  - Assets/_Project/Tests/Core/Combat/LongArcTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs
needs: []
needsUserInput: false
covers:
  - FR-6
  - FR-12
  - FR-17
---

# Implement Long Arc's range and turning-point hover

## Goal
Make each ordinary returning axe travel its learned range, hover independently at its real turning point and deliver the additional hits specified by FR-6, FR-12 and FR-17.

## Scope
- Consume t7's `Assets/_Project/Core/Effects/PlayerStat.cs` mappings and reusable `Data/Skills/AxeMaster/LongArcRange.asset`, t8's `Core/Combat/AxeTargeting.cs`, `PlayerCombat.cs`, `Targeter.cs` and `TargetScorer.cs` live reach, and t9's `Core/Combat/AxeHitResolver.cs` and revised `AxeSystem.cs` damage contract. Use paths relative to `Assets/_Project/` below.
- Keep `WeaponRange` as the sole ordinary distance. Preserve full travel for nearby targets, the existing pair spread, 14 m/s authored base flight speed, live `PaceFactor`, stationary launch and return to the moving hand. No additional range multiplier or active-attack range change.
- Add a distinct hover phase to the bounded per-axe state in `Core/Combat/AxeSystem.cs`. Retain the meanings of `AxePass.Out` and `AxePass.Back`. Store each real turn point, remaining simulated hover interval and pulse progress independently. Capture the learned hover parameters consistently for that flight. With no hover, retain the original turn and catch behavior.
- Apply the following cumulative rank outcomes through t7's live stats. With no rank the reach is 8 m and there is no hover. Rank 1 gives 9 m and no hover. Rank 2 gives 9 m and one extra hit over 0.3 s. Rank 3 gives 10 m with the same hover. Rank 4 gives 10 m and two extra hits over 0.5 s. Preserve unrelated range modifiers.
- Trace only outbound motion. When cover intercepts a segment, replace the intended turn with the actual intercepted position and finish the outbound sweep only to that point. Hold that axe in place for the applicable gameplay duration. Resolve the listed number of deterministic evenly spaced pulses during the hold, with a final due pulse before return movement. Handle steps that cross multiple pulse deadlines without duplicate or lost hits. Pause and zero elapsed time advance nothing. Flight speed changes must not scale the hold duration.
- On each pulse, evaluate current eligible enemies within an inclusive 1.5 m radius in XZ about that axe's real turn, using current registry data and the shared resolver. A qualifying enemy can be struck once per pulse per axe regardless of its outbound history. Use one ordinary pass as the damage basis, preserving its learned damage and future heavy state. Do not use the return-only Cleaving Return modifier or limit the area to three bodies. Keep protected targets subject to normal defenses and refresh Mark through the resolver.
- Start return only after hover. Give the return a fresh three-distinct-enemy hit set, continue through cover and catch against Beastmaster's current position. Neither an intercepted axe nor its partner frees the next ordinary pair prematurely. Keep per-slot state aligned during compaction, catch and `Clear`, including silent interruption without stale pulses.
- Extend `Core/Events/AxeEvents.cs` and the read-only `Axe` view only as needed to distinguish hover from return. Keep `AxeTurned` at the actual turn, once per axe, and expose an unambiguous end-of-hover transition without breaking present event consumers. Include no view or material changes.
- Add `LongArcTests` and extend `AxeCoverTests` using the existing stat handlers and test fixtures. No path installation, ranking UI, active skills or Splitter logic in this task.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Keep flight in Soulvail.Core in pure C# 10 with System.Numerics, AxeSystem and PlayerCombat. Respect VContainer 1.19.0, RunSession and DomainEventHub. Retain Unity Physics 3D and Unity AI Navigation 2.0.14 adapters and supply pure state for the later Unity Universal Render Pipeline 17.3.0 views. Use NUnit through Unity Test Framework 1.6.0 and Soulvail AllocationAssert. Use the Existing single Unity project with Git base branch main and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–4, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3–4, 8 and 11, and `Docs/GameDesign.md` §§5 and 16. “Animation never gates a damage frame.” Use simulated snapshot time exclusively. The approved `.amh/decisions.md` settles the total +2 m at rank 3 and the cover interception center. The approved blueprint keeps the fixed hover trade-off during Storm. Work on main only.

## Acceptance
Add category `LongArcFlight` to both changed fixtures. Test all five learned states, just-inside, exact-boundary and just-outside radii, independent axes with asymmetric interception, more than three nearby enemies, repeated contacts across phases, moving returns, speed changes, missed frames, pause and cleanup. Verify that the warmed hover and sweep loop allocates nothing and a cleared partially completed hold cannot hit later. Run formatting and the focused EditMode checks.

## Hints
`AxeSystem.Remove` shifts its parallel arrays. Any additional per-slot data must move with the axe. `AxeSystem.Tick` currently treats every non-outbound pass as a return, so branch explicitly for hover. `Game/Views/AxeViews.cs` subscribes to throw, turn and catch. Preserve these payload contracts. Use the existing trace delegate and the `AxeCoverTests` wall helper. Check t1's mapped Editor invocation or the equivalent filtered TestRunnerApi execution in an open Editor and verify fresh results.

## Report — attempt 1 (2026-12-14T21:28:55.914Z)

- Outcome: done — verified
- Sessions: `01a2766a-5005-79d1-b2d7-867930a3a073` · cost $4.1853 (list price)
- Reported status: done
- Summary: Implemented Long Arc’s learned range and independent per-axe hover. Pulses use the actual turn point, including cover interception, while preserving ordinary hit caps and return-only Cleaving Return effects. Added AxePass.Hover and AxeHoverEnded without breaking existing event consumers. All 19 focused tests passed across LongArcTests and AxeCoverTests, covering all five rank states, interception, timing, cleanup and allocations. All 163 broader regression tests passed, including AxeViewsTests. Formatting passed.
- Changed files: `Assets/_Project/Core/Combat/AxeSystem.cs`, `Assets/_Project/Core/Events/AxeEvents.cs`, `Assets/_Project/Tests/Core/Combat/LongArcTests.cs`, `Assets/_Project/Tests/Core/Combat/LongArcTests.cs.meta`, `Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs`
- Commands run: `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Events/AxeEvents.cs Assets/_Project/Tests/Core/Combat/LongArcTests.cs Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log | Out-Host`, `dotnet run --file Tools/UnityChecks.cs -- EditMode LongArcTests AxeCoverTests AxeSystemTests AxePairTests AxeHitResolverTests CleavingReturnTests MarkTests AxeViewsTests TargeterTests TargetScorerTests`, `git diff --check -- Assets`
- Tests: 163 passed, 0 failed, 0 skipped
- Commit message: feat(combat): implement Long Arc turning-point hover and pulses
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor passed all 19 focused tests.
- Verification round 0: passed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Events/AxeEvents.cs Assets/_Project/Tests/Core/Combat/LongArcTests.cs Assets/_Project/Tests/Core/Combat/AxeCoverTests.cs (exit 0, 8.2 s)
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log (failed before the change too, 0.7 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkp.
- Context pack: ~9638 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log` failed on the work before this task's change too (`3890dbd0f5fb`): not this task's failure.
- Commit `579cdc8cf4a2` on `phase/02-returning-axes-and-tree`: feat(combat): implement Long Arc turning-point hover and pulses.
