# B02 · Bladedancer appearance verification

## Scope and input

The owner separately authorized B02 after accepting DA10. The starting revision is main `d58be80ad35014c1d58ef9b47055766bc5e5d604`, with three uncommitted acceptance records in Characters, the implementation ledger and the Dervish concept reference. The [DA09 report](Dervish-DA09-Verification.md) supplies the technical control. The original DA09 captures are the accepted DA10 runtime. The [eight DA02 sheets](../../art/Dervish/Concept/Reference.md#da02-bladedancer-review) define placement on this body. B01 defines the costume and both faces of the fan. Compare the [paired Unity render](../../art/Dervish/Review/B02-Pair.png) with the [approved drawing](../../art/Dervish/Concept/DA02-Bladedancer-Armed.png).

This is a reversible appearance on the original character. Dervish still has three empty path slots and gate zero. No choice, skills, modifiers, portrait, permanent skin, roster, save, package, scene, control or camera change. No device claim. B07b owns device performance. B03 has not started. The owner approved the appearance on 2026-12-23.

**Owner decision · 2026-12-23.** The owner explicitly approved the actual Bladedancer Unity appearance presented for review. The [original review package](../../Builds/B02-Submitted/B02-Review.zip) has SHA-256 `dbea88c41834aea8e255dbc3d84162521ade94749a060dedffab506b7cc00d13`. The assets and captures in the approved package are unchanged. This decision closes [B02](Dervish-Implementation.md#b02) and leaves the measured limitations on record. B03 and gameplay work remain outside this approval.

## Implementation

[Blender source](../../Tools/Blender/bladedancer.py) rebuilds the DA10 rest study through dervish_review, dervish_bind, dervish and enemy_atlas. It preserves the face, brown eyes, veil geometry, fingers, ribbon and sash chains, leg and boot surfaces, joins and socket pivots. New fittings follow the existing bones. The low two-layer left cap and right band ride their respective upper arms. The shared point-filtered opaque palette uses the original skin and hair cells with B01 wine, ivory, charcoal, silver and polish for the look. No separate costume draw or emission. The initial studio pass showed weak chevrons. The revised pass shifts the metal rings along the limbs and broadens the blade highlights.

One rigid mesh contains seven closed blades. Three mirrored graphite pairs surround the split-colour silver blade. The slit and curved cutting accents are integrated face colours. Curves stay inside the straight DA10 bevels. Each root remains at 0.73R ± 0.13R laterally and each physical tip at 0.5375 − 0.005|i| rig units on the original angular interval. The pivot, pin, relieved pleat wall and cap remain the DA04 geometry. This preserves the open spacing even where the illustration draws continuous scallops. The silver reads cooler under the stage backlight.

The independent `blades.py` audit welds coincident imported positions and checks two incident triangles on every edge. Seven connected blade shells, exactly mirrored pairs, all seven tips bit-identical, 14 bevel routes checked at both ends and both new stations. The greatest width, depth or length deviation outside the envelope was 2.85 × 10⁻⁸ rig units or less from float rounding. All 424 remaining positions match. Full extents are unchanged, including ±0.04 thickness and the 0.5375 radius used by FanWind. `BladedancerLookTests` checks both installed filters individually.

[BladedancerLook](../../Assets/_Project/Data/Paths/BladedancerLook.asset) targets slot zero of Dervish_Body and the two WarFan renderers. RunScope supplies the existing effects instance to the single PathLookView after constructing wind. The look view records the shared mesh, materials, bounds and property blocks. The two rigid filters keep their sockets. A real prop mesh change rechecks the cached radius and resets the corresponding history. The Pearl retains its own material, is skipped by costume and shimmer, and synchronizes its mesh, bones, root and bounds immediately. No per-frame search. The resume test borrows a cloned existing path ID in memory to drive the real RunStarted subscription. Actual path choice and campaign Continue with a published path remain B06 work.

## Work log

The Editor was closed. Unity 6000.3.23f1 runs with graphics in a separate project under ignored `Builds/B02/Project`. Save hashes bracket each batch. NTFS caller availability and reservation counters are in `space.csv`. The initial volume had about 1.31 GiB available. Byte-checked NTFS compression was used on unshared generated Unity cache files. The temporary change to the original Library was reversed with SHA-256 verification on all 3,798 files. Private copies may remain compressed. The private lane uses copies of project inputs and hard links for immutable source GLBs and large package payloads. Earlier verification projects and evidence were retained. No APK, device, emulator or extended profiling work.

Two Blender 4.1 factory builds with PYTHONHASHSEED=0 reproduced all five outputs for each iteration. RigA and RigB were the first pass. RigC and RigD made the revised model. RigE and RigF tuck both pairs of temple vanes inside the ear contact plane. The final body and fan FBX digests are `420f377d9559d4fd269d39631e385d59b6c2af7e4b6195e28fc06ad8e5862d1d` and `42a5cfd9405bff5ea2c9628be15b09913ab4d4946377ea8ed33ee049acb8e6fa`. The swatches hash to `62353fea56dea7fb7d853aa979ac12791a54fd0001532cd7868e2adeaafbfe2f`. The final studio pass measured 2.02233887 m standing at Run scale 0.87. The 40-entry bind dump matches DA10. The original 30 clips, seven layers and three masks remain in use. The six inherited masked unit-scale Flinch bindings remain unchanged.

| Imported surface | DA10 triangles | B02 triangles | DA10 split vertices | B02 split vertices |
|---|---:|---:|---:|---:|
| Body | 8,956 | 9,512 | 9,786 | 10,606 |
| One fan | 1,006 | 1,246 | 1,644 | 1,892 |
| Armed | 10,968 | 12,004 | 13,074 | 14,390 |

One skin, two rigid renderers, one shared material, one slot each. At most two normalized influences. The imported body has 4,894 distinct positions and the fan has 663. No zero-area triangles. Largest normal length error 1.20 × 10⁻⁷ or less.

## Matched studio, controls and preview

**V1 and V2.** [Five controls](../../art/Dervish/Review/B02-Lineup.png), [armed](../../art/Dervish/Review/B02-armed.png), [unarmed](../../art/Dervish/Review/B02-bare.png), [costume](../../art/Dervish/Review/B02-Costume.png), [fans](../../art/Dervish/Review/B02-Fans.png) and both black silhouette sheets in the local Review directory use orthographic Unity captures. The DA09 camera and light rig sample a frozen idle at the original scale for each class. The private studio now also hides the frozen copy of the Ranger bow for the unarmed row. All ten armed Ranger and Beastmaster control PNGs match their archived bytes. Front, 40 degrees, both sides and rear have clear alpha borders. The fan close-up turns the isolated shared mesh over under the key light. Grip close-ups retain the in-hand orientation and cool backlight.

The [Run comparison](../../art/Dervish/Review/B02-Run.png) uses the real 57 degree, 16 m, 60 degree short-axis camera and a frog 3.2 m ahead. The six PlayMode lineup cases cover both places and three roster characters. The staged Dervish wears the look. Historical D13 and the DA10 control use the corresponding archived captures. Body-only projections from the studio vertices at that lens are 63.50 by 75.35 pixels at 720p and 95.24 by 113.03 at 1080p. Cheeks span 25.91 and 38.87 pixels. The two boots span 19.35 and 29.02 pixels. See `Results/scale.csv` for all three builds and the complementary actual raster samples in `EffectsLineB02`. The shoulder and wrist details read best in Heroes. The cuff and graphite fans carry the distinction from behind. The edge-on fan is narrow by design.

**V3.** Two fresh Unity processes forced reimports. `First` and `Second` body, prop, bind, identity and audit dumps match byte for byte. `Results/ids.csv` records 274 common identities including every old prefab and animation record. The selected asset list substitutes 98 records for the new model, fan, material and atlas and gains one prefab component. All 90 body and five prop local IDs carry over on their own new GUIDs. The imported avatar takes the new file name. The running animator retains its original avatar. The D04 to D13 identity audit remains in DA09. No historical asset was replaced.

**V7.** All 12 menu tests passed with 48 captures of locked and owned English and Pseudo layouts. [Quarter turns](../../art/Dervish/Review/B02-Heroes.png) show the appearance applied directly to the disabled preview clone. The preview stays at 0.66 and framing B. For 193 idle samples, 72 angles and three renderers the minimum of 41,688 rectangles is 21.505 px, the right edge of WarFan.l at frame 48 and yaw 5 degrees. No new edge contact. The production card and roster retain the original Dervish portrait.

## Baked clearance, locomotion and timing

**V4 and V5.** The private replay drives AlwaysAnimate and samples the actual skin with BakeMesh. Both rigid vertex sets are transformed individually from their original sockets. Convert from the local rig to millimetres with a single factor of 870. The DA07 solver tests triangle edges and faces after hierarchy pruning, including web and blade versus hand, guard, bracers, wrists, veil, hair and ribbons, diadem vanes, wraps and opposing leg and boot groups. The final implementation retains a per-worker tree partition and refits the vertices and bounds every pose. The following 22,663 samples each carry 212 tested pairs and separate ground minima. Each stream's sample metadata matches DA09 byte for byte. `Geometry` holds the actual solver, per-frame measurements, surfaces, imported meshes and 11 selected unrounded samples. The remaining bulk vertex streams were hashed during analysis. `Results/minima.csv` records study, frame and timestamp. The 11 selected samples are also shown from the front and sides with a 57 degree perspective check in `Review/Contact1.png` and `Contact2.png`. Those diagnostic views recalculate normals on frozen positions. Use the actual Run captures for shading and effects.

| Stream | Frames | Lowest sole mm | Closest boots mm | Below floor |
|---|---:|---:|---:|---:|
| Locomotion | 7,563 | 0.852 | 8.055 | 0 |
| Masked actions | 4,645 | −1.608 | 8.498 | 5 |
| Stops | 1,952 | −2.059 | 14.148 | 54 |
| Fine transitions | 1,463 | 1.036 | 11.023 | 0 |
| Whole clips | 6,060 | 1.036 | 11.553 | 0 |
| Live combo | 980 | −0.848 | 9.989 | 10 |

The original 16 nodes, midpoint checks, 72 intervals per loop, 128 support headings at 3.1 and 3.41 m/s, both feet, turns, idle transitions, retreat, strafes and reversals remain in the replay. The 512 support windows match DA09 including the worst drift of 2.817631 mm, below 6 mm. Track width remains 0.16632 m and cycle travel 1.71072 m. Both idles, both single slashes, Twin A/B, Trance opening, Crosswind, Flinch, Grand Finale, turning Glide, landing and the defeat sequence use the inherited time grid, including fast gestures at 120 Hz. The exact zero floor criterion still fails. All 69 negative samples agree by stream, study, frame, time and float depth with the archived exceptions. No new exception or out-of-bounds sample.

| Surface gap, mm | Left fan | Right fan |
|---|---:|---:|
| Head including diadem | 128.737 | 101.226 |
| Hair including knot and ribbons | 426.710 | 17.624 |
| Closest layer of left guard | 357.560 | 218.828 |
| Same arm | 69.686 | 71.382 |
| Wrap | 97.800 | 17.471 |
| Web and blade to gripping hand | 1.904 | 1.904 |
| Cap to hand | 0.958 | 0.958 |
| Floor | 2.038 | 1.504 |

The two fans clear each other by at least 133.886 mm. The left guard clears the head by 14.774 mm in live Crosswind. The right hair minimum occurs in Twin A, the right wrap minimum in Crosswind. Zero distances are confined to intended finger curls on handles and the connected glove, arm, torso, trouser, cuff and boot joins. No new separate-surface intersection was found at the measured samples. Sampling cannot certify every continuous intermediate pose.

**Correction during production.** RigC had a genuine new problem in the left-side death hold. One temple vane reached −9.299 mm in MotionBake frame 255 and −9.321 mm in the finer frame 388. Both paired vanes now sit closer to the temples. The final vane minimum is +8.131 mm. The head minimum is +0.798 mm. MotionBake frame 255 returns to +0.822 mm. No change to motion, sockets or floor tolerance. The pilot solver built new trees every pose and exceeded three 180 s runner timeouts. Its private XML and data remain under `TemplePilot`. The final solver allows 1,200 s wall time per instrumented test. It reproduces all 212 pair contact masks and both soles from the pilot. The largest numerical difference over the 199 unchanged columns is 0.000261 mm. The only remaining replay failure is the inherited diagonal stop.

**V6.** The nine base skill ranks and their combinations use the staged DA08 driver. The 384 combinations cross the four branch groups and three tiers with manual or auto, 1.4, 1.6, 2 and 20 attacks per second, and 5, 10, 25 and 50 ms simulation steps. The entire 342,448-row trace is byte-identical to DA09. It covers deadlines, release IDs, direction, damage, half-width, hit limits, range, speed, origin, Flow, charges, effects, protection and animation. Base rate stays 1.4/s. Waves still cover 12 m at 12 m/s. The ten-second live sweep, motion fixtures and lifecycle checks complement that table. There is no Bladedancer rank logic. No new wave, orbit or summoned weapon was introduced.

## Gameplay visibility

The private fixture applies the look after boot or directly to the preview. The [boss samples](../../art/Dervish/Review/B02-Bosses.png) and [18, 28 and 40-enemy review](../../art/Dervish/Review/B02-Crowd.png) compare equivalent events. Particle clocks and enemy census vary in live scenes. Only the controlled four-pass sequence measures differences in coverage. See the 140 event and 224 rank and boss frames plus the two native event sheets. Both maps have 720p, 1080p and selected 2340 × 1080 full captures. The 216 lineup records have identical measured camera and pose fields. Across 2,088 controlled captures, the largest clock difference is 0.0000007 seconds. All recorded layer, protection, outline, death, yaw, barrier, wind batch vertex and grounded shadow fields agree. An outline is present only during protected Glide. For 292 Barrier samples the minimum inward radial gaps to the 1.49 m sphere are 298.04 mm for the baked skin, 253.94 mm for the left fan and 249.67 mm for the right. The slash, Twin and Trance glints meet the corresponding blades. Both traces follow through Glide, the turn, Finale and landing. The pre-existing white impact cluster can cover multiple enemies at once.

### Warning occlusion

The [overlap sheet](../../art/Dervish/Review/B02-Warning.png) and local `Review/WarningDelta.png` use the DA09 ground, danger, model and complete captures. At 1080p, crop x 196–403, y 184–375. A change exceeds 12 in at least one channel. The rim is the warning mask where red minus green exceeds 125. Larger percentages mean greater **occlusion**. The archived mask code independently rechecked all 16 retained four-pass controls against the live counters. Each map contributes 653 moving samples with a visible warning plus six held actions at 24 headings. No threshold adjustment.

| Ground and protocol | Peak area DA10 → B02 | Peak rim DA10 → B02 | Mean area DA10 → B02 |
|---|---:|---:|---:|
| Jungle moving | 71.79 → 71.72% | 65.60 → 65.93% | 39.23 → 39.29% |
| Sunscar moving | 73.87 → 73.90% | 65.78 → 66.11% | 40.16 → 40.23% |
| Jungle held | 54.04 → 54.03% | 44.81 → 44.70% | 37.17 → 37.21% |
| Sunscar held | 54.50 → 54.48% | 44.81 → 44.70% | 37.35 → 37.39% |

**New small visibility loss.** At the Sunscar moving area peak, run16 changes from 4,583 to 4,585 covered pixels out of 6,204. Five pixels are lost and three regained. The model contributes seven more and the incremental effects five fewer. At the t500 rim peak, 596 becomes 599 of 906. Four are lost and one regained along the silhouettes at the forearms and shoulder. The model-only count rises from 280 to 283. The additional effect coverage stays at 316. The warning-only and floor passes are byte-identical in the measurement window. See `Results/peakPixels.csv` and `Review/PeakPixels.png`.

Across corresponding frames the largest Sunscar increases are 0.242 percentage points of area at run172 and 0.883 points of rim at run48, which differ from the peak frames. The model accounts for the increase at both samples. No release disappears in these comparisons. This is a measurable costume cost on top of substantial inherited warning overlap. No change was made to camera, warning geometry, effects, exposure threshold or the approved scale to improve the score. Existing scene occlusion by rocks is separate from the isolated comparison. No device performance inference is possible from the Editor.

## Rendering cost

The first counter job started at 23:22:55 UTC on 22 December 2026. Direct3D 12 stopped in the private DenseDA09 camera with device error 8007000e. That attempt has a log and no test XML, so it supplies no passing result. With the batch process closed both originals were verified in PlayModeShelter against the pre-run hashes. The temporary test saves were moved aside and the originals returned and verified. All later batches use the same save guard. Camera captures, replay and regression tests retained the project backend. The two short counter jobs alone used the per-process `-force-d3d11` flag. `Control11` runs the archived probe with the standard Dervish on the updated prefab and `Draws11` opts into the look. These matched probes and the historical DA09 D3D12 values are in `Results/draws.csv`.

| Scene | Renderers / materials, both | Median / p95 draws, both | Median Editor triangles DA10 → B02 |
|---|---:|---:|---:|
| Body | 18 / 6 | 22 / 22 | 21,774 → 22,886 |
| Armed | 20 / 6 | 24 / 24 | 25,798 → 27,870 |
| Glide | 22 / 8 | 27 / 27 | 35,614 → 38,242 |
| Overlap 18 | 48 / 8 | 79 / 79 | 119,248 → 121,320 |
| Overlap 28 | 55 / 8 | 98 / 98 | 163,202 → 165,274 |
| Overlap 40 | 67 / 8 | 122 / 122 | 218,906 → 220,978 |
| Active 18 | 52 / 8 | 104 / 105 | 122,490 → 124,562 |
| Active 28 | 55 / 8 | 130 / 131 | 162,030 → 164,102 |
| Active 40 | 67 / 8 | 172 / 173 | 217,606 → 219,678 |

These are whole-scene Editor counters with 180 recorded frames per condition. The armed model adds 1,036 triangles and 1,316 imported vertices per character. The historical D3D12 body, armed and Glide medians were also 22, 24 and 27. Dense historical scenes had different visible populations. The paired D3D11 comparison holds those counts constant. The D3D12 crash cause remains undiagnosed. These counters do not establish frame time, thermal behaviour or mobile cost.

## Unity verification

All times below are UTC from the XML root. These are overlapping runs, so they must not be added together. [Case ledger](../../Builds/B02/Results/Tests.md) and [nonpassing cases](../../Builds/B02/Results/nonpass.csv) retain the full names, skip labels, messages and affected runs. The production regression runs used the private copy after parking the diagnostic scripts and restoring HeroesTabTests.

| Suite | Start | End | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| Base | 2026-12-22 22:49:08Z | 2026-12-22 22:49:09Z | 20 | 20 | 0 | 0 | 0 |
| Look | 2026-12-22 22:50:12Z | 2026-12-22 22:50:14Z | 32 | 32 | 0 | 0 | 0 |
| Edit | 2026-12-22 22:53:07Z | 2026-12-22 22:54:21Z | 8833 | 8713 | 28 | 1 | 91 |
| TemplePilot/ReplayIntegrated | 2026-12-22 22:54:49Z | 2026-12-22 23:17:12Z | 6 | 2 | 4 | 0 | 0 |
| TemplePilot/LiveIntegrated | 2026-12-22 23:17:52Z | 2026-12-22 23:19:31Z | 2 | 2 | 0 | 0 | 0 |
| MenuLook | 2026-12-22 23:21:18Z | 2026-12-22 23:21:27Z | 12 | 12 | 0 | 0 | 0 |
| EffectsLineB02 | 2026-12-22 23:21:46Z | 2026-12-22 23:22:51Z | 6 | 6 | 0 | 0 | 0 |
| Draws11 | 2026-12-22 23:26:45Z | 2026-12-22 23:28:19Z | 3 | 3 | 0 | 0 | 0 |
| Crowd | 2026-12-22 23:28:38Z | 2026-12-22 23:29:00Z | 3 | 3 | 0 | 0 | 0 |
| EffectsRanksB02 | 2026-12-22 23:29:28Z | 2026-12-22 23:30:47Z | 6 | 6 | 0 | 0 | 0 |
| EffectsCleanB02 | 2026-12-22 23:31:06Z | 2026-12-22 23:36:21Z | 12 | 12 | 0 | 0 | 0 |
| ReplayIntegrated | 2026-12-22 23:43:52Z | 2026-12-22 23:54:08Z | 6 | 5 | 1 | 0 | 0 |
| LiveIntegrated | 2026-12-22 23:54:29Z | 2026-12-22 23:56:02Z | 2 | 2 | 0 | 0 | 0 |
| Control11 | 2026-12-22 23:56:48Z | 2026-12-22 23:58:24Z | 3 | 3 | 0 | 0 | 0 |
| FinalEdit | 2026-12-22 23:59:37Z | 2026-12-23 00:01:19Z | 8834 | 8724 | 18 | 1 | 91 |
| Focus | 2026-12-23 00:02:56Z | 2026-12-23 00:03:03Z | 468 | 467 | 1 | 0 | 0 |
| Play | 2026-12-23 00:03:46Z | 2026-12-23 00:18:47Z | 115 | 109 | 6 | 0 | 0 |
| ProfileIO | 2026-12-23 00:25:39Z | 2026-12-23 00:25:39Z | 2 | 2 | 0 | 0 | 0 |
| FocusAgain | 2026-12-23 00:26:34Z | 2026-12-23 00:26:41Z | 468 | 468 | 0 | 0 | 0 |

**Final EditMode.** All six new BladedancerLookTests passed. The 18 failures have identical names and messages to DA09. They comprise 12 HeroGrid cases, two Palette cases, two EnemyHealthBar cases, LowerControlsArt and LocalisationSweep. The player-cyan assertion is unchanged and the new opaque atlas passes its pixel test. The same PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock remains inconclusive and the same 91 are skipped. DA09's AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock passed here. The earlier pilot Edit run lacked the generator inputs for ten enemy hash tests. Copying the pinned sources into the private lane resolved those failures. No production change was made to those systems.

**Focused EditMode.** The first focus run newly failed DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(False). ProfileStore reported that it could not remove the file to be replaced. The test creates a unique temporary profile and exercises the save adapters without spawning a Dervish or applying a path look. Both cases passed in FinalEdit, the isolated ProfileIO repeat and the 468-case FocusAgain rerun with unchanged code. This is a new occurrence of a file replacement error in a different case from the DA09 attempts. Its cause is unresolved. The original XML is retained.

**Selected PlayMode.** All 98 Dervish and Wind Glide motion, visual and campaign cases passed. The 115 selected results match DA09 by case and outcome. AxeMasterPoolStressTests.MaximumRankAxeMaster and PackleaderBaseline timed out finding BootScope during AxeMasterPause teardown. BeastmasterEntryTests.LockedHeroAndPlace_DoNotChangeTheCampaignPicks timed out on the Boot to Menu transition. The three RunBody failures concern the direct first body, Gravecaller and Ranger. These six cases also failed in DA09's 239-case run. The new PlayMode submission covered ten relevant classes, leaving 124 unrelated cases outside this rerun. No blanket suite pass is claimed.

**Assessment.** The original face, expression, proportions, ribbons and gait remain recognizable. The upper-arm asymmetry, silver head fittings, bracers, framed hip ornament and dark fans make the specialization distinct in Heroes. At Run scale the head and fan contrast carry more of that distinction than the small shin accents. The sharp individual blade spacing is the most visible simplification against DA02. Retaining the established tip positions and two open bevels per blade takes precedence over joining the illustrated scallops. The measured warning loss and inherited strict floor findings remain visible in the evidence.

## Reproduction

Use a fresh Windows checkout at the stated revision with the B02 changes and the accepted DA10 records overlaid, hydrated Git LFS and the original Unity version. Preserve all prior evidence and use an empty B02 output directory. Required local inputs include the DA07 sample tables and triangle kernel, the DA08 integrated harness and complete archive, and the DA09 staging inputs, tests, frames and analysis results. Use the same prior Builds directories in the fresh workspace. Python 3.13 with Pillow and NumPy, .NET 10, Blender 4.1 and the Windows Segoe UI fonts were available here. Close Unity before starting. Check volume space and the NTFS reservation information before each group. The driver logs both. Each Unity submission has its exact argument vector and UTC submit time in the matching JSON. The CLI flags belong to Unity.exe batch mode.

```powershell
python -B Tools/B02/lane.py init
python -B Tools/B02/integrity.py inputs
python -B Tools/B02/build.py RigE RigF --install
python -B Tools/B02/lane.py sync
python -B Tools/B02/studio.py First Second StudioFinal
python -B Tools/B02/analyze.py imported
python -B Tools/B02/blades.py
python -B Tools/B02/capture.py on margin menu line profile crowd ranks clean
python -B Tools/B02/geometry.py First RigE build install replay live
python -B Tools/B02/poses.py
python -B Tools/B02/capture.py control off edit focus play
python -B Tools/B02/capture.py profileIO again
python -B Tools/B02/analyze.py geometry views
python -B Tools/B02/decode.py all
python -B Tools/B02/compare.py
python -B Tools/B02/peaks.py
python -B Tools/B02/warning_delta.py
python -B Tools/B02/review.py studios menu lineup warning scenes movies poses
python -B Tools/B02/report.py
python -B Tools/B02/integrity.py verify
python -B Tools/B02/package.py pack
python -B Tools/B02/package.py
```

This procedure reproduces the final candidate. Earlier development attempts remain separately recorded. `off` parks private fixture sources and restores the ordinary test inputs before the regression runs. No diagnostic component, test hook or alternate selection screen belongs in the production project. The tool does not overwrite prior Unity job labels. To repeat the run use another fresh workspace.

## Source and archive checks

All 21 existing LFS inputs resolved to the pinned HEAD object, working-file digest and local LFS payload. The three new generated binaries use the existing LFS attributes and remained unstaged. The DA08 complete archive and both DA09 archives passed their recorded SHA-256 checks. All 18 new or changed files under Assets match the tested copy. The private project contained no extra C# verification scripts after parking. The six changed or new C# files passed the repository whitespace gate. Git diff checks passed with the index empty. Packages and ProjectSettings had no changes. The two save hashes matched at handoff. The end-of-job disk entry for Play was taken after reconnecting to the session. The times in the table are from Unity itself. No commit or push was made.

The first side-view study cropped the fallen head in its frontal column. The final sheets use the wider diagnostic camera in `StudioWider`. Its script is parked with the other private sources. The reproduction above uses this updated camera on the first pass. The original framing is retained as pilot evidence.

## Evidence and playback

The local `Builds/B02/Review` directory holds paired WebPs with DA10 on the left, B02 on the right, Jungle above and Sunscar below. Combat spans 210 frames of moving attacks, Dance spans 161 frames including the turning Glide, cast, Barrier and recovery, Warnings covers 32 frames around the crescent overlap and Defeat has 55 frames through results. Each has a 40 ms frame duration and a `-quarter` version at 160 ms. All eight streams were decoded and timing checked. Use the lossless captures for measurement.

The complete 48 Heroes, 216 lineup and 2,472 clocked and auxiliary image deltas were decoded from the retained DA08 archive and verified against original RGB SHA-256 values. Another 18 captures are standalone PNGs. The frame index includes the original Unity encoding digest. The decoder recovers identical RGB values and can use a different PNG encoding. For example, from the repository root run

```powershell
python -B Tools/B02/decode.py EffectsCleanB02 mode.sunscar-1920-full496.png
python -B Tools/B02/decode.py EffectsLineB02 mode.jungle-dervish-1920-full12.png
python -B Tools/B02/decode.py MenuLook 1280-owned-en-90.png
```

The review ZIP includes the scripts, runtime asset and test sources, English records, measured tables, XML, logs, pilot evidence, studio views, matched sheets, RGB deltas and movies. The machine-local project, binaries built from the included solver, scratch storage and user save contents are excluded. The immutable DA08 delta reference remains external at `Builds/DA08/DA08-Complete.zip`, SHA-256 `63a63cff83573b38f852241729e21c20960eb74ed9fc7e6af46d1ab5315b6968`. `inputs.json` pins the other inputs. `runtime.json` identifies the changed assets. `SHA256SUMS.txt` inventories the evidence by repository-relative path. `B02-Review.sha256` authenticates the ZIP against its recorded digest and `readback.json` records per-member verification. Earlier DA archives remain in their original locations. These are local files only.

## Rollback

With Unity closed, reverse only the B02 changes to the five runtime C# files and the added component on the existing Dervish prefab. Remove only the new BladedancerLook, body, fan, atlas, material and BladedancerLookTests files with their own metadata. The asset manifest lists these paths. No save rollback or content migration is needed. Leave DA10 owner decisions and all earlier evidence intact. Reimport and repeat the Dervish and path look controls.
