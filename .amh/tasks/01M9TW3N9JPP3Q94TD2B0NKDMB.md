---
id: 01M9TW3N9JPP3Q94TD2B0NKDMB
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 12
slug: install-axe-master-path
title: Enable Axe Master in Beastmaster's second path slot
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs
        Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs
        Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
        Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - The category executes the new path fixture and affected Packleader,
      Emberwright and Gravecaller assertions with no regressions.
    - Boot discovers six ordered skills and exactly twenty rank IDs for Axe
      Master, while the explicit base-skill array stays at 54.
    - The level-10 preview cannot commit or spend points. Level-11 Choose is
      free, removes other cards and reveals the chosen heading above the base
      tree.
    - An isolated Editor run shows the cyan held and returning axes, the
      original Hound and working learned effects without additional animals or a
      separate roster entry.
    - Both campaigns use the same path under their existing eligibility rules.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKG
  - 01M9TW3N9JPP3Q94TD2B0NKDKT
  - 01M9TW3N9JPP3Q94TD2B0NKDM3
  - 01M9TW3N9JPP3Q94TD2B0NKDM4
  - 01M9TW3N9JPP3Q94TD2B0NKDM5
  - 01M9TW3N9JPP3Q94TD2B0NKDM6
  - 01M9TW3N9JPP3Q94TD2B0NKDM7
  - 01M9TW3N9JPP3Q94TD2B0NKDM8
  - 01M9TW3N9JPP3Q94TD2B0NKDM9
  - 01M9TW3N9JPP3Q94TD2B0NKDMA
requires: []
touches:
  - Assets/_Project/Data/Paths/AxeMaster.asset
  - Assets/_Project/Data/Paths/AxeMaster.asset.meta
  - Assets/_Project/Data/Characters/Beastmaster.asset
  - Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs.meta
  - Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
  - Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
  - Assets/_Project/Data/Skills/AxeMaster.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Data/Paths/AxeMaster.asset
  - Assets/_Project/Data/Paths/AxeMaster.asset.meta
  - Assets/_Project/Data/Characters/Beastmaster.asset
  - Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs.meta
  - Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
  - Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
  - Assets/_Project/Data/Skills/AxeMaster.meta
needs: []
needsUserInput: false
preview: Preview and choose Axe Master beside Packleader, learn all six skills
  and fight with cyan-edged returning axes and the original Hound.
covers:
  - FR-1
  - FR-3
  - FR-4
builds:
  - path_preview
  - skill_tree
  - arena
  - path_commitment
  - hero_identity
---

# Enable Axe Master in Beastmaster's second path slot

## Goal
Install the six-skill, twenty-rank specialization for FR-1, FR-3 and FR-4 in both campaigns using existing progression and combat systems.

## Scope
### Blueprint placement
Use the **Soulvail campaign game (`android_game`)** frame inherited through t5 and t14. Play and Continue opens the landscape arena with a safe-area HUD. The star or Pause → View Tree opens the frozen tree. Follow `.amh/blueprint/blueprint.md`.

- **Path preview and choice (`path_preview`)** — Compare Packleader and Axe Master without committing. A level 10 preview is greyed with a level 11 gate. From level 11, Choose commits the selected path for free even with no points or an incomplete base tree. In the existing path area, stack Packleader, Axe Master and disabled Coming soon cards. Each playable card has a name, short description and six icons. Highlight the preview, show its locked skill rows, and keep Choose separate. On confirmation replace the cards with the chosen path heading and rows.
- **Beastmaster skill tree (`skill_tree`)** — Inspect the current build and spend banked points without combat advancing. Keep all nine base nodes accessible and place the confirmed specialization above them. Close returns to the screen that opened the tree. Keep the stone frame, title ribbon, banked count and Close. Axe, Beast and Wild form the base row. Above it, stack path rows by level from 11 up to 20 with one icon per skill and filled or empty rank pips. Reserve a compact lower strip for the selected skill. Other heroes retain their own trees.
- **Campaign arena (`arena`)** — Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.

Provide **A meaningful specialization choice (`path_commitment`)** through one free choice per run after preview, and **Distinct hero and specialization identity (`hero_identity`)** through weapon, companion, movement and effects. In `choose_axe_master`, `owner_campaign_review` and `editor_normal_review`, compare at level 10, confirm from 11, inspect Skill and rank details and resume combat. `editor_full_build` gives Test start (dev) access to the same tree and a fully funded boss encounter. `finish_and_replay` offers a fresh choice on replay.

### Content and integration
- Create `Assets/_Project/Data/Paths/AxeMaster.asset` and metadata using `PathDefinition`, the established stable path ID and localized name/description. Follow `Data/Paths/Packleader.asset`. Preserve existing folder metadata and include `Data/Skills/AxeMaster.meta` if still untracked after the rank tasks.
- Reference `Data/Skills/AxeMaster/` ranks from t23 LongArc (4 at 11), t24 Hurl (4 at 11), t25 Splitter (3 at 14), t26 BattleRhythm (3 at 14), t27 WhirlingAxes (3 at 17) and t28 AxeStorm (3 at 20), in order. Each tier references one rank. Bind t29's `Data/Paths/AxeMasterLook.asset`.
- Change only `_paths[1]` on t5's `Data/Characters/Beastmaster.asset`. Keep slot zero Packleader, slot two null, opening level 11, labels, ownership, base tree, Hound and movement skill. No additional unlock, hero, animal or purchase.
- Use `BootInstaller` path discovery and icon book. Do not duplicate path skills in Boot's explicit `_skills`. Use t14's `Game/Presentation/TreeViewPresenter.cs`, `TreeDetailCard.cs` and TreeView prefab for previews and purchases. Verify t22's `Core/Run/RunSession.cs` and `Core/Combat/AxeMasterCombat.cs` receive authored effects and t29's look reacts to confirmation. Preserve exclusive choice and rank-derived checkpoints.
- Add `AxeMasterPathTests.cs` and metadata for Boot discovery, owner, slots, gates, rank order and kinds, references, free confirmation and look application. Update `PackleaderPathTests.cs` for two selectable cards and only the third disabled. In `EmberwrightTreeTests.cs` and `GravecallerTreeTests.cs`, update the all-skill count from 134 to 154 with an explanation. Preserve the 54-entry Boot base-skill assertions and unrelated checks. Tag the new fixture and affected cases with NUnit category `AxeMasterCatalog`.
- Leave other hero, rank, presentation, persistence and combat changes out. t31 and t32 cover detailed progression and combat.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Use Unity ScriptableObject, PathDefinition, SkillDefinition, PathSpec, ContentId and PathFlow. Integrate Soulvail.Core in pure C# 10 through VContainer 1.19.0, Soulvail.Core RunSession, BootScope, RunScope and DomainEventHub. Reuse Unity Universal Render Pipeline 17.3.0, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, TextMeshPro and Soulvail Palette. Use Soulvail TableLocalizer and LocKey. Preserve Soulvail LocalJsonSaveStore, PlayerProfile v5 and RunSnapshot v8. Use Unity Editor 6000.3.23f1 Play Mode, Unity Game view and Soulvail TestStartPanel for review. Verify with NUnit through Unity Test Framework 1.6.0 and Unity Test Runner. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7 and 5, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7–11 and 15 and `Docs/GameDesign.md` §§5 and 16. Main and landscape are authoritative. “A path and a borrowed branch are mutually exclusive.” Preserve stable IDs and consecutive single-node rank tiers. Use the shipped Beastmaster as baseline.

## Acceptance
Run category and format checks locally. Confirm all twenty ranks appear once in the correct slots. Review preview and confirmed states in the landscape tree, free choice, retained base skills, cyan axes and original Hound. Preserve the owner's saves.

## Hints
Read `Assets/_Project/Game/Composition/BootInstaller.cs` and `Core/Progression/PathFlow.cs`. Reuse `PackleaderPathTests.Boot`, `StartRun` and `Load` with isolated sessions. Use t1's Editor executable for `Unity` or TestRunnerApi with the same category in an open worktree. Verify fresh XML and distinguish baseline failures.

## Report — attempt 1 (2026-12-15T01:59:59.189Z)

- Outcome: done — verified
- Sessions: `01a2775c-c30b-7ec2-a5e1-ce02815c569b` · cost $6.9089 (list price)
- Reported status: done
- Summary: Enabled Axe Master in Beastmaster’s second path slot for Jungle and Sunscar. Boot discovers six ordered skills and 20 unique ranks, with 154 catalog skills and 54 explicit base skills. Verified that level-10 previews cannot commit or spend points, and level-11 confirmation is free, exclusive and reveals the chosen heading above the retained base tree. Isolated Editor playtests in both campaigns confirmed cyan held and returning axes, Long Arc’s hover and the original Hound without additional animals or roster entries. All eight category tests and all 301 regression tests passed. Formatting passed. Owner saves and existing harness changes were preserved.
- Changed files: `Assets/_Project/Data/Paths/AxeMaster.asset`, `Assets/_Project/Data/Paths/AxeMaster.asset.meta`, `Assets/_Project/Data/Characters/Beastmaster.asset`, `Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs`, `Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs`, `Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs.meta`, `Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs`, `Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml -logFile Logs/AxeMasterCatalogEditor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -forgetProjectPath -projectPath . -screen-width 1280 -screen-height 720 -executeMethod Soulvail.Tests.Game.Authoring.AxeMasterPathTests.Review -logFile Logs/AxeCatalogReview.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -forgetProjectPath -projectPath . -screen-width 1280 -screen-height 720 -executeMethod Soulvail.Tests.Game.Authoring.AxeMasterPathTests.Review -logFile Logs/AxeCatalogReviewSunscar2.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "AxeMasterPathTests;PackleaderPathTests;EmberwrightTreeTests;GravecallerTreeTests;TreeScreenTests;TreeViewPresenterTests;AxeViewsTests;PathLookViewTests;ContentValidationTests;AxeMasterLocalisationTests;CampaignProgressionTests;PathFlowTests;AxeMasterLifecycleTests" -testResults Logs/AxeCatalogRegressionFinal.xml -logFile Logs/AxeCatalogRegressionFinal.log`, `git diff --check -- Assets ProjectSettings`
- Tests: 301 passed, 0 failed, 0 skipped
- Commit message: feat(beastmaster): enable Axe Master as the second specialization
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml — The default Unity CLI rejected -batchmode before any edits. With the pinned Unity Editor first on the process PATH, the exact command passed all eight tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml (failed before the change too, 6.3 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs (exit 0, 1.4 s)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Data/Paths/AxeMaster.asset, Assets/_Project/Data/Paths/AxeMaster.asset.meta, Assets/_Project/Data/Characters/Beastmaster.asset, Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs, Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs, Assets/_Project/Tests/Game/Authoring/AxeMasterPathTests.cs.meta, Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs, Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs, Assets/_Project/Data/Skills/AxeMaster.meta)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmb.
- Merged phase/01-scaffold into task/01m9tw3n9jpp3q94td2b0nkdmb for dependency 01M9TW3N9JPP3Q94TD2B0NKDKG.
- Merged phase/02-returning-axes-and-tree into task/01m9tw3n9jpp3q94td2b0nkdmb for dependency 01M9TW3N9JPP3Q94TD2B0NKDKT.
- Context pack: ~10549 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml` failed on the work before this task's change too (`730815d8420b`): not this task's failure.
- Commit `1fa6a7ac0762` on `phase/03-playable-axe-master`: feat(beastmaster): enable Axe Master as the second specialization.
