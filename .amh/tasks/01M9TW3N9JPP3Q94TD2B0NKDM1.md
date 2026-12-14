---
id: 01M9TW3N9JPP3Q94TD2B0NKDM1
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 2
slug: whirling-axes-spin
title: Implement Whirling Axes and recall the airborne pair
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Effects.WhirlingAxesTests
        -testResults Temp/t20-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/AxeSystem.cs
        Assets/_Project/Core/Effects/WhirlingAxes.cs
        Assets/_Project/Core/Events/WhirlingAxesChanged.cs
        Assets/_Project/Game/Authoring/WhirlingAxesDefinition.cs
        Assets/_Project/Tests/Core/Effects/WhirlingAxesTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Check that recalled IDs have a single retirement path and that the spin
      never creates a third ordinary axe.
    - Confirm the fixture executes against the actual hit resolver and movement
      intent sink, including an enemy at the same XZ position as Beastmaster.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKQ
requires: []
touches:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Effects/WhirlingAxes.cs
  - Assets/_Project/Core/Effects/WhirlingAxes.cs.meta
  - Assets/_Project/Core/Events/WhirlingAxesChanged.cs
  - Assets/_Project/Core/Events/WhirlingAxesChanged.cs.meta
  - Assets/_Project/Game/Authoring/WhirlingAxesDefinition.cs
  - Assets/_Project/Game/Authoring/WhirlingAxesDefinition.cs.meta
  - Assets/_Project/Tests/Core/Effects/WhirlingAxesTests.cs
  - Assets/_Project/Tests/Core/Effects/WhirlingAxesTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Effects/WhirlingAxes.cs
  - Assets/_Project/Core/Effects/WhirlingAxes.cs.meta
  - Assets/_Project/Core/Events/WhirlingAxesChanged.cs
  - Assets/_Project/Core/Events/WhirlingAxesChanged.cs.meta
  - Assets/_Project/Game/Authoring/WhirlingAxesDefinition.cs
  - Assets/_Project/Game/Authoring/WhirlingAxesDefinition.cs.meta
  - Assets/_Project/Tests/Core/Effects/WhirlingAxesTests.cs
  - Assets/_Project/Tests/Core/Effects/WhirlingAxesTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-10
  - FR-12
  - FR-17
---

# Implement Whirling Axes and recall the airborne pair

## Goal
Implement the moving Whirling Axes attack from FR-10 while preserving ordinary pair ownership under FR-12 and respecting defenses and displacement rules under FR-17.

## Scope
- Build on t11's `Assets/_Project/Core/Combat/AxeSystem.cs`, `Splitter.cs` and `Core/Events/AxeEvents.cs`. Reuse the learned modifiers, ordinary flight phases and shared hit resolver inherited through that task.
- Add a typed `WhirlingAxes` effect, handler, cast guard, `WhirlingAxesDefinition` and compact changed event. Expose the spin's active state, elapsed or remaining time and current position through a bounded reading for t22. Keep the authored effect immutable.
- At cast start, recall every outstanding ordinary axe, including either half of a returning pair, a heavy pair or an axe hovering at cover. Cancel its remaining hits, return sweep and hover deadlines without granting additional damage. Retire each flight identity once so views can recover. Reserve the existing pair for the spin and prevent ordinary launches or consumption of a queued attack while it owns the axes. Keep Splitter's count of successful launches intact. The skill itself cannot advance that count or acquire heavy damage.
- Use 1.5 seconds of simulated play time. Follow Beastmaster's current XZ position on every hit without changing motor speed, facing controls, Wild Swap or the Hound. Schedule three distinct pulses at the base rank and four after the hit-count upgrade. Resolve crossed deadlines exactly once even on a large tick. Share the existing axe damage path and apply 0.8 times current weapon-pass damage per pulse before applicable modifiers.
- The inclusive damage radius is 2 m. The 2.5 m automatic trigger is independent and supplied later by the authored skill. For an eligible hit on a light enemy, send an outward `EnemyKnockbackIntent` for the remaining distance to 2.5 m from the player. Use a deterministic finite XZ direction at a coincident position. Preserve existing immunity and collision handling. Elites, bosses and other non-light targets receive no displacement. Avoid stacking multiple movement intents for the same unchanged position during a catch-up step.
- On normal completion, restore the actual pair once and allow the ordinary movement, hand and interval checks to govern the next throw. Make interruption and repeated cleanup idempotent. Do not recall or occupy Hurl's separate attack.
- Add focused core tests and metadata. t22 will compose the handler and integrate the launch gate with `PlayerCombat`. t27 owns the trigger and 12 s to 9 s cooldown assets. t38 owns rendering.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 with System.Numerics, Unity ScriptableObject, Unity Physics 3D and Unity AI Navigation 2.0.14 through existing intent adapters, and NUnit through Unity Test Framework 1.6.0. Preserve Unity Input System 1.20.0 movement and the Unity Universal Render Pipeline 17.3.0 view boundary. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§2, 4 and 6, `Docs/Invariants.md` §§18.1–18.4, `Docs/Architecture.md` §§3–4 and 11.2, `Docs/GameDesign.md` §§5, 8 and 9. The blueprint's approved handoff recalls the airborne ordinary pair without granting extra return hits or creating another pair. Use the main-only directive. Core makes geometric decisions in XZ and Unity executes movement intents. Animation cannot gate damage.

## Acceptance
`WhirlingAxesTests` must cover both axes held, asymmetric flight, outbound, hover, return and heavy interruption, attempts to launch during the spin, exactly two usable axes after completion, cancellation twice, moving origin, both pulse counts, the 2 m boundary and the unharmed 2–2.5 m band. Verify light displacement direction and length, resistant and protected targets, shared Mark and single kill credit. Assert the spin contributes no extra Splitter launch. Check zero steady-state allocations with `AllocationAssert.None` and verify fresh EditMode and format results.

## Hints
Read `Assets/_Project/Core/Effects/Whirlwind.cs`, `Core/Effects/Pounce.cs`, `Game/Authoring/PounceDefinition.cs` and `Tests/Core/Combat/SplitterTests.cs` beneath `Assets/_Project/`. Use `AxeSystem`'s existing IDs and hand limit. A blanket stage reset can erase the cadence or hide an outstanding view, so provide a separate recall operation. Use the local Unity Editor executable mapped by t1 in the task worktree. Inspect the XML for nonzero tests and report failing names without claiming an unrun check passed.
