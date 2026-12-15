---
id: 01M9TW3N9JPP3Q94TD2B0NKDM0
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 1
slug: hurl-great-axe
title: Implement Hurl's independent great axe
stage: mobile
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode
        Soulvail.Tests.Core.Combat.HurlTests
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/HurlSystem.cs
        Assets/_Project/Core/Effects/Hurl.cs
        Assets/_Project/Core/Events/HurlEvents.cs
        Assets/_Project/Game/Authoring/HurlDefinition.cs
        Assets/_Project/Tests/Core/Combat/HurlTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Inspect the fresh Logs/UnityChecks/<run-id>/results.xml and editor.log
      printed by the launcher. Confirm all 17 existing Hurl tests and any added
      cases executed and passed, with no new compilation or analyzer errors.
    - Check that the public flight readings are immutable and that no Hurl code
      mutates ordinary carry, pair counters or the Hound's targeting state
      directly.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKK
  - 01M9TW3N9JPP3Q94TD2B0NKDKM
  - 01M9TW3N9JPP3Q94TD2B0NKDKN
  - 01M9V66MBC3Y6X4S25ARRV69Q7
requires: []
touches:
  - Assets/_Project/Core/Combat/HurlSystem.cs
  - Assets/_Project/Core/Combat/HurlSystem.cs.meta
  - Assets/_Project/Core/Effects/Hurl.cs
  - Assets/_Project/Core/Effects/Hurl.cs.meta
  - Assets/_Project/Core/Events/HurlEvents.cs
  - Assets/_Project/Core/Events/HurlEvents.cs.meta
  - Assets/_Project/Game/Authoring/HurlDefinition.cs
  - Assets/_Project/Game/Authoring/HurlDefinition.cs.meta
  - Assets/_Project/Tests/Core/Combat/HurlTests.cs
  - Assets/_Project/Tests/Core/Combat/HurlTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/HurlSystem.cs
  - Assets/_Project/Core/Combat/HurlSystem.cs.meta
  - Assets/_Project/Core/Effects/Hurl.cs
  - Assets/_Project/Core/Effects/Hurl.cs.meta
  - Assets/_Project/Core/Events/HurlEvents.cs
  - Assets/_Project/Core/Events/HurlEvents.cs.meta
  - Assets/_Project/Game/Authoring/HurlDefinition.cs
  - Assets/_Project/Game/Authoring/HurlDefinition.cs.meta
  - Assets/_Project/Tests/Core/Combat/HurlTests.cs
  - Assets/_Project/Tests/Core/Combat/HurlTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-7
  - FR-13
  - FR-17
evidence: []
---

# Implement Hurl's independent great axe

## Goal
Implement FR-7's independent travelling, spinning and returning great axe with the usability and damage behavior required by FR-13 and FR-17. Preserve the implementation from the previous attempt wherever it satisfies these requirements and verify it using the repository's Unity launcher.

## Scope
- Read the learned parameters supplied by t7 in `Assets/_Project/Core/Effects/PlayerStat.cs`, the targeting rules supplied by t8 in `Assets/_Project/Core/Combat/AxeTargeting.cs` and `TargetScorer.cs`, and the damage path supplied by t9 in `Assets/_Project/Core/Combat/AxeHitResolver.cs` as integrated by `01M9V66MBC3Y6X4S25ARRV69Q7`.
- Supply an immutable `Hurl` effect, its typed handler and cast guard, a `HurlDefinition` authoring asset type and a run-owned `HurlSystem`. The guard verifies a living usable caster, an eligible aim target and capacity for the independent attack. The three-enemy threshold belongs to the Auto trigger. A ready manual cast can therefore target a single eligible enemy. A rejected cast must leave readiness intact.
- Choose the densest eligible group within live acquisition reach. Use the current spin radius around each eligible candidate to measure the group. Break density ties by eligible focus, existing axe target priority, proximity to Beastmaster and finally stable enemy ID. Record this deterministic density interpretation in the task report. Preserve ordinary aim and Hound priority during the search.
- Launch one independent great axe in the chosen XZ direction. Travel 10 m in open space using the existing axe flight-speed basis and outbound cover tracing. Interception turns it at the actual obstruction. Apply no outbound damage. Spin at the turn for 1.5 simulated seconds with exactly four evenly scheduled hits. Use a 2 m radius at the base rank and 2.5 m after the radius upgrade. Re-evaluate positions and defenses at each pulse. Catch up crossed pulse deadlines once each when a tick is large.
- Home toward Beastmaster's current position on return through cover. Sweep the segment against eligible bodies so a fast return cannot skip a target. Each enemy may take one return hit independently of the spin hits. Give each spin and return hit a base of one current weapon pass and apply Hurl's learned 25% bonus once where applicable. Delegate qualifying damage, Mark and death attribution to t9. Preserve the distinction between ordinary return effects and Hurl's defined damage.
- Supply bounded, read-only flight and phase information and events suitable for t22 and the later pooled view. Clear flight, hit tracking and pending pulses safely on interruption. Hurl consumes no hand, ordinary pass, carry slot or Splitter count. It must coexist with ordinary axes.
- Maintain focused EditMode tests and Unity metadata. Leave run registration, ActiveSpec cooldown and trigger assets, and rendering to t22, t24 and t37 respectively. Keep all changes within the ten declared paths. Do not modify the launcher or executable discovery.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 with System.Numerics, Unity ScriptableObject, Unity Physics 3D through the existing cover adapter, Unity AI Navigation 2.0.14 and NUnit through Unity Test Framework 1.6.0. Preserve integration boundaries for VContainer 1.19.0, Unity Universal Render Pipeline 17.3.0, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer and Soulvail LocalJsonSaveStore. Use Unity Profiler for local diagnostics where needed. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.4, `Docs/Architecture.md` §§3, 8 and 11.2, `Docs/GameDesign.md` §§5, 8 and 9. Apply the approved main-only workflow. Follow `.amh/rules.md`, especially R3 for qualifying contacts through `AxeSystem.HitResolver.Resolve` with the appropriate `AxeHitKind` and confirmed kill attribution. Respect R4 and R5 lifecycle boundaries. Core remains engine-independent. Use `IEffectHandler<T>` and `IEffectCastGuard<T>`, constructor injection, the simulated clock and preallocated storage. Use a block namespace for the ScriptableObject.

## Acceptance
Run `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Combat.HurlTests` from the repository root with a 530-second timeout. Inspect the fresh `results.xml` and `editor.log` in the unique `Logs/UnityChecks/<run-id>/` directory printed by this invocation. Confirm the intended fixture executed, all 17 existing tests and any added cases passed, and there are no new compilation or analyzer errors. Report current counts and artifact paths separately from baseline issues. Run the unchanged scoped formatting command with its 60-second timeout.

Verify density and tie resolution, no eligible target, manual use below three, 10 m travel, early cover interception, no outbound damage, four hits over 1.5 s, the 2 m and 2.5 m boundaries, upgraded spin and return damage, movement during return, one hit per return target and safe cancellation. Include an invulnerable or protected target and a lethal overlap. Assert ordinary hand and pair state are unchanged. Verify immutable flight readings, unchanged Hound targeting and steady-state ticks with `AllocationAssert.None`.

## Hints
Use `Assets/_Project/Core/Effects/Pounce.cs` for a typed cast guard, `Core/Effects/Whirlwind.cs` for scheduled attacks, `Core/Combat/AxeSystem.cs` for swept geometry, `Game/Authoring/PounceDefinition.cs` for conversion and `Tests/Core/Combat/AxePairTests.cs` for fixture construction, all under `Assets/_Project/`. Keep timers and mutable hit IDs out of authoring data. The previous attempt reported 17 passing tests. Reuse its retained changes and correct only demonstrated gaps. `Tools/UnityChecks.cs` resolves the Editor pinned by `ProjectSettings/ProjectVersion.txt`, waits for completion and validates fixture execution. Use its newly printed artifact paths for acceptance. The bare `Unity` executable resolves to a separate CLI on this machine, and Unity removes `Temp` on normal exit.


## Report — attempt 1 (2026-12-14T22:43:43.708Z)

- Outcome: blocked — its plan needs a change: Replace the first acceptance command with `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Combat.HurlTests`, retaining the 530-second timeout. Check its fresh XML and Editor log under Logs/UnityChecks instead of Temp, which Unity removes on normal exit. The existing launcher resolves the pinned Unity 6000.3.23f1 Editor, waits for completion and validates fixture execution. The latest verified results are in Logs/UnityChecks/2864a504b6ea4f6b947931a6cc683e64/results.xml. Leave the formatting command unchanged.
- Sessions: `01a276ad-b58e-7a31-91ab-c3aa67c031b9`, `01a276b7-a440-7232-8054-855fe8ca3878` · cost $5.3666 (list price)
- Reported status: blocked
- Summary: Hurl is implemented and verified. Both the pinned Unity Editor and the repository’s UnityChecks launcher passed all 17 EditMode tests with no new compilation or analyzer errors. Formatting passed. Fresh XML confirms all 17 Hurl tests executed. Flight readings are immutable, and Hurl does not mutate ordinary carry, Splitter counters or Hound targeting. Density uses eligible enemies within each candidate’s current spin radius, resolving ties by eligible focus, existing axe priority, proximity and enemy ID. The remaining blocker is the harness acceptance command, which resolves Unity to the separate CLI.
- Changed files: `Assets/_Project/Core/Combat/HurlSystem.cs`, `Assets/_Project/Core/Combat/HurlSystem.cs.meta`, `Assets/_Project/Core/Effects/Hurl.cs`, `Assets/_Project/Core/Effects/Hurl.cs.meta`, `Assets/_Project/Core/Events/HurlEvents.cs`, `Assets/_Project/Core/Events/HurlEvents.cs.meta`, `Assets/_Project/Game/Authoring/HurlDefinition.cs`, `Assets/_Project/Game/Authoring/HurlDefinition.cs.meta`, `Assets/_Project/Tests/Core/Combat/HurlTests.cs`, `Assets/_Project/Tests/Core/Combat/HurlTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.HurlTests -testResults Temp/t19-editmode.xml -logFile -`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Combat.HurlTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/HurlSystem.cs Assets/_Project/Core/Effects/Hurl.cs Assets/_Project/Core/Events/HurlEvents.cs Assets/_Project/Game/Authoring/HurlDefinition.cs Assets/_Project/Tests/Core/Combat/HurlTests.cs`
- Tests: 17 passed, 0 failed, 0 skipped
- Commit message: feat(combat): implement Hurl's independent great axe
- Follow-up: Run registration, cooldown and trigger assets, and pooled rendering remain assigned to t22, t24 and t37.
- Blocker: The harness resolves Unity to C:\Users\mazia\AppData\Local\Unity\bin\unity.exe, which rejects -batchmode before running tests. None of the ten permitted files controls executable discovery. The pinned Editor passed the original arguments with a process-local PATH adjustment, and the repository launcher independently passed all 17 tests twice.
- Verification round 0: failed
  - ✗ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.HurlTests -testResults Temp/t19-editmode.xml -logFile - (exit 2, 7.3 s)
  - – dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/HurlSystem.cs Assets/_Project/Core/Effects/Hurl.cs Assets/_Project/Core/Events/HurlEvents.cs Assets/_Project/Game/Authoring/HurlDefinition.cs Assets/_Project/Tests/Core/Combat/HurlTests.cs (skipped, 0.0 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm0.
- Context pack: ~9652 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-14T22:49:54.125Z)

- Outcome: done — verified
- Sessions: `01a276bd-1129-7d61-8aa5-0d4a9f5f1ef8` · cost $1.1672 (list price)
- Reported status: done
- Summary: Preserved and verified Hurl’s independent great axe implementation. Density counts eligible enemies within each eligible candidate’s current spin radius, resolving ties by eligible focus, existing axe priority, proximity to Beastmaster and lowest enemy ID. Flight snapshots are immutable. Hurl leaves ordinary carry, pair counters and Hound targeting unchanged. All 17 EditMode tests passed, including allocation checks. Formatting passed. Fresh results and Editor logs confirm no new compilation or analyzer errors. Results: Logs/UnityChecks/f652b79ddabb42f5b15ec69c96eae4ef/results.xml Editor log: Logs/UnityChecks/f652b79ddabb42f5b15ec69c96eae4ef/editor.log The existing Unity licensing diagnostics also appeared in the previous run and did not affect verification.
- Changed files: `Assets/_Project/Core/Combat/HurlSystem.cs`, `Assets/_Project/Core/Combat/HurlSystem.cs.meta`, `Assets/_Project/Core/Effects/Hurl.cs`, `Assets/_Project/Core/Effects/Hurl.cs.meta`, `Assets/_Project/Core/Events/HurlEvents.cs`, `Assets/_Project/Core/Events/HurlEvents.cs.meta`, `Assets/_Project/Game/Authoring/HurlDefinition.cs`, `Assets/_Project/Game/Authoring/HurlDefinition.cs.meta`, `Assets/_Project/Tests/Core/Combat/HurlTests.cs`, `Assets/_Project/Tests/Core/Combat/HurlTests.cs.meta`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Combat.HurlTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/HurlSystem.cs Assets/_Project/Core/Effects/Hurl.cs Assets/_Project/Core/Events/HurlEvents.cs Assets/_Project/Game/Authoring/HurlDefinition.cs Assets/_Project/Tests/Core/Combat/HurlTests.cs`
- Tests: 17 passed, 0 failed, 0 skipped
- Commit message: feat(combat): implement Hurl's independent great axe
- Follow-up: Run registration, cooldown and trigger assets, and pooled rendering remain assigned to t22, t24 and t37 respectively.
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Combat.HurlTests (exit 0, 19.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/HurlSystem.cs Assets/_Project/Core/Effects/Hurl.cs Assets/_Project/Core/Events/HurlEvents.cs Assets/_Project/Game/Authoring/HurlDefinition.cs Assets/_Project/Tests/Core/Combat/HurlTests.cs (exit 0, 1.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdm0.
- Context pack: ~11325 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `ab04f6521f5b` on `phase/03-playable-axe-master`: feat(combat): implement Hurl's independent great axe.
