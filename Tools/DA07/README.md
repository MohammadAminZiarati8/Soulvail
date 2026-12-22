# DA07 · Glide, Finale, hit and death

**Motion review pending, 22 December 2026.** Work stayed on main at 3cb8f749. D13 remains the playable project. Only the disposable project under Builds/DA07/Lane has the staged assets. There was no gameplay, presentation, camera, scale, save-format or production fixture change. The two DA06 findings remain open. The owner's provisional acceptance of the earlier motions still applies.

Open **Review.html** in Builds/DA07 or extract the entire DA07-Review.zip and open the copy next to this report. Use the real-time films first, then the quarter-speed links. The individual WebP files also play in a browser. Terms such as f15 refer to a zero-based 60 Hz authoring clock. Blender sheets show isolated actions. The geometry views render Unity vertices offline. Only the PlayMode captures show actual effects, camera and HUD.

## What to judge

* In Air, watch the asymmetric tuck through the turn and the forward fan cut before the recovery spin. In Diagonals and Cuts, compare four blended headings and early, middle and late cuts. Those local-space projections omit the view turn. In the native paired footage, air has Finale enabled and ground disables it.
* In Damage, compare absorption with overflow and a periodic pulse. In End, check whether the ear-supported silhouette reads as a left fall after the open-fan bow. The dust is subtle in this view. Exact0, Exact1, Effects and Grips give separate timing and hand detail. Each map has independent 1280, 1920 and 2340 frame indices. Visual includes cover, shield, cracks, impacts, Flow, Trance and each Crosswind rank.
* The contact margin is small during the fall. The tips are within a few millimetres of the plane rather than mathematically coincident. The warning can still lose over half its area. Review the silhouette with those facts visible. Keep the approved body, framing and effects fixed at this gate.

## Assets and V3

The seven pinned hashes in Inputs/DA06/DA07-Prompt.txt and all members in the three full input reviews were checked, including members only present inside the ZIPs. The counts excluding the manifests were 738, 1,266 and 4,051. See prepare2.txt. Earlier review archives remain external inputs. The kit includes their exact three staging ZIPs and the DA06 source blend. Keep the original paths in the disposable copy and apply DA04, DA05 Sixteen, DA06 and DA07 in that order. Do not copy the candidate over the playable project.

The D13 audit used its own body, action source and controller. The intermediate import with 23 takes matched DA06 B byte for byte in the audit, identity, bone, body and fan files. The generator opens the verified DA06 motion scene, adds seven actions and exports a single armature. It never uses the old long-leg keys as a pose on the staged rig. The 40-transform Generic hierarchy, one skin, bind and bone order, helper and slot rest transforms, mirrored rigid mounts, positive unit scale, material and geometry digests remain fixed. Run uses 0.87 and Heroes stays at 0.66. The mask and layer listings match both controls. The original controller plus 64 lines for the eight DA05 bearings restores all seven layers, all three masks, the free sash, additive Flinch, Glide tree, strike and cast parameters, interruption order and full-body Death. No events, root motion, IK, new bones or cloth.

Both Blender builds reopened at 60 fps with 280 source and 409 reimported FBX channels per action. Both endpoints, key values, interpolation and binding digests agree for the prior 23 takes. The FBX files are byte-identical. Two forced asset imports gave matching Unity curve keys, tangents and 120 Hz evaluation digests, including unchanged values for all 17 loops and six DA06 actions. Source file container bytes need not match. The two candidate overlays are byte-identical and reproducible from preserved sources. B-staging.zip has SHA-256 7e318db25f4df2680e018d129a7eab7e8feff11c56cff0ccf77a80508348afd1.

D13 has 356 identity rows, DA06 has 358 and DA07 has 372. The intersections are 347 and 337 respectively. The only removals are 9 and 21 generated preview rows whose numbering follows the enlarged list. The real additions are eight bearing clips versus D13 and the seven restored actions versus DA06. See both ids.diff files. The same GUID and serialized importer records retain the original local IDs, flags and additive references.

**Binding exception.** No DA06 binding changed. No D13 binding disappeared. D13-curves.diff contains six additional unit scale bindings on Fronttab1 and Fronttab2 in Flinch, outside the active reaction mask. Unity retained them even in the discarded Sixth export with exactly unit front-panel values. The released candidate uses the stock exporter. Both final import audits check scale keys against one within 0.00001. This is a declared difference in channel inventory. Exact D13 binding equality remains unmet. No importer, masks or scales were adjusted to force it.

## Motion and timing for subsequent review

| Cue | Authoring and runtime | Observed behaviour |
|---|---|---|
| Glide | Four 30-frame takes, dip f3, crest f10–21, travel ends f30 | 6 m in 500 ms, guard only through the first 125 ms. Pelvis rise from standing is 264.48 mm. Foot clearance also includes tuck. Grounded shadow and the Pearl contour follow separate state. |
| Moving strikes | Phase 0.25, f15 at 178.571 ms for 1.4/s | Actual releases at 0.12, 0.54 and 0.96 Glide progress through both steering reversals. Basic Right, Left, Twin A, Opening and alternating Trance twins retain release IDs, timing and contact limits. |
| Crosswind | Hold 375 ms, crossing 198.75 ms at f11.66, launch f22, recover by 475 ms | Both diagonals, R2 width and damage, R3 centre, blocked side and no-target recovery remain in Core. Check the airborne crossing from the 200 ms pose. |
| Grand Finale | 60 frames, single forward Twin at f15 | Ring radius 4 m at the launch origin and 0.45 m above it. The view supplies the recovery turn. Three charges end on Twin A and four on Twin B. Their next Right is 720 ms later on the 10 ms test clock. No extra charge or second turn. |
| Flinch | 15 frames, 250 ms, scaled Hit_B over the existing mask | Direct HP loss and overflow react. Block, full absorption and periodic loss do not. In the live sweep, maximum head pivot displacement relative to DA06 was 33.815 mm. The outer head surface moved up to 238.133 mm including rotation. |
| Death | Blend f0–9, lower and kneel to f42, bow f59, fall f62–90, settle f99, hold f108 | Four ground and airborne entries reach the floor at 150 ms. Combat effects clear and payout occurs on lethal resolution. Existing wisps trigger at 340 ms, dust at 1,420 ms projected 74% toward the head. Hold begins at 1,800 ms, panel target at 2,050 ms. |

The manual 10 ms camera clock lands just below several floating-point thresholds. In the paired air run the shadow is gone at 160 ms, the first retained nonempty wisp and dust samples after the thresholds are 360 and 1,440 ms, and the result overlay is visible by 2,080 ms. The nominal thresholds are unchanged. The held vertex pose persists through 2,200 ms. Compare After/frames.csv with the visual sheets. No cue anchor or timing was moved.

## V4 and V5

The 613 Blender half-frame samples, 6,060 MotionBake samples and 7,563 Ground samples passed their independent offline checks. The production Animator used AlwaysAnimate and BakeMesh. The directed MotionBake sweep sets layer clocks and weights explicitly, including 120 Hz samples, event times and 600 Hz neighbourhoods. It is a controlled blend survey. Core and the real view drive Live and the map captures. Skin and rigid fan transforms share player-local space. The isolated fixture recentres the test origin and the PlayMode probe uses verified imported fan vertices. Multiply source metres by 870 once for Run mm. The DA04 triangle kernel checks 155 surface pairs including both webs, caps, thumbs, handles and all eight curls. The seam classification is in Tools/DA06/measurements.py. Negative controls detect coincident fans, double-applied body scale and a buried blade. The absent heel bin in a folded pose uses a sentinel in the heel partition only. Whole-skin and named floor minima always use the actual vertices.

| MotionBake measurements | Minimum in Run mm |
|---|---:|
| Fan to fan at 130 ms during Crosswind | 133.886 |
| Hands and arms at 200 ms during Crosswind | 78.259 / 75.291 |
| Left binding to torso, left bracer to head | 2.931 / 7.816 |
| Right fan to hair | 24.374 |
| Web to hand, left and right | 1.905 / 1.905 |
| Cap to hand, left and right | 0.958 / 0.958 |
| Thumb to handle, left and right | 8.680 / 8.680 |
| Boots apart | 11.553 |
| Boot soles, left and right | 1.036 / 1.036 |
| Head, veil, hair | 0.822 / 69.624 / 202.104 |
| Deltoids, left and right | 125.987 / 477.828 |
| Fan tips, left and right | 2.039 / 1.504 |
| Fan ridges, left and right | 3.253 / 34.141 |

Maximum pivot error was 0.000317 mm and grip drift 0.000566 mm. The complete surface and extrema tables retain heading, speed, stride, layers, authored frame and seconds. Blade tip groups use the seven distinct outer points. Ridge groups use the raised outer bevels. At f59 the two lowest tips are 3.47 and 3.83 mm above ground in the aerial case. During the final hold they are 3.49 and 3.48 mm. The left ear rests 2.61 mm above ground. See contacts.csv, contact-results.txt, Worst0, Worst1 and the clearance diagram. The finer sweep below further reduces the measured cuff margin. No equipment was produced.

**Local refinement.** Fine replayed 1,463 additional samples at 1 ms spacing around the measured extrema. No new bounds, grip, contact or burial failure occurred. The closest point was the ear at 1,521.667 ms and 0.798 mm. Boot separation reached 11.023 mm at 4.333 ms. The left binding came within 2.815 mm of the torso at 196 ms during Crosswind. The left tip and ridge reached 2.038 and 3.236 mm. The right tip minimum remained 1.504 mm. Use the tighter binding gap for future cuff review. Fine0 and Fine1 show refined minima. The diagram combines both sweeps.

**Corrections.** Early studies are preserved as Pass1–5. Seven found 44 below-floor and 14 out-of-bounds samples in 5,134 poses. The low point was about −3.845 mm during Twin A at 550 ms on Glide return. That preliminary kernel lost disk space. The independent whole-vertex floor scan remains. Re-solving the ankle and receiving-knee paths removed the floor errors. Refine exposed 22 bounds errors near a backward diagonal Flinch. Fourth reduced them to 20 but its live run found five right fan to lower ribbon contacts and eleven bounds failures. The adjusted Hit_B reaction and secondary lag cleared those contacts. A lower-amplitude angle trial fell below the existing chest and head requirements and was discarded. FinalBake still had six tail excursions at 253.3–261.7 ms, reaching −1.18221 against the −1.175 limit. Counterbalancing the head and first link during backward flight brought the final minimum Z to −1.14456. No bounds expansion. MotionBake is the final sweep. Prior failed samples remain in failed-poses.gz with their indices and original stream hashes. The obsolete worst.log records an early projection before the final table existed. worst-motion.log and wide.log cover the successful views.

**Gait.** The 16-direction tree, 0.16632 m tracks, 1.71072 m travel, 0.85536 m step, 0.6 s source, reversed retreat and phase continuity are unchanged. The approved grid uses 32 headings at 72 intervals, both turn signs, independent aim, start and stop, 720°/s, 3.10 and 3.41 m/s. All 512 support windows on 128 bearings matched DA06 byte for byte. Drift peaked at 2.817631 mm, sole height bottomed at 0.851714 mm and the boot gap at 8.054922 mm. Ground reproduces the Probe geometry hash. The full digest differs from Sixteen and DA06. Every boot vertex matched exactly and the largest full-stream point difference was 0.009878 mm. See regression.txt, Ground/deltas.csv and pair-results.txt.

**Inherited floor failure.** The stricter stop still fails for 9 of 32 initial phases both with and without cast. The paired traces are identical. At 463.333 ms, 3/32 gives −2.059 mm and 2/32 gives +2.732 mm. The fixed seek reaches −1.608 mm and the PlayMode low is −0.848 mm. Of 4,645 directed strike, 1,952 stop and 980 Live samples, 5, 54 and 10 failed respectively. Every affected sample and signed floor distance matches DA06. inherited.csv lists all 69. The nonzero returns in the three stream logs are intentional failures of the strict floor assertion. The PlayMode vertex stream differs during the restored additive hit. With that layer off, the maximum skin difference was under 0.002 mm. Live was recorded after the Flinch correction and before the last backward Glide change. The imported Flinch digest matches final B. The live combo has no Glide. Ground, MotionBake, the complete suite and final map runs use the final export.


## V6, cameras and tests

The production Core, animator and presentation tests exercise nine ordered ranks, manual and automatic casts, turn and rate changes, loss of a target, a late fifth hit, both sides of a pending cut, misses, one blocked side, repeated hits, pause and clear, lethal priority, payout, save retirement, disposal and restart. ReactionFilter crosses seven contexts with five damage types. ChargePairs tests both charge counts with and without Finale, including a target moved out of the launched wave. In FinalMotion-timeline.csv there are 31,712 pose observations in 72 traced cases and 267 releases with sequential IDs per case. The four-charge pair ends on release 9 and resumes Right on 10. The three-charge pair ends on 8 and resumes on 9. On the 20/s, 50 ms stress clock, ten cuts shared ticks with starts. See release.csv for the field names in trace order, traces.csv for case totals, and the XML for per-test assertions. The timeline is headerless. Peak turn approaches 360° only for the enabled charge pairs. Check layer cleanup on interruption in FinaleDuringGlide and the lethal cases. The campaign pass used both 30-stage routes with the full nine ranks by stage 24, shortened combat and real stage and save transitions.

The map fixture uses a seeded, paused Run, 10 ms Core ticks, identical target placement, per-map depth, 57° pitch, 16 m camera distance and 60° short FOV. It manually evaluates the pose, waits two render frames, switches canvases to the capture camera and restores their prior settings. The map timelines retain native 600 × 620 crops and full-resolution event images. The 25 Hz films use native pixels. Panel repeats D13 with its original assets for 64 result frames after the first capture omitted the overlay. It passed 4/4 including Home and restart. The result frames replace the corresponding images only inside the comparison films. The run and fall clips join at a cut. The airborne setup advances another 22 ticks before the lethal hit. Highlights concatenate excerpts and extend the panel and Home stills for readability. The 30 Hz studio clips sample both sources, including a 1.4× Finale and an extended hold. Exact sheets retain the 60 Hz cues and fractional frames separately. All moving sets have real-time and quarter-speed versions.

Read Before/frames.csv and After/frames.csv as file, render frame, relative simulation seconds, player X, Z, yaw, speed, normalized base time, wave and contact counts, Flow, charges, strike and cast weights and FOV. The new runs append Glide, Flinch and Death weights, protection, visible outline, DeathAge, recovery yaw, barrier, effect vertex count and shadow state. Death freezes the Core clock. Use DeathAge and the fall tick in the file name. Every sampled outline matched HasGlideProtection. Target positions, headings, speed, strike and cast weights, FOV, wave count, contacts, Flow and charges matched on all 2,070 D13/DA07 records. The largest relative-clock delta was 0.00000071 s. D13 and the staged gait differ, with a maximum normalized base-time difference of 0.059631. DA06 and DA07 shared 810 records and differed by at most 0.003445 in base time. These captures match simulation input and placement, not an artificially reset leg phase.

### Warning area and rim

The bare warning and ground use the same camera. A per-channel difference above 12 marks a changed pixel. The brighter rim has a separate mask. Each release has 24 headings, including the side and rear. The older moving reference is a different pose set. pixels.csv and warning-summary.csv keep those distinctions.

| Map | DA05 motion mean / peak | D13 release mean | DA06 release mean | DA07 release mean / peak | Rim at peak Twin A | Worst rim across all releases |
|---|---:|---:|---:|---:|---:|---:|
| Jungle | 36.07 / 43.88% | 26.31% | 37.17% | 37.17 / 54.04% | 28.15% | 44.81% |
| The Sunscar | 36.17 / 44.13% | 26.60% | 37.35% | 37.35 / 54.50% | 28.15% | 44.81% |

Both peaks occur at 180° on Twin A. On The Sunscar the DA07 Twin A area values at 0°, 90°, 180° and 270° are 33.32%, 41.17%, 54.50% and 32.67%. The maximum is identical to DA06. The mean changes by less than 0.001 percentage point. Keep the warning finding open.

### Test history

UTC submission and XML start times, all failed names and messages are in results.txt. The case CSVs compare full names, result labels and multiplicities against DA04, Sixteen and DA06. failures.csv lists all failures across the full sets and reruns.

| Run | Outcome |
|---|---|
| Before / Home | 2 of 6 passed initially. Four D13 Home captures failed when batch mode had no Game View texture. Home reran 4/4 with a temporary UI camera. |
| Motion / Recheck | 79 passed, five failed and one opt-in skipped. Recheck passed 6/6. |
| Focus / Retest | 313/313 and 321/321. |
| Probe / StopDetail | 40 total, 38 passed, one failed and one skipped. The named strict stop failed again in StopDetail. |
| Ground / MotionBake | 1/1 and 2/2. Offline geometry reported separately. |
| Final | 8,832 total, 8,717 passed, 19 failed, one inconclusive, 95 skipped. |
| FinalMotion / Live | 84 of 85 passed with one opt-in skipped. The dedicated Live run passed 2/2. |
| After / Campaign | 6/6 and 10/10. |
| Persistence | 64 of 65 passed. The file replacement error recurred. |

The initial two lethal tests caught a head pivot at 0.79178 m against a 0.791 m bow limit. Two more degrees of bow brought it to 0.784 m. The final wider head rests on its ear. The held head and two grip checks use measured pivots of 0.38347, 0.12986 and 0.29676 m within 2 mm. The independent edge and burial checks remain. MidGlideCrosswind originally checked at 250 ms, after the approved crossing. The staged test checks the crossing at 200 ms. Two MovingCast comparisons included an active additive hit. They now isolate the cast at the same clock, restore the hit and assert the combined orientation again. All original failure XML is retained. The Flight label originally skipped the opt-in geometry test. The actual exports are Seven, Refine and MotionBake.

Eighteen Final failures also failed in each earlier full set. These are one HUD count, one pseudo-localization, twelve HeroGrid, two Palette and two EnemyHealthBar cases. The additional AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock logged a stage 30 run file replacement failure. The case passed in Retest, failed on profile replacement in Persistence, then passed 1/1 in Isolated. Both logs pass through SaveWriter in a temporary-directory test. The same case failed on profile replacement in DA04 and passed in Sixteen and DA06. No evidence establishes the OS-level cause. DA06's additional BaseOnly_ContinueKeepsBaseAndReopensSelection passed in this full run. No retry erases an earlier failure. The inconclusive case was PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock. The two restored EditMode tests passed. The third additional case is the explicitly enabled bake test, skipped on the ordinary full run.


## Scope and integrity

The final comparison covered 13,054 live source, asset, prior evidence and save hashes, including profile.json and run.json. All matched. Unity rewrote TimeManager and the Ranger bounds in the disposable project. Their diffs matched DA06 and the original files were restored there only. An intermediate scope comparison raced a newline cleanup in the fixture generator. The final candidate ZIP regenerated byte for byte and the final check matched the expected 18 staged differences across 5,372 live project records. Whitespace verification covered 35 C# files, including 24 generated kernels whose tokens were checked before and after formatting. No commit, push or live promotion. The retained CSV and XML files are review evidence. The archive excludes the imported Lane cache and live save contents.

## Reproduction on a fresh isolated review

Use the repository root on main with the pinned inputs, referenced GLBs, Python 3.13, NumPy, Pillow, .NET 10, Blender 4.1 and Unity 6000.3.23f1 already installed. Leave enough space for an imported Unity copy, captures, compressed vertex streams and the archive. Watch free space during imports and writes because NTFS can reserve more than the final compressed size. The scripts intentionally refuse to reuse an existing lane or overwrite Unity logs. Reproduce in a fresh copy without a DA07 output folder. Do not remove any earlier evidence. Do not run these commands against the live Editor. Wait for each Unity process to exit and for its save shelter to close.

~~~powershell
$env:PYTHONHASHSEED='0'
$env:PYTHONUTF8='1'
function Invoke-ReviewBlender {
    param($Job)
    & 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' -b --factory-startup --python-exit-code 1 -P "Tools/DA07/$Job.py" -- @args
    if ($LASTEXITCODE) { throw $Job }
}
function Invoke-ReviewLane { python -B Tools/DA07/lane.py @args }
New-Item -ItemType Directory -Path Builds/DA07
Invoke-ReviewLane prepare
Invoke-ReviewLane install D13
Invoke-ReviewLane PlayMode Before DA07PlayTests
Invoke-ReviewLane PlayMode Home MotionReview
Invoke-ReviewLane install Control
Invoke-ReviewLane audit Control
Invoke-ReviewBlender seven A
Invoke-ReviewBlender seven B
Invoke-ReviewBlender roundtrip
Invoke-ReviewBlender seven Study
python -B Tools/DA07/geometry.py Study
python -B Tools/DA07/surfaces.py Study
python -B Tools/DA07/negative.py
Invoke-ReviewLane install A
Invoke-ReviewLane audit A
Invoke-ReviewLane install B
Invoke-ReviewLane audit B
python -B Tools/DA07/verify.py compare
Invoke-ReviewLane EditMode Focus Dervish Crescent Crosswind LocalJsonSaveStoreTests CharacterPreviewTests AxeMasterRewardTests WindBarrier WindGlide RunEndPresenterTests
Invoke-ReviewLane EditMode Probe DA06MotionTests DervishAnimatorTests DervishBodyTests
Invoke-ReviewLane EditMode StopDetail DiagonalStop_ComparePhaseAndMask
Invoke-ReviewLane PlayMode Live LiveSweep
Invoke-ReviewLane EditMode MotionBake RemainingActionsAndTransitions DirectHpLoss_RecoilsAboveTheStrideAndGivesBackEveryBone
Invoke-ReviewLane EditMode Final
Invoke-ReviewLane PlayMode After DA07PlayTests
Invoke-ReviewLane EditMode Retest Dervish Crescent Crosswind LocalJsonSaveStoreTests CharacterPreviewTests AxeMasterRewardTests WindBarrier WindGlide RunEndPresenterTests AxeMasterResumeTests
python -B Tools/DA07/ground.py run
python -B Tools/DA07/ground.py restore
python -B Tools/DA07/ground.py compare
Invoke-ReviewLane PlayMode FinalMotion DervishMotionTests DervishVisualTests WindGlideMotionTests
Invoke-ReviewLane PlayMode Campaign DervishCampaignTests
Invoke-ReviewLane EditMode Persistence LocalJsonSaveStoreTests AxeMasterResumeTests DervishResumeTests AxeMasterRewardTests
python -B Tools/DA07/panel.py
python -B Tools/DA07/fine.py
Invoke-ReviewLane EditMode Isolated QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock
foreach ($Job in 'MotionBake','Fine','Ground') {
    python -B Tools/DA07/geometry.py $Job
    python -B Tools/DA07/surfaces.py $Job
}
python -B Tools/DA07/floor.py MotionBake
foreach ($Job in 'Unity','Stops','Live') { python -B Tools/DA07/streams.py $Job }
python -B Tools/DA07/pairs.py Unity Stops Live
python -B Tools/DA07/verify.py gait
python -B Tools/DA07/verify.py tests > Builds/DA07/results.txt
python -B Tools/DA07/audit.py xml cameras ground live
foreach ($Tag in 'D13','DA07') {
    Invoke-ReviewBlender studio $Tag
    Invoke-ReviewBlender cues $Tag
}
Invoke-ReviewBlender projection
Invoke-ReviewBlender worst
python -B Tools/DA07/boards.py diagram
Invoke-ReviewBlender worst Fine
python -B Tools/DA07/media.py studio
python -B Tools/DA07/media.py cameras
python -B Tools/DA07/boards.py projection diagram warning
python -B Tools/DA07/timing.py exact trace
python -B Tools/DA07/highlights.py
Invoke-ReviewLane check
python -B Tools/DA07/format_cs.py
Copy-Item Tools/DA07/README.md Builds/DA07/README.md
python -B Tools/DA07/review.py finish validate index
python -B Tools/DA07/package.py
python -B Tools/DA07/package.py check
~~~

This sequence recreates the current evidence, without replaying discarded authoring variants or the original broken screenshot path. Trials and partial failures in the archive are historical. angles.py, history.py and trial.py are diagnostics for those runs. Labels in earlier directory names do not indicate approval. The stage harness uses the DA06 marker for compatibility. Live and the two earlier strike and stop streams intentionally return a failure for the inherited strict floor check. Inspect XML even after nonzero Unity exit codes. The packaging check reads every member and compares the embedded and external manifests. The SHA-256 file beside the ZIP covers the complete archive.
