# DA04 · Base Dervish rig review

**Owner approved, 21 December 2026.** The [bound model](../../art/Dervish/Review/DA04-Overview.png), skin, both grips and apparent size at Run 0.87 and Heroes 0.66 passed the [DA04 gate](../../Docs/plan/Dervish-Implementation.md#da04). The original review archive records the pre-approval state. DA05 requires separate authorization. D13 is live. The staging overlay deliberately retains the serialized controller and 22 old takes for dependency checks. Playing those takes on stock legs would reapply incompatible translations. Never install this overlay in the playable project.

## Construction and V3 audit

Start at main `0f194d0a` with the approved DA02 and DA03 working files present. [dervish_bind.py](../Blender/dervish_bind.py) regenerates all eight DA03 studies and checks the Windows manifest before assembly. SHA-256 of `Builds/DA03/metrics.json` is `dcc4cddd08de23bbcf94b8b4eeb1f7f32631df9d6445eb60145c3d9c403bfeee`. Keep the original three scenes and the review art read-only. The packed candidate in `Builds/DA04/A/DA04-Rig.blend` opens posed with shared fan data and zero actions. Output names below are relative to `Builds/DA04`.

* Assemble the approved closed-hand Rest geometry. Preserve each loop normal and swatch through explicit triangulation. No body positions or triangle count changed. The previous DA03 radial exclusion missed an inner pleat touching curls 1 and 4. Move 32 vertices of that interior wall by +0.006 along source X (5.22 mm at Run) under the knuckles. Both props use that one mesh. Outer contour, handle, cap, reverse decoration, blade radii and effect anchors stay fixed. See [matched views](../../art/Dervish/Review/DA04-Binding.png).
* Import Ranger Rig_Medium without animation. Preserve the 23 standard links and four neutral tips in the original 40-entry order. ThighEnd aligns with lowerleg and ShinEnd with foot on each side. The original model bind is stock. The legacy length adjustment lived in the construction and prefab. Drop all 27 scalar position overrides for hips, lower legs, feet and helpers. Use 24 quaternion components on upper arms, lower arms and wrists for carry. Hands and slots retain rest locals. No height subtraction, IK, cloth, leaf bones or extra runtime objects.
* Place the three ponytail links at the knot and bends, two links per ribbon under head, two front tab links under left thigh, two back tab links under right thigh and two long sash links under hips. See `ANCHORS` in thousandths of a rig unit and `A/bones.json` for actual parents, endpoints and Blender rest matrices. `B.bones` lists Unity inverse binds in renderer order. All 27 standard and tip matrices match D13 at eight printed decimals. All 40 agree across A and B. Maximum component difference from the imported mesh at rest is 5.96e-7. Prefab versus posed Peace differs by at most 1.79e-6.
* Weight the original rings by anatomical part. Keep face, veil, locks and knot with head. Blend neck into chest, torso and diagonal sash across pelvis, spine and chest. Blend deltoid into chest and arm, elbow into forearm, then glove into wrist. Keep fingers and thumb rigid on hand, bindings on forearm, clasp on hips, cuffs on shin. Trousers blend through thigh tip and shin, boots through shin tip, foot and toe. Blend hair, tabs and tails by sweep ring to keep the sides together. Front short tail follows the front panel, long tail has its own chain. [Rig diagram](../../art/Dervish/Review/DA04-Rig.png) shows triangle-averaged weight colours. See `A/Dervish_Body.json` for each source assignment.
* [Audit](DA04Audit.cs) forces synchronous imports at the existing paths with original metadata. Generic body at scale 1, imported normals, own valid avatar, hierarchy exposed, root motion disabled. Fan at 1 with no avatar. Separate `A_Dervish.fbx`, controller, portrait and three masks preserved. All positive scales, clip paths, mask flags, prefab targets, dependencies and component references resolved. The 22 clips have no events. `B.txt` records transforms, bounds, layers, curves and overrides. Material is the existing opaque URP Lit M_Dervish, one slot per renderer, 128 × 64 point sRGB atlas, no mips, new maps or shaders. Same 21 armed swatches.
* `D04.ids` reconstructs the historical prefab at `038b8465` with the four unchanged assets. Filter to body 90, weapon 5, albedo 1, material 2 and prefab 99. All 197 identities survive path, GUID, local ID, type and name comparison. The fresh `D13.ids` has 356 identities in the expanded audit including animation assets. The added prefab component is DervishAnimatorView, ID 7774375887317128515. `A.ids` and `B.ids` match D13. Both FBXs, atlas, material, prefab, source manifests, imported mesh streams, bind matrices and audit text match between independent builds and imports. Binary scene headers and stochastic render noise are outside the repeatability assertion.
* [Mesh check](measure.py) matches imported vertices to source corners, resolves coincident fingers by normal, checks UVs, triangle membership, indices, finite positions, normal lengths and individual positive weights by bone name. Zero position error at matched corners. Minimum normal dot 0.99999979 body and 0.99999984 fan. Body has 20 distinct UV coordinates, fan 9. Every vertex is weighted, normalized and finite, at most two influences. No socket weights. One opaque skin plus two rigid MeshRenderers. No mirrored negative scales.
* Four Glide vertices escaped the old bounds. Keep center (0, 1.24, 0), increase staged local renderer extents from (1.30, 1.425, 1.175) to (2.42, 1.49, 1.175) for the roll and lift. Observed envelope (−2.36118, −0.01199, −1.13936) to (1.01323, 2.67117, 0.76778). Zero skin vertices outside on all samples. Both rigid props retain their own bounds. No visible dropout in the turn captures. Refit after full takes, including off-screen transitions. A generous box may reduce culling efficiency. Capsule stays 1.80 m tall, radius 0.45 m.

## Equipment and V4 probes

[DA04Probe](DA04Probe.cs) uses AlwaysAnimate, manual evaluation and BakeMesh in unit-scale world coordinates. Temporary transforms override the evaluated pose before baking. Running_A uses an AnimationClipPlayable sampled directly. Store raw body, each rigid prop, its origin and basis, then the 40 joint centers in `baked.bin`. [Clearance](Clearance.cs) uses bounding volume trees and triangle intersections plus edge and face distances. `clearance.csv` contains 113 distance columns, including reciprocal panel checks. `minima.csv` gives minima, frame, time in seconds and hit counts. `floor.csv` records the lowest body part, head, hair, cloth, soles and both weapons. Read zero as triangle contact. Intended overlap at clothing seams and grip is required. This is a sampled surface test of the listed pairs. It cannot certify unsampled intervals, enclosed volumes or future equipment.

**Both grips.** WarFan.l and WarFan.r keep the D13 mirrored rotations, zero local position and unit scale below handslot.l and handslot.r. Seven blades, one center and three pairs. Radii 0.5375, 0.5325, 0.5275, 0.5225. Measured width 1.0105727, depth 0.080. All seven tips and fourteen bevel starts match geometry within 1e-6. FanWind's rounded taper differs from a tip by at most 3.79e-6. See [paths](../../art/Dervish/Review/DA04-FanWind.png), [left](../../art/Dervish/Review/DA04-Grip-l.png) and [right](../../art/Dervish/Review/DA04-Grip-r.png).

| Measured quantity in rig units | Left | Right |
|---|---:|---:|
| Pivot to slot, all samples | 0 | 0 |
| Finger range along handle | −0.094 to +0.093 | −0.093 to +0.094 |
| Absolute midpoint offset | 0.0005 | 0.0005 |
| Thumb axial range | −0.12776 to −0.02702 | +0.02702 to +0.12776 |
| Worst finger drift with neutral sockets | 4.69e-7 | 5.26e-7 |
| Cap clearance lower bound with neutral sockets | 0.00110 | 0.00110 |
| Web and blade clearance lower bound with neutral sockets | 0.00218 | 0.00218 |

All four curls touch the handle on each compatible sample. Cap sits over the middle pair with the outer fingers visible and the thumb opposed. The seven DA03 socket targets per side match within 1e-5. The raw control below deliberately moves the slot relative to its palm. A centered prop alone cannot detect that failure.

**1,376 samples.** Eight static checks, six 30-step blends, seven 37-frame stress tests, twelve 37-frame crossings and five 97-frame run variants. Dynamic probes use 120 Hz. See [limits](../../art/Dervish/Review/DA04-Limits.png), [closest approaches](../../art/Dervish/Review/DA04-Clearance.png) and [alternatives](../../art/Dervish/Review/DA04-Solutions.png). Blender re-renders of Unity baked positions reconstruct normals from local triangle rotations. Their oblique and 57° orthographic views are for inspection. Use the actual Unity images for lighting and gameplay.

| Case | Finding and next constraint |
|---|---|
| Idle, combat and right guard | Carry, guard, draw, spread and Glide anchors and their sampled interpolations preserve the tested seams and grips. Right blade to lower ribbon is 0.22232 at Guard and 0.21201 at Draw, falling to 0.06804 at 150 ms between them. Preserve secondary lag clearance during retargeting. |
| Stock stride | Unaltered Running_A from 0 to 0.8 s displaces fingers by up to 0.04434 relative to the socket. Cap and web hit both hands on 97/97 frames. Neutralizing only slot keys clears both. Back panel still strikes right boot at frames 13–25 (108–208 ms). An additional +35° world X Backtab1 test opens 0.07406 minimum. +55° and +75° also clear. These are isolated diagnostics. Author phase-dependent relief later. |
| Support and reach | 37 samples at 0.16632 m spacing, hip lowered 0.10 rig, ankle sweep covering 16% of a 1.71072 m cycle. Stock lengths reach the tested targets. Boot minimum 0.00947938 rig (8.25 mm Run), cuff minimum 0.05002272 (43.52 mm). Sole is near zero. Raw left sole reaches −0.01199 at 108 ms. Simple pose blends reach −0.00614. Solve the full cycle, diagonal and reverse travel, toe roll, trailing tuck, stops, turns and Featherstep before claiming contact. The DA01 old-trajectory failures remain relevant. |
| Extreme bends | A 52° lateral raise from rest hits bracer/head at frame 30, binding/head at 31 and veil/deltoid at 36. A 47° forward redirect with 34° rise clears the tested surfaces alongside 105° elbow bend, 48° wrist turn, 64° hip, 108° knee and 31° ankle. No visible seam separation in inspected samples. |
| Singles, Twins, Trance and Crosswind | A direct cross hits fans at frame 22, right hand/head at 23 and arms at 34. CrossFit also hits the clasp at 33. Two of twelve alternative depth-plane sweeps clear. Prefer Sweep0, with minimum arm, hand, fan and right binding/torso gaps 0.08949, 0.09630, 0.16510 and 0.01001. Sweep1 leaves only 0.00207 at the binding. Hands cross in projection and fans can read edge-on. Rebuild the actual X, timings, repeated releases and interruptions with both fans visible. |
| Glide, Finale, hit and death | Glide tests the airborne reach and trailing leg. Recoil articulates chest, head, all three tail links, both ribbons, front and rear panels and sash. No measured unintended contacts in those probes. Test all directions and layered attacks later. A 90° roll placed on its lowest point rests on the left fan with the body 0.44048 above ground. Repose both arms, kneel, bow and settle both edges before a side fall. No grounded death or air transition is approved. |

**Future Bladedancer.** Retain the same controller and skeleton. These are distances to existing surfaces in the viable probes. They do not predict exact armor fit. Keep diadem and vanes close to the headband and temple locks (minimum fan gaps 0.44541 and 0.09414). Fit cuff around the high knot (0.70214 to right fan), leaving room for the first tail bend. Keep left guard below the veil (0.04031 shoulder clearance). Keep the right upper-arm band inside the deltoid envelope (0.16026 to right fan). Follow the forearm with chevrons, especially near Sweep0's tight torso gap. Keep the diamond clasp close to the wrap (left bracer gap 0.12624). Keep shin accents out of the inner track (left shin to opposite boot 0.04977 on Track). Preserve the upgraded fans' measured ridges and slot geometry. Recheck all distances on actual future surfaces. No variant was built.

## V1 and V2 at original sizes

[Review index](../../art/Dervish/Concept/Reference.md#da04-rig-review). Studio uses frozen Unity skins on a common floor. The DA03 empty hand opens, the equipped DA04 hand stays closed with the weapon hidden. PlayMode boots stage 1 seed 17 on Jungle and The Sunscar. Freeze the scene, use the actual production wrappers, frog controls at ±4.65 m, Ranger and Beastmaster at ±3 m and a centered 1 m danger radius. The live actor is hidden in the test. Compare D13 at frame zero with static DA04 at 0.87. Pitch 57°, distance 16 m, short FOV 60°. Wait two frames after changes to prevent stale rigid props. Each version has 144 headings (0–345° by 15°, two grounds, three targets) and 12 controls, with separate 2340 renders. No HUD. These static poses do not establish moving readability in storm, boss, rock occlusion, muted terrain or effect-heavy combat.

| Front on Jungle | D13 | DA04 |
|---|---:|---:|
| 1280 × 720 extent and changed pixels | 87 × 66, 1,996 | 84 × 76, 2,518 |
| Warning area and bright rim covered | 25.62%, 19.75% | 39.35%, 33.00% |
| 1920 × 1080 extent and changed pixels | 130 × 99, 4,472 | 128 × 115, 5,679 |
| Warning area and bright rim covered | 25.64%, 18.98% | 39.95%, 31.57% |
| 2340 × 1080 extent and changed pixels | 130 × 99, 4,471 | 128 × 115, 5,679 |

`pixels.csv` uses maximum channel difference >12 against the adjacent hidden-actor control and red minus green >125 for the bright rim. This estimates overlap and includes render differences. Sunscar front coverage is 39.51% at 720 and 40.1% at both 1080 widths. Front projected DA04 cheek mesh spans about 26 and 39 px before occlusion. The owner accepted this apparent size. Recheck warning overlap during locomotion and combat.

CharacterStage at 0.66 and 960 square leaves about 10 px at either front fan and at least 29 px overhead. Toe projection below frame is 2.28 px front and 14.57 px side, versus D13 1.44 and 25.68. Back fits. See both studio `margin.csv` files in quarter-turn order (viewport min X, max X, min Y, max Y). PortraitBaker review at 512 crops ribbon ends. The 96 and 44 px downscales and locked tint are review simulations. Keep existing camera, portrait and framing for this gate.

## Geometry and cost

Visible parts only. Source columns are body position count and position/normal pairs from the [production guide](../../Docs/Character-Art-Guide.md) and DA03. Unity counts include actual importer splits. Weapon counts are per instance.

| Model | Body triangles | Weapon triangles | Equipped | Body source / normal | Unity body / weapon | Skin renderers / bones / max weights |
|---|---:|---:|---:|---:|---:|---:|
| Ranger | 8,645 | 684 | 9,329 | 4,433 / 6,558 | 8,193 / 814 | 7 / 23 / 4 |
| Beastmaster | 7,123 | 2 × 274 | 7,671 | 3,732 / 5,362 | 7,185 / 373 | 7 / 23 / 4 |
| D13 | 8,210 | 2 × 834 | 9,878 | 4,680 / 19,854 | 17,197 / 1,670 | 1 / 40 / 2 |
| DA03 | 8,956 | 2 × 1,006 | 10,968 | 4,604 / 9,079 | unimported | unbound |
| DA04 | 8,956 | 2 × 1,006 | 10,968 | 4,604 / 9,079 | 9,786 / 1,644 | 1 / 40 / 2 |

DA03 and DA04 fan source 543 positions, 1,724 position/normal pairs. UV-aware estimates 9,877 body and 1,748 per weapon versus 13,074 actual equipped vertices in Unity. Retain the contact rings and hard bevels. Equipped triangle cost rises 11.0% over D13 while skinned vertex count falls 43.1%. Each look shares one material across its visible meshes. Per-renderer bounds are in `B.txt` and `D13.txt` under Mesh. The four Core allocation tests passed. No measured frame draws, batches, renderer GC, GPU timings, device soak or mobile performance conclusion. Profile again with the full animated stack.


## Verification record

Unity 6000.3.23f1 Windows batch on an unlocked copy. All dates 2026-12-21 UTC. XML start must follow the matching submission in `*.utc`. The two ground tests were repeated with a fresh render delay on both models and the candidate overlay was reinstated afterward.

| Run | Submitted | XML start–end | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| DA03 baseline EditMode | 19:31:12 | 19:31:26–19:33:00 | 8,818 | 8,706 | 20 | 1 | 91 |
| Final EditMode | 20:38:43 | 20:39:06–20:40:49 | 8,819 | 8,708 | 19 | 1 | 91 |
| Focus EditMode | 20:43:41 | 20:44:15–20:44:18 | 62 | 62 | 0 | 0 | 0 |
| D13 PlayMode captures | 20:41:59 | 20:42:26–20:43:02 | 2 | 2 | 0 | 0 | 0 |
| DA04 PlayMode captures | 20:40:56 | 20:41:20–20:41:57 | 2 | 2 | 0 | 0 | 0 |

Full EditMode remains red. `acceptance.txt` lists each full failing name and its DA03 result. All 19 failures and the inconclusive case were present before. Store_SaveReplaces recovered. The intermittent AxeMasterReward case failed in the full run and passed on focused repetition. All 143 Dervish cases passed, including the 10 staged body cases. [prepare.py](prepare.py) adapts the stock stride and surface assertions and adds a deliberately offset fan control. PlayMode coverage is limited to the two capture fixtures per version.

The initial copy matched the live project. Unity reserialized a TimeManager schema and Ranger Bow bounds in the disposable copy during the suite. Both differences were inspected, recorded and restored from the unchanged originals in that copy alone. After verification, `staged-diff.txt` contains the two FBXs, albedo, prefab, staged body test and the added probes with their generated metadata. Material is byte-identical. Original Assets, Packages, ProjectSettings, approved DA02 and DA03 images, three Blender files, metrics and local save JSON hashes match. No production script, animation, package, camera, scale, capsule, stride or progression edits.

## Reproduce from a fresh lane

Use PowerShell 7 from the project root, Git LFS content present, Blender 4.1, the pinned Unity editor, .NET 10 and existing Python with NumPy and Pillow. Use the approved DA03 retained outputs including the render PNGs, metrics and `edit.xml` for the comparison. Use a fresh output directory for a new review. Preserve any previous review elsewhere first. No dependencies are installed. The lane must be outside the live project with no Editor lock. The staging script copies working files including uncommitted sources and never copies Library. Reuse the same lane for all steps within one trial.

```powershell
$env:PYTHONHASHSEED = '0'
$bl = 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe'
$out = "$PWD/Builds/DA04"
$lane = "$env:TEMP/SoulvailDA04/" + [guid]::NewGuid().ToString('N')
function Invoke-DervishStage($step, $label = 'A') {
    ./Tools/DA04/stage.ps1 -Step $step -Label $label -Lane $lane
}
Invoke-DervishStage Prepare
& $bl -b --factory-startup --python-exit-code 1 -P Tools/Blender/dervish.py -- da04 A render gpu
& $bl -b --factory-startup --python-exit-code 1 -P Tools/Blender/dervish.py -- da04 B
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA04/unarmed.py -- gpu
Invoke-DervishStage Audit D04
Invoke-DervishStage Control
Invoke-DervishStage Audit D13
Invoke-DervishStage Audit Baseline
Invoke-DervishStage Play Before
Invoke-DervishStage Install A
Invoke-DervishStage Audit A
Invoke-DervishStage Install B
Invoke-DervishStage Audit B
Invoke-DervishStage Audit Review
Invoke-DervishStage Play After
Invoke-DervishStage Edit Final
```

Check exit status at each step. Edit Final returned Unity exit 2 for the documented failures. Inspect Final.log and Final.xml before continuing. Use the following focused run inside the same disposable project.

```powershell
dotnet format whitespace --folder --verify-no-changes --include (Get-ChildItem Tools/DA04/*.cs).FullName
Push-Location $lane
try {
    dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/Game/Art/DervishBodyTests.cs
    [DateTime]::UtcNow.ToString('o') | Set-Content "$out/focus.utc"
    dotnet run --file Tools/UnityChecks.cs -- EditMode DervishBodyTests LocalJsonSaveStoreTests AxeMasterRewardTests DervishAllocationTests CharacterPreviewTests > "$out/focus.out"
    $xml = (Select-String '^NUnit XML: ' "$out/focus.out").Line.Substring(11)
    Copy-Item -LiteralPath $xml -Destination "$out/focus.xml"
} finally { Pop-Location }
Invoke-DervishStage Check Verify
Get-Content "$out/staged-diff.txt"
```

Inspect incidental rewrites with `git diff --no-index -- $relative "$lane/$relative"`. For a confirmed incidental change only, restore the original into the marked disposable lane with `Copy-Item -LiteralPath $relative -Destination "$lane/$relative"`. Run Check Verify again. Any unexplained changes require investigation. Always keep the live project as the read-only source.

```powershell
python -B Tools/DA04/measure.py > "$out/measured.txt"
dotnet run -c Release --file Tools/DA04/Clearance.cs
python -B Tools/DA04/summary.py > "$out/checks.txt"
& $bl -b --factory-startup --python-exit-code 1 -P Tools/DA04/baked_views.py -- gpu
python -B Tools/DA04/boards.py studio technical motion
python -B Tools/DA04/details.py
python -B Tools/DA04/grounds.py
python -B Tools/DA04/overview.py
python -B Tools/DA04/acceptance.py > "$out/acceptance.txt"
git diff --check
git status --short --branch
python -B Tools/DA04/package.py
```

The [review script](acceptance.py) checks controls, slot drift, contacts, sweeps, bounds, frame sequences, baseline and LFS pointers. Review all frames visually after the automated checks. The local index is `Review.html`. The candidate ZIP contains the five staging assets and matching metadata for inspection only. The review ZIP includes raw geometry, renders, staged captures, XML results, local IDs and reproduction tools. Use the source workspace for the complete game and approved inputs.
