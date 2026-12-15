---
id: 01M9TW3N9JPP3Q94TD2B0NKDM6
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 7
slug: splitter-rank-assets
title: Author Splitter's three ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter
        Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults
        Temp/t25-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Confirm all three assets and embedded effects import with stable
      references and distinct localization keys.
    - Confirm the rank-three modifiers yield every third pair at 2.5× without
      increasing damage on intervening pairs.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKQ
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/Splitter.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/Splitter.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset
  - Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset.meta
  - Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-8
---

# Author Splitter's three ranks

## Goal
Deliver the three linked Splitter definitions for FR-5 and FR-8, producing the specified heavy-pair frequency and damage through the implemented passive.

## Scope
- Use the distinct Splitter rank keys from t4 in `Assets/_Project/Data/Localisation/English.asset` and `Pseudo.asset`, the cadence and damage contract from t11 in `Assets/_Project/Core/Combat/Splitter.cs`, `AxeSystem.cs` and `Tests/Core/Combat/SplitterTests.cs`, and t15's `Assets/_Project/Art/UI/Icons/Icon_Splitter.png` sprite.
- Create `Splitter.asset`, `Splitter2.asset` and `Splitter3.asset` with unique matching Unity metadata under `Assets/_Project/Data/Skills/AxeMaster/`. Follow the established Axe Master namespace with stable final ID segments `splitter`, `splitter-2` and `splitter-3`. Assign the imported Splitter sprite to every rank and distinct rank name and description keys from t4.
- Author rank 1 as a Passive without a parent. Author ranks 2 and 3 as Upgrades linked directly to ranks 1 and 2 respectively. Store the player-targeted modifier definitions as local sub-assets inside the owning skill assets. Reference the actual t7 stat addresses consumed by t11. Preserve the established neutral state before learning.
- Rank 1 makes every fifth successful ordinary pair heavy with 2× damage. Rank 2 changes this to every fourth pair with the same damage. Rank 3 makes every third pair heavy with 2.5× damage. Author incremental changes so the effects of earlier ranks are retained or replaced exactly once. Keep the implemented 1 m light-only displacement and the shared heavy state on both axes. If t11 exposes the displacement as a learned parameter, enable it once on the root.
- Avoid global weapon-damage or attack-speed bonuses, duplicate heavy triggers, active cast blocks, pet effects and Pact variants. Counting launches and distinguishing normal throws from skill attacks remain t11's responsibility.
- Add `SplitterAuthoringTests` using the real imported assets and converted effects. Validate the complete chain independently of the future path installation. Reserve the third skill row and level-14 gate for t30. Do not edit the character, path, shared localization, icon or runtime files.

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
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7 and `Docs/Architecture.md` §§10, 11.1, 11.3 and 11.5. The approved main-only instruction supersedes older workflow references. Use immutable converted specs, permanent IDs, typed player-stat modifiers and localized keys. Keep the successful-pair counter in run state.

## Acceptance
The focused EditMode fixture loads all three assets through `AssetDatabase`, calls `ToSpec()` and verifies kind, exact parent IDs, unique names, icon identity and both localization tables. Apply the authored modifiers in order to verify cadence values 5, 4, 3 and damage factors 2, 2, 2.5. Exercise the resulting passive through t11's public combat behavior or existing accessible test harness, including ordinary intervening pairs and both axes of a qualifying launch. Confirm replay on fresh stats yields the same final values, no extra active and unchanged ordinary damage. Verify nonzero fresh test results and scoped formatting.

## Hints
Reference `Assets/_Project/Data/Skills/Packleader/PackHounds.asset` and its numbered upgrades, `Assets/_Project/Game/Authoring/SkillDefinition.cs`, `Game/Authoring/ModifyStatDefinition.cs` and `Tests/Game/Authoring/PackleaderPathTests.cs` beneath `Assets/_Project/`. Use the actual modifier representation from t11 and check local file IDs after reimport. `Tests/Game/Authoring/ContentValidationTests.cs` checks filenames and distinct node name keys. Run the mapped local Unity Editor in this worktree and report XML counts and failed names separately from t1's baseline.

## Report — attempt 1 (2026-12-15T01:14:14.082Z)

- Outcome: done — verified
- Sessions: `01a2773a-ff5e-7672-98b8-f2fe288cc664` · cost $2.2880 (list price)
- Reported status: done
- Summary: Authored all three Splitter ranks with stable IDs, linked parents, embedded player modifiers, the existing icon and distinct English and Pseudo localization keys. Unity reimport confirmed stable references. Combat tests verified every fifth pair at 2×, every fourth at 2× and every third at 2.5×, with unchanged intervening damage on both axes. All 85 EditMode tests and scoped formatting passed using the pinned Editor.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/Splitter.asset`, `Assets/_Project/Data/Skills/AxeMaster/Splitter.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset`, `Assets/_Project/Data/Skills/AxeMaster/Splitter2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset`, `Assets/_Project/Data/Skills/AxeMaster/Splitter3.asset.meta`, `Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile -`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile -`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode SplitterAuthoringTests SplitterTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 85 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all three Splitter ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed all seven focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile - (failed before the change too, 8.9 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/SplitterAuthoringTests.cs (exit 0, 1.3 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm6.
- Context pack: ~11310 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile -` failed on the work before this task's change too (`afc27d44d440`): not this task's failure.
- Commit `4697507859a8` on `phase/03-playable-axe-master`: feat(skills): author all three Splitter ranks.
