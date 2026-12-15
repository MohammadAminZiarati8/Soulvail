---
id: 01M9TW3N9JPP3Q94TD2B0NKDM7
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 8
slug: battle-rhythm-rank-assets
title: Author Battle Rhythm's three ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter
        Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults
        Logs/BattleRhythmAuthoringTests.xml
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - The fresh Unity result contains executed BattleRhythmAuthoringTests with
      no failures or inconclusive cases.
    - All three assets retain their parent, icon and rank-local effect
      references after reimport.
    - The level-14 row can consume these definitions without a second active, an
      extra animal or a persistent speed bonus.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKR
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset
  - Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-9
---

# Author Battle Rhythm's three ranks

## Goal
Deliver the three purchasable Battle Rhythm ranks for FR-5 and FR-9 as validated Unity content ready for inclusion in the Axe Master path.

## Scope
- Create `BattleRhythm.asset`, `BattleRhythm2.asset` and `BattleRhythm3.asset` under `Assets/_Project/Data/Skills/AxeMaster/`, each with its own stable `.meta` GUID. Follow the existing `skill.packleader.frenzy` and `-2` numbering convention using the Axe Master namespace and the keys established by t4.
- Author one `SkillKind.Passive` root and two `SkillKind.Upgrade` nodes. Each upgrade references the immediately preceding `SkillDefinition` through `_parent`. Give every rank a distinct content ID, name key and description key. Reference t15's `Icon_BattleRhythm.png` on all three.
- Use t12's `Assets/_Project/Core/Combat/BattleRhythm.cs` and its learned stat addresses. Put referenced `ModifyStatDefinition` sub-assets inside their owning rank assets. Apply only the incremental changes required by the existing stat defaults. Successive purchases must yield caps of 3, 4 and 5, with +5% throw rate per qualifying kill and a shared 3-second refresh at every rank. Maximum bonuses are +15%, +20% and +25%.
- Keep the root and upgrades free of active blocks, cast effects, Pact variants, companion modifiers and permanent attack-speed bonuses. The runtime owns stack accumulation, attribution, expiry and cleanup. The level-14 gate belongs to the path row assembled in t30.
- Add `BattleRhythmAuthoringTests.cs` and its `.meta`. Load the actual assets directly so the checks work before t30 installs the path. Convert each via `ToSpec()`, check parentage, effect types, addresses, cumulative values, icons and localization. Exercise the learned parameters with the existing Rhythm implementation where its public API permits.
- Leave the character, path catalog, combat implementation, shared localization tables and other rank families untouched. Commit only this task's asset, test and metadata files.

## Directives
Use Unity ScriptableObject with SkillDefinition, ContentId, PathDefinition, PathSpec and PathFlow. Use Soulvail TableLocalizer with LocalizationTable ScriptableObject and LocKey. Preserve stable IDs for Soulvail LocalJsonSaveStore and RunSnapshot v8. Verify with NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5 and Unity Test Runner EditMode tests. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Package Manager, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and `Docs/Architecture.md` §§10–11, 13 and 15. Apply the approved main-only instruction and current requirements over historical workflow instructions. The character specification says “Each axe kill gives +5% throw rate for 3 s (refreshes), stacking to 3/4/5”. Keep authored definitions immutable at runtime. Unity assets reference effect objects and parent assets directly. Content identities are stable strings and player-facing text uses LocKey.

## Acceptance
The focused EditMode fixture must discover and pass tests for all three imported ranks, including cumulative cap behavior, unchanged bonus and duration, resolved English and Pseudo text and the real sprite. Confirm no missing scripts or broken sub-asset references after reimport. Run the file-scoped formatting check. Record test counts and failing names separately from t1's baseline.

## Hints
Use `Assets/_Project/Game/Authoring/SkillDefinition.cs`, `Game/Authoring/ModifyStatDefinition.cs`, `Data/Skills/Packleader/Frenzy2.asset` and `Tests/Game/Authoring/PackleaderPathTests.cs` beneath `Assets/_Project/` as references. Read t12's `Tests/Core/Combat/BattleRhythmTests.cs` for the actual modifier contract. Read t4's `Data/Localisation/English.asset` and `Pseudo.asset` and t15's `Art/UI/Icons/Icon_BattleRhythm.png.meta` for existing keys and references. Check sub-assets with `AssetDatabase.LoadAllAssetsAtPath` as well as `SkillDefinition.ToSpec()`. Use the local Editor executable mapped by t1 for `Unity` in the acceptance command, on the task worktree. If the same project is already open, use the documented TestRunnerApi route with the identical fixture filter and verify the fresh result XML. Never use `unity command run_tests` or claim a zero-test run as a pass.

## Report — attempt 1 (2026-12-15T01:23:11.871Z)

- Outcome: done — verified
- Sessions: `01a27744-554c-78f0-bd9d-fd54276fe083` · cost $2.2362 (list price)
- Reported status: done
- Summary: Authored all three Battle Rhythm ranks with stable IDs, linked parents, embedded modifiers, the existing icon and English and Pseudo localization keys. Unity reimport confirmed intact references and no missing scripts. The level-14 row accepts all three ranks without adding an active, companion or permanent speed bonus. Runtime tests verified stack caps of 3/4/5, maximum bonuses of 15%/20%/25% and the shared three-second refresh. Fresh XML confirmed all 9 focused tests passed. All 91 related EditMode tests passed with no failures, skips or inconclusive cases. Formatting passed. The pinned Unity Editor was used because the default Unity CLI rejects batch mode. Existing harness changes were left untouched.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset`, `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset`, `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset`, `Assets/_Project/Data/Skills/AxeMaster/BattleRhythm3.asset.meta`, `Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode BattleRhythmAuthoringTests BattleRhythmTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 91 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all three Battle Rhythm ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed all nine focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml (failed before the change too, 8.2 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/BattleRhythmAuthoringTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm7.
- Context pack: ~11446 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml` failed on the work before this task's change too (`4697507859a8`): not this task's failure.
- Commit `356f3f04d4c3` on `phase/03-playable-axe-master`: feat(skills): author all three Battle Rhythm ranks.
