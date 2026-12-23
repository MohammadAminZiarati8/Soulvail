# Soulvail progression ideas

Discussion notes · 23 December 2026 · **No decisions or implementation assignments**

The [approved Arena design](Arena-Design.md) and [save policy](../GameDesign.md#47-offline-and-cloud-saves) are separate. The additional progression ideas here stay open, including Mastery, power targets, milestone prizes, release timing and prices. See the [launch plan](../GameDesign.md#google-play-10) and [economy notes](../GameDesign.md#15-economy-summary) for current scope.

## What brings someone back?

Imagine beating the Buried King, unlocking Dervish and wanting to try her immediately. Arena could give her a first personal record without replaying either campaign. A few sessions later the player might be working towards a particular Relic, learning how to land an entire Trance or trying to beat that record. Someone who owns everything should still have a reason to play.

| Player goal | Possible source of progress |
|---|---|
| Learn the world and unlock heroes | First clears in Jungle and The Sunscar. Keep Campaign replay optional. |
| Make choices during a fight | The existing [skill tree](../Characters.md#5-tree-structure) gives 9 base ranks and 20 specialization ranks by level 30. Each new run starts fresh. |
| Grow stronger with a favourite hero | Capped Hero Mastery shared across that hero's specializations |
| Try a different build | Relic combinations before a run and possibly skill variants later |
| Demonstrate skill | Hero Challenges, Arena records and difficult optional objectives |
| Collect and express identity | Achievements, collection pages, appearances, titles and profile frames |
| Find a fresh objective after completing a collection | Contracts, events, The Rift and seasonal challenges |

## Ideas discussed for an initial version

### Hero Mastery

One possible track has **30 permanent levels per hero**. Earn progress with that hero through new Campaign clears, completed Arena waves, bosses, personal bests and challenges. Credit completed objectives even on defeat. Fast early ranks could help a newly unlocked hero catch up. Measure the switch from an experienced Ranger to a fresh Beastmaster or Dervish.

Two approaches came up. Buying ranks with Soul Shards gives the currency another use, but competes with buying Relics and lets one hero fund another's entire progression. Earning Mastery XP through play with that hero gives a reason to learn them. In this version XP measures progress and cannot be spent.

| Example rank | Possible reward |
|---|---|
| 1–4, 6–9, 11–14, 16–19, 21–24 | Small stat increases, reaching the power ceiling before the final rank |
| 5 / 10 / 15 | Soul Shards / portrait frame / hero title |
| 20 / 25 / 30 | Weapon appearance / badge / Mastery skin |

**Power question.** The conversation explored mostly horizontal growth, a moderate 30–50% advantage and several times the starting power. The middle option drew interest. The comparison would hold player skill, hero, specialization and encounter constant. Count the combined effect of Mastery and Relics against a new player's actual starting loadout. Empty slots are a separate Campaign completion check.

An illustrative cap was +15% HP, +15% damage, +8% attack speed and 5% cooldown reduction. An earlier version used +10% attack speed and +5% movement speed. Movement changes the ability to dodge entire attacks. Test boss kill time, damage taken, survival and wave reached separately. Adding stat percentages cannot establish a single power difference. Watch for heroes whose pets or repeated hits benefit disproportionately. Check that both campaigns remain beatable at zero Mastery without Arena or Relics.

### Relics and the economy

The [earlier Relic design](../GameDesign.md#143-relics) describes 12 universal Relics and 3 exclusive to each of 3 heroes. Three open slots, distinct items and at most one exclusive give each hero 220 universal-only trios plus 198 with an exclusive. How many of those 418 combinations would a player actually want? Check whether starter items still have a use in late builds. The earlier design gives each Relic a fixed effect. Levelling Relics instead of heroes also came up for discussion.

| Unapproved example | Effect to explore |
|---|---|
| Last Breath | More damage below 30% health |
| Glass Heart | Trade maximum health for damage |
| Executioner's Eye | More damage against low-health targets |
| Phantom Step | Brief attack speed boost after a movement skill |
| Blood Pact | Recover health after killing an Elite |
| Lonely Hunter | Gain damage while the immediate area is clear of enemies |

Review individual triggers, recipients, limits, drawbacks and interactions with the owner before implementation. Future collections could add combinations without raising the power ceiling.

**What happens when the shop runs out?** Under the [earlier playtest figures](../GameDesign.md#economy-playtest), each campaign pays 990 Shards for all first clears. Buying 6 universal and 3 exclusive shop Relics costs 5,250. After both campaigns, the 3,270 remaining would take 33 ten-wave Arena clears at 100 each, or 17 with every reward doubled. This estimate excludes achievements and daily grants. Cosmetics could provide a longer-term use for Shards. Measure acquisition time in playtests and recheck it if any new reward source is introduced.

### Hero Challenges

Five examples per hero, visible on unlock and tracked automatically across eligible runs. Potential rewards include Shards, Mastery XP, a hero Relic, titles, frames and later skins. Check that the player can understand which action earned credit.

| Hero | Example objectives |
|---|---|
| Ranger | Beat a boss untouched · dodge 20 attacks with Roll · get 100 kills beyond 8 m · reach Arena wave 20 · beat an Arena boss with each specialization |
| Beastmaster | Rescue the Hound 10 times · get 100 kills on returning axes · evade a hit with Wild Swap · beat a boss without the Hound falling · hit several enemies on the outward and return passes of one throw |
| Dervish | Trigger Trance 100 times · cross several enemies in one Wind Glide · land every attack in a Trance · hit several targets with one Twin Slash · beat a boss untouched |

### Achievements

An early estimate was 25–40 profile-wide achievements, with about 30 in the example scope. Ideas include first kill, each campaign victory, 10 Relics, all original Relics, 15 minutes of Arena survival, five untouched waves, reaching wave 20 with empty slots and mastering the original roster. A cumulative kill series might use 100, 1,000, 10,000, 50,000 and 100,000. Keep completion of an original collection meaningful when later content arrives.

### Arena milestones

One possible track would grant each reward once per hero alongside regular run payouts. A permanent rank could follow the personal best and survive defeats. These examples can be considered separately from the Arena combat design.

| Wave | Example rank | Example one-time reward |
|---|---|---|
| 5 | Initiate | 100 Shards |
| 10 | Hunter | Mastery XP |
| 15 | Slayer | Hero badge |
| 20 | Champion | 300 Shards |
| 25 | — | Exclusive frame |
| 30 | Warden | Hero title |
| 40 | Ascendant | Weapon appearance |
| 50 | Immortal | Legendary badge |

## Possible updates

### Profile, goals and appearances

- **Account level.** Earn profile XP across activities. Show title, heroes, Relics, achievements, wave record, kills and bosses defeated. Reward Shards, avatars, frames, titles or event items. Extra account stats would compound the hero power curve.
- **Daily contracts.** Examples are 200 enemy kills for 30 Shards, three boss kills for 40 and ten Arena waves for 50. Consider a free replacement, automatic tracking and objectives limited to accessible content.
- **Weekly contracts.** Examples are 25 bosses for 200 Shards, 100 cumulative waves for 250 and using several heroes for 150. Check that a missed day costs no prior progress and Campaign repeats stay optional.
- **Cosmetics.** Explore skins from Mastery, shop or events, weapon looks from hero challenges, achievement frames, Arena titles, event spawn effects, shop victory animations, profile avatars and Prestige poses. Preserve combat readability and hero colour rules.
- **Bestiary.** Discover enemy entries and track collection progress. A completed entry could help explain an attack the player keeps losing to.

### Goals for experienced players

- **Hero Prestige.** Five possible marks for maximum Mastery, all hero challenges, wave 30, special boss conditions and a final hero trial. Keep existing progress and cap combat power. Reward visible distinctions such as effects, badges, titles and outfits.
- **Skill Evolution.** At level 30 two players on the same path can own every rank. Unlock sidegrades through challenges and choose before a run. Rain of Arrows could trade area for damage or extend duration with weaker hits. Pounce could focus on one target or leap between several. Fan of Blades could concentrate shots or cover a wider angle with weaker blades. Check every variant against existing specializations and Relics.
- **The Rift.** A possible 5–10 minute format with rising depths. Earn stars for completion, time and a special condition. Try exploding enemies, limited healing, dangerous terrain, bosses with Elites, a single Relic or limited movement skills. Consider cosmetic and Relic rewards.
- **Dungeon and Boss Rush.** Earlier ideas included 5–8 minute resource runs with selectable difficulty, or 5–10 minute boss sequences with brief build breaks. Separate farming destinations would need a reason to exist alongside Arena and the single-currency design.
- **Daily challenges and seasons.** Try rotating rules such as double attack speed with half health, all Elites, assigned owned heroes and paths, two bosses or no healing. Events and seasonal objectives could refresh goals after permanent collections are complete.

## Questions for a future review

The rough sequence discussed was to examine power limits, try Arena, investigate Mastery and Relics, then challenges, achievements, shop and economy tuning. Profile levels, contracts and appearances were ideas for an early update. Prestige, skill variants, the Bestiary, The Rift and seasons could come later. None of these estimates reserves a release slot.

| Illustrative time played | Motivation to investigate |
|---|---|
| 0–1 h | Learn movement and the tree, discover Arena |
| 1–5 h | Explore Jungle, try Relics, unlock Beastmaster |
| 5–10 h | Explore The Sunscar and choose a favourite hero |
| 10–25 h | Build Mastery, collect Relics and chase a record |
| 25–50 h | Try different builds and hero challenges |
| 50–100 h | Complete collections and learn other heroes |
| 100+ h | Seek difficult trials, Prestige and new content |

These are hypotheses about motivation. There are no measured retention targets here. Ideas that raised concerns included multi-slot equipment, gacha, energy gates, duplicate heroes, endless stat growth, extra currencies, weapon durability, punitive login streaks and direct sales of power. Revisit whether a system creates interesting choices, forces grinding or delays the next fight.
