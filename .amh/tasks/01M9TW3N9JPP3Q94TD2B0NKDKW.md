---
id: 01M9TW3N9JPP3Q94TD2B0NKDKW
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 9
slug: verify-returning-combat
title: Verify ordinary axes, passive combinations and Hound behavior
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxePassiveCompatibility -testResults
        Logs/t16-axe-passives.xml
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs
        Assets/_Project/Tests/Core/Ai/MarkTests.cs
        Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs
        Assets/_Project/Tests/Core/Combat/WildSwapTests.cs
        Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs
        Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs
      timeoutSec: 75
      expectExitCode: 0
  checks:
    - The fresh NUnit report contains AxePassiveCombinationTests, MarkTests,
      PetSurvivalTests, WildSwapTests, BondBarrierTests and
      BeastmasterTreeTests, with all new cases passing.
    - Interaction assertions use real combat and pet behavior with simulated
      timing, independent hit counters and recorded events or intents.
    - Coverage includes asymmetric cover, hover and return separation,
      successful-pair counting, kill attribution, stack expiry, all nine base
      nodes and the Hound's rescue and swap behavior.
    - Existing tests retain their meaningful assertions. No production files or
      future path assets are required.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKQ
  - 01M9TW3N9JPP3Q94TD2B0NKDKR
requires: []
touches:
  - Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs
  - Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs.meta
  - Assets/_Project/Tests/Core/Ai/MarkTests.cs
  - Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs
  - Assets/_Project/Tests/Core/Combat/WildSwapTests.cs
  - Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs
  - Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs
  - Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs.meta
  - Assets/_Project/Tests/Core/Ai/MarkTests.cs
  - Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs
  - Assets/_Project/Tests/Core/Combat/WildSwapTests.cs
  - Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs
  - Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs
needs: []
needsUserInput: false
---

# Verify ordinary axes, passive combinations and Hound behavior

## Goal

Deliver deterministic regression coverage for the ordinary returning pair, Long Arc, Splitter and Battle Rhythm together with the original Beastmaster and Hound. Verify FR-2, FR-6, FR-8, FR-9, FR-12, FR-17 and the applicable cleanup behavior of FR-19.

## Scope

Use t11's `Assets/_Project/Core/Combat/AxeSystem.cs`, `Splitter.cs` and `Assets/_Project/Core/Events/AxeEvents.cs`, including the live targeting, shared hit resolution and hover mechanics inherited from t8–t10. Use t12's `Assets/_Project/Core/Combat/BattleRhythm.cs`, its stat contribution and kill attribution contract. Read their focused tests first. This task adds interaction coverage beyond those individual fixtures.

Create `Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs` and its metadata. Extend the assigned Mark, pet survival, swap, barrier and Beastmaster authoring fixtures only where their existing assertions leave an interaction untested. Apply a shared NUnit category `AxePassiveCompatibility` to these six affected fixtures so one focused Test Runner command covers their existing and new cases across both test assemblies.

### Returning pair and passives

- Exercise real target positions through the combat launch path, including a near target, a target beyond 8 m with extended reach and a target outside live reach. Verify stationary launch, the two distinct spread lines, full-range travel against a close target and return toward a moving hand. A successful ordinary launch produces exactly two axes. A single returning axe cannot start the next ordinary attack.
- Use asymmetric cover traces so one axe turns early while its partner continues. Assert independent actual turn points, hover windows and hit sets, return through cover, and at most three distinct enemies once each per outbound and return pass. Check extra hover hits separately from pass limits, including a target inside 1.5 m, an outside target and a previously hit survivor. Cover rank-one no-hover, 0.3 s single-hit and 0.5 s two-hit behavior with the correct 9 m and 10 m reach.
- Parameterize Splitter's fifth, fourth and third successful pair boundaries and 2×, 2× and 2.5× multipliers. Both axes retain the qualifying state through asymmetric travel and hover. Failed attempts, individual hits and return events add no pair. Exercise light-only 1 m displacement, an ordinary resistant enemy and protected boss behavior. Check Heavy Edge and Cleaving Return on the appropriate hits without applying return-only effects outbound.
- Verify Battle Rhythm's three, four and five stack caps, +5% per credited kill, refresh at cap and whole-effect expiry after three simulated seconds without another qualifying kill. Test two distinct kills and overlapping hits on one dying target, including hover. Check a companion kill, a protected target and an already defeated target. Assert one eligible death/XP credit and no duplicate stacks. Preserve Swift Hands through expiry and explicit cleanup. Test actual launch cadence separately from the fire-rate stat while both axes must return.

### Beastmaster compatibility

- Check the 4 s Mark refresh from ordinary and hover hits, last aimed-at marked target priority, nearest marked fallback and nearest-to-player fallback. Exercise bite and Pounce interactions with Mark and ensure their kills remain companion-attributed.
- Verify the original Hound still retreats, heals, resumes hunting, falls and can be rescued with passive modifiers present. Cover standing and fallen Wild Swap, assisted rescue, Bond Barrier replacement, damage absorption and expiry. Check that axe modifiers do not grant another animal or change the companion's damage or health outside the authored base effects.
- Use the actual `Data/Trees/Beastmaster.asset` branch order and nine authored definitions. Preserve the existing Heavy Edge, Swift Hands, Cleaving Return, Sharp Claws, Feral Bite, Pounce, Thick Hide, Lick Wounds and Quick Swap assertions. Add a reachable progression or effect-composition check that exercises their interaction with the new passive parameters. Keep Unity asset loading in the Game test assembly.
- Use the dependencies' actual public simulation and handler seams. Where full run registration arrives in t22, wire these components in the fixture using their existing constructors and authored-equivalent modifiers. This phase does not depend on the future Axe Master assets, active skills or path installation. Do not change runtime code, weaken baseline tests or introduce arbitrary timing sleeps.

## Directives

Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5 and Unity Test Runner. Test Soulvail.Core in pure C# 10 with System.Numerics, AxeSystem, PlayerCombat, SkillRunner, PetSystem, RunSession and DomainEventHub. Keep the VContainer 1.19.0 boundary and Unity ScriptableObject authoring flow. Preserve Unity Physics 3D and Unity AI Navigation 2.0.14 adapter contracts through deterministic facts and traces. Use Soulvail AllocationAssert for allocation assertions and Unity Profiler for local diagnostics if needed. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–4 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3, 11 and 15, and `Docs/GameDesign.md` §§5 and 16. Apply the current main-only decision. Respect “Core decides every outcome.” Use recorded events and intents, deterministic snapshots and simulated time. Respect the distinction between registered and living enemies and the existing death drain order.

## Acceptance

Run the focused category and format gate. Require fresh results containing all six fixtures and the new interaction cases. Report counts and failing test names against the onboarding baseline. Do not claim later active, save or installed-path integration coverage here.

## Hints

Read `Assets/_Project/Tests/Core/Combat/AxePairTests.cs`, `AxeCoverTests.cs`, `LongArcTests.cs`, `SplitterTests.cs`, `BattleRhythmTests.cs`, `Assets/_Project/Tests/Core/Ai/PetArenaHuntTests.cs` and `Assets/_Project/Tests/Core/Effects/PounceTests.cs`. Reuse their small fixture patterns and `Tests/Core/Fakes`. Bound every simulated loop and assert its completion. Use the Unity Editor executable mapped in `.amh/context/repo-map.md` in an isolated worktree. Verify the category selected tests from both assemblies.

## Report — attempt 1 (2026-12-15T06:00:21.271Z)

- Outcome: done — verified
- Sessions: `01a2783e-b0fb-7d63-8fbc-316f504bcf94` · cost $1.1479 (list price)
- Reported status: done
- Summary: All 80 Unity EditMode tests passed across the six AxePassiveCompatibility fixtures in both test assemblies, including 22 new cases. The tests use simulated time, independent per-axe hit counts, and recorded events and intents to verify live targeting, asymmetric cover, hover and return, Splitter pair counting, Battle Rhythm kill credit and expiry, all nine base nodes, and the Hound’s targeting, rescue, Wild Swap, and Bond Barrier. The cadence test supplies Battle Rhythm’s equivalent rate bonus through the public launch path. Separate tests earn stacks from actual axe kills. Formatting passed. Existing assertions were preserved, and all edits are test files. The focused run had zero failures. Onboarding’s 21 full-suite EditMode failures were outside this verification run.
- Changed files: `Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs`, `Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs.meta`, `Assets/_Project/Tests/Core/Ai/MarkTests.cs`, `Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs`, `Assets/_Project/Tests/Core/Combat/WildSwapTests.cs`, `Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs`, `Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml`, `Set-Alias -Name Unity -Value 'C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.com'`, `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml -logFile Logs/t16-axe-passives.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs Assets/_Project/Tests/Core/Ai/MarkTests.cs Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs Assets/_Project/Tests/Core/Combat/WildSwapTests.cs Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs`, `git -c filter.lfs.process= -c filter.lfs.required=false diff --check -- Assets/_Project/Tests`
- Tests: 80 passed, 0 failed, 0 skipped
- Commit message: test(combat): verify axe passives and Hound compatibility
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml — The default PATH resolves to the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor ran all 80 tests successfully.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml (failed before the change too, 3.0 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Core/Combat/AxePassiveCombinationTests.cs Assets/_Project/Tests/Core/Ai/MarkTests.cs Assets/_Project/Tests/Core/Ai/PetSurvivalTests.cs Assets/_Project/Tests/Core/Combat/WildSwapTests.cs Assets/_Project/Tests/Core/Combat/BondBarrierTests.cs Assets/_Project/Tests/Game/Authoring/BeastmasterTreeTests.cs (exit 0, 1.5 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkw.
- Context pack: ~10445 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml` failed on the work before this task's change too (`000b33b0203e`): not this task's failure.
- Commit `14455b8f7559` on `phase/02-returning-axes-and-tree`: test(combat): verify axe passives and Hound compatibility.
