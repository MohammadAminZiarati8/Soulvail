# G3-21 · Enraged

1 January 2027 · Windows · Unity 6000.3.23f1 · main at `fb7277277ac880f5e4aea65ca6f89ab1a5a907ff` with the changes for this card. Phase A 4/4 and B 7/7 were complete. G3-14 through G3-20 were present in order at 5e61965b, 58823da2, 2ea472d5, 1a9d507b, d0241f3c, 6900b52f and fb727727. G3-21 was open with its G3-14 prerequisite met.

* [Combat measurements A–F, positions, ordering, timers, movement and attack delivery](Mechanics.md)
* [Muted camera review, resource measurements and capacity](Camera.md) · [timed observations](Timing.txt)
* [Actual Unity filters, run times, failures and case names](Filters.txt)

## Assignment and authority

The existing ModeDefinition and Inspector validate ArenaBalance. Both [Arena.asset](../../../../Assets/_Project/Data/Modes/Arena.asset) and [Initial](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) switched on the existing modifier.enraged entry after the controlled Core and camera checks. The production set is Armored, Haste, Shielded, Regeneration, Berserker, Commander and Enraged. Explosive stays disabled. No changes to the selector, schema, roster, growth, other effects or content weights.

Direct assignment starts at W21, weight 1, Offense, one copy, 100 target weight each for enemy.frog and enemy.scorpion. Only unmodified non-Elite Required regular arrivals can receive it. Unmarked Hunt escorts can qualify. Marked targets, split families, native summons, bosses and their support, Bullfrog, other specialists, healers, ranged units, Glassback, Mossguard and every other ID are outside that direct pool. The standard frozen payload gives +10% outgoing damage and +5% movement per nearby death, five maximum, shared eight seconds, inclusive eight metres in XZ. The logical life owns its stack count and gain stamp. A living current body supplies position, movement and presentation identity.

**Reading of “ally death”.** Count a genuine death of another appointed non-summoned enemy in this wave, independently of XP, damage owner or direct roll eligibility. Regular, Elite, marked and unmarked, modified, melee, ranged, healer, guarded, reflecting, hidden, airborne and controlled actors all use that same test. Immunity, phase changes, reflection, armor break, shield loss and pending lethal alone supply no death. A boss or appointed boss escort would follow the same death rule in isolation. There is no legal direct source in a boss wave. The real Brood and its finite authored Scorplings have distinct appointments. Both parent and finite child qualify. A native summon with the same model or a parent ID lacks this authority. Player, pets, friendly minions, warning slots, unborn reserves, missing bodies, unbound rentals, already consumed deaths, stale IDs, cleanup and retired survivors cannot supply gains. There is no kill credit, area damage or death trigger from the flames.

## Production draws

The existing ordinal chance bands remain 0%/0 through W10, 10%/1 through W15, 15%/2 through W20, 20%/2 through W25 and 25%/3 thereafter. No W20 Enraged. One chance per eligible ordinal, stable ordering, no replacement roll for an empty pool. On W21 ordinal one with Armored and Enraged enabled for Scorpion, seeds 422, 996, 2 and 114 gave tickets 0, 299, 300 and 399. First two Armored, last two Enraged.

All 128 subsets of seven gates were compared with an all-disabled composer, seeds 1, 7, 18, 38, 306, 2, 3, 4, 34, 52 and 269, W1–26. All 36,608 pairs agreed on arrivals including their order and roles, objective, cost, cap, growth and random state. Each mask exercised precisely its enabled set across the sample. Existing mix tests cover empty pools, quota boundaries and ordinal rolls. One direct effect per body, one sustain, no Regeneration with healer, one offense and none on Hazard. No pairing Enraged with Berserker, Commander or Blast. The isolated dormant Blast selection test retains the two-copy allowance and displacement exclusion. No Blast gameplay was added.

These are unedited draws with all seven production gates. Numbers are arrival ordinals. Horde rows provide late multi-kill opportunities.

| Seed | Wave | Card | Assignments | Healer |
|---:|---:|---|---|---|
| 5 | 21 | Normal | 1 Shielded Scorpion, 18 Enraged Scorpion | yes |
| 7 | 21 | Ambush | 4 Haste Jackal, 19 Enraged Frog | yes |
| 8 | 27 | Horde | 4 Regeneration Bullfrog, 12 Enraged Frog | no |
| 1 | 28 | Horde | 1 Armored Scorpion, 7 Enraged Scorpion, 14 Haste Scorpion | no |
| 1 | 31 | Normal | 5 Enraged Scorpion, 20 Haste Frog, 22 Armored Bullfrog | yes |
| 3 | 31 | Normal | 1 Enraged Scorpion, 5 Haste Pitcher, 14 Shielded Frog | yes |

## Compatibility matrix

The rows marked isolated use real combat with appointments outside the production roll constraints. No illegal overlap is needed for a normal playthrough.

| Ability or system | Observation |
|---|---|
| Armored | Incoming reduction and permanent break retained. Break supplied zero. A later hero lethal supplied one. |
| Haste | Independent direct movement on another body, capped normally. A poisoned Haste victim counted once. The Haste Jackal refreshed five on camera. |
| Shielded | Granted shield absorbed damage. Shatter supplied zero. A subsequent pet lethal counted once. |
| Regeneration | Delay, rate and lifetime budget retained. 50 → 55 HP after 3 s supplied zero. True execution counted once. |
| Berserker, isolated | Existing 30% threshold, three-second protection and first lethal owner retained. No stack on pending pet lethal or repeated piercing. At t=8 the old stack expired first. The actual pet-owned death supplied one due at 16 at 8 m, none at 8.001. Retiring before resolution supplied nothing. |
| Commander, isolated | Enter, overlap and handoff supplied exactly one +25%/+15% term. At 0/1/3/5 counts damage was 12.5/13.5/15.5/17.5, movement 5.75/6/6.5/6.5 m/s (7 before cap at five). Moving out at five left 15 and 6.25. Expiration under cover left 12.5 and 5.75. The nearby Commander then died, removing coverage and adding one stack for 11 and 5.25. The far death added none. |
| Second Enraged, isolated | Independent clocks, weights and range checks per source. A surviving neighbour can count a dead source once. Shared victims never transfer the other source’s timer. |
| Native haste and control | Speed equals base × min(1.30, wave × (1 + direct + one Commander + native haste)), then slows. At five with Commander and native haste, 20% beat 10% slow for 5.2 m/s, back to 6.5 after expiry. Haste alone maintained a cap when stacks expired. A real W26 Frog at two went 1.21 → 1.30 → 1.21 times base. Stun and root zeroed intent, hop resumed. Existing Elite resistance and knockback rules stand. |
| Melee, leap and projectiles | Frog and Scorpion contact snapshot at windup. Existing Bullfrog crouch and landing cases retained committed damage. Released attacks keep their damage through coverage loss, death and reuse. No direct Enraged roll for leap or ranged enemies. |
| Reflection, guard and mitigation | Existing Glassback reflection, player and pet mitigation, fixed attacks, guard piercing, shields, immunity, poison, execution and projectile arrival tests retained their damage and ownership. No incoming bonus. No aura hit, heal, cooldown or attack rate changes. |
| Elite and split | Elite Bullfrog counted once. In the actual W26 family, Brood ordinal 5 counted once and its first authored child at 8 m took the total to two. The child retained the original parent ID after rental reuse. A native summon supplied zero. |
| Campaign | No Arena runtime on this path. Depth, native behaviour, contact damage, movement, pet, projectile, reflection, boss adds, views and bars retain their existing paths. Campaign authoring, supported save versions and the sheltered checkpoint were included. |

## Cleanup matrix

| Edge | Observed outcome |
|---|---|
| Ordinary, maximum and same-step source death | Release removes direct movement, binding, stamp, count and cue. Late facts find no current source. A struck-down melee cannot deliver. |
| Missing body during stacks, repeated repair | No authority in the gap. Recover the same HP, count and deadline on a fresh ID. The second return after expiry was cold. No gain from disappearance, no time extension or stale release. |
| Reuse and registry clear | Same physical object as ordinary, Haste, new Enraged or summon had only its own speed and glyph. Old execution and callbacks had no effect. Clear removed bindings and cues. |
| Last required source | One final kill, one clear. Same-frame player death kept the kill and suppressed the clear. |
| Last marked Hunt ally | Both marked deaths can credit the source before the drain. Completion retires survivors with no death facts. The separate five-stack Hunt exit showed a clean ordinary rental while retired poses faded. |
| Survival | The timer retired an active Scorpion. No death award, no carried stack. The protected pending lethal comparison also retired without credit. |
| Recovery, rest and successor | No cue at recovery. The accepted rest plan carried through admission. New appointments start at zero. Successor write acknowledged before scene exit. |
| Menu, Skills, tree, suspension, durable save hold | Stable time, binding and presentation. No catch-up at resume, even one step before expiry. |
| Defeat, Finish, End | Active source cases ended with no live bodies or bindings after repeated End. Defeat preceded simultaneous success. |
| Retry and interrupted opening | Shared Retry and fault handling exercised in ArenaMenuTests. Independent Enraged restarts from the same accepted bytes were cold. No mid-fight timer is persisted. |
| Unload, disposal and repeated teardown | Five sheltered scene cycles, including exits with live stacks. Empty cue pool after returning to menu. Shared unload during recovery and double cleanup also exercised. |

## Persistence and parity

The new [Normal](Normal.json), [Shield](Shield.json), [Hunt](Hunt.json), [Survival](Survival.json) and [Custom](Custom.json) openings entered through LocalJsonSaveStore. Each was started twice, including after a gain, with all current draw switches closed and edited live settings. Frozen assignments, random cursors and zero initial stacks held. Custom Scorpion ignored 4.001 m, accepted 4 m, stopped at three, gave 1.21 × wave-scaled contact and 1.199 × base movement (1.10 wave × 1.09 direct), then expired after 2.5 seconds. This exercises all five saved values including 7% and 3%. The count drives the matching visual tier even when an authored limit is below five.

Legacy and current Arena disk cases cover zero assignments, original v1 checks, malformed v2 rejection, dormant payloads and the six previous modifiers. Existing accepted openings and historical draw configurations remain authoritative. Supported Campaign run versions remained independent. No JSON changes outside this evidence directory and no migration or mid-fight serialization.

The controlled legal W26 Hunt compared identical Core inputs with presentation absent and with Low, Mid and High frame targets and increasing cue reads. Traces included death order and location, attribution, source and victim bindings, over-cap refresh, missing-body return, movement, commitments, received HP changes, expiry, XP, enemies left, totals, rest, successor assignments and RNG. Presentation only reads gameplay. Camera loading, allocations and rendering were measured separately.

## Verification method

The project Editor was closed and the worktree unlocked. Used foreground checks of project status and a graphics-enabled Unity batch process per run with the repository runner’s time-manager restoration and a local filter adaptation. No headless graphics suppression. Focused EditMode coverage spans the changed shared death, timing, movement and attack callers plus authoring, assignments, snapshots, disk, settlement, view and pooling cases. PlayMode covers the real rental, camera, lifecycle, combat and menu callers. [Filters](Filters.txt) gives the expressions, UTC submission/start/end and the actual production-aligned test names. Runs overlap. Counts are total/passed/failed/inconclusive/skipped. Each XML was checked for freshness, matching case names and nonzero count.

### Corrections during development

* phone1 timed out waiting for a second repair in a crowded lane. The test clears escorts while the body is missing. phone2 stopped at compilation with CS8344 from iterating a span in an iterator. Replaced that walk with indexing. phone3 refused the stale lock left by the aborted launch. Confirmed no Editor for this project and exclusive access before moving the empty lock aside. Neither launch yielded test XML.
* phone4 waited on a movement signal specific to Haste. Replaced it with actual travel. phone5 passed. Further camera review led to the [silhouette and chase corrections](Camera.md).
* core1 sampled a recycled parent ID. Captured the original ID before death. core2 sampled a resting Frog and assumed a single dormant Blast. The mix test now distinguishes two isolated Blast copies from offense. core3 still sampled active haste. Fixed the timestep, verified expiry and waited for real hop intent. Controlled core4 passed 43/43 and cam4 passed 1/1 before production activation.
* production passed 889 of 890. CommanderNaturalHordeKeepsRecipientsAcrossTiers depends on the six-switch G3-20 distribution for seed 16. The seventh candidate legitimately changes the winner. The test now obtains the old accepted trio under those exact gates before replaying it on current code. All historical assertions remain. Current Commander and Enraged production draws are exercised separately.

### Save integrity

Used temporary stores for Core and disk comparisons and SaveShelter for live scene cases. Awaited the successor write before sheltered teardown. The test Campaign checkpoint also matched byte-for-byte after each controlled scene. Original slot SHA-256 values before work and after PlayMode were identical.

| Slot | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json | absent both times |

### Final results

| Scope | Total/passed/failed/inconclusive/skipped |
|---|---|
| Activated PlayMode p1 | 19/19/0/0/0 |
| EditMode e2, Commander and Enraged including all 128 masks | 102/102/0/0/0 |
| Distinct EditMode after replacing overlapping cases by latest result | 892/892/0/0/0 |
| Distinct PlayMode | 19/19/0/0/0 |

The e2 rerun included two further comparisons. Seed 1 reached W28 through the real director and recorder. With positions controlled at 8 m, the Armored pet kill and subsequent piercing source death gave the same two kills, XP, totals, remaining enemies, death order, owners and RNG with Enraged present, omitted or replayed under closed gates. Only the two accepted Enraged variants gained a stack. The second Hunt trace killed the source in the final group instead of retiring it. Ten kills with source death and nine with retirement, equal across presentation tiers within each scenario.

Unity import and compilation succeeded. The final batch Editor logs had no compiler errors or warnings, shader errors or unexpected exceptions. Licensing token and entitlement messages and a D3D12 info queue diagnostic did not block the runs. Retry cases deliberately simulate scene errors. No unavailable required checks. A local line-ending change during test authoring was normalized to LF. The repository dotnet format whitespace verification passed across the 16 C# files. Original save hashes also matched after e2.

## Limits

Phone layouts are simulated in the Editor. Close projections can move a pin laterally and a player crossing can dim nearby flames. G3-24 still needs to assess time at cap, late Horde kill chains, response windows and combined pressure with Haste and sustain across builds. G3-68 still needs device CPU and GPU cost, overdraw, UI rebuilds, memory and long-run thermal behaviour. The bounded geometry and zero warmed managed allocations in the selected loops do not establish device performance. No integrated balance sweep or device profiling here. G3-22 is next and awaits separate instruction. AR38–40 remains open, G3 approval stays with the owner and AR41–42 has not started.
