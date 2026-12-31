# G3-07 verification

31 December 2026 · main `f9b9a7d1` plus G3-07 · Unity 6000.3.23f1 · [Card](../../Arena-G3-Improvements.md#phase-b) · [Replay requirements](../../Arena-G3-Improvements.md#replay-contract)

## Capture boundary

[Freeze](../../../../Assets/_Project/Core/Director/ArenaWavePlan.cs) copies only the active arrival and bag slices. [ArenaPlan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) keeps the recipe, prices, XP, post-draw streams, signatures and required count. It checks the admission limits against the composer. The fixed floor and named terrain layout identify the encounter. Appointments retain their original ordinals and pad order. RecentBosses still encodes the last solo followed by the optional ordered pair. Independent spent lists use sorted IDs and unordered pair keys. The representation bounds are 40 arrivals, seven cards, two signatures, three history IDs, ten solo keys, twelve pair keys and at most 18 direct assignments. The supported boss identities remain Croaker, Duneclaw and their reference pair.

The optional selection is an input to capture only. The plan retains no balance graph, inputs, draw weights or scratch collections. It copies normalized regular factors, applicable caps, warnings, per-appointment bonuses and repeat IDs, paired timing and geometry, clear terms and the typed payload of each assigned effect. The in-memory fixtures supply explicit assignments. No effect is enabled or rolled. The live path uses the existing rules, neutral cycles and no modifiers. Rules 1 validation refuses an extended checkpoint before the writer could lose fields. The terminal has only its identity, outcome and earned totals, with the existing mode, hero and ownership checks.

## EditMode

No Editor instance or project lock. Ran the pinned batch Editor via Workflow §2. The first run checked existing construction, score progression and composer restoration. Expanded to cover the balance source, mode isolation, recorder through ArenaFlowTests, legacy composition, codec, reload and settlement. ArenaWavePlan and ArenaRecorder have no standalone fixtures. The full affected fixture filters include the partial files and the existing draw/restore sweep.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaSnapshotTests ArenaScoreTests ArenaComposerTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaSnapshotTests ArenaScoreTests ArenaBalanceTests ArenaComposerTests ArenaDiskTests ArenaSettlementTests ArenaMixTests ArenaFlowTests ArenaReloadTests ModeSpecTests
-testFilter (?:^|\.)ArenaSnapshotTests(?:[.(]|$)|(?:^|\.)ArenaScoreTests(?:[.(]|$)|(?:^|\.)ArenaBalanceTests(?:[.(]|$)|(?:^|\.)ArenaComposerTests(?:[.(]|$)|(?:^|\.)ArenaDiskTests(?:[.(]|$)|(?:^|\.)ArenaSettlementTests(?:[.(]|$)|(?:^|\.)ArenaMixTests(?:[.(]|$)|(?:^|\.)ArenaFlowTests(?:[.(]|$)|(?:^|\.)ArenaReloadTests(?:[.(]|$)|(?:^|\.)ModeSpecTests(?:[.(]|$)
```

| UTC submission → XML start | Scope | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| 13:27:38 → 13:28:17 | Initial three fixtures | 80 | 80 | 0 | 0 | 0 |
| 13:30:58 → 13:31:58 | Ten fixtures | 755 | 755 | 0 | 0 | 0 |
| 13:34:43 → 13:35:34 | Final ten fixtures | 756 | 756 | 0 | 0 | 0 |

Repeated the ten filters after checking admission limits, tightening history and transition validation, and adding the legacy array-order case. The final XML ended at 13:36:23 UTC. The Editor exited 0. No failing cases. Verified ArenaSnapshotTests 24, ArenaScoreTests 48, ArenaBalanceTests 46, ModeSpecTests 75, ArenaComposerTests 25, ArenaFlowTests 326, ArenaMixTests 13, ArenaDiskTests 76, ArenaReloadTests 2 and ArenaSettlementTests 121.

## Boundaries exercised

- [Snapshot cases](../../../../Assets/_Project/Tests/Core/Save/ArenaSnapshotTests.cs) mutate arrivals, bag, signatures, history, both spent inputs, assignment rows and source tuning after capture. Independent copies compare equal, including reversed pair keys and reordered sets. Writes through read-only views fail. Changing recipe order, selected effect, ordinal, Elite ceiling, movement cap, warning, rest or cycle membership breaks equality or succession. Unused effect values and selection weights do not affect replay. Checked all eight payload types, missing and repeated IDs, reversed duplicates, oversized sets, invalid groups, ineligible targets, NaN and boundary values.
- [Composer](../../../../Assets/_Project/Tests/Game/Arena/ArenaComposerTests.cs) seed 4 reused the same buffer through W15 support, W20 pair and W21. The W15 escorts retained the preceding regular factor 1.30 and original cursors. The pair retained two appointments, five claims and budget 80. Legacy W26 kept 1.35 HP and the 1.50 Elite ceiling. The supplied W26 balance resolved 1.75 HP, 1.25 damage, 1.10 movement, 1.30 movement cap and 2.40 Elite ceiling.
- [Score cases](../../../../Assets/_Project/Tests/Core/Run/ArenaScoreTests.cs) used seed label 17 and both appointment orders × both first kills. W19 base 221 became 261 on first credit. Replaying the opposite kill retained 261. Both kills in one pass and clear yielded 310. The solo control yielded 270. Journal retained the opening plan. Changed order, timers, pair HP, recovery, ring and terms failed comparison. Disabling the reference entries for future draws preserved the accepted values. A 7 s rest, 11% heal term and 5 HP actually recovered belonged to the W20 transition. W21 kept its own 2.5 s and zero heal. Admission reused that preview and removed the transition facts.
- Live recorder coverage includes PairedJournal, BoundReplayEverySuffixAndNextDraw, RepeatedRestReconstructionMatchesContinuousAdmission and MatchingFrozenAcknowledgementDoesNotWalkOrBoxTheCarry. The existing mix sweep restores W1–100 with seeds 0–999, −1, −505 and both integer extremes. Legacy cases include W6 seed 95, seeds 6, 17 and 19 for earlier remainders and prefixes, and seed 42 through the last representable wave.
- [Disk cases](../../../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) use disposable directories. Confirmed version/rules 1, no extended keys, independent decode equality, unchanged bytes on read and refusal of a lossy write. Campaign v8 and profile v6 remained independent. Terminal settlement paid 50 once with no boss catalog or opening build. Existing isolated replacement and reload scenarios included seeds −505, 708 and Campaign 50508. ArenaJson and persisted formats are unchanged.

Import and compilation succeeded. The Editor log contained no C# compiler diagnostics. Expected injected write failures and invalid, corrupt and unsupported temporary slots exercised recovery. Licensing logged token and entitlement lookup errors on startup. Fixed whitespace in a test initializer and repeated the format gate on the nine C# files, 0 formatted. Reviewed changed lines and local links and checked working and staged diffs for whitespace errors.

Before and after SHA-256 matched for `arena.json` (`631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708`) and `profile.json` (`8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`).

No migration, new gameplay, PlayMode or visual review. No selected checks outstanding. Next eligible card G3-08 awaits separate instruction. AR38–40 and G3 remain open. AR41–42 has not started.
