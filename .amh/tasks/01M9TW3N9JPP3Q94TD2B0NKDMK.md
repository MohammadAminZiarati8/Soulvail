---
id: 01M9TW3N9JPP3Q94TD2B0NKDMK
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 4
slug: hurl-pooled-visual
title: Render Hurl's travelling and spinning great axe
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Views.HurlViewTests -testResults
        Library/t37-editmode.xml -logFile Library/t37-editor.log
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
Use t22's read-only Hurl state from `Assets/_Project/Core/Run/RunState.cs`, `Core/Combat/AxeMasterCombat.cs` and the scoped lifecycle in `Core/Run/RunSession.cs`. Use t29's cyan path look, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat`, existing `Game/Views/AxeViews.cs` pool and `Game/Composition/RunScope.cs` registration. The campaign frame comes through t29 and t2.

On **Soulvail campaign game** (`android_game`) extend the following parts of `.amh/blueprint/blueprint.md`.

- **Campaign arena** (`arena`). Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.
- **Boss encounter** (`boss_encounter`). Recognize protected phases and dodge attacks while exploiting damage windows. Compare the path's reach, returning hits and burst against resistant targets without losing the need to reposition. Retain the arena and skill arc with the boss health band above the fight. Keep hostile ground warnings and phase cues visible through friendly trails. The Hound's health remains readable. Use the existing encounter layouts, including Jungle's Gravemaw at stage 25 and Apex at stage 30.

The player enters from Play, Continue or the Editor Test Start, learns Hurl in the tree and sees it cast automatically or by tapping its HUD circle during waves and bosses. Combat continues through the stage gate or results. Follow `choose_axe_master`, `control_actives` and `editor_full_build`. Contribute to **Readable battle HUD** (`battle_feedback`) by maintaining visibility of health, progress, skill readiness, temporary effects and threats.

- Add a dedicated reusable `HurlView` using the existing axe geometry, cyan edge resources and a short translucent spin trail. Hurl is a single oversized travelling axe. Distinguish travel, sustained rotation at the actual turn and return to the moving hero by size and motion. Match the simulated 10 m open-lane flight, 1.5 s spin, four hit beats and current 2 m or 2.5 m radius where visually indicated. Follow early turns or interruption from the simulation. Do not generate hits, choose targets, infer eligibility or schedule damage from the view.
- Prewarm a bounded dedicated view for the independent Hurl flight through `AxeViews` during run composition. Reuse it across casts. Preserve t29's ordinary pool size, ID lookup, rendering and hand events. Hurl must never produce an ordinary `AxeThrown` or `AxeCaught`, hide a hand prop, consume a pair slot or alter Splitter counts. Keep previous construction paths usable by existing fixtures.
- Bind the read-only simulation through the existing VContainer registration. Render from the latest state at the existing late view step. Freeze motion, rotation and trail progression during pause. Handle absent session state, end of flight, interruption, clear, transition, arrival, death, run end and disposal without stranded visuals or reactivating stale data. Clear trail vertices before reuse and restore all scale, tint, rotation and emission state.
- Retain bounded cyan #22D3EE effects, visible Hound and player silhouettes, red-orange #FF4A1F warnings, existing Unity Audio encounter cues and camera. Avoid opaque area fills, full-screen flashes, repeated mesh/material creation, per-cast subscriptions and new assets or audio systems.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 + System.Numerics, VContainer 1.19.0 + Soulvail.Core RunSession + RunScope + DomainEventHub, Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool, Unity ScriptableObject, Unity Audio + AudioSource + AudioClip, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 13–15, and `Docs/GameDesign.md` §§5, 11 and 16. “Animation never gates a damage frame.” “Views pool everything; no `Instantiate` during a wave.” Keep injected views downstream of simulation. Use block namespaces on MonoBehaviours and include both new `.meta` files.

## Acceptance
Add `HurlViewTests` exercising the actual visual resource and deterministic state readings for inactive, outbound, spinning, returning, paused, interrupted and repeated casts. Verify distinct Hurl and ordinary identities, positions, bounded instance count, no hand-event interference and clean trail reuse. Check stage and run teardown with the ordinary pair still present. Run the focused fixture and whitespace verification. Inspect the effect against terrain, ordinary attacks and hostile warnings in the local Game view when the path is available.

## Hints
See `Assets/_Project/Prefabs/Projectiles/Axe.prefab`, `Game/Views/AxeView.cs`, `Game/Views/PathLookView.cs`, `Tests/Game/Views/AxeViewsTests.cs` and t29's existing `ReadFlight` wiring. Keep Hurl's visual separate from the fixed ordinary `AxeView[]` and preserve the ordinary prefab count assertions. Use the t22 read contract or a constructor-supplied delegate for deterministic fixture input. Reuse the prewarmed model and material references. The rendering code must work with t22 and t29 alone, without requiring t30 or t38. Use the mapped local Editor binary and check fresh NUnit output.
