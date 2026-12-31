# G3-05 verification

31 December 2026 · main `042e6b9d` plus G3-05 · Unity 6000.3.23f1 · [Card and settings](../../Arena-G3-Improvements.md#phase-b)

[Core model](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) and [EditMode cases](../../../../Assets/_Project/Tests/Core/Content/ArenaBalanceTests.cs). The existing mode constructor, Arena asset, composer, combat and replay paths have no new dependency. No draws, seeds, gameplay changes or migrations.

## Checks

The project was unlocked with no open Editor. Used the pinned batch Editor through Workflow §2. The new fixture covers conversion and the two mode fixtures cover legacy construction, Arena opt-in, invalid schedules and Campaign isolation. No scene, visual or PlayMode dependency.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode ArenaBalanceTests ModeSpecTests ModeDefinitionTests
-testFilter (?:^|\.)ArenaBalanceTests(?:[.(]|$)|(?:^|\.)ModeSpecTests(?:[.(]|$)|(?:^|\.)ModeDefinitionTests(?:[.(]|$)
```

| UTC submission → fresh XML start | Total | Passed | Failed | Inconclusive | Skipped |
|---|---:|---:|---:|---:|---:|
| 12:18:09 → 12:18:41 | 165 | 164 | 1 | 0 | 0 |
| 12:20:29 → 12:20:55 | 166 | 166 | 0 | 0 | 0 |

First run failed `Soulvail.Tests.Core.Content.ArenaBalanceTests.BossBoundaries(5,0,0,0,0,0)` before invocation due to one extra test argument. Corrected W5, separated normalized effects from input percentages, checked open-floor ring clearance and added an edited-effects case. Repeated all three filters. Final XML ended 12:20:57 UTC, including W5 and all 24 boundary cases. ArenaBalanceTests 46/46, ModeSpecTests 75/75, ModeDefinitionTests 45/45. No remaining failures or unavailable checks.

Import and compilation succeeded. The Editor log had no compiler diagnostics. The two invalid-ID warnings came from ModeDefinitionTests (`WarnsInInspector`, `BrokenModeId`). Unity licensing logged access-token and entitlement lookup errors during startup. The final Editor process exited 0. Whitespace verification checked both changed C# files, 0 of 2 formatted. Reviewed the diff and local links, ran `git diff --check` and checked staged whitespace.

No save operations requested. SHA-256 matched before and after both runs for `arena.json` (`631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708`) and `profile.json` (`8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6`).

## Measured bonuses

Each row checked at start −1, start and start +1. The preceding value held until the start. W0 regular and W4 boss failed as out of domain. Values below are percentage points over the unscaled baseline, compared as fractions within 0.000001. The first six rows are approved initial values. The five-step tail uses trial rates and HP/damage caps.

| Regular start | HP / damage / move | Boss start | HP / damage / cooldown cut |
|---:|---:|---:|---:|
| 1 | 0 / 0 / 0 | 5 | 0 / 0 / 0 |
| 6 | 15 / 5 / 0 | 10 | 25 / 5 / 5 |
| 11 | 30 / 10 / 3 | 15 | 50 / 10 / 10 |
| 16 | 45 / 15 / 5 | 20 | 75 / 15 / 15 |
| 21 | 60 / 20 / 8 | 25 | 100 / 20 / 20 |
| 26 | 75 / 25 / 10 | 30 | 125 / 25 / 25 |
| 31 | 80 / 26 / 11 | 35 | 135 / 26 / 26 |
| 36 | 85 / 27 / 12 | 40 | 145 / 27 / 27 |
| 41 | 90 / 28 / 13 | 45 | 155 / 28 / 28 |
| 46 | 95 / 29 / 14 | 50 | 165 / 29 / 29 |
| 51, 56 | 100 / 30 / 15 | 55, 60 | 175 / 30 / 30 |

Both plateaus held at 61, 1000, 2147483646 and 2147483647. Long step counts and double products saturate before narrowing. A one-wave interval with 1000-point increments saturated safely. An interval of 2147483647 left the final boss row unchanged.

Reversing all lists and pair members preserved results. Inserting W37 regular held W26 through W36 and yielded 92/29/13 at W42. Inserting W45 boss held W30 through W44 and yielded 170/30/30 at W50. Deleting intermediate and final rows moved the anchors back to W21 and W25. Replacement boss rows must include W5. Omitted rows, individual caps, interval and increments inherit the common settings. Two independent overrides reached 175/12/30 and 140/30/25 at maximum wave. Mutating inputs and attempting writes through returned lists left the snapshot intact.

## Settings and scope

- W26 ordinary/Elite factors 1.75/2.10, capped 2.00/2.40 with trial 1.20 promotion. Combined movement capped at 1.30. Legacy W26 ordinary and late Elite HP remain 1.35 and 1.50. W20 paired HP factor 1.225 and capped 8 s repeat interval 5.6 s are arithmetic checks only.
- Checked all eight initial effect parameter sets, edited values, pressure exclusions and trial bands (0/10/15/20/25% at W1/11/16/21/26, limits 0/1/2/2/3). Whole-plan quotas bound simultaneous pressure. Direct eligibility is a subset of each trial list. Integer weight × target percent keeps the Scorpion regeneration half-weight exact even at odd weights. Unique IDs bound the sums to 80000 modifier, 1000 solo and 1200 pair units.
- Ten solo settings, twelve canonical pair settings and seven proposed repeat timers. Only Croaker, slab-enabled Duneclaw and their reference pair can be enabled. A disabled or missing-layout member suppresses its pairs. Member gates can delay a pair. Unknown IDs and attempts to enable unsupported entries fail validation. No W5 solo fails construction. No new capability or G3 admission was verified.
- Checked 40% pair chance, 70% paired health, 1/1.4 s warnings, 2.5/6 s rests, 15% heal, 6 m ring, 0.30 s and 3.1 m/s probes. Gather 1.25 → 1.50 s moved the linked deadline 2.15 → 2.40 s with 0.90 s travel and separate 1.25 s handoff. Blast probes use 0.40 s and 3 m/s. Open-floor bounds cannot establish route safety in an encounter.
- Field diagnostics covered invalid floats, thresholds, weights, duplicate and reversed IDs, incorrect attack timers, unsupported content, early gates, missing anchors, inconsistent overrides, impossible ceilings, stack products, limits, unsafe timing and geometry. Engineering bounds include 1000 percentage points for HP/damage bonuses, 10× Elite factor, 60 s individual times and 18 m radii. These are conversion safeguards for editable data.

Next eligible card G3-06 awaits separate instruction. AR38–40 and G3 remain open.
