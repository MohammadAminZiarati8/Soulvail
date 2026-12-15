---
id: 01M9TW3N9JPP3Q94TD2B0NKDKM
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 1
slug: live-axe-targeting
title: Use live axe reach and actual target distance
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/PlayerCombat.cs
        Assets/_Project/Core/Combat/Targeter.cs
        Assets/_Project/Core/Combat/TargetScorer.cs
        Assets/_Project/Core/Combat/AxeTargeting.cs
        Assets/_Project/Tests/Core/Combat/AxePairTests.cs
        Assets/_Project/Tests/Core/Combat/TargeterTests.cs
        Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testCategory AxeLiveTargeting -testResults
        Logs/t8-editmode.xml -logFile Logs/t8-unity.log
      timeoutSec: 530
      expectExitCode: 0
  checks:
    - The fresh filtered result includes AxePairTests, TargeterTests and
      TargetScorerTests with no new failures.
    - With a nearer ordinary enemy and a farther eligible warding priest
      present, valid explicit focus wins. Clearing focus selects the active
      warding priest.
    - Breaking the ward restores nearest-eligible selection without stale
      priority. A dead, hidden, covered, untargetable or out-of-reach warding
      priest cannot displace an eligible ordinary enemy or receive a throw.
    - A shining Glassback remains eligible for ordinary auto-aim and focus
      without gaining priority. PlayerCombat launches at it both when already
      shining at acquisition and when shine begins before the damage frame.
      Range and cover exclusions still apply.
    - During shine, axe hits leave Glassback HP unchanged. Closely spaced pair
      hits reflect only one glass bolt, and a subsequent hero weapon hit after
      the 0.4-second interval can reflect again while shine remains active.
    - Without overriding focus or an eligible warding priest, the nearest
      eligible enemy wins regardless of numeric threat priority, elite or
      finisher bonuses and incumbent hysteresis. Exact distance ties favor the
      lowest id.
    - Live reach includes targets exactly at 8, 9 and 10 m under the
      corresponding modifiers and excludes targets just beyond each boundary.
      Removing the modifier immediately restores ordinary launch limits.
    - A session-level distant throw at a damageable target records both outbound
      hits using the target's actual position. Nearby throws retain the spread
      cap and full-range travel. Failed launches do not update
      LastThrowTargetId.
    - Focus grace, blocked feedback, stationary launch, pair return gating,
      selection cadence and zero-allocation behavior remain intact. Existing
      non-axe weighted scoring and focus tests retain their original assertions.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Combat/Targeter.cs
  - Assets/_Project/Core/Combat/TargetScorer.cs
  - Assets/_Project/Core/Combat/AxeTargeting.cs
  - Assets/_Project/Core/Combat/AxeTargeting.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxePairTests.cs
  - Assets/_Project/Tests/Core/Combat/TargeterTests.cs
  - Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Combat/Targeter.cs
  - Assets/_Project/Core/Combat/TargetScorer.cs
  - Assets/_Project/Core/Combat/AxeTargeting.cs
  - Assets/_Project/Core/Combat/AxeTargeting.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxePairTests.cs
  - Assets/_Project/Tests/Core/Combat/TargeterTests.cs
  - Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs
needs: []
needsUserInput: false
covers:
  - FR-6
  - FR-12
  - FR-24
---

# Use live axe reach and actual target distance

## Goal
Make Beastmaster's ordinary returning axes honor player focus, Sunscar warding-priest priority and nearest-enemy selection. Use live reach and actual target distance so both axes can hit. Preserve the shining Glassback trap and other FR-17 encounter rules while implementing FR-6, FR-12 and FR-24.

## Scope
- Use the combat assembly, test procedure and baseline from onboarding task `01M9TW3N9JPP3Q94TD2B0NKDKC` through `.amh/context/repo-map.md`, `.amh/progress.md` and `CLAUDE.md`.
- Inspect `Assets/_Project/Data/Characters/Beastmaster.asset` and the `PlayerCombat` → `Targeter` → `TargetScorer` → `AxeSystem.TryThrowPair` flow. Both authored ranges are 8 m. Use live `Weapon.Range`, including modifiers, without changing assets or depending on new rank enum members.
- Introduce a pure `AxeTargeting` helper for finite live reach and XZ eligibility reusable by later triggers and Hurl. Distinguish aim feedback, launch eligibility and damage resolution. Require living, visible, uncovered targets within inclusive live reach. Preserve existing targeting vulnerability filters and the Glassback exception below.
- Before and after specialization, honor valid explicit focus first. Otherwise prioritize an eligible priest actively channeling the Sunscar Hierophant's ward, even over closer enemies. Otherwise select the nearest eligible enemy. Within a tier, use horizontal distance and lowest enemy id for exact ties.
- Read `TargetCandidate.IsPriorityTarget` from `PlayerCombat.Gather` via `EnemyAgent.IsWarding` at each selection. When the tether breaks or the priest becomes ineligible, restore nearest-eligible selection absent valid focus. A former priest remains an ordinary candidate if eligible. Preserve the tether and boss damage reduction. Exclude numeric threat priority, elite and finisher bonuses and incumbent hysteresis from ordinary axe ranking. Keep Hurl's density selection independent.
- Keep a shining Glassback eligible for automatic selection, focus and damage-frame launch validation under normal range, visibility and cover rules. Shine grants no priority. Do not reject it based on damage immunity. Let the existing hit path block damage and reflect hero weapon hits, including axes, at most once per 0.4 s. Preserve other enemies' targeting exclusions and blocked feedback.
- Apply live reach to selection, immediate out-of-range retargeting, focus retention and launch eligibility. Preserve cadence, deferred commands and the two-second focus grace period. Never launch outside reach during grace. If all candidates are blocked, retain nearest blocked feedback without attacking. Nonpositive or nonfinite reach must prevent launches and invalid arithmetic.
- Preserve non-axe `TargetingSpec.AcquireRange`, weighted scoring, priority, vulnerability filters, bonuses, hysteresis and deterministic ties. Keep returning-axe blackboard acquisition consistent with live reach while preserving fixed-radius readings and other weapon semantics. Leave new automatic-cast fields to axe-cast-triggers.
- On the damage frame, revalidate eligibility using current enemy facts and live reach. Resolve the target's world position from the supplied registry span and pass it to `TryThrowPair` instead of `playerPosition + FaceDirection`. Preserve spread, full-range turn point, stationary launch, pair availability, fire interval and damage calculation. Skip invalid launches and update `LastThrowTargetId` only after success.
- Extend `AxePairTests`, `TargeterTests` and `TargetScorerTests`. Use allocated-once buffers without LINQ or closures in tick paths. Leave `AxeSystem.cs`, rank assets, triggers, enemy AI, encounter mechanics, animation, cover adapters and combat balance unchanged.

## Directives
Use Unity 6.3 (6000.3.23f1), IL2CPP and Android ARM64. Implement in Soulvail.Core in pure C# 10 with System.Numerics, PlayerCombat and AxeSystem. Preserve VContainer 1.19.0, Unity Physics 3D, Unity AI Navigation 2.0.14 and Unity Input System 1.20.0. Use NUnit through Unity Test Framework 1.6.0, Unity Test Runner, Unity Profiler and Soulvail AllocationAssert. Use the Existing single Unity project with Git base branch main and dotnet format. Preserve compatibility with Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer and Soulvail LocalJsonSaveStore.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §3.6, `Docs/CoreCombat.md` §§3.1–3.6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3–4 and `Docs/GameDesign.md` §§5.4, 8.9 and 9.5. Preserve XZ perception, the 3D line-of-sight adapter exception and the cadence accumulator across immediate retargets. Apply the main-only directive.

`Docs/GameDesign.md` §8.9 defines the Glassback exception.

> It stays a valid auto-aim target on purpose: the trap is a gun that keeps firing. Every hit from the **hero's own weapon** (arrow, Killshot, axe, swing, charge) sends back **one glass bolt**, at most one per **0.4 s**.

`Docs/GameDesign.md` §9.5 defines ward priority.

> The priest channels a visible tether that halves incoming boss damage and gives the priest priority in auto-aim.

## Acceptance
Add category `AxeLiveTargeting` to all three fixtures. Verify focus beats a farther warding priest who beats a nearer ordinary enemy. Clear focus, break the ward and independently test dead, hidden, covered, untargetable and out-of-range priests. Verify ordinary bonuses cannot override distance and ties favor lowest id. Through `PlayerCombat`, acquire and launch at a shining Glassback, including shine beginning after acquisition. Assert unchanged HP, one reflected bolt for closely spaced pair hits and another eligible reflection after 0.4 s while shining. Test reach at and just beyond 8, 9 and 10 m with live modifiers. Verify both outbound hits against a damageable distant target, 0.25 m offset, 8° cap nearby and full-range travel. Check missing targets, movement, return gating, focus timing, blocked feedback, cadence, non-axe scoring and zero warmed-loop allocations. Compare fresh results and formatting with baseline.

## Hints
Read `AxeSystem.cs` for `PairHalfAngle`, `PairCloseOffset` and `toward`. `TickWeapon` receives the enemy span. Preserve `SelectNearest` callers needing blocked feedback. Inspect `IsWarding` and `IsWardPriest` for ward state. Reuse fixture patterns from `Tests/Core/Ai/GlassbackReflectTests.cs` for real shine and bolt observations. Direct pair tests miss the combat caller's bug. Run the mapped Editor or equivalent filtered TestRunnerApi request. Never use `unity command run_tests`.

## Report — attempt 2 (2026-12-14T20:46:54.304Z)

- Outcome: done — verified after fix round 1
- Sessions: `01a2763d-0b11-79a1-8b83-e53cbbb2b3b5`, `01a27645-7562-7f30-a830-9b74fa98fcf1` · cost $5.1869 (list price)
- Reported status: done
- Summary: Verified the inherited implementation with Unity 6000.3.23f1. All 89 focused tests passed across AxePairTests, TargeterTests and TargetScorerTests, alongside 330 broader regression tests and formatting checks. Confirmed focus overrides active ward priority, invalid or former warding priests lose priority, and ordinary targets rank by distance then lowest ID. Shining Glassbacks remain targetable, take no damage and respect the 0.4-second reflection interval. Live 8/9/10 m boundaries, modifier removal, both outbound hits, spread, full-range travel, failed-launch tracking, focus grace, blocked feedback, cadence, movement, return gating, non-axe scoring and zero warmed-loop allocations all passed. The original verification failure came from the bare Unity command resolving to the management CLI. The pinned Editor and repository launcher produced identical passing test names. Existing harness and VS Code changes were left untouched.
- Changed files: `Assets/_Project/Core/Combat/PlayerCombat.cs`, `Assets/_Project/Core/Combat/Targeter.cs`, `Assets/_Project/Core/Combat/TargetScorer.cs`, `Assets/_Project/Core/Combat/AxeTargeting.cs`, `Assets/_Project/Core/Combat/AxeTargeting.cs.meta`, `Assets/_Project/Tests/Core/Combat/AxePairTests.cs`, `Assets/_Project/Tests/Core/Combat/TargeterTests.cs`, `Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs`
- Commands run: `git status --short --branch`, `git diff`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Combat/Targeter.cs Assets/_Project/Core/Combat/TargetScorer.cs Assets/_Project/Core/Combat/AxeTargeting.cs Assets/_Project/Tests/Core/Combat/AxePairTests.cs Assets/_Project/Tests/Core/Combat/TargeterTests.cs Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log`, `dotnet run --file Tools/UnityChecks.cs -- --check EditMode AxePairTests TargeterTests TargetScorerTests`, `C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log`, `dotnet run --file Tools/UnityChecks.cs -- EditMode GlassbackReflectTests GlassbackShineTests HierophantBehaviourTests PetSystemTests WardenBehaviourTests AxeCoverTests AxePairTests AxeSystemTests CleavingReturnTests FocusResolverTests FocusTrackerTests PlayerCombatCoverTests PlayerCombatTests TargeterTests TargetScorerTests WeaponTests WildSwapTests`, `dotnet run --file Tools/UnityChecks.cs -- EditMode AxePairTests TargeterTests TargetScorerTests`, `PowerShell comparison of all 89 passing NUnit test names from the category and fixture runs`, `git diff --check -- Assets`
- Tests: 89 passed, 0 failed, 0 skipped
- Commit message: fix(combat): use live axe reach and actual target distance
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log — default PATH resolves the Unity management CLI, which rejects -batchmode before loading the project.
- Verification round 0: failed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Combat/Targeter.cs Assets/_Project/Core/Combat/TargetScorer.cs Assets/_Project/Core/Combat/AxeTargeting.cs Assets/_Project/Tests/Core/Combat/AxePairTests.cs Assets/_Project/Tests/Core/Combat/TargeterTests.cs Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs (exit 0, 26.8 s)
  - ✗ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log (exit 2, 1.8 s)
- Verification round 1: passed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Combat/Targeter.cs Assets/_Project/Core/Combat/TargetScorer.cs Assets/_Project/Core/Combat/AxeTargeting.cs Assets/_Project/Tests/Core/Combat/AxePairTests.cs Assets/_Project/Tests/Core/Combat/TargeterTests.cs Assets/_Project/Tests/Core/Combat/TargetScorerTests.cs (exit 0, 8.2 s)
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log (failed before the change too, 0.2 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-3 on task/01m9tw3n9jpp3q94td2b0nkdkm.
- Context pack: ~10783 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.
- Fix round 1 ran on ChatGPT 9 (gpt-6.3-astra) for ChatGPT 8: budget (ChatGPT 8): openai:five_hour at 99% >= 99%; paused until 2026-12-14T22:58:45.000Z.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log` failed on the work before this task's change too (`7fe9bb802f8e`): not this task's failure.
- Commit `9b0ef85406a6` on `phase/02-returning-axes-and-tree`: fix(combat): use live axe reach and actual target distance.
- Changed outside `touches`: .vscode/settings.json.
- Rebased task/01m9tw3n9jpp3q94td2b0nkdkm onto phase/02-returning-axes-and-tree (phase/02-returning-axes-and-tree moved while the task ran).
