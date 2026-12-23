# B03 · Bladedancer passives

## Scope and review

The approved parent on main is `709020e1b42db6d053dfa6d19f620addfa29e98e`. B03 implements ten cumulative passive ranks. The [D13 base](Dervish-D13-Verification.md), [DA10 motion](Dervish-DA09-Verification.md) and [B02 appearance](Dervish-B02-Verification.md) remain the controls. The specialization stays unpublished. The level numbers below are future purchase gates. All rank applications in this review use test effects. No path, production skill assets, selection, purchase UI, save schema, character mesh, equipment, animation clip or controller changed.

**Editor review before B06.** In Unity 6000.3.23f1 open Window → General → Test Runner → PlayMode, search for `BladedancerAtSpeed` in `DervishVisualTests`, and run either or both cases with Game view visible in landscape. The fixture boots the real campaign, applies the B02 look and test effects, plays a scripted sequence and returns to Menu. It uses SaveShelter. Keep other sessions sharing the same saves idle and let the fixture finish cleanup. The player cannot purchase or select these passives in normal Play or Test Start. In EditMode, `BladedancerPassiveTests` and `PerfectRhythmTests` expose the individual rank and settlement checks.

[Stationary and moving Jungle playback](../../art/Dervish/Review/B03-Jungle.mp4) · [Sunscar playback](../../art/Dervish/Review/B03-Sunscar.mp4) · [Sunscar grip and timing detail](../../art/Dervish/Review/B03-Detail.mp4)

[Three energy blades](../../art/Dervish/Review/B03-Razor.png) · [Protection and warning](../../art/Dervish/Review/B03-Glide.png) · [Seven-blade fans](../../art/Dervish/Review/B03-Grips.png)

## Tuning contract

The [Dervish asset](../../Assets/_Project/Data/Characters/Dervish.asset) gives 1.4 attacks/s, 10 damage, 12 m reach, 12 m/s, five Flow and three Trance charges. Singles start at 2 m total width and three victims. Twin starts at 3 m, five victims and 1.5× damage. Each release starts at the player. Aim leads at release, with no speed penalty for moving. The tests use the same weapon values and a neutral Focus multiplier.

| Level | Rank | Change at this rank | Reason |
|---|---|---|---|
| 11 | Blade Mastery 1 | +12% primary damage, 11.2 single and 16.8 Twin | Two singles and a Twin now clear an unscaled 36 HP Frog or Husk in three hits, down from four. |
| 11 | Blade Mastery 2 | +10% additive fire rate, 1.54/s | Shortens recovery without skipping the preparatory sweep. |
| 11 | Blade Mastery 3 | +1 applied victim per primary, four or six | Pays for lining up another body without multiplying isolated damage. |
| 11 | Blade Mastery 4 | +15% width and +2 m reach, 2.30 or 3.45 m across and 14 m reach | Helps grazing cuts and distant acquisition. Flight time still exposes poor leading. |
| 14 | Razor Dance 1 | One centre blade per Twin, 25% of weapon damage, one victim | A small reliable contribution on a straight shot. |
| 14 | Razor Dance 2 | Two further blades at ±14° | The side lanes are about 1.5 m from centre at 6 m forward. Ordinary distant targets seldom take all three. |
| 14 | Razor Dance 3 | +10 percentage points and +1 victim per blade, 35% and two victims | Favours staggered groups. Blades have independent penetration. |
| 17 | Perfect Rhythm 1 | +3% additive fire rate per stack, cap three, +1 on success and −1 on a terminal miss | Hits are more common than Battle Rhythm kills, so each stack is smaller than its 5%. |
| 17 | Perfect Rhythm 2 | Two more stacks, cap five and +15% at cap | With Mastery the total speed bonus is 25%. |
| 17 | Perfect Rhythm 3 | +8 percentage points to primary damage at cap, 12 single and 18 Twin with Mastery | Losing one stack removes the bonus immediately. No compounding on Razor, Crosswind or Grand Finale. |

The full primary cycle takes 571.43 ms per stroke with a 142.86 ms draw, versus 714.29 and 178.57 ms. The base Ranger has 13 damage and 13 m range at 1.1/s. The Beastmaster has 6 damage per axe contact and return opportunities. B03 retains the Dervish's multi-target rhythm and limits how much a single contact can scale. These are starting values for an uncombined specialization. The level-1 benchmark uses unscaled enemies. It does not predict stage-17 time to kill.

## Release, contact and cleanup

- [DervishCombat](../../Assets/_Project/Core/Combat/DervishCombat.cs) samples live primary stats on a valid damage frame. [PlayerCombat](../../Assets/_Project/Core/Combat/PlayerCombat.cs) supplies the same reach to the existing weighted `Targeter.TickWaves`, attack gate and blackboard. TickWaves already normalizes the candidate copy for the authored scorer and focus grace. Tests force 13 m and 14 m targets past the original 12 m limit, keep focus past two seconds and remove the rank while earlier flights finish. Crosswind keeps its existing separate geometry. Axes and other weighted weapons follow their existing branches.
- [CrescentWaveSystem](../../Assets/_Project/Core/Combat/CrescentWaveSystem.cs) owns the release ID, geometry, distance, contact history and applied hit count per flight. Only the original Twin advances the combo or spends a Trance charge. Normal Twin, Trance opening, A, B and final Twin use the same follow-up. Every extra has a unique ID and Razor source, 0.32 m half-width and 1.25× speed (15 m/s). Its lifetime is 14/15 s at maximum reach. A narrow, faster silver chevron separates from the broad primary. The three extras start stationary in the release tick. No extra animator trigger, turn or physical prop is involved.
- The existing sweep resolves bodies and solid cover in order with the same damage and reward path through `EnemySystem.ApplyHeroDamage`. A first positive `DamageResult.Applied` including qualifying shield damage settles a primary success. Further hits cannot score. A zero-applied contact remains in the victim history. Only a terminal zero-hit range or cover end loses one stack. Hit-limit termination necessarily follows success. A lone side hit still leaves a primary miss. A cancelled draw, idle frame or silent flight clear creates no miss. Late hits can settle after newer releases. The original Flow exclusion across Trance is preserved independently.
- [PerfectRhythm](../../Assets/_Project/Core/Combat/PerfectRhythm.cs) uses a release boundary to exclude unlearned or retired flights. The first idle loss is three simulated seconds after the last primary release or settlement, then one per second. Thus five stacks expire by seven seconds. No decay is coupled to movement, Glide or Flow. A menu or tree pause stops snapshot progression. The current swing keeps its sampled period. The damage bonus changes on the next release, leaving existing shots intact.
- Ten `PlayerStat` entries append at 102–111. The registry owns the learned modifiers by source. Rhythm reserves both temporary modifier slots and clears only its own contributions. Cap and tuning changes reconcile immediately. Existing StatusBoard and HUD show the fan pulse icon and the standard stack count above one. The dedicated art and timer interface remain part of future publication. All temporary state follows Dervish clear on passage, death and End, including RunTicker disposal. Passage retains learned stats. No transient state enters Continue.

## Matched measurement

[BladedancerPassiveTests](../../Assets/_Project/Tests/Core/Combat/BladedancerPassiveTests.cs) uses 3,600 fixed 60 Hz ticks, no relics, no base upgrades, no actives and 1,000,000 HP static targets. One stands at 4 m. The group adds bodies on axis at 6, 8 and 10 m and ±1.5 m laterally at 6 m. The moving player strafes at 3.1 m/s and reverses every second. All figures use actual applied damage before the 60 s cutoff.

| Targets and movement | Base damage | All ranks | Base → ranked DPS | Razor within ranked damage |
|---|---:|---:|---:|---:|
| One, still | 1,045 | 1,694.6 | 17.42 → 28.24 | 175 (10.3%) |
| One, moving | 1,045 | 1,694.6 | 17.42 → 28.24 | 175 (10.3%) |
| Six, still | 4,345 | 8,558 | 72.42 → 142.63 | 700 (8.2%) |
| Six, moving | 3,820 | 7,396.8 | 63.67 → 123.28 | 700 (9.5%) |

All four comparisons produced 84 → 103 releases (1.400 → 1.717/s including ramp and frame rounding), 84 → 102 confirmed primary successes and 54 → 65 Flow gains. The last ranked shot had not yet reached the target. Trance occupied 1,110 → 1,106 frames standing and 1,085 → 1,083 moving. Full Rhythm occupied 3,422 standing and 3,419 moving frames (95.1% and 95.0%). The increased cadence buys more attacks without extending the fraction of time spent in Trance. Movement changes the alignment of the back row. Full-speed misses immediately drop the live rate from 1.75 to 1.708/s and the next single from 12 to 11.2. The [settlement tests](../../Assets/_Project/Tests/Core/Combat/PerfectRhythmTests.cs) cover blocking, out-of-order hits and misses, clamp, reapplication and decay.

The group result approaches double base damage against a deliberately favourable formation. That is the main balance risk. Keep the 35% ceiling for the initial build and remeasure close-range overlap on bosses and dispersed campaign packs when the path is available. The added blades are a minority of damage here. The high full-stack uptime is a stationary-target ceiling.

## Performance

The stock capacity reserves a minimum 20/s stress ceiling even though the fastest intended cadence is 1.75/s. The extreme test weapon starts at 20/s and reaches 25/s. The primary lifetime is 14/12 s. At each rate reserve four flights for every draw, allowing uninterrupted Twins, plus a complete same-frame release before retirement. The unchanged Crosswind reserve is three times (ceil((14/12)/0.375) + 1), or 15.

| Rate used for sizing | Primary release slots including headroom | Total capacity |
|---|---:|---:|
| 1.75/s theoretical need | 4 | 31 |
| Stock Dervish reserve at 20/s | 25 | 115 |
| Synthetic 25/s ceiling | 31 | 139 |

Only the wave weapon allocates this pool. Unity prewarms the matching views during composition. Each active flight owns bounded victim storage sized for the registry, including blocked contacts, with retired IDs compacted on reuse. A capacity violation throws. The new shared mesh is built once. There is no Instantiate in sustained wave drawing.

After 900 warm-up ticks, 8,192 measured 5 ms ticks in 200-charge Trance stress reached 102/139 flights and 83 stack changes. Intermittent cover forced recycling, misses, loss of the full bonus and reacquisition. `AllocationAssert.None` passed. The pre-existing moving Glide, barrier, Finale and Crosswind stress retained its 5/5/5/16 peaks at 1.4/1.6/2/20 per second and passed all four 4,096-tick allocation checks. These are Core allocation results. Editor captures, test assertions, TMP writes and device CPU/GPU budgets are outside that measurement.

## Unity review and fixes

Both environments use the shipped Boot and Run scopes with the B02 skin, seed 17, stage one, 16 durable frogs, Grand Finale and Wind Barrier. The target sequence traverses 16 slots, with movement after 10 s and Glide at 11.1 s. The fixture supplies deterministic snapshots at 10 ms and steps the real player controller, animator, wave pool and wind view. It holds normal ticking via RunPause, checks both Menu and Tree across render frames, and resumes the scripted sequence. The camera records every fifth step at 1280×720. The additional Sunscar inspection stream narrows the field of view to 26% from 4.00 through 12.75 s and restores it before the next tick. No FollowCamera edit.

Each 16 s run recorded 27 primaries, 39 Razor launches, 23 draws at maximum speed, all 16 target slots at five stacks, 49 Glide ticks and nine simultaneous visible waves at peak. The test checks six attack takes, release phase 0.25, full strike weight, advancing stride, both grip transforms and shared fan mesh, Pearl against protection, live positions and mesh assignment, pool reuse and empty views on End. The separate Dervish motion suite checks the stock bones and stride. The 16 targets are scripted directions around the initial position. Steering shifts the later angles.

The first capture held the enemies' white hit flashes because the paused Editor supplied a zero scaled delta to those components. The final fixture advances the ordinary flash clock for every registered view including stage spawns, and places the Jungle ring clear of the entrance wall. It uses the fan-pulse icon from Flow. The final images show the three faster cuts separating from the crescent, the shoulder guard and hair cuff following turns and the original grip on both open fans. The chevrons briefly coincide with the primary at launch. They separate before the distant group. At point blank, white enemy flashes and overhead health bars can briefly obscure individual cuts. The danger rim and protection edge remain distinguishable in the sampled overlaps. No new persistent trails, frozen pose or repeated spin observed.

This is a controlled combat review. The harness selects visibility, keeps the ring targets in place and positions a live warning prefab for overlap. It does not simulate free-roaming AI or supply a wall trace for these images. Cover is checked separately by the collision and adapter suites. The earlier [B02 floor and warning findings](Dervish-B02-Verification.md) remain open, including its 69 strict sole exceptions. No new exhaustive triangle clearance survey or physical device review was performed.

## Regression record

All counts below are Unity 6000.3.23f1 Windows batch results on 23 December 2026. Times are UTC from fresh NUnit XML. The [run ledger](../../Builds/B03/runs.csv) compares submissions with XML starts. The [nonpassing case ledger](../../Builds/B03/nonpass.csv) retains exact names, labels and messages for all attempts. Runs overlap and must not be added.

| Job | XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| B02 full EditMode | 01:33:39 | 8,834 | 8,724 | 18 | 1 | 91 |
| First passive pilot | 01:31:10 | 15 | 15 | 0 | 0 | 0 |
| First focused EditMode | 01:32:33 | 334 | 333 | 1 | 0 | 0 |
| Expanded focused EditMode | 01:37:54 | 624 | 623 | 0 | 0 | 1 |
| Motion | 01:35:33 | 2 | 2 | 0 | 0 | 0 |
| Live | 01:36:20 | 2 | 2 | 0 | 0 | 0 |
| Review | 01:44:53 | 2 | 2 | 0 | 0 | 0 |
| B03 full EditMode | 01:45:59 | 8,862 | 8,752 | 18 | 1 | 91 |
| B03 full PlayMode | 01:47:38 | 241 | 206 | 35 | 0 | 0 |
| Final capture | 02:10:26 | 2 | 2 | 0 | 0 | 0 |
| B02 filtered PlayMode | 02:12:01 | 35 | 2 | 33 | 0 | 0 |
| B02 first ten in order | 02:14:53 | 10 | 7 | 3 | 0 | 0 |
| B03 isolated stress and entry | 02:18:10 | 3 | 3 | 0 | 0 | 0 |

The first focused run exposed one stale refused-address count in `StatBlockTests.Minion_AndCombatantAnswerTheSameSet`. The updated test still requires exactly three shared addresses and now counts 109 refusals instead of 99. The registry tests pin the old ordinals and ten new names. The expanded run's sole skip was the Ranger emblem byte comparison. The only later code changes after full EditMode concerned the PlayMode review fixture, including flash stepping and direction coverage. The complete PlayMode run and final capture used that fixture.

**EditMode.** All 8,834 original case names, outcomes and labels match the B02 control. All 28 additions passed (16 Bladedancer, 11 Rhythm, one status row). Other passing checks include 27 projectile, 71 skill runner, 13 path installation, 22 targeter, 18 Dervish resume, 27 resume flow and eight campaign progression cases. The failures remain in lower HUD count, pseudo-localisation, hero cards, palette and health-bar sizing. The one inconclusive case is `Soulvail.Tests.Game.Views.PlayerAnimatorViewTests.Animator_AttackSpeedIsUnreachableFromAnEditorClock`. All 91 skips are missing adjacent Gemini sample images (49 v2, 17 v3, 13 v4 and 12 v5). See the [EditMode failure list](#failed-editmode-cases) and local ledger for individual results.

**PlayMode.** All 100 Dervish and Glide cases passed (73 motion, 11 visual including two new, ten campaign and six Glide). The [35 failures](#failed-playmode-cases) agree with the historical [DA09](Dervish-DA09-Verification.md) and [B02](Dervish-B02-Verification.md) findings. The B02 comparison used two targeted runs covering every failing name. Only B03 ran the entire PlayMode suite in this review.

- With the 35 failing names selected on B02, 29 Ranger sandbox setups again lacked an `IRunSession` dependency for `RangerAnimatorView`. Three RunBody cases logged the same unhandled Animator warning. MaximumRankAxeMaster failed to overlap a confirmed axe kill with Hurl and Storm. PackleaderBaseline and the locked campaign picks case passed.
- Repeating the first ten cases in suite order on B02 reproduced all ten outcomes. Both axe stress cases timed out looking for BootScope in the AxeMasterPause teardown scene. The locked campaign picks case timed out waiting for Menu. This accounts for the different failure signature and the other two failures in the full run.
- Running just those three on B03 passed all three. The two stress tests completed their actual combat workload. The isolated result leaves the ordered failures open. The separate Hurl overlap condition also varies between runs.

No new regression was identified in this comparison. The final save check matched the original SHA-256 values of both player JSON files across both projects and confirmed that no PlayModeShelter remained.

## Reproduction and evidence

Use an unlocked Windows checkout with Git LFS hydrated and Unity 6000.3.23f1 installed. `unity status` reported no active Soulvail project. No Unity MCP tools were exposed for an attached session. Verification used the [unlocked-project batch procedure](../../.amh/context/repo-map.md#local-review-build-and-tests) and the existing B02 private-copy driver. The first control import stopped during an unresponsive registry download before any test ran. Both working copies used the pinned local Assistant package (2.19.0-pre.2, cache prefix 8d1e3e89e3a7) in the private manifest only. The project package files are unchanged.

Start with an empty `Builds/B03`, the pinned Library/PackageCache, Tools/Blender inputs and Python 3.13 with Pillow. For the control, use B02 game files with Tools/B03 available. Initialize that copy, then use the B03 checkout for the candidate. Keep the two play sessions sequential. The scripts reject an active lock, reused job names, a leftover shelter, changed save bytes or stale XML. All job commands, environment overrides, logs, frames, private projects and original XML are local under [Builds/B03](../../Builds/B03/). The six representative captures and movies are retained in Git LFS. The [ledger script](../../Tools/B03/ledger.py) recreates the tables from the XML and JSON.

```powershell
python -B Tools/B03/check.py init
python -B Tools/B03/check.py Control EditMode
python -B Tools/B03/check.py ControlPlay PlayMode RangerSandboxTests AxeMasterPoolStressTests LockedHeroAndPlace_DoNotChangeTheCampaignPicks RunBodyTests
python -B Tools/B03/check.py Ordered PlayMode AxeMasterCheckpointTests AxeMasterPauseTests AxeMasterPoolStressTests AxeMasterVisualTests LockedHeroAndPlace_DoNotChangeTheCampaignPicks
# Use the B03 game files for the following commands.
python -B Tools/B03/check.py --candidate init
python -B Tools/B03/check.py --candidate sync
python -B Tools/B03/check.py --candidate Retest EditMode Bladedancer PerfectRhythm Dervish Crescent Crosswind PlayerStat StatBlockTests ModifyStatTests TargeterTests FrenzyTests ProjectileSystemTests SkillRunnerTests PathInstallTests Ranger Beastmaster
python -B Tools/B03/check.py --candidate Edit EditMode
python -B Tools/B03/check.py --candidate Play PlayMode
python -B Tools/B03/check.py --candidate capture Final
python -B Tools/B03/check.py --candidate Isolated PlayMode AxeMasterPoolStressTests LockedHeroAndPlace_DoNotChangeTheCampaignPicks
python -B Tools/B03/ledger.py
python -m pip install --target Builds/B03/MediaTools imageio-ffmpeg==0.6.0
python -B Tools/B03/review.py sheet stills movie
```

The [review tool](../../Tools/B03/review.py) reads 320 frames per arena plus 176 close frames from [FinalFrames](../../Builds/B03/Candidate/FinalFrames/), writes contact sheets, exports three stills and encodes H.264 playback at 20 fps. It decodes each movie again with errors fatal. The first diagnostic runs are retained locally and excluded from the final movies. Use `dotnet format whitespace --folder --verify-no-changes --include <changed C# paths>` and `git diff --check`. The format check examined all 17 C# files with zero changes.

## Handoff

B03 stops at test-applied passives. No path was installed, no saved purchase was simulated, and the gate levels have no effect on a normal run yet. The initial tuning is suitable for the next integration check. Revisit tight boss overlap, idle recovery, health-bar overlap and sustained phone cost during later combined playtests. B04 is Fan of Blades and Dancing Blades. It requires separate authorization and has not started.

## Failed EditMode cases

**Soulvail.Tests.Game.Art.LowerControlsArtTests**

- `LowerControlsArt_TotalHudCountIsFortyThree`

**Soulvail.Tests.Game.LocalisationSweepTests**

- `Pseudo_IsTheGeneratorsOutput`

**Soulvail.Tests.Game.Presentation.HeroGridTests**

- `Card_Frame_IsSlicedAndOutset`
- `Card_Locked_GreyWithPrice`
- `Card_NoPortrait_FallsBackToTheEmblem`
- `Card_Picked_ShowsSelectedFrame`
- `Card_Tap_OpensPageOnThatClass`
- `Card_WithPortrait_ShowsIt_StandingOnTheName`
- `Grid_FitsPortrait(0)`
- `Grid_FitsPortrait(1)`
- `Grid_OneCardPerRosterClass_InOrder`
- `LockedCard_PortraitGreyed_PadlockOver`
- `LockedCard_Unchanged_InsideTheFrame`
- `Page_Choose_PicksAndReturnsHome_NoRun`

**Soulvail.Tests.Game.Presentation.PaletteTests**

- `Palette_EssenceHasTwoReadersAndItsSummarySaysSo`
- `Palette_IsTheOnlyPlayerCyanInTheBuild`

**Soulvail.Tests.Game.Views.EnemyHealthBarTests**

- `Bar_IsSizedInDp(False,36.0f)`
- `Bar_IsSizedInDp(True,48.0f)`

## Failed PlayMode cases

**Soulvail.Tests.PlayMode.AxeMasterPoolStressTests**

- `MaximumRankAxeMaster`
- `PackleaderBaseline`

**Soulvail.Tests.PlayMode.BeastmasterEntryTests**

- `LockedHeroAndPlace_DoNotChangeTheCampaignPicks`

**Soulvail.Tests.PlayMode.RangerSandboxTests**

- `Loop_ABowThatIsNotAProjectileWeaponIsRefused`
- `Loop_ADegenerateStepDoesNothing(0.0f)`
- `Loop_ADegenerateStepDoesNothing(-1.0f)`
- `Loop_ADegenerateStepDoesNothing(float.NaN)`
- `Loop_ADegenerateStepDoesNothing(float.PositiveInfinity)`
- `Loop_AHitchIsClampedToTheSnapshotStep`
- `Loop_ANegativeOrNonFiniteAimHeightIsRefused(-0.1f)`
- `Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.NaN)`
- `Loop_ANegativeOrNonFiniteAimHeightIsRefused(float.PositiveInfinity)`
- `Loop_DisposeLandsEveryArrowInTheAir`
- `Loop_NullArgumentsAreRefused`
- `Loop_ShootsOnlyStandingStill`
- `Loop_StartReadsTheStickAndDisposeStops`
- `Loop_TheRunningShotShootsOnTheMove`
- `Ranger_HoldsItsBowInTheLeftHandslot`
- `Ranger_TheArmsAreALayerMaskedToTheSpineAndUp`
- `Ranger_TheLegsAreADirectionalBlend`
- `Roll_TheBodyStaysInItsCapsule`
- `Sandbox_ABowAlreadyDrawnReleasesWithoutDrawingAgain`
- `Sandbox_AnArrowLandsAndTheDummyFlinches`
- `Sandbox_FacesADummyInReachAndRaisesTheBow`
- `Sandbox_LowersTheBowWhenNothingIsInReach`
- `Sandbox_RunsWithTheBowDown`
- `Sandbox_ShootsAtTheWeaponsCadence`
- `Sandbox_StartsIdleWithNothingInRange`
- `Sandbox_StopsAndShoots`
- `Scene_FollowsTheRangerWithTheRunCamera`
- `Scene_HasTheGamesFloatingStick`
- `Scene_IsOutOfTheBuild`

**Soulvail.Tests.PlayMode.RunBodyTests**

- `Run_ADirectPlayWearsTheFirstShownClassesBody`
- `Run_WearsTheBodyItsClassNames("character.gravecaller")`
- `Run_WearsTheBodyItsClassNames("character.ranger")`
