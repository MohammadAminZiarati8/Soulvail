# G3-12 · Assign modifiers once per accepted plan

31 December 2026 · main `f9fc273fdb9e497da6e7c89c87afbf9b38b8667d` plus G3-12 · Unity 6000.3.23f1 · [Card and scope](../../Arena-G3-Improvements.md#phase-c)

## Selection and ownership

[RecordDraw](../../../../Assets/_Project/Core/Director/ArenaComposer.cs) runs after the accepted orientation, roles, fingerprint, bag and post-draw capture. Retries, fallback checks, recipe validation on load and placement never call the selector. The [mix](../../../../Assets/_Project/Core/Director/ArenaComposer.Mix.cs) clears the active assignment count on every draw, exits for empty support or boss waves, then reads the last applicable [validated band](../../../../Assets/_Project/Core/Content/ArenaBalance.cs). A zero limit exits before hashing. No second progression table.

The composer sorts the enabled subset by ordinal string comparison of ContentId and boxes each typed payload once during setup. It reuses the 17-entry enemy scratch for at most eight cumulative weights and keeps assignments in bounded wave storage. For each unpromoted Required ordinal with a legal pool and remaining quota, use the following independent values.

- Wave key K is the 32 bits of `ModeSpec.Mix(wave, seed)`.
- Chance uses `Mix(ordinal, K ^ 0x4D4F4443)` (MODC), strictly below the configured fraction times 2³².
- On success, `Mix(ordinal, K ^ 0x4D4F4457) % total` (MODW) selects the first cumulative weight greater than the ticket. At most 80,000 units. No retry or guaranteed success. Changing candidates can change a ticket's range and later available quotas. It cannot change another ordinal's chance value.

[Wave storage](../../../../Assets/_Project/Core/Director/ArenaWavePlan.cs) carries the chosen ordinal, ID and typed values even in practice before capture. Freeze caches the immutable [ArenaPlan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) with only the used assignments. The existing v2/rules 2 codec, plan equality, successor checks and recorder already carry this data. No migration, runtime change, mid-fight state or draw settings on disk. [Spawn admission](../../../../Assets/_Project/Core/Director/ArenaSpawns.cs) copies the value into the planned slot. Finite children get fresh empty slots. No actor, damage or cue binding.

## Eligibility and quotas

Production Arena retains all 17 regular entries, the original settings and eight disabled gates. The validator still rejects enabling an unimplemented effect. [Test support](../../../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) replaces only the validated rules on a disposable mode copy using Editor test reflection. The production selector sees ordinary typed rules. No asset edits or production exceptions for tests.

[Controlled cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaMixTests.cs) force 100% chance to isolate filtering. Seed 1 reached each effect on ordinal 1 of every listed enemy at its first wave. IDs use the `modifier.` and `enemy.` prefixes.

| Modifier | First | Weight | Direct IDs | Restrictions |
|---|---:|---:|---|---|
| armored | 11 | 3 | frog, scorpion, bullfrog | Sustain |
| haste | 11 | 3 | frog, scorpion, pitcher, jackal | One copy by default |
| shielded | 11 | 2 | frog, scorpion, pitcher | Sustain |
| regeneration | 16 | 2 | bullfrog, scorpion | Sustain, half weight on Scorpion, no healer |
| berserker | 16 | 2 | frog, scorpion, bullfrog | Pressure, includes Unyielding |
| commander | 21 | 1 | frog, bullfrog | Pressure |
| enraged | 21 | 1 | frog, scorpion | Pressure |
| explosive | 16 | 2 | frog, scorpion | Up to two, no pressure or forced displacement |

- One direct assignment per ordinal. The whole schedule is scanned before rolling. Elites, marked targets, boss encounters including support, summons, Brood, Scorpling, Glassback, Mossguard, both healers and specialist IDs are excluded. Unmarked Hunt escorts qualify. Commander recipients are outside this calculation.
- Enforced the card's safety exclusions even for looser authoring. Lower configured limits still apply. One sustain and one pressure member at most. Hazard excludes pressure and Explosive. Tested both orders of Commander versus Explosive, two legal blasts across groups, lowering the blast limit to one and closing both groups. Jackal, Pitcher and Bullfrog at ordinals 1, 3 and 4 accepted Haste, Shielded and Commander together. At W27 seed 1, delaying Armored to W27 still gave it ticket 135 of 600 ahead of Haste. A test limit of two allowed two Haste copies, while the default allowed one.
- Later `shaman` and `jackal-priest` each blocked earlier Regeneration. Later `storm-caller` blocked earlier Explosive. This is a controlled recipe outside the current 17, using the existing tornado source of forced player drift. Hooktail and Crosswind are specialist variants without that drift.

| First wave | Chance / limit | Seed just below | Seed just above |
|---|---|---:|---:|
| 11 | 10% / 1 | 1221 | 1219 |
| 16 | 15% / 2 | 623 | 310 |
| 21 | 20% / 2 | 129 | 73 |
| 26 | 25% / 3 | 2701 | 925 |

Each threshold pair brackets the cut within 0.05 percentage points on ordinal 1. W10/15/20/25 retained the preceding band and actual boss slots had no assignments. Seed 306 W11 gained an eligible Pitcher at 2 with Shielded enabled. It missed, and Frog at 4 still passed. Empty pools stayed ordinary.

| Scorpion ordinal 1 | Tickets | Seeds | Result |
|---|---|---|---|
| W11, 800 units | 0 / 299 | 638 / 82 | Armored |
| | 300 / 599 | 360 / 141 | Haste |
| | 600 / 799 | 608 / 177 | Shielded |
| W16, 400 units | 299 | 371 | Haste |
| | 300 / 399 | 78 / 552 | Regeneration at 100 units against Haste's 300 |

## Composition controls

[Composer tests](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) compared production, eight simulated gates and reversed catalog, bands, modifier definitions and target arrays. Seeds 1 through W51 and 7, 38 and 306 through W26 gave 129 matched waves per configuration. Compared every accepted arrival including flags, roles, ordinals, groups, sectors, timing, price and XP weight. The actual XP allocator gave identical shares on each planned ordinal. Objective, cap, cost, budget, draw count, signatures, remaining cards, boss history and both cycles matched. The reversed draw produced identical assignments.

| Seed / wave | Objective | Cost / budget | XP weight sum / wave budget | Spawn after draw | Simulated gates only |
|---|---|---|---|---|---|
| 1 / 11 | Normal | 82 / 84 | 222 / 1237 | 6544412051784703543 | None |
| 7 / 11 | Hazard | 82 / 84 | 183 / 1237 | 1655174595414042213 | None |
| 306 / 11 | Hunt | 81 / 84 | 246 / 1237 | 14615178323131218 | 10 Armored |
| 7 / 16 | Horde | 113 / 116 | 382 / 0 | 8325415757184075217 | 12 Armored |
| 1 / 21 | Ambush | 147 / 148 | 438 / 0 | 2554575125214083247 | 5 Shielded, 14 Explosive |
| 306 / 26 | Horde | 171 / 172 | 628 / 0 | 11049051878643437336 | 6 Commander, 7 Armored, 9 Haste |
| 1 / 51 | Survival | 201 / 202 | 602 / 0 | 17350414088898840560 | 24 Armored, 28 Berserker |

Every production plan was empty of modifiers. The two W11 rows for seeds 1 and 7 and W51 seed 1 matched [G3-11 draws](../11/draws.csv) on objective, planned count (10, 8, 28), cost and Spawn. The unchanged growth-only measurements remain the comparison for G3-24. No combat measurements repeated.

All five captured words matched at every draw. At seed 1 W21 the other four were Offers 13436361897232357581, Affixes 16714190596649588892, Drops 13819437930674807577 and Misc 16057135760679676551. These remain unchanged through the W51 offline draw. Seed 456 passed AllocationAssert.None for warmed 100-wave draws both with simulated support and with production settings.

## Replay and rejection

- [Placement](../../../../Assets/_Project/Tests/Game/Arena/ArenaSpawnsTests.cs) used seed 1 W11 with forced Haste. A pet occupied ordinal 1's warning pad. The marker moved, the replacement warning completed and the admitted Scorpion retained 0.15 Haste. Repeated from the frozen opening with support disabled. Both kept the cursors, left ordinal 2 ordinary and cleared the lookup on cancellation.
- [Disk](../../../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) used seed 38 W26 Elite with the historical Ranger carry and a newly composed recipe. Forced 100% chance and narrowed two eligible lists. The ordered results were 2 Haste (0.12), 11 Armored (0.21, 0.50), 19 Commander (5 m, 0.25, 0.15). Production ArenaJson → temporary arena.json → LocalJsonSaveStore → composer restore preserved the exact parameters, snapshot equality and re-encoded JSON. Changed effects, first wave, weight, group limits and zero draw chance with every gate closed. Restore took zero draws. Scratch reuse left the old checkpoint intact. Changing just Haste to 0.13 broke equality.
- [Flow](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Growth.cs) read the genuine seed 38 v1 W26 with simulated support. No write on read and no assignment on Resume. The next W27 rest captured Haste at 1 and Armored at 5. The live opening reused the same plan. A separate reload of rest under production settings admitted both assignments with unchanged random state.
- Historical G2, clear terms, regular growth and current movement readers retained their accepted scales, movement policy, empty assignments and runtime identity. Included legacy bag sizes, ordered appointments, layouts, support, pair credit, rest facts, Campaign and profile isolation and existing recovery tests. No changes to Campaign v8, profile v6 or settlement.
- Missing, zero, duplicate, out-of-range and Elite ordinals, unsupported IDs, incomplete or unsafe effects, non-finite numbers, two sustain or pressure members and Regeneration alongside Shaman were refused. Protected reads, writes and clears retained bad bytes. The old synthetic positive Regeneration case combined a healer with Regeneration. It now proves rejection and uses seed 7 W16 Horde ordinal 1 for the legal payload round trip.

## Unity verification

No open Editor, project lock or connected MCP at entry. Ran the pinned Windows batch Editor per Workflow §2. All selected fixtures are EditMode, including the actual disk adapter and director warning tests. ArenaBalance and ArenaSnapshot cover the shared model and validation. ArenaSpawns covers slot lifetime. The six ArenaFlow cases cover recorder admission and earlier runtime identities. No scene, combat state, presentation or clock change required PlayMode or visual review.

Initial filter via `dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaDiskTests ArenaSnapshotTests`. For the combined runs a temporary copy of UnityChecks outside the repository replaced only its generated filter with this exact `-testFilter` to omit the 100,400-draw sweep and isolate the relevant Flow methods. Kept all seven fixture checks and the fresh XML guard.

```text
(?:^|\.)(?:ArenaMixTests\.(?!FullDrawAndResume)|ArenaFlowTests\.(?:OnlyTheUndrawnWaveGetsModifiersAndRestKeepsTheSameSelection|GrowthStartsAtTheFirstUndrawnWave)|(?:ArenaComposerTests|ArenaBalanceTests|ArenaSpawnsTests|ArenaSnapshotTests|ArenaDiskTests)\.)
```

| UTC submission → XML start | Total / passed / failed / inconclusive | Skipped | Notes |
|---|---|---:|---|
| 15:45:36 → 15:46:00 | 140 / 138 / 2 / 0 | 0 | Disk and snapshot |
| 15:48:46 → 15:49:17 | 294 / 293 / 1 / 0 | 0 | Combined, corrected the NaN expectation |
| 15:51:42 → 15:52:08 | 295 / 295 / 0 / 0 | 0 | Fixed the legal fixture and added switch and XP checks |
| 15:54:00 → 15:54:27 | **296 / 296 / 0 / 0** | **0** | Final, including delayed-gate order and edited Haste limit |

Final XML ended 15:55:01 UTC. The per-run results under `Logs/UnityChecks/e410a85670904fa0842f8e8bfee6fab4` and LocalLow TestResults.xml agreed. Verified ArenaMixTests 36, ArenaComposerTests 27, ArenaDiskTests 116, ArenaSpawnsTests 41, ArenaFlowTests 6, ArenaBalanceTests 46 and ArenaSnapshotTests 24. Checked the intended names including eight reachability cases, nine ticket endpoints, all eight payloads and the three-ordinal disk test. No selected checks unavailable.

Earlier compilation caught an uninitialized struct property and an incorrect test namespace. Corrected both. After the failed compiler exits, checked the process list and exclusive access before moving stale empty Unity locks aside. Two test names failed during iteration.

- `Soulvail.Tests.Game.Adapters.ArenaDiskTests.DormantAssignmentKeepsOnlyItsOwnPayload("regeneration")` failed twice. Seed −505 W16 contained a healer and the attempted W16–19 filter had no suitable result. Pinned seed 7 W16 instead.
- `Soulvail.Tests.Game.Adapters.ArenaDiskTests.SelectedOrdinalsSurviveDiskWithAllDrawGatesClosed` expected Invalid for NaN. The JSON reader returns Corrupt. Kept the protected-byte assertions for both outcomes.

Final import, compilation and batch Console review passed. Editor exit 0. No compiler diagnostics or game warnings or errors. Unity licensing reported access-token and entitlement lookup messages without blocking the run. Fixed switch indentation and passed `dotnet format whitespace --folder --verify-no-changes --include` on all 11 changed C# files. Reviewed the diff and local links, checked `git diff --check` and verified TimeManager matches main.

## Save integrity and remaining scope

All writes used isolated temporary directories. The two original files matched their pre-run SHA-256 values. No Campaign slot was present.

| File | Before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

Next eligible task **G3-13** owns transient state, rental identity, repair, genuine hits and deaths, clocks and cleanup. Those hooks, cues, actual effects and their combined pressure remain unverified. All eight effects stay disabled, 0/8 verified. AR38–40 and G3 remain open. No later card started.
