# Arena double bosses

**31 December 2026 · G3 feedback 5.2 · Static review of main at `820a82e5`.** The [ten eligible bosses](Arena-Implementation.md#boss-compatibility) give 45 distinct pairs. The owner approved **rows 1–12 for Unity testing** and adding each new pair that passes its compatibility checks. The selection covers all ten bosses. Rows 13–45 remain deferred.

Only the [G2 reference](Arena-AR28-29-Verification.md) runs in Arena today. The 11 new candidates still need implementation and individual Unity results. Keep each untested or failing pair out of the rotation.

## What to test first

Start with the reference and rows 2–5. These five fights cover six bosses and compare dodging, flanking, baiting a hit and interrupting a heal. Two of the new fights leave Old Croaker out. Rows 6–10 add more competing targets or floor cues. Rows 11–12 test the hardest movement constraints. Stop any candidate early if its solo layout, timings or summons cannot work on the Arena floor.

Slots estimate the space needed for both bosses and their native summons. The [calculation below](#how-to-read-the-slot-estimates) is a planning check. Each row describes an interaction to verify in play.

| # | Pair | Slots | Test priority | Deciding interaction |
|---:|---|---:|---|---|
| 1 | Old Croaker + Duneclaw | 5 | G2 reference | Recheck the reported jump animation against the 2.15 s landing cue, including chained hops near a slab and after Duneclaw dies. |
| 2 | Old Croaker + Shardback | 4 | First | Alternate a targeted hop with a directional charge. Check the walk out of the ring beside an intact pillar and the exit from the later burst. |
| 3 | Old Croaker + Mossguard Warlord | 4 | First | Bait a charge into a stone to open the guard. Check the exit past two guards during a hop and the faster combo after the shield breaks. |
| 4 | Duneclaw + Sundial Colossus | 7 | First | Bait a slab hit and attack a plate from the flank. Check that the return sweep leaves time to cross back before the next slam. |
| 5 | Shardback + Hierophant | 6 | First | A pillar collision gives time to interrupt the priest. Check the fan exits beside active seals, including a missed collision. |
| 6 | Old Croaker + Mother Pitcher | 11 | Next | Switch between hunting buds and moving away from a jump. Check the route past stones with frogs present and lobs still in flight. |
| 7 | Duneclaw + Mossguard Warlord | 7 | Next | Alternate slab bait and charge bait. Check the two distinct impact targets, stone sight lines and the gap between guards and Scorplings. |
| 8 | Duneclaw + Hierophant | 7 | Next | A slab pin can open a route to the priest. Check that a seal never cuts off the only way out of the sweep. |
| 9 | Shardback + Carrion Matriarch | 6 | Next | Use charge recovery to kill vultures. Trigger the last vulture death during charge travel and check the resulting dive waits safely. |
| 10 | Sundial Colossus + Carrion Matriarch | 6 | Next | Switch from flanking plates to clearing brood without extra stone layouts. Check feather rain during the reverse sweep and the dive near a ray. |
| 11 | Old Croaker + Thornheart | 11 | Stress | Croaker adds no cover or minions. Check a centred heart with mirrored partner starts, a 6 m hop ring near the closing boundary and a route past Rootlings. |
| 12 | Sundial Colossus + Gravemaw | 8 | Stress | Plates leave a target during burrows. Check both predicted eruptions near ruins and melee access during the surfaced window. A 9 m tremor at 7 m/s with 0.8 s warning allows only about 5.5 m of walking from the cue to maximum radius under the assumptions below. Test the starting distance before committing. |

## Other pairs to revisit

Defer these 33 until the relevant interaction has evidence. Some duplicate an earlier test with extra obstacles. Others risk leaving the player without a target or escape route.

| # | Pair | Slots | Reason to wait |
|---:|---|---:|---|
| 13 | Old Croaker + Hierophant | 4 | A seal can split the landing escape. Check priest access in rows 5 and 8 before adding another Croaker fight. |
| 14 | Old Croaker + Sundial Colossus | 4 | A returning sector can cut across the expanding ring. Row 4 tests the return sweep with a more predictable impact point. |
| 15 | Old Croaker + Gravemaw | 6 | Both target the player's path with circles followed by rings. Chained hops and double eruptions can consume the whole surfaced window. |
| 16 | Old Croaker + Carrion Matriarch | 4 | Hop, pounce and dive repeat the same landing cue. A last-vulture kill can start a dive during a hop chain. |
| 17 | Duneclaw + Mother Pitcher | 14 | A slab approach between stones can fill with frogs and Scorplings while the player is trying to reach shielding buds. |
| 18 | Duneclaw + Shardback | 7 | Slab and pillar bait both reward a collision. A charge through the slab route can hide which target still works. |
| 19 | Duneclaw + Thornheart | 14 | The closing ring can leave a slab outside the safe area while roots split the remaining approach. |
| 20 | Duneclaw + Gravemaw | 9 | An eruption can throw the player off a slab approach into a slam. Four ruins further constrain the exit. |
| 21 | Duneclaw + Carrion Matriarch | 7 | A dive triggered during the final sweep and slam can catch the player among Scorplings. Check brood timing in row 9 first. |
| 22 | Mother Pitcher + Shardback | 13 | Stones and pillars complicate charge stops. A burst can cover the route between buds while barrage lobs land. |
| 23 | Mother Pitcher + Mossguard Warlord | 13 | Reaching buds behind a guarded front competes with baiting a charge into stones. Guards and frogs crowd both routes. |
| 24 | Mother Pitcher + Hierophant | 13 | Bud shielding plus ward and healing creates two competing target priorities. Auto-aim could leave both bosses protected for long stretches. |
| 25 | Mother Pitcher + Thornheart | 20 | The combined estimate exceeds 18. The shrinking ring can also isolate buds behind thorns. |
| 26 | Mother Pitcher + Sundial Colossus | 13 | The plate flank can disappear behind stones while spray covers the other side. Verify the bud route in row 6 first. |
| 27 | Mother Pitcher + Gravemaw | 15 | Stones and ruins limit emergence points. A throw away from buds can cost the player the whole damage window. |
| 28 | Mother Pitcher + Carrion Matriarch | 13 | Clearing buds and vultures competes with frogs for auto-aim while rain and barrage mark the same floor. |
| 29 | Shardback + Mossguard Warlord | 6 | Two charges use different collision targets and recoveries. A single stop could be mistaken for an opening against both. |
| 30 | Shardback + Thornheart | 13 | A thorn wall can block the charge route to a pillar. The burst competes with the ring's remaining strafe lane. |
| 31 | Shardback + Sundial Colossus | 6 | Fan lanes between pillars can leave only the sector that the reverse sweep is about to cross. |
| 32 | Shardback + Gravemaw | 8 | A predicted eruption and throw can put the player into charge travel. Pillars and ruins compete for open ground. |
| 33 | Mossguard Warlord + Hierophant | 6 | The guarded front and two guards can screen a healing priest while seals cut off flanking. Check ward interruption with one obstacle first. |
| 34 | Mossguard Warlord + Thornheart | 13 | The closing ring can deny perimeter stones needed to punish the charge. Roots further reduce flanking space. |
| 35 | Mossguard Warlord + Sundial Colossus | 6 | Guard and plates both reward flanking. Opposing facings and the reverse sweep can remove the common attack angle. |
| 36 | Mossguard Warlord + Gravemaw | 8 | A throw into the charge lane can undo a correct sidestep. Ruins also change the approach to a charge stop. |
| 37 | Mossguard Warlord + Carrion Matriarch | 6 | Shove, pounce and charge all demand lateral movement. Guards can occupy that exit during a brood dive. |
| 38 | Hierophant + Thornheart | 13 | A priest outside the safe ring may sustain the ward while seals split the remaining route through thorns. |
| 39 | Hierophant + Sundial Colossus | 6 | A seal across the usable plate flank forces a choice between the return sweep and losing access to the priest. |
| 40 | Hierophant + Gravemaw | 8 | A throw onto a seal can interrupt pursuit of the priest. A full burrow leaves only the warded boss to attack directly. |
| 41 | Hierophant + Carrion Matriarch | 6 | Renewing escorts compete with vultures for auto-aim. The priest can heal during flight while seals and rain obscure the floor. |
| 42 | Thornheart + Sundial Colossus | 13 | Rotating sectors can sweep the only lane between a root wall and the closing ring, including on the return pass. |
| 43 | Thornheart + Gravemaw | 15 | An eruption can throw the player outside the shrinking ring. Roots and ruins can block the walk back inside. |
| 44 | Thornheart + Carrion Matriarch | 13 | Vultures can draw attacks away from pods. Rain and a triggered dive can cover the final gap between thorns. |
| 45 | Gravemaw + Carrion Matriarch | 8 | Burrow and flight can make both bosses invulnerable together. The last vulture can trigger a dive during the second eruption. |

## How to read the slot estimates

The [Jungle](../../Assets/_Project/Data/Modes/Jungle.asset) and [Sunscar](../../Assets/_Project/Data/Modes/Sunscar.asset) lists exclude their final bosses here. All ten [enemy assets](../../Assets/_Project/Data/Enemies/) cost 40 each, so all pairs reach the same 80 threat budget. [ArenaBossRules](../../Assets/_Project/Core/Director/ArenaBossRules.cs) admits only the reference pair and reserves five slots. Six combinations fit that number on paper. The other 39 need more room if both bring their full native groups.

For comparison, count two bosses plus the following allowances at current defaults. Use the largest single phase for authored groups. Include additional summons created in behaviour code. Pending offspring reserve space. These figures can overestimate simultaneous births and omit transient overlap while [old groups retire](../../Assets/_Project/Core/Ai/BossBehaviour.cs). Measure actual peaks before admission.

| Boss behaviour | Extra slots | Basis |
|---|---:|---|
| [Old Croaker](../../Assets/_Project/Core/Ai/CroakerBehaviour.cs) | 0 | No adds. |
| [Duneclaw](../../Assets/_Project/Core/Ai/DuneclawBehaviour.cs) | 3 | Three Scorplings at 66%. |
| [Mother Pitcher](../../Assets/_Project/Core/Ai/MotherPitcherBehaviour.cs) | 9 | Three buds and three frogs in the final phase. Conservatively allow three earlier pod frogs or pending hatches across the transition. Living frogs limit new pod casts. |
| [Shardback](../../Assets/_Project/Core/Ai/ShardbackBehaviour.cs) | 2 | Two Beetles at 66%. |
| [Mossguard Warlord](../../Assets/_Project/Core/Ai/WarlordBehaviour.cs) | 2 | War Cry guards. |
| [Hierophant](../../Assets/_Project/Core/Ai/HierophantBehaviour.cs) | 2 | A priest and a slinger, replaced when both are gone. |
| [Thornheart](../../Assets/_Project/Core/Ai/ThornheartBehaviour.cs) | 9 | Three final-phase pods each reserve three Rootlings. |
| [Sundial Colossus](../../Assets/_Project/Core/Ai/ColossusBehaviour.cs) | 2 | Two Jackals at 66%. |
| [Gravemaw](../../Assets/_Project/Core/Ai/GravemawBehaviour.cs) | 4 | Live adds and opening cracks share the [default allowance](../../Assets/_Project/Core/Ai/GravemawStats.cs). |
| [Carrion Matriarch](../../Assets/_Project/Core/Ai/MatriarchBehaviour.cs) | 2 | Two vultures during brood flight. |

## Proposed Unity checks

1. Verify each solo first, including cover queries, temporary scenery, damage windows and cleanup. Check the reported Croaker jump against the real landing before using it as a reference. Keep native summons, 70% of each solo's HP, no pair damage bonus, no outside support or extra Hazard. Verify the 18-body limit including reservations and check the projectile and warning pools.
2. The current [pair coordinator](../../Assets/_Project/Core/Ai/ArenaBossPair.cs) handles the reference attacks and Duneclaw brood. Each new move needs a check before its warning and through its last damaging effect. Retain at least 1.25 s from major impact to next commitment while both live. Check lingering rings, return passes and delayed projectiles. At 3.1 m/s with 0.30 s to react, [Shardback's 1.2 s warning](../../Assets/_Project/Core/Ai/ShardbackStats.cs) allows just 2.79 m of walking against a 5.5 m burst. A player near the centre needs a delayed commitment or the test fails.
3. For each admitted pair, run Ranger, Beastmaster and Dervish with the movement skill unavailable, both kill orders and both starting assignments. Mirror the partner for a mandatory centre anchor. This gives 12 cases per pair, **144 planned cases** including 12 reference reruns. Check actual thresholds, including Gravemaw at 50%, simultaneous deaths, survivor behaviour, summon ownership, one payout and one capped heal. Reject required double dodges, overlapping invulnerability, blocked exits and attacks that wait forever.
4. Review muted phone-size footage and compare time to first kill, total clear time, damage taken and time with neither boss vulnerable. Follow up with levelled Marksman and Dervish runs for the owner's late-wave feedback. Keep those balance observations separate from the 144 positioning and kill-order cases.
