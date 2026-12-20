# Soulvail release and review checklist

[Google Play 1.0 scope](../GameDesign.md#google-play-10) records product decisions. [Harness progress](../../.amh/progress.md) tracks assigned work. Use the [current build guide](../../README.md) to start the game.

Keep [proposals for future review](../GameDesign.md#proposals-for-future-review) separate from the launch checks below.

## Work still to design or verify

- Design the third hero around The Sunscar. Keep the Oathbound melee test separate from the release roster.
- Check first clears and old saves when replacing the Beastmaster purchase shortcut. Preserve heroes already unlocked.
- Verify that defeating the first Jungle boss opens Arena and that Arena leaves Campaign Continue and its loadout intact.
- Review [each Relic](../GameDesign.md#143-relics) with the owner before implementation. Define challenge rewards and shop inventory. [Tune the economy](../GameDesign.md#economy-playtest) once all three heroes, Arena and Relics are playable.
- Rework the landscape interface and verify the [three reward placements and Supporter Pack](../GameDesign.md#launch-monetization). Confirm the Android application ID before release. The development build uses `com.soulvail.dev`.

## Local regression checks

These are checks to run when the affected features change. Passing results need fresh evidence. Start at Boot. Test Start writes to the ordinary local profile.

| Area | Check |
|---|---|
| Menu | Check Play, Continue, Heroes and Places. Rotate a hero, scroll details, verify lock conditions and choose a place. Inspect narrow screens and both landscape orientations. |
| First run | Start Jungle as Ranger on a fresh profile. Verify the tutorial teaches movement, stopping to fire, rolling through a warning and spending the first point. Check aim around cover and resuming from the paused tree. Compare the level 10 preview with the guided free path choice at 11. |
| Campaign healing | Verify each hero can recover health in both campaigns without a specialization, Relic or revive. Check that Continue preserves the saved health state. |
| Audio and settings | Check music, attacks, warnings, menu interactions and rewards. Adjust music and sound effects independently. Verify audio, controls, screen shake, haptics and performance preferences survive a restart. |
| Progression | Compare both places at stages 24 and 25. Stage 25 starts at level 30 with 29 points in Test Start. Spend nine on the base tree and twenty on one path. Check Auto/Manual, cooldowns and pause. |
| Save | Clear a non-final stage and enter the next. Quit and Continue. Check selected hero, place, stage, purchases and manual skills. Temporary effects must clear. Verify defeat and final victory retire the checkpoint. |
| Ranger | Check Volley and roll timing, Marksman traps and Killshot, Skirmisher moving fire and roll charges, Echo Archer shade targeting and cleanup. |
| Beastmaster | Check returning axes at cover, marks, Hound rescue and Wild Swap. Verify Packleader pets, Axe Master stacks and Soul Bond's transformation, mounting, dismount and recovery. |
| Jungle | Test Croaker, Mother Pitcher, Warlord, Thornheart, Gravemaw and the Apex. Check cover, phase changes, add cleanup, projectile warnings and stage 30 victory. |
| The Sunscar | Check stage 5–30 bosses and late enemy variants. Inspect overlapping warnings in sandstorms, Matriarch air/ground targeting, the King's leap, spin and returning scepter, and final victory. |

## Physical Android checks

- Verify startup on a real phone. A previous BlueStacks Vulkan crash is an emulator observation. See [Android troubleshooting](../Traps.md#10-android-build-and-device).
- Test simultaneous movement and skill input, left-handed layout, input latency, safe areas, hero scrolling and touch targets. Check telegraphs against cover and effects at normal phone scale.
- Check app interruption, process death and checkpoint recovery. Verify sound, haptics, screen sleep behaviour and playability while muted.
- Measure frame time, memory, heat and battery during dense fights and repeated runs on low-end and mid-range phones. Compare against the [device targets](../GameDesign.md#111-device-tiers). Check UI cost when opening menus, the tree and hero details.

## Earlier observations to reproduce

- The [Axe Master review](AxeMasterReview.md) recorded an intermittent Sunscar Test Start stall. Check repeated starts from Boot and re-entry after returning Home.
- Earlier Editor notes mention the Apex prewarm warning, the Warlord dissolve texture, pooled object positioning, projectiles at boundaries, invalid tree saves and a zero-spawn warning. Verify on the current revision before treating them as current defects.
- Status effects previously proposed for later review include regeneration, stat buffs and debuffs, and a boss status row. They have no assigned release milestone.

The old task ledger and full per-task observations remain in Git at `13599cf1`. For example, `git show 13599cf1:Docs/plan/OWED.md` retrieves the original playtest notes. Older source comments referring to ledger rows predate the current workflow.

