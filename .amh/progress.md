# Soulvail progress

## Onboarding baseline

- Revision `dc415e7749ea680274b996173f05a16acd656f76` matched both the lane HEAD and `refs/heads/main`. The lane started with no tracked edits.
- The existing game starts at Boot and offers Heroes, Play, Places and local Continue. Jungle and Sunscar have 30 stages each. Ranger, Oathbound and Beastmaster are in the roster. Beastmaster throws a returning pair, has the original Hound and Wild Swap, and can choose Packleader from level 11. The second and third path cards are disabled. The in-run tree, Auto/Manual skill controls, checkpoints, rewards and developer Test Start already exist. See the [repository map](context/repo-map.md).
- This release adds one Beastmaster specialization, Axe Master, with six skills and twenty ranks. It is for local Unity development review and preserves the existing roster, progression and campaign flows. See the [approved blueprint](blueprint/blueprint.md).
- The requested historical requirements, decisions and progress files were absent from the archive. The current [requirements](requirements.final.md), [decisions](decisions.md) and implementation establish the baseline. The approved `main` instruction governs branch references.

## Pre-change verification

Unity 6000.3.23f1 ran on Windows against the lane root. Logs and NUnit XML are local ignored artifacts in `Logs/UnityBaseline-2571e5ace12048a8b64432d139c2891f/`. Run commands used the versioned `Unity.exe` and the lane path for `<project>`.

```text
Unity.exe -batchmode -forgetProjectPath -projectPath <project> -runTests -testPlatform EditMode -testResults <fresh EditMode.xml> -logFile <EditMode.log>
Unity.exe -batchmode -forgetProjectPath -projectPath <project> -runTests -testPlatform PlayMode -testResults <fresh PlayMode.xml> -logFile <PlayMode.log>
Unity.exe -batchmode -forgetProjectPath -projectPath <project> -quit -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk -logFile <Android-retry.log>
```

| Check | Outcome | Evidence |
| --- | --- | --- |
| NUnit EditMode | Failed, exit 2. 7,354 passed, 21 failed, 1 inconclusive and 91 skipped, out of 7,467. | `EditMode.xml` and `EditMode.log`. XML start/end 2026-12-14 19:00:37–19:02:22 UTC. |
| NUnit PlayMode | Failed, exit 2. 37 passed and 33 failed, out of 70. Zero inconclusive or skipped. | `PlayMode.xml` and `PlayMode.log`. XML start/end 2026-12-14 19:02:50–19:03:53 UTC. |
| Development Android APK | Failed, exit 1. IL2CPP hit a disk-full `IOException` while writing `Library/Bee/artifacts/Android/il2cppOutput/cpp/analytics.json`. The build reported one error and produced no APK. | `Android-retry.log`. The earlier startup attempt is in `Android.log`. |

`profile.json` and `run.json` fingerprints, including file absence, matched before and after each suite. PlayMode used the repository's `SaveShelter`. The initial restricted-shell EditMode launch stalled in Unity licensing and produced no NUnit XML. Its log is `Logs/UnityBaseline-8455d51bf19841778930a397b8b671dc/EditMode.log`. The licensed Windows retry produced the fresh result above. The first Android launch ran out of disk space before the build method, with `CS0016` and `CS0041` while writing assemblies and PDBs. The retry used the existing development method after space became available.

## Known issues and follow-ups

- Failed before any change: `Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk` ran out of disk space during IL2CPP. The method reached the player build and reported `Build Finished, Result: Failure`.
- Failed before any change: Unity EditMode suite. The 21 failing cases are listed below. The one inconclusive case was `PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock`.
- Failed before any change: Unity PlayMode suite. The 33 failing cases include a Boot menu assertion, 29 Ranger sandbox setup failures resolving `IRunSession`, and three run-body cases logging an Animator without a playing controller.

### EditMode failing cases

- `Adapters.SaveWriterTests.Writer_ObservesEveryFault`
- `Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree`
- `LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput`
- `Presentation.HeroesTabTests.HeroesTab_LockedOrPoor_DisablesCta(True)`
- `Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset`
- `Presentation.HeroGridTests.Card_Locked_GreyWithPrice`
- `Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem`
- `Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame`
- `Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass`
- `Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName`
- `Presentation.HeroGridTests.Grid_FitsPortrait(0)`
- `Presentation.HeroGridTests.Grid_FitsPortrait(1)`
- `Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder`
- `Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver`
- `Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame`
- `Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun`
- `Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo`
- `Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild`
- `Presentation.PlaceListTests.PlaceList_OpenTap_UpdatesSelectionAndPlayPill`
- `Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)`
- `Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)`

### PlayMode failing cases

- `BootSmokeTests.Descend_StartsARun_RefusesASecondTap_AndUnloadsCleanly`
- `RangerSandboxTests.Loop_ABowThatIsNotAProjectileWeaponIsRefused`
- `RangerSandboxTests.Loop_ADegenerateStepDoesNothing(0.0f)`
- `RangerSandboxTests.Loop_ADegenerateStepDoesNothing(-1.0f)`
- `RangerSandboxTests.Loop_ADegenerateStepDoesNothing(float.NaN)`
- `RangerSandboxTests.Loop_ADegenerateStepDoesNothing(float.PositiveInfinity)`
- `RangerSandboxTests.Loop_AHitchIsClampedToTheSnapshotStep`
- `RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(-0.1f)`
- `RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.NaN)`
- `RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.PositiveInfinity)`
- `RangerSandboxTests.Loop_DisposeLandsEveryArrowInTheAir`
- `RangerSandboxTests.Loop_NullArgumentsAreRefused`
- `RangerSandboxTests.Loop_ShootsOnlyStandingStill`
- `RangerSandboxTests.Loop_StartReadsTheStickAndDisposeStops`
- `RangerSandboxTests.Loop_TheRunningShotShootsOnTheMove`
- `RangerSandboxTests.Ranger_HoldsItsBowInTheLeftHandslot`
- `RangerSandboxTests.Ranger_TheArmsAreALayerMaskedToTheSpineAndUp`
- `RangerSandboxTests.Ranger_TheLegsAreADirectionalBlend`
- `RangerSandboxTests.Roll_TheBodyStaysInItsCapsule`
- `RangerSandboxTests.Sandbox_ABowAlreadyDrawnReleasesWithoutDrawingAgain`
- `RangerSandboxTests.Sandbox_AnArrowLandsAndTheDummyFlinches`
- `RangerSandboxTests.Sandbox_FacesADummyInReachAndRaisesTheBow`
- `RangerSandboxTests.Sandbox_LowersTheBowWhenNothingIsInReach`
- `RangerSandboxTests.Sandbox_RunsWithTheBowDown`
- `RangerSandboxTests.Sandbox_ShootsAtTheWeaponsCadence`
- `RangerSandboxTests.Sandbox_StartsIdleWithNothingInRange`
- `RangerSandboxTests.Sandbox_StopsAndShoots`
- `RangerSandboxTests.Scene_FollowsTheRangerWithTheRunCamera`
- `RangerSandboxTests.Scene_HasTheGamesFloatingStick`
- `RangerSandboxTests.Scene_IsOutOfTheBuild`
- `RunBodyTests.Run_ADirectPlayWearsTheFirstShownClassesBody`
- `RunBodyTests.Run_WearsTheBodyItsClassNames("character.gravecaller")`
- `RunBodyTests.Run_WearsTheBodyItsClassNames("character.ranger")`

## Focused acceptance

- `git rev-parse --verify refs/heads/main` returned the baseline revision. `dotnet run --file Tools/UnityChecks.cs -- --check` located Unity 6000.3.23f1.
- The launcher selected `AxePairTests` and `Soulvail.Tests.Game.Authoring.PackleaderPathTests` in EditMode. All 24 tests passed. Evidence is under `Logs/UnityChecks/3c3bcc0916a346749bf72245d303628a/`.
- The launcher selected `SaveShelterTests` in PlayMode. All 10 tests passed. Evidence is under `Logs/UnityChecks/1a8e23bb31264e01ac7ed69ac63f5e33/`. The original profile fingerprint and absence of a checkpoint were verified after acceptance.
- A temporary Editor stand-in verified rejection of empty, stale and missing XML, absent fixtures, failed or inconclusive tests, compilation errors, nonzero Editor exit and invalid arguments. The real Editor runs used Windows. The Linux discovery path was inspected without a Linux Editor run.
