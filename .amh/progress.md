# Progress — Soulvail

Written by Auto Meta Harness after every task (2026-12-14T20:35:07.588Z); do not edit. The Auto Meta Harness database is the source of truth.

## Current phase

Phase 1 · Establish the playable campaign and Editor baseline — Keep both existing entry routes playable from main and establish the local verification baseline for Axe Master.
Overall 0% accepted, 3.7% built (0 accepted and 6 built of 163 weight); tasks: 2 done, 4 running, 1 verifying, 1 ready, 40 pending.

1. Establish the playable campaign and Editor baseline — 0% (in progress)
2. Improve returning throws and ranked skill inspection — 0% (in progress)
3. Make all six Axe Master skills playable — 0% (pending)
4. Complete combat controls and visual feedback — 0% (pending)
5. Verify continuation, balance and campaign completion — 0% (pending)

## Recently completed

- Integrate the campaign frame and correct the Continue stage (`mobile`, 2026-12-14): Continue now displays and resumes the exact saved stage, including stages 1, 11, 12 and 30. Fresh Play uses the current hero and destination independently of the checkpoint. Verified that returning to Menu opens Play. T…
- Map the Unity project and establish the baseline (`onboarding`, 2026-12-14): Mapped Soulvail at main revision dc415e77, recorded the pre-change baseline, and updated CLAUDE.md with the approved entry points, technology choices, directives, and precedence. The launcher passed 24 focused EditMode …

## Next tasks

- Centralize qualifying axe hits and kill attribution (`mobile`)

## How to run and test

- `git rev-parse --verify refs/heads/main`
- `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -runTests -testPlatform EditMode -testResults <fresh EditMode.xml> -logFile <EditMode.log>`
- `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -runTests -testPlatform PlayMode -testResults <fresh PlayMode.xml> -logFile <PlayMode.log>`
- `Unity.exe -batchmode -forgetProjectPath -projectPath <lane> -quit -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk -l…`
- `dotnet run --file Tools/UnityChecks.cs -- --check`
- `dotnet run --file Tools/UnityChecks.cs -- --check PlayMode SaveShelterTests`
- `dotnet run --file Tools/UnityChecks.cs -- EditMode AxePairTests Soulvail.Tests.Game.Authoring.PackleaderPathTests`
- `dotnet run --file Tools/UnityChecks.cs -- PlayMode SaveShelterTests`
- `dotnet format whitespace --folder --verify-no-changes --include Tools/UnityChecks.cs`
- `dotnet build <temporary UnityFixtureShim.cs> --output <temporary editor-shim>`
- `Exercised the launcher with a temporary Editor stand-in across ten result and argument scenarios`
- `git diff --check`

## Preview

No task has said yet how to start the product for the user to look at: the first one after which something can be looked at gives `preview` in its report.

## Known issues and follow-ups

- Failed before any change: Unity.exe -runTests -testPlatform EditMode exited 2 with 7,354 passed, 21 failed, 1 inconclusive, and 91 skipped. The failing case names are recorded in .amh/progress.md. (found by "Map the Unity project and establish the baseline")
- Failed before any change: Unity.exe -runTests -testPlatform PlayMode exited 2 with 37 passed and 33 failed across BootSmokeTests, RangerSandboxTests, and RunBodyTests. The failing case names are recorded in .amh/progress.md. (found by "Map the Unity project and establish the baseline")
- Failed before any change: Unity.exe -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk exited 1 when IL2CPP ran out of disk space writing analytics.json. No APK was produced. (found by "Map the Unity project and establish the baseline")
- Connect the new keys to the planned rank assets, trigger mappings and presentation code so the existing unused-row sweep recognizes their consumers. (from "Author the English and pseudo-localized Axe Master vocabula…")
- The existing Pseudo entries ui.menu.continue.stage, ui.home.info and ui.home.roleInfo have padding that differs from the current generator. They were preserved because they are unrelated to Axe Maste… (from "Author the English and pseudo-localized Axe Master vocabula…")

## Waiting for an environment

- none

## Needed from the user

- nothing
