---
id: 01M9TW3N9JPP3Q94TD2B0NKDKE
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 2
slug: editor-review-entry
title: Connect Boot and Test Start to the selected campaign
stage: desktop
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode TestStartPanelTests
      timeoutSec: 490
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/TestStartPanel.cs
        Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Opening Boot in Unity Editor reaches the ordinary landscape Play tab with
      the small development panel in the upper left.
    - The panel initially reflects the selected eligible campaign, retains
      explicit overrides and leaves ordinary pointer, WASD and Space controls
      intact.
    - No accelerated-start behavior is exposed in a non-development build and no
      separate save or unlock mechanism was introduced.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Game/Presentation/TestStartPanel.cs
  - Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs
  - Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Game/Presentation/TestStartPanel.cs
  - Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs
  - Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs.meta
needs: []
needsUserInput: false
preview: In Unity Editor, Test start (dev) opens on the selected campaign and
  lets you choose a stage for the selected hero.
covers:
  - FR-21
  - FR-20
builds:
  - unity_review
  - editor_boot
  - test_start
  - owner_review
---

# Connect Boot and Test Start to the selected campaign

## Goal
Make the existing development panel start from the eligible hero and campaign selected in Menu while preserving explicit development overrides and ordinary run behavior for FR-21 and FR-20.

## Scope
Use t1's `.amh/context/repo-map.md`, updated `CLAUDE.md`, local baseline and `Tools/UnityChecks.cs` to preserve the established Boot, Menu and Run composition.

### Unity Editor playtest (`unity_review`)
Open the existing project and Boot scene, then press Play in Unity Editor.

Unity's Play controls surround the landscape Game view. The existing Test start (dev) panel appears at the upper left of Menu. Ordinary play and accelerated starts share the campaign screens, local profile, checkpoints and rewards. Use the game's Home and Quit controls between attempts or stop Play mode to leave the session.

### Boot in Unity Editor (`editor_boot`)
Enter the actual local game for development review and use the same menu, hero eligibility, campaign and progression as the player.

Open Assets/_Project/Scenes/Boot.unity and press Play. The landscape Game view proceeds to the ordinary Play tab. Use the existing pointer controls, WASD movement and Space movement skill during review.

### Test start (dev) (`test_start`)
Review the selected Beastmaster at a chosen campaign stage with prior XP and all earned points banked. Stage 25 in either campaign supplies level 30 and 29 points for the complete build.

Keep the small existing English panel at the upper left of Menu. Place arrows occupy the first row, stage controls step by one or five on the second, and Start sits below. It enters the ordinary run and uses the same local save and rewards.

### Playable development review (`owner_review`)
The owner can evaluate the same game through ordinary progression or the existing accelerated campaign start in Unity Editor.

Preserve `editor_normal_review` from Boot through Heroes, Places and Play to Campaign arena. Preserve `editor_full_build` from Boot through Heroes and Test start (dev) into the ordinary run, where the tree, boss encounter, Skills, stage passage, Pause and Continue are reached through normal gameplay.

In `TestStartPanel`, initialize the development place from the valid `MenuPresenter.SelectedMode` after the menu has resolved its profile picks. Handle injection before the first draw. Track a real selection change while the initial choice is still following Menu. Preserve an explicit development place selection across GUI repaint, stage edits and repeated draws. Keep the existing place cycling and stage controls, including their mode-specific bounds. Start with the current `SelectedCharacter`, respecting Menu's ownership fallback. Guard an unresolved selection and repeated starts. Keep the existing development-only switch and release-build exclusion.

Continue to use `TestStart.At`, captured random state, `PendingRun.Resume` and `SceneLoader.Run`. Do not add a separate progression model, synthetic unlock, save slot, reward policy, scene or retail control. Keep the existing English development-tool labels.

Add `TestStartPanelTests` and its Unity metadata. Exercise a non-first selected campaign, late initialization, an explicit place override, stage clamping and stepping, changes to the picked eligible hero, disabled panel behavior and the single-start guard. Verify the snapshot submitted for stage 25 in both authored campaigns using isolated stores and a recording loader.

## Directives
Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel. Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format.

Use Soulvail.Core in pure C# 10, VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub, Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers, Unity UI (uGUI) 2.0.0 alongside the existing development IMGUI panel, and Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8. Retain the game's Soulvail TableLocalizer and Unity Audio. Verify with NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Use `.amh/blueprint/blueprint.md` and `.amh/decisions.md` for the landscape review route. Preserve the block namespace of the scene-referenced MonoBehaviour. Use injected collaborators and the existing pure Core progression calculation. Keep the development panel's existing English-only exception isolated from player-facing screens.

## Acceptance
The focused EditMode fixture demonstrates that initialization follows the resolved campaign, deliberate overrides survive repaint, the correct eligible hero reaches the snapshot and only one load is requested. Both stage-25 snapshots contain level 30, 29 unspent points and no purchased nodes. Format only the changed scripts. Inspect Boot in the landscape Game view and confirm the panel and ordinary Play entry coexist.

## Hints
Read `Assets/_Project/Game/Presentation/TestStartPanel.cs`, `Assets/_Project/Game/Presentation/MenuPresenter.cs`, `Assets/_Project/Core/Save/TestStart.cs`, `Assets/_Project/Tests/Core/Save/TestStartTests.cs` and `Assets/_Project/Tests/Game/Presentation/HomeScreenTests.cs`. `_modeIndex` currently defaults to zero. `SelectedMode` and `SelectedCharacter` are assigned in `MenuPresenter.Draw`, so `Construct` alone may be too early. Keep the existing development catalog options and avoid hardcoded campaign indexes. Exercise extracted private selection logic through the project's existing test patterns without exposing a production cheat API.

## Report — attempt 1 (2026-12-14T20:27:15.679Z)

- Outcome: interrupted — paused by the budget during the session (limit hit: ChatGPT usage limit reached)
- Sessions: `01a2763a-bb5b-7401-85ab-b70901a03ee7` · cost $0.4493 (list price)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdke.
- Context pack: ~10435 tokens (trimmed: progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 2 (2026-12-14T20:43:47.686Z)

- Outcome: done — verified
- Sessions: `01a2763d-6101-78a2-b3c9-b0724e4b8e10` · cost $4.9217 (list price)
- Reported status: done
- Summary: Test Start now follows Menu’s eligible campaign and hero, preserves explicit place overrides, clamps stages, and prevents duplicate starts. Both campaigns deliver level 30 with 29 unspent points and no purchased nodes at stage 25. Verified Boot reaches the ordinary landscape Play tab with the readable development panel at upper left. All 8 focused tests, 187 integration tests, the Boot smoke test, and formatting checks passed. Pointer, WASD and Space bindings remain unchanged, though keyboard controls were not manually exercised. Release exclusion and existing save, unlock and reward behavior remain intact.
- Changed files: `Assets/_Project/Game/Presentation/TestStartPanel.cs`, `Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs`, `Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs.meta`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode TestStartPanelTests`, `dotnet run --file Tools/UnityChecks.cs -- EditMode TestStartPanelTests TestStartTests CampaignProgressionTests SunscarTests HomeScreenTests InputAdapterTests FloatingStickTests`, `Unity.exe -batchmode -runTests -testPlatform PlayMode -testFilter BootSmokeTests.Boot_ReachesMenu_WithinFiveSeconds`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TestStartPanel.cs Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs`, `git diff --check -- Assets`
- Tests: 8 passed, 0 failed, 0 skipped
- Commit message: fix(menu): follow eligible campaign picks in development test start
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode TestStartPanelTests (exit 0, 20.1 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/TestStartPanel.cs Assets/_Project/Tests/Game/Presentation/TestStartPanelTests.cs (exit 0, 1.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdke.
- Handed over from ChatGPT 10 to ChatGPT 12 at 2026-12-14T20:27:42.329Z: budget (ChatGPT 10): limit hit: ChatGPT usage limit reached; paused until 2026-12-14T22:58:38.000Z.
- A fresh session: the session belongs to ChatGPT 10; the task continues on ChatGPT 12.
- Context pack: ~11149 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.
- Commit `642c5db07a9f` on `phase/01-scaffold`: fix(menu): follow eligible campaign picks in development test start.
- Rebased task/01m9tw3n9jpp3q94td2b0nkdke onto phase/01-scaffold (phase/01-scaffold moved while the task ran).
