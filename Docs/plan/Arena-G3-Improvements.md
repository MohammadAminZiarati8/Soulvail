# Arena G3 playtest improvements

**1 January 2027 · plan committed at `c10d4a5e` on main · 23/72 complete · next G3-24, awaiting separate assignment.** This checklist belongs to the [AR38–40 follow-up](Arena-Implementation.md#phase-10--balance). AR38–40 engineering acceptance stays open, G3 belongs to the owner and AR41–42 has not started.

The [six decisions](Arena-G3-Decisions.md) govern changed mechanics and initial values. The [Arena plan](Arena-Implementation.md) governs unchanged behaviour. [Design notes](Arena-Design.md) explain the intended play experience. The [AR38–40 measurements](Arena-AR38-40-Verification.md) are the comparison baseline. Earlier tables, including G2, describe earlier builds wherever they differ. **Approved** means approved for initial testing. **Trial** means an engineering choice that can be tuned with evidence.

[Progress](#progress) · [Session contract](#session-contract) · [Settings](#balance-settings) · [Replay](#replay-contract) · [Combat](#combat-contract) · [Solo checks](#solo-admission) · [Pair checks](#pair-admission) · [Balance](#balance-method) · [Audit](#coverage-and-holds) · [Prompt](#individual-session-prompt)

## Progress

Follow numeric order on main, one requested task per session. The numbers after **Needs** are G3 task IDs. Search for the two-digit ID, for example `G3-01`. Read the phase introduction with the card. Shared pass criteria and exclusions apply to every card in that phase. A range includes both ends. Earlier numbers outside that list indicate recommended sequence. A milestone is the exit of the listed tasks, with no extra run implied.

| Phase | Checklist | Done | Milestone |
|---|---|---:|---|
| A · [Timing and wave feedback](#phase-a) | 01–04 | 4/4 | Paired jump and objective transitions are legible |
| B · [Settings, replay and regular growth](#phase-b) | 05–11 | 7/7 | Legacy openings preserved, first pressure comparison |
| C · [Modifier system and content](#phase-c) | 12–24 | 12/13 | Eight effects individually checked, measured together |
| D · [Boss systems](#phase-d) | 25–34 | 0/10 | Scaled reference solos, deterministic rotations, safe layouts |
| E · [Solo admissions](#phase-e) | 35–43 | 0/9 | Eight individual decisions, ten intended solos, comparison before pairs |
| F · [Pair safety and test support](#phase-f) | 44–54 | 0/11 | Shared safety checks and move-specific coverage ready |
| G · [Individual pair decisions](#phase-g) | 55–66 | 0/12 | Reference rechecked, 11 candidates individually admitted or held |
| H · [Integrated review](#phase-h) | 67–72 | 0/6 | Current technical evidence and owner playtest brief |

**Counters to maintain** · 8/8 modifiers verified · 8/8 enabled in production · 2 previously enabled solos, 0/8 additions verified · 1 previously enabled pair, 0/12 G3 dispositions · 0/144 potential positioning cases · 0/7 paths reviewed together. Record pass, reproducible rejection, or blocked separately. Next eligible ID is **G3-24**. Active configuration is the G2/AR38–40 candidate with [corrected paired Croaker timing](Arena-G3/01/Verification.md), [wave objectives and Hunt markers](Arena-G3/03/Verification.md), [objective success and survivor fades](Arena-G3/04/Verification.md), [regular HP and damage growth on fresh draws](Arena-G3/09/Verification.md), [capped positive movement on fresh draws](Arena-G3/10/Verification.md), [Armored](Arena-G3/15/Verification.md), [Haste](Arena-G3/16/Verification.md), [Shielded](Arena-G3/17/Verification.md), [Regeneration](Arena-G3/18/Verification.md), [Berserker](Arena-G3/19/Verification.md), [Commander](Arena-G3/20/Verification.md) and [Enraged on eligible regular enemies](Arena-G3/21/Verification.md). [Protected walking exits for fixed death warnings](Arena-G3/22/Verification.md) now protect [Explosive on eligible Frogs and Scorpions](Arena-G3/23/Walking-Safety/Verification.md). [Open risks](#coverage-and-holds) retain their existing gates. Maintain these fields and evidence links here. Reopen affected rows if later changes invalidate their evidence.

## Session contract

Read the requested card and the applicable short contract here. Use linked evidence only for the relevant case. Paths below start at [Assets/_Project](../../Assets/_Project/) unless prefixed with `Docs/`. File stems mean `.cs`. Proposed types belong beside the named caller. Test names refer to fixtures or matching cases, including their partial files. The named production paths, affected tests, necessary metadata and this plan's progress entry define each task's scope. Exclude other tasks, broad refactors and the [holds](#coverage-and-holds) from every card.

**Done for every checkbox** requires its stated outcome, passing selected checks, diff review and an English evidence line under the card. Include tested revision/settings, filters and reason, total/passed/failed/inconclusive, skipped or unavailable checks, failures by name, seeds, relevant captures or measurements, save integrity, limitations and next ID. Link longer evidence from `Docs/plan/Arena-G3/`. Update counters, commit only that task, push main and verify origin. Do not tick incomplete or untested work. A pair review can close as **rejected** only with a demonstrated incompatibility, the combination disabled and fallback verified. Missing tools or missing evidence means **blocked**. A failed solo stays off and open for correction. Record affected pair holds and roster gaps. Independent cards remain eligible for later assignment.

**Verification key** applies to each card. Follow [Workflow §§2–3](../Workflow.md#2-verifying-in-the-editor), [Editor instructions](../../AGENTS.md) and [Traps](../Traps.md#4-the-unity-mcp). Use Unity 6000.3.23f1 locally for future implementation. The agent owns all technical verification.

- **D** applies throughout. Review changed lines, references and local links, then run `git diff --check`. Documentation alone stops there. For changed C# check `dotnet format whitespace --folder --verify-no-changes --include <files>`, import, compilation and Console.
- **E** means filtered EditMode for the named boundaries and affected callers. **P** means focused PlayMode for actual runtime wiring, physics, clocks or disk. Verify fresh XML start UTC and intended cases, correct empty filters. Use [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) or isolated storage for real-slot work and verify original hashes after. No production save experiments.
- **V** includes import, compilation, exercising the interaction in Unity and inspecting muted phone-size captures in both landscape orientations. Check safe areas, clear danger and unobstructed input. Exercise English and Pseudo for text. Reuse P footage. **B** follows the [balance method](#balance-method).
- Each card's check line gives the minimum and why. Reuse an unchanged scenario on the relevant build, including matching harness, content, settings, dependencies and controls. Link it and justify equivalence. After a fix rerun failures and affected callers. Widen for a concrete dependency, failure or coverage gap. Record the reason if reliable filtering is impossible and a full affected mode is necessary. No routine full suites, long playthroughs, seven-path matrices or repeated pair grids. In test filters use actual fixture/method names. For example `ArenaFlowTests.Pair` refers to `Tests/Game/Arena/ArenaFlowTests.Pair.cs` in the `ArenaFlowTests` fixture.

## Balance settings

### Inspector and values

**Approved surface.** Give `Data/Modes/Arena.asset` a clearly labelled **Arena Balance Settings** section through `Game/Authoring/ModeDefinition`. Trial design uses one inline serialized block with foldouts, typed rows and tooltips for units, relative bases, limits and defaults. Build immutable validated Core data through `ModeSpec.Arena` / `Core/Content/ArenaRules`. Convert percentages once at import. Use scoped `Stat` values for gameplay, stable `ContentId` keys, finite bounded calculations and preallocated arrays. No second editor database or runtime asset writes.

| Editable group | Fields and interpretation |
|---|---|
| Regular / boss progression | Add, edit, reorder and delete rows. Start wave, HP %, outgoing damage %, movement % or eligible cooldown reduction %, late interval, increments and ceilings. Last start ≤ wave wins. Override a boss with optional replacement rows/caps for that ID, inheriting missing fields. Show resolved values at the first and capped waves. |
| Regular pressure | Elite HP factor and ceiling, combined positive movement cap, modifier roll bands, direct and simultaneous limits, pressure exclusions. Per modifier enable, first wave, relative weight, eligible IDs, per-wave limit and **every** magnitude, threshold, time, range, stack/health limit and rate in the modifier cards. |
| Bosses | Per solo enable, first eligible fifth wave, relative weight and optional overrides. Per unordered pair the same three selection fields. Global pair chance and paired HP fraction. Expose Croaker paired warning/gather, natural travel and ring radius as linked timings/geometry, shared recovery minimum, reaction/walk probes and per-attack eligibility. Keep cue, collision and clip consistent. |
| Boundaries | Show cadence, limits and preserved recovery rules. Expose Arena warning, rest and heal settings with validated defaults and consistent save checks. Keep release invariants and approved safety floors enforced. Preserve 1.0/1.4 s regular/boss warnings, 2.5/6 s rests and 15% heal. Trial probe defaults are 0.30 s reaction and 3.1 m/s walk. Derive paired warning from gather plus 0.90 s clip travel. Guard ≥2.15 s warning and ≥1.25 s handoff. Link the 6 m cue and impact radius. Preserve solo and Campaign timings. No controls for changing Campaign, hero, XP, reward or device rules. |

**Approved initial bonuses**, percentages over authored regular or that boss's unpaired Arena baseline. The table puts the two independent lists side by side. Do not interpolate within these rows, compound rows or add the old curve.

| Regular waves | HP | Damage | Move | Boss wave | HP | Damage | Eligible cooldown cut |
|---|---:|---:|---:|---|---:|---:|---:|
| 1–4 | 0 | 0 | 0 | 5 | 0 | 0 | 0 |
| 6–9 | 15 | 5 | 0 | 10 | 25 | 5 | 5 |
| 11–14 | 30 | 10 | 3 | 15 | 50 | 10 | 10 |
| 16–19 | 45 | 15 | 5 | 20 | 75 | 15 | 15 |
| 21–24 | 60 | 20 | 8 | 25 | 100 | 20 | 20 |
| 26–29 | 75 | 25 | 10 | 30 | 125 | 25 | 25 |

**Trial tail.** The approved regular 30+ rule first affects W31. From the last explicit regular row add 5/1/1 percentage points per five waves, first step W31, ceilings +100/+30/+15%. Bosses add 10/1/1 points per five, first step W35, ceilings +175/+30/+30%. Thus W31 regular reads 80/26/11 and W35 boss 135/26/26. Both plateau after five steps. Compute `steps = floor((wave − anchor) / 5)` on each track in bounded wide arithmetic. An added late row replaces the anchor. Approved ceilings are +15% regular wave movement, +30% combined movement and 30% cooldown reduction.

**Trial validation.** Require W1 and W5 anchors, strictly unique starts in their own list, valid IDs, sensible threshold order, nonnegative finite bonuses, positive sizes/times and integral weights 1–100 when enabled. Sort by wave then stable ID independent of Inspector order. Reject duplicate reversed pairs, invalid sums, impossible caps, earlier-than-approved unlocks, unsafe timing and missing W5 coverage with field-specific diagnostics. Prevent committing invalid data. Disable unsupported candidates, use a verified enabled solo when a pair cannot run, and leave an unsupported modifier slot ordinary. A missing legacy block uses the existing vetted defaults. If no safe enabled solo exists, block the invalid configuration before starting a new attempt. Never silently resurrect a disabled boss or redraw an accepted plan.

### Regular pressure

**Trial assignment.** Keep all 17 regular entries, G2 teaching waves, budgets, roles, card weights and distribution. Enhance only planned non-Elite `Required` bodies, including unmarked escorts on regular waves. Exclude marked targets initially to protect objective clarity, all summons, split families, boss waves including support, Glassback reflection, Mossguard guard, Shaman/Priest and specialist attacks from direct rolls. Only the explicit subsets below qualify. All other eligible recipients can still receive Commander. Growth still covers regular arrivals, Elites, regular finite children and ordinary solo escorts under the existing arrival policy. Use the preceding regular band for a boss escort. Native summons retain their authored policies.

| Trial band | Chance per qualifying ordinal | Maximum enhanced in the whole plan |
|---|---:|---:|
| Through 10 | 0% | 0 |
| 11–15 | 10% | 1 |
| 16–20 | 15% | 2 |
| 21–25 | 20% | 2 |
| 26+ | 25% | 3 |

| Trial ID | First | Weight | Direct candidates, by existing enemy ID suffix |
|---|---:|---:|---|
| Armored | 11 | 3 | frog, scorpion, bullfrog |
| Haste | 11 | 3 | frog, scorpion, pitcher, jackal |
| Shielded | 11 | 2 | frog, scorpion, pitcher |
| Regeneration | 16 | 2 | bullfrog first, scorpion at half weight |
| Berserker + Unyielding | 16 | 2 | frog, scorpion, bullfrog |
| Commander | 21 | 1 | frog, bullfrog |
| Enraged | 21 | 1 | frog, scorpion |
| Explosive | 16 | 2 | frog, scorpion |

Trial limits use the whole plan as a conservative simultaneous bound. One direct effect per body, one copy per type except up to two Explosive. One sustain effect (Armored, Shielded or Regeneration) per wave. Skip Regeneration with a healer. Allow at most one of Commander, Enraged or Berserker per wave, skip that group and Explosive on Hazard, and keep explosions separate from that group and forced displacement. Commander can assist Haste or defensive variants. Exercise overlaps in controlled tests even when the initial draw excludes them. Apply one chance roll then weighted choice over the filtered list by ordinal. If the list is empty, keep the ordinary body and original recipe without redrawing.

### Boss settings and rotation

**Approved** fifth-wave slots and expanding solo pools follow [boss compatibility](Arena-Implementation.md#boss-compatibility). Trial equal weight 1 for every admitted solo and pair. Keep numeric tuning separate from admission so an Inspector checkbox cannot bypass compatibility. The eight modifiers and eight new solos remain disabled until their own cards pass. Keep new pairs off until their individual evidence passes. The existing G2 pair requires a fresh G3 check. Retain the existing reference and its replay support. Track it as pending G3 recheck until 55 passes. If a concrete safety failure appears, quarantine it from new draws and fix the failing path.

| First | Solo pool additions and ID suffixes | Total |
|---|---|---:|
| 5 | Old Croaker `croaker`, Duneclaw `duneclaw`, Mother Pitcher `mother_pitcher`, Shardback `shardback` | 4 |
| 10 | Mossguard Warlord `mossguard_warlord`, Hierophant `hierophant` | 6 |
| 15 | Thornheart `thornheart`, Sundial Colossus `sundial_colossus` | 8 |
| 20 | Gravemaw `gravemaw`, Carrion Matriarch `carrion_matriarch` | 10 |

1. Derive separate deterministic choices from the existing `ModeSpec.Mix` seed/wave convention with stable distinct salts for pair chance, solo, pair identity, side and modifier ordinal/selection. Use bounded integer ranges and stable ID ordering. Keep all five stream cursors, especially Spawn and the regular bag, independent of these decisions.
2. Starting W20 roll **40%** only if the previous boss fight was solo and at least one approved, verified, enabled pair is eligible. Trial first wave 20 per pair, also respecting each member's gate, content, safety and capacity. A pair forces the next boss fight solo. Empty or unsafe pair pool falls back to a safe solo, with no spent pair. Record single-option repeats and fallback reasons. A repeated pair after its one-entry cycle is legal only with an intervening solo.
3. Draw by relative weight without replacement in two independent cycles. Identify a pair by its sorted two IDs. Assign sides separately. Keep spent IDs through eligibility changes, merge new eligible entries and reset only the exhausted eligible cycle. When opening a solo cycle exclude its previous solo if another is available. Within legal unspent choices prefer zero members of the immediately previous fight, then least overlap. Finish the cycle even if overlap is necessary. A pair consumes no solo or other pair. Persist once on acceptance.
4. Multiply boss baseline HP by `1 + HP bonus` then by **0.70** for each member. W20 gives `1.75 × 0.70 = 1.225`. Outgoing damage uses only the solo wave bonus. Apply `base interval × (1 − reduction)` only to explicit repeat attack cooldowns. An 8 s cooldown becomes 5.6 s at cap. Pair safety can delay commitment. Never speed up tells, flight, animation, movement, phase beats, combo steps, summon clocks or earned openings.
5. Keep the [existing solo support](Arena-AR26-Verification.md#encounter-decisions) after the first real recovery. W5/10 none, W15/20 Frog + Bullfrog (10 of 12), W25+ add Scorpion + Frog (18 of 20). Suspend through beats, rewarn and protect exits. Preserve native adds. Pairs have **no outside support and no Hazard**. A living clear grants one **15%** max-HP heal capped at full and **6 s** rest, only after all appointed bosses die. Ordinary rest stays **2.5 s**.

## Replay contract

- Keep [opening replay](Arena-Implementation.md#opening-snapshot-and-replay). The acknowledged opening or next plan at rest contains the exact recipe, ordinals, support, terrain/layout key, ordered appointments, recent fight, last solo, both spent sets, modifier assignments and resolved gameplay numbers needed for **this wave**. Preserve post-draw cursors, signatures, card remainder, build and clocks. Keep compact typed values for used rules only. Persist applied rest/heal facts on the transition separately from the next wave. No mid-fight serialization. Bind live and restored play to the same frozen inputs. Validate saved semantics against supported content and safe bounds independently of today's draw switches.
- Trial migration uses Arena-only schema v2 and rules revision 2 with explicit v1/rules 1 reader. Normalize v1 in memory. Keep its accepted G2 recipe, original scales including the old Elite ceiling, no modifiers, terrain, support, prices, accepted pair order and history. Apply the corrected Croaker presentation/timing to paired hops. Seed spent sets only from provable last solo and pair history. Preserve empty legacy prefixes and old four/six-card remainders. Adopt current rules at the next undrawn wave. No migration write on read. Unsupported, corrupt or missing required content must retain bytes and enter existing recovery. Preserve Campaign v8 and profile v6.
- Existing `RecentBosses` holds up to three IDs (last solo and optional ordered pair). Keep its compatibility meaning and store cycles separately. Update copy, validation, equality, live capture, JSON and successor checks together. A first pair kill commits the existing high-water count. Resume brings back both bosses. Reversing the first kill earns no second credit. Only two actual kills in one pass earn both. On W20 after W19, base 221 → 261 after one → 310 after both and clear, or 270 for a solo clear. Preserve death precedence, once-only settlement, XP, wallet and receipts. Retry starts fresh.
- Recheck moving bodies and pads on release. Repair a lost required rental with full warning, same ordinal, remaining HP and modifier state including spent protection, timer deadlines, shield and heal budget. A replacement gets a new agent ID. Interruption restarts the **opening**, clearing transient combat state. Ordinary cleanup, repair and cancelled warnings never count as kills.

## Combat contract

- Regular max HP = authored HP × wave factor × trial Elite factor 1.20 if promoted. Replace the old 1.50 combined ceiling with a trial 2.40 ceiling tied to the 2.00 ordinary cap and factor. Validate ceiling ≥ ordinary cap × Elite factor. Keep eligibility Bullfrog/Mossguard, two-live limit, one new Mossguard per recipe, price, badge and control immunities. No direct affix on an Elite. Preserve legacy draws.
- Trial positive speed = `min(1.30, (1 + wave) × (1 + direct + Commander + native haste))` times base. This gives Haste 15% above same-wave speed until capped. Include Moss Shaman's existing timed haste in that one positive calculation. Apply slows and other control afterwards. Preserve gait, lunge/knockback, attack velocity, windup and recovery semantics. Do not overwrite all `Stat` sources or reapply depth.
- Trial outgoing = authored attack × wave factor × `(1 + direct damage bonus + one Commander bonus)`. No repeated compounding. Bound the direct bonuses by their approved maxima, use admission limits to control extremes. Snapshot outgoing bonuses at attack commitment, including delayed projectiles. Existing attacks never gain a later Berserker bonus. Route fixed damage, contact-derived damage and Glassback's cached bolt once each. Keep hero/pet mitigation, guard, ward, vulnerability, invulnerability and existing on-hit rules. Death blast uses the explicit raw-base exception in 23.
- Resolve ordinary hits once via `EnemySystem.ResolveDamage`. Preserve native hit eligibility/guard, apply incoming scaling including Armored by pre-hit health, then shield, HP and a lethal floor where applicable. Evaluate breaks/triggers after effective damage, including threshold equality. Preserve true execute semantics except the approved death protection. Keep applied friendly/pet HP damage clamped to actual loss. Exclude shield loss, prevention, healing, overkill, self damage and cleanup from HP damage. Handle poison, piercing attacks, pet hits and simultaneous sources. `Health.ApplyProtectedDamage` grants immunity and `Execute` bypasses the normal hit path. Neither alone implements Unyielding.
- Use simulation time only. Freeze during Pause, tree, Skills, suspension and durable holds. Bind by wave/ordinal and live rental ID. Collect genuine deaths once in stable order, before releasing the binding. Resolve source removal and surviving recipients deterministically. Keep delayed deaths alive and targetable until due. Use the existing death, XP, kill-effect and reward path once with original ownership. Clear pending effects, buffs, ownership and views on recovery, defeat, Finish, unload or Retry. No reward from a despawn. Preserve [owner-scoped cleanup](Arena-AR27-Verification.md#lifetime-and-accounting).
- No hot allocations or simulation differences by presentation tier. Keep **18** combined live, warned and reserved bodies including pending births, **32** projectiles and full critical indicators. Count each claim once as it becomes live. Check physical registry room separately during retirement. Use existing scoped pools and batches. Reduce decoration before losing combat information. No hidden or untelegraphed hits.

## Phase A

- [x] **G3-01 · Correct Old Croaker's paired hop** — Needs baseline only. First implementation task.

  In `Core/Ai/CroakerBehaviour`, `ArenaBossPair`, `Core/Events/EnemyEvents` (`EnemyTelegraph`) and `Game/Views/EnemyAnimatorView` separate warning from travel and clip start. Currently `TakeOff` arms the fissure and animation together and `TickSlam` divides travel by the full warning. Lock once per hop at 0.00, show the 2.5 m fissure and 6 m ring, hold a visible gathering crouch at takeoff until 1.25 s. Use the natural 0.90 s clip and remaining flight time for travel to 2.15 s. Expose gather and travel separately to the view, preserve a single full-duration threat for other subscribers and consume only the airborne portion of a tick crossing takeoff. Align against the actual frame 27 impact at 30 fps. Cancel pending clip work when the rental ends. Keep one warning, no retarget, no root-motion drift. Preserve solo/Campaign 0.90 s, phase timing and the independent 1.25 s handoff. No scaling here.

  **Pass** Each paired hop lands at the locked point with clip impact, position, fissure damage and expanding shockwave on the same simulation step (trial position tolerance 0.1 m, visual tolerance one rendered frame). No early touchdown or sliding. Preserve the paired schedule after Duneclaw dies.

  **Check** E `CroakerBehaviourTests` and affected `ArenaFlowTests.Pair` timing cases at exact and uneven steps, including pause, thresholds, death and chains. P/V reuse `ArenaOpeningTests.Pair` for a corner/slab chain, survivor and one solo control. Compare timestamped body and marker frames to [AR28–29](Arena-AR28-29-Verification.md). These isolate the mismatch. Save the full grid for 55.

  **Pass · 31 December 2026** · [Filters, corrections, measurements and captures](Arena-G3/01/Verification.md) on `c10d4a5e` plus G3-01, Unity 6000.3.23f1. EditMode 69/69/0/0 and PlayMode 2/2/0/0. Ranger seed 4 landed all three paired hops at 2.1501 s, frame 27, 0.0000 m XZ error, including the slab and survivor. Seed 9 solo retained 0.9001 s. Save hashes matched. No selected checks outstanding. Reference admission remains at G3-55. Next G3-02.

- [x] **G3-02 · Establish what ended the wave** — Needs baseline only.

  Trace `Core/Run/ArenaFlow.Resolve/BeginRecovery`, `ArenaScore`, `RunSession.RetireArenaWorld` and `Core/Director/ArenaSpawns` against [AR23](Arena-AR23-Verification.md). Add only missing focused regression cases or a test-only trace for seed, wave, objective, required/marked ordinals, pending claims, death source and transition. No assumed defect or distribution change.

  **Pass** Normal/Horde/Elite/Ambush/Hazard wait for required arrivals and finite children. Hunt waits for its last of one or two marks, Survival for timeout and boss waves for all appointments. Player death beats a same-tick clear. Explain each retirement or record an unreproduced observation. If a required-live clear reproduces, isolate and correct that accounting edge before presentation, with a failing-then-passing case. Split a broader fault into a blocking follow-up.

  **Check** E select `ArenaFlowTests.Objectives`, `ArenaFlowTests.Pair` and `ArenaScoreTests` for last mark, expiry, partial pair, lost rental, queued group and brood. Reuse existing proof for unchanged branches. P `ObjectiveEdges` only if runtime ordering differs. These distinguish intended retirement from premature success.

  **Pass · 31 December 2026** · [Objective traces, filters, seeds and limitations](Arena-G3/02/Verification.md) on `35896935` plus G3-02 tests, Unity 6000.3.23f1. EditMode 78/78/0/0 and PlayMode 1/1/0/0. All five full-clear objectives waited for the last repaired ordinal. Seed 24 W8 Hunt retired three escorts after one marked kill. W9 Survival cancelled a pending arrival at expiry. No wave cleared with a required enemy alive. The original wave remains unknown. Save hashes matched, all selected checks passed and gameplay is unchanged. Next G3-03.

- [x] **G3-03 · Show the starting objective and emphasize Hunt targets** — Needs 02.

  Use `Core/Events/SpawnEvents`, `Game/Presentation/StageReadout`, `HudPresenter`, `HuntMarker` and `Data/Localisation/{English,Pseudo}.asset`. On real combat entry show the goal and count or timer for all nine objectives. Trial 1.5 s emphasis over the existing persistent readout. Strengthen shape, contrast and pulse, separate two nearby marks and keep off-screen direction. No extended countdown or extra screen.

  **Pass** Correct objective on entry and replay. Preview cannot trigger start. Only live marked IDs track across edges, repairs and kills. Countdown, boss bars, controls, arrow and hostile cues remain readable.

  **Check** E map all nine localized labels. P/V use `ArenaOpeningTests.Objectives` for two overlapping marks, focus, pause and off-screen re-entry plus one timed and one boss view. These cover distinct layout and tracking paths.

  **Pass · 31 December 2026** · [Filters, seeds, corrections and muted captures](Arena-G3/03/Verification.md) on `75697581` plus G3-03, Unity 6000.3.23f1. EditMode 103/103/0/0 and PlayMode 1/1/0/0. All nine objectives matched in English and Pseudo on entry and replay, with 1.5 s emphasis and unchanged previews. Ranger seed 29 covered W5 Boss, W8 Survival and W12 Hunt through overlap, pause, focus, re-entry, repair and kills. Both landscape orientations passed in the Editor. No physical device run. Save hashes matched and no selected checks remain. Next G3-04.

- [x] **G3-04 · Explain success and fade survivors** — Needs 02–03.

  Use `ArenaFlow`, `RunSession`, `SpawnEvents`, `StageReadout`, `Game/Views/EnemyViews`, `ArenaAlpha` and both locale assets. Capture the completed objective before the next plan replaces it. Separate genuine success from `ArenaWorldRetired` on exits. Show `HUNT COMPLETE` or `SURVIVAL COMPLETE` for a trial 1.2 s. Fade remaining living visuals over 0.35 s using detached pooled render state captured before release. Never hold a live collider, target, ID, AI, reward or warning for a fade.

  **Pass** One localized success per matching clear. Survivors including boss adds fade, killed bodies retain death feedback. No false banner on death, Finish or resumed rest. Immediate combat cleanup, pending pet landing, preview, rests, XP, actual kills, Shards and healing remain identical.

  **Check** E compare transition totals and clocks on success versus death. P/V extend `ObjectiveEdges` with surviving escorts, simultaneous timer edge, pause, Home and reuse. Inspect one boss cleanup. These exercise event order and pooled lifetimes.

  **Pass · 31 December 2026** · [Filters, totals, timing and muted captures](Arena-G3/04/Verification.md) on `6c316d49` plus G3-04, Unity 6000.3.23f1. EditMode 157/157/0/0 and PlayMode 2/2/0/0. Ranger seed 24 showed each localized success once for 1.2 s, with no false success on death, Finish or reload. Three Hunt escorts, ten Survival bodies and seed 29 Duneclaw's three adds faded in 0.35 s after immediate cleanup. Both landscape orientations passed in the Editor. Save hashes matched. No physical device run or outstanding selected checks. Phase A complete (4/4). G3-05 awaits separate instruction.

## Phase B

- [x] **G3-05 · Define one validated tuning model** — Needs 01, 04.

  Add pure `Core/Content/ArenaBalance` beside `ArenaRules` for the [tables and controls](#balance-settings). Resolve overrides, caps, units, weights and immutable defaults once. Keep current runtime selection until the consumer cards. Keep immutable gameplay defaults separate from which rules are implemented. No new authoring framework.

  **Pass** Shuffling rows is neutral. Insert/delete works, exact boundaries and plateaus match both tables through `int.MaxValue`. Invalid combinations diagnose the field, unknown candidates stay off. Legacy mode construction and Campaign remain valid.

  **Check** E proposed `ArenaBalanceTests` for every breakpoint ±1, overflow, duplicate/reversed IDs, invalid floats and override inheritance plus existing mode validation. Pure conversion has no scene dependency.

  **Pass · 31 December 2026** · [Filters, correction, boundaries and compatibility](Arena-G3/05/Verification.md) on `042e6b9d` plus G3-05, Unity 6000.3.23f1. Final EditMode 166/166/0/0. Regular W31 80/26/11 and boss W35 135/26/26 reached their plateaus at W51 and W55 through `int.MaxValue`. No runtime or admission changes. Save hashes matched. No selected checks outstanding. Next G3-06.

- [x] **G3-06 · Author Arena Balance Settings** — Needs 05.

  Wire the inline block in `Game/Authoring/ModeDefinition` to `Core/Content/ModeSpec` and `Data/Modes/Arena.asset`. Migrate the current `_arenaSoloBosses`/`_arenaSlabs` inputs to a single source with legacy read fallback. Show fields, units and errors from 05. Separate enabled flags from code-verified capabilities. No shared enemy assets.

  **Pass** Editing a row, cap, boss override, pair chance/HP, each family of modifier values and individual gates/weights survives asset reload without code. Invalid content cannot unlock an unverified entry. Campaign builds without Arena settings. Preserve initial values on the checked-in asset.

  **Check** E round-trip a disposable `ModeDefinition` through catalog construction and one Campaign control. V inspect expanded Inspector, reorder, delete, undo and invalid inputs after reimport. The serialization boundary is the new risk.

  **Pass · 31 December 2026** · [Filters, catalog round-trips and Inspector captures](Arena-G3/06/Verification.md) on `076b7ba2` plus G3-06, Unity 6000.3.23f1. Final EditMode 213/213/0/0 and separate Inspector review 1/1/0/0. Both tables, overrides, controls, Undo, invalid reimport and legacy/Campaign construction passed. Initial settings and save hashes preserved. No new admissions or runtime changes. No selected checks outstanding. Next G3-07.

- [x] **G3-07 · Capture the immutable wave contract** — Needs 05–06.

  Extend `Core/Director/ArenaWavePlan`, `Core/Save/ArenaPlan`, `ArenaSnapshot`, `ArenaRecorder` and `Core/Run/ArenaScore` for the [replay contract](#replay-contract). Define bounded immutable selections, cycles, resolved settings and applied transition facts. Keep the existing wire format active until 08. Seed neutral fields for features still off.

  **Pass** Captures never alias scratch buffers. Changed ordinals, order, effects, caps, cycle membership or terms fail equality or validation where appropriate. Opening → journal and rest → opening cannot mutate the accepted recipe. Terminal stays independent of live content.

  **Check** E `ArenaSnapshotTests` and selected `ArenaScoreTests` for copy, malformed rows, boundary progression and reversed credit. These test the in-memory contract before any disk write.

  **Pass · 31 December 2026** · [Filters, immutable captures, transitions and compatibility](Arena-G3/07/Verification.md) on `f9b9a7d1` plus G3-07, Unity 6000.3.23f1. Final EditMode 756/756/0/0. Scratch reuse preserved W15 support and W20 appointments. Reversed first kills retained 261 until both died in one pass and clear yielded 310. Rest facts stayed separate from W21. Rules 1, Campaign v8, profile v6 and real save hashes preserved. No new runtime rules or outstanding selected checks. Next G3-08 awaits separate instruction.

- [x] **G3-08 · Read legacy openings and persist new ones safely** — Needs 07.

  Wire v2/rules 2 through `Game/Adapters/ArenaJson`, `Core/Save/ArenaSnapshot`, `ArenaRecorder`, `Core/Director/ArenaComposer.Load` and `ArenaComposer.Mix`. Check `ArenaRewards.Valid`, `ArenaFlow`, `RunSession` and local store successor comparisons. Consume saved rest/heal values consistently in `ArenaRecorder.Validate` and `RunSession` restoration. Keep legacy constants for accepted v1 plans. Only activate a new rule on fresh draws once its runtime consumer is ready. Carry the resolved parameters for accepted v2 waves across incremental enabling, including when a feature was off. Validate v1 first, upgrade in memory and switch formats on normal durable writes. No change to Campaign or profile formats.

  **Pass** Prepared, combat, partial-pair, rest and terminal fixtures survive. Legacy prefix, W6 seed 95, bag variants and late lone Croaker replay without extra draws. Reopen after a settings edit with the same accepted values. Future version, broken identity, stale write and malformed cycles retain files. Credit and settlement survive one interrupted replacement.

  **Check** E select `ArenaDiskTests`, `ArenaReloadTests`, `ArenaMixTests` legacy cases and `ArenaSettlementTests` for these boundaries. P one sheltered mixed-version Resume with Campaign Continue intact. This crosses codec, boot and receipt ownership.

  **Pass · 31 December 2026** · [Fixtures, filters, replay, recovery and settlement](Arena-G3/08/Verification.md) on `b273f65f` plus G3-08, Unity 6000.3.23f1. Final EditMode 870/870/0/0 and sheltered PlayMode 3/3/0/0. Validated v1 before in-memory upgrade. Normal writes now use Arena v2/rules 2. Frozen settings, legacy recipes, five cursors, reversed W20 credit and once-only recovery survived replacement and Resume. Campaign v8, profile v6 and real save hashes preserved. No outstanding selected checks. Next G3-09 awaits separate instruction.

- [x] **G3-09 · Replace regular HP and outgoing damage** — Needs 08.

  Feed the active regular row through `ArenaSpawns`, `Core/Ai/EnemySystem.SpawnArrival/Spawn`, `DepthScaling` and `ChaserBehaviour`. Apply [Elite order and damage](#combat-contract) once before spawn events and remaining-HP repair. Check split births, shooter, leap and reflection paths. Preserve Elite pricing and native boss summons. Leave movement to 10.

  **Pass** W26 normal/Elite HP factors 1.75/2.10, damage 1.25 in both. At cap HP factors 2.00/2.40. No old band multiplier, compounding, extra refill or change to Campaign depth. Identical accepted v1 values.

  **Check** E `DepthScalingTests` plus targeted `ArenaFlowTests`/`ArenaMixTests` for promotion, reused bodies, child, escort, projectile and bolt, v1 and a Campaign control. These cover every distinct spawn and damage route touched.

  **Pass · 31 December 2026** · [Filters, fixtures, combat routes and replay](Arena-G3/09/Verification.md) on `d84d31ea` plus G3-09, Unity 6000.3.23f1. Final EditMode 1138/1138/0/0 and sheltered PlayMode 3/3/0/0. Fresh W26 ordinary/Elite HP 1.75/2.10 and damage 1.25 reached 2.00/2.40 and 1.30 at W51. V1 and earlier v2 openings retained G2 through the accepted wave. Verified repair, pool reuse, split children, escorts, Campaign parity and unchanged save hashes. No selected checks outstanding. Next G3-10 awaits separate instruction.

- [x] **G3-10 · Cap positive movement without losing control effects** — Needs 09.

  Resolve one positive factor from `EnemySystem`, `EnemyAgent`, `CrowdControl` and `ShamanBehaviour`, following the [combat contract](#combat-contract). Reserve stat slots at warm-up. Expose bounded direct and aura inputs for later consumers. Preserve native status expiry and slow sources. No active modifier rolls.

  **Pass** W11 starts at 1.03, W26 at 1.10. At saturation a 20% slow yields 1.04 of base. Removing haste restores the correct remaining sources. Stun, knockback, hop travel, tells and attacks retain their rules.

  **Check** E `CrowdControlTests` and focused `ArenaFlowTests` for haste expiry, repeated buff, cap, slow, leap and Campaign parity. P one mixed Shaman chase to compare actual displacement and warning length, since motor execution can differ from intent.

  **Pass · 31 December 2026** · [Filters, compatibility, controls and displacement](Arena-G3/10/Verification.md) on `069ae40d` plus G3-10, Unity 6000.3.23f1. Final EditMode 1244/1244/0/0 and sheltered PlayMode 4/4/0/0. Fresh W26 measured 1.10 walking, 1.30 with Shaman haste, 1.04 with a 20% slow and 0.88 after haste expired. The director warning lasted 1.00 s. Earlier v1 and v2 openings retained their accepted movement, HP and damage. Save hashes matched. No selected checks outstanding. Next G3-11 awaits separate instruction.

- [x] **G3-11 · Measure growth alone** — Needs 09–10.

  Use the [balance method](#balance-method) and `Docs/plan/Arena-AR38-40/ArenaFlowTests.Balance.cs` with modifiers off and reference boss rules. Add only missing first-action and one-hit counters to the measurement copy. Record W6–14 and one capped regular sample. No balance edits to heroes or approved rows.

  **Pass** Matched Marksman, Bladedancer and Axe Master comparisons separate speed, one-hit frequency, first action, damage taken, healer/guard delays and deaths before cap. Identify unsafe or stalled cases and save seeds for 24.

  **Check** B short sample plus one W26+ controlled encounter only if natural attempts miss it. This isolates growth before randomized pressure can obscure the effect.

  **Pass · 31 December 2026** · [Matched growth measurements and replay controls](Arena-G3/11/Verification.md) from `09d20d34` to `39074d06`, Unity 6000.3.23f1. Final EditMode 8/8/0/0, plus two repeats and 12/12/0/0 historical fixture checks. Seeds 1 and 7 across three paths gave six natural starts per version. Deaths before action fell from 70.5% to 67.5% of regular kills in W6–14. Axe Master lost one pre-cap run and needed a refill in the single assisted W51 draw. Keep attrition and support pressure open for G3-24. No confirmed safety violation or tuning. Save hashes matched. No selected checks outstanding. Phase B complete. Next G3-12 awaits separate instruction.

## Phase C

**Shared scope for 12–24.** Use [regular pressure](#regular-pressure), [combat](#combat-contract) and [replay](#replay-contract). Every modifier card changes only its own rule in `Core/Ai`, binding in `EnemySystem`, associated cue in `Game/Views`, settings row in `Data/Modes/Arena.asset` and focused tests. Reuse 12–14. Register and enable just that modifier after pass. For each effect, use E for its exact mechanic and indicated caller. Use P/V on a forced legal ordinal for the stated cue, pause, cleanup and a clean next rental. These are the minimum to prove arithmetic and an identifiable, working on-screen state. Reuse the same small encounter and presentation fixture. No per-effect build sweep.

- [x] **G3-12 · Assign modifiers once per accepted plan** — Needs 11.

  In `ArenaComposer.Mix`, `ArenaWavePlan`, `ArenaPlan` and `ArenaSpawns` run the sparse selection after recipe acceptance. Use stable salted ordinal rolls and whole-plan quotas. Persist explicit assignments with resolved parameters. Production eligibility initially empty. Use test definitions to prove reachability.

  **Pass** No roll through W10. W11 boundary, exclusions, limits, weight endpoints, empty pool and independent switches hold. Same seed/ordinal survives reversed catalogs, warning relocation and Resume. No change to cards, roles, Spawn cursor, price or XP.

  **Check** E focused `ArenaMixTests`/`ArenaComposerTests` plus one `ArenaDiskTests` round trip with multiple selected ordinals. This covers draw and serialization without a large sweep.

  **Pass · 31 December 2026** · [Assignment, replay and compatibility evidence](Arena-G3/12/Verification.md) on `f9fc273f` plus G3-12, Unity 6000.3.23f1. Final EditMode 296/296/0/0, zero skipped. Seeds 1, 7, 38 and 306 preserved recipes, XP and all five cursors. Seed 38 W26 restored ordinals 2, 11 and 19 with exact parameters under closed gates. Warning relocation and rest replay passed. Save hashes matched. All eight production gates remain off, 0/8 effects verified. No selected checks outstanding. Next G3-13 awaits separate instruction.

- [x] **G3-13 · Bind modifier state and genuine combat events** — Needs 12.

  Add bounded per-ordinal state beside `EnemySystem` and bind through `EnemyAgent`, `ArenaSpawns`, `ArenaFlow.Resolve` and `RunSession.RetireArenaWorld`. Place hooks for accepted hit, pre-commit damage, timed update, real death and repair. Keep total health and source facts authoritative. No general effect engine or new kill counter.

  **Pass** Hero, pet, poison, piercing, execute and blocked hits take one defined route. One death per living ordinal. Losing a rental preserves state and remaining HP, stale IDs do nothing. Pause and cleanup create no ticks, orphan events, XP or kills. Warm loop allocates zero.

  **Check** E targeted `ArenaFlowTests.Objectives` repair/expiry, `ArenaScoreTests` and `EnemySystem` damage/ownership cases with `AllocationAssert.None`. Include Campaign hit parity because the resolver is shared.

  **Pass · 31 December 2026** · [Runtime binding, repair and combat evidence](Arena-G3/13/Verification.md) on `631978f6` plus G3-13, Unity 6000.3.23f1. Final EditMode 262/262/0/0 and PlayMode 1/1/0/0, zero skipped. Seed 38 bound ordinals 2, 11 and 19. Seed 1 retained 37.8 HP, 6 grant points and all five cursors through three replacements. Death ownership, pause, cleanup, legacy replay and Campaign parity passed. Warm probes allocated zero. Save hashes matched. All eight gates remain off, 0/8 effects verified. Next G3-14 awaits separate instruction.

- [x] **G3-14 · Pool readable modifier cues** — Needs 03–04, 13.

  Use `Game/Views/EnemyViews`, `ArenaBatches`, `ArenaAlpha`, `Game/Composition/RunScope` and the existing HUD projection. Add scoped slots for body accents, icons, ground rings, transient breaks and numeric stacks. Reuse materials and shared geometry. No per-frame object creation or new HUD framework.

  **Pass** Trial three enhanced actors plus aura recipients fit with two Hunt markers, Elite badges, both insets and active danger. No input interception, camera change, hidden warning, colour-only identification or stale overlay after fade/reuse. Reserve cyan for player/health and hostile red-orange for threats, respect the approved green healing cue.

  **Check** E pool bind/release and warmed reuse. P/V one crowded forced composition with pause, edge markers and retirement. This checks layering before eight effects share it. Defer full pressure profiling to 68.

  **Pass · 31 December 2026** · [Pool, runtime, filters and muted captures](Arena-G3/14/Verification.md) on `eac418bd` plus G3-14, Unity 6000.3.23f1. Final distinct EditMode 87/87/0/0 and PlayMode 6/6/0/0 after a focused repeat, zero skipped. Ranger seed 18 W26 showed three enhanced actors, recipients, two Hunt markers, two Elites and active danger in both inset layouts. Repair, pause, retirement, reuse during the fade, replay and Campaign checks passed. Warm probes allocated zero. Save hashes matched. All eight gates remain off, 0/8 effects verified. Next G3-15 awaits separate instruction.

- [x] **G3-15 · Armored** — Needs 14.

  Reduce eligible incoming damage **25%** while pre-hit HP is above **50%**. Break once at or below half after the hit. Show grey metal armour, hit sparks and visible break fragments. No rearm from healing.

  **Pass/check** E 100 HP receiving 80 loses 60, breaks at 40 and takes full next damage even after healing above half. Cover exact half, lethal crossing, blocked hit and pierce caller. P/V inspect sparks and one break through repair to catch duplicate cues.

  **Pass · 31 December 2026** · [Damage, production draws, repair and muted captures](Arena-G3/15/Verification.md) on `5e61965b` plus G3-15, Unity 6000.3.23f1. Final distinct EditMode 253/253/0/0 and PlayMode 7/7/0/0, zero skipped. A hit of 80 left 40/100 HP. Exact half and lethal crossings broke once. Healing and repair never rearmed. Seed 1 W12 applied 25% and saved seed 18 W26 retained 21%. Both inset layouts, Campaign, replay and zero-allocation probes passed. Save hashes matched. Armored alone enabled, 1/8 verified. Next G3-16 awaits separate instruction.

- [x] **G3-16 · Haste** — Needs 14.

  Apply **+15%** movement over same-wave ordinary speed until death via 10. Wind streaks only while moving and a lightning icon overhead. No attack or warning acceleration.

  **Pass/check** E compare W11 factor 1.1845, capped Shaman haste, slow and stun with an ordinary attacker on the same clock. P/V compare chase, stop, attack and resume. This observes the distinction between movement and execution speed.

  **Pass · 1 January 2027** · [Movement, attack timing, production draws and muted sequences](Arena-G3/16/Verification.md) on `58823da2` plus G3-16, Unity 6000.3.23f1. Final distinct EditMode 364/364/0/0 and PlayMode 9/9/0/0, zero skipped. Pitcher moved 15% farther at W11 and W26, factors 1.1845 and 1.265. Shaman cap 1.30, slowed 1.04. Attack clocks matched. Saved Hunt retained 12% Haste and 21% Armored. Both inset layouts, repair, retirement, Campaign, replay and warmed allocation checks passed. Save hashes matched. Only Armored and Haste enabled, 2/8 verified. Next G3-17 awaits separate instruction.

- [x] **G3-17 · Shielded** — Needs 14.

  Spawn with a **40%** maximum-HP all-direction shield. Spend it before HP, pass same-hit overflow through and never recharge. Use the existing source-keyed `Health.GrantShield` and measure the `GrantedShield` delta. Granted absorption is absent from `DamageResult.ToShield`. Preserve player shield semantics. Show a translucent energy bubble, progressive cracks and shatter.

  **Pass/check** E 100 HP + 40 shield, opposite-side hits of 10 and 45 leave 85 HP, 15 effective HP damage and one break. Cover exact exhaustion, pet and guard-piercing, overkill and repair. P/V inspect cracks and one shatter. Check shared `HealthTests` only if edited.

  **Pass · 1 January 2027** · [Shield accounting, production draws, repair and muted sequences](Arena-G3/17/Verification.md) on `2ea472d5` plus G3-17, Unity 6000.3.23f1. Final distinct EditMode 477/477/0/0 and PlayMode 10/10/0/0, zero skipped. Opposite hits of 10 and 45 spent 40, scored 15 and left 85 HP with one break. Exact and lethal shatter, both inset layouts, healing, repair, retirement, replay, Campaign and warmed allocation checks passed. Save hashes matched. Seed 38 W11 chose Pitcher 9. Seed 18 W26 paired Shielded Scorpion 17 with Haste Frog 15. Only Armored, Haste and Shielded enabled, 3/8 verified. Next G3-18 awaits separate instruction.

- [x] **G3-18 · Regeneration** — Needs 14.

  After **2 s** without damage restore **5% max HP/s** up to **40% max HP actually restored over the lifetime**. Every damaging hit interrupts and restarts the delay. Use only elapsed eligible time across uneven ticks. Show a green plus overhead and rising green particles while healing. No reset at full HP or on repair.

  **Pass/check** E 100 HP restores 5 after one eligible second, stops at 40 across interrupted periods. Check poison, overheal, external Priest/Shaman heal and death, credit only self-healing against the cap. P/V interrupt twice on a durable target. This checks the loop that could stall a wave.

  **Pass · 1 January 2027** · [Timing, actual HP accounting, admission, replay and muted camera sequences](Arena-G3/18/Verification.md) on `1a9d507b` plus G3-18, Unity 6000.3.23f1. Final focused EditMode 519/519/0/0 and PlayMode 13/13/0/0, zero skipped. On 100 HP, no gain at 2 s, 5 at 3 s and 40 total across two interruptions for all four tick schedules. Seed 269 W16 drew Scorpion 1. Seed 52 W24 paired Bullfrog 5 with Haste Frog 6. Both inset directions, repair, retirement, external healing, attribution, Campaign, save hashes and warmed allocation checks passed. Only Armored, Haste, Shielded and Regeneration enabled, 4/8 verified. Next G3-19 awaits separate instruction.

- [x] **G3-19 · Berserker with Unyielding** — Needs 14.

  Trigger once at **≤30% HP**, including a lethal first hit. **+30% damage from the next attack onward** and **+20% movement** persist even after healing. For **3 s** prevent death, clamp lethal hits to **1 HP** and latch the first lethal source. Subsequent hits cannot restart protection or steal the kill. Handle `Core/Effects/Killshot` execute without false death feedback. Resolve the latched death once at expiry even after healing. Use an Arena-only lethal floor at resolution, including at exactly 1 HP, without granting hit immunity. Preserve nonlethal damage, stun, slow and knockback. Red glow, crossed swords, activation burst and red flames that fade when protection ends.

  **Pass/check** E cross at equality, full-to-lethal, nonlethal activation, repeated lethal at 1, pet/poison and execute, healing, expiry ± one tick, simultaneous deaths and wave retirement before expiry. Verify one kill with the original owner or zero after cleanup. P/V hold through pause, attack and last-required expiry. Use affected `KillshotTests` and one Campaign control because execute bypasses ordinary damage. This covers delayed score and protection without changing hero balance.

  **Pass · 1 January 2027** · [Damage, ownership, deadlines, production draws and muted camera sequences](Arena-G3/19/Verification.md) on `d0241f3c` plus G3-19, Unity 6000.3.23f1. Final focused EditMode 731/731/0/0 and PlayMode 14/14/0/0, zero skipped. On 100 HP, 30 triggered once. Healing to 80 survived expiry without a lethal. Four schedules paid the original hero once at 3 s for 109 total damage. A pet lethal at 1.25 s retained the kill through full healing. Seed 2 W16 drew Bullfrog 12. All 32 gate combinations, both inset directions, repair, retirement, replay, Campaign, save hashes and warmed allocation checks passed. Only Armored, Haste, Shielded, Regeneration and Berserker enabled, 5/8 verified. Next G3-20 awaits separate instruction.

- [x] **G3-20 · Commander** — Needs 14, 16.

  Continuous **6 m** aura gives nearby living allies **+25% damage and +15% movement**. Exclude self and bosses. No heal. Evaluate membership at relevant movement/death edges, keep one benefit if any other source remains. Include valid modified allies and native haste under 10. Small flag, faint ground range and small boost marker on recipients.

  **Pass/check** E radius ± epsilon, moving source, exit, death, two sources, Haste, Elite, finite children, Shaman/Priest and reflected bolt. Verify one bonus and no retroactive projectile increase. P/V move between two controlled sources and kill one. This catches flicker, duplicate stacking and stale recipients.

  **Pass · 1 January 2027** · [Coverage, handoff, attack commitments, production draws and muted camera sequences](Arena-G3/20/Verification.md) on `6900b52f` plus G3-20, Unity 6000.3.23f1. Final distinct cases after focused reruns, EditMode 817/817/0/0 and PlayMode 16/16/0/0, zero skipped. At 5.999 and 6 m, 10 damage and 5 m/s became 12.5 and 5.75. At 6.001 m or last source death, 10 and 5. One bonus through overlap and handoff. W21 seeds 306 and 20 drew Frog and Bullfrog. All 64 gate combinations, mirrored insets, repair, retirement, replay, Campaign, save hashes and warmed allocation checks passed. Only Armored, Haste, Shielded, Regeneration, Berserker and Commander enabled, 6/8 verified. Next G3-21 awaits separate instruction.

- [x] **G3-21 · Enraged** — Needs 14.

  Each non-summoned ally death within **8 m** gives **+10% damage and +5% movement**, up to **5** stacks. Refresh a single **8 s** timer on a qualifying gain, including a trial refresh at cap. Expire all together. Grow a fire aura with stacks and show the count overhead. Ignore self, summons, retirement and duplicate notifications.

  **Pass/check** E simultaneous near/far deaths, last gain before expiry, sixth qualifying death, source death, summon and despawn. Five yield +50%/+25% before movement cap, then zero at expiry. P/V check count and aura tiers across a mass kill. This targets event ordering and timer reuse.

  **Pass · 1 January 2027** · [Death eligibility, measurements A–F, production draws and timed camera sequences](Arena-G3/21/Verification.md) on `fb727727` plus G3-21, Unity 6000.3.23f1. Final distinct cases after focused reruns, EditMode 892/892/0/0 and PlayMode 19/19/0/0, zero skipped. 7.999/8/8.001 m yielded 1/1/0. Five gains raised 10 damage and 5 m/s to 15 and 6.25. A sixth at 11.5 s kept five and moved expiry from 12 to 19.5. Both death orders, commitments, repair, retirement, replay, Campaign, save hashes, allocation checks and mirrored layouts passed. W21 seeds 5 and 7 drew Scorpion and Frog. All 128 gate combinations passed. Armored, Haste, Shielded, Regeneration, Berserker, Commander and Enraged enabled, 7/8 verified. Next G3-22 awaits separate instruction.

- [x] **G3-22 · Protect a walkable exit for death warnings** — Needs 13–14.

  Reuse `Core/Combat/ArenaStrike` segment and threat checks, `WorldSnapshot` clearance and `ArenaSpawns`. Add a bounded joint route test for fixed death circles against walls, bodies, shots, locked attacks and other circles over time. Reserve warning capacity. Protect the exit from new conflicting commitments or spawns. No general planner or change to Hazard clocks.

  **Pass** At the lower of actual walk speed and 3 m/s, trial reaction allowance 0.4 s, at least one path clears all relevant impacts without a dash. Test two simultaneous and staggered deaths. Exclude unsafe combinations at composition, constrain future conflicting commitments and reject an unsafe rollout. Never silently omit, retarget or postpone a promised blast. Record impossible cases for 23.

  **Check** E extend `ArenaFlowTests.Strike` with centre, wall, corner, one remaining path, blocked path, full volley and two circles. Use [existing strip evidence](Arena-AR24-25-Verification.md#lock-and-damage-contract) for unchanged Hazard semantics. Geometry is the new dependency.

  **Pass · 1 January 2027** · [Walking budgets, joint routes, commitment and cleanup matrices, rollout restrictions](Arena-G3/22/Verification.md) and [filters, measurements and corrections](Arena-G3/22/Filters.txt) on `1d6036d9` plus G3-22, Unity 6000.3.23f1. Final EditMode 1362/1362/0/0 and PlayMode 15/15/0/0, zero skipped. At 3 m/s the 1.5 s cue with .4 s reaction gave 3.21 m after acceleration against >2.995 m required. Seed 298 walked 3.275 m. Two immutable slots, conflicting requests refused, staggered reversal, 17 Hazard cases, seven modifiers, replay, Campaign, save hashes and zero warmed Core allocations passed. Opposing exits and tight corner pairs can be impossible. Explosive remains disabled, 7/8 verified. Next G3-23 awaits separate instruction.

- [x] **G3-23 · Explosive** — Needs 22.

  On genuine death retain position and raw authored base damage outside the rental. Warn **1.5 s** there, then hit within **2.5 m** once for **150% of base damage** through normal player defenses. No wave, aura or enrage multiplier, chain reaction or enemy damage. Cancel pending blasts at wave end. Show explosive marker alive, filling ground circle, then burst.

  **Pass/check** E base 8 gives 12 even late. Check radius/clock edges, already-dead owner, simultaneous deaths, shield/dodge, last kill and expiry cancellation. P/V walk the hardest route from 22 muted with movement skill unavailable and two overlapping deaths. Require visible deadlines, protected walking opportunities under the approved rule below and no post-clear burst before enabling.

  **Owner correction · 1 January 2027** · The [approved rule](Arena-G3-Decisions.md) supersedes only the universal no-forced-hit reading in the two historical findings below. For either species, including frozen openings, identify and protect a common ordinary walk whenever physically available with .4 s reaction, at most 3 m/s and .495 m clearance. Preserve earlier deadlines and valid reservations across failed extensions. Prevent later avoidable conflicts. Honour a demonstrably unavoidable prior hit and still protect the blast escape without relying on immunity. Voluntary exposure remains possible. Only independent proof of existing confinement, geometry, controls, immutable commitments or incompatible deadlines permits an impossibility exception. A search miss is inconclusive.

  **Historical block · 1 January 2027** · [Genuine deaths, damage, measured walks and counterexamples](Arena-G3/23/Verification.md), [muted captures](Arena-G3/23/Presentation.md) and [filters](Arena-G3/23/Filters.txt) on `3dde6e98` plus G3-23. Unity 6000.3.23f1 passed 1,628 EditMode and 31 PlayMode cases, including negative controls. W26 seed 392 replay produced an unavoidable corner hit at the approved 3 m/s cap. Native 3.2 m/s missed damage by .01058 m but could not meet required clearance. An earlier Frog windup also hit inside reaction. Preserve the fixed explosion and prior commitments. Explosive stays disabled pending a pre-death safety guarantee. G3-23 remains next, 22/72 and 7/8 verified.

  **Historical safety follow-up · 1 January 2027** · [Controller traces, feasibility and decision](Arena-G3/23/Safety-Resolution/Verification.md) on `7d12006e` plus focused tests. Normal stick input and automatic fire on the accepted W26 opening reproduced a Scorpion death with at most 2.43806 m separation even allowing extra wall space at 3 m/s. An earlier Frog also hit for 10 with or without the blast. Unity passed 814 EditMode and 14 PlayMode cases. The universal guarantee remains blocked pending an owner decision on its scope. Explosive stays off. G3-23 stays open.

  **Contract corrected, rollout blocked · 1 January 2027** · [Verification](Arena-G3/23/Contract-Correction/Verification.md) and [safety matrix](Arena-G3/23/Contract-Correction/Matrix.md) on `00a8f9e6` plus this change. Unity 6000.3.23f1 passed 1,679 EditMode and 49 PlayMode cases. Reversal and the matched Frog strike now preserve a blast exit. W26 Panther timing still allows only provisional protection, and dynamic occupancy and prior attack envelopes leave unproven rejections. Bound the locked release more tightly and verify the remaining joint cases. No new owner ruling needed. Explosive stays disabled. G3-23 remains next, 22/72 and 7/8 verified and enabled.

  **Remaining safety · 1 January 2027** · [Run record](Arena-G3/23/Remaining-Safety/Verification.md), [clock](Arena-G3/23/Remaining-Safety/Clock.md) and [dispositions](Arena-G3/23/Remaining-Safety/Matrix.md) on `732868db` plus this change. W26 Panther clears before release. Timed occupancy proves the NE #4 pocket cannot meet the cap. Protected passages, axial wall turns, braking gaps and staggered reversals pass the measured controls. Unity passed 1,726 EditMode cases and 61 distinct PlayMode cases across the recorded runs. Prior landing, changing occupancy, attack timing and narrow joint routes remain unresolved. Explosive stays disabled. G3-23 stays open and next, 22/72 and 7/8 verified and enabled.

  **Historical crossing block · 1 January 2027** · [Verification and blocker](Arena-G3/23/Final-Safety/Verification.md), [measurements](Arena-G3/23/Final-Safety/Matrix.md) and [filters](Arena-G3/23/Final-Safety/Filters.txt) on `e279077f` plus this change. Unity passed 1,761 EditMode and 82 PlayMode cases on the final source tree. Corrected prior contacts, changing occupants, narrow joint turns and wall returns. In the controlled W26 crossing a moving Frog deflects one of two committed Bullfrogs. The player clears both bites and walks 3.275 m with no loss, but the game leaves that walk unprotected until landing. Keep Explosive disabled. G3-23 remains open and next, 22/72 overall, C 11/13 and 7/8 verified and enabled.

  **Pass · 1 January 2027** · [Verification and compatibility](Arena-G3/23/Walking-Safety/Verification.md), [walking measurements](Arena-G3/23/Walking-Safety/Matrix.md) and [filters and corrections](Arena-G3/23/Walking-Safety/Filters.txt) on `5a4a2b6d` plus G3-23. Unity 6000.3.23f1 covered 1,772 passing EditMode cases and 80 distinct passing PlayMode cases across the recorded runs after corrections. W26 seed 392 guards the deflected crossing at +.05 s. After a full .4 s reaction the two bites miss and the same walk clears both deadlines by 3.125 and 5.949 m. Shove, turn under fire, saved geometry, changing wall passage, rental recovery, zero warmed allocations and save hashes checked. Explosive enabled from W16. Overall 23/72, C 12/13 and 8/8 verified and enabled. Next G3-24 awaits separate instruction.

- [ ] **G3-24 · Review the eight effects together** — Needs 15–21, 23.

  Compare against 11 using `ArenaMixTests`, `ArenaFlowTests` and the measurement driver. Check prevalence, sparse-wave variety, combinations with both supports, Elite, marked escort, brood, Hazard and crowded warnings. Tune trial rates, filters and caps only. Keep the objective distribution.

  **Pass** All eight reachable on legal IDs and absent before their gates. No duplicate triggers, lost kills, runaway sustain, blocked escape or stale effect on replay. Compare deaths, hits, time to first action, exits and duration with 11. Record accepted settings and flagged seeds.

  **Check** E narrow W10/11, 16, 21, 26 and cap draws with forced conflicts. B matched short sample. P/V one worst supported crowd with an interrupted opening. This checks cross-effects and avoids eight repeat grids.

## Phase D

Use [boss settings](#boss-settings-and-rotation), [replay](#replay-contract) and [combat](#combat-contract). Build against the two current solos and reference pair. Use isolated candidate fixtures for missing content, keep production eligibility gated by individual admissions. Replace brittle seed assumptions in affected tests with explicit approved fixture pools or deterministic selection of a matching seed. Keep genuine legacy seed assertions. Update affected invariants in `ArenaMixTests.FullDrawAndResume` as the old five-slot, slab and two-ID assumptions change. Exercise the same assertions on a short fixture while iterating and reserve the complete sweep for 67.

- [ ] **G3-25 · Define verified boss capabilities** — Needs 08, 24.

  Replace `ArenaRules.HasDuneclaw` as the selection boundary with bounded catalog descriptors in `Core/Director/ArenaBossRules`. Bind boss ID, body, phases, terrain requirements, potential native claims, attack settings and compatible pair whitelist. Keep the synthetic three-phase Arena Croaker. Validate references once, including behaviour dispatch in `RunSession`. No generic Campaign roster import.

  **Pass** Only reviewed IDs can be selectable. Unknown, incomplete, duplicate, final and unsupported entries stay out even if enabled in the Inspector. Missing slabs excludes Duneclaw from new draws. A valid disabled solo remains replayable.

  **Check** E `ArenaComposerTests`, selected `BossDispatchTests` and one existing catalog rejection for missing body, floor and summons. The risk is catalog admission.

- [ ] **G3-26 · Prepare boss bodies and views by identity** — Needs 25.

  Replace `EnemyRegistry` and `EnemySystem.PrepareArena/SpawnBoss` two-body assumptions, `ArenaFlow` startup and `EnemyViews.ArenaDemand` with scoped warmed entries for supported content, including admitted native looks and saved appointments. Keep a behaviour bound to the correct agent. Use max simultaneous demand per shared prefab across legal layouts. No new service or Campaign pool changes.

  **Pass** Two distinct graphs coexist in either order. Repair/reuse resets phase, stat sources, buffs, effects and callbacks. No stale ID, missing body or warmed simulation allocation. Measure incremental pool counts.

  **Check** E repeated rent/return with `AllocationAssert.None`, ownership and `ArenaFlowTests.Pair` repair. P one reversed reference release and cleanup through `BossOwnershipTests` or `ArenaOpeningTests`. This catches prefab and graph aliasing.

- [ ] **G3-27 · Apply scaled solo and pair HP and damage** — Needs 26.

  Pass resolved factors via `ArenaFlow`/`ArenaSpawns` to `EnemySystem.SpawnBoss` before notifications. Replace the paired-only `ArenaBossPair.Hp` branch. Use `DepthScaling.ApplyMultipliers` once for contact-derived moves and one explicit accessor for independent damage stats such as Duneclaw Sweep/Slam. Bind the other bosses' fixed paths in their solo cards. Bind the linked paired jump settings from 06 in `ArenaBossPair` and `CroakerBehaviour`, including the shared warning/impact geometry. No cooldown change.

  **Pass** W5 reference HP 864/1,000. Edited paired gather time moves the cue deadline, clip and hit together without changing flight duration. W20 Duneclaw solo 1,750, pair 1,225, slam 18.4 either way. Croaker ring and fissure receive the same single wave factor. Healing, phases and HP repair use scaled maximum. No inherited scaling on native adds or Campaign bosses.

  **Check** E `ArenaFlowTests.Solos/Pair`, Croaker and Duneclaw impact cases at W5/20/cap and one Campaign depth control. Include the 01 timing probe with an edited gather value. These cover both damage sources and ordering.

- [ ] **G3-28 · Scale eligible attack cooldowns** — Needs 27.

  Add one scoped interval calculation beside `Core/Ai/BossBehaviour` and use it at the original scheduling points in `CroakerBehaviour`. Establish the eligibility list below for solo cards. Keep separate hard floors and pair arbitration. No global ticking multiplier.

  **Pass** Croaker slam/lash 8 s at W5, 6.8 s at W20, 5.6 s at cap. Preserve chain gaps, the full warning, Duneclaw's 0.35 s combo gap and 3 s broken-slab pin. A pending attack cannot be shortened by a settings edit.

  **Check** E `CroakerBehaviourTests`, `DuneclawSlabTests` and `ArenaFlowTests.Pair` through cooldown versus commitment and a Campaign control. P/V reuse a paired hop/slab clip at cap to confirm timing under the shorter interval.

  **Trial eligibility for 35–42** Scale repeat-only idle attack gaps after Mother Pitcher and Thornheart recovery, Warlord charge/lob cooldowns and Colossus ray cooldown. Preserve initial delays, exposed windows, full recovery, seals, ward, guard, repairs, brood/War Cry, fan travel, feather spacing, burrow and all intra-combo timing. Duneclaw, Shardback, Hierophant, Gravemaw and Matriarch have no separate repeat attack timer in the inspected paths. Leave their recovery-only loops intact. Verify each mapping when binding it. No invented attack or speed-up to force a reduction.

- [ ] **G3-29 · Reserve native adds and schedule solo support** — Needs 26–28.

  Replace `BuildBoss`'s 1/4 and pair capacity 5, `ArenaSpawns.AdvancePair`'s hard-coded three, and Croaker/Duneclaw-only recovery checks. Use per-owner allowances in `ArenaBossRules`, `ArenaFlow`, `BossBehaviour.Summon` and behaviour-created claims. Distinguish active, warned, promised children, corpses awaiting physical release and unrelated external claims. Preserve the 80 pair threat budget. No new adds.

  **Pass** Enforce plan cap ≤18 and free registry slots, including pending pods and transitions. Reserve before telegraph, convert claims exactly once, release on death/retirement. No silent truncation of required native groups. Optional solo support waits for the real recovery and safe route, never holds a clear. Both assignments work without assuming a sand boss.

  **Check** E `ArenaSpawnsTests` and `ArenaFlowTests.Solos/Pair` for capacity minus one, exact fit, simultaneous births, dead parent, support held through beat and cancellation. P one Duneclaw brood transition with outside claims. Structural checks precede candidate measurements.

- [ ] **G3-30 · Validate temporary layouts before release** — Needs 29.

  Generalize `ArenaWavePlan.Terrain`, `ArenaSpawns.Safe/Slabs`, `ArenaPlan`, `Game/Adapters/SnapshotBuilder` and `Game/Views/CoverViews`. Represent per-owner layout requirements, including slabs plus cover together. Reuse existing pooled `Prefabs/Arenas` footprints and cover probes. `CoverViews` currently positions scenery at spawn, so check proposed footprints before both warning and materialization. Keep the permanent floor unchanged.

  **Pass** Test the whole arrangement against ±18 m bounds, hero, pets, bodies, sight lines, NavMesh and exits. Use configured arrival warnings on live and resumed release. Warn again in full after relocation (1.0 s regular, 1.4 s boss by default). Preserve W2–4 spacing. Never bury an actor or place a mandatory anchor off-centre. For occupied centre allow safe waiting and clearly indicate the reserved footprint. Diagnose stalls beyond 3 s, reject layouts without a viable release. Break/lift by owner, refresh queries, restore bare floor.

  **Check** E `ArenaSpawnsTests` for edited warning time, corner, centre camping and blocked geometry. P/V one pooled cover placement/removal and slab route with movement, pet and projectile through the vacated lane. Physics and visibility need actual views.

- [ ] **G3-31 · Identify arbitrary bosses on the HUD** — Needs 26.

  In `Game/Presentation/HudPresenter` and `BossBarView` replace the Croaker/otherwise-Duneclaw name branch with catalog body `LocKey` lookup. Use `EnemySpec.NameKey` via the appointed `BossSpec.EnemySpecId`. Check both locale assets, actual thresholds and stable side/ordinal binding. No HUD redesign.

  **Pass** Ten correct names, independent phase marks and health, survivor retains its side. No stale name through repair, pause, cleanup and next solo. Long Pseudo names leave objective, controls and danger visible.

  **Check** E `BossBarViewTests` plus all ten key lookups. P/V use two longest localized labels on both sides and remove one. This covers the conditional and layout once.

- [ ] **G3-32 · Draw the weighted solo cycle** — Needs 25, 29–31.

  In `ArenaBossRules.Select`, `ArenaComposer`, `ArenaComposer.Mix` and `ArenaWavePlan` use the [rotation procedure](#boss-settings-and-rotation). Commit history to 07–08 only after a legal plan. Preserve support sector selection and legacy restore. No pair selection changes here.

  **Pass** Synthetic verified pools grow 4→6→8→10. A spent ID stays spent as new entries join. No avoidable repeat at refill or after a pair. Single available boss works. Reordering the catalog preserves plan and restored successor.

  **Check** E `ArenaMixTests` with fixed boundary rolls, unequal weights, exhaustion, later entrants, disabled ID, single option, restore and reversed catalog. A small exhaustive fixture proves the selection branches.

- [ ] **G3-33 · Draw the independent unordered pair cycle** — Needs 32.

  Replace the one-combination predicate and shared roll in `ArenaBossRules.CanPair/Pair` and `ArenaComposer.Mix`. Validate the pair key, member eligibility, joint layout, claims and cadence. Preserve ordered assignments separately, including centre plus mirrored partner. No enablement of new combinations.

  **Pass** 0/40/100% settings respect W20, mandatory next solo and empty fallback. Reversal never refills a spent key. Prefer absent members, permit necessary overlap and finish each cycle. Resume at rest and after first kill produces identical successors and credits.

  **Check** E `ArenaMixTests` and `PairedJournal` with independent weights, exhaustion, reversed pads, overlap-only and 18/19 claims. One codec successor including both cycles exercises persistence. Save distribution measurement for 67.

- [ ] **G3-34 · Calibrate the reference boss changes** — Needs 27–33.

  Compare W5, W20 and capped cooldown against 11/24 and [AR26](Arena-AR26-Verification.md) using reference-only settings and the measurement driver. Separate solo growth, pair HP and cooldown effects. Record first action, first kill, clear time, damage, safe gaps, healing and time unavailable.

  **Pass** W5 controls still match their numerical baseline. No compressed tell, hidden pin, stalled support, lost credit or mandatory dodge chain. Record outliers before expanding the pool. Reopen the responsible card if unsafe.

  **Check** B targeted levelled Marksman and Bladedancer plus the slower Axe Master on the longest solo. P/V reuse 28–30 footage, add only a missing capped interaction. This is a timing comparison, the compatibility grid remains in 55.

## Phase E

### Solo admission

**Required for each of 35–42, individually.** Needs 34. Work only on the named boss's descriptor, settings row, existing `Core/Ai/<name>Behaviour` and applicable `<name>Stats`, `Game/Views` presentation, current `RunSession` dispatch and matching Arena tests. Use `Data/Enemies/*Boss.asset` and existing cover prefabs as read-only sources. Reuse 25–31. Supply actual recovery signals for support. Measure native claim peaks including phase overlap. Bind damage once and the timer policy of 28. No paired release here.

**Pass per solo** Require its first eligible wave and absence earlier, authored phase sequence, genuine AI and damage windows, readable warning before every threat, traversable access with no movement skill, native spawn counts and ownership, support through recovery, correct bar, clean retirement and re-entry. No leftover scenery or pending effects. Enable that ID alone after proof. If unsafe, record the offending setup and keep it out.

**Minimum per solo** E affected native case named below with Arena and Campaign control, plus a focused `ArenaFlowTests.Solos` case for selection/claims and a restored opening. P/V adapt `ArenaOpeningTests.SoloSequence` to one forced encounter using real physics and AI. Exercise the listed risk through thresholds and cleanup, include support at an eligible wave and probe capped timing in E. Use the specified hero to expose the limiting interaction. Add another only on a demonstrated gap. Individual checks are necessary because each boss has a different layout, lifetime or targeting rule.

- [ ] **G3-35 · Mother Pitcher, W5** — Needs 34.

  Bind `MotherPitcherBehaviour`, `Cover_MotherStones` and bud/pod views. Use her anchored placement and open-ground reports. Account for three buds, late phase frogs and up to three prior hatches (trial extra 9). Include first-tick phase-zero summons. Keep shield reduction, barrage, spray and egg timing.

  **Pass/check** Clear buds through stones to remove protection, hatch across a threshold without double claims, cancel airborne lobs and pending hatches on death. E `MotherPitcherPlacementTests` and `MotherPitcherPodTests`. P/V Ranger sight lines and target switching expose an unreachable shield.

- [ ] **G3-36 · Shardback, W5** — Needs 34.

  Bind `ShardbackBehaviour`, `ShardbackProbeAdapter`, `ShardbackPillars` and `ShardbackView`. Preserve three pillar slots with lifetime checks, fan, charge stop, recovery, burst and two Beetles at 66%. Scale the independent armed damage once.

  **Pass/check** Aimed collision breaks exactly one intended pillar, wall miss grants no pillar opening and stale reports cannot break its replacement. Check the burst from near and far. E `ShardbackChargeTests`/`ShardbackProbeAdapterTests`. P/V Dervish at a pillar and on a miss tests contact and escape.

- [ ] **G3-37 · Mossguard Warlord, W10** — Needs 34.

  Bind `WarlordBehaviour`, `Cover_WarlordStones`, lane stops and `WarlordView`. Preserve guard orientation, charge daze, sweeps, lob and War Cry's two guards. Scale repeat charge/lob timers only. Distinguish summoned guards from regular Mossguard selection.

  **Pass/check** Stone bait opens the shield, flanking remains possible, later combo and two guards leave a lane. No duplicate adds on beat. E `WarlordChargeTests` and `WarlordWarCryTests`. P/V Beastmaster returning axes and pet around stones test access.

- [ ] **G3-38 · Hierophant, W10** — Needs 34.

  Bind `HierophantBehaviour` and `HierophantView`. Scale seal/fire hits only once. Preserve ward break, priest heal interruption, dual seals and replacement of Priest/Slinger only after both are gone (two extras). Keep their native bonuses separate.

  **Pass/check** Player can reach and interrupt the healer, escape both seals and finish despite renewed escorts. No ward on dead priest, lingering heal, repeated kill reward or replacement after cleanup. E `HierophantBehaviourTests`. P/V Ranger focus swap tests the heal loop and overlapping markers.

- [ ] **G3-39 · Thornheart, W15** — Needs 34.

  Bind `ThornheartBehaviour`, `ThornSystem` and `ThornheartView`. Require true centre, preserve closing ring, root walls, slam and exposed window. Track three final pods and their three Rootlings each (estimate nine extras). Count actual pod bodies as well if concurrent.

  **Pass/check** Walk inside the shrinking boundary past roots, reach pods, retain the exposed opening and clear all walls, ring and births. E `ThornheartPhaseTests`/`ThornheartPodTests` including occupied centre. P/V Dervish from the edge tests melee reach during closure.

- [ ] **G3-40 · Sundial Colossus, W15** — Needs 34.

  Bind `ColossusBehaviour` and `ColossusView`. Scale stomp, sweep and ray damage and the ray's repeat cooldown. Preserve plate reduction/repair, three-second phase beat, sector intervals, reverse return and two Jackals at 66%.

  **Pass/check** Front versus flank damage differs correctly, plates repair only at the intended beat, ray and return have visible walking exits. E `ColossusBehaviourTests` for directional damage and sector order. P/V Dervish crosses back behind the sweep to prove flank access.

- [ ] **G3-41 · Gravemaw, W20** — Needs 34.

  Bind `GravemawBehaviour`, `GravemawStats`, `Cover_GravemawRuins` and `GravemawView`. Four ruins, actual **50%** threshold, four combined live adds/open cracks. Preserve predicted second eruption, throw, tremor, spit and surfaced window.

  **Pass/check** Both emergence points and throw landing remain legal, burrow always returns to an accessible damage window and pending cracks vanish on retirement. E `GravemawPhaseTests`/`GravemawThrowTests`. P/V Dervish among ruins tests the shortest melee approach and ring exit.

- [ ] **G3-42 · Carrion Matriarch, W20** — Needs 34.

  Bind `MatriarchBehaviour`, `MatriarchView` and the airborne handling in `RunSession`. Preserve shove/pounce, two targetable vultures, brood flight, feather rain and dive on final brood death. Scale its independent attack damage routes once.

  **Pass/check** Both vultures remain reachable, last death triggers one warned dive and vulnerability returns. No orphan feathers, duplicate brood or invulnerable stall after simultaneous kills. E `MatriarchFlightTests` and affected `MatriarchBehaviourTests`. P/V Beastmaster focus and pet retargeting expose inaccessible brood.

- [ ] **G3-43 · Review expanding solo difficulty and repetition** — Needs 35–42.

  Compare actual draws and `ArenaOpeningTests.Solos` evidence with 34. Inspect the earned-build cost of W5 newcomers and the slowest late windows. Adjust only provisional overrides/weights with before/after evidence. Keep phase identity and approved initial table visible.

  **Pass** Show 4/6/8/10 eligible counts, weighted cycle traces, consecutive overlap, support waits, clear and vulnerable times, HP before/after recovery and first-action outliers. Resolve a stalled solo before pair work for that boss.

  **Check** E one controlled rotation through exhaustion and refill. B reuse each solo's traces, target only the quickest and longest examples with Marksman and the most affected slow build. This separates roster effects from pairing.

## Phase F

**Purpose.** Assemble safe shared scheduling once. Hook each move before its first visible cue. Reserve a multi-part committed sequence through the last real threat and evaluate the walking route for every component. Recheck a separately targeted follow-up before its own lock. Do not stretch, drop or retarget a shown attack. A major's actual impact starts the separate **≥1.25 s** delay to the next major commitment while both live, including repeated commitments by the same boss. Lingering damage can require longer. Keep existing native gaps within a single committed move. No boss alternation requirement after partner death.

- [ ] **G3-44 · Extend major reservations and walking tests** — Needs 34.

  Extend `Core/Ai/ArenaBossPair.Reserve/Impact/Retire` using bounded hazard geometry, `WorldSnapshot.ClearApproach` and the route checks from 22. Use the configured handoff, walk and reaction settings from 06 with the existing 16 headings, at most 3.1 m/s or actual slower walk, at least 0.30 s reaction, actor radius, moving bodies, cover and timed footprints. Include returns, projectiles, imminent claims and ring expansion. No per-pair scheduler.

  **Pass** Deny unsafe commitments before warning. A blocked request cannot monopolize priority. Retries expire for departed/stunned owners, retain real timing when granted and release on cancellation/death. A valid route must clear all impacts. Detect repeated waits and surface the exact blockers in tests, never force a hit.

  **Check** E extend `PairRaceAndRecovery` with late impacts, one open exit, no exit, movement unavailable, delayed projectile, stale request and survivor. Recheck 01's chain timing. These are geometry and ownership boundaries.

- [ ] **G3-45 · Coordinate phase beats, summons and vulnerable windows** — Needs 44.

  In `ArenaBossPair.AllowPhase`, `BossBehaviour.Tick/Summon` and `ArenaFlow` replace Duneclaw-only checks with owner-aware preflight of phase claims and untargetable windows. Preserve actual thresholds, queued crossings, attacks already shown, native add retirement and survivor state. Include flight and burrow intents. No blanket immunity while waiting.

  **Pass** No overlapping invulnerability or brood across a reserved route. Queued thresholds drain once in order, even after heavy damage. Missing room waits safely. Same-tick deaths, delayed removals and rental repairs neither clear the other owner nor lock progress.

  **Check** E `WarningCannotBeStolenByAThresholdOrLostRental`, shared boss phase/ownership tests and a synthetic 50% versus 66/33% overlap. P one reference double crossing with adds. This exercises the simulation and deferred release boundary.

**Scope for 46–53.** Bind only the named existing `Core/Ai/*Behaviour` move hooks to 44–45, with matching `ArenaFlowTests.Pair` and native fixture cases. Use a test-only partner and injected geometry. E for each specified hold/release and one unchanged solo timing case suffices for deterministic decisions. Add P where the card names an adapter or asynchronous view. Actual paired walking and V belong to 55–66. Keep production combinations disabled until then.

- [ ] **G3-46 · Coordinate Shardback's charge, fan and burst** — Needs 36, 45.

  Distinguish probe ownership, hit during travel, recovery on collision and miss. Track the last fan lane and actual charge stop. Start the handoff clock at impact, including early stops.

  **Pass/check** E hold a competing major through travel and delayed fan, free it after impact plus recovery. A 1.2 s tell allows only 2.79 m of walking against a 5.5 m burst. Deny a near-centre commitment until a real exit exists. P one late `ShardbackProbeAdapter` stop tests callback timing.

- [ ] **G3-47 · Coordinate Warlord's charge and combo** — Needs 37, 45.

  Include charge, sweep, lob and guard entry. Track lane stops through `RunSession` and distinguish a genuine daze from an ordinary recovery. Hold new commitments while an open route depends on a pending impact.

  **Pass/check** E hold and release across shield break, miss, lob landing and guards, then retire the source mid-request. P one stone collision checks that the actual stop and exposed window drive arbitration.

- [ ] **G3-48 · Coordinate Mother Pitcher's area attacks** — Needs 35, 45.

  Track barrage landing times, spray and pod claims through the last active projectile. Check the path to shielding buds while a partner waits. Do not extend damage reduction.

  **Pass/check** E overlap the final lob with a proposed landing and remove the source mid-flight. No release into the delayed hit, phantom locks or removed partner shots. This tests ownership beyond cast completion.

- [ ] **G3-49 · Coordinate Hierophant's seals and fire** — Needs 38, 45.

  Reserve both seals and fire sectors separately from healing. Preserve the route to the priest through ward replacement. Do not delay a vulnerable interval to manufacture an exit.

  **Pass/check** E block an overlapping commitment through the second seal, interrupt the priest and remove the boss. The path reopens only after the remaining threat and gap. This tests multi-part attacks independently of the heal.

- [ ] **G3-50 · Coordinate Thornheart's moving boundary** — Needs 39, 45.

  Supply current and future safe radius, root segments, pod births and slam to the exit test. Check the final walk inside the ring at the time of each partner impact. No shortening the closing phase.

  **Pass/check** E replay a route legal now and closed at impact, then a legal alternate beside a root. Reject the first, allow the second, clear constraints on death. This isolates time-dependent geometry.

- [ ] **G3-51 · Coordinate Colossus sectors and ray** — Needs 40, 45.

  Reserve stomp, forward and reverse sweep sectors and ray to their actual end. Preserve plate flanks, return interval and repair.

  **Pass/check** E place the only escape behind the return sector, then open a second lane. The next warning waits through the last relevant impact and safety gap. Include phase interruption and survivor. This checks multi-segment ownership.

- [ ] **G3-52 · Coordinate Gravemaw's underground cycle** — Needs 41, 45.

  Before burrow, double eruption, tremor and spit, account for the partner's targetability, predicted throw destination, in-flight shots, ruins, cracks and reachable surfaced window. Keep chained eruption warnings intact.

  **Pass/check** E at 50%, delay a colliding beat and test near/far tremor starts. A 9 m ring at 7 m/s with 0.8 s warning allows roughly 5.5 m of walking by maximum radius. Require the remaining distance to fit and the whole path to clear. P one throw against real ruins verifies the motor endpoint.

- [ ] **G3-53 · Coordinate Matriarch's triggered dive** — Needs 42, 45.

  Reserve shove/pounce, flight entry, feathers and last-vulture dive. If the trigger arrives during another commitment, latch one pending request before telegraph and release it at the first safe opportunity. Ensure the partner remains vulnerable while flight waits.

  **Pass/check** E kill both vultures across a pending and then active major, with and without partner death. One dive eventually starts with its full tell or is retired on owner death. This probes an asynchronous trigger independent of AI choice.

- [ ] **G3-54 · Prepare a reusable pair probe** — Needs 45.

  Generalize test-only `Tests/PlayMode/ArenaOpeningTests.Pair`, `Tests/Game/Arena/ArenaFlowTests.Pair` and sheltered setup. Parameterize pair ID, hero, assignment, first target, seed and movement lock. Replace hard-coded two-boss telemetry with per-owner facts and actual warning geometry. Add a preflight per row, deterministic fixture selection and minimal evidence output. No production test switch.

  **Pass** Enumerate 12 unique keys per row, including centre mirrors. Reject duplicate, wrong boss, changed target order, movement use, unknown cue, forced combat assistance and missing observations. Save/reuse a supported acknowledged opening for each setup. Separate diagnostic failures from compatibility failures.

  **Check** E enumerate the 144 potential keys and reject a malformed trace. P one reference case to validate controls and evidence. Count it toward 55 if identical. The harness requires one live proof before expensive runs.

## Phase G

### Pair admission

This protocol is part of **each** card 55–66. Use the [approved list](Arena-Boss-Pair-Review.md#what-to-test-first) in row order, reference first, then 2–5, 6–10 and stress cases 11–12. Complete only the requested row. Reuse the static review of 45. Each needs both solos and applicable move hooks verified. A failed earlier row holds later rows only for a shared fault.

**Scope and files per row.** Use `ArenaBossRules` admission record, `Data/Modes/Arena.asset` pair row, 54's fixture and one indexed record under `Docs/plan/Arena-G3/`. Use listed AI/layout contacts from the respective solo and hook cards. Fix only pair-specific placement or coordination inside approved mechanics. Reopen shared defects at their source. Do not redesign a boss, suppress a native add, weaken the checks or enable an unverified combination.

1. **E screen first.** Verify actual solo evidence, both legal layouts, warning arcs, attack access at each phase, native adds and pending/transitional claims. The numbers below are [slot estimates](Arena-Boss-Pair-Review.md#how-to-read-the-slot-estimates), including the bosses. Measure peaks. Confirm spare registry capacity, ≤18 combined bodies, ≤32 shots, warning and effect pools, 80 threat, no outside support/Hazard, 70% each, no pair damage bonus. Stress the capped cooldown, collisions, thresholds, simultaneous deaths, interrupted first credit and survivor cleanup with controlled cases. Reuse 45 and shared journal proof when identical.
2. **P/V only after the screen.** Run each viable pair once through the [Unity protocol](Arena-Boss-Pair-Review.md#proposed-unity-checks) on a pinned relevant build. **Ranger, Beastmaster, Dervish × A dies first/B dies first × A-left/B-left = 12**. Mirror the partner for mandatory centre. Use W20 or the first legal wave, isolated acknowledged starts, empty Relics and [reference controls](Arena-AR28-29-Verification.md) at level 30 with 29 points banked. Hold the movement skill unavailable throughout. Real movement, attacks, pets and focus, no supplied damage, HP, teleport, paid advantage or special build requirement during the fight. Setup assistance ends before combat. If a valid case fails, preserve the trace and diagnose. Never select only winning attempts.
3. **Pass per row.** Require 12 witnessed clears with intended kill order and assignments, fair walks and separately checked controlled edges. Inspect muted phone-size footage for both layouts, bars, warning/impact alignment, lingering effects, available targets and escape. Record build/settings, seed, hero, order, pads, timers, first kill, clear time, damage taken, time neither vulnerable, minimum major impact-to-next-commitment, peaks and retirement. While both live require ≥1.25 s, no double dodge, blocked exit, forced damage, simultaneous immunity or endless wait. Verify both kills, one clear, one capped 15% heal, 6 s rest and one settlement without duplicate credit. Death, first kill and resume alone grant no heal.
4. **Disposition.** Enable a passing row at W20, weight 1, check a legal draw and saved reversal without another grid. Reject on demonstrated incompatibility, record the exact reason and failing case, keep it out of new draws and E verify safe solo fallback. If the reference fails, quarantine new selection and resolve safety for existing accepted openings without rerolling. A safety failure blocks readiness. Reuse passing cells only when their timing, geometry, controls and configuration remain valid. Re-run affected cells after changes. Up to **144** cases including the 12 reference rechecks. Keep levelled Marksman and Dervish comparisons separate.

- [ ] **G3-55 · 01 Old Croaker + Duneclaw** — Needs 01, 54. Estimate 5.

  Recheck both slab placements, all three Scorplings, chained corner hops and the survivor's locked jump. **Pass/check** Apply the protocol with the 2.15 s landing trace, separate handoff clock and broken-slab pin. Compare both orders with G2 because travel changed. Previous victories cannot close this row.

- [ ] **G3-56 · 02 Old Croaker + Shardback** — Needs 46, 54. Estimate 4.

  Alternate targeted hop and directional charge. **Pass/check** Apply the protocol beside an intact and broken pillar. Require a walk past the 6 m ring and an exit from the later burst. Record delayed near-centre locks because burst radius exceeds reaction travel.

- [ ] **G3-57 · 03 Old Croaker + Mossguard Warlord** — Needs 47, 54. Estimate 4.

  Bait the shield-breaking charge into a stone while preserving Croaker's route. **Pass/check** Apply the protocol with both guards during a hop. Require access to the exposed flank and a walk out of the faster post-break combo. Guards must not fill that lane.

- [ ] **G3-58 · 04 Duneclaw + Sundial Colossus** — Needs 51, 54. Estimate 7.

  Bait a slab hit and flank a plate. **Pass/check** Apply the protocol at the return sweep. Verify the cross-back route before the next slam with Jackals and Scorplings, and preserve the full pin. The reverse pass is the limiting impact.

- [ ] **G3-59 · 05 Shardback + Hierophant** — Needs 46, 49, 54. Estimate 6.

  Use pillar recovery to interrupt the priest. **Pass/check** Apply the protocol on collision and miss. Require a fan exit beside active seals, interruptible heal and reachable ward source. A missed charge must leave another route.

- [ ] **G3-60 · 06 Old Croaker + Mother Pitcher** — Needs 48, 54. Estimate 11.

  Switch between buds and landing escape. **Pass/check** Apply the protocol through the stone gaps with frogs, pending pods and late barrage shots. Verify bud access and no unavoidable lob on the ring exit. Measure the overlap of old and new groups.

- [ ] **G3-61 · 07 Duneclaw + Mossguard Warlord** — Needs 47, 54. Estimate 7.

  Combine non-blocking slabs and charge stones. **Pass/check** Apply the protocol for both baits. Require distinguishable impact targets, clear stone sight lines and a walk between guards and Scorplings. Breaking a slab cannot count as a charge stop.

- [ ] **G3-62 · 08 Duneclaw + Hierophant** — Needs 49, 54. Estimate 7.

  Use a pinned slam to reach the priest. **Pass/check** Apply the protocol with a seal at the sweep edge, renewed escorts and both slab states. Keep an exit and an interrupt route. Deny a commitment if the seal would close the last lane.

- [ ] **G3-63 · 09 Shardback + Carrion Matriarch** — Needs 46, 53–54. Estimate 6.

  Force the final vulture kill during charge travel. **Pass/check** Apply the protocol through pillar collision and miss. Require one safely deferred, fully warned dive after impact and accessible brood in recovery. A stale probe cannot retrigger it.

- [ ] **G3-64 · 10 Sundial Colossus + Carrion Matriarch** — Needs 51, 53–54. Estimate 6.

  Switch between flanking plates and clearing brood on bare floor. **Pass/check** Apply the protocol with feather rain across the reverse sweep and dive near a ray. Require a walk through the last damaging sector and a live target throughout flight.

- [ ] **G3-65 · 11 Old Croaker + Thornheart** — Needs 50, 54. Estimate 11.

  Centre Thornheart and mirror Croaker's start. **Pass/check** Apply the protocol while the boundary closes, with Rootlings and a 6 m ring near the edge. Require an exit still inside the future boundary and a route to pods. Reject a walk that depends on crossing active roots.

- [ ] **G3-66 · 12 Sundial Colossus + Gravemaw** — Needs 51–52, 54. Estimate 8.

  Fit the four ruins and preserve plate access during burrow. **Pass/check** Apply the protocol at Gravemaw's 50% crossing, both predicted eruptions, throw, 9 m tremor and return sectors. Require sufficient starting distance before lock and melee access during surfacing. No simultaneous untargetability.

## Phase H

### Balance method

Use [AR38–40 reproduction](Arena-AR38-40-Verification.md#reproduction), [measurements](Arena-AR38-40-Verification.md#measurement-design) and [scorecard](Arena-Implementation.md#playtest-scorecard). Reuse `ArenaPilot.cs`, `ArenaFlowTests.Balance.cs`, `ArenaBalancePlayTests.cs`, `after.csv.gz`, `switch.csv` and `earnings.csv` under `Docs/plan/Arena-AR38-40/`. Keep old evidence immutable. Filter a measurement copy by seed, build and window before running. Extend it only for missing counters or new threats. Keep disposable probes out of production and temporary metadata out of commits. Use a protected local setup under the session contract.

- **B short comparison** starts with seeds 1 and 7 on the named paths and only the affected waves. Reuse earlier prefixes and recorded controls where comparable. Normal skill purchases, empty Relics, same policy, seed, steps and settings except the tested change. Keep death before the window in the denominator. Match encounter IDs, objectives and starting state when comparing a mechanic. If selection changed, separate like-for-like fixtures from population changes. Mark assisted setups and 160 s diagnostic timeouts separately. No production timer or forced clear.
- Log achieved depth, wave composition, repeats, HP and damage taken, time from release to first meaningful attack/heal, share dying before acting, one-hit kills and hits to defeat Frog/Scorpion, support windows, clear time, time invulnerable, idle waits, inputs, interventions and deaths. Record a skipped action explicitly. Inspect outliers with the same seed and earlier alternate walks, then real physics for suspected forced hits. Flat-floor models cannot prove cover, collisions, perception or device performance.
- **Trial review flags** from AR38–40 include 3–5 basic hits, completed-build p90 under 75/100/130 s for regular/solo/pair and a path median reach >20% above peers. Flag repeated timeouts, unavoidable damage, healing loops, high attrition before cap or passive parity over three blocks. Treat safety violations as blockers. Timing misses require evidence and a recommendation. First tune trial probabilities, quotas, eligibility and tail increments one at a time. Compare the affected seed before/after, restore a rejected trial, retain the approved starting values in the record and flag any proposed design change for the owner.
- **Sequence** 11 isolates regular growth, 24 measures modifier combinations, 34 measures boss growth, 43 measures the roster, 55–66 isolate pairs. Freeze the reviewed settings for 67–71. Reopen only affected evidence if the candidate changes. Use 72 to connect exceptions to decisions. Do not repeat rejected Slinger trials or charge a second matrix to the review.

- [ ] **G3-67 · Verify integrated selection and replay** — Needs 24, 43, 55–66 dispositions.

  Run the updated `Tests/Game/Arena/ArenaMixTests.FullDrawAndResume` assertions and use `ArenaDiskTests`, `ArenaReloadTests` and `ArenaOpeningTests.PairInterruption`. Compare fresh draws, reversed catalog and restored successors with the final enabled set. Include old recipes plus modifier, new solo, interrupted pair and rest transitions. No new economy.

  **Pass** Same selections and cursors after Resume. All enabled entries reachable, no illegal repeats or unsafe reservations. Zero dead ends, review fallback ≥1% and observed pair frequency against 40% of eligible slots only. Check last representable waves, independent Continue, W20 totals, death precedence, Retry and single settlement.

  **Check** E one integrated 0–999 × W1–100 sweep plus existing exceptional-seed/high-depth cases, justified by changed histories, gates and quotas. E focused legacy and changed-field disk cases. P one sheltered mixed transition and reversed first-credit interruption on a new pair. Reuse 08 and 55–66 for unchanged paths.

- [ ] **G3-68 · Verify mobile headroom and cleanup** — Needs 67.

  Use `ArenaFlowTests.Continuous/Presentation`, `ArenaRenderingTests`, matching `ArenaOpeningTests` crowd cases and [AR36](Arena-AR36-Verification.md#capacity-and-saturation) / [AR37](Arena-AR37-Verification.md#results) probes. Measure peaks for modifier icons, active warnings, fading crowd, highest native claims and longest overlapping pair effects. Low Packleader already reached 48 draws and 96,746 triangles in the screen capture.

  **Pass** Zero warmed simulation allocations, bounded pools, identical outcomes across tiers, no growing live count through repeated retirement and Retry. Low <50 draws and <100k triangles, Mid/High <100 draws and <300k. Preserve the 30/60 FPS and Low <1 ms Core hardware goals as pending device evidence. No silent cue loss or simulated device claims.

  **Check** E `AllocationAssert.None` across changed draw/spawn/hit/cleanup and one tier replay. P/V targeted peaks on Packleader and the heaviest changed layout under forced policies. Expand only if profiling identifies another affected peak or leak. Reuse unchanged soak evidence, record device gaps.

- [ ] **G3-69 · Run the integrated seven-build balance review** — Needs 67–68.

  Use the balance method on **Marksman, Skirmisher, Echo Archer, Packleader, Axe Master, Soul Bond and Bladedancer**. Run normal purchases, seeds 0–11 per path through death or W35. Use existing equivalent completed-build observations or add matched controlled late windows for paths that miss content. Include levelled Marksman and Bladedancer against representative quick, slow and most constrained pairs. Keep grid evidence separate.

  **Pass** Report per-path sample sizes, matched and all-start medians, p90, ranges and censored attempts. Compare early Marksman kills, Ranger firing windows, Dervish damage/long survival, all three Beastmaster paths after W10, first enemy actions, W15/20/25/30+ decisions, vulnerable time and variety. Reassess repetition with modifiers and bosses in place. Trace each safety issue or pressure flag to evidence. Compare directional firing, movement and Hazard decisions in the intervening regular waves against the baseline.

  **Check** B one shared 84-start comparison with targeted late samples, using E production simulation and P only where geometry or controller assumptions need confirmation. Reuse 67 for composition and 55–66 for walks. The complete roster is necessary here to detect displaced difficulty.

- [ ] **G3-70 · Revisit passive record strategies** — Needs 69.

  Reuse 69 controls and [earned-build switching](Arena-AR38-40-Verification.md#switching-after-normal-purchases). Prioritize Packleader seeds 1 and 7 and Marksman 1, 6, 7, 10, 11. Buy normally through W12. From W13 compare priority, cautious stop-and-fire and uninterrupted 12/15 m circles, with carried wounds and no assistance. Include early failures.

  **Pass** Compare reach, damage, ordinary attacks, time, clears and base/min over three consecutive blocks where reached. Report insufficient overlap. Explicitly revisit Packleader's prior W23.5 orbit versus W14.5 priority and W19.5 cautious medians, including the single eligible Unity seed. Retain the risk if unresolved. Never compensate via hero changes.

  **Check** B only changed strategy arms and matched seeds. P repeat the strongest eligible contrast on the 3D Arena floor in Unity, expanding if the discrepancy persists. This tests where the old flat model disagreed with Unity.

- [ ] **G3-71 · Compare pacing, recovery and earnings** — Needs 69–70.

  Reuse 69–70 timelines, `ArenaRewards` and `ArenaBalancePlayTests`. Compute 5/10/15 stops and a record chase from shared prefixes. Keep the existing clear rates 5/6/8/9/10/10 and boss rates 25/30/35/40/45/50. Separate optional bonus, assisted starts and accelerated clocks. No price or payout changes.

  **Pass** Reconcile each receipt. Compare path availability/confirmation, W5, W10 entry, W12 cap, tree, Retry, short exits, health before/after healing and failed starts. Retain faster-opening exceptions against 150–210/210–300/420–540/480–600 s targets. Review W5/W10 survivor HP outside 30–75%, repeated full exits and <20% paths. Compute total base / total minutes, paired seed uncertainty, ≥10% gain 5→10 and no drop 10→15 as review targets. Report novice and Beastmaster downside separately.

  **Check** B recompute from matched traces including failures, restarts and tree time. P time a representative real-time stop through public Retry and verify disk. Add a timing or weak/novice control only if affected pacing lacks a valid comparison. Never divide by accelerated wall time. This isolates rate risk without repeating the seven builds.

- [ ] **G3-72 · Assemble the technical review and owner route** — Needs 67–71.

  Consolidate evidence in `Docs/plan/Arena-G3/` and link it here. Reconcile all six decisions, ten solo IDs, eight modifiers, twelve pair dispositions, actual grid counts, seven paths, settings revision, first-action and pressure comparisons, fallback/Resume, open risks and remaining device checks. Give a retain/revise recommendation for each measured exception. No implicit approval.

  **Pass** Every claim links to current evidence or states an unresolved gap. Provide the [owner protocol](Arena-AR38-40-Verification.md#owner-protocol-for-g3) with both landscapes, fresh and experienced players separated, empty slots, target ≥10 starts per hero and ≥5 late encounters per path. Cover early objective/direction recognition (8/10 unaided), all stops, recovery, repetition, deliberate play versus circling, shield flank, Hazard under fire, both pair orders and avoidable cause in ≥8/10 late losses. Include seed, build, cue, position and intended exit for reports. Only the owner assesses feel and approves G3.

  **Check** D verify task/evidence links, result totals, settings and exceptions against 67–71. Reopen a missing technical check at its owning task. No blanket rerun. Keep AR38–40 engineering acceptance open pending separate resolution and leave AR41–42 untouched.

## Coverage and holds

| Owner feedback | Delivery and risk to retain |
|---|---|
| 1 · Early Croaker landing | 01, 28, 44, 55. Clip travel, impact and inter-major clocks are distinct. |
| 2 · Repetition | 12–24, 32–43, 55–69. Measure variety with identical objectives and weights. |
| 3 · Regular difficulty | 05–24, 68–70. Elite inversion, layered haste, deaths before acting, support loops, execute, delayed kills, overheal and crowd legibility. |
| 4 · Boss difficulty | 25–29, 34–45, 69. Fixed versus contact damage, cooldown eligibility, hidden vulnerability and paired HP. |
| 5 · Boss variety | 25–67. Actual reservations, temporary cover, independent bags, saved appointments, layout-specific escape and individual release. |
| 6 · Disappearing survivors | 02–04, 13, 23, 67–68. Original wave unknown and no confirmed reproduction. Distinguish objective success, real kills and rewardless cleanup. |
| Cross-cutting | 05–08, 11, 24, 34, 43, 67–72. Inspector settings, legacy compatibility, mobile limits, incremental balance and open AR38–40 findings. |

**Preserve throughout** Free unlimited entry and unlocks, fixed floor, camera, controls, 17 regular enemies, objective schedule, XP curve, level 30 and 29 points, original trees, HP carry, skill continuity, legitimate kill effects, rests, healing, records, settlement, economy and independent Campaign behaviour. Keep shared enemy content unchanged. No packages, ProjectSettings or hosted CI.

**Outside this plan** Special waves, fixed objective quotas per block, new late boss abilities including Croaker's radial volley, pairs 13–45, Apex and Buried King in Arena, Beastmaster improvements or any other hero tuning, Fast Start, Relics, prices, live monetization and cloud work. Physical Android performance, touch, thermals, memory, lifecycle and storage certification remain deferred until devices are available and required before production. No AR41–42 or G4 work.

## Individual session prompt

Replace `NN` with one requested ID. The first is `01`.

```text
Continue Soulvail Arena on main. Execute G3-NN only from Docs/plan/Arena-G3-Improvements.md.
Communicate with me in Persian. Write documentation and evidence in English.
Read CLAUDE.md and AGENTS.md first. Check git status and git log --oneline -5.
Confirm the requested card is open and its dependencies are satisfied. Use its phase
contract, applicable settings, replay/combat rules and relevant section of
Docs/plan/Arena-G3-Decisions.md. Inspect current callers and reuse valid evidence.
Preserve unrelated work, real saves, Campaign behaviour, shared content and hero balance.
Keep approved mechanics and initial values separate from engineering trials.
Implement only this card. Follow its minimum checks and Docs/Workflow.md sections 2–3.
Use focused tests in Unity where required, inspect visible changes and record actual
filters, fresh result counts, failures, limitations, seed/settings and evidence.
If a required check is blocked, leave the card open and identify the gap.
For a verified task update only its checkbox, evidence and progress counters.
Commit only this task on main, push to origin/main and verify the remote hash.
If origin advances, rebase safely and repeat affected checks. Never force-push.
Report the outcome, checks, risks, next eligible ID and commit in Persian.
Do not close AR38–40, approve G3, begin AR41–42 or continue to another card.
```
