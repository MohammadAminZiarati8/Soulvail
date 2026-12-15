# Analysis of Soulvail — round 1

_Written by Auto Meta Harness from the session's structured output._

## Summary

Soulvail is a top-down, auto-aim action roguelite for Android, developed in Unity. It already has playable campaigns, hero selection, in-run skill trees, character specializations, combat companions and local progress saving. Beastmaster currently has one implemented specialization, Packleader, and two documented but unimplemented alternatives, Axe Master and Apex Bond. The requested change is to add exactly one of these specializations, using the existing dev branch and delivering a playable feature for Unity Editor review. Axe Master is recommended because the project's roadmap identifies it as the next Beastmaster path.

## Personas

- **Beastmaster player** — Plays campaign runs with the Beastmaster and chooses a specialization that changes how the character fights.
- **Game owner and playtester** — Reviews the new specialization in Unity Editor, evaluates its combat feel and verifies its interaction with existing gameplay.

## Functional requirements

- **FR-1** (must) One additional Beastmaster specialization — Add exactly one new specialization to the existing Beastmaster character. Use the selected design from Docs/Characters.md section 3.7. Axe Master is the recommended default, with Apex Bond as the alternative.
- **FR-2** (must) Existing Beastmaster identity — Preserve the Beastmaster's character selection, existing unlock conditions, returning axes, Mark mechanic, Hound, Wild Swap, Bond Barrier and nine base skill-tree nodes. The new specialization builds on these abilities.
- **FR-3** (must) Specialization selection — Make the new specialization available alongside Packleader in the existing skill-tree path selection. Players can preview its skills before level 11 and confirm their choice from level 11 onward without spending a skill point or completing the base tree first.
- **FR-4** (must) Exclusive choice for each run — Expected of the kind: A specialization choice defines the current run. Choosing the new path excludes Packleader and the remaining unimplemented path for that run, while retaining previously learned base skills. A fresh run permits a new choice.
- **FR-5** (must) Six skills and twenty ranks — Follow the documented Beastmaster progression of six skills with 4, 4, 3, 3, 3 and 3 ranks, unlocking at levels 11, 11, 14, 14, 17 and 20 respectively. Each rank costs one banked skill point. All twenty ranks must be obtainable by level 30.
- **FR-6** (must) Documented specialization abilities — Deliver the complete six-skill kit of the selected specialization, including all rank effects, targeting rules, durations, damage, cooldowns and triggers specified in Docs/Characters.md section 3.7. Axe Master comprises Long Arc, Hurl, Splitter, Battle Rhythm, Whirling Axes and Axe Storm. Apex Bond comprises Deep Bond, Maul, Shared Blood, Challenge, Last Stand and Apex Form. Only the selected kit is in scope.
- **FR-7** (must) Axe Master combat behavior — If Axe Master is selected, extend axe range and turning-point damage through Long Arc, introduce Hurl's returning great axe, empower periodic paired throws through Splitter, stack temporary throw-rate bonuses through Battle Rhythm, provide the mobile close-range spin of Whirling Axes and temporarily double throw and flight speed through Axe Storm. Preserve the two ordinary axes and the base Hound. Apply all documented rank upgrades and numerical values.
- **FR-8** (must) Apex Bond combat behavior — If Apex Bond is selected, strengthen the existing Hound through Deep Bond, provide Maul's rapid bites, Shared Blood's healing, Challenge's temporary enemy attraction and protection, Last Stand's stage-limited survival and Apex Form's temporary transformation. Preserve the documented boss exceptions, rescue behavior, rank upgrades and numerical values.
- **FR-9** (must) Automatic and manual skill use — Expected of the kind: Learned active skills participate in the existing automatic combat system and support manual casting. Use the selected path's documented triggers, default each active to Auto and preserve the shared minimum 0.5-second interval between automatic casts, including Hound abilities.
- **FR-10** (must) Skill information and progression feedback — Expected of the kind: Players can understand the specialization before choosing it and see what each rank grants. Provide readable names, descriptions, icons, rank indicators, unlock levels, learning availability and maximum-rank states through the existing skill tree.
- **FR-11** (must) Battle HUD integration — Expected of the kind: The existing battle HUD reflects learned actives and passives, cooldowns, readiness, automatic casting state and relevant temporary effects. Players retain tap-to-cast and long-press-to-toggle behavior.
- **FR-12** (must) Recognizable specialization visuals — Give the selected path its documented visual identity and readable combat feedback. Axe Master uses bright cyan axe edges and a cyan spin trail. Apex Bond uses enlarged glowing cyan bone plates and the Apex's broken fang on the Hound's collar. Make new ability effects distinguishable from enemy attack warnings.
- **FR-13** (must) Combat compatibility — Integrate the specialization with existing movement, targeting, cover, enemy eligibility, Mark, damage modifiers, crowd-control restrictions, boss phases, kill rewards and stage transitions. Preserve existing behavior wherever the selected path does not explicitly change it.
- **FR-14** (must) Local progress and continuation — Expected of the kind: Preserve existing local profiles and saved runs. Continuing a run with learned specialization ranks restores the correct path, ranks, effects, appearance and supported skill settings without duplicating bonuses. Follow the existing checkpoint behavior for choices with no purchased ranks.
- **FR-15** (must) Run lifecycle — Expected of the kind: The new specialization works through normal play, pause, skill-tree viewing, stage changes, death, campaign completion and subsequent runs. Temporary effects expire correctly, stage-limited effects reset at the appropriate boundary and previous runs leave no residual bonuses.
- **FR-16** (must) Existing campaign availability — Make the new specialization usable wherever the existing Beastmaster and its path system are available, including Jungle and Sunscar. Retain the current hero unlock requirements and avoid introducing a separate purchase or progression requirement for the path.
- **FR-17** (must) Unity Editor playtesting — The game owner can select Beastmaster, reach the specialization choice, learn and exercise all six skills and evaluate the resulting gameplay in Unity Editor using the existing development playtesting capabilities.
- **FR-18** (must) Preserve existing paths and heroes — Keep Packleader fully functional, leave the unselected Beastmaster path unavailable and preserve Ranger specializations and other existing characters. Existing regression expectations must distinguish the newly available path from the remaining unavailable card.
- **FR-19** (should) Balanced specialization — The new path should provide a viable alternative to Packleader across ordinary encounters and bosses without making the base Beastmaster obsolete, creating unintended permanent bonuses or removing meaningful combat risk.
- **FR-20** (wont) Unrelated product expansion — Exclude the other unselected specialization, additional characters, new campaigns, unrelated gameplay changes, store publishing, Google Play integration, server development and new online services from this change.

## Non-functional requirements

- **Project baseline** — Use the existing dev branch as the development baseline. The repository's current HEAD was confirmed as refs/heads/dev. The supplied requirements supersede earlier project-specific workflow rules.
- **Existing environment** — Retain the existing Unity project and its established dependencies. ProjectSettings/ProjectVersion.txt identifies Unity 6000.3.23f1. Packages/manifest.json records the project's current packages.
- **Compatibility** — Maintain compatibility with existing game content, character identifiers, saved profiles, saved runs and supported controls. Avoid unrelated changes to existing gameplay.
- **Performance** — Maintain responsive mobile combat during dense encounters and maximum-rank ability combinations. Avoid unbounded accumulation of projectiles, effects, temporary bonuses or companion state.
- **Visual readability** — Preserve the game's landscape presentation and established color language. The new specialization's effects must remain recognizable at mobile scale without obscuring hostile attack warnings.
- **Reliability** — Handle interrupted abilities, missing targets, defeated enemies, fallen companions, stage transitions, pause and resume without leaving invalid or duplicated gameplay state.
- **Verification** — Cover the selected specialization's progression, ranks, combat rules, existing-path compatibility and continuation behavior using the established Unity NUnit EditMode and PlayMode testing environment. Verify the feature through Unity Editor gameplay.
- **Local operation** — The feature must work through the existing local game environment without requiring a network connection, external account, new hosted service or commercial provider.
- **Delivery boundary** — Deliver the feature for development-stage Unity Editor review. Publishing, Android release signing, hosting, operational alerts and production deployment are outside this request.
- **Owner involvement** — Resolve material owner-dependent scope questions during the interview. After the interview, use the documented requirements and reasonable implementation judgment without introducing discretionary approval checkpoints.

## Contradictions

- **Meaning of the requested new class** — The user requests one new Beastmaster class without naming it. Docs/Characters.md section 3.7 describes both Axe Master and Apex Bond as distinct unimplemented specializations. The roadmap favors Axe Master, but the owner's intended choice remains open.
- **Outdated character documentation** — The heading in Docs/Characters.md section 3.6 describes Beastmaster as designed but unbuilt. Current character assets, Packleader content, tests and Docs/plan/PROGRESS.md establish that Beastmaster is already playable. Existing implementation evidence resolves this discrepancy.
- **Existing unavailable-path expectation** — The current Packleader authoring tests require two unavailable specialization cards. Adding the requested specialization changes that expectation to one remaining unavailable card.

## Risks

- The two documented specializations produce substantially different gameplay. Choosing the wrong one would deliver the wrong feature.
- Docs/Characters.md still describes Beastmaster as unbuilt, although Assets/_Project/Data/Characters/Beastmaster.asset and Assets/_Project/Data/Paths/Packleader.asset establish that it is already implemented.
- Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs currently expects both remaining Beastmaster cards to be disabled and marked Coming soon. That expectation conflicts with the requested addition.
- Axe Master's longer range and turning-point hover interact with the current targeting range and the requirement that both ordinary axes return before another paired throw. Incorrect interactions could make upgrades reduce attack effectiveness.
- Apex Bond's Challenge and transformation introduce exceptions to ordinary companion targeting and survival behavior. Incorrect handling could affect boss encounters, rescue or stage transitions.
- The existing save system derives a path from purchased rank identifiers. Incompatible identifiers or replayed bonuses could damage continuation behavior.
- The existing development Test Start feature uses ordinary local progress and checkpoints, so editor playtesting can affect saved progress.
- Docs/plan/PROGRESS.md reports that the EditMode suite was not run during its last recorded verification and that PlayMode continuation coverage was missing. No fresh test execution was performed during this requirements interview.
- The archived Auto Meta Harness history files were unavailable, limiting verification of earlier owner decisions.

## Assumptions

- The user's phrase 'a new class to our beastmaster character' means one additional in-run specialization. The existing Beastmaster already occupies its own hero slot and has two empty specialization slots.
- Axe Master is the recommended default because Docs/plan/ROADMAP.md lines 89–90 explicitly lists Axe Master as the second Beastmaster path and Apex Bond as the third.
- Docs/Characters.md sections 3.5–3.7 supply the gameplay specification. Current game code and authored content establish existing behavior where older descriptive passages are outdated.
- The selected path includes the complete documented ability kit and its visual identity, with no separate content purchase or account requirement.
- For Axe Master, one paired throw counts as one throw for Splitter. Hurl is a distinct skill and does not increase the ordinary two-axe carrying limit. Additional range must be usable by automatic targeting.
- For Apex Bond, bonuses apply to the existing primary Hound. Existing companion survival rules continue unless a documented specialization effect explicitly overrides them.
- Existing checkpoint semantics remain intact. PathFlowTests.cs establishes that continuing after choosing a path without buying its first rank can reopen the choice.
- The existing Boot, Menu and Run scenes, pause flow and local progression already satisfy the surrounding game conventions. The user's instruction 'do not anything more than what i have asked you' excludes redesigning or rebuilding them.
- The user explicitly states 'no google play or server here' and 'at the end i will check this new feature in unity'. No domain, DNS, publishing account, signing identity, hosting provider or operational messaging decision is needed.
- The previous archive directory exists, but its requirements.final.md, decisions.md and progress.md files were absent when inspected. No earlier answers could be recovered from those files.
- No new external provider, paid asset service or market-specific integration is assumed. The requested feature is local gameplay development.
- The requested human-readable round file was not written before the previous turn was interrupted. This response supplies the corrected structured output only, as requested.

## Glossary

- **Beastmaster** — The existing playable hero who throws returning axes and fights alongside a Hound.
- **Path** — A character specialization selected during a run from level 11 onward.
- **Packleader** — The existing Beastmaster path that expands and strengthens the animal pack.
- **Axe Master** — The documented second Beastmaster path, focused on returning axes and offensive abilities.
- **Apex Bond** — The documented third Beastmaster path, focused on strengthening and transforming the original Hound.
- **Mark** — The temporary designation applied by Beastmaster axe hits that influences companion targeting.
- **Wild Swap** — The Beastmaster movement ability that exchanges positions with the Hound or assists its rescue.
- **Rank** — One purchasable level of a specialization skill.
- **Auto-cast** — Automatic activation of a learned skill when its trigger and cooldown conditions permit.
- **Run** — A gameplay session whose temporary character progression ends on completion or defeat.
- **Shard** — The existing persistent in-game currency used for character unlocks.

## Questions

### R1-Q1 — Which new Beastmaster specialization do you want me to add? The game documents describe two unfinished paths. I recommend Axe Master because your roadmap lists it next.

- Why: This determines the entire feature. Axe Master focuses on throwing and spinning axes, while Apex Bond strengthens and transforms your existing Hound. Both have six documented skills and twenty ranks. The default recommendation is Axe Master.
- Options: Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm. / Apex Bond — one powerful Hound with Maul, healing, protection and Apex Form.
- Recommended: Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.
