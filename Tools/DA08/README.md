# DA08 · Dervish visual integration

**22 December 2026 · main · baseline `faf6c4f9`.** The owner approved B for Dervish in Heroes and authorized the coordinated replacement after verification. DA08 ends before DA09, DA10, B02 and specialization work.

**Integrated in the working tree at 17:54:21 UTC.** All 16 replacements were applied together, with zero additions and zero conflicts. The 32 paths in `Builds/DA08/integration.json` include the preserved dependencies and metadata. No changes were staged in Git or committed. Keep this revision and its existing scales. Preserve the visibility, floor, binding and file-replacement exceptions below. The staged and integrated suites have identical final case results. The owner’s saves, unrelated heroes, settings, five other portraits and metadata hashes remained unchanged.

## Final verification

The second pass compared a fresh D13 control, the ordered DA07 overlay and the corrected candidate before promotion. It then read the live revision back into the unlocked batch lane, verified every replacement against the payload and repeated V1–V7. The private harness was disabled at compile time in ordinary suites. The marker was parked and review output variables were absent. All PlayMode tests used SaveShelter. The final per-case ledger is in `Results/results.csv`, `Results/case-changes.csv` and `Results/exceptions.csv`. The top-level CSVs are from the first pass.

| Suite | Corrected candidate | Integrated | Evidence |
| --- | ---: | ---: | --- |
| Full EditMode | 8,718/8,828 | 8,718/8,828 | 18 failures, one inconclusive and 91 skipped in each. All non-pass names and labels equal FullD13. |
| Focused EditMode | 461/462 then 462/462 | 462/462 | FocusControl on D13 passed 452/452. |
| Ordinary motion, Glide and effects | 88/88 | 88/88 | Includes mesh swap, disable, activation and reset. |
| Campaign | 10/10 | 10/10 | Both places, real wrappers. |
| Heroes | 12/12 | 12/12 | All 48 presentations match the approved hashes. |
| PlayMode camera and gallery | 12/12 | 12/12 | 2,070 clocked frames, 350 studio frames, 140 event images and four Home returns per build. |
| Lineup | 6/6 | 6/6 | 216 frames per build. |
| Skill matrix, bosses and milestones | 6/6 | 6/6 | Bit-identical rank trace and 224 matching event keys. |
| Live sweep | 2/2 | 2/2 | Timeline and raw mesh digests identical. |
| Strict geometry replay | 5/6 | 5/6 | DiagonalStop_ComparePhaseAndMask fails as in the original review. |

FocusFinal recorded a new intermittent failure in `LocalJsonSaveStoreTests.Store_RoundTripsClaimed`. The second SaveRun raised IOException at LocalJsonSaveStore.cs line 302, File.Replace, in the test's own unique temporary folder. The adapter and test sources are unchanged. The case passed FullD13, FocusControl, FullFinal, IsolatedFinal (1/1), PersistenceFinal (39/39), RetryFinal (the same 462 cases), FocusIntegrated and FullIntegrated. The error resembles the earlier AxeMaster profile and run failures but the precise cause is unknown. The first failure remains in the ledger. It was not counted as a pass. Existing Animator warnings in the campaign setup also appeared in both controls.

Both post-integration factory builds reproduced the original motion export and all decoded source and FBX digests. Both forced imports matched all five audit outputs. The rebaked portrait, studio views and approved margins matched byte for byte. The six pose streams and recomputed triangle tables matched for 22,663 poses. `negativeIntegrated.csv` equals `negative.csv` for every one of the 69 failures. The 512 support windows, steady Run sole and boot gap are unchanged. During the second geometry run the offline process stopped after Fine. The repeat driver checked its hash and completed the other five tables without overwriting the first one.

The post-integration camera repeat had identical phases and contacts and up to 0.7 μs of clock difference. Of 2,070 PNGs, 748 had different file hashes. The 1,322 measurements differed in 84 cases, with zero model-only differences, at most three changed area pixels and one rim pixel. The same scale of variation appears on a repeat of the same bytes. This supports retaining the approved effects and keeping the high overlap as a visual risk. No new peak, persistent drift or change to gameplay was observed. Neither the camera nor any effect timing was tuned to improve the figures.

The backup, staged and integrated SHA-256 records are in `D13-backup.zip`, `DA08-final-staged.zip`, `rollback-final.json` and `integration.json` under `Builds/DA08`. The first manifest records the state **before** the exchange. The integration record lists the actual paths exchanged. In this checkout only, `python -B Tools/DA08/integrate.py rollback` checks both archive digests and skips paths whose bytes no longer equal the recorded after hash. Use only for an intentional rollback, with the editor closed. The rollback operation has not been run.

## Review guide

Open `VisualReview/Lineup.png`, `Combat.png`, `EffectsFixed-warning.png` and `BossComparison.png`. On the Jungle and Sunscar films actual PlayMode is above a second orthographic camera on the same paused pose, without wind. Files in `Gallery` are named Jungle, Sunscar, Waves and Defeat with an optional -quarter suffix. They use 40 or 160 ms per frame. The first two each cover 161 exposures or 6.44 s at normal speed. Defeat concatenates 220 exposures of ground and air on both maps. The 32-frame Waves extract covers the wave over the warning. Run and Turn are the earlier two-build study and the offscreen framing comparison. Full HUD captures at 1280 × 720, 1920 × 1080 and 2340 × 1080 are separate from native 600 × 620 crops and the 416² studio views. The 2340 files use a distinct render target.

Use EffectsCleanD13, EffectsCleanDA07 and EffectsFixed as the principal matched evidence. EffectsFinal is the failed readability probe. The corresponding galleries use EffectsD13Gallery, EffectsDA07Gallery and EffectsFixedGallery. The initial DA08-Review.zip remains intact locally with SHA-256 `577c7ff6127c7991c153598c1e40397266bff9b088172ac73698f9f5e3c1d042`. It documents the earlier hold and uses its own DA07 image dictionary. The complete review has an independent manifest. Raw inputs, rejected trials and all prior outputs were retained locally. Only the private Unity cache was authorized for removal after testing.

### Studio, scale and combat evidence

See `VisualReview/armed.png`, `bare.png` and the matching silhouette sheets. The editor used the Run prefab scales, one orthographic setup, identical lighting, a common floor and 0°, 40°, 90°, 180° and 270° yaw. All 30 staged images match the unmodified DA07 control byte for byte. The other heroes also match their D13 controls. The Dervish standing armed height changed from 2.075 m at D13 to the approved 2.022 m at DA07. Width across both fans remained close to 2.12 m. DA08 keeps the DA04 dimensions and the DA05 stance. The larger head, hair and vertical fans remain the most visible differences from D13.

`VisualReview/projection.csv` contains **projected** extents based on baked vertices at a 16 m player distance before occlusion. In this pose the skin projects to 63.5 × 75.4 px at 720p and 95.2 × 113.0 px at 1080p. Cheeks span 25.9 and 38.9 px, an eye 2.46 and 3.69 px and a brow 6.08 and 9.12 px. The boot footprint spans 0.496 × 0.331 m. The head-bone region alone excludes the articulated tail. See the raw vertex labels, 960² renders and bounds tables for scale controls. At the Run camera the face is tiny and the silhouette carries most of the identity.

The lineup uses real Boot and seeded stage 1 wrappers on both grounds. The frog starts at +3.2 m and the hero is at z −8.161925 or −14.1516342 m. Ranger and Beastmaster are stationary controls. Dervish samples one loop in 24 headings. Each case records 24 native crops and 12 full frames at the quarter turns. The first driver attempted to click an already selected Ranger. Both Ranger cases failed in Menu. The test-only driver now clicks only on a selection change and still asserts the selected and spawned hero. The complete lineups passed 6/6 in EffectsLineFixed, EffectsLineD13 and EffectsLineDA07. There is no change to Menu or the shared campaign helper for this probe.

### Effects, traces and failures

Two missed Pearl states were reproduced in EffectsLifecycle. At the first protected 10 ms tick, disabling the wind component left a visible Pearl because it belongs to the player hierarchy. Restoring the original mesh just before Run.End left the Pearl bound to the temporary copy. These are visibility and reference errors on identical geometry. OnDisable now hides the Pearl, OnEnable resynchronizes the compatible mesh and consults the active session, and reset restores the binding even before the next Draw. Both original negative cases passed in EffectsCheck. The checked swap changes material and mesh in memory on the original bones and retains the Pearl material. This does not support a different skeleton.

The barrier probe initially tried to read the non-readable fan mesh in PlayMode. All four motion cases in EffectsFinal failed on that logged error. Their partial output is excluded from the final measurement. The replacement probe checks vertex and index counts and applies both live hand transforms to the verified D13.fan or First.fan import table. It bakes the skin in the test only. In EffectsFixed all 12 PlayMode cases passed. Across 292 active shield samples, the minimum radial gaps to the **nominal** 1.49 m sphere at feet +0.91 m were 298.04 mm for the entire skin including hair, 253.94 mm for the left fan and 249.67 mm for the right fan. This check covers the sampled envelope. The forming ribbons and impact stars have separate trajectories. The shield is drawn as arcs.

The rank sweep used the real skill tree, seeded stage 24, three durable targets, three individual branches and all three combined, each through ranks 1–3. Each direction of the Auto switch runs when the active branch is available. The switch is a duplicate control on passive-only branches. The 1.4, 1.6, 2 and 20/s runs switch rate after 2.5 seconds and use 5, 10, 25 and 50 ms ticks. Among 384 cases, 249,024 poses, 19,044 starts, 19,360 releases, 53,868 contacts and 192 successful casts, every logged field except locomotion phase agreed across D13, DA07 and EffectsRanksFinal. Maximum absolute phase difference was 5.1e−8. Starts and releases shared 4,128 case/tick pairs. Peak occupancy reached 18/36. There were 4,032 protected and 12,864 vulnerable Glide observations and 11,488 shield observations. Full records include 13,762 basic waves, 5,150 Trance, 384 diagonals and 64 centres. The end checks require empty flights and rings and zero barrier. Additional visual and motion fixtures exercise target loss, interrupted landings, damage, death and pause.

The D10 gallery contains 140 captures per build including both resolutions. The separate campaign and release gallery contains 224 captures per build. All event keys match. Jungle 25 and Sunscar 25 and 30 use a fixed seed. The Sunscar fixture asserts sandstorm activity and its 13 m exclusion zone. Event captures are matched by the named telegraph or release, with original clocks in frames.csv. They are unsuitable for exact pixel comparison across particle systems. The Feather Rain rim and rectangular lunge warning remain visible in the selected boss frames. The Jungle emergence still overlaps the hero. Large rocks and terrain are shared obstacles. See `VisualReview/BossComparison.png` and the two-map Shield, Cast and Dance sheets.

### Warning visibility with the corrected reference

The original repeated Camera.Render probe hid the skin but left both rigid fans floating over bare ground. See the retained negative example in `EffectsStage2/ground-mode.sunscar-1920-t496.png`. For the isolated measurement only, the disposable driver opts the rigid fans, wind and pool out of GPU-driven rendering, uses both renderer flags and restores each one. The shipping rendering settings are untouched. A 161 × 81 patch of empty sand on both t496 and t500 is now uniform. The pilot render fails that check. Skin and equipment have two render boundaries after manual evaluation. Every control retains its hashes, frame clocks, areas, separate rims and selected raw comparison passes. The reference test recomputes 16 four-pass masks from PNGs independently per revision.

The following percentages are changed pixels in the projected one-metre telegraph. There are 653 measurable moving samples per map per version. Eight opaque panel samples per map have no visible mask. Difference means any RGB channel varies by more than 12. The red rim also requires R−G above 125. Each added figure counts newly changed pixels with the wave pool, wind and Pearl enabled, as a percentage of the same area or rim. It differs from subtracting the two percentages because an effect can also restore a pixel. An initial analysis assertion also assumed threshold differences were transitive. D13 Jungle ground run636 has 93 newly changed pixels but 92 model-to-full changes. The independent set bounds and image-based recomputation preserve this observation.

| Version | Map | Mean area | Peak area | Mean rim | Peak rim | Added area | Added rim |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| D13 | Jungle | 30.27 | 75.84 | 17.76 | 52.87 | 3.33 | 3.26 |
| D13 | Sunscar | 31.45 | 76.52 | 17.85 | 52.87 | 3.29 | 3.28 |
| DA07 | Jungle | 39.23 | 71.79 | 27.34 | 65.60 | 2.38 | 2.71 |
| DA08 | Jungle | 39.23 | 71.79 | 27.34 | 65.60 | 2.38 | 2.71 |
| DA07 | Sunscar | 40.16 | 73.87 | 27.40 | 65.78 | 2.34 | 2.73 |
| DA08 | Sunscar | 40.16 | 73.87 | 27.40 | 65.78 | 2.34 | 2.73 |

DA07 and DA08 have identical motion phases in all 2,070 entries. Both match D13's placement, speed, heading, wave and contact counts, charges and action weights. Time differs by at most 1 μs. D13's eight-bearing controller accumulates up to 0.059631 normalized locomotion phase difference versus the approved sixteen-bearing controller. Compare the explicitly aligned headings and the equal-phase DA07 pair when attributing a change. No retiming was applied.

The Sunscar peak, 4,583/6,204 pixels, is at run16, 170 ms from the trace start and 50 ms into Glide. At t496, 4.97 s, area reaches 72.42% against 33.72% without effects. The wave newly covers 2,401 pixels. At t500 the rim reaches 596/906 with 316 newly changed. These remain material risks relative to the original hero, especially the mean rim increase. No new peak appeared over DA07. All model-only area and rim counts match. Of 2,070 primary PNGs, 743 have differing hashes between DA07 and DA08. Exposure counts differ at 106 of 1,322 samples. The largest all-effects area change is five pixels **less** on Sunscar air run44, 62.041% to 61.960%, with the same model count, progress and wind vertex count. The largest absolute rim difference is one pixel. This is a thresholded visibility proxy. It cannot certify player recognition. The standing and motion experiments have different inputs, and the 44.13% DA05 moving peak is a separate historical result.

## Identity and staging

`verified.json` records all nine input digest checks plus exact archive membership and content of 738, 1,266, 4,051 and 6,635 entries, excluding each manifest. `before.json` contains the live snapshot. `overlay.json` describes the ordered DA04, DA05 Sixteen B, DA06 B and DA07 B payload before DA08 edits. `candidate.json` is an intermediate pre-format record. The initial rollback.json describes the first staged revision. **Use rollback-final.json and DA08-final-staged.zip for the corrected candidate.** The verified 32-path archives cover 16 replacements, 16 unchanged dependencies or metadata and zero additions.

| Payload | SHA-256 |
| --- | --- |
| D13-backup.zip | `f6607eef2d76a6cdbef2666e257b32ac5a5e119e1d538c52f6d5502367b38e51` |
| DA08-staged.zip | `30e8e75422f0ec7b7f44257132328557c695c775158c45785a91fefa99d30493` |
| DA08-final-staged.zip | `f71d92b32bb421238f78c140b159d864dcb25e43262cfdfa9f7cdb4667f7f326` |

The isolated copy includes original source, GLBs, LFS assets, tools and settings. Only the allowlisted files belong in the coordinated candidate. Keep all Harness code out of the live project. Recheck each working hash against the manifest before integration. If later rollback is required, restore only manifest replacements still matching their after hashes, preserve any concurrent edits and verify the complete original set before reimport. The candidate archives contain no extra selectors, gameplay, HUD, shared camera, profile or other hero edits. The reader can inspect the staged C# directly inside DA08-final-staged.zip. Temporary Ranger bounds and TimeManager serialization were confined to the lane and restored there. Save hashes matched after batch testing.

Two factory Blender 4.1 builds with seed zero exported the pinned FBX `0eb64f9124abab97686f23081a66287eece5bd6a421b90e265a7f4dd3ff976a6`. The source and roundtrip records retain all 23 prior and seven approved takes. The fresh D13 and two forced imports matched their respective DA07 controls in .txt, .ids, .bones, .body and .fan. All 197 historical D04 identities persist. D13 has 356 audit identities and the candidate 372 with 347 common. Nine generated previews changed names and eight bearings add their clip and preview identities. The seven layers and three masks remain. Six extra local scale curves on Fronttab1 and Fronttab2 in Flinch are unit values within 1e-5 and masked out. Keep that exception explicit.

The staged prefab retains one skin, the 40-transform Generic hierarchy, bind order, helpers and handslots. Both rigid fans retain zero offsets, mirrored rotations and positive unit scales. `landmarks.csv` checks seven tips and fourteen bevel traces per prop on both faces under the 0.87 transform. Maximum rounded taper discrepancy was 0.003316 mm. A 10 mm rig offset produced over 8 mm error. No per-frame vertex scan was added to production.

## Actual failures and fixes

At 28° the original D13 body reached −31.688 px and a fan reached −13.435 px horizontally. The overlaid body reached −9.324 px. The left fan reached −21.179 px at f144 and 75°, and the right fan reached −27.941 px at f145, 2.417 s and 280°. A side reached −5.938 px at f48 and 5°. A 31° projection cost about 10.1% of apparent size. The owner chose B, 29.5° with a 34/1024 upward offset and about 5.3% reduction. CharacterPreview applies an instance projection for the Crescent look through HeroesTabPresenter, restores it on exit or a new look and recomputes on resize. The authored lens, transforms, Run 0.87 and Heroes 0.66 stay intact. The approved sweep recorded 193 frames × 72 headings × three surfaces. The minimum clearances were 21.505 px sideways, 34.681 px under the right fan, 41.085 px under the left and 35.762 px over the body. `approved.json` contains extrema. Ranger and Beastmaster matched the stock stage images byte for byte.

Menu.unity used a seeded in-memory three-class roster, English and Pseudo, locked and owned, 1280 × 720, 1920 × 1080 and 2340 × 1080. The real presenter completed four 90° drags per case with unscaled AlwaysAnimate and the 1024 cap. All 12 owned English hashes matched the approved study. Pseudo has scrollable copy. The scoped PortraitBaker used frame zero, standing bounds, 20°, the upper 60%, 2× and transparent 512² output. Fans were disabled only on the bake clone. The new portrait has 141,260 pixels at alpha ≥128 and 27 transparent top rows. The ribbon reaches the left crop. Eyes, headband and shoulders remain visible. The five other portraits and all six metadata files matched.

In BindingProbe, at the first protected 10 ms Glide tick after an in-memory PathLook swap, the Pearl renderer still referenced the old mesh. The replacement copied the exact bind order and geometry, so there was no geometric separation to measure. DervishEffectsView now caches the skin and checks mesh identity before rendering protection. It copies mesh and local bounds on a real change, retaining the shared Pearl material, root and bones. Visual passed with swap, restoration, reapplication and disposal. A preliminary harness compile failed for a missing import and was corrected before the negative test.

## Motion and effects

Every fresh raw BakeMesh stream and sample table matched the pinned DA07 input. SHA-256 sinks avoided a second multi-gigabyte array. The triangle kernel reran against the verified identical bytes and all six result hashes matched. The counts were 7,563 gait, 4,645 masked, 1,952 stop, 6,060 motion, 1,463 refined and 980 live. Retained clearances include 0.798 mm at the ear and 2.815 mm at the left binding. The 16 headings and midpoints at 72 intervals, 128 support headings and both 3.10 and 3.41 m/s preserved the approved 0.16632 m tracks, 1.71072 m travel, 0.85536 m step, 0.6 s loop and reversed retreat. Across 512 support windows, peak drift was 2.818 mm, running sole minimum 0.852 mm and boot separation 8.055 mm. The independent strict test failed. `negative.csv` matches all 69 offending samples, comprising five fixed, 54 stop and ten live. At 463.333 ms the minimum was −2.059 mm with and without cast. Nine of 32 phases failed in each condition. Fixed seek reached −1.608 mm and live −0.848 mm. No floor tolerance or gait change.

The existing effect pools and materials remain intact. The following entries distinguish retained source contracts from fresh tests. Some cue timings are authored targets and lack individual four-view captures in this run.

| Surface | Retained contract and evidence |
| --- | --- |
| Dance, Flow and Trance | 36 slots, Core flights at 0.72 m, mirrored singles, one broad Twin, final 16% fade, gain-only 160 ms glint, 0.84 m pulse, 87/190 ms histories. DanceAndFinale, contacts, cover, HUD and charge pairs exercise these paths. No width or palette edit. |
| Glide | 6 m over 500 ms, protected for 125 ms, separate shadow, 20–30 cm visual rise, takeoff and landing ripples. Every measured outline flag agreed with HasGlideProtection. Motion tests include steering and early, middle and late strikes. |
| Cast and Finale | Basic 1.4/s draw about 178.571 ms. Crosswind glint 198.75 ms into 375 ms, f22 release, 14 m at 12 m/s. Rank, cover, lost-target and pending-draw tests exercised the diagonals and centre. Finale remains one forward f15 Twin, view turn, 4 m ring at origin 0.45 m high and next Right. |
| Barrier and damage | Landing grant, radius 1.49 m and centre +0.91 m. Absorption, overflow, periodic damage, break, expiry, lethal priority and 250 ms additive Flinch are covered by the view and reaction fixtures. See the fresh Shield sheets and active barrier envelopes above. |
| Death | Lethal clearing, payout, grounded and aerial starts, Home and restart were exercised. Authored targets are grounding 150 ms, wisps 340 ms, bow f59, dust 1,420 ms at 74% toward the head, hold 1,800 ms and panel 2,050 ms. At 10 ms stepping the shadow was gone by 160 ms, wisps and dust first appeared at 360 and 1,440 ms and the panel by 2,080 ms. A sampled image is an upper bound on onset. |

In the first pass, the Live trace had 2,044 lines identical to DA07. Visual includes 1.4, 1.6, 2 and 20/s, 5, 10 and 50 ms steps, reversals, late contact, charge counts, cast, release, pause, clearing, reaction and interruption controls. `Before/frames.csv` and `After/frames.csv` each have 2,070 entries at 57°, distance 16 and 60° short FOV with native crops and three full sizes. Matched position, speed, waves, contacts and charges agreed. Time differed by up to 1 μs, normalized phase by about 0.060. The second Effects driver reproduced all 288 held-release hashes. Of 2,070 comparisons 1,258 PNG hashes differed across the full run. Timing and phase drift plus scene rendering make those frames unsuitable for claims of pixel equality. The repeated driver has its own `frames.csv`, `hashes.csv` and `recheck.csv`.

## Held releases and first-pass measurements

The held-pose control uses the 208 × 192 warning region, a maximum RGB channel delta above 12 and a separate red rim mask. These percentages count changed pixels. They are not measurements of player recognition. DA05's 44.13% moving peak is historical.

| Held release | Jungle | The Sunscar |
| --- | ---: | ---: |
| D13 mean | 26.31% | 26.60% |
| DA07 mean | 37.17% | 37.35% |
| Twin A facing 180° | 54.04% | 54.50% |
| Rim at Twin A | 28.15% | 28.15% |
| Worst rim across all poses | 44.81% | 44.81% |

The first moving probe's 72.26% Sunscar reading was biased by the retained fans. The revised numbers above supersede that estimate. The original measurements remain in Effects, EffectsStage2 and their CSVs. The 54.50% held Twin peak remains unchanged.

## First-pass test record

See `results.csv` for UTC submissions, XML start times, counts and durations. `exceptions.csv` gives full case names, labels and messages for all non-passes. `case-changes.csv` compares the case multiset including labels. SaveShelter was active in PlayMode. Ordinary staged tests have no review output or marker dependency.

| Run | Total | Passed | Failed | Inconclusive | Skipped |
| --- | ---: | ---: | ---: | ---: | ---: |
| Full D13 | 8818 | 8708 | 18 | 1 | 91 |
| Historical DA07 Final | 8832 | 8717 | 19 | 1 | 95 |
| Full staged | 8828 | 8717 | 19 | 1 | 91 |
| Focus before Pearl fix | 396 | 396 | 0 | 0 | 0 |
| Visual and motion after fix | 86 | 86 | 0 | 0 | 0 |
| Replay | 6 | 5 | 1 | 0 | 0 |
| Effects | 6 | 5 | 1 | 0 | 0 |

All 18 persistent D13 failures remain in LowerControlsArt, LocalisationSweep, HeroGrid, Palette and EnemyHealthBar. PlayerAnimatorView's editor-clock check remains inconclusive. The extra failure in FullStage was AxeMasterRewardTests.QuitKeepsContinue_VictorySettlesOnce_ReplayDoesNotRepeatUnlock with a profile replacement error. Isolated passed 1/1 and Persistence passed 65/65. DA07 Persistence failed this test. None of these reruns erases a failure. The DA07-only exporter accounts for four skipped cases and one passing support case absent from FullStage. The new Heroes regression passed. The stock pivot test and eight added bearings account for the other D13 differences.

Before and After passed 6/6 each, MenuD13 121/121, MenuB 130/130, MenuApproved 12/12, Live 2/2 and Campaign 10/10. The instrumented Sunscar ground case timed out while restarting the seeded campaign after Home and in teardown. Its 315 frames were present. EffectsRetest ran that same case with the original timeout and passed 1/1. This is a new observed timeout under load. It has not been dismissed as inherited.

## Reproduction of the first pass

Use a fresh dedicated workspace on main, verified inputs and an empty DA08 output directory. Never overwrite this review. All Python commands use `python -B Tools/DA08/<script>` from the repository root with assertions enabled. Check free disk before each stage. The Unity runner uses 6000.3.23f1 batch mode and a private copy. It rejects a locked lane or an active shelter. The camera harness runs only in the copied project.

1. Run `review.py prepare`, then `review.py DA08Stage.Run Baseline`, `review.py EditMode MenuD13 HeroesTabTests CharacterPreviewTests` and `review.py PlayMode Before DA07PlayTests`. For the ordinary FullD13 suite temporarily use the original HeroesTabTests in the lane. Reinstate the disposable menu harness for the menu studies.
2. Run `review.py overlay`, `review.py DA06Audit.Run First`, repeat as Second, then `identity.py`, `review.py DA08Stage.Run ControlStage`, `framing.py`, `review.py DA08Stage.Run CompareFixed`, `review.py PlayMode After DA07PlayTests`, `review.py DA08Stage.Run Bake` and the MenuB study. Use `cameras.py` and `media.py run stage`. Restore the original lane HeroesTabTests before ordinary tests.
3. For each of A, B and roundtrip run Blender 4.1 with `PYTHONHASHSEED=0` and `--background --factory-startup --python-exit-code 1 --python Tools/DA08/rebuild.py -- A`, substituting the tag. Preserve source, roundtrip and import records.
4. Run `candidate.py` after the approved comparison. Reproduce BindingProbe with the added swap test, then apply `candidate.py pearl`. Format only the eight staged C# files with dotnet format whitespace and verify with `--folder --verify-no-changes --include`. Use the Focus filter from Focus.log. Run `review.py PlayMode Visual DervishVisualTests DervishMotionTests WindGlideMotionTests` and `review.py EditMode FullStage` before installing exporters. Use the filters recorded in each log for the smaller retests.
5. Run `replay.py install`, `review.py EditMode Replay DA08Replay`, `review.py PlayMode Live DA08Trace.LiveSweep`, `replay.py compare`, `clearance.py`, `floor.py`, `review.py DA08Stage.Run Approved` and `review.py PlayMode Campaign DervishCampaignTests`. The expected strict floor failure is preserved. Leave sample and hash comparisons enabled.
6. Run `exposure.py`, `review.py EditMode MenuApproved DA08Menu`, `review.py PlayMode Effects DA07PlayTests.AttackReview DA07PlayTests.MotionReview` and `exposure.py Effects`. Confirm timeouts separately. Record the temporary menu code before restoring the original in the lane. Use `results.py`, `scope.py` and `bundle.py`. Check only measured transient lane serialization against the baseline. Never restore over other edits.
7. Run `scope.py` after restoring lane-only serialization and the original menu tests, then `checks.py` for allowlist, menu, timing and build comparisons. Use the complete MenuD13 and MenuB filters recorded in their logs to match the reported suite totals. Run `pixels.py encode` with stdout saved to pixels.txt, then `package.py` for a dry run and `package.py write` to append the verified members in place. Rename the finished Frames.zip to DA08-Review.zip inside this output directory. Verify the final SHA-256 and read every member before distribution.

## Reproduction of the corrected and integrated runs

Keep the original archives and their timestamps. The exchange guards pin the exact archived payloads and will reject a repack with a different digest. Use the archived 32 paths and the saved harness for independent replay in a fresh checkout. The following records the command sequence in the dedicated lane. Use the same Python prefix as above. Never reapply the exchange or direct a rerun into these results.

1. Prepare `resume.py drivers`, `instruments.py` and `lifecycle.py`. Run `resume.py batch Stage EffectsLifecycle LifecycleDA08` to reproduce the two Pearl failures and `resume.py batch Stage EffectsStage2 MatchedDA08 GalleryDA08` for the early comparison. For each of D13 and DA07, substitute the tag in `resume.py select TAG`, `review.py DA08Studio.Run StudioTAG`, `resume.py batch TAG EffectsTAG MatchedDA08 GalleryDA08` and `resume.py batch TAG EffectsRanksTAG RankDA08 BossDA08.SunscarWarnings BossDA08.JungleBoss LifecycleDA08.DanceAndFinale`. Restore with `resume.py select Stage`.
2. Run `rounds.py Final setup` and apply `prop.py` and `selection.py` for the corrected probe and controls. Run `rounds.py Final capture cameras views suites`. Each result must start after its paired UTC submission. For the intermittent failure use the recorded filters in IsolatedFinal, PersistenceFinal and RetryFinal and retain the original XML. The suite driver stops on unexpected failures. Restore the ordinary test sources before rerunning any ordinary suite.
3. Compare with `paired.py EffectsFixed EffectsCleanD13 EffectsCleanDA07`, `rankreview.py EffectsRanksD13 EffectsRanksDA07 EffectsRanksFinal`, `observations.py views Final` and `survey.py Final`. Build the sheets with `sheets.py studio`, `sheets.py warning EffectsFixed`, `panels.py gallery`, `panels.py fall`, `playback.py action jungle`, `playback.py action sunscar` and `playback.py warning`.
4. The authorized checkout used `integrate.py preflight` followed by `integrate.py apply` once. The post-exchange driver `verification.py Integrated` includes capture, suites and survey. After the interruption following Fine, the remaining steps were resumed with `repeat.py`, `rounds.py Integrated capture suites` and `survey.py Integrated`. Skip those recovery commands on a clean run. Finish with `results.py Results`. Compare the strict failures individually and verify the saved hashes. Use `delivery.py` for all final scope, format, path, UTC and suite comparisons.

## Complete review package

From the repository root use `python -B Tools/DA08/complete.py write` only on first creation. It reads back the archive. For a separate local check use `python -B Tools/DA08/complete.py verify`. Under `Builds/DA08`, `DA08-Complete.sha256` covers `DA08-Complete.zip` and `DA08-Complete-manifest.txt` duplicates its internal `SHA256SUMS.txt`. Every other member has a SHA-256 entry. Extract the package and open `Review.html` locally for the comparison films and stills. The archive includes the private harness, original backup, staged payload and exchange ledger. It omits the superseded ZIP and redundant pilot imagery. The original review remains on disk.

Full EffectsFixed PNGs and all WebP films are directly viewable. For repeated captures, `FrameMap.json` gives the in-archive reference, shape, original PNG digest and decoded RGB digest. Each `.png.rgb` holds the per-channel difference modulo 256. With the ZIP in `Builds/DA08` and Python 3.13, NumPy and Pillow, run `python -B Tools/DA08/decode.py` to reconstruct and verify pixels in memory. Add `recover` to write a new `Builds/DA08/Recovered` directory with more than 4 GiB free. PNG encoding may differ while the RGB bytes match exactly. No earlier review archive is needed to decode these frames.

Disk pressure required transparent NTFS compression of temporary copies and some evidence files. Original captures and records remain available. Automatic approval review blocked the authorized post-test deletion of `Builds/DA08/Lane/Library` by policy without a more specific reason. The private cache remains on disk and outside the ZIP.
