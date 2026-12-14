---
id: 01M9TW3N9JPP3Q94TD2B0NKDM3
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 4
slug: axe-master-run-composition
title: Compose Axe Master combat in the run lifecycle
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests
        -testResults Temp/t22-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Run/RunSession.cs
        Assets/_Project/Core/Run/RunState.cs
        Assets/_Project/Core/Combat/AxeMasterCombat.cs
        Assets/_Project/Core/Combat/PlayerCombat.cs
        Assets/_Project/Core/Combat/AxeSystem.cs
        Assets/_Project/Core/Combat/SkillRunner.cs
        Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Verify the focused fixture uses RunSession and the real handlers without
      depending on the uninstalled Axe Master catalog assets.
    - Compare the documented invariant ordering with the implemented tick, stage
      cleanup, restore and end paths.
    - Check that snapshot DTOs and existing Unity composition, sound and input
      adapters remain compatible and no new player state escapes the run scope.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKR
  - 01M9TW3N9JPP3Q94TD2B0NKDKZ
  - 01M9TW3N9JPP3Q94TD2B0NKDM0
  - 01M9TW3N9JPP3Q94TD2B0NKDM1
  - 01M9TW3N9JPP3Q94TD2B0NKDM2
requires: []
touches:
  - Assets/_Project/Core/Run/RunSession.cs
  - Assets/_Project/Core/Run/RunState.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/SkillRunner.cs
  - Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs
  - Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta
  - Docs/Invariants.md
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Run/RunSession.cs
  - Assets/_Project/Core/Run/RunState.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/SkillRunner.cs
  - Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs
  - Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta
  - Docs/Invariants.md
needs: []
needsUserInput: false
covers:
  - FR-13
  - FR-18
  - FR-19
---

# Compose Axe Master combat in the run lifecycle

## Goal
Connect the three actives, passive kill stacks and ordinary axe simulation to the existing run lifecycle for FR-13, FR-18 and FR-19. Make the complete combat behavior available to authored skills and later Unity views.

## Scope
- Compose t12's `Core/Combat/BattleRhythm.cs`, t18's `Core/Combat/CombatBlackboard.cs` and trigger fields, t19's `Core/Combat/HurlSystem.cs` and `Core/Effects/Hurl.cs`, t20's `Core/Effects/WhirlingAxes.cs` and recall API, and t21's `Core/Effects/AxeStorm.cs`. These paths are under `Assets/_Project/`. Use the shared resolver and learned parameters inherited through those tasks.
- Add a small run-owned `AxeMasterCombat` collaborator to group the new state, subscriptions or direct callbacks, tick operations and cleanup. Create it from `RunSession.Start` for the existing returning-axe combat setup. Use the same `PlayerStats`, `PlayerCombat`, `EnemySystem`, `EffectRegistry`, `SimulatedClock`, `TimedEffects`, event publisher and intent sink as the rest of the run. Wire confirmed axe kills to Rhythm and the live Storm modifier into all qualifying axe hit paths. Never subscribe Core to its own domain events.
- Register the three typed effects before learned-node replay. Attach timer/status owners before any effects can run. Keep an unmodified Beastmaster neutral and continue to support Packleader, Pounce, Wild Swap, the original Hound and non-axe heroes. Do not introduce any extra companion or a second skill runner.
- Integrate with existing frame order. Expire speed and damage effects before the combat step at the deadline. Respect the ordinary launch gate while Whirling Axes owns the pair, with no phantom weapon cycle. Give Hurl the current position and cover trace. Advance pending spins and flights exactly once per simulation step, preserving the shared death and XP drains. Ensure current eligibility is correct at the Auto decision, including earlier lethal hits. Do not apply a full pre-cast frame of movement or elapsed time twice to an effect just created.
- Keep the existing `SkillRunner` ownership, `CastNow`, `CastSlot`, `SetAutoCast`, `CanCastEffects` and 0.5 s automatic gap semantics. Use its ready deadlines and effective cooldown stats. Learned roots begin on Auto. Manual requests in either mode bypass the enemy-count predicate while respecting actual usability, ownership and cooldown. Refused requests consume nothing. A mode change or cooldown upgrade cannot reset an active deadline. Preserve Pounce's cast priority and the existing global automatic gap after a cast. Limit changes in `SkillRunner.cs` to demonstrated integration gaps and accompanying explanatory contracts.
- Add bounded, immutable scalar or value readings on `RunState` for the active great axe, moving spin, Storm and Rhythm where the existing status entries and `InFlightAxes` do not already suffice. Views must never receive mutable systems. Use the existing status board, stable status IDs and independent remaining times. Expose no Unity dependency in Core.
- Preserve the established restore order of path derivation, progression, learned effects, active registration, manual IDs and health. Restore learned parameters once, with clean attacks, counters, stacks and temporary modifiers. Keep `RunSnapshot` v8 and `PlayerProfile` v5 unchanged. A checkpoint with no purchased path rank retains the existing reopenable choice behavior.
- On clear, transition, arrival, death, victory and end, retire interrupted attacks, release temporary modifiers and status entries, and clear obsolete hit/counter state safely. Prevent temporary attacks from being started during passage. Preserve path, learned ranks, casting preferences and ordinary cooldown deadlines across live stage changes. Preserve pause as skipped simulation time. Never use a full player reset that heals or loses ranks. Ensure independent cleanup before the existing timer table is discarded.
- Add focused `AxeMasterLifecycleTests` using a minimal constructed catalog and the actual `RunSession`. Update `Docs/Invariants.md` with the resulting tick, recall, expiry and restore ordering. Rendering, menu changes, asset installation, JSON adapter changes and full campaign journeys belong to later tasks.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, VContainer 1.19.0, RunSession, DomainEventHub, Unity Physics 3D through the existing snapshot, Unity Input System 1.20.0 through the current commands, Soulvail LocalJsonSaveStore and NUnit through Unity Test Framework 1.6.0. Preserve the existing Unity Audio cues and Unity Universal Render Pipeline 17.3.0 view boundary. Use Unity Profiler and Soulvail AllocationAssert for local checks. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and 4, `Docs/CoreCombat.md` §§3–6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7–11 and 14, `Docs/GameDesign.md` §§5–6 and 11. The main-only owner directive supersedes legacy branch instructions. Preserve the invariant that no live object leaves `RunState`. Use `snapshot.Dt` and the existing simulated clock. Internal state is run-scoped and no combat Tick allocates.

## Acceptance
The focused lifecycle fixture must exercise the three actual typed handlers, automatic spacing with Pounce, below-threshold manual use, a rejected cast, mode and cooldown changes, overlapping Storm and Rhythm, skipped pause frames, interrupted flight and spin, stage reset, repeated restore and a fresh run. Include a control run without learned axe ranks. Verify one kill credit, clean status entries and stable hand ownership. Check actual test counts and formatting.

## Hints
Follow existing `RunSession.Start`, `Tick`, `End`, `RunState.StatusAt`, `SkillRunner.Fire` and `ModifySkillCooldownHandler.WatchArrivals` usage. A `TimedEffects.Clear()` cannot substitute for explicit release. `AxeSystem.PaceFactor` already reads live fire rate. Use `Assets/_Project/Tests/Core/Progression/PathFlowTests.cs` and `Tests/Core/Combat/SkillRunnerTests.cs` as fixture references. Run the mapped local Unity Editor against this task's worktree, inspect the fresh XML and distinguish t1 baseline issues from new failures.
