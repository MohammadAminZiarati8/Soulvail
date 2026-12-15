---
id: 01M9TW3N9JPP3Q94TD2B0NKDMD
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 14
slug: verify-active-combinations
title: Exercise all combat combinations through SkillRunner
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testCategory AxeMasterCombat -testResults
        Logs/AxeMasterCombat.xml
      timeoutSec: 510
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs
        Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs
        Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs
      timeoutSec: 75
      expectExitCode: 0
  checks:
    - Fresh filtered NUnit results contain the new game combat, defense and pure
      runner cases with no skipped combination groups.
    - The three authored actives and Pounce obey simultaneous Auto spacing,
      direct-cast eligibility and running cooldown preservation.
    - Density, movement, recall and radius tests distinguish automatic
      conditions from damage eligibility.
    - Overlapping Swift Hands, Rhythm, Storm, Long Arc and Splitter preserve
      independent expiry, fixed hover duration and the ordinary pair limit.
    - Light, resistant and protected targets demonstrate the existing defense
      rules, Mark and Hound behavior, single death attribution, eligible XP and
      zero-XP boss summons.
    - The tests remain deterministic and do not write to the owner's profile or
      checkpoint.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
requires: []
touches:
  - Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs
needs: []
needsUserInput: false
---

# Exercise all combat combinations through SkillRunner

## Goal
Verify the installed Axe Master skills and run composition together through deterministic combat tests covering FR-2, FR-6 through FR-13, FR-17, FR-19 and FR-24.

## Scope
- Add `Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs` and `AxeMasterDefenceTests.cs` with metadata. Extend `Tests/Core/Combat/SkillRunnerTests.cs` for uncovered interactions. Apply NUnit category `AxeMasterCombat` to new fixtures and runner cases. Keep asset access in Tests/Game and pure runner tests in Tests/Core.
- Use t30's `Data/Paths/AxeMaster.asset`, `Data/Characters/Beastmaster.asset`, twenty rank definitions and Boot composition. Use seeded `RunSession` instances, production `SkillRunner`, registered effects and controlled `WorldSnapshot` steps. Learn through progression commands. Record events and intents with stable enemy IDs, explicit positions, eligibility, simulated times and tolerant float comparisons independent of render frame rate.
- **Casting and cooldowns.** Verify Hurl, Whirling Axes and Axe Storm each become Auto once when learned. Include Pounce with its marked-target condition. With simultaneous triggers, verify at most one automatic cast per tick and a 0.5 s gap after any cast. Check independent modes, ready direct casts in Auto and Manual below automatic thresholds when otherwise usable, suppression of unlearned or cooling skills, and no extra casts on mode switches or upgrades. Check Hurl's 10→8 s and Whirling Axes' 12→9 s upgrades preserve running cooldowns and affect the next cast.
- **Hurl.** Test two versus three eligible enemies, including live range beyond 8 m with Long Arc and excluded targets. Verify density over isolated preference and approved target priority then distance tie-breaks. Check an open 10 m trajectory, no outbound damage, four spin hits over 1.5 s, the 2 m versus 2.5 m radius, +25% rank-2 scaling and one return hit per eligible enemy. Exercise overlap with the ordinary pair and verify Hurl never advances Splitter or consumes its pair.
- **Whirling Axes.** Check one versus two eligible enemies within 2.5 m, an enemy between 2 and 2.5 m contributing only to the trigger, and the exact 2 m damage boundary. Exercise movement at full speed during the 1.5 s spin, three then four hits of 0.8× weapon damage on a target remaining inside, light-only displacement to 2.5 m and normal launch resumption. Begin while the pair is outbound, hovering or returning and confirm recall causes no extra hits, duplicate ordinary axes or stranded hand state.
- **Combined modifiers.** At each Storm rank verify zero versus one eligible enemy, the fixed 30 s cooldown, 6/8/8 s duration, doubled otherwise applicable throw and flight speeds and the last rank's +30% axe-only damage. Combine Swift Hands, capped or refreshing Battle Rhythm, Long Arc and a heavy Splitter pair. Test Rhythm expiring during Storm and Storm expiring first. Verify actual throw cadence still waits for both catches and the interval, hover duration stays fixed, and each effect removes only its contribution. Check separate hover, outbound and return passes, Cleaving Return and an independent Hurl or moving spin during Storm.
- **Defenses and attribution.** Exercise light, non-light, elite and protected boss targets using existing eligibility, guard, damage-taken, immunity and phase rules. Assert resisted displacement, valid-hit Mark refresh to 4 s, retained Hound target priority and unaffected Hound damage. Verify qualifying ordinary, hover, Hurl and Whirling kills grant one Rhythm stack per defeated enemy, including simultaneous kills and cap refresh. Companion kills grant none. Check one death and one eligible XP/progression credit for overlapping lethal hits and zero XP for boss summons. Include disappearance or defeat of a selected target and interrupted attack cleanup.
- Reuse lower-level formula tests. Focus on interactions between authored skills, runner, combat and defenses. Tests only. Exclude production, content, controls, rendering, balance, checkpoint and profiling changes. Report reproducible failures without weakening expectations.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view and the local Unity Test Runner. Use NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5, EditMode tests, existing PlayMode tests and Unity Editor gameplay review conventions. Exercise Soulvail.Core in pure C# 10, System.Numerics, AxeSystem, PlayerCombat, SkillRunner and PetSystem with VContainer 1.19.0, Soulvail.Core RunSession, BootScope, RunScope and DomainEventHub. Use Unity ScriptableObject, SkillDefinition, PathDefinition, PathSpec, ContentId and PathFlow. Respect Unity Physics 3D and Unity AI Navigation 2.0.14 adapters and Soulvail.Core System.Numerics geometry. Use Unity Profiler, Unity Console and Soulvail AllocationAssert where relevant to existing diagnostics. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and 4, `Docs/CoreCombat.md` §§3–6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3–4, 8–11 and 15 and `Docs/GameDesign.md` §§5, 9 and 12. The current main-only and landscape decisions apply. “Auto casts wait 0.5 s after any cast; manual requests bypass the gap.” Respect simulation tick order, XZ perception, read-only RunState, named random streams and the original EnemySystem damage and death drains. No Unity dependencies in core tests.

## Acceptance
Run category and formatting checks. Verify all three files execute deterministic cases covering installed effects, rank transitions, cooldowns, timing boundaries, defenses and attribution. Report counts and failures with seed, ranks, timestep and observed values separately from baseline issues.

## Hints
Under `Assets/_Project/`, use `Tests/Game/Authoring/PackleaderPathTests.cs` for Boot helpers, `Tests/Game/Content/CampaignProgressionTests.cs` for XP and stage fixtures and `Tests/Core/Combat/SkillRunnerTests.cs` for runner behavior. Reference t22 lifecycle and t19–t21 mechanic tests. Inspect `Core/Run/RunSession.cs` and `RunState.cs` for `CastSkillNow`, `SetAutoCast`, readiness, flight and timing. Use snapshots instead of wall-clock waits. Use t1's `Unity` binary or TestRunnerApi with the same category in an open worktree. Verify fresh XML. Never use `unity command run_tests`.

## Report — attempt 1 (2026-12-15T06:27:00.198Z)

- Outcome: done — verified
- Sessions: `01a27856-39f3-7e90-96d5-b62617a55e1a` · cost $1.1665 (list price)
- Reported status: done
- Summary: Added deterministic SkillRunner coverage using the shipped Beastmaster and all 20 Axe Master ranks. Fresh Unity 6000.3.23f1 results show 38 passing category cases with zero failures or skips across both game fixtures and the pure runner fixture. They verify simultaneous Auto spacing with Pounce, direct casts and cooldown preservation, Hurl targeting and return hits, Whirling Axes movement and recall, and independent Storm and Rhythm expiry with Swift Hands, Long Arc and Splitter. They also verify defenses, Mark refresh, Hound damage, single death and XP credit, and zero XP from boss summons. The fixtures use seed 7, a 1/32-second simulation step and in-memory run data, leaving the owner's profile and checkpoint untouched. All 221 targeted regression cases and the formatting check passed.
- Changed files: `Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs`, `Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs.meta`, `Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs`, `Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs.meta`, `Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml -logFile Logs/AxeMasterCombat-editor.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter 'AxeMasterLifecycleTests;HurlTests;WhirlingAxesTests;AxeStormTests;BattleRhythmTests;SkillRunnerTests;AxeMasterProgressionTests;AxeMasterCombatTests;AxeMasterDefenceTests' -testResults Logs/AxeMasterCombat-regression.xml -logFile Logs/AxeMasterCombat-regression.log`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs`, `git diff --check`
- Tests: 221 passed, 0 failed, 0 skipped
- Commit message: test(combat): cover authored Axe Master skill combinations
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml — the default PATH selects the Unity management CLI, which rejects -batchmode before running tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml (failed before the change too, 2.7 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Content/AxeMasterCombatTests.cs Assets/_Project/Tests/Game/Content/AxeMasterDefenceTests.cs Assets/_Project/Tests/Core/Combat/SkillRunnerTests.cs (exit 0, 1.5 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmd.
- Context pack: ~10387 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCombat -testResults Logs/AxeMasterCombat.xml` failed on the work before this task's change too (`5940039f7e94`): not this task's failure.
- Commit `d599fa6d91f9` on `phase/03-playable-axe-master`: test(combat): cover authored Axe Master skill combinations.
