---
id: 01M9TW3N9JPP3Q94TD2B0NKDKN
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 2
slug: axe-hit-resolution
title: Centralize qualifying axe hits and kill attribution
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/AxeSystem.cs
        Assets/_Project/Core/Combat/AxeHitResolver.cs
        Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs
        Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testCategory AxeDamageResolution -testResults
        Logs/t9-editmode.xml -logFile Logs/t9-unity.log
      timeoutSec: 540
      expectExitCode: 0
  checks:
    - The filtered result includes both changed fixtures and no new failures.
    - All axe damage still reaches EnemySystem through its hero-damage entry
      point. XP, death queues and rewards have no additional writer.
    - The new kill hook has run-local ownership and requires no subscription by
      core to DomainEventHub.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs.meta
  - Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs.meta
  - Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs
needs: []
needsUserInput: false
covers:
  - FR-2
  - FR-12
  - FR-17
---

# Centralize qualifying axe hits and kill attribution

## Goal
Give ordinary axes and upcoming Axe Master attacks one allocation-free damage path that honors defenses, refreshes Mark and attributes each confirmed axe kill once under FR-2, FR-12 and FR-17.

## Scope
- Use t1's `.amh/context/repo-map.md`, `.amh/progress.md` and `CLAUDE.md` to locate the existing combat, enemy, pet and reward paths and their verification baseline.
- Extract the outcome work from `Assets/_Project/Core/Combat/AxeSystem.cs` into `AxeHitResolver.cs` in the same folder. Keep the existing three-argument `AxeSystem` construction usable. Own or inject one resolver per axe-enabled run and make it reusable by skill handlers without static state, per-hit allocations or a second damage system.
- Give the resolver a typed input that distinguishes ordinary outbound and return hits from additional and skill hits. Keep sweep geometry, per-axe hit sets, three-distinct-enemy pass limits and event-specific visual identities with their producers. Return the actual `DamageResult` or an equally explicit readonly result so the producer can report the applied amount and decide any subsequent permitted displacement.
- Route each legitimate contact once through `EnemySystem.ApplyHeroDamage` with the current player and simulation time. Preserve existing hero-hit reflection, guard, damage-taken scaling, immunity, boss protection, phase and death behavior. Retain current weapon and level damage and apply ordinary return modifiers exactly once. Keep Cleaving Return's return-only damage and clamped slow with its existing duration and immunity handling. Avoid extending the ordinary return bonus to hover or unrelated attacks.
- Apply or refresh the authored Mark duration, normally 4 s, through `EnemySystem.Mark` for qualifying landed hits against surviving targets. Preserve zero-duration behavior and the existing enemy status rules. An attempted collision that deals no damage through protection must not manufacture a kill, slow or fresh Mark. Preserve the existing `AxeHit` applied amount and blocked feedback. Distinguish aim eligibility from physical contact with hidden enemies already reachable by an existing sweep.
- Provide a direct, optional, run-owned notification for a confirmed axe kill, for example a constructor-injected or once-bound `Action<float>` receiving simulated time. Invoke it exactly once when this damage call returns `Killed`. Allow later t12 and t22 wiring without a reference to their future types. Do not infer kill ownership from XP, the death queue or global enemy events. Existing `EnemySystem` alone pays XP, records deaths and applies normal kill consequences. Companion, summon and unrelated damage sources do not call the axe kill notification.
- Preserve `PlayerCombat.LastThrowTargetId` as the source for `PetSystem` targeting. Incidental pass and area victims must not replace the aimed target. Do not change the Hound, Wild Swap, Bond Barrier, actor counts, enemy behavior, reward logic or run composition.
- Add `AxeHitResolverTests` and extend `CleavingReturnTests`. Include paired hits against one victim, two distinct kills, an already-dead or missing target, hero-hit defenses, an ordinary active enemy, a protected boss, an eligible zero-XP boss summon, Mark refresh, return damage and slow, and a warmed allocation check. Keep old generic axe and Mark behavior covered.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Implement in Soulvail.Core in pure C# 10 using System.Numerics, AxeSystem, PlayerCombat and PetSystem. Preserve VContainer 1.19.0, RunSession and DomainEventHub ownership. Retain Unity Physics 3D and Unity AI Navigation 2.0.14 at the adapter boundary. Use NUnit through Unity Test Framework 1.6.0, Unity Test Runner and Soulvail AllocationAssert. Use the Existing single Unity project with Git base branch main and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–4, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3–4, 8 and 11, and `Docs/GameDesign.md` §§5 and 8. “Core never subscribes to its own events.” “`EnemyRegistry.Alive` means registered; check `IsAlive`.” Keep main as the sole working branch.

## Acceptance
Apply NUnit category `AxeDamageResolution` to the two changed fixtures. Verify lethal collisions issue one confirmed notification and one ordinary death and XP settlement, with no second credit from later overlapping contacts. Confirm protected contacts keep the enemy's established response and give no qualifying benefits. Verify Mark and Cleaving Return timing, immunity and zero steady-state allocations. Run the focused regression command and formatting check and compare fresh counts with t1.

## Hints
Read `Assets/_Project/Core/Ai/EnemySystem.cs` around `ApplyHeroDamage`, `ResolveDamage`, `Mark`, `Slow`, `SpawnSummon` and `DrainXp`. `Core/Combat/DamageResult.cs` exposes `Applied`, `Blocked` and `Killed`. See `Core/Ai/PetSystem.cs` for `FindQuarry` and `Tests/Core/Ai/MarkTests.cs`, `Tests/Core/Combat/AxeSystemTests.cs` for existing contracts. Use `SilentEvents` or preallocated test doubles for allocation measurements. Keep the event structs in `Core/Events/AxeEvents.cs` unchanged here so later flight work can extend them separately. Run the mapped Editor executable in an unlocked worktree or use the equivalent filtered TestRunnerApi submission for an open Editor.

## Report — attempt 1 (2026-12-14T20:35:06.551Z)

- Outcome: interrupted — paused by the budget during the session (openai:five_hour at 99% >= 99%)
- Sessions: `01a2763d-4b25-70a2-8e52-0935f39eace3` · cost $2.1321 (list price)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-4 on task/01m9tw3n9jpp3q94td2b0nkdkn.
- Context pack: ~10072 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 2 (2026-12-14T21:09:10.714Z)

- Outcome: done — verified; task/01m9tw3n9jpp3q94td2b0nkdkn conflicts with phase/02-returning-axes-and-tree in .vscode/settings.json: fix task 01M9V66MBC3Y6X4S25ARRV69Q7 merges it into phase/02-returning-axes-and-tree
- Sessions: `01a2765e-b049-75b3-be6e-ece0261e8052` · cost $2.2286 (list price)
- Reported status: done
- Summary: Centralized axe damage, Mark refresh, Cleaving Return and confirmed kill attribution in a run-owned AxeHitResolver. All qualifying damage uses EnemySystem.ApplyHeroDamage, with no additional XP, death queue or reward writer. The optional kill callback requires no DomainEventHub subscription. Both changed fixtures passed all 18 focused tests, including zero steady-state allocations. The broader regression run passed all 249 tests with no new failures. Formatting passed. Unity required the pinned Editor because the default CLI rejects batch mode.
- Changed files: `Assets/_Project/Core/Combat/AxeSystem.cs`, `Assets/_Project/Core/Combat/AxeHitResolver.cs`, `Assets/_Project/Core/Combat/AxeHitResolver.cs.meta`, `Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs`, `Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs.meta`, `Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs`
- Commands run: `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/AxeHitResolver.cs Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log (Unity 6000.3.23f1 Editor first on process PATH)`, `dotnet run --file Tools/UnityChecks.cs -- EditMode AxeSystemTests AxePairTests AxeCoverTests MarkTests PetSystemTests PetArenaHuntTests WildSwapTests BondBarrierTests GlassbackReflectTests GlassbackShineTests BulwarkBehaviourTests BossPhasesTests StalkerBehaviourTests EnemySystemTests AxeHitResolverTests CleavingReturnTests`, `git diff --check -- Assets`
- Tests: 249 passed, 0 failed, 0 skipped
- Commit message: refactor(combat): centralize axe damage and kill attribution
- Follow-up: Unity logged an unrelated Burst assembly-reference error for Unity.AI.Sound during startup. Both EditMode runs completed successfully.
- Follow-up: The pre-existing lane-specific .vscode/settings.json change was left untouched.
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log — default PATH resolves the separate Unity management CLI, which rejects -batchmode before loading the project. The pinned Editor passed all 18 tests.
- Verification round 0: passed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/AxeSystem.cs Assets/_Project/Core/Combat/AxeHitResolver.cs Assets/_Project/Tests/Core/Combat/AxeHitResolverTests.cs Assets/_Project/Tests/Core/Combat/CleavingReturnTests.cs (exit 0, 5.8 s)
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log (failed before the change too, 0.2 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-4 on task/01m9tw3n9jpp3q94td2b0nkdkn.
- Handed over from ChatGPT 8 to ChatGPT 7 at 2026-12-14T21:02:33.636Z: budget (ChatGPT 8): openai:five_hour at 99% >= 99%; paused until 2026-12-14T22:58:45.000Z.
- A fresh session: the session belongs to ChatGPT 8; the task continues on ChatGPT 7.
- Context pack: ~10067 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log` failed on the work before this task's change too (`7fe9bb802f8e`): not this task's failure.
- Changed outside `touches`: .vscode/settings.json.
- Kept the branch task/01m9tw3n9jpp3q94td2b0nkdkn.
- Rules recorded in `.amh/rules.md`: R3.
