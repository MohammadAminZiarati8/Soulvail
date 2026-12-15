---
id: 01M9TW3N9JPP3Q94TD2B0NKDKZ
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 0
slug: axe-cast-triggers
title: Add eligible-enemy counts for Axe Master automatic casts
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testCategory AxeMasterTriggers -testResults
        Temp/t18-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Combat/CombatBlackboard.cs
        Assets/_Project/Core/Combat/PlayerCombat.cs
        Assets/_Project/Core/Content/TriggerSpec.cs
        Assets/_Project/Core/Content/TriggerText.cs
        Assets/_Project/Tests/Core/Content/TriggerTextTests.cs
        Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs
        Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Confirm the fresh EditMode result includes the new combat fixture and the
      modified trigger mapping and authoring assertions.
    - Confirm both language tables render the intended range and 2.5 m
      conditions without a raw key or unresolved placeholder.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKM
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Core/Combat/CombatBlackboard.cs
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Content/TriggerSpec.cs
  - Assets/_Project/Core/Content/TriggerText.cs
  - Assets/_Project/Tests/Core/Content/TriggerTextTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs.meta
  - Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/CombatBlackboard.cs
  - Assets/_Project/Core/Combat/PlayerCombat.cs
  - Assets/_Project/Core/Content/TriggerSpec.cs
  - Assets/_Project/Core/Content/TriggerText.cs
  - Assets/_Project/Tests/Core/Content/TriggerTextTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs
  - Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs.meta
  - Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs
needs: []
needsUserInput: false
covers:
  - FR-7
  - FR-10
  - FR-13
---

# Add eligible-enemy counts for Axe Master automatic casts

## Goal
Give the existing automatic casting system the two enemy counts needed by FR-7, FR-10 and FR-13. Make the same conditions available to the localized Skills presenter.

## Scope
- Consume t8's live acquisition reach and eligibility rules in `Assets/_Project/Core/Combat/AxeTargeting.cs` and `PlayerCombat.cs`. Consume t4's trigger keys in `Assets/_Project/Data/Localisation/English.asset` and `Pseudo.asset`.
- Append two distinct `TriggerField` members after the existing members. Expose eligible enemies within current axe acquisition reach and eligible enemies within 2.5 m as integer fields on `CombatBlackboard`. Clear both in `Reset` and overwrite them each combat tick, including empty encounters.
- Extend the existing candidate census in `PlayerCombat.UpdateBlackboard`. Use XZ distance, inclusive radius boundaries and the same alive, targetability, vulnerability, visibility and cover rules as t8. Keep the two radii independent. Preserve the existing counts consumed by other heroes, Packleader and Pounce.
- Add both reads to `TriggerClause.IsMet`. Map both comparisons of each field through `TriggerText.KeyFor` and use `TriggerUnit.Count`. Preserve existing serialized field and comparison ordinals. Keep the condition as authored data so Hurl can use AtLeast 3, Whirling Axes AtLeast 2 nearby and Axe Storm AtLeast 1 in range.
- Extend the explicit `Written` list and its writer comments in `ContentValidationTests`. Update the two existing 28-pair assertions to 32 pairs for 16 fields and two comparisons. Add focused tests for the actual writer, reset, comparison and localization mappings. Assign the NUnit category `AxeMasterTriggers` to the new fixture and the relevant trigger comparison, writer coverage and English resolution tests so one local command selects the changed behavior.
- Leave skill assets, cast handlers, HUD controls and catalog installation to their owning tasks.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, System.Numerics, Unity Physics 3D through existing perception adapters, Unity ScriptableObject, Soulvail TableLocalizer and NUnit through Unity Test Framework 1.6.0. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §3.7 and §4, `Docs/CoreCombat.md` §3 and §6.4, `Docs/Invariants.md` §§18.1–18.4, `Docs/Architecture.md` §9 and `Docs/GameDesign.md` §5. Follow the approved main-only directive over older workflow instructions. Triggers are pure predicates over the typed blackboard. Core owns the decision and allocates nothing during the census.

## Acceptance
The selected EditMode tests must prove the inclusive 2.5 m boundary, live acquisition at 8, 9 and 10 m, threshold transitions at 0/1, 1/2 and 2/3, exclusion of ineligible candidates and removal of stale counts. Verify a target between 2 and 2.5 m contributes to the close trigger. Both new fields must support Below and AtLeast, resolve meaningful text in both tables and leave pre-existing clauses unchanged. Confirm a fresh XML result with nonzero executed tests and no new failures. The format command covers changed C# only.

## Hints
Follow `Assets/_Project/Core/Combat/PlayerCombat.cs` methods `BuildCandidates` and `UpdateBlackboard` and `Assets/_Project/Core/Content/TriggerSpec.cs`. The candidate buffer retains some dead agents for retargeting. Its length alone is insufficient. `Assets/_Project/Tests/Core/Content/SkillSpecTests.cs` already walks all trigger fields. Reuse t4's exact keys without editing either shared table. Use the local Unity Editor executable identified in `.amh/context/repo-map.md` for the batch command in this task's worktree. `Unity` denotes the Editor executable, distinct from the open-Editor pipeline CLI. Keep XML under `Temp` and report counts and failed names against t1's baseline.

## Report — attempt 1 (2026-12-14T22:29:48.804Z)

- Outcome: done — verified
- Sessions: `01a276a4-fe42-7d90-8dba-0d58693c8142` · cost $2.7288 (list price)
- Reported status: done
- Summary: Added independent eligible-enemy counts for live axe reach and the inclusive 2.5 m radius. Both support Below and AtLeast comparisons while preserving existing trigger behavior and serialized ordinals. Fresh EditMode XML confirms all 16 focused tests passed, including combat, trigger mapping, writer coverage and localization assertions. English and Pseudo both resolve the intended conditions without raw keys or unresolved placeholders. All 141 additional regression tests and the formatting check passed.
- Changed files: `Assets/_Project/Core/Combat/CombatBlackboard.cs`, `Assets/_Project/Core/Combat/PlayerCombat.cs`, `Assets/_Project/Core/Content/TriggerSpec.cs`, `Assets/_Project/Core/Content/TriggerText.cs`, `Assets/_Project/Tests/Core/Content/TriggerTextTests.cs`, `Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs`, `Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs.meta`, `Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile -`, `Unity 6000.3.23f1 Editor with process-local PATH override, using the same acceptance arguments`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter 'Soulvail.Tests.Core.Content.SkillSpecTests;Soulvail.Tests.Core.Combat.AxePairTests;Soulvail.Tests.Core.Combat.PlayerCombatTests;Soulvail.Tests.Core.Effects.PounceTests;Soulvail.Tests.Game.Authoring.PackleaderPathTests;Soulvail.Tests.Game.Authoring.AxeMasterLocalisationTests' -testResults Temp/t18-regression.xml -logFile -`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/CombatBlackboard.cs Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Content/TriggerSpec.cs Assets/_Project/Core/Content/TriggerText.cs Assets/_Project/Tests/Core/Content/TriggerTextTests.cs Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs`, `git diff --check -- Assets`
- Tests: 141 passed, 0 failed, 0 skipped
- Commit message: feat(combat): count eligible enemies for Axe Master triggers
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Unity 6000.3.23f1 Editor passed all 16 focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile - (failed before the change too, 7.3 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Combat/CombatBlackboard.cs Assets/_Project/Core/Combat/PlayerCombat.cs Assets/_Project/Core/Content/TriggerSpec.cs Assets/_Project/Core/Content/TriggerText.cs Assets/_Project/Tests/Core/Content/TriggerTextTests.cs Assets/_Project/Tests/Core/Combat/AxeTriggerTests.cs Assets/_Project/Tests/Game/Authoring/ContentValidationTests.cs (exit 0, 1.5 s)
- Created phase/03-playable-axe-master from phase/02-returning-axes-and-tree.
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdkz.
- Context pack: ~9458 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile -` failed on the work before this task's change too (`2b3b774d7cc2`): not this task's failure.
- Commit `e25b6d0ad40d` on `phase/03-playable-axe-master`: feat(combat): count eligible enemies for Axe Master triggers.
