# G3-23 safety follow-up · 1 January 2027

**Blocked. Keep Explosive disabled.** Tested main `7d12006e1ad7a0b554d76dfe2c25798174c4075e` with the focused test changes in this follow-up. The starting remote matched. No runtime, asset, configuration, save schema or ProjectSettings change. [G3-23](../../../Arena-G3-Improvements.md#phase-c) remains open and next. Overall 22/72, A 4/4, B 7/7, C 11/13. Seven of eight modifiers verified and seven enabled. No gate approval or subsequent card work.

## Findings and decision

- [Geometry and controller traces](Geometry.md) reproduce both the forced hit at the approved cap and the near miss at native speed. The timed #5 setup is controlled. An independent **input-only** replay of [Pair](../Pair.json) produces the same physical problem with #4 at 10.15 s. Even instantaneous acceleration at 3 m/s and generous wall penetration give at most 2.43806 m against a 2.5 m blast. Full north at 3.2 reaches 2.514527 m and costs zero. Neither speed provides 2.995 m clearance.
- [Commitments and impossible cases](Matrix.md) distinguish the extra risk of an explosion from prior combat. #6 hits for 10 at +.10 with or without #4's explosion. An ordinary walk ends 3.652435 m from the blast. The earlier strike alone defeats the existing joint damage-free requirement. Separately, a moving reversal clears by reaching 3.875 m despite NoWalk. A rejected search cannot certify physical impossibility.
- [Feasibility and the owner decision](Feasibility.md#owner-decision) explain why no independent preventive code change resolves the contradiction under the approved rules. Recommend requiring preservation of a physically available joint walk, explicitly accepting proven pre-existing impossibility and unavoidable prior independent hits. This changes the promise and needs owner approval. A missed feasible route still needs correction. Approval alone would leave rollout blocked pending verification.

The [G3-22 invariant](../../22/Verification.md) and [original G3-23 record](../Verification.md) still govern. Keep the 1.5 s fixed warning at genuine death, 2.5 m inclusive damage radius, 150% raw base damage through normal defenses, .4 s reaction, .495 m clearance and 3 m/s ceiling. Keep early projectile and poison checks, joint protection against new conflicts and ordinary wave termination. No discarded, relocated or postponed blast. Preserve W16+, weight 2, at most two assignments across enemy.frog and enemy.scorpion and all frozen values.

## Unity verification

Unity 6000.3.23f1 on Windows. The project had no ready Editor session and no lock. No connected Unity MCP or live Console was available for this project. Used graphics-enabled batch runs in the unlocked checkout with Direct3D 12. Checked the pinned runner, imports, compilation and batch logs. Both final runs exited 0 with no C# errors or warnings, shader errors, assertion diagnostics or script exceptions. The logs include Unity licensing client validation, unavailable access token and entitlement lookup 404 messages and a D3D12 info queue query failure. Rendering and the selected tests completed.

| Final selection | Submitted UTC | Fresh XML start → end UTC | Matched | Total / passed / failed / inconclusive / skipped |
|---|---|---|---:|---|
| e2 EditMode | 16:54:02 | 16:54:29 → 16:54:46 | 814 | 814 / 814 / 0 / 0 / 0 |
| p11 PlayMode | 16:55:24 | 16:55:44 → 17:00:07 | 14 | 14 / 14 / 0 / 0 / 0 |

[Exact filters, matched methods and layouts, times and intermediate failures](Filters.txt). Checked each XML start against submission and each test-case full name against the recorded filter. The negative controls assert observed failure of the guarantee. Earlier runs overlap these selections and are excluded from the final counts.

The changed fixtures cover the blocker, so the final filters concentrate on the actual movement and damage paths and their callers.

- ArenaFlowTests 512 include 118 Explosive, 122 Exit, 17 Hazard and seven modifier groups (Armored 16, Haste 8, Shielded 34, Regeneration 26, Berserker 55, Commander 54, Enraged 44), four released-shot, 11 runtime and three warm combat cases. They cover ownership, authored damage, defense, AI tells, movement, timing, cancellation, repairs, reuse and determinism.
- PlayerMotor 19, PlayerProjectile 27, RunSessionResume 58, ArenaSnapshot 24, ArenaDisk 118, ArenaMix 14, ArenaSpawns 41 and TelegraphRings 1 cover control, delivery, Campaign, persistence, compatibility, composition, pads and presentation lifetime. ExplosiveSwitches rechecked 256 masks. Production accepts 128 without Explosive and refuses the other 128. The copied selector covers 6,656 plans, W1–26, both IDs and the quota. There is no enabled production draw to report.
- PlayMode ran seven #5 inset variants, the complete perimeter, five automatic-fire chases and the existing windup. The input-only chases enter through sheltered Resume and use the real motor, view, controller, terrain, navigation probe and damage path. Two new muted views show the [south-east warning](ChaseInset.jpg) and [north-east crowd](Chase.jpg). Other scene wiring, overlapping deaths, terminal cleanup and presentations are unchanged. Reuse the [prior 1,628 EditMode and 31 PlayMode results](../Verification.md#final-verification-and-integrity) and [41 muted captures](../Presentation.md) for unchanged coverage only. No device test or balance sweep.
- Verified whitespace with `dotnet format whitespace --folder --verify-no-changes --include` for both edited C# paths, and ran `git diff --check`.

### Intermediate runs and corrections

- p1 and p2 used temporary SafetyProbe cases for the controller limits and stick routes. The north and shoot2 traces became chase-frog and chase-scorpion. The permanent perimeter case covers all eight directions.
- p3 ExplosiveWalk("paced") measured 2.347131 instead of the injected-speed prediction 2.340799. Calculate acceleration from native speed with the partial stick target, then assert velocity, travel, damage and clearance separately. ExplosiveWalk("perimeter") hit the Player at .155178 m. Offset the ray along the wall by 1 m and retain the 1 m face-distance assertion. Both passed in p4 and p11.
- p5 ExplosiveWalk("windup") observed −1.314963 instead of −1.15. Chase entry flushes one last hop. Restore the controlled pose after that intent, before windup time advances. Retain the position and .30 timer assertions. Passed in p6 and p11.
- Temporary BlastApproach runs explored input sequences only. At 20 Hz p7 used south-east, releasing on steps 60, 70, 80 or 90 for 53 steps. p8 varied the resumed Z/X slope from −.50 through −.63, −.75 and −.87 after release at 60. p9 varied the opening slope through −.55, −.66, −.77 and −.88 and resumed at −.76. The −.55 case gave #4 at (15.55766,−15.60936) at 9.95. Four additional steps against the walls led to the retained case at 10.15 in p10 and p11. The permanent [PlayMode test](../../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Explosive.cs) includes the complete input recipe. These trials give no frequency estimate.

## Capacity and allocations

No new hot path. The following e2 tests use AllocationAssert.None after warmup. Keep 18 combined occupants including warnings and reservations, 32 production projectiles, 40 logical appointments, two detached warnings and 52 pooled rings.

| Fixture | Measured work and peak | Managed bytes |
|---|---|---:|
| ExplosiveWarm | 128 iterations, each one delivered and one cancelled cycle with immediate rental reuse. 16 other bodies plus ordinals 39/40, 32 active shots, two warnings. Including warmup, 258 accepted pairs and 258 burst events. | 0 |
| ExitWarmMaximum | 128 iterations with 18 bodies and 64 synthetic hostile shots in the expanded harness. Success at candidate 97, recheck, expiry, reuse, refusal and double clear. Bound 98 with continuation. The stationary chases exhausted 33. | 0 |
| ExplosiveCapacityAndReuse | 64 iterations, peak 18 + 32 + 2 = 52. Progress, flash beside another warning and double retirement. 52 returned, zero live. | 0 |
| RuntimeWarmRepairDamageAndDeathAllocateNothing | 104 measured repair cycles and one execute. 105 replacements including warmup, zero false deaths and one real death. | 0 |
| WarmCombatIncludingDrawsAndTerminal | 1,800 measured calls for each of three heroes. Resolve until six clears, then no work on remaining calls. | 0 |

These are Editor managed allocation measurements of the tested sections. They give no device frame-time or GPU guarantee.

## Save integrity

Real-slot tests use SaveShelter, wait for required acknowledgements before teardown and preserve the Campaign checkpoint. Compared the original slot directory before and after the runs. Unity's pre-existing latest TestResults.xml is a runner report and can refresh separately.

| Slot | SHA-256 before and after |
|---|---|
| arena.json | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| profile.json | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| run.json, backups and pending writes | Absent before and after |
