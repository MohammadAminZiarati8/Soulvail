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
