---
id: 01M9TW3N9JPP3Q94TD2B0NKDMK
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 4
slug: hurl-pooled-visual
title: Render Hurl's travelling and spinning great axe
stage: mobile
acceptance:
  commands:
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Views.HurlViewTests -testResults
        Library/t37-editmode.xml -logFile Library/t37-editor.log'
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Views/HurlView.cs
        Assets/_Project/Game/Views/AxeViews.cs
        Assets/_Project/Game/Composition/RunScope.cs
        Assets/_Project/Tests/Game/Views/HurlViewTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - The oversized great axe is distinct from ordinary and heavy pairs during
      travel, stationary spin and return.
    - Hurl and both ordinary axes can appear together without changing which
      hand props are visible.
    - Repeated casts and interruptions reuse the same bounded resources, leave
      no trails behind and preserve hostile warnings and the Hound's health bar.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDM3
  - 01M9TW3N9JPP3Q94TD2B0NKDMA
requires: []
touches:
  - Assets/_Project/Game/Views/HurlView.cs
  - Assets/_Project/Game/Views/HurlView.cs.meta
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Composition/RunScope.cs
  - Assets/_Project/Tests/Game/Views/HurlViewTests.cs
  - Assets/_Project/Tests/Game/Views/HurlViewTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Views/HurlView.cs
  - Assets/_Project/Game/Views/HurlView.cs.meta
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Composition/RunScope.cs
  - Assets/_Project/Tests/Game/Views/HurlViewTests.cs
  - Assets/_Project/Tests/Game/Views/HurlViewTests.cs.meta
needs: []
needsUserInput: false
preview: Hurl sends one oversized cyan axe towards a group, spins at the turn
  and returns independently of the ordinary pair.
covers:
  - FR-7
  - FR-16
builds:
  - arena
  - boss_encounter
  - battle_feedback
evidence: []
---

# Render Hurl's travelling and spinning great axe

## Goal
Make Hurl's separate attack immediately recognizable in the arena and boss fights for FR-7 and FR-16, with a bounded lifetime independent of Beastmaster's two ordinary axes.

## Scope
Continue the implementation from the previous attempt. Retain its verified behavior and rerun acceptance with the corrected Unity Editor invocation. Avoid unnecessary implementation changes.

Use the read-only Hurl state from `Assets/_Project/Core/Run/RunState.cs`, `Core/Combat/AxeMasterCombat.cs` and the scoped lifecycle in `Core/Run/RunSession.cs` supplied by `01M9TW3N9JPP3Q94TD2B0NKDM3`. Use the cyan path look, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat`, existing `Game/Views/AxeViews.cs` pool and `Game/Composition/RunScope.cs` registration supplied by `01M9TW3N9JPP3Q94TD2B0NKDMA`. The campaign frame comes through that dependency and the campaign home frame task.

On **Soulvail campaign game** (`android_game`) extend the following parts of `.amh/blueprint/blueprint.md`.

- **Campaign arena** (`arena`). Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.
- **Boss encounter** (`boss_encounter`). Recognize protected phases and dodge attacks while exploiting damage windows. Compare the path's reach, returning hits and burst against resistant targets without losing the need to reposition. Retain the arena and skill arc with the boss health band above the fight. Keep hostile ground warnings and phase cues visible through friendly trails. The Hound's health remains readable. Use the existing encounter layouts, including Jungle's Gravemaw at stage 25 and Apex at stage 30.

The player enters from Play, Continue or the Editor Test Start, learns Hurl in the tree and sees it cast automatically or by tapping its HUD circle during waves and bosses. Combat continues through the stage gate or results. Follow `choose_axe_master`, `control_actives` and `editor_full_build`. Contribute to **Readable battle HUD** (`battle_feedback`) by maintaining visibility of health, progress, skill readiness, temporary effects and threats.

- Add a dedicated reusable `HurlView` using the existing axe geometry, cyan edge resources and a short translucent spin trail. Hurl is a single oversized travelling axe. Distinguish travel, sustained rotation at the actual turn and return to the moving hero by size and motion. Match the simulated 10 m open-lane flight, 1.5 s spin, four hit beats and current 2 m or 2.5 m radius where visually indicated. Follow early turns or interruption from the simulation. Do not generate hits, choose targets, infer eligibility or schedule damage from the view.
- Prewarm a bounded dedicated view for the independent Hurl flight through `AxeViews` during run composition. Reuse it across casts. Preserve the ordinary pool size, ID lookup, rendering and hand events. Hurl must never produce an ordinary `AxeThrown` or `AxeCaught`, hide a hand prop, consume a pair slot or alter Splitter counts. Keep previous construction paths usable by existing fixtures.
- Bind the read-only simulation through the existing VContainer registration. Render from the latest state at the existing late view step. Freeze motion, rotation and trail progression during pause. Handle absent session state, end of flight, interruption, clear, transition, arrival, death, run end and disposal without stranded visuals or reactivating stale data. Clear trail vertices before reuse and restore all scale, tint, rotation and emission state.
- Retain bounded cyan #22D3EE effects, visible Hound and player silhouettes, red-orange #FF4A1F warnings, existing Unity Audio encounter cues and camera. Avoid opaque area fills, full-screen flashes, repeated mesh/material creation, per-cast subscriptions and new assets or audio systems.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 + System.Numerics, VContainer 1.19.0 + Soulvail.Core RunSession + RunScope + DomainEventHub, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Work in the Existing single Unity project with Git base branch main. Preserve existing integrations outside this rendering task.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 13–15, and `Docs/GameDesign.md` §§5, 11 and 16. Follow `.amh/rules.md`, `.amh/requirements.final.md` FR-7 and FR-16, `.amh/decisions.md` and `.amh/blueprint/blueprint.md`. Animation never gates a damage frame. Pool views without instantiating during a wave. Keep injected views downstream of simulation. Use block namespaces on MonoBehaviours and include both new `.meta` files.

## Acceptance
Maintain `HurlViewTests` exercising the actual visual resource and deterministic state readings for inactive, outbound, spinning, returning, paused, interrupted and repeated casts. Verify distinct Hurl and ordinary identities, positions, bounded instance count, no hand-event interference and clean trail reuse. Check stage and run teardown with the ordinary pair still present. Run the focused fixture using the exact pinned Editor command in acceptance, preserving the leading PowerShell `&`. Confirm fresh passing NUnit results in `Library/t37-editmode.xml` and run the unchanged whitespace verification. Inspect the effect against terrain, ordinary attacks and hostile warnings in the local Game view when the path is available.

## Hints
See `Assets/_Project/Prefabs/Projectiles/Axe.prefab`, `Game/Views/AxeView.cs`, `Game/Views/PathLookView.cs`, `Tests/Game/Views/AxeViewsTests.cs` and the existing `ReadFlight` wiring. Keep Hurl's visual separate from the fixed ordinary `AxeView[]` and preserve the ordinary prefab count assertions. Use `RunState.HurlFlight` or a constructor-supplied delegate for deterministic fixture input. Reuse the prewarmed model and material references. The rendering code must work with the two declared dependencies alone. The previous attempt reported all 13 focused tests passing. Bare `Unity` selects the standalone CLI on this machine, so invoke the pinned Editor directly without changing PATH or repository tooling.


## Report — attempt 1 (2026-12-15T03:12:36.376Z)

- Outcome: blocked — its plan needs a change: Replace the first acceptance command with exactly: & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log. Preserve the leading PowerShell call operator &. This command exited 0 with all 13 tests passing. The original command also passed with the pinned Editor first on the process-local PATH. Keep the formatting command and implementation scope unchanged.
- Sessions: `01a2779e-a348-7931-82e0-b379b2a7d1cf`, `01a277ae-fbff-7e20-97ba-d169c0185c18` · cost $9.0687 (list price)
- Reported status: blocked
- Summary: Implemented and verified the oversized cyan great axe through travel, stationary spin and return. Hurl coexists with ordinary and heavy pairs without changing hand props. Repeated casts and interruptions reuse one view, clear trails and preserve hostile warnings and Hound health visibility. Jungle and Gravemaw captures confirmed the effect. All 13 focused tests, 136 EditMode regression tests and 25 PlayMode tests passed. Formatting passed. The remaining failure is the harness selecting the standalone Unity CLI instead of the installed Editor. The corrected command passed with fresh NUnit results at 03:12:04 UTC.
- Changed files: `Assets/_Project/Game/Views/HurlView.cs`, `Assets/_Project/Game/Views/HurlView.cs.meta`, `Assets/_Project/Game/Views/AxeViews.cs`, `Assets/_Project/Game/Composition/RunScope.cs`, `Assets/_Project/Tests/Game/Views/HurlViewTests.cs`, `Assets/_Project/Tests/Game/Views/HurlViewTests.cs.meta`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log (reproduced standalone CLI error)`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/HurlView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/HurlViewTests.cs`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "AxeViewsTests;PathLookViewTests;HurlViewTests;AxeMasterLifecycleTests;HurlTests;BeastmasterBodyTests;AxePairTests;SplitterTests;LongArcTests" -testResults Library/t37-regression.xml -logFile Library/t37-regression.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testFilter "FrameOrderTests;PoolingLifecycleTests" -testResults Library/t37-playmode.xml -logFile Library/t37-play.log`, `Unity -batchmode -projectPath . -executeMethod Soulvail.Tests.Game.Views.HurlViewTests.Review (temporary visual and pause diagnostic removed after inspection)`, `git diff --check -- Assets`
- Tests: 13 passed, 0 failed, 0 skipped
- Commit message: feat(views): render Hurl with a pooled spinning great axe
- Blocker: Bare Unity resolves to C:\Users\mazia\AppData\Local\Unity\bin\unity.exe, which rejects -batchmode. The harness must correct its read-only acceptance command to invoke the pinned Editor.
- Verification round 0: failed
  - ✗ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log (exit 2, 5.3 s)
  - – dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/HurlView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/HurlViewTests.cs (skipped, 0.0 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmk.
- Context pack: ~10430 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T03:21:40.706Z)

- Outcome: done — verified
- Sessions: `01a277b2-b81c-7ac2-9962-91e7a4d6a815` · cost $1.8835 (list price)
- Reported status: done
- Summary: Retained the existing pooled Hurl implementation. The oversized cyan great axe is distinct from ordinary and heavy pairs during travel, stationary spin and return. All three axes can appear together without Hurl affecting hand props. Repeated casts and interruptions reuse one view and clear old trails. Reviewed the existing Jungle and boss captures, confirming hostile warnings and Hound health remain readable. The corrected Unity Editor command passed all 13 tests with fresh NUnit results at 03:20:28 UTC. Formatting passed.
- Changed files: `Assets/_Project/Game/Views/HurlView.cs`, `Assets/_Project/Game/Views/HurlView.cs.meta`, `Assets/_Project/Game/Views/AxeViews.cs`, `Assets/_Project/Game/Composition/RunScope.cs`, `Assets/_Project/Tests/Game/Views/HurlViewTests.cs`, `Assets/_Project/Tests/Game/Views/HurlViewTests.cs.meta`
- Commands run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/HurlView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/HurlViewTests.cs`, `git diff --check -- Assets`
- Tests: 13 passed, 0 failed, 0 skipped
- Commit message: feat(views): render Hurl with a pooled spinning great axe
- Verification round 0: passed
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.HurlViewTests -testResults Library/t37-editmode.xml -logFile Library/t37-editor.log (exit 0, 19.0 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Views/HurlView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/HurlViewTests.cs (exit 0, 1.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdmk.
- Context pack: ~12075 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md), over budget; convention files inlined: 0, by path: 18.
- Commit `32bb671494f2` on `phase/04-battle-controls-and-feedback`: feat(views): render Hurl with a pooled spinning great axe.
