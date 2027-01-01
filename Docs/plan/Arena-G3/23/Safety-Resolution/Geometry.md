# G3-23 walking budgets and reachability

[Decision and verification](Verification.md) · [Safety matrix](Matrix.md) · [Original opening](../Pair.json) · [PlayMode source](../../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Explosive.cs)

## Arena and measurement method

Windows Editor, graphics enabled, Boot → sheltered Resume → W26 Horde, seed 392, Ranger, bare Arena. XZ metres, seconds of unpaused wave time. All new walks use Input System gamepad events, InputAdapter, RunTicker, PlayerMotor, PlayerView, CharacterController, SnapshotBuilder and the normal damage consumer. Simulation steps are controlled with captureDeltaTime. Observed FPS on a phone is outside this test.

The [floor](../../../../../Assets/_Project/Prefabs/Arenas/Arena_Greybox.prefab) has half size 18, a 36 × 36 ground box and four wall boxes. Raycasts .5 m up and 1 m off centre hit the inside faces at ±18. The live controller has .45 radius and .045 skin. Its feet settle at Y ≈ .045. The mesh samples at Y ≈ .05. [ClearApproach](../../../../../Assets/_Project/Game/Adapters/SnapshotBuilder.cs) checks the footprint against PlayBounds, samples an exact starting tile within .12 m, samples the destination within .3 m, then checks the nav ray and both cover traces. The blast uses the ingested centre in XZ only.

| Approach from 16.9 on each active axis | Side contact and rest after release | NavMesh XZ sample | ClearApproach to centre at .495 |
|---|---|---|---|
| East, west, north, south | (±17.505,0) and (0,±17.505) | All four axes match 17.49, 17.505, 17.506 and 17.6 | First two pass, last two fail |
| NE, SE, NW, SW | Every sign pair (±17.51818,±17.51818) | Same four samples in each corner | Same result |
| Shallow approach in NE, 60 Hz | z reached 17.54173 during the walk | Outside the approved box | No clearance credit |

The perimeter test sets up each start independently, walks ten 50 ms steps into the wall, then releases. Velocity is 2.66667 m/s on the first powered step, then 3.2 at full stick, 1.2 on the first released step and zero on the second. Continuing to press at a wall retains motor intent despite zero resolved travel. The ingested pose trails the view by one move. Controller skin is not a hard extra .045 m wall. A conservative route must remain inside ±17.505. For a separate physical check, even allowing the bare .45 capsule to touch the wall gives ±17.55. We also evaluate a deliberately looser ±17.595, allowing a full skin of penetration. The observed contact samples do not establish an exact global physics limit.

## Corner geometry and walking budgets

As in the original inset, roll first, set P=(17.49,17.49), put #5 at (15.22,15.22) with 1 HP, restore normal fire rate and let the genuine Ranger arrow kill it. The game places C=(15.99208,15.96641) at 4.25 and the deadline at 5.75. No placement during escape. The following bound ignores other enemies, any acceleration cost unless specified, obstructions and required turns. It covers curved paths too, since displacement cannot exceed total travel. It assumes walking without external propulsion.

Let (a,b)=P−C=(1.49792,1.52359), with h the space from P to either outer centre limit. An endpoint displacement (u,v) obeys u²+v² ≤ L² and u,v ≤ h. Maximise (a+u)²+(b+v)². On the arc the variable part is 2(au+bv). Its unconstrained maximum points through both walls and the opposite stationary point is a minimum. The straight boundary pieces are convex quadratics, so the global maximum occurs at one of

```text
(h,h)    (h,−sqrt(L²−h²))    (−sqrt(L²−h²),h)
```

All tabulated lengths exceed √2 h. Use the largest distance to C among these endpoints. Signs reflect for other corners. No sampling or solver heading is needed. The fixed 1.5 s promise reserves .4 s for response. At speed v the cruise upper bound is 1.1v and the linear .06 s ramp gives 1.07v. Values below use the logged rounded centre, with rounding at display only.

| Walking assumption | L | Best separation at ±17.505 | At ±17.55 | At ±17.595 |
|---|---:|---:|---:|---:|
| 3, instantaneous | 3.30000 | 2.36952 | 2.39860 | 2.42771 |
| 3, continuous ramp | 3.21000 | 2.30182 | 2.33175 | 2.36170 |
| 3, discrete 20 Hz | 3.27500 | 2.35056 | 2.37988 | 2.40922 |
| 3.2, instantaneous | 3.52000 | 2.54085 | 2.56798 | 2.59515 |
| 3.2, continuous ramp | 3.42400 | 2.46514 | 2.49309 | 2.52109 |
| 3.2, discrete 30 Hz | 3.47259 | 2.50329 | 2.53082 | 2.55839 |
| 3.2, discrete 60 Hz | 3.44889 | 2.48464 | 2.51237 | 2.54015 |

Thus 2.36953 is a valid rounded-up bound. At the approved walking ceiling the inset forces actual containment even under relaxed wall assumptions. Full native speed still cannot clear 2.995. Changing the number of search headings cannot change these bounds. Damage is avoidable in some native samples. A failed walk search alone says nothing definitive about a paid hit.

## Actual gameplay hit radius comparison

Impact tests are inclusive at 2.5. Certification requires strictly beyond 2.995. The original boundary tests include equality, adjacent floats, opposite signs and vertical offsets. The step rate below applies **after death**, keeping the same genuine death and AI history in every row. Queue input one step before .4 for delivery at .4. For f steps per second, sum min(target speed, base speed × k/(.06 f))/f over powered steps k=1 through 1.1 f. The motor integrates the new velocity first. The impact snapshot excludes movement flushed after the hit.

| Layout | Base → requested m/s | Hz | Input direction | Impact X,Z | Distance | Gap to 2.5 / 2.995 | HP lost |
|---|---|---:|---|---|---:|---|---:|
| inset | 3 → 3, test stat | 20 | west | 14.215,17.49 | 2.340799 | −.159201 / −.654201 | 12 |
| paced | 3.2 → 3, stick only | 20 | west | 14.20667,17.49 | 2.347131 | −.152869 / −.647869 | 12 |
| native | 3.2 → 3.2 | 20 | west | 13.99667,17.49 | 2.510578 | +.010578 / −.484422 | 0 |
| native30 | 3.2 → 3.2 | 30 | west | 14.01741,17.49 | 2.494125 | −.005875 / −.500875 | 12 |
| angle30 | 3.2 → 3.2 | 30 | normalised (−1,.004) | 14.01744,17.50389 | 2.502611 | +.002611 / −.492389 | 0 |
| native60 | 3.2 → 3.2 | 60 | west | 14.04111,17.49 | 2.475399 | −.024601 / −.519601 | 12 |
| angle60 | 3.2 → 3.2 | 60 | normalised (−1,.015) | 14.04150,17.54173 | 2.507267 | +.007267 / −.487733 | 0 |

All seven gave NoWalk. The 60 Hz glancing escape uses space the clearance check excludes. The 30 Hz glancing miss is inside the box. Neither supplies the missing body clearance. A 3 m/s stick target on unchanged Ranger is available but accelerates at 3.2/.06. It is a voluntary partial input. It cannot establish a native 3 m/s maximum.

## Production reachability

The [selector and combat evidence](../Verification.md) and the repeated switch and draw tests distinguish drawing a recipe from playing it. The current gate prevents new assignments. The real loader accepts the frozen v2 opening with #1 Armored, #4 Explosive Scorpion and #5 Explosive Frog among 32 appointments. Fresh selection in the copied eligible catalog reproduces the schedule. The current seven-switch draw has neither explosion. The chases below begin at (0,−6) from that unedited opening, with no repositioning, weapon changes, wounds, injected damage, forced attacks, generated enemies, stat edits, skills or targeting instructions.

| Question | Evidence and classification |
|---|---|
| Can the exact scripted history happen from Pair? | At 4.25 s the corner is 29.286 m from entry. Even allowing **two** full 5 m rolls on the 2.5 s cooldown plus uninterrupted 3.2 × 4.25 m walking gives only 23.6 m for this unspent build. The scripted 1 HP wound is also artificial. The test's timed setup cannot be used as a natural trace. |
| Can the same **coordinates of both actors** occur later? | The player reaches (17.49,17.49) with sticks alone. The exact simultaneous #5 centre (15.99208,15.96641) has neither been observed under ordinary input nor excluded at later times. The exact forced-hit geometry remains a controlled counterexample. No frequency inference. |
| Can a clearance-impossible death occur naturally? | Yes, on a legal replay. In chase-frog hold NE to the corner, release for three steps, trim once with the stick to (17.49,17.49), release and let Ranger shoot. At 19.65 s, ten Ranger shots fired in total, #5 dies at (17.01045,16.74025). Resting P, 33 candidates, NoWalk. Even with **no** other bodies and L=3.30 the maximum is 2.92226 at ±17.505, 2.93386 at ±17.55. The 3.21 m ramp gives 2.83549 in the legal box. This independently defeats the universal guarantee. |
| Does that prove unavoidable native damage? | No. Full west after .4 led to (16.73289,17.53389), only .840776 from #5. Other attacks reduced HP from 68.30 to 38.30 before the burst. The blast took zero additional HP. A defense is never counted as a route. |
| Can a genuine explosion actually cost HP in an input-only replay? | Yes. In chase-scorpion use the same NE route, releasing at step 100 and resuming at 143 before the same trim. At 14.35 s, four Ranger shots, #4 dies at (17.15388,16.04845). 33 candidates, NoWalk. Full west after .4 reached (16.70503,17.50695), distance 1.526011. The burst itself took 118.30 → 106.30. This is a paid hit on one obstructed trajectory. Other trajectories are unproven. |
| Native speed and control | [ArenaRecorder.SupportsHero](../../../../../Assets/_Project/Core/Save/ArenaRecorder.cs) admits Ranger 3.2, Beastmaster and Dervish 3.1 from the character assets. Oathbound's authored 3 is outside this roster. Fleet Foot, Hit and Run and Wind provide bonuses. Pair has 29 unspent points. No 2.7, 2.8 or 3 maximum was established on this replay. A smaller stick throw is possible. Enemy CrowdControl slows the enemy. Veilrot claiming and Gravemaw are outside this regular fight. Marksman Killshot can voluntarily hold the motor for .7 s on a different build. Its exact overlap with a lethal here is unproven. |

## A genuine lethal with no physical escape at the cap

The south-east Scorpion trace establishes the same class of forced geometry as the controlled Frog. It uses only ordinary movement and standing still to fire. The same geometry need not be engineered into a save or assigned to a specific corner at spawn.

1. Replay Pair. At .05 s steps send normalised (1,−.55), release at step 60 to shoot, resume with normalised (1,−.76) at step 113.
2. After both absolute coordinates reach 17.4, keep walking for four steps against the walls. Release for three steps. Trim with one partial stick input equal to the remaining XZ vector to (17.49,−17.49) divided by .16, corrected for stick dead zone, then release.
3. Ranger fires automatically. The fourth shot leaves #4 dead at wave time 10.15, C=(15.90373,−15.94772). P=(17.49,−17.49), stationary, full 168.30 HP. NoWalk after 33 candidates. Walk after the same .4 s reaction. Impact stays at 11.65.

Reflect Z. Now (a,b)=(1.58627,1.54228). Initial distance is 2.21244. At L=3.30 the maximum distance is **2.377714** for h=.015, **2.407876** for h=.06 and **2.438053** for h=.105. At L=3.21 inside the legal box it is 2.311977. A test independently bounds the two arc endpoints by extending their inward components to the full 3.30, which only increases distance here. Even this relaxation fails at 2.5. No body, other attack, reaction hit or search failure is needed.

At native speed the instantaneous 3.52 m bound is 2.544664 in the legal box, still short of 2.995. A hit on one heading alone cannot establish that every native direction loses HP.

The three south-east runs in p11 have identical history through death. Their only difference is the stick after reaction. No other hit changed HP between this death and impact.

| Replay and escape at 20 Hz | Target m/s | Ingested X,Z at 11.65 | Distance to #4 | HP before → after burst |
|---|---:|---|---:|---|
| chase-inset, west | 3.2 | 13.99667,−17.49 | 2.452659 | 168.30 → 156.30 |
| chase-cap, north | 3 via partial stick | 17.49,−14.20667 | 2.355314 | 168.30 → 156.30 |
| chase-north, north | 3.2 | 17.49,−13.99667 | 2.514527 | 168.30 → 168.30 |

Full north therefore avoids this blast by .014527 m. Even this successful walk falls .480473 m short of certification. Neither the 3 m/s ceiling nor clearance may be silently replaced by the native result.

### Input-only visual evidence

[South-east at +1.45](ChaseInset.jpg) shows the near-complete warning and the westward attempt beside the wall, 168 HP displayed. [North-east at +1.45](Chase.jpg) shows the other Scorpion warning among several bodies with 118 HP displayed. Both are muted 1280 × 720 production views. The corner wall occludes part of the footprint and bodies cover part of the inner fill. The exposed rim remains visible. Coordinates and damage come from the snapshot and burst callback. Neither image establishes collision bounds. Unchanged coverage of mirrored insets, languages, crowding, reuse and cleanup remains in the [original visual review](../Presentation.md).
