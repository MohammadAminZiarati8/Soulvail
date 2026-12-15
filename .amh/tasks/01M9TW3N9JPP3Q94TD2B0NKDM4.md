---
id: 01M9TW3N9JPP3Q94TD2B0NKDM4
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 5
slug: long-arc-rank-assets
title: Author Long Arc's four ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests
        -testResults Temp/t23-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Confirm the four skill assets and their effect references import without
      missing scripts, duplicate GUIDs or broken local file IDs.
    - Confirm the final 10 m reach is a total and the rank-four hover produces
      two additional hits per eligible enemy per axe.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKP
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/LongArc.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset.meta
  - Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/LongArc.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset.meta
  - Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-6
---

# Author Long Arc's four ranks

## Goal
Provide the four purchasable Long Arc definitions for FR-5 and FR-6 using the existing rank and modifier authoring model.

## Scope
- Use t4's Long Arc name and rank-description keys in `Assets/_Project/Data/Localisation/English.asset` and `Pseudo.asset`, t10's implemented reach and hover values in `Assets/_Project/Core/Combat/AxeSystem.cs` and `Tests/Core/Combat/LongArcTests.cs`, and t15's imported `Assets/_Project/Art/UI/Icons/Icon_LongArc.png` sprite.
- Create `LongArc.asset`, `LongArc2.asset`, `LongArc3.asset` and `LongArc4.asset` with matching unique Unity metadata in `Assets/_Project/Data/Skills/AxeMaster/`. Match the skill ID namespace established by the Axe Master vocabulary. Use stable distinct final ID segments `long-arc`, `long-arc-2`, `long-arc-3` and `long-arc-4`, respecting the existing file-name validation.
- Rank 1 is a Passive with no parent. Ranks 2–4 are Upgrades pointing to the immediately preceding `SkillDefinition`. Each uses the same Long Arc sprite and its own distinct localized name and current-rank description. Do not create triggers, active casts, Pact variants or extra tree rows.
- Apply the range and hover modifiers consumed by t10, using t7's existing `Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset` where its definition matches the required range increment. Put other rank-specific `ModifyStatDefinition` objects inside their owning skill assets as serialized sub-assets with local references and unique local file IDs. Reuse the established player-stat targets and modifier conventions.
- With base reach 8 m, rank 1 gives 9 m and no hover. Rank 2 retains 9 m and adds a 0.3 s hover with one additional hit. Rank 3 reaches 10 m total with the same hover. Rank 4 retains 10 m, extends hover to 0.5 s and produces two extra hits. The hover radius remains 1.5 m. Author additive increments or the established replacement representation so previous ranks cannot double-count the final values.
- Add `LongArcAuthoringTests` using actual imported assets and their converted effects. Test these four definitions independently of the forthcoming path asset. t30 will place them in the first skill row at level 11. Leave the path, character, localization tables, icon and shared modifier source unchanged.

## Directives
Use Unity ScriptableObject with SkillDefinition, PathDefinition, PathSpec, ContentId and PathFlow, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore compatibility and NUnit through Unity Test Framework 1.6.0. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and `Docs/Architecture.md` §§10, 11.1, 11.3 and 11.5. Use the approved main-only directive and the current paused, banked-point tree. Keep static authoring data separate from run state. A content ID is permanent save identity. Resolve all text through LocKey and preserve Unity GUIDs after import.

## Acceptance
The focused EditMode fixture must load all four assets by path, convert each through `ToSpec()`, verify unique IDs and immediate parents, compare all four sprite references, resolve rank-specific keys in English and Pseudo, and apply the actual effects in order to assert each reach, hover duration and hit count. Assert a fresh replay produces identical totals and all local effect references survive reimport. The format command covers the new test file.

## Hints
Use `Assets/_Project/Data/Skills/Packleader/PackHounds.asset` and its numbered ranks, `Assets/_Project/Game/Authoring/SkillDefinition.cs`, `Game/Authoring/ModifyStatDefinition.cs` and `Tests/Game/Authoring/PackleaderPathTests.cs` beneath `Assets/_Project/`. Read `Tests/Game/Authoring/ContentValidationTests.cs` for uniqueness, PascalCase filenames and name-key requirements. Use actual imported GUIDs and script file IDs. The local `Unity` command denotes the Editor executable mapped by t1. Run it in this worktree and confirm the XML has executed tests, reporting failures separately from the baseline.

## Report — attempt 1 (2026-12-15T00:53:33.324Z)

- Outcome: done — verified
- Sessions: `01a27729-6e44-79d0-8f51-680aabbc1da8` · cost $2.2176 (list price)
- Reported status: done
- Summary: Authored all four Long Arc ranks with stable IDs, immediate parent references, the existing icon and localized text. Unity confirmed that all assets and effects survive reimport without missing scripts, duplicate GUIDs or broken local references. Rank four reaches 10 m total and hovers for 0.5 seconds, delivering two additional hits per eligible enemy per axe within 1.5 m. All 76 expanded EditMode tests and formatting passed. The focused tests passed using the pinned Unity Editor.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/LongArc.asset`, `Assets/_Project/Data/Skills/AxeMaster/LongArc.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset`, `Assets/_Project/Data/Skills/AxeMaster/LongArc2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset`, `Assets/_Project/Data/Skills/AxeMaster/LongArc3.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset`, `Assets/_Project/Data/Skills/AxeMaster/LongArc4.asset.meta`, `Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile -`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile -`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode LongArcAuthoringTests LongArcTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 76 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all four Long Arc ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed both focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile - (failed before the change too, 10.1 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/LongArcAuthoringTests.cs (exit 0, 2.0 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm4.
- Context pack: ~11399 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile -` failed on the work before this task's change too (`4bc98ed5c5d0`): not this task's failure.
- Commit `29bb4f41d971` on `phase/03-playable-axe-master`: feat(skills): author all four Long Arc ranks.
