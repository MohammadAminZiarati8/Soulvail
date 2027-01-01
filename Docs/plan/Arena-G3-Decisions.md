# Arena G3 playtest decisions

**Planning handoff · 31 December 2026 · gameplay baseline reviewed at `f23dfa4e`.** The owner played Ranger (Marksman) and Dervish. The six decisions below describe the requested Arena changes. The owner approved the mechanics and the stated values for initial testing. Final balance and G3 acceptance remain open. The next session is for planning only. Implementation is on hold.

Use this record for the G3 changes to the [Arena plan](Arena-Implementation.md). Older tables and G2 results describe the current game. Where the decisions change a value, use the new value once. Preserve all unaffected rules. The [AR38–40 evidence](Arena-AR38-40-Verification.md) remains the comparison point. AR38–40 engineering acceptance is open and AR41–42 has not started.

**Scope.** Keep tuning local to Arena. Preserve unlimited entry, unlocks, level 30, 29 skill points, the 18-body and 32-projectile caps, Campaign behaviour, shared enemy data, hero balance, progression and economy. Leave packages, ProjectSettings, Relics and live monetization alone. Android certification remains deferred until devices are available and required before production.

## 1. Old Croaker in a double boss fight

The owner confirmed the early apparent landing and sliding. [CroakerBehaviour](../../Assets/_Project/Core/Ai/CroakerBehaviour.cs) currently spreads travel over the full [paired warning](../../Assets/_Project/Core/Ai/ArenaBossPair.cs). The natural slam clip reaches impact at 0.90 s.

| Time from each paired hop warning | Agreed behaviour |
|---|---|
| 0.00–1.25 s | Lock and show the landing location. Croaker crouches and gathers for the jump at takeoff position. |
| 1.25–2.15 s | Play the natural 0.90 s jump and travel to the locked position. |
| 2.15 s | Align the visible landing, actual position, fissure damage and start of the expanding shockwave. |

Preserve the entire 2.15 s warning, the visible 6 m ring boundary and the solo 0.90 s jump. Cover chained hops, corners, nearby slabs and Croaker surviving its partner. The separate 1.25 s interval between one boss's major impact and the next commitment still applies while both live. See the [original timing evidence](Arena-AR28-29-Verification.md).

## 2. Repetition

Keep the current objectives and their distribution for now. Reassess repetition after adding enemy modifiers and boss variety. Leave the suggested special waves and the proposed fixed mix of goals per five-wave block out of this plan. No changes to the level cap, skill trees or hero balance. A possible Beastmaster improvement belongs to a later discussion.

## 3. Regular enemies

The owner wants enemies to survive long enough to act against levelled builds. Apply two layers of pressure, wave-based stats for regular enemies and random modifiers on a subset from wave 11. Keep attack execution speed and warning durations intact.

### Wave growth

Initial bonuses relative to authored base stats. Replace the old regular curve in [ArenaRules](../../Assets/_Project/Core/Content/ArenaRules.cs) for Arena. Do not compound consecutive rows or apply the old multipliers again in [EnemySystem](../../Assets/_Project/Core/Ai/EnemySystem.cs).

| Regular waves | Max HP | Outgoing damage | Movement speed |
|---|---:|---:|---:|
| 1–4 | +0% | +0% | +0% |
| 6–9 | +15% | +5% | +0% |
| 11–14 | +30% | +10% | +3% |
| 16–19 | +45% | +15% | +5% |
| 21–24 | +60% | +20% | +8% |
| 26–29 | +75% | +25% | +10% |
| 30+ | Gradual capped growth | Limited growth | Up to +15% |

The first regular slot after wave 30 is wave 31. Cap the total positive movement bonus at **+30% of base** including wave growth, modifiers and Commander. Preserve slows and crowd control. Keep the existing Elite role separate. Check the old 1.50× Elite HP ceiling, which would otherwise make some late Elites weaker than ordinary enemies.

### Eight approved modifiers

Each needs a distinct readable cue. Inspector settings cover the numbers below, including thresholds, durations, radii, rates and limits.

| Modifier | Gameplay | Visual identification |
|---|---|---|
| **Armored** | Take 25% less damage while above 50% HP. Break the armour once at or below 50%. Healing cannot restore it. | Grey metal armour, hit sparks and visible fragments on break. |
| **Haste** | Move 15% faster than an ordinary enemy of the same wave until death. Respect the shared movement cap. Attack speed and tells stay unchanged. | Wind streaks during movement and a lightning icon overhead. |
| **Berserker + Unyielding** | Trigger once at or below 30% HP, including a lethal first hit. Gain +30% damage from the next attack and +20% movement speed. Apply the 3 s protection described below. | Red glow, crossed swords and an activation burst. Red flames mark the protected interval and fade when it ends. |
| **Explosive** | On death, warn at the death location for 1.5 s, then explode in a 2.5 m radius for 150% of the enemy's base damage. No damage to other enemies. Preserve a common ordinary walk whenever physically available, as defined below. Cancel pending explosions at wave end. | Explosive marker while alive, then a filling ground circle and burst. |
| **Regeneration** | After 2 s without damage, restore 5% of max HP per second. Each hit interrupts healing and resets the delay. Multiple healing periods share a lifetime limit of 40% of max HP restored. Prefer more durable enemies. | Rising green particles while healing and a green plus sign overhead. |
| **Commander** | Continuous 6 m aura granting nearby allies +25% damage and +15% movement speed. Exclude the source and bosses. Remove the source's effect on exit or source death. Multiple Commanders do not stack. Other modified allies can benefit within the speed cap. | Small flag, faint ground aura showing range and a small boost marker on affected allies. |
| **Shielded** | Spawn with an all-direction shield worth 40% of max HP. Absorb damage first and pass overflow to HP on the same hit. Lasts until broken, with no recharge. | Translucent energy bubble, progressive cracks and a shatter effect. |
| **Enraged** | Each non-summoned ally death within 8 m grants +10% damage and +5% movement speed. Up to 5 stacks, for +50% damage and +25% speed before the shared speed cap. A new stack refreshes one 8 s timer. All stacks expire together. | Fire aura grows with stack count. Show the count overhead. |

**Explosive walking opportunity · owner approval, 1 January 2027.** The [scope correction](Arena-G3/23/Safety-Resolution/Feasibility.md#owner-decision) supersedes the universal no-forced-hit reading only. At each genuine death, identify and protect a physically available ordinary walk against later avoidable conflicts. Apply .4 s reaction, at most 3 m/s and .495 m clearance to both species and to saved openings. Honour prior deadlines. Use a common trajectory for simultaneous or staggered deaths and keep an earlier valid reservation if replacement fails. Players can leave a protected route voluntarily.

Pre-existing geometry, confinement, control, immutable commitments or mutually incompatible deadlines excuse unavoidable blast damage only with independent evidence of impossibility. A failed search proves nothing about feasibility. A prior independently unavoidable strike may land. Still protect the blast escape without relying on immunity, and account for avoidable strikes and any movement consequences. Every genuine death still arms in place on time. All other decisions stand. See [contract verification](Arena-G3/23/Contract-Correction/Verification.md) and the [remaining safety gate](Arena-G3/23/Remaining-Safety/Verification.md).

The [earlier crossing checks](Arena-G3/23/Final-Safety/Verification.md) reproduced a walk that lacked protection before landing when a moving Frog deflected one of two Bullfrogs. The [G3-23 follow-up](Arena-G3/23/Walking-Safety/Verification.md) verifies protection from the first decision through the real contacts and both deadlines. Explosive is enabled under the same approved rule.

**Unyielding protects against death.** The activating hit can cross the threshold from full HP. Clamp lethal damage to 1 HP and remember a lethal hit on activation or during protection. Resolve that death once when the 3 s expire. Otherwise keep Berserker active until death, even after healing. Stun, slow and knockback continue to work. A wave cleanup must never manufacture a delayed kill or a reward. The approved revision uses +20% movement, replacing the early +10% draft.

**Commander uses the original aura.** The owner kept both damage and movement bonuses after discussing Moss Shaman and Jackal Priest. Discard the later damage-only 30% suggestion. Commander grants no healing. When a source leaves, check for another valid source before clearing the benefit.

## 4. Boss difficulty

Apply the following initial bonuses to each boss's Arena solo baseline at that wave. Shorten eligible attack cooldowns only. Preserve telegraphs, attack animation speed, phase identity, Duneclaw's opening after a slab breaks and the paired safety interval.

| Boss wave | Max HP | Outgoing damage | Cooldown reduction |
|---|---:|---:|---:|
| 5 | +0% | +0% | 0% |
| 10 | +25% | +5% | 5% |
| 15 | +50% | +10% | 10% |
| 20 | +75% | +15% | 15% |
| 25 | +100% | +20% | 20% |
| 30 | +125% | +25% | 25% |
| 35+ | Gradual capped growth | Limited growth | Up to 30% |

At the 30% reduction cap an 8 s Croaker cooldown becomes 5.6 s. Each paired boss receives **70% of its scaled solo HP** for the same wave and no extra damage bonus for pairing. At wave 20 the resulting HP multiplier is 1.75 × 0.70 = 1.225. Preserve the individual scaling policies of the Campaign bosses outside Arena.

**Deferred under feedback 4.3.** New late-wave boss abilities, including the suggested radial volley after Croaker's final hop, remain future ideas. Do not schedule them.

## 5. Boss variety and rotation

The [approved rotation rules](Arena-Implementation.md#boss-compatibility) and [12 selected pairs](Arena-Boss-Pair-Review.md#what-to-test-first) are part of this handoff. Preserve their order of eligibility and safety conditions. The current build supports two solos and one pair.

| First eligible solo wave | Bosses joining the pool |
|---|---|
| 5 | Old Croaker, Duneclaw, Mother Pitcher, Shardback |
| 10 | Mossguard Warlord, Hierophant |
| 15 | Thornheart, Sundial Colossus |
| 20 | Gravemaw, Carrion Matriarch |

- Admit each new solo after its own layout, AI, warning, summon and cleanup checks. Apex and Buried King stay Campaign-exclusive.
- Maintain independent weighted draws without replacement for solos and unordered pairs. Add newly eligible entries without replaying spent ones. After exhaustion start a fresh cycle. Avoid the previous solo on a new solo cycle when possible. Prefer bosses absent from the previous boss fight, including the solo after a pair. Allow overlap if needed to finish a cycle.
- Boss waves remain every fifth wave. From wave 20 there is a 40% chance of a pair in eligible slots. Always follow a pair with a solo. Fall back to a safe solo if no eligible pair exists. Reversed pads still count as the same pair. Preserve accepted encounters and both cycles through Resume.
- Recheck the existing Croaker + Duneclaw pair. Enable each of the 11 new candidates only after it passes its own checks. Keep rows 13–45 deferred. The full 45-pair static review is complete. [ArenaBossRules](../../Assets/_Project/Core/Director/ArenaBossRules.cs) currently assumes five slots and one specific pair. Account for each pair's own summons and reservations within the 18-body limit.
- Preserve native summons, no extra support or Hazard, one capped 15% heal after both die and 6 s of rest. Check escape routes before committing attacks. Reject unavoidable hits, two required dodges in succession, overlapping invulnerability and blocked exits. Keep at least 1.25 s from major impact to next commitment while both live.

## 6. Enemies disappearing at wave end

Keep the [existing objectives](Arena-Implementation.md#drawing-a-wave). Hunt ends on the last of one or two marked targets. Survival ends on timeout. Boss waves end after all appointed bosses die. Remaining enemies then leave the floor. The reported wave type is unknown. A clear with a required enemy still alive needs investigation. The original observation has no confirmed reproduction.

Show the objective clearly at wave start, emphasize Hunt markers and briefly show `HUNT COMPLETE` or `SURVIVAL COMPLETE` on success. Fade out remaining enemies visually. Preserve immediate combat cleanup, wave timing, actual kills, XP, Shards and healing. Check both localizations. Existing entry points include [ArenaFlow](../../Assets/_Project/Core/Run/ArenaFlow.cs), [RunSession](../../Assets/_Project/Core/Run/RunSession.cs), [StageReadout](../../Assets/_Project/Game/Presentation/StageReadout.cs) and [HuntMarker](../../Assets/_Project/Game/Presentation/HuntMarker.cs).

## Tuning and planning guidance

**Owner requirement.** Provide a dedicated Arena Balance Settings section in the Unity Inspector. Support adding and deleting wave rows, tuning caps, per-boss overrides, pair HP and chance, and each modifier, solo and pair's enabled flag, first wave and probability or relative weight. Expose all balance numbers above for editing without code changes. Keep Campaign data and behaviour independent.

**Engineering discretion.** Exact late HP and damage caps, intermediate growth past the numeric rows, modifier roll rates, eligible enemy lists, simultaneous limits and stacking order were left to tuning. Select and document conservative, adjustable trial defaults in the plan. Label them as provisional. Use these starting principles without asking the owner to repeat the design discussion.

- Use the last applicable wave row, bounded growth and explicit ceilings. Resolve Elite bonus ordering against the new regular curve. Validate settings and give unsupported combinations safe fallbacks.
- Start with one directly assigned modifier per eligible regular enemy at most, plus any valid Commander aura. Introduce modified enemies sparsely, limit simultaneous high-pressure effects and tune using observed survival and escape windows. Check existing enemy skills for interactions. Keep projected warnings, body reservations and pooled effects within the current mobile budgets.
- Keep assignment stable for a seed and spawn ordinal. Plan for old saves, Resume, retries, pooled reuse, last-hit ownership, simultaneous deaths and wave cleanup. Preserve the current Campaign, XP curve, level cap, rests, healing and payouts. Avoid duplicate rewards or buff triggers from despawns.

**Verification during future implementation.** Follow [Workflow §2](../Workflow.md#2-verifying-in-the-editor). Use focused logic checks for each change and affected callers. Add PlayMode or visual coverage for timing, scene wiring and on-screen changes. Reuse valid evidence. Expand only for affected shared behaviour, failures or a documented coverage gap.

- Compare fixed seeds with ordinary purchases and empty Relic slots at balance checkpoints. Watch Marksman one-hit kills, Dervish damage taken, Beastmaster attrition, time to first enemy action, boss clear times and repeated encounters. Recheck the [Packleader circling exception](Arena-AR38-40-Verification.md#switching-after-normal-purchases). Cover all seven builds at the integrated balance review, including Marksman, Skirmisher, Echo Archer, Packleader, Axe Master, Soul Bond and Bladedancer.
- Screen each candidate's layout and escape paths before expensive runs. Follow the [pair verification protocol](Arena-Boss-Pair-Review.md#proposed-unity-checks) once per viable pair on the relevant build. Three heroes × two kill orders × two starting assignments gives 12 cases per pair with movement unavailable. The 144 cases assume all 12 reach that stage. Reuse evidence for unaffected pairs.
- The agent owns technical checks. The owner evaluates feel and gives [G3 sign-off](Arena-AR38-40-Verification.md#owner-protocol-for-g3). Keep the existing unresolved AR38–40 findings visible until verified.
