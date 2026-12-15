---
id: 01M9TW3N9JPP3Q94TD2B0NKDM9
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 10
slug: axe-storm-rank-assets
title: Author Axe Storm's three ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter
        Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults
        Logs/AxeStormAuthoringTests.xml
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - The fresh test XML contains passing AxeStormAuthoringTests covering all
      three imported skills.
    - Unity retains the root cast object and both upgrade sub-assets after
      reimport, with no broken script or sprite references.
    - The 30-second active remains singular and the damage upgrade is scoped to
      the timed axe effect.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9TW3N9JPP3Q94TD2B0NKDKZ
  - 01M9TW3N9JPP3Q94TD2B0NKDM2
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset
  - Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-11
  - FR-13
---

# Author Axe Storm's three ranks

## Goal
Deliver Axe Storm's level-20 active and two cumulative upgrades for FR-5, FR-11 and FR-13, using the existing skill authoring and casting model.

## Scope
- Create `AxeStorm.asset`, `AxeStorm2.asset` and `AxeStorm3.asset` in `Assets/_Project/Data/Skills/AxeMaster/`, with independent stable `.meta` GUIDs and unique content IDs matching the Axe Master skill namespace and numbered suffix convention.
- Rank 1 is the only `SkillKind.Active`. Set the base cooldown to 30 seconds. Reference a rank-local `AxeStormDefinition` sub-asset from `_onCast`, using t21's implementation to double the otherwise applicable ordinary throw rate and axe flight speed for six simulated seconds.
- Author one `TriggerComparison.AtLeast` clause with threshold 1 against t18's eligible-enemy count at current acquisition range, including Long Arc. Do not substitute an unrelated fixed-distance or nearest-target field. The runner supplies Auto by default.
- Rank 2 is an Upgrade parented to rank 1 and increases duration to eight seconds. Rank 3 is an Upgrade parented to rank 2 and adds +30% axe damage during Storm. Reference each incremental learned modifier as an effect sub-asset in its owning rank. Keep the root cooldown at 30 seconds and all earlier effects intact.
- Preserve the original Hound's damage, ordinary pair limit and fixed Long Arc hover times. Learning an upgrade must not activate Storm, create another active, permanently double the speeds or install a permanent global damage modifier.
- Use t15's `Icon_AxeStorm.png` on all ranks and t4's distinct name and description keys for both localization tables. Leave Pact fields disabled. The level gate is assembled in t30.
- Add `AxeStormAuthoringTests.cs` and its metadata. Load the assets without needing the path to be installed. Verify `ToSpec()`, sub-asset references, unique IDs, parent chain, sprite and text resolution, trigger behavior at zero and one eligible enemy, one active root, unchanged cooldown and cumulative duration and damage parameters.
- Leave runtime effect handling, combat rendering, HUD status display, shared tables and path composition to their owning tasks.

## Directives
Use Unity ScriptableObject with SkillDefinition, PathDefinition, PathSpec, ContentId and PathFlow. Use Soulvail TableLocalizer, LocalizationTable ScriptableObject and LocKey. Preserve the stable active ID consumed by Soulvail LocalJsonSaveStore and RunSnapshot v8. Verify with NUnit through Unity Test Framework 1.6.0, com.unity.ext.nunit 2.0.5 and Unity Test Runner EditMode tests. Use the Existing single Unity project with Git base branch main, Git LFS, Unity Package Manager, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and 4 and `Docs/Architecture.md` §§9–11, 13 and 15. Apply the current main-only directive over older repository workflow instructions. The authored trigger follows “Axe Storm — at least 1 in range, cooldown 30 s.” Use typed conditions and the existing modifier stack. Runtime state never lives in a shared skill asset. Keep the active root's identity stable for later rank replay and manual modes.

## Acceptance
The focused EditMode tests demonstrate a 6 s / 8 s / 8 s progression with 2× speed at every rank and the 1.3× axe damage factor only at rank 3 during Storm. Check the 30-second cooldown, trigger threshold and absence of duplicate actives. Confirm all references survive asset reimport and both locales resolve every key. Run the file-scoped formatting check and report actual NUnit counts.

## Hints
Paths below are beneath `Assets/_Project/`. Read `Data/Skills/Packleader/Frenzy.asset` and `Frenzy2.asset` for the 30-second active and linked upgrade layout, but select t18's new live-range trigger rather than copying the serialized field ordinal. Use `Game/Authoring/SkillDefinition.cs`, t18's `Core/Content/TriggerSpec.cs` and `TriggerText.cs`, t21's `Game/Authoring/AxeStormDefinition.cs`, `Core/Effects/AxeStorm.cs` and `Tests/Core/Effects/AxeStormTests.cs`. Read t4's `Data/Localisation/English.asset` and `Pseudo.asset` and t15's `Art/UI/Icons/Icon_AxeStorm.png.meta`. Check references with `AssetDatabase.LoadAllAssetsAtPath` as well as normal conversion. Resolve `Unity` to the Editor executable mapped by t1, or use the documented TestRunnerApi flow with this fixture filter if the same worktree is open. Do not use `unity command run_tests`.

## Report — attempt 1 (2026-12-15T01:41:01.813Z)

- Outcome: done — verified
- Sessions: `01a27754-1572-7ca2-9c06-fa29fdbebca4` · cost $2.0811 (list price)
- Reported status: done
- Summary: Authored all three Axe Storm ranks with one 30-second active, a live axe-range trigger, and cumulative upgrades. Verified 6/8/8-second durations, doubled throw and flight speed, and the rank-three 30% damage bonus only during Storm. Fresh NUnit XML confirms all 9 focused tests passed, including reimport, intact script and sprite references, and English and Pseudo localization. All 106 related tests passed, and formatting passed. Used the pinned Editor outside the sandbox after licensing timed out. Existing harness changes were untouched.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset`, `Assets/_Project/Data/Skills/AxeMaster/AxeStorm.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset`, `Assets/_Project/Data/Skills/AxeMaster/AxeStorm2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset`, `Assets/_Project/Data/Skills/AxeMaster/AxeStorm3.asset.meta`, `Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode AxeStormAuthoringTests AxeStormTests AxeTriggerTests AxeMasterLifecycleTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 106 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all three Axe Storm ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml — PATH resolves the Unity management CLI, which rejected -batchmode before any edits. The pinned Editor passed all nine focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml (failed before the change too, 6.6 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/AxeStormAuthoringTests.cs (exit 0, 1.3 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm9.
- Context pack: ~11442 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml` failed on the work before this task's change too (`4cbf243d5815`): not this task's failure.
- Commit `bca25d1e9dca` on `phase/03-playable-axe-master`: feat(skills): author all three Axe Storm ranks.
