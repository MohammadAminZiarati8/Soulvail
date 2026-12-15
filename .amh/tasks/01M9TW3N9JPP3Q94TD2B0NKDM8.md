---
id: 01M9TW3N9JPP3Q94TD2B0NKDM8
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 9
slug: whirling-axes-rank-assets
title: Author Whirling Axes' three ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter
        Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults
        Logs/WhirlingAxesAuthoringTests.xml
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - The filtered fixture executes and passes with no missing scripts, null
      effects or unresolved sprite references after Unity reimport.
    - The three ranks resolve to one active with the correct close-enemy
      condition and effective cooldown progression.
    - The trigger description distinguishes the automatic count radius from the
      damage radius in both localization tables.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9TW3N9JPP3Q94TD2B0NKDKZ
  - 01M9TW3N9JPP3Q94TD2B0NKDM1
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset
  - Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-10
  - FR-13
---

# Author Whirling Axes' three ranks

## Goal
Supply one learnable Whirling Axes active and its two consecutive upgrades for FR-5, FR-10 and FR-13, ready for the level-17 Axe Master row.

## Scope
- Author `WhirlingAxes.asset`, `WhirlingAxes2.asset` and `WhirlingAxes3.asset` under `Assets/_Project/Data/Skills/AxeMaster/`, each with a stable unique `.meta` GUID. Follow the existing kebab-case skill ID and numbered rank conventions, aligned with t4's localization keys.
- Rank 1 is the sole `SkillKind.Active`. Use t20's `Game/Authoring/WhirlingAxesDefinition.cs` as a referenced rank-local `_onCast` sub-asset. Bind the existing runtime contract for a 1.5-second moving spin, three hits at 0.8× weapon damage within 2 m and outward displacement of light enemies to 2.5 m. Base cooldown is 12 seconds.
- Author exactly one trigger clause using the eligible-enemy-within-2.5-m field supplied by t18, `TriggerComparison.AtLeast` and threshold 2. Use t18's `TriggerText` mapping. Keep the 2.5 m detection radius independent of the 2 m damage radius. Auto is the existing SkillRunner default.
- Ranks 2 and 3 are `SkillKind.Upgrade` nodes linked through `_parent` to their immediate predecessors. Rank 2 raises hits from three to four using the learned parameter consumed by t20. Rank 3 uses `ModifySkillCooldownDefinition` targeting the root active's stable ID to change 12 seconds to 9 seconds. Preserve all earlier effects. Put upgrades in their own `_effects` sub-assets. Do not duplicate the active, trigger or cast handler.
- Bind the t15 `Icon_WhirlingAxes.png` sprite to every rank. Use unique name and description keys from t4's English and Pseudo assets. Leave Pact fields disabled. The path asset in t30 owns the level gate.
- Add `WhirlingAxesAuthoringTests.cs` with metadata. Load the three real assets directly, convert them and verify kinds, identity, parent order, icon, both locales, trigger truth at counts 1 and 2, the cast definition and cumulative hit/cooldown progression. Verify the cooldown modifier resolves to the root and leaves one active identity.
- Keep combat execution, recall, movement, path installation, UI and shared tables outside this task.

## Directives
Use Unity ScriptableObject with SkillDefinition, PathDefinition, PathSpec, ContentId and PathFlow. Use Soulvail TableLocalizer, LocalizationTable ScriptableObject and LocKey. Preserve the active identity used by Soulvail LocalJsonSaveStore and RunSnapshot v8. Verify through NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5 and Unity Test Runner EditMode tests. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Package Manager, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.7 and 4 and `Docs/Architecture.md` §§9–11, 13 and 15. Follow the approved main-only instruction over historical branch references. The trigger in §3.7 is “Whirling Axes — at least 2 within 2.5 m”. Conditions are pure predicates over the typed CombatBlackboard. Static authoring data converts to immutable core specs at boot. Preserve the existing active's cooldown and manual identity across upgrades.

## Acceptance
Run the focused Unity EditMode fixture and formatting command. Confirm imported rank data yields three hits and 12 seconds, four hits and 12 seconds, then four hits and 9 seconds. The root must trigger at two eligible nearby enemies and stay ready with one. Both languages must resolve every authored rank key and the trigger phrase. Check the fresh test XML for executed cases and report actual counts.

## Hints
All following paths are beneath `Assets/_Project/`. Use `Data/Skills/Packleader/Frenzy.asset` and `Frenzy2.asset` for the Active/Upgrade structure, and `Game/Authoring/SkillDefinition.cs` and `ModifySkillCooldownDefinition.cs` for field semantics. `_parent` is an asset reference, whereas the cooldown effect's `_skillId` is the root ID string. Use t18's `Core/Content/TriggerSpec.cs`, `Core/Content/TriggerText.cs` and `Core/Combat/CombatBlackboard.cs`, t20's `Core/Effects/WhirlingAxes.cs` and `Tests/Core/Effects/WhirlingAxesTests.cs`, t4's `Data/Localisation/English.asset` and `Pseudo.asset`, and t15's `Art/UI/Icons/Icon_WhirlingAxes.png.meta`. Use `ToSpec()` and inspect embedded objects with `AssetDatabase.LoadAllAssetsAtPath`. Resolve `Unity` to the Editor binary identified by t1. If this worktree is already open, use the documented TestRunnerApi route with the same filter. Avoid `unity command run_tests`.

## Report — attempt 1 (2026-12-15T01:30:54.427Z)

- Outcome: done — verified
- Sessions: `01a2774c-6f63-7650-b04d-6416d238cd8f` · cost $2.2113 (list price)
- Reported status: done
- Summary: Authored all three Whirling Axes ranks with one active identity, linked upgrades, stable GUIDs and the existing sprite. Verified progression of 3 hits/12 seconds, 4 hits/12 seconds and 4 hits/9 seconds. Auto-cast stays ready at one eligible enemy and triggers at two within 2.5 m. English and Pseudo distinguish that range from the 2 m damage radius. Unity reimport confirmed no missing scripts, null effects or unresolved sprites. All 7 focused tests and all 89 tests in the related suite passed. Formatting passed. Used the pinned Editor outside the sandbox after licensing timed out. Existing harness changes were untouched.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset`, `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset`, `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset`, `Assets/_Project/Data/Skills/AxeMaster/WhirlingAxes3.asset.meta`, `Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode WhirlingAxesAuthoringTests WhirlingAxesTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 89 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all three Whirling Axes ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml — PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed all seven focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml (failed before the change too, 7.2 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/WhirlingAxesAuthoringTests.cs (exit 0, 1.3 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm8.
- Context pack: ~11501 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml` failed on the work before this task's change too (`356f3f04d4c3`): not this task's failure.
- Commit `4cbf243d5815` on `phase/03-playable-axe-master`: feat(skills): author all three Whirling Axes ranks.
