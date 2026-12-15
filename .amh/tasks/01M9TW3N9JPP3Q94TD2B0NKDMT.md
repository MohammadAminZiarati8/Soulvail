---
id: 01M9TW3N9JPP3Q94TD2B0NKDMT
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 2
slug: verify-save-and-roster-compatibility
title: Verify repeated restores and existing roster compatibility
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterCompatibility -testResults
        Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log
      timeoutSec: 480
      expectExitCode: 0
  checks:
    - Fresh results contain cases from all three fixtures, including independent
      pre-change saves and repeated ranked restores.
    - Only temporary test directories were used for JSON writes. Existing user
      saves, format versions, content identifiers and production assets are
      unchanged.
    - The assertions distinguish companion kills from axe kills, protected
      damage from valid damage, and a terminal settlement from a normal Quit.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMR
  - 01M9TW3N9JPP3Q94TD2B0NKDMS
requires: []
touches:
  - Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs
  - Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs
  - Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs.meta
  - Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs.meta
needs: []
needsUserInput: false
evidence: []
---

# Verify repeated restores and existing roster compatibility

## Goal
Prove the completed specialization preserves valid local saves, prior character builds and campaign rewards. Cover the compatibility aspects of FR-2, FR-4, FR-17–FR-20 and FR-22 through focused EditMode fixtures.

## Scope
Add three fixtures and their Unity metadata in the existing Game test assembly. Use t41's completed restore and cleanup behavior and t42's terminal checkpoint handling. Keep production code, content, identifiers and save versions unchanged in this task.

### AxeMasterSaveCompatibilityTests
Use a unique temporary directory per case with the real LocalJsonSaveStore and existing migration pipeline. Exercise current v5 profile and v8 run data plus representative valid pre-change literals following the repository's migration fixtures. Preserve the profile's Shards, unlocks, selections, campaign records, encountered enemies, locale, haptics and first-active hint history.

Round-trip a partial and a complete ranked Beastmaster build, including manual IDs with empty slots, banked points, base skills, health and random stream positions. Start independent run scopes repeatedly from the same checkpoint and compare the restored learned effects, active count, effective cooldowns, level, point balance and path identity. The restored build cannot gain duplicate modifiers or extra purchases. Ensure no temporary stacks, flight, hover, Hurl, spin or Storm is reconstructed. Check a choice-only save separately and confirm eligible selection can reopen. Confirm manual choices beyond the first two slots survive the supported slot layout.

### AxeMasterRosterTests
Restore valid Packleader and Ranger saves using the current catalog and stable pre-change IDs. Verify Packleader's six skills and twenty ranks, animals and path look remain independent of Axe Master. Check Ranger's Marksman, Skirmisher and Echo Archer options and representative learned effects. Verify Oathbound's selection, progression and combat still work, and that other characters cannot take Axe Master ranks. Exercise a fresh Beastmaster run after a finished one, both exclusive choices and the two playable cards plus one disabled slot. Verify ordinary hero eligibility and campaign access are unaffected.

### AxeMasterRewardTests
Use deterministic authored or minimal combat fixtures and the existing event and profile pipeline. A protected boss resists forbidden damage and displacement, and a later valid defeat counts once. Test simultaneous qualifying damage, a companion finishing blow, a zero-XP boss summon and a non-light target. Assert eligible XP, level changes, Mark behavior, kill credit, stage progression, boss counts and Shards are each awarded under their normal conditions. Verify terminal settlement, retained checkpoint after Quit and clean replay, including the distinction between an unlock and a repeat clear.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode as the local review environment, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Soulvail LocalJsonSaveStore with Unity JsonUtility, SaveWriter, SaveMigrations, PlayerProfile v5 and RunSnapshot v8, and NUnit through Unity Test Framework 1.6.0. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§10.3, 11.3, 11.6 and 15, and `Docs/GameDesign.md` §§7, 9 and 14. Preserve the stable ContentId contract and existing event ordering. Use the current campaign and main-only decisions. Keep generated save data outside the owner's persistence directory.

## Acceptance
Assign NUnit category `AxeMasterCompatibility` to the three new fixtures. The focused run must discover cases from each fixture and pass the new assertions. Use independent expected values for old save literals and reward calculations. Report the filtered totals, failing names and differences from the onboarding baseline. Do not weaken existing compatibility assertions to accommodate a defect.

## Hints
Read t41's `Assets/_Project/Tests/Game/Composition/AxeMasterResumeTests.cs` and `Core/Run/RunSession.cs`, and t42's `Game/Adapters/SaveWriter.cs` and `Tests/Game/Adapters/SaveWriterTests.cs` relative to `Assets/_Project/`. Follow `Tests/Game/Adapters/LocalJsonSaveStoreTests.cs`, `Tests/Core/Save/SaveMigrationTests.cs`, `Tests/Game/Composition/ResumeFlowTests.cs`, `Tests/Game/Authoring/PackleaderPathTests.cs`, `Tests/Game/Content/CampaignProgressionTests.cs` and the ShardWriter and PlaceWriter fixtures. Prefer `RunSession` and read-only state over direct mutation of internal systems. Keep the fixture data small and deterministic. Use the onboarding map to resolve the pinned Unity Editor and run the matching category on the task's working copy, or through TestRunnerApi if that copy is already open.

## Report — attempt 1 (2026-12-15T07:59:03.728Z)

- Outcome: done — verified
- Sessions: `01a278a7-d04f-7331-beab-511a52129cdd` · cost $1.4110 (list price)
- Reported status: done
- Summary: Unity 6000.3.23f1 passed all 16 AxeMasterCompatibility cases across the save, roster, and reward fixtures. A separate run passed all 150 related EditMode tests. Both runs had zero failures or skips. The onboarding full EditMode suite recorded 21 failures and was outside this verification run. The new cases cover independent pre-change save literals, repeated partial and full ranked restores, existing hero builds, companion versus axe kill credit, protected versus exposed boss damage, and terminal settlement versus Quit and replay. All fixture JSON writes used temporary directories. Existing user saves, save versions, content identifiers, and production assets were preserved.
- Changed files: `Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs`, `Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs.meta`, `Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs`, `Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs.meta`, `Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs`, `Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs.meta`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCompatibility -testResults Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCompatibility -testResults Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log`, `dotnet run --file Tools/UnityChecks.cs -- EditMode LocalJsonSaveStoreTests SaveMigrationTests ResumeFlowTests PackleaderPathTests CampaignProgressionTests SaveWriterTests ShardWriterTests PlaceWriterTests AxeMasterResumeTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Adapters/AxeMasterSaveCompatibilityTests.cs Assets/_Project/Tests/Game/Content/AxeMasterRosterTests.cs Assets/_Project/Tests/Game/Content/AxeMasterRewardTests.cs`, `git diff --check`, `git diff --exit-code HEAD -- Assets Packages ProjectSettings`
- Tests: 150 passed, 0 failed, 0 skipped
- Commit message: test(game): verify Axe Master save and roster compatibility
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCompatibility -testResults Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log resolves to the management CLI on the default PATH, which rejects -batchmode before opening the project.
- Verification round 0: passed
  - ≈ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCompatibility -testResults Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log (failed before the change too, 1.3 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmt.
- Context pack: ~9922 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCompatibility -testResults Logs/AxeMasterCompatibility.xml -logFile Logs/AxeMasterCompatibility.log` failed on the work before this task's change too (`29bc87416423`): not this task's failure.
- Commit `ef37cf9c6226` on `phase/05-checkpoint-and-gameplay-review`: test(game): verify Axe Master save and roster compatibility.
