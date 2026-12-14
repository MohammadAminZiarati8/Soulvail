---
id: 01M9TW3N9JPP3Q94TD2B0NKDMX
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 5
slug: profile-maximum-rank-combat
title: Profile repeated maximum-rank casts and transitions
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testFilter AxeMasterAllocationTests -testResults
        Logs/AxeMasterAllocationTests.xml -logFile
        Logs/AxeMasterAllocationTests.log
      timeoutSec: 240
      expectExitCode: 0
    - run: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode
        -testFilter AxeMasterPoolStressTests -testResults
        Logs/AxeMasterPoolStressTests.xml -logFile
        Logs/AxeMasterPoolStressTests.log
      timeoutSec: 330
      expectExitCode: 0
  checks:
    - Both filtered runs discover and execute their intended workloads with no
      new failures, unexpected errors or unsheltered saves.
    - The TaskReport includes measured Editor frame-time observations,
      allocation results and warm, peak and post-cleanup counts across several
      cycles.
    - No per-cycle growth remains in axe views, trails, temporary modifiers,
      timers or status cells, and repeated casts retain responsive movement and
      HUD updates.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMR
  - 01M9TW3N9JPP3Q94TD2B0NKDMW
requires: []
touches:
  - Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs.meta
resources:
  - unity:playmode
  - unity:saves
  - unity:profiler
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs.meta
needs: []
needsUserInput: false
evidence: []
---

# Profile repeated maximum-rank casts and transitions

## Goal
Verify the release's performance and reliability requirements against t41's stage and restore lifecycle and t45's calibrated combat. Establish that repeated maximum-rank attacks and stage changes remain responsive and bounded.

## Scope
Add one Core EditMode fixture and one PlayMode fixture with their `.meta` files. Keep production code, performance settings, packages and campaign content unchanged. Use local diagnostics only.

### AxeMasterAllocationTests
Construct and warm a representative combat session with the fully learned axe parameters, eligible enemies and reusable snapshots, intents, events and buffers. Use the existing `AllocationAssert.None` helper for repeated steady-state combat ticks. Exercise paired throws, Long Arc interception and hover, heavy hits, Hurl flight and spin, Whirling Axes, Rhythm refresh and Storm expiry. Ensure the measured workload continues to perform attacks and resolve targets throughout the sample. Prepare delegates, identifiers and fixtures outside the measured body. Keep unavoidable setup, authored asset conversion, snapshots and final reward allocations outside the steady-state assertion. Check that the hot path remains allocation-free without suppressing actual gameplay.

### AxeMasterPoolStressTests
Apply both SaveShelter fixture attributes. Warm the real views and status cells, then exercise several repeated activation and expiry cycles under a dense encounter. Include interrupted ordinary flight, early turns, Hurl, moving spins, simultaneous Storm and Rhythm, a disappeared target, successive room changes and run disposal. Observe active and inactive pool counts, view identities and trail clearing, remaining timers, owned status modifiers and hand visibility before, during and after each cycle. Compare steady-state counts after warm-up with later equal workloads. Assert the ordinary pair stays bounded, a single Hurl stays independent, no extra spin or status instances accumulate, expired contributions disappear and room changes have no delayed hits or lingering visual work. Use the actual implementation's capacities and legal cooldowns. Check both cleanup and reuse.

### Local profiling
Capture a focused Unity Profiler comparison in the Editor with equivalent baseline and full-build workloads. Inspect CPU frame time, GC.Alloc, simulation, view and HUD activity across repeated casts and transitions. Use Unity Console diagnostics to check repeated exceptions, pool exhaustion and lifecycle failures. Record the workload, sample length, observed frame-time distribution, allocation evidence, peak/live counts and post-cleanup counts in the TaskReport. Distinguish Editor overhead, intentional one-time setup and transition work from steady-state regressions. Preserve existing performance settings and avoid claiming Android hardware certification.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0 with the Soulvail AxeViews object pool, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler with Unity Console, UnityEngine.Debug and Soulvail AllocationAssert. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§12, 14 and 15, and `Docs/GameDesign.md` §§5, 11 and 16. Honor the existing rule “no allocations in `Tick` paths (`AllocationAssert.None`, never raw `GC` probes).” Preserve main-only development. Use the existing assembly boundaries and fixture-level save isolation.

## Acceptance
Run the two focused fixtures locally, each with a fresh result file. Confirm zero measured steady-state Core allocations, meaningful hit/cast activity, bounded object and modifier counts, complete cleanup on interruption and no unexpected Console errors. Review the profiler data for accumulating work or visible stalls during dense combat. Report reproducible defects with the triggering action and observed counters. Do not convert an unexecuted profile capture into a passing result.

## Hints
Read t41's `Assets/_Project/Core/Run/RunSession.cs`, `Core/Combat/AxeMasterCombat.cs`, `Game/Views/AxeViews.cs`, `HurlView.cs` and `AxeSpinView.cs`. Use t45's `Tests/Game/Content/AxeMasterBalanceTests.cs` for comparison workload design and its `Core/Combat/AxeSystem.cs`, `AxeHitResolver.cs` and `HurlSystem.cs` for the final mechanics. Shortened paths are relative to `Assets/_Project/`. Follow `Tests/Core/Support/AllocationAssert.cs`, `Tests/PlayMode/PoolingLifecycleTests.cs` and `Tests/PlayMode/Support/SaveShelter.cs`. The Core fixture must stay within its existing assembly references. Use the pinned Editor from the onboarding map, or the matching filters through TestRunnerApi for the already-open task working copy. Keep the PlayMode save shelter exclusive until cleanup is complete.
