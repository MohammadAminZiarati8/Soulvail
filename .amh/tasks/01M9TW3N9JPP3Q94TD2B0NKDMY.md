---
id: 01M9TW3N9JPP3Q94TD2B0NKDMY
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 6
slug: review-axe-master-in-editor
title: Review normal progression and the full build in Unity Editor
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testFilter AxeMasterProgressionTests -testResults
        Logs/AxeMasterReviewProgression.xml -logFile
        Logs/AxeMasterReviewProgression.log
      timeoutSec: 210
      expectExitCode: 0
    - run: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode
        -testFilter AxeMasterCheckpointTests -testResults
        Logs/AxeMasterReviewCheckpoint.xml -logFile
        Logs/AxeMasterReviewCheckpoint.log
      timeoutSec: 380
      expectExitCode: 0
  checks:
    - Docs/plan/AxeMasterReview.md records the ordinary level-11 route and both
      stage-25 builds, including actual gameplay observations and evidence for
      the twenty ranks.
    - The walkthrough covers six skills, combat readability, controls, safe
      areas, localization, pause, bosses, stage-26 Continue, rewards and replay.
    - The report separates baseline failures, new regressions and unexecuted
      checks, includes measured balance and performance evidence, and confirms
      save restoration.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKH
  - 01M9TW3N9JPP3Q94TD2B0NKDKW
  - 01M9TW3N9JPP3Q94TD2B0NKDKX
  - 01M9TW3N9JPP3Q94TD2B0NKDMC
  - 01M9TW3N9JPP3Q94TD2B0NKDMD
  - 01M9TW3N9JPP3Q94TD2B0NKDMN
  - 01M9TW3N9JPP3Q94TD2B0NKDMP
  - 01M9TW3N9JPP3Q94TD2B0NKDMT
  - 01M9TW3N9JPP3Q94TD2B0NKDMV
  - 01M9TW3N9JPP3Q94TD2B0NKDMX
requires: []
touches:
  - Docs/plan/AxeMasterReview.md
resources:
  - unity:playmode
  - unity:saves
  - unity:profiler
parallelSafe: true
estimate: m
filesHint:
  - Docs/plan/AxeMasterReview.md
needs: []
needsUserInput: false
evidence: []
---

# Review normal progression and the full build in Unity Editor

## Goal
Complete the local gameplay review of the integrated specialization and leave reproducible evidence in `Docs/plan/AxeMasterReview.md`. Verify FR-1 through FR-24 using the focused regression results and direct Unity Editor gameplay.

## Scope
Use the existing Unity Editor playtest (`unity_review`) and Soulvail campaign game (`android_game`) surfaces. Follow the approved `editor_normal_review`, `owner_campaign_review`, `editor_full_build`, `checkpoint_return` and `finish_and_replay` paths. This task produces a review record only. Do not change runtime code, assets, test expectations, packages or project settings.

### Gather the focused evidence
Read each dependency's TaskReport and affected fixtures. Record the tested revision, Unity version, test modes, filtered totals and failing or inconclusive names. Separate issues already listed by onboarding in `.amh/progress.md` from new failures. Rerun the milestone progression and PlayMode checkpoint fixtures as compact confirmation against the assembled code. Use evidence from the other focused runs for their specific claims.

### Review ordinary play
Protect the original saves with the existing save shelter before entering the review session and restore them after the session, including on failure. Use an isolated eligible profile. Open `Assets/_Project/Scenes/Boot.unity` and press Play. Inspect the ordinary Heroes and Places routes, select Beastmaster, and use Play. Check the original Hound, stationary paired throws, tap focus, pointer movement, WASD, Space and Wild Swap. Accumulate XP through ordinary gameplay. Inspect the level-10 grey preview and close without commitment. At level 11 compare the cards and choose Axe Master for free with the base tree incomplete. Learn Long Arc and Hurl using earned points. Check the first-active hint when eligible, Auto, tap, hold, Pause → Skills and View Tree return behavior. Compare throws against near and distant targets and around cover. Confirm the cyan identity and absence of extra animals.

### Review the complete build
Repeat Test start (dev) at stage 25 for Jungle and Sunscar. Verify level 30, 29 unspent points, free choice, nine base purchases and all twenty ordered ranks. Check the four learned actives, passive icons, current and next values, trigger text and final point balance. Exercise Long Arc, Hurl, Splitter, Battle Rhythm, Whirling Axes and Axe Storm, including overlaps with Pounce, Swift Hands, Mark and moving returns. Check the distinction between heavy pairs, hovering, great axe, moving spin and accelerated throws, plus readable Hound health, boss warnings and status timers. Observe Jungle's Gravemaw and Sunscar's Carrion Matriarch through defensive and damage windows.

Change individual casting modes, pause during an effect and verify timing resumes correctly. Clear stage 25, cross the gate, inspect stage 26, Quit and Continue. Confirm the permanent build, appearance and saved modes, with no interrupted attack carried over. Compare the subsequent crowd encounter with an equivalently funded Packleader using the balance evidence. Exercise representative defeat, victory, Home and fresh replay behavior. Inspect both landscape orientations and short Game view sizes, English and Pseudo layouts, pointer accessibility and existing audio cues.

### Record the outcome
Write a short table of scenario, setup, expected behavior, observed result and evidence. Include meaningful balance and profiler observations, the ordinary and accelerated route, save restoration and any reproduction steps for remaining defects. Mark unexecuted or blocked observations explicitly. Cite the applicable focused tests for cases covered automatically. Do not represent an automated scenario alone as an observed gameplay result or assign checks back to the owner.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, Soulvail TestStartPanel, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§10 and 15, and `Docs/GameDesign.md` §§5, 7, 9, 11 and 16. The approved main-only and landscape choices govern. Use the existing local Editor verification route. Preserve the instruction “Never claim a pass you did not see.”

## Acceptance
The filtered acceptance commands confirm the current catalog progression and both checkpoint journeys. The review record must distinguish observed gameplay, automated evidence, known baseline issues and unresolved regressions. Check that all expected fixtures actually ran, the Console has no unexplained new errors, and the original local saves are restored. Report any gaps honestly.

## Hints
Under `Assets/_Project/Tests/`, use t6's `PlayMode/BeastmasterEntryTests.cs`, t16's `Core/Combat/AxePassiveCombinationTests.cs`, t17's `Game/Presentation/RankedTreeLayoutTests.cs`, t31's `Game/Authoring/AxeMasterProgressionTests.cs`, t32's `Game/Content/AxeMasterCombatTests.cs` and `AxeMasterDefenceTests.cs`, t39's `PlayMode/AxeMasterPauseTests.cs`, t40's `PlayMode/AxeMasterVisualTests.cs`, t43's `Game/Adapters/AxeMasterSaveCompatibilityTests.cs` and roster/reward cases, t44's `PlayMode/AxeMasterCheckpointTests.cs` and `Support/AxeMasterCampaignDriver.cs`, and t46's `Core/Combat/AxeMasterAllocationTests.cs` and `PlayMode/AxeMasterPoolStressTests.cs`. Use `PlayMode/Support/SaveShelter.cs` around the separate gameplay session, never nesting two shelters. Resolve the pinned Editor from `.amh/context/repo-map.md`. Run batch commands on the unlocked task copy or identical filters through the already-open matching Editor's TestRunnerApi. Use local Editor tooling for the gameplay observations.
