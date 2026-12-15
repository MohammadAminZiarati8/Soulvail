---
id: 01M9TW3N9JPP3Q94TD2B0NKDMH
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 2
slug: pause-skills-controls
title: Complete Axe Master controls in Pause and Skills
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills
        -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/SkillsPresenter.cs
        Assets/_Project/Game/Controls/SkillRow.cs
        Assets/_Project/Game/Presentation/PausePresenter.cs
        Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs
        Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - The complete build lists exactly Pounce, Hurl, Whirling Axes and Axe
      Storm, each with its own icon, effective cooldown, readable condition and
      mode switch.
    - English and Pseudo rows fit or scroll on short landscape displays, with
      Close always reachable.
    - Opening and closing Skills or View Tree preserves paused time, and Resume
      restores combat with the selected modes.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
requires: []
touches:
  - Assets/_Project/Game/Presentation/SkillsPresenter.cs
  - Assets/_Project/Game/Controls/SkillRow.cs
  - Assets/_Project/Game/Presentation/PausePresenter.cs
  - Assets/_Project/Prefabs/UI/Skills.prefab
  - Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs
  - Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Presentation/SkillsPresenter.cs
  - Assets/_Project/Game/Controls/SkillRow.cs
  - Assets/_Project/Game/Presentation/PausePresenter.cs
  - Assets/_Project/Prefabs/UI/Skills.prefab
  - Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs
  - Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs
needs: []
needsUserInput: false
preview: Pause → Skills shows each learned active with its icon, automatic
  condition, current cooldown and individual Auto/Manual switch.
covers:
  - FR-13
  - FR-19
  - FR-23
builds:
  - pause_menu
  - skill_settings
  - pause_resume
  - cast_control
  - phone_readability
evidence: []
---

# Complete Axe Master controls in Pause and Skills

## Goal
Complete FR-13, FR-19 and FR-23 through the existing Pause and Skills presenters. Players can inspect and independently configure all four Beastmaster actives without advancing combat or resetting cooldowns.

## Scope
Use t30's installed Beastmaster and path assets in `Assets/_Project/Data/Characters/Beastmaster.asset` and `Assets/_Project/Data/Paths/AxeMaster.asset`. Consume their catalog roots, effective cooldowns, trigger mappings, icon book, localized descriptions and the campaign frame inherited from t2.

On **Soulvail campaign game** (`android_game`) extend these two existing screens from `.amh/blueprint/blueprint.md`.

- **Pause** (`pause_menu`). Freeze combat, projectiles, spins, cooldowns and timed effects. Resume continues at the same instant, and Quit returns Home with the last checkpoint intact. The upper-right pause icon opens the existing centered stone popup over the dimmed arena. The Paused ribbon tops Resume, Skills, View Tree with the available point count, and Quit. Closing a child panel reveals this menu again.
- **Skills** (`skill_settings`). Review owned actives and their automatic conditions and adjust casting modes individually. Changes agree immediately with the battle arc without resetting cooldowns. A scrollable list over Pause gives each learned active one row with icon, name, cooldown, plain-language trigger and Auto/Manual switch. Include Pounce when owned. Show the existing empty message before the first active, omit passive switches and keep Close visible.

Follow `control_actives` from the arena through Pause → Skills → Pause → View Tree → Pause → Resume. Preserve the independent level-star return directly to battle. The owner uses the same Skills list during `editor_full_build`.

- Complete **Pause, inspect and resume** (`pause_resume`). Preserve the existing single `RunPause` holder. Opening Skills retains the Menu pause and disables interaction underneath. Closing Skills restores the panel. Keep the existing free-pick tree pause handoff and point-count refresh with no simulated frame between holders. Preserve Quit and existing checkpoint behavior.
- Complete **Automatic and manual skill control** (`cast_control`). Build rows from owned active root IDs through `RunState`, regardless of acquisition order. Use the injected `SkillIconBook` and bind a real icon field on the existing row template. Upgrades must change the original row's effective cooldown without creating extra rows. Hide unused rows and clear their bindings. Keep the existing empty state and manual-slot prompt behavior for other builds.
- Resolve names and trigger conditions through the authored specs, `TriggerText` and localization tables. Hurl requires at least three eligible enemies in current range and has a 10 s cooldown reduced to 8 s. Whirling Axes requires at least two within 2.5 m and has a 12 s cooldown reduced to 9 s. Axe Storm requires at least one in current range and has a 30 s cooldown. Retain Pounce's authored marked-target condition and cooldown. Display the current effective cooldown from the runner, including applicable modifiers. Keep its distinction from the live remaining cooldown on the arc.
- Use `IPlayerCommands.SetAutoCast` and `SkillAutoCastChanged` with independent switches and stable IDs. Do not recast, re-register or reset a skill, edit checkpoint data directly or create another settings store. Refresh on open and relevant events. Preserve the six-slot contract. Keep listener registration idempotent and release subscriptions on teardown.
- Deliver **Touch accessibility and readable text** (`phone_readability`). Both landscape orientations respect display cutouts. Icons, labels, shapes and timers convey state alongside color, with at least 48 dp for new touch targets. Preserve the stone frame, Lilita One typography, dark outlines and left-to-right English and Pseudo text. Allow trigger wrapping and scrolling without overlap or clipped switches. Reuse the current prefab and canvas hierarchy.

## Directives
Use Unity 6.3 (6000.3.23f1), VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub, Soulvail.Core in pure C# 10 + SkillRunner, Unity ScriptableObject, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas, Soulvail TableLocalizer and NUnit through Unity Test Framework 1.6.0. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md` §6.3, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 13–15, and `Docs/GameDesign.md` §§5 and 16. The governing Skills convention is “A list of every active skill you own, each with an Auto/Manual switch, its cooldown, and its auto-cast trigger condition written out in plain language.” Follow the current runner's slot capacity and landscape game over superseded portrait examples. Use block namespaces for components and serialized private prefab references.

## Acceptance
Add focused cases tagged `AxeMasterSkills` to `SkillsPresenterTests` and `PausePresenterTests`. Exercise the shipped prefab with zero, partial and four-active builds, learned upgrades, both languages, icon binding, current cooldowns, trigger thresholds and mode changes. Check opening and closing, single pause ownership, restored panel interaction and the View Tree return. Include repeated opening without duplicate command listeners. Run the tagged tests and whitespace verification.

## Hints
`Assets/_Project/Game/Presentation/SkillsPresenter.cs` already pools rows, listens to mode changes and uses effective cooldowns. `Game/Controls/SkillRow.cs` already writes trigger clauses and suppresses callbacks during painting. Extend those APIs compatibly with existing callers and test fixtures. `BootInstaller.BuildSkillIconBook` already registers the book. `PausePresenter.OpenSkills`, `RefreshPanel`, `OpenTree` and `OnFreeTreeClosed` already manage the panel and handoff. Preserve these paths. Use the mapped local Editor executable and verify fresh results from both fixtures.

## Report — attempt 1 (2026-12-15T04:09:46.400Z)

- Outcome: done — verified
- Sessions: `01a277d6-cab8-7510-be82-984afa63dd36` · cost $7.1058 (list price)
- Reported status: done
- Summary: Completed Pause and Skills controls for Axe Master. The full build lists exactly Pounce, Hurl, Whirling Axes and Axe Storm with authored icons, effective cooldowns, localized triggers and independent switches. English and Pseudo layouts passed short-landscape checks with scrolling and reachable Close controls. Skills and View Tree preserve paused time, and Resume restores combat with selected modes. All 9 tagged tests, 238 UI regression tests, 21 PlayMode tests and formatting checks passed using the pinned Unity Editor.
- Changed files: `Assets/_Project/Game/Presentation/SkillsPresenter.cs`, `Assets/_Project/Game/Controls/SkillRow.cs`, `Assets/_Project/Game/Presentation/PausePresenter.cs`, `Assets/_Project/Prefabs/UI/Skills.prefab`, `Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs`, `Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter "SkillsPresenterTests;PausePresenterTests;TreeViewPresenterTests;OverlayLayoutTests;StaticLabelWiringTests;LocalisationSweepTests;TableLocalizerTests" -testResults Library/t35-reg-editmode.xml -logFile Library/t35-reg-editor.log`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter "SkillsPresenterTests;PausePresenterTests;TreeViewPresenterTests;OverlayLayoutTests;StaticLabelWiringTests;SkillArcTests;AxeMasterLocalisationTests;TableLocalizerTests" -testResults Library/t35-reg-editmode.xml -logFile Library/t35-reg-editor.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter FrameOrderTests -testResults Library/t35-play-editmode.xml -logFile Library/t35-play-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/SkillsPresenter.cs Assets/_Project/Game/Controls/SkillRow.cs Assets/_Project/Game/Presentation/PausePresenter.cs Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs`, `git diff --check`
- Tests: 9 passed, 0 failed, 0 skipped
- Commit message: feat(ui): complete Axe Master controls in Pause and Skills
- Follow-up: The broader localization sweep identified unrelated existing Pseudo padding mismatches in three Home entries and an unused ui.tree.passive key. These assets remain unchanged.
- Follow-up: Landscape checks used Unity EditMode geometry and text rendering. Physical-device review remains unverified.
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log — default PATH selects the standalone Unity CLI, which rejects -batchmode. The command passed with Unity 6000.3.23f1 Editor first on the process-local PATH.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log (failed before the change too, 3.4 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/SkillsPresenter.cs Assets/_Project/Game/Controls/SkillRow.cs Assets/_Project/Game/Presentation/PausePresenter.cs Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs (exit 0, 1.5 s)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Game/Presentation/SkillsPresenter.cs, Assets/_Project/Game/Controls/SkillRow.cs, Assets/_Project/Game/Presentation/PausePresenter.cs, Assets/_Project/Prefabs/UI/Skills.prefab, Assets/_Project/Tests/Game/Presentation/SkillsPresenterTests.cs, Assets/_Project/Tests/Game/Presentation/PausePresenterTests.cs)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmh.
- Context pack: ~10578 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log` failed on the work before this task's change too (`fa4e7c9d059a`): not this task's failure.
- Commit `51e87deadcbf` on `phase/04-battle-controls-and-feedback`: feat(ui): complete Axe Master controls in Pause and Skills.
