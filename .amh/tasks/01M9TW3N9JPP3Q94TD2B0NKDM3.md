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

## Report — attempt 1 (2026-12-14T23:47:30.981Z)

- Outcome: done — verified
- Sessions: `01a276e3-42d3-70b3-9e5f-1b7496a5be6e` · cost $8.9977 (list price)
- Reported status: done
- Summary: Integrated Axe Master combat into RunSession with shared kill attribution, Storm damage, automatic casting, cooldowns, stage cleanup and checkpoint restoration. The focused fixture uses real handlers and a constructed catalog without requiring installed Axe Master assets. Verified the documented tick, cleanup, restore and end ordering. RunState exposes immutable readings, while save DTOs, Unity composition, sound and input adapters remain compatible. All 12 lifecycle tests, 537 expanded EditMode tests and 31 PlayMode tests passed. Formatting and allocation checks passed.
- Changed files: `Assets/_Project/Core/Combat/AxeHitResolver.cs`, `Assets/_Project/Core/Combat/AxeMasterCombat.cs`, `Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta`, `Assets/_Project/Core/Combat/PlayerCombat.cs`, `Assets/_Project/Core/Run/RunSession.cs`, `Assets/_Project/Core/Run/RunState.cs`, `Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs`, `Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta`, `Docs/Invariants.md`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile -`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile - (pinned Unity 6000.3.23f1 Editor first on process PATH)`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Run.AxeMasterLifecycleTests`, `dotnet run --file Tools/UnityChecks.cs -- EditMode Soulvail.Tests.Core.Run.AxeMasterLifecycleTests AxePairTests AxeCoverTests AxeSystemTests AxeHitResolverTests BattleRhythmTests SplitterTests LongArcTests AxeTriggerTests HurlTests WhirlingAxesTests AxeStormTests SkillRunnerTests PounceTests PathFlowTests RunSessionFinishTests RunSessionResumeTests WildSwapTests RunSessionTests StatusBoardTests PetSystemTests PetArenaHuntTests PackHoundTests HowlTests FrenzyTests HawkSystemTests PackleaderPathTests SaveMigrationTests SkillArcTests RunPauseTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode FrameOrderTests SaveShelterTests`, `dotnet format whitespace --folder --include Assets/_Project/Core/Run/RunSession.cs`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Run/RunSession.cs Assets/_Project/Core/Run/RunState.cs Assets/_Project/Core/Combat/AxeMasterCombat.cs Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/SkillRunner.cs Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeHitResolver.cs`, `git diff --check -- Assets/_Project Docs`
- Tests: 12 passed, 0 failed, 0 skipped
- Commit message: feat(combat): integrate Axe Master into the run lifecycle
- Follow-up: The shared resolver in Assets/_Project/Core/Combat/AxeHitResolver.cs required a two-line change outside the listed paths to apply Storm exactly once across all axe contacts.
- Follow-up: Visual gameplay review awaits the later catalog installation and rendering tasks. Expanded test XML is retained under Logs/UnityChecks/93588073d3fb4cc7979d2ea7b4e65bd6 and Logs/UnityChecks/1a823fff47804844ac1d2f185a0ed53d.
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed the same arguments and UnityChecks independently confirmed all 12 tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile - (failed before the change too, 11.0 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Run/RunSession.cs Assets/_Project/Core/Run/RunState.cs Assets/_Project/Core/Combat/AxeMasterCombat.cs Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/SkillRunner.cs Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs (exit 0, 1.5 s)
- Guard warned: Edit — Assets/_Project/Core/Combat/AxeHitResolver.cs is outside the task's touches (Assets/_Project/Core/Run/RunSession.cs, Assets/_Project/Core/Run/RunState.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta, Assets/_Project/Core/Combat/PlayerCombat.cs, Assets/_Project/Core/Combat/AxeSystem.cs, Assets/_Project/Core/Combat/SkillRunner.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta, Docs/Invariants.md)
- Guard warned: Edit — Assets/_Project/Core/Combat/AxeHitResolver.cs is outside the task's touches (Assets/_Project/Core/Run/RunSession.cs, Assets/_Project/Core/Run/RunState.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta, Assets/_Project/Core/Combat/PlayerCombat.cs, Assets/_Project/Core/Combat/AxeSystem.cs, Assets/_Project/Core/Combat/SkillRunner.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta, Docs/Invariants.md)
- Guard warned: Edit — ProjectSettings/TimeManager.asset is outside the task's touches (Assets/_Project/Core/Run/RunSession.cs, Assets/_Project/Core/Run/RunState.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs, Assets/_Project/Core/Combat/AxeMasterCombat.cs.meta, Assets/_Project/Core/Combat/PlayerCombat.cs, Assets/_Project/Core/Combat/AxeSystem.cs, Assets/_Project/Core/Combat/SkillRunner.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs, Assets/_Project/Tests/Core/Run/AxeMasterLifecycleTests.cs.meta, Docs/Invariants.md)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm3.
- Context pack: ~10123 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Context watchdog: peak 181069 tokens of 258400 — flagged oversized (split it next time).
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile -` failed on the work before this task's change too (`546cb20bee3b`): not this task's failure.
- Commit `15c712b79713` on `phase/03-playable-axe-master`: feat(combat): integrate Axe Master into the run lifecycle.
- Changed outside `touches`: Assets/_Project/Core/Combat/AxeHitResolver.cs.
