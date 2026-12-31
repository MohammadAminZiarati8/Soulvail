# G3-09 verification

31 December 2026 · main `d84d31ea1694d34cff684110f53c6416432536be` plus G3-09 · Unity 6000.3.23f1 · [Card](../../Arena-G3-Improvements.md#phase-b) · [Combat contract](../../Arena-G3-Improvements.md#combat-contract)

## Acceptance and replay

[ArenaPlan](../../../../Assets/_Project/Core/Save/ArenaPlan.cs) distinguishes the stored settings from the consumers active on the draw. One new value of the existing runtime field is sufficient. ArenaJson already carries that field through v2/rules 2, equality and recovery. No new keys, schema revision, write on read or migration of Campaign v8 or profile v6. The same opening must retain its identity, including through rest admission. A new draw can advance the consumer set. A successor cannot turn growth off again.

| Source at W26 | Runtime | Stored regular HP / damage | Effective ordinary HP / Elite HP / outgoing |
|---|---|---|---|
| [G3-07 v1](../08/Fixtures/elite.json) normalized in memory | `arena.g2` | 1.35 / 1.20 after reconstruction | 1.35 / 1.50 / 1.20 |
| [G3-08 v2](Fixtures/elite.json) | `arena.g2-clear-terms` | 1.75 / 1.25 | 1.35 / 1.50 / 1.20 |
| Fresh v2, live and decoded | `arena.regular-growth` | 1.75 / 1.25 | 1.75 / 2.10 / 1.25 |

The [v1 set](../08/Verification.md#fixtures) predates the v2 writer. Captured the 5,282-byte v2 fixture with the unchanged production writer at `d84d31ea` before any production edits. A temporary ArenaFlowTests method called `Reach(26, ArenaObjective.Elite)` and `ArenaDiskTests.Encode` into Logs, then was removed. SHA-256 `AC3251FCFD4B4ADBEFCEB5E1F77857BA0A32AEB8356D6823C0D76701037CB117`. Both captures use disposable Ranger seed 38, revision 52. No player data entered the fixtures.

[GrowthStartsAtTheFirstUndrawnWave](../../../../Assets/_Project/Tests/Game/Arena/ArenaFlowTests.Growth.cs) reproduced the actual opening. All three kept the ordered arrivals, roles, groups, sectors, prices, XP, signatures, card remainder, boss history and five cursors. Spawn was 7888760831895542556. Mossguard, Scorpion and Bullfrog cost 23, 4 and 10. The isolated store retained the original bytes on read. With a replacement catalog, W26 stayed as above. The first undrawn W27 used the edited W26 anchor of +62/+18%, one-wave steps of +25/+10 points, +80/+27% caps, 1.30 Elite factor and 2.34 ceiling. All three paths saved and reloaded the new rest preview and admitted 1.80 / 2.34 / 1.27.

## Regular factors

The checked-in Arena asset supplied these factors. [ArenaBalance](../../../../Assets/_Project/Core/Content/ArenaBalance.cs) remains the sole progression calculation. The regular resolver uses its bounded row lookup and the preceding regular wave for solo support. Checkpoint-free practice resolves the same value type from the immutable balance. An accepted plan always takes precedence, including an old runtime with dormant numbers. The old empty-history teaching prefix retains its original base-depth path.

| Regular slots checked | Ordinary HP | Elite HP | Outgoing for both |
|---|---:|---:|---:|
| 1–4 | 1.00 | ineligible | 1.00 |
| 6–9 | 1.15 | 1.38 | 1.05 |
| 11–14 | 1.30 | 1.56 | 1.10 |
| 16–19 | 1.45 | 1.74 | 1.15 |
| 21–24 | 1.60 | 1.92 | 1.20 |
| 26–29 | 1.75 | 2.10 | 1.25 |
| 31–34 | 1.80 | 2.16 | 1.26 |
| 36–39 | 1.85 | 2.22 | 1.27 |
| 41–44 | 1.90 | 2.28 | 1.28 |
| 46–49 | 1.95 | 2.34 | 1.29 |
| 51–54 and int.MaxValue | 2.00 | 2.40 | 1.30 |

[Spawn order](../../../../Assets/_Project/Core/Ai/EnemySystem.cs) starts with the pool reset and authored Stat bases. [ArenaSpawns](../../../../Assets/_Project/Core/Director/ArenaSpawns.cs) retains the wave values for original arrivals, finite children and repairs. Promotion multiplies the wave HP factor by the accepted Elite factor and clamps the product to the accepted ceiling. [DepthScaling](../../../../Assets/_Project/Core/Ai/DepthScaling.cs) applies one HP and one damage modifier, leaves movement at 1 and fills the scaled maximum. Repair restores absolute HP before EnemySpawned. No second depth pass or Elite damage multiplier.

- The spawn observer checked full HP, authored bases, damage, movement and the Elite flag on the same reused Bullfrog object. Seed 17 lost a damaged W6 Elite. The replacement kept ordinal 1, remaining HP even inside the event, a new ID and a full warning. Stun cleared. Kills, level, XP, outstanding count and base due stayed fixed. Applied damage included exactly the 10 HP hit.
- Seed 536 produced six finite W6 Scorplings at 1.15 / 1.05. W15/20/25/30 solo controls (seeds 1/1/0/0) retained 1000 Duneclaw or 864 Croaker HP, their contact damage, phases, timing, native summons and recovery. A distinct W15 override checked that support used W14. Native Scorplings stayed at 1 / 1. The W20 pair retained 1304.8 combined HP and the existing credit path.

## Damage audit

The 17 regular entries and finite child use Chaser, Lunger, Spitter, Bulwark or Shaman. The wave factor is fixed for the rental. No attack timers or hit resolution changed.

- [Chaser](../../../../Assets/_Project/Core/Ai/ChaserBehaviour.cs) reads scaled contact at strike, including the directed attack, and applies the authored leap multiplier at landing. W26 Frog dealt 10 from 8. Elite Bullfrog dealt 18.75 from 10 × 1.25 × 1.5. [Lunger](../../../../Assets/_Project/Core/Ai/LungerBehaviour.cs) uses contact for committed lanes and pet hits. Panther dealt 17.5 from 14. Mossguard bash uses contact too. Shaman and Priest support add no damage route.
- [Spitter](../../../../Assets/_Project/Core/Ai/SpitterBehaviour.cs) copies damage once for all projectiles on release. Pitcher and each Twinshot lob dealt 15 from 12, with the second lob delayed by 0.9 s. [ProjectileSystem](../../../../Assets/_Project/Core/Combat/ProjectileSystem.cs) consumes the recorded damage and source even after the shooter returns to the pool.
- Glassback uses a separate authored fixed bolt. Scaling caches it directly from the same damage factor, independent of bite damage or modifier list order. A blocked hero hit queued reflection. The released bolt dealt 7.5 from 6. Each projectile test reused the W51 agent at W26 and rented it again as an unscaled summon before impact.
- Arena ground strikes, native boss attacks and Campaign-only fixed attacks stay outside regular growth. The existing player and pet damage paths own mitigation, invulnerability and source attribution. Incoming guard, ward, vulnerability, applied HP accounting and death rewards remain in their original handlers. Campaign depth 10 retained 1.54 HP, 1.315 damage and 1.04 speed. GlassbackReflectTests independently checked the depth-scaled fixed bolt.

## Unity runs

The CLI listed no open Editor and no Unity MCP connection was available. Used [UnityChecks](../../../../Tools/UnityChecks.cs) with the pinned batch Editor in the unlocked project. Disk cases used disposable directories. EditMode covered the changed spawn, AI, projectile, save and successor paths, their callers and Campaign controls. PlayMode targeted real pooled views, badges and the reflected spawn calls in the existing SaveShelter fixture.

```text
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager EditMode DepthScalingTests EnemySystemTests ChaserBehaviourTests ArenaFlowTests ArenaMixTests ArenaSpawnsTests ArenaBalanceTests ArenaComposerTests ArenaSnapshotTests ArenaDiskTests ArenaReloadTests ArenaScoreTests ArenaSettlementTests GlassbackReflectTests GlassbackShineTests BullfrogLeapTests SpitterBehaviourTests BombardierBeetleTests LungerBehaviourTests SidewinderViperTests ScorpionSkitterTests BulwarkBehaviourTests BroodDropTests ProjectileSystemTests GuardFromSourceTests EnemyStatusesTests CrowdControlTests PlayerCombatTests
dotnet run --file Tools/UnityChecks.cs -- --restore-time-manager PlayMode Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedPool Soulvail.Tests.PlayMode.ArenaOpeningTests.MixedDuel
```

| UTC submission → fresh XML start | Scope | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---:|---:|---:|---:|---:|
| 14:10:42 → 14:11:00 | Baseline ArenaFlowTests | 328 | 328 | 0 | 0 | 0 |
| 14:11:17 → 14:11:47 | ArenaFlowTests with CaptureBeforeRegularGrowth | 329 | 329 | 0 | 0 | 0 |
| 14:15:45 → 14:16:13 | ArenaFlowTests DepthScalingTests ArenaSpawnsTests ArenaDiskTests | 511 | 510 | 1 | 0 | 0 |
| 14:17:23 → 14:17:43 | ArenaFlowTests ArenaDiskTests | 465 | 465 | 0 | 0 | 0 |
| 14:18:51 → 14:20:11 | Final EditMode above | 1138 | 1138 | 0 | 0 | 0 |
| 14:21:41 → 14:21:57 | Final PlayMode above | 3 | 3 | 0 | 0 | 0 |

`Soulvail.Tests.Game.Arena.ArenaFlowTests.ReleasedShotKeepsDamageAfterShooterReuse("pitcher",0,15)` initially timed out. The stationary test body was inside the Pitcher's retreat threshold of 9.8 m. Placed it at 12 m for the test. The next run included the corrected case, Panther and the three runtime comparisons. Expanded the final run for the shared depth and projectile code, practice, W15 support, maximum wave and compatibility. The only formatting fix was the final newline of the new test file.

- Final EditMode XML ended 14:21:05 UTC. The Editor exited 0. Confirmed all 28 requested fixture filters in XML, including DepthScalingTests 12, EnemySystemTests 32, ChaserBehaviourTests 19, ArenaFlowTests 350, ArenaMixTests 13, ArenaSpawnsTests 40, ArenaBalanceTests 46, ArenaComposerTests 25, ArenaSnapshotTests 24, ArenaDiskTests 115 and ArenaReloadTests 2.
- FullDrawAndResume compared 100,400 draws (W1–100, seeds 0–999, −1, −505 and both integer extremes). Reversed catalog order and restore preserved recipes, objectives, cursors and the two-live Elite limit, single Mossguard and rounded promotion prices. First regular card counts after teaching for Normal / Horde / Elite / Survival / Hunt / Ambush / Hazard were 4035 / 3610 / 2441 / 2114 / 2219 / 2493 / 2164. The reference pair appeared in 4,884 of 12,465 eligible slots, Duneclaw first 2,406 times. The pair counts match [G3-08](../08/Verification.md#results).
- Seed 0 covered real split and checkpoint integration through W100. AllocationAssert.None covered 24,000 warmed frame calls through W55 including promotions and splits, repeated Hunt repairs, continuous admission, projectile and reflection paths. No hot allocations detected. Body, reservation, warning and projectile limits remain unchanged.
- PlayMode XML ended 14:22:26 UTC. Unity exited 0. The wrapper returned 1 after reporting three passes because its post-check compares each argument to the fixture class name. Verified the three actual XML names under ArenaOpeningTests individually. MixedPool passed 104 cycles each for Bullfrog and Mossguard, including W51 ordinary, Elite and unscaled reuse of the same view and agent with correct badge visibility. MixedDuel(False) and MixedDuel(True) passed with injected W16 Bullfrog HP 75.40 and 90.48 respectively, seed 21. No selected check missing.
- Batch import and compilation succeeded. No compiler errors or warnings in the final Editor logs. Reviewed expected storage failure injections and startup licensing access-token and entitlement messages. Verified whitespace with `dotnet format whitespace --folder --verify-no-changes --include` on all 13 changed C# files, 0 formatted. Reviewed changed lines, references and local links, and checked working and staged diffs for whitespace errors.

## Save integrity and scope

SHA-256 before the baseline, before Play and after SaveShelter cleanup matched. No Campaign slot, temporary save, backup or shelter directory remained.

| File | SHA-256 |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |

No device run, progression tuning, movement activation, modifier rolls, boss progression, new admissions or G3-11 measurements. AR38–40 and owner G3 approval remain open. AR41–42 has not started. Next eligible card G3-10 awaits separate instruction.
