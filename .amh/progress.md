# Progress — Soulvail

Written by Auto Meta Harness after every task (2026-12-15T06:00:24.759Z); do not edit. The Auto Meta Harness database is the source of truth.

## Current phase

Phase 2 · Improve returning throws and ranked skill inspection — Make Beastmaster's returning attacks accurate at their real target distance and prepare the existing paused tree for readable specialization comparisons.
Overall 0% accepted, 78.8% built (0 accepted and 130 built of 165 weight); tasks: 40 done, 10 pending.

1. Establish the playable campaign and Editor baseline — 0% (in progress)
2. Improve returning throws and ranked skill inspection — 0% (in progress)
3. Make all six Axe Master skills playable — 0% (in progress)
4. Complete combat controls and visual feedback — 0% (in progress)
5. Verify continuation, balance and campaign completion — 0% (in progress)

## Recently completed

- Verify ordinary axes, passive combinations and Hound behavior (`test`, 2026-12-15): All 80 Unity EditMode tests passed across the six AxePassiveCompatibility fixtures in both test assemblies, including 22 new cases. The tests use simulated time, independent per-axe hit counts, and recorded events and i…
- Exercise both campaign entry routes in Unity (`test`, 2026-12-15): Verified ordinary Play and accelerated Test Start with Beastmaster in the real Jungle and Sunscar scenes. Ordinary Play began at stage 1. Both stage-25 starts reached level 30 with 29 unspent points, no purchased nodes,…
- Settle completed attempts and reset the next build (`mobile`, 2026-12-15): Victory and defeat now retire Continue exactly once, clearing memory before serialized disk cleanup. Quit preserves the checkpoint. Editor tests verified one payout, Home navigation, campaign unlocks, and fresh Play rea…
- Show the one-time Skills hint after free-pick learning (`mobile`, 2026-12-15): Implemented the one-time Skills hint for free-pick learning. Hurl learned before Pounce shows the hint after closing the star's tree, while the Pause route waits for Resume. The hint saves once on display, dismisses by …
- Calibrate Axe Master against ordinary throws and Packleader (`mobile`, 2026-12-15): Preserved the completed balance fixture and verified all 33 tests with Unity 6000.3.23f1. Measurements matched the previous run exactly. Seed 12, level 30, equal 29-point specialization builds. Total damage includes ani…
- Complete stage passage and ranked Continue restoration (`mobile`, 2026-12-15): Verified stage passage and ranked Continue with all eight intended EditMode cases passing twice. The latest results were generated at 04:43:28 UTC with no unexpected gameplay or Console errors. Ranked Continue restored …
- Complete Axe Master controls in Pause and Skills (`mobile`, 2026-12-15): Completed Pause and Skills controls for Axe Master. The full build lists exactly Pounce, Hurl, Whirling Axes and Axe Storm with authored icons, effective cooldowns, localized triggers and independent switches. English a…
- Display Battle Rhythm and Axe Storm on the status row (`mobile`, 2026-12-15): Added Battle Rhythm and Axe Storm to the pooled status row. Phone-scale Unity renders confirmed that Rhythm’s stack count and countdown remain distinct alongside Storm and poison. Refreshing Rhythm at every stack cap re…
- Differentiate Whirling Axes and Axe Storm in combat (`mobile`, 2026-12-15): Implemented Whirling Axes with two held axes circling the moving Beastmaster and Axe Storm with directional streaks tied to actual flights. Verified recall, asymmetric returns, hover, pause, interruption and animation r…
- Render Hurl's travelling and spinning great axe (`mobile`, 2026-12-15): Retained the existing pooled Hurl implementation. The oversized cyan great axe is distinct from ordinary and heavy pairs during travel, stationary spin and return. All three axes can appear together without Hurl affecti…

## Next tasks

- Verify ranked tree inspection and landscape sizing (`test`)
- Verify every rank and specialization boundary (`test`)
- Exercise all combat combinations through SkillRunner (`test`)
- Verify the arc, Skills, hint and pause together (`test`)
- Verify pooled axe visuals and overlapping encounter cues (`test`)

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
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxePassiveCompatibility -testResults Logs/t16-axe-passives.xml — The default PATH resolves to the Unity management CLI, … (found by "Verify ordinary axes, passive combinations and Hound behavi…")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterTriggers -testResults Temp/t18-editmode.xml -logFile - — default PATH resolves the Unity management… (found by "Add eligible-enemy counts for Axe Master automatic casts")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.WhirlingAxesTests -testResults Temp/t20-editmode.xml -logFile - — default PATH res… (found by "Implement Whirling Axes and recall the airborne pair")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Effects.AxeStormTests -testResults Temp/t21-editmode.xml -logFile - — default PATH resolve… (found by "Implement Axe Storm's independent timed multipliers")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Core.Run.AxeMasterLifecycleTests -testResults Temp/t22-editmode.xml -logFile - — default PATH r… (found by "Compose Axe Master combat in the run lifecycle")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.LongArcAuthoringTests -testResults Temp/t23-editmode.xml -logFile - — default PA… (found by "Author Long Arc's four ranks")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.HurlAuthoringTests -testResults Temp/t24-editmode.xml -logFile - — default PATH … (found by "Author Hurl's four ranks")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.SplitterAuthoringTests -testResults Temp/t25-editmode.xml -logFile - — default P… (found by "Author Splitter's three ranks")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.BattleRhythmAuthoringTests -testResults Logs/BattleRhythmAuthoringTests.xml — de… (found by "Author Battle Rhythm's three ranks")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.WhirlingAxesAuthoringTests -testResults Logs/WhirlingAxesAuthoringTests.xml — PA… (found by "Author Whirling Axes' three ranks")
- Failed before any change: Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testFilter Soulvail.Tests.Game.Authoring.AxeStormAuthoringTests -testResults Logs/AxeStormAuthoringTests.xml — PATH resol… (found by "Author Axe Storm's three ranks")
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterCatalog -testResults Logs/AxeMasterCatalog.xml — The default Unity CLI rejected -batchmode before any edits. Wi… (found by "Enable Axe Master in Beastmaster's second path slot")
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.StatusRowTests -testResults Library/t34-editmode.xml -… (found by "Display Battle Rhythm and Axe Storm on the status row")
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterSkills -testResults Library/t35-editmode.xml -logFile Library/t35-editor.log… (found by "Complete Axe Master controls in Pause and Skills")
- … and 23 more

## Waiting for an environment

- none

## Needed from the user

- nothing
