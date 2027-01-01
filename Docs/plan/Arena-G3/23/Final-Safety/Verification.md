# G3-23 final reachable safety verification

1 January 2027 · main · Unity 6000.3.23f1 · [Decision](../../../Arena-G3-Decisions.md) · [Plan](../../../Arena-G3-Improvements.md) · [Disposition and measurements](Matrix.md) · [Exact filters and XML cases](Filters.txt) · [Previous gate](../Remaining-Safety/Verification.md)

**Hold rollout.** G3-23 remains open and next. Explosive stays disabled. Overall 22/72, Phase A 4/4, B 7/7, C 11/13. Verified modifiers and enabled production modifiers both remain 7/8. No gameplay ruling changed. No G3-24, integrated balance, pressure sweep, device profile or subsequent phase.

A real controller can walk out of both previous attacks and the blast in the obstructed crossing below. The game fails to hold that walk against a new conflict. This finding alone prevents activation. It does not depend on completeness over artificial terrain, a 64,000 Hz simulation or a new interpretation of an approved exception.

## Reproduction and closure criteria

1. Reopen [Pair.json](../Pair.json), seed 392, Ranger, W26 Horde, with SaveShelter, exactly as in [ExplosiveWalk](../../../../../Assets/_Project/Tests/PlayMode/ArenaOpeningTests.Explosive.cs). Use `target-crowd`, 20 Hz and the capped 3 m/s motor. This is a controlled reproduction inside a valid opening. There is no fresh production draw while disabled.
2. Start the player at (−3,0). Admit two ordinary Bullfrogs at (−10.5,0) and (4.5,0). Let both lock that hero. Admit a moving Frog at (−6,.5). Bring Scorpion #4 to the player, wait one frame and apply the genuine lethal hit. Keep the existing cooldown, .4 response and all AI running. The fixture controls positioning and suppresses unrelated automatic shots for isolation. Ordinary play has this roster, room under the arrival cap, a moving quarry, staggered appointments and no exclusion between these chasers. No input-only claim for the precise synchronized coordinates.
3. At +.05 `ArenaExits.Search → TryWalk → Clear` records NoWalk after 35 trials. The other body intersects a reserved approach. The single-leap forward projection does not apply to a perpendicular departure across two approaches. The `passage.Blocks` guard rejects it. A passage obstruction returned in the second actor pass also has no first-blocker watch for that deflection. `Blocks(P + 2Z,.2)` at the original P is false at steps 1, 4, 8, 16 and 20. A new conflict there need not wait. There is no prior walk to fall back to.
4. Use ordinary north stick from the response step. At step 16 P is (−3,1.175). By step 20 the left leaper has already slid to (−4.820607,−.656745). Both land at step 21, P=(−3,1.925). Bite gaps are 2.905186 and 1.925. Neither is inside 1.6. Accepted appears only now. At step 30 P=(−3,3.275), HP loss 0. No forced movement, shielding or intervening hit is required. [Approach](Approach.jpg) and [deflection](Deflection.jpg) show the two stages.
5. The same test without that Frog protects both approaches. One obstructed forward leap also works without changing the prior moves. Neither proves which side a glancing collision with a moving third body will leave open. Merely admitting the nominal lines would lose the observed .694 lateral diversion. Stopping the obstruction changed an actual prior landing in p5. Treating either assumption as a certificate would give false assurance.

**Smallest remaining coupled correction.** Carry the intersecting rental and the two outstanding flight intervals out of the passage pass. For the existing pair only, split the body sweep at first possible controller contact, include the lateral range of a deflected or shortened remainder and keep the departing side protected from the first decision when it clears. Revalidate on separation or change of the blocking rental within a finite budget. A first post-landing retry alone is too late. Keep the immutable flight intents. Verify the same scene with a north guard from step 1, both mirrored offsets, displaced targets, oblique entry, alternate step phases, a new attempted crossing and a staggered second death. Require unchanged first steps, actual landing coordinates, both live bite checks, >2.995 at each payment, rejection of the new conflict and recovery afterwards. Recheck capacity and allocations. No proof of the safe side under moving three-body contact was obtained in this change.

### Other boundaries to verify before release

| Reachable family and control | Specific missing evidence or cause | Minimum follow-up and required check |
|---|---|---|
| A shove already in progress during crouch | `target-shove` shows NoWalk on the first ingested step and LandingUncertain after the 1 m shove finishes. Knockback exists in authored abilities. Exact Ranger setup is controlled. `Committed` knows only residual distance, so it cannot project the start of flight from an unresolved displacement. | Bound the displacement interval from the remaining view slide and its cancellation conditions. Hold the outgoing route while it finishes where possible. Test a new commitment during the first .15, a blocked shove and air entry on the same step. |
| Saved marginal geometry and clock | A validated 1.5 / 2.8 assignment can occur in history. At O `Cleared` rejects the integral and 20 Hz falls short. Some scalar alignments cross the threshold. No verified live saved trajectory under the full .4 for them. The 2.8 **speed** control is a separate synthetic test. | Measure the first and last ingested powered steps for those phases in a frozen-radius opening and a late-clock opening. If the witness survives the reaction rule, reserve the measured interval provisionally with the same deadlines. Test pause/resume and both sides of the threshold. |
| Closely spaced lobs and deferrals | Ordinary tracking and fan users exist. `ThreatensWalk` can provisionally follow one departing centre hit. The opposed synthetic tunnel lacks an open-floor witness. The upper time window still depends on whether the float deadline can stall. | Reproduce an overlapping real fan on a turn, including a delayed release and lead, with the live hero and any decoy. If a valid direction is lost, retain the corresponding fixed shot IDs and check only their contact subintervals. Keep every projectile alive. |
| Wall bend or changing passage under B | At the double wall NoWalk, 2.932866 and 0 establish neither a valid exit nor physical impossibility. On a moving or pivoting route a relevant change can spend the single full retry. | Replay that diagonal with a tangential first input after response, a nearby moving occupant and B while on the skin. If clearance is independently achieved, rebase that particular bend and track the vacated segment. Never replace the earlier guard on a failed check. |

These are limits on extrapolation. The failed guarded crossing is a demonstrated release blocker. The other entries do not turn every conservative refusal into a proven defect.

## Tested revision and scope

Base `e279077f9eea141a44f7f8438662269d7605391f`. Code and test trees from `git write-tree` exclude this evidence and the two plan links. e12 and p9 used `082bd6cdd466c64aa43512d3ed6c13824b16fe26`. The only further source change is the PlayMode assertion at the mixed-step landing. Final tree `11546c1263eaea0e3f8ef6ba8a30f7bcb2ecb914` was used for both p10 and e13.

[Reservation](../../../../../Assets/_Project/Core/Combat/ArenaExits.cs), [trajectory](../../../../../Assets/_Project/Core/Combat/ArenaWalk.cs), [projectile](../../../../../Assets/_Project/Core/Combat/ProjectileSystem.cs), [clock bounds](../../../../../Assets/_Project/Core/Run/ArenaFlow.cs), [Chaser](../../../../../Assets/_Project/Core/Ai/ChaserBehaviour.cs) and [Bulwark](../../../../../Assets/_Project/Core/Ai/BulwarkBehaviour.cs) share the same combat and rental state. No change to the clock increments, authored balance, player input, damage routing, RNG, save format, assets, UI or audio. A genuine death always arms a detached immutable warning at its actual centre, deadline +1.5, radius 2.5 and 150% of raw authored damage for the current rule. Earlier payloads retain their own values. Both slots, kill credit, pre-contact guard, ordinary defenses, defeat, completion and unload retain their original ordering. The active corridor protects future commitments, never moving the player or granting damage immunity.

| Result | Meaning for this release |
|---|---|
| Accepted | The relevant modeled path passed the geometry, body, terrain and prior commitment checks. On genuine deaths `Protection` also checks the controller phase. A later acceptance certifies the remaining path only. |
| NoWalk | Bounded search found no admissible joint path. Retain an earlier active walk if any. This status gives no proof of physical impossibility. |
| TimingUncertain | Keep an active provisional opportunity for an unresolved release, contact or marginal pose. No positive trial admission. Confirm only after the relevant miss or clearance. The synthetic early lane hit and an actual pre-defense contact cannot become a miss retrospectively. |
| LandingUncertain | The local walk and locked approaches stay guarded through flight. No certificate of the landing bite. Confirm the remaining walk after the relevant misses. No intervention in the committed moves. |
| ForcedMotion | Existing compulsory movement prevents an ordinary certificate. Recheck at control return within the original time. No free displacement assumed. |
| GroundAttack | A prior incompatible ground effect prevents new certification. Draw restrictions exclude the fresh combination. No paid warning is withdrawn. |
| Invalid | Invalid geometry, non-finite data or an unusable world sample cannot admit a request. A real skin overhang can guard a provisional inward return using an inset proxy with the error charged. No change to actor or death coordinates. |

## 10. Capacity and allocation measurements

| Exercise | Measured Editor result |
|---|---|
| Joint limits | 40 appointments. 18 live, warned and reserved bodies combined. 32 production shots. 2 detached warnings. 18 + 32 + 2 = 52 rented rings, all returned. |
| Warm genuine pair | Two genuine deaths at 39 and 40, 16 others, 32 hostile shots. Delivery and cancellation, reset and immediate reuse. Including warmup, 258 initial successful pairs and 258 burst events. |
| Changing occupancy | Another 129 successful pairs, total 387. Two successive changes at .1 and .2. 44 candidate evaluations including 7 rechecks, 27 clearance entries, 314 actor commitment checks, 27 terrain calls in the measured cycle. |
| Full stationary pressure | 135 candidates with 1 terrain callback. Separate 64-shot synthetic buffer covers late success at 97, refusal, double clear and recovery. |
| Full moving pressure | Candidate / terrain pairs 106 / 158, 142 / 208 and 143 / 85. Each records 129 refusals and 129 recoveries including warmup. Earlier walk preserved and both deadlines released. Previous worst 206 becomes 208 when the clipped angular interval reaches terrain checks instead of failing blast geometry. |
| Prior passage | Dash plus B 4 / 6, crouch plus B 3 / 4 across both searches with 32 hostile shots. Two approaches address the real opposing Bullfrogs. |
| Measured warm allocations | `AllocationAssert.None`, zero managed bytes in measured loops. 128 repetitions for search, revalidation and rental paths, 64 for rings. No claim about screenshots, setup, initial rendering or device performance. |
| Logged PlayMode searches | 49 samples in p10. Candidate count × occurrences was 1×2, 2×18, 3×1, 6×3, 10×1, 33×10, 34×5, 35×5, 36×1, 40×2, 47×1. Some layouts log several searches. This is a controlled distribution. |

**Finite limits.** Up to 16 full and 16 half-speed rays, 64 turn combinations and 36 tangent intervals. The new analytic return adds one candidate only when both deadlines differ and the reachable cruise inequalities overlap. It resolves `ExitReverseBeforeDeadline`. Moving upper limit is 1 continuation + 1 coast + 8 earlier pivots + 1 direct reverse + 32 rays + 64 turns + 36 intervals + 1 analytic return = 144. Stationary allows 1 continuation, 1 rest, 1 lane, 32 rays, 64 turns, 36 intervals and 1 analytic return = 136. A single-warning melee flank excludes staggered turns. Even counting a separate zero-velocity reversal continuation alongside a stationary continuation gives at most 137. The edge proxy branch stops after its one additional direct check.

The moving no-passage terrain cap is conservatively 1 + 3 + 1 + 8×2 + 3 + 32×2 + 64×3 + 36×2 + 2 = 354. This includes a split wall approach on both a continuation and a direct reverse. Add at most two passage checks per candidate for 642. Stationary with the loose 137 bound costs at most 1 + 4×137 = 549. These are control-flow ceilings. Observed maxima remain 135 stationary, 143 moving and 208 terrain calls.

No repeated full search on an unchanged frame. A batch has one initial search and at most one full retry. Two staggered genuine deaths therefore allow four full searches. Up to 18 first-blocker watches per batch, at most 36 changed-obstruction rechecks per batch including transfers. Each stationary recheck can cost one initial probe, one leg and two passages. Up to 18 ID and overlap checks per eligible pass without a change. Each candidate visits at most 18 actors for commitments and one extra actor pass for a passage, the 32-shot and lane buffers, existing pads and repairs. Across both batches at most 4×144 + 72 = 648 candidate evaluations and 4×642 + 72×4 = 2,856 terrain calls. No per-frame managed collection or runtime object creation for these watches.

## 11. Production composition and switches

| Check | Final result |
|---|---|
| [Arena.asset](../../../../../Assets/_Project/Data/Modes/Arena.asset) | Unchanged and disabled. W16+, relative weight 2, cap 2. Only `enemy.frog` and `enemy.scorpion` at 100. No live enabled draw. |
| All 256 real masks | 128 with Explosive off admitted, 128 with it on rejected. Mechanic registration and admission guard preserved. |
| Candidate catalogs only | 256 masks × waves 1–26 = 6,656 seed 392 plans. W26 arrivals and random cursor preserved. No early assignments, duplicates, excess copies, Hazard or offensive overlap. |
| Frozen data and draws | [Prior candidate examples](../Remaining-Safety/Verification.md#9-production-composition-and-switches) retained. Seed 392 #4 Scorpion and #5 Frog still load while disabled. Historical zero, seven and dormant assignments and Campaign coexistence exercised. |
| Exclusions and quotas | Boss, forced movement, Hazard and offense conflicts. Elite, marked and split-family exclusions. One direct effect per appointment. Compatible defense and sustain, healer and fallback constraints retained. |
| Existing seven | Armored, Haste, Shielded, Regeneration, Berserker with Unyielding, Commander and Enraged pass. |
| Hazard 17/17 | CornerNeedsOnlyAWalk ×4, CancelUnpaidStrikeOnLastKill, FullVolleyRequiresAWalkableExit ×2, AvoidOneLandingAndRejectFourBlockedExits, StrikeIsOneLockedInclusiveLane ×4, StrikeUsesCombatProtection ×3, FourImpactsAreSpacedAndStop, NoRouteNoStrikeAndNewDangerCancels. |

## 12. Unity verification

The CLI reported no ready Soulvail project. No usable relay for this project was available. Graphics batch runs used the pinned 6000.3.23f1 Windows Editor (09d2ecc7fb28), Direct3D 12, an unlocked project and a dedicated capture directory. No other Editor was controlled. The interactive Console was unavailable. The batch logs, compiler diagnostics and fresh XML are the verification sources. The wider selection is warranted because the change affects shared commitment checks, motion, scheduling, snapshot replay and live presentation. Both final filters are the previous broad expressions with all new matching cases included. No full balance sweep.

Counts are total / passed / failed / inconclusive / skipped. [Filters.txt](Filters.txt) gives the UTC submission and actual XML start/end of every invocation, exact expressions, full case lists with multiplicities, earlier case differences and all failed names. Each XML start is later than submission. Every matched case name was checked against its filter. The compile failure has no XML. The final rows alone establish final revision coverage.

| Run | Counts | Evidence or correction |
|---|---|---|
| e0 | 8/0/8/0/0 | Three outside-shape misses, one early turn and four missed openings against the previous search. |
| e1 | No test start | CS0518 with the compiler's missing `IsExternalInit`. Use the supported value record declaration. Confirmed orphaned task lock before removing it. |
| e2 | 308/306/2/0/0 | The late-opening fixture supplied input one tick too late and measured 2.975. Submit input on the tick now able to consume it, preserve the original deadline. |
| e3 | 310/308/2/0/0 | Both registry orders lost the independently verified 12.4° ray. Clip the angular interval. |
| e4 | 310/301/9/0/0 | New phase guard returned U on marginal A geometry. Assert both the same geometric answer and the stricter protection classification. |
| e5 | 328/327/1/0/0 | A prior Aim selected an oblique fallback. Rank departures by outward motion. |
| e6 | 1754/1754/0/0/0 | Intermediate broad run before simultaneous tells, released-shot changes and final passage work. |
| e7 | 334/330/4/0/0 | Earlier tell now guarded, ordinary delayed Frog cancels beyond range, two released centre cases still unprotected. Verify native behavior and track the unresolved orb. |
| e8 | 334/332/2/0/0 | Release controls used a .125 fixture tick. Correct to .05 for the 30-step trace. |
| e9 | 3/2/1/0/0 | Two genuine tells left an avoidable diagonal unguarded. Track both contacts. |
| e10 | 335/335/0/0/0 | Focused pass. Unity exited and wrote fresh XML. The waiting shell stayed alive after shutdown. Verified ownership, stopped that shell only and validated its XML separately. Subsequent runs awaited the Editor PID. |
| e11 | 335/335/0/0/0 | Focused pass including the extended phase check. |
| e12 | 1761/1761/0/0/0 | Broad EditMode check before the final mixed-step PlayMode assertion. |
| p0 | 8/6/2/0/0 | Double wall and mixed slow timing both missed required clearance despite zero HP loss. Keep exact negative measurements and reject positive certification. |
| p1 | 15/14/1/0/0 | Late B consumed the same-step landing observation. Allow the relevant post-drain recheck. |
| p2, p3 | 2/2/0/0/0 and 4/4/0/0/0 | Landing and crossing reruns. |
| p4, p5 | 2/2/0/0/0 each | Real single obstruction and overhang baselines, then first fixes. Comparing movement exposed an unnecessary change to obstruction and route in p5. |
| p6 | 9/9/0/0/0 | Restored natural blocker motion and kept the same edge corridor. Included moving, reverse, stationary overhang and stagger controls. |
| p7, p8 | 2/2/0/0/0 each | Observed combined crossing failure and prolonged shove refusal. The shove expiry now revalidates the route, the coupled deflection remains unguarded. |
| p9 | 82/81/1/0/0 | `ExplosiveWalk("target-mix")` correctly found an A geometric route after the miss but retained U for the last snapshot. New assertion incorrectly required A protection. Check the same positive geometry, the separate U, the two predicted positions, live guard and actual payment independently. |
| **p10 final** | **82/82/0/0/0** | All prior 61 cases plus 21. Includes 65 Explosive walks, 5 fixed exits, Enraged rentals, modifier crowd, menu, combat, warning and teardown. Submitted 20:44:13 UTC, ran 20:44:30–21:01:38. |
| **e13 final** | **1761/1761/0/0/0** | All prior 1,726 XML cases with multiplicity plus 35. Includes 335 focused exit and Explosive controls. Submitted 21:01:45 UTC, ran 21:02:27–21:03:34. |

Both final logs recorded import and script compilation without C# errors or warnings. The licensing client logged entitlement lookup 404s and an unavailable token for updating. Both runs proceeded, produced XML and completed. The nine C# paths passed `dotnet format whitespace --folder --verify-no-changes --include`, 0 of 9 formatted. Git whitespace checks passed.

**Visual checks.** Muted PlayMode on the same opening, including real input, body motion, deadline cues, pool return and unloaded or defeated cleanup. [Earlier six captures](../Remaining-Safety/Verification.md) remain in place. The new [opposed landing](Crossing.jpg), [approach](Approach.jpg), [deflection](Deflection.jpg), [native slide](Slide.jpg) and [overhang](Edge.jpg) are selected 720p frames from p9. They show the opposed bodies landing together, the third body separating the two landings and the perimeter clipping the warning against the wall. Observations of invisible reservation state come from the trace and admission probes only.

## 13. Save integrity

SaveShelter protected real slots and the fixture awaited writes before teardown. Disk-only tests used isolated storage. Compared the complete original file inventory at batch boundaries, excluding the shared test runner output. The dedicated task results were checked directly. No original save or backup was removed.

| Slot | Original and final SHA-256 or presence |
|---|---|
| `arena.json` | `631ADC0E4788768322B1305A72939702BF26819930F89B108413C769C4008708` |
| `profile.json` | `8A50E5A2BEE45670F25F59F6654EFAD9A8BBF9575B64392C9D39FC03DF63A6A6` |
| `run.json` | Absent before and after. The in-test protected Campaign checkpoint was compared byte for byte. |
| Backups | None present before or after. No outstanding shelter. |

**Cleanup.** Verified all 24 XML records against UTC timestamps, filters and actual case names, the five selected image hashes against their staged LFS pointers, table structure and local evidence links. Checked the resolved task folder, creation time, allowed contents, absence of links, exclusive access to each file and absence of an active project lock. Removed 729 temporary files and 15 directories under the dedicated task root, 109,801,890 bytes (104.72 MiB). Including the empty orphaned lock from e1, the task total is 730 files. Verified the task root was gone. Shared caches, runner output, original slots and previous evidence remain in place.
