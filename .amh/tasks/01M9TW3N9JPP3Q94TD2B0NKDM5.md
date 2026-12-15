---
id: 01M9TW3N9JPP3Q94TD2B0NKDM5
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 6
slug: hurl-rank-assets
title: Author Hurl's four ranks
stage: data
acceptance:
  commands:
    - run: Unity -batchmode -nographics -projectPath . -runTests -testPlatform
        EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests
        -testResults Temp/t24-editmode.xml -logFile -
      timeoutSec: 530
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - Confirm the root's trigger uses the new eligible-range field and the
      upgrades carry no duplicate ActiveSpec.
    - Check that the imported cast and modifier sub-assets resolve after a
      reimport and that rank four references the stable root skill ID.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKF
  - 01M9TW3N9JPP3Q94TD2B0NKDKV
  - 01M9TW3N9JPP3Q94TD2B0NKDKZ
  - 01M9TW3N9JPP3Q94TD2B0NKDM0
  - 01M9V8SX6534PMDQ931TGDR01G
requires: []
touches:
  - Assets/_Project/Data/Skills/AxeMaster/Hurl.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset.meta
  - Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs.meta
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Data/Skills/AxeMaster/Hurl.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset.meta
  - Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset
  - Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset.meta
  - Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs
  - Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-7
  - FR-13
---

# Author Hurl's four ranks

## Goal
Author Hurl's single active identity and three upgrades for FR-5, FR-7 and FR-13, ready for installation as the second Axe Master skill row.

## Scope
- Consume t4's name and rank keys in `Assets/_Project/Data/Localisation/English.asset` and `Pseudo.asset`, t15's `Assets/_Project/Art/UI/Icons/Icon_Hurl.png`, t18's eligible-range field and trigger text in `Assets/_Project/Core/Content/TriggerSpec.cs` and `TriggerText.cs`, and t19's `Assets/_Project/Game/Authoring/HurlDefinition.cs` and `Core/Effects/Hurl.cs` contract.
- Create `Hurl.asset`, `Hurl2.asset`, `Hurl3.asset` and `Hurl4.asset` with unique Unity metadata in `Assets/_Project/Data/Skills/AxeMaster/`. Follow the established Axe Master ID namespace and use stable final segments `hurl`, `hurl-2`, `hurl-3` and `hurl-4`. Bind the same imported Hurl sprite on every rank with distinct localized name and description keys.
- The root is an Active with no parent. Set 10 s base cooldown, the new eligible-enemies-in-current-acquisition-range field with `AtLeast 3`, and one typed Hurl cast effect. Bind the base contract of 10 m travel, 1.5 s spin, four hits at one weapon pass and 2 m radius using the parameters provided by t19. Leave manual usability to its cast guard. Do not encode the automatic threshold again in the effect.
- Ranks 2–4 are Upgrade nodes each parented directly to its preceding skill definition. Rank 2 raises Hurl's spin and return damage to 1.25×. Rank 3 increases radius to 2.5 m while retaining damage. Rank 4 reduces the effective cooldown of the original active to 8 s. Target the root ID with `ModifySkillCooldownDefinition`, using the project cooldown modifier model. Keep the running ready deadline unchanged.
- Embed the cast definition and rank-local modifier definitions as serialized sub-assets in their respective `.asset` files. Use local references and stable file IDs, with one `SkillDefinition` as each main asset. Keep other attacks, automatic conditions, the ordinary weapon's damage and the Hound untouched. Upgrades must never add a second active, trigger or cast effect.
- Add `HurlAuthoringTests` that load actual assets without requiring t22 or the uninstalled path. Validate the converted specs and use the real cooldown handler with a minimal runner and test registry to demonstrate rank application and compatibility with restore ordering. t30 owns the level-11 row and path registration. Leave localization, icon, path, runtime and shared catalog files unchanged.

## Directives
Use Unity ScriptableObject with SkillDefinition, PathDefinition, ContentId and PathFlow, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore compatibility and NUnit through Unity Test Framework 1.6.0. Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
`AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.7 and 4, `Docs/Architecture.md` §§9–10, 11.1–11.3 and 11.5. Follow the approved main-only directive. Keep Auto conditions as pure blackboard clauses and `SkillDefinition.ToSpec()` as the conversion boundary. Use permanent ContentId values and localized keys for every rank. Preserve the one-active-per-skill identity across upgrades.

## Acceptance
The fixture must load and convert all four imported assets, validate their GUID-backed parent chain, IDs, sprite and text in both locales, and assert exactly one Active with one Hurl cast effect. Verify the condition fails at two eligible enemies and succeeds at three. Assert effective damage, radius and cooldown after each successive rank, including the final 8 s cooldown applied to the root, and the same cooldown when its modifier is replayed before active registration. Verify an existing cooldown does not become immediately ready. Confirm the result XML and scoped formatting.

## Hints
Use `Assets/_Project/Data/Skills/Packleader/Frenzy.asset`, `Frenzy2.asset` and `Frenzy3.asset` for the serialized active/upgrade pattern. Consult `Assets/_Project/Game/Authoring/SkillDefinition.cs`, `Game/Authoring/ModifySkillCooldownDefinition.cs`, `Core/Effects/ModifySkillCooldown.cs` and `Core/Combat/SkillRunner.cs` beneath `Assets/_Project/`. The cooldown handler already queues modifiers for as-yet unregistered roots. Resolve t18's new enum by its actual member when authoring rather than guessing its ordinal. Use the local Unity Editor executable mapped by t1 in this worktree and inspect the fresh XML for counts and failures.

## Report — attempt 1 (2026-12-15T01:03:59.508Z)

- Outcome: done — verified
- Sessions: `01a27732-07c3-7d02-8aa8-8179a9c016ee` · cost $2.0687 (list price)
- Reported status: done
- Summary: Authored all four Hurl ranks with stable IDs, localized text, the existing sprite and embedded effects. Unity confirmed that reimport preserves the parent chain and sub-assets, the root triggers at three eligible enemies in axe range, and upgrades add no duplicate ActiveSpec. Rank four targets skill.axe-master.hurl, reducing cooldown to eight seconds while preserving existing deadlines and restore ordering. All 153 EditMode tests and scoped formatting passed using the pinned Editor.
- Changed files: `Assets/_Project/Data/Skills/AxeMaster/Hurl.asset`, `Assets/_Project/Data/Skills/AxeMaster/Hurl.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset`, `Assets/_Project/Data/Skills/AxeMaster/Hurl2.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset`, `Assets/_Project/Data/Skills/AxeMaster/Hurl3.asset.meta`, `Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset`, `Assets/_Project/Data/Skills/AxeMaster/Hurl4.asset.meta`, `Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs`, `Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs.meta`
- Commands run: `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile -`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile -`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode HurlAuthoringTests HurlTests SkillRunnerTests AxeMasterLocalisationTests ContentValidationTests`
- Tests: 153 passed, 0 failed, 0 skipped
- Commit message: feat(skills): author all four Hurl ranks
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile - — default PATH resolves the Unity management CLI, which rejects -batchmode. The pinned Editor passed all five focused tests.
- Verification round 0: passed
  - ≈ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile - (failed before the change too, 10.5 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Authoring/HurlAuthoringTests.cs (exit 0, 1.4 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdm5.
- Context pack: ~11466 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions); convention files inlined: 0, by path: 5.
- `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile -` failed on the work before this task's change too (`29bb4f41d971`): not this task's failure.
- Commit `afc27d44d440` on `phase/03-playable-axe-master`: feat(skills): author all four Hurl ranks.
