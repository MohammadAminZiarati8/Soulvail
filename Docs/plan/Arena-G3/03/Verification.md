# G3-03 · Wave objectives and Hunt targets

**31 December 2026 · main `75697581` plus G3-03 · Unity 6000.3.23f1 on Windows.** The [G3-02 trace](../02/Verification.md) established which work each objective requires. This change uses the same admission, countdowns and accounting. No draw, balance, save, Campaign, combat timing, survivor or success transition changes.

## What the HUD reads

[ArenaFlow.Admit](../../../../Assets/_Project/Core/Run/ArenaFlow.cs) publishes `ArenaWaveStarted` on entry and opening replay. [StageReadout](../../../../Assets/_Project/Game/Presentation/StageReadout.cs) takes a 1.5 s deadline on the Arena combat clock. It reads the resulting count after the step, since the event's body count includes escorts. The same chip expands into available space, shows the action in cyan and then returns to its compact label. A rest shows the next objective and rest seconds. Rebinding the locale preserves the deadline.

[ThreatArrows](../../../../Assets/_Project/Game/Presentation/ThreatArrows.cs) already checks each marked ordinal against the live registry, census and current view ID. It releases a marker on death or despawn. The two [Hunt markers](../../../../Assets/_Project/Game/Presentation/HuntMarker.cs) use that binding, a dark outline, white diamond and directional chevron. The 1.5 Hz size pulse follows combat time. Neither marker receives input.

## Entry and opening replay

The [EditMode cases](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Presentation.cs) drive Ranger through real draws with controlled damage and healing, then restart from the captured opening. Both tables were checked against the expected heading, action, live value and compact text. At 1.375 s the action was still visible. At 1.500 s the chip was compact. Survival already showed 29 s at both samples. Each preceding rest showed NEXT and its own countdown.

| Wave | Seed | Objective | Planned arrivals | Opening action | Compact readout |
|---|---:|---|---:|---|---|
| 11 | 1 | Normal | 10 | CLEAR ALL 10 | NORMAL 10 |
| 11 | 3 | Horde | 14 | CLEAR ALL 14 | HORDE 14 |
| 11 | 2 | Elite | 11 | CLEAR ALL 11 | ELITE 11 |
| 11 | 31 | Ambush | 11 | CLEAR ALL 11 | AMBUSH 11 |
| 11 | 4 | Hazard | 8 | CLEAR ALL 8 | HAZARD 8 |
| 11 | 5 | Hunt | 10 | KILL MARKED 2 | HUNT 2 |
| 11 | 0 | Survival | 8 | SURVIVE 30s | SURVIVE 29s |
| 15 | 0 | Boss | 3 | DEFEAT 1 | BOSS 1 |
| 20 | 0 | Double Boss | 2 | DEFEAT 2 | DUO 2 |

## Verification

The project was unlocked. The pinned Editor ran locally with `-batchmode -runTests` and the following exact `-testFilter` values. The initial EditMode selection covers the nine cases above, Campaign readout, HUD geometry, threat arrows and both localization tables.

```text
^Soulvail\.Tests\.Game\.(?:Arena\.ArenaFlowTests\.ObjectiveChipOnAdmissionAndReplay\(|Presentation\.(?:StageReadoutTests|ThreatArrowsTests|HudLayoutTests)\.|LocalisationSweepTests\.)
```

The first replay captures reproduced the [Stage 1 splash](../../Arena-AR37-Verification.md) over the fight. [HudPresenter](../../../../Assets/_Project/Game/Presentation/HudPresenter.cs) now switches off that title on Arena HUDs only. The final EditMode selection adds the Campaign stage card and the HUD run-start handler.

```text
^Soulvail\.Tests\.Game\.(?:Arena\.ArenaFlowTests\.ObjectiveChipOnAdmissionAndReplay\(|Presentation\.(?:StageReadoutTests|StageCardViewTests|ThreatArrowsTests|HudLayoutTests)\.|Presentation\.GrantedShieldTests\.Player_DrawsTheOpeningStateOnRunStarted$|LocalisationSweepTests\.)
```

The PlayMode filter exercises Boot, disk replay, the live ticker and pooled views through [ArenaOpeningTests](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Objectives.cs).

```text
^Soulvail\.Tests\.PlayMode\.ArenaOpeningTests\.ObjectivePresentation$
```

Times are UTC. Counts are total / passed / failed / inconclusive. No cases were skipped.

| Mode | Submit → XML start → end | Counts | Result |
|---|---|---|---|
| EditMode | 11:03:05 → 11:03:38 → 11:03:40 | 98 / 89 / 9 / 0 | All nine `ArenaFlowTests.ObjectiveChipOnAdmissionAndReplay` rows above failed on Unity's `ShouldRunBehaviour()` assertion from EditMode `SendMessage`. Used direct lifecycle invocation as in StageReadoutTests. |
| EditMode | 11:04:16 → 11:04:36 → 11:04:38 | 98 / 98 / 0 / 0 | 9 objective, 16 StageReadout, 31 HudLayout, 28 ThreatArrows and 14 LocalisationSweep cases. |
| PlayMode | 11:05:37 → 11:05:52 → 11:06:45 | 1 / 0 / 1 / 0 | `ObjectivePresentation` required a timed sample. Seed 7 reached W12 Hunt without drawing Survival. Selected a matching draw with the existing composer. |
| PlayMode | 11:07:07 → 11:07:22 → 11:07:30 | 1 / 0 / 1 / 0 | `ObjectivePresentation` stopped on a pipeline error for an unknown `editor status` command. Pinned seed 29 and retried without suppressing logs. |
| PlayMode | 11:07:52 → 11:08:07 → 11:09:11 | 1 / 0 / 1 / 0 | `ObjectivePresentation` assumed a vertical marker on re-entry. A pin beside a header-clipped enemy pointed sideways. Changed the check to compare with the projected body and moved the player out and back to exercise actual held focus. |
| PlayMode | 11:10:55 → 11:11:12 → 11:12:16 | 1 / 0 / 1 / 0 | `ObjectivePresentation` expected held ID 1 and got −1. A distant nearest target can remain current. Added an unmarked rental in range during the focus grace period. Also moved the Elite capture one frame later so the world bar had completed LateUpdate. |
| PlayMode | 11:13:11 → 11:13:28 → 11:14:37 | 1 / 1 / 0 / 0 | Visual review found a pin over the player on return. Restricted the deeper arrow inset to edge pins and separated the close-range and overlap checks. |
| EditMode | 11:14:42 → 11:15:01 → 11:15:03 | 103 / 103 / 0 / 0 | Expanded selection before the last pin adjustment. |
| PlayMode | 11:16:05 → 11:16:20 → 11:17:30 | **1 / 1 / 0 / 0** | Final `ObjectivePresentation` including the close-range regression, repair, kills and Campaign return. |
| EditMode | 11:17:35 → 11:17:54 → 11:17:56 | **103 / 103 / 0 / 0** | Final expanded filter. Same 98 cases plus 4 StageCardView cases and `GrantedShieldTests.Player_DrawsTheOpeningStateOnRunStarted`. |

Both final XML files started after submission and contained the intended cases. Import and compilation succeeded. The final logs had no C# warnings or errors, failed assertions or missing glyph reports. Startup logged licensing token and entitlement lookup failures and a D3D12 info queue query failure. Both runs completed with exit code 0 and the PlayMode capture set was complete. The whitespace check (`dotnet format whitespace --folder --verify-no-changes --include` with the nine changed C# paths), diff review, local links and `git diff --check` passed.

## Muted landscape review

Ranger seed **29** reached the three samples in one Boot run. The test healed the player and used controlled piercing damage to advance. It interrupted W12, loaded the saved opening through the menu and disabled automatic fire during the tracking checks. Times below are combat seconds from each admission.

The [capture helper](../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Strike.cs) rendered 15 states at 1080 × 720 and 1600 × 720 with the 60 px cutout on the left and then the right, 8 px on the opposite side, 1% top and 2.5% bottom insets. At each size and orientation it bound English and Pseudo to the objective readout. Both lines fit without wrapping or overflow, the value stayed within the safe area and the text and arrival arrows rejected input. The test muted the listener. These are Editor views of the world and selected HUD canvas, with the pause canvas captured separately. Physical devices and whole-application locale switching were outside this check.

| Sample | Observation | Selected captures |
|---|---|---|
| W5 Boss, +1.45 s | DEFEAT 1 remained above Duneclaw's bar. The two ground warnings, health, stick and movement control were clear. | [Left English](boss-bar-1080-left-en.jpg) · [Right Pseudo](boss-bar-1600-right-pseudo.jpg) |
| W8 Survival | SURVIVE 25s at entry changed to 24s at +1.10 s. At +1.60 s the compact chip still showed 24s. | [Entry](timer-1080-right-pseudo.jpg) · [Tick](timer-tick-1600-left-en.jpg) · [Compact](timer-steady-1600-right-pseudo.jpg) |
| W11 rest → W12 Hunt | NEXT 12 and HUNT 3s used the rest countdown. Only admission and disk replay showed KILL MARKED 2. No pins appeared before the bodies arrived. | [Preview](preview-1080-right-en.jpg) · [Entry](hunt-1080-left-pseudo.jpg) · [Replay](replay-1600-right-en.jpg) |
| W12 arrivals | First warning at +0.05 s. Scorpion ID 1 arrived at +1.05 s and Elite Bullfrog ID 2 at +1.40 s. At +1.45 s both were marked and the third arrival arrow remained distinct. Beetle ID 3 arrived unmarked at +1.75 s. | [First warning](warning-1080-left-en.jpg) · [Both live](marked-1600-left-pseudo.jpg) |
| Hold and return | Over 0.70 s the first pin's scale ranged from 1.561 to 1.905. Pause, Skills, tree and simulated suspension preserved the clock, scale, IDs, warnings and totals. | [Pause](pause.jpg) |
| Focus and edges | Moving the player away for 0.60 s left both pins pointing left, clear of the cyan arrow. An extra unmarked test summon became current ID 4 while focus held ID 1. After moving back, current and focus both returned to ID 1. | [Left English](outside-1080-left-en.jpg) · [Right Pseudo](outside-1600-right-pseudo.jpg) · [Re-entry](focus-1600-right-en.jpg) |
| Overlapping bodies | With simulation paused, the two live views were placed 1.2 m apart, 2 m behind and 4 m to the player's right. Their pins separated by 153.6 canvas units before resizing. The focus ring, Elite bar and red warning remained visible. | [Right Pseudo](together-1080-right-pseudo.jpg) · [Left English](together-1600-left-en.jpg) |
| Directly behind player | Moving the pair 4 m left put them immediately behind the player. The pins flanked the bodies and cleared the player. Each pointer's dot product with its target direction exceeded 0.98. Both views returned to their original positions before simulation resumed. | [Left English](close-1080-left-en.jpg) · [Right Pseudo](close-1600-right-pseudo.jpg) |
| Repair and kills | Despawning ID 2 cleared its pin immediately. Ordinal 2 warned again at +3.55 s and returned as ID 5 at +4.55 s with both kills still required. Killing ID 1 left only ID 5 marked and HUNT 1. Killing ID 5 cleared both pins and entered rest. | [One remaining](one-left-1080-right-en.jpg) |

## Save integrity and scope

The [save shelter](../../../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs) isolated the run. Finish, Home, settlement and the Jungle checkpoint return passed with the Campaign stage card active. The original slot hashes matched before and after the checks. No run or backup files appeared.

| File | SHA-256 before and after |
|---|---|
| `arena.json` | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| `profile.json` | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

All selected checks passed. G3-04 awaits a separate instruction. AR38–40 and owner approval remain open.
