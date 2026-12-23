# B07a · Dervish and Bladedancer campaign verification

[Implementation plan](Dervish-Implementation.md#b07--combined-playtest-performance-and-balance) · [Test fixture](../../Assets/_Project/Tests/PlayMode/BladedancerCampaignTests.cs) · [Owner review](#safe-unity-playtest)

The owner approved B06c on 2026-12-23 at `1d9e4107` with verification `68676397`. This gate starts there on main. The references are [D13 gameplay](Dervish-D13-Verification.md), [DA10](../../art/Dervish/Concept/Reference.md#da10-owner-acceptance) approved at `d74d8cda` on the `d58be80a` build, [B02](Dervish-B02-Verification.md) at `709020e1`, [passives](Dervish-B03-Verification.md), [active casts](Dervish-B04-Verification.md), [Cuts](Dervish-B05-Verification.md), [gates](Dervish-B06a-Verification.md), [controls](Dervish-B06b-Verification.md) and [Continue](Dervish-B06c-Verification.md).

**B07a at `4ba66060` is ready for owner review.** Both campaigns completed with assistance and all seven new cases passed. The full suites had 17 inherited EditMode failures and one PlayMode timeout. That timeout passed on repeat. [Results and reruns](#local-test-record--v9) · [Remaining risks](#assessment-and-save-integrity). Stop before B07b.

## Watch the runs

The recordings come from Unity PlayMode. The 1280 × 720 game image sits above a 64-pixel caption strip. Stills are labelled. The cameras use the ordinary gameplay framing except where shown for inspection. The tests drive the controls, the game produces the animation, collisions, damage, HUD and rewards. The videos are silent.

| Recording | What to look for |
|---|---|
| [Both campaigns](../../art/Dervish/Review/B07a-Campaigns.mp4) | Play, four seconds without assistance, choice during stage arrival, stages 10 and 24, gate, final boss, victory and fresh defeat. The Sunscar starts at 22.50 s. |
| [Skills and controls](../../art/Dervish/Review/B07a-Skills.mp4) | Locked and owned Heroes, levels 10 and 11, 29 purchases, Manual, 210 consecutive frames of live combat from 12 s, close views and Pseudo. |
| [Crowd overlap](../../art/Dervish/Review/B07a-Overlap.mp4) | 24 fps. Both maps, moving attack, orbit, Cuts, Glide and the side view. Controlled targets and a warning beneath the effects. |
| [Matriarch and Buried King](../../art/Dervish/Review/B07a-Bosses.mp4) | Air, rain and return to land, then lunge, scepter and spin from 13.57 s. Full build. Includes 120 Hz steps displayed at 30 fps around changes. |
| [Quit, Continue and fresh Play](../../art/Dervish/Review/B07a-Continue.mp4) | Stage 25 setup and 26 restoration in each place, both returns, 30-frame detail sequences and moving combat, defeat and DA10. |
| [Earlier heroes](../../art/Dervish/Review/B07a-Heroes.mp4) | Ranger shooting until Volley, rolls on three paths, Beastmaster, Packleader, Axe Master and Soul Bond mounting, dash and Swap. |
| [Both looks and live choice](../../art/Dervish/Review/B07a-Looks.mp4) | 5 fps. Both Heroes rotations in 15° steps. Level 11 before and after the choice with the live shimmer at quarter speed. |

The other five recordings play at 30 fps. The campaign includes accelerated 100 ms steps during gate passage and the Skills detail samples come from 24 Hz footage. The normal stage banner, fade at passage and level toast are visible. A cut to a results panel omits assisted damage and the Home tap. Full test results below include the Home and scene disposal assertions.

## Campaign and saves

[BladedancerCampaignTests](../../Assets/_Project/Tests/PlayMode/BladedancerCampaignTests.cs) shares the [Dervish scene helpers](../../Assets/_Project/Tests/PlayMode/DervishCampaignFixture.cs) with [DervishCampaignTests](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs). The driver creates a disposable eligible profile, reloads Boot, selects Dervish on Heroes and the place on Places, then clicks Play. The separate locked-to-owned Boot test earns the Buried King unlock and checks replay, inspection and selection.

**Unassisted openings.** In the recorded normal starts, the level 1 hero stood still for 120 frames at 30 Hz after first spawn. Jungle seed 14655781 released four basic waves and Sunscar seed 14775484 released two. Both ended the four seconds at 100 HP, zero XP and level 1. No relocation, grant, protection, healing, injected damage or added enemies in that window. The separate seed-7 comparisons below measure moving combat. These short trials cannot establish a win rate.

**Assisted completion.** Both starts then used external protection, healing, faster steps, movement to targets and gates and direct damage to shorten encounters. The shipped encounters, XP, level growth, unlocks, purchases, waves, saves, stage changes and rewards ran normally. No injected XP on either 30-stage path. The two maps bought base tiers in rounds and used opposite priority among eligible specialization skills. Each purchase checked points, rank and equipment.

| Play route | Jungle | The Sunscar |
|---|---|---|
| Stages and bosses | 1–30, 6/6 | 1–30, 6/6 |
| 5, 10, 15 | Croaker, Mother Pitcher, Mossguard Warlord | Duneclaw, Shardback, Hierophant |
| 20, 25, 30 | Thornheart, Gravemaw, Apex | Sundial Colossus, Carrion Matriarch, Buried King |
| First path purchase | Blade Mastery | Fan of Blades |
| Depth recorded, Shards on screen | 31, 835 | 31, 960 |
| Terminal state | One finish, one payout, Home, fresh Play, defeat, Home, Test Start 1 | Same |

[Fresh Jungle](../../art/Dervish/Review/B07a-Jungle.jpg) · [Partial build](../../art/Dervish/Review/B07a-Partial.jpg) · [Sand](../../art/Dervish/Review/B07a-Sand.jpg) · [Jungle victory](../../art/Dervish/Review/B07a-JungleWin.jpg) · [Sunscar victory](../../art/Dervish/Review/B07a-SunscarWin.jpg)

All 58 nonfinal writes were read from the real disposable store before the next stage. The copies form two uninterrupted chains through stages 2–30. Before spending the newly banked points, checkpoints for 7, 8, 10, 15, 20, 24, 25 and 26 held 8, 9, 12, 18, 23, 27, 28 and 29 purchases on both routes. Stage 7 began at level 10. Normal play crossed 11 during the encounter and chose at the next opening, level 12. The explicit 10 → 11 test instead uses Test Start 7 and grants just enough XP through LevelTracker. Level 30 arrived at 25 with the last point still banked. The stage-26 checkpoint had spent it. Both winning profiles recorded the mode and personal best. Neither victory nor defeat left Continue.

**Accelerated checks.** The dev panel's actual handlers start a run with the selected place, level and unspent points. This includes 1, 24, 25, 29 and 30, interrupted 24 → 25 and 29 → 30, live 25 → 26, Home, repeated Sunscar starts and two Quit/Continue cycles per place. The boss inspection used Test Start 25 seed 14932171 and 30 seed 14952437, auto-casting, repositioning, controlled phase damage and removal of adds. Matriarch emitted Ruin Shove, Carrion Pounce, flight, Feather Rain, Carrion Dive and landing. The King traversed Lunge, recovery, Cast, outbound, embedded, recall, returning, Spin Tell and Spin Active. The scripts stop after observing the required phases. The full routes separately complete both fights.

**Disk before Continue.** The B06c case took a v8 copy at Clear, compared disk with the mirror in Menu before each Continue and rechecked the restored scope. Re-reading the archived JSON gave identical payloads within each place after excluding `writtenAt`. Two distinct write timestamps per map were retained. All 29 ranks, level 30, 186.99997 HP, shield 0, XP 0, zero spare points, 2.20 s and all five streams matched. In this separate restore check Jungle used base first and four Manual skills. Sunscar bought the path first and set only Crosswind and Dancing Blades to Manual.

| Field | Jungle | The Sunscar |
|---|---:|---:|
| Seed | 14050671 | 14077093 |
| Spawn | 6564118026582528832 | 3769392787546779140 |
| Offers | 9472735404638565200 | 10380170998195669449 |
| Affixes | 6868086507593203202 | 6419275791396049260 |
| Drops | 14080291071823046658 | 3211250461974624742 |
| Misc | 1695403074236099434 | 14348661218326420550 |

[Continue offered](../../art/Dervish/Review/B07a-Continue.jpg) · [Manual order](../../art/Dervish/Review/B07a-Manual.jpg) · [Mixed modes](../../art/Dervish/Review/B07a-Mixed.jpg) · [Defeat](../../art/Dervish/Review/B07a-Defeat.jpg) · [Fresh Play](../../art/Dervish/Review/B07a-Fresh.jpg)

A live free choice survives travel. With zero path ranks on disk, Continue reopens the choice. One Fan or Mastery rank suffices to derive the path. Mid-stage toggles revert to the last completed write. Cold scope tests repeat the ordered builds and compare 23 stats, modifier counts, modes, shots, cuts and damage through three reloads. They separate persistent shield from temporary grants, poison, Glide protection, Barrier, Flow, Trance, Rhythm, fields, waves, orbit and pending swings. SaveMigrations, RunRecorder, SavedRun, SaveWriter, LocalJsonSaveStore, ResumeFlow and earlier heroes' restores ran with the existing schema, v5 profile and v8 run. Interruptions model disposal after a write and Quit before passage. Physical suspend or process kill was outside this Editor run.


## Rank and combat checks · V6 and V8

The full EditMode run includes BladedancerProgression (16), BladedancerPassive (16), PerfectRhythm (11), DancingBlades (8), ThousandCuts (15), SkillRunner (71), ProjectileSystem (27), CampaignProgression (8) and PathInstall (13). See [rank rules](Dervish-B06a-Verification.md) for node IDs. The UI journey pressed live rank buttons. The two campaign drivers pressed Choose and then called Run.TakeNode with actual earned points. The LevelTracker and installation tests check the last blocked and first allowed levels, crossed gates, invalid IDs, repeats, unavailable tiers, missing points, full tree and excess point settlement.

| Free at level 11, 20 paid path ranks | Conditions repeated against the approved rules |
|---|---|
| Blade Mastery · 11 · four | Primary +12%, additive +10% speed, another victim, width +15% and +2 m. The final reach is 14 m. |
| Fan of Blades · 11 · four | Five then seven lanes, then three victims per blade. Final seven-blade echo follows position at 150 ms with committed direction offset 6°. |
| Razor Dance · 13 → 14 · three | Twin sends one, then three blades at centre and ±14°. Each goes from 25% to 35% and gains a second victim. |
| Dancing Blades · 13 → 14 · three | Three then five, increasing from radius 2.15 to 2.85 m and 3 to 4.5 s. Check independent pass history against moving bodies. |
| Perfect Rhythm · 16 → 17 · three | +3% per stack, cap three then five, +8 percentage points to primaries at cap. Full single/Twin are 12/18 at base weapon damage. A terminal miss costs a stack, idle decay starts after 3 s. |
| Thousand Cuts · 19 → 20 · three | Eight at radius 3 m, twelve at 4.5 m, then the X 150 ms after cut twelve. The single-target totals are 68, 102 and 147. |

The nine base purchases span Crosswind, Flow and Wind tiers. The unmodified cadence is 1.4/s, Mastery brings it to 1.54 and five stacks to 1.75. Fresh and restored level-one Boot runs checked positive speed at Right, Left and Twin release, 12 m range at 12 m/s (one second unobstructed), matching Twin mesh and hit width, steering and Glide. These tests keep targets alive to prevent level growth. The motion fixture covers 1.4, 1.6, 2 and 20/s, 5–50 ms steps including coincident events, delayed contact, charge spending at release, four Trance attacks, last Twin and Finale, attack during a cast and Glide, target loss, turns, recoil and death.

For damage attribution the comparisons separate primary hits from Razor, Fan, Crosswind, orbit, Finale and Cuts. Hit limits apply per projectile. First successful contact settles a primary once. Effects cannot farm additional Flow. The casts preserve the basic draw. The Cuts fixture exercises airborne targets, guarded and shielded victims, entrants, leaving targets, late ticks, final kill and self-overlap. An invalid request before acceptance keeps its cooldown. Losing every target after committing the gesture spends the cooldown. Missing beats stay lost. Cover, retarget, blocker, contact, pause, Barrier overflow, protected launch and landing, Clear, death and teardown tests complement the visible crowd sequences. No reproducible duplicate or missing eligible hit surfaced.

**D13 control.** The [baseline CSV](Dervish-Baseline.csv) includes the D11–D13 shared cases and extended D13 rows. With seed 7, 20 ms, matching builds and steering, no Relics, all 48 opening keys matched and all 784 populated measurements were identical at reported precision. Moving level 10 Dervish killed ten frogs in 9.40 s Auto or 9.38 s Manual, 11/12 shots in both, zero misses after four switches. Holding the active back left two alive at 12 s. Moving Auto against Apex dealt 354 in 10.86 s with 14/14 shots. In the separate Glide trials level 1 retained 35.52 HP at 180 s with 65/65 clean windows. Level 10 died at 108.62 s with 38/38 clean. These are controlled simulations. Reserve survival, time-to-kill and late overlap comparisons of matched path builds for B07c.

## Production visuals · V1–V5 and V7

[Before](../../art/Dervish/Review/B07a-DA10.jpg) · [Preview](../../art/Dervish/Review/B07a-Preview.jpg) · [Choice](../../art/Dervish/Review/B07a-Choice.jpg) · [Shimmer](../../art/Dervish/Review/B07a-Shimmer.jpg) · [Restored](../../art/Dervish/Review/B07a-B02.jpg) · [Glide](../../art/Dervish/Review/B07a-Glide.jpg)

**V1–V3.** Reviewed the current 24 Heroes headings per look, portrait, locked/owned panels, close-ups, both Run environments at 720 and 1080 and the approved [lineup](../../art/Dervish/Review/B02-Run.png) and [DA09 measurements](Dervish-DA09-Verification.md). Heroes uses scale 0.66, 29.5° projection and upward offset 34/1024. Run uses 0.87 at 57°, distance 16 m, 60° short-axis FOV. The detail camera temporarily uses 30% of the current FOV at 10 m and 16° pitch. Head, brows, feet and both open fans remain identifiable. The shoulder, cuff, dark fans and headpiece distinguish B02. A fan seen edge-on still narrows to a stroke.

The DervishBody, DervishAnimator and BladedancerLook fixtures repeated the import, bone weights, bind, bounds, mask, dependency, extreme bend, both grips and mesh/material restore checks. At each purchase the current rig paths and scales, skin, ordered bones, bounds, both shared fan meshes and all three materials were compared with the applicable look. The silent restore also checks both wind tips, property blocks, state of animation layers and the disabled Pearl with the right mesh, root and bones. Live choice can tint another renderer, so its independent check enumerates every non-Pearl renderer after shimmer.

The animation, character art, materials and prefabs have no diff from B05 at `0eb5f15a`. The [B02 import audit](Dervish-B02-Verification.md) remains the reference for 10,968 → 12,004 armed triangles and 13,074 → 14,390 split vertices, one skin and two rigid props. Reused the archived studio silhouettes, frog lineup, 24 Run projections, full breath margins, clean Blender builds, double reimports and identity checks. B07a exercised the imported production assets and the integrated cast controller. It did not rebuild the models or repeat every private DA09 export.

**V4.** Repeated the B05 overlap bake via `SOULVAIL_BLADE_BAKE`, then `python -B Tools/B04/sweep.py Logs/B07a/geometry 180 12`. The 12 takes cover each Cuts rank alone, in a stationary group, moving and gliding. At 120 Hz the 2,160 sampled poses cover 212 surface pairs and ten floor measurements. Body and fan source dumps matched B05 byte for byte. The sample identifiers, Glide state, orbit angle and charges match. Maximum clock difference 0.00008 s. No contact classification changed, including the intentional finger curls. The largest absolute clearance difference was 0.102 mm rounded up, with less than 0.041 mm change to any minimum.

| At Run scale | Minimum in mm |
|---|---:|
| Boot pair, moving rank 3 frame 176 | 8.265 |
| Fan pair, rank 1 Glide | 203.703 |
| Cap to hand | 0.958 |
| Left and right sole | 2.027 / 2.119 |
| Left and right fan to floor | 473.553 / 353.854 |

**V5.** The current eight-way base bake, 36 samples per bearing and 60 turn frames, gave +2.17 mm sole and 6.28 mm horizontal boot separation. The Animator tests checked all 16 nodes. Across each of ten active ranks the B02 sweeps covered 16 directions plus midpoints at 72 intervals, 128 support headings at both 3.10 and 3.41 m/s, both feet, 60 turn frames, 1.71072 m travel and 0.16632 m track. Worst travel-corrected support drift was 2.817631 mm against 6 mm and maximum track error 0.273 mm. Idle, strafing, retreat, sudden reversals, held upper body, sash, hair, hand continuity, takeoff, steering, landing and fall are covered by the pose and motion fixtures.

Different sampling explains why these minima differ from the DA09 triangle sweep (+0.852 mm running sole, 8.055 mm boot gap) and historical D13 (+1.43 mm and 118.9 mm). The older 22,663-pose audit still records **69 strict floor exceptions** outside the passing run grid, down to −2.059 mm at a stop, −1.608 mm on Crosswind and −0.848 mm live. The six previously masked Flinch bindings remain documented in DA09. No tolerances, animation clips or approved effects changed.

**Warnings.** [Overlap](../../art/Dervish/Review/B07a-Warning.jpg) · [Matriarch](../../art/Dervish/Review/B07a-Matriarch.jpg) · [King](../../art/Dervish/Review/B07a-King.jpg) · [Trance and Rhythm](../../art/Dervish/Review/B07a-Trance.jpg)

Recounted orange pixels in each of 792 frames per map using the B05 720p crop at (602,255), 130 × 109, R > 164, R−G > 65, R−B > 90 and G > B. Both minima occurred in the moving rank 3 overlap at frame 27. Jungle retained 1,925 versus 1,925. Sunscar retained 2,583 versus 2,585. These are compressed-image counts. The earlier DA10 → B02 Sunscar peak occlusion of 73.87 → 73.90% area and 65.78 → 66.11% rim used another measure. No percentage is inferred here.

In muted review the bright blades briefly merge across the upper warning rim. The lower arc and player remain readable in that sample. Jungle rocks and foliage still interrupt the view, pale sand reduces white contrast, the arrival banner can cover early action, and a scripted relocation during the King's sequence briefly moves the hero outside the camera. The two boss phase runs automatically cast Crosswind, Fan and Cuts. Controlled proximity takes separately exercise orbit. Four SunscarSandstorm cases cover the clear radius and storm behavior. Keep the densest moving combination, sandstorm and returning scepter for phone review. Each map's overlap run logged 222 orbit contacts and up to 3,580 wind vertices. These counts do not measure frame cost, pool capacity, thermal behavior or allocations on Android.

## Controls, other heroes and corrections · V7–V9

[Full tree](../../art/Dervish/Review/B07a-Full.jpg) · [Compact](../../art/Dervish/Review/B07a-Compact.jpg) · [Ranger](../../art/Dervish/Review/B07a-Ranger.jpg) · [Mounted](../../art/Dervish/Review/B07a-Riding.jpg)

- Heroes, owned and locked preview, choice without spending, rank descriptions, deltas and Pause → Skills were checked in English and expanded Pseudo. The paired controls tests exercise mirrored landscape insets, compact 480 and 568 × 320 dp, the smaller Skills list and wide views, scrolling, 48 dp targets and HUD slot order. Live focus, movement, cast and Glide use synthetic pointer events through the on-screen controls and Input System keyboard state. There was no physical multi-touch or notch test.
- All four actives default to Auto. Crosswind (8 → 6 s), Fan (7 s), Dancing (10 s) and Cuts (16 s) retain cooldowns through upgrade. Automatic triggers are group of three or boss, fan cluster of three or boss, proximity under 4 m and five in the field or a vulnerable boss, respectively. Tests cover the 40% cooldown floor, tap in either mode, 0.45 s hold without a release cast, simultaneous requests and learning in different orders. The live test taps Dancing, Cuts, Fan and Crosswind, holds Fan and observes its next automatic cast. See also the [B06b control guide](Dervish-B06b-Verification.md).
- Ranger switched in after Bladedancer defeat on each path. The new tests required Ranger-origin basics, Volley and roll, a stage-25 disk copy with precisely Volley and the chosen rank, then restored path and visual. The target's HP was raised for this check. EditMode includes Volley (18), Marksman (23), Skirmisher (17), Echo Archer (16), run shot, Flinch and look tests.
- Beastmaster coverage includes returning axes, shields and cover, marks, Hound attacks, rescue, Swap, Packleader, Axe Master and Soul Bond, both movement modes, mount and dismount, saving and restored skills. The Boot roster retains Ranger, the selectable Oathbound test, Beastmaster and Dervish. The 24 Oathbound tree cases ran. Hidden content, gameplay values, schemas, presentation assets and camera settings are unchanged.

### Investigations

1. The first four new campaign failures were a test error. The live shimmer caches four renderers here. Silent Continue swaps three. Kept the exact silent count and added the separate live count and tint checks. The shimmer recording now steps nine times at 20 Hz instead of trying to hit a narrow time interval.
2. Five **new shared UI failures** reproduced in BondG6/G7. Measuring the third card had moved the earlier choices by 13.44 px at 1920. At 1280 the longer Fenrir comparison needed 109.73 px but received 96. PathCardsView now anchors the first two slots and lets the third grow into the scrolling list. TreeViewPresenter leaves the compact preview intact and uses spare height for chosen ranks. Both languages passed unchanged assertions, including all 20 Soul Bond ranks. The 223-case rerun and the next full EditMode run cleared all five.
3. Inherited Boot isolation failures had blocked other-hero coverage. The driver and smoke setup now ensure the VContainer root is available following disposal. The isolated Ranger sandbox supplies its scoped event hub directly to the animation view, avoiding campaign-only injection when the scene has no RunSession.
4. Inactive pool initialization produced real Animator warnings. Apex now resolves its Flinch layer once initialized, including damage before the first Step. A new inactive-parent test verifies Hit. Duneclaw resets state on return and applies the idle pose when enabled. No log was suppressed.
5. MaximumRankAxeMaster failed with an unchanged name, result and label, but the reason changed. B03 lost Boot after AxeMasterPause. This run reached stage 26 and timed out waiting for hits, an early turn and an outbound pair together. The original fixture uses Test Start with a changing seed. Repeating the preceding pause test and this case unchanged passed all three rooms, including 195 pair hits and 22 early turns at 26 and zero residual objects there. [B03](Dervish-B03-Verification.md) also recorded encounter sensitivity in isolation. Treat this as intermittent. The exact cause of the one missed window remains unproven. No timeouts, trigger conditions or combat behavior changed.
6. Loop_ShootsOnlyStandingStill reported one arrow in two focused runs and passed during the full suite. Scene-driven movement tests passed throughout. A manual InputSystem.Update can select the Editor update in an unfocused Game view. The two manually stepped shooting tests now wait for a player frame and require that InputAdapter actually received right or neutral before stepping. They retain the original shot, hold, target and facing assertions.

## Local test record · V9

Windows, 2026-12-23. The project was unlocked with no live relay session. Used Unity 6000.3.23f1 in batch with graphics, first via Tools/UnityChecks.cs and then the same Editor with `-batchmode -forgetProjectPath -projectPath <root> -runTests -testPlatform <mode> -testResults <xml> -logFile <log>` and optional `-testFilter`. The two full suites have no filters. The gate spans the campaign, shared presentation and persistence. Focused runs isolate the changes. Each XML start is later than the recorded submission in UTC. Totals include reruns only in their respective rows. The local files are `Logs/B07a/<job>/submit`, `run.xml`, `run.log` and the saved arguments or fixture list. Set SOULVAIL_CAPTURE to a separate empty directory for optional PlayMode evidence.

| Job | Submitted | XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| e1 | 15:21:48 | 15:24:25 | 1285 | 1285 | 0 | 0 | 0 |
| footage | 15:27:39 | 15:28:00 | 14 | 14 | 0 | 0 | 0 |
| p1 | 15:30:59 | 15:31:15 | 21 | 17 | 4 | 0 | 0 |
| bake | 15:34:16 | 15:34:41 | 4 | 4 | 0 | 0 | 0 |
| edit | 15:36:58 | 15:37:24 | 8972 | 8858 | 22 | 1 | 91 |
| p2 | 15:39:08 | 15:39:39 | 18 | 18 | 0 | 0 | 0 |
| ui | 15:45:59 | 15:46:22 | 223 | 223 | 0 | 0 | 0 |
| edit2 | 15:46:42 | 15:46:55 | 8972 | 8863 | 17 | 1 | 91 |
| control | 15:48:37 | 15:48:51 | 50 | 49 | 1 | 0 | 0 |
| play | 15:50:52 | 15:51:11 | 271 | 270 | 1 | 0 | 0 |
| repeat | 16:28:51 | 16:29:14 | 41 | 40 | 1 | 0 | 0 |
| ranger | 16:32:10 | 16:32:27 | 42 | 42 | 0 | 0 | 0 |
| control2 | 16:33:17 | 16:33:32 | 50 | 50 | 0 | 0 | 0 |

**Scope.** e1 ran the 75 named EditMode filters across combat, rank, controls, look, stage and persistence fixtures. footage ran B06b choice and B06c checkpoints with Boot unlock and BondG5. p1 ran the seven new cases, four moving Boot checks and SaveShelter. bake ran both overlap and both GlideBarrierAndFall cases. p2 repeated the four corrected campaign cases plus Boot movement and SaveShelter. ui covered the shared tree, layout, Heroes path controls, both Soul Bond fixtures, Apex and localization. control combined the preview and live choice checks with BeastmasterEntry, RangerSandbox, RunBody and SaveShelter. repeat selected the two intermittent cases with AxeMasterPause, the complete RangerSandbox and SaveShelter. ranger covered the entire sandbox, RunBody and SaveShelter after the input test correction. control2 repeated control with the same filter. edit and edit2 are full EditMode. play is full PlayMode.

**Comparison.** Counted exact triples of fully qualified test name, result and label, including empty labels. The most recent complete pair available locally is B03 Candidate at `86d79a16`. The base control is D13 BatchEdit and PlayMode. The intervening B06c focused record matches 989 current EditMode cases and 47 PlayMode cases, all passed. Its CSV also has one obsolete unparameterized StaleSlotsLeaveHolesAndUnlistedActivesRemainAuto entry. Both current Boolean cases passed.

| Full comparison | Same triples | Added triples | Removed triples | New failures |
|---|---:|---:|---:|---:|
| Edit2 vs B03 | 8,858 | 114 | 4 | 0 |
| Edit2 vs D13 | 8,814 | 158 | 4 | 0 |
| Play vs B03 | 207 | 64 | 34 | 0 |
| Play vs D13 | 156 | 115 | 34 | 0 |

All added triples were passes. B03 EditMode had 8,862 total, 8,752 passed, 18 failed, one inconclusive and 91 skipped. Pseudo_IsTheGeneratorsOutput now passes. Two BothDoors cases now include the locked choice and the Perfect Rhythm status test checks slot retention among buffs and debuffs. The three older names retired before B07a. The remaining 17 failures reproduce the baseline. Eleven HeroGrid cases index missing legacy cards and one checks the count. The current HeroesTab (24), HeroSheet (14), HeroSheetView (10) and HudLayout (31) pass. The other failures are a stale 43-piece HUD inventory with 61 present, Palette reader and serialized cyan expectations, and two enemy bar size comparisons with identical rounded values. The one unchanged inconclusive case is `Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock`. All 91 Ignored art cases lack the sibling Soulvail_GeminiSamples/UI_v3/png inputs.

B03 PlayMode had 241 total, 206 passed and 35 failed. The complete B07a run recovered 34 of those and added 30 passing cases. All seven BladedancerCampaign, 17 DervishCampaign, eight BootSmoke, 83 DervishMotion, 13 DervishVisual, two BladedancerMotion, six WindGlideMotion and 16 SoulBondCampaign cases passed. A second pair of normal starts used seeds 15602468 and 15718218. After four seconds Jungle had five releases and 18 XP, Sunscar zero releases and zero XP, both at 100 HP. Availability of a target varies with the seed. Both completed the route. Boss runs at seeds 15872265 and 15885546 repeated the required phases. The existing FrameOrder raycast test logged a second EventSystem during synthetic setup. The direct-Play seed warning and the SaveShelter recovery warning from a temporary test directory were also visible.

### Failed case index

The second column is the NUnit label, with a dash for absent. The first full EditMode run contains the same 17 failures as edit2 plus the five listed separately.

```text
p1
Failed - Soulvail.Tests.PlayMode.BladedancerCampaignTests.EarnAndSpendAcrossEveryGate("mode.jungle")
Failed - Soulvail.Tests.PlayMode.BladedancerCampaignTests.EarnAndSpendAcrossEveryGate("mode.sunscar")
Failed - Soulvail.Tests.PlayMode.BladedancerCampaignTests.FullyRankedBossWarnings(25)
Failed - Soulvail.Tests.PlayMode.BladedancerCampaignTests.FullyRankedBossWarnings(30)

edit only
Failed - Soulvail.Tests.Game.Views.BondG6Tests.AllTwentyPurchasesShowNextAndKeepThreeIndependentToggles(1280)
Failed - Soulvail.Tests.Game.Views.BondG6Tests.PreviewLeavesBothOlderCardsInPlaceAndCannotSpend(1920,True)
Failed - Soulvail.Tests.Game.Views.BondG6Tests.PreviewLeavesBothOlderCardsInPlaceAndCannotSpend(1920,False)
Failed - Soulvail.Tests.Game.Views.BondG7Tests.RanksAndAutoManualRowsFit(1280,False)
Failed - Soulvail.Tests.Game.Views.BondG7Tests.RanksAndAutoManualRowsFit(1280,True)

edit and edit2
Failed - Soulvail.Tests.Game.Art.LowerControlsArtTests.LowerControlsArt_TotalHudCountIsFortyThree
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Frame_IsSlicedAndOutset
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Locked_GreyWithPrice
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_NoPortrait_FallsBackToTheEmblem
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Picked_ShowsSelectedFrame
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_Tap_OpensPageOnThatClass
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Card_WithPortrait_ShowsIt_StandingOnTheName
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(0)
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_FitsPortrait(1)
Failed - Soulvail.Tests.Game.Presentation.HeroGridTests.Grid_OneCardPerRosterClass_InOrder
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_PortraitGreyed_PadlockOver
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.LockedCard_Unchanged_InsideTheFrame
Failed Error Soulvail.Tests.Game.Presentation.HeroGridTests.Page_Choose_PicksAndReturnsHome_NoRun
Failed - Soulvail.Tests.Game.Presentation.PaletteTests.Palette_EssenceHasTwoReadersAndItsSummarySaysSo
Failed - Soulvail.Tests.Game.Presentation.PaletteTests.Palette_IsTheOnlyPlayerCyanInTheBuild
Failed - Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(False,36.0f)
Failed - Soulvail.Tests.Game.Views.EnemyHealthBarTests.Bar_IsSizedInDp(True,48.0f)

control and repeat
Failed - Soulvail.Tests.PlayMode.RangerSandboxTests.Loop_ShootsOnlyStandingStill

play
Failed - Soulvail.Tests.PlayMode.AxeMasterPoolStressTests.MaximumRankAxeMaster
```

## Assessment and save integrity

The full PlayMode run was **270/271**. After the input test change, the complete Ranger, RunBody and shelter rerun passed 42/42, then the original 50-case control filter passed 50/50. With the successful Axe Master repeat, the latest result for each of the 271 names is a pass. These focused results are separate from the single full run. No production code changed after the full suites. The only post-suite code change was the Ranger test input delivery. All 13 touched C# files passed the whitespace format gate.

Every relevant PlayMode fixture used SaveShelter. The only original file was profile.json, SHA-256 `E2E8A730D61B910882DC1CEC19A6B52D95EC93E64B8570DCBD8E2780F1D514D9`. Before and after manifests match. No run.json before or after and no pending shelter. The independent backup under `%TEMP%\Soulvail-B07a` matches. One early capture wrapper waited for child processes beyond Unity's exit and its delayed file check saw a subsequent active shelter. The next invocation had verified the original hash before entering Play. Later wrappers waited on Unity itself. The final comparison ran with Unity closed. No personal saves are in the commits.

**Technical recommendation.** Ready for owner playtest. No unresolved B07a regression was reproduced. Preserve the warning and floor caveats, variable Axe Master interception and missing physical checks as open risks. Revisit overhead during simultaneous full-rank attacks and stage reloads in B07b. Revisit matched survival and damage in B07c. Neither task has started. Stop for owner approval.

## Safe Unity playtest

**Automated review.** In Unity 6000.3.23f1 use Window → General → Test Runner → PlayMode, select BladedancerCampaignTests, then DervishCampaignTests.BladedancerCheckpoint. Let each run finish cleanup. [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) protects the originals during these tests. Never start a second Editor or game using the same saves during a test. If a PlayModeShelter folder survives an interruption, preserve the entire directory and recover the parked files before ordinary Play.

**Hands-on review.** Both Play and Test start (dev) write to the real profile. Use disposable storage for the following steps.

1. With Unity and the game closed, open `%USERPROFILE%\AppData\LocalLow\Soulvail`. Check the inner Soulvail folder for a pending shelter. If clear, make a separate backup, record every JSON file name and SHA-256, then rename that inner folder to an unused name. Keep the original path empty. PowerShell from inside the folder can list hashes with `Get-ChildItem -File -Filter '*.json*' | Get-FileHash -Algorithm SHA256`.
2. Open [Boot](../../Assets/_Project/Scenes/Boot.unity) and press Play. On a disposable fresh profile inspect the locked hero. Use an available hero and Test start (dev) arrows to select The Sunscar, stage 30. Spend the points and defeat the Buried King. Return Home and select Heroes → Dervish → Select. Inspect both previews and rotate the fans.
3. Choose Places → Jungle or The Sunscar → Play. Try movement, strafe, retreat, sudden turn, focus, Space and a gate. Test Start 7 gives level 10. Preview the path, reach 11, choose for free and check the flash. Check rank locks before and after levels 14, 17 and 20.
4. For a faster repeat, verify the dev panel's place separately and Start at 25. Use Pause → View Tree. Buy the nine base and twenty path ranks in either valid order. In Pause → Skills switch Cuts, Dancing, Fan and Crosswind to Manual in that order. Tap each while moving, then hold one for 0.45 s. Repeat with only Crosswind and Dancing on Manual.
5. Defeat the boss, cross to 26 and pause. Inspect a copy of the disposable run.json before Continue. Expect v8, 29 nodes, level 30 and no points left. Build up temporary effects. Quit before clearing 26 and Continue twice. Look for B02 immediately without another shimmer, movement with attacks, saved Manual order, fresh Flow and Rhythm, and no carried Barrier. Lose, return Home and start fresh to verify DA10. Repeat Test Start 30 for victory and check Continue has retired.
6. Close Unity and the game. Move the entire disposable folder aside under a different unused name. Rename the original folder back and verify the same files and hashes before playing normally. Keep the backup separate and avoid merging files.
