---
id: 01M9TW3N9JPP3Q94TD2B0NKDKK
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 0
slug: axe-rank-stat-addresses
title: Define reusable Axe Master rank modifiers
stage: mobile
acceptance:
  commands:
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Core/Effects/PlayerStat.cs
        Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs
        Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs
        Assets/_Project/Tests/Core/Effects/StatBlockTests.cs
        Assets/_Project/Tests/Core/Effects/FrenzyTests.cs
        Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
        Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
      timeoutSec: 60
      expectExitCode: 0
    - run: '"C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe"
        -batchmode -nographics -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeRankModifiers -testResults Logs/t7-editmode.xml
        -logFile Logs/t7-unity.log'
      timeoutSec: 540
      expectExitCode: 0
  checks:
    - The fresh NUnit result includes all six intended fixtures and reports no
      new failures or compiler warnings.
    - The imported LongArcRange effect resolves to WeaponRange, Flat, +1 and
      Player. No hero, path slot or save version changes.
    - The legacy catalog checks still reject a missing or duplicated
      pre-existing skill while allowing the later Axe Master ranks.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Core/Effects/PlayerStat.cs
  - Assets/_Project/Data/Skills/AxeMaster.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset.meta
  - Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs
  - Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs
  - Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
  - Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
  - Assets/_Project/Tests/Core/Effects/StatBlockTests.cs
  - Assets/_Project/Tests/Core/Effects/FrenzyTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Effects/PlayerStat.cs
  - Assets/_Project/Data/Skills/AxeMaster.meta
  - Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset
  - Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset.meta
  - Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs
  - Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs
  - Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs
  - Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs
  - Assets/_Project/Tests/Core/Effects/StatBlockTests.cs
  - Assets/_Project/Tests/Core/Effects/FrenzyTests.cs
needs: []
needsUserInput: false
covers:
  - FR-5
  - FR-18
  - FR-22
---

# Define reusable Axe Master rank modifiers

## Goal
Provide the learned parameters that the six Axe Master skills and their twenty ranks will use. Preserve existing stat identities, effect replay and unrelated characters under FR-5, FR-18 and FR-22.

## Scope
- Use the onboarding task `01M9TW3N9JPP3Q94TD2B0NKDKC` for its assembly boundaries, main baseline and local verification procedures recorded in `.amh/context/repo-map.md`, `.amh/progress.md` and `CLAUDE.md` where available.
- Inspect and retain the previous attempt's implementation wherever present. Complete any missing work within the original ten files.
- Extend `PlayerStat` and `PlayerStats` together in `Core/Effects/PlayerStat.cs`. Retain all 85 existing enum members in their exact order, including retired entries. Append ten addresses after `SwapBarrierShove` for `LongArcHoverSeconds`, `LongArcHoverHits`, `HurlDamageBonus`, `HurlRadiusBonus`, `SplitterEvery`, `SplitterDamageBonus`, `BattleRhythmMaxStacks`, `WhirlingAxesExtraHits`, `AxeStormExtraSeconds` and `AxeStormDamageBonus`. Give each a run-owned, zero-base `Stat`, a `Resolve` mapping to the same instance and matching `Has` behavior. Use seconds, metres, integral counts and fractional damage bonuses respectively. Zero disables the passive additions and leaves active base values unchanged.
- Reuse the existing `WeaponRange` address for Long Arc's two separate +1 m increments. Create `Data/Skills/AxeMaster/LongArcRange.asset` as a valid player-targeted `ModifyStatDefinition` with `Flat` +1, with stable asset and folder metadata. This reusable effect is for later rank authoring. It must remain separate from purchasable skills.
- Establish the rank arithmetic in NUnit fixtures using `ModifyStatHandler` and distinct sources. Hover progresses from zero to 0.3 s/one hit and then 0.5 s/two hits. Hurl gains 0.25 damage and 0.5 m radius. Splitter's intervals are 5, 4 and 3 with damage bonuses 1, 1 and 1.5. Rhythm's caps are 3, 4 and 5. Whirling Axes gains one hit. Storm gains two seconds and a 0.30 damage bonus. Keep active cooldown changes on the existing `ModifySkillCooldown` primitive addressing the active root.
- Update the exhaustive expectations in `PlayerStatCoverageTests`, `ModifyStatTests`, `StatBlockTests` and `FrenzyTests`. The last two also pin the enum length or order. Preserve existing ordinal assertions, explicit instance checks, unknown-address refusals and the three-address enemy/minion contract. With these ten additions expect 95 members, 80 resolved in the existing all-player fixture and 92 refused by the three-address bodies.
- In `EmberwrightTreeTests` and `GravecallerTreeTests`, separate the exact 134 existing skill definitions from Axe Master's subsequently authored rank definitions. Retain the exact legacy inventory and validate every discovered skill through `ToSpec` and catalog uniqueness. Allow incremental authoring in the new folder without changing the existing 54 base-skill Boot assertion or requiring twenty assets before they are authored. Verify conversion of the new range effect in an existing Game fixture.
- Leave skill purchases, actual rank assets, path registration, combat behavior, saves and UI to their respective tasks. Introduce no new save field, service, package or independent effect registry.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Keep gameplay in Soulvail.Core in pure C# 10 with System.Numerics. Use Unity ScriptableObject, SkillDefinition, PathDefinition, PathSpec, ContentId and PathFlow at the existing content boundary. Respect VContainer 1.19.0 and the run-scoped RunSession lifecycle. Preserve Soulvail LocalJsonSaveStore, PlayerProfile v5 and RunSnapshot v8. Verify locally with NUnit through Unity Test Framework 1.6.0 and Unity Test Runner. Use the Existing single Unity project with Git base branch main and dotnet format.

Preserve the existing integrations with Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer and Unity Profiler. This task introduces no player-facing text or changes to those integrations.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.2–18.3, `Docs/Architecture.md` §§10–11 and `Docs/GameDesign.md` §13.1. Follow `.amh/rules.md` R1 and R2 without changing their trigger or display contracts. The source contract says “Ordinals are appended, never inserted.” Every effect resolves a live instance and removes only its own source. Use the approved main-only instruction over historical dev workflow references.

## Acceptance
Add or retain the NUnit category `AxeRankModifiers` on all six affected fixtures so the focused EditMode command exercises both assemblies. Check every appended address, defaults, reversible rank deltas, additive replay on fresh stats, effect conversion, strict legacy catalog checks and unchanged Packleader ordinals. Run whitespace verification on the changed scripts.

Run the acceptance command using the quoted absolute Editor executable `C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe` in an unlocked task worktree. Require a fresh, nonempty `Logs/t7-editmode.xml` containing all six fixtures with no new failures or compiler warnings relative to onboarding. Inspect `Logs/t7-unity.log`. The previous corrected invocation passed 134 tests across these fixtures. Verify the current run independently.

## Hints
Paths above are relative to `Assets/_Project/` unless explicitly rooted. Read `Game/Authoring/ModifyStatDefinition.cs`, `Core/Effects/ModifyStat.cs`, `Core/Effects/ModifySkillCooldown.cs` and `Core/Combat/Stat.cs`. The Unity asset stores the numeric enum ordinal. Copy the established serialization shape and use the real script GUID. `ContentValidationTests.PathsOf<SkillDefinition>()` scans the entire catalog. Keep a separate exact legacy count and recognize new ranks by their dedicated path, never a loose minimum count.

Bare `Unity` resolves to the separate CLI on this computer and exits 2 before running tests. Invoke the pinned Editor directly with the specified arguments. No PATH, harness, tooling or repository configuration changes are required.


## Report — attempt 1 (2026-12-14T20:27:12.063Z)

- Outcome: interrupted — paused by the budget during the session (limit hit: ChatGPT usage limit reached)
- Sessions: `01a2763a-c90c-7c90-a37f-4282949f43ea` · cost $0.3869 (list price)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-2 on task/01m9tw3n9jpp3q94td2b0nkdkk.
- Context pack: ~10168 tokens (trimmed: progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 2 (2026-12-14T20:42:01.951Z)

- Outcome: blocked — its plan needs a change: Replace the bare Unity executable in the acceptance command with "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe" and retain all existing arguments and timeout. Alternatively, prepend that Editor directory to the verification process PATH. The current command selects the separate Unity CLI and exits 2. The corrected invocation produced fresh NUnit results with 134 passes across all six fixtures.
- Sessions: `01a2763d-984c-7fd1-b3e9-b22be6dcd9f7`, `01a27647-593a-7170-a60b-859acfb167ea` · cost $4.1928 (list price)
- Reported status: blocked
- Summary: Implemented all ten zero-base Axe Master modifiers while preserving the original 85 stat ordinals. Whitespace verification passed. With the pinned Unity Editor first on the process PATH, all 134 tests across the six intended fixtures passed with zero compiler warnings. LongArcRange converted to WeaponRange, Flat, +1, Player. Legacy catalog checks retain exactly 134 definitions and reject missing or duplicate skills while allowing future Axe Master ranks. No hero, path slot or save version changed. Harness verification remains blocked by its executable selection.
- Changed files: `Assets/_Project/Core/Effects/PlayerStat.cs`, `Assets/_Project/Data/Skills/AxeMaster.meta`, `Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset`, `Assets/_Project/Data/Skills/AxeMaster/LongArcRange.asset.meta`, `Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs`, `Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs`, `Assets/_Project/Tests/Core/Effects/StatBlockTests.cs`, `Assets/_Project/Tests/Core/Effects/FrenzyTests.cs`, `Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs`, `Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs`
- Commands run: `Get-Command Unity -All`, `where.exe Unity`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Effects/PlayerStat.cs Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs Assets/_Project/Tests/Core/Effects/StatBlockTests.cs Assets/_Project/Tests/Core/Effects/FrenzyTests.cs Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs`, `Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeRankModifiers -testResults Logs/t7-editmode.xml -logFile Logs/t7-unity.log (default PATH reproduced exit 2)`, `$env:PATH = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.23f1\Editor;$env:PATH"; Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeRankModifiers -testResults Logs/t7-editmode.xml -logFile Logs/t7-unity.log (exit 0)`, `PowerShell verification of fresh NUnit XML, six fixture names, compiler diagnostics, original stat ordinals, metadata GUIDs and legacy skill IDs`, `git diff --check -- Assets`
- Tests: 134 passed, 0 failed, 0 skipped
- Commit message: feat(effects): define reusable Axe Master rank modifiers
- Blocker: The harness resolves Unity to C:\Users\mazia\AppData\Local\Unity\bin\unity.exe, which rejects -batchmode before running any tests. The pinned Editor passes the same arguments. No permitted task file controls the harness executable lookup.
- Verification round 0: failed
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Core/Effects/PlayerStat.cs Assets/_Project/Tests/Core/Effects/PlayerStatCoverageTests.cs Assets/_Project/Tests/Core/Effects/ModifyStatTests.cs Assets/_Project/Tests/Core/Effects/StatBlockTests.cs Assets/_Project/Tests/Core/Effects/FrenzyTests.cs Assets/_Project/Tests/Game/Authoring/EmberwrightTreeTests.cs Assets/_Project/Tests/Game/Authoring/GravecallerTreeTests.cs (exit 0, 6.4 s)
  - ✗ Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeRankModifiers -testResults Logs/t7-editmode.xml -logFile Logs/t7-unity.log (exit 2, 1.6 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-2 on task/01m9tw3n9jpp3q94td2b0nkdkk.
- Handed over from ChatGPT 10 to ChatGPT 7 at 2026-12-14T20:27:48.746Z: budget (ChatGPT 10): limit hit: ChatGPT usage limit reached; paused until 2026-12-14T22:58:38.000Z.
- A fresh session: the session belongs to ChatGPT 10; the task continues on ChatGPT 7.
- Context pack: ~10926 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, claude_md); convention files inlined: 0, by path: 18.
