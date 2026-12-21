# DA05 • Sixteen-direction motion review

**21 December 2026 · main 0f194d0a · awaiting owner motion approval.** The owner authorized the 16-direction experiment after the eight-way review. We recommend accepting this motion set as the staged DA05 baseline. Leave D13 live. DA06 has not started.

## What changed

Eight 36-frame, 60 fps loops fill the gaps at 22.5° + 45° × k, k = 0…7. Names encode clockwise yaw in tenths of a degree. New internal IDs are 5100500000000000000 plus the odd direction index. These are additions to the same Generic FBX in the isolated copy. The Simple Directional tree retains the idle child and original eight motion children. The eight additions use unit heading coordinates and speed 1. Running_A still reverses for retreat. The resulting 17 takes comprise two idles and fifteen runs. The 13 unfinished actions remain disconnected. Neither the live FBX nor the live controller changed.

The stock solver uses the new direction vector for lateral travel, pelvis motion and the free ankle. It selects the source pitch sample by the sign of the forward component. Support, ankle spacing, helper and slot neutrality, grips, 40 transforms, mask isolation, phase, stock leg lengths, scale, camera, capsule, velocity mapping, speed compensation, 0.06/0.08 s ramps, 720°/s turns and 0.18/0.26 s guard times are unchanged. No runtime patch, additional equipment or length scaling was used.

## V5 • Matched Unity comparison

Eight.xml uses the prior DA05 staging ZIP. Probe.xml, Final.xml and Retest.xml use the new candidate. The same test advances Unity's actual Animator, measures ankle displacement relative to the player and adds capsule travel. It samples 128 headings at 2.8125° spacing × two feet × 3.10 and 3.41 m/s. Each of the 512 windows contains 21 samples. Left runs from phase 0.95 through 1.05 and right from 0.45 through 0.55. Each result must stay below 6 mm. Each version uses 10,752 observations.

| Measurement | Eight directions | Sixteen directions |
|---|---:|---:|
| Windows below 6 mm | 160 / 512 | 512 / 512 |
| Largest displacement | 12.37191 mm | 2.81763 mm |
| Right foot at 292.5°, 3.10 m/s | 12.37191 mm | 1.29605 mm |

The 77.2% reduction in peak drift resolves the previous blocker at all sampled headings. The eight-way control replicated the earlier 64 maxima exactly. At 292.5° the right foot exceeded the limit on samples 10–20 and peaked at phase 0.55. In the new run the worst left result occurred at 258.75° and phase 1.05. The worst right result was 2.81760 mm at 101.25° and phase 0.55. Both maxima occurred at sample 20, 50.168 ms at 3.41 m/s. At 3.10 m/s both peaked at the same respective headings after 55.185 ms. The eight original nodes stayed within 1.655 mm, the added eight within 1.709 mm. The three 16-direction support CSVs match byte for byte. See comparison.csv and the raw *-support.csv files.

## V3–V4 • Identity and geometry

Blender 4.1.0 produced the same FBX twice, SHA-256 4a3da75df5dd6826502b3d66c6fd09f518653fce6950fe2af90f6be0a72884ca. Both round trips retained 409 Blender channels per action including object curves. All durations, endpoints and paths passed. Original reach rows and round-trip summaries were retained, with 0.038199 rig units of minimum reach reserve and no unreachable targets. The FBX grew from 3,415,532 to 5,851,628 bytes. Device memory and runtime cost remain unprofiled.

Two forced Unity 6000.3.23f1 imports and a third after the matched control produced identical audits, ID lists, bone, body and prop streams. The prior 330 IDs became 346 with 325 common. Only generated previews changed among old records. Eight new real clips and their preview records were added. All 17 real clips are 60 fps loops with 401 Unity curve paths each. Original importer records, mask, avatar, binds, dependencies, layers and existing real IDs survived. The animation FBX GUID is unchanged. The staging ZIP is a delta over the approved DA04 candidate and is unsuitable for live import.

After AlwaysAnimate and BakeMesh, the existing bounding volume, triangle and edge kernel evaluated 121 distance columns across 7,563 poses. Base and Fast studies 0–31 use local yaw = index × 11.25°, 73 samples per loop at each speed, including endpoints. Eight 241-frame sequences cover both turn signs, both speeds, turning travel and independent aim. Three idle sequences cover guard, loss and rapid reacquisition. Dynamic steps are 120 Hz, and steady cycle sampling exceeds 130 Hz. Timing error stayed below 0.0000004 cycles, without backwards steps. The forward ankle spacing was 0.166320 m at phase zero and 0.166358 m at half cycle. Travel remains 1.71072 m per cycle and 0.85536 m per step.

| Minimum at Run 0.87 | mm | Study and sample |
|---|---:|---|
| Left heel / toe | 0.885 / 0.902 | BaseAim1, 173 at 1.4417 s |
| Right heel / toe | 0.852 / 0.871 | BaseTurn−1, 173 at 1.4417 s |
| Boot surfaces | 8.055 | Base9, 26 at 0.1993 s |
| Horizontal gap | 7.060 | Base21, 62 at 0.4752 s |
| Cuffs | 19.857 | Fast9, 5 at 0.0348 s |
| Rear panel / right boot | 110.632 | Base4, 62 at 0.4752 s |
| Right fan / lower ribbon | 38.792 | FastTurn−1, 166 at 1.3833 s |
| Right fan / head | 350.569 | Fast26, 20 at 0.1394 s |
| Left and right cap / palm | 0.958 / 0.958 | FastAim−1, 116 and Base12, 32 |
| Left and right web/blade / hand | 1.904 / 1.904 | FastAim1, 42 and BaseAim1, 107 |
| Left and right cap / thumb | 13.845 / 13.842 | Base20, 27 and FastAim1, 112 |

Zero bounds escapes. Four curls per hand met their handles throughout. Maximum fan pivot error was 0.00032 mm and finger drift was 0.00077 mm. No unexpected contacts registered among checked surfaces. D13's historical sole and horizontal gap were 1.43 and 118.9 mm. The new steady sole alone stayed at least 2.435 mm high. Stops give smaller margins. The first 8.33 ms of the fast start still changes knee flexion by up to 29.27° as movement weight rises from zero. No knee flip appeared. The existing headband clearance is 369.945 mm at the right fan. Future equipment, unsampled instants and other start phases require rechecking. Raw baked.bin follows the earlier root-local layout of 13,122 XYZ float32 triples per sample. Multiply distances by 870 for millimetres. See Unity/ground.csv, Unity/minima.csv, extrema.txt and the projected extrema in Gallery.

## V2 • Visual review

The PlayMode rerun captured Jungle and The Sunscar with the original 57° pitch, 16 m distance, 60° short FOV, frogs, Ranger, Beastmaster, fixed depth and a 1 m warning. The prior D13 and eight-direction captures were reused. Input time, speed, yaw, guard and phase match for all three versions. Each set includes 156 full frames at 1280 × 720, 1920 × 1080 and 2340 × 1080 including references, plus 180 native moving crops. Each heading sweep spans one stride in 24 views. The clips show 30 frames per second with quarter-speed alternatives. Two render frames separate samples. Comparison and Unity-* use native Unity footage. Sixteen and Phases are Blender views of actual Unity vertices. The highlighted new directions have guard raised. Previous-* clips are explicitly labeled earlier evidence for the unchanged idles, grips and principal motions.

The fixed-depth moving warning area changed little from the prior DA05 review. Jungle mean/peak was 36.07/43.88% and Sunscar 36.17/44.13%, against 26.11/36.62% and 26.27/37.40% on D13. The prior DA05 means were 36.06 and 36.15%. Worst area occurred at tick 212 on both grounds. Bright rim occlusion reached 39.29% on Sunscar. The larger hair mass sometimes hides a fan from behind. Keep Run 0.87 and Heroes 0.66. Review overlapping bosses and effects separately before promotion. No sandstorm, physical device, combat PlayMode or Glide integration claim.

## Test record

All XML start times postdate their matching UTC stamps. Probe passed 35/35, Focus62 passed the exact DA04 set 62/62, PlayMode passed 2/2. Eight failed its single deliberately repeated drift test. The complete candidate EditMode run had 8,827 total, 8,715 passed, 19 failed, one inconclusive and 92 skipped. DA04 was 8,819 / 8,708 / 19 / 1 / 91. Eight extra directional cases passed. DirectHpLoss and Death_Both remain deferred for absent one-shots. The two DA05 tests replace them in the count. The opt-in geometry exporter is skipped in Final and passed in Probe.

Of 149 Dervish-named cases, 148 passed in Final. DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(False) logged an inability to replace a profile file. Retest passed all 149 plus the support test, 150/150. The intermittent write failure remains unresolved. The other 18 failures match DA04 by name and label, covering the HUD count, pseudo localisation, 12 HeroGrid cases, two Palette cases and two EnemyHealthBar cases. The earlier AxeMaster reward failure passed. See results.txt and Final.xml for all names. Saves and previous outputs were verified by hash. Incidental Ranger bounds and TimeManager reserialization in the disposable lane were recorded and restored after Unity exited. No live asset, gameplay, settings, package, save or branch changes.

## Reproduction

Use the DA05 procedure in Tools/DA05/README.md to establish the original eight-way evidence and marked unlocked lane first. Preserve the existing review archives. Run from the repository root with a fresh Sixteen output folder and sufficient disk space. The scripts use the existing Python, Pillow, NumPy, .NET 10, Blender and pinned Unity. Record tool logs under the new folder. Inspect fresh XML even when Unity returns nonzero. Eight and Final have the failures recorded above.

```powershell
$env:PYTHONHASHSEED='0'
$bl='C:/Program Files/Blender Foundation/Blender 4.1/blender.exe'
$w='Builds/DA05/Sixteen'
New-Item -ItemType Directory $w
Copy-Item Builds/DA05/live.json $w
foreach ($tag in 'A','B') {
    & $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/expand.py -- sixteen $tag
}
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/roundtrip.py -- sixteen
foreach ($tag in 'A','B') {
    python -B Tools/DA05/stage.py --sixteen install $tag
    python -B Tools/DA05/stage.py --sixteen audit $tag
}
python -B Tools/DA05/stage.py --sixteen EditMode Probe DA05MotionTests DervishAnimatorTests DervishBodyTests
python -B Tools/DA05/measure_motion.py Unity --sixteen
python -B Tools/DA05/extrema.py --sixteen > "$w/extrema.txt"
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/baked_views.py -- --sixteen
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA05/baked_views.py -- --sixteen --bearings
python -B Tools/DA05/panels.py --sixteen
python -B Tools/DA05/stage.py --sixteen PlayMode After DA05PlayTests
python -B Tools/DA05/stage.py --sixteen EditMode Focus62 DervishBodyTests DervishAllocationTests CharacterPreviewTests LocalJsonSaveStoreTests AxeMasterRewardTests
python -B Tools/DA05/stage.py --sixteen EditMode Final
python -B Tools/DA05/reference16.py --sixteen
python -B Tools/DA05/stage.py --sixteen EditMode Retest Dervish DA05MotionTests.SupportAtBothSpeeds
python -B Tools/DA05/stage.py --sixteen check
python -B Tools/DA05/compare16.py --sixteen > "$w/results.txt"
python -B Tools/DA05/boards16.py --sixteen
python -B Tools/DA05/grounds.py --sixteen > "$w/grounds.txt"
python -B Tools/DA05/review16.py --sixteen > "$w/media.txt"
python -B Tools/DA05/package16.py --sixteen
```

Handoff remains on hold. If approved, retain the 16 positions, all 17 looping takes and IDs, left support at phase zero, unchanged guard mask, mirrored mounts and measured right ribbon clearance in subsequent authorized work. DA05 stays unchecked until the owner explicitly approves the motion. No DA06, live promotion or other task is authorized by this experiment.
