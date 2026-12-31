# G3-11 · Growth alone

31 December 2026 · [Phase B](../../Arena-G3-Improvements.md#phase-b) · **Measurement passed. Balance remains under review.** No production changes. Unity 6000.3.23f1, automated Core practice, two seed clusters, no human or device sample.

**Keep the approved settings unchanged for the next comparison.** Growth produced more opportunities for enemies to act on the same cleared waves. Most enemies still died before executing anything. Marksman still dispatches many targets in one hit. Axe Master lost a cap completion and faced the largest late sustain problem. An additional general HP increase would be a poor first response.

[Methods, counters and exact reproduction](Methods.md) · [Raw runs, event traces and walks](raw.tar.gz) · [Encounter pairs with absolute and relative changes](encounters.csv.gz) · [Body outcomes](bodies.csv.gz) · [Path distributions](distributions.csv.gz) · [Draws and G3-24 keys](draws.csv)

## Comparison boundary

All arrows run from the [AR38–40 candidate](../../Arena-AR38-40-Verification.md) at `09d20d343749b163314acd56050535c94117b664` to `39074d068aac9f6e7a6eed152357dde0f1999b81` on main. The old build reproduced every column of all 82 selected natural rows in both [after](../../Arena-AR38-40/after.csv.gz) and [switch](../../Arena-AR38-40/switch.csv.gz), plus all six first completed-build W13 controls in after. The other historical counters come from running that revision again. Before predates the arrival changes. The switch policies, earnings, distributions, XP and audit sheets supply context only.

- G3-01 changed paired Croaker timing. Both sampled boss slots were solo. G3-02–04 covered completion, markers and presentation. The pilot observes Core targets and cues. G3-05–08 added authoring, capture and replay. No saved opening was loaded. The old and current runs agree exactly for all 30 natural W1–5 rows. No changes to shared hero or enemy data, purchases, XP, rests, recovery, rewards or selection.
- G3-09 and 10 jointly replace the old regular factors. Every current plan reported `arena.regular-movement`. All eight modifier gates were off, with zero assignments. Boss progression remains inactive, with Duneclaw W5 and solo Croaker W10 on both seeds. The reference pair rules remain in place. No G3 boss additions.
- All 96 shared wave rows matched on objective, ordered recipe including groups, sectors, prices and XP weights, and all five plan cursors. End cursors differed only on Axe Master 1 W12. Death left Spawn at 2288521521541564039 while the historical clear drew W13 at 17585463739146084706. No other stream changed there. The two seeds repeat objectives across slots, including seed 7 Hunt at W8 and W12, with different targets. No duplicate regular recipe in the 16 distinct seed/window slots.
- Natural W6 starts matched on measured position, build, HP, resources, time and plan. Later natural entries diverged. The comparison includes subsequent differences in direction, focus, release timing, damage and survival. W11 and W13 controlled entries close this gap. The pilot applies the same decision rule throughout each pair. A different observed threat can change the next input. These data cannot separate the individual causal effects of HP, outgoing damage and speed.

### Factors checked

Current rows below use the shipped catalog resolver. Spawn checks compare authored and effective max HP, contact damage and move speed on every released regular and finite child. The intermediate bands and tail are resolver checks only. [G3-09](../09/Verification.md) and [G3-10](../10/Verification.md) cover the unplayed spawns, zero-contact reflection, promotion, dormant legacy rules and controls.

| Regular slot | Old HP / damage / walk | Current HP / damage / walk | Current promoted HP |
|---|---|---|---|
| 1–4 | 1 / 1 / 1 | 1 / 1 / 1 | ineligible |
| 6–9 | 1.08 / 1.04 / 1 | 1.15 / 1.05 / 1 | 1.38 |
| 11–14 | 1.16 / 1.08 / 1 | 1.30 / 1.10 / 1.03 | 1.56 |
| 16–19 | 1.24 / 1.12 / 1 | 1.45 / 1.15 / 1.05 | 1.74 |
| 21–24 | 1.30 / 1.16 / 1 | 1.60 / 1.20 / 1.08 | 1.92 |
| 26–29 | 1.35 / 1.20 / 1 | 1.75 / 1.25 / 1.10 | 2.10 |
| 31 | 1.35 / 1.20 / 1 | 1.80 / 1.26 / 1.11 | 2.16 |
| 51, 56, maximum int | 1.35 / 1.20 / 1 | 2 / 1.30 / 1.15 | 2.40 |

W26 starts the late band. W51 reaches the numeric plateau after five +5/+1/+1 percentage point steps. Promotion remains ×1.20 with a combined ceiling of 2.40, formerly 1.50. At W51 Scorpion had 72 HP, 10.4 contact and 2.53 m/s from 36, 8 and 2.2. Elite Mossguard had 216 HP from 90, Elite Bullfrog 124.8 from 52.

## Natural runs

Six starts per revision. Normal legal purchases after clears, no Relics or assistance, 50 ms steps. Each entry below is one start. Times are simulation seconds including completed rests. The tree is instantaneous. W4 unlocks the path, W5 and W10 are boss clears and cap is the W12 level grant. Reached/cleared 14/14 is right-censored. All six on each side stopped before late play by design or death. No extrapolation to W26.

| Path · seed | W4 / W5 both | W10 | Cap | Reached/cleared | End time | Final HP % |
|---|---|---|---|---|---|---|
| Marksman 1 | 87.95 / 149.95 | 253.05 → 255.05 | 310.75 → 313.10 | 14/14 both | 350.75 → 357.10 | 69.86 → 51.45 |
| Marksman 7 | 88.70 / 156.25 | 247.65 → 255.50 | 279.75 → 290.15 | 14/14 both | 322.20 → 333.45 | 92.30 → 73.21 |
| Bladedancer 1 | 88.35 / 121.60 | 223.25 → 222.80 | 282.75 → 282.95 | 14/14 both | 336.85 → 338.30 | 74.49 → 30.37 |
| Bladedancer 7 | 80.10 / 113.95 | 214.40 → 218.30 | 247.50 → 250.95 | 14/14 both | 303.05 → 308.85 | 72.76 → 81.23 |
| Axe Master 1 | 85.35 / 121.50 | 252.60 → 254.70 | 315.80 → died | 13/12 → 12/11 | 333.65 → 317.00 | 0 both |
| Axe Master 7 | 89.65 / 124.95 | 256.10 → 262.40 | 295.35 → 301.75 | 13/12 both | 329.70 → 314.60 | 0 both |

Deaths before W6, W11, W14 and level 30 respectively were 0/6, 0/6, 2/6 and 0/6 → 0/6, 0/6, 2/6 and 1/6. All were Axe Master. Cleared levels through W12 were 3, 5, 8, 11, 13, 16, 19, 22, 25, 27, 29, 30. Each clear spent the available points, finishing with 29 purchased and zero banked except current Axe Master 1 at level 29 with 28 purchased and zero banked. The archive retains each shop and HP carry. W6 entry HP on seeds 1/7 was 104.76/122.4 for Marksman, 136/136 for Bladedancer and 146/146 for Axe Master on both sides.

### Regular combat W6–9 and W11–14

Includes losses and finite children. Actors use releases as denominator. Death before acting and one-hit rates use genuine deaths only. Latency is conditional on acting. Times are seconds, p90 uses nearest rank.

| Path | Waves | Actors / released | Died before acting / kills | First action median / p90 | One hit / kills | Frog + Scorpion one hit / kills |
|---|---|---|---|---|---|---|
| Marksman | 16 → 16 | 24/169 → 29/169 | 138/162 → 133/162 | 3.125 / 6.90 → 3.65 / 8.10 | 78/162 → 70/162 | 27/67 → 25/67 |
| Bladedancer | 16 → 16 | 47/169 → 49/169 | 116/162 → 115/162 | 3.40 / 8.70 → 3.40 / 9.25 | 7/162 → 5/162 | 0/67 both |
| Axe Master | 14 → 13 | 69/131 → 67/119 | 56/116 → 37/98 | 4.80 / 10.60 → 4.85 / 9.30 | 6/116 → 0/98 | 0/55 → 0/46 |
| All | 46 → 45 | 140/469 → 145/457 | 310/440 → 285/422 | 4.10 / 8.70 → 4.15 / 9.25 | 91/440 → 75/422 | 27/189 → 25/180 |

- **Enemy agency improved modestly.** Across 43 common clears, 124 → 135 of 431 releases acted, 290 → 279 of 410 kills preceded action, hero loss rose 370.44 → 537.71 (+45.2%) and combat time 819.30 → 849.45 (+3.7%). Among all attempts, 70.5% → 67.5% of kills preceded action. Ordinary actors were 117/436 → 119/425 and promoted actors 23/33 → 26/32. The number of observed executions fell 215 → 209 across unequal exposure. Reaching an attack and surviving for repeated attacks are separate outcomes.
- The 501 → 493 planned bodies yielded 436 → 424 primary releases plus 33 children each. Hunt and Survival cleanup removed 25 → 21 live bodies, defeat censored 4 → 14. Of 43 → 38 telegraphed bodies without execution, 42 → 37 died. Five waves per arm had no actor. Applied enemy HP loss totaled 20,645.34 → 21,487.60. All 472.12 → 607.31 incoming HP loss landed on or after the first action frame, zero strictly before.
- **Marksman one-hit kills fell** from 48.1% to 43.2% overall. Frog went 14/27 → 11/27, Scorpion 13/40 → 14/40. Combined basic targets went 40.3% → 37.3%, unchanged at 18/35 in W11–14 but 16/24 → 12/24 after all purchases. A single lethal HP event can follow several blocks. The two current one-hit Elites were Mossguards.
- **Bladedancer took more damage** overall (+83.3%), concentrated in seed 1 (38.40 → 120.90) while seed 7 improved (41.64 → 25.80). W12–14 on seed 1 cost 17.60, 30.80 and 34.10. On W14 a landing at 12.50 and bash at 26.90 replaced a no-loss clear. Both seeds still cleared W14.
- **Axe Master progression is fragile.** Both die before W14 on both versions. On its 11 shared regular clears, loss rose 204.72 → 245.80 (+20.1%). W10 pre-heal health fell from 26.85/15.23% to 19.49/14.23% on seeds 1/7. Each recovered 28.20 HP. Seed 7 dipped to 3.12% on W11 before exiting with 8.95 HP. No other path fell below 20% in the natural regular window.

| Path | Combat min / median / p90 / max | Total HP lost | Attack starts / casts | Stationary input % | Travel m | Hero immune s | Empty after first release s |
|---|---|---|---|---|---|---|---|
| Marksman | 2.35 / 19.20 / 22.55 / 30 → 2.30 / 19.90 / 23.10 / 30 | 85.68 → 145.21 | 228/99 → 245/108 | 63.6 → 66.4 | 371.6 → 365.7 | 6.60 → 8.30 | 16.30 → 14.00 |
| Bladedancer | 3.20 / 22.70 / 27.20 / 30 → 3.70 / 23.025 / 29.95 / 30 | 80.04 → 146.70 | 404/20 → 414/20 | 4.8 → 4.9 | 1010.4 → 1029.4 | 3.10 → 5.10 | 10.25 → 8.80 |
| Axe Master | 4.05 / 24.65 / 31.85 / 32.20 → 4.35 / 26.50 / 31 / 34.20 | 306.40 → 315.40 | 126/37 → 111/34 | 52.3 → 54.7 | 461.4 → 394.2 | 10.45 → 10.90 | 4.60 → 4.20 |

Clear-conditioned timing equals all-attempt timing for the two surviving paths. Axe Master's 12 → 11 clears took 4.05 / 24.65 / 31.70 / 32.20 → 4.35 / 27 / 31 / 34.20. No extra recovery delay in natural W6–14. Empty time including opening warnings fell 77.15 → 72.00 s. No measurable additional natural regular sustain after accounting for max-HP growth. Rests measured 2.5/6 s, with no regular refill.

### Movement and support

The W6–9 walk factor stayed 1.00. Even there damage rose 224.64 → 278.25 on 24 waves each. In W11–14 the faster approach coincides with more HP and damage. Across the full natural regular window, bodies reaching 3 m went 10 → 15 on Marksman, 37 → 52 on Bladedancer and 45 → 38 on the shorter Axe Master sample. Median time to the wave's first execution, among waves with one, moved 7.80 → 7.60, 5.65 → 4.85 and 4.225 → 4.15 s respectively. The Hound can draw attacks far from the hero. An actor-conditioned median can rise as additional late actors survive.

Every natural regular release had 1.00 s from final warning, W10 had 1.40 s. In the matched Bladedancer 1 W11 control the Elite Bullfrog released at 1.35 s, warned at 4.65 → 4.60 and landed at 5.75 → 5.70. This cost one positioning tick with the same 1.10 s execution interval. Natural haste peaked at 1.25 → 1.2875 of base. Haste, slow and stun/root exposure totaled 21.55/23.35/26.55 → 14.30/31.65/34.95 body-seconds. At W51 haste reached 1.30. The unchanged [physical chase](../10/Verification.md#sheltered-chase) measured W26 walk 1.10, haste 1.30, slowed haste 1.04 and slow alone 0.88. Positive movement caps before control. No confirmed movement safety violation.

Moss Shaman contributed 14 → 11 pulses from 10/14 → 8/13 casters. Jackal Priest on seed 1 W11 started three → one natural channels. Current Axe Master saw a 15.35–15.60 s channel, first gain 15.40, broken after 0.75 HP restored. The other two priests died before casting. All enemy healing fell 6.40 → 4.39 HP. Mossguard frontal protection totaled 343.15 → 340.90 s across 25 → 24 bodies, with 64 → 88 blocked hits. Marksman alone saw 42 → 72 blocks, including 18 on seed 1 W14. Bladedancer recorded zero despite substantial guarded time. Final uninterrupted single-enemy stretches peaked at 5.65 → 5.25 s. No primary placement stall, diagnostic timeout or sustained healing loop. The late control reveals a separate risk below.

## Matched assisted encounters

Equal observed starts within each pair, full HP, position (0, −6), ordinary purchases, no dash, priority walk. W11 isolates the first movement band after divergent natural prefixes. W13 compares fully purchased builds, including the missing Axe Master comparison. Both used the [original lab setup](Methods.md#controls). W11 began at level 27 with 26 ranks and 160.2 / 178 / 188 HP in table order. W13 and W51 used level 30 with 29 ranks and 168.3 / 187 / 197 HP. Zero banked points. No in-fight refill on W11 or W13.

| Wave · path | Seed 1 time / loss | Seed 7 time / loss | Actors, both seeds | Basic hits median / p90 |
|---|---|---|---|---|
| 11 Marksman | 21.10 / 0 → 22.20 / 0 | 19.35 / 12.96 → 20.65 / 17.60 | 5 → 4 of 24 | 2/2 → 2/2 |
| 11 Bladedancer | 20.50 / 12.96 → 20.30 / 13.20 | 19.75 / 0 → 19.75 / 0 | 7 → 7 of 24 | 3/4 → 4/5 |
| 11 Axe Master | 35.15 / 16.20 → 27.65 / 16.50 | 26.90 / 42.12 → 30.15 / 144.10 | 12 → 15 of 24 | 4/5 → 5/5 |
| 13 Marksman | 15.30 / 12.96 → 14.20 / 13.20 | 16.55 / 0 → 16.50 / 0 | 2 → 2 of 29 | 1/2 → 1/2 |
| 13 Bladedancer | 22.05 / 12.96 → 23.35 / 13.20 | 28.55 / 17.28 → 28.50 / 0 | 7 → 9 of 29 | 3/4 → 4/5 |
| 13 Axe Master | 27.15 / 17.28 → 31.75 / 44 | 33.70 / 59.40 → 32.85 / 83.60 | 15 → 18 of 29 | 4/4 → 4/5 |

Each path killed all 24 W11 and 29 W13 releases, including 5 and 13 basic targets respectively. W11 Axe Master 1 additionally spent 0.30 s in recovery after combat on current. On W11 seed 7 Mossguard target time rose 8.70 → 12.55 s and Shaman target time fell 3.85 → 0.10 s. Enemy projectile releases rose 6 → 11 and pulses 3 → 5 with no healing. Target selection and overlap matter. On W13 Marksman still one-hit 8/13 basics in both arms. No enemy executed on seed 7 in either arm. Growth does not ensure a response.

### Single plateau recipe · W51 Survival, seed 1

One draw repeated on each build and version. Four scheduled groups, 201/202 budget, 28 planned releases including two Elites, two Broods and a Shaman. Spawn 17350414088898840560. This is a timed 35 s objective. Survivors retire without kill credit. No estimate of late clear-all duration or natural reach follows.

| Path | Releases / kills | Actors | Died before action | First-action latency median / p90 | Basic kills, median / p90 hits | HP lost |
|---|---|---|---|---|---|---|
| Marksman | 34/34 both | 1 → 6 | 33 → 28 | 2.50/2.50 → 3.80/9.80 | 5, 1/2 → 5, 2/4 | 11.52 → 21.84 |
| Bladedancer | 34/31 → 34/34 | 10 → 8 | 21 → 26 | 5.125/9.10 → 5.425/7.80 | 4, 4/4 → 5, 4/6 | 46.80 → 20.80 |
| Axe Master | 32/24 → 30/18 | 20 → 21 | 7 → 3 | 6/12.15 → 6.50/11.75 | 4, 3.5/5 → 4, 6/7 | 141.60 → 176.80 |

Marksman basic one-hits dropped 3/5 → 0/5. Its first enemy execution moved from 28.70 to 5.85 s. All six current Elite releases acted versus four previously. W51 Axe Master saw five → nine pulses, 42.12 → 119.40 HP restored across enemies and 47.85 → 87.85 aggregate haste seconds across the three builds. Shaman survived to expiry on current Axe Master and spent just 0.65 s as the selected target. Mossguard remained protected for 29.30 s, received 43.20 HP and survived. One **assisted refill** at 28.95 s raised 35.80 to 197 HP. Other plateau jobs had none. The 92.08% exit includes this intervention. Clear-all sustain risk remains open.

## Death replay and outliers

Exact replay matched all original rows for the seven natural target waves. For each, the existing step17–24 controls turn in eight directions from 3 s before the specified event to 1 s after it. These are hindsight tests. No turn replaces a natural result.

| Build and event | Observation | Earlier walk |
|---|---|---|
| Historical Axe 1 W13, 15.35 s | Entered at 25.04 HP. Bash then lethal projectile with three bodies remaining. | 2/8 cleared |
| Historical Axe 7 W13, 31.85 s | Entered at 26.96. Landing then lone guard bash. | 4/8 cleared |
| Current Axe 1 W12, 23.90 s | Entered at 57.65. Landing, two shots and Mossguard 82 bash from 1.76 m. Last shot 22.25, bash tell 23.20, another ranged tell 23.50. | 7/8 cleared, eighth lasted 5.50 s longer |
| Current Axe 7 W13, 10.35 s | Entered at 11.95. Elite guard 83 warned at 9.65, bashed at 1.97 m with seven others alive. | 8/8 lived ≥1 s longer, none cleared. Death range 12.80–27.25 s. |
| Current Axe 1 W8 / Axe 7 W11 | First bash at 9.65 / Hazard at 9.75. Original losses 54.60 / 52. | 8/8 and 5/8 cleared, best losses 0 and 13.20 |
| Current Bladedancer 1 W14 | Final bash at 26.90 | 8/8 cleared, loss 34.10 → 16.50 each |

Three targeted assisted replays tested high pressure on the same fixtures. Turning +X before the W11 seed 7 projectile at 13 s reduced Axe Master loss 144.10 → 69.30. Turning +Z before W51's 28.35 s hit still required one refill and cost 179.40. Turning diagonally +X/+Z before 21.35 s cost 133.90 with no refill. Both W51 changes triggered temporary placement delays. Ordinal 28 reported 3.30 s at 29.40 and released at 30.55 after a fresh warning. Ordinal 24 reported 4.05 s at 28.75 and released at 29.75. All planned primaries arrived. These are reproducible scheduling concerns under crowding, with no forced spawn or persistent lock observed. Some warned split children also waited behind earlier ordinals for up to 4.50 s on current Marksman.

## Decision and G3-24 repeats

- **Timing.** Completed natural W13–14 regular clear p90 was 22.55 → 21.20 s for Marksman and 27.20 → 29.95 for Bladedancer (four each per version). Axe Master had no qualifying clear. Completed W13 controls peak at 33.70 → 32.85. No observed 75 s miss or 160 s timeout. W10 solo p90 by path was 21.55 → 23.95, 13.95 → 15.90 and 26.15 → 27.60 (two each). These are pre-cap. Completed solo 100 s and pair 130 s flags are unmeasured.
- **Durability.** In natural W13–14 at full ranks, median/p90 hits per Frog or Scorpion kill were 1/2 → 1.5/2 for Marksman (24 kills each), 3.5/4 → 4/5 for Bladedancer (24 each) and 4/4 → 3.5/5 for Axe Master (13 → 4, losses only). Marksman remains below the 3–5 basic-hit flag. Bladedancer medians look compatible. Axe Master reached six at the plateau, with four kills and assisted exposure. Review this before adding further sustain. W14 censoring makes a >20% peer reach test inconclusive. Passive parity over three blocks, late clear-all loops, real player perception and devices remain unmeasured. No forced-hit indication survived the walk checks, so no new physics check was triggered. Flat-floor results cannot establish real collision, navigation, cover, readability or fairness.
- **Repeat the same starts and compare the same ordinals.** Keep W6 both seeds as pre-modifier controls. Repeat 1 W11 Normal for Priest and split families, 7 W11 Hazard for native haste and guard, 1 W12 Survival for the pre-cap death, 7 W12 Hunt for skipped releases, both W13s for guard overlap and full-tree one-hits, 1 W14 Horde for Bladedancer and 7 W14 Elite for the shield approach. Reuse assisted W11/W13 when carry diverges and exactly 1 W51 for sustained haste, healing, guard and release backlog. Match [draws](draws.csv), clocks and measured entry resources to [raw](raw.tar.gz). Separate changed recipients, quotas and compositions from the continuous results.
- **Recommendation.** Keep growth fixed. At G3-24 inspect Axe Master pre-cap losses and stacked support first, with the same earlier walks. If pressure compounds, review modifier eligibility and simultaneous quotas before any separate tuning proposal. Preserve the [Packleader orbit and other AR38–40 holds](../../Arena-AR38-40-Verification.md#switching-after-normal-purchases), including the early schedule, ordered boss recovery review, Marksman and Bladedancer longevity, Beastmaster attrition and uncertain earnings incentives. No rejected Slinger trials repeated. AR38–40, owner G3 approval, physical certification and AR41–42 remain open. Next eligible card G3-12 awaits separate instruction.
