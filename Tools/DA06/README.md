# DA06 · Attack and cast motion

**Staged for review on main at 37b3fc2b. Approval pending.** D13 remains playable. The owner's 21 December 2026 decision on DA05 Sixteen supersedes the older review status. Keep the DA04 skin, fan mountings, Run 0.87, Heroes 0.66 and all 17 loops. Do not promote this subset. The next seven actions, dependent layer combinations and the eventual effect integration require separate decisions.

## What to inspect

Open `Review.html` in the extracted review. The studio loops pair the original D13 body and its own actions with the DA04 body and these actions. Each isolated clip uses 30 samples/s and rounds its end up to a whole display interval. Use the uninterrupted PlayMode timeline to judge cadence. The Workbench projections use orthographic cameras. Only the PlayMode captures use the game camera. `Gallery/Cut0…5.png` gives front, side and 57° views two authored frames either side of the cut. `Gallery/Grips.png` shows both pivots. `Gallery/Timing.png` is a measurement diagram. The shoulder cap and temple vane figures describe empty space against current surfaces. They cannot certify future equipment.

## Motion decisions

The six take names, importer records and local IDs come from D13. The view and Core retain all authority over targeting, origin, aim lead, cover, damage, hit limits, charge use and events. The original controller has seven layers. Fan Strikes and Crosswind share AM_DervishStrike including both Longsash links. The legs, hips and front and back tabs remain on the lower layer in play. The ordinary upper mask excludes that free sash. The additive flinch layer and full-body death layer stay dormant. No root motion, segment offset, scaling key workaround, event, helper change, runtime IK or cloth was added.

Each single leads with a shoulder turn, bends into the horizontal sweep and keeps the idle hand outside the torso to pick up the following beat. Right → Left → A remains the ordinary cycle. A gathers from a wide load. B fans out from a gathered load. The left pivot leads high and forward, keeping the wrist paths separate. Opening lifts the first A. Subsequent Trance shots alternate B and A, with one wider wave per Twin and no sustained clip. A three-charge sequence ends A and a four-charge sequence ends B. Without Finale the next ordinary stroke is Right. Only firing spends a charge. Trance entry during an existing draw changes the take without buying extra time.

In `release.csv`, L and R are fan pivots in player-local metres, scaled once. Distances below are Blender triangle gaps at the exact authored sample. They are separate from the Unity minima.

| Action | Key | Pivot X L/R, mm | Fan gap, mm | Hand gap, mm |
|---|---:|---:|---:|---:|
| Right Slash | 15 | −698 / 272 | 838.60 | 854.95 |
| Left Slash | 15 | −264 / 680 | 928.31 | 855.86 |
| Twin Slash A | 15 | −375 / 377 | 355.45 | 555.92 |
| Twin Slash B | 15 | −708 / 698 | 1269.95 | 1052.65 |
| Trance Opening | 15 | −329 / 333 | 294.31 | 485.73 |
| Crosswind glint | 11.66 | 75 / −36 | 209.89 | 78.46 |
| Crosswind release | 22 | −739 / 709 | 1371.47 | 1100.66 |

Five shots span frames 0–60 at 60 fps. Frame 15 means 250 ms of authored time. The nominal Core deadlines are 178.571, 156.25, 125 and 12.5 ms at 1.4, 1.6, 2 and 20/s. The actual release tick wins even when a new draw starts in that tick. StepStrike pins the released state to 0.25 at full weight, then reconciles to the pending draw and duration. Lost targets ease out before the cut. Basic waves travel 12 m at 12 m/s. No pose is used to calculate the wave.

Crosswind spans frames 0–30. The 375 ms hold maps onto frames 0–22. The pivot order is reversed at every half-frame sample from 9.5 to 13.5 inclusive (161.93–230.11 ms), with normal order at 9 and 14. At 53% or 198.75 ms the hands are crossed in projection, vertically staggered by 285 mm and separated in depth by 50 mm. The existing glint belongs here. Release reaches 22/30 at the cast end. The last eight frames use at most 100 ms, shortened by an earlier resumed strike. A cancelled cast yields without a cut. R1 sends two diagonals with 0.75 m half-width, R2 widens to 1.25 m and adds damage, R3 adds the centre wave. Range and speed remain 14 m and 12 m/s.

Ponytail1–3, the two ribbon chains, the divided sash and both tabs have delayed keys. The first Blender study touched the lower ribbon with the right fan at Opening frames 4.5–8. The next study touched the torso with the right binding at Crosswind frames 10–13. A more forward lift and asymmetric 91°/79° arm yaw cleared the paths. `Study/first.*` and `second.*` retain the failures. The 666 half-frame poses and 1,425 transition and refinement poses have no unexpected contact across 155 checks. The nearest refined fan gap is 134.09 mm at Crosswind frame 7.65. The left binding comes within 3.35 mm of the torso. Reserve that area when designing the future cuff. Three deliberately incorrect samples detect coincident fans, double-applied body scale and a fan through the ground.

## Identity and import

`stage.py verify()` checks the five supplied hashes and every listed member of both review archives including archive-only members. The DA05 review has SHA-256 `b33c01416edd8633355598430d24c8fa92d74073d4cc9acacee074fe1a15d3fd`. Apply DA04-Candidate, Sixteen B-staging, then DA06 B-staging in that order on the original paths in a disposable copy. The last overlay repeats the DA05 test adaptations and restores only the six controller links. It can be reconstructed from the originals. The audit and capture fixtures are additional lane-only instrumentation.

Both independent exports have FBX SHA-256 `3ec51734a6b9efad35c2f88993f59b7e0fadacedb054b43ca32ec39239c5a119`. Both staging ZIPs have SHA-256 `74936096250b6192ce4be889035ce994dbf2271948e05a3bafd4529bec5a618d`. Reopening each source and reimporting each FBX compares 280 source and 409 FBX curves per take including endpoint keys, all loop values, neutral helpers and unit scale. Blender file containers carry session metadata. Compare decoded actions and exported bytes.

The first Unity import omitted constant bindings (389 on the first failing shot against 401 required). `Iteration1` and `InitialProbe.xml` preserve this result. The revised takes carry approved Combat Idle lower samples under the mask and a small chest counterturn on the double cuts. The binding assertion remains 401. The two Unity audits include key times, values, tangents and 120 Hz evaluated values. The 17 loop digests match Control. The six shot bindings match D13. The new shot values deliberately differ. The .body, .bones and .fan records match Sixteen. Each retained real clip keeps its GUID and ID. Preview subassets are generated by Unity and may be renumbered with the take list.

The 358-entry manifest has 330 entries in common with Sixteen (346) and 329 with D13 (356). See `Control-ids.diff` and `D13-ids.diff`. Compared with Sixteen, six real shots return. Compared with D13 there are eight additional bearings. Wind Glide, Glide Left, Glide Right, Glide Back, Grand Finale, Flinch and Death are absent. This leaves 23 of the eventual 30 takes.

## Clearance and gait decision

**Hold approval.** The floor check fails with or without the cast. The measured motion source and both final imports are preserved. No adjustment to the accepted gait, body, scale, camera, masks, timing or game code was made. An owner decision is needed before addressing the gait. Keep the current zero floor tolerance.

The corrected export was sampled on the actual AlwaysAnimate Animator. The DA04 kernel uses the original surface map, bounds, triangle and edge distances. Each rigid fan, pivot and basis is brought to the same player-local space as the skin. Multiply by 870 to get Run millimetres. Bounds and floor checks are distinct. All 7,577 new samples fit the bounds. All unexpected contacts were with the floor.

| Capture | Samples | Negative soles | Minimum sole mm | Minimum boot gap mm | Minimum fan gap mm |
|---|---:|---:|---:|---:|---:|
| Unity, prescribed masked sweeps | 4,645 | 5 | −1.608 | 8.498 | 138.039 |
| Stops, 32 view start phases | 1,952 | 54 | −2.059 | 14.148 | 1322.312 |
| Live, Core and PlayMode | 980 | 10 | −0.848 | 9.989 | 138.034 |

Each set has samples, per-pair extrema, floor, clearance and issue tables plus a compressed BakeMesh stream. See `Contacts/failures.csv` for all 69 failing samples including the nearest boot surface, actual time, phase, speed, yaw, weight and distance. `Gallery/Contacts.png` shows front, side and full views. The 155 surface checks include separate four-curl contact tests on each hand, thumb, cap, web, blade and handle. The expected seams are enumerated in `measurements.py`. No lost curl, fan clash or new body contact was found. Minimum web-to-hand gaps L/R were 1.9045/1.9044 mm, cap-to-hand 0.9578/0.9579 mm. Peak pivot error was 0.000308 mm and peak grip drift 0.000645 mm. In the sweep the smallest arm, hand, left binding-to-torso and right fan-to-hair gaps were 74.930, 78.257, 2.818 and 17.627 mm. Check the narrow cuff margin again before adding any future shoulder art.

`Bake.inc` advances the pose grid at 120 Hz, adds exact release, glint and recovery points and refines around landmarks at 600 Hz. A clean Animator at matching gait parameters checks the lower bones. The suffixes 0–4 are stationary, diagonal, retreat, negative and positive turns. The final grip detail views use wide renders cropped to the centre, correcting the close-camera prop culling visible in the historical InitialSweeps sheets. The final sheets are `Gallery/Unity-Worst0.png` and `Gallery/Unity-Worst1.png`. They are projections of Unity vertices.

The 7,563 locomotion samples and baked stream digest in the corrected Probe match Sixteen exactly (`379263a0fc77b2014d2bd6fe0af08777764df565e491a0749a289addbd47169d`). That reproduces the 0.852 mm sole and 8.055 mm boot separation of the approved grid. It covers 32 headings with 72 intervals per loop, both turn signs, independent aim and 120 Hz transitions. The 128 headings × 2 speeds × 2 sides give 512 passing support windows. Maximum drift including capsule travel is 2.817631 mm and the paired difference from Sixteen is zero at every bearing. `support.csv` records the comparison. Preserve the 0.95–0.05 left and 0.45–0.55 right support windows, 0.16632 m ankle spacing, 1.71072 m travel, 0.85536 m step, 0.6 s source, reversed retreat and phase continuity.

The additional stress test seeks to a travelling phase of t × 3.41 / 1.71072 even as the movement parameter decays over 80 ms. The left heel crosses the floor during the negative 720°/s turn. This test deliberately separates clock and speed. It does not show how often the moving player reaches these exact blends. The mirrored turn keeps all inputs except the sign of the turn, including attack weight. At the worst negative sample it gives +1.128 mm. This comparison is diagnostic only. Do not constrain player direction or offset the rig.

| Sample | ms | Crosswind key | Yaw | Min sole mm |
|---|---:|---:|---:|---:|
| 75 | 466.667 | 29.333 | −336.0° | −1.608 |
| 76 | 468.333 | 29.467 | −337.2° | −1.578 |
| 77 | 470.000 | 29.600 | −338.4° | −1.336 |
| 78 | 471.667 | 29.733 | −339.6° | −0.857 |
| 79 | 473.333 | 29.867 | −340.8° | −0.037 |

At sample 75 the stride phase is 0.930213, speed 0.355208 m/s, cast weight 0.019676 and toe clearance −0.810 mm. See `Gallery/Stop-InitialSweeps.png` and the retained vertex blocks. Sample 74 was +1.482 mm and sample 80 was +2.485 mm. Keep the zero threshold. The separate `DiagonalStop_ComparePhaseAndMask` test compares the fixed seek with 32 initial phases using actual view advancement, each with and without cast weight. Any change to the approved gait needs a new decision.

The paired view test advances PlayerView, DervishAnimatorView and the Animator from each of 32 initial stride phases. All 2,013 paired sole samples in `stop.csv` are identical with the cast enabled and disabled, including 61 fixed-clock pairs. Nine starts fail, at indices 0, 3, 4, 14, 15, 16, 23, 30 and 31. See `phase-minima.csv`, `stop-failures.csv` and `Gallery/Phase.png`. The worst left heel is −2.058847 mm at start 3/32, 463.333 ms, authored frame 29.067, stride 0.936634, −333.6°, 0.497291 m/s and weight 0.037657. At start 2/32, every other input held fixed, the same instant clears by 2.732403 mm and the entire sampled stop clears by at least 0.687776 mm. This comparison isolates phase sensitivity. It does not justify resetting the stride. The detailed repeat had the same failing samples, with less than 0.000083 mm difference. The separate PlayMode run also found floor penetration during directional changes. The worst right heel was −0.847628 mm at sample 639, run time 7.353307 s, Twin B frame 23.799635, stride 8.547251, facing 180°, 1.205556 m/s. These findings extend the earlier support grid. They do not alter its recorded result.

## PlayMode and EditMode results

Read `results.txt` for UTC submission times, starts and failures. Both Motion runs passed 15/15 including the two ground-specific CrosswindAndCover cases. Only Motion2 uses the corrected export. The timelines match byte for byte with 6,301 pose records and 72 wave releases each. The columns in order are test, event, time, pending deadline, release ID, source, stroke, direction X/Z, origin X/Z, half-width, damage, hit limit, speed, range, Flow, charges, contacts, strike weight, cast weight, cast phase and stride phase. Read wave fields on release rows only. `Gallery/Trace.png` plots the cast with a pending Right, cancellation, threshold change during draw and 20/s stress. At R1 the cast starts at 2.100000 s and releases both diagonals at 2.475009 s. Right follows at 2.575011 s. R2 and R3 raise measured damage from 15 to 20 in this fixture and the limit stays five. The central release at R3 has its own ID.

The focused EditMode run passed 254 of 256 with zero skipped or inconclusive. The two failures are `Soulvail.Tests.Game.Adapters.DervishUnlockTests.ProfileV5_ReloadPreservesExistingFieldsAndDervishOwnership(False)` and the same test with `True`. Both report a profile replacement error through ProfileStore.cs line 115. False also failed in Sixteen. True changed from passing in Sixteen. Both passed in DA04. The player profile and persistence code remain untouched. `Focus-Sixteen-cases.csv` and `Focus-DA04-cases.csv` compare the selected names, labels and results only. The first Probe passed 35/36. Its failed binding assertion subsequently passed in Focus.

Before and HudBefore each passed 2/2 on D13. The full-frame HUD control is in HudBefore. Before holds the native timeline and 24 heading samples per release. The camera uses 57° pitch, 16 m distance and 60° short FOV. Full 1280 × 720, 1920 × 1080 and 2340 × 1080 captures are separate. The original D13 release samples cover 26.31% mean and 38.92% peak of the one-metre warning in Jungle and 26.60% and 38.99% in The Sunscar. These are control values only. Compare the staged release samples separately with DA05's moving reference of about 36% mean and 44.13% peak. The warning fixture evaluates skin and props, waits two render frames and measures against the same bare ground and warning. It uses a 12-level RGB difference threshold. The combined Blender preview simulates masked transitions on the two native rigs and orbits both cameras. It cannot verify HUD, effects or wave contacts.

The final Closeout run passed 17/17, adding the four-charge last B and explicit destruction during a cast to the earlier 15. The surviving Animator retains sentinel weights after StageCleared, showing the destroyed view detached its handler. Clear on a live view resets the layers. Focus62 passed 62/62, Retest 256/256 and Persistence 54/54. The latter covers the new full-suite failure and both profile cases. Live passed 2/2 for Core pose behaviour and the four-charge wrapper. The offline geometry check still fails on the 10 sole samples. Probe passed 36/37. Its only failure, `DA06MotionTests.DiagonalStop_ComparePhaseAndMask`, failed again in StopDetail with the unchanged zero-floor assertion.

Full EditMode ran 8,829 cases with 8,715 passed, 19 failed, 1 inconclusive and 94 skipped. Eighteen failures were shared with both earlier suites. The new `AxeMasterResumeTests.BaseOnly_ContinueKeepsBaseAndReopensSelection` expected stage 2 and loaded 1. Its log reports a failed file replacement while saving stage 2. The previously failing profile False case passed. The two additional skipped cases are opt-in sweep and stop exports. The renamed DA06 class replaces DA05's support and locomotion tests. `Final-DA04-cases.csv` and `Final-Sixteen-cases.csv` compare full names, results and labels. All failure names and messages are in `results.txt`. A standalone Mono reproduction using the unchanged Rename function and synthetic JSON failed 15 of 500 times with the same error. The OS cause is unconfirmed. No save behaviour or test threshold was changed.

## Camera review

After passed 2/2. All 810 corresponding frame records match D13 in position, facing, speed, FOV, layer weights, wave count, contacts, Flow and charges. The largest elapsed-time difference was 0.71 microseconds. The intended locomotion change produces up to 0.059631 normalized stride difference. Both maps finish the sampled timeline at 17 waves and 15 contacts. In `After/frames.csv` the fields are file, render frame, elapsed seconds, X, Z, yaw, speed, stride, waves, contacts, Flow, charges, strike weight, cast weight and vertical FOV. The full images at ticks 420, 480 and 540 show charges 2, 2 and 1. Camera clips are native crops at 25 fps with 4× slow playback available. The first moving cast delays a pending draw. The second uses a one-sided cover query. The target moves right, behind and ahead. The X follows the real paths. No effects were edited.

| Ground | DA05 motion mean / peak | DA06 releases mean / peak | DA06 rear mean | DA06 side means 90° / 270° |
|---|---:|---:|---:|---:|
| Jungle | 36.07 / 43.88% | 37.17 / 54.04% | 34.30% | 39.66 / 33.03% |
| The Sunscar | 36.17 / 44.13% | 37.35 / 54.50% | 34.47% | 39.82 / 33.26% |

DA05 samples moving locomotion. DA06 samples 144 release poses per ground. The comparison measures visibility risk across different pose sets. Twin A at 180° covers the largest area. In The Sunscar, Twin B at that same angle covers 39.02% and Crosswind 36.46%. The largest rim loss is 44.81% during Left Slash. The inward A and lifted Opening are crowded from the rear, with one fan partly hidden by hair. The outward B reads distinctly wider. Face and two blades read best from the front. `Gallery/Warning-jungle.png` and `Gallery/Warning-sunscar.png` retain the side and rear tradeoff. Treat the increased peak as an owner review item. No camera, warning or scale change was made.

DA07 must preserve the six IDs and timing and use this candidate only after approval. Recheck Glide with strikes and cast, Finale and spin after the final charged Twin, barrier overflow, additive flinch, lethal interruption, held death pose, both grips and lower support through each blend. DA08 owns full effects and promotion. No variant, portrait or live integration belongs to this review.

## Scope and recovery

The final protected snapshot matched all 9,013 recorded hashes. The 16 lane differences are listed in `staged-diff.txt`. They cover the staged body, fan, texture, prefab, take file and meta, controller, three adapted tests and three added fixtures with metadata. The disposable copy's TimeManager format conversion and Ranger bounds reserialization are recorded in the two .diff files and restored from the verified originals. The project saves and original working assets were never packaged. The six-file C# whitespace gate, Git whitespace check and LFS check succeeded.

The first import was interrupted at low disk space. Automatic approval review rejected recursive removal of the generated disposable PackageCache. No previous cache or build was cleaned. A separate import succeeded. The three later ILPP stalls are recorded in Stalled, StalledRetry and StalledThird. Compilation resumed after the owner restarted Windows. The hung compiler helpers were stopped after wait-chain inspection. The batch exit reporting script compilation failure after those stops is distinct from a C# diagnostic. The lane was left unlocked. InitialLive records a failed CPU vertex read in PlayMode. The correction takes the rigid vertices from the verified B.fan import and the live fan transforms, without enabling asset readback. WorldSpace records false grip deviations under accumulated gravity in the empty test scene. The revised fixture temporarily rebases the player for baking only, restoring its position before the next tick. The two 980-row sample logs and the two event traces are byte identical. The final PlayMode test changes are confined to the fixture. The audited importer, FBX and controller never changed after the two final imports.

## Reproduction

Use a fresh checkout of main with this tooling and the original approved ignored inputs. Start at the repository root with an empty `Builds/DA06` directory. Preserve the existing review separately. Do not direct a legacy generator at the project. Python needs NumPy and Pillow. Use the existing .NET SDK, Blender 4.1 and Unity 6000.3.23f1. Leave space for a complete Unity import, captures and compressed streams. The static check also uses the existing project's Library/Bee response files. Never run two Editors in the same lane. Check the save shelter and let each process exit before continuing.

```powershell
Get-PSDrive C
$env:PYTHONHASHSEED = '0'
function Invoke-DervishStudy {
    param([string]$ScriptName)
    & 'C:/Program Files/Blender Foundation/Blender 4.1/blender.exe' -b --factory-startup --python-exit-code 1 -P "Tools/DA06/$ScriptName.py" -- @args
    if ($LASTEXITCODE) { throw $ScriptName }
}
python -B Tools/DA06/stage.py prepare
Invoke-DervishStudy actions A
Invoke-DervishStudy actions B
Invoke-DervishStudy roundtrip
Invoke-DervishStudy actions Study
Invoke-DervishStudy transitions
python -B Tools/DA06/geometry.py Study
python -B Tools/DA06/geometry.py Transitions
Invoke-DervishStudy studio DA06
Invoke-DervishStudy studio D13
Invoke-DervishStudy combo DA06
Invoke-DervishStudy combo D13
python -B Tools/DA06/gallery.py
python -B Tools/DA06/film.py
python -B Tools/DA06/study.py
python -B Tools/DA06/compile.py
python -B Tools/DA06/stage.py install D13
python -B Tools/DA06/stage.py PlayMode Before DA06PlayTests
python -B Tools/DA06/stage.py PlayMode HudBefore DA06PlayTests
python -B Tools/DA06/control.py
python -B Tools/DA06/stage.py install Control
python -B Tools/DA06/stage.py audit Control
python -B Tools/DA06/stage.py install A
python -B Tools/DA06/stage.py audit A
python -B Tools/DA06/stage.py install B
python -B Tools/DA06/stage.py audit B
python -B Tools/DA06/stage.py EditMode Focus Dervish Crescent Crosswind LocalJsonSaveStoreTests CharacterPreviewTests AxeMasterRewardTests
python -B Tools/DA06/stage.py PlayMode Motion2 SteeringAndPointBlankReversals LateContact_Replaces LostTarget_Lowers PauseAndClear_Freeze CrosswindWithoutTarget_Unwinds MovingCast_Restores ThresholdDuringDraw_Charges CrosswindAndCover
python -B Tools/DA06/trace.py
python -B Tools/DA06/stage.py PlayMode Live LiveSweep
python -B Tools/DA06/evidence.py Live
python -B Tools/DA06/stage.py EditMode Probe DA06MotionTests DervishAnimatorTests DervishBodyTests
python -B Tools/DA06/evidence.py Unity
python -B Tools/DA06/stops.py Unity
python -B Tools/DA06/phase.py
python -B Tools/DA06/stage.py PlayMode After DA06PlayTests
python -B Tools/DA06/playback.py Before After
python -B Tools/DA06/stage.py EditMode Focus62 DervishBodyTests DervishAllocationTests CharacterPreviewTests LocalJsonSaveStoreTests AxeMasterRewardTests
python -B Tools/DA06/stage.py EditMode Final
python -B Tools/DA06/stage.py EditMode Retest Dervish Crescent Crosswind LocalJsonSaveStoreTests CharacterPreviewTests AxeMasterRewardTests
python -B Tools/DA06/stage.py EditMode StopDetail DiagonalStop_ComparePhaseAndMask
python -B Tools/DA06/geometry.py Stops
python -B Tools/DA06/measurements.py Stops
Invoke-DervishStudy contacts
python -B Tools/DA06/contact_sheet.py
python -B Tools/DA06/coverage_review.py
python -B Tools/DA06/stage.py EditMode Persistence AxeMasterResumeTests DervishUnlockTests LocalJsonSaveStoreTests
python -B Tools/DA06/stage.py PlayMode Closeout SteeringAndPointBlankReversals LateContact_Replaces LostTarget_Lowers PauseAndClear_Freeze CrosswindWithoutTarget_Unwinds MovingCast_Restores ThresholdDuringDraw_Charges CrosswindAndCover LiveSweep_FourChargesReturnToRight DestroyDuringCast
python -B Tools/DA06/verify.py identity > Builds/DA06/results.txt
python -B Tools/DA06/stage.py check
$project = 'Builds/DA06/Lane/Assets/_Project'
dotnet format whitespace --folder --verify-no-changes --include "$project/Editor/DA06Audit.cs" "$project/Tests/Game/Views/DA06MotionTests.cs" "$project/Tests/Game/Views/DervishAnimatorTests.cs" "$project/Tests/Game/Art/DervishBodyTests.cs" "$project/Tests/PlayMode/DervishMotionTests.cs" "$project/Tests/PlayMode/DA06PlayTests.cs"
git diff --check
git lfs fsck HEAD
python -B Tools/DA06/package.py
```

Inspect failures before proceeding. The strict offline checker writes the issue and extrema tables before raising on a negative sole. Probe and Live own the opt-in exports. Tests skipped outside their labelled export runs cannot establish a pass. The current capture fixture enables the HUD for full images including a regenerated Before. The historical first control required HudBefore for that overlay. Historical failed studies, first imports, early runs and raw stop frames are preserved in the bundle and are not regenerated by the corrected build. The staging check records and restores only the isolated Ranger bounds and TimeManager serialization. The package includes the final Unity, Stops and Live vertex streams. It excludes the disposable project, player data and discarded raw controls. It decodes every media frame, checks index links and reads back each manifest member. Use `package.py --partial` for the clearly labelled incomplete bundle only.
