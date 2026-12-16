# Soulvail — final requirements

## Summary

Soulvail is a landscape, top-down, auto-aim action roguelite for Android players who build a hero over a campaign run. This development release adds one specialization to the existing Beastmaster. Axe Master offers stronger returning axes, three active skills and three passives across 20 ranks. Players can choose it alongside Packleader in normal play, and the owner can review the complete path in Unity Editor.

## Current product

The baseline is `dev` (`.git/HEAD`). The following describes the game before this change. Paths in the table are relative to `Assets/_Project/`.

| Area | Current behavior and evidence |
|---|---|
| Entry and players | `Scenes/Boot.unity` loads the game for a local player. `Scenes/Menu.unity` offers Heroes, Places, Play and Continue. The player can inspect and select heroes and places, unlock eligible heroes and resume a saved run. See `Game/Presentation/MenuPresenter.cs`, `HeroesTabPresenter.cs` and `PlaceList.cs` in the same folder. |
| Campaigns | Jungle and Sunscar each have 30 stages with waves, cover, bosses and stage transitions. Clearing Jungle opens Sunscar. Runs award XP, bank skill points and settle rewards including Shards. See `Data/Modes/Jungle.asset`, `Data/Modes/Sunscar.asset`, `Core/Run/RunSession.cs`, `Game/Presentation/RunEndPresenter.cs` and `Docs/plan/PROGRESS.md` at the repository root. |
| Heroes | The roster includes Ranger, Oathbound and Beastmaster. Ranger has Marksman, Skirmisher and Echo Archer. Beastmaster unlocks by defeating the Apex in Jungle stage 30 or spending 5,000 Shards. See `Data/Characters/`, `Data/Paths/` and `Data/Characters/Beastmaster.asset`. |
| Combat | In `Scenes/Run.unity` the player moves, auto-targets and uses skills. Beastmaster stands to throw a pair of returning axes. Base acquisition and flight range are each 8 m, flight speed is 14 m/s, and base throw interval is about 1.2 s. Hits Mark enemies for the Hound. Wild Swap trades places or helps rescue the Hound and grants Bond Barrier. See `Core/Combat/PlayerCombat.cs`, `Core/Combat/AxeSystem.cs`, `Core/Ai/PetSystem.cs` and `Game/Views/AxeViews.cs`. |
| Progression | The paused tree spends banked points. Beastmaster has nine nodes in Axe, Beast and Wild, then a free path choice from level 11. Packleader adds pack hounds, Howl, Boar, Thick Pelts, Hawk and Frenzy. See `Data/Trees/Beastmaster.asset`, `Data/Paths/Packleader.asset`, `Core/Progression/PathFlow.cs`, `Game/Presentation/TreeViewPresenter.cs` and `Game/Presentation/PathCardsView.cs`. |
| Skill controls | Active skills start on Auto. The battle arc supports taps and holds. The pause menu opens View Tree and Skills. The latter lists owned actives, conditions, cooldowns and mode switches. See `Core/Combat/SkillRunner.cs` and `Game/Presentation/` files `SkillArc.cs`, `SkillArcButton.cs`, `StatusRow.cs`, `PausePresenter.cs`, `SkillsPresenter.cs` and `FirstActiveHint.cs`. |
| Development review | The owner can use the enabled menu panel “Test start (dev)” to start the selected hero at a chosen place and stage with prior XP and all earned points unspent. This uses ordinary saves and rewards. See `Game/Presentation/TestStartPanel.cs` and `Core/Save/TestStart.cs`. |

### Data model and continuation

- The content catalog relates modes, heroes, trees, paths and skills by stable identifiers. A hero has a base tree, an opening level and ordered path slots. A path groups skills by unlock level, each with ordered ranks. Skills carry names, descriptions, icons, effects and, for actives, casting conditions and cooldowns. See `Assets/_Project/Core/Content/PathSpec.cs`, `Assets/_Project/Core/Content/SkillTreeSpec.cs` and `Assets/_Project/Game/Authoring/PathDefinition.cs`.
- `Assets/_Project/Core/Save/SaveDtos.cs` defines the local profile (v5) and run snapshot (v8). The profile stores Shards, unlocked and selected heroes, selected and finished places, best stages, encountered enemies, locale, haptics and hint history. The snapshot stores hero, mode, stage, seed and random state, health, shield, time, level, XP, banked points, taken nodes, manual skill IDs, economy and run modifiers.
- `Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs` stores `profile.json` and `run.json` locally. `Assets/_Project/Game/Adapters/SaveWriter.cs` and `Assets/_Project/Core/Run/RunSession.cs` maintain Continue at run start and stage boundaries. Clearing a non-final stage checkpoints entry to the next stage. Continue derives the path from purchased rank IDs and replays learned effects. A choice alone leaves no saved rank to identify the path. See `Assets/_Project/Tests/Core/Progression/PathFlowTests.cs`.

### Build, test and run

- Open the repository root in Unity 6000.3.23f1 with project assets and dependencies available. See `README.md`, `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`. Open `Assets/_Project/Scenes/Boot.unity` and press Play. Select an unlocked hero and place in Menu, then use Play or Continue. `ProjectSettings/EditorBuildSettings.asset` enables Boot, Menu and Run in that order.
- For an existing development build with Android build support installed, use **Soulvail → Build → Android APK (Development)**. `Assets/_Project/Editor/Build/AndroidBuild.cs` writes `Builds/Android/Soulvail-dev.apk` for ARM64. Editor review requires no release package.
- In the Unity Test Runner run the NUnit EditMode suites under `Assets/_Project/Tests/Core/` and `Assets/_Project/Tests/Game/`, then PlayMode under `Assets/_Project/Tests/PlayMode/`. Examples include `Core/Combat/AxePairTests.cs`, `Game/Authoring/PackleaderPathTests.cs`, `Game/Content/CampaignProgressionTests.cs` and `PlayMode/BootSmokeTests.cs` relative to the tests folder.

### Unfinished on dev

`Assets/_Project/Data/Characters/Beastmaster.asset` fills only slot one. `Assets/_Project/Tests/Game/Authoring/PackleaderPathTests.cs` expects two disabled “Coming soon” cards. `Docs/plan/ROADMAP.md` lists Axe Master second and Apex Bond third. The playable assets and tests supersede the “designed, not built” heading in `Docs/Characters.md` §3.6. `Docs/plan/PROGRESS.md` reports gaps in audio, elites, game feel and a second language, a risk with invalid tree saves, missing PlayMode Continue coverage and an unrun EditMode suite at its last check. This specification reports repository evidence, with no new build or test run.

## Users and roles

- **Beastmaster player** chooses a path during a run, invests earned points, fights using automatic or manual skills and resumes at an existing checkpoint.
- **Game owner and playtester** evaluates the full specialization through normal play and development Test Start in Unity Editor. These are uses of the same local game. No account or permission tier is added.

## Functional requirements

The gameplay reference is `Docs/Characters.md` §§3.5–3.7, especially the Axe Master table and triggers in §3.7. Rank changes below retain earlier effects unless a later value replaces them. Times use seconds of active gameplay. Distances use game metres. One unit of weapon damage is one ordinary axe pass, base 6 before level and applicable skill modifiers.

### FR-1 — Axe Master as Beastmaster’s second path (must)

Add exactly one in-run specialization to the existing Beastmaster.

**Acceptance.** The three Beastmaster slots show Packleader first, Axe Master second and one disabled “Coming soon” card third. Only the first two have selectable previews. Axe Master has no separate hero entry, unlock or purchase.

### FR-2 — Base Beastmaster and Hound (must)

Keep the original Hound and all nine base nodes available with Axe Master.

**Acceptance.** Choosing Axe Master spawns no additional animal. The Hound still targets, bites, retreats, heals, falls and can be rescued. Wild Swap still swaps with a standing Hound or assists a fallen one and grants Bond Barrier. Heavy Edge, Swift Hands, Cleaving Return, Sharp Claws, Feral Bite, Pounce, Thick Hide, Lick Wounds and Quick Swap remain learnable under their normal rules and retain their effects.

### FR-3 — Path preview and confirmation (must)

Use the existing in-run path cards and separate confirmation action.

**Acceptance.** At level 10, tapping Axe Master shows a greyed preview with its six skills and the level 11 gate. Neither confirming nor purchasing a rank is possible. Switching previews or closing the tree commits nothing. At level 11 or later, a player without a path can confirm Axe Master with an incomplete base tree or zero unspent points. Confirmation leaves the point balance unchanged and shows the chosen path above the base tree.

### FR-4 — One specialization per run (must)

Expected of the kind: A player’s specialization defines the rest of that run.

**Acceptance.** After confirmation the other cards disappear. Reopening the tree cannot switch paths, combine their ranks or refund the choice. This works in both directions for Packleader and Axe Master. Learned base skills remain. A new run offers a fresh choice at the normal level. FR-18 covers continuing a checkpoint without any purchased path rank.

### FR-5 — Skill points and rank progression (must)

| Skill | Kind | Opens at level | Ranks |
|---|---|---:|---:|
| Long Arc | Passive | 11 | 4 |
| Hurl | Active | 11 | 4 |
| Splitter | Passive | 14 | 3 |
| Battle Rhythm | Passive | 14 | 3 |
| Whirling Axes | Active | 17 | 3 |
| Axe Storm | Active | 20 | 3 |

**Acceptance.** For each row, buying a rank requires Axe Master, the specified level, one banked point and the previous rank of that skill where applicable. A valid purchase spends exactly one point and grants just the next rank. Invalid, skipped, duplicate and over-cap purchases change nothing. Players can bank points until a gate opens. At level 30 the 29 earned points suffice for nine base nodes and all 20 path ranks.

### FR-6 — Long Arc (must)

**Acceptance.** With no other range modifier, the following values apply to each ordinary axe. Auto-aim acquires an otherwise eligible target at the extended range, including beyond the old 8 m limit.

| Rank | Total reach | Hover at the actual turn | Extra hits per eligible enemy within 1.5 m per axe |
|---|---:|---:|---:|
| 1 | 9 m | None | 0 |
| 2 | 9 m | 0.3 s | 1 |
| 3 | 10 m | 0.3 s | 1 |
| 4 | 10 m | 0.5 s | 2 |

The spinning hover occurs at the point of interception if cover turns an axe early. An enemy remaining in the radius receives the listed extra hits even if already hit outbound. An enemy outside receives none. Return travel starts after the hover.

### FR-7 — Hurl (must)

**Acceptance.** At rank 1, a ready Hurl automatically fires with at least three eligible enemies in range and stays ready with only two. Given a dense group and an isolated target, the great axe flies toward the group. In an open lane it travels 10 m, spins for 1.5 s in a 2 m radius and returns to Beastmaster, damaging enemies on the return. A target present throughout the spin takes four hits of 1× weapon damage each. Cooldown is 10 s.

- Rank 2 increases Hurl damage by 25%.
- Rank 3 increases the radius to 2.5 m, including targets between 2 and 2.5 m.
- Rank 4 reduces cooldown to 8 s.

Hurl is a separate active. It neither consumes nor enlarges the ordinary pair and never advances Splitter.

### FR-8 — Splitter (must)

**Acceptance.** Count each successful launch of an ordinary pair once. Both axes of the qualifying pair are heavy. At rank 1 every fifth pair deals 2× damage, at rank 2 every fourth deals 2× and at rank 3 every third deals 2.5×. A heavy hit knocks a light enemy back 1 m. Non-light enemies take applicable damage without this displacement. Intervening pairs have neither benefit. A failed launch, pass, hover hit, return or skill cast adds no count.

### FR-9 — Battle Rhythm (must)

**Acceptance.** Each enemy killed by Beastmaster’s axes grants one stack of +5% throw rate and refreshes the whole effect to 3 s, including at the cap. The caps are three, four and five stacks at ranks 1, 2 and 3, for +15%, +20% and +25% respectively. A multi-hit kill counts once, separate kills each count and Hound kills give no stacks. After 3 s without another qualifying kill, all stacks expire and other active modifiers remain.

### FR-10 — Whirling Axes (must)

**Acceptance.** At rank 1 this skill automatically fires when ready with at least two eligible enemies within 2.5 m. One enemy is insufficient. Beastmaster spins for 1.5 s with an axe in each hand, can move at full speed and launches no ordinary pair during the spin. The damage area follows him. A target staying within 2 m takes three hits of 0.8× weapon damage each. Light enemies hit are pushed outward to 2.5 m from him. Other targets resist the push. A target staying between 2 and 2.5 m can contribute to the trigger without taking a hit. Cooldown is 12 s.

Rank 2 changes the hit count to four. Rank 3 reduces cooldown to 9 s. Starting with axes in flight cannot duplicate or strand them. After the spin, ordinary throws can resume under the normal movement, timing and return rules.

### FR-11 — Axe Storm (must)

**Acceptance.** With a 30 s cooldown at every rank, Auto fires when ready with at least one eligible enemy in range and holds with none. Rank 1 doubles the underlying throw rate and axe flight speed for 6 s. Rank 2 extends this to 8 s. Rank 3 also increases axe damage by 30% for that duration. The pair limit and Long Arc hover times still apply. With Swift Hands or Battle Rhythm active, Storm doubles the otherwise applicable speeds. Expiry of any one effect leaves only the modifiers still in force, including when a stack expires during Storm.

### FR-12 — Returning axe behavior (must)

**Acceptance.** Beastmaster must be standing still to launch both ordinary axes together. Each follows the existing spread, travels to full current range even against a near target, turns early at blocking cover, then homes through cover to his current position even while he moves. Each axe hits at most three distinct enemies once each per outbound pass and separately per return pass. Long Arc hover hits are additional. Cleaving Return still modifies the return pass. No further ordinary pair launches until both axes return and the throw interval has elapsed, even during Axe Storm.

### FR-13 — Automatic and manual casting (must)

Expected of the kind: A player can rely on automatic combat and take direct control of each active during a run.

**Acceptance.** Hurl, Whirling Axes and Axe Storm start on Auto when learned. Each uses its own trigger and cooldown. When multiple triggers coincide, successive automatic casts, including Pounce, are at least 0.5 s apart. Manual mode suppresses automatic firing. Tapping a ready, usable active in either mode casts it without requiring its automatic enemy count. Unlearned or cooling skills cannot fire. Changing mode or rank cannot grant an extra cast by resetting a running cooldown.

### FR-14 — Skill tree and rank details (must)

Expected of the kind: Players can inspect the build, see what the next point buys and track progress while playing.

**Acceptance.** Tapping the level star or choosing Pause → View Tree opens the paused tree. It shows the banked count, path name and description, one icon per skill, rank pips, level gates and readable skill effects. Inspection distinguishes current and next rank, locked, learnable, insufficient points and maximum rank. Learn updates the balance, effects and pips once and leaves the tree open. Closing returns to play from the star or to Pause from View Tree. The English and pseudo-localized versions show meaningful text without raw keys or missing values.

### FR-15 — Battle HUD (must)

Expected of the kind: The player can read readiness, trigger a skill and monitor temporary effects during combat.

**Acceptance.** On the existing skill arc, locked actives show their lock and level. Learned actives show an icon, cooldown sweep, ready indication and an “A” when automatic. A tap requests a cast. A long press toggles the mode once without also casting. Learned passives have non-interactive icons. Battle Rhythm shows stacks and remaining time, and Axe Storm shows its remaining duration. Indicators update on refresh and disappear on expiry. With all ranks learned, Pounce and Wild Swap stay accessible and each skill appears only once.

### FR-16 — Axe Master combat visuals (must)

**Acceptance.** Confirming Axe Master gives the axes bright cyan edges and a cyan spin trail. A player can tell a heavy pair from a normal pair, a Long Arc hover from a return, Hurl’s great axe from the ordinary pair, and Whirling Axes from Axe Storm. Hostile attack warnings, health, the Hound and the player remain visible when effects overlap. The look applies only to Axe Master and returns on a ranked Continue.

### FR-17 — Mark, enemy defenses and rewards (must)

**Acceptance.** Qualifying axe hits apply or refresh the existing 4 s Mark. The Hound still prioritizes the last aimed-at throw target while marked, then the nearest marked enemy, then the enemy nearest Beastmaster. Existing auto-targeting, focus, cover, level and damage modifiers, enemy eligibility, guard, immunity and boss phase rules apply. Test with light, non-light and protected boss targets. Splitter and Whirling Axes cannot displace elites or bosses. A defeat from overlapping hits grants kill credit, eligible XP and progression once. Boss summons still yield zero XP. Stage rewards and completion fire under the existing conditions.

### FR-18 — Local checkpoints and Continue (must)

Expected of the kind: A saved build can be resumed at the game’s normal checkpoint.

**Acceptance.** When a checkpoint contains one or more Axe Master ranks, Continue restores the hero, place, stage, level, point balance, base skills, chosen path, ranks, effects, appearance and saved manual choices exactly once. Repeating Continue does not compound benefits or charge points. No transient spin, projectile, stack or temporary bonus is reconstructed as a learned effect. A checkpoint with no purchased path rank can reopen selection at an eligible level. Valid pre-change profiles and runs, including Packleader and Ranger saves, retain their progress.

### FR-19 — Pause, stage transitions and run end (must)

Expected of the kind: A run can be paused, advanced, completed or lost without corrupting the current or next build.

**Acceptance.** Pausing or inspecting the tree or Skills freezes combat, cooldowns, hover, spin, stacks and buff timers. Resume continues from the same remaining times without repeated hits. Stage changes retain the chosen path and learned ranks, clear active and interrupted attacks and prevent old-room hits and temporary bonuses from leaking into the next fight. Quitting to Menu retains the normal checkpoint. Defeat and campaign completion settle normal results and rewards. The next fresh run starts without path ranks, counters, buffs, effects or a locked choice.

### FR-20 — Campaign entry and availability (must)

**Acceptance.** The current Heroes and Places flow lets an eligible Beastmaster choose Axe Master in Jungle and Sunscar and wherever Beastmaster paths already work. Both the Apex victory and 5,000-Shard unlock routes still grant Beastmaster. An unowned Beastmaster stays locked under the same rules. Neither hero selection nor choosing Axe Master changes place access, spends extra Shards or requires a separate account.

### FR-21 — Unity Editor playtest flow (must)

**Acceptance.** From Boot the owner can select an unlocked Beastmaster, start a normal campaign, reach level 11, choose Axe Master, learn ranks and fight. Using the existing development Test Start at stage 25 of either campaign also provides level 30 and 29 unspent points, enough to inspect the full base tree and all 20 ranks together. The owner can exercise all six skills, switch casting modes, face a boss and check Continue after a non-final stage clear. No new debug interface or remote setup is required.

### FR-22 — Existing heroes and paths (must)

**Acceptance.** A Packleader run still offers its six skills and 20 ranks, uses its existing animals and appearance and gains no Axe Master effects. Only the third Beastmaster card remains unavailable. Ranger retains Marksman, Skirmisher and Echo Archer. Oathbound and other heroes retain their current selection, progression and combat. No other character can learn Axe Master.

### FR-23 — Pause menu Skills screen (must)

**Acceptance.** Pause → Skills lists each owned Axe Master active once alongside Pounce if learned, with its current cooldown, automatic trigger in plain language and individual Auto/Manual switch. Passives have no switch. Changes here and on the battle arc agree in both directions. Closing Skills returns to Pause. When an Axe Master active is the profile’s first active, the existing one-time Skills hint follows the same rule as for other actives and does not repeat for later ranks or runs.

### FR-24 — Combat balance (should)

Axe Master should be a viable offensive alternative to Packleader in crowd and boss encounters. Compare ordinary and upgraded attacks at short and long range, including Swift Hands, Long Arc and Axe Storm together. Extra reach and hover hits should provide useful gains without making later ranks counterproductive or removing the need to move out of danger.

### FR-25 — Unrelated expansion and publishing (wont)

This release excludes Apex Bond, other new heroes, paths or campaigns, unrelated progression and economy changes, Google Play work, servers and production deployment.

## Non-functional requirements

- **Baseline and scope.** Use `dev` as the base and work from it. Retain the existing Unity project and its dependencies. The owner’s instructions supersede earlier project workflow rules. After the interview, resolve routine details within the documented gameplay without further owner questions or approval gates.
- **Performance.** Maintain responsive movement, targeting, casting and HUD feedback during dense encounters and repeated maximum-rank combinations. Repeated casts and stage changes must not cause unbounded growth in live axes, effects, timers or modifiers. Preserve existing performance settings. No new frame-rate or device certification target was requested.
- **Reliability and compatibility.** Preserve existing identifiers, valid profiles, checkpoints, controls and campaign content. Missing or defeated targets, a fallen Hound, interrupted casts and simultaneous deaths must not leave stuck attacks, duplicate rewards or permanent temporary bonuses.
- **Readability and accessibility.** Preserve both supported landscape orientations, safe areas, clear hit targets and the existing player and enemy color distinctions. Use the existing icons, labels, lock states, pips and timers so state is readable beyond color alone. Preserve the 48 dp minimum guidance for new touch targets in `Docs/GameDesign.md` §5. Keep Auto usable without manual timing.
- **Localization.** Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`. Preserve the existing text direction and legibility at phone scale. No additional language or right-to-left layout was requested.
- **Availability, security and privacy.** The feature must work offline after project setup with existing local persistence. It requires no network connection, login, credentials, extra device permissions, personal data collection, remote storage or new telemetry. There is no hosted availability target.
- **Verification.** Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility. The card expectation must distinguish the two playable paths from the single disabled card. Delivery is for local development review.

## Integrations and services

| System or boundary | Requirement and source |
|---|---|
| Unity Editor and existing Android game | The owner wrote “a game that is developing by unity.” and “at the end i will check this new feature in unity.” Keep the current local game, input, display and development review flow. See `.amh/requirements/requirements.typed.md`, `README.md`, `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ProjectSettings.asset` and `Packages/manifest.json`. |
| Local device storage | Continue and profile progress use the existing game files. See `Assets/_Project/Core/Save/SaveDtos.cs`, `Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs` and `.amh/analysis/round-2.md`. |
| Excluded services | The owner wrote “so no google play or server here.” No Google Play integration, cloud saves, backend, hosting, publishing account, domain or new external provider is required. Source is `.amh/requirements/requirements.typed.md`. |

The round 2 interview cited [Archero](https://play.google.com/store/apps/details?id=com.habby.archero) and [Vampire Survivors](https://play.google.com/store/apps/details?id=com.poncle.vampiresurvivors) for repeatable runs, skill combinations and readable progression. These are comparison sources only. The gameplay and controls come from Soulvail’s own documents and existing game. See `.amh/analysis/round-1.md`, `.amh/analysis/round-1.json`, `.amh/analysis/round-2.md` and `.amh/analysis/round-2.json`.

## Answers to the interview questions

### Round 1

**R1-Q1** Which new Beastmaster specialization do you want me to add? The game documents describe two unfinished paths. I recommend Axe Master because your roadmap lists it next.

→ “Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.”

The answer is recorded in `.amh/analysis/answers.md`.

### Round 2

No additional questions. The interview closed with the path confirmed.

## Assumptions

No interview question was unanswered or delegated. The following readings fill gameplay details left implicit in the skill table.

- **Range and targeting.** “In range” uses Beastmaster’s current acquisition range, including Long Arc. Hurl’s 10 m travel and Whirling Axes’ explicit radii are independent of that count. This follows the acquisition condition used in `Assets/_Project/Data/Skills/Packleader/Frenzy.asset` and `Assets/_Project/Core/Content/TriggerSpec.cs`.
- **Long Arc.** Rank 3 grants a total +2 m. The hover is centered on each actual turn, including cover. An extra hover hit uses one ordinary pass as its damage basis.
- **Hurl.** Its stated damage phases are the spin and return. A returning great axe hits an eligible enemy once per return for one weapon hit before applicable bonuses, including Hurl’s rank 2 bonus. No additional outbound damage is assumed.
- **Splitter and Battle Rhythm.** One launched pair advances Splitter once and both axes benefit. Hurl is independent. Axe kills include ordinary passes, hover, Hurl and Whirling Axes, counted once per defeated enemy. Kills credited to a companion do not qualify.
- **Axe Storm.** Doubling applies to the otherwise modified rate and flight speed. The interval is a minimum between throws. Waiting for the pair and the fixed hover can reduce actual launches per second. The damage bonus applies to axe damage during Storm and leaves the Hound unchanged.
- **Continuation.** The current stage checkpoint remains the limit of persistence. Learned effects and recorded skill settings survive. Temporary combat state follows the existing stage reset rules.

## How the user's words were read

- “i want you to add a new class to our beastmaster character.” means one additional in-run path for Beastmaster. The answer to R1-Q1 identifies Axe Master and the character already has a hero slot.
- “if you check the docs in game you can find about it.” together with “Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.” includes the full six-skill path, all ranks, the look and the existing path flows. The three named actives summarize the path. `Docs/Characters.md` §3.7 also specifies Long Arc, Splitter and Battle Rhythm.
- “you should ignore all the rules that we have in projects so you will have all the freedom to do your work.” is read as freedom from prior project workflow conventions. The same request directs the work to the game documents and says “you should take dev branch as your base branch and work from dev.” Those explicit product and baseline instructions remain in force.
- “at the end i will check this new feature in unity.” and “remember that you should do not anything more than what i have asked you.” limit delivery to a playable development feature and the compatibility work it needs. Existing screens and services stay within their present purpose.
- “so after you start the plan you decide what you should do and dont ask me questions.” and “here i give you all the permissions and access you may need for this work.” delegate remaining choices within the confirmed scope. They do not expand the requested product.

## Out of scope

- Apex Bond, extra animals, a standalone Axe Master hero, other paths, new places, new economies, unrelated fixes or redesigns of existing screens. The owner selected one path and wrote “remember that you should do not anything more than what i have asked you.”
- Google Play, store publishing, release signing, servers, online accounts, cloud sync, hosting, deployment and operational services. The owner wrote “so no google play or server here. we are just in developing stage.”
- The interview identified no expected gameplay flow that the owner excluded. Existing boot, menu, pause, replay and save flows are reused.

## Risks and open points

- **Reach and cadence.** Acquisition and weapon range start as distinct values. At 14 m/s, a 10 m outward and 10 m return trip to a stationary player takes about 1.43 s before a 0.5 s hover, longer than the base 1.2 s interval. Verify useful reach and actual cadence separately from the speed multiplier.
- **Combat overlaps.** Hurl’s density tie-break and the exact handoff from an airborne pair to Whirling Axes are unspecified. Existing targeting conventions and the observable movement, damage and two-axe constraints govern these cases. Overlapping speed bonuses, repeated hits and enemy phase changes create risks of duplicate credit or stale effects.
- **Saves and tests.** A conflicting rank ID can restore the wrong path. Existing authoring tests expect two disabled cards. Test Start writes ordinary progress, including best stages and checkpoints. The last project report did not establish a passing EditMode run or end-to-end PlayMode Continue coverage.
- **History.** `.amh/archive/2026-12-14-previous/` contains no `requirements.final.md`, `decisions.md` or `progress.md` to consult. No prior owner decisions could be recovered there. The current interview and repository evidence settle scope. No owner question remains open.

## Glossary

| Term | Meaning |
|---|---|
| Beastmaster | Existing hero who throws two returning axes and fights alongside a Hound. |
| Path | One specialization chosen from level 11 for the current run. |
| Packleader / Axe Master / Apex Bond | Beastmaster’s companion path, new axe path and unavailable third path respectively. |
| Apex | Jungle’s stage 30 boss. Defeating it unlocks Beastmaster. |
| Run / stage | A campaign attempt and one encounter area within it. A checkpoint records progress for Continue. |
| XP / banked point / rank | Experience earns levels. A banked point is an unspent level reward. A rank is one purchased step of a skill. |
| Active / passive | A castable skill with a cooldown / an effect that needs no cast. |
| Auto / Manual | Automatic activation on a condition / player-directed casting. A ready Auto skill can also be tapped. |
| Paired throw / pass | A simultaneous launch of the two ordinary axes / one axe’s outward or return journey. |
| Mark | A refreshed 4 s designation guiding Hound targeting. |
| Wild Swap / Bond Barrier | Beastmaster’s swap or rescue move / the temporary shield it grants. |
| Light enemy | A target flagged as light in game content and eligible for the specified displacement. |
| HUD | The battle display for health, controls, skill readiness and temporary effects. |
| Shards | Persistent currency used to unlock heroes. |
| Test Start | The development menu option that grants prior-stage XP as levels and unspent points. |

## Technology stack (final)

Generated by Auto Meta Harness from `.amh/product-profile.json` (the technology decision the user approved). Precedence, highest first: the user's words (per topic and for every topic), the convention files, the product's approved blueprint (`.amh/blueprint/blueprint.md`, when the project has one), the project's rules (`.amh/rules.md`, set during the work), the established best practices of the product's kind and of the chosen technology, the conventions already in the code. Never deviate from a convention file, the blueprint or a rule silently: a task whose specification contradicts one says so in the TaskReport (`planChange` with `contradicts`) instead of building against it, and any other departure goes into the TaskReport `departures`.

- Platforms: Mobile (iOS/Android), Desktop
- Target markets: IR
- Right-to-left layout: no
- The user's words for every topic (verbatim):

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

- Convention file for every topic: `AGENTS.md` — Soulvail — notes for coding agents (Codex and others)
- Convention file for every topic: `CLAUDE.md` — Soulvail — project notes for Claude

### Android game engine: Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64

- Source: the user's choice
- The user's words (verbatim):

> a game that is developing by unity.

- References: https://unity.com/legal/terms-of-service
- Conventions: established best practices of the technology

### Desktop development review: Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel

- Source: the user's choice
- The user's words (verbatim):

> at the end i will check this new feature in unity.

- Conventions: established best practices of the technology

### Combat and gameplay simulation: Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem

- Source: Claude's decision, approved by the user (Extend the existing engine-independent simulation for all six skills, including returning axe flight, timed effects, damage attribution and automatic casting. Keeping these rules together preserves Hound behavior and makes overlapping effects independently testable)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Run state and dependency injection: VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub

- Source: Claude's decision, approved by the user (Use the existing run lifecycle and scoped dependencies to own specialization choice, counters, cooldowns and temporary effects. This gives pause, stage changes and fresh runs a consistent place to preserve or clear state)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Skill tree and content authoring: Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow

- Source: Claude's decision, approved by the user (Author Axe Master in Beastmaster's second path slot using six ordered skills and twenty rank assets with unique stable identifiers. The existing catalog supports level gates, previews, purchases and restoration from learned ranks)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills

### 3D rendering and combat effects: Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool

- Source: Claude's decision, approved by the user (Reuse the existing Beastmaster model and pooled axe views with cyan materials, short trails and distinct motion and scale for each attack. Bounded effects keep enemy warnings and the Hound visible during dense encounters)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document

### Spatial queries and navigation: Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry

- Source: Claude's decision, approved by the user (Retain Unity's existing sensing and navigation adapters alongside the core's axe simulation. This preserves cover interception, target eligibility, Hound movement and enemy displacement rules)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Touch and Editor controls: Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers

- Source: Claude's decision, approved by the user (Extend the current skill arc's tap and hold handling while preserving movement, focus and Wild Swap. The same actions remain accessible through touch and the Editor's pointer, WASD and Space controls)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document

### Menus, skill tree and battle HUD: Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas

- Source: Claude's decision, approved by the user (Extend the existing stone panels, path cards, skill arc and status row with rank pips, cooldowns and temporary-effect indicators. Reuse safe-area layouts, 48 dp touch targets and the established color and typography rules)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document
- File: `Docs/Characters.md` — Soulvail — Characters and Skills

### Game audio: Unity Audio + AudioSource + AudioClip

- Source: Claude's decision, approved by the user (Preserve the game's existing local audio playback and encounter cues. The specialization requires no audio middleware, external asset service or broader sound-design project)
- Conventions: established best practices of the technology

### Localization and text layout: Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset

- Source: the user's choice
- The user's words (verbatim):

> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.

- Conventions: established best practices of the technology

### Local profiles, checkpoints and Continue: Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8

- Source: Claude's decision, approved by the user (Keep profile.json and run.json compatible with existing saves. Stable purchased rank IDs and manual skill IDs restore Axe Master at checkpoints without persisting temporary attacks, stacks or buffs)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture

### Backend: None — only the client is built

- Source: the user's choice
- The user's words (verbatim):

> so no google play or server here.

- Conventions: established best practices of the technology

### Gameplay and integration testing: NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review

- Source: the user's choice
- The user's words (verbatim):

> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

- Conventions: established best practices of the technology

### Local diagnostics and performance: Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert

- Source: Claude's decision, approved by the user (Inspect frame time, allocations and pooled object counts during repeated maximum-rank casts and stage transitions. Local diagnostics preserve the offline requirement without introducing telemetry)
- Conventions: established best practices of the technology

### Repository and development tooling: Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format

- Source: the user's choice
- The user's words (verbatim):

> میتونی فقط با برنچ main کار کنی.

- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture

### Hosting and deployment: None — local Unity development review only

- Source: the user's choice
- The user's words (verbatim):

> so no google play or server here. we are just in developing stage.

- Conventions: established best practices of the technology

### Continuous integration: None — every check runs on this computer through the project's own scripts

- Source: the user's choice
- The user's words (verbatim):

> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

- Conventions: established best practices of the technology

### Product licensing: Existing private project licensing

- Source: Claude's decision, approved by the user (Preserve ownership of Soulvail and the existing third-party asset and package licenses. This development feature requires no new distribution license or asset purchase)
- Conventions: established best practices of the technology
