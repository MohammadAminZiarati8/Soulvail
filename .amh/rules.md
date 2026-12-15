# Project rules

Rules and architecture decisions set during the work. Every later session, on every AI, follows them after the user's words and the convention files. Written by Auto Meta Harness only: a task reports the rules it set in its TaskReport (`rules`).

## R1

- Rule: Use trigger.eligibleEnemiesInAxeRange and trigger.eligibleEnemiesWithin2_5m with .below or .atLeast suffixes for Axe Master comparisons. SkillRow appends the authored threshold.
- Why: Keeps eligible-target comparisons distinct from existing trigger conditions and avoids duplicating thresholds in translated text.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDKF` on ChatGPT (gpt-6.3-astra) at 2026-12-14T20:37:38.700Z

## R2

- Rule: Pass stack count then remaining seconds to ui.hud.battle-rhythm, remaining seconds to ui.hud.axe-storm, and total cooldown seconds to ui.skills.cooldown.
- Why: Keeps HUD timers and Skills cooldowns consistent across English and Pseudo.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDKF` on ChatGPT (gpt-6.3-astra) at 2026-12-14T20:37:38.700Z

## R3

- Rule: Route qualifying axe contacts through the run's AxeSystem.HitResolver.Resolve using the appropriate AxeHitKind and damage before Cleaving Return. Only the resolver's confirmed kill callback attributes axe kills.
- Why: Keeps enemy defenses, Mark refresh, ordinary return modifiers and kill attribution consistent across ordinary throws and Axe Master skills without duplicating reward settlement.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDKN` on ChatGPT (gpt-6.3-astra) at 2026-12-14T21:09:10.709Z

## R4

- Rule: Use AxeSystem.Recall() when Whirling Axes abandons ordinary flights. Use AxeSystem.Clear() for stage and run cleanup.
- Why: Recall preserves earned Splitter cadence progress while lifecycle cleanup resets it.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDKQ` on ChatGPT (gpt-6.3-astra) at 2026-12-14T21:42:47.850Z

## R5

- Rule: Construct BattleRhythm with the run's PlayerStats and StatusBoard. Pass OnAxeKill to AxeSystem, call Tick(State.Time) before combat after the existing status tick, and call Reset() at stage transitions and run end. Read Stacks and RemainingSeconds for the effect identified by BattleRhythm.StatusKey (status.battle-rhythm).
- Why: Keeps kill attribution, modifier expiry and HUD timing synchronized with simulated gameplay time without double-aging statuses or persisting temporary stacks.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDKR` on ChatGPT (gpt-6.3-astra) at 2026-12-14T21:54:13.778Z

## R6

- Rule: Use AxeSystem.IsWhirling to gate ordinary weapon processing while Whirling Axes owns the pair. Advance WhirlingAxesHandler.Tick(dt) once per simulated step after the player position is refreshed and before new automatic casts. Read WhirlingAxesHandler.State for the active flag, position and elapsed seconds.
- Why: Prevents phantom ordinary weapon cycles and keeps spin damage and presentation synchronized with simulated movement.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDM1` on ChatGPT (gpt-6.3-astra) at 2026-12-14T23:05:30.903Z

## R7

- Rule: Attach AxeStormHandler to the run's StatusBoard before casting. Call ExpireBeforeCombat() after advancing the simulated clock and Clear() before discarding timers. Read State and AxeStormHandler.StatusKey (status.axe-storm) for presentation.
- Why: Keeps the speed modifier, status and expiry synchronized through combat and interruption.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDM2` on ChatGPT (gpt-6.3-astra) at 2026-12-14T23:14:40.800Z

## R8

- Rule: Apply AxeStormHandler.DamageMultiplierAt(now) exactly once per qualifying axe contact. Keep launch damage unchanged and derive flight speed solely from AxeSystem.PaceFactor. AxeStormDefinition supplies six base seconds, with flat upgrades of 2 AxeStormExtraSeconds and 0.30 AxeStormDamageBonus.
- Why: Preserves hit-time damage across activation and expiry while preventing double application of speed or damage.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDM2` on ChatGPT (gpt-6.3-astra) at 2026-12-14T23:14:40.800Z

## R9

- Rule: Clear Continue exactly once per run on PlayerDied or ModeFinished, updating SavedRun before the serialized disk clear. RunEnded or Quit alone preserves the checkpoint.
- Why: Ordinary scene teardown also publishes RunEnded. Clearing on that event would prevent players from resuming unfinished campaigns.
- Set by: task `01M9TW3N9JPP3Q94TD2B0NKDMS` on ChatGPT (gpt-6.3-astra) at 2026-12-15T05:35:38.355Z
