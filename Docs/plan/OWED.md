# Soulvail — Owed to the owner

Editor checks the owner still owes, and device facts. **Implementation sessions never read this
file:** a task appends its manual steps to the end of the list (`cat >> Docs/plan/OWED.md`); the
owner deletes items as they pass.

1. Pause popup: ribbon, Resume, View Tree (points), Quit.
2. Run end: death screen; Jungle clear via debug jump to 30.
3. Telegraph rings are round discs with an edge; player cyan matches the health bar.
4. Heroes tab / hero page: avatar fills frame; page scrolls all ranks; drag turns model.
5. JG-01/02: stage 1 = 3 Frogs, third kill → level 2; stage 2 Pitchers lob dodgeable goo, no stray trail.
6. RS-07a/b: bigger arrows, short cyan streak; Volley fan with glowing heads and bigger burst.
7. JG-03: stage 4 Puffballs swell and burst in spores, at range too.
8. JG-04: `Croaker.fbx`; stage 5 Croaker hops, slams, dodgeable tongue, ~1 min; Descent 5 still Warden.
9. JG-05: walled Pitcher takes every arrow; Frogs hop-sit-hop; Croaker never walks; two steps clear a Puffball.
10. JG-06: tongue down the lane; landings jolt the camera, burst dust; ground-wave earth ridge.
11. Jungle: open floors, no flakes, enemies path round edges.
12. JG-07b/12h: judge Panther/Mother sculpts (green, chartreuse rim, no black).
13. JG-07d: stage 6 Panthers warn, crouch, bound (no tongue), 14 damage; cat reads on dark floor; appear from 7.
14. RS-08a: still 5 s near a Frog — one beat; run, stop — arrow in ~¼ s.
15. RS-08b: stage 1 sixth shot sends three arrows, one per Frog; a late wave sends one per enemy in range.
16. `Soulvail/Capture Look`: every screen at 411 × 914 and 360 × 780.
17. DT-01: Start stage 12 → tree open with points; `_on` off → panel hidden, Play/Continue same.
18. RS-09/09a: Frog bite while shooting — one flinch, then normal draw; roll hits never flinch.
19. JG-09: shoot a Frog (stage 1) and a Panther (stage 6) without killing — one jerk per arrow, then walk and idle as before.
20. Arrow fix: mid-hop Frogs — visible contact hurts, empty ground not.
21. JG-10: stage 1 Frog bar: fill shortens, white chunk holds then drains, gone after 2 s; stage 6 Panther bar reads.
22. JG-11: Test start 7–9: judge mixed-wave climb/fairness, stage 9's door after wave 3.
23. JG-12h: stage 10 duration and feel.
24. JG-13a: stage 10 wedge grows 2.5 s; stone shadow is safe; stream after the blow at 1x.
25. JG-13b/c/d: stage 10 buds face her, lean, pulse; buds/phase Frogs clear stones, floor edges and player.
26. JG-13e/f: stage 10 pod arcs, ring fills, lands clear, swells ~1 s, hatches Frog; landing hurts.
27. Fixes: stage 10 bar one line; rings/lanes/waves show on stone; Pitcher lobs ringed.
28. JG-13g: stage 10 fan reads on grass/stone, beats faster; goo splats floor/stone, < 1 s; kill mid wind-up, fan goes; no bar over her.
29. Stage 5/10: boss adds and pod Frogs give no XP.
30. JG-14b-f: stage 11 shield/reticle, roll round, 2 m stab/shield up, sparks/jolt; wave-two feel.
31. JG-14e: start 12–14; check mixes, wave-3 door at 14; judge climb 11→15.

## Device

Editor only (BlueStacks Vulkan crash). DPI 120 vs phone ~400 ([Traps §9](../Traps.md#9-rendering-canvas-and-tmp)). Deferred: multi-touch, kill-from-recents,
haptics, latency, frame time at depth, thermal, screen-open cost, hero-sheet scroll feel.
Store: `com.soulvail.dev`, `Soulvail` (placeholders); business model unruled.

## MK-02b — Marksman authored (2026-10-31)

- [ ] [Editor] Confirm boot and a Jungle run look unchanged; no path selection UI is expected until MK-03. Automated boot/run smoke checks are reported in the commit body.
- [ ] [Editor] Recheck run-to-boot teardown: MK-02b's smoke batch hit MissingReferenceException in CoverViews.Dispose/Lift after Jungle start. Boot and run-start checks passed; teardown code is unchanged.
  Isolated RootScope_SurvivesSceneLoad rerun: 1/1 pass with a clean console.

## MK-03 — Tree path screen (2026-10-31)

- [ ] **Editor:** DT-01 test start at stage **12+** (stage 12 for the first check) to reach the path. Open the tree: Ranger's Quick Draw, Volley and Fleet Foot share the bottom row, with rank pips; above are three path cards, two Coming soon. Preview Marksman, then Choose; cards disappear, Steady Aim is learnable at Lv 11, Eagle Eye stays locked until Lv 14. Learn repeatedly: the next rank's text and pips advance, spending one point; MAX disables Learn. Check cyan edges on Volley/actives, the points pill, pause and Close.
- [ ] **Editor:** Soulvail/Capture Look at **411 x 914** and **360 x 780**, before and after choosing Marksman: no clipped icons, labels or detail text; no overlap. Final art and device legibility remain owner checks.

## MK-04 — Skill arc (2026-10-31)

- [ ] **[Editor]** Start stage 12 with Marksman: roll sits in from the corner, Volley is above it, passives below/right; untaken Eagle Eye shows a lock and Lv 14. The path actives are authored in later tasks.
- [ ] **[Editor]** Charge Volley with ordinary arrows. Hold its circle at least 0.45 s: A toggles once; releasing does not cast. Tap while ready, including with A on: Volley fires; an uncharged tap does nothing. Check pips, ready cyan border and passive locks.
- [ ] **[device]** Check thumb reach, circle separation and left-stick coexistence. A hold gives one small buzz with haptics enabled and none when disabled. If using the serialized left-handed mirror, verify roll, arc and passives mirror together.

## MK-05 — Status row (2026-10-31)

- [ ] **[Editor]** Start stage 12 as Marksman with Steady Aim: stand still — a cyan-rimmed placeholder icon appears under the HP bar, left-aligned with it, counting 2…5 bottom-right (1 shows no number); move — it vanishes. With rank 5 (Guard), a second icon joins at full stacks and leaves on moving. Clear a stage: the row empties.
- [ ] **[Editor]** Device Simulator at 360 x 780: the 24 dp row clears the stage chip and the threat arrows. Placeholder art; the HUD is to be redone.

## MK-06a — Stun, root and slow (2026-10-31)

- [ ] **[Editor]** Regression only — nothing applies these yet (MK-07a+) and nothing draws them (MK-06b). Play stages 1–14 and a boss: Frogs, Pitchers, Panthers, Mossguard and Warden/Croaker/Mother move, wind up and strike exactly as before.

## MK-06b — Enemy crowd-control visuals (2026-10-31)

- [ ] **[Editor]** Start a Jungle run. Use the dev DebugOverlay's **Stun 3s**, **Root 3s** and **Slow 3s** buttons on the nearest living enemy. Confirm three pale sparks circle above a stunned head, cyan-lit coils fit a rooted body's feet while its legs keep moving, and faint pale-blue frost reads on the dark floor with slower animation. A stunned enemy still flinches on hits. Full-health basic bars appear during a status; 14 dp icons stay ordered stun → root → slow and their circular sweeps count down. Effects/icons clear at the end event, death and pooled reuse. Boss durations are 1.5 s and their ordinary world bars stay suppressed. Skills that apply these remain future work.

## MK-07b — Rain of Arrows drawn and authored (2026-11-01)

- [ ] **[Editor]** Stage 12, Ranger / Marksman, Rain learned: with ≥ 3 enemies in acquire range, check the upward bow release and cyan sky streak while moving; a fixed cyan-rimmed circle appears on the largest group, ordinary arrows fall inside it for 2 s with small landing dust, and enemies inside lose health. At rank 3 the circle widens, the faint fill turns pale blue and enemies visibly slow. Pause/resume and cross a stage boundary: no lingering arrows, dust or ring.

## MK-08b — Binding Shot in Unity

- [ ] **[Editor]** Stage 12 at level 14: shoot an enemy standing in front of a stone — chain to the stone, long stun; two enemies in a line — both chained; open ground — short stun. Check the quick draw/release, cyan rope tail and simple readable chain/clasps; chains should follow bodies and disappear with the stun or stage change.

## MK-09b — Hunter's Snare drawn and authored (2026-11-01)

- [ ] **[Editor]** Ranger / Marksman at level 17 with Hunter's Snare learned: let a Frog hop within 3 m. The Ranger stoops briefly (legs keep running); a small rope-and-stakes snare drops at their feet with a dust puff and, after ~0.3 s, a faint cyan ring pulses slowly on it. When the Frog steps on it the loop jerks up and cinches round its feet, the prop vanishes, root coils show and the Frog loses health. An untouched snare sinks and fades after 10 s; a third cast fades the oldest. Crossing a stage clears every snare.

## MK-10a — deferred until MK-10b supplies the assets (2026-11-01)

- At level 20 with Killshot learned, playcheck the kneel/held movement and roll, no basic arrows during the draw, locked arena-crossing shot through cover, falloff, and normal XP/drop feedback for non-boss executes. Check damage does not cancel the draw, while player death and stage arrival do. Core behaviour and allocation checks are automated and green; this is the integrated presentation check after MK-10b.

## MK-10b — Killshot drawn and authored (2026-11-01)

- [ ] **[Editor]** Level 20 on a crowded late stage: learn Killshot as the sixth Marksman skill. Check the locked facing, crouched bow draw, growing cyan-white tip and faint aim line for 0.7 s; the full-arena streak, brief stronger camera jolt, sparks on each hit and bright bursts on executed enemies. The Ranger should stand within 0.25 s and move as soon as core releases the hold. Confirm it reads as the strongest skill in the kit, without a polish pass.
- [ ] **[Editor]** Die or cross a stage boundary during the draw: no stuck crouch, glow, aim line or delayed streak. Check the three ranks at 15/20/25% execution thresholds, rank-two damage and rank-three cooldown, plus the existing MK-10a level-20 playcheck.

## MK-11 — The Marksman's look (2026-11-01)

- [ ] **[Editor]** Choose Marksman at level 11: notice the 0.4 s cyan shimmer, then compare against the plain Ranger at the game camera height. Hood/cloak should be deep forest green with cyan trim, the KayKit quiver visible on the back, the bowstring faintly glowing cyan and ordinary arrow trails a little brighter. Judge readability on the dark floor; no polish pass is included.
- [ ] **[Editor]** Continue a saved Marksman with a purchased path rank: the look should already be applied without a shimmer. Return to Heroes/class select and start a fresh run: plain Ranger, no path prop or glow.

## JG-15e — The Warlord's model (2026-11-01)

- [ ] **[Editor]** Scene view: `Mossguard_Warlord.prefab` at scale 2.03 beside `Mossguard.prefab` at 1.27, then at the game camera height. He should read as the same kind, clearly bigger and war-painted: darker olive skin, umber cloth, bone-white stripes on skirt, tail and shield. Glaive (axe head on the spear haft) and the 1.35× shield should be readable at phone zoom. Judge the KayKit axe's slate-blue neck wrap (hue 203°, 3° outside the cyan band): if it reads as player cyan, say so and 15f/15g can swap the head's material.

## JG-15f — The Warlord's body (2026-11-01)

- [ ] **[Editor]** After JG-15g, DT-01 start at stage 15: each move reads before it lands — two-handed slice (sweep and combo first), chop (combo second), throw (lob), taunt (war cry), shield-braced charge with running legs. The flat grey wedge at his feet shows the guarded front and widens when a guard Mossguard stands within 3.5 m. Judge whether the charge's running legs (Running_A at up to 4×) blur.
- [ ] **[Editor]** Charge him into a stone: Hit_B then a slumped Idle_B, a dust puff, three bone-grey motes circling over the head for 2 s, guard pose dropped. At 33 %: the shield vanishes in a burst of wood/moss shards and dust, and the guard pose never returns.
- [ ] **[device]** All of the above at phone size (GD §9.1 rule 7); the wedge must stay readable but quieter than the danger telegraphs.

## JG-15g — Stage 15 is the Warlord's (2026-11-01)

- [ ] **[Editor]** DT-01 start at stage 15: the Warlord spawns central among five stones (uneven ring ~6.5 m out). Roll behind him and shoot; bait a charge into a stone — 2 s daze; Binding Shot him to a stone; Snare his lane. His spears fly tip first and land on their rings.
- [ ] **[Editor]** Fight lands in 75–120 s with a Marksman build (authored 825 HP aims at ~95 s); war-cry guards vanish at 66 % and 33 %.
- [ ] **[Editor]** Known, not in 15g's table: his death dissolve still shows the unpainted atlas (M_Enemy_Dissolve).

## JG-16a — Stage 16 is a breather (2026-11-01)

- [ ] **[Editor]** DT-01 start at stage 16: 6 Frogs + 2 Pitchers; then 2 Mossguards with 2 Panthers; then 1 Mossguard, 2 Puffballs and a Pitcher; the door after wave 3. Judge it as a breather after the Warlord (121 threat vs stage 14's 128).

- JG-16b (2026-11-01): no standalone visual check; judge the healer's range-edge hiding, pulse and flee with its body in JG-16e.

- JG-16c (2026-11-01): judge the Shaman silhouette and source likeness; repaired front/back/side previews under Temp/ShamanReview and Temp/ShamanStaffReview, six-clip pose sheet at Temp/ShamanReview/poses-staff-upright.png. Agent inspected closure and poses; owner art ruling remains.

- JG-16d (2026-11-01): with the stage-17 encounter, judge lantern glow, pale-lime support ring, healed bars and haste chevrons from the game camera; approach to cancel its cast and see it flee. Automated view/pool checks passed.

- JG-16e (2026-11-02): playtest Jungle stage 17 with DT-01's test start. Judge the Shaman's likeness, range-edge hiding, reticle priority, heal/haste pulse and fleeing. Unity cast preview: Temp/ShamanReview/UnityShaman.png. EditMode 5154/5153/0/1; boot smoke 3/2/1/0, RootScope_SurvivesSceneLoad fails in unrelated scene teardown (Ranger VFX/player; earlier CoverViews). Shaman prewarm warning fixed. Stages 18–19 await JG-16f.

- JG-16g (2026-11-02): full-detail repaired source body and original texture are now in the game prefab. No decimation, atlas repaint or proportion warp; retargeted clips on source-fitted KayKit joints. Staff source correction follows as JG-16h before handover. Full-detail mobile cost unmeasured.

- JG-16h (2026-11-02): repaired full-detail body and staff now used in game, with original UVs/albedo, source-fitted rig and six retargeted clips. Judge appearance/motion at Jungle 17. Actual game-asset Blender review: Temp/ShamanInGame/Shaman_Corrected_Game.blend; Unity preview: Temp/ShamanInGame/CompleteUnity.png. EditMode 5156/5155/0/1; PlayMode run-start 1/1 pass. Full-detail mobile performance unmeasured.

- JG-16h verification clarification: the run-start test reports 1/1 passed, but errors can arrive afterward during scene teardown (CoverViews and Ranger Killshot VFX). The earlier commit body's claim that the post-smoke Console was clean was incorrect; these cleanup errors remain outside the model correction.

- JG-16f (2026-11-02): Jungle stages 18–19 scripted (178, 208 threat). Test start at 18: Shaman behind two Mossguards with Pitchers; the open crowd; a second Shaman wall with Panthers. Test start at 19: the crowd; two Shamans behind three Mossguards; the last mix; the door. Rule whether 16–19 (121 → 144 → 178 → 208) climb fairly into stage 20.

- JG-16i (2026-11-02): Shaman gait. Test start at 17 or 18 and watch the Shaman: legs step with the body (no glide), it turns to face where it walks or flees (no sideways slide or backwards run), turns back to face you when it stops or casts, and the staff stays in hand without whipping. Its Hit, Cast and Death clips still carry the old retarget's 170°+ single-frame flips (not touched here).

- JG-16j (2026-11-02): Shaman Hit, Cast and Death rebuilt (supersedes the "still carry flips" note above). At Jungle 17, hit the Shaman, let it cast near a Mossguard, and kill it: the staff should never jump out of the hand at the start of any of the three, and the cast should raise the seed above the head smoothly.

- ST-01 (2026-11-02): enemy statuses are now ids. In a run, press the debug Stun, Root and Slow buttons on an enemy and let the Shaman haste an ally: sparks, vines, frost and the haste chevron should show and clear as before, and a stunned enemy should free its binding chain.

- ST-02 (2026-11-02): the enemy bar's status row. Stage 17: debug-stun a hasted Mossguard: one stun icon over the bar, and when the stun ends the new lime hasted chevron returns. Debug-slow a Frog: frost on the body and one slow icon draining over 3 s. Check the hasted icon reads at phone size.

- ST-03a (2026-11-02): poison in core. In a run, press the new debug Poison button on an enemy: it should lose health in pulses every half second for 4 s (three stacks of 4 damage a second), show no icon yet (ST-03b), and a low-health enemy should die from it with XP paid. Pressing it again adds stacks up to five.

- JG-20f (2026-11-02): Thornheart's model. Open `Prefabs/Enemies/Thornheart.prefab` and `ThornPod.prefab` in a scene beside a Mossguard and a Pitcher bud: the tree huge with its gold heart readable from the game camera at phone zoom, the pod not mistaken for a bud. Preview the seven `A_Thornheart_*` clips on the Model (Animation window): roots dig, Root_0 slams, the crown opens on Exposed. **On a real phone:** profile stage 19 (two full-detail Shamans) and, once 20h lands, stage 20 (Thornheart ~182k tris plus ~97k-tri pods) with the Unity Profiler over USB.

- ST-03b (2026-11-03): poison drawn. In a run, debug-Poison a Mossguard: green bubbles rise from its middle, the bar shows the green drop with "3" draining over 4 s, and HP drops in steps; at death the bubbles vanish at once. Poison then debug-Stun the same enemy: the stun icon takes the bar while the bubbles keep rising. Check the drop reads at phone size beside the Shaman's lime haste chevron.

- JG-20e (2026-11-03): thorn walls in Unity. Nothing opens a wall until JG-20h, so check then at stage 20: a red strip fills along the floor before each wall, the moss-green bramble (M_SeedPod, lit; was white M_Leaf until 2026-11-03) rises out of it, the Ranger and the roll stop at a standing wall, a Rootling walks straight through, and a wall that rose on top of you lets you walk out before it turns solid. Withered walls sink in ~0.3 s. The bramble is a placeholder moss-green box; rule whether it needs a real mesh.

- JG-20g (2026-11-03): Thornheart's body. Check at stage 20 once JG-20h lands: roots dig on a spoke tell, the slam on its strip, the plant on a pod cast; the heart glows amber only after a slam rises and goes dark when it closes (never cyan); every pod gets a red ring that fills over ~6 s and vanishes when the pod is shot or bursts; from 66 % a red-edged olive band closes from 17 m to 11 m and the bite starts exactly at its red inner edge. Judge whether the slam's blow lands with the damage (clip blows were estimated at 0.4/0.5/0.2 s) and whether the band and pod rings read at phone size.

- JG-20h (2026-11-03): stage 20 is Thornheart's. DT-01 test start at stage 20: the tree stands up alone in the centre, no wave beside it, no stones. Spokes rise where warned and stop you, never a Rootling; stand on a strip and get bitten, roll through one and don't. The slam lights the heart and damage numbers double; an unshot pod grows three Rootlings, a shot one (three arrows) nothing, and the Ranger takes pods before the tree. At 66 % the ring closes and the lane inside it stays clear of spokes; at 33 % it all speeds up. Time the fight: 75–120 s (aimed at ~95 s). The door opens only once the tree and every pod and Rootling are down. Also run JG-20e's and JG-20g's stage-20 checks above.

- JG-20i (2026-11-03): the thorn wall's vine. DT-01 test start at stage 20: each spoke and the slam rise out of their red strip as a gnarled dark green-brown vine with pale thorns, laid in segments along the whole strip (no gap at either end, no stretched thorns on the 14 m slam). Judge at phone size from the game camera whether the vines read against the jungle floor and whether the segment repeat is too obvious. A risen vine stops the Ranger and the roll, a Rootling walks through, and a withered one sinks back into the floor in ~0.3 s. **On a real phone:** with the ring's four spokes and a slam standing (up to ~25 segments, 970 tris each), check the frame time holds.

- JG-20j (2026-11-03): the ring reads. DT-01 test start at stage 20, take Thornheart under 66 %: as the ring closes, everything outside its red edge gets a faint red tint, and each time it bites you (every 0.5 s while you stand out there) the tint flashes brighter and fades in ~0.35 s. Step inside the edge and the bites stop. Judge whether the tint is too strong or too faint on the jungle floor at phone size, and whether it ever hides a red spoke strip or pod ring.

- JG-20j fix (2026-11-03): the ring fits the arena. DT-01 test start at stage 20, take Thornheart under 66 %: the ring's red edge appears on the floor well inside the walls (14 m out, was 17 m on the wall line) and closes to 11 m; the red tint stops at the walls and nothing of the band or tint is drawn behind them, wherever the tree stands. Walk the tree towards a wall: the clipped side follows it. A first-time player should see where to stand at a glance — judge that at phone size.

- JG-20j scale fix (2026-11-03): the ring was drawn 3x too big (the 3x boss body scaled it), so it showed ~33 m while the bite was at 11 m. Retake the JG-20j fix check above: the red edge now sits inside the walls and the HP starts dropping exactly when you step past it, not before; pod rings are pod-sized (~2.4 m across), not ~7 m.

- JG-21e (2026-11-03): the cousins drawn. Nothing spawns a Bullfrog or a Chain bomber until JG-21f, so check then at stage 21 (DT-01). A Bullfrog crouches as a red ring fills where you stood, plays the Frog rig's Leap clip, arcs about 1.2 m up and lands on the ring as it fills; the body's shadow/collider stays on the floor. Judge whether the 1 s Leap clip lines up with the ~1.1 s crouch-and-flight. Shoot one of four bunched Chain bombers: a red-orange line runs from each blast to each bomber it lights, ~0.3 m off the floor, fading in 0.3 s; each lit bomber blinks red-orange fast (8 Hz) until it pops in turn. Judge at phone size whether the 0.15 m lines read against the jungle floor.

- JG-21f (2026-11-03): the cousins in the jungle. DT-01 test start at stage 21: wave 1 is six Bullfrogs (bigger, olive Frogs that crouch and leap onto a filling ring); wave 2 brings three Thorn pitchers (paler, larger Pitchers throwing three ringed lobs in a line) with three Bullfrogs; wave 3 four Chain bombers (pale yellow-green Puffballs; one blast lights its neighbours) with two Bullfrogs; wave 4 two Shadow panthers (near-black Panthers that pair up and lunge from two sides) with a Mossguard and two Thorn pitchers. Each should read at a glance as its parent's harder kin, never as the parent. Rule the four tints and whether 21 (threat 194, below 19's 208) is a fair step after Thornheart. Also run JG-21e's stage-21 check above. Past 21, budgeted stages draw only cousins, Mossguards and Shamans — no plain Frog, Pitcher, Puffball or Panther.

- JG-22b (2026-11-03): the stalker's model. Make the pose sheet: `PYTHONHASHSEED=0 "C:/Program Files/Blender Foundation/Blender 4.1/blender.exe" -b --factory-startup -P Tools/Blender/stalker.py -- --pose-sheet Temp/stalker-sheet.png`. Rows: Idle_B, Sneaking (the prowl), Crouching (the lurk), the punch (the strike), Hit_A, Death_A, front and three-quarter back; the last row is the Mossguard, Stalker and Shaman in black. Check it sneaks, crouches, lunges, flinches and dies without tearing, the curled tail follows the hips, and in black it reads as neither the Mossguard nor the Shaman. The leaf-green skin and dark olive bands are atlas swatches (the Frog's green, the Panther's coat); the scan's orange eyes are now cream with a dark pupil. **Rule whether the sculpt (TRELLIS seed 42) stays.**

- JG-22c (2026-11-03): the stalker's body. Nothing spawns a stalker until JG-22d (no asset yet), so check then at stage 22 (DT-01), in a phone-sized Game view. Stand still and let one sneak behind the Ranger: it crouches and fades in 0.3 s to a near-clear body (10 % alpha) with a pale leaf-green rim that keeps climbing in bands while it holds still; its health bar and status icons vanish with it, and the auto-aim ignores it. Stop beside it: it snaps back to full colour, flashes white for 0.1 s, the red-orange lane arms and it punches down it. Shoot it while hidden: it drops the cloak at once. **Rule whether the shimmer is too easy or too hard to spot** (dials on `M_StalkerCloak`: Rim Alpha Floor 0.35, Body Alpha Floor 0.1, Shimmer Speed 1.5). Also judge whether the punch lands at the end of the lane's fill.

- JG-22d (2026-11-04): the stalker in the jungle. DT-01 test start at stage 22: wave 1 is one Chameleon stalker with six Bullfrogs — the stalker should be the only new thing. Stop to shoot Bullfrogs and it should creep behind you, cloak and punch down a warned lane from behind; keep moving and it should never land a hit from the front. Wave 2 is two Shadow panthers, two Thorn pitchers and four Chain bombers; wave 3 two stalkers, two Mossguards and a Shaman (threat 218, after 21's 194). **Rule whether two stalkers behind a Mossguard wall in wave 3 is fair**, and whether its 0.45 s windup is long enough to dodge — it is under the 0.6 s floor GD §9.1 gives Lungers and Bulwarks. Also run JG-22c's stage-22 check above.

- JG-23 (2026-11-04): stage 23, "the tangle". DT-01 test start at stage 23: wave 1 is four Chain bombers with two Shadow panthers and four Bullfrogs — bombers should chain into the panthers; wave 2 is two Mossguards walling a Shaman with three Thorn pitchers firing over them; wave 3 is two Chameleon stalkers among two Shadow panthers and two Chain bombers. Nothing new should appear. Clear it and the door opens. Then rule whether 23 is a fair step up from 22 (242 threat vs 218).

- JG-24b (2026-11-04): the Thornweaver's model. Seed 42 of your three TRELLIS outputs was picked (clearest crown, most moss; 43 is darker, 44 near-black). Make the pose sheet: `PYTHONHASHSEED=0 "C:/Program Files/Blender Foundation/Blender 4.1/blender.exe" -b --factory-startup -P Tools/Blender/thornweaver.py -- --pose-sheet Temp/thornweaver-sheet.png`. Rows: Idle_B, Walking_B, Ranged_Magic_Spellcasting (the cast), Hit_A, Death_A, front and three-quarter back; the last row is the Mossguard, Shaman, Thornweaver and Stalker in black. Check it walks, casts, flinches and dies without tearing, the pale-green thorn crown rings the head (not the face), and in black it reads as none of the other three. **Rule whether the sculpt stays** (or name another seed).

- JG-24c (2026-11-04): the Thornweaver's body. Nothing spawns a weaver until JG-24d, so check then (DT-01, phone-sized Game view). A weaver about 10 m away raises its arms while its thorn crown glows lime; when the warned strip appears beyond you, a moss-green root crawls from its feet to the strip's middle in about a quarter second and is gone as the wall rises. With two weavers you can tell whose wall is whose. The weaver's body no longer glows red on the cast (the strip is the warning); say if you want that back. Kill one mid-cast: the glow stops, and a root already drawn stays until its wall rises or withers.

- JG-24d (2026-11-04): the Thornweaver in stage 24. DT-01 test start at stage 24, phone-sized Game view. Wave 1: one Thornweaver holds about 10 m off and plants thorn walls just beyond you, cutting off the retreat, while eight Bullfrogs leap in. Wave 2: two Chameleon stalkers, four Chain bombers, two Thorn pitchers, two Bullfrogs (no weaver). Wave 3: two Thornweavers pen you toward two Mossguards with two Shadow panthers and a Shaman; kill a weaver and its walls drop. Its name reads "Thornweaver". Then the JG-24c look checks above (crown, root, whose wall is whose). **Rule whether 21–24 climb fairly into Gravemaw** (194, 218, 242, 269 threat). Its priority is 7, the Thorn pod's: they never meet, so say if you want it lower.

- JG-25b (2026-11-04): the eruption's throw. Nothing spawns Gravemaw until JG-25g, so check then (stage 25, phone-sized Game view): stand in the ring when it bites — you are shoved straight out to about 1 m past its edge in a quarter second, still firing; stand with a wall or stone between you and the edge — you stop at it. Rolling through the bite: no damage, no shove.

- JG-25c (2026-11-04): the tremor and the spit. Nothing spawns Gravemaw until JG-25g, so check then (stage 25, phone-sized Game view). Each window holds one move, alternating: the first, about 0.4 s after the eruption, is a 0.8 s windup then a ring expanding from the eruption spot to 9 m — roll through the band and take nothing, stand in it and take a hit; the next window instead lobs three rocks (at you and 2.5 m either side), each with a landing ring once JG-25f sets it. Note any move that reads late or hard to see.

- JG-25d (2026-11-04): Gravemaw's phase 2. Nothing spawns Gravemaw until JG-25g, so check then (stage 25, phone-sized Game view). Bring it under half health: a 1.5 s pause, then it chases for 1.5 s instead of 2.5. Each cycle now erupts twice — the first bites and shoves you out, it stays under, and 0.6 s later a second ring (0.8 s warning) lands on where you went; only then does the window open with its one move. Each eruption opens two cracks on open ground away from you; a Frog climbs out of each a second later (no XP), at most four at once. The cracks have no look until JG-25f. **Rule whether the 0.8 s second ring is readable after the shove**, and whether four Frogs is too many.

- JG-25e (2026-11-04): Gravemaw's body. Open `Prefabs/Enemies/Gravemaw.prefab` beside a Mossguard in a scene, set Gravemaw's scale to 3 (25g's `BodyScale`), and look from the game camera at phone zoom: clearly huge; the round maw with its amber throat reads at the front; the brown, mossed hide stands off the Jungle floor. Scrub the seven clips in the Animation window (Idle, Rise, Dive, Spit, Tremor, Hit, Death): Rise comes up out of the ground maw first, Dive goes back under. **Rule whether 42's red flecks on the flanks may stay**, and whether the 11 270-triangle boss budget (crowd: 2 800) is acceptable until a phone profile.

- JG-25f (2026-11-04): Gravemaw drawn. Nothing spawns Gravemaw until JG-25g, so check then (stage 25, phone-sized Game view). Underground it is a dirt mound throwing clods that leads the eye to you; the ring lands in Danger at your predicted spot and fills over its one second; it comes up out of the ring (Rise, a dust burst, a camera thud) whether or not it bit; in its window the maw glows amber and the body warms faintly, and only then; it dives when the window shuts. Phase 2's first eruption pops up and straight back down. Cracks show a filling Danger disc with dust for the second before a Frog climbs out. **Rule whether the dirt clods (square, placeholder) and the mound read**, and whether a crack in Danger reads as "something comes out here" rather than "this hurts".

- JG-25g (2026-11-04): Gravemaw in stage 25 — the JG-25b/c/d/f checks above are now playable. DT-01 test start at stage 25, phone-sized Game view: Gravemaw alone, among four rock pillars 5.5–7 m from the centre. Walk straight — the ring lands ahead; stop or turn — it misses. Get bitten beside a pillar: the shove stops at it. The spit's rocks are lobbed KayKit rocks (~1 m) with landing rings. Phase 2: two rings, Frogs from cracks; the door opens only once the Frogs are down. **Deviation to rule on:** its walk is 2.8 m/s, not the spec's 6 — GD §6.1 says every class outruns every enemy (the Oathbound walks at 3). The tunnel runs 3× that, so a ring now reaches 8.4 m per second of warning, not 18: **rule whether it still catches a kiting player**. Fight length is set from the formula only (~95 s at 632 HP); say if it runs long or short.

- JG-26a (2026-11-04): bosses ignore crowd control. Stage 25 (Gravemaw), 15 (Warlord) and 20 (Thornheart), phone-sized Game view: a Binding shot or snare trap on the boss does nothing to it — no stun, root or slow icon above its bar, its moves keep their timing — while adds and ordinary enemies are still held. Poison still ticks on a boss. **Rule whether a boss should show anything when it shrugs off control** (now: nothing).

- JG-25h (2026-11-04): Gravemaw and cover. DT-01 test start at stage 25, phone-sized Game view. Stand behind one of the four pillars: the dirt trail runs straight through the pillar instead of snagging on it. Stand pressed against a pillar when the ring arms: the ring lands beside the pillar on clear ground, never on it, and the body rises in the open. Watch every rise across the fight, including phase 2's two rings: the body never sits inside a pillar or the ruins. The body is 1.2 m wide and open ground keeps only 1 m from cover, so **say if it ever clips a pillar's edge as it rises** (it should be pushed out within a frame).

- JG-26b (2026-11-04): the stuck Binding rope. Stage 25, phone-sized Game view: fire Binding shot at Gravemaw with a stone behind it — no rope appears and none stays; with only open ground behind it, no snap ring either. Fire it at an add with Gravemaw just behind: the rope ties the add to the boss and goes when the add's stun ends. **Rule whether the boss should show anything when the shot hits** (now: the hit and damage only).
- JG-26c (2026-11-04): stages 26–29, no new enemy. DT-01 test start at each: 26 "the clearing" (295) is a wide, easy-to-read mix after Gravemaw; 27 "the fortress" (321) puts Mossguards in front, Shamans healing behind and Thornweavers walling you in; 28 "the hunt" (345) brings Shadow-panther pairs and Stalkers from the flanks and behind; 29 "the gauntlet" (373) runs four waves, one per theme. No Frog, Panther, Pitcher or Puffball should appear, and each door opens. Then rule whether every step from 24 (269) to 29 is fair.
- JG-26d (2026-11-04): boss adds die with the boss. Stage 15, phone-sized Game view: let the Warlord call his guards, then kill him — every guard falls on the same frame with its usual death, and the door opens. Stage 20: kill Thornheart with pods and rootlings standing — all of them die at once, nothing explodes, you take no damage. Stage 25 phase 2: kill Gravemaw with crack Frogs up — they drop with it.
- JG-30a (2026-11-04): the Apex in core only. Nothing spawns `boss.apex` until JG-30f, so there is nothing to see yet; check her hunt, warned dash lane that stops at a stone, and double rake then.

- JG-30b (core only): after JG-30e/f wires the Apex, confirm the fixed ring, roll timing, 1.5 s landing punish and ringless feint -> dash at phone size. No new check before then.

## JG-30c — Apex phases (2026-11-05)

- After JG-30d–f give the Apex her body and stage-30 phase data, playtest the 66% pack (two panthers, shorter dash cooldown) and the 33% hunt (adds cleared, faster pursuit, three freshly aimed stone-stopped lanes, double ringed pounce, shorter final window). Check every warning remains readable, rolling either landing works, and a pre-hunt airborne pounce finishes during the phase beat.
- No PlayMode run for this core-only task; full EditMode suite verified. The Apex is still unspawned until JG-30f.

- JG-30d: confirm the Apex matriarch's heavier silhouette and bone scars beside a Shadow Panther at phone zoom (planned BodyScale 1.6 vs 1.1). Unity comparison on Jungle ground and all exported clip poses were inspected; controller/eye/streak wiring and stage-30 data follow in JG-30e/f.


## JG-30e — Apex presentation (2026-11-05)

- [Editor, after JG-30f wires the Apex into stage 30] DT-01 to stage 30: at phone zoom, lit-eye real pounces and dark-eye tail-flick feints read without hunting for the tell. Check the low panting, 15% brighter punish window and streak only during dash/flight.
- [Editor, after JG-30f] Aim a dash lane through a stone: the strip and the body stop at the same stone. Event/endpoint tests passed; the integrated arena check remains owed.
- [Device, deferred: no reference device] Both eyes read on a 6-inch screen in daylight.

Offscreen 540×960 portrait renders checked the real/feint contrast; these do not replace the stage-30 or device checks. No PlayMode run for this task.

## JG-30f — Apex stage 30 (2026-11-05)

- [ ] **Editor:** DT-01 start at stage 30 with the Ranger; spend the banked points. Time the full fight; check two Shadow panthers at 66%, none after the 33% beat, faster chained lanes/double pounce, stone-stopped lanes and the final win screen. Automated no-dodge session probe: 87.80 s at 33 expected DPS, base HP 1000 (durability inflated only in the probe).
- [ ] **Device:** Play stage 30 on a phone. Check all four kit stones read as stones at phone zoom, gaps stay traversable, and eye/feint/pounce/chain tells remain readable. Note anything unclear.

- 2026-11-05 MK-10c: playtest Killshot's 3 m corridor against a facing Mossguard and Warlord; ordinary arrows still block, phase shields still protect. Check the 4x arrow and wind trail at portrait gameplay zoom, including pause and stage/death cancellation.

## JG-31b — Killshot reads as a giant arrow (2026-11-05)

- [ ] **Editor, owner:** In a phone-sized portrait Game view on Jungle ground, fire Killshot through several enemies along its existing 3 m lane. Judge whether the 4x existing arrow model reads at first glance, with streaky wind behind it and a faint path trail; try horizontal, forward/back and diagonal shots. Damage remains instantaneous/event-owned; the flight is cosmetic.
- [ ] **Editor, owner:** Pause mid-flight and resume: arrow, wind particles and trail freeze together. Die/change stage during the effect, then cast elsewhere: no remaining wind or trail joining the two casts. Ordinary attacks, charge/kneel, hit/execute effects and guard/phase-shield rules retain their previous behaviour.
- [ ] **Device, deferred (no reference phone):** Judge silhouette and wind against Jungle ground on a real phone; check frame time during repeated casts (wind capped at 128 particles).

540x960 offscreen renders at the game camera's 57-degree pitch, 16 m distance and portrait FOV were inspected for side/forward/diagonal flight beside the normal arrow. These do not replace the owner's integrated Play/device checks. Full EditMode: 5655 total, 5654 passed, 0 failed, 1 existing inconclusive; no PlayMode run.

## LV-01a — Level growth (2026-11-05)

- [ ] **Editor, owner:** Play the Jungle as the Ranger and level up: the toast reads "LEVEL UP!" over a smaller "+3% HP · +2% DMG"; the HP bar's maximum rises ~2.7 and current HP rises by the same. Check the two-line toast reads in portrait (placeholder UI).
- [ ] **Editor, owner:** Quit mid-run at level ≥ 5 and Continue: max HP is 90 × (1 + 0.03 × (level − 1)), current HP is what was saved.

## LV-02a — Level cap 30 (2026-11-05)

- [ ] **Editor, owner:** Play the Jungle as the Ranger to stage 25 clearing everything: level 30 arrives with Gravemaw's death, not before stage 25. The XP strip then sits full and reads MAX; further kills add nothing.
- [ ] **Editor, owner:** Continue a save from before this change: it loads, the level is ≤ 30, and the strip reads MAX only at 30.

## LV-02b — 2026-11-05

- **[Editor]** Play Jungle to a level-up: the skill-point badge counts correctly; spend a point and check it decreases. No Overflow toast and no Console error. The normal LEVEL UP toast remains.


## LV-02c — Overflow leaves core and the modes (2026-11-05)

- [ ] Play a full-tree Ranger run: earning spare points keeps them banked, opens no empty offer and adds no extra stat bonus beyond normal level growth.
- [ ] Continue a legacy run that spent Overflow levels: nodes/pending points remain, only growth/node bonuses return, and saved HP above the new maximum clamps to it. No PlayMode run was performed for LV-02c.

## LV-02d — Marksman rank merge (2026-11-05)

- In the paused Ranger tree, check Steady Aim has 4 pips and Binding Shot 3; all Ranger + Marksman ranks fit 29 points at level 30. Check the merged descriptions and later-rank effects.
- Continue a pre-merge save holding Steady Aim 5 and/or Binding Shot 4: the missing ranks disappear, one point per rank is banked, and a second save/Continue does not refund again.

## FX-01 — No banked points past the level budget

- [ ] **[Editor]** Continue the owner's level-30 save and verify that the point badge shows 0 when the tree is full.

## FX-02 — Killshot fires on whatever is left

1. **[Editor]** A stage with 1–2 Mossguards left: Killshot auto-fires once it is off cooldown.
2. **[Editor]** An early dense wave: Killshot waits for a 3-body line.


## FX-03 — Auto-aim skips enemies behind cover

1. **[Editor]** Stand so a rock hides an enemy: the Ranger turns to the visible enemy, or holds fire if none.
2. **[Editor]** Step clear: firing resumes within a beat.


## FX-04 — Ground warnings stay above the floor

1. **[Editor]** Stage 20 Thornheart: the strangle band, pod rings and spokes stay visible across the whole arena, rocks included.
2. **[Editor]** Stages 15, 24, 25: the Warlord wedge, Thornweaver walls and Gravemaw rings/cracks are visible over the rocks.
3. **[device]** The same three bosses read at a glance on a phone.

- [ ] **FX-05** — In the Editor, start Killshot near enemies. Confirm the Ranger loses no HP during the wind-up and an Immune pop appears when a hit is blocked.


## SK-01a — Core passives, after SK-01b

- Compare the Ranger's moving and standing cadence, then land arrows while walking and rolling. Check that repeat hits refresh the speed buff, and that a stage transition clears it.


## SK-01b — Skirmisher path

- In the Editor, use DT-01 at stage 12. Check that Marksman and Skirmisher both show at level 11, then choose Skirmisher. Learn Running Shot and compare moving and standing cadence. At level 14, learn Hit and Run, land a hit, and check the speed burst and cyan-rimmed status icon.

## SK-02 — The Ranger shoots on the run

- [ ] **Editor:** Take Running Shot on the Skirmisher. With a target to the side, strafe and check that the Ranger aims and releases while its legs keep running. Run away and check the backpedal shot. With no target, check the normal bow-carry run.

- **SK-03b [Editor]** Stage 12, Skirmisher, Ricochet taken. Cast on a group of at least three enemies. Confirm the Ranger releases while moving, the bright arrow hits three enemies with two cyan-white bounce sparks and an ordinary final impact, and a separate enemy 6 m from the group is skipped.

- **SK-04a** — After SK-04b, playtest Second Wind at level 14. Verify the shorter cooldowns, one guarded hit after a roll, and two back-to-back rolls with sequential recharge at rank 3.

- **SK-04b** — Choose Skirmisher at level 14 and learn Second Wind 3. Roll twice and watch both pips empty and refill one at a time. Roll into a Frog's bite and check that Dodged appears with no HP loss, then the next bite lands.

- **SK-05b [Editor]** Learn Whirlwind on the Skirmisher at level 17. Keep running with three enemies within 6 m. Confirm two upper-body spins, two cyan swirls at the launch positions, and arrows hitting enemies around the Ranger.

- **SK-06b [Editor]** — Stage 21+, level-20 Skirmisher with Storm Run: at five enemies, check the cyan body wind, the roll trail and ring with arrows at enemies in range, and the faster roll refill. At rank 1 the wind should fade after 6 s.

- **SK-07 [Editor]** — Choose the Skirmisher in play. Check the pale silver-cyan trim and bow, the slightly brighter matching arrow trail, and the KayKit hip quiver during movement and rolls. Compare with the Marksman at a glance.


## SK-08 — Skirmisher retune

1. **[Editor]** Skirmisher, Running Shot rank 4: strafing fires visibly faster than standing.
2. **[Editor]** Whirlwind and Storm Run learned, one enemy in reach: both cast.

## EA-01c — The Echo Archer authored

- **[Editor]** DT-01 at stage 12. Confirm the tree shows Marksman, Skirmisher and Echo Archer.
  Choose Echo Archer and learn Echo Arrow. Every fourth basic arrow should be followed by an
  ordinary-looking echo 0.15 s later.

## EA-02 — Shades drawn, Mirror Image authored

- [ ] Editor: At stage 12, choose Echo Archer and take Mirror Image. Check that the smoky cyan copy reads apart from the Ranger, shoots its own target, and fades after 6 s.
- [ ] Editor: With rank-one Echo Arrow, check that every fourth arrow is followed by a smoky cyan one.
- [ ] Device: Check for frame drops with three shades and the Ranger shooting.


## EA-03a — Decoy Roll in core

- [ ] Editor, after EA-03c authors the skill: roll near a boss and its adds. Check that the adds turn toward the roll's starting point while the boss keeps its aim on the Ranger.


## EA-03b — Fading Burst in core

- [ ] Editor, after EA-03c authors the skill. At rank 3, let a shade expire near a boss and its adds. Check the burst and slow on nearby targets and the shorter slow on the boss. Replace or clear a shade early and check that it fades without bursting.


## EA-03c — Decoy Roll and Fading Burst drawn and authored

- [ ] Editor, Jungle stage 16. With both passives, roll and check that a low-bow shade pulses at the start point and enemies turn toward it. Roll again as soon as possible and check that no second shade appears. At stage 15, check that the Warlord ignores the decoy.
- [ ] Editor. With Fading Burst learned, let a Mirror Image shade expire. Check the 3 m flash and damage on nearby enemies. At rank 3, check the pale edge and slow.

## EA-04b — Crossfire drawn and authored

- [ ] Editor, Jungle stage 18. With Mirror Image and Crossfire learned, check that two new shades appear, heavy arrows from every shade meet at the target from different sides, and the two new shades fade after one second.

## EA-05b — Hall of Mirrors drawn and authored

- [ ] Editor, Jungle stage 20. Learn Hall of Mirrors. Check the overhead bow raise and the rising ring, walk out while the four shades keep shooting, and watch them fade after 5 seconds.
- [ ] Device. At rank 3, check for a frame drop while six Hall shades and the Ranger are shooting.

- [ ] **EA-06 [Editor]** Choose the Echo Archer. Check that trim, bow and trails read smoky deep cyan at a glance against the Marksman and Skirmisher, and that the shades still read apart from the hero.

## Fix — lured Mossguard shield

- [ ] Editor, Jungle stage 17–19 (Mossguards), Echo Archer with Decoy Roll. Roll past a Mossguard so it turns to the decoy. Check that the Ranger shoots its back at once and the arrows land; from in front they are still blocked.

## Oathbound melee playtest (2026-11-07)

- [ ] Menu → heroes: the Ranger is first and the Oathbound second; both are Choose, not priced.
- [ ] Play Jungle 1–15 as the Oathbound. Note: does melee survive spitters, chain bombers, Thornweaver walls and the Warlord? Does touching enemies hurt? Does the 12-node tree open and take points?
- [ ] Report: fun / survivable / hopeless — this decides Knight vs Necrophos.

## Oathbound 3 m sweep playtest (2026-11-07)

- [ ] The 8 m test played ranged and too strong. Replay Jungle 1–15 as the Oathbound with the 3 m, 120° sweep: you must step in to hit.
- [ ] Report: too strong / about right / too weak, and what killed you. HP, damage and the Charge are unchanged on purpose.

- BM-02a (2026-11-07): Jungle stage 1 as Beastmaster. Walk while throwing and check that the legs keep moving, the hand axes hide and return, and a Frog takes about three throws. The 8 m flight is covered by core tests; the visible flight comes with BM-02b.

### BM-02b — Axes and the Mark drawn

- [ ] Editor: Throw into a crowd of Frogs. Check both flight passes, the spin, the cyan trail and the turn flash. Check that each struck Frog loses the glyph 4 s after its last hit.
- [ ] Device: Check the claw glyph over a Frog and a Panther at phone zoom.

- BM-03c: when the Hound is drawn, check spawn placement beside the Beastmaster after the arena teleports him at run start and at a stage change.

- BM-03b: on Jungle ground in the Editor, place the Hound beside a Panther and a Shadow panther. Check that its upright silhouette, pale coat and cyan collar read as the player's at a glance.

- BM-03c: in Jungle stage 3, watch the Hound follow at heel, chase a marked frog, bite about once a second, and return after the wave. Check the cyan bar and the spawn beside the player on opening and crossing.

- [ ] **[Editor]** BM-04, stage 5: check that a Frog the Hound bites turns and fights it, a third Frog keeps coming at the player, and a Spitter never turns.

## BM-05a — Hound survival

- [ ] In a Beastmaster run, let melee hunters damage the Hound. Confirm it stops biting below 35% HP, runs back at full speed, heals near you between waves, and resumes hunting at 80% HP.
- [ ] Let the Hound fall. Stand within 2.5 m, step away partway through, and return to confirm the two seconds of rescue time carry over. Confirm it rises at half HP. On another fall, leave it behind and confirm the next stage starts with a full-health Hound.

### BM-05b — Hound heel, fall and rescue

- [ ] **Editor** — Let the Hound fight three frogs alone. Below 35% HP it runs back, heals at heel and goes back in. Let it fall, check the cyan ring, then kneel beside it for 2 seconds and watch it get up.
- [ ] **Device** — In a crowd at phone zoom, check that the fallen ring and pulsing cyan health bar are readable.

- [ ] BM-06a, after BM-06b authors Wild Swap. In a Beastmaster run, press Space with the Hound on the far side of cover and check that both land at the other's start. With a fallen Hound, check that only the player leaps and rescue starts half done.


## BM-06b — Wild Swap leaps

- [ ] Editor — Swap with the Hound inside a frog pair. Beastmaster lands in the fight, the Hound lands behind him, and the frogs turn back to him. Both stay visible and the camera follows Beastmaster without a cut.
- [ ] Editor — Swap to a fallen Hound. Only Beastmaster leaps, he lands on the body, and the rescue ring fills to half.
- [ ] Device — Keep the hero in sight through the full swap.

### BM-06c — Wild Swap streak and icon

- [ ] **[Editor]** Swap as the Beastmaster. Check that the cyan streak joins the two landing points and vanishes within a blink.
- [ ] **[device]** Check that the Beastmaster's swap glyph reads at thumb size and the Ranger still shows the roll icon.
- [x] **[Editor playtest]** Before the Beastmaster tree, run the Jungle and check how often the Hound goes down and whether its 20 s self-revive keeps it available often enough. The revive time is the tuning lever.


## BM-07a — Feral Bite and light enemies

- [ ] **[Editor check]** Once BM-07d wires the node, learn Feral Bite and check that the third bite on a Frog shows stun stars and the stun bar icon. Check that a third bite on a Bullfrog shows neither.

- [ ] BM-07c (once Pounce is authored): In the Editor, cast from the arc and in Auto. Check that the trigger label reads in English and Pseudo, a light enemy is knocked down, and a Bullfrog or boss stays upright.

- **BM-07d [Editor]** — Start Beastmaster at stage 8 with DT-01 and banked points. Learn all nine nodes in tier order. Check Pounce appears in the arc with Auto on. Mark a frog 4 m from the hound and check the hound arcs and lands on it. Check that Quick Swap slows frogs near the landing.


### BM-07e — Quick Swap roar

- **[Editor]** Learn Quick Swap and swap into frogs. Check that the hound howls on landing and the cyan ring covers exactly the slowed frogs.
- **[Device]** Check that the ring reads at a glance on a phone and disappears within half a second.


## BM-08 — The Beastmaster is the Jungle's reward

- [ ] **Editor:** On a fresh profile, open Heroes and check the Beastmaster card for its padlock, Apex deed and 5,000 Shard price. Use DT-01 to start Jungle stage 30, defeat the Apex, and verify the Beastmaster is unlocked.

- **PL-01b [Editor]** DT-01 at stage 12 with points. Choose Packleader, learn Pack Hounds rank 1, then rank 3. Check that the first and second smaller hounds have cyan bars and heel and fall like the lead Hound.

- [ ] **PL-02b [Editor]** DT-01 at stage 12: learn Howl, let a hound drop below half: Howl fires on its own,
  bars climb, bites quicken for 4 s (no howl animation or pulse until PL-02c).


## PL-02c — Howl drawn

1. **[Editor]** Let a hound drop below half: every hound howls, the pulse rolls out, the hounds
   glow for 4 s, bars climb.
2. **[device]** The pulse reads at a glance and does not hide enemy tells.

## PL-03 — Pack Tactics and Thick Pelts

- Choose Packleader in a Beastmaster run. At Lv 14, check that both passives unlock and each row shows three ranks.
- At Pack Tactics rank 3, watch two hounds bite a common target. Check that an ordinary enemy is slowed and a boss is immune.
- At Thick Pelts rank 3, let the lead and a pack hound fall. Check that each rescue takes about 1 s while you stand nearby.

## PL-04b — The hawk's model on its own rig

1. **[Editor]** At camera height over Jungle ground: a bird, readable, the cyan bands visible.

## PL-05b — The boar's model

1. **[Editor]** A boar beside a Frog and a Panther: low, heavy, tusked, cyan-striped, nothing like an enemy.

## PL-04c — Hawk drawn and authored

1. **[Editor]** Learn Hawk at 17: it circles, dives on marked frogs, stuns them briefly, leaves after 8 s.
2. **[device]** The hawk and its shadow read at phone zoom.


### PL-05c — Stampede drawn and authored

1. **[Editor]** Learn Stampede at level 20 in a crowd. At rank 1, six boars run the crowded line and frogs tumble. At rank 2, nine boars run the line.
2. **[device]** Check that frame time holds with twelve boars and a full wave.

### PL-06 — The Packleader's look

1. **[Editor]** Choose Packleader at 11: the hero (arms and chest) and the hound (flanks) take cyan stripes; a pack hound learned later arrives striped; a non-Packleader run shows none.

### BT-01 — Two axes at once, Swift Hands

1. **[Editor]** Beastmaster, stage 1: both axes leave together, fanned slightly, about every 1.2 s, and nothing is thrown while the stick is held. Axes already out still come home.
2. **[Editor]** Take Swift Hands (was Third Axe): throws come visibly faster (about 1 s) and the axes are back in time. The throw now leaves on the swing's first frame (damage frame 0), so check the throw animation still reads.

### BT-02 — Axes stop at cover

1. **[Editor]** Beastmaster on a Jungle stage with stones: an axe thrown at a stone turns at the stone and flies home through it; none is ever left behind. An enemy standing behind a stone is not aimed at (he throws at an enemy in the open instead, or not at all).

### BT-03 — Animals hunt the whole arena, your last mark first; the hawk climbs back

1. **[Editor]** Beastmaster: the hound runs to an enemy across the arena, however far from you. With two marked enemies, hit the other one: the pack switches to it at once.
2. **[Editor]** Hawk (Packleader 17): after each dive it rises back to its circle over about 0.4 s instead of snapping.

### BT-04 — The pack's formation: slots beside him, spacing, eased following

1. **[Editor]** Beastmaster with two pack hounds (Packleader 11), no enemies about: they stand right, left and behind him, never stacked.
2. **[Editor]** Jiggle the stick: the pack does not twitch round; walk off: they trail and ease into their slots as you stop.

### BT-05 — Wild Swap lands him exactly where the hound was

1. **[Editor]** Swap with the hound across a crowd: he lands on its spot, the hound on his.

### BT-06a — Frenzy in core; Howl heals only

1. **[Editor]** Packleader 11, let a hound drop under half: Howl heals and the hounds howl, with no cyan glow and no faster bites (Frenzy is not castable until BT-06b).

### BT-06b — Frenzy authored at Lv 20 and drawn

1. **[Editor]** Packleader at Lv 20, take Frenzy: in a fight it fires, every standing animal glows cyan with the cyan chevron icon over its bar; they bite and run faster; the icon and glow end with the buff (8 s, 10 s at rank 2) or when it falls.
2. **[Editor]** Howl's tree text reads heal-only (20 / 30 / 40 %, cooldown 11 s).

### BT-06c — Stampede's code removed

1. **[Editor]** Packleader run to Lv 20: Frenzy only at the slot; no console errors and no missing-script warnings when the Run scene loads.

### BT-07a — The boar in core

1. **[Editor]** Packleader at Lv 14 with Pack Tactics ranks: a fight plays exactly as with no Lv-14 pick (no shared-bite bonus or slow); no console errors. The boar itself is not visible until BT-07b.

### BT-07b — The boar drawn and authored

1. **[Editor]** Packleader at Lv 14, take Boar: the boar (cyan flank stripes, cyan bar) stands back from the fight and spits green globs with a thin cyan trail; a small green splat where one hits; stones stop them with no splat. No console errors.
2. **[Editor]** On a phone-sized Game view the glob never reads as the Shaman's lime or an enemy shot.
3. **[Editor]** The boar's clips read right: Prowl walk, Idle, Lunge (2× speed) as the spit, Death as the fall, Crouch as the get-up and the howl. If Lunge or Crouch reads wrong, that is the out-of-scope animation pass.
4. **[Editor]** A saved run holding Pack Tactics ranks (v7) continues holding the same Boar ranks.

### BT-08 — Bond Barrier

1. **[Editor]** Beastmaster, swap: a pale (not cyan) bubble on him and an HP-bar segment for ~3 s; the Bulwark's cyan shell does not appear.
2. **[Editor]** Swap into Frogs: HP holds until the bubble pops (a flash and swell); once it times out it fades, no pop.
3. **[Editor]** With Quick Swap the pop pushes Frogs ~2 m, the Warlord not at all.
4. **[Editor]** Bubble size/height on his body reads right at phone size (child `BondBubble`, sized to the Bulwark shell).

### BT-09a — Axe pair closes; swap harmless

1. **[Editor]** Beastmaster vs a Frog at 6–8 m: every throw's two axes both hit it on the way out (two hit numbers per throw).
2. **[Editor]** Swap through a pack: no one is hit or pushed. With Quick Swap, a barrier break still shoves Frogs ~2 m.

### BT-09b — Guard judges the source

1. **[Editor]** Stage 17–19: stand in front of a Mossguard while the hound bites its back. Its HP drops.
2. **[Editor]** Stage 15 Warlord: the same from behind. During a phase change nothing lands.

## LS-01 — Landscape and bounded camera (2026-11-09)

- [ ] [Editor] 2400×1080, Jungle stage 1: gate visible from the start, no sideways pan.
- [ ] [Editor] Same resolution, stage 5: move north and south to check the 2 m limits. At the east and west walls, check that horizontal framing stays centred on the current square arena.
- [ ] [Device] Flip the phone between landscape orientations and verify the game follows. Hold it upright and verify it stays in landscape.


## LS-02 — Wide Jungle arenas (2026-11-09)

1. [Editor] At 2400×1080, start stage 1. Check that the whole Hollow fits and the gate is on the right.
2. [Editor] Walk the Hollow and Clearing perimeters at stages 1 and 5. Check that the walls are closed and the dressing covers every edge.
3. [Editor] Clear stage 5 and walk to the east gate. Check that stage 6 loads.
4. [Editor] Use DT-01 at stages 10, 15, 20, 25 and 30. Check that boss cover is inside the floor and that Thornheart's ring reads at the north and south walls at stage 20.


## LS-03 — Remaining arenas go wide

1. **[Editor]** At 2400×1080, run Descent through Pillars and Tiered. Check wide framing and cover clearance, then reach each east gate.
2. **[Editor]** Open `Arena_Courtyard`. Check that the walls close around the arena and dressing runs all the way around.

## SF-01 — Clear guide

1. [Editor] Clear stage 1. Check roughly 1 s of slow motion, a beam visible from the west wall, and a floor trail that follows the hero around cover.
2. [Editor] Idle for 4 s at the gate. Check that both guides pulse faster and brighter, then calm when you move.
3. [Editor] Level up on the last kill. Check that the tree freezes the run and the slow-motion beat finishes after the pick.
4. [Device] Check the guide is readable in landscape.

- **LS-02 / LS-03 reverted (2026-11-09).** Their arena checks (wide Hollow/Clearing, Descent and Courtyard west-to-east) are void. Play stage 1 and stage 5: the Hollow (24 × 24) and Clearing (36 × 36) are square again, start south, gate north, and the landscape camera stops 2 m past their walls.
- **LS-01 camera bound reverted (2026-11-09).** The camera follows the hero freely again; ignore every "stops 2 m past the walls" check (LS-01's and the line above). Play stage 1 in landscape: the camera follows as it did before LS-01; the phone still turns sideways.


### SF-02 — Entry

1. **[Editor]** Cross a gate. Check the cyan-white flash covers the black fade, the hero walks in from the south, the door drops, and the wave starts after the beat.
2. **[Editor]** Repeat as Beastmaster. Check the pets arrive inside the wall and follow the hero.
3. **[Device]** Repeat on a phone in landscape and check the flash, entry, door and wave timing.


## SF-03 — The Grove

- [ ] **Editor** — Use DT-01 to check stages 1–6. The arena changes on every stage.
- [ ] **Editor** — Use seeds that place stages 10, 15, 20, 25 and 30 in the Grove. Check that the boss stones and Thornheart’s 14 m ring sit inside the walls.
- [ ] **Phone** — Check the stage transition into the Grove in landscape. Confirm that the greener ground and canopy distinguish the room and that the south entry and north gate stay readable.


## SF-04 — Portal gate

- [ ] **Editor** — Clear a stage. Look for a cyan oval portal at the north gate with a turning inner ring and floor glow. Check that the beam and floor trail are absent.
- [ ] **Editor** — Stand still for about four seconds. Check that the portal swells and pulses faster.
- [ ] **Editor** — Walk through the gate. Check for the flash and the hero walking in from the south, with no door or slab dropping behind them.
- [ ] **Phone** — From the far end of the arena, check that the portal reads as the way out at first glance.


## SF-05 — Stage arrival card

- [ ] **[Editor]** Start a run. As the flash clears, STAGE 1 fades in, holds for about 1.5 seconds, then fades out.
- [ ] **[Editor]** Walk through a gate. STAGE 2 follows the same timing and the joystick still works under the card.
- [ ] **[device]** Check that the card is readable on a landscape phone and stays clear of the hero.


## SS-01 — The first Sunscar arena

- [ ] [Editor] In DT-01, cycle to the Sunscar and start stage 1 with the Ranger. Check the golden sand and sandstone, check that scenery has no cyan, walk from the start to the north portal, then pause and quit. Check that no enemies spawn.
- [ ] [Editor] Check that the Places tab keeps the Sunscar locked until the Jungle is finished.


### SS-02 — Sunscar sandstorm

1. **[Editor]** Start Sunscar through Test Start. Walk from entry to both edges and toward the north gate. Check ground drift, a clear radius around the Ranger, a clear gate area and a readable STAGE card. Compare with Jungle and Descent.
2. **[Editor]** Inspect the Frame Debugger and Profiler. Expect one particle renderer with no new lights or managed allocations in the update. Verify the ground pass draws before transparent combat cues.
3. **[device]** On a landscape phone, check that the pale drift reads at first look and that the hero, telegraphs, enemies, projectiles, portal and STAGE card stay readable. Recheck with live Sunscar combat when it lands.

### SS-03 — Sunscar quicksand patches

1. **[Editor]** Start Dunes via DT-01 and cross all three patches. Check that the static patches read as damp ground scenery, that cues and movement read normally, and that the sandstorm draws above them.
2. **[device]** In portrait at play zoom, check that the soft edges stay subdued and clear of entry, start and portal. Profile the added draws and GPU time.

## SS-04b — Scorpion model

- [ ] [Editor] Preview all six clips on Scorpion.fbx. Check that the Windup tell reads and Skitter plants its alternating tripods without sliding at 2.2 m/s.

## SS-04a — Scorpion core

- [ ] [Editor, after SS-04d] Start the Sunscar with DT-01. Watch a pack fan out once and close. Circle or sidestep during the tail tell to check that the strip stays on its committed bearing and the strike misses outside it.

## SS-04c — Scorpion body (after SS-04d)

- Start the Sunscar with DT-01. Check Skitter, the stinger tip and strip during locked wind-up, then sidestep the strip and watch the strike and recovery. Kill during wind-up and check that the tell goes dark, including on pooled reuse. Check readability in portrait on device.


## SS-04d — Sand Scorpion in the Sunscar

- **Editor** — Use DT-01 to start the Sunscar at stage 1. Watch the scorpions fan out before closing.
- **Editor** — Verify that the stinger and red-orange ground strip are the only warm parts of the wind-up tell.
- **Editor** — Sidestep the strip to avoid the hit and punish during the 0.8 s tail-down recovery.
- **Editor** — Clear the waves and check that the cyan portal opens. Check body readability against Dunes sand at phone size.
- **Device** — Check that the strip and stinger tip read at first glance on a phone.

- **SS-06b [Editor]** Preview each clip on Beetle.fbx. Check that Aim exposes the rear vent from the game camera and that planted feet track the ground at 2.8 m/s in Walk.


### SS-06d — Bombardier beetle in the Sunscar

1. **[Editor]** DT-01, Sunscar stage 2: beetles walk in to about 12 m, plant in clear air and swing their rears round slowly.
2. **[Editor]** Each wind-up lights the vent; a red-orange glob lobs at where the hero stood, under a red-orange ring.
3. **[Editor]** Standing still is hit; any step clears the ring.
4. **[Editor]** Closing to ~5 m and circling: the vent lights and goes out with no glob, again and again.
5. **[Editor]** Vent, glob and ring read over quicksand and through the storm; nothing else on the beetle is warm.
6. **[device]** Vent, glob and ring read at first look on a phone.

- **SS-07b [Editor]** Play the brood clips in Unity. Check Skitter foot contact at movement speed and watch the sac during Windup.

## SS-07d — The brood in the Sunscar

1. **[Editor]** DT-01, Sunscar stage 4: a fat, slow scorpion with a pale brood sac fans in and strikes into a large red-orange strip; one sidestep clears it.
2. **[Editor]** Killed, its hump swells and pulses twice, then three scorplings land round it and come from three sides.
3. **[Editor]** Killed at ~10 m, the scorplings cross open sand and die to single arrows before they reach the hero.
4. **[Editor]** The portal opens only after the last scorpling dies.
5. **[Editor]** Sac, swell and scorplings read through the storm; nothing cyan.
6. **[device]** Sac, swell and scorplings read at first look on a phone.

- SS-08a (after SS-08d): At Sunscar stage 6, hold in the lane for a short recoil, sidestep the next lane for a long recoil, and watch the viper circle in alternating directions between strikes.

- **SS-08b [Editor]** Preview Viper Coil from above and verify that Sidewind keeps the head steady.

## SS-08d — Sidewinder Viper in Sunscar

1. [Editor] Use DT-01 to start Sunscar stage 6. Watch vipers slither in and stop about 8 m out, in clear air through the storm.
2. [Editor] Check that the body coils into an S as the red-orange strip runs 12 m through the hero. Sidestep it, then try backing away.
3. [Editor] Compare the roughly 2 s stretched recovery on a miss with the roughly 1 s recoil on a hit.
4. [Editor] Watch each viper circle the hero between strikes and alternate the direction of its sidewind.
5. [Editor] Check that the strip reads over quicksand and through the storm, and that the viper has no warm or cyan accents.
6. [Device] Check that the coil and strip read at first glance on a phone.

## SS-05b — Jackal model

- [Editor] Review the Jackal pose sheet at the game camera angle. Check the ears and snout, the kilt across both thighs in Walking_B and Walking_Backwards, and the sling at handslot.r. The Death_A row uses frames before KayKit's weapon drop.

## SS-05c — Jackal body

- [Editor / device] Playtest with SS-05d's Sunscar stage 8 steps once the Jackal is in the roster.

## SS-05d — Jackal Slinger in Sunscar

1. [Editor] Start Sunscar stage 8 with DT-01. Check that jackals stop about 12 m out, in clear air through the storm.
2. [Editor] Watch the glowing stone whirl during wind-up. Check that the red-orange circle lands up to 3 m ahead of a running hero and under a still hero.
3. [Editor] Turn or stop to clear the circle, then run straight to check that the stone hits.
4. [Editor] Rush within about 8 m. Check that the jackal backs away for about 3 s with no throw and can be caught and killed.
5. [Editor] Check that the circle reads over quicksand and through the storm and that only the jackal's stone uses warm colors.
6. [Device] Check that the circle and stone read at first glance on a phone.


## SS-09c — Glassback model

- [x] [Editor] Owner approved the turnaround before rigging.
- [ ] [Editor] Preview Glassback's Open clip from above. At frame 20 both wing cases should part clearly.

## SS-09b — Glassback reflection

- After SS-09e, use DT-01 to start Sunscar stage 9. Fire rapidly into the shining shell and check the bolt cadence. Compare standing still, stepping out of the landing ring, and rolling through the impact. Check that a pet bite produces no bolt.


## SS-09d — Glassback body

After SS-09e, use DT-01 at Sunscar stage 9. Check Idle, Walk, Bite, Hit and Death on the unscaled rig. Target a glassback through Glint, Shine and Open. Check that the white rim ramps, shimmers and switches off at Open, and that a reflected ivory shard and its danger ring stay readable through the storm. Despawn a shining glassback and check that its reused body starts dark.


## SS-09e — The glassback in the Sunscar

1. **[Editor]** DT-01, Sunscar stage 9: glassbacks walk in and bite. One the hero is not aiming at never glints.
2. **[Editor]** Targeted within 12 m: the shell brightens for half a second, then blazes white for 2 s and takes no damage.
3. **[Editor]** Firing into the shine sends pale shards back, each into a red-orange ring at most every 0.4 s. A step dodges them, and holding to switch Auto off stops them.
4. **[Editor]** The Beastmaster's pets biting a shining one take no bolts.
5. **[Editor]** After the shine the wing cases lift for 1 s and hits land double. About 4 s later it can shine again.
6. **[Editor]** Shell, shards and rings read through the storm. Nothing on it is cyan or blue.
7. **[device]** The glint reads at first look on a phone in time to lift a thumb.

## SS-10a — Antlion core

- After SS-10c–d, use DT-01 to start Sunscar stage 11. Check the ripple tunnels through enemies and cover and the antlion emerges at the locked ring. Test beside a rock and check the full ring and the surfaced body clear it.
- Stand inside the ring for one hit, then walk out or roll through the eruption and check that the hero takes no damage. With Beastmaster, check Bond Barrier absorbs the hit and a hound in the ring stays unharmed.
- Check aim and tap focus skip the ripple, and that the surfaced antlion takes hits for 2.5 s before digging. Root or stun it during that window and check that the window extends by the hold.

## SS-10b — Antlion model

- [ ] **[Editor]** Preview Antlion's DigIn and Erupt clips from above. Check that the body disappears below the ground plane, then rises back through it and snaps its jaws.


### SS-10c — Antlion body

- [ ] **Editor, after SS-10d.** Start Sunscar stage 11 with DT-01. Check that DigIn leads into the moving mound and fading trail, the body and health/status UI hide underground, and the locked ring and swirl stay visible over the storm. Step clear once and stay inside once. Check the sand puff, Erupt, Surfaced and health/status UI on the return to the surface, and check that death clears the effects.
- [ ] **Device, after SS-10d.** Check that the ripple reads against the Dunes and the eruption ring gives time to step clear.



## SS-10d — Antlion in the Sunscar

1. **[Editor]** DT-01, Sunscar stage 11: antlions dig in at once, and a ripple crosses the sand toward the hero's back.
2. **[Editor]** Standing still: a red-orange ring and a sand swirl under the hero, and if the hero stays, a bite. Stepping out clears it.
3. **[Editor]** Walking: the ring lands where the hero was and misses.
4. **[Editor]** Underground it is never auto-aimed. Surfaced it sits 2.5 s and can be shot and stunned, then digs in.
5. **[Editor]** Against a rock: the ring rises on open ground, never in cover.
6. **[Editor]** The ripple and ring read through the storm. Nothing on it is cyan.
7. **[device]** The ripple reads at first look on a phone, and the ring is seen in time to step.

### SS-11a — Jackal priest mend
- After SS-11c–d, use DT-01 to start Sunscar stage 14. Wound two allies and confirm the priest plants, faces and mends the more injured one. Let an ally reach full HP, die or move beyond 12 m and watch the beam end.
- Break a beam with a hero hit, a pet bite and poison. Check the 2 s break followed by the 3 s cooldown. Close inside 4 m and check that the priest flees with the ordinary cooldown.
- In Jungle stages 17–19, check that a Moss Shaman still pulses its area heal and haste.


## SS-11b — Jackal priest model

- [x] [Editor] Owner approved the unrigged turnaround facing glTF +Z.
- [ ] [Editor] Review the six-clip pose sheet. Check the grip through every clip, including the held hand offset through Death_A, and the robe hem during Running_A.


## SS-11c — Jackal priest body

- [ ] [Editor] Open `JackalPriest.prefab`. Check the staff's grip in `handslot.r` (rotation was left at identity, not eyeballed) and that the `Glow` empty sits at the sun disc.
- [ ] [Editor] Preview `AC_JackalPriest`: Locomotion blend (Idle/Walk/Run at 0/1.2/3.2 m/s) and the spellcasting loop on `Mending`. In play, from SS-11d, check the beam reads lime over the storm, the disc glows, and a broken beam flickers twice then goes off.


## SS-11d — Jackal priest data

- [ ] [Editor] DT-01, Sunscar stage 14: the pale-robed priest stays back, behind another enemy, and never attacks.
- [ ] [Editor] Hurt an enemy near it: a lime beam runs from the sun disc to the most hurt one, and its health climbs.
- [ ] [Editor] One arrow on the priest snaps the beam with a flicker, and it does not mend again for a few seconds.
- [ ] [Editor] Rushing it makes it run. The auto-aim takes it first whenever it is in range and in sight.
- [ ] [Editor] The beam reads through the storm. Nothing on it is cyan or gold.
- [ ] [device] At first look on a phone, the priest reads as different from the slinger, and the beam shows who is being healed.
- [ ] [Editor] Check PriestMendView gets its ally id through the pooled EnemyViews in a real run (only tested with a hand-built pool), and the body scale (authored 1; the Moss Shaman uses 1.27).

## SS-12b — Cobra model

- [ ] [Editor] Drop `Cobra.fbx` on Sunscar sand: at rest the folded hood's front edge sits up to 0.1 m under the ground, and in `Rear` 0.05 m. It should read as tucked into the sand, not cut off.

### SS-12c — Cobra body and Poison HUD, deferred to SS-12d

- [ ] Editor, DT-01 Sunscar stage 16 after roster wiring. Check the hood, warning fan and locked spit through the storm, including a rock clipping the fan and killing the cobra during Rear.
- [ ] Editor and device. Take two spits inside 4 s. Check the pale-violet drop, stack count and timer, HP ticks without flinch or vibration, and clearing on the Space move.


## SS-12d — Spitting cobra in the Sunscar

- [ ] [Editor] DT-01, Sunscar stage 16. Cobras hold about 8 m and back away when rushed. Walking away keeps them out of spit range.
- [ ] [Editor] Stand still until a cobra closes and rears with its hood spread. Check the red-orange cone lasts about 0.7 s and that stepping back beyond its tip or rolling avoids the spit.
- [ ] [Editor] Take a hit. Check the pale-violet Poison drop, quiet HP ticks without flinch, and two stacks after a second hit within 4 s.
- [ ] [Editor] Check that the Ranger roll, Oathbound charge and Beastmaster swap each clear every Poison stack.
- [ ] [Editor] Put a rock between the hero and a rearing cobra. Check that it clips the cone and blocks the spit.
- [ ] [Editor] Check that the cone and spray read through the storm and the cobra has no cyan, gold or green.
- [ ] [Device] Check that the cone reads at a glance and the violet drop reads as Poison.

- **SS-13a, after SS-13d** — Start Sunscar at stage 18 with DT-01. Step inside 6 m to force a
  flee and land a hit on the 2 s channel to interrupt it. Let a fresh channel finish, walk out of
  the pull, and roll through the funnel. Kill its caller and check the funnel is harmless as it
  collapses. Advance the stage while a tornado is up and check that it clears.


## SS-13c

- With SS-13d, use DT-01 at Sunscar stage 18. Watch the staff raise and the sand spiral. Interrupt a channel with a hit and look for the short scatter.
- Let a tornado rise and chase the hero. Check the red-orange ring through the funnel and sandstorm, then kill its caller and watch the ring drop and the funnel collapse.

### SS-13d — Storm Caller at Sunscar stage 18

1. **[Editor]** Use DT-01 to start Sunscar at stage 18. Callers hold about 12 m and flee inside 6 m.
2. **[Editor]** Watch the caller plant and raise its staff as sand spirals for 2 s. Interrupt it with one arrow and check that the spiral scatters without a tornado.
3. **[Editor]** Let a channel finish. A dark ochre funnel rises 2 m in front of the caller on a fully visible red-orange ring. Walk away to outpace it.
4. **[Editor]** Stand inside the ring to check quiet HP ticks and a gentle pull, then walk clear. Roll through it to check damage immunity.
5. **[Editor]** Check that the funnel crosses cover and enemies freely, leaves enemies and pets unharmed and unmoved, and stays out of auto-aim.
6. **[Editor]** Check the two-funnel arena cap and kill a caller to see its funnel collapse immediately.
7. **[Editor]** Check that the funnel stands out against the sandstorm and that the caller wears neither cyan nor gold.
8. **[Device]** Check that the ring and funnel read immediately at phone size.

- **SS-14a (after SS-14d):** Start Sunscar stage 22 via DT-01. Check that auto-aim skips the circling vulture, a sidestep clears its locked strip, and it can be hit during the two-second landing window.

- **SS-14c (after SS-14d):** From DT-01, start Sunscar stage 22 and check the climb fade, wing-shaped shadow and dive tell over the storm, landing and grounded health bar. Repeat the shadow and tell readability check on device.


### SS-14d — Carrion vulture, Sunscar stage 22

1. **Editor:** Use DT-01 to start Sunscar at stage 22. The vulture climbs on spawn, then its shadow circles about 7 m from the hero.
2. **Editor:** Auto-aim, hits, stuns and poison skip an airborne vulture.
3. **Editor:** The red-orange line locks through the hero for 1 s after 4–6 s of circling. Stand still to take one hit, then sidestep the next line to avoid it.
4. **Editor:** It lands beyond the hero on open ground, takes shots and stuns during the 2 s grounded window, then climbs again.
5. **Editor:** Check two vultures take turns diving and pets attack only during the grounded window.
6. **Editor:** Check the shadow and line through the sandstorm. The vulture should read as larger and darker than the pet hawk, with no cyan or gold.
7. **Device:** Check the shadow and line on a phone and verify the line reads in time to sidestep.

- [ ] **SS-15b** — At game zoom, check that the oversized right claw clears the left claw during Sweep, the tail rises in SlamWindup and the tip holds steady through Pinned. Use the Duneclaw FBX animation preview.

- SS-15a (2026-11-18): no standalone manual check; core suite verifies sweep/slam, protection, recovery and phase cancellation. Check visible tells and walking dodges after SS-15c/SS-15e wire the fight.

## SS-15c — Duneclaw body (2026-11-18)

- [Editor] Fire sweep and slam tells on the Duneclaw prefab; check claw/stinger glow, posed tail aim, and the scrape/rattle starting with the marked areas.
- [device, after SS-15e] Check sector/circle readability and distinct local cues during the stage-5 fight.

## SS-15d — Duneclaw sandstone slabs (2026-11-18)

- [ ] **[Editor, after SS-15e]** In stage 5 bait a locked slam onto each slab, walk clear, and see dust and a 3 s pin. Repeat on the spent patch for the ordinary 2 s pin; confirm slabs stay still as the boss moves and clear on despawn/reuse.
- [ ] **[device, deferred: no reference device]** Confirm the dark cracks and danger circle remain legible together.

## SS-15e — Duneclaw stage 5 (2026-11-18)

- [Editor] DT-01 to Sunscar stage 5: read sweep/slam in each phase, bait a slab, see three scorplings at 66% and none at 33%, then take the north portal to normal stage 6.
- [device] Play stage 4 through 6 and time the fight. Check tells at phone size, cue audibility, near/far walking escapes and slab placement. Probe baseline: level-9 Ranger, unspent points, authored bow, 1000 base boss HP, 80.70 s.

- SS-15f: In Sunscar stage 5, circle Duneclaw during sweep/slam windup and recovery. Check the body turns smoothly into its next cast/chase, the tail stays planted during recovery, and the attack tell remains fixed.

## SS-16a — Shardback core (2026-11-18)

- No owner Editor/device steps: core only; full EditMode suite and format gate verified. Live fight checks belong to later tasks.

### SS-16c — Shardback poses

- [Editor, after SS-16d] At gameplay zoom, watch one fan, charge, burst and pillar recovery. Check that the raised fan, low scrape and burst brace read as distinct silhouettes and that both ivory cases open with the dark center visible during recovery.

## SS-16d — Shardback presentation

- **[Editor, after SS-16e]** In the Sunscar stage-10 fight, check the clipped fan lanes, charge strip and filled burst disc through Dunes weather. Listen for the rattle, scrape and brittle crack. Bait the boss into a pillar, watch its rubble persist through a phase beat, then start a fresh fight and check all three pillars stand again.
- **[device]** Check the tells and three cues on a phone in portrait.

- **SS-16e [Editor/device]** Start Sunscar stage 10 as the Ranger. At portrait scale,
  read the locked fan lanes, charge strip and burst disc through the sandstorm and
  overlapping bombardier tells. Check clipped lanes against intact pillars and
  confirm the tells stay legible after a pillar breaks.
- **SS-16e [Editor/device]** Listen for the fan rattle, charge scrape and burst crack
  over Ranger arrows, bombardier lobs and both phase beats. Judge whether each cue
  is distinct and balanced. Time a played fight with dodges and take the north portal.

## SS-16f — Shardback attack feedback

- **[Device]** Play Sunscar stage 10 in portrait with weather active. Check that the pale fan
  streaks, charge launch and stop, and 5.5 m burst pulse are distinguishable from the red warnings.
  Check the fan beside a pillar and the charge ending against one.
- **[Editor/device]** Listen for the fan rattle, charge scrape and burst crack at combat volume.
  Check cue timing against the release and check the mix alongside weather and the Ranger's bow.


## SS-16f follow-up — Shardback attack readability

- **[Device]** In portrait-scale Sunscar stage 10 with weather active, check that the pale footprint
  reads before its red fill, and that the fill reaches the edge on release. Watch the glass-crystal
  splinters beside a pillar and the hollow shell shockwave at the burst edge.


- Sunscar regular waves — Sample stages 4, 14, 22 and 24 in the Editor for readable tells, wave pacing and crowding. Check the stage 5 and 10 portals lead into the authored waves. This is an encounter check before XP curve and boss reward tuning.

## SS-17b — Hierophant presentation

- [Editor] In SS-17c's live Dunes fight, listen for the sweep scrape and seal warning cue. The preview verified the clips selected by each arm event and the footprint-to-impact swap.
- [Device] In SS-17c's live fight, check that the safe edge stays visible at portrait scale through the active sandstorm.


## SS-17c — Sunscar Hierophant

- **[Editor]** Start Sunscar Stage 15 via DT-01. Walk sideways out of the seals near cover, wound the slinger and interrupt the priest's beam, then dodge both seals in the final pair and take the north portal to Stage 16.
- **[device]** Repeat on a portrait phone. Check that the attack cues and both long escape edges stay legible through the Dunes weather.

### SS-17d — Hierophant models

- [ ] **Editor** — Start Sunscar 15 with DT-01. Watch the walk, staff sweep, raise and recovery for clipping. Check the seal sits flush and only its carving lights during a cast.
- [ ] **Device** — Check the Hierophant reads distinctly beside the Jackal Priest and the seal stays identifiable while the hero moves.

### SS-17e — Hierophant difficulty

- [device] Start Sunscar stage 15 in portrait. Confirm the Hierophant towers over the Ranger, the staff swing reads inside the 120-degree warning, and the health bar clears the headdress.
- [device] Kite along a wall and around cover through the final phase. Check that the locked Sun Seal is visible in the sandstorm and that each cast has a readable escape edge.

- **SS-17f [device].** DT-01 Sunscar stage 15. Confirm the priest's tether and the auto-aim switch read in portrait, then tag the priest and use the five-second damage window.

- **SS-17g [Editor/device].** Play DT-01 Sunscar stage 15 at portrait scale. Check the warning edge, staff chop and eruption in motion under the Dunes sandstorm, including the freshly aimed second warning below 33%. On Android, verify legibility and frame pacing near the wall.

## SS-17h — Hierophant fire throw and Jackal heal

- [ ] **[device]** Check the staff launch and moving fire in portrait in the Dunes. Break the Priest ward and check that the green channel cue disappears on a hit.

- [ ] **SS-18b [device, after SS-18c]** In the stage-20 Colossus fight, check the start mark, both sweep directions, and the Stone Stomp disc edge in portrait through the Dunes sandstorm.

- [ ] **SS-18c [device]** DT-01 Sunscar Stage 20 as Ranger. In the live portrait fight at normal camera scale, check that the start marker, forward and return sweep directions, and Stone Stomp's clear edge read through the Dunes sandstorm.

- **SS-18d (device)** — In Sunscar Stage 20 at the normal portrait camera scale, check that the right forearm wedge and recessed chest dial read against the Dunes sand.

- **SS-18e [Android]** In Sunscar stage 20, check that the TRELLIS chest dial, wedge and stone finish read at the usual portrait camera distance. Look for texture seams on the wrist and ankles during both sweeps and the stomp.


- [ ] SS-19a (after SS-19d) — Play Sunscar stage 25. Dodge the fixed Shove lane and Pounce disc, bait two separately warned landings below 33%, and cross behind her during recovery to check smooth turning.

- **SS-19b, after SS-19d [Editor]** — Kill one member of a two-vulture brood, then the other. Check that the first death leaves her aloft, cover stops a spear, and the last death opens the full dive warning. Roll through one landing and dodge another. Check that the next Brood Call waits 18 s from landing and an idle opening.

### SS-19c — Matriarch presentation

- **[Editor]** When the prototype is registered in SS-19d, trigger each tell and confirm the visual
  matches the locked footprint, the four cues are distinct, and both landings shake on a dodge.
- **[device, deferred]** Check the Dive rim and centre fill near the arena edge at phone size.
  Confirm the silhouettes, airborne shadow and full tells remain readable.

## SS-19d — Carrion Matriarch Stage 25

- **[Editor]** Play a brood cycle in Sunscar Stage 25. Dodge Carrion Dive, use its landing recovery, clear the fight and walk through the north gate into Stage 26.
- **[Device]** Check the final-phase double Pounce and overlapping brood warnings at normal speed. Both Pounce and Dive landings should produce Gravemaw's shake.

- SS-19f [Editor] Start Sunscar 25 through DT-01. Check the 2,080 HP and larger silhouette, then watch the shadow orbit during a feather tell and lead into the marked landing.
- SS-19f [device] Check ground pounce and dive warnings at normal camera scale.


- [ ] **SS-19g [Editor]** Start Sunscar Stage 25 through DT-01. Step clear of Feather Rain, then finish the last brood during another warning. Check the locked rim, falling feathers and immediate Carrion Dive warning.
- [ ] **SS-19g [device]** Check that the Feather Rain circle and brood dive lane are both readable when their warnings overlap.

- [ ] **SS-19g follow-up [Editor/device]** In Sunscar Stage 25, check that landed feathers hold and fade across later warnings, Ruin Shove and Carrion Pounce raise dust, and Beastmaster companions and archer shades drop airborne vultures and regain them on landing.

- SS-20a [Editor] In a development run on open ground, clear the stage and select **Buried King** in the debug overlay. Dodge both locked lanes at walking speed near the arena edge and fire during the 2.1 s catch recovery. Check readability at phone scale.

## SS-20b — Buried King Reclaim Slam

- [ ] [Editor] Spawn Buried King from the development overlay. Cross 66% during a throw and verify the next throw is the first to end in a red-orange slam circle.
- [ ] [Editor] Check the locked circle at the arena edge, melee uptime in the 2.4 s recovery, and that killing the King during the warning clears the circle and scepter.


## SS-20c — Buried King Shattered Return

1. [Editor] Spawn the Buried King from the development overlay. Cross 33% mid-cast. After the next cast, check that the fracture pulses across the whole locked recall lane for 1.0 s and gives way to the slam circle. Try it near the arena edge.
2. [Editor] Kill the King during each warning. Check that the scepter and all floor markings disappear immediately.

- **SS-20d [device]** DT-01 Sunscar 30, Oathbound. Read all five tells at phone scale in the center and near a boundary. Confirm the embedded scepter stays visible and dodge at walking speed.

- SS-20e [device] — Start Sunscar at Stage 30. At phone scale, check that the
  embedded scepter remains readable against the Dunes floor with the recall lane
  active. Check the sweep arc, landing marker, fracture pulse and slam circle.

### SS-21a — Buried King leap lane

- [ ] Phone: DT-01 Sunscar 30. Sidestep the leap on foot with roll on cooldown. Check both ends stay readable through travel and that confirmed landing flashes once.


- [ ] SS-21b · DT-01 Sunscar 30 on a portrait phone. At default zoom, check Sweep and both Reclaim cuts at normal and low frame rates. Check warning readability through impact, blade ribbon, ground streak, and the flash on a miss.

- **SS-21c, portrait phone.** DT-01 Sunscar Stage 30. Escape the King's spin at normal run speed with roll on cooldown, then punish the 1.60 s recovery, including on Oathbound. Check that the moving ring, low blade ribbon and repeated rim flashes read distinctly from Reclaim's single flash.


### Buried King follow-up (2026-11-23)

- Portrait phone. Check the 8 m lane and landing circle for readability at the edge of the portrait view. Dodge the leap, landing swing and pursuit spin without rolling, and confirm the swing and spin leave a usable melee punish window with Oathbound. Check that repeat spins are easy to distinguish from the planted landing swing.

### Buried King fixed rotation (Stage 30)
- DT-01 on a portrait phone: check tell readability near cover and arena edges, particularly the landing circle, sword return and moving Spin.
- Dodge the chains at walking speed without rolling. Confirm Oathbound can reach and hit during each recovery.


## LV-03c — DT-01 campaign test start

- In DT-01, enter a campaign boss stage and the stage after it. Check the banked points and partial XP, then enter a late stage and check that a capped entry opens with 29 points.


## SS-22b — Sunscar cousins

- **[Editor]** DT-01 stages 21, 23 and 24. Read the wider tail tell, dodge the paired rings and punish the viper’s miss.
- **[Device]** Check all three bodies and tells in portrait, including simultaneous ground markers.

- **[Editor] LV-03d.** Use DT-01 in Jungle and Sunscar. Stage 24 should open at level 29 with 477.09 XP and 28 points. Stage 25 should open at MAX with 29 points and stay at MAX after the boss.


## SS-19e — Carrion Matriarch final model

- **[Editor]** Play stage 25 and compare the Matriarch against both summoned vultures through flight and the two landings.
- **[Device]** Check that the boss silhouette and full dive rim read at normal portrait camera scale.

- **[UI-14a, Editor]** Open `Menu.unity`, enter Play Mode: verify floating outlined `SOULVAIL`, Settings gear icon, `RANGER` + `Ranged • Info ›` below pedestal, `THE JUNGLE` card with thumbnail above `CONTINUE`/`PLAY`, and cyan top strip on `Play`.

## UI-14b — Heroes tab polish and 360° pedestal stage

- [ ] **[Editor]** Open `Menu.unity`, enter Play Mode, tap `Heroes`: verify 4-tile strip, `360°` cue under the pedestal, and compact `HeroDetailCard` fit without clipping at 411×914.
- [ ] **[Editor]** Run EditMode test suite (`HeroesTabTests`, `MenuLayoutTests`, `PaletteTests`).
- [ ] **UI-14c [Editor]:** Open `Menu.unity`, enter Play Mode, tap `Places`: verify `MenuTopBar` reads `PLACES`, no duplicate inner title appears, and compact cards display with `#22D3EE` border on the picked place.
