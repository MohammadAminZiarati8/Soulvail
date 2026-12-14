# Sunscar Stage 30 — The Buried King

Design and art brief. The closed sandstone helmet is the approved visual reference. The moveset and tuning below are proposed for the first playable build.

## Encounter

One duel in an open burial court. The King fights at close range with his scepter. His signature move is to throw it at the player's position, advance on foot, then call it back along a new line. The player has to keep track of where the scepter landed and steer the King so the return leaves room to move and fire.

| Move | First playable rules |
|---|---|
| Scepter Sweep | At close range, mark a 120° arc with a 4 m reach for 0.85 s. Lock facing at the start of the warning. Resolve one hit, then recover for 1.4 s. |
| Cast Scepter | At mid or long range, lock a 1.6 m wide throwing lane and landing point on valid ground after selecting the player's current position. Show both for 1.0 s before release. The head embeds at the marked point. The outbound scepter can hit the player once. Choose a sweep or reposition if there's too little room for a readable throw. |
| Recall | The King advances for 1.6 s while the embedded scepter stays visible. He then plants his feet and shows the full return lane from the scepter to his hand for 1.0 s. Both ends lock before the warning. The scepter travels the line, with one possible hit. During recovery, the King stays still and targetable. |
| Reclaim Slam | From 66% HP, catching the scepter starts a fresh 0.9 s warning for a 3.5 m circle centered on the King. He stays planted through impact. The slam gives way to a 2.4 s recovery. |
| Shattered Return | From 33% HP, the recall leaves a fracture on its exact path. It starts a fresh 1.0 s warning when the King catches the scepter, then erupts. In this phase the King warns the slam after the fracture erupts. The full sequence ends in a 2.7 s recovery. |

### Phase and targeting rules

- **100–66%.** Use Sweep at close range and Cast Scepter → Recall when the player opens distance. After two consecutive sweeps, the King backs off to create a throw opportunity. After a catch, he holds still for 2.1 s.
- **66–33%.** Add Reclaim Slam after the catch. The King can pressure the player during the unarmed advance by closing distance. He never deals contact damage during that advance.
- **Below 33%.** Add Shattered Return between the catch and slam. The first escape gets you off the return line. The second decision is where to wait and shoot without stepping back onto the fracture. Keep the same warning durations and expose the King after every completed sequence.
- The King remains damageable throughout active combat. The scepter is never an auto-aim target. Each threshold is one-way and takes effect on the next attack selection, so a visible sequence always resolves as advertised. Death clears weapon and ground hazards immediately.
- Keep the center and perimeter walkable. Use background ruins as scenery outside the playable floor. Check each sequence at the arena edge and with the shortest-range class. All mandatory dodges must work at normal walk speed with movement abilities on cooldown.
- Use the red-orange danger color for active warnings. Give the grounded scepter a clear silhouette, show the entire return lane inside the play area, and distinguish the fracture warning from the earlier moving scepter by pulsing the ground fill. Keep dust and camera shake out of the way of the next tell.

## Stage and balance

- Stage 30 starts directly with the King. His death triggers Sunscar's finite-mode clear once.
- Tune with level-30 builds at the Stage 30 debug start. Check Ranger Marksman and Skirmisher, Oathbound at melee range, and Beastmaster with pets. Aim for roughly 2.5–3.5 minutes on a clean clear as a first pacing target. Set HP after measuring those builds' uptime in the prototype.
- Compare Stage 25 and Stage 30 directly with the same builds. Stage 30 should demand more repositioning during attack chains and give fewer free firing windows. Verify that one missed dodge leaves time to recover and that a melee build can connect during every full recovery.

## Build order

1. Core prototype with a placeholder body and scepter. Test locked endpoints, one hit per pass, phase ordering, recovery, targetability, and death cleanup.
2. Presentation and Stage 30 hookup. Verify floor tells at phone scale, visibility near boundaries, valid landing points, and campaign clear on the boss kill.
3. Transfer the final body to a compatible KayKit humanoid rig. Bind the separately modeled scepter to a hand socket when held and drive it from core during flight. Check the throw, catch, sweep, and slam poses for clipping.

## TRELLIS source images

Use one full-body image for the character. Submit the scepter in a separate job so the hand can animate independently of the prop. The image prompts below are for generating those inputs.

### Character body

```text
Single full-body image-to-3D reference of the Buried King, a broad, heavily armored desert monarch. Use the approved closed-helmet concept as the identity reference. Closed pale sandstone helmet with a broken three-pronged crown carved into it, a single narrow dark visor slit and a plain angular faceplate. Dark linen at the neck and joints, chunky carved sandstone armor, short split dusty-ochre mantle and heavy boots. Broad stylized low-poly forms with lightly chipped edges and matte materials.

One near-frontal orthographic view, turned 10–15 degrees. Neutral humanoid A-pose, arms spaced away from the torso, hands empty and relaxed, feet hip-width apart. Keep the mantle close to the hips and clear of the limbs. Full crown, hands and boots in frame with generous margins. Plain mid-grey background, even studio lighting. No weapon, skin, scenery, pedestal, floor effects, text or additional views.
```

### Scepter prop

```text
One isolated full-length ceremonial scepter for the Buried King, a stylized low-poly desert boss. Long straight sandstone shaft with a dark wrapped handgrip and a heavy, chipped sunburst head. The broken head retains its broad radial silhouette. Pale matte sandstone with light edge wear and dark brown linen. Show the full object diagonally in one three-quarter orthographic view with generous margins, against a plain mid-grey background with even studio light. No hands, character, stand, ground plane, glow, particles, text or additional views.
```
