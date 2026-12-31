# G3-06 verification

31 December 2026 · main `076b7ba2` plus G3-06 · Unity 6000.3.23f1 · [Phase B](../../Arena-G3-Improvements.md#phase-b)

## Authoring boundary

[ModeDefinition](../../../../Assets/_Project/Game/Authoring/ModeDefinition.cs) owns one optional inline [settings block](../../../../Assets/_Project/Game/Authoring/ModeDefinition.Balance.cs). Unity materializes null inline classes, so an empty array encodes absence and exactly one element encodes presence. The [Inspector](../../../../Assets/_Project/Game/Authoring/ModeDefinition.Inspector.cs) hides the container and old fields. More than one block or conflicting legacy data fails conversion. The [Arena asset](../../../../Assets/_Project/Data/Modes/Arena.asset) carries the G3-05 initial inputs and slab layout with the legacy fields cleared. Generated the block from the legacy Inspector initialization on a copy. Kept all unrelated YAML unchanged.

[ModeSpec](../../../../Assets/_Project/Core/Content/ModeSpec.cs) constructs one immutable `Balance` through [ArenaBalance](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) with layout support from `Arena`. Missing settings retain the old pool and slab check. Legacy construction without a pool supplies only Croaker. The G2 reader retains its fixed bare and slab encounters independently of future G3 requests. Changing a G3 gate cannot change an accepted encounter. Campaign has no Arena rules or balance. No draw, combat, shared content, hero, replay, schema or RNG changes.

## Checks

No Editor was open. Used the pinned batch Editor in the unlocked project through Workflow §2. The risk was conversion and persistence, including legacy callers. No live gameplay or phone presentation dependency required PlayMode.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaBalanceTests ModeSpecTests ModeDefinitionTests ArenaAuthoringTests ArenaComposerTests
-testFilter (?:^|\.)ArenaBalanceTests(?:[.(]|$)|(?:^|\.)ModeSpecTests(?:[.(]|$)|(?:^|\.)ModeDefinitionTests(?:[.(]|$)|(?:^|\.)ArenaAuthoringTests(?:[.(]|$)|(?:^|\.)ArenaComposerTests(?:[.(]|$)
```

| UTC submitted → fresh XML start | Scope | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| 13:07:10 → 13:07:43 | First four fixtures plus two composer methods | 195 | 195 | 0 | 0 | 0 |
| 13:10:42 → 13:11:02 | Final Inspector review | 1 | 1 | 0 | 0 | 0 |
| 13:11:22 → 13:11:51 | Final five fixtures | 213 | 213 | 0 | 0 | 0 |

First run appended `Soulvail.Tests.Game.Arena.ArenaComposerTests.NoCompatibleSecondSoloRepeatsOnlyTheBareFallback` and `Soulvail.Tests.Game.Arena.ArenaComposerTests.TenRealCatalogPlans` to the four fixture names. XML included all six composer cases. The wrapper checks class names and exited 1 for both method arguments. Repeated with the full affected composer fixture to verify legacy selection, compatibility and replay. Final XML ended 13:12:05 UTC with ArenaBalanceTests 46, ModeSpecTests 75, ModeDefinitionTests 45, [ArenaAuthoringTests](../../../../Assets/_Project/Tests/Game/Authoring/ArenaAuthoringTests.cs) 23 and ArenaComposerTests 24. Editor exit 0. No failing cases or outstanding checks.

The composer exercised seeds 0–999 for openings, 0–9 through W10, seed 1 for bare fallback, 1 and 9 for terrain and saved solos, 4 and 17 for invalid inputs, −505 for W6 disk replay in temporary storage and 456 for allocation coverage. Authoring and Inspector checks use no random draws.

## Reload and catalog results

Disposable copies went through SerializedObject edits, save, unload, forced synchronous reimport, ToSpec and ContentCatalog with boot content. Checked the shipped defaults against G3-05 separately.

- Both approved tables reached 100/30/15 at W51 and 175/30/30 at W55. W31 and W35 insertions, moving the new row first, deleting, Undo and deleting again preserved starts and prior immutable snapshots. Tested W6 HP 19%, W10 damage 7%, intervals 3/10, increments 7 HP and 2 damage, caps 90/28/13 and 165/27/29, Elite 1.30×/2.50× and combined movement 24%.
- After solo reorder, Croaker's W5 replacement and damage cap resolved to 165/19/29 with inherited growth. Duneclaw inherited common rows, used its own interval and step and resolved to 140/27/26. Removed lash, retained slam. Reversed the reference pair, tested solo W25 weight 7, pair W30 weight 4, chance 33% and HP 61%. Disabling both requests left the G2 layout intact.
- All 25 effect fields survived. Examples include Armored 21/52%, Haste 13%, Shielded 42%, Regeneration 3 s/6%/39%, Berserker 28/29/18%, protection 4 s and 0.75 HP, Commander 5 m/24/17%, Enraged 7 m/9/4% with four stacks for 9 s and Explosive 2 s/2.7 m/135% with 0.5 s/2.9 m/s probes. Regeneration W22 weight 9 with only Scorpion at 60% resolved to 540 units. Checked limit 2, W16 band 19%/4, quotas 4/2/3 and all six exclusion switches off.
- Warnings 1.1/1.7 s, rests 3/7 s, heal 11%, gather 1.50 s, linked 2.40 s warning, radius 6.2 m, handoff 1.35 s and probes 0.35 s/3 m/s survived. These edits were confined to copies.
- Invalid anchors, caps, duplicate starts, NaN, unsafe recovery, bad weights, malformed IDs, non-repeat attacks, empty replacement rows, missing W5 coverage, conflicting inputs and unsupported switches failed with asset and field diagnostics. Legacy absent, bare and slab cases passed. Jungle round-tripped as Campaign and Descent reserialization added only expected defaults.

## Inspector review

Temporary EditMode filter `(?:^|\.)BalanceCapture(?:[.(]|$)` rendered the actual Unity InspectorElement with Editor styles into 480 × 910 textures. Invoked UI Toolkit button callbacks, bound numeric fields and Undo on disposable definitions. Inspected the expanded groups and captures. The temporary capture fixture was removed before the final five-fixture run.

- [Both tables](rows.png), [pressure](pressure.png), [modifier parameters](effects.png), [Croaker override](override.png), [reference pair](pair.png) and [linked timing](safety.png). Verified disabled controls for Armored, Shardback and Croaker + Shardback. Approved initial rows and effects remain separate from trial growth, quotas and probes. Two solos, one reference pair pending G3 recheck and zero modifiers enabled.
- [Added regular W31](added.png) moved the final preview to W56. Moved W6 ahead of W1, deleted W6 and undid. Added W35, moved W10 ahead of W5, [deleted W10](boss-delete.png) and [undid](boss-undo.png). Both Undo captures matched their pre-deletion PNG hashes. W0 produced a [persistent field error after reimport](reimport.png) and blocked conversion. [Restoring W6](fixed.png) cleared the error. A 160% Croaker HP cap changed only the resolved override.

During iteration the Editor compiler rejected a PropertyField cast (CS0029). Used the shared binding interface. The temporary `Soulvail.Tests.Game.Authoring.BalanceCapture.Capture` failed at XML starts 13:05:08, 13:05:48 and 13:10:17 UTC (each 1/0/1/0). The first two sampled stale Undo or binding state. Advanced Editor updates and refreshed rows, diagnostics and Undo bindings explicitly. Fixed a clipped override label. The third probe selected a hidden increment instead of the visible HP cap. Targeted its full binding path and verified the preview and resolved value. Intermediate single-case passes at 12:59:37, 13:04:14, 13:06:30 and 13:08:58 covered capture setup, migration and interaction iterations. Final review passed after all corrections.

Import and compilation succeeded. No compiler diagnostics in final logs. Expected invalid-ID warnings came from WarnsInInspector and BrokenModeId. Licensing logged entitlement lookup errors on startup without blocking checks. Verified whitespace for all six changed C# files, reviewed the diff and links and ran git diff --check. Before and after SHA-256 matched for arena.json (`631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708`) and profile.json (`8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`).

Next eligible G3-07 awaits separate instruction. AR38–40 and G3 remain open. No new admissions or AR41–42 work.
