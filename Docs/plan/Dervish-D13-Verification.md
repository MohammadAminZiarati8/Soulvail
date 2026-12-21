# D13 verification

Unity 6000.3.23f1 on Windows, main. Compare with D12 at `14dd7e03` by full NUnit name, result and label. See the [D13 decisions and comparisons](Dervish-Implementation.md#d13) and [matched openings](Dervish-Baseline.csv).

## Runs

Times are UTC on 2026-12-21. Each XML started after its own submission. The identifiers also name the local XML files in `Logs/D13/`.

| Run | Submitted | Started | Ended | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---:|---:|---:|---:|---:|
| Before | 12:59:56 | 13:00:02 | 13:01:08 | 8 | 8 | 0 | 0 | 0 |
| EditFocus | 13:06:09 | 13:08:04 | 13:08:37 | 1288 | 1287 | 1 | 0 | 0 |
| FinalShots | 13:08:40 | 13:09:45 | 13:11:28 | 35 | 35 | 0 | 0 | 0 |
| SaveCheck | 13:11:55 | 13:12:04 | 13:12:06 | 48 | 48 | 0 | 0 | 0 |
| EditMode | 13:12:08 | 13:12:11 | 13:14:06 | 8818 | 8709 | 17 | 1 | 91 |
| PlayMode | 13:14:09 | 13:14:14 | 13:35:05 | 190 | 155 | 35 | 0 | 0 |
| BatchEdit | 15:27:06 | 15:27:21 | 15:28:42 | 8818 | 8708 | 18 | 1 | 91 |
| BatchFocus | 15:28:48 | 15:30:54 | 15:31:55 | 1288 | 1288 | 0 | 0 | 0 |

Before and FinalShots used the live Editor and included two temporary lineup and stride cases, removed before the full runs. FinalShots covered motion and effects. The 86 cases in the D11 PlayMode fixture selection all passed in the full run, including ten campaign cases. Play through all 30 stages used assisted clears in each place. The tests covered every boss gate, interrupted 24 → 25, ranked 25 → 26, repeated Continue, Home, defeat and victory. Disk restoration, old saves, partial ranks, Manual slots and transient cleanup passed with profile v5 and snapshot v8.

EditFocus and EditMode used the live Editor. AxeMasterResumeTests failed to replace a temporary stage-two save in `BaseOnly_ContinueKeepsBaseAndReopensSelection` during EditFocus and `ChoiceOnly_ExclusiveThroughGate_ReopensOnContinue` during EditMode. Both passed in SaveCheck and BatchEdit. Similar replacement failures were recorded before D13. In the live Editor both DPI checks passed and the complementary animator clock cases exchanged passed and inconclusive outcomes.

BatchEdit and BatchFocus ran with separate process temp directories in the unlocked project. BatchEdit matched all 8,809 D12 results and labels. All nine additional EditMode cases passed. PlayMode retained 35 earlier failures. The intermittent AxeMasterVisualTests overlapping-effects case passed, as did the additional 1.4/s motion case. No new failure reproduced.

The live and batch EditMode runs produced identical 48-row combat logs. The stress tests used AllocationAssert.None on warmed Core ticks. They do not measure allocations across the entire Unity frame. Physical Android touch, orientation, suspend/kill, GPU budgets and thermal soak remain unverified.

SaveShelter completed and profile.json retained its hash. The current run.json has a later write time than the full PlayMode result. Its original post-suite hash could not be verified after the session interruption. Both files retained their current hashes across the batch reruns.

## Full-suite failures and inconclusive cases

The following names are from BatchEdit and PlayMode. All matched D12.

### BatchEdit

~~~text
Failed Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Failed Soulvail.Tests.Game.LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Failed Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Failed Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Failed Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)
Inconclusive Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock
~~~

### PlayMode

~~~text
Failed Soulvail.Tests.PlayMode.AxeMasterPoolStressTests.MaximumRankAxeMaster
Failed Soulvail.Tests.PlayMode.AxeMasterPoolStressTests.PackleaderBaseline
Failed Soulvail.Tests.PlayMode.BeastmasterEntryTests.LockedHeroAndPlace_DoNotChangeTheCampaignPicks
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ABowThatIsNotAProjectileWeaponIsRefused
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ADegenerateStepDoesNothing(-1.0f)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ADegenerateStepDoesNothing(0.0f)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ADegenerateStepDoesNothing(float.NaN)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ADegenerateStepDoesNothing(float.PositiveInfinity)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_AHitchIsClampedToTheSnapshotStep
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(-0.1f)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.NaN)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.PositiveInfinity)
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_DisposeLandsEveryArrowInTheAir
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_NullArgumentsAreRefused
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ShootsOnlyStandingStill
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_StartReadsTheStickAndDisposeStops
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_TheRunningShotShootsOnTheMove
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Ranger_HoldsItsBowInTheLeftHandslot
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Ranger_TheArmsAreALayerMaskedToTheSpineAndUp
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Ranger_TheLegsAreADirectionalBlend
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Roll_TheBodyStaysInItsCapsule
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_ABowAlreadyDrawnReleasesWithoutDrawingAgain
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_AnArrowLandsAndTheDummyFlinches
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_FacesADummyInReachAndRaisesTheBow
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_LowersTheBowWhenNothingIsInReach
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_RunsWithTheBowDown
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_ShootsAtTheWeaponsCadence
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_StartsIdleWithNothingInRange
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Sandbox_StopsAndShoots
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Scene_FollowsTheRangerWithTheRunCamera
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Scene_HasTheGamesFloatingStick
Failed Soulvail.Tests.PlayMode.RangerSandboxTests.Scene_IsOutOfTheBuild
Failed Soulvail.Tests.PlayMode.RunBodyTests.Run_ADirectPlayWearsTheFirstShownClassesBody
Failed Soulvail.Tests.PlayMode.RunBodyTests.Run_WearsTheBodyItsClassNames("character.gravecaller")
Failed Soulvail.Tests.PlayMode.RunBodyTests.Run_WearsTheBodyItsClassNames("character.ranger")
~~~
