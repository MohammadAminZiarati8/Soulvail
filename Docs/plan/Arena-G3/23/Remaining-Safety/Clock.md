# Release time and movement

[Run record](Verification.md) · [Disposition](Matrix.md) · [Previous control](../Contract-Correction/Verification.md)

The W26 control can be resolved **before release**. The first frame alone cannot certify every legal clock sequence. The actual warning and both clocks are unchanged.

## 2. Combat clock and timestep verification

Let E be accumulated double Arena elapsed, F the absolute float combat time, d the stored float deadline minus F in double, h the remaining warning and M(x) = max(.0099, .00099x). Each live snapshot contributes a float δ ≤ .05 to E and wave time. EnterFrame uses NextTime. With fl denoting single precision, the update is

    e = E + δ
    k = clamp(fl(F + δ), fl(e − M(e)), fl(e + M(e)))
    F' = clamp(k, fl(F + δ/2), fl(F + fl(1.5δ)))

The snapshot contains the previous movement flush. The lane tests the ingested pose once on F' ≥ deadline, before actor decisions and the next motor flush. Absolute time and the additive windup timer need not cross together. A pause advances neither. Historical admission allows drift up to max(.01, .001E). Passing a validator alone does not establish a naturally produced save.

**Bound from the current state.** For ordinary normal values through the short W26 window, each positive addition has absolute rounding error ≤ u = (max(E,F)+4)/2²⁴ over this interval, including a binade crossing. The upper clamps cannot increase the candidate. The outer lower clamp cannot exceed fl(F+δ). If the inner lower clamp is active it sets a new floor no higher than E+t−M(E)+u since M is nondecreasing. By induction at step n,

    F_n − F − t ≤ max(0, E − M(E) − F) + n u

Here t is the sum of steps. A correction below the inner guard can be charged once. Accumulated historical lag within the guard cannot be charged afresh. Double addition error here is below 10⁻⁹ s. At 323 s, including the two edge-skew controls, d is approximately .9, the deficit at most .00324 and even 1,501 additions cost under .0294. Thus release is later than .867 s for that family. This includes arbitrary mixtures with at least 1 ms steps. Removing the last .05, reaction .4 and the .03 integral ramp still gives >1.16 m south on the open axis. The threshold is .6 + .495 = 1.095. The controller applies updated velocity over each powered step, so the integral is a lower bound here when responding on the first step crossing .4. No inference about sliding, changes of stick or unrelated walls.

ExitClockRelease invokes production NextTime and ArenaScore.Advance. An independent accumulation counts steps, checks the inequality at each prefix and integrates the velocity with the crossing flush excluded. Positive z below denotes distance **south**. The ordinary proxy uses E=323 and F=323−.00465. Dash and damage are outside this calculation.

| E, initial skew | Steps or rate | First crossing in wave s | Ingested south m | Result |
|---|---|---|---|---|
| 323 proxy | 20 / 30 / 60 Hz | .950000 / .933333 / .916667 | 1.625000 / 1.555556 / 1.483333 | Clear |
| 323 proxy | 90 / 120 / 144 / 240 Hz | .911111 / .908333 / .902778 / .900000 | 1.459259 / 1.447221 / 1.420139 / 1.416147 | Clear |
| 323 proxy | Alternating 144 and 20 Hz | .911111 | 1.361439 | Clear |
| 323 proxy | 1 + ((31n+9) mod 50) ms, n starts at 0 | .916000 | 1.464950 | Clear |
| 1 aligned and 323 ±.32299 | Same nine regular and mixed schedules | All cross within warning | All >1.095 | Includes both sides of guard |
| 3600 ±3.599 | 240 Hz, behind then ahead | .866667 / .941667 | 1.316146 / 1.541147 | Different guard recovery |
| 323 proxy | Synthetic 64,000 Hz | .575016 | .435097 | Early contact possible in arithmetic |
| 65536 aligned | 240 Hz | .479167 | .153646 | Ordinary rate, coarse absolute time |
| 2²⁰ aligned | 20 through 240 Hz and both mixtures | No crossing through warning | — | Absolute float can stall |
| 2²⁴ and float.MaxValue | Same schedules | Arm rounds to F | 0 | Already due on next check |

The last four rows are synthetic clock probes. There is no positive production step floor in the clamp. At 323, 1/64000 exceeds half a float ulp and rounds up repeatedly. In a separate RunSession trial from Pair with the same strip, release at +.574672 met z=−.433969 and cost 2. This does not imply a supported 64 kHz display. Float plateaus matter even at ordinary rates very late in combat. These probes include the finite clock extreme without claiming a completed save of that duration. The historical long-clock regressions exercise actual save handling.

**Runtime guard.** ClockLead uses the elapsed guard at the horizon with outward slack, max(0,E−F+M(E+h))+(E+h)/2²². For a state above the upper guard the outer lower step can still carry existing lead forward. Rounding a positive half step up adds at most a full step. Separately, rounding 1.5δ up in the outer clamp can advance almost 3δ. The lower pose bound is max(0,max(d/3.000001,d−lead)−.05). For positive nonstalled half-step increments, rounding down to one ulp just below 1.5 ulps can advance only about δ/3. Sweep through 3d+.05, or the entire remaining path if even the half-step at 240 Hz can disappear at that magnitude. This last test covers measured frame rates. An arbitrarily small step can still stall earlier. It is not a universal proof for unrestricted sub-ulp histories. No cap or floor was added to the combat simulation.

## 3. Panther lane and body timing

Pair, Ranger, seed 392, W26. Controlled real kill of #4 at O, hero at rest, Panther at (−5,0), +X, .90 s windup, 12 m × .6 m half-width, 24 m/s dash. The attack and hero use independent clocks. Aim, lane owner, cooldown, release, travel and damage remain live.

1. Begin with TimingUncertain and the full nominal south route to −3.21. Keep both that route and the unobstructed dash passage clear. A trial request cannot succeed on that basis.
2. Before each LaneSystem.Tick compare **every remaining pending hero strip** with the whole remaining reserved sweep starting one maximum snapshot step back. As soon as no intersection remains, release now or later cannot catch that walk. No forecast of accumulated drift is needed. A conflicting release latches the uncertainty. Spending or removing the strip next frame gives no pass. Before, exactly on and after a .6 boundary release the debit was 0 / 2 / 0. No second hit.
3. If B arrived while provisional A was live, keep A on failure. When the strip clears, try one joint extension from the ingested pose and motor using the original deadlines. Unchanged controlled, remote and spent-lane cases retain their ordinary results. Proof concerns the reserved walk. A player may leave it.

| Real controller control | Combat seconds to lane, z at release | Closest body m | z at last impact, HP loss |
|---|---|---|---|
| 20 Hz | .949768, −1.625 | 2.233971 | −3.275, 0 |
| 30 Hz | .933105, −1.555556 | 2.164814 | −3.255556, 0 |
| 60 Hz | .916443, −1.483333 | 2.142688 | −3.233334, 0 |
| 120 Hz | .908112, −1.447222 | 2.081851 | −3.222223, 0 |
| 20 Hz, #5 simultaneous at (0,2.5) | .949768, −1.625 | 2.233971 | −3.275, 0 |
| 20 Hz, #5 +.25 at (−.212055,2.048894) | .949768, −1.625 | 2.233971 | −4.025, 0 |

F opened at 323.044647. At 20 Hz step 17 (+.85) already clears with the full .05 lookback. Step 18 enters Dash, step 19 shows the body still at −5 on ingestion and pays the strip. Its travel then flushes. Pause and resume preserve the deadlines. At all four rates the test requires Accepted before release, protected placement, operating dash, both expiry and cleanup.

The [earlier image](../Contract-Correction/Lunge.jpg) shows the equivalent single crossing. See [the double warning](LungePair.jpg) for the new reservation. The independently early release above prevents a blanket initial promotion. Crossing trajectories, other flyers and historical stalls still need the checks listed in the [matrix](Matrix.md).
