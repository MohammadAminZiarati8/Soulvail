# AR09 verification · Fixed Arena floor

24 December 2026 · Windows Editor 6000.3.23f1 · clean main base `0c82ee59` plus AR09. [Task and approval boundary](Arena-Implementation.md#phase-3--first-playable)

## Scope and registration

The [mode](../../Assets/_Project/Data/Modes/Arena.asset) is the fourth serialized [BootScope](../../Assets/_Project/Prefabs/Composition/BootScope.prefab) entry. [RunScope in Run](../../Assets/_Project/Scenes/Run.unity) appends one [ArenaView prefab](../../Assets/_Project/Prefabs/Arenas/Arena_Greybox.prefab) to the existing pool list. No existing room, mode, camera, input binding, schema, package or setting changed.

| Asset | Identity | GUID |
|---|---|---|
| Arena.asset | `mode.arena` | `8ae14c4d91314193bc53e5569fc26cd3` |
| Arena_Greybox.prefab | `arena.greybox`, ArenaView file ID `6979641719738451739` | `8f6267080e189764cae8f16cb793630f` |
| [NavMeshArena_Greybox.asset](../../Assets/_Project/Prefabs/Arenas/NavMeshArena_Greybox.asset) | NavMeshData, file ID 23800000 | `864468b187b33ec419d541078d0472aa` |

Keep the floor ID and both floor GUIDs through dressing. Existing snapshots validate the floor ID. The mode is endless from 1, one floor through the endless bound, free pick, path at 11, cap 30 / 29 points, boss cadence 5, curve `20 + 5.5 × level^1.4`, growth 3% HP and 2% damage. No Campaign XP, listed place, place prerequisite, stage boss, script, Ordeal, Sanctum or Veilrot. Both localization tables resolve the name. The sole regular row, `enemy.frog`, keeps existing AR05–08 persistence samples valid against the real catalog. Roster eligibility, additional rows and wave planning are deferred. No launch action, combat start or live spawning was added.

## Geometry and clearance

| Plan | Measured result |
|---|---|
| Flat 36 × 36 m | X and Z from −18 to +18, Y = 0, centred at origin. One 0.5 m deep floor box. |
| Clear central 16 × 16 m | The central square extends from −8 to +8 on both axes. The entire interior is clear of pillars, gates, passages, portals, hazards, decorative collision and steps. |
| Ring at 12–16 m | Continuous 4 m band measured perpendicular to each side. All four 4 × 4 m turns remain square and clear. The 14 m centreline is a 112 m circuit. |
| Start | (0,−6), identity rotation facing +Z. One arrival under the test driver. No entry walk, camera cut, transition or replacement. |
| Boss candidates | West (−6,0), east (+6,0), 12 m apart, both 8.485 m from start. The centre remains free, 6 m from start. Two separate pad references, excluded from the twelve entries. |

Indices follow `SpawnPoints` order, XZ metres. The exterior tick groups repeat at each marker projection and have no collision.

| Sector | Indices | First | Middle | Last | Ticks |
|---|---|---|---|---|---|
| North | 0–2 | (−9,16) | (0,16) | (9,16) | 1 |
| East | 3–5 | (16,−9) | (16,0) | (16,9) | 2 |
| South | 6–8 | (−9,−16) | (0,−16) | (9,−16) | 3 |
| West | 9–11 | (−16,−9) | (−16,0) | (−16,9) | 4 |

Minimum entry spacing is 9 m along a side and 9.899 m across a corner. The nearest entry is 10 m from start. Each centre sits 2 m inside collision. Measured controller radii including scaled skin were Frog 0.440 m, Croaker 0.968 m and Duneclaw 1.140 m. With the largest envelope an entry retains 0.860 m to its wall. The two interior candidates allow 9.72 m between those envelopes, or 4.86 m from either envelope to the centre.

Three straight escape routes from start to (0,−14) and (±14,−6) cleared all reserved centres simultaneously, allowing 1.14 m plus the player's 0.495 m. The narrowest approach to any reserved centre is 2 m. These are geometric candidates only. Occupation, live attack timing, path recovery under pressure, slab and stone layouts, and boss eligibility require later work.

## Navigation and collision

[GreyboxTests](../../Assets/_Project/Tests/Game/Arena/GreyboxTests.cs) reimport the assets, check GUIDs and references, sample the actual bake, measure all four walls and probe existing shot behavior. The surface collects child physics geometry on Default, just the floor. Humanoid type 0, radius 0.4 m, height 2 m. A 512-cell tile with 0.1 m voxels and origin (−20,0,−20) places the whole floor inside one tile. No runtime bake, links, walkable rim or backdrop.

- The mesh measured ±17.600 m along both axes, 35.2 × 35.2 m, Y = 0.050 m. This gives a 0.4 m agent inset and 1.6 m of mesh past the outer ring. Keep larger bodies within their own radius plus skin, since a default agent bake alone cannot ensure that clearance.
- All 1,225 points on the one-metre grid from −17 through +17 sampled without lateral displacement above 1 mm and traced directly to centre. All 756 ordered, distinct paths between 28 anchors completed with a clear NavMesh ray. Anchors include all entries, both pads, start, centre and four corners at each of 12, 14 and 16 m. A live agent warped to every marker and calculated a complete route back to start in each of three scenes.
- Four overlapping 38 × 1 m perimeter boxes extend vertically from −0.5 to +3 m. All 148 horizontal physics rays at 37 offsets per side hit at 18 m. Only these boxes use Cover. The layer count of four represents the boundary. All twelve lines of sight from the hero were open. Snapshot traces hit all four sides and corners. Outbound axes turned at 18 m and returned to hand on each side. Cover-sensitive ricochets stopped at 18 m on each side. Ordinary target-point shots retain existing semantics. No global projectile rule changed.
- [Traversal](../../Assets/_Project/Tests/PlayMode/GreyboxTraversalTests.cs) used the private AR06 reservation with eligible disposable profiles and seed 909. The real Run scope loaded each body and consumed the request. The session stayed idle. The fixture supplied a single existing arrival event and 50 ms movement intents. Each hero walked the full outer circuit, pushed outward, used the movement slot and walked back from all eight sides and corners.
- The player controller has a 0.45 m radius and 0.045 m skin. Walk, 10 m forced throw, Ranger roll (5 m / 0.3 s) and Dervish Wind Glide (6 m / 0.5 s) stopped at 17.505 m on sides and 17.5182 m per axis at corners. The Beastmaster swap landed at 17.4 m per constrained axis and returned the Hound to the hero's origin.
- Pets move by transform. The new 0.6 m inset only applies on this prefab. Bind, fall, walking and leap targets share the limit. Hound, Pack Hound and Boar were driven beyond each boundary, then back. Other floors retain the zero default. The Dervish wind view now waits for simulation state before drawing combat effects on a composed idle scope.

## Camera and visual evidence

Only existing M_BoneGrey and M_ShowcaseGround materials, primitive boxes, a 0.2 m high visible rim, and an unwalkable 128 m square backdrop at Y = −0.25. No new lights, shadows, kit art or visual theme. FollowCamera remained at 57° pitch, zero yaw, 16 m and 60° short-side field. The Android aspect settings give 1.0 and 2.4. Projection tests used both endpoints with the player’s feet and head in view. The capture run measured up to 53.685 m on either axis at the backdrop plane against 64 m available. Narrow captures use 601 × 600, the first landscape pixel beyond square. Wide edges use 1440 × 600, wide centre 1296 × 540. Both landscape rotations share this projection. No hardware rotation, cutout or device check was inferred from the Editor.

| Unity captures | Reading |
|---|---|
| [Whole floor](Arena-AR09/Overview.png) · [Navigation and markers](Arena-AR09/Navigation.png) | Separate diagnostic overhead camera. White entries, green candidate pads, cyan start, black centre. Dots show sampled ground. The diagonal is a triangle edge. The overlay exists only in the capture. |
| [Narrow landscape](Arena-AR09/Narrow.png) · [Wide landscape](Arena-AR09/Wide.png) | Four sides, four corners and centre, clockwise from north. The dark background fills all crops. No foreground obstruction or visible void. The ticks are small at phone scale. |
| [Hero movement](Arena-AR09/Movement.png) | Centre, approach, motion and arrival using real bodies and collision adapters. These are scripted movement checks. The gameplay animation, HUD and full encounter loop remain separate checks. |

## Lifetime and compatibility

Three fresh EditMode pools alternated between a parked Campaign control and the fixed floor ten times each. One active surface above baseline, same greybox instance on every return, twelve spawn facts, correct start. Disposal removed registration and navigation samples. The separate PlayMode route kept one instance throughout, unloaded Run and checked the destroyed floor, empty pools and absent navigation before recreation. [Reload](../../Assets/_Project/Tests/Game/Adapters/ArenaReloadTests.cs) checked twelve entries, two pads and baked data alongside all eight Dunes markers before and after script reload. Reload does not resume a live fight.

[Disk fixtures](../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) and [PlayMode routing](../../Assets/_Project/Tests/PlayMode/ArenaRoutingTests.cs) use the actual serialized catalog. No injected duplicate mode. Test Start skips Arena in both directions. Its stage constructor refuses Arena, Menu lists only Jungle and Sunscar and Descent keeps its original rooms. The private development route remains unavailable from ordinary Play. Campaign 60601 continued then lost, stage 30 Test Start won, and 60602 resumed at stage 2 across alternating scopes. The inactive Arena file remained byte-identical. Prepared recovery, settlement, bonus replay and retirement across separate roots left Jungle 70801 byte-identical and credited 100 → 105 → 110 once. No external provider is connected.


## Investigation

Early runs are excluded from final counts. Counts here give passed / total. All other cases in those runs failed, with no skipped or inconclusive results.

- EditMode `919b1f4e` 341/459. Introducing rows from both campaigns at stage 1 violated catalog validation at `enemy.pitcher`. All 118 failures shared that catalog. Keeping the one row required by the existing snapshot fixtures fixed the identical filter in `d3e491a3` (459/459). No relaxation of stage validation.
- EditMode `01cf6bc8` 22/25. In `GreyboxTests.AlternatingParkAndRaiseKeepsOneSurfaceAndReleasesItOnDisposal` the fixture moved the pool with its player. The player now sits alongside the floor. `ReimportResolvesOneUnlistedFloorOutsideEveryStageRoster` now expects the actual Test Start refusal, `NotSupportedException`.
- The third failure, `GreyboxTests.GridAndAllOrderedRoutesAreOpenIncludingFourMetreTurns`, reproduced in `fe81cb42` (3/4). A complete path from (12,12) to (−14,−14) failed the straight navigation ray at the tile junction at (0,0). Rebuilt the surface in Unity on one tile. After rebaking, `ad2d4ae6` (12/13) measured a 17.600073 m ray to the edge because the mesh sits 0.05 m above ground. Allowed a 1 mm upper tolerance on 3D distance. The ordered rays all pass.
- PlayMode `d85b15ea` 21/22. `GreyboxTraversalTests.TraverseAndUnload("character.dervish")` exposed a null state in the effects view before simulation. Guarded idle drawing and expanded regression coverage to Dervish visuals. Three-hero repeats `92ea2d86`, `dbf4c68d` and `90a0a231` each passed 3/3. Repeated movement captures after camera settling to avoid framing the previous station. Removed temporary bake and capture code before the final PlayMode run.

<details>
<summary>Failed test names for the initial catalog error in 919b1f4e</summary>

```text
Soulvail.Tests.Game.Adapters.ArenaDiskTests.ActiveSkillsAndManualHolesSurviveJson
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(1)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(2)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(3)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(4)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(5)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(6)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(7)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AllSupportedRunVersionsRemainIndependent(8)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.AnUnresolvedTerminalCannotBeRetiredOrReplaced
Soulvail.Tests.Game.Adapters.ArenaDiskTests.BothOrdersPreserveOtherSlotAndProfile(True)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.BothOrdersPreserveOtherSlotAndProfile(False)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.CampaignReplacementFailureLeavesArenaUsableAndBothPrimariesIntact
Soulvail.Tests.Game.Adapters.ArenaDiskTests.CompetingRevisionsCannotBothCommit
Soulvail.Tests.Game.Adapters.ArenaDiskTests.DamagedRestPreservesTheAcceptedClear("path.ranger.marksman","path.ranger.missing")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.DamagedRestPreservesTheAcceptedClear("skill.ranger.quick-draw","skill.ranger.missing")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.DamagedRestPreservesTheAcceptedClear("skill.ranger.quick-draw","skill.beastmaster.pounce")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.DamagedRestPreservesTheAcceptedClear("\"restSeconds\":2.5","\"restSeconds\":0")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.DamagedRestPreservesTheAcceptedClear("\"reached\":1","\"reached\":2")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.FailedReplacementKeepsPrimaryAndAllowsExactRetry(False)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.FailedReplacementKeepsPrimaryAndAllowsExactRetry(True)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"version\":1","\"version\":2",Unsupported)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"rulesRevision\":1","\"rulesRevision\":0",Unsupported)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("mode.arena","mode.jungle")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("character.ranger","character.missing")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("enemy.frog","enemy.missing")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("arena.greybox","arena.missing")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("enemy.frog","bad id")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"revision\":1","\"revision\":0")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"sequence\":1","\"sequence\":9223372036854775808")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("00000001000000000000000000000000","00000000000000000000000000000000")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Prepared","Opening")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Prepared","Unknown")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Prepared","0")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Prepared","Terminal")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Normal","Boss")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("North","Invalid")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("Horde","Ambush")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"ordinal\":1","\"ordinal\":2")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"group\":1","\"group\":6")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"elite\":false","\"elite\":0")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"reached\":0","\"reached\":1")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"level\":1","\"level\":31")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"pending\":0","\"pending\":1")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"baseDue\":0","\"baseDue\":1")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"loadout\":[]","\"loadout\":null")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"manual\":[","\"manual\":[\"\",")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"taken\":[]","\"taken\":[null]")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"equipped\":[]","\"equipped\":[\"skill.unknown\"]")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("81.5","1e60")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("81.5","NaN",Corrupt)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("81.5","-1")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("18446744073709551615","-1")
Soulvail.Tests.Game.Adapters.ArenaDiskTests.InvalidArenaSurvivesReadWriteAndClear("\"seed\":-505","\"seed\":-505,\"seed\":3",Corrupt)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.OnlyTheNextRevisionAndExactTerminalAreWritable(True)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.OnlyTheNextRevisionAndExactTerminalAreWritable(False)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.OrphanBackupAndReadFailuresCannotAuthorizeAStart
Soulvail.Tests.Game.Adapters.ArenaDiskTests.RefusedOrphanCannotBePromotedOrOverwritten("{",Corrupt)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.RefusedOrphanCannotBePromotedOrOverwritten("{\"version\":1}",Invalid)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.RefusedOrphanCannotBePromotedOrOverwritten("{\"version\":2}",Unsupported)
Soulvail.Tests.Game.Adapters.ArenaDiskTests.TerminalBackupBlocksOlderActivePrimary
Soulvail.Tests.Game.Adapters.ArenaDiskTests.TornPrimaryAndSwappedPayloadsBlockOnlyTheirOwnSlot
Soulvail.Tests.Game.Adapters.ArenaReloadTests.BothSlotsSurviveDomainReload
Soulvail.Tests.Game.Adapters.ArenaReloadTests.TerminalBeforeProfileReplacementSettlesOnceAfterDomainReload
Soulvail.Tests.Game.Authoring.ContentValidationTests.Content_EveryShippedModePricesItsSanctum
Soulvail.Tests.Game.Authoring.ContentValidationTests.Content_EveryShippedModeSchedulesWhatItStocks
Soulvail.Tests.Game.Authoring.ContentValidationTests.Descent_Stage5_IsTheWarden
Soulvail.Tests.Game.Authoring.ContentValidationTests.EveryFailureMessage_NamesAPath
Soulvail.Tests.Game.Authoring.ContentValidationTests.EveryId_IsNamespacedForItsKind
Soulvail.Tests.Game.Authoring.ContentValidationTests.EveryLocKey_IsPresent
Soulvail.Tests.Game.Authoring.ContentValidationTests.EveryLocKey_ResolvesInEnglish
Soulvail.Tests.Game.Authoring.ContentValidationTests.EveryShippedMode_PricesItsEssence
Soulvail.Tests.Game.Authoring.ContentValidationTests.Jungle_Stage5_IsTheCroaker
Soulvail.Tests.Game.Authoring.ContentValidationTests.Modes_UnlockChainHasNoLoop
Soulvail.Tests.Game.Authoring.ContentValidationTests.Modes_UnlockedByIsFinite
Soulvail.Tests.Game.Authoring.ContentValidationTests.Modes_UnlockedByIsKnown
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_Cousins_Boot
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_Mossguard_Boots
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_MotherPitcher_Boots
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_PitcherBud_IsNotRostered
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_Shaman_Boots
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_StageFifteen_StartsWithTheWarlord
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_Stalker_Boots
Soulvail.Tests.Game.Authoring.JungleTests.Jungle_Thornweaver_Boots
Soulvail.Tests.Game.Authoring.ModeDefinitionTests.AllModeDefinitions_RosterIdsAreAuthored
Soulvail.Tests.Game.Authoring.ModeDefinitionTests.AllModeDefinitions_ValidUniqueIds
Soulvail.Tests.Game.Authoring.ModeDefinitionTests.EveryShippedMode_HasTheSanctumOff
Soulvail.Tests.Game.Authoring.ModeDefinitionTests.EveryShippedMode_HasTheVeilrotMeterOff
Soulvail.Tests.Game.Composition.ArenaLaunchTests.AForeignHeroCannotTakeOverAStageRestore
Soulvail.Tests.Game.Composition.ArenaLaunchTests.ArenaScopeIgnoresEvenCampaignTaggedLifecycleEvents
Soulvail.Tests.Game.Composition.ArenaLaunchTests.BadSharedProfileBlocksBothSlots
Soulvail.Tests.Game.Composition.ArenaLaunchTests.DisposedBootDropsLateArenaWithoutChangingCampaign
Soulvail.Tests.Game.Composition.ArenaLaunchTests.EmptySlotsPermitOneFreshRequestOnly
Soulvail.Tests.Game.Composition.ArenaLaunchTests.FirstHealthySlotDoesNotWaitForOrGetReplacedByTheOther(True)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.FirstHealthySlotDoesNotWaitForOrGetReplacedByTheOther(False)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.MissingCatalogReferencesBlockOnlyTheAffectedSlot
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("prepared")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("terminal")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("unbound")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("lineage")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("attempt")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("settled")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("future")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("locked")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.NoResumeOrNewRunOverUnresolvedAttempt("missing")
Soulvail.Tests.Game.Composition.ArenaLaunchTests.RejectsMixedWrongAndStalePayloadsBeforeStarting
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(True,Unavailable)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(True,Corrupt)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(True,Unsupported)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(True,Invalid)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(True,RecoveryRequired)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(False,Unavailable)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(False,Corrupt)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(False,Unsupported)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(False,Invalid)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.SlotFaultOnlyBlocksItsOwnLaunch(False,RecoveryRequired)
Soulvail.Tests.Game.Composition.ArenaLaunchTests.UnownedCampaignHeroIsNotSubstituted
Soulvail.Tests.Game.Content.SunscarTests.Scorpling_InNoRoster
```

</details>

## Verification runs

Windows batch Editor in an unlocked worktree through [UnityChecks](../../Tools/UnityChecks.cs). Fresh per-job XML, UTC on 24 December 2026. Focused filters cover the affected catalog consumers, authoring, pools, sensors, movement, camera, saves and progression. Run composition, scene disposal, shelter, hero views and checkpoints needed PlayMode. The unchanged content and control paths have targeted regression cases. No unfiltered suite. None of the [17 AR01 failures](Arena-AR01-Verification.md#7-failed-test-classification) belong to these filters. No claim of fixes to those unrelated cases.

| Mode · job prefix | Submitted | XML start–end | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| EditMode · `9335f7ca` | 22:12:32 | 22:15:04–22:15:47 | 1,475 | 1,475 | 0 | 0 | 0 |
| PlayMode · `b25d7a83` | 22:28:38 | 22:28:57–22:36:01 | 95 | 95 | 0 | 0 | 0 |

All 1,570 selected cases passed. No final failing test names. No C# diagnostic, import failure or unhandled exception in the final Editor logs. The 13 touched C# files passed the whitespace gate. Local document links and Git whitespace checks passed.

<details>
<summary>Fixture filters and counts from the final XML</summary>

**EditMode** · BoarTests (10), PackHoundTests (8), PetFollowTests (4), PetSystemTests (10), AxeCoverTests (7), AxeSystemTests (11), FocusResolverTests (11), FocusTrackerTests (17), PlayerMotorTests (19), PlayerProjectileTests (27), ProjectileSystemTests (27), WildSwapTests (11), WindGlideTests (20), RicochetShotTests (17), WhirlwindTests (14), ClassUnlocksTests (21), PlaceUnlocksTests (5), ArenaScoreTests (38), RunSessionResumeTests (58), ArenaSnapshotTests (11), PlayerProfileTests (11), SaveDtoTests (63), SaveMigrationTests (25), TestStartTests (10), StageFlowTests (77), ArenaDiskTests (62), ArenaReloadTests (2), ArenaSettlementTests (54), DervishUnlockTests (10), InputAdapterTests (7), LineOfSightSenseTests (21), LocalJsonSaveStoreTests (80), OpenGroundSenseTests (7), PlaceWriterTests (9), SaveWriterTests (19), ShardWriterTests (16), SnapshotBuilderTests (15), ArenaEntryTests (10), ArenaPoolTests (22), ArenaViewTests (64), GreyboxTests (5), ContentValidationTests (32), JungleTests (79), ModeDefinitionTests (45), ArenaLaunchTests (29), ClassSelectRosterTests (8), DervishResumeTests (18), InstallerTests (23), ResumeFlowTests (50), CampaignProgressionTests (8), JungleArenaRotationTests (3), SunscarTests (124), LocalisationSweepTests (14), HomeScreenTests (22), PlaceListTests (11), TestStartPanelTests (10), ChargeMotionSwapTests (4), ChargeMotionThrowTests (5), DervishAnimatorTests (35), FollowCameraTests (4), PetViewsTests (8), PlayerViewTests (3), WildSwapLeapTests (5).

**PlayMode** · ArenaRoutingTests (2), AxeMasterCheckpointTests (4), BeastmasterEntryTests (5), BootSmokeTests (15), DervishVisualTests (13), FrameOrderTests (21), GreyboxTraversalTests (3), PoolingLifecycleTests (6), RunBodyTests (3), SaveShelterTests (17), WindGlideMotionTests (6).

</details>

## Save protection and limits

The initial live inventory was one 870-byte `profile.json`. The independent backup is in `%TEMP%/Soulvail-AR09-310bc249/original`. Before each batch, the wrapper checked for Unity, the lock and any active shelter. It verified the backup and parked the original outside the live directory. Twelve disposable files covered the primary, `.tmp`, `.bak` and `.backup` forms of profile, run and Arena. EditMode disk fixtures used isolated directories. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) additionally protected the live paths during PlayMode.

After the capture job `90a0a231` the wrapper session was interrupted. After checking Editor exit, lock and shelter absence, I verified all twelve files against the manifest and their contents, checked the parked profile and separate copy, archived the disposable files outside the live directory and restored the original. The next batch began with a fresh inventory and hash check.

The live profile, initial hash and separate backup match SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. All twelve final sentinels matched. No extra save, staging file, parked original or pending shelter remained. No save schema, project setting or package diff.

AR09 covers the bare floor and scripted traversal in the Editor. The rim and collision corners are square. Visual bevels and final orientation cues remain subject to art direction. No device performance, touch, human readability, loaded crowd, live combat, power loss or boss-layout result is implied. Public entry stays disabled. Stop before AR10–11.
