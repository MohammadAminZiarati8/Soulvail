---
id: 01M9TW3N9JPP3Q94TD2B0NKDMS
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 1
slug: settle-axe-master-runs
title: Settle completed attempts and reset the next build
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterSettlement -testResults
        Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log
      timeoutSec: 480
      expectExitCode: 0
  checks:
    - The filtered XML includes settlement coverage from all three affected
      fixtures with no new failures.
    - After victory or defeat, Home shows the settled profile and no Continue
      for the finished attempt. Quit still offers the existing checkpoint.
    - Fresh Play offers a new specialization choice at level 11 and retains
      normal hero and place eligibility.
    - Docs/Invariants.md records that PlayerDied and ModeFinished clear Continue
      exactly once per terminal attempt, while RunEnded or Quit alone preserves
      it, with the reason and enforcing test references.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
requires: []
touches:
  - Assets/_Project/Game/Adapters/SaveWriter.cs
  - Assets/_Project/Tests/Game/Adapters/SaveWriterTests.cs
  - Assets/_Project/Tests/Game/Presentation/RunEndFinishTests.cs
  - Assets/_Project/Tests/Core/Run/RunSessionFinishTests.cs
  - Docs/Invariants.md
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Game/Adapters/SaveWriter.cs
  - Assets/_Project/Tests/Game/Adapters/SaveWriterTests.cs
  - Assets/_Project/Tests/Game/Presentation/RunEndFinishTests.cs
  - Assets/_Project/Tests/Core/Run/RunSessionFinishTests.cs
  - Docs/Invariants.md
needs: []
needsUserInput: false
preview: Finish a campaign, review your rewards and return Home to start a fresh
  build without a stale Continue button.
covers:
  - FR-17
  - FR-19
  - FR-20
builds:
  - run_results
  - play_home
  - results_replay
  - local_progress
evidence: []
---

# Settle completed attempts and reset the next build

## Goal
Complete FR-17, FR-19 and FR-20 by ensuring that victory and defeat settle the current attempt exactly once and retire its checkpoint while keeping the existing campaign rewards and unlocks.

## Scope
Use t30's installed Beastmaster specialization and the Soulvail campaign game (`android_game`) frame inherited from t2. Keep the normal stone menu frame, landscape battle presentation and Home destination.

- **Defeat and campaign victory (`run_results`)** — Settle the attempt once, show rewards and reveal newly available places or heroes through the existing progression flow. A fresh run begins without the previous specialization. Center the existing stone results panel over the finished encounter. A defeat title or victory laurel and gold ribbon precedes any newly opened place, then Depth, Bosses and amber Soul Shards. Home is the single exit.
- **Play and Continue (`play_home`)** — Start a campaign with the selected hero and place or resume the saved attempt. This is also the game's title screen and return destination. A large rotatable hero occupies the illustrated stage. The place pill shows destination and best stage, and Info opens Heroes. Center the green Play action above the bottom tabs, with blue Continue and its saved stage immediately above when available.

Complete `finish_and_replay`. Start or continue a campaign, clear waves, follow the gates and fight the final boss. Review results, choose Home, then Play a fresh attempt and choose Packleader at the normal gate. This supplies Defeat, victory and replay (`results_replay`) and Local progress and Continue (`local_progress`).

The existing `SaveWriter` listens for `PlayerDied` but has no victory clear. Subscribe to `ModeFinished` through the existing run-scoped hub and route both terminal outcomes through the existing serialized clear mechanism. Clear the boot-scoped SavedRun before queuing the disk operation. Make terminal cleanup safe against duplicate delivery and teardown, release all subscriptions, and retain the established fault logging and nonblocking disposal. A normal `RunEnded`, scene change or Quit alone must retain Continue.

Add a line to the stage boundary and snapshots section of `Docs/Invariants.md` documenting that `PlayerDied` and `ModeFinished` clear Continue exactly once per terminal attempt, while `RunEnded` or Quit alone preserves the checkpoint. Explain that ordinary scene teardown also publishes `RunEnded`, and cite the focused SaveWriter tests that pin the distinction.

Preserve `RunSession`'s victory ordering, death ordering, final-stage payout calculation and absence of a final snapshot. Keep the existing ShardWriter and PlaceWriter responsible for profile updates. Preserve both unlock routes, Jungle completion opening Sunscar, best-stage records and the existing results panel. Do not introduce a new reward formula, checkpoint version or path-specific settlement flow.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity UI (uGUI) 2.0.0, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore and NUnit through Unity Test Framework 1.6.0. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.3, `Docs/Architecture.md` §§7, 8 and 10.3, and `Docs/GameDesign.md` §§7, 14 and 16. The main-only and current campaign decisions supersede older workflow and design references. Preserve the invariant “Run lifecycle events publish before `IsRunning` moves.” Keep event subscriptions on the run dependency chain. `Docs/Invariants.md` requires “A task that adds an invariant adds a line here.” Document the terminal checkpoint rule in the same change as its implementation and tests.

## Acceptance
Extend `SaveWriterTests`, `RunEndFinishTests` and `RunSessionFinishTests` with the missing boundary cases. Tag the relevant settlement tests across these fixtures with NUnit category `AxeMasterSettlement` so the single filtered acceptance run covers the changed behavior. Exercise a pending save followed by victory, memory-before-disk clearing, failure of a clear, repeated terminal delivery or teardown, death, Quit and a subsequent fresh run. Confirm a final clear yields one payout and one victory, no next-stage snapshot, a single Home exit and no resumable completed attempt. Confirm a new run does not inherit path ranks, counters, effects or a locked choice. Verify the new line in `Docs/Invariants.md` matches the implemented event semantics and references the tests that enforce them.

## Hints
Use t30's `Assets/_Project/Data/Characters/Beastmaster.asset` and `Assets/_Project/Data/Paths/AxeMaster.asset` as the real installed build in Game-level cases. Read `Assets/_Project/Core/Run/RunSession.cs` for `PublishPayout` and final completion, `Game/Adapters/PlaceWriter.cs`, `Game/Adapters/ShardWriter.cs`, `Game/Composition/SavedRun.cs` and `Game/Presentation/RunEndPresenter.cs` under the project asset root. Existing tests already check basic victory dressing and no final snapshot. Extend them only where the new integration changes coverage. Preserve other stage and restoration invariants in `Docs/Invariants.md`. Use the pinned Editor executable mapped during onboarding on an unlocked task working copy, or the identical category through the open Editor's TestRunnerApi. Check the results timestamp and discovered cases.

## Report — attempt 1 (2026-12-15T05:35:38.362Z)

- Outcome: done — verified
- Sessions: `01a27826-1911-7b83-9c26-b07952f53c0d` · cost $5.7587 (list price)
- Reported status: done
- Summary: Victory and defeat now retire Continue exactly once, clearing memory before serialized disk cleanup. Quit preserves the checkpoint. Editor tests verified one payout, Home navigation, campaign unlocks, and fresh Play reaching level 11 and choosing Packleader without inherited Axe Master state. Docs/Invariants.md records the event distinction and enforcing tests. All 35 filtered tests across the three fixtures passed, along with 143 related EditMode checks. PlayMode matched the documented baseline of 37 passes and 33 existing failures. Verification used Unity 6000.3.23f1 because the default Unity CLI rejects batch mode.
- Changed files: `Assets/_Project/Game/Adapters/SaveWriter.cs`, `Assets/_Project/Tests/Game/Adapters/SaveWriterTests.cs`, `Assets/_Project/Tests/Game/Presentation/RunEndFinishTests.cs`, `Assets/_Project/Tests/Core/Run/RunSessionFinishTests.cs`, `Docs/Invariants.md`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterSettlement -testResults Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterSettlement -testResults Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter 'AxeMasterResumeTests;HomeScreenTests;RunEndPresenterTests;ShardWriterTests;PlaceWriterTests;LocalJsonSaveStoreTests;RunSessionFinishTests;SaveWriterTests;RunEndFinishTests' -testResults Logs/SettlementRegression.xml -logFile Logs/SettlementRegression.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/SettlementPlayMode.xml -logFile Logs/SettlementPlayMode.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Adapters/SaveWriter.cs Assets/_Project/Tests/Game/Adapters/SaveWriterTests.cs Assets/_Project/Tests/Game/Presentation/RunEndFinishTests.cs Assets/_Project/Tests/Core/Run/RunSessionFinishTests.cs`, `git diff --check`, `git diff --exit-code HEAD -- ProjectSettings`
- Tests: 35 passed, 0 failed, 0 skipped
- Commit message: fix(save): retire completed attempts and preserve Continue on quit
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterSettlement -testResults Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log — the default PATH resolves the standalone Unity CLI, which rejects -batchmode. The pinned Editor passed all 35 tests.
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/SettlementPlayMode.xml -logFile Logs/SettlementPlayMode.log — documented baseline reproduced with 37 passed and 33 failed across BootSmokeTests, RangerSandboxTests and RunBodyTests.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterSettlement -testResults Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log (failed before the change too, 3.7 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdms.
- Context pack: ~10171 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterSettlement -testResults Logs/AxeMasterSettlement.xml -logFile Logs/AxeMasterSettlement.log` failed on the work before this task's change too (`2dfe04d47f36`): not this task's failure.
- Commit `29bc87416423` on `phase/05-checkpoint-and-gameplay-review`: fix(save): retire completed attempts and preserve Continue on quit.
- Rules recorded in `.amh/rules.md`: R9.
