# Analysis of Soulvail — round 2

_Written by Auto Meta Harness from the session's structured output._

## Summary

Soulvail is a top-down, auto-aim action roguelite for Android developed in Unity. It already has playable campaigns, hero selection, in-run skill trees, character specializations, combat companions and local progression. Beastmaster currently has one implemented specialization, Packleader, and two empty specialization slots. The confirmed change is to add Axe Master as Beastmaster's second specialization, including all six documented skills, twenty ranks, combat effects, progression, visual feedback and save compatibility. Development uses the existing dev branch and targets Unity Editor review. No further owner decisions are needed.

## Personas

- **Beastmaster player** — Plays campaign runs with Beastmaster and chooses between the companion-focused Packleader path and the offensive Axe Master path.
- **Game owner and playtester** — Reviews the new specialization in Unity Editor, evaluates combat feel and verifies progression and compatibility with existing gameplay.

## Functional requirements

- **FR-1** (must) Axe Master specialization — Add Axe Master as the second specialization of the existing Beastmaster character, following Docs/Characters.md section 3.7 and the owner's R1-Q1 answer. Retain Packleader as the first path and leave Apex Bond unavailable.
- **FR-2** (must) Existing Beastmaster identity — Preserve Beastmaster's existing unlock conditions, character selection, paired returning axes, Mark mechanic, Hound, Wild Swap, Bond Barrier and nine base skill-tree nodes. Axe Master adds no animal and retains the original Hound's abilities.
- **FR-3** (must) Specialization selection — Offer Axe Master alongside Packleader in the existing skill-tree path selection. Players can preview Axe Master before level 11 and confirm it from level 11 onward without spending a skill point or completing the base tree first.
- **FR-4** (must) Exclusive choice for each run — Expected of the kind: A specialization choice defines the current run. Choosing Axe Master excludes other paths for that run and retains previously learned base skills. A fresh run permits a new choice.
- **FR-5** (must) Six skills and twenty ranks — Provide Long Arc, Hurl, Splitter, Battle Rhythm, Whirling Axes and Axe Storm with 4, 4, 3, 3, 3 and 3 ranks respectively. Their unlock levels are 11, 11, 14, 14, 17 and 20. Each successive rank costs one banked skill point and requires the preceding rank of that skill. All twenty ranks must be obtainable by level 30.
- **FR-6** (must) Long Arc — Provide a four-rank passive at level 11. Rank 1 increases ordinary axe range by 1 m. Rank 2 adds a 0.3-second spinning hover at each axe's turning point that hits every eligible enemy within 1.5 m once more. Rank 3 increases the total range bonus to 2 m. Rank 4 extends the hover to 0.5 seconds and delivers two hover hits. Automatic targeting must make the extended range usable.
- **FR-7** (must) Hurl — Provide a four-rank active at level 11. Launch a great axe toward the densest enemy group. It travels 10 m, spins for 1.5 seconds in a 2 m radius, deals four hits of 1× weapon damage and returns, damaging enemies on the return journey. Rank 2 increases damage by 25%, rank 3 increases the radius to 2.5 m and rank 4 reduces the cooldown from 10 to 8 seconds. Auto-cast when at least three enemies are in range.
- **FR-8** (must) Splitter — Provide a three-rank passive at level 14. Every fifth ordinary paired throw becomes a heavy throw dealing 2× damage and knocking light enemies back 1 m. Rank 2 changes the frequency to every fourth throw. Rank 3 changes the frequency to every third throw and the damage multiplier to 2.5×. Count each successful paired throw once.
- **FR-9** (must) Battle Rhythm — Provide a three-rank passive at level 14. Each qualifying axe kill grants 5% additional throw rate for 3 seconds and refreshes the duration. The maximum stack count is three, four and five respectively. Expiry removes the temporary bonus without affecting other attack-speed modifiers.
- **FR-10** (must) Whirling Axes — Provide a three-rank active at level 17. Beastmaster spins for 1.5 seconds while retaining full movement speed, wielding an axe in each hand. Ordinary throws pause during the spin. Deal three hits of 0.8× weapon damage to each eligible enemy within 2 m and push light enemies outward to 2.5 m. Rank 2 increases the hit count to four. Rank 3 reduces the cooldown from 12 to 9 seconds. Auto-cast when at least two enemies are within 2.5 m.
- **FR-11** (must) Axe Storm — Provide a three-rank active at level 20 with a 30-second cooldown. Rank 1 grants 100% additional attack speed for 6 seconds, doubling throw rate and axe flight speed while retaining the two ordinary axes. Rank 2 extends the duration to 8 seconds. Rank 3 also increases axe damage by 30% during Axe Storm. Auto-cast when at least one enemy is in range. Restore the appropriate underlying statistics when the effect ends.
- **FR-12** (must) Returning axe combat rules — Retain simultaneous paired throws, stationary ordinary attacks, homing returns to the moving Beastmaster, the requirement that both ordinary axes return before another pair launches, outbound cover interception and return travel through cover. Preserve the ordinary limit of three distinct enemies per pass and one hit per enemy per pass. Long Arc's documented hover strikes are additional hits. Hurl is a separate active ability. One unit of weapon damage means a single axe pass, based on 6 damage before existing level and skill modifiers.
- **FR-13** (must) Automatic and manual skill use — Expected of the kind: Learned active skills participate in automatic combat and support manual casting. Default Hurl, Whirling Axes and Axe Storm to Auto. Respect their individual triggers, cooldowns and the existing shared minimum 0.5-second interval between automatic casts, including Pounce. Preserve manual casting, existing skill toggles and cooldown behavior when switching between modes.
- **FR-14** (must) Skill information and progression feedback — Expected of the kind: Players can understand the specialization before choosing it and see what each rank grants. Provide readable path and skill names, descriptions, icons, rank indicators, unlock levels, learning availability and maximum-rank states through the existing skill tree. Supply the game's existing English and pseudo-localization coverage.
- **FR-15** (must) Battle HUD integration — Expected of the kind: The existing battle HUD reflects learned actives and passives, cooldowns, readiness, automatic casting state and temporary effects. Preserve tap-to-cast and long-press-to-toggle behavior. Communicate Battle Rhythm stacks and remaining duration, and Axe Storm's active duration.
- **FR-16** (must) Axe Master visual identity — Give Axe Master its documented bright cyan axe edges and cyan spin trail. Make heavy throws, turning-point hover strikes, Hurl, Whirling Axes and Axe Storm recognizable during combat. Preserve the existing player and enemy color distinctions and the readability of hostile attack warnings.
- **FR-17** (must) Combat compatibility — Integrate Axe Master with movement, targeting, cover, existing damage modifiers, Mark, Hound targeting, enemy eligibility, crowd-control restrictions, boss defenses and phases, kill credit, XP and stage rewards. Preserve the existing four-second Mark behavior for qualifying axe hits and the restrictions on displacing enemies that are not light.
- **FR-18** (must) Local progress and continuation — Expected of the kind: Preserve existing local profiles and saved runs. Continuing a checkpoint with purchased Axe Master ranks restores the correct path, ranks, permanent effects, appearance and supported manual skill selections exactly once. Preserve the current behavior in which continuing after a path choice with no purchased ranks can reopen selection. Follow existing checkpoint semantics for temporary combat state.
- **FR-19** (must) Run lifecycle — Expected of the kind: Axe Master works through ordinary play, pause, skill-tree viewing, stage changes, defeat, campaign completion and subsequent runs. Pausing suspends gameplay timers. Temporary effects and active abilities settle correctly at existing lifecycle boundaries. No previous run leaves residual bonuses, projectiles or visual effects.
- **FR-20** (must) Campaign availability — Make Axe Master available wherever the existing Beastmaster specialization system is supported, including Jungle and Sunscar. Retain the existing Beastmaster unlock through defeating the Apex or spending 5,000 Shards. Introduce no separate purchase or persistent unlock requirement for Axe Master.
- **FR-21** (must) Unity Editor playtesting — The game owner can select Beastmaster, reach the specialization choice, learn all twenty ranks and exercise the six skills through Unity Editor using the existing game and development Test Start capabilities. The complete feature must be playable through the ordinary run flow.
- **FR-22** (must) Preserve existing paths and heroes — Keep Packleader fully functional, leave the third Beastmaster card unavailable and preserve Ranger specializations and other existing characters. Existing regression expectations must distinguish the newly available Axe Master card from the remaining unavailable card.
- **FR-23** (should) Balanced specialization — Axe Master should provide a viable offensive alternative to Packleader across ordinary encounters and bosses. Increased range, hover duration and attack speed should work together without making upgrades counterproductive or creating unintended permanent bonuses.
- **FR-24** (wont) Unrelated product expansion — Exclude Apex Bond, additional heroes, new campaigns, unrelated gameplay changes, new progression economies, store publishing, Google Play integration, server development and new online services from this change.

## Non-functional requirements

- **Project baseline** — Use the existing dev branch as the development baseline. The repository's .git/HEAD identifies refs/heads/dev. The supplied requirements supersede earlier project-specific workflow rules.
- **Existing environment** — Retain the existing Unity project and established dependencies. ProjectSettings/ProjectVersion.txt identifies Unity 6000.3.23f1. Packages/manifest.json records the current dependencies and Unity Test Framework.
- **Compatibility** — Maintain compatibility with existing character and skill identifiers, local profiles, saved runs, campaign content and supported controls. Preserve the established behavior of unrelated heroes and specializations.
- **Performance** — Maintain responsive mobile combat during dense encounters and maximum-rank ability combinations. Avoid unbounded accumulation of projectiles, effects, temporary bonuses or combat state.
- **Visual readability** — Preserve the game's landscape presentation and established color language. Axe Master effects must remain recognizable at mobile scale without obscuring hostile attack warnings or important HUD information.
- **Reliability** — Handle interrupted abilities, missing targets, defeated enemies, fallen companions, stage transitions, pause and resume without invalid state, duplicate damage rewards, stranded axes or permanent temporary bonuses.
- **Localization** — Keep new player-facing text compatible with the existing English and pseudo-localization tables and the established text presentation.
- **Verification** — Cover specialization selection, all ranks, combat interactions, automatic and manual casting, existing-path compatibility and continuation using the established Unity NUnit EditMode and PlayMode testing environment. Verify the complete feature through Unity Editor gameplay.
- **Local operation** — The feature must operate within the existing local game environment without requiring a network connection, external account, hosted service or commercial provider.
- **Delivery boundary** — Deliver the feature for development-stage Unity Editor review. Publishing, Android release signing, hosting, operational alerts and production deployment are outside this request.
- **Owner involvement** — The specialization choice is settled. Use the documented requirements and reasonable implementation judgment after the interview, without introducing discretionary approval checkpoints.

## Contradictions

- **Specialization choice resolved** — Round 1 identified Axe Master and Apex Bond as alternative interpretations of the requested class. The owner's R1-Q1 answer explicitly selects Axe Master, resolving the ambiguity.
- **Outdated character documentation** — Docs/Characters.md section 3.6 describes Beastmaster as designed but unbuilt. Assets/_Project/Data/Characters/Beastmaster.asset, Assets/_Project/Data/Paths/Packleader.asset, existing tests and Docs/plan/PROGRESS.md establish that Beastmaster is already playable. The current implementation resolves this discrepancy.
- **Existing unavailable-path expectation** — Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs currently expects both remaining Beastmaster cards to be disabled and marked Coming soon. The confirmed addition makes the second card available and leaves only the third unavailable.

## Risks

- Long Arc extends flight distance and introduces a fixed hover while the current combat system requires both axes to return. These interactions could reduce practical attack frequency or weaken Axe Storm if handled incorrectly.
- The current 8 m targeting acquisition range is separate from weapon range. Increasing flight distance alone would leave Long Arc's additional reach inaccessible to automatic targeting.
- Overlapping Swift Hands, Battle Rhythm, Splitter and Axe Storm can produce incorrect stacking, damage attribution or persistent bonuses if their individual durations and effects are not respected.
- The transition between ordinary axes in flight and Whirling Axes could duplicate or strand axes or interrupt the player's movement.
- The existing save system derives paths from purchased rank identifiers. Incompatible identifiers or replayed bonuses could damage continuation behavior.
- The current development Test Start feature uses ordinary local progress and checkpoints, so Editor playtesting can affect saved progress.
- Docs/plan/PROGRESS.md reports that the EditMode suite was not run during its last recorded verification and that PlayMode continuation coverage was missing. No fresh test execution was performed during this requirements interview.
- The archived Auto Meta Harness history files were unavailable, limiting verification of earlier owner decisions.

## Assumptions

- The owner's R1-Q1 answer definitively selects Axe Master. Apex Bond remains unavailable.
- Docs/Characters.md sections 3.5–3.7 supply the specialization specification. Existing game code and authored content establish current behavior where older descriptive passages are outdated.
- The complete documented Axe Master kit and its visual identity are included without a separate content purchase or account requirement.
- Long Arc's rank 3 range increase is a total bonus of 2 m. Hover hits occur at the actual turning point, including an early turn caused by cover.
- One successful paired ordinary throw counts once toward Splitter. Both axes receive the heavy-throw benefit. Hurl is a distinct active and does not increase the ordinary carrying limit or advance Splitter.
- Battle Rhythm counts qualifying kills caused by Beastmaster's axe attacks and abilities once per defeated enemy. Companion kills do not contribute.
- Axe Storm doubles the underlying attack cadence and flight speed while preserving the two-axe return condition and Long Arc's documented hover behavior. Existing attack-speed bonuses remain effective.
- The existing checkpoint semantics remain intact. Assets/_Project/Tests/Core/Progression/PathFlowTests.cs establishes that continuing after choosing a path without buying its first rank can reopen the choice.
- The existing Boot, Menu and Run scenes, hero selection, pause flow and local progression already satisfy the surrounding game conventions. The owner's instruction to do only the requested work excludes redesigning or rebuilding them.
- The genre comparison uses Archero and Vampire Survivors as references for in-run skill combinations, repeatable runs and readable progression. Their commercial features and unrelated mechanics are outside scope. Sources are https://play.google.com/store/apps/details?id=com.habby.archero and https://play.google.com/store/apps/details?id=com.poncle.vampiresurvivors.
- The owner explicitly states 'no google play or server here' and 'at the end i will check this new feature in unity'. No domain, DNS, publishing account, signing identity, hosting provider or operational messaging decision is needed.
- The previous archive directory exists, but its requirements.final.md, decisions.md and progress.md files were absent when inspected. No additional archived decisions could be recovered.
- The human-readable round file was not written before the previous turn was interrupted. This response supplies the corrected structured output only, as requested.

## Glossary

- **Beastmaster** — The existing playable hero who throws returning axes and fights alongside a Hound.
- **Path** — An in-run character specialization available from level 11.
- **Axe Master** — The confirmed second Beastmaster specialization, focused on returning axes and offensive abilities.
- **Packleader** — The existing Beastmaster specialization that expands and strengthens the animal pack.
- **Apex Bond** — The documented third Beastmaster specialization, which remains outside this change.
- **Weapon damage** — For Beastmaster, the damage of one axe pass, based on 6 damage before level and skill modifiers.
- **Paired throw** — One ordinary attack in which Beastmaster launches both carried axes together.
- **Mark** — A four-second designation refreshed by axe hits that influences companion targeting.
- **Wild Swap** — Beastmaster's movement ability that exchanges positions with the Hound or assists its rescue.
- **Rank** — One purchasable level of a specialization skill.
- **Auto-cast** — Automatic activation of a learned skill when its trigger, cooldown and shared timing conditions permit.
- **Run** — A gameplay session whose temporary character progression ends on completion or defeat.
- **Shard** — The existing persistent in-game currency used for character unlocks.
- **Test Start** — The existing development feature that starts a selected stage with experience and unspent skill points corresponding to earlier stages.

## Questions

No open questions.
