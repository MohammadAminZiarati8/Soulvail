# Soulvail — Game Design Document

**Version:** 0.2 (founding draft, mobile-first)
**Date:** 2026-09-06
**Engine:** Unity 6.3 (`6000.3.23f1`), Universal Render Pipeline 17.3, Input System 1.20
**Target platform:** **Android** (phone-first, portrait). PC is a possible later port, not a design constraint.
**Perspective:** Top-down twin-stick — *decided*
**Companion docs:** [Characters.md](Characters.md) — classes, skills, in-run trees · [CoreCombat.md](CoreCombat.md) — movement, targeting, attack, skill casting (build spec)
**Mode:** V1 ships one mode, **Descent** (endless). More modes later — see §4.5.
**Status:** Vision agreed. Numbers below are *starting values to be tuned*, not laws.

---

## 1. One-paragraph pitch

**Soulvail** is a fast, arena-based 3D action roguelite for Android. You pick a Vailkeeper — a paladin, a necromancer, a burning zealot — and descend through an endless, ordered sequence of stages inside a collapsing afterlife. Each stage is a sealed arena: kill everything, a gate opens, you descend. Kills level you up, and every level lets you take a skill from your class's tree — passives, auras, and actives that cast themselves while you concentrate on staying alive. Every fifth stage is a boss. Every stage is harder than the last — forever, until you die.

Your weapon fires itself; **your thumb is for surviving**. The twist is **Veilrot**: the strongest version of every skill is its corrupted one, and every corrupted pick brings the Veil closer. Push too far and it claims you mid-run — which is either how you die, or the most powerful thing that can happen to you.

Runs are short (8–20 minutes), deaths are frequent and total, and the question the game keeps asking is: *how much of yourself will you spend to see the next floor?*

---

## 2. Design pillars

Every decision below should be traceable to one of these five. If a feature serves none of them, cut it.

| # | Pillar | What it means in practice |
|---|--------|---------------------------|
| **P1** | **Readable at a glance** | On a 6-inch screen with a thumb covering the corner, the player must always know what is about to hurt them. One reserved color for danger, clear silhouettes, telegraphs before every hit. |
| **P2** | **Movement is the answer** | Aiming is automatic. Positioning, dashing, and timing are the *entire* skill expression. Enemies exist to constrain space. |
| **P3** | **Escalation you can feel** | Difficulty rises through *new behaviour and new pressure*, not bigger health bars. The player should be able to name why stage 20 is harder than stage 10. |
| **P4** | **Meaningful, risky choices** | Every Sanctum offer should be a real decision with a downside. Power that costs nothing is not interesting. |
| **P5** | **Respect the phone** | One thumb should be enough. A run survives an incoming call. A 20-minute session doesn't cook the device or drain 20% of the battery. |

### Anti-pillars (things we are explicitly not doing)

- **No bullet sponges.** HP scaling is the last lever we pull, never the first. (See §12.)
- **No inventory management.** Upgrades are automatic and permanent for the run. No equipment screens, no stat comparison UI.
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

### Biomes (the layers)

| Stages | Layer | Visual identity | Mechanical identity |
|--------|-------|-----------------|---------------------|
| 1–10 | **The Ashen Reach** | Grey dunes, broken pillars, falling ash | Open arenas, few hazards. The teaching floor. |
| 11–20 | **The Drowned Choir** | Flooded cathedral, shin-deep water, distant singing | Water slows movement; sound-based telegraphs |
| 21–30 | **The Bone Orchard** | White tree-forms, dense cover, red sky | Sightline-breaking cover; ambush enemies |
| 31–40 | **The Static Halls** | Fractured geometry, glitching light | Moving/vanishing floor, teleport enemies |
| 41+ | **The Abyss** | Void with fragments of prior layers | Biomes recombine; escalating global modifiers |

Biome changes every 10 stages. Beyond 40 the Abyss loops previous layers with stacking **Ordeals** (§13.4).

**Places (owner's ruling, 2026-10-15; supersedes the layers above for the shipped build).** The player picks a *place*, and each place is a finite mode that ends on a boss kill (the Jungle: stage 30, a Warden stage). **Every place opens when the one before it is finished** — its final stage cleared. The first place is open from the start. Descent stays in the catalog but unlisted.

### The Sunscar (place 2)

The second place (owner, 2026-11-09). A golden desert of wind-cut sandstone. It opens when the Jungle's stage 30 is cleared (`UnlockedBy` the Jungle) and, like the Jungle, runs 30 stages to a final boss.

- **Palette.** Golden sand, pale sandstone, dusty ochre, bleached bone, long blue-grey shadows. **No cyan anywhere in the place** — cyan is the player's (§16.4). Sand gold stays dusty and pale so it never reads as reward gold, and no rock or cloth comes near danger red-orange `#FF4A1F`.
- **Arenas.** Square and south→north, like the Jungle's (§7.2): enter from the south, the portal opens to the north, the device turned sideways with the camera following as before. Low dunes, rock spurs and ruins as cover; open ground first.
- **Weather is visual only.** Sandstorms and quicksand are scenery. They never slow, push, hurt or root the hero or an enemy, and never hide or dim a telegraph, an enemy, a projectile or the portal: a storm thins around the play space, and quicksand is a ground texture with no rule. Any weather that changes play is a new ruling from the owner.
- **Enemies are open.** The Sunscar gets its own roster, decided one enemy at a time as each is built — no roster is planned ahead.

---

## 4. Core loop

Four nested loops. Each must be satisfying on its own.

### 4.1 Moment-to-moment (2–5 seconds)
> Read the threat → reposition → plant and burn → dash out of the counter-attack → repeat.

### 4.2 Stage (40–75 seconds)
> Enter sealed arena → clear 2–5 waves → arena unseals → Essence auto-collects → step through the Gate.

### 4.3 Level-up (every 25–90 seconds)
> Kills grant XP → level up → the game pauses → **take 1 of 3 skills** from your class tree → back to it.

This is the progression loop, and it fires *during* stages rather than between them. Full design in [Characters.md §5](Characters.md).

### 4.4 Run (8–20 minutes, or forever)
> Choose a class → Stage 1 → clear → **Sanctum** (shop) → Stage 2 → … → Boss every 5th stage → death.

Death is total. The tree is gone, the build is gone. Only which classes you've unlocked persists.

### 4.5 Modes

**V1 ships exactly one mode: Descent** — the endless run described above. No win condition; the score is depth reached.

More modes come later, and the only thing that matters now is that **a mode is a data object, not an assumption baked into the code.** A mode configures: the stage sequence, the difficulty curve, the win/lose conditions, which classes are legal, and any starting modifiers. Nothing in the run loop, spawn director, or class definitions may hard-code "endless" or "starts at stage 1."

Getting this boundary right at M1 costs almost nothing. Retrofitting it after three classes and a boss roster assume Descent is a rewrite.

**Places (UI-11b).** A mode may name the mode that opens it (`UnlockedBy`; none = open from the start, never itself, never an endless mode, no loops) and may be unlisted (`IsListed`) so the Places tab skips it. The Jungle is the first listed place, finite at stage 30; Descent is the endless mode, unlisted.

Plausible later modes, listed only to check the abstraction holds — **not designed, not committed**: a fixed-seed Daily with a leaderboard, a Boss Rush, a finite curated campaign with an ending, a Trial that hands you a pre-built tree and tests execution rather than luck.

---

## 5. Controls — the most important section in this document

On a phone, the control scheme *is* the game design. Everything downstream depends on it.

### 5.1 The core decision: one thumb moves, the gun aims itself

**Recommended: single fixed joystick + automatic firing + auto-target, with dash and ability as right-thumb buttons.**

This is the model Archero and Survivor.io use, and it dominates the genre for a reason: it eliminates the second stick entirely. Virtual twin-stick is a well-documented ergonomic problem — no tactile feedback, thumbs occlude a third of the screen, and precision aiming with a thumb on glass is genuinely bad.

Critically, **this makes our pillars stronger, not weaker.** P2 already says "movement is the answer." Removing manual aim doesn't remove skill — it concentrates *all* skill into positioning, which is exactly where we wanted it.

### 5.2 Layout (landscape)

**The game is landscape, either way up; portrait is not allowed** (owner, 2026-11-06; LS-01). The positions below were drawn for portrait; the UI rework re-derives them for landscape — the landscape switch itself moves no control ([ROADMAP › Landscape](plan/ROADMAP.md#landscape)).

| Input | Gesture | Notes |
|---|---|---|
| **Move** | Touch anywhere in the left 45% and drag | *Fixed* stick at the bottom-left, always visible; a touch anywhere in the zone grabs it (owner's ruling 2026-10-13; [CC §2.1](CoreCombat.md)). The floating stick survives as an option. |
| **Fire** | Automatic | Continuous, at the current target. No fire button. |
| **Movement skill** | Tap the fixed right-side button | 48dp minimum, set in from the bottom-right corner so passives fit below and right of it. Radial cooldown fill on the button. |
| **Active skills** | Tap = cast now · long-press = auto-cast on/off | **Owner, 2026-10-31 (supersedes "up to 4 manual buttons"):** every owned active is always a circle in an arc above and left of the roll — cooldown sweep, cyan ready glow, "A" badge while auto, padlock + unlock level while locked. Passives: small untappable icons in the corner. [CH §3.5](Characters.md). |
| **Status** | — | Buffs and debuffs on the player as icons beside the HP bar, each with its timer or stack count. |
| **Focus target** | Tap any enemy | Locks auto-aim to it until it dies. See §5.4. |
| **Pause** | Tap top-right icon | Small target, but non-critical and out of the way |

### 5.3 Alternate control modes (all ship in V1)

| Mode | Description | For |
|---|---|---|
| **Keeper** *(default)* | 1 stick + auto-aim + 2 buttons | Everyone |
| **Precision** | Right thumb becomes an aim stick; firing follows it. Dash/ability move to double-tap and two-finger tap. | Players who want manual aim (the Soul Knight audience) |
| **Drifter** | Drag-to-move anywhere on screen, no stick region, auto-aim | One-handed / accessibility |

**Left-handed mirror** is a toggle that flips the entire layout. This is cheap to build if the HUD is anchored properly from day one and expensive to retrofit.

### 5.4 Auto-targeting — where the depth lives

Naive "shoot the nearest enemy" would destroy this design. Our two best enemies exist to make the player *choose a target*: the **Warden** (immune from the front) and the **Choir** (heals everything nearby, never attacks). Nearest-target auto-aim would blindly chew on a Warden's shield forever.

So targeting has three layers:

1. **Threat scoring, not proximity.** The auto-targeter scores candidates on distance, damage-dealing potential, whether they're currently vulnerable, and a designer-set `targetPriority` per archetype. A Choir at 15m outranks a Husk at 5m.
2. **Tap-to-focus.** Tap any enemy to lock onto it; a reticle marks it until it dies or you tap elsewhere. This restores full target-priority agency with a single thumb-tap — no precision required, since the tap resolves to the nearest enemy within a generous radius of the touch point.
3. **Vulnerability awareness.** The targeter never picks an enemy it cannot currently damage. Against a Warden it holds fire and marks the shield — telling the player, in the game's own language, *"go around."* The answer is movement, which is the whole point.

A visible reticle on the current target is **mandatory**, not polish. Auto-aim that the player doesn't trust is worse than no auto-aim.

### 5.5 Focus — the plant-and-burn rhythm

Standing still for **0.4s** begins ramping fire rate to **130%** over the following second; moving drops it instantly.

This gives the loop a rhythm — *dodge, plant, burn, dodge* — and creates a real risk/reward tension on a control scheme that otherwise has only one input. It's a softer version of Archero's stop-to-shoot: we never take the gun away, we just reward commitment.

**Flagged for M0 validation.** If it doesn't feel good with capsules, cut it. It's two lines of code either way.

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

The player picks a **class** at the start of every run. Each has its own weapon behaviour, movement skill, signature passive, Veilrot relationship, and skill tree. The V1 roster is **Oathbound** (paladin), **Gravecaller** (necromancer), and **Emberwright** (wizard) — full detail in [Characters.md](Characters.md).

This section defines what is **true for every class**. Anything not listed here varies per class.

### 6.1 Shared constants

Per-class values (HP, speed, weapon) live in [Characters.md §3](Characters.md). These do not vary:

| Constant | Value | Notes |
|---|---|---|
| Passive regeneration | **None** | Healing is scarce and deliberate. The Oathbound's Aegis shield is the sole exception, and it's a shield, not health. |
| Movement-skill i-frames | Full duration + 0.05s | Generous on purpose — dodging must feel reliable through touch latency |
| Hit i-frames | 0.5 s | Prevents multi-hit chip death in a swarm |
| Collision | `CharacterController` | Not rigidbody. Predictable, cheap, no physics jank. |
| HP range across classes | 70–140 | Anything outside this band breaks the one-shot rule's arithmetic (§12.4) |
| Speed range across classes | **3.0–3.4 m/s** | Every class must feel faster than almost every enemy. **Scaled from 5.4–6.2 at M5-02**, by the same 0.5556 the owner's M2-03 retune already applied to the Oathbound — which is why the *rule* is unchanged and only the numbers moved. See [Characters.md](Characters.md) §3 and [CoreCombat.md](CoreCombat.md) §2.5. |

### 6.2 Weapon rules

Weapons differ per class, but all obey the same laws:

- **Projectiles only, never hitscan.** The player must see their own DPS in flight, and travel time is what makes enemy positioning matter.
- **Automatic fire.** No fire button exists (§5.1).
- **No ammo, no reload.** Resource management is not this game's texture.
- **Pooled and hard-capped**, single shared material. On mobile, an uncapped bullet-hell is a frame-rate incident waiting to happen.

**The primary balance invariant of the whole game:**

> A basic enemy dies in **3–5 hits from any class, at any depth.**

The band is the *weapon's*. A signature that spends a run's worth of not being hit is allowed to beat it: the Emberwright at full Kindling kills a stage-1 Husk in two ([CH §3.3](Characters.md#33-emberwright--wizard), M6-07a).

At stage 1 an unlevelled class kills a Husk in ~3 hits. At stage 30 a well-built one should still kill a Husk in ~3–5 hits, because tree power and enemy HP scale together by design. If basic enemies start taking 10 hits, the curve has failed and no amount of content fixes it.

**This holds up to the death horizon and not past it** — see §12.4's TTK row and §12.5. **And it is not holding today, measured rather than assumed:** at M5-08 the Oathbound killed a Husk in 4 hits at every stage from 4 to 16, while the Gravecaller went 4 → 8 by stage 16 with **its entire tree taken**. The cause is the tree rather than the player: the Gravecaller's twelve nodes carry **one** weapon-damage node, so its damage grew 15 % over nineteen stages against a Husk's 108 %. **"Tree power and enemy HP scale together by design" is the design; it is not yet the game.** M8-05 owns closing that gap.

### 6.3 Skills

Skills come from the in-run tree, not from a pre-run loadout. Every class has:

- **One movement skill**, fixed, on a permanent button. It is class identity, not a choice — Charge is what the Oathbound *is*, as Blink is what the Emberwright is.
- **Passive skills** — always on, no input.
- **Active skills** — on cooldown, and **auto-cast by default** when their trigger condition is met.
- **A per-skill Auto/Manual toggle.** Default Auto. Set a skill to Manual and it stops auto-casting and takes one of **4 manual buttons**, cast by the player. Changeable any time, including mid-run.

Design and rationale in [Characters.md §4](Characters.md); full implementation spec in [CoreCombat.md §6](CoreCombat.md). The short version: auto-cast is the *default* because the entire skill expression of this game is positioning, and a player who never opens the menu gets a complete game with one button. Manual is opt-in depth for players who want to time things themselves.

---

## 7. Stage structure

### 7.1 Anatomy of a stage

1. **Arrival** (≥ 2s) — a quick cyan-white flash out of the last gate; the hero appears at the wall opposite the Gate and walks in on their own, a STAGE N card shows for ~2s, the boundary seals, and after a short beat (1s) the first wave telegraphs. Arenas never repeat the previous stage's (SF-02, SF-03).
2. **Waves** (2–5) — enemies spawn from ground portals with a 0.8s telegraph ring. Never within 6m of the player.
3. **Clear** — the last kill plays ~1s of slow motion; barrier drops, remaining Essence auto-collects, the **Gate** wakes as a glowing cyan portal, an upright oval with a turning inner ring and a floor glow; no trail (SF-04). Standing still ~4s makes it swell and pulse harder (SF-01). All cyan, never gold (§16.4).
4. **Sanctum** (§13) — appears after every stage. Untimed. This is the breathing room, and where the run's identity is decided.
5. **Gate** — walk into it; the flash carries you to the next stage.

### 7.2 Arena design rules

- Roughly **36m × 36m** (a small room 24m × 24m), bounded, flat or gently tiered, run **south to north**: the player starts at the south end, the Gate stands at the north. Landscape is the phone's orientation only; it does not change the arenas' shape (owner, 2026-11-09).
- The camera follows the hero freely, as before LS-01; its wall bound was reverted (owner, 2026-11-09).
- **3–6 cover pillars** placed off-center, or **none**: an open arena (the Jungle's are, by the owner's call, 2026-10-26). One or two is a half-built room. Cover blocks enemy projectiles but not pathing.
- No dead ends. The player must always have a circle-strafe route.
- Camera never collides with geometry. No ceilings, no corridors.
- **V1 uses hand-built arena prefabs from a pool** (target 8–12 per biome), chosen at random per stage. Procedural generation is a V3 conversation at the earliest.

### 7.3 Pacing and session design

Waves overlap: wave *n+1* begins spawning when wave *n* is at 25% remaining. This kills the "chase the last enemy" dead time that ruins wave shooters. If fewer than 3 enemies remain and 8 seconds pass, survivors get a waypoint arrow.

**Mobile session rules (P5):**

- **A stage is a commute unit.** 40–75s means a player can always finish the stage they're in.
- **Pause anywhere, instantly**, including mid-boss.
- **Run state persists to disk at every stage boundary.** Android kills backgrounded apps without warning; losing a 15-minute run to an incoming call is unacceptable and would be the single most rage-inducing bug we could ship.
- **Sanctums are untimed** — they're the natural "put the phone down" point, and the natural resume point.

---

## 8. Enemies

### 8.1 Archetypes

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

**Design note:** the Choir and Warden are the two most important enemies in the roster. They are what force target selection and repositioning rather than "hold stick, watch numbers." They are also the two most likely to be broken by a lazy auto-aim implementation — guard them.

### 8.2 Introduction schedule

New enemies arrive one at a time, in a wave where they're the *only* new thing.

| Stage | Introduced |
|---|---|
| 1 | Husk |
| 2 | Spitter |
| 4 | Bloater |
| 6 | Lunger |
| 8 | Weaver + **first Elites** |
| 11 | Warden |
| 12 | **Affixes begin** (1 per Elite) |
| 14 | Choir |
| 17 | Revenant |
| 21+ | No new archetypes — new *combinations* and Ordeals (§13.4) |

*Owner, 2026-11-01:* in the Jungle the Choir's role is the **Moss Shaman**, met at stage 17 (JG-16); the Revenant's waits for a later place.

*Owner, 2026-11-02, overriding the 21+ row for the Jungle:* after stage 20 the Frog, Panther, Pitcher and bombers (Bloater/Puffball) leave the waves and appear only as boss adds and Elites. Each is replaced by a harder cousin on the same model — **Bullfrog** (leap gap-closer), **Shadow panther** (hunts in pairs, one flanks), **Thorn pitcher** (3-shot fan or ringed lobs), **Chain bomber** (death sets off nearby bombers). Two new archetypes: **Chameleon stalker** (22, the Revenant's role: invisible while still, strikes from behind), **Thornweaver** (24, plants short thorn walls on Thornheart's `ThornSystem`), ~~Lizard skirmisher squad~~ (27): *cut by the owner, 2026-11-04*; stages 26–29 reuse the roster (JG-26c).

By stage 21 the player knows the full vocabulary. Everything after is composition, density, and modifiers. **This is deliberate**: an endless game can't ship endless content, so depth must come from interaction between known parts.

### 8.3 Elites and affixes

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

Every 5th stage. Every 20th is an **Archon** — longer, multi-phase, with a biome transition after.

### 9.1 Boss design rules (non-negotiable)

1. **Every attack telegraphs ≥0.6s** with distinct visual *and* audio cues.
2. **Every attack has a safe answer** that costs positioning, not health.
3. **Phase transitions at 66% and 33% HP**, with a brief invulnerable beat that clears adds and resets pressure.
4. **Bosses spawn adds** — a lone boss is a DPS check, and DPS checks are boring.
5. **Boss HP is a function of expected player DPS at that depth.** Target fight length **75–120s** (shorter than a PC game — this is a phone). A 4-minute boss is a bug.
6. **The arena participates.** Each boss arena has one hazard the boss can weaponize.
7. **Boss attacks must read on a 6-inch screen.** Test every telegraph at phone size before calling it done.

### 9.2 V1 boss roster

| Stage | Boss | Hook |
|---|---|---|
| 5 | **The Warden of Ash** | A Warden that grew. Shield-slam shockwaves, ground fissures, summons Husks. *Teaches: attack from behind, keep moving.* |
| 10 | **Choirmother** | Immobile, ringed by rotating Weaver shields. Sonic cone broken by line-of-sight. *Teaches: target priority.* |
| 15 | **Mossguard Warlord** (Jungle) | A Mossguard grown into a chieftain: blocks from the front and turns slowly; a shield charge that a stone stops cold, stunning him back-open; a war cry that calls guards who lock shields with him; at 33 % the shield shatters. *Teaches: get behind it, and make the arena fight for you.* |
| 20 | **Archon of the Vail** (major) | Mirrors the player's own Pacts back at them — the more corrupt your build, the deadlier this fight. *Teaches: your choices have weight.* |

*Owner, 2026-11-01:* stage 15 is the Warlord's (JG-15). *Owner, 2026-11-02:* the Jungle's late bosses are —
- **20 Thornheart** — a strangler tree round a shrine, rooted in the centre and always shootable; it grows spokes of thorn wall that block the player (not enemies), slams a root that bares its heart to double damage, plants seed pods that grow Rootlings unless shot, and from 66 % closes a thorn ring in from the edge, never sealing the strafe lane. *Teaches: space is a resource — don't get cornered.* (JG-20a–h.)
- **25 Gravemaw** — burrows, surfaces under the player's *predicted* position. *Teaches: break your movement pattern.* Bitten, the player is thrown out of the ring, stopped short by walls; each window holds one tremor or rock spit; phase 2 at 50 % (overriding rule 3) surfaces twice and opens cracks that spill Frogs. Fought among four ruined pillars. (JG-25a–g.)
- **30 the Apex** — the Panthers' matriarch, the Jungle's last boss, and its one fast boss: always visible, no grass (owner, 2026-11-04). Dash lanes that stop at stones, a two-swipe rake, a long pounce onto a ring the roll answers with a landing window, and a feint with no ring and dark eyes. Two Shadow panthers at 66 %; alone at 33 %, chaining three lanes and a double pounce. *Teaches: read the tell under pressure.* (JG-30a–f.)

The Archon row above waits for a later place's stage 20.

Past stage 20, bosses recycle with stacking Ordeals and one previously-unseen attack pattern per repeat.

**The Archon is the design centerpiece.** It's where Veilrot becomes mechanical instead of numerical, and where the game's theme and its systems finally say the same thing.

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
  must stay legible through the Dunes' sandstorm at portrait scale.
- **Arena and pacing.** Spawn centrally in the existing Dunes with 1,050 base HP. Verify the
  walking escape near the walls and cover, and check that the escape edge stays visible at the
  normal portrait camera scale. Use the banked-point Stage 15 Ranger probe as a baseline and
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
  walls and cover, and check both sweep directions at portrait scale. Victory opens the north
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

---

## 10. Veilrot — the signature system

This is what separates Soulvail from every other mobile wave shooter. **If we cut one thing from this document, it should not be this.**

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

The heart of an endless game. The reference implementations — Risk of Rain 2's director/credit system, and the broad consensus that HP inflation is the *worst* available lever — point the same direction: **spend a budget on composition, and treat stats as nearly fixed.**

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
| **TTK invariant** | A basic enemy dies in **3–5 hits** **up to the death horizon** (§12.5). Drift above 5 *before* that horizon means HP scaling is too steep or player scaling too weak. **Scoped at M5-08, because "at every depth" contradicted §12.5**: if the power curves cross on purpose, TTK must exceed 5 eventually, so the unscoped rule forbade the very thing that makes Descent losable. Measured there: the Oathbound holds **4 hits flat from stage 4 to 16**; the Gravecaller drifts **4 → 8 by stage 16** and breaks the band at **stage 9**, which is a real violation inside the horizon and is **M8-05**'s. |
| **On-screen rule** | No damage originates from outside the camera frustum without a visible edge indicator. Tighter than the PC version of this rule — a phone screen shows less. |
| **Thumb rule** | Nothing critical may resolve in the bottom-left or bottom-right ~15% of the screen. Thumbs live there. |
| **Cover guarantee** | Every arena has a valid circle-strafe path at all times. |

### 12.5 The intended death horizon

Player power grows roughly **+8–12% effective DPS per stage** from levelling the tree. The threat budget grows quadratically. These curves cross — intentionally. That's what makes the game endless but losable.

**The rule this implies:** tree power must stay roughly *linear* against quadratic enemy scaling. If a completed tree makes a player unkillable, Descent has no failure state and everything in §12 is decorative.

| Player | Expected death depth |
|---|---|
| First-time player | Stage 4–8 |
| Competent, ~10 runs in | Stage 15–25 |
| Skilled, well-built tree | Stage 35–50 |
| Best-in-world | 60+ |

If everyone dies at the same depth, scaling is too steep. If good players never die, it's too shallow.

---

## 13. Progression within a run

Two separate moments, doing two separate jobs. **Level-up is progression. The Sanctum is economy.** They never overlap.

### 13.1 Level-up — the progression moment

Fires mid-stage, whenever XP crosses the threshold. Every 25–90 seconds depending on depth.

**In the Jungle (free-pick) a level banks a point and play goes on**: the level star shows the count, a toast says "LEVEL UP!", and tapping the star (or View Tree in the pause menu) pauses and opens the whole tree, where a banked point takes any available node. Overflow comes only once nothing is open. Pacts, Reroll, Banish and the half-tree splash are **off while free**, not removed. Detail in [Characters.md §5.1](Characters.md).

**Descent, until its classes are reshaped:** the game pauses, three skills are offered from the current class's tree, the player taps one, play resumes. The rules below describe this flow.

Full design — tree shape, node kinds, the levelling curve, auto-cast, pinning — is in [Characters.md §4–5](Characters.md).

Rules that belong here because they're global:

- **Offers are drawn at random from currently-available nodes**, not free-picked from the whole tree. Fast enough for a mid-combat interruption on a phone, and it preserves run variety.
- A **View Tree** toggle on the level-up screen shows the full tree with your path highlighted, for players who want to plan. Opt-in, so it never slows anyone else down.
- **Every node must change how you play, not just a number.** A pure "+5% damage" node is filler. Ship 81 nodes where half are stat lines and we've built a spreadsheet with a shooter attached.
- **Every node description must be readable in under 2 seconds on a phone.** If it needs two lines, redesign the effect.
- Nodes **stack additively within a family, multiplicatively across families** — builds compound without exploding.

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

Meta-progression does exactly one job: **unlock classes.** That's the whole system.

### 14.1 Soul Shards

Earned on death regardless of outcome. Dying must always pay something, or the loop breaks.

```
Shards = 10·(deepest stage) + 50·(bosses killed) + 25·(new archetype first encountered)
```

> **All three terms ship as of M6-09a.** The third was deferred from M4 to M6-09a because *first* is a
> **lifetime** fact: it lives on `PlayerProfile` v4 as `MetArchetypeIds`, and a run is paid for every
> archetype `ModeSpec.TryGetIntroduction` names in `[1, deepest stage]` that the set does not hold —
> **inclusive** of the stage died on, where bosses killed is exclusive (a body is met on arrival; a boss is
> only known dead once its stage is left). An empty set pays for everything, which over-pays rather than
> robs. The deferral's guard row, `Payout_HasNoArchetypeTerm`, was retired by the task it named.

### 14.2 What Shards buy

| Unlock | Cost | Also unlockable by |
|---|---|---|
| **Gravecaller** | 2,000 | Killing the Choirmother (stage 10) |
| **Emberwright** | 3,500 | Reaching stage 20 |
| Cosmetics | 100–300 | — (pure vanity, no power) |

Two paths to every class — **pay, or prove.** Grinders and skilled players both get there, and neither route is the wrong one.

### 14.3 There is no permanent power progression

No meta stats. No account level. No permanent upgrades. Every run starts every class from the same baseline; the only things that carry over are *which classes you can pick* and what you personally have learned.

This is a deliberate stance, and it buys three things:

- **Difficulty tuning stays tractable.** §12 is balanced against one fixed player baseline instead of a moving target that depends on how long someone has played.
- **Leaderboards mean something.** Depth reached measures skill, not hours.
- **A returning player is never behind.** Nothing decayed, nothing to catch up on. On mobile, where re-engagement after weeks away is the norm, this matters more than it would on PC.

If retention data later demands a permanent layer, it should be **classes and cosmetics — never power.**

> **Cut from v0.1: Anchors.** They existed to solve replay fatigue from re-running solved early stages. With the skill tree now in-run, replaying stages 1–10 isn't repeating solved content — it's rebuilding your build, which is the fun. The problem dissolved, so the system went with it.

---

## 15. Economy summary

| Currency | Scope | Source | Sink |
|---|---|---|---|
| **XP** | Single run | Every kill but a boss's adds | Levels → one skill-tree node each |
| **Essence** | Single run | Stage clear, Elites, bosses | Sanctum shop: reroll, banish, heal, cleanse |
| **Soul Shards** | Permanent | Awarded on death | Class unlocks and cosmetics. **Nothing that grants power.** |
| **Veilrot** | Single run | Pact nodes, some Ordeals | Cleansing (Essence), Cleansing shrines |

Essence per stage clear at depth *n*: `20 + 4·n`, plus 15 per Elite and 60 per boss, so income tracks the threat budget and shop services stay meaningfully priced at depth.

**Two deliberate choices worth defending:**

- **XP is granted on kill, not dropped as a pickup.** Manual pickup means chasing motes with a thumb stick, which is neither fun nor readable and directly contradicts P2. It also removes an entire category of on-screen clutter from a 6-inch display — with 28 enemies alive, a floor covered in collectibles is exactly the wrong use of pixels.
- **Essence drops from events, not bodies.** Keeping the two currencies on different rhythms — XP continuous, Essence lumpy — means the Sanctum shop feels like spending a reward rather than skimming a stream.

---

## 16. UI and feedback

### 16.1 HUD layout (portrait, safe-area aware; positions below were drawn for landscape and UI-08c re-derives the bottom controls)

The bottom corners belong to thumbs. Nothing important goes there.

| Element | Position | Notes |
|---|---|---|
| **HP bar** | Top-left | Large, with a delayed "ghost" bar showing damage just taken. Numeric `current/max` alongside. |
| **XP bar** | Thin strip along the very top edge | Fills toward the next level. Full width, 4px, ignorable but always there. |
| **Level** | Top-left, beside HP | Just a number |
| **Skill cooldowns** | Top-left, under HP | A row of small icons with radial fills. **Auto-cast skills need visible cooldowns** even though the player doesn't trigger them — otherwise the build is invisible. |
| **Movement skill** | On its own button | Radial fill on the button itself, never a separate readout |
| **Stage / wave** | Top-center | Fades 3s after wave start |
| **Essence** | Top-right | Small counter |
| **Veilrot meter** | Right screen edge, vertical | Grows visually more organic and invasive as it fills |
| **Enemies remaining** | Top-center | Only when ≤5 remain |
| **Off-screen threats** | Screen-edge arrows | Required by the on-screen rule (§12.4) |

HUD opacity is user-adjustable down to 40%. Screen real estate is the scarcest resource on a phone.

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

One rule, enforced globally:

| Color | Reserved meaning |
|---|---|
| **Cyan** `#22D3EE` | The player. Projectiles, dash trail, safe things. |
| **Saturated red-orange** `#FF4A1F` | **Danger.** Enemy projectiles, telegraphs, hazard zones. Used for *nothing else, ever.* |
| **Violet** `#A855F7` | Veilrot, Pacts, corruption |
| **Warm gold** `#FBBF24` | Essence, rewards, Gates |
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

**KayKit's style: low-poly, smooth-shaded, chunky proportions, strong silhouettes, emissive accents.** Chosen deliberately: producible by a small team, cheap enough for 28 enemies on a mid-range phone, and it forces the silhouette clarity P1 demands. The KayKit packs are the reference, so a made body sits beside a KayKit one: rounded shells that intersect, each one colour with a soft light-to-dark gradient from a shared atlas, a big head, and short thick limbs. **Not faceted:** a flat-shaded body reads as polygon art beside them, which is why the Frog was rebuilt (M7-05n).

- Characters: **400–2,500 tris** for the crowd, **one shared material and atlas across all enemies** for instancing. Smooth shells cost triangles but not vertices, and skinning is paid per vertex: M7-05n's Frog is 2,300 triangles on fewer vertices than the 1,200-triangle faceted one it replaced. A player body may match its KayKit counterpart (the Ranger's 8,900, RS-01b)
- No normal maps, no per-enemy Animator where a simple skinned or vertex-animated loop will do
- Environment: modular kit per biome, 6–10 pieces, all sharing one atlas
- **Enemy silhouettes must be distinguishable as pure black shapes at phone scale.** Confusable in silhouette means one gets redesigned.
- Lighting: fully baked + light probes. One directional light on mid/high, zero realtime shadows anywhere.
- Post: bloom (half-res, low) + vignette on mid/high; nothing on low. No motion blur, no DOF, no SSAO.

### 17.2 Audio

- **Combat music layers** with wave intensity: base → percussion → lead, cross-fading at wave boundaries.
- **Every telegraph has an audio cue** — but design so the game is fully playable **muted**, because most mobile play is silent. Audio reinforces; it never carries information alone.
- Boss music is unique per boss and drops out for a half-second at phase transitions.
- Veilrot ≥50 adds a dissonant drone that never leaves.
- Compressed formats, aggressive streaming — APK size matters for install conversion.

---

## 18. Accessibility and options

Ships in V1. Retrofitting is expensive.

- **Control mode**: Keeper / Precision / Drifter (§5.3)
- **Left-handed mirror** layout
- **Joystick size, opacity, and deadzone** sliders
- Screen shake: **0–100%**
- Haptics: on / off
- Damage numbers: on / off
- HUD opacity: 40–100%
- Colorblind palettes: protanopia, deuteranopia, tritanopia variants of §16.3
- Frame rate: 30 / 60 (battery saver)
- Full audio sliders, and a guarantee the game is playable muted
- **Difficulty modifiers**, separate from endless scaling:

| Modifier | Effect | Shard payout |
|---|---|---|
| Wanderer | Threat budget ×0.7, player HP ×1.3 | ×0.7 |
| Keeper (default) | Baseline | ×1.0 |
| Severed | Threat budget ×1.3, Veilrot gain ×1.5 | ×1.4 |

---

## 19. Scope

### V1 — the shippable core

- **Descent mode**, built on a mode abstraction that could carry others
- Touch controller: fixed stick, auto-fire, auto-target with tap-to-focus, all 3 control modes
- **3 classes — Oathbound, Gravecaller, Emberwright** — with class select, **27-node in-run trees each (81 total)**
- Levelling, level-up screen, View Tree, auto-cast, cooldowns, manual pinning
- Stages 1–20, 2 biomes (Ashen Reach, Drowned Choir), 8–12 arenas each
- 6 enemy archetypes (through Warden), Elites with affixes
- 2 bosses (Warden of Ash, Choirmother)
- Full Veilrot system including Pact nodes and the Claiming
- Sanctum shop with all 4 services
- Soul Shards → class unlocks and cosmetics only
- Health bar treatment per §16.2
- Full options/accessibility set
- **Run persistence across app kill**
- Device tiering with the device-independence rule
- Past stage 20, content recycles with Ordeals

### V2

- Remaining 2 biomes + Choir and Revenant
- A 4th class
- Archon of the Vail
- Additional modes (§4.5)
- Full Ordeal set

### Explicitly not doing

Multiplayer · procedural mesh/level generation · inventory or equipment screens · dialogue or cutscenes · crafting · open world · destructible environments · landscape mode · iOS (post-launch)

---

## 20. Milestones

Planning lives in [plan/ROADMAP.md](plan/ROADMAP.md).

---

## 21. Open questions

Ranked by how much downstream work they affect.

1. **Business model — premium, or free-to-play?** This document currently assumes **premium** (paid once, no ads, no IAP). F2P would change meta-progression pacing substantially: Shard costs in §14 are tuned for a player who owns the game, not one being nudged toward a purchase. It would also add systems (ad-revive, energy, battle pass) that touch the run loop directly. **Still undecided**; it blocks the store listing.
2. **Orientation** — **ruled portrait by the owner, 2026-09-29, and switched in UI-08a.** Portrait enables true one-handed play and is what Archero/Survivor.io use.
3. **Minimum device spec** — how old a phone do we support? This sets the low tier in §11.1 and therefore the floor for everything visual.
4. **Art sourcing** — asset store kits, AI-generated meshes (Unity's AI packages are already installed in this project), or hand-modelled? Dramatically affects the M4 timeline. **Ruled by the owner, 2026-09-25:** the KayKit packs already in the project, plus models made with Gemini and skinned onto KayKit's `Rig_Medium` (not Mixamo), with weapons as separate props. M7-00e specs it. Where the audio comes from is still open.
5. **Should the level-up offer guarantee variety?** Pure random produces dead offers, and a dead offer at level 12 costs a run. Probably soft weighting — never 3 nodes from one branch, always ≥1 Active if you own fewer than 2.
6. **Save + cloud** — local JSON is fine for V1, but on Android reinstalls and device changes are common. Decide before M5 whether meta-progression needs Google Play Games save sync. Character levels and trees make this materially more painful to lose than a Shard total.
7. **How many classes in V1?** This doc assumes **3** (Oathbound, Gravecaller, Emberwright), with the Emberwright as the designated cut if the schedule slips. Do not cut to one — a class-based game with one class is a different game.
8. **Is the no-permanent-power stance (§14.3) commercially survivable?** It's the right call for design purity and it's what keeps §12 tunable, but "nothing permanent to grind" is a real retention risk on mobile. Revisit with data, and if it must change, add classes and cosmetics — never power. Class-specific open questions are in [Characters.md §8](Characters.md).

---

## 22. Glossary

| Term | Meaning |
|---|---|
| **Vail** | The veil/vale between living and dead. The setting. |
| **Vailkeeper** | The player character. A warden of the boundary. |
| **Stage** | One sealed arena. Numbered from 1, endless. |
| **Depth** | Current stage number; the universal difficulty input. |
| **Biome / Layer** | A visual + mechanical theme spanning 10 stages. |
| **Threat Budget** | Points the spawn director spends on enemies per stage. |
| **Threat Cost** | What one enemy costs from the budget. |
| **Focus** | Fire-rate ramp for standing still. |
| **Sanctum** | Safe room between stages where upgrades are chosen. |
| **Pact node** | The corrupted version of a tree node — stronger, grants Veilrot. |
| **Pact** | A stronger upgrade that adds Veilrot. |
| **Veilrot** | 0–100 corruption meter. Signature system. |
| **The Claiming** | Veilrot 100 state: enormous power, terminal HP drain. |
| **Elite** | A buffed enemy with an affix. Priority target. |
| **Ordeal** | Global run modifier applied at deep biome loops. |
| **Essence** | In-run currency for the Sanctum shop. |
| **Soul Shard** | Permanent currency. Buys class unlocks and cosmetics — never power. |
| **Descent** | The V1 mode: endless ordered stages until you die. |
| **Device tier** | Low / Mid / High perf bracket driving concurrency caps. |
| **Oathbound** | Paladin class. Free starter. Resists Veilrot. |
| **Gravecaller** | Necromancer class. Raises Wights, thrives on Veilrot. |
| **Emberwright** | Wizard class. Slow AoE, spends Veilrot. |
| **Wight** | Autonomous minion raised by the Gravecaller. |
| **Aegis** | The Oathbound's regenerating shield. |
| **Auto-cast** | Default behaviour of every active skill — fires on cooldown when its trigger condition is met. |
| **Manual slot** | A button holding an active whose auto-cast is switched off. Max 4. |
| **Keystone** | Tier-8 build-defining tree node. One per branch, three per class. |
| **Overflow** | Post-full-tree levels: +2% damage and max HP each, uncapped. |

