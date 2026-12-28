# AR30 · The Bell Above the Clouds

28 December 2026 · Windows Unity 6000.3.23f1 · main at `95c19306` plus AR30.

## Decision and reference

The owner approved [G2](Arena-Implementation.md#approved-g2-roster-and-fairness) and selected **The Bell Above the Clouds** (ناقوس ابرها). Keep all 17 regular enemies, existing eligibility, promotions and summon ownership. Old Croaker and The Duneclaw enter solo rotation at W5. The same pair can draw in either order from W20 at 40% of eligible slots with no consecutive pairs. Keep 70% solo HP each, no damage bonus, the existing paired hop warning, 1.25 s from impact to the next major commitment while both live, two slabs, three native Scorplings, no external support or additional Hazard, one capped 15% heal and six seconds of rest. Ordinary Sunscar enemies and Duneclaw can precede a Campaign visit. The Apex and Buried King stay Campaign-exclusive. Other exclusions stand. Ranger duration and damage by kill order remain open balance observations.

[Approved concept](Arena-AR30/Concept.png) · [original gameplay reference](Arena-AR24-25/ranger-overlap3.jpg) · [AR09 geometry](Arena-AR09-Verification.md) · [AR24–25 cues](Arena-AR24-25-Verification.md) · [AR26 solos](Arena-AR26-Verification.md) · [AR27 ownership](Arena-AR27-Verification.md) · [AR28–29 pair](Arena-AR28-29-Verification.md)

The concept puts the bell and the eastern feathers together behind a corner fight. The real 36 m floor separates them. Each landmark is centred on its own side. At 57° pitch, zero yaw, 16 m distance and 60° short-side field the entire arch comes into view near the north wall. Its crown leaves the frame on the way back in. The centre stays open. No pursuit, framing, zoom, gameplay scale or controller change. The concept PNG lives only in this evidence directory.

## Production

[Generator](../../Tools/Blender/cloud_bell.py) · [model](../../Assets/_Project/Art/Environment/CloudBell.fbx) · [material](../../Assets/_Project/Materials/Environment/M_CloudBell.mat) · [shader](../../Assets/_Project/Shaders/S_CloudBell.shader) · [prefab](../../Assets/_Project/Prefabs/Arenas/Arena_Greybox.prefab)

The [KayKit inventory](../../Assets/ThirdParty/KayKit/VERSIONS.md) lists Dungeon 1.1 and Forest Nature 1.0 under CC0. I checked the banner and arch variants, rocks, Campaign ground and ruin materials and existing FBX import conventions. The stone profiles, heraldry, cloth and sky are original procedural geometry. No external model, image texture, download or new licence is needed. The prefab reuses the AR09 gameplay hierarchy, the existing navigation asset, URP and the existing ArenaPool. No changes to either Campaign or KayKit.

Headless Blender 4.1 builds seven named mesh subassets from a fixed seed. Geometry is already in Arena coordinates. The prefab references those subassets directly with identity child transforms. Repeated stones, feathers, banner details and cloud banks share generator functions. They are combined by visible region at export. Each region uses one submesh and the same opaque, single-pass material. The custom URP pass takes authored sRGB corner colours, converts in the vertex stage and uses alpha as a small cloth displacement weight. The bell, clouds and stone are stationary. No animation script, shadow pass, particle, texture, emission, probe, extra light or runtime material instance.

| Mesh | Triangles | Purpose |
| --- | ---: | --- |
| Slate | 1,432 | Staggered matte slabs, shallow bevels and recessed continuous bed |
| Parapet | 3,266 | Low navy curb, ivory edge, four corner caps, stepped string courses and buttresses |
| WingedBell | 3,590 | Dressed arch, keystone, stepped feathers, metal bell with dark mouth and clapper, two standards |
| TwinWings | 834 | Two upright feather fans at different heights on a cantilevered plinth |
| SouthFrieze | 692 | Horizontal relief below the sight line |
| WindBanners | 1,536 | Three forked standards on staggered piers |
| CloudSea | 7,134 | Opaque billows at several depths, faceted peaks, continuous 290 × 160 m lower layer |
| **Total** | **18,484** | **7 renderers, 31,019 imported vertices** |

### Iteration in the Editor

[Slate only](Arena-AR30/SlateStudy.jpg) · [rim and foundation](Arena-AR30/CornerStudy.jpg) · [early arch](Arena-AR30/ArchStudy.jpg)

These studies used the idle Run traversal fixture with the existing camera. Stage 1 and inactive Campaign counters are fixture artefacts. The temporary brown clear was exposed until the cloud layer was installed. The first import needed URP's explicit colour conversion include. A first pass revealed a reversed north axis. I corrected export winding and the axis, rebuilt overlapping blades as individual swept feather profiles, opened the bell mouth to the camera, lowered the arch crown, brought out the clapper and widened the centre banner support. The initial cloud polygons lost 25 triangles on import. Explicit triangulation before export removed the warnings. Extending skirts into the lowest bank removed cut edges. Narrower spires and softer blue shading keep the background below the contrast of actor cues.

The initial unoptimised mesh study had 23,206 triangles. Simplifying hidden foundation bevels and small joints reduced the parapet from 5,662 to 3,266. Reduced far-bank segmentation took the sky from 9,116 to 7,134 even after adding spires. Seven combined regions replace 36 greybox cube renderers. Geometry costs more than the primitive backdrop. A single shared material and fewer submissions are the trade.

## Geometry and isolation

The prefab GUID remains `8f6267080e189764cae8f16cb793630f`, the mode GUID `8ae14c4d91314193bc53e5569fc26cd3`, the saved floor `arena.greybox` and the navigation asset `864468b187b33ec419d541078d0472aa`. The unlisted Arena mode stays outside Campaign rosters. Public entry and public Resume stay off. No checkpoint, save version, enemy, hero, mode, scene or timing edits.

[GreyboxTests](../../Assets/_Project/Tests/Game/Arena/GreyboxTests.cs) reimport the floor, check references, actor envelopes and paths, and compare the shipped bake with a disposable rebuild from child physics colliders. One ground box tops out at Y = 0. Four overlapping wall boxes stop 148 rays at 18 m. The whole interior is clear, including the 16 × 16 m centre and all four square turns on the 12–16 m ring. Start is (0, −6) facing north. Each side has three markers at ±16 with transverse offsets −9, 0, +9. The middle and (±6, 0) pads have room for the largest checked radius including skin, 1.140 m. Sampling 1,225 integer positions produced a minimum half-width of 17.600 m. The 28 points give 756 ordered non-self routes. The tests cover sight, traces, ricochets and returning axes on all four sides. Ten switches to another floor and back check surface registration and reuse.

The first new bounds assertion caught the southern footing extending to Z = −17.192 **below** the floor. The generator had used the wide frieze dimension to taper both axes. It now uses the shorter dimension. The collision-only rebake already matched before the correction. The permanent checks cover decorative component types, material, shader errors, vertex colours, renderer and mesh integrity, shadow state, lights, modifiers, obstacles, links, and directional placement.


## Camera and visual comparison

All JPGs here are Unity Editor renders from the existing Run camera. Reviewed stills and reduced contact sheets with no audio cues. The capture helper renders the HUD with the camera into a target. Simulated left and right cutouts and landscape crops exercise layout in the Editor. They do not measure display colour, input or hardware safe areas on a phone.

| Approach | Greybox | 1280 × 720 | 721 × 720 | 1728 × 720 | Read at the wall |
| --- | --- | --- | --- | --- | --- |
| North | [Before](Arena-AR30/BeforeNorth.jpg) | [Bell](Arena-AR30/North.jpg) | [N](Arena-AR30/North721.jpg) | [N](Arena-AR30/North1728.jpg) | Dark bell, clapper, ivory stepped wings and arch. The continuous curb closes the base. |
| East | [Before](Arena-AR30/BeforeEast.jpg) | [Two wings](Arena-AR30/East.jpg) | [E](Arena-AR30/East721.jpg) | [E](Arena-AR30/East1728.jpg) | Offset upright feathers beyond the edge line. |
| South | [Before](Arena-AR30/BeforeSouth.jpg) | [Frieze](Arena-AR30/South.jpg) | [S](Arena-AR30/South721.jpg) | [S](Arena-AR30/South1728.jpg) | Broad horizontal wings stay below the player and the lower controls. |
| West | [Before](Arena-AR30/BeforeWest.jpg) | [Standards](Arena-AR30/West.jpg) | [W](Arena-AR30/West721.jpg) | [W](Arena-AR30/West1728.jpg) | Three separated navy cloths with ivory insignia. |
| Northeast | | [NE](Arena-AR30/NE.jpg) | [NE](Arena-AR30/NE721.jpg) | [NE](Arena-AR30/NE1728.jpg) | Northern wing tip and peaks |
| Southeast | | [SE](Arena-AR30/SE.jpg) | [SE](Arena-AR30/SE721.jpg) | [SE](Arena-AR30/SE1728.jpg) | Low return into the frieze |
| Southwest | | [SW](Arena-AR30/SW.jpg) | [SW](Arena-AR30/SW721.jpg) | [SW](Arena-AR30/SW1728.jpg) | Joined foundation and corner cap |
| Northwest | | [NW](Arena-AR30/NW.jpg) | [NW](Arena-AR30/NW721.jpg) | [NW](Arena-AR30/NW1728.jpg) | Peaks beyond the western shoulder |

[Start](Arena-AR30/Start.jpg) · [Centre](Arena-AR30/Centre.jpg) · [Traversal test](../../Assets/_Project/Tests/PlayMode/GreyboxTraversalTests.cs)

The W1 diagnostic shows the active Arena HUD at [north](Arena-AR30/W1North.jpg), [east](Arena-AR30/W1East.jpg), [south](Arena-AR30/W1South.jpg) and [west](Arena-AR30/W1West.jpg). Ranger was repositioned and healed for these four shots. The camera settled under normal follow behaviour. The southern relief stays below Ranger's feet during fire. On the west side the standards remain outside the incoming pack.

The traversal fixture keeps simulation idle. For each hero the test walks, pushes and exercises movement at four walls and four corners including hound exchange and Wind Glide. It checks actor framing and projects the four viewport corners to the lowest sky depth against the sky bounds and camera far clip at 1.0 and 2.4. Visual inspection complements the bounds test because a mesh can have holes inside its bounds. No clear colour, cut-off sky, floor gaps, false passage, hidden actor or warning behind a prop observed. A landmark can be partly outside the crop when approaching at an angle.

## Combat review

**Automated gameplay.** Boot → Menu → Run through the sheltered development route. Scripted gamepad input at 50 ms steps, live enemies, progression, attacks, damage, death and payout. No test damage, teleport or free healing in the six opening victories. Each reached W6 after W5 and paid 500 → 550 once. These are simulation seconds to Finish. No manual or device playtest is implied.

| Hero | Seed 1 Duneclaw | Seed 9 Croaker | W20 Duneclaw killed first · seed / seconds / HP lost | W20 Croaker killed first · seed / seconds / HP lost |
| --- | ---: | ---: | --- | --- |
| Ranger | 139.85 | 136.85 | 5 / 147.193 / 116 | 4 / 143.777 / 12 |
| Beastmaster | 140.05 | 126.65 | 4 / 53.949 / 44 | 5 / 65.004 / 4 |
| Dervish | 111.60 | 109.10 | 5 / 42.703 / 16 | 4 / 50.350 / 4 |

[Ranger projectiles](Arena-AR30/ranger-dune-opening.jpg) · [Beastmaster at phase change](Arena-AR30/beastmaster-dune-phase1.jpg) · [Beastmaster W6](Arena-AR30/beastmaster-dune-six.jpg) · [Dervish Slam](Arena-AR30/dervish-dune-Slam.jpg) · [Dervish W6](Arena-AR30/dervish-dune-six.jpg)

Cyan and silver attacks read against the slate. The warm sand discs remain distinct from the cool joints. The pets can cross the centre, track and swap on the perimeter. The targeting, projectile, returning axe, cover and crescent checks complement the captures. Croaker's [hop](Arena-AR30/dervish-win-hop.jpg), [lash](Arena-AR30/ranger-win-lash.jpg) and [landing](Arena-AR30/ranger-win-landing.jpg) retain their red outlines. Duneclaw's [Sweep](Arena-AR30/ranger-dune-Sweep.jpg) keeps its fan shape.

**Assisted setup and automated W20.** Reused disposable AR28 openings after assisted W1–19. Live W20 combat with scripted movement, target focus and normal attacks, movement recharge held unavailable. No teleports, scripted damage or test healing during those fights. Seed 4 places Croaker on the left pad and seed 5 on the right. All six victories recorded 261 after the first credit and 310 after both, a single capped heal, six seconds of rest, a fresh W21 warning and settlement to 810. The differences by hero and order persist.

[Arrival](Arena-AR30/Pair-arrival.jpg) · [seed 5](Arena-AR30/Pair-both.jpg) · [Croaker survives](Arena-AR30/Pair-survivor.jpg) · [seed 4](Arena-AR30/Reverse-both.jpg) · [Duneclaw survives](Arena-AR30/Reverse-survivor.jpg) · [cleanup](Arena-AR30/Pair-rest.jpg) · [W21](Arena-AR30/Pair-next.jpg)

Ranger seed 5 reproduces the hard sequence with Duneclaw first. At 28.502 s the [lash lane](Arena-AR30/Pair-brood-lash.jpg) passes three Scorplings. At 30.552 s the [Sweep](Arena-AR30/Pair-brood-Sweep.jpg) crosses two. Compare the hop at 32.802 s [before](Arena-AR30/BeforeHop.jpg) and [after](Arena-AR30/Pair-brood-hop.jpg). Its thin circular limit remains continuous over the floor joints. At 36.252 s the [Slam disc](Arena-AR30/Pair-brood-Slam.jpg) separates from the sand. The [walk out of the ring](Arena-AR30/Pair-brood-escape.jpg) remains visible against the northern rim. Boss bodies can still overlap each other and small adds. No new occlusion from architecture was seen.

**Controlled damage and assisted placement.** Seed 1 through W25 exercises the two slabs, three native adds, [support warning](Arena-AR30/ranger-supportCue15.jpg), [late pressure](Arena-AR30/ranger-pressure25.jpg) and [pin](Arena-AR30/ranger-pinned25.jpg). Successful slab baits gave 3 s at W5 and W25 versus 2 s on a miss at W15. Support counts were 2, 1 and 4 at W15, W20 and W25 in this solo sequence. Compare the [left cutout Sweep](Arena-AR30/ranger-sweep5-1080-left-en.jpg) and [right cutout Slam](Arena-AR30/ranger-slam15-1600-right-en.jpg).

Seed 298 through W11 exercised [Normal](Arena-AR30/Normal.jpg), [Horde](Arena-AR30/Horde.jpg), [Elite](Arena-AR30/Elite.jpg), [Survival](Arena-AR30/Survival.jpg), [Hunt](Arena-AR30/Hunt.jpg), [Ambush](Arena-AR30/Ambush.jpg), [Hazard](Arena-AR30/Hazard.jpg) and [solo boss](Arena-AR30/Boss.jpg). Off-screen arrows, arrival circles and the Hunt chevron keep their silhouettes. Compare [greybox](Arena-AR30/BeforeHazard.jpg), [overlapping warnings](Arena-AR30/ranger-overlap3.jpg), [narrow right](Arena-AR30/ranger-lock0-1080-right-en.jpg), [wide left](Arena-AR30/ranger-lock0-1600-left-en.jpg), [Beastmaster](Arena-AR30/beastmaster-trail.jpg) and [Dervish](Arena-AR30/dervish-trail.jpg). The strip has a jagged dark centre and uninterrupted red edges. All 15 walks out after a 0.35 s response cleared impact at 1.50 s. The AR24 route also exercised 104 repeated warning cycles and two southeast cancellations.

**Accelerated and diagnostic runs.** Controlled clears, healing and repositioning reached [W29 Ambush](Arena-AR30/Ambush29.jpg), [W32 Horde](Arena-AR30/Horde32.jpg) and [W33 split](Arena-AR30/Split.jpg). The W29 samples reached five simultaneous bodies by 20 s. W32 reached [14](Arena-AR30/HordePeak.jpg). At ten seconds 12 were active, also captured [on grey](Arena-AR30/BeforeHorde32.jpg). The separate seed 17 fixture granted levels and rented 18 enemies including an Elite Bullfrog, ranged attackers and support around an Axe Master before ordinary releases. [Casts](Arena-AR30/Cast.jpg) used Axe Storm and Whirling Axes. Compare eight projectile views [before](Arena-AR30/BeforePressure8.jpg) and [after](Arena-AR30/Pressure8.jpg) and the [observed peak of ten](Arena-AR30/Pressure10.jpg). Red effects can merge with one another at the player. The slate introduces no competing marks. The true upper bound remains unknown.

## Rendering cost

[30 matched pairs with camera coordinates and counters](Arena-AR30/costs.csv). Windows Editor with Direct3D 12, same project and URP configuration, 1280 × 720, full rendered frame including the HUD. Entries read greybox → sanctuary.

| Sample | Draws | Batches | SetPass | Triangles | Vertices |
| --- | ---: | ---: | ---: | ---: | ---: |
| Idle | 38 → 34 | 38 → 34 | 6 → 8 | 11,247 → 28,919 | 14,523 → 44,090 |
| Normal | 51 → 41 | 51 → 41 | 12 → 14 | 23,041 → 40,641 | 21,479 → 50,902 |
| W29 Ambush 20 s | 68 → 58 | 68 → 58 | 22 → 23 | 377,057 → 394,657 | 291,398 → 320,821 |
| W32 Horde 10 s | 79 → 69 | 79 → 69 | 26 → 28 | 39,635 → 57,235 | 32,015 → 61,438 |
| Hazard | 59 → 49 | 59 → 49 | 18 → 20 | 21,165 → 38,765 | 20,775 → 50,198 |
| W5 Croaker | 50 → 40 | 50 → 40 | 13 → 14 | 14,790 → 32,390 | 16,858 → 46,281 |
| W20 hop and brood | 75 → 65 | 74 → 64 | 20 → 21 | 22,214 → 39,814 | 21,581 → 51,004 |
| Stress, eight shots | 149 → 139 | 144 → 134 | 37 → 38 | 431,405 → 449,005 | 337,940 → 367,363 |
| Stress, ten shots | 145 → 135 | 137 → 127 | 39 → 41 | 429,181 → 446,781 | 332,461 → 361,884 |

For the isolated comparisons a temporary test rebuilt the original 36 visual cubes from the baseline prefab with their transforms, materials and shadow settings. It switched only the visible surface in paused gameplay. The pair samples instead compare separate runs of the original and dressed prefabs at matching seed, cue and camera coordinates. UnityStats exposed the preceding completed camera render. Read each isolated capture on the next distinct frame, discarded same-frame layout sweeps and checked the repeat of each swapped view. These are individual samples. Draw counts depend on frustum and actor placement.

At eight and ten projectile views the diagnostic found three existing Moss Shaman meshes active in the camera frustum. Shaman_Body contains 179,970 triangles, ShamanStaff_Wood 146,765 and ShamanStaff_Seed 33,231. Together they account for 359,966 triangles of source geometry before adding the floor or any other enemy. This explains the scale of the pressure outlier. The W29 jump is similar but was not independently traced per renderer. Review this shared character first when profiling devices. Changing an enemy asset would affect Campaign and falls outside AR30.

The Editor reported 1,225,336 bytes across the seven mesh objects via Profiler.GetRuntimeMemorySizeLong. ShaderUtil returned SRP Batcher compatibility code 0 for subshader 0. Actual SRP batch grouping needs a frame capture. The seven unique meshes share one material, down from two. They have no texture slots or added texture memory. Read/Write is off. No static batching or GPU instancing needed for seven distinct regions. Recorded static batches, instanced batches and shadow casters were all zero. Opaque depth testing avoids transparent cloud blending. The sky and recessed bed overlap the floor in projection and cloud banks overlap one another. Pixel overdraw was not quantified. ArenaPool loads the hierarchy on first rental and reuses it. There are no additional scripts, per-frame component searches, managed allocations or object creation paths in the art. No isolated load-time or GC timing measurement was taken.

[Mobile budgets](../GameDesign.md) are below 50 draws and 100k triangles on low, below 100 and 300k on mid/high. In the Editor, ordinary, Hazard and solo samples fall within the lower numbers. Horde and paired combat exceed the low draw target. W29 exceeds the high triangle target and the synthetic stress case exceeds both high targets even on the greybox. The art reduces submissions but typically adds 17,600 triangles, 29,423 vertices and one or two SetPass calls. Do not infer frame rate from these counts. Frame Debugger was unavailable in the graphics-enabled batch Editor with no interactive project session attached. GPU time, actual mobile batching, thermal behaviour and the 30/60 fps targets remain unverified on devices.

## Verification record

Unity 6000.3.23f1 on Windows. The Unity CLI showed no active project Editor and the MCP relay exposed no usable session. Ran the repository UnityChecks batch route with graphics in the unlocked worktree. Used a temporary runner copy for method filters so the XML selector also accepts fully qualified method names. Each run has its own XML. Checked UTC start against submission and checked selected cases by name. No package or project settings changes retained.

The EditMode scope follows the prefab and its callers. It includes Greybox, Arena pool, spawns, flow, entry, composition, mix, view, launch, reload, disk, snapshot, scoring and settlement, FollowCamera, pet views, follow and Hunt, projectiles, targeting, axes, slabs, Duneclaw and Croaker, brood telegraphs and Jungle rotation. PlayMode covers Boot, Menu and Run, warning release, traversal, combat, Dervish movement, stage switching, save recovery and scene teardown. DervishMotionTests belongs to PlayMode. An initial EditMode selection did not match it. All 83 cases ran in the corrected mode. The repository whitespace gate checked both changed C# files with no formatting changes.

| Scope | UTC start | Total | Passed | Failed | Inconclusive |
| --- | --- | ---: | ---: | ---: | ---: |
| Greybox PlayMode | 11:32:17Z | 8 | 8 | 0 | 0 |
| Art study | 11:49:02Z | 1 | 1 | 0 | 0 |
| Initial EditMode | 11:58:39Z | 954 | 953 | 1 | 0 |
| Combat and capture | 12:01:40Z | 26 | 13 | 13 | 0 |
| Recovery, traversal, Hazard, solo and Dervish | 12:17:01Z | 95 | 95 | 0 | 0 |
| Extended pressure and density | 12:29:18Z | 2 | 2 | 0 | 0 |
| Final EditMode, 30 fixtures | 13:10:48Z | 954 | 954 | 0 | 0 |
| Final uninstrumented traversal, routing and warnings | 13:13:04Z | 8 | 8 | 0 | 0 |
| Mesh diagnostic, first attempt | 13:16:55Z | 2 | 0 | 2 | 0 |
| Mesh diagnostic and W1 edges | 13:18:39Z | 2 | 2 | 0 | 0 |

**Latest distinct results.** EditMode 954/954. PlayMode 110/110 including 107 repository cases and three temporary diagnostics. Zero failed, skipped or inconclusive in the latest results. Repeated cases counted once by full name. The eight final uninstrumented cases are a subset. This focused selection does not reassess the wider AR01 baseline failures.

### Failures investigated

- `Soulvail.Tests.Game.Arena.GreyboxTests.SanctuaryUsesOpaqueSharedGeometryOutsideTheSimulation` caught the southern base taper described above. Rebuilt and imported the corrected model.
- The initial temporary density fixture left W11 while an asynchronous write was still completing. This left a successor without its predecessor in the disposable test location. The save guards correctly blocked later launches. Waited for acknowledgement before leaving and reran in a clean sheltered session. No save recovery rules were relaxed. The 13 downstream failures were the following PlayMode cases.
  - `ArenaOpeningTests.SanctuaryPressure`
  - `ArenaOpeningTests.SoloSequence`
  - `ArenaOpeningTests.WalkAndRead("ranger")`
  - `ArenaOpeningTests.WalkAndRead("beastmaster")`
  - `ArenaOpeningTests.WalkAndRead("dervish")`
  - `ArenaRoutingTests.AlternateShelteredRunsAcrossRestart`
  - `ArenaRoutingTests.RecoverPreparedAndUnpaidThenDismissInDifferentRoots`
  - `ArenaWarningTests.WarnMoveReleaseAndUnload("character.ranger")`
  - `ArenaWarningTests.WarnMoveReleaseAndUnload("character.beastmaster")`
  - `ArenaWarningTests.WarnMoveReleaseAndUnload("character.dervish")`
  - `GreyboxTraversalTests.TraverseAndUnload("character.ranger")`
  - `GreyboxTraversalTests.TraverseAndUnload("character.beastmaster")`
  - `GreyboxTraversalTests.TraverseAndUnload("character.dervish")`

- The temporary mesh inspection in `ArenaOpeningTests.SanctuaryEdges` and `ArenaOpeningTests.SanctuaryPressure` assumed a MeshFilter on Place Dust and Axe streak respectively. Used TryGetComponent for renderer types without a mesh filter and repeated both checks. All instrumentation, temporary prefab copies and capture code removed.

### Isolation and closeout

Compared serialized components with the baseline. Only the ground object's renderer and filter references and the root child list changed among retained objects. The removed components are 36 mesh filters, 36 renderers and 35 decorative transform/object pairs. The seven new transform/object pairs have only a filter and renderer each. Campaign stage assets, the mode, saved floor key, baked NavMesh, camera, balance, menus and public Resume are unchanged. Alternating sheltered runs, restart, prepared and unpaid recovery and the W20 checkpoints exercise compatibility.

Before testing, recorded SHA-256 or absence across profile, run and Arena including temporary, bak and backup slots. Parked the original profile separately with a verified copy outside the project. After Editor shutdown restored the original and checked the same SHA-256 and all eleven original absences. No user data or save identifiers in this report.

AR30 meets the environment acceptance checks. The measured render budget risks remain for device verification. AR31–32 is next and has not started.
