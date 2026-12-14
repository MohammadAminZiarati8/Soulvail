# Progress — Soulvail

Written by Auto Meta Harness after every task (2026-12-14T23:28:23.980Z); do not edit. The Auto Meta Harness database is the source of truth.

## Current phase

Phase 1 · Establish the playable campaign and Editor baseline — Keep both existing entry routes playable from main and establish the local verification baseline for Axe Master.
Overall 0% accepted, 40% built (0 accepted and 66 built of 165 weight); tasks: 19 done, 31 pending.

1. Establish the playable campaign and Editor baseline — 0% (in progress)
2. Improve returning throws and ranked skill inspection — 0% (in progress)
3. Make all six Axe Master skills playable — 0% (in progress)
4. Complete combat controls and visual feedback — 0% (pending)
5. Verify continuation, balance and campaign completion — 0% (pending)

## Recently completed

- Show current and next effects in the rank detail card (`mobile`, 2026-12-14): Implemented localized current and next rank comparisons, guarded purchases, and scrollable descriptions with a fixed 48 dp Learn button. All 114 focused Unity EditMode tests passed, including English and Pseudo comparis…
- Implement Axe Storm's independent timed multipliers (`mobile`, 2026-12-14): Implemented Axe Storm’s 6/8-second timed effect, doubled throw rate and flight speed, rank-three hit-time damage multiplier, status events and interruption cleanup. Fresh NUnit XML confirmed all 18 tests passed, includi…
- Implement Whirling Axes and recall the airborne pair (`mobile`, 2026-12-14): Implemented Whirling Axes with three or four moving damage pulses, ordinary-pair reservation, safe recall and idempotent cleanup. Each recalled flight ID retires once through AxeCaught, and the spin never creates a thir…
- Implement Hurl's independent great axe (`mobile`, 2026-12-14): Preserved and verified Hurl’s independent great axe implementation. Density counts eligible enemies within each eligible candidate’s current spin radius, resolving ties by eligible focus, existing axe priority, proximit…
- Add eligible-enemy counts for Axe Master automatic casts (`mobile`, 2026-12-14): Added independent eligible-enemy counts for live axe reach and the inclusive 2.5 m radius. Both support Below and AtLeast comparisons while preserving existing trigger behavior and serialized ordinals. Fresh EditMode XM…
- Fit path previews and ranked rows into the paused tree (`mobile`, 2026-12-14): Implemented responsive ranked previews, bounded scrolling, localized confirmed headings, distinct rank pips and a compact detail strip. Fresh Unity EditMode results passed all 100 tests, including 59 TreeScreenTests and…
- Resolve the merge conflict of phase/01-scaffold into phase/02-returning-axes-an… (`fix`, 2026-12-14): Resolved the VS Code settings conflict by preserving both branches’ shared settings and removing the lane-specific solution filename. All gameplay, localization and Test Start changes remain intact. No conflict markers …
- Implement Battle Rhythm's refreshable kill stacks (`mobile`, 2026-12-14): Implemented Battle Rhythm with confirmed axe kills, 3/4/5-stack caps, and a shared three-second refreshable timer. One additive FireRate modifier and one matching buff entry are maintained. Expiry and silent reset prese…
- Implement Splitter's qualifying heavy pairs (`mobile`, 2026-12-14): Implemented Splitter’s three heavy-pair cadences. Both axes retain their launch multiplier through outbound hits, Long Arc hover, return and slot compaction. Upgrades preserve earned progress and trigger at most one hea…
- Implement Long Arc's range and turning-point hover (`mobile`, 2026-12-14): Implemented Long Arc’s learned range and independent per-axe hover. Pulses use the actual turn point, including cover interception, while preserving ordinary hit caps and return-only Cleaving Return effects. Added AxePa…

## Next tasks

- Complete Beastmaster's existing hero and place selection flow (`mobile`)
- Verify ordinary axes, passive combinations and Hound behavior (`test`)
- Verify ranked tree inspection and landscape sizing (`test`)
- Compose Axe Master combat in the run lifecycle (`mobile`)
- Author Long Arc's four ranks (`data`)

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
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeLiveTargeting -testResults Logs/t8-editmode.xml -logFile Logs/t8-unity.log — default PATH resolves the Un… (found by "Use live axe reach and actual target distance")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log — default PATH resolves the… (found by "Centralize qualifying axe hits and kill attribution")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeDamageResolution -testResults Logs/t9-editmode.xml -logFile Logs/t9-unity.log — default PATH resolves the… (found by "Resolve the merge conflict of task/01m9tw3n9jpp3q94td2b0nkd…")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory LongArcFlight -testResults Logs/t10-editmode.xml -logFile Logs/t10-unity.log — default PATH resolves the Uni… (found by "Implement Long Arc's range and turning-point hover")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.SplitterTests -testResults Logs/t11-editmode.xml -logFile Logs/t11-unity.log — defa… (found by "Implement Splitter's qualifying heavy pairs")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Combat.BattleRhythmTests -testResults Logs/t12-editmode.xml -logFile Logs/t12-unity.log — … (found by "Implement Battle Rhythm's refreshable kill stacks")
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t13-tree-layout.xml — default P… (found by "Fit path previews and ranked rows into the paused tree")
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.Tree -testResults Logs/t14-rank-card.xml — the default… (found by "Show current and next effects in the rank detail card")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile - — default PATH resolves the Unity management… (found by "Add eligible-enemy counts for Axe Master automatic casts")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.WhirlingAxesTests -testResults Temp/t20-editmode.xml -logFile - — default PATH res… (found by "Implement Whirling Axes and recall the airborne pair")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile - — default PATH resolve… (found by "Implement Axe Storm's independent timed multipliers")
- t22 must wire DamageMultiplierAt(now) into qualifying axe contacts through the shared resolver. The current resolver has no multiplier hook, so the isolated tests supply the factor at its input bound… (from "Implement Axe Storm's independent timed multipliers")
- Fresh NUnit XML is retained at Logs/UnityChecks/c37c390052af4da4a77818bb7c739153/results.xml with zero inconclusive tests and no failed names. (from "Implement Axe Storm's independent timed multipliers")
- T22 owns run registration and the PlayerCombat gate for already queued attacks. T27 owns cooldown and trigger assets. T38 owns rendering. (from "Implement Whirling Axes and recall the airborne pair")
- Pre-existing harness changes in .amh/STATE.md, .amh/progress.md and the previous Hurl task report were left untouched. (from "Implement Whirling Axes and recall the airborne pair")
- Run registration, cooldown and trigger assets, and pooled rendering remain assigned to t22, t24 and t37 respectively. (from "Implement Hurl's independent great axe")
- The planned run composition task should pass RunSession’s existing IIntentSink through the AxeSystem constructor’s intents parameter. (from "Implement Splitter's qualifying heavy pairs")
- The planned rendering task can read Axe.IsHeavy and AxeThrown.IsHeavy. (from "Implement Splitter's qualifying heavy pairs")
- Unity regenerates the lane-specific solution setting during batch tests. The generated override was removed again after verification. (from "Resolve the merge conflict of task/01m9tw3n9jpp3q94td2b0nkd…")
- Unity logged an unrelated Burst assembly-reference error for Unity.AI.Sound during startup. Both EditMode runs completed successfully. (from "Centralize qualifying axe hits and kill attribution")
- The pre-existing lane-specific .vscode/settings.json change was left untouched. (from "Centralize qualifying axe hits and kill attribution")
- Connect the new keys to the planned rank assets, trigger mappings and presentation code so the existing unused-row sweep recognizes their consumers. (from "Author the English and pseudo-localized Axe Master vocabula…")
- … and 1 more

## Waiting for an environment

- none

## Needed from the user

- nothing
