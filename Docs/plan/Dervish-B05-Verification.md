# B05 · Thousand Cuts and overlapping skills

23 December 2026 on main, parent `04554000`. [Scope](Dervish-Implementation.md#b05) · [B04 control](Dervish-B04-Verification.md) · [B02 appearance](Dervish-B02-Verification.md)

## Preview

Open the project in Unity 6000.3.23f1. From Edit Mode choose **Window → General → Test Runner → PlayMode**. Search for **BladedancerMotionTests** and run either **ThousandCutsAndOverlap("mode.jungle")** or **ThousandCutsAndOverlap("mode.sunscar")**. Keep Game view in landscape. Let the test return to Menu. It starts the sheltered run and needs no input.

The first three takes show the three ranks against one durable frog. Nine group takes follow, ordered by rank, each standing, running sideways and gliding. The test queues Dancing Blades, Fan of Blades and Thousand Cuts through the Manual slots with a Twin about to release. Watch for the forward Twin with Razor, the expanding Finale ring inside the continuing orbit, then the X in the final three takes. The test moves the player to a starting mark **between** takes, resets skill cooldowns and advances remaining lifetimes off camera. Within a take the real motor, Core, Animator and views drive the action. The review uses controlled senses, a staged warning and the regular Dervish HUD. Wall-clock preview time depends on the Editor.

| Recording | What to watch |
|---|---|
| [Jungle](../../art/Dervish/Review/B05-Jungle.mp4) and [Sunscar](../../art/Dervish/Review/B05-Sunscar.mp4) | 33 s each at 24 fps. Single target from 0 s, full overlap at 6 s, 15 s and 24 s for ranks 1–3. Rank 3 Glide begins at 30 s. |
| [Animation detail](../../art/Dervish/Review/B05-Detail.mp4) | 36 s at half speed, magnified Run and side cameras. Compare the wrists, foot contacts, landing and resumed strike. |
| [Overlap comparison](../../art/Dervish/Review/B05-Overlap.mp4) | 54 s. Two real-time loops beside one half-speed pass for each group take. Cropped from both arena recordings. |

The branch is isolated for review. There is no selectable specialization, permanent skill asset, catalog entry, new save field or path UI. B06a has not begun.

## Rules and tuning

[ThousandCuts](../../Assets/_Project/Core/Effects/ThousandCuts.cs) supplies the gate, active defaults and upgrades. [ThousandCutsDefinition](../../Assets/_Project/Game/Authoring/ThousandCutsDefinition.cs) converts the root to an on-cast effect and the two upgrades to source-owned modifiers. [DervishTreeTests](../../Assets/_Project/Tests/Game/Authoring/DervishTreeTests.cs) installs a temporary branch on the real tree, rejects level 19 and purchases each rank at level 20 while the catalog still excludes Bladedancer.

| Rank | Field radius | Sequence | Damage at 10 base before mitigation |
|---|---:|---|---:|
| 1 | 3 m | 8 cuts, 75 ms apart | 68 |
| 2 | 4.5 m | 12 cuts, same spacing | 102 |
| 3 | 4.5 m | 12 cuts and one X 150 ms after cut 12 | 147 |

- Auto uses Group Or Boss with Thousand Cuts enabled and threshold 5. Count legal targets in the ranked field or accept one vulnerable boss. The 16 s cooldown respects the standard 40% floor, runner gap and existing Manual rules. The four-slot test includes Crosswind. A single legal enemy is enough for a tap. Invalid, busy and overlapping self-casts cost nothing.
- [DervishCast](../../Assets/_Project/Core/Combat/DervishCast.cs) reserves 312.5 ms once. Reacquire on release within the normal 12 m weapon range. Prefer a legal boss by distance then ID, otherwise choose the densest enemy centre, nearest first and lowest ID on a tie. Losing every target during the gesture consumes the accepted cooldown and produces no field.
- [CutSequence](../../Assets/_Project/Core/Combat/CutSequence.cs) snapshots damage, rank and field centre at release. The first stroke lands immediately. Each deadline is relative to release, so a late frame processes the due beats once. Rotate through ascending live IDs, wrapping after the last and rechecking field, current reach, sight, guard, immunity and cover on every beat. Empty beats expire. Attack bearings advance by 137.5°. The X picks a vulnerable boss first, then the survivor closest to centre, breaking ties by ID. Both arms of the X share one hit.
- Ordinary cuts deal 0.85× weapon damage, the X 4.5×. All go through EnemySystem with direction. Only positive DamageResult.Applied emits an impact. An entirely absorbed temporary grant still spends that shield, separately from Aegis. Existing kill and XP handling applies once. No Flow, Trance or Rhythm credit comes from the cuts. Already launched projectiles, live orbit, Glide, steering and the shifted draw keep their own clocks. Clear cancels pending beats silently.

## V4–V6

The [Blender source](../../Tools/B05/cuts.py) bakes a separate 25-frame, 60 Hz generic action on the stock 40-bone rig. The leading wrist lifts, the other folds under it and both open on staggered diagonals. Hair, ribbons and sash trail the torso. Frame 19 is release. The existing masked cast layer leaves the hips and boots under locomotion or Glide. A resumed primary owns its exact release frame even on a late tick. Recovery blends out over up to 100 ms. The two fans, sockets, body, materials, layer count, movement and protection windows are unchanged.

**V4.** [BladePoseSamples](../../Assets/_Project/Tests/PlayMode/Support/BladePoseSamples.cs) recorded the live Jungle skin and both rigid fans at 120 Hz with AlwaysAnimate. Twelve takes × 180 frames × 212 pairs give 457,920 comparisons over 2,160 poses. Each includes preparation, opening, recovery and subsequent attacks. The [sweep](../../Tools/B04/sweep.py) uses the B02 labels, DA04 triangle kernel and one 0.87 scale factor. Minimum separations in mm across both hands follow.

| Rank | Fans | Fan to head | Fan to hair | Fan to guard | Boots apart | Sole to floor |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 203.703 | 204.601 | 24.755 | 361.469 | 8.331 | 2.027 |
| 2 | 203.703 | 204.600 | 24.644 | 365.531 | 8.302 | 2.027 |
| 3 | 203.714 | 204.600 | 24.644 | 378.350 | 8.266 | 2.028 |

The tightest fan pair occurred during rank 1 Glide at frame 117. The closest boot pair was rank 3 running at frame 176. The minimum floor reading was rank 1 Glide recovery at frame 262. Contact was confined to the eight intended finger curls and attached clothing/body joins. No new grip, boot or blade penetration was observed. Local `Builds/B05/Geometry/minima.csv` records frames and times. The sampled poses precede the visual-only colour and hit-flash correction. The 69 inherited floor exceptions outside these takes remain open.

**V5.** [DervishAnimatorTests](../../Assets/_Project/Tests/Game/Views/DervishAnimatorTests.cs) samples 16 headings and their midpoints at 72 intervals, 128 support headings on each foot at 3.1 and 3.41 m/s, and 60 turning frames per rank. Each rank measured 2.817631 mm peak planted drift over 512 windows and 0.273 mm peak track error at 0.16632 m spacing and 1.71072 m travel. The old D13 comparison recorded 1.43 mm sole clearance and 118.9 mm boot gap on the previous proportions. These measurements use the approved DA10 silhouette and B02 fittings. Compare the moving, retreat, turn and airborne coverage with [D13 stride](../../art/Dervish/Review/D13-Stride.png).

**V6.** [DervishMotionTests](../../Assets/_Project/Tests/PlayMode/DervishMotionTests.cs) measured 16 casts per rank across 1.4, 1.6, 2 and 20 attacks/s and 5, 10, 25 and 50 ms steps. Each rank logged 156 primary strokes and one simultaneous cast and primary release. The fixture checks actual release bones against reference clips, target reversal and loss, frozen poses, charge retention, Clear and Glide at 12%, 54% and 96%. Existing cases cover late hits, interrupts, Trance, the last Twin and return to Right. [BladedancerMotionTests](../../Assets/_Project/Tests/PlayMode/BladedancerMotionTests.cs) checks all ranks with five Rhythm stacks and Mastery at 1.75/s, 14 Fan flights, five orbiters, three Razors and a forward Finale during the sequence. Each arena produced 132 cut impacts across the twelve takes including four X finishes.

**Readability.** The first recording showed a white silhouette on a lone target because 80 ms damage flashes outlasted the 75 ms inter-hit gap. Intermediate cuts now return the body to its live warning colours immediately. The first cut and heavy X retain their flash. A dark teal lip, cyan outline and white centre keep the cuts visible over bright impacts. The X gets a split halo and four outward shards. It stays at the chosen victim, distinct from Crosswind’s two travelling arcs. The protection outline still matches the Core flag.

**Resources.** Fourteen preallocated marks cover all 13 hits on one late tick plus the previous finishing tail. The next cast needs its own 312.5 ms gesture and cannot start until the sequence finishes. The cuts share the existing wind mesh and add no projectile slots. The stress fixture warmed 1,024 ticks, then ran 4,096 ticks at 64 Hz with eight targets, 20/s base attack rate, 125 ms test cooldowns, Razor and Rhythm. It recorded 41 sequences, a 37-flight peak and no managed allocations in the measured Core loop. This does not measure phone rendering or battery cost.

The final 1,584 Run frames and 864 detail frames use the simulation clock. The warning check counts orange pixels in a fixed 130 × 109 crop as a screening aid. Both minima occurred in rank 3 running frame 27, with 1,925 Jungle and 2,585 Sunscar pixels. At that instant the Fan volleys and several enemy flashes merge over part of the upper rim. The lower rim and fill remain visible. At close range several blade tips briefly merge. Each arena recorded 222 orbit contacts and at most 3,580 vertices in the wind batch, inside its 8,192 preallocation. These are controlled Editor samples. They cannot establish readability in every crowd, physical touch handling, thermal performance or GPU cost.

## Focused checks

The risk is concentrated in Dervish scheduling, triggers, the Manual runner, guards, existing projectile and passive interactions, level gating, the Animator and hit feedback. Checks cover those callers, including the shared warning restoration and the extracted visual fixture. No campaign, save schema, roster or release configuration changed. Full suites and device runs were outside this step.

The pinned Windows Editor ran in batch on the unlocked project. The job prefixes below identify local `Logs/UnityChecks/<job>/results.xml`. Times are UTC. All runs had zero inconclusive and zero skipped cases.

| Job | Scope | Submitted → XML start | Total | Passed | Failed |
|---|---|---|---:|---:|---:|
| 816d7 | EditMode tree and Animator | 11:59:39 → 12:00:17 | 48 | 47 | 1 |
| 65a52 | EditMode cuts and Animator | 12:01:24 → 12:01:50 | 48 | 47 | 1 |
| 2f712 | PlayMode DervishMotion and BladedancerMotion | 12:03:31 → 12:03:53 | 85 | 82 | 3 |
| 4b207 | PlayMode overlap and 120 Hz bake | 12:06:34 → 12:07:07 | 2 | 2 | 0 |
| 937ab | Focused EditMode | 12:10:44 → 12:13:46 | 360 | 359 | 1 |
| f2c66 | EditMode ThousandCutsTests with shield and airborne cases | 12:15:00 → 12:15:19 | 15 | 15 | 0 |
| a6a9a | Final PlayMode overlap and capture | 12:15:25 → 12:15:39 | 2 | 2 | 0 |
| Callers | PlayMode DervishVisual, WindGlideMotion and MidDrawDamage | 12:17:23 → 12:17:40 | 27 | 27 | 0 |

**Final scope** · 361/361 EditMode, 104/104 PlayMode, zero failed, inconclusive or skipped. EditMode takes the 346 other cases from 937ab and replaces its entire ThousandCutsTests fixture with the 15 cases from f2c66. PlayMode uses the latest result per full name across 2f712, a6a9a and local `Builds/B05/Callers.xml`. That gives 83 DervishMotion, 13 DervishVisual, six WindGlideMotion and two BladedancerMotion cases. The last run used the pinned batch Editor directly to include the MidDrawDamage method filter. The format gate, whitespace check and four FFmpeg decodes passed.

### Corrections during verification

- The first compile (b516b) caught a missing operand in the gate fixture. Corrected before the first XML.
- 816d7 and 65a52 failed `DervishAnimatorTests.GenericTakes_BindToTheApprovedHierarchyWithoutEventsOrIK`. The test assumed 60 frames and 401 bindings for every new action. The dedicated clip spans 25 frames. After adding sash follow-through Unity imported 377 bindings. The test checks four rotation channels per active mask transform, duration, path resolution, controller reference, loop flag and event count. Passed in 937ab.
- 2f712 failed `BladedancerMotionTests.ThousandCutsAndOverlap("mode.jungle")` and `("mode.sunscar")`. The setup waited until the last Twin draw before its 18-frame prelude, releasing Finale before the orbit. Aligning the prelude with the penultimate Twin recovery fixed both. The same run failed `DervishMotionTests.MidDrawDamage_OnlyDirectHpLossFlinchesAndTheNextCutStaysOnBeat("Blocked",True)` on an unexpected pipeline log from a concurrent Unity status query. The entire method passed without a concurrent query.
- 937ab failed `ThousandCutsTests.ShieldAndPhase_OneAppliedHitThenNoMakeupOrSecondCastBeforeTheX`. The fixture mistook a granted shield for Aegis. Its replacement `GrantedShieldAndPhase_NoMakeupOrSecondCastBeforeTheX` verifies 10 → 1.5 → 0 granted shield, the immunity gap and 43.5 HP loss from the X. It passed alongside a new hidden Vulture case. No change to damage or shield accounting.

### Reproduce

Run from the root of an unlocked project. For video regeneration use the B04 [media tools and label export](Dervish-B04-Verification.md#reproduce). The clip is checked in. To rebuild it separately use Blender 4.1 factory startup, `PYTHONHASHSEED=0` and `--background --factory-startup --python-exit-code 1 --python Tools/B05/cuts.py`.

```powershell
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ThousandCutsTests BladePatternTests DancingBladesTests DervishAnimatorTests DervishTreeTests BladedancerPassiveTests PerfectRhythmTests DervishPassiveTests DervishFlowTests DervishAllocationTests CrescentDanceTests CrescentWaveTests CrosswindTests CrosswindTriggerTests SkillRunnerTests WindGlideTests WindBarrierTests PathInstallTests EnemyHitFeedbackTests GuardFromSourceTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode DervishMotionTests DervishVisualTests WindGlideMotionTests
$env:SOULVAIL_CAPTURE = "$pwd/Builds/B05/Final"
$env:SOULVAIL_BLADE_BAKE = "$pwd/Builds/B05/Geometry"
try {
    dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode BladedancerMotionTests
} finally {
    Remove-Item Env:SOULVAIL_CAPTURE, Env:SOULVAIL_BLADE_BAKE
}
python -B Tools/B04/sweep.py Builds/B05/Geometry 180 12
python -B Tools/B05/review.py sheet warning movie
```
