# B04 آ· Fan of Blades and Dancing Blades

23 December 2026 on main, parent `ad8467defc4e523f530df3f1f85aba39fbb28969`. B03 is `86d79a16`. See the [approved scope](Dervish-Implementation.md#b04), [appearance](Dervish-B02-Verification.md) and [passives](Dervish-B03-Verification.md).

## Review in Unity

Open Window â†’ General â†’ Test Runner â†’ PlayMode. Search for `BladedancerActives` in [DervishVisualTests](../../Assets/_Project/Tests/PlayMode/DervishVisualTests.cs). Run either `mode.jungle` or `mode.sunscar` and watch the landscape Game view. The test boots a sheltered run, dresses the approved Bladedancer and steps the real simulation and Animator. Leave it running until it returns to the menu. It needs no input.

Each Fan rank plays standing, moving and during Wind Glide, then the three Dancing ranks follow in the same order. The preview uses a durable frog, controlled senses, a warning disc, maximum B03 modifiers, Finale and landing barrier. It cuts between takes, resets the runner cooldown between examples and advances through the remaining lifetime off camera. Ordinary combat uses the real cooldowns below. The Editor preview uses wall-clock waits and may play more slowly than the labelled recordings. The stage and HUD remain base Dervish. The level gates are exercised on isolated branches. There is no selectable path, new save data, extra skill button or B05 content.

[Fan rank sheet](../../art/Dervish/Review/B04-Fan.jpg) آ· [Dancing rank sheet](../../art/Dervish/Review/B04-Dance.jpg) آ· [Jungle at 24 fps](../../art/Dervish/Review/B04-Jungle.mp4) آ· [Sunscar at 24 fps](../../art/Dervish/Review/B04-Sunscar.mp4) آ· [Half-speed wrists and side view](../../art/Dervish/Review/B04-Detail.mp4)

## Combat and authoring

| Gate | Rank | Change retained by subsequent ranks |
|---|---|---|
| 11 | Fan 1 | Five flights centred on the live aim at âˆ’24آ°, âˆ’12آ°, 0آ°, 12آ°, 24آ°. Each deals 1.25أ— weapon damage (12.5 base), half-width 0.24 m, one applied hit. |
| 11 | Fan 2 | Seven flights, adding the two outer lines at آ±36آ°. |
| 11 | Fan 3 | Up to three different victims per blade. |
| 11 | Fan 4 | Another seven after 150 ms, offset +6آ° to fill the first pattern's gaps. Follow the caster's position and keep the committed bearing. |
| 14 | Dancing 1 | Three blades, evenly spaced from the nearest eligible threat, radius 2.15 m, duration 3 s. Each deals 0.55أ— weapon damage (5.5 base) per pass. |
| 14 | Dancing 2 | Five blades at 72آ° intervals. |
| 14 | Dancing 3 | Radius 2.85 m and duration 4.5 s. |

The two [Fan](../../Assets/_Project/Game/Authoring/FanOfBladesDefinition.cs) and [Dancing](../../Assets/_Project/Game/Authoring/DancingBladesDefinition.cs) definitions convert rank one to a cast and each upgrade to a source-removable effect. [DervishTreeTests](../../Assets/_Project/Tests/Game/Authoring/DervishTreeTests.cs) builds temporary path branches over the real base tree and checks every rank below and at its gate. B06a owns permanent skill assets, text, slot and catalog registration. Use each root's `Active()` defaults and `UnlockLevel` in that handoff.

- Fan uses 7 s, initially Auto with at least three eligible targets in a 3 m cluster or one eligible boss. Use Group Or Boss with Fan Of Blades checked on its trigger. The nearest eligible boss takes priority, otherwise aim at the densest eligible centre. Fan traces the narrow centre approach separately from Crosswind's offset approaches. A manual tap accepts one eligible target.
- Dancing uses 10 s and nearest enemy distance below 4 m. The guard checks live eligibility, including cover, for both Auto and Manual. This range allows an approach into the orbit. A target inside the ring can avoid a stationary blade until the centres move. A second summon during the first orbit cannot spend cooldown. The ordinary 40% cooldown floor and Auto gap apply to both skills.
- Each foreground action reserves 312.5 ms, shifting the pending attack's deadlines once. Glide, facing, movement, earlier flights and ongoing orbit continue. A busy or invalid request costs nothing. Reacquire on release. Losing every target after acceptance consumes one cooldown with no attack. The committed Fan echo is independent of later target loss. Charges, Flow and Perfect Rhythm belong to primary strokes. No Mastery reach, width or hit-limit bonus spills into either active.
- All Fan blades use the existing D01 sweep, contact history, shield handling, cover ordering, damage and kill path. D13 gives 12 m/s for 12 m. Each volley begins at zero travel and ages on subsequent ticks. Crosswind keeps 14 m. Mastery can independently raise basic reach from 12 to 14 m. Razor retains 15 m/s.
- [DancingOrbit](../../Assets/_Project/Core/Combat/DancingOrbit.cs) turns at 240آ°/s, one revolution per 1.5 s. The blade centre travels about 9.01 or 11.94 m/s relative to the caster. Sweep a 0.24 m contact radius plus body radius against relative movement in XZ. Interpolate both the player and enemy over the snapshot. Chords up to 5آ° keep radial error under 2.8 mm. Clip the last sweep at expiry. Trace cover at contact from the interpolated centre. Carry contact bits by stable victim ID until separation, including a blocked entry. Each blade can hit independently after re-entry. Natural expiry ends the orbit once. Dervish cleanup drops live state, pending echoes and poses silently.

## Visual and motion evidence

Fan shortens the X hold on the masked Crosswind clock. Summon has its own controller state and reverses the gathered portion of Trance Opening into the high, open wrists. It uses the cast clock independently of the interrupted basic. The seven DA10 layers and all grip transforms, meshes and materials stay intact. Charge sparks inherit count, spread and radius from Core. Fan and Razor reuse flight views. Orbit blades and paired wakes share the prewarmed wind mesh and its vertex buffers. The camera, movement, layer masks, protection and warning artwork are unchanged.

### V4 آ· Posed clearance

[Sampler](../../Assets/_Project/Tests/PlayMode/Support/BladePoseSamples.cs) and [triangle sweep](../../Tools/B04/sweep.py) recorded 96 samples for each of 21 Jungle takes at 120 Hz, starting six frames before acceptance and continuing through recovery. AlwaysAnimate, separate left and right rigid transforms and 212 pairs per pose yield 2,016 poses and 427,392 comparisons. The first diagnostic used a scaled skin with unscaled fans. That produced impossible separated grips. Repeating with the DA05 BakeMesh scale convention and a single 0.87 Run factor restored all eight curl contacts and the B02 cap and blade gaps.

Minimum sampled clearances in millimetres, taking the smaller of the two hands where applicable.

| Rank | Fan to fan | Head | Hair | Left guard | Web to grip | Cap to grip | Boots apart | Sole to floor |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Fan 1 | 144.240 | 128.838 | 28.214 | 219.047 | 1.904 | 0.958 | 8.630 | 2.028 |
| Fan 2 | 145.761 | 128.838 | 32.625 | 219.047 | 1.904 | 0.958 | 8.362 | 2.160 |
| Fan 3 | 147.759 | 128.838 | 28.260 | 219.047 | 1.904 | 0.958 | 8.135 | 1.892 |
| Fan 4 | 144.798 | 128.838 | 28.213 | 219.047 | 1.904 | 0.958 | 7.938 | 1.750 |
| Dancing 1 | 191.960 | 217.389 | 28.211 | 361.456 | 1.904 | 0.958 | 10.494 | 2.028 |
| Dancing 2 | 191.811 | 217.389 | 28.216 | 361.453 | 1.904 | 0.958 | 9.647 | 2.159 |
| Dancing 3 | 191.778 | 217.389 | 34.152 | 378.350 | 1.904 | 0.958 | 10.164 | 0.181 |

Only expected finger/handle and attached clothing/body joins reached zero. The closest fan pair was Fan 1 Glide frame 27. The closest right sole was Dancing 3 Glide frame 100. Local `Builds/B04/Geometry/minima.csv` records study, frame, time and separation by pair. These checks cover sampled B04 transitions. The 69 inherited floor exceptions elsewhere in the B02 studies remain open.

### V5 آ· Foot support

[DervishAnimatorTests](../../Assets/_Project/Tests/Game/Views/DervishAnimatorTests.cs) exercises each masked action with the approved look, 16 directions plus 16 halfway headings at 72 intervals per loop, 60 turning frames, and 128 support headings on each foot at 3.1 and 3.41 m/s. All seven rank cases reproduced the same 2.817631 mm peak drift across the 512 support windows per case. The limit is 6 mm. Peak forward track deviation was 0.273 mm around 0.16632 m with 1.71072 m travel. The masks and locomotion curves are shared across ranks. The live clips exercise stops, lateral travel and airborne legs.

### V6 · Release timing and readability

[DervishMotionTests](../../Assets/_Project/Tests/PlayMode/DervishMotionTests.cs) uses real weapon clocks and matched reference poses at 1.4, 1.6, 2 and 20 attacks/s and 5, 10, 25 and 50 ms steps. The new cases request casts over different Glide phases near 12%, 54% and 96%, reverse the target and steering, freeze the pose, check charge preservation, lose the target and clear. Each rank completed 16 releases. Of 112 releases, nine shared the frame with a primary. The four Fan cases logged 80, 112, 112 and 224 flights and 156 primary strokes each. Dancing logged 315, 315 and 466 primary strokes and no Fan flights. The longer third orbit extends the time between samples. Each arena preview logged 21 releases and 45 orbit hits. The previous tests retain the Crosswind, late hit, Trance, reaction, fall and landing paths.

For both arenas the preview samples every fifth 120 Hz tick for 36 frames per take. Ordinary recordings show all 1,512 Run frames. Another 420 magnified and 294 side images cover the Sunscar preparations and releases. The comparison pairs frames 3–16 of each angle at 12 fps. Labels sit above the game image. Capture times come from Unity's simulation clock. The preview and camera checks use a synthetic warning placed across the effect and the same hero scale as the approved run.

The first capture exposed a bright wake behind the player's boots on the first frame of a seven-blade spread. The final flight view grows the wake over the first 1.17 m of travel while retaining the exact centre and width. Summon sparks approach the live radius, including the expanded third rank. The change only affects the energy geometry. Body and grip checks use the same poses. The launch, orbit and normal Twin are visually separable once clear of the body. Several blades merge briefly at point-blank range and can cross an enemy flash or a short section of the warning rim. The remaining rim and fill stay visible in the reviewed takes. An orange-pixel check in the fixed 130 × 109 warning crop across all 1,512 Run frames reached its minimum at stationary Dancing 1 frame 17 on both grounds (2,821 Jungle and 3,525 Sunscar). Both samples still show the rim and fill under the overlapping character, frog and Finale. The count is a colour proxy affected by terrain, lighting and JPEG. The white protection outline stays tied to Core's actual protection window. These are Editor samples with a controlled threat. Crowd, sustained GPU cost, touch input, thermal and device performance remain later checks.

## Pool and allocation

The Dervish flight pool reserves four flights per primary draw including Razors. At 12 m/s and up to 14 m, `4 × (1 + ceil(max(20, 1.25 × baseRate) × 14 / 12))` allows 100 slots on the authored weapon and 124 on the 20/s stress weapon. Crosswind adds 15 slots for its 375 ms gesture and 14 m travel. Fan adds `14 × (1 + ceil((12 / 12 + 0.15) / 0.3125))` or 70 slots. This covers the echo, the frame before retirement and even a cooldown shorter than the gesture. Total prewarm is 185 or 209. The orbit reuses one mesh for up to five blades.

With both cooldowns shortened to 125 ms and requests at 64 Hz, the mixed test warmed 1,024 steps then measured 4,096 steps. It reached 42/209 flights and 12 summons with zero managed allocation in the measured loop. The passive saturation fixture reached 102/209 with 83 transitions. These numbers measure Core. They do not measure graphics cost.

## Focused checks

The risk here is a shared Dervish cast clock, projectile and trigger interactions, moving collisions, pooled presentation and the inherited basic animation. The selected fixtures exercise those callers and the unpublished level gates. No campaign, migration, roster, package or release configuration changed. No full-suite or Android run was requested for this step.

On Windows, Unity 6000.3.23f1 ran the unlocked project via [UnityChecks](../../Tools/UnityChecks.cs). No active Editor appeared in `unity status`. Except for the last method-only run, each XML below is under local `Logs/UnityChecks/<job>/results.xml`, identified by the job prefix. UTC starts follow submission. Some cases ran more than once.

| Job | Scope | Submitted → XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| 0c38 | Crosswind and Dervish allocation | 02:36:59 → 02:37:47 | 25 | 25 | 0 | 0 | 0 |
| f9f8 | Initial blade and Animator cases | 02:40:34 → 02:41:07 | 47 | 46 | 1 | 0 | 0 |
| f7f8 | Preview method and scale diagnostic | 02:42:49 → 02:43:13 | 2 | 2 | 0 | 0 | 0 |
| f081 | First visual fixture, corrected bake | 02:45:14 → 02:45:31 | 13 | 11 | 2 | 0 | 0 |
| 25f7 | Focused EditMode | 02:50:03 → 02:50:57 | 306 | 306 | 0 | 0 | 0 |
| 281d | Focused PlayMode and final capture | 02:51:36 → 02:51:53 | 99 | 92 | 7 | 0 | 0 |
| 55275 | Both blade fixtures with extra coverage | 02:58:06 → 02:58:44 | 26 | 26 | 0 | 0 | 0 |
| Timing | PlayMode timing cases after setup fix | 02:59:57 → 03:00:17 | 7 | 7 | 0 | 0 | 0 |

Latest result by NUnit full name across 25f7, 281d, 55275 and Timing gives **310/310 EditMode and 99/99 PlayMode**, zero failed, inconclusive or skipped. The final targeted run used the same unlocked Editor in batch mode with `-testPlatform PlayMode -testFilter BladeTiming_PreservesReleasesThroughRateChangesAndGlide` and wrote `Builds/B04/Timing.xml`. No PlayMode shelter remained after exit.

- f9f8 failed `Soulvail.Tests.Core.Combat.BladePatternTests.RecastingBothAtTheGestureLimit_RecyclesWithoutAllocation`. Requests once per 64 frames always met a busy gesture. Requesting Dancing before Fan each step exercised both and passed in 25f7 and 55275.
- f7f8 returned a nonzero wrapper exit for a method filter despite both XML passes. The wrapper checks fixture names. The bake correction above preceded f081.
- f081 failed `Soulvail.Tests.PlayMode.DervishVisualTests.DanceAndFinale("mode.jungle")` and `DanceAndFinale("mode.sunscar")`. The old assertion expected 115 slots. It now checks the live pool against `CapacityFor`. DervishAllocationTests independently pins 185 and 209. Both previews passed in 281d.
- 281d failed `Soulvail.Tests.PlayMode.DervishMotionTests.BladeTiming_PreservesReleasesThroughRateChangesAndGlide` for `(True,1)`, `(True,2)`, `(True,3)`, `(True,4)`, `(False,1)`, `(False,2)` and `(False,3)`. The first Glide request arrived during stage entrance. The fixture now waits for arrival and splits the last approach frame so 480 ms stays short of landing even at 50 ms steps. The seven cases passed without changing gameplay.

### Reproduce

Run from the root with the Editor closed for batch checks. For an open Editor use the Test Runner instructions above. The capture variables are optional and only needed to rebuild evidence.

```powershell
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode BladePatternTests DancingBladesTests DervishAnimatorTests DervishTreeTests BladedancerPassiveTests PerfectRhythmTests DervishPassiveTests DervishFlowTests DervishAllocationTests CrescentDanceTests CrescentWaveTests CrosswindTests CrosswindTriggerTests SkillRunnerTests WindGlideTests WindBarrierTests PathInstallTests
$env:SOULVAIL_CAPTURE = "$pwd/Builds/B04/Final"
$env:SOULVAIL_BLADE_BAKE = "$pwd/Builds/B04/Geometry"
try {
    dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode DervishMotionTests WindGlideMotionTests DervishVisualTests
} finally {
    Remove-Item Env:SOULVAIL_CAPTURE, Env:SOULVAIL_BLADE_BAKE
}
```

For the surface study use the existing B02 label export under `Builds/B02/AuditB04` or generate it once into a fresh directory. The scripts use Python 3.13, NumPy, Pillow, .NET 10, Segoe UI and the B03 imageio-ffmpeg binary under `Builds/B03/MediaTools`. The sweep reuses the DA04 geometry kernel. The [review script](../../Tools/B04/review.py) decodes all three finished videos with FFmpeg errors fatal. The two arena recordings run 31.5 s each and the half-speed detail runs 24.5 s.

```powershell
$env:PYTHONHASHSEED = '0'
New-Item -ItemType Directory -Force Builds/B02
if (!(Test-Path Builds/B02/AuditB04)) {
    & 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/Blender/bladedancer.py -- AuditB04
}
python -B Tools/B04/sweep.py
python -B Tools/B04/review.py sheet warning gallery movie
```
