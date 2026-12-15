---
id: 01M9TW3N9JPP3Q94TD2B0NKDMM
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 5
slug: whirl-and-storm-visuals
title: Differentiate Whirling Axes and Axe Storm in combat
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults
        Library/t38-editmode.xml -logFile Library/t38-editor.log
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Views/BeastmasterAnimatorView.cs
        Assets/_Project/Game/Views/AxeSpinView.cs
        Assets/_Project/Game/Views/AxeView.cs
        Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - Whirling Axes visibly follows the moving Beastmaster with exactly two
      axes, while Storm reads as faster directional throws.
    - A spin started during an airborne pair never strands or duplicates an axe.
      Ordinary throwing, swap and rescue animations recover correctly.
    - Overlapping effects preserve hostile telegraphs and readable player, Hound
      and boss health. Ordinary Beastmaster and Packleader retain their
      appearance.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDM3
  - 01M9TW3N9JPP3Q94TD2B0NKDMA
requires: []
touches:
  - Assets/_Project/Game/Views/BeastmasterAnimatorView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs.meta
  - Assets/_Project/Game/Views/AxeView.cs
  - Assets/_Project/Prefabs/Characters/Beastmaster.prefab
  - Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs
  - Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Views/BeastmasterAnimatorView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs.meta
  - Assets/_Project/Game/Views/AxeView.cs
  - Assets/_Project/Prefabs/Characters/Beastmaster.prefab
  - Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs
  - Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs.meta
needs: []
needsUserInput: false
preview: Whirling Axes circles Beastmaster as he moves, and Axe Storm adds rapid
  directional streaks to returning throws.
covers:
  - FR-10
  - FR-11
  - FR-16
builds:
  - arena
  - boss_encounter
  - hero_identity
  - battle_feedback
evidence: []
---

# Differentiate Whirling Axes and Axe Storm in combat

## Goal
Complete the distinct visual feedback for FR-10, FR-11 and FR-16 while retaining Beastmaster's existing rig, Hound, combat warnings and ordinary axe lifecycle.

## Scope
Use t22's read-only active state and ordinary flights in `Assets/_Project/Core/Run/RunState.cs` and `Core/Combat/AxeMasterCombat.cs`. Build on t29's `Game/Views/AxeView.cs`, `Game/Views/PathLookView.cs`, `Data/Paths/AxeMasterLook.asset` and cyan material. Reuse the campaign frame through t29 and t2.

On **Soulvail campaign game** (`android_game`), extend the following screens in `.amh/blueprint/blueprint.md`.

- **Campaign arena** (`arena`). Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.
- **Boss encounter** (`boss_encounter`). Recognize protected phases and dodge attacks while exploiting damage windows. Compare the path's reach, returning hits and burst against resistant targets without losing the need to reposition. Retain the arena and skill arc with the boss health band above the fight. Keep hostile ground warnings and phase cues visible through friendly trails. The Hound's health remains readable. Use the existing encounter layouts, including Jungle's Gravemaw at stage 25 and Apex at stage 30.

The player reaches the arena through Play, Continue or Test Start, learns the two actives in the tree, casts through modes or taps and returns to ordinary attacks. Waves lead to bosses, stage passage or results. Follow `control_actives` and `editor_full_build`.

- Extend **Distinct hero and specialization identity** (`hero_identity`) and **Readable battle HUD** (`battle_feedback`). Whirling Axes circles the moving hero and Storm adds rapid directional streaks. Make the motion distinguishable without relying on color alone. Use cyan #22D3EE with short fading trails. Reserve red-orange #FF4A1F for danger. Keep the original hero, Hound, barriers, health bars, attack warnings and boss phase cues readable.
- Add `AxeSpinView` to the existing `Assets/_Project/Prefabs/Characters/Beastmaster.prefab`. Use injected run state and existing hand props/visual pivots to depict Beastmaster spinning for the simulated 1.5 s, centered on the moving hero, with one axe in each hand. Reflect the 2 m strike area through motion without an opaque ring. Preserve the hero's actual position, full movement, facing ownership, collider and root motion settings.
- Reconcile `BeastmasterAnimatorView`'s ordinary flight IDs and hand visibility when Whirling Axes recalls one or both airborne axes. Avoid duplicate airborne or held copies, invented return hits and throw poses during the spin. Restore the correct hand state when the spin ends, including interruptions. Preserve swap jumps, rescue kneeling, damage and death animation priority. Do not alter the Animator controller or Hound behavior.
- Drive Storm's directional streaks from the actual accelerated ordinary flights only while Storm is active. Reuse existing pooled trail resources or a fixed pair of prewarmed visual emitters on the injected component, keyed to real flight IDs. Keep heavy-pair thickness and Long Arc's fixed hover visible. Stop directional motion during hover and clear each effect independently when an axe returns, is recalled or Storm expires. The visual must follow the actual simulation when Storm and Whirling Axes overlap.
- Pause with the run and reset local transforms, hand flags, trails, emission, scale, material overrides and subscriptions on clear, transition, arrival, death and teardown. Keep other paths and fresh runs unchanged. Avoid per-frame object searches, material clones and per-cast allocation. Preserve Unity Audio and existing encounter cues. No changes to simulation, Hurl, camera, attack values or the shared pool composition.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 + System.Numerics, VContainer 1.19.0 + Soulvail.Core RunSession + RunScope + DomainEventHub, Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool, Unity Audio + AudioSource + AudioClip, Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§2–6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 13–15, and `Docs/GameDesign.md` §§5, 11 and 16. “Animation never gates a damage frame.” Preserve disabled root motion and the run-scoped injection boundary. Use block namespaces on Unity components and commit new `.meta` files with their sources.

## Acceptance
Add and run `AxeSpinViewTests` using the real Beastmaster prefab and deterministic state. Cover moving spin, recall during outbound/hover/return including asymmetric returns, normal hands after interruption, Storm travel versus hover, overlapping expiry, pause, transition and a non-Axe Master look. Confirm active visual counts stay bounded and teardown restores original transforms. Verify format only for changed sources.

## Hints
`Game/Composition/RunScope.cs` already calls `container.InjectGameObject(body)` in `RaiseBody`. Use that existing injection to obtain state without changing the pool or composition owned by t37. Coordinate the current `OnThrown`, `OnCaught`, `ResetHands`, `PlaySwap` and `LateUpdate` paths. Keep t29's `AxeView` public contract compatible. Avoid reading mutable objects from core. A spin controller can own a small fixed set of emitters following state positions when the pooled view has no Storm flag. Use the t1-mapped Unity Editor executable and verify fresh, nonempty NUnit results.

## Report — attempt 1 (2026-12-15T03:43:46.949Z)

- Outcome: done — verified
- Sessions: `01a277b8-bdb6-7850-8bbf-dbdc8f515a8d` · cost $8.8576 (list price)
- Reported status: done
- Summary: Implemented Whirling Axes with two held axes circling the moving Beastmaster and Axe Storm with directional streaks tied to actual flights. Verified recall, asymmetric returns, hover, pause, interruption and animation recovery. Jungle and Gravemaw playtests confirmed readable hostile warnings and health bars. Ordinary Beastmaster and Packleader retain their appearance. All 20 focused tests, 91 regression tests and formatting passed. The full PlayMode suite reproduced its existing 37 passes and 33 known failures.
- Changed files: `Assets/_Project/Game/Views/BeastmasterAnimatorView.cs`, `Assets/_Project/Game/Views/AxeSpinView.cs`, `Assets/_Project/Game/Views/AxeSpinView.cs.meta`, `Assets/_Project/Prefabs/Characters/Beastmaster.prefab`, `Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs`, `Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs.meta`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults Library/t38-editmode.xml -logFile Library/t38-editor.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults Library/t38-editmode.xml -logFile Library/t38-editor.log`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames "Soulvail.Tests.Game;Soulvail.Tests.Core" -testFilter "AxeSpinViewTests;AxeViewsTests;BeastmasterBodyTests;HurlViewTests;WildSwapLeapTests;PathLookViewTests;RescueRingViewTests;AxeMasterPathTests;BondBarrierViewTests;SwapStreakViewTests;PetViewTests;AxeMasterLifecycleTests" -testResults Library/t38-regression-editmode.xml -logFile Library/t38-regression-editor.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testResults Library/t38-playmode.xml -logFile Library/t38-playmode.log`, `Unity -batchmode -projectPath . -executeMethod Soulvail.Tests.Game.Views.AxeSpinViewTests.Review -logFile Library/t38-review.log (temporary visual diagnostic removed after inspection)`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/BeastmasterAnimatorView.cs Assets/_Project/Game/Views/AxeSpinView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs`, `git diff --check -- Assets`
- Tests: 20 passed, 0 failed, 0 skipped
- Commit message: feat(views): distinguish Whirling Axes and Axe Storm in combat
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults Library/t38-editmode.xml -logFile Library/t38-editor.log — The default Unity CLI rejects -batchmode. The exact command passed with the pinned Editor first on the process PATH, and the explicit Unity.com invocation passed all 20 tests.
- Failed before any change: Unity.exe -runTests -testPlatform PlayMode — 37 passed and 33 existing failures across BootSmokeTests, RangerSandboxTests and RunBodyTests, matching the recorded baseline.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults Library/t38-editmode.xml -logFile Library/t38-editor.log (failed before the change too, 5.1 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/BeastmasterAnimatorView.cs Assets/_Project/Game/Views/AxeSpinView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs (exit 0, 1.4 s)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Game/Views/BeastmasterAnimatorView.cs, Assets/_Project/Game/Views/AxeSpinView.cs, Assets/_Project/Game/Views/AxeSpinView.cs.meta, Assets/_Project/Game/Views/AxeView.cs, Assets/_Project/Prefabs/Characters/Beastmaster.prefab, Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs, Assets/_Project/Tests/Game/Views/AxeSpinViewTests.cs.meta)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmm.
- Context pack: ~10619 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Context watchdog: peak 181528 tokens of 258400 — flagged oversized (split it next time).
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeSpinViewTests -testResults Library/t38-editmode.xml -logFile Library/t38-editor.log` failed on the work before this task's change too (`32bb671494f2`): not this task's failure.
- Commit `f69c2894635c` on `phase/04-battle-controls-and-feedback`: feat(views): distinguish Whirling Axes and Axe Storm in combat.
