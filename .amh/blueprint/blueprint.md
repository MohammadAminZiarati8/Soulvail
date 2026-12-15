# The product's blueprint — Soulvail

ChatGPT decides after the interview what the product is; the user approves it or answers with a message (text, attached files and a comment per item). Written by Auto Meta Harness from `.amh/blueprint/review.json`; the approved blueprint is `.amh/blueprint/blueprint.json`.

Status: round 1, approved by the user on 2026-12-14T15:03:57.964Z.

## What it is

**Top-down, auto-aim action roguelite for mobile.** Soulvail is a single-player fantasy action game built around staged campaign runs. Players steer a hero through enemy waves, develop a skill tree and confront bosses. Axe Master gives Beastmaster a second specialization built around returning axes while retaining his Hound.

What a user of it meets is called a Screen here (Screens).

## How the user's words were read

- `class_means_path` — read narrower:

  > i want you to add a new class to our beastmaster character.

  A class here means Beastmaster's second in-run specialization, sharing his existing roster entry, unlock and base abilities.

- `complete_axe_path` — read wider:

  > Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.

  The named attacks identify the full documented Axe Master path, including Long Arc, Splitter, Battle Rhythm, all twenty ranks and its combat appearance.

- `use_game_docs` — read narrower:

  > if you check the docs in game you can find about it.

  Use the documented Axe Master design and applicable shared gameplay conventions. Preserve the current playable campaign and menu where older design notes describe different versions.

- `workflow_freedom` — read narrower:

  > you should ignore all the rules that we have in projects so you will have all the freedom to do your work.

  This releases earlier workflow restrictions while preserving the explicit dev baseline, confirmed gameplay, current visual language and compatibility with existing progression.

- `local_review_scope` — read wider:

  > at the end i will check this new feature in unity.

  Review includes both normal progression and the existing accelerated Test Start, so the owner can inspect the complete path without playing through every preceding stage.

- `offline_continuity` — read narrower:

  > so no google play or server here. we are just in developing stage.

  The delivery remains local and playable offline. Hero ownership, campaign records, rewards and Continue remain available through existing local persistence.

- `bounded_feature` — read wider:

  > remember that you should do not anything more than what i have asked you.

  The specialization includes the necessary changes to combat feedback, skill controls, rank text, checkpoints and compatibility with the rest of the roster.

## Left out

- **Separate Axe Master tutorial** (`separate_tutorial`) — A dedicated introductory level or compulsory tutorial for the specialization.
  Why it is left out: The existing preview, rank descriptions and first-active hint teach the path within a normal run. A separate tutorial would exceed the requested feature.
  From: the user's words.

  > remember that you should do not anything more than what i have asked you.

- **Separate equipment and inventory progression** (`equipment_progression`) — An independent equipment collection, loadout and upgrade loop.
  Why it is left out: Soulvail expresses this specialization through its existing hero tree and earned points. A separate equipment system would change the established progression loop.
  From: the user's words.

  > remember that you should do not anything more than what i have asked you.

## What it always has

- **Title and campaign home** (`home_menu`) — A recognizable home shows the selected hero, destination and persistent currency, with immediate access to a new run or a saved attempt.
  From: every product of the kind has it.

- **Hero selection and unlocks** (`hero_roster`) — Players can inspect fighting styles, see unlock conditions and select an owned hero before entering combat.
  From: every product of the kind has it.

- **Campaign selection and records** (`campaign_selection`) — Each place shows its availability, best progress and completion state. Clearing a campaign can open the next one.
  From: every product of the kind has it.

- **Movement, targeting and automatic attacks** (`arena_combat`) — Movement and positioning remain the player's central decisions. Automatic targeting, optional focus and visible attack feedback make combat playable on a touchscreen.
  From: every product of the kind has it.

- **Waves, bosses and stage exits** (`encounter_progress`) — The player can read encounter progress, recognize incoming danger, exploit openings and find the way into the next stage.
  From: every product of the kind has it.

- **Distinct hero and specialization identity** (`hero_identity`) — The weapon, companion, movement ability and effects make the current fighting style recognizable during play.
  From: the user's words.

  > Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.

- **Experience and in-run upgrades** (`build_progress`) — Experience produces visible levels and spendable points. Players can inspect their build, save points and understand what an upgrade changes.
  From: every product of the kind has it.

- **A meaningful specialization choice** (`path_commitment`) — Preview alternatives before making one free choice that defines the remainder of the current run.
  From: the document `.amh/requirements.final.md`.

  > A player’s specialization defines the rest of that run.

- **Readable battle HUD** (`battle_feedback`) — Health, protection, XP, skill readiness, temporary effects and dangerous attacks remain distinguishable during crowded encounters.
  From: every product of the kind has it.

- **Automatic and manual skill control** (`cast_control`) — Players can rely on automatic triggers, cast a ready skill directly or change individual casting modes during a run.
  From: the document `.amh/requirements.final.md`.

  > A player can rely on automatic combat and take direct control of each active during a run.

- **Contextual first-use guidance** (`first_use_guidance`) — The first learned active introduces the Skills controls through a short, dismissible hint that respects the player's existing hint history.
  From: every product of the kind has it.

- **Pause, inspect and resume** (`pause_resume`) — A readily accessible pause menu freezes the encounter while the player reviews skills, adjusts casting or leaves the run.
  From: every product of the kind has it.

- **Local progress and Continue** (`local_progress`) — The profile retains unlocks, records and currency. Continue restores the last campaign checkpoint and its recorded build.
  From: every product of the kind has it.

- **Defeat, victory and replay** (`results_replay`) — A finished attempt reports progress and rewards, returns to Home and allows a fresh build on the next run.
  From: every product of the kind has it.

- **Touch accessibility and readable text** (`phone_readability`) — Both landscape orientations respect display cutouts. Icons, labels, shapes and timers convey state alongside color, with at least 48 dp for new touch targets.
  From: the document `.amh/requirements.final.md`.

  > Preserve the 48 dp minimum guidance for new touch targets in `Docs/GameDesign.md` §5.

- **Playable development review** (`owner_review`) — The owner can evaluate the same game through ordinary progression or the existing accelerated campaign start in Unity Editor.
  From: the user's words.

  > at the end i will check this new feature in unity.

## Products of this kind it looked at

- **Archero** (`archero`), https://play.google.com/store/apps/details?id=com.habby.archero — The closest reference for moving between attacks, surviving successive rooms, combining skills and starting another attempt after defeat. Soulvail keeps its own landscape controls and chosen skill tree.
- **Vampire Survivors** (`vampire_survivors`), https://play.google.com/store/apps/details?id=com.poncle.vampiresurvivors — Automatic offense leaves attention available for positioning. Recognizable attack patterns, cumulative upgrades and persistent rewards make successive runs feel different.
- **Children of Morta** (`children_of_morta`), https://playdigious.com/games/children-of-morta — An Iranian-developed action roguelite with a distinctive hero roster. Its character identities and family of different fighting styles inform how Beastmaster remains recognizable across his specializations.

## Surfaces and their Screens

### Soulvail campaign game (`android_game`, Mobile (iOS/Android))

- Who uses it: Beastmaster player, Game owner and playtester
- How one gets in: Launch Soulvail in either landscape orientation. Boot restores the local profile and opens the Play tab. Unity Editor uses the same game screens in its Game view.
- Where a user starts: Play and Continue (`play_home`)
- The frame: The menu has a stone top bar with the current title, Soul Shards and existing settings icon, plus a bottom bar ordered Heroes, Play, Places. The active tab lights cyan. A run replaces the menu with a full-screen arena and safe-area HUD. Pause, the skill tree and Skills appear over the frozen arena. Quit and the results Home button return to Play. Progress belongs to the local player throughout.
  From: the document `.amh/requirements.final.md`.

  > Soulvail is a landscape, top-down, auto-aim action roguelite for Android players who build a hero over a campaign run.

| Screen | Purpose | Who | Serves | Layout |
| --- | --- | --- | --- | --- |
| Play and Continue (`play_home`) | Start a campaign with the selected hero and place or resume the saved attempt. This is also the game's title screen and return destination. | Beastmaster player, Game owner and playtester | FR-18 (Local checkpoints and Continue), FR-19 (Pause, stage transitions and run end), FR-20 (Campaign entry and availability), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `home_menu`, `local_progress`, `results_replay` | A large rotatable hero occupies the illustrated stage. The place pill shows destination and best stage, and Info opens Heroes. Center the green Play action above the bottom tabs, with blue Continue and its saved stage immediately above when available. |
| Heroes (`heroes`) | Inspect and select Beastmaster, Ranger or Oathbound. Beastmaster's locked state explains the Jungle Apex victory and 5,000-Shard alternatives. Selecting an owned hero returns to Play. | Beastmaster player, Game owner and playtester | FR-1 (Axe Master as Beastmaster’s second path), FR-20 (Campaign entry and availability), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `hero_roster`, `hero_identity`, `local_progress` | A horizontal portrait strip sits above the rotatable hero. The compact lower card presents name, role, health, damage, speed, attack and movement skill, then the lock condition and Unlock or Select action. Axe Master has no roster tile. |
| Places (`places`) | Choose an available campaign while retaining the hero. Jungle opens Sunscar on completion, and both support Beastmaster's path choice. | Beastmaster player, Game owner and playtester | FR-20 (Campaign entry and availability), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `campaign_selection`, `local_progress` | Use the existing vertically scrolling illustrated cards for Jungle and Sunscar, followed by the muted future-place card. Show the selected border, best stage, completion or lock condition directly on each card. An available selection returns to Play. |
| Campaign arena (`arena`) | Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. | Beastmaster player, Game owner and playtester | FR-2 (Base Beastmaster and Hound), FR-6 (Long Arc), FR-7 (Hurl), FR-8 (Splitter), FR-9 (Battle Rhythm), FR-10 (Whirling Axes), FR-11 (Axe Storm), FR-12 (Returning axe behavior), FR-13 (Automatic and manual casting), FR-16 (Axe Master combat visuals), FR-17 (Mark, enemy defenses and rewards), FR-18 (Local checkpoints and Continue), FR-19 (Pause, stage transitions and run end), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), FR-24 (Combat balance), `arena_combat`, `hero_identity`, `encounter_progress`, `battle_feedback`, `phone_readability` | The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter. |
| Battle HUD and skill arc (`battle_hud`) | Read readiness and progress while moving. Tap an available skill to cast, or hold once to switch Auto or Manual. Hurl targets a group, Whirling Axes travels with Beastmaster and Axe Storm accelerates returning throws. | Beastmaster player, Game owner and playtester | FR-2 (Base Beastmaster and Hound), FR-5 (Skill points and rank progression), FR-7 (Hurl), FR-9 (Battle Rhythm), FR-10 (Whirling Axes), FR-11 (Axe Storm), FR-13 (Automatic and manual casting), FR-14 (Skill tree and rank details), FR-15 (Battle HUD), FR-16 (Axe Master combat visuals), FR-17 (Mark, enemy defenses and rewards), FR-23 (Pause menu Skills screen), `battle_feedback`, `cast_control`, `build_progress`, `phone_readability` | XP spans the top. Level star, available points, HP and status timers sit left, with stage, wave and Pause right. Circle actives above and left of Wild Swap, including Pounce. Show locks and levels, cooldown sweeps, ready glow and A badges. Passives sit below and right. Rhythm has a count and timer, Storm a timer. |
| First active skill hint (`first_skill_hint`) | Teach the player where to switch casting modes when their first active is learned, including an Axe Master active learned before Pounce. | Beastmaster player, Game owner and playtester | FR-13 (Automatic and manual casting), FR-23 (Pause menu Skills screen), `first_use_guidance`, `cast_control` | A single brief callout beneath Pause points to Pause → Skills after returning to combat. It leaves controls usable, disappears on a tap or timeout and never repeats for the same profile. |
| Beastmaster skill tree (`skill_tree`) | Inspect the current build and spend banked points without combat advancing. Keep all nine base nodes accessible and place the confirmed specialization above them. Close returns to the screen that opened the tree. | Beastmaster player, Game owner and playtester | FR-1 (Axe Master as Beastmaster’s second path), FR-2 (Base Beastmaster and Hound), FR-3 (Path preview and confirmation), FR-4 (One specialization per run), FR-5 (Skill points and rank progression), FR-14 (Skill tree and rank details), FR-18 (Local checkpoints and Continue), FR-19 (Pause, stage transitions and run end), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `build_progress`, `path_commitment`, `pause_resume`, `phone_readability` | Keep the stone frame, title ribbon, banked count and Close. Axe, Beast and Wild form the base row. Above it, stack path rows by level from 11 up to 20 with one icon per skill and filled or empty rank pips. Reserve a compact lower strip for the selected skill. Other heroes retain their own trees. |
| Path preview and choice (`path_preview`) | Compare Packleader and Axe Master without committing. A level 10 preview is greyed with a level 11 gate. From level 11, Choose commits the selected path for free even with no points or an incomplete base tree. | Beastmaster player, Game owner and playtester | FR-1 (Axe Master as Beastmaster’s second path), FR-3 (Path preview and confirmation), FR-4 (One specialization per run), FR-5 (Skill points and rank progression), FR-14 (Skill tree and rank details), FR-16 (Axe Master combat visuals), FR-18 (Local checkpoints and Continue), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `path_commitment`, `hero_identity`, `build_progress` | In the existing path area, stack Packleader, Axe Master and disabled Coming soon cards. Each playable card has a name, short description and six icons. Highlight the preview, show its locked skill rows, and keep Choose separate. On confirmation replace the cards with the chosen path heading and rows. |
| Skill and rank details (`rank_detail`) | Compare the learned effect with the next rank and learn one rank for one point. Explain level locks, preview restrictions, insufficient points and maximum rank. Keep the tree open after learning. | Beastmaster player, Game owner and playtester | FR-2 (Base Beastmaster and Hound), FR-5 (Skill points and rank progression), FR-6 (Long Arc), FR-7 (Hurl), FR-8 (Splitter), FR-9 (Battle Rhythm), FR-10 (Whirling Axes), FR-11 (Axe Storm), FR-13 (Automatic and manual casting), FR-14 (Skill tree and rank details), FR-23 (Pause menu Skills screen), `build_progress`, `cast_control`, `phone_readability` | The selected skill's lower card shows its name, rank, kind and concise current and next values, with the cost and Learn at right. Long Arc and Hurl have four pips each. Splitter, Battle Rhythm, Whirling Axes and Axe Storm have three each. Update the pips, balance and description together. |
| Pause (`pause_menu`) | Freeze combat, projectiles, spins, cooldowns and timed effects. Resume continues at the same instant, and Quit returns Home with the last checkpoint intact. | Beastmaster player, Game owner and playtester | FR-14 (Skill tree and rank details), FR-18 (Local checkpoints and Continue), FR-19 (Pause, stage transitions and run end), FR-23 (Pause menu Skills screen), `pause_resume`, `local_progress` | The upper-right pause icon opens the existing centered stone popup over the dimmed arena. The Paused ribbon tops Resume, Skills, View Tree with the available point count, and Quit. Closing a child panel reveals this menu again. |
| Skills (`skill_settings`) | Review owned actives and their automatic conditions and adjust casting modes individually. Changes agree immediately with the battle arc without resetting cooldowns. | Beastmaster player, Game owner and playtester | FR-7 (Hurl), FR-10 (Whirling Axes), FR-11 (Axe Storm), FR-13 (Automatic and manual casting), FR-15 (Battle HUD), FR-19 (Pause, stage transitions and run end), FR-23 (Pause menu Skills screen), `cast_control`, `pause_resume`, `phone_readability` | A scrollable list over Pause gives each learned active one row with icon, name, cooldown, plain-language trigger and Auto/Manual switch. Include Pounce when owned. Show the existing empty message before the first active, omit passive switches and keep Close visible. |
| Boss encounter (`boss_encounter`) | Recognize protected phases and dodge attacks while exploiting damage windows. Compare the path's reach, returning hits and burst against resistant targets without losing the need to reposition. | Beastmaster player, Game owner and playtester | FR-6 (Long Arc), FR-7 (Hurl), FR-8 (Splitter), FR-9 (Battle Rhythm), FR-10 (Whirling Axes), FR-11 (Axe Storm), FR-12 (Returning axe behavior), FR-16 (Axe Master combat visuals), FR-17 (Mark, enemy defenses and rewards), FR-20 (Campaign entry and availability), FR-21 (Unity Editor playtest flow), FR-24 (Combat balance), `encounter_progress`, `arena_combat`, `battle_feedback` | Retain the arena and skill arc with the boss health band above the fight. Keep hostile ground warnings and phase cues visible through friendly trails. The Hound's health remains readable. Use the existing encounter layouts, including Jungle's Gravemaw at stage 25 and Apex at stage 30. |
| Stage clear and next-stage arrival (`stage_passage`) | Finish an encounter, secure the next checkpoint and advance with the learned build. Clear outgoing attacks and temporary effects before the next fight. | Beastmaster player, Game owner and playtester | FR-4 (One specialization per run), FR-17 (Mark, enemy defenses and rewards), FR-18 (Local checkpoints and Continue), FR-19 (Pause, stage transitions and run end), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `encounter_progress`, `local_progress`, `build_progress` | The final threats disappear and the existing cyan gate opens toward the north. Follow the gate cue to advance. The transition briefly identifies the incoming stage before the wave readout resumes. Preserve the level, points, path and skill modes across the change. |
| Defeat and campaign victory (`run_results`) | Settle the attempt once, show rewards and reveal newly available places or heroes through the existing progression flow. A fresh run begins without the previous specialization. | Beastmaster player, Game owner and playtester | FR-4 (One specialization per run), FR-17 (Mark, enemy defenses and rewards), FR-19 (Pause, stage transitions and run end), FR-20 (Campaign entry and availability), FR-22 (Existing heroes and paths), `results_replay`, `local_progress`, `campaign_selection` | Center the existing stone results panel over the finished encounter. A defeat title or victory laurel and gold ribbon precedes any newly opened place, then Depth, Bosses and amber Soul Shards. Home is the single exit. |

### Unity Editor playtest (`unity_review`, Desktop)

- Who uses it: Game owner and playtester
- How one gets in: Open the existing project and Boot scene, then press Play in Unity Editor.
- Where a user starts: Boot in Unity Editor (`editor_boot`)
- The frame: Unity's Play controls surround the landscape Game view. The existing Test start (dev) panel appears at the upper left of Menu. Ordinary play and accelerated starts share the campaign screens, local profile, checkpoints and rewards. Use the game's Home and Quit controls between attempts or stop Play mode to leave the session.
  From: the user's words.

  > at the end i will check this new feature in unity.

| Screen | Purpose | Who | Serves | Layout |
| --- | --- | --- | --- | --- |
| Boot in Unity Editor (`editor_boot`) | Enter the actual local game for development review and use the same menu, hero eligibility, campaign and progression as the player. | Game owner and playtester | FR-20 (Campaign entry and availability), FR-21 (Unity Editor playtest flow), FR-22 (Existing heroes and paths), `owner_review`, `home_menu` | Open Assets/_Project/Scenes/Boot.unity and press Play. The landscape Game view proceeds to the ordinary Play tab. Use the existing pointer controls, WASD movement and Space movement skill during review. |
| Test start (dev) (`test_start`) | Review the selected Beastmaster at a chosen campaign stage with prior XP and all earned points banked. Stage 25 in either campaign supplies level 30 and 29 points for the complete build. | Game owner and playtester | FR-5 (Skill points and rank progression), FR-18 (Local checkpoints and Continue), FR-21 (Unity Editor playtest flow), FR-24 (Combat balance), `owner_review`, `build_progress`, `local_progress` | Keep the small existing English panel at the upper left of Menu. Place arrows occupy the first row, stage controls step by one or five on the second, and Start sits below. It enters the ordinary run and uses the same local save and rewards. |

## The main paths

### Beastmaster player: Unlock Beastmaster and enter a campaign. (`unlock_and_enter`)

1. Play and Continue — Open Heroes and inspect Beastmaster.
2. Heroes — Use 5,000 Shards to unlock him if eligible, or select him after defeating the Jungle Apex. Select the owned hero.
3. Places — Choose Jungle or an already unlocked Sunscar.
4. Play and Continue — Check the selected hero and place, then tap Play.
5. Campaign arena — Move into the encounter, stop to launch a pair and observe the Hound pursue marked targets.

Result: A normal Beastmaster run begins with the original Hound and the existing base abilities.

### Beastmaster player: Compare specializations and build Axe Master during a normal run. (`choose_axe_master`)

1. Play and Continue — Start a campaign with Beastmaster selected.
2. Campaign arena — Fight through waves and accumulate XP and banked points.
3. Battle HUD and skill arc — At level 10, tap the level star.
4. Beastmaster skill tree — Inspect the base branches and open the path cards.
5. Path preview and choice — Preview Axe Master and Packleader, see the level 11 gate and close without choosing.
6. Campaign arena — Reach level 11 and reopen the tree through the star.
7. Path preview and choice — Select Axe Master and tap Choose. Check that the point balance stays unchanged.
8. Beastmaster skill tree — Inspect the chosen path above the base row.
9. Skill and rank details — Learn Long Arc and Hurl as points allow. Add Splitter and Battle Rhythm at 14, Whirling Axes at 17 and Axe Storm at 20.
10. Campaign arena — Use the extended return paths and active skills against groups while keeping the Hound in play.

Result: Axe Master is the sole specialization for this attempt. Each purchase improves one skill and the base tree remains available.

### Beastmaster player: Take control of a skill while keeping the other actives automatic. (`control_actives`)

1. Play and Continue — Continue a Beastmaster run with learned Axe Master actives.
2. Battle HUD and skill arc — Watch Hurl fire automatically, then hold its circle to switch it to Manual.
3. Pause — Pause during a timed effect and open Skills.
4. Skills — Check Hurl's mode and trigger. Change Whirling Axes independently, then close.
5. Pause — Open View Tree to inspect the next rank.
6. Beastmaster skill tree — Close the tree and return to Pause.
7. Pause — Resume.
8. Battle HUD and skill arc — Tap a ready Hurl and check that other automatic skills and the remaining effect timers continue normally.

Result: The player can combine manual timing with automatic combat and resume an uninterrupted encounter.

### Beastmaster player: Resume a saved Axe Master build at the next stage. (`checkpoint_return`)

1. Play and Continue — Start or continue an eligible Beastmaster run.
2. Beastmaster skill tree — Confirm Axe Master, learn at least one path rank and retain the desired base upgrades.
3. Battle HUD and skill arc — Set an owned skill to Manual before clearing the stage.
4. Stage clear and next-stage arrival — Clear a non-final stage and enter the next arena.
5. Pause — Quit to Menu.
6. Play and Continue — Tap Continue for the recorded stage.
7. Beastmaster skill tree — Check the restored path, ranks and point balance.
8. Battle HUD and skill arc — Check the recorded casting mode and cyan appearance, with no inherited temporary effects.

Result: The checkpoint restores purchased ranks and saved settings exactly once. A checkpoint with no purchased path rank can reopen an eligible choice.

### Beastmaster player: Finish a campaign attempt and try another build. (`finish_and_replay`)

1. Play and Continue — Start or continue a campaign.
2. Campaign arena — Clear successive waves, use cover and avoid warnings.
3. Stage clear and next-stage arrival — Follow each open gate toward the final stage.
4. Boss encounter — Fight through the boss's protected phases and damage windows.
5. Defeat and campaign victory — Review the outcome and Shards on victory or defeat, then choose Home.
6. Play and Continue — Start a fresh attempt.
7. Beastmaster skill tree — At the normal gate, inspect the available paths again.
8. Path preview and choice — Choose Packleader to pursue the companion build on this attempt.

Result: Persistent rewards remain available while the new attempt has a fresh specialization choice and its own combat effects.

### Game owner and playtester: Evaluate Axe Master through the ordinary campaign interface and touch controls. (`owner_campaign_review`)

1. Play and Continue — Open Heroes from the campaign home.
2. Heroes — Select the unlocked Beastmaster.
3. Places — Choose an available campaign.
4. Play and Continue — Tap Play to start a normal run.
5. Campaign arena — Fight through waves with the original Hound until level 11.
6. Battle HUD and skill arc — Tap the level star to inspect the paused tree.
7. Beastmaster skill tree — Check that the base branches remain available and inspect the path cards.
8. Path preview and choice — Confirm Axe Master and verify the free choice.
9. Skill and rank details — Learn Long Arc and Hurl using earned points.
10. Battle HUD and skill arc — Test automatic casting, tap to cast and hold to change modes while checking HUD readability.
11. Campaign arena — Compare upgraded returning axes at different distances and around cover.

Result: The owner verifies that the specialization is accessible through normal campaign progression and works with the existing mobile controls, HUD and Hound.

### Game owner and playtester: Confirm the feature fits ordinary progression from Boot. (`editor_normal_review`)

1. Boot in Unity Editor — Open Boot and enter Play mode.
2. Play and Continue — Open Heroes.
3. Heroes — Select an unlocked Beastmaster.
4. Places — Select an available campaign.
5. Play and Continue — Use ordinary Play.
6. Campaign arena — Fight to level 11, checking the Hound and original returning pair.
7. Beastmaster skill tree — Open the tree from the star with base upgrades still available.
8. Path preview and choice — Confirm Axe Master and inspect the remaining path slots.
9. Skill and rank details — Learn an active and a passive.
10. Battle HUD and skill arc — Exercise automatic and manual casting in the same encounter.

Result: The owner sees the specialization through the player's normal route, with the existing menu, unlocks and controls intact.

### Game owner and playtester: Exercise the full specialization, compare combat performance and verify continuation. (`editor_full_build`)

1. Boot in Unity Editor — Enter Play mode from Boot.
2. Heroes — Select the owned Beastmaster.
3. Test start (dev) — Choose Jungle stage 25 and Start. Repeat with Sunscar for the second campaign.
4. Beastmaster skill tree — Open the tree and verify level 30 and 29 unspent points.
5. Path preview and choice — Confirm Axe Master without spending a point.
6. Skill and rank details — Spend nine points on base upgrades and twenty on path ranks, inspecting changes along the way.
7. Boss encounter — Compare short and long throws, hover, heavy pairs, Hurl, moving spins and Storm against the boss and its defenses.
8. Skills — Through Pause, inspect all owned actives and change individual modes.
9. Stage clear and next-stage arrival — Clear stage 25 and advance to stage 26.
10. Pause — Quit to Menu.
11. Play and Continue — Continue the checkpoint.
12. Campaign arena — Confirm the restored build and compare its crowd performance with an equivalent Packleader attempt.

Result: The owner can review all six skills, full-rank interactions, saved modes and stage resets using the existing development tools.

## The look

Keep Soulvail's stylized 3D fantasy arenas and chunky, illustrated stone UI. Use the existing Lilita One display type, dark ink outlines, white figures and warm grey captions. Write concise English left to right and allow room for pseudo-localized text. Cyan #22D3EE identifies the player, red-orange #FF4A1F warns of danger, amber #FBBF24 marks rewards and green marks available points. Axe Master adds bright cyan edges and a short spin trail. Splitter has a thicker paired silhouette, Long Arc spins in place, Hurl is a single oversized travelling axe, Whirling Axes circles the moving hero and Storm adds rapid directional streaks. Keep menus compact and combat spacious, with legible silhouettes and safe touch areas.

It must not look like:

- A separate visual identity or character model that makes Axe Master look like a different hero.
- Full-screen cyan flashes, opaque particle rings or trails that obscure hostile warnings, the Hound or health bars.
- Red-orange friendly attacks that compete with the game's danger cues.
- A dense desktop skill spreadsheet, tiny rank-by-rank buttons or a new navigation system.
- A portrait layout, a second mandatory aiming stick or precision gestures required for automatic play.
- Color-only lock, readiness or upgrade states and clipped descriptions on shorter landscape displays.

## Assumptions

- The existing Play tab serves as the title screen, with Boot proceeding directly to it.
- The owner's Editor review shares the game's ordinary local profile and checkpoints, including rewards from Test Start.
- The existing settings icon remains in the menu frame without introducing a new settings page for this feature.
- Short landscape displays use a compact rank detail strip and enough room for readable path previews and touch targets.
- Hurl resolves equally dense groups through existing target priority, then proximity to Beastmaster.
- Whirling Axes recalls an airborne ordinary pair into the spin without granting extra return hits or creating another pair.
- The additional hover time is part of Long Arc's trade-off, so Storm's faster throws still wait for both axes to return.
- A confirmed path becomes recoverable through Continue once a purchased rank reaches the normal checkpoint.
- The existing English and pseudo-localized layouts remain left to right.

## Conversation

### Round 1 — ChatGPT (2026-12-14T15:00:58.738Z)

> Soulvail is a landscape action roguelite, and Axe Master becomes Beastmaster’s second specialization alongside Packleader.
>
> I interpreted “new class” as an in-run path and included the complete documented design — six skills, twenty ranks, cyan axe effects and the original Hound. The current dev branch still has two unavailable Beastmaster cards. This blueprint replaces the second with Axe Master and leaves the third disabled.
>
> I’ve kept the existing menus, campaigns and local saves. A separate tutorial and equipment system are outside this feature. Unity review uses the existing Test Start at stage 25 for a fully funded build.
>
> The main design decisions worth reviewing are the combat effects, how Whirling Axes handles airborne axes, and the checkpoint rule that restores a specialization after a purchased rank has been saved.
