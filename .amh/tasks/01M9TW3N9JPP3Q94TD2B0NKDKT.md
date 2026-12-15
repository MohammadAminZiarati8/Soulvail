---
id: 01M9TW3N9JPP3Q94TD2B0NKDKT
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 7
slug: rank-comparison-card
title: Show current and next effects in the rank detail card
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.Tree -testResults
        Logs/t14-rank-card.xml
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/TreeDetailCard.cs
        Assets/_Project/Game/Presentation/TreeViewPresenter.cs
        Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs
        Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs
      timeoutSec: 75
      expectExitCode: 0
  checks:
    - Fresh results contain the new comparison and purchase cases in
      TreeScreenTests and TreeViewPresenterTests.
    - Inspect an unlearned, partially learned and completed ranked skill in
      English and Pseudo, including an active with upgrade nodes and a
      Beastmaster base branch with distinct node names.
    - Learn spends exactly one point, immediately refreshes the selected card
      and pips, and leaves the tree paused. Invalid interactions leave the state
      unchanged.
    - Close and Back return to play from the star and to the still-paused menu
      from View Tree. The cost and Learn remain reachable on short landscape
      displays.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKS
requires: []
touches:
  - Assets/_Project/Game/Presentation/TreeDetailCard.cs
  - Assets/_Project/Game/Presentation/TreeViewPresenter.cs
  - Assets/_Project/Prefabs/UI/TreeView.prefab
  - Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Presentation/TreeDetailCard.cs
  - Assets/_Project/Game/Presentation/TreeViewPresenter.cs
  - Assets/_Project/Prefabs/UI/TreeView.prefab
  - Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs
  - Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs
needs: []
needsUserInput: false
preview: Select a skill to compare its current and next effects, see why it is
  locked or learnable, and spend one point without closing the tree.
covers:
  - FR-2
  - FR-5
  - FR-14
builds:
  - rank_detail
  - skill_tree
  - build_progress
---

# Show current and next effects in the rank detail card

## Goal

Complete FR-2, FR-5 and FR-14's skill inspection and purchase presentation. Let the player understand the currently learned effect, the next point's benefit and why a purchase is available or blocked.

## Scope

Use t13's ranked selection, measured layout, preview handling and pooled cells from `Assets/_Project/Game/Presentation/TreeViewPresenter.cs`, `TreeBlockView.cs`, `TreeNodeButton.cs` and `PathCardsView.cs`, and its `Assets/_Project/Prefabs/UI/TreeView.prefab`. Extend the existing `TreeDetailCard` and presenter. Consume the English and Pseudo keys prepared by t4.

### Soulvail campaign game (`android_game`)

Keep the tree over the frozen arena within the campaign's safe-area frame.

**Beastmaster skill tree (`skill_tree`).** Inspect the current build and spend banked points without combat advancing. Keep all nine base nodes accessible and place the confirmed specialization above them. Close returns to the screen that opened the tree.

Keep the stone frame, title ribbon, banked count and Close. Axe, Beast and Wild form the base row. Above it, stack path rows by level from 11 up to 20 with one icon per skill and filled or empty rank pips. Reserve a compact lower strip for the selected skill. Other heroes retain their own trees.

**Skill and rank details (`rank_detail`).** Compare the learned effect with the next rank and learn one rank for one point. Explain level locks, preview restrictions, insufficient points and maximum rank. Keep the tree open after learning.

The selected skill's lower card shows its name, rank, kind and concise current and next values, with the cost and Learn at right. Long Arc and Hurl have four pips each. Splitter, Battle Rhythm, Whirling Axes and Axe Storm have three each. Update the pips, balance and description together.

In `choose_axe_master`, `owner_campaign_review`, `editor_normal_review` and `editor_full_build`, the player comes from the chosen path or a base branch, inspects and purchases successive ranks, then returns to combat. In `control_actives`, Pause → View Tree allows inspection before returning to Pause. In `checkpoint_return`, show the restored learned ranks and available balance. Deliver Experience and in-run upgrades (`build_progress`) so players can inspect their build, save points and understand what an upgrade changes.

### Implementation

- Resolve the selected branch from its stable first-node identity. Read the actual ordered tier IDs, learned nodes and next available rank from the current run. Treat a path skill's root as its name and Active/Passive identity even when later nodes have `SkillKind.Upgrade`. Resolve each learned and prospective effect from its own authored description. Preserve the identity of individual base nodes, including Pounce in the Beast branch.
- Render an explicit unlearned state and first benefit at rank zero, learned and upcoming values at intermediate ranks, and the final learned effect with MAX when complete. Suppress stale text, price and action state when switching selections or showing the hint. Display gates, path-preview restrictions and insufficient points distinctly using localized text and visible state cues.
- Keep the compact strip readable in the short landscape layout from t13. Use the existing typography and palette. Allow text to wrap and make full descriptions accessible within the assigned strip without covering the row controls. Preserve the 48 dp Learn hit area, one-point cost and existing non-ranked detail behavior.
- Keep the presenter responsible for deciding which command to request. Before each request re-resolve the selected branch and exact next node against the live run, committed path, free-pick mode, availability and point balance. Reject an unconfirmed path rank, an obsolete selection, a closed view, locked, completed or unavailable nodes and duplicate callbacks. Previewing a path must leave eligible base nodes usable.
- Send one `IProgressionCommands.TakeNode` per valid action. Read the balance after that call returns and redraw the same selected skill, pips, effects and controls together. Preserve pending points when no purchase is made, the star's own pause, the caller-owned menu pause, Close and Back. Keep drawing-mode inspection read-only.
- Extend `TreeDetailCardTests.cs` and `TreeViewPresenterTests.cs` for both content and guarded interaction using existing ranked skills. Preserve the existing behavior assertions while updating their expectations for the additional comparison text. Leave actual Axe Master rank authoring and installation, HUD controls, persistence and hint work to their assigned tasks.

## Directives

Use Unity 6.3 (6000.3.23f1), C# 10, Unity UI (uGUI) 2.0.0, TextMeshPro, Lilita One, Soulvail Palette, Unity RectTransform, Unity Canvas, Unity Input System 1.20.0, Unity ScriptableObject, PathSpec, SkillDefinition, ContentId, PathFlow, Soulvail.Core in pure C# 10, VContainer 1.19.0, Soulvail TableLocalizer and NUnit through Unity Test Framework 1.6.0. Preserve the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, 4 and 5.1, `Docs/CoreCombat.md` §6, `Docs/Invariants.md` §§18.1–18.3, `Docs/Architecture.md` §§3, 11.3, 11.5 and 13, and `Docs/GameDesign.md` §§5 and 16. Follow `.amh/blueprint/blueprint.md` and the approved main-only landscape decisions. “Every user-facing string is a `LocKey`. Every content reference is a `ContentId`.” Keep the current core progression rules authoritative.

## Acceptance

Run the focused tree EditMode fixtures and changed-file formatting. Verify rank zero, a partial branch, maximum rank, gates, preview restrictions and zero points. Inspect a successful purchase in each entry route and verify one debit, one effect and one pip change with the tree still open. Verify both localization tables and the existing read-only tree.

## Hints

Today `DrawRanked` passes a single next-or-last `SkillSpec` to `TreeDetailCard.Show`, and `NextSelectedNode` finds the next tier. Extend these reads coherently. `NodeTaken` is published before point spending completes. Never refresh the balance from that event. A disabled Button's `onClick.Invoke()` can still be called by tests. Use `TreeViewPresenterTests.RankedRun`, `Data/Paths/Packleader.asset` and the native prefab bindings. `TreeDetailCardTests.cs` belongs to the partial `TreeScreenTests` fixture. Use `.amh/context/repo-map.md` for the installed Unity Editor executable and isolated local Test Runner invocation.

## Report — attempt 1 (2026-12-14T23:28:13.614Z)

- Outcome: done — verified
- Sessions: `01a276d6-dd90-71f1-8495-9e67f9b55862` · cost $4.7742 (list price)
- Reported status: done
- Summary: Implemented localized current and next rank comparisons, guarded purchases, and scrollable descriptions with a fixed 48 dp Learn button. All 114 focused Unity EditMode tests passed, including English and Pseudo comparisons, Howl upgrades, Pounce, restored ranks, purchase guards, and pause return routes. Formatting passed. Layout was verified through Unity prefab and text measurements, without a manual gameplay review.
- Changed files: `Assets/_Project/Game/Presentation/TreeDetailCard.cs`, `Assets/_Project/Game/Presentation/TreeViewPresenter.cs`, `Assets/_Project/Prefabs/UI/TreeView.prefab`, `Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs`, `Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml`, `C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.com -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml -logFile Logs/t14-rank-card-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TreeDetailCard.cs Assets/_Project/Game/Presentation/TreeViewPresenter.cs Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs`, `git diff --check -- Assets`
- Tests: 114 passed, 0 failed, 0 skipped
- Commit message: feat(tree): compare current and next ranks and guard purchases
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml — the default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor passed all 114 focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml (failed before the change too, 9.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TreeDetailCard.cs Assets/_Project/Game/Presentation/TreeViewPresenter.cs Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs (exit 0, 1.6 s)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Game/Presentation/TreeDetailCard.cs, Assets/_Project/Game/Presentation/TreeViewPresenter.cs, Assets/_Project/Prefabs/UI/TreeView.prefab, Assets/_Project/Tests/Game/Presentation/TreeDetailCardTests.cs, Assets/_Project/Tests/Game/Presentation/TreeViewPresenterTests.cs)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkt.
- Context pack: ~10650 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml` failed on the work before this task's change too (`2b3b774d7cc2`): not this task's failure.
- Commit `000b33b0203e` on `phase/02-returning-axes-and-tree`: feat(tree): compare current and next ranks and guard purchases.
