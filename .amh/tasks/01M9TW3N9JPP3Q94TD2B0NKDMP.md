---
id: 01M9TW3N9JPP3Q94TD2B0NKDMP
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 7
slug: verify-axe-visual-lifecycle
title: Verify pooled axe visuals and overlapping encounter cues
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults
        Library/t40-editmode.xml -logFile Library/t40-editmode.log
      timeoutSec: 255
      expectExitCode: 0
    - run: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode
        -assemblyNames Soulvail.Tests.PlayMode -testCategory
        AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile
        Library/t40-playmode.log
      timeoutSec: 285
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs
        Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs
        Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Fresh NUnit results include the new look fixture, integrated visual
      fixture and targeted pooling cases with no new failures.
    - In representative landscape Game views all six skill effects are
      distinguishable, including overlapping Hurl, Storm and Rhythm, without
      obscuring hostile warnings, the Hound or health bars.
    - Repeated casts and interruptions retain bounded instance counts and
      restore clean transforms, materials, trails, hands and status cells.
    - A fresh Packleader run retains its own appearance, and the original local
      save files are restored after review.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
  - 01M9TW3N9JPP3Q94TD2B0NKDMG
  - 01M9TW3N9JPP3Q94TD2B0NKDMK
  - 01M9TW3N9JPP3Q94TD2B0NKDMM
requires: []
touches:
  - Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs
  - Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs.meta
  - Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs
resources:
  - unity:playmode
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs
  - Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs.meta
  - Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs
needs: []
needsUserInput: false
evidence: []
---

# Verify pooled axe visuals and overlapping encounter cues

## Goal
Verify the integrated Axe Master appearance and pooled combat effects in local Unity tests and representative Game views. Cover the visual behavior of FR-6 through FR-12, FR-15, FR-16, FR-19 and FR-22 without introducing new production features.

## Scope
Create focused EditMode and PlayMode fixtures and extend the existing pooling lifecycle fixture. Use these dependency outputs, with paths relative to `Assets/_Project/`.

- t30's `Data/Paths/AxeMaster.asset`, `Data/Characters/Beastmaster.asset` and `Tests/Game/Authoring/AxeMasterPathTests.cs` provide the installed catalog, rank identities and confirmed look.
- t34's `Data/StatusIconBook.asset` and `Game/Presentation/StatusRow.cs` provide Rhythm's count and timer and Storm's independent duration.
- t37's `Game/Views/HurlView.cs`, `Game/Views/AxeViews.cs` and `Game/Composition/RunScope.cs` provide the separate reusable great axe and ordinary pool.
- t38's `Game/Views/AxeSpinView.cs`, `BeastmasterAnimatorView.cs`, `AxeView.cs` and `Prefabs/Characters/Beastmaster.prefab` provide the recalled hand pair and accelerated directional streaks.

Follow the `choose_axe_master`, `finish_and_replay` and `editor_full_build` journeys and the look section of `.amh/blueprint/blueprint.md`. Exercise the actual gameplay appearance, camera, arena, boss cues, HUD and Hound together.

### EditMode

- Build `AxeMasterLookTests` from the real character, path, materials, model and projectile prefab. Establish an unchosen baseline, select Axe Master, observe the cyan held and flying edges and short trail, and compare with Packleader. Check ranked run-start appearance through the existing path restoration interface without replaying the choice flourish. Do not depend on the later checkpoint journey work.
- Drive representative ordinary outbound, asymmetric cover turns, Long Arc hover, return and Splitter heavy-pair readings. Verify the heavier silhouette on both qualifying axes, stationary spinning at the actual turn, correct hand visibility and clean restoration for the next ordinary pair.
- Exercise Hurl beside the ordinary pair, recall from airborne states into Whirling Axes and Storm during ordinary, heavy and hover phases. Check Hurl's independent position and size, Whirling Axes' movement with the hero, Storm's directional streaks and independent expiry. Test both status indicators alongside a debuff. Assert visual states using observable renderers, transforms, trail settings, active counts and status readings.

### PlayMode and local visual review

- Add `AxeMasterVisualTests` and targeted pooling cases to `PoolingLifecycleTests`. Mark the new PlayMode fixture and only the new pooling cases with category `AxeMasterVisualLifecycle`. Verify that repeated launches and casts reuse bounded instances, overlapping effects retain their intended identities and interrupted effects stop on clear, transition, arrival, death and run teardown. Exercise at least one reuse after cleanup. Check trail vertices, tint, scale, rotation, visibility and subscriptions for stale state. Preserve the existing enemy and projectile tests.
- Use actual pause and resume between effect phases. Check that the simulation and its rendered positions do not advance while paused, and that no stale hand, spin, flash or trail persists into the next applicable state. Include ordinary Beastmaster or Packleader after the Axe Master appearance to verify isolation.
- Inspect landscape Game views at phone-scale short and wide safe areas. Exercise a dense wave and a protected boss window, preferably Jungle stage 25 Gravemaw through the existing Test Start. Compare normal pairs, heavy pairs, Long Arc hover, Hurl, moving Whirling Axes and Storm. Confirm readable player and Hound silhouettes, Bond Barrier, Hound health, hostile red-orange ground warnings, boss phase cues, health band and HUD. Record conditions and observations in the TaskReport. Do not use visual snapshots as a substitute for state assertions.
- Use `SaveShelter` for PlayMode and any save-writing Editor review. Restore the pre-test files or their absence and release all test-created objects, scopes, global state and subscriptions on failure as well as success. Use bounded frame waits. Keep performance benchmarking and the full stage-26 checkpoint journey for the later tasks that own them.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel, Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool, Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry, Unity UI (uGUI) 2.0.0, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review, and Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 13–15, and `Docs/GameDesign.md` §§5, 11 and 16. Respect the separation of simulation and rendering and the convention “Views pool everything; no `Instantiate` during a wave.” Inspect cyan player effects against reserved red-orange danger cues. Keep test namespaces aligned with the existing assemblies.

## Acceptance
Run only `AxeMasterLookTests` in EditMode and the new `AxeMasterVisualLifecycle` PlayMode category. Check formatting of the three changed C# files. Require fresh nonempty results with both new PlayMode fixture and pooling cases executed. Record counts, failing names, Console issues and the observed visual review separately. Distinguish any baseline issue in `.amh/progress.md` from regressions.

## Hints
Use `Tests/Game/Views/AxeViewsTests.cs`, `PathLookViewTests.cs`, `HurlViewTests.cs`, `AxeSpinViewTests.cs` and `Tests/PlayMode/Support/SaveShelter.cs` under `Assets/_Project/`. Preserve the existing `[PrebuildSetup]` and `[PostBuildCleanup]` pattern. Keep asset database access in EditMode. Observe the actual Game view with graphics enabled and use the local Editor executable identified in t1. Protect shared save access with the PlayMode resource. Report any unobserved visual condition explicitly.

## Report — attempt 1 (2026-12-15T07:43:00.053Z)

- Outcome: done — verified
- Sessions: `01a27892-f033-7fa0-a890-ae5e4e40de0e` · cost $2.3910 (list price)
- Reported status: done
- Summary: Unity 6000.3.23f1 passed 7 EditMode and 4 PlayMode cases with zero failures or skips. The fixtures verified Axe Master’s cyan edges, Long Arc hover, Splitter’s heavy pair, Hurl’s separate body, Whirling Axes recall, and independent Storm and Rhythm timers. They also verified real Pause and Resume, bounded reuse, cleanup of transforms, trails, flashes and subscriptions, and fresh Packleader appearance. Both original save files matched their pre-test SHA-256 hashes, and SaveShelter was removed. Visual review used offscreen renders of the live Unity camera and HUD at 960×540 for Jungle stage 24 and 1080×480 for Test Start stage 25 Gravemaw. The crowd frames showed the paired silhouettes, the stationary hover, Hurl’s thin pulse rim, the moving Whirling Axes sweep, and separate Storm and Rhythm cells. The boss frames showed the red-orange ground warning, phase cue, health band and Bond Barrier. The Hound and its health bar were readable in the crowd frames. Interactive Game tab review and continuous readability between sampled frames remain unverified. The final Console logs contained existing enemy Animator prewarm warnings and Editor licensing messages. The test runner reported no unexpected gameplay errors. An initial capture attempt crashed the Editor. SaveShelter recovered the original files before the successful captures and final run.
- Changed files: `Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs`, `Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs.meta`, `Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs`, `Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs.meta`, `Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-review.xml -logFile Library/t40-review-final.log -soulvailVisualReview -screen-width 960 -screen-height 540`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs`, `git diff --check`, `git diff --exit-code HEAD -- ProjectSettings`
- Tests: 11 passed, 0 failed, 0 skipped
- Commit message: test: verify Axe Master visuals and pooled effect cleanup
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log — the default PATH selects the Unity management CLI, which rejects -batchmode.
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log — the default PATH selects the Unity management CLI, which rejects -batchmode.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log (failed before the change too, 1.6 s)
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log (failed before the change too, 0.3 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Views/AxeMasterLookTests.cs Assets/_Project/Tests/PlayMode/AxeMasterVisualTests.cs Assets/_Project/Tests/PlayMode/PoolingLifecycleTests.cs (exit 0, 1.6 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmp.
- Context pack: ~10445 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Views.AxeMasterLookTests -testResults Library/t40-editmode.xml -logFile Library/t40-editmode.log` failed on the work before this task's change too (`8fcca06072c8`): not this task's failure.
- `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Soulvail.Tests.PlayMode -testCategory AxeMasterVisualLifecycle -testResults Library/t40-playmode.xml -logFile Library/t40-playmode.log` failed on the work before this task's change too (`8fcca06072c8`): not this task's failure.
- Commit `2e080a261c25` on `phase/04-battle-controls-and-feedback`: test: verify Axe Master visuals and pooled effect cleanup.
