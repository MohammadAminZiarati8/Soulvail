---
id: 01M9TW3N9JPP3Q94TD2B0NKDMC
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 13
slug: verify-path-progression
title: Verify every rank and specialization boundary
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterProgression -testResults
        Logs/AxeMasterProgression.xml
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs
        Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs
        Assets/_Project/Tests/Core/Progression/PathFlowTests.cs
        Assets/_Project/Tests/Game/LocalisationSweepTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - Fresh category results include cases from all four test files, with each
      of the twenty rank purchases and its invalid transitions represented.
    - Level 10 is preview-only, level 11 confirmation is free, and the level 14,
      17 and 20 boundaries are independently covered.
    - Both exclusive path choices, a fresh run, the unranked restore exception
      and the complete 29-point build have explicit assertions.
    - Tree fixtures verify both close routes, English and Pseudo text, distinct
      icons, pips, one-point updates and readable compact landscape
      presentation.
    - Tests use isolated state and leave the owner's saved profile and run
      untouched.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
requires: []
touches:
  - Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs.meta
  - Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs
  - Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs.meta
  - Assets/_Project/Tests/Core/Progression/PathFlowTests.cs
  - Assets/_Project/Tests/Game/LocalisationSweepTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs.meta
  - Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs
  - Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs.meta
  - Assets/_Project/Tests/Core/Progression/PathFlowTests.cs
  - Assets/_Project/Tests/Game/LocalisationSweepTests.cs
needs: []
needsUserInput: false
---

# Verify every rank and specialization boundary

## Goal
Prove the installed Beastmaster specialization obeys FR-1 through FR-5, FR-14 and the relevant compatibility and checkpoint rules in FR-18 and FR-22. Deliver focused regression tests against the actual content, tree and gameplay commands installed by t30.

## Scope
- Add `Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs` and `Tests/Game/Presentation/AxeMasterTreeTests.cs` with Unity metadata. Extend `Tests/Core/Progression/PathFlowTests.cs` and `Tests/Game/LocalisationSweepTests.cs` only where their current coverage misses the requested cases. Put new fixtures and new or directly related existing test methods under NUnit category `AxeMasterProgression`.
- Use t30's `Data/Paths/AxeMaster.asset`, `Data/Characters/Beastmaster.asset`, authored skill references and `AxeMasterPathTests.cs`. Build the catalog through the actual Boot references. Follow `PackleaderPathTests.Boot`, `StartRun` and `Load` where accessible. Test actual `RunSession` progression commands and installed tree state instead of constructing a duplicate Axe Master implementation.
- At level 10, verify exactly two selectable previews and one disabled Coming soon card. Exercise both preview directions, a grey level-11 gate, six visible skill icons, non-purchasable preview rows, no commitment, no point change and no path effects on close. At 11, assert Choose works with untouched and partially learned base trees and with zero available points. Use an isolated valid test-state setup for the zero-point case without changing the product's XP rules.
- Assert one `PathChosen` event, unchanged point balance and retained base nodes on confirmation. Verify cards disappear, the chosen heading and rows remain on reopening, and a second or foreign choice, sibling purchases and refunds are unavailable. Exercise both Packleader-first and Axe-Master-first cases. Include an independent fresh run and preserve the existing silent derivation from purchased ranks and unranked checkpoint behavior.
- Parameterize the exact ordered rows and their below-gate/at-gate boundaries: Long Arc and Hurl at 10/11 with four ranks each, Splitter and Battle Rhythm at 13/14 with three each, Whirling Axes at 16/17 with three, and Axe Storm at 19/20 with three. For every rank check the required path, sufficient points, preceding-rank dependency, correct ID, availability, one-point debit, learned order and next available rank. Verify skips, duplicates, zero points, wrong path, unavailable IDs and over-cap input preserve state. Respect the existing API's documented refusal exceptions while asserting UI Learn stays guarded.
- Exercise banked points across gate changes. Use a level-30 fixture with 29 earned points to learn the nine base nodes in legal order and all 20 Axe Master ranks. Assert 29 distinct learned nodes, zero remaining points, three path active roots plus Pounce, normal Wild Swap, and no additional pets. Assert the other heroes cannot install these ranks.
- In real TreeView prefab fixtures check path name and description, rank pips and maximums, level labels, cost, locked/learnable/insufficient/MAX states, current and next values and close destination from star versus Pause. Learn keeps the tree open and updates balance and pips once. Check compact landscape sizing in English and Pseudo without raw keys, missing glyphs, clipped descriptions or new sub-48-dp controls.
- Extend localization checks for the installed path's keys, all rank names and descriptions and actual trigger mappings. Check content ID and name-key uniqueness, direct icon references, six distinct rooted sprites, localized text and preserved placeholders in both tables. Retain the existing pseudo generator checks and unrelated content checks.
- Tests only. Do not modify product code, content, shared tables or save formats. Report reproducible failures with the relevant rank, level, points, command and observed state. Keep the wider checkpoint journey and full combat matrix in their separate tasks.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode and Unity Game view for local review. Use NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5, Unity Test Runner, EditMode tests and the existing PlayMode tests and Unity Editor gameplay review conventions. Exercise Unity ScriptableObject, PathDefinition, SkillDefinition, PathSpec, ContentId, PathFlow, Soulvail.Core in pure C# 10 and VContainer 1.19.0 with RunSession and DomainEventHub. Use Unity UI (uGUI) 2.0.0, TextMeshPro, Lilita One, Soulvail Palette, Unity RectTransform and Unity Canvas with the existing Unity Input System 1.20.0 and Unity EventSystem. Verify Soulvail TableLocalizer, LocalizationTable ScriptableObject and LocKey. Preserve Soulvail LocalJsonSaveStore, PlayerProfile v5 and RunSnapshot v8. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Assembly Definitions, EditorConfig and dotnet format.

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
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7 and 5, `Docs/CoreCombat.md` §6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§10–11 and 15 and `Docs/GameDesign.md` §§5 and 16. Apply current main-only and landscape decisions. “Ranks are one-node tiers, upgrades parented to the preceding rank.” Keep Tests/Core pure and Tests/Game responsible for Unity assets and presenters. No external storage, scene mutation or owner save changes.

## Acceptance
The category must execute all new progression, prefab, core and localization cases. Check fresh XML for counts, failed names and missing cases. Require all twenty rank transitions to be represented and both exclusive choices to be exercised. Run scoped formatting. Record any previously known failures separately without weakening assertions.

## Hints
Read `Assets/_Project/Core/Progression/PathFlow.cs`, `LevelUpFlow.cs`, `Core/Run/RunState.cs` and `RunSession.cs`. `RunSession.ChoosePath` guards invalid requests while lower-level `PathFlow.Choose` can throw. `TakeNode` may throw for unavailable or missing IDs. Compare copied state before and after each refusal. Use `Tests/Game/Presentation/TreeViewPresenterTests.cs` for ranked fixtures and `Tests/Game/Content/CampaignProgressionTests.cs` for funded snapshots. Dispose hubs, resolver instances and temporary prefab instances in teardown. Invoke the local `Unity` Editor mapped by t1 or use the same category in TestRunnerApi for an open worktree. Never use `unity command run_tests`.

## Report — attempt 1 (2026-12-15T06:13:49.280Z)

- Outcome: done — verified
- Sessions: `01a27849-e328-7913-bb10-ccbfb2572464` · cost $1.3373 (list price)
- Reported status: done
- Summary: All 48 AxeMasterProgression EditMode tests passed across the four requested test files. Fresh XML confirms all 20 rank purchases and their refusal cases, level 10 previews, free level 11 confirmation, and independent gates at levels 14, 17, and 20. Both exclusive choices, a fresh run, ranked and unranked checkpoint restoration, and the complete 29-point build in both campaigns are covered. The tree prefab tests passed in compact landscape with English and Pseudo text, distinct icons, rank pips, one-point updates, and both close routes. Formatting passed. The wider EditMode run passed 157 cases and reproduced two existing localization failures against the original fixture. Verification used isolated in-memory runs and left the owner's saves untouched. PlayMode and Game view review were not run.
- Changed files: `Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs`, `Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs.meta`, `Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs`, `Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs.meta`, `Assets/_Project/Tests/Core/Progression/PathFlowTests.cs`, `Assets/_Project/Tests/Game/LocalisationSweepTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml -logFile Logs/AxeMasterProgression-editor.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "AxeMasterProgressionTests;AxeMasterTreeTests;AxeMasterPathTests;PackleaderPathTests;PathFlowTests;TreeViewPresenterTests;LocalisationSweepTests;AxeMasterLocalisationTests" -testResults Logs/AxeMasterProgression-regression.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput;LocalisationSweepTests.Sweep_EveryAuthoredAssetKeyIsAlreadyCovered" -testResults Logs/AxeMasterProgression-baseline.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs Assets/_Project/Tests/Core/Progression/PathFlowTests.cs Assets/_Project/Tests/Game/LocalisationSweepTests.cs`, `git diff --check -- Assets/_Project ProjectSettings`
- Tests: 48 passed, 0 failed, 0 skipped
- Commit message: test(beastmaster): verify all Axe Master progression boundaries
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml rejected -batchmode on the default PATH because Unity resolves to the standalone CLI.
- Failed before any change: The pinned Editor with -testFilter "LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput;LocalisationSweepTests.Sweep_EveryAuthoredAssetKeyIsAlreadyCovered" reproduced three stale Pseudo rows and six keys flagged as unreferenced with the original fixture.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml (failed before the change too, 3.1 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/AxeMasterProgressionTests.cs Assets/_Project/Tests/Game/Presentation/AxeMasterTreeTests.cs Assets/_Project/Tests/Core/Progression/PathFlowTests.cs Assets/_Project/Tests/Game/LocalisationSweepTests.cs (exit 0, 1.5 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmc.
- Context pack: ~10465 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml` failed on the work before this task's change too (`1fa6a7ac0762`): not this task's failure.
- Commit `5940039f7e94` on `phase/03-playable-axe-master`: test(beastmaster): verify all Axe Master progression boundaries.
