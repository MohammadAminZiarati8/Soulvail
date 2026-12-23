# Dervish concept references

## Art style alignment

**Direction approved for exploration · 2026-12-21.** The owner selected the [three-hero study](Art-Style-Exploration.png) for the broad head, compact limbs and overall family resemblance. The middle figure is a starting point for the new Dervish. Compare with the real [Ranger](../../../Assets/_Project/Prefabs/Player/Bodies/Ranger.prefab) and [Beastmaster](../../../Assets/_Project/Prefabs/Characters/Beastmaster.prefab) first. Use the [measured guide](../../../Docs/Character-Art-Guide.md) for shared proportions and colour law. Disregard conflicting blade detail and the illustrated bear's scar colour. Keep both reference heroes unchanged.

This is the owner's previous exploratory image, preserved byte for byte from `exec-5fd4ba5d-7f18-42ca-8b92-18029ddd7087.png`, SHA-256 `00f4654d3ec31ba19f04a626960886f5796f0aac9c4b64362f312019f25c58f2`. It is an illustration, without production approval, mesh dimensions or in-engine evidence.

**Review order.** The owner approved the complete base package and then the [Bladedancer translation](#da02-bladedancer-review) on 2026-12-21, completing [DA02](../../../Docs/plan/Dervish-Implementation.md#da02). The owner approved the coloured unrigged base for [DA03](../../../Docs/plan/Dervish-Implementation.md#da03). The owner approved the [DA04 rigged base](#da04-rig-review), completing DA04. The [16-direction motion review](#da05-motion-review) completes DA05. Compare apparent size at the original 0.87 Run and 0.66 preview first. Obtain approval before finalizing any significant size change or change to scale, stride, fan dimensions or framing. The owner completed the [DA10 Unity playtest](#da10-owner-acceptance) and approved the integrated base. The owner subsequently authorized B02 and approved the [Unity appearance](#b02-owner-acceptance).

### DA02 lineup study

**Lineup direction accepted · 2026-12-21.** [Ranger, Dervish and Beastmaster](DA02-Dervish-Lineup.png) is a 1944 × 809 ImageGen studio illustration. SHA-256 `3ecd5fb7cda12983773a2b9a5264466e30816dcd79f4b1ff17147507173fa9d0`. Inputs included the supplied study, Blender views of the production Ranger and Barbarian with the hero albedos, the production Dervish portrait and the D04 armed study. The unarmed outer figures give a body comparison. Use the actual models for their colours and proportions. Ranger's hair appears brighter here.

**Owner grip correction.** Keep this image unchanged. Centre each War Fan grip in its own closed palm, with the pivot aligned to the middle of the fist and the silver cap visible outside the fingers. The illustrated offset near the thumb is incidental. Apply this to both hands in subsequent references and modelling.

The proposed Dervish has a broad rounded head, small dark oval eyes, sharply angled brows and a low veil line. A high ponytail and two ribbons balance the raised fan on her anatomical left. The ivory diagonal leads from that shoulder to her right side. Keep the hip dial and split tails on her left. Short tapered legs leave a gap between the boots. Both fans show seven silver points, a wine fold, ivory arc and visible pivot. The raised fan reads slightly larger and the blade intervals differ. Resolve both from one mirrored seven-tip layout in the detail study. This comparison gesture does not prescribe the combat idle hand.

The common studio scale helps compare shapes. It cannot establish Run size, hand reach or animation clearance. Preserve D13 values through measured model review. The subsequent base approval covers the full set with the grip correction below.

### DA02 base review

**Final owner approval · 2026-12-21.** The accepted lineup remains the identity reference. The following sheets translate its centre figure and apply the requested grip correction. D13 remains live. These eight sheets govern the face, proportions, body and rendering style of the authorized Bladedancer study. The approved B01 look governs its equipment and costume.

| Selected sheet | Use in review | SHA-256 prefix |
|---|---|---|
| [Turnaround](DA02-Dervish-Turnaround.png) · 1962 × 801 | Unarmed front, left profile, back and shallow three-quarter. Trace the left shoulder fold around the back and the split ends from the left hip. | `8d0e5720300b43b2` |
| [Armed](DA02-Dervish-Armed.png) · 1964 × 801 | Low peaceful carry and raised **right** guard. Follow this sheet for both closed palms. The lineup raised the other hand for comparison. | `4f01028eaa4b9581` |
| [War Fan](DA02-Dervish-WarFan.png) · 1440 × 914 | Front and mirrored reverse of a single face design, enlarged grip crops and a separate plot of D13 tip locations. | `1c33b9c8f66be770` |
| [Gameplay](DA02-Dervish-Gameplay.png) · 1609 × 977 | Approximate 57° study. Read across each row for front, rear, three-quarter and moving attack. | `3b470918b5ed28ea` |
| [Mobile comparison](DA02-Dervish-Scale.png) · 1440 × 1210 | View at 100%. Left is native Unity evidence. Right and bottom are simulations. | `9cee8da5a661062a` |
| [Portrait](DA02-Dervish-Portrait.png) · 1254 × 1254 | Transparent face and shoulder concept. Retain the strong brows and low veil line. | `3b23716c98558027` |
| [Heroes](DA02-Dervish-Heroes.png) · 1440 × 1048 | Card crop, locked tint and peaceful silhouette against the production portraits and D13 preview. | `feb96223d74fa65c` |

**What to carry forward.** Deep warm brown skin, dark brown vertical ovals under strong brows, black hair and cheek locks, two wine ribbons at the high tie, an ivory band and silver slit disc, and the low burgundy veil. The short ivory diagonal with stepped trim crosses a sleeveless charcoal top. Keep silver-edged brown bracers, fingerless gloves, folded wine waist, silver dial on her anatomical left, short panels, divided tails, compact trousers, ivory shin wraps and flat boots. Keep the two dark leg masses separate. Reserve cyan for game feedback. No physical cyan, danger red-orange, violet or gold.

**Grip and construction.** Centre the grip inside the closed palm on each side. The thumb opposes the curled fingers. The external silver cap projects over the middle fingers, with fingers visible above and below. An earlier illustration put it at the index finger. The corrected sheet supersedes that placement. Keep one identical open seven-blade prop in both hands. The ivory arc and burgundy pleats repeat on both faces. Use the [D13 geometry contract](../../../Docs/plan/Dervish-Implementation.md#effects-and-equipment-audit) for the mirrored rotations, zero pivot, 0.5375 radius, ~1.011 spread, 0.080 maximum ridge depth and bevel paths in rig units. The diagram plots the seven tips from the source formula. The face illustration is freehand in its spacing and web depth. The reverse repeats the design by reflection, without implying a negative transform.

**Illustration limits.** The turnaround waist and boot spacing vary slightly with angle. Its hands show finger placement at rest. The armed fists hide the grip depth and part of the opposing thumb. All four armed fans and all eight overhead fans show seven tips, with varying widths, tick spacing and partial cap visibility on the far hand. The low fan near the left sash and the right guard near the ribbons have little projected clearance. The rear ponytail hides part of the diagonal. The camera pitch and limb lengths are approximate. Use the turnaround for attachment sides and the construction plot for dimensions. Check both palms in profile on the eventual model.

#### Reading the comparisons

The [Jungle](../Review/D13-Jungle.png), [Sunscar](../Review/D13-Sunscar.png) and [stride](../Review/D13-Stride.png) sheets preserve the D13 context. The new comparison takes 736 × 166 crops directly from the original local D13 review frames `mode.{jungle,sunscar}-Lineup-{720,1080}.jpg` at 1280 × 720 and 1920 × 1080 (frames 715 and 924 respectively). Centre the crop horizontally and 32 × height / 1080 pixels above frame centre. The left panels retain the frogs, Ranger, D13 Dervish and Beastmaster at 1:1. The right panels place the front study over empty ground from higher up in each same frame. There is no new game capture.

| Simulation | 720p | 1080p | Interpretation |
|---|---|---|---|
| Match the drawing to D13 height | 100 × 66 px | 151 × 99 px | Armed drawing bounds. Ranger and Beastmaster stand about 50 and 60 px high at 720p in these frames. |
| Match stock head width at 0.87 | 140 × 92 px | 210 × 138 px | About 37 / 55 px across the head from 1.085 × 0.87 at target depth. Enlarges the entire illustration including its outstretched arms. |

The paired light edges and wine centres distinguish the fans on both terrains. The headband and wrap separate hair from clothing. Individual blade count and finger positions disappear first at 720p. In black silhouette the rear ponytail merges with the head, while the ribbons and fan outlines still identify her. The second projection exposes potential warning coverage. Neither predicts actual reach or pixels occluded. Compare measured poses, warning rings and edge-on blades at unchanged scale before considering changes.

The [production portraits](../../../Assets/_Project/Art/UI/Heroes/) flank a 1055 px square sample from (199, 0) in the transparent concept. Its face spans about 68% of the crop, comparable to Ranger and Beastmaster. The high tie leaves less top margin and a lower eye line. The ribbon tips run off the left edge. At 44 px the ivory band, veil and brows survive better than D13's detailed eyes. Locked tint mostly preserves the silhouette. [HeroGrid](../../../Assets/_Project/Game/Presentation/HeroGrid.cs) gives a minimum slot height of 120 × 1.3 − 24 − 4 − (14 × 4.2 + 18 × 1.4) = 44 dp. Sampled at 1 px/dp with NodeLocked RGB and 0.35 alpha on neutral grey. The lower pair compares the saved 480² D13 Hero0 preview with an illustration in equal squares. The 0.66 clone still needs a full idle turn and framing check. No framing or equipment change is proposed.

#### DA02 ImageGen prompt set

Built-in ImageGen used the accepted lineup as image one throughout. Shared direction was to lock the centre woman's proportions, expression, colours, costume, left hip and shoulder, compact limbs and faceted studio treatment. Exclude both men, extra armour and effects.

- **Turnaround.** Four evenly spaced unarmed rotations on one ground line, relaxed A stance, open fingertips, visible ribbon knot and shoulder fold.
- **Armed.** Add the turnaround. Show low idle and a right guard with the fan outside the cheek. In the correction pass move each cap down over the middle two fingers while preserving all seven tips.
- **Prop.** Use corrected armed hands for finish. Isolate a single orthographic open fan with one central silver point, three mirrored pairs, pleated wine web, seven ivory ticks and a round cap.
- **Gameplay.** Add corrected armed and D04 angle references. Use a steep 2 × 2 view on grey. Restore the seventh blade on each lower far fan in a separate correction pass.
- **Portrait.** Add the turnaround and production portrait strip. Frame just the face and shoulders, brow-led expression and no weapons, on transparency.

The construction, mobile and Heroes layouts combine these illustrations with measured landmarks, existing assets and labelled crops. See the [feasibility review](../../../Docs/plan/Dervish-Implementation.md#da02) for production risks.

### DA02 Bladedancer review

**Final owner approval · 2026-12-21.** The owner approved all eight sheets below as the [B01](#bladedancer) translation onto the approved [DA02 Dervish](#da02-base-review). This completes DA02. DA03 now covers the base only. B02 remains unauthorized.

| Selected artwork | Reading order and authority | SHA-256 prefix |
|---|---|---|
| [Comparison](DA02-Bladedancer-Comparison.png) · 2340 × 1024 | Approved DA02 base, historical B01 and proposal at comparable height. The first two are original studio crops. The warmer B01 figure supplies costume only. | `8513661ac4f66cfe` |
| [Unarmed turnaround](DA02-Bladedancer-Turnaround.png) · 1964 × 801 | Front, profile, rear and shallow three-quarter. Use for fittings, fingers and sides. The silver cap sits above the hip clasp on her left. | `0aa54ef9d434bb9b` |
| [Armed](DA02-Bladedancer-Armed.png) · 1964 × 801 | Peaceful carry and right guard. Use the four centred caps for finger placement. Preserve the narrow stance at rest. | `f0c4c13c2af9e5f1` |
| [War Fan](DA02-Bladedancer-WarFan.png) · 1840 × 1030 | Base, B01 front, reflected reverse, both new fists and the base sheet’s D13 plot. Follow the plot and [landmarks](../../../Docs/plan/Dervish-Implementation.md#effects-and-equipment-audit) for dimensions. | `52c606cdba1eb757` |
| [Gameplay](DA02-Bladedancer-Gameplay.png) · 1609 × 977 | Approximate 57° front and rear above, three-quarter and moving below. Use for visibility. | `a3cbb9d8db20619b` |
| [Mobile](DA02-Bladedancer-Scale.png) · 1680 × 1210 | Inspect at 100%. Unity at left, simulated base, specialization and moving specialization at right. Black silhouettes compare the same poses. | `db9fa9d1b96facc6` |
| [Portrait](DA02-Bladedancer-Portrait.png) · 1254 × 1254 | Transparent study preserving the eye line. Two short silver vanes per temple, clear brows and a low veil. | `3a1afe2691db77e4` |
| [Heroes](DA02-Bladedancer-Heroes.png) · 1440 × 1050 | Production Ranger and Beastmaster flank the DA02 pair. D13 Unity preview below beside two illustrative idle studies. No roster or UI change. | `0251515eef4eb4bc` |

**Approved design.** Keep the approved woman's proportions and quiet, angular expression. The hair cuff and close diadem break up the black hair above her eyes. Place the shallow two-layer cap over the ivory diagonal, leave the opposite shoulder bare above a wine band and group the silver chevrons on dark leather. The small diamond dial anchors the split sash. Preserve charcoal gaps around wrists, waist and silver V cuffs. Keep the two flat soles distinct. No physical cyan, gold, violet or danger red-orange. Use the base skin palette across both looks.

**Prop authority.** Use the same permanently open, seven-tip construction on both sockets. Preserve one slotted silver centre and three mirrored graphite pairs with broad polished crescents. Repeat the folded wine web and ivory sundial on both faces. The reverse study reflects the same design for comparison. Keep positive scale. Each cap sits over the middle fingers, with the grip inside the closed fist. Ignore the offset historical hand. The four armed and eight overhead fans each show seven points. The pictures cannot establish thumb depth, thickness, exact tip spacing or bevel clearance.

**Native comparison.** Use the [base capture procedure](#da02-base-review) for the four 736 × 166 crops. The right panels reuse the same empty patch per frame, with the connected grey studio background excluded. At 66 / 99 px high the base front spans about 100 / 151 px, Bladedancer 103 / 155 and the moving pose 85 / 127. Differences reflect the drawings and pose. Neither width nor height sets a runtime scale. The broad head, short legs and simple eyes sit closer to Ranger and Beastmaster than the long D13 figure. The twin scalloped outlines, black hair and trailing wine ribbons distinguish her from the bow and bear hood.

**Readability and limits.** The dark fans against the base silver are the quickest distinction on sand and paving, followed by the cuff and bracers. In solid black only the blade contours clearly separate the looks. The left cap tucks under the cheek in motion. The overhead hip frame rounds off and the ponytail hides much of the rear band in the turnaround. Keep the diamond frame and continuous band. Guard and ribbon almost touch in projection. Blade bevel widths, arc ticks and foreshortened grips vary. The portrait has slightly brighter skin lighting than the base and the ribbon ends leave the shared card crop. The identical 1055 px samples from (199, 0) preserve brow and veil alignment. At 44 px the cuff survives better than the shoulder detail and the locked tint weakens both. No claim of instant recognition under live effects. See the [feasibility review](../../../Docs/plan/Dervish-Implementation.md#da02).

#### Bladedancer ImageGen prompt set

Built-in ImageGen used image edits with the corresponding approved DA02 sheet first each time. Preserve its face, skin, hair, two ribbons, proportions, pose, studio treatment and silhouette. Apply only the B01 equipment above. Keep physical surfaces within the approved palette.

- **Turnaround.** Use the B01 turnaround and rightmost comparison costume. Dress all four empty-handed views, preserving fingers, sole line and left-side guard and clasp.
- **Armed.** Add the new turnaround, B01 prop and DA02 grip close-ups. Keep both carries and every centred cap. Correct the uppermost blade of all four fans to graphite, leaving only the horizontal centre silver and slotted.
- **Gameplay.** Apply the corrected armed look, B01 prop and turnaround to the four DA02 overhead poses on grey. Reverse the screen side of the guard in the rear view. Retain all eight seven-tip outlines.
- **Portrait.** Transfer the turnaround and armed fittings to the transparent base framing. Remove the extra lower temple point on each side.

The other four sheets are comparison layouts assembled from those studies and existing art and captures. The original DA02 and B01 artwork remains unchanged.

### DA03 model review

**Owner approved · 2026-12-21.** The accepted body, costume and both War Fans define the DA04 binding reference. All sixteen DA02 sources remain unchanged. Review [art beside geometry](../Review/DA03-Comparison.png), [turnaround](../Review/DA03-Turnaround.png), [face](../Review/DA03-Face.png), [costume](../Review/DA03-Costume.png), [both grips](../Review/DA03-Hands.png) and [armed poses](../Review/DA03-Armed.png). [Measurements and limitations](../../../Docs/plan/Dervish-Implementation.md#da03) accompany the [workflow](../../../Tools/Blender/README.md#da03-review).

Read the front turnaround as roughly 35% ear span and 32% veil-to-crown height relative to the whole figure, including the free tail. The model measures 36.1% and 32.8%. Keep the first armed sheet’s right guard. The two ribbons trail to her right in 3D, so their profile projection differs between sides. The knot sits behind the crown, the tail has a narrower lower curl and the back tab remains visible. The guard keeps a narrower base than the painted lunge. The web has an opening around the handle for the opposing thumb and four curls. The seven [measured blade tips](../Review/DA03-WarFan.png) take precedence over illustrated spacing. No specialization parts in this review.

<a id="da04-rig-review"></a>
## DA04 rig review

**Owner approved · 2026-12-21.** The bound base, skin, both grips and apparent size at Run 0.87 and Heroes 0.66 are the reference for subsequent motion work. Temporary probes are feasibility evidence only. Start with the [rig overview](../Review/DA04-Overview.png). The [technical report](../../../Tools/DA04/README.md) records exact geometry, control failures and reproduction. All studies use the approved base. The live D13 body, controller, takes, portraits and gameplay remain unchanged.

| Source | Evidence |
|---|---|
| Blender 4.1 | [Matched carry](../Review/DA04-Binding.png), [unarmed and silhouettes](../Review/DA04-Silhouettes.png), [skeleton, weights and wire](../Review/DA04-Rig.png) |
| Grip studies and imported mesh | [Left](../Review/DA04-Grip-l.png), [right](../Review/DA04-Grip-r.png), [FanWind diagram](../Review/DA04-FanWind.png), [raw and neutral slots](../Review/DA04-Controls.png) |
| Unity BakeMesh rendered in Blender | [Poses](../Review/DA04-Poses.png), [joints](../Review/DA04-Joints.png), [raw Running_A](../Review/DA04-Running.png), [limits](../Review/DA04-Limits.png), [approaches](../Review/DA04-Clearance.png), [temporary solutions](../Review/DA04-Solutions.png) |
| Staged Unity | [Studio](../Review/DA04-Studio.png), [studio masks](../Review/DA04-Profiles.png), [capsule overlay](../Review/DA04-Capsule.png), [Heroes and portrait](../Review/DA04-Heroes.png), [full frames](../Review/DA04-FullFrames.png) |
| PlayMode native crops and 24 headings on both grounds | [1280 lineup](../Review/DA04-Native-1280.png) and [turn](../Review/DA04-Headings-1280.png), [1920 lineup](../Review/DA04-Native-1920.png) and [turn](../Review/DA04-Headings-1920.png), [2340 lineup](../Review/DA04-Native-2340.png) and [turn](../Review/DA04-Headings-2340.png) |

## DA05 motion review

**Owner approved · 2026-12-21.** The [DA05 decision](../../../Docs/plan/Dervish-Implementation.md#da05) accepts the staged idles, guard and 16 movement directions. The original eight-direction study is superseded. Preserve the [new stride phases](../Review/DA05-16-Phases.png), [measured support](../Review/DA05-16-Support.png), [Unity surface clearances](../Review/DA05-16-Unity-Extrema.png) and [Run comparison](../Review/DA05-16-Unity-Lineup-1920.png) as controls for subsequent work. D13 was live at the time of this review.

## DA10 owner acceptance

**Approved in Unity · 2026-12-22.** The owner personally playtested and accepted the integrated Dervish. Use [DA10](../../../Docs/plan/Dervish-Implementation.md#da10) at `d58be80a` as the base visual reference. Preserve Run 0.87, Heroes 0.66 with framing B, the 2.022 m standing skin height at Run scale, both open seven-blade fans and their socket grips, the rig and masks, 16-direction movement, releases and effects.

Use the [armed studio views](../Review/DA09-armed.png) and [Run lineup](../Review/DA09-Lineup.png) for proportions. Compare [warning overlap](../Review/DA09-Warning.png), [crowds](../Review/DA09-Crowd.png) and [bosses](../Review/DA09-Bosses.png) with the [DA09 measurements and limitations](../../../Docs/plan/Dervish-DA09-Verification.md). B02 remains subject to separate authorization.

## B02 owner acceptance

**Approved · 2026-12-23.** The owner explicitly approved the Bladedancer appearance shown in the Unity review. Use the [DA10 comparison](../Review/B02-Pair.png), [armed turnaround](../Review/B02-armed.png), [costume](../Review/B02-Costume.png), [both fan faces and grips](../Review/B02-Fans.png), [Heroes rotations](../Review/B02-Heroes.png) and [Run comparison](../Review/B02-Run.png) as the production references. Preserve the final compact temple vanes, left shoulder guard, original grips and open seven-blade spacing. The [verification report](../../../Docs/plan/Dervish-B02-Verification.md) records the exact build and remaining limitations. This completes [B02](../../../Docs/plan/Dervish-Implementation.md#b02).

## Original base design

**Approved base appearance · 2026-12-20.** Use the high ponytail design on the left of the [original three-outfit lineup](Outfit-Lineup.png) for [Dervish](../../../Docs/Characters.md#38-dervish). The centre and right outfits are exploratory alternatives. See the [approved Bladedancer appearance](#bladedancer) below.

- [Front, profile and back](Dervish-Turnaround.png) shows the clothing and silhouette with empty hands. Use this sheet for the placement of the sash, headband, veil and ponytail.
- [Combat views](Dervish-Gameplay-Views.png) shows the two fans in hand. The camera target comes from the 57° pitch in the [Run scene](../../../Assets/_Project/Scenes/Run.unity). These enlarged illustrations approximate the angle. Check silhouette and contrast at actual phone scale in Unity during implementation.

**D13 in-game scale.** Use 0.87 on the visible root, including both open fans. Keep the mesh in rig units. [Model studies](../../../Tools/Blender/dervish.py) use the same scale. Regenerate the narrower running stance, shorter steps and Glide take from [dervish_actions.py](../../../Tools/Blender/dervish_actions.py). Keep the 1.71072 m world stride (divide by the authored scale for rig units) and 0.16632 m forward ankle spacing in sync with [DervishAnimatorView](../../../Assets/_Project/Game/Views/DervishAnimatorView.cs). Keep the Heroes clone at 0.66. These instructions reproduce the accepted D13 build. The original concepts govern costume and identity. Their long-limbed proportions and the D04 leg compensation are historical inputs for the redesign.

**Palette and props.** Use pomegranate burgundy, ivory, charcoal and silver. Keep cyan off the base outfit and the two physical War Fans. Each fan is a separate prop with silver blades, a burgundy centre and an ivory sundial arc. Both stay fully open. The [movement poses](../../../Docs/Characters.md#382-animation-plan) change how Dervish carries them. [Combat colours](../../../Docs/GameDesign.md#164-color-language-p1) still apply to health and friendly effects.

**Magic.** Use silver-white with a narrow cyan rim for [Dervish's combat effects](../../../Docs/Characters.md#383-combat-effects). Keep this rim separate from the metal fan blades.

**Approved Crescent Dance waves.** The [three-panel study](Crescent-Dance.png) shows Right Slash, Left Slash and Twin Slash from left to right. Use it for wave shape, colour and trail density. The [animation plan](../../../Docs/Characters.md#382-animation-plan) governs the poses and release timing. Check wave scale in the game camera during implementation.

**Approved Wind Glide effects.** The [takeoff, glide and landing study](Wind-Glide.png) shows the base skill without Wind Barrier. Follow the [effect timing](../../../Docs/Characters.md#383-combat-effects) for the brief protective outline and the longer fan trails. Reduce the lift shown in the middle panel and keep the shadow grounded.

**Approved Flow and Trance effects.** The [Normal State, Trance and Grand Finale study](Flow-Trance.png) shows how the brief fan glint gives way to steady silver edges and strands around the wrists. Grand Finale adds a ring of wind cuts while the forward Twin Slash remains visible. Follow the [effect timing and HUD rules](../../../Docs/Characters.md#383-combat-effects) and tune the ring radius in playtests.

**Approved Crosswind effects.** The [Preparation, Crosswind and Rank 3 study](Crosswind.png) shows the crossed forearms from the front and the waves from behind Dervish. The X appears briefly as the diagonal cuts pass through each other. At rank 3, keep the straight centre wave distinct. Follow the [release and crossing cues](../../../Docs/Characters.md#383-combat-effects) for timing.

**Approved Wind Barrier effects.** The [Active, Hit and Break study](Wind-Barrier.png) shows the transparent shield after Wind Glide at Wind rank 3. Keep the impact ripple local while the shield holds. The scattered silver flecks in the last panel signal that damage broke the shield. For [formation and natural expiry](../../../Docs/Characters.md#383-combat-effects), spiral the strands up from the feet on landing and fade them gently when time runs out.

**Approved blade count.** Model each base War Fan with seven silver blades, one central blade and three mirrored pairs. Follow this count wherever the illustrations differ. Keep the blades broad enough to read from the gameplay camera at phone scale.

<a id="bladedancer"></a>

## Bladedancer appearance · approved 2026-12-21

**B01 · `07be643a`.** The owner approved the lighter design on the **right** of the [three-way comparison](Bladedancer-Comparison.png). Base Dervish stands on the left. The middle figure interprets the [original provisional draft](Bladedancer-Draft.png), retained for history. Its wide crown, paired shoulder and hip plates, skirt, pointed boots and oversized hooked fans would crowd the arm sweeps and obscure the narrow footwork. Keep the arms, moving legs and space around the body legible during [Bladedancer's faster combinations](../../../Docs/Characters.md#391-bladedancer).

**What carries forward.** Costume, colour placement, handedness, weapon finish and combat identity remain approved. The sheets below describe the D13 version. For DA02 reduce the diadem and cuff to clear silver masses against black hair, leave a gap between the veil and single left shoulder cap, use one strong chevron read per bracer and a short ivory diagonal across the compact chest. Retain the diamond-framed left sundial, short wine accessories, clear charcoal legs, silver shin accents and flat soles. Keep graphite pairs and wide silver crescent edges around a silver central blade. Check the seven tips at native size. Preserve the agile adult silhouette. The owner approved the [new proportions and placement](#da02-bladedancer-review) in DA02. B02 will use the accepted DA10 rig and envelope.

| Reference | B01 evidence and translation priority |
|---|---|
| [Turnaround](Bladedancer-Turnaround.png) | Front, profile and rear clothing placement. Use the approved DA02 anatomy and hair mass for the new translation. |
| [Three-quarter comparison](Bladedancer-Three-Quarter.png) | Base on the left, approved look on the right. Use for overall balance with both fans held. |
| [War Fan detail](Bladedancer-War-Fan.png) | Authoritative blade count, symmetry and finish for **both** hands. Ignore extra points and variations in blade colour on the full figures. Start from the D13 dimensions and grip. Inherit the accepted DA base prop. |
| [Overhead concepts](Bladedancer-Gameplay-Views.png) | Base, draft and approved design from left to right at approximately 57°. Use the silver hair cuff, single shoulder cap and contrasting blades as small-scale cues. |
| [Scale comparison](Bladedancer-Scale.png) | Only the first column contains native D13 Unity crops from Jungle and Sunscar. The three generated studies are matched by approximate height in this pose (66 px at 720p, 99 px at 1080p). These sizes describe the captures, not runtime targets. |

The concept sheets are ImageGen illustrations. For real camera, stride, threat rings and effects use the D13 [Jungle](../Review/D13-Jungle.png), [Sunscar](../Review/D13-Sunscar.png) and [eight-direction](../Review/D13-Stride.png) captures. Only the base has Unity evidence. Bladedancer still needs in-engine verification after DA10 and separate production authorization.

**Head and torso.** Preserve the face, brown eyes, skin tone, burgundy veil, high black ponytail and two wine ribbons. Frame the round slit sundial with a close silver diadem with two short swept vanes at each temple. A silver cuff encircles the ponytail root. Keep the charcoal sleeveless top and ivory diagonal sash with burgundy stepped trim. Fit one low two-layer silver cap to her anatomical left shoulder. Leave the right shoulder bare with a wine upper-arm band. Pair silver chevron bracers with dark leather and fingerless gloves.

**Waist and legs.** Set the silver sundial in a diamond frame on the left hip of the wine wrap belt. Keep the short panels close to the thighs and the longer divided sash on the left hip with ivory stepped ends. Follow the existing tab, sash and ribbon chains. Keep loose tapered charcoal trousers, dark shin wraps, silver V-shaped cuffs and flat brown boots with the existing sole and ankle clearances.

**Paired War Fans.** One shared, permanently open prop with mirrored grips. Preserve the pivot, radius, thickness envelope, seven tip positions and the two bevel paths per blade. Use one bright silver centre blade with a dark slit and three mirrored pairs of graphite blades with broad crescent silver bevels. Carry the pleated wine web, stepped ivory sundial arc and round pivot on both faces. Keep the curved accents inside the accepted base blade envelope. The physical count stays seven across all ranks. Fan of Blades, Razor Dance and Dancing Blades use separate energy effects.

**Materials and motion.** Use the D13 opaque atlas palette, including wine `#721D33`, ivory `#FFE6C6`, charcoal `#352D34`, silver `#B9AEB0` and polished edges `#F7EEEB`. Concentrate silver on head, left shoulder, forearms, clasp, shin cuffs and cutting edges. Preserve the dark gaps between them. Keep physical surfaces free of cyan, glow, gold, violet and red-orange. Reserve the cyan rim for friendly effects. Reuse keyed secondary motion, shared opaque material and at most two skin influences per vertex. Compare against D13's 8,210 body triangles and two instances of one 834-triangle fan. Record actual costs and clipping checks under [B02](../../../Docs/plan/Dervish-Implementation.md#b02).

## Historical ImageGen prompts

These reproduce the original base studies. Their proportions do not direct DA02.

### Turnaround

Use case: stylized-concept. A professional 3D model turnaround sheet for the base Dervish, an original stylized low-poly game character. Use EXCLUSIVELY THE LEFTMOST WOMAN in the supplied reference lineup as the design to reproduce in three rotations. Disregard the other two entirely. All three views show the exact same woman with high black ponytail, same outfit, same equipment, same body proportions. This is a technical orthographic model sheet.

Wide 3:2 landscape composition, simple light warm neutral studio background. Three full-body renders stand in a horizontal row at identical scale and with soles aligned. Left is flat DIRECT FRONT view facing the viewer squarely. Middle is a strict 90-degree SIDE PROFILE with her face pointing toward the left side of the image, so the profile silhouette of the high sweeping ponytail, armband and boots reads very clearly. Right is direct BACK, facing completely away from us. Neutral relaxed A pose with straight posture, arms out about 28 degrees from vertical away from torso, hands empty, feet shoulder-width. Character only: both war fans are removable props and must be omitted in these three views only to reveal the forearms, hands, belt, and clothing for modeling. Soft contact shadows. Full figure from top of high ponytail to sole of boots in each view with generous margins and clean gaps. No text, no labels, no UI, no grid, no props, no borders.

Preserve her stylized adult female martial dancer proportions and her face, deep warm brown skin, large expressive dark almond eyes, angled brows, black hair pulled tightly up in a HIGH, very thick faceted curving ponytail that arcs down behind her, tied with a burgundy ribbon with two narrow long tails. The ponytail is a single volume like the reference, not a braid. Slim bone-white headband with the circular silver disk with dark thin vertical slit centered on forehead. Small silver studs. The lower face is fully covered in a pomegranate-burgundy scarf mask. Sleeveless fitted charcoal martial top. Ivory folded asymmetrical diagonal sash from her anatomical left shoulder across chest to her right upper arm, with a deep wine simple stepped line trim. Dark brown wide forearm bracers with silver edges on BOTH arms, fingerless gloves. Wide low asymmetrical wine-red wrap belt with circular silver sun disk clasp off center on the anatomical left hip, two geometric ivory-trimmed panels and long divided burgundy sash tails. Loose tapered charcoal desert trousers, shin wraps, chunky flat brown ankle boots with a silver cuff. Carry the front design around the body logically and consistently. Simple big planes, strong polygon shapes, faceted hair, clean folds, readable production-quality low poly like reference, matte surfaces, sand-warm key and soft fill. Keep original proportions, head size and costume. No cyan, turquoise, glowing blue, gold, orange, purple or extra details. No turban or hood or crown or additional armor. Do not mix in designs from the center or right models.

### Combat views

Use case: stylized-concept. A two-view visual study of a single playable character seen from the actual steep high angle of a top-down action roguelite. TWO full body depictions on the same plain ground in a WIDE landscape 2:1 frame. Reference 1 is the exact body, face, hair, outfit and material design for BOTH poses. Reference 2 LEFTMOST character only is for the two open bladed folding WAR FANS that she now must wield. Keep this one agile adult woman wearing the ivory diagonal shoulder sash, wine mouth veil, charcoal outfit, waist panels and thick high black ponytail with ribbon. No other outfits.

MOST IMPORTANT: transform the viewpoint to a STEEP BIRD'S EYE gameplay camera looking DOWN at 57 degrees BELOW horizontal (only 33 degrees from straight overhead). The ground fills the whole background, no horizon, no sky. Think true zoomed-in tactical RPG gameplay character art. Both views use the exact same high overhead camera. We see the top of the hair, tops of the shoulders, the blades and foreshortened legs and boot tips. She is looking forward at her opponent parallel to the floor, she is NOT looking up at the viewer. LEFT half: facing south-east (toward bottom right of the page, toward camera) in a poised wide grounded battle stance with arms extended apart. RIGHT half: same hero seen from behind facing north-west (towards top left of page, away from camera) mid sidestep her ponytail swept out toward one side. Each figure has TWO distinct broad open fans extending beyond her silhouette, one in each hand, angled so their blade faces can be read from above. Large crisp fan shapes. Each fan a semicircular spread of seven flaring silver knife blades around a wine-red center with an ivory stepped sun dial arc like the reference. Exactly two fans per model, kept clear from hair and body. Simple continuous low-poly pale sun-baked desert sand ground with a few almost buried cream sandstone paving stones along the outer edges, a few tiny pebbles and understated short cast shadows to establish the contact points of her feet. Lit from upper left. Matte angular planes, minimal texture. Each view is equally large, with excellent edge margins and empty space between characters. Both figures entirely in frame, do not crop a single blade tip. Deliver as one beautiful polished 3D low-poly studio game-art reference. No borders, no labels, no writing, no game UI, no effects, no enemies. No cyan, blue, teal, purple, gold or orange on the hero. Preserve the reference colors precisely. Do not depict an eye-level or frontal fashion shot.
