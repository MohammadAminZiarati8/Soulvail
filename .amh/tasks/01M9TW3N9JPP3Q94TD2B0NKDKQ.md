---
id: 01M9TW3N9JPP3Q94TD2B0NKDKQ
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 4
slug: splitter-heavy-pairs
title: Implement Splitter's qualifying heavy pairs
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/AxeSystem.cs
        Assets/_Project/Core/Combat/Splitter.cs
        Assets/_Project/Core/Events/AxeEvents.cs
        Assets/_Project/Tests/Core/Combat/SplitterTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests
        -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log
      timeoutSec: 540
      expectExitCode: 0
  checks:
    - The fresh SplitterTests result covers all three cadences and both members
      of every heavy pair.
    - Only qualifying hits on surviving light targets request a 1 m knockback.
      No displacement is requested for bosses, elites or blocked contacts.
    - The run-local intent binding and heavy flight reading are available for
      the later composition and rendering tasks without introducing a second run
      owner.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKP
requires: []
touches:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/Splitter.cs
  - Assets/_Project/Core/Combat/Splitter.cs.meta
  - Assets/_Project/Core/Events/AxeEvents.cs
  - Assets/_Project/Tests/Core/Combat/SplitterTests.cs
  - Assets/_Project/Tests/Core/Combat/SplitterTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/Splitter.cs
  - Assets/_Project/Core/Combat/Splitter.cs.meta
  - Assets/_Project/Core/Events/AxeEvents.cs
  - Assets/_Project/Tests/Core/Combat/SplitterTests.cs
  - Assets/_Project/Tests/Core/Combat/SplitterTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-8
  - FR-12
  - FR-17
---

# Implement Splitter's qualifying heavy pairs

## Goal
Implement Splitter's successful-pair cadence, heavy damage and light-only displacement while preserving Long Arc and ordinary returning behavior under FR-8, FR-12 and FR-17.

## Scope
- Start from t10's `Assets/_Project/Core/Combat/AxeSystem.cs` and `Core/Events/AxeEvents.cs`, including its independent per-axe hover, sweep and catch state. Use its inherited t7 `PlayerStats` addresses and t9 `AxeHitResolver` contract. The following project paths are relative to `Assets/_Project/`.
- Add a small run-owned `Core/Combat/Splitter.cs` component. Read live `SplitterEvery` and `SplitterDamageBonus` stats. With no learned cadence, every pair remains ordinary and no pre-learning progress accumulates. Count exactly one successful two-axe ordinary launch, after establishing that both slots and axes are available. Return a single heavy decision and multiplier for the whole pair before emitting either launch event.
- Use every fifth pair at 2×, every fourth at 2× and every third at 2.5× for ranks 1–3 respectively. Reset progress after each qualifying pair. When upgrading, carry already earned successful progress toward the new cadence and allow at most one heavy decision on the next successful pair. Record this interpretation in the TaskReport since rank changes mid-cycle are unspecified.
- Failed requests, movement holds, an unavailable partner, single-axe helper calls, collisions, passes, hover pulses, returns and independent skill casts never advance the counter. Preserve the legacy single-axe fixture behavior for an explicitly one-carry configuration. Keep the normal Beastmaster pair available only after both axes have returned and the interval permits another throw.
- Capture the heavy flag and multiplier immutably for both launched axes. Retain them during movement, cover turns, hover, return and slot compaction even if a rank changes in flight. Apply heavy damage exactly once to ordinary outbound, extra hover and return hits, combining with the ordinary damage basis and return-only modifier through the shared resolution path. Preserve the ability to apply a later time-dependent Storm damage multiplier at hit time.
- For each eligible landed heavy hit on a surviving light enemy, issue one existing `EnemyKnockbackIntent` requesting 1 m along a finite normalized XZ direction away from Beastmaster. Use a deterministic fallback for coincident positions. Use `EnemySystem.IsLight` and respect the existing elite, boss and protection rules. Non-light enemies can take damage normally without displacement. Avoid sending knockback for a rejected or blocked hit.
- Use the existing `IIntentSink` through an explicit AxeSystem constructor overload or equivalent run-local binding that preserves existing construction. Expose the integration point for t22 to supply RunSession's actual sink before combat. Exercise that same path with `RecordingIntents` here. Do not create a second intent queue or move an enemy directly.
- Expose the heavy flag in the read-only flight state and compatible `AxeThrown` payload so later views can distinguish the pair. Keep the present IDs and throw, turn and catch counts. Clear transient progress on a fresh lifecycle and ordinary stage cleanup. Allow the later Whirling Axes recall to abandon flights without acting as another launch or erasing an ongoing cadence merely because a skill was cast.
- Add `Tests/Core/Combat/SplitterTests.cs` and its metadata. Leave rank assets, run registration, skill handlers, visual styling, enemy adapters and save schemas out of scope.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Build in Soulvail.Core in pure C# 10 with System.Numerics, AxeSystem and PlayerCombat. Keep VContainer 1.19.0 run ownership and DomainEventHub presentation events. Existing Unity Physics 3D and Unity AI Navigation 2.0.14 adapters handle collision and movement. Preserve the future Unity Universal Render Pipeline 17.3.0 AxeViews rendering boundary. Verify with NUnit through Unity Test Framework 1.6.0, Unity Test Runner and Soulvail AllocationAssert. Use the Existing single Unity project with Git base branch main and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–5, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3–4, 8 and 11, and `Docs/GameDesign.md` §§5, 8 and 13. “Core decides every outcome.” Use the existing intent boundary for displacement. `.amh/decisions.md` confirms one counted ordinary pair and two empowered axes. Work on main only.

## Acceptance
The focused Splitter fixture must demonstrate two complete cycles at every rank, neutral behavior, failed and partial launch exclusions, rank changes, snapshot stability, both axes receiving the same flag, per-phase damage, no doubled return modifier, correct light-only 1 m intents, blocked and boss cases, cleanup and warmed allocation-free operation. Exercise a Long Arc heavy pair with independent turns and catch order. Ensure the original axe tests still compile and run the changed scripts through the whitespace gate.

## Hints
`Core/Run/EnemyKnockbackIntent.cs` carries an id, a normalized `Vector2` and a distance. `Core/Content/EnemySpec.cs` rejects light elites and bosses. `Core/Ai/EnemySystem.cs` checks for a living target in `IsLight`. Use `Tests/Core/Fakes/RecordingIntents.cs` and the existing pair/cover fixtures as references. Do not commit generated project files. Use t1's mapped Editor executable in an unlocked worktree or the equivalent filtered TestRunnerApi request and check for a fresh nonempty result.

## Report — attempt 1 (2026-12-14T21:42:47.855Z)

- Outcome: done — verified
- Sessions: `01a27677-f6a9-7581-91ca-382b32160877` · cost $3.2942 (list price)
- Reported status: done
- Summary: Implemented Splitter’s three heavy-pair cadences. Both axes retain their launch multiplier through outbound hits, Long Arc hover, return and slot compaction. Upgrades preserve earned progress and trigger at most one heavy pair on the next successful launch. Only landed heavy hits on surviving light enemies request 1 m knockback. Bosses, elites and blocked contacts receive none. Added run-local intent binding, read-only heavy flight state and compatible throw events. All 16 focused tests and all 185 broader regression tests passed, including allocation checks. Formatting passed.
- Changed files: `Assets/_Project/Core/Combat/AxeSystem.cs`, `Assets/_Project/Core/Combat/Splitter.cs`, `Assets/_Project/Core/Combat/Splitter.cs.meta`, `Assets/_Project/Core/Events/AxeEvents.cs`, `Assets/_Project/Tests/Core/Combat/SplitterTests.cs`, `Assets/_Project/Tests/Core/Combat/SplitterTests.cs.meta`
- Commands run: `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/Splitter.cs Assets/_Project/Core/Events/AxeEvents.cs Assets/_Project/Tests/Core/Combat/SplitterTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log`, `& 'C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe' -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log | Out-Host`, `dotnet run --file Tools/UnityChecks.cs -- EditMode SplitterTests LongArcTests AxeCoverTests AxeSystemTests AxePairTests AxeHitResolverTests CleavingReturnTests MarkTests AxeViewsTests BeastmasterBodyTests TargeterTests TargetScorerTests`, `git diff --check -- Assets`
- Tests: 185 passed, 0 failed, 0 skipped
- Commit message: feat(combat): empower qualifying axe pairs with Splitter
- Follow-up: The planned run composition task should pass RunSession’s existing IIntentSink through the AxeSystem constructor’s intents parameter.
- Follow-up: The planned rendering task can read Axe.IsHeavy and AxeThrown.IsHeavy.
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor passed all 16 focused tests.
- Verification round 0: passed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/Splitter.cs Assets/_Project/Core/Events/AxeEvents.cs Assets/_Project/Tests/Core/Combat/SplitterTests.cs (exit 0, 8.1 s)
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log (failed before the change too, 0.3 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkq.
- Context pack: ~9698 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log` failed on the work before this task's change too (`579cdc8cf4a2`): not this task's failure.
- Commit `7c96a956532f` on `phase/02-returning-axes-and-tree`: feat(combat): empower qualifying axe pairs with Splitter.
- Rules recorded in `.amh/rules.md`: R4.
