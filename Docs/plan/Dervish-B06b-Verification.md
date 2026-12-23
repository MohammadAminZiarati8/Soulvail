# B06b · Bladedancer presentation and controls

The owner approved B06a at `5aa0fd38` on 2026-12-23. B06b is ready for playtest. [Plan](Dervish-Implementation.md) · [Combat video](../../art/Dervish/Review/B06b-Combat.mp4) · [All 29 purchases](../../art/Dervish/Review/B06b-Full.jpg)

## Review in Unity

Open [Boot](../../Assets/_Project/Scenes/Boot.unity) and press Play. For an inspection that leaves the current selection alone, open **Heroes → Dervish → Preview Bladedancer · Lv 11**. Rotate the model by dragging. Tap any of the six icons to jump to its gate and ranks. Scroll back up and tap **Back to base skills**. Only the preview clone changes. The locked action still gives the unlock condition. Defeat the Buried King in stage 30 of The Sunscar, return Home and use **Heroes → Dervish → Select** for a run.

| Heroes | Base | Path | Scroll to the end |
|---|---|---|---|
| Locked | [DA10](../../art/Dervish/Review/B06b-Heroes-Locked-Base.jpg) | [B02 and shortcuts](../../art/Dervish/Review/B06b-Heroes-Locked-Preview.jpg) | [Unlock condition](../../art/Dervish/Review/B06b-Heroes-Locked-Last.jpg) |
| Owned | [DA10](../../art/Dervish/Review/B06b-Heroes-Owned-Base.jpg) | [B02 and shortcuts](../../art/Dervish/Review/B06b-Heroes-Owned-Preview.jpg) | [Select and final ranks](../../art/Dervish/Review/B06b-Heroes-Owned-Last.jpg) |

**Test start (dev) writes real progress and can replace a checkpoint.** Use a disposable profile for manual starts. For a repeatable, sheltered run use Window → General → Test Runner → PlayMode and the two methods listed below under live tests. The captures use the Jungle for the run and The Sunscar for the unlock.

| Test start (dev) → stage → Start | Inspect |
|---|---|
| 7 → level 10 | Use the level star or **Pause → View Tree**. Tap [Bladedancer](../../art/Dervish/Review/B06b-Locked.jpg) and any grey node. Choose is disabled. Save the nine points or spend them on the base skills. |
| 7 → earn level 11 | Reopen the tree. Tap [Bladedancer → Choose](../../art/Dervish/Review/B06b-Selection.jpg) once. [After choice](../../art/Dervish/Review/B06b-Chosen.jpg) the count stays at 10 if nothing was spent. Close and resume for the 0.4 s shimmer. |
| 8 → level 12 | Quick access to Blade Mastery and Fan of Blades. Tap a green node and Learn. Check [current and next rank](../../art/Dervish/Review/B06b-Compare.jpg), pips and cost. |
| 9 → level 13 | Earn level 14 for Razor Dance and Dancing Blades. |
| 11 / 12 → level 16 / 17 | Check Perfect Rhythm on either side of its gate. |
| 14 / 15 → level 19 / 20 | Check Thousand Cuts on either side of its gate. |
| 25 → level 30 | Buy [all 20 path and nine base ranks](../../art/Dervish/Review/B06b-Full.jpg) for zero remaining points. Try taking Crosswind first and last in separate runs. |

On compact screens, drag the card list, skill grid and lower description separately. [Pseudo at about 569 × 320 dp](../../art/Dervish/Review/B06b-Compact.jpg) shows both scroll tracks. The image shows the start of the scroll, with more text and rows below the masks. The action stays visible. EditMode tested every tile at 568 × 320 and 480 × 320 dp and the Skills list at 440 × 240 dp, including text bounds. The Editor applies a minimum scale to landscape skill controls only when the safe height is at least 600 pixels. Device DPI rules are unchanged.

### Appearance

| View | Before | During | After |
|---|---|---|---|
| Run camera | [Base](../../art/Dervish/Review/B06b-Base-Run.jpg) | [Shimmer](../../art/Dervish/Review/B06b-Shimmer-Run.jpg) | [Chosen](../../art/Dervish/Review/B06b-Look-Run.jpg) |
| Detail camera | [Base cuffs and fans](../../art/Dervish/Review/B06b-Base.jpg) | [Tint](../../art/Dervish/Review/B06b-Shimmer.jpg) | [B02 cuffs and fans](../../art/Dervish/Review/B06b-Look.jpg) |

The live check observed one PathChosen event, ignored a repeated confirmation and measured the existing 0.4 s effect within a 0.06 s tolerance. The tree held the effect while paused. The detail camera followed the animated body for the stills. All 29 purchases retained the same look, skeleton, root bone, body scale, approved mesh and materials, both fan objects, parents and local scales. No character, weapon, animation or combat effect assets changed.

## Icon key

Each link opens the original transparent 256 × 256 sprite. All ranks reuse their branch sprite. [Drawing source](../../Tools/B06b/icons.py) · [Six shortcuts in Heroes](../../art/Dervish/Review/B06b-Heroes-Owned-Preview.jpg) · [Native 720p HUD](../../art/Dervish/Review/B06b-HudManual.jpg)

| Icon | Level | Ranks | Read it as |
|---|---|---|---|
| [Blade Mastery](../../Assets/_Project/Art/UI/Icons/Icon_BladeMastery.png) | 11 | 4 | Single blade and glint, passive |
| [Fan of Blades](../../Assets/_Project/Art/UI/Icons/Icon_FanOfBlades.png) | 11 | 4 | Spread from a common grip, active |
| [Razor Dance](../../Assets/_Project/Art/UI/Icons/Icon_RazorDance.png) | 14 | 3 | Three blades, passive Twin follow-up |
| [Dancing Blades](../../Assets/_Project/Art/UI/Icons/Icon_DancingBlades.png) | 14 | 3 | Circular orbit, active |
| [Perfect Rhythm](../../Assets/_Project/Art/UI/Icons/Icon_PerfectRhythm.png) | 17 | 3 | Rising chevrons, passive and status |
| [Thousand Cuts](../../Assets/_Project/Art/UI/Icons/Icon_ThousandCuts.png) | 20 | 3 | Crossed cuts, active |

![Unscaled active arc, Wind Glide and passive icons](../../art/Dervish/Review/B06b-Arc.png)

### Casting and feedback

Open [Pause](../../art/Dervish/Review/B06b-Pause.jpg) → Skills. The [Auto](../../art/Dervish/Review/B06b-Auto.jpg), [Manual](../../art/Dervish/Review/B06b-Manual.jpg) and [Pseudo](../../art/Dervish/Review/B06b-PseudoSkills.jpg) lists show the learned actives in purchase order. Each row uses the first rank as the command identity and the tree for the current rank. The HUD keeps its layout across purchase orders. Switch a row and resume. The [A badge](../../art/Dervish/Review/B06b-HudAuto.jpg) means Auto. A tap requests one manual cast in either mode with a valid target and a ready skill. Hold for 0.45 s to switch modes once without firing on release. Upgrade a cooling skill and check the existing countdown. Wind Glide uses its separate large button or Space. To check mirroring during Play, find the SkillArc component in the Run scene and toggle **Left Handed**.

| Active | Auto condition | Base → final cooldown |
|---|---|---|
| Crosswind | Group of 3+ or a targetable boss in range | 8 → 6 s |
| Fan of Blades | Cluster of 3+ or a targetable boss in fan range | 7 s |
| Dancing Blades | Targetable enemy closer than 4 m | 10 s |
| Thousand Cuts | 5+ in the strike area or a vulnerable boss | 16 s |

![Native HUD crops for one to five stacks](../../art/Dervish/Review/B06b-Rhythm.png)

Land successive primary attacks. Perfect Rhythm caps at three at rank one and five from rank two. Its icon below the HP bar shows the count, sweep and time to the next loss. Miss for an immediate loss or stop attacking for three seconds, then lose one per second until the icon disappears. The thin Flow track fills below HP. The dark badge to the right of HP counts Trance attacks. [Warning overlap](../../art/Dervish/Review/B06b-Warning.jpg) shows five Rhythm stacks and one Trance attack remaining. The read-only status projection takes its clock from the existing combat mechanic. The eight-slot board retains one entry until the final stack. Tests combined it with poison and six synthetic effects, verified ordering through expiry and checked all five counts.

## Verification

Unity 6000.3.23f1 on Windows, 2026-12-23. **572/572 EditMode and 15/15 PlayMode**, zero failed, inconclusive or skipped by latest result per fully qualified case. The first interactive Editor session closed without fresh results. All counted tests ran with the pinned Unity batch runner. Each XML start time was later than its recorded submission. Shared UI changes warranted coverage of other heroes, both hands, safe areas and localization. No full-suite run.

### Live tests

- [BootSmokeTests](../../Assets/_Project/Tests/PlayMode/BootSmokeTests.cs) · `Dervish_BuriedKingClearUnlocksSelectionAfterHome` inspected the locked and owned sheets around the Sunscar unlock and replay, checked the clone, all 20 entries and unchanged selection, then selected the hero.
- [DervishCampaignTests](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs) · `BladedancerChoiceAndEquipment` at stages 7 and 25 exercised the live controls. The level 10 case granted the remaining XP through LevelTracker. The level 30 case pressed orbit, cuts, fan and Crosswind, then held Fan and verified its next automatic cast after cooldown. The [seven-second video](../../art/Dervish/Review/B06b-Combat.mp4) is 210 consecutive frames at 30 fps before the hold. Five durable frogs kept targets available through the boss's underground phase. The test protected and healed the player. These are control checks, with no balance or performance conclusion.
- The other 12 cases covered SaveShelter and `FocusCastAndGlideTogether` with pointer and keyboard. The profile SHA-256 matched before and after. No checkpoint existed before or after and no shelter files remained. Set `SOULVAIL_CAPTURE` to an output directory before launching Unity to reproduce the optional renders. The run panels use a camera canvas for recording. The native status crops use frames 28, 67, 87, 108 and 165.

### Focused results

[BladedancerControlTests](../../Assets/_Project/Tests/Game/Presentation/BladedancerControlTests.cs) passed all 19 cases including repeated HUD refresh without allocations. Other groups covered D09 controls, HUD and localization, Heroes and overlays, preview and B02, tree and arc, Skills, progression, skill runner, status clocks and board, and Axe Master interactions.

| XML | UTC start | Total | Passed | Failed | Inconclusive |
|---|---|---:|---:|---:|---:|
| e2 | 14:09:16 | 526 | 516 | 10 | 0 |
| e3 | 14:17:04 | 382 | 368 | 14 | 0 |
| e4 | 14:21:10 | 346 | 343 | 3 | 0 |
| e5 | 14:25:01 | 309 | 309 | 0 | 0 |
| e6 | 14:27:34 | 70 | 70 | 0 | 0 |
| p1 | 14:11:18 | 15 | 14 | 1 | 0 |
| p2 | 14:13:53 | 3 | 3 | 0 | 0 |
| p3 | 14:22:22 | 3 | 3 | 0 | 0 |
| p4 | 14:26:25 | 3 | 3 | 0 | 0 |

Initial findings led to corrections in other heroes’ spacing and locked tint, the mode assertion, three old Pseudo padding rows, safe area scaling, and subpixel scroll tolerance. The first combat run lost its target underground. Later passes added the persistent targets and checked the real Auto cast. The Pseudo capture now measures the camera canvas after its size changes.

<details>
<summary>Earlier failing cases, all passed on rerun</summary>

- e2 · `LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput`
- e2 · `BladedancerControlTests.PauseAndMirroredHudFollowIdsAcrossPurchaseOrders(False,"English")`
- e2 · `BladedancerControlTests.PauseAndMirroredHudFollowIdsAcrossPurchaseOrders(True,"Pseudo")`
- e2 · `TreeScreenTests.RankedLandscape_CutoutsAndScrollKeepEveryTargetReachable("Ranger","Pseudo",568,320,2.0f,-1)`
- e2 · `TreeScreenTests.RankedLandscape_CutoutsAndScrollKeepEveryTargetReachable("Ranger","English",886,320,3.0f,-1)`
- e2 · `TreeScreenTests.RankedLandscape_CutoutsAndScrollKeepEveryTargetReachable("Beastmaster","Pseudo",640,320,2.0f,-1)`
- e2 · `TreeScreenTests.RankedLandscape_PackleaderComparisonAndPurchaseThroughPause("English",0,True)`
- e2 · `TreeScreenTests.RankedLandscape_PackleaderComparisonAndPurchaseThroughPause("Pseudo",0,False)`
- e2 · `TreeViewPresenterTests.Choose_SendsChoosePath`
- e2 · `TreeViewPresenterTests.Tree_BuildsOnceOnOpen`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(640,320,8,36,0.75f)`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(640,320,36,8,2.0f)`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(568,280,0,40,1.25f)`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(520,260,40,0,1.5f)`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(480,252,6,18,1.0f)`
- e3 · `HudLayoutTests.FullArc_SafeInBothHandsAfterCutoutsAndCanvasScaling(480,240,32,16,1.5f)`
- e3 · `SkillsPresenterTests.AxeMaster_FullBuildScrollsWithIndependentModes("English",-1)`
- e3 · `SkillsPresenterTests.AxeMaster_FullBuildScrollsWithIndependentModes("English",1)`
- e3 · `SkillsPresenterTests.AxeMaster_FullBuildScrollsWithIndependentModes("Pseudo",-1)`
- e3 · `SkillsPresenterTests.AxeMaster_FullBuildScrollsWithIndependentModes("Pseudo",1)`
- e3 · `SkillsPresenterTests.Screen_ScrollsPastFive`
- e3 · `TreeScreenTests.Card_FitsPortrait`
- e3 · `TreeScreenTests.Frame_FillsSafeAreaLessMargin`
- e3 · `TreeScreenTests.Frame_FitsBothAspects`
- e4 · `HeroesTabTests.Dervish_InspectAllRanksWithoutChangingSelection("",True)`
- e4 · `HeroesTabTests.Dervish_InspectAllRanksWithoutChangingSelection("",False)`
- e4 · `SkillsPresenterTests.Screen_ScrollsPastFive`
- p1 · `DervishCampaignTests.BladedancerChoiceAndEquipment(25)`

</details>

The final MP4 decoded without errors. Formatting and whitespace checks passed. Save restoration, comprehensive campaign regression, device performance and final balance remain assigned to B06c and B07. Stop for owner approval.
