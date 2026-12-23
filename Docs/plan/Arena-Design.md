# Arena design and playtest notes

23 December 2026 · Approved design for Google Play 1.0

The [game design](../GameDesign.md#46-arena) records the approved scope. Layout, wave order, exact timing, healing amount and payout examples below are for playtesting. The [progression ideas](Progression-Ideas.md) remain separate. This document describes intended behaviour before implementation.

## What should a good run feel like?

Imagine having five minutes. You enter with Ranger, learn where the next attack will come from, choose a specialization, beat a boss and leave with something earned. On a longer run you stay in the same fight. By the time your build is complete, you can recognise the enemies individually. The challenge is deciding which threat to handle first when they arrive together.

Every fifth wave offers a natural stopping point. A player chasing a record can keep moving without a confirmation screen.

## Run rules

See [modes and Arena](../GameDesign.md#45-modes), [hero progression](../Characters.md#5-tree-structure), [Relics](../GameDesign.md#143-relics) and [economy](../GameDesign.md#15-economy-summary).

| Topic | What the existing design describes |
|---|---|
| Access | Defeating the first Jungle boss on stage 5 permanently opens Arena, even if the campaign later ends in defeat. Free, unlimited entry with any owned hero. |
| Campaign | Arena leaves Campaign Continue, its checkpoint, hero, build and original Relic selection intact. Arena victories have no bearing on campaign clears or hero unlocks. |
| Fight | Endless waves in one dedicated space. Automatic next wave after a rest. Both campaign rosters. A random compatible boss every fifth wave. Death ends the run without a revive. |
| Build | Fresh level 1 start. Bank points, pause to spend them and choose a specialization at level 11. Level 30 caps the build at 29 points. No Descent Overflow. |
| Records | Local highest wave reached per hero and overall. Results include survival time, kills, bosses, damage dealt and personal best. |
| Rewards | Pay completed waves and defeated bosses on death or voluntary finish. Increase rates with depth to a cap. Offer optional doubling at results. |
| Resume | Closing the game preserves the active Arena attempt. Resume restores its hero, level, HP, build, loadout and wave progress separately from Campaign. |

### Wave types

| Type | Objective or pressure |
|---|---|
| Normal | Clear a mixed group. |
| Horde | Clear a large group of weaker enemies. |
| Elite | Overcome a smaller group of powerful enemies. |
| Survival | Stay alive until the timer expires. |
| Hunt | Kill designated targets among other enemies. |
| Ambush | React to staggered arrivals from several directions. |
| Hazard | Fight while avoiding environmental danger. |
| Boss | Defeat a compatible boss, possibly with support in later waves. |
| Double Boss | Defeat two compatible bosses together in advanced waves. |

The earlier targets of about three minutes to specialization and eight to ten minutes to level 30 are playtest hypotheses. The wave examples in [§4.6](../GameDesign.md#46-arena) are starting points for the draft below.

## Proposed first run

### Entry and space

Show Arena next to the campaign destinations. A locked entry explains the Jungle boss requirement. On the Arena screen show the selected hero, their record, the overall best and a single start action. Let the player switch among owned heroes here. If a campaign is in progress, display where Continue will take them back.

Try a single open, roughly 36 m square fighting floor following the [arena layout guidance](../GameDesign.md#72-arena-design-rules). Four visually distinct boundaries help the player recognise direction. Keep the centre clear and leave a continuous route around the edge. Broken stone, roots and sand outside the playable boundary could suggest both places. No gate or room transition. Keep the current camera and controls.

### Reading the next wave

During the break, show which edges are about to become dangerous. A brief warning on the rim and a matching indicator at the visible screen edge give the player time to move. Give shooters and melee groups different silhouettes. Keep attack markers visible above these hints.

For example, Pitchers are forming on the east edge while Frogs approach from the north. Ranger can move east early and stop to shoot, Beastmaster can line up the returning axes across the approach, and Dervish can move across both groups to catch them in a Twin Slash. The same warning should lead to different decisions with each hero.

### The first ten waves

One possible draw for a playtest. Keep the tactical purpose of each wave when varying enemy groups and approach directions. The times below count active play and short rests, excluding paused menus. They impose no kill timer.

| Wave | Example encounter | Decision for the player |
|---|---|---|
| 1 | Frogs approach from one side | Find room to move and a safe opening to attack. |
| 2 | Frogs and one visible Pitcher on an adjacent edge | Close on the shooter or clear the closest threat first. |
| 3 | Sand Scorpions approach in a fan | Step across a locked tail strike and attack during recovery. |
| 4 | Pitchers behind a staggered melee approach | Read the second entry warning before committing a movement skill. |
| 5 | Old Croaker alone in this draw | Use the first specialization against a familiar boss. Try to finish this block around minute 4. |
| 6 | One Elite with a small group of Frogs | Separate the durable target from the crowd. |
| 7 | Panthers enter after Bombardier Beetles mark the ground | Keep a clear route out of the landing zones. |
| 8 | Jackal Slingers lead their shots while Scorpions spread out | Change direction instead of running the perimeter continuously. |
| 9 | One Elite and two staggered groups from adjacent edges | Pick a safe flank before the second group arrives. |
| 10 | Duneclaw in this draw, with its own floor slabs and summons | Bait a slam onto a slab and exploit the longer opening. Aim for roughly minute 8 by the end. |

Try 2–3 seconds between ordinary waves and 6 seconds after a boss. End a clear wave after all required groups are defeated. End Survival when time expires and Hunt when its marked targets fall. Cancel remaining arrivals and clear any leftover threats before the rest. Announce the next wave during that time. Opening the tree, Skills or Pause freezes incoming attacks, the countdown and survival time.

### Building and surviving

- **XP.** Aim for level 11 around the end of wave 4, with a chance to pick the path before wave 5. Aim for level 30 around waves 10–12. Give comparable wave compositions similar total XP so a random draw does not decide when the path unlocks. Exclude repeatable boss summons from progression farming.
- **Continuity.** Carry health, pets, Flow, temporary effects and cooldowns through the break under their normal combat rules. Let time pass during unpaused rests. Keep unspent points available at level 30. A wave transition should feel like a short lull in one fight.
- **Recovery.** First test a heal of 15% of maximum hero HP after each cleared boss wave, capped at full health. Apply it once even in a two-boss encounter. Test every hero with empty Relic slots. Watch for early mistakes that make later death inevitable and for healing that erases every mistake.

## After the build is complete

| Waves | Proposed pressure | What to check |
|---|---|---|
| 11–14 | Alternate flanking melee, aimed shots and targets that protect or support allies. | Can the player identify the threat to remove first? |
| 15 | One boss with a small, timed support group. | Support should leave the boss's main counterplay intact. |
| 16–19 | Introduce one advanced enemy at a time, then mix it with a familiar group. For example, pair a Thorn Pitcher with Bullfrogs. | Is a safe movement route still visible on a phone? |
| 20 | Try a reviewed boss pair with staggered major attacks. Keep a solo boss with support available until a pair works. | Can each hero survive without spending two movement skills back to back? |
| 21 onward | Rotate enemy roles, entry directions, reinforcements, Elite share and approved boss combinations. Add pressure gradually within a readable enemy count. | Can the player explain why a later wave was harder and what they would do differently? |

**Encounter selection.** Choose from tested groups of comparable difficulty. Avoid consecutive repeats of the same boss or entry pattern when alternatives exist. Introduce a new threat where the player can see its warning before combining it with another. Exclude spawn points occupied by the hero, delay unsafe arrivals and reserve capacity for summons. Follow the [phone limits](../GameDesign.md#111-device-tiers) even when a boss produces adds.

**Boss compatibility.** Try Old Croaker and Duneclaw as first candidates. Check Duneclaw's slabs and clean them up afterwards. A fight such as Mossguard Warlord depends on stones, so test its required scenery before including it. Consider reserving campaign final bosses for their own campaigns to preserve the reveal. A pair needs a separate review of terrain, summons, attack overlap and recovery windows. Two individually fair fights can still close every escape route together.

## Leaving, losing and setting a record

During a boss rest, offer **Finish run** alongside the automatic countdown. Ignoring the action keeps the run going. Also make it available in Pause with the earned amount and a confirmation that this ends the attempt. Missing the countdown should cost nothing.

Arena pays for completed waves and defeated bosses equally on defeat and voluntary finish. Count a boss once per kill, including the first kill of a pair. Give no partial wave credit. Keep [Campaign payouts](../GameDesign.md#141-soul-shards) separate.

| Example | Proposed result |
|---|---|
| Finish during the break after wave 5 | Record 5 reached, 5 cleared, 1 boss defeated. Settle the run once. |
| Beat wave 5, then fall during wave 6 | Record 6 reached, 5 cleared, 1 boss defeated. The extra attempt preserves the previous earnings. |
| Fall during wave 10 before killing the boss | Record 10 reached, 9 cleared, 1 boss defeated. Show exactly what counted. |
| Finish from Pause during wave 10 before killing the boss | Same record and earnings as the previous example. No credit for the unfinished boss fight. |

Count a wave as reached when combat starts. A preview during a rest cannot set a record. In the first two examples the [earlier sample rates](../GameDesign.md#economy-playtest) would both pay 50 Shards before any multiplier. Keep permanent milestone prizes, ranks, Mastery and Relic unlocks out of this comparison. Show the previous record alongside the new result, then offer Retry with the same hero or Home.

**Interruption and recovery.** Keep an interrupted attempt resumable without settling it. Once a player finishes or dies, restoring an old save must not award the same earnings again. Verify both run slots offline, after reconnecting and after resolving conflicting saves under the [cloud save policy](../GameDesign.md#47-offline-and-cloud-saves).

## First playtest questions

1. Can a player who just beat Old Croaker understand where to enter, finish a short run and resume the same campaign stage with its original hero and build?
2. Across all three heroes, when do the first boss, specialization and full build actually arrive? Record elapsed combat time, time spent in the tree and health before and after each boss.
3. Do players reposition when an edge warning appears? Compare the same group from two directions. Look for an unreadable warning or a dominant strategy of circling without reacting.
4. Compare Shards per minute at waves 5, 10 and 15, including restart time. Does anyone deliberately quit after the easiest boss because later waves pay worse?
5. After level 30, which decisions still change the outcome? Replay the same draw with different heroes and review unavoidable damage, crowded warnings and time spent fighting below the previous record.
6. Interrupt Arena with a Campaign checkpoint present. Resume both independently and check that rewards stay correct after restoring a save.
