# DA05 motion review • original eight-direction run

**Superseded for the motion decision.** The owner authorized the [sixteen-direction experiment](Sixteen.md). The new candidate passed all 512 support windows in Unity. The details below preserve the original eight-direction findings. The owner has yet to approve DA05.

**Open · 21 December 2026 · main 0f194d0a.** DA05 alone is authorized. Nine staged takes are ready for inspection. Keep D13 live. **Withhold motion approval.** All eight principal bearings pass. The eight intermediate headings slip by up to 12.372 mm in Unity. The limit is below 6 mm. Request separate permission for a 16-heading staging experiment before changing the controller or adding clips.

[First four bearings](../../art/Dervish/Review/DA05-Phase1.png) · [Other four](../../art/Dervish/Review/DA05-Phase2.png) · [Selected extrema](../../art/Dervish/Review/DA05-Extrema.png) · [Support chart](../../art/Dervish/Review/DA05-Support-traces.png)

## Authored motion

[Generator](motion.py) opens the approved rig after sampling the stock movement packs. Both Blender 4.1 builds use PYTHONHASHSEED=0. The entry point in [dervish_actions.py](../Blender/dervish_actions.py) requires an explicit DA05 label for review. Its legacy invocation without a separator still writes live assets. Do not use that invocation for DA05.

The reference is the DA04 manifest with 738 verified members, including files stored only in its review archive. The ten candidate ZIP entries match the build and original metadata. Candidate SHA-256 is `2ac4d910c2735009c773d29cde97220b3879bb5641404cf0a3c9ba505c0c8f6e`. Both DA05 FBXs hash to `440e0802e54d9cdcd3a3cbe038bd2c07738b7e50defa00dfe5315552e1f4be07`. Both reach CSVs and round-trip reports match. Saved Blender scene headers are outside the hash comparison. Both FBXs reopen in Blender with 40 bones, nine actions, 409 imported channels per action including object curves, identical path hashes, endpoints and duration. No endpoint matrix jump, offset key on a segment helper, root displacement or handslot twist was detected. The Blender hips can translate at their original rest transform. Helpers, sockets and bone lengths are unchanged.

Peaceful Idle has 192 frames and Combat Idle 144. Both share planted feet at X ±0.122, Z −0.026 rig units to keep target changes from dragging the feet. Hip shift is ±0.022. The guard compresses an additional 0.042 and redirects the right arm 12° forward from the reference. Both arms use the approved local frames with shoulder and wrist follow-through. The ponytail, two ribbons, front and rear panels and divided sash have delayed keyed motion. The short tail follows the front panel. Check the right ribbon on every subsequent return through half guard.

Seven 36-frame loops at 60 fps serve eight bearings. Running_A reverses on retreat. The forward tracks stay 0.16632 m apart at 0.87. Travel is 1.71072 m per cycle, 0.85536 m per step. The 0.6 s source plays in 0.551845 s at 3.1 m/s and 0.501677 s at 3.41 m/s. Heroes remains 0.66. The contact solve converts metres to armature units, leads with the left foot at phase zero, compresses the hips and lets the pelvis travel partway with the planted ankle. The free ankle eases into a shorter arc with damped KayKit pitch. No unreachable targets, clamps, leg translations, root lift, runtime IK, events or scale edits. Minimum reach reserve was 0.038199 rig units. Frame 36 repeats frame zero in reach.csv.

## V5 stop and matched study

[support.py](support.py) samples the actual Blender action channels. It adds horizontal capsule travel to ankle displacement over 0.95 → 0.05 left and 0.45 → 0.55 right. Each interval has 21 samples including both endpoints. The two speeds use identical phases and different elapsed times. The worst of 32 principal-bearing measurements is 0.44541 mm. All 32 equal-weight halfway measurements exceed 6 mm. Right foot, 157.5°, phase 0.55 reaches **13.01544 mm** after 55.1845 or 50.1677 ms. Samples 9–20 fail on that interval. See support-blender.csv and support-worst.csv for every side, speed, time and failure range.

Averaging the two unit travel vectors 45° apart shortens the central chord by 1 − cos(22.5°). Over 171.072 mm this predicts 13.02 mm of lost travel. Local joint blending closely follows that estimate. [The matched leg calculation](alternative.py) evaluates only the support region in memory, at 128 headings, holding the rig, tracks, scale and playback fixed. Eight nodes give a 13.014 mm maximum. **Sixteen nodes 22.5° apart give 3.403 mm** in the same model. It uses interpolated local rotations on the leg chain and linear angular weights between headings. This is a sensitivity test. It does not establish exact Unity weights, feasibility of all transitions or impossibility of every eight-way solution. No extra actions were exported and no such controller change was adopted. The Animator confirms the midpoint failure. Eight additional directional samples would change the tree and raise the subset from nine to seventeen takes. Keep the 6 mm gate.

## Offline V4 and V5 evidence

[sweep.py](sweep.py) evaluates Blender local rotations for 2,784 poses. Each of 16 headings has 72 phases with a nominal 0.552 s cycle. Idle and transition samples run at 120 Hz. The four two-second sequences exercise target acquisition, loss, rapid reacquisition, guard recovery, starts and stops, both turn signs and the two speeds. Rise and lower use 0.18 and 0.26 s. Travel uses the view's square-root mapping, 0.06 and 0.08 s ramps, and two full turns at 720°/s. The offline blend emulates weights and clocks. It does not execute PlayerView, the game motor or Unity's blend tree.

[Surface analysis](measure_motion.py) applies those bone matrices to the previously verified DA04 imported vertices and weights, with each rigid prop transformed separately. It reuses the DA04 bounding volume and triangle edge kernel with additional thumb, clothing and thigh pairs. The 121 distance columns in Blender/clearance.csv include both directions of selected pairs. minima.csv reports time, frame, contact count and extrema. floor.csv includes heel and toe split at the ankle, culling box, gap, pivot and curl drift. Distances in those files use rig units. Multiply by 870 for Run millimetres. Node indices are multiples of 22.5°. Contact between the four curls and each handle, bracer and glove, deltoid and torso, trouser and cuff, shin and boot is intentional. Surface sampling cannot certify unsampled intervals, enclosed volumes or future equipment.

| Probe | Run mm | Worst sample |
|---|---:|---|
| Left heel / toe | 0.614 / 0.611 | FastTurn 19, 158 ms |
| Right heel / toe | 1.073 / 1.067 | Acquire 165, 1.375 s |
| Actual boot gap | 8.516 | Node11 63, 483 ms |
| Projected X separation | 4.241 | Node11 61, 468 ms |
| Cuffs | 22.637 | Turn 113, 942 ms |
| Back panel / right boot | 110.569 | Node2 62, 475 ms |
| Right fan / lower ribbon | 45.298 | FastTurn 168, 1.4 s |
| Right fan / head | 350.466 | Idle1 24, 200 ms |
| Right fan / headband and high knot | 369.532 / 611.099 | Idle1 70 and Move 58 |
| Cap / palm left and right | 0.957 / 0.958 | Turn 58 and Turn 59 |
| Web and blade / palm left and right | 1.904 / 1.904 | FastTurn 186 and Idle1 37 |
| Cap / thumb left and right | 13.846 / 13.843 | Idle0 6 and Idle1 45 |

Zero vertices escaped the DA04 skin box. Both pivots stayed within 0.0016 mm of the slot, both sets of curls within 0.00034 mm of their starting grip in fan space. Four handle contacts per side held throughout. The original DA04 offset control is retained in the staged body fixture. Initial offline results in first-floor.csv and first-minima.csv demonstrate a left heel 11.12 mm below the floor at FastTurn 195 and a right fan collision with the lower ribbon at FastTurn 166. Earlier lift, hip travel, a shared idle stance and a redirected arm resolved those sampled failures. The old D13 Unity reference was 1.43 mm sole height and 118.9 mm horizontal boot gap. These offline minima cover different cases. The new small clearance margins require actual Unity validation, especially under compression and at arbitrary start phases.

## Isolated Unity review

The live project and DA02–DA04 files were retained on main. The new lane started from the current uncommitted sources. Verified duplicate art and GLBs trimmed under disk pressure were restored by hash before the final suite. [Overlay](overlay.py) keeps the original asset paths and GUIDs, seven layer identities, real base, guard, mask and original nine clip records. It disconnects 13 unfinished motion references in the disposable controller. The live controller, poses, mask, portraits, gameplay, cameras and other characters stayed intact. The D13 runs use the original body and all 22 old clips together. No old long-leg keys were played on the candidate.

### V2 • Capture and readability

[PlayMode fixture](DA05PlayTests.cs) uses real Jungle and The Sunscar runs with the existing camera at 57°, 16 m and 60° short FOV. The fixed-depth lineup places two frogs, Ranger, Dervish and Beastmaster on the same row. The game is paused with a 1 m danger ring. The sequence drives the view at 120 Hz on an isolated input object while holding the hero at fixed depth. This tests readability under motion and excludes combat effects. The angle sweep advances a full stride and raises and lowers guard across the 24 headings. It is not a full cycle per camera angle. Skin and props get at least two render frames per capture. The camera and player move together by up to 3 cm between the seeded runs. Motion inputs, phase and guard match across the two versions.

[720p](../../art/Dervish/Review/DA05-Unity-Lineup-1280.png) · [1080p](../../art/Dervish/Review/DA05-Unity-Lineup-1920.png) · [wide](../../art/Dervish/Review/DA05-Unity-Lineup-2340.png). Each version has 156 full frames including ground and danger references, plus 180 native 820 × 280 crops. Each motion loop spans 3 seconds at 30 fps. Quarter speed spans 12 seconds. The lossless original PNGs are in Before and After. Gallery animations use WebP. The wider review preserves the existing side gutters.

[Pixel estimates](grounds.py) compare the central crop against the same version's danger and ground frames using a maximum RGB difference above 12. The bright rim further requires red minus green above 125. Values count changed warning pixels, including shading. They are sensitive to background and overlap and do not measure reaction time.

| Ground and sample | D13 area mean / peak | DA05 area mean / peak | D13 rim mean / peak | DA05 rim mean / peak |
|---|---:|---:|---:|---:|
| Jungle 720, 24 headings | 27.17 / 36.38% | 34.12 / 41.47% | 15.86 / 26.75% | 25.02 / 36.75% |
| Sunscar 720, 24 headings | 27.46 / 36.76% | 34.18 / 41.59% | 15.86 / 26.75% | 25.02 / 36.75% |
| Jungle 1080 motion | 26.11 / 36.62% | 36.06 / 43.79% | 16.40 / 26.05% | 27.23 / 38.96% |
| Sunscar 1080 motion | 26.27 / 37.40% | 36.15 / 44.02% | 16.40 / 26.05% | 27.23 / 38.96% |

The increased coverage seen at DA04 persists. The worst DA05 area occurs at tick 212, 1.7667 s, during a 3.41 m/s turn. The visible rim never drops below 61% by this measure. The ponytail obscures the back of the head, especially in the rear three-quarter view. The distant fan can disappear behind the head or narrow to a sliver edge-on. The outer arc remains readable on the two captured surfaces. Keep the approved scales and flag the loss of roughly ten percentage points of visible warning area. Boss overlap, muted combat effects, sandstorm, other terrain patches and physical devices were not covered by this fixed-depth test.

### V3 • Import and references

Unity 6000.3.23f1 forced A and B through synchronous reimport, then verified B again after returning to D13. The full audit texts, ID tables, bones, skin and prop buffers match byte for byte between final imports. Bone, body and prop streams also match DA04 B. The D13 ID table equals the approved control. Of 356 D13 records, 322 remain identical in the 330-entry subset. The difference consists of 13 omitted real clips and their previews, plus eight renumbered generated previews. Every retained real clip ID survives. The valid Generic avatar, mask paths and enabled flags, dependency list, layers, slot and prop frames, loops, frame rates, lengths and 401 Unity curve paths per take match the respective contracts. The original DA04 offset control remains in the body fixture. See [comparison code](results.py) and results.txt.

### V4–V5 • Unity measurements

[EditMode fixture](DA05MotionTests.cs) sets AlwaysAnimate, evaluates the view and Animator, then bakes the skin and transforms both rigid fans separately. Every position is in root-local units in baked.bin. Each row has 9,786 skin vertices, two groups of 1,644 prop vertices plus a pivot and three axes, then 40 bone positions in B.bones order. Each vector has three little-endian floats. Multiply distances by 870 for millimetres. [Analysis](extrema.py) checks bounds, actual contacts, sole clearance, leg lengths and timing. [Extrema views](../../art/Dervish/Review/DA05-Unity-Extrema.png) are Blender projections of those Unity vertices. Tight grip views use Cycles because Workbench culled rigid props in close-up. The PlayMode frames are direct Unity images.

The 5,227 samples cover 16 bearings at each speed with 72 intervals per loop including endpoints, eight 241-frame transitions and three idle sequences totaling 963 samples. Base and Fast denote 3.1 and 3.41 m/s. Numeric suffixes index 22.5° steps. Turn changes travel with fixed aim. Aim changes facing with fixed travel. Each sign sweeps 720° in one second with 0.06/0.08 s speed ramps. Transition and idle probes use 120 Hz. Fast and Base cycles use 143.52 and 130.47 Hz respectively. Guard is acquired, lost, reacquired and released in movement and at rest. The mask isolation, phase and target-change tests pass. No backwards phase steps. Steady phase error stayed below 0.0000004 cycles. Forward ankle spacing measured 0.166320 m at phase zero and 0.166358 m at half cycle after import.

| Unity minimum | Run mm | Study, sample, time |
|---|---:|---|
| Left heel / toe | 0.885 / 0.902 | BaseAim1, 173, 1.4417 s |
| Right heel / toe | 0.852 / 0.871 | BaseTurn−1, 173, 1.4417 s |
| Boot surfaces | 7.194 | BaseAim1, 60, 0.5000 s |
| Projected boot X gap | 4.216 | Base11, 62, 0.4752 s |
| Cuffs | 21.441 | BaseAim1, 31, 0.2583 s |
| Rear panel / right boot | 110.632 | Base2, 62, 0.4752 s |
| Right fan / lower ribbon | 40.127 | FastTurn−1, 166, 1.3833 s |
| Right fan / head | 350.569 | Idle1, 20, 0.1667 s |
| Right fan / headband and high knot | 369.945 / 611.633 | Idle1, 72 and FastAim1, 93 |
| Cap / palm left and right | 0.958 / 0.958 | BaseAim−1, 60 and 107 |
| Web and blade / palm left and right | 1.904 / 1.904 | FastAim1, 116 and BaseAim−1, 38 |
| Cap / thumb left and right | 13.845 / 13.842 | Idle2, 211 and Base13, 38 |
| Web and blade / thumb left and right | 16.046 / 16.046 | Base9, 59 and FastAim1, 54 |

No vertices escaped the skin box. Four curls per side touched the handle throughout. Maximum pivot error was 0.00033 mm and maximum curl drift was 0.00080 mm. Only the intended handle contacts and garment seams registered. The narrow boot margins warrant rechecking any change. Steady cycles alone reached a 1.952 mm minimum sole. Across all cases the 0.852 mm sole and 4.216 mm projected gap are smaller than the historical 1.43 mm and 118.9 mm D13 references. The 7.194 mm surface gap measures a different quantity. No future equipment was built. The existing headband and knot are clearance references only.

In Gallery/Start.png the fastest initial knee change is 29.27° left and 29.11° right over the first 8.33 ms. The existing square-root mapping reaches 0.408 movement weight in one tick. The knee flexes progressively through 50 ms without a solver flip. The sharp onset remains a visual risk at slower frame rates. No gait timing changes were made.

The first Unity pass exposed a left guard lift 0.491 mm short of the existing assertion. Increasing the left guard arm angle by 2° resolved it. A stopping toe also crossed the floor in that pass. The free ankle now gets a phase-dependent sine-squared lift of up to 0.012 rig units. It vanishes during support. The original measuring fixture mixed scaled BakeMesh vertices with unscaled fans and allowed an empty-scene controller to fall far from the origin. Initial/ contains that rejected run for diagnosis only. The final fixture uses BakeMesh with scale compensation and recentres the input origin after Apply. This leaves relative bone heights intact. Support adds intended world travel explicitly. Replaying D13 with the corrected fixture gives a 1.529 mm principal maximum and a 13.386 mm midpoint maximum. All 17 original D13 animator tests pass.

**Motion gate fails.** On DA05, 32 of 32 principal windows pass. Worst drift is 1.65447 mm on the right at 180°, sample 8, phase 0.49, 22.074 ms at 3.1 m/s. All 32 midpoint windows fail. The left foot reaches 12.37188 mm at 67.5°, phase 1.05. The right reaches 12.37191 mm at 292.5°, phase 0.55. Both maxima occur at sample 20, after 55.1845 ms and 50.1677 ms at the two speeds. Six windows first exceed the limit at sample 9, 24 at 10 and two at 11. All end above it. Probe-support.csv gives each exact offset and time. support-unity.csv gives maxima and failure intervals by speed, foot and heading. Unity/ground.csv and Unity/minima.csv give the other extrema by study. The matched 16-heading calculation above is the recommended next experiment, subject to explicit approval. It remains untested in Unity.



### Test results and scope

Each XML start time follows its UTC submission stamp. See results.txt for timestamps, every failure by full name, labels and all changes from DA04 Final.xml. The initial incomplete staging run had seven missing GLB hash inputs. Restoring those verified sources resolved all seven. Initial/Final.xml preserves the discarded result.

| Run | Total | Passed | Failed | Inconclusive | Skipped |
|---|---:|---:|---:|---:|---:|
| DA04 full | 8819 | 8708 | 19 | 1 | 91 |
| DA05 full | 8819 | 8707 | 19 | 1 | 92 |
| DA04 focus | 62 | 62 | 0 | 0 | 0 |
| DA05 same focus | 62 | 60 | 2 | 0 | 0 |
| DA05 extended focus | 77 | 76 | 1 | 0 | 0 |
| D13 reference with added support test | 18 | 17 | 1 | 0 | 0 |
| DA05 probe | 27 | 26 | 1 | 0 | 0 |
| D13 PlayMode and DA05 PlayMode, each | 2 | 2 | 0 | 0 | 0 |

All 141 retained Dervish-named cases pass. The isolated fixture defers DirectHpLoss and Death_Both from the 143 DA04 cases until their clips exist. It checks the stock 0.13050 m ankle height, 0.62 m idle hand ceiling, all nine looping takes and existing guard/stride assertions. The two new DA05 cases restore the total count. BakeLocomotionAndTransitions is opt-in and passed under Probe. SupportAtBothSpeeds fails under both Probe and Final. The other 18 full failures match DA04 by name and label. They are the HUD count, pseudo localisation, 12 HeroGrid cases, two Palette cases and two EnemyHealthBar cases. The editor-clock case remains inconclusive. The old AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock failure passed in Final but failed in both focused runs. LocalJsonSaveStoreTests.Store_RoundTripsClaimed failed only in Focus62. Both reported an inability to remove the file being replaced. The discarded suite also logged a save error in AxeMasterResumeTests.ClearDuringLongArcAndHurl_NoLateHoverOrCatch. No save behavior was changed. No claim is made for the 13 disconnected takes, full combat PlayMode or Glide.

The final original-file snapshot matched the live assets, settings, packages, saves, previous art and earlier outputs. Only the intended Blender entry point differed in the protected set. Unity reserialized the Ranger bounds and TimeManager in the disposable lane. The two diffs were recorded and original bytes restored there after exiting. staged-diff.txt records the remaining candidate and test-only differences. Git diff whitespace, LFS pointer checks, the C# whitespace gate, archive member hashes, local links and media decode were checked. No installation, promotion, commit, push or branch change.

## Reproduction

Use a fresh output directory under Builds/DA05, keeping earlier evidence archived. Start at the project root in PowerShell with the approved DA04 files and installed Python, Pillow, NumPy, .NET 10, Blender and Unity. No package changes. Preserve first-floor.csv and first-minima.csv from this run for the negative controls. Check each exit status before continuing.

```powershell
$env:PYTHONHASHSEED='0'
$bl='C:/Program Files/Blender Foundation/Blender 4.1/blender.exe'
$scene='Builds/DA05/A/DA05-Motion.blend'
python -B Tools/DA05/stage.py prepare
foreach ($label in 'A','B') {
    & $bl -b --factory-startup --python-exit-code 1 -P Tools/Blender/dervish_actions.py -- da05 $label
}
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/roundtrip.py
foreach ($job in 'preview','support','alternative') {
    & $bl -b --factory-startup $scene --python-exit-code 1 -P "Tools/DA05/$job.py"
}
& $bl -b --factory-startup $scene --python-exit-code 1 -P Tools/DA05/sweep.py -- render
& $bl -b --factory-startup $scene --python-exit-code 1 -P Tools/DA05/sweep.py -- worst
python -B Tools/DA05/measure_motion.py Blender
foreach ($label in 'D13','DA05') {
    & $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/render.py -- $label
}
python -B Tools/DA05/boards.py
python -B Tools/DA05/stage.py install A
python -B Tools/DA05/stage.py compile
python -B Tools/DA05/stage.py check
```

Run Unity in the same disposable copy. Red tests return a nonzero process code. Inspect fresh XML before continuing. The launcher checks the lane marker and Editor lock. Use fresh labels and preserve logs on failure. The D13 restore applies to the disposable copy alone. After restore verify the control before installing either candidate.

```powershell
python -B Tools/DA05/stage.py restore
python -B Tools/DA05/stage.py audit D13
python -B Tools/DA05/stage.py PlayMode Before DA05PlayTests
python -B Tools/DA05/stage.py EditMode Reference DervishAnimatorTests DA05MotionTests.SupportAtBothSpeeds
foreach ($label in 'A','B') {
    python -B Tools/DA05/stage.py install $label
    python -B Tools/DA05/stage.py audit $label
}
python -B Tools/DA05/stage.py EditMode Probe DA05MotionTests DervishAnimatorTests DervishBodyTests
python -B Tools/DA05/measure_motion.py Unity
python -B Tools/DA05/stage.py PlayMode After DA05PlayTests
python -B Tools/DA05/stage.py EditMode Focus DervishAnimatorTests DervishBodyTests DervishAllocationTests CharacterPreviewTests LocalJsonSaveStoreTests AxeMasterRewardTests
python -B Tools/DA05/stage.py EditMode Focus62 DervishBodyTests DervishAllocationTests CharacterPreviewTests LocalJsonSaveStoreTests AxeMasterRewardTests
python -B Tools/DA05/stage.py audit Verify
python -B Tools/DA05/stage.py EditMode Final
python -B Tools/DA05/stage.py check
```

Inspect and preserve unexpected lane differences before restoring any incidental lane-only reserialization. Use the original run's archived Initial folder and first-*.csv as controls. Control.xml is the earlier D13 measurement before fixture recentring. Reference.xml supersedes it. The comparison tool can omit Control on a fresh reproduction. Record the logs named by package_review.py when reproducing the entire evidence archive. Run the following after the last import.

```powershell
python -B Tools/DA05/results.py > Builds/DA05/results.txt
python -B Tools/DA05/extrema.py > Builds/DA05/extrema.txt
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/baked_views.py
python -B Tools/DA05/panels.py
python -B Tools/DA05/start.py
python -B Tools/DA05/trace.py
python -B Tools/DA05/review.py > Builds/DA05/checks.txt
python -B Tools/DA05/grounds.py > Builds/DA05/grounds.txt
python -B Tools/DA05/media.py > Builds/DA05/media.txt
python -B Tools/DA05/package_review.py
```

**Handoff on hold.** Retain left support at phase zero, right at 0.5, neutral helpers and handslots, the current mask and the measured right ribbon clearance. Resolve the support failure under an owner-approved DA05 decision. Re-run every transition, both grips and the moving warning comparison after any revision. Do not start DA06, Glide integration or live promotion without the respective approval.
