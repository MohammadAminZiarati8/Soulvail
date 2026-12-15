# Progress — Soulvail

Written by Auto Meta Harness after every task (2026-12-15T09:59:07.332Z); do not edit. The Auto Meta Harness database is the source of truth.

## Current phase

Phase 5 · Verify continuation, balance and campaign completion — Deliver a locally reviewable Axe Master build that survives campaign transitions and preserves existing heroes, saves, rewards and performance.
Overall 0% accepted, 97% built (0 accepted and 160 built of 165 weight); tasks: 48 done, 1 ready, 1 pending.

1. Establish the playable campaign and Editor baseline — 0% (in progress)
2. Improve returning throws and ranked skill inspection — 0% (in progress)
3. Make all six Axe Master skills playable — 0% (in progress)
4. Complete combat controls and visual feedback — 0% (in progress)
5. Verify continuation, balance and campaign completion — 0% (in progress)

## Recently completed

- Verify ranked tree inspection and landscape sizing (`test`, 2026-12-15): All 79 TreeScreenTests passed, including 10 new cases. The pre-edit fixture passed 69 tests with no failures. The new cases cover locked Ranger preview switching at level 10, free and permanent path choice at level 11 w…
- Profile repeated maximum-rank casts and transitions (`test`, 2026-12-15): Preserved both fixtures and their Unity metadata, including the 10 m Long Arc assertion. The pinned Unity 6000.3.23f1 commands produced fresh results for all three cases. One EditMode case and both PlayMode cases passed…
- Exercise the complete checkpoint journey in PlayMode (`test`, 2026-12-15): Retained the checkpoint fixture and driver. The exact Unity 6000.3.23f1 command exited 0 after retrying with normal Windows access for licensing. All four scenarios passed in 58 seconds. Jungle and Sunscar both advanced…
- Verify repeated restores and existing roster compatibility (`test`, 2026-12-15): Unity 6000.3.23f1 passed all 16 AxeMasterCompatibility cases across the save, roster, and reward fixtures. A separate run passed all 150 related EditMode tests. Both runs had zero failures or skips. The onboarding full …
- Verify pooled axe visuals and overlapping encounter cues (`test`, 2026-12-15): Unity 6000.3.23f1 passed 7 EditMode and 4 PlayMode cases with zero failures or skips. The fixtures verified Axe Master’s cyan edges, Long Arc hover, Splitter’s heavy pair, Hurl’s separate body, Whirling Axes recall, and…
- Verify the arc, Skills, hint and pause together (`test`, 2026-12-15): Added the missing --restore-time-manager option to UnityChecks.cs. It refuses pre-existing edits, restores only Unity’s documented rewrite after Editor exit, preserves failed results, and leaves default invocations unch…
- Exercise all combat combinations through SkillRunner (`test`, 2026-12-15): Added deterministic SkillRunner coverage using the shipped Beastmaster and all 20 Axe Master ranks. Fresh Unity 6000.3.23f1 results show 38 passing category cases with zero failures or skips across both game fixtures an…
- Verify every rank and specialization boundary (`test`, 2026-12-15): All 48 AxeMasterProgression EditMode tests passed across the four requested test files. Fresh XML confirms all 20 rank purchases and their refusal cases, level 10 previews, free level 11 confirmation, and independent ga…
- Verify ordinary axes, passive combinations and Hound behavior (`test`, 2026-12-15): All 80 Unity EditMode tests passed across the six AxePassiveCompatibility fixtures in both test assemblies, including 22 new cases. The tests use simulated time, independent per-axe hit counts, and recorded events and i…
- Exercise both campaign entry routes in Unity (`test`, 2026-12-15): Verified ordinary Play and accelerated Test Start with Beastmaster in the real Jungle and Sunscar scenes. Ordinary Play began at stage 1. Both stage-25 starts reached level 30 with 29 unspent points, no purchased nodes,…

## Next tasks

- Review normal progression and the full build in Unity Editor (`test`)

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
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Soulvail.Tests.Game -testFilter Soulvail.Tests.Game.Presentation.TreeScreenTests -testResults Logs/t17-ranked-tree.xml … (found by "Verify ranked tree inspection and landscape sizing")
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
- Failed before any change: Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterProgression -testResults Logs/AxeMasterProgression.xml rejected -batchmode on the default PATH because Unity re… (found by "Verify every rank and specialization boundary")
- … and 33 more

## Waiting for an environment

- none

## Needed from the user

- nothing
