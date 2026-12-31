# G3-08 verification

31 December 2026 · main `b273f65fa3e264fdf9c6cac1c58264f38b858671` plus G3-08 · Unity 6000.3.23f1 · [Card](../../Arena-G3-Improvements.md#phase-b) · [Replay](../../Arena-G3-Improvements.md#replay-contract)

## Persistence boundary

[ArenaJson](../../../../Assets/_Project/Game/Adapters/ArenaJson.cs) accepts only schema/rules 1/1 and 2/2. The source version governs required fields and legacy transition constants. A private Resume preflight checks the G2 recipe, content, clocks, carry, totals and vitals before upgrading the envelope in memory. Prepared data probes the opening that binding would admit. Terminal recovery needs the existing mode, hero, ownership and price checks, with no encounter, tree, build or draw. A successful read alone leaves the original bytes intact. Normal durable replacement emits v2, including when a G2 preview opens or a first-kill journal is the first replacement.

The [plan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) records the consumer set separately from the settings. `arena.g2` preserves accepted legacy factors, including the late 1.35 regular HP factor and 1.50 Elite ceiling, empty modifiers and the corrected 1.25 + 0.90 s Croaker warning. `arena.g2-clear-terms` freezes resolved values for fresh draws. Only clear terms have a new live consumer. Regular and boss scaling, movement, attack timers, warnings, pair combat, selection and modifier mechanics remain at G2. Inactive numeric parameters survive reload. No weights, selection gates or balance tables enter the file.

The [composer](../../../../Assets/_Project/Core/Director/ArenaComposer.cs) checks the saved recipe separately from its frozen settings, with zero draws on restore. Scratch reuse releases the accepted plan at the next draw. Cycle tracking observes the existing choices without feeding them back into selection. Only a documented last solo and the ordered recent pair seed the two lists. A prior pair count alone supplies no IDs. The empty teaching prefix stays empty on disk. Its fixed fifth-wave Croaker supplies history when drawing beyond it. Canonical pair keys stay separate from ordered pads.

[Snapshot](../../../../Assets/_Project/Core/Save/ArenaSnapshot.cs) equality and successor checks cover the frozen settings, cycle membership and transition facts through the existing local store lease, predecessor comparison and staged-file checks. [Flow](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) applies the cleared wave's recovery before drawing. Resume restores the saved HP and rest clock. The build's restored maximum HP bounds the saved recovery using the applied fraction. W21's own terms cannot alter W20's payment, heal or rest.

## Fixtures

All JSON files in [Fixtures](Fixtures/) came from the unchanged G3-07 writer before production edits. A temporary EditMode method in ArenaFlowTests wrote disposable data to Logs and was removed. No player data entered the fixtures.

- [Prepared](Fixtures/prepared.json), [opening](Fixtures/opening.json) and [rest](Fixtures/rest.json) came from MarksmanRest with Ranger seed −505. The older clockless case removes the clock tuple and binds the fixture to its disposable profile.
- [Ordered W20](Fixtures/pair.json), [journal](Fixtures/journal.json), [boss rest](Fixtures/bossRest.json) and [terminal](Fixtures/terminal.json) came from Reach with seed 0, Duneclaw first. Finish and clear branch independently from the first kill. [W26 Elite](Fixtures/elite.json) came from Reach with seed 38.
- Separate reconstructed disk cases combine the pinned historical recipes in ArenaMixTests and ArenaComposerTests with a real G2 Ranger carry and consistent counters. These use the old field shape for the v1 read, then compare the same plan under v2. W6 seed 95 keeps both Mossguards, the 8 s pulse and Spawn 8868433325267175836. Seed 17 keeps the empty W6 prefix and reaches W7 with 40 prior kills. Seed 19 carries the six-card block and reaches W12 Hunt with Spawn 2576941917356560581. Seed 6 preserves zero or two remaining cards at a W20 pair before refill. Seeds 9 and 1 preserve lone W15 and W20 Croaker. Seed 42 checks the last representable boss and its two successors.

## Unity checks

The CLI listed no open Editor, no MCP tools were connected and the project had no lock. Used the pinned batch Editor via Workflow §2. Disk tests used per-case temporary directories. The PlayMode fixture uses SaveShelter before Boot and after Play.

The four required EditMode fixtures cover disk replacement, domain reload, legacy draws and settlement. Added plan and reward comparisons, composer and flow consumers, the settings model, launch preflight, Campaign migration, JSON store and profile controls. Ran the complete affected fixtures including partial files. PlayMode covers Boot, Resume, Continue and receipt ownership through scene and root changes. No full suite or visual check was needed.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaDiskTests ArenaReloadTests ArenaMixTests ArenaSettlementTests ArenaSnapshotTests ArenaScoreTests ArenaComposerTests ArenaFlowTests ArenaBalanceTests ArenaLaunchTests SaveMigrationTests LocalJsonSaveStoreTests PlayerProfileTests
-testFilter (?:^|\.)ArenaDiskTests(?:[.(]|$)|(?:^|\.)ArenaReloadTests(?:[.(]|$)|(?:^|\.)ArenaMixTests(?:[.(]|$)|(?:^|\.)ArenaSettlementTests(?:[.(]|$)|(?:^|\.)ArenaSnapshotTests(?:[.(]|$)|(?:^|\.)ArenaScoreTests(?:[.(]|$)|(?:^|\.)ArenaComposerTests(?:[.(]|$)|(?:^|\.)ArenaFlowTests(?:[.(]|$)|(?:^|\.)ArenaBalanceTests(?:[.(]|$)|(?:^|\.)ArenaLaunchTests(?:[.(]|$)|(?:^|\.)SaveMigrationTests(?:[.(]|$)|(?:^|\.)LocalJsonSaveStoreTests(?:[.(]|$)|(?:^|\.)PlayerProfileTests(?:[.(]|$)
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode ArenaRoutingTests
-testFilter (?:^|\.)ArenaRoutingTests(?:[.(]|$)
```

| UTC submission → fresh XML start | Filter | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| 13:41:18 → 13:41:38 | EditMode Soulvail.Tests.Game.Arena.ArenaFlowTests.CaptureLegacy | 1 | 1 | 0 | 0 | 0 |
| 13:46:06 → 13:46:31 | EditMode ArenaSnapshotTests ArenaScoreTests ArenaFlowTests | 398 | 398 | 0 | 0 | 0 |
| 13:47:41 → 13:48:17 | EditMode ArenaDiskTests ArenaSettlementTests ArenaComposerTests ArenaReloadTests | 231 | 231 | 0 | 0 | 0 |
| 13:49:17 → 13:49:33 | PlayMode ArenaRoutingTests | 3 | 3 | 0 | 0 | 0 |
| 13:51:27 → 13:51:49 | EditMode ArenaDiskTests ArenaFlowTests ArenaMixTests | 456 | 456 | 0 | 0 | 0 |
| 13:54:28 → 13:55:25 | Final EditMode above | 870 | 870 | 0 | 0 | 0 |
| 13:56:47 → 13:57:01 | Final PlayMode above | 3 | 3 | 0 | 0 | 0 |

The fixture capture wrapper returned 1 because its post-check expects a class name. Verified the named method in the XML and all eight emitted files. All subsequent filters used class names. Repeated the affected checks after separating source version validation from normalization, caching the frozen plan and adding the historical disk cases. Final XML ended at 13:56:16 and 13:57:51 UTC. Both final processes exited 0. No failing cases, skipped tests or unavailable checks.

Final EditMode counts were ArenaDiskTests 115, ArenaReloadTests 2, ArenaMixTests 13, ArenaSettlementTests 121, ArenaSnapshotTests 24, ArenaScoreTests 48, ArenaComposerTests 25, ArenaFlowTests 328, ArenaBalanceTests 46, ArenaLaunchTests 32, SaveMigrationTests 25, LocalJsonSaveStoreTests 80 and PlayerProfileTests 11.

## Results

- The draw and restore sweep compared W1–100 for seeds 0–999, −1, −505 and both integer extremes, including reversed catalog order, both cycles, appointments, resolved terms and all five cursors. The sweep recorded 4,884 pairs in 12,465 eligible slots, 2,406 with Duneclaw first. The local codec loop checked 120 revisions at seed −505. Settings edits on an isolated catalog disabled and delayed Duneclaw and the pair, changed weights and removed pair chance. The accepted pair kept its order, 62% dormant HP setting and other values. All eight typed effect payloads round-tripped through explicit test assignments. None were rolled or enabled.
- [Live pair replay](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Pair.cs) used independent decoded acknowledgements. G2 and custom v2 kept 1304.8 combined live HP. W20 retained 221 after W19, then 261 after the first kill and the reversed first kill on restart. Both kills in one pass plus living clear gave 310. The solo score control gave 270. Lethal double kill gave 301 and no clear or heal. Legacy 6 s / 15% and custom 7 s / 23% transitions each restored HP once. W21 used the current 2.5 s / 0% terms. Continuous and restored admissions matched.
- [Disk recovery](../../../../Assets/_Project/Tests/Game/Adapters/ArenaDiskTests.cs) rejected malformed versions, rules, rows, cycles, payloads, content IDs, missing bosses, clocks, recovery and conflicting evidence. An interrupted W20 journal kept the v1 primary and the staged v2 successor. A competing terminal failed. Exact retry committed the staged bytes. Reversed credit and death settlement survived, including once-only payment without boss content. Existing tests also covered lost acknowledgements, stale producers, competing revisions, orphan backups, profile replacement, wallet limits, bonus receipts, retirement and independent Retry.
- [Sheltered routing](../../../../Assets/_Project/Tests/PlayMode/ArenaRoutingTests.cs) exercised MixedVersionResumeAdmitsFrozenPreviewAndPreservesCampaignContinue, RecoverPreparedAndUnpaidThenDismissInDifferentRoots and AlternateShelteredRunsAcrossRestart. The v1 rest survived Boot unchanged. Resume committed W2 revision 4 under v2 with the accepted G2 preview, HP and cursors. A second root resumed that opening. The wallet stayed at 505. Campaign v8 stayed byte-identical across Arena visits, then Continue launched Beastmaster Jungle stage 2 seed 50508 and left Arena unchanged. Profile v6 and Campaign migrations are unchanged.
- Batch import and compilation succeeded. No C# compiler diagnostics in final logs. Startup licensing reported entitlement lookup errors. Expected injected storage failures and invalid fixture messages were reviewed. Corrected initializer whitespace, verified all 17 changed C# files with `dotnet format whitespace --folder --verify-no-changes --include`, reviewed changes, references and local links, and checked working and staged diffs.

Real save SHA-256 matched before verification and after both sheltered runs. No Campaign file or staging files were present before or after.

| File | SHA-256 |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

Scope ends at G3-08. No device certification, gameplay tuning, new admissions or G3 approval. AR38–40 remain open. Next eligible card G3-09 awaits separate instruction.
