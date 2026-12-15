---
id: 01M9TW3N9JPP3Q94TD2B0NKDKR
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 6
slug: battle-rhythm-stacks
title: Implement Battle Rhythm's refreshable kill stacks
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/BattleRhythm.cs
        Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests
        -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log
      timeoutSec: 540
      expectExitCode: 0
  checks:
    - Fresh BattleRhythmTests results demonstrate the three-, four- and
      five-stack caps and three-second refresh at each cap.
    - Only one Rhythm modifier and one matching status entry are active. Expiry
      and reset preserve Swift Hands, an independent multiplicative bonus and
      unrelated statuses.
    - The confirmed-kill callback, simulated-time update and silent reset can be
      wired by the later run-composition task without changing the save schema.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKK
  - 01M9TW3N9JPP3Q94TD2B0NKDKN
  - 01M9V66MBC3Y6X4S25ARRV69Q7
requires: []
touches:
  - Assets/_Project/Core/Combat/BattleRhythm.cs
  - Assets/_Project/Core/Combat/BattleRhythm.cs.meta
  - Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs
  - Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/BattleRhythm.cs
  - Assets/_Project/Core/Combat/BattleRhythm.cs.meta
  - Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs
  - Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-9
  - FR-17
  - FR-19
---

# Implement Battle Rhythm's refreshable kill stacks

## Goal
Turn confirmed Beastmaster axe kills into one independently expiring Battle Rhythm bonus with accurate stack and timing readings under FR-9, FR-17 and FR-19.

## Scope
- Consume `BattleRhythmMaxStacks` and the live `FireRate` stat from t7's `Assets/_Project/Core/Effects/PlayerStat.cs`. Consume the confirmed-axe-kill notification supplied by t9's `Assets/_Project/Core/Combat/AxeHitResolver.cs`. Read t9's `AxeSystem.cs` to exercise the real ordinary hit path in tests. No dependency on Long Arc, Splitter or future active implementations is needed.
- Introduce `Assets/_Project/Core/Combat/BattleRhythm.cs` as a bounded, run-owned pure C# component with explicit dependencies on the live rate, cap and existing status mechanism. Provide a kill callback compatible with t9, an advance/expiry method using simulated gameplay time, read-only stack and remaining-duration readings, and idempotent cleanup. Make the component independently constructible so t22 can bind it to the run without duplicating any logic.
- At cap zero, ignore kills and leave the rate and status board untouched. For ranks 1–3 use the learned cap of 3, 4 or 5. Each qualifying kill increments the stack count by one up to its cap and refreshes the entire effect to three simulated seconds, even at the cap. A multi-hit defeat counts once and multiple distinct deaths in the same tick each count. Do not infer ownership from XP or an enemy death event. Axe-attributed kills include ordinary passes, hover, Hurl and Whirling Axes once those producers use t9. Hound, Pounce, other companions, unrelated damage and blocked contacts cannot grant stacks.
- Represent the total bonus as one source-owned `ModifierKind.PercentAdd` on the existing weapon `FireRate` stat. Each stack adds 0.05, giving 0.15, 0.20 or 0.25 at the relevant cap. Replace the component's own modifier on count changes and reuse it across duration refreshes. Preserve Swift Hands and other additive bonuses. A separate `PercentMult` source representing Axe Storm must double the rate after those bonuses. Preserve the existing `AxeSystem.PaceFactor` relationship to live rate without installing a second flight-speed bonus.
- Expire every stack together at the three-second deadline. Check expiry before consuming a new kill at or beyond the old deadline. Pause consumes no time. Expiry and cleanup remove only the Rhythm source and its matching status, leaving all other modifiers intact. Ensure no stacks or timers are persisted or shared between runs. Expose a silent reset for stage transitions and run end. Do not store references to enemy agents.
- Mirror the state through the existing `StatusBoard` using a stable `ContentId`, `status.battle-rhythm`, and a named key constant following the existing status pattern. Post one buff entry with the current count and full duration on each qualifying kill. Coordinate with `RunSession`'s existing status tick order so fresh entries are not aged twice. Expiry must remain correct even if the bounded display board cannot accept another entry. Expose the timing and key contract in the TaskReport for later composition and HUD tasks.
- Add `Tests/Core/Combat/BattleRhythmTests.cs` with its metadata. Include an actual t9 resolver kill path plus independent modifier and timer fixtures. Leave RunSession registration, renderers, HUD cells, localization table edits, rank assets and save DTOs to their scheduled owners.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Implement in Soulvail.Core in pure C# 10 with AxeSystem, PlayerCombat and PetSystem boundaries. Respect VContainer 1.19.0, RunSession and DomainEventHub scope. Preserve Soulvail LocalJsonSaveStore and RunSnapshot v8. Keep the status compatible with Soulvail TableLocalizer without introducing player-facing strings here. Use NUnit through Unity Test Framework 1.6.0, Unity Test Runner, Unity Profiler and Soulvail AllocationAssert for local verification. Use the Existing single Unity project with Git base branch main and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §4, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7–8, 10–11 and `Docs/GameDesign.md` §§13.1 and 16.5. “Nodes **stack additively within a family, multiplicatively across families**” governs Swift Hands, Rhythm and Storm. “Core never subscribes to its own events.” Follow the main-only directive and the approved kill-counting decision.

## Acceptance
Use the focused EditMode fixture to verify all caps, isolated and simultaneous kills, repeated hits on a dead enemy, companion exclusion, cap refresh, deadline boundaries, pause, independent expiry in both modifier orders, clean stage-style reset and fresh instances. Check one live modifier and one display entry through repeated refreshes. Use `AllocationAssert.None` after warm-up for repeated stack, refresh and expiry cycles. Run formatting and check the fresh NUnit result against t1's baseline.

## Hints
Read `Assets/_Project/Core/Combat/HitAndRun.cs`, `SteadyAim.cs`, `Stat.cs`, `StatusBoard.cs` and `StatusEntry.cs` for ownership and refresh patterns. `Stat.RemoveAll(source)` compares source identity. The parameterless removal clears other effects and is inappropriate here. `Core/Run/RunSession.cs` ages the status board before combat. Keep a single gameplay deadline, and let the existing board age itself. Use `Tests/Core/Fakes` and `Tests/Core/Support/AllocationAssert.cs`. Resolve `Unity` through t1's local Editor mapping in an unlocked worktree or use the equivalent filtered TestRunnerApi request in the open Editor.

## Report — attempt 1 (2026-12-14T21:54:13.786Z)

- Outcome: done — verified
- Sessions: `01a27683-3bd6-76f2-ac54-2471dbaf2e5d` · cost $2.9810 (list price)
- Reported status: done
- Summary: Implemented Battle Rhythm with confirmed axe kills, 3/4/5-stack caps, and a shared three-second refreshable timer. One additive FireRate modifier and one matching buff entry are maintained. Expiry and silent reset preserve Swift Hands, independent multipliers, and unrelated statuses. All 20 focused tests and all 140 related EditMode tests passed, including allocation checks. Formatting passed. The component is ready for run composition without save-schema changes.
- Changed files: `Assets/_Project/Core/Combat/BattleRhythm.cs`, `Assets/_Project/Core/Combat/BattleRhythm.cs.meta`, `Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs`, `Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs.meta`
- Commands run: `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/BattleRhythm.cs Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log`, `& 'C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe' -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log`, `dotnet run --file Tools/UnityChecks.cs -- EditMode BattleRhythmTests AxeHitResolverTests AxePairTests PlayerStatCoverageTests StatTests StatusBoardTests PetSystemTests PounceTests`, `git diff --check -- Assets`
- Tests: 140 passed, 0 failed, 0 skipped
- Commit message: feat(combat): add refreshable Battle Rhythm axe kill stacks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor passed all 20 focused tests.
- Verification round 0: passed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/BattleRhythm.cs Assets/_Project/Tests/Core/Combat/BattleRhythmTests.cs (exit 0, 9.3 s)
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log (failed before the change too, 0.2 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkr.
- Context pack: ~9852 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log` failed on the work before this task's change too (`7c96a956532f`): not this task's failure.
- Commit `df387cb02306` on `phase/02-returning-axes-and-tree`: feat(combat): add refreshable Battle Rhythm axe kill stacks.
- Rules recorded in `.amh/rules.md`: R5.
