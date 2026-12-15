---
id: 01M9TW3N9JPP3Q94TD2B0NKDKX
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 10
slug: verify-ranked-tree-layout
title: Verify ranked tree inspection and landscape sizing
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults
        Logs/t17-ranked-tree.xml
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs
      timeoutSec: 75
      expectExitCode: 0
  checks:
    - Fresh TreeScreenTests results include the new ranked cases, English and
      Pseudo data, both short landscape sizes and opposite safe-area insets.
    - The fixture verifies preview switching, free choice, rank comparison,
      one-point purchases, guarded unavailable actions and both pause return
      routes.
    - Representative Game view inspection confirms readable labels, distinct
      pips, accessible rows and unobstructed Choose, Learn and Close controls.
    - The tests restore input, time scale, pause state and instantiated objects
      and do not depend on the future Axe Master catalog entry.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKT
requires: []
touches:
  - Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs
  - Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs.meta
  - Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs
  - Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs.meta
  - Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs
needs: []
needsUserInput: false
---

# Verify ranked tree inspection and landscape sizing

## Goal

Prove that the ranked tree, comparison strip and purchase controls remain readable, correctly paused and safe to use on landscape phones. Cover the existing-content presentation of FR-3, FR-4, FR-5 and FR-14 before Axe Master is installed.

## Scope

Use t14's `Assets/_Project/Game/Presentation/TreeDetailCard.cs`, `TreeViewPresenter.cs`, `Assets/_Project/Prefabs/UI/TreeView.prefab` and its comparison and purchase tests. Exercise t13's underlying card, row and safe-area layout through the same prefab.

Create `Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs` as another part of the existing partial `TreeScreenTests` fixture, with its Unity metadata. Extend shared setup and frame assertions in `TreeScreenTests.cs` and `TreeFrameTests.cs` where needed. Keep helper changes narrowly scoped and preserve existing non-ranked cases.

### Prefab and progression cases

- Instantiate the real tree and relevant HUD or pause controls with the existing test services, localizer and RunPause. Use the existing Ranger ranked paths for switching between multiple authored previews and Beastmaster's Packleader for a six-skill, twenty-rank example. Resolve real catalog names and rank descriptions. Keep the fixture independent of later Axe Master installation and avoid hard-coding the current number of disabled Beastmaster cards.
- At level 10, open the free-pick tree, select a playable preview, inspect the six locked skills and its level 11 gate, switch previews and close. Assert that points, taken IDs and path stay unchanged. Directly invoking an unavailable action must still be harmless.
- At an eligible level, confirm a preview without charging a point. Cover an incomplete base tree and zero-point inspection. Verify the selected heading, hidden alternatives, non-switchable committed path, retained base row and pips. Reopen to check that a committed build persists for the run.
- Inspect an unlearned node, a partially learned skill, a gated skill, an otherwise available skill with insufficient points and a maximum-rank skill. Assert appropriate current/next text, kind, cost, disabled explanation, rank count and actual button state. A valid Learn takes the exact next ID, spends one point, updates the pips and description once and keeps the selected skill visible. Unavailable or completed actions leave ownership and balance unchanged.
- Exercise the level star and Pause → View Tree entry routes. Assert the appropriate pause holder and unchanged simulation time during inspection, purchase and preview changes. Close or Back releases a tree-owned pause or returns to the already-held menu pause. Repeat opening to catch stale selection, duplicate callbacks and hidden raycast blockers.

### Landscape and localization cases

- Reuse the landscape device fixtures, including 2658 × 960 at 480 dpi and 1920 × 1080 at 400 dpi, giving 320 dp and 432 dp of height. Include a taller layout and left/right safe-area insets. Set the test canvas scale and `UsePixelsPerDp` consistently, then force layout before reading world corners in safe-area coordinates.
- Exercise English and Pseudo using the actual localization tables. Check visible path names, descriptions, gates, comparison text and button states for meaningful resolved values without raw keys or unresolved placeholders. Use actual TMP bounds and overflow information after mesh/layout updates for representative long text.
- Check the ribbon, points pill, Close, three stacked cards, icon strips, Choose, skill rows, pips and lower detail strip. Assert positive dimensions, unobstructed actions, at least 48 dp hit areas for new interactive targets and no overlap between unrelated controls. If ranked content has bounded overflow, bring each row into view and verify reachability and containment within its viewport. Keep decorative overlays out of hit testing.
- Restrict changes to these test files. Leave production fixes to the feature tasks. Preserve the existing portrait regression fixtures as historical compatibility checks without adding portrait product support.

## Directives

Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5 and Unity Test Runner. Exercise Unity UI (uGUI) 2.0.0, TextMeshPro, Lilita One, Soulvail Palette, Unity RectTransform, Unity Canvas, Unity Input System 1.20.0 and Unity EventSystem. Use Unity ScriptableObject content, Soulvail TableLocalizer, Soulvail.Core in pure C# 10, VContainer 1.19.0 and the Existing single Unity project with Git base branch main.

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

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7 and 5.1, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.3, `Docs/Architecture.md` §§3, 11.5 and 15, and `Docs/GameDesign.md` §§5 and 16. Respect “48dp minimum touch targets” and the single pause-holder rule. Follow `.amh/blueprint/blueprint.md`'s left-to-right landscape layout and the current main-only directive.

## Acceptance

Run the partial `TreeScreenTests` fixture and changed-file format gate. Check that new cases execute in both locales at short and taller landscape sizes and leave no retained pause, changed time scale, scene objects or input state. Report fresh counts and failing names separately from the onboarding baseline.

## Hints

Read `Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs` for `Devices`, `OpenOnDevice` and transformed-rect helpers. `TreeViewPresenterTests.cs` contains `RankedRun`, real Ranger catalog assembly and existing path-card assertions. Its helper is private to another fixture, so adapt the smallest useful setup within `TreeScreenTests`. Reuse `Assets/_Project/Data/Paths/Packleader.asset` and the shipped `Game/Adapters/TableLocalizer.cs`. Use `.amh/context/repo-map.md` to locate the Editor executable and run the project's focused EditMode checks locally. Inspect the result XML to confirm the new partial cases were discovered.

## Report — attempt 1 (2026-12-15T09:31:58.583Z)

- Outcome: done — verified
- Sessions: `01a278fd-b1e8-7933-ab7d-2ed974232764` · cost $1.4693 (list price)
- Reported status: done
- Summary: All 79 TreeScreenTests passed, including 10 new cases. The pre-edit fixture passed 69 tests with no failures. The new cases cover locked Ranger preview switching at level 10, free and permanent path choice at level 11 with zero points, Packleader’s six skills and 20 pips, exact one-point purchases, guarded actions, and pause return through Close and Escape. English and Pseudo both passed at 320, 432, and 540 dp with left and right cutout insets. The fixture checks simulation time and raycast release, restores input and time scale, and destroys its test objects. Six Unity Editor camera captures confirmed readable labels, distinct pips, and unobstructed Choose, Learn, and Close controls. Row reachability was verified in the tests. Visual review used isolated prefab renders in EditMode. The whitespace gate passed.
- Changed files: `Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs`, `Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs.meta`, `Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs`, `Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml`, `& 'C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.com' -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-baseline.xml -logFile Logs/t17-baseline.log`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml -logFile Logs/t17-ranked-tree.log (pinned Editor first on the process PATH)`, `& 'C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.com' -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter CaptureRankedGameView -testResults Logs/t17-review.xml -logFile Logs/t17-review.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs`, `git diff --check -- Assets/_Project/Tests/Game/Presentation`
- Tests: 79 passed, 0 failed, 0 skipped
- Commit message: test(tree): verify ranked inspection and landscape sizing
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml — the default PATH selects Unity’s management CLI, which rejects -batchmode before discovery. The pinned Editor passed the pre-edit and final fixtures.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml (failed before the change too, 0.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Presentation/RankedTreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeScreenTests.cs Assets/_Project/Tests/Game/Presentation/TreeFrameTests.cs (exit 0, 1.5 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkx.
- Context pack: ~10200 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml` failed on the work before this task's change too (`14455b8f7559`): not this task's failure.
- Commit `c267a0a59adf` on `phase/02-returning-axes-and-tree`: test(tree): verify ranked inspection and landscape sizing.
