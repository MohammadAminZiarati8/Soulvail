# Soulvail — Game Design Document

**Google Play 1.0** · Android · Landscape in either orientation · Top-down with automatic aim

- [Launch decisions and pending work](#google-play-10) · [Playable build](../README.md)
- [Campaign and Arena](#45-modes) · [Hero unlocks](#142-hero-unlocks) · [Relics](#143-relics) · [Economy](#15-economy-summary)
- [Characters and skills](Characters.md) · [Core combat](CoreCombat.md)
- [Arena design](plan/Arena-Design.md) · [Offline and cloud saves](#47-offline-and-cloud-saves) · [Open progression ideas](plan/Progression-Ideas.md)

This document records design decisions through 2026-12-23. Descent sections cover earlier systems retained in the project. Verify current tuning against the [content assets](../Assets/_Project/Data/).

---

## 1. One-paragraph pitch

**Soulvail** is a 3D action roguelite for Android. Choose a hero, dodge attacks and spend skill points to shape your build during each run. In Campaign, fight through Jungle and The Sunscar to unlock new heroes. In Arena, see how many waves you can survive with each hero.

Ranger and Beastmaster stop to fire their basic weapons. [Dervish](Characters.md#38-dervish) can attack on the move from level 1. Movement, timing and skill selection shape each fight. A specialization can change that rhythm, as Running Shot does for Ranger.

---

## 2. Design pillars

Every decision below should be traceable to one of these five. If a feature serves none of them, cut it.

| # | Pillar | What it means in practice |
|---|--------|---------------------------|
| **P1** | **Readable at a glance** | On a 6-inch screen with a thumb covering the corner, the player must always know what is about to hurt them. One reserved color for danger, clear silhouettes, telegraphs before every hit. |
| **P2** | **Movement is the answer** | Aiming is automatic. Positioning, dashing, and timing are the *entire* skill expression. Enemies exist to constrain space. |
| **P3** | **Escalation you can feel** | Difficulty rises through *new behaviour and new pressure*, not bigger health bars. The player should be able to name why stage 20 is harder than stage 10. |
| **P4** | **Meaningful choices** | Specializations change the rhythm of a fight. Relics let players experiment with different builds before a run. |
| **P5** | **Respect the phone** | Keep controls reachable in landscape, let players pause and preserve campaign checkpoints across interruptions. |

### Anti-pillars (things we are explicitly not doing)

- **No bullet sponges.** HP scaling is the last lever we pull, never the first. (See §12.)
- **Keep inventory management out of combat.** Pick Relics before a run and spend skill points in the paused tree.
- **No cheap deaths.** Every death should be traceable to a mistake the player can name. No off-screen damage, no unavoidable hits.
- **No filler length.** We do not lengthen runs to lengthen playtime.
- **No precision-dependent input.** Nothing may require an accurate tap on a moving target smaller than a thumb.

---

## 3. Fantasy and setting

### The name

The **Vail** is the veil between the living and the dead — and also the *vale*, the valley the dead fall into. Souls are supposed to pass through it. They stopped passing. Now the valley is full, the layers are compacting under their own weight, and the Vail is tearing.

### Who you are

A **Vailkeeper** — a warden whose job was to shepherd souls downward and keep the layers separate. You failed. Now you descend through the collapse, floor by floor, burning souls as ammunition to reach the bottom and find out what plugged the exit.

You are not a hero. You are a maintenance worker with a gun made of grief.

### Tone

Melancholy, not grimdark. Bone-white and ash, lit by the cyan of your own soul-fire. The enemies are not evil — they are stuck. The bosses were Vailkeepers before you, further gone. Text is sparse: item descriptions, a line from a boss when it dies, nothing more. **No cutscenes, no dialogue trees, no lore dumps** — nobody reads paragraphs on a phone.

### Campaign places

Choose a place in **Places**. Jungle opens first. Defeating the Apex in Jungle stage 30 opens The Sunscar. Each campaign uses its own enemy roster, arenas and bosses. See [§4.5](#45-modes) for the distinction between campaign stages and Arena waves.

### Jungle (place 1)

The campaign moves from frogs, pitcher plants and panthers to shielded Mossguards, shamans and late variants. The clearing hosts the first boss, Old Croaker. The Apex closes the campaign. See [Jungle content](../Assets/_Project/Data/Modes/Jungle.asset) for the authored waves.

### The Sunscar (place 2)

The second place (owner, 2026-11-09). A golden desert of wind-cut sandstone. It opens when the Jungle's stage 30 is cleared (`UnlockedBy` the Jungle) and, like the Jungle, runs 30 stages to a final boss.

- **Palette.** Golden sand, pale sandstone, dusty ochre, bleached bone, long blue-grey shadows. **No cyan anywhere in the place** — cyan is the player's (§16.4). Sand gold stays dusty and pale so it never reads as reward gold, and no rock or cloth comes near danger red-orange `#FF4A1F`.
- **Arenas.** Square and south→north, like the Jungle's (§7.2): enter from the south, the portal opens to the north, the device turned sideways with the camera following as before. Low dunes, rock spurs and ruins as cover; open ground first.
- **Weather is visual only.** Sandstorms and quicksand are scenery. They never slow, push, hurt or root the hero or an enemy, and never hide or dim a telegraph, an enemy, a projectile or the portal: a storm thins around the play space, and quicksand is a ground texture with no rule. Any weather that changes play is a new ruling from the owner.
- **Enemies.** See [The Sunscar content](../Assets/_Project/Data/Modes/Sunscar.asset) and §8.4 onward for attack patterns.

---

## 4. Core loop

### 4.1 Moment-to-moment

Read the warning, reposition, find an opening to attack and time a movement skill or active.

### 4.2 Campaign stage

Clear the authored waves or defeat the boss. Take the north gate to advance. Defeating the final boss completes the place.

### 4.3 Level-up

Kills award XP. A level banks a point while play continues. Open the tree to pause and choose an available upgrade. See [Characters §5](Characters.md#5-tree-structure).

### 4.4 Run

Choose an unlocked hero and a place or Arena. A fresh run starts a new build. Campaign Continue and Arena Resume restore separate attempts. Defeat, campaign victory or voluntarily finishing Arena ends the corresponding attempt. See [launch rewards](#launch-monetization) for the planned Campaign revive.


### 4.5 Modes

**Owner decision · 2026-12-19.** Version 1.0 offers two player-facing modes. Campaign rewards exploration and first clears. Arena gives every unlocked hero a repeatable survival challenge without requiring campaign replays.

**Campaign.** Jungle and The Sunscar are separate 30-stage places. Each ends on a final boss and awards a hero. Clearing Jungle opens The Sunscar. See [hero unlocks](#142-hero-unlocks).

**Arena.** Defeating the first Jungle boss in stage 5 permanently opens Arena, even if the player later loses that campaign run. Entry is free and unlimited. Starting, leaving or finishing Arena preserves the campaign checkpoint and its saved build. Campaign Continue must still resume that run.

**Future modes.** The Rift is a candidate for a later update. Boss Rush and special events remain ideas for future review.

**Implementation context.** Keep progression, difficulty, victory conditions and starting rules in mode data. Each campaign place has its own mode definition. The existing `UnlockedBy` link describes completion of a whole place. Arena requires a stage 5 boss victory instead. Descent stays unlisted and can supply existing wave and scaling logic.

### 4.6 Arena

**Owner decision · 2026-12-23.** One endless mode supports short farming sessions and long record attempts. See [Arena design and playtest examples](plan/Arena-Design.md).

- **Survival.** Each new attempt starts at wave 1 and level 1 with any owned hero. Fight in one fixed space. The next wave starts automatically after a short rest, longer after bosses. Death ends the run. No revives, including ad revives.
- **Waves.** Mix clear objectives with timed survival. Use Normal, Horde, Elite, Survival, Hunt, Ambush, Hazard, Boss and Double Boss waves. Randomize groups from both campaigns within difficulty limits. Signal entry directions before spawning.
- **Bosses.** Every fifth wave draws a compatible boss at random. Avoid immediate repeats when possible. Later fights may add support enemies or pair compatible bosses.
- **Difficulty.** Increase numbers, variety, Elite share and pressure from entry patterns, enemy synergies, hazards and mixed objectives. Keep HP and damage growth controlled. Continue escalating after the level cap.
- **Build and recovery.** Use the existing tree with faster levelling and specialization at level 11. Stop at level 30 without Overflow. Carry HP between waves and restore a portion after each boss wave. Start testing at 15% of maximum HP, once per boss wave.
- **Records and results.** Track the highest wave reached for each hero. Show the overall and per-hero bests before entry. Results show highest wave, survival time, enemies and bosses killed, damage dealt, Shards earned and any new personal best. Offer Retry and Home.
- **Rewards.** Pay [Soul Shards](#economy-playtest) for completed waves and defeated bosses. Increase rates with depth up to a cap. Death and voluntary finish both keep earned rewards. Offer the [optional results multiplier](#launch-monetization). Settle each reward only once.
- **Resume.** Players can pause, close the game and resume that attempt separately from Campaign. Finishing a run ends it. See [save rules](#47-offline-and-cloud-saves).

Fast Start, Quick Arena, Weekly Arena and online leaderboards remain possible future additions outside 1.0.

**Initial playtest targets.** Aim for specialization selection around minute 3 and level 30 around minutes 8–10. Tune the following encounter examples in playtests while keeping the five-wave boss cadence.

| Wave | Example |
|---|---|
| 1–4 | Regular enemies |
| 5 | First boss |
| 6–9 | Introduce elites |
| 10 | Second boss |
| 11–14 | Mixed enemy groups |
| 15 | Boss with supporting enemies |
| 20 | Two compatible bosses together |
| 25 onward | Increasingly varied and difficult combinations |

### 4.7 Offline and cloud saves

**Owner decision · 2026-12-23 · Google Play 1.0.** Always save locally. Players can start, play, pause and resume offline without signing in. Offer optional cloud sync and recovery when connected. The provider remains open. [Google Play Games Services Saved Games](https://developer.android.com/games/pgs/savedgames) is the initial Android candidate.

- **Progress.** Sync hero unlocks, campaign progress, Soul Shards, Arena records and earned progression such as Relics, achievements and Mastery when present. Keep graphics settings on the device. This policy adds no new progression systems.
- **Two independent runs.** Preserve Campaign Continue and Arena Resume locally and in the cloud. Restore the correct hero, build, loadout, level, HP and stage or wave progress. A restore or retry must never grant the same payout twice.
- **Conflicts.** On reconnect or account linking, check for divergent saves. Show both versions with enough progress information for an informed choice. Let the player choose before replacing valuable progress. Keep local play available during outages.
- **Zero service cost.** No dedicated backend for launch. Use only online services without operating charges or automatic paid overages. Isolate the provider so sync can be disabled or replaced if its terms change. Offline play and existing local saves must keep working.
- **Provider changes.** Keep gameplay, menus, save formats and conflict handling independent of the service. Limit client changes to the [provider integration](Architecture.md#104-replaceable-cloud-sync) and its setup. Plan account linking and transfer of existing cloud saves separately before switching services.

**Development.** Local save and conflict tests can use a simulated provider. If we choose Google, its [Unity integration](https://developer.android.com/games/pgs/unity/saved-games) requires [Play Console and a linked Google Cloud project](https://developer.android.com/games/pgs/console/setup). [Allowlisted testers](https://developer.android.com/games/pgs/test) can verify the service before public release. Google's 3 MB limit per save file and [API quotas](https://developer.android.com/games/pgs/quota) apply to that integration.

---

## 5. Controls — the most important section in this document

On a phone, the control scheme *is* the game design. Everything downstream depends on it.

### 5.1 Movement and aim

One thumb steers. The other controls movement skills and active skills. Auto-aim handles ordinary targeting. See [Core Combat](CoreCombat.md) for the targeting rules.

### 5.2 Layout (landscape)

Support both landscape orientations and respect the safe area. Mirror the control regions for left-handed play.

| Input | Gesture | Notes |
|---|---|---|
| **Move** | Drag in the left 45% of the screen | The default stick stays anchored at the lower left. Floating mode recentres as described in [Core Combat §2](CoreCombat.md#2-movement). |
| **Fire** | Automatic | The weapon fires when its conditions are met. |
| **Movement skill** | Tap the fixed right-side button | 48dp minimum, set in from the bottom-right corner so passives fit below and right of it. Radial cooldown fill on the button. |
| **Active skills** | Tap to cast, hold to toggle Auto/Manual | Up to six active buttons remain visible in either mode. The movement skill has its own button. |
| **Status** | — | Buffs and debuffs on the player as icons beside the HP bar, each with its timer or stack count. |
| **Focus target** | Tap near an enemy | See [tap-to-focus](CoreCombat.md#34-tap-to-focus) for selection and release. |
| **Pause** | Tap top-right icon | Small target, but non-critical and out of the way |

### 5.3 Skill controls

[SkillArcInput](../Assets/_Project/Game/Adapters/SkillArcInput.cs) handles taps and holds. Players can also change the mode of an active in **Pause → Skills**. See [HUD layout](../Assets/_Project/Game/Presentation/HudLayout.cs) for the safe area and button spacing.

### 5.4 Auto-targeting

Automatic targeting weighs range, priority and target eligibility. Mark the current target clearly. Tap-to-focus lets the player direct attacks while moving. Check cover, shields, airborne enemies and untargetable phases when testing a hero. See [Core Combat §3](CoreCombat.md#3-aiming-and-targeting).

### 5.5 Stationary fire and Focus

Both Ranger and Beastmaster have a base Focus multiplier of 1. Stopping lets them fire but adds no extra fire-rate ramp. The Focus disc stays switched off. Tapping to focus an enemy selects a target independently of that mechanic.

### 5.6 Touch-specific requirements

| Requirement | Why |
|---|---|
| **Input buffering, 0.15s** | Touch has meaningfully higher latency than a gamepad. A dash tapped just before the cooldown ends must still fire. |
| **Generous dash i-frames** | Already in the design (§6.1) — doubly important when input is imprecise. |
| **48dp minimum touch targets** | Standard Android accessibility floor. |
| **Haptics on hit, damage taken, and dash** | Cheapest game-feel win available on mobile. Must have an off switch. |
| **Safe-area aware HUD** | `Screen.safeArea` — notches and gesture bars vary wildly across Android. |
| **No gesture conflicts** | Keep interactive elements clear of the bottom-edge system gesture strip. |

---

## 6. The player character

The player chooses an unlocked hero before each new run and a specialization during play. Each hero has a distinct attack, movement skill and skill tree. The [launch roster](#142-hero-unlocks) consists of Ranger, Beastmaster and the hero earned in The Sunscar. [Characters.md](Characters.md) also preserves the original Descent designs.

### 6.1 Shared constants

The [character assets](../Assets/_Project/Data/Characters/) define base health, speed, attack cadence and movement timing. Ranger and Beastmaster have 0.5 s of protection after a hit. Their movement skills have separate invulnerability windows. Roll adds 0.05 s after movement and Wild Swap adds 0.2 s. The Unity `CharacterController` resolves movement and collision.

### 6.2 Weapon rules

Basic attacks aim and fire automatically, with no ammo counter or reload. The Ranger's arrows and Beastmaster's axes have travel time. Use pooled views and cap the number of live projectiles.

The original weapon tuning benchmark is 3–5 hits against a basic enemy. Check it with actual level progression and separate weapon damage from pet, signature and skill damage. See [Characters](Characters.md) for per-hero mechanics.

### 6.3 Skills

Heroes earn skills through their in-run tree. The planned Relic loadout is separate.

- **One movement skill** on its own button. Ranger has Roll, Beastmaster has Wild Swap and Dervish has Wind Glide.
- **Passive skills** — always on, no input.
- **Active skills** — on cooldown, and **auto-cast by default** when their trigger condition is met.
- **An Auto/Manual toggle for each active.** The player can tap a ready skill in either mode.

Design and rationale in [Characters.md §4](Characters.md); full implementation spec in [CoreCombat.md §6](CoreCombat.md). The short version: auto-cast is the *default* because the entire skill expression of this game is positioning, and a player who never opens the menu gets a complete game with one button. Manual is opt-in depth for players who want to time things themselves.

---

## 7. Stage structure

### 7.1 Anatomy of a campaign stage

1. Enter at the south side. Regular stages use scripted enemy waves. Every fifth stage features a boss.
2. Clear the encounter. Boss summons follow the encounter-specific cleanup rules.
3. Enter the north gate to move to the next stage and checkpoint. The final boss ends the campaign. Both campaigns have Sanctum and Veilrot switched off.

### 7.2 Arena design rules

- Roughly **36m × 36m** (a small room 24m × 24m), bounded, flat or gently tiered, run **south to north**: the player starts at the south end, the Gate stands at the north. Landscape is the phone's orientation only; it does not change the arenas' shape (owner, 2026-11-09).
- The camera follows the hero freely, as before LS-01; its wall bound was reverted (owner, 2026-11-09).
- **3–6 cover pillars** placed off-center, or **none**: an open arena (the Jungle's are, by the owner's call, 2026-10-26). One or two is a half-built room. Cover blocks enemy projectiles but not pathing.
- No dead ends. The player must always have a circle-strafe route.
- Camera never collides with geometry. No ceilings, no corridors.
- Use the place’s arena roster. Arena mode uses one dedicated space for the entire run.

### 7.3 Pacing and session design

Pause during combat, including boss fights. Campaign progress is checkpointed at stage boundaries. Verify interruption and recovery on device using the [release checklist](plan/ROADMAP.md).

---

## 8. Enemies

### 8.1 Original Descent archetypes

Each archetype constrains the player's space in a *different* way. If two enemies pressure the player identically, one is redundant and should be cut.

| Enemy | Role | Behaviour | Base HP | Threat Cost | Target priority |
|---|---|---|---|---|---|
| **Husk** | Swarm pressure | Beelines at player, melee. Slow, numerous. | 36 | 4 | 1 |
| **Spitter** | Punishes standing still | Stops at 14m, fires slow arcing projectile. | 28 | 7 | 3 |
| **Bloater** | Punishes clustering | Waddles at player, explodes on death or contact (3m). | 24 | 8 | 2 |
| **Lunger** | Punishes bad positioning | Telegraphs 0.9s, dashes 15m in a line. | 44 | 9 | 4 |
| **Weaver** | Attrition | On death splits into 2 smaller Weavers (2 generations). | 50 | 12 | 2 |
| **Warden** | Forces flanking | Front shield blocks all damage. Vulnerable from behind. | 90 | 14 | 3 |
| **Choir** | Priority target | Never attacks. Heals + speed-buffs allies in a 12m aura. | 60 | 16 | **8** |
| **Revenant** | Denies safe zones | Teleports behind the player every 4s, short-range burst. | 70 | 18 | 6 |

The `targetPriority` column feeds the auto-targeter (§5.4) — it's what makes the gun smart enough to be trusted, and it's a designer-tunable number per archetype.

### 8.2 Introduction schedule

The roster tables in [Jungle](../Assets/_Project/Data/Modes/Jungle.asset) and [The Sunscar](../Assets/_Project/Data/Modes/Sunscar.asset) define the following stage debuts. Boss summons can differ from regular waves.

| Stage | Jungle | The Sunscar |
|---|---|---|
| 1 | Frog | Sand Scorpion |
| 2 | Pitcher | Bombardier Beetle |
| 4 | Puffball | Brood Scorpion |
| 6 | Panther | Sidewinder Viper |
| 8–9 | — | Jackal Slinger (8), Glassback Beetle (9) |
| 11 | Mossguard | Antlion |
| 14–18 | Moss Shaman (17) | Jackal Priest (14), Spitting Cobra (16), Storm Caller (18) |
| 21 | Bullfrog, Thorn Pitcher, Chain Bomber, Shadow Panther | Hooktail Scorpion |
| 22 | Stalker | Carrion Vulture |
| 23 | — | Twinshot Bombardier |
| 24 | Thornweaver | Crosswind Viper |

After stage 20 the Frog, Panther, Pitcher and bombers (Bloater/Puffball) leave the waves and appear only as boss adds and Elites. Each is replaced by a harder cousin on the same model — **Bullfrog** (leap gap-closer), **Shadow panther** (hunts in pairs, one flanks), **Thorn pitcher** (3-shot fan or ringed lobs), **Chain bomber** (death sets off nearby bombers). Two new archetypes: **Chameleon stalker** (22, the Revenant's role: invisible while still, strikes from behind), **Thornweaver** (24, plants short thorn walls on Thornheart's `ThornSystem`), ~~Lizard skirmisher squad~~ (27): *cut by the owner, 2026-11-04*; stages 26–29 reuse the roster (JG-26c).

The late Sunscar variants replace their base enemies in regular waves. Hooktail widens the tail strike, Twinshot marks two successive impacts and Crosswind changes the viper's orbit and attack lane.

### 8.3 Elites and affixes

These are original tuning proposals. Use the Arena playtest plan in §4.6 for launch encounter pacing.

From stage 8, part of each wave's budget may buy **Elites** — a normal enemy at **2.5× Threat Cost**, **2.2× HP**, a distinct emissive outline, and (from stage 12) one **affix**:

| Affix | Effect |
|---|---|
| **Volatile** | Leaves a damaging pool on death (4s) |
| **Warded** | Immune while any other enemy is within 8m |
| **Hasted** | +45% move speed, +30% attack rate |
| **Siphoning** | Drains 2 HP/s from the player within 10m, heals itself the same |
| **Splintered** | Fires a 6-way projectile burst on death |

From stage 30, Elites may roll **two** affixes, checked against a blacklist (Warded + Siphoning together is banned — unkillable-feeling without being interesting).

Elite HP caps at **2.2×** and never scales past it. Elites are *priority targets*, not walls.

### 8.4 The Sunscar — sand scorpion

The Sunscar's first enemy (owner, 2026-11-10; SS-04). It holds the Frog's role (§8.1 Husk): cheap fodder from stage 1. Smarter than the Frog in one way only — a pack does not come at you in a line.

- **Body.** A low, fast skitterer on six short legs: two pincers, a segmented tail curled over its back, a fat stinger bulb at the tip. Sandstone, bleached bone and dusty ochre (§3 › The Sunscar), never cyan. The only red-orange `#FF4A1F` it ever shows is the tell.
- **Approach — the pack spreads.** On aggro each scorpion fixes one of four fan slots (−60°, −20°, +20°, +60° from its own bearing to the hero) and skitters to a point 4 m from the hero on that bearing, which follows the hero as he moves. On arrival, after 3 s, or if the hero comes inside its reach on the way, it closes straight and strikes. Three or four from one wave therefore arrive from different sides. Packs of 3–4 are what the wave budget buys, not a spawn rule; nothing about spawning changes.
- **Tail strike.** In reach (1.5 m) it stops, locks its facing and lifts the tail: the stinger tip glows red-orange and a small red-orange strip lies on the ground ahead — 1.8 m long, 1 m wide — for a 0.6 s wind-up. The strike hits only inside that strip, so one sidestep clears it, and it does not cancel or turn once begun. Then 0.8 s of recovery with the tail on the ground: the punish window. Readable at first look on a phone (§16.4): the glow and the strip are the only warm colour on it.
- **Numbers.** The Frog's, then §12.3 scaling: 36 HP, 8 damage, threat cost 4, target priority 1, 18 XP. Speed 2.2 m/s walking (no hop) — the skitter is why it needs the fan. It never leaves the roster in this design; retirements are decided when the Sunscar's later enemies are.

### 8.5 The Sunscar — jackal slinger

A later Sunscar enemy (owner, 2026-11-10; SS-05). It holds the Pitcher's role (§8.1 Spitter): it punishes running in a straight line, from **stage 8**. The bombardier beetle (§8.6) took stage 2, so stages 2–7 teach the plain shot before this one leads it. Smarter than the Pitcher in one way — it throws where the hero is going, not where the hero is — and weaker in one: pressed hard, it gives up its throw to run.

- **Body.** A lean jackal-headed raider on KayKit `Rig_Medium`: tall ears, long snout, wrapped head-cloth and a short cloak in bleached bone and dusty ochre, a leather sling in the right hand as a prop. Never cyan. The only red-orange `#FF4A1F` on it is the stone in the sling's pouch while it winds up.
- **Spacing.** It walks in to **12 m** and plants. The owner's "about 13 m" is cut to 12 because the sandstorm (SS-02) clears 13 m round the hero; at 12 the body always stands in clear air (§3 › The Sunscar: weather never hides an enemy). It fires only with line of sight, as the Pitcher does.
- **The throw and its tell.** Planted, it whirls the sling overhead for **0.7 s**, the stone glowing red-orange, and never cancels. On release it aims at the hero's position **plus the hero's velocity × the stone's flight time**, the lead capped at **3 m**; a hero standing still is aimed at where they stand. The landing point shows at once as a **red-orange circle, 1.5 m radius**, filling over the flight (**7 m/s**, about 1.7 s at 12 m), and the stone hits only inside it. The answer is to turn or stop: a straight run walks into it, a change of direction clears it. A 3 m-wide circle is a twelfth of the 36 m Dunes, the Pitcher's ring size that already reads in the Grove; capped at 3 m ahead, it always lands beside the hero on screen. The circle is the ring every lob uses (§16.4), drawn above the storm and on any ground, quicksand included.
- **The retreat — the weakness.** When the hero comes inside **0.7 × 12 = 8.4 m**, it backs away facing the hero at **0.7 × its walk speed** (≈ 2 m/s, slower than every class, §6.1) and **cannot throw while backing**. It backs until it is 12 m clear again, then plants and throws. Pressed for **3 s** without getting clear — the hero keeps on it, or a wall or rock stops it — it stands where it is and throws anyway. So rushing buys about three seconds of free damage, not immunity; its 2.3 s reload after a throw, rooted, is the other window.
- **Numbers.** The Pitcher's, then §12.3 scaling: 28 HP, 12 damage, threat cost 7, target priority 3, 21 XP, walk 2.8 m/s. Wind-up 0.7 s, reload 2.3 s. Only the standoff (14 → 12 m), the stone's radius (1.6 → 1.5 m), the lead and the retreat are its own. It never leaves the roster in this design.

### 8.6 The Sunscar — bombardier beetle

The Sunscar's second enemy (owner, 2026-11-10; SS-06). It holds the Pitcher's role (§8.1 Spitter) from stage 2: it punishes standing still. It is the plainest thrower in the desert — no lead and no retreat (those are the jackal's, §8.5) — and its one weakness is that it turns slowly.

- **Body.** A squat desert beetle on six short legs, wider than tall, built the scorpion's way: smooth shells on its own `Rig_Beetle` (SS-06b). A domed shell in dusty umber and ochre with bleached-bone legs and underside, a small head, and a blunt abdomen whose tip is the vent. Never cyan. The only red-orange `#FF4A1F` it ever shows is the vent's glow and the glob.
- **Spacing.** It walks in to **12 m** — inside the sandstorm's 13 m clearing, so the body always stands in clear air (§3 › The Sunscar) — and plants. It needs line of sight, as the Pitcher does. It **never backs off**: a hero who comes close finds it still planted, still turning.
- **The slow turn — the weakness.** Planted, it swings its **rear** round to face the hero at **45°/s**; it walked in head-first, so its first about-face takes about 4 s. It starts a wind-up only with its rear within **10°** of the hero, and once it starts it braces: its facing locks for the wind-up. If at release the hero stands more than **20°** off its rear, the shot is dropped — the glow goes out, no glob, no reload — and it turns to aim again. At 12 m nothing a hero does in 0.7 s carries them 20° round, so at range it fires. Inside about **5 m**, circling at any class's speed (§6.1) drops every wind-up; inside about **3.5 m** it cannot bring its rear round at all. Closing in and circling is the answer, and it has no answer back.
- **The shot and its tell.** The wind-up is **0.7 s**: the abdomen lifts and the vent glows red-orange — a disc **0.6 m** across on the beetle's rear, the only warm thing on it, seen from the top-down camera. On release it lobs **one glob** at the hero's position at that moment — no lead. The glob is a red-orange ball **0.5 m** across, flying slow (**6 m/s**, 2 s at 12 m), and its landing shows at once as the red-orange lob ring (§16.4), **1.6 m** radius, the Pitcher's, which already reads in the Grove. The glob hits only inside the ring: a still hero is hit, a hero who moves at all is not. Vent, glob and ring draw above the storm and over any ground, quicksand included.
- **Numbers.** The Pitcher's, then §12.3 scaling: 28 HP, 12 damage, threat cost 7, target priority 3, 21 XP, walk 2.8 m/s, wind-up 0.7 s, reload 2.3 s, ring 1.6 m. Its own: standoff 12 m (the Pitcher's 14 cut for the storm), glob speed 6 m/s (Pitcher 7), never backing off, and the turn — 45°/s, 10° to start, 20° to drop. It never leaves the roster in this design.

### 8.7 The Sunscar — brood scorpion

The Sunscar's third enemy (owner, 2026-11-10; SS-07). It holds the Weaver's role (§8.1): attrition, from **stage 4**. One kill becomes four, and the second fight happens wherever the first one ended, so it punishes killing it in the wrong place. One generation only: a scorpling never splits.

- **Body.** A fat, slow brood-mother scorpion: the sand scorpion's shape (§8.4) heavier and lower, a swollen, ribbed brood sac for a hump. No riders (owner, 2026-11-10). The owner's generated sculpt on `Rig_Scorpion` (SS-07b). Sandstone and dusty ochre, darker than the sand scorpion, with the sac in pale bleached bone — the lightest thing on it, so the hump reads from above all fight; never cyan. The only red-orange `#FF4A1F` it shows is its strike tell.
- **Approach and strike.** The sand scorpion's (§8.4), heavier and slower: it fixes a fan slot, walks to a point **5 m** from the hero on that bearing (gives up after **4 s**), closes and strikes. In reach (**2 m**) it locks its facing and lifts the tail for **0.8 s**: the stinger glows and a red-orange strip **2.4 m** long and **1.4 m** wide lies ahead. The strike hits only inside it and never turns; then **1 s** of recovery, tail down. The strip is bigger than the scorpion's because the body is, and the wind-up is longer so one sidestep still clears it.
- **The brood drop and its tell.** The killing hit kills it — the XP is paid and it can no longer be hit — but it does not burst at once. For **0.5 s** the corpse's hump **swells to 1.35× and pulses twice**: the tell. Then it bursts and **three scorplings** land **1.2 m** out from the corpse, 120° apart, and come at once. The tell carries no warm colour — the drop hurts nobody; warm stays for things that hit. It reads at first look because the pale sac is the mother's one mark: the thing that was big on her back is what swells, and the brood lands where it burst. A mother killed by its boss's death (a summon) drops nothing.
- **The scorpling.** A small, fast, weak sand scorpion: the scorpion's body at **0.55 ×** scale, the same fan and locked strike, small. Each takes its own fan slot, so three from one mother come from three sides. Strike: reach **1 m**, a **1.2 × 0.7 m** strip, **0.5 s** wind-up, **0.6 s** recovery. Like every Sunscar body it is drawn in front of the storm and never cyan.
- **The weakness — where it dies.** Kill it at range or away from the pack. Shot down 10 m off, its brood has to cross 10 m of open sand at 2.8 m/s — about 3.5 s of free shots at three one-arrow targets. Killed in melee, three strikes arrive from three sides on the same beat as whatever else is on you.
- **Numbers.** From the Weaver and the scorpion, then §12.3 scaling.
  - *Mother:* 50 HP (the Weaver's), 14 damage, walk 1.5 m/s, threat cost 12 (the Weaver's), target priority 2 (the Weaver's), 24 XP.
  - *Scorpling:* 10 HP, 4 damage, walk 2.8 m/s, target priority 1, 3 XP. Its threat cost of 3 is never spent: scorplings are not in the roster and not bought by the wave budget — the mother's 12 pays for them, as the Weaver's 12 pays for its splits. They join the mother's wave, so the wave clears, and the portal opens, only when the last scorpling dies. Against the concurrency cap (§12.2) a mother weighs four, itself and its brood, so a drop never pushes the arena past it.
  - *Why three, why these.* Three bodies spawned together take three different fan slots of the four, and one generation keeps a drop to one beat, where the Weaver's 2 × 2 generations was two. 10 HP dies to one Ranger arrow (13) through stage 6 and two after, so a scorpling is a nuisance, never a wall. 2.8 m/s is faster than every Sunscar walker and still under every class (3.0–3.4, §6.1), so the hero can always back out of a drop. 24 + 3 × 3 = 33 XP is what a cost-12 enemy pays (the Shadow panther's 31). An Elite mother drops plain scorplings; its scorplings are never Elites. It never leaves the roster in this design.

### 8.8 The Sunscar — sidewinder viper

The Sunscar's fourth enemy (owner, 2026-11-11; SS-08). It holds the Lunger's role (§8.1, the Jungle's panther): it punishes bad positioning, from **stage 6**, as §8.2's Lunger row. Smarter than the panther in one way — it never strikes from the same side twice, because it slides sideways between strikes — and weaker in one: a strike that misses leaves it lying stretched out, slow to pull back.

- **Body.** A long, low sand viper: the owner's generated sculpt on its own `Rig_Viper` (SS-08b), a spine chain with a head and jaw and no legs, about **2.6 m** nose to tail and **0.3 m** thick. Dusty ochre with darker umber bands and a bleached-bone belly, darker than the sand so the line of it reads from above; never cyan. It carries no red-orange `#FF4A1F` at all: the strip on the sand is its only warm thing.
- **Approach.** It slithers straight at the hero, path first, until it is within **8 m**.
- **The coil and the lane — the tell.** There it stops and locks its lane on where the hero stands. For **0.9 s** it coils, its body pulling into a tight S and its head drawn back, and a red-orange strip lies on the sand ahead of its head: **12 m** long, **1.2 m** wide, through the hero and 4 m past. The strike hits only inside the strip, as the strip fires, and nothing turns it once the coil begins; then the body shoots the strip's length (**30 m/s**, 0.4 s). The answer is one step sideways; backing away along the strip is still inside it. The coil reads by shape and the strip by colour, a third of the 36 m Dunes long, the panther's lane that already reads in the Grove (§16.4), drawn above the storm and over any ground, quicksand included.
- **Landed or missed — the weakness.** It lands when the hero stood inside the strip as it fired; a roll that took the hit on its i-frames counts as landed (the roll already saved them). Landed, it pulls back in **1 s**, the panther's recovery. Missed, it lies stretched out for **2 s**, twice that, before it recoils: the punish window, 4 m from where the hero stood.
- **The sidewind.** After the recoil it slides sideways round the hero at **2.8 m/s**, head toward the hero, steering for **7 m** out, until it has swung **45°** round or **2.5 s** have passed; then it coils again at once if the hero is within 8 m, or slithers in. It goes left and right in turn, so a hero who stands still sees each new lane come from 45° round from the last, and has to read every one fresh.
- **Numbers.** The Lunger's, then §12.3 scaling: 44 HP, 14 damage, threat cost 9, target priority 4, 27 XP, slither 2.4 m/s, coil 0.9 s, strip 12 × 1.2 m.
  - *HP 44, cost 9, 27 XP:* the panther's — the sidewind makes it harder to line up and the 2 s miss makes it easier to kill, so one pays for the other; cost 9 sits between the beetle's 7 and the brood's 12, as its threat does.
  - *Priority 4:* the panther's, above every Sunscar enemy so far (scorpion 1, brood 2, beetle 3), so the auto-aim takes the thing that lines you up over the things that swarm or lob.
  - *Strike from 8 m, 12 m long:* the panther starts at 9; at 8 the strip overruns the hero by 4 m instead of 3, so stepping back never clears it — only sideways does — and the whole strike sits inside the storm's 13 m clearing.
  - *Coil 0.9 s, strip 1.2 m wide:* the panther's numbers, which already read in the Grove; one sidestep at any class's speed (§6.1) clears 0.6 m in under 0.25 s.
  - *Strike 30 m/s:* the panther dashes at 24; the hit is the strip's at release either way, so the speed only reads — a snake strikes faster than a cat leaps.
  - *Recoil 1 s, 2 s on a miss:* the panther's recovery, doubled on a miss so the punish is worth a dodge.
  - *Sidewind 2.8 m/s, 45°, 7 m, 2.5 s:* 2.8 is the scorpling's, under every class, so the hero can always step away from it; 45° at 7 m is about 2 s of sliding, a clearly new angle that still finishes inside 8 m; 2.5 s ends a sidewind a wall has stopped.
  - It hunts alone (no pack, unlike the Shadow panther). Against a pet it strikes as the panther does, no strip, and always recoils short. It never leaves the roster in this design.

### 8.9 The Sunscar — glassback beetle

The Sunscar's sixth enemy (owner, 2026-11-11; SS-09), from **stage 9**. It holds no Jungle role, and it is the first new mechanic in the desert: it punishes **firing without looking**. Its shell turns hits back at the shooter, and it only raises that shell when the hero is aiming at it. So the answer is to stop shooting it (hold to switch Auto off) or to step so the auto-aim picks something else. Then it stands open and soft.

- **Body.** A beetle a little bigger than the bombardier, low and broad on six legs, its back one domed shell of **smoky quartz**: pale ivory crystal with warm amber facets, the only glassy thing in the desert. The body under it is dark umber, and the shell splits down the middle into two wing cases. It is the owner's generated sculpt (SS-09c) on `Rig_Beetle`'s six legs plus a bone for each wing case. Never blue or cyan, so the crystal can never read as the player's (§16.4). It carries no red-orange `#FF4A1F`: only its bolt's landing ring is warm.
- **Approach and bite.** It walks at the hero and bites in melee with a short wind-up, the plain chaser (§8.1 Husk's movement), alone.
- **The glint, the tell.** When it is the hero's **current target**, within **12 m** (inside the storm's 13 m clearing, so the glint is always seen in clear air), off cooldown and not mid-bite, it stops and its shell **glints for 0.5 s**: the facets brighten to white, from the edge in. Hits still land normally during the glint. That is the warning, and a stun during the glint cancels the shine and starts the cooldown.
- **The shine.** For **2 s** the shell blazes white and the beetle stands braced. Nothing hurts it. It stays a valid auto-aim target on purpose: the trap is a gun that keeps firing. Every hit from the **hero's own weapon** (arrow, Killshot, axe, swing, charge) sends back **one glass bolt**, at most one per **0.4 s**. The bolt flies at the hero's position as it was hit, at **14 m/s** (never under 0.3 s of flight), and lands inside the red-orange lob ring (§16.4), **0.8 m** radius, for **6** damage. A hero who keeps firing takes up to five bolts; one who moves, dodges them; one who stops firing takes none. Pets, the hawk, poison, blasts and summons are turned away with no bolt, so a pet never pays for its master.
- **Open, the weakness.** When the shine ends, the wing cases lift and the soft body shows for **1 s**. It stands still and takes **double damage**. Then the shell closes and it walks again, with a **4 s** cooldown before it can glint again.
- **Numbers.** Its own, then §12.3 scaling: 40 HP, 12 bite damage, threat cost 8, target priority 2, 24 XP, walk 2.6 m/s.
  - *Priority 2:* below the beetle (3) and viper (4), with the brood, so in a mixed wave the auto-aim usually prefers something else and the shine comes up when the glassback is close or alone, which is when the lesson is clearest.
  - *Bolt 6, one per 0.4 s:* five bolts is 30 damage, the price of a full shine fired straight into, and a dodge takes them all away. Less than a scorpion's bite each, so one mistake teaches without killing.
  - *Glint 0.5 s, shine 2 s, open 1 s, cooldown 4 s:* half a second is enough to lift a thumb. Two seconds is long enough that firing through it hurts. One second of double damage pays back the wait.
  - It never leaves the roster in this design. No Elite or affix in this design.

### 8.10 The Sunscar — antlion

The Sunscar's seventh enemy (owner, 2026-11-12; SS-10), from **stage 11**. It holds the Revenant's role (§8.1): it **denies safe spots**. It travels underground, comes round behind the hero, and bursts up under where the hero stands. A hero who stands and shoots gets bitten; a hero who sees the ring and steps away does not. Smarter than the Revenant in one way: it does not teleport, so the hero can watch it come. Its weakness is that it is slow to dig back in.

- **Body.** A fat antlion larva: a round, low, bristly abdomen, a small flat head and two huge sickle mandibles longer than the head, on six short splayed legs. It is the owner's generated sculpt (SS-10b) on `Rig_Beetle`'s six legs plus a bone for each mandible. Pale sandy tan and dusty ochre with umber blotches, the mandibles bleached bone. Never cyan. The only red-orange `#FF4A1F` it shows is the eruption ring.
- **Underground.** It enters the wave on the surface and digs in at once (0.6 s, hittable). Underground it cannot be hit, targeted, stunned or slowed, and the auto-aim skips it. The sand above it heaves in a **ripple** (a moving mound with a dust plume) that leaves a short fading trail. The ripple is the body's stand-in, so it is drawn above the storm, as every enemy is (§3 › The Sunscar).
- **Coming round behind.** It tunnels at **4.5 m/s**, faster than every class (§6.1), toward a point **2 m behind the hero**: behind the way the hero is moving, or behind the hero's facing when standing still. The point follows the hero. It cannot lock in its first **1.5 s** underground, so it never rises where it went down.
- **The ring, the tell.** When it is within **1.2 m** of that point, or after **4 s** underground, it stops and locks a **red-orange ring, 1.6 m radius, on where the hero stands**. A sand swirl forms in it for **0.8 s**. Then it bursts up: the jaws snap shut, and the hero takes **16** only if still inside the ring. A walking hero has left it by the time it fires. A planted one has to see it and step. The ring is the lob ring every throw uses (§16.4). Like Gravemaw's (JG-25h), it never rises inside cover: a ring that would overlap a rock or ruin moves to the nearest open ground. It hits the hero only. Pets are not its quarry.
- **Surfaced, the weakness.** After the burst it sits in its hole for **2.5 s**, jaws open, turning to face the hero. It can be hit, stunned and slowed (a stun holds the clock), and it does not attack. Then it digs in for **0.6 s**, still hittable, and the cycle starts again.
- **Numbers.** Its own, then §12.3 scaling: 56 HP, eruption 16, threat cost 12, target priority 5, 30 XP, walk 2.4 m/s (on the surface only, as it moves to dig in).
  - *Priority 5:* above the viper (4), so the surfaced window goes to it when it is up, but below the priest's 8.
  - *Tunnel 4.5 m/s:* it has to catch a running hero to get behind them. The ripple's speed is the threat, and the hero sees it.
  - *Ring 1.6 m, 0.8 s:* the lob ring that already reads in the Grove. At any class's speed, 0.8 s carries the hero about 2.5 m, so one step from anywhere inside it clears.
  - *Surfaced 2.5 s + dig 0.6 s:* about three seconds of free shots each cycle, against a cycle of about 7 s.
  - It never leaves the roster in this design. No Elite or affix in this design.

### 8.11 The Sunscar — jackal priest

The Sunscar's eighth enemy (owner, 2026-11-12; SS-11), from **stage 14**, as §8.2's Choir row. It holds the Choir's role (§8.1, the Jungle's Moss Shaman): a **priority target** that never attacks. Smarter than the shaman in one way: it does not pulse a blanket heal. It picks the **most hurt** ally and mends it down a beam the hero can see. Its weakness is that any hit on it breaks the beam.

- **Body.** A jackal-headed priest on KayKit `Rig_Medium`: the slinger's head (§8.5) under a tall striped headdress, a broad beaded collar, and a long, almost white robe to the ankles. It carries a staff with a sun-disc head as a prop, built in script. It is the owner's generated sculpt (SS-11b). The pale robe makes it the lightest thing in a Sunscar wave, so it reads as different from the slinger at first look. Never cyan, never gold, nothing red-orange `#FF4A1F`.
- **Hiding.** It moves like the shaman (JG-16): it stays behind an ally from the hero, holds **11 m** off, and flees when the hero comes within **4 m**. The ally it hides behind is the one it is mending, so the beam always runs away from the hero.
- **The mend, the tell.** When some ally within **10 m** is below **90 %** health and the mend is off cooldown, it picks the most hurt one (lowest health fraction, ties to the nearest), plants and raises the staff. A **lime beam** runs from the sun-disc to that ally for up to **3 s**, healing **8 % of its maximum health per second**, up to 24 %. Lime is the shaman's heal colour, so an enemy heal reads the same in both places (§16.4). The beam ends early if the ally dies, leaves 12 m or is fully healed. Then the mend is on a **3 s** cooldown. It never mends itself, another priest, or a boss.
- **Broken, the weakness.** Any damage to the priest — a hero hit, a pet bite, poison — ends the beam at once and stops it mending for **2 s** (the 3 s cooldown runs after that). Hitting it is the answer, and its priority of 8 means the auto-aim already does that once it is in range and in line of sight.
- **Numbers.** The Choir's, then §12.3 scaling: 60 HP, no attack, threat cost 16, target priority 8, 32 XP (the shaman's), the shaman's walk and flee speeds.
  - *8 %/s for 3 s:* up to a quarter of an ally's health per mend. The shaman pulses 10 % to everyone. The priest's heal is bigger on one ally and easier to stop.
  - *Broken for 2 s:* long enough that one arrow every 1.2 s keeps it from ever finishing a beam.
  - It never leaves the roster in this design. No Elite or affix in this design.

### 8.12 The Sunscar — spitting cobra

The Sunscar's ninth enemy (owner, 2026-11-13; SS-12), from **stage 16**. It holds the Spitter's role (§8.1): it **punishes standing still**. It keeps its distance while its spit recharges, then slithers in, rears with its hood spread over a red-orange cone and spits. A hero who keeps moving is never caught; one who plants is. Smarter than the Spitter in one way: its spit **poisons**, so a hit keeps costing after it lands. Its weakness is that it must come close to spit and stands reared and still while it does.

- **Body.** A sand cobra on `Rig_Viper` plus two hood bones (SS-12b), about **2.4 m** nose to tail. Dusty sand-brown with bold dark umber bands; the hood's front pale bone with two umber eye-spots; a pale bone belly. From above the spread hood is what tells it from the viper. Never cyan, gold or green. The only red-orange `#FF4A1F` it shows is the cone and the spit.
- **Holding.** It slithers at **2.4 m/s**. While its spit recharges it holds **8 m**: it comes in from beyond 8 m and backs away inside **5.6 m** (the Spitter's 70 %), path first, facing the hero.
- **Closing.** When the spit is ready and it can see the hero (line of sight), it slithers in until it is within **4 m**. It is slower than every class (§6.1), so a hero who walks away is never closed on.
- **The rear, the tell.** Within 4 m it stops and rears for **0.7 s**, the hood spreading, and a red-orange **cone** lies on the sand from its head: **60°** wide, **5 m** long, aimed at the hero as the rear begins and never turned. At 4 m the cone's edge is 2.3 m to either side of the hero and its tip 1 m behind them: one step back, or a roll, clears it. It is the Mother's spray fan (JG-12), cut by cover the same way.
- **The spit.** As the rear ends it spits down the cone. A hero inside it, in line of sight, takes **8** and one stack of **Poison**. A roll's i-frames or a guard take the hit and the stack together. Then it stands **0.5 s** and backs off to 8 m; the spit recharges **3 s** from the spit.
- **Poison on the hero.** The first debuff an enemy puts on the hero (§16.5's damage over time, the hero's side of ST-03a). Each stack costs **2 % of max HP per second**, pulsed every 0.5 s; stacks last **4 s**, a new stack refreshes the timer, at most **3**. Pulses never flinch the hero and never start or respect hit i-frames, so poison never makes the hero safer. The hero's **Space move** — the Ranger's roll, the Oathbound's charge, the Beastmaster's swap — clears every stack at once; a Killshot wind-up refuses new ones. It shows in the hero's status row as a drop icon tinted **pale violet** (the debuff rim's lavender, not Veilrot's `#A855F7`). Not green; not lime, which is the priest's mend (§8.11).
- **Numbers.** Its own, then §12.3 scaling: 44 HP, spit 8, threat cost 10, target priority 4, 28 XP, slither 2.4 m/s, rear 0.7 s, cone 60° × 5 m.
  - *HP 44, priority 4:* the viper's. It asks the hero to move, as the viper does, so the auto-aim weighs it the same.
  - *Cost 10, 28 XP:* between the viper (9, 27) and the antlion (12, 30): poison makes it a little worse than the viper.
  - *Close to 4 m:* a 5 m cone cannot reach from the 8 m hold. From 4 m it overruns the hero by 1 m. A longer cone from 8 m would be 9 m wide at the hero, which nothing can sidestep in 0.7 s.
  - *Rear 0.7 s:* the Spitter's wind-up. The slowest class (3.0 m/s) steps the 1 m out of the tip in a third of a second.
  - *Spit 8, poison 2 %/s for 4 s:* one stack costs 8 % of max HP, the spit itself less than a scorpion's bite. The recharge and the next rear take 3.7 s at the least, inside the 4 s timer, so a hero who stands still in front of one cobra climbs to three stacks (6 %/s). A roll ends them all.
  - It never leaves the roster in this design. No Elite or affix in this design.

### 8.13 The Sunscar — storm caller

The Sunscar's tenth enemy (owner, 2026-11-13; SS-13), from **stage 18**. It holds no Jungle role. Its new mechanic is a **hazard that chases**: a hyena sorcerer hangs back and calls up a tornado that drifts after the hero. It is a priority target (priority 7). Smarter than the shaman in one way: its threat outlives its attention, because the tornado keeps hunting while the caller runs. Its weakness is that any hit cancels the channel, and its death collapses its tornado.

- **Body.** A hunched hyena sorcerer on KayKit `Rig_Medium` (SS-13b): rounded ears, a short heavy muzzle, a bristly mane, spotted dusty-tan fur, wrapped in tattered charcoal-brown and pale sand scarves and a hooded cloak. It carries a staff with an open spiral ring for a head, built in script. Darker than the priest and the slinger, so the three jackal-shaped casters never read as one. Never cyan or gold, nothing red-orange `#FF4A1F`.
- **Hiding.** It moves like the shaman and the priest: it holds **12 m** off and flees for **1.2 s** at **1.4×** its 2 m/s walk when the hero comes within **6 m**.
- **The channel, the tell.** When the channel is ready, the hero is within **16 m** and outside 6 m, and the arena holds fewer than two tornadoes (counting channels already begun), it plants and raises the staff. Sand spirals up round it for **2 s**. Any damage that lands on it cancels the channel: a hero hit, a pet bite, poison. So does fleeing. Then it cannot channel for **3 s**.
- **The tornado.** A finished channel raises a tornado **2 m** in front of the caller, toward the hero. It is a tight, dark ochre funnel, darker and faster-turning than the background sandstorm, standing on a **red-orange ring of 1.5 m** that the funnel never hides. It drifts toward the hero at **1.6 m/s**, half the Ranger's 3.2, turning at most **60°/s**, for **8 s**. Inside the ring the hero loses **10 HP per second** in 0.5 s pulses. Like poison's (§8.12), they never flinch and never start or respect hit i-frames, and a roll's i-frames refuse them. Within **3 m** of its centre a pull draws the hero in at **1 m/s**, a third of the slowest class's walk (the Oathbound's 3.0), so walking out always wins. Nothing pulls during a Space move. It passes through cover and enemies. It never hurts or moves an enemy or a pet, it is never a target, and the auto-aim never sees it.
- **Limits.** One tornado per caller, at most two in the arena. The caller's death collapses its tornado over **0.4 s**, harmless from the first frame. After its tornado ends, the caller waits **6 s** before it can channel again.
- **Numbers.** Its own, then §12.3 scaling: 55 HP, no attack of its own, threat cost 15, target priority 7, 31 XP, walk 2 m/s.
  - *Hold 12 m, not about 16:* the sandstorm clears 13 m round the hero, and weather never hides an enemy (§8.5's jackal was cut from 13 to 12 for the same reason). 12 m is also inside the Ranger's 15 m reach, so the channel can be broken from where it stands. The 16 m survives as the reach a channel starts from.
  - *Priority 7:* above the vulture (6) and antlion (5), below the priest (8): break the mender first, then the caller.
  - *Channel 2 s:* the Ranger's arrows come about every 1.2 s, so one in range and in sight always gets a shot into a channel.
  - *10 HP/s:* a 2 s stay costs 20 at spec, under a quarter of a level-1 Ranger's 90. By stage 18 the hero has gained levels (+3 % HP each), so a stay is a warning, not a death.
  - *1.6 m/s, 60°/s:* a walking hero gains 1.6 m/s on it. One who stands still is caught from 10 m in about 6 s.
  - *6 s after the end:* a cycle of about 16 s leaves each caller's ground free for 6 s. Two callers can keep one tornado up most of the time, never three.
  - It never leaves the roster in this design. No Elite or affix in this design.

### 8.14 The Sunscar — carrion vulture

The Sunscar's eleventh and last new enemy (owner, 2026-11-13; SS-14), from **stage 22**. With it the desert has eleven, as the Jungle does. It holds no Jungle role. Its new mechanic is that it is **untargetable in the air**: it circles high round the hero, shown only by its shadow, then dives down a red-orange line and lands. On the ground it is an ordinary target for 2 s. Smarter than the antlion in one way: the hero sees where it is all the time but cannot touch it. Its weakness is that every dive ends with it grounded and exposed.

- **Body.** A big carrion vulture on the hawk pet's `Rig_Hawk` (SS-14b), refitted: a wingspan of about **2.6 m** against the hawk's 1.5 m, broad fingered wings, a short fanned tail, a bald bone-grey head on a long bare neck, an off-white ruff, a heavy dark horn beak. Dark umber plumage with dusty edging. The hawk is a sleek, small, player-side bird; the vulture is heavy-shouldered and dark. Never cyan or gold. The only red-orange `#FF4A1F` it shows is its line.
- **Aloft.** It enters climbing (**0.6 s**) and is out of reach from the first frame, as the antlion is underground (§8.10): it cannot be hit, targeted, stunned, slowed or poisoned, and the auto-aim skips it. Only its **shadow** shows, a dark wing-shaped shadow on the sand at its XZ, drawn above the storm. It circles the hero at **7 m**, **4 m/s** round, closing to the circle at **6 m/s**.
- **The line, the tell.** After **4–6 s** aloft (4, 5 and 6 s in turn, offset per vulture so two never dive together) it stops and locks a red-orange **line** from its shadow through where the hero stands: **10 m** long and **1.2 m** wide, the viper's lane width (§8.8). The line shows for **1.0 s** and nothing turns it. Then it dives down it in 0.4 s, and a hero inside the line as it fires takes **14**, once. The answer is one step sideways. It hits the hero only.
- **Grounded, the weakness.** It lands at the line's end, moved to the nearest open ground if that is in cover (the JG-25h rule), and sits for **2 s** facing the hero. It can be hit, stunned and slowed (a stun holds the clock), and it does not attack. Then it climbs (0.6 s, out of reach at once) and circles again.
- **Numbers.** Its own, then §12.3 scaling: 50 HP, dive 14, threat cost 14, target priority 6, 31 XP.
  - *Priority 6:* above the antlion (5), so a grounded vulture takes the shot over a surfaced antlion, and below the caller (7) and priest (8).
  - *Line 10 m from 7 m:* it overruns the hero by 3 m, so backing away along it does not clear it; one 0.6 m step sideways does, in a fifth of a second at any class's speed.
  - *1.0 s:* a little longer than the viper's 0.9 s coil, because the line starts at a shadow, not at a body.
  - *Dive 14:* the viper's strike.
  - *Grounded 2 s:* in a cycle of 8–10 s, 2 s of free shots; a 50 HP body lasts about two windows.
  - Pets ignore it aloft (it is no target) and bite it on the ground as any enemy. It never leaves the roster in this design. No Elite or affix in this design.

---

## 9. Bosses

Both campaigns have a boss every five stages. Arena has a separate boss pool and uses wave numbers.

### 9.1 Boss design rules

Give attacks distinct warnings and a safe response through positioning. Check readability on a phone, including when a pet or another warning overlaps the target. Tune phase transitions, summons, cover and recovery windows per encounter.

### 9.2 Campaign boss roster

| Stage | Jungle | The Sunscar |
|---|---|---|
| 5 | Old Croaker | Duneclaw |
| 10 | Mother Pitcher | Shardback |
| 15 | Mossguard Warlord | Sunscar Hierophant |
| 20 | Thornheart | Sundial Colossus |
| 25 | Gravemaw | Carrion Matriarch |
| 30 | The Apex | The Buried King |

- **15 Mossguard Warlord** blocks frontal attacks. Bait a charge into a stone to create an opening.
- **20 Thornheart** — a strangler tree round a shrine, rooted in the centre and always shootable; it grows spokes of thorn wall that block the player (not enemies), slams a root that bares its heart to double damage, plants seed pods that grow Rootlings unless shot, and from 66 % closes a thorn ring in from the edge, never sealing the strafe lane. *Teaches: space is a resource — don't get cornered.* (JG-20a–h.)
- **25 Gravemaw** — burrows, surfaces under the player's *predicted* position. *Teaches: break your movement pattern.* Bitten, the player is thrown out of the ring, stopped short by walls; each window holds one tremor or rock spit; phase 2 at 50 % (overriding rule 3) surfaces twice and opens cracks that spill Frogs. Fought among four ruined pillars. (JG-25a–g.)
- **30 the Apex** — the Panthers' matriarch, the Jungle's last boss, and its one fast boss: always visible, no grass (owner, 2026-11-04). Dash lanes that stop at stones, a two-swipe rake, a long pounce onto a ring the roll answers with a landing window, and a feint with no ring and dark eyes. Two Shadow panthers at 66 %; alone at 33 %, chaining three lanes and a double pounce. *Teaches: read the tell under pressure.* (JG-30a–f.)

### 9.3 The Sunscar — stage 5, the Duneclaw

The Duneclaw is a giant sand scorpion with chipped sandstone-colored armor, six short legs, an oversized right pincer and a heavy segmented tail. Dusty ochre, umber and bleached bone keep the silhouette readable against the sand. The claw and stinger light up in the danger colour during their respective tells.

- **Pincer sweep.** The Duneclaw closes at a walk, opens its large claw and marks an arc in front of it. The arc holds its heading through impact. Walk past the edge or out of reach.
- **Tail slam.** It rears up and locks a circle at the player's feet. Walk out of the circle and turn back to fire while it pulls the stinger out of the sand. The slam pins it for 2 s.
- **Sandstone slabs.** Two cracked slabs sit flush with the floor on open sand. Bait the centre of the slam onto one to shatter it and extend the pin to 3 s. The slabs and debris carry no damage and do not obstruct movement or shots.
- **Phases.** It opens alone. At 66% it shakes loose three scorplings during a 1.5 s invulnerable beat and stays still while they start across the sand. At 33% another beat clears the surviving brood. The Duneclaw then follows every sweep with a fresh tail-slam tell and still gives the full recovery after impact.
- **First boss pacing.** Both attacks have distinct visual and audio cues and can be answered at walking speed. Aim for 75–90 s in a stage-5 Ranger damage probe. The usual north portal opens on victory.

---

### 9.4 The Sunscar — stage 10, the Shardback

Owner choice, 2026-11-18: a giant glassback beetle after the Duneclaw. The timings and mechanics below are the agent's implementation design. **Choose your position before the attack commits.** Stage 9 introduces the glassback silhouette; this boss develops positioning rather than reflecting attacks.

- **Body.** Broad, heavy, six-legged, with oversized forelegs and smoky ivory crystal wing cases over a dark umber underside. The cases open like a cracked geode in recovery. Warm pale facets, no cyan. Red-orange marks attack tells. The body turns at 360 degrees/s before committing and through recovery, with the cast heading held through impact. Rework the shipped Glassback source on its Beetle rig with separate wing cases and heavier proportions, rather than scaling the ordinary enemy alone.
- **Damage.** Always targetable and normally damageable outside the two phase beats. No reflection, shell immunity or exposed damage multiplier. An opening rewards uninterrupted firing time. Existing boss crowd-control immunity remains; shell recovery is scripted, not a stun effect.
- **Shard fan.** Stop, raise the forebody, and lock three straight ground lanes toward the hero's current position: centre and +/-25 degrees, each 12 m long and 1.2 m wide. Warn for 1.0 s, then resolve all three simultaneously for at most 14 damage per cast, followed by 1.25 s recovery. Raised glass-crystal splinters race along the clipped lanes when the fan fires. Step between lanes, outside their reach or behind the boss. Each lane ends at cover; behind that cover is safe. Nothing tracks after commitment.
- **Glass charge.** Lower the head and scrape the ground; lock a straight lane up to 12 m long and 2 m wide for 1.2 s. Charge at 10 m/s, stopping at cover or the arena boundary. The moving body deals 18 damage once per charge. Contact can reach 1.45 m ahead of the observed centre within the lane and before its cover or boundary cutoff. Walking sideways answers the tell. A launch flash leads into a wake that follows actual travel and fades at the stop. Normal completion gives 1.5 s recovery. No homing or extra contact damage.
- **Shell burst.** From 66%, brace and warn a filled 5.5 m radius disc for 1.2 s, then resolve once for 16 damage with a pale shockwave that expands to the edge of that same disc. The Ranger can walk clear from about 2 m out with a prompt reaction. This is a short-range ground burst, not an expanding ring. Recover with cases open for 2 s. It never overlaps a fan or charge.
- **Three pillars.** Three cracked sandstone pillars, roughly 1 m radius, block movement and shots. Keep them off the entry-to-portal route, with at least 3 m clear between their edges and other obstacles. A charge collision stops the boss, breaks only the first pillar struck and extends recovery to 3 s. The pillar stays solid through impact; collider and shot obstruction disappear together afterward. Rubble is cosmetic and harmless. Shots, fans, bursts, adds and the player cannot break pillars. Other cover stops a charge without breaking or extending recovery. Every attack remains answerable after all pillars are spent.
- **Ownership.** Unity reports the first obstruction's distance and stable pillar slot, or ordinary cover/boundary. Core decides stopping, one-use breakage and recovery; a view executes its event. Never infer a break from animation or treat every generic cover hit as a pillar. Boundary-only lanes must stop safely too. Consumed pillars persist across phase beats; a fresh fight restores all three. Pending hit reports must not affect a later cast or a recycled boss.
- **Phases.** 100–66% alternates fan, charge. At 66%, a 1.5 s invulnerable beat cancels pending attacks and summons two ordinary bombardier beetles; the rotation becomes fan, charge, burst. At 33%, another 1.5 s beat cancels attacks and clears surviving adds. Then fan leads into a freshly aimed charge with its full 1.2 s tell, followed by full charge recovery and a burst with its full tell/recovery. The final combo omits fan recovery. No pending damage carries across a beat. Adds grant no XP and die with the boss.
- **Pacing and feedback.** Show the full danger area in pale red. A stronger red layer fills from the boss towards each clipped lane end or the circle rim. The filled warning gives way to the release on the same combat tick. Target 90 s; accept 75–105 s in the stage-10 Ranger damage probe including beats. Determine HP from actual arrival level and weapon damage, not stage-5 HP. Audible tells: crystal rattle for fan, ground scrape for charge, rising brittle crack for burst. All ground tells remain readable through weather on a phone. No damaging weather, forced roll, new status effect or new button.
- **Flow and arena.** Only Sunscar stage 10 gains this boss. Preserve Duneclaw at 5, Jungle bosses and stage 9's glassbacks. Victory opens the ordinary north portal to stage 11. Use the existing Dunes arena and boss-owned cover presentation; no replacement of the shared arena or incidental navigation rebake.

---

### 9.5 The Sunscar — stage 15, the Sunscar Hierophant

A jackal high priest roughly 3.6 m tall with a stepped sandstone headdress, broad shoulders and
a separate sun-disc staff. The player reads the line on the floor, crosses its edge, then plants and fires.
Stage 14's priest introduces the target-priority problem that returns when the escort arrives.

- **Staff sweep.** The Hierophant walks into 4 m range and draws the staff back over a locked
  120° sector. After a 1.0 s tell it sweeps once for 16 damage, then recovers for 1.25 s. Walk
  around either side or back out of reach.
- **Sun seal.** The boss raises its staff and locks a 4 m wide strip from its feet through the
  hero's position to the Dunes boundary. A sandstone seal lights up and the strip warns for
  1.3 s before erupting once for 20 damage. The boss then recovers for 1.5 s. Step sideways
  across a long edge. The rectangle stays fixed through impact and cover does not block the eruption.
  Outside the marked strip is safe. Weather remains cosmetic.
- **Phases.** Open with a seal and alternate with the sweep. If the hero stays out of sweep reach
  for 2 s of pursuit, cast another seal. At 66% and 33%, the standard 1.5 s
  invulnerable beat cancels the current cast and restarts with a seal.
  Below 33%, every seal cast becomes a pair. After a 0.3 s gap, the second seal aims through the
  hero's new position, lights a different carving and gets its own full warning. The 1.5 s firing window
  follows the second impact. The boss is targetable and damageable outside phase beats.
- **Escort and ward.** After the first two completed attacks and their recovery, summon a Jackal
  Priest and Jackal Slinger. Both have 25% more HP, and the slinger deals 25% more damage.
  A replacement pair arrives 18 s after the last add falls. Both grant zero XP and die with the
  boss. The priest channels a visible tether that halves incoming boss damage and gives the priest
  priority in auto-aim. A hit that damages the priest breaks the channel for 5 s. Phase beats drop
  the ward and preserve the escort.
- **Presentation.** Use a low scrape for the sweep and a rising stone chime for the seal. Show the
  full outlined footprint from the first warning frame and fill it as time runs down. On the damage
  tick the staff chops down, and a glowing fracture, rising sandstone and rolling dust extend to
  the end of the locked strip. The seal's carving lights separately. The warning and eruption
  must stay legible through the Dunes' sandstorm at landscape phone scale.
- **Arena and pacing.** Spawn centrally in the existing Dunes with 1,050 base HP. Verify the
  walking escape near the walls and cover, and check that the escape edge stays visible at the
  normal landscape camera scale. Use the banked-point Stage 15 Ranger probe as a baseline and
  test a spent tree to check how much of the final phase a stronger build sees. Victory opens
  the usual north portal to Stage 16.

### 9.6 The Sunscar — stage 20, the Sundial Colossus

A walking sandstone monument with a recessed chest dial and an oversized right forearm shaped
like a sundial hand. It advances between attacks, plants its feet to cast, and lets the Ranger
stop and shoot after the arm lodges in the floor.

- **Sundial Sweep.** Three red-orange sectors form a dial across the floor. The boss aims the
  middle sector at the player and locks all three at the start of the warning. A scrape and a
  start marker show which side goes first. The arm hits each sector in order. Walk past the
  marked arc, wait for the arm to lodge, then fire during recovery.
- **Stone Stomp.** After a sweep, if the player is still close, the boss lifts a foot and marks
  a short circle around itself. Step outside the marked disc before the stomp. A rising stone
  knock distinguishes its warning from the sweep.
- **Phases.** At 66% two Jackal Slingers arrive once and the sweep crosses the sectors faster,
  with the same warning duration. At 33% the beat clears any survivors. The arm now sweeps back
  across the same sectors after a fresh warning. The longest firing window follows the return.
  Standard 1.5 s beats cancel the current attack. The boss stays damageable outside beats.
- **Arena and pacing.** Spawn centrally in the existing Dunes. The markings stay in world space
  through each attack. Cover still blocks ordinary shots, and weather stays cosmetic. Tune for
  75–120 s from boss spawn to death with the Stage 20 Ranger. Validate walk-speed escapes near
  walls and cover, and check both sweep directions at landscape phone scale. Victory opens the north
  gate to Stage 21.

### 9.7 The Sunscar — stage 25, the Carrion Matriarch

A giant grounded vulture with a bone-white ruff, broad umber wings and pale spear-shaped
primaries. Reuse the existing carrion vultures for her brood and the Duneclaw sandstone slab
for Ruin Shove. Her airborne brood cycle is her defense.

- **Ground.** Ruin Shove sends a slab down a locked lane, then Carrion Pounce lands on a locked
  circle. Below 33% HP, she pounces twice with a fresh warning for each landing. Her heading
  turns smoothly whenever she reacquires the hero, including after casting and landing.
- **Brood Call.** Unlocked at the 66% phase beat. She summons up to two zero-XP carrion vultures
  and takes flight. She stays out of reach until both are dead, with her shadow visible. While
  aloft, she throws oversized Feather Spears down locked lanes. Cover stops the spears.
- **Carrion Dive.** The last vulture's death starts a fixed circular warning at the hero's
  position, adjusted to valid ground. The circle fills from the centre over 1.5 s. She lands
  when it is full, then stays open for her longest recovery. Each Pounce and Dive landing
  uses Gravemaw's eruption shake. Brood Call's repeat cooldown starts at the dive impact,
  with 18 s as the first tuning value.

### 9.8 The Sunscar — stage 30, the Buried King

The King fights in a burial court with a closed sandstone helmet and a separate scepter. His defeat completes The Sunscar. Check [BuriedKingBehaviour](../Assets/_Project/Core/Ai/BuriedKingBehaviour.cs) for attack selection and [the behaviour tests](../Assets/_Project/Tests/Core/Ai/BuriedKingBehaviourTests.cs) for timing and cleanup.

| Attack | What to read |
|---|---|
| Sweep and leap | Move clear of the 120° sweep within 4 m. For the leap, check both the approach lane and the landing. |
| Cast and recall | The outward throw marks a lane and landing. The King advances while the weapon is embedded. The return lane runs from the scepter to his new position. Each pass can hit once. |
| Spin | At 66% health the spin becomes available. Watch for repeated pulses during the active window. |
| Shattered Return | At 33% health the return can leave a fracture. After the catch, leave the marked line before it erupts. |

Test the arena perimeter with movement skills on cooldown. Check that the warning and scepter clear immediately when the King dies. Compare stages 25 and 30 with the same build to assess recovery windows.

---

## 10. Veilrot (disabled in Campaign)

The original Descent rules below describe the retained system. Both campaign definitions have `_hasVeilrot` switched off.

### 10.1 How it works

- **Veilrot** is a 0–100 meter, always visible, starts at 0.
- **Pact nodes** (§13.2) are corrupted versions of ordinary tree nodes — ~1.8× stronger, and they add **+10 to +20 Veilrot**.
- Veilrot never decays. It's reduced only by spending Essence at a Sanctum, or at rare Cleansing shrines.

### 10.2 Thresholds

| Veilrot | Effect |
|---|---|
| **25** | All enemies +5% move speed. The Veil notices you. |
| **50** | A Revenant stalks you each stage, regardless of depth. Ambient audio shifts. |
| **75** | Max HP −20%. Screen edges begin to fray. |
| **100** | **The Claiming.** +100% damage, +30% move speed, dash cooldown halved — and you lose **1% max HP per second**, permanently, until you die. |

### 10.3 Why this is good

The Claiming turns the fail state into a **strategy**. A player at stage 34 with a dying run can *choose* to hit 100 Veilrot and buy 90 seconds of godhood to push two more stages. It converts "I'm about to lose" into "I'm about to gamble" — the most valuable emotional beat a roguelite can produce, and a great one to end a commute on.

It's also cheap: one float, four threshold checks, one state transition.

---

## 11. Platform and performance budget

This section is a design document section, not an engineering appendix, because **on mobile the perf budget dictates how many enemies exist, which dictates the difficulty curve.**

### 11.1 Device tiers

| Tier | Reference hardware | FPS target | Max concurrent enemies |
|---|---|---|---|
| **Low** | ~3-year-old budget Android (Snapdragon 6-series) | 30 | 18 |
| **Mid** | Mainstream current mid-range | 60 | 28 |
| **High** | Recent flagship | 60 | 40 |

Tier is auto-detected on first launch and overridable in settings.

### 11.2 The device-independence rule

**Difficulty must not depend on the player's phone.** When the concurrency cap bites, the spawn director spends the surplus threat budget on *quality* — Elites, expensive archetypes, extra affixes — rather than quantity. A stage-30 run is equally hard on a cheap phone and a flagship; it just looks different.

This is not optional. Without it, low-tier devices become easy mode and leaderboards are meaningless.

### 11.3 Rendering budget

| Budget | Low tier | Mid/High |
|---|---|---|
| Draw calls / frame | < 50 | < 100 |
| Triangles / frame | < 100k | < 300k |
| Realtime lights | 0 | 1 directional |
| Realtime shadows | None (blob decals only) | None (blob decals only) |
| Post-processing | None | Bloom (half-res, low quality) + vignette |

Techniques, in priority order:

1. **SRP Batcher** — the foundation in URP, on by default, needs compatible shaders.
2. **GPU Instancing** for the enemy swarm — one shared material and texture atlas across *all* enemy variants, with color/variation driven by per-instance properties. Instancing benefits are larger on mobile than desktop. Note the caveat: in URP, custom shaders need SRP Batcher compatibility disabled to instance.
3. **GPU Resident Drawer** (Unity 6) — worth evaluating for the dense stages; requires Forward+ and `Batch Renderer Group Variants: Keep All`. Claimed CPU rendering savings up to ~50% in object-dense scenes.
4. **Object pooling everywhere** — enemies, projectiles, VFX, damage numbers. Zero runtime instantiation during a wave.
5. **Watch overdraw, not compute.** Mobile GPUs are bandwidth-bound. Overlapping transparent VFX are the real killer in a horde game — cap simultaneous particle systems and keep alpha layers few.

The project already has `Mobile_Renderer.asset` and `Mobile_RPAsset.asset` in [Assets/Settings/](../Assets/Settings/) — those are the pipeline assets to configure, and the PC ones should be left alone.

### 11.4 Thermal and battery

A 20-minute run must not thermally throttle, or late stages get slower and *unfairly harder* on exactly the runs the player cares most about.

- 60 FPS is a *setting*, not an assumption. Default to 60 on mid/high with a 30 FPS battery-saver option.
- Cap frame rate explicitly (`Application.targetFrameRate`); never let the GPU render frames nobody sees.
- Sanctums and the pause menu drop to 30 FPS and idle the simulation — free thermal recovery at exactly the moment the player isn't looking at motion.
- **Profile on a real low-tier device.** Editor playmode bypasses mobile GPU drivers entirely, so Editor numbers are fiction.

---

## 12. Difficulty scaling — the math

The original budget model below describes generated encounters. Campaign stages use their authored wave plans. Arena pacing and rewards still need playtesting.

### 12.1 Threat Budget

Each stage *n* has a budget the spawn director spends on enemies:

```
B(n) = 40 + 12·(n−1) + 0.9·(n−1)²
```

| Stage | Budget | Rough composition |
|---|---|---|
| 1 | 40 | 10 Husks |
| 5 | 102 | Husks + Spitters + Bloaters |
| 10 | 221 | + Lungers, Weavers, first Elites |
| 20 | 593 | Full roster, several Elites |
| 40 | 1,877 | Dense mixed packs, multi-affix Elites |

Quadratic growth. Early stages ramp gently; deep stages get genuinely oppressive. Bosses are **not** paid from this budget — they're additive.

### 12.2 Wave count and concurrency

```
W(n) = clamp(2 + floor(n / 5), 2, 5)                    // waves per stage
C(n) = min(10 + floor(n / 2), deviceCap)                // deviceCap = 18 / 28 / 40
```

The concurrency cap does two jobs: it protects frame rate *and* readability (P1). On a phone, above ~28 enemies the screen stops communicating regardless of what the GPU can do. Surplus budget converts to quality per §11.2 — which is also the mechanism by which stage 60 differs from stage 30.

### 12.3 Stat scaling (deliberately shallow)

```
HP multiplier:      h(n) = min(1 + 0.06·(n−1), 4.0)     // soft-caps ≈ stage 51
Damage multiplier:  d(n) = min(1 + 0.035·(n−1), 3.0)    // hard cap
Speed multiplier:   s(n) = min(1 + 0.02·floor(n/5), 1.3)
```

Compare the shapes: at stage 40 the budget is **47×** stage 1, but enemy HP is only **3.3×**. That ratio is the entire design thesis. Difficulty comes from *more things doing more different things at once*, not from enemies absorbing more bullets.

### 12.4 Hard guardrails

Invariants. Violating them is a bug, not a tuning choice.

| Guardrail | Rule |
|---|---|
| **One-shot rule** | No non-boss attack may exceed **35% of max HP** at any depth. Boss attacks cap at **50%**. |
| **Spawn safety** | Nothing spawns within **6m** of the player. Revenant teleports are exempt but telegraph 0.5s. |
| **Time to kill** | Track the 3–5 hit baseline (§6.2) with representative builds across both campaigns. Measure Arena separately after level 30. |
| **On-screen rule** | No damage originates from outside the camera frustum without a visible edge indicator. Tighter than the PC version of this rule — a phone screen shows less. |
| **Thumb rule** | Nothing critical may resolve in the bottom-left or bottom-right ~15% of the screen. Thumbs live there. |
| **Cover guarantee** | Every arena has a valid circle-strafe path at all times. |

### 12.5 Difficulty by mode

Both campaigns have a finish line. Check boss recovery windows and late waves with each hero, including a build with no Relics. In Arena, pressure should continue to rise after the hero reaches level 30. Measure how long a complete build stays effective against mixed waves.

---

## 13. Progression within a run

### 13.1 Level-up

Both campaigns use banked points and a paused tree. See [Characters §5](Characters.md#5-tree-structure) for point budgets, path choice and level caps.

The remaining sections describe the older Descent systems. Campaigns skip Pact offers, Sanctum and endless Ordeals.

### 13.2 Pact nodes — Veilrot inside the tree

One of the three offered nodes may appear as a **Pact** — visually corrupted, **authored** to roughly **1.8× the power budget** of the clean equivalent, granting **+10 to +20 Veilrot**. A Pact is written, not derived: it is usually a bigger version of the clean effect with a **downside** attached, which is what the examples below are and what no multiplication of the clean node could produce. *(Ruled at M6-11: the table's "~1.8×" had read as an operation while its own examples carried downsides; M6-05a shipped the examples' reading, so the table now says budget.)*

Pacts are not a branch or a class. *Any* node can appear in its corrupted form, so the temptation is continuous rather than a decision made once at the start. This is what keeps §10 load-bearing at every single level-up rather than a system you interact with twice a run.

| | Clean node | Pact node |
|---|---|---|
| Power | Baseline | ~1.8× the budget, authored — may carry a downside |
| Veilrot | 0 | +10 to +20 |
| Flavour | Something you earned | Something you borrowed |

**Example clean:** +15% fire rate · +20 max HP · movement skill leaves a damaging trail · projectiles pierce 1 enemy
**Example Pacts:** +45% damage, −25 max HP *(+15 Rot)* · kills heal 4 HP, enemies spawn 20% faster *(+12 Rot)* · projectiles home, enemy health bars vanish *(+10 Rot)*

### 13.3 The Sanctum — the economy moment

After every stage. A small safe room, untimed. **No skills are offered here** — this is a shop, priced in Essence:

| Service | Cost | Effect |
|---|---|---|
| **Reroll** | 25 Essence (doubles per use) | Reroll your next level-up offer |
| **Banish** | 40 Essence | Permanently remove a node from this run's offer pool |
| **Heal** | 40 Essence | +30 HP |
| **Cleanse** | 60 Essence | −15 Veilrot |

Banish is the most interesting purchase: it's how a player *sculpts* their offers rather than just re-rolling luck, and it makes Essence a build tool rather than a vending-machine token.

### 13.4 Ordeals (deep-run modifiers)

From stage 25, each new biome loop applies a permanent stacking **Ordeal**, drawn randomly:

| Ordeal | Effect |
|---|---|
| **Famine** | Essence drops −40% |
| **Vigil** | Level-ups offer 2 nodes instead of 3 |
| **Swarm** | Concurrency cap +8 (device permitting), Husk cost halved |
| **Fracture** | Arena has 3 fewer cover pillars |
| **Hunger** | Veilrot gains +50% from all sources |
| **Echo** | Every 4th wave repeats the previous wave's composition at full strength |

Ordeals answer "how do you keep an infinite game interesting without infinite content" — a handful of global multipliers that recombine into distinct-feeling runs.

---

## 14. Meta-progression

Campaign victories permanently unlock heroes. Players also collect [Relics](#143-relics) and save a loadout for each hero. See [§15](#15-economy-summary) for the approved launch economy.

### 14.1 Soul Shards

The [current payout](../Assets/_Project/Core/Run/ShardPayout.cs) applies to both defeat and victory. Quitting a run does not grant a payout.

```
Shards = 10 × depth + 50 × defeated bosses + 25 × newly encountered enemy archetypes
```

[RunSession](../Assets/_Project/Core/Run/RunSession.cs) uses the current stage on defeat and the final stage plus one on completion. Bosses count only below that depth. The profile records previously encountered archetypes so each discovery pays once. See [§15](#15-economy-summary) for the planned launch changes.

### 14.2 Hero unlocks

**Owner decision · 2026-12-19 · Launch design.** Each campaign awards exactly one hero whose story and appearance fit its setting. Defeating the final boss for the first time permanently unlocks that hero and opens the next campaign in sequence, if available. Players can enter with any hero they own. Replaying a completed campaign is always optional.

| Milestone | Hero unlocked | Campaign access |
|---|---|---|
| New profile | Ranger, free from the start | Jungle |
| Defeat the Apex in Jungle stage 30 | Beastmaster | The Sunscar |
| Defeat the final boss of The Sunscar | [Dervish](Characters.md#38-dervish) (working name), an agile desert warrior who uses magic to fight at range | Both launch campaigns remain available |

Campaign heroes cannot be bought with currency or real money. The victory is sufficient, with no second objective or claim fee. This supersedes the existing 5,000-Shard shortcut for Beastmaster. The third hero is required for launch.

**Heroes screen.** Show all campaign heroes from the start, including locked ones. Players can inspect each hero's skills and classes (specialization paths) and see the exact unlock condition. No playable trial or training room is planned for launch.

**Future releases.** Event and premium heroes are separate from campaign rewards.

- Players earn event heroes by completing event challenges. Events return so players who missed the original event can still earn its hero.
- Premium heroes may be sold directly for real money once the free roster reaches roughly four or five heroes. Each offers a distinct playstyle with comparable combat strength to free heroes. No campaign or challenge may require a premium hero. Playable trials are outside the current scope.

### 14.3 Relics

**Owner decision · 2026-12-19.** The system rules below are approved for 1.0. Relics let two players use the same hero and specialization in different ways.

> **Before implementation, review every Relic with the owner and agree on its exact effect.** No individual Relic has been approved yet. Names, effects, values and unlock conditions from brainstorming are examples. For each proposal, review what triggers it, who or what it affects, its limits and drawbacks, and how it interacts with skills, specializations and other Relics. Check that it preserves each specialization's defining abilities.

**Collection and slots**

- Launch with **21 Relics**. All three heroes can use the 12 universal Relics. Each hero also has three exclusive Relics.
- Each hero starts with three open slots. Equip up to three distinct Relics, including at most one exclusive to that hero. All three slots can hold universal Relics. Players may leave any slot empty.
- Unlock each Relic once per profile. A universal Relic can appear in several heroes' saved loadouts at once. There are no duplicate copies.
- Save each hero's loadout separately. Players can change it freely before a new run. The selection stays fixed throughout the run. Continue restores the original selection even if the player changed that hero's loadout for Arena in the meantime.

**Effects and balance**

- Relics work in Campaign and Arena. Every campaign must be completable with empty slots and without playing Arena.
- Ordinary Relics grant a modest benefit without a required penalty. Cursed Relics pair a strong benefit with a meaningful drawback. Some hero-specific Relics may also have drawbacks.
- Offensive, Defensive, Mobility, Utility and Cursed are browsing filters. They impose no slot restrictions.
- Each Relic has one fixed effect in 1.0. There are no upgrade levels, rarity tiers or separate equipment system. Branching evolution remains a future idea.

**Acquisition.** Planned sources include Arena wave milestones, hero challenges, achievements and spending currency earned through play. Events may offer Relics later. No direct real-money sales. Exact rewards, prices and unlock conditions remain open for the economy discussion.

---

## 15. Economy summary

**Owner decision · 2026-12-19.** Soul Shards are the only permanent currency in version 1.0. Players earn them through play and choose which shop Relic to unlock next. Other Relics come from starting grants, hero unlocks, achievements and challenges. There are no Gems or direct sales of Shards or Relics.

### Launch monetization

Version 1.0 uses optional AdMob rewarded ads in three places. There are no banners or forced ads.

| Placement | Reward | Limit |
|---|---|---|
| Campaign defeat | Revive the hero | Once per Campaign run |
| Arena results | Double the run's Soul Shards | Once per Arena run, with no cap on the bonus |
| Shop | Claim 50 Soul Shards | Once per day |

**Supporter Pack.** A one-time purchase grants permanent access to all three rewards without watching ads, plus an exclusive Supporter badge. The same limits apply. The initial test price is US$3.99. Arena still has no revives.

### Economy playtest

**Timing agreed on 2026-12-19.** Set final payouts and prices after the third hero, Arena and Relics are all playable. Measure campaign completion times, typical Arena run length and wave reached by hero, and time to acquire a desired Relic. Compare the usefulness of each Relic across builds. The daily reward and Supporter Pack price above are also provisional.

The following values are starting points for testing. They are separate from the existing payout formula in §14.1.

| Source or purchase | Initial proposal |
|---|---|
| Campaign | Award first clears once and retain them after defeat. Give 10 Shards per ordinary stage, 50 per regular boss stage and 200 for the final boss, plus 300 for campaign completion. No repeat payout. |
| Arena | Start testing at 5 Shards per completed wave and 25 extra per boss. Raise both rates in later waves up to a cap. Compare earnings per minute including restart time before finalizing values. |
| Achievements and challenges | Award Shards or unlock specific Relics. Milestones and amounts remain open. |
| Universal Relics | Start with 3, earn 3 from achievements and offer 6 in the shop at 500 Shards each. |
| Hero-specific Relics | Per hero, grant 1 with the hero, award 1 for a hero challenge and offer 1 for 750 Shards. |

### Existing build and original Descent systems

| Currency | Scope | Source | Sink |
|---|---|---|---|
| **XP** | Single run | Every kill but a boss's adds | Levels → one skill-tree node each |
| **Essence** | Single run | Stage clear, Elites, bosses | Sanctum shop: reroll, banish, heal, cleanse |
| **Soul Shards** | Permanent in the current build | Awarded at run end | Existing Beastmaster shortcut, superseded for launch by [campaign rewards](#142-hero-unlocks). |
| **Veilrot** | Single run | Pact nodes, some Ordeals | Cleansing (Essence), Cleansing shrines |

XP comes directly from kills. The original Sanctum design uses Essence from stage clears, elites and bosses. Neither campaign opens the Sanctum.

---

## 16. UI and feedback

### 16.1 HUD layout (landscape, safe-area aware)

The UI needs a landscape pass before launch. The layout must leave both thumbs room to move while keeping health, XP, banked points, stage or wave, boss warnings and pause accessible.

- Keep active skills on the arc with a visible cooldown and Auto/Manual state. Movement has its own control. Account for Beastmaster's Hound health and Ride control.
- Show a threat's warning clearly even when effects, health bars and cover overlap.
- Campaign HUDs omit the Veilrot meter and Sanctum shop currency. Verify mirrored controls and safe areas on a narrow phone.

### 16.2 Health bars — yes, but not on everything

Health readability matters, and it matters most on the things you're deciding about. But 28 floating bars on a 6-inch screen is noise, not information, and it directly attacks P1.

So: **health is always readable, but expressed three different ways depending on what's carrying it.**

| Who | Treatment |
|---|---|
| **Player** | Always-on bar, top-left, large, with ghost-damage trail and a numeric readout. Never ambiguous. |
| **Bosses** | Big segmented bar across the top of the screen, one segment per phase, so the player can see a phase transition coming. |
| **Elites** | Persistent bar above the unit. They're priority targets — you're making decisions about them, so you need the number. |
| **Basic enemies** | Keep their archetype colour at every HP value. A thin bar appears above the unit on hit, then fades after 2s. |

**Owner ruling (2026-10-28):** bodies do not darken as health falls. Basic enemies show damage through their brief bars; Elites keep a persistent bar, and bosses use the segmented boss bar. Hit flash, telegraph glow and death dissolve do not change the resting archetype colour.

**Settings toggle: "Always show enemy health bars"** for players who want the full readout. Off by default, and we should watch playtests to see whether the default is right — if most people turn it on immediately, the brief bar may need a longer display time.

### 16.3 Game feel checklist

Non-negotiable — this is what separates a prototype from a game:

- Hit-stop on player hits (40–60ms), scaled to damage
- **Haptics**: light on hit dealt, heavy on damage taken, medium on dash. With an off switch.
- Screen shake on damage taken, ability use, boss slam — **with a 0–100% slider**
- Enemy hit flash (white, 80ms) + directional knockback
- Death: enemies dissolve upward into soul particles. No ragdolls (physics cost, and they read badly from above)
- Damage numbers: **off by default**, toggleable — they're clutter on a small screen
- Low HP: desaturation vignette + heartbeat audio below 25%
- Every projectile has a visible tracer and a faction-distinct silhouette

### 16.4 Color language (P1)

Use cyan for player health and hero effects. Keep red-orange, violet and gold off player characters. Frame buttons in stone or bone and avoid red and gold buttons. See [Palette](../Assets/_Project/Game/Presentation/Palette.cs) for the UI colours.

[Dervish's magic](Characters.md#383-combat-effects) uses a thin cyan rim around silver-white effects to identify friendly attacks. Her outfit and physical War Fans carry no cyan. Her health bar follows the shared cyan rule.

| Color | Reserved meaning |
|---|---|
| **Cyan** `#22D3EE` | Player health, friendly projectiles, movement trails and safe portals. |
| **Saturated red-orange** `#FF4A1F` | **Danger.** Enemy projectiles, telegraphs, hazard zones. Used for *nothing else, ever.* |
| **Violet** `#A855F7` | Veilrot, Pacts, corruption |
| **Warm gold** `#FBBF24` | Reward accents and Essence. |
| Desaturated bone / ash | Everything else — environment, neutral props |

Environment art stays desaturated so gameplay-critical colors pop. This is why low-poly works here: it's cheap *and* it enforces the readability pillar. It also survives outdoor screen glare, which a muddy, detailed art style would not.

### 16.5 Buffs and debuffs

**Owner ruling (2026-11-02).** A timed status is a **buff** or a **debuff**, judged by its *wearer*: haste on an enemy is a buff even though it is bad news for you. **A heal is neither** — an instant heal is an effect, never a status. A heal spread over time (regen) is a buff.

| Family | Side | Examples | Stacking | Bosses |
|---|---|---|---|---|
| Crowd control | Debuff | stun, root, slow | longer refreshes; strongest slow wins | half duration |
| Damage over time | Debuff | poison (burn, bleed later) | stacks add, capped; one shared timer | full |
| Stat down | Debuff | weaken, armour break | strongest wins | full |
| Stat up | Buff | attack up, defense up, attack speed up, haste | strongest wins | full |
| Regen | Buff | heal over time | strongest wins | full |

Families are a design and code idea, not UI text. Each status also has a **priority** that orders its icon.

**Where it shows.** Icons sit above the HP bar, debuffs first, then buffs, each by priority, with a timer sweep and a stack count above 1. On a phone a full row on every enemy is noise (P1), so:

- **Basic enemies:** the body carries the read (stun stars, root vines, frost, poison bubbles); the bar shows **one** icon, the highest-ranked.
- **Elites:** up to four icons.
- **Bosses:** a row under the boss bar, once a boss can carry one.

---

## 17. Art and audio direction

### 17.1 Art

Playable heroes and their specializations share the [character art guide](Character-Art-Guide.md). Use the production Ranger and Beastmaster as primary references for head and limb proportions, facial simplicity, silhouette and shading. Preserve each hero’s identity, equipment, movement and [colour rules](#164-color-language-p1).

Use KayKit packs and generated models on compatible KayKit rigs. Keep weapons as separate props. Favour low-poly shapes with strong silhouettes. See the [Blender workflow](../Tools/Blender/README.md) and [asset versions](../Assets/ThirdParty/KayKit/VERSIONS.md).

- Characters: **400–2,500 tris** for the crowd, **one shared material and atlas across all enemies** for instancing. Smooth shells cost triangles but not vertices, and skinning is paid per vertex: M7-05n's Frog is 2,300 triangles on fewer vertices than the 1,200-triangle faceted one it replaced. A player body may match its KayKit counterpart (Ranger has 8,900 body triangles including the disabled quiver, 8,645 visible before the bow)
- No normal maps, no per-enemy Animator where a simple skinned or vertex-animated loop will do
- Environment: modular kit per biome, 6–10 pieces, all sharing one atlas
- **Enemy silhouettes must be distinguishable as pure black shapes at phone scale.** Confusable in silhouette means one gets redesigned.
- Lighting: fully baked + light probes. One directional light on mid/high, zero realtime shadows anywhere.
- Post: bloom (half-res, low) + vignette on mid/high; nothing on low. No motion blur, no DOF, no SSAO.

### 17.2 Audio

Audio sourcing remains open. The following are design targets.

- **Combat music layers** with wave intensity: base → percussion → lead, cross-fading at wave boundaries.
- **Every telegraph has an audio cue** — but design so the game is fully playable **muted**, because most mobile play is silent. Audio reinforces; it never carries information alone.
- Boss music is unique per boss and drops out for a half-second at phase transitions.
- Compressed formats, aggressive streaming — APK size matters for install conversion.

---

## 18. Accessibility and options

During the landscape redesign, check mirrored controls, joystick reach, screen shake, haptics, readability without colour alone and playability while muted. Provide separate music and sound effect volume controls. Additional options under consideration include joystick sizing and opacity, HUD opacity and colourblind palettes. Confirm availability against the Settings screen before documenting a feature as shipped.

---

## 19. Scope

### Google Play 1.0

These are design decisions. Implementation and release verification are separate work.

| Area | Launch scope |
|---|---|
| Platform and UI | Android in either landscape orientation. Rework the menus, battle HUD and skill screens before release. Whether to rebuild the UI from scratch remains open. |
| First-run tutorial | Teach movement, stopping to fire as Ranger, dodging, spending the first skill point and choosing a specialization as each becomes relevant in Jungle. |
| Settings | Provide [player settings](#18-accessibility-and-options) for music and sound effects, controls, screen shake, haptics and performance. Preserve preferences across sessions. |
| Android performance | Verify dense fights and repeated runs on low-end and mid-range phones against the [device targets](#111-device-tiers). |
| [Offline and cloud saves](#47-offline-and-cloud-saves) | Preserve progress through interruptions, restarts and upgrades. Support separate Campaign and Arena resumes and optional cloud recovery through a replaceable provider. |
| Play | [Campaign and Arena](#45-modes), with two campaign places and three [heroes](#142-hero-unlocks). |
| Campaign recovery | Give every hero a way to recover health during a Campaign run, independent of specialization, Relics and the optional revive. |
| Sound | Cover combat, enemy warnings, menus and rewards with sound effects. Include music and keep the game playable while muted. See [audio direction](#172-audio). |
| Progression | [21 Relics](#143-relics), achievements and hero challenges. Review each Relic with the owner before implementation. |
| Economy | [Soul Shards and the Relic shop](#15-economy-summary), optional rewarded ads and the Supporter Pack. [Balance the economy](#economy-playtest) once all three heroes, Arena and Relics are playable. |

**Dervish design.** D13 gameplay and the B01 costume are approved. Complete [art style alignment](plan/Dervish-Implementation.md#dervish-art-style-alignment) and obtain separate owner authorization before specialization production. [Bladedancer](Characters.md#391-bladedancer) has six skills and twenty ranks ready for playtest tuning once implemented. Sandweaver and Windwalker still need their skills and ranks.

**Deferred.** The Rift, Boss Rush, events, premium heroes, paid skins and paid animations are outside the launch scope. Revisit them after release.

## 20. Milestones

See the [release and review checklist](plan/ROADMAP.md) for outstanding work and [harness progress](../.amh/progress.md) for assigned tasks.

---

## 21. Open questions

- **Third hero.** Complete the [Dervish design](Characters.md#8-open-questions).
- **Relics.** Agree on individual effects before implementation, then test combinations and [balance payouts](#economy-playtest).
- **UI.** Decide how much of the existing interface to rebuild during the landscape redesign.
- **Campaign recovery.** Decide when healing is available and how players trigger it. A limited-use Soul Flask and a Healing Fountain after bosses are candidates. Tune recovery across a full campaign in playtests.
- **Devices.** Confirm the minimum supported device on hardware.
- **Weapons and audio.** Weapon swapping and audio sourcing remain undecided.

### Proposals for future review

These proposals carry no launch commitment. Decide on each separately before assigning it to a release.

| Proposal | Decision to revisit |
|---|---|
| Campaign map | Show Jungle and The Sunscar on a world map in Places, with progress and unlock conditions. |
| Expanded Campaign results | Show kills, damage, build, cause of defeat, personal best and a Retry button. [Arena records and results](#46-arena) already have their own scope. |
| Boss introductions | Give each boss a short entrance with a name, title and music transition. |
| Progress and next goals | Show the player what they have completed and which unlock or challenge to pursue next. |
| Bestiary | Let players review enemies they have encountered. |
| Daily rewards | Add a login reward system separate from the [daily shop reward](#launch-monetization). |
| Daily quests | Offer a rotating set of daily objectives. |
| Online leaderboards | Compare scores online in a future release. Arena keeps local records in 1.0. |

---

## 22. Glossary

| Term | Meaning |
|---|---|
| **Vail** | The veil/vale between living and dead. The setting. |
| **Vailkeeper** | The player character. A warden of the boundary. |
| **Stage** | One numbered campaign encounter. Each place has 30. |
| **Wave** | A group of spawns. Arena records use the highest wave reached. |
| **Place** | A campaign with its own stage and boss roster. |
| **Hero** | Playable character selected before a run. |
| **Path** | A specialization chosen for one run. |
| **Relic** | A permanent unlock equipped before a run. |
| **Threat Budget** | Points the spawn director spends on enemies per stage. |
| **Threat Cost** | What one enemy costs from the budget. |
| **Focus** | Fire-rate ramp for standing still. |
| **Sanctum** | Between-stage shop, switched off in Campaign. |
| **Pact** | Descent upgrade that adds Veilrot. |
| **Veilrot** | Descent corruption meter, switched off in Campaign. |
| **The Claiming** | Veilrot 100 state: enormous power, terminal HP drain. |
| **Elite** | A buffed enemy with an affix. Priority target. |
| **Ordeal** | Global run modifier applied at deep biome loops. |
| **Essence** | In-run currency for the Sanctum shop. |
| **Soul Shard** | The only permanent launch currency. Earned through play and spent in the Relic shop. See §15. |
| **Descent** | Original endless stage mode. It remains unlisted at launch. |
| **Device tier** | Low / Mid / High perf bracket driving concurrency caps. |
| **Oathbound** | Paladin starter in the historical Descent design. Ranger starts unlocked at launch. |
| **Gravecaller** | Necromancer class. Raises Wights, thrives on Veilrot. |
| **Emberwright** | Wizard class. Slow AoE, spends Veilrot. |
| **Wight** | Autonomous minion raised by the Gravecaller. |
| **Aegis** | The Oathbound's regenerating shield. |
| **Auto-cast** | Default behaviour of every active skill — fires on cooldown when its trigger condition is met. |
| **Manual** | An active skill mode that requires a tap to cast. The arc supports up to six active skills. |

