---
id: 01M9TW3N9JPP3Q94TD2B0NKDMX
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 5
slug: profile-maximum-rank-combat
title: Profile repeated maximum-rank casts and transitions
stage: test
acceptance:
  commands:
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter
        AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml
        -logFile Logs/AxeMasterAllocationTests.log'
      timeoutSec: 240
      expectExitCode: 0
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter
        AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml
        -logFile Logs/AxeMasterPoolStressTests.log'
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
Verify the release's performance and reliability requirements against the stage and restore lifecycle from `01M9TW3N9JPP3Q94TD2B0NKDMR` and calibrated combat from `01M9TW3N9JPP3Q94TD2B0NKDMW`. Establish that repeated maximum-rank attacks and stage changes remain responsive and bounded.

## Scope
Preserve the completed Core EditMode fixture and PlayMode fixture with their `.meta` files from the previous attempt. Retain the corrected Long Arc assertion for its full 10 m reach. Keep production code, performance settings, packages and campaign content unchanged. Use local diagnostics only. The previous attempt's blocker was executable selection in the harness acceptance commands.

### AxeMasterAllocationTests
Construct and warm a representative combat session with the fully learned axe parameters, eligible enemies and reusable snapshots, intents, events and buffers. Use the existing `AllocationAssert.None` helper for repeated steady-state combat ticks. Exercise paired throws, Long Arc interception and hover, heavy hits, Hurl flight and spin, Whirling Axes, Rhythm refresh and Storm expiry. Ensure the measured workload continues to perform attacks and resolve targets throughout the sample. Prepare delegates, identifiers and fixtures outside the measured body. Keep unavoidable setup, authored asset conversion, snapshots and final reward allocations outside the steady-state assertion. Check that the hot path remains allocation-free without suppressing actual gameplay.

### AxeMasterPoolStressTests
Apply both SaveShelter fixture attributes. Warm the real views and status cells, then exercise several repeated activation and expiry cycles under a dense encounter. Include interrupted ordinary flight, early turns, Hurl, moving spins, simultaneous Storm and Rhythm, a disappeared target, successive room changes and run disposal. Observe active and inactive pool counts, view identities and trail clearing, remaining timers, owned status modifiers and hand visibility before, during and after each cycle. Compare steady-state counts after warm-up with later equal workloads. Assert the ordinary pair stays bounded, a single Hurl stays independent, no extra spin or status instances accumulate, expired contributions disappear and room changes have no delayed hits or lingering visual work. Use the actual implementation's capacities and legal cooldowns. Check both cleanup and reuse.

### Local profiling
Capture a focused Unity Profiler comparison in the Editor with equivalent baseline and full-build workloads. Inspect CPU frame time, GC.Alloc, simulation, view and HUD activity across repeated casts and transitions. Use Unity Console diagnostics to check repeated exceptions, pool exhaustion and lifecycle failures. Record the workload, sample length, observed frame-time distribution, allocation evidence, peak/live counts and post-cleanup counts in the TaskReport. Distinguish Editor overhead, intentional one-time setup and transition work from steady-state regressions. Preserve existing performance settings and avoid claiming Android hardware certification.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0 with the Soulvail AxeViews object pool, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler with Unity Console, UnityEngine.Debug and Soulvail AllocationAssert. Retain the Existing single Unity project with Git base branch main.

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
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§12, 14 and 15, and `Docs/GameDesign.md` §§5, 11 and 16. Follow `.amh/rules.md` and the approved `.amh/blueprint/blueprint.md`. Honor the existing rule “no allocations in `Tick` paths (`AllocationAssert.None`, never raw `GC` probes).” Preserve main-only development. Use the existing assembly boundaries and fixture-level save isolation.

## Acceptance
Run the two focused fixtures locally using the exact pinned Editor commands in acceptance, preserving the leading PowerShell call operators and obtaining fresh result files. Confirm zero measured steady-state Core allocations, meaningful hit/cast activity, bounded object and modifier counts, complete cleanup on interruption and no unexpected Console errors. Review the profiler data for accumulating work or visible stalls during dense combat. Report reproducible defects with the triggering action and observed counters. Do not convert an unexecuted profile capture into a passing result.

## Hints
Read the lifecycle dependency's `Assets/_Project/Core/Run/RunSession.cs`, `Core/Combat/AxeMasterCombat.cs`, `Game/Views/AxeViews.cs`, `HurlView.cs` and `AxeSpinView.cs`. Use the calibration dependency's `Tests/Game/Content/AxeMasterBalanceTests.cs` for comparison workload design and its `Core/Combat/AxeSystem.cs`, `AxeHitResolver.cs` and `HurlSystem.cs` for the final mechanics. Shortened paths are relative to `Assets/_Project/`. Follow `Tests/Core/Support/AllocationAssert.cs`, `Tests/PlayMode/PoolingLifecycleTests.cs` and `Tests/PlayMode/Support/SaveShelter.cs`. The Core fixture must stay within its existing assembly references. Bare Unity resolves to the management CLI on this computer. Use the pinned `Unity.com` executable as already verified for `01M9TW3N9JPP3Q94TD2B0NKDMV`. Keep the PlayMode save shelter exclusive until cleanup is complete.


## Report — attempt 1 (2026-12-15T08:59:22.431Z)

- Outcome: blocked — its plan needs a change: Replace the two acceptance commands with exactly:
& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log
& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log
Preserve each leading PowerShell call operator &, the respective 240-second and 330-second timeouts, all existing acceptance checks, all four completed fixture files, and the unity:playmode, unity:saves and unity:profiler resources. Both corrected commands passed locally. This is the same executable-selection correction already verified for task 01M9TW3N9JPP3Q94TD2B0NKDMV.
- Sessions: `01a278ce-3fa5-7d91-8e1c-bca6b85b9a1b`, `01a278e7-8e35-7902-b7d1-807786b4f498` · cost $16.1717 (list price)
- Reported status: blocked
- Summary: All three tests passed with Unity Editor 6000.3.23f1. The harness requires an acceptance-command correction because bare Unity launches the management CLI, which rejects -batchmode before loading the project. Corrected the Core fixture to verify Long Arc’s full 10 m reach. AllocationAssert.None recorded zero allocations across 3,069 measured ticks. Each sample produced 628 paired-axe hits, 60 Hurl hits, 52 hover completions, five casts, six kills and five Rhythm refreshes. Eight fresh Unity Profiler captures were collected and inspected. Packleader covered 539 frames in 9.04 seconds and Axe Master covered 538 frames in 9.05 seconds. Both recorded 16.68 ms p95 main-thread time. Median times were 16.66 and 16.65 ms respectively. Maximum times were 80.54 and 114.01 ms, falling to 16.78 and 26.54 ms outside capture boundaries. Transition p95 remained between 16.67 and 16.71 ms. Whole-frame managed allocation p95 was 294,398 and 308,594 bytes respectively, including Editor and test overhead. Across 16 overlapping combat updates, VContainer update consumed 5.89 and 4.26 ms total, late update consumed 0.66 ms each, and StatusRow consumed 0.03 and 0.26 ms. These measurements apply to the Editor. Across three rooms, both builds reused eight ordinary views, one Hurl view, 17 flight trails, two spin trails and eight status cells. Peak activity included two ordinary axes, an independent Hurl, two emitting spin trails, two status cells, two temporary rate modifiers and one timer. Movement and HUD countdowns remained responsive. Expiry and interruption returned active counts and temporary contributions to zero. Both hands recovered, no delayed hits occurred, and disposal destroyed the pooled objects. SaveShelter restored both owner files byte-for-byte. The Console showed existing AnimatorController warnings and no unexpected gameplay errors. Formatting, whitespace and ProjectSettings checks passed.
- Changed files: `Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs`, `Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs.meta`, `Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs`, `Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs.meta`
- Commands run: `Get-Command Unity -All`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log`, `Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs`, `git diff --check`, `git diff --no-index --check -- NUL <each of the four fixture files>`, `git diff --exit-code HEAD -- ProjectSettings`
- Tests: 3 passed, 0 failed, 0 skipped
- Commit message: test(combat): profile repeated maximum-rank axe casts
- Blocker: The read-only acceptance commands resolve Unity to C:\Users\mazia\AppData\Local\Unity\bin\unity.exe, the management CLI. It rejects -batchmode before discovering either fixture. Both pinned Editor invocations exited 0 with fresh results. Correcting executable selection requires a harness plan revision outside the four permitted fixture paths.
- Verification round 0: failed
  - ✗ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log (exit 2, 0.9 s)
  - – Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log (skipped, 0.0 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmx.
- Context pack: ~9879 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Context watchdog: peak 240773 tokens of 258400 — flagged oversized (split it next time).

## Report — attempt 1 (2026-12-15T09:16:52.939Z)

- Outcome: done — verified
- Sessions: `01a278f0-01d5-7ef2-bed2-f44f6e8c91c1` · cost $0.7057 (list price)
- Reported status: done
- Summary: Preserved both fixtures and their Unity metadata, including the 10 m Long Arc assertion. The pinned Unity 6000.3.23f1 commands produced fresh results for all three cases. One EditMode case and both PlayMode cases passed. A PowerShell comparison error prompted a second PlayMode run, which confirmed that SaveShelter removed its temporary directory and restored both save files byte-for-byte. AllocationAssert.None measured zero managed allocations across 3,069 warmed Core ticks. Each sample produced 628 paired-axe hits, 60 Hurl hits, 52 hover completions, five casts, six kills and five Rhythm refreshes. The fixture also verified heavy hits, cover interception, spin damage and Storm expiry. Reviewed eight Unity Profiler captures from equivalent dense encounters in Jungle rooms 26–28. The comparable combat window covered 539 Packleader frames and 538 Axe Master frames, each over 9.04 seconds. Both measured 16.66 ms median and 16.67 ms p95 on the main thread. Transition p95 ranged from 16.67 to 16.69 ms. In the final run, combat maxima were 71.09 and 111.86 ms at capture boundaries, and 25.63 and 17.55 ms away from those boundaries. Whole-frame managed allocation p95 was 326,034 and 326,508 bytes, including Editor and test overhead. Across 16 overlapping combat updates, VContainer update took 4.56 and 3.36 ms total, late update took 0.57 and 0.52 ms, and StatusRow took 0.02 and 0.21 ms. These measurements apply to the Editor. Both builds reused eight ordinary axe views, one Hurl view, 17 flight trails, two spin trails and eight status cells. Peak activity included two ordinary axes with an independent Hurl, then two emitting spin trails after Whirling Axes recalled the pair. Two status cells, two temporary rate modifiers and one additional timer were active at peak. Movement and the HUD countdown responded during overlap. After expiry and room changes, all flight and spin trails were cleared, active view and status counts and temporary contributions returned to zero, and both hand axes were visible. No pool growth or delayed hits occurred, and run disposal destroyed the pooled objects. The final log contained 58 existing AnimatorController warnings and no unexpected gameplay errors, pool exhaustion or lifecycle failures. Formatting, whitespace and settings checks passed.
- Changed files: `Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs`, `Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs.meta`, `Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs`, `Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs.meta`
- Commands run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Core/Combat/AxeMasterAllocationTests.cs Assets/_Project/Tests/PlayMode/AxeMasterPoolStressTests.cs`, `git diff --check`, `git diff --no-index --check -- NUL <each of the four fixture files>`, `git diff --exit-code HEAD -- Packages ProjectSettings`
- Tests: 2 passed, 0 failed, 0 skipped
- Commit message: test(combat): profile repeated maximum-rank axe casts
- Verification round 0: passed
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterAllocationTests -testResults Logs/AxeMasterAllocationTests.xml -logFile Logs/AxeMasterAllocationTests.log (exit 0, 18.5 s)
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterPoolStressTests -testResults Logs/AxeMasterPoolStressTests.xml -logFile Logs/AxeMasterPoolStressTests.log (exit 0, 216.7 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdmx.
- Context pack: ~11823 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `3ac65ca0e873` on `phase/05-checkpoint-and-gameplay-review`: test(combat): profile repeated maximum-rank axe casts.
