---
id: 01M9TW3N9JPP3Q94TD2B0NKDMG
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 1
slug: rhythm-storm-status-display
title: Display Battle Rhythm and Axe Storm on the status row
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.StatusRowTests -testResults
        Library/t34-editmode.xml -logFile Library/t34-editor.log
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/StatusRow.cs
        Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - Rhythm's count and remaining time are distinguishable at phone scale while
      Storm and a debuff are present.
    - Refreshing Rhythm restores its countdown without duplicating a cell.
      Removing either buff leaves the other's display accurate.
    - After warm-up, unchanged status frames produce no recurring managed text
      allocations.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKD
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9TW3N9JPP3Q94TD2B0NKDM3
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/StatusIconBook.asset
  - Assets/_Project/Game/Presentation/StatusRow.cs
  - Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/StatusIconBook.asset
  - Assets/_Project/Game/Presentation/StatusRow.cs
  - Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs
needs: []
needsUserInput: false
preview: Battle Rhythm shows its stack count and countdown beside health, while
  Axe Storm displays its own remaining duration.
covers:
  - FR-9
  - FR-11
  - FR-15
builds:
  - battle_hud
  - battle_feedback
evidence: []
---

# Display Battle Rhythm and Axe Storm on the status row

## Goal
Make FR-9, FR-11 and FR-15 readable at a glance by extending the existing pooled status row with accurate, independently expiring Battle Rhythm and Axe Storm indicators.

## Scope
Use the run HUD reached through t2's campaign frame in `Assets/_Project/Game/Presentation/MenuPresenter.cs`, t4's English and Pseudo status vocabulary, t15's `Assets/_Project/Art/UI/Icons/Icon_BattleRhythm.png` and `Icon_AxeStorm.png`, and t22's status identities and read-only state in `Assets/_Project/Core/Run/RunState.cs` and `Assets/_Project/Core/Combat/AxeMasterCombat.cs`.

On **Soulvail campaign game** (`android_game`), extend **Battle HUD and skill arc** (`battle_hud`). Read readiness and progress while moving. Tap an available skill to cast, or hold once to switch Auto or Manual. Hurl targets a group, Whirling Axes travels with Beastmaster and Axe Storm accelerates returning throws.

XP spans the top. Level star, available points, HP and status timers sit left, with stage, wave and Pause right. Circle actives above and left of Wild Swap, including Pounce. Show locks and levels, cooldown sweeps, ready glow and A badges. Passives sit below and right. Rhythm has a count and timer, Storm a timer.

The row accompanies the Campaign arena and Boss encounter entered from Play or Continue. On `control_actives` the player pauses during a timed effect, inspects Skills and the tree, resumes and sees the same remaining time. On `checkpoint_return` the next arena begins free of inherited temporary effects.

- Complete **Readable battle HUD** (`battle_feedback`). Health, protection, XP, skill readiness, temporary effects and dangerous attacks remain distinguishable during crowded encounters.
- Append the two actual status IDs and sprite references to the parallel arrays in `StatusIconBook.asset`. Preserve all existing mappings and the fallback. Keep each active effect in one non-interactive slot with its own icon, cyan buff rim, radial sweep and legible remaining time. Show Rhythm's stack number even at one stack. Separate its count from its timer using placement and numeric treatment. Storm needs only the timer. Use t4's localized text wherever a label or unit is required.
- Read remaining time, duration and stack count from the simulation. Reflect Rhythm's 3 s refresh on every credited kill, including at the 3/4/5 caps, and Storm's 6 or 8 s duration. Freeze with the simulated clock. Retire only the expired indicator, preserving other statuses and their order. Clear hidden cells, cached numbers, overrides, tint and stale sweeps when a slot is reused or the session disappears.
- Preserve the existing eight-slot capacity, refusal warning, poison treatment and ordinary single-stack behavior. Reuse the prebuilt cells and update displayed text only when the represented value changes. Keep the existing safe-area layout and avoid per-frame text or object allocations. No changes to kill attribution, buff timing, attack speed or the skill arc.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, VContainer 1.19.0 + Soulvail.Core RunSession, Unity ScriptableObject, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette, Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md` §6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7, 10 and 13–15, and `Docs/GameDesign.md` §§5 and 16. Follow `.amh/blueprint/blueprint.md` for the landscape layout. The HUD convention is “Buffs and debuffs on the player as icons beside the HP bar, each with its timer or stack count.” FR-15 calls for both readings on Rhythm. Keep core decisions in core and run state read-only to the view.

## Acceptance
Extend `StatusRowTests` against the real `Assets/_Project/Prefabs/UI/Hud.prefab` and icon book. Cover both new sprites, one through five stacks, refresh at cap, timer boundaries, simultaneous effects expiring in either order, paused redraw, removal, compaction and poison/ordinary cell reuse. Keep existing rim and sweep tests passing. Run this fixture and the targeted format check. Confirm the results file is fresh and contains executed tests.

## Hints
`StatusRow.Update` already walks `StatusCount` and `StatusAt`, and `Draw` currently suppresses all single counts. Limit the exception to Rhythm. Inspect `Assets/_Project/Core/Combat/StatusEntry.cs` and `StatusBoard.cs` for `Remaining`, `Duration`, `Fraction`, refresh and compaction. Preserve `HudLayout.StatusSizeDp`, `StatusGapDp` and HP alignment. Use cached TMP numeric formatting. Reuse the t4 localization assets read-only. This task can exercise its display through real status entries before the path is installed. Use the local Unity Editor binary mapped in t1 for the acceptance command.

## Report — attempt 1 (2026-12-15T03:54:36.736Z)

- Outcome: done — verified
- Sessions: `01a277cc-f935-70a2-856f-1b51e09cbab4` · cost $3.6542 (list price)
- Reported status: done
- Summary: Added Battle Rhythm and Axe Storm to the pooled status row. Phone-scale Unity renders confirmed that Rhythm’s stack count and countdown remain distinct alongside Storm and poison. Refreshing Rhythm at every stack cap restores its timer without duplicating a cell. Either buff can expire independently. All 94 EditMode tests passed, including 15 focused tests, with fresh NUnit results. Formatting passed and 1,000 unchanged redraws produced no managed allocations after warm-up.
- Changed files: `Assets/_Project/Data/StatusIconBook.asset`, `Assets/_Project/Game/Presentation/StatusRow.cs`, `Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.StatusRowTests -testResults Library/t34-editmode.xml -logFile Library/t34-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/StatusRow.cs Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "Soulvail.Tests.Game.Presentation.StatusRowTests;Soulvail.Tests.Game.Presentation.HudLayoutTests;Soulvail.Tests.Game.Views.CobraBodyTests.StatusRow_PoisonIconIsVioletDrop;Soulvail.Tests.Core.Combat.StatusBoardTests;Soulvail.Tests.Core.Combat.BattleRhythmTests;Soulvail.Tests.Core.Effects.AxeStormTests" -testResults Library/t34-regression-editmode.xml -logFile Library/t34-regression-editor.log`, `git diff --check -- Assets`
- Tests: 94 passed, 0 failed, 0 skipped
- Commit message: feat(hud): show Battle Rhythm stacks and Axe Storm timers
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.StatusRowTests -testResults Library/t34-editmode.xml -logFile Library/t34-editor.log — The default Unity CLI rejects -batchmode. The same command passed with Unity Editor 6000.3.23f1 first on the process-local PATH.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.StatusRowTests -testResults Library/t34-editmode.xml -logFile Library/t34-editor.log (failed before the change too, 4.1 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Presentation/StatusRow.cs Assets/_Project/Tests/Game/Presentation/StatusRowTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmg.
- Context pack: ~10165 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.StatusRowTests -testResults Library/t34-editmode.xml -logFile Library/t34-editor.log` failed on the work before this task's change too (`f69c2894635c`): not this task's failure.
- Commit `fa4e7c9d059a` on `phase/04-battle-controls-and-feedback`: feat(hud): show Battle Rhythm stacks and Axe Storm timers.
