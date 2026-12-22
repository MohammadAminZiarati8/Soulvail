# DA09 integration, regression and performance

## Decision · 22 December 2026

**Recommend the integrated candidate for a DA10 owner playtest in the Editor, with the risks below visible.** DA09 evidence assembly is complete within the owner's reduced scope. The strict floor replay still fails, warning coverage needs a human judgment and the full suites remain red. Neither DA10 nor production of a specialization has begun. Acceptance belongs to the owner.

| Check | Disposition |
| --- | --- |
| V1–V2 · Identity and visibility | Studio and both maps captured. Moving Sunscar overlap peaks at 73.87% of the warning area and 65.78% of its rim. Recognition and readability remain open. |
| V3 · Import and binding | Repeat builds and imports agree. All 197 historical identities survive. Six masked unit-scale Flinch bindings remain. |
| V4–V5 · Geometry and gait | 22,663 poses and 512 support windows. Running thresholds met. Strict replay 5/6 with 69 inherited floor exceptions. |
| V6–V7 · Combat and Heroes | 384 scenarios agree on gameplay. Focused visual and motion 88/88. Minimum Heroes margin +21.505 px. |
| V8 · Play and Continue | 48/48 openings, both Glide trials and all moving lead comparisons agree. Assisted campaign 10/10. Original save hashes match. |
| V9 · NUnit | Focused EditMode 462/462. Both full EditMode attempts have 19 failures, with different file replacement errors. PlayMode retains 35 shared failures. |
| V10 · Cost | Allocation checks 4/4. Editor draws exceed the phone targets in motion. Workloads differ, GPU timing is unavailable and device budgets remain unverified. |

**Playable route.** Use Unity 6000.3.23f1 on main, open [Boot](../../Assets/_Project/Scenes/Boot.unity) and enter Play in landscape. Select the unlocked Dervish in Heroes and play Jungle or Sunscar. For an accelerated entry use the Menu's [Test start (dev)](../../Assets/_Project/Game/Presentation/TestStartPanel.cs) arrows, stage controls and Start. This route uses the local profile and can replace a checkpoint. Preserve any run you want to keep. Evidence comes from automated Editor tests including BootSmoke 6/6, TestStart 10/10, TestStartPanel 8/8 and the campaign's actual Test Start entries. No manual owner session or Android result is implied.

## Revision and isolation

The integrated DA08 base is main at `0b228f62870f5a52aea4c74131bdc0d981858ff3`. The control uses `faf6c4f9` game bytes. The committed diff across Assets, Packages and ProjectSettings has exactly the 16 replacements listed in the exchange. DA09 adds uncommitted assertions in DervishAllocationTests, DervishResumeTests, ResumeFlowTests and DervishVisualTests. They cover peak occupancy, wave height and reuse, restoration of the rig and controller, protected Glide windows, cold-start state and the Oathbound shield. No change to the live model, controllers, rates, effects, camera, saves or runtime.

Evidence paths below are relative to ignored `Builds/DA09/`. The tables and links assume the original repository layout. The review ZIP places that directory's evidence at its root and keeps repository paths for Docs, Tools, art and the four fixtures. The independent RGB companion requires only Python with NumPy and Pillow. The original capture deltas also require the DA08 archive.

| Input | SHA-256 |
| --- | --- |
| DA08-Complete.zip | `63a63cff83573b38f852241729e21c20960eb74ed9fc7e6af46d1ab5315b6968` |
| D13-backup.zip | `f6607eef2d76a6cdbef2666e257b32ac5a5e119e1d538c52f6d5502367b38e51` |
| DA08-final-staged.zip | `f71d92b32bb421238f78c140b159d864dcb25e43262cfdfa9f7cdb4667f7f326` |
| [Baseline](Dervish-Baseline.csv) | `856c28ce5f72ada7d657db870a9c9f5f3dd24223ecd5877cba522a54646f4ae4` |

`verified.json` covers the 18,150 checksummed members, 12,500 indexed frames and previous Results ledger. The two payloads, integration.json and rollback-final.json agree. `payload.json` compares 32 before and after paths with both Git blobs. Five LFS pointers resolve to matching object digests and sizes. The other 27 match exactly, with no line-ending differences. Sixteen dependencies and metadata files are identical. The checkout contains the binary objects. No previous exchange or rollback was executed.

Only C was available, initially 2,333,319,168 free bytes. `space.csv` records GetDiskSpaceInformationW counters and the smaller of caller-available space and filesystem free space. The isolated Project has independent Assets, settings, package manifests, source, import artifacts and test output. Large immutable package payloads and Blender source GLBs use hard links to save space. All imported game files are copies. No DA08 lane writes. The project was closed in the live Editor. Unity 6000.3.23f1 (09d2ecc7fb28), Windows batch, separate process temporary directories, graphics enabled. Each job has a JSON file with UTC submission, exact arguments and opt-in variables, its log and NUnit XML where applicable. Ordinary suites exclude exporters and capture variables. SaveShelter parks the two live files, marks absence and recovers interrupted sessions before the next sheltered run. The job driver stops if shelter cleanup or the save hashes disagree.

## Execution record and reproduction

[commands.csv](../../Builds/DA09/Results/commands.csv) records the 53 Unity submissions in time order, reconstructed from the saved argument arrays and environment overrides. All 42 NUnit logs agree with their respective XML outcomes. The JSON files preserve the original paths. The two early D13 profile and crowd pilots, the rejected import label and the interrupted Android job remain in the record. The final reporting pass read existing outputs only. It launched no game, export, sweep, profiler or build.

### Historical setup for an independent reproduction

These are reproduction instructions, not a shell transcript. Start at the repository root on Windows with Python 3.13, NumPy and Pillow, assertions enabled and an empty DA09 destination. Keep the DA04, DA06, DA07 and DA08 inputs at their original paths. Do not initialize over the retained evidence. Preserve the initial copy of the four original test files until the control has finished.

Use the [drivers](../../Tools/DA09/) in an otherwise clean copy of this exact HEAD with the owner inputs, the existing UPM cache and the pinned DA04, DA07 and DA08 evidence. Resolve LFS before starting. Keep the four test files at HEAD through the control copy, then apply the four test files from the DA09 review package to the source before `switch`. Run serially. No other Soulvail process should be using the same profile. The Editor binary receives `-batchmode -forgetProjectPath -projectPath <absolute Project> -logFile <job.log>`, then either `-runTests -testPlatform <mode> -testResults <job.xml>` with the optional `-testFilter` in the matching JSON or `-executeMethod <method> -quit`. Blender drivers set `PYTHONHASHSEED=0` and use `--background --factory-startup --python-exit-code 1`. The console commands below reproduce the final comparison without replaying failed tool attempts or pilots.

```powershell
python -B Tools/DA09/lane.py init
python -B Tools/DA09/lane.py verify
python -B Tools/DA09/lane.py cache
python -B Tools/DA09/builds.py
python -B Tools/DA09/rig_builds.py
python -B Tools/DA09/jobs.py D13 Edit Play
python -B Tools/DA09/compact.py
python -B Tools/DA09/jobs.py D13 Focus
python -B Tools/DA09/lane.py D13SaveAgain EditMode LocalJsonSaveStoreTests.Store_SaveReplaces
python -B Tools/DA09/lane.py D13BondAgain PlayMode SoulBondCampaignTests.MountedDamageAndInterruption
python -B Tools/DA09/jobs.py D13 Store Resume
python -B Tools/DA09/sequence.py control repeat
# Apply the four test files here if they were held out until now.
python -B Tools/DA09/sequence.py switch ordinary candidate captures focus geometry
python -B Tools/DA09/phases.py
python -B Tools/DA09/repeat.py
python -B Tools/DA09/lane.py DA09SaveAfter EditMode LocalJsonSaveStoreTests.Store_SaveReplaces
python -B Tools/DA09/lane.py DA09Persistence EditMode 'LocalJsonSaveStoreTests;AxeMasterRewardTests'
python -B Tools/DA09/lane.py DA09ClaimAfter EditMode LocalJsonSaveStoreTests.Store_RoundTripsClaimed
python -B Tools/DA09/mesh.py
python -B Tools/DA09/contact.py
python -B Tools/DA09/audit.py views review
python -B Tools/DA09/media.py studio lineup warning scenes movies
python -B Tools/DA09/frames.py EffectsCleanDA09 mode.sunscar-ground-1280-fullrun16.png
python -B Tools/DA09/frames.py EffectsCleanDA09 mode.sunscar-ground-2340-fullrun16.png
python -B Tools/DA09/rgb.py write
```

The additional capture-free DA09 repeat is documented by `DA09ProfileRepeat.json`, its XML and log, and `DA09DenseRepeat.cs.txt` (identical to `DA09Dense.cs.txt`). There is no corresponding repeat crowd submission. No fixed-arrival pair ran. The retained `paired.py` is unused. The reporting commands below work with the completed profiles alone.

### Offline reporting and integrity

Run on the original layout. `results.py` and `timed.py` regenerate derived tables. The prior CSVs are archived in `Results/Previous/`. Integrity writes its first snapshots once and compares them thereafter. Packaging is create-only and performs a full readback before publishing its record and checksum. Use the last command alone to recheck the finished package with both archives present.

```powershell
python -B Tools/DA09/results.py
python -B Tools/DA09/timed.py
git status --short --untracked-files=all
git diff --stat -- Assets Docs/plan/Dervish-Implementation.md
git diff --check
git lfs fsck --objects --dry-run HEAD
$cs = git diff --name-only -- Assets
dotnet format whitespace --folder --verify-no-changes --include $cs --verbosity diagnostic
python -B Tools/DA09/integrity.py
python -B Tools/DA09/package.py write
python -B Tools/DA09/package.py
```

The private harness is derived from the verified `IntegratedHarness.zip` by [jobs.py](../../Tools/DA09/jobs.py). Separate labels select 22 or 30 clips. The portrait bake compares pixels in memory and rejects any byte change. Review helpers are disabled with a compilation guard and the menu fixture restored before ordinary runs. No change to production assemblies. `transients.csv` lists recognized test writes to the private TimeManager and Ranger prefab, restored from the unchanged checkout between jobs. The initial D13 reimport used an unrecognized label and demanded 30 clips. Its log and stale lock are retained. The corrected repeated import used the control contract of 22. During preparation a file permission error copying read-only GLBs was handled in the private copy. No prior output was removed.

Lossless frame storage uses the verified DA08 RGB frame map as a dictionary. Each new PNG is decoded, its RGB difference compressed when nonzero, then reconstructed and compared pixel by pixel before releasing the temporary encoding. `pixels.csv` keeps the original PNG digest and decoded digest. For example, `python -B Tools/DA09/frames.py EffectsCleanDA09 mode.sunscar-1920-t568.png` writes a new PNG with identical RGB. The standalone `FrameData.zip` instead carries its own lossless bases and SHA-256 manifest. All 5,376 packed frames were decoded and verified after writing. Its SHA-256 is `43b67325a06f1b17c1254286ec35592254134be4084c8e84bdd320a87c6a92bd`. Without any DA08 archive, use `python -B Tools/DA09/rgb.py Builds/DA09/FrameData.zip EffectsCleanDA09/mode.sunscar-1920-t568.png` in a directory with no conflicting file, or omit the frame argument to verify the whole set. The additional 18 full frames per revision are directly in the main review archive. The galleries retain the original Unity JPEGs. Review WebPs are lossy playback copies.

## V1 · Studio

The [armed sheet](../../art/Dervish/Review/DA09-armed.png) compares the production Ranger and Beastmaster with D13 and DA09 at 0°, 40°, 90°, 180° and 270°. Same orthographic setup, light and common floor. `Review/bare.png`, `armed-silhouette.png` and `bare-silhouette.png` separate costume and weapon shapes. Both complete studio sets, bounds and vertex exports reproduced their respective archived bytes. Against the [approved costume](../../art/Dervish/Concept/DA02-Dervish-Armed.png), the pale band, asymmetric ivory wrap, brow, two wine ribbons, high ponytail and open fan spokes survive. In rear views the ponytail hides much of the upper back. The two fans become narrow edge-on. Recognition and feel remain owner decisions.

| At Run scale | Skin height m | Head-bone width m | Head width / height of skin | Skin projection at 1080p, px |
| --- | ---: | ---: | ---: | ---: |
| Ranger | 1.483 | 0.718 | 48.4% | 46.7 × 72.2 |
| Beastmaster | 1.574 | 0.732 | 46.5% | 46.9 × 70.7 |
| D13 | 2.075 | 0.257 | 12.4% | 76.1 × 98.8 |
| DA09 | 2.022 | 0.741 | 36.7% | 95.2 × 113.0 |

These are geometric projections from the studio pose before occlusion. `Results/projection.csv` includes the skin, head and feet, with DA04 labels for individual surfaces. DA09 skin at 720p is 63.5 × 75.4 px. Cheeks span 25.9 / 38.9 px, one eye 2.46 / 3.69 px and brow 6.08 / 9.12 px at 720p / 1080p. Boots cover 0.496 × 0.331 m in X/Z. Armed front bounds including the fans are 2.123 × 2.022 × 1.172 m. The head width is close to Beastmaster while the full moving figure occupies more ground.

## V2 · Run and warning readability

[Three heroes](../../art/Dervish/Review/DA09-Lineup.png) on actual Jungle and Sunscar terrain, frog 3.2 m ahead, shared 57° pitch, 16 m distance and 60° short FOV. Each `EffectsLine*` has 216 clocked images including 24 headings at 15° intervals, Dervish phase k/24 and four full headings at 1280 × 720, 1920 × 1080 and 2340 × 1080. All measured lineup clocks and poses agree. Each `EffectsClean*` has 2,088 indexed captures and 402 additional images (350 studio, 48 controls and four other views). See `frames.csv`, `hashes.csv`, `pixels.csv` and `Results/review.txt`. The sequence flag alone is insufficient for 1080p. Explicit render targets and manual sampling with refresh of the skinned and rigid meshes avoid stale poses. Bare sand at t496 and t500 is uniform in the former floating-fan region. Action clocks differ at most 0.0000007 s. Base locomotion phase differs up to 0.059631, expected with the different gait. Other common trace fields agree.

**Warning risk remains open.** Measurements use the same 208 × 192 region at 1080p, changed if any RGB channel differs by more than 12. Ground vs warning defines the area, with red minus green above 125 for its rim. Full vs warning gives the changed subset, model vs warning isolates the body and gear, full vs model isolates effects. Added means effect changes on previously unchanged pixels. These measures overlap. They measure changed pixels, not the probability of missing a warning. Independently recomputed all retained four-pass controls (16 per revision), matching the live counts exactly. Each place has 144 held samples (six gestures × 24 headings) and 653 moving samples. Sixteen late fall records per build have no warning mask and are excluded from ratios.

| Protocol | Map | D13 area mean / peak % | DA09 area mean / peak % | D13 rim mean / peak % | DA09 rim mean / peak % |
| --- | --- | ---: | ---: | ---: | ---: |
| Held | Jungle | 26.31 / 38.92 | 37.17 / 54.04 | 14.40 / 37.64 | 25.32 / 44.81 |
| Held | Sunscar | 26.60 / 38.99 | 37.35 / 54.50 | 14.40 / 37.64 | 25.32 / 44.81 |
| Moving | Jungle | 30.27 / 75.84 | 39.23 / 71.79 | 17.76 / 52.87 | 27.34 / 65.60 |
| Moving | Sunscar | 31.45 / 76.52 | 40.16 / 73.87 | 17.85 / 52.87 | 27.41 / 65.78 |

| Moving effects only | D13 area mean / peak % | DA09 area mean / peak % | D13 rim mean / peak % | DA09 rim mean / peak % |
| --- | ---: | ---: | ---: | ---: |
| Jungle | 4.40 / 46.41 | 3.44 / 41.52 | 3.50 / 39.91 | 2.94 / 35.28 |
| Sunscar | 4.47 / 48.16 | 3.50 / 41.92 | 3.52 / 40.18 | 2.95 / 35.32 |

The [Sunscar peaks](../../art/Dervish/Review/DA09-Warning.png) reproduce DA07 and DA08 to two decimals. Moving area peaks during grounded run16, with the body and gear alone changing 65.72%. Rim peaks at t500 as the crescent crosses the lower edge. Added Sunscar area averages 2.34% and peaks at 38.70% at t496. Added rim averages 2.73% and peaks at 34.88%. D13 moving area and rim peak at t568. See `Review/{D13,DA09}-sunscar-{fullrun16,full496,full500,full568}.png`. Held area peaks at Twin A heading 12 and rim at Left heading 9 on DA09. Mean held Sunscar footprint grew from 111.0 × 105.8 to 112.3 × 108.4 changed pixels in width and height. DA09 vs integrated DA08 differs on 85 of 1,322 moving records by up to three pixels in a count. Versus corrected DA07 it differs on 93 by up to five. D13 vs the corrected control differs on 97 by up to four. Denominators unchanged throughout. See `Results/{held,moving,warnings}.csv` and the three `*-minus-*.csv` files.

The [boss sheet](../../art/Dervish/Review/DA09-Bosses.png) and [dense scene](../../art/Dervish/Review/DA09-Crowd.png) show different risks. The same Jungle emergence and shared rocks can obscure the hero. The Feather Rain rim and King's rectangular lunge remain visible in the selected frames. The small inner rings compete with white slashes and dark hair under load. Review without relying on sound. The sandstorm fixture checks its particle system and ≥13 m exclusion radius. Each revision has 140 D10 and 224 event JPEGs in `EffectsClean*Gallery` and `EffectsRanks*Gallery`, including Matriarch air and landing, lunge travel, spin, outbound and returning scepter. Both resolutions and event keys match. Independent particle clocks prevent pixel-exact boss comparison. No warning, scene, costume or scale adjustment.

## V3 · Rebuilds

Two Blender 4.1 factory motion exports with PYTHONHASHSEED=0 matched A_Dervish.fbx `0eb64f9124abab97686f23081a66287eece5bd6a421b90e265a7f4dd3ff976a6` and the decoded 30-take source and FBX digests. Both independent rig builds reproduced the body, fan and swatches in the checkout. See `Rebuilt/`, `Rig/`, Build and Rig logs.

`D13`, `D13Repeat`, `First` and `Second` reproduce the five respective reference exports (.body, .fan, .bones, .ids and .txt) byte for byte. `Results/identities.csv` shows 356 → 372 identities, 347 common including all 197 historical D04 entries. The nine disappearing identities are generated preview clips. The 25 additions are those nine reassigned previews, eight new bearings and their eight previews. No missing referenced local ID. All 16 dependencies are common. The seven layers keep Base, Upper Body, Wind Glide, Fan Strikes, Crosswind, Flinch and Death with the three existing masks. The 40-transform bind order is stable. Keys on all 22 → 30 clips were inventoried. Six additional Flinch local-scale bindings on Fronttab1 and its child Fronttab2 (XYZ) remain masked out and unit within 1e−5. This DA06 binding inventory exception is separate from floor clearance. Preserve it until separately authorized to remove the redundant curves and repeat the import and pose checks.

| Unity mesh | D13 split vertices | DA09 split vertices | D13 triangles | DA09 triangles |
| --- | ---: | ---: | ---: | ---: |
| Body | 17,197 | 9,786 | 8,210 | 8,956 |
| Each fan | 1,670 | 1,644 | 834 | 1,006 |
| Armed, two props | 20,537 | 13,074 | 9,878 | 10,968 |

One material slot per renderer, 40 binds and at most two influences per body vertex. DA09 has 4,602 unique body positions and 543 per fan before counting split duplicates. All indices in range, no zero-area faces, finite positions and UVs, maximum normal length error below 2e−7, zero weight-sum error. UV range 0.0625–0.9375. See `Results/mesh.csv`, `Results/dependencies.csv`, `inventory.json` and the DervishBody and Animator suites. The two props retain their socket pivots. The extra 1,090 visible triangles and 7,463 fewer split vertices have different costs. Neither alone predicts frame time.

## V4–V5 · Baked surfaces, floor and support

The fresh AlwaysAnimate sweeps bake in rig space with the same hand transforms. Motion and masked sweeps use ≥100 Hz, 120 Hz for fast gestures, with additional nearby samples. The digest sink avoids duplicating the full arrays. The SHA-256 of every new binary pose stream and its sample list matched the pinned DA07 measurements and integrated DA08 replay. Only then did the .NET triangle kernels consume the byte-identical arrays from the verified DA07 archive inputs. `verified-replay.json`, `ReplayIntegrated/`, `LiveIntegrated/`, `Geometry/matched.csv` and `Results/minima.csv` record the exact inputs, counts, worst time and surface for 155 pairs per set. Every clearance table and every individual floor exception reproduced its DA08 bytes.

| Stream | Samples | Worst sole mm | Scope |
| --- | ---: | ---: | --- |
| Ground | 7,563 | +0.852 | Gait grid and transitions |
| MotionBake | 6,060 | +1.036 | Full motion |
| Fine | 1,463 | +1.036 | Local refinement |
| Unity | 4,645 | −1.608 | Fixed masked seeks |
| Stops | 1,952 | −2.059 | Phase and cast comparison |
| Live | 980 | −0.848 | Core-driven sweeps |

**22,663 sampled poses.** Broad bounds followed by triangle and edge checks against named head, hair, cloth, hands, torso, arm bands, legs, boots and both rigid fans. Intended finger/handle and joined clothing contacts remain. Nearest left blade to left arm 69.686 mm during Death at 1.511333 s. Right blade to hip sundial 17.471 mm in Crosswind at 0.195417 s. Right blade to lower ribbon 17.624 mm in Twin A. Left binding to torso 2.815 mm at 0.196 s. Cap to hand minimum 0.958 mm. No new separation or collision in the matched tables. The measurements cover the sampled surfaces and instants.

D13 passed its original eight bearings and the candidate all 16. The integrated grid also covers midpoints and 72 intervals per loop, 128 support headings, both feet, 3.10 and 3.41 m/s, idle, turns, reversal, reversed retreat, strafe and Glide. Four Base/Fast turn passes have 241 samples each. Track 0.16632 m, travel 1.71072 m per authored 0.6 s loop and 0.85536 m step. Across 512 support windows bracketing phases 0 and 0.5, maximum drift including travel was 2.817631 mm, below 6 mm. Running sole +0.851714 mm, boot triangle gap 8.054922 mm (Base9 frame 26). This reproduces the approved DA05 gait. The D13 reference was +1.43 mm and 118.9 mm respectively. See `ReplayIntegrated/Probe-support.csv` and `Geometry/Ground.csv`.

**Strict floor gate failed.** `ReplayIntegrated.xml` passed 5/6. `DiagonalStop_ComparePhaseAndMask` still requires ≥0. Both live sweeps passed. `negative.csv` lists all 69 offending instants and surfaces. The final column retains the archived kernel's DA08 header for byte comparison. Every value in that column was recomputed. Fixed Crosswind-3 left heel reached −1.608 mm at 466.667 ms (five negative poses). Stops include 54 negatives and 9/32 start phases with and without cast, worst Stop-3 left heel at 463.333 ms and −2.059 mm. Live includes ten negatives, worst Twin Slash B right heel at 7.353307 s and −0.848 mm. `Review/Floor.png` projects these three bakes from the side and at Run pitch, plus a magnified floor section. The offset is small but measurable. DA06/DA07 transition work owns any correction. Check the deceleration blend at those phases before considering a local foot adjustment. No tolerance, contract or motion change without owner approval.

## V6 · Actions and pools

The Jungle stage 24 fixture uses seed 17, three fixed frogs, each of three branches and all together, tiers 1–3, Manual and Auto, 1.4 / 1.6 / 2 / 20 attacks per second and 5 / 10 / 25 / 50 ms steps. The driver casts at 0.2 s in Manual when learned, requests Glide at 0.4 s, reverses every 0.25 s and changes cadence at 2.5 s. All 384 cases terminate with empty pools. `EffectsRanks*-ranks.csv` and `Ranks-EffectsRanksDA09.json` contain 249,024 poses, 53,868 contacts, 19,360 releases, 19,044 starts, 192 casts and 192 cuts on each side. 4,128 starts share a timestamp with a release. Basic 13,762, Trance 5,150, Crosswind 384 plus 64 centres. Maximum 18/36 in this stress matrix. No difference in release ID, reach, half-width, damage, heading, contact, charge, shield, protection or view layer fields. Only phase differed, by at most 5.1e−8. Both fresh traces reproduce their archived revisions exactly, including DA07 for the integrated version.

Ordinary motion and visual tests cover late fifth contact, last Twin, target loss, turns, before/after release overrides, Glide interruptions, Flinch, death hold, pause, clearing and restart. `LiveIntegrated-timeline.csv` gives the two live sweeps. The instrumented single-case replay `DA09Phases.xml` measured Left, Twin and Right releases at 0.1199999, 0.5399995 and 0.9599991 during steerable Glide. Its private logging line was removed before other runs. The `EffectsClean*` gallery covers preparation, range fade, wall, impact, all Flow steps, Trance, Finale, fragments, formation, Barrier ripple, break, expiry, lethal fall, wisps and dust. 292 Barrier samples per build check the baked skin and both live fan transforms against the nominal 1.49 m sphere. DA09 minimum radial gaps are 298.04 / 253.94 / 249.67 mm for skin / left / right vs D13 360.48 / 111.60 / 126.77. This is an envelope test. Formation ribbons and impact stars have separate trajectories. No drop or overflow observed. `Review/Dance.webp`, `Warnings.webp`, `Defeat.webp` and their `-quarter` partners present synchronous native crops from both maps.

## V7 · Heroes and reversible looks

`MenuD13` and `MenuDA09` each passed 12 tests and reproduced 48 archived images. Locked/owned, English/Pseudo, three aspect ratios, grid, detail and four real quarter-turn drags. See `Review/Heroes.png`. Choice B remains limited to Dervish in Heroes, preview 0.66, 29.5° projection, up 34/1024, Run 0.87. The full breath sweep uses 193 frames × 72 yaws = 13,896 configurations per part. Body and both fans produce 41,688 rows per revision. Minimum D13 bottom −31.688 px. Minimum DA09 right 21.5050354 px at frame 48, yaw 5°, left fan. See `Baseline/margins.csv`, `Approved/margins.csv`, `Results/views.txt` and `Bake.log`. Portrait bake matched. Five unrelated portrait assets unchanged.

CharacterPreview 10, PortraitBaker 20, HeroesTab 24, RunEndPresenter 20 and PathLookView 10 passed. The reversible in-memory mesh and paint test preserves the bone array, root, controller, all seven layers, bounds and Pearl material, then restores the original skin. Both disable/reset variants passed. Existing Marksman, Skirmisher, Echo Archer, Packleader, Axe Master and Soul Bond controls remain in the full suites. No permanent alternate skin or specialization installed.

## V8 · Unassisted opening comparison

Jungle, seed 7, no Relics, 20 ms integration, identical steering and targets. Stop after 12 s or earlier death or clear. Stage 26 uses frogs and stage 30 Apex. Level 10 Dervish has all nine ranks. Exactly 32 D11–D13 shared and 16 D13 records selected by level, encounter, hero, movement and cast policy. All 48 keys and 816 fresh field pairs agree. All 784 populated historical fields agree. The 32 blank historical peak-wave cells were compared only between the fresh runs. No D11 or D12 row rewritten. See `Results/openings.csv` for every value and `Results/fields.csv` for each three-way comparison, including sources, misses, switches, casts and uptime.

With moving Auto, level 1 Dervish killed eight frogs in 12 s. At level 10 the ten frogs cleared in 9.40 s. Against Apex, level 10 moving Auto and Manual both dealt 354 damage and died at 10.86 s. The separate Glide rehearsals match exactly in `Results/glide.csv`. Level 1 survived 180 s at 35.52 HP with 3,158.80 dealt, 64.48 taken and 65/65 clean windows. Level 10 died at 108.62 s with 3,514.80 dealt, 127 taken and 38/38 clean windows. Crossing target lead stayed 18/18 at each rate and speed pair (1.4 and 12, 1.6 and 16, 2 and 16). The focus change during preparation also passed. See `Results/CrossingTargets_LeadAtRelease.csv` and `Results/TapDuringPreparation_UsesLiveReachAndLead.csv`.

| Level | Encounter | Hero | Motion | Cast | Seconds | Kills | Taken | Dealt | Hits/shots | Field differences |
| --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| L1 | Frogs | ranger | still | Auto | 12.00 | 2 | 0.00 | 336.52 | 13/13 | 0 |
| L1 | Frogs | ranger | moving | Auto | 12.00 | 0 | 0.00 | 0.00 | 0/0 | 0 |
| L1 | Frogs | beastmaster | still | Auto | 12.00 | 4 | 0.00 | 698.94 | 20/20 | 0 |
| L1 | Frogs | beastmaster | moving | Auto | 12.00 | 0 | 0.00 | 56.00 | 0/0 | 0 |
| L1 | Frogs | dervish | still | Auto | 12.00 | 8 | 0.00 | 781.50 | 16/17 | 0 |
| L1 | Frogs | dervish | moving | Auto | 12.00 | 8 | 0.00 | 781.50 | 16/17 | 0 |
| L1 | Apex | ranger | still | Auto | 5.70 | 0 | 90.00 | 78.00 | 6/6 | 0 |
| L1 | Apex | ranger | moving | Auto | 10.86 | 0 | 90.00 | 0.00 | 0/0 | 0 |
| L1 | Apex | beastmaster | still | Auto | 5.70 | 0 | 100.00 | 155.00 | 10/10 | 0 |
| L1 | Apex | beastmaster | moving | Auto | 10.86 | 0 | 100.00 | 70.00 | 0/0 | 0 |
| L1 | Apex | dervish | still | Auto | 5.70 | 0 | 100.00 | 100.00 | 8/8 | 0 |
| L1 | Apex | dervish | moving | Auto | 10.86 | 0 | 100.00 | 185.00 | 15/15 | 0 |
| L10 | Frogs | ranger | still | Auto | 11.98 | 10 | 0.00 | 900.00 | 14/14 | 0 |
| L10 | Frogs | ranger | still | Manual | 11.98 | 10 | 0.00 | 900.00 | 14/14 | 0 |
| L10 | Frogs | ranger | still | Held | 11.98 | 10 | 0.00 | 900.00 | 14/14 | 0 |
| L10 | Frogs | ranger | moving | Auto | 12.00 | 0 | 0.00 | 0.00 | 0/0 | 0 |
| L10 | Frogs | ranger | moving | Manual | 12.00 | 0 | 0.00 | 0.00 | 0/0 | 0 |
| L10 | Frogs | ranger | moving | Held | 12.00 | 0 | 0.00 | 0.00 | 0/0 | 0 |
| L10 | Frogs | beastmaster | still | Auto | 9.80 | 10 | 0.00 | 900.00 | 20/20 | 0 |
| L10 | Frogs | beastmaster | still | Manual | 9.80 | 10 | 0.00 | 900.00 | 20/20 | 0 |
| L10 | Frogs | beastmaster | still | Held | 9.78 | 10 | 0.00 | 900.00 | 20/20 | 0 |
| L10 | Frogs | beastmaster | moving | Auto | 12.00 | 0 | 0.00 | 74.48 | 0/0 | 0 |
| L10 | Frogs | beastmaster | moving | Manual | 12.00 | 0 | 0.00 | 74.48 | 0/0 | 0 |
| L10 | Frogs | beastmaster | moving | Held | 12.00 | 0 | 0.00 | 74.48 | 0/0 | 0 |
| L10 | Frogs | dervish | still | Auto | 12.00 | 9 | 0.00 | 898.50 | 15/16 | 0 |
| L10 | Frogs | dervish | still | Manual | 12.00 | 9 | 0.00 | 898.50 | 15/16 | 0 |
| L10 | Frogs | dervish | still | Held | 12.00 | 9 | 0.00 | 863.10 | 16/17 | 0 |
| L10 | Frogs | dervish | moving | Auto | 9.40 | 10 | 0.00 | 900.00 | 11/12 | 0 |
| L10 | Frogs | dervish | moving | Manual | 9.38 | 10 | 0.00 | 900.00 | 11/12 | 0 |
| L10 | Frogs | dervish | moving | Held | 12.00 | 8 | 0.00 | 826.20 | 16/17 | 0 |
| L10 | Apex | ranger | still | Auto | 5.70 | 0 | 114.30 | 138.06 | 6/7 | 0 |
| L10 | Apex | ranger | still | Manual | 5.70 | 0 | 114.30 | 138.06 | 6/7 | 0 |
| L10 | Apex | ranger | still | Held | 5.70 | 0 | 114.30 | 138.06 | 6/7 | 0 |
| L10 | Apex | ranger | moving | Auto | 10.86 | 0 | 114.30 | 0.00 | 0/0 | 0 |
| L10 | Apex | ranger | moving | Manual | 10.86 | 0 | 114.30 | 0.00 | 0/0 | 0 |
| L10 | Apex | ranger | moving | Held | 10.86 | 0 | 114.30 | 0.00 | 0/0 | 0 |
| L10 | Apex | beastmaster | still | Auto | 5.70 | 0 | 127.00 | 289.86 | 12/12 | 0 |
| L10 | Apex | beastmaster | still | Manual | 5.70 | 0 | 127.00 | 289.86 | 12/12 | 0 |
| L10 | Apex | beastmaster | still | Held | 5.70 | 0 | 127.00 | 280.55 | 12/12 | 0 |
| L10 | Apex | beastmaster | moving | Auto | 10.86 | 0 | 127.00 | 93.10 | 0/0 | 0 |
| L10 | Apex | beastmaster | moving | Manual | 10.86 | 0 | 127.00 | 93.10 | 0/0 | 0 |
| L10 | Apex | beastmaster | moving | Held | 10.86 | 0 | 127.00 | 93.10 | 0/0 | 0 |
| L10 | Apex | dervish | still | Auto | 5.70 | 0 | 127.00 | 177.00 | 7/8 | 0 |
| L10 | Apex | dervish | still | Manual | 5.70 | 0 | 127.00 | 177.00 | 7/8 | 0 |
| L10 | Apex | dervish | still | Held | 5.70 | 0 | 127.00 | 123.90 | 8/8 | 0 |
| L10 | Apex | dervish | moving | Auto | 10.86 | 0 | 127.00 | 354.00 | 14/14 | 0 |
| L10 | Apex | dervish | moving | Manual | 10.86 | 0 | 127.00 | 354.00 | 14/14 | 0 |
| L10 | Apex | dervish | moving | Held | 10.86 | 0 | 127.00 | 230.10 | 15/15 | 0 |

### V8 · Assisted routes and persistence

The full batch PlayMode XMLs show BootSmoke 6/6 and DervishCampaign 10/10 on both revisions. Boot to Menu, King unlock, Home, selected owned hero on both maps and direct Test Start are covered. Each assisted route starts at 1, buys three then all nine ranks, exercises every stage through 30, counts six boss gates and checks one victory and reward. The fixture accelerates time, grants external invulnerability and assists clearing. These clears say nothing about unassisted win rate.

`ClearAndCheckDisk` reads the persisted run before Continue. Both places cover interrupted 24 → 25 with three ranks, 25 → 26 live with all nine, level 30 and 29 points before purchases, 20 left, Quit and two Continues. Manual Crosswind is reconstructed with its checkpoint mode and the upgraded six-second cooldown. The partial tree retains eight seconds. Defeat and victory retire the checkpoint. Repeated starts at 30, 1 and 25 after Home reached combat. No repeat of the Sunscar stall in these cases. No specialization choice in a base run.

The cold restart test disposes Boot, reopens disk and checks profile v5 and run v8 before seeking a new scope. Mode, seed, selection, locale, settings, Shards, unlocks, completed maps, best stage, rank order, points, HP, XP and all five random streams are covered by the combined fixtures. The Oathbound regression retains a nine-point shield across repeats. Wind Barrier, Flow, Trance, Glide protection and airborne waves stay out of the restored snapshot. Interim stale Manual slots, missing rank parents and existing path and hero migrations are tested. No schema edit. This does not exercise OS suspension or process death.

## V9 · NUnit comparison

All dates in this table are 2026-12-22 UTC. Times below are truncated to seconds. `Results/runs.csv` records full submission stamps, fresh XML start and end, totals and exact filters for every job. `Results/nonpass.csv` lists every failed, inconclusive and skipped full case name, label and message, including first attempts. See `Results/fixtures.csv` and the complete named XML files. Deltas in `Results/{Edit,Focus,Play,Visual,Campaign}.csv` use the multiset of full name, result and label, preserving duplicates. Empty differences retain headers.

| Batch job | Submit → XML start | Total | Passed | Failed | Inconclusive | Skipped |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| D13 Edit | 19:22:18 → 19:24:30 | 8,818 | 8,708 | 18 | 1 | 91 |
| DA09 Edit first | 20:21:20 → 20:21:43 | 8,828 | 8,717 | 19 | 1 | 91 |
| DA09 Edit repeat | 21:10:38 → 21:10:50 | 8,828 | 8,717 | 19 | 1 | 91 |
| D13 Focus | 19:46:06 → 19:46:52 | 452 | 451 | 1 | 0 | 0 |
| DA09 Focus | 20:22:56 → 20:23:40 | 462 | 462 | 0 | 0 | 0 |
| D13 Play | 19:26:09 → 19:26:26 | 190 | 154 | 36 | 0 | 0 |
| DA09 Play | 20:24:56 → 20:25:09 | 239 | 204 | 35 | 0 | 0 |
| D13 Visual | 20:13:24 → 20:13:37 | 39 | 39 | 0 | 0 | 0 |
| DA09 Visual | 20:59:31 → 20:59:53 | 88 | 88 | 0 | 0 | 0 |
| D13 Campaign | 20:14:47 → 20:14:59 | 10 | 10 | 0 | 0 | 0 |
| DA09 Campaign | 21:02:07 → 21:02:20 | 10 | 10 | 0 | 0 | 0 |

**EditMode.** D13 reproduced all archived batch cases. DA08 added eight passing bearings, a stock pivot probe and a Heroes framing test, and renamed the passing stride fixture from DervishLength to StockLength. Persistent failures are LowerControlsArt 1, LocalisationSweep pseudo generation 1, HeroGrid 12 including 11 Error labels, Palette 2 and EnemyHealthBar 2. PlayerAnimatorView's clock test remains inconclusive. The [D13 report](Dervish-D13-Verification.md) records 17 failures in live EditMode. That different mode cannot clear a batch failure.

**Persistence is a separate open issue.** D13 Focus failed `LocalJsonSaveStoreTests.Store_SaveReplaces` with an IOException. D13SaveAgain passed 1/1. First DA09 Edit added exactly `AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock` with “Unable to remove the file to be replaced” saving the profile through PlaceWriter and ProfileStore. The same test and profile error occurred in the prior staged run. The [DA08 ledger](../../Tools/DA08/README.md) also recorded `Store_RoundTripsClaimed` failing on a second SaveRun. It passed in both full DA09 runs but failed in the later 39-case group. D13Store and DA09Store both passed 4/4, including that case and all AxeMasterRewardTests. Resume groups passed 53/53 each. Isolated DA09RewardAgain passed 1/1 and DA09FileAgain passed 2/2. Full DA09EditAgain again had 19 failures, this time with Axe Master passing and `Store_SaveReplaces` failing as in D13 Focus. DA09SaveAfter passed 1/1. DA09Persistence passed 38/39, failing `Store_RoundTripsClaimed`. DA09ClaimAfter passed 1/1. The two LocalJsonSaveStore cases each write twice in a unique temporary directory. Both failures are IOExceptions removing the destination in File.Replace. The shared replacement site is `LocalJsonSaveStore.cs` line 302. These paths are unchanged. Reproduce in the persistence task with diagnostics for temporary path, open handles and native replacement error before choosing a correction. No evidence that this is a Dervish serialization change. Do not mask errors or delete the previous good save.

**PlayMode.** All shared failures match across fresh batch runs except one D13 teardown. Both have 29 RangerSandbox setup failures resolving RangerAnimatorView, two AxeMasterPoolStress BootScope timeouts, one BeastmasterEntry Boot-to-Menu timeout and three RunBody unhandled Animator warnings. The candidate adds 46 passing DervishMotion and three passing Pearl tests. The 35 common names also agree with the historical live list, used only for context. D13's extra `SoulBondCampaignTests.MountedDamageAndInterruption("mode.sunscar","HUD",True)` received an unhandled Editor command error during teardown when I queried CLI status. The isolated group D13BondAgain passed 8/8. No further CLI status probes during jobs. Candidate SoulBondCampaign passed 16/16. Legacy Ranger sandbox and direct-body behavior remain unverified where setup failed.

Shared EditMode controls passed, including ProjectileSystem 27, SkillRunner 71, PathInstall 13, CampaignProgression 8, DervishUnlock 10, SaveMigration 25, RunRecorder 29, SavedRun 6, SaveWriter 19, ResumeFlow 27, RangerRunShot 10, RangerFlinchPose 1, PackleaderLook 5 and AxeMasterLook 7. HUD layout 31, Menu layout 5, Overlay layout 15, InputAdapter 7, FloatingStick 12, SkillArc 41, PausePresenter 25 and DervishLocalisation 15 passed. Focus, cast and Glide were exercised together by both campaign input variants. The shared pseudo-generation failure and real touch and cutout checks remain open.

**Cross-checks.** The 42 submissions include separate ordinary, focused, instrumented, capture, repeat and pilot runs. Do not sum them as unique tests. [EditAgain](../../Builds/DA09/Results/EditAgain.csv) compares the second full attempt with the control. [EditAttempts](../../Builds/DA09/Results/EditAttempts.csv) isolates the two changed outcomes between attempts. The original XMLs and logs stay separate. The [complete exception list](../../Builds/DA09/Results/nonpass.csv) includes the private strict replay failure.

| Windows replacement case | Failure retained | Other observations |
| --- | --- | --- |
| AxeMasterRewardTests · QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock | [DA09Edit](../../Builds/DA09/DA09Edit.xml) | [DA09RewardAgain](../../Builds/DA09/DA09RewardAgain.xml) 1/1 and full repeat passed this case |
| LocalJsonSaveStoreTests · Store_SaveReplaces | [D13Focus](../../Builds/DA09/D13Focus.xml) and [DA09EditAgain](../../Builds/DA09/DA09EditAgain.xml) | [D13SaveAgain](../../Builds/DA09/D13SaveAgain.xml) and [DA09SaveAfter](../../Builds/DA09/DA09SaveAfter.xml) each 1/1 |
| LocalJsonSaveStoreTests · Store_RoundTripsClaimed | [DA09Persistence](../../Builds/DA09/DA09Persistence.xml) 38/39 | [DA09ClaimAfter](../../Builds/DA09/DA09ClaimAfter.xml) 1/1 and both full attempts passed this case |

## V10 · Existing Editor measurements

**Scope.** The four [allocation cases](../../Assets/_Project/Tests/Core/Combat/DervishAllocationTests.cs) passed on both revisions. Each uses `AllocationAssert.None` over 4,096 warmed steps. The candidate asserts five active crescents at 1.4, 1.6 and 2/s and 16 at 20/s against a pool of 36. The separate rank matrix reached 18. Dense fixtures retained their pool references. These checks cover Core and reuse. Unity and the test harness still allocate.

**Method.** [D13](../../Builds/DA09/D13ProfileSingle.xml), [DA09](../../Builds/DA09/DA09Profile.xml) and [Repeat](../../Builds/DA09/DA09ProfileRepeat.xml) each passed three capture-free measurement cases. The earlier D13Profile and D13ProfileFixed pilots remain in the raw tables. D13ProfileSingle uses the same measurement code as DA09 apart from a namespace import. Crowd images come from separate capture jobs. PC URP, Direct3D 12, i7-13620H, RTX 3050 Laptop 6 GB, VSync off, 30 fps target, manual 1280 × 720 camera render, 60 warm-up and 180 measured frames per scene. Body hides both props, armed enables them, Glide enables the outline. Overlap holds a seeded Sunscar scene with two warnings, a Trance wave, Finale, cast and Barrier. Ticks advance one 10 ms snapshot per rendered frame in a paused Run with fixed enemy senses and an invulnerable player. The timer wraps Run.Tick only. Render measures the CPU call to Camera.Render. Main and wall include Editor scheduling and pacing.

**Workload check.** Enemy counts agree on all sampled frames. Flight counts differ as follows against D13. Entries show differing frames out of 180 and the largest absolute count difference. Even identical counts do not establish synchronized arrival or identical particle and simulation state. There is no paired timing result.

| Scene | DA09 frames / max | Repeat frames / max |
| --- | ---: | ---: |
| Body, armed, Glide and overlap40 each | 0 / 0 | 0 / 0 |
| overlap18 | 180 / 2 | 180 / 2 |
| ticks18 | 171 / 3 | 171 / 3 |
| overlap28 | 0 / 0 | 180 / 1 |
| ticks28 | 0 / 0 | 172 / 3 |
| ticks40 | 0 / 0 | 18 / 1 |

### Editor timing and memory

Pairs give median / p95 (sorted sample at zero-based index 171). GC, total used memory and physics queries give medians. A dash means no Core tick. The all-zero GPU stream is unavailable and remains in [raw samples](../../Builds/DA09/Results/frames.csv) only. No overdraw measurement was available. The stage 24 campaign samples also returned zero draws, batches, triangles and GPU time. Those counters cannot establish a rendering cost.

| Run | Scene | Core ms | Core max | Render call ms | Main ms | Wall ms | GC KiB | Used MiB | Queries |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| D13 | armed | — | — | 4.987 / 5.647 | 33.323 / 33.34 | 33.337 / 33.405 | 541.256 | 2131.703 | 1 |
| DA09 | armed | — | — | 4.831 / 5.31 | 33.324 / 33.336 | 33.332 / 33.387 | 561.136 | 2183.184 | 1 |
| Repeat | armed | — | — | 4.783 / 8.658 | 33.324 / 34.057 | 33.333 / 34.068 | 469.771 | 2056.136 | 1 |
| D13 | body | — | — | 4.741 / 5.253 | 33.324 / 33.343 | 33.332 / 33.398 | 601.264 | 2126.153 | 1 |
| DA09 | body | — | — | 4.672 / 5.099 | 33.325 / 33.335 | 33.334 / 33.373 | 624.577 | 2174.114 | 1 |
| Repeat | body | — | — | 4.934 / 7.875 | 33.325 / 33.354 | 33.333 / 33.452 | 549.178 | 2096.214 | 1 |
| D13 | glide | — | — | 5.045 / 5.434 | 33.324 / 33.339 | 33.332 / 33.408 | 544.064 | 2103.67 | 1 |
| DA09 | glide | — | — | 4.883 / 5.381 | 33.324 / 33.337 | 33.329 / 33.394 | 560.773 | 2155.823 | 1 |
| Repeat | glide | — | — | 5.018 / 8.106 | 33.325 / 34.251 | 33.339 / 34.413 | 373.304 | 2151.472 | 1 |
| D13 | overlap18 | — | — | 5.421 / 6.15 | 33.323 / 33.337 | 33.335 / 33.402 | 516.928 | 2074.549 | 1 |
| DA09 | overlap18 | — | — | 5.521 / 5.997 | 33.324 / 33.338 | 33.333 / 33.389 | 528.974 | 2120.228 | 1 |
| Repeat | overlap18 | — | — | 5.004 / 7.809 | 33.323 / 36.149 | 33.33 / 36.109 | 333.897 | 2075.716 | 1 |
| D13 | overlap28 | — | — | 5.784 / 6.622 | 33.323 / 33.359 | 33.334 / 33.447 | 492.051 | 2134.834 | 2 |
| DA09 | overlap28 | — | — | 5.517 / 5.984 | 33.324 / 33.335 | 33.332 / 33.382 | 521.383 | 2182.284 | 2 |
| Repeat | overlap28 | — | — | 6.594 / 10.11 | 33.325 / 33.399 | 33.327 / 33.623 | 176.92 | 2088.724 | 1 |
| D13 | overlap40 | — | — | 5.691 / 6.156 | 33.323 / 33.347 | 33.332 / 33.409 | 489.727 | 2144.37 | 1 |
| DA09 | overlap40 | — | — | 5.847 / 6.445 | 33.324 / 33.335 | 33.335 / 33.411 | 505.749 | 2192.243 | 1 |
| Repeat | overlap40 | — | — | 8.196 / 13.231 | 33.323 / 41.541 | 33.33 / 40.529 | 111.636 | 2055.521 | 2 |
| D13 | ticks18 | 0.323 / 0.73 | 1.836 | 5.525 / 6.066 | 33.324 / 33.339 | 33.332 / 33.413 | 474.885 | 2064.953 | 1 |
| DA09 | ticks18 | 0.105 / 0.639 | 1.711 | 5.57 / 6.421 | 33.324 / 33.342 | 33.335 / 33.413 | 481.69 | 2110.059 | 1 |
| Repeat | ticks18 | 0.12 / 0.901 | 2.729 | 4.425 / 7.481 | 33.324 / 33.485 | 33.329 / 33.654 | 304.961 | 2149.805 | 1 |
| D13 | ticks28 | 0.102 / 0.877 | 1.302 | 5.755 / 6.532 | 33.323 / 33.337 | 33.335 / 33.402 | 472.943 | 2093.855 | 2 |
| DA09 | ticks28 | 0.103 / 0.826 | 1.178 | 5.658 / 6.062 | 33.324 / 33.336 | 33.334 / 33.393 | 491.455 | 2141.656 | 2 |
| Repeat | ticks28 | 0.555 / 1.358 | 2.047 | 8.809 / 10.386 | 33.324 / 33.608 | 33.332 / 34.095 | 105.764 | 2122.085 | 1 |
| D13 | ticks40 | 0.35 / 1.29 | 1.789 | 5.892 / 6.585 | 33.324 / 33.34 | 33.338 / 33.401 | 451.02 | 2110.162 | 1 |
| DA09 | ticks40 | 0.33 / 1.272 | 1.846 | 5.787 / 6.38 | 33.323 / 33.337 | 33.335 / 33.41 | 455.614 | 2146.715 | 1 |
| Repeat | ticks40 | 0.592 / 2.311 | 4.708 | 8.788 / 13.177 | 33.326 / 42.358 | 33.338 / 42.088 | 98.101 | 2086.428 | 2 |

The 18-enemy Core p95s are below 1 ms, while all three maxima exceed it. The DA09 repeat at 40 reaches 2.311 ms Core p95 and 42.088 ms wall p95. The capped wall medians near 33.33 ms cannot demonstrate 60 fps. Editor-wide memory after unloading at 18 → 28 → 40 enemies was 579.6 → 581.5 → 584.2 MB allocated on D13, 581.2 → 583.1 → 585.8 MB on DA09 and 581.2 → 583.2 → 586.6 MB on Repeat. [Unload samples](../../Builds/DA09/Results/unloads.csv) also record reserved and managed bytes. Three sequential scenes with increasing loads cannot establish a leak or long-term stability.

### Editor rendering

Draws and triangles give median / p95. Batches and SetPass give medians. Renderer, material and wave counts are end-of-window observations. Renderers are enabled bounds in the camera frustum and materials are distinct shared references. The rendering counters cover the whole measured scene and its passes.

| Run | Scene | Renderers | Materials | Waves | Draws | Batches | SetPass | Triangles |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| D13 | armed | 20 | 6 | 0 | 24 / 24 | 24 | 16 | 23618 / 23618 |
| DA09 | armed | 20 | 6 | 0 | 24 / 24 | 24 | 16 | 25798 / 25798 |
| Repeat | armed | 20 | 6 | 0 | 24 / 24 | 24 | 16 | 25798 / 25798 |
| D13 | body | 18 | 6 | 0 | 22 / 22 | 22 | 14 | 20282 / 20282 |
| DA09 | body | 18 | 6 | 0 | 22 / 22 | 22 | 14 | 21774 / 21774 |
| Repeat | body | 18 | 6 | 0 | 22 / 22 | 22 | 14 | 21774 / 21774 |
| D13 | glide | 22 | 8 | 0 | 27 / 27 | 27 | 19 | 32688 / 32688 |
| DA09 | glide | 22 | 8 | 0 | 27 / 27 | 27 | 19 | 35614 / 35614 |
| Repeat | glide | 22 | 8 | 0 | 27 / 27 | 27 | 19 | 35614 / 35614 |
| D13 | overlap18 | 48 | 8 | 6 | 79 / 79 | 79 | 38 | 117068 / 117068 |
| DA09 | overlap18 | 50 | 8 | 8 | 79 / 79 | 79 | 39 | 120522 / 120522 |
| Repeat | overlap18 | 50 | 8 | 8 | 79 / 79 | 79 | 39 | 120522 / 120522 |
| D13 | overlap28 | 56 | 8 | 4 | 99 / 99 | 99 | 45 | 161902 / 161902 |
| DA09 | overlap28 | 56 | 8 | 4 | 99 / 99 | 99 | 45 | 164082 / 164082 |
| Repeat | overlap28 | 55 | 8 | 3 | 98 / 98 | 98 | 43 | 163202 / 163202 |
| D13 | overlap40 | 67 | 8 | 3 | 122 / 122 | 122 | 45 | 216726 / 216726 |
| DA09 | overlap40 | 67 | 8 | 3 | 122 / 122 | 122 | 45 | 218906 / 218906 |
| Repeat | overlap40 | 67 | 8 | 3 | 122 / 122 | 122 | 45 | 218906 / 218906 |
| D13 | ticks18 | 50 | 8 | 11 | 102 / 104 | 102 | 41 | 118868 / 120888 |
| DA09 | ticks18 | 55 | 8 | 14 | 108 / 109 | 108 | 40 | 123672 / 125306 |
| Repeat | ticks18 | 55 | 8 | 14 | 108 / 109 | 108 | 40 | 123674 / 125306 |
| D13 | ticks28 | 56 | 8 | 5 | 134 / 135 | 134 | 47 | 161194 / 163380 |
| DA09 | ticks28 | 56 | 8 | 5 | 134 / 135 | 134 | 47 | 163374 / 165560 |
| Repeat | ticks28 | 55 | 8 | 4 | 130 / 131 | 130 | 51 | 162030 / 163902 |
| D13 | ticks40 | 67 | 8 | 4 | 172 / 173 | 172 | 62 | 215200 / 217480 |
| DA09 | ticks40 | 67 | 8 | 4 | 172 / 173 | 172 | 62 | 217380 / 219660 |
| Repeat | ticks40 | 67 | 8 | 4 | 172 / 173 | 172 | 62 | 217606 / 219660 |

Body, armed and Glide draws remain 22, 24 and 27. Armed scene triangles increase by 2,180 and Glide by 2,926. The [phone targets](../Character-Art-Guide.md#production-and-acceptance) are 30 fps, under 50 draws and 100k triangles at 18 enemies, then 60 fps, under 100 draws and 300k triangles at 28 and 40. Moving DA09 medians of 108, 134 and 172 draws exceed those thresholds. Both revisions exceed 100k triangles at 18. The first 28 and 40 runs have identical draw medians across revisions. Different wave counts at 18 prevent attributing the six extra draws to the model. The repeat also shows wider timing tails. Editor results flag risk without establishing a device pass, device failure or causal performance change.

### Owner scope and interrupted Android job

The owner waived the APK and additional profiling and deferred physical Android, BlueStacks and emulator checks. No new build or profiling session was started in the documentation pass. Orientation, real touch, cutouts, lifecycle interruption, GPU cost, overdraw, battery, thermals and a 20-minute device soak remain unverified. [Android preflight](../../Builds/DA09/Results/android.txt) listed no attached device.

The earlier [AndroidDev submission](../../Builds/DA09/AndroidDev.json) was still compiling in `Builds/DA09/Project`. The process matched the Editor executable, absolute private project, Android target, development build method and [log](../../Builds/DA09/AndroidDev.log). Only that process (23884) and its verified Bee build tree (20128, Player81413194, private Android IL2CPP paths) were stopped. The exclusively accessible zero-byte lock was parked as `AndroidDev.stale`. The partial Burst text output remains in place and is copied under `InterruptedAndroid/` in the ZIP. No completed APK was found. The [space ledger](../../Builds/DA09/space.csv) retains NTFS counters including reservations. After closure, hash-checked NTFS compression of unshared DA09 cache files raised available space from 475 to 3,897 MiB. No older output or DA08 private lane was removed.

## Open issues and ownership

| Owner | Smallest next action if authorized |
| --- | --- |
| DA06/DA07 animation | Isolate deceleration at Stop-3, compare the nine failing start phases with and without cast and test a local correction against all 69 records. Keep the zero-floor threshold. |
| DA08 presentation and owner | Judge run16, t500 and t496 at play speed amid the crowd. If readability fails, isolate body occlusion from the effect contribution before changing the smallest offending layer. Keep warning geometry and timing fixed. |
| DA06 export | Remove only the six redundant scale channels if approved, then compare curves, masks and poses on reimport. |
| Shared persistence | Capture native replacement errors and open handles on the three named cases. Protect the last good save and retain failed attempts. |
| Shared UI, localization and test infrastructure | Triage the 18 common EditMode failures and the inconclusive clock test by fixture. Isolate Ranger setup, Boot teardown and animator warnings for the 35 shared PlayMode failures. Keep CLI queries outside active jobs. |
| Rendering and device QA | Keep V10 open. When device work resumes, identify repeated draw passes at 18 enemies before considering any art change. |

## Integrity and evidence index

The [scope audit](../../Tools/DA09/integrity.py) compares `before.json` and `after.json` across Assets, Packages, ProjectSettings, art, Docs and Tools. `integrity.json` records the classified changes, ten before/after LFS checks, guarded private helpers, package cache and live save digests. The main project has no DA09 instrumentation. Only the four test fixtures changed under Assets. All 26 ProjectSettings files, package manifests, 26,864 cached dependency files and unrelated assets match. Git LFS object verification and [four-file format verification](../../Builds/DA09/Results/format-final.txt) passed. The two original files match `saves.json`. The package contains their hashes only.

| Live file | SHA-256 |
| --- | --- |
| profile.json | `360133ac8d4261a8bcc08d9b1850998f8a510084609acbd1f2b5f6149619d1b2` |
| run.json | `1f3ca79e6c6bdc53285e25c8847fbb5c6bce8649a662fd3c3e8ec1d7d47e512b` |

- [Run ledger](../../Builds/DA09/Results/runs.csv), [fixture totals](../../Builds/DA09/Results/fixtures.csv), [Edit differences](../../Builds/DA09/Results/Edit.csv), [Play differences](../../Builds/DA09/Results/Play.csv), [D13 CLI repeat](../../Builds/DA09/D13BondAgain.xml). Each job has a same-name log and JSON at the evidence root.
- [Openings](../../Builds/DA09/Results/openings.csv), [field comparisons](../../Builds/DA09/Results/fields.csv), [Glide](../../Builds/DA09/Results/glide.csv), [lead](../../Builds/DA09/Results/CrossingTargets_LeadAtRelease.csv), [rank traces](../../Builds/DA09/Ranks-EffectsRanksDA09.json), [campaign](../../Builds/DA09/DA09Campaign.xml) and [resume](../../Builds/DA09/DA09Resume.xml).
- [Import identities](../../Builds/DA09/Results/identities.csv), [geometry minima](../../Builds/DA09/Results/minima.csv), [support](../../Builds/DA09/ReplayIntegrated/Probe-support.csv), [69 exceptions](../../Builds/DA09/negative.csv), [floor projections](../../Builds/DA09/Review/Floor.png) and [strict replay](../../Builds/DA09/ReplayIntegrated.xml). The ZIP adds D04.ids and the DA07 running floor source under References.
- [Heroes](../../Builds/DA09/Review/Heroes.png), [unarmed](../../Builds/DA09/Review/bare.png), [armed silhouette](../../Builds/DA09/Review/armed-silhouette.png), [warning measurements](../../Builds/DA09/Results/warnings.csv), [area peak](../../Builds/DA09/Review/DA09-sunscar-fullrun16.png), [rim peak](../../Builds/DA09/Review/DA09-sunscar-full500.png), [40 enemies](../../Builds/DA09/DA09Crowd/Dense40-1080.jpg) and [boss lunge](../../Builds/DA09/EffectsRanksDA09Gallery/mode.sunscar-30-LungeTell-1080.jpg).
- [Profile distributions](../../Builds/DA09/Results/profiles.csv), [hardware and scene state](../../Builds/DA09/Results/hardware.csv), [workload differences](../../Builds/DA09/Results/workloads.csv) and [measurement code](../../Builds/DA09/DA09Dense.cs.txt).

| D13 left, DA09 right · Jungle above Sunscar | Frames | Normal · 40 ms/frame | Quarter speed · 160 ms/frame |
| --- | ---: | --- | --- |
| Dance | 161 | [6.44 s](../../Builds/DA09/Review/Dance.webp) | [25.76 s](../../Builds/DA09/Review/Dance-quarter.webp) |
| Warnings | 32 | [1.28 s](../../Builds/DA09/Review/Warnings.webp) | [5.12 s](../../Builds/DA09/Review/Warnings-quarter.webp) |
| Defeat | 55 | [2.20 s](../../Builds/DA09/Review/Defeat.webp) | [8.80 s](../../Builds/DA09/Review/Defeat-quarter.webp) |

**Distribution.** Keep `DA09-Review.zip` and the separate [FrameData.zip](../../Builds/DA09/FrameData.zip) together with `DA09-Review.sha256`, [FrameData.sha256](../../Builds/DA09/FrameData.sha256), `SHA256SUMS.txt` and `readback.json` under [Builds/DA09](../../Builds/DA09/). The main manifest covers every payload and is duplicated outside the ZIP. Its own digest and the final ZIP digest are external to avoid self-reference. [Package verification](../../Tools/DA09/package.py) checks member hashes, PNGs, JPEGs and every animated frame, compares decoded RGB sequences at both speeds and verifies the companion index against all four capture ledgers before reconstructing every RGB frame. The companion has its own internal manifest. Project caches, scratch space and live saves stay outside both archives.
