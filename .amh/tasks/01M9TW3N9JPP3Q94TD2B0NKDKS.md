---
id: 01M9TW3N9JPP3Q94TD2B0NKDKS
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 7
slug: ranked-tree-layout
title: Fit path previews and ranked rows into the paused tree
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.Tree -testResults
        Logs/t13-tree-layout.xml
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/TreeViewPresenter.cs
        Assets/_Project/Game/Presentation/PathCardsView.cs
        Assets/_Project/Game/Presentation/TreeBlockView.cs
        Assets/_Project/Game/Presentation/TreeNodeButton.cs
        Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs
      timeoutSec: 75
      expectExitCode: 0
  checks:
    - Fresh EditMode results include the new partial TreeScreenTests cases and
      existing TreeViewPresenterTests, with no new failures.
    - In landscape Game view at short and taller safe heights, open and switch
      existing ranked previews, confirm an eligible path and inspect its
      heading, six icons, gates, pips, base row and lower strip.
    - Verify English and Pseudo remain legible with cutouts on either side, all
      rows are reachable and Choose and Close have unobstructed touch areas of
      at least 48 dp.
    - Verify the ordinary non-ranked tree and Ranger's three authored candidates
      retain their existing behavior.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKD
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Game/Presentation/TreeViewPresenter.cs
  - Assets/_Project/Game/Presentation/PathCardsView.cs
  - Assets/_Project/Game/Presentation/TreeBlockView.cs
  - Assets/_Project/Game/Presentation/TreeNodeButton.cs
  - Assets/_Project/Prefabs/UI/TreeView.prefab
  - Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Presentation/TreeViewPresenter.cs
  - Assets/_Project/Game/Presentation/PathCardsView.cs
  - Assets/_Project/Game/Presentation/TreeBlockView.cs
  - Assets/_Project/Game/Presentation/TreeNodeButton.cs
  - Assets/_Project/Prefabs/UI/TreeView.prefab
  - Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs
needs: []
needsUserInput: false
preview: Open the paused tree to compare existing path cards and inspect the
  ranked rows and chosen path heading on a landscape screen.
covers:
  - FR-3
  - FR-4
  - FR-14
builds:
  - skill_tree
  - path_preview
  - path_commitment
  - phone_readability
---

# Fit path previews and ranked rows into the paused tree

## Goal

Make the existing ranked tree usable on short landscape phones and ready to present Beastmaster's second specialization. Implement FR-3, FR-4 and the layout portion of FR-14 through the current catalog and paused tree.

## Scope

Use t2's campaign entry through `Assets/_Project/Game/Presentation/MenuPresenter.cs` and its existing Run destination. Use t4's keys in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`. Work inside the existing tree prefab and presentation components.

### Soulvail campaign game (`android_game`)

The run replaces the menu with a full-screen arena and safe-area HUD. Pause, the skill tree and Skills appear over the frozen arena. Preserve that frame.

**Beastmaster skill tree (`skill_tree`).** Inspect the current build and spend banked points without combat advancing. Keep all nine base nodes accessible and place the confirmed specialization above them. Close returns to the screen that opened the tree.

Keep the stone frame, title ribbon, banked count and Close. Axe, Beast and Wild form the base row. Above it, stack path rows by level from 11 up to 20 with one icon per skill and filled or empty rank pips. Reserve a compact lower strip for the selected skill. Other heroes retain their own trees.

**Path preview and choice (`path_preview`).** Compare Packleader and Axe Master without committing. A level 10 preview is greyed with a level 11 gate. From level 11, Choose commits the selected path for free even with no points or an incomplete base tree.

In the existing path area, stack Packleader, Axe Master and disabled Coming soon cards. Each playable card has a name, short description and six icons. Highlight the preview, show its locked skill rows, and keep Choose separate. On confirmation replace the cards with the chosen path heading and rows.

These screens belong to `choose_axe_master`, `owner_campaign_review`, `editor_normal_review` and `editor_full_build`. Enter from the level star or Pause → View Tree, compare the cards, choose when eligible and proceed to Skill and rank details. Reopening from `control_actives` or `checkpoint_return` displays the live run's build. A fresh attempt in `finish_and_replay` can choose again.

### Implementation

- Preserve the existing `PathFlow` authority and the presenter's candidate checks. Previewing changes only local selection. Clear obsolete preview and skill selections on close, reopening or changing candidate. Recheck candidate identity, level eligibility and unchosen state before sending `ChoosePath` once.
- Build the cards from the character's ordered authored paths. Support three playable Ranger cards and unavailable slots. Use existing ranked content for this phase. The later path installation task supplies Axe Master's actual slot and assets.
- Preserve the base branch order and all three purchases per branch. Group path skills by their authored unlock levels. Show the confirmed path's localized name and description. Keep the point pill, lock labels, active outlines, selection and filled/empty pips distinct. Retain the same pooled cells through confirmation.
- Replace fixed card and row reservations with a layout derived from the safe rect and canvas units per dp. Use available landscape width for the stacked cards and preview rows. Preserve the lower detail strip, and allow bounded vertical overflow within the ranked content region if necessary to keep every row reachable. Prevent negative dimensions, overlapping controls and clipped content. Preserve existing non-ranked layouts.
- Deliver A meaningful specialization choice (`path_commitment`) and Touch accessibility and readable text (`phone_readability`). Both landscape orientations respect display cutouts. Icons, labels, shapes and timers convey state alongside color, with at least 48 dp for new touch targets. Keep Close, Choose and inspection targets comfortably reachable.
- Extend the existing partial `TreeScreenTests` in the assigned layout and block test files with ranked layout and state coverage. Leave the comparison strip's new content to t14. Do not edit progression, catalog assets, other heroes or localization tables.

## Directives

Use Unity 6.3 (6000.3.23f1), C# 10, Unity UI (uGUI) 2.0.0, TextMeshPro, Lilita One, Soulvail Palette, Unity RectTransform, Unity Canvas, Unity Input System 1.20.0 and Unity EventSystem. Consume Unity ScriptableObject content through PathDefinition, PathSpec, SkillDefinition, ContentId and PathFlow. Use Soulvail.Core in pure C# 10, VContainer 1.19.0, Soulvail TableLocalizer and NUnit through Unity Test Framework 1.6.0. Preserve the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7 and 5.1, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.3, `Docs/Architecture.md` §§3, 11.5 and 13, and `Docs/GameDesign.md` §§5 and 16. Follow `.amh/blueprint/blueprint.md` and the current main-only, landscape decisions over superseded workflow and orientation notes. Preserve the rule “Unity reports facts. Core decides outcomes. Unity renders consequences.” Keep block namespaces for MonoBehaviours and use LocKey for visible text.

## Acceptance

Run the focused presentation tree EditMode fixtures and the changed-file format gate. Demonstrate that inspecting at level 10 cannot commit or spend, confirmation at level 11 is free, the existing choice cannot be replaced and all preview rows and the base remain accessible on short landscape layouts. Check English and Pseudo visually. Report fresh results and any pre-existing failures separately.

## Hints

Read `Assets/_Project/Core/Progression/PathFlow.cs`, `Assets/_Project/Data/Paths/Packleader.asset` and `Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs`. `DrawRanked` currently reserves 204 dp while choosing, `ArrangeSkills` divides the remainder by row count and `PathCardsView.Show` gives Choose only 34 dp. Resolve those together. Preserve `OpenHoldingPause`, `Open(Action)`, the close callback and Back handling. Use `TreeViewPresenter.UsePixelsPerDp` and actual transformed rectangles in tests. Follow `.amh/context/repo-map.md` for invoking the installed Unity Editor executable in the task worktree. The command uses the Editor's Test Runner, never `unity command run_tests`.

## Report — attempt 1 (2026-12-14T22:20:12.814Z)

- Outcome: done — verified after fix round 1
- Sessions: `01a27690-ab01-79d0-9401-0f38e5d04e49`, `01a276a2-8174-7930-bbb4-30f7fa77c563` · cost $9.0485 (list price)
- Reported status: done
- Summary: Implemented responsive ranked previews, bounded scrolling, localized confirmed headings, distinct rank pips and a compact detail strip. Fresh Unity EditMode results passed all 100 tests, including 59 TreeScreenTests and 41 TreeViewPresenterTests. The format gate passed. Verified level 10 restrictions, free and irreversible level 11 confirmation, all nine base purchases, Ranger’s three candidates and ordinary non-ranked behavior. Reviewed English and Pseudo renders at short and taller landscape sizes with simulated cutouts on either side, including headings, six icons, gates, pips, base rows and the lower strip. Choose, Close and inspection targets meet the 48 dp minimum. The reported failure was caused by the default PATH resolving Unity’s management CLI. The same acceptance arguments passed with the pinned Editor first on the process-local PATH.
- Changed files: `Assets/_Project/Game/Presentation/TreeViewPresenter.cs`, `Assets/_Project/Game/Presentation/PathCardsView.cs`, `Assets/_Project/Game/Presentation/TreeBlockView.cs`, `Assets/_Project/Game/Presentation/TreeNodeButton.cs`, `Assets/_Project/Prefabs/UI/TreeView.prefab`, `Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs`, `Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml`, `Get-Command Unity -All`, `where.exe Unity`, `C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TreeViewPresenter.cs Assets/_Project/Game/Presentation/PathCardsView.cs Assets/_Project/Game/Presentation/TreeBlockView.cs Assets/_Project/Game/Presentation/TreeNodeButton.cs Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs`, `git diff --check -- Assets`
- Tests: 100 passed, 0 failed, 0 skipped
- Commit message: feat(tree): fit ranked previews and skill rows to landscape screens
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml — default PATH resolves the Unity management CLI, which rejects -batchmode before loading the project. The pinned Unity 6000.3.23f1 Editor passed all 100 focused tests.
- Verification round 0: failed
  - ✗ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml (exit 2, 7.4 s)
  - – dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TreeViewPresenter.cs Assets/_Project/Game/Presentation/PathCardsView.cs Assets/_Project/Game/Presentation/TreeBlockView.cs Assets/_Project/Game/Presentation/TreeNodeButton.cs Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs (skipped, 0.0 s)
- Verification round 1: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml (failed before the change too, 7.3 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TreeViewPresenter.cs Assets/_Project/Game/Presentation/PathCardsView.cs Assets/_Project/Game/Presentation/TreeBlockView.cs Assets/_Project/Game/Presentation/TreeNodeButton.cs Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs (exit 0, 1.4 s)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Game/Presentation/TreeViewPresenter.cs, Assets/_Project/Game/Presentation/PathCardsView.cs, Assets/_Project/Game/Presentation/TreeBlockView.cs, Assets/_Project/Game/Presentation/TreeNodeButton.cs, Assets/_Project/Prefabs/UI/TreeView.prefab, Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs, Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Game/Presentation/TreeViewPresenter.cs, Assets/_Project/Game/Presentation/PathCardsView.cs, Assets/_Project/Game/Presentation/TreeBlockView.cs, Assets/_Project/Game/Presentation/TreeNodeButton.cs, Assets/_Project/Prefabs/UI/TreeView.prefab, Assets/_Project/Tests/Game/Presentation/TreeLayoutTests.cs, Assets/_Project/Tests/Game/Presentation/TreeBlockTests.cs)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdks.
- Brought task/01m9tw3n9jpp3q94td2b0nkdks up to origin/phase/02-returning-axes-and-tree; it had no commit of its own beyond it.
- Context pack: ~10738 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml` failed on the work before this task's change too (`c08d43e9a842`): not this task's failure.
- Commit `2b3b774d7cc2` on `phase/02-returning-axes-and-tree`: feat(tree): fit ranked previews and skill rows to landscape screens.
