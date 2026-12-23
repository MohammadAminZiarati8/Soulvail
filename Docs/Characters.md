# Soulvail — Characters and Skills

This reference separates the [Google Play roster](GameDesign.md#142-hero-unlocks) from prototype characters. See [Core Combat](CoreCombat.md) for shared control rules. Values below describe base stats before ranks and level growth.

---

## 1. Mode context

| Launch hero | Unlock | Specializations |
|---|---|---|
| [Ranger](#35-ranger-paths--levels-11-to-30) | New profile | Marksman, Skirmisher, Echo Archer |
| [Beastmaster](#37-beastmaster-paths--levels-11-to-30) | Defeat the Apex in Jungle | Packleader, Axe Master, Soul Bond |
| [Dervish](#38-dervish) (working name) | Defeat the Buried King in The Sunscar | [Bladedancer, Sandweaver, Windwalker](#39-dervish-paths--levels-11-to-30) |

The current Editor roster also includes Oathbound for melee testing. Beastmaster's 5,000-Shard shortcut still exists in the build. The launch design removes that shortcut and keeps previously earned unlocks.

At launch, any owned hero can enter [Arena](GameDesign.md#46-arena) once the player defeats the first Jungle boss in stage 5. Arena uses the same skill trees and specializations as Campaign, with faster levelling and a level 30 cap. Each hero has a separate local wave record.

---

## 2. Hero design

A hero sets the weapon behaviour, movement skill, signature mechanic and available paths. A path is a specialization within that hero. For example, Ranger can choose Skirmisher for moving fire, while Beastmaster can choose Soul Bond to ride Fenrir. A run uses one path. See [§5](#5-tree-structure) for point budgets.

---

## 3. The roster

Sections 3.1–3.3 document prototype characters used by the original Descent systems. Campaign hero details begin at §3.4. Keep prototype assets available for testing.

| | **Oathbound** | **Gravecaller** | **Emberwright** |
|---|---|---|---|
| Archetype | Paladin | Necromancer | Wizard |
| HP / Speed | 140 / **3.0** | 80 / **3.1** | 70 / **3.4** |
| Difficulty | Easy | Medium | Hard |
| Veilrot | **Resists** it | **Thrives** on it | **Spends** it |
| Fantasy | Walk into the swarm. Make it regret touching you. | You don't fight. The dead do. | Enormous, slow, unforgiving. |

### 3.1 Oathbound — *paladin*

| | |
|---|---|
| **Weapon** | **Censer** — 13 damage per hit, three sweeps per second, 3 m reach and a 120° arc. |
| **Movement** | **Charge** — 8 m in 0.5 s. Deals 20 damage and knocks targets back 4 m. See [Core Combat §5](CoreCombat.md#5-movement-skill). |
| **Signature** | **Aegis** regenerates a 30-point shield after 4 s without damage. |
| **Prototype tuning** | [Oathbound.asset](../Assets/_Project/Data/Characters/Oathbound.asset) |
| **Branches** | **Oath** (shield, endurance) · **Censure** (the cone) · **Judgment** (auras, holy actives) |

### 3.2 Gravecaller — *necromancer*

| | |
|---|---|
| **Weapon** | [Bone Bolt](../Assets/_Project/Data/Characters/Gravecaller.asset) — 9 damage at four shots per second. |
| **Movement** | **Shroudstep** moves 6 m and leaves a decoy for 3 s. |
| **Signature** | **Rise** — 25% of enemies killed rise as **Wights**: autonomous minions, 20s lifespan, base cap 3 |
| **Veilrot** | **Starts at 15.** Gains +50% faster. Gains **+1% damage per Veilrot point.** |
| **Branches** | **Legion** (minions) · **Grave-Work** (weapon, curses) · **Rot** (Veilrot synergy) |

**Watch item:** Wights must be unmistakable from enemies at phone scale. Cyan-tinted, per the colour language. If players can't tell their army from the swarm, the class fails.

### 3.3 Emberwright — *wizard*

| | |
|---|---|
| **Weapon** | [Cinder Orb](../Assets/_Project/Data/Characters/Emberwright.asset) — 17 damage at 1.5 shots per second. Projectile speed 25 m/s and radius 3 m. |
| **Movement** | **Blink** moves 10 m in 0.05 s, leaves a 3 s fire pool and has a 2 s cooldown. |
| **Signature** | **Kindling** — consecutive hits without taking damage stack +2% damage to +60%. Resets on any hit. |
| **Veilrot** | **Spends** it — any ability may be cast instantly off-cooldown for **5 Veilrot** |
| **Branches** | **Ember** (fire, weapon) · **Arcana** (actives, cooldowns) · **Ash** (zones, AoE) |

### 3.4 Ranger

| | |
|---|---|
| **Body** | Own model on `Rig_Medium`. 90 HP, no Aegis, 3.2 m/s |
| **Weapon** | [Longbow](../Assets/_Project/Data/Characters/Ranger.asset) — 13 damage, base rate 1.1/s, range 13 m, arrow speed 30 m/s. Stops to shoot unless Running Shot is active. |
| **Movement** | **Roll** on Space — 5 m in 0.3 s, 2.5 s cooldown, its own animation |
| **Active** | **Volley**, earned from the tree; the cell glows cyan when ready |
| **Tree** | 3 branches × 3 nodes, free-pick (§5.1). No Veilrot relationship yet |

### 3.5 Ranger paths — levels 11 to 30

Choose one of three paths at level 11. The choice is free and independent of base purchases. Skills open at levels 11, 14, 17 and 20. Each path holds 20 ranks alongside the nine base upgrades. [Path assets](../Assets/_Project/Data/Paths/) define the current unlock levels and rank counts.

**Marksman — stand still.** (Owner, 2026-10-31.)

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Steady Aim** | Passive | 4 | Each arrow loosed standing still adds a damage stack (max 5); moving or rolling clears them. Rank 2+: the first arrow after stopping crits ×2. Rank 4: −20% damage taken at 5 stacks. |
| 11 | **Rain of Arrows** | Active | 4 | Arrows fall on a 3 m circle for 2 s at the densest group. Ranks: damage, cooldown; rank 3: wider and slows. |
| 14 | **Binding Shot** | Active | 3 | Chains the target to an enemy, stone, tree or wall within 4 m behind it: both stunned 2–3 s. Nothing behind: 0.75 s. Bosses: half. |
| 14 | **Eagle Eye** | Passive | 3 | +1/2/3 m range; +10/20/30% damage to targets farther than 6 m. |
| 17 | **Hunter's Snare** | Active | 3 | A trap at your feet when an enemy closes in; the first to step on it is rooted and hurt. |
| 20 | **Killshot** | Active | 3 | Kneel and draw 0.7 s, then one arrow across the arena down the most crowded line, losing damage per enemy; non-bosses under 15/20/25% HP die outright. The line is 3 m wide and pierces frontal guards, not a boss's phase shield; the Ranger is immune while drawing. |

Every active auto-casts on its own trigger (densest group · nearest threat · an enemy closing in · the longest line), and no two auto-casts fire within 0.5 s of each other. Each skill has its own effect and animation; a chosen path changes the hero's look.

**Skirmisher — never stop.** (Owner, 2026-11-05: Caltrop Roll cut, Ricochet Shot in its place; Momentum folded into Hit and Run, Untouchable into Second Wind, Storm Run made the Lv-20 active. 2026-11-06: Running Shot out-fires standing at max rank; Whirlwind and Storm Run cast on one enemy.)

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Running Shot** | Passive | 4 | The Ranger fires while moving, at 50/75/100/125% of the standing rate: at rank 4 running out-fires standing. Standing still fires at the full rate. |
| 11 | **Ricochet Shot** | Active | 4 | One arrow that bounces to the nearest enemy it has not hit within 5 m: 3 hits, 1× weapon each. Ranks: 4 hits; +25% damage; 5 hits and cooldown 8 → 6 s. |
| 14 | **Hit and Run** | Passive | 3 | Every arrow that hits gives +15/20/25% move speed for 1.5 s (refreshes). Rank 2+: **Momentum** — +2/3% damage per metre moved in the last 2 s, counting up to 8 m. |
| 14 | **Second Wind** | Passive | 3 | Roll cooldown −0.5/−1.0 s. Rank 2+: the first hit within 1 s after a roll ends misses. Rank 3: two roll charges. |
| 17 | **Whirlwind** | Active | 3 | A spin on the run: a ring of 12 arrows outward, twice 0.3 s apart, 0.6× weapon each. Ranks: 16 arrows a ring; a third ring and cooldown 10 → 8 s. |
| 20 | **Storm Run** | Active | 3 | For 6 s every roll ends in a Volley (one arrow at each enemy in range) and the roll cooldown is halved. Ranks: 8 s; Volley arrows +30% damage. |

Triggers: Ricochet — at least 3 enemies in range · Whirlwind — at least 1 within 6 m · Storm Run — at least 1 in range, cooldown 30 s. The Skirmisher's tint is a pale silver-cyan, apart from the Marksman's trim and from every enemy's lime.

**Echo Archer — be in many places.** (Owner, 2026-11-06: the 8-skill draft reshaped to 20 ranks — Umbral Link, Shared Volley and Twin Shadow cut, Fading Burst a skill of its own; Shadow Swap cut for Crossfire, because a teleport on a phone loses the hero and an auto-cast must never move the player.)

A **shade** is a see-through copy of the Ranger in smoky deep cyan. It stands where it appears, nothing can hit or target it, and it fades after its seconds. Up to 8 stand at once; a ninth replaces the oldest, which leaves without bursting. A shade that shoots looses the Ranger's arrow at the nearest enemy in weapon range of where it stands, at the Ranger's standing rate, for its own share of weapon damage; its kills pay as the Ranger's.

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Echo Arrow** | Passive | 4 | Every 4th basic arrow is loosed again 0.15 s later at the same target, for 60% damage. Ranks: every 3rd; 80%; every 2nd. |
| 11 | **Mirror Image** | Active | 4 | A shade beside you for 6 s, shooting at 50% damage. Ranks: 2 shades; 8 s; 3 shades and cooldown 14 → 11 s. |
| 14 | **Decoy Roll** | Passive | 3 | A roll leaves a shade where it began, for 2 s, at most once every 8 s. It does not shoot; every enemy but a boss walks at it. Ranks: 3 s and every 6 s; every 5 s. |
| 14 | **Fading Burst** | Passive | 3 | A shade that fades bursts: every enemy within 3 m takes 1.5/2/2.5× weapon damage. Rank 3: the burst slows by 40% for 2 s. |
| 17 | **Crossfire** | Active | 3 | Two shades appear at your sides, and every standing shade looses one arrow at your target, 1.5× weapon each; its own two fade after 1 s. Ranks: 3 shades; 2× and cooldown 12 → 9 s. |
| 20 | **Hall of Mirrors** | Active | 3 | A ring of 4 shades 3 m around you for 5 s, each shooting at 70% damage. Ranks: 6 shades; 7 s and 100% damage. |

Triggers: Mirror Image and Crossfire — at least 1 enemy in range · Hall of Mirrors — at least 1 in range, cooldown 30 s. Crossfire's arrows are ordinary arrows: the first enemy in the way takes one, and nothing pierces. Shades, shade arrows and echo arrows are smoky deep cyan — the player's colour, darker than the Marksman's trim and the Skirmisher's silver-cyan; violet stays Veilrot's (GD §16.4).

**The tree screen** shows one icon per skill with rank pips (●●○), not a node per rank: Ranger row at the bottom, the chosen path's level rows above, locked rows marked with their level. Before level 11 the path area shows the cards (tap = greyed preview); after the choice the others disappear.

**The battle HUD** (owner, 2026-10-31; GD §5.2): the roll button sits in from the bottom-right corner; every owned active is a circle in an arc above and left of it — cooldown sweep, cyan ready glow, an "A" badge while auto-cast is on, a padlock and level while locked. Tap casts now; long-press toggles auto-cast. Passives are small untappable icons in the corner below and right of the roll. **Buffs and debuffs** — on the player beside the HP bar, with a timer or stack count; stun, root and slow also as an icon over an enemy's bar.

### 3.6 Beastmaster

**Campaign unlock (2026-12-19).** Defeating the Apex in Jungle stage 30 permanently unlocks Beastmaster and opens The Sunscar. See [Game Design §14.2](GameDesign.md#142-hero-unlocks).

| | |
|---|---|
| **Body** | KayKit **Barbarian** on `Rig_Medium`; the axes are separate props. 100 HP, no Aegis, 3.1 m/s |
| **Weapon** | **Returning axes** *(owner, 2026-11-08)*. He carries **two axes, never more**, and throws **both at once** at the nearest enemy within 8 m, fanned so each passes 0.25 m beside it (at most 8° either side), so both reach it *(BT-09a)*. Each flies out to the full 8 m whatever the target's distance, turns, and spins back to his hand, homing on wherever he is now. A rock stops the out pass: the axe turns where it hit; the way back passes cover. 6 dmg per pass; each pass hits an enemy once, and at most 3 enemies. **A throw every 1.2 s, and only with both axes in hand.** Attack speed shortens the interval and speeds the flight by the same factor, so the axes are always back in time. **He stands to throw**, as the Ranger does; axes in flight still come home while he runs |
| **Signature** | **Mark.** Every axe hit marks the enemy for 4 s (refreshed by each hit). Every animal goes for the enemy his last throw aimed at while it is marked, then the nearest marked, then the enemy nearest him, anywhere in the arena |
| **Pet** | **The Hound** (§3.6.2), a real animal with real stats. It can fall, and it can be rescued |
| **Movement** | **Wild Swap** on Space: he and the hound leap past each other and trade places (§3.6.3), 6 s cooldown, its own animation |
| **Active** | **Pounce**, earned from the tree; the hound's leap, cast from his arc like any active |
| **Tree** | Three branches of three nodes. Choose Packleader, Axe Master or Soul Bond at level 11. |

The [Beastmaster asset](../Assets/_Project/Data/Characters/Beastmaster.asset) sets base weapon and movement values. Two axes hitting on both passes deal 24 damage before bonuses. Cover, movement and the Hound affect the result in play.

#### 3.6.1 Pet survival — the problem, and the ruling

A pet that fights in melee next to a crowd, with no thumb of its own, dies fast. **The fix is not to make it unkillable. It is to make every death visible, slow, caused by something the player saw, and undoable.**

| Option | Verdict | Why |
|---|---|---|
| **Enemies prefer the player** | **Yes, the core rule** | An enemy hunts you. It turns on the hound only if the hound bit it in the last 2 s **and** the hound is nearer than you. **At most 2 enemies hunt the hound at once**; a third stays on you. **Bosses never turn on it**, and boss adds follow the rule. Only melee kinds turn on it (chasers and lungers: Frog, Rootling, Bullfrog, the panthers); ranged and bursting enemies never do |
| **What can hurt it** | **Only what turned on it** | An attack aimed at the hound can hit only the hound, and one aimed at you only you. Projectiles, hazard zones and red-orange telegraphs aimed at you pass the hound by. A death always has a culprit standing next to the body |
| **HP scales with level** | **Yes** | The player's own curve: +3% HP and +2% damage a level, healed like the player's. **Thick Hide** counts for both |
| **Retreat to heel** | **Yes** | Below 35% HP it breaks off and runs to your side. It is faster than anything in the Jungle (4.0 m/s against the panther's 2.4), and enemies hunting it lose it once it stops biting. At heel it regenerates 6% max HP a second and goes back in at 80%. Between waves it is always at heel |
| **Downed → revive timer** | **No** (kept as the tuning lever) | A clock that brings it back alone hides the cost, and the owner's ruling is that pets can die |
| **Falls, waits for a rescue** | **Yes** | At 0 HP it falls where it stood, and the body stays with a cyan ring. Stand within 2.5 m for 2 s (progress is kept if you step away) and it gets up at 50%. Enemies ignore the body. **Unrescued, it stays down for the rest of the stage**; every stage starts with it at full HP |
| **Rescue through the swap** | **Yes** | Swapping with a hunted hound pulls it out of the fight and drops every enemy's hold on it. Swapping to a fallen hound leaps you onto the body with the rescue half done |
| **A heal / mend active** | **Not in the base kit** | Another button for a job heel already does. Two paths carry a heal (Howl, Shared Blood) |
| **Tree nodes toughen it** | **Yes** | Thick Hide (base tree), Thick Pelts (Packleader), Shared Blood and Last Stand (Soul Bond) |
| **It blocks enemies** | **No** | Enemies walk through it. It cannot be used as a wall, and it never gets pinned |

**Why this is fair.** The hound gives three warnings before it is lost: its cyan bar, the run to heel, and a fall that can be undone. Only what it was fighting can kill it, never more than two at once, never a boss. And the only way to lose it for the stage is to leave the body. With a Frog's 8 dmg it takes about six bites to send it to heel, and with a Panther's 14 about four lunges. **Tuning lever** if the fall plays too harsh: an unrescued hound gets up on its own after 20 s at 25%.

#### 3.6.2 The animals

**The Hound** is the base pet. It is a big jungle hound, chosen against the Jungle's panthers on every axis GD §16.4 and P1 care about:

| | Enemy panther | The Hound |
|---|---|---|
| Silhouette | Long and low, head down, an arrow along its dash | **Upright and tall-legged**: head up, pricked ears, a raised curled tail |
| Coat | Charcoal | **Sandy bone with darker brindle** (desaturated, off the green floor) |
| Accents | Lime | **Cyan** `#22D3EE` leather collar with a lit tag, and cyan-lacquered bone plates on shoulders and back |
| Moves | Prowl, crouch, lunge | Trot, snap-and-spring-back, pounce, heel, fall |

| Stat | Value |
|---|---|
| HP | 70 (+3%/level) |
| Speed | 4.0 m/s |
| Bite | 7 dmg every 1.0 s, 1.4 m reach (+2%/level) |
| Reach | Any enemy in the arena *(owner, 2026-11-08; the 8 m leash is gone)* |
| Target order | Your last throw's target while marked → the nearest marked enemy → the enemy nearest you; rechosen every 0.5 s, and at once when your throw target changes |
| Following | Out of a fight each animal holds a slot: the Hound at your right, pack hounds at your left and behind, the boar behind-left. Animals keep 1.1 m apart; they ease into the slot, ignore a nudge under 0.5 m, and turn at a capped rate, so they never read as steered by the stick |

There is no red-orange, violet, gold or lime anywhere on it. Its bar is a small cyan one over its body, always shown: its health is the player's to manage (GD §16.2). The Barbarian's own atlas gets the same check: any cell reading gold or red-orange is repainted bone or cyan. **What each path adds:** Packleader brings pack hounds (smaller copies of the same body), a **hawk** and a spitting **boar**: two new animals. Axe Master adds no animal. Apex Bond grows the one hound: armour and size, on the same body. The art cost is one hound and, later, a hawk and a boar.

#### 3.6.3 Wild Swap

Space: he and the hound **leap past each other** in 0.25 s and land in each other's places. Both stay visible, and a cyan streak joins the two points for 0.3 s. It is a leap, not a cut, because the Echo Archer ruled that a teleport on a phone loses the hero. Both are immune during the leap and for 0.2 s after. The leap arcs, so nothing stops it — no cover, no enemy, no animal — and each lands exactly on the other's spot. Every enemy hunting the hound loses it. It hurts and shoves no one it passes *(BT-09a)*. Cooldown **6 s**. With the hound fallen, he leaps onto the body and the rescue starts half done. Clips: `Jump_Full_Short` for him, a lunge for the hound.

**Bond Barrier** *(BT-08)*: every swap shields him for **15% max HP**, standing until 3 s after landing — a pale bubble on his body and a granted-shield segment on the HP bar. A new swap replaces what is left rather than stacking. It absorbs like any granted shield, bosses included; a hit spent past it lands the difference. A hit that empties it pops the bubble; running out of time does not.

#### 3.6.4 Tree — levels 2 to 10

Free-pick, tier *N* needs *N−1* in its branch (§5). The Lv-10 tree costs 9 points, exactly as the Ranger's does.

| Tier | **Axe** | **Beast** | **Wild** |
|---|---|---|---|
| 1 | **Heavy Edge** — +12% axe damage | **Sharp Claws** — +15% hound damage | **Thick Hide** — +10% max HP, for you and the hound |
| 2 | **Swift Hands** — +20% attack speed: a throw every 1.0 s, axes 20% faster *(replaced Third Axe, owner 2026-11-08)* | **Feral Bite** — every 3rd bite stuns a light enemy 0.5 s | **Lick Wounds** — the hound heals twice as fast at heel (12%/s) and goes back in at 60% instead of 80% |
| 3 | **Cleaving Return** — the return pass deals +50% and slows 25% for 1.5 s | **Pounce** — *active.* The hound leaps up to 6 m at a marked enemy: 2× bite, and knocks a light enemy down 0.8 s. Cooldown 8 s | **Quick Swap** — swap cooldown −1 s; the hound lands with a roar that slows enemies within 3 m by 30% for 2 s; the Bond Barrier rises to 25%, and when a hit breaks it every non-boss within 3 m is shoved 2 m away |

**Light** is a flag each enemy's content carries: Frog, Rootling, Puffball, Spitter, Panther and their kind. It excludes Bullfrog, Mossguard, Shaman, every elite and every boss. Pounce's trigger is a marked enemy 3–6 m from the hound.

### 3.7 Beastmaster paths — levels 11 to 30

Beastmaster uses the same level gates as Ranger. Each path has six skills and 20 ranks. The Hound shares the auto-cast timing rules. Weapon damage below means one axe pass, before bonuses.

**Packleader — run with the pack.** More animals.

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Pack Hounds** | Passive | 4 | A pack hound runs with you, at 50% of the Hound's HP and damage. Ranks: 65%; a second pack hound; 80%. Swap trades with the Hound alone |
| 11 | **Howl** | Active | 4 | Every animal heals 20% max HP. A heal, not a buff: the attack-speed part moved to Frenzy. Ranks: 30%; 40%; cooldown 14 → 11 s |
| 14 | **Boar** | Passive | 3 | *(Owner, 2026-11-08; replaced Pack Tactics.)* A jungle boar joins the pack, a **ranged** animal: 60 HP (+3%/level), 3.6 m/s, holds 5 m from its target and spits a toxic-green glob (`#16A34A`, never the enemies' lime, with a thin cyan trail) every 1.5 s at 12 m/s, 7 m range, 6 dmg (+2%/level). Cover stops a glob, so it spits only with a clear line. A melee enemy its glob hits may turn on it by the hunt rule. Ranks: +30% spit damage; the glob slows 25% for 1.5 s |
| 14 | **Thick Pelts** | Passive | 3 | Animals take −10/−20/−30% damage. Rank 3: a rescue takes 1 s |
| 17 | **Hawk** | Active | 3 | A jungle hawk circles above you for 8 s and dives at marked enemies every 1.5 s: 2× weapon, and a 0.4 s stun on light ones. It flies, so nothing hits it. After each strike it climbs back to its circle over 0.4 s. Ranks: 10 s; a dive every 1.0 s and cooldown 16 → 12 s |
| 20 | **Frenzy** | Active | 3 | *(Owner, 2026-11-08; replaced Stampede.)* Every animal gets +30% attack speed, +30% move speed and +30% damage for 8 s, the buff icon over its bar (GD §16.5). Ranks: 10 s; +40% and cooldown 30 → 24 s |

Triggers: Howl — an animal under 50% HP · Hawk — at least 1 marked enemy · Frenzy — at least 1 in range, cooldown 30 s. Bites stay single-target, so even three hounds add nothing to a crowd that one hound would not: the pack grows the hound's share, not the area. Look: cyan war-paint stripes on him and on every hound.

**Axe Master** strengthens returning axes and keeps the original Hound. See the [Editor review](plan/AxeMasterReview.md) for test evidence on the original release of the path.

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Long Arc** | Passive | 4 | +1 m axe range. Rank 2: the axe hovers 0.3 s at its turn, spinning, and hits everything within 1.5 m once more. Rank 3: +2 m. Rank 4: a 0.5 s hover that hits twice |
| 11 | **Hurl** | Active | 4 | A great axe at the densest group: it flies 10 m, spins 1.5 s on a 2 m circle hitting 4 times for 1× weapon, then returns, hitting on the way. Ranks: +25% damage; 2.5 m circle; cooldown 10 → 8 s |
| 14 | **Splitter** | Passive | 3 | Every 5th throw is a heavy axe: 2× damage, and it knocks light enemies back 1 m. Ranks: every 4th; 2.5×, every 3rd |
| 14 | **Battle Rhythm** | Passive | 3 | Each axe kill gives +5% throw rate for 3 s (refreshes), stacking to 3/4/5 |
| 17 | **Whirling Axes** | Active | 3 | He spins for 1.5 s at full speed, axes in both hands: 3 hits of 0.8× weapon on every enemy within 2 m, and light ones are pushed out to 2.5 m. Throws pause while he spins. Ranks: 4 hits; cooldown 12 → 9 s |
| 20 | **Axe Storm** | Active | 3 | For 6 s, +100% attack speed: throws twice as often and the axes fly twice as fast (still two axes, §3.6). Ranks: 8 s; axes +30% damage |

Triggers: Hurl — at least 3 enemies in range · Whirling Axes — at least 2 within 2.5 m · Axe Storm — at least 1 in range, cooldown 30 s. Look: bright cyan axe edges and a cyan spin trail.

**Soul Bond** focuses on the lead Hound. [SoulBond.asset](../Assets/_Project/Data/Paths/SoulBond.asset) defines its six skills. The Hound can become a Dire Wolf through Deep Bond and temporarily transform into Fenrir with Apex Form.

| Lv | Skill | Kind | Ranks | Effect |
|---|---|---|---|---|
| 11 | **Deep Bond** | Passive | 4 | Each rank adds 15% Hound max HP and 10% damage. At rank 4 the Dire Wolf has 1.8 m bite reach for the rest of the run. |
| 11 | **Maul** | Active | 4 | Three bites over 0.6 s at 1.5× damage each. Later ranks add a fourth bite, a 1 s stun on the last hit against non-bosses, then reduce cooldown from 10 to 8 s. |
| 14 | **Shared Blood** | Passive | 3 | Bites, Maul and Pounce heal the Hound for 10/15/20% of damage dealt. At rank 3 the hero heals for a quarter of that amount. |
| 14 | **Challenge** | Active | 3 | The Hound roars: every non-boss enemy within 4 m of it turns on it for 3 s, past the two-hunter cap, and it takes −40% damage for those 3 s. Ranks: 5 m; 4 s and cooldown 14 → 11 s |
| 17 | **Last Stand** | Passive | 3 | Once a stage, a blow that would fell the Hound leaves it at 1 HP, immune for 1.5 s, and it runs to heel. Ranks: 2.5 s; twice a stage |
| 20 | **Apex Form** | Active | 3 | Fenrir gains 50% max HP and heals the increase, bites in a 2 m cone and resists stun and knockdown. Duration increases from 8 to 10 s at rank 2. Rank 3 adds 30% damage and an entry leap that stuns light enemies within 3 m for 0.8 s. Cooldown 30 s. |

**Auto triggers.** Maul requires a ready bite against a marked target. Challenge needs at least two enemies within 3 m of the hero. Apex Form requires three enemies or a boss within 8 m of the Hound.

#### 3.7.1 Riding Fenrir

During Apex Form, **Ride** calls Fenrir. **Cancel** stops the call and **Exit** dismounts. While mounted, steer with the stick. Fenrir takes incoming damage, Rampage adds 50% bite damage, throws stop and a 3 m dash replaces Wild Swap. When recovery is required, the control shows **Wait**. See [Soul Bond campaign tests](../Assets/_Project/Tests/PlayMode/SoulBondCampaignTests.cs) for the controls and checkpoint cases.

---

### 3.8 Dervish

**Launch design · working name.** The third hero is an agile female warrior from The Sunscar. She uses magic to extend the reach of her martial techniques. Her footwork and the rhythm of her attacks should evoke a desert dance.

Defeating the Buried King in stage 30 unlocks her permanently.

**Current status · 2026-12-23.** The owner accepted [D13 gameplay](plan/Dervish-Implementation.md#d13) and approved B01. [Dervish Art Style Alignment](plan/Dervish-Implementation.md#dervish-art-style-alignment) precedes B02. DA01 records the [shared character guide](Character-Art-Guide.md). The owner authorized [DA02](plan/Dervish-Implementation.md#da02) and accepted the [lineup direction](../art/Dervish/Concept/DA02-Dervish-Lineup.png). The owner gave final approval to the [base concept package](../art/Dervish/Concept/Reference.md#da02-base-review) and the [Bladedancer translation](../art/Dervish/Concept/Reference.md#da02-bladedancer-review). DA02 is complete. The owner approved the [coloured unrigged model](../art/Dervish/Review/DA03-Comparison.png), completing [DA03](plan/Dervish-Implementation.md#da03). The owner approved the rigged base, skin, both fan grips and apparent size at Run 0.87 and Heroes 0.66, completing [DA04](plan/Dervish-Implementation.md#da04). The owner approved [DA05](plan/Dervish-Implementation.md#da05) with 16 movement directions and 17 staged loops. After a personal Unity playtest, the owner accepted the [integrated DA10 base](plan/Dervish-Implementation.md#da10) at `d58be80a`. Use the [approved visual reference](../art/Dervish/Concept/Reference.md#da10-owner-acceptance) for the current model, motion, effects and Heroes framing. The owner separately authorized and approved the [B02 Bladedancer appearance](../art/Dervish/Concept/Reference.md#b02-owner-acceptance).

**Approved DA02 base concept.** Preserve her adult expression, deep warm brown skin, broad rounded head, vertical dark brown eyes, angled brows, compact limbs and substantial hands and boots. The ivory diagonal runs from her left shoulder to her right waist. The silver hip dial and divided sash stay on her left. Follow the [armed study](../art/Dervish/Concept/DA02-Dervish-Armed.png) for the owner's grip correction. Centre each pivot in its closed palm with the cap visible over the middle fingers. Keep both seven-blade fans fully open and the two hand sockets unchanged. The [unbound grip studies](../art/Dervish/Review/DA03-Hands.png) show the cap over the middle fingers. Repeat the contact and clearance checks after binding.

**Original base appearance · approved 2026-12-20.** Use the [front, side and back views](../art/Dervish/Concept/Dervish-Turnaround.png) for the high black ponytail with burgundy ribbons, ivory headband, burgundy face veil, diagonal ivory sash, charcoal trousers and wrapped waist. Silver sundial discs on the forehead and belt echo The Sunscar. Keep cyan off the base outfit and physical fans.

Keep the accepted 0.87 visual root for the body, clothing and both socket props in Run and 0.66 on the Heroes pedestal clone with Dervish framing B. Keep the capsule, wave geometry and camera unchanged. Compare at the unchanged 57° camera and seek visual approval before finalizing significant size changes or different scales, gait dimensions, fan dimensions or framing.

The [combat views](../art/Dervish/Concept/Dervish-Gameplay-Views.png) show the silhouette with both fans open from above. Each [base War Fan](../art/Dervish/Concept/Reference.md) has seven silver blades arranged symmetrically around a burgundy centre with an ivory sundial arc. One blade sits in the middle with three on each side. The blade count is purely visual and has no effect on attacks. See [Game Design §16.4](GameDesign.md#164-color-language-p1) for combat colours.

**Weapon — War Fans.** She wields a pair of bladed metal fans, one in each hand. Both fans stay fully open at all times. They remain in her hands as she sends [silver-white crescent waves](#383-combat-effects) toward the automatically selected target.

**Basic attack — Crescent Dance.** The [D13 baseline](plan/Dervish-Implementation.md#d13) is 10 damage at 1.4 attacks per second, moving or stationary. Each 714.29 ms stroke releases at 25% (178.57 ms before frame rounding). Crosswind suspends the pending stroke for 375 ms. The attack repeats automatically in three beats.

1. **Right Slash.** The right fan releases a crescent wave.
2. **Left Slash.** The left fan mirrors the first stroke with the same damage and wave speed.
3. **Twin Slash.** She spreads both arms and sweeps the fans forward together, releasing one wider, stronger wave that can hit more enemies. The normal combo then returns to Right Slash.

All basic waves, including Twin and Trance, travel at 12 m/s for up to 12 m (1 s). Aim leads the target at release. Changing targets leaves earlier waves on their original course. A wave is wider than an arrow or axe, passes through several enemies and dissipates on contact with solid cover. Waves never return. The attack uses no ammunition. Tune damage, timing, range, width and hit limits in playtests.

**Movement.** From level 1, Dervish attacks automatically while moving or standing still. Starting, stopping or turning preserves the combo and its timing. Each strike has the same damage, width, range, wave speed and hit limit in either state. Only an explicit skill can add a movement-based modifier.

**Signature — Flow.** Dervish has Flow from level 1. Each basic attack that hits at least one enemy builds Flow once, regardless of how many enemies the wave hits. Misses grant nothing. Movement, elapsed time and taking damage never reduce Flow. Skills grant Flow only when an upgrade explicitly allows it. Flow requires no button or skill point. Its passive upgrades are part of the base tree.

**Trance.** Full Flow automatically triggers Trance. For a set number of basic attacks, every strike becomes Twin Slash at the usual attack cadence. Each wave fired consumes one charge, even if it misses. Time spent without firing consumes no charges. Dervish cannot build Flow during Trance. Firing the last Twin Slash ends Trance and lets her build Flow again. The next basic attack always starts a fresh combo with Right Slash, regardless of the previous combo step or whether Grand Finale triggered. Five successful basics grant three Trance attacks before upgrades.

**Movement skill — Wind Glide.** Tap the movement button or press Space. Dervish spreads both fans and glides just above the ground at high speed. Steer freely throughout the glide. She can pass through enemies, while walls and cover stay solid. Only the opening of the glide grants invulnerability. Crescent Dance continues throughout, with the usual combo, Flow and Trance rules. See [Core Combat §5](CoreCombat.md#5-movement-skill).

#### 3.8.1 Base skills — levels 2 to 10

Dervish has three base skills with three cumulative ranks each. Crosswind is active from its first purchased rank. Flow and Wind remain passive at every rank. Their upgrades build on the level 1 signature and movement skill.

| Skill | Rank 1 | Rank 2 | Rank 3 |
|---|---|---|---|
| **Crosswind** · Active | Fire two diagonal waves at the inherited 12 m/s with 14 m reach. They cross at the target's release-time position. Both can hit the same enemy. | Increase wave damage and width. | Shorten the cooldown and add a third wave straight down the centre. |
| **Flow** · Passive | **Inner Rhythm** reduces the number of successful basic attacks needed to enter Trance. | **Deep Trance** grants more attacks per Trance. | **Grand Finale** adds a circular wave around Dervish to the last Twin Slash of each Trance. It damages nearby enemies and pushes back light ones. |
| **Wind** · Passive | **Featherstep** increases ordinary movement speed while preserving Wind Glide speed. | **Second Breath** shortens Wind Glide's cooldown. | **Wind Barrier** grants a temporary, non-stacking shield at the end of Wind Glide. It expires after absorbing a limited amount of damage or when its timer runs out. |

**Crosswind** has its own cooldown and supports Auto and Manual casting. Auto targets an enemy group or a targetable boss in range. Each wave can hit multiple enemies and stops at solid cover. The [brief casting window](CoreCombat.md#6-skill-casting--auto-cast-per-skill) pauses basic attacks while preserving the combo, Flow and Trance charges. Grand Finale triggers automatically without spending an extra charge or generating Flow. Tune values and the group threshold in playtests.

#### 3.8.2 Animation plan

**Motion direction · approved 2026-12-20.** Use the [KayKit Generic Rig_Medium](../Assets/ThirdParty/KayKit/VERSIONS.md) skeleton. Preserve its bone paths and attach the fans to `handslot.l` and `handslot.r`. Use a few auxiliary bones for the ponytail and sash tails. Follow [Ranger's animation layering](CoreCombat.md#24-acceleration-and-facing) so attacks and hit reactions can play while the legs follow movement.

| Action | Direction |
|---|---|
| Peaceful Idle | When stationary with no enemy in range, hold the open fans low at the sides. Breathe slowly and shift weight gently. |
| Combat Idle | When stationary with an enemy in range, soften the knees and raise one fan near the face. Keep the other at the side. Use this stance between attacks without delaying a strike. |
| Running outside combat | The D13 clips retain the D12 gait. Use a soft knee, small hip lift and counter-rotating shoulders. Keep forward ankle tracks about 16.6 cm apart, with 85.5 cm steps at 3.1 m/s. Carry the open fans low on either side, angled back. Let the ponytail and sash tails follow changes in speed and direction. |
| Moving in combat | Keep the lateral shuffle, diagonals and reversed retreat in phase. Raise the fans as Dervish acquires a target. Turn her upper body smoothly toward the target while her feet follow the stick, including lateral steps and retreats. Changing direction preserves the attack rhythm. |
| Right Slash | Draw the right fan back with a slight turn of the shoulders. Sweep horizontally from right to left, releasing the wave at mid-stroke as the left hand prepares. |
| Left Slash | Mirror the first stroke from left to right. Release at mid-stroke and carry both arms into the opening of Twin Slash. |
| Twin Slash A | Spread both arms and sweep both fans forward from outside to inside. Use this stroke for the third beat of the normal combo and the first attack of Trance. |
| Twin Slash B | Sweep both fans from inside to outside. Alternate B with A during Trance. Both strokes release the same forward wave with identical damage, width, speed and timing. |
| Grand Finale (Flow rank 3) | Reserve the full 360° turn for the last Twin Slash of Trance when Grand Finale is learned. Keep the forward wave aimed at the target and add the circular wave. The visual spin preserves steering and attack timing. |
| Wind Glide | Blend takeoff, glide and landing into continuous movement. Attacks take priority over the arm poses in all three phases. |
| Crosswind | Lean back slightly and cross the forearms in an X at chest height. Sweep the open fans apart sharply on opposing diagonals as the waves launch. Blend back into the next attack or combat stance without a full turn. |
| Hit reaction | Retarget the D08d additive reaction derived from `Hit_B`. Briefly recoil through the shoulders and head, let the ponytail and sash follow, then blend back into the current action. |
| Death | Rebuild the D08d keyed side fall and fan contacts for the larger head and shorter legs. Keep the final pose held. |

**Combo timing.** Chain the three strokes without a forced idle pose between them. Match playback to attack speed and align each fan sweep with the wave release determined by Core. Keep footwork independent so the player can change direction mid-combo.

**Hit reaction.** Flinch when a direct hit costs health. Skip the flinch for hits prevented by invulnerability, hits fully absorbed by Wind Barrier and periodic damage such as poison or tornado pulses. A nonlethal reaction preserves movement, attack timing, the combo step, Flow and Trance charges. A hit during the vulnerable part of Wind Glide leaves steering and the glide intact. Use the shared [damage feedback](GameDesign.md#163-game-feel-checklist) with optional haptics.

**Death animation.** On a lethal hit, stop attacking and clear active Trance and skill effects. If Wind Glide is active, bring the body back to ground level first. Dervish lowers her arms, drops to her knees and bows her head. Both open fans touch the ground at her sides and stay in her hands as she falls to one side. Let the ponytail and sash settle. D13 holds the final pose under the results panel. Preserve this hold for the planned [Campaign revive](GameDesign.md#launch-monetization). Death ends an [Arena run](GameDesign.md#46-arena) without a revive.

**Trance animation.** As the first Twin Slash A begins, spread both fans quickly and lift the torso slightly. Let the ponytail and sash tails rise briefly. Blend this gesture into the attack without delaying release. Alternate A and B on successive Trance shots. With Grand Finale learned, incorporate the full turn into the last shot while preserving its forward wave. The turn consumes no additional charge. Transition to Right Slash on the next basic attack at the usual cadence.

**Wind Glide animation.** Keep the shadow on the ground at the player's actual position. Start with a visual lift of 20–30 cm and tune it from the gameplay camera. The lift never changes collisions, ground hazard checks or the [invulnerability window](CoreCombat.md#5-movement-skill).

1. **Takeoff.** Movement starts on input. Dip the knees briefly and sweep both fans down as the body lifts. The ponytail and sash tails rise and trail behind.
2. **Glide.** Lean slightly into travel with both legs trailing and one knee more bent than the other. Between strikes, extend the arms like wings. Let the ponytail and sash follow direction changes while the upper body can still aim and attack.
3. **Landing.** Touch down with a soft knee bend. Blend straight into running if moving or the appropriate idle if stationary. Preserve steering and attack cadence throughout.

**Production and translation.** D13 has 22 takes, including seven directional runs with reversed forward for retreat, four Glide directions, the Trance opening and keyed secondary motion. D04 lengthens the legs in the prefab and position channels. [The redesign](plan/Dervish-Implementation.md#animation-disposition) retains the 23 stock rest transforms and named extensions, returns to stock leg lengths and rebakes the takes around the new silhouette. Preserve timing, narrow footwork and controlled follow-through. Validate at gameplay size before replacing the current set.

#### 3.8.3 Combat effects

**Approved palette.** Dervish's magic uses silver-white with a thin cyan edge. The crescent waves should look like cuts of compressed wind. Keep the bright silver cutting edge distinct and limit [friendly cyan](GameDesign.md#164-color-language-p1) to a narrow rim. The outfit and physical War Fans stay free of cyan. Check the rim against pale Sunscar sand and Jungle foliage at phone scale.

**Crescent Dance · approved wave design.** Use the [three-panel reference](../art/Dervish/Concept/Crescent-Dance.png) for the shapes of the waves in flight.

- **Right Slash and Left Slash** each launch a slim, translucent crescent with tapered tips. Mirror the curve and the short trailing wisps between strikes. Keep the same width and use only a few silver flecks.
- **Twin Slash** launches one broader, brighter, symmetrical crescent with two fine inner streaks and a slightly longer trail. Both Twin Slash animations use this same wave, including during Trance.

Check that the visible cutting edge matches the damage area and that overlapping waves leave enemy warnings legible at phone scale.

**Crescent Dance impacts.** Keep these effects brief and sparse so repeated hits during Trance and dense Arena waves leave enemy warnings visible.

| Event | Visual feedback |
|---|---|
| Enemy hit | Draw a short silver slash across the enemy with a few white and cyan sparks. Twin Slash adds slightly more sparks. The wave continues if it can still pierce another enemy. |
| Wall or rock | Break the wave into small energy fragments at the contact point. Scatter them locally and fade them quickly. |
| Maximum range | Fade the wave smoothly over the end of its path. No burst or impact sparks. |

**Wind Glide · approved effects.** Use the [three-phase reference](../art/Dervish/Concept/Wind-Glide.png) for the wind and protection cues. Keep the body closer to the ground than the centre panel shows. Start with the 20–30 cm visual lift in the [animation plan](#382-animation-plan) and keep the shadow at the player's ground position.

- **Takeoff.** A small silver-white wind ring, a light puff of dust and a few rising wisps accompany the push off. A thin pearl-white outline with a cyan edge traces the body only while [Wind Glide grants invulnerability](CoreCombat.md#5-movement-skill). Remove the outline as soon as protection ends, even if the player is still gliding.
- **Glide.** Two fine silver-white trails with narrow cyan edges stream from the fan tips and follow the player's turns. Add faint wind near the feet and a few flecks drifting back. Fade the trails quickly so the path looks harmless and enemy warnings stay clear.
- **Landing.** Let the trails fade as a faint ripple and a few dust particles disperse at the feet. Show Wind Barrier on landing only if Wind rank 3 is unlocked. The reference shows the base glide without that shield.

**Flow and Trance · approved effects.** Use the [three-panel reference](../art/Dervish/Concept/Flow-Trance.png) for the fan glint, wrist effects and Grand Finale ring. Show the Flow bar beneath the cyan health bar. During Trance, show the number of basic attacks remaining on the HUD. Update the count on release, even when the wave misses.

- **Building Flow.** Briefly glint along the fan edges each time a hit grants Flow. Make each pulse a little brighter as the bar fills.
- **Entering Trance.** Release a small silver-white pulse as the fan edges light up. Let fine strands of energy curl around both hands. The ponytail and sash tails lift briefly with the pulse.
- **During Trance.** Keep a steady silver glow on the fan edges. Add short trails to hand movements and a few motes around the wrists. Brighten Twin Slash while preserving its shape and width. Keep these cues close to the hands and fans so the longer trails of Wind Glide, the body outline for invulnerability and the Wind Barrier shield remain distinct.
- **Last Twin Slash.** Without Grand Finale, fade the hand and fan effects quickly. With Flow rank 3, the [360° turn](#382-animation-plan) releases a large expanding ring of silver wind cuts alongside the forward Twin Slash. Break the ring into small fading particles at the edge of its range.

**Crosswind · approved effects.** Use the [three-panel reference](../art/Dervish/Concept/Crosswind.png) for the crossed forearms, the brief X at the target and the third wave at rank 3.

- **Preparation.** As Dervish crosses her forearms at chest height, briefly light the edges of both open fans. Add a small glint where they meet.
- **Release.** As the fans sweep apart, launch two diagonal silver-white cuts with a thin cyan rim. Give them longer, sharper tips than Crescent Dance and a fine trailing streak each.
- **Crossing.** Where the waves cross at the target, accent the X with a small flash and a few silver flecks. Let both waves continue along their paths unless blocked by solid cover. Keep the flash local so it never suggests a separate area hit.
- **Upgrades.** At rank 2, broaden both cuts to match their increased width. At rank 3, keep the wider X and send a third distinct wave straight through its centre.

**Wind Barrier · approved effects.** At Wind rank 3, two streams of wind spiral up from Dervish's feet as she lands from Wind Glide. They form a transparent sphere around her. Use the [three-panel reference](../art/Dervish/Concept/Wind-Barrier.png) for the active shield, a hit it absorbs and the moment it breaks.

- **Active.** Keep the surface almost invisible. Let a few fine silver-white strands with thin cyan edges drift slowly around the sphere. Leave clear space between the shield and the body so it reads separately from the invulnerability outline. Keep the face, clothing and both fans visible.
- **Hit.** Briefly brighten the point of contact and send a small ripple across the surface. Keep the sphere intact while it has capacity left. A fully absorbed hit causes no flinch.
- **Break.** When damage exhausts the shield, break the strands apart into small silver particles that quickly disperse.
- **Expiry.** When the timer runs out, gently fade the strands without a burst.

**Death · approved effects.** Clear active magic on the lethal hit. As Dervish lowers her arms in the [death animation](#382-animation-plan), let a few fine silver-white wisps drift off the fan edges and fade gently in the air. Raise a small puff of dust where she falls to the ground. Keep her body and both open fans visible in the final pose before the results panel and during any future Campaign revive offer.

**Shared effects.** Use the same visual feedback as the other heroes for hit reactions, level-ups and Campaign revives.

---

### 3.9 Dervish paths — levels 11 to 30

**Planned.** The current base has three empty slots and gate 0. Only Bladedancer is specified for publication after alignment. At level 11 the player will choose a path for free. Each developed path adds six skills with twenty ranks in total and gives Dervish a distinct appearance. Crescent Dance, Flow, Wind Glide and all three base skills remain available. Skills open at levels 11, 14, 17 and 20.

| Path | Combat identity | What the player does |
|---|---|---|
| **Bladedancer** | War Fan mastery | Line up enemies for faster combos, additional energy blades and finishing strikes. |
| **Sandweaver** | Desert magic and crowd control | Gather enemies and control space with whirlwinds and sustained areas of spirit sand. |
| **Windwalker** | Evasion and attacks during Wind Glide | Steer through gaps, leave damaging trails and use movement to build Flow or counterattack. |

Sandweaver's magic belongs to the hero and works in every place. Sunscar weather remains cosmetic.

#### 3.9.1 Bladedancer

**B01 costume approved · 2026-12-21, `07be643a`.** The [right-hand design](../art/Dervish/Concept/Bladedancer-Three-Quarter.png) keeps Dervish's veil, high ponytail, ivory sash and light footwork. A swept silver diadem and hair cuff, single left shoulder guard and paired chevron bracers frame the moving arms. Both [War Fans](../art/Dervish/Concept/Bladedancer-War-Fan.png) start from D13 dimensions and retain seven tips. One silver centre blade sits between three mirrored pairs of graphite blades with silver edges. See the [approved visual brief](../art/Dervish/Concept/Reference.md#bladedancer). Physical blade count stays independent of skill ranks and summoned blades.

**DA02 Bladedancer · final owner approval 2026-12-21.** The [specialization study](../art/Dervish/Concept/Reference.md#da02-bladedancer-review) keeps the approved DA02 face, veil, hair, ribbons and compact body. Pair the short silver temple vanes and hair cuff with a low left guard, bare right shoulder and burgundy arm band. The left diamond dial anchors the split sash above tapered trousers, silver V cuffs and flat boots. The [armed study](../art/Dervish/Concept/DA02-Bladedancer-Armed.png) centres both caps over the middle fingers. Match the ivory arc, wine pleats and graphite crescents on both faces. This is a reversible in-run appearance for Dervish. The portrait is a framing study only. Both [DA02](plan/Dervish-Implementation.md#da02) concept decisions are complete. B02 inherits the accepted DA10 body, weapon envelope and motion after separate authorization.

**B02 Unity appearance approved · 2026-12-23.** The owner approved the [reversible Bladedancer look](../art/Dervish/Review/B02-Pair.png) on the accepted DA10 rig with the [shared seven-blade fan](../art/Dervish/Review/B02-Fans.png). The standard Dervish remains the default. Path selection and specialization gameplay are outside [B02](plan/Dervish-Implementation.md#b02).

**Approved skills · 2026-12-20.** Six skills, twenty cumulative ranks. Blade counts below are starting points for playtesting. Tune damage, timing, hit limits, stack limits and Auto thresholds in play.

| Level | Skill | Kind | Ranks | Upgrades in order |
|---|---|---|---|---|
| 11 | **Blade Mastery** | Passive | 4 | 1. Increase basic attack damage. 2. Increase attack speed. 3. Let each basic wave hit more enemies. 4. Increase basic wave width and range. |
| 11 | **Fan of Blades** | Active | 4 | 1. Fire five narrow energy blades in a fan. 2. Fire seven. 3. Each blade can pierce multiple enemies. 4. Fire a second fan at a slight angle to the first. |
| 14 | **Razor Dance** | Passive | 3 | 1. Each Twin Slash fires an extra blade down the centre, including during Trance. 2. Add two side blades. 3. Increase the extra blades' damage and penetration. Extra blades grant no separate Flow. |
| 14 | **Dancing Blades** | Active | 3 | 1. Three blades orbit Dervish temporarily, damaging nearby enemies as she moves. 2. Increase to five blades. 3. Increase orbit radius and duration. |
| 17 | **Perfect Rhythm** | Passive | 3 | 1. Gain one attack speed stack per successful basic attack, regardless of enemies hit. Lose one stack on a complete miss. 2. Raise the stack limit. 3. Gain bonus damage at full stacks. Movement and Wind Glide preserve stacks. Stacks decay out of combat independently of Flow. |
| 20 | **Thousand Cuts** | Active | 3 | 1. Deliver rapid cuts from multiple angles across a group or concentrate them on a lone boss. 2. Increase cut count and area. 3. Finish with a heavy X-shaped slash. Dervish can move throughout. Exclude invulnerable and untargetable enemies. |

**Auto triggers.** Fan of Blades requires a group or a targetable boss in range. Dancing Blades responds to a nearby threat. Thousand Cuts requires a large group or a vulnerable boss in range. All three support Manual casting. With Crosswind, the path uses four active buttons plus Wind Glide.

**Animation plan.** Adapt the aligned Crosswind for Fan of Blades. Test the larger head, hair cuff, left guard and shorter reach with Blade Mastery and Perfect Rhythm stacked during Glide. Use a short summoning gesture for Dancing Blades and a dedicated moving attack sequence for Thousand Cuts. Razor Dance uses Twin Slash with extra blade effects. Blade Mastery and Perfect Rhythm need no separate clips.

**Playtest priorities.** Check whether auto-aim misses make Perfect Rhythm feel unfair. Compare attack speed stacking, Trance uptime and Razor Dance damage against groups and lone bosses. Check that enemy warnings stay visible on a phone when blade effects overlap.

---

## 4. Skills — passive, active, auto-cast

Passive skills apply when their conditions hold. Active skills have cooldowns and can be cast by tapping a ready button. The movement skill always has its own control.

### 4.1 Cooldowns

Switching between Auto and Manual preserves the current cooldown. Check the individual skill ranks in [Data/Skills](../Assets/_Project/Data/Skills/) for each cooldown change.

### 4.2 Auto-cast is the default

An active can fire when ready and its authored trigger is met. Triggers vary by hero and path. For example, Hurl looks for enemies in range while Howl checks animal health.

### 4.3 Auto-cast is a per-skill switch

All owned active skills remain on the arc, up to six. Tap a ready skill to cast it in either mode. Hold it or use **Pause → Skills** to toggle Auto/Manual. See [Core Combat §6](CoreCombat.md#6-skill-casting--auto-cast-per-skill).

### 4.4 Pact nodes

Pacts belong to the original Descent design. Both campaign places disable Veilrot and the random offers used for Pacts.

## 5. Tree structure

Each launch hero has three base skill icons with three ranks each. Each rank costs one point and requires the previous rank in that branch. Players can spend points across branches in any order. The nine points earned from levels 2 to 10 cover all nine base ranks. Each specialization adds six skills with twenty ranks in total. Level 30 supplies all 29 points.

The tree groups each branch under one icon. Ranger upgrades Quick Draw, Volley and Fleet Foot. Beastmaster's Axe, Beast and Wild branches give individual ranks distinct names and effects. The [Dervish base tree](#381-base-skills--levels-2-to-10) follows the same three-icon layout.

### 5.1 Levelling and the tree screen

Each level banks one point while combat continues. Tap the level star or choose **Pause → View Tree** to freeze combat, inspect prerequisites and spend points on available nodes. Closing the tree returns to the previous screen. Campaign and Arena use free selection. Reroll, Banish and random three-card offers are outside this flow.

### 5.2 Levelling curve

[CampaignXpProfile](../Assets/_Project/Core/Content/CampaignXpProfile.cs) defines the shared stage budgets. [XpCurve](../Assets/_Project/Core/Content/XpCurve.cs) charges `20 + 5.5 × N^1.4` XP to advance from level N−1 to N, starting at N = 2. Campaign progression caps at level 30. Test Start at stage 25 supplies a full budget of 29 points. Arena has [separate pacing targets](GameDesign.md#46-arena) and the same cap.

### 5.3 Balance

Check the same hero and path in both campaigns. Test late encounters with empty Relic slots. In Arena, the challenge continues after the full build, with no automatic Overflow bonuses.

If Dervish outperforms Ranger and Beastmaster, compare all three against the intended encounter difficulty. Strengthening the other heroes is an option if they fall short. Decide on adjustments after playtesting.

### 5.4 Specialization and Continue

The level 10 preview stays locked. At 11 a path choice costs no point and does not require the base tree to be complete. Purchased path ranks identify the path on Continue. A checkpoint with no purchased path rank can reopen the choice. A fresh run starts with a fresh tree.


## 6. Meta-progression

[Game Design §14.2](GameDesign.md#142-hero-unlocks) defines permanent hero unlocks. The in-run specialization belongs to the current build only.

Each hero has a saved [Relic loadout](GameDesign.md#143-relics) with three slots and room for at most one hero-specific Relic. Before implementation, review each effect with the owner, including how it interacts with the hero's base skills and specialization paths. Individual effects are still open.

## 7. Heroes screen

Show skills, specialization paths and the unlock condition for each hero, including locked heroes. A playable trial is outside launch scope.

## 8. Open questions

The [Dervish](#38-dervish) still needs a final name, skills, ranks and appearances for [Sandweaver and Windwalker](#39-dervish-paths--levels-11-to-30), and specialization effects. The [base combat effects](#383-combat-effects) and [Bladedancer costume](#391-bladedancer) are approved. The replacement model and final in-game presentation remain subject to the alignment gates. Review the three exclusive Relics for each hero together with the universal set before implementing the [Relic system](GameDesign.md#143-relics).
