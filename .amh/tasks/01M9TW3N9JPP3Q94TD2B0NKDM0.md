---
id: 01M9TW3N9JPP3Q94TD2B0NKDM0
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 1
slug: hurl-great-axe
title: Implement Hurl's independent great axe
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Combat.HurlTests -testResults
        Temp/t19-editmode.xml -logFile -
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
    - Confirm the result XML contains executed Hurl tests and the Editor reports
      no new compilation or analyzer errors.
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
---

# Implement Hurl's independent great axe

## Goal
Implement FR-7's independent travelling, spinning and returning great axe with the usability and damage behavior required by FR-13 and FR-17.

## Scope
- Read the learned parameters supplied by t7 in `Assets/_Project/Core/Effects/PlayerStat.cs`, the targeting rules supplied by t8 in `Assets/_Project/Core/Combat/AxeTargeting.cs` and `TargetScorer.cs`, and the damage path supplied by t9 in `Assets/_Project/Core/Combat/AxeHitResolver.cs`.
- Add an immutable `Hurl` effect, its typed handler and cast guard, a `HurlDefinition` authoring asset type and a run-owned `HurlSystem`. The guard verifies a living usable caster, an eligible aim target and capacity for the independent attack. The three-enemy threshold belongs to the Auto trigger. A ready manual cast can therefore target a single eligible enemy. A rejected cast must leave readiness intact.
- Choose the densest eligible group within live acquisition reach. Use the current spin radius around each eligible candidate to measure the group, break density ties using existing target priority, then proximity to Beastmaster and finally stable enemy ID. Record this deterministic density interpretation in the task report. Respect existing eligibility and focus conventions without moving ordinary aim or changing Hound priority as a side effect of the search.
- Launch one independent great axe in the chosen XZ direction. Travel 10 m in open space using the existing axe flight-speed basis and outbound cover tracing. Interception turns it at the actual obstruction. Apply no outbound damage. Spin at the turn for 1.5 simulated seconds with exactly four evenly scheduled hits. Use a 2 m radius at the base rank and 2.5 m after the radius upgrade. Re-evaluate positions and defenses at each pulse. Catch up crossed pulse deadlines once each when a tick is large.
- Home toward Beastmaster's current position on return through cover. Sweep the segment against eligible bodies so a fast return cannot skip a target. Each enemy may take one return hit independently of the spin hits. Give each spin and return hit a base of one current weapon pass and apply Hurl's learned 25% bonus once where applicable. Delegate qualifying damage, Mark and death attribution to t9. Preserve the distinction between ordinary return effects and Hurl's defined damage.
- Supply bounded, read-only flight/phase information and events suitable for t22 and the later pooled view. Clear flight, hit tracking and pending pulses safely on interruption. Hurl consumes no hand, ordinary pass, carry slot or Splitter count. It must coexist with ordinary axes.
- Add focused EditMode tests and Unity metadata. Leave run registration, ActiveSpec cooldown and trigger assets, and rendering to t22, t24 and t37 respectively.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 with System.Numerics, Unity ScriptableObject, Unity Physics 3D through the existing cover adapter, Unity AI Navigation 2.0.14 and NUnit through Unity Test Framework 1.6.0. Preserve the view boundary for Unity Universal Render Pipeline 17.3.0. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.4, `Docs/Architecture.md` §§3, 8 and 11.2, `Docs/GameDesign.md` §§5, 8 and 9. Apply the approved main-only workflow. Core remains engine-independent. Use `IEffectHandler<T>` and `IEffectCastGuard<T>`, constructor injection, the simulated clock and preallocated storage. Use a block namespace for the ScriptableObject.

## Acceptance
Run `HurlTests` against the real handler and simulated flight. Verify density and tie resolution, no eligible target, manual use below three, 10 m travel, early cover interception, no outbound damage, four hits over 1.5 s, the 2 m and 2.5 m boundaries, upgraded spin and return damage, movement during return, one hit per return target and safe cancellation. Include an invulnerable or protected target and a lethal overlap. Assert ordinary hand and pair state are unchanged. Verify steady-state ticks with `AllocationAssert.None`. Check fresh test counts and formatting.

## Hints
Use `Assets/_Project/Core/Effects/Pounce.cs` for a typed cast guard, `Core/Effects/Whirlwind.cs` for scheduled attacks, `Core/Combat/AxeSystem.cs` for swept geometry, `Game/Authoring/PounceDefinition.cs` for conversion and `Tests/Core/Combat/AxePairTests.cs` for fixture construction, all under `Assets/_Project/`. Keep timers and mutable hit IDs out of authoring data. The local `Unity` command denotes the Editor executable mapped by t1, running on this worktree. Keep result XML in `Temp`, verify it contains the intended fixture and report counts and failures separately from baseline issues.
