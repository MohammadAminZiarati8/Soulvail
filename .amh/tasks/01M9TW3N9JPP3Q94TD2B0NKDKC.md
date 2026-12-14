---
id: 01M9TW3N9JPP3Q94TD2B0NKDKC
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 0
slug: map-unity-project
title: Map the Unity project and establish the baseline
stage: onboarding
acceptance:
  commands:
    - run: git rev-parse --verify refs/heads/main
      timeoutSec: 15
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityChecks.cs -- --check
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - The pre-change development build, EditMode and PlayMode runs have fresh
      evidence, with genuine existing failures reported in failingBefore and
      unavailable checks explicitly identified.
    - The repository map gives a usable local launch, build and focused test
      procedure. The launcher was exercised against an existing fixture and
      rejects empty or stale results.
    - CLAUDE.md contains the exact product kind, both approved surface entries
      and frames, every full profile choice and directive, convention links and
      the required precedence text.
    - Existing game code, assets, player saves, project settings and previous
      local build artifacts remain intact.
dependsOn: []
requires: []
touches:
  - .amh/context/repo-map.md
  - .amh/progress.md
  - CLAUDE.md
  - Tools/UnityChecks.cs
resources:
  - unity:player-saves
parallelSafe: true
estimate: m
filesHint:
  - .amh/context/repo-map.md
  - .amh/progress.md
  - CLAUDE.md
  - Tools/UnityChecks.cs
needs: []
needsUserInput: false
---

# Map the Unity project and establish the baseline

## Goal
Give subsequent sessions an accurate map of the existing Unity project, reproducible local checks and a record of what already fails. Establish the approved working instructions without restructuring the game.

## Scope
1. Verify the current checkout and the `main` base. Inspect existing changes without disturbing them. Read `.amh/requirements.final.md`, `.amh/decisions.md`, `.amh/product-profile.json`, `.amh/stack/decision.md` and `.amh/blueprint/blueprint.md`. The decisions record that the requested historical documents were absent. Use the existing implementation as the baseline where older descriptions disagree with it.
2. Before changing the project, run its existing development Android build and Unity NUnit EditMode and PlayMode suites once. Use `Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk` or its `Build(true, outputPath)` implementation with an isolated development output. Protect existing builds and player saves. Record the revision, commands or Editor invocations, fresh result counts, failing names and build errors. Report existing failures in `failingBefore` in the TaskReport. Distinguish an unavailable check from a failed check and from a pass. Do not repair unrelated failures.
3. Write `.amh/context/repo-map.md` with the assembly boundaries, Boot → Menu → Run composition, scene references, content authoring, Beastmaster and Hound systems, targeting and axe simulation, progression, path choice, UI, local saves, test fixtures and local build and review instructions. Identify the existing Packleader implementation and the empty second and third path slots. Record precise paths and the relevant conventions for subsequent sessions.
4. Seed `.amh/progress.md` with the revision, existing playable features, current release scope, baseline evidence and known issues. Preserve any harness-maintained information.
5. Extend `CLAUDE.md` with the product kind exactly as `Top-down, auto-aim action roguelite for mobile`. Include `Soulvail campaign game` (`android_game`) and `Unity Editor playtest` (`unity_review`) by those names. Copy each way in and frame verbatim from `.amh/blueprint/blueprint.md`, including the landscape Game view, Play entry, shared local progression and development panel. Link that blueprint. Include every technology decision from `.amh/product-profile.json` by its exact full name, including the None choices and licensing, every topic-specific and general user statement verbatim as block quotes, and links to every governing convention file. Clearly supersede obsolete portrait, dev-branch and previous task-protocol instructions wherever the current user's directions override them.
6. Add only the small repository-local `Tools/UnityChecks.cs` launcher needed for portable focused acceptance. The repository has an installed .NET 10 SDK and no existing cross-platform fixture launcher. Give it the interface `dotnet run --file Tools/UnityChecks.cs -- EditMode FixtureName AnotherFixtureName` and the corresponding `PlayMode` form, plus `--check` for installation and argument validation. Resolve the real Unity Editor version from `ProjectSettings/ProjectVersion.txt` and installed Hub locations on Windows and Linux, allowing a local executable override. Use shell-free process arguments, the current project, Unity Test Runner's platform and fixture filters, a fresh per-invocation XML result and a separate ignored log. Require each requested fixture to execute tests. Fail on missing or stale results, test failures, inconclusive requested checks, compilation errors or an unsuccessful Editor process. Document the command in the map. Keep the launcher independent of Unity runtime assemblies and packages.

Do not change gameplay, scenes, packages, project settings, release signing, hosted services or unrelated documentation. No publishing or branch changes.

## Directives
Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format. Use Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64, Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel, Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset, NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review, and Existing private project licensing.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> so no google play or server here.
> so no google play or server here. we are just in developing stage.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Link and map `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Preserve the existing Game → Core dependency direction and Unity asset metadata. Include the following text verbatim in `CLAUDE.md`.

Precedence, highest first: the user's words (per topic and for every topic), the convention files, the product's approved blueprint (`.amh/blueprint/blueprint.md`, when the project has one), the project's rules (`.amh/rules.md`, set during the work), the established best practices of the product's kind and of the chosen technology, the conventions already in the code. Never deviate from a convention file, the blueprint or a rule silently: a task whose specification contradicts one says so in the TaskReport (`planChange` with `contradicts`) instead of building against it, and any other departure goes into the TaskReport `departures`.

## Acceptance
The automated commands verify the main reference and the launcher's local Editor discovery and configuration. The pre-change build and suite results are captured once during onboarding, with evidence in progress and the TaskReport. Confirm the launcher can select a focused existing fixture using the same installed Editor and validate its XML. Do not repeat the entire baseline during acceptance.

## Hints
Read `README.md`, `Docs/Workflow.md` §2–3, `Docs/Traps.md`, `Assets/_Project/Editor/Build/AndroidBuild.cs` and `Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs`. The open Editor can run `TestRunnerApi` through Unity MCP. Never use `unity command run_tests` or open a second Editor against a locked project. Use the harness's unlocked working copy for batch tests. Avoid confusing the Unity beta CLI with the versioned Editor executable. Do not commit generated project files, logs, test XML or APKs.

## Report — attempt 1 (2026-12-14T19:17:28.097Z)

- Outcome: done — verified
- Sessions: `01a275e2-e155-77e2-b8e5-a510cd293f7a` · cost $1.9140 (list price)
- Reported status: done
- Summary: Mapped Soulvail at main revision dc415e77, recorded the pre-change baseline, and updated CLAUDE.md with the approved entry points, technology choices, directives, and precedence. The launcher passed 24 focused EditMode tests and 10 focused PlayMode tests on Windows. Temporary probes verified that it rejects empty, stale, and missing results. The full baseline recorded 21 EditMode failures, one inconclusive EditMode test, and 33 PlayMode failures. The development APK build failed when IL2CPP ran out of disk space. The initial licensing interruption was recovered, and fresh results were captured for both suites. Existing game code, assets, project settings, player saves, and prior build artifacts were preserved.
- Changed files: `.amh/context/repo-map.md`, `.amh/progress.md`, `CLAUDE.md`, `Tools/UnityChecks.cs`
- Commands run: `git rev-parse --verify refs/heads/main`, `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -runTests -testPlatform EditMode -testResults <fresh EditMode.xml> -logFile <EditMode.log>`, `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -runTests -testPlatform PlayMode -testResults <fresh PlayMode.xml> -logFile <PlayMode.log>`, `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -quit -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk -logFile <fresh Android log>`, `dotnet run --file Tools/UnityChecks.cs -- --check`, `dotnet run --file Tools/UnityChecks.cs -- --check PlayMode SaveShelterTests`, `dotnet run --file Tools/UnityChecks.cs -- EditMode AxePairTests Soulvail.Tests.Game.Authoring.PackleaderPathTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode SaveShelterTests`, `dotnet format whitespace --folder --verify-no-changes --include Tools/UnityChecks.cs`, `dotnet build <temporary UnityFixtureShim.cs> --output <temporary editor-shim>`, `Exercised the launcher with a temporary Editor stand-in across ten result and argument scenarios`, `git diff --check`
- Tests: 10 passed, 0 failed, 0 skipped
- Commit message: chore(onboarding): map Unity project and capture baseline
- Failed before any change: Unity.exe -runTests -testPlatform EditMode exited 2 with 7,354 passed, 21 failed, 1 inconclusive, and 91 skipped. The failing case names are recorded in .amh/progress.md.
- Failed before any change: Unity.exe -runTests -testPlatform PlayMode exited 2 with 37 passed and 33 failed across BootSmokeTests, RangerSandboxTests, and RunBodyTests. The failing case names are recorded in .amh/progress.md.
- Failed before any change: Unity.exe -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk exited 1 when IL2CPP ran out of disk space writing analytics.json. No APK was produced.
- Verification round 0: passed
  - ✓ git rev-parse --verify refs/heads/main (exit 0, 14.3 s)
  - ✓ dotnet run --file Tools/UnityChecks.cs -- --check (exit 0, 2.8 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdkc.
- Context pack: ~11758 tokens (trimmed: inline_budget, inline_budget, decisions); convention files inlined: 0, by path: 18.
- Commit `a7a10a0c29af` on `phase/01-scaffold`: chore(onboarding): map Unity project and capture baseline.
