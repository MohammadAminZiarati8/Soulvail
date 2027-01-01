# G3-21 combat measurements

[Verification](Verification.md) · [Core cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Enraged.cs) · [Unity timing](Timing.txt)

## Authority and order

The [accepted plan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) supplies one boxed Enraged payload. [ArenaSpawns](../../../../Assets/_Project/Core/Director/ArenaSpawns.cs) authorizes the wave, ordinal, role, archetype and parent. [ArenaEnemyRuntime](../../../../Assets/_Project/Core/Ai/ArenaEnemyRuntime.cs) owns the binding, count and nullable last gain. The deadline is last gain plus StackSeconds on that life’s double simulation clock. Only the current physical ID owns the direct input to CrowdControl. Commit reads the current logical count. No second damage stat, independent status, event subscription, death history or mid-fight save.

1. Pause, Skills, tree, suspension, stopped runs, durable holds and nonpositive or invalid Arena deltas cannot advance combat. RunSession advances eligible time. ArenaFlow enters the frame and removes absent live appointments. A missing body parks HP and its binding, loses physical authority and cannot acquire stacks. An active Enraged lifetime still ages through a re-warning, so even repeated loss cannot buy time. Inactive time without a body has no gameplay consequence. Other effects retain their existing missing-body rules.
2. EnemySystem.Ingest installs the current positions and reconciles Commander. AdvanceLives now follows ingestion so a due Unyielding death uses the new poses. All eligible clocks advance and all due stacks expire before any ordinal processes regeneration or delayed lethal ownership. As with Berserker, elapsed differences are compared at authored float precision after double accumulation. Equality expires. A death at the boundary starts at one, even when the recipient ordinal follows the victim. No partial ticks, independent timers or catch-up.
3. Player combat and timed attacks can kill before enemy decisions. EnemySystem ticks control and poison before behaviour. Pets, ground strikes and projectile arrivals can resolve later. A hit reported outside the main step uses the current ingested poses and time. No extrapolation across knockback, flight or subsequent motor movement.
4. HP resolution alone decides death. FinishDeath banks a genuine EnemyDeath in resolver order before release. At this edge a current dead appointed victim offers one gain to each live Enraged rental in ordinal order. Use SpawnDirector.DistanceSquaredXZ on the live source and the captured victim position, inclusive, no elevation, sight or epsilon. Clamp the count and always replace the stamp. Same-step gains commute. A later source death removes its own state. The synchronously consumed binding rejects replay and stale IDs. A new admission cannot see an earlier fact. XP, rewards, shards, effective damage and kill ownership stay on their original paths.
5. The existing drain resolves identity and objective credit separately. Player death still takes precedence over a simultaneous clear. Recovery retires survivors without deaths. The director admits and repairs via ordinary warnings. ArenaCues samples the bound life at draw time. A corpse, retired body, old rental or stale callback cannot hold a pin or fire. The next accepted opening starts cold.

## Numerical references

Scorpion ruler uses 100 HP, authored 10 damage, 5 m/s, no depth, Commander, haste or slow unless stated. Tests read actual MoveSpeed and CommitContact. The separate windup cases below verify delivery. Values rounded to the displayed precision. Core comparisons use 0.00001 for speed and commitment and 0.0001 for HP deltas.

| Reference | Expected | Observed |
|---|---|---|
| A · 0–5, sixth, expiry, new | attacks 10/11/12/13/14/15/15/10/11 | 10/11/12/13/14/15/15/10/11 |
| A · speed | 5/5.25/5.5/5.75/6/6.25/6.25/5/5.25 | 5/5.25/5.5/5.75/6/6.25/6.25/5/5.25 |
| B · 7.999/8/8.001 m | cold 1/1/0, active 2/2/1 | 1/1/0 and 2/2/1, outside stamp unchanged |
| C · gains at 0/3/7 | deadlines 8/11/15 | three at 8, 11 and 14.9990234375, none at 15 |
| D · sixth at 11.5 | deadline 12 → 19.5 | five at 12 and 19.4990234375, none at 19.5 |
| E · mixed then overflow | 4 then 5 | 4 at 14 and 6 m/s, 5 at 15 and 6.25 m/s |
| F · +20% and +30% damage, counts 0/1/3/5 | 12/13.2/15.6/18 and 13/14.3/16.9/19.5 | 12/13.2/15.6/18 and 13/14.3/16.9/19.5 |
| F · +10% and +15% movement | 5.5/5.775/6.325/6.5 and 5.75/6.0375/6.5/6.5 | 5.5/5.775/6.325/6.5 and 5.75/6.0375/6.5/6.5 |

### A and D · progression

XZ in metres, all at Y=0. Time is simulation seconds since binding. Damage and movement columns are the direct percentages. Fire and digit show the corresponding presentation state, cross-checked in a separate real-camera sequence with distinct IDs and times. Cold keeps the ember icon.

| t | Source | Victim | Source XZ | Victim XZ | m | Classification | Gain | Before | After | Old due | New due | Damage % | Move % | m/s | Commit | Fire | Digit |
|---:|---:|---:|---|---|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 0 | 1 | – | 0,0 | – | – | admission | no | 0 | 0 | – | – | 0 | 0 | 5 | 10 | 0 | – |
| 0 | 1 | 2 | 0,0 | 1,0 | 1 | piercing | yes | 0 | 1 | – | 8 | 10 | 5 | 5.25 | 11 | 1 | 1 |
| 1 | 1 | 3 | 0,0 | 2,0 | 2 | piercing | yes | 1 | 2 | 8 | 9 | 20 | 10 | 5.5 | 12 | 2 | 2 |
| 2 | 1 | 4 | 0,0 | 3,0 | 3 | piercing | yes | 2 | 3 | 9 | 10 | 30 | 15 | 5.75 | 13 | 3 | 3 |
| 3 | 1 | 5 | 0,0 | 4,0 | 4 | piercing | yes | 3 | 4 | 10 | 11 | 40 | 20 | 6 | 14 | 4 | 4 |
| 4 | 1 | 6 | 0,0 | 5,0 | 5 | piercing | yes | 4 | 5 | 11 | 12 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 11.5 | 1 | 7 | 0,0 | 8,0 | 8 | boundary | yes | 5 | 5 | 12 | 19.5 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 12 | 1 | 7 | 0,0 | 8,0 | 8 | duplicate hit | no | 5 | 5 | 19.5 | 19.5 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 12 | 1 | 8 | 0,0 | 8.001,0 | 8.001 | outside | no | 5 | 5 | 19.5 | 19.5 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 12 | 1 | 9 | 0,0 | 0,0 | 0 | native summon | no | 5 | 5 | 19.5 | 19.5 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 12 | 1 | 10 | 0,0 | 1,0 | 1 | despawn | no | 5 | 5 | 19.5 | 19.5 | 50 | 25 | 6.25 | 15 | 5 | 5 |
| 19.5 | 1 | – | 0,0 | – | – | expiration | no | 5 | 0 | 19.5 | – | 0 | 0 | 5 | 10 | 0 | – |
| 20 | 1 | 11 | 0,0 | 2,0 | 2 | piercing | yes | 0 | 1 | – | 28 | 10 | 5 | 5.25 | 11 | 1 | 1 |

### B · distance and moving rentals

Both cold and already active sources saw 7.999, 8 and 8.001 m along ±X, ±Z and diagonals (0.6,0.8) and (−0.8,0.6) at Y=10. At the diagonal edge the actual vectors were (4.8,6.4) and (−6.4,4.8). Ground readings rounded to the same three distances on all six rays. No increase or refresh outside. In a moving pair, source X 0 → 2 and victim X 10 → 9 at height 8 gave 7 m and one gain. Source X 2 → −1 and a new victim X 1 → 7.001 left 8.001 m and the same deadline. For delayed lethal, a source moving 0 → 1 and victim 10 → 9 gave a fresh stack at exact expiry. Reversing the approach from 4 → 9.001 gave zero. In PlayMode knockback moved X 3 → 4 at Z offset −3 from source X −4, crossing from √58 to √73. Death outside did nothing.

### C · partition comparison

| Simulation schedule | Deadlines at gains | Counts at 8 / 11 / 14.9990234375 / 15 | Gain at 15 | Gain at 22.9990234375 | After large crossing |
|---|---|---|---|---|---|
| Single advances | 8/11/15 | 3/3/3/0 | 1 due 23 | 2 due 30.9990234375 | 0 |
| 1/32 s plus remainder | 8/11/15 | 3/3/3/0 | 1 due 23 | 2 due 30.9990234375 | 0 |
| .375 + .0625 + remainder | 8/11/15 | 3/3/3/0 | 1 due 23 | 2 due 30.9990234375 | 0 |

Zero delta held the stamp. The final pre-boundary sample was 1/1024 s early. Exact means the first eligible simulation step reaching the deadline at float duration precision. The camera step was 0.05 s.

### D · maximum refresh

| Trial | Gains / observation | Count | Deadline |
|---|---|---:|---|
| Sequential | 0, 1, 2, 3, 4 | 5 | 12 |
| Same life | 11.5 | 5 | 19.5 |
| Invalid inputs | 12 | 5 | 19.5 |
| Same life | 19.5 | 0 | none |
| Repeated mass case | three at 1, then one each at 2 and 3 | 5 throughout after reaching cap | 9 → 10 → 11 |

### E · simultaneous death comparison

| Order | Genuine facts at t=0 | Qualifying | Result | Three more at t=1 |
|---|---|---|---|---|
| Forward | 2,3,4,5,6,7 | 2,3,4,5 | 4 due 8 | 5 due 9 |
| Reverse | 7,6,5,4,3,2 | 5,4,3,2 | 4 due 8 | 5 due 9 |

IDs 2–5 died at 1, 2, 3 and 8 m. ID 6 died at 9 m. ID 7 was a summon. Despawning ID 8 supplied no fact. Separate isolated comparisons used two Enraged lives, shared and one-sided gains, independent expiration, repairs and a dying Enraged neighbour. Production admits at most one.

### F · movement

Uncapped columns are arithmetic references for 5 m/s times wave factor times (1 + direct). Actual values come from the positive capped stat. Count order is 0, 1, 3, 5.

| Wave input | Uncapped | Measured after 1.30 ceiling |
|---|---|---|
| Neutral | 5 / 5.25 / 5.75 / 6.25 | 5 / 5.25 / 5.75 / 6.25 |
| W16 +5% | 5.25 / 5.5125 / 6.0375 / 6.5625 | 5.25 / 5.5125 / 6.0375 / 6.5 |
| W21 +8% | 5.4 / 5.67 / 6.21 / 6.75 | 5.4 / 5.67 / 6.21 / 6.5 |
| W26 +10% | 5.5 / 5.775 / 6.325 / 6.875 | 5.5 / 5.775 / 6.325 / 6.5 |
| Late +15% | 5.75 / 6.0375 / 6.6125 / 7.1875 | 5.75 / 6.0375 / 6.5 / 6.5 |

### Attack commitment

Authored × wave × (1 + count × accepted damage + one Commander contribution). The direct movement term also uses the original percentage times count. ChaserBehaviour stores the result at windup. A committed melee still requires a surviving attacker and valid strike. No cadence, incoming mitigation, healing, maximum HP, attack timing or damage effect was added.

| Count at commitment → delivery | Scorpion commit / received | Frog commit / received |
|---|---|---|
| 0 → 1 | 10 / 10 | 8 / 8 |
| 1 → 5 | 11 / 11 | 8.8 / 8.800003 |
| 5 → 5 refresh | 15 / 15 | 12 / 12 |
| 5 → 0 | 15 / 15 | 12 / 12 |
| 0 → 0 next | 10 / 10 | 8 / 8 |
| Death during next windup | 10 / 0 | 8 / 0 |

The isolated commitment case advances the logical timer during windup. PlayMode separately crosses actual deadlines during gameplay. Already released shots retain their stored payload through later changes and shooter reuse.
